using System.IO;
using Slx.Client.Core;
using Slx.Client.Windows;
using Slx.Client.Desktop.Localization;
namespace Slx.Client.Desktop.ViewModels;
public sealed partial class MainViewModel
{
    private CancellationTokenSource? subscriptionOperation;
    internal Func<string, CancellationToken, Task<SubscriptionSnapshot>>? SubscriptionFetchOverride { get; set; }
    private VpnProfile? selectedProfile;
    public VpnProfile? SelectedProfile
    {
        get => selectedProfile;
        set
        {
            if (!SetProperty(ref selectedProfile, value) || value == null) return;
            preferences = preferences with { SelectedProfileId = value.Id };
            SavePreferences(); MarkConnectionChanged();
        }
    }
    public bool CanEditImport => !IsBusy && !UpdateInProgress;
    public bool IsImporting => ImportVisible && subscriptionOperation is not null;
    public bool IsRefreshingNow => IsSubscriptionRefreshing || (!ImportVisible && subscriptionOperation is not null);
    private void OpenImport()
    {
        if (!CanEditImport) return;
        CancelStartupRefresh(); ClearImport();
        ImportVisible = true; ClearMessage(); OfferClipboardLink();
    }
    private void ClearImport()
    {
        clipboardLink = "";
        ImportLink = "";
    }
    private Task ImportAsync()
    {
        if (!ImportVisible || !CanEditImport) return Task.CompletedTask;
        string link;
        try { link = SubscriptionClient.ValidateUrl(ImportLink.Trim()).AbsoluteUri; }
        catch (ClientFault) { Notice("FaultUrl"); return Task.CompletedTask; }
        return FetchSubscriptionAsync(link, true);
    }
    private void StopImport()
    {
        if (!IsImporting) return;
        // A cancelled read does not prove that the server discarded the binding.
        ++generation;
        var pending = subscriptionOperation;
        subscriptionOperation = null;
        pending?.Cancel();
        IsBusy = false;
        Notice("StoppedImport");
    }
    private Task RefreshAsync() => saved == null ? Task.CompletedTask : FetchSubscriptionAsync(saved.Url, false);
    private async Task FetchSubscriptionAsync(string url, bool importing)
    {
        if (IsBusy || UpdateInProgress || disposed) return;
        CancelStartupRefresh();
        var owner = ++generation;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        subscriptionOperation = timeout;
        ClearMessage(); IsBusy = true;
        try
        {
            var fetch = SubscriptionFetchOverride is not null ? SubscriptionFetchOverride(url, timeout.Token)
                : subscriptions.FetchAsync(url, store.GetOrCreateInstallationId(), Text.Catalog.Language, timeout.Token);
            var snapshot = await fetch.WaitAsync(timeout.Token);
            timeout.Token.ThrowIfCancellationRequested();
            if (owner != generation || disposed) return;
            ApplySubscription(url, snapshot);
            ImportVisible = false;
            ClearImport();
            OnPropertyChanged(nameof(IsOverlayVisible));
            OnPropertyChanged(nameof(SubscriptionTitle)); OnPropertyChanged(nameof(SubscriptionUpdated));
            OnPropertyChanged(nameof(SubscriptionExpiry));
            Notice(importing ? "Imported" : "Updated");
        }
        catch (Exception error) when (error is ClientFault or OperationCanceledException or IOException)
        {
            if (owner == generation && !disposed) ShowFault(error is ClientFault fault ? fault.Code : "NETWORK_UNAVAILABLE");
        }
        finally { if (owner == generation) { subscriptionOperation = null; IsBusy = false; } }
    }
    private async Task RemoveSubscriptionAsync()
    {
        if (IsBusy) return;
        CancelStartupRefresh();
        RemoveBlocked = false;
        if (IsTunnelActive) await ChangeTunnelAsync("disconnect");
        // Without a fresh confirmed off state the saved link stays; the dialog says why (no silent no-op).
        if (IsTunnelActive || !statusFresh) { RemoveBlocked = !disposed; return; }
        try
        {
            // Render checks and UI fixtures never touch the user's stored subscription.
            if (persistPreferences) store.ClearSubscription();
            saved = null; Profiles.Clear(); SelectedProfile = null;
            ImportLink = ""; RemoveVisible = false; ClearMessage();
            OnPropertyChanged(nameof(IsOverlayVisible)); OnPropertyChanged(nameof(SubscriptionTitle)); NotifyState();
        }
        catch (ClientFault) { Notice("FaultStorage"); }
    }
}
