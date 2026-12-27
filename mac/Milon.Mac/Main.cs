using AppKit;
using Foundation;

namespace Milon.Mac;

internal static class Program
{
    private static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppPaths.Log("Unhandled exception.", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            AppPaths.Log("Unobserved task exception.", e.Exception);
            e.SetObserved();
        };

        NSApplication.Init();
        NSApplication.SharedApplication.Delegate = new AppDelegate();
        NSApplication.Main(args);
    }
}

[Register("AppDelegate")]
internal sealed class AppDelegate : NSApplicationDelegate
{
    private MacController? _controller;

    public override void DidFinishLaunching(NSNotification notification)
    {
        // A second copy would register the same shortcuts and add a second menu-bar icon.
        var bundleId = NSBundle.MainBundle.BundleIdentifier;
        if (!string.IsNullOrEmpty(bundleId) && NSRunningApplication.GetRunningApplications(bundleId).Length > 1)
        {
            NSApplication.SharedApplication.Terminate(this);
            return;
        }

        try
        {
            _controller = new MacController();
            _controller.Start();
        }
        catch (Exception ex)
        {
            AppPaths.Log("Startup failed.", ex);
            Ui.Alert(L.T("Milon could not start:"), ex.Message);
            NSApplication.SharedApplication.Terminate(this);
        }
    }

    public override void WillTerminate(NSNotification notification) => _controller?.Dispose();

    public override bool ApplicationShouldTerminateAfterLastWindowClosed(NSApplication sender) => false;
}
