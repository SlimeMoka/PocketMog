using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Lo que cuesta un trabajo en la fragua.</summary>
public readonly record struct ForgeCost(int Nuts, int Shards);

/// <summary>
/// La fragua de Mogferro: templar (sube las estadísticas), poner al día (sube la pieza a tu nivel), fundir (da esquirlas) y
/// cambiar el aspecto (la pieza conserva sus estadísticas y se ve como otra).
/// </summary>
public static class ForgeCatalog
{
    public const int MaxTemper = 5;

    /// <summary>Lo que suma cada temple a todas las estadísticas.</summary>
    public const float PerTemper = 0.05f;

    /// <summary>Descuento en nueces por cada corazón con Mogferro.</summary>
    public const float PerHeart = 0.02f;

    private static readonly ForgeCost[] TemperCosts = { new(40, 2), new(80, 4), new(140, 6), new(220, 9), new(320, 12) };

    public const int LookNuts = 60;

    public static ForgeCost TemperCost(GearItem g)
    {
        var c = TemperCosts[Math.Clamp(g.Temper, 0, MaxTemper - 1)];
        return new ForgeCost((int)(c.Nuts * RarityMult(g.Rarity)), c.Shards);
    }

    public static ForgeCost LevelCost(GearItem g, int level)
    {
        var up = Math.Max(0, level - g.Level);
        return new ForgeCost((int)((30 + (up * 5)) * RarityMult(g.Rarity)), (int)MathF.Ceiling((1 + (up / 4f)) * (g.Rarity switch { Rarity.Epic => 2f, Rarity.Rare => 1.5f, _ => 1f })));
    }

    private static float RarityMult(Rarity r) => r switch { Rarity.Epic => 1.5f, Rarity.Rare => 1.2f, _ => 1f };

    /// <summary>Esquirlas que salen al fundir una pieza (y la mitad de las que se gastaron en templarla).</summary>
    public static int Melt(GearItem g) => (g.Rarity switch { Rarity.Epic => 8, Rarity.Rare => 3, _ => 1 }) + (TemperCosts.Take(Math.Clamp(g.Temper, 0, MaxTemper)).Sum(c => c.Shards) / 2);

    /// <summary>
    /// Pone las estadísticas según el temple. Las de antes de templar se guardan en <see cref="GearItem.Raw"/>; la principal sube
    /// al menos un punto por temple, para que se note también en piezas de nivel bajo.
    /// </summary>
    public static void Apply(GearItem g)
    {
        if (g.Raw is not { Length: 5 } raw)
        {
            if (g.Temper == 0)
                return;
            g.Raw = raw = new[] { g.Atk, g.Mag, g.Def, g.Hp, g.Luck };
        }

        var main = Array.IndexOf(raw, raw.Max());
        int Stat(int i) => raw[i] <= 0 ? 0 : Math.Max((int)MathF.Round(raw[i] * (1 + (PerTemper * g.Temper))), i == main ? raw[i] + g.Temper : raw[i]);
        (g.Atk, g.Mag, g.Def, g.Hp, g.Luck) = (Stat(0), Stat(1), Stat(2), Stat(3), Stat(4));
    }

    /// <summary>Sube la pieza a ese nivel conservando su reparto y su temple.</summary>
    public static void Raise(GearItem g, int level)
    {
        if (level <= g.Level)
            return;
        var raw = g.Raw ?? new[] { g.Atk, g.Mag, g.Def, g.Hp, g.Luck };
        var k = AdventureCatalog.GearBudget(level) / AdventureCatalog.GearBudget(g.Level);
        g.Raw = raw.Select(x => x <= 0 ? 0 : Math.Max(x + 1, (int)MathF.Round(x * k))).ToArray();
        g.Level = level;
        Apply(g);
    }

    public static string LookKey(string baseId, Rarity rarity) => $"{baseId}|{(int)rarity}";

    /// <summary>El tipo de pieza y la rareza de un aspecto aprendido.</summary>
    public static (GearBase Base, Rarity Rarity)? ParseLook(string? key)
    {
        if (key?.Split('|') is not { Length: 2 } p || AdventureCatalog.Base(p[0]) is not { } b || !int.TryParse(p[1], out var r))
            return null;
        return (b, (Rarity)Math.Clamp(r, 0, 2));
    }

    /// <summary>Cómo se ve una pieza: su tipo y su rareza, o los del aspecto que lleva fundido.</summary>
    public static (string Base, Rarity Rarity) LookOf(GearItem g) => ParseLook(g.Look) is { } l && l.Base.Slot == g.Slot ? (l.Base.Id, l.Rarity) : (g.Base, g.Rarity);
}

public sealed partial class TownSim
{
    private AdventureSim Adv => sim.Adventure;

    /// <summary>No se puede trabajar con el equipo mientras está de aventura o en la torre.</summary>
    public bool ForgeOpen => !sim.Away && Adv.Data.Tower == null;

    public float ForgeDiscount => Hearts("mogferro") * ForgeCatalog.PerHeart;

    private ForgeCost Cheaper(ForgeCost c) => c with { Nuts = (int)MathF.Ceiling(c.Nuts * (1 - ForgeDiscount)) };

    /// <summary>Con una piedra de afilar, el temple no gasta esquirlas.</summary>
    public ForgeCost TemperCost(GearItem g) => Cheaper(ForgeCatalog.TemperCost(g)) is var c && Data.Whetstones > 0 ? c with { Shards = 0 } : c;

    public ForgeCost LevelCost(GearItem g) => Cheaper(ForgeCatalog.LevelCost(g, ForgeLevel(g)));

    public ForgeCost LookCost => Cheaper(new ForgeCost(ForgeCatalog.LookNuts, 0));

    /// <summary>Nivel hasta el que se puede poner al día: el del rol del arma, o el más alto de todos si la usa cualquiera.</summary>
    public int ForgeLevel(GearItem g) => g.Role is { } r ? Adv.Level(r) : Enum.GetValues<Role>().Max(Adv.Level);

    public bool Affords(ForgeCost c) => sim.Profile.Nuts >= c.Nuts && Data.Shards >= c.Shards;

    private GearItem? Piece(string id) => Adv.Data.Bag.FirstOrDefault(g => g.Id == id);

    private bool Charge(ForgeCost c)
    {
        if (!ForgeOpen || !Affords(c))
            return false;
        sim.Profile.Nuts -= c.Nuts;
        Data.Shards -= c.Shards;
        return true;
    }

    public bool Temper(string id)
    {
        if (Piece(id) is not { } g || g.Temper >= ForgeCatalog.MaxTemper || !Charge(TemperCost(g)))
            return false;
        if (Data.Whetstones > 0)
            Data.Whetstones--;
        g.Raw ??= new[] { g.Atk, g.Mag, g.Def, g.Hp, g.Luck };
        g.Temper++;
        ForgeCatalog.Apply(g);
        Data.Tempered++;
        AddCraftBond("mogferro", 3);
        return true;
    }

    /// <summary>Pone una pieza a tu nivel. Las del Bazar Kupo ya crecen solas.</summary>
    public bool RaiseLevel(string id)
    {
        if (Piece(id) is not { Kupo: null } g || g.Level >= ForgeLevel(g) || !Charge(LevelCost(g)))
            return false;
        ForgeCatalog.Raise(g, ForgeLevel(g));
        AddCraftBond("mogferro", 3);
        return true;
    }

    /// <summary>Funde una pieza: da esquirlas. Las puestas y las del Bazar, no.</summary>
    public bool CanMelt(GearItem g) => ForgeOpen && g.Kupo == null && !Adv.Data.Equipped.ContainsValue(g.Id);

    public int Melt(string id)
    {
        if (Piece(id) is not { } g || !CanMelt(g))
            return 0;
        var n = ForgeCatalog.Melt(g);
        Adv.Discard(id);
        Data.Shards += n;
        sim.Touch();
        return n;
    }

    // ---------------- Aspectos ----------------

    /// <summary>Aprende el aspecto de una pieza: se pierde la pieza y su aspecto queda para siempre.</summary>
    public bool CanLearn(GearItem g) => CanMelt(g) && !Data.Looks.Contains(ForgeCatalog.LookKey(g.Base, g.Rarity));

    public bool Learn(string id)
    {
        if (Piece(id) is not { } g || !CanLearn(g))
            return false;
        Data.Looks.Add(ForgeCatalog.LookKey(g.Base, g.Rarity));
        Adv.Discard(id);
        sim.Touch();
        return true;
    }

    /// <summary>Aspectos que se le pueden poner a una pieza: los aprendidos de su hueco (y de su rol, si es un arma) y la ropa del armario.</summary>
    public List<string> LooksFor(GearItem g)
    {
        var list = new List<string>();
        list.AddRange(Data.Looks.Where(k => ForgeCatalog.ParseLook(k) is { } l && l.Base.Slot == g.Slot && l.Base.Role == g.Role && k != ForgeCatalog.LookKey(g.Base, g.Rarity)).OrderBy(k => k, StringComparer.Ordinal));
        var skins = g.Slot switch { GearSlot.Head => SkinPart.Hat, GearSlot.Body => SkinPart.Outfit, _ => (SkinPart?)null };
        if (skins is { } part)
            list.AddRange(Catalog.SkinsFor(part).Where(i => sim.Has(i.Id)).Select(i => i.Id));
        return list;
    }

    /// <summary>Funde un aspecto en la pieza (<paramref name="look"/> nulo: vuelve al suyo, gratis).</summary>
    public bool SetLook(string id, string? look)
    {
        if (Piece(id) is not { } g || !ForgeOpen || g.Look == look)
            return false;
        if (look == null)
        {
            g.Look = null;
            sim.Touch();
            return true;
        }

        if (!LooksFor(g).Contains(look) || !Charge(LookCost))
            return false;
        g.Look = look;
        Data.Fused++;
        AddCraftBond("mogferro", 3);
        return true;
    }
}
