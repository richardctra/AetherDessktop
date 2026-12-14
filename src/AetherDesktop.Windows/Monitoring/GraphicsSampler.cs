namespace AetherDesktop.Windows.Monitoring;

public sealed class GraphicsSampler : IDisposable
{
    private NvidiaDevice? nvidia;
    private readonly PerformanceQuery query = new();
    private readonly nint engines, dedicated, shared;

    private readonly Dictionary<string, double> totals = new(StringComparer.Ordinal);
    public GraphicsSampler()
    {
        engines = query.Add(@"\GPU Engine(*)\Utilization Percentage");
        dedicated = query.Add(@"\GPU Adapter Memory(*)\Dedicated Usage");
        shared = query.Add(@"\GPU Adapter Memory(*)\Shared Usage");
    }

    public GraphicsReading? Sample()
    {
        if (!query.Collect()) return (nvidia ??= new()).Read();
        totals.Clear();
        double? busiest = null;
        foreach (var sample in PerformanceQuery.Values(engines))
        {
            busiest ??= 0;
            if (sample.Value == 0) continue;
            var id = EngineId(sample.Name);
            var sum = totals.GetValueOrDefault(id) + sample.Value;
            totals[id] = sum;
            busiest = Math.Min(100, Math.Max(busiest.Value, sum));
        }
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
