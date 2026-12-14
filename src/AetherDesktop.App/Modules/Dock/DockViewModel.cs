using System.IO;
using System.Windows;
using AetherDesktop.Core.Launchpad;
using AetherDesktop.Windows.Search;
using AetherDesktop.Windows.Launchpad;
using System.Windows.Media;
using System.Windows.Threading;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Windows.Shell;
using AetherDesktop.Windows.WindowManagement;
using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;

namespace AetherDesktop.App.Modules.Dock;

public sealed partial class DockTile(DockItem item, ImageSource? icon, bool divider, string label) : ObservableObject
{
    [ObservableProperty] private DockItem item = item;
    [ObservableProperty] private bool attentionRequested;
    public ImageSource? Original { get; } = icon;
    [ObservableProperty] private ImageSource? iconImage = icon;
    public ImageSource? Icon => IconImage;
    partial void OnIconImageChanged(ImageSource? value) => OnPropertyChanged(nameof(Icon));
    public bool Divider { get; } = divider;
    public string Label { get; } = label;
}

public sealed partial class DockViewModel(IDesktopWindows desktop, IDockStore store, WindowEvents events,
    IconService icons, ILogger logger, IApplicationCatalog? catalog = null, LaunchpadIcons? launchIcons = null)
    : ObservableObject, IDisposable
{
    private readonly DispatcherTimer refresh = new(DispatcherPriority.Background);
    private DockLayout layout = new([]);
    private IReadOnlyList<RunningWindow> snapshot = [];
    private bool polling, loading, dirty, disposed;
    private Task writes = Task.CompletedTask;
    private int revision;
    private int renderRevision;
    [ObservableProperty] private IReadOnlyList<DockTile> tiles = [];
    public IReadOnlyList<DockTile> Pinned => Tiles.Where(t => t.Item.Pinned).ToArray();

    partial void OnTilesChanged(IReadOnlyList<DockTile> value) => OnPropertyChanged(nameof(Pinned));

    public Task<bool> ShiftAsync(DockTile tile, int offset)
    {
        var index = layout.Pins.ToList().FindIndex(p => DockLayout.Comparer.Equals(p, tile.Item.App.Executable));
        return index < 0 ? Task.FromResult(false) : MoveAsync(tile, index + offset + (offset > 0 ? 1 : 0));
    }

    [ObservableProperty] private bool canEdit;
    [ObservableProperty] private bool failed;
    [ObservableProperty] private bool recovered;
    [ObservableProperty] private bool visible = true;
    [ObservableProperty] private bool fullscreen;
    [ObservableProperty] private bool anyFullscreen;
    [ObservableProperty] private bool gaming;
    partial void OnGamingChanged(bool value)
    {
        OnPropertyChanged(nameof(Magnify));
        OnPropertyChanged(nameof(Previews));
        Schedule();
    }
    [ObservableProperty] private bool attentionSupported;
    private readonly HashSet<nint> requests = [];
    public event Action? SnapshotChanged;

    private DockOptions? transient;
    public DockOptions Options => transient ?? layout.Options;
    private IReadOnlyDictionary<string, ImageSource> replacements = new Dictionary<string, ImageSource>();
    public ImageSource? Replacement(string? key) => key == null || replacements.Count == 0 ? null :
        replacements.GetValueOrDefault(Core.Personalization.Visuals.IconKey(key));

    public void SetIcons(IReadOnlyDictionary<string, ImageSource> iconsByKey)
    {
        replacements = iconsByKey;
        foreach (var tile in Tiles)
            tile.IconImage = Replacement(tile.Item.App.Executable) ?? tile.Original;
    }

    public void ApplyOptions(DockOptions? options, bool temporary)
    {
        transient = temporary ? options : null;
        if (!temporary && options != null && CanEdit && layout.Options != options)
        {
            layout = new(layout.Pins, options);
            QueueSave();
        }
        foreach (var name in new[] { nameof(Magnify), nameof(Previews), nameof(AutoHide), nameof(HideFullscreen),
            nameof(Attention), nameof(PreviewDelay) }) OnPropertyChanged(name);
        Schedule();
    }

    public bool Magnify { get => !Gaming && Options.Magnify; set => ChangeOptions(layout.Options with { Magnify = value }); }
    public bool Previews { get => !Gaming && Options.Previews; set => ChangeOptions(layout.Options with { Previews = value }); }
    public bool AutoHide { get => Options.AutoHide; set => ChangeOptions(layout.Options with { AutoHide = value }); }
    public bool HideFullscreen { get => Options.HideFullscreen; set => ChangeOptions(layout.Options with { HideFullscreen = value }); }
    public bool Attention { get => Options.Attention; set => ChangeOptions(layout.Options with { Attention = value }); }
    public int PreviewDelay { get => Options.PreviewDelay; set => ChangeOptions(layout.Options with { PreviewDelay = Math.Clamp(value, 200, 1500) }); }

    private void ChangeOptions(DockOptions options, [System.Runtime.CompilerServices.CallerMemberName] string? property = null)
    {
        if (transient != null || disposed || !CanEdit || options == layout.Options) return;
        layout = new(layout.Pins, options);
        if (!Attention) { requests.Clear(); UpdateAttention(); }
        OnPropertyChanged(property);
        if (property == nameof(HideFullscreen) && !HideFullscreen) Schedule();
        QueueSave(property == nameof(PreviewDelay));
    }

    public void RequestAttention(nint handle)
    {
        if (disposed || !Visible || !Attention || handle == 0 || handle == DesktopState.Foreground) return;
        if (requests.Add(handle)) { UpdateAttention(); Schedule(); }
    }

    private void UpdateAttention()
    {
        foreach (var tile in Tiles)
            tile.AttentionRequested = tile.Item.Windows.Any(w => requests.Contains(w.Handle));
    }

    public async Task InitializeAsync()
    {
        var defaults = await Task.Run(desktop.Defaults);
        DockLoadResult result;
        try { result = await Task.Run(() => store.LoadAsync(defaults)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            result = new(defaults, LoadState.ReadOnly);
            logger.Warning("Dock unavailable {ErrorType}", ex.GetType().Name);
        }
        layout = result.Layout;
        if (layout.Pins.Any(CatalogApp.IsId) && catalog != null)
        {
            try { await Task.Run(() => catalog.LoadAsync(CancellationToken.None)); }
            catch (Exception ex) { logger.Warning("Catalog unavailable {Type}", ex.GetType().Name); }
        }
        CanEdit = result.State != LoadState.ReadOnly;
        Recovered = result.State is LoadState.Recovered or LoadState.Reset;
        if (CanEdit && result.State != LoadState.Loaded) QueueSave();
        events.Changed += Schedule;
        refresh.Tick += RefreshTick;
        polling = !events.Start();
        if (polling) logger.Warning("Dock event subscription incomplete");
        await RefreshAsync(true);
    }

    partial void OnVisibleChanged(bool value)
    {
        Schedule();
    }

    private void Schedule()
    {
        if (disposed) return;
        if (loading) { dirty = true; return; }
        if (refresh.IsEnabled && refresh.Interval.TotalMilliseconds < 1000) return;
        refresh.Interval = TimeSpan.FromMilliseconds(200);
        refresh.Start();
    }

    private async void RefreshTick(object? sender, EventArgs args) => await RefreshAsync();

    public async Task RefreshAsync(bool force = false)
    {
        if (disposed) return;
        if (loading) { dirty = true; return; }
        refresh.Stop();
        loading = true;
        try
        {
            Fullscreen = DesktopState.Fullscreen(out var any);
            AnyFullscreen = any;
            if (!force && (!Visible || Gaming && any || Fullscreen && HideFullscreen)) return;
            var latest = await Task.Run(desktop.Snapshot);
            if (disposed) return;
            requests.Remove(DesktopState.Foreground);
            requests.RemoveWhere(h => !latest.Any(w => w.Handle == h));
            UpdateAttention();
            if (force || !latest.SequenceEqual(snapshot))
            {
                snapshot = latest;
                await RenderAsync();
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            logger.Warning("Dock snapshot failed {ErrorType}", ex.GetType().Name);
        }
        finally
        {
            loading = false;
            if (!disposed && dirty) { dirty = false; Schedule(); }
            else if (!disposed && polling)
            {
                refresh.Interval = TimeSpan.FromSeconds(4);
                refresh.Start();
            }
        }
    }

    private async Task RenderAsync()
    {
        int version = ++renderRevision;
        var groups = layout.Compose(snapshot, id => catalog?.Lookup(id));
        // Keep controls, mouse capture and icon bindings when only window titles or counts changed.
        if (groups.Count == Tiles.Count && groups.Select((group, i) =>
                group.App == Tiles[i].Item.App && group.Pinned == Tiles[i].Item.Pinned).All(same => same))
        {
            for (int i = 0; i < groups.Count; i++)
                if (!groups[i].Windows.SequenceEqual(Tiles[i].Item.Windows)) Tiles[i].Item = groups[i];
            UpdateAttention();
            SnapshotChanged?.Invoke();
            return;
        }
        var missing = (string)Application.Current.FindResource("CatalogMissing");
        var result = await Task.Run(() => Task.WhenAll(groups.Select(async (item, index) =>
        {
            var path = item.App.Executable;
            if (path != null && CatalogApp.IsId(path))
            {
                var app = catalog?.Lookup(path);
                var art = app == null || launchIcons == null ? null : await launchIcons.GetAsync(app);
                return new DockTile(item, art, false, app?.Hit.Title ?? missing);
            }
            var icon = path != null && desktop.CanPin(path) ? icons.Get(path) : null;
            var name = icon != null ? icons.DisplayName(path!, item.App.Name) : item.App.Name;
            return new DockTile(item, icon, index > 0 && !item.Pinned && groups[index - 1].Pinned, name);
        })));
        if (disposed || version != renderRevision) return;
        Tiles = result;
        SetIcons(replacements);
        UpdateAttention();
        SnapshotChanged?.Invoke();
    }

    public string? ExistingPin(CatalogApp app) => layout.Pins.FirstOrDefault(pin =>
        pin == app.Id || DockLayout.Comparer.Equals(pin, app.Executable));

    public async Task<bool> TogglePinAsync(CatalogApp app)
    {
        if (!CanEdit || disposed || catalog?.Lookup(app.Id) == null) return false;
        var existing = ExistingPin(app);
        if (existing == null && layout.Pins.Count >= DockLayout.Limit) return false;
        if (!await ApplyAsync(existing == null ? layout.Place(app.Id, layout.Pins.Count)
                : layout.Remove(existing))) return false;
        await FlushAsync();
        return !Failed;
    }

    public async Task<bool> PinAsync(string path, int index = int.MaxValue)
    {
        if (!CanEdit || !await Task.Run(() => desktop.CanPin(path))) return false;
        if (index == int.MaxValue && layout.Pins.Contains(path, DockLayout.Comparer)) return true;
        if (layout.Pins.Count == DockLayout.Limit && !layout.Pins.Contains(path, DockLayout.Comparer)) return false;
        return await ApplyAsync(layout.Place(path, index));
    }

    public async Task<bool> MoveAsync(DockTile source, int slot)
    {
        if (!CanEdit || source.Item.App.Executable is not { } path) return false;
        int from = layout.Pins.ToList().FindIndex(p => DockLayout.Comparer.Equals(p, path));
        if (from < 0) return await PinAsync(path, slot);
        return await ApplyAsync(layout.Place(path, from < slot ? slot - 1 : slot));
    }

    public Task<bool> UnpinAsync(DockTile tile) =>
        CanEdit && tile.Item.App.Executable is { } path
            ? ApplyAsync(layout.Remove(path)) : Task.FromResult(false);

    private async Task<bool> ApplyAsync(DockLayout next)
    {
        if (disposed) return false;
        if (layout.Pins.SequenceEqual(next.Pins, DockLayout.Comparer)) return true;
        layout = next;
        Recovered = false;
        QueueSave();
        await RenderAsync();
        return true;
    }

    private CancellationTokenSource? delay;
    private void QueueSave(bool defer = false)
    {
        delay?.Cancel();
        delay?.Dispose();
        delay = defer ? new CancellationTokenSource() : null;
        writes = WriteAsync(writes, layout, ++revision, delay?.Token ?? CancellationToken.None);
    }

    private async Task WriteAsync(Task previous, DockLayout next, int version, CancellationToken debounce)
    {
        await previous;
        if (version != revision) return;
        if (debounce.CanBeCanceled)
        {
            try { await Task.Delay(250, debounce); }
            catch (OperationCanceledException) when (debounce.IsCancellationRequested) { return; }
        }
        try
        {
            await Task.Run(() => store.SaveAsync(next));
            if (version == revision) Failed = false;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            logger.Warning("Dock save failed {ErrorType}", error.GetType().Name);
            if (version == revision) Failed = true;
        }
    }

    public async Task FlushAsync()
    {
        await writes;
        if (Failed) { QueueSave(); await writes; }
    }

    public async Task<bool> LaunchAsync(DockTile tile)
    {
        if (tile.Item.App.Executable is not { } path) return false;
        bool success;
        if (CatalogApp.IsId(path))
        {
            if (catalog?.Lookup(path) is not { } app) return false;
            try { success = await Task.Run(() => SearchActions.Open(app.Hit, false, false)); }
            catch (Exception ex)
            {
                logger.Warning("Catalog launch failed {Type}", ex.GetType().Name);
                return false;
            }
        }
        else success = await Task.Run(() => desktop.Launch(path));
        Schedule();
        return success;
    }

    public bool Activate(RunningWindow window, bool toggle)
    {
        bool success = desktop.Activate(window, toggle);
        Schedule();
        return success;
    }

    public void Dispose()
    {
        disposed = true;
        SnapshotChanged = null;
        requests.Clear();
        delay?.Dispose();
        refresh.Stop();
        refresh.Tick -= RefreshTick;
        events.Changed -= Schedule;
        events.Dispose();
    }
}
