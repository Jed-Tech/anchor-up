using System.Text;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Configuration;

public sealed class JsonSettingsStore : ISettingsStore
{
    public const string FileName = "settings.json";

    public async Task<SettingsResult> LoadAsync(string storageRoot, CancellationToken cancellationToken)
    {
        var path = SettingsPath(storageRoot);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, 4096, FileOptions.Asynchronous);
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true));
            return SettingsJson.Read(await reader.ReadToEndAsync(cancellationToken));
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(SettingsStatus.Absent, null, []);
        }
        catch (DecoderFallbackException error)
        {
            return new(SettingsStatus.Invalid, null, [error.Message]);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new(SettingsStatus.Unavailable, null, [error.Message]);
        }
    }

    public async Task<SettingsResult> SaveAsync(string storageRoot, AppSettingsV2 settings,
        CancellationToken cancellationToken)
    {
        var path = SettingsPath(storageRoot);
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(settings);

        string json;
        try
        {
            json = SettingsJson.Write(settings);
        }
        catch (ArgumentException error)
        {
            return new(SettingsStatus.Invalid, null, [error.Message]);
        }

        var existing = await LoadAsync(storageRoot, cancellationToken);
        if (existing.Status is not (SettingsStatus.Valid or SettingsStatus.Absent))
            return existing;
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".settings-{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await stream.WriteAsync(Encoding.UTF8.GetBytes(json), cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            cancellationToken.ThrowIfCancellationRequested();
            // A sibling rename publishes the complete file without truncating the previous settings.
            File.Move(temporary, path, overwrite: existing.Status == SettingsStatus.Valid);
            return new(SettingsStatus.Valid, settings, []);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new(SettingsStatus.Unavailable, null, [error.Message]);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    private static string SettingsPath(string storageRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageRoot);
        if (!Path.IsPathFullyQualified(storageRoot))
            throw new ArgumentException("Supply an absolute settings directory.", nameof(storageRoot));

        return Path.Combine(Path.GetFullPath(storageRoot), FileName);
    }
}
