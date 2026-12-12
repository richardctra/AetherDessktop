using System.Windows;
using System.Windows.Media;
using AetherDesktop.Core.Models;

namespace AetherDesktop.App.Themes;

public sealed class ThemeManager(ResourceDictionary resources)
{
    private readonly ResourceDictionary language = new();
    private readonly ResourceDictionary theme = new();
    private DesktopSettings? previous;

    public void Apply(DesktopSettings settings)
    {
        if (previous is null)
        {
            resources.MergedDictionaries.Add(language);
            resources.MergedDictionaries.Add(theme);
        }
        if (previous?.Language != settings.Language)
            language.Source = Source($"Resources/{settings.Language}.xaml");
        if (previous?.Theme != settings.Theme)
            theme.Source = Source($"Themes/{settings.Theme}.xaml");
        if (previous?.Accent != settings.Accent || previous?.Theme != settings.Theme)
        {
            var color = (Color)ColorConverter.ConvertFromString(settings.Accent);
            resources["Accent"] = new SolidColorBrush(color);
            resources["Tint"] = new SolidColorBrush(color) { Opacity = settings.Theme == "Dark" ? .19 : .25 };
            resources["Highlight"] = resources["Accent"];
            if (settings.Theme == "Light")
                resources["Highlight"] = new SolidColorBrush(Color.FromRgb((byte)(color.R * .50),
                    (byte)(color.G * .50), (byte)(color.B * .50)));
        }
        var panel = settings.Theme == "Dark" ? Color.FromRgb(17, 19, 43) : Colors.White;
        resources["Glass"] = new SolidColorBrush(panel) { Opacity = settings.Opacity / 100d };
        previous = settings;
    }

    private static Uri Source(string file) => new($"/AetherDesktop.App;component/{file}", UriKind.Relative);
}

