using System.Windows.Controls;
using System.Windows.Input;
using AetherDesktop.Core.Search;

namespace AetherDesktop.App.Modules.Recovery;

public partial class RecoveryPane : UserControl
{
    public RecoveryPane() => InitializeComponent();

    private async void CaptureKey(object sender, KeyEventArgs args)
    {
        var key = args.Key == Key.System ? args.SystemKey : args.Key;
        if (key is Key.Tab or Key.Escape or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin) return;
        args.Handled = true;
        if (!args.IsRepeat && DataContext is RecoveryViewModel model)
            await model.SetKeyAsync(new Shortcut((int)Keyboard.Modifiers, KeyInterop.VirtualKeyFromKey(key)));
    }
}
