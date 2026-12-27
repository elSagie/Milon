namespace Milon.Mac;

// Platform-neutral on purpose (no AppKit), so Milon.Core.Tests can test it on any OS.

[Flags]
public enum MacModifiers
{
    None = 0,
    Control = 1,
    Option = 2,
    Shift = 4,
    Command = 8,
}

public enum MacMouseButton
{
    Left,
    Right,
    Middle,
}

/// <summary>Mac defaults. The Windows ones (Ctrl+F10, Ctrl+Right-click) clash on a Mac: F-keys are media keys and Ctrl+click is a right-click.</summary>
public static class MacDefaults
{
    public const string TranslateHotkey = "Ctrl+Option+T";
    public const string ThesaurusHotkey = "Ctrl+Option+S";
    public const string TranslateMouse = "Option+RightClick";
    public const string ThesaurusMouse = "Option+Shift+RightClick";
}

internal static class MacModifierText
{
    public static bool TryParse(string token, ref MacModifiers modifiers)
    {
        switch (token.ToLowerInvariant())
        {
            case "ctrl":
            case "control":
            case "⌃":
                modifiers |= MacModifiers.Control;
                return true;
            case "option":
            case "opt":
            case "alt":
            case "⌥":
                modifiers |= MacModifiers.Option;
                return true;
            case "shift":
            case "⇧":
                modifiers |= MacModifiers.Shift;
                return true;
            case "cmd":
            case "command":
            case "⌘":
                modifiers |= MacModifiers.Command;
                return true;
            default:
                return false;
        }
    }

    /// <summary>"Ctrl+Option+T": the form saved in settings.json.</summary>
    public static string Format(MacModifiers modifiers, string last)
    {
        var parts = new List<string>(5);
        if (modifiers.HasFlag(MacModifiers.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(MacModifiers.Option)) parts.Add("Option");
        if (modifiers.HasFlag(MacModifiers.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(MacModifiers.Command)) parts.Add("Cmd");
        parts.Add(last);
        return string.Join("+", parts);
    }

    /// <summary>"⌃⌥T": how macOS menus show shortcuts.</summary>
    public static string Symbols(MacModifiers modifiers) =>
        (modifiers.HasFlag(MacModifiers.Control) ? "⌃" : "")
        + (modifiers.HasFlag(MacModifiers.Option) ? "⌥" : "")
        + (modifiers.HasFlag(MacModifiers.Shift) ? "⇧" : "")
        + (modifiers.HasFlag(MacModifiers.Command) ? "⌘" : "");
}

/// <summary>A global keyboard shortcut: modifiers plus a key, by its macOS virtual key code (kVK_*).</summary>
public readonly record struct MacHotkey(MacModifiers Modifiers, ushort KeyCode, string KeyName)
{
    private static readonly Dictionary<string, ushort> Keys = BuildKeys();

    public static bool TryParse(string? text, out MacHotkey hotkey)
    {
        hotkey = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var modifiers = MacModifiers.None;
        string? keyName = null;
        foreach (var token in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (MacModifierText.TryParse(token, ref modifiers))
            {
                continue;
            }

            if (keyName != null || !Keys.ContainsKey(token))
            {
                return false;
            }

            keyName = Keys.Keys.First(k => k.Equals(token, StringComparison.OrdinalIgnoreCase));
        }

        if (keyName == null)
        {
            return false;
        }

        hotkey = new MacHotkey(modifiers, Keys[keyName], keyName);
        return true;
    }

    /// <summary>Keys without modifiers are only accepted for function keys, otherwise normal typing breaks.</summary>
    public bool IsSafe => Modifiers != MacModifiers.None || (KeyName.Length > 1 && KeyName[0] == 'F' && char.IsDigit(KeyName[1]));

    /// <summary>Carbon modifier flags for RegisterEventHotKey.</summary>
    public uint CarbonModifiers =>
        (Modifiers.HasFlag(MacModifiers.Command) ? 0x0100u : 0)
        | (Modifiers.HasFlag(MacModifiers.Shift) ? 0x0200u : 0)
        | (Modifiers.HasFlag(MacModifiers.Option) ? 0x0800u : 0)
        | (Modifiers.HasFlag(MacModifiers.Control) ? 0x1000u : 0);

    public string Display => MacModifierText.Symbols(Modifiers) + KeyName;

    public override string ToString() => MacModifierText.Format(Modifiers, KeyName);

    private static Dictionary<string, ushort> BuildKeys()
    {
        var keys = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
        // kVK_ANSI_* codes follow the US keyboard layout's physical positions.
        ushort[] letters = [0x00, 0x0B, 0x08, 0x02, 0x0E, 0x03, 0x05, 0x04, 0x22, 0x26, 0x28, 0x25, 0x2E, 0x2D, 0x1F, 0x23, 0x0C, 0x0F, 0x01, 0x11, 0x20, 0x09, 0x0D, 0x07, 0x10, 0x06];
        for (var i = 0; i < letters.Length; i++)
        {
            keys[((char)('A' + i)).ToString()] = letters[i];
        }

        ushort[] digits = [0x1D, 0x12, 0x13, 0x14, 0x15, 0x17, 0x16, 0x1A, 0x1C, 0x19];
        for (var i = 0; i < digits.Length; i++)
        {
            keys[i.ToString(System.Globalization.CultureInfo.InvariantCulture)] = digits[i];
        }

        ushort[] functionKeys = [0x7A, 0x78, 0x63, 0x76, 0x60, 0x61, 0x62, 0x64, 0x65, 0x6D, 0x67, 0x6F, 0x69, 0x6B, 0x71, 0x6A, 0x40, 0x4F, 0x50, 0x5A];
        for (var i = 0; i < functionKeys.Length; i++)
        {
            keys["F" + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)] = functionKeys[i];
        }

        keys["Space"] = 0x31;
        keys["Return"] = 0x24;
        keys["Tab"] = 0x30;
        keys["Escape"] = 0x35;
        keys["Left"] = 0x7B;
        keys["Right"] = 0x7C;
        keys["Down"] = 0x7D;
        keys["Up"] = 0x7E;
        return keys;
    }
}

/// <summary>A mouse shortcut, e.g. Option+RightClick on a word.</summary>
public readonly record struct MacMouseTrigger(MacModifiers Modifiers, MacMouseButton Button)
{
    public static bool TryParse(string? text, out MacMouseTrigger trigger)
    {
        trigger = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var modifiers = MacModifiers.None;
        MacMouseButton? button = null;
        foreach (var token in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (MacModifierText.TryParse(token, ref modifiers))
            {
                continue;
            }

            MacMouseButton? parsed = token.ToLowerInvariant() switch
            {
                "leftclick" or "left" or "click" => MacMouseButton.Left,
                "rightclick" or "right" => MacMouseButton.Right,
                "middleclick" or "middle" => MacMouseButton.Middle,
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

        trigger = new MacMouseTrigger(modifiers, button.Value);
        return true;
    }

    /// <summary>Plain left/right clicks would hijack normal mouse use, so they need a modifier.</summary>
    public bool IsSafe => Modifiers != MacModifiers.None || Button == MacMouseButton.Middle;

    public override string ToString() => MacModifierText.Format(Modifiers, Button switch
    {
        MacMouseButton.Left => "LeftClick",
        MacMouseButton.Right => "RightClick",
        _ => "MiddleClick",
    });
}
