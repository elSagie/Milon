using System.Globalization;
using System.Text;

namespace Milon;

public static class TextUtil
{
    // Google's GET endpoint rejects very long URLs; Hebrew grows ~6x when URL-encoded.
    public const int MaxChars = 1500;

    private static readonly char[] EdgeChars =
        " \t\r\n.,;:!?()[]{}<>\"'`«»“”„‘’‚…–—-*_/\\|•·".ToCharArray();

    /// <summary>Removes invisible/bidi marks, collapses whitespace and trims edge punctuation.</summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        var sb = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var c in text)
        {
            if (IsInvisible(c))
            {
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                pendingSpace = sb.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                sb.Append(' ');
                pendingSpace = false;
            }

            sb.Append(c);
        }

        var result = sb.ToString().Trim(EdgeChars);
        return result.Length > MaxChars ? result[..MaxChars] : result;
    }

    public static bool IsInvisible(char c) =>
        c is '\u00AD' or '\u200B' or '\u200C' or '\u200D' or '\u200E' or '\u200F' or '\uFEFF'
            or (>= '\u202A' and <= '\u202E')
            or (>= '\u2066' and <= '\u2069');

    public static bool IsHebrewLetter(char c) => c is (>= '\u05D0' and <= '\u05EA') or (>= '\uFB1D' and <= '\uFB4F');

    public static bool ContainsLetter(string? text) => !string.IsNullOrEmpty(text) && text.Any(char.IsLetter);

    /// <summary>Captured text worth showing: words to translate or numbers to convert.</summary>
    public static bool ContainsLetterOrDigit(string? text) => !string.IsNullOrEmpty(text) && text.Any(char.IsLetterOrDigit);

    /// <summary>Removes Hebrew vowel points (niqqud) and cantillation marks.</summary>
    public static string StripNiqqud(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is >= '\u0591' and <= '\u05C7'
                && CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    /// <summary>Key for de-duplicating words regardless of case and niqqud.</summary>
    public static string ComparisonKey(string word) => StripNiqqud(word).Trim().ToLowerInvariant();

    public static int WordCount(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>Thesaurus data only makes sense for single words and short phrases.</summary>
    public static bool IsShort(string text) => text.Length <= 60 && WordCount(text) <= 4;
}

public static class LanguageDetector
{
    /// <summary>Hebrew when Hebrew letters are at least as common as Latin letters, otherwise English.</summary>
    public static Lang Detect(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Lang.English;
        }

        int hebrew = 0, latin = 0;
        foreach (var c in text)
        {
            if (TextUtil.IsHebrewLetter(c))
            {
                hebrew++;
            }
            else if (c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z'))
            {
                latin++;
            }
        }

        return hebrew > 0 && hebrew >= latin ? Lang.Hebrew : Lang.English;
    }
}
