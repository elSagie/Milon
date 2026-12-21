using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Input;
using Microsoft.Win32;

namespace Milon;

public static class TranslationProviders
{
    public const string Google = "Google";
    public const string Azure = "Azure";

    public static string Normalize(string? value) =>
        string.Equals(value?.Trim(), Azure, StringComparison.OrdinalIgnoreCase) ? Azure : Google;
}

/// <summary>Encrypts secrets for the current Windows user (DPAPI), so settings.json holds no plain-text key.</summary>
public static class SecretProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Milon.Settings.v1");

    public static string Protect(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return "";
        }

        var data = ProtectedData.Protect(Encoding.UTF8.GetBytes(secret.Trim()), Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(data);
    }

    /// <summary>Empty when there is no secret or it was encrypted by another user or machine.</summary>
    public static string Unprotect(string? encrypted)
    {
        if (string.IsNullOrWhiteSpace(encrypted))
        {
            return "";
        }

        try
        {
            var data = ProtectedData.Unprotect(Convert.FromBase64String(encrypted), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(data);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            AppPaths.Log("A saved key could not be decrypted (settings copied from another user or PC?).", ex);
            return "";
        }
    }
}

public enum MouseTriggerButton
{
    Left,
    Right,
    Middle,
    XButton1,
    XButton2,
}

public sealed class AppSettings
{
    // Language pair: text in My language is translated to the Other language, anything else to My language.
    // The defaults keep settings from before 2.0 (Hebrew ⇄ English, English UI); new installs use CreateNew().
    public string MyLanguage { get; set; } = "he";
    public string OtherLanguage { get; set; } = "en";
    /// <summary>UI language code; empty = the same as My language (English when it has no UI translation).</summary>
    public string UiLanguage { get; set; } = "en";

    // An empty string disables a shortcut.
    public string TranslateHotkey { get; set; } = "Ctrl+F10";
    public string ThesaurusHotkey { get; set; } = "Ctrl+F11";
    public string TranslateMouse { get; set; } = "Ctrl+RightClick";
    public string ThesaurusMouse { get; set; } = "Ctrl+Shift+RightClick";

    public bool MouseTriggersEnabled { get; set; } = true;
    public bool UseDoubleClickFallback { get; set; } = true;
    /// <summary>Read the word from the screen (Windows OCR) when it can't be read directly.</summary>
    public bool UseOcrFallback { get; set; } = true;
    public bool RestoreClipboard { get; set; } = true;
    public bool CloseWhenClickingOutside { get; set; } = true;
    public bool StartWithWindows { get; set; }
    /// <summary>Once a day, ask GitHub whether a newer release exists (notify only; not used by the Store package).</summary>
    public bool CheckForUpdates { get; set; } = true;
    public DateTime? LastUpdateCheckUtc { get; set; }
    /// <summary>The newest version the user was already told about, so each release is announced once.</summary>
    public string NotifiedUpdateVersion { get; set; } = "";
    /// <summary>"System" follows the Windows app mode; "Light" or "Dark" force a theme.</summary>
    public string Theme { get; set; } = "System";
    /// <summary>"Bridge" (default), "Dictionary" or "Ticket".</summary>
    public string PopupStyle { get; set; } = nameof(Milon.PopupStyle.Bridge);
    public double PopupFontSize { get; set; } = 14;
    public int MaxSynonymsPerGroup { get; set; } = 15;
    public bool FirstRunTipShown { get; set; }

    /// <summary>Open the converter when the clicked/selected text is a number, price or measurement.</summary>
    public bool AutoConvertNumbers { get; set; } = true;
    /// <summary>ISO code; empty = the currency of the Windows region.</summary>
    public string HomeCurrency { get; set; } = "";
    public string LastConvertCategory { get; set; } = nameof(UnitCategory.Currency);
    /// <summary>Last [from, to] unit ids per converter category.</summary>
    public Dictionary<string, string[]> LastUnits { get; set; } = new();

    /// <summary>"Google" (free, default) or "Azure" (needs the user's Azure Translator key).</summary>
    public string TranslationProvider { get; set; } = TranslationProviders.Google;
    /// <summary>Azure Translator key, encrypted for the current Windows user (DPAPI). Use <see cref="AzureTranslatorKey"/>.</summary>
    public string AzureTranslatorKeyEncrypted { get; set; } = "";
    /// <summary>Azure resource region, e.g. "westeurope"; empty or "global" for a global resource.</summary>
    public string AzureTranslatorRegion { get; set; } = "";
    /// <summary>Sent to MyMemory to raise its free limit from 5,000 to 50,000 characters a day.</summary>
    public string MyMemoryEmail { get; set; } = "";

    [JsonIgnore]
    public string AzureTranslatorKey
    {
        get => SecretProtector.Unprotect(AzureTranslatorKeyEncrypted);
        set => AzureTranslatorKeyEncrypted = SecretProtector.Protect(value);
    }

    [JsonIgnore]
    public bool HasAzureKey => !string.IsNullOrWhiteSpace(AzureTranslatorKeyEncrypted);

    [JsonIgnore]
    public Lang My => Lang.Find(MyLanguage) is { IsAuto: false } lang ? lang : Lang.Hebrew;

    [JsonIgnore]
    public Lang Other => Lang.Find(OtherLanguage) is { IsAuto: false } lang && lang != My
        ? lang
        : My == Lang.English ? Lang.Hebrew : Lang.English;

    /// <summary>The UI language code to load (English when there is no translation for it).</summary>
    [JsonIgnore]
    public string UiCode => string.IsNullOrWhiteSpace(UiLanguage) ? My.Code : UiLanguage.Trim();

    /// <summary>Defaults for a new install: My language is the Windows display language (English if unknown).</summary>
    public static AppSettings CreateNew()
    {
        var my = Lang.FromCulture(System.Globalization.CultureInfo.CurrentUICulture) is { IsAuto: false } lang ? lang : Lang.English;
        return new AppSettings
        {
            MyLanguage = my.Code,
            OtherLanguage = (my == Lang.English ? Lang.Hebrew : Lang.English).Code,
            UiLanguage = "",
        };
    }

    public AppSettings Clone()
    {
        var copy = (AppSettings)MemberwiseClone();
        copy.LastUnits = new Dictionary<string, string[]>(LastUnits ?? new());
        return copy;
    }
}

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public SettingsStore(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(AppPaths.DataFolder, "settings.json");
    }

    public string FilePath { get; }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                return Deserialize(File.ReadAllText(FilePath)) ?? AppSettings.CreateNew();
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Failed to load settings; using defaults.", ex);
        }

        return AppSettings.CreateNew();
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, Serialize(settings));
    }

    internal static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    internal static AppSettings? Deserialize(string json)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>(json, Options);
        if (settings != null)
        {
            settings.LastUnits ??= new();
            settings.HomeCurrency ??= "";
            settings.LastConvertCategory ??= nameof(UnitCategory.Currency);
            settings.PopupStyle ??= nameof(Milon.PopupStyle.Bridge);
            settings.TranslationProvider = TranslationProviders.Normalize(settings.TranslationProvider);
            settings.AzureTranslatorKeyEncrypted ??= "";
            settings.AzureTranslatorRegion ??= "";
            settings.MyMemoryEmail ??= "";
            settings.NotifiedUpdateVersion ??= "";
            settings.MyLanguage = settings.My.Code;
            settings.OtherLanguage = settings.Other.Code;
            settings.UiLanguage ??= "en";
        }

        return settings;
    }
}

public static class AppPaths
{
    /// <summary>
    /// %APPDATA%\Milon, or for the Store package its own LocalState folder: a real path that Explorer can open
    /// (unlike AppData writes, which Windows redirects for packaged apps) and that Windows removes on uninstall.
    /// </summary>
    public static string DataFolder { get; } = AppPackage.FamilyName is { } family
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", family, "LocalState")
        : UnpackagedDataFolder;

    private static string UnpackagedDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Milon");

    // The app was called "Instant Translator" before it was renamed to Milon.
    private static string LegacyDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "InstantTranslator");

    /// <summary>
    /// One-time copy of settings and cached exchange rates into a new data folder: from the pre-rename folder, and for
    /// the Store package also from an earlier MSI install.
    /// </summary>
    public static void MigrateLegacyData()
    {
        try
        {
            var sources = AppPackage.IsPackaged ? new[] { UnpackagedDataFolder, LegacyDataFolder } : new[] { LegacyDataFolder };
            var source = sources.FirstOrDefault(Directory.Exists);
            // Windows creates the package's LocalState folder on install, so for the Store package look for settings.
            var migrated = AppPackage.IsPackaged ? File.Exists(Path.Combine(DataFolder, "settings.json")) : Directory.Exists(DataFolder);
            if (source == null || migrated)
            {
                return;
            }

            Directory.CreateDirectory(DataFolder);
            foreach (var name in new[] { "settings.json", "rates.json" })
            {
                var file = Path.Combine(source, name);
                if (File.Exists(file))
                {
                    File.Copy(file, Path.Combine(DataFolder, name), overwrite: false);
                }
            }
        }
        catch (Exception ex)
        {
            Log("Copying settings from an earlier installation failed.", ex);
        }
    }

    public static void Log(string message, Exception? ex = null)
    {
        try
        {
            Directory.CreateDirectory(DataFolder);
            var path = Path.Combine(DataFolder, "error.log");
            if (File.Exists(path) && new FileInfo(path).Length > 1_000_000)
            {
                File.Delete(path);
            }

            File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}{ex}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never take the app down.
        }
    }
}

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
