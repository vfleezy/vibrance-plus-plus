using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using VibrancePlusPlus.Infrastructure.Presentation;
using VibrancePlusPlus.Infrastructure.Storage;
using VibrancePlusPlus.Infrastructure.Updates;
using VibrancePlusPlus.Localisation;
using VibrancePlusPlus.Presentation.Shell;
using VibrancePlusPlus.Presentation.Updates;

namespace VibrancePlusPlus.Boot;

public partial class VibranceApp : Application
{
    private const string InstanceLock = @"Local\VibrancePlusPlus.SingleInstance";

    private Mutex? _lock;

    protected override void OnStartup(StartupEventArgs e)
    {
        _lock = new Mutex(true, InstanceLock, out bool primary);

        if (!primary)
        {
            StringLibrary.Current.Swap(PreferenceFile.Read().Locale ?? StringLibrary.FallbackLocale);

            MessageBox.Show(
                StringLibrary.Current["MsgSecond"],
                "Vibrance Plus Plus",
                MessageBoxButton.OK,
                MessageBoxImage.Information,
                MessageBoxResult.OK,
                StringLibrary.Current.DialogOptions);

            _lock.Dispose();
            _lock = null;
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnCrash;
        base.OnStartup(e);

        PaletteSwitcher.Current.Install();

        var shell = new ShellView();
        MainWindow = shell;
        shell.Show();

        _ = UpdateService.CheckAsync(ShowUpdate, RestartForUpdate, ShowUpdateError);
    }

    private Action? ShowUpdate(Version version)
    {
        if (MainWindow is not ShellView shell) return null;

        var window = new UpdateWindow(version.Major + "." + version.Minor)
        {
            Owner = shell,
        };

        shell.IsEnabled = false;
        window.Show();
        window.Activate();

        return () =>
        {
            if (window.IsVisible) window.Close();

            if (shell.IsLoaded) shell.IsEnabled = true;
        };
    }

    private void ShowUpdateError(string message)
    {
        if (MainWindow is not ShellView shell) return;

        MessageBox.Show(
            shell,
            message,
            "Vibrance Plus Plus",
            MessageBoxButton.OK,
            MessageBoxImage.Warning,
            MessageBoxResult.OK,
            StringLibrary.Current.DialogOptions);
    }

    private void RestartForUpdate()
    {
        if (MainWindow is ShellView shell)
        {
            if (shell.DataContext is ShellViewModel state) state.SaveNow();

            shell.CloseForUpdate();
            return;
        }

        Shutdown();
    }

    private void OnCrash(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            StringLibrary.Current["MsgCrash"] + "\n\n" + e.Exception.Message,
            "Vibrance Plus Plus",
            MessageBoxButton.OK,
            MessageBoxImage.Error,
            MessageBoxResult.OK,
            StringLibrary.Current.DialogOptions);

        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _lock?.ReleaseMutex();
            _lock?.Dispose();
        }
        catch (ApplicationException)
        {
        }

        base.OnExit(e);
    }
}
