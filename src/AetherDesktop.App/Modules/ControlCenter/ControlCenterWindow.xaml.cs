using AetherDesktop.Windows.Personalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AetherDesktop.Windows.WindowManagement;

namespace AetherDesktop.App.Modules.ControlCenter;

public partial class ControlCenterWindow : Window
{
    private readonly ControlCenterViewModel model;
    private readonly DispatcherTimer hover = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private FrameworkElement? anchor;
    private long lastInside;
    private bool shutdown;

    public ControlCenterWindow(ControlCenterViewModel model)
    {
        this.model = model;
        InitializeComponent();
        DataContext = model;
        model.DismissRequested += Hide;
        hover.Tick += CheckPointer;
        Deactivated += (_, _) =>
        {
            if (!model.Busy && anchor?.IsMouseOver != true) Hide();
        };
        Closing += (_, e) =>
        {
            if (!shutdown) { e.Cancel = true; Hide(); }
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) return;
            hover.Stop();
            anchor = null;
            model.Close();
        };
    }

    public void Toggle(FrameworkElement? origin)
    {
        if (IsVisible) { Hide(); return; }
        anchor = origin;
        var bounds = Displays.For(Displays.Style.Center).Work;
        MaxHeight = Math.Max(150, bounds.Height - 16);
        Left = Math.Max(bounds.Left, bounds.Right - Width - 6);
        Top = bounds.Top + 4;
        model.Open();
        Show();
        Displays.Position(this, Displays.Style.Center, ActualWidth, ActualHeight, 5);
        Activate();
        lastInside = Environment.TickCount64;
        if (origin != null && origin.IsVisible) hover.Start();
    }

    private void CheckPointer(object? sender, EventArgs e)
    {
        if (anchor?.IsVisible != true) { Hide(); return; }
        if (!DesktopState.TryCursor(out var x, out var y)) return;
        var cursor = new Point(x, y);
        if (IsMouseCaptureWithin || model.Busy || Contains(anchor, cursor) || Contains(this, cursor))
            lastInside = Environment.TickCount64;
        else if (Environment.TickCount64 - lastInside >= 180) Hide();

        static bool Contains(FrameworkElement item, Point point) =>
            PresentationSource.FromVisual(item) != null && new Rect(item.RenderSize).Contains(item.PointFromScreen(point));
    }

    private void Dismiss(object sender, RoutedEventArgs e) => Hide();

    private void KeyPressed(object sender, KeyEventArgs args)
    {
        if (args.Key == Key.Escape) { Hide(); args.Handled = true; }
    }

    public void Shutdown()
    {
        shutdown = true;
        model.DismissRequested -= Hide;
        Hide();
        Close();
    }
}
