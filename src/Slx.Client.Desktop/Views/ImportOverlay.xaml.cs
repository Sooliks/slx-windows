using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Slx.Client.Desktop.ViewModels;
namespace Slx.Client.Desktop.Views;

public partial class ImportOverlay : UserControl
{
    private bool syncing;
    public ImportOverlay()
    {
        InitializeComponent();
        DataContextChanged += (_, change) =>
        {
            if (change.OldValue is MainViewModel previous) previous.PropertyChanged -= OnChange;
            if (change.NewValue is MainViewModel current) current.PropertyChanged += OnChange;
            SyncInput();
        };
        IsVisibleChanged += (_, _) => SyncInput();
    }
    internal void FocusLink() { LinkInput.Focus(); LinkInput.SelectAll(); }
    private void InputChanged(object sender, RoutedEventArgs args)
    {
        if (!syncing && DataContext is MainViewModel { CanEditImport: true } model)
            model.ImportLink = LinkInput.Password;
    }
    private void OnChange(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(MainViewModel.ImportLink)) SyncInput();
    }
    private void SyncInput()
    {
        var link = IsVisible && DataContext is MainViewModel model ? model.ImportLink : "";
        if (LinkInput.Password == link) return;
        syncing = true;
        try { LinkInput.Password = link; if (link.Length > 0) LinkInput.SelectAll(); }
        finally { syncing = false; }
    }
}
