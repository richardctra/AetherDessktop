using System.ComponentModel;
using AetherDesktop.App.Modules.Personalization;
using Microsoft.Win32;
using AetherDesktop.App.Modules.Recovery;
using AetherDesktop.App.Modules.ControlCenter;
using AetherDesktop.App.Modules.Search;
using AetherDesktop.App.Modules.Launchpad;
using AetherDesktop.Core.Search;
using System.Windows.Input;
using System.Windows.Interop;
using AetherDesktop.App.Modules.MenuBar;
using AetherDesktop.App.Modules.Dock;
using System.Windows;
using System.Windows.Threading;

namespace AetherDesktop.App.Modules.Settings;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel model;
    private readonly DispatcherTimer clock = new();
    private StudioViewModel? studio;
    public void AttachStudio(StudioViewModel value)
    {
        studio = value;
        SourceInitialized += (_, _) => value.Attach(new WindowInteropHelper(this).Handle);
        Studio.DataContext = Alerts.DataContext = Sizes.DataContext = value;
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(model.Page)) return;
            MainScroll.ScrollToTop();
            Dispatcher.InvokeAsync(() => Navigation.ScrollIntoView(Navigation.SelectedItem));
        };
    }

    private async void ChooseArtwork(object sender, RoutedEventArgs e)
    {
        if (studio == null || sender is not FrameworkElement { DataContext: DockTile tile }) return;
        var file = new OpenFileDialog { Filter = (string)FindResource("PIconFilter") };
        if (file.ShowDialog(this) == true) await studio.SetIconAsync(tile, file.FileName);
    }

    private async void RestoreArtwork(object sender, RoutedEventArgs e)
    {
        if (studio != null && sender is FrameworkElement { DataContext: DockTile tile })
            await studio.SetIconAsync(tile, null);
    }

    private RecoveryViewModel? recovery;
    public void AttachRecovery(RecoveryViewModel value)
    {
        recovery = value;
        RecoveryArea.DataContext = value;
        recovery.Emergency += Close;
    }

    private bool closing;
    private bool ready;
    private DockWindow? dock;
    private DockViewModel? dockModel;

    private ControlCenterViewModel? center;
    private ControlCenterWindow? centerWindow;

    public void AttachCenter(ControlCenterViewModel viewModel, Func<ControlCenterWindow> factory)
    {
        center = viewModel;
        CenterArea.DataContext = viewModel;
        SourceInitialized += (_, _) => viewModel.Attach(new WindowInteropHelper(this).Handle);
        var menu = bar ?? throw new InvalidOperationException("Attach the menu bar before Control Center.");
        viewModel.ToggleRequested += () => OpenCenter(null);
        menu.CenterRequested += OpenCenter;
        menu.CenterDismissed += () => centerWindow?.Hide();

        void OpenCenter(FrameworkElement? anchor)
        {
            if (closing) return;
            menu.Dismiss();
            if (searchWindow?.IsVisible == true) searchWindow.Hide();
            if (launchWindow?.IsVisible == true) launchWindow.Toggle();
            centerWindow ??= factory();
            centerWindow.Toggle(anchor);
        }
    }

    private LaunchpadViewModel? launchpad;
    private LaunchpadWindow? launchWindow;
    private Func<LaunchpadWindow>? createWindow;

    public void AttachLaunchpad(LaunchpadViewModel viewModel, Func<LaunchpadWindow> factory)
    {
        launchpad = viewModel;
        createWindow = factory;
        LaunchArea.DataContext = viewModel;
        SourceInitialized += (_, _) => viewModel.Attach(new WindowInteropHelper(this).Handle);
        viewModel.ToggleRequested += ToggleLaunchpad;
        if (dock != null) dock.LaunchpadRequested += ToggleLaunchpad;
    }

    private void ToggleLaunchpad()
    {
        if (closing || createWindow == null) return;
        if (launchWindow == null)
        {
            launchWindow = createWindow();
            launchWindow.VisibilityRequested += visible => dock?.SetLaunchpadActive(visible);
        }
        if (searchWindow?.IsVisible == true) searchWindow.Hide();
        launchWindow.Toggle();
    }

    private SearchViewModel? finder;
    private SearchWindow? searchWindow;

    public void AttachSearch(SearchWindow window, SearchViewModel viewModel)
    {
        finder = viewModel;
        searchWindow = window;
        SearchArea.DataContext = viewModel;
        SourceInitialized += (_, _) => viewModel.Attach(new WindowInteropHelper(this).Handle);
    }

    private void OpenSearch(object sender, RoutedEventArgs e) => searchWindow?.Toggle();

    private void CaptureKey(object sender, KeyEventArgs args)
    {
        var key = args.Key == Key.System ? args.SystemKey : args.Key;
        if (key is Key.Tab or Key.Escape or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin) return;
        args.Handled = true;
        if (args.IsRepeat) return;
        var candidate = new Shortcut((int)Keyboard.Modifiers, KeyInterop.VirtualKeyFromKey(key));
        if (sender == CenterKey) center?.SetKey(candidate);
        else if (sender == LaunchKey) launchpad?.SetKey(candidate);
        else finder?.SetKey(candidate);
    }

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
            if (WindowState == WindowState.Minimized) clock.Stop();
            else if (!clock.IsEnabled) ScheduleMinute();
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
        if (searchWindow != null) searchWindow.Hide();
        if (finder != null) await finder.FlushAsync();
        if (launchpad != null) await launchpad.FlushAsync();
        if (studio != null) await studio.FlushAsync();
        await model.FlushAsync();
        if (widgets != null) await widgets.FlushAsync();
        if (dockModel != null) await dockModel.FlushAsync();
        if (dock != null) dock.IsEnabled = true;
        IsEnabled = true;
        if ((studio?.Failed == true || model.Status == SaveState.Failed || dockModel?.Failed == true || widgets?.Failed == true || finder?.Failed == true || launchpad?.Failed == true) && MessageBox.Show(this, (string)FindResource("ExitFailed"),
            Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            closing = false;
            return;
        }
        IsEnabled = false;
        if (dock != null) dock.IsEnabled = false;
        studio?.Dispose();
        if (recovery != null) await recovery.ShutdownAsync();
        centerWindow?.Shutdown();
        center?.Dispose();
        launchWindow?.ShutdownLaunchpad();
        launchpad?.Dispose();
        searchWindow?.ShutdownSearch();
        finder?.Dispose();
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
