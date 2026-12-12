using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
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
            window.Show();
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
            window.Close();
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.Equal(new Core.Models.DesktopSettings(), (await store.LoadAsync(TestContext.Current.CancellationToken)).Settings);
        }
        finally { root.Delete(true); }
    }

    private static void Render(Window window, string name)
    {
        window.UpdateLayout();
        var layout = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)layout.ActualWidth, (int)layout.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(layout);
        Assert.True(bitmap.PixelWidth >= 760);
        if (Environment.GetEnvironmentVariable("AETHER_PREVIEWS") is not { } folder) return;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(folder, $"aether-{name}.png"));
        encoder.Save(output);
    }
}


