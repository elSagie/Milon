using System.Runtime.InteropServices;

namespace Milon;

/// <summary>A spelling correction: the corrected text, and whether it's a near-certain fix (one typo per word).</summary>
public sealed record SpellSuggestion(string Corrected, bool Confident);

/// <summary>
/// Windows' built-in spell checker (ISpellCheckerFactory, the one Windows apps use), for "Did you mean" when Google
/// Translate didn't answer. It runs on this PC and sends nothing anywhere. It covers the languages Windows has spell
/// checking installed for (Settings → Time &amp; language → Language).
/// </summary>
public static class WindowsSpellChecker
{
    // Windows suggestions can be far off (e.g. "transpiration" for "transportassion"), so distant ones aren't offered.
    private const int MaxEdits = 3;
    private static readonly object Gate = new();
    private static readonly Dictionary<string, ISpellChecker?> Checkers = new(StringComparer.OrdinalIgnoreCase);
    private static ISpellCheckerFactory? _factory;
    private static string[]? _supported;
    private static bool _broken;

    /// <summary>Spell-checking language tags installed in Windows, e.g. "en-US", "he-IL".</summary>
    public static IReadOnlyList<string> SupportedLanguages
    {
        get
        {
            lock (Gate)
            {
                return Supported();
            }
        }
    }

    /// <summary>Loads the checkers for these languages ahead of time (COM setup takes tens of milliseconds).</summary>
    public static void WarmUp(params Lang[] languages)
    {
        foreach (var lang in languages)
        {
            Check("a", lang);
        }
    }

    /// <summary>The corrected form of a short text, or null when it's spelled correctly or can't be checked.</summary>
    public static SpellSuggestion? Check(string text, Lang lang)
    {
        if (lang.IsAuto || string.IsNullOrWhiteSpace(text) || !TextUtil.IsShort(text))
        {
            return null;
        }

        lock (Gate)
        {
            try
            {
                var checker = CheckerFor(lang);
                return checker == null ? null : Correct(checker, text);
            }
            catch (Exception ex) when (ex is COMException or InvalidCastException or InvalidComObjectException)
            {
                AppPaths.Log("Windows spell checking failed; it is turned off until Milon restarts.", ex);
                _broken = true;
                Checkers.Clear();
                return null;
            }
        }
    }

    private static SpellSuggestion? Correct(ISpellChecker checker, string text)
    {
        var errors = new List<(int Start, int Length, string Replacement, bool Confident)>();
        var enumerator = checker.Check(text);
        while (enumerator.Next(out var error) == 0)
        {
            var start = (int)error.StartIndex;
            var length = (int)error.Length;
            if (start < 0 || length <= 0 || start + length > text.Length)
            {
                return null;
            }

            var word = text.Substring(start, length);
            var replacement = error.CorrectiveAction switch
            {
                CorrectiveAction.Replace => error.Replacement,
                CorrectiveAction.GetSuggestions => First(checker.Suggest(word)),
                _ => null,
            };

            if (string.IsNullOrWhiteSpace(replacement))
            {
                return null;
            }

            var edits = TextUtil.EditDistance(word.ToLowerInvariant(), replacement.ToLowerInvariant());
            if (edits > MaxEdits || edits * 3 > word.Length)
            {
                return null;
            }

            errors.Add((start, length, replacement, error.CorrectiveAction == CorrectiveAction.Replace || edits <= 1));
        }

        if (errors.Count == 0)
        {
            return null;
        }

        var corrected = text;
        foreach (var (start, length, replacement, _) in errors.OrderByDescending(e => e.Start))
        {
            corrected = corrected.Remove(start, length).Insert(start, replacement);
        }

        return new SpellSuggestion(corrected, errors.All(e => e.Confident));
    }

    private static ISpellChecker? CheckerFor(Lang lang)
    {
        if (_broken)
        {
            return null;
        }

        if (Checkers.TryGetValue(lang.Code, out var cached))
        {
            return cached;
        }

        var tag = TagFor(lang, Supported());
        var checker = tag == null ? null : Factory().CreateSpellChecker(tag);
        Checkers[lang.Code] = checker;
        return checker;
    }

    /// <summary>The installed tag for a language: exact, then the usual region (en → en-US), then any region.</summary>
    internal static string? TagFor(Lang lang, IReadOnlyList<string> supported)
    {
        var code = lang.Code;
        var primary = code.Split('-')[0];
        string[] preferred = primary switch
        {
            "en" => ["en-US", "en-GB"],
            "pt" => ["pt-BR", "pt-PT"],
            "zh" => ["zh-CN"],
            _ => [],
        };

        return supported.FirstOrDefault(t => t.Equals(code, StringComparison.OrdinalIgnoreCase))
            ?? preferred.FirstOrDefault(p => supported.Contains(p, StringComparer.OrdinalIgnoreCase))
            ?? supported.FirstOrDefault(t => t.Split('-')[0].Equals(primary, StringComparison.OrdinalIgnoreCase));
    }

    private static string[] Supported()
    {
        if (_supported != null)
        {
            return _supported;
        }

        try
        {
            _supported = _broken ? [] : All(Factory().SupportedLanguages).ToArray();
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            AppPaths.Log("Windows spell checking is not available.", ex);
            _broken = true;
            _supported = [];
        }

        return _supported;
    }

    private static ISpellCheckerFactory Factory() => _factory ??= (ISpellCheckerFactory)new SpellCheckerFactoryClass();

    private static string? First(IEnumString strings)
    {
        var one = new string[1];
        return strings.Next(1, one, IntPtr.Zero) == 0 ? one[0] : null;
    }

    private static IEnumerable<string> All(IEnumString strings)
    {
        var one = new string[1];
        while (strings.Next(1, one, IntPtr.Zero) == 0)
        {
            yield return one[0];
        }
    }

    private enum CorrectiveAction
    {
        None = 0,
        GetSuggestions = 1,
        Replace = 2,
        Delete = 3,
    }

    [ComImport, Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")]
    private class SpellCheckerFactoryClass
    {
    }

    [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellCheckerFactory
    {
        IEnumString SupportedLanguages { [return: MarshalAs(UnmanagedType.Interface)] get; }

        int IsSupported([MarshalAs(UnmanagedType.LPWStr)] string languageTag);

        [return: MarshalAs(UnmanagedType.Interface)]
        ISpellChecker CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string languageTag);
    }

    [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellChecker
    {
        string LanguageTag { [return: MarshalAs(UnmanagedType.LPWStr)] get; }

        [return: MarshalAs(UnmanagedType.Interface)]
        IEnumSpellingError Check([MarshalAs(UnmanagedType.LPWStr)] string text);

        [return: MarshalAs(UnmanagedType.Interface)]
        IEnumString Suggest([MarshalAs(UnmanagedType.LPWStr)] string word);
    }

    [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumSpellingError
    {
        /// <returns>S_OK (0) with an error, S_FALSE (1) when there are no more.</returns>
        [PreserveSig]
        int Next([MarshalAs(UnmanagedType.Interface)] out ISpellingError value);
    }

    [ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellingError
    {
        uint StartIndex { get; }

        uint Length { get; }

        CorrectiveAction CorrectiveAction { get; }

        string Replacement { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
    }

    [ComImport, Guid("00000101-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumString
    {
        [PreserveSig]
        int Next(int count, [MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr, SizeParamIndex = 0), Out] string[] items, IntPtr fetched);
    }
}
