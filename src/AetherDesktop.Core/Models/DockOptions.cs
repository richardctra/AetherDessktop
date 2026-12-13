namespace AetherDesktop.Core.Models;

public sealed record DockOptions(
    bool Magnify = true, bool Previews = true, bool AutoHide = false,
    bool HideFullscreen = true, bool Attention = true, int PreviewDelay = 500)
{
    public void Validate()
    {
        if (PreviewDelay is < 200 or > 1500)
            throw new InvalidDataException("Invalid preview delay.");
    }
}

public static class DockBehavior
{
    public static double Magnification(int distance) => Math.Abs((long)distance) switch
    {
        0 => 1.34,
        1 => 1.15,
        2 => 1.05,
        _ => 1
    };

    public static bool NearEdge(double x, double y, double left, double width, double bottom, double screenBottom)
        => x >= left && x <= left + width && y >= bottom - 8 && y < screenBottom;

    public static (int X, int Y, int Width, int Height) Fit(int width, int height, int boxWidth, int boxHeight)
    {
        if (Math.Min(Math.Min(width, height), Math.Min(boxWidth, boxHeight)) <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        double ratio = Math.Min((double)boxWidth / width, (double)boxHeight / height);
        int w = Math.Clamp((int)Math.Round(width * ratio), 1, boxWidth);
        int h = Math.Clamp((int)Math.Round(height * ratio), 1, boxHeight);
        return ((boxWidth - w) / 2, (boxHeight - h) / 2, w, h);
    }
}
