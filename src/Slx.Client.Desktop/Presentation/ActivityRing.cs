using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace Slx.Client.Desktop.Presentation;

// A bounded turn on entry, followed by a static arc. Never schedules work between real operations.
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
        IsVisibleChanged += (_, change) =>
        {
            if (change.NewValue is true && Motion.IsEnabled(this))
                MotionLifetime.Start(this, turn, RotateTransform.AngleProperty, Motion.OneShot(-360, 0, Motion.Route));
        };
    }

    private static readonly Geometry Arc = MakeArc();
    private static Geometry MakeArc()
    {
        var arc = Geometry.Parse("M9,2 A7,7 0 1 1 2,9");
        arc.Freeze();
        return arc;
    }
    protected override void OnRender(DrawingContext dc)
    {
        var pen = new Pen(Foreground, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.PushOpacity(.22);
        dc.DrawEllipse(null, pen, new Point(9, 9), 7, 7);
        dc.Pop();
        dc.DrawGeometry(null, pen, Arc);
    }
}
