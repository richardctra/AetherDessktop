using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Infrastructure.Configuration;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class DockTests : IDisposable
{
    private const string Editor = @"C:\Apps\Editor.exe";
    private const string Paint = @"C:\Apps\Paint.exe";
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private readonly string root = Directory.CreateTempSubdirectory("Dock-").FullName;
    private string FilePath => Path.Combine(root, "config", "dock.json");

    public void Dispose() => Directory.Delete(root, true);

    [Fact]
    public void GroupsByPathAndKeepsPinOrder()
    {
        var layout = new DockLayout([Paint, Editor]);
        var result = layout.Compose([
            new(1, 10, "other", AppIdentity.Desktop(@"D:\Tools\Editor.exe")),
            new(2, 20, "one", AppIdentity.Desktop(Editor)),
            new(3, 21, "two", AppIdentity.Desktop(Editor.ToUpperInvariant())),
            new(3, 21, "duplicate", AppIdentity.Desktop(Editor))]);
        Assert.Equal(3, result.Count);
        Assert.False(result[0].Running);
        Assert.True(result[1].Multiple);
        Assert.Equal(2, result[1].Windows.Count);
        Assert.False(result[2].Pinned);
        Assert.Equal("other", result[2].Windows.Single().Title);
    }

    [Fact]
    public void DistinguishesAppIdsWithSameName()
    {
        var items = new DockLayout([]).Compose([
            new(1, 10, "a", new("aumid:one", "Host", null)),
            new(2, 11, "b", new("aumid:two", "Host", null)),
            new(3, 12, "c", new("aumid:one", "Host", null))]);
        Assert.Equal(2, items.Count);
        Assert.True(items[0].Multiple);
    }

    [Theory]
    [InlineData("relative.exe")]
    [InlineData(@"\\server\share\tool.exe")]
    [InlineData(@"C:\tool.exe --arguments")]
    [InlineData(@"C:\tool.lnk")]
    [InlineData(@"C:\..\tmp\tool.exe")]
    [InlineData(@"C:\tool.exe:stream.exe")]
    [InlineData(@"C:\dir\.exe")]
    [InlineData("")]
    public void RejectsUnsupportedTargets(string path) =>
        Assert.Throws<InvalidDataException>(() => new DockLayout([path]));

    [Fact]
    public void RejectsDuplicateAndExcessPins()
    {
        Assert.Throws<InvalidDataException>(() => new DockLayout([Editor, Editor.ToLowerInvariant()]));
        Assert.Throws<InvalidDataException>(() =>
            new DockLayout(Enumerable.Range(0, DockLayout.Limit + 1).Select(i => $@"C:\{i}.exe")));
    }

    [Fact]
    public async Task MovesPinsWithoutDuplicationAndPersistsEmptyLayout()
    {
        var store = new JsonDockStore(root);
        var layout = (await store.LoadAsync(new DockLayout([Editor]), Token)).Layout;
        layout = layout.Place(Paint, 0).Place(Editor, 0);
        Assert.Equal([Editor, Paint], layout.Pins);
        await store.SaveAsync(layout, Token);
        Assert.Equal(layout.Pins, (await new JsonDockStore(root).LoadAsync(new([]), Token)).Layout.Pins);
        await store.SaveAsync(layout.Remove(Paint).Remove(Editor), Token);
        Assert.Empty((await store.LoadAsync(layout, Token)).Layout.Pins);
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public async Task MigratesArrayAndRecoversBackup()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        await File.WriteAllTextAsync(FilePath, """["C:\\Apps\\Editor.exe"]""", Token);
        var store = new JsonDockStore(root);
        var first = await store.LoadAsync(new([]), Token);
        Assert.Equal(LoadState.Migrated, first.State);
        await store.SaveAsync(first.Layout, Token);
        await store.SaveAsync(first.Layout.Place(Paint, 1), Token);
        await File.WriteAllTextAsync(FilePath, "{", Token);
        var restored = await store.LoadAsync(new([]), Token);
        Assert.Equal(LoadState.Recovered, restored.State);
        Assert.Equal([Editor], restored.Layout.Pins);
        Assert.True(File.Exists(FilePath + ".corrupt"));
        await store.SaveAsync(restored.Layout, Token);
        Assert.Equal(LoadState.Loaded, (await store.LoadAsync(new([]), Token)).State);
    }

    [Fact]
    public async Task FutureSchemaRemainsUnchanged()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        const string future = """{"schemaVersion":5,"pins":[]}""";
        await File.WriteAllTextAsync(FilePath, future, Token);
        var store = new JsonDockStore(root);
        Assert.Equal(LoadState.ReadOnly, (await store.LoadAsync(new([]), Token)).State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveAsync(new([]), Token));
        Assert.Equal(future, await File.ReadAllTextAsync(FilePath, Token));
    }
}
