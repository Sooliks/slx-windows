using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using Slx.Client.Core;
namespace Slx.Client.Windows;

// Only a user-approved snapshot. Never send the subscription URL, profile, or token.
public sealed class ReportClient
{
    private readonly Func<HttpMessageHandler> handler;
    public ReportClient() : this(() => new HttpClientHandler
        { AllowAutoRedirect = false, UseCookies = false, UseProxy = false }) { }
    internal ReportClient(Func<HttpMessageHandler> handler) => this.handler = handler;
    public async Task<string> SendAsync(string url, string installation, string preview, CancellationToken token)
    {
        var segments = SubscriptionClient.ValidateUrl(url).AbsolutePath.Split('/');
        if (segments[3].Length != 43 || installation.Length != 70 || !installation.StartsWith("slxw1-", StringComparison.Ordinal)
            || !installation[6..].All(char.IsAsciiHexDigit)) throw new ClientFault("REPORT_DEVICE");
        if (Encoding.UTF8.GetByteCount(preview) > 16384) throw new ClientFault("REPORT_SIZE");
        string stamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        string signed = string.Join('\n', "slx-report-v1", segments[2], installation, stamp, preview);
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(segments[3]), Encoding.UTF8.GetBytes(signed));
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://slxvpn.com/api/windows/reports");
        request.Headers.Add("X-Slx-Device", segments[2]);
        request.Headers.Add("X-Hwid", installation);
        request.Headers.Add("X-Slx-Time", stamp);
        request.Headers.Add("X-Slx-Signature", Convert.ToHexStringLower(signature));
        request.Content = new StringContent(preview, Encoding.UTF8, "application/json");
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(TimeSpan.FromSeconds(16));
        using var http = new HttpClient(handler()) { Timeout = Timeout.InfiniteTimeSpan };
        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, budget.Token);
            if (response.StatusCode != HttpStatusCode.OK) throw new ClientFault(response.StatusCode switch
            {
                HttpStatusCode.Forbidden => "REPORT_DEVICE", HttpStatusCode.TooManyRequests => "REPORT_LIMIT",
                HttpStatusCode.RequestTimeout => "REPORT_CLOCK", HttpStatusCode.BadRequest => "REPORT_INVALID",
                _ => "REPORT_UNKNOWN"
            });
            await response.Content.LoadIntoBufferAsync(24, budget.Token);
            string receipt = await response.Content.ReadAsStringAsync(budget.Token);
            if (receipt.Length == 24 && receipt.All(char.IsAsciiHexDigit)) return receipt;
            throw new ClientFault("REPORT_UNKNOWN");
        }
        catch (Exception error) when (error is IOException or HttpRequestException or OperationCanceledException or InvalidOperationException)
        { throw new ClientFault("REPORT_UNKNOWN"); }
    }
}
