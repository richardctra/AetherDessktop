using System.Runtime.InteropServices;
using System.Text;

namespace AetherDesktop.Windows.Recovery;

public static partial class ExplorerTaskbar
{
    public static ShellBar[] Snapshot()
    {
        var shell = GetShellWindow();
        if (shell == 0 || GetWindowThreadProcessId(shell, out var owner) == 0) return [];
        var bars = new List<ShellBar>();
        var name = new StringBuilder(96);
        EnumWindows((window, _) =>
        {
            if (GetWindowThreadProcessId(window, out var pid) == 0 || pid != owner) return true;
            if (GetClassNameW(window, name, name.Capacity) == 0) return true;
            var type = name.ToString();
            if (type is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                bars.Add(new(window, pid, type == "Shell_TrayWnd"));
            return true;
        }, 0);
        return bars.OrderBy(bar => bar.Handle).ToArray();
    }

    private delegate bool Callback(nint window, nint state);
    [DllImport("user32")] private static extern bool EnumWindows(Callback callback, nint state);
    [DllImport("user32")] private static extern nint GetShellWindow();
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassNameW(nint window, StringBuilder name, int length);
}
