using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Media;
namespace Slx.Client.Desktop.Presentation;

// Only this progress indicator loops. Its visibility is bound to the operation.
public sealed class ActivityRing : Control
{
    static ActivityRing() => ForegroundProperty.OverrideMetadata(typeof(ActivityRing),
        new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));
    private readonly RotateTransform turn = new();
    public ActivityRing()
    {
        Width = Height = 18;
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
        Focusable = false;
        SetResourceReference(ForegroundProperty, "Accent");
        RenderTransformOrigin = new Point(.5, .5);
        RenderTransform = turn;
        Loaded += Attach;
        Unloaded += Detach;
        IsVisibleChanged += VisibilityChanged;
    }

    private Window? host;
    private void Attach(object sender, RoutedEventArgs args)
    {
        Detach(sender, args);
        host = Window.GetWindow(this);
        if (host is null) return;
        host.StateChanged += Update;
        host.IsVisibleChanged += VisibilityChanged;
        Motion.PolicyChanged += Update;
        SystemParameters.StaticPropertyChanged += PreferenceChanged;
        Sync();
    }

    private void Detach(object sender, RoutedEventArgs args)
    {
        if (host is null) return;
        host.StateChanged -= Update;
        host.IsVisibleChanged -= VisibilityChanged;
        Motion.PolicyChanged -= Update;
        SystemParameters.StaticPropertyChanged -= PreferenceChanged;
        host = null;
        Sync();
    }

    private void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs args) => Sync();
    private void PreferenceChanged(object? sender, PropertyChangedEventArgs args) => Update(sender, args);
    private void Update(object? sender, EventArgs args)
    {
        if (Dispatcher.CheckAccess()) Sync();
        else _ = Dispatcher.InvokeAsync(Sync);
    }

    private void Sync()
    {
        bool run = host != null && Motion.IsEnabled(this);
        if (run == turn.HasAnimatedProperties) return;
        turn.BeginAnimation(RotateTransform.AngleProperty, run
            ? new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(900))
                { RepeatBehavior = RepeatBehavior.Forever }
            : null);
    }

    private static readonly Geometry Arc = MakeArc();
    private static Geometry MakeArc()
    {
        var arc = Geometry.Parse("M9,2 A7,7 0 1 1 2.94,12.5");
        arc.Freeze();
        return arc;
    }
    protected override void OnRender(DrawingContext dc)
    {
        var pen = new Pen(Foreground, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.PushOpacity(.16);
        dc.DrawEllipse(null, pen, new Point(9, 9), 7, 7);
        dc.Pop();
        dc.DrawGeometry(null, pen, Arc);
    }
}
