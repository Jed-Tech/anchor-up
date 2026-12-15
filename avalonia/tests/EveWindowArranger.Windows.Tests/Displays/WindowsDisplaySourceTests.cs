using System.ComponentModel;
using System.Threading.Channels;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Xunit;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class WindowsDisplaySourceTests
{
    private const CoordinateSpace Pixels = CoordinateSpace.WindowsPhysicalPixels;
    private static readonly WindowsDisplayGeometry Left = new("left", new(-2560, -160, 0, 1280),
        new(-2560, -160, 0, 1240), new(2560, 1440), 144, false);
    private static readonly WindowsDisplayGeometry Portrait = new("portrait", new(0, 0, 1080, 1920),
        new(0, 48, 1080, 1920), new(1080, 1920), 96, true);
    private static readonly WindowsDisplayGeometry Third = new("right", new(1080, 0, 3000, 1080),
        new(1080, 0, 3000, 1080), new(1920, 1080), 120, false);
    private static readonly WindowsDisplayIdentity LeftIdentity = new("left", new(DevicePath: "left-path"), "Wide");
    private static readonly WindowsDisplayIdentity PortraitIdentity = new("portrait", new(Serial: "p123"), "Portrait");
    private static readonly WindowsDisplayObservations Topology = new([Portrait, Third, Left], [PortraitIdentity, LeftIdentity]);

    [Fact]
    public async Task AvailabilityChangesInvalidatePlacementWithoutDroppingOtherSurfaces()
    {
        var observed = Topology;
        var source = new WindowsDisplaySource(_ => observed);
        var token = TestContext.Current.CancellationToken;
        var initial = await source.GetSnapshotAsync(token);
        const SurfaceUnavailableReason reason = SurfaceUnavailableReason.UncertainMapping;
        observed = new([Portrait, Third, Left with { Number = 3, UnavailableReason = reason }], Topology.Identities);
        var next = await source.GetSnapshotAsync(token);
        Assert.Equal(initial.Revision + 1, next.Revision);
        var blocked = Assert.Single(next.Displays, display => !display.IsAvailable);
        Assert.Equal(3, blocked.Number);
        Assert.Equal(reason, blocked.UnavailableReason);
        Assert.Equal(2, next.Displays.Count(display => display.IsAvailable));
        var resolver = new WindowsMonitorBindingResolver();
        var result = Assert.Single(resolver.Resolve([new("A", LeftIdentity.Evidence)], next));
        Assert.Equal(MonitorMatchStatus.Unavailable, result.Status);
        Assert.Equal(reason, result.UnavailableReason);
    }

    [Fact]
    public async Task JoinsEvidenceAndPreservesPhysicalPixelsAtMixedScale()
    {
        IDisplaySource source = new WindowsDisplaySource(_ => Topology);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, snapshot.Revision);
        Assert.Equal(3, snapshot.Displays.Length);
        var left = Assert.Single(snapshot.Displays, display => display.FriendlyName == "Wide");
        Assert.Equal(new DesktopRect(-2560, -160, 2560, 1440, Pixels), left.Bounds);
        Assert.Equal(new DesktopRect(-2560, -160, 2560, 1400, Pixels), left.WorkArea);
        Assert.Equal(new PixelSize(2560, 1440), left.ActivePixels);
        Assert.Equal(1.5, left.UiScale);
        Assert.Equal("left-path", left.Identity.DevicePath);
        Assert.False(left.IsPrimary);

        var portrait = Assert.Single(snapshot.Displays, display => display.IsPrimary);
        Assert.Equal(new DesktopRect(0, 0, 1080, 1920, Pixels), portrait.Bounds);
        Assert.Equal(new DesktopRect(0, 48, 1080, 1872, Pixels), portrait.WorkArea);
        Assert.Equal(new PixelSize(1080, 1920), portrait.ActivePixels);
        Assert.Equal(1, portrait.UiScale);
        Assert.Equal("p123", portrait.Identity.Serial);

        var third = Assert.Single(snapshot.Displays, display => display.FriendlyName is null);
        Assert.Equal(new MonitorIdentityEvidence(), third.Identity);
        Assert.Equal(1.25, third.UiScale);
        Assert.Equal(3, snapshot.Displays.Select(display => display.Id).Distinct().Count());
    }

    [Fact]
    public async Task ReadReorderingAndFriendlyNameUpdatesKeepTheRevision()
    {
        var observations = Topology;
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var notifications = new List<DisplaySnapshot>();
        using var subscription = source.Subscribe(notifications.Add);

        var first = await source.GetSnapshotAsync(token);
        observations = new([Left, Third, Portrait], [LeftIdentity, PortraitIdentity]);
        Assert.Same(first, await source.GetSnapshotAsync(token));

        observations = observations with { Identities = [LeftIdentity with { FriendlyName = "Renamed" }, PortraitIdentity] };
        var renamed = await source.GetSnapshotAsync(token);
        var leftId = Assert.Single(first.Displays, display => display.FriendlyName == "Wide").Id;
        Assert.Equal("Renamed", renamed.RequireDisplay(leftId).FriendlyName);
        Assert.Equal("Wide", first.RequireDisplay(leftId).FriendlyName);
        Assert.Equal(first.Revision, renamed.Revision);
        Assert.Empty(notifications);
    }

    [Theory]
    [InlineData("bounds")]
    [InlineData("work area")]
    [InlineData("raster")]
    [InlineData("scale")]
    [InlineData("primary")]
    [InlineData("identity")]
    [InlineData("number")]
    [InlineData("availability")]
    public async Task PlacementChangesAdvanceTheRevisionAndNotify(string change)
    {
        var observations = new WindowsDisplayObservations([Left], [LeftIdentity]);
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var first = await source.GetSnapshotAsync(token);
        var notifications = new List<DisplaySnapshot>();
        using var subscription = source.Subscribe(notifications.Add);
        observations = change switch
        {
            "bounds" => new([Left with { Bounds = new(-2560, -160, 0, 1300) }], [LeftIdentity]),
            "work area" => new([Left with { WorkArea = Left.Bounds }], [LeftIdentity]),
            "raster" => new([Left with { ActivePixels = new(1920, 1080) }], [LeftIdentity]),
            "scale" => new([Left with { EffectiveDpi = 192 }], [LeftIdentity]),
            "primary" => new([Left with { IsPrimary = true }], [LeftIdentity]),
            "identity" => new([Left], [LeftIdentity with { Evidence = new(Serial: "new") }]),
            "number" => new([Left with { Number = 3 }], [LeftIdentity]),
            "availability" => new([Left with { UnavailableReason = SurfaceUnavailableReason.UncertainMapping }], [LeftIdentity]),
            _ => throw new ArgumentOutOfRangeException(nameof(change))
        };

        var changed = await source.GetSnapshotAsync(token);
        Assert.Equal(first.Revision + 1, changed.Revision);
        Assert.Equal(first.Displays[0].Id, changed.Displays[0].Id);
        Assert.Same(changed, Assert.Single(notifications));
        Assert.Same(changed, await source.GetSnapshotAsync(token));
        Assert.Single(notifications);
    }

    [Fact]
    public async Task RemovingAndReattachingASurfaceRetiresItsIdAndInvalidatesTheRevision()
    {
        var observations = Topology;
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var first = await source.GetSnapshotAsync(token);
        var leftId = Assert.Single(first.Displays, display => display.FriendlyName == "Wide").Id;
        var notifications = new List<DisplaySnapshot>();
        using var subscription = source.Subscribe(notifications.Add);

        observations = new([Portrait], [PortraitIdentity]);
        var reduced = await source.GetSnapshotAsync(token);
        Assert.Equal(first.Revision + 1, reduced.Revision);
        Assert.DoesNotContain(reduced.Displays, display => display.Id == leftId);
        subscription.Dispose();

        observations = Topology;
        var reattached = await source.GetSnapshotAsync(token);
        Assert.Equal(reduced.Revision + 1, reattached.Revision);
        Assert.NotEqual(leftId, Assert.Single(reattached.Displays, display => display.FriendlyName == "Wide").Id);
        Assert.Same(reduced, Assert.Single(notifications));
        var independent = await new WindowsDisplaySource(_ => Topology).GetSnapshotAsync(token);
        Assert.DoesNotContain(independent.Displays, display => reattached.Displays.Any(other => other.Id == display.Id));
    }

    [Fact]
    public async Task PublishesReentrantReadsInOrderAndHonorsDisposalDuringDelivery()
    {
        var observations = new WindowsDisplayObservations([Left], []);
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        await source.GetSnapshotAsync(token);
        IDisposable? disposedDuringDelivery = null;
        using var refresh = source.Subscribe(snapshot =>
        {
            if (snapshot.Revision == 2)
            {
                disposedDuringDelivery?.Dispose();
                observations = new([Left, Portrait, Third], []);
                source.GetSnapshotAsync(token).GetAwaiter().GetResult();
            }
        });
        var disposedCalls = new List<long>();
        using var removed = source.Subscribe(snapshot => disposedCalls.Add(snapshot.Revision));
        disposedDuringDelivery = removed;
        var revisions = new List<long>();
        using var remaining = source.Subscribe(snapshot => revisions.Add(snapshot.Revision));

        observations = new([Left, Portrait], []);
        await source.GetSnapshotAsync(token);

        Assert.Empty(disposedCalls);
        Assert.Equal([2L, 3L], revisions);
    }

    [Fact]
    public async Task InvalidOrCancelledObservationsLeaveThePublishedSnapshotIntact()
    {
        var observations = Topology;
        using var cancelRead = new CancellationTokenSource();
        var source = new WindowsDisplaySource(token =>
        {
            if (token == cancelRead.Token)
                cancelRead.Cancel();
            return observations;
        });
        var token = TestContext.Current.CancellationToken;
        var first = await source.GetSnapshotAsync(token);
        var notifications = new List<DisplaySnapshot>();
        using var subscription = source.Subscribe(notifications.Add);

        observations = new([Left], [PortraitIdentity]);
        await Assert.ThrowsAsync<ArgumentException>(() => source.GetSnapshotAsync(token));
        observations = new([Left, Left], []);
        await Assert.ThrowsAsync<ArgumentException>(() => source.GetSnapshotAsync(token));
        observations = new([Left], [LeftIdentity, LeftIdentity]);
        await Assert.ThrowsAsync<ArgumentException>(() => source.GetSnapshotAsync(token));
        observations = new([Left], []);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.GetSnapshotAsync(cancelRead.Token));
        observations = Topology;
        Assert.Same(first, await source.GetSnapshotAsync(token));
        Assert.Empty(notifications);
    }

    [Fact]
    public async Task DirectFailureNotifiesOnceAndSameRevisionRecoveryNotifiesAgain()
    {
        var observations = Topology;
        var fails = false;
        var source = new WindowsDisplaySource(_ =>
        {
            if (fails)
                throw new Win32Exception(5);
            return observations;
        });
        var token = TestContext.Current.CancellationToken;
        var initial = await source.GetSnapshotAsync(token);
        var snapshots = new List<DisplaySnapshot>();
        var snapshotOnly = new List<DisplaySnapshot>();
        var unavailable = 0;
        using var subscription = source.Subscribe(snapshots.Add, () => unavailable++);
        using var plain = source.Subscribe(snapshotOnly.Add);

        fails = true;
        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(token));
        Assert.Equal(1, unavailable);
        Assert.Empty(snapshots);
        Assert.Empty(snapshotOnly);
        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(token));
        Assert.Equal(1, unavailable);

        fails = false;
        var recovered = await source.GetSnapshotAsync(token);
        Assert.Same(initial, recovered);
        Assert.Equal(1, unavailable);
        Assert.Same(initial, Assert.Single(snapshots));
        Assert.Empty(snapshotOnly);
        Assert.Same(initial, await source.GetSnapshotAsync(token));
        Assert.Single(snapshots);
    }

    [Fact]
    public async Task FailedPollBeforeFirstSuccessNotifiesFailureThenRecovery()
    {
        var observations = Topology;
        var fails = true;
        var source = new WindowsDisplaySource(_ =>
        {
            if (fails)
                throw new Win32Exception(5);
            return observations;
        }, TimeSpan.FromMilliseconds(20));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var snapshots = Channel.CreateUnbounded<DisplaySnapshot>();
        var failures = Channel.CreateUnbounded<int>();
        var failureCount = 0;
        using var subscription = source.Subscribe(
            snapshot => snapshots.Writer.TryWrite(snapshot),
            () => failures.Writer.TryWrite(Interlocked.Increment(ref failureCount)));

        Assert.Equal(1, await failures.Reader.ReadAsync(timeout.Token));
        Assert.False(snapshots.Reader.TryRead(out _));

        fails = false;
        var recovered = await snapshots.Reader.ReadAsync(timeout.Token);
        Assert.Equal(1, recovered.Revision);
        Assert.Equal(3, recovered.Displays.Length);
        Assert.False(failures.Reader.TryRead(out _));
    }

    [Fact]
    public async Task ValidEmptyInventoryIsPublishedAsASnapshotNotFailure()
    {
        var observations = Topology;
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var initial = await source.GetSnapshotAsync(token);
        var snapshots = new List<DisplaySnapshot>();
        var snapshotOnly = new List<DisplaySnapshot>();
        var unavailable = 0;
        using var subscription = source.Subscribe(snapshots.Add, () => unavailable++);
        using var plain = source.Subscribe(snapshotOnly.Add);

        observations = new([], []);
        var empty = await source.GetSnapshotAsync(token);
        Assert.Equal(initial.Revision + 1, empty.Revision);
        Assert.Empty(empty.Displays);
        Assert.Equal(0, unavailable);
        Assert.Same(empty, Assert.Single(snapshots));
        Assert.Same(empty, Assert.Single(snapshotOnly));

        observations = Topology;
        var restored = await source.GetSnapshotAsync(token);
        Assert.Equal(empty.Revision + 1, restored.Revision);
        Assert.Equal(0, unavailable);
        Assert.Equal(2, snapshots.Count);
    }

    [Fact]
    public async Task CallerCancellationIsNotADisplayFailure()
    {
        var observations = Topology;
        using var cancelRead = new CancellationTokenSource();
        var source = new WindowsDisplaySource(token =>
        {
            if (token == cancelRead.Token)
                cancelRead.Cancel();
            return observations;
        });
        var token = TestContext.Current.CancellationToken;
        var initial = await source.GetSnapshotAsync(token);
        var snapshots = new List<DisplaySnapshot>();
        var unavailable = 0;
        using var subscription = source.Subscribe(snapshots.Add, () => unavailable++);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.GetSnapshotAsync(cancelRead.Token));
        Assert.Equal(0, unavailable);
        Assert.Empty(snapshots);
        Assert.Same(initial, await source.GetSnapshotAsync(token));
        Assert.Equal(0, unavailable);
    }

    [Fact]
    public async Task LateSubscriberWhileFailedLearnsFailureImmediately()
    {
        var observations = Topology;
        var fails = false;
        var source = new WindowsDisplaySource(_ =>
        {
            if (fails)
                throw new Win32Exception(5);
            return observations;
        });
        var token = TestContext.Current.CancellationToken;
        var initial = await source.GetSnapshotAsync(token);

        fails = true;
        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(token));

        var snapshots = new List<DisplaySnapshot>();
        var plain = new List<DisplaySnapshot>();
        var unavailable = 0;
        using var subscription = source.Subscribe(snapshots.Add, () => unavailable++);
        Assert.Equal(1, unavailable);
        Assert.Empty(snapshots);
        using var plainSubscription = source.Subscribe(plain.Add);
        Assert.Empty(plain);

        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(token));
        Assert.Equal(1, unavailable);

        fails = false;
        Assert.Same(initial, await source.GetSnapshotAsync(token));
        Assert.Equal(1, unavailable);
        Assert.Same(initial, Assert.Single(snapshots));
        Assert.Empty(plain);
    }

    [Fact]
    public async Task DisposalDuringFailureDeliveryPreventsLaterFailureNotifications()
    {
        var observations = Topology;
        var fails = false;
        var source = new WindowsDisplaySource(_ =>
        {
            if (fails)
                throw new Win32Exception(5);
            return observations;
        });
        var token = TestContext.Current.CancellationToken;
        await source.GetSnapshotAsync(token);
        var events = new List<string>();
        IDisposable? removed = null;
        using var first = source.Subscribe(
            _ => events.Add("first snapshot"),
            () =>
            {
                events.Add("first unavailable");
                removed?.Dispose();
            });
        using var second = source.Subscribe(
            _ => events.Add("second snapshot"),
            () => events.Add("second unavailable"));
        removed = second;

        fails = true;
        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(token));
        Assert.Equal(["first unavailable"], events);

        fails = false;
        await source.GetSnapshotAsync(token);
        Assert.Equal(["first unavailable", "first snapshot"], events);
    }

    [Fact]
    public async Task ReentrantRecoveryDuringFailureDeliveryIsQueuedBehindTheFailure()
    {
        var observations = Topology;
        var fails = false;
        var source = new WindowsDisplaySource(_ =>
        {
            if (fails)
                throw new Win32Exception(5);
            return observations;
        });
        var token = TestContext.Current.CancellationToken;
        var initial = await source.GetSnapshotAsync(token);
        var events = new List<string>();
        using var first = source.Subscribe(
            snapshot => events.Add($"first snapshot {snapshot.Revision}"),
            () =>
            {
                events.Add("first unavailable");
                fails = false;
                var recovered = source.GetSnapshotAsync(token).GetAwaiter().GetResult();
                events.Add($"first read {recovered.Revision}");
            });
        using var second = source.Subscribe(
            snapshot => events.Add($"second snapshot {snapshot.Revision}"),
            () => events.Add("second unavailable"));

        fails = true;
        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(token));

        Assert.Equal(
            ["first unavailable", "first read 1", "second unavailable", "first snapshot 1", "second snapshot 1"],
            events);
        Assert.Same(initial, await source.GetSnapshotAsync(token));
        Assert.Equal(5, events.Count);
    }
}
