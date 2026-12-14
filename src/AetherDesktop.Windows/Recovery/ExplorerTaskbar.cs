using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.Recovery;

public readonly record struct ShellBar(nint Handle, uint Explorer, bool Primary);

public static partial class ExplorerTaskbar
{
    public static bool Visible(ShellBar[] bars) =>
        bars.Any(b => b.Primary) && bars.All(b => IsWindowVisible(b.Handle));

    public static bool Restore(bool force = false)
    {
        for (int attempt = 0; attempt < 12; attempt++)
        {
            var bars = Snapshot();
            if ((!force || attempt > 0) && Visible(bars)) return true;
            foreach (var bar in bars)
                if ((force && attempt == 0 || !IsWindowVisible(bar.Handle)) && GetWindowThreadProcessId(bar.Handle, out var pid) != 0 &&
                    pid == bar.Explorer) ShowWindowAsync(bar.Handle, 8);
            Thread.Sleep(80);
        }
        return Visible(Snapshot());
    }

    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint window, out uint id);
    [DllImport("user32")] public static extern bool IsWindowVisible(nint window);
    [DllImport("user32")] private static extern bool ShowWindowAsync(nint window, int command);
}
