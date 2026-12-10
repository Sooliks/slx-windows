using System.Diagnostics;
using Slx.Client.Core;

namespace Slx.Client.Service;

internal sealed partial class TunnelEngine
{
    private Task<bool> RecheckCurrentAsync(CancellationToken token) =>
        LocalProbe.CheckOnceAsync(probe.Port, probe.User, probe.Password, token);

    private Task<FallbackDecision> VerifyFallbackAsync(string executable, CancellationToken token) =>
        rotation.VerifyAlternateAsync((profile, stop) => AlternateTransportProbe.CheckAsync(executable, profile, stop),
            RecheckCurrentAsync, token);

    // Called after the live core, front, routes and authenticated local control have been checked.
    private async Task<bool> KeepOrReplaceCoreAsync(CancellationToken token)
    {
        state = state with { Phase = TunnelPhase.Checking, ProbePassed = false, ObservedAt = DateTimeOffset.UtcNow };
        string executable = RuntimeTrust.Verify();
        var decision = await VerifyFallbackAsync(executable, token);
        if (decision == FallbackDecision.Hold)
        {
            // A separate fresh session on the same transport can repair a stuck live core.
            // If that fails too, preserve existing sockets and retry the live path on the next health tick.
            bool fresh = await AlternateTransportProbe.CheckAsync(executable, rotation.Current, token);
            token.ThrowIfCancellationRequested();
            if (!fresh)
            {
                healthAt = Stopwatch.GetTimestamp() + 5 * Stopwatch.Frequency;
                return HealthResourcesReady(token);
            }
            if (await RecheckCurrentAsync(token)) decision = FallbackDecision.CurrentRecovered;
        }
        token.ThrowIfCancellationRequested();
        if (decision == FallbackDecision.CurrentRecovered && HealthResourcesReady(token))
        {
            var now = DateTimeOffset.UtcNow;
            state = state with { Phase = TunnelPhase.Connected, ObservedAt = now, ProbePassed = true };
            lastHealthyAt = now;
            rotation.Succeeded();
            PublishAttempt();
            return true;
        }
        return false;
    }

    private async Task WaitForVpnAsync(Process front, string executable, TunnelPhase phase, CancellationToken token)
    {
        bool alive() => !front.HasExited && CoreAlive;
        bool fallback = rotation.Count > 1;
        int seconds = phase == TunnelPhase.Connecting ? (fallback ? 20 : 32) : 15;
        try { await LocalProbe.WaitAsync(probe.Port, probe.User, probe.Password, alive, token, TimeSpan.FromSeconds(seconds)); }
        catch (ClientFault fault) when (fallback && fault.Code == "VPN_PROBE_FAILED" && alive() && LocalProbe.TunnelReady())
        {
            var decision = await VerifyFallbackAsync(executable, token);
            if (!alive() || !LocalProbe.TunnelReady()) throw;
            if (decision == FallbackDecision.CurrentRecovered) return;
            if (decision != FallbackDecision.Switch) throw;
            if (phase == TunnelPhase.Connecting)
                lifecycleJournal.Record(TunnelLifecycleOrigin.ConnectRequest, new(TunnelLifecycleScope.VpnCore,
                    TunnelLifecycleReason.HealthProbeFailed), TunnelLifecycleOutcome.Failed, fault.Code, transportExecution.Current);
            transportExecution.Failed();
            rotation.RecordFailure(fault.Code);
            await StopCoreAsync();
            await StartCoreAsync(executable, token);
            await LocalProbe.WaitAsync(probe.Port, probe.User, probe.Password, alive, token, TimeSpan.FromSeconds(15));
        }
    }
}
