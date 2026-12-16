using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Slx.Client.Core;
using Slx.Client.Desktop;
using Slx.Client.Desktop.Localization;
using Slx.Client.Desktop.Presentation;
using Slx.Client.Desktop.ViewModels;
using Slx.Client.Updater;
using Slx.Client.Windows;
using Xunit;
namespace Slx.Client.UiTests;
internal static class UpgradeExperienceChecks
{
    internal static void Run(MainWindow window, MainViewModel original)
    {
        var before = Motion.Suppressed;
        var prefs = UiFixtures.Preferences(RoutingMode.SelectedApplications);
        var names = new[] { "Yandex Browser", "Google Chrome", "Telegram Desktop", "Discord", "Codex / ChatGPT", "Claude" };
        prefs = prefs with { Applications = names.Select(name => new AppRule(Guid.NewGuid(), name,
            @"C:\SLX UI Fixture\" + name.Replace(" / ", "-") + ".exe", name != names[0])).ToList() };
        using var model = new MainViewModel(false, UiFixtures.Subscription, prefs);
        try
        {
            Motion.Suppressed = true;
            window.DataContext = model;
            var now = DateTimeOffset.UtcNow;
            var route = new DnsRouteObservation(DnsRouteStatus.OwnedTunnel, PrefixLength: 1, RouteMetric: 0);
            var attempt = new TransportAttemptSnapshot("hysteria2", 1, 2, 1, now);
            var live = new TunnelStatus(TunnelPhase.Connected, now, UiFixtures.Primary.Name, ConnectedAt: now.AddMinutes(-11),
                Mode: RoutingMode.SelectedApplications, ProbePassed: true, ProtectionActive: true, ServiceVersion: "0.1.0-alpha.40",
                LastHealthyAt: now.AddSeconds(-5), HealthCheck: new(1, 0, now, new(ProbeTarget.Gstatic, ProbeOutcome.Success, 83, 204), null, null),
                TrafficRoutes: new(now, route, route), NetworkPath: new(now, PhysicalPathState.Ready),
                DnsCheck: new(now, new(ProbeTarget.Gstatic, DnsProbeOutcome.Success, 20, 0, Route: route)),
                TransportExecution: new(attempt, null, null), Lifecycle: new(now, 1, 1, [
                    new(1, now, TunnelLifecycleOrigin.ConnectRequest, TunnelLifecycleScope.FullTunnel,
                        TunnelLifecycleReason.Requested, TunnelLifecycleOutcome.Connected, 1, 1, Transport: attempt)]));
            model.SendOverride = (_, _) => Task.FromResult(new PipeReply(true, "OK", live));
            model.PollAsync().GetAwaiter().GetResult();
            Sta.Resize(window, 1200, 820);
            foreach (var theme in new[] { "olive", "aurora", "ember", "white", "terminal" })
            {
                var radio = Sta.Descendants<RadioButton>(window).Single(x => x.Name == "Choose" + ClientPreferences.ThemeFile(theme));
                radio.IsChecked = true; Sta.Pump(); Assert.Equal(theme, model.Theme);
                UiScreenshots.Save(window, "slx37-" + theme);
                var updater = new UpdateWindow("0.1.0-alpha.40", "ru", theme) { ShowInTaskbar = false,
                    WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, Top = -20000 };
                try
                {
                    updater.Show(); updater.PresentPhase(IntegratedUpdatePhase.Installing); Sta.Pump();
                    Assert.Equal(((SolidColorBrush)window.FindResource("Accent")).Color,
                        ((SolidColorBrush)updater.Resources["UpdateAccent"]).Color);
                    Assert.Equal(3, updater.Activity.Value);
                    UiScreenshots.Save(updater, "slx37-update-" + theme);
                }
                finally { updater.Close(); }
            }
            Sta.Resize(window, 940, 660); UiScreenshots.Save(window, "slx37-narrow");
            ScaleAndScrollChecks.Run(window);
            var removal = Sta.Descendants<Button>(window).First(x => x.Name == "RemoveFromHome");
            Assert.Contains(names[0], AutomationProperties.GetName(removal));
            Assert.Same(model.RemoveAppCommand, removal.Command);
            removal.Command.Execute(removal.CommandParameter);
            Assert.Equal(5, model.Applications.Count); Assert.All(model.Applications, x => Assert.True(x.Enabled));
            live = live with { Recovery = new(2, RecoveryCause.ProbeFailed, now.AddMinutes(-11)) };
            model.PollAsync().GetAwaiter().GetResult();
            model.Theme = "white"; model.Page = "help"; Sta.Pump();
            Assert.True(model.ShowHealthSummary); Assert.Equal("1", model.FailedChecks);
            Assert.Equal("2", model.RecoveryAttempts);
            Assert.Equal(now.AddMinutes(-11).ToLocalTime().ToString("dd.MM HH:mm:ss"), model.LastRecoveryTime);
            UiScreenshots.Save(window, "slx40-help-white");
            model.Theme = "aurora"; model.Page = "help";
            model.PrepareReportCommand.Execute(null); Sta.Resize(window, 1200, 820);
            string body = model.ReportPreview;
            Assert.DoesNotContain(UiFixtures.Primary.Secret, body); Assert.DoesNotContain(UiFixtures.Primary.Name, body);
            Assert.DoesNotContain("slxvpn.com", body); Assert.DoesNotContain("Fixture", body);
            Assert.DoesNotContain("Google Chrome", body);
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "synthetic-report.json"), body);
            UiScreenshots.Save(window, "slx37-report");
            int attempts = 0;
            model.SubmitOverride = (sent, _) =>
            {
                Assert.Equal(body, sent); attempts++;
                return attempts == 1 ? Task.FromException<string>(new ClientFault("REPORT_UNKNOWN")) : Task.FromResult(new string('f', 24));
            };
            model.SubmitReportCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Assert.Equal(body, model.ReportPreview);
            model.SubmitReportCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Sta.Pump(); Assert.True(model.HasReceipt);
            Assert.Contains(Sta.Descendants<Button>(window), x => x.IsVisible && ReferenceEquals(x.Command, model.CopyReceiptCommand));
            UiScreenshots.Save(window, "slx37-receipt");
            Assert.False(model.HasReportPreview); Assert.Contains(new string('f', 24), model.ReportResult);
        }
        finally
        {
            Motion.Suppressed = before;
            window.DataContext = original; Text.Catalog.SetLanguage(original.Language); ThemeManager.Apply(original.Theme);
            Sta.Resize(window, 1200, 820);
        }
    }
}
