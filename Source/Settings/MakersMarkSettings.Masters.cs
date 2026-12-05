using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Settings page section: Masters.</summary>
public partial class MakersMarkSettings
{
    public const int DefaultFewestMasters = 1, DefaultMostMasters = 3, MaxMastersPerFaction = 5;
    public const int DefaultReplacementDays = 60, MaxReplacementDays = 600;
    public const int DefaultWanderingMasterPercent = 100, MaxWanderingMasterPercent = 1000;

    /// <summary>The roster cap of a new specialist is rolled between these two, both included. Zero means no masters.</summary>
    public int fewestMasters = DefaultFewestMasters, mostMasters = DefaultMostMasters;

    /// <summary>In-game days a faction takes to replace a master who left.</summary>
    public int replacementDays = DefaultReplacementDays;

    /// <summary>Scales the wandering master incident's base chance, in whole percent.</summary>
    public int wanderingMasterPercent = DefaultWanderingMasterPercent;

    private void ExposeMasters()
    {
        Scribe_Values.Look(ref fewestMasters, "fewestMasters", DefaultFewestMasters, true);
        Scribe_Values.Look(ref mostMasters, "mostMasters", DefaultMostMasters, true);
        Scribe_Values.Look(ref replacementDays, "replacementDays", DefaultReplacementDays, true);
        Scribe_Values.Look(ref wanderingMasterPercent, "wanderingMasterPercent", DefaultWanderingMasterPercent, true);
    }

    private void ClampMasters()
    {
        fewestMasters = Mathf.Clamp(fewestMasters, 0, MaxMastersPerFaction);
        mostMasters = Mathf.Clamp(mostMasters, 0, MaxMastersPerFaction);
        // Fewest typed above most raises most to match.
        if (mostMasters < fewestMasters) mostMasters = fewestMasters;
        replacementDays = Mathf.Clamp(replacementDays, 1, MaxReplacementDays);
        wanderingMasterPercent = Mathf.Clamp(wanderingMasterPercent, 0, MaxWanderingMasterPercent);
    }

    private void ResetMasters()
    {
        fewestMasters = DefaultFewestMasters;
        mostMasters = DefaultMostMasters;
        replacementDays = DefaultReplacementDays;
        wanderingMasterPercent = DefaultWanderingMasterPercent;
    }

    private void DrawMasters(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionMasters");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_FewestMasters", ref fewestMasters, 0, MaxMastersPerFaction,
            "MakersMark_Settings_FewestMastersTip");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_MostMasters", ref mostMasters, 0, MaxMastersPerFaction,
            "MakersMark_Settings_MostMastersTip", "MakersMark_Settings_AppliesToNewWorlds");
        // Typing fewest above most raises most; the buffer of the most row is dropped so it shows the new value.
        if (mostMasters < fewestMasters)
        {
            mostMasters = fewestMasters;
            SettingsUi.ClearBuffers();
        }
        SettingsUi.NumericRow(listing, "MakersMark_Settings_ReplacementDays", ref replacementDays, 1, MaxReplacementDays,
            "MakersMark_Settings_ReplacementDaysTip");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_WanderingMasterPercent", ref wanderingMasterPercent, 0, MaxWanderingMasterPercent,
            "MakersMark_Settings_WanderingMasterPercentTip");
    }
}
