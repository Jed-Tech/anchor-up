using System.Collections.Immutable;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using static EveWindowArranger.Windows.Displays.WindowsNativeDisplayReader;

namespace EveWindowArranger.Windows.Tests.Displays;

internal enum MonitorSequenceStage { Extend, Duplicate, ExtendRestored }

internal sealed record RedactedDisplay(DesktopRect Bounds, DesktopRect WorkArea, PixelSize ActivePixels,
    double UiScale, bool IsPrimary, int? Number, string? UnavailableReason, int RouteCount,
    int DistinctSourceCount, bool CrossViewClone)
{
    public string NumberSource => Number.HasValue ? "GDI view suffix" : "Unknown or conflicting";
}

internal sealed record RedactedBindingOutcome(int BindingIndex, DesktopRect Bounds, string Status,
    string? UnavailableReason, int CandidateCount);

internal sealed record MonitorStageRecord(string Stage, string ExpectedTopology, string ObservedTopology,
    bool MatchesExpected, long? Revision, string CoordinateSpace, RedactedDisplay[] Displays,
    RedactedBindingOutcome[] Bindings, string[] Failures);

internal sealed record CapturedDisplayStage(DisplaySnapshot Snapshot, RedactedDisplay[] Displays,
    string[] AlignmentFailures);

internal sealed class MonitorSequenceCapture
{
    private readonly string outputDirectory;
    private readonly TimeSpan pollDelay;
    private readonly TimeSpan stageTimeout;
    private readonly Func<string>? databaseTopology;
    private JoinResult? latest;

    internal MonitorSequenceCapture(string outputDirectory, Func<CancellationToken, JoinResult> readWithProof,
        TimeSpan? pollDelay = null, TimeSpan? stageTimeout = null, Func<string>? databaseTopology = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        ArgumentNullException.ThrowIfNull(readWithProof);
        this.outputDirectory = outputDirectory;
        this.pollDelay = pollDelay ?? TimeSpan.FromMilliseconds(250);
        this.stageTimeout = stageTimeout ?? TimeSpan.FromSeconds(90);
        this.databaseTopology = databaseTopology;
        Source = new WindowsDisplaySource(token =>
        {
            latest = readWithProof(token);
            return latest.Observations;
        });
    }

    internal WindowsDisplaySource Source { get; }

    internal static string ReadDatabaseTopology()
    {
        try
        {
            return ReadCurrentTopology(virtualAware: false).Id switch
            {
                1 => "Internal",
                2 => "Clone",
                4 => "Extend",
                8 => "External",
                _ => "Unknown"
            };
        }
        catch (Win32Exception error)
        {
            return $"QueryStatus:{error.NativeErrorCode}";
        }
    }

    internal static ImmutableArray<MonitorBinding> OriginalBindings(DisplaySnapshot snapshot) =>
        [.. snapshot.Displays.Select((display, index) =>
            new MonitorBinding($"original-{index + 1}", display.Bounds))];

    internal Task<CapturedDisplayStage> ReadStableAsync(CancellationToken token) =>
        WaitAsync(null, null, null, token);

    internal Task<CapturedDisplayStage> WaitForStageAsync(MonitorSequenceStage stage,
        ImmutableArray<MonitorBinding> bindings, long? previousRevision, CancellationToken token) =>
        WaitAsync(stage, bindings, previousRevision, token);

    internal async Task<CapturedDisplayStage> ReadOnceAsync(CancellationToken token)
    {
        var snapshot = await Source.GetSnapshotAsync(token);
        var join = latest ?? throw new InvalidOperationException(
            "The display source did not produce native proof for the snapshot.");
        return Capture(snapshot, join);
    }

    private async Task<CapturedDisplayStage> WaitAsync(MonitorSequenceStage? stage,
        ImmutableArray<MonitorBinding>? bindings, long? previousRevision, CancellationToken token)
    {
        var watch = Stopwatch.StartNew();
        Directory.CreateDirectory(outputDirectory);
        var journal = Path.Combine(outputDirectory, stage is { } requested
            ? Path.ChangeExtension(StageFileName(requested), ".jsonl") : "initial.jsonl");
        while (true)
        {
            token.ThrowIfCancellationRequested();
            CapturedDisplayStage? candidate = null;
            Win32Exception? error = null;
            var reads = 0;
            try
            {
                var first = await ReadOnceAsync(token);
                reads++;
                var second = await ReadOnceAsync(token);
                reads++;
                if (Stable(first, second))
                    candidate = second;
            }
            catch (Win32Exception failure)
            {
                error = failure;
            }

            var detail = error?.Data[typeof(ReadFailure)] as ReadFailure;
            var entry = new
            {
                Utc = DateTimeOffset.UtcNow,
                ElapsedMs = watch.ElapsedMilliseconds,
                DatabaseTopology = databaseTopology?.Invoke(),
                SuccessfulReads = reads,
                Outcome = error is not null ? "Failed" : candidate is null ? "Unstable" : "Stable",
                ErrorCode = error?.NativeErrorCode,
                Operation = detail?.Operation,
                CloneRejection = detail?.Rejection,
                StandardDatabase = error?.Data[typeof(DatabaseComparison)] as DatabaseComparison,
                Revision = candidate?.Snapshot.Revision,
                Views = candidate?.Displays.Length ?? detail?.Views,
                Routes = candidate?.Displays.Sum(display => display.RouteCount) ?? detail?.Routes,
                Sources = detail?.Sources,
                Monitors = detail?.Monitors,
                MissingModes = detail?.MissingModes,
                Unavailable = candidate?.Displays.Count(display => display.UnavailableReason is not null)
            };
            await File.AppendAllTextAsync(journal, JsonSerializer.Serialize(entry) + Environment.NewLine, token);
            string[] failures;
            if (candidate is not null)
            {
                failures = stage is null ? candidate.AlignmentFailures
                    : ValidateStage(stage.Value, candidate, bindings, previousRevision).ToArray();
                if (stage is null || failures.Length == 0)
                {
                    if (stage is { } accepted)
                        await WriteStageRecordAsync(accepted, candidate, bindings, failures, token);
                    return candidate;
                }
            }
            else
            {
                failures = error is null ? ["Consecutive observations differed."]
                    : [$"Acquisition failed at {detail?.Operation ?? "Windows API"} ({error.NativeErrorCode})."];
            }

            if (watch.Elapsed >= stageTimeout)
            {
                if (stage is { } expected)
                    await WriteStageRecordAsync(expected, candidate, bindings, failures, token,
                        error is null ? "Unstable" : "AcquisitionFailed");
                throw new InvalidOperationException(stage is null
                    ? "No stable display observation was obtained within the allotted time."
                    : $"The {StageName(stage.Value)} stage did not stabilize as expected: {string.Join(" ", failures)}");
            }

            await Task.Delay(pollDelay, token);
        }
    }

    private static bool Stable(CapturedDisplayStage first, CapturedDisplayStage second) =>
        first.Snapshot.Revision == second.Snapshot.Revision &&
        first.Snapshot.Displays.SequenceEqual(second.Snapshot.Displays) &&
        first.Displays.SequenceEqual(second.Displays) &&
        first.AlignmentFailures.SequenceEqual(second.AlignmentFailures);

    private static CapturedDisplayStage Capture(DisplaySnapshot snapshot, JoinResult join)
    {
        var failures = new List<string>();
        var geometries = join.Observations.Geometry.OrderBy(geometry => geometry.SourceKey,
            StringComparer.Ordinal).ToArray();
        var proofByKey = new Dictionary<string, ViewProof>(StringComparer.Ordinal);
        foreach (var proof in join.Proof)
            if (!proofByKey.TryAdd(proof.GeometrySourceKey, proof))
                failures.Add("Native proof contains a duplicate geometry key.");

        if (geometries.Length != snapshot.Displays.Length)
            failures.Add("Native proof does not align with the published snapshot.");

        var displays = new List<RedactedDisplay>();
        var count = Math.Min(geometries.Length, snapshot.Displays.Length);
        for (var index = 0; index < count; index++)
        {
            var geometry = geometries[index];
            var display = snapshot.Displays[index];
            if (geometry.Bounds.ToDesktopRect() != display.Bounds ||
                geometry.WorkArea.ToDesktopRect() != display.WorkArea ||
                geometry.ActivePixels != display.ActivePixels ||
                geometry.EffectiveDpi / 96d != display.UiScale ||
                geometry.IsPrimary != display.IsPrimary ||
                geometry.Number != display.Number ||
                geometry.UnavailableReason != display.UnavailableReason)
                failures.Add("Native proof does not align with the published snapshot.");

            var routeCount = 0;
            var distinctSourceCount = 0;
            if (proofByKey.TryGetValue(geometry.SourceKey, out var proof))
            {
                routeCount = proof.RouteCount;
                distinctSourceCount = proof.DistinctSourceCount;
            }
            else
            {
                failures.Add("Native proof is missing for a display.");
            }

            displays.Add(new(display.Bounds, display.WorkArea, display.ActivePixels, display.UiScale,
                display.IsPrimary, display.Number, display.UnavailableReason?.ToString(), routeCount,
                distinctSourceCount, join.CrossViewClone));
        }

        if (proofByKey.Keys.Any(key => geometries.All(geometry => geometry.SourceKey != key)))
            failures.Add("Native proof contains an unmatched geometry key.");

        return new(snapshot, [.. displays], [.. failures.Distinct(StringComparer.Ordinal)]);
    }

    private static ImmutableArray<string> ValidateStage(MonitorSequenceStage stage,
        CapturedDisplayStage captured, ImmutableArray<MonitorBinding>? bindings, long? previousRevision)
    {
        var failures = new List<string>(captured.AlignmentFailures);
        var snapshot = captured.Snapshot;
        var displays = captured.Displays;
        if (previousRevision is { } previous && snapshot.Revision <= previous)
            failures.Add("Expected the stage revision to advance beyond the previous stage.");
        if (displays.Count(display => display.IsPrimary) != 1)
            failures.Add("Expected exactly one primary display.");
        if (displays.Any(display => display.Number is null) ||
            displays.Select(display => display.Number).Distinct().Count() != displays.Length)
            failures.Add("Expected known unique display numbers.");
        if (displays.Any(display => display.Bounds.Space != CoordinateSpace.WindowsPhysicalPixels ||
            display.WorkArea.Space != CoordinateSpace.WindowsPhysicalPixels))
            failures.Add("Expected Windows physical pixel coordinates.");
        if (displays.Any(display => !display.Bounds.Contains(display.WorkArea)))
            failures.Add("Expected each work area to lie within its bounds.");
        if (displays.Any(display => display.ActivePixels.Width != display.Bounds.Width ||
            display.ActivePixels.Height != display.Bounds.Height))
            failures.Add("Expected each active raster to match its physical bounds.");
        if (displays.Any(display => !double.IsFinite(display.UiScale) || display.UiScale <= 0))
            failures.Add("Expected a positive finite display scale.");
        if (displays.Any(display => display.UnavailableReason is not null))
            failures.Add("Expected every display to be available.");

        switch (stage)
        {
            case MonitorSequenceStage.Extend:
            case MonitorSequenceStage.ExtendRestored:
                if (displays.Length != 2 || displays[0].Bounds == displays[1].Bounds)
                    failures.Add("Expected two independent displays.");
                if (displays.Any(display => display.RouteCount != 1 || display.DistinctSourceCount != 1))
                    failures.Add("Expected one route for each independent view.");
                break;
            case MonitorSequenceStage.Duplicate:
                if (displays.Length != 1)
                    failures.Add("Expected one duplicated display.");
                if (displays.Any(display => display.RouteCount != 2 ||
                    display.DistinctSourceCount is < 1 or > 2))
                    failures.Add("Expected one confirmed surface with two routes.");
                break;
        }

        if (bindings is { } originals)
        {
            RedactedBindingOutcome[] outcomes;
            try
            {
                outcomes = BindingOutcomes(originals, snapshot);
            }
            catch (ArgumentException)
            {
                outcomes = [];
                failures.Add("Expected the original saved bindings to remain valid.");
            }

            if (originals.Length != 2)
                failures.Add("Expected two original extended display bindings.");
            foreach (var outcome in outcomes)
            {
                var exact = displays.Any(display => display.Bounds == outcome.Bounds);
                var expected = exact ? MonitorMatchStatus.Resolved : MonitorMatchStatus.Missing;
                if (outcome.Status != expected.ToString() || (!exact && stage == MonitorSequenceStage.Extend))
                    failures.Add("Expected restoration only for exact original desktop bounds.");
            }
        }

        return [.. failures.Distinct(StringComparer.Ordinal)];
    }

    private static RedactedBindingOutcome[] BindingOutcomes(ImmutableArray<MonitorBinding> bindings,
        DisplaySnapshot snapshot)
    {
        var results = new WindowsMonitorBindingResolver().ResolveSaved(bindings, snapshot);
        return results.Select((result, index) => new RedactedBindingOutcome(index + 1, bindings[index].Bounds,
            result.Status.ToString(), result.UnavailableReason?.ToString(), result.Candidates.Length)).ToArray();
    }

    private async Task WriteStageRecordAsync(MonitorSequenceStage stage, CapturedDisplayStage? captured,
        ImmutableArray<MonitorBinding>? bindings, string[] failures, CancellationToken token,
        string noObservation = "Unstable")
    {
        Directory.CreateDirectory(outputDirectory);
        RedactedBindingOutcome[] outcomes = [];
        if (captured is not null && bindings is { } originals)
        {
            try
            {
                outcomes = BindingOutcomes(originals, captured.Snapshot);
            }
            catch (ArgumentException)
            {
                outcomes = [];
            }
        }

        var record = new MonitorStageRecord(StageName(stage), ExpectedTopology(stage),
            captured is null ? noObservation : ObservedTopology(captured), failures.Length == 0,
            captured?.Snapshot.Revision, nameof(CoordinateSpace.WindowsPhysicalPixels),
            captured?.Displays ?? [], outcomes, failures);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, StageFileName(stage)),
            JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }), token);
    }

    private static string StageName(MonitorSequenceStage stage) => stage switch
    {
        MonitorSequenceStage.Extend => "Extend",
        MonitorSequenceStage.Duplicate => "Duplicate",
        _ => "ExtendRestored"
    };

    private static string StageFileName(MonitorSequenceStage stage) => stage switch
    {
        MonitorSequenceStage.Extend => "extend.json",
        MonitorSequenceStage.Duplicate => "duplicate.json",
        _ => "extend-restored.json"
    };

    private static string ExpectedTopology(MonitorSequenceStage stage) => stage switch
    {
        MonitorSequenceStage.Duplicate => "OneSurfaceWithTwoRoutes",
        _ => "TwoIndependentViews"
    };

    private static string ObservedTopology(CapturedDisplayStage captured)
    {
        if (captured.Displays.Length == 2 &&
            captured.Displays.All(display => display.RouteCount == 1))
            return "TwoIndependentViews";
        if (captured.Displays.Length == 1 && captured.Displays[0].RouteCount == 2)
            return "OneSurfaceWithTwoRoutes";
        return captured.Displays.Length == 1 ? "OneSurface" : "Other";
    }
}
