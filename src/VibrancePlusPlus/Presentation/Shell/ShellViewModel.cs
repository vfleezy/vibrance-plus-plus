using System;
using System.Windows;
using VibrancePlusPlus.Domain.Configuration;
using VibrancePlusPlus.Foundations;
using VibrancePlusPlus.Infrastructure.Storage;
using VibrancePlusPlus.Localisation;
using VibrancePlusPlus.Presentation.About;
using VibrancePlusPlus.Presentation.Monitors;
using VibrancePlusPlus.Presentation.Settings;
using VibrancePlusPlus.Presentation.Workspace;

namespace VibrancePlusPlus.Presentation.Shell;

public enum ShellTab
{
    Main,
    Manage,
    Settings,
    About,
}

public sealed class ShellViewModel : ObservableNode, IDisposable
{
    private readonly UserPreferences _settings;
    private readonly PreferenceWriter _writer;

    private ShellTab _tab = ShellTab.Main;
    private bool _finished;

    public ShellViewModel()
    {
        _settings = PreferenceFile.Read();
        _writer = new PreferenceWriter(_settings);

        Prefs = new SettingsPanel(_settings, _writer);
        Displays = new MonitorBoard(_settings, _writer);
        Work = new MainWorkspace(_settings, _writer, Displays);
        Info = new AboutDesk();

        Displays.Changed += (_, _) => Work.Resolve();
        Work.EntryOpened += (_, _) => Tab = ShellTab.Main;

        Prefs.Changed += (_, _) => Work.Refresh();

        Prefs.LocaleChanged += (_, _) =>
        {
            Notify(nameof(MirrorLayout));
            Displays.NotifyLanguage();
            Work.NotifyLanguage();
        };

        GoMainCommand = new RelayAction(() => Tab = ShellTab.Main);
        GoManageCommand = new RelayAction(() => Tab = ShellTab.Manage);
        GoSettingsCommand = new RelayAction(() => Tab = ShellTab.Settings);
        GoAboutCommand = new RelayAction(() => Tab = ShellTab.About);
    }

    public MainWorkspace Work { get; }

    public MonitorBoard Displays { get; }

    public SettingsPanel Prefs { get; }

    public AboutDesk Info { get; }

    public RelayAction GoMainCommand { get; }
    public RelayAction GoManageCommand { get; }
    public RelayAction GoSettingsCommand { get; }
    public RelayAction GoAboutCommand { get; }

    public ShellTab Tab
    {
        get => _tab;
        set
        {
            if (!Assign(ref _tab, value)) return;

            Notify(nameof(ShowMain));
            Notify(nameof(ShowManage));
            Notify(nameof(ShowSettings));
            Notify(nameof(ShowAbout));
        }
    }

    public bool ShowMain => _tab == ShellTab.Main;

    public bool ShowManage => _tab == ShellTab.Manage;

    public bool ShowSettings => _tab == ShellTab.Settings;

    public bool ShowAbout => _tab == ShellTab.About;

    public FlowDirection MirrorLayout =>
        StringLibrary.Current.Mirrored ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public bool TrayOnClose => Prefs.TrayOnClose;

    public bool LaunchHidden => Prefs.LaunchHidden;

    public bool EngineReady => Work.EngineReady;

    public string EngineMessage => Work.EngineMessage;

    public void OpenSource() => Info.VisitSource();

    public void AddFromPath(string path) => Work.AddFromPath(path);

    public void SaveNow() => _writer.Flush();

    public void Dispose()
    {
        if (_finished) return;

        _finished = true;

        SaveNow();
        Displays.Dispose();
        Work.Dispose();
        Prefs.Dispose();
    }
}
