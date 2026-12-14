using AetherDesktop.App.Modules.Dock;
using AetherDesktop.App.Modules.Personalization;
using AetherDesktop.Infrastructure.Personalization;
using AetherDesktop.Windows.Personalization;
using AetherDesktop.App.Modules.Launchpad;
using AetherDesktop.Core.Launchpad;
using AetherDesktop.Infrastructure.Launchpad;
using AetherDesktop.Windows.Launchpad;
using AetherDesktop.App.Modules.Search;
using AetherDesktop.Core.Search;
using AetherDesktop.Infrastructure.Search;
using AetherDesktop.Windows.Search;
using AetherDesktop.App.Modules.MenuBar;
using AetherDesktop.App.Modules.Recovery;
using AetherDesktop.Core.Recovery;
using AetherDesktop.Windows.Recovery;
using AetherDesktop.App.Modules.ControlCenter;
using AetherDesktop.Windows.ControlCenter;
using System.Windows.Controls.Primitives;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Windows.Shell;
using AetherDesktop.Windows.WindowManagement;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.App.Themes;
using AetherDesktop.Infrastructure.Configuration;
using Serilog;
using Xunit;

namespace AetherDesktop.Integration.Tests;

public class WindowTests
{
    [Fact]
    public async Task WpfSettingsRoundTrip()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("/AetherDesktop.App;component/Themes/Controls.xaml", UriKind.Relative)
                });
                var dispatcher = Dispatcher.CurrentDispatcher;
                dispatcher.InvokeAsync(async () =>
                {
                    try
                    {
                        await ExerciseWindow(app);
                        completion.TrySetResult();
                    }
                    catch (Exception ex) { completion.TrySetException(ex); }
                    finally { app.Shutdown(); }
                });
                Dispatcher.Run();
            }
            catch (Exception ex) { completion.TrySetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(240), TestContext.Current.CancellationToken);
    }

    private static async Task ExerciseWindow(Application app)
    {
        var root = Directory.CreateTempSubdirectory("AetherWpf-");
        try
        {
            var pt = CultureInfo.GetCultureInfo("pt-BR");
            var store = new JsonSettingsStore(root.FullName, pt);
            var theme = new ThemeManager(app.Resources);
            var model = new SettingsViewModel(store, theme, pt, Log.Logger);
            await model.InitializeAsync();
            var window = new SettingsWindow(model)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -20000, Top = -20000, ShowInTaskbar = false, ShowActivated = false,
                Width = 936, Height = 646
            };
            using var hooks = new WindowEvents();
            var desktop = new TestWindows();
            var dockStore = new JsonDockStore(root.FullName);
            var catalog = new SystemApps();
            var iconService = new IconService();
            var launcherIcons = new LaunchpadIcons(iconService);
            using var dockModel = new DockViewModel(desktop, dockStore, hooks, iconService, Log.Logger, catalog, launcherIcons);
            await dockModel.InitializeAsync();
            var dock = new DockWindow(dockModel);
            using var widgets = new MenuBarViewModel(new JsonWidgetStore(root.FullName), model, Log.Logger);
            await widgets.InitializeAsync();
            var bar = new MenuBarWindow(widgets, window)
            {
                Left = -20000, Top = -20000, Width = 1280, ShowActivated = false, IsHitTestVisible = false
            };
            using var finder = new SearchViewModel(model, new SearchStore(root.FullName), new ApplicationCatalog(),
                new FileSearch([root.FullName], false));
            await finder.InitializeAsync();
            var search = new SearchWindow(finder)
            {
                Left = -20000, Top = -20000, ShowActivated = false, IsHitTestVisible = false
            };
            window.AttachSearch(search, finder);
            window.AttachBar(bar, widgets);
            window.AttachDock(dock, dockModel);
            var padStore = new LaunchpadStore(root.FullName);
            using var launcher = new LaunchpadViewModel(catalog, launcherIcons, dockModel, padStore, model);
            await launcher.InitializeAsync();
            var pad = new LaunchpadWindow(launcher)
            {
                Left = -20000, Top = -20000, Width = 1080, Height = 650,
                ShowActivated = false, IsHitTestVisible = false
            };
            window.AttachLaunchpad(launcher, () => pad);
            using var center = new ControlCenterViewModel(model, widgets, new(), new(), new(), new());
            var panel = new ControlCenterWindow(center)
            {
                Left = -20000, Top = -20000, ShowActivated = false, IsHitTestVisible = false, Topmost = false
            };
            window.AttachCenter(center, () => panel);
            var startup = new StartupShortcut(root.FullName, Path.Combine(AppContext.BaseDirectory, "AetherDesktop.App.exe"));
            using var recovery = new RecoveryViewModel(model, startup, new StartupGuard(root.FullName), false);
            window.AttachRecovery(recovery);
            using var studio = new StudioViewModel(new StyleStore(root.FullName), model, dockModel, widgets,
                finder, launcher, center, recovery);
            window.AttachStudio(studio);
            await studio.InitializeAsync();
            window.Left = -20000;
            window.Top = -20000;
            window.Show();
            dock.IsHitTestVisible = false;
            dock.Opacity = 0;
            dock.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            if (Environment.GetEnvironmentVariable("AETHER_TEST_IDLE") == "1" &&
                Environment.GetEnvironmentVariable("AETHER_PREVIEWS") is { } folder)
                await MeasureIdleAsync(window, studio, folder);
            Assert.Equal("Aparência", window.FindResource("Appearance"));
            Assert.True(model.IsDark);
            Assert.Equal(55, model.Opacity);
            Render(window, "dark");
            var navigation = (ListBox)window.FindName("Navigation");
            navigation.SelectedValue = "1";
            var english = (RadioButton)window.FindName("EnglishOption");
            Assert.True(english.IsVisible);
            english.IsChecked = true;
            Assert.True(model.IsEnglish);
            Assert.Equal("Appearance", window.FindResource("Appearance"));
            navigation.SelectedValue = "2";
            Assert.Equal(2, model.Page);
            Assert.True(((StackPanel)window.FindName("DockArea")).IsVisible);
            Assert.Equal(3, dockModel.Pinned.Count);
            Assert.All(dockModel.Pinned, t => Assert.NotNull(t.Icon));
            model.IsPortuguese = true;
            Render(window, "dock-settings");
            ((CheckBox)window.FindName("MagnifyOption")).IsChecked = false;
            ((CheckBox)window.FindName("HideFullscreenOption")).IsChecked = false;
            var previewDelay = (Slider)window.FindName("PreviewDelaySlider");
            for (int n = 200; n <= 800; n += 50) previewDelay.Value = n;
            Assert.False(dockModel.Magnify);
            Assert.False(dockModel.HideFullscreen);
            Assert.Equal(800, dockModel.PreviewDelay);
            ((CheckBox)window.FindName("PreviewsOption")).IsChecked = false;
            Assert.False(((Slider)window.FindName("PreviewDelaySlider")).IsEnabled);
            dockModel.Previews = true;
            dockModel.Magnify = true;
            await ExercisePreviews(window);
            dockModel.HideFullscreen = true;
            dockModel.Fullscreen = true;
            Assert.False(dock.IsVisible);
            dockModel.Fullscreen = false;
            Assert.True(dock.IsVisible);
            model.IsEnglish = true;
            Render(dock, "dock");
            Assert.NotNull(dock.FindName("TrayButton"));
            Assert.True(Math.Abs(dock.Top + dock.ActualHeight - SystemParameters.WorkArea.Bottom) <= 1);
            if (Environment.GetEnvironmentVariable("AETHER_TEST_TRAY") == "1")
                { model.IsPortuguese = true; await ExerciseTray(); model.IsEnglish = true; }
            dockModel.Visible = false;
            Assert.False(dock.IsVisible);
            dockModel.Visible = true;
            Assert.True(dock.IsVisible);
            var area = SystemParameters.WorkArea;
            Assert.InRange(Math.Abs(dock.Left + dock.ActualWidth / 2 - area.Left - area.Width / 2), 0, 1);
            Assert.True(dock.Top + dock.ActualHeight <= area.Bottom);
            var first = dockModel.Pinned[0];
            var third = dockModel.Pinned[2];
            Assert.True(await dockModel.MoveAsync(third, 0));
            Assert.Equal(third.Label, dockModel.Pinned[0].Label);
            Assert.True(await dockModel.UnpinAsync(first));
            Assert.Equal(2, dockModel.Pinned.Count);
            Assert.True(await dockModel.PinAsync(first.Item.App.Executable!));
            await dockModel.FlushAsync();
            var saved = await new JsonDockStore(root.FullName).LoadAsync(new([]), TestContext.Current.CancellationToken);
            Assert.Equal(800, saved.Layout.Options.PreviewDelay);
            Assert.Equal(first.Item.App.Executable, saved.Layout.Pins[2]);
            Assert.Equal(third.Item.App.Executable, saved.Layout.Pins[0]);
            Assert.False(await dockModel.PinAsync("powershell /c example"));
            navigation.SelectedValue = "3";
            Assert.Equal(3, model.Page);
            model.IsPortuguese = true;
            await ExerciseWidgets(window, bar, widgets, root.FullName);
            model.IsEnglish = true;
            Assert.Equal("Processor", widgets.Items.Single(x => x.Kind == WidgetKind.Cpu).Label);
            navigation.SelectedValue = "4";
            Assert.Equal(4, model.Page);
            model.IsPortuguese = true;
            await ExerciseSearch(root, finder, search, window, dock);
            model.IsEnglish = true;
            navigation.SelectedValue = "5";
            Assert.Equal(5, model.Page);
            model.IsPortuguese = true;
            await ExerciseLaunchpad(launcher, pad, window, dockModel, padStore);
            model.IsEnglish = true;
            navigation.SelectedValue = "6";
            Assert.Equal(6, model.Page);
            model.IsPortuguese = true;
            Assert.True(((StackPanel)window.FindName("CenterArea")).IsVisible);
            Assert.NotNull(bar.FindName("CenterButton"));
            await model.FlushAsync();
            Render(window, "center-settings");
            await ExerciseCenter(center, panel, widgets, bar);
            model.IsEnglish = true;
            await model.FlushAsync();
            Render(window, "center-settings-en");
            navigation.SelectedValue = "7";
            Assert.Equal(7, model.Page);
            model.IsPortuguese = true;
            Assert.True(((RecoveryPane)window.FindName("RecoveryArea")).IsVisible);
            if (Environment.GetEnvironmentVariable("AETHER_TEST_RECOVERY") == "1")
            {
                await recovery.InitializeAsync();
                Assert.True(recovery.Connected);
                Assert.True(recovery.Registered);
                Assert.False(recovery.Hidden);
                Assert.False(recovery.StartupEnabled);
                await model.FlushAsync();
                Render(window, "recovery");
                var original = model.EmergencyShortcut;
                await recovery.SetKeyAsync(new Shortcut(3, 76));
                Assert.True(recovery.Conflict);
                Assert.Equal(original, model.EmergencyShortcut);
                await recovery.SetKeyAsync(new Shortcut(7, 88));
                Assert.False(recovery.Conflict);
                Assert.Equal(new Shortcut(7, 88), model.EmergencyShortcut);
                await recovery.SetKeyAsync(original);
                Assert.False(recovery.Conflict);
                await recovery.ToggleStartupCommand.ExecuteAsync(null);
                Assert.True(recovery.StartupEnabled);
                Assert.Equal(StartupState.On, startup.Read());
                await recovery.ToggleStartupCommand.ExecuteAsync(null);
                Assert.False(recovery.StartupEnabled);
                Assert.Equal(StartupState.Off, startup.Read());
                Assert.True(ExplorerTaskbar.Visible(ExplorerTaskbar.Snapshot()));
                File.WriteAllText(Path.Combine(root.FullName, "AetherDesktop.lnk"), "unrelated");
                Assert.Equal(StartupState.Unavailable, startup.Set(false));
                Assert.Equal("unrelated", File.ReadAllText(Path.Combine(root.FullName, "AetherDesktop.lnk")));
                model.IsEnglish = true;
                await model.FlushAsync();
                Render(window, "recovery-en");
            }
            model.IsEnglish = true;
            navigation.SelectedValue = "8";
            Assert.Equal(8, model.Page);
            await ExerciseStudio(window, studio, root.FullName);
            model.IsEnglish = true;
            navigation.SelectedValue = "0";
            ((RadioButton)window.FindName("LightOption")).IsChecked = true;
            ((ListBox)window.FindName("ColorOptions")).SelectedIndex = 2;
            var slider = (Slider)window.FindName("OpacitySlider");
            for (int i = 20; i <= 80; i++) slider.Value = i;
            await model.FlushAsync();
            var persisted = (await store.LoadAsync(TestContext.Current.CancellationToken)).Settings;
            Assert.Equal(80, persisted.Opacity);
            Assert.Equal("Light", persisted.Theme);
            Assert.Equal("en-US", persisted.Language);
            Assert.Equal("#37D4B3", persisted.Accent);
            Assert.Equal(SaveState.Saved, model.Status);
            Render(window, "light");
            ((Button)window.FindName("ResetButton")).Command.Execute(null);
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            window.Closed += (_, _) => closed.SetResult();
            bar.Close();
            dock.Close();
            window.Close();
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.Equal(new Core.Models.DesktopSettings(), (await store.LoadAsync(TestContext.Current.CancellationToken)).Settings);
        }
        finally { root.Delete(true); }
    }

    private static T Child<T>(DependencyObject parent) where T : DependencyObject
    {
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(parent);
        while (queue.TryDequeue(out var current))
        {
            if (current is T found) return found;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(current); i++)
                queue.Enqueue(VisualTreeHelper.GetChild(current, i));
        }
        throw new InvalidOperationException(typeof(T).Name);
    }

    private static async Task ExerciseWidgets(SettingsWindow settings, MenuBarWindow bar, MenuBarViewModel model, string root)
    {
        var token = TestContext.Current.CancellationToken;
        Assert.Equal(8, model.ActiveCount);
        Assert.True(((StackPanel)settings.FindName("WidgetArea")).IsVisible);
        var toggle = (CheckBox)settings.FindName("ShowBar");
        toggle.IsChecked = false;
        Assert.Equal(0, model.ActiveCount);
        toggle.IsChecked = true;
        Assert.Equal(8, model.ActiveCount);
        await model.FlushAsync();
        var slider = (Slider)settings.FindName("BarTransparencySlider");
        Assert.Equal(55, slider.Value);
        for (int i = 0; i <= 75; i += 5) slider.Value = i;
        await model.FlushAsync();
        Render(settings, "widget-settings");
        var media = model.Items.Single(x => x.IsMedia);
        media.Enabled = false;
        var clock = model.Items.Single(x => x.IsClock);
        clock.UpCommand.Execute(null);
        Assert.Same(clock, model.Items[^2]);
        Assert.Equal(7, model.ActiveCount);
        await model.FlushAsync();
        var saved = await new JsonWidgetStore(root).LoadAsync(token);
        Assert.Equal(75, saved.Layout.Transparency);
        Assert.Equal(WidgetKind.Clock, saved.Layout.Items[^2].Kind);
        Assert.False(saved.Layout.Items[0].Enabled);
        Assert.False(model.Failed);
        bar.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.True(bar.AllowsTransparency);
        Assert.Equal(Colors.Transparent, ((SolidColorBrush)bar.Background).Color);
        foreach (var value in new[] { 0, 100, 75 })
        {
            slider.Value = value;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var bitmap = new RenderTargetBitmap(1280, 32, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render((FrameworkElement)bar.Content);
            var pixels = new byte[1280 * 32 * 4];
            bitmap.CopyPixels(pixels, 1280 * 4, 0);
            var alpha = pixels[(16 * 1280 + 210) * 4 + 3];
            Assert.InRange(Math.Abs(alpha - 255 * (100 - value) / 100d), 0, 2);
            Assert.Contains(Enumerable.Range(0, 32), y =>
                Enumerable.Range(800, 470).Any(x => pixels[(y * 1280 + x) * 4 + 3] >= 240));
            Assert.Equal(7, model.ActiveCount);
        }
        var indicators = (ItemsControl)bar.FindName("Indicators");
        var panel = (Popup)bar.FindName("Panel");
        panel.Opacity = 0;
        Assert.Null(bar.FindName("MenuButton"));
        Assert.Null(bar.FindName("MainMenu"));
        var frame = (Border)bar.FindName("Details");
        panel.Child = null;
        panel.Child = new Border { Opacity = 0, Child = frame };
        media.Enabled = true;
        bar.UpdateLayout();
        var sensors = model.Items.Single(x => x.Kind == WidgetKind.Thermal);
        if (Environment.GetEnvironmentVariable("AETHER_TEST_ZONES") == "1")
        {
            for (int i = 0; i < 50 && !sensors.Summary.Contains("°C"); i++) await Task.Delay(100, token);
            Assert.Contains("°C", sensors.Summary);
            Assert.Contains(sensors.Rows, row => row.Label.StartsWith("Zona ", StringComparison.Ordinal)
                && row.Value.Contains("°C"));
        }
        foreach (var item in model.Items.Where(x => x.Enabled))
        {
            var button = Child<Button>(indicators.ItemContainerGenerator.ContainerFromItem(item));
            Assert.True(button.IsVisible);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(panel.IsOpen);
            Assert.Same(item, ((Border)bar.FindName("Details")).DataContext);
            if (item.IsClock)
            {
                var days = (UniformGrid)bar.FindName("Days");
                Assert.Equal(49, days.Children.Count);
                ((Button)days.Children[25]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(49, days.Children.Count);
            }
            else if (!item.IsMedia) Assert.NotEmpty(item.Rows);
            if (item.IsClock || item.Kind is WidgetKind.Ram or WidgetKind.Thermal)
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var content = frame;
                if (Environment.GetEnvironmentVariable("AETHER_PREVIEWS") is { } folder)
                {
                    var bmp = new RenderTargetBitmap((int)content.ActualWidth + 12, (int)content.ActualHeight + 12,
                        96, 96, PixelFormats.Pbgra32);
                    bmp.Render(content);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bmp));
                    using var output = File.Create(Path.Combine(folder, $"aether-{item.Kind}.png"));
                    encoder.Save(output);
                }
            }
            if (item.IsClock)
            {
                panel.HorizontalOffset = -30000;
                frame.IsHitTestVisible = false;
                frame.Visibility = Visibility.Hidden;
                await Task.Delay(400, token);
                Assert.False(panel.IsOpen);
                frame.Visibility = Visibility.Visible;
            }
            panel.IsOpen = false;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }
        media.Enabled = false;
        await Task.Delay(1300, token);
        Assert.Contains("%", model.Items.Single(x => x.Kind == WidgetKind.Cpu).Summary);
        Assert.Contains("%", model.Items.Single(x => x.Kind == WidgetKind.Ram).Summary);
        Render(bar, "menu-bar");
        bar.Hide();
        if (Environment.GetEnvironmentVariable("AETHER_TEST_APPBAR") == "1")
        {
            var original = SystemParameters.WorkArea;
            bar.Opacity = 0;
            try
            {
                bar.Attach();
                await Task.Delay(600, token);
                Assert.True(bar.Topmost);
                Assert.True(SystemParameters.WorkArea.Top > original.Top);
                model.Visible = false;
                await Task.Delay(600, token);
                Assert.Equal(original, SystemParameters.WorkArea);
                model.Visible = true;
                await Task.Delay(500, token);
                Assert.True(SystemParameters.WorkArea.Top > original.Top);
            }
            finally { bar.Detach(); }
            await Task.Delay(400, token);
            Assert.Equal(original, SystemParameters.WorkArea);
        }
        model.Visible = false;
        Assert.Equal(0, model.ActiveCount);
    }

    private static async Task ExerciseSearch(DirectoryInfo root, SearchViewModel finder, SearchWindow search,
        SettingsWindow settings, DockWindow dock)
    {
        var token = TestContext.Current.CancellationToken;
        var testFile = Path.Combine(root.CreateSubdirectory("Documentos").FullName, "Relatório.pdf");
        await File.WriteAllTextAsync(testFile, "test", token);
        var clicked = false;
        dock.SearchRequested += () => clicked = true;
        ((Button)dock.FindName("SearchButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(clicked);
        Assert.True(((StackPanel)settings.FindName("SearchArea")).IsVisible);
        Render(settings, "search-settings");
        search.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var input = (TextBox)search.FindName("Input");
        Assert.Equal(4, finder.Results.Length);
        Render(search, "search");
        async Task Run(string query)
        {
            input.Text = query;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            for (var i = 0; i < 100 && finder.Busy; i++) await Task.Delay(50, token);
            Assert.False(finder.Busy);
            Assert.NotNull(finder.Selected);
        }
        input.Text = "file other";
        await Run("arquivo relatorio");
        Assert.Equal(testFile, finder.Selected!.Hit.Target);
        await Run("folder documentos");
        Assert.Equal(ResultKind.Folder, finder.Selected!.Hit.Kind);
        await Run("config Bluetooth");
        Assert.Equal("ms-settings:bluetooth", finder.Selected!.Hit.Target);
        await Run("250 * 1.15");
        Assert.Equal("287,5", finder.Selected!.Title);
        await Run("config a");
        Assert.True(finder.Results.Length > 2);
        Render(search, "search-results");
        finder.Remember = true;
        finder.Record("config som", new(ResultKind.Setting, "Som", "ms-settings:sound"));
        finder.Reset();
        Assert.Equal("config som", finder.Selected!.Title);
        await finder.ClearCommand.ExecuteAsync(null);
        Assert.True(finder.Cleared);
        Assert.False(finder.Failed);
        Assert.False(SearchActions.Open(new(ResultKind.Shutdown, "x", "x"), false, false));
        Assert.True(SearchActions.RevealOnly(new(ResultKind.File, "x", "test.cmd")));
        Assert.DoesNotContain("OR 1=1", FileSearch.IndexSql(SearchQuery.Parse("file ' OR 1=1", true))!);
        finder.SetKey(new Shortcut(1, 9));
        Assert.True(finder.Conflict);
        using (var first = new SearchHotkey(new WindowInteropHelper(search).Handle))
        {
            var key = new Shortcut(7, 74);
            if (first.TrySet(key))
            {
                finder.SetKey(key);
                Assert.True(finder.Conflict);
            }
        }
        search.Hide();
    }

    private sealed class SystemApps : IApplicationCatalog
    {
        private readonly ApplicationCatalog source = new();
        public CatalogApp? Lookup(string id) => source.Lookup(id);
        public async Task<IReadOnlyDictionary<string, CatalogApp>> LoadAsync(CancellationToken token)
        {
            var installed = await source.LoadAsync(token);
            var allowed = new HashSet<string>
            {
                "Assistência Rápida", "Bloco de Notas", "Calculadora", "Calendário", "Câmera", "Captura e Esboço",
                "Clima", "Configurações", "Dicas", "Email", "Filmes e TV", "Fotos", "Game Bar", "Gerenciador de Tarefas",
                "Gravador de Voz", "Lupa", "Mapa de Caracteres", "Mapas", "Microsoft Store", "Notas Autoadesivas",
                "OneNote for Windows 10", "Paint", "Paint 3D", "Relógio", "Reprodutor Multimídia", "Segurança do Windows",
                "Teclado Virtual", "Vincular ao Celular", "Visualizador 3D", "XBOX"
            };
            return installed.Values.Where(a => allowed.Contains(a.Hit.Title)).ToDictionary(a => a.Id);
        }
    }

    private static async Task ExerciseLaunchpad(LaunchpadViewModel model, LaunchpadWindow pad, SettingsWindow settings,
        DockViewModel dock, LaunchpadStore store)
    {
        var token = TestContext.Current.CancellationToken;
        Assert.True(((StackPanel)settings.FindName("LaunchArea")).IsVisible);
        Render(settings, "launchpad-settings");
        if (Environment.GetEnvironmentVariable("AETHER_TEST_LAUNCHPAD") != "1") return;
        pad.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        await model.OpenAsync();
        await model.ArtworkReady;
        Assert.False(model.Empty);
        Assert.True(model.PageCount > 1);
        Assert.Contains(model.PageItems, tile => tile.Icon != null);
        var first = model.PageItems[0];
        var second = model.PageItems[1];
        ((Button)pad.FindName("Next")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, model.Page);
        model.Turn(-1);
        Assert.Same(first, model.PageItems[0]);
        model.Reorder(second.Id, first.Id, false);
        Assert.Same(second, model.PageItems[0]);
        model.Group(first.Id, second.Id, "Utilitários");
        var group = model.PageItems[0];
        Assert.True(group.Folder);
        model.Enter(group);
        Assert.True(model.Inside);
        Assert.Equal(2, model.PageItems.Length);
        model.Back();
        model.Rename(group.Id, "Ferramentas");
        await model.ArtworkReady;
        Render(pad, "launchpad");
        ((TextBox)pad.FindName("Filter")).Text = "calculadora";
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var calculator = Assert.Single(model.PageItems);
        Assert.False(model.CanArrange);
        var pinCount = dock.Pinned.Count;
        await model.PinAsync(calculator);
        Assert.True(calculator.Pinned);
        Assert.Equal(pinCount + 1, dock.Pinned.Count);
        Assert.Contains(dock.Pinned, tile => tile.Item.App.Executable == calculator.Id && tile.Icon != null);
        await model.PinAsync(calculator);
        Assert.Equal(pinCount, dock.Pinned.Count);
        model.Query = "no such application 112233";
        Assert.True(model.Empty);
        model.Query = "";
        await model.FlushAsync();
        Assert.Equal("Ferramentas", (await store.LoadAsync(token)).Layout.Items[0].Name);
        model.Close();
        await model.OpenAsync();
        Assert.Equal("Ferramentas", model.PageItems[0].Title);
        model.Enter(model.PageItems[0]);
        model.Extract(first.Id);
        Assert.False(model.Inside);
        model.Dissolve(group.Id);
        Assert.DoesNotContain(model.PageItems, tile => tile.Folder);
        model.SetKey(new(1, 9));
        Assert.True(model.Conflict);
        pad.Dismiss();
        await Task.Delay(360, token);
        Assert.False(pad.IsVisible);
    }

    private static async Task ExercisePreviews(Window source)
    {
        var hwnd = new WindowInteropHelper(source).Handle;
        var window = new RunningWindow(hwnd, (uint)Environment.ProcessId, "AetherDesktop",
            AppIdentity.Desktop(Environment.ProcessPath!));
        var preview = new PreviewWindow("AetherDesktop", [window], 0, 0, _ => { })
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, Top = -20000
        };
        try
        {
            preview.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(1, preview.LiveCount);
            var unavailable = window with { ProcessId = 0 };
            preview.Refresh([window, unavailable, unavailable, unavailable, unavailable]);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(1, preview.LiveCount);
            var next = (Button)preview.FindName("Next");
            Assert.True(next.IsEnabled);
            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(0, preview.LiveCount);
            ((Button)preview.FindName("Previous")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(1, preview.LiveCount);
            var registrations = new ThumbnailService();
            using (registrations)
            {
                var destination = new WindowInteropHelper(preview).Handle;
                Assert.Equal(PreviewStatus.Unavailable, registrations.Show(destination,
                    window with { ProcessId = 0 }, 0, 0, 100, 100));
                Assert.Equal(PreviewStatus.Unavailable, registrations.Show(hwnd, window, 0, 0, 100, 100));
                Assert.Equal(PreviewStatus.Unavailable, registrations.Show(destination, window, 0, 0, 0, 100));
                Assert.Equal(0, registrations.Count);
                source.WindowState = WindowState.Minimized;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.Equal(PreviewStatus.Minimized, registrations.Show(destination, window, 0, 0, 100, 100));
                source.WindowState = WindowState.Normal;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                for (int i = 0; i < 20; i++)
                {
                    Assert.Equal(PreviewStatus.Live, registrations.Show(destination, window, 0, 0, 100, 100));
                    Assert.Equal(1, registrations.Count);
                    registrations.Clear();
                    Assert.Equal(0, registrations.Count);
                }
            }
        }
        finally { preview.Close(); }
        Assert.Equal(0, preview.LiveCount);
    }

    private sealed class TestWindows : IDesktopWindows
    {
        private readonly DesktopWindows desktop = new();
        public DockLayout Defaults()
        {
            var paths = desktop.Defaults().Pins.Concat(new[] { "cmd.exe", "where.exe", "whoami.exe" }
                .Select(name => Path.Combine(Environment.SystemDirectory, name)).Where(desktop.CanPin));
            return new(paths.Take(3));
        }
        public bool CanPin(string path) => desktop.CanPin(path);
        public bool Activate(RunningWindow window, bool toggle) => throw new NotSupportedException();
        public bool Launch(string path) => throw new NotSupportedException();
        public IReadOnlyList<RunningWindow> Snapshot() => [];
    }

    private static async Task ExerciseStudio(SettingsWindow window, StudioViewModel studio, string root)
    {
        studio.Settings.IsPortuguese = true;
        Assert.True(studio.CanEdit);
        Assert.Equal(4, studio.Profiles.Length);
        Assert.NotEmpty(studio.Screens);
        var original = studio.Capture("Trabalho");
        int workers = studio.Widgets.ActiveCount;
        studio.ManualGame = true;
        Assert.True(studio.GameActive && studio.Paused);
        Assert.False(studio.Dock.Previews);
        Assert.False(studio.Widgets.Presented);
        Assert.Equal(0, studio.Widgets.ActiveCount);
        Assert.Equal(0, Displays.Style.Motion);
        studio.Settings.AutoGame = true;
        studio.Dock.AnyFullscreen = true;
        studio.ManualGame = false;
        Assert.True(studio.GameActive);
        studio.Dock.AnyFullscreen = false;
        Assert.False(studio.GameActive);
        Assert.Equal(workers, studio.Widgets.ActiveCount);
        Assert.Equal(original.Visual.Motion, Displays.Style.Motion);
        Assert.Equal(original.Dock.Previews, studio.Dock.Previews);
        studio.Settings.AutoGame = false;
        Assert.True(studio.Add(original));
        Assert.False(studio.Add(original));
        await studio.ApplyAsync("@2");
        Assert.True(studio.Dock.AutoHide);
        Assert.Single(studio.Widgets.Items, w => w.Enabled);
        await studio.ActivateAsync("@3");
        Assert.True(studio.AutoActive);
        Assert.False(studio.Widgets.Visible);
        Assert.Equal(0, studio.Motion);
        await studio.ActivateAsync(null);
        Assert.False(studio.AutoActive);
        Assert.Equal(30, studio.Motion);
        await studio.ApplyAsync("Trabalho");
        Assert.Equal(original.Visual.Motion, studio.Motion);
        var tile = studio.Dock.Pinned.First();
        var file = Path.Combine(root, "test.png");
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32,
            null, Enumerable.Repeat((byte)255, 16).ToArray(), 8)));
        using (var output = File.Create(file)) png.Save(output);
        await studio.SetIconAsync(tile, file);
        Assert.NotSame(tile.Original, tile.Icon);
        await studio.SetIconAsync(tile, null);
        Assert.Same(tile.Original, tile.Icon);
        studio.X = 15;
        studio.Y = 70;
        Assert.Equal(15, Displays.Style.Dock.X);
        Assert.Equal(70, Displays.Style.Dock.Y);
        studio.ResetPositionCommand.Execute(null);
        Assert.Equal(50, Displays.Style.Dock.X);
        Assert.Equal(100, Displays.Style.Dock.Y);
        studio.Notice = "";
        studio.SelectedScene = 1;
        foreach (var (index, image) in new[] { (8, "overview"), (9, "profiles"), (10, "wallpapers"),
            (11, "displays"), (12, "shortcuts"), (13, "performance"), (14, "widgets"), (15, "startup") })
        {
            studio.Settings.Page = index;
            if (index == 10) studio.SelectedScene = 2;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(index.ToString(), ((ListBox)window.FindName("Navigation")).SelectedValue);
            Render(window, image);
            if (index == 10) await CheckAnimationAsync((StudioPane)window.FindName("Studio"));
        }
        studio.Settings.Page = 9;
        studio.Settings.IsEnglish = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Render(window, "profiles-en");
        await studio.FlushAsync();
        Assert.False(studio.Failed);
        var saved = await new StyleStore(root).LoadAsync();
        Assert.Single(saved.Book.Profiles);
        Assert.Equal("Trabalho", saved.Book.Profiles[0].Name);
        studio.Settings.Page = 16;
    }

    private static async Task ExerciseCenter(ControlCenterViewModel center, ControlCenterWindow panel,
        MenuBarViewModel widgets, MenuBarWindow bar)
    {
        using var lifetime = new CancellationTokenSource();
        var written = new List<Level>();
        var slider = new LevelControl(() => new Level("unit", 25), value =>
        {
            written.Add(value);
            return value;
        });
        slider.Start(lifetime.Token);
        await slider.RefreshAsync();
        Assert.Empty(written);
        Assert.Equal(25, slider.Value);
        for (var level = 26; level <= 77; level++) slider.Value = level;
        await slider.LastChange;
        Assert.Equal(77, Assert.Single(written).Percent);
        slider.ToggleMute();
        await slider.LastChange;
        Assert.True(slider.Muted);
        Assert.True(written[^1].ChangeMute);
        slider.Value = 87;
        lifetime.Cancel();
        await slider.LastChange;
        Assert.Equal(2, written.Count);

        var original = center.HotkeyText;
        center.SetKey(new Shortcut(1, 9));
        Assert.True(center.Conflict);
        Assert.Equal(original, center.HotkeyText);
        center.ResetShortcutCommand.Execute(null);
        if (Environment.GetEnvironmentVariable("AETHER_TEST_CENTER") != "1") return;
        widgets.Visible = false;
        Assert.Equal(0, widgets.ActiveCount);
        center.Open();
        panel.Show();
        Assert.Equal(1, widgets.ActiveCount);
        await Task.Delay(2300, TestContext.Current.CancellationToken);
        Assert.InRange(center.Volume.Value, 0, 100);
        Assert.InRange(center.Brightness.Value, 0, 100);
        Assert.NotEmpty(center.Connection);
        Assert.NotEmpty(center.OutputName);
        if (Environment.GetEnvironmentVariable("AETHER_PREVIEWS") is { } folder)
        {
            var info = $"Audio={center.Volume.Available} Screen={center.Brightness.Available} " +
                $"WiFi={center.WifiText} Bluetooth={center.BluetoothText} Network={center.Connection} " +
                $"DeviceName={center.OutputName != (string)panel.FindResource("CCOutput")} Key={center.HotkeyText}";
            try
            {
                var radios = await global::Windows.Devices.Radios.Radio.GetRadiosAsync();
                info += $" Radios={radios.Count} " + string.Join(",", radios.Select(r => $"{r.Kind}={r.State}"));
            }
            catch (Exception e) { info += e.GetType().Name; }
            info += $" Media={center.Media.Playback != null}";
            await File.WriteAllTextAsync(Path.Combine(folder, "control-check.txt"), info, TestContext.Current.CancellationToken);
            center.OutputName = (string)panel.FindResource("CCOutput");
            var playback = center.Media.Playback;
            center.Media.Playback = null;
            Render(panel, "center");
            if (playback != null)
            {
                center.Media.Playback = playback with { Title = "", Artist = "" };
                Render(panel, "center-transport");
            }
            center.Media.Playback = playback;
        }
        panel.Hide();
        Assert.Equal(0, widgets.ActiveCount);
        Assert.False(panel.IsVisible);
        bar.Opacity = panel.Opacity = 0;
        bar.Left = -20000;
        bar.Top = -20000;
        bar.Show();
        bar.UpdateLayout();
        var trigger = (Button)bar.FindName("CenterButton");
        trigger.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(panel.IsVisible);
        panel.Left = -20000;
        panel.Top = -20000;
        await Task.Delay(600, TestContext.Current.CancellationToken);
        Assert.False(panel.IsVisible);
        Assert.Equal(0, widgets.ActiveCount);
        bar.Hide();
    }

    private static async Task MeasureIdleAsync(Window window, StudioViewModel studio, string folder)
    {
        var token = TestContext.Current.CancellationToken;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var report = new List<string>();
        window.WindowState = WindowState.Minimized;
        foreach (bool game in new[] { false, true })
        {
            studio.ManualGame = game;
            await Task.Delay(3000, token);
            process.Refresh();
            var initial = process.TotalProcessorTime;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            await Task.Delay(15000, token);
            process.Refresh();
            var cpu = 100 * (process.TotalProcessorTime - initial).TotalSeconds /
                (watch.Elapsed.TotalSeconds * Environment.ProcessorCount);
            report.Add($"Game={game} CPU={cpu:F3}% WS={process.WorkingSet64 / 1048576d:F2} MiB Widgets={studio.Widgets.ActiveCount}");
        }
        studio.ManualGame = false;
        window.WindowState = WindowState.Normal;
        await File.WriteAllLinesAsync(Path.Combine(folder, "idle.txt"), report, token);
    }

    private static async Task ExerciseTray()
    {
        var content = new TrayPanel();
        var host = new Window { Content = content, Width = 350, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, Top = -20000, ShowActivated = false,
            ShowInTaskbar = false, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent };
        try
        {
            host.Show();
            await content.LoadAsync();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var list = (ItemsControl)content.FindName("Entries");
            var entries = list.Items.Cast<TrayIcon>().ToArray();
            Assert.All(entries, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Label)));
            if (entries.Length > 0)
                Assert.False(await NotificationArea.OpenAsync(entries[0] with { Label = "" }, false));
            if (Environment.GetEnvironmentVariable("AETHER_PREVIEWS") is { } folder)
            {
                File.WriteAllText(Path.Combine(folder, "tray-status.txt"), $"{entries.Length} icons, {entries.Count(x => x.Icon != null)} bitmaps");
                Render(host, "tray");
            }
            content.Clear();
            Assert.Empty(list.Items);
            if (Environment.GetEnvironmentVariable("AETHER_TEST_TRAY_ACTIONS") == "1") await TrayProbe.RunAsync(host);
        }
        finally { host.Close(); }
    }

    private static async Task CheckAnimationAsync(StudioPane pane)
    {
        var preview = (AetherDesktop.Scenery.SceneView)pane.FindName("PreviewScene");
        Assert.True(preview.IsVisible);
        byte[] Frame()
        {
            var image = new RenderTargetBitmap((int)preview.ActualWidth, (int)preview.ActualHeight,
                96, 96, PixelFormats.Pbgra32);
            image.Render(preview);
            var pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
            image.CopyPixels(pixels, image.PixelWidth * 4, 0);
            return pixels;
        }
        foreach (bool pause in new[] { false, true })
        {
            preview.Configure(1, 90, pause);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var first = Frame();
            await Task.Delay(230, TestContext.Current.CancellationToken);
            Assert.Equal(pause, first.AsSpan().SequenceEqual(Frame()));
        }
    }

    private static void Render(Window window, string name)
    {
        window.UpdateLayout();
        var layout = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(layout);
        Assert.True(bitmap.PixelWidth >= (window.Content is TrayPanel ? 265 : window is ControlCenterWindow ? 420 : window is DockWindow ? 250 : window is SearchWindow ? 600 : 760));
        if (Environment.GetEnvironmentVariable("AETHER_PREVIEWS") is not { } folder) return;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(folder, $"aether-{name}.png"));
        encoder.Save(output);
    }
}
