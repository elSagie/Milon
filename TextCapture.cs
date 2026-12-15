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
/// 2. (keyboard trigger) synthesized Ctrl+C with clipboard backup/restore.
/// 3. OCR of the screen around the mouse – no side effects; only when nothing else found text.
/// 4. (mouse trigger only) synthesized double-click to select the word, then Ctrl+C.
/// Must be called on the UI (STA) thread because of the clipboard.
/// </summary>
internal sealed class TextCapture
{
    private const int OcrTimeoutMs = 1500;
    private readonly Func<AppSettings> _settings;

    public TextCapture(Func<AppSettings> settings)
    {
        _settings = settings;
    }

    /// <summary>Keyboard trigger: the current selection, or the word under the mouse cursor.</summary>
    public async Task<string?> CaptureSelectionAsync(POINT cursor)
    {
        var started = Stopwatch.StartNew();
        var foreground = GetForegroundWindow();
        var selectionTask = RunUiaAsync<string?>(UiaText.FocusedSelection, null, 800);
        var snapshot = TakeSnapshot(cursor);

        var selected = await selectionTask;
        if (TextUtil.ContainsLetterOrDigit(selected))
        {
            snapshot?.Dispose();
            return selected;
        }

        if (!IsTerminalWindow(foreground))
        {
            var copied = await CopySelectionAsync(waitForReleaseMs: 600);
            if (TextUtil.ContainsLetterOrDigit(copied))
            {
                snapshot?.Dispose();
                return copied;
            }
        }

        var probe = await RunUiaAsync(() => UiaText.ProbeWithRetry(cursor), PointProbe.TimedOut, 1500);
        if (TextUtil.ContainsLetterOrDigit(probe.Text))
        {
            snapshot?.Dispose();
            return probe.Text;
        }

        var ocr = await ReadScreenAsync(snapshot, cursor);
        if (ocr.Text == null)
        {
            LogMiss("keyboard", probe, ocr.Note, started);
        }

        return ocr.Text;
    }

    /// <summary>Mouse trigger: the selection under the point, or the word under the point.</summary>
    public async Task<string?> CaptureAtPointAsync(POINT pt)
    {
        var started = Stopwatch.StartNew();
        var probeTask = RunUiaAsync(() => UiaText.ProbeWithRetry(pt), PointProbe.TimedOut, 1500);
        var snapshot = TakeSnapshot(pt);

        var probe = await probeTask;
        if (TextUtil.ContainsLetterOrDigit(probe.Text))
        {
            snapshot?.Dispose();
            return probe.Text;
        }

        var ocr = await ReadScreenAsync(snapshot, pt);
        if (ocr.Text != null)
        {
            return ocr.Text;
        }

        LogMiss("mouse", probe, ocr.Note, started);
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

    /// <summary>Taken right away, while UI Automation runs; OCR only reads it if nothing else finds text.</summary>
    private ScreenSnapshot? TakeSnapshot(POINT pt) => _settings().UseOcrFallback ? ScreenSnapshot.Capture(pt) : null;

    /// <summary>Owns <paramref name="snapshot"/>: it is disposed when OCR ends, even if that is after the timeout.</summary>
    private async Task<(string? Text, string Note)> ReadScreenAsync(ScreenSnapshot? snapshot, POINT pt)
    {
        if (snapshot == null)
        {
            return (null, "OCR off");
        }

        var settings = _settings();
        // The Other language first: that's usually the foreign word being looked up.
        var languages = new[] { settings.Other.Code, settings.My.Code };
        var sw = Stopwatch.StartNew();
        var task = Task.Run(async () =>
        {
            try
            {
                return await OcrCapture.ReadWordAsync(snapshot, pt, languages);
            }
            catch (Exception ex)
            {
                AppPaths.Log("OCR failed.", ex);
                return null;
            }
            finally
            {
                snapshot.Dispose();
            }
        });

        var finished = await Task.WhenAny(task, Task.Delay(OcrTimeoutMs));
        var text = finished == task ? task.Result : null;
        return (TextUtil.ContainsLetterOrDigit(text) ? text : null, finished == task ? $"OCR {sw.ElapsedMilliseconds} ms" : "OCR timed out");
    }

    /// <summary>One line per miss (never on success), so word-detection reports can be diagnosed from the log.</summary>
    private static void LogMiss(string trigger, PointProbe probe, string ocrNote, Stopwatch started) =>
        AppPaths.Log($"No text found ({trigger} shortcut): {probe.Detail}; {ocrNote}; {started.ElapsedMilliseconds} ms in total.");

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

/// <param name="Detail">What was under the point (never its text), for the log when nothing was found.</param>
/// <param name="Incomplete">Nothing usable was found where a browser's half-built accessibility tree could be the cause.</param>
internal readonly record struct PointProbe(string? Text, bool SafeToClick, string Detail = "", bool Incomplete = false)
{
    public static PointProbe TimedOut => new(null, false, "UI Automation timed out");
}

internal static class UiaText
{
    private const int MaxTextLength = 4000;
    // Web pages nest text deeply, so the document that has the text pattern can be many levels up.
    private const int MaxPatternLevels = 12;
    private const int MaxNameWords = 6;
    // Searching a container's children for the text at the point: at most this many elements.
    private const int MaxChildrenVisited = 40;

    // Browsers build their accessibility tree on first use; give them a moment and ask again.
    private static readonly int[] RetryDelaysMs = { 80, 200 };

    // Double-clicking these would activate/open something instead of selecting a word.
    private static readonly HashSet<ControlType> ClickSensitive = new()
    {
        ControlType.Button, ControlType.ListItem, ControlType.TreeItem, ControlType.MenuItem,
        ControlType.Hyperlink, ControlType.TabItem, ControlType.CheckBox, ControlType.RadioButton,
        ControlType.SplitButton, ControlType.DataItem, ControlType.Image, ControlType.MenuBar,
        ControlType.TitleBar, ControlType.ScrollBar, ControlType.Thumb, ControlType.HeaderItem,
    };

    // Text inside these (a word inside a link) would also activate them when double-clicked.
    private static readonly HashSet<ControlType> ClickSensitiveAncestors = new()
    {
        ControlType.Hyperlink, ControlType.Button, ControlType.SplitButton, ControlType.MenuItem,
        ControlType.TabItem, ControlType.CheckBox, ControlType.RadioButton,
    };

    // Elements whose name is their visible text.
    private static readonly HashSet<ControlType> NamedByText = new()
    {
        ControlType.Text, ControlType.Hyperlink, ControlType.Button, ControlType.SplitButton, ControlType.ListItem,
        ControlType.TreeItem, ControlType.MenuItem, ControlType.TabItem, ControlType.HeaderItem, ControlType.DataItem,
        ControlType.CheckBox, ControlType.RadioButton,
    };

    // Too big to search child by child.
    private static readonly HashSet<ControlType> LargeContainers = new()
    {
        ControlType.Document, ControlType.Window, ControlType.Pane,
    };

    // What a browser returns while its tree is still being built; an image or button means the tree is ready.
    private static readonly HashSet<ControlType> PossiblyIncomplete = new()
    {
        ControlType.Document, ControlType.Window, ControlType.Pane, ControlType.Group, ControlType.Custom, ControlType.Text,
    };

    public static string? FocusedSelection()
    {
        var element = AutomationElement.FocusedElement;
        var pattern = element == null ? null : FindTextPattern(element, 3);
        return pattern == null ? null : JoinRanges(pattern.GetSelection());
    }

    /// <summary>
    /// <see cref="Probe"/>, asked again in browsers: Chromium (Chrome, Edge, Electron apps, WebView2) and Firefox
    /// build their accessibility data only when first asked and drop it after a while, so the first query after
    /// a pause can find nothing. Other apps are asked once, so a miss there costs nothing extra.
    /// </summary>
    public static PointProbe ProbeWithRetry(POINT pt)
    {
        var probe = Probe(pt);
        if (probe.Text != null || !probe.Incomplete || !BuildsAccessibilityLazily(pt))
        {
            return probe;
        }

        foreach (var delay in RetryDelaysMs)
        {
            Thread.Sleep(delay);
            probe = Probe(pt);
            if (probe.Text != null || !probe.Incomplete)
            {
                return probe;
            }
        }

        return probe with { Detail = probe.Detail + ", asked 3 times" };
    }

    private static bool BuildsAccessibilityLazily(POINT pt)
    {
        var hwnd = WindowFromPoint(pt);
        var root = RootClassName(hwnd);
        return ClassName(hwnd) == "Chrome_RenderWidgetHostHWND"
            || root.StartsWith("Chrome_WidgetWin", StringComparison.Ordinal)
            || root == "MozillaWindowClass";
    }

    public static PointProbe Probe(POINT pt)
    {
        try
        {
            var point = new Point(pt.X, pt.Y);
            var element = AutomationElement.FromPoint(point);
            if (element == null)
            {
                return new PointProbe(null, true, "no element at the point", Incomplete: true);
            }

            var controlType = element.Current.ControlType;

            // The nearest text pattern can belong to a small text run that fails (or isn't ready yet), so the
            // document further up gets a chance too.
            var tried = 0;
            foreach (var pattern in TextPatternsAbove(element))
            {
                if (TextFromPattern(pattern, point) is { } text)
                {
                    return new PointProbe(text, true);
                }

                if (++tried == 2)
                {
                    break;
                }
            }

            if (NameAt(element, controlType, point) is { } name)
            {
                return new PointProbe(name, true);
            }

            return new PointProbe(null, IsSafeToClick(element, controlType), Describe(element, controlType, pt, tried),
                PossiblyIncomplete.Contains(controlType));
        }
        catch (Exception ex)
        {
            // Element vanished or provider failed; let the caller fall back.
            return new PointProbe(null, true, $"UI Automation error {ex.GetType().Name}, window {RootClassName(WindowFromPoint(pt))}", Incomplete: true);
        }
    }

    /// <summary>The selection that contains the point, else the word at the point (with its unit, for a number).</summary>
    private static string? TextFromPattern(TextPattern pattern, Point point)
    {
        try
        {
            foreach (var range in pattern.GetSelection())
            {
                var text = range.GetText(MaxTextLength);
                if (TextUtil.ContainsLetterOrDigit(text) && range.GetBoundingRectangles().Any(r => IsNear(r, point)))
                {
                    return text;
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
                return word.Any(char.IsDigit) && QuantityAround(range, word) is { } quantity ? quantity : word;
            }
        }
        catch (Exception)
        {
            // RangeFromPoint is not implemented everywhere.
        }

        return null;
    }

    /// <summary>
    /// The visible text of a link, button, label or list item at the point (short texts only: a long
    /// name can't tell which word was clicked). Also finds the text inside a container that UI Automation
    /// returned instead of the text itself, and the link around an icon.
    /// </summary>
    private static string? NameAt(AutomationElement element, ControlType controlType, Point point)
    {
        var name = element.Current.Name;
        if (NamedByText.Contains(controlType) && UsableName(name) is { } own)
        {
            return own;
        }

        if (!LargeContainers.Contains(controlType))
        {
            var budget = MaxChildrenVisited;
            if (NamedChildAt(element, point, 3, ref budget) is { } child)
            {
                return child;
            }
        }

        if (string.IsNullOrWhiteSpace(name)
            && TreeWalker.ControlViewWalker.GetParent(element) is { } parent
            && NamedByText.Contains(parent.Current.ControlType))
        {
            return UsableName(parent.Current.Name);
        }

        return null;
    }

    private static string? NamedChildAt(AutomationElement element, Point point, int depth, ref int budget)
    {
        if (depth == 0)
        {
            return null;
        }

        for (var child = TreeWalker.ControlViewWalker.GetFirstChild(element);
             child != null && budget-- > 0;
             child = TreeWalker.ControlViewWalker.GetNextSibling(child))
        {
            var current = child.Current;
            if (!IsNear(current.BoundingRectangle, point))
            {
                continue;
            }

            if (NamedByText.Contains(current.ControlType) && UsableName(current.Name) is { } name)
            {
                return name;
            }

            return NamedChildAt(child, point, depth - 1, ref budget);
        }

        return null;
    }

    private static string? UsableName(string? name) =>
        TextUtil.ContainsLetterOrDigit(name) && name!.Length <= 100 && TextUtil.WordCount(TextUtil.Clean(name)) <= MaxNameWords
            ? name
            : null;

    private static bool IsSafeToClick(AutomationElement element, ControlType controlType)
    {
        if (ClickSensitive.Contains(controlType))
        {
            return false;
        }

        try
        {
            var current = TreeWalker.ControlViewWalker.GetParent(element);
            for (var i = 0; i < 3 && current != null; i++)
            {
                if (ClickSensitiveAncestors.Contains(current.Current.ControlType))
                {
                    return false;
                }

                current = TreeWalker.ControlViewWalker.GetParent(current);
            }
        }
        catch (Exception)
        {
            return false;
        }

        return true;
    }

    private static string Describe(AutomationElement element, ControlType controlType, POINT pt, int patterns)
    {
        var current = element.Current;
        return $"{controlType.ProgrammaticName.Replace("ControlType.", "")} element ({current.FrameworkId}, {current.ClassName}), "
            + $"{patterns} text pattern(s), window {RootClassName(WindowFromPoint(pt))}";
    }

    private static IEnumerable<TextPattern> TextPatternsAbove(AutomationElement element)
    {
        AutomationElement? current = element;
        for (var i = 0; i <= MaxPatternLevels && current != null; i++)
        {
            if (current.TryGetCurrentPattern(TextPattern.Pattern, out var pattern) && pattern is TextPattern textPattern)
            {
                yield return textPattern;
            }

            current = TreeWalker.ControlViewWalker.GetParent(current);
        }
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
