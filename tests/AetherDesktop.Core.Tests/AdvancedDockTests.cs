using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Infrastructure.Configuration;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class AdvancedDockTests
{
    private const string PathA = @"C:\Example\Browser.exe";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void MapsPinOnceAndSeparatesExplicitWindowIdentities()
    {
        AppIdentity Profile(string id) => new("aumid:" + id, "Browser", PathA);
        RunningWindow[] windows =
        [
            new(3, 31, "profile 2", Profile("B")),
            new(4, 31, "profile 1", Profile("A")),
            new(5, 32, "profile 1, other process", Profile("A"))
        ];
        var layout = new DockLayout([PathA]);
        foreach (var items in new[] { windows.AsEnumerable(), windows.Reverse() })
        {
            var groups = layout.Compose(items);
            Assert.Equal(2, groups.Count);
            Assert.True(groups[0].Pinned);
            Assert.Equal("aumid:A", groups[0].App.Key);
            Assert.Equal(2, groups[0].Windows.Count);
            Assert.False(groups[1].Pinned);
            Assert.Equal("aumid:B", groups[1].App.Key);
        }
    }

    [Fact]
    public void ExactPathGroupWinsOverProfile()
    {
        var groups = new DockLayout([PathA]).Compose([
            new(1, 11, "One", new("aumid:a", "Browser", PathA)),
            new(2, 12, "Two", AppIdentity.Desktop(PathA))]);
        Assert.Equal("Two", groups[0].Windows.Single().Title);
        Assert.Equal("One", groups[1].Windows.Single().Title);
    }

    [Fact]
    public void ZoomFallsOffSymmetrically()
    {
        var sizes = Enumerable.Range(0, 4).Select(DockBehavior.Magnification).ToArray();
        Assert.Equal(1, sizes[3]);
        for (int i = 0; i < 3; i++)
        {
            Assert.True(sizes[i] > sizes[i + 1]);
            Assert.Equal(sizes[i], DockBehavior.Magnification(-i));
        }
    }

    [Theory]
    [InlineData(960, 1032, true)]
    [InlineData(960, 1079, true)]
    [InlineData(960, 1080, false)]
    [InlineData(740, 1040, false)]
    [InlineData(960, 1031, false)]
    public void RevealsOnlyInDockLane(int x, int y, bool expected) =>
        Assert.Equal(expected, DockBehavior.NearEdge(x, y, 760, 400, 1040, 1080));

    [Theory]
    [InlineData(1600, 900, 0, 5, 160, 90)]
    [InlineData(900, 1800, 55, 0, 50, 100)]
    [InlineData(32, 32, 30, 0, 100, 100)]
    public void CentersPreviewWithoutStretching(int w, int h, int x, int y, int width, int height) =>
        Assert.Equal((x, y, width, height), DockBehavior.Fit(w, h, 160, 100));

    [Theory]
    [InlineData(199)]
    [InlineData(1501)]
    public void RejectsOutOfRangeDelay(int delay) =>
        Assert.Throws<InvalidDataException>(() => new DockLayout([], new(PreviewDelay: delay)));

    [Fact]
    public async Task VersionOneMigratesWithoutLosingPinsAndRetainsCustomBehavior()
    {
        var dir = Directory.CreateTempSubdirectory("AetherMigration-");
        try
        {
            var file = Path.Combine(dir.CreateSubdirectory("config").FullName, "dock.json");
            const string old = """{"schemaVersion":1,"pins":["C:\\Example\\Browser.exe"]}""";
            await File.WriteAllTextAsync(file, old, Token);
            var store = new JsonDockStore(dir.FullName);
            var result = await store.LoadAsync(new([]), Token);
            Assert.Equal(LoadState.Migrated, result.State);
            Assert.Equal([PathA], result.Layout.Pins);
            Assert.Equal(new DockOptions(), result.Layout.Options);
            var custom = new DockOptions(false, false, true, false, false, 850);
            var changed = new DockLayout(result.Layout.Pins, custom).Place(@"C:\Other.exe", 0).Remove(PathA);
            await store.SaveAsync(changed, Token);
            Assert.Equal(old, await File.ReadAllTextAsync(Path.Combine(dir.FullName, "backups", "dock.json"), Token));
            var loaded = await new JsonDockStore(dir.FullName).LoadAsync(new([]), Token);
            Assert.Equal(LoadState.Loaded, loaded.State);
            Assert.Equal(custom, loaded.Layout.Options);
            Assert.Equal([@"C:\Other.exe"], loaded.Layout.Pins);
        }
        finally { dir.Delete(true); }
    }
}
