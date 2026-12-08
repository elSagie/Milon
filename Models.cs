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

    public static string DisplayName(this Lang lang) => lang == Lang.Hebrew ? "עברית" : "English";

    public static bool IsRtl(this Lang lang) => lang == Lang.Hebrew;
}

public sealed record DictionaryTerm(string Word, IReadOnlyList<string> BackTranslations, double Score);

public sealed record DictionaryGroup(string PartOfSpeech, string BaseForm, IReadOnlyList<DictionaryTerm> Terms);

public sealed record WordGroup(string PartOfSpeech, IReadOnlyList<string> Words);

public sealed record DefinitionEntry(string Gloss, string? Example);

public sealed record DefinitionGroup(string PartOfSpeech, IReadOnlyList<DefinitionEntry> Entries);

public sealed record DatamuseWord(string Word, string PartOfSpeech);

/// <summary>Parsed response of one Google Translate request.</summary>
public sealed class GoogleLookup
{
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
}

public sealed class TranslationException : Exception
{
    public TranslationException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
