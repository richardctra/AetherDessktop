using System.ComponentModel;
using System.Windows;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.Core.Search;
using AetherDesktop.Infrastructure.Search;
using AetherDesktop.Windows.Search;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherDesktop.App.Modules.Search;

public sealed record SearchRow(SearchHit Hit, string Title, string Caption, string Group, string Glyph, string Action);

public sealed partial class SearchViewModel : ObservableObject, IDisposable
{
    private readonly SearchStore store;
    private readonly SettingsViewModel settings;
    private readonly SettingsProvider pages = new();
    private readonly SearchEngine engine;
    private SearchOptions options = SearchOptions.Default;
    private SearchHistory recent = SearchHistory.Empty;
    private SearchHotkey? hotkey;
    private CancellationTokenSource? search;
    private Task pending = Task.CompletedTask;
    private bool ready;
    public event Action? ToggleRequested;

    [ObservableProperty] private string query = "";
    [ObservableProperty] private string shortcutText = "";
    [ObservableProperty] private bool conflict;
    [ObservableProperty] private bool remember;
    [ObservableProperty] private bool canEdit = true;
    [ObservableProperty] private bool failed;
    [ObservableProperty] private bool cleared;
    [ObservableProperty] private bool busy;
    [ObservableProperty] private string status = "";
    [ObservableProperty] private string heading = "";
    [ObservableProperty] private SearchRow[] results = [];
    [ObservableProperty] private SearchRow? selected;

    public SearchViewModel(SettingsViewModel settings, SearchStore store, ApplicationCatalog catalog, FileSearch files)
    {
        this.settings = settings;
        this.store = store;
        engine = new([catalog, files, pages, new CommandProvider()]);
    }

    private static string Text(string name) => (string)Application.Current.FindResource(name);

    public async Task InitializeAsync()
    {
        try { (options, recent) = await Task.Run(() => store.LoadAsync()); }
        catch (Exception) { CanEdit = false; }
        Remember = options.Remember;
        settings.PropertyChanged += LanguageChanged;
        pages.Localize();
        ready = true;
        Reset();
    }

    public void Attach(nint handle)
    {
        hotkey = new(handle);
        hotkey.Invoked += Toggle;
        Conflict = !hotkey.TrySet(options.Shortcut);
        RefreshShortcut();
    }

    private void Toggle() => ToggleRequested?.Invoke();

    private void LanguageChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(settings.IsEnglish)) return;
        pages.Localize();
        RefreshShortcut();
        Reset();
    }

    private void RefreshShortcut() => ShortcutText = hotkey?.Active is { } active
        ? active.ToString().Replace("Space", settings.IsEnglish ? "Space" : "Espaço") : Text("SearchOff");

    public void SetKey(Shortcut candidate)
    {
        if (!CanEdit) return;
        Conflict = hotkey == null || !hotkey.TrySet(candidate);
        if (Conflict) return;
        options = options with { Shortcut = candidate };
        RefreshShortcut();
        Save();
    }

    partial void OnRememberChanged(bool value)
    {
        if (!ready) return;
        options = options with { Remember = value };
        if (!value) recent = SearchHistory.Empty;
        Cleared = false;
        Reset();
        Save();
    }

    [RelayCommand]
    private async Task ClearAsync()
    {
        recent = SearchHistory.Empty;
        Reset();
        Save();
        await pending;
        Cleared = !Failed;
    }

    private void Save()
    {
        if (!CanEdit) return;
        pending = WriteAsync(pending, options, recent);
    }

    private async Task WriteAsync(Task previous, SearchOptions state, SearchHistory data)
    {
        await previous;
        try
        {
            await Task.Run(() => store.SaveAsync(state, data));
            Failed = false;
        }
        catch (Exception) { Failed = true; }
    }

    public async Task FlushAsync()
    {
        await pending;
        if (Failed) { Save(); await pending; }
    }

    public void Reset()
    {
        if (Query.Length == 0) Begin("");
        else Query = "";
    }

    partial void OnQueryChanged(string value) => Begin(value);

    private void Begin(string value)
    {
        search?.Cancel();
        search?.Dispose();
        search = new();
        Selected = null;
        Status = "";
        Busy = false;
        if (string.IsNullOrWhiteSpace(value))
        {
            var history = recent.Queries.Length > 0;
            Heading = Text(history ? "SearchRecent" : "SearchSuggestions");
            string[] examples = [Text("SearchDemoConfig"), Text("SearchDemoFolder"),
                Text("SearchDemoCalc"), Text("SearchDemoWeb")];
            Results = history
                ? recent.Queries.Select(q => Row(new(ResultKind.Recent, q, q))).ToArray()
                : [Example(examples[0], "KindSetting", "\uE713"), Example(examples[1], "KindFolder", "\uE8B7"),
                   Example(examples[2], "KindCalculation", "\uE8EF"), Example(examples[3], "KindWeb", "\uE774")];
            Selected = Results.FirstOrDefault();
            return;
        }
        Results = [];
        Busy = true;
        Heading = Text("SearchBusy");
        _ = RunAsync(value, search.Token);
    }

    private async Task RunAsync(string value, CancellationToken token)
    {
        try
        {
            await Task.Delay(180, token);
            var hits = await engine.FindAsync(SearchQuery.Parse(value, settings.IsEnglish), recent.Usage, token);
            if (token.IsCancellationRequested) return;
            Results = hits.Select(Row).ToArray();
            Selected = Results.FirstOrDefault();
            Heading = Text(Results.Length > 0 ? "SearchMatches" : "SearchEmpty");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) Heading = Text("SearchFailed");
        }
        finally { if (!token.IsCancellationRequested) Busy = false; }
    }

    private static SearchRow Example(string query, string group, string glyph) =>
        new(new(ResultKind.Recent, query, query), query, Text(group), Text(group), glyph, Text("SearchTry"));

    private static SearchRow Row(SearchHit hit)
    {
        var group = Text("Kind" + hit.Kind);
        var glyph = hit.Kind switch
        {
            ResultKind.App => "\uE71D", ResultKind.File => "\uE8A5", ResultKind.Folder => "\uE8B7",
            ResultKind.Setting => "\uE713", ResultKind.Web => "\uE774", ResultKind.Recent => "\uE81C",
            ResultKind.Calculation => "\uE8EF", _ => "\uE7E8"
        };
        var action = hit.Kind switch
        {
            ResultKind.Calculation => Text("SearchCopy"),
            ResultKind.Recent => Text("SearchOpen"),
            ResultKind.Web or ResultKind.Shutdown or ResultKind.Restart or ResultKind.Sleep => group,
            _ => SearchActions.RevealOnly(hit) ? Text("SearchReveal") : Text("SearchRun")
        };
        var title = hit.Kind is ResultKind.Shutdown or ResultKind.Restart or ResultKind.Sleep ? group : hit.Title;
        return new(hit, title, hit.Detail.Length > 0 ? hit.Detail : group, group, glyph, action);
    }

    public void Record(string raw, SearchHit hit)
    {
        if (!Remember || !CanEdit || raw.Length == 0) return;
        var updated = recent.Record(raw, hit);
        if (updated == recent) return;
        recent = updated;
        Cleared = false;
        Save();
    }

    public void Dispose()
    {
        settings.PropertyChanged -= LanguageChanged;
        hotkey?.Dispose();
        search?.Cancel();
        search?.Dispose();
        search = null;
    }
}
