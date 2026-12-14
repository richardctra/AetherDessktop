using System.Globalization;
using System.IO;
using AetherDesktop.Core.Search;
using AetherDesktop.App.Themes;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;

namespace AetherDesktop.App.Modules.Settings;

public enum SaveState { Saving, Saved, Failed, ReadOnly }

public sealed partial class SettingsViewModel(ISettingsStore store, ThemeManager theme,
    CultureInfo system, ILogger logger) : ObservableObject
{
    private CancellationTokenSource? debounce;
    private Task pending = Task.CompletedTask;
    private DesktopSettings current = DesktopSettings.Defaults(system);
    private int revision;

    [ObservableProperty] private SaveState status = SaveState.Saved;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Section))] private int page;
    public string Section
    {
        get => Page.ToString(CultureInfo.InvariantCulture);
        set { if (int.TryParse(value, out var index) && index is >= 0 and <= 16) Page = index; }
    }
    [ObservableProperty] private bool recovered;
    [ObservableProperty] private bool canEdit = true;
    [ObservableProperty] private string time = "";
    [ObservableProperty] private string date = "";

    public string Version => $"v{typeof(SettingsViewModel).Assembly.GetName().Version!.ToString(3)}";
    public IReadOnlyList<string> Colors => DesktopSettings.Palette;
    public string Accent { get => current.Accent; set { if (value != null) Update(current with { Accent = value }); } }
    public bool AutoGame { get => current.AutoGame; set => Update(current with { AutoGame = value }); }
    public bool Economy { get => current.Economy; set => Update(current with { Economy = value }); }

    private DesktopSettings? preview;
    private bool gaming;
    public void SetGaming(bool active)
    {
        gaming = active;
        RefreshTheme();
    }

    private void RefreshTheme()
    {
        var visual = preview == null ? current : current with
            { Theme = preview.Theme, Accent = preview.Accent, Opacity = preview.Opacity };
        theme.Apply(gaming ? visual with { Opacity = 95 } : visual);
    }

    public Shortcut DockShortcut { get => current.DockShortcut; set => Update(current with { DockShortcut = value }); }
    public Shortcut EmergencyShortcut { get => current.EmergencyShortcut; set => Update(current with { EmergencyShortcut = value }); }
    public Shortcut CenterShortcut { get => current.CenterShortcut; set => Update(current with { CenterShortcut = value }); }
    public void ApplyTheme(string mode, string accentColor, int glass, bool temporary)
    {
        var next = current with { Theme = mode, Accent = accentColor, Opacity = glass };
        preview = temporary ? next : null;
        if (!temporary) Update(next);
        RefreshTheme();
    }

    public void EndPreview() { preview = null; RefreshTheme(); }

    public int Opacity { get => current.Opacity; set => Update(current with { Opacity = value }); }
    public bool IsDark { get => current.Theme == "Dark"; set { if (value) Update(current with { Theme = "Dark" }); } }
    public bool IsLight { get => !IsDark; set { if (value) Update(current with { Theme = "Light" }); } }
    public bool IsPortuguese { get => current.Language == "pt-BR"; set { if (value) Update(current with { Language = "pt-BR" }); } }
    public bool IsEnglish { get => !IsPortuguese; set { if (value) Update(current with { Language = "en-US" }); } }

    public async Task InitializeAsync()
    {
        LoadResult result;
        try { result = await Task.Run(() => store.LoadAsync()); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.Warning("Settings unavailable {ErrorType}", error.GetType().Name);
            result = new(DesktopSettings.Defaults(system), LoadState.ReadOnly);
        }
        logger.Information("Startup {Version} {State}", Version, result.State);
        current = result.Settings;
        CanEdit = result.State != LoadState.ReadOnly;
        Recovered = result.State is LoadState.Recovered or LoadState.Reset;
        theme.Apply(current);
        RefreshClock();
        if (!CanEdit) Status = SaveState.ReadOnly;
        else if (result.State != LoadState.Loaded) await SaveAsync(++revision, CancellationToken.None);
    }

    public void RefreshClock()
    {
        var now = DateTime.Now;
        var culture = CultureInfo.GetCultureInfo(current.Language);
        Time = now.ToString("t", culture);
        Date = now.ToString(IsPortuguese ? "dddd, d 'de' MMMM" : "dddd, MMMM d", culture);
    }

    [RelayCommand]
    private void Reset() => Update(DesktopSettings.Defaults(system) with { DockShortcut = current.DockShortcut, CenterShortcut = current.CenterShortcut, EmergencyShortcut = current.EmergencyShortcut });

    private void Update(DesktopSettings next)
    {
        if (current == next || !CanEdit) return;
        next.Validate();
        var prior = current;
        current = next;
        if (prior.Theme != next.Theme || prior.Language != next.Language ||
            prior.Opacity != next.Opacity || prior.Accent != next.Accent)
        {
            RefreshTheme();
            RefreshClock();
        }
        if (prior.AutoGame != next.AutoGame) OnPropertyChanged(nameof(AutoGame));
        if (prior.Economy != next.Economy) OnPropertyChanged(nameof(Economy));
        Recovered = false;
        foreach (var property in new[] { nameof(IsDark), nameof(IsLight), nameof(IsEnglish),
                     nameof(IsPortuguese), nameof(Opacity), nameof(Accent) })
            OnPropertyChanged(property);
        debounce?.Cancel();
        debounce?.Dispose();
        debounce = new CancellationTokenSource();
        pending = SaveAsync(++revision, debounce.Token);
    }

    public async Task FlushAsync()
    {
        await pending;
        if (Status == SaveState.Failed) await SaveAsync(++revision, CancellationToken.None);
    }

    private async Task SaveAsync(int id, CancellationToken token)
    {
        Status = SaveState.Saving;
        var snapshot = current;
        try
        {
            if (token.CanBeCanceled) await Task.Delay(300, token);
            await Task.Run(() => store.SaveAsync(snapshot, token), token);
            if (id == revision) Status = SaveState.Saved;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            logger.Warning("Save failed {ErrorType}", error.GetType().Name);
            if (id == revision) Status = SaveState.Failed;
        }
    }
}
