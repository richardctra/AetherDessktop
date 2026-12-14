using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using AetherDesktop.Core.Models;
using AetherDesktop.Core.Personalization;
using AetherDesktop.Infrastructure.Personalization;
using AetherDesktop.Windows.Personalization;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.App.Modules.MenuBar;
using AetherDesktop.App.Modules.Dock;
using AetherDesktop.App.Modules.Search;
using AetherDesktop.App.Modules.Launchpad;
using AetherDesktop.App.Modules.ControlCenter;
using AetherDesktop.App.Modules.Recovery;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using AetherDesktop.Windows.Search;
using AetherDesktop.Core.Search;

namespace AetherDesktop.App.Modules.Personalization;

public sealed record ProfileChoice(string Key, string Title);
public sealed record RuleChoice(AppRule Rule, string Caption);

public sealed partial class StudioViewModel(StyleStore store, SettingsViewModel settings, DockViewModel dock,
    MenuBarViewModel widgets, SearchViewModel search, LaunchpadViewModel launchpad, ControlCenterViewModel center,
    RecoveryViewModel recovery) : ObservableObject, IDisposable
{
    public SettingsViewModel Settings => settings;
    public DockViewModel Dock => dock;
    public MenuBarViewModel Widgets => widgets;
    public SearchViewModel Search => search;
    public LaunchpadViewModel Launchpad => launchpad;
    public ControlCenterViewModel Center => center;
    public RecoveryViewModel Recovery => recovery;
    private readonly WallpaperClient paper = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private StyleBook book = StyleBook.Default;
    private Visuals current = new();
    private WidgetLayout? priorBar;
    private string? automatic;
    private Task pending = Task.CompletedTask;
    private CancellationTokenSource? delay;
    private CancellationTokenSource? paintDelay;
    private int revision;
    private bool disposed, sampling, loading;
    private long cpuTime, elapsed;
    private static string Text(string name) => (string)Application.Current.FindResource(name);

    [ObservableProperty] private string notice = "";
    [ObservableProperty] private bool failed;
    [ObservableProperty] private bool canEdit;
    [ObservableProperty] private bool wallpaperFailed;
    [ObservableProperty] private string customName = "";
    [ObservableProperty] private string autoLabel = "";
    [ObservableProperty] private ProfileChoice[] profiles = [];
    [ObservableProperty] private RuleChoice[] rules = [];
    [ObservableProperty] private Display[] screens = [];
    [ObservableProperty] private string memory = "";
    [ObservableProperty] private string cpu = "—";
    [ObservableProperty] private string uptime = "";
    [ObservableProperty] private int selectedPart;
    [ObservableProperty] private bool wallpaperRunning;
    [ObservableProperty] private int selectedScene = 1;
    public event Action? SceneChanged;
    private SearchHotkey? dockKey;
    [ObservableProperty] private bool dockConflict;
    public string DockKeyText => dockKey?.Active?.ToString() ?? Text("SearchOff");
    public void Attach(nint handle)
    {
        dockKey = new(handle, HotkeyTarget.Dock);
        dockKey.Invoked += () => Dock.Visible = !Dock.Visible;
        DockConflict = !dockKey.TrySet(Settings.DockShortcut);
        OnPropertyChanged(nameof(DockKeyText));
    }

    public void SetDockKey(Shortcut key)
    {
        if (dockKey == null || !Settings.CanEdit) return;
        DockConflict = !dockKey.TrySet(key);
        if (!DockConflict) Settings.DockShortcut = key;
        OnPropertyChanged(nameof(DockKeyText));
    }

    [RelayCommand] private void ResetDockKey() => SetDockKey(Shortcut.DockDefault);
    public bool Editable => CanEdit && automatic == null;
    public bool AutoActive => automatic != null;
    public bool HasScene => current.Scene > 0;
    [ObservableProperty] private bool manualGame;
    [ObservableProperty] private bool gameActive;
    private GameMode Mode => new(ManualGame, Settings.AutoGame, Dock.AnyFullscreen);
    public bool Paused => current.Paused || GameActive;
    partial void OnManualGameChanged(bool value) => RefreshGame();
    private void DockChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Dock.AnyFullscreen)) RefreshGame();
    }

    private void RefreshGame()
    {
        if (disposed || GameActive == Mode.Active) return;
        GameActive = Mode.Active;
        Dock.Gaming = GameActive;
        Widgets.SetGaming(GameActive);
        Settings.SetGaming(GameActive);
        Displays.Apply(Mode.Effective(current));
        RefreshFields();
        ScheduleWallpaper();
    }
    public bool CanPosition => SelectedPart < 4;
    public bool BarSelected => SelectedPart == 1;
    public bool DockSelected => SelectedPart == 0;
    public string ScreenLabel => Target.Display == "" ? Text("PPrimary") :
        Screens.FirstOrDefault(d => d.Id == Target.Display)?.Label ?? Text("PMissing");
    public string SceneLabel => Text("PScene" + current.Scene);
    public string TargetLabel => Text("PPart" + SelectedPart);
    private Placement Target => SelectedPart switch
    {
        1 => current.Bar, 2 => current.Search, 3 => current.Center, 4 => current.Grid,
        5 => current.Wallpaper, _ => current.Dock
    };
    public int X { get => Target.X; set => Place(Target with { X = Math.Clamp(value, 0, 100) }); }
    public int Y { get => Target.Y; set => Place(Target with { Y = Math.Clamp(value, 0, 100) }); }
    public int IconSize { get => current.IconSize; set => Change(current with { IconSize = Math.Clamp(value, 24, 60) }); }
    public int Radius { get => current.Radius; set => Change(current with { Radius = Math.Clamp(value, 0, 36) }); }
    public int BarHeight { get => current.BarHeight; set => Change(current with { BarHeight = Math.Clamp(value, 28, 52) }); }
    public int BarWidth { get => current.BarWidth; set => Change(current with { BarWidth = Math.Clamp(value, 40, 100) }); }
    public int Motion { get => current.Motion; set => Change(current with { Motion = Math.Clamp(value, 0, 125) }); }
    public int Speed { get => current.Speed; set => Change(current with { Speed = Math.Clamp(value, 10, 100) }); }

    partial void OnSelectedPartChanged(int value) => RefreshFields();
    partial void OnSelectedSceneChanged(int value) => SceneChanged?.Invoke();
    partial void OnCanEditChanged(bool value) => OnPropertyChanged(nameof(Editable));

    private void Place(Placement value) => Change(SelectedPart switch
    {
        1 => current with { Bar = value }, 2 => current with { Search = value },
        3 => current with { Center = value }, 4 => current with { Grid = value },
        5 => current with { Wallpaper = value }, _ => current with { Dock = value }
    });

    private void RefreshFields()
    {
        loading = true;
        foreach (var key in new[] { nameof(X), nameof(Y), nameof(IconSize), nameof(Radius), nameof(BarHeight),
            nameof(BarWidth), nameof(Speed), nameof(Motion), nameof(ScreenLabel), nameof(TargetLabel),
            nameof(CanPosition), nameof(BarSelected), nameof(DockSelected), nameof(HasScene), nameof(Paused),
            nameof(SceneLabel), nameof(Editable), nameof(AutoActive) }) OnPropertyChanged(key);
        loading = false;
        SceneChanged?.Invoke();
    }

    public async Task InitializeAsync()
    {
        try
        {
            var loaded = await Task.Run(store.LoadAsync);
            book = loaded.Book;
            if (loaded.Recovered) Notice = Text("RecoveredText");
            foreach (var item in book.Profiles) await Task.Run(() => IconArtwork.Decode(item.Visual.Icons));
            await SetVisualAsync(book.Current);
            CanEdit = true;
        }
        catch (Exception) { CanEdit = false; Notice = Text("Unavailable"); }
        if (disposed) return;
        Screens = Displays.List();
        Rebuild();
        RefreshFields();
        Dock.PropertyChanged += DockChanged;
        Settings.PropertyChanged += Changed;
        RefreshGame();
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        timer.Tick += Tick;
        timer.Start();
        Measure();
    }

    private void Changed(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Settings.AutoGame)) RefreshGame();
        if (e.PropertyName == nameof(Settings.IsEnglish))
        {
            Rebuild();
            RefreshFields();
        }
        if (e.PropertyName == nameof(Settings.Page))
        {
            Notice = CanEdit ? "" : Text("Unavailable");
            if (Settings.Page is 8 or 13) Measure();
        }
    }

    private void DisplayChanged(object? sender, EventArgs e) => Application.Current?.Dispatcher.InvokeAsync(() =>
    {
        if (disposed) return;
        Screens = Displays.List();
        Displays.Apply(Mode.Effective(current), screensChanged: true);
        RefreshFields();
        ScheduleWallpaper();
    });

    private void Rebuild()
    {
        Profiles = Enumerable.Range(0, 4).Select(i => new ProfileChoice(StyleBook.PresetKey(i), Text("PPreset" + i)))
            .Concat(book.Profiles.Select(p => new ProfileChoice(p.Name, p.Name))).ToArray();
        Rules = book.Rules.Select(r => new RuleChoice(r, Path.GetFileName(r.Path) + "  →  " +
            Profiles.First(p => p.Key == r.Profile).Title)).ToArray();
        AutoLabel = automatic == null ? "" : Profiles.FirstOrDefault(p => p.Key == automatic)?.Title ?? "";
    }

    private void Change(Visuals next)
    {
        if (loading || !Editable || next == current || !next.Valid) return;
        bool repaint = next.Scene != current.Scene || next.Paused != current.Paused ||
            next.Speed != current.Speed || next.Wallpaper != current.Wallpaper;
        current = next;
        book = book with { Current = current };
        Displays.Apply(Mode.Effective(current));
        RefreshFields();
        if (repaint) ScheduleWallpaper();
        Save();
    }

    private async Task SetVisualAsync(Visuals visual)
    {
        var artwork = visual.Icons.Count == 0 ? [] : await Task.Run(() => IconArtwork.Decode(visual.Icons));
        if (disposed) return;
        current = visual;
        Dock.SetIcons(artwork);
        if (visual.Scene != 0) SelectedScene = visual.Scene;
        Displays.Apply(Mode.Effective(visual));
        RefreshFields();
        ScheduleWallpaper();
    }

    private void ScheduleWallpaper()
    {
        paintDelay?.Cancel();
        paintDelay?.Dispose();
        paintDelay = new();
        _ = PaintAsync(paintDelay.Token);
    }

    private async Task PaintAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(180, token);
            var ok = await paper.UpdateAsync(Mode.Effective(current));
            if (token.IsCancellationRequested) return;
            WallpaperFailed = !ok;
            WallpaperRunning = ok && current.Scene != 0;
        }
        catch (OperationCanceledException) { }
    }

    public async Task SetIconAsync(DockTile tile, string? path)
    {
        if (!Editable || tile.Item.App.Executable is not { } id) return;
        try
        {
            var icons = new Dictionary<string, string>(current.Icons);
            var hash = Visuals.IconKey(id);
            if (path == null) icons.Remove(hash);
            else icons[hash] = await Task.Run(() => IconArtwork.ConvertFile(path));
            var visual = current with { Icons = icons };
            if (!visual.Valid || !Editable) throw new InvalidDataException();
            var images = await Task.Run(() => IconArtwork.Decode(icons));
            Change(visual);
            Dock.SetIcons(images);
            Notice = Text("Saved");
        }
        catch (Exception) { Notice = Text("PIconFail"); }
    }

    [RelayCommand] private void Screen(string? id) => Place(Target with { Display = id ?? "" });
    [RelayCommand] private void ResetPosition()
    {
        Place(SelectedPart switch { 1 => new("", 50, 0), 2 => new("", 50, 35), 3 => new("", 100, 0), _ => new() });
    }
    [RelayCommand] private void StartScene()
    {
        if (current.Scene == SelectedScene && !current.Paused) ScheduleWallpaper();
        else Change(current with { Scene = SelectedScene, Paused = false });
    }
    [RelayCommand] private void PauseScene() => Change(current with { Paused = !current.Paused });
    [RelayCommand] private void StopScene() => Change(current with { Scene = 0, Paused = false });
    [RelayCommand] private void Navigate(string index) => Settings.Page = int.Parse(index);

    public StyleProfile Capture(string name) => new(name, Settings.IsDark ? "Dark" : "Light",
        Settings.Accent, Settings.Opacity, current, Dock.Options, Widgets.Capture());

    [RelayCommand]
    public async Task ApplyAsync(string key)
    {
        if (!Editable || book.Find(key) is not { } profile) return;
        if (!Settings.CanEdit || !Widgets.CanEdit || !Dock.CanEdit) { Notice = Text("Unavailable"); return; }
        var next = key == "@3" ? profile.Visual with { Scene = current.Scene, Wallpaper = current.Wallpaper } : profile.Visual;
        await SetVisualAsync(next);
        Settings.ApplyTheme(profile.Theme, profile.Accent, profile.Opacity, false);
        Dock.ApplyOptions(profile.Dock, false);
        Widgets.ApplyLayout(profile.Bar, false);
        book = book with { Current = current };
        Save();
        Notice = Text("PApplied") + " · " + Profiles.First(p => p.Key == key).Title;
    }

    [RelayCommand]
    private void Create()
    {
        if (!Editable) return;
        var name = CustomName.Trim();
        if (Add(Capture(name))) CustomName = "";
    }

    public bool Add(StyleProfile profile)
    {
        if (!Editable || !profile.Valid || book.Profiles.Length >= 32 ||
            Profiles.Any(p => string.Equals(p.Title, profile.Name, StringComparison.OrdinalIgnoreCase)))
        { Notice = Text("PNameError"); return false; }
        book = book with { Profiles = [.. book.Profiles, profile] };
        Rebuild();
        Save();
        Notice = Text("Saved");
        return true;
    }

    [RelayCommand] private void Delete(string key)
    {
        if (!Editable || key.StartsWith('@')) return;
        book = book.Remove(key);
        Rebuild();
        Save();
    }

    [RelayCommand] private async Task ExportAsync()
    {
        var file = new SaveFileDialog { Filter = Text("PJson"), FileName = "AetherStyle.json", DefaultExt = ".json" };
        if (file.ShowDialog() != true) return;
        try
        {
            var name = CustomName.Trim();
            await StyleStore.ExportAsync(file.FileName, Capture(StyleProfile.ValidName(name) ? name : "AetherStyle"));
            Notice = Text("PExported");
        }
        catch (Exception) { Notice = Text("Failed"); }
    }

    [RelayCommand] private async Task ImportAsync()
    {
        var file = new OpenFileDialog { Filter = Text("PJson") };
        if (file.ShowDialog() != true) return;
        try
        {
            var item = await Task.Run(() => StyleStore.ImportAsync(file.FileName));
            await Task.Run(() => IconArtwork.Decode(item.Visual.Icons));
            if (StyleProfile.ValidName(CustomName.Trim())) item = item with { Name = CustomName.Trim() };
            Add(item);
        }
        catch (Exception) { Notice = Text("PImportError"); }
    }

    [RelayCommand]
    private void Associate(string key)
    {
        var file = new OpenFileDialog { Filter = Text("ExeFilter") };
        if (file.ShowDialog() == true) AddRule(file.FileName, key);
    }

    public void AddRule(string path, string key)
    {
        if (!Editable) return;
        var other = book.Rules.Where(r => !DockLayout.Comparer.Equals(path, r.Path));
        var next = book with { Rules = [.. other, new AppRule(path, key)] };
        if (!next.Valid) { Notice = Text("PRuleError"); return; }
        book = next;
        Rebuild();
        Save();
    }

    [RelayCommand] private async Task UnlinkAsync(AppRule rule)
    {
        book = book with { Rules = book.Rules.Where(r => r != rule).ToArray() };
        Rebuild();
        Save();
        if (automatic != null) await ActivateAsync(null);
    }

    public async Task ActivateAsync(string? key)
    {
        if (automatic == key || disposed) return;
        var profile = key == null ? null : book.Find(key);
        if (profile != null)
        {
            priorBar ??= Widgets.Capture();
            automatic = key;
            var next = key == "@3" ? profile.Visual with { Scene = book.Current.Scene, Wallpaper = book.Current.Wallpaper } : profile.Visual;
            await SetVisualAsync(next);
            Settings.ApplyTheme(profile.Theme, profile.Accent, profile.Opacity, true);
            Dock.ApplyOptions(profile.Dock, true);
            Widgets.ApplyLayout(profile.Bar, true);
        }
        else
        {
            await SetVisualAsync(book.Current);
            Settings.EndPreview();
            Dock.ApplyOptions(null, true);
            if (priorBar != null) Widgets.ApplyLayout(priorBar, false, false);
            priorBar = null;
            automatic = null;
        }
        Rebuild();
        RefreshFields();
    }

    private async void Tick(object? sender, EventArgs e)
    {
        if (disposed || sampling) return;
        if (Settings.Page is 8 or 13 && Application.Current?.MainWindow?.WindowState != WindowState.Minimized) Measure();
        if (WallpaperRunning && !paper.Running) { WallpaperRunning = false; WallpaperFailed = true; }
        if (book.Rules.Length == 0) return;
        sampling = true;
        try
        {
            var snapshot = book;
            var match = await Task.Run(() => snapshot.Match(snapshot.Rules.Select(r => r.Path).Where(Running)));
            if (!disposed && snapshot == book) await ActivateAsync(match);
        }
        finally { sampling = false; }
    }

    private static bool Running(string path)
    {
        try
        {
            using var self = Process.GetCurrentProcess();
            var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path));
            try
            {
                foreach (var p in processes)
                {
                    try
                    {
                        if (p.SessionId == self.SessionId &&
                            DockLayout.Comparer.Equals(p.MainModule?.FileName, path)) return true;
                    }
                    catch (Exception) { }
                }
                return false;
            }
            finally { foreach (var p in processes) p.Dispose(); }
        }
        catch (Exception) { return false; }
    }

    private void Measure()
    {
        using var app = Process.GetCurrentProcess();
        long now = Environment.TickCount64, ticks = app.TotalProcessorTime.Ticks;
        if (elapsed > 0 && now > elapsed)
            Cpu = ((ticks - cpuTime) / 10000d / (now - elapsed) / Environment.ProcessorCount).ToString("P1");
        cpuTime = ticks;
        elapsed = now;
        Memory = (app.WorkingSet64 / 1048576d).ToString("N1") + " MiB";
        Uptime = (DateTime.Now - app.StartTime).ToString(@"hh\:mm\:ss");
    }

    private void Save()
    {
        delay?.Cancel();
        delay?.Dispose();
        delay = new();
        pending = PersistAsync(++revision, book, delay.Token);
    }

    private async Task PersistAsync(int version, StyleBook snapshot, CancellationToken token)
    {
        try
        {
            if (token.CanBeCanceled) await Task.Delay(280, token);
            await Task.Run(() => store.SaveAsync(snapshot), token);
            if (version == revision) Failed = false;
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (version == revision) Failed = true; }
    }

    public async Task FlushAsync()
    {
        await pending;
        if (Failed) await PersistAsync(++revision, book, CancellationToken.None);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        timer.Stop();
        dockKey?.Dispose();
        Dock.PropertyChanged -= DockChanged;
        Settings.PropertyChanged -= Changed;
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        paintDelay?.Cancel();
        paintDelay?.Dispose();
        delay?.Dispose();
        paper.Dispose();
    }
}
