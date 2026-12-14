using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using AetherDesktop.Core.Recovery;
using AetherDesktop.Core.Search;
using AetherDesktop.Windows.Recovery;
using Microsoft.Win32.SafeHandles;

namespace AetherDesktop.Recovery;

internal static class Program
{
    private static int hotkey;
    private static Shortcut? active;
    private static ShellBar[] baseline = [];
    private static readonly RecoveryPolicy Policy = new(Environment.TickCount64);

    internal static int Main(string[] args)
    {
        if (args is ["--restore-taskbar"]) return ExplorerTaskbar.Restore() ? 0 : 1;
        if (args is not ["--watch", var id, var name] || !int.TryParse(id, out int pid) || pid <= 0 ||
            !Guid.TryParseExact(name, "N", out _)) return (int)RecoveryExit.Invalid;
        try
        {
            using var parent = Process.GetProcessById(pid);
            using var self = Process.GetCurrentProcess();
            if (parent.SessionId != self.SessionId || parent.HasExited) return (int)RecoveryExit.Invalid;
            using var pipe = new NamedPipeClientStream(".", "AetherDesktop-" + name, PipeDirection.InOut,
                PipeOptions.CurrentUserOnly | PipeOptions.Asynchronous);
            pipe.Connect(4000);
            if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var server) || server != pid)
                return (int)RecoveryExit.Invalid;
            return (int)Watch(parent, pipe);
        }
        catch (Exception) { return (int)RecoveryExit.ParentLost; }
        finally
        {
            if (Policy.Armed) ExplorerTaskbar.Restore(true);
            if (hotkey != 0) UnregisterHotKey(0, hotkey);
        }
    }

    private static RecoveryExit Watch(Process parent, NamedPipeClientStream pipe)
    {
        var request = new byte[3];
        while (true)
        {
            var read = pipe.ReadExactlyAsync(request).AsTask();
            var wait = read.IsCompleted ? null : ((IAsyncResult)read).AsyncWaitHandle;
            try
            {
                while (true)
                {
                    bool emergency = false;
                    while (PeekMessageW(out var message, 0, 0x0312, 0x0312, 1))
                        if (hotkey != 0 && message.Id == 0x0312 && message.WParam == hotkey) emergency = true;
                    var reason = Policy.Check(Environment.TickCount64, !parent.HasExited, emergency,
                        !Policy.Armed || baseline.SequenceEqual(ExplorerTaskbar.Snapshot()));
                    if (reason.HasValue)
                    {
                        if (emergency) ExplorerTaskbar.Restore();
                        return reason.Value;
                    }
                    if (read.IsCompleted) break;
                    MsgWaitForMultipleObjectsEx(1, [wait!.SafeWaitHandle.DangerousGetHandle()], 750, 0x0080, 4);
                }
                read.GetAwaiter().GetResult();
            }
            finally { wait?.Dispose(); }

            var command = (Pulse)request[0];
            bool success = command switch
            {
                Pulse.Shortcut => SetKey(new(request[1], request[2])),
                Pulse.Arm => !Policy.Armed && ExplorerTaskbar.Visible(baseline = ExplorerTaskbar.Snapshot()),
                Pulse.Release => !Policy.Armed || ExplorerTaskbar.Restore(true),
                _ => true
            };
            var reply = Policy.Receive(command, Environment.TickCount64, success);
            if (command == Pulse.Stop) return RecoveryExit.Clean;
            using var deadline = new CancellationTokenSource(1200);
            pipe.WriteAsync(new byte[] { (byte)reply }, deadline.Token).AsTask().GetAwaiter().GetResult();
        }
    }

    private static bool SetKey(Shortcut key)
    {
        if (!RecoveryPolicy.Valid(key)) return false;
        if (key == active) return true;
        int next = hotkey == 0x5341 ? 0x5342 : 0x5341;
        if (!RegisterHotKey(0, next, key.Modifiers | 0x4000, key.Key)) return false;
        if (hotkey != 0) UnregisterHotKey(0, hotkey);
        hotkey = next;
        active = key;
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public nint Handle;
        public uint Id;
        public nint WParam, LParam;
        public uint Time;
        public int X, Y;
        public uint Private;
    }
    [DllImport("kernel32")] private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint pid);
    [DllImport("user32")] private static extern bool RegisterHotKey(nint window, int id, int modifiers, int key);
    [DllImport("user32")] private static extern bool UnregisterHotKey(nint window, int id);
    [DllImport("user32")] private static extern bool PeekMessageW(out Message message, nint hwnd, uint min, uint max, uint flags);
    [DllImport("user32")] private static extern uint MsgWaitForMultipleObjectsEx(uint count, nint[] handles,
        uint timeout, uint mask, uint flags);
}
