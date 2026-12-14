using AetherDesktop.Core.Models;
using AetherDesktop.Core.Personalization;
using Xunit;

namespace AetherDesktop.Core.Tests;

public class GameModeTests
{
    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, true, true, true)]
    [InlineData(true, false, false, true)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, false, true)]
    [InlineData(true, true, true, true)]
    public void TemporaryEffectsRestoreWithoutMutatingPreferences(bool manual, bool auto, bool fullscreen, bool active)
    {
        var mode = new GameMode(manual, auto, fullscreen);
        var visual = new Visuals { Scene = 3, Motion = 78 };
        var shown = mode.Effective(visual);
        Assert.Equal(active, mode.Active);
        Assert.Equal(active, shown.Paused);
        Assert.Equal(active ? 0 : 78, shown.Motion);
        Assert.Equal(3, shown.Scene);
        Assert.False(visual.Paused);
        Assert.Equal(78, visual.Motion);
        Assert.Same(visual, new GameMode().Effective(visual));
    }

    [Fact]
    public void EconomyOnlySlowsPeriodicSensors()
    {
        var now = new DateTime(2026, 12, 13, 19, 30, 0);
        foreach (var kind in Enum.GetValues<WidgetKind>())
        {
            var normal = WidgetSchedule.Delay(kind, now);
            var economy = WidgetSchedule.Delay(kind, now, true);
            if (kind is WidgetKind.Media or WidgetKind.Clock or WidgetKind.Battery)
                Assert.Equal(normal, economy);
            else Assert.True(economy > normal);
        }
    }
}
