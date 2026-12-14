using AetherDesktop.Windows.Personalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AetherDesktop.Core.Launchpad;

namespace AetherDesktop.App.Modules.Launchpad;

public partial class LaunchpadWindow : Window
{
    private readonly LaunchpadViewModel model;
    private readonly DispatcherTimer turnDelay = new() { Interval = TimeSpan.FromMilliseconds(650) };
    private ContextMenu? menu;
    private LaunchTile? editing, moving;
    private Point origin;
    private bool exiting, fading, opening;
    private int direction;
    public event Action<bool>? VisibilityRequested;

    public LaunchpadWindow(LaunchpadViewModel model)
    {
        this.model = model;
        InitializeComponent();
        DataContext = model;
        turnDelay.Tick += (_, _) => model.Turn(direction);
        Deactivated += (_, _) =>
        {
            if (IsVisible && !exiting && menu?.IsOpen != true && moving == null) Dismiss();
        };
        Closing += (_, e) =>
        {
            if (exiting) return;
            e.Cancel = true;
            Dismiss();
        };
    }

    public async void Toggle()
    {
        if (exiting || fading) return;
        if (IsVisible) { Dismiss(); return; }
        var area = Displays.For(Displays.Style.Grid).Work;
        Left = area.Left;
        Top = area.Top;
        Width = area.Width;
        Height = area.Height;
        VisibilityRequested?.Invoke(true);
        Show();
        Displays.Position(this, Displays.Style.Grid, Width, Height);
        Activate();
        Filter.Focus();
        if (SystemParameters.ClientAreaAnimation && Displays.Style.Motion > 0)
            CanvasRoot.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(1.55 * Displays.Style.Motion))
                { FillBehavior = FillBehavior.Stop });
        await model.OpenAsync();
    }

    public void Dismiss()
    {
        if (!IsVisible || exiting || fading) return;
        CloseMenu();
        turnDelay.Stop();
        if (!SystemParameters.ClientAreaAnimation || Displays.Style.Motion == 0) { FinishClose(); return; }
        fading = true;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(1.2 * Displays.Style.Motion));
        fade.Completed += (_, _) => { if (!exiting) FinishClose(); };
        CanvasRoot.BeginAnimation(OpacityProperty, fade);
    }

    private void FinishClose()
    {
        Hide();
        CanvasRoot.BeginAnimation(OpacityProperty, null);
        Editor.Visibility = Visibility.Collapsed;
        editing = null;
        fading = false;
        model.Close();
        VisibilityRequested?.Invoke(false);
    }

    public void ShutdownLaunchpad()
    {
        exiting = true;
        turnDelay.Stop();
        CloseMenu();
        model.Close();
        Close();
    }

    private void Exit(object sender, RoutedEventArgs args) => Dismiss();
    private void GoBack(object sender, RoutedEventArgs args) { model.Back(); Filter.Focus(); }
    private void PreviousPage(object sender, RoutedEventArgs args) { model.Turn(-1); Filter.Focus(); }
    private void NextPage(object sender, RoutedEventArgs args) { model.Turn(1); Filter.Focus(); }
    private void GridChanged(object sender, SizeChangedEventArgs args) => model.Resize(args.NewSize.Width, args.NewSize.Height);

    private void Wheel(object sender, MouseWheelEventArgs args)
    {
        if (editing == null && !fading && menu == null) model.Turn(-Math.Sign(args.Delta));
    }

    private async void OnKey(object sender, KeyEventArgs args)
    {
        if (editing != null)
        {
            if (args.Key == Key.Escape) CancelEdit(this, args);
            else if (args.Key == Key.Enter) FinishEdit(this, args);
            else return;
            args.Handled = true;
            return;
        }
        if (fading || menu?.IsOpen == true) return;
        args.Handled = true;
        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        switch (args.Key)
        {
            case Key.Escape: Dismiss(); break;
            case Key.PageDown: model.Turn(1); break;
            case Key.PageUp: model.Turn(-1); break;
            case Key.Down: model.Navigate(model.Columns, control); break;
            case Key.Up: model.Navigate(-model.Columns, control); break;
            case Key.Left when model.Query.Length == 0: model.Navigate(-1, control); break;
            case Key.Right when model.Query.Length == 0: model.Navigate(1, control); break;
            case Key.Back when model.Inside: model.Back(); break;
            case Key.Enter when Keyboard.FocusedElement is not Button:
                if (!args.IsRepeat && model.Current is { } tile) await OpenAsync(tile);
                break;
            case Key.Apps:
            case Key.F10 when Keyboard.Modifiers.HasFlag(ModifierKeys.Shift):
                if (model.Current is { } current &&
                    Tiles.ItemContainerGenerator.ContainerFromItem(current) is FrameworkElement element)
                    ShowOptions(current, element);
                break;
            default: args.Handled = false; break;
        }
    }

    private async Task OpenAsync(LaunchTile item)
    {
        if (fading || opening || moving != null) return;
        if (item.Folder) { model.Enter(item); Filter.Focus(); return; }
        opening = true;
        try { if (await model.StartAsync(item)) Dismiss(); }
        finally { opening = false; }
    }

    private async void Choose(object sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: LaunchTile tile }) await OpenAsync(tile);
    }

    private void CloseMenu()
    {
        if (menu != null) menu.IsOpen = false;
        menu = null;
    }

    private void Options(object sender, MouseButtonEventArgs args)
    {
        if (sender is Button { DataContext: LaunchTile tile } button) ShowOptions(tile, button);
        args.Handled = true;
    }

    private void ShowOptions(LaunchTile tile, FrameworkElement anchor)
    {
        CloseMenu();
        model.Select(tile);
        var options = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom, MinWidth = 195 };
        void Add(string resource, RoutedEventHandler onClick, bool enabled = true)
        {
            var item = new MenuItem { Header = FindResource(resource), IsEnabled = enabled };
            item.Click += onClick;
            options.Items.Add(item);
        }
        Add(tile.Folder ? "LPFolderOpen" : "OpenApp", async (_, _) => await OpenAsync(tile));
        if (!tile.Folder)
            Add(tile.Pinned ? "Unpin" : "Pin", async (_, _) => await model.PinAsync(tile), model.CanPin);
        if (model.CanArrange)
        {
            options.Items.Add(new Separator());
            if (tile.Folder)
            {
                Add("LPRename", (_, _) => Edit(tile));
                Add("LPUnpack", (_, _) => model.Dissolve(tile.Id));
            }
            else if (model.Inside) Add("LPExtract", (_, _) => model.Extract(tile.Id));
            else
            {
                Add("LPNew", (_, _) => Edit(tile));
                var into = new MenuItem { Header = FindResource("LPMoveInto") };
                foreach (var folder in model.Folders)
                {
                    var choice = new MenuItem { Header = folder.Name.Replace("_", "__") };
                    choice.Click += (_, _) => model.Group(tile.Id, folder.Id);
                    into.Items.Add(choice);
                }
                if (into.HasItems) options.Items.Add(into);
            }
            Add("LPPrevious", (_, _) => model.Navigate(-1, true), model.HasPrevious || tile != model.PageItems.FirstOrDefault());
            Add("LPNext", (_, _) => model.Navigate(1, true), model.HasNext || tile != model.PageItems.LastOrDefault());
        }
        menu = options;
        options.Closed += (_, _) => { if (menu == options) menu = null; };
        options.IsOpen = true;
    }

    private void Edit(LaunchTile tile)
    {
        editing = tile;
        NameField.Text = tile.Folder ? tile.Title : (string)FindResource("LPFolder");
        Editor.Visibility = Visibility.Visible;
        Dispatcher.InvokeAsync(() => { NameField.Focus(); NameField.SelectAll(); }, DispatcherPriority.Input);
    }

    private void CancelEdit(object sender, RoutedEventArgs args)
    {
        editing = null;
        Editor.Visibility = Visibility.Collapsed;
        Filter.Focus();
    }

    private void FinishEdit(object sender, RoutedEventArgs args)
    {
        if (editing == null || !LaunchpadLayout.ValidName(NameField.Text)) { NameField.Focus(); return; }
        if (editing.Folder) model.Rename(editing.Id, NameField.Text);
        else model.Group(editing.Id, editing.Id, NameField.Text);
        CancelEdit(this, args);
    }

    private void BeginDrag(object sender, MouseButtonEventArgs args)
    {
        origin = args.GetPosition(this);
        if (sender is Button { DataContext: LaunchTile tile }) model.Select(tile);
    }

    private void MoveTile(object sender, MouseEventArgs args)
    {
        if (!model.CanArrange || moving != null || args.LeftButton != MouseButtonState.Pressed ||
            sender is not Button { DataContext: LaunchTile tile, IsMouseCaptured: true } button) return;
        var delta = args.GetPosition(this) - origin;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        moving = tile;
        button.ReleaseMouseCapture();
        try
        {
            DragDrop.DoDragDrop(button, new DataObject("AetherDesktop.LaunchItem", tile.Id), DragDropEffects.Move);
        }
        finally { moving = null; turnDelay.Stop(); Filter.Focus(); }
    }

    private string Zone(Button button, LaunchTile target, DragEventArgs args)
    {
        var x = args.GetPosition(button).X / Math.Max(1, button.ActualWidth);
        if (moving is { Folder: false } && !model.Inside && x is > .26 and < .74) return "group";
        return x < .5 ? "before" : "after";
    }

    private void DragTile(object sender, DragEventArgs args)
    {
        turnDelay.Stop();
        if (moving == null || sender is not Button { DataContext: LaunchTile target } button || target == moving) return;
        button.Tag = Zone(button, target, args);
        args.Effects = DragDropEffects.Move;
        args.Handled = true;
    }

    private void LeaveTile(object sender, DragEventArgs args) => ((Button)sender).Tag = null;

    private void DropTile(object sender, DragEventArgs args)
    {
        if (moving == null || sender is not Button { DataContext: LaunchTile target } button || target == moving) return;
        button.Tag = null;
        var zone = Zone(button, target, args);
        if (zone == "group") model.Group(moving.Id, target.Id);
        else model.Reorder(moving.Id, target.Id, zone == "after");
        args.Effects = DragDropEffects.Move;
        args.Handled = true;
    }

    private void OverPage(object sender, DragEventArgs args)
    {
        if (moving == null) return;
        var x = args.GetPosition(Tiles).X;
        direction = x < 0 ? -1 : x > Tiles.ActualWidth ? 1 : 0;
        if (direction == 0) turnDelay.Stop();
        else if (!turnDelay.IsEnabled) turnDelay.Start();
    }

    private void LeavePage(object sender, DragEventArgs args) => turnDelay.Stop();
}
