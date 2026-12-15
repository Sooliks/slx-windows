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
    public string LastConnectionCheck=>HasConnectionFacts&&status!=null?(status.LastHealthyAt ?? status.ObservedAt).ToLocalTime().ToString("HH:mm:ss"):"";
}
