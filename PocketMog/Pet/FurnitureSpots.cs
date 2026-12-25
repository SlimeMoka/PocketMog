using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public static class FurnitureSpots
{
    private static readonly Slot[] None = { };
    private static readonly Slot[] LeftWall = { Slot.WallFarLeft, Slot.WallFarRight };
    private static readonly Slot[] RightWall = { Slot.WallFarRight, Slot.WallFarLeft };
    private static readonly Slot[] Ceilings = { Slot.CeilingLeft, Slot.CeilingRight };
    private static readonly Slot[] LeftFloor = { Slot.FloorFarLeft, Slot.FloorBackRight, Slot.FloorFarRight };
    private static readonly Slot[] RightFloor = { Slot.FloorFarRight, Slot.FloorBackRight, Slot.FloorFarLeft };

    private const int Step = 100;

    public static Slot Base(Slot slot) => (Slot)((int)slot % Step);

    public static int Turn(Slot slot) => (int)slot / Step;

    public static bool IsExtra(Slot slot) => slot >= Slot.WallFarLeft;

    public static bool IsWall(Slot slot) => Base(slot) is Slot.WallLeft or Slot.WallRight or Slot.WallFarLeft or Slot.WallFarRight;

    public static bool IsCeiling(Slot slot) => Base(slot) is Slot.Ceiling or Slot.CeilingLeft or Slot.CeilingRight;

    public static IReadOnlyList<Slot> ExtrasFor(ItemDef item)
    {
        if (item.SleepBonus > 0 || item.AwakeSave > 0)
            return None;
        return item.Slot switch
        {
            Slot.WallLeft => LeftWall,
            Slot.WallRight => RightWall,
            Slot.Ceiling => Ceilings,
            Slot.FloorLeft or Slot.FloorBack => LeftFloor,
            Slot.FloorRight => RightFloor,
            _ => None,
        };
    }

    public static bool Fits(ItemDef item, Slot slot) => item.Slot == Base(slot) || ExtrasFor(item).Contains(slot);

    public static Slot Choose(IReadOnlyDictionary<Slot, string> placed, ItemDef item)
    {
        if (!placed.ContainsKey(item.Slot))
            return item.Slot;
        foreach (var slot in ExtrasFor(item))
        {
            if (!placed.ContainsKey(slot))
                return slot;
        }

        var next = item.Slot;
        while (placed.ContainsKey(next))
            next += Step;
        return next;
    }

    public static IEnumerable<float> BestPerSpot(IEnumerable<string> placed, System.Func<ItemDef, float> pick)
        => placed.Select(Catalog.Get).OfType<ItemDef>().Where(d => pick(d) > 0).GroupBy(d => d.Slot).Select(g => g.Max(pick));
}
