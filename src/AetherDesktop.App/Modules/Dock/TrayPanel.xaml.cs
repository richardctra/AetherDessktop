using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AetherDesktop.Windows.Shell;

namespace AetherDesktop.App.Modules.Dock;

public partial class TrayPanel : UserControl
{
    private CancellationTokenSource? loading;
    public event Action? CloseRequested;
    public TrayPanel() => InitializeComponent();

    public void Clear()
    {
        loading?.Cancel();
        loading?.Dispose();
        loading = null;
        Entries.ItemsSource = null;
    }

    private void Message(string key)
    {
        Status.Visibility = Visibility.Visible;
        Status.SetResourceReference(TextBlock.TextProperty, key);
    }

    public async Task LoadAsync()
    {
        Clear();
        Message("TLoading");
        loading = new();
        var token = loading.Token;
        try
        {
            var icons = await NotificationArea.ReadAsync(token).WaitAsync(TimeSpan.FromSeconds(4), token);
            if (token.IsCancellationRequested) return;
            Entries.ItemsSource = icons;
            if (icons.Count == 0) Message("TEmpty");
            else Status.Visibility = Visibility.Collapsed;
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!token.IsCancellationRequested) Message("TEmpty"); }
    }

    private async void Refresh(object sender, RoutedEventArgs e) => await LoadAsync();
    private void Dismiss(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();
    private void Open(object sender, RoutedEventArgs e) => Activate(sender, false);

    private void Menu(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Activate(sender, true);
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; CloseRequested?.Invoke(); }
        if (e.Key == Key.Apps || e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift)
        {
            e.Handled = true;
            Activate(Keyboard.FocusedElement, true);
        }
    }

    private async void Activate(object? sender, bool context)
    {
        if (sender is not Button { DataContext: TrayIcon icon }) return;
        var request = loading;
        try
        {
            var success = await NotificationArea.OpenAsync(icon, context).WaitAsync(TimeSpan.FromSeconds(4));
            if (loading != request) return;
            if (success) CloseRequested?.Invoke();
            else Message("TChanged");
        }
        catch (TimeoutException) { if (loading == request) Message("TChanged"); }
    }

    private void Manage(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:taskbar") { UseShellExecute = true });
            CloseRequested?.Invoke();
        }
        catch (Exception) { Message("TEmpty"); }
    }
}
