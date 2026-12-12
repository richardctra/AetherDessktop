using System.IO;
using System.Windows.Media;
using System.Windows.Threading;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Windows.Shell;
using AetherDesktop.Windows.WindowManagement;
using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;

namespace AetherDesktop.App.Modules.Dock;

public sealed record DockTile(DockItem Item, ImageSource? Icon, bool Divider, string Label);

public sealed partial class DockViewModel(IDesktopWindows desktop, IDockStore store, WindowEvents events,
    IconService icons, ILogger logger) : ObservableObject, IDisposable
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
        if (!value) refresh.Stop();
        else Schedule();
    }

    private void Schedule()
    {
        if (disposed || !Visible) return;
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
            var latest = await Task.Run(desktop.Snapshot);
            if (disposed) return;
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
            else if (!disposed && Visible && polling)
            {
                refresh.Interval = TimeSpan.FromSeconds(4);
                refresh.Start();
            }
        }
    }

    private async Task RenderAsync()
    {
        int version = ++renderRevision;
        var groups = layout.Compose(snapshot);
        var result = await Task.Run(() => groups.Select((item, index) =>
        {
            var path = item.App.Executable;
            var icon = path != null && desktop.CanPin(path) ? icons.Get(path) : null;
            var name = icon != null ? icons.DisplayName(path!, item.App.Name) : item.App.Name;
            return new DockTile(item, icon, index > 0 && !item.Pinned && groups[index - 1].Pinned, name);
        }).ToArray());
        if (!disposed && version == renderRevision) Tiles = result;
    }

    public async Task<bool> PinAsync(string path, int index = int.MaxValue)
    {
        if (!CanEdit || !await Task.Run(() => desktop.CanPin(path))) return false;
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

    private void QueueSave() => writes = WriteAsync(writes, layout, ++revision);

    private async Task WriteAsync(Task previous, DockLayout next, int version)
    {
        await previous;
        if (version != revision) return;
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
        bool success = await Task.Run(() => desktop.Launch(path));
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
        refresh.Stop();
        refresh.Tick -= RefreshTick;
        events.Changed -= Schedule;
        events.Dispose();
    }
}
