using System.Collections.Concurrent;
using System.Net.Http;

namespace Milon;

/// <summary>
/// Combines Google Translate and Datamuse into one lookup:
/// translation, dictionary, synonyms in the source language and synonyms of the translation.
/// Hebrew synonyms are derived by pivoting through English (Hebrew words that share English translations).
/// </summary>
public sealed class TranslationService
{
    private readonly GoogleTranslateClient _google;
    private readonly DatamuseClient _datamuse;
    private readonly Func<int> _maxPerGroup;
    private readonly ConcurrentDictionary<string, GoogleLookup> _cache = new();

    public TranslationService(HttpClient http, Func<int> maxPerGroup)
    {
        _google = new GoogleTranslateClient(http);
        _datamuse = new DatamuseClient(http);
        _maxPerGroup = maxPerGroup;
    }

    public async Task<LookupResult> LookupAsync(string text, LookupMode mode, CancellationToken ct)
    {
        var query = TextUtil.Clean(text);
        if (!TextUtil.ContainsLetter(query))
        {
            throw new TranslationException("Nothing to translate: the text contains no letters.");
        }

        var source = LanguageDetector.Detect(query);
        var target = source.Other();
        var main = await GoogleAsync(query, source, target, ct).ConfigureAwait(false);
        var isShort = TextUtil.IsShort(query);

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

        if (!isShort)
        {
            if (mode == LookupMode.Thesaurus)
            {
                result.Notes.Add("The thesaurus works on single words and short phrases. Select fewer words for synonyms.");
            }

            return result;
        }

        var max = Math.Clamp(_maxPerGroup(), 3, 50);

        var sourceTask = OptionalAsync<IReadOnlyList<WordGroup>>(
            () => SynonymsAsync(query, source, expand: mode == LookupMode.Thesaurus, main, max, ct),
            Array.Empty<WordGroup>(), result, "synonyms", ct);

        var primary = TextUtil.Clean(main.Translation);
        var wantTarget = mode == LookupMode.Translate
            && primary.Length > 0
            && TextUtil.WordCount(primary) <= 3
            && LanguageDetector.Detect(primary) == target
            && TextUtil.ComparisonKey(primary) != TextUtil.ComparisonKey(query);
        var targetTask = wantTarget
            ? OptionalAsync<IReadOnlyList<WordGroup>>(
                () => SynonymsAsync(primary, target, expand: false, known: null, max, ct),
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
        string word, Lang lang, bool expand, GoogleLookup? known, int max, CancellationToken ct)
    {
        var lookup = known ?? await GoogleAsync(word, lang, lang.Other(), ct).ConfigureAwait(false);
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

        if (expand)
        {
            // Thesaurus mode: also ask for the Hebrew translations of the top English meanings.
            var pivots = lookup.Dictionary
                .SelectMany(g => g.Terms.Take(2).Select(t => (Pos: g.PartOfSpeech, Word: t.Word)))
                .Take(4)
                .ToList();

            var tasks = pivots.Select(async p =>
            {
                try
                {
                    return (p.Pos, Lookup: (GoogleLookup?)await GoogleAsync(p.Word, Lang.English, Lang.Hebrew, ct).ConfigureAwait(false));
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    AppPaths.Log($"Pivot lookup failed for '{p.Word}'.", ex);
                    return (p.Pos, Lookup: (GoogleLookup?)null);
                }
            }).ToList();

            foreach (var (pos, pivot) in await Task.WhenAll(tasks).ConfigureAwait(false))
            {
                if (pivot == null)
                {
                    continue;
                }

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

    private async Task<GoogleLookup> GoogleAsync(string text, Lang source, Lang target, CancellationToken ct)
    {
        var key = $"{source.GoogleCode()}>{target.GoogleCode()}:{text.ToLowerInvariant()}";
        if (_cache.TryGetValue(key, out var hit))
        {
            return hit;
        }

        var lookup = await _google.LookupAsync(text, source, target, ct).ConfigureAwait(false);
        if (_cache.Count > 300)
        {
            _cache.Clear();
        }

        _cache[key] = lookup;
        return lookup;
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
