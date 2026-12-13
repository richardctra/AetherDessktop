using System.Runtime.InteropServices;
using System.Windows.Interop;
using AetherDesktop.Core.Search;

namespace AetherDesktop.Windows.Search;

public sealed class SearchHotkey : IDisposable
{
    private readonly HwndSource source;
    private int current;
    public event Action? Invoked;
    public Shortcut? Active { get; private set; }

    private readonly bool launchpad;

    public SearchHotkey(nint handle, bool launchpad = false)
    {
        this.launchpad = launchpad;
        source = HwndSource.FromHwnd(handle);
        source.AddHook(Receive);
    }

    public bool TrySet(Shortcut key)
    {
        if (!(launchpad ? key.IsLaunchpadKey() : key.IsValid())) return false;
        if (key == Active) return true;
        var first = launchpad ? 0x5321 : 0x5311;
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
