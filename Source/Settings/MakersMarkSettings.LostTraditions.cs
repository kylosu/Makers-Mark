using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Settings page section: Lost traditions. Add fields here, plus a line each in the four methods below.</summary>
public partial class MakersMarkSettings
{
    public const int DefaultFragmentStudyHours = 60;

    /// <summary>
    /// Whether new lost tradition chains may start. Off stops new first fragments only (<see cref="LostChains.MayStartChain"/>);
    /// held traditions, fragments already in the world and chains in progress carry on.
    /// </summary>
    public bool lostTraditionsEnabled = true;

    /// <summary>Hours of work to study a tradition's fragments at a bench with no time of its own; a bench's own time is scaled by this ÷ 60.</summary>
    public int fragmentStudyHours = DefaultFragmentStudyHours;

    private void ExposeLostTraditions()
    {
        Scribe_Values.Look(ref lostTraditionsEnabled, "lostTraditionsEnabled", true, true);
        Scribe_Values.Look(ref fragmentStudyHours, "fragmentStudyHours", DefaultFragmentStudyHours, true);
    }

    private void ClampLostTraditions()
    {
        fragmentStudyHours = Mathf.Clamp(fragmentStudyHours, 1, 600);
    }

    private void ResetLostTraditions()
    {
        lostTraditionsEnabled = true;
        fragmentStudyHours = DefaultFragmentStudyHours;
    }

    private void DrawLostTraditions(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionLostTraditions");
        listing.CheckboxLabeled("MakersMark_Settings_LostTraditions".Translate(), ref lostTraditionsEnabled, "MakersMark_Settings_LostTraditionsTip".Translate());
        SettingsUi.NumericRow(listing, "MakersMark_Settings_FragmentStudyHours", ref fragmentStudyHours, 1, 600,
            "MakersMark_Settings_FragmentStudyHoursTip");
    }
}
