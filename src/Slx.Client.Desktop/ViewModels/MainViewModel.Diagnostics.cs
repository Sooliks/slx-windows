using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using Slx.Client.Core;
using Slx.Client.Desktop.Presentation;
namespace Slx.Client.Desktop.ViewModels;
public sealed partial class MainViewModel
{
    public RelayCommand CopyDiagnosticsCommand { get; private set; } = null!;
    private void InitializeDiagnostics() => CopyDiagnosticsCommand = new RelayCommand(() =>
    {
        try { Clipboard.SetText(SafeDiagnostics); Notice("DiagnosticsCopied"); }
        catch (ExternalException) { Notice("DiagnosticsFailed"); }
    });
    private RelayCommand? copyReceipt;
    public RelayCommand CopyReceiptCommand => copyReceipt ??= new(() =>
    {
        if (receipt is null) return;
        try { Clipboard.SetText(receipt); Notice("ReceiptCopied"); }
        catch (ExternalException) { Notice("DiagnosticsFailed"); }
    });
    internal string SafeDiagnostics
    {
        get
        {
            var text = new StringBuilder();
            text.AppendLine(VersionLabel);
            text.AppendLine("Windows: " + Environment.OSVersion.Version);
            text.AppendLine("Captured UTC: " + DateTimeOffset.UtcNow.ToString("O"));
            text.AppendLine("Service observation: " + (statusFresh ? "current" : "unknown/stale"));
            text.AppendLine("Service version: " + (ReleaseVersion.TryParse(status?.ServiceVersion, out var serviceVersion)
                ? serviceVersion.Value : "unknown"));
            text.AppendLine("Service read UTC: " + (serviceReadAt?.ToString("O") ?? "none"));
            text.AppendLine("UI operation: " + (pendingControlAction is null ? "none" : pendingControlAction + ", pending"));
            if (controlOperationStartedAt is {} started) text.AppendLine($"UI operation started UTC: {started:O}");
            text.AppendLine("Phase: " + (status?.Phase.ToString() ?? "unknown"));
            text.AppendLine("Mode: " + (status?.Mode?.ToString() ?? "unknown"));
            text.AppendLine("Protection: " + (status?.ProtectionActive.ToString() ?? "unknown"));
            text.AppendLine("Probe passed: " + (status?.ProbePassed.ToString() ?? "unknown"));
            text.AppendLine("Confirmed connection in UI: " + IsConnected);
            if (OldProbe) text.AppendLine("Health confirmation: stale or inconsistent with the current session");
            text.AppendLine("Latest successful VPN observation UTC: " + (status?.LastHealthyAt?.ToString("O") ?? "unknown"));
            text.AppendLine("Application rules: " + (RulesPending ? "pending / not confirmed" : "no pending UI change"));
            text.AppendLine("Code: " + (LastServiceCode ?? "none"));
            text.AppendLine("Observed UTC: " + (status?.ObservedAt.ToString("O") ?? "unknown"));
            text.AppendLine("Observed meaning: service state publication; DNS and health observations have separate timestamps");
            if (status?.ConnectedAt is {} connected) text.AppendLine($"Connected UTC: {connected:O}");
            if (status?.Recovery is {} recovery)
                text.AppendLine($"Recovery: {recovery.Count}, {recovery.Cause}, {recovery.At:O}");
            TransportDiagnostics.Append(text, status?.TransportExecution);
            if (status?.TransportExecution is null && status?.Attempt is {} attempt)
            {
                // The profile name stays out of shared diagnostics, like addresses and the subscription link.
                string node = attempt.TransportIndex == 1 ? "selected server" : "same-location alternate";
                text.AppendLine($"Transport: {attempt.Transport} ({attempt.TransportIndex}/{attempt.TransportCount}), node: {node}");
                text.AppendLine($"Connection attempt: {attempt.Attempt}, recovery reason: {attempt.Reason ?? "none"}, at: {attempt.At:O}");
            }
            if (status?.HealthCheck is {} health)
            {
                text.AppendLine($"Health incidents: {health.Incidents}, retained: {health.RetainedConnections}, at: {health.At:O}");
                text.AppendLine("Health meaning: incidents count only checks whose repeat also failed; the time and attempts below describe the latest primary failure, which may have passed on repeat and not counted");
                AppendHealthAttempt(text, "primary", health.Primary);
                if (health.Repeat is {} repeat) AppendHealthAttempt(text, "repeat", repeat);
                if (health.Alternate is {} alternate) AppendHealthAttempt(text, "alternate", alternate);
                if (health.Established is {} established) AppendHealthAttempt(text, "existing stream", established);
                if (health.UpstreamHolds is {} holds)
                    text.AppendLine($"Health checks that deferred core recovery: {holds}");
            }
            if (status?.DnsCheck is {} dns)
            {
                text.AppendLine($"DNS check UTC: {dns.At:O}");
                AppendDnsAttempt(text, 1, dns.First);
                if (dns.Second is {} second) AppendDnsAttempt(text, 2, second);
                if (dns.Third is {} third) AppendDnsAttempt(text, 3, third);
                text.AppendLine(status?.Mode switch
                {
                    RoutingMode.SelectedApplications => "DNS meaning: shared resolver outside VPN; OwnedTunnel identifies the local TUN route, not the VPN outbound",
                    RoutingMode.WholeComputer => "DNS meaning: shared resolver through VPN; owned TUN route and DNS answer are separate observations",
                    _ => "DNS meaning: resolver observation; current routing mode is unconfirmed"
                });
            }
            LifecycleDiagnostics.Append(text, status?.Lifecycle);
            if (status?.NetworkPath is { } path)
            {
                text.AppendLine($"Physical route: {path.Physical}, at={path.At:O}");
                text.AppendLine($"Front control: {path.LocalControlReady?.ToString() ?? "not checked"}, at={path.LocalControlAt?.ToString("O") ?? "none"}");
                text.AppendLine("Path meaning: physical route is a Windows lookup; authenticated front control is local, not a direct TCP/UDP traffic test");
            }
            TrafficRouteDiagnostics.Append(text, status?.TrafficRoutes);
            foreach (var error in recentErrors) text.AppendLine($"Recent error UTC: {error.At:O} {error.Code}");
            return text.ToString();
        }
    }
    private static void AppendHealthAttempt(StringBuilder text, string phase, ProbeObservation observation)
    {
        text.Append($"Health {phase}: {observation.Target}, {observation.Outcome}, {observation.ElapsedMs} ms");
        if (observation.HttpStatus is {} code) text.Append($", http_status={code}");
        text.AppendLine();
    }
    private static void AppendDnsAttempt(StringBuilder text, int number, DnsProbeObservation observation)
    {
        text.Append($"DNS attempt {number}: {observation.Target}, {observation.Outcome}, {observation.ElapsedMs} ms");
        if (observation.ResponseCode is {} response) text.Append($", rcode={response}");
        if (observation.SocketError is {} socket) text.Append($", socket={socket}");
        if (observation.Route is {} route)
        {
            text.Append($", route={route.Status}");
            if (route.NativeError is {} native) text.Append($", route_error={native}");
            if (route.PrefixLength is {} prefix) text.Append($", prefix_length={prefix}");
            if (route.RouteMetric is {} metric) text.Append($", route_metric={metric}");
        }
        text.AppendLine();
    }
}
