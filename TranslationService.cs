using System.IO;
using System.Net.Http;

namespace Milon;

/// <summary>
/// Combines the online sources into one lookup: translation, dictionary, synonyms in the source language
/// and synonyms of the translation. Synonyms of languages other than English are derived by pivoting through English.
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
    // A service contacted this recently still has an open connection, so warming it again is pointless.
    private static readonly TimeSpan WarmWindow = TimeSpan.FromSeconds(45);

    private readonly GoogleTranslateClient _google;
    private readonly AzureTranslatorClient _azure;
    private readonly FreeDictionaryClient _wiktionary;
    private readonly MyMemoryClient _myMemory;
    private readonly DatamuseClient _datamuse;
    private readonly Func<AppSettings> _settings;
    private readonly LookupCache _cache;
    private readonly Func<string, Lang, SpellSuggestion?> _spellCheck;
    private readonly HttpClient _http;
    private readonly Dictionary<string, DateTime> _lastContact = new();
    private readonly object _gate = new();
    private DateTime _googleBlockedUntilUtc;
    private int _googleRefusals;

    /// <param name="cache">Null keeps lookups in memory only.</param>
    /// <param name="spellCheck">Spelling check when Google didn't answer; Windows' spell checker by default (none elsewhere).</param>
    public TranslationService(HttpClient http, Func<AppSettings> settings, LookupCache? cache = null,
        Func<string, Lang, SpellSuggestion?>? spellCheck = null)
    {
        _google = new GoogleTranslateClient(http);
        _azure = new AzureTranslatorClient(http);
        _wiktionary = new FreeDictionaryClient(http);
        _myMemory = new MyMemoryClient(http);
        _datamuse = new DatamuseClient(http);
        _settings = settings;
        _cache = cache ?? new LookupCache(null);
#if WINDOWS
        _spellCheck = spellCheck ?? WindowsSpellChecker.Check;
#else
        _spellCheck = spellCheck ?? ((_, _) => null);
#endif
        _http = http;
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

    /// <summary>Google refused its last request(s) and hasn't answered since (it may still be refusing).</summary>
    private bool GoogleRecentlyRefused
    {
        get
        {
            lock (_gate)
            {
                return _googleRefusals > 0;
            }
        }
    }

    /// <summary>How long the first of Google and Azure may take before the other is asked too.</summary>
    internal TimeSpan HedgeDelay { get; set; } = TimeSpan.FromSeconds(1.2);

    /// <summary>For the self-test: as if the cool-down had run out (Google is tried again, but still counts as refusing).</summary>
    internal void EndGoogleCooldown()
    {
        lock (_gate)
        {
            _googleBlockedUntilUtc = DateTime.MinValue;
        }
    }

    public void FlushCache() => _cache.Flush();

    /// <summary>
    /// Opens connections to the services the next lookup will likely use, so it doesn't wait for DNS, TCP and TLS.
    /// Called when a lookup shortcut fires, while the text is still being read. Each service is warmed at most every
    /// 45 seconds; the requests are tiny HEAD requests that need no key and count against no quota.
    /// </summary>
    /// <returns>How many services were contacted.</returns>
    public int WarmUp()
    {
        var settings = _settings();
        var googleUsable = !GoogleCoolingDown;
        var azureFirst = settings.HasAzureKey && TranslationProviders.Normalize(settings.TranslationProvider) == TranslationProviders.Azure;
        var azureLikely = settings.HasAzureKey && (azureFirst || !googleUsable || GoogleRecentlyRefused);
        var english = settings.My == Lang.English || settings.Other == Lang.English;

        var targets = new List<(string Source, string Url)>();
        if (googleUsable && !azureFirst)
        {
            targets.Add((SourceNames.Google, "https://translate.googleapis.com/"));
        }

        // With a key, Azure is the first fallback (and is asked right away when Google is refusing), so keep it warm too.
        if (settings.HasAzureKey)
        {
            targets.Add((SourceNames.Azure, "https://api.cognitive.microsofttranslator.com/"));
        }

        if ((english && azureLikely) || (!googleUsable && !settings.HasAzureKey))
        {
            targets.Add((SourceNames.Wiktionary, "https://freedictionaryapi.com/"));
        }

        if (english)
        {
            targets.Add(("Datamuse", "https://api.datamuse.com/"));
        }

        var started = 0;
        var now = DateTime.UtcNow;
        foreach (var (source, url) in targets)
        {
            lock (_gate)
            {
                if (_lastContact.TryGetValue(source, out var last) && now - last < WarmWindow)
                {
                    continue;
                }

                _lastContact[source] = now;
            }

            started++;
            _ = PingAsync(url);
        }

        return started;
    }

    private async Task PingAsync(string url)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var request = new HttpRequestMessage(HttpMethod.Head, url);
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Only a warm-up: the lookup itself reports problems.
        }
    }

    private void Touch(string source)
    {
        lock (_gate)
        {
            _lastContact[source] = DateTime.UtcNow;
        }
    }

    /// <param name="from">Source language chosen in the popup (null = detect).</param>
    /// <param name="to">Target language chosen in the popup (null = from the language settings).</param>
    /// <param name="progress">Gets the translation as soon as it's known, before synonyms and definitions arrive.</param>
    public async Task<LookupResult> LookupAsync(string text, LookupMode mode, CancellationToken ct, Lang? from = null, Lang? to = null,
        IProgress<LookupResult>? progress = null)
    {
        var query = TextUtil.Clean(text);
        if (!TextUtil.ContainsLetter(query))
        {
            throw new TranslationException(L.T("Nothing to translate: the text contains no letters."));
        }

        var settings = _settings();
        var (my, other) = (settings.My, settings.Other);
        var (source, target) = DirectionResolver.Resolve(query, my, other);
        if (from != null)
        {
            source = from;
            target = from == my ? other : my;
        }

        if (to != null && !to.IsAuto)
        {
            target = to;
        }

        if (source == target)
        {
            target = source == my ? other : my;
        }

        var isShort = TextUtil.IsShort(query);

        // Azure has no definitions or synonyms; they come from Wiktionary for English words. When Azure will likely
        // answer, ask Wiktionary at the same time instead of after it (it's the slowest source, ~0.5–1 s).
        var azureLikely = settings.HasAzureKey && (GoogleCoolingDown || GoogleRecentlyRefused
            || TranslationProviders.Normalize(settings.TranslationProvider) == TranslationProviders.Azure);
        var wiktionaryTask = isShort && source == Lang.English && azureLikely ? WiktionaryEntryAsync(query, target, ct) : null;

        var main = await ResolveAsync(query, source, target, dictionaryOnly: false, ct).ConfigureAwait(false);

        if (source.IsAuto && Lang.Find(main.DetectedSource) is { IsAuto: false } detected)
        {
            source = detected;
            if (source == target && to == null)
            {
                // Rare: the text was in the target language after all, so translate it the other way (one more request).
                target = source == my ? other : my;
                main = await ResolveAsync(query, source, target, dictionaryOnly: false, ct).ConfigureAwait(false);
            }
        }

        // The definitions and synonyms are added in the background, after the translation is shown.
        if (isShort && source == Lang.English && main.Providers.Contains(SourceNames.Azure))
        {
            wiktionaryTask ??= WiktionaryEntryAsync(query, target, ct);
        }
        else
        {
            wiktionaryTask = null;
        }

        var sourceScript = source.IsAuto ? ScriptDetector.Dominant(query) ?? Script.Latin : source.Script;
        var suggestion = main.SpellingSuggestion is { } spelling
            && TextUtil.ComparisonKey(spelling) != TextUtil.ComparisonKey(query) ? spelling : null;
        // A misspelled word gets no translation (Google would guess one, or spell it out phonetically), only the suggestion.
        // Longer text keeps its translation: one typo in a sentence doesn't make the rest wrong.
        var misspelled = suggestion != null && isShort;

        // Azure and the backup sources don't check spelling; Windows' spell checker does, on this PC. Its guesses are
        // weaker than Google's, so the translation is dropped only for a near-certain fix (one typo per word).
        if (suggestion == null && isShort && !source.IsAuto && !main.Providers.Contains(SourceNames.Google))
        {
            var local = await Task.Run(() => _spellCheck(query, source), ct).ConfigureAwait(false);
            if (local != null && TextUtil.ComparisonKey(local.Corrected) != TextUtil.ComparisonKey(query))
            {
                suggestion = local.Corrected;
                misspelled = local.Confident;
            }
        }

        var result = new LookupResult
        {
            Mode = mode,
            Query = query,
            Source = source,
            Target = target,
            Translation = misspelled ? "" : main.Translation,
            SpellingSuggestion = suggestion,
            SourceTransliteration = misspelled || sourceScript == Script.Latin ? null : NonEmpty(main.SourceTransliteration, query),
            TargetTransliteration = misspelled || target.Script == Script.Latin ? null : NonEmpty(main.Transliteration, main.Translation),
            Dictionary = misspelled ? Array.Empty<DictionaryGroup>() : main.Dictionary,
            Definitions = misspelled ? Array.Empty<DefinitionGroup>() : main.Definitions,
            IsShortText = isShort,
        };
        Track(result, main);

        if (misspelled)
        {
            return result;
        }

        if (!isShort || source.IsAuto)
        {
            if (mode == LookupMode.Thesaurus)
            {
                result.Notes.Add(isShort
                    ? L.T("The language of this text couldn't be detected, so there are no synonyms.")
                    : L.T("The thesaurus works on single words and short phrases. Select fewer words for synonyms."));
            }

            return result;
        }

        var max = Math.Clamp(settings.MaxSynonymsPerGroup, 3, 50);
        var withEnglish = source == Lang.English || target == Lang.English;

        // Show the translation now; the rest follows.
        progress?.Report(result.Snapshot(extrasPending: true));
        var enrichedTask = wiktionaryTask == null ? Task.FromResult(main) : WithWiktionaryAsync(main, wiktionaryTask);

        // The main lookup has the source synonyms (or English back-translations) only when English is involved;
        // other pairs get them from a parallel lookup into English.
        var sourceTask = OptionalAsync<IReadOnlyList<WordGroup>>(
            async () => await SynonymsAsync(query, source, expand: mode == LookupMode.Thesaurus,
                withEnglish ? await enrichedTask.ConfigureAwait(false) : null, target, max, result, ct).ConfigureAwait(false),
            Array.Empty<WordGroup>(), result, L.T("synonyms"), ct);

        var primary = TextUtil.Clean(main.Translation);
        var wantTarget = mode == LookupMode.Translate
            && withEnglish
            && primary.Length > 0
            && TextUtil.WordCount(primary) <= 3
            && ScriptDetector.Dominant(primary) is { } script && target.Writes(script)
            && TextUtil.ComparisonKey(primary) != TextUtil.ComparisonKey(query);
        var targetTask = wantTarget
            ? OptionalAsync<IReadOnlyList<WordGroup>>(
                () => SynonymsAsync(primary, target, expand: false, known: null, source, max, result, ct),
                Array.Empty<WordGroup>(), result, L.T("synonyms of the translation"), ct)
            : Task.FromResult<IReadOnlyList<WordGroup>>(Array.Empty<WordGroup>());

        var antonymTask = mode == LookupMode.Thesaurus && source == Lang.English
            ? OptionalAsync<IReadOnlyList<string>>(() => AntonymsAsync(query, ct), Array.Empty<string>(), result, L.T("antonyms"), ct)
            : Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        await Task.WhenAll(sourceTask, targetTask, antonymTask).ConfigureAwait(false);

        var enriched = await enrichedTask.ConfigureAwait(false);
        if (enriched != main)
        {
            result.Definitions = enriched.Definitions;
            Track(result, enriched);
        }

        result.SourceSynonyms = sourceTask.Result;
        result.TargetSynonyms = targetTask.Result;
        result.TargetSynonymsFor = wantTarget ? primary : null;
        result.Antonyms = antonymTask.Result;
        return result;
    }

    private static string? NonEmpty(string? romanization, string text) =>
        string.IsNullOrWhiteSpace(romanization) || romanization.Trim() == text.Trim() ? null : romanization.Trim();

    /// <param name="known">A lookup of the word that already has its synonyms or English back-translations.</param>
    /// <param name="pairLang">For English words: the other language of the lookup (any language returns English synonyms).</param>
    private async Task<IReadOnlyList<WordGroup>> SynonymsAsync(
        string word, Lang lang, bool expand, ProviderLookup? known, Lang pairLang, int max, LookupResult result, CancellationToken ct)
    {
        var lookup = known ?? await ResolveAsync(word, lang, lang == Lang.English ? pairLang : Lang.English, dictionaryOnly: true, ct).ConfigureAwait(false);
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

        // Other languages: the words that translate back to the same English terms are near-synonyms.
        foreach (var group in lookup.Dictionary)
        {
            builder.Add(group.PartOfSpeech, group.Terms.SelectMany(t => t.BackTranslations));
        }

        // Google and Wiktionary list some synonyms directly.
        foreach (var group in lookup.Synsets)
        {
            builder.Add(group.PartOfSpeech, group.Words);
        }

        if (expand)
        {
            // Thesaurus mode: also ask for the translations of the top two English meanings.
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
                    pivot = await ResolveAsync(pivotWord, Lang.English, lang, dictionaryOnly: true, ct).ConfigureAwait(false);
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

        // "google2": entries cached before spelling suggestions were requested lack them, so they are not reused.
        var google = (Name: SourceNames.Google, Key: CacheKey("google2", text, source, target),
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

        // One source: its cached answer, else a request. Null when it failed (the error is remembered).
        async Task<ProviderLookup?> Attempt((string Name, string Key, Func<Task<ProviderLookup>> Fetch) step)
        {
            if (_cache.TryGet(step.Key, out var hit))
            {
                return hit;
            }

            Touch(step.Name);
            try
            {
                var lookup = await step.Fetch().ConfigureAwait(false);
                if (step.Name == SourceNames.Google)
                {
                    OnGoogleAnswered();
                }

                _cache.Set(step.Key, lookup, step.Name == SourceNames.Wiktionary ? BackupTtl : null);
                return lookup;
            }
            catch (TranslationException ex) when (!ct.IsCancellationRequested)
            {
                AppPaths.Log($"{step.Name} lookup failed for '{text}'.", ex);
                if (step.Name == SourceNames.Google && ex is RateLimitedException)
                {
                    OnGoogleRefused();
                    googleRefused = true;
                }

                lock (steps)
                {
                    firstError ??= ex;
                }

                return null;
            }
        }

        if (GoogleCoolingDown)
        {
            if (_cache.TryGet(google.Key, out var cached))
            {
                return cached;
            }

            steps.Remove(google);
            googleRefused = true;
        }

        var next = 0;
        if (steps.Count >= 3)
        {
            // Google and Azure: don't make the user wait for one that is slow or refusing. Start the second right
            // away when Google refused recently (it likely still does), otherwise once the first is slow to answer.
            next = 2;
            var first = Attempt(steps[0]);
            Task<ProviderLookup?> second;
            if (steps[0].Name == SourceNames.Google && GoogleRecentlyRefused)
            {
                second = Attempt(steps[1]);
            }
            else
            {
                if (await Task.WhenAny(first, Task.Delay(HedgeDelay, ct)).ConfigureAwait(false) == first
                    && await first.ConfigureAwait(false) is { } quick)
                {
                    return quick;
                }

                ct.ThrowIfCancellationRequested();
                second = Attempt(steps[1]);
            }

            var running = new List<Task<ProviderLookup?>> { first, second };
            while (running.Count > 0)
            {
                var done = await Task.WhenAny(running).ConfigureAwait(false);
                running.Remove(done);
                if (await done.ConfigureAwait(false) is { } lookup)
                {
                    // The other one finishes in the background: a Google answer still resets its refusal count.
                    return lookup;
                }
            }
        }

        foreach (var step in steps.Skip(next))
        {
            if (await Attempt(step).ConfigureAwait(false) is { } lookup)
            {
                return lookup;
            }
        }

        if (googleRefused)
        {
            throw new RateLimitedException(
                L.T("Google Translate is limiting requests and the backup sources couldn't translate this either. Please try again in a few minutes."),
                firstError);
        }

        throw firstError ?? new TranslationException(L.T("No translation source is available."));
    }

    /// <summary>
    /// Wiktionary for single words and short phrases (when English is one side: its entries have English glosses
    /// or translations from English), MyMemory for the translation of everything else.
    /// </summary>
    private async Task<ProviderLookup> FreeAsync(string text, Lang source, Lang target, string? email, bool dictionaryOnly, CancellationToken ct)
    {
        ProviderLookup? dict = null;
        if (TextUtil.WordCount(text) <= 3 && !source.IsAuto && (source == Lang.English || target == Lang.English))
        {
            try
            {
                dict = await _wiktionary.LookupAsync(text, source, ct, target).ConfigureAwait(false);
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

        // Entries of other languages carry English glosses, which are the translation; English entries often lack translations.
        if (dict != null && source != Lang.English && target == Lang.English && dict.Translation.Length > 0)
        {
            return dict;
        }

        string translation;
        string? detected;
        try
        {
            (translation, detected) = await _myMemory.TranslateDetectAsync(text, source, target, email, ct).ConfigureAwait(false);
        }
        catch (TranslationException) when (dict is { Translation.Length: > 0 } && !ct.IsCancellationRequested)
        {
            return dict;
        }

        if (translation.Length == 0)
        {
            return dict is { Translation.Length: > 0 }
                ? dict
                : throw new TranslationException(L.T("The backup sources found no translation for this text."));
        }

        return new ProviderLookup
        {
            Providers = dict == null ? new[] { SourceNames.MyMemory } : new[] { SourceNames.Wiktionary, SourceNames.MyMemory },
            SourceUrl = dict?.SourceUrl,
            Translation = translation,
            DetectedSource = source.IsAuto ? detected : null,
            SourceTransliteration = dict?.SourceTransliteration,
            Dictionary = dict?.Dictionary ?? Array.Empty<DictionaryGroup>(),
            Synsets = dict?.Synsets ?? Array.Empty<WordGroup>(),
            Definitions = dict?.Definitions ?? Array.Empty<DefinitionGroup>(),
        };
    }

    /// <summary>Wiktionary's entry for an English word (cached), or null when it has none or didn't answer.</summary>
    private async Task<ProviderLookup?> WiktionaryEntryAsync(string word, Lang target, CancellationToken ct)
    {
        var key = CacheKey("wiktionary", word, Lang.English, target);
        if (_cache.TryGet(key, out var dict))
        {
            return dict;
        }

        try
        {
            var fetched = await _wiktionary.LookupAsync(word, Lang.English, ct, target).ConfigureAwait(false);
            if (fetched != null)
            {
                _cache.Set(key, fetched);
            }

            return fetched;
        }
        catch (TranslationException ex) when (!ct.IsCancellationRequested)
        {
            AppPaths.Log($"Wiktionary lookup failed for '{word}'.", ex);
            return null;
        }
    }

    private static async Task<ProviderLookup> WithWiktionaryAsync(ProviderLookup main, Task<ProviderLookup?> entry) =>
        WithWiktionary(main, await entry.ConfigureAwait(false));

    /// <summary>Azure's lookup plus Wiktionary's definitions and synonyms (Azure has neither).</summary>
    private static ProviderLookup WithWiktionary(ProviderLookup main, ProviderLookup? dict)
    {
        if (dict == null || (dict.Definitions.Count == 0 && dict.Synsets.Count == 0))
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
            DetectedSource = main.DetectedSource,
            SpellingSuggestion = main.SpellingSuggestion,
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
                result.Notes.Add(L.F("Could not load {0}.", what));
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
