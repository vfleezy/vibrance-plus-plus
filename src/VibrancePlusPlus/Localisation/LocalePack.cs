using System.Collections.Generic;
using System.Text.Json.Serialization;
using VibrancePlusPlus.Foundations;

namespace VibrancePlusPlus.Localisation;

public sealed class LocalePack : ObservableNode
{
    private bool _selected;

    public string Locale { get; set; } = "en";

    public string Label { get; set; } = "";

    public string English { get; set; } = "";

    public bool Mirrored { get; set; }

    public Dictionary<string, string> Text { get; set; } = new();

    [JsonIgnore]
    public bool Selected
    {
        get => _selected;
        set => Assign(ref _selected, value);
    }
}
