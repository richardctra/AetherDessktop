using System.Diagnostics;
using System.IO;
using AetherDesktop.Core.Personalization;
using AetherDesktop.Windows.Personalization;

namespace AetherDesktop.App.Modules.Personalization;

public sealed class WallpaperClient : IDisposable
{
    private readonly SemaphoreSlim gate = new(1);
    private Process? child;
    private Display? display;
    private bool disposed;
    public bool Running => child is { HasExited: false };

    public async Task<bool> UpdateAsync(Visuals visual)
    {
        await gate.WaitAsync();
        try
        {
            if (disposed) return false;
            var target = Displays.For(visual.Wallpaper);
            if (visual.Scene == 0 || display?.Pixels != target.Pixels || display?.Id != target.Id || !Running)
                Stop();
            if (visual.Scene == 0) return true;
            if (child == null)
            {
                var exe = Path.Combine(AppContext.BaseDirectory, "AetherDesktop.Wallpaper.exe");
                if (!File.Exists(exe)) exe = Path.Combine(AppContext.BaseDirectory, "Wallpaper", "AetherDesktop.Wallpaper.exe");
                var rect = target.Pixels;
                var info = new ProcessStartInfo(exe)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
                    ArgumentList = { "--desktop", Environment.ProcessId.ToString(), ((int)rect.Left).ToString(),
                        ((int)rect.Top).ToString(), ((int)rect.Width).ToString(), ((int)rect.Height).ToString() }
                };
                child = Process.Start(info) ?? throw new IOException();
                display = target;
            }
            await child.StandardInput.WriteLineAsync($"{visual.Scene} {visual.Speed} {(visual.Paused ? 1 : 0)}");
            using var timeout = new CancellationTokenSource(6000);
            if (await child.StandardOutput.ReadLineAsync(timeout.Token) == "ready") return true;
        }
        catch (Exception) { }
        finally { gate.Release(); }
        Stop();
        return false;
    }

    private void Stop()
    {
        var prior = child;
        child = null;
        display = null;
        if (prior == null) return;
        try { prior.StandardInput.Close(); }
        catch (Exception) { }
        prior.Dispose();
    }

    public void Dispose()
    {
        disposed = true;
        Stop();
    }
}
