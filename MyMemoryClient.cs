using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Milon;

/// <summary>
/// MyMemory translation API (https://mymemory.translated.net/doc/spec.php): free, no key.
/// 5,000 characters/day anonymously, 50,000/day when an e-mail address is sent with the request.
/// </summary>
public sealed class MyMemoryClient
{
    private const string Endpoint = "https://api.mymemory.translated.net/get";
    // MyMemory rejects queries over 500 bytes (UTF-8); Hebrew uses 2 bytes per letter, Chinese and Hindi 3.
    private const int MaxBytes = 480;
    private readonly HttpClient _http;

    public MyMemoryClient(HttpClient http)
    {
        _http = http;
    }

    public static string BuildUrl(string text, Lang source, Lang target, string? email) =>
        $"{Endpoint}?q={Uri.EscapeDataString(text)}&langpair={source.IsoCode()}|{target.IsoCode()}"
        + (string.IsNullOrWhiteSpace(email) ? "" : $"&de={Uri.EscapeDataString(email.Trim())}");

    public async Task<string> TranslateAsync(string text, Lang source, Lang target, string? email, CancellationToken ct) =>
        (await TranslateDetectAsync(text, source, target, email, ct).ConfigureAwait(false)).Text;

    /// <summary>The translation, plus the language MyMemory detected when the source is <see cref="Lang.Auto"/>.</summary>
    public async Task<(string Text, string? Detected)> TranslateDetectAsync(string text, Lang source, Lang target, string? email, CancellationToken ct)
    {
        var parts = new List<string>();
        string? detected = null;
        foreach (var chunk in Chunk(text))
        {
            var (part, language) = await TranslateChunkAsync(chunk, source, target, email, ct).ConfigureAwait(false);
            parts.Add(part);
            detected ??= language;
        }

        return (string.Join(" ", parts.Where(p => p.Length > 0)), detected);
    }

    private async Task<(string Text, string? Detected)> TranslateChunkAsync(string text, Lang source, Lang target, string? email, CancellationToken ct)
    {
        string json;
        try
        {
            using var response = await _http.GetAsync(BuildUrl(text, source, target, email), ct).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new RateLimitedException(L.T("MyMemory's free daily translation quota is used up."));
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new TranslationException(L.F("MyMemory returned HTTP {0}.", (int)response.StatusCode));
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
            throw new TranslationException(L.T("Could not reach MyMemory."), ex);
        }

        try
        {
            return (Parse(json, text), ParseDetectedLanguage(json));
        }
        catch (JsonException ex)
        {
            throw new TranslationException(L.T("MyMemory returned an unexpected response."), ex);
        }
    }

    /// <summary>"responseData.detectedLanguage" ("ru"), sent when the language pair starts with "Autodetect".</summary>
    public static string? ParseDetectedLanguage(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return JsonUtil.Object(doc.RootElement, "responseData") is { } data ? JsonUtil.Str(data, "detectedLanguage") : null;
    }

    /// <param name="query">The text that was sent; a period MyMemory adds to a single word is removed.</param>
    public static string Parse(string json, string query)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var status = JsonUtil.Str(root, "responseStatus") ?? "200";
        var text = JsonUtil.Object(root, "responseData") is { } data ? JsonUtil.Str(data, "translatedText") : null;

        if (JsonUtil.Bool(root, "quotaFinished") || status == "429"
            || (text != null && text.StartsWith("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase)))
        {
            throw new RateLimitedException(L.T("MyMemory's free daily translation quota is used up."));
        }

        if (status != "200" || text == null)
        {
            var details = JsonUtil.Str(root, "responseDetails");
            throw new TranslationException(L.T("MyMemory could not translate the text.") + (details == null ? "" : $" ({details})"));
        }

        text = WebUtility.HtmlDecode(text).Trim();
        if (!query.TrimEnd().EndsWith('.') && text.EndsWith('.') && !text.EndsWith(".."))
        {
            text = text[..^1].TrimEnd();
        }

        return text;
    }

    /// <summary>Splits text at sentence ends (or spaces) into pieces MyMemory accepts.</summary>
    internal static IReadOnlyList<string> Chunk(string text)
    {
        var chunks = new List<string>();
        var rest = text.Trim();
        while (rest.Length > 0)
        {
            if (Encoding.UTF8.GetByteCount(rest) <= MaxBytes)
            {
                chunks.Add(rest);
                break;
            }

            var cut = 0;
            var bytes = 0;
            var lastSentence = -1;
            var lastSpace = -1;
            for (var i = 0; i < rest.Length; i++)
            {
                bytes += Encoding.UTF8.GetByteCount(rest.AsSpan(i, 1));
                if (bytes > MaxBytes)
                {
                    break;
                }

                cut = i + 1;
                if (rest[i] is '.' or '!' or '?' or '\n')
                {
                    lastSentence = i + 1;
                }
                else if (rest[i] == ' ')
                {
                    lastSpace = i + 1;
                }
            }

            var end = lastSentence > 0 ? lastSentence : lastSpace > 0 ? lastSpace : cut;
            chunks.Add(rest[..end].Trim());
            rest = rest[end..].TrimStart();
        }

        return chunks;
    }
}
