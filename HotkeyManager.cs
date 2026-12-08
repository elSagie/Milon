using System.Windows.Input;
using System.Windows.Interop;
using static Milon.NativeMethods;

namespace Milon;

/// <summary>System-wide keyboard shortcuts via RegisterHotKey on a message-only window.</summary>
internal sealed class HotkeyManager : IDisposable
{
    private static readonly IntPtr HwndMessage = new(-3);
    private readonly HwndSource _source;
    private readonly Dictionary<int, LookupMode> _registered = new();

    public HotkeyManager()
    {
        _source = new HwndSource(new HwndSourceParameters("MilonHotkeys")
        {
            WindowStyle = 0,
            ParentWindow = HwndMessage,
        });
        _source.AddHook(WndProc);
    }

    public event Action<LookupMode>? Pressed;

    /// <returns>false when another application already owns the combination.</returns>
    public bool Register(int id, HotkeyCombo combo, LookupMode mode)
    {
        var vk = KeyInterop.VirtualKeyFromKey(combo.Key);
        if (!RegisterHotKey(_source.Handle, id, (uint)combo.Modifiers | MOD_NOREPEAT, (uint)vk))
        {
            return false;
        }

        _registered[id] = mode;
        return true;
    }

    public void UnregisterAll()
    {
        foreach (var id in _registered.Keys)
        {
            UnregisterHotKey(_source.Handle, id);
        }

        _registered.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && _registered.TryGetValue(wParam.ToInt32(), out var mode))
        {
            handled = true;
            Pressed?.Invoke(mode);
        }

        return IntPtr.Zero;
    }
}
