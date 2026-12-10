using Slx.Client.Core;
using Slx.Client.Service;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
using Xunit;

namespace Slx.Client.Tests;

public sealed class VerifiedFallbackTests
{
    [Fact]
    public void ProbeAcceptsOnlyTheOwnedLoopbackListener()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Assert.True(LoopbackListenerOwner.Matches(port, Environment.ProcessId));
        Assert.False(LoopbackListenerOwner.Matches(port, 0));
        listener.Stop();
        Assert.False(LoopbackListenerOwner.Matches(port, Environment.ProcessId));
    }

    [Fact]
    public void ProbeCannotPassUsingAnUnrestrictedOutboundOrUnpinnedEndpoint()
    {
        var profile = CoreFixtures.Profile();
        var (port, user, password) = LocalProbe.ReserveCredentials();
        Assert.Throws<ClientFault>(() => XrayCoreConfig.BuildProbe(profile, port, user, password));
        using var config = JsonDocument.Parse(XrayCoreConfig.BuildProbe(profile with { Host = "1.1.1.1" }, port, user, password));
        var root = config.RootElement;
        var inbound = Assert.Single(root.GetProperty("inbounds").EnumerateArray());
        Assert.Equal("127.0.0.1", inbound.GetProperty("listen").GetString());
        Assert.Equal(user, inbound.GetProperty("settings").GetProperty("accounts")[0].GetProperty("user").GetString());
        Assert.Equal("blackhole", root.GetProperty("outbounds")[0].GetProperty("protocol").GetString());
        var rule = Assert.Single(root.GetProperty("routing").GetProperty("rules").EnumerateArray());
        Assert.Equal("vpn", rule.GetProperty("outboundTag").GetString());
        Assert.Equal("443", rule.GetProperty("port").GetString());
        Assert.Equal(["full:www.gstatic.com", "full:slxvpn.com"], rule.GetProperty("domain").EnumerateArray().Select(x => x.GetString()));
    }

    [Theory]
    [InlineData(false, false, 0)]
    [InlineData(true, true, 0)]
    [InlineData(true, false, 1)]
    public async Task SwitchRequiresWorkingAlternateAndStillFailedCurrent(bool alternateWorks,
        bool currentRecovered, int expected)
    {
        var rotation = new TransportRotation();
        var alternate = CoreFixtures.Profile(CoreFixtures.Xhttp);
        rotation.Reset(CoreFixtures.Plan() with { Alternates = [alternate] });
        for (int i = 0; i < 3; i++) rotation.RecordFailure("VPN_PROBE_FAILED");
        Assert.Equal(0, rotation.Index);
        var result = await rotation.VerifyAlternateAsync((profile, _) =>
        {
            Assert.Same(alternate, profile);
            Assert.Equal(0, rotation.Index);
            return Task.FromResult(alternateWorks);
        }, _ => Task.FromResult(currentRecovered), CancellationToken.None);
        Assert.Equal(expected, rotation.Index);
        Assert.Equal(expected == 1 ? FallbackDecision.Switch :
            alternateWorks ? FallbackDecision.CurrentRecovered : FallbackDecision.Hold, result);
    }

    [Fact]
    public async Task CancelledProbeCannotCommitAWorkingCandidate()
    {
        using var stop = new CancellationTokenSource();
        var rotation = new TransportRotation();
        rotation.Reset(CoreFixtures.Plan() with { Alternates = [CoreFixtures.Profile(CoreFixtures.Xhttp)] });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rotation.VerifyAlternateAsync(
            (_, _) => { stop.Cancel(); return Task.FromResult(true); }, _ => Task.FromResult(false), stop.Token));
        Assert.Equal(0, rotation.Index);
    }

    [Theory]
    [InlineData(false, false, false, 0, 2)]
    [InlineData(true, false, true, 0, 1)]
    [InlineData(false, true, true, 1, 2)]
    public async Task RetryAfterCoreLossRequiresReachableTransport(bool currentWorks, bool otherWorks,
        bool expectedReady, int expectedIndex, int expectedChecks)
    {
        var plan = CoreFixtures.Plan();
        var rotation = new TransportRotation();
        var alternate = CoreFixtures.Profile(CoreFixtures.Xhttp);
        rotation.Reset(plan with { Alternates = [alternate] });
        var checkedProfiles = new List<VpnProfile>();
        var ready = await rotation.VerifyRestartAsync((candidate, _) =>
        {
            checkedProfiles.Add(candidate);
            return Task.FromResult(candidate == plan.Profile ? currentWorks : otherWorks);
        }, CancellationToken.None);
        Assert.Equal(expectedReady, ready);
        Assert.Equal(expectedIndex, rotation.Index);
        Assert.Equal(expectedChecks, checkedProfiles.Count);
        Assert.Same(plan.Profile, checkedProfiles[0]);
    }

    [Fact]
    public async Task StopDuringRetryCannotSelectAnAlternate()
    {
        using var stop = new CancellationTokenSource();
        var plan = CoreFixtures.Plan();
        var rotation = new TransportRotation();
        rotation.Reset(plan with { Alternates = [CoreFixtures.Profile(CoreFixtures.Xhttp)] });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rotation.VerifyRestartAsync((candidate, _) =>
        {
            if (candidate == plan.Profile) return Task.FromResult(false);
            stop.Cancel();
            return Task.FromResult(true);
        }, stop.Token));
        Assert.Equal(0, rotation.Index);
    }
}
