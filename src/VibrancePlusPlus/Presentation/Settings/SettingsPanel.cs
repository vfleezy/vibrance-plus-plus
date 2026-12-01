using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using VibrancePlusPlus.Domain.Configuration;
using VibrancePlusPlus.Foundations;
using VibrancePlusPlus.Infrastructure.Presentation;
using VibrancePlusPlus.Infrastructure.Runtime;
using VibrancePlusPlus.Infrastructure.Storage;
using VibrancePlusPlus.Localisation;

namespace VibrancePlusPlus.Presentation.Settings;

public sealed class SettingsPanel : ObservableNode, IDisposable
{
    private readonly UserPreferences _settings;
    private readonly PreferenceWriter _writer;
    private readonly AutostartHook _startup;

    private bool _autostartOn;
    private bool _finished;

    public SettingsPanel(UserPreferences settings, PreferenceWriter writer)
    {
        _settings = settings;
        _writer = writer;
        _startup = new AutostartHook();

        StringLibrary.Current.Swap(_settings.Locale ?? StringLibrary.FallbackLocale);
        PaletteSwitcher.Current.Use(PaletteSwitcher.From(_settings.Palette));
        PaletteSwitcher.Current.Switched += PaletteChanged;

        _autostartOn = _startup.IsEnabled();

        if (_settings.Autostart != _autostartOn)
        {
            if (!_startup.SetEnabled(_settings.Autostart))
                _autostartOn = _startup.IsEnabled();
        }

        if (_settings.Autostart != _autostartOn)
        {
            _settings.Autostart = _autostartOn;
            _writer.Queue();
        }

        SwapLocaleCommand = new RelayAction(subject => SwapLocale(subject as LocalePack));
        UseThemeCommand = new RelayAction(subject => UseTheme(subject as string));
        OpenFolderCommand = new RelayAction(OpenFolder);
    }

    public event EventHandler? Changed;

    public event EventHandler? LocaleChanged;

    public RelayAction SwapLocaleCommand { get; }
    public RelayAction UseThemeCommand { get; }
    public RelayAction OpenFolderCommand { get; }

    public bool GlobalOn
    {
        get => _settings.GlobalOn;
        set
        {
            if (_settings.GlobalOn == value) return;

            _settings.GlobalOn = value;
            _writer.Queue();
            Notify();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool Autostart
    {
        get => _autostartOn;
        set
        {
            if (_autostartOn == value) return;

            if (_startup.SetEnabled(value))
            {
                _autostartOn = value;
                _settings.Autostart = value;
                _writer.Queue();
                Notify();
                return;
            }

            _autostartOn = _startup.IsEnabled();
            Notify();
        }
    }

    public bool LaunchHidden
    {
        get => _settings.LaunchHidden;
        set
        {
            if (_settings.LaunchHidden == value) return;

            _settings.LaunchHidden = value;
            _writer.Queue();
            Notify();
        }
    }

    public bool TrayOnClose
    {
        get => _settings.TrayOnClose;
        set
        {
            if (_settings.TrayOnClose == value) return;

            _settings.TrayOnClose = value;
            _writer.Queue();
            Notify();
        }
    }

    public IReadOnlyList<LocalePack> Locales => StringLibrary.Current.Available;

    public bool IsNight => PaletteSwitcher.Current.Active == Palette.Night;

    public bool IsDay => PaletteSwitcher.Current.Active == Palette.Day;

    private void SwapLocale(LocalePack? bundle)
    {
        if (bundle is null) return;

        StringLibrary.Current.Swap(bundle.Locale);
        _settings.Locale = bundle.Locale;
        _writer.Queue();

        Notify(nameof(Locales));
        LocaleChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UseTheme(string? name)
    {
        Palette palette = string.Equals(name, "Day", StringComparison.OrdinalIgnoreCase)
            ? Palette.Day
            : Palette.Night;

        PaletteSwitcher.Current.Use(palette);
        _settings.Palette = palette.ToString();
        _writer.Queue();
    }

    private void PaletteChanged(object? sender, EventArgs e)
    {
        Notify(nameof(IsNight));
        Notify(nameof(IsDay));
    }

    private void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(PreferenceFile.Folder);

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = PreferenceFile.Folder,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                StringLibrary.Current["DialogErrorHead"],
                MessageBoxButton.OK,
                MessageBoxImage.Warning,
                MessageBoxResult.OK,
                StringLibrary.Current.DialogOptions);
        }
    }

    public void Dispose()
    {
        if (_finished) return;

        _finished = true;
        PaletteSwitcher.Current.Switched -= PaletteChanged;
    }
}
