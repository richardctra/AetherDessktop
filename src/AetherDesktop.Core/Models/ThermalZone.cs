namespace AetherDesktop.Core.Models;

public sealed record ThermalZone(string Name, double Celsius)
{
    public static ThermalZone? FromCounter(string name, double value, bool tenths)
    {
        var celsius = (tenths ? value / 10d : value) - 273.15;
        if (celsius is not (> 0 and < 200) || string.IsNullOrWhiteSpace(name)) return null;
        var label = name.StartsWith(@"\_TZ.", StringComparison.OrdinalIgnoreCase) ? name[5..] : name;
        return new(label.Length == 0 ? name : label, celsius);
    }
}
