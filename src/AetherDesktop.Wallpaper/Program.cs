using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using AetherDesktop.Scenery;

namespace AetherDesktop.Wallpaper;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 6 || !int.TryParse(args[1], out int pid) || args[0] is not ("--desktop" or "--preview"))
            return 2;
        try
        {
            using var parent = Process.GetProcessById(pid);
            using var self = Process.GetCurrentProcess();
            if (parent.SessionId != self.SessionId || parent.HasExited) return 2;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var view = new SceneView();
            var preview = args[0] == "--preview";
            var host = preview ? 0 : DesktopLayer.Find();
            if (!preview && host == 0) return 3;
            var rect = args.Skip(2).Select(int.Parse).ToArray();
            if (rect[2] is < 1 or > 32768 || rect[3] is < 1 or > 16384) return 2;
            var point = new NativePoint { X = rect[0], Y = rect[1] };
            if (!preview && !ScreenToClient(host, ref point)) return 3;
            var parameters = new HwndSourceParameters("AetherDesktop Wallpaper")
            {
                ParentWindow = host, PositionX = point.X, PositionY = point.Y,
                Width = rect[2], Height = rect[3],
                WindowStyle = preview ? unchecked((int)0x90000000) : 0x50000000,
                ExtendedWindowStyle = 0x080000A0
            };
            using var source = new HwndSource(parameters) { RootVisual = view };
            source.Disposed += (_, _) => { if (!app.Dispatcher.HasShutdownStarted) app.Shutdown(); };
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (_, _) =>
            {
                if (parent.HasExited || !preview && (!IsWindow(host) || GetParent(source.Handle) != host))
                    app.Shutdown();
            };
            timer.Start();
            _ = Listen(app, view);
            return app.Run();
        }
        catch (Exception) { return 4; }
    }

    private static async Task Listen(Application app, SceneView view)
    {
        try
        {
            using var input = new StreamReader(Console.OpenStandardInput());
            using var output = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
            while (await input.ReadLineAsync().ConfigureAwait(false) is { } line)
            {
                if (line == "stop") break;
                var command = line.Split(' ');
                if (command.Length != 3 || !int.TryParse(command[0], out int scene) || scene is < 1 or > 3 ||
                    !int.TryParse(command[1], out int speed)) break;
                await app.Dispatcher.InvokeAsync(() => view.Configure(scene, speed, command[2] == "1"));
                await output.WriteLineAsync("ready").ConfigureAwait(false);
            }
        }
        catch (IOException) { }
        finally { if (!app.Dispatcher.HasShutdownStarted) _ = app.Dispatcher.InvokeAsync(() => app.Shutdown()); }
    }

    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [DllImport("user32")] private static extern bool ScreenToClient(nint window, ref NativePoint point);
    [DllImport("user32")] private static extern bool IsWindow(nint window);
    [DllImport("user32")] private static extern nint GetParent(nint window);
}

// Explorer's background host is an undocumented convention. Never place a fallback over desktop icons.
internal static class DesktopLayer
{
    public static nint Find()
    {
        var shell = GetShellWindow();
        if (shell == 0 || GetWindowThreadProcessId(shell, out var owner) == 0) return 0;
        bool Owned(nint window) => window != 0 && GetWindowThreadProcessId(window, out var pid) != 0 && pid == owner;
        nint result = 0;
        void Scan() => EnumWindows((top, _) =>
        {
            if (!Owned(top) || FindWindowExW(top, 0, "SHELLDLL_DefView", null) == 0) return true;
            var candidate = FindWindowExW(0, top, "WorkerW", null);
            if (!Owned(candidate) || FindWindowExW(candidate, 0, "SHELLDLL_DefView", null) != 0) return true;
            result = candidate;
            return false;
        }, 0);
        Scan();
        if (result == 0)
        {
            var manager = FindWindowExW(0, 0, "Progman", null);
            if (!Owned(manager)) return 0;
            SendMessageTimeoutW(manager, 0x052C, 0, 0, 2, 1000, out _);
            Scan();
        }
        return result;
    }
    private delegate bool Callback(nint handle, nint data);
    [DllImport("user32")] private static extern bool EnumWindows(Callback callback, nint data);
    [DllImport("user32")] private static extern nint GetShellWindow();
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint window, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint FindWindowExW(nint parent, nint after, string type, string? title);
    [DllImport("user32")] private static extern nint SendMessageTimeoutW(nint hwnd, uint message, nint w, nint l,
        uint flags, uint timeout, out nint result);
}
