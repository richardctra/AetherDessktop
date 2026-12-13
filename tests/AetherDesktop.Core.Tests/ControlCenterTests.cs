using AetherDesktop.Core.Models;
using AetherDesktop.Core.Search;
using AetherDesktop.Infrastructure.Configuration;
using System.Globalization;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class ControlCenterTests
{
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(37, 37)]
    [InlineData(100, 100)]
    [InlineData(160, 100)]
    public void MasterVolumeUsesNormalizedBounds(int input, int expected)
    {
        var value = ControlCenter.Scalar(input);
        Assert.InRange(value, 0f, 1f);
        Assert.Equal(expected, ControlCenter.Percent(value));
    }

    [Fact]
    public void BrightnessUsesSupportedStepsAndHandlesMissingLevels()
    {
        Assert.Equal(60, ControlCenter.ClosestLevel(62, [10, 40, 60, 90]));
        Assert.Equal(100, ControlCenter.ClosestLevel(255, [255]));
        Assert.Equal(0, ControlCenter.ClosestLevel(-12, []));
    }

    [Fact]
    public void SettingsLinksAreRestrictedToKnownPages()
    {
        var addresses = Enum.GetValues<SettingsPage>().Select(ControlCenter.Address).ToArray();
        Assert.Equal(["ms-settings:sound", "ms-settings:display", "ms-settings:network-wifi",
            "ms-settings:bluetooth", "ms-settings:network-status", "ms-settings:quiethours"], addresses);
        Assert.Throws<ArgumentOutOfRangeException>(() => ControlCenter.Address((SettingsPage)200));
    }

    [Fact]
    public void ShortcutReservesOnlyItsOwnDefault()
    {
        var key = Shortcut.CenterDefault;
        Assert.Equal("Ctrl + Alt + C", key.ToString());
        Assert.True(key.IsCenterKey());
        Assert.False(key.IsLaunchpadKey());
        Assert.False(key.IsValid());
        Assert.False(Shortcut.Default.IsCenterKey());
        foreach (int letter in "DLGR") Assert.False(new Shortcut(3, letter).IsCenterKey());
        Assert.Throws<InvalidDataException>(() => new DesktopSettings { CenterShortcut = new(1, 9) }.Validate());
    }

    [Fact]
    public async Task ExistingSettingsLoadWithoutCenterFieldAndCustomShortcutRoundTrips()
    {
        var token = TestContext.Current.CancellationToken;
        var root = Directory.CreateTempSubdirectory("AetherCenter-");
        try
        {
            var store = new JsonSettingsStore(root.FullName, CultureInfo.InvariantCulture);
            var config = root.CreateSubdirectory("config");
            await File.WriteAllTextAsync(Path.Combine(config.FullName, "settings.json"),
                """{"schemaVersion":2,"language":"en-US","theme":"Light","accent":"#818CF8","opacity":42}""", token);
            var old = (await store.LoadAsync(token)).Settings;
            Assert.Equal(Shortcut.CenterDefault, old.CenterShortcut);
            Assert.Equal(42, old.Opacity);
            var changed = old with { CenterShortcut = new Shortcut(6, 67) };
            await store.SaveAsync(changed, token);
            Assert.Equal(changed, (await store.LoadAsync(token)).Settings);
        }
        finally { root.Delete(true); }
    }
}
