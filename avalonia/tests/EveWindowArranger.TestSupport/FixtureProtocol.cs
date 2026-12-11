using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.TestSupport;

// A controller must start and identify a separate fixture process before any native test effect.
public sealed record FixtureIdentity(Guid RunId, int ProcessId, DateTimeOffset ProcessStarted, WindowIdentity Window);
public sealed record FixtureExpectation(FixtureIdentity Target, DesktopRect? Bounds, bool? Foreground, int? StackPosition);
public sealed record FixtureMeasurement(FixtureIdentity Target, DesktopRect? VisibleBounds, bool? Foreground,
    int? StackPosition, long Sequence, DateTimeOffset ObservedAt);
public sealed record FixtureEvidence(FixtureExpectation Expected, FixtureMeasurement? Observed, string? SkipReason);
