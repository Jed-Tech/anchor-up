using System.Runtime.InteropServices;

namespace EveWindowArranger.Windows.Displays;

internal static class WindowsDisplayApi
{
    internal const uint VirtualModeAware = 0x10;
    internal const uint ActiveVirtualPaths = 0x02 | VirtualModeAware;
    internal const uint VirtualMode = 0x08;
    internal const uint SourceModeType = 1;
    internal const uint DesktopImageType = 3;
    internal const uint GetSourceName = 1;
    internal const uint GetTargetName = 2;
    internal const uint EdidIdsValid = 0x04;
    internal const int InsufficientBuffer = 122;
    internal const int Retry = 1237;

    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct AdapterId(uint Low, int High);

    [StructLayout(LayoutKind.Sequential)]
    internal struct PathSource
    {
        internal AdapterId Adapter;
        internal uint Id;
        internal uint ModeIndex;
        internal uint StatusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PathTarget
    {
        internal AdapterId Adapter;
        internal uint Id;
        internal uint ModeIndex;
        internal uint OutputTechnology;
        internal uint Rotation;
        internal uint Scaling;
        internal uint RefreshNumerator;
        internal uint RefreshDenominator;
        internal uint ScanLineOrdering;
        internal int Available;
        internal uint StatusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PathInfo
    {
        internal PathSource Source;
        internal PathTarget Target;
        internal uint Flags;
    }

    [StructLayout(LayoutKind.Explicit, Size = 64)]
    internal struct ModeInfo
    {
        [FieldOffset(0)] internal uint InfoType;
        [FieldOffset(4)] internal uint Id;
        [FieldOffset(8)] internal AdapterId Adapter;
        [FieldOffset(16)] internal uint Width;
        [FieldOffset(20)] internal uint Height;
        [FieldOffset(24)] internal uint PixelFormat;
        [FieldOffset(28)] internal int X;
        [FieldOffset(32)] internal int Y;
        [FieldOffset(16)] internal int PathSourceWidth;
        [FieldOffset(20)] internal int PathSourceHeight;
        [FieldOffset(24)] internal Rect DesktopImageRegion;
        [FieldOffset(40)] internal Rect DesktopImageClip;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DeviceHeader
    {
        internal uint Type;
        internal uint Size;
        internal AdapterId Adapter;
        internal uint Id;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct SourceName
    {
        internal DeviceHeader Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string Name;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct TargetName
    {
        internal DeviceHeader Header;
        internal uint Flags;
        internal uint OutputTechnology;
        internal ushort Manufacturer;
        internal ushort Product;
        internal uint ConnectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] internal string FriendlyName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string DevicePath;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        internal int Left;
        internal int Top;
        internal int Right;
        internal int Bottom;

        internal readonly WindowsPixelEdges Edges => new(Left, Top, Right, Bottom);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct MonitorInfo
    {
        internal uint Size;
        internal Rect Bounds;
        internal Rect WorkArea;
        internal uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string DeviceName;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal delegate bool MonitorCallback(nint monitor, nint dc, nint bounds, nint data);

    [DllImport("user32.dll", SetLastError = true, ExactSpelling = true)]
    internal static extern nint SetThreadDpiAwarenessContext(nint context);

    [DllImport("user32.dll", SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumDisplayMonitors(nint dc, nint bounds, MonitorCallback callback, nint data);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);

    [DllImport("shcore.dll", ExactSpelling = true)]
    internal static extern int GetScaleFactorForMonitor(nint monitor, out int percent);

    [DllImport("user32.dll", ExactSpelling = true)]
    internal static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);

    [DllImport("user32.dll", ExactSpelling = true)]
    internal static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] PathInfo[] paths,
        ref uint modeCount, [Out] ModeInfo[] modes, nint currentTopology);

    [DllImport("user32.dll", EntryPoint = "QueryDisplayConfig", ExactSpelling = true)]
    internal static extern int QueryDatabaseTopology(uint flags, ref uint pathCount, [Out] PathInfo[] paths,
        ref uint modeCount, [Out] ModeInfo[] modes, out uint currentTopology);

    [DllImport("user32.dll", ExactSpelling = true)]
    internal static extern int DisplayConfigGetDeviceInfo(ref SourceName name);

    [DllImport("user32.dll", ExactSpelling = true)]
    internal static extern int DisplayConfigGetDeviceInfo(ref TargetName name);
}
