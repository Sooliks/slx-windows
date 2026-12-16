using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Slx.Client.Desktop.Presentation;
using Xunit;
namespace Slx.Client.UiTests;
internal static class ActivityRingChecks
{
    public static void Run(Window host)
    {
        var ring = new ActivityRing();
        host.Content = ring;
        Sta.Pump();
        var turn = Assert.IsType<RotateTransform>(ring.RenderTransform);
        Wait(1050);
        Assert.True(turn.HasAnimatedProperties, "Activity stopped while the operation was still visible");
        var before = turn.Angle;
        Wait(120);
        Assert.NotEqual(before, turn.Angle);
        host.WindowState = WindowState.Minimized; Sta.Pump();
        Assert.False(turn.HasAnimatedProperties);
        host.WindowState = WindowState.Normal; Sta.Pump();
        Assert.True(turn.HasAnimatedProperties);
        Motion.SystemPreferenceOverride = () => false;
        Assert.False(turn.HasAnimatedProperties);
        Motion.SystemPreferenceOverride = () => true;
        Assert.True(turn.HasAnimatedProperties);
        ring.Visibility = Visibility.Collapsed; Sta.Pump();
        Assert.False(turn.HasAnimatedProperties);
        ring.Visibility = Visibility.Visible; Sta.Pump();
        Assert.True(turn.HasAnimatedProperties);
        host.Content = null; Sta.Pump();
        Assert.False(turn.HasAnimatedProperties);
    }
    private static void Wait(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => frame.Continue = false;
        timer.Start();
        try { Dispatcher.PushFrame(frame); }
        finally { timer.Stop(); }
    }
}
