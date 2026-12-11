using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Arrangement;

/// <summary>Plans a visible-frame translation without changing its dimensions.</summary>
public static class MoveOnlyTarget
{
    public static OperationResult<DesktopRect?> Plan(ResolvedTarget target, DisplaySnapshot snapshot,
        DesktopRect? currentBounds)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!target.IsCurrent(snapshot))
            return new(OperationStatus.Stale, EvidenceKind.Simulated, null, "The preview display is stale.");

        var workArea = snapshot.RequireDisplay(target.Display).WorkArea;
        if (!workArea.Contains(target.Bounds))
            return new(OperationStatus.Stale, EvidenceKind.Simulated, null, "The preview is outside the current work area.");
        if (currentBounds is not { } current || current.Space != target.Bounds.Space ||
            current.Width <= 0 || current.Height <= 0)
            return new(OperationStatus.Unavailable, EvidenceKind.Simulated, null, "The current window dimensions are unavailable.");
        if (current.Width > target.Bounds.Width || current.Height > target.Bounds.Height)
            return new(OperationStatus.Unavailable, EvidenceKind.Simulated, null, "The current window does not fit the assigned destination.");

        var destination = new DesktopRect(target.Bounds.X, target.Bounds.Y, current.Width, current.Height, current.Space);
        return new(OperationStatus.Succeeded, EvidenceKind.Simulated, destination);
    }
}
