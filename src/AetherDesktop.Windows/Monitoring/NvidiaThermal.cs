using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.Monitoring;

// The driver exposes the public functions by ID from NVIDIA's nvapi_interface.h.
internal sealed class NvidiaThermal : IDisposable
{
    private const int NotPowered = -220;
    private const int AllTargets = 15;
    private const int GpuTarget = 1;
    private readonly Lifecycle? unload;
    private readonly GetThermalSettings? read;
    private readonly nint gpu;
    private bool initialized;
    public bool Sleeping { get; private set; }

    public NvidiaThermal()
    {
        try
        {
            var initialize = Resolve<Lifecycle>(0x0150e828);
            unload = Resolve<Lifecycle>(0xd22bdd7e);
            var enumerate = Resolve<EnumGpus>(0xe5ac921f);
            read = Resolve<GetThermalSettings>(0xe3640a56);
            if (initialize == null || unload == null || enumerate == null || read == null || initialize() != 0) return;
            initialized = true;
            var devices = new nint[64];
            if (enumerate(devices, out var count) == 0 && count > 0) gpu = devices[0];
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        { Dispose(); }
    }

    public double? Temperature()
    {
        if (!initialized || gpu == 0 || read == null) return null;
        var data = new Settings { Version = (uint)Marshal.SizeOf<Settings>() | (2u << 16) };
        var status = read(gpu, AllTargets, ref data);
        Sleeping = status == NotPowered;
        if (status != 0) return null;
        for (int i = 0; i < Math.Min(3, data.Count); i++)
        {
            var sensor = i switch { 0 => data.First, 1 => data.Second, _ => data.Third };
            if (sensor.Target == GpuTarget && sensor.Current is > 0 and < 200) return sensor.Current;
        }
        return null;
    }

    public void Dispose()
    {
        if (initialized) unload?.Invoke();
        initialized = false;
    }

    private static T? Resolve<T>(uint id) where T : Delegate
    {
        var address = Query(id);
        return address == 0 ? null : Marshal.GetDelegateForFunctionPointer<T>(address);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Sensor { public int Controller, Min, Max, Current, Target; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Settings { public uint Version; public int Count; public Sensor First, Second, Third; }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    private static extern nint Query(uint id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Lifecycle();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int EnumGpus([Out] nint[] list, out int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetThermalSettings(nint gpu, int target, ref Settings data);
}
