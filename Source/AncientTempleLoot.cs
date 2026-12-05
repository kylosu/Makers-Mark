using RimWorld;
using Verse;

namespace MakersMark;

/// <summary>
/// Adds the first fragment and relic part drops to ancient dangers once every def and patch has loaded. Loot mods such as [FSF]
/// Better Exploration Loot replace the temple's loot table, sometimes with one that picks a single option by weight, so options
/// added by an XML patch either fail to load or are wiped. Wrapping whatever table ended up in place keeps its loot as it is and
/// rolls these two on top, whatever the load order. The chances are in <see cref="LostChainDef"/>.
/// </summary>
[StaticConstructorOnStartup]
public static class AncientTempleLoot
{
    public const string TempleDefName = "MapGen_AncientTempleContents";

    static AncientTempleLoot()
    {
        var temple = DefDatabase<ThingSetMakerDef>.GetNamedSilentFail(TempleDefName);
        var settings = LostChainDefOf.MakersMark_LostChainSettings;
        if (temple?.root == null || settings == null) return;

        var sum = new ThingSetMaker_Sum { options = new System.Collections.Generic.List<ThingSetMaker_Sum.Option>() };
        sum.options.Add(new ThingSetMaker_Sum.Option { chance = 1f, thingSetMaker = temple.root });

        if (settings.templeFragmentChance > 0f)
            sum.options.Add(New(settings.templeFragmentChance, new ThingSetMaker_LostFragment()));

        var part = MakersMarkRelicDefOf.MakersMark_RelicPart;
        if (part != null && settings.templeRelicPartChance > 0f)
        {
            var parts = new ThingSetMaker_StackCount();
            parts.fixedParams.filter = new ThingFilter();
            parts.fixedParams.filter.SetAllow(part, true);
            parts.fixedParams.countRange = settings.templeRelicPartCount;
            sum.options.Add(New(settings.templeRelicPartChance, parts));
        }

        // The old root resolved with its def; only the new options need it.
        temple.root = sum;
    }

    private static ThingSetMaker_Sum.Option New(float chance, ThingSetMaker maker)
    {
        maker.ResolveReferences();
        return new ThingSetMaker_Sum.Option { chance = chance, thingSetMaker = maker };
    }
}
