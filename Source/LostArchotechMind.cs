using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// The size of the Soothe aura, on its mood thought def: how far from a wearer the lift reaches. The lift itself is the thought's
/// stage mood effect. The game's psychic soother is a map-wide game condition, not a proximity effect, so this reuses its shape
/// (a situational thought scaled by psychic sensitivity) with a worker that looks for wearers nearby.
/// </summary>
public class SootheAuraExtension : DefModExtension
{
    /// <summary>Cells from the wearer, measured on the ground.</summary>
    public float radius = 6f;
}

/// <summary>
/// The mood lift of <see cref="LostEffect.SootheAura"/>: active for a colonist who wears the item or stands within its radius of
/// a colonist who does. A thought is held once per pawn, so any number of wearers near give one lift.
/// </summary>
public sealed class ThoughtWorker_SootheAura : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (!p.Spawned || !p.IsColonist) return ThoughtState.Inactive;
        float radius = def.GetModExtension<SootheAuraExtension>()?.radius ?? 6f;
        var colonists = p.Map.mapPawns.FreeColonistsSpawned;
        for (int i = 0; i < colonists.Count; i++)
        {
            var wearer = colonists[i];
            if (wearer.Position.InHorDistOf(p.Position, radius) && LostEffects.OnPawn(wearer, LostEffect.SootheAura))
                return ThoughtState.ActiveAtStage(0);
        }
        return ThoughtState.Inactive;
    }
}

/// <summary>
/// A lower mental break threshold for a pawn with <see cref="LostEffect.CalmMind"/>. Added to the MentalBreakThreshold stat at
/// startup. The stat's own minimum applies after it.
/// </summary>
public class StatPart_LostCalmMind : StatPart
{
    /// <summary>How far the threshold falls: 0.10, so the default 35% becomes 25%. A starting value.</summary>
    public const float Offset = 0.10f;

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.HasThing && LostEffects.OnPawn(req.Thing as Pawn, LostEffect.CalmMind)) val -= Offset;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing || !(req.Thing is Pawn pawn) || !LostEffects.OnPawn(pawn, LostEffect.CalmMind)) return null;
        return "MakersMark_LostEffect_CalmMindPart".Translate(Offset.ToString("P0"), LostEffects.SourcesOnPawn(pawn, LostEffect.CalmMind)).Resolve();
    }
}

[StaticConstructorOnStartup]
public static class LostArchotechMindStats
{
    static LostArchotechMindStats()
    {
        var stat = DefDatabase<StatDef>.GetNamed("MentalBreakThreshold");
        stat.parts ??= new List<StatPart>();
        if (!stat.parts.Any(p => p is StatPart_LostCalmMind)) stat.parts.Add(new StatPart_LostCalmMind { parentStat = stat });
    }
}
