using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VibrancePlusPlus.Localisation;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace VibrancePlusPlus.Presentation.Shell;

public partial class ShellView : Window
{
    private readonly ShellViewModel _state;
    private readonly WinForms.NotifyIcon _tray;
    private TrayMenuView? _menu;
    private bool _leaving;

    public ShellView()
    {
        InitializeComponent();

        _state = new ShellViewModel();
        DataContext = _state;

        _tray = BuildTray();
        Icon = WindowIcon();

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_state.EngineReady)
        {
            MessageBox.Show(
                this,
                StringLibrary.Current["MsgEngine"] + "\n\n" + _state.EngineMessage,
                "Vibrance Plus Plus",
                MessageBoxButton.OK,
                MessageBoxImage.Warning,
                MessageBoxResult.OK,
                StringLibrary.Current.DialogOptions);
        }

        ApplyLaunchVisibility();
    }

    private WinForms.NotifyIcon BuildTray()
    {
        var tray = new WinForms.NotifyIcon
        {
            Icon = ReadAppIcon(),
            Text = "Vibrance Plus Plus",
            Visible = true,
        };

        tray.MouseUp += OnTrayMouseUp;
        tray.DoubleClick += (_, _) => RestoreFromTray();

        return tray;
    }

    private void OnTrayMouseUp(object? sender, WinForms.MouseEventArgs e)
    {
        if (e.Button != WinForms.MouseButtons.Right) return;

        ShowTrayMenu();
    }

    private void ShowTrayMenu()
    {
        if (_menu is { } open)
        {
            _menu = null;

            if (open.IsLoaded) open.Close();

            return;
        }

        var menu = new TrayMenuView();

        menu.OpenRequested += (_, _) => RestoreFromTray();
        menu.SourceRequested += (_, _) => _state.OpenSource();
        menu.CloseRequested += (_, _) => Leave();
        menu.Closed += (_, _) => _menu = null;

        _menu = menu;
        menu.ShowAtCursor();
    }

    private static Drawing.Icon ReadAppIcon()
    {
        try
        {
            string? executable = Environment.ProcessPath;

            if (!string.IsNullOrEmpty(executable))
            {
                Drawing.Icon? extracted = Drawing.Icon.ExtractAssociatedIcon(executable);

                if (extracted is not null) return extracted;
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException)
        {
        }

        return (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
    }

    private static ImageSource? WindowIcon()
    {
        try
        {
            using Drawing.Icon icon = ReadAppIcon();

            BitmapSource bitmap = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromWidthAndHeight(32, 32));

            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException)
        {
            return null;
        }
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    public void CloseForUpdate()
    {
        _leaving = true;
        Close();
    }

    private void Leave()
    {
        _leaving = true;
        Close();
    }

    private void OnTitleDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;

        try
        {
            DragMove();
        }
        catch
        {
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_leaving && _state.TrayOnClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _menu = null;
        _tray.Visible = false;

        Drawing.Icon? trayIcon = _tray.Icon;
        _tray.Dispose();
        trayIcon?.Dispose();
        _state.Dispose();
        base.OnClosed(e);
        Application.Current.Shutdown();
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = DroppedExecutables(e).Length > 0
            ? DragDropEffects.Copy
            : DragDropEffects.None;

        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        foreach (string path in DroppedExecutables(e))
            _state.AddFromPath(path);

        e.Handled = true;
    }

    private static string[] DroppedExecutables(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return Array.Empty<string>();
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return Array.Empty<string>();

        return paths
            .Where(path => string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    private void ApplyLaunchVisibility()
    {
        if (!_state.LaunchHidden) return;

        if (_state.TrayOnClose)
        {
            Hide();
            return;
        }

        WindowState = WindowState.Minimized;
    }
}
