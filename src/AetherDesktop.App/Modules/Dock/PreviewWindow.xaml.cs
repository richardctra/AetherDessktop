using AetherDesktop.Windows.Personalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using AetherDesktop.Core.Models;
using AetherDesktop.Windows.WindowManagement;

namespace AetherDesktop.App.Modules.Dock;

public partial class PreviewWindow : Window
{
    private readonly ThumbnailService thumbnails = new();
    private readonly int capacity = Math.Clamp((int)((Displays.For(Displays.Style.Dock).Work.Width - 40) / 244), 1, 4);
    private readonly Action<RunningWindow> select;
    private IReadOnlyList<RunningWindow> windows;
    private int page;
    private readonly double anchor;
    private bool closed;
    public int LiveCount => thumbnails.Count;

    public PreviewWindow(string heading, IReadOnlyList<RunningWindow> items, double center, double top,
        Action<RunningWindow> select)
    {
        InitializeComponent();
        this.select = select;
        anchor = center;
        Heading.Text = heading;
        windows = items;
        var work = Displays.For(Displays.Style.Dock).Work;
        Top = top - Height >= work.Top ? top - Height : Math.Min(work.Bottom - Height, top + 76);
        SourceInitialized += (_, _) => DesktopWindows.ConfigureDock(new WindowInteropHelper(this).Handle);
        Closed += (_, _) => { closed = true; thumbnails.Dispose(); };
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(RenderThumbnails);
        Loaded += (_, _) => RenderThumbnails();
        SetPage(0);
    }

    public void Refresh(IReadOnlyList<RunningWindow> items)
    {
        if (closed || windows.SequenceEqual(items)) return;
        windows = items;
        if (windows.Count == 0) { Close(); return; }
        SetPage(page);
    }

    private void SetPage(int requested)
    {
        thumbnails.Clear();
        int last = Math.Max(0, (windows.Count - 1) / capacity);
        page = Math.Clamp(requested, 0, last);
        var part = windows.Skip(page * capacity).Take(capacity).ToArray();
        Width = 22 + 244 * part.Length;
        var area = Displays.For(Displays.Style.Dock).Work;
        Left = Math.Clamp(anchor - Width / 2, area.Left, Math.Max(area.Left, area.Right - Width));
        Cards.ItemsSource = part;
        Number.Text = $"{page + 1} / {last + 1}";
        Previous.IsEnabled = page > 0;
        Next.IsEnabled = page < last;
        Pager.Visibility = last == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (IsLoaded) Dispatcher.InvokeAsync(RenderThumbnails);
    }

    private void RenderThumbnails()
    {
        if (closed || !IsVisible) return;
        UpdateLayout();
        thumbnails.Clear();
        var destination = new WindowInteropHelper(this).Handle;
        var dpi = VisualTreeHelper.GetDpi(this);
        for (int i = 0; i < Cards.Items.Count; i++)
        {
            if (Cards.ItemContainerGenerator.ContainerFromIndex(i) is not ContentPresenter container ||
                container.ContentTemplate?.FindName("Frame", container) is not Border frame ||
                frame.Child is not TextBlock reason) continue;
            var source = (RunningWindow)Cards.Items[i];
            var at = frame.TranslatePoint(new Point(), this);
            int X(double dip) => (int)Math.Round(dip * dpi.DpiScaleX);
            int Y(double dip) => (int)Math.Round(dip * dpi.DpiScaleY);
            var state = thumbnails.Show(destination, source, X(at.X), Y(at.Y), X(frame.ActualWidth), Y(frame.ActualHeight));
            if (state == PreviewStatus.Live) reason.Text = string.Empty;
            else reason.SetResourceReference(TextBlock.TextProperty,
                state == PreviewStatus.Minimized ? "PreviewMinimized" : "PreviewUnavailable");
        }
    }

    private void Choose(object sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: RunningWindow selected }) select(selected);
    }

    private void Back(object sender, RoutedEventArgs args) => SetPage(page - 1);
    private void Forward(object sender, RoutedEventArgs args) => SetPage(page + 1);
}
