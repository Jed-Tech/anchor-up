using System.Collections.Immutable;
using System.ComponentModel;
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

    internal sealed record ActivePath(string SourceName, string TargetKey, WindowsPixelEdges? SourceBounds,
        ushort? CloneGroup, MonitorIdentityEvidence? Identity, string? FriendlyName);

    internal static WindowsDisplayObservations Read(CancellationToken cancellationToken)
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
                    var paths = ReadPaths(cancellationToken);
                    var monitors = ReadMonitors(paths.Select(path => path.SourceName).ToHashSet(StringComparer.OrdinalIgnoreCase));
                    if (!paths.SequenceEqual(ReadPaths(cancellationToken)))
                        throw ChangedDuringRead();
                    return Join(monitors, paths);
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

    internal static WindowsDisplayObservations Join(ImmutableArray<DesktopMonitor> monitors, ImmutableArray<ActivePath> paths)
    {
        var pathsBySource = paths.ToLookup(path => path.SourceName, StringComparer.OrdinalIgnoreCase);
        var cloneGroups = paths.Where(path => path.CloneGroup.HasValue).ToLookup(path => path.CloneGroup!.Value);
        var coincident = monitors.ToLookup(monitor => monitor.Bounds);
        var monitorNames = monitors.Select(monitor => monitor.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (monitorNames.Count != monitors.Length || pathsBySource.Any(group => !monitorNames.Contains(group.Key)))
            throw ChangedDuringRead();

        var geometry = ImmutableArray.CreateBuilder<WindowsDisplayGeometry>();
        var identities = ImmutableArray.CreateBuilder<WindowsDisplayIdentity>();
        foreach (var monitor in monitors)
        {
            var routes = pathsBySource[monitor.Name].ToArray();
            if (routes.Length == 0 || routes.Any(route => route.SourceBounds is { } bounds && bounds != monitor.Bounds))
                throw ChangedDuringRead();

            var mirrorRoutes = routes
                .Concat(routes.Where(route => route.CloneGroup.HasValue).SelectMany(route => cloneGroups[route.CloneGroup!.Value]))
                .Concat(coincident[monitor.Bounds].SelectMany(other => pathsBySource[other.Name]));
            var targets = mirrorRoutes.Select(route => $"{route.TargetKey}@{route.Identity?.DevicePath?.ToUpperInvariant()}")
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
            var key = $"{monitor.Name.ToUpperInvariant()}|{string.Join(',', targets)}";
            var width = checked(monitor.Bounds.Right - monitor.Bounds.Left);
            var height = checked(monitor.Bounds.Bottom - monitor.Bounds.Top);
            geometry.Add(new(key, monitor.Bounds, monitor.WorkArea, new PixelSize(width, height),
                monitor.ScalePercent * 96d / 100, monitor.Primary));

            if (routes.Length == 1 && targets.Length == 1 && coincident[monitor.Bounds].Count() == 1 &&
                routes[0].Identity is { } identity)
                identities.Add(new(key, identity with { LegacyDeviceName = monitor.Name }, routes[0].FriendlyName));
        }

        return new(geometry.ToImmutable(), identities.ToImmutable());
    }

    private static ImmutableArray<ActivePath> ReadPaths(CancellationToken cancellationToken)
    {
        CheckStatus(GetDisplayConfigBufferSizes(ActiveVirtualPaths, out var pathCount, out var modeCount),
            nameof(GetDisplayConfigBufferSizes));
        // QueryDisplayConfig requires non-null buffers even when there are no active paths.
        var paths = new PathInfo[Math.Max(pathCount, 1)];
        var modes = new ModeInfo[Math.Max(modeCount, 1)];
        var status = QueryDisplayConfig(ActiveVirtualPaths, ref pathCount, paths, ref modeCount, modes, 0);
        if (status == InsufficientBuffer)
            throw ChangedDuringRead();
        CheckStatus(status, nameof(QueryDisplayConfig));

        var result = ImmutableArray.CreateBuilder<ActivePath>(checked((int)pathCount));
        for (var i = 0; i < pathCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = paths[i];
            var source = new SourceName { Header = Header<SourceName>(GetSourceName, path.Source.Adapter, path.Source.Id) };
            CheckStatus(DisplayConfigGetDeviceInfo(ref source), "DisplayConfigGetDeviceInfo (source name)");
            if (string.IsNullOrWhiteSpace(source.Name))
                throw ChangedDuringRead();

            var target = new TargetName { Header = Header<TargetName>(GetTargetName, path.Target.Adapter, path.Target.Id) };
            var hasTarget = path.Target.Available != 0 && DisplayConfigGetDeviceInfo(ref target) == 0;
            var hasEdid = hasTarget && (target.Flags & EdidIdsValid) != 0;
            var identity = hasTarget ? new MonitorIdentityEvidence(NonBlank(target.DevicePath),
                hasEdid ? $"{target.Manufacturer:X4}" : null, hasEdid ? $"{target.Product:X4}" : null,
                Connector: $"{target.OutputTechnology:X8}:{target.ConnectorInstance}") : null;
            var targetKey = $"{path.Target.Adapter.High:X8}{path.Target.Adapter.Low:X8}:{path.Target.Id:X8}";
            var virtualMode = (path.Flags & VirtualMode) != 0;
            var index = virtualMode ? path.Source.ModeIndex >> 16 : path.Source.ModeIndex;
            var missingMode = index == (virtualMode ? ushort.MaxValue : uint.MaxValue);
            var cloneId = (ushort)path.Source.ModeIndex;
            ushort? cloneGroup = virtualMode && missingMode && cloneId != ushort.MaxValue ? cloneId : null;
            WindowsPixelEdges? sourceBounds = null;
            if (!missingMode)
            {
                if (index >= modeCount || modes[index].InfoType != SourceModeType ||
                    modes[index].Adapter != path.Source.Adapter || modes[index].Id != path.Source.Id)
                    throw ChangedDuringRead();
                var mode = modes[index];
                sourceBounds = new(mode.X, mode.Y, checked(mode.X + (int)mode.Width), checked(mode.Y + (int)mode.Height));
            }

            result.Add(new(source.Name, targetKey, sourceBounds, cloneGroup, identity,
                hasTarget ? NonBlank(target.FriendlyName) : null));
        }

        return [.. result.OrderBy(path => path.SourceName, StringComparer.Ordinal).ThenBy(path => path.TargetKey, StringComparer.Ordinal)];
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
                failure = new Win32Exception(scaleStatus, $"{nameof(GetScaleFactorForMonitor)} failed for {info.DeviceName} (0x{scaleStatus:X8}).");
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
            throw new Win32Exception(code, $"{operation} failed ({code}): {new Win32Exception(code).Message}");
    }

    private static Win32Exception LastError(string operation)
    {
        var code = Marshal.GetLastWin32Error();
        return new Win32Exception(code, $"{operation} failed ({code}): {new Win32Exception(code).Message}");
    }

    private static Win32Exception ChangedDuringRead() => new(Retry, "The Windows display configuration changed or had no matching desktop geometry.");
}
