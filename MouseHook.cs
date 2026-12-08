using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;
using static Milon.NativeMethods;

namespace Milon;

internal sealed record MouseTriggerConfig(bool Enabled, MouseTrigger? Translate, MouseTrigger? Thesaurus);

/// <summary>
/// Global low-level mouse hook on its own thread with its own message loop,
/// so mouse input never lags while the UI thread is busy.
/// Trigger clicks are swallowed (down and up) so the target app never shows its context menu.
/// </summary>
internal sealed class MouseHook : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly bool[] _swallowUp = new bool[5];
    private readonly ManualResetEventSlim _ready = new();
    private volatile MouseTriggerConfig _config = new(false, null, null);
    private volatile bool _reportMouseDown;
    private LowLevelMouseProc? _proc;
    private IntPtr _hook;
    private uint _threadId;
    private Thread? _thread;

    public MouseHook(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public event Action<LookupMode, POINT>? Triggered;

    /// <summary>Raised for ordinary (non-trigger) clicks while <see cref="ReportMouseDown"/> is true.</summary>
    public event Action<POINT>? MouseDown;

    public MouseTriggerConfig Config
    {
        get => _config;
        set => _config = value;
    }

    public bool ReportMouseDown
    {
        get => _reportMouseDown;
        set => _reportMouseDown = value;
    }

    public int StartError { get; private set; }

    public bool Start()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "Milon mouse hook" };
        _thread.Start();
        _ready.Wait(3000);
        return _hook != IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_threadId != 0)
        {
            PostThreadMessage(_threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }

        _thread?.Join(1000);
        _ready.Dispose();
    }

    private void Run()
    {
        _threadId = GetCurrentThreadId();
        PeekMessage(out _, IntPtr.Zero, 0, 0, PM_NOREMOVE); // creates the thread's message queue
        _proc = HookProc; // field keeps the delegate alive while native code holds it
        _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
        {
            StartError = Marshal.GetLastWin32Error();
        }

        _ready.Set();
        if (_hook == IntPtr.Zero)
        {
            return;
        }

        while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0)
        {
        }

        UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0 && HandleMessage((int)wParam, lParam))
            {
                return (IntPtr)1;
            }
        }
        catch
        {
            // Never let an exception escape into native code.
        }

        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private bool HandleMessage(int message, IntPtr lParam)
    {
        MouseTriggerButton button;
        bool down;
        switch (message)
        {
            case WM_LBUTTONDOWN: button = MouseTriggerButton.Left; down = true; break;
            case WM_LBUTTONUP: button = MouseTriggerButton.Left; down = false; break;
            case WM_RBUTTONDOWN: button = MouseTriggerButton.Right; down = true; break;
            case WM_RBUTTONUP: button = MouseTriggerButton.Right; down = false; break;
            case WM_MBUTTONDOWN: button = MouseTriggerButton.Middle; down = true; break;
            case WM_MBUTTONUP: button = MouseTriggerButton.Middle; down = false; break;
            case WM_XBUTTONDOWN: button = MouseTriggerButton.XButton1; down = true; break;
            case WM_XBUTTONUP: button = MouseTriggerButton.XButton1; down = false; break;
            default: return false;
        }

        var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
        if ((data.flags & LLMHF_INJECTED) != 0)
        {
            return false; // our own synthesized double-clicks
        }

        if (message is WM_XBUTTONDOWN or WM_XBUTTONUP && ((data.mouseData >> 16) & 0xFFFF) == 2)
        {
            button = MouseTriggerButton.XButton2;
        }

        var index = (int)button;
        if (!down)
        {
            if (_swallowUp[index])
            {
                _swallowUp[index] = false;
                return true;
            }

            return false;
        }

        var point = data.pt;
        var config = _config;
        if (config.Enabled)
        {
            var modifiers = ModifierText.Current();
            LookupMode? mode = null;
            if (Matches(config.Thesaurus, button, modifiers))
            {
                mode = LookupMode.Thesaurus;
            }
            else if (Matches(config.Translate, button, modifiers))
            {
                mode = LookupMode.Translate;
            }

            if (mode != null && !IsOwnProcessWindowAt(point))
            {
                _swallowUp[index] = true;
                var triggeredMode = mode.Value;
                _dispatcher.InvokeAsync(() => Triggered?.Invoke(triggeredMode, point));
                return true;
            }
        }

        if (_reportMouseDown)
        {
            _dispatcher.InvokeAsync(() => MouseDown?.Invoke(point));
        }

        return false;
    }

    private static bool Matches(MouseTrigger? trigger, MouseTriggerButton button, ModifierKeys modifiers) =>
        trigger is { } t && t.Button == button && t.Modifiers == modifiers;
}
