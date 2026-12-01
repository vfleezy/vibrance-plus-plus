using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using VibrancePlusPlus.Domain.Catalogue;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Domain.Configuration;
using VibrancePlusPlus.Domain.Display;

namespace VibrancePlusPlus.Infrastructure.Storage;

public static class PreferenceFile
{
    private static readonly string[] Readable =
    {
        "vpp-5",
        UserPreferences.CurrentFormat,
    };

    private static readonly JsonSerializerOptions Shape = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "VibrancePlusPlus");

    public static string FilePath => Path.Combine(Folder, "config.json");

    public static UserPreferences Read()
    {
        try
        {
            if (!File.Exists(FilePath)) return new UserPreferences();

            using var stream = new FileStream(
                FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            UserPreferences? stored = JsonSerializer.Deserialize<UserPreferences>(stream, Shape);

            if (stored is null || !Readable.Contains(stored.Format ?? string.Empty))
                return new UserPreferences();

            Normalise(stored);
            return stored;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Park();
            return new UserPreferences();
        }
    }

    public static void Write(UserPreferences settings)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            settings.Format = UserPreferences.CurrentFormat;

            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(settings, Shape);
            string staging = FilePath + ".tmp";

            File.WriteAllBytes(staging, payload);
            File.Move(staging, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static void Normalise(UserPreferences settings)
    {
        settings.Format = UserPreferences.CurrentFormat;

        settings.Base ??= new ColourRecipe();
        settings.Base.Repair();

        settings.Entries = (settings.Entries ?? new List<CatalogueEntry>())
            .Where(entry => entry is not null &&
                            (entry.IsDefault || !string.IsNullOrWhiteSpace(entry.BinaryPath)))
            .ToList();

        foreach (CatalogueEntry entry in settings.Entries)
        {
            entry.Tint ??= new ColourRecipe();
            entry.Tint.Repair();
        }

        DefaultProfile.Ensure(settings);

        settings.Monitors = (settings.Monitors ?? new List<MonitorProfile>())
            .Where(profile => profile is not null && !string.IsNullOrWhiteSpace(profile.Id))
            .ToList();

        foreach (MonitorProfile profile in settings.Monitors)
            profile.Repair();
    }

    private static void Park()
    {
        try
        {
            if (File.Exists(FilePath))
                File.Move(FilePath, FilePath + ".corrupt", overwrite: true);
        }
        catch
        {
        }
    }
}
