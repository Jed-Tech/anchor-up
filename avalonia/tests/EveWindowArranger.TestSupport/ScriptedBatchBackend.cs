using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.TestSupport;

public sealed class ScriptedBatchBackend(DisplaySnapshot snapshot, WindowDescriptor client, DesktopRect settled,
    StackObservation initial, StackObservation final) : IBatchWindowBackend
{
    private WindowDescriptor _current = client;
    public int Effects { get; private set; }

    public Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(DisplaySnapshot capture,
        WindowIdentity identity, ResolvedTarget target, CancellationToken cancellationToken) =>
        Apply(capture, identity, target, null, cancellationToken);

    public Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture, WindowIdentity identity,
        ResolvedTarget destination, DesktopRect expectedSource, CancellationToken cancellationToken) =>
        Apply(capture, identity, destination, expectedSource, cancellationToken);

    private Task<OperationResult<WindowObservation>> Apply(DisplaySnapshot capture, WindowIdentity identity,
        ResolvedTarget target, DesktopRect? source, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!ReferenceEquals(capture, snapshot) || identity != _current.Identity || target.Policy != SizingPolicy.Resizable ||
            !target.Fits(capture) || source is { } expected && (expected != _current.VisibleBounds ||
            expected.Width != target.Bounds.Width || expected.Height != target.Bounds.Height || expected.Space != target.Bounds.Space))
            return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Stale, EvidenceKind.Simulated,
                null, "Mismatched capture, client, target or source frame."));

        Effects++;
        _current = _current with { VisibleBounds = source is null ? settled : target.Bounds };
        return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Succeeded, EvidenceKind.Simulated,
            new(_current, capture.Revision)));
    }

    public Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
        ImmutableArray<StackEntry> bottomToTop, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!ReferenceEquals(capture, snapshot) || bottomToTop.IsDefaultOrEmpty ||
            !bottomToTop.ToHashSet().SetEquals(initial.BottomToTop) ||
            !bottomToTop.Select(item => item.Band).SequenceEqual(initial.BottomToTop.Select(item => item.Band)))
            return Stale();
        Effects++;
        return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded, EvidenceKind.Simulated,
            new(bottomToTop, initial.Foreground)));
    }

    public Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
        ImmutableArray<WindowIdentity> identities, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!ReferenceEquals(capture, snapshot) || identities.IsDefaultOrEmpty ||
            !identities.ToHashSet().SetEquals(initial.BottomToTop.Select(item => item.Identity)))
            return Stale();
        return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded, EvidenceKind.Simulated, final));
    }

    private static Task<OperationResult<StackObservation>> Stale() => Task.FromResult(
        new OperationResult<StackObservation>(OperationStatus.Stale, EvidenceKind.Simulated, null, "Stack context changed."));
}
