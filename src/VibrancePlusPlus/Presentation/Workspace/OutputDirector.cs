using System;
using System.Collections.Generic;
using System.Linq;
using VibrancePlusPlus.Domain.Catalogue;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Domain.Configuration;
using VibrancePlusPlus.Foundations;
using VibrancePlusPlus.Infrastructure.Runtime;
using VibrancePlusPlus.Localisation;
using VibrancePlusPlus.Presentation.Monitors;

namespace VibrancePlusPlus.Presentation.Workspace;

public enum OutputState
{
    Empty,
    NoEngine,
    Off,
    Preview,
    Live,
    Desktop,
    DisplayOff,
    Waiting,
}

public sealed class OutputDirector : ObservableNode, IDisposable
{
    private readonly UserPreferences _settings;
    private readonly MonitorBoard _displays;
    private readonly ColourPipeline _pipeline;
    private readonly FocusObserver _observer;

    private OutputState _phase = OutputState.Empty;
    private string? _keyNote;
    private string? _freeNote;
    private bool _finished;

    public OutputDirector(UserPreferences settings, MonitorBoard displays)
    {
        _settings = settings;
        _displays = displays;

        _pipeline = new ColourPipeline();
        _observer = new FocusObserver();
        _observer.Changed += (_, _) => WatchChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? WatchChanged;

    public bool Usable => _pipeline.Usable;

    public string Fault => _pipeline.Fault ?? "";

    public OutputState Phase
    {
        get => _phase;
        private set
        {
            if (Assign(ref _phase, value)) Notify(nameof(PhaseText));
        }
    }

    public string PhaseText => StringLibrary.Current[_phase switch
    {
        OutputState.NoEngine => "StateNoEngine",
        OutputState.Off => "StateOff",
        OutputState.Preview => "StatePreview",
        OutputState.Live => "StateLive",
        OutputState.Desktop => "StateDesktop",
        OutputState.DisplayOff => "StateDisplayOff",
        OutputState.Waiting => "StateWaiting",
        _ => "StateEmpty",
    }];

    public string PhaseDetail => _keyNote is not null
        ? StringLibrary.Current[_keyNote]
        : _freeNote ?? "";

    public void Reapply(
        ICollection<CatalogueEntry> entries,
        CatalogueEntry? preview,
        bool previewOn,
        bool desktopOn)
    {
        if (_finished) return;

        CatalogueEntry? live = null;
        ColourRecipe? target = null;
        OutputState phase;
        string? keyNote = null;
        string? freeNote = null;

        if (!Usable)
        {
            phase = OutputState.NoEngine;
            freeNote = Fault;
        }
        else if (!_settings.GlobalOn)
        {
            phase = OutputState.Off;
            keyNote = "StateOffNote";
        }
        else if (previewOn && preview is not null)
        {
            target = preview.Tint;
            phase = OutputState.Preview;
            freeNote = preview.Title;
        }
        else
        {
            MonitorTint display = _displays.TintUnderCursor();

            if (display.Muted)
            {
                phase = OutputState.DisplayOff;
            }
            else
            {
                live = Focused(entries);

                if (live is not null)
                {
                    target = live.Tint;
                    phase = OutputState.Live;
                    freeNote = live.Title + " (" + live.BinaryName + ")";
                }
                else if (desktopOn && display.Custom is { } custom && !custom.AtRest)
                {
                    target = custom;
                    phase = OutputState.Desktop;
                }
                else if (desktopOn && !_settings.Base.AtRest)
                {
                    target = _settings.Base;
                    phase = OutputState.Desktop;
                }
                else
                {
                    phase = entries.Count > 0 ? OutputState.Waiting : OutputState.Empty;
                }
            }
        }

        foreach (CatalogueEntry entry in entries)
            entry.Live = ReferenceEquals(entry, live);

        Phase = phase;
        _keyNote = keyNote;
        _freeNote = freeNote;

        Notify(nameof(PhaseDetail));

        _pipeline.Target(target?.ToColourGrid() ?? ColourGrid.Empty);
    }

    private CatalogueEntry? Focused(ICollection<CatalogueEntry> entries)
    {
        string? foreground = _observer.ForegroundBinary;

        if (!string.IsNullOrEmpty(foreground))
        {
            CatalogueEntry? inFront = entries.FirstOrDefault(entry =>
                entry.On && entry.MatchToken == foreground);

            if (inFront is not null) return inFront;
        }

        return entries.FirstOrDefault(entry =>
            entry.On &&
            entry.Trigger == TriggerPolicy.Running &&
            _observer.Running(entry.MatchToken));
    }

    public void NotifyLanguage()
    {
        Notify(nameof(PhaseText));
        Notify(nameof(PhaseDetail));
    }

    public void Dispose()
    {
        if (_finished) return;

        _finished = true;
        _observer.Dispose();
        _pipeline.Dispose();
    }
}
