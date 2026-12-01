using System;
using System.Runtime.InteropServices;
using System.Text;

namespace VibrancePlusPlus.Infrastructure.Platform;

internal static class ProcessApi
{
    internal const uint LimitedQuery = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(
        uint access,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
        uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(
        IntPtr process,
        uint flags,
        StringBuilder imagePath,
        ref uint size);

    internal static IntPtr Open(
        uint access,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
        uint processId)
        => OpenProcess(access, inheritHandle, processId);

    internal static bool Close(IntPtr handle) => CloseHandle(handle);

    internal static bool ImagePath(IntPtr process, uint flags, StringBuilder imagePath, ref uint size)
        => QueryFullProcessImageName(process, flags, imagePath, ref size);
}
