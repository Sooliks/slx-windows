using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace Slx.Client.Desktop.Presentation;

/// <summary>Illustration, never a topology or a traffic graph. One frozen projection for all frames and themes.</summary>
public sealed class RouteGlobe : FrameworkElement
{
    private static readonly Geometry Dots = Project(true), GridLines = Project(false);
    private static readonly Geometry Flight = Frozen("M 12,94 C 60,85 105,-10 154,35 C 170,49 182,68 232,44");
    private static readonly Geometry Orbit = Frozen("M 16,118 C 40,158 236,62 216,26 C 212,19 198,19 184,23 M 50,87 Q 8,113 16,118");
    public static readonly DependencyProperty InkProperty = DependencyProperty.Register(nameof(Ink), typeof(Brush), typeof(RouteGlobe),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, Changed));
    public static readonly DependencyProperty ConnectedProperty = DependencyProperty.Register(nameof(Connected), typeof(bool), typeof(RouteGlobe),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, Changed));
    public Brush Ink { get => (Brush)GetValue(InkProperty); set => SetValue(InkProperty, value); }
    public bool Connected { get => (bool)GetValue(ConnectedProperty); set => SetValue(ConnectedProperty, value); }
    private readonly TranslateTransform drift = new();
    public RouteGlobe()
    {
        ClipToBounds = true;
        RenderTransform = drift;
        IsVisibleChanged += (_, _) => { if (IsVisible) Sweep(); };
    }
    private static void Changed(DependencyObject target, DependencyPropertyChangedEventArgs _) => ((RouteGlobe)target).Sweep();
    private void Sweep()
    {
        if (!Motion.IsEnabled(this) || ActualWidth < 98) return;
        MotionLifetime.Start(this, drift, TranslateTransform.XProperty,
            new DoubleAnimation(Math.Clamp(drift.X + (Connected ? -9 : 9), -12, 12), 0, Motion.Route) { EasingFunction = Motion.Ease });
        MotionLifetime.Start(this, this, OpacityProperty, new DoubleAnimation(0.52, 1, Motion.Confirm) { EasingFunction = Motion.Ease });
    }
    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 98 || ActualHeight < 60 || SystemParameters.HighContrast || Ink is not SolidColorBrush ink) return;
        double scale = Math.Min(ActualWidth / 240, (ActualHeight + 25) / 158);
        dc.PushTransform(new TranslateTransform((ActualWidth - scale * 240) / 2, (ActualHeight - scale * 158) / 2));
        dc.PushTransform(new ScaleTransform(scale, scale));
        Color c = ink.Color;
        var haze = new RadialGradientBrush(Color.FromArgb(Connected ? (byte)73 : (byte)30, c.R, c.G, c.B),
            Color.FromArgb(0, c.R, c.G, c.B)) { GradientOrigin = new Point(.48, .4) };
        dc.DrawEllipse(haze, null, new Point(120, 71), 119, 108);
        dc.PushOpacity(Connected ? .25 : .16);
        dc.DrawGeometry(null, new Pen(ink, .75), GridLines);
        dc.DrawEllipse(null, new Pen(ink, 1.2), new Point(120, 78), 70, 70);
        dc.DrawEllipse(null, new Pen(ink, .65) { DashStyle = DashStyles.Dash }, new Point(120, 78), 78, 78);
        dc.Pop();
        dc.PushOpacity(Connected ? .85 : .49);
        dc.DrawGeometry(ink, null, Dots);
        dc.Pop();
        dc.PushOpacity(.53);
        dc.DrawGeometry(null, new Pen(ink, 1.1), Orbit);
        dc.Pop();
        dc.DrawGeometry(null, new Pen(ink, 1.65) { DashStyle = Connected ? DashStyles.Solid : DashStyles.Dash }, Flight);
        foreach (var point in new[] { new Point(12, 94), new Point(154, 35), new Point(232, 44) })
        {
            dc.PushOpacity(.2); dc.DrawEllipse(ink, null, point, 8, 8); dc.Pop();
            dc.DrawEllipse(ink, null, point, 3.25, 3.25);
        }
        dc.Pop(); dc.Pop();
    }
    private static Geometry Frozen(string data)
    {
        var shape = Geometry.Parse(data); shape.Freeze(); return shape;
    }
    private static Geometry Project(bool land)
    {
        // Simplified coastline in lon/lat with a view centred on Europe and northern Africa.
        var coast = Frozen("M-17,15 L-6,36 9,37 12,32 28,32 34,28 43,12 51,12 42,0 40,-11 34,-20 27,-34 18,-34 12,-18 9,-1 4,6 -8,4 -17,11Z "
            + "M-9,36 L-9,44 -2,44 -5,48 10,54 15,53 23,60 28,69 52,66 66,71 100,76 140,63 127,43 119,30 106,21 105,9 97,19 87,22 77,7 69,22 58,26 44,13 34,31 26,41 17,45 13,40 8,44 2,42Z "
            + "M4,58 L19,70 28,71 19,62 15,56Z M-9,51 L-5,59 1,51Z M-52,57 L-72,76 -23,83 -13,70Z M-24,63 L-16,67 -13,64Z M44,-22 L50,-13 48,-25Z");
        const double rad = Math.PI / 180;
        double tilt = 31 * rad, sin = Math.Sin(tilt), cos = Math.Cos(tilt);
        var result = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var ctx = result.Open())
        {
            void Line(bool parallel, int start)
            {
                bool pen = false;
                for (int i = parallel ? -180 : -90; i <= (parallel ? 180 : 90); i += land ? 3 : 2)
                {
                    double lon = parallel ? i : start, lat = parallel ? start : i;
                    double angle = (lon - 21) * rad, phi = lat * rad, depth = Math.Cos(angle) * Math.Cos(phi);
                    if (Math.Sin(phi) * sin + depth * cos < .025) { pen = false; continue; }
                    var point = new Point(120 + 70 * Math.Cos(phi) * Math.Sin(angle), 78 - 70 * (Math.Sin(phi) * cos - depth * sin));
                    if (!land)
                    {
                        if (pen) ctx.LineTo(point, true, true); else ctx.BeginFigure(point, false, false);
                        pen = true;
                    }
                    else if (coast.FillContains(new Point(lon, lat)))
                    {
                        double r = .63 + .72 * Math.Cos(phi);
                        ctx.BeginFigure(new Point(point.X - r, point.Y), true, true);
                        ctx.LineTo(new Point(point.X, point.Y - r), true, false);
                        ctx.LineTo(new Point(point.X + r, point.Y), true, false);
                        ctx.LineTo(new Point(point.X, point.Y + r), true, false);
                    }
                }
            }
            for (int lat = -80; lat <= 80; lat += land ? 3 : 20) Line(true, lat);
            if (!land) for (int lon = -180; lon < 180; lon += 20) Line(false, lon);
        }
        result.Freeze(); return result;
    }
}
