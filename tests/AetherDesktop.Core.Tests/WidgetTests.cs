using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Infrastructure.Configuration;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class WidgetTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void CpuUsesKernelIncludingIdleAndRejectsStaleCounters()
    {
        CpuTime before = new(10, 20, 30), after = new(30, 60, 70);
        Assert.Equal(75d, after.UsageSince(before));
        Assert.Null(after.UsageSince(null));
        Assert.Null(before.UsageSince(after));
        Assert.Null(before.UsageSince(before));
        Assert.Null(new CpuTime(100, 22, 31).UsageSince(before));
    }

    [Fact]
    public void NetworkRejectsResetAndUsesRealElapsedTime()
    {
        Traffic before = new(100, 200), after = new(450, 375);
        Assert.Equal((100d, 50d), after.Since(before, 3.5));
        Assert.Null(before.Since(after, 2));
        Assert.Null(after.Since(before, 0));
        Assert.Null(after.Since(null, 1));
    }

    [Theory]
    [InlineData(WidgetKind.Cpu, 1000)]
    [InlineData(WidgetKind.Gpu, 2000)]
    [InlineData(WidgetKind.Ram, 2000)]
    [InlineData(WidgetKind.Network, 2000)]
    [InlineData(WidgetKind.Thermal, 3000)]
    [InlineData(WidgetKind.Battery, 30000)]
    [InlineData(WidgetKind.Clock, 520)]
    [InlineData(WidgetKind.Media, -1)]
    public void UsesIntervalsOrEvents(WidgetKind kind, int milliseconds) =>
        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), WidgetSchedule.Delay(kind, new(2026, 12, 13, 1, 2, 59, 500)));

    [Fact]
    public async Task BackupRestoresOrderAndVisibilityAfterDamage()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var store = new JsonWidgetStore(root.FullName);
            var first = await store.LoadAsync(Token);
            Assert.Equal(LoadState.New, first.State);
            var changed = new WidgetLayout(false, first.Layout.Items.Reverse().Select(w =>
                w with { Enabled = w.Kind != WidgetKind.Cpu }).ToArray());
            await store.SaveAsync(changed, Token);
            await store.SaveAsync(first.Layout, Token);
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "config", "widgets.json"), "{", Token);
            var recovered = await store.LoadAsync(Token);
            Assert.Equal(LoadState.Recovered, recovered.State);
            Assert.False(recovered.Layout.Visible);
            Assert.Equal(changed.Items, recovered.Layout.Items);
            Assert.False(recovered.Layout.Items.Single(x => x.Kind == WidgetKind.Cpu).Enabled);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task NewSchemaIsPreservedAndEditingBlocked()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var file = Path.Combine(root.CreateSubdirectory("config").FullName, "widgets.json");
            const string future = "{\"schemaVersion\":2}";
            await File.WriteAllTextAsync(file, future, Token);
            var store = new JsonWidgetStore(root.FullName);
            Assert.Equal(LoadState.ReadOnly, (await store.LoadAsync(Token)).State);
            await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveAsync(WidgetLayout.Defaults, Token));
            Assert.Equal(future, await File.ReadAllTextAsync(file, Token));
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public void ThermalZoneKeepsFirmwareLabelAndConvertsBothFormats()
    {
        var temperature = ThermalZone.FromCounter(@"\_TZ.TZS0", 3462, true);
        Assert.NotNull(temperature);
        Assert.Equal("TZS0", temperature.Name);
        Assert.Equal(73.05, temperature.Celsius, 2);
        Assert.Equal(61.85, ThermalZone.FromCounter("X", 335, false)!.Celsius, 2);
        Assert.Null(ThermalZone.FromCounter("TZ", 0, true));
        Assert.Null(ThermalZone.FromCounter("TZ", double.NaN, false));
        Assert.Null(ThermalZone.FromCounter("TZ", 3400, false));
    }

    [Fact]
    public void TransparencyValidatesBothEnds()
    {
        var layout = WidgetLayout.Defaults;
        Assert.True((layout with { Transparency = 0 }).Valid);
        Assert.True((layout with { Transparency = 100 }).Valid);
        Assert.False((layout with { Transparency = -1 }).Valid);
        Assert.False((layout with { Transparency = 101 }).Valid);
    }

    [Fact]
    public async Task OriginalWidgetFileKeepsOrderAndReceivesDefaultTransparency()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var file = Path.Combine(root.CreateSubdirectory("config").FullName, "widgets.json");
            const string original = """
                {"schemaVersion":1,"layout":{"visible":true,"items":[
                    {"kind":"Media","enabled":false},{"kind":"Cpu","enabled":true},
                    {"kind":"Gpu","enabled":true},{"kind":"Network","enabled":true},
                    {"kind":"Ram","enabled":true},{"kind":"Thermal","enabled":true},
                    {"kind":"Battery","enabled":true},{"kind":"Clock","enabled":true}],"valid":true}}
                """;
            await File.WriteAllTextAsync(file, original, Token);
            var store = new JsonWidgetStore(root.FullName);
            var result = await store.LoadAsync(Token);
            Assert.Equal(LoadState.Loaded, result.State);
            Assert.Equal(55, result.Layout.Transparency);
            Assert.False(result.Layout.Items[0].Enabled);
            Assert.Equal(WidgetKind.Network, result.Layout.Items[3].Kind);
            await store.SaveAsync(result.Layout with { Transparency = 100 }, Token);
            var updated = await store.LoadAsync(Token);
            Assert.Equal(100, updated.Layout.Transparency);
            Assert.Equal(result.Layout.Items, updated.Layout.Items);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public void ExactlyOneOfEachWidget()
    {
        var layout = WidgetLayout.Defaults;
        Assert.True(layout.Valid);
        Assert.False((layout with { Items = [] }).Valid);
        layout.Items[0] = layout.Items[1];
        Assert.False(layout.Valid);
        layout.Items[0] = new((WidgetKind)55, true);
        Assert.False(layout.Valid);
    }
}
