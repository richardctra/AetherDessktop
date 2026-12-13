using System.Security.Cryptography;
using System.Text;
using AetherDesktop.Core.Search;

namespace AetherDesktop.Core.Launchpad;

public interface IApplicationCatalog
{
    Task<IReadOnlyDictionary<string, CatalogApp>> LoadAsync(CancellationToken token);
    CatalogApp? Lookup(string id);
}

public sealed record CatalogApp(SearchHit Hit, string? Executable = null)
{
    public string Id { get; } = "app:" + Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(Hit.Target.ToUpperInvariant())));
    public static bool IsId(string? key) => key is { Length: 68 } && key.StartsWith("app:", StringComparison.Ordinal)
        && key.AsSpan(4).IndexOfAnyExcept("0123456789ABCDEF") < 0;
    public string WindowKey => Hit.Target.StartsWith(@"shell:AppsFolder\", StringComparison.OrdinalIgnoreCase)
        ? "aumid:" + Hit.Target[17..] : Id;
}

public sealed record LaunchItem(string Id, string Name, string[] Children)
{
    public bool IsFolder() => Children.Length != 0;
    public static LaunchItem Single(string id) => new(id, "", []);
}

public sealed record LaunchpadLayout(int SchemaVersion, Shortcut Shortcut, LaunchItem[] Items)
{
    public static LaunchpadLayout Default => new(1, new(3, 76), []);
    public static bool ValidName(string? text) => text is { Length: > 0 and <= 36 } &&
        text.Trim().Length != 0 && !text.Any(char.IsControl);

    public bool Valid()
    {
        if (SchemaVersion != 1 || Shortcut == null || !Shortcut.IsLaunchpadKey() || Items == null) return false;
        var seen = new HashSet<string>();
        foreach (var item in Items)
        {
            if (item == null || item.Children == null || !seen.Add(item.Id)) return false;
            if (!item.IsFolder())
            {
                if (!CatalogApp.IsId(item.Id) || item.Name != "") return false;
            }
            else if (!Guid.TryParseExact(item.Id, "N", out _) || !ValidName(item.Name) ||
                     item.Children.Any(id => !CatalogApp.IsId(id) || !seen.Add(id))) return false;
        }
        return seen.Count <= 20000;
    }

    public LaunchpadLayout Include(IEnumerable<string> installed)
    {
        var existing = Items.SelectMany(i => i.IsFolder() ? i.Children : [i.Id]).ToHashSet();
        var added = installed.Where(existing.Add).Select(LaunchItem.Single).ToArray();
        return added.Length == 0 ? this : this with { Items = [.. Items, .. added] };
    }

    public LaunchpadLayout Move(string id, string target, bool after, string? folder = null)
    {
        if (id == target) return this;
        if (folder != null)
        {
            var parent = Items.FirstOrDefault(i => i.Id == folder);
            if (parent == null || !parent.Children.Contains(id) || !parent.Children.Contains(target)) return this;
            var list = parent.Children.ToList();
            list.Remove(id);
            list.Insert(list.IndexOf(target) + (after ? 1 : 0), id);
            return Replace(parent with { Children = list.ToArray() });
        }
        var moving = Items.FirstOrDefault(i => i.Id == id);
        if (moving == null || Items.All(i => i.Id != target)) return this;
        var root = Items.ToList();
        root.Remove(moving);
        root.Insert(root.FindIndex(i => i.Id == target) + (after ? 1 : 0), moving);
        return this with { Items = root.ToArray() };
    }

    public LaunchpadLayout Group(string id, string target, string name)
    {
        var source = Items.FirstOrDefault(i => i.Id == id);
        var anchor = Items.FirstOrDefault(i => i.Id == target);
        if (source == null || anchor == null || source.IsFolder() || !ValidName(name)) return this;
        var folder = anchor.IsFolder() ? anchor with { Children = [.. anchor.Children, id] }
            : new LaunchItem(Guid.NewGuid().ToString("N"), name.Trim(), id == target ? [id] : [target, id]);
        return this with { Items = Items.Where(i => i != source || id == target)
            .Select(i => i == anchor ? folder : i).ToArray() };
    }

    public LaunchpadLayout Rename(string id, string name)
    {
        var item = Items.FirstOrDefault(i => i.Id == id && i.IsFolder());
        return item != null && ValidName(name) ? Replace(item with { Name = name.Trim() }) : this;
    }

    public LaunchpadLayout Extract(string folder, string? child = null)
    {
        var root = Items.ToList();
        var index = root.FindIndex(i => i.Id == folder && i.IsFolder());
        if (index < 0) return this;
        var parent = root[index];
        if (child != null && !parent.Children.Contains(child)) return this;
        var keep = parent.Children.Where(id => child != null && id != child).ToArray();
        root.RemoveAt(index);
        if (keep.Length > 0) root.Insert(index++, parent with { Children = keep });
        root.InsertRange(index, parent.Children.Where(id => child == null || id == child).Select(LaunchItem.Single));
        return this with { Items = root.ToArray() };
    }

    private LaunchpadLayout Replace(LaunchItem item) =>
        this with { Items = Items.Select(i => i.Id == item.Id ? item : i).ToArray() };
}
