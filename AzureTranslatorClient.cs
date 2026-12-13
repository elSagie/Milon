using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Milon;

/// <summary>
/// Microsoft Azure AI Translator (https://learn.microsoft.com/azure/ai-services/translator/) with the user's own key.
/// The free F0 tier includes 2 million characters a month. Dictionary Lookup supports Hebrew⇄English.
/// </summary>
public sealed class AzureTranslatorClient
{
    private const string Endpoint = "https://api.cognitive.microsofttranslator.com";
    private readonly HttpClient _http;

    public AzureTranslatorClient(HttpClient http)
    {
        _http = http;
    }

    /// <param name="dictionary">Also request dictionary alternatives (single words and short phrases).</param>
    public async Task<ProviderLookup> LookupAsync(
        string text, Lang source, Lang target, string key, string? region, bool dictionary, CancellationToken ct)
    {
        var query = $"api-version=3.0&from={source.IsoCode()}&to={target.IsoCode()}";
        var translateTask = PostAsync($"{Endpoint}/translate?{query}", text, key, region, ct);
        var lookupTask = dictionary
            ? PostAsync($"{Endpoint}/dictionary/lookup?{query}", text, key, region, ct)
            : Task.FromResult<string?>(null);

        var translation = ParseTranslation(await translateTask.ConfigureAwait(false) ?? "[]");
        IReadOnlyList<DictionaryGroup> groups = Array.Empty<DictionaryGroup>();
        try
        {
            if (await lookupTask.ConfigureAwait(false) is { } json)
            {
                groups = ParseDictionary(json);
            }
        }
        catch (Exception ex) when (ex is TranslationException or JsonException && !ct.IsCancellationRequested)
        {
            AppPaths.Log($"Azure dictionary lookup failed for '{text}'.", ex);
        }

        return new ProviderLookup
        {
            Providers = new[] { SourceNames.Azure },
            Translation = translation,
            Dictionary = groups,
        };
    }

    /// <summary>Translates "hello" to check the key and region; returns null when they work, else the error.</summary>
    public async Task<string?> TestAsync(string key, string? region, CancellationToken ct)
    {
        try
        {
            var r = await LookupAsync("hello", Lang.English, Lang.Hebrew, key, region, dictionary: false, ct).ConfigureAwait(false);
            return r.Translation.Length > 0 ? null : "Azure Translator returned an empty translation.";
        }
        catch (TranslationException ex)
        {
            return ex.Message;
        }
    }

    private async Task<string?> PostAsync(string url, string text, string key, string? region, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(new[] { new { Text = text } }), Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Ocp-Apim-Subscription-Key", key.Trim());
        if (!string.IsNullOrWhiteSpace(region) && !region.Trim().Equals("global", StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.Add("Ocp-Apim-Subscription-Region", region.Trim());
        }

        try
        {
            using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return body;
            }

            var message = ErrorMessage(body);
            throw response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => new RateLimitedException("Azure Translator is limiting requests (free-tier quota)."),
                HttpStatusCode.Unauthorized => new TranslationException(
                    "Azure Translator rejected the key. Check the key and region in Settings." + (message == null ? "" : $" ({message})")),
                HttpStatusCode.Forbidden => new RateLimitedException(
                    "Azure Translator refused the request (quota used up or no access)." + (message == null ? "" : $" ({message})")),
                _ => new TranslationException($"Azure Translator returned HTTP {(int)response.StatusCode}." + (message == null ? "" : $" {message}")),
            };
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
            throw new TranslationException("Could not reach Azure Translator.", ex);
        }
    }

    public static string ParseTranslation(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return "";
        }

        var sb = new StringBuilder();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            foreach (var t in JsonUtil.Objects(item, "translations"))
            {
                sb.Append(JsonUtil.Str(t, "text"));
                break;
            }
        }

        return sb.ToString().Trim();
    }

    public static IReadOnlyList<DictionaryGroup> ParseDictionary(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var groups = new List<(string Pos, List<DictionaryTerm> Terms)>();
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<DictionaryGroup>();
        }

        var baseForm = "";
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            baseForm = JsonUtil.Str(item, "displaySource") ?? baseForm;
            foreach (var t in JsonUtil.Objects(item, "translations"))
            {
                var word = JsonUtil.Str(t, "displayTarget") ?? JsonUtil.Str(t, "normalizedTarget");
                if (word == null)
                {
                    continue;
                }

                var pos = PartOfSpeech(JsonUtil.Str(t, "posTag"));
                var back = JsonUtil.Objects(t, "backTranslations")
                    .Select(b => JsonUtil.Str(b, "displayText") ?? JsonUtil.Str(b, "normalizedText"))
                    .OfType<string>()
                    .ToList();
                var group = groups.FirstOrDefault(g => g.Pos == pos).Terms;
                if (group == null)
                {
                    group = new List<DictionaryTerm>();
                    groups.Add((pos, group));
                }

                group.Add(new DictionaryTerm(word, back, JsonUtil.Num(t, "confidence")));
            }
        }

        return groups.Select(g => new DictionaryGroup(g.Pos, baseForm, g.Terms)).ToList();
    }

    private static string PartOfSpeech(string? tag) => tag?.ToUpperInvariant() switch
    {
        "ADJ" => "adjective",
        "ADV" => "adverb",
        "CONJ" => "conjunction",
        "DET" => "determiner",
        "MODAL" or "VERB" => "verb",
        "NOUN" => "noun",
        "PREP" => "preposition",
        "PRON" => "pronoun",
        _ => "",
    };

    private static string? ErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return JsonUtil.Object(doc.RootElement, "error") is { } error ? JsonUtil.Str(error, "message") : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
