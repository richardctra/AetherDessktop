using AetherDesktop.Core.Personalization;
using AetherDesktop.Infrastructure.Personalization;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class PersonalizationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void PresetsAreComplete(int index)
    {
        var profile = StyleProfile.Preset(index);
        Assert.True(profile.Valid);
        Assert.Equal(8, profile.Bar.Items.Length);
        Assert.Equal(profile.Name, StyleBook.Default.Find("@" + index)?.Name);
    }

    [Fact]
    public void UnknownScenesAndOffscreenCoordinatesAreRejected()
    {
        Assert.False(new Visuals { Scene = 4 }.Valid);
        Assert.False(new Visuals { Search = new("", 101, 5) }.Valid);
        Assert.False(new Visuals { Dock = new("", 50, -1) }.Valid);
        Assert.False(new Visuals { IconSize = 100 }.Valid);
        Assert.False(new Visuals { Icons = new() { ["path"] = "invalid" } }.Valid);
        Assert.False(StyleProfile.ValidName("@1"));
        Assert.False(StyleProfile.ValidName(" "));
        Assert.False(StyleProfile.ValidName("a\nb"));
    }

    [Theory]
    [InlineData(1920, 320, 50, 800)]
    [InlineData(300, 880, 100, 0)]
    [InlineData(1350, 350, 100, 1000)]
    [InlineData(1350, 350, 0, 0)]
    public void PositionUsesRemainingSpace(int screen, int size, int percent, int expected) =>
        Assert.Equal(expected, Placement.Offset(screen, size, percent));

    [Fact]
    public void LastActiveRuleWinsAndFallsBack()
    {
        var book = StyleBook.Default with
        {
            Profiles = [StyleProfile.Preset(0) with { Name = "Estudo" }],
            Rules = [new(@"C:\apps\notes.exe", "Estudo"), new(@"D:\apps\play.exe", "@3")]
        };
        Assert.True(book.Valid);
        Assert.Equal("@3", book.Match([@"C:\apps\notes.exe", @"D:\APPS\PLAY.exe"]));
        Assert.Equal("Estudo", book.Match([@"C:\apps\notes.exe"]));
        Assert.Null(book.Match([]));
        Assert.Single(book.Remove("Estudo").Rules);
        Assert.False((book with { Rules = [new("notes", "@3")] }).Valid);
        Assert.False((book with { Rules = [new(@"C:\apps\notes.exe", "Missing")] }).Valid);
    }

    [Fact]
    public async Task PortableProfileExcludesApplicationRulesAndRecoversFromCorruption()
    {
        var root = Directory.CreateTempSubdirectory("AetherStyles-");
        try
        {
            var store = new StyleStore(root.FullName);
            var profile = StyleProfile.Preset(1) with { Name = "Estudo" };
            var book = StyleBook.Default with { Profiles = [profile], Rules = [new(@"C:\tools\work.exe", "Estudo")] };
            await store.SaveAsync(book);
            await store.SaveAsync(book with { Current = new() { Radius = 6 } });
            var file = Path.Combine(root.FullName, "config", "styles.json");
            await File.WriteAllTextAsync(file, "{", TestContext.Current.CancellationToken);
            var result = await store.LoadAsync();
            Assert.True(result.Recovered);
            Assert.Equal(21, result.Book.Current.Radius);
            var export = Path.Combine(root.FullName, "style.json");
            await StyleStore.ExportAsync(export, profile);
            Assert.DoesNotContain("work.exe", await File.ReadAllTextAsync(export, TestContext.Current.CancellationToken));
            Assert.Equal("Estudo", (await StyleStore.ImportAsync(export)).Name);
            await File.WriteAllTextAsync(file, """{"version":42}""", TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<NotSupportedException>(() => store.LoadAsync());
            Assert.True(File.Exists(file));
        }
        finally { root.Delete(true); }
    }
}
