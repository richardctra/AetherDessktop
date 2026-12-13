using System.Globalization;
using AetherDesktop.App.Modules.ControlCenter;
using AetherDesktop.Windows.ControlCenter;
using AetherDesktop.App.Modules.Search;
using AetherDesktop.App.Modules.Launchpad;
using AetherDesktop.Infrastructure.Launchpad;
using AetherDesktop.Windows.Search;
using AetherDesktop.Windows.Launchpad;
using AetherDesktop.Infrastructure.Search;
using System.IO;
using System.Windows;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.App.Modules.Dock;
using AetherDesktop.App.Modules.MenuBar;
using AetherDesktop.Windows.Shell;
using AetherDesktop.Windows.WindowManagement;
using AetherDesktop.App.Themes;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace AetherDesktop.App;

public partial class App : Application
{
    private Mutex? instance;
    private ServiceProvider? services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instance = new Mutex(false, @"Local\AetherDesktop-6f41bd60-8d29-4046-a48e-6a16b82c6214", out var first);
        if (!first)
        {
            Shutdown();
            return;
        }

        var system = CultureInfo.CurrentUICulture;
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AetherDesktop");
        var theme = new ThemeManager(Resources);
        theme.Apply(DesktopSettings.Defaults(system));
        try
        {
            try
            {
                Log.Logger = new LoggerConfiguration()
                    .WriteTo.File(Path.Combine(root, "logs", "aether-.log"), rollingInterval: RollingInterval.Day,
                        fileSizeLimitBytes: 524288, rollOnFileSizeLimit: true, retainedFileCountLimit: 5,
                        buffered: true, flushToDiskInterval: TimeSpan.FromSeconds(5))
                    .CreateLogger();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A read-only profile must still be able to display the settings.
            }

            services = new ServiceCollection()
                .AddSingleton(system)
                .AddSingleton(theme)
                .AddSingleton(Log.Logger)
                .AddSingleton<ISettingsStore>(new JsonSettingsStore(root, system))
                .AddSingleton<IDesktopWindows, DesktopWindows>()
                .AddSingleton<IDockStore>(new JsonDockStore(root))
                .AddSingleton<IconService>()
                .AddSingleton<WindowEvents>()
                .AddSingleton<DockViewModel>()
                .AddSingleton<DockWindow>()
                .AddSingleton<IWidgetStore>(new JsonWidgetStore(root))
                .AddSingleton<MenuBarViewModel>()
                .AddSingleton<MenuBarWindow>()
                .AddSingleton<Connections>()
                .AddSingleton<AudioService>()
                .AddSingleton<AudioDeviceService>()
                .AddSingleton<BrightnessService>()
                .AddSingleton<ControlCenterViewModel>()
                .AddSingleton<ControlCenterWindow>()
                .AddSingleton<SettingsViewModel>()
                .AddSingleton<SettingsWindow>()
                .AddSingleton<LaunchpadIcons>()
                .AddSingleton<ApplicationCatalog>()
                .AddSingleton<AetherDesktop.Core.Launchpad.IApplicationCatalog>(sp => sp.GetRequiredService<ApplicationCatalog>())
                .AddSingleton<FileSearch>()
                .AddSingleton(new SearchStore(root))
                .AddSingleton<SearchViewModel>()
                .AddSingleton<SearchWindow>()
                .AddSingleton(new LaunchpadStore(root))
                .AddSingleton<LaunchpadViewModel>()
                .AddSingleton<LaunchpadWindow>()
                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

            var model = services.GetRequiredService<SettingsViewModel>();
            await model.InitializeAsync();
            var settings = services.GetRequiredService<SettingsWindow>();
            MainWindow = settings;
            var dockModel = services.GetRequiredService<DockViewModel>();
            await dockModel.InitializeAsync();
            var dock = services.GetRequiredService<DockWindow>();
            var widgets = services.GetRequiredService<MenuBarViewModel>();
            await widgets.InitializeAsync();
            var bar = services.GetRequiredService<MenuBarWindow>();
            settings.AttachBar(bar, widgets);
            settings.AttachDock(dock, dockModel);
            var search = services.GetRequiredService<SearchViewModel>();
            await search.InitializeAsync();
            var finder = services.GetRequiredService<SearchWindow>();
            settings.AttachSearch(finder, search);
            dock.SearchRequested += finder.Toggle;
            var launcher = services.GetRequiredService<LaunchpadViewModel>();
            await launcher.InitializeAsync();
            settings.AttachLaunchpad(launcher, services.GetRequiredService<LaunchpadWindow>);
            settings.AttachCenter(services.GetRequiredService<ControlCenterViewModel>(), services.GetRequiredService<ControlCenterWindow>);
            bar.Attach();
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow.Show();
            dock.Show();
        }
        catch (Exception error)
        {
            Log.Fatal("Startup failed {ErrorType}", error.GetType().Name);
            MessageBox.Show((string)Resources["StartError"], "AetherDesktop", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        services?.Dispose();
        Log.CloseAndFlush();
        instance?.Dispose();
        base.OnExit(e);
    }
}
