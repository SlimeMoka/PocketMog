using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum SmithKind
{
    /// <summary>Un arma, un yelmo o una armadura, con sus estadísticas ya puestas.</summary>
    Gear,

    /// <summary>Lingotes, mineral, herramientas...</summary>
    Good,

    /// <summary>Un mueble de forja, que solo vende Mogferro.</summary>
    Decor,
}

public enum SmithResult
{
    Ok,
    Sold,
    Poor,
    Full,
    Busy,
}

/// <summary>Un hueco de la estantería de Mogferro.</summary>
public sealed class SmithWare
{
    public SmithKind Kind { get; set; }

    /// <summary>Id del material o del mueble (vacío en las piezas de equipo).</summary>
    public string Item { get; set; } = string.Empty;

    public GearItem? Gear { get; set; }

    public bool Sold { get; set; }
}

/// <summary>Un material de la fragua: lo que cuesta y lo que da (esquirlas, piedras, ramas o piedras de afilar).</summary>
public sealed record SmithGood(string Id, Rarity Rarity, int Nuts, int Weight, int Shards = 0, int Stones = 0, int Branches = 0, int Whetstones = 0);

/// <summary>Lo que vende Mogferro: ocho huecos elegidos al azar que cambian cada tres días.</summary>
public static class SmithCatalog
{
    public const int Shelf = 8;
    public const int Days = 3;

    public static readonly SmithGood[] Goods =
    {
        new("ore", Rarity.Common, 60, 5, Stones: 6),
        new("ingot_iron", Rarity.Common, 100, 5, Shards: 3),
        new("toolbox", Rarity.Common, 90, 4, Stones: 4, Branches: 6),
        new("whetstone", Rarity.Rare, 110, 3, Whetstones: 1),
        new("ingot_mythril", Rarity.Epic, 240, 2, Shards: 8),
    };

    /// <summary>Lo que se hace a golpe de martillo: nada de telas, cuero, libros ni bolas de cristal.</summary>
    private static readonly HashSet<string> Families = new() { "helm", "plate", "sword", "axe", "greataxe", "daggers", "gun" };

    private static readonly HashSet<string> Extras = new() { "circlet", "circlet_tiara", "circlet_laurel", "wraps_iron", "staff_ring", "staff_moon", "rod_moon" };

    public static readonly GearBase[] Bases = AdventureCatalog.Bases.Where(b => Families.Contains(b.FamilyId) || Extras.Contains(b.Id)).ToArray();

    public static readonly ItemDef[] Decors = Catalog.Furniture.Where(f => f.Smith).ToArray();

    public static SmithGood Good(string id) => Goods.FirstOrDefault(g => g.Id == id) ?? Goods[0];

    /// <summary>Precio sin el descuento por cariño. Las piezas cuestan bastante más de lo que dan al venderlas, y las templadas, un poco más.</summary>
    public static int Price(SmithWare w) => w.Kind switch
    {
        SmithKind.Gear => (int)(AdventureCatalog.GearPrice(w.Gear!) * 4 * (1 + (0.12f * w.Gear!.Temper))),
        SmithKind.Good => Good(w.Item).Nuts,
        _ => Catalog.Get(w.Item)?.Price ?? 0,
    };

    public static Rarity RarityOf(SmithWare w) => w.Kind switch
    {
        SmithKind.Gear => w.Gear!.Rarity,
        SmithKind.Good => Good(w.Item).Rarity,
        _ => Rarity.Epic,
    };
}

public sealed partial class TownSim
{
    /// <summary>Número de la tanda de género que toca (cambia cada tres días, a la hora en que cambia el día).</summary>
    private (int Batch, int Left) SmithTime()
    {
        var day = DateOnly.ParseExact(DailyCatalog.GameDay(sim.Now), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).DayNumber;
        return (day / SmithCatalog.Days, SmithCatalog.Days - (day % SmithCatalog.Days));
    }

    /// <summary>Días que faltan para que cambie el género (de 1 a 3).</summary>
    public int SmithDaysLeft => SmithTime().Left;

    /// <summary>Lo que hay ahora en la estantería.</summary>
    public IReadOnlyList<SmithWare> SmithStock
    {
        get
        {
            var d = Data;
            var batch = SmithTime().Batch;

            // Por si una versión futura quita algo de lo que había a la venta.
            var broken = d.SmithStock.Count != SmithCatalog.Shelf || d.SmithStock.Any(w => w.Kind switch
            {
                SmithKind.Gear => w.Gear == null || AdventureCatalog.Base(w.Gear.Base) == null,
                SmithKind.Good => SmithCatalog.Goods.All(g => g.Id != w.Item),
                _ => Catalog.Get(w.Item) == null,
            });
            if (d.SmithBatch == batch && !broken)
                return d.SmithStock;
            d.SmithBatch = batch;
            d.SmithStock.Clear();
            for (var i = 0; i < SmithCatalog.Shelf; i++)
                d.SmithStock.Add(MakeWare(d.SmithStock));
            sim.Touch();
            return d.SmithStock;
        }
    }

    /// <summary>Una cosa al azar: más de la mitad son piezas de equipo; lo demás, materiales y, con suerte, un mueble de forja que aún no se tenga.</summary>
    private SmithWare MakeWare(List<SmithWare> have)
    {
        var roll = rng.NextDouble();
        if (roll < 0.13)
        {
            var left = SmithCatalog.Decors.Where(f => !sim.Has(f.Id) && have.All(w => w.Item != f.Id)).ToList();
            if (left.Count > 0)
                return new SmithWare { Kind = SmithKind.Decor, Item = left[rng.Next(left.Count)].Id };
        }
        else if (roll < 0.36)
        {
            var goods = SmithCatalog.Goods.Where(g => have.Count(w => w.Item == g.Id) < 2).ToList();
            var pick = rng.Next(goods.Sum(g => g.Weight));
            foreach (var g in goods)
            {
                pick -= g.Weight;
                if (pick < 0)
                    return new SmithWare { Kind = SmithKind.Good, Item = g.Id };
            }
        }

        var b = SmithCatalog.Bases[rng.Next(SmithCatalog.Bases.Length)];
        var rare = rng.NextDouble();
        var rarity = rare < 0.5 ? Rarity.Common : rare < 0.84 ? Rarity.Rare : Rarity.Epic;
        var top = b.Role is { } r ? Adv.Level(r) : Enum.GetValues<Role>().Max(Adv.Level);
        var gear = AdventureCatalog.MakeGear(rng, b, Math.Clamp(top + rng.Next(-2, 2), 1, AdventureCatalog.MaxLevel), rarity);

        // Algunas de las buenas ya vienen templadas de casa.
        if (rarity != Rarity.Common && rng.NextDouble() < 0.35)
        {
            gear.Temper = rng.Next(1, 4);
            ForgeCatalog.Apply(gear);
        }

        return new SmithWare { Kind = SmithKind.Gear, Gear = gear };
    }

    public int SmithPrice(SmithWare w) => Cheaper(new ForgeCost(SmithCatalog.Price(w), 0)).Nuts;

    public SmithResult BuyWare(int index, SmithWare? seen = null)
    {
        var stock = SmithStock;
        if (index < 0 || index >= stock.Count || stock[index] is not { Sold: false } w || (seen != null && seen.Item != w.Item))
            return SmithResult.Sold;
        if (!ForgeOpen)
            return SmithResult.Busy;
        var price = SmithPrice(w);
        if (sim.Profile.Nuts < price)
            return SmithResult.Poor;
        if (w.Kind == SmithKind.Gear && Adv.Data.Bag.Count >= AdventureCatalog.BagSize)
            return SmithResult.Full;
        sim.Profile.Nuts -= price;
        w.Sold = true;
        switch (w.Kind)
        {
            case SmithKind.Gear:
                Adv.Data.Bag.Add(Copy(w.Gear!));
                break;
            case SmithKind.Decor:
                sim.Profile.Owned.Add(w.Item);
                break;
            default:
                var g = SmithCatalog.Good(w.Item);
                Data.Shards += g.Shards;
                Data.Whetstones += g.Whetstones;
                if (g.Stones > 0)
                    Data.Pocket["stone"] = Data.Pocket.GetValueOrDefault("stone") + g.Stones;
                if (g.Branches > 0)
                    Data.Pocket["branch"] = Data.Pocket.GetValueOrDefault("branch") + g.Branches;
                break;
        }

        AddCraftBond("mogferro", 3);
        sim.Touch();
        return SmithResult.Ok;
    }

    /// <summary>La pieza que se lleva es otra: lo que se le haga después no cambia la del hueco vendido.</summary>
    private static GearItem Copy(GearItem g) => new()
    {
        Id = Guid.NewGuid().ToString("N")[..10], Base = g.Base, Slot = g.Slot, Rarity = g.Rarity, Level = g.Level, Role = g.Role,
        Atk = g.Atk, Mag = g.Mag, Def = g.Def, Hp = g.Hp, Luck = g.Luck, Temper = g.Temper, Raw = g.Raw?.ToArray(),
    };
}
