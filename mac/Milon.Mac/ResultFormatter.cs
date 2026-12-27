using System.Runtime.InteropServices;
using AppKit;
using Foundation;

namespace Milon.Mac;

/// <summary>
/// Renders a lookup as rich text for the popup. Words are links ("milon://lookup/…") that look the word up; the
/// footer links open the text in Google Translate, Wiktionary and others. Paragraphs use the natural writing direction,
/// so Hebrew, Arabic and Urdu read right to left.
/// </summary>
internal static class ResultFormatter
{
    public const string LookupScheme = "milon://lookup/";

    public static string LookupLink(string word) => LookupScheme + Uri.EscapeDataString(word);

    /// <summary>The word of a lookup link, or null for other links.</summary>
    public static string? WordOf(string link) =>
        link.StartsWith(LookupScheme, StringComparison.Ordinal) ? Uri.UnescapeDataString(link[LookupScheme.Length..]) : null;

    public static NSAttributedString Message(string text, double size, bool error = false)
    {
        var s = new NSMutableAttributedString();
        Append(s, text, Font(size), error ? NSColor.SystemRed : NSColor.SecondaryLabel);
        return s;
    }

    public static NSAttributedString Build(LookupResult r, double size)
    {
        var s = new NSMutableAttributedString();
        var small = Font(size - 2);
        var secondary = NSColor.SecondaryLabel;

        Append(s, $"{r.Source.DisplayName()} → {r.Target.DisplayName()}\n", small, secondary);

        if (r.SpellingSuggestion is { Length: > 0 } suggestion)
        {
            Append(s, L.T("Did you mean:") + " ", Font(size), secondary);
            Link(s, suggestion, LookupLink(suggestion), Font(size, bold: true));
            Append(s, "\n", Font(size), secondary);
        }

        Append(s, r.Query, Font(size + 1, bold: true), NSColor.Label);
        if (r.SourceTransliteration is { Length: > 0 } sourceRoman)
        {
            Append(s, "  " + sourceRoman, Font(size - 1), secondary);
        }

        Append(s, "\n", Font(size), secondary);

        if (r.Mode == LookupMode.Translate && r.Translation.Length > 0)
        {
            Append(s, r.Translation, Font(size + 5, bold: true), NSColor.Label);
            if (r.TargetTransliteration is { Length: > 0 } targetRoman)
            {
                Append(s, "  " + targetRoman, Font(size - 1), secondary);
            }

            Append(s, "\n", Font(size), secondary);
        }

        foreach (var group in r.Dictionary)
        {
            Heading(s, L.PartOfSpeech(group.PartOfSpeech), size);
            for (var i = 0; i < group.Terms.Count; i++)
            {
                var term = group.Terms[i];
                Link(s, term.Word, LookupLink(term.Word), Font(size));
                if (term.BackTranslations.Count > 0)
                {
                    Append(s, " (" + string.Join(", ", term.BackTranslations.Take(4)) + ")", Font(size - 2), secondary);
                }

                Append(s, i < group.Terms.Count - 1 ? " · " : "\n", Font(size), secondary);
            }
        }

        if (r.Definitions.Count > 0)
        {
            Heading(s, L.T("Definitions"), size);
            foreach (var group in r.Definitions)
            {
                var n = 1;
                foreach (var entry in group.Entries.Take(5))
                {
                    var pos = group.PartOfSpeech.Length > 0 ? L.PartOfSpeech(group.PartOfSpeech) + " " : "";
                    Append(s, $"{n++}. ", Font(size - 1), secondary);
                    Append(s, pos, Font(size - 1), secondary);
                    Append(s, entry.Gloss + "\n", Font(size - 1), NSColor.Label);
                    if (entry.Example is { Length: > 0 } example)
                    {
                        Append(s, "   “" + example + "”\n", Font(size - 2), secondary);
                    }
                }
            }
        }

        WordGroups(s, L.F("Synonyms · {0}", r.Source.DisplayName()), r.SourceSynonyms, size);
        if (r.TargetSynonymsFor is { Length: > 0 } of)
        {
            WordGroups(s, L.F("Synonyms of “{0}” · {1}", of, r.Target.DisplayName()), r.TargetSynonyms, size);
        }

        if (r.Antonyms.Count > 0)
        {
            WordGroups(s, L.T("Antonyms"), new[] { new WordGroup("", r.Antonyms) }, size);
        }

        foreach (var note in r.Notes)
        {
            Append(s, "\n" + note, Font(size - 2), secondary);
        }

        if (r.ExtrasPending)
        {
            Append(s, "\n…", Font(size - 2), secondary);
        }

        Footer(s, r, size);
        return s;
    }

    private static void WordGroups(NSMutableAttributedString s, string title, IReadOnlyList<WordGroup> groups, double size)
    {
        if (groups.All(g => g.Words.Count == 0))
        {
            return;
        }

        Heading(s, title, size);
        foreach (var group in groups.Where(g => g.Words.Count > 0))
        {
            if (group.PartOfSpeech.Length > 0)
            {
                Append(s, L.PartOfSpeech(group.PartOfSpeech) + ": ", Font(size - 2), NSColor.SecondaryLabel);
            }

            for (var i = 0; i < group.Words.Count; i++)
            {
                Link(s, group.Words[i], LookupLink(group.Words[i]), Font(size));
                Append(s, i < group.Words.Count - 1 ? ", " : "\n", Font(size), NSColor.SecondaryLabel);
            }
        }
    }

    private static void Footer(NSMutableAttributedString s, LookupResult r, double size)
    {
        var small = Font(size - 3);
        var secondary = NSColor.TertiaryLabel;
        Append(s, "\n", small, secondary);
        if (r.Sources.Count > 0)
        {
            Append(s, L.T("Translation source:") + " " + string.Join(", ", r.Sources) + "  ", small, secondary);
        }

        var query = Uri.EscapeDataString(r.Query);
        var from = r.Source.IsAuto ? "auto" : r.Source.GoogleCode();
        Link(s, "Google Translate", $"https://translate.google.com/?sl={from}&tl={r.Target.GoogleCode()}&text={query}&op=translate", small);
        if (r.Source == Lang.Hebrew || r.Target == Lang.Hebrew)
        {
            Append(s, " · ", small, secondary);
            Link(s, "Morfix", $"https://www.morfix.co.il/{query}", small);
        }

        if (r.Source == Lang.English)
        {
            Append(s, " · ", small, secondary);
            Link(s, "Thesaurus.com", $"https://www.thesaurus.com/browse/{query}", small);
        }

        Append(s, " · ", small, secondary);
        Link(s, "Wiktionary", r.WiktionaryUrl ?? $"https://en.wiktionary.org/wiki/{query}", small);
    }

    private static void Heading(NSMutableAttributedString s, string text, double size) =>
        Append(s, "\n" + text + "\n", Font(size - 2, bold: true), NSColor.SecondaryLabel);

    private static void Append(NSMutableAttributedString s, string text, NSFont font, NSColor color)
    {
        s.Append(new NSAttributedString(text, new NSStringAttributes
        {
            Font = font,
            ForegroundColor = color,
            ParagraphStyle = Paragraph,
        }));
    }

    private static void Link(NSMutableAttributedString s, string text, string url, NSFont font)
    {
        var attributes = new NSStringAttributes { Font = font, ParagraphStyle = Paragraph };
        attributes.Dictionary[NSStringAttributeKey.Link] = new NSUrl(url);
        s.Append(new NSAttributedString(text, attributes));
    }

    private static NSFont Font(double size, bool bold = false) =>
        (bold ? NSFont.BoldSystemFontOfSize((NFloat)Math.Max(size, 9)) : NSFont.SystemFontOfSize((NFloat)Math.Max(size, 9)))!;

    private static NSParagraphStyle Paragraph { get; } = new NSMutableParagraphStyle
    {
        BaseWritingDirection = NSWritingDirection.Natural,
        Alignment = NSTextAlignment.Natural,
        ParagraphSpacing = 2,
    };
}
