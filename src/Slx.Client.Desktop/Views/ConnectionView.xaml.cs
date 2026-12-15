using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Slx.Client.Desktop.ViewModels;
namespace Slx.Client.Desktop.Views;
public partial class ConnectionView : UserControl
{
    // Only the clock repaints each second. Service observations keep their own cadence.
    private readonly DispatcherTimer clock = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
    private Window? owner;
    public ConnectionView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            owner = Window.GetWindow(this);
            if (owner != null) owner.StateChanged += UpdateClock;
            UpdateClock(null, EventArgs.Empty);
        };
        Unloaded += (_, _) =>
        {
            clock.Stop();
            if (owner != null) owner.StateChanged -= UpdateClock;
            owner = null;
        };
        ConnectionFacts.IsVisibleChanged += (_, _) => UpdateClock(null, EventArgs.Empty);
        clock.Tick += (_, _) =>
        {
            if (DataContext is MainViewModel model) model.RefreshElapsed();
        };
    }
    private void UpdateClock(object? sender, EventArgs args)
    {
        clock.IsEnabled = owner is { IsVisible: true, WindowState: not WindowState.Minimized }
            && ConnectionFacts.IsVisible;
    }
}
