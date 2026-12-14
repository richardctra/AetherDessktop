using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AetherDesktop.App.Modules.Personalization;

public static class IconArtwork
{
    public static string ConvertFile(string path)
    {
        if (new FileInfo(path).Length > 8_388_608) throw new InvalidDataException();
        using var source = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(source, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        if (decoder is not (PngBitmapDecoder or JpegBitmapDecoder or IconBitmapDecoder)) throw new InvalidDataException();
        var frame = decoder.Frames.OrderByDescending(f => f.PixelWidth).First();
        if (frame.PixelWidth > 4096 || frame.PixelHeight > 4096) throw new InvalidDataException();
        var factor = Math.Min(1, 128d / Math.Max(frame.PixelWidth, frame.PixelHeight));
        var scaled = new TransformedBitmap(frame, new ScaleTransform(factor, factor));
        var data = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
        int stride = data.PixelWidth * 4;
        var pixels = new byte[stride * data.PixelHeight];
        data.CopyPixels(pixels, stride, 0);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(data.PixelWidth, data.PixelHeight, 96, 96,
            PixelFormats.Bgra32, null, pixels, stride)));
        using var output = new MemoryStream();
        png.Save(output);
        return Convert.ToBase64String(output.ToArray());
    }

    public static Dictionary<string, ImageSource> Decode(Dictionary<string, string> icons)
    {
        var result = new Dictionary<string, ImageSource>();
        foreach (var (key, value) in icons)
        {
            var data = Convert.FromBase64String(value);
            if (data.Length < 32 || System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(16)) is 0 or > 128 ||
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(20)) is 0 or > 128)
                throw new InvalidDataException();
            using var stream = new MemoryStream(data);
            var image = new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            image.Freeze();
            result[key] = image;
        }
        return result;
    }
}
