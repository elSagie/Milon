using System.Globalization;
using System.IO;
using System.Text.Json;
#if WINDOWS
using System.Windows;
#endif

namespace Milon;

/// <summary>
/// UI strings. The English text is the key; translations live in embedded i18n\&lt;code&gt;.json files
/// ({"meta":{...},"strings":{"English":"translation"}}). Only the UI language is loaded at startup
/// (one small file, parsed once); a missing string falls back to English.
/// Run i18n\Update-Strings.ps1 after adding or changing strings.
/// </summary>
public static class L
{
    private const string ResourcePrefix = "Milon.i18n.";
    private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Tables = new(StringComparer.OrdinalIgnoreCase);
    private static IReadOnlyDictionary<string, string> _current = new Dictionary<string, string>();
    private static IReadOnlyList<Lang>? _available;

    /// <summary>The UI language.</summary>
    public static Lang Language { get; private set; } = Lang.English;

    public static bool IsRtl => Language.RightToLeft;

#if WINDOWS
    public static FlowDirection Flow => IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
#endif

    /// <summary>Culture for dates in the UI language (invariant for English, as before 2.0).</summary>
    public static CultureInfo Culture
    {
        get
        {
            if (Language == Lang.English)
            {
                return CultureInfo.InvariantCulture;
            }

            try
            {
                return CultureInfo.GetCultureInfo(Language.Code);
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }
    }

    /// <summary>Languages with a UI translation (English first).</summary>
    public static IReadOnlyList<Lang> Available => _available ??= ResourceCodes()
        .Select(Lang.Find)
        .OfType<Lang>()
        .Append(Lang.English)
        .Distinct()
        .OrderBy(l => l == Lang.English ? 0 : 1)
        .ThenBy(l => l.EnglishName, StringComparer.Ordinal)
        .ToList();

    /// <summary>Switches the UI language; unknown or untranslated languages fall back to English.</summary>
    public static void Use(string? code)
    {
        var lang = Lang.Find(code);
        if (lang == null || lang.IsAuto || lang == Lang.English || Table(lang) is not { } table)
        {
            Language = Lang.English;
            _current = new Dictionary<string, string>();
            return;
        }

        Language = lang;
        _current = table;
    }

    /// <summary>The UI text for an English string.</summary>
    public static string T(string english) =>
        _current.TryGetValue(english, out var text) && text.Length > 0 ? text : english;

    /// <summary>string.Format with a translated format string ("{0}" placeholders).</summary>
    public static string F(string english, params object?[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, T(english), args);
        }
        catch (FormatException)
        {
            return string.Format(CultureInfo.CurrentCulture, english, args);
        }
    }

    /// <summary>A string in a given language rather than the UI language (e.g. "also:" next to Hebrew words).</summary>
    public static string In(Lang lang, string english) =>
        lang != Lang.English && Table(lang) is { } table && table.TryGetValue(english, out var text) && text.Length > 0 ? text : english;

    /// <summary>Part-of-speech names from Google ("noun") and Wiktionary ("adj", "name").</summary>
    public static string PartOfSpeech(string pos) => pos.Trim().ToLowerInvariant() switch
    {
        "noun" => L.T("noun"),
        "verb" => L.T("verb"),
        "adjective" or "adj" => L.T("adjective"),
        "adverb" or "adv" => L.T("adverb"),
        "pronoun" => L.T("pronoun"),
        "preposition" or "prep" => L.T("preposition"),
        "conjunction" => L.T("conjunction"),
        "interjection" or "intj" => L.T("interjection"),
        "determiner" or "det" => L.T("determiner"),
        "article" => L.T("article"),
        "abbreviation" => L.T("abbreviation"),
        "phrase" => L.T("phrase"),
        "prefix" => L.T("prefix"),
        "suffix" => L.T("suffix"),
        "particle" => L.T("particle"),
        "numeral" or "num" => L.T("numeral"),
        "proper noun" or "name" => L.T("proper noun"),
        "other" => L.T("other"),
        _ => pos,
    };

#if WINDOWS
    /// <summary>MessageBox options that read right to left in Hebrew, Arabic and Urdu.</summary>
    public static MessageBoxOptions BoxOptions => IsRtl ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None;
#endif

    /// <summary>Codes of the embedded string tables ("he", "zh-CN"), excluding the English catalog.</summary>
    internal static IEnumerable<string> ResourceCodes() =>
        typeof(L).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal))
            .Select(n => n[ResourcePrefix.Length..^".json".Length])
            .Where(c => !c.Equals("en", StringComparison.OrdinalIgnoreCase));

    /// <summary>The raw table of one language (null if there is none), cached after the first use.</summary>
    internal static IReadOnlyDictionary<string, string>? Table(Lang lang) => Table(lang.Code);

    internal static IReadOnlyDictionary<string, string>? Table(string code)
    {
        lock (Tables)
        {
            if (Tables.TryGetValue(code, out var cached))
            {
                return cached;
            }

            IReadOnlyDictionary<string, string>? table = null;
            try
            {
                using var stream = typeof(L).Assembly.GetManifestResourceStream(ResourcePrefix + code + ".json");
                if (stream != null)
                {
                    table = Parse(stream);
                }
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                AppPaths.Log($"The UI strings for '{code}' could not be read.", ex);
            }

            if (table != null)
            {
                Tables[code] = table;
            }

            return table;
        }
    }

    internal static IReadOnlyDictionary<string, string> Parse(Stream stream)
    {
        using var doc = JsonDocument.Parse(stream);
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (JsonUtil.Object(doc.RootElement, "strings") is { } strings)
        {
            foreach (var p in strings.EnumerateObject())
            {
                if (p.Value.ValueKind == JsonValueKind.String)
                {
                    map[p.Name] = p.Value.GetString() ?? "";
                }
            }
        }

        return map;
    }
}
