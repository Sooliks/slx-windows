using Slx.Client.Core;
using Slx.Client.Desktop.Localization;
using Slx.Client.Windows;
namespace Slx.Client.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private bool checkingRules;
    private long nextRuleCheck;
    private string[] suspectApps = [];
    // Only the local UI can display the names. The report contains counts and codes.
    public bool HasSuspectApps => suspectApps.Length > 0;
    public string SuspectApps => Text.Catalog["CheckAppPaths"] + " " + string.Join(", ", suspectApps);

    private async Task CheckUnavailableAppsAsync()
    {
        if (checkingRules || !persistPreferences || !IsSelectedMode || disposed) return;
        if (LastServiceCode?.StartsWith("TRAFFIC_APPLICATION_", StringComparison.Ordinal) != true)
        {
            if (HasSuspectApps) ShowSuspectApps([]);
            nextRuleCheck = 0;
            return;
        }
        if (Environment.TickCount64 < nextRuleCheck) return;
        checkingRules = true;
        var source = Applications.Where(app => app.Enabled).Select(app => (app.Name, Rules: app.ToRules().ToArray())).ToArray();
        long revision = routingChangeVersion;
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(supportLifetime.Token);
        budget.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            var labels = await Task.Run(() => source.Where(item =>
                VersionedApplicationPaths.HasUnavailablePath(item.Rules, budget.Token)).Select(item => item.Name).ToArray(), budget.Token);
            if (disposed || budget.IsCancellationRequested || routingChangeVersion != revision || !IsSelectedMode ||
                LastServiceCode?.StartsWith("TRAFFIC_APPLICATION_", StringComparison.Ordinal) != true) return;
            ShowSuspectApps(labels);
        }
        catch (OperationCanceledException) { }
        finally { checkingRules = false; nextRuleCheck = Environment.TickCount64 + 10000; }
    }

    private void ShowSuspectApps(string[] labels)
    {
        suspectApps = labels;
        OnPropertyChanged(nameof(HasSuspectApps)); OnPropertyChanged(nameof(SuspectApps));
    }
}
