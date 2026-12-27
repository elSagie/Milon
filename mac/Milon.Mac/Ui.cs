using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using Foundation;

namespace Milon.Mac;

/// <summary>Main-thread helpers and screen coordinates.</summary>
internal static class Ui
{
    private static readonly NSObject Invoker = new();

    /// <summary>Runs on the main (UI) thread: now if already there, else as soon as possible.</summary>
    public static void Run(Action action)
    {
        if (NSThread.IsMain)
        {
            action();
        }
        else
        {
            Invoker.BeginInvokeOnMainThread(action);
        }
    }

    /// <summary>Runs on the main thread after the current event is handled.</summary>
    public static void Post(Action action) => Invoker.BeginInvokeOnMainThread(action);

    // AppKit measures from the bottom-left of the primary screen; CoreGraphics and Accessibility from its top-left.
    private static double PrimaryScreenHeight => NSScreen.Screens is { Length: > 0 } screens ? (double)screens[0].Frame.Height : 0;

    /// <summary>The mouse position in top-left (CoreGraphics / Accessibility) coordinates.</summary>
    public static CGPointD MouseTopLeft()
    {
        var p = NSEvent.CurrentMouseLocation;
        return new CGPointD((double)p.X, PrimaryScreenHeight - (double)p.Y);
    }

    public static CGPoint ToAppKit(CGPointD topLeft) => Point(topLeft.X, PrimaryScreenHeight - topLeft.Y);

    public static CGPoint Point(double x, double y) => new((NFloat)x, (NFloat)y);

    public static CGSize Size(double width, double height) => new((NFloat)width, (NFloat)height);

    public static CGRect Rect(double x, double y, double width, double height) => new((NFloat)x, (NFloat)y, (NFloat)width, (NFloat)height);

    /// <summary>Brings Milon's windows to the front (a menu-bar app is otherwise never the active app).</summary>
    public static void Activate() => NSApplication.SharedApplication.ActivateIgnoringOtherApps(true);

    public static void OpenUrl(string url)
    {
        try
        {
            NSWorkspace.SharedWorkspace.OpenUrl(new NSUrl(url));
        }
        catch (Exception ex)
        {
            AppPaths.Log("Opening a link failed.", ex);
        }
    }

    public static void Alert(string message, string? details = null)
    {
        Activate();
        using var alert = new NSAlert
        {
            MessageText = message,
            InformativeText = details ?? "",
            AlertStyle = NSAlertStyle.Informational,
        };
        alert.AddButton("OK");
        alert.RunModal();
    }

    /// <summary>Asks a yes/no question; true for the first button.</summary>
    public static bool Confirm(string message, string yes, string no)
    {
        Activate();
        using var alert = new NSAlert { MessageText = message, AlertStyle = NSAlertStyle.Informational };
        alert.AddButton(yes);
        alert.AddButton(no);
        const nint firstButton = 1000; // NSAlertFirstButtonReturn
        return alert.RunModal() == firstButton;
    }

    public static NSTextField Label(string text, double size = 13, bool bold = false)
    {
        return new NSTextField
        {
            StringValue = text,
            Editable = false,
            Bordered = false,
            DrawsBackground = false,
            Selectable = false,
            Font = (bold ? NSFont.BoldSystemFontOfSize((NFloat)size) : NSFont.SystemFontOfSize((NFloat)size))!,
        };
    }
}

/// <summary>A view whose coordinates start at the top-left, so rows can be laid out top-down.</summary>
internal sealed class FlippedView : NSView
{
    public FlippedView(CGRect frame)
        : base(frame)
    {
    }

    public override bool IsFlipped => true;
}
