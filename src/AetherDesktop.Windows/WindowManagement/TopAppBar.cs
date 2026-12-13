using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AetherDesktop.Windows.WindowManagement;

// Use the Shell's temporary work area reservation only while the bar is visible.
public sealed class TopAppBar : IDisposable
{
    private readonly Window window;
    private readonly HwndSource source;
    private readonly uint taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    private const int Callback = 0x8000 + 137;
    private bool active, registered, queued, fullscreen;

    public TopAppBar(Window window)
    {
        this.window = window;
        source = HwndSource.FromHwnd(new WindowInteropHelper(window).EnsureHandle());
        source.AddHook(Receive);
        DesktopWindows.ConfigureDock(source.Handle);
    }

    public void SetVisible(bool value)
    {
        active = value;
        if (value) Arrange();
        else
        {
            Release();
            window.Hide();
        }
    }

    private void Arrange()
    {
        if (!active) return;
        var data = new AppBarData { Size = Marshal.SizeOf<AppBarData>(), Window = source.Handle,
            Callback = Callback, Edge = 1 };
        if (!registered) registered = SHAppBarMessage(0, ref data) != 0;
        var dpi = VisualTreeHelper.GetDpi(window);
        var pixels = (int)Math.Round(window.Height * dpi.DpiScaleY);
        data.Right = GetSystemMetrics(0);
        data.Bottom = pixels;
        if (registered && SHAppBarMessage(2, ref data) != 0)
        {
            data.Bottom = data.Top + pixels;
            SHAppBarMessage(3, ref data);
            window.Left = data.Left / dpi.DpiScaleX;
            window.Top = data.Top / dpi.DpiScaleY;
            window.Width = (data.Right - data.Left) / dpi.DpiScaleX;
        }
        else
        {
            Release();
            window.Left = SystemParameters.WorkArea.Left;
            window.Top = SystemParameters.WorkArea.Top;
            window.Width = SystemParameters.WorkArea.Width;
        }
        window.Topmost = registered;
        if (!fullscreen && !window.IsVisible) window.Show();
    }

    private nint Receive(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (!active) return 0;
        if (msg == Callback && wParam == 2)
        {
            fullscreen = lParam != 0;
            if (fullscreen) window.Hide();
            else window.Show();
        }
        if (taskbarCreated != 0 && msg == taskbarCreated) registered = false;
        if (!queued && (msg == Callback && wParam == 1 || msg is 0x007E or 0x02E0 ||
            taskbarCreated != 0 && msg == taskbarCreated))
        {
            queued = true;
            window.Dispatcher.InvokeAsync(() => { Arrange(); queued = false; });
        }
        return 0;
    }

    private void Release()
    {
        if (!registered) return;
        registered = false;
        var data = new AppBarData { Size = Marshal.SizeOf<AppBarData>(), Window = source.Handle };
        SHAppBarMessage(1, ref data);
        fullscreen = false;
    }

    public void Dispose()
    {
        active = false;
        Release();
        source.RemoveHook(Receive);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int Size;
        public nint Window;
        public int Callback, Edge, Left, Top, Right, Bottom;
        public nint Parameter;
    }

    [DllImport("shell32")] private static extern nuint SHAppBarMessage(uint message, ref AppBarData data);
    [DllImport("user32")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessageW(string name);
}
