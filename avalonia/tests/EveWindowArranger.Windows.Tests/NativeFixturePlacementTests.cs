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
            // Only the adaptive scenario requires overlap.
            var display = snapshot.Displays.FirstOrDefault(candidate => candidate.Identity.DevicePath is not null &&
                candidate.IsAvailable && candidate.WorkArea.Width >= 1240 && (!adaptive || candidate.WorkArea.Width < 2400) &&
                candidate.WorkArea.Height >= 880 &&
                snapshot.Displays.Count(other => other.Bounds == candidate.Bounds) == 1);
            Assert.SkipUnless(display is not null,
                adaptive ? "No unambiguous work area 1240 to 2399 pixels wide and at least 880 pixels high."
                    : "No unambiguous work area of at least 1240 by 880 pixels.");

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

                var keys = api.Keys.OrderBy(key => key.ProcessStarted).ToArray();
                var discovered = await backend.DiscoverAsync(token);
                Assert.Equal(EvidenceKind.Native, discovered.Evidence);
                Assert.True(keys.Select(key => key.Token).ToHashSet().SetEquals(
                    discovered.Value.Select(window => window.Identity)));

                // One production path: saved monitor intent through the saved-bounds resolver
                // into the engine. The halves preset takes its width from the saved intent
                // (the height axis is fixed, so only the 1200 width is exercised here).
                var resolver = new WindowsMonitorBindingResolver();
                var binding = new MonitorBinding("fixture-display", display!.Bounds);
                ImmutableArray<MonitorSettings> saved =
                    [new(binding, true, MonitorPreset.HalvesLeftRight, 1200, 850, 4)];
                evidence["Saved"] = saved;
                var work = display.WorkArea;
                var expected = new[]
                {
                    new DesktopRect(work.X, work.Y, 1200, work.Height, work.Space),
                    new DesktopRect(work.X + work.Width - 1200, work.Y, 1200, work.Height, work.Space)
                };
                evidence["ExpectedFrames"] = expected;
                var preview = LayoutProjection.Resolve(MonitorSelection.Select(snapshot, saved,
                    resolver.ResolveSaved(saved.Select(setting => setting.Binding).ToImmutableArray(), snapshot)));
                evidence["Preview"] = preview;
                Assert.Equal(LayoutStatus.Ready, preview.Status);
                Assert.Equal(expected, preview.Targets.Select(target => target.Bounds).ToArray());
                // Unknown minima stay valid: projection synthesizes unknown constraints and
                // placement proceeds without any measured fixture minimum.
                Assert.All(preview.Targets, target =>
                {
                    Assert.Equal(ConstraintState.Unknown, target.Constraints.State);
                    Assert.Null(target.Constraints.Minimum);
                    Assert.Equal(SizingPolicy.Resizable, target.Policy);
                    Assert.True(target.PermitsOverlap);
                });

                var baseline = observer.Capture();
                evidence["Before"] = baseline;
                Assert.All(baseline.Windows, fixture => Assert.NotNull(fixture.VisibleBounds));

                async Task VerifyBlockedAsync(string name, ImmutableArray<MonitorSettings> caseSaved,
                    SelectionStatus expectedSelection, LayoutStatus expectedLayout, FitFindingKind expectedKind)
                {
                    var caseSelection = MonitorSelection.Select(snapshot, caseSaved,
                        resolver.ResolveSaved(caseSaved.Select(setting => setting.Binding).ToImmutableArray(), snapshot));
                    Assert.Equal(expectedSelection, caseSelection.Status);
                    var casePreview = LayoutProjection.Resolve(caseSelection);
                    Assert.Equal(expectedLayout, casePreview.Status);
                    Assert.Empty(casePreview.Targets);
                    Assert.Contains(casePreview.Findings, finding => finding.Kind == expectedKind);
                    using var blockedEngine = new ArrangementEngine(source, backend, resolver.ResolveSaved);
                    var beforeCase = observer.Capture();
                    var outcome = await blockedEngine.StartAsync(new(ArrangeMode.All, new MonitorIntent(caseSaved)), token);
                    var afterCase = observer.Capture();
                    var events = observer.ReadEvents()
                        .Where(change => change.Sequence > beforeCase.Sequence).ToArray();
                    evidence[name] = new
                    {
                        Before = beforeCase, After = afterCase, Events = events, Preview = casePreview, Outcome = outcome
                    };
                    Assert.Equal(BatchStatus.Failed, outcome.Status);
                    Assert.Empty(outcome.Windows);
                    Assert.Empty(blockedEngine.ReadState().Assignments);
                    Assert.Equal(beforeCase.Windows.Select(window => window.VisibleBounds).ToArray(),
                        afterCase.Windows.Select(window => window.VisibleBounds).ToArray());
                    Assert.DoesNotContain(events, change => change.Kind is FixtureDesktopEventKind.LocationChanged or
                        FixtureDesktopEventKind.Foreground);
                }

                var missingBounds = new DesktopRect(display.Bounds.X + display.Bounds.Width + 100000,
                    display.Bounds.Y, display.Bounds.Width, display.Bounds.Height, display.Bounds.Space);
                await VerifyBlockedAsync("MissingBinding",
                    [new(new MonitorBinding("missing-display", missingBounds), true,
                        MonitorPreset.HalvesLeftRight, 1200, 850, 4)],
                    SelectionStatus.NoneConnected, LayoutStatus.NeedsInformation, FitFindingKind.NoneConnected);
                await VerifyBlockedAsync("InvalidSize",
                    [new(binding, true, MonitorPreset.HalvesLeftRight, 0, 850, 4)],
                    SelectionStatus.Invalid, LayoutStatus.Invalid, FitFindingKind.CannotFit);

                await GrantForegroundAsync();

                // Cancellation: the engine calls the batch resize functions in assignment
                // order before awaiting them together, so cancelling the command token as
                // soon as the first resize is accepted must stop every later effect while
                // the already-accepted first request is allowed to finish.
                var beforeCancel = observer.Capture();
                evidence["BeforeCancel"] = beforeCancel;
                using var cancelSource = CancellationTokenSource.CreateLinkedTokenSource(token);
                var cancelWrapper = new ControlledFixtureBackend(backend);
                using var cancelEngine = new ArrangementEngine(source, cancelWrapper, resolver.ResolveSaved);
                cancelWrapper.OnFirstAcceptedResize = () => cancelSource.Cancel();
                var cancelled = await cancelEngine.StartAsync(new(ArrangeMode.All, new MonitorIntent(saved)),
                    cancelSource.Token);
                evidence["Cancellation"] = cancelled;
                Assert.Equal(BatchStatus.Cancelled, cancelled.Status);
                var firstCancelled = cancelled.Windows.Single(window => window.Identity == keys[0].Token);
                var secondCancelled = cancelled.Windows.Single(window => window.Identity == keys[1].Token);
                Assert.True(firstCancelled.Attempts >= 1, firstCancelled.Reason);
                Assert.Equal(0, secondCancelled.Attempts);
                Assert.Equal(OperationStatus.Cancelled, secondCancelled.Status);
                // Windows may finish the first request after cancellation. The second fixture must stay put.
                var afterCancel = await ObserveAsync(observer,
                    frame => Near(frame.Windows.Single(window => window.Target == keys[0]).VisibleBounds, expected[0]), token);
                evidence["AfterCancel"] = afterCancel;
                var cancelEvents = observer.ReadEvents()
                    .Where(change => change.Sequence > beforeCancel.Sequence).ToArray();
                evidence["CancelEvents"] = cancelEvents;
                Assert.Equal(beforeCancel.Windows.Single(window => window.Target == keys[1]).VisibleBounds,
                    afterCancel.Windows.Single(window => window.Target == keys[1]).VisibleBounds);
                Assert.DoesNotContain(cancelEvents, change => change.Target == keys[1] &&
                    change.Kind is FixtureDesktopEventKind.LocationChanged or FixtureDesktopEventKind.Foreground);

                // Manual release: injecting a manually-adjusted event after the first accepted
                // resize releases the second fixture before its own resize is dispatched.
                var beforeManual = observer.Capture();
                evidence["BeforeManualRelease"] = beforeManual;
                var manualWrapper = new ControlledFixtureBackend(backend);
                using var manualEngine = new ArrangementEngine(source, manualWrapper, resolver.ResolveSaved);
                manualWrapper.OnFirstAcceptedResize = () =>
                    manualWrapper.Raise(new WindowEvent(keys[1].Token, WindowEventKind.ManuallyAdjusted));
                var manual = await manualEngine.StartAsync(new(ArrangeMode.All, new MonitorIntent(saved)), token);
                evidence["ManualRelease"] = manual;
                var released = manual.Windows.Single(window => window.Identity == keys[1].Token);
                Assert.Equal(OperationStatus.Released, released.Status);
                Assert.Equal(0, released.Attempts);
                Assert.Equal(1, manual.Counts.Released);
                var afterManual = observer.Capture();
                evidence["AfterManualRelease"] = afterManual;
                var manualEvents = observer.ReadEvents()
                    .Where(change => change.Sequence > beforeManual.Sequence).ToArray();
                evidence["ManualReleaseEvents"] = manualEvents;
                Assert.Equal(beforeManual.Windows.Single(window => window.Target == keys[1]).VisibleBounds,
                    afterManual.Windows.Single(window => window.Target == keys[1]).VisibleBounds);
                Assert.DoesNotContain(manualEvents, change => change.Target == keys[1] &&
                    change.Kind is FixtureDesktopEventKind.LocationChanged or FixtureDesktopEventKind.Foreground);

                var beforePlacement = observer.Capture();
                using var engine = new ArrangementEngine(source, backend, resolver.ResolveSaved);
                var placement = await engine.StartAsync(new(ArrangeMode.All, new MonitorIntent(saved)), token);
                var observed = observer.Capture();
                evidence["Placement"] = placement;
                evidence["ObservedFrames"] = observed;
                var actual = keys.Select(key => observed.Windows.Single(window => window.Target == key)).ToArray();
                for (var index = 0; index < actual.Length; index++)
                {
                    Assert.True(Near(actual[index].VisibleBounds, expected[index]),
                        $"Fixture {index + 1} missed its halves target.");
                    Assert.True(work.Contains(actual[index].VisibleBounds!.Value));
                    var placed = placement.Windows.Single(window => window.Identity == keys[index].Token);
                    Assert.True(placed.Intended is { } intended && intended == expected[index], placed.Reason);
                    Assert.True(Near(placed.Observed, expected[index]), placed.Reason);
                }
                var first = actual[0].VisibleBounds!.Value;
                var second = actual[1].VisibleBounds!.Value;
                var overlap = Math.Min(first.X + first.Width, second.X + second.Width) - Math.Max(first.X, second.X);
                evidence["MeasuredOverlapPixels"] = overlap;
                Assert.InRange(Math.Abs(overlap - (2400 - work.Width)), 0, 4);
                if (adaptive)
                    Assert.True(overlap > 0);
                Assert.SkipWhen(placement.Windows.Any(window => window.Reason == "Activation request was denied."),
                    "Windows did not grant the final-client activation in the fixture batch. See fixture evidence.");
                Assert.Equal(EvidenceKind.Native, placement.Evidence);
                Assert.Equal(BatchStatus.Completed, placement.Status);
                Assert.Equal(2, placement.Counts.Completed);
                var final = await ObserveAsync(observer,
                    frame => frame.Windows.Single(window => window.Target == keys[1]).Foreground == true, token);
                evidence["FinalFrame"] = final;
                var finalFirst = final.Windows.Single(window => window.Target == keys[0]);
                var finalSecond = final.Windows.Single(window => window.Target == keys[1]);
                Assert.True(finalSecond.Foreground);
                Assert.NotNull(finalFirst.StackPosition);
                Assert.NotNull(finalSecond.StackPosition);
                Assert.True(finalSecond.StackPosition < finalFirst.StackPosition);
                var activationOrder = observer.ReadEvents()
                    .Where(change => change.Sequence > beforePlacement.Sequence &&
                        change.Kind == FixtureDesktopEventKind.Foreground)
                    .Select(change => change.Target).Distinct().ToArray();
                evidence["ActivationOrder"] = activationOrder;
                Assert.Equal(new[] { keys[1] }, activationOrder);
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
                var response = await ReadHandshakeAsync(responseFile, token);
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
                long.TryParse(await ReadHandshakeAsync(ready, token), out var handle) && handle > 0)
                return new(process, number, (nint)handle);
            await Task.Delay(50, token);
        }
        throw new InvalidOperationException($"Fixture {number} did not publish its window handshake.");
    }

    private static async Task<string?> ReadHandshakeAsync(string path, CancellationToken token)
    {
        try { return await File.ReadAllTextAsync(path, token); }
        catch (IOException error) when (error.HResult == unchecked((int)0x80070020))
        {
            // FileAppend creates the file before closing its writer. Retry on the next bounded poll.
            return null;
        }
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

    // Delegates every production effect to the fixture backend while letting the test
    // react to the first accepted batch resize and inject window events synchronously,
    // before the engine dispatches the next resize.
    private sealed class ControlledFixtureBackend(FixtureWindowBackend backend) : IWindowBackend, IBatchWindowBackend
    {
        private readonly object _gate = new();
        private readonly List<Action<WindowEvent>> _handlers = [];
        private bool _forwarding;
        private int _acceptedResizes;

        internal Action? OnFirstAcceptedResize { get; set; }

        public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken token) =>
            backend.DiscoverAsync(token);
        public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.ObserveAsync(id, context, token);
        public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.GetConstraintsAsync(id, context, token);
        public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.RestoreAsync(id, context, token);
        public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity id, WindowOperationContext context, ResolvedTarget target,
            CancellationToken token) => backend.MoveAsync(id, context, target, token);
        public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity id, WindowOperationContext context,
            CancellationToken token) => backend.ActivateAsync(id, context, token);

        public async Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(DisplaySnapshot capture,
            WindowIdentity id, ResolvedTarget target, CancellationToken token)
        {
            var result = await backend.ResizeWithoutActivationOrReorderAsync(capture, id, target, token);
            if (result.Status == OperationStatus.Succeeded &&
                Interlocked.Increment(ref _acceptedResizes) == 1)
                OnFirstAcceptedResize?.Invoke();
            return result;
        }

        public Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture, WindowIdentity id,
            ResolvedTarget destination, DesktopRect expectedSource, CancellationToken token) =>
            backend.CorrectPositionAsync(capture, id, destination, expectedSource, token);
        public Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
            ImmutableArray<StackEntry> bottomToTop, CancellationToken token) =>
            backend.RestackWithinBandsAsync(capture, bottomToTop, token);
        public Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
            ImmutableArray<WindowIdentity> identities, CancellationToken token) =>
            backend.ObserveStackAsync(capture, identities, token);

        public IDisposable Subscribe(Action<WindowEvent> onEvent)
        {
            lock (_gate)
            {
                _handlers.Add(onEvent);
                if (!_forwarding)
                {
                    _forwarding = true;
                    _ = backend.Subscribe(Raise);
                }
            }
            return new Subscription(() =>
            {
                lock (_gate)
                    _handlers.Remove(onEvent);
            });
        }

        internal void Raise(WindowEvent change)
        {
            Action<WindowEvent>[] handlers;
            lock (_gate)
                handlers = [.. _handlers];
            foreach (var handler in handlers)
                handler(change);
        }

        private sealed class Subscription(Action remove) : IDisposable
        {
            private Action? _remove = remove;
            public void Dispose() => Interlocked.Exchange(ref _remove, null)?.Invoke();
        }
    }
}
