using System.Net;
using EveWindowArranger.Desktop.Platform;
using Xunit;

namespace EveWindowArranger.Desktop.Tests;

public class ReleaseCheckTests
{
    private static readonly Version Beta = new(0, 9, 0);
    private sealed class Feed(params HttpResponseMessage[] pages) : HttpMessageHandler
    {
        internal int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"https://api.github.com/repos/Jed-Tech/anchor-up/releases?per_page=100&page={++Calls}",
                request.RequestUri!.AbsoluteUri);
            Assert.Null(request.Headers.Authorization);
            if (Calls > pages.Length) throw new HttpRequestException();
            return Task.FromResult(pages[Calls - 1]);
        }
    }

    private static HttpResponseMessage Page(string body, bool more = false)
    {
        var response = new HttpResponseMessage { Content = new StringContent(body) };
        if (more) response.Headers.Add("Link", "<https://example.invalid/>; rel=\"next\"");
        return response;
    }

    [Fact]
    public async Task LaterStableReleaseWinsAcrossPagesWithoutFetchingAssets()
    {
        var betas = Enumerable.Range(1, 10).Select(i =>
            $$"""{"tag_name":"v0.9.{{i}}","prerelease":true,"draft":false}""");
        var feed = new Feed(Page("[" + string.Join(",", betas) + "]", true),
            Page("""[{"tag_name":"v1.0.0","draft":false,"prerelease":false,"html_url":"https://example.invalid"}]"""));
        using var client = new HttpClient(feed);
        var result = await ReleaseCheck.RunAsync(Beta, client);
        Assert.Equal("https://github.com/Jed-Tech/anchor-up/releases/tag/v1.0.0", result.ReleaseUrl);
        Assert.Equal(2, feed.Calls);
    }

    [Theory]
    [InlineData("0.9.0", "0.10.0")]
    [InlineData("1.0.0", null)]
    public async Task FiltersDraftsInvalidTagsAndIneligibleBetas(string installed, string? expected)
    {
        using var client = new HttpClient(new Feed(Page("""
            [{"tag_name":"v3.0.0","draft":true,"prerelease":false},
             {"tag_name":"v2.0.0/other","draft":false,"prerelease":false},
             {"tag_name":"v0.8.0","draft":false,"prerelease":false},
             {"tag_name":"v0.9.0","draft":false,"prerelease":false},
             {"tag_name":"v0.10.0","draft":false,"prerelease":true},
             {"tag_name":"v0.9.9","draft":false,"prerelease":true}]
            """)));
        var result = await ReleaseCheck.RunAsync(Version.Parse(installed), client);
        Assert.Equal(expected, result.Newer?.ToString());
        if (expected is null) Assert.Contains("up to date", result.Message);
    }

    [Theory]
    [InlineData("v1.1.0", true)]
    [InlineData("v1.0.0", false)]
    [InlineData("v0.9.0", false)]
    public async Task StableInstallIgnoresPrereleasesAndOlderOrEqualVersions(string tag, bool prerelease)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new[] { new { tag_name = tag, draft = false, prerelease } });
        using var client = new HttpClient(new Feed(Page(json)));
        Assert.Contains("up to date", (await ReleaseCheck.RunAsync(new(1, 0, 0), client)).Message);
    }

    [Theory]
    [InlineData(403)]
    [InlineData(429)]
    public async Task RateLimitIsNotSuccess(int status)
    {
        var response = new HttpResponseMessage((HttpStatusCode)status);
        response.Headers.Add("X-RateLimit-Remaining", "0");
        using var client = new HttpClient(new Feed(response));
        Assert.Contains("limit", (await ReleaseCheck.RunAsync(Beta, client)).Message);
    }

    [Fact]
    public async Task OfflineMalformedOrIncompleteResponsesFailClosed()
    {
        foreach (var feed in new[] { new Feed(), new Feed(Page("{")), new Feed(Page("[{}]")),
            new Feed(Page("""[{"tag_name":"v1.0.0","draft":false,"prerelease":false}]""", true)) })
        {
            using var client = new HttpClient(feed);
            var result = await ReleaseCheck.RunAsync(Beta, client);
            Assert.Null(result.ReleaseUrl);
            Assert.Contains("Could not check", result.Message);
        }
    }
}
