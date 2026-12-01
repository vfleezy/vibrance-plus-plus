using System;
using System.Windows.Threading;
using VibrancePlusPlus.Domain.Configuration;

namespace VibrancePlusPlus.Infrastructure.Storage;

public sealed class PreferenceWriter
{
    private const int SettleMs = 650;

    private readonly UserPreferences _settings;
    private readonly DispatcherTimer _settle;

    public PreferenceWriter(UserPreferences settings)
    {
        _settings = settings;

        _settle = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(SettleMs),
        };

        _settle.Tick += (_, _) => Flush();
    }

    public void Queue()
    {
        _settle.Stop();
        _settle.Start();
    }

    public void Flush()
    {
        _settle.Stop();
        PreferenceFile.Write(_settings);
    }
}
