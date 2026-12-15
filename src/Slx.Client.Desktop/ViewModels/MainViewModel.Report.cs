using System.Text.Json;
using System.Text.Json.Serialization;
using Slx.Client.Core;
using Slx.Client.Desktop.Presentation;
using Slx.Client.Windows;
namespace Slx.Client.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private static readonly JsonSerializerOptions ReportJson = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    private sealed record ObservedError(DateTimeOffset At, string Code);
    private readonly List<ObservedError> recentErrors = [];
    private static TransportAttemptSnapshot? SafeAttempt(TransportAttemptSnapshot? value) =>
        value is null ? null : value with { Transport = TransportDiagnostics.SafeTransport(value.Transport) };
    private static string? CleanCode(string? code) => code is null ? null : ServiceStateCopy.SafeCode(code);
    internal string CaptureReport()
    {
        var execution = status?.TransportExecution;
        var history = status?.Lifecycle;
        var selected = SelectedProfile;
        var selectedTransport = selected is null ? "unknown" : selected.Kind == "hysteria2" ? "hysteria2"
            : selected.Transport == "xhttp" ? "vless-xhttp" : "vless-reality";
        // Closed projection shared with slx-vpn/report-schema.ts. Omit profile names, endpoints and paths.
        return JsonSerializer.Serialize(new
        {
            schema = 1, nonce = Guid.NewGuid().ToString("N"), captured = DateTimeOffset.UtcNow,
            client = VersionLabel["SLX VPN · ".Length..],
            service = ReleaseVersion.TryParse(status?.ServiceVersion, out var version) ? version.Value : null,
            windows = Environment.OSVersion.Version.ToString(), Language, Theme, AutoStart,
            autoConnect = AutoConnectOnStartup, autoCheck = preferences.CheckUpdatesAutomatically,
            autoInstall = preferences.InstallUpdatesAutomatically, tray = MinimizeToTray,
            selectedMode = preferences.Mode, selectedTransport, applications = Applications.Count,
            enabled = Applications.Count(x => x.Enabled), rules = Applications.Sum(x => x.ToRules().Count()),
            pending = RulesPending, fresh = statusFresh, readAt = serviceReadAt, observed = status?.ObservedAt,
            connected = status?.ConnectedAt, healthy = status?.LastHealthyAt, mode = status?.Mode, phase = status?.Phase,
            protection = status?.ProtectionActive, probePassed = status?.ProbePassed, code = CleanCode(LastServiceCode),
            operation = pendingControlAction, errors = recentErrors.ToArray(), checkedAt = toolsAt, tools = networkTools,
            recovery = status?.Recovery, current = SafeAttempt(execution?.Current), lastFailed = SafeAttempt(execution?.LastFailed),
            next = SafeAttempt(execution?.Next), health = status?.HealthCheck, dns = status?.DnsCheck, routes = status?.TrafficRoutes,
            network = status?.NetworkPath, lifecycle = history is null ? null : new
            {
                history.Since, history.TunGeneration, history.CoreGeneration,
                events = history.Events.TakeLast(16).Select(e => e with { Code = CleanCode(e.Code), Transport = SafeAttempt(e.Transport) })
            }
        }, ReportJson);
    }
}
