using Slx.Client.Windows;
using Xunit;
namespace Slx.Client.Tests;

public sealed class ToolServiceTests
{
    [Theory]
    [InlineData("zapret", "\"C:\\Program Files\\zapret\\winws.exe\" --filter-tcp=443")]
    [InlineData("zapret2", @"D:\tools\winws2.exe --debug")]
    [InlineData("GoodbyeDPI", @"C:\tools\goodbyedpi.exe -9")]
    public void ExactTargetsRequireAnUnchangedSnapshot(string name, string command)
    {
        var running = Assert.IsType<ToolService>(ToolService.Match(name, command, 16, 4));
        Assert.True(running.Running);
        Assert.NotEqual(running.Identity, ToolService.Match(name, command + " --changed", 16, 4)?.Identity);
        Assert.NotEqual(running, ToolService.Match(name, command, 16, 1));
        Assert.Null(ToolService.Match(name, command, 1, 4));
        Assert.Null(ToolService.Match(name, command, 16, 2));
        string[] valid = ["--slx-network-tool", "pause", name, running.Identity, "ru"];
        Assert.True(ToolService.Valid(valid));
        Assert.False(ToolService.Valid([..valid, "extra"]));
        Assert.False(ToolService.Valid([valid[0], "restart", name, valid[3], "en"]));
        Assert.False(ToolService.Valid([valid[0], "remove", "WinDivert", valid[3], "en"]));
        Assert.False(ToolService.Valid([valid[0], "remove", name, command, "en"]));
    }

    [Theory]
    [InlineData("WinDivert", @"C:\Tools\winws.exe")]
    [InlineData("zapret-copy", @"C:\Tools\winws.exe")]
    [InlineData("zapret", @"C:\Tools\goodbyedpi.exe")]
    [InlineData("zapret", @"C:\Tools\winws.exe.bak")]
    [InlineData("zapret", @"C:\Windows\cmd.exe /c C:\Tools\winws.exe")]
    [InlineData("zapret", @"C:\Program Files\winws.exe")]
    [InlineData("zapret", @"C:\Tools\..\winws.exe")]
    [InlineData("zapret", @"\\host\tools\winws.exe")]
    [InlineData("zapret", "\"C:\\test\\winws.exe\"bad")]
    [InlineData("zapret", "C:\\test\\\u202ewrong\\winws.exe")]
    [InlineData("GoodbyeDPI", "goodbyedpi.exe")]
    public void RejectsUnknownOrAmbiguousServices(string name, string command) =>
        Assert.Null(ToolService.Match(name, command, 16, 4));
}
