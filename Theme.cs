using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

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

internal static class PopupStyles
{
    public static PopupStyle Parse(string? value) =>
        Enum.TryParse<PopupStyle>(value, ignoreCase: true, out var style) && Enum.IsDefined(style) && !int.TryParse(value, out _)
            ? style
            : PopupStyle.Bridge;

    public static string DisplayName(PopupStyle style) => style switch
    {
        PopupStyle.Bridge => L.T("Bridge – colored tiles (default)"),
        PopupStyle.Dictionary => L.T("Dictionary page – serif, paper tones"),
        PopupStyle.Ticket => L.T("Ticket – stub with a language stamp"),
        _ => L.T("Classic – plain and clean (as in 1.0)"),
    };
}

/// <summary>Colors, fonts and shapes of one popup style in light or dark mode.</summary>
internal sealed class Skin
{
    private static readonly Dictionary<(PopupStyle, bool), Skin> Cache = new();

    private Skin()
    {
    }

    public PopupStyle Style { get; private init; }
    public bool Dark { get; private init; }

    public SolidColorBrush Bg { get; private init; } = null!;
    public SolidColorBrush Ink { get; private init; } = null!;
    public SolidColorBrush Muted { get; private init; } = null!;
    public SolidColorBrush Error { get; private init; } = null!;
    public SolidColorBrush Line { get; private init; } = null!;
    public SolidColorBrush Accent { get; private init; } = null!;
    /// <summary>Text drawn on top of the accent color (logo mark, badges).</summary>
    public SolidColorBrush MarkInk { get; private init; } = null!;
    public SolidColorBrush HeadBg { get; private init; } = null!;
    public SolidColorBrush HeadInk { get; private init; } = null!;
    public SolidColorBrush HeadMuted { get; private init; } = null!;
    public SolidColorBrush FootBg { get; private init; } = null!;
    public SolidColorBrush TabOn { get; private init; } = null!;
    public SolidColorBrush TabOnInk { get; private init; } = null!;
    // Source half of the frame and the words in the source language.
    public SolidColorBrush Src { get; private init; } = null!;
    public SolidColorBrush SrcInk { get; private init; } = null!;
    public SolidColorBrush SrcChip { get; private init; } = null!;
    public SolidColorBrush SrcLine { get; private init; } = null!;
    // Target half of the frame and the words in the target language.
    public SolidColorBrush Tgt { get; private init; } = null!;
    public SolidColorBrush TgtInk { get; private init; } = null!;
    public SolidColorBrush TgtChip { get; private init; } = null!;
    public SolidColorBrush TgtLine { get; private init; } = null!;
    public SolidColorBrush Chip { get; private init; } = null!;

    public FontFamily UiFont { get; private init; } = null!;
    public FontFamily HeadFont { get; private init; } = null!;
    public FontFamily HebrewFont { get; private init; } = null!;
    public FontFamily LabelFont { get; private init; } = null!;
    public FontWeight HeadWeight { get; private init; }
    /// <summary>Upper-case labels (language names, tabs, section titles).</summary>
    public bool UpperLabels { get; private init; }
    public double ChipRadius { get; private init; }
    public double TagRadius { get; private init; }
    public double MarkRadius { get; private init; }

    // Built-in Windows fonts for scripts Segoe UI doesn't cover (or covers poorly).
    private static readonly Dictionary<string, FontFamily> ScriptFonts = new(StringComparer.Ordinal);

    /// <summary>Headword font for a language: the style's own fonts for Latin, Greek, Cyrillic and Hebrew, a Windows font for the rest.</summary>
    public FontFamily FontFor(Lang lang) => lang.Code switch
    {
        "zh-TW" => Shared("Microsoft JhengHei UI, Microsoft YaHei UI, Segoe UI"),
        "ja" => Shared("Yu Gothic UI, Meiryo UI, Segoe UI"),
        _ => FontFor(lang.IsAuto ? Script.Latin : lang.Script),
    };

    public FontFamily FontFor(Script script) => script switch
    {
        Script.Latin or Script.Greek or Script.Cyrillic or Script.Armenian or Script.Georgian or Script.Other => HeadFont,
        Script.Hebrew => HebrewFont,
        Script.Arabic or Script.Thaana => Style == PopupStyle.Dictionary ? Shared("Times New Roman, Segoe UI") : Shared("Segoe UI"),
        Script.Han => Shared("Microsoft YaHei UI, Segoe UI"),
        Script.Kana => Shared("Yu Gothic UI, Meiryo UI, Segoe UI"),
        Script.Hangul => Shared("Malgun Gothic, Segoe UI"),
        Script.Thai or Script.Lao or Script.Khmer => Shared("Leelawadee UI, Segoe UI"),
        Script.Myanmar => Shared("Myanmar Text, Segoe UI"),
        Script.Ethiopic => Shared("Ebrima, Segoe UI"),
        _ => Shared("Nirmala UI, Segoe UI"), // Indic scripts
    };

    private static FontFamily Shared(string names)
    {
        lock (ScriptFonts)
        {
            if (!ScriptFonts.TryGetValue(names, out var family))
            {
                family = new FontFamily(names);
                ScriptFonts[names] = family;
            }

            return family;
        }
    }

    /// <summary>
    /// Loads the fonts of the user's two languages ahead of time, so the first Chinese, Japanese or Indic popup
    /// isn't delayed by a font load (about 50–200 ms, once per session).
    /// </summary>
    public static void WarmUp(params Lang[] languages)
    {
        var skin = Get(PopupStyle.Bridge, dark: false);
        foreach (var lang in languages.Distinct())
        {
            if (lang.Script is Script.Latin or Script.Hebrew)
            {
                continue;
            }

            var typeface = new Typeface(skin.FontFor(lang), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            var sample = lang.NativeName.Length > 0 ? lang.NativeName : "a";
            _ = new FormattedText(sample, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 24, Brushes.Black, 1.0).Width;
        }
    }

    public static Skin Get(PopupStyle style, bool dark)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue((style, dark), out var skin))
            {
                skin = Create(style, dark);
                Cache[(style, dark)] = skin;
            }

            return skin;
        }
    }

    private static Skin Create(PopupStyle style, bool dark)
    {
        // bg, ink, muted, line, accent, markInk, headBg, headInk, headMuted, footBg, tabOn, tabOnInk,
        // src, srcInk, srcChip, srcLine, tgt, tgtInk, tgtChip, tgtLine, chip
        string[] c = (style, dark) switch
        {
            (PopupStyle.Dictionary, false) => new[]
            {
                "#FBF6EC", "#24212B", "#7D7366", "#E4D9C5", "#2C3E8C", "#FBF6EC", "#F3EBDB", "#24212B", "#7D7366", "#F6EFE1", "#FFFDF7", "#2C3E8C",
                "#FFFDF8", "#2C3E8C", "#EEF0FA", "#D6DBF1", "#FFFDF8", "#9A3B1E", "#F8ECE4", "#EDD3C5", "#EFE7D6",
            },
            (PopupStyle.Dictionary, true) => new[]
            {
                "#1F1D1A", "#EFE8DA", "#A89E8F", "#3D3832", "#A9B8FF", "#1F1D1A", "#191714", "#EFE8DA", "#A89E8F", "#1B1916", "#2B2824", "#A9B8FF",
                "#26231F", "#A9B8FF", "#262A3D", "#353B57", "#26231F", "#F0A27F", "#3A2820", "#573A2C", "#2E2A25",
            },
            (PopupStyle.Ticket, false) => new[]
            {
                "#FFFFFF", "#1D1D1F", "#7B7566", "#E8DCBD", "#E4572E", "#FFFFFF", "#1D1D1F", "#F5F1E6", "#B9B2A2", "#FBF8EF", "#E4572E", "#FFFFFF",
                "#FFF4D6", "#1D1D1F", "#FFF4D6", "#F0DFAE", "#FFF4D6", "#C8431C", "#FDE5DC", "#F6C6B5", "#F3EFE4",
            },
            (PopupStyle.Ticket, true) => new[]
            {
                "#141414", "#F5F1E6", "#A59E8C", "#3A3426", "#FF7A50", "#141414", "#000000", "#F5F1E6", "#A59E8C", "#181816", "#FF7A50", "#141414",
                "#2A2416", "#F5F1E6", "#2A2416", "#463C22", "#2A2416", "#FF8A62", "#3A2219", "#5A3224", "#222120",
            },
            // Classic: the 1.0 palette; both halves and all chips share the same neutral colors.
            (PopupStyle.Classic, false) => new[]
            {
                "#FFFFFF", "#1F2328", "#5F6B7A", "#D5DBE3", "#005FB8", "#FFFFFF", "#F3F6FA", "#1F2328", "#5F6B7A", "#FFFFFF", "#CFE0F7", "#1F2328",
                "#FFFFFF", "#1F2328", "#E9F0FA", "#E9F0FA", "#FFFFFF", "#1F2328", "#E9F0FA", "#E9F0FA", "#E9F0FA",
            },
            (PopupStyle.Classic, true) => new[]
            {
                "#2B2D31", "#F2F2F2", "#A9B1BB", "#3F444B", "#60CDFF", "#2B2D31", "#202327", "#F2F2F2", "#A9B1BB", "#2B2D31", "#2F4A66", "#F2F2F2",
                "#2B2D31", "#F2F2F2", "#383C43", "#383C43", "#2B2D31", "#F2F2F2", "#383C43", "#383C43", "#383C43",
            },
            (_, true) => new[]
            {
                "#16181D", "#EEF0F4", "#9AA3B2", "#2A2E37", "#A99CFF", "#16181D", "#1B1E24", "#EEF0F4", "#9AA3B2", "#1B1E24", "#2A2550", "#C9C0FF",
                "#10302B", "#5EEAD4", "#10302B", "#1D4A42", "#251F47", "#C2B8FF", "#251F47", "#3A3270", "#232730",
            },
            _ => new[]
            {
                "#FFFFFF", "#1B1F27", "#667085", "#E6E8EF", "#5B4BDB", "#FFFFFF", "#FAFBFF", "#1B1F27", "#667085", "#FAFBFF", "#ECE9FF", "#4535C7",
                "#E6F6F2", "#0F766E", "#E6F6F2", "#C3EBE1", "#F0ECFF", "#5B4BDB", "#F0ECFF", "#DCD4FF", "#F1F3F7",
            },
        };

        // Not "Segoe UI Variable": WPF can't shape variable fonts fully, and some Hebrew
        // letter + niqqud combinations (e.g. hiriq before yod) came out as a missing-glyph box.
        var ui = new FontFamily("Segoe UI");
        var display = ui;
        var bahnschrift = new FontFamily("Bahnschrift, Segoe UI");

        return new Skin
        {
            Style = style,
            Dark = dark,
            Bg = B(c[0]), Ink = B(c[1]), Muted = B(c[2]), Line = B(c[3]), Accent = B(c[4]), MarkInk = B(c[5]),
            HeadBg = B(c[6]), HeadInk = B(c[7]), HeadMuted = B(c[8]), FootBg = B(c[9]), TabOn = B(c[10]), TabOnInk = B(c[11]),
            Src = B(c[12]), SrcInk = B(c[13]), SrcChip = B(c[14]), SrcLine = B(c[15]),
            Tgt = B(c[16]), TgtInk = B(c[17]), TgtChip = B(c[18]), TgtLine = B(c[19]), Chip = B(c[20]),
            Error = B(dark ? "#FF99A4" : "#B42318"),
            UiFont = ui,
            HeadFont = style switch
            {
                PopupStyle.Dictionary => new FontFamily("Georgia, Cambria, Times New Roman"),
                PopupStyle.Ticket => bahnschrift,
                _ => display,
            },
            HebrewFont = style switch
            {
                PopupStyle.Dictionary => new FontFamily("Frank Ruehl CLM, FrankRuehl, David, Times New Roman"),
                PopupStyle.Ticket => new FontFamily("Segoe UI"),
                _ => display,
            },
            LabelFont = style == PopupStyle.Ticket ? bahnschrift : ui,
            HeadWeight = style == PopupStyle.Dictionary ? FontWeights.Normal : FontWeights.SemiBold,
            UpperLabels = style == PopupStyle.Ticket,
            ChipRadius = style switch { PopupStyle.Dictionary => 3, PopupStyle.Ticket or PopupStyle.Classic => 4, _ => 11 },
            TagRadius = style switch { PopupStyle.Dictionary => 3, PopupStyle.Ticket => 2, _ => 4 },
            MarkRadius = style switch { PopupStyle.Dictionary => 4, PopupStyle.Ticket => 3, _ => 6 },
        };
    }

    private static SolidColorBrush B(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}

/// <summary>Theme setting values: "System" (follow Windows), "Light" or "Dark".</summary>
internal static class ThemeHelper
{
    public const string FollowWindows = "System";
    public const string LightTheme = "Light";
    public const string DarkTheme = "Dark";

    public static readonly string[] Choices = { FollowWindows, LightTheme, DarkTheme };

    public static string DisplayName(string choice) => choice switch
    {
        DarkTheme => L.T("Dark"),
        LightTheme => L.T("Light"),
        _ => L.T("System"),
    };

    public static string Normalize(string? value) =>
        string.Equals(value, DarkTheme, StringComparison.OrdinalIgnoreCase) ? DarkTheme
        : string.Equals(value, LightTheme, StringComparison.OrdinalIgnoreCase) ? LightTheme
        : FollowWindows;

    /// <summary>Settings → Personalization → Colors → "Choose your default app mode".</summary>
    public static bool WindowsAppsUseDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool IsDark(string? setting) => Normalize(setting) switch
    {
        DarkTheme => true,
        LightTheme => false,
        _ => WindowsAppsUseDarkMode() && !SystemParameters.HighContrast,
    };

    /// <summary>WPF's built-in Windows 11 (Fluent) theme; System follows the Windows app mode live.</summary>
    public static ThemeMode ToThemeMode(string? setting) => Normalize(setting) switch
    {
        DarkTheme => ThemeMode.Dark,
        LightTheme => ThemeMode.Light,
        _ => ThemeMode.System,
    };

    /// <summary>Dark/light native title bar (Windows 10 20H1+ / Windows 11).</summary>
    public static void ApplyTitleBar(Window window, bool dark)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var value = dark ? 1 : 0;
        NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
    }

    /// <summary>Tray context menu colors (WinForms dark mode).</summary>
    public static void ApplyWinFormsColorMode(string? setting)
    {
        try
        {
            System.Windows.Forms.Application.SetColorMode(Normalize(setting) switch
            {
                DarkTheme => System.Windows.Forms.SystemColorMode.Dark,
                LightTheme => System.Windows.Forms.SystemColorMode.Classic,
                _ => System.Windows.Forms.SystemColorMode.System,
            });
        }
        catch (Exception ex)
        {
            AppPaths.Log("Setting the WinForms color mode failed.", ex);
        }
    }
}
