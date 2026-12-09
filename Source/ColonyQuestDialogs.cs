using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MakersMark;

/// <summary>
/// Lets the player pick a gear category and a candidate for a colony quest. Reused by every quest that names both. A quest whose
/// end is a trait pick shows the traits the selected category offers, so the player can see what they are choosing towards.
/// </summary>
public class Dialog_FoundingOffer : Window
{
    private const float RowHeight = 30f, TraitRowHeight = 24f, TraitsHeight = 132f, ButtonRowHeight = 40f;

    private readonly List<Pawn> candidates;
    private readonly List<GearCategory> categories;
    private readonly Action<Pawn, GearCategory> onConfirm;
    private readonly TaggedString? noCandidate;
    private readonly string titleKey, noteKey;
    private readonly bool showTraits;
    private Pawn candidate;
    private GearCategory? category;
    private Vector2 scrollCandidates, scrollCategories, scrollTraits;

    /// <param name="noteKey">A line under the title, or null for none.</param>
    /// <param name="showTraits">Show the traits the selected category can found, for quests that end in a trait pick.</param>
    public Dialog_FoundingOffer(List<Pawn> candidates, List<GearCategory> categories, Action<Pawn, GearCategory> onConfirm, string titleKey = "MakersMark_FoundingDialogTitle", TaggedString? noCandidate = null, string noteKey = null, bool showTraits = false)
    {
        this.titleKey = titleKey;
        this.noteKey = noteKey;
        this.showTraits = showTraits;
        this.noCandidate = noCandidate;
        // Best crafter first, and named already, since that is the usual pick.
        this.candidates = candidates.OrderByDescending(CraftingLevel).ThenBy(p => p.LabelShort).ToList();
        candidate = this.candidates.FirstOrDefault();
        this.categories = categories;
        this.onConfirm = onConfirm;
        doCloseX = true;
        absorbInputAroundWindow = false;
        forcePause = true;
    }

    public override Vector2 InitialSize => new Vector2(640f, showTraits ? 640f : 520f);

    private static int CraftingLevel(Pawn p) => p.skills?.GetSkill(SkillDefOf.Crafting).Level ?? 0;

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0f, 0f, inRect.width, 34f), titleKey.Translate());
        Text.Font = GameFont.Small;
        float y = 40f;
        if (noteKey != null)
        {
            string note = noteKey.Translate();
            float h = Text.CalcHeight(note, inRect.width);
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(0f, y, inRect.width, h), note);
            GUI.color = Color.white;
            y += h + 10f;
        }

        float listsBottom = inRect.height - ButtonRowHeight - 10f - (showTraits ? TraitsHeight + 10f : 0f);
        float half = inRect.width / 2f - 6f, right = half + 12f, listTop = y + 26f, listHeight = listsBottom - listTop;
        Widgets.Label(new Rect(0f, y, half, 24f), "MakersMark_FoundingPickCategory".Translate());
        Widgets.Label(new Rect(right, y, half, 24f), "MakersMark_FoundingPickCandidate".Translate());
        DoList(new Rect(0f, listTop, half, listHeight), ref scrollCategories, categories.Count, i =>
        {
            var c = categories[i];
            return (c.Label().CapitalizeFirst(), null, category == c, () => category = c);
        });
        if (candidates.Count == 0)
            Widgets.Label(new Rect(right, listTop, half, listHeight), noCandidate ?? "MakersMark_FoundingNoCandidate".Translate());
        else
            DoList(new Rect(right, listTop, half, listHeight), ref scrollCandidates, candidates.Count, i =>
            {
                var p = candidates[i];
                return (p.LabelShortCap, CraftingLevel(p).ToString(), candidate == p, () => candidate = p);
            });

        if (showTraits) DoTraits(new Rect(0f, listsBottom + 10f, inRect.width, TraitsHeight));

        var buttonRow = new Rect(0f, inRect.height - ButtonRowHeight, inRect.width, ButtonRowHeight);
        var confirm = new Rect(buttonRow.xMax - 180f, buttonRow.y + 2f, 180f, 36f);
        bool ready = category.HasValue && candidate != null;
        if (ready)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(0f, buttonRow.y, confirm.x - 12f, ButtonRowHeight), "MakersMark_FoundingSummary".Translate(candidate.LabelShort, category.Value.Label()));
            Text.Anchor = TextAnchor.UpperLeft;
        }
        if (Widgets.ButtonText(confirm, "MakersMark_FoundingConfirm".Translate(), active: ready) && ready)
        {
            onConfirm(candidate, category.Value);
            Close();
        }
        if (!ready) TooltipHandler.TipRegion(confirm, "MakersMark_FoundingPickBoth".Translate());
    }

    /// <summary>The traits the selected category offers at the quest's end, with the range each is rolled in.</summary>
    private void DoTraits(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        var inner = rect.ContractedBy(8f);
        if (!category.HasValue)
        {
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(inner, "MakersMark_FoundingTraitsNone".Translate());
            GUI.color = Color.white;
            return;
        }
        Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), "MakersMark_FoundingTraitsHeader".Translate(category.Value.Label()));
        var options = SpecialtyRoller.BonusesFor(category.Value).ToList();
        var outRect = new Rect(inner.x, inner.y + 26f, inner.width, inner.height - 26f);
        var view = new Rect(0f, 0f, outRect.width - 16f, options.Count * TraitRowHeight);
        Widgets.BeginScrollView(outRect, ref scrollTraits, view);
        for (int i = 0; i < options.Count; i++)
        {
            var bonus = options[i];
            Widgets.Label(new Rect(12f, i * TraitRowHeight, view.width - 12f, TraitRowHeight), "MakersMark_ChooseOption".Translate(bonus.Describe(bonus.minPercent), bonus.minPercent, bonus.maxPercent));
        }
        Widgets.EndScrollView();
    }

    /// <summary>A scrolling list of selectable rows, each with a label and an optional right-aligned value.</summary>
    private static void DoList(Rect rect, ref Vector2 scroll, int count, Func<int, (string label, string value, bool selected, Action select)> row)
    {
        Widgets.DrawMenuSection(rect);
        var inner = rect.ContractedBy(2f);
        var view = new Rect(0f, 0f, inner.width - 16f, count * RowHeight);
        Widgets.BeginScrollView(inner, ref scroll, view);
        Text.Anchor = TextAnchor.MiddleLeft;
        for (int i = 0; i < count; i++)
        {
            var (label, value, selected, select) = row(i);
            var r = new Rect(0f, i * RowHeight, view.width, RowHeight);
            if (selected) Widgets.DrawHighlightSelected(r);
            else if (Mouse.IsOver(r)) Widgets.DrawHighlight(r);
            var text = r.ContractedBy(8f, 0f);
            Widgets.Label(text, label);
            if (value != null)
            {
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(text, value);
                Text.Anchor = TextAnchor.MiddleLeft;
            }
            if (Widgets.ButtonInvisible(r)) select();
        }
        Text.Anchor = TextAnchor.UpperLeft;
        Widgets.EndScrollView();
    }
}

/// <summary>The founding's trait picker. Closing it keeps the founding pending; declining gives up the category.</summary>
public class Dialog_ChooseSpeciality : Window
{
    private readonly QuestPart_ChooseSpeciality part;
    private Vector2 scroll;

    public Dialog_ChooseSpeciality(QuestPart_ChooseSpeciality part)
    {
        this.part = part;
        doCloseX = true;
        absorbInputAroundWindow = false;
        forcePause = true;
    }

    public override Vector2 InitialSize => new Vector2(520f, 480f);

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0f, 0f, inRect.width, 34f), "MakersMark_ChooseDialogTitle".Translate(part.category.Label()));
        Text.Font = GameFont.Small;
        bool canChoose = part.CanChoose;
        string text = canChoose ? "MakersMark_ChooseDialogText".Translate() : "MakersMark_QuestChooseNoMaster".Translate(part.candidate?.LabelShort ?? "?", part.category.Label());
        float y = 40f, h = Text.CalcHeight(text, inRect.width);
        Widgets.Label(new Rect(0f, y, inRect.width, h), text);
        y += h + 4f;
        // The founding pick feels final; the change quest is the way back, and the player should know it before picking.
        if (canChoose && !part.change)
        {
            string note = "MakersMark_ChooseCanChangeLater".Translate();
            h = Text.CalcHeight(note, inRect.width);
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(0f, y, inRect.width, h), note);
            GUI.color = Color.white;
            y += h + 4f;
        }
        var options = SpecialtyRoller.BonusesFor(part.category).ToList();
        var outRect = new Rect(0f, y + 4f, inRect.width, inRect.height - y - 4f - 48f);
        var view = new Rect(0f, 0f, outRect.width - 16f, options.Count * 40f);
        Widgets.BeginScrollView(outRect, ref scroll, view);
        for (int i = 0; i < options.Count; i++)
        {
            var bonus = options[i];
            var row = new Rect(0f, i * 40f, view.width, 38f);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            Widgets.Label(new Rect(row.x, row.y + 6f, row.width - 130f, 30f), "MakersMark_ChooseOption".Translate(bonus.Describe(bonus.minPercent), bonus.minPercent, bonus.maxPercent));
            if (Widgets.ButtonText(new Rect(row.xMax - 120f, row.y + 3f, 120f, 32f), "MakersMark_ChoosePick".Translate(), active: canChoose) && canChoose)
            {
                part.Choose(bonus);
                Close();
            }
        }
        Widgets.EndScrollView();
        if (Widgets.ButtonText(new Rect(0f, inRect.height - 40f, 200f, 36f), "MakersMark_ChooseDecline".Translate()))
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation((part.change ? "MakersMark_ChooseDeclineChangeConfirm" : "MakersMark_ChooseDeclineConfirm").Translate(part.category.Label()), () =>
            {
                part.Decline();
                Close();
            }, destructive: true));
    }
}
