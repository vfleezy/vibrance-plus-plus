using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VibrancePlusPlus.Infrastructure.Platform;

public static class DisplayTopology
{
    private const uint NearestToPoint = 0x00000002;
    private const uint PrimaryMonitor = 0x00000001;

    public readonly record struct Display(
        string Id,
        string Name,
        int X,
        int Y,
        int Width,
        int Height,
        bool Primary);

    private delegate bool MonitorWalker(IntPtr monitor, IntPtr context, ref Bounds bounds, IntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public Bounds Screen;
        public Bounds Workspace;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Device;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DeviceInfo
    {
        public int Size;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;

        public uint State;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string InterfaceName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(
        IntPtr context, IntPtr clip, MonitorWalker walker, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(
        string? adapter, uint index, ref DeviceInfo info, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(Point point, uint flags);

    public static IReadOnlyList<Display> Read()
    {
        var found = new List<Display>();

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr hdc, ref Bounds bounds, IntPtr data) =>
        {
            if (TryDescribe(monitor, found.Count + 1, out Display display))
                found.Add(display);

            return true;
        }, IntPtr.Zero);

        return found;
    }

    public static string? CursorDisplay()
    {
        if (!GetCursorPos(out Point cursor)) return null;

        IntPtr monitor = MonitorFromPoint(cursor, NearestToPoint);

        if (monitor == IntPtr.Zero) return null;

        MonitorInfo info = default;
        info.Size = Marshal.SizeOf<MonitorInfo>();

        return GetMonitorInfo(monitor, ref info) ? info.Device : null;
    }

    private static bool TryDescribe(IntPtr monitor, int ordinal, out Display display)
    {
        display = default;

        MonitorInfo info = default;
        info.Size = Marshal.SizeOf<MonitorInfo>();

        if (!GetMonitorInfo(monitor, ref info)) return false;
        if (string.IsNullOrEmpty(info.Device)) return false;

        bool primary = (info.Flags & PrimaryMonitor) == PrimaryMonitor;

        display = new Display(
            info.Device,
            ResolveName(info.Device, ordinal),
            info.Screen.Left,
            info.Screen.Top,
            info.Screen.Right - info.Screen.Left,
            info.Screen.Bottom - info.Screen.Top,
            primary);

        return true;
    }

    private static string ResolveName(string adapter, int ordinal)
    {
        DeviceInfo device = default;
        device.Size = Marshal.SizeOf<DeviceInfo>();

        if (EnumDisplayDevices(adapter, 0, ref device, 0) &&
            !string.IsNullOrWhiteSpace(device.DeviceString) &&
            !device.DeviceString.StartsWith("Generic", StringComparison.OrdinalIgnoreCase))
            return device.DeviceString.Trim();

        return "Display " + ordinal;
    }
}
