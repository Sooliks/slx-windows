using System.ComponentModel;
using System.Diagnostics;
namespace Slx.Client.Windows;

/// <summary>Local hints only. Never inspect command lines, addresses, binaries or process memory.</summary>
public static class NetworkTools
{
    internal static string? Known(string name) => name.ToLowerInvariant() switch
    {
        "winws" or "winws2" or "zapret" => "Winws",
        "exitlag" or "exitlagservice" or "exitlagservice64" or "exitlagrt" => "ExitLag",
        "goodbyedpi" => "GoodbyeDPI", "openvpn" => "OpenVPN", "wireguard" => "WireGuard",
        "warp-svc" or "cloudflare warp" => "WARP", "tailscaled" => "Tailscale",
        "protonvpn" or "protonvpn.client" => "ProtonVPN", "nordvpn" => "NordVPN",
        "amneziavpn" => "AmneziaVPN", "outline" => "Outline", "hiddify" => "Hiddify",
        "mihomo" => "Mihomo", "sing-box" => "SingBox", _ => null
    };

    public static string[]? Observe()
    {
        var names = new HashSet<string>();
        try
        {
            foreach (var process in Process.GetProcesses())
                using (process)
                {
                    try { if (Known(process.ProcessName) is { } known) names.Add(known); }
                    catch (Exception error) when (error is InvalidOperationException or Win32Exception or NotSupportedException) { }
                }
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or NotSupportedException) { return null; }
        return names.Order(StringComparer.Ordinal).ToArray();
    }
}
