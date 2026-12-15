using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Slx.Client.Desktop.Presentation;
using Slx.Client.Desktop.ViewModels;
namespace Slx.Client.Desktop.Views;

public partial class NavigationRail : UserControl
{
    // One window-local preference. Resizing across the automatic breakpoint must not reset it.
    private bool folded;
    public static readonly DependencyProperty NarrowProperty = DependencyProperty.Register(nameof(Narrow),
        typeof(bool), typeof(NavigationRail), new PropertyMetadata(false, (d, _) => ((NavigationRail)d).SyncWidth()));
    private static readonly DependencyPropertyKey CompactKey = DependencyProperty.RegisterReadOnly(nameof(Compact),
        typeof(bool), typeof(NavigationRail), new PropertyMetadata(false));
    public static readonly DependencyProperty CompactProperty = CompactKey.DependencyProperty;
    public bool Narrow { get => (bool)GetValue(NarrowProperty); set => SetValue(NarrowProperty, value); }
    public bool Compact => (bool)GetValue(CompactProperty);
    public NavigationRail() => InitializeComponent();
    private void SyncWidth() => SetValue(CompactKey, Narrow || folded);
    private void Toggle_Click(object sender, RoutedEventArgs args)
    {
        Toggle();
    }
    private void Toggle()
    {
        if (Narrow) return;
        folded = !folded;
        SyncWidth();
        Motion.Enter(Destinations, 3);
    }

    internal bool TryShortcut(Key key, ModifierKeys modifiers)
    {
        if (modifiers != ModifierKeys.Control || !IsEnabled || DataContext is not MainViewModel { IsOverlayVisible: false } vm)
            return false;
        if (key == Key.B && !Narrow)
        {
            Toggle();
            return true;
        }
        var destination = key switch
        {
            Key.D1 or Key.NumPad1 => HomeLink,
            Key.D2 or Key.NumPad2 => AppsLink,
            Key.D3 or Key.NumPad3 => SettingsLink,
            Key.D4 or Key.NumPad4 => HelpLink,
            _ => null
        };
        if (destination?.CommandParameter is not string page || !vm.NavigateCommand.CanExecute(page)) return false;
        if (vm.Page != page) vm.NavigateCommand.Execute(page);
        destination.Focus();
        return true;
    }
}
