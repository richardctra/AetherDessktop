using System.ComponentModel;
using AetherDesktop.App.Modules.MenuBar;
using AetherDesktop.App.Modules.Dock;
using System.Windows;
using System.Windows.Threading;

namespace AetherDesktop.App.Modules.Settings;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel model;
    private readonly DispatcherTimer clock = new();
    private bool closing;
    private bool ready;
    private DockWindow? dock;
    private DockViewModel? dockModel;

    private MenuBarViewModel? widgets;
    private MenuBarWindow? bar;

    public void AttachBar(MenuBarWindow window, MenuBarViewModel viewModel)
    {
        widgets = viewModel;
        bar = window;
        WidgetArea.DataContext = widgets;
    }

    public void AttachDock(DockWindow window, DockViewModel viewModel)
    {
        dock = window;
        dockModel = viewModel;
        DockArea.DataContext = viewModel;
        var area = SystemParameters.WorkArea;
        Height = Math.Min(Height, area.Height - 94);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + Math.Max(0, (area.Height - 88 - Height) / 2);
    }

    private void AddApplication(object sender, RoutedEventArgs e) => dock?.ChooseFile(sender, e);
    private async void RemoveApplication(object sender, RoutedEventArgs e)
    {
        if (dockModel != null && sender is FrameworkElement { DataContext: DockTile tile })
            await dockModel.UnpinAsync(tile);
    }

    private async void MoveLeft(object sender, RoutedEventArgs e)
    {
        if (dockModel != null && sender is FrameworkElement { DataContext: DockTile tile })
            await dockModel.ShiftAsync(tile, -1);
    }

    private async void MoveRight(object sender, RoutedEventArgs e)
    {
        if (dockModel != null && sender is FrameworkElement { DataContext: DockTile tile })
            await dockModel.ShiftAsync(tile, 1);
    }

    public SettingsWindow(SettingsViewModel model)
    {
        this.model = model;
        InitializeComponent();
        DataContext = model;
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        clock.Tick += (_, _) => ScheduleMinute();
        Loaded += (_, _) => ScheduleMinute();
        Closed += (_, _) => clock.Stop();
        StateChanged += (_, _) =>
        {
            var maximized = WindowState == WindowState.Maximized;
            Layout.Margin = new Thickness(maximized ? 8 : 0);
            MaxButton.Content = maximized ? "\uE923" : "\uE922";
        };
    }

    private void ScheduleMinute()
    {
        model.RefreshClock();
        var now = DateTime.Now;
        clock.Interval = TimeSpan.FromMilliseconds(60020 - now.Second * 1000 - now.Millisecond);
        clock.Start();
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (ready || e.Cancel) return;
        e.Cancel = true;
        if (closing) return;
        closing = true;
        IsEnabled = false;
        await Dispatcher.Yield();
        if (dock != null) dock.IsEnabled = false;
        await model.FlushAsync();
        if (widgets != null) await widgets.FlushAsync();
        if (dockModel != null) await dockModel.FlushAsync();
        if (dock != null) dock.IsEnabled = true;
        IsEnabled = true;
        if ((model.Status == SaveState.Failed || dockModel?.Failed == true || widgets?.Failed == true) && MessageBox.Show(this, (string)FindResource("ExitFailed"),
            Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            closing = false;
            return;
        }
        IsEnabled = false;
        if (dock != null) dock.IsEnabled = false;
        bar?.Detach();
        if (widgets != null) await widgets.StopAsync();
        ready = true;
        Close();
    }

    private void Minimize(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    private void ToggleMaximize(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
}
