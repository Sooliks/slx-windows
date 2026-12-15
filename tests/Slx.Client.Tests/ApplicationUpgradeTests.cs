using Slx.Client.Core;
using Slx.Client.Service;
using Slx.Client.Windows;
using Xunit;
namespace Slx.Client.Tests;
public sealed class ApplicationUpgradeTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "slx-upgrade-" + Guid.NewGuid().ToString("N"));
    [Theory]
    [InlineData(@"Yandex\YandexBrowser\Application", "browser.exe")]
    [InlineData(@"Google\Chrome\Application", "chrome.exe")]
    [InlineData(@"Microsoft\Edge\Application", "msedge.exe")]
    public void BrowserTracksVersionChangeAndReturnToStableLauncher(string folder, string file)
    {
        var old = Rule(Path.Combine(folder, "120.0.8.12", file));
        var current = Install(Path.Combine(folder, "131.0.9.14", file));
        Install(Path.Combine(folder, "131.0.9.14-backup", file));
        Install(Path.Combine(folder, "131.0.9.15", "other.exe"));
        Assert.Equal(old with { ExecutablePath = current }, Assert.Single(VersionedApplicationPaths.Refresh([old])));
        Assert.Equal(current, Assert.Single(Prepare(old)).ExecutablePath);
        var stable = Install(Path.Combine(folder, file));
        var sideBySide = Prepare(old);
        Assert.Equal(2, sideBySide.Count);
        File.Delete(current);
        Assert.Equal(stable, Assert.Single(Prepare([.. sideBySide])).ExecutablePath);
        Assert.Equal(stable, Assert.Single(VersionedApplicationPaths.Refresh(sideBySide)).ExecutablePath);
    }
    [Theory]
    [InlineData(@"Discord\app-1\Discord.exe", @"Discord\app-2\Discord.exe")]
    [InlineData(@"Roblox\Versions\version-1\RobloxPlayerBeta.exe", @"Roblox\Versions\version-2\RobloxPlayerBeta.exe")]
    public void OldVersionRemovedAfterNewOneWasAlreadyIncluded(string before, string after)
    {
        var previous = Rule(before);
        Install(before); Install(after);
        var both = Prepare(previous);
        Assert.Equal(2, both.Count);
        File.Delete(previous.ExecutablePath);
        var surviving = both.Single(app => app.ExecutablePath == Path.Combine(root, after));
        Assert.Equal(surviving, Assert.Single(Prepare([.. both])));
        Assert.Equal(surviving, Assert.Single(VersionedApplicationPaths.Refresh(both)));
        var disabled = surviving with { Enabled = false };
        Assert.Equal(new[] { previous, disabled }, VersionedApplicationPaths.Refresh([previous, disabled]));
    }
    [Theory]
    [InlineData(@"Local\AnthropicClaude\app-5.0.2\claude.exe", @"Local\AnthropicClaude\app-6.0.2\claude.exe")]
    [InlineData(@"Local\AnthropicClaude\app-1.0\resources\chrome-native-host.exe", @"Local\AnthropicClaude\app-2.0\resources\chrome-native-host.exe")]
    [InlineData(@"Roaming\Claude\claude-code\2.0\aabbcc112233\claude.exe", @"Roaming\Claude\claude-code\2.1\112233aabbcc\claude.exe")]
    [InlineData(@"Roaming\Claude\claude-code\2.0\claude.exe", @"Roaming\Claude\claude-code\2.1\112233aabbcc\claude.exe")]
    public void ServiceRecoversExactRoleInOriginalUserRoot(string old, string next)
    {
        var rule = Rule(old);
        Install(@"Roaming\Claude\claude-code\2.1\invalid\claude.exe");
        Install(@"Local\AnthropicClaude\app-9.1\other.exe");
        Install(@"Local\AnthropicClaude\app-unknown\claude.exe");
        Assert.Equal(rule with { ExecutablePath = Install(next) }, Assert.Single(Prepare(rule)));
    }
    [Fact]
    public void NoGuessingByFilenameOrCrossingAJunction()
    {
        Install(@"Other\Application\13.0.1.1\browser.exe");
        var other = Rule(@"Other\Application\12.0.1.1\browser.exe");
        Assert.False(VersionedApplicationPaths.NeedsRefresh(other));
        Install(@"Outside\browser.exe");
        string folder = Path.Combine(root, @"Yandex\YandexBrowser\Application");
        Directory.CreateDirectory(folder);
        using var link = LocalJunctionFixture.Create(Path.Combine(folder, "13.0.1.1"), Path.Combine(root, "Outside"));
        var old = Rule(@"Yandex\YandexBrowser\Application\12.0.1.1\browser.exe");
        Assert.Equal(old, Assert.Single(VersionedApplicationPaths.Refresh([old])));
        Assert.Throws<ClientFault>(() => Prepare(old));
    }
    [Theory]
    [InlineData("OpenAI.Codex_26.12.1.0_x64__2p2nqsd0c76g0", true)]
    [InlineData("OpenAI.Codex_26.12.1.0_x64__other", false)]
    [InlineData("OpenAI.Codex_backup_x64__2p2nqsd0c76g0", false)]
    public void RecoveryPinsPackageFamily(string name, bool known) => Assert.Equal(known, VersionLookup.CodexPackage(name));
    private AppRule Rule(string relative) => CoreFixtures.App(Path.Combine(root, relative));
    private static List<AppRule> Prepare(params AppRule[] rules) =>
        RecoveredApplicationPlan.Prepare(CoreFixtures.Plan() with { Applications = [.. rules] }, default).Applications;
    private string Install(string relative)
    {
        string path = Path.Combine(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.Copy(Environment.ProcessPath!, path);
        return path;
    }
    public void Dispose() { if (Directory.Exists(root)) Directory.Delete(root, true); }
}
