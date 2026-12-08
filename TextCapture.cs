using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using static Milon.NativeMethods;

namespace Milon;

/// <summary>
/// Gets the text the user means:
/// 1. UI Automation (selection / word under the mouse) – no side effects.
/// 2. Synthesized Ctrl+C with clipboard backup/restore.
/// 3. (mouse trigger only) synthesized double-click to select the word, then Ctrl+C.
/// Must be called on the UI (STA) thread because of the clipboard.
/// </summary>
internal sealed class TextCapture
{
    private readonly Func<AppSettings> _settings;

    public TextCapture(Func<AppSettings> settings)
    {
        _settings = settings;
    }

    /// <summary>Keyboard trigger: the current selection, or the word under the mouse cursor.</summary>
    public async Task<string?> CaptureSelectionAsync(POINT cursor)
    {
        var foreground = GetForegroundWindow();

        var selected = await RunUiaAsync<string?>(UiaText.FocusedSelection, null, 800);
        if (TextUtil.ContainsLetterOrDigit(selected))
        {
            return selected;
        }

        if (!IsTerminalWindow(foreground))
        {
            var copied = await CopySelectionAsync(waitForReleaseMs: 600);
            if (TextUtil.ContainsLetterOrDigit(copied))
            {
                return copied;
            }
        }

        var probe = await RunUiaAsync(() => UiaText.Probe(cursor), new PointProbe(null, false), 1000);
        return probe.Text;
    }

    /// <summary>Mouse trigger: the selection under the point, or the word under the point.</summary>
    public async Task<string?> CaptureAtPointAsync(POINT pt)
    {
        var probe = await RunUiaAsync(() => UiaText.Probe(pt), new PointProbe(null, false), 1200);
        if (TextUtil.ContainsLetterOrDigit(probe.Text))
        {
            return probe.Text;
        }

        if (!_settings().UseDoubleClickFallback || !probe.SafeToClick)
        {
            return null;
        }

        var hwnd = WindowFromPoint(pt);
        if (hwnd == IntPtr.Zero || IsTerminalWindow(hwnd) || IsShellWindow(hwnd))
        {
            return null;
        }

        // A double-click with Ctrl/Shift still held means something else (open link in new tab, extend selection...).
        if (!await WaitForModifierReleaseAsync(1500, ignoreCtrl: false))
        {
            return null;
        }

        SetCursorPos(pt.X, pt.Y);
        InputSender.DoubleClick();
        await Task.Delay(150);
        return await CopySelectionAsync(waitForReleaseMs: 0);
    }

    private async Task<string?> CopySelectionAsync(int waitForReleaseMs)
    {
        if (waitForReleaseMs > 0)
        {
            await WaitForModifierReleaseAsync(waitForReleaseMs, ignoreCtrl: true);
        }

        // Shift/Alt/Win still held would turn Ctrl+C into a different shortcut.
        InputSender.ReleaseModifiers(includeCtrl: false);

        var backup = _settings().RestoreClipboard ? ClipboardBackup.Capture() : null;
        var before = GetClipboardSequenceNumber();
        InputSender.CtrlC();

        string? text = null;
        var changed = false;
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 800)
        {
            await Task.Delay(25);
            if (GetClipboardSequenceNumber() != before)
            {
                changed = true;
                await Task.Delay(40);
                text = ClipboardHelper.TryGetText();
                break;
            }
        }

        if (changed && backup != null)
        {
            backup.Restore();
        }

        return text;
    }

    private static async Task<bool> WaitForModifierReleaseAsync(int timeoutMs, bool ignoreCtrl)
    {
        var sw = Stopwatch.StartNew();
        while (true)
        {
            var mods = ModifierText.Current();
            if (ignoreCtrl)
            {
                mods &= ~System.Windows.Input.ModifierKeys.Control;
            }

            if (mods == System.Windows.Input.ModifierKeys.None)
            {
                return true;
            }

            if (sw.ElapsedMilliseconds > timeoutMs)
            {
                return false;
            }

            await Task.Delay(20);
        }
    }

    private static bool IsShellWindow(IntPtr hwnd) => RootClassName(hwnd) is
        "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "CabinetWClass" or "ExploreWClass";

    /// <summary>UI Automation can hang on unresponsive apps, so it always runs off the UI thread with a timeout.</summary>
    private static async Task<T> RunUiaAsync<T>(Func<T> action, T fallback, int timeoutMs)
    {
        var task = Task.Run(() =>
        {
            try
            {
                return action();
            }
            catch (Exception)
            {
                return fallback;
            }
        });

        var finished = await Task.WhenAny(task, Task.Delay(timeoutMs));
        return finished == task ? task.Result : fallback;
    }
}

internal readonly record struct PointProbe(string? Text, bool SafeToClick);

internal static class UiaText
{
    private const int MaxTextLength = 4000;

    // Double-clicking these would activate/open something instead of selecting a word.
    private static readonly HashSet<ControlType> ClickSensitive = new()
    {
        ControlType.Button, ControlType.ListItem, ControlType.TreeItem, ControlType.MenuItem,
        ControlType.Hyperlink, ControlType.TabItem, ControlType.CheckBox, ControlType.RadioButton,
        ControlType.SplitButton, ControlType.DataItem, ControlType.Image, ControlType.MenuBar,
        ControlType.TitleBar, ControlType.ScrollBar, ControlType.Thumb, ControlType.HeaderItem,
    };

    public static string? FocusedSelection()
    {
        var element = AutomationElement.FocusedElement;
        var pattern = element == null ? null : FindTextPattern(element, 3);
        return pattern == null ? null : JoinRanges(pattern.GetSelection());
    }

    public static PointProbe Probe(POINT pt)
    {
        var safe = true;
        try
        {
            var point = new Point(pt.X, pt.Y);
            var element = AutomationElement.FromPoint(point);
            if (element == null)
            {
                return new PointProbe(null, true);
            }

            var controlType = element.Current.ControlType;
            safe = !ClickSensitive.Contains(controlType);

            var pattern = FindTextPattern(element, 4);
            if (pattern != null)
            {
                // A selection that contains the clicked point wins over the single word.
                try
                {
                    foreach (var range in pattern.GetSelection())
                    {
                        var text = range.GetText(MaxTextLength);
                        if (TextUtil.ContainsLetterOrDigit(text) && range.GetBoundingRectangles().Any(r => IsNear(r, point)))
                        {
                            return new PointProbe(text, safe);
                        }
                    }
                }
                catch (Exception)
                {
                    // Some providers do not support selection.
                }

                try
                {
                    var range = pattern.RangeFromPoint(point);
                    range.ExpandToEnclosingUnit(TextUnit.Word);
                    var word = range.GetText(200);
                    var rects = range.GetBoundingRectangles();
                    if (TextUtil.ContainsLetterOrDigit(word)
                        && TextUtil.WordCount(TextUtil.Clean(word)) <= 3
                        && (rects.Length == 0 || rects.Any(r => IsNear(r, point))))
                    {
                        if (word.Any(char.IsDigit) && QuantityAround(range, word) is { } quantity)
                        {
                            return new PointProbe(quantity, safe);
                        }

                        return new PointProbe(word, safe);
                    }
                }
                catch (Exception)
                {
                    // RangeFromPoint is not implemented everywhere.
                }
            }

            if (controlType == ControlType.Text)
            {
                var name = element.Current.Name;
                if (TextUtil.ContainsLetterOrDigit(name) && TextUtil.WordCount(TextUtil.Clean(name)) <= 6)
                {
                    return new PointProbe(name, safe);
                }
            }
        }
        catch (Exception)
        {
            // Element vanished or provider failed; let the caller fall back.
        }

        return new PointProbe(null, safe);
    }

    /// <summary>
    /// A clicked number may be split from its unit or currency ("$", "100", "km"), so read the
    /// surrounding words and return the quantity that contains the clicked number, e.g. "$1,200" or "5 km".
    /// </summary>
    private static string? QuantityAround(TextPatternRange wordRange, string word)
    {
        try
        {
            var wide = wordRange.Clone();
            wide.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Word, -2);
            wide.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Word, 3);
            var context = wide.GetText(300);
            return QuantityParser.Extract(context, word)?.Text;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool IsNear(Rect rect, Point point)
    {
        if (rect.IsEmpty)
        {
            return false;
        }

        rect.Inflate(4, 4);
        return rect.Contains(point);
    }

    private static TextPattern? FindTextPattern(AutomationElement element, int levels)
    {
        AutomationElement? current = element;
        for (var i = 0; i <= levels && current != null; i++)
        {
            if (current.TryGetCurrentPattern(TextPattern.Pattern, out var pattern) && pattern is TextPattern textPattern)
            {
                return textPattern;
            }

            current = TreeWalker.ControlViewWalker.GetParent(current);
        }

        return null;
    }

    private static string JoinRanges(TextPatternRange[] ranges)
    {
        var sb = new StringBuilder();
        foreach (var range in ranges)
        {
            sb.Append(range.GetText(MaxTextLength)).Append(' ');
        }

        return sb.ToString();
    }
}

internal static class InputSender
{
    public static void CtrlC() => Send(
        KeyInput(VK_CONTROL, false), KeyInput(VK_C, false), KeyInput(VK_C, true), KeyInput(VK_CONTROL, true));

    public static void DoubleClick() => Send(
        MouseInput(MOUSEEVENTF_LEFTDOWN), MouseInput(MOUSEEVENTF_LEFTUP),
        MouseInput(MOUSEEVENTF_LEFTDOWN), MouseInput(MOUSEEVENTF_LEFTUP));

    /// <summary>Windows only lets the process that produced the last input take the foreground.</summary>
    public static void GrantForeground() => Send(KeyInput(VK_UNASSIGNED, false), KeyInput(VK_UNASSIGNED, true));

    public static void ReleaseModifiers(bool includeCtrl)
    {
        var inputs = new List<INPUT>();
        if (IsKeyDown(VK_MENU) || IsKeyDown(VK_LWIN) || IsKeyDown(VK_RWIN))
        {
            // Prevents a lone Alt/Win release from opening the menu bar or the Start menu.
            inputs.Add(KeyInput(VK_UNASSIGNED, false));
            inputs.Add(KeyInput(VK_UNASSIGNED, true));
        }

        foreach (var vk in new[] { VK_SHIFT, VK_MENU, VK_LWIN, VK_RWIN })
        {
            if (IsKeyDown(vk))
            {
                inputs.Add(KeyInput(vk, true));
            }
        }

        if (includeCtrl && IsKeyDown(VK_CONTROL))
        {
            inputs.Add(KeyInput(VK_CONTROL, true));
        }

        if (inputs.Count > 0)
        {
            Send(inputs.ToArray());
        }
    }

    private static INPUT KeyInput(int vk, bool up) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion
        {
            ki = new KEYBDINPUT
            {
                wVk = (ushort)vk,
                wScan = (ushort)MapVirtualKey((uint)vk, 0),
                dwFlags = up ? KEYEVENTF_KEYUP : 0,
            },
        },
    };

    private static INPUT MouseInput(uint flags) => new()
    {
        type = INPUT_MOUSE,
        U = new InputUnion { mi = new MOUSEINPUT { dwFlags = flags } },
    };

    private static void Send(params INPUT[] inputs) =>
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
}

internal static class ClipboardHelper
{
    /// <summary>The clipboard is a shared resource; another app may briefly hold it open.</summary>
    public static T Retry<T>(Func<T> action)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return action();
            }
            catch (ExternalException) when (attempt < 10)
            {
                Thread.Sleep(25);
            }
        }
    }

    public static void RetryAction(Action action) => Retry(() =>
    {
        action();
        return true;
    });

    public static string? TryGetText()
    {
        try
        {
            return Retry(() => Clipboard.ContainsText() ? Clipboard.GetText() : null);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Reading the clipboard failed.", ex);
            return null;
        }
    }

    public static bool TrySetText(string text)
    {
        try
        {
            RetryAction(() => Clipboard.SetText(text));
            return true;
        }
        catch (Exception ex)
        {
            AppPaths.Log("Writing the clipboard failed.", ex);
            return false;
        }
    }
}

internal sealed class ClipboardBackup
{
    private readonly DataObject? _data;
    private readonly string? _text;

    private ClipboardBackup(DataObject? data, string? text)
    {
        _data = data;
        _text = text;
    }

    public static ClipboardBackup? Capture()
    {
        try
        {
            var source = ClipboardHelper.Retry(() => Clipboard.GetDataObject());
            if (source == null)
            {
                return new ClipboardBackup(null, null);
            }

            var copy = new DataObject();
            string? text = null;
            foreach (var format in source.GetFormats(false))
            {
                try
                {
                    var data = source.GetData(format, false);
                    if (data == null)
                    {
                        continue;
                    }

                    copy.SetData(format, data, false);
                    if (format == DataFormats.UnicodeText)
                    {
                        text = data as string;
                    }
                }
                catch (Exception)
                {
                    // Some formats cannot be read back (delay-rendered or private); skip them.
                }
            }

            return new ClipboardBackup(copy, text);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Clipboard backup failed.", ex);
            return null;
        }
    }

    public void Restore()
    {
        try
        {
            ClipboardHelper.RetryAction(() =>
            {
                if (_data == null)
                {
                    Clipboard.Clear();
                }
                else
                {
                    Clipboard.SetDataObject(_data, true);
                }
            });
        }
        catch (Exception ex)
        {
            AppPaths.Log("Clipboard restore failed; restoring text only.", ex);
            if (_text != null)
            {
                ClipboardHelper.TrySetText(_text);
            }
        }
    }
}
