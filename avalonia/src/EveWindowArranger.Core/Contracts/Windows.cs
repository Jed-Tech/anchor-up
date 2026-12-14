using System.Collections.Immutable;

namespace EveWindowArranger.Core.Contracts;

public sealed record WindowIdentity
{
    public WindowIdentity(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        Token = token;
    }

    public string Token { get; }
}

[Flags]
public enum WindowState { Normal = 0, Minimized = 1, Maximized = 2, Foreground = 4 }
[Flags]
public enum WindowCapabilities { None = 0, Observe = 1, Restore = 2, Move = 4, Activate = 8 }

public enum WindowReadiness { Ready, Busy, Unavailable }

public sealed record WindowDescriptor(
    WindowIdentity Identity, DateTimeOffset ProcessStarted, DesktopRect? VisibleBounds,
    WindowState State, WindowCapabilities Capabilities, WindowReadiness Readiness);

public sealed record WindowObservation(WindowDescriptor Window, long SnapshotRevision);
public enum ConstraintState { Known, Unknown, Unsupported, MoveOnly }
public enum EvidenceKind { Simulated, Native }
public enum ConstraintEvidenceSource { Simulated, Measured, InstallationObservation, Unavailable }

public readonly record struct DesktopExtent
{
    public DesktopExtent(double width, double height, CoordinateSpace space)
    {
        _ = new DesktopRect(0, 0, width, height, space);
        if (width <= 0 || height <= 0)
            throw new ArgumentException("A minimum extent must have positive dimensions.");

        (Width, Height, Space) = (width, height, space);
    }

    public double Width { get; }
    public double Height { get; }
    public CoordinateSpace Space { get; }
}

public sealed record WindowConstraints
{
    public WindowConstraints(ConstraintState state, DesktopExtent? minimum, DisplayId display,
        CoordinateSpace space, long revision, ConstraintEvidenceSource source, string reason)
    {
        ArgumentNullException.ThrowIfNull(display);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(revision);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (!Enum.IsDefined(state) || !Enum.IsDefined(source) || !Enum.IsDefined(space) ||
            (state == ConstraintState.Known) != minimum.HasValue ||
            (minimum is { } extent && extent.Space != space))
            throw new ArgumentException("Constraint state, minimum, and coordinate context disagree.");

        (State, Minimum, Display, Space, Revision, Source, Reason) =
            (state, minimum, display, space, revision, source, reason);
    }

    public ConstraintState State { get; }
    public DesktopExtent? Minimum { get; }
    public DisplayId Display { get; }
    public CoordinateSpace Space { get; }
    public long Revision { get; }
    public ConstraintEvidenceSource Source { get; }
    public string Reason { get; }
}

public enum OperationStatus { Succeeded, Unavailable, Stale, Failed, Cancelled, Released }
public sealed record OperationResult<T>(OperationStatus Status, EvidenceKind Evidence, T? Value, string? Reason = null);
public sealed record WindowOperationContext(DisplaySnapshot Snapshot, DisplayId Display)
{
    public CoordinateSpace Space => Snapshot.RequireDisplay(Display).Space;
    public long SnapshotRevision => Snapshot.Revision;
}
public enum WindowEventKind { Appeared, Closed, ManuallyAdjusted }
public sealed record WindowEvent(WindowIdentity Identity, WindowEventKind Kind);

public interface IWindowBackend
{
    Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken cancellationToken);
    Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity, WindowOperationContext context, CancellationToken cancellationToken);
    Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity, WindowOperationContext context, CancellationToken cancellationToken);
    Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity, WindowOperationContext context, CancellationToken cancellationToken);
    Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity, WindowOperationContext context, ResolvedTarget target, CancellationToken cancellationToken);
    Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity, WindowOperationContext context, CancellationToken cancellationToken);
    IDisposable Subscribe(Action<WindowEvent> onEvent);
}

/// <summary>Moves only if the visible source frame still matches the last observation.</summary>
public interface IMoveOnlyWindowBackend : IWindowBackend
{
    Task<OperationResult<WindowObservation>> MoveUnchangedAsync(WindowIdentity identity, WindowOperationContext context, ResolvedTarget target,
        DesktopRect expectedSource, CancellationToken cancellationToken);
}

public enum WindowBand { Normal, Topmost }
public sealed record StackEntry(WindowIdentity Identity, WindowBand Band);
public sealed record StackObservation(ImmutableArray<StackEntry> BottomToTop, WindowIdentity? Foreground);

public interface IBatchWindowBackend
{
    Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(DisplaySnapshot capture,
        WindowIdentity identity, ResolvedTarget target, CancellationToken cancellationToken);
    Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture, WindowIdentity identity,
        ResolvedTarget destination, DesktopRect expectedSource, CancellationToken cancellationToken);
    Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
        ImmutableArray<StackEntry> bottomToTop, CancellationToken cancellationToken);
    Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
        ImmutableArray<WindowIdentity> identities, CancellationToken cancellationToken);
}
