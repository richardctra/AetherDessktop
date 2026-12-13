using AetherDesktop.Core.Launchpad;

namespace AetherDesktop.Core.Models;

public sealed record AppIdentity(string Key, string Name, string? Executable)
{
    public static AppIdentity Desktop(string path) =>
        new("exe:" + path, path[(path.LastIndexOf('\\') + 1)..^4], path);

    public static bool IsExecutable(string? path)
    {
        if (path is not { Length: >= 8 and <= 512 } || !char.IsAsciiLetter(path[0])
            || path[1..3] != @":\" || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || path[3..].IndexOfAny([':', '/', '"', '<', '>', '|', '?', '*']) >= 0
            || path.Any(char.IsControl)) return false;
        var parts = path[3..].Split('\\');
        return parts.All(p => p.Length > 0 && !p.EndsWith(' ') && !p.EndsWith('.'))
            && parts[^1].Length > 4;
    }
}

public sealed record RunningWindow(nint Handle, uint ProcessId, string Title, AppIdentity App, bool Minimized = false);
public sealed record DockItem(AppIdentity App, bool Pinned, IReadOnlyList<RunningWindow> Windows)
{
    public bool Running => Windows.Count > 0;
    public bool Multiple => Windows.Count > 1;
}

public sealed class DockLayout
{
    public const int Limit = 64;
    public static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;
    public IReadOnlyList<string> Pins { get; }

    public DockOptions Options { get; }

    public DockLayout(IEnumerable<string> paths, DockOptions? options = null)
    {
        Options = options ?? new DockOptions();
        Options.Validate();
        var pins = paths.ToArray();
        if (pins.Length > Limit || pins.Any(p => !AppIdentity.IsExecutable(p) && !CatalogApp.IsId(p))
            || pins.Distinct(Comparer).Count() != pins.Length)
            throw new InvalidDataException("Invalid dock layout.");
        Pins = Array.AsReadOnly(pins);
    }

    public DockLayout Remove(string path) => new(Pins.Where(p => !Comparer.Equals(path, p)), Options);

    public DockLayout Place(string path, int index)
    {
        var updated = Remove(path).Pins.ToList();
        updated.Insert(Math.Clamp(index, 0, updated.Count), path);
        return new(updated, Options);
    }

    public IReadOnlyList<DockItem> Compose(IEnumerable<RunningWindow> windows, Func<string, CatalogApp?>? resolve = null)
    {
        var groups = windows.DistinctBy(w => w.Handle).GroupBy(w => w.App.Key, Comparer)
            .ToDictionary(g => g.Key, g => g.ToArray(), Comparer);
        var result = new List<DockItem>();
        foreach (var path in Pins)
        {
            var catalog = CatalogApp.IsId(path) ? resolve?.Invoke(path) : null;
            var app = CatalogApp.IsId(path)
                ? new AppIdentity(catalog?.WindowKey ?? path, catalog?.Hit.Title ?? "", path)
                : AppIdentity.Desktop(path);
            // An executable pin belongs to one group. Keep additional profiles separate.
            if (!groups.Remove(app.Key, out var running))
            {
                var match = groups.Where(g => g.Value.Any(w => Comparer.Equals(w.App.Executable, catalog?.Executable ?? path)))
                    .OrderBy(g => g.Key, Comparer).FirstOrDefault();
                if (match.Key != null)
                {
                    groups.Remove(match.Key, out running);
                    app = app with { Key = match.Key };
                }
            }
            result.Add(new(app, true, running ?? []));
        }
        foreach (var group in groups.Values.OrderBy(g => g[0].App.Name, Comparer)
                     .ThenBy(g => g[0].App.Key, Comparer))
            result.Add(new(group[0].App, false, group));
        return result;
    }
}
