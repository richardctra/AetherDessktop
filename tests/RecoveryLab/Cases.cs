global using Shortcut = AetherDesktop.Core.Search.Shortcut;
using System.Diagnostics;
using System.Runtime.InteropServices;
using AetherDesktop.Core.Recovery;
using AetherDesktop.Windows.Recovery;

namespace RecoveryLab;

internal static class Cases
{
    [DllImport("user32")] private static extern bool PostThreadMessageW(int id, uint message, nint w, nint l);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--watch", _, _]) return AetherDesktop.Recovery.Program.Main(args);
        if (args is ["--parent", var test]) return Parent(test);
        var key = Guid.NewGuid().ToString("N");
        Form Make(int index)
        {
            var form = new TestWindow { Text = key + index, ShowInTaskbar = false, Opacity = 0,
                StartPosition = FormStartPosition.Manual, Left = -20000, Top = -20000 };
            form.Show();
            return form;
        }

        using var armed = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\AetherLab-" + key);
        using var secondary = Make(1);
        foreach (var scenario in new[] { "normal", "exit", "stall", "hotkey", "restart" })
        {
            using var initial = Make(0);
            Form? replacement = null;
            var info = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true,
                ArgumentList = { "--parent", scenario } };
            info.Environment["AETHER_LAB_TOKEN"] = key;
            info.Environment["AETHER_LAB_PID"] = Environment.ProcessId.ToString();
            using var parent = Process.Start(info)!;
            bool sawHidden = false;
            var timer = Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < 16000)
            {
                Application.DoEvents();
                if (replacement == null && !ExplorerTaskbar.IsWindowVisible(initial.Handle) &&
                    !ExplorerTaskbar.IsWindowVisible(secondary.Handle))
                {
                    sawHidden = true;
                    if (scenario == "restart" && armed.WaitOne(0))
                    {
                        initial.Close();
                        replacement = Make(0);
                    }
                }
                if (parent.HasExited && ExplorerTaskbar.IsWindowVisible(secondary.Handle)) break;
                Thread.Sleep(20);
            }
            bool visible = ExplorerTaskbar.IsWindowVisible(secondary.Handle) &&
                ExplorerTaskbar.IsWindowVisible((replacement ?? initial).Handle);
            bool success = sawHidden && parent.HasExited && visible && parent.ExitCode == (scenario == "exit" ? 11 : 0)
                && (scenario != "restart" || replacement != null);
            Console.WriteLine($"{scenario} hidden={sawHidden} restored={visible} exit={(parent.HasExited ? parent.ExitCode : -1)} replaced={replacement != null} passed={success}");
            replacement?.Dispose();
            if (!success) return 1;
            Thread.Sleep(300);
        }
        return 0;
    }

    private static int Parent(string test)
    {
        using var client = new RecoveryClient();
        using var stopped = new ManualResetEventSlim();
        client.Lost += _ => stopped.Set();
        if (client.ConnectAsync(RecoveryPolicy.DefaultKey).GetAwaiter().GetResult() != Reply.Ok) return 2;
        if (!client.ArmAsync().GetAwaiter().GetResult()) return 3;
        if (test == "restart")
        {
            // Only replace the test window after both processes agreed that the lease is active.
            using var armed = EventWaitHandle.OpenExisting(@"Local\AetherLab-" + Environment.GetEnvironmentVariable("AETHER_LAB_TOKEN"));
            armed.Set();
        }
        if (test == "exit") Environment.Exit(11);
        if (test == "normal")
        {
            if (!client.ReleaseAsync().GetAwaiter().GetResult()) return 4;
            client.SendAsync(Pulse.Stop).GetAwaiter().GetResult();
            return 0;
        }
        if (test == "hotkey")
        {
            using var watcher = Process.GetProcessesByName("AetherDesktop.Recovery")
                .Single(p => p.Id != Environment.ProcessId && p.MainModule?.FileName == Environment.ProcessPath &&
                    p.Id.ToString() != Environment.GetEnvironmentVariable("AETHER_LAB_PID"));
            var thread = watcher.Threads.Cast<ProcessThread>().MinBy(t => t.StartTime)!;
            if (!PostThreadMessageW(thread.Id, 0x312, 0x5341, 0x520003)) return 5;
        }
        return stopped.Wait(test == "stall" ? 11000 : 4500) ? 0 : 6;
    }

    private sealed class TestWindow : Form
    {
        protected override bool ShowWithoutActivation => true;
    }
}
