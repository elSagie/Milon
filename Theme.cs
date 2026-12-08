using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace Milon;

/// <summary>Colors used by the popup card.</summary>
internal sealed class Palette
{
    public static readonly Palette Light = new(
        accent: 0x005FB8, ink: 0x1F2328, muted: 0x5F6B7A, error: 0xB42318, line: 0xD5DBE3,
        headerBg: 0xF3F6FA, cardBg: 0xFFFFFF, chipBg: 0xE9F0FA, activeBg: 0xCFE0F7);

    // Close to the Windows 11 dark surfaces (Mica/flyout greys, light-blue accent text).
    public static readonly Palette Dark = new(
        accent: 0x60CDFF, ink: 0xF2F2F2, muted: 0xA9B1BB, error: 0xFF99A4, line: 0x3F444B,
        headerBg: 0x202327, cardBg: 0x2B2D31, chipBg: 0x383C43, activeBg: 0x2F4A66);

    private Palette(int accent, int ink, int muted, int error, int line, int headerBg, int cardBg, int chipBg, int activeBg)
    {
        Accent = Make(accent);
        Ink = Make(ink);
        Muted = Make(muted);
        Error = Make(error);
        Line = Make(line);
        HeaderBg = Make(headerBg);
        CardBg = Make(cardBg);
        ChipBg = Make(chipBg);
        ActiveBg = Make(activeBg);
    }

    public SolidColorBrush Accent { get; }
    public SolidColorBrush Ink { get; }
    public SolidColorBrush Muted { get; }
    public SolidColorBrush Error { get; }
    public SolidColorBrush Line { get; }
    public SolidColorBrush HeaderBg { get; }
    public SolidColorBrush CardBg { get; }
    public SolidColorBrush ChipBg { get; }
    public SolidColorBrush ActiveBg { get; }

    private static SolidColorBrush Make(int rgb)
    {
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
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
