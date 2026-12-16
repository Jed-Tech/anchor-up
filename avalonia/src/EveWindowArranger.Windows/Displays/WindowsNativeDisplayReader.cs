using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using EveWindowArranger.Core.Contracts;
using static EveWindowArranger.Windows.Displays.WindowsDisplayApi;

[assembly: InternalsVisibleTo("EveWindowArranger.Windows.Tests")]

namespace EveWindowArranger.Windows.Displays;

internal static class WindowsNativeDisplayReader
{
    private const int Attempts = 3;
    private const int PerMonitorAwareV2 = -4;

    internal sealed record DesktopMonitor(string Name, WindowsPixelEdges Bounds, WindowsPixelEdges WorkArea,
        int ScalePercent, bool Primary);

    internal sealed record ActivePath(string SourceName, string SourceKey, string TargetKey,
        WindowsPixelEdges? SourceBounds, bool TargetAvailable, MonitorIdentityEvidence? Identity,
        string? FriendlyName, bool SupportsVirtualMode = false, DesktopImage? Image = null);

    internal sealed record DesktopImage(int Width, int Height, WindowsPixelEdges Region, WindowsPixelEdges Clip,
        bool MatchesSource, bool MatchesTarget);

    internal sealed record ViewProof(string ViewName, int RouteCount, int DistinctSourceCount,
        string GeometrySourceKey);

    internal sealed record JoinResult(WindowsDisplayObservations Observations,
        ImmutableArray<ViewProof> Proof, bool CrossViewClone = false);

    internal sealed record DatabaseTopology(uint Id, ImmutableArray<string> TargetKeys);

    internal sealed record RouteCheck(WindowsPixelEdges? SourceBounds, bool TargetAvailable,
        bool NamesDesktop, bool InDatabase, bool VirtualMode, DesktopImage? Image);

    internal sealed record DatabaseComparison(uint? TopologyId, int? Targets, bool? MatchesActive, int? ErrorCode);

    internal sealed record CloneRejection(string[] Reasons, uint? DatabaseTopologyId,
        int? DatabaseTargets, int? DistinctDatabaseTargets, int DistinctActiveTargets,
        WindowsPixelEdges? DesktopBounds, bool? IsPrimary, RouteCheck[] ActiveRoutes);

    internal sealed record ReadFailure(string Operation, int? Routes = null, int? Sources = null,
        int? Views = null, int? Monitors = null, int? MissingModes = null, CloneRejection? Rejection = null);

    internal static WindowsDisplayObservations Read(CancellationToken cancellationToken) =>
        ReadCore(cancellationToken, diagnostics: false).Observations;

    internal static JoinResult ReadWithProof(CancellationToken cancellationToken) =>
        ReadCore(cancellationToken, diagnostics: true);

    private static JoinResult ReadCore(CancellationToken cancellationToken, bool diagnostics)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 15063))
            throw new PlatformNotSupportedException("Native display discovery requires Windows 10 version 1703 or later.");

        var previousContext = SetThreadDpiAwarenessContext(PerMonitorAwareV2);
        if (previousContext == 0)
            throw LastError(nameof(SetThreadDpiAwarenessContext));

        try
        {
            for (var attempt = 1; ; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var paths = ReadPaths(cancellationToken, diagnostics);
                    var monitors = ReadMonitors(paths.Select(path => path.SourceName).ToHashSet(StringComparer.OrdinalIgnoreCase));
                    var topology = monitors.Length == 1 && paths.Length > 1 &&
                        paths.Any(path => !StringComparer.OrdinalIgnoreCase.Equals(path.SourceName, monitors[0].Name))
                        ? ReadVirtualAwareDatabaseTopology(GetDisplayConfigBufferSizes, QueryDatabaseTopology) : null;
                    if (!SameRoutes(paths, ReadPaths(cancellationToken, diagnostics: false)))
                        throw ChangedDuringRead("RoutesChanged", paths, monitors);
                    try
                    {
                        return JoinWithProof(monitors, paths, topology);
                    }
                    catch (Win32Exception error) when (diagnostics && attempt == Attempts &&
                        error.Data[typeof(ReadFailure)] is ReadFailure { Rejection: not null })
                    {
                        error.Data[typeof(DatabaseComparison)] = CompareStandardDatabase(paths,
                            () => ReadCurrentTopology(virtualAware: false));
                        throw;
                    }
                }
                catch (Win32Exception failure) when (failure.NativeErrorCode == Retry && attempt < Attempts)
                {
                    // A topology transition can briefly invalidate the device names or bounds.
                }
            }
        }
        finally
        {
            if (SetThreadDpiAwarenessContext(previousContext) == 0)
                throw LastError(nameof(SetThreadDpiAwarenessContext));
        }
    }

    internal static WindowsDisplayObservations Join(ImmutableArray<DesktopMonitor> monitors, ImmutableArray<ActivePath> paths) =>
        JoinWithProof(monitors, paths).Observations;

    private static CloneRejection? CheckCrossViewClone(ImmutableArray<DesktopMonitor> monitors,
        ImmutableArray<ActivePath> paths, DatabaseTopology? topology)
    {
        const uint clone = 2;
        var comparer = StringComparer.OrdinalIgnoreCase;
        var desktop = monitors.Length == 1 ? monitors[0] : null;
        var targets = paths.Select(path => path.TargetKey).ToHashSet(comparer);
        var reasons = new List<string>();
        HashSet<string>? databaseTargets = null;
        if (topology is null || topology.TargetKeys.IsDefault)
            reasons.Add("NoDatabaseEvidence");
        else
        {
            databaseTargets = topology.TargetKeys.ToHashSet(comparer);
            if (topology.Id != clone)
                reasons.Add("NotClone");
            if (topology.TargetKeys.Length != paths.Length)
                reasons.Add("TargetCountMismatch");
            if (databaseTargets.Count != topology.TargetKeys.Length)
                reasons.Add("DuplicateDatabaseTarget");
            if (!targets.SetEquals(databaseTargets))
                reasons.Add("TargetSetMismatch");
        }
        if (desktop is null)
            reasons.Add("ExpectedSingleMonitor");
        else
        {
            if (!desktop.Primary)
                reasons.Add("NotPrimary");
            if (!paths.Any(path => comparer.Equals(path.SourceName, desktop.Name)))
                reasons.Add("NoMatchingView");
            if (paths.Any(path => path.SourceBounds is { } bounds && bounds != desktop.Bounds))
                reasons.Add("SourceBoundsMismatch");
        }
        if (paths.Length < 2)
            reasons.Add("InsufficientRoutes");
        if (targets.Count != paths.Length)
            reasons.Add("DuplicateActiveTarget");
        if (paths.Any(path => !path.TargetAvailable))
            reasons.Add("TargetUnavailable");
        if (paths.Any(path => path.SourceBounds is null))
            reasons.Add("MissingSourceMode");
        if (paths.GroupBy(path => path.SourceKey, comparer)
            .Any(group => group.DistinctBy(path => path.SourceName, comparer).Count() > 1))
            reasons.Add("ConflictingSourceOwnership");
        if (reasons.Count == 0)
            return null;

        return new([.. reasons], topology?.Id, databaseTargets is null ? null : topology!.TargetKeys.Length,
            databaseTargets?.Count, targets.Count, desktop?.Bounds, desktop?.Primary,
            [.. paths.Select(path => new RouteCheck(path.SourceBounds, path.TargetAvailable,
                comparer.Equals(path.SourceName, desktop?.Name), databaseTargets?.Contains(path.TargetKey) == true,
                path.SupportsVirtualMode, path.Image))]);
    }

    internal static JoinResult JoinWithProof(ImmutableArray<DesktopMonitor> monitors, ImmutableArray<ActivePath> paths,
        DatabaseTopology? topology = null)
    {
        if (monitors.IsDefault || paths.IsDefault)
            throw new ArgumentException("Display monitors and paths are required.", nameof(monitors));

        var pathsBySource = paths.ToLookup(path => path.SourceName, StringComparer.OrdinalIgnoreCase);
        var coincident = monitors.ToLookup(monitor => monitor.Bounds);
        var monitorNames = monitors.Select(monitor => monitor.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (monitorNames.Count != monitors.Length)
            throw ChangedDuringRead("DuplicateMonitorName", paths, monitors);
        var crossViewClone = pathsBySource.Any(group => !monitorNames.Contains(group.Key));
        if (crossViewClone && CheckCrossViewClone(monitors, paths, topology) is { } rejection)
            throw ChangedDuringRead("UnmatchedView", paths, monitors, rejection);

        var duplicateTargets = paths.GroupBy(path => path.TargetKey, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).SelectMany(group => group);
        var conflictingSources = paths.GroupBy(path => path.SourceKey, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.DistinctBy(path => path.SourceName, StringComparer.OrdinalIgnoreCase).Count() > 1)
            .SelectMany(group => group);
        var contradictoryViews = duplicateTargets.Concat(conflictingSources)
            .Select(path => path.SourceName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var numbersByView = new Dictionary<string, int?>(StringComparer.Ordinal);
        foreach (var monitor in monitors)
            numbersByView[monitor.Name.ToUpperInvariant()] = TryParseViewNumber(monitor.Name);
        var collidingNumbers = numbersByView.Values.Where(number => number is { })
            .GroupBy(number => number!.Value).Where(group => group.Count() > 1)
            .Select(group => group.Key).ToArray();
        foreach (var number in collidingNumbers)
            foreach (var view in numbersByView.Where(entry => entry.Value == number).Select(entry => entry.Key).ToArray())
                numbersByView[view] = null;

        var geometry = ImmutableArray.CreateBuilder<WindowsDisplayGeometry>();
        var identities = ImmutableArray.CreateBuilder<WindowsDisplayIdentity>();
        var proof = ImmutableArray.CreateBuilder<ViewProof>();
        foreach (var monitor in monitors)
        {
            var routes = crossViewClone ? paths.ToArray() : pathsBySource[monitor.Name].ToArray();
            if (routes.Length == 0)
                throw ChangedDuringRead("UnmatchedMonitor", paths, monitors);
            if (routes.Any(route => route.SourceBounds is { } bounds && bounds != monitor.Bounds))
                throw ChangedDuringRead("SourceBoundsMismatch", paths, monitors);

            var view = monitor.Name.ToUpperInvariant();
            var distinctSources = routes.Select(route => route.SourceKey.ToUpperInvariant())
                .Distinct(StringComparer.Ordinal).ToArray();
            var members = routes.Select(route =>
                    $"{route.SourceKey.ToUpperInvariant()}={route.TargetKey.ToUpperInvariant()}@{route.Identity?.DevicePath?.ToUpperInvariant()}")
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
            var key = $"{view}|{string.Join(',', members)}";
            SurfaceUnavailableReason? unavailable = contradictoryViews.Contains(view) ||
                    routes.Any(route => !route.TargetAvailable || route.SourceBounds is null)
                ? SurfaceUnavailableReason.UncertainMapping
                : null;

            var width = checked(monitor.Bounds.Right - monitor.Bounds.Left);
            var height = checked(monitor.Bounds.Bottom - monitor.Bounds.Top);
            geometry.Add(new(key, monitor.Bounds, monitor.WorkArea, new PixelSize(width, height),
                monitor.ScalePercent * 96d / 100, monitor.Primary, numbersByView[view], unavailable));

            if (unavailable is null && routes.Length == 1 && distinctSources.Length == 1 &&
                coincident[monitor.Bounds].Count() == 1 && routes[0].Identity is { } identity)
                identities.Add(new(key, identity with { LegacyDeviceName = monitor.Name }, routes[0].FriendlyName));

            proof.Add(new(monitor.Name, routes.Length, distinctSources.Length, key));
        }

        return new(new(geometry.ToImmutable(), identities.ToImmutable()), proof.ToImmutable(), crossViewClone);
    }

    private static int? TryParseViewNumber(string viewName)
    {
        const string prefix = @"\\.\DISPLAY";
        if (viewName.Length <= prefix.Length ||
            !viewName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var suffix = viewName.AsSpan(prefix.Length);
        foreach (var character in suffix)
            if (character is < '0' or > '9')
                return null;

        return int.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number
            : null;
    }

    private static string TargetKey(PathTarget target) =>
        $"{target.Adapter.High:X8}{target.Adapter.Low:X8}:{target.Id:X8}";

    internal static DatabaseComparison CompareStandardDatabase(ImmutableArray<ActivePath> paths,
        Func<DatabaseTopology> query)
    {
        try
        {
            var database = query();
            var targets = paths.Select(path => path.TargetKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return new(database.Id, database.TargetKeys.Length, targets.Count == paths.Length &&
                database.TargetKeys.Length == paths.Length && targets.SetEquals(database.TargetKeys), null);
        }
        catch (Win32Exception error)
        {
            return new(null, null, null, error.NativeErrorCode);
        }
    }

    internal delegate int DatabaseBufferSizesQuery(uint flags, out uint pathCount, out uint modeCount);

    internal delegate int DatabaseTopologyQuery(uint flags, ref uint pathCount, PathInfo[] paths,
        ref uint modeCount, ModeInfo[] modes, out uint currentTopology);

    internal static DatabaseTopology ReadCurrentTopology(bool virtualAware) =>
        ReadCurrentTopology(virtualAware, GetDisplayConfigBufferSizes, QueryDatabaseTopology);

    internal static DatabaseTopology ReadVirtualAwareDatabaseTopology(
        DatabaseBufferSizesQuery getBufferSizes, DatabaseTopologyQuery queryDatabase) =>
        ReadCurrentTopology(virtualAware: true, getBufferSizes, queryDatabase);

    internal static DatabaseTopology ReadCurrentTopology(bool virtualAware,
        DatabaseBufferSizesQuery getBufferSizes, DatabaseTopologyQuery queryDatabase)
    {
        var databaseCurrent = 4u | (virtualAware ? VirtualModeAware : 0u);
        CheckStatus(getBufferSizes(databaseCurrent, out var pathCount, out var modeCount),
            "DatabaseBufferSizes");
        var paths = new PathInfo[Math.Max(pathCount, 1)];
        var modes = new ModeInfo[Math.Max(modeCount, 1)];
        var status = queryDatabase(databaseCurrent, ref pathCount, paths, ref modeCount, modes, out var topology);
        if (status == InsufficientBuffer)
            throw ChangedDuringRead("DatabaseBufferResized");
        CheckStatus(status, nameof(QueryDatabaseTopology));
        return new(topology, [.. paths.Take(checked((int)pathCount)).Select(path => TargetKey(path.Target))]);
    }

    internal static bool SameRoutes(ImmutableArray<ActivePath> first, ImmutableArray<ActivePath> second)
    {
        if (first.Length != second.Length)
            return false;
        for (var index = 0; index < first.Length; index++)
        {
            var route = first[index];
            if (route.Image != second[index].Image)
                route = route with { Image = second[index].Image };
            if (route != second[index])
                return false;
        }
        return true;
    }

    internal static DesktopImage? ReadDesktopImage(PathInfo path, ReadOnlySpan<ModeInfo> modes)
    {
        var index = (ushort)path.Target.ModeIndex;
        if ((path.Flags & VirtualMode) == 0 || index == ushort.MaxValue || index >= modes.Length ||
            modes[index].InfoType != DesktopImageType)
            return null;
        var mode = modes[index];
        var matchesSource = mode.Adapter == path.Source.Adapter && mode.Id == path.Source.Id;
        var matchesTarget = mode.Adapter == path.Target.Adapter && mode.Id == path.Target.Id;
        if (!matchesSource && !matchesTarget)
            return null;
        return new(mode.PathSourceWidth, mode.PathSourceHeight, mode.DesktopImageRegion.Edges,
            mode.DesktopImageClip.Edges, matchesSource, matchesTarget);
    }

    private static ImmutableArray<ActivePath> ReadPaths(CancellationToken cancellationToken, bool diagnostics)
    {
        CheckStatus(GetDisplayConfigBufferSizes(ActiveVirtualPaths, out var pathCount, out var modeCount),
            nameof(GetDisplayConfigBufferSizes));
        // QueryDisplayConfig requires non-null buffers even when there are no active paths.
        var paths = new PathInfo[Math.Max(pathCount, 1)];
        var modes = new ModeInfo[Math.Max(modeCount, 1)];
        var status = QueryDisplayConfig(ActiveVirtualPaths, ref pathCount, paths, ref modeCount, modes, 0);
        if (status == InsufficientBuffer)
            throw ChangedDuringRead("BufferResized");
        CheckStatus(status, nameof(QueryDisplayConfig));

        var result = ImmutableArray.CreateBuilder<ActivePath>(checked((int)pathCount));
        for (var i = 0; i < pathCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = paths[i];
            var source = new SourceName { Header = Header<SourceName>(GetSourceName, path.Source.Adapter, path.Source.Id) };
            CheckStatus(DisplayConfigGetDeviceInfo(ref source), "DisplayConfigGetDeviceInfo (source name)");
            if (string.IsNullOrWhiteSpace(source.Name))
                throw ChangedDuringRead("EmptySourceName");

            var target = new TargetName { Header = Header<TargetName>(GetTargetName, path.Target.Adapter, path.Target.Id) };
            var targetAvailable = path.Target.Available != 0;
            var hasTargetName = targetAvailable && DisplayConfigGetDeviceInfo(ref target) == 0;
            var hasEdid = hasTargetName && (target.Flags & EdidIdsValid) != 0;
            var identity = hasTargetName ? new MonitorIdentityEvidence(NonBlank(target.DevicePath),
                hasEdid ? $"{target.Manufacturer:X4}" : null, hasEdid ? $"{target.Product:X4}" : null,
                Connector: $"{target.OutputTechnology:X8}:{target.ConnectorInstance}") : null;
            var sourceKey = $"{path.Source.Adapter.High:X8}{path.Source.Adapter.Low:X8}:{path.Source.Id:X8}";
            var targetKey = TargetKey(path.Target);
            var virtualMode = (path.Flags & VirtualMode) != 0;
            var index = virtualMode ? path.Source.ModeIndex >> 16 : path.Source.ModeIndex;
            var missingMode = index == (virtualMode ? ushort.MaxValue : uint.MaxValue);
            WindowsPixelEdges? sourceBounds = null;
            if (!missingMode)
            {
                if (index >= modeCount || modes[index].InfoType != SourceModeType)
                    throw ChangedDuringRead("InvalidSourceMode");
                if (modes[index].Adapter != path.Source.Adapter || modes[index].Id != path.Source.Id)
                    throw ChangedDuringRead("SourceModeOwnerMismatch");
                var mode = modes[index];
                sourceBounds = new(mode.X, mode.Y, checked(mode.X + (int)mode.Width), checked(mode.Y + (int)mode.Height));
            }

            result.Add(new(source.Name, sourceKey, targetKey, sourceBounds, targetAvailable, identity,
                hasTargetName ? NonBlank(target.FriendlyName) : null, virtualMode,
                diagnostics ? ReadDesktopImage(path, modes.AsSpan(0, checked((int)modeCount))) : null));
        }

        return [.. result.OrderBy(path => path.SourceName, StringComparer.Ordinal)
            .ThenBy(path => path.SourceKey, StringComparer.Ordinal)
            .ThenBy(path => path.TargetKey, StringComparer.Ordinal)];
    }

    private static ImmutableArray<DesktopMonitor> ReadMonitors(HashSet<string> sourceNames)
    {
        var monitors = ImmutableArray.CreateBuilder<DesktopMonitor>();
        Win32Exception? failure = null;
        var completed = EnumDisplayMonitors(0, 0, (monitor, _, _, _) =>
        {
            var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfoW(monitor, ref info))
            {
                failure = LastError(nameof(GetMonitorInfoW));
                return false;
            }

            // Classic mirror drivers can report pseudo-monitors with no active CCD source.
            if (!sourceNames.Contains(info.DeviceName))
                return true;

            var scaleStatus = GetScaleFactorForMonitor(monitor, out var percent);
            if (scaleStatus != 0 || percent <= 0)
            {
                failure = NativeFailure(scaleStatus, new(nameof(GetScaleFactorForMonitor)));
                return false;
            }

            monitors.Add(new(info.DeviceName, info.Bounds.Edges, info.WorkArea.Edges, percent, (info.Flags & 1) != 0));
            return true;
        }, 0);
        if (!completed)
            throw failure ?? LastError(nameof(EnumDisplayMonitors));
        return monitors.ToImmutable();
    }

    private static DeviceHeader Header<T>(uint type, AdapterId adapter, uint id) where T : struct =>
        new() { Type = type, Size = (uint)Marshal.SizeOf<T>(), Adapter = adapter, Id = id };

    private static string? NonBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static void CheckStatus(int code, string operation)
    {
        if (code != 0)
            throw NativeFailure(code, new(operation));
    }

    private static Win32Exception LastError(string operation)
    {
        var code = Marshal.GetLastWin32Error();
        return NativeFailure(code, new(operation));
    }

    private static Win32Exception NativeFailure(int code, ReadFailure detail)
    {
        var error = new Win32Exception(code, $"{detail.Operation} failed ({code}): {new Win32Exception(code).Message}");
        error.Data[typeof(ReadFailure)] = detail;
        return error;
    }

    private static Win32Exception ChangedDuringRead(string operation,
        ImmutableArray<ActivePath> paths = default, ImmutableArray<DesktopMonitor> monitors = default,
        CloneRejection? rejection = null) =>
        NativeFailure(Retry, paths.IsDefault ? new(operation) : new(operation, paths.Length,
            paths.DistinctBy(path => path.SourceKey, StringComparer.OrdinalIgnoreCase).Count(),
            paths.DistinctBy(path => path.SourceName, StringComparer.OrdinalIgnoreCase).Count(),
            monitors.Length, paths.Count(path => path.SourceBounds is null), rejection));
}
