using System.Text.Json;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace EveWindowArranger.Desktop.Platform;

internal sealed record ReleaseCheck(string Message, Version? Newer = null)
{
    private const string BaseUrl = "https://jed-tech.github.io/anchor-up/updates/";
    private const string Releases = "https://github.com/Jed-Tech/anchor-up/releases";
    internal string? ReleaseUrl => Newer is null ? null : $"{Releases}/tag/v{Newer}";

    private static readonly HttpClient Pages = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        MaxResponseContentBufferSize = 16 * 1024
    };

    internal static async Task<ReleaseCheck> RunAsync(Version installed, HttpClient? client = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            var source = new SimpleWebSource(BaseUrl, new FeedReader(client ?? Pages, timeout.Token));
            var feed = await source.GetReleaseFeed(NullVelopackLogger.Instance, null, "win").ConfigureAwait(false);
            if (feed.Assets is not [{ } asset] || asset.PackageId != "AnchorUp-EVE" ||
                asset.Type != VelopackAssetType.Full || asset.Size <= 0 ||
                !Digest(asset.SHA256, 64) || !Digest(asset.SHA1, 40) ||
                !Version.TryParse(asset.Version?.ToString(), out var version) ||
                version.Build < 0 || version.Revision >= 0 ||
                asset.FileName != $"{Releases}/download/v{version}/AnchorUp-EVE-{version}-full.nupkg")
                throw new InvalidDataException();

            return version > installed ? new($"Version {version} is available.", version) : new("Anchor Up is up to date.");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Transport and Velopack parse errors must not interrupt startup.
            return new("Could not check for updates. Try again later.");
        }
    }

    private static bool Digest(string? value, int length) =>
        value?.Length == length && value.All(Uri.IsHexDigit);

    private sealed class FeedReader(HttpClient client, CancellationToken token) : IFileDownloader
    {
        public async Task<string> DownloadString(string url, IDictionary<string, string>? headers = null, double timeout = 30)
        {
            // Static metadata is identical on every machine. Drop Velopack's OS and RID query.
            var path = new Uri(url).GetLeftPart(UriPartial.Path);
            if (path != BaseUrl + "releases.win.json") throw new InvalidDataException();
            var bytes = await client.GetByteArrayAsync(path, token).ConfigureAwait(false);
            if (bytes.Length > 16 * 1024) throw new InvalidDataException();
            using var json = JsonDocument.Parse(bytes);
            var assets = json.RootElement.GetProperty("Assets");
            if (assets.GetArrayLength() != 1 || assets[0].GetProperty("Type").GetString() != "Full")
                throw new InvalidDataException();
            var raw = assets[0].GetProperty("Version").GetString();
            if (!Version.TryParse(raw, out var version) || version.ToString() != raw)
                throw new InvalidDataException();
            return json.RootElement.GetRawText();
        }

        public Task<byte[]> DownloadBytes(string url, IDictionary<string, string>? headers = null, double timeout = 30)
            => throw new NotSupportedException();

        public Task DownloadFile(string url, string targetFile, Action<int> progress,
            IDictionary<string, string>? headers = null, double timeout = 30, CancellationToken cancelToken = default)
            => throw new NotSupportedException();
    }
}
