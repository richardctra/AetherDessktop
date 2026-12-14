namespace AetherDesktop.Core.Search;

public sealed record Shortcut(int Modifiers, int Key)
{
    public static Shortcut Default => new(1, 32);
    public bool IsValid() => this == Default || Modifiers is 3 or 5 or 6 or 7 &&
        Key is 32 or >= 65 and <= 90 && !(Modifiers == 3 && Key is 67 or 68 or 71 or 76 or 82);
    public static Shortcut DockDefault => new(3, 68);
    public bool IsDockKey() => this == DockDefault || this != Default && IsValid();
    public static Shortcut CenterDefault => new(3, 67);
    public bool IsCenterKey() => this == CenterDefault || this != Default && IsValid();
    public bool IsLaunchpadKey() => this == new Shortcut(3, 76) || this != Default && IsValid();
    public override string ToString() => ((Modifiers & 2) != 0 ? "Ctrl + " : "") +
        ((Modifiers & 1) != 0 ? "Alt + " : "") + ((Modifiers & 4) != 0 ? "Shift + " : "") +
        (Key == 32 ? "Space" : ((char)Key).ToString());
}

public sealed record SearchOptions(int SchemaVersion, Shortcut Shortcut, bool Remember)
{
    public static SearchOptions Default => new(1, Shortcut.Default, false);
}

public sealed record SearchHistory(int SchemaVersion, string[] Queries, Dictionary<string, int> Usage)
{
    public static SearchHistory Empty => new(1, [], []);
    public SearchHistory Record(string text, SearchHit hit)
    {
        if (hit.Kind is ResultKind.Web or ResultKind.Restart or ResultKind.Sleep or ResultKind.Shutdown or ResultKind.Recent)
            return this;
        var usage = new Dictionary<string, int>(Usage);
        if (hit.Kind == ResultKind.App)
        {
            usage[hit.Target] = Math.Min(10000, usage.GetValueOrDefault(hit.Target) + 1);
            if (usage.Count > 100) usage.Remove(usage.MinBy(p => p.Value).Key);
        }
        return new(1, Queries.Prepend(text).Distinct(StringComparer.OrdinalIgnoreCase).Take(20).ToArray(), usage);
    }
}
