using System.Runtime.InteropServices;

namespace Milon.Mac;

/// <summary>
/// Global keyboard shortcuts through Carbon's RegisterEventHotKey: the system-wide hotkey API that needs no
/// permission and swallows the keystroke, so the app in front never sees it. Events arrive on the main thread.
/// </summary>
internal sealed unsafe class HotkeyManager : IDisposable
{
    private const uint Signature = 0x4D494C4E; // 'MILN'
    private static HotkeyManager? _instance;

    private readonly Dictionary<uint, (IntPtr Ref, LookupMode Mode)> _registered = new();
    private IntPtr _handler;
    private uint _nextId = 1;

    public HotkeyManager()
    {
        _instance = this;
        var spec = new Native.EventTypeSpec { EventClass = Native.KEventClassKeyboard, EventKind = Native.KEventHotKeyPressed };
        var callback = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, int>)&OnHotKeyEvent;
        var status = Native.InstallEventHandler(Native.GetApplicationEventTarget(), callback, 1, &spec, IntPtr.Zero, out _handler);
        if (status != 0)
        {
            AppPaths.Log($"Installing the hotkey handler failed (OSStatus {status}).");
        }
    }

    public event Action<LookupMode>? Pressed;

    /// <summary>Registers a shortcut; returns a problem to show the user, or null when it works (or is empty = off).</summary>
    public string? Register(string? text, LookupMode mode)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (!MacHotkey.TryParse(text, out var hotkey) || !hotkey.IsSafe)
        {
            return L.F("The shortcut \"{0}\" is not valid.", text);
        }

        var id = _nextId++;
        var status = Native.RegisterEventHotKey(hotkey.KeyCode, hotkey.CarbonModifiers,
            new Native.EventHotKeyID { Signature = Signature, Id = id }, Native.GetApplicationEventTarget(), 0, out var hotKeyRef);
        if (status != 0)
        {
            AppPaths.Log($"Registering {hotkey} failed (OSStatus {status}).");
            return L.F("{0} is already used by another application. Choose a different shortcut in Settings.", hotkey.Display);
        }

        _registered[id] = (hotKeyRef, mode);
        return null;
    }

    public void UnregisterAll()
    {
        foreach (var (hotKeyRef, _) in _registered.Values)
        {
            Native.UnregisterEventHotKey(hotKeyRef);
        }

        _registered.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        if (_handler != IntPtr.Zero)
        {
            Native.RemoveEventHandler(_handler);
            _handler = IntPtr.Zero;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }

    [UnmanagedCallersOnly]
    private static int OnHotKeyEvent(IntPtr nextHandler, IntPtr evt, IntPtr userData)
    {
        try
        {
            Native.EventHotKeyID id;
            if (Native.GetEventParameter(evt, Native.KEventParamDirectObject, Native.TypeEventHotKeyID, IntPtr.Zero,
                    (nuint)sizeof(Native.EventHotKeyID), IntPtr.Zero, &id) == 0
                && id.Signature == Signature
                && _instance is { } manager
                && manager._registered.TryGetValue(id.Id, out var entry))
            {
                // Return to Carbon right away; the lookup runs as a normal main-thread event.
                Ui.Post(() => manager.Pressed?.Invoke(entry.Mode));
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Handling a hotkey failed.", ex);
        }

        return 0;
    }
}
