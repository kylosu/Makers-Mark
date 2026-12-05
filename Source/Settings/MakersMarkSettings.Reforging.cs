using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Settings page section: Reforging.</summary>
public partial class MakersMarkSettings
{
    public const int DefaultReforgeMaterialPercent = 25;
    public const int DefaultReforgeWorkPercent = 100;
    public const int MinReforgeMaterialPercent = 0, MaxReforgeMaterialPercent = 200;
    public const int MinReforgeWorkPercent = 10, MaxReforgeWorkPercent = 1000;

    /// <summary>The share of the gear's market value a reforge spends on materials, in whole percent. 0 means none.</summary>
    public int reforgeMaterialPercent = DefaultReforgeMaterialPercent;

    /// <summary>A reforge's work time as a percent of the standard time.</summary>
    public int reforgeWorkPercent = DefaultReforgeWorkPercent;

    private void ExposeReforging()
    {
        Scribe_Values.Look(ref reforgeMaterialPercent, "reforgeMaterialPercent", DefaultReforgeMaterialPercent, true);
        Scribe_Values.Look(ref reforgeWorkPercent, "reforgeWorkPercent", DefaultReforgeWorkPercent, true);
    }

    private void ClampReforging()
    {
        reforgeMaterialPercent = Mathf.Clamp(reforgeMaterialPercent, MinReforgeMaterialPercent, MaxReforgeMaterialPercent);
        reforgeWorkPercent = Mathf.Clamp(reforgeWorkPercent, MinReforgeWorkPercent, MaxReforgeWorkPercent);
    }

    private void ResetReforging()
    {
        reforgeMaterialPercent = DefaultReforgeMaterialPercent;
        reforgeWorkPercent = DefaultReforgeWorkPercent;
    }

    private void DrawReforging(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionReforging");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_ReforgeMaterial", ref reforgeMaterialPercent, MinReforgeMaterialPercent, MaxReforgeMaterialPercent,
            "MakersMark_Settings_ReforgeMaterialTip", "MakersMark_Settings_AppliesToNewOrders");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_ReforgeWork", ref reforgeWorkPercent, MinReforgeWorkPercent, MaxReforgeWorkPercent,
            "MakersMark_Settings_ReforgeWorkTip", "MakersMark_Settings_AppliesToNewOrders");
    }
}
