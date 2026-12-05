using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>Row helpers for the settings page. Text is translated here, at draw time.</summary>
public static class SettingsUi
{
    // Text boxes need a string buffer that outlives a frame, one per row.
    private static readonly Dictionary<string, string> buffers = new Dictionary<string, string>();

    public static void ClearBuffers() => buffers.Clear();

    public static void Header(Listing_Standard listing, string headerKey)
    {
        listing.Gap(8f);
        Text.Font = GameFont.Medium;
        listing.Label(headerKey.Translate());
        Text.Font = GameFont.Small;
        listing.GapLine(6f);
    }

    /// <summary>A labelled whole-number text box clamped to min..max, with an optional tooltip and grey note under it.</summary>
    public static void NumericRow(Listing_Standard listing, string labelKey, ref int value, int min, int max, string tipKey = null, string noteKey = null)
    {
        var rect = listing.GetRect(Text.LineHeight);
        var fieldRect = rect.RightPart(0.25f);
        var labelRect = new Rect(rect.x, rect.y, rect.width - fieldRect.width - 10f, rect.height);
        Widgets.Label(labelRect, labelKey.Translate());
        buffers.TryGetValue(labelKey, out var buffer);
        Widgets.TextFieldNumeric(fieldRect, ref value, ref buffer, min, max);
        buffers[labelKey] = buffer;
        if (tipKey != null) TooltipHandler.TipRegion(rect, tipKey.Translate());
        if (Mouse.IsOver(rect)) Widgets.DrawHighlight(rect);
        if (noteKey != null) Note(listing, noteKey);
    }

    /// <summary>A labelled checkbox row with an optional tooltip.</summary>
    public static void CheckboxRow(Listing_Standard listing, string labelKey, ref bool value, string tipKey = null)
    {
        var rect = listing.GetRect(Text.LineHeight);
        Widgets.CheckboxLabeled(rect, labelKey.Translate(), ref value);
        if (tipKey != null) TooltipHandler.TipRegion(rect, tipKey.Translate());
    }

    public static void Note(Listing_Standard listing, string noteKey)
    {
        var color = GUI.color;
        GUI.color = Color.grey;
        Text.Font = GameFont.Tiny;
        listing.Label(noteKey.Translate());
        Text.Font = GameFont.Small;
        GUI.color = color;
    }
}