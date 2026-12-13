using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Launchpad;
using AetherDesktop.Core.Models;
using AetherDesktop.Core.Search;
using AetherDesktop.Infrastructure.Configuration;
using AetherDesktop.Infrastructure.Launchpad;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class LaunchpadTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static CatalogApp App(string id) => new(new(ResultKind.App, id, @"shell:AppsFolder\" + id));
    private static readonly string A = App("Alpha").Id, B = App("Beta").Id, C = App("Gamma").Id;
    private static LaunchpadLayout Start => LaunchpadLayout.Default.Include([A, B, C]);

    [Fact]
    public void ReorderingMergingAndDissolvingPreserveEveryApp()
    {
        var moved = Start.Move(A, C, true);
        Assert.Equal([B, C, A], moved.Items.Select(x => x.Id));
        var grouped = moved.Group(A, B, "Office");
        var folder = grouped.Items[0].Id;
        Assert.Equal([B, A], grouped.Items[0].Children);
        grouped = grouped.Group(C, folder, "ignored").Rename(folder, "Tools");
        Assert.Equal("Tools", Assert.Single(grouped.Items).Name);
        var ordered = grouped.Move(C, B, false, folder);
        var extracted = ordered.Extract(folder, A);
        Assert.Equal([C, B], extracted.Items[0].Children);
        Assert.Equal(A, extracted.Items[1].Id);
        Assert.Equal([C, B, A], extracted.Extract(folder).Items.Select(x => x.Id));
        Assert.True(extracted.Valid());
    }

    [Fact]
    public void CatalogRefreshPreservesUnavailableAppsAndDoesNotDuplicateChildren()
    {
        var grouped = Start.Group(B, A, "Tools");
        var next = grouped.Include([B, C, A, App("New").Id, A]);
        Assert.Equal(3, next.Items.Length);
        Assert.Equal([A, B], next.Items[0].Children);
        Assert.Same(next, next.Include([B]));
        Assert.Equal(App("Alpha").Id, App("ALPHA").Id);
    }

    [Fact]
    public void CannotNestFoldersOrInjectLaunchTargets()
    {
        var folder = Start.Group(A, A, "One");
        var key = folder.Items[0].Id;
        Assert.Same(folder, folder.Group(key, B, "Bad"));
        Assert.Same(folder, folder.Rename(key, "  "));
        Assert.Same(folder, folder.Rename(key, new string('a', 37)));
        Assert.Equal(A, folder.Extract(key, A).Items.First().Id);
        Assert.False((Start with { Items = [LaunchItem.Single("cmd /c type")] }).Valid());
        Assert.False((Start with { Items = [LaunchItem.Single(A), LaunchItem.Single(A)] }).Valid());
        Assert.False((folder with { Items = [folder.Items[0], LaunchItem.Single(A)] }).Valid());
        Assert.Throws<InvalidDataException>(() => new DockLayout([@"shell:AppsFolder\anything"]));
    }

    [Fact]
    public void MatchesCatalogPinWithWindowAndKeepsLaunchIdentity()
    {
        var app = App("Package!App");
        var window = new RunningWindow(1, 1, "Open", new("aumid:Package!App", "Package", null));
        var layout = new DockLayout([app.Id]);
        var result = Assert.Single(layout.Compose([window], _ => app));
        Assert.True(result.Running);
        Assert.Equal(app.Id, result.App.Executable);
        Assert.Equal("Package!App", result.App.Name);
        Assert.Empty(layout.Remove(app.Id).Pins);
    }

    [Fact]
    public void RecognizesDesktopTargetWhenShellIdDiffers()
    {
        const string path = @"C:\Windows\System32\notepad.exe";
        var app = App("Editor") with { Executable = path };
        var window = new RunningWindow(21, 1, "Doc", AppIdentity.Desktop(path));
        var result = Assert.Single(new DockLayout([app.Id]).Compose([window], _ => app));
        Assert.True(result.Running && result.Pinned);
        Assert.Equal(app.Id, result.App.Executable);
    }

    [Fact]
    public void LaunchpadAndSearchHaveDistinctDefaults()
    {
        Assert.True(LaunchpadLayout.Default.Shortcut.IsLaunchpadKey());
        Assert.False(LaunchpadLayout.Default.Shortcut.IsValid());
        Assert.False(Shortcut.Default.IsLaunchpadKey());
        Assert.False(new Shortcut(1, 9).IsLaunchpadKey());
        Assert.True(new Shortcut(6, 76).IsLaunchpadKey());
    }

    [Fact]
    public async Task UsesDockSchemaThreeOnlyForCatalogEntries()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var store = new JsonDockStore(root.FullName);
            await store.LoadAsync(new([]), Token);
            var file = Path.Combine(root.FullName, "config", "dock.json");
            await store.SaveAsync(new([A]), Token);
            Assert.Contains("\"schemaVersion\": 3", await File.ReadAllTextAsync(file, Token));
            var loaded = await store.LoadAsync(new([]), Token);
            Assert.Equal(A, Assert.Single(loaded.Layout.Pins));
            await store.SaveAsync(loaded.Layout.Remove(A), Token);
            Assert.Contains("\"schemaVersion\": 2", await File.ReadAllTextAsync(file, Token));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task RestoresLastValidLayoutAndProtectsFutureSchema()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var store = new LaunchpadStore(root.FullName);
            Assert.Equal(LoadState.New, (await store.LoadAsync(Token)).State);
            var grouped = Start.Group(C, A, "Música") with { Shortcut = new(6, 76) };
            await store.SaveAsync(grouped, Token);
            await store.SaveAsync(Start, Token);
            var file = Path.Combine(root.FullName, "config", "launchpad.json");
            await File.WriteAllTextAsync(file, "{", Token);
            var restored = await store.LoadAsync(Token);
            Assert.Equal(LoadState.Recovered, restored.State);
            Assert.Equal("Música", restored.Layout.Items[0].Name);
            Assert.Equal(grouped.Shortcut, restored.Layout.Shortcut);
            Assert.Equal([A, C], restored.Layout.Items[0].Children);
            await File.WriteAllTextAsync(file, """{"schemaVersion":99}""", Token);
            Assert.Equal(LoadState.ReadOnly, (await store.LoadAsync(Token)).State);
            await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveAsync(Start, Token));
        }
        finally { root.Delete(true); }
    }
}
