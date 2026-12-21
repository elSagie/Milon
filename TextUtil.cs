using System.Globalization;
using System.Text;

namespace Milon;

public static class TextUtil
{
    // Google's GET endpoint rejects very long URLs; Hebrew grows ~6x when URL-encoded, Chinese or Hindi ~9x.
    public const int MaxChars = 1500;
    /// <summary>URL-encoded size limit (1,500 Hebrew letters), so 3-byte scripts don't make the URL too long.</summary>
    public const int MaxEncodedChars = 9000;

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
        result = result.Length > MaxChars ? result[..MaxChars] : result;
        return FitEncoded(result, MaxEncodedChars);
    }

    /// <summary>Cuts text so its URL-encoded form fits in <paramref name="maxEncoded"/> characters.</summary>
    public static string FitEncoded(string text, int maxEncoded)
    {
        var size = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            int cost;
            if (char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' or '~')
            {
                cost = 1;
            }
            else if (char.IsHighSurrogate(c) && i + 1 < text.Length)
            {
                cost = 12;
                i++;
            }
            else
            {
                cost = 3 * (c < 0x80 ? 1 : c < 0x800 ? 2 : 3);
            }

            size += cost;
            if (size > maxEncoded)
            {
                return text[..(cost == 12 ? i - 1 : i)].TrimEnd();
            }
        }

        return text;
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

    /// <summary>
    /// Thesaurus data only makes sense for single words and short phrases. Chinese, Japanese and Thai don't put spaces
    /// between words, so for them a short text is a few characters.
    /// </summary>
    public static bool IsShort(string text) =>
        text.Length <= 60 && WordCount(text) <= 4
        && !(text.Length > 8 && ScriptDetector.Dominant(text) is Script.Han or Script.Kana or Script.Thai or Script.Lao or Script.Khmer or Script.Myanmar);

    /// <summary>Letters of a script, e.g. to tell Arabic glosses from English ones.</summary>
    public static bool HasLetterOf(string text, Script script) =>
        text.Any(c => char.IsLetter(c) && ScriptDetector.Of(c) == script);

    /// <summary>Typing edits between two words: insertions, deletions, substitutions and swaps of adjacent letters.</summary>
    public static int EditDistance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++)
        {
            d[i, 0] = i;
        }

        for (var j = 0; j <= b.Length; j++)
        {
            d[0, j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                var best = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    best = Math.Min(best, d[i - 2, j - 2] + 1);
                }

                d[i, j] = best;
            }
        }

        return d[a.Length, b.Length];
    }
}
