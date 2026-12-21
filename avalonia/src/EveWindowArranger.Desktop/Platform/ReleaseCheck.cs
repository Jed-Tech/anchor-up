using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveWindowArranger.Desktop.Platform;

internal sealed record ReleaseCheck(string Message, Version? Newer = null)
{
    internal string? ReleaseUrl => Newer is null ? null : $"https://github.com/Jed-Tech/anchor-up/releases/tag/v{Newer}";

    private sealed record Release(
        [property: JsonPropertyName("tag_name")] string Tag,
        [property: JsonRequired, JsonPropertyName("draft")] bool Draft,
        [property: JsonRequired, JsonPropertyName("prerelease")] bool Prerelease);

    private static readonly HttpClient GitHub = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        MaxResponseContentBufferSize = 4 * 1024 * 1024
    };

    internal static async Task<ReleaseCheck> RunAsync(Version installed, HttpClient? client = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        Version? newest = null;
        try
        {
            for (var page = 1; ; page++)
            {
                // Construct every request locally. Never follow URLs supplied by release metadata.
                using var request = new HttpRequestMessage(HttpMethod.Get,
                    $"https://api.github.com/repos/Jed-Tech/anchor-up/releases?per_page=100&page={page}");
                request.Headers.UserAgent.ParseAdd($"AnchorUp/{installed}");
                using var response = await (client ?? GitHub).SendAsync(request, timeout.Token).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.TooManyRequests ||
                    (response.StatusCode == HttpStatusCode.Forbidden &&
                     response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining) && remaining.Contains("0")))
                    return new("GitHub request limit reached. Try again later.");
                response.EnsureSuccessStatusCode();
                var bytes = await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false);
                var releases = JsonSerializer.Deserialize<Release[]>(bytes) ?? throw new JsonException();
                foreach (var release in releases)
                {
                    if (release is null || release.Tag is null) throw new JsonException();
                    if (release.Draft || (installed.Major >= 1 && release.Prerelease)) continue;
                    if (!release.Tag.StartsWith('v') || !Version.TryParse(release.Tag.AsSpan(1), out var version) ||
                        version.Build < 0 || version.Revision >= 0 || release.Tag != $"v{version}") continue;
                    if (version > installed && (newest is null || version > newest)) newest = version;
                }
                if (!response.Headers.TryGetValues("Link", out var links) ||
                    !links.Any(link => link.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase))) break;
                if (page >= 50 || releases.Length == 0) throw new JsonException();
            }
            return newest is null ? new("Anchor Up is up to date.") : new($"Version {newest} is available.", newest);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or IOException)
        {
            return new("Could not check for updates. Try again later.");
        }
    }
}
