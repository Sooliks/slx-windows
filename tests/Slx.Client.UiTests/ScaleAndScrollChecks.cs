using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Slx.Client.Desktop;
using Xunit;
namespace Slx.Client.UiTests;

internal static class ScaleAndScrollChecks
{
    internal static void Run(MainWindow window)
    {
        var scroll = Sta.Descendants<ScrollViewer>(window).Single(x => x.Name == "ConnectionScroll");
        var bar = Sta.Descendants<ScrollBar>(scroll).Single(x => x.Orientation == Orientation.Vertical && x.IsVisible);
        var thumb = Sta.Descendants<Thumb>(bar).Single();
        Assert.True(thumb.ActualWidth >= 10);
        Assert.True(scroll.ScrollableHeight > 40);
        scroll.ScrollToHome(); Sta.Pump();
        scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120)
            { RoutedEvent = Mouse.MouseWheelEvent });
        Sta.Pump(); Assert.True(scroll.VerticalOffset > 0);
        ScrollBar.ScrollToTopCommand.Execute(null, scroll); Sta.Pump();
        Assert.Equal(0, scroll.VerticalOffset);
        ScrollBar.LineDownCommand.Execute(null, scroll); Sta.Pump(); Assert.True(scroll.VerticalOffset > 0);
        scroll.ScrollToHome(); Sta.Pump();
        thumb.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        thumb.RaiseEvent(new DragDeltaEventArgs(0, 24) { RoutedEvent = Thumb.DragDeltaEvent });
        thumb.RaiseEvent(new DragCompletedEventArgs(0, 24, false) { RoutedEvent = Thumb.DragCompletedEvent });
        Sta.Pump(); Assert.True(scroll.VerticalOffset > 0);
        scroll.ScrollToTop(); Sta.Pump();
        Assert.True(scroll.ExtentWidth <= scroll.ViewportWidth + 1);
        // Offscreen output scales only. Moving between physical monitors requires separate OS acceptance.
        var card = Sta.Descendants<Border>(window).Single(x => x.Name == "StatusCard");
        foreach (double scale in new[] { 1.25, 1.5, 2.0 })
        {
            var surface = new DrawingVisual();
            using (var draw = surface.RenderOpen())
                draw.DrawRectangle(new VisualBrush(card), null, new Rect(card.RenderSize));
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(card.ActualWidth * scale),
                (int)Math.Ceiling(card.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(surface);
            Assert.Equal(96 * scale, bitmap.DpiX, 2);
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            Assert.True(pixels.Distinct().Count() > 64);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = System.IO.File.Create(System.IO.Path.Combine(AppContext.BaseDirectory, $"card-{scale * 100}.png"));
            encoder.Save(file);
        }
    }
}
