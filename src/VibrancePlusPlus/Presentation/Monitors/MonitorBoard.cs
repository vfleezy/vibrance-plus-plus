using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Threading;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Domain.Configuration;
using VibrancePlusPlus.Domain.Display;
using VibrancePlusPlus.Foundations;
using VibrancePlusPlus.Infrastructure.Platform;
using VibrancePlusPlus.Infrastructure.Storage;
using VibrancePlusPlus.Localisation;

namespace VibrancePlusPlus.Presentation.Monitors;

public readonly record struct MonitorTint(bool Muted, ColourRecipe? Custom);

public sealed class MonitorBoard : ObservableNode, IDisposable
{
    public const double StageWidth = 620;
    public const double StageHeight = 300;

    private const double Inset = 14;
    private const double Gap = 8;

    private readonly UserPreferences _settings;
    private readonly PreferenceWriter _writer;
    private readonly Func<IReadOnlyList<DisplayTopology.Display>> _screens;
    private readonly Func<string?> _cursor;
    private readonly DispatcherTimer _watch;
    private readonly List<MonitorProfile> _hooked = new();

    private MonitorProfile? _selected;
    private string? _cursorNow;
    private bool _quiet;

    public MonitorBoard(
        UserPreferences settings,
        PreferenceWriter writer,
        Func<IReadOnlyList<DisplayTopology.Display>>? screens = null,
        Func<string?>? cursor = null)
    {
        _settings = settings;
        _writer = writer;
        _screens = screens ?? DisplayTopology.Read;
        _cursor = cursor ?? DisplayTopology.CursorDisplay;

        _cursorNow = _cursor();

        _watch = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(400),
        };

        _watch.Tick += (_, _) => WatchCursor();
        _watch.Start();

        Monitors = new ObservableCollection<MonitorProfile>();

        ReloadCommand = new RelayAction(Reload);
        SelectCommand = new RelayAction(subject => Selected = subject as MonitorProfile);
        ResetTintCommand = new RelayAction(ResetTint);

        Reload();
    }

    public ObservableCollection<MonitorProfile> Monitors { get; }

    public RelayAction ReloadCommand { get; }
    public RelayAction SelectCommand { get; }
    public RelayAction ResetTintCommand { get; }

    public event EventHandler? Changed;

    public bool HasDisplays => Monitors.Count > 0;

    public bool NoDisplays => Monitors.Count == 0;

    public string CountText => StringLibrary.Current.Format(
        "ManageSummary", Monitors.Count(profile => profile.Custom), Monitors.Count);

    public MonitorProfile? Selected
    {
        get => _selected;
        set
        {
            if (ReferenceEquals(_selected, value)) return;

            _selected = value;

            Notify();
            Notify(nameof(HasSelection));
            Notify(nameof(NoSelection));
        }
    }

    public bool HasSelection => _selected is not null;

    public bool NoSelection => _selected is null;

    public void Reload()
    {
        IReadOnlyList<DisplayTopology.Display> screens = _screens();

        foreach (MonitorProfile profile in _hooked)
        {
            profile.PropertyChanged -= ProfileTouched;
            profile.Recipe.PropertyChanged -= RecipeMoved;
        }

        _hooked.Clear();
        Monitors.Clear();

        if (screens.Count > 0)
        {
            Arrange(screens);
        }
        else
        {
            Selected = null;
        }

        Notify(nameof(HasDisplays));
        Notify(nameof(NoDisplays));
        Notify(nameof(CountText));

        Publish();
    }

    private void WatchCursor()
    {
        string? now = _cursor();

        if (string.Equals(now, _cursorNow, StringComparison.OrdinalIgnoreCase)) return;

        _cursorNow = now;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Publish()
    {
        _writer.Queue();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Arrange(IReadOnlyList<DisplayTopology.Display> screens)
    {
        int left = screens.Min(screen => screen.X);
        int top = screens.Min(screen => screen.Y);
        int right = screens.Max(screen => screen.X + screen.Width);
        int bottom = screens.Max(screen => screen.Y + screen.Height);

        double spanX = Math.Max(1, right - left);
        double spanY = Math.Max(1, bottom - top);

        double scale = Math.Min(
            (StageWidth - Inset * 2) / spanX,
            (StageHeight - Inset * 2) / spanY);

        double paintedWidth = spanX * scale;
        double paintedHeight = spanY * scale;

        double originX = (StageWidth - paintedWidth) / 2;
        double originY = (StageHeight - paintedHeight) / 2;

        foreach (DisplayTopology.Display screen in screens)
        {
            MonitorProfile profile = Attach(screen);

            profile.Primary = screen.Primary;
            profile.PixelsWide = screen.Width;
            profile.PixelsTall = screen.Height;

            profile.TileLeft = originX + (screen.X - left) * scale + Gap / 2;
            profile.TileTop = originY + (screen.Y - top) * scale + Gap / 2;
            profile.TileWidth = Math.Max(64, screen.Width * scale - Gap);
            profile.TileHeight = Math.Max(52, screen.Height * scale - Gap);

            Monitors.Add(profile);
            profile.PropertyChanged += ProfileTouched;
            profile.Recipe.PropertyChanged += RecipeMoved;
            _hooked.Add(profile);

            if (_selected is null || _selected.Id == profile.Id) Selected = profile;
        }

        if (_selected is null || !Monitors.Contains(_selected))
            Selected = Monitors.FirstOrDefault();

        _writer.Queue();
    }

    private MonitorProfile Attach(DisplayTopology.Display screen)
    {
        MonitorProfile? stored = _settings.Monitors
            .FirstOrDefault(profile => string.Equals(profile.Id, screen.Id, StringComparison.OrdinalIgnoreCase));

        if (stored is null)
        {
            stored = new MonitorProfile { Id = screen.Id };
            _settings.Monitors.Add(stored);
        }

        stored.Name = screen.Name;
        return stored;
    }

    public MonitorTint TintUnderCursor()
    {
        string? cursor = _cursor();

        if (cursor is null) return default;

        MonitorProfile? profile = Monitors
            .FirstOrDefault(candidate => string.Equals(candidate.Id, cursor, StringComparison.OrdinalIgnoreCase));

        if (profile is null) return default;

        return profile.Enabled
            ? new MonitorTint(false, profile.Custom ? profile.Recipe : null)
            : new MonitorTint(true, null);
    }

    public void EnableAll()
    {
        foreach (MonitorProfile profile in Monitors) profile.Enabled = true;

        Publish();
    }

    public void NotifyLanguage() => Notify(nameof(CountText));

    public void CustomiseOnly(MonitorProfile? subject)
    {
        if (subject is null) return;

        foreach (MonitorProfile profile in Monitors)
        {
            profile.Enabled = ReferenceEquals(profile, subject);
            profile.Custom = ReferenceEquals(profile, subject);
        }

        Selected = subject;

        Notify(nameof(CountText));
        Publish();
    }

    public void Toggle(MonitorProfile? subject)
    {
        if (subject is null) return;

        subject.Enabled = !subject.Enabled;

        if (subject.Enabled) Selected = subject;

        Publish();
    }

    private void ProfileTouched(object? sender, PropertyChangedEventArgs e)
    {
        Notify(nameof(CountText));
        Publish();
    }

    private void ResetTint()
    {
        if (_selected is null) return;

        _quiet = true;
        _selected.Recipe.Clear();
        _quiet = false;

        _selected.Custom = false;
        Notify(nameof(CountText));
        Publish();
    }

    private void RecipeMoved(object? sender, PropertyChangedEventArgs e)
    {
        if (_quiet) return;

        MonitorProfile? owner = _hooked
            .FirstOrDefault(profile => ReferenceEquals(profile.Recipe, sender));

        if (owner is not null && !owner.Custom) owner.Custom = true;

        Notify(nameof(CountText));
        Publish();
    }

    public void Dispose() => _watch.Stop();
}
