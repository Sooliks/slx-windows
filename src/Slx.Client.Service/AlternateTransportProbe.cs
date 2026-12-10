using System.ComponentModel;
using System.Diagnostics;
using Slx.Client.Core;

namespace Slx.Client.Service;

internal static class AlternateTransportProbe
{
    // The verified executable has the same physical egress rule as the live core.
    // This short-lived child has no adapter, route API or access to the live core link.
    internal static async Task<bool> CheckAsync(string executable, VpnProfile pinned, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(TimeSpan.FromSeconds(7));
        Process? process = null;
        ProcessJob? job = null;
        try
        {
            var (port, user, password) = LocalProbe.ReserveCredentials();
            var config = XrayCoreConfig.BuildProbe(pinned, port, user, password);
            var child = XrayProcess.Start(executable, started => process = started);
            job = new ProcessJob(child);
            await XrayProcess.SendConfigAsync(child, config, budget.Token);
            while (!child.HasExited)
            {
                if (LoopbackListenerOwner.Matches(port, child.Id))
                {
                    bool passed = await LocalProbe.CheckOnceAsync(port, user, password, budget.Token);
                    return passed && !child.HasExited && LoopbackListenerOwner.Matches(port, child.Id);
                }
                await Task.Delay(100, budget.Token);
            }
            return false;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return false; }
        catch (Exception error) when (error is IOException or Win32Exception or InvalidOperationException
            or System.Net.Sockets.SocketException or ClientFault) { token.ThrowIfCancellationRequested(); return false; }
        finally
        {
            job?.Dispose();
            if (process is not null)
            {
                try { if (job is null && !process.HasExited) process.Kill(); }
                finally { process.Dispose(); }
            }
        }
    }
}
