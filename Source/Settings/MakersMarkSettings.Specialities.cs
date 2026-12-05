using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Settings page section: Specialities.</summary>
public partial class MakersMarkSettings
{
    public const int DefaultSpecialistChancePercent = 60;
    public const int DefaultTraitStrengthPercent = 100;
    public const int MinSpecialistChancePercent = 0, MaxSpecialistChancePercent = 100;
    public const int MinTraitStrengthPercent = 0, MaxTraitStrengthPercent = 300;

    /// <summary>The chance a faction specialises, in whole percent.</summary>
    public int specialistChancePercent = DefaultSpecialistChancePercent;

    /// <summary>
    /// How strong every trait on gear is, in whole percent of its rolled size (<see cref="Tradition.EffectivePercent"/>). Read
    /// each time a trait's size is asked for, so a change shows in a running game.
    /// </summary>
    public int traitStrengthPercent = DefaultTraitStrengthPercent;

    private void ExposeSpecialities()
    {
        Scribe_Values.Look(ref specialistChancePercent, "specialistChancePercent", DefaultSpecialistChancePercent, true);
        Scribe_Values.Look(ref traitStrengthPercent, "traitStrengthPercent", DefaultTraitStrengthPercent, true);
    }

    private void ClampSpecialities()
    {
        specialistChancePercent = Mathf.Clamp(specialistChancePercent, MinSpecialistChancePercent, MaxSpecialistChancePercent);
        traitStrengthPercent = Mathf.Clamp(traitStrengthPercent, MinTraitStrengthPercent, MaxTraitStrengthPercent);
    }

    private void ResetSpecialities()
    {
        specialistChancePercent = DefaultSpecialistChancePercent;
        traitStrengthPercent = DefaultTraitStrengthPercent;
    }

    private void DrawSpecialities(Listing_Standard listing)
    {
        SettingsUi.Header(listing, "MakersMark_Settings_SectionSpecialities");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_SpecialistChance", ref specialistChancePercent, MinSpecialistChancePercent, MaxSpecialistChancePercent,
            "MakersMark_Settings_SpecialistChanceTip", "MakersMark_Settings_AppliesToNewWorlds");
        SettingsUi.NumericRow(listing, "MakersMark_Settings_TraitStrength", ref traitStrengthPercent, MinTraitStrengthPercent, MaxTraitStrengthPercent,
            "MakersMark_Settings_TraitStrengthTip", "MakersMark_Settings_TraitStrengthNote");
    }
}
