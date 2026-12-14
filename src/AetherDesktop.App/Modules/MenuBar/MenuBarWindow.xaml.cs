using System.ComponentModel;
using System.Windows.Threading;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.Windows.WindowManagement;

namespace AetherDesktop.App.Modules.MenuBar;

public partial class MenuBarWindow : Window
{
    private readonly MenuBarViewModel model;
    private readonly SettingsWindow settings;
    private TopAppBar? shell;
    private readonly DispatcherTimer hover = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private long lastInside;
    private DateTime month;
    private DateTime selected;

    public MenuBarWindow(MenuBarViewModel model, SettingsWindow settings)
    {
        this.model = model;
        this.settings = settings;
        InitializeComponent();
        DataContext = model;
        IsVisibleChanged += (_, _) => { if (!IsVisible) Dismiss(); };
        Closing += (_, _) => Detach();
        hover.Tick += CheckPointer;
        Panel.Closed += (_, _) =>
        {
            hover.Stop();
            Details.DataContext = null;
            Panel.PlacementTarget = null;
        };
    }

    public void Attach()
    {
        shell = new TopAppBar(this);
        model.PropertyChanged += Changed;
        shell.SetVisible(model.Presented);
    }

    public void Detach()
    {
        model.PropertyChanged -= Changed;
        Dismiss();
        shell?.Dispose();
        shell = null;
    }

    private void Changed(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(model.Visible) or nameof(model.Presented))
            shell?.SetVisible(model.Presented);
    }

    public event Action<FrameworkElement>? CenterRequested;
    public event Action? CenterDismissed;

    private void OpenCenter(object sender, RoutedEventArgs e)
    {
        Dismiss();
        CenterRequested?.Invoke(CenterButton);
    }

    private void OpenPanel(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: WidgetViewModel widget } target) return;
        CenterDismissed?.Invoke();
        var toggle = Panel.IsOpen && Panel.PlacementTarget == target;
        Dismiss();
        if (toggle) return;
        Panel.PlacementTarget = target;
        Details.DataContext = widget;
        if (widget.IsClock) Today(sender, e);
        Panel.IsOpen = true;
        lastInside = Environment.TickCount64;
        hover.Start();
    }

    private void CheckPointer(object? sender, EventArgs args)
    {
        if (!Panel.IsOpen || Panel.PlacementTarget is not FrameworkElement { IsVisible: true } target)
        {
            Dismiss();
            return;
        }
        if (!DesktopState.TryCursor(out var x, out var y)) return;
        var cursor = new Point(x, y);
        if (Contains(target, cursor) || Contains(Details, cursor))
            lastInside = Environment.TickCount64;
        else if (Environment.TickCount64 - lastInside >= 180)
            Dismiss();

        static bool Contains(FrameworkElement element, Point position) =>
            element.IsVisible && PresentationSource.FromVisual(element) != null &&
            new Rect(element.RenderSize).Contains(element.PointFromScreen(position));
    }

    private void DrawMonth()
    {
        if (Details.DataContext is not WidgetViewModel widget) return;
        var culture = CultureInfo.GetCultureInfo(widget.Language);
        var caption = month.ToString("Y", culture);
        MonthLabel.Text = char.ToUpper(caption[0], culture) + caption[1..];
        Days.Children.Clear();
        var first = (int)culture.DateTimeFormat.FirstDayOfWeek;
        for (int i = 0; i < 7; i++)
        {
            var label = new TextBlock { Text = culture.DateTimeFormat.ShortestDayNames[(i + first) % 7],
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 7) };
            label.SetResourceReference(ForegroundProperty, "Muted");
            Days.Children.Add(label);
        }
        var start = new DateTime(month.Year, month.Month, 1);
        var offset = ((int)start.DayOfWeek - first + 7) % 7;
        for (int i = 0; i < 42; i++)
        {
            var date = start.AddDays(i - offset);
            var day = new Button { Content = date.Day, ToolTip = date.ToString("D", culture), Tag = date,
                Padding = new Thickness(0), Height = 29, Margin = new Thickness(1),
                BorderThickness = new Thickness(date == DateTime.Today ? 1 : 0) };
            if (date == selected) day.SetResourceReference(BackgroundProperty, "Tint");
            day.SetResourceReference(ForegroundProperty, date == selected || date == DateTime.Today ?
                "Highlight" : date.Month != month.Month ? "Muted" : "Ink");
            day.Click += SelectDay;
            Days.Children.Add(day);
        }
    }

    private void SelectDay(object sender, RoutedEventArgs args)
    {
        selected = month = (DateTime)((Button)sender).Tag;
        DrawMonth();
    }

    private void Today(object sender, RoutedEventArgs args) { selected = month = DateTime.Today; DrawMonth(); }
    private void PreviousMonth(object sender, RoutedEventArgs args) { if (month.Year > 2) month = month.AddMonths(-1); DrawMonth(); }
    private void NextMonth(object sender, RoutedEventArgs args) { if (month.Year < 9998) month = month.AddMonths(1); DrawMonth(); }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Dismiss(); e.Handled = true; }
    }

    public void Dismiss()
    {
        hover.Stop();
        Panel.IsOpen = false;
    }
    private void Preferences(object sender, RoutedEventArgs e)
    {
        Dismiss();
        settings.Show();
        if (settings.WindowState == WindowState.Minimized) settings.WindowState = WindowState.Normal;
        settings.Activate();
    }
    private void Customize(object sender, RoutedEventArgs e) { ((SettingsViewModel)settings.DataContext).Page = 3; Preferences(sender, e); }
}
