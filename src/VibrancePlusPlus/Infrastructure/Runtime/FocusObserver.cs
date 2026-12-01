using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Threading;
using VibrancePlusPlus.Infrastructure.Platform;

namespace VibrancePlusPlus.Infrastructure.Runtime;

public sealed class FocusObserver : IDisposable
{
    private const int PollMs = 1500;

    private readonly WindowMonitorApi.EventCallback _callback;
    private readonly IntPtr _hook;
    private readonly DispatcherTimer _poll;

    private HashSet<string> _running = new(StringComparer.OrdinalIgnoreCase);
    private string? _foreground;
    private bool _closed;

    public FocusObserver()
    {
        _callback = OnForeground;
        _hook = WindowMonitorApi.Hook(
            WindowMonitorApi.Foreground,
            WindowMonitorApi.Foreground,
            IntPtr.Zero,
            _callback,
            0,
            0,
            WindowMonitorApi.OutOfContext | WindowMonitorApi.SkipOwnProcess);

        _poll = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(PollMs),
        };

        _poll.Tick += (_, _) => Poll();
        _poll.Start();

        Poll();
    }

    public event EventHandler? Changed;

    public string? ForegroundBinary => _foreground;

    public bool Running(string binaryName) =>
        !string.IsNullOrEmpty(binaryName) && _running.Contains(binaryName);

    private void OnForeground(
        IntPtr hook,
        uint kind,
        IntPtr window,
        int objectId,
        int childId,
        uint thread,
        uint time)
    {
        if (window == IntPtr.Zero) return;
        if (SyncForeground()) Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Poll()
    {
        bool altered = SyncForeground();
        var live = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (Process process in Process.GetProcesses())
            {
                try { live.Add(process.ProcessName + ".exe"); }
                catch { }
                finally { process.Dispose(); }
            }
        }
        catch
        {
            return;
        }

        if (!live.SetEquals(_running))
        {
            _running = live;
            altered = true;
        }

        if (altered) Changed?.Invoke(this, EventArgs.Empty);
    }

    private bool SyncForeground()
    {
        string? name = ReadForeground();

        if (string.Equals(name, _foreground, StringComparison.OrdinalIgnoreCase)) return false;

        _foreground = name;
        return true;
    }

    private static string? ReadForeground()
    {
        IntPtr window = WindowMonitorApi.ForegroundWindow();

        if (window == IntPtr.Zero) return null;

        WindowMonitorApi.ThreadOfWindow(window, out uint processId);

        if (processId == 0) return null;

        IntPtr handle = ProcessApi.Open(ProcessApi.LimitedQuery, false, processId);

        if (handle != IntPtr.Zero)
        {
            try
            {
                var buffer = new StringBuilder(1024);
                uint length = (uint)buffer.Capacity;

                if (ProcessApi.ImagePath(handle, 0, buffer, ref length))
                    return Path.GetFileName(buffer.ToString(0, (int)length)).ToLowerInvariant();
            }
            finally
            {
                ProcessApi.Close(handle);
            }
        }

        try
        {
            using Process fallback = Process.GetProcessById((int)processId);

            return (fallback.ProcessName + ".exe").ToLowerInvariant();
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (_closed) return;

        _closed = true;
        _poll.Stop();

        if (_hook != IntPtr.Zero) WindowMonitorApi.Unhook(_hook);
    }
}
