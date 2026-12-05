using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace MakersMark.DevTests;

// Startup errors. The runner counts errors only from the first batch on; this batch reads the game's whole in-memory log.
public sealed class StartupBatch : Batch
{
    private const string Clean = "makersmark.startup.startup-log-clean", NoRunic = "makersmark.startup.flavours-follow-their-dlc",
        EffectTable = "makersmark.startup.effect-table-complete";

    public override string Id => "makersmark-startup";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Clean, Levels.Mechanical, "the log from startup to this batch holds no error naming the mod or its namespace, and the mod logged that it loaded"),
        new PlannedCase(NoRunic, Levels.Mechanical, "Runic defs load and draw only with Ideology, Void ones only with Anomaly (content enabled to draw), Archotech always, with no config error and nothing marked drawn for a missing DLC"),
        new PlannedCase(EffectTable, Levels.Mechanical, "every lost effect has exactly one row in the effect table, fitting at least one gear category, with its English label, value and description keys, and a mote key where its row shows a mote"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var c = ctx.Begin(Clean);
        var errors = Log.Messages.Where(m => (m.type == LogMessageType.Error || m.type == LogMessageType.Warning)
            && ((m.text ?? "").Contains("Maker's Mark") || (m.text ?? "").Contains("MakersMark") || (m.StackTrace ?? "").Contains("MakersMark")))
            .Where(m => !(m.text ?? "").Contains("[Maker's Mark tests]")).ToList();
        bool loaded = Log.Messages.Any(m => (m.text ?? "").StartsWith("[Maker's Mark] Loaded"));
        // The game keeps the newest 1000 messages and drops the oldest, so a full queue may no longer hold startup.
        int kept = Log.Messages.Count();
        c.Observe("errorsAndWarnings", errors.Count).Observe("messagesKept", kept);
        foreach (var e in errors.Take(3)) c.Note("logged: " + e.text.Split('\n')[0]);
        if (kept >= 1000)
            c.NotApplicable("the game's log is full (1000 messages), so startup may have been dropped; run this batch first in a fresh launch");
        else
        {
            c.Step(loaded, "the mod logged that it loaded");
            c.Step(errors.Count == 0, "no error or warning naming the mod was logged at startup");
            c.Conclude();
        }

        var n = ctx.Begin(NoRunic);
        var defs = DefDatabase<LostTraditionDef>.AllDefsListForReading;
        var lost = LostTraditions.Current;
        n.Observe("ideology", ModsConfig.IdeologyActive).Observe("defs", defs.Count);
        bool ideology = ModsConfig.IdeologyActive, anomaly = ModsConfig.AnomalyActive;
        n.Observe("anomaly", anomaly);
        n.Step(defs.Count > 0 && defs.All(d => !d.ConfigErrors().Any()), "every lost tradition def has no config error");
        n.Step(defs.All(d => d.flavour == LostFlavour.Ancient || d.flavour == LostFlavour.Archotech || d.flavour == LostFlavour.Runic && ideology || d.flavour == LostFlavour.Void && anomaly), "no def of a flavour whose DLC is missing loads");
        n.Step(defs.Count(d => d.flavour == LostFlavour.Archotech) >= 8, "at least eight Archotech defs load without any DLC");
        n.Step(ideology == defs.Any(d => d.flavour == LostFlavour.Runic), "Runic defs load exactly when Ideology is active");
        n.Step(anomaly == defs.Any(d => d.flavour == LostFlavour.Void), "Void defs load exactly when Anomaly is active");
        n.Step(lost != null && lost.Drawn.Count >= 3 && lost.Drawn.All(t => t.Lost != null), "the world drew its traditions, every one with a def");
        n.Step(lost != null && lost.Drawn.Count(t => t.Lost?.flavour == LostFlavour.Archotech) == 1 && lost.HasDrawnFlavour(LostFlavour.Archotech), "the world drew exactly one Archotech tradition without any DLC");
        n.Step(lost != null && lost.HasDrawnFlavour(LostFlavour.Runic) == ideology && lost.Drawn.Any(t => t.Lost?.flavour == LostFlavour.Runic) == ideology, "Runic is drawn, and marked drawn, only with Ideology");
        n.Step(lost != null && lost.Drawn.Any(t => t.Lost?.flavour == LostFlavour.Void) == LostFlavours.AnomalyContentEnabled && (anomaly || !lost.HasDrawnFlavour(LostFlavour.Void)), "Void is drawn only with Anomaly content enabled, and never marked drawn without Anomaly");
        n.Conclude();

        var t = ctx.Begin(EffectTable);
        var problems = LostEffectsTable.Problems();
        t.Observe("rows", LostEffectsTable.All.Count).Observe("problems", problems.Count);
        foreach (var p in problems.Take(3)) t.Note(p);
        t.Step(problems.Count == 0, "the effect table check finds nothing missing");
        t.Conclude();
    }
}
