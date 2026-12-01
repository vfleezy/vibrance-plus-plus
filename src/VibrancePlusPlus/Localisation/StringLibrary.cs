using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Windows.Data;

namespace VibrancePlusPlus.Localisation;

public sealed class StringLibrary : INotifyPropertyChanged
{
    public const string FallbackLocale = "en";

    private readonly List<LocalePack> _packs;
    private readonly Dictionary<string, LocalePack> _lookup;
    private readonly LocalePack _fallback;
    private LocalePack _current;

    public static StringLibrary Current { get; } = new();

    private StringLibrary()
    {
        _packs = Load();
        _lookup = new Dictionary<string, LocalePack>(StringComparer.OrdinalIgnoreCase);

        foreach (LocalePack pack in _packs)
            _lookup[pack.Locale] = pack;

        _fallback = Find(FallbackLocale) ?? new LocalePack();
        _current = _fallback;
        _current.Selected = true;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? LocaleSwitched;

    public IReadOnlyList<LocalePack> Available => _packs;

    public LocalePack Active => _current;

    public bool Mirrored => _current.Mirrored;

    public System.Windows.MessageBoxOptions DialogOptions => _current.Mirrored
        ? System.Windows.MessageBoxOptions.RtlReading | System.Windows.MessageBoxOptions.RightAlign
        : System.Windows.MessageBoxOptions.None;

    public string this[string key]
    {
        get
        {
            if (_current.Text.TryGetValue(key, out string? translated) &&
                !string.IsNullOrEmpty(translated))
                return translated;

            if (_fallback.Text.TryGetValue(key, out string? original) &&
                !string.IsNullOrEmpty(original))
                return original;

            return key;
        }
    }

    public string Format(string key, params object?[] parts)
    {
        string template = this[key];

        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, parts);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    public void Swap(string? locale)
    {
        LocalePack next = Find(locale) ?? _fallback;

        if (ReferenceEquals(next, _current)) return;

        _current.Selected = false;
        _current = next;
        _current.Selected = true;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(Binding.IndexerName));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Active)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Mirrored)));
        LocaleSwitched?.Invoke(this, EventArgs.Empty);
    }

    private LocalePack? Find(string? locale)
    {
        if (!string.IsNullOrWhiteSpace(locale) &&
            _lookup.TryGetValue(locale, out LocalePack? found))
            return found;

        return null;
    }

    private static List<LocalePack> Load()
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var merged = new Dictionary<string, LocalePack>(StringComparer.OrdinalIgnoreCase);
        Assembly assembly = typeof(StringLibrary).Assembly;

        foreach (string resource in assembly.GetManifestResourceNames())
        {
            if (!resource.Contains(".Packs.", StringComparison.Ordinal) ||
                !resource.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                continue;

            LocalePack? pack = Parse(() => assembly.GetManifestResourceStream(resource), options);

            if (pack is not null) merged[pack.Locale] = pack;
        }

        foreach (LocalePack pack in FromDisk(options))
            merged[pack.Locale] = pack;

        return merged.Values
            .OrderBy(pack => pack.Locale.Equals(FallbackLocale, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(pack => pack.English, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<LocalePack> FromDisk(JsonSerializerOptions options)
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "VibrancePlusPlus",
            "Packs");

        string[] files;

        try
        {
            files = Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.json")
                : Array.Empty<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new List<LocalePack>();
        }

        var found = new List<LocalePack>();

        foreach (string file in files)
        {
            LocalePack? pack = Parse(() => File.OpenRead(file), options);

            if (pack is not null) found.Add(pack);
        }

        return found;
    }

    private static LocalePack? Parse(Func<Stream?> open, JsonSerializerOptions options)
    {
        try
        {
            using Stream? stream = open();

            if (stream is null) return null;

            LocalePack? pack = JsonSerializer.Deserialize<LocalePack>(stream, options);

            return string.IsNullOrWhiteSpace(pack?.Locale) ? null : pack;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
