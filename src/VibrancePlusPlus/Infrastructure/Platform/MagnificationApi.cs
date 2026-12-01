using System;
using System.Runtime.InteropServices;

namespace VibrancePlusPlus.Infrastructure.Platform;

internal static class MagnificationApi
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct ColourEffect
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 25)]
        public float[] Grid;
    }

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MagInitialize();

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MagUninitialize();

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MagSetFullscreenColorEffect(ref ColourEffect effect);

    internal static bool Initialize() => MagInitialize();

    internal static bool Shutdown() => MagUninitialize();

    internal static bool Apply(ref ColourEffect effect) => MagSetFullscreenColorEffect(ref effect);
}
