using System.Globalization;

namespace Milon.Mac;

/// <summary>
/// Finds the word at a character position, for "the word under the mouse". A number keeps its currency or unit
/// ("$25", "5 km"), so it opens the converter. Platform-neutral, so Milon.Core.Tests can test it on any OS.
/// </summary>
public static class WordFinder
{
    public static string? At(string? text, int index)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        index = Math.Clamp(index, 0, text.Length - 1);
        // The pointer can be just past the word's last letter.
        if (!IsWordChar(text[index]) && index > 0 && IsWordChar(text[index - 1]))
        {
            index--;
        }

        if (!IsWordChar(text[index]))
        {
            return null;
        }

        var start = index;
        while (start > 0 && (IsWordChar(text[start - 1]) || IsJoiner(text, start - 1)))
        {
            start--;
        }

        var end = index + 1;
        while (end < text.Length && (IsWordChar(text[end]) || IsJoiner(text, end)))
        {
            end++;
        }

        var word = text[start..end];
        return word.Any(char.IsDigit) ? WithUnit(text, start, end) ?? word : word;
    }

    private static bool IsWordChar(char c) =>
        char.IsLetterOrDigit(c) || CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    /// <summary>An apostrophe or hyphen inside a word (don't, e-mail), or a separator inside a number (1,250.50).</summary>
    private static bool IsJoiner(string text, int i)
    {
        if (i <= 0 || i >= text.Length - 1)
        {
            return false;
        }

        var (before, c, after) = (text[i - 1], text[i], text[i + 1]);
        return c switch
        {
            '\'' or '’' or '-' or '\u05F3' or '\u05F4' => char.IsLetter(before) && char.IsLetter(after),
            '.' or ',' => char.IsDigit(before) && char.IsDigit(after),
            _ => false,
        };
    }

    /// <summary>The number with a currency sign or unit before or after it, if that reads as a quantity.</summary>
    private static string? WithUnit(string text, int start, int end)
    {
        var before = TokenBefore(text, start);
        var after = TokenAfter(text, end);
        string[] candidates =
        [
            before + text[start..end] + after,
            text[start..end] + after,
            before + text[start..end],
        ];

        return candidates
            .Select(c => c.Trim())
            .Where(c => c.Length > end - start)
            .FirstOrDefault(QuantityParser.LooksLikeQuantity);
    }

    private static string TokenBefore(string text, int start)
    {
        var i = start;
        while (i > 0 && text[i - 1] == ' ' && start - i < 1)
        {
            i--;
        }

        var tokenEnd = i;
        while (i > 0 && !char.IsWhiteSpace(text[i - 1]) && tokenEnd - i < 4)
        {
            i--;
        }

        return text[i..start];
    }

    private static string TokenAfter(string text, int end)
    {
        var i = end;
        while (i < text.Length && text[i] == ' ' && i - end < 1)
        {
            i++;
        }

        var tokenStart = i;
        while (i < text.Length && !char.IsWhiteSpace(text[i]) && !(char.IsPunctuation(text[i]) && text[i] is not '%' and not '°') && i - tokenStart < 12)
        {
            i++;
        }

        return text[end..i];
    }
}
