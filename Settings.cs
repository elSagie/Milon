using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Milon;

public static class TranslationProviders
{
    public const string Google = "Google";
    public const string Azure = "Azure";

    public static string Normalize(string? value) =>
        string.Equals(value?.Trim(), Azure, StringComparison.OrdinalIgnoreCase) ? Azure : Google;
}

/// <summary>
/// Encrypts secrets so settings.json holds no plain-text key: for the current Windows user (DPAPI) on Windows; elsewhere
/// with AES-GCM and a key the app keeps in the system's secret store (on macOS the login Keychain, see <see cref="MasterKey"/>).
/// </summary>
public static class SecretProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Milon.Settings.v1");

#if !WINDOWS
    private const int NonceSize = 12;
    private const int TagSize = 16;

    /// <summary>Returns the app's 32-byte encryption key (created on first use); null when it isn't available.</summary>
    public static Func<byte[]?>? MasterKey { get; set; }
#endif

    public static string Protect(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return "";
        }

        var data = ProtectBytes(Encoding.UTF8.GetBytes(secret.Trim()));
        return data == null ? "" : Convert.ToBase64String(data);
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
            return UnprotectBytes(Convert.FromBase64String(encrypted)) is { } data ? Encoding.UTF8.GetString(data) : "";
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            AppPaths.Log("A saved key could not be decrypted (settings copied from another user or PC?).", ex);
            return "";
        }
    }

#if WINDOWS
    private static byte[]? ProtectBytes(byte[] plain) =>
        ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);

    private static byte[]? UnprotectBytes(byte[] data) =>
        ProtectedData.Unprotect(data, Entropy, DataProtectionScope.CurrentUser);
#else
    private static byte[]? ProtectBytes(byte[] plain)
    {
        if (MasterKey?.Invoke() is not { Length: 32 } key)
        {
            AppPaths.Log("No encryption key is available, so the secret was not saved.");
            return null;
        }

        var result = new byte[NonceSize + TagSize + plain.Length];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plain, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize), Entropy);
        return result;
    }

    private static byte[]? UnprotectBytes(byte[] data)
    {
        if (data.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("The encrypted secret is too short.");
        }

        if (MasterKey?.Invoke() is not { Length: 32 } key)
        {
            return null;
        }

        var plain = new byte[data.Length - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), plain, Entropy);
        return plain;
    }
#endif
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
#if WINDOWS
    /// <summary>
    /// %APPDATA%\Milon, or for the Store package its own LocalState folder: a real path that Explorer can open
    /// (unlike AppData writes, which Windows redirects for packaged apps) and that Windows removes on uninstall.
    /// </summary>
    public static string DataFolder { get; } = AppPackage.FamilyName is { } family
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", family, "LocalState")
        : UnpackagedDataFolder;
#else
    /// <summary>~/Library/Application Support/Milon on macOS (the usual place for app data), elsewhere the app data folder.</summary>
    public static string DataFolder { get; } = OperatingSystem.IsMacOS()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "Milon")
        : UnpackagedDataFolder;
#endif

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
#if WINDOWS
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
#endif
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
