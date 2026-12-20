using System.Security.Cryptography;
using System.Text;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Configuration;

public sealed class JsonSettingsStore : ISettingsStore
{
    public const string FileName = "settings.json";
    public static string DefaultRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AnchorUp-EVE-Data");

    // A load can write during recovery. Serialize the entire read/decide/publish sequence
    // across store instances in the single-instance desktop process.
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public Task<SettingsResult> LoadAsync(string storageRoot, CancellationToken cancellationToken) =>
        RunAsync(storageRoot, LoadCoreAsync, cancellationToken);

    public Task<SettingsResult> SaveAsync(string storageRoot, AppSettingsV2 settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return RunAsync(storageRoot, async (path, token) =>
        {
            byte[] bytes;
            try { bytes = Utf8.GetBytes(SettingsJson.Write(settings)); }
            catch (ArgumentException error) { return new(SettingsStatus.Invalid, null, [error.Message]); }

            // Never recover as a side effect of saving a potentially stale draft.
            var (current, _) = await ReadAsync(path, token);
            if (current.Status is not (SettingsStatus.Absent or SettingsStatus.Valid))
                return current;

            await PublishAsync(path, bytes, current.Status, token);
            return new(SettingsStatus.Valid, settings, []);
        }, cancellationToken);
    }

    public Task<SettingsResult> ConfirmResetAsync(string storageRoot, SettingsResult prompt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        if (!prompt.CanConfirmReset)
            throw new ArgumentException("A pending recovery prompt is required.", nameof(prompt));

        return RunAsync(storageRoot, async (path, token) =>
        {
            var (current, original) = await ReadAsync(path, token);
            if (current.Status != prompt.Status || Fingerprint(original) != prompt.ResetFingerprint)
                return new(SettingsStatus.Unavailable, null, ["Settings changed. Reload before resetting."]);

            await PreserveAsync(path, original, token);
            var defaults = AppSettingsV2.Default;
            await PublishAsync(path, Utf8.GetBytes(SettingsJson.Write(defaults)), current.Status, token);
            return new(SettingsStatus.Valid, defaults, []);
        }, cancellationToken);
    }

    private static async Task<SettingsResult> LoadCoreAsync(string path, CancellationToken token)
    {
        var (current, original) = await ReadAsync(path, token);
        switch (current.Status)
        {
            case SettingsStatus.RepairRequired:
                var repaired = Utf8.GetBytes(SettingsJson.Write(current.Settings!));
                await PreserveAsync(path, original, token);
                await PublishAsync(path, repaired, current.Status, token);
                return current with
                {
                    Status = SettingsStatus.Valid,
                    Issues = [$"Removed {current.Issues.Length} invalid monitor record(s). The original file was preserved."]
                };

            case SettingsStatus.Invalid:
                var (backup, bytes) = await ReadAsync(path + ".bak", token);
                if (backup.Status == SettingsStatus.Valid)
                {
                    await WriteAtomicAsync(path, bytes, true, token);
                    return backup with { Issues = ["Restored settings from the backup."] };
                }
                return current with { ResetFingerprint = Fingerprint(original) };

            case SettingsStatus.UnsupportedSchema:
                return current with { ResetFingerprint = Fingerprint(original) };

            default:
                return current;
        }
    }

    private static string Fingerprint(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private static async Task<(SettingsResult Result, byte[] Bytes)> ReadAsync(string path, CancellationToken token)
    {
        byte[] bytes;
        try { bytes = await File.ReadAllBytesAsync(path, token); }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return (new(SettingsStatus.Absent, null, []), []);
        }

        try
        {
            var start = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0;
            return (SettingsJson.Read(Utf8.GetString(bytes, start, bytes.Length - start)), bytes);
        }
        catch (DecoderFallbackException error)
        {
            return (new(SettingsStatus.Invalid, null, [error.Message]), bytes);
        }
    }

    private static async Task<SettingsResult> RunAsync(string storageRoot,
        Func<string, CancellationToken, Task<SettingsResult>> action, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageRoot);
        if (!Path.IsPathFullyQualified(storageRoot))
            throw new ArgumentException("Supply an absolute settings directory.", nameof(storageRoot));

        var path = Path.Combine(Path.GetFullPath(storageRoot), FileName);
        await Gate.WaitAsync(token);
        try { return await action(path, token); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new(SettingsStatus.Unavailable, null, [error.Message]);
        }
        finally { Gate.Release(); }
    }

    private static Task PreserveAsync(string path, byte[] original, CancellationToken token) =>
        WriteAtomicAsync(Path.Combine(Path.GetDirectoryName(path)!, "preserved", $"settings-{Guid.NewGuid():N}.json"),
            original, false, token);

    private static async Task PublishAsync(string path, byte[] bytes, SettingsStatus previous, CancellationToken token)
    {
        if (previous == SettingsStatus.Valid)
        {
            await WriteAtomicAsync(path, bytes, true, token, path + ".bak");
            return;
        }

        // No valid outgoing primary. Seed a usable backup before publishing the first
        // configuration. A repaired document must never displace an existing good backup.
        if (previous != SettingsStatus.RepairRequired ||
            (await ReadAsync(path + ".bak", token)).Result.Status != SettingsStatus.Valid)
            await WriteAtomicAsync(path + ".bak", bytes, true, token);
        await WriteAtomicAsync(path, bytes, previous != SettingsStatus.Absent, token);
    }

    private static async Task WriteAtomicAsync(string path, byte[] bytes, bool overwrite,
        CancellationToken token, string? backup = null)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $".settings-{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await stream.WriteAsync(bytes, token);
                stream.Flush(flushToDisk: true);
            }

            token.ThrowIfCancellationRequested();
            if (backup is null)
                File.Move(temporary, path, overwrite);
            else
                File.Replace(temporary, path, backup);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }
}
