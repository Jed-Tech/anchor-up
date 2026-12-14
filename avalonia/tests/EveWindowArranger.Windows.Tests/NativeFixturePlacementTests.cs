using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Windows.Displays;
using EveWindowArranger.Windows.WindowControl;
using Xunit;

namespace EveWindowArranger.Windows.Tests;

public sealed class NativeFixturePlacementTests
{
    [Fact]
    public async Task ObservesOwnedFixtureMovementCancellationAndFocus()
    {
        var interpreter = Environment.GetEnvironmentVariable("EVE_NATIVE_FIXTURE_INTERPRETER");
        var script = Environment.GetEnvironmentVariable("EVE_NATIVE_FIXTURE_SCRIPT");
        var controllerScript = Environment.GetEnvironmentVariable("EVE_NATIVE_FIXTURE_CONTROLLER");
        Assert.SkipUnless(OperatingSystem.IsWindows() && interpreter is not null && script is not null &&
            controllerScript is not null,
            "Use Test.ps1 -Suite NativeFixtures to reserve the desktop and start the synthetic fixtures.");
        var root = Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT")!;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var seconds = int.Parse(Environment.GetEnvironmentVariable("EVE_NATIVE_FIXTURE_FOREGROUND_WAIT")!,
            CultureInfo.InvariantCulture);
        var foregroundWait = TimeSpan.FromSeconds(seconds);
        var adaptive = Environment.GetEnvironmentVariable("EVE_NATIVE_FIXTURE_SCENARIO") == "NativeAdaptiveFixtures";
        var minimumIdle = int.Parse(Environment.GetEnvironmentVariable("EVE_NATIVE_FIXTURE_IDLE_SECONDS") ?? "0",
            CultureInfo.InvariantCulture);
        timeout.CancelAfter(TimeSpan.FromSeconds(35) + foregroundWait);
        var token = timeout.Token;
        var runId = Guid.NewGuid();
        var children = new List<Process>();
        var evidence = new Dictionary<string, object?>
        {
            ["RunId"] = runId,
            ["Windows"] = Environment.OSVersion.VersionString,
        };

        try
        {
            void RequireIdleDesktop()
            {
                if (minimumIdle == 0)
                    return;
                var reason = FixtureDesktopReadiness.GetBlockReason(minimumIdle);
                if (reason is not null)
                {
                    evidence["DesktopBlock"] = reason;
                    Assert.Skip(reason);
                }
            }
            RequireIdleDesktop();
            var source = WindowsDisplaySource.CreateNative();
            var snapshot = await source.GetSnapshotAsync(token);
            evidence["DisplayRevision"] = snapshot.Revision;
            evidence["Displays"] = snapshot.Displays.Select(display => new
            {
                display.Id, display.Bounds, display.WorkArea, display.ActivePixels, display.UiScale,
                HasDevicePath = display.Identity.DevicePath is not null
            }).ToArray();
            var display = snapshot.Displays.FirstOrDefault(candidate => candidate.Identity.DevicePath is not null &&
                candidate.WorkArea.Width >= 1240 && candidate.WorkArea.Height >= 880 &&
                (!adaptive || candidate.WorkArea.Width < 2400));
            Assert.SkipUnless(display is not null,
                adaptive ? "No unambiguous work area with a width from 1240 to 2399 and height of at least 880 was observed."
                    : "No unambiguous native display surface with a usable 1240 × 880 work area was observed.");

            var launches = new FixtureLaunch[2];
            for (var i = 0; i < launches.Length; i++)
                launches[i] = await StartFixtureAsync(interpreter!, script!, root, i + 1, children, token);
            using var api = RunScopedFixtureApi.AttachWindowsFixtures(runId, interpreter!, launches);
            using var backend = new FixtureWindowBackend(api, runId, api.Keys, Path.GetFileName(interpreter!),
                "AutoHotkeyGUI", interpreter);
            using var observer = api.CreateObserver();
            try
            {
                async Task GrantForegroundAsync()
                {
                    var response = await RequestForegroundAsync(interpreter!, controllerScript!, root, children,
                        foregroundWait, token);
                    evidence["ForegroundController"] = new { response.ProcessId, response.Status };
                    Assert.SkipUnless(response.Status == "Granted",
                        $"Owned foreground controller did not grant activation ({response.Status}). See fixture evidence.");
                    RequireIdleDesktop();
                }

                if (adaptive)
                {
                    await VerifyAdaptiveAsync(source, snapshot, display!, backend, api, observer, GrantForegroundAsync,
                        evidence, token);
                    return;
                }

                var keys = api.Keys.OrderBy(key => key.ProcessStarted).ToArray();
                var discovered = await backend.DiscoverAsync(token);
                Assert.Equal(EvidenceKind.Native, discovered.Evidence);
                Assert.True(keys.Select(key => key.Token).ToHashSet().SetEquals(
                    discovered.Value.Select(window => window.Identity)));
                var work = display!.WorkArea;
                var minimum = new WindowConstraints(ConstraintState.Known, new(1200, 850, work.Space), display.Id,
                    work.Space, snapshot.Revision, ConstraintEvidenceSource.Simulated, "Explicit synthetic fixture extent.");
                var targets = keys.Select((_, i) => new ResolvedTarget($"fixture-{i + 1}", display.Id,
                    new(work.X + 10 + i * 20, work.Y + 10 + i * 10, 1200, 850, work.Space), minimum, true,
                    new("fixture-display", i))).ToArray();
                evidence["Targets"] = targets.Select((target, index) => new { Target = keys[index], target.Bounds }).ToArray();
                evidence["Before"] = observer.Capture();
                for (var i = 0; i < keys.Length; i++)
                {
                    var move = await backend.MoveAsync(keys[i].Token, new(snapshot, display.Id), targets[i], token);
                    Assert.True(move.Status == OperationStatus.Succeeded, move.Reason);
                    var key = keys[i];
                    var target = targets[i];
                    evidence[$"Moved{i + 1}"] = await ObserveAsync(observer,
                        frame => Near(frame.Windows.Single(window => window.Target == key).VisibleBounds, target.Bounds), token);
                }

                var beforeCancel = observer.Capture();
                evidence["BeforeCancel"] = beforeCancel;
                var cancelled = await CancelPendingAsync(source, backend, snapshot, minimum, targets.Reverse().ToImmutableArray(), token);
                evidence["Cancellation"] = cancelled;
                Assert.Equal(BatchStatus.Cancelled, cancelled.Status);
                Assert.Equal(keys.Length, cancelled.Counts.Cancelled);
                Assert.Equal(1, cancelled.Windows.Single(window => window.Identity == keys[0].Token).Attempts);
                Assert.Equal(0, cancelled.Windows.Single(window => window.Identity == keys[1].Token).Attempts);
                // Windows may finish the first request after cancellation. The second fixture must stay put.
                var afterCancel = await ObserveAsync(observer,
                    frame => Near(frame.Windows.Single(window => window.Target == keys[0]).VisibleBounds, targets[1].Bounds), token);
                evidence["AfterCancel"] = afterCancel;
                Assert.Equal(beforeCancel.Windows.Single(window => window.Target == keys[1]).VisibleBounds,
                    afterCancel.Windows.Single(window => window.Target == keys[1]).VisibleBounds);

                await GrantForegroundAsync();

                var context = new WindowOperationContext(snapshot, display.Id);
                for (var i = 0; i < keys.Length; i++)
                {
                    var key = keys[i];
                    var activation = await backend.ActivateAsync(key.Token, context, token);
                    var attempts = new List<OperationResult<WindowObservation>> { activation };
                    for (var retry = 0; retry < 3 && activation.Status == OperationStatus.Failed; retry++)
                    {
                        await Task.Delay(350, token);
                        activation = await backend.ActivateAsync(key.Token, context, token);
                        attempts.Add(activation);
                    }
                    evidence[$"Activation{i + 1}"] = attempts;
                    var sample = observer.Capture();
                    evidence[$"Stack{i + 1}"] = sample;
                    Assert.SkipWhen(activation.Reason == "Activation request was denied." &&
                        sample.Windows.Single(window => window.Target == key).Foreground != true,
                        "Windows did not grant foreground activation to this controller invocation. See fixture evidence.");
                    Assert.True(activation.Status == OperationStatus.Succeeded, activation.Reason);
                    var active = sample.Windows.Single(window => window.Target == key);
                    Assert.True(active.Foreground);
                    Assert.NotNull(active.StackPosition);
                    Assert.All(sample.Windows.Where(window => window.Target != key),
                        window => Assert.True(window.StackPosition > active.StackPosition));
                }
                await ObserveAsync(observer, _ =>
                    observer.ReadEvents().Count(change => change.Kind == FixtureDesktopEventKind.Foreground) >= 2, token);
                var activationOrder = observer.ReadEvents().Where(change => change.Kind == FixtureDesktopEventKind.Foreground)
                    .Select(change => change.Target).Distinct().ToArray();
                evidence["ActivationOrder"] = activationOrder;
                Assert.Equal(keys, activationOrder);
            }
            finally
            {
                // Verify destruction against the owned process even when foreground was unavailable.
                var last = launches[^1].Process;
                var key = api.Keys.Single(window => window.ProcessId == last.Id);
                await StopAsync(last);
                evidence["AfterDestruction"] = await ObserveAsync(observer,
                    frame => frame.Windows.Any(window => window.Target == key && !window.Present), token);
                evidence["Events"] = observer.ReadEvents();
            }
        }
        finally
        {
            var cleanupErrors = new List<Exception>();
            foreach (var child in children)
            {
                try { await StopAsync(child); }
                catch (Exception error) { cleanupErrors.Add(error); }
                finally { child.Dispose(); }
            }
            evidence["CleanupErrors"] = cleanupErrors.Select(error => error.Message).ToArray();
            var options = new JsonSerializerOptions { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
            File.WriteAllText(Path.Combine(root, "native-fixture.json"), JsonSerializer.Serialize(evidence, options));
            Assert.Empty(cleanupErrors);
        }
    }

    private static async Task VerifyAdaptiveAsync(IDisplaySource source, DisplaySnapshot snapshot, DisplayDescriptor display,
        FixtureWindowBackend backend, RunScopedFixtureApi api, FixtureMeasurementObserver observer,
        Func<Task> grantForeground, Dictionary<string, object?> evidence, CancellationToken token)
    {
        const double fixtureWidth = 1200;
        const double fixtureHeight = 850;
        const string bindingId = "fixture-display";
        var work = display.WorkArea;
        var requirement = new WindowConstraints(ConstraintState.Known, new(fixtureWidth, fixtureHeight, work.Space),
            display.Id, work.Space, snapshot.Revision, ConstraintEvidenceSource.Measured,
            "Conservative achievable visible size recorded for these synthetic fixtures.");
        var selected = new MonitorMatchResult(bindingId, MonitorMatchStatus.Resolved, [display.Id]);
        var missing = new MonitorMatchResult(bindingId, MonitorMatchStatus.Missing, []);
        var positions = ImmutableArray.Create(
            new LayoutPosition("left", bindingId, new(0, 0, 0.5, 1)),
            new LayoutPosition("right", bindingId, new(0.5, 0, 0.5, 1)));
        LayoutRequest Request(OverlapPolicy policy, MonitorMatchResult binding,
            ImmutableArray<WindowConstraints> sizing) => new(
                new LayoutDefinition("fixture-halves", ImmutableDictionary<string, double>.Empty, positions,
                    OverflowPolicy.ReportCapacity, policy), snapshot, [binding], sizing);

        var resolver = new AdaptiveLayoutResolver();
        using var engine = new ArrangementEngine(source, backend, resolver);
        var blockedCases = new[]
        {
            (Name: "DisallowedOverlap", Input: Request(OverlapPolicy.Disallow, selected, [requirement]),
                Status: LayoutStatus.Invalid, Finding: FitFindingKind.Overlap),
            (Name: "UnknownSize", Input: Request(OverlapPolicy.Allow, selected, []),
                Status: LayoutStatus.NeedsInformation, Finding: FitFindingKind.UnknownConstraint),
            (Name: "MissingBinding", Input: Request(OverlapPolicy.Allow, missing, [requirement]),
                Status: LayoutStatus.NeedsInformation, Finding: FitFindingKind.MissingMonitor)
        };
        var baseline = observer.Capture();
        Assert.All(baseline.Windows, fixture => Assert.NotNull(fixture.VisibleBounds));
        foreach (var blocked in blockedCases)
        {
            var preview = resolver.Resolve(blocked.Input);
            Assert.Equal(blocked.Status, preview.Status);
            Assert.Contains(preview.Findings, finding => finding.Kind == blocked.Finding);
            var expectedNoEffectAfter = observer.Capture();
            var result = await engine.StartAsync(new(ArrangeMode.All, blocked.Input.ExplicitIntent()), token);
            var unchanged = observer.Capture();
            var events = observer.ReadEvents().Where(change => change.Sequence > expectedNoEffectAfter.Sequence).ToArray();
            evidence[blocked.Name] = new { Before = expectedNoEffectAfter, After = unchanged, Events = events, Preview = preview, Outcome = result };
            Assert.Equal(BatchStatus.Failed, result.Status);
            Assert.Empty(result.Windows);
            Assert.Empty(engine.ReadState().Assignments);
            Assert.Equal(baseline.Windows.Select(window => window.VisibleBounds).ToArray(),
                unchanged.Windows.Select(window => window.VisibleBounds).ToArray());
            Assert.DoesNotContain(events, change => change.Kind is FixtureDesktopEventKind.LocationChanged or
                FixtureDesktopEventKind.Foreground);
        }

        // The anchored half targets are calculated from the observed work area and the independent fixture bound.
        var expected = new[]
        {
            new DesktopRect(work.X, work.Y, fixtureWidth, work.Height, work.Space),
            new DesktopRect(work.X + work.Width - fixtureWidth, work.Y, fixtureWidth, work.Height, work.Space)
        };
        var allowed = Request(OverlapPolicy.Allow, selected, [requirement]);
        var resolution = resolver.Resolve(allowed);
        evidence["ExpectedFrames"] = expected;
        evidence["AllowedPreview"] = resolution;
        Assert.Equal(LayoutStatus.Ready, resolution.Status);
        Assert.Equal(expected, resolution.Targets.Select(target => target.Bounds).ToArray());
        Assert.Equal(2, resolution.Findings.Count(finding => finding.Kind == FitFindingKind.Overlap));

        await grantForeground();
        var placement = await engine.StartAsync(new(ArrangeMode.All, allowed.ExplicitIntent()), token);
        var keys = api.Keys.OrderBy(key => key.ProcessStarted).ToArray();
        var observed = observer.Capture();
        evidence["Placement"] = placement;
        evidence["ObservedFrames"] = observed;
        var actual = keys.Select(key => observed.Windows.Single(window => window.Target == key)).ToArray();
        for (var index = 0; index < actual.Length; index++)
        {
            Assert.True(Near(actual[index].VisibleBounds, expected[index]), $"Fixture {index + 1} missed its adaptive target.");
            Assert.True(work.Contains(actual[index].VisibleBounds!.Value));
        }
        var first = actual[0].VisibleBounds!.Value;
        var second = actual[1].VisibleBounds!.Value;
        var overlap = Math.Min(first.X + first.Width, second.X + second.Width) - Math.Max(first.X, second.X);
        evidence["MeasuredOverlapPixels"] = overlap;
        Assert.True(overlap > 0);
        Assert.SkipWhen(placement.Windows.Any(window => window.Reason == "Activation request was denied."),
            "Windows did not grant all foreground transitions in the adaptive fixture batch. See fixture evidence.");
        Assert.Equal(BatchStatus.Completed, placement.Status);
        Assert.Equal(2, placement.Counts.Completed);
        Assert.True(actual[1].Foreground);
        Assert.NotNull(actual[0].StackPosition);
        Assert.NotNull(actual[1].StackPosition);
        Assert.True(actual[1].StackPosition < actual[0].StackPosition);
    }

    private static async Task<(int ProcessId, string Status)> RequestForegroundAsync(string interpreter, string script,
        string root, List<Process> children, TimeSpan wait, CancellationToken token)
    {
        var responseFile = Path.Combine(root, "foreground-grant.txt");
        var start = new ProcessStartInfo(interpreter) { UseShellExecute = false };
        foreach (var argument in new[] { "/ErrorStdOut", script, Environment.ProcessId.ToString(CultureInfo.InvariantCulture),
                     responseFile })
            start.ArgumentList.Add(argument);
        var controller = Process.Start(start) ?? throw new InvalidOperationException("Foreground controller did not start.");
        children.Add(controller);
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < wait)
        {
            if (File.Exists(responseFile))
            {
                var response = await File.ReadAllTextAsync(responseFile, token);
                if (response is "Granted" or "Denied")
                    return (controller.Id, response);
            }
            if (controller.HasExited)
                return (controller.Id, "Controller closed before granting activation");
            await Task.Delay(50, token);
        }
        return (controller.Id, "No operator confirmation before the timeout");
    }

    private static async Task<FixtureLaunch> StartFixtureAsync(string interpreter, string script, string root, int number,
        List<Process> children, CancellationToken token)
    {
        var ready = Path.Combine(root, $"fixture-{number}.txt");
        var start = new ProcessStartInfo(interpreter) { UseShellExecute = false };
        foreach (var argument in new[] { "/ErrorStdOut", script, ready, number.ToString(CultureInfo.InvariantCulture) })
            start.ArgumentList.Add(argument);
        var process = Process.Start(start) ?? throw new InvalidOperationException("Fixture process did not start.");
        children.Add(process);
        for (var i = 0; i < 140 && !process.HasExited; i++)
        {
            if (File.Exists(ready) &&
                long.TryParse(await File.ReadAllTextAsync(ready, token), out var handle) && handle > 0)
                return new(process, number, (nint)handle);
            await Task.Delay(50, token);
        }
        throw new InvalidOperationException($"Fixture {number} did not publish its window handshake.");
    }

    private static async Task<BatchOutcome> CancelPendingAsync(IDisplaySource source, IWindowBackend backend,
        DisplaySnapshot snapshot, WindowConstraints minimum, ImmutableArray<ResolvedTarget> targets, CancellationToken token)
    {
        const string bindingId = "fixture-display";
        var definition = new LayoutDefinition("fixture-cancel", ImmutableDictionary<string, double>.Empty,
            [.. targets.Select(target => new LayoutPosition(target.PositionId, bindingId, new NormalizedRect(0, 0, 1, 1)))],
            OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
        var request = new LayoutRequest(definition, snapshot,
            [new MonitorMatchResult(bindingId, MonitorMatchStatus.Resolved, [minimum.Display])], [minimum]);
        var batchId = Guid.Empty;
        Task<OperationResult<Guid>>? cancel = null;
        var intercepted = new CancelAfterMove(backend);
        using var engine = new ArrangementEngine(source, intercepted, new FixedTargets(targets));
        intercepted.OnAcceptedMove = () => cancel ??= engine.CancelAsync(batchId, token);
        using var subscription = engine.Subscribe(progress => batchId = progress.BatchId, _ => { });
        var result = await engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), token);
        Assert.NotNull(cancel);
        Assert.Equal(OperationStatus.Succeeded, (await cancel).Status);
        return result;
    }

    private static async Task<FixtureMeasurementFrame> ObserveAsync(FixtureMeasurementObserver observer,
        Func<FixtureMeasurementFrame, bool> condition, CancellationToken token)
    {
        for (var i = 0; i < 80; i++)
        {
            var frame = observer.Capture();
            if (condition(frame))
                return frame;
            await Task.Delay(50, token);
        }
        throw new InvalidOperationException("The independent fixture observer did not see the expected state.");
    }

    private static bool Near(DesktopRect? actual, DesktopRect expected) => actual is { } rect &&
        rect.Space == expected.Space && Math.Abs(rect.X - expected.X) <= 2 && Math.Abs(rect.Y - expected.Y) <= 2 &&
        Math.Abs(rect.X + rect.Width - expected.X - expected.Width) <= 2 &&
        Math.Abs(rect.Y + rect.Height - expected.Y - expected.Height) <= 2;

    private static async Task StopAsync(Process process)
    {
        if (!process.HasExited)
            process.Kill();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        await process.WaitForExitAsync(timeout.Token);
    }

    private sealed class CancelAfterMove(IWindowBackend backend) : IWindowBackend
    {
        internal Action? OnAcceptedMove { get; set; }

        public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken token) =>
            backend.DiscoverAsync(token);
        public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.ObserveAsync(id, context, token);
        public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.GetConstraintsAsync(id, context, token);
        public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.RestoreAsync(id, context, token);
        public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.ActivateAsync(id, context, token);
        public IDisposable Subscribe(Action<WindowEvent> onEvent) => backend.Subscribe(onEvent);

        public async Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity id, WindowOperationContext context, ResolvedTarget target,
            CancellationToken token)
        {
            var result = await backend.MoveAsync(id, context, target, token);
            if (result.Status == OperationStatus.Succeeded)
                OnAcceptedMove?.Invoke();
            return result;
        }
    }

    private sealed class FixedTargets(ImmutableArray<ResolvedTarget> targets) : ILayoutResolver
    {
        public LayoutResolution Resolve(LayoutRequest request) => new(LayoutStatus.Ready, request.Displays.Revision,
            [.. targets.Select((target, index) => new ResolvedTarget(target.PositionId, target.Display, target.Bounds,
                target.Constraints, target.PermitsOverlap, request.SlotFor(request.Definition.Positions[index])))], []);
    }
}
