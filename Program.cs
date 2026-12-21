using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace Milon;

internal static class Program
{
    public const string ExitEventName = @"Local\Milon.Exit";

    [STAThread]
    public static int Main(string[] args)
    {
        bool Has(string flag) => args.Any(a => a.Equals(flag, StringComparison.OrdinalIgnoreCase));

        if (Has("--selftest"))
        {
            var snapshotIndex = Array.FindIndex(args, a => a.Equals("--snapshots", StringComparison.OrdinalIgnoreCase));
            var snapshots = snapshotIndex >= 0 && snapshotIndex + 1 < args.Length ? args[snapshotIndex + 1] : null;
            return SelfTest.Run(offline: Has("--offline"), snapshots);
        }

        if (Has("--benchmark"))
        {
            return Benchmark.Run();
        }

        // Used by build-installer.ps1 to create assets\Milon.ico from the same drawing code as the tray icon.
        var exportIndex = Array.FindIndex(args, a => a.Equals("--export-icon", StringComparison.OrdinalIgnoreCase));
        if (exportIndex >= 0)
        {
            if (exportIndex + 1 >= args.Length)
            {
                return 2;
            }

            IconFactory.WriteIco(args[exportIndex + 1]);
            return 0;
        }

        // Used by packaging\build-msix.ps1 for the Store package's logos.
        var logosIndex = Array.FindIndex(args, a => a.Equals("--export-logos", StringComparison.OrdinalIgnoreCase));
        if (logosIndex >= 0)
        {
            if (logosIndex + 1 >= args.Length)
            {
                return 2;
            }

            IconFactory.WriteStoreLogos(args[logosIndex + 1]);
            return 0;
        }

        // Used by the MSI: close the running app before files are replaced or removed.
        if (Has("--shutdown") || Has("--uninstall"))
        {
            ShutdownRunningInstances();
            if (Has("--uninstall"))
            {
                try
                {
                    StartupRegistration.RemoveAll();
                }
                catch (Exception ex)
                {
                    AppPaths.Log("Removing the startup entry failed.", ex);
                }
            }

            return 0;
        }

        using var mutex = new Mutex(true, @"Local\Milon.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            L.Use(new SettingsStore().Load().UiCode);
            MessageBox.Show(
                L.T("Milon is already running. Look for its icon in the system tray."),
                "Milon", MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, L.BoxOptions);
            return 0;
        }

        var app = new App();
        return app.Run();
    }

    /// <summary>Asks running instances to exit (they save nothing on exit, so a kill is a safe fallback).</summary>
    private static void ShutdownRunningInstances()
    {
        var others = Process.GetProcessesByName("Milon").Where(p => p.Id != Environment.ProcessId).ToList();
        if (others.Count == 0)
        {
            return;
        }

        try
        {
            if (EventWaitHandle.TryOpenExisting(ExitEventName, out var exitEvent))
            {
                using (exitEvent)
                {
                    exitEvent.Set();
                }
            }
        }
        catch (Exception)
        {
            // Fall back to terminating below.
        }

        foreach (var process in others)
        {
            try
            {
                if (!process.WaitForExit(5000))
                {
                    process.Kill();
                    process.WaitForExit(3000);
                }
            }
            catch (Exception)
            {
                // Already exited or not ours to stop.
            }
            finally
            {
                process.Dispose();
            }
        }
    }
}

internal sealed class App : Application
{
    private AppController? _controller;
    private EventWaitHandle? _exitEvent;
    private RegisteredWaitHandle? _exitWait;

    public App()
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppPaths.MigrateLegacyData();

        // The installer signals this event to close the app gracefully.
        _exitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, Program.ExitEventName);
        _exitWait = ThreadPool.RegisterWaitForSingleObject(_exitEvent, (_, _) => Dispatcher.InvokeAsync(() =>
        {
            _controller?.Dispose();
            Shutdown();
        }), null, Timeout.Infinite, executeOnlyOnce: true);

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            AppPaths.Log("Unhandled exception.", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            AppPaths.Log("Unobserved task exception.", args.Exception);
            args.SetObserved();
        };

        try
        {
            _controller = new AppController();
            _controller.Start();
        }
        catch (Exception ex)
        {
            AppPaths.Log("Startup failed.", ex);
            MessageBox.Show(L.T("Milon could not start:") + Environment.NewLine + ex.Message,
                "Milon", MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK, L.BoxOptions);
            Shutdown(1);
        }
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _controller?.Dispose();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _exitWait?.Unregister(null);
        _exitEvent?.Dispose();
        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppPaths.Log("Unhandled UI exception.", e.Exception);
        e.Handled = true;
    }
}
