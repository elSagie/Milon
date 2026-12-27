using System.Net;
using System.Security.Cryptography;
using Foundation;
using Security;
using ServiceManagement;

namespace Milon.Mac;

/// <summary>
/// The key that encrypts secrets in settings.json (the Azure Translator key), kept in the login Keychain: the Mac
/// counterpart of Windows' DPAPI. Wired into <see cref="SecretProtector.MasterKey"/>.
/// </summary>
internal static class KeychainKey
{
    private const string Service = "com.elisagie.milon";
    private const string Account = "settings-encryption-key";
    private static byte[]? _key;

    public static byte[]? GetOrCreate()
    {
        if (_key != null)
        {
            return _key;
        }

        try
        {
            var query = new SecRecord(SecKind.GenericPassword) { Service = Service, Account = Account };
            var data = SecKeyChain.QueryAsData(query, false, out var status);
            if (status == SecStatusCode.Success && data is { Length: 32 })
            {
                return _key = data.ToArray();
            }

            if (status != SecStatusCode.ItemNotFound)
            {
                AppPaths.Log($"Reading the settings key from the Keychain failed ({status}).");
                return null;
            }

            var key = RandomNumberGenerator.GetBytes(32);
            var record = new SecRecord(SecKind.GenericPassword)
            {
                Service = Service,
                Account = Account,
                Label = "Milon settings key",
                ValueData = NSData.FromArray(key),
            };
            var added = SecKeyChain.Add(record);
            if (added != SecStatusCode.Success)
            {
                AppPaths.Log($"Saving the settings key in the Keychain failed ({added}).");
                return null;
            }

            return _key = key;
        }
        catch (Exception ex)
        {
            AppPaths.Log("The Keychain could not be used.", ex);
            return null;
        }
    }
}

/// <summary>"Open at Login" through SMAppService (macOS 13+); the user can also change it in System Settings → General → Login Items.</summary>
internal static class LoginItem
{
    public static bool IsEnabled
    {
        get
        {
            try
            {
                return SMAppService.MainApp.Status == SMAppServiceStatus.Enabled;
            }
            catch (Exception ex)
            {
                AppPaths.Log("Reading the login item failed.", ex);
                return false;
            }
        }
    }

    /// <summary>Null when it worked, else the reason to show.</summary>
    public static string? Apply(bool enabled)
    {
        try
        {
            if (enabled == IsEnabled)
            {
                return null;
            }

            NSError? error;
            var ok = enabled ? SMAppService.MainApp.Register(out error) : SMAppService.MainApp.Unregister(out error);
            return ok ? null : error?.LocalizedDescription ?? "SMAppService failed.";
        }
        catch (Exception ex)
        {
            AppPaths.Log("Updating the login item failed.", ex);
            return ex.Message;
        }
    }
}

internal static class AppInfo
{
    public const string ProjectUrl = "https://github.com/elSagie/Milon";

    /// <summary>"2.2" (or "2.2.2" for a hotfix), from &lt;Version&gt; in Milon.csproj.</summary>
    public static string Version { get; } =
        typeof(AppInfo).Assembly.GetName().Version is { } v
            ? (v.Build > 0 ? $"{v.Major}.{v.Minor}.{v.Build}" : $"{v.Major}.{v.Minor}")
            : "1.0";
}

internal static class HttpFactory
{
    /// <summary>The same connection settings as the Windows app (see AppController.cs), with a Mac user agent.</summary>
    public static HttpClient Create()
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(10),
            PooledConnectionLifetime = TimeSpan.FromMinutes(30),
            ConnectTimeout = TimeSpan.FromSeconds(5),
            KeepAlivePingDelay = TimeSpan.FromSeconds(60),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(10),
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always,
        };
        var http = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(12),
            DefaultRequestVersion = HttpVersion.Version20,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower,
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) Milon/{AppInfo.Version}");
        return http;
    }
}
