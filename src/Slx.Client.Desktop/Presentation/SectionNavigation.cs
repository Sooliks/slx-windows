using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Input;
namespace Slx.Client.Desktop.Presentation;

public static class SectionNavigation
{
    public static RelayCommand<TextBox> Clear { get; } = new(field =>
    {
        if (field is not { IsEnabled: true, IsReadOnly: false }) return;
        field.SetCurrentValue(TextBox.TextProperty, "");
        field.Focus();
    });

    public static RelayCommand<FrameworkElement> Jump { get; } = new(target =>
    {
        if (target is not { IsVisible: true, IsEnabled: true }) return;
        for (DependencyObject? parent = target; parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is not ScrollViewer scroll) continue;
            scroll.UpdateLayout();
            var y = target.TransformToAncestor(scroll).Transform(new Point()).Y;
            target.Focus();
            scroll.ScrollToVerticalOffset(Math.Max(0, scroll.VerticalOffset + y - 16));
            Motion.Enter(target, 3);
            return;
        }
    });
}
