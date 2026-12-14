using System.IO;
using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.Recovery;

public enum StartupState { Off, On, Previous, Unavailable }

public sealed class StartupShortcut(string folder, string executable)
{
    private const string Description = "AetherDesktop / --startup / v1";
    private readonly string path = Path.Combine(folder, "AetherDesktop.lnk");

    public static StartupShortcut ForUser() => new(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), Environment.ProcessPath ?? "");

    public StartupState Read() => Access(null);
    public StartupState Set(bool enabled) => Access(enabled);

    private StartupState Access(bool? change)
    {
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder) || !File.Exists(executable) ||
            Path.GetFileName(executable) is not ("AetherDesktop.exe" or "AetherDesktop.App.exe"))
            return StartupState.Unavailable;
        if (!File.Exists(path) && change != true) return StartupState.Off;
        object? shell = null, link = null;
        string? temporary = null;
        try
        {
            if (File.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                return StartupState.Unavailable;
            var type = Type.GetTypeFromProgID("WScript.Shell", true)!;
            shell = Activator.CreateInstance(type)!;
            bool exists = File.Exists(path);
            if (exists)
            {
                link = ((dynamic)shell).CreateShortcut(path);
                dynamic current = link;
                if (current.Description != Description || current.Arguments != "--startup")
                    return StartupState.Unavailable;
                bool same = string.Equals((string)current.TargetPath, executable, StringComparison.OrdinalIgnoreCase);
                if (change == null) return same ? StartupState.On : StartupState.Previous;
                if (!change.Value)
                {
                    File.Delete(path);
                    return StartupState.Off;
                }
                if (same) return StartupState.On;
                Marshal.ReleaseComObject(link);
                link = null;
            }
            temporary = Path.Combine(folder, $".AetherDesktop-{Guid.NewGuid():N}.lnk");
            link = ((dynamic)shell).CreateShortcut(temporary);
            dynamic shortcut = link;
            shortcut.TargetPath = executable;
            shortcut.WorkingDirectory = Path.GetDirectoryName(executable);
            shortcut.Arguments = "--startup";
            shortcut.Description = Description;
            shortcut.Save();
            File.Move(temporary, path, exists);
            return StartupState.On;
        }
        catch (Exception) { return StartupState.Unavailable; }
        finally
        {
            if (link != null) Marshal.ReleaseComObject(link);
            if (shell != null) Marshal.ReleaseComObject(shell);
            if (temporary != null)
            {
                try { File.Delete(temporary); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}
