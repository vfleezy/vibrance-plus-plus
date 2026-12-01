using System;
using System.Windows;
using Microsoft.Win32;

namespace VibrancePlusPlus.Infrastructure.Presentation;

public enum Palette
{
    Night,
    Day,
}

public sealed class PaletteSwitcher
{
    private const string DictionaryRoot = "/VibrancePlusPlus;component/Presentation/Stylet/";

    public static PaletteSwitcher Current { get; } = new();

    private Palette _active = Palette.Night;
    private bool _installed;

    private PaletteSwitcher()
    {
    }

    public event EventHandler? Switched;

    public Palette Active => _active;

    public void Install()
    {
        if (_installed) return;

        Application? app = Application.Current;

        if (app is null) return;

        var dictionaries = app.Resources.MergedDictionaries;

        dictionaries.Insert(0, Load(Palette.Night));
        dictionaries.Insert(1, Load(Palette.Night, "Controls"));

        _active = Palette.Night;
        _installed = true;
    }

    public void Use(Palette palette)
    {
        if (!_installed) Install();

        Application? app = Application.Current;

        if (app is null) return;
        if (palette == _active) return;

        ResourceDictionary replacement = Load(palette);
        var dictionaries = app.Resources.MergedDictionaries;

        if (dictionaries.Count == 0)
            dictionaries.Add(replacement);
        else
            dictionaries[0] = replacement;

        _active = palette;

        Switched?.Invoke(this, EventArgs.Empty);
    }

    private static ResourceDictionary Load(Palette palette, string? file = null) =>
        new()
        {
            Source = new Uri(
                DictionaryRoot + (file ?? palette.ToString()) + ".xaml",
                UriKind.RelativeOrAbsolute),
        };

    public static Palette DetectSystem()
    {
        try
        {
            object? stored = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                null);

            return stored is int light && light != 0 ? Palette.Day : Palette.Night;
        }
        catch
        {
        }

        return Palette.Night;
    }

    public static Palette From(string? name) =>
        Enum.TryParse(name, ignoreCase: true, out Palette palette)
            ? palette
            : DetectSystem();
}
