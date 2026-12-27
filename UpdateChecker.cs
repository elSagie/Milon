using System.Net.Http;
using System.Text.Json;

namespace Milon;

internal sealed record UpdateInfo(string Version, string Url);

/// <summary>
/// Notify-only update check: asks GitHub for the latest release (at most once a day) and tells the user when it is
/// newer. Nothing is downloaded or installed automatically. The Store package is updated by the Store instead.
/// </summary>
internal static class UpdateChecker
{
    public const string LatestReleaseApi = "https://api.github.com/repos/elSagie/Milon/releases/latest";
    public const string ReleasesPage = "https://github.com/elSagie/Milon/releases/latest";

    public static readonly TimeSpan Interval = TimeSpan.FromDays(1);

#if WINDOWS
    /// <summary>Store installs are kept up to date by the Store.</summary>
    public static bool IsAvailable => !AppPackage.IsPackaged;
#else
    public static bool IsAvailable => true;
#endif

    public static bool IsDue(AppSettings settings, DateTime utcNow) =>
        IsAvailable && settings.CheckForUpdates && (settings.LastUpdateCheckUtc is not { } last || utcNow - last >= Interval || last > utcNow);

    /// <summary>The latest published release, or null when GitHub can't be reached or has none.</summary>
    public static async Task<UpdateInfo?> GetLatestAsync(HttpClient http, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return Parse(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    /// <summary>Reads GitHub's "latest release" JSON; drafts, pre-releases and odd tags are ignored.</summary>
    public static UpdateInfo? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (JsonUtil.Bool(root, "draft") || JsonUtil.Bool(root, "prerelease")
            || !TryParseVersion(JsonUtil.Str(root, "tag_name"), out var version))
        {
            return null;
        }

        var url = JsonUtil.Str(root, "html_url");
        if (url == null || !url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
        {
            url = ReleasesPage;
        }

        return new UpdateInfo(Format(version), url);
    }

    public static bool IsNewer(string candidate, string current) =>
        TryParseVersion(candidate, out var a) && TryParseVersion(current, out var b) && a > b;

    /// <summary>"v2.2", "2.2" or "2.2.1"; missing parts count as 0, so 2.2 equals 2.2.0.</summary>
    public static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0);
        var trimmed = text?.Trim().TrimStart('v', 'V');
        if (string.IsNullOrEmpty(trimmed))
        {
            return false;
        }

        if (!trimmed.Contains('.'))
        {
            trimmed += ".0";
        }

        if (!Version.TryParse(trimmed, out var parsed))
        {
            return false;
        }

        version = new Version(parsed.Major, parsed.Minor, Math.Max(parsed.Build, 0), Math.Max(parsed.Revision, 0));
        return true;
    }

    private static string Format(Version v) =>
        v.Revision > 0 ? v.ToString(4) : v.Build > 0 ? v.ToString(3) : v.ToString(2);
}
