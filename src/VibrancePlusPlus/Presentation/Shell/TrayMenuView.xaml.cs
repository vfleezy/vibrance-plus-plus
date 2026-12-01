using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using VibrancePlusPlus.Localisation;
using WinForms = System.Windows.Forms;

namespace VibrancePlusPlus.Presentation.Shell;

public partial class TrayMenuView : Window
{
    public TrayMenuView()
    {
        InitializeComponent();

        OpenText.Text = StringLibrary.Current["TrayOpen"];
        SourceText.Text = StringLibrary.Current["TraySource"];
        CloseText.Text = StringLibrary.Current["TrayClose"];

        FlowDirection = StringLibrary.Current.Mirrored
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? SourceRequested;

    public event EventHandler? CloseRequested;

    private bool _closing;
    private DateTime _shownAt;

    public void ShowAtCursor()
    {
        Show();
        _shownAt = DateTime.UtcNow;
        UpdateLayout();

        double scale = 1;

        if (Application.Current?.MainWindow is Visual anchor &&
            PresentationSource.FromVisual(anchor)?.CompositionTarget is { } target)
            scale = target.TransformToDevice.M11;

        if (scale <= 0) scale = 1;

        System.Drawing.Point cursor = WinForms.Cursor.Position;

        Left = cursor.X / scale;
        Top = cursor.Y / scale;

        Rect area = SystemParameters.WorkArea;

        if (Left + ActualWidth > area.Right - 8) Left = area.Right - ActualWidth - 8;
        if (Top + ActualHeight > area.Bottom - 8) Top = area.Bottom - ActualHeight - 8;
        if (Left < area.Left + 8) Left = area.Left + 8;
        if (Top < area.Top + 8) Top = area.Top + 8;

        BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(90)));

        Activate();
        OpenButton.Focus();
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);

        if ((DateTime.UtcNow - _shownAt).TotalMilliseconds < 180) return;

        CloseQuietly();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        _closing = true;
        base.OnClosing(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CloseQuietly();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private void OnOpenClicked(object sender, RoutedEventArgs e) => Raise(OpenRequested);

    private void OnSourceClicked(object sender, RoutedEventArgs e) => Raise(SourceRequested);

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Raise(CloseRequested);

    private void Raise(EventHandler? handler)
    {
        CloseQuietly();

        if (handler is null) return;

        Dispatcher.BeginInvoke(
            new Action(() => handler(this, EventArgs.Empty)),
            DispatcherPriority.Background);
    }

    private void CloseQuietly()
    {
        if (_closing) return;

        _closing = true;
        Close();
    }
}
