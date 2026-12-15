using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Slx.Client.Desktop.Presentation;
namespace Slx.Client.Desktop.Views;
public partial class ApplicationsView : UserControl
{
    public ApplicationsView()
    {
        InitializeComponent();
        // Click bubbles before the command sets the filter. Scroll only for an existing rule.
        Library.AddHandler(Button.ClickEvent, new RoutedEventHandler((_, args) =>
        {
            if (args.OriginalSource is not Button { CommandParameter: LibraryEntry { IsAdded: true } }) return;
            Dispatcher.InvokeAsync(() =>
            {
                if (IsLoaded) SectionNavigation.Jump.Execute(SelectionTitle);
            }, DispatcherPriority.Loaded);
        }));
    }
}
