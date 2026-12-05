using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Settings page section: Seals and licenses.</summary>
public partial class MakersMarkSettings
{
    public const int DefaultSealFrequencyPercent = 100;
    public const int DefaultLicenseFrequencyPercent = 100;
    public const bool DefaultReforgeUsesSeal = true;
    public const int MaxFrequencyPercent = 1000;

    /// <summary>Multiplies every seal chance (trader stock and each source in SealSources), in whole percent. 0 turns seals off.</summary>
    public int sealFrequencyPercent = DefaultSealFrequencyPercent;

    /// <summary>Multiplies the trader and quest reward license chances, in whole percent. 0 turns licenses off.</summary>
    public int licenseFrequencyPercent = DefaultLicenseFrequencyPercent;

    /// <summary>Whether a faction-tradition reforge spends a seal. Off: materials and work only. Lost traditions' supplies are unaffected.</summary>
    public bool reforgeUsesSeal = DefaultReforgeUsesSeal;

    private void ExposeSealsAndLicenses()
    {
        Scribe_Values.Look(ref sealFrequencyPercent, "sealFrequencyPercent", DefaultSealFrequencyPercent, true);
        Scribe_Values.Look(ref licenseFrequencyPercent, "licenseFrequencyPercent", DefaultLicenseFrequencyPercent, true);
        Scribe_Values.Look(ref reforgeUsesSeal, "reforgeUsesSeal", DefaultReforgeUsesSeal, true);
    }

    private void ClampSealsAndLicenses()
    {
        sealFrequencyPercent = Mathf.Clamp(sealFrequencyPercent, 0, MaxFrequencyPercent);
        licenseFrequencyPercent = Mathf.Clamp(licenseFrequencyPercent, 0, MaxFrequencyPercent);
    }

    private void ResetSealsAndLicenses()
    {
        sealFrequencyPercent = DefaultSealFrequencyPercent;
        licenseFrequencyPercent = DefaultLicenseFrequencyPercent;
        reforgeUsesSeal = DefaultReforgeUsesSeal;
    }

    private void DrawSealsAndLicenses(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionSealsAndLicenses");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_SealFrequency", ref sealFrequencyPercent, 0, MaxFrequencyPercent,
            "MakersMark_Settings_SealFrequencyTip");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_LicenseFrequency", ref licenseFrequencyPercent, 0, MaxFrequencyPercent,
            "MakersMark_Settings_LicenseFrequencyTip");
        listing.CheckboxLabeled("MakersMark_Settings_ReforgeUsesSeal".Translate(), ref reforgeUsesSeal,
            "MakersMark_Settings_ReforgeUsesSealTip".Translate());
    }
}

/// <summary>
/// The seal and license frequency settings applied to a chance, read where the chance is used so a changed setting works at once
/// and never compounds. A new seal or license source calls these on its def chance. Each product caps at 100%.
/// </summary>
public static class ChanceSettings
{
    public static float Seal(float chance) => Scale(chance, MakersMarkSettingsMod.Settings.sealFrequencyPercent);

    public static float License(float chance) => Scale(chance, MakersMarkSettingsMod.Settings.licenseFrequencyPercent);

    public static float Scale(float chance, int percent) => Mathf.Clamp01(chance * (percent / 100f));
}
