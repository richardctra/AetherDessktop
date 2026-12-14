using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace AetherDesktop.Scenery;

// Normalized landscape coordinates keep the horizon stable across monitor sizes.
public sealed class SceneView : FrameworkElement
{
    private readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly Stopwatch clock = new();
    private static readonly (double X, double Y, double R, double Phase)[] Stars = MakeStars();
    private static readonly string[][] Palettes =
    [
        ["#0B1035","#214880","#78E6BF","#84FFDD","#284C76","#182E55","#111C37","#081128"],
        ["#431E63","#DB5377","#FFBB72","#FFF1BF","#99436D","#662D5A","#401F46","#1E1634"],
        ["#090823","#34247E","#EB9EE6","#F8D8FF","#55358F","#392268","#211843","#110D29"]
    ];
    private int index;
    private double rate = 1;
    private bool paused;
    private Brush[] paints = [];
    private Brush sky = Brushes.Black, glow = Brushes.Transparent, lake = Brushes.Black, veil = Brushes.Transparent;

    public SceneView()
    {
        ClipToBounds = true;
        IsHitTestVisible = false;
        timer.Tick += (_, _) => InvalidateVisual();
        IsVisibleChanged += (_, _) => Sync();
        Unloaded += (_, _) => { timer.Stop(); clock.Stop(); };
        Configure(1, 60, false);
    }

    public void Configure(int scene, int speed, bool freeze)
    {
        paused = freeze;
        rate = Math.Clamp(speed, 10, 100) / 60d;
        if (index != scene || paints.Length == 0)
        {
            index = Math.Clamp(scene, 1, 3);
            var colors = Palettes[index - 1].Select(s => (Color)ColorConverter.ConvertFromString(s)).ToArray();
            paints = colors.Select(c => Frozen(new SolidColorBrush(c))).ToArray();
            sky = Frozen(new LinearGradientBrush(new GradientStopCollection
            {
                new(colors[0], 0), new(colors[1], .52), new(colors[2], .93)
            }, 90));
            lake = Frozen(new LinearGradientBrush(colors[4], colors[7], 90));
            var clear = colors[3] with { A = 0 };
            glow = Frozen(new RadialGradientBrush(colors[3] with { A = 108 }, clear));
            veil = Frozen(new LinearGradientBrush(new GradientStopCollection
            {
                new(clear, 0), new(colors[3] with { A = 12 }, .55), new(colors[3] with { A = 115 }, .96), new(clear, 1)
            }, 90));
        }
        Sync();
        InvalidateVisual();
    }

    private static Brush Frozen(Brush brush) { brush.Freeze(); return brush; }
    private static (double, double, double, double)[] MakeStars()
    {
        var random = new Random(314);
        return Enumerable.Range(0, 185).Select(_ => (random.NextDouble(), random.NextDouble() * .53,
            .35 + random.NextDouble() * 1.35, random.NextDouble() * 6.28)).ToArray();
    }

    private void Sync()
    {
        if (IsVisible && !paused) { clock.Start(); timer.Start(); }
        else { clock.Stop(); timer.Stop(); }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, t = clock.Elapsed.TotalSeconds * rate;
        if (w < 2 || h < 2) return;
        double u = Math.Min(w / 1400, h / 650);
        dc.DrawRectangle(sky, null, new Rect(0, 0, w, h * .78));
        foreach (var star in Stars)
        {
            var size = u * star.R * (.78 + .32 * Math.Sin(star.Phase + t * .8));
            dc.DrawEllipse(paints[3], null, new Point(w * ((star.X + t / 540) % 1), h * star.Y), size, size);
        }
        if (index != 2)
        {
            for (int j = 0; j < 3; j++)
            {
                var band = new StreamGeometry();
                using (var line = band.Open())
                {
                    line.BeginFigure(new(0, -.14 * h), true, true);
                    line.LineTo(new(w, -.14 * h), true, false);
                    for (int i = 100; i >= 0; i--)
                    {
                        double x = i / 100d;
                        line.LineTo(new(w * x, h * (.29 + .083 * j + .12 * Math.Sin(5 * x + t * .15 + j)
                            + .04 * Math.Cos(12 * x - t * .26 + j))), true, false);
                    }
                }
                band.Freeze();
                dc.DrawGeometry(veil, null, band);
            }
        }
        double sun = w * (index == 2 ? .38 : .68);
        var center = new Point(sun, h * (index == 2 ? .535 : .385));
        dc.DrawEllipse(glow, null, center, .35 * h, .35 * h);
        var radius = h * (index == 2 ? .115 : .067);
        dc.DrawEllipse(paints[3], null, center, radius, radius);
        dc.DrawRectangle(lake, null, new Rect(0, .71 * h, w, .29 * h));
        for (int i = 0; i < 41; i++)
        {
            double p = i / 41d;
            double x = sun + Math.Sin(2.2 * i + t * .45) * w * (.012 + .053 * p);
            dc.PushOpacity(.36 * (1 - p));
            dc.DrawEllipse(paints[3], null, new(x, h * (.71 + p * .29)), (.018 + .016 * Math.Cos(t + i)) * w, 1.8 * u);
            dc.Pop();
        }
        for (int j = 0; j < 4; j++)
        {
            var ridge = new StreamGeometry();
            using (var line = ridge.Open())
            {
                line.BeginFigure(new(0, h), true, true);
                for (int i = 0; i <= 180; i++)
                {
                    double x = i / 180d;
                    double y = .72 + .115 * j - Math.Abs(x - sun / w) * (.52 + j * .045)
                        + Math.Sin(16 * x + 2 * j + index) * .046 + Math.Sin(48 * x + j) * .019 + Math.Sin(i * 2.1) * .006;
                    line.LineTo(new(w * x, h * y), true, false);
                }
                line.LineTo(new(w, h), true, false);
            }
            ridge.Freeze();
            var cut = (j == 0 ? .715 : j == 3 ? 1 : .735 + .08 * j) * h;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, cut)));
            dc.DrawGeometry(paints[4 + j], null, ridge);
            dc.Pop();
        }
    }
}
