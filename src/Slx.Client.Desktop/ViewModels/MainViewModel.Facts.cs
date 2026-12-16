using Slx.Client.Core;
namespace Slx.Client.Desktop.ViewModels;
public sealed partial class MainViewModel
{
    internal void RefreshElapsed()
    {
        if (disposed || !HasConnectionFacts) return;
        ExpireObservation(Environment.TickCount64);
        if (HasConnectionFacts) OnPropertyChanged(nameof(ConnectionDuration));
    }
    public bool HasConnectionFacts => status?.ConnectedAt != null && (IsConnected
        || statusFresh && status.Phase == TunnelPhase.Checking && status.ProtectionActive);
    public bool HasActiveProtocol => HasConnectionFacts && ActiveProtocol.Length > 0;
    public string ConnectionDuration
    {
        get
        {
            if(!HasConnectionFacts||status?.ConnectedAt is not {} start)return "";
            var elapsed=DateTimeOffset.UtcNow-start;if(elapsed<TimeSpan.Zero)elapsed=TimeSpan.Zero;
            return $"{(long)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
        }
    }
    public string ActiveProtocol
    {
        get
        {
            if(!HasConnectionFacts)return "";
            // The chosen profile can differ from a healthy fallback. Never label a next candidate as active.
            if (status?.TransportExecution is { } executed)
                return executed.Current?.Transport switch
                {
                    "hysteria2" => "Hysteria2", "vless-xhttp" => "VLESS XHTTP",
                    "vless-reality" => "VLESS Reality", _ => ""
                };
            var profile=Profiles.FirstOrDefault(item=>item.Name==status?.ProfileName);
            return profile?.Kind switch{"hysteria2"=>"Hysteria2","vless"=>"VLESS",_=>""};
        }
    }
    public int SelectedAppCount=>Applications.Count(item=>item.Enabled);
    public string LastConnectionCheck
    {
        get
        {
            if (!HasConnectionFacts || status is null) return "";
            // A Checking publication isn't a successful measurement, even on an older service.
            var time = status.LastHealthyAt ?? (IsConnected ? status.ObservedAt : (DateTimeOffset?)null);
            return time is { } at && at >= status.ConnectedAt && at <= serviceReadAt?.AddSeconds(5)
                ? at.ToLocalTime().ToString("HH:mm:ss") : "—";
        }
    }

    public bool ShowHealthSummary => statusFresh && (status?.HealthCheck != null || status?.Recovery != null);
    public string FailedChecks => statusFresh ? status?.HealthCheck?.Incidents.ToString() ?? "—" : "—";
    public string RecoveryAttempts => statusFresh ? status?.Recovery?.Count.ToString() ?? "—" : "—";
    public string LastRecoveryTime => statusFresh && status?.Recovery is { Count: > 0 } recovery
        ? recovery.At.ToLocalTime().ToString("dd.MM HH:mm:ss") : "—";
}
