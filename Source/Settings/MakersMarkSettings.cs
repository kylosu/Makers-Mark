using Verse;

namespace MakersMark;

/// <summary>
/// The mod's saved settings, split into one partial file per page section (Source/Settings/MakersMarkSettings.*.cs). A section
/// file holds its fields, its Expose, Clamp and Reset parts and its Draw method; this file calls them in page order, so adding
/// a setting never touches another section's file.
///
/// The Scribe key is the contract with Auto Mod Config presets: the field name in camelCase, never renamed, always saved with
/// forceSave so a preset file shows every key.
/// </summary>
public partial class MakersMarkSettings : ModSettings
{
    public override void ExposeData()
    {
        base.ExposeData();
        ExposeSpecialities();
        ExposeMasters();
        ExposeSealsAndLicenses();
        ExposeReforging();
        ExposeLostTraditions();
        ExposeColonySpeciality();
        // Preset files are hand-edited, so keep every value in range once loaded.
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Clamp();
    }

    /// <summary>The page body, one section after another in a fixed order.</summary>
    public void Draw(Listing_Standard listing)
    {
        DrawSpecialities(listing);
        DrawMasters(listing);
        DrawSealsAndLicenses(listing);
        DrawReforging(listing);
        DrawLostTraditions(listing);
        DrawColonySpeciality(listing);
    }

    public void Clamp()
    {
        ClampSpecialities();
        ClampMasters();
        ClampSealsAndLicenses();
        ClampReforging();
        ClampLostTraditions();
        ClampColonySpeciality();
    }

    public void ResetToDefaults()
    {
        ResetSpecialities();
        ResetMasters();
        ResetSealsAndLicenses();
        ResetReforging();
        ResetLostTraditions();
        ResetColonySpeciality();
        SettingsUi.ClearBuffers();
    }
}