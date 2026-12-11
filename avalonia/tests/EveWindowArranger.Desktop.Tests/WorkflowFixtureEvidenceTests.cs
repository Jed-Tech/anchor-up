using EveWindowArranger.Desktop.Composition;
using Xunit;

namespace EveWindowArranger.Desktop.Tests;

public sealed class WorkflowFixtureEvidenceTests
{
    [Fact]
    public void LockedSnapshotRecordsMissAndAllowsTheNextWrite()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows replacement honors the reader's delete sharing mode.");
        var root = Directory.CreateTempSubdirectory("anchor-up-evidence-");
        var state = Path.Combine(root.FullName, "workflow-state.json");
        var warning = Path.Combine(root.FullName, "workflow-evidence-warning.txt");
        try
        {
            var evidence = new WorkflowFixtureEvidence(root.FullName);
            evidence.Write("first");

            using (File.Open(state, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                evidence.Write("missed");
                Assert.Equal(1, evidence.MissedWrites);
                Assert.Equal("first", File.ReadAllText(state));
                Assert.Contains("snapshot was missed", File.ReadAllText(warning));
            }

            evidence.Write("next");
            Assert.Equal("next", File.ReadAllText(state));
            Assert.Equal(1, evidence.MissedWrites);
        }
        finally
        {
            File.Delete(state);
            File.Delete(state + ".tmp");
            File.Delete(warning);
            root.Delete();
        }
    }
}
