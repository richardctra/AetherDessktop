using System.Windows;
using AetherDesktop.App.Modules.MenuBar;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.Core.Models;
using AetherDesktop.Core.Search;
using AetherDesktop.Windows.ControlCenter;
using AetherDesktop.Windows.Search;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherDesktop.App.Modules.ControlCenter;

public sealed partial class ControlCenterViewModel : ObservableObject, IDisposable
{
    private readonly SettingsViewModel settings;
    private readonly MenuBarViewModel widgets;
    private readonly Connections connections;
    private readonly AudioDeviceService devices;
    private SearchHotkey? hotkey;
    private CancellationTokenSource? session;
    private bool? wifi, bluetooth;
    private static string Text(string key) => (string)Application.Current.FindResource(key);

    public LevelControl Volume { get; }
    public LevelControl Brightness { get; }
    public WidgetViewModel Media => widgets.Items.Single(w => w.IsMedia);
    public bool CanEdit => settings.CanEdit;
    public string HotkeyText => hotkey?.Active?.ToString() ?? Text("SearchOff");
    public event Action? ToggleRequested;
    public event Action? DismissRequested;
    [ObservableProperty] private bool conflict;
    [ObservableProperty] private string connection = "";
    [ObservableProperty] private bool online;
    [ObservableProperty] private string outputName = "";
    [ObservableProperty] private string wifiText = "";
    [ObservableProperty] private string bluetoothText = "";
    [ObservableProperty] private bool wifiOn;
    [ObservableProperty] private bool bluetoothOn;
    [ObservableProperty] private bool busy;
    [ObservableProperty] private bool error;

    public ControlCenterViewModel(SettingsViewModel settings, MenuBarViewModel widgets,
        AudioService audio, BrightnessService screen, Connections connections, AudioDeviceService devices)
    {
        this.settings = settings;
        this.widgets = widgets;
        this.connections = connections;
        this.devices = devices;
        static Level? Sound(OutputLevel? v) => v == null ? null : new(v.Device, v.Percent, v.Muted);
        static Level? Light(PanelLevel? v) => v == null ? null : new(v.Instance, v.Percent);
        Volume = new(() => Sound(audio.Read()), edit => Sound(edit.ChangeMute
            ? audio.SetMute(edit.Muted, edit.Device) : audio.SetVolume(edit.Percent, edit.Device)));
        Brightness = new(() => Light(screen.Read()), edit => Light(screen.Set(edit.Percent, edit.Device)));
    }

    public void Attach(nint handle)
    {
        hotkey = new(handle, HotkeyTarget.Center);
        hotkey.Invoked += Toggle;
        Conflict = !hotkey.TrySet(settings.CenterShortcut);
        OnPropertyChanged(nameof(HotkeyText));
    }

    public void SetKey(Shortcut key)
    {
        if (!CanEdit || hotkey == null) return;
        Conflict = !hotkey.TrySet(key);
        if (!Conflict) settings.CenterShortcut = key;
        OnPropertyChanged(nameof(HotkeyText));
    }

    [RelayCommand] private void Toggle() => ToggleRequested?.Invoke();
    [RelayCommand] private void ResetShortcut() => SetKey(Shortcut.CenterDefault);
    [RelayCommand] private void Mute() => Volume.ToggleMute();

    public void Open()
    {
        if (session != null) return;
        session = new();
        var token = session.Token;
        Busy = Error = Online = false;
        OutputName = Text("CCOutput");
        Connection = Text("CCUnknown");
        UpdateRadios(new(null, null));
        Volume.Start(token);
        Brightness.Start(token);
        widgets.SetCenterOpen(true);
        _ = WatchAsync(Volume.RefreshAsync, 1500, token);
        _ = WatchAsync(Brightness.RefreshAsync, 3500, token);
        _ = WatchAsync(() => ReadNetworkAsync(token), 5000, token);
        _ = WatchAsync(() => ReadDevicesAsync(token), 4000, token);
    }

    private static async Task WatchAsync(Func<Task> action, int interval, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await action();
                await Task.Delay(interval, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task ReadNetworkAsync(CancellationToken token)
    {
        var result = await Task.Run(connections.Network, token);
        if (token.IsCancellationRequested) return;
        Connection = Text("CC" + result);
        Online = result == Connectivity.Internet;
        if (Busy) return;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(2500);
        var state = await Task.Run(() => connections.ReadAsync(timeout.Token), token);
        if (!token.IsCancellationRequested && !Busy) UpdateRadios(state);
    }

    private async Task ReadDevicesAsync(CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(3000);
        var name = await Task.Run(() => devices.OutputAsync(timeout.Token), token);
        if (!token.IsCancellationRequested) OutputName = string.IsNullOrWhiteSpace(name) ? Text("CCOutput") : name;
    }

    private void UpdateRadios(RadioLevels levels)
    {
        (wifi, bluetooth) = levels;
        WifiOn = wifi == true;
        BluetoothOn = bluetooth == true;
        WifiText = Caption(wifi);
        BluetoothText = Caption(bluetooth);
        static string Caption(bool? state) => Text(state switch { true => "CCOn", false => "CCOff", null => "CCManage" });
    }

    [RelayCommand]
    private async Task SwitchAsync(SettingsPage page)
    {
        if (session == null || Busy) return;
        var token = session.Token;
        var state = page == SettingsPage.Wifi ? wifi : bluetooth;
        if (state == null) { await SettingsAsync(page); return; }
        Busy = true;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        bool changed = await connections.SwitchAsync(page, !state.Value, timeout.Token);
        if (token.IsCancellationRequested) return;
        if (changed)
        {
            var result = await connections.ReadAsync(timeout.Token);
            if (!token.IsCancellationRequested) UpdateRadios(result);
        }
        else await SettingsAsync(page);
        if (!token.IsCancellationRequested) Busy = false;
    }

    [RelayCommand]
    private async Task SettingsAsync(SettingsPage page)
    {
        if (session == null) return;
        var token = session.Token;
        var opened = await connections.OpenAsync(page);
        if (token.IsCancellationRequested) return;
        Error = !opened;
        if (opened) DismissRequested?.Invoke();
    }

    public void Close()
    {
        if (session == null) return;
        session.Cancel();
        session.Dispose();
        session = null;
        Busy = false;
        widgets.SetCenterOpen(false);
    }

    public void Dispose()
    {
        Close();
        hotkey?.Dispose();
        hotkey = null;
    }
}
