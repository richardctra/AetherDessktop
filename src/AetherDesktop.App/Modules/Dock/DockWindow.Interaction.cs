using AetherDesktop.Windows.Personalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AetherDesktop.Core.Models;
using AetherDesktop.Windows.WindowManagement;

namespace AetherDesktop.App.Modules.Dock;

public partial class DockWindow
{
    private readonly DispatcherTimer dwell = new();
    private readonly DispatcherTimer dismiss = new() { Interval = TimeSpan.FromMilliseconds(320) };
    private readonly DispatcherTimer hideDelay = new() { Interval = TimeSpan.FromMilliseconds(900) };
    private readonly DispatcherTimer edge = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private ShellAttention? attention;
    private Button? hovered;
    private PreviewWindow? preview;
    private ContextMenu? menuOpen;
    private DockTile? previewTile;
    private bool closing;
    private bool tucked;
    private bool launchpadActive;
    public void SetLaunchpadActive(bool active)
    {
        launchpadActive = active;
        UpdateVisibility();
    }
    private bool Suppressed => launchpadActive || !model.Visible || model.Gaming && model.AnyFullscreen || model.HideFullscreen && model.Fullscreen;
    private bool Busy => Tray.IsOpen || IsMouseOver || dragging || IsMouseCaptured || preview != null || menuOpen != null;

    private void InitializeInteraction()
    {
        var handle = new WindowInteropHelper(this).Handle;
        DesktopWindows.ConfigureDock(handle);
        attention = new ShellAttention(handle);
        model.AttentionSupported = attention.Available;
        attention.Requested += model.RequestAttention;
        model.SnapshotChanged += UpdatePreview;
        dwell.Tick += (_, _) => { dwell.Stop(); ShowPreview(); };
        dismiss.Tick += (_, _) => { dismiss.Stop(); if (preview?.IsMouseOver != true) ClosePreview(); };
        hideDelay.Tick += (_, _) =>
        {
            hideDelay.Stop();
            if (!Busy && model.AutoHide && !Suppressed)
            {
                if (CursorNearEdge()) { ScheduleHide(); return; }
                tucked = true;
                Hide();
                edge.Start();
            }
        };
        edge.Tick += (_, _) =>
        {
            if (!tucked || Suppressed || !CursorNearEdge()) return;
            tucked = false;
            edge.Stop();
            Show();
            ScheduleHide();
        };
        ContentRendered += (_, _) => UpdateVisibility();
        MouseEnter += (_, _) => hideDelay.Stop();
        MouseLeave += (_, _) => ScheduleHide();
        PreviewMouseDown += (_, _) => ClosePreview();
        PreviewMouseWheel += (_, _) => ClosePreview();
        Closing += (_, _) => StopInteraction();
    }

    private bool CursorNearEdge()
    {
        if (!DesktopState.TryCursor(out int x, out int y)) return false;
        var screen = dockScreen ??= Displays.For(Displays.Style.Dock);
        var px = x / screen.Scale;
        var py = y / screen.Scale;
        return DockBehavior.NearEdge(px, py, Left, ActualWidth, screen.Work.Bottom, screen.Pixels.Bottom / screen.Scale)
            || (px >= Left && px <= Left + ActualWidth && py >= Top && py <= Top + ActualHeight);
    }

    private void StopInteraction()
    {
        closing = true;
        Tray.IsOpen = false;
        model.SnapshotChanged -= UpdatePreview;
        dwell.Stop();
        dismiss.Stop();
        hideDelay.Stop();
        edge.Stop();
        if (menuOpen != null) menuOpen.IsOpen = false;
        ClosePreview();
        attention?.Dispose();
    }

    private void UpdateVisibility()
    {
        if (closing || !IsInitialized) return;
        hideDelay.Stop();
        if (Suppressed)
        {
            Tray.IsOpen = false;
            ClosePreview();
            hideDelay.Stop();
            edge.Stop();
            tucked = false;
            if (menuOpen != null) menuOpen.IsOpen = false;
            if (IsVisible) Hide();
        }
        else
        {
            if (!model.AutoHide) { edge.Stop(); tucked = false; }
            if (!tucked && !IsVisible) Show();
            ScheduleHide();
        }
    }

    private void ScheduleHide()
    {
        if (!closing && !Suppressed && !tucked && model.AutoHide && !Busy)
        {
            hideDelay.Stop();
            hideDelay.Start();
        }
    }

    private void PresentMenu(ContextMenu menu)
    {
        ClosePreview();
        menuOpen = menu;
        hideDelay.Stop();
        menu.Closed += (_, _) => { menuOpen = null; ScheduleHide(); };
        menu.IsOpen = true;
    }

    private void EnterTile(object sender, MouseEventArgs args)
    {
        if (dragging || Tray.IsOpen || menuOpen != null || sender is not Button { DataContext: DockTile tile } button) return;
        if (previewTile != tile) ClosePreview();
        dismiss.Stop();
        hovered = button;
        AnimateTiles();
        if (!tile.Item.Running || !model.Previews) return;
        ToolTipService.SetIsEnabled(button, false);
        StartDwell();
    }

    private void StartDwell()
    {
        dwell.Stop();
        if (hovered == null || !model.Previews || preview != null) return;
        dwell.Interval = TimeSpan.FromMilliseconds(model.PreviewDelay);
        dwell.Start();
    }

    private void LeaveTile(object sender, MouseEventArgs args)
    {
        if (sender is not Button button || hovered != button) return;
        ToolTipService.SetIsEnabled(button, true);
        hovered = null;
        dwell.Stop();
        AnimateTiles();
        if (preview != null) dismiss.Start();
    }

    private void AnimateTiles()
    {
        var target = model.Magnify && !dragging ? hovered?.DataContext as DockTile : null;
        int index = target == null ? -1 : Items.Items.IndexOf(target);
        for (int i = 0; i < Items.Items.Count; i++)
        {
            if (Items.ItemContainerGenerator.ContainerFromIndex(i) is not ContentPresenter presenter ||
                presenter.ContentTemplate?.FindName("Art", presenter) is not Grid art) continue;
            var goal = index < 0 ? 1 : 1 + (DockBehavior.Magnification(i - index) - 1) * Displays.Style.Motion / 100d;
            if (art.RenderTransform is not ScaleTransform scale || scale.IsFrozen)
                art.RenderTransform = scale = new ScaleTransform();
            if (scale.GetAnimationBaseValue(ScaleTransform.ScaleXProperty) is double old && old == goal) continue;
            double from = scale.ScaleX;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = scale.ScaleY = goal;
            if (!SystemParameters.ClientAreaAnimation || Displays.Style.Motion == 0) continue;
            var animation = new DoubleAnimation(from, goal, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
        }
    }

    private void ShowPreview()
    {
        if (closing || !IsVisible || Suppressed || !model.Previews || dragging || menuOpen != null ||
            hovered is not { IsMouseOver: true, DataContext: DockTile tile } button || !tile.Item.Running ||
            Mouse.LeftButton == MouseButtonState.Pressed) return;
        var center = Left + button.TranslatePoint(new Point(button.ActualWidth / 2, 0), this).X;
        var panel = new PreviewWindow(tile.Label, tile.Item.Windows, center, Top + 6, source =>
        {
            ClosePreview();
            SelectWindow(source, false);
        });
        previewTile = tile;
        preview = panel;
        panel.MouseEnter += (_, _) => dismiss.Stop();
        panel.MouseLeave += (_, _) => { if (!closing && preview == panel) dismiss.Start(); };
        panel.Closed += (_, _) =>
        {
            if (preview != panel) return;
            preview = null;
            previewTile = null;
            ScheduleHide();
        };
        panel.Show();
    }

    private void UpdatePreview()
    {
        if (previewTile == null) return;
        if (!model.Tiles.Contains(previewTile) || !previewTile.Item.Running) ClosePreview();
        else preview?.Refresh(previewTile.Item.Windows);
    }

    private void ClosePreview()
    {
        dwell.Stop();
        dismiss.Stop();
        preview?.Close();
    }
}
