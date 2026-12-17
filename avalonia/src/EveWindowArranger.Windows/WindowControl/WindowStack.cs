using System.Collections.Immutable;
using System.Diagnostics;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.WindowControl;

internal static class WindowStack
{
    // SWP_ASYNCWINDOWPOS posts to independent GUI threads. A successful post is
    // not a sequencing barrier. Observe each pair before using it as the next reference.
    internal static async Task<OperationResult<StackObservation>> ApplyAsync(
        ImmutableArray<StackEntry> order, Func<Task<OperationResult<StackObservation>>> observe,
        Func<StackEntry, StackEntry, bool> placeBehind, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var current = await observe().ConfigureAwait(false);
        var expected = order.ToHashSet();
        var watch = Stopwatch.StartNew();
        foreach (var band in order.GroupBy(e => e.Band))
        {
            // Work down from the highest assigned client. Moving only the lower
            // member behind its neighbour leaves the ordered suffix intact.
            var topDown = band.Reverse().ToArray();
            for (var i = 1; i < topDown.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                if (!Valid())
                    return Failure("Window identities or topmost bands changed.");
                var higher = topDown[i - 1];
                var lower = topDown[i];
                bool InOrder(ImmutableArray<StackEntry> stack) => stack.IndexOf(lower) < stack.IndexOf(higher);
                if (InOrder(current.Value!.BottomToTop))
                    continue;
                if (!placeBehind(lower, higher))
                    return Failure("Relative restack denied.");
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    current = await observe().ConfigureAwait(false);
                    if (!Valid())
                        return Failure("Window identities or topmost bands changed.");
                    if (InOrder(current.Value!.BottomToTop))
                        break;
                    if (watch.Elapsed >= TimeSpan.FromSeconds(1))
                        return Failure("Window order did not settle.");
                    await Task.Delay(10, token).ConfigureAwait(false);
                }
            }
        }
        return Valid() && current.Value!.BottomToTop.SequenceEqual(order)
            ? current : Failure("Requested window order was not observed.");

        bool Valid() => current.Status == OperationStatus.Succeeded && current.Value is { } value &&
            !value.BottomToTop.IsDefault && value.BottomToTop.Length == order.Length &&
            expected.SetEquals(value.BottomToTop);
        OperationResult<StackObservation> Failure(string reason) =>
            new(OperationStatus.Failed, current.Evidence, current.Value, current.Reason ?? reason);
    }
}
