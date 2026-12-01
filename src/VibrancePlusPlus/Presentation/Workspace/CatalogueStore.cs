using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using VibrancePlusPlus.Domain.Catalogue;
using VibrancePlusPlus.Domain.Configuration;
using VibrancePlusPlus.Infrastructure.Runtime;
using VibrancePlusPlus.Infrastructure.Storage;

namespace VibrancePlusPlus.Presentation.Workspace;

public sealed class CatalogueStore : IDisposable
{
    private readonly UserPreferences _settings;
    private readonly PreferenceWriter _writer;

    private bool _finished;

    public CatalogueStore(UserPreferences settings, PreferenceWriter writer)
    {
        _settings = settings;
        _writer = writer;

        DefaultProfile.Ensure(_settings);

        Entries = new ObservableCollection<CatalogueEntry>(_settings.Entries);

        foreach (CatalogueEntry entry in Entries)
        {
            entry.Glyph = entry.IsDefault
                ? IconReader.Grab(Environment.ProcessPath ?? "")
                : IconReader.Grab(entry.BinaryPath);
            Subscribe(entry);
        }

        Entries.CollectionChanged += CollectionAltered;
        _writer.Queue();
    }

    public ObservableCollection<CatalogueEntry> Entries { get; }

    public event EventHandler? Mutated;

    public event EventHandler? Touched;

    public CatalogueEntry? Match(string binaryPath)
    {
        string token = Path.GetFileName(binaryPath).ToLowerInvariant();

        return Entries.FirstOrDefault(entry => !entry.IsDefault && entry.MatchToken == token);
    }

    public CatalogueEntry Attach(string binaryPath)
    {
        var created = new CatalogueEntry
        {
            Title = IconReader.FriendlyName(binaryPath),
            BinaryPath = binaryPath,
            Glyph = IconReader.Grab(binaryPath),
        };

        created.Tint.Vividness = 75;

        Entries.Add(created);
        return created;
    }

    public void Detach(CatalogueEntry entry)
    {
        if (entry.IsDefault) return;

        Entries.Remove(entry);
    }

    private void CollectionAltered(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
            foreach (CatalogueEntry entry in e.OldItems) Unsubscribe(entry);

        if (e.NewItems is not null)
            foreach (CatalogueEntry entry in e.NewItems) Subscribe(entry);

        _settings.Entries = Entries.ToList();
        _writer.Queue();

        Mutated?.Invoke(this, EventArgs.Empty);
    }

    private void Subscribe(CatalogueEntry entry)
    {
        entry.PropertyChanged += EntryMoved;
        entry.Tint.PropertyChanged += TintMoved;
    }

    private void Unsubscribe(CatalogueEntry entry)
    {
        entry.PropertyChanged -= EntryMoved;
        entry.Tint.PropertyChanged -= TintMoved;
    }

    private void EntryMoved(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CatalogueEntry.Picked)
            or nameof(CatalogueEntry.Live)
            or nameof(CatalogueEntry.Glyph))
            return;

        _writer.Queue();
        Touched?.Invoke(this, EventArgs.Empty);
    }

    private void TintMoved(object? sender, PropertyChangedEventArgs e)
    {
        _writer.Queue();
        Touched?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_finished) return;

        _finished = true;
        Entries.CollectionChanged -= CollectionAltered;

        foreach (CatalogueEntry entry in Entries) Unsubscribe(entry);
    }
}
