using System.Runtime.InteropServices;
using AetherDesktop.Core.Models;

namespace AetherDesktop.Windows.WindowManagement;

public enum PreviewStatus { Live, Minimized, Unavailable }

public sealed class ThumbnailService : IDisposable
{
    private readonly List<nint> registrations = [];
    public int Count => registrations.Count;

    public PreviewStatus Show(nint destination, RunningWindow source, int x, int y, int width, int height)
    {
        var hwnd = source.Handle;
        if (destination == 0 || destination == hwnd || width <= 0 || height <= 0 || !IsWindowVisible(hwnd)
            || GetWindowThreadProcessId(hwnd, out var pid) == 0 || pid != source.ProcessId)
            return PreviewStatus.Unavailable;
        if (IsIconic(hwnd)) return PreviewStatus.Minimized;
        if (GetWindowDisplayAffinity(hwnd, out var affinity) && affinity != 0)
            return PreviewStatus.Unavailable;
        if (DwmRegisterThumbnail(destination, hwnd, out nint thumbnail) < 0 || thumbnail == 0)
            return PreviewStatus.Unavailable;
        try
        {
            if (DwmQueryThumbnailSourceSize(thumbnail, out var size) < 0 || size.X <= 0 || size.Y <= 0)
                return PreviewStatus.Unavailable;
            var box = DockBehavior.Fit(size.X, size.Y, width, height);
            var properties = new Properties
            {
                Flags = 0x1 | 0x4 | 0x8,
                Destination = new Rect
                {
                    Left = x + box.X, Top = y + box.Y,
                    Right = x + box.X + box.Width, Bottom = y + box.Y + box.Height
                },
                Visible = 1, Opacity = 255
            };
            if (DwmUpdateThumbnailProperties(thumbnail, in properties) < 0)
                return PreviewStatus.Unavailable;
            registrations.Add(thumbnail);
            thumbnail = 0;
            return PreviewStatus.Live;
        }
        finally
        {
            if (thumbnail != 0) DwmUnregisterThumbnail(thumbnail);
        }
    }

    public void Clear()
    {
        foreach (var handle in registrations) DwmUnregisterThumbnail(handle);
        registrations.Clear();
    }

    public void Dispose() => Clear();

    [StructLayout(LayoutKind.Sequential)] private struct Size { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct Properties
    {
        public uint Flags;
        public Rect Destination, Source;
        public byte Opacity;
        public int Visible, ClientOnly;
    }

    [DllImport("user32")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32")] private static extern bool GetWindowDisplayAffinity(nint hwnd, out uint affinity);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("dwmapi")] private static extern int DwmRegisterThumbnail(nint dest, nint source, out nint handle);
    [DllImport("dwmapi")] private static extern int DwmQueryThumbnailSourceSize(nint handle, out Size size);
    [DllImport("dwmapi")] private static extern int DwmUpdateThumbnailProperties(nint handle, in Properties properties);
    [DllImport("dwmapi")] private static extern int DwmUnregisterThumbnail(nint handle);
}
