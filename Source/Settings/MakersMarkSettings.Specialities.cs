using UnityEngine;
using Verse;

namespace MakersMark;

public partial class MakersMarkSettings
{
    public const int DefaultSpecialistChancePercent = 60;

    /// <summary>The chance a faction specialises, in whole percent.</summary>
    public int specialistChancePercent = DefaultSpecialistChancePercent;

    private void ExposeSpecialities()
    {
        Scribe_Values.Look(ref specialistChancePercent, "specialistChancePercent", DefaultSpecialistChancePercent, true);
    }

    private void ClampSpecialities()
    {
        specialistChancePercent = Mathf.Clamp(specialistChancePercent, 0, 100);
    }

    private void ResetSpecialities()
    {
        specialistChancePercent = DefaultSpecialistChancePercent;
    }

    private void DrawSpecialities(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionSpecialities");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_SpecialistChance", ref specialistChancePercent, 0, 100,
            "MakersMark_Settings_SpecialistChanceTip", "MakersMark_Settings_AppliesToNewWorlds");
    }
}