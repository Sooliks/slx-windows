using Slx.Client.Core;

namespace Slx.Client.Service;

/// <summary>
/// Only a confirmed HTTPS observation may select a different transport of the chosen server/location.
/// </summary>
internal sealed class TransportRotation
{
    private IReadOnlyList<VpnProfile> candidates = [];
    internal int Index { get; private set; }
    internal int Count => candidates.Count;
    /// <summary>Consecutive failed cycles since the last working connection.</summary>
    internal int Failures { get; private set; }
    internal string? Reason { get; private set; }
    internal VpnProfile Current => candidates.Count == 0 ? throw new ClientFault("NO_CONNECTION_PLAN") : candidates[Index];

    internal void Reset(ConnectPlan pinned)
    {
        ArgumentNullException.ThrowIfNull(pinned);
        candidates = Candidates(pinned);
        Index = 0; Failures = 0; Reason = null;
    }

    /// <summary>Keeps the current transport when the same server is re-pinned or its applications change.</summary>
    internal void Ensure(ConnectPlan pinned)
    {
        ArgumentNullException.ThrowIfNull(pinned);
        if (candidates.Count == 0 || candidates[0].Id != pinned.Profile.Id) { Reset(pinned); return; }
        var current = candidates[Index];
        var next = Candidates(pinned);
        int index = Array.FindIndex(next, profile => profile.Id == current.Id);
        candidates = next;
        Index = index < 0 ? 0 : index;
        if (index < 0) Failures = 0;
    }

    internal void Clear() { candidates = []; Index = 0; Failures = 0; Reason = null; }

    internal void RecordFailure(string reason)
    {
        Reason = reason;
        Failures = Math.Min(Failures + 1, 9999);
    }

    internal async Task<FallbackDecision> VerifyAlternateAsync(Func<VpnProfile, CancellationToken, Task<bool>> probe,
        Func<CancellationToken, Task<bool>> currentRecovered, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        for (int offset = 1; offset < Count; offset++)
        {
            int candidate = (Index + offset) % Count;
            bool ready = await probe(candidates[candidate], token);
            token.ThrowIfCancellationRequested();
            if (!ready) continue;
            bool recovered = await currentRecovered(token);
            token.ThrowIfCancellationRequested();
            if (recovered) return FallbackDecision.CurrentRecovered;
            Index = candidate;
            return FallbackDecision.Switch;
        }
        return FallbackDecision.Hold;
    }

    internal void Succeeded() { Failures = 0; }

    // The failed core has already stopped. Probe the last transport first, then its pinned alternates.
    internal async Task<bool> VerifyRestartAsync(Func<VpnProfile, CancellationToken, Task<bool>> probe,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        bool ready = await probe(Current, token);
        token.ThrowIfCancellationRequested();
        if (ready) return true;
        return await VerifyAlternateAsync(probe, _ => Task.FromResult(false), token) == FallbackDecision.Switch;
    }

    private static VpnProfile[] Candidates(ConnectPlan plan)
    {
        var list = new List<VpnProfile> { plan.Profile };
        if (plan.Alternates is not null) list.AddRange(plan.Alternates);
        return list.ToArray();
    }

    internal ConnectionAttemptObservation? Observe(DateTimeOffset at) => candidates.Count == 0 ? null
        : new(Current.Name, TransportAlternates.Label(Current), Index + 1, candidates.Count, Failures + 1, Reason, at);
}

internal enum FallbackDecision { Hold, CurrentRecovered, Switch }
