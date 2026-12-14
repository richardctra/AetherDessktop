using System.Runtime.InteropServices;
using System.Windows.Interop;
using AetherDesktop.Core.Search;

namespace AetherDesktop.Windows.Search;

public enum HotkeyTarget { Search, Launchpad, Center, Dock }

public sealed class SearchHotkey : IDisposable
{
    private readonly HwndSource source;
    private int current;
    public event Action? Invoked;
    public Shortcut? Active { get; private set; }

    private readonly HotkeyTarget target;

    public SearchHotkey(nint handle, HotkeyTarget target = HotkeyTarget.Search)
    {
        this.target = target;
        source = HwndSource.FromHwnd(handle);
        source.AddHook(Receive);
    }

    public bool TrySet(Shortcut key)
    {
        var valid = target switch
        {
            HotkeyTarget.Dock => key.IsDockKey(),
            HotkeyTarget.Center => key.IsCenterKey(),
            HotkeyTarget.Launchpad => key.IsLaunchpadKey(),
            _ => key.IsValid()
        };
        if (!valid) return false;
        if (key == Active) return true;
        var first = 0x5311 + (int)target * 0x10;
        var id = current == first ? first + 1 : first;
        if (!RegisterHotKey(source.Handle, id, key.Modifiers | 0x4000, key.Key)) return false;
        if (current != 0) UnregisterHotKey(source.Handle, current);
        current = id;
        Active = key;
        return true;
    }

    private nint Receive(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == 0x312 && current != 0 && wParam == current)
        {
            handled = true;
            source.Dispatcher.InvokeAsync(() => Invoked?.Invoke());
        }
        return 0;
    }

    public void Dispose()
    {
        if (current != 0 && !source.IsDisposed) UnregisterHotKey(source.Handle, current);
        current = 0;
        Active = null;
        if (!source.IsDisposed) source.RemoveHook(Receive);
    }

    [DllImport("user32")] private static extern bool RegisterHotKey(nint handle, int id, int modifiers, int key);
    [DllImport("user32")] private static extern bool UnregisterHotKey(nint handle, int id);
}
