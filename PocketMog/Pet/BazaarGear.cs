using System;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>
/// Una pieza de aventura del Bazar Kupo. Se compra con sellos kupo, una de cada; usa el aspecto de <see cref="Look"/>.
/// Sus estadísticas son de pieza rara de tu nivel (crecen contigo), así que no son las mejores (las épicas dan más),
/// pero cada una tiene una habilidad especial que ninguna otra pieza tiene.
/// </summary>
public sealed record BazaarGearDef(string Id, string Look, int StampPrice, (SkillEffect Effect, float Value)[] Perks)
{
    public GearBase Base => AdventureCatalog.Base(Look)!;
}

public static class BazaarGearCatalog
{
    /// <summary>Lo que valen frente a una pieza normal de su nivel (las raras ×1,35 y las épicas ×1,8 con algo de azar).</summary>
    public const float StatMult = 1.3f;

    public static readonly BazaarGearDef[] All =
    {
        // Cabeza.
        new("kg_postcap", "cap_wide", 45, new[] { (SkillEffect.Loot, 15f), (SkillEffect.Stamina, 15f) }),
        new("kg_starhelm", "helm_winged", 50, new[] { (SkillEffect.Rescue, 12f) }),
        new("kg_pomcrown", "circlet_flowers", 50, new[] { (SkillEffect.Xp, 15f), (SkillEffect.Heal, 8f) }),

        // Cuerpo.
        new("kg_travelcoat", "tunic_cape", 50, new[] { (SkillEffect.Food, 25f), (SkillEffect.Stamina, 25f), (SkillEffect.Mend, 25f) }),
        new("kg_pomplate", "plate_gold", 60, new[] { (SkillEffect.Grit, 1f), (SkillEffect.Def, 5f) }),
        new("kg_starcloak", "robe_night", 60, new[] { (SkillEffect.Rare, 20f), (SkillEffect.Luck, 10f) }),

        // Armas (una por rol).
        new("kg_mogblade", "sword_moogle", 65, new[] { (SkillEffect.Heal, 15f), (SkillEffect.Grit, 1f) }),
        new("kg_moonstaff", "staff_moon", 65, new[] { (SkillEffect.Mend, 40f), (SkillEffect.Hp, 8f) }),
        new("kg_lumberaxe", "axe_wood", 65, new[] { (SkillEffect.Win, 4f) }),
        new("kg_leafbow", "bow_leaf", 65, new[] { (SkillEffect.Loot, 20f), (SkillEffect.Luck, 12f) }),
        new("kg_crystalrod", "rod_crystal", 65, new[] { (SkillEffect.Xp, 20f), (SkillEffect.Mag, 6f) }),
    };

    public static BazaarGearDef? Get(string? id) => id == null ? null : All.FirstOrDefault(g => g.Id == id);

    /// <summary>Pone las estadísticas de la pieza a ese nivel (sin azar: siempre las mismas para el mismo nivel).</summary>
    public static void SetLevel(GearItem g, int level)
    {
        if (Get(g.Kupo) is not { } def)
            return;
        var b = def.Base;
        var budget = AdventureCatalog.GearBudget(level) * StatMult;
        int Stat(float weight, float scale = 1) => weight <= 0 ? 0 : Math.Max(1, (int)MathF.Round(budget * weight * scale));
        g.Level = level;
        g.Atk = Stat(b.Atk);
        g.Mag = Stat(b.Mag);
        g.Def = Stat(b.Def);
        g.Hp = Stat(b.Hp, 4);
        g.Luck = Stat(b.Luck);

        // Si está templada, el temple va sobre las estadísticas nuevas.
        g.Raw = null;
        ForgeCatalog.Apply(g);
    }
}

public sealed partial class AdventureSim
{
    /// <summary>Ya tiene esa pieza del Bazar en la bolsa.</summary>
    public bool HasKupoGear(string id) => Data.Bag.Any(g => g.Kupo == id);

    /// <summary>Nivel al que va una pieza del Bazar: el de su rol si es arma; el del rol que llevas si no.</summary>
    public int KupoLevel(GearItem g) => Level(g.Role ?? Data.Role);

    /// <summary>Las piezas del Bazar crecen contigo: se ponen a tu nivel actual.</summary>
    public void RefreshKupoGear()
    {
        foreach (var g in Data.Bag)
        {
            if (g.Kupo != null && g.Level != KupoLevel(g))
                BazaarGearCatalog.SetLevel(g, KupoLevel(g));
        }
    }

    /// <summary>Habilidades especiales de las piezas del Bazar que lleva puestas (las armas, solo con su rol).</summary>
    private float KupoPerks(Role role, SkillEffect effect)
    {
        var total = 0f;
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            if (Equipped(slot) is not { Kupo: { } kupo } g || (g.Role != null && g.Role != role) || BazaarGearCatalog.Get(kupo) is not { } def)
                continue;
            total += def.Perks.Where(p => p.Effect == effect).Sum(p => p.Value);
        }

        return total;
    }

    /// <summary>Compra una pieza del Bazar con sellos kupo (una de cada, y con sitio en la bolsa).</summary>
    public ActionResult BuyKupoGear(string id)
    {
        if (BazaarGearCatalog.Get(id) is not { } def)
            return ActionResult.NoItem;
        if (Away)
            return ActionResult.Away;
        if (HasKupoGear(id))
            return ActionResult.Owned;
        if (Data.Bag.Count >= AdventureCatalog.BagSize)
            return ActionResult.Full;
        if (sim.Profile.Stamps < def.StampPrice)
            return ActionResult.NoStamps;
        sim.Profile.Stamps -= def.StampPrice;
        sim.Profile.StampsSpent += def.StampPrice;
        sim.Profile.Flags.Add("special_bought");
        var b = def.Base;
        var g = new GearItem { Id = Guid.NewGuid().ToString("N")[..10], Base = b.Id, Slot = b.Slot, Role = b.Role, Rarity = Rarity.Rare, Kupo = id };
        BazaarGearCatalog.SetLevel(g, KupoLevel(g));
        Data.Bag.Add(g);
        sim.Touch();
        return ActionResult.Ok;
    }
}
