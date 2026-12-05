using RimWorld;
using Verse;

namespace MakersMark;

[DefOf]
public static class MakersMarkRelicDefOf
{
    public static ThingDef MakersMark_RelicPart;

    static MakersMarkRelicDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(MakersMarkRelicDefOf)); }
}

/// <summary>
/// The ancient relic part a master uses up to reforge a lost tradition, as a seal is used for a faction's. Parts are plain items
/// found in ancient dangers (<see cref="AncientTempleLoot"/>), so the colony's parts are the ones lying on the map, not forbidden.
/// </summary>
public static class RelicParts
{
    public static bool IsRelicPart(Thing thing) => ReforgeSupplies.RelicPart.IsSupply(thing);

    /// <summary>How many relic parts lie in the colony's reach on the map, not forbidden.</summary>
    public static int Count(Map map) => ReforgeSupplies.RelicPart.Count(map);
}
