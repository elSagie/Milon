namespace Milon;

public enum Lang
{
    English,
    Hebrew,
}

public enum LookupMode
{
    Translate,
    Thesaurus,
    Convert,
}

public static class LangExtensions
{
    public static Lang Other(this Lang lang) => lang == Lang.Hebrew ? Lang.English : Lang.Hebrew;

    // Google still uses the legacy ISO code "iw" for Hebrew.
    public static string GoogleCode(this Lang lang) => lang == Lang.Hebrew ? "iw" : "en";

    /// <summary>ISO 639-1 code ("he"), used by every service except Google.</summary>
    public static string IsoCode(this Lang lang) => lang == Lang.Hebrew ? "he" : "en";

    public static string DisplayName(this Lang lang) => lang == Lang.Hebrew ? "עברית" : "English";

    public static bool IsRtl(this Lang lang) => lang == Lang.Hebrew;
}

public sealed record DictionaryTerm(string Word, IReadOnlyList<string> BackTranslations, double Score);

public sealed record DictionaryGroup(string PartOfSpeech, string BaseForm, IReadOnlyList<DictionaryTerm> Terms);

public sealed record WordGroup(string PartOfSpeech, IReadOnlyList<string> Words);

public sealed record DefinitionEntry(string Gloss, string? Example);

public sealed record DefinitionGroup(string PartOfSpeech, IReadOnlyList<DefinitionEntry> Entries);

public sealed record DatamuseWord(string Word, string PartOfSpeech);

/// <summary>Names of the online sources, shown in the popup footer.</summary>
public static class SourceNames
{
    public const string Google = "Google Translate";
    public const string Azure = "Azure Translator";
    public const string Wiktionary = "Wiktionary";
    public const string MyMemory = "MyMemory";
}

/// <summary>Translation and dictionary data from one source (Google, Azure, Wiktionary and/or MyMemory).</summary>
public sealed class ProviderLookup
{
    /// <summary>Source name(s), e.g. "Google Translate" or "Wiktionary + MyMemory".</summary>
    public IReadOnlyList<string> Providers { get; init; } = Array.Empty<string>();
    /// <summary>Wiktionary page of the word, for attribution (Wiktionary content is CC BY-SA).</summary>
    public string? SourceUrl { get; init; }
    public string Translation { get; init; } = "";
    /// <summary>Romanization of the translation (e.g. Hebrew output).</summary>
    public string? Transliteration { get; init; }
    /// <summary>Romanization of the source text (e.g. Hebrew input).</summary>
    public string? SourceTransliteration { get; init; }
    public string? DetectedSource { get; init; }
    public IReadOnlyList<DictionaryGroup> Dictionary { get; init; } = Array.Empty<DictionaryGroup>();
    public IReadOnlyList<WordGroup> Synsets { get; init; } = Array.Empty<WordGroup>();
    public IReadOnlyList<DefinitionGroup> Definitions { get; init; } = Array.Empty<DefinitionGroup>();
}

/// <summary>Everything the popup shows for one lookup.</summary>
public sealed class LookupResult
{
    public LookupMode Mode { get; init; }
    public string Query { get; init; } = "";
    public Lang Source { get; init; }
    public Lang Target { get; init; }
    public string Translation { get; init; } = "";
    /// <summary>Romanization of whichever side is Hebrew.</summary>
    public string? Transliteration { get; init; }
    public IReadOnlyList<DictionaryGroup> Dictionary { get; init; } = Array.Empty<DictionaryGroup>();
    public IReadOnlyList<DefinitionGroup> Definitions { get; init; } = Array.Empty<DefinitionGroup>();
    public IReadOnlyList<WordGroup> SourceSynonyms { get; set; } = Array.Empty<WordGroup>();
    public string? TargetSynonymsFor { get; set; }
    public IReadOnlyList<WordGroup> TargetSynonyms { get; set; } = Array.Empty<WordGroup>();
    public IReadOnlyList<string> Antonyms { get; set; } = Array.Empty<string>();
    public bool IsShortText { get; init; }
    public List<string> Notes { get; } = new();
    /// <summary>Where the data came from, in order of use (Datamuse is not listed).</summary>
    public List<string> Sources { get; } = new();
    /// <summary>Wiktionary page to credit when Wiktionary data is shown.</summary>
    public string? WiktionaryUrl { get; set; }
}

public class TranslationException : Exception
{
    public TranslationException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}

/// <summary>The service refused because of too many requests (HTTP 429) or a used-up quota.</summary>
public sealed class RateLimitedException : TranslationException
{
    public RateLimitedException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
