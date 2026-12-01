using System.Collections.Generic;
using System.Text.Json.Serialization;
using VibrancePlusPlus.Domain.Catalogue;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Domain.Display;

namespace VibrancePlusPlus.Domain.Configuration;

public sealed class UserPreferences
{
    public const string CurrentFormat = "vpp-6";

    [JsonPropertyName("format")]
    public string? Format { get; set; }

    [JsonPropertyName("output")]
    public bool GlobalOn { get; set; } = true;

    [JsonPropertyName("desktopColours")]
    public bool DesktopOn { get; set; }

    [JsonPropertyName("desktop")]
    public ColourRecipe Base { get; set; } = new();

    [JsonPropertyName("profiles")]
    public List<CatalogueEntry> Entries { get; set; } = new();

    [JsonPropertyName("displays")]
    public List<MonitorProfile> Monitors { get; set; } = new();

    [JsonPropertyName("trayOnClose")]
    public bool TrayOnClose { get; set; } = true;

    [JsonPropertyName("quietStart")]
    public bool LaunchHidden { get; set; }

    [JsonPropertyName("autostart")]
    public bool Autostart { get; set; }

    [JsonPropertyName("locale")]
    public string? Locale { get; set; }

    [JsonPropertyName("appearance")]
    public string? Palette { get; set; }
}
