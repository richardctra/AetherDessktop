using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using AetherDesktop.Core.Models;

namespace AetherDesktop.Windows.Monitoring;

public sealed record CpuReading(double? Percent, double? Mhz);
public sealed record RamReading(ulong Total, ulong Available);
public sealed record NetworkReading(int Links, double? Down, double? Up);
public sealed record PowerReading(bool? Present, int? Percent, bool? Charging, bool? PluggedIn);
public sealed record GraphicsReading(string? Device, double? Percent, double? Dedicated, double? Shared, double? Capacity);
public sealed record ThermalReading(double? Cpu, double? Gpu, bool GpuSleeping, IReadOnlyList<ThermalZone> Zones);

public static class SystemMetrics
{
    public static CpuReading Cpu(ref CpuTime? previous)
    {
        CpuTime? now = GetSystemTimes(out var idle, out var kernel, out var user)
            ? new CpuTime(idle, kernel, user) : null;
        var percent = now?.UsageSince(previous);
        previous = now;
        var states = new Processor[GetActiveProcessorCount(0xffff)];
        double? mhz = states.Length > 0 &&
            CallNtPowerInformation(11, 0, 0, states, states.Length * Marshal.SizeOf<Processor>()) == 0
            ? states.Average(s => (double)s.CurrentMhz) : null;
        return new(percent, mhz > 0 ? mhz : null);
    }

    public static RamReading? Ram()
    {
        var memory = new Memory { Length = Marshal.SizeOf<Memory>() };
        return GlobalMemoryStatusEx(ref memory) && memory.Total > 0 && memory.Total >= memory.Available
            ? new(memory.Total, memory.Available) : null;
    }

    public static PowerReading? Power()
    {
        if (!GetSystemPowerStatus(out var value)) return null;
        return new(value.Flags == 255 ? null : (value.Flags & 128) == 0,
            value.Percent <= 100 ? value.Percent : null,
            value.Flags == 255 ? null : (value.Flags & 8) != 0,
            value.Line <= 1 ? value.Line == 1 : null);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Memory
    {
        public int Length, Load;
        public ulong Total, Available, Page, FreePage, Virtual, FreeVirtual, Extended;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Processor { public uint Number, Max, CurrentMhz, Limit, MaxIdle, Idle; }
    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus { public byte Line, Flags, Percent, Saver; public int Remaining, Full; }

    [DllImport("kernel32")] private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
    [DllImport("kernel32")] private static extern uint GetActiveProcessorCount(ushort group);
    [DllImport("powrprof")] private static extern int CallNtPowerInformation(int level, nint input,
        int length, [Out] Processor[] output, int size);
    [DllImport("kernel32")] private static extern bool GlobalMemoryStatusEx(ref Memory memory);
    [DllImport("kernel32")] private static extern bool GetSystemPowerStatus(out PowerStatus status);
}

public sealed class NetworkSampler
{
    private Dictionary<string, Traffic> previous = [];
    private long timestamp;
    public NetworkReading Sample()
    {
        var now = Stopwatch.GetTimestamp();
        var seconds = Stopwatch.GetElapsedTime(timestamp, now).TotalSeconds;
        var current = new Dictionary<string, Traffic>();
        double? down = null, up = null;
        foreach (var link in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (link.OperationalStatus != OperationalStatus.Up ||
                link.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
            try
            {
                if (link.GetIPProperties().UnicastAddresses.Count == 0) continue;
                var counters = link.GetIPStatistics();
                var sample = new Traffic(counters.BytesReceived, counters.BytesSent);
                current[link.Id] = sample;
                if (previous.TryGetValue(link.Id, out var old) && sample.Since(old, seconds) is { } rate)
                {
                    down = (down ?? 0) + rate.Down;
                    up = (up ?? 0) + rate.Up;
                }
            }
            catch (NetworkInformationException) { /* Adapter removed during enumeration. */ }
        }
        timestamp = now;
        previous = current;
        return new(current.Count, down, up);
    }
}
