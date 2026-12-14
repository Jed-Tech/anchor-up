using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Channels;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.Windows.Displays.WindowsNativeDisplayReader;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class WindowsNativeDisplayTests
{
    private const string PrimaryName = @"\\.\DISPLAY1";
    private static readonly DesktopMonitor Primary = new(PrimaryName, new(0, 0, 1920, 1080),
        new(0, 0, 1920, 1040), 125, true);
    private static readonly MonitorIdentityEvidence Hardware = new(DevicePath: "fixture-path", Manufacturer: "1234", Product: "ABCD");
    private static readonly ActivePath Route = new(PrimaryName, "adapter:target-a", Primary.Bounds, null, Hardware, "Primary panel");

    [Fact]
    public void Win32LayoutsMatchTheirNativeBufferSizes()
    {
        Assert.Equal(72, Marshal.SizeOf<WindowsDisplayApi.PathInfo>());
        Assert.Equal(64, Marshal.SizeOf<WindowsDisplayApi.ModeInfo>());
        Assert.Equal(84, Marshal.SizeOf<WindowsDisplayApi.SourceName>());
        Assert.Equal(420, Marshal.SizeOf<WindowsDisplayApi.TargetName>());
        Assert.Equal(104, Marshal.SizeOf<WindowsDisplayApi.MonitorInfo>());
    }

    [Fact]
    public async Task CloningASourceRetiresItsTargetAndSuppressesPhysicalIdentity()
    {
        var observed = Join([Primary], [Route]);
        var source = new WindowsDisplaySource(_ => observed);
        var token = TestContext.Current.CancellationToken;
        var normal = await source.GetSnapshotAsync(token);
        var original = Assert.Single(normal.Displays);
        Assert.Equal(Hardware with { LegacyDeviceName = PrimaryName }, original.Identity);
        Assert.Equal(1.25, original.UiScale);

        var second = Route with { TargetKey = "adapter:target-b", Identity = new(DevicePath: "mirror") };
        observed = Join([Primary], [Route, second]);
        var cloned = await source.GetSnapshotAsync(token);
        var desktop = Assert.Single(cloned.Displays);
        Assert.Equal(2, cloned.Revision);
        Assert.NotEqual(original.Id, desktop.Id);
        Assert.Equal(original.Bounds, desktop.Bounds);
        Assert.Equal(new MonitorIdentityEvidence(), desktop.Identity);
        Assert.Null(desktop.FriendlyName);
        var resolver = new WindowsMonitorBindingResolver();
        var binding = new EvidenceBinding("original", original.Identity);
        Assert.Empty(resolver.InspectEvidence(binding, cloned));
        Assert.Equal(MonitorMatchStatus.Missing, Assert.Single(resolver.Resolve([binding], cloned)).Status);

        observed = Join([Primary], [second, Route]);
        Assert.Same(cloned, await source.GetSnapshotAsync(token));
    }

    [Fact]
    public void SuppressesIdentityForCloneGroupsAcrossSourcesAndForCoincidentSources()
    {
        var other = new DesktopMonitor(@"\\.\DISPLAY2", new(1920, 0, 3000, 1920), new(1920, 0, 3000, 1920), 150, false);
        var otherPath = new ActivePath(other.Name, "other-adapter:target", other.Bounds, null, Hardware, "Other panel");

        var cloned = Join([Primary, other],
            [Route with { SourceBounds = null, CloneGroup = 2 }, otherPath with { SourceBounds = null, CloneGroup = 2 }]);
        Assert.Equal(2, cloned.Geometry.Length);
        Assert.Empty(cloned.Identities);

        var coincident = Join([Primary, other with { Bounds = Primary.Bounds, WorkArea = Primary.WorkArea }],
            [Route, otherPath with { SourceBounds = Primary.Bounds }]);
        Assert.Empty(coincident.Identities);
        Assert.Equal(2, Join([Primary, other], [Route, otherPath]).Identities.Length);
    }

    [Fact]
    public void RejectsATornGeometryJoinAndRetainsGeometryWhenTargetEvidenceIsUnavailable()
    {
        Assert.Throws<Win32Exception>(() => Join([Primary], [Route with { SourceBounds = new(0, 0, 1280, 720) }]));
        Assert.Throws<Win32Exception>(() => Join([Primary], [Route with { SourceName = "unmatched" }]));
        var unknown = Join([Primary], [Route with { Identity = null }]);
        Assert.Single(unknown.Geometry);
        Assert.Empty(unknown.Identities);
    }

    [Fact]
    public async Task ReplacingAPanelOnTheSameRouteRetiresTheOldDisplayId()
    {
        var observations = Join([Primary], [Route]);
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var original = await source.GetSnapshotAsync(token);

        observations = Join([Primary], [Route with { Identity = Hardware with { DevicePath = "replacement" } }]);
        var replacement = await source.GetSnapshotAsync(token);

        Assert.Equal(original.Revision + 1, replacement.Revision);
        Assert.NotEqual(Assert.Single(original.Displays).Id, Assert.Single(replacement.Displays).Id);
    }

    [Fact]
    public async Task PollingInvalidatesThenRecoversWithoutExplicitRefresh()
    {
        WindowsDisplayObservations? observations = Join([Primary], [Route]);
        var source = new WindowsDisplaySource(_ => Volatile.Read(ref observations) ?? throw new Win32Exception(5),
            TimeSpan.FromMilliseconds(20));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var initial = await source.GetSnapshotAsync(timeout.Token);
        var changes = Channel.CreateUnbounded<DisplaySnapshot>();
        using var subscription = source.Subscribe(snapshot => changes.Writer.TryWrite(snapshot));
        var disposedCalls = new List<DisplaySnapshot>();
        using var disposed = source.Subscribe(disposedCalls.Add);
        disposed.Dispose();

        Volatile.Write(ref observations, null);
        var unavailable = await changes.Reader.ReadAsync(timeout.Token);
        Assert.Empty(unavailable.Displays);
        Assert.Equal(initial.Revision + 1, unavailable.Revision);
        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(timeout.Token));

        Volatile.Write(ref observations, Join([Primary with { ScalePercent = 150 }], [Route]));
        var recovered = await changes.Reader.ReadAsync(timeout.Token);
        var display = Assert.Single(recovered.Displays);
        Assert.Equal(1.5, display.UiScale);
        Assert.Equal(unavailable.Revision + 1, recovered.Revision);
        Assert.NotEqual(initial.Displays[0].Id, display.Id);
        Assert.Empty(disposedCalls);
    }

    [Fact]
    public async Task ReadsAndRecordsTheActiveWindowsDesktop()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("EVE_MONITOR_NATIVE_EVIDENCE") == "1",
            "Set EVE_MONITOR_NATIVE_EVIDENCE=1 to read the active Windows desktop.");
        var root = Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT");
        Assert.False(string.IsNullOrWhiteSpace(root));
        var token = TestContext.Current.CancellationToken;
        var source = WindowsDisplaySource.CreateNative();
        var snapshot = await source.GetSnapshotAsync(token);
        Assert.NotEmpty(snapshot.Displays);
        Assert.Single(snapshot.Displays, display => display.IsPrimary);
        var resolver = new WindowsMonitorBindingResolver();
        var displays = snapshot.Displays.Select((display, index) =>
        {
            Assert.Equal(CoordinateSpace.WindowsPhysicalPixels, display.Space);
            Assert.True(display.Bounds.Contains(display.WorkArea));
            Assert.Equal(display.Bounds.Width, display.ActivePixels.Width);
            Assert.Equal(display.Bounds.Height, display.ActivePixels.Height);
            Assert.True(display.UiScale > 0);
            var binding = new EvidenceBinding($"display-{index + 1}", display.Identity);
            var result = Assert.Single(resolver.Resolve([binding], snapshot));
            Assert.Null(result.ResolvedDisplay);
            return new
            {
                display.Id, display.IsPrimary, display.Bounds, display.WorkArea, display.ActivePixels, display.UiScale,
                display.FriendlyName,
                Identity = display.Identity with { DevicePath = display.Identity.DevicePath is null ? null : "<present>" },
                Match = result.Status.ToString(), ReviewCandidates = resolver.InspectEvidence(binding, snapshot)
                    .Select(candidate => new { candidate.DisplayId, Matches = candidate.Matches.ToString() }).ToArray()
            };
        }).ToArray();
        var repeated = await source.GetSnapshotAsync(token);
        Assert.Same(snapshot, repeated);

        var evidence = new { OS = Environment.OSVersion.VersionString, CoordinateSpace = "WindowsPhysicalPixels",
            snapshot.Revision, RepeatedRevision = repeated.Revision, Displays = displays };
        await File.WriteAllTextAsync(Path.Combine(root!, "native-displays.json"),
            JsonSerializer.Serialize(evidence, new JsonSerializerOptions { WriteIndented = true }), token);
    }
}
