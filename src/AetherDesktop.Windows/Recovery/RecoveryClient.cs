using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using AetherDesktop.Core.Recovery;
using AetherDesktop.Core.Search;
using Microsoft.Win32.SafeHandles;

namespace AetherDesktop.Windows.Recovery;

public sealed class RecoveryClient : IDisposable
{
    private readonly SemaphoreSlim serial = new(1);
    private NamedPipeServerStream? pipe;
    private Process? watcher;
    private ShellBar[] lease = [];
    private volatile bool stopping;
    private readonly object sync = new();
    private int lost;
    public event Action<RecoveryExit>? Lost;
    public bool Connected => !stopping && Volatile.Read(ref lost) == 0 && pipe?.IsConnected == true;
    public bool Armed { get { lock (sync) return lease.Length != 0; } }

    public async Task<Reply> ConnectAsync(Shortcut key)
    {
        try
        {
            var name = Guid.NewGuid().ToString("N");
            pipe = new NamedPipeServerStream("AetherDesktop-" + name, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            var file = Path.Combine(AppContext.BaseDirectory, "AetherDesktop.Recovery.exe");
            if (File.Exists(Path.Combine(AppContext.BaseDirectory, "AetherDesktop.App.runtimeconfig.json")))
                file = Path.Combine(AppContext.BaseDirectory, "Recovery", "AetherDesktop.Recovery.exe");
            if (!File.Exists(file)) throw new FileNotFoundException();
            watcher = Process.Start(new ProcessStartInfo(file)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(file)!,
                ArgumentList = { "--watch", Environment.ProcessId.ToString(), name }
            }) ?? throw new InvalidOperationException();
            watcher.Exited += WatcherExited;
            watcher.EnableRaisingEvents = true;
            using var timeout = new CancellationTokenSource(6000);
            await pipe.WaitForConnectionAsync(timeout.Token).ConfigureAwait(false);
            if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var client) || client != watcher.Id)
                throw new InvalidDataException();
            return await SendAsync(Pulse.Shortcut, key).ConfigureAwait(false);
        }
        catch (Exception) { Fail(RecoveryExit.Invalid); return Reply.NotReady; }
    }

    private void WatcherExited(object? sender, EventArgs args)
    {
        if (stopping) return;
        var reason = RecoveryExit.ParentLost;
        try { if (sender is Process p) reason = (RecoveryExit)p.ExitCode; }
        catch (InvalidOperationException) { }
        Fail(reason);
    }

    private RecoveryExit DisconnectReason()
    {
        try
        {
            if (watcher != null && watcher.WaitForExit(250))
                return (RecoveryExit)watcher.ExitCode;
        }
        catch (InvalidOperationException) { }
        return RecoveryExit.ParentLost;
    }

    private void Fail(RecoveryExit reason)
    {
        if (stopping || Interlocked.Exchange(ref lost, 1) != 0) return;
        pipe?.Dispose();
        RestoreLease();
        Lost?.Invoke(reason);
    }

    public async Task<Reply> SendAsync(Pulse command, Shortcut? key = null)
    {
        await serial.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!Connected || pipe == null) return Reply.NotReady;
            var packet = new byte[] { (byte)command, (byte)(key?.Modifiers ?? 0), (byte)(key?.Key ?? 0) };
            using var timeout = new CancellationTokenSource(2500);
            await pipe.WriteAsync(packet, timeout.Token).ConfigureAwait(false);
            if (command == Pulse.Stop) return Reply.Ok;
            await pipe.ReadExactlyAsync(packet.AsMemory(0, 1), timeout.Token).ConfigureAwait(false);
            return (Reply)packet[0];
        }
        catch (Exception) { Fail(DisconnectReason()); return Reply.NotReady; }
        finally { serial.Release(); }
    }

    public async Task<bool> ArmAsync()
    {
        if (Armed || !Connected) return false;
        var bars = ExplorerTaskbar.Snapshot();
        if (!ExplorerTaskbar.Visible(bars) || TaskbarVisibility.AutoHideEnabled()) return false;
        if (await SendAsync(Pulse.Arm).ConfigureAwait(false) != Reply.Ok) return false;
        lock (sync)
        {
            if (!Connected || stopping || watcher == null || watcher.HasExited) return false;
            lease = bars;
            if (!TaskbarVisibility.TryHide(bars)) return false;
        }
        await Task.Delay(180).ConfigureAwait(false);
        return Connected && Intact();
    }

    public bool Intact()
    {
        lock (sync)
            return lease.Length > 0 && lease.SequenceEqual(ExplorerTaskbar.Snapshot()) &&
                lease.All(bar => !ExplorerTaskbar.IsWindowVisible(bar.Handle));
    }

    private bool RestoreLease()
    {
        lock (sync)
        {
            if (lease.Length == 0) return true;
            if (!ExplorerTaskbar.Restore(true)) return false;
            lease = [];
            return true;
        }
    }

    public async Task<bool> ReleaseAsync()
    {
        var ok = await Task.Run(RestoreLease).ConfigureAwait(false);
        if (Connected) await SendAsync(Pulse.Release).ConfigureAwait(false);
        return ok;
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (stopping) return;
            stopping = true;
        }
        RestoreLease();
        pipe?.Dispose();
        watcher?.Dispose();
    }

    [DllImport("kernel32")] private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint pid);
}
