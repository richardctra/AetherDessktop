using AetherDesktop.Windows.Personalization;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using AetherDesktop.Core.Models;
using Microsoft.Win32;

namespace AetherDesktop.App.Modules.Dock;

public partial class DockWindow : Window
{
    public event Action? LaunchpadRequested;
    private void OpenLaunchpad(object sender, RoutedEventArgs e) => LaunchpadRequested?.Invoke();
    public event Action? SearchRequested;
    private void OpenSearch(object sender, RoutedEventArgs e) => SearchRequested?.Invoke();
    private readonly DockViewModel model;
    private Point origin;
    private DockTile? moving;
    private bool dragging;
    private int slot;

    public DockWindow(DockViewModel model)
    {
        this.model = model;
        InitializeComponent();
        DataContext = model;
        TrayContent.CloseRequested += () => Tray.IsOpen = false;
        Tray.Closed += (_, _) =>
        {
            TrayContent.Clear();
            TrayButton.Content = "\uE70E";
            if (TrayButton.IsMouseOver && Mouse.LeftButton == MouseButtonState.Pressed) closingFromButton = true;
            ScheduleHide();
        };
        SourceInitialized += (_, _) => InitializeInteraction();
        SizeChanged += (_, _) => Position();
        Loaded += (_, _) => Position();
        Displays.Changed += StyleChanged;
        SystemParameters.StaticPropertyChanged += WorkAreaChanged;
        model.PropertyChanged += ModelChanged;
        Closed += (_, _) =>
        {
            Displays.Changed -= StyleChanged;
            SystemParameters.StaticPropertyChanged -= WorkAreaChanged;
            model.PropertyChanged -= ModelChanged;
        };
    }

    private bool closingFromButton;
    private async void ToggleTray(object sender, RoutedEventArgs e)
    {
        if (closingFromButton || Tray.IsOpen)
        {
            closingFromButton = false;
            Tray.IsOpen = false;
            return;
        }
        ClosePreview();
        hideDelay.Stop();
        TrayButton.Content = "\uE70D";
        Tray.IsOpen = true;
        await TrayContent.LoadAsync();
        if (Tray.IsOpen) TrayContent.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    public void OriginalBarChanged(bool hidden)
    {
        originalHidden = hidden;
        Position();
    }

    private Display? dockScreen;
    private bool originalHidden;
    private void ModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(model.Gaming):
            case nameof(model.AnyFullscreen):
            case nameof(model.Visible):
            case nameof(model.AutoHide):
            case nameof(model.Fullscreen):
            case nameof(model.HideFullscreen):
                UpdateVisibility();
                break;
            case nameof(model.Magnify): AnimateTiles(); break;
            case nameof(model.Previews):
            case nameof(model.PreviewDelay):
                if (model.Previews) StartDwell();
                else ClosePreview();
                break;
            case nameof(model.Tiles):
                hovered = null;
                ClosePreview();
                break;
        }
    }

    private void WorkAreaChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea)) Dispatcher.InvokeAsync(Position);
    }

    private void StyleChanged()
    {
        var style = Displays.Style;
        double scale = style.IconSize / 34d;
        if (Panel.LayoutTransform.Value.M11 != scale)
            Panel.LayoutTransform = new System.Windows.Media.ScaleTransform(scale, scale);
        bool edgeAligned = style.Dock.Y == 100;
        Panel.Margin = new Thickness(12, 12, 12, edgeAligned ? 0 : 8);
        Panel.BorderThickness = new Thickness(1, 1, 1, edgeAligned ? 0 : 1);
        CornerRadius Corners(int size) => edgeAligned ? new(size, size, 0, 0) : new(size);
        Panel.CornerRadius = Corners(style.Radius);
        Inner.CornerRadius = GlassLayer.CornerRadius = Corners(Math.Max(0, style.Radius - 1));
        ClosePreview();
        Position();
        AnimateTiles();
    }

    private void Position()
    {
        var style = Displays.Style;
        dockScreen = Displays.For(style.Dock);
        var area = dockScreen.Work;
        Strip.MaxWidth = Math.Max(80, area.Width * 34 / style.IconSize - 310);
        Displays.Position(this, style.Dock, ActualWidth, ActualHeight, style.Dock.Y == 100 ? 0 : 4,
            originalHidden && style.Dock.Y == 100);
    }

    private void Scroll(object sender, MouseWheelEventArgs e)
    {
        Strip.ScrollToHorizontalOffset(Strip.HorizontalOffset - Math.Sign(e.Delta) * 100);
        e.Handled = true;
    }

    private void ShowSettings(object sender, RoutedEventArgs e)
    {
        var settings = Application.Current.MainWindow!;
        if (settings.WindowState == WindowState.Minimized) settings.WindowState = WindowState.Normal;
        settings.Show();
        settings.Activate();
    }

    private string TextFor(string key) => (string)FindResource(key);
    private void Alert(string key) => MessageBox.Show(this, TextFor(key), Title,
        MessageBoxButton.OK, MessageBoxImage.Information);

    public async void ChooseFile(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFileDialog { Filter = TextFor("ExeFilter"), Title = TextFor("PinFile"),
            DereferenceLinks = false, CheckFileExists = true };
        var owner = Application.Current.MainWindow!;
        if (owner.WindowState == WindowState.Minimized) ShowSettings(sender, e);
        if (picker.ShowDialog(owner) == true && !await model.PinAsync(picker.FileName))
            Alert("PinFailure");
    }

    private static MenuItem Option(string text, RoutedEventHandler action, bool enabled = true)
    {
        var option = new MenuItem { Header = text.Replace("_", "__"), IsEnabled = enabled };
        option.Click += action;
        return option;
    }

    private static ContextMenu Menu(Button button) => new()
    {
        PlacementTarget = button, Placement = PlacementMode.Top, MaxWidth = 520, MaxHeight = 480
    };

    private void ShowMenu(object sender, MouseButtonEventArgs e)
    {
        var menu = Menu(Brand);
        menu.Items.Add(Option(TextFor("OpenSettings"), ShowSettings));
        menu.Items.Add(Option(TextFor("PinFile"), ChooseFile, model.CanEdit));
        menu.Items.Add(Option(TextFor("ExitApp"), (_, _) => Application.Current.MainWindow?.Close()));
        PresentMenu(menu);
        e.Handled = true;
    }

    private void SelectWindow(RunningWindow window, bool toggle)
    {
        if (!model.Activate(window, toggle)) Alert("WindowFailure");
    }

    private async Task LaunchAsync(DockTile tile)
    {
        if (!await model.LaunchAsync(tile)) Alert("LaunchFailure");
    }

    private async void OpenTile(object sender, RoutedEventArgs args)
    {
        if (dragging || sender is not Button { DataContext: DockTile tile } button) return;
        if (!tile.Item.Running) await LaunchAsync(tile);
        else if (tile.Item.Multiple) PresentOptions(button, tile, true);
        else SelectWindow(tile.Item.Windows[0], true);
    }

    private async void MiddleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle || sender is not Button { DataContext: DockTile tile }
            || tile.Item.App.Executable == null) return;
        e.Handled = true;
        await LaunchAsync(tile);
    }

    private void TileMenu(object sender, MouseButtonEventArgs args)
    {
        if (sender is Button { DataContext: DockTile tile } button) PresentOptions(button, tile, false);
        args.Handled = true;
    }

    private void PresentOptions(Button button, DockTile tile, bool windowsOnly)
    {
        var menu = Menu(button);
        foreach (var window in tile.Item.Windows)
            menu.Items.Add(Option(window.Title, (_, _) => SelectWindow(window, false)));
        if (!windowsOnly)
        {
            if (tile.Item.Running) menu.Items.Add(new Separator());
            if (tile.Item.App.Executable is { } path)
            {
                menu.Items.Add(Option(TextFor(tile.Item.Running ? "NewInstance" : "OpenApp"),
                    async (_, _) => await LaunchAsync(tile)));
                if (!tile.Item.Pinned && model.Pinned.Any(other => DockLayout.Comparer.Equals(path, other.Item.App.Executable)))
                    menu.Items.Add(new MenuItem { Header = TextFor("SeparateProfile"), IsEnabled = false });
                else menu.Items.Add(Option(TextFor(tile.Item.Pinned ? "Unpin" : "Pin"), async (_, _) =>
                {
                    if (tile.Item.Pinned) await model.UnpinAsync(tile);
                    else if (!await model.PinAsync(path)) Alert("PinFailure");
                }, model.CanEdit));
            }
            else menu.Items.Add(new MenuItem { Header = TextFor("PinUnavailable"), IsEnabled = false });
        }
        PresentMenu(menu);
    }

    private void BeginMove(object sender, MouseButtonEventArgs e)
    {
        moving = model.CanEdit ? ((Button)sender).DataContext as DockTile : null;
        origin = e.GetPosition(this);
    }

    private int SlotAt(Point point)
    {
        int index = 0;
        double x = 0;
        foreach (var tile in model.Tiles)
        {
            if (!tile.Item.Pinned) break;
            if (Items.ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement element) break;
            if (point.X < x + element.ActualWidth / 2) break;
            x += element.ActualWidth;
            index++;
        }
        Canvas.SetLeft(Marker, Items.TranslatePoint(new Point(x, 0), (Canvas)Marker.Parent).X - 1);
        return index;
    }

    private void TrackMove(object sender, MouseEventArgs e)
    {
        if (moving?.Item.App.Executable == null || e.LeftButton != MouseButtonState.Pressed) return;
        var distance = e.GetPosition(this) - origin;
        if (!dragging && Math.Abs(distance.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(distance.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        if (!dragging)
        {
            dragging = true;
            AnimateTiles();
            if (!CaptureMouse()) { CancelMove(); return; }
        }
        slot = SlotAt(e.GetPosition(Items));
        Marker.Visibility = Visibility.Visible;
        Cursor = Outside(e) ? Cursors.No : Cursors.SizeWE;
        var x = e.GetPosition(Strip).X;
        if (x < 18) Strip.LineLeft();
        if (x > Strip.ActualWidth - 18) Strip.LineRight();
        e.Handled = true;
    }

    private bool Outside(MouseEventArgs e)
    {
        var bounds = new Rect(RenderSize);
        bounds.Inflate(24, 24);
        return !bounds.Contains(e.GetPosition(this));
    }

    private void CancelMove()
    {
        Marker.Visibility = Visibility.Collapsed;
        moving = null;
        dragging = false;
        Cursor = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        ScheduleHide();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (dragging && !IsMouseCaptured && e.OriginalSource == this) CancelMove();
    }

    private async void EndMove(object sender, MouseButtonEventArgs e)
    {
        if (!dragging || moving is not { } tile) { moving = null; return; }
        e.Handled = true;
        bool remove = Outside(e);
        CancelMove();
        if (remove)
        {
            if (tile.Item.Pinned) await model.UnpinAsync(tile);
        }
        else if (!await model.MoveAsync(tile, slot)) Alert("PinFailure");
    }

    private void PreviewFiles(object sender, DragEventArgs e)
    {
        e.Effects = model.CanEdit && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths
            && AppIdentity.IsExecutable(paths[0]) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void PinFile(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths &&
            !await model.PinAsync(paths[0], SlotAt(e.GetPosition(Items)))) Alert("PinFailure");
    }
}
