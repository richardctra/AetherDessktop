using System.Globalization;
using System.Text.Json;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Infrastructure.Configuration;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private readonly string root = Directory.CreateTempSubdirectory("AetherTests-").FullName;
    private string FilePath => Path.Combine(root, "config", "settings.json");
    private JsonSettingsStore Store => new(root, CultureInfo.GetCultureInfo("pt-BR"));

    public void Dispose() => Directory.Delete(root, true);

    [Theory]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("en-GB", "en-US")]
    [InlineData("fr-FR", "en-US")]
    public void DefaultsFollowSystem(string culture, string expected)
    {
        var settings = DesktopSettings.Defaults(new CultureInfo(culture));
        Assert.Equal(expected, settings.Language);
        Assert.Equal(55, settings.Opacity);
        Assert.Equal("Dark", settings.Theme);
        Assert.Equal("#818CF8", settings.Accent);
    }

    [Fact]
    public async Task WritesAndReopens()
    {
        var store = Store;
        var first = await store.LoadAsync(Token);
        Assert.Equal(LoadState.New, first.State);
        var edited = first.Settings with { Theme = "Light", Opacity = 95, Language = "en-US" };
        await store.SaveAsync(edited, Token);
        Assert.Equal(new LoadResult(edited, LoadState.Loaded), await Store.LoadAsync(Token));
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public async Task RecoversLastGoodFileAndPreservesBackup()
    {
        var store = Store;
        var initial = (await store.LoadAsync(Token)).Settings with { Opacity = 10 };
        await store.SaveAsync(initial, Token);
        await store.SaveAsync(initial with { Opacity = 40 }, Token);
        await File.WriteAllTextAsync(FilePath, "{", Token);
        Assert.Equal(new LoadResult(initial, LoadState.Recovered), await store.LoadAsync(Token));
        await store.SaveAsync(initial, Token);
        Assert.Equal("{", await File.ReadAllTextAsync(FilePath + ".corrupt", Token));
        File.Delete(FilePath);
        Assert.Equal(new LoadResult(initial, LoadState.Recovered), await Store.LoadAsync(Token));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("{\"schemaVersion\":2}")]
    [InlineData("{\"schemaVersion\":1,\"language\":\"en-US\",\"theme\":\"Dark\",\"opacity\":100}")]
    [InlineData("{\"schemaVersion\":1,\"language\":\"x\",\"theme\":\"Dark\",\"opacity\":55}")]
    public async Task BadInputResets(string data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        await File.WriteAllTextAsync(FilePath, data, Token);
        var result = await Store.LoadAsync(Token);
        Assert.Equal(LoadState.Reset, result.State);
        Assert.Equal(new DesktopSettings(), result.Settings);
    }

    [Fact]
    public async Task MigratesV1()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        await File.WriteAllTextAsync(FilePath,
            """{"schemaVersion":1,"theme":"Light","language":"en-US","opacity":32}""", Token);
        var result = await Store.LoadAsync(Token);
        Assert.Equal(LoadState.Migrated, result.State);
        Assert.Equal(new DesktopSettings { Language = "en-US", Theme = "Light", Opacity = 32 }, result.Settings);
    }

    [Fact]
    public async Task FutureVersionRemainsUntouched()
    {
        var store = Store;
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        const string data = """{"schemaVersion":99}""";
        await File.WriteAllTextAsync(FilePath, data, Token);
        Assert.Equal(LoadState.ReadOnly, (await store.LoadAsync(Token)).State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveAsync(new(), Token));
        Assert.Equal(data, await File.ReadAllTextAsync(FilePath, Token));
    }

    [Fact]
    public async Task CancelledAndInvalidWritesDoNotReplaceCurrent()
    {
        var store = Store;
        await store.LoadAsync(Token);
        await store.SaveAsync(new(), Token);
        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync(new() { Accent = "orange" }, Token));
        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync(new() { Theme = "Unknown" }, Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            store.SaveAsync(new() { Opacity = 40 }, new CancellationToken(true)));
        Assert.Equal(new DesktopSettings(), (await Store.LoadAsync(Token)).Settings);
    }

    [Fact]
    public async Task ConcurrentWritesLeaveCompleteDocuments()
    {
        var store = Store;
        await store.LoadAsync(Token);
        await Task.WhenAll(Enumerable.Range(20, 12).Select(n => store.SaveAsync(new() { Opacity = n }, Token)));
        var result = await Store.LoadAsync(Token);
        Assert.Equal(LoadState.Loaded, result.State);
        Assert.InRange(result.Settings.Opacity, 20, 31);
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(root, "backups", "settings.json"), Token));
        Assert.InRange(json.RootElement.GetProperty("opacity").GetInt32(), 20, 31);
    }
}

