using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum SkillEffect
{
    Atk,

    Mag,

    Def,

    Hp,

    Luck,

    Win,

    Grit,

    Rescue,

    Loot,

    Rare,

    Xp,

    Food,

    Stamina,

    Mend,

    Heal,
}

public sealed record AdvSkillDef(string Id, Role? Role, string? Spec, int Branch, int Tier, int MaxRank, SkillEffect Effect, float PerRank)
{
    public int MinLevel { get; init; }
}

public sealed record SpecDef(string Id, Role Role, (SkillEffect Effect, float Value)[] Passive);

public static class SkillCatalog
{
    public const int SpecLevel = 5;

    public const int MasteryLevel = 30;

    public static readonly SpecDef[] Specs =
    {
        new("paladin", Role.Tank, new[] { (SkillEffect.Def, 8f), (SkillEffect.Mend, 20f), (SkillEffect.Heal, 15f) }),
        new("warrior", Role.Tank, new[] { (SkillEffect.Hp, 8f), (SkillEffect.Atk, 6f), (SkillEffect.Loot, 8f) }),
        new("whitemage", Role.Healer, new[] { (SkillEffect.Mag, 8f), (SkillEffect.Mend, 15f), (SkillEffect.Heal, 15f) }),
        new("astrologian", Role.Healer, new[] { (SkillEffect.Luck, 12f), (SkillEffect.Rare, 6f) }),
        new("monk", Role.Melee, new[] { (SkillEffect.Atk, 8f), (SkillEffect.Win, 2f) }),
        new("ninja", Role.Melee, new[] { (SkillEffect.Luck, 8f), (SkillEffect.Loot, 8f) }),
        new("bard", Role.Ranged, new[] { (SkillEffect.Luck, 8f), (SkillEffect.Xp, 6f), (SkillEffect.Win, 7f) }),
        new("machinist", Role.Ranged, new[] { (SkillEffect.Atk, 10f), (SkillEffect.Win, 4f) }),
        new("blackmage", Role.Caster, new[] { (SkillEffect.Mag, 12f) }),
        new("summoner", Role.Caster, new[] { (SkillEffect.Mag, 6f), (SkillEffect.Win, 2f) }),
    };

    public static readonly AdvSkillDef[] Skills =
    {
        new("trv_xp", null, null, 0, 0, 3, SkillEffect.Xp, 4),
        new("trv_food", null, null, 0, 1, 3, SkillEffect.Food, 8),
        new("trv_stamina", null, null, 0, 2, 3, SkillEffect.Stamina, 8),
        new("trv_loot", null, null, 0, 3, 3, SkillEffect.Loot, 6),
        new("trv_keen", null, null, 0, 4, 3, SkillEffect.Rare, 5) { MinLevel = MasteryLevel },

        new("tank_def", Role.Tank, null, 1, 0, 3, SkillEffect.Def, 5),
        new("tank_hp", Role.Tank, null, 1, 1, 3, SkillEffect.Hp, 5),
        new("tank_grit", Role.Tank, null, 1, 2, 1, SkillEffect.Grit, 1),
        new("tank_mend", Role.Tank, null, 1, 3, 2, SkillEffect.Mend, 15),
        new("tank_wind", Role.Tank, null, 1, 4, 2, SkillEffect.Loot, 12) { MinLevel = MasteryLevel },

        new("heal_mag", Role.Healer, null, 1, 0, 3, SkillEffect.Mag, 5),
        new("heal_mend", Role.Healer, null, 1, 1, 3, SkillEffect.Mend, 15),
        new("heal_hp", Role.Healer, null, 1, 2, 3, SkillEffect.Hp, 5),
        new("heal_grit", Role.Healer, null, 1, 3, 1, SkillEffect.Grit, 1),
        new("heal_bless", Role.Healer, null, 1, 4, 2, SkillEffect.Heal, 10) { MinLevel = MasteryLevel },

        new("melee_atk", Role.Melee, null, 1, 0, 3, SkillEffect.Atk, 5),
        new("melee_win", Role.Melee, null, 1, 1, 3, SkillEffect.Win, 2),
        new("melee_luck", Role.Melee, null, 1, 2, 3, SkillEffect.Luck, 6),
        new("melee_rescue", Role.Melee, null, 1, 3, 2, SkillEffect.Rescue, 5),
        new("melee_crit", Role.Melee, null, 1, 4, 3, SkillEffect.Atk, 6) { MinLevel = MasteryLevel },

        new("rng_atk", Role.Ranged, null, 1, 0, 3, SkillEffect.Atk, 4),
        new("rng_luck", Role.Ranged, null, 1, 1, 3, SkillEffect.Luck, 8),
        new("rng_rare", Role.Ranged, null, 1, 2, 3, SkillEffect.Rare, 6),
        new("rng_win", Role.Ranged, null, 1, 3, 2, SkillEffect.Win, 2),
        new("rng_hawk", Role.Ranged, null, 1, 4, 3, SkillEffect.Win, 2) { MinLevel = MasteryLevel },

        new("cast_mag", Role.Caster, null, 1, 0, 3, SkillEffect.Mag, 6),
        new("cast_win", Role.Caster, null, 1, 1, 3, SkillEffect.Win, 2),
        new("cast_xp", Role.Caster, null, 1, 2, 2, SkillEffect.Xp, 5),
        new("cast_rescue", Role.Caster, null, 1, 3, 2, SkillEffect.Rescue, 5),
        new("cast_ancient", Role.Caster, null, 1, 4, 3, SkillEffect.Mag, 8) { MinLevel = MasteryLevel },

        new("pld_shield", Role.Tank, "paladin", 2, 0, 3, SkillEffect.Def, 5),
        new("pld_heal", Role.Tank, "paladin", 2, 1, 3, SkillEffect.Heal, 10),
        new("pld_oath", Role.Tank, "paladin", 2, 2, 1, SkillEffect.Grit, 1),
        new("pld_cover", Role.Tank, "paladin", 2, 3, 2, SkillEffect.Rescue, 6) { MinLevel = MasteryLevel },

        new("war_fury", Role.Tank, "warrior", 2, 0, 3, SkillEffect.Atk, 5),
        new("war_endure", Role.Tank, "warrior", 2, 1, 3, SkillEffect.Hp, 6),
        new("war_smash", Role.Tank, "warrior", 2, 2, 2, SkillEffect.Rescue, 6),
        new("war_inner", Role.Tank, "warrior", 2, 3, 2, SkillEffect.Heal, 10) { MinLevel = MasteryLevel },

        new("whm_holy", Role.Healer, "whitemage", 2, 0, 3, SkillEffect.Mag, 5),
        new("whm_regen", Role.Healer, "whitemage", 2, 1, 3, SkillEffect.Heal, 10),
        new("whm_bene", Role.Healer, "whitemage", 2, 2, 1, SkillEffect.Grit, 1),
        new("whm_asylum", Role.Healer, "whitemage", 2, 3, 2, SkillEffect.Loot, 10) { MinLevel = MasteryLevel },

        new("ast_card", Role.Healer, "astrologian", 2, 0, 3, SkillEffect.Luck, 8),
        new("ast_stars", Role.Healer, "astrologian", 2, 1, 2, SkillEffect.Rare, 8),
        new("ast_horo", Role.Healer, "astrologian", 2, 2, 2, SkillEffect.Xp, 5),
        new("ast_arcana", Role.Healer, "astrologian", 2, 3, 2, SkillEffect.Win, 2) { MinLevel = MasteryLevel },

        new("mnk_fists", Role.Melee, "monk", 2, 0, 3, SkillEffect.Atk, 5),
        new("mnk_chakra", Role.Melee, "monk", 2, 1, 2, SkillEffect.Stamina, 10),
        new("mnk_gates", Role.Melee, "monk", 2, 2, 2, SkillEffect.Rescue, 6),
        new("mnk_wind", Role.Melee, "monk", 2, 3, 2, SkillEffect.Loot, 10) { MinLevel = MasteryLevel },

        new("nin_stealth", Role.Melee, "ninja", 2, 0, 3, SkillEffect.Win, 2),
        new("nin_steal", Role.Melee, "ninja", 2, 1, 3, SkillEffect.Loot, 6),
        new("nin_smoke", Role.Melee, "ninja", 2, 2, 2, SkillEffect.Rescue, 6),
        new("nin_shadow", Role.Melee, "ninja", 2, 3, 2, SkillEffect.Rare, 8) { MinLevel = MasteryLevel },

        new("brd_ballad", Role.Ranged, "bard", 2, 0, 3, SkillEffect.Xp, 4),
        new("brd_arrow", Role.Ranged, "bard", 2, 1, 3, SkillEffect.Atk, 6),
        new("brd_song", Role.Ranged, "bard", 2, 2, 2, SkillEffect.Stamina, 10),
        new("brd_minuet", Role.Ranged, "bard", 2, 3, 2, SkillEffect.Win, 2) { MinLevel = MasteryLevel },

        new("mch_turret", Role.Ranged, "machinist", 2, 0, 3, SkillEffect.Win, 2),
        new("mch_overheat", Role.Ranged, "machinist", 2, 1, 3, SkillEffect.Atk, 5),
        new("mch_scrap", Role.Ranged, "machinist", 2, 2, 2, SkillEffect.Loot, 6),
        new("mch_drill", Role.Ranged, "machinist", 2, 3, 3, SkillEffect.Atk, 6) { MinLevel = MasteryLevel },

        new("blm_fire", Role.Caster, "blackmage", 2, 0, 3, SkillEffect.Mag, 6),
        new("blm_ice", Role.Caster, "blackmage", 2, 1, 2, SkillEffect.Win, 2),
        new("blm_teleport", Role.Caster, "blackmage", 2, 2, 1, SkillEffect.Grit, 1),
        new("blm_flare", Role.Caster, "blackmage", 2, 3, 3, SkillEffect.Mag, 8) { MinLevel = MasteryLevel },

        new("smn_summon", Role.Caster, "summoner", 2, 0, 3, SkillEffect.Win, 2),
        new("smn_aether", Role.Caster, "summoner", 2, 1, 3, SkillEffect.Mag, 5),
        new("smn_phoenix", Role.Caster, "summoner", 2, 2, 2, SkillEffect.Rescue, 8),
        new("smn_dragon", Role.Caster, "summoner", 2, 3, 2, SkillEffect.Win, 3) { MinLevel = MasteryLevel },
    };

    public static SpecDef? Spec(string? id) => Specs.FirstOrDefault(s => s.Id == id);

    public static IEnumerable<SpecDef> SpecsOf(Role role) => Specs.Where(s => s.Role == role);

    public static AdvSkillDef? Skill(string id) => Skills.FirstOrDefault(s => s.Id == id);

    public static IEnumerable<AdvSkillDef> Branch(int branch, Role role, string? spec) => branch switch
    {
        0 => Skills.Where(s => s.Branch == 0),
        1 => Skills.Where(s => s.Branch == 1 && s.Role == role),
        _ => Skills.Where(s => s.Branch == 2 && s.Spec == spec && spec != null),
    };

    public static bool Fits(AdvSkillDef s, Role role) => s.Role == null || s.Role == role;

    public static int ResetCost(int level) => 50 + (level * 10);
}
