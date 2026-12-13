using System.Collections.Immutable;
using System.Diagnostics;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.Displays;

/// <summary>Publishes snapshots and placement-affecting display revisions.</summary>
public sealed class WindowsDisplaySource : IDisplaySource
{
    private readonly Func<CancellationToken, WindowsDisplayObservations> readObservations;
    private readonly TimeSpan? pollInterval;
    private readonly object gate = new();
    private readonly List<Subscription> subscribers = [];
    private readonly Queue<(DisplaySnapshot Snapshot, Subscription[] Recipients)> notifications = new();
    private Dictionary<string, DisplayDescriptor> activeDisplays = new(StringComparer.Ordinal);
    private DisplaySnapshot? current;
    private bool publishing;
    private Timer? timer;
    private int pollRunning;

    public WindowsDisplaySource(Func<CancellationToken, WindowsDisplayObservations> readObservations)
        : this(readObservations, null) { }

    internal WindowsDisplaySource(Func<CancellationToken, WindowsDisplayObservations> readObservations,
        TimeSpan? pollInterval)
    {
        ArgumentNullException.ThrowIfNull(readObservations);
        this.readObservations = readObservations;
        this.pollInterval = pollInterval;
    }

    /// <summary>Reads the Windows desktop and polls every 500 ms while subscribed.</summary>
    public static WindowsDisplaySource CreateNative()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 15063))
            throw new PlatformNotSupportedException("Native display discovery requires Windows 10 version 1703 or later.");

        return new(WindowsNativeDisplayReader.Read, TimeSpan.FromMilliseconds(500));
    }

    public Task<DisplaySnapshot> GetSnapshotAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Refresh(cancellationToken, watching: false)!);

    private DisplaySnapshot? Refresh(CancellationToken cancellationToken, bool watching)
    {
        DisplaySnapshot snapshot;
        bool publish;
        lock (gate)
        {
            if (watching && subscribers.Count == 0)
                return null;

            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, DisplayDescriptor> observed;
            try
            {
                observed = readObservations(cancellationToken).Map(activeDisplays);
            }
            catch (Exception exception) when (watching)
            {
                if (current is null || current.Displays.Length > 0)
                    Trace.TraceError("Windows display observation unavailable: {0}", exception);
                // Invalidate old placement targets while the desktop cannot be read reliably.
                observed = new(StringComparer.Ordinal);
            }
            var ordered = observed.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => entry.Value).ToImmutableArray();
            cancellationToken.ThrowIfCancellationRequested();
            if (current is { } existing && ordered.SequenceEqual(existing.Displays))
                return existing;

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
        return snapshot;
    }

    public IDisposable Subscribe(Action<DisplaySnapshot> onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        var subscription = new Subscription(this, onChanged);
        lock (gate)
        {
            subscribers.Add(subscription);
            if (timer is null && pollInterval is { } interval)
                timer = new Timer(static state => ((WindowsDisplaySource)state!).Poll(), this, TimeSpan.Zero, interval);
        }
        return subscription;
    }

    private void Poll()
    {
        if (Interlocked.Exchange(ref pollRunning, 1) != 0)
            return;

        try { Refresh(CancellationToken.None, watching: true); }
        finally { Volatile.Write(ref pollRunning, 0); }
    }

    private void Unsubscribe(Subscription subscription)
    {
        lock (gate)
        {
            subscribers.Remove(subscription);
            if (subscribers.Count == 0)
            {
                timer?.Dispose();
                timer = null;
            }
        }
    }

    private static bool PlacementChanged(Dictionary<string, DisplayDescriptor> previous,
        Dictionary<string, DisplayDescriptor> observed) => previous.Count != observed.Count ||
        observed.Any(entry => !previous.TryGetValue(entry.Key, out var old) ||
            old.Bounds != entry.Value.Bounds || old.WorkArea != entry.Value.WorkArea ||
            old.ActivePixels != entry.Value.ActivePixels || old.UiScale != entry.Value.UiScale ||
            old.IsPrimary != entry.Value.IsPrimary || old.Identity != entry.Value.Identity ||
            old.Number != entry.Value.Number || old.UnavailableReason != entry.Value.UnavailableReason);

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
            source.Unsubscribe(this);
        }
    }
}
