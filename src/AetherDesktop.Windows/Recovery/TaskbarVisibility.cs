using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.Recovery;

// Only RecoveryClient can request a change, after the separate watcher has acknowledged the lease.
internal static class TaskbarVisibility
{
    internal static bool TryHide(ShellBar[] bars)
    {
        if (!ExplorerTaskbar.Visible(bars) || !bars.SequenceEqual(ExplorerTaskbar.Snapshot())) return false;
        foreach (var bar in bars)
            if (!ShowWindowAsync(bar.Handle, 0)) return false;
        return true;
    }

    internal static bool AutoHideEnabled()
    {
        var data = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        return (SHAppBarMessage(4, ref data) & 1) != 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int Size;
        public nint Handle;
        public uint Callback, Edge;
        public int Left, Top, Right, Bottom;
        public nint Parameter;
    }
    [DllImport("shell32")] private static extern nuint SHAppBarMessage(uint command, ref AppBarData data);
    [DllImport("user32")] private static extern bool ShowWindowAsync(nint window, int command);
}
