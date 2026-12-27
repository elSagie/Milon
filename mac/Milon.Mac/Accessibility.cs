using Foundation;

namespace Milon.Mac;

/// <summary>
/// Reads text from other apps through the macOS Accessibility API: the selection, or the word at a point. It needs the
/// user's permission (System Settings → Privacy &amp; Security → Accessibility). The calls can block on a hung app, so
/// they run off the main thread (see <see cref="TextCapture"/>).
/// </summary>
internal static unsafe class Accessibility
{
    private static readonly IntPtr FocusedElement = Native.CreateCFString("AXFocusedUIElement");
    private static readonly IntPtr SelectedText = Native.CreateCFString("AXSelectedText");
    private static readonly IntPtr SelectedTextRange = Native.CreateCFString("AXSelectedTextRange");
    private static readonly IntPtr Value = Native.CreateCFString("AXValue");
    private static readonly IntPtr Title = Native.CreateCFString("AXTitle");
    private static readonly IntPtr Description = Native.CreateCFString("AXDescription");
    private static readonly IntPtr NumberOfCharacters = Native.CreateCFString("AXNumberOfCharacters");
    private static readonly IntPtr RangeForPosition = Native.CreateCFString("AXRangeForPosition");
    private static readonly IntPtr StringForRange = Native.CreateCFString("AXStringForRange");
    private static readonly IntPtr BoundsForRange = Native.CreateCFString("AXBoundsForRange");
    // Chromium (Chrome, Edge, Electron apps) builds its accessibility tree only for assistive apps that ask for it.
    private static readonly IntPtr ManualAccessibility = Native.CreateCFString("AXManualAccessibility");
    private static readonly HashSet<int> EnabledPids = new();

    // Around the word under the pointer, this much text is read.
    private const int Context = 60;
    // Labels and buttons have no text ranges; their name counts as the word only if it's this short.
    private const int MaxLabelLength = 40;

    public static bool IsTrusted => Native.AXIsProcessTrusted() != 0;

    /// <summary>Shows macOS's "Milon would like to control this computer" prompt if access isn't granted yet.</summary>
    public static bool RequestTrust()
    {
        using var options = NSDictionary.FromObjectAndKey(NSNumber.FromBoolean(true), new NSString("AXTrustedCheckOptionPrompt"));
        return Native.AXIsProcessTrustedWithOptions(options.Handle) != 0;
    }

    /// <summary>The selected text in the focused app, or null.</summary>
    public static string? Selection()
    {
        var system = SystemWide();
        try
        {
            if (Native.AXUIElementCopyAttributeValue(system, FocusedElement, out var focused) != Native.KAXErrorSuccess || focused == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                EnableFor(focused);
                return CopyString(focused, SelectedText) is { Length: > 0 } text ? text : null;
            }
            finally
            {
                Native.CFRelease(focused);
            }
        }
        finally
        {
            Native.CFRelease(system);
        }
    }

    /// <summary>The selection under the point if there is one, else the word at the point, or null.</summary>
    public static string? TextAt(CGPointD point)
    {
        var system = SystemWide();
        try
        {
            if (Native.AXUIElementCopyElementAtPosition(system, (float)point.X, (float)point.Y, out var element) != Native.KAXErrorSuccess
                || element == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                if (EnableFor(element))
                {
                    // The app just started building its accessibility tree; give it a moment.
                    Thread.Sleep(150);
                }

                return SelectionAt(element, point) ?? WordAt(element, point) ?? LabelText(element);
            }
            finally
            {
                Native.CFRelease(element);
            }
        }
        finally
        {
            Native.CFRelease(system);
        }
    }

    private static IntPtr SystemWide()
    {
        var system = Native.AXUIElementCreateSystemWide();
        Native.AXUIElementSetMessagingTimeout(system, 0.8f);
        return system;
    }

    /// <summary>Turns on Chromium's accessibility tree for the element's app (once per app). True if it was just turned on.</summary>
    private static bool EnableFor(IntPtr element)
    {
        if (Native.AXUIElementGetPid(element, out var pid) != Native.KAXErrorSuccess)
        {
            return false;
        }

        lock (EnabledPids)
        {
            if (!EnabledPids.Add(pid))
            {
                return false;
            }
        }

        var app = Native.AXUIElementCreateApplication(pid);
        try
        {
            return Native.AXUIElementSetAttributeValue(app, ManualAccessibility, Native.CFTrue) == Native.KAXErrorSuccess;
        }
        finally
        {
            Native.CFRelease(app);
        }
    }

    private static string? SelectionAt(IntPtr element, CGPointD point)
    {
        if (CopyString(element, SelectedText) is not { Length: > 0 } selected
            || Native.AXUIElementCopyAttributeValue(element, SelectedTextRange, out var range) != Native.KAXErrorSuccess
            || range == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            if (Native.AXUIElementCopyParameterizedAttributeValue(element, BoundsForRange, range, out var boundsValue) != Native.KAXErrorSuccess
                || boundsValue == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                // CGRect: origin x, y, then width, height (doubles), top-left coordinates.
                var rect = stackalloc double[4];
                if (Native.AXValueGetValue(boundsValue, 3, rect) == 0)
                {
                    return null;
                }

                var inside = point.X >= rect[0] && point.X <= rect[0] + rect[2] && point.Y >= rect[1] && point.Y <= rect[1] + rect[3];
                return inside ? selected : null;
            }
            finally
            {
                Native.CFRelease(boundsValue);
            }
        }
        finally
        {
            Native.CFRelease(range);
        }
    }

    private static string? WordAt(IntPtr element, CGPointD point)
    {
        var p = point;
        var pointValue = Native.AXValueCreate(Native.KAXValueCGPointType, &p);
        if (pointValue == IntPtr.Zero)
        {
            return null;
        }

        CFRangeL hit;
        try
        {
            if (Native.AXUIElementCopyParameterizedAttributeValue(element, RangeForPosition, pointValue, out var rangeValue) != Native.KAXErrorSuccess
                || rangeValue == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                if (Native.AXValueGetValue(rangeValue, Native.KAXValueCFRangeType, &hit) == 0)
                {
                    return null;
                }
            }
            finally
            {
                Native.CFRelease(rangeValue);
            }
        }
        finally
        {
            Native.CFRelease(pointValue);
        }

        var total = CopyNumber(element, NumberOfCharacters) ?? long.MaxValue;
        var start = Math.Max(0, (long)hit.Location - Context);
        var length = Math.Min(2 * Context, total - start);
        if (length <= 0)
        {
            return null;
        }

        var window = new CFRangeL((nint)start, (nint)length);
        var windowValue = Native.AXValueCreate(Native.KAXValueCFRangeType, &window);
        if (windowValue == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            if (Native.AXUIElementCopyParameterizedAttributeValue(element, StringForRange, windowValue, out var textValue) != Native.KAXErrorSuccess)
            {
                return null;
            }

            try
            {
                return WordFinder.At(Native.StringFrom(textValue), (int)(hit.Location - start));
            }
            finally
            {
                if (textValue != IntPtr.Zero)
                {
                    Native.CFRelease(textValue);
                }
            }
        }
        finally
        {
            Native.CFRelease(windowValue);
        }
    }

    /// <summary>The visible name of a button, link or label (only short ones: a long one isn't "the word").</summary>
    private static string? LabelText(IntPtr element)
    {
        foreach (var attribute in new[] { Value, Title, Description })
        {
            if (CopyString(element, attribute)?.Trim() is { Length: > 0 and <= MaxLabelLength } text && TextUtil.WordCount(text) <= 4)
            {
                return text;
            }
        }

        return null;
    }

    private static string? CopyString(IntPtr element, IntPtr attribute)
    {
        if (Native.AXUIElementCopyAttributeValue(element, attribute, out var value) != Native.KAXErrorSuccess || value == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return Native.StringFrom(value);
        }
        finally
        {
            Native.CFRelease(value);
        }
    }

    private static long? CopyNumber(IntPtr element, IntPtr attribute)
    {
        if (Native.AXUIElementCopyAttributeValue(element, attribute, out var value) != Native.KAXErrorSuccess || value == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return Native.NumberFrom(value);
        }
        finally
        {
            Native.CFRelease(value);
        }
    }
}
