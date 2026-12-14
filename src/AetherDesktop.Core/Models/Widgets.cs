namespace AetherDesktop.Core.Models;

public enum WidgetKind { Media, Cpu, Gpu, Ram, Thermal, Network, Battery, Clock }

public sealed record WidgetOption(WidgetKind Kind, bool Enabled);

public sealed record WidgetLayout(bool Visible, WidgetOption[] Items, int Transparency = 55)
{
    public static WidgetLayout Defaults => new(true,
        Enum.GetValues<WidgetKind>().Select(kind => new WidgetOption(kind, true)).ToArray());

    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valid => Transparency is >= 0 and <= 100 && Items is not null && Items.Length == Enum.GetValues<WidgetKind>().Length &&
        Items.All(item => item != null && Enum.IsDefined(item.Kind)) &&
        Items.DistinctBy(item => item.Kind).Count() == Items.Length;
}

public readonly record struct CpuTime(ulong Idle, ulong Kernel, ulong User)
{
    public double? UsageSince(CpuTime? last)
    {
        if (last is not { } old || Idle < old.Idle || Kernel < old.Kernel || User < old.User) return null;
        var total = (Kernel - old.Kernel) + (User - old.User);
        var idle = Idle - old.Idle;
        return total == 0 || idle > total ? null : 100d * (total - idle) / total;
    }
}

public readonly record struct Traffic(long Received, long Sent)
{
    public (double Down, double Up)? Since(Traffic? previous, double seconds)
    {
        if (previous is not { } old || seconds <= 0 || Received < old.Received || Sent < old.Sent) return null;
        return ((Received - old.Received) / seconds, (Sent - old.Sent) / seconds);
    }
}

public static class WidgetSchedule
{
    public static TimeSpan Delay(WidgetKind kind, DateTime now, bool economy = false) => kind switch
    {
        WidgetKind.Cpu when economy => TimeSpan.FromSeconds(2),
        WidgetKind.Gpu or WidgetKind.Thermal when economy => TimeSpan.FromSeconds(6),
        WidgetKind.Ram or WidgetKind.Network when economy => TimeSpan.FromSeconds(4),
        WidgetKind.Cpu => TimeSpan.FromSeconds(1),
        WidgetKind.Ram or WidgetKind.Gpu or WidgetKind.Network => TimeSpan.FromSeconds(2),
        WidgetKind.Thermal => TimeSpan.FromSeconds(3),
        WidgetKind.Battery => TimeSpan.FromSeconds(30),
        WidgetKind.Clock => TimeSpan.FromMilliseconds(60020 - now.Second * 1000 - now.Millisecond),
        _ => Timeout.InfiniteTimeSpan
    };
}
