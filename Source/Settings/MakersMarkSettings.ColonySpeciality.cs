using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Settings page section: Colony speciality. Read live by <see cref="MasteryRules"/>, so quests in progress follow a change.</summary>
public partial class MakersMarkSettings
{
    public const int DefaultColonyItemsNeeded = 12;
    public const int DefaultSelfMadeItemsNeeded = 8;
    public const int DefaultCraftingNeeded = 14;
    public const int MinItemsNeeded = 1, MaxItemsNeeded = 100;
    public const int MinCraftingNeeded = 0, MaxCraftingNeeded = 20;

    /// <summary>Excellent-or-better items a candidate must craft.</summary>
    public int colonyItemsNeeded = DefaultColonyItemsNeeded;

    /// <summary>The same count for a candidate whose ideoligion holds the Self-made meme.</summary>
    public int selfMadeItemsNeeded = DefaultSelfMadeItemsNeeded;

    /// <summary>The Crafting level a candidate needs.</summary>
    public int craftingNeeded = DefaultCraftingNeeded;

    private void ExposeColonySpeciality()
    {
        Scribe_Values.Look(ref colonyItemsNeeded, "colonyItemsNeeded", DefaultColonyItemsNeeded, true);
        Scribe_Values.Look(ref selfMadeItemsNeeded, "selfMadeItemsNeeded", DefaultSelfMadeItemsNeeded, true);
        Scribe_Values.Look(ref craftingNeeded, "craftingNeeded", DefaultCraftingNeeded, true);
    }

    private void ClampColonySpeciality()
    {
        colonyItemsNeeded = Mathf.Clamp(colonyItemsNeeded, MinItemsNeeded, MaxItemsNeeded);
        selfMadeItemsNeeded = Mathf.Clamp(selfMadeItemsNeeded, MinItemsNeeded, MaxItemsNeeded);
        craftingNeeded = Mathf.Clamp(craftingNeeded, MinCraftingNeeded, MaxCraftingNeeded);
    }

    private void ResetColonySpeciality()
    {
        colonyItemsNeeded = DefaultColonyItemsNeeded;
        selfMadeItemsNeeded = DefaultSelfMadeItemsNeeded;
        craftingNeeded = DefaultCraftingNeeded;
    }

    private void DrawColonySpeciality(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionColonySpeciality");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_ColonyItemsNeeded", ref colonyItemsNeeded, MinItemsNeeded, MaxItemsNeeded,
            "MakersMark_Settings_ColonyItemsNeededTip");
        if (MasteryRules.SelfMadeAvailable)
            SettingsUi.NumericRow(listing, "MakersMark_Settings_SelfMadeItemsNeeded", ref selfMadeItemsNeeded, MinItemsNeeded, MaxItemsNeeded,
                "MakersMark_Settings_SelfMadeItemsNeededTip");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_CraftingNeeded", ref craftingNeeded, MinCraftingNeeded, MaxCraftingNeeded,
            "MakersMark_Settings_CraftingNeededTip");
    }
}
