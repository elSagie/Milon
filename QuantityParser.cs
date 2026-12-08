using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Milon;

/// <summary>A number with an optional unit or currency, e.g. "$1,200", "100 ₪", "5 km", "72°F".</summary>
public sealed record Quantity(double Value, UnitCategory? Category, string? UnitId, string Text);

public readonly record struct UnitKey(UnitCategory Category, string Id);

public static class QuantityParser
{
    // 1,234.56 | 1.234,56 | 1234.5 | 3,5 | .5 – an optional minus sign only after a space or bracket.
    private static readonly Regex NumberRx = new(
        @"(?<![\d.,])(?<sign>(?<=^|[\s(:=])[-−])?(?<num>\d{1,3}(?:,\d{3})+(?:\.\d+)?|\d{1,3}(?:\.\d{3})+,\d+|\d+(?:[.,]\d+)?|[.,]\d+)(?!\d)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ThousandsComma = new(@"^\d{1,3}(,\d{3})+(\.\d+)?$", RegexOptions.Compiled);
    private static readonly Regex ThousandsDot = new(@"^\d{1,3}(\.\d{3})+,\d+$", RegexOptions.Compiled);

    private static readonly Dictionary<string, double> Multipliers = new(StringComparer.Ordinal)
    {
        ["k"] = 1e3, ["K"] = 1e3, ["M"] = 1e6, ["mn"] = 1e6, ["bn"] = 1e9,
        ["thousand"] = 1e3, ["million"] = 1e6, ["billion"] = 1e9,
        ["אלף"] = 1e3, ["אלפים"] = 1e3, ["מיליון"] = 1e6, ["מיליארד"] = 1e9,
    };

    private static readonly Lazy<AliasIndex> Index = new(BuildIndex);

    /// <summary>True when the whole text is one quantity (a number with an optional unit/currency).</summary>
    public static bool LooksLikeQuantity(string? text) => TryParse(text) != null;

    /// <summary>Parses text that consists of a single quantity and nothing else.</summary>
    public static Quantity? TryParse(string? text)
    {
        var input = NormalizeInput(text);
        if (!input.Any(char.IsDigit))
        {
            return null;
        }

        foreach (Match match in NumberRx.Matches(input))
        {
            var parsed = ParseAt(input, match, extract: false);
            if (parsed is { } p && IsFiller(input[..p.Start]) && IsFiller(input[p.End..]))
            {
                return p.Quantity;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds a quantity inside surrounding text (e.g. the words around the clicked number).
    /// With <paramref name="preferredNumber"/> only the number with those digits is considered.
    /// </summary>
    public static Quantity? Extract(string? text, string? preferredNumber)
    {
        var input = NormalizeInput(text);
        var wanted = preferredNumber == null ? "" : new string(preferredNumber.Where(char.IsDigit).ToArray());
        Quantity? first = null;
        Quantity? firstWithUnit = null;

        foreach (Match match in NumberRx.Matches(input))
        {
            if (ParseAt(input, match, extract: true) is not { } parsed)
            {
                continue;
            }

            var digits = new string(match.Groups["num"].Value.Where(char.IsDigit).ToArray());
            if (wanted.Length > 0)
            {
                if (digits.Contains(wanted, StringComparison.Ordinal) || wanted.Contains(digits, StringComparison.Ordinal))
                {
                    return parsed.Quantity;
                }

                continue;
            }

            first ??= parsed.Quantity;
            if (parsed.Quantity.UnitId != null)
            {
                firstWithUnit ??= parsed.Quantity;
            }
        }

        return firstWithUnit ?? first;
    }

    /// <summary>Parses "1,234.5", "1.234,5", "3,5" and "-2" (invariant output).</summary>
    public static bool TryParseNumber(string? text, out double value)
    {
        value = 0;
        var s = (text ?? "").Trim().Replace('−', '-').Replace("\u00A0", "").Replace(" ", "");
        if (s.Length == 0)
        {
            return false;
        }

        var negative = s.StartsWith('-');
        var digits = negative ? s[1..] : s;
        if (ThousandsComma.IsMatch(digits))
        {
            digits = digits.Replace(",", "");
        }
        else if (ThousandsDot.IsMatch(digits))
        {
            digits = digits.Replace(".", "").Replace(',', '.');
        }
        else if (digits.Contains(',') && !digits.Contains('.'))
        {
            digits = digits.Replace(',', '.');
        }

        if (!double.TryParse(digits, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out value)
            || !double.IsFinite(value))
        {
            return false;
        }

        if (negative)
        {
            value = -value;
        }

        return true;
    }

    /// <summary>Resolves a unit/currency word or symbol (English or Hebrew).</summary>
    public static UnitKey? ResolveUnit(string text) => Index.Value.Resolve(text);

    public static string NormalizeInput(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        var sb = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var c in text)
        {
            if (TextUtil.IsInvisible(c))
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

        return sb.ToString();
    }

    /// <summary>Alias comparison form: Hebrew gershayim/geresh and curly quotes unified, whitespace removed.</summary>
    public static string NormalizeAlias(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            var c = ch switch
            {
                '״' or '”' or '“' or '″' => '"',
                '׳' or '’' or '‘' or '′' => '\'',
                'μ' => 'µ',
                _ => ch,
            };

            if (!char.IsWhiteSpace(c) && !TextUtil.IsInvisible(c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static bool IsFiller(string text) =>
        text.All(c => char.IsWhiteSpace(c) || c is '.' or ',' or ';' or ':' or '!' or '?' or '(' or ')' or '[' or ']' or '~' or '≈' or '=');

    private readonly record struct Parsed(Quantity Quantity, int Start, int End);

    private static Parsed? ParseAt(string text, Match match, bool extract)
    {
        if (!TryParseNumber(match.Groups["num"].Value, out var value))
        {
            return null;
        }

        if (match.Groups["sign"].Length > 0)
        {
            value = -value;
        }

        var start = match.Index;
        var end = match.Index + match.Length;
        UnitKey? unit = null;

        // Currency before the number: "$100", "₪ 50", "USD 20".
        var p = start;
        while (p > 0 && text[p - 1] == ' ')
        {
            p--;
        }

        var tokenStart = p;
        while (tokenStart > 0 && !char.IsWhiteSpace(text[tokenStart - 1]) && !char.IsDigit(text[tokenStart - 1]))
        {
            tokenStart--;
        }

        while (tokenStart < p && text[tokenStart] is '(' or '[' or '«' or '"')
        {
            tokenStart++;
        }

        if (tokenStart < p && ResolveUnit(text[tokenStart..p]) is { Category: UnitCategory.Currency } prefix)
        {
            unit = prefix;
            start = tokenStart;
        }

        var suffix = MatchSuffix(text, end, extract, currencyOnly: unit != null);
        unit ??= suffix.Key;
        end = suffix.End;

        var quantity = new Quantity(value * suffix.Multiplier, unit?.Category, unit?.Id, text[start..end].Trim());
        return new Parsed(quantity, start, end);
    }

    private static (UnitKey? Key, int End, double Multiplier) MatchSuffix(string text, int from, bool extract, bool currencyOnly)
    {
        var i = from;
        while (i < text.Length && text[i] == ' ')
        {
            i++;
        }

        var spaced = i > from;
        var tokens = Tokens(text, i);

        var direct = MatchUnitTokens(text, i, tokens, spaced, extract, currencyOnly);
        if (direct is { } d)
        {
            return (d.Key, d.End, 1);
        }

        // "5k", "$2.5M", "3 million dollars", "5 אלף ש"ח"
        if (tokens.Count > 0)
        {
            var first = TrimTrailing(text[i..tokens[0]]);
            if (Multipliers.TryGetValue(first, out var multiplier) && (!spaced || first.Length > 1))
            {
                var afterEnd = i + first.Length;
                var next = afterEnd;
                while (next < text.Length && text[next] == ' ')
                {
                    next++;
                }

                var rest = MatchUnitTokens(text, next, Tokens(text, next), next > afterEnd, extract, currencyOnly);
                return rest is { } r ? (r.Key, r.End, multiplier) : (null, afterEnd, multiplier);
            }
        }

        return (null, from, 1);
    }

    private static (UnitKey Key, int End)? MatchUnitTokens(
        string text, int start, List<int> tokenEnds, bool spaced, bool extract, bool currencyOnly)
    {
        for (var k = tokenEnds.Count - 1; k >= 0; k--)
        {
            var candidate = TrimTrailing(text[start..tokenEnds[k]]);
            if (candidate.Length == 0 || ResolveUnit(candidate) is not { } key)
            {
                continue;
            }

            if (currencyOnly && key.Category != UnitCategory.Currency)
            {
                continue;
            }

            var end = start + candidate.Length;

            // "5 in the box" is not inches: in running text a spaced "in" must end the phrase.
            if (extract && spaced && key.Id == "in" && text[end..].TrimStart().FirstOrDefault() is var next && char.IsLetter(next))
            {
                continue;
            }

            return (key, end);
        }

        return null;
    }

    /// <summary>End positions of up to three space-separated tokens on the same line (stops at numbers).</summary>
    private static List<int> Tokens(string text, int start)
    {
        var ends = new List<int>(3);
        var j = start;
        while (ends.Count < 3 && j < text.Length)
        {
            var tokenStart = j;
            while (j < text.Length && !char.IsWhiteSpace(text[j]))
            {
                j++;
            }

            if (j == tokenStart || (ends.Count > 0 && text[tokenStart..j].Any(char.IsDigit)))
            {
                break;
            }

            ends.Add(j);
            while (j < text.Length && text[j] == ' ')
            {
                j++;
            }
        }

        return ends;
    }

    private static string TrimTrailing(string token) => token.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '»');

    private static AliasIndex BuildIndex()
    {
        var index = new AliasIndex();
        foreach (var unit in UnitCatalog.All)
        {
            var key = new UnitKey(unit.Category, unit.Id);
            foreach (var alias in unit.Aliases)
            {
                index.Add(alias, key, allowFolding: true);
            }
        }

        foreach (var (alias, code) in CurrencyCatalog.Words)
        {
            index.Add(alias, new UnitKey(UnitCategory.Currency, code), allowFolding: true);
        }

        // ISO codes only in capitals: "ALL", "CUP" or "TOP" in lower case are ordinary words.
        foreach (var code in CurrencyCatalog.All.Keys)
        {
            index.Add(code, new UnitKey(UnitCategory.Currency, code), allowFolding: false);
        }

        return index;
    }

    /// <summary>Exact (case-sensitive) lookup first, then a case-insensitive lookup when it is unambiguous.</summary>
    private sealed class AliasIndex
    {
        private readonly Dictionary<string, HashSet<UnitKey>> _exact = new(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<UnitKey>> _folded = new(StringComparer.Ordinal);

        public void Add(string alias, UnitKey key, bool allowFolding)
        {
            var normalized = NormalizeAlias(alias);
            if (normalized.Length == 0)
            {
                return;
            }

            Bucket(_exact, normalized).Add(key);

            // Single characters ("m", "K", "B", "'") are too ambiguous to match case-insensitively.
            if (allowFolding && normalized.Length > 1)
            {
                Bucket(_folded, normalized.ToLowerInvariant()).Add(key);
            }
        }

        public UnitKey? Resolve(string text)
        {
            var normalized = NormalizeAlias(text);
            if (normalized.Length == 0)
            {
                return null;
            }

            if (_exact.TryGetValue(normalized, out var exact) && exact.Count == 1)
            {
                return exact.First();
            }

            if (_folded.TryGetValue(normalized.ToLowerInvariant(), out var folded) && folded.Count == 1)
            {
                return folded.First();
            }

            return null;
        }

        private static HashSet<UnitKey> Bucket(Dictionary<string, HashSet<UnitKey>> map, string key)
        {
            if (!map.TryGetValue(key, out var set))
            {
                set = new HashSet<UnitKey>();
                map[key] = set;
            }

            return set;
        }
    }
}
