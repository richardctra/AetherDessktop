using System.Collections;
using AetherDesktop.Core.Models;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.Monitoring;

public sealed class ThermalSampler : IDisposable
{
    private readonly NvidiaThermal driver = new();
    private NvidiaDevice? nvidia;
    private readonly PerformanceQuery zones = new();
    private readonly nint precise, standard;
    private long retry;

    public ThermalSampler()
    {
        precise = zones.Add(@"\Thermal Zone Information(*)\High Precision Temperature");
        standard = zones.Add(@"\Thermal Zone Information(*)\Temperature");
    }

    private ThermalZone[] ReadZones()
    {
        if (!zones.Collect()) return [];
        var samples = Read(precise, true);
        return samples.Length != 0 ? samples : Read(standard, false);

        static ThermalZone[] Read(nint counter, bool tenths) => PerformanceQuery.Values(counter)
            .Select(entry => ThermalZone.FromCounter(entry.Name, entry.Value, tenths))
            .OfType<ThermalZone>().OrderBy(z => z.Name, StringComparer.Ordinal).ToArray();
    }


    public ThermalReading Sample()
    {
        var temperatures = ReadZones();
        var gpu = driver.Temperature();
        if (!driver.Sleeping && gpu == null)
        {
            try { gpu = (nvidia ??= new()).Temperature(); }
            catch (EntryPointNotFoundException) { gpu = null; }
        }
        double? cpu = null, fallback = null;
        if (Environment.TickCount64 >= retry)
        {
            try
            {
                (cpu, fallback) = ReadSensors();
                if (cpu == null && fallback == null) retry = Environment.TickCount64 + 60000;
            }
            catch (Exception ex) when (ex is COMException or TargetInvocationException or UnauthorizedAccessException
                or InvalidCastException or MissingMethodException)
            {
                retry = Environment.TickCount64 + 60000;
            }
        }
        return new(cpu, driver.Sleeping ? null : gpu ?? fallback, driver.Sleeping, temperatures);
    }

    private static (double? Cpu, double? Gpu) ReadSensors()
    {
        double? cpu = null, gpu = null;
        var type = Type.GetTypeFromProgID("WbemScripting.SWbemLocator");
        if (type == null) return default;
        var locator = Activator.CreateInstance(type)!;
        object? service = null, results = null;
        try
        {
            service = type.InvokeMember("ConnectServer", BindingFlags.InvokeMethod, null, locator,
                [".", @"root\LibreHardwareMonitor"])!;
            results = service.GetType().InvokeMember("ExecQuery", BindingFlags.InvokeMethod, null, service,
                ["SELECT Identifier, Value FROM Sensor WHERE SensorType='Temperature'"]);
            foreach (var sensor in (IEnumerable)results!)
            {
                try
                {
                    var id = sensor.GetType().InvokeMember("Identifier", BindingFlags.GetProperty, null, sensor, null) as string;
                    var raw = sensor.GetType().InvokeMember("Value", BindingFlags.GetProperty, null, sensor, null);
                    if (id == null || raw is not (float or double)) continue;
                    var degrees = Convert.ToDouble(raw);
                    if (degrees is not (> 0 and < 200)) continue;
                    if (id.Contains("cpu/", StringComparison.OrdinalIgnoreCase)) cpu = Math.Max(cpu ?? degrees, degrees);
                    if (id.Contains("gpu", StringComparison.OrdinalIgnoreCase)) gpu = Math.Max(gpu ?? degrees, degrees);
                }
                finally { Marshal.ReleaseComObject(sensor); }
            }
            return (cpu, gpu);
        }
        finally
        {
            if (results != null) Marshal.ReleaseComObject(results);
            if (service != null) Marshal.ReleaseComObject(service);
            Marshal.ReleaseComObject(locator);
        }
    }
    public void Dispose()
    {
        zones.Dispose();
        driver.Dispose();
        nvidia?.Dispose();
    }
}
