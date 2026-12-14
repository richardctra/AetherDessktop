using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.Recovery;

// This project never compiles the production Shell discovery code.
public static partial class ExplorerTaskbar
{
    [DllImport("user32", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowW(string? type, string title);

    public static ShellBar[] Snapshot()
    {
        var key = Environment.GetEnvironmentVariable("AETHER_LAB_TOKEN");
        if (!Guid.TryParseExact(key, "N", out _) ||
            !uint.TryParse(Environment.GetEnvironmentVariable("AETHER_LAB_PID"), out var owner)) return [];
        var bars = new List<ShellBar>();
        for (int i = 0; i < 2; i++)
        {
            var handle = FindWindowW(null, key + i);
            if (handle != 0 && GetWindowThreadProcessId(handle, out var id) != 0 && id == owner)
                bars.Add(new(handle, id, i == 0));
        }
        return bars.ToArray();
    }
}
