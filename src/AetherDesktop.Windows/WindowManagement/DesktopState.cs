using System.Runtime.InteropServices;
using AetherDesktop.Windows.Personalization;
using System.Text;

namespace AetherDesktop.Windows.WindowManagement;

public static class DesktopState
{
    public static nint Foreground => GetForegroundWindow();

    public static bool FullscreenOnDockScreen() => Fullscreen(out _);

    public static bool Fullscreen(out bool any)
    {
        any = false;
        var hwnd = Foreground;
        if (hwnd == 0 || hwnd == GetShellWindow() || hwnd == GetDesktopWindow()
            || IsIconic(hwnd) || !GetWindowRect(hwnd, out var rect)) return false;
        GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == Environment.ProcessId) return false;
        var type = new StringBuilder(64);
        GetClassNameW(hwnd, type, type.Capacity);
        if (type.ToString() is "WorkerW" or "Progman" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
            return false;
        const long caption = 0x00C00000;
        if ((GetWindowLongPtrW(hwnd, -16).ToInt64() & caption) == caption && IsZoomed(hwnd)) return false;
        var screens = Displays.List();
        var dock = screens.FirstOrDefault(s => s.Id == Displays.Style.Dock.Display) ?? screens[0];
        foreach (var display in screens)
        {
            var screen = display.Pixels;
            if (rect.Left > screen.Left || rect.Top > screen.Top || rect.Right < screen.Right ||
                rect.Bottom < screen.Bottom) continue;
            any = true;
            if (display == dock) return true;
        }
        return false;
    }

    public static bool TryCursor(out int x, out int y)
    {
        var success = GetCursorPos(out var cursor);
        x = cursor.X;
        y = cursor.Y;
        return success;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassNameW(nint hwnd, StringBuilder name, int maxCount);
    [DllImport("user32")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern nint GetDesktopWindow();
    [DllImport("user32")] private static extern nint GetShellWindow();
    [DllImport("user32")] private static extern bool GetWindowRect(nint window, out Rect rect);
    [DllImport("user32")] private static extern bool IsIconic(nint window);
    [DllImport("user32")] private static extern bool IsZoomed(nint window);
    [DllImport("user32")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32")] private static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint window, out uint pid);
}
