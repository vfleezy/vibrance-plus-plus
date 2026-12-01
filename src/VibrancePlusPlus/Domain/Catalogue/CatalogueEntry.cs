using System;
using System.IO;
using System.Text.Json.Serialization;
using System.Windows.Media;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Foundations;

namespace VibrancePlusPlus.Domain.Catalogue;

public enum TriggerPolicy
{
    Focus = 0,
    Running = 1,
}

public sealed class CatalogueEntry : ObservableNode
{
    private string _title = "";
    private string _binaryPath = "";
    private bool _on = true;
    private TriggerPolicy _trigger = TriggerPolicy.Focus;
    private bool _picked;
    private bool _live;
    private bool _isDefault;
    private ImageSource? _glyph;

    public string Key { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("default")]
    public bool IsDefault
    {
        get => _isDefault;
        set
        {
            if (Assign(ref _isDefault, value)) Notify(nameof(CanRemove));
        }
    }

    [JsonIgnore]
    public bool CanRemove => !_isDefault;

    public static CatalogueEntry NewDefault(ColourRecipe tint) => new()
    {
        IsDefault = true,
        Title = "Default",
        Tint = tint,
        On = true,
    };

    public string Title
    {
        get => _title;
        set => Assign(ref _title, value);
    }

    public string BinaryPath
    {
        get => _binaryPath;
        set
        {
            if (!Assign(ref _binaryPath, value)) return;

            Notify(nameof(BinaryName));
            Notify(nameof(MatchToken));
        }
    }

    public bool On
    {
        get => _on;
        set => Assign(ref _on, value);
    }

    public TriggerPolicy Trigger
    {
        get => _trigger;
        set
        {
            if (Assign(ref _trigger, value)) Notify(nameof(FocusOnly));
        }
    }

    public ColourRecipe Tint { get; set; } = new();

    [JsonIgnore]
    public string BinaryName =>
        string.IsNullOrEmpty(_binaryPath) ? "" : Path.GetFileName(_binaryPath);

    [JsonIgnore]
    public string MatchToken => BinaryName.ToLowerInvariant();

    [JsonIgnore]
    public bool FocusOnly
    {
        get => _trigger == TriggerPolicy.Focus;
        set => Trigger = value ? TriggerPolicy.Focus : TriggerPolicy.Running;
    }

    [JsonIgnore]
    public bool Picked
    {
        get => _picked;
        set => Assign(ref _picked, value);
    }

    [JsonIgnore]
    public bool Live
    {
        get => _live;
        set => Assign(ref _live, value);
    }

    [JsonIgnore]
    public ImageSource? Glyph
    {
        get => _glyph;
        set => Assign(ref _glyph, value);
    }
}
