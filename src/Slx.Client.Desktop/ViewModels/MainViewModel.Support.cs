using System.Windows;
using CommunityToolkit.Mvvm.Input;
using Slx.Client.Core;
using Slx.Client.Desktop.Localization;
using Slx.Client.Desktop.Presentation;
using Slx.Client.Windows;
namespace Slx.Client.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private string[] networkTools = [];
    private DateTimeOffset? toolsAt;
    private long nextToolsCheck;
    private bool checkingTools;
    private string? lastError, preview, reportNotice, receipt;
    private StoredSubscription? reportOwner;
    private readonly CancellationTokenSource supportLifetime = new();
    public RelayCommand PrepareReportCommand { get; private set; } = null!;
    public RelayCommand CloseReportCommand { get; private set; } = null!;
    public AsyncRelayCommand SubmitReportCommand { get; private set; } = null!;
    public AsyncRelayCommand CheckToolsCommand { get; private set; } = null!;
    public string ReportPreview => preview ?? "";
    public string ReportResult => reportNotice is null ? "" : Text.Catalog[reportNotice] + (receipt is null ? "" : "  " + receipt);
    public bool HasReceipt => receipt is not null;
    public bool HasReportResult => reportNotice is not null;
    public bool HasReportPreview => preview is not null;
    public bool CanPrepareReport => saved is not null && preview is null;
    public string ErrorHistory => string.Join(Environment.NewLine, recentErrors.AsEnumerable().Reverse().Select(e =>
        $"{e.At.ToLocalTime():HH:mm:ss}   {e.Code}"));
    public bool HasHistory => recentErrors.Count != 0;
    private bool IsNetworkFault => LastServiceCode is "VPN_PROBE_FAILED" or "VPN_DNS_FAILED" or "VPN_DNS_ROUTE_FAILED"
        or "VPN_TRAFFIC_ROUTE_FAILED" or "TUN_ADAPTER_CONFLICT" or "OUTBOUND_INTERFACE_UNAVAILABLE" or "ENDPOINT_TIMEOUT"
        or "ENDPOINT_UNREACHABLE" or "HEALTH_PROBE_FAILED" or "TRAFFIC_PROTECTION_FAILED" or "NETWORK_UNAVAILABLE";
    public bool ShowConflict => toolsAt is not null && networkTools.Length > 0 && IsNetworkFault;
    public string ToolsSummary => toolsAt is not { } at ? Text.Catalog["ToolsUnknown"]
        : $"{at.ToLocalTime():HH:mm:ss}  " + (networkTools.Length == 0 ? Text.Catalog["ToolsClear"] :
            Text.Catalog["ToolsFound"] + " " + string.Join(", ", networkTools.Select(x => x == "Winws" ? "Zapret / winws" : x)));
    public string ConflictHint => ToolsSummary + ". " + Text.Catalog["ToolsHint"];

    private void InitializeSupport()
    {
        PrepareReportCommand = new(() =>
        {
            if (!CanPrepareReport) return;
            preview = CaptureReport(); reportOwner = saved; receipt = reportNotice = null;
            NotifyReport();
        });
        SubmitReportCommand = new(SendReportAsync);
        CloseReportCommand = new(() => { if (!SubmitReportCommand.IsRunning) ResetReport(); });
        CheckToolsCommand = new(() => CheckToolsAsync(true), () => !ToolBusy && !checkingTools);
        ToolActionCommand = new(RunToolActionAsync, target => target != null && !ToolBusy && !checkingTools && !UpdateInProgress && !HasUpdateMaintenance);
        ToolSettingsCommand = new(() => OpenLink("ms-settings:appsfeatures"));
    }
    private void RememberError(string? code)
    {
        var next = CleanCode(code);
        if (next is null or "OK" || lastError == next && recentErrors.Count > 0 && DateTimeOffset.UtcNow - recentErrors[^1].At < TimeSpan.FromMinutes(2)) return;
        lastError = next;
        recentErrors.Add(new(DateTimeOffset.UtcNow, next));
        if (recentErrors.Count > 12) recentErrors.RemoveAt(0);
        OnPropertyChanged(nameof(ErrorHistory)); OnPropertyChanged(nameof(HasHistory));
        if (persistPreferences && IsNetworkFault) _ = CheckToolsAsync(false);
    }
    private async Task CheckToolsAsync(bool manual)
    {
        if (checkingTools || ToolBusy || disposed || !manual && Environment.TickCount64 < nextToolsCheck) return;
        checkingTools = true;
        CheckToolsCommand.NotifyCanExecuteChanged(); ToolActionCommand.NotifyCanExecuteChanged();
        try
        {
            var (tools, services) = await Task.Run(() => (NetworkTools.Observe(), ToolService.Observe()));
            if (disposed) return;
            nextToolsCheck = Environment.TickCount64 + 45000;
            ApplyToolScan(tools, services);
        }
        finally
        {
            checkingTools = false;
            CheckToolsCommand.NotifyCanExecuteChanged(); ToolActionCommand.NotifyCanExecuteChanged();
        }
    }
    private void ObserveSupportState()
    {
        if (disposed) return;
        _ = CheckUnavailableAppsAsync();
        if (LastServiceCode != null) RememberError(LastServiceCode);
        else if (statusFresh && status?.Phase == TunnelPhase.Connected) lastError = null;
        if (reportOwner is not null && saved?.Url != reportOwner.Url) ResetReport();
        if (persistPreferences && (IsNetworkFault || Page == "help")) _ = CheckToolsAsync(false);
        OnPropertyChanged(nameof(CanPrepareReport)); OnPropertyChanged(nameof(ShowConflict));
    }
    private void ResetReport()
    {
        preview = receipt = reportNotice = null; reportOwner = null; NotifyReport();
    }
    private void NotifyReport()
    {
        Updates.RefreshInstallAvailability();
        OnPropertyChanged(nameof(HasReceipt)); OnPropertyChanged(nameof(ReportPreview)); OnPropertyChanged(nameof(HasReportPreview));
        OnPropertyChanged(nameof(ReportResult)); OnPropertyChanged(nameof(HasReportResult)); OnPropertyChanged(nameof(CanPrepareReport));
    }
    internal Func<string, CancellationToken, Task<string>>? SubmitOverride { get; set; }
    private async Task SendReportAsync()
    {
        if (disposed || preview is not { } body || saved is null || saved.Url != reportOwner?.Url) return;
        reportNotice = "ReportSending"; NotifyReport();
        try
        {
            var result = SubmitOverride is not null ? await SubmitOverride(body, supportLifetime.Token)
                : await new ReportClient().SendAsync(saved.Url, store.GetOrCreateInstallationId(), body, supportLifetime.Token);
            if (disposed || preview != body) return;
            receipt = result; reportNotice = "ReportSuccess"; preview = null;
        }
        catch (ClientFault fault)
        {
            if (disposed || preview != body) return;
            reportNotice = fault.Code switch
            {
                "REPORT_LIMIT" => "ReportLimit", "REPORT_DEVICE" or "INVALID_URL" => "ReportDevice",
                "REPORT_CLOCK" => "ReportClock", "REPORT_SIZE" or "REPORT_INVALID" => "ReportInvalid",
                "STORAGE_UNAVAILABLE" => "FaultStorage", _ => "ReportUnknown"
            };
        }
        finally { if (!disposed) NotifyReport(); }
    }
}
