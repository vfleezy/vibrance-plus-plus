using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VibrancePlusPlus.Presentation.Controls;

public partial class RangeSlider : UserControl
{
    public RangeSlider()
    {
        InitializeComponent();
        RefreshBrush();
    }

    public static readonly DependencyProperty TitleProperty = Track(nameof(Title), string.Empty);

    public static readonly DependencyProperty NoteProperty =
        Track(nameof(Note), string.Empty, OnNoteChanged);

    public static readonly DependencyProperty SuffixProperty = Track(nameof(Suffix), "%");

    public static readonly DependencyProperty FloorProperty = Track(nameof(Floor), 0d);

    public static readonly DependencyProperty CeilingProperty = Track(nameof(Ceiling), 100d);

    public static readonly DependencyProperty MiddleProperty =
        Track(nameof(Middle), 50d, OnAmountChanged);

    public static readonly DependencyProperty AmountProperty =
        DependencyProperty.Register(
            nameof(Amount),
            typeof(double),
            typeof(RangeSlider),
            new FrameworkPropertyMetadata(
                50d,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnAmountChanged));

    private static readonly DependencyPropertyKey AmountBrushKey =
        DependencyProperty.RegisterReadOnly(
            nameof(AmountBrush),
            typeof(Brush),
            typeof(RangeSlider),
            new PropertyMetadata(null));

    public static readonly DependencyProperty AmountBrushProperty = AmountBrushKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasNoteKey =
        DependencyProperty.RegisterReadOnly(
            nameof(HasNote),
            typeof(bool),
            typeof(RangeSlider),
            new PropertyMetadata(false));

    public static readonly DependencyProperty HasNoteProperty = HasNoteKey.DependencyProperty;

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Note
    {
        get => (string)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    public string Suffix
    {
        get => (string)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    public double Amount
    {
        get => (double)GetValue(AmountProperty);
        set => SetValue(AmountProperty, value);
    }

    public double Floor
    {
        get => (double)GetValue(FloorProperty);
        set => SetValue(FloorProperty, value);
    }

    public double Ceiling
    {
        get => (double)GetValue(CeilingProperty);
        set => SetValue(CeilingProperty, value);
    }

    public double Middle
    {
        get => (double)GetValue(MiddleProperty);
        set => SetValue(MiddleProperty, value);
    }

    public Brush? AmountBrush => (Brush?)GetValue(AmountBrushProperty);

    public bool HasNote => (bool)GetValue(HasNoteProperty);

    private static DependencyProperty Track(
        string name,
        object fallback,
        PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(
            name,
            fallback.GetType(),
            typeof(RangeSlider),
            new PropertyMetadata(fallback, changed));

    private static void OnAmountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((RangeSlider)d).RefreshBrush();

    private static void OnNoteChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => d.SetValue(HasNoteKey, !string.IsNullOrWhiteSpace(e.NewValue as string));

    private void RefreshBrush()
    {
        object key = Math.Abs(Amount - Middle) < 0.5 ? "InkSoft" : "BrandAlt";
        SetValue(AmountBrushKey, TryFindResource(key) as Brush);
    }
}
