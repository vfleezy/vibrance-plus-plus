using System;
using System.Runtime.InteropServices;

namespace VibrancePlusPlus.Infrastructure.Platform;

internal static class IconApi
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int PrivateExtractIcons(
        string fileName,
        int index,
        int width,
        int height,
        IntPtr[] icons,
        int[] ids,
        int count,
        uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);

    internal static int Extract(
        string fileName,
        int index,
        int width,
        int height,
        IntPtr[] icons,
        int[] ids,
        int count,
        uint flags)
        => PrivateExtractIcons(fileName, index, width, height, icons, ids, count, flags);

    internal static bool Release(IntPtr icon) => DestroyIcon(icon);
}
