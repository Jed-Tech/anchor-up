using System.Net;
using EveWindowArranger.Desktop.Platform;
using Xunit;

namespace EveWindowArranger.Desktop.Tests;

public class ReleaseCheckTests
{
    private sealed class Feed(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests.Add($"{request.Method} {request.RequestUri}");
            if (body == "timeout") throw new TaskCanceledException();
            if (body == "offline") throw new HttpRequestException();
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static string Valid => """
        {"Assets":[{"PackageId":"AnchorUp-EVE","Version":"0.9.0","Type":"Full","FileName":"https://github.com/Jed-Tech/anchor-up/releases/download/v0.9.0/AnchorUp-EVE-0.9.0-full.nupkg","SHA1":"13230C63B2C32A53800EE16DB0065D7679204081","SHA256":"2FA68E3D1E26796B0069E2C9B4614A2CD3389076CCCAE0442E2B3D36110EB1C9","Size":52149854}]}
        """;

    private static async Task<ReleaseCheck> Check(string body, string installed, HttpStatusCode status = HttpStatusCode.OK)
    {
        var feed = new Feed(body, status);
        using var client = new HttpClient(feed);
        var result = await ReleaseCheck.RunAsync(Version.Parse(installed), client);
        Assert.Equal("GET https://jed-tech.github.io/anchor-up/updates/releases.win.json", Assert.Single(feed.Requests));
        return result;
    }

    [Fact]
    public async Task GeneratedFeedOffersOnlyNewerVersions()
    {
        var result = await Check(Valid, "0.7.0");
        Assert.Equal("https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0", result.ReleaseUrl);
        foreach (var installed in new[] { "0.9.0", "1.0.0" })
            Assert.Contains("up to date", (await Check(Valid, installed)).Message);
        Assert.Equal(new Version(1, 1, 0), (await Check(Valid.Replace("0.9.0", "1.1.0"), "1.0.0")).Newer);
    }

    [Fact]
    public async Task RejectsBrokenOrUnexpectedFeeds()
    {
        var entry = Valid[(Valid.IndexOf('[') + 1)..Valid.LastIndexOf(']')];
        foreach (var body in new[] { "offline", "timeout", "{", "{}", "null", Valid.Replace(entry, ""),
            Valid.Replace(entry, entry + "," + entry), Valid.Replace("Full", "Delta"),
            Valid.Replace("AnchorUp-EVE", "Other"), Valid.Replace("github.com", "example.org"),
            Valid.Replace("SHA256", "missing"), Valid.Replace("0.9.0", "0.09.0"), Valid + new string(' ', 16384) })
        {
            var result = await Check(body, "0.8.0");
            Assert.Null(result.ReleaseUrl);
            Assert.Contains("Could not", result.Message);
        }
        foreach (var code in new[] { HttpStatusCode.Redirect, HttpStatusCode.NotFound, HttpStatusCode.ServiceUnavailable })
            Assert.Contains("Could not", (await Check(Valid, "0.8.0", code)).Message);
    }
}
