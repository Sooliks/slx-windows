using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Slx.Client.Core;
using Slx.Client.Desktop;
using Slx.Client.Desktop.Localization;
using Slx.Client.Desktop.Presentation;
using Slx.Client.Desktop.ViewModels;
using Slx.Client.Desktop.Views;
using Xunit;
namespace Slx.Client.UiTests;

internal static class ReleaseInteractionChecks
{
    internal static void Run(MainWindow owner)
    {
        var original = (MainViewModel)owner.DataContext;
        using var vm = new MainViewModel(false, UiFixtures.Subscription, UiFixtures.Preferences(RoutingMode.SelectedApplications));
        var window = new MainWindow(vm, true) { Owner = owner, ShowInTaskbar = false, Left = -20000, Top = -20000 };
        try
        {
            vm.Language = "ru"; vm.Theme = "aurora";
            window.Show(); Sta.Resize(window, 1200, 820);
            var menu = Sta.Descendants<NavigationRail>(window).Single();
            Assert.DoesNotContain(Sta.Descendants<TextBlock>(window), t => t.Text is "Windows" or "SLX VPN / WINDOWS");
            Assert.Contains("Ctrl+1", Assert.IsType<string>(ButtonNamed(window, "HomeLink").ToolTip));
            Assert.True(menu.TryShortcut(Key.B, ModifierKeys.Control)); Sta.Pump();
            Assert.True(menu.Compact); Assert.False(menu.Narrow);
            Sta.Resize(window, 940, 660);
            Assert.True(menu.Narrow); Assert.False(menu.TryShortcut(Key.B, ModifierKeys.Control));
            Sta.Resize(window, 1200, 820);
            Assert.True(menu.Compact); Assert.True(menu.TryShortcut(Key.B, ModifierKeys.Control)); Sta.Pump();
            Assert.False(menu.Compact);
            Assert.False(menu.TryShortcut(Key.D3, ModifierKeys.None));
            Assert.True(menu.TryShortcut(Key.D2, ModifierKeys.Control)); Sta.Pump();
            Assert.Equal("applications", vm.Page);
            var added = ButtonNamed(window, "ShowAdded");
            Assert.True(added.IsVisible);
            added.Command.Execute(added.CommandParameter); Sta.Pump();
            var scroll = Sta.Descendants<ScrollViewer>(window).Single(x => ScrollMemory.GetKey(x) == "applications");
            Assert.True(scroll.VerticalOffset > 0);
            vm.Search = "text"; Sta.Pump();
            var filter = Sta.Descendants<TextBox>(window).Single(x => x.Name == "SearchField");
            var clear = ButtonNamed(filter, "ClearFilter");
            Assert.True(clear.IsVisible); clear.Command.Execute(clear.CommandParameter); Sta.Pump();
            Assert.Equal("", vm.Search); Assert.False(clear.IsVisible);
            UiScreenshots.Save(window, "slx37-my-apps");
            Assert.True(menu.TryShortcut(Key.D3, ModifierKeys.Control)); Sta.Pump();
            var updates = ButtonNamed(window, "ShowUpdates");
            updates.Command.Execute(updates.CommandParameter); Sta.Pump();
            Assert.True(Sta.Descendants<ScrollViewer>(window).Single(x => ScrollMemory.GetKey(x) == "settings").VerticalOffset > 0);
            Assert.True(menu.TryShortcut(Key.D4, ModifierKeys.Control)); Sta.Pump();
            Assert.Equal("help", vm.Page);
            Assert.True(menu.TryShortcut(Key.D1, ModifierKeys.Control)); Sta.Pump();
            Sta.Resize(window, 940, 660);
            CheckImport(window, vm, menu);
            CheckService(window, vm);
            CheckTimeout();
        }
        finally
        {
            window.Close();
            Text.Catalog.SetLanguage(original.Language); ThemeManager.Apply(original.Theme); Sta.Pump();
        }
    }

    private static void CheckImport(MainWindow window, MainViewModel vm, NavigationRail menu)
    {
        const string fixture = "https://slxvpn.com/sub/0123456789abcdef01234567/synthetic-ui-fixture-not-a-real-token";
        var waiting = new TaskCompletionSource<SubscriptionSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken cancel = default;
        int reads = 0;
        vm.SubscriptionFetchOverride = (link, token) => { reads++; cancel = token; Assert.Equal(fixture, link); return waiting.Task; };
        vm.OpenImportCommand.Execute(null); Sta.Pump();
        var input = Sta.Descendants<PasswordBox>(window).Single(x => x.Name == "LinkInput");
        Assert.True(input.IsVisible); Assert.False(menu.TryShortcut(Key.D2, ModifierKeys.Control));
        input.Password = "invalid"; Complete(vm.ImportCommand.ExecuteAsync(null));
        Assert.Equal(Text.Catalog["FaultUrl"], vm.Message); Assert.Equal(0, reads);
        UiScreenshots.Save(window, "slx37-link-invalid");
        input.Password = "  " + fixture + " ";
        Assert.False(vm.ShowMessage);
        var request = vm.ImportCommand.ExecuteAsync(null); Sta.Pump();
        Assert.True(vm.IsImporting); Assert.False(input.IsEnabled); Assert.False(vm.ImportCommand.CanExecute(null));
        Assert.Equal(1, reads);
        Assert.DoesNotContain(fixture, vm.SafeDiagnostics);
        Assert.DoesNotContain(Sta.Descendants<TextBlock>(window), x => x.Text.Contains(fixture));
        UiScreenshots.Save(window, "slx37-link-loading");
        vm.CancelOverlayCommand.Execute(null); Complete(request);
        Assert.True(cancel.IsCancellationRequested); Assert.False(vm.IsBusy); Assert.True(vm.ImportVisible);
        Assert.Equal(Text.Catalog["StoppedImport"], vm.Message);
        waiting.SetResult(UiFixtures.Subscription.Snapshot with { Title = "Late" }); Sta.Pump();
        Assert.NotEqual("Late", vm.SubscriptionTitle);
        vm.SubscriptionFetchOverride = (_, _) => Task.FromException<SubscriptionSnapshot>(new ClientFault("NETWORK_UNAVAILABLE"));
        Complete(vm.ImportCommand.ExecuteAsync(null)); Assert.Equal(Text.Catalog["FaultNetwork"], vm.Message);
        Assert.True(input.IsEnabled); Assert.True(vm.ImportVisible);
        vm.SubscriptionFetchOverride = (_, _) => Task.FromResult(UiFixtures.Subscription.Snapshot with { Title = "Updated" });
        Complete(vm.ImportCommand.ExecuteAsync(null)); Sta.Pump();
        Assert.Equal("Updated", vm.SubscriptionTitle); Assert.Empty(vm.ImportLink); Assert.Empty(input.Password);
        Assert.False(vm.ImportVisible); vm.DismissMessageCommand.Execute(null);
    }

    private static void CheckService(MainWindow window, MainViewModel vm)
    {
        var now = DateTimeOffset.UtcNow;
        var state = new TunnelStatus(TunnelPhase.Connected, now, UiFixtures.Primary.Name, ConnectedAt: now.AddMinutes(-11),
            ProtectionActive: true, ProbePassed: false, TransportExecution: new(new("vless-xhttp", 2, 2, 1, now), null, null));
        var response = new TaskCompletionSource<PipeReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new List<string>();
        vm.SendOverride = (request, _) =>
        {
            requests.Add(request.Action);
            return request.Action == "status" ? Task.FromResult(new PipeReply(true, "OK", state)) : response.Task;
        };
        Complete(vm.PollAsync());
        Assert.False(vm.IsConnected); Assert.Equal(Text.Catalog["ConnectionCheckPending"], vm.StatusText);
        state = state with { ProbePassed = true, LastHealthyAt = now.AddMinutes(-2) };
        Complete(vm.PollAsync());
        bool showedOldHealth = vm.IsConnected || vm.HasConnectionFacts || !vm.WaitingOnTunnel;
        Assert.Equal(Text.Catalog["OldProbe"], vm.StatusText);
        Assert.Equal(Text.Catalog["OldProbeProtected"], vm.StatusDetail);
        Assert.True(vm.CanConnect); Assert.Equal(Text.Catalog["Disconnect"], vm.ConnectionAction);
        Assert.Contains("Health confirmation: stale", vm.SafeDiagnostics);
        Sta.Pump(); UiScreenshots.Save(window, "slx38-old-health");
        state = state with { LastHealthyAt = now.AddSeconds(50), ProtectionActive = false };
        Complete(vm.PollAsync());
        Assert.False(vm.IsConnected); Assert.Equal(Text.Catalog["OldProbeUnconfirmed"], vm.StatusDetail);
        state = state with { LastHealthyAt = now.AddSeconds(-9), ConnectedAt = now.AddSeconds(-2), ProtectionActive = true };
        Complete(vm.PollAsync()); Assert.False(vm.IsConnected);
        state = state with { ConnectedAt = now.AddMinutes(-11), LastHealthyAt = now.AddSeconds(-6) };
        Complete(vm.PollAsync());
        Assert.Equal("VLESS XHTTP", vm.ActiveProtocol); Assert.True(vm.IsConnected);
        Assert.Equal(now.AddSeconds(-6).ToLocalTime().ToString("HH:mm:ss"), vm.LastConnectionCheck);
        vm.ExpireObservation(Environment.TickCount64 + 15000);
        Assert.False(vm.IsConnected); Assert.False(vm.CanReconnect); Assert.False(vm.HasConnectionFacts);
        Complete(vm.PollAsync());
        Assert.True(vm.IsConnected);
        // Suspend may advance wall time without advancing the tick source.
        vm.ExpireObservation(Environment.TickCount64, DateTimeOffset.UtcNow.AddMinutes(2));
        Assert.False(vm.IsConnected); Assert.False(vm.CanReconnect);
        Complete(vm.PollAsync()); Assert.True(vm.IsConnected);
        var reconnect = vm.ReconnectCommand.ExecuteAsync(null);
        AutoRoutingChecks.Settle(() => requests.Contains("reconnect")); Sta.Pump();
        Assert.True(vm.WaitingOnTunnel); Assert.False(vm.IsConnected); Assert.Equal(Text.Catalog["Reconnecting"], vm.StatusText);
        Assert.False(vm.ReconnectCommand.CanExecute(null));
        UiScreenshots.Save(window, "slx37-reconnecting");
        // The pipe can return the original session while the command is still waiting for the engine.
        Complete(vm.PollAsync());
        bool showedPriorSession = vm.IsConnected || vm.HasConnectionFacts || vm.StatusText != Text.Catalog["Reconnecting"];
        Assert.Equal((false, false), (showedOldHealth, showedPriorSession));
        Assert.Equal(Text.Catalog["WaitingForCommand"], vm.StatusDetail); Assert.False(vm.ShowActivityHint);
        Sta.Pump(); UiScreenshots.Save(window, "slx38-waiting-for-service");
        state = state with { Phase = TunnelPhase.Reconnecting, ProbePassed = false };
        Complete(vm.PollAsync());
        response.SetResult(new PipeReply(true, "OK", state with { Phase = TunnelPhase.Connected, ProbePassed = true }));
        Complete(reconnect); Assert.False(vm.IsConnected);
        Assert.Single(requests, x => x == "reconnect");
        state = state with { Phase = TunnelPhase.Connected, ProbePassed = true };
        Complete(vm.PollAsync()); Assert.True(vm.IsConnected);
        Assert.False(vm.WaitingOnTunnel);
        response = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var stop = vm.ToggleConnectionCommand.ExecuteAsync(null);
        AutoRoutingChecks.Settle(() => requests.Contains("disconnect"));
        Complete(vm.PollAsync());
        Assert.False(vm.IsConnected); Assert.False(vm.CanConnect);
        Assert.Equal(Text.Catalog["Stopping"], vm.StatusText);
        state = new(TunnelPhase.Disconnected, DateTimeOffset.UtcNow);
        response.SetResult(new(true, "OK", state)); Complete(stop);
        Assert.False(vm.IsTunnelActive); Assert.True(vm.CanConnect);
        Assert.Single(requests, x => x == "disconnect");
    }

    private static void CheckTimeout()
    {
        using var vm = new MainViewModel(false) { CatalogEntries = [], DiscoveryBudget = TimeSpan.FromMilliseconds(80) };
        var scan = new TaskCompletionSource<AppRule[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.CatalogFetchOverride = _ => Task.FromResult<IReadOnlyList<CatalogApplication>>([]);
        vm.DiscoveryFetchOverride = _ => scan.Task;
        vm.DiscoverCommand.Execute(null);
        AutoRoutingChecks.Settle(() => !vm.Discovering);
        Assert.Equal(Text.Catalog["DiscoveryUnavailable"], vm.LibraryStatusText);
        scan.SetResult([new(Guid.NewGuid(), "Late", @"C:\Synthetic\late.exe")]); Sta.Pump();
        Assert.Empty(vm.Discovered);
    }
    private static Button ButtonNamed(DependencyObject root, string name) =>
        Sta.Descendants<Button>(root).Single(x => x.Name == name);
    private static void Complete(Task task)
    {
        AutoRoutingChecks.Settle(() => task.IsCompleted); task.GetAwaiter().GetResult(); Sta.Pump();
    }
}
