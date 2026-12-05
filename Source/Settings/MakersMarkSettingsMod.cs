using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>The mod's entry in Options > Mod settings.</summary>
public class MakersMarkSettingsMod : Mod
{
    private static MakersMarkSettingsMod instance;
    private static MakersMarkSettings settings;
    private Vector2 scroll;
    private float viewHeight = 600f;

    /// <summary>
    /// The mod does not read its settings file here: Auto Mod Config imports a preset in its own constructor, and constructors
    /// do not run in load order, so the first read waits until something asks for a value.
    /// </summary>
    public MakersMarkSettingsMod(ModContentPack content) : base(content)
    {
        instance = this;
    }

    public static MakersMarkSettings Settings => settings ??= instance.GetSettings<MakersMarkSettings>();

    public override string SettingsCategory() => "MakersMark_Settings_Category".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var resetRect = new Rect(inRect.x, inRect.yMax - 32f, 200f, 32f);
        var body = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 40f);
        var view = new Rect(0f, 0f, body.width - 18f, viewHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        // One column: the view's height is last frame's measure, and a taller page would otherwise wrap into a second column
        // outside the scroll view and leave the visible one empty.
        var listing = new Listing_Standard { maxOneColumn = true };
        listing.Begin(view);
        Settings.Draw(listing);
        viewHeight = listing.CurHeight + 12f;
        listing.End();
        Widgets.EndScrollView();
        if (Widgets.ButtonText(resetRect, "MakersMark_Settings_Reset".Translate())) Settings.ResetToDefaults();
    }

    public override void WriteSettings()
    {
        Settings.Clamp();
        base.WriteSettings();
    }
}