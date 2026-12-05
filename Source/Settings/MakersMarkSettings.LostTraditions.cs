using Verse;

namespace MakersMark;

/// <summary>Settings page section: Lost traditions. Add fields here, plus a line each in the four methods below.</summary>
public partial class MakersMarkSettings
{
    private void ExposeLostTraditions()
    {
        Scribe_Values.Look(ref voidTollsEnabled, "voidTollsEnabled", true, true);
    }

    private void ClampLostTraditions()
    {
    }

    private void ResetLostTraditions()
    {
        voidTollsEnabled = true;
    }

    private void DrawLostTraditions(Listing_Standard listing)
    {
        // Void tolls come with Anomaly's Void effects, so the row is hidden without it.
        if (ModsConfig.AnomalyActive)
            SettingsUi.CheckboxRow(listing, "MakersMark_Settings_VoidTolls", ref voidTollsEnabled, "MakersMark_Settings_VoidTollsTip");
    }

    /// <summary>Whether Void effects carry their tolls. Off: the effects keep working and the tolls stop.</summary>
    public bool voidTollsEnabled = true;
}
