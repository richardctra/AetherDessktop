using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace AetherDesktop.Windows.WindowManagement;

// Optional shell integration. Windows may decline registration on future versions.
public sealed class ShellAttention : IDisposable
{
    private readonly HwndSource source;
    private readonly uint message;
    private readonly nint hwnd;
    public bool Available { get; }
    public event Action<nint>? Requested;

    public ShellAttention(nint handle)
    {
        hwnd = handle;
        source = HwndSource.FromHwnd(handle);
        try
        {
            message = RegisterWindowMessageW("SHELLHOOK");
            Available = message != 0 && RegisterShellHookWindow(hwnd);
            if (Available) source.AddHook(OnMessage);
        }
        catch (EntryPointNotFoundException) { Available = false; }
    }

    private nint OnMessage(nint window, int id, nint code, nint target, ref bool handled)
    {
        const int flash = 0x8006;
        if (id == message && code == flash && target != 0) Requested?.Invoke(target);
        return 0;
    }

    public void Dispose()
    {
        if (!Available) return;
        if (!source.IsDisposed) source.RemoveHook(OnMessage);
        DeregisterShellHookWindow(hwnd);
        Requested = null;
    }

    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint RegisterWindowMessageW(string text);
    [DllImport("user32")] private static extern bool RegisterShellHookWindow(nint hwnd);
    [DllImport("user32")] private static extern bool DeregisterShellHookWindow(nint hwnd);
}
