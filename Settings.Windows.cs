using System.Windows.Input;
using Microsoft.Win32;

namespace Milon;

// The Windows-only parts of the settings: the Run key for "Start with Windows" and shortcut parsing with WPF key types.

internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Milon";
    private const string LegacyValueName = "InstantTranslator";

    public static void Apply(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
        key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        if (enabled && !string.IsNullOrEmpty(Environment.ProcessPath))
        {
            key.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
        }
        else if (key.GetValue(ValueName) != null)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    /// <summary>Used by the installer on uninstall, so Windows doesn't try to start a removed program.</summary>
    public static void RemoveAll()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
        key?.DeleteValue(LegacyValueName, throwOnMissingValue: false);
    }
}

internal static class ModifierText
{
    public static bool TryParseModifier(string token, ref ModifierKeys modifiers)
    {
        switch (token.ToLowerInvariant())
        {
            case "ctrl":
            case "control":
                modifiers |= ModifierKeys.Control;
                return true;
            case "alt":
                modifiers |= ModifierKeys.Alt;
                return true;
            case "shift":
                modifiers |= ModifierKeys.Shift;
                return true;
            case "win":
            case "windows":
                modifiers |= ModifierKeys.Windows;
                return true;
            default:
                return false;
        }
    }

    public static string Format(ModifierKeys modifiers, string last)
    {
        var parts = new List<string>(5);
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(last);
        return string.Join("+", parts);
    }

    /// <summary>Physical modifier state; safe to call from any thread, including the mouse-hook thread.</summary>
    public static ModifierKeys Current()
    {
        var m = ModifierKeys.None;
        if (NativeMethods.IsKeyDown(NativeMethods.VK_CONTROL)) m |= ModifierKeys.Control;
        if (NativeMethods.IsKeyDown(NativeMethods.VK_MENU)) m |= ModifierKeys.Alt;
        if (NativeMethods.IsKeyDown(NativeMethods.VK_SHIFT)) m |= ModifierKeys.Shift;
        if (NativeMethods.IsKeyDown(NativeMethods.VK_LWIN) || NativeMethods.IsKeyDown(NativeMethods.VK_RWIN)) m |= ModifierKeys.Windows;
        return m;
    }
}

public readonly record struct HotkeyCombo(ModifierKeys Modifiers, Key Key)
{
    public static bool TryParse(string? text, out HotkeyCombo combo)
    {
        combo = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var modifiers = ModifierKeys.None;
        Key? key = null;
        foreach (var token in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (ModifierText.TryParseModifier(token, ref modifiers))
            {
                continue;
            }

            if (key != null || !TryParseKey(token, out var parsed))
            {
                return false;
            }

            key = parsed;
        }

        if (key == null)
        {
            return false;
        }

        combo = new HotkeyCombo(modifiers, key.Value);
        return true;
    }

    /// <summary>Keys without modifiers are only accepted for function keys, otherwise normal typing breaks.</summary>
    public bool IsSafe => Modifiers != ModifierKeys.None || Key is >= Key.F1 and <= Key.F24;

    public override string ToString() => ModifierText.Format(Modifiers, KeyName(Key));

    public static string KeyName(Key key) =>
        key is >= Key.D0 and <= Key.D9 ? ((int)(key - Key.D0)).ToString() : key.ToString();

    public static bool IsModifierKey(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    private static bool TryParseKey(string token, out Key key)
    {
        key = Key.None;
        if (token.Length == 1 && char.IsDigit(token[0]))
        {
            key = Key.D0 + (token[0] - '0');
            return true;
        }

        if (token.All(char.IsDigit))
        {
            return false;
        }

        return Enum.TryParse(token, ignoreCase: true, out key)
            && Enum.IsDefined(key)
            && key != Key.None
            && !IsModifierKey(key);
    }
}

public readonly record struct MouseTrigger(ModifierKeys Modifiers, MouseTriggerButton Button)
{
    public static bool TryParse(string? text, out MouseTrigger trigger)
    {
        trigger = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var modifiers = ModifierKeys.None;
        MouseTriggerButton? button = null;
        foreach (var token in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (ModifierText.TryParseModifier(token, ref modifiers))
            {
                continue;
            }

            MouseTriggerButton? parsed = token.ToLowerInvariant() switch
            {
                "leftclick" or "left" => MouseTriggerButton.Left,
                "rightclick" or "right" => MouseTriggerButton.Right,
                "middleclick" or "middle" or "wheelclick" => MouseTriggerButton.Middle,
                "x1click" or "x1" or "backclick" => MouseTriggerButton.XButton1,
                "x2click" or "x2" or "forwardclick" => MouseTriggerButton.XButton2,
                _ => null,
            };

            if (parsed == null || button != null)
            {
                return false;
            }

            button = parsed;
        }

        if (button == null)
        {
            return false;
        }

        trigger = new MouseTrigger(modifiers, button.Value);
        return true;
    }

    /// <summary>Plain left/right clicks would hijack normal mouse use, so they need a modifier.</summary>
    public bool IsSafe => Modifiers != ModifierKeys.None
        || Button is not (MouseTriggerButton.Left or MouseTriggerButton.Right);

    public override string ToString() => ModifierText.Format(Modifiers, Button switch
    {
        MouseTriggerButton.Left => "LeftClick",
        MouseTriggerButton.Right => "RightClick",
        MouseTriggerButton.Middle => "MiddleClick",
        MouseTriggerButton.XButton1 => "X1Click",
        _ => "X2Click",
    });
}
