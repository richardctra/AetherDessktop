using System.Collections;
using System.Reflection;
using System.Runtime.InteropServices;
using static AetherDesktop.Core.Models.ControlCenter;

namespace AetherDesktop.Windows.ControlCenter;

public sealed record PanelLevel(string Instance, int Percent);

// The WMI brightness provider is normally available on integrated notebook displays.
public sealed class BrightnessService
{
    public PanelLevel? Read() => Access(null, null);
    public PanelLevel? Set(int value, string instance) => Access(value, instance);

    private static PanelLevel? Access(int? value, string? expected)
    {
        object? locator = null, service = null, monitors = null, methods = null;
        try
        {
            var type = Type.GetTypeFromProgID("WbemScripting.SWbemLocator");
            if (type == null) return null;
            locator = Activator.CreateInstance(type)!;
            service = Call(locator, "ConnectServer", ".", @"root\WMI");
            monitors = Call(service, "ExecQuery", "SELECT * FROM WmiMonitorBrightness WHERE Active=True");
            PanelLevel? reading = null;
            byte[] levels = [];
            foreach (object monitor in (IEnumerable)monitors)
            {
                try
                {
                    if (reading != null) return null;
                    reading = new((string)Get(monitor, "InstanceName"), Convert.ToInt32(Get(monitor, "CurrentBrightness")));
                    if (value.HasValue) levels = ((Array)Get(monitor, "Level")).Cast<object>().Select(Convert.ToByte).ToArray();
                }
                finally { Marshal.ReleaseComObject(monitor); }
            }
            if (reading == null || reading.Percent is < 0 or > 100) return null;
            if (!value.HasValue) return reading;
            if (reading.Instance != expected) return null;
            methods = Call(service, "ExecQuery", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=True");
            foreach (object method in (IEnumerable)methods)
            {
                try
                {
                    if ((string)Get(method, "InstanceName") != expected) continue;
                    var level = ClosestLevel(value.Value, levels);
                    var result = Call(method, "WmiSetBrightness", 0, level);
                    return Convert.ToUInt32(result) == 0 ? reading with { Percent = level } : null;
                }
                finally { Marshal.ReleaseComObject(method); }
            }
            return null;
        }
        catch (Exception) { return null; }
        finally
        {
            foreach (var item in new[] { methods, monitors, service, locator })
                if (item != null) Marshal.ReleaseComObject(item);
        }
    }

    private static object Call(object target, string name, params object[] args) =>
        target.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, target, args)!;
    private static object Get(object target, string name) =>
        target.GetType().InvokeMember(name, BindingFlags.GetProperty, null, target, null)!;
}
