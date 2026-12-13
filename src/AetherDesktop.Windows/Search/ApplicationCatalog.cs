using System.IO;
using System.Runtime.InteropServices;
using AetherDesktop.Core.Search;

namespace AetherDesktop.Windows.Search;

public sealed class ApplicationCatalog : ISearchProvider
{
    private readonly SemaphoreSlim gate = new(1);
    private SearchHit[] cached = [];
    private long refresh;
    public IReadOnlyList<SearchHit> Applications => cached;

    public async Task<IReadOnlyList<SearchHit>> FindAsync(SearchQuery query, CancellationToken token)
    {
        if (query.Filter is not (null or ResultKind.App)) return [];
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (Environment.TickCount64 >= refresh)
            {
                var apps = new List<SearchHit>();
                try { ReadShellApps(apps, token); }
                catch (Exception e) when (e is not OperationCanceledException) { }
                if (apps.Count == 0)
                {
                    foreach (var folder in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
                    {
                        var root = Environment.GetFolderPath(folder);
                        if (!Directory.Exists(root)) continue;
                        var options = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true,
                            MaxRecursionDepth = 6, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden };
                        foreach (var file in Directory.EnumerateFiles(root, "*.lnk", options))
                        {
                            token.ThrowIfCancellationRequested();
                            apps.Add(new(ResultKind.App, Path.GetFileNameWithoutExtension(file), file));
                        }
                    }
                }
                cached = apps.ToArray();
                refresh = Environment.TickCount64 + 120000;
            }
            return cached;
        }
        finally { gate.Release(); }
    }

    private static void ReadShellApps(List<SearchHit> apps, CancellationToken token)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!;
        dynamic? folder = null, items = null;
        try
        {
            folder = shell.NameSpace("shell:AppsFolder");
            items = folder!.Items();
            int count = items.Count;
            for (int i = 0; i < count; i++)
            {
                token.ThrowIfCancellationRequested();
                dynamic? entry = null;
                try
                {
                    entry = items.Item(i);
                    if (entry == null) continue;
                    string? name = entry.Name, id = entry.Path;
                    if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(id))
                        apps.Add(new(ResultKind.App, name, @"shell:AppsFolder\" + id));
                }
                catch (COMException) { }
                finally { if (entry != null) Marshal.ReleaseComObject(entry); }
            }
        }
        finally
        {
            if (items != null) Marshal.ReleaseComObject(items);
            if (folder != null) Marshal.ReleaseComObject(folder);
            Marshal.ReleaseComObject(shell);
        }
    }
}
