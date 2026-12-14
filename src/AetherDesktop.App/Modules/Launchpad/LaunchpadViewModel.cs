using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media;
using AetherDesktop.App.Modules.Dock;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Launchpad;
using AetherDesktop.Core.Search;
using AetherDesktop.Infrastructure.Launchpad;
using AetherDesktop.Windows.Launchpad;
using AetherDesktop.Windows.Search;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherDesktop.App.Modules.Launchpad;

public sealed partial class LaunchTile(string id, string title, CatalogApp? app, bool pinned) : ObservableObject
{
    public string Id { get; } = id;
    public string Title { get; } = title;
    public string Initial => System.Globalization.StringInfo.GetNextTextElement(Title);
    public CatalogApp? App { get; } = app;
    public bool Folder => App == null;
    public LaunchTile[] Preview { get; init; } = [];
    [ObservableProperty] private ImageSource? icon;
    [ObservableProperty] private bool pinned = pinned;
    [ObservableProperty] private bool current;
}

public sealed partial class LaunchpadViewModel(IApplicationCatalog catalog, LaunchpadIcons icons,
    DockViewModel dock, LaunchpadStore store, SettingsViewModel settings) : ObservableObject, IDisposable
{
    private LaunchpadLayout layout = LaunchpadLayout.Default;
    private Dictionary<string, LaunchTile> tiles = [];
    private LaunchTile[] view = [];
    private string? folder;
    private int capacity = 24, index, revision;
    private Task pending = Task.CompletedTask;
    private SearchHotkey? hotkey;
    private CancellationTokenSource? session, artwork;
    private bool disposed;
    private static string Text(string key) => (string)Application.Current.FindResource(key);

    [ObservableProperty] private string query = "";
    [ObservableProperty] private string heading = "";
    [ObservableProperty] private string message = "";
    [ObservableProperty] private string hotkeyText = "";
    [ObservableProperty] private bool conflict;
    [ObservableProperty] private bool canEdit = true;
    [ObservableProperty] private bool recovered;
    [ObservableProperty] private bool failed;
    [ObservableProperty] private bool loading;
    [ObservableProperty] private bool empty;
    [ObservableProperty] private bool inside;
    [ObservableProperty] private int columns = 6;
    [ObservableProperty] private int rows = 4;
    [ObservableProperty] private LaunchTile[] pageItems = [];
    [ObservableProperty] private int page;
    [ObservableProperty] private int pageCount;
    [ObservableProperty] private bool hasPrevious;
    [ObservableProperty] private bool hasNext;
    [ObservableProperty] private string countLabel = "";
    [ObservableProperty] private string pageLabel = "";
    public bool CanArrange => CanEdit && string.IsNullOrWhiteSpace(Query);
    public bool CanPin => dock.CanEdit;
    public LaunchTile? Current => view.ElementAtOrDefault(index);
    public IEnumerable<LaunchItem> Folders => layout.Items.Where(i => i.IsFolder() && i.Children.Any(tiles.ContainsKey));
    public event Action? ToggleRequested;
    public Task ArtworkReady { get; private set; } = Task.CompletedTask;

    public async Task InitializeAsync()
    {
        try
        {
            var result = await Task.Run(() => store.LoadAsync());
            layout = result.Layout;
            CanEdit = result.State != LoadState.ReadOnly;
            Recovered = result.State is LoadState.Recovered or LoadState.Reset;
            if (result.State is LoadState.Recovered or LoadState.Reset) Save();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { CanEdit = false; }
        settings.PropertyChanged += SettingsChanged;
    }

    public void Attach(nint handle)
    {
        hotkey = new(handle, HotkeyTarget.Launchpad);
        hotkey.Invoked += Toggle;
        Conflict = !hotkey.TrySet(layout.Shortcut);
        UpdateKeyText();
    }

    [RelayCommand] private void Toggle() => ToggleRequested?.Invoke();
    [RelayCommand] private void ResetShortcut() => SetKey(LaunchpadLayout.Default.Shortcut);

    public void SetKey(Shortcut key)
    {
        if (!CanEdit) return;
        Conflict = hotkey?.TrySet(key) != true;
        if (Conflict) return;
        layout = layout with { Shortcut = key };
        UpdateKeyText();
        Save();
    }

    private void UpdateKeyText() => HotkeyText = hotkey?.Active?.ToString()
        .Replace("Space", settings.IsEnglish ? "Space" : "Espaço") ?? Text("SearchOff");

    private void SettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(settings.IsEnglish)) return;
        UpdateKeyText();
        if (session != null) Refresh();
    }

    public void Resize(double width, double height)
    {
        var cols = Math.Clamp((int)(width / 145), 3, 8);
        var lines = Math.Clamp((int)(height / 124), 2, 5);
        if (cols == Columns && lines == Rows) return;
        Columns = cols;
        Rows = lines;
        capacity = cols * lines;
        if (session != null) ShowPage();
    }

    public async Task OpenAsync()
    {
        Close();
        session = new();
        var token = session.Token;
        Loading = true;
        Empty = false;
        Message = "";
        Heading = Text("LPAll");
        try
        {
            var loaded = await Task.Run(() => catalog.LoadAsync(token), token);
            if (token.IsCancellationRequested) return;
            tiles = loaded.Values.ToDictionary(a => a.Id,
                a => new LaunchTile(a.Id, a.Hit.Title, a, dock.ExistingPin(a) != null));
            var updated = layout.Include(tiles.Values.OrderBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
                .Select(t => t.Id));
            if (updated != layout && !updated.Valid()) throw new InvalidDataException();
            var changed = updated != layout;
            layout = updated;
            if (changed && CanEdit && loaded.Count != 0) Save();
            Refresh();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception) { if (!token.IsCancellationRequested) Message = Text("LPError"); }
        finally { if (!token.IsCancellationRequested) Loading = false; }
    }

    public void Close()
    {
        Cancel(ref artwork);
        Cancel(ref session);
        folder = null;
        Query = "";
        Inside = Loading = false;
        PageItems = view = [];
        tiles.Clear();
        index = 0;
        HasNext = HasPrevious = false;
        CountLabel = PageLabel = "";
    }

    private static void Cancel(ref CancellationTokenSource? task)
    {
        task?.Cancel();
        task?.Dispose();
        task = null;
    }

    partial void OnQueryChanged(string value)
    {
        if (session == null) return;
        Message = "";
        folder = null;
        Refresh();
    }

    private void Refresh(string? select = null)
    {
        var parent = layout.Items.FirstOrDefault(i => i.Id == folder);
        if (parent == null) folder = null;
        Inside = parent != null;
        var searching = !string.IsNullOrWhiteSpace(Query);
        Heading = parent?.Name ?? Text(searching ? "LPSearch" : "LPAll");
        if (searching)
        {
            var search = new SearchQuery(Query, Query.Trim(), ResultKind.App, settings.IsEnglish);
            view = tiles.Values.Select(t => (Tile: t, Score: search.Match(t.Title)))
                .Where(t => t.Score != 0).OrderByDescending(t => t.Score)
                .ThenBy(t => t.Tile.Title, StringComparer.CurrentCultureIgnoreCase).Select(t => t.Tile).ToArray();
        }
        else if (parent != null) view = parent.Children.Where(tiles.ContainsKey).Select(id => tiles[id]).ToArray();
        else
        {
            List<LaunchTile> list = [];
            foreach (var item in layout.Items)
            {
                if (tiles.TryGetValue(item.Id, out var tile)) list.Add(tile);
                else if (item.IsFolder())
                {
                    var preview = item.Children.Where(tiles.ContainsKey).Take(4).Select(id => tiles[id]).ToArray();
                    if (preview.Length > 0) list.Add(new(item.Id, item.Name, null, false) { Preview = preview });
                }
            }
            view = list.ToArray();
        }
        index = Math.Max(0, Array.FindIndex(view, t => t.Id == select));
        CountLabel = $"{tiles.Count} {Text("LPApps")}";
        Empty = view.Length == 0;
        ShowPage();
    }

    private void ShowPage()
    {
        index = Math.Clamp(index, 0, Math.Max(0, view.Length - 1));
        PageCount = Math.Max(1, (view.Length + capacity - 1) / capacity);
        Page = index / capacity;
        HasPrevious = Page > 0;
        HasNext = Page + 1 < PageCount;
        PageLabel = $"{Text("LPPage")}  {Page + 1}  /  {PageCount}";
        foreach (var old in PageItems) old.Current = false;
        PageItems = view.Skip(Page * capacity).Take(capacity).ToArray();
        if (Current != null) Current.Current = true;
        Cancel(ref artwork);
        artwork = new();
        ArtworkReady = LoadArtAsync(PageItems.SelectMany(t => t.Folder ? t.Preview : [t])
            .Where(t => t.Icon == null).ToArray(), artwork.Token);
    }

    private async Task LoadArtAsync(LaunchTile[] list, CancellationToken token)
    {
        foreach (var batch in list.Chunk(4))
        {
            if (token.IsCancellationRequested) return;
            await Task.WhenAll(batch.Select(async tile =>
            {
                try
                {
                    var image = dock.Replacement(tile.Id) ?? dock.Replacement(tile.App!.Executable)
                        ?? await Task.Run(() => icons.GetAsync(tile.App!, token), token);
                    if (!token.IsCancellationRequested) tile.Icon = image;
                }
                catch (Exception) { /* Retain the name and initial if the Shell cannot supply an icon. */ }
            }));
        }
    }

    public void Turn(int delta)
    {
        int target = Page + delta;
        if (target < 0 || target >= PageCount) return;
        index = target * capacity;
        ShowPage();
    }

    public void Select(LaunchTile tile)
    {
        var next = Array.IndexOf(view, tile);
        if (next < 0 || index == next) return;
        if (Current != null) Current.Current = false;
        index = next;
        tile.Current = true;
    }

    public void Navigate(int delta, bool move)
    {
        var next = index + delta;
        if (next < 0 || next >= view.Length || Current == null) return;
        if (move) Reorder(Current.Id, view[next].Id, delta > 0);
        else if (next / capacity == Page) Select(view[next]);
        else { index = next; ShowPage(); }
    }

    public void Enter(LaunchTile tile)
    {
        if (!tile.Folder) return;
        folder = tile.Id;
        Message = "";
        Refresh();
    }

    public void Back()
    {
        var id = folder;
        folder = null;
        Refresh(id);
    }

    public void Reorder(string id, string target, bool after) => Apply(layout.Move(id, target, after, folder), id);
    public void Group(string id, string target, string? name = null)
    {
        if (Inside) return;
        var next = layout.Group(id, target, name ?? Text("LPFolder"));
        Apply(next, next.Items.FirstOrDefault(t => t.Children.Contains(id))?.Id);
    }
    public void Rename(string id, string name) => Apply(layout.Rename(id, name), id);
    public void Extract(string id)
    {
        if (folder == null) return;
        var old = folder;
        folder = null;
        Apply(layout.Extract(old, id), id);
    }
    public void Dissolve(string id) => Apply(layout.Extract(id), null);

    private void Apply(LaunchpadLayout updated, string? select)
    {
        if (!CanArrange || updated == layout || !updated.Valid()) return;
        layout = updated;
        Message = "";
        Recovered = false;
        Refresh(select);
        Save();
    }

    public async Task PinAsync(LaunchTile tile)
    {
        if (tile.App == null) return;
        var success = await dock.TogglePinAsync(tile.App);
        tile.Pinned = dock.ExistingPin(tile.App) != null;
        Message = Text(!success ? "LPPinFail" : tile.Pinned ? "LPPinned" : "LPRemoved");
    }

    public async Task<bool> StartAsync(LaunchTile tile)
    {
        if (tile.App == null || catalog.Lookup(tile.Id) is not { } app) return false;
        try { if (await Task.Run(() => SearchActions.Open(app.Hit, false, false))) return true; }
        catch (Exception) { }
        Message = Text("LaunchFailure");
        return false;
    }

    private void Save() => pending = PersistAsync(pending, layout, ++revision);

    private async Task PersistAsync(Task previous, LaunchpadLayout snapshot, int version)
    {
        await previous;
        if (revision != version) return;
        try { await Task.Run(() => store.SaveAsync(snapshot)); Failed = false; }
        catch (Exception) { Failed = true; }
    }

    public async Task FlushAsync()
    {
        await pending;
        if (Failed) { Save(); await pending; }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Close();
        settings.PropertyChanged -= SettingsChanged;
        hotkey?.Dispose();
    }
}
