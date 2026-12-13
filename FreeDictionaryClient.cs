using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Milon;

/// <summary>
/// Wiktionary data through https://freedictionaryapi.com (free, no key, 1,000 requests/hour per IP).
/// Hebrew entries have English glosses (a Hebrew→English dictionary); English entries have definitions,
/// synonyms, antonyms and, with translations=true, Hebrew translations.
/// Content is CC BY-SA, so the popup links back to the Wiktionary page.
/// </summary>
public sealed class FreeDictionaryClient
{
    private const string Endpoint = "https://freedictionaryapi.com/api/v1/entries";
    private const string HebrewPrefixes = "בהולמשכ";
    private static readonly Regex Parens = new(@"\([^()]*\)", RegexOptions.Compiled);
    private static readonly Regex Quoted = new("[“\"]([^”\"]+)[”\"]", RegexOptions.Compiled);
    // "to-infinitive of הָלַךְ (halákh)", "defective spelling of סיפר", "plural of ...".
    private static readonly Regex FormOf = new(@"\bof\s+(?<lemma>[\u05D0-\u05EA][\u0591-\u05C7\u05D0-\u05EA\u05F3\u05F4]*)", RegexOptions.Compiled);
    private readonly HttpClient _http;

    public FreeDictionaryClient(HttpClient http)
    {
        _http = http;
    }

    public static string BuildUrl(string word, Lang lang) =>
        $"{Endpoint}/{lang.IsoCode()}/{Uri.EscapeDataString(word)}" + (lang == Lang.English ? "?translations=true" : "");

    /// <summary>Null when Wiktionary has no entry. Tries the base form for Hebrew inflections and prefixes.</summary>
    public async Task<ProviderLookup?> LookupAsync(string word, Lang lang, CancellationToken ct)
    {
        var first = await FetchAsync(word, lang, ct).ConfigureAwait(false);
        if (first.Lookup is { Translation.Length: > 0 } || first.Lookup is { Definitions.Count: > 0 })
        {
            return first.Lookup;
        }

        // One more request at most: the lemma of an inflected form, a word without its prefix, or lower case.
        string? retry = null;
        if (lang == Lang.Hebrew)
        {
            var plain = TextUtil.StripNiqqud(word);
            if (first.Lemma != null && first.Lemma != plain)
            {
                retry = first.Lemma;
            }
            else if (first.Lookup == null && !plain.Contains(' ') && plain.Length >= 4 && HebrewPrefixes.Contains(plain[0]))
            {
                retry = plain[1..];
            }
        }
        else if (first.Lookup == null && word != word.ToLowerInvariant())
        {
            retry = word.ToLowerInvariant();
        }

        if (retry == null)
        {
            return first.Lookup;
        }

        var second = await FetchAsync(retry, lang, ct).ConfigureAwait(false);
        return second.Lookup ?? first.Lookup;
    }

    private async Task<(ProviderLookup? Lookup, string? Lemma)> FetchAsync(string word, Lang lang, CancellationToken ct)
    {
        string json;
        try
        {
            using var response = await _http.GetAsync(BuildUrl(word, lang), ct).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (null, null);
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new RateLimitedException("The Wiktionary dictionary is limiting requests.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new TranslationException($"The Wiktionary dictionary returned HTTP {(int)response.StatusCode}.");
            }

            json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        }
        catch (TranslationException)
        {
            throw;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new TranslationException("Could not reach the Wiktionary dictionary.", ex);
        }

        try
        {
            var lookup = Parse(json, lang, out var lemma);
            return (lookup, lemma);
        }
        catch (JsonException ex)
        {
            throw new TranslationException("The Wiktionary dictionary returned an unexpected response.", ex);
        }
    }

    /// <param name="lemma">For an inflected Hebrew form without its own glosses: the base word to look up instead.</param>
    public static ProviderLookup? Parse(string json, Lang lang, out string? lemma)
    {
        lemma = null;
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var code = lang.IsoCode();
        var entries = JsonUtil.Objects(root, "entries")
            .Where(e => JsonUtil.Object(e, "language") is { } l && JsonUtil.Str(l, "code") == code)
            .ToList();
        if (entries.Count == 0)
        {
            return null;
        }

        // Proper names ("a male given name") only when nothing else is known.
        if (entries.Any(e => JsonUtil.Str(e, "partOfSpeech") != "name"))
        {
            entries.RemoveAll(e => JsonUtil.Str(e, "partOfSpeech") == "name");
        }

        var url = JsonUtil.Object(root, "source") is { } source ? JsonUtil.Str(source, "url") : null;
        return lang == Lang.Hebrew ? ParseHebrew(entries, url, out lemma) : ParseEnglish(entries, url);
    }

    private static ProviderLookup ParseHebrew(List<JsonElement> entries, string? url, out string? lemma)
    {
        lemma = null;
        var dictionary = new List<DictionaryGroup>();
        var synonyms = new List<WordGroup>();
        string? romanization = null;

        foreach (var entry in entries)
        {
            var pos = JsonUtil.Str(entry, "partOfSpeech") ?? "";
            var glosses = new List<string>();
            foreach (var sense in JsonUtil.Objects(entry, "senses"))
            {
                var found = ExtractGlosses(JsonUtil.Str(sense, "definition") ?? "", glosses);
                lemma ??= found;
            }

            var words = JsonUtil.Objects(entry, "senses").SelectMany(s => JsonUtil.Strings(s, "synonyms"))
                .Concat(JsonUtil.Strings(entry, "synonyms"))
                .ToList();
            if (words.Count > 0)
            {
                synonyms.Add(new WordGroup(pos, words));
            }

            var unique = glosses.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (unique.Count == 0)
            {
                continue;
            }

            var forms = JsonUtil.Objects(entry, "forms").ToList();
            romanization ??= forms.Where(f => JsonUtil.Strings(f, "tags").Contains("romanization")).Select(f => JsonUtil.Str(f, "word")).FirstOrDefault();
            var canonical = forms.Where(f => JsonUtil.Strings(f, "tags").Contains("canonical")).Select(f => JsonUtil.Str(f, "word")).FirstOrDefault() ?? "";
            dictionary.Add(new DictionaryGroup(pos, canonical,
                unique.Select(g => new DictionaryTerm(g, Array.Empty<string>(), 0)).ToList()));
        }

        return new ProviderLookup
        {
            Providers = new[] { SourceNames.Wiktionary },
            SourceUrl = url,
            Translation = dictionary.FirstOrDefault()?.Terms[0].Word ?? "",
            SourceTransliteration = romanization,
            Dictionary = dictionary,
            Synsets = synonyms,
        };
    }

    private static ProviderLookup ParseEnglish(List<JsonElement> entries, string? url)
    {
        var dictionary = new List<DictionaryGroup>();
        var synonyms = new List<WordGroup>();
        var definitions = new List<DefinitionGroup>();

        foreach (var entry in entries)
        {
            var pos = JsonUtil.Str(entry, "partOfSpeech") ?? "";
            var senses = JsonUtil.Objects(entry, "senses").ToList();

            var terms = new List<DictionaryTerm>();
            var seen = new HashSet<string>();
            foreach (var sense in senses)
            {
                var meaning = Shorten(JsonUtil.Str(sense, "definition"));
                foreach (var t in JsonUtil.Objects(sense, "translations"))
                {
                    var word = JsonUtil.Str(t, "word");
                    if (word != null
                        && JsonUtil.Object(t, "language") is { } l && JsonUtil.Str(l, "code") == "he"
                        && word.Any(TextUtil.IsHebrewLetter)
                        && seen.Add(TextUtil.ComparisonKey(word)))
                    {
                        terms.Add(new DictionaryTerm(word, meaning == null ? Array.Empty<string>() : new[] { meaning }, 0));
                    }
                }
            }

            if (terms.Count > 0)
            {
                dictionary.Add(new DictionaryGroup(pos, "", terms));
            }

            // Sense-level synonyms are the most relevant; long idioms ("happy as a clam") are dropped.
            var words = senses.SelectMany(s => JsonUtil.Strings(s, "synonyms"))
                .Concat(JsonUtil.Strings(entry, "synonyms"))
                .Where(w => TextUtil.WordCount(w) <= 3)
                .ToList();
            if (words.Count > 0)
            {
                synonyms.Add(new WordGroup(pos, words));
            }

            var defs = senses
                .Select(s => (Gloss: JsonUtil.Str(s, "definition"), Example: JsonUtil.Strings(s, "examples").FirstOrDefault()))
                .Where(d => d.Gloss != null)
                .Take(4)
                .Select(d => new DefinitionEntry(d.Gloss!, d.Example))
                .ToList();
            if (defs.Count > 0 && definitions.Count < 3)
            {
                definitions.Add(new DefinitionGroup(pos, defs));
            }
        }

        return new ProviderLookup
        {
            Providers = new[] { SourceNames.Wiktionary },
            SourceUrl = url,
            Translation = dictionary.FirstOrDefault()?.Terms[0].Word ?? "",
            Dictionary = dictionary,
            Synsets = synonyms,
            Definitions = definitions,
        };
    }

    /// <summary>Adds the English glosses of one Hebrew sense; returns the base word of a form-of definition.</summary>
    internal static string? ExtractGlosses(string definition, List<string> glosses)
    {
        var def = definition.Trim();
        var formOf = FormOf.Match(def);
        if (formOf.Success)
        {
            // "First-person singular past (suffix conjugation) of הָלַךְ (halákh): (I) went, was going, etc."
            var colon = def.IndexOf(':', formOf.Index);
            if (colon >= 0)
            {
                AddGlosses(def[(colon + 1)..], glosses);
            }
            else if (Quoted.Match(def) is { Success: true } quoted)
            {
                // "defective spelling of סיפר (“to tell”)."
                AddGlosses(quoted.Groups[1].Value, glosses);
            }

            return TextUtil.StripNiqqud(formOf.Groups["lemma"].Value);
        }

        if (!def.Any(TextUtil.IsHebrewLetter))
        {
            AddGlosses(def, glosses);
        }

        return null;
    }

    private static void AddGlosses(string text, List<string> glosses)
    {
        // "(uncountable, formal) well-being, welfare" -> "well-being", "welfare".
        var plain = Parens.Replace(Parens.Replace(text, ""), "").Replace("etc.", "");
        foreach (var part in plain.Split(',', ';'))
        {
            var gloss = part.Trim().Trim('.', ':', ' ');
            if (gloss.Length > 0 && TextUtil.WordCount(gloss) <= 5 && !gloss.Any(TextUtil.IsHebrewLetter))
            {
                glosses.Add(gloss);
            }
        }
    }

    private static string? Shorten(string? text)
    {
        if (text == null)
        {
            return null;
        }

        var plain = Parens.Replace(text, "").Trim().TrimEnd('.');
        return plain.Length <= 60 ? plain : plain[..57].TrimEnd() + "…";
    }
}
