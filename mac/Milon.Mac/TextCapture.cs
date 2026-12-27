using AppKit;
using Foundation;

namespace Milon.Mac;

/// <summary>
/// Gets the text the user means, like the Windows version:
/// 1. Accessibility (the selection, or the word under the mouse): no side effects.
/// 2. (keyboard shortcut) a synthesized ⌘C, with the clipboard saved and restored.
/// 3. (mouse shortcut, optional) a synthesized double-click to select the word, then ⌘C.
/// </summary>
internal sealed class TextCapture
{
    private const ushort KeyC = 0x08; // kVK_ANSI_C
    private static readonly TimeSpan AccessibilityTimeout = TimeSpan.FromSeconds(1.5);

    private readonly Func<AppSettings> _settings;

    public TextCapture(Func<AppSettings> settings)
    {
        _settings = settings;
    }

    /// <summary>Keyboard shortcut: the selection, or the word under the mouse.</summary>
    public async Task<string?> CaptureSelectionAsync(CGPointD mouse)
    {
        var text = await OffMainThread(Accessibility.Selection);
        if (!string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        text = await CopyAsync();
        if (!string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        return await OffMainThread(() => Accessibility.TextAt(mouse));
    }

    /// <summary>Mouse shortcut: the selection under the point, or the word at the point.</summary>
    public async Task<string?> CaptureAtPointAsync(CGPointD point)
    {
        var text = await OffMainThread(() => Accessibility.TextAt(point));
        if (!string.IsNullOrWhiteSpace(text) || !_settings().UseDoubleClickFallback)
        {
            return text;
        }

        await WaitForModifierReleaseAsync();
        DoubleClick(point);
        await Task.Delay(120);
        return await CopyAsync();
    }

    /// <summary>Accessibility calls block while the other app answers; a hung app must not hang Milon.</summary>
    private static async Task<string?> OffMainThread(Func<string?> read)
    {
        try
        {
            return await Task.Run(read).WaitAsync(AccessibilityTimeout);
        }
        catch (TimeoutException)
        {
            AppPaths.Log("Reading text through Accessibility timed out.");
            return null;
        }
        catch (Exception ex)
        {
            AppPaths.Log("Reading text through Accessibility failed.", ex);
            return null;
        }
    }

    /// <summary>Sends ⌘C to the app in front and reads what it copied; the clipboard is restored afterwards.</summary>
    private async Task<string?> CopyAsync()
    {
        await WaitForModifierReleaseAsync();
        var pasteboard = NSPasteboard.GeneralPasteboard;
        var saved = _settings().RestoreClipboard ? Save(pasteboard) : null;
        var before = pasteboard.ChangeCount;

        PostKey(KeyC, Native.FlagCommand);

        string? text = null;
        for (var i = 0; i < 25; i++)
        {
            await Task.Delay(20);
            if (pasteboard.ChangeCount != before)
            {
                text = pasteboard.GetStringForType(NSPasteboardType.String.GetConstant()!);
                break;
            }
        }

        if (saved != null && pasteboard.ChangeCount != before)
        {
            Restore(pasteboard, saved);
        }

        return text;
    }

    /// <summary>Held Control/Option/Shift would turn ⌘C into another shortcut, so wait (briefly) until they're up.</summary>
    private static async Task WaitForModifierReleaseAsync()
    {
        const ulong held = Native.FlagControl | Native.FlagOption | Native.FlagShift | Native.FlagCommand;
        for (var i = 0; i < 40 && (Native.CGEventSourceFlagsState(Native.KCGEventSourceStateHIDSystemState) & held) != 0; i++)
        {
            await Task.Delay(20);
        }
    }

    private static void PostKey(ushort key, ulong flags)
    {
        foreach (var down in new[] { true, false })
        {
            var evt = Native.CGEventCreateKeyboardEvent(IntPtr.Zero, key, (byte)(down ? 1 : 0));
            if (evt == IntPtr.Zero)
            {
                continue;
            }

            Native.CGEventSetFlags(evt, flags);
            Native.CGEventPost(Native.KCGHIDEventTap, evt);
            Native.CFRelease(evt);
        }
    }

    private static void DoubleClick(CGPointD point)
    {
        for (var click = 1; click <= 2; click++)
        {
            foreach (var type in new[] { Native.KCGEventLeftMouseDown, Native.KCGEventLeftMouseUp })
            {
                var evt = Native.CGEventCreateMouseEvent(IntPtr.Zero, type, point, 0);
                if (evt == IntPtr.Zero)
                {
                    continue;
                }

                Native.CGEventSetIntegerValueField(evt, Native.KCGMouseEventClickState, click);
                Native.CGEventSetFlags(evt, 0);
                Native.CGEventPost(Native.KCGHIDEventTap, evt);
                Native.CFRelease(evt);
            }
        }
    }

    private static List<List<(string Type, NSData Data)>> Save(NSPasteboard pasteboard)
    {
        var items = new List<List<(string, NSData)>>();
        foreach (var item in pasteboard.PasteboardItems ?? Array.Empty<NSPasteboardItem>())
        {
            var copy = new List<(string, NSData)>();
            foreach (var type in item.Types ?? Array.Empty<string>())
            {
                if (item.GetDataForType(type) is { } data)
                {
                    copy.Add((type, data));
                }
            }

            items.Add(copy);
        }

        return items;
    }

    private static void Restore(NSPasteboard pasteboard, List<List<(string Type, NSData Data)>> saved)
    {
        try
        {
            pasteboard.ClearContents();
            if (saved.Count == 0)
            {
                return;
            }

            var items = saved.Select(entries =>
            {
                var item = new NSPasteboardItem();
                foreach (var (type, data) in entries)
                {
                    item.SetDataForType(data, type);
                }

                return item;
            }).ToArray();
            pasteboard.WriteObjects(items);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Restoring the clipboard failed.", ex);
        }
    }
}
