using System.Runtime.InteropServices;
#if STORE
using Windows.ApplicationModel;
#endif

namespace Milon;

/// <summary>
/// Whether Milon runs from its Microsoft Store (MSIX) package. Packaged, the Store installs updates, the package's
/// startup task replaces the registry Run entry, and data lives in the package's own folder (removed on uninstall).
/// </summary>
internal static class AppPackage
{
    private const int ErrorInsufficientBuffer = 122;

    /// <summary>The package family name, or null when Milon runs unpackaged (MSI, winget or a build folder).</summary>
    public static string? FamilyName { get; } = ReadFamilyName();

    public static bool IsPackaged => FamilyName != null;

    private static string? ReadFamilyName()
    {
        try
        {
            var length = 0;
            if (GetCurrentPackageFamilyName(ref length, null) != ErrorInsufficientBuffer || length <= 0)
            {
                return null; // APPMODEL_ERROR_NO_PACKAGE: not packaged.
            }

            var buffer = new char[length];
            return GetCurrentPackageFamilyName(ref length, buffer) == 0 ? new string(buffer, 0, Math.Max(0, length - 1)) : null;
        }
        catch (Exception ex) when (ex is EntryPointNotFoundException or DllNotFoundException)
        {
            return null;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFamilyName(ref int packageFamilyNameLength, [Out] char[]? packageFamilyName);
}

/// <summary>"Start with Windows" for the Store package: the startup task declared in packaging\AppxManifest.xml.</summary>
internal static class PackagedStartup
{
    public const string TaskId = "MilonStartup";

    /// <summary>Whether the startup task is on; null when it can't be read (not a Store build).</summary>
    public static async Task<bool?> IsEnabledAsync()
    {
#if STORE
        var task = await StartupTask.GetAsync(TaskId);
        return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
#else
        await Task.CompletedTask;
        return null;
#endif
    }

    /// <summary>Null on success, otherwise a message for the user.</summary>
    public static async Task<string?> ApplyAsync(bool enabled)
    {
#if STORE
        var task = await StartupTask.GetAsync(TaskId);
        if (enabled)
        {
            var state = task.State is StartupTaskState.Disabled ? await task.RequestEnableAsync() : task.State;
            return state switch
            {
                StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy => null,
                StartupTaskState.DisabledByPolicy => L.T("Starting with Windows is turned off by your organization."),
                _ => L.T("Starting with Windows was turned off in Task Manager. Turn Milon on under Task Manager → Startup apps."),
            };
        }

        if (task.State is StartupTaskState.Enabled)
        {
            task.Disable();
        }

        return null;
#else
        await Task.CompletedTask;
        return enabled ? L.T("Could not update the 'Start with Windows' setting.") : null;
#endif
    }
}
