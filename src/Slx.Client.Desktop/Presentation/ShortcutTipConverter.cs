using System.Globalization;
using System.Windows.Data;
namespace Slx.Client.Desktop.Presentation;

public sealed class ShortcutTipConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is [string label, string keys] ? $"{label}   ·   {keys}" : "";
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
