using System.Globalization;

namespace AetherDesktop.Core.Models;

public sealed record DesktopSettings
{
    public const int CurrentSchema = 2;
    public static IReadOnlyList<string> Palette { get; } =
        Array.AsReadOnly(["#818CF8", "#60B5FF", "#37D4B3", "#FFB163", "#F382AF", "#B897FF"]);

    public int SchemaVersion { get; init; } = CurrentSchema;
    public string Language { get; init; } = "pt-BR";
    public string Theme { get; init; } = "Dark";
    public string Accent { get; init; } = Palette[0];
    public int Opacity { get; init; } = 55;

    public static DesktopSettings Defaults(CultureInfo system) =>
        new() { Language = system.TwoLetterISOLanguageName == "pt" ? "pt-BR" : "en-US" };

    public void Validate()
    {
        if (SchemaVersion != CurrentSchema || Language is not ("en-US" or "pt-BR")
            || Theme is not ("Dark" or "Light") || !Palette.Contains(Accent) || Opacity is < 10 or > 95)
            throw new InvalidDataException("Invalid desktop settings.");
    }
}
