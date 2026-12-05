using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace MakersMark.DevTests;

// Startup errors. The runner counts errors only from the first batch on; this batch reads the game's whole in-memory log.
public sealed class StartupBatch : Batch
{
    private const string Clean = "makersmark.startup.startup-log-clean", NoRunic = "makersmark.startup.no-runic-without-ideology";

    public override string Id => "makersmark-startup";
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Clean, Levels.Mechanical, "the log from startup to this batch holds no error naming the mod or its namespace, and the mod logged that it loaded"),
        new PlannedCase(NoRunic, Levels.Mechanical, "without Ideology no Runic def loads, every def is Ancient with no config error, and the world drew only Ancient traditions"),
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
        n.Step(!ModsConfig.IdeologyActive, "Ideology is not active in this mod set");
        n.Step(defs.Count > 0 && defs.All(d => (d.flavour == LostFlavour.Ancient || d.flavour == LostFlavour.Archotech) && !d.ConfigErrors().Any()), "every lost tradition def is Ancient or Archotech and has no config error");
        n.Step(defs.Count(d => d.flavour == LostFlavour.Archotech) >= 8, "at least eight Archotech defs load without any DLC");
        n.Step(lost != null && lost.Drawn.Count >= 3 && lost.Drawn.All(t => t.Lost?.flavour == LostFlavour.Ancient || t.Lost?.flavour == LostFlavour.Archotech), "the world drew only Ancient and Archotech traditions");
        n.Step(lost != null && lost.Drawn.Count(t => t.Lost?.flavour == LostFlavour.Archotech) == 1 && lost.HasDrawnFlavour(LostFlavour.Archotech), "the world drew exactly one Archotech tradition without any DLC");
        n.Step(lost != null && !lost.HasDrawnFlavour(LostFlavour.Runic), "it did not mark Runic as drawn, so a later load with Ideology draws it");
        n.Step(lost != null && !lost.HasDrawnFlavour(LostFlavour.Void) && !ModsConfig.AnomalyActive, "without Anomaly no Void def loads or is drawn, and the flavour is not marked drawn");
        n.Conclude();
    }
}
