using System;
using System.Runtime.InteropServices;

namespace VibrancePlusPlus.Infrastructure.Platform;

internal static class WindowMonitorApi
{
    internal const uint Foreground = 0x0003;
    internal const uint OutOfContext = 0x0000;
    internal const uint SkipOwnProcess = 0x0002;

    internal delegate void EventCallback(
        IntPtr hook,
        uint kind,
        IntPtr window,
        int objectId,
        int childId,
        uint thread,
        uint time);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWinEventHook(
        uint eventMin,
        uint eventMax,
        IntPtr module,
        EventCallback callback,
        uint processId,
        uint threadId,
        uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    internal static IntPtr Hook(
        uint eventMin,
        uint eventMax,
        IntPtr module,
        EventCallback callback,
        uint processId,
        uint threadId,
        uint flags)
        => SetWinEventHook(eventMin, eventMax, module, callback, processId, threadId, flags);

    internal static void Unhook(IntPtr hook) => UnhookWinEvent(hook);

    internal static IntPtr ForegroundWindow() => GetForegroundWindow();

    internal static uint ThreadOfWindow(IntPtr window, out uint processId)
        => GetWindowThreadProcessId(window, out processId);
}
