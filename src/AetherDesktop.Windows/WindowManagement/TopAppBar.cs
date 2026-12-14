using System.Runtime.InteropServices;
using AetherDesktop.Windows.Personalization;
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
        Displays.BarChanged += StyleChanged;
        DesktopWindows.ConfigureDock(source.Handle);
    }

    private void StyleChanged()
    {
        Release();
        Arrange();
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
        var style = Displays.Style;
        var screen = Displays.For(style.Bar);
        window.Height = style.BarHeight;
        if (style.BarWidth != 100 || style.Bar.Y is not (0 or 100))
        {
            Release();
            window.Width = Math.Round(screen.Work.Width * style.BarWidth / 100);
            Displays.Position(window, style.Bar, window.Width, window.Height);
            window.Topmost = true;
            if (!window.IsVisible) window.Show();
            return;
        }
        bool bottom = style.Bar.Y == 100;
        var data = new AppBarData { Size = Marshal.SizeOf<AppBarData>(), Window = source.Handle,
            Callback = Callback, Edge = bottom ? 3 : 1 };
        if (!registered) registered = SHAppBarMessage(0, ref data) != 0;
        var scale = screen.Scale;
        var pixels = (int)Math.Round(window.Height * scale);
        data.Left = (int)screen.Pixels.Left;
        data.Right = (int)screen.Pixels.Right;
        data.Top = bottom ? (int)screen.Pixels.Bottom - pixels : (int)screen.Pixels.Top;
        data.Bottom = data.Top + pixels;
        if (registered && SHAppBarMessage(2, ref data) != 0)
        {
            if (bottom) data.Top = data.Bottom - pixels;
            else data.Bottom = data.Top + pixels;
            SHAppBarMessage(3, ref data);
            window.Left = data.Left / scale;
            window.Top = data.Top / scale;
            window.Width = (data.Right - data.Left) / scale;
        }
        else
        {
            Release();
            window.Left = screen.Work.Left;
            window.Top = screen.Work.Top;
            window.Width = screen.Work.Width;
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
        Displays.BarChanged -= StyleChanged;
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
