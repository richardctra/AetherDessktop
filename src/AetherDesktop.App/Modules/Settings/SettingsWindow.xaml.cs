using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;

namespace AetherDesktop.App.Modules.Settings;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel model;
    private readonly DispatcherTimer clock = new();
    private bool closing;
    private bool ready;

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
        await model.FlushAsync();
        IsEnabled = true;
        if (model.Status == SaveState.Failed && MessageBox.Show(this, (string)FindResource("ExitFailed"),
            Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            closing = false;
            return;
        }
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
