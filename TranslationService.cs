using System.IO;
using System.Net.Http;

namespace Milon;

/// <summary>
/// Combines the online sources into one lookup: translation, dictionary, synonyms in the source language
/// and synonyms of the translation. Hebrew synonyms are derived by pivoting through English.
/// Sources are tried in order: Google Translate (free endpoint) or Azure Translator (the user's key) as chosen,
/// then the other one, then Wiktionary (freedictionaryapi.com) + MyMemory. When Google answers "too many
/// requests", it is skipped for a cool-down period that grows while it keeps refusing.
/// </summary>
public sealed class TranslationService
{
    private static readonly TimeSpan FirstCooldown = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MaxCooldown = TimeSpan.FromMinutes(30);
    // Backup results can be incomplete (e.g. Wiktionary didn't answer), so they are kept only briefly.
    private static readonly TimeSpan BackupTtl = TimeSpan.FromDays(1);

    private readonly GoogleTranslateClient _google;
    private readonly AzureTranslatorClient _azure;
    private readonly FreeDictionaryClient _wiktionary;
    private readonly MyMemoryClient _myMemory;
    private readonly DatamuseClient _datamuse;
    private readonly Func<AppSettings> _settings;
    private readonly LookupCache _cache;
    private readonly object _gate = new();
    private DateTime _googleBlockedUntilUtc;
    private int _googleRefusals;

    /// <param name="cache">Null keeps lookups in memory only.</param>
    public TranslationService(HttpClient http, Func<AppSettings> settings, LookupCache? cache = null)
    {
        _google = new GoogleTranslateClient(http);
        _azure = new AzureTranslatorClient(http);
        _wiktionary = new FreeDictionaryClient(http);
        _myMemory = new MyMemoryClient(http);
        _datamuse = new DatamuseClient(http);
        _settings = settings;
        _cache = cache ?? new LookupCache(null);
    }

    public static string DefaultCachePath => Path.Combine(AppPaths.DataFolder, "cache.json");

    /// <summary>True while Google is skipped because it recently refused requests.</summary>
    public bool GoogleCoolingDown
    {
        get
        {
            lock (_gate)
            {
                return DateTime.UtcNow < _googleBlockedUntilUtc;
            }
        }
    }

    public void FlushCache() => _cache.Flush();

    public async Task<LookupResult> LookupAsync(string text, LookupMode mode, CancellationToken ct)
    {
        var query = TextUtil.Clean(text);
        if (!TextUtil.ContainsLetter(query))
        {
            throw new TranslationException("Nothing to translate: the text contains no letters.");
        }

        var source = LanguageDetector.Detect(query);
        var target = source.Other();
        var isShort = TextUtil.IsShort(query);
        var main = await ResolveAsync(query, source, target, dictionaryOnly: false, ct).ConfigureAwait(false);

        // Azure has no definitions or synonyms; take them from Wiktionary for English words.
        if (isShort && source == Lang.English && main.Providers.Contains(SourceNames.Azure))
        {
            main = await EnrichFromWiktionaryAsync(main, query, ct).ConfigureAwait(false);
        }

        var result = new LookupResult
        {
            Mode = mode,
            Query = query,
            Source = source,
            Target = target,
            Translation = main.Translation,
            Transliteration = source == Lang.Hebrew ? main.SourceTransliteration : main.Transliteration,
            Dictionary = main.Dictionary,
            Definitions = source == Lang.English ? main.Definitions : Array.Empty<DefinitionGroup>(),
            IsShortText = isShort,
        };
        Track(result, main);

        if (!main.Providers.Contains(SourceNames.Google)
            && TranslationProviders.Normalize(_settings().TranslationProvider) == TranslationProviders.Google
            && GoogleCoolingDown)
        {
            result.Notes.Add("Google Translate is limiting requests for a few minutes, so these results come from backup sources.");
        }

        if (!isShort)
        {
            if (mode == LookupMode.Thesaurus)
            {
                result.Notes.Add("The thesaurus works on single words and short phrases. Select fewer words for synonyms.");
            }

            return result;
        }

        var max = Math.Clamp(_settings().MaxSynonymsPerGroup, 3, 50);

        var sourceTask = OptionalAsync<IReadOnlyList<WordGroup>>(
            () => SynonymsAsync(query, source, expand: mode == LookupMode.Thesaurus, main, max, result, ct),
            Array.Empty<WordGroup>(), result, "synonyms", ct);

        var primary = TextUtil.Clean(main.Translation);
        var wantTarget = mode == LookupMode.Translate
            && primary.Length > 0
            && TextUtil.WordCount(primary) <= 3
            && LanguageDetector.Detect(primary) == target
            && TextUtil.ComparisonKey(primary) != TextUtil.ComparisonKey(query);
        var targetTask = wantTarget
            ? OptionalAsync<IReadOnlyList<WordGroup>>(
                () => SynonymsAsync(primary, target, expand: false, known: null, max, result, ct),
                Array.Empty<WordGroup>(), result, "synonyms of the translation", ct)
            : Task.FromResult<IReadOnlyList<WordGroup>>(Array.Empty<WordGroup>());

        var antonymTask = mode == LookupMode.Thesaurus && source == Lang.English
            ? OptionalAsync<IReadOnlyList<string>>(() => AntonymsAsync(query, ct), Array.Empty<string>(), result, "antonyms", ct)
            : Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        await Task.WhenAll(sourceTask, targetTask, antonymTask).ConfigureAwait(false);

        result.SourceSynonyms = sourceTask.Result;
        result.TargetSynonyms = targetTask.Result;
        result.TargetSynonymsFor = wantTarget ? primary : null;
        result.Antonyms = antonymTask.Result;
        return result;
    }

    private async Task<IReadOnlyList<WordGroup>> SynonymsAsync(
        string word, Lang lang, bool expand, ProviderLookup? known, int max, LookupResult result, CancellationToken ct)
    {
        var lookup = known ?? await ResolveAsync(word, lang, lang.Other(), dictionaryOnly: true, ct).ConfigureAwait(false);
        if (known == null)
        {
            Track(result, lookup);
        }

        var builder = new SynonymBuilder(word, max);

        if (lang == Lang.English)
        {
            foreach (var group in lookup.Synsets)
            {
                builder.Add(group.PartOfSpeech, group.Words);
            }

            IReadOnlyList<DatamuseWord> extra;
            try
            {
                extra = await _datamuse.RelatedAsync("syn", word, 60, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                AppPaths.Log($"Datamuse synonyms failed for '{word}'.", ex);
                extra = Array.Empty<DatamuseWord>();
            }

            foreach (var w in extra)
            {
                builder.Add(w.PartOfSpeech, new[] { w.Word });
            }

            return builder.Build();
        }

        // Hebrew: the Hebrew words that translate back to the same English terms are near-synonyms.
        foreach (var group in lookup.Dictionary)
        {
            builder.Add(group.PartOfSpeech, group.Terms.SelectMany(t => t.BackTranslations));
        }

        // Wiktionary lists some Hebrew synonyms directly.
        foreach (var group in lookup.Synsets)
        {
            builder.Add(group.PartOfSpeech, group.Words);
        }

        if (expand)
        {
            // Thesaurus mode: also ask for the Hebrew translations of the top two English meanings.
            // One at a time, so a busy service isn't hit with a burst of requests.
            var pivots = lookup.Dictionary
                .SelectMany(g => g.Terms.Take(1).Select(t => (Pos: g.PartOfSpeech, Word: t.Word)))
                .Concat(lookup.Dictionary.SelectMany(g => g.Terms.Skip(1).Take(1).Select(t => (Pos: g.PartOfSpeech, Word: t.Word))))
                .Take(2)
                .ToList();

            foreach (var (pos, pivotWord) in pivots)
            {
                ProviderLookup pivot;
                try
                {
                    pivot = await ResolveAsync(pivotWord, Lang.English, Lang.Hebrew, dictionaryOnly: true, ct).ConfigureAwait(false);
                }
                catch (TranslationException ex) when (!ct.IsCancellationRequested)
                {
                    AppPaths.Log($"Pivot lookup failed for '{pivotWord}'.", ex);
                    break;
                }

                Track(result, pivot);
                var matching = pivot.Dictionary.Where(g => g.PartOfSpeech == pos).ToList();
                foreach (var group in matching.Count > 0 ? matching : pivot.Dictionary.ToList())
                {
                    builder.Add(group.PartOfSpeech, group.Terms.Select(t => t.Word));
                }
            }
        }

        return builder.Build();
    }

    private async Task<IReadOnlyList<string>> AntonymsAsync(string word, CancellationToken ct)
    {
        var words = await _datamuse.RelatedAsync("ant", word, 20, ct).ConfigureAwait(false);
        return words.Select(w => w.Word).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Translation + dictionary data from the first source that answers (cached).
    /// </summary>
    /// <param name="dictionaryOnly">Only dictionary/synonym data is needed (synonym and pivot lookups), so the
    /// free fallback can skip MyMemory and spare its daily quota when Wiktionary knows the word.</param>
    private async Task<ProviderLookup> ResolveAsync(string text, Lang source, Lang target, bool dictionaryOnly, CancellationToken ct)
    {
        var settings = _settings();
        var azureKey = settings.HasAzureKey ? settings.AzureTranslatorKey : "";
        var region = settings.AzureTranslatorRegion;
        var email = settings.MyMemoryEmail;

        var google = (Name: SourceNames.Google, Key: CacheKey("google", text, source, target),
            Fetch: (Func<Task<ProviderLookup>>)(() => _google.LookupAsync(text, source, target, ct)));
        var azure = (Name: SourceNames.Azure, Key: CacheKey("azure", text, source, target),
            Fetch: (Func<Task<ProviderLookup>>)(() => _azure.LookupAsync(text, source, target, azureKey, region, TextUtil.WordCount(text) <= 3, ct)));
        var free = (Name: SourceNames.Wiktionary, Key: CacheKey(dictionaryOnly ? "free-dict" : "free", text, source, target),
            Fetch: (Func<Task<ProviderLookup>>)(() => FreeAsync(text, source, target, email, dictionaryOnly, ct)));

        var steps = new List<(string Name, string Key, Func<Task<ProviderLookup>> Fetch)>();
        var azureFirst = azureKey.Length > 0 && TranslationProviders.Normalize(settings.TranslationProvider) == TranslationProviders.Azure;
        if (azureFirst)
        {
            steps.Add(azure);
        }

        steps.Add(google);
        if (azureKey.Length > 0 && !azureFirst)
        {
            steps.Add(azure);
        }

        steps.Add(free);

        TranslationException? firstError = null;
        var googleRefused = false;
        foreach (var (name, key, fetch) in steps)
        {
            if (_cache.TryGet(key, out var hit))
            {
                return hit;
            }

            if (name == SourceNames.Google && GoogleCoolingDown)
            {
                googleRefused = true;
                continue;
            }

            try
            {
                var lookup = await fetch().ConfigureAwait(false);
                if (name == SourceNames.Google)
                {
                    OnGoogleAnswered();
                }

                _cache.Set(key, lookup, name == SourceNames.Wiktionary ? BackupTtl : null);
                return lookup;
            }
            catch (TranslationException ex) when (!ct.IsCancellationRequested)
            {
                AppPaths.Log($"{name} lookup failed for '{text}'.", ex);
                if (name == SourceNames.Google && ex is RateLimitedException)
                {
                    OnGoogleRefused();
                    googleRefused = true;
                }

                firstError ??= ex;
            }
        }

        if (googleRefused)
        {
            throw new RateLimitedException(
                "Google Translate is limiting requests and the backup sources couldn't translate this either. Please try again in a few minutes.",
                firstError);
        }

        throw firstError ?? new TranslationException("No translation source is available.");
    }

    /// <summary>Wiktionary for single words and short phrases, MyMemory for the translation of everything else.</summary>
    private async Task<ProviderLookup> FreeAsync(string text, Lang source, Lang target, string? email, bool dictionaryOnly, CancellationToken ct)
    {
        ProviderLookup? dict = null;
        if (TextUtil.WordCount(text) <= 3)
        {
            try
            {
                dict = await _wiktionary.LookupAsync(text, source, ct).ConfigureAwait(false);
            }
            catch (TranslationException ex) when (!ct.IsCancellationRequested && !dictionaryOnly)
            {
                AppPaths.Log($"Wiktionary lookup failed for '{text}'.", ex);
            }
        }

        if (dictionaryOnly)
        {
            // Synonym and pivot lookups only use dictionary data; MyMemory has none.
            return dict ?? new ProviderLookup();
        }

        // Hebrew entries carry English glosses, which are the translation; English entries often lack Hebrew.
        if (dict != null && source == Lang.Hebrew && dict.Translation.Length > 0)
        {
            return dict;
        }

        string translation;
        try
        {
            translation = await _myMemory.TranslateAsync(text, source, target, email, ct).ConfigureAwait(false);
        }
        catch (TranslationException) when (dict is { Translation.Length: > 0 } && !ct.IsCancellationRequested)
        {
            return dict;
        }

        if (translation.Length == 0)
        {
            return dict is { Translation.Length: > 0 }
                ? dict
                : throw new TranslationException("The backup sources found no translation for this text.");
        }

        return new ProviderLookup
        {
            Providers = dict == null ? new[] { SourceNames.MyMemory } : new[] { SourceNames.Wiktionary, SourceNames.MyMemory },
            SourceUrl = dict?.SourceUrl,
            Translation = translation,
            SourceTransliteration = dict?.SourceTransliteration,
            Dictionary = dict?.Dictionary ?? Array.Empty<DictionaryGroup>(),
            Synsets = dict?.Synsets ?? Array.Empty<WordGroup>(),
            Definitions = dict?.Definitions ?? Array.Empty<DefinitionGroup>(),
        };
    }

    private async Task<ProviderLookup> EnrichFromWiktionaryAsync(ProviderLookup main, string word, CancellationToken ct)
    {
        var key = CacheKey("wiktionary", word, Lang.English, Lang.Hebrew);
        if (!_cache.TryGet(key, out var dict))
        {
            try
            {
                var fetched = await _wiktionary.LookupAsync(word, Lang.English, ct).ConfigureAwait(false);
                if (fetched == null)
                {
                    return main;
                }

                dict = fetched;
                _cache.Set(key, dict);
            }
            catch (TranslationException ex) when (!ct.IsCancellationRequested)
            {
                AppPaths.Log($"Wiktionary lookup failed for '{word}'.", ex);
                return main;
            }
        }

        if (dict.Definitions.Count == 0 && dict.Synsets.Count == 0)
        {
            return main;
        }

        return new ProviderLookup
        {
            Providers = main.Providers.Append(SourceNames.Wiktionary).ToList(),
            SourceUrl = dict.SourceUrl,
            Translation = main.Translation,
            Transliteration = main.Transliteration,
            SourceTransliteration = main.SourceTransliteration,
            Dictionary = main.Dictionary,
            Synsets = dict.Synsets,
            Definitions = dict.Definitions,
        };
    }

    private void OnGoogleAnswered()
    {
        lock (_gate)
        {
            _googleRefusals = 0;
        }
    }

    /// <summary>Skips Google for 2, 4, 8… (up to 30) minutes while it keeps refusing.</summary>
    private void OnGoogleRefused()
    {
        lock (_gate)
        {
            _googleRefusals++;
            var minutes = FirstCooldown.TotalMinutes * Math.Pow(2, Math.Min(_googleRefusals - 1, 10));
            _googleBlockedUntilUtc = DateTime.UtcNow + TimeSpan.FromMinutes(Math.Min(minutes, MaxCooldown.TotalMinutes));
        }
    }

    private static string CacheKey(string provider, string text, Lang source, Lang target) =>
        $"{provider}:{source.IsoCode()}>{target.IsoCode()}:{text.ToLowerInvariant()}";

    private static void Track(LookupResult result, ProviderLookup lookup)
    {
        lock (result.Sources)
        {
            foreach (var name in lookup.Providers)
            {
                if (!result.Sources.Contains(name))
                {
                    result.Sources.Add(name);
                }
            }

            if (lookup.Providers.Contains(SourceNames.Wiktionary))
            {
                result.WiktionaryUrl ??= lookup.SourceUrl;
            }
        }
    }

    private static async Task<T> OptionalAsync<T>(
        Func<Task<T>> action, T fallback, LookupResult result, string what, CancellationToken ct)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            AppPaths.Log($"Optional lookup failed: {what}.", ex);
            lock (result.Notes)
            {
                result.Notes.Add($"Could not load {what}.");
            }

            return fallback;
        }
    }
}

/// <summary>Collects synonyms grouped by part of speech, de-duplicated and capped per group.</summary>
public sealed class SynonymBuilder
{
    private readonly int _max;
    private readonly HashSet<string> _seen = new();
    private readonly List<(string Pos, List<string> Words)> _groups = new();

    public SynonymBuilder(string excludedWord, int maxPerGroup)
    {
        _max = maxPerGroup;
        _seen.Add(TextUtil.ComparisonKey(excludedWord));
    }

    public void Add(string? partOfSpeech, IEnumerable<string> words)
    {
        var pos = string.IsNullOrWhiteSpace(partOfSpeech) ? "other" : partOfSpeech.Trim();
        var group = _groups.FirstOrDefault(g => g.Pos == pos).Words;
        if (group == null)
        {
            group = new List<string>();
            _groups.Add((pos, group));
        }

        foreach (var raw in words)
        {
            var word = raw?.Trim();
            if (string.IsNullOrEmpty(word) || group.Count >= _max || !_seen.Add(TextUtil.ComparisonKey(word)))
            {
                continue;
            }

            group.Add(word);
        }
    }

    public IReadOnlyList<WordGroup> Build() =>
        _groups.Where(g => g.Words.Count > 0).Select(g => new WordGroup(g.Pos, g.Words.ToList())).ToList();
}
