using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace Milon;

/// <summary>Self-test helper: finds elements that stick out of their window horizontally (cut-off text, overflowing buttons).</summary>
internal static class LayoutCheck
{
    public static List<string> OutOfBounds(FrameworkElement root)
    {
        var problems = new List<string>();
        void Walk(DependencyObject node)
        {
            if (node is FrameworkElement element && element != root && element.Visibility == Visibility.Visible && element.ActualWidth > 0)
            {
                Rect bounds;
                try
                {
                    bounds = element.TransformToAncestor(root).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));
                }
                catch (InvalidOperationException)
                {
                    return;
                }

                if (bounds.Left < -1 || bounds.Right > root.ActualWidth + 1)
                {
                    var text = element switch
                    {
                        System.Windows.Controls.TextBlock t => t.Text,
                        System.Windows.Controls.ContentControl c => c.Content?.ToString(),
                        _ => null,
                    };
                    problems.Add($"{element.GetType().Name} \"{text}\" at {bounds.Left:0}..{bounds.Right:0} of {root.ActualWidth:0}");
                    return;
                }
            }

            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                Walk(VisualTreeHelper.GetChild(node, i));
            }
        }

        Walk(root);
        return problems;
    }
}

/// <summary>
/// Self-test helper: lays out text the way WPF does and counts glyphs that come out as the
/// "missing glyph" box (.notdef, glyph index 0), e.g. Hebrew niqqud in fonts WPF can't shape.
/// </summary>
internal static class GlyphCheck
{
    public static int MissingGlyphs(string text, FontFamily family, FontWeight weight, FlowDirection flow)
    {
        var typeface = new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal);
        var runProperties = new RunProperties(typeface);
        var source = new Source(text, runProperties);
        var paragraph = new ParagraphProperties(runProperties, flow);
        var formatter = TextFormatter.Create(TextFormattingMode.Display);

        var missing = 0;
        var index = 0;
        while (index < text.Length)
        {
            using var line = formatter.FormatLine(source, index, 100_000, paragraph, null);
            foreach (var run in line.GetIndexedGlyphRuns() ?? Enumerable.Empty<IndexedGlyphRun>())
            {
                missing += run.GlyphRun.GlyphIndices.Count(g => g == 0);
            }

            index += Math.Max(1, line.Length);
        }

        return missing;
    }

    private sealed class RunProperties : TextRunProperties
    {
        private readonly Typeface _typeface;

        public RunProperties(Typeface typeface)
        {
            _typeface = typeface;
        }

        public override Typeface Typeface => _typeface;
        public override double FontRenderingEmSize => 24;
        public override double FontHintingEmSize => 24;
        public override TextDecorationCollection? TextDecorations => null;
        public override Brush ForegroundBrush => Brushes.Black;
        public override Brush? BackgroundBrush => null;
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;
        public override TextEffectCollection? TextEffects => null;
    }

    private sealed class ParagraphProperties : TextParagraphProperties
    {
        private readonly TextRunProperties _defaults;
        private readonly FlowDirection _flow;

        public ParagraphProperties(TextRunProperties defaults, FlowDirection flow)
        {
            _defaults = defaults;
            _flow = flow;
        }

        public override FlowDirection FlowDirection => _flow;
        public override TextAlignment TextAlignment => TextAlignment.Left;
        public override double LineHeight => 0;
        public override bool FirstLineInParagraph => true;
        public override TextRunProperties DefaultTextRunProperties => _defaults;
        public override TextWrapping TextWrapping => TextWrapping.NoWrap;
        public override TextMarkerProperties? TextMarkerProperties => null;
        public override double Indent => 0;
    }

    private sealed class Source : TextSource
    {
        private readonly string _text;
        private readonly TextRunProperties _properties;

        public Source(string text, TextRunProperties properties)
        {
            _text = text;
            _properties = properties;
        }

        public override TextRun GetTextRun(int textSourceCharacterIndex) =>
            textSourceCharacterIndex >= _text.Length
                ? new TextEndOfParagraph(1)
                : new TextCharacters(_text, textSourceCharacterIndex, _text.Length - textSourceCharacterIndex, _properties);

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new CultureSpecificCharacterBufferRange(CultureInfo.InvariantCulture, CharacterBufferRange.Empty));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) =>
            textSourceCharacterIndex;
    }
}
