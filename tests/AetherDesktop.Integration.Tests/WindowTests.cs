using AetherDesktop.App.Modules.Dock;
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
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(25), TestContext.Current.CancellationToken);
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
            using var dockModel = new DockViewModel(desktop, dockStore, hooks, new IconService(), Log.Logger);
            await dockModel.InitializeAsync();
            var dock = new DockWindow(dockModel);
            window.AttachDock(dock, dockModel);
            window.Left = -20000;
            window.Top = -20000;
            window.Show();
            dock.IsHitTestVisible = false;
            dock.Opacity = 0;
            dock.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal("Aparência", window.FindResource("Appearance"));
            Assert.True(model.IsDark);
            Assert.Equal(55, model.Opacity);
            Render(window, "dark");
            var navigation = (ListBox)window.FindName("Navigation");
            navigation.SelectedIndex = 1;
            var english = (RadioButton)window.FindName("EnglishOption");
            Assert.True(english.IsVisible);
            english.IsChecked = true;
            Assert.True(model.IsEnglish);
            Assert.Equal("Appearance", window.FindResource("Appearance"));
            navigation.SelectedIndex = 2;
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
            navigation.SelectedIndex = 3;
            Assert.Equal(3, model.Page);
            navigation.SelectedIndex = 0;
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
            dock.Close();
            window.Close();
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.Equal(new Core.Models.DesktopSettings(), (await store.LoadAsync(TestContext.Current.CancellationToken)).Settings);
        }
        finally { root.Delete(true); }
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

    private static void Render(Window window, string name)
    {
        window.UpdateLayout();
        var layout = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(layout);
        Assert.True(bitmap.PixelWidth >= (window is DockWindow ? 250 : 760));
        if (Environment.GetEnvironmentVariable("AETHER_PREVIEWS") is not { } folder) return;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(folder, $"aether-{name}.png"));
        encoder.Save(output);
    }
}
