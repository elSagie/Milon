using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Milon;

/// <summary>
/// Client for Google Translate's free "gtx" endpoint (the one used by the Translate browser widgets).
/// One request returns the translation plus dictionary entries (dt=bd), synonyms (dt=ss),
/// definitions (dt=md), transliteration (dt=rm) and spelling correction (dt=qca, "Did you mean").
/// </summary>
public sealed class GoogleTranslateClient
{
    private const string Endpoint = "https://translate.googleapis.com/translate_a/single";
    private static readonly Regex HtmlTags = new("<[^>]+>", RegexOptions.Compiled);
    private readonly HttpClient _http;

    public GoogleTranslateClient(HttpClient http)
    {
        _http = http;
    }

    public static string BuildUrl(string text, Lang source, Lang target) =>
        $"{Endpoint}?client=gtx&dj=1&ie=UTF-8&oe=UTF-8&hl=en&dt=t&dt=bd&dt=ss&dt=md&dt=rm&dt=qca"
        + $"&sl={source.GoogleCode()}&tl={target.GoogleCode()}&q={Uri.EscapeDataString(text)}";

    public async Task<ProviderLookup> LookupAsync(string text, Lang source, Lang target, CancellationToken ct)
    {
        string json;
        try
        {
            using var response = await _http.GetAsync(BuildUrl(text, source, target), ct).ConfigureAwait(false);
            // 429 = too many requests; Google's "unusual traffic" page can also come back as 503.
            if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
            {
                throw new RateLimitedException(L.T("Google Translate is temporarily limiting requests. Please wait a minute and try again."));
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new TranslationException(L.F("Google Translate returned HTTP {0}.", (int)response.StatusCode));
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
            throw new TranslationException(L.T("Could not reach Google Translate. Check your internet connection or proxy."), ex);
        }

        try
        {
            return Parse(json);
        }
        catch (JsonException ex)
        {
            throw new TranslationException(L.T("Google Translate returned an unexpected response."), ex);
        }
    }

    public static ProviderLookup Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Expected a JSON object.");
        }

        var translation = new StringBuilder();
        string? translit = null;
        string? sourceTranslit = null;
        foreach (var sentence in Items(root, "sentences"))
        {
            var trans = Str(sentence, "trans");
            if (trans != null)
            {
                translation.Append(trans);
            }

            translit ??= NonEmpty(Str(sentence, "translit"));
            sourceTranslit ??= NonEmpty(Str(sentence, "src_translit"));
        }

        var dictionary = new List<DictionaryGroup>();
        foreach (var group in Items(root, "dict"))
        {
            var terms = new List<DictionaryTerm>();
            foreach (var entry in Items(group, "entry"))
            {
                var word = NonEmpty(Str(entry, "word"));
                if (word != null)
                {
                    terms.Add(new DictionaryTerm(word, Strings(entry, "reverse_translation"), Num(entry, "score")));
                }
            }

            if (terms.Count == 0)
            {
                terms.AddRange(Strings(group, "terms").Select(t => new DictionaryTerm(t, Array.Empty<string>(), 0)));
            }

            if (terms.Count > 0)
            {
                dictionary.Add(new DictionaryGroup(Str(group, "pos") ?? "", Str(group, "base_form") ?? "", terms));
            }
        }

        var synsets = new List<WordGroup>();
        foreach (var group in Items(root, "synsets"))
        {
            var words = new List<string>();
            foreach (var entry in Items(group, "entry"))
            {
                words.AddRange(Strings(entry, "synonym"));
            }

            if (words.Count > 0)
            {
                synsets.Add(new WordGroup(Str(group, "pos") ?? "", words));
            }
        }

        var definitions = new List<DefinitionGroup>();
        foreach (var group in Items(root, "definitions"))
        {
            var entries = new List<DefinitionEntry>();
            foreach (var entry in Items(group, "entry"))
            {
                var gloss = NonEmpty(Str(entry, "gloss"));
                if (gloss == null)
                {
                    continue;
                }

                var example = NonEmpty(Str(entry, "example"));
                entries.Add(new DefinitionEntry(StripTags(gloss), example == null ? null : StripTags(example)));
            }

            if (entries.Count > 0)
            {
                definitions.Add(new DefinitionGroup(Str(group, "pos") ?? "", entries));
            }
        }

        string? spelling = null;
        if (root.TryGetProperty("spell", out var spell))
        {
            spelling = NonEmpty(Str(spell, "spell_res"));
        }

        return new ProviderLookup
        {
            Providers = new[] { SourceNames.Google },
            Translation = translation.ToString().Trim(),
            Transliteration = translit,
            SourceTransliteration = sourceTranslit,
            DetectedSource = Str(root, "src"),
            SpellingSuggestion = spelling,
            Dictionary = dictionary,
            Synsets = synsets,
            Definitions = definitions,
        };
    }

    private static string StripTags(string text) => WebUtility.HtmlDecode(HtmlTags.Replace(text, "")).Trim();

    private static IEnumerable<JsonElement> Items(JsonElement obj, string name)
    {
        if (obj.ValueKind == JsonValueKind.Object
            && obj.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object)
                {
                    yield return item;
                }
            }
        }
    }

    private static string? Str(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object
        && obj.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static double Num(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object
        && obj.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetDouble(out var d)
            ? d
            : 0;

    private static List<string> Strings(JsonElement obj, string name)
    {
        var list = new List<string>();
        if (obj.ValueKind == JsonValueKind.Object
            && obj.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && NonEmpty(item.GetString()) is { } s)
                {
                    list.Add(s);
                }
            }
        }

        return list;
    }

    private static string? NonEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
