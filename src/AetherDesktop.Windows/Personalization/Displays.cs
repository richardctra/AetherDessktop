using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using AetherDesktop.Core.Personalization;

namespace AetherDesktop.Windows.Personalization;

public sealed record Display(string Id, bool Primary, Rect Pixels, Rect Usable, double Scale)
{
    public string Label => $"{Id.Split('\\').Last()}   ·   {Pixels.Width} × {Pixels.Height}   ·   {Scale:P0}";
    public Rect Work => new(Usable.Left / Scale, Usable.Top / Scale, Usable.Width / Scale, Usable.Height / Scale);
    public override string ToString() => Label;
}

public static class Displays
{
    public static Visuals Style { get; private set; } = new();
    public static event Action? Changed;
    public static event Action? BarChanged;

    public static void Apply(Visuals style, bool screensChanged = false)
    {
        var previous = Style;
        Style = style;
        if (screensChanged || style.Bar != previous.Bar || style.BarWidth != previous.BarWidth ||
            style.BarHeight != previous.BarHeight) BarChanged?.Invoke();
        Changed?.Invoke();
    }

    public static Display[] List()
    {
        var result = new List<Display>();
        EnumDisplayMonitors(0, 0, (handle, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfoW(handle, ref info))
            {
                double scale = GetDpiForMonitor(handle, 0, out var x, out _) == 0 && x > 0 ? x / 96d : 1;
                result.Add(new(info.Device, (info.Flags & 1) != 0, info.Bounds.Rect, info.Area.Rect, scale));
            }
            return true;
        }, 0);
        if (result.Count == 0) result.Add(new("", true, SystemParameters.WorkArea, SystemParameters.WorkArea, 1));
        return result.OrderByDescending(d => d.Primary).ThenBy(d => d.Id).ToArray();
    }

    public static Display For(Placement target)
    {
        var all = List();
        return all.FirstOrDefault(d => d.Id == target.Display) ?? all[0];
    }

    public static void Position(Window window, Placement target, double width, double height, int inset = 0, bool reclaimTaskbar = false)
    {
        var screen = For(target);
        var work = screen.Work;
        if (reclaimTaskbar && screen.Usable.Bottom < screen.Pixels.Bottom)
        {
            foreach (var bar in Recovery.ExplorerTaskbar.Snapshot())
            {
                if (Recovery.ExplorerTaskbar.IsWindowVisible(bar.Handle) || !GetWindowRect(bar.Handle, out var bounds)) continue;
                var tile = bounds.Rect;
                if (tile.Left == screen.Pixels.Left && tile.Right == screen.Pixels.Right &&
                    tile.Bottom == screen.Pixels.Bottom && Math.Abs(tile.Top - screen.Usable.Bottom) <= 1)
                {
                    work.Height = screen.Pixels.Bottom / screen.Scale - work.Top;
                    break;
                }
            }
        }
        var x = work.Left + inset + Placement.Offset(work.Width - inset * 2, width, target.X);
        var y = work.Top + inset + Placement.Offset(work.Height - inset * 2, height, target.Y);
        window.Left = Math.Round(x);
        window.Top = Math.Round(y);
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != 0 && !screen.Primary)
            SetWindowPos(handle, 0, (int)Math.Round(x * screen.Scale), (int)Math.Round(y * screen.Scale), 0, 0, 0x15);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds
    {
        public int Left, Top, Right, Bottom;
        public Rect Rect => new(Left, Top, Right - Left, Bottom - Top);
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public Bounds Bounds, Area;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }

    [DllImport("user32")] private static extern bool GetWindowRect(nint hwnd, out Bounds rect);
    private delegate bool Callback(nint monitor, nint dc, nint rect, nint state);
    [DllImport("user32")] private static extern bool EnumDisplayMonitors(nint dc, nint clip, Callback callback, nint data);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);
    [DllImport("shcore")] private static extern int GetDpiForMonitor(nint monitor, int mode, out uint x, out uint y);
    [DllImport("user32")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, int flags);
}
