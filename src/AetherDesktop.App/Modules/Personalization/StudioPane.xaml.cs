using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AetherDesktop.App.Modules.Personalization;

public partial class StudioPane : UserControl
{
    private StudioViewModel? model;
    public StudioPane()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (model != null) model.SceneChanged -= UpdatePreview;
            model = e.NewValue as StudioViewModel;
            if (model != null) model.SceneChanged += UpdatePreview;
            UpdatePreview();
        };
    }

    private void UpdatePreview()
    {
        if (model == null) return;
        ((RadioButton)FindName("Scene" + model.SelectedScene)).IsChecked = true;
        ((RadioButton)FindName("Part" + model.SelectedPart)).IsChecked = true;
        PreviewScene.Configure(model.SelectedScene, model.Speed, model.Paused || model.Motion == 0 || !SystemParameters.ClientAreaAnimation);
        Hero.Configure(model.SelectedScene, 35, true);
        DrawMap();
    }

    private void CaptureDockKey(object sender, KeyEventArgs args)
    {
        var key = args.Key == Key.System ? args.SystemKey : args.Key;
        if (key is Key.Tab or Key.Escape or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin) return;
        args.Handled = true;
        if (!args.IsRepeat) model?.SetDockKey(new((int)Keyboard.Modifiers, KeyInterop.VirtualKeyFromKey(key)));
    }

    private void ChooseScene(object sender, RoutedEventArgs args)
    {
        if (model != null) model.SelectedScene = int.Parse((string)((RadioButton)sender).Tag);
    }

    private void ChoosePart(object sender, RoutedEventArgs args)
    {
        if (model != null) model.SelectedPart = int.Parse((string)((RadioButton)sender).Tag);
    }

    private void WallpaperMonitor(object sender, RoutedEventArgs args)
    {
        if (model == null) return;
        model.SelectedPart = 5;
        model.Settings.Page = 11;
    }

    private void Delete(object sender, RoutedEventArgs args)
    {
        if (model != null && ((Button)sender).DataContext is ProfileChoice item &&
            MessageBox.Show(Window.GetWindow(this), (string)FindResource("PRemoveConfirm"), item.Title,
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            model.DeleteCommand.Execute(item.Key);
    }

    private void MapChanged(object sender, SizeChangedEventArgs args) => DrawMap();

    private void DrawMap()
    {
        if (model == null || !model.CanPosition) return;
        Marker.Width = model.SelectedPart switch
        {
            1 => Map.ActualWidth * model.BarWidth / 100, 2 => 148, 3 => 70, _ => 92
        };
        Marker.Height = model.SelectedPart switch { 1 => 8, 2 => 52, 3 => 64, _ => 14 };
        Marker.Margin = new Thickness(Math.Max(0, Map.ActualWidth - Marker.Width) * model.X / 100,
            Math.Max(0, Map.ActualHeight - Marker.Height) * model.Y / 100, 0, 0);
    }

    private void Grab(object sender, MouseButtonEventArgs args) { Map.CaptureMouse(); Drag(sender, args); }
    private void DropPart(object sender, MouseButtonEventArgs args) => Map.ReleaseMouseCapture();
    private void Drag(object sender, MouseEventArgs args)
    {
        if (model == null || !Map.IsMouseCaptured || args.LeftButton != MouseButtonState.Pressed) return;
        var at = args.GetPosition(Map);
        if (Map.ActualWidth > Marker.Width)
            model.X = (int)Math.Round(100 * (at.X - Marker.Width / 2) / (Map.ActualWidth - Marker.Width));
        model.Y = (int)Math.Round(100 * (at.Y - Marker.Height / 2) / Math.Max(1, Map.ActualHeight - Marker.Height));
    }
}
