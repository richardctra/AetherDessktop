namespace AetherDesktop.Windows.Monitoring;

public sealed class GraphicsSampler : IDisposable
{
    private NvidiaDevice? nvidia;
    private readonly PerformanceQuery query = new();
    private readonly nint engines, dedicated, shared;

    public GraphicsSampler()
    {
        engines = query.Add(@"\GPU Engine(*)\Utilization Percentage");
        dedicated = query.Add(@"\GPU Adapter Memory(*)\Dedicated Usage");
        shared = query.Add(@"\GPU Adapter Memory(*)\Shared Usage");
    }

    public GraphicsReading? Sample()
    {
        if (!query.Collect()) return (nvidia ??= new()).Read();
        var busiest = PerformanceQuery.Values(engines)
            .GroupBy(v => EngineId(v.Name))
            .Select(g => (double?)Math.Min(100, g.Sum(v => v.Value))).Max();
        if (busiest == null && (nvidia ??= new()).Read() is { } direct) return direct;
        nvidia?.Dispose();
        nvidia = null;
        return new(null, busiest, Sum(dedicated), Sum(shared), null);
    }

    private static string EngineId(string name)
    {
        var start = name.IndexOf("luid_", StringComparison.Ordinal);
        return start < 0 ? name : name[start..];
    }

    private static double? Sum(nint counter)
    {
        var values = PerformanceQuery.Values(counter);
        return values.Count == 0 ? null : values.Sum(v => v.Value);
    }

    public void Dispose()
    {
        query.Dispose();
        nvidia?.Dispose();
    }
}
