using AetherDesktop.Core.Search;
using AetherDesktop.Infrastructure.Search;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class SearchTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("250 * 1.15", 287.5)]
    [InlineData("250 * 1,15", 287.5)]
    [InlineData("2 + 4 * 3", 14)]
    [InlineData("-(2+4) * 3", -18)]
    [InlineData("50% * 22", 11)]
    public void EvaluatesArithmetic(string input, double expected)
    {
        Assert.True(Calculator.TryEvaluate(input, out var value));
        Assert.Equal((decimal)expected, value);
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("10 +")]
    [InlineData("2 2")]
    [InlineData("1 + (2")]
    [InlineData("cmd.exe /c anything")]
    [InlineData("2; restart")]
    [InlineData("9999999999999999999999999999999999999")]
    public void RejectsInvalidExpressions(string input) => Assert.False(Calculator.TryEvaluate(input, out _));

    [Theory]
    [InlineData("app chrome", ResultKind.App)]
    [InlineData("programa chrome", ResultKind.App)]
    [InlineData("file relatorio", ResultKind.File)]
    [InlineData("ARQUIVO relatório", ResultKind.File)]
    [InlineData("pasta Documentos", ResultKind.Folder)]
    [InlineData("folder Documents", ResultKind.Folder)]
    [InlineData("config Bluetooth", ResultKind.Setting)]
    [InlineData("settings Bluetooth", ResultKind.Setting)]
    [InlineData("web lua", ResultKind.Web)]
    public void RecognizesPrefixes(string text, ResultKind kind) =>
        Assert.Equal(kind, SearchQuery.Parse(text, false).Filter);

    [Fact]
    public async Task RelevanceAndFrequencyStayWithinFilter()
    {
        var engine = new SearchEngine([new StaticProvider()]);
        var hits = await engine.FindAsync(SearchQuery.Parse("app edi", false),
            new Dictionary<string, int> { ["two"] = 8 }, Token);
        Assert.Equal(["two", "one"], hits.Select(h => h.Target));
        Assert.Equal(100, SearchQuery.Parse("relatorio", false).Match("Relatório"));
        Assert.Empty(await engine.FindAsync(SearchQuery.Parse("folder editor", false), new Dictionary<string, int>(), Token));
    }

    [Fact]
    public async Task OnlyExactPowerCommandsAndEncodedWeb()
    {
        var engine = new SearchEngine([new CommandProvider()]);
        foreach (var command in new[] { "shutdown", "desligar", "restart", "reiniciar", "sleep", "suspender" })
        {
            var list = await engine.FindAsync(SearchQuery.Parse(command, true), new Dictionary<string, int>(), Token);
            Assert.Single(list);
            Assert.Empty(await engine.FindAsync(SearchQuery.Parse(command + " now", true), new Dictionary<string, int>(), Token));
        }
        var web = await engine.FindAsync(SearchQuery.Parse("web C# & música", false), new Dictionary<string, int>(), Token);
        Assert.Equal("https://www.google.com/search?q=C%23%20%26%20m%C3%BAsica", Assert.Single(web).Target);
    }

    [Fact]
    public async Task CancellationStopsStaleQueries()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new SearchEngine([new StaticProvider()])
            .FindAsync(SearchQuery.Parse("editor", false), new Dictionary<string, int>(), source.Token));
    }

    [Fact]
    public void ReservesWindowsShortcuts()
    {
        Assert.True(Shortcut.Default.IsValid());
        Assert.True(new Shortcut(3, 32).IsValid());
        Assert.False(new Shortcut(1, 9).IsValid());
        Assert.False(new Shortcut(6, 27).IsValid());
        Assert.False(new Shortcut(0, 65).IsValid());
    }

    [Fact]
    public async Task HistoryIsLimitedOptionalAndCanBeErased()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var store = new SearchStore(folder.FullName);
            var (options, recent) = await store.LoadAsync(Token);
            Assert.False(options.Remember);
            for (int i = 0; i < 25; i++) recent = recent.Record("q" + i, new(ResultKind.App, "Editor", "app"));
            recent = recent.Record("web private", new(ResultKind.Web, "private", "unused"));
            await store.SaveAsync(options with { Remember = true, Shortcut = new(3, 32) }, recent, Token);
            var saved = await store.LoadAsync(Token);
            Assert.Equal(20, saved.Recent.Queries.Length);
            Assert.Equal("q24", saved.Recent.Queries[0]);
            Assert.Equal(25, saved.Recent.Usage["app"]);
            Assert.Equal(3, saved.Options.Shortcut.Modifiers);
            await store.SaveAsync(options, SearchHistory.Empty, Token);
            Assert.False(File.Exists(Path.Combine(folder.FullName, "history", "search.json")));
            Assert.Empty((await store.LoadAsync(Token)).Recent.Queries);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public async Task ProtectsFutureConfiguration()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var file = Path.Combine(folder.CreateSubdirectory("config").FullName, "hotkeys.json");
            await File.WriteAllTextAsync(file, "{\"schemaVersion\":2}", Token);
            var store = new SearchStore(folder.FullName);
            await Assert.ThrowsAsync<NotSupportedException>(() => store.LoadAsync(Token));
            await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveAsync(SearchOptions.Default, SearchHistory.Empty, Token));
        }
        finally { folder.Delete(true); }
    }

    private sealed class StaticProvider : ISearchProvider
    {
        public Task<IReadOnlyList<SearchHit>> FindAsync(SearchQuery query, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<SearchHit>>([new(ResultKind.App, "Editor", "one"),
                new(ResultKind.App, "Editor Pro", "two"), new(ResultKind.File, "editor.txt", "three")]);
    }
}
