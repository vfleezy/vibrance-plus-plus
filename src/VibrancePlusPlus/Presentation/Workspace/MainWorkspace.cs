using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using VibrancePlusPlus.Domain.Catalogue;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Domain.Configuration;
using VibrancePlusPlus.Foundations;
using VibrancePlusPlus.Infrastructure.Storage;
using VibrancePlusPlus.Localisation;
using VibrancePlusPlus.Presentation.Monitors;

namespace VibrancePlusPlus.Presentation.Workspace;

public sealed class MainWorkspace : ObservableNode, IDisposable
{
    private readonly UserPreferences _settings;
    private readonly PreferenceWriter _writer;
    private readonly CatalogueStore _catalogue;
    private readonly OutputDirector _output;

    private CatalogueEntry? _current;
    private bool _previewOn = true;
    private bool _finished;

    public MainWorkspace(UserPreferences settings, PreferenceWriter writer, MonitorBoard displays)
    {
        _settings = settings;
        _writer = writer;

        _catalogue = new CatalogueStore(settings, writer);
        _output = new OutputDirector(settings, displays);

        _catalogue.Mutated += (_, _) =>
        {
            Notify(nameof(AnyEntries));
            Notify(nameof(NoEntries));
            Resolve();
        };

        _catalogue.Touched += (_, _) => Resolve();
        _output.WatchChanged += (_, _) => Resolve();
        _output.PropertyChanged += OutputMoved;
        BaseTint.PropertyChanged += BaseMoved;

        AddCommand = new RelayAction(BrowseForBinary);
        DeleteCommand = new RelayAction(subject => Remove(subject as CatalogueEntry));
        PickEntryCommand = new RelayAction(subject => Current = subject as CatalogueEntry);
        DismissCommand = new RelayAction(() => Current = null);
        ResetCommand = new RelayAction(() => WorkingTint.Clear());

        Resolve();
    }

    public ObservableCollection<CatalogueEntry> Entries => _catalogue.Entries;

    public event EventHandler? EntryOpened;

    public RelayAction AddCommand { get; }
    public RelayAction DeleteCommand { get; }
    public RelayAction PickEntryCommand { get; }
    public RelayAction DismissCommand { get; }
    public RelayAction ResetCommand { get; }

    public ColourRecipe BaseTint => _settings.Base;

    public CatalogueEntry? Current
    {
        get => _current;
        set
        {
            if (ReferenceEquals(_current, value)) return;

            if (_current is not null) _current.Picked = false;

            _current = value;

            if (_current is not null) _current.Picked = true;

            Notify();
            Notify(nameof(HasPick));
            Notify(nameof(NoPick));
            Notify(nameof(CanDeleteCurrent));
            Notify(nameof(WorkingTint));
            Resolve();
        }
    }

    public bool HasPick => _current is not null;

    public bool NoPick => _current is null;

    public bool CanDeleteCurrent => _current is { IsDefault: false };

    public ColourRecipe WorkingTint => _current?.Tint ?? BaseTint;

    public bool PreviewOn
    {
        get => _previewOn;
        set
        {
            if (!Assign(ref _previewOn, value)) return;

            Resolve();
        }
    }

    public bool DesktopOn
    {
        get => _settings.DesktopOn;
        set
        {
            if (_settings.DesktopOn == value) return;

            _settings.DesktopOn = value;
            _writer.Queue();
            Notify();
            Resolve();
        }
    }

    public bool AnyEntries => Entries.Count > 0;

    public bool NoEntries => Entries.Count == 0;

    public bool EngineReady => _output.Usable;

    public string EngineMessage => _output.Fault;

    public OutputState Phase => _output.Phase;

    public string PhaseText => _output.PhaseText;

    public string PhaseDetail => _output.PhaseDetail;

    public void Resolve() => _output.Reapply(Entries, _current, _previewOn, _settings.DesktopOn);

    public void Refresh() => Resolve();

    public void NotifyLanguage() => _output.NotifyLanguage();

    private void OutputMoved(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(OutputDirector.Phase)
            or nameof(OutputDirector.PhaseText)
            or nameof(OutputDirector.PhaseDetail))
            Notify(e.PropertyName);
    }

    private void BaseMoved(object? sender, PropertyChangedEventArgs e)
    {
        _writer.Queue();
        Resolve();
    }

    private void BrowseForBinary()
    {
        var dialog = new OpenFileDialog
        {
            Title = StringLibrary.Current["DialogPick"],
            Filter = StringLibrary.Current["DialogFilter"],
            CheckFileExists = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        };

        if (dialog.ShowDialog() == true) AddFromPath(dialog.FileName);
    }

    public void AddFromPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;

        CatalogueEntry? duplicate = _catalogue.Match(path);

        if (duplicate is not null)
        {
            Current = duplicate;

            Announce(
                StringLibrary.Current.Format("DialogDupBody", duplicate.Title, duplicate.BinaryName),
                StringLibrary.Current["DialogDupHead"],
                MessageBoxImage.Information);

            EntryOpened?.Invoke(this, EventArgs.Empty);
            return;
        }

        Current = _catalogue.Attach(path);
        EntryOpened?.Invoke(this, EventArgs.Empty);
    }

    private void Remove(CatalogueEntry? subject)
    {
        if (subject is null || subject.IsDefault) return;

        string text = StringLibrary.Current.Format("DialogDelBody", subject.Title);
        string caption = StringLibrary.Current["DialogDelHead"];
        Window? owner = Application.Current?.MainWindow;

        MessageBoxResult answer = owner is null
            ? MessageBox.Show(
                text,
                caption,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No,
                StringLibrary.Current.DialogOptions)
            : MessageBox.Show(
                owner,
                text,
                caption,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No,
                StringLibrary.Current.DialogOptions);

        if (answer != MessageBoxResult.Yes) return;

        if (ReferenceEquals(subject, _current)) Current = null;

        _catalogue.Detach(subject);
    }

    private static void Announce(string text, string caption, MessageBoxImage icon) =>
        MessageBox.Show(
            text,
            caption,
            MessageBoxButton.OK,
            icon,
            MessageBoxResult.OK,
            StringLibrary.Current.DialogOptions);

    public void SaveNow() => _writer.Flush();

    public void Dispose()
    {
        if (_finished) return;

        _finished = true;

        BaseTint.PropertyChanged -= BaseMoved;
        _output.PropertyChanged -= OutputMoved;

        SaveNow();
        _catalogue.Dispose();
        _output.Dispose();
    }
}
