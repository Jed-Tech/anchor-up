using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.Platform;

// Only allow fixed categories, enums, counts and geometry into the log.
// Native errors, titles, display names and client identities are never serialized.
internal enum Failure { Settings, Command, Tray, Display, Notification, ExternalLink, ClientCount }

internal sealed class LocalDiagnostics(string root, long limit = 512 * 1024)
{
    private readonly string _path = Path.Combine(root, "logs", "anchor-up.log");

    public void Error(Failure failure) => Write("Error " + failure);

    public void Record(BatchOutcome outcome, DisplaySnapshot snapshot, bool detailed)
    {
        if (!detailed && outcome.Status is not (BatchStatus.Failed or BatchStatus.Busy) && outcome.Counts.Failed == 0) return;
        Write($"Batch {outcome.Status} completed={outcome.Counts.Completed} failed={outcome.Counts.Failed} released={outcome.Counts.Released}");
        if (detailed)
            foreach (var display in snapshot.Displays)
                Write($"Monitor {Rect(display.Bounds)} work={Rect(display.WorkArea)}");
        foreach (var client in outcome.Windows)
        {
            if (detailed)
                Write($"Client {client.Status} attempts={client.Attempts} intended={Rect(client.Intended)} adjusted={Rect(client.Adjusted)} observed={Rect(client.Observed)}");
            else if (client.Status is OperationStatus.Failed or OperationStatus.Stale or OperationStatus.Unavailable)
                Write($"Client {client.Status}");
        }
    }

    private static string Rect(DesktopRect? r) => r is { } b ? $"{b.X},{b.Y} {b.Width}x{b.Height}" : "-";

    private void Write(string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (File.Exists(_path) && new FileInfo(_path).Length >= limit)
                File.Move(_path, _path + ".1", true);
            File.AppendAllText(_path, $"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A full or inaccessible disk must not interrupt a command or cause recursive logging.
        }
    }
}
