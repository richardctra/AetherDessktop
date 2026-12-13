using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using AetherDesktop.Core.Search;

namespace AetherDesktop.Windows.Search;

public static class SearchActions
{
    private static readonly HashSet<string> Documents = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".pdf", ".docx", ".xlsx", ".pptx", ".rtf", ".csv", ".png", ".jpg", ".jpeg", ".webp",
        ".bmp", ".gif", ".mp3", ".wav", ".mp4", ".mkv", ".flac", ".md", ".log", ".json"
    };

    public static bool RevealOnly(SearchHit hit) =>
        hit.Kind == ResultKind.File && !Documents.Contains(Path.GetExtension(hit.Target));

    public static bool Open(SearchHit hit, bool reveal, bool confirmed)
    {
        if (hit.Kind is ResultKind.Restart or ResultKind.Shutdown or ResultKind.Sleep)
        {
            if (!confirmed) return false;
            if (hit.Kind == ResultKind.Sleep) return SetSuspendState(false, false, false);
            var command = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"))
                { UseShellExecute = false, CreateNoWindow = true };
            command.ArgumentList.Add(hit.Kind == ResultKind.Restart ? "/r" : "/s");
            command.ArgumentList.Add("/t");
            command.ArgumentList.Add("0");
            using var task = Process.Start(command);
            return task != null && task.WaitForExit(4000) && task.ExitCode == 0;
        }
        if (hit.Kind == ResultKind.File && File.Exists(hit.Target) && (reveal || RevealOnly(hit)))
        {
            var explorer = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.Windows), "explorer.exe")) { UseShellExecute = false };
            explorer.Arguments = "/select,\"" + hit.Target + "\"";
            Process.Start(explorer)?.Dispose();
            return true;
        }
        var allowed = hit.Kind switch
        {
            ResultKind.App => hit.Target.StartsWith(@"shell:AppsFolder\", StringComparison.Ordinal)
                || hit.Target.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(hit.Target),
            ResultKind.File => File.Exists(hit.Target) && !RevealOnly(hit),
            ResultKind.Folder => Directory.Exists(hit.Target),
            ResultKind.Setting => hit.Target.StartsWith("ms-settings:", StringComparison.Ordinal),
            ResultKind.Web => hit.Target.StartsWith("https://www.google.com/search?q=", StringComparison.Ordinal),
            _ => false
        };
        if (!allowed) return false;
        Process.Start(new ProcessStartInfo(hit.Target) { UseShellExecute = true })?.Dispose();
        return true;
    }

    [DllImport("powrprof", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool SetSuspendState([MarshalAs(UnmanagedType.U1)] bool hibernate,
        [MarshalAs(UnmanagedType.U1)] bool force, [MarshalAs(UnmanagedType.U1)] bool disableWake);
}
