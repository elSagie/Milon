using System.Runtime.InteropServices;

namespace Milon.Mac;

/// <summary>
/// The mouse shortcuts (e.g. Option+right-click on a word) through a CoreGraphics event tap. Unlike an NSEvent
/// monitor, a tap can swallow the click, so the app under the mouse doesn't also open its context menu. Creating the
/// tap needs Accessibility access; until it's granted <see cref="TryStart"/> fails and is retried.
/// </summary>
internal sealed unsafe class MouseTap : IDisposable
{
    private static MouseTap? _instance;

    private readonly Func<AppSettings> _settings;
    private IntPtr _tap;
    private IntPtr _source;
    private uint? _swallowUp;
    private (string? Text, MacMouseTrigger? Trigger) _translate;
    private (string? Text, MacMouseTrigger? Trigger) _thesaurus;

    public MouseTap(Func<AppSettings> settings)
    {
        _settings = settings;
        _instance = this;
    }

    /// <summary>Raised on the main thread with the click position (top-left coordinates).</summary>
    public event Action<LookupMode, CGPointD>? Triggered;

    public bool Paused { get; set; }

    public bool IsRunning => _tap != IntPtr.Zero;

    public bool TryStart()
    {
        if (_tap != IntPtr.Zero)
        {
            return true;
        }

        ulong mask = 0;
        foreach (var type in new[]
                 {
                     Native.KCGEventLeftMouseDown, Native.KCGEventLeftMouseUp, Native.KCGEventRightMouseDown,
                     Native.KCGEventRightMouseUp, Native.KCGEventOtherMouseDown, Native.KCGEventOtherMouseUp,
                 })
        {
            mask |= 1UL << (int)type;
        }

        var callback = (IntPtr)(delegate* unmanaged<IntPtr, uint, IntPtr, IntPtr, IntPtr>)&OnEvent;
        _tap = Native.CGEventTapCreate(Native.KCGSessionEventTap, Native.KCGHeadInsertEventTap, Native.KCGEventTapOptionDefault, mask, callback, IntPtr.Zero);
        if (_tap == IntPtr.Zero)
        {
            return false;
        }

        _source = Native.CFMachPortCreateRunLoopSource(IntPtr.Zero, _tap, 0);
        Native.CFRunLoopAddSource(Native.CFRunLoopGetMain(), _source, Native.RunLoopCommonModes);
        Native.CGEventTapEnable(_tap, 1);
        return true;
    }

    public void Dispose()
    {
        if (_tap != IntPtr.Zero)
        {
            Native.CGEventTapEnable(_tap, 0);
            Native.CFRunLoopRemoveSource(Native.CFRunLoopGetMain(), _source, Native.RunLoopCommonModes);
            Native.CFMachPortInvalidate(_tap);
            Native.CFRelease(_source);
            Native.CFRelease(_tap);
            _tap = IntPtr.Zero;
            _source = IntPtr.Zero;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }

    [UnmanagedCallersOnly]
    private static IntPtr OnEvent(IntPtr proxy, uint type, IntPtr evt, IntPtr userInfo)
    {
        try
        {
            return _instance?.Handle(type, evt) ?? evt;
        }
        catch (Exception ex)
        {
            AppPaths.Log("The mouse shortcut handler failed.", ex);
            return evt;
        }
    }

    private IntPtr Handle(uint type, IntPtr evt)
    {
        if (type is Native.KCGEventTapDisabledByTimeout or Native.KCGEventTapDisabledByUserInput)
        {
            // macOS turns a slow tap off; turn it back on.
            Native.CGEventTapEnable(_tap, 1);
            return evt;
        }

        if (type is Native.KCGEventLeftMouseUp or Native.KCGEventRightMouseUp or Native.KCGEventOtherMouseUp)
        {
            if (_swallowUp == type)
            {
                _swallowUp = null;
                return IntPtr.Zero;
            }

            return evt;
        }

        var settings = _settings();
        if (Paused || !settings.MouseTriggersEnabled)
        {
            return evt;
        }

        MacMouseButton? button = type switch
        {
            Native.KCGEventLeftMouseDown => MacMouseButton.Left,
            Native.KCGEventRightMouseDown => MacMouseButton.Right,
            Native.KCGEventOtherMouseDown when Native.CGEventGetIntegerValueField(evt, Native.KCGMouseEventButtonNumber) == 2 => MacMouseButton.Middle,
            _ => null,
        };
        if (button == null)
        {
            return evt;
        }

        var pressed = new MacMouseTrigger(ModifiersOf(Native.CGEventGetFlags(evt)), button.Value);
        LookupMode? mode = Matches(ref _translate, settings.TranslateMouse, pressed) ? LookupMode.Translate
            : Matches(ref _thesaurus, settings.ThesaurusMouse, pressed) ? LookupMode.Thesaurus
            : null;
        if (mode == null)
        {
            return evt;
        }

        _swallowUp = type + 1; // each *MouseUp type follows its *MouseDown
        var location = Native.CGEventGetLocation(evt);
        Ui.Post(() => Triggered?.Invoke(mode.Value, location));
        return IntPtr.Zero;
    }

    private static bool Matches(ref (string? Text, MacMouseTrigger? Trigger) cache, string? setting, MacMouseTrigger pressed)
    {
        if (cache.Text != setting)
        {
            cache = (setting, MacMouseTrigger.TryParse(setting, out var parsed) && parsed.IsSafe ? parsed : null);
        }

        return cache.Trigger == pressed;
    }

    private static MacModifiers ModifiersOf(ulong flags) =>
        ((flags & Native.FlagControl) != 0 ? MacModifiers.Control : 0)
        | ((flags & Native.FlagOption) != 0 ? MacModifiers.Option : 0)
        | ((flags & Native.FlagShift) != 0 ? MacModifiers.Shift : 0)
        | ((flags & Native.FlagCommand) != 0 ? MacModifiers.Command : 0);
}
