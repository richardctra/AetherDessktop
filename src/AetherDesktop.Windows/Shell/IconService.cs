using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AetherDesktop.Core.Models;

namespace AetherDesktop.Windows.Shell;

public sealed class IconService
{
    private readonly Dictionary<string, ImageSource> cache = new(DockLayout.Comparer);

    private readonly Dictionary<string, string> names = new(DockLayout.Comparer);

    public string DisplayName(string path, string fallback)
    {
        lock (cache)
        {
            if (names.TryGetValue(path, out var name)) return name;
            if (names.Count >= 160) names.Clear();
            try
            {
                var description = FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim();
                if (!string.IsNullOrEmpty(description) && description.Length <= 70 && !description.Any(char.IsControl))
                    return names[path] = description;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
                or System.ComponentModel.Win32Exception) { }
            return names[path] = fallback;
        }
    }

    public ImageSource? Get(string? path)
    {
        if (path == null) return null;
        lock (cache)
        {
            if (cache.TryGetValue(path, out var cached)) return cached;
            if (SHGetFileInfoW(path, 0, out var info, (uint)Marshal.SizeOf<FileInfo>(), 0x100) == 0 ||
                info.Icon == 0) return null;
            try
            {
                var image = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                if (cache.Count >= 160) cache.Clear();
                return cache[path] = image;
            }
            catch (Exception ex) when (ex is ArgumentException or COMException or NotSupportedException)
            { return null; }
            finally { DestroyIcon(info.Icon); }
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileInfo
    {
        public nint Icon;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Type;
    }

    [DllImport("shell32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint SHGetFileInfoW(string path, uint attributes, out FileInfo info, uint size, uint flags);
    [DllImport("user32")] private static extern bool DestroyIcon(nint icon);
}
