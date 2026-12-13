using System.Globalization;

namespace Milon;

/// <summary>Writing systems Milon tells apart (to pick a font, a text direction and the likely language).</summary>
public enum Script
{
    Latin,
    Hebrew,
    Arabic,
    Thaana,
    Cyrillic,
    Greek,
    Armenian,
    Georgian,
    Han,
    Kana,
    Hangul,
    Devanagari,
    Bengali,
    Gurmukhi,
    Gujarati,
    Oriya,
    Tamil,
    Telugu,
    Kannada,
    Malayalam,
    Sinhala,
    Thai,
    Lao,
    Khmer,
    Myanmar,
    Ethiopic,
    Other,
}

/// <summary>
/// A language Google Translate supports. Instances are singletons from <see cref="All"/>, so == compares them.
/// <see cref="Auto"/> stands for "detect the language" and is not in the list.
/// </summary>
public sealed class Lang
{
    private static readonly Dictionary<string, Lang> ByCode = new(StringComparer.OrdinalIgnoreCase);

    private Lang(string code, string google, string azure, string english, string native, Script script, bool rtl, bool full)
    {
        Code = code;
        GoogleId = google;
        AzureId = azure;
        EnglishName = english;
        NativeName = native;
        Script = script;
        RightToLeft = rtl;
        FullSupport = full;
    }

    /// <summary>ISO 639 / BCP-47 code ("he", "zh-CN"), used by MyMemory and in settings.</summary>
    public string Code { get; }
    /// <summary>Google Translate code: Google still uses "iw" for Hebrew and "jw" for Javanese.</summary>
    public string GoogleId { get; }
    /// <summary>Azure Translator code ("zh-Hans", "nb", "fil"); empty for <see cref="Auto"/> (Azure detects by itself).</summary>
    public string AzureId { get; }
    public string EnglishName { get; }
    public string NativeName { get; }
    public Script Script { get; }
    public bool RightToLeft { get; }
    /// <summary>One of the top 20 spoken languages (or Hebrew): tuned detection, fonts and a UI translation.</summary>
    public bool FullSupport { get; }

    /// <summary>Wiktionary language code ("zh" for both Chinese variants).</summary>
    public string WikiId => Code.Split('-')[0];

    /// <summary>Short tag shown in the popup ("EN", "ZH", "ZH-TW").</summary>
    public string Tag => IsAuto ? "AUTO" : Code == "zh-TW" ? "ZH-TW" : WikiId.ToUpperInvariant();

    public bool IsAuto => ReferenceEquals(this, Auto);

    public static Lang Auto { get; } = new("auto", "auto", "", "Detect language", "", Script.Other, false, false);

    public static IReadOnlyList<Lang> All { get; }

    public static IReadOnlyList<Lang> FullySupported { get; }

    public static Lang English { get; }

    public static Lang Hebrew { get; }

    public static Lang Japanese { get; }

    static Lang()
    {
        const Script L = Script.Latin;
        // Code, Google code, Azure code (null = same), English name, native name, script, RTL, full support.
        var table = new (string Code, string? Google, string? Azure, string English, string Native, Script Script, bool Rtl, bool Full)[]
        {
            ("af", null, null, "Afrikaans", "Afrikaans", L, false, false),
            ("sq", null, null, "Albanian", "Shqip", L, false, false),
            ("am", null, null, "Amharic", "አማርኛ", Script.Ethiopic, false, false),
            ("ar", null, null, "Arabic", "العربية", Script.Arabic, true, true),
            ("hy", null, null, "Armenian", "Հայերեն", Script.Armenian, false, false),
            ("as", null, null, "Assamese", "অসমীয়া", Script.Bengali, false, false),
            ("ay", null, null, "Aymara", "Aymar aru", L, false, false),
            ("az", null, null, "Azerbaijani", "Azərbaycanca", L, false, false),
            ("bm", null, null, "Bambara", "Bamanankan", L, false, false),
            ("eu", null, null, "Basque", "Euskara", L, false, false),
            ("be", null, null, "Belarusian", "Беларуская", Script.Cyrillic, false, false),
            ("bn", null, null, "Bengali", "বাংলা", Script.Bengali, false, true),
            ("bho", null, null, "Bhojpuri", "भोजपुरी", Script.Devanagari, false, false),
            ("bs", null, null, "Bosnian", "Bosanski", L, false, false),
            ("bg", null, null, "Bulgarian", "Български", Script.Cyrillic, false, false),
            ("ca", null, null, "Catalan", "Català", L, false, false),
            ("ceb", null, null, "Cebuano", "Cebuano", L, false, false),
            ("ny", null, null, "Chichewa", "Chichewa", L, false, false),
            ("zh-CN", null, "zh-Hans", "Chinese (Simplified)", "简体中文", Script.Han, false, true),
            ("zh-TW", null, "zh-Hant", "Chinese (Traditional)", "繁體中文", Script.Han, false, false),
            ("co", null, null, "Corsican", "Corsu", L, false, false),
            ("hr", null, null, "Croatian", "Hrvatski", L, false, false),
            ("cs", null, null, "Czech", "Čeština", L, false, false),
            ("da", null, null, "Danish", "Dansk", L, false, false),
            ("dv", null, null, "Dhivehi", "ދިވެހި", Script.Thaana, true, false),
            ("doi", null, null, "Dogri", "डोगरी", Script.Devanagari, false, false),
            ("nl", null, null, "Dutch", "Nederlands", L, false, false),
            ("en", null, null, "English", "English", L, false, true),
            ("eo", null, null, "Esperanto", "Esperanto", L, false, false),
            ("et", null, null, "Estonian", "Eesti", L, false, false),
            ("ee", null, null, "Ewe", "Eʋegbe", L, false, false),
            ("tl", null, "fil", "Filipino", "Filipino", L, false, false),
            ("fi", null, null, "Finnish", "Suomi", L, false, false),
            ("fr", null, null, "French", "Français", L, false, true),
            ("fy", null, null, "Frisian", "Frysk", L, false, false),
            ("gl", null, null, "Galician", "Galego", L, false, false),
            ("ka", null, null, "Georgian", "ქართული", Script.Georgian, false, false),
            ("de", null, null, "German", "Deutsch", L, false, true),
            ("el", null, null, "Greek", "Ελληνικά", Script.Greek, false, false),
            ("gn", null, null, "Guarani", "Avañe'ẽ", L, false, false),
            ("gu", null, null, "Gujarati", "ગુજરાતી", Script.Gujarati, false, false),
            ("ht", null, null, "Haitian Creole", "Kreyòl ayisyen", L, false, false),
            ("ha", null, null, "Hausa", "Hausa", L, false, false),
            ("haw", null, null, "Hawaiian", "ʻŌlelo Hawaiʻi", L, false, false),
            ("he", "iw", null, "Hebrew", "עברית", Script.Hebrew, true, true),
            ("hi", null, null, "Hindi", "हिन्दी", Script.Devanagari, false, true),
            ("hmn", null, "mww", "Hmong", "Hmoob", L, false, false),
            ("hu", null, null, "Hungarian", "Magyar", L, false, false),
            ("is", null, null, "Icelandic", "Íslenska", L, false, false),
            ("ig", null, null, "Igbo", "Igbo", L, false, false),
            ("ilo", null, null, "Ilocano", "Ilokano", L, false, false),
            ("id", null, null, "Indonesian", "Bahasa Indonesia", L, false, true),
            ("ga", null, null, "Irish", "Gaeilge", L, false, false),
            ("it", null, null, "Italian", "Italiano", L, false, true),
            ("ja", null, null, "Japanese", "日本語", Script.Kana, false, true),
            ("jv", "jw", null, "Javanese", "Basa Jawa", L, false, false),
            ("kn", null, null, "Kannada", "ಕನ್ನಡ", Script.Kannada, false, false),
            ("kk", null, null, "Kazakh", "Қазақ тілі", Script.Cyrillic, false, false),
            ("km", null, null, "Khmer", "ខ្មែរ", Script.Khmer, false, false),
            ("rw", null, null, "Kinyarwanda", "Kinyarwanda", L, false, false),
            ("gom", null, null, "Konkani", "कोंकणी", Script.Devanagari, false, false),
            ("ko", null, null, "Korean", "한국어", Script.Hangul, false, true),
            ("kri", null, null, "Krio", "Krio", L, false, false),
            ("ku", null, "kmr", "Kurdish (Kurmanji)", "Kurdî", L, false, false),
            ("ckb", null, "ku", "Kurdish (Sorani)", "کوردی", Script.Arabic, true, false),
            ("ky", null, null, "Kyrgyz", "Кыргызча", Script.Cyrillic, false, false),
            ("lo", null, null, "Lao", "ລາວ", Script.Lao, false, false),
            ("la", null, null, "Latin", "Latina", L, false, false),
            ("lv", null, null, "Latvian", "Latviešu", L, false, false),
            ("ln", null, null, "Lingala", "Lingála", L, false, false),
            ("lt", null, null, "Lithuanian", "Lietuvių", L, false, false),
            ("lg", null, null, "Luganda", "Luganda", L, false, false),
            ("lb", null, null, "Luxembourgish", "Lëtzebuergesch", L, false, false),
            ("mk", null, null, "Macedonian", "Македонски", Script.Cyrillic, false, false),
            ("mai", null, null, "Maithili", "मैथिली", Script.Devanagari, false, false),
            ("mg", null, null, "Malagasy", "Malagasy", L, false, false),
            ("ms", null, null, "Malay", "Bahasa Melayu", L, false, false),
            ("ml", null, null, "Malayalam", "മലയാളം", Script.Malayalam, false, false),
            ("mt", null, null, "Maltese", "Malti", L, false, false),
            ("mi", null, null, "Maori", "Te Reo Māori", L, false, false),
            ("mr", null, null, "Marathi", "मराठी", Script.Devanagari, false, true),
            ("lus", null, null, "Mizo", "Mizo ṭawng", L, false, false),
            ("mn", null, "mn-Cyrl", "Mongolian", "Монгол", Script.Cyrillic, false, false),
            ("my", null, null, "Myanmar (Burmese)", "မြန်မာ", Script.Myanmar, false, false),
            ("ne", null, null, "Nepali", "नेपाली", Script.Devanagari, false, false),
            ("no", null, "nb", "Norwegian", "Norsk", L, false, false),
            ("or", null, null, "Odia (Oriya)", "ଓଡ଼ିଆ", Script.Oriya, false, false),
            ("om", null, null, "Oromo", "Afaan Oromoo", L, false, false),
            ("ps", null, null, "Pashto", "پښتو", Script.Arabic, true, false),
            ("fa", null, null, "Persian", "فارسی", Script.Arabic, true, false),
            ("pl", null, null, "Polish", "Polski", L, false, false),
            ("pt", null, null, "Portuguese", "Português", L, false, true),
            ("pa", null, null, "Punjabi", "ਪੰਜਾਬੀ", Script.Gurmukhi, false, false),
            ("qu", null, null, "Quechua", "Runasimi", L, false, false),
            ("ro", null, null, "Romanian", "Română", L, false, false),
            ("ru", null, null, "Russian", "Русский", Script.Cyrillic, false, true),
            ("sm", null, null, "Samoan", "Gagana Samoa", L, false, false),
            ("sa", null, null, "Sanskrit", "संस्कृतम्", Script.Devanagari, false, false),
            ("gd", null, null, "Scots Gaelic", "Gàidhlig", L, false, false),
            ("nso", null, null, "Sepedi", "Sesotho sa Leboa", L, false, false),
            ("sr", null, "sr-Cyrl", "Serbian", "Српски", Script.Cyrillic, false, false),
            ("st", null, null, "Sesotho", "Sesotho", L, false, false),
            ("sn", null, null, "Shona", "chiShona", L, false, false),
            ("sd", null, null, "Sindhi", "سنڌي", Script.Arabic, true, false),
            ("si", null, null, "Sinhala", "සිංහල", Script.Sinhala, false, false),
            ("sk", null, null, "Slovak", "Slovenčina", L, false, false),
            ("sl", null, null, "Slovenian", "Slovenščina", L, false, false),
            ("so", null, null, "Somali", "Soomaali", L, false, false),
            ("es", null, null, "Spanish", "Español", L, false, true),
            ("su", null, null, "Sundanese", "Basa Sunda", L, false, false),
            ("sw", null, null, "Swahili", "Kiswahili", L, false, false),
            ("sv", null, null, "Swedish", "Svenska", L, false, false),
            ("tg", null, null, "Tajik", "Тоҷикӣ", Script.Cyrillic, false, false),
            ("ta", null, null, "Tamil", "தமிழ்", Script.Tamil, false, true),
            ("tt", null, null, "Tatar", "Татар", Script.Cyrillic, false, false),
            ("te", null, null, "Telugu", "తెలుగు", Script.Telugu, false, true),
            ("th", null, null, "Thai", "ไทย", Script.Thai, false, false),
            ("ti", null, null, "Tigrinya", "ትግርኛ", Script.Ethiopic, false, false),
            ("ts", null, null, "Tsonga", "Xitsonga", L, false, false),
            ("tr", null, null, "Turkish", "Türkçe", L, false, true),
            ("tk", null, null, "Turkmen", "Türkmençe", L, false, false),
            ("ak", null, null, "Twi (Akan)", "Twi", L, false, false),
            ("uk", null, null, "Ukrainian", "Українська", Script.Cyrillic, false, false),
            ("ur", null, null, "Urdu", "اردو", Script.Arabic, true, true),
            ("ug", null, null, "Uyghur", "ئۇيغۇرچە", Script.Arabic, true, false),
            ("uz", null, null, "Uzbek", "Oʻzbekcha", L, false, false),
            ("vi", null, null, "Vietnamese", "Tiếng Việt", L, false, true),
            ("cy", null, null, "Welsh", "Cymraeg", L, false, false),
            ("xh", null, null, "Xhosa", "isiXhosa", L, false, false),
            ("yi", null, null, "Yiddish", "ייִדיש", Script.Hebrew, true, false),
            ("yo", null, null, "Yoruba", "Yorùbá", L, false, false),
            ("zu", null, null, "Zulu", "isiZulu", L, false, false),
        };

        var all = new List<Lang>(table.Length);
        foreach (var t in table)
        {
            var lang = new Lang(t.Code, t.Google ?? t.Code, t.Azure ?? t.Code, t.English, t.Native, t.Script, t.Rtl, t.Full);
            all.Add(lang);
            ByCode[lang.Code] = lang;
            ByCode.TryAdd(lang.GoogleId, lang);
            ByCode.TryAdd(lang.AzureId, lang);
        }

        // Other spellings of the same languages (Windows cultures, Wiktionary, Azure).
        foreach (var (alias, code) in new[] { ("zh", "zh-CN"), ("zh-Hans", "zh-CN"), ("zh-Hant", "zh-TW"), ("zh-HK", "zh-TW"), ("nb", "no"), ("nn", "no"), ("fil", "tl") })
        {
            ByCode.TryAdd(alias, ByCode[code]);
        }

        All = all;
        FullySupported = all.Where(l => l.FullSupport).ToList();
        English = ByCode["en"];
        Hebrew = ByCode["he"];
        Japanese = ByCode["ja"];
    }

    /// <summary>The language for a code in any of the supported spellings ("he", "iw", "he-IL", "zh-Hans", "pt-BR"); null if unknown.</summary>
    public static Lang? Find(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        code = code.Trim();
        if (code.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return Auto;
        }

        if (ByCode.TryGetValue(code, out var lang))
        {
            return lang;
        }

        // "he-IL" → "he", "pt-BR" → "pt", "sr-Latn-RS" → "sr".
        var dash = code.IndexOf('-');
        return dash > 0 && ByCode.TryGetValue(code[..dash], out lang) ? lang : null;
    }

    /// <summary>The language of a Windows culture (e.g. the display language), or null.</summary>
    public static Lang? FromCulture(CultureInfo? culture)
    {
        if (culture == null || string.IsNullOrEmpty(culture.Name))
        {
            return null;
        }

        return Find(culture.Name) ?? Find(culture.TwoLetterISOLanguageName);
    }

    /// <summary>True for text in this script, e.g. Han characters for Japanese as well as Chinese.</summary>
    public bool Writes(Script script) => Script == script || (this == Japanese && script == Script.Han);

    public override string ToString() => Code;
}

public static class LangExtensions
{
    public static string GoogleCode(this Lang lang) => lang.GoogleId;

    /// <summary>ISO code ("he"), used by MyMemory; "Autodetect" asks MyMemory to detect the language.</summary>
    public static string IsoCode(this Lang lang) => lang.IsAuto ? "Autodetect" : lang.Code;

    /// <summary>The language's own name ("עברית", "Español").</summary>
    public static string DisplayName(this Lang lang) => lang.IsAuto ? L.T("Detected language") : lang.NativeName;

    public static bool IsRtl(this Lang lang) => lang.RightToLeft;
}

/// <summary>Finds the writing system of a text with one pass over its letters.</summary>
public static class ScriptDetector
{
    public static Script Of(char c) => c switch
    {
        (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') => Script.Latin,
        >= '\u00C0' and <= '\u02AF' => Script.Latin,
        >= '\u1E00' and <= '\u1EFF' => Script.Latin,
        >= '\u2C60' and <= '\u2C7F' => Script.Latin,
        >= '\uA720' and <= '\uA7FF' => Script.Latin,
        >= '\uFF21' and <= '\uFF5A' => Script.Latin,
        >= '\u0370' and <= '\u03FF' => Script.Greek,
        >= '\u1F00' and <= '\u1FFF' => Script.Greek,
        >= '\u0400' and <= '\u052F' => Script.Cyrillic,
        >= '\u1C80' and <= '\u1C8F' => Script.Cyrillic,
        >= '\u2DE0' and <= '\u2DFF' => Script.Cyrillic,
        >= '\uA640' and <= '\uA69F' => Script.Cyrillic,
        >= '\u0530' and <= '\u058F' => Script.Armenian,
        >= '\u0590' and <= '\u05FF' => Script.Hebrew,
        >= '\uFB1D' and <= '\uFB4F' => Script.Hebrew,
        >= '\u0600' and <= '\u06FF' => Script.Arabic,
        >= '\u0750' and <= '\u077F' => Script.Arabic,
        >= '\u08A0' and <= '\u08FF' => Script.Arabic,
        >= '\uFB50' and <= '\uFDFF' => Script.Arabic,
        >= '\uFE70' and <= '\uFEFF' => Script.Arabic,
        >= '\u0780' and <= '\u07BF' => Script.Thaana,
        >= '\u0900' and <= '\u097F' => Script.Devanagari,
        >= '\uA8E0' and <= '\uA8FF' => Script.Devanagari,
        >= '\u0980' and <= '\u09FF' => Script.Bengali,
        >= '\u0A00' and <= '\u0A7F' => Script.Gurmukhi,
        >= '\u0A80' and <= '\u0AFF' => Script.Gujarati,
        >= '\u0B00' and <= '\u0B7F' => Script.Oriya,
        >= '\u0B80' and <= '\u0BFF' => Script.Tamil,
        >= '\u0C00' and <= '\u0C7F' => Script.Telugu,
        >= '\u0C80' and <= '\u0CFF' => Script.Kannada,
        >= '\u0D00' and <= '\u0D7F' => Script.Malayalam,
        >= '\u0D80' and <= '\u0DFF' => Script.Sinhala,
        >= '\u0E00' and <= '\u0E7F' => Script.Thai,
        >= '\u0E80' and <= '\u0EFF' => Script.Lao,
        >= '\u1000' and <= '\u109F' => Script.Myanmar,
        >= '\u10A0' and <= '\u10FF' => Script.Georgian,
        >= '\u1C90' and <= '\u1CBF' => Script.Georgian,
        >= '\u2D00' and <= '\u2D2F' => Script.Georgian,
        >= '\u1100' and <= '\u11FF' => Script.Hangul,
        >= '\u3130' and <= '\u318F' => Script.Hangul,
        >= '\uA960' and <= '\uA97F' => Script.Hangul,
        >= '\uAC00' and <= '\uD7FF' => Script.Hangul,
        >= '\u1200' and <= '\u139F' => Script.Ethiopic,
        >= '\u2D80' and <= '\u2DDF' => Script.Ethiopic,
        >= '\u1780' and <= '\u17FF' => Script.Khmer,
        >= '\u19E0' and <= '\u19FF' => Script.Khmer,
        >= '\u3040' and <= '\u30FF' => Script.Kana,
        >= '\u31F0' and <= '\u31FF' => Script.Kana,
        >= '\uFF66' and <= '\uFF9F' => Script.Kana,
        >= '\u3005' and <= '\u3007' => Script.Han,
        >= '\u3400' and <= '\u4DBF' => Script.Han,
        >= '\u4E00' and <= '\u9FFF' => Script.Han,
        >= '\uF900' and <= '\uFAFF' => Script.Han,
        _ => Script.Other,
    };

    /// <summary>The script with the most letters, or null when there are none. Ties go to the non-Latin script
    /// (Hebrew text with an English word is Hebrew). Kanji next to kana count as Japanese.</summary>
    public static Script? Dominant(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        Span<int> counts = stackalloc int[(int)Script.Other + 1];
        var any = false;
        foreach (var c in text)
        {
            if (!char.IsLetter(c))
            {
                continue;
            }

            var script = Of(c);
            if (script == Script.Other)
            {
                continue;
            }

            counts[(int)script]++;
            any = true;
        }

        if (!any)
        {
            return null;
        }

        if (counts[(int)Script.Kana] > 0)
        {
            counts[(int)Script.Kana] += counts[(int)Script.Han];
            counts[(int)Script.Han] = 0;
        }

        var best = Script.Latin;
        var bestCount = counts[(int)Script.Latin];
        for (var i = 1; i < (int)Script.Other; i++)
        {
            if (counts[i] > 0 && counts[i] >= bestCount)
            {
                best = (Script)i;
                bestCount = counts[i];
            }
        }

        return best;
    }

    public static bool IsRtl(Script? script) => script is Script.Hebrew or Script.Arabic or Script.Thaana;
}

/// <summary>
/// Decides which way to translate, like Babylon: text in "my language" goes to the "other language", text in the
/// other language (or any third language) comes back to my language. Runs locally in microseconds:
/// the script decides most cases; small word and letter profiles separate languages that share a script.
/// When it can't tell, the source is <see cref="Lang.Auto"/> and Google detects it in the same request.
/// </summary>
public static class DirectionResolver
{
    public static (Lang Source, Lang Target) Resolve(string? text, Lang my, Lang other)
    {
        var script = ScriptDetector.Dominant(text);
        if (script == null)
        {
            return (other, my);
        }

        var mine = my.Writes(script.Value);
        var theirs = other.Writes(script.Value);
        if (mine && theirs)
        {
            var pick = LanguageProfiles.Pick(text!, my, other);
            return pick == my ? (my, other) : pick == other ? (other, my) : (Lang.Auto, my);
        }

        if (mine || theirs)
        {
            var matched = mine ? my : other;
            if (LanguageProfiles.LooksLikeAnother(text!, matched, script.Value))
            {
                return (Lang.Auto, my);
            }

            return mine ? (my, other) : (other, my);
        }

        // A third language: when only one language uses the script (Greek, Korean, Thai...) it's known; else Google detects it.
        var candidates = Lang.All.Where(l => l.Writes(script.Value)).Take(2).ToList();
        return (candidates.Count == 1 ? candidates[0] : Lang.Auto, my);
    }
}

/// <summary>
/// Tiny per-language profiles (typical letters and the most common short words) for the full-support languages
/// that share a script with another one. Enough to tell "¿Dónde está?" from "Where is it?", not a full detector.
/// </summary>
public static class LanguageProfiles
{
    private sealed record Profile(string Letters, HashSet<string> Words);

    private static readonly Dictionary<string, Profile> Profiles = new(StringComparer.Ordinal)
    {
        ["en"] = P("", "the and is are of to in it you that this with for was what how my have not be on at from by i"),
        ["es"] = P("ñ¿¡", "el la los las de del que y es en un una por para con no se lo está como pero muy yo qué dónde"),
        ["fr"] = P("çœêèëîïûù", "le la les des du et est un une je tu il elle nous vous qui pas pour dans avec ce ne sur au aux c'est"),
        ["de"] = P("äöüß", "der die das und ist ich nicht ein eine zu den mit sie es auf für von dem sich auch wie wir"),
        ["pt"] = P("ãõç", "o os as do da dos das que e é um uma não em no na para com por você eu"),
        ["it"] = P("ìò", "il lo gli di del della che è un una non per con sono ho io mi ma come"),
        ["id"] = P("", "yang dan di ini itu dengan untuk tidak saya ada ke dari akan kamu apa juga sudah"),
        ["tr"] = P("ğışİ", "ve bir bu da de için ile ne çok ben sen mi var değil"),
        ["vi"] = P("ăđơưạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹ", "và của là có không một những được tôi bạn này cho"),
        ["ru"] = P("ыэъё", "и в не на что я с он как это по но она они мы"),
        ["uk"] = P("іїєґ", "і в не на що я з він як це та але вона вони ми"),
        ["hi"] = P("", "है और नहीं में का की के हैं यह मैं को से"),
        ["mr"] = P("ळ", "आहे आणि नाही आहेत मी तू हे आणि च्या ला"),
        ["ar"] = P("ةىإأؤ", "في من على هذا أن التي الذي إلى عن"),
        ["ur"] = P("ےںٹڈڑھہ", "ہے کے کی میں اور نہیں کا یہ"),
        ["fa"] = P("", "است این که را با از می برای"),
        ["zh-CN"] = P("这们为说时国会来对还过么没东车门开关学见长", ""),
        ["zh-TW"] = P("這們為說時國會來對還過麼沒東車門開關學見長", ""),
    };

    private static Profile P(string letters, string words) =>
        new(letters, new HashSet<string>(words.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal));

    /// <summary>Which of two languages sharing a script the text is in, or null when the evidence is unclear.</summary>
    public static Lang? Pick(string text, Lang a, Lang b)
    {
        var sa = Score(text, a.Code);
        var sb = Score(text, b.Code);
        if (sa >= 2 && sa > 2 * sb)
        {
            return a;
        }

        return sb >= 2 && sb > 2 * sa ? b : null;
    }

    /// <summary>True when the text clearly looks like another language of the same script than the expected one.</summary>
    public static bool LooksLikeAnother(string text, Lang expected, Script script)
    {
        var own = Score(text, expected.Code);
        foreach (var code in Profiles.Keys)
        {
            if (code == expected.Code || Lang.Find(code) is not { } lang || !lang.Writes(script))
            {
                continue;
            }

            var score = Score(text, code);
            if (score >= 2 && score > 2 * own)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>2 points per common word, 1 per typical letter.</summary>
    internal static int Score(string text, string code)
    {
        if (!Profiles.TryGetValue(code, out var profile))
        {
            return 0;
        }

        var score = 0;
        if (profile.Letters.Length > 0)
        {
            foreach (var c in text)
            {
                if (profile.Letters.Contains(char.ToLowerInvariant(c)) || profile.Letters.Contains(c))
                {
                    score++;
                }
            }
        }

        if (profile.Words.Count > 0)
        {
            foreach (var word in text.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                if (profile.Words.Contains(word.Trim('\'', '’')))
                {
                    score += 2;
                }
            }
        }

        return score;
    }

    private static readonly char[] Separators = " \t\r\n.,;:!?()[]{}\"«»“”„‘’…–—-/\\|¿¡،؟।".ToCharArray();
}
