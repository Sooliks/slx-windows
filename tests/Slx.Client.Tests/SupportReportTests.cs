using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Slx.Client.Core;
using Slx.Client.Windows;
using Xunit;
namespace Slx.Client.Tests;
public class SupportReportTests
{
    private static readonly string Token = new('A', 43), Device = new('1', 24), Installation = "slxw1-" + new string('b', 64);
    private sealed class Handler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("https://slxvpn.com/api/windows/reports", request.RequestUri!.AbsoluteUri);
            Assert.Equal(HttpMethod.Post, request.Method);
            string content = await request.Content!.ReadAsStringAsync(token);
            Assert.Equal("{}", content);
            string signed = string.Join('\n', "slx-report-v1", Device, Installation, request.Headers.GetValues("X-Slx-Time").Single(), content);
            Assert.Equal(Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Token), Encoding.UTF8.GetBytes(signed))),
                request.Headers.GetValues("X-Slx-Signature").Single());
            Assert.DoesNotContain(Token, request.ToString());
            return new(status) { Content = new StringContent(body) };
        }
    }
    [Theory]
    [InlineData(200, "abcdefab1234567890abcdef", null)]
    [InlineData(200, "fake", "REPORT_UNKNOWN")]
    [InlineData(200, "abcdefab1234567890abcdefabc", "REPORT_UNKNOWN")]
    [InlineData(301, "", "REPORT_UNKNOWN")]
    [InlineData(403, "", "REPORT_DEVICE")]
    [InlineData(429, "", "REPORT_LIMIT")]
    public async Task OnlyAnAcknowledgedReceiptCanShowSuccess(int status, string body, string? expected)
    {
        var client = new ReportClient(() => new Handler((HttpStatusCode)status, body));
        var task = client.SendAsync($"https://slxvpn.com/sub/{Device}/{Token}", Installation, "{}", default);
        if (expected is null) Assert.Equal(body, await task);
        else Assert.Equal(expected, (await Assert.ThrowsAsync<ClientFault>(() => task)).Code);
    }
    [Theory]
    [InlineData("WinWS", "Winws")]
    [InlineData("ExitLagService", "ExitLag")]
    [InlineData("my-exitlag-report", null)]
    [InlineData("notepad", null)]
    public void HintsOnlyUseKnownNames(string input, string? result) => Assert.Equal(result, NetworkTools.Known(input));
    [Fact]
    public void OlderClientsCanStillReadBaseThemeAndRouting()
    {
        var settings = new ClientPreferences(Theme:"terminal", Applications:[CoreFixtures.App(@"C:\safe.exe")]) { Palette = "ember" };
        var persisted = JsonSerializer.Serialize(settings);
        var parsed = JsonSerializer.Deserialize<ClientPreferences>(persisted)!;
        Assert.Equal("terminal", parsed.Theme); Assert.Equal("ember", parsed.ActiveTheme); Assert.Single(parsed.Applications!);
        var white = JsonSerializer.Deserialize<ClientPreferences>(JsonSerializer.Serialize(settings with { Palette = "white" }))!;
        Assert.Equal("white", white.ActiveTheme); Assert.Equal("White", ClientPreferences.ThemeFile(white.ActiveTheme));
        Assert.Equal("terminal", (parsed with { Palette = "unsupported" }).ActiveTheme);
    }
}
