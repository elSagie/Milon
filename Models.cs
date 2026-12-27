namespace Milon;

/// <summary>Look of the popup (see design\popup-mockup.html).</summary>
public enum PopupStyle
{
    Bridge,
    Dictionary,
    Ticket,
    /// <summary>The plain 1.0 look: no frame tiles, tags or logo mark.</summary>
    Classic,
}

public enum LookupMode
{
    Translate,
    Thesaurus,
    Convert,
}

public sealed record DictionaryTerm(string Word, IReadOnlyList<string> BackTranslations, double Score);

public sealed record DictionaryGroup(string PartOfSpeech, string BaseForm, IReadOnlyList<DictionaryTerm> Terms);

public sealed record WordGroup(string PartOfSpeech, IReadOnlyList<string> Words);

public sealed record DefinitionEntry(string Gloss, string? Example);

public sealed record DefinitionGroup(string PartOfSpeech, IReadOnlyList<DefinitionEntry> Entries);

public sealed record DatamuseWord(string Word, string PartOfSpeech);

/// <summary>A spelling correction: the corrected text, and whether it's a near-certain fix (one typo per word).</summary>
public sealed record SpellSuggestion(string Corrected, bool Confident);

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
    /// <summary>The source's spelling correction of the text (Google's "Did you mean"), if it suggested one.</summary>
    public string? SpellingSuggestion { get; init; }
    public IReadOnlyList<DictionaryGroup> Dictionary { get; init; } = Array.Empty<DictionaryGroup>();
    public IReadOnlyList<WordGroup> Synsets { get; init; } = Array.Empty<WordGroup>();
    public IReadOnlyList<DefinitionGroup> Definitions { get; init; } = Array.Empty<DefinitionGroup>();
}

/// <summary>Everything the popup shows for one lookup.</summary>
public sealed class LookupResult
{
    public LookupMode Mode { get; init; }
    public string Query { get; init; } = "";
    /// <summary>The detected or chosen source language (<see cref="Lang.Auto"/> if no source could tell).</summary>
    public Lang Source { get; init; } = Lang.English;
    public Lang Target { get; init; } = Lang.Hebrew;
    public string Translation { get; init; } = "";
    /// <summary>Correctly spelled form of <see cref="Query"/> ("Did you mean"), when it looks misspelled.</summary>
    public string? SpellingSuggestion { get; init; }
    /// <summary>Romanization of the looked-up text (only for non-Latin scripts).</summary>
    public string? SourceTransliteration { get; init; }
    /// <summary>Romanization of the translation (only for non-Latin scripts).</summary>
    public string? TargetTransliteration { get; init; }
    public IReadOnlyList<DictionaryGroup> Dictionary { get; init; } = Array.Empty<DictionaryGroup>();
    public IReadOnlyList<DefinitionGroup> Definitions { get; set; } = Array.Empty<DefinitionGroup>();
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
    /// <summary>The translation is ready; synonyms and definitions are still loading.</summary>
    public bool ExtrasPending { get; init; }

    /// <summary>A copy to show while the lookup goes on (the original keeps changing on other threads).</summary>
    public LookupResult Snapshot(bool extrasPending)
    {
        var copy = new LookupResult
        {
            Mode = Mode,
            Query = Query,
            Source = Source,
            Target = Target,
            Translation = Translation,
            SpellingSuggestion = SpellingSuggestion,
            SourceTransliteration = SourceTransliteration,
            TargetTransliteration = TargetTransliteration,
            Dictionary = Dictionary,
            Definitions = Definitions,
            SourceSynonyms = SourceSynonyms,
            TargetSynonymsFor = TargetSynonymsFor,
            TargetSynonyms = TargetSynonyms,
            Antonyms = Antonyms,
            IsShortText = IsShortText,
            WiktionaryUrl = WiktionaryUrl,
            ExtrasPending = extrasPending,
        };
        lock (Notes)
        {
            copy.Notes.AddRange(Notes);
        }

        lock (Sources)
        {
            copy.Sources.AddRange(Sources);
        }

        return copy;
    }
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
