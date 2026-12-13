using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.WindowManagement;

public sealed class WindowEvents : IDisposable
{
    private readonly WinEventCallback callback;
    private readonly List<nint> hooks = [];
    public event Action? Changed;

    public WindowEvents() => callback = Receive;

    // Install and remove on the same dispatcher thread with a Windows message loop.
    public bool Start()
    {
        if (hooks.Count != 0) return hooks.Count == 6;
        Subscribe(3, 3); // foreground
        Subscribe(0x0016, 0x0017); // minimize start and end
        Subscribe(0x8001, 0x8003); // destroy, show, hide
        Subscribe(0x800B, 0x800B); // foreground bounds, including fullscreen transitions
        Subscribe(0x800C, 0x800C); // name change
        Subscribe(0x8017, 0x8018); // cloaked, uncloaked
        return hooks.Count == 6;
    }

    private void Subscribe(uint first, uint last)
    {
        var hook = SetWinEventHook(first, last, 0, callback, 0, 0, first == 3 ? 0u : 2u);
        if (hook != 0) hooks.Add(hook);
    }

    private void Receive(nint hook, uint kind, nint window, int objectId, int child, uint thread, uint time)
    {
        if (window == 0 || objectId != 0 || child != 0) return;
        if (kind == 0x800B && window != DesktopState.Foreground) return;
        Changed?.Invoke();
    }

    public void Dispose()
    {
        foreach (var hook in hooks) UnhookWinEvent(hook);
        hooks.Clear();
        Changed = null;
    }

    private delegate void WinEventCallback(nint hook, uint kind, nint window, int objectId, int child, uint thread, uint time);
    [DllImport("user32")] private static extern nint SetWinEventHook(uint first, uint last, nint module,
        WinEventCallback callback, uint processId, uint threadId, uint flags);
    [DllImport("user32")] private static extern bool UnhookWinEvent(nint hook);
}
