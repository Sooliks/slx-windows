using System.Windows;
using System.Windows.Controls;
using Slx.Client.Core;
using Slx.Client.Windows;
using Slx.Client.Desktop;
using Slx.Client.Desktop.Localization;
using Slx.Client.Desktop.Presentation;
using Slx.Client.Desktop.ViewModels;
using Xunit;
namespace Slx.Client.UiTests;

internal static class LiveSwitchChecks
{
    internal static void Run(MainWindow window)
    {
        var original = (MainViewModel)window.DataContext;
        var motion = Motion.Suppressed;
        try
        {
            Motion.Suppressed = true;
            foreach (var language in new[] { "ru", "en" }) Check(window, language);
        }
        finally
        {
            window.DataContext = original;
            Text.Catalog.SetLanguage(original.Language); ThemeManager.Apply(original.Theme);
            Motion.Suppressed = motion; Sta.Pump();
        }
    }

    private static void Check(MainWindow window, string language)
    {
        var prefs = UiFixtures.Preferences(RoutingMode.SelectedApplications);
        prefs.Applications![1] = prefs.Applications![1] with { Enabled = false, Name = "Google Chrome" };
        using var vm = new MainViewModel(false, UiFixtures.Subscription, prefs);
        vm.Theme = "aurora"; vm.Language = language;
        var now = DateTimeOffset.UtcNow;
        var live = new TunnelStatus(TunnelPhase.Connected, now, UiFixtures.Primary.Name, ConnectedAt: now.AddMinutes(-11),
            Mode: RoutingMode.SelectedApplications, ProtectionActive: true, ProbePassed: true, LastHealthyAt: now);
        var update = new TaskCompletionSource<PipeReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        var verify = new TaskCompletionSource<PipeReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        var actions = new List<string>();
        var reads = 0;
        vm.SendOverride = (request, _) =>
        {
            if (request.Action == "status") return ++reads == 3 ? verify.Task : Task.FromResult(new PipeReply(true, "OK", live));
            actions.Add(request.Action); return update.Task;
        };
        window.DataContext = vm; Sta.Resize(window, language == "ru" ? 940 : 1200, language == "ru" ? 660 : 820);
        vm.PollAsync().GetAwaiter().GetResult(); Sta.Pump();
        var card = Sta.Descendants<Border>(window).Single(c => c.Name == "StatusCard");
        var power = Sta.Descendants<Button>(card).Single(b => b.Name == "ConnectAction");
        var retry = Sta.Descendants<Button>(card).Single(b => b.Command == vm.ReconnectCommand);
        var position = power.TransformToAncestor(window).Transform(new Point());
        var facts = Sta.Descendants<StackPanel>(card).Single(p => p.Name == "ConnectionFacts");
        var toggle = Sta.Descendants<CheckBox>(window).Single(c => c.DataContext == vm.Applications[1]);
        void Stable()
        {
            Sta.Pump();
            Assert.True(vm.IsConnected); Assert.False(vm.WaitingOnTunnel); Assert.False(vm.ShowActivityHint);
            Assert.Equal("connected", vm.StatusTone); Assert.Equal(Text.Catalog["Connected"], vm.StatusText);
            Assert.True(facts.IsVisible); Assert.True(retry.IsVisible); Assert.True(power.IsEnabled);
            Assert.Equal(position, power.TransformToAncestor(window).Transform(new Point()));
        }
        Stable();
        toggle.SetCurrentValue(CheckBox.IsCheckedProperty, true);
        Assert.True(vm.Applications[1].Enabled);
        Sta.Pump(); bool disruptedDuringDelay = vm.ShowActivityHint;
        AutoRoutingChecks.Settle(() => actions.Count > 0);
        UiScreenshots.Save(window, "slx39-switch-" + language);
        Assert.Equal((false, true, false), (disruptedDuringDelay, vm.IsConnected, vm.WaitingOnTunnel));
        Stable();
        Assert.True(vm.CanEditRouting);
        if (language == "en")
        {
            toggle.SetCurrentValue(CheckBox.IsCheckedProperty, false);
            Assert.False(vm.Applications[1].Enabled);
            var until = Environment.TickCount64 + 500;
            AutoRoutingChecks.Settle(() => Environment.TickCount64 > until);
            Assert.Single(actions); Stable();
        }
        vm.PollAsync().GetAwaiter().GetResult(); Stable();
        update.SetResult(new(true, "OK", live)); AutoRoutingChecks.Settle(() => reads == 3); Stable();
        verify.SetResult(new(true, "OK", live)); AutoRoutingChecks.Settle(() => !vm.IsBusy); Stable();
        if (language == "en") AutoRoutingChecks.Settle(() => actions.Count > 1 && !vm.IsBusy);
        Assert.Equal(language == "en" ? 2 : 1, actions.Count);
        Assert.All(actions, a => Assert.Equal("update-applications", a)); Stable();
        CheckHelp(window, vm, language);
        Assert.False(vm.RulesPending);
    }

    private static void CheckHelp(MainWindow window, MainViewModel vm, string language)
    {
        vm.Page = "help";
        ToolService[] samples = [new("zapret", "Zapret", @"C:\private\winws.exe", true, "local-only"),
            new("GoodbyeDPI", "GoodbyeDPI", @"C:\private\goodbyedpi.exe", false, "local-only")];
        vm.ApplyToolScan(["Winws", "ExitLag", "WireGuard"], samples);
        Sta.Resize(window, language == "en" ? 940 : 1120, 820); Sta.Pump();
        var buttons = Sta.Descendants<Button>(window).Where(b => b.Command == vm.ToolActionCommand).ToArray();
        Assert.Equal(2, buttons.Length);
        Assert.Equal(Text.Catalog["ToolStop"], buttons[0].Content);
        Assert.Equal(Text.Catalog["ToolRemove"], buttons[1].Content);
        Assert.True(buttons[0].IsEnabled);
        UiScreenshots.Save(window, "slx39-help-" + language);
        vm.PrepareReportCommand.Execute(null);
        Assert.True(vm.HasReportPreview);
        Assert.DoesNotContain("private", vm.ReportPreview);
        Assert.DoesNotContain("local-only", vm.ReportPreview);
        vm.ApplyToolScan([], null);
        Assert.Empty(vm.ToolServices); Assert.True(vm.ShowToolHelp);
    }
}
