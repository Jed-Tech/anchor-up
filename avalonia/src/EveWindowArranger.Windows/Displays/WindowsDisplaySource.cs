using System.Collections.Immutable;
using System.Diagnostics;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.Displays;

/// <summary>Publishes snapshots from a supplied reader. Each read checks for revision changes.</summary>
public sealed class WindowsDisplaySource(Func<CancellationToken, WindowsDisplayObservations> readObservations)
    : IDisplaySource
{
    private readonly Func<CancellationToken, WindowsDisplayObservations> readObservations =
        readObservations ?? throw new ArgumentNullException(nameof(readObservations));
    private readonly object gate = new();
    private readonly List<Subscription> subscribers = [];
    private readonly Queue<(DisplaySnapshot Snapshot, Subscription[] Recipients)> notifications = new();
    private Dictionary<string, DisplayDescriptor> activeDisplays = new(StringComparer.Ordinal);
    private DisplaySnapshot? current;
    private bool publishing;

    public Task<DisplaySnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        DisplaySnapshot snapshot;
        bool publish;
        lock (gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var observed = readObservations(cancellationToken).Map(activeDisplays);
            var ordered = observed.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => entry.Value).ToImmutableArray();
            cancellationToken.ThrowIfCancellationRequested();
            if (current is { } existing && ordered.SequenceEqual(existing.Displays))
                return Task.FromResult(existing);

            var previous = current;
            var placementChanged = previous is not null && PlacementChanged(activeDisplays, observed);
            var revision = previous?.Revision ?? 1;
            snapshot = new DisplaySnapshot(placementChanged ? checked(revision + 1) : revision, ordered);
            activeDisplays = observed;
            current = snapshot;

            if (placementChanged && subscribers.Count > 0)
                notifications.Enqueue((snapshot, subscribers.ToArray()));
            publish = !publishing && notifications.Count > 0;
            if (publish)
                publishing = true;
        }

        if (publish)
            PublishChanges();
        return Task.FromResult(snapshot);
    }

    public IDisposable Subscribe(Action<DisplaySnapshot> onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        var subscription = new Subscription(this, onChanged);
        lock (gate)
            subscribers.Add(subscription);
        return subscription;
    }

    private static bool PlacementChanged(Dictionary<string, DisplayDescriptor> previous,
        Dictionary<string, DisplayDescriptor> observed) => previous.Count != observed.Count ||
        observed.Any(entry => !previous.TryGetValue(entry.Key, out var old) ||
            old.Bounds != entry.Value.Bounds || old.WorkArea != entry.Value.WorkArea ||
            old.ActivePixels != entry.Value.ActivePixels || old.UiScale != entry.Value.UiScale ||
            old.IsPrimary != entry.Value.IsPrimary || old.Identity != entry.Value.Identity);

    private void PublishChanges()
    {
        // Callbacks may refresh the source. Queue the resulting revisions behind the one being delivered.
        while (true)
        {
            (DisplaySnapshot Snapshot, Subscription[] Recipients) notification;
            lock (gate)
            {
                if (!notifications.TryDequeue(out notification))
                {
                    publishing = false;
                    return;
                }
            }

            foreach (var recipient in notification.Recipients)
                recipient.Notify(notification.Snapshot);
        }
    }

    private sealed class Subscription(WindowsDisplaySource source, Action<DisplaySnapshot> onChanged) : IDisposable
    {
        private readonly object gate = new();
        private Action<DisplaySnapshot>? callback = onChanged;

        public void Notify(DisplaySnapshot snapshot)
        {
            lock (gate)
            {
                try { callback?.Invoke(snapshot); }
                catch (Exception exception) { Trace.TraceError("Display revision subscriber failed: {0}", exception); }
            }
        }

        public void Dispose()
        {
            lock (gate)
                callback = null;
            lock (source.gate)
                source.subscribers.Remove(this);
        }
    }
}
