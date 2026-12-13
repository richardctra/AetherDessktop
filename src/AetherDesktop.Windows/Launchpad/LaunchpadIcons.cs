using System.Runtime.InteropServices;
using System.IO;
using Windows.ApplicationModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AetherDesktop.Core.Launchpad;
using AetherDesktop.Windows.Shell;

namespace AetherDesktop.Windows.Launchpad;

public sealed class LaunchpadIcons(IconService icons)
{
    private readonly Dictionary<string, ImageSource> cache = [];

    public async Task<ImageSource?> GetAsync(CatalogApp app, CancellationToken token = default)
    {
        lock (cache)
            if (cache.TryGetValue(app.Id, out var saved)) return saved;
        ImageSource? image = null;
        if (app.Hit.Target.Contains('!') && app.WindowKey.StartsWith("aumid:", StringComparison.Ordinal))
        {
            try
            {
                var info = AppInfo.GetFromAppUserModelId(app.WindowKey[6..]);
                var logo = info?.DisplayInfo.GetLogo(new global::Windows.Foundation.Size(96, 96));
                if (logo != null)
                {
                    using var data = await logo.OpenReadAsync().AsTask(token).ConfigureAwait(false);
                    using var input = data.AsStreamForRead();
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = 96;
                    bitmap.StreamSource = input;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    image = FitArtwork(bitmap);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException) { /* Use the Shell icon below. */ }
        }
        token.ThrowIfCancellationRequested();
        try { image ??= FromShell(app.Hit.Target); }
        catch (Exception e) when (e is COMException or ArgumentException or InvalidOperationException
            or NotSupportedException or System.ComponentModel.Win32Exception) { }
        image ??= icons.Get(app.Executable);
        if (image == null) return null;
        lock (cache)
        {
            if (cache.Count >= 160) cache.Remove(cache.Keys.First());
            cache[app.Id] = image;
        }
        return image;
    }

    // Some Start tiles use a large transparent safe area around the application mark.
    private static BitmapSource FitArtwork(BitmapSource source)
    {
        int width = source.PixelWidth, height = source.PixelHeight;
        if (width != height || width > 256 || width < 24) return source;
        var pixels = new byte[width * height * 4];
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        converted.CopyPixels(pixels, width * 4, 0);
        int inset = width / 2;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (pixels[4 * (y * width + x) + 3] > 20)
                    inset = Math.Min(inset, Math.Min(Math.Min(x, width - 1 - x), Math.Min(y, height - 1 - y)));
        if (inset <= width / 9 || inset >= width / 2) return source;
        inset -= Math.Max(1, (width - 2 * inset) / 12);
        var cropped = new CroppedBitmap(source, new Int32Rect(inset, inset, width - 2 * inset, height - 2 * inset));
        cropped.Freeze();
        return cropped;
    }

    private static BitmapSource? FromShell(string target)
    {
        var iid = typeof(IImageFactory).GUID;
        if (SHCreateItemFromParsingName(target, 0, ref iid, out var factory) < 0 || factory == null) return null;
        nint bitmap = 0;
        try
        {
            if (factory.GetImage(new SizeRequest { Width = 96, Height = 96 }, 0x104, out bitmap) < 0 || bitmap == 0)
                return null;
            var image = Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        finally
        {
            if (bitmap != 0) DeleteObject(bitmap);
            Marshal.ReleaseComObject(factory);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SizeRequest { public int Width, Height; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageFactory
    {
        [PreserveSig] int GetImage(SizeRequest size, uint flags, out nint bitmap);
    }

    [DllImport("shell32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHCreateItemFromParsingName(string path, nint context, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IImageFactory? factory);
    [DllImport("gdi32")] private static extern bool DeleteObject(nint bitmap);
}
