using System.Text.Json.Serialization;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Foundations;

namespace VibrancePlusPlus.Domain.Display;

public sealed class MonitorProfile : ObservableNode
{
    private string _name = "";
    private bool _enabled = true;
    private bool _custom;
    private bool _primary;
    private double _tileLeft;
    private double _tileTop;
    private double _tileWidth;
    private double _tileHeight;

    public string Id { get; set; } = "";

    public string Name
    {
        get => _name;
        set => Assign(ref _name, value);
    }

    public bool Enabled
    {
        get => _enabled;
        set => Assign(ref _enabled, value);
    }

    public bool Custom
    {
        get => _custom;
        set => Assign(ref _custom, value);
    }

    public ColourRecipe Recipe { get; set; } = new();

    [JsonIgnore]
    public bool Primary
    {
        get => _primary;
        set => Assign(ref _primary, value);
    }

    [JsonIgnore]
    public int PixelsWide { get; set; }

    [JsonIgnore]
    public int PixelsTall { get; set; }

    [JsonIgnore]
    public double TileLeft
    {
        get => _tileLeft;
        set => Assign(ref _tileLeft, value);
    }

    [JsonIgnore]
    public double TileTop
    {
        get => _tileTop;
        set => Assign(ref _tileTop, value);
    }

    [JsonIgnore]
    public double TileWidth
    {
        get => _tileWidth;
        set => Assign(ref _tileWidth, value);
    }

    [JsonIgnore]
    public double TileHeight
    {
        get => _tileHeight;
        set => Assign(ref _tileHeight, value);
    }

    [JsonIgnore]
    public string Resolution => PixelsWide > 0 ? PixelsWide + " × " + PixelsTall : "";

    public void Repair()
    {
        Recipe ??= new ColourRecipe();
        Recipe.Repair();

        if (string.IsNullOrWhiteSpace(Id)) Id = "display";
        if (string.IsNullOrWhiteSpace(Name)) Name = "Display";
    }
}
