using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>
/// Los sitios de la casa. Cada mueble tiene su sitio de siempre; si está ocupado, los que no son para descansar pueden ir
/// a uno de los sitios de más de la casa ancha, y si no quedan, al lado del que ya está (lo de más solo se ve en la ventana grande).
/// </summary>
public static class FurnitureSpots
{
    private static readonly Slot[] None = { };
    private static readonly Slot[] LeftWall = { Slot.WallFarLeft, Slot.WallFarRight };
    private static readonly Slot[] RightWall = { Slot.WallFarRight, Slot.WallFarLeft };
    private static readonly Slot[] Ceilings = { Slot.CeilingLeft, Slot.CeilingRight };
    private static readonly Slot[] LeftFloor = { Slot.FloorFarLeft, Slot.FloorBackRight, Slot.FloorFarRight };
    private static readonly Slot[] RightFloor = { Slot.FloorFarRight, Slot.FloorBackRight, Slot.FloorFarLeft };

    /// <summary>
    /// Varios muebles en el mismo sitio: el segundo se guarda como sitio + 100, el tercero como sitio + 200...
    /// Así cada uno tiene su hueco y las partidas de antes siguen valiendo.
    /// </summary>
    private const int Step = 100;

    /// <summary>El sitio de verdad, aunque sea el segundo o el tercer mueble que hay en él.</summary>
    public static Slot Base(Slot slot) => (Slot)((int)slot % Step);

    /// <summary>Qué número hace en su sitio: 0 el primero, 1 el segundo...</summary>
    public static int Turn(Slot slot) => (int)slot / Step;

    public static bool IsExtra(Slot slot) => slot >= Slot.WallFarLeft;

    public static bool IsWall(Slot slot) => Base(slot) is Slot.WallLeft or Slot.WallRight or Slot.WallFarLeft or Slot.WallFarRight;

    public static bool IsCeiling(Slot slot) => Base(slot) is Slot.Ceiling or Slot.CeilingLeft or Slot.CeilingRight;

    /// <summary>Los sitios de más en los que cabe este mueble, por orden. Las camas y los sofás solo van en el suyo.</summary>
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

    /// <summary>Dónde ponerlo: en su sitio si está libre, si no en el primero de más que lo esté, y si no hay ninguno, junto a los que ya hay en el suyo.</summary>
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

    /// <summary>Lo que ayudan a descansar los muebles puestos: de cada sitio cuenta solo el mejor.</summary>
    public static IEnumerable<float> BestPerSpot(IEnumerable<string> placed, System.Func<ItemDef, float> pick)
        => placed.Select(Catalog.Get).OfType<ItemDef>().Where(d => pick(d) > 0).GroupBy(d => d.Slot).Select(g => g.Max(pick));
}
