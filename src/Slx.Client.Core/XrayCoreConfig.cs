using System.Text.Json;

namespace Slx.Client.Core;

/// <summary>
/// The VPN core owns only the remote transport. It has no TUN, routes or DNS, so restarting it or switching
/// transport never touches traffic of unselected applications, which the TUN process sends directly.
/// </summary>
public static class XrayCoreConfig
{
    public static string BuildProbe(VpnProfile pinned, int port, string user, string password)
    {
        PlanValidator.ValidateProfile(pinned);
        if (!System.Net.IPAddress.TryParse(pinned.Host, out var address) || !EndpointPolicy.IsPublicAddress(address))
            throw new ClientFault("ENDPOINT_NOT_PUBLIC");
        return JsonSerializer.Serialize(new
        {
            log = new { access = "none", error = "none", loglevel = "none" },
            inbounds = new[] { XrayConfigBuilder.ProbeInbound(port, user, password) },
            outbounds = new object[] { new { tag = "block", protocol = "blackhole" }, XrayOutbound.Build(pinned) },
            routing = new { domainStrategy = "AsIs", rules = new[] { new { type = "field", inboundTag = new[] { "probe" },
                network = "tcp", port = "443", domain = new[] { "full:www.gstatic.com", "full:slxvpn.com" }, outboundTag = "vpn" } } }
        });
    }

    public static string Build(VpnProfile profile, XrayCoreLink link)
    {
        PlanValidator.ValidateProfile(profile);
        ArgumentNullException.ThrowIfNull(link);
        link.Validate();
        var config = new
        {
            log = new { access = "none", error = "none", loglevel = "none" },
            inbounds = new object[]
            {
                new
                {
                    tag = "front", listen = "127.0.0.1", port = link.Port, protocol = "vless",
                    settings = new { clients = new[] { new { id = link.Id } }, decryption = "none" },
                    streamSettings = new { network = "raw", security = "none" }
                }
            },
            outbounds = new object[]
            {
                XrayOutbound.Build(profile),
                new { tag = "block", protocol = "blackhole", settings = new { } }
            },
            routing = new
            {
                domainStrategy = "AsIs",
                rules = new object[] { new { type = "field", inboundTag = new[] { "front" }, outboundTag = "vpn" } }
            }
        };
        return JsonSerializer.Serialize(config);
    }
}
