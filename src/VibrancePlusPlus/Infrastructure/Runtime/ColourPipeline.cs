using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Infrastructure.Platform;

namespace VibrancePlusPlus.Infrastructure.Runtime;

public sealed class ColourPipeline : IDisposable
{
    private const int FrameMs = 16;

    private readonly Thread _worker;
    private readonly SemaphoreSlim _signal = new(0);
    private readonly TaskCompletionSource _boot = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _gate = new();

    private ColourGrid _shown = ColourGrid.Empty;
    private ColourGrid _target = ColourGrid.Empty;
    private ColourGrid _pushed = ColourGrid.Empty;
    private Job? _job;

    private volatile bool _alive = true;
    private volatile bool _usable;
    private string? _fault;

    public ColourPipeline()
    {
        _worker = new Thread(Work)
        {
            IsBackground = true,
            Name = "VibrancePlusPlus.Colour",
            Priority = ThreadPriority.AboveNormal,
        };

        _worker.SetApartmentState(ApartmentState.STA);
        _worker.Start();
        _boot.Task.Wait(3000);
    }

    public bool Usable => _usable;

    public string? Fault => _fault;

    public void Target(ColourGrid next, int fadeMs = 200)
    {
        lock (_gate)
        {
            if ((_job?.To ?? _target).Equals(next)) return;

            _target = next;
            _job = new Job(_shown, next, Environment.TickCount64, Math.Max(0, fadeMs));
        }

        _signal.Release();
    }

    private void Work()
    {
        try
        {
            _usable = MagnificationApi.Initialize();

            if (!_usable)
                _fault = $"MagInitialize failed (Win32 error {Marshal.GetLastWin32Error()})";
        }
        catch (DllNotFoundException)
        {
            _usable = false;
            _fault = "Magnification.dll not found  Windows 8 or newer is required.";
        }
        catch (Exception ex)
        {
            _usable = false;
            _fault = ex.Message;
        }
        finally
        {
            _boot.TrySetResult();
        }

        if (!_usable) return;

        try
        {
            while (true)
            {
                Job? job;

                lock (_gate)
                {
                    if (!_alive) break;
                    job = _job;
                }

                if (job is null)
                {
                    _signal.Wait();
                    continue;
                }

                float progress = job.Span <= 0
                    ? 1f
                    : Math.Clamp((Environment.TickCount64 - job.Started) / (float)job.Span, 0f, 1f);

                ColourGrid frame = progress >= 1f
                    ? job.To
                    : ColourGrid.Blend(job.From, job.To, progress * (2f - progress));

                lock (_gate) _shown = frame;

                Push(frame);

                if (progress >= 1f)
                {
                    lock (_gate)
                    {
                        if (ReferenceEquals(_job, job)) _job = null;
                    }

                    _signal.Wait();
                }
                else
                {
                    _signal.Wait(FrameMs);
                }
            }
        }
        catch (Exception ex)
        {
            _fault = ex.Message;
        }
        finally
        {
            Reset();
        }
    }

    private void Push(ColourGrid frame)
    {
        if (frame.Equals(_pushed)) return;

        var effect = new MagnificationApi.ColourEffect { Grid = frame.Cells };

        if (MagnificationApi.Apply(ref effect))
            _pushed = frame;
    }

    private void Reset()
    {
        try
        {
            var plain = new MagnificationApi.ColourEffect { Grid = ColourGrid.Empty.Cells };

            MagnificationApi.Apply(ref plain);
            MagnificationApi.Shutdown();
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        if (!_alive) return;

        _alive = false;
        _signal.Release();
        _worker.Join(2000);
        _signal.Dispose();
    }

    private sealed record Job(ColourGrid From, ColourGrid To, long Started, int Span);
}
