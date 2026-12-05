using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Settings page section: Reforging.</summary>
public partial class MakersMarkSettings
{
    public const int DefaultReforgeMaterialPercent = 25;
    public const int DefaultReforgeWorkPercent = 100;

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
        reforgeMaterialPercent = Mathf.Clamp(reforgeMaterialPercent, 0, 200);
        reforgeWorkPercent = Mathf.Clamp(reforgeWorkPercent, 10, 1000);
    }

    private void ResetReforging()
    {
        reforgeMaterialPercent = DefaultReforgeMaterialPercent;
        reforgeWorkPercent = DefaultReforgeWorkPercent;
    }

    private void DrawReforging(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionReforging");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_ReforgeMaterial", ref reforgeMaterialPercent, 0, 200,
            "MakersMark_Settings_ReforgeMaterialTip", "MakersMark_Settings_AppliesToNewOrders");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_ReforgeWork", ref reforgeWorkPercent, 10, 1000,
            "MakersMark_Settings_ReforgeWorkTip", "MakersMark_Settings_AppliesToNewOrders");
    }
}
