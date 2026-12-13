using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Milon;

/// <summary>
/// Wiktionary data through https://freedictionaryapi.com (free, no key, 1,000 requests/hour per IP).
/// Entries of other languages have English glosses (a foreign→English dictionary); English entries have definitions,
/// synonyms, antonyms and, with translations=true, translations into other languages.
/// Content is CC BY-SA, so the popup links back to the Wiktionary page.
/// </summary>
public sealed class FreeDictionaryClient
{
    private const string Endpoint = "https://freedictionaryapi.com/api/v1/entries";
    private const string HebrewPrefixes = "בהולמשכ";
    private static readonly Regex Parens = new(@"\([^()]*\)", RegexOptions.Compiled);
    private static readonly Regex Quoted = new("[“\"]([^”\"]+)[”\"]", RegexOptions.Compiled);
    // "to-infinitive of הָלַךְ (halákh)", "defective spelling of סיפר", "plural of casa".
    private static readonly Regex FormOf = new(@"\bof\s+(?<lemma>[^\s(),.:;“”""]+)", RegexOptions.Compiled);
    // A form-of definition names the kind of form before "of"; "a type of bird" is a gloss, not a form.
    private static readonly Regex FormWord = new(
        @"\b(plural|singular|form|inflection|spelling|participle|infinitive|conjugation|feminine|masculine|gerund|tense|person|"
        + @"superlative|comparative|diminutive|augmentative|variant|imperative|subjunctive|indicative|construct|possessive|"
        + @"genitive|dative|accusative|nominative|vocative|instrumental|locative|ablative|romanization|abbreviation|alternative|misspelling)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly HttpClient _http;

    public FreeDictionaryClient(HttpClient http)
    {
        _http = http;
    }

    public static string BuildUrl(string word, Lang lang) =>
        $"{Endpoint}/{lang.WikiId}/{Uri.EscapeDataString(word)}" + (lang == Lang.English ? "?translations=true" : "");

    /// <summary>Null when Wiktionary has no entry. Tries the base form of inflections (and Hebrew prefixes).</summary>
    /// <param name="target">For English words: the language of the translations to keep.</param>
    public async Task<ProviderLookup?> LookupAsync(string word, Lang lang, CancellationToken ct, Lang? target = null)
    {
        target ??= Lang.Hebrew;
        var first = await FetchAsync(word, lang, target, ct).ConfigureAwait(false);
        if (first.Lookup is { Translation.Length: > 0 } || first.Lookup is { Definitions.Count: > 0 })
        {
            return first.Lookup;
        }

        // One more request at most: the lemma of an inflected form, a word without its prefix, or lower case.
        string? retry = null;
        var plain = lang == Lang.Hebrew ? TextUtil.StripNiqqud(word) : word;
        if (first.Lemma != null && first.Lemma != plain)
        {
            retry = first.Lemma;
        }
        else if (lang == Lang.Hebrew && first.Lookup == null && !plain.Contains(' ') && plain.Length >= 4 && HebrewPrefixes.Contains(plain[0]))
        {
            retry = plain[1..];
        }
        else if (first.Lookup == null && word != word.ToLowerInvariant())
        {
            retry = word.ToLowerInvariant();
        }

        if (retry == null)
        {
            return first.Lookup;
        }

        var second = await FetchAsync(retry, lang, target, ct).ConfigureAwait(false);
        return second.Lookup ?? first.Lookup;
    }

    private async Task<(ProviderLookup? Lookup, string? Lemma)> FetchAsync(string word, Lang lang, Lang target, CancellationToken ct)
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
                throw new RateLimitedException(L.T("The Wiktionary dictionary is limiting requests."));
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new TranslationException(L.F("The Wiktionary dictionary returned HTTP {0}.", (int)response.StatusCode));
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
            throw new TranslationException(L.T("Could not reach the Wiktionary dictionary."), ex);
        }

        try
        {
            var lookup = Parse(json, lang, out var lemma, target);
            return (lookup, lemma);
        }
        catch (JsonException ex)
        {
            throw new TranslationException(L.T("The Wiktionary dictionary returned an unexpected response."), ex);
        }
    }

    /// <param name="lemma">For an inflected form without its own glosses: the base word to look up instead.</param>
    /// <param name="target">For English entries: the language of the translations to keep (Hebrew if not given).</param>
    public static ProviderLookup? Parse(string json, Lang lang, out string? lemma, Lang? target = null)
    {
        lemma = null;
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var code = lang.WikiId;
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
        return lang == Lang.English ? ParseEnglish(entries, url, target ?? Lang.Hebrew) : ParseForeign(entries, url, lang, out lemma);
    }

    private static ProviderLookup ParseForeign(List<JsonElement> entries, string? url, Lang lang, out string? lemma)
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
                var found = ExtractGlosses(JsonUtil.Str(sense, "definition") ?? "", glosses, lang);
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

    private static ProviderLookup ParseEnglish(List<JsonElement> entries, string? url, Lang target)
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
                        && JsonUtil.Object(t, "language") is { } l && JsonUtil.Str(l, "code") == target.WikiId
                        && (target.Script == Script.Latin || HasForeignLetter(word, target))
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
    internal static string? ExtractGlosses(string definition, List<string> glosses) => ExtractGlosses(definition, glosses, Lang.Hebrew);

    /// <summary>Adds the English glosses of one sense of a non-English word; returns the base word of a form-of definition.</summary>
    internal static string? ExtractGlosses(string definition, List<string> glosses, Lang lang)
    {
        var def = definition.Trim();
        var formOf = FindFormOf(def, lang);
        if (formOf != null)
        {
            // "First-person singular past (suffix conjugation) of הָלַךְ (halákh): (I) went, was going, etc."
            var colon = def.IndexOf(':', formOf.Index);
            if (colon >= 0)
            {
                AddGlosses(def[(colon + 1)..], glosses, lang);
            }
            else if (Quoted.Match(def) is { Success: true } quoted)
            {
                // "defective spelling of סיפר (“to tell”)."
                AddGlosses(quoted.Groups[1].Value, glosses, lang);
            }

            var lemma = formOf.Groups["lemma"].Value;
            return lang == Lang.Hebrew ? TextUtil.StripNiqqud(lemma) : lemma;
        }

        if (!HasForeignLetter(def, lang))
        {
            AddGlosses(def, glosses, lang);
        }

        return null;
    }

    /// <summary>"... of &lt;word&gt;" where the word is in the language's own script, or follows a form name ("plural of casa").</summary>
    private static Match? FindFormOf(string def, Lang lang)
    {
        foreach (Match m in FormOf.Matches(def))
        {
            var lemma = m.Groups["lemma"].Value;
            if (lang.Script != Script.Latin ? HasForeignLetter(lemma, lang) : FormWord.IsMatch(def[..m.Index]))
            {
                return m;
            }
        }

        return null;
    }

    /// <summary>Letters of a non-Latin language's script (kanji count for Japanese).</summary>
    private static bool HasForeignLetter(string text, Lang lang) =>
        lang.Script != Script.Latin && text.Any(c => char.IsLetter(c) && lang.Writes(ScriptDetector.Of(c)));

    private static void AddGlosses(string text, List<string> glosses, Lang lang)
    {
        // "(uncountable, formal) well-being, welfare" -> "well-being", "welfare".
        var plain = Parens.Replace(Parens.Replace(text, ""), "").Replace("etc.", "");
        foreach (var part in plain.Split(',', ';'))
        {
            var gloss = part.Trim().Trim('.', ':', ' ');
            if (gloss.Length > 0 && TextUtil.WordCount(gloss) <= 5 && !HasForeignLetter(gloss, lang))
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
