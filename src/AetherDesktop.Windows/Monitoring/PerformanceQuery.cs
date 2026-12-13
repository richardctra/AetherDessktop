using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.Monitoring;

internal sealed class PerformanceQuery : IDisposable
{
    private nint query;
    public PerformanceQuery()
    {
        if (PdhOpenQueryW(null, 0, out query) != 0) query = 0;
    }

    public nint Add(string path) => query != 0 && PdhAddEnglishCounterW(query, path, 0, out var counter) == 0 ? counter : 0;
    public bool Collect() => query != 0 && PdhCollectQueryData(query) == 0;

    public void Dispose()
    {
        if (query != 0) PdhCloseQuery(query);
        query = 0;
    }

    internal static List<(string Name, double Value)> Values(nint counter)
    {
        List<(string, double)> result = [];
        uint bytes = 0;
        const uint formatDouble = 0x200;
        if (counter == 0 || PdhGetFormattedCounterArrayW(counter, formatDouble, ref bytes, out _, 0) != 0x800007D2
            || bytes > 8 * 1024 * 1024) return result;
        var pointer = Marshal.AllocHGlobal((int)bytes);
        try
        {
            if (PdhGetFormattedCounterArrayW(counter, formatDouble, ref bytes, out var count, pointer) != 0)
                return result;
            var size = Marshal.SizeOf<Item>();
            for (int i = 0; i < count && (i + 1) * size <= bytes; i++)
            {
                var item = Marshal.PtrToStructure<Item>(pointer + i * size);
                if (item.Status <= 1 && item.Value >= 0 && Marshal.PtrToStringUni(item.Name) is { } name && name != "_Total")
                    result.Add((name, item.Value));
            }
            return result;
        }
        finally { Marshal.FreeHGlobal(pointer); }
    }

    [StructLayout(LayoutKind.Sequential)] private struct Item { public nint Name; public uint Status; public double Value; }
    [DllImport("pdh", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhOpenQueryW(string? source, nint data, out nint query);
    [DllImport("pdh", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhAddEnglishCounterW(nint query, string path, nint data, out nint counter);
    [DllImport("pdh")] private static extern uint PdhCollectQueryData(nint query);
    [DllImport("pdh", ExactSpelling = true)] private static extern uint PdhGetFormattedCounterArrayW(
        nint counter, uint format, ref uint size, out uint count, nint buffer);
    [DllImport("pdh")] private static extern uint PdhCloseQuery(nint query);
}
