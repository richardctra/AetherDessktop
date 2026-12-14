using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using AetherDesktop.Core.Models;

namespace AetherDesktop.Core.Personalization;

public sealed record Placement(string Display = "", int X = 50, int Y = 100)
{
    [JsonIgnore] public bool Valid => Display is { Length: <= 64 } && !Display.Any(char.IsControl)
        && X is >= 0 and <= 100 && Y is >= 0 and <= 100;
    public static double Offset(double span, double size, int percent) =>
        Math.Round(Math.Max(0, span - size) * Math.Clamp(percent, 0, 100) / 100);
}

public sealed record Visuals
{
    public Placement Dock { get; init; } = new();
    public Placement Bar { get; init; } = new("", 50, 0);
    public Placement Search { get; init; } = new("", 50, 35);
    public Placement Center { get; init; } = new("", 100, 0);
    public Placement Grid { get; init; } = new();
    public Placement Wallpaper { get; init; } = new();
    public int IconSize { get; init; } = 34;
    public int Radius { get; init; } = 21;
    public int BarHeight { get; init; } = 32;
    public int BarWidth { get; init; } = 100;
    public int Motion { get; init; } = 100;
    public int Scene { get; init; }
    public int Speed { get; init; } = 60;
    public bool Paused { get; init; }
    public Dictionary<string, string> Icons { get; init; } = [];
    public static string IconKey(string path) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant())));

    [JsonIgnore] public bool Valid => IconSize is >= 24 and <= 60 && Radius is >= 0 and <= 36 &&
        BarHeight is >= 28 and <= 52 && BarWidth is >= 40 and <= 100 && Motion is >= 0 and <= 125 &&
        Scene is >= 0 and <= 3 && Speed is >= 10 and <= 100 &&
        new[] { Dock, Bar, Search, Center, Grid, Wallpaper }.All(p => p?.Valid == true) &&
        Icons is { Count: <= 64 } && Icons.All(p => p.Key.Length == 64 && p.Key.All(char.IsAsciiHexDigit)
            && p.Value is { Length: > 0 and <= 131072 } && p.Value.StartsWith("iVBORw0KGgo", StringComparison.Ordinal));
}

public sealed record StyleProfile(string Name, string Theme, string Accent, int Opacity, Visuals Visual,
    DockOptions Dock, WidgetLayout Bar, int Version = 1)
{
    public static bool ValidName(string? name) => name is { Length: > 0 and <= 36 } && name.Trim() == name &&
        !name.Any(char.IsControl) && !name.StartsWith('@');
    [JsonIgnore] public bool Valid => Version == 1 && ValidName(Name) && Theme is "Dark" or "Light" &&
        DesktopSettings.Palette.Contains(Accent) && Opacity is >= 10 and <= 95 && Visual?.Valid == true &&
        Dock is { PreviewDelay: >= 200 and <= 1500 } && Bar?.Valid == true;

    public static StyleProfile Preset(int index)
    {
        var normal = new StyleProfile("Default", "Dark", DesktopSettings.Palette[0], 55,
            new(), new(), WidgetLayout.Defaults);
        static WidgetLayout Only(params WidgetKind[] kinds) => new(true,
            Enum.GetValues<WidgetKind>().Select(k => new WidgetOption(k, kinds.Contains(k))).ToArray(), 72);
        return index switch
        {
            0 => normal,
            1 => normal with { Name = "Productivity", Theme = "Light", Accent = DesktopSettings.Palette[1],
                Visual = new() { Motion = 50, Search = new("", 50, 20) }, Dock = new(Magnify: false, PreviewDelay: 300),
                Bar = Only(WidgetKind.Cpu, WidgetKind.Ram, WidgetKind.Network, WidgetKind.Clock) },
            2 => normal with { Name = "Minimal", Opacity = 36, Accent = DesktopSettings.Palette[2],
                Visual = new() { IconSize = 28, BarHeight = 28, Motion = 30, Radius = 14 },
                Dock = new(Magnify: false, Previews: false, AutoHide: true), Bar = Only(WidgetKind.Clock) },
            3 => normal with { Name = "Gamer", Opacity = 95, Accent = DesktopSettings.Palette[4],
                Visual = new() { Motion = 0, Paused = true },
                Dock = new(Magnify: false, Previews: false, AutoHide: true, Attention: false),
                Bar = Only(WidgetKind.Clock) with { Visible = false, Transparency = 0 } },
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
    }
}

public sealed record AppRule(string Path, string Profile);
public sealed record StyleBook(int Version, Visuals Current, StyleProfile[] Profiles, AppRule[] Rules)
{
    public static StyleBook Default => new(1, new(), [], []);
    public static string PresetKey(int i) => "@" + i;
    public StyleProfile? Find(string key) => key is "@0" or "@1" or "@2" or "@3"
        ? StyleProfile.Preset(key[1] - '0') : Profiles.FirstOrDefault(p => p.Name == key);
    [JsonIgnore] public bool Valid => Version == 1 && Current?.Valid == true &&
        Profiles is { Length: <= 32 } && Profiles.All(p => p?.Valid == true) &&
        Profiles.DistinctBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Count() == Profiles.Length &&
        Rules is { Length: <= 32 } && Rules.All(r => r != null && AppIdentity.IsExecutable(r.Path) && Find(r.Profile) != null)
        && Rules.DistinctBy(r => r.Path, StringComparer.OrdinalIgnoreCase).Count() == Rules.Length;

    public string? Match(IEnumerable<string> running)
    {
        var paths = running.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Rules.LastOrDefault(rule => paths.Contains(rule.Path))?.Profile;
    }

    public StyleBook Remove(string key) => this with
    {
        Profiles = Profiles.Where(p => p.Name != key).ToArray(),
        Rules = Rules.Where(r => r.Profile != key).ToArray()
    };
}
