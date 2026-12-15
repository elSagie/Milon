using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using static Milon.NativeMethods;
using Rect = System.Windows.Rect;
using WinPoint = System.Windows.Point;

namespace Milon;

/// <summary>
/// The pixels around the cursor, grabbed the moment a shortcut fires: hover cards and tooltips that open
/// a moment later must not hide the word. Copying this small strip takes a millisecond or two.
/// </summary>
internal sealed class ScreenSnapshot : IDisposable
{
    public const int StripWidth = 720;
    public const int StripHeight = 96;

    public ScreenSnapshot(Bitmap image, int left, int top)
    {
        Image = image;
        Left = left;
        Top = top;
    }

    public Bitmap Image { get; }

    /// <summary>Screen position (physical pixels) of the image's top-left corner.</summary>
    public int Left { get; }

    public int Top { get; }

    public static ScreenSnapshot? Capture(POINT pt)
    {
        try
        {
            var screen = System.Windows.Forms.SystemInformation.VirtualScreen;
            var left = Math.Clamp(pt.X - StripWidth / 2, screen.Left, Math.Max(screen.Left, screen.Right - StripWidth));
            var top = Math.Clamp(pt.Y - StripHeight / 2, screen.Top, Math.Max(screen.Top, screen.Bottom - StripHeight));
            var width = Math.Min(StripWidth, screen.Width);
            var height = Math.Min(StripHeight, screen.Height);
            var image = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(image))
            {
                g.CopyFromScreen(left, top, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
            }

            return new ScreenSnapshot(image, left, top);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Screen capture for OCR failed.", ex);
            return null;
        }
    }

    public void Dispose() => Image.Dispose();
}

internal readonly record struct OcrWordBox(string Text, Rect Bounds);

/// <summary>
/// Reads the word under the cursor from a <see cref="ScreenSnapshot"/> with Windows' built-in, on-device OCR.
/// Used only when UI Automation and copying find no text. Windows has no OCR for some scripts (Hebrew, Thai,
/// Indic...), so the result is checked for plausibility to avoid misreading them as Latin letters.
/// </summary>
internal static partial class OcrCapture
{
    // Small UI text is read much more reliably when enlarged.
    private const int Scale = 2;
    private static readonly object Gate = new();
    private static readonly Dictionary<string, OcrEngine?> Engines = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The OCR language used for the given language codes (most preferred first), or null when none is installed.</summary>
    public static string? EngineLanguage(IEnumerable<string> preferredCodes) => Engine(preferredCodes)?.RecognizerLanguage.LanguageTag;

    /// <summary>The OCR languages installed in Windows (e.g. "en-US"), for the About tab.</summary>
    public static IReadOnlyList<string> InstalledLanguages()
    {
        try
        {
            return OcrEngine.AvailableRecognizerLanguages.Select(l => l.LanguageTag).ToList();
        }
        catch (Exception)
        {
            return Array.Empty<string>();
        }
    }

    public static async Task<string?> ReadWordAsync(ScreenSnapshot snapshot, POINT pt, IEnumerable<string> preferredCodes)
    {
        var engine = Engine(preferredCodes);
        if (engine == null)
        {
            return null;
        }

        var lines = await RecognizeAsync(engine, snapshot);
        var joinCharacters = IsCharacterScript(engine.RecognizerLanguage.LanguageTag);
        return PickWord(lines, new WinPoint(pt.X, pt.Y), joinCharacters);
    }

    /// <summary>Recognized lines with word boxes in screen coordinates.</summary>
    public static async Task<IReadOnlyList<IReadOnlyList<OcrWordBox>>> RecognizeAsync(OcrEngine engine, ScreenSnapshot snapshot)
    {
        using var bitmap = ToSoftwareBitmap(snapshot.Image, Scale);
        var result = await engine.RecognizeAsync(bitmap);
        var lines = new List<IReadOnlyList<OcrWordBox>>(result.Lines.Count);
        foreach (var line in result.Lines)
        {
            var words = new List<OcrWordBox>(line.Words.Count);
            foreach (var word in line.Words)
            {
                var r = word.BoundingRect;
                words.Add(new OcrWordBox(word.Text, new Rect(
                    snapshot.Left + r.X / Scale, snapshot.Top + r.Y / Scale, r.Width / Scale, r.Height / Scale)));
            }

            lines.Add(words);
        }

        return lines;
    }

    /// <summary>
    /// The word under <paramref name="point"/>: a number keeps its unit or currency ("$25", "5 km"), and an
    /// e-mail address or web address gives only the part that was clicked ("orders" in "temu@orders.temu.com").
    /// Null when nothing was read there, or when the line looks like a script the OCR language can't read.
    /// </summary>
    public static string? PickWord(IReadOnlyList<IReadOnlyList<OcrWordBox>> lines, WinPoint point, bool joinCharacters = false)
    {
        var (line, index) = WordAt(lines, point);
        if (line == null)
        {
            return null;
        }

        if (joinCharacters)
        {
            // Chinese and Japanese OCR returns single characters; the whole line is the useful unit.
            var text = JoinLine(line);
            return TextUtil.ContainsLetterOrDigit(text) ? text : null;
        }

        if (!LooksLikeText(line))
        {
            return null;
        }

        var word = line[index];
        if (word.Text.Any(char.IsDigit))
        {
            // A bare whole number is what other scripts often turn into ("סיפור" reads as "11910"); real numbers
            // worth converting come with a unit, currency or separator.
            var context = string.Join(' ', line.Skip(Math.Max(0, index - 2)).Take(Math.Min(index, 2) + 4).Select(w => w.Text));
            var quantity = QuantityParser.Extract(context, word.Text)?.Text;
            return quantity != null && !quantity.All(char.IsDigit) ? quantity : null;
        }

        var part = PartAt(word, point.X);
        return IsPlausibleWord(part) ? part : null;
    }

    private static (IReadOnlyList<OcrWordBox>? Line, int Index) WordAt(IReadOnlyList<IReadOnlyList<OcrWordBox>> lines, WinPoint point)
    {
        IReadOnlyList<OcrWordBox>? bestLine = null;
        var bestIndex = -1;
        var bestDistance = double.MaxValue;
        foreach (var line in lines)
        {
            for (var i = 0; i < line.Count; i++)
            {
                var r = line[i].Bounds;
                // Clicks between two lines or just beside a word still count; a word further away doesn't.
                var slackY = Math.Max(2, r.Height * 0.3);
                var slackX = Math.Max(3, r.Height * 0.6);
                if (point.Y < r.Top - slackY || point.Y > r.Bottom + slackY)
                {
                    continue;
                }

                var dx = point.X < r.Left ? r.Left - point.X : point.X > r.Right ? point.X - r.Right : 0;
                var dy = point.Y < r.Top ? r.Top - point.Y : point.Y > r.Bottom ? point.Y - r.Bottom : 0;
                if (dx > slackX)
                {
                    continue;
                }

                var distance = dx + dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestLine = line;
                    bestIndex = i;
                }
            }
        }

        return (bestLine, bestIndex);
    }

    /// <summary>In "temu@orders.temu.com" or "site.com/books/strangers", the part under the cursor.</summary>
    private static string PartAt(OcrWordBox word, double x)
    {
        var text = word.Text.Trim(EdgePunctuation);
        if (text.Length == 0 || !text.Any(c => c is '@' or '.' or '/' or '_' or ':' or '?' or '=' or '&' or '#') || text.Any(IsRightToLeft))
        {
            return text;
        }

        var parts = Separators().Split(text);
        if (parts.Count(p => p.Any(char.IsLetter)) < 2)
        {
            return text;
        }

        // OCR gives one box per word, so estimate the character under the cursor from its relative position.
        var offset = word.Text.IndexOf(text, StringComparison.Ordinal);
        var charIndex = (int)Math.Floor((x - word.Bounds.Left) / Math.Max(1, word.Bounds.Width) * word.Text.Length) - Math.Max(0, offset);
        charIndex = Math.Clamp(charIndex, 0, text.Length - 1);
        var start = 0;
        foreach (var part in parts)
        {
            var end = start + part.Length;
            if (charIndex < end || end >= text.Length)
            {
                return part.Any(char.IsLetter) ? part : text;
            }

            start = end + 1;
        }

        return text;
    }

    private static readonly char[] EdgePunctuation = " \t.,;:!?()[]{}<>\"'`«»“”„‘’…–—*|•·".ToCharArray();

    [System.Text.RegularExpressions.GeneratedRegex(@"[@./_:?=&#]")]
    private static partial System.Text.RegularExpressions.Regex Separators();

    private static bool IsRightToLeft(char c) => c is >= '\u0590' and <= '\u08FF' or >= '\uFB1D' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFF';

    /// <summary>
    /// Text in a script the OCR language can't read (Hebrew or Arabic with English OCR, for example) comes back as
    /// look-alike letters with brackets, digits and repeated letters mixed in; real text mostly reads as ordinary words.
    /// </summary>
    internal static bool LooksLikeText(IReadOnlyList<OcrWordBox> line)
    {
        var raw = line.Select(w => w.Text).Where(t => t.Any(char.IsLetterOrDigit)).ToList();
        if (raw.Count == 0)
        {
            return false;
        }

        var joined = string.Concat(raw);
        if (joined.Count(c => c == '(') != joined.Count(c => c == ')') || raw.Any(HasMisreadSigns))
        {
            return false;
        }

        var good = raw.Select(t => t.Trim(EdgePunctuation))
            .Count(t => IsPlausibleWord(PlainPart(t)) || IsNumber(t) || QuantityParser.LooksLikeQuantity(t));
        return good * 10 >= raw.Count * 6;
    }

    private static bool HasMisreadSigns(string token)
    {
        for (var i = 1; i < token.Length - 1; i++)
        {
            // "O)DlbU": a bracket between letters.
            if (token[i] is '(' or ')' or '[' or ']' && char.IsLetterOrDigit(token[i - 1]) && char.IsLetterOrDigit(token[i + 1]))
            {
                return true;
            }
        }

        var core = token.Trim(EdgePunctuation);
        // "-yno": a hyphen stuck to the start of a word.
        if (core.Length > 1 && core[0] == '-' && char.IsLetter(core[1]))
        {
            return true;
        }

        // "nn910n", "01b'U": lowercase letters mixed with digits ("5km", "10am", "2nd" are fine).
        if (core.Any(char.IsDigit) && core.Any(char.IsLower) && !QuantityParser.LooksLikeQuantity(core) && !Ordinal().IsMatch(core))
        {
            return true;
        }

        // "unnn", "JJJ": a letter three times in a row ("www" is fine).
        for (var i = 2; i < core.Length; i++)
        {
            var c = char.ToLowerInvariant(core[i]);
            if (char.IsLetter(c) && c != 'w' && c == char.ToLowerInvariant(core[i - 1]) && c == char.ToLowerInvariant(core[i - 2]))
            {
                return true;
            }
        }

        // "GS-LI": short capital fragments joined by hyphens.
        var parts = core.Split('-');
        return parts.Length > 1 && parts.All(p => p.Length is > 0 and <= 3 && p.All(char.IsUpper));
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^\d+(st|nd|rd|th|s|am|pm)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex Ordinal();

    /// <summary>Web and e-mail addresses count as words when their parts do.</summary>
    private static string PlainPart(string token)
    {
        var parts = Separators().Split(token).Where(p => p.Length > 0).ToList();
        return parts.Count > 1 && parts.All(p => IsPlausibleWord(p) || IsNumber(p))
            ? parts.First(p => p.Any(char.IsLetter) || p == parts[^1])
            : token;
    }

    internal static bool IsPlausibleWord(string word)
    {
        word = word.Trim(EdgePunctuation);
        if (word.Length == 0 || word.Length > 40)
        {
            return false;
        }

        var letters = 0;
        var upperAfterFirst = 0;
        var lowerAfterFirst = 0;
        for (var i = 0; i < word.Length; i++)
        {
            var c = word[i];
            if (char.IsLetter(c) || char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark
                    or System.Globalization.UnicodeCategory.SpacingCombiningMark)
            {
                letters++;
                if (i > 0 && char.IsUpper(c))
                {
                    upperAfterFirst++;
                }
                else if (i > 0 && char.IsLower(c))
                {
                    lowerAfterFirst++;
                }

                continue;
            }

            // Inner hyphens and apostrophes are fine ("well-known", "don't"); digits and other symbols aren't.
            if (c is '-' or '\'' or '’' && i > 0 && i < word.Length - 1 && char.IsLetter(word[i - 1]) && char.IsLetter(word[i + 1]))
            {
                continue;
            }

            return false;
        }

        // "Word", "word" and "WORD" are normal; "wOrD"-style case mixing is a misread. A single letter is too
        // easily a misread line or dot.
        var caseOk = upperAfterFirst == 0 || lowerAfterFirst == 0 || IsCamelCase(word);
        return letters >= 2 && caseOk;
    }

    // "iPhone", "YouTube", "McDonald": one or two capitals, each starting a run of lowercase letters.
    private static bool IsCamelCase(string word)
    {
        var humps = 0;
        for (var i = 1; i < word.Length; i++)
        {
            if (char.IsUpper(word[i]))
            {
                if (i + 2 >= word.Length || !char.IsLower(word[i + 1]) || !char.IsLower(word[i + 2]) || char.IsUpper(word[i - 1]))
                {
                    return false;
                }

                humps++;
            }
        }

        return humps <= 2;
    }

    private static bool IsNumber(string token) =>
        token.Length > 0 && token.Any(char.IsDigit) && token.All(c => char.IsDigit(c) || c is '.' or ',' or '-' or '/' or ':' or '%');

    private static string JoinLine(IReadOnlyList<OcrWordBox> line)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var word in line)
        {
            if (sb.Length > 0 && !IsCharacterScript(sb[^1]) && !IsCharacterScript(word.Text[0]))
            {
                sb.Append(' ');
            }

            sb.Append(word.Text);
        }

        return sb.ToString();
    }

    private static bool IsCharacterScript(char c) => c is >= '\u3040' and <= '\u30FF' or >= '\u3400' and <= '\u9FFF' or >= '\uF900' and <= '\uFAFF' or >= '\uFF00' and <= '\uFFEF';

    private static bool IsCharacterScript(string languageTag) =>
        languageTag.StartsWith("zh", StringComparison.OrdinalIgnoreCase) || languageTag.StartsWith("ja", StringComparison.OrdinalIgnoreCase);

    /// <summary>The first preferred language Windows can read, else the user's Windows languages, else any installed one.</summary>
    private static OcrEngine? Engine(IEnumerable<string> preferredCodes)
    {
        var codes = preferredCodes.Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        var key = string.Join(",", codes);
        lock (Gate)
        {
            if (Engines.TryGetValue(key, out var cached))
            {
                return cached;
            }

            OcrEngine? engine = null;
            try
            {
                foreach (var code in codes)
                {
                    var language = new Language(code);
                    if (OcrEngine.IsLanguageSupported(language))
                    {
                        engine = OcrEngine.TryCreateFromLanguage(language);
                        if (engine != null)
                        {
                            break;
                        }
                    }
                }

                engine ??= OcrEngine.TryCreateFromUserProfileLanguages();
                engine ??= OcrEngine.AvailableRecognizerLanguages.FirstOrDefault() is { } any ? OcrEngine.TryCreateFromLanguage(any) : null;
            }
            catch (Exception ex)
            {
                AppPaths.Log("Creating the OCR engine failed.", ex);
            }

            Engines[key] = engine;
            return engine;
        }
    }

    private static SoftwareBitmap ToSoftwareBitmap(Bitmap source, int scale)
    {
        using var scaled = new Bitmap(source.Width * scale, source.Height * scale, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(source, 0, 0, scaled.Width, scaled.Height);
        }

        var data = scaled.LockBits(new Rectangle(0, 0, scaled.Width, scaled.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var bytes = new byte[data.Stride * data.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            return SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(), BitmapPixelFormat.Bgra8, scaled.Width, scaled.Height, BitmapAlphaMode.Premultiplied);
        }
        finally
        {
            scaled.UnlockBits(data);
        }
    }

    /// <summary>For the self-test: OCR of an image, in milliseconds and words.</summary>
    internal static (IReadOnlyList<IReadOnlyList<OcrWordBox>> Lines, long Ms, string? Language) RecognizeForTest(Bitmap image, IEnumerable<string> preferredCodes)
    {
        var engine = Engine(preferredCodes);
        if (engine == null)
        {
            return (Array.Empty<IReadOnlyList<OcrWordBox>>(), 0, null);
        }

        using var snapshot = new ScreenSnapshot(image, 0, 0);
        var sw = Stopwatch.StartNew();
        var lines = Task.Run(() => RecognizeAsync(engine, snapshot)).GetAwaiter().GetResult();
        return (lines, sw.ElapsedMilliseconds, engine.RecognizerLanguage.LanguageTag);
    }
}
