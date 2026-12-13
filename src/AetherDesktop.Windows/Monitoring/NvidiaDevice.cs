using System.Runtime.InteropServices;
using System.Text;

namespace AetherDesktop.Windows.Monitoring;

internal sealed class NvidiaDevice : IDisposable
{
    private nint device;
    private bool initialized;
    private string? name;

    public NvidiaDevice()
    {
        try
        {
            initialized = nvmlInit_v2() == 0;
            if (!initialized || nvmlDeviceGetHandleByIndex_v2(0, out device) != 0) { device = 0; return; }
            var buffer = new StringBuilder(128);
            if (nvmlDeviceGetName(device, buffer, (uint)buffer.Capacity) == 0) name = buffer.ToString();
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        { device = 0; }
    }

    public GraphicsReading? Read()
    {
        if (device == 0) return null;
        double? load = nvmlDeviceGetUtilizationRates(device, out var usage) == 0 ? usage.Gpu : null;
        var memory = nvmlDeviceGetMemoryInfo(device, out var mem) == 0 && mem.Used <= mem.Total;
        return load == null && !memory ? null : new(name ?? "NVIDIA", load,
            memory ? mem.Used : null, null, memory ? mem.Total : null);
    }
    public double? Temperature() => device != 0 && nvmlDeviceGetTemperature(device, 0, out var temp) == 0
        && temp is > 0 and < 200 ? temp : null;
    public void Dispose()
    {
        if (initialized) nvmlShutdown();
        initialized = false;
        device = 0;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Usage { public uint Gpu, Memory; }
    [StructLayout(LayoutKind.Sequential)] private struct Memory { public ulong Total, Free, Used; }
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] private static extern int nvmlInit_v2();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] private static extern int nvmlShutdown();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out nint device);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetName(nint device, StringBuilder name, uint length);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetUtilizationRates(nint device, out Usage usage);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetMemoryInfo(nint device, out Memory memory);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetTemperature(nint device, uint sensor, out uint temp);
}
