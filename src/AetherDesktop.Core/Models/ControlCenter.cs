namespace AetherDesktop.Core.Models;

public enum SettingsPage { Sound, Display, Wifi, Bluetooth, Network, Focus }
public enum Connectivity { Unknown, Offline, Local, Internet, Limited }
public sealed record OutputLevel(string Device, int Percent, bool Muted);
public sealed record RadioLevels(bool? Wifi, bool? Bluetooth);

public static class ControlCenter
{
    public static string Address(SettingsPage page) => "ms-settings:" + (page switch
    {
        SettingsPage.Sound => "sound",
        SettingsPage.Display => "display",
        SettingsPage.Wifi => "network-wifi",
        SettingsPage.Bluetooth => "bluetooth",
        SettingsPage.Network => "network-status",
        SettingsPage.Focus => "quiethours",
        _ => throw new ArgumentOutOfRangeException(nameof(page))
    });

    public static float Scalar(int percent) => Math.Clamp(percent, 0, 100) / 100f;
    public static int Percent(float scalar) => (int)Math.Round(Math.Clamp(scalar, 0, 1) * 100);
    public static byte ClosestLevel(int percent, IEnumerable<byte> levels)
    {
        int target = Math.Clamp(percent, 0, 100);
        return levels.Where(x => x <= 100).DefaultIfEmpty((byte)target)
            .MinBy(x => Math.Abs(x - target));
    }
}
