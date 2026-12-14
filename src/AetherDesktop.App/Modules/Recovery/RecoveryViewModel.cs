using System.Windows;
using System.Windows.Threading;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.Core.Recovery;
using AetherDesktop.Core.Search;
using AetherDesktop.Windows.Recovery;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherDesktop.App.Modules.Recovery;

public sealed partial class RecoveryViewModel : ObservableObject, IDisposable
{
    private readonly RecoveryClient client = new();
    private readonly DispatcherTimer pulse = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly SettingsViewModel? settings;
    private readonly StartupShortcut startup;
    private readonly StartupGuard guard;
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private readonly bool automatic;
    private bool checking, closing, interrupted;
    private StartupState startupState;

    public event Action? Emergency;
    public bool Safe => settings == null;
    public bool Normal => !Safe;
    public bool CanChangeKey => Connected && settings?.CanEdit == true && !Hidden;
    public bool CanHide => Connected && Registered && !Busy;
    public bool CanStart => !Busy && startupState != StartupState.Unavailable && (Normal || StartupEnabled);
    public bool CanReset => Blocked && !Busy;
    public string KeyText => settings?.EmergencyShortcut.ToString() ?? "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanChangeKey), nameof(CanHide))]
    private bool connected;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanHide))]
    private bool registered;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanChangeKey))]
    private bool hidden;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanStart))]
    private bool startupEnabled;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanReset))]
    private bool blocked;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanStart), nameof(CanReset), nameof(CanHide))]
    private bool busy = true;
    [ObservableProperty] private bool conflict;
    [ObservableProperty] private bool startupError;
    [ObservableProperty] private bool previous;
    [ObservableProperty] private bool failed;
    [ObservableProperty] private bool restored;

    public RecoveryViewModel(SettingsViewModel? settings, StartupShortcut startup, StartupGuard guard, bool automatic)
    {
        this.settings = settings;
        this.startup = startup;
        this.guard = guard;
        this.automatic = automatic;
        pulse.Tick += Tick;
        client.Lost += Lost;
    }

    public async Task InitializeAsync()
    {
        Blocked = !automatic && guard.Blocked;
        var load = Task.Run(startup.Read);
        if (settings != null)
        {
            var result = await Task.Run(() => client.ConnectAsync(settings.EmergencyShortcut));
            if (closing) return;
            Connected = client.Connected;
            Registered = Connected && result == Reply.Ok;
            Conflict = result == Reply.Conflict;
            if (Connected) pulse.Start();
        }
        else Restored = await Task.Run(() => ExplorerTaskbar.Restore());
        SetStartup(await load);
        Busy = false;
    }

    private void SetStartup(StartupState state)
    {
        startupState = state;
        StartupEnabled = state is StartupState.On or StartupState.Previous;
        StartupError = state == StartupState.Unavailable;
        Previous = state == StartupState.Previous;
        OnPropertyChanged(nameof(CanStart));
    }

    private void Lost(RecoveryExit reason) => dispatcher.InvokeAsync(() =>
    {
        if (closing) return;
        pulse.Stop();
        Connected = Registered = Hidden = false;
        interrupted = true;
        if (reason == RecoveryExit.Emergency) Emergency?.Invoke();
    });

    private async void Tick(object? sender, EventArgs e)
    {
        if (checking || closing) return;
        checking = true;
        try
        {
            if (await client.SendAsync(Pulse.Ping) == Reply.Ok && Hidden && !Busy &&
                !await Task.Run(client.Intact)) await RestoreAsync();
        }
        finally { checking = false; }
    }

    public async Task SetKeyAsync(Shortcut key)
    {
        if (Busy || !CanChangeKey || settings == null) return;
        Busy = true;
        Conflict = !RecoveryPolicy.Valid(key) || await client.SendAsync(Pulse.Shortcut, key) != Reply.Ok;
        if (!Conflict && client.Connected)
        {
            Registered = true;
            settings.EmergencyShortcut = key;
            OnPropertyChanged(nameof(KeyText));
        }
        Busy = false;
    }

    [RelayCommand] private Task ResetKeyAsync() => SetKeyAsync(RecoveryPolicy.DefaultKey);

    [RelayCommand]
    private async Task ToggleStartupAsync()
    {
        if (!CanStart) return;
        Busy = true;
        var enable = !StartupEnabled;
        var result = await Task.Run(() => startup.Set(enable));
        if (result == StartupState.Unavailable)
        {
            SetStartup(await Task.Run(startup.Read));
            StartupError = true;
        }
        else SetStartup(result);
        OnPropertyChanged(nameof(StartupEnabled));
        Busy = false;
    }

    [RelayCommand]
    private async Task ResetGuardAsync()
    {
        if (!CanReset) return;
        Busy = true;
        Blocked = !await Task.Run(guard.Clear);
        StartupError = Blocked;
        Busy = false;
    }

    [RelayCommand]
    private async Task ToggleBarAsync()
    {
        if (!CanHide || closing) return;
        if (Hidden) { await RestoreAsync(); return; }
        Restored = Failed = false;
        Busy = true;
        try
        {
            Hidden = await Task.Run(client.ArmAsync) && !closing && client.Connected;
            if (!Hidden)
            {
                await client.ReleaseAsync();
                Failed = true;
            }
        }
        finally { Busy = false; OnPropertyChanged(nameof(Hidden)); }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        if (Busy) return;
        Busy = true;
        try
        {
            await client.ReleaseAsync();
            Restored = await Task.Run(() => ExplorerTaskbar.Restore());
            Hidden = client.Armed;
            Failed = !Restored;
        }
        finally { Busy = false; OnPropertyChanged(nameof(Hidden)); }
    }

    public void EndSession()
    {
        Dispose();
        if (automatic && !interrupted && !client.Armed) guard.Clear();
    }

    public async Task ShutdownAsync()
    {
        closing = true;
        pulse.Stop();
        await client.ReleaseAsync();
        if (client.Connected) await client.SendAsync(Pulse.Stop);
        if (automatic && !interrupted && !client.Armed) await Task.Run(guard.Clear);
        Dispose();
    }

    public void Dispose()
    {
        closing = true;
        pulse.Stop();
        client.Lost -= Lost;
        client.Dispose();
    }
}
