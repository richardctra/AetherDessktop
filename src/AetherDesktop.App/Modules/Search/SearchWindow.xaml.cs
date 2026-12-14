using AetherDesktop.Windows.Personalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AetherDesktop.Core.Search;
using AetherDesktop.Windows.Search;

namespace AetherDesktop.App.Modules.Search;

public partial class SearchWindow : Window
{
    private readonly SearchViewModel model;
    private bool executing;
    private bool exiting;

    public SearchWindow(SearchViewModel model)
    {
        this.model = model;
        InitializeComponent();
        DataContext = model;
        model.ToggleRequested += Toggle;
        Deactivated += (_, _) => { if (!executing && !exiting && IsVisible) Hide(); };
        IsVisibleChanged += (_, _) => { if (!IsVisible && !exiting) model.Reset(); };
        Closing += (_, e) =>
        {
            if (exiting) return;
            e.Cancel = true;
            Hide();
        };
    }

    public void ShutdownSearch()
    {
        exiting = true;
        model.ToggleRequested -= Toggle;
        Close();
    }

    public void Toggle()
    {
        if (executing || exiting) return;
        if (IsVisible) { Hide(); return; }
        var area = Displays.For(Displays.Style.Search).Work;
        Width = Math.Min(680, area.Width - 24);
        Height = Math.Min(440, area.Height - 24);
        Displays.Position(this, Displays.Style.Search, Width, Height, 8);
        model.Reset();
        Show();
        Displays.Position(this, Displays.Style.Search, Width, Height, 8);
        Activate();
        Dispatcher.InvokeAsync(() => Keyboard.Focus(Input), DispatcherPriority.Input);
    }

    private void ClosePanel(object sender, RoutedEventArgs e) => Hide();

    private async void HandleKey(object sender, KeyEventArgs args)
    {
        if (executing) return;
        var key = args.Key;
        if (key == Key.Escape) Hide();
        else if (key == Key.Enter && args.IsRepeat) { args.Handled = true; return; }
        else if (key == Key.Enter && !args.IsRepeat && Keyboard.FocusedElement is not Button)
        {
            args.Handled = true;
            await ExecuteAsync(Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
            return;
        }
        else if (key is Key.Up or Key.Down or Key.PageUp or Key.PageDown && Matches.Items.Count > 0)
        {
            var index = Matches.SelectedIndex + (key switch { Key.Up => -1, Key.Down => 1, Key.PageUp => -4, _ => 4 });
            Matches.SelectedIndex = Math.Clamp(index, 0, Matches.Items.Count - 1);
            Matches.ScrollIntoView(Matches.SelectedItem);
        }
        else return;
        args.Handled = true;
    }

    private async void OpenRow(object sender, MouseButtonEventArgs args)
    {
        if (args.OriginalSource is not DependencyObject source ||
            ItemsControl.ContainerFromElement(Matches, source) is not ListBoxItem { DataContext: SearchRow row }) return;
        args.Handled = true;
        model.Selected = row;
        await ExecuteAsync(false);
    }

    public async Task ExecuteAsync(bool reveal)
    {
        if (executing || model.Selected is not { } row) return;
        var hit = row.Hit;
        if (hit.Kind == ResultKind.Recent)
        {
            model.Query = hit.Target;
            Input.Focus();
            Input.CaretIndex = model.Query.Length;
            return;
        }
        var raw = model.Query.Trim();
        executing = true;
        try
        {
            var confirmed = false;
            if (hit.Kind is ResultKind.Shutdown or ResultKind.Restart or ResultKind.Sleep)
            {
                confirmed = MessageBox.Show(this, (string)FindResource("SearchConfirm"), row.Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
                if (!confirmed) return;
            }
            if (hit.Kind == ResultKind.Calculation) Clipboard.SetText(hit.Target);
            else if (!await Task.Run(() => SearchActions.Open(hit, reveal, confirmed)))
            {
                model.Status = (string)FindResource("SearchFailed");
                return;
            }
            model.Record(raw, hit);
            Hide();
        }
        catch (Exception) { model.Status = (string)FindResource("SearchFailed"); }
        finally { executing = false; }
    }
}
