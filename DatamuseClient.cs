using System.Net.Http;
using System.Text.Json;

namespace Milon;

/// <summary>Free English thesaurus (https://www.datamuse.com/api/), no key required.</summary>
public sealed class DatamuseClient
{
    private readonly HttpClient _http;

    public DatamuseClient(HttpClient http)
    {
        _http = http;
    }

    /// <param name="relation">"syn" for synonyms, "ant" for antonyms.</param>
    public async Task<IReadOnlyList<DatamuseWord>> RelatedAsync(string relation, string word, int max, CancellationToken ct)
    {
        var url = $"https://api.datamuse.com/words?rel_{relation}={Uri.EscapeDataString(word)}&md=p&max={max}";
        var json = await _http.GetStringAsync(url, ct).ConfigureAwait(false);
        return Parse(json);
    }

    public static IReadOnlyList<DatamuseWord> Parse(string json)
    {
        var list = new List<DatamuseWord>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object
                || !item.TryGetProperty("word", out var w)
                || w.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(w.GetString()))
            {
                continue;
            }

            var pos = "";
            if (item.TryGetProperty("tags", out var tags) && tags.ValueKind == JsonValueKind.Array)
            {
                foreach (var tag in tags.EnumerateArray())
                {
                    if (tag.ValueKind == JsonValueKind.String && tag.GetString() is "n" or "v" or "adj" or "adv")
                    {
                        pos = tag.GetString()!;
                        break;
                    }
                }
            }

            list.Add(new DatamuseWord(w.GetString()!.Trim(), PartOfSpeechName(pos)));
        }

        return list;
    }

    /// <summary>Maps Datamuse tags to the part-of-speech names Google uses, so groups merge.</summary>
    public static string PartOfSpeechName(string tag) => tag switch
    {
        "n" => "noun",
        "v" => "verb",
        "adj" => "adjective",
        "adv" => "adverb",
        _ => "",
    };
}
