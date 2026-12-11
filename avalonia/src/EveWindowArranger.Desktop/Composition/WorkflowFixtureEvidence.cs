using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("EveWindowArranger.Desktop.Tests")]

namespace EveWindowArranger.Desktop.Composition;

internal sealed class WorkflowFixtureEvidence(string root)
{
    private readonly string _path = Path.Combine(root, "workflow-state.json");
    private readonly string _warning = Path.Combine(root, "workflow-evidence-warning.txt");

    internal int MissedWrites { get; private set; }

    internal void Write(string snapshot)
    {
        try
        {
            File.WriteAllText(_path + ".tmp", snapshot);
            File.Move(_path + ".tmp", _path, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (++MissedWrites != 1)
                return;

            try
            {
                File.WriteAllText(_warning, $"A fixture evidence snapshot was missed. {error.Message}");
            }
            catch (Exception warningError) when (warningError is IOException or UnauthorizedAccessException)
            {
                // Report the missed count in the next snapshot if the run directory is unavailable.
            }
        }
    }
}
