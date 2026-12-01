using System;
using System.Collections.Generic;
using System.Linq;
using VibrancePlusPlus.Domain.Colour;
using VibrancePlusPlus.Domain.Configuration;

namespace VibrancePlusPlus.Domain.Catalogue;

public static class DefaultProfile
{
    public static CatalogueEntry Ensure(UserPreferences settings)
    {
        settings.Base ??= new ColourRecipe();
        settings.Entries ??= new List<CatalogueEntry>();

        CatalogueEntry? profile = settings.Entries.FirstOrDefault(entry => entry.IsDefault);

        if (profile is null)
        {
            profile = CatalogueEntry.NewDefault(settings.Base);
            settings.Entries.Insert(0, profile);
            return profile;
        }

        foreach (CatalogueEntry duplicate in settings.Entries
                     .Where(entry => entry.IsDefault && !ReferenceEquals(entry, profile))
                     .ToList())
            settings.Entries.Remove(duplicate);

        profile.Title = "Default";
        profile.BinaryPath = "";
        profile.Tint = settings.Base;
        profile.Tint.Repair();

        if (!ReferenceEquals(settings.Entries[0], profile))
        {
            settings.Entries.Remove(profile);
            settings.Entries.Insert(0, profile);
        }

        return profile;
    }
}
