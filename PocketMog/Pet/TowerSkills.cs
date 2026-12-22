using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Elementos de los hechizos. Cada criatura es débil a unos y resiste otros.</summary>
public enum Element
{
    None,
    Fire,
    Ice,
    Bolt,
    Wind,
    Holy,
}

/// <summary>A quién alcanza una habilidad de combate.</summary>
public enum Reach
{
    Self,
    One,
    All,

    /// <summary>Varios golpes repartidos al azar.</summary>
    Scatter,
}

/// <summary>Estados de combate. Los primeros son malos; los demás, buenos.</summary>
public enum Ailment
{
    /// <summary>Pierde vida cada turno (valor: parte de la fuerza de quien lo puso).</summary>
    Poison,

    Burn,

    /// <summary>Pierde el turno.</summary>
    Stun,

    /// <summary>Falla más (valor: probabilidad de fallar).</summary>
    Blind,

    /// <summary>Hace menos daño.</summary>
    Weak,

    /// <summary>Recibe más daño.</summary>
    Frail,

    /// <summary>Hace más daño.</summary>
    Might,

    /// <summary>Recibe menos daño.</summary>
    Guard,

    /// <summary>Recupera vida cada turno (valor: parte de su vida máxima).</summary>
    Regen,

    /// <summary>Escudo que aguanta daño (valor: parte de su vida máxima al ponerlo).</summary>
    Barrier,

    /// <summary>Más golpes críticos.</summary>
    Keen,

    /// <summary>Puede esquivar.</summary>
    Evade,

    /// <summary>Devuelve parte de su fuerza a quien le pega.</summary>
    Counter,

    /// <summary>Un ayudante pelea a su lado (valor: fuerza de cada golpe).</summary>
    Ally,

    /// <summary>Una vez, aguanta de pie un golpe que lo tumbaría.</summary>
    Endure,
}

/// <summary>Dibujo del efecto y del icono de una habilidad.</summary>
public enum SkillArt
{
    Slash,
    Flurry,
    Smash,
    Bash,
    Fists,
    Arrow,
    Volley,
    Bullet,
    Drill,
    Fire,
    Flare,
    Ice,
    Bolt,
    Wind,
    Stone,
    Star,
    Comet,
    Drain,
    Smoke,
    Shadow,
    Song,
    Card,
    Heal,
    Regen,
    Bless,
    Barrier,
    Guard,
    Rage,
    Focus,
    Grit,
    Turret,
    Beast,
    Phoenix,
    Dragon,
    Blink,
    Clover,
    Coin,
}

/// <summary>Un estado que pone una habilidad: cuántos turnos dura, cuánto vale y con qué probabilidad entra.</summary>
public readonly record struct Affix(Ailment Kind, int Turns, float Value, float Chance = 1)
{
    public bool Bad => Kind <= Ailment.Frail;
}

/// <summary>
/// Una habilidad o hechizo de los combates de la torre. <see cref="Node"/>: la del árbol que la desbloquea (null: la tiene siempre).
/// <see cref="Power"/>: 1 es lo que hace un ataque normal, por golpe.
/// </summary>
public sealed record CombatSkill(string Id, Role Role, string? Spec, int Cost, SkillArt Art)
{
    public string? Node { get; init; }

    public bool Limit { get; init; }

    public Element Element { get; init; }

    public Reach Reach { get; init; } = Reach.Self;

    public float Power { get; init; }

    public int Hits { get; init; } = 1;

    /// <summary>Hechizo (si no, es un golpe): lo que cambia es la resistencia de la criatura.</summary>
    public bool Magic { get; init; }

    public Affix[] Affixes { get; init; } = Array.Empty<Affix>();

    /// <summary>Parte de la vida máxima que cura.</summary>
    public float Heal { get; init; }

    /// <summary>Parte del daño hecho que recupera como vida.</summary>
    public float Drain { get; init; }

    /// <summary>PM que devuelve.</summary>
    public int Mana { get; init; }

    /// <summary>Turnos que tarda en poder repetirse (99: una vez por combate).</summary>
    public int Wait { get; init; }

    /// <summary>No gasta el turno.</summary>
    public bool Quick { get; init; }

    /// <summary>Crítico seguro.</summary>
    public bool SureCrit { get; init; }

    /// <summary>Pega el doble si a la criatura le queda poca vida.</summary>
    public bool Finisher { get; init; }

    /// <summary>El daño baila mucho: puede salir flojo o buenísimo.</summary>
    public bool Wild { get; init; }

    /// <summary>Quita los estados malos.</summary>
    public bool Cleanse { get; init; }

    /// <summary>Nueces que roba.</summary>
    public bool Steal { get; init; }

    /// <summary>Uno de sus estados al azar, no todos.</summary>
    public bool OneOf { get; init; }

    public bool Hurts => Power > 0;

    /// <summary>Cuánto crece con cada rango del árbol a partir del segundo.</summary>
    public const float PerRank = 0.09f;
}

/// <summary>
/// Las habilidades de combate de cada clase. Cada rol empieza con una y con su Límite; la especialización cambia el Límite,
/// y cada habilidad del árbol (rama del rol y de la especialización) desbloquea la suya: según dónde pongas los puntos, peleas de una forma u otra.
/// </summary>
public static class CombatSkills
{
    /// <summary>PM con los que empieza una subida, y máximo.</summary>
    public const int MaxMana = 100;

    private static CombatSkill Node(string id, Role role, string? spec, int cost, SkillArt art) => new(id, role, spec, cost, art) { Node = id };

    private static Affix On(Ailment a, int turns, float value, float chance = 1) => new(a, turns, value, chance);

    public static readonly CombatSkill[] All =
    {
        // ---------------- Tanque ----------------
        new("tank_start", Role.Tank, null, 14, SkillArt.Bash) { Reach = Reach.One, Power = 1.3f, Affixes = new[] { On(Ailment.Stun, 1, 0, 0.25f) } },
        Node("tank_def", Role.Tank, null, 16, SkillArt.Guard) with { Quick = true, Wait = 4, Affixes = new[] { On(Ailment.Guard, 3, 0.3f) } },
        Node("tank_hp", Role.Tank, null, 26, SkillArt.Heal) with { Wait = 3, Heal = 0.2f, Cleanse = true },
        Node("tank_grit", Role.Tank, null, 20, SkillArt.Grit) with { Quick = true, Wait = 99, Affixes = new[] { On(Ailment.Endure, 9, 1), On(Ailment.Might, 3, 0.2f) } },
        Node("tank_mend", Role.Tank, null, 22, SkillArt.Regen) with { Wait = 4, Affixes = new[] { On(Ailment.Regen, 4, 0.06f) } },
        Node("tank_wind", Role.Tank, null, 22, SkillArt.Focus) with { Wait = 5, Heal = 0.16f, Mana = 40 },
        new("tank_limit", Role.Tank, null, 0, SkillArt.Barrier) { Limit = true, Reach = Reach.All, Power = 1.9f, Affixes = new[] { On(Ailment.Barrier, 4, 0.3f) } },

        Node("pld_shield", Role.Tank, "paladin", 24, SkillArt.Barrier) with { Reach = Reach.One, Power = 1.45f, Element = Element.Holy, Magic = true, Affixes = new[] { On(Ailment.Barrier, 3, 0.1f) } },
        Node("pld_heal", Role.Tank, "paladin", 26, SkillArt.Bless) with { Reach = Reach.One, Power = 1.5f, Element = Element.Holy, Magic = true, Drain = 0.5f },
        Node("pld_oath", Role.Tank, "paladin", 24, SkillArt.Rage) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Might, 4, 0.28f), On(Ailment.Guard, 4, 0.12f) } },
        Node("pld_cover", Role.Tank, "paladin", 26, SkillArt.Guard) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Counter, 3, 0.7f), On(Ailment.Guard, 3, 0.2f) } },
        new("paladin_limit", Role.Tank, "paladin", 0, SkillArt.Bless) { Limit = true, Reach = Reach.One, Power = 3.4f, Element = Element.Holy, Magic = true, Affixes = new[] { On(Ailment.Barrier, 4, 0.25f) } },

        Node("war_fury", Role.Tank, "warrior", 22, SkillArt.Rage) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Might, 4, 0.3f) } },
        Node("war_endure", Role.Tank, "warrior", 24, SkillArt.Drain) with { Reach = Reach.One, Power = 1.45f, Drain = 0.5f },
        Node("war_smash", Role.Tank, "warrior", 32, SkillArt.Smash) with { Reach = Reach.One, Power = 2.1f, Affixes = new[] { On(Ailment.Frail, 3, 0.2f) } },
        Node("war_inner", Role.Tank, "warrior", 38, SkillArt.Beast) with { Reach = Reach.One, Power = 0.85f, Hits = 3, SureCrit = true, Wait = 3 },
        new("warrior_limit", Role.Tank, "warrior", 0, SkillArt.Smash) { Limit = true, Reach = Reach.All, Power = 2.9f, Affixes = new[] { On(Ailment.Frail, 3, 0.2f) } },

        // ---------------- Sanador ----------------
        new("heal_start", Role.Healer, null, 12, SkillArt.Wind) { Reach = Reach.One, Power = 1.4f, Element = Element.Wind, Magic = true },
        Node("heal_mag", Role.Healer, null, 18, SkillArt.Focus) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Might, 4, 0.25f) } },
        Node("heal_mend", Role.Healer, null, 24, SkillArt.Heal) with { Heal = 0.2f, Wait = 2 },
        Node("heal_hp", Role.Healer, null, 22, SkillArt.Regen) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Regen, 4, 0.05f) } },
        Node("heal_grit", Role.Healer, null, 24, SkillArt.Grit) with { Wait = 99, Heal = 0.12f, Affixes = new[] { On(Ailment.Endure, 9, 1) } },
        Node("heal_bless", Role.Healer, null, 30, SkillArt.Bless) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Barrier, 3, 0.14f), On(Ailment.Might, 3, 0.15f) } },
        new("healer_limit", Role.Healer, null, 0, SkillArt.Heal) { Limit = true, Reach = Reach.All, Power = 1.8f, Element = Element.Holy, Magic = true, Heal = 0.35f },

        Node("whm_holy", Role.Healer, "whitemage", 28, SkillArt.Stone) with { Reach = Reach.One, Power = 2, Element = Element.Holy, Magic = true, Affixes = new[] { On(Ailment.Stun, 1, 0, 0.2f) } },
        Node("whm_regen", Role.Healer, "whitemage", 20, SkillArt.Regen) with { Quick = true, Wait = 5, Cleanse = true, Affixes = new[] { On(Ailment.Regen, 4, 0.045f) } },
        Node("whm_bene", Role.Healer, "whitemage", 36, SkillArt.Heal) with { Wait = 7, Heal = 0.5f },
        Node("whm_asylum", Role.Healer, "whitemage", 34, SkillArt.Bless) with { Reach = Reach.All, Power = 1.35f, Element = Element.Holy, Magic = true, Affixes = new[] { On(Ailment.Regen, 3, 0.04f) } },
        new("whitemage_limit", Role.Healer, "whitemage", 0, SkillArt.Bless) { Limit = true, Reach = Reach.All, Power = 2.4f, Element = Element.Holy, Magic = true, Heal = 0.4f, Cleanse = true },

        Node("ast_card", Role.Healer, "astrologian", 12, SkillArt.Card) with { Quick = true, Wait = 3, OneOf = true, Affixes = new[] { On(Ailment.Might, 3, 0.35f), On(Ailment.Guard, 3, 0.3f), On(Ailment.Keen, 3, 0.35f), On(Ailment.Regen, 3, 0.06f) } },
        Node("ast_stars", Role.Healer, "astrologian", 30, SkillArt.Star) with { Reach = Reach.Scatter, Power = 0.46f, Hits = 5, Element = Element.Holy, Magic = true },
        Node("ast_horo", Role.Healer, "astrologian", 22, SkillArt.Clover) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Regen, 3, 0.04f), On(Ailment.Keen, 3, 0.2f) } },
        Node("ast_arcana", Role.Healer, "astrologian", 38, SkillArt.Comet) with { Reach = Reach.One, Power = 2.5f, Element = Element.Holy, Magic = true, Affixes = new[] { On(Ailment.Weak, 3, 0.2f) } },
        new("astrologian_limit", Role.Healer, "astrologian", 0, SkillArt.Star) { Limit = true, Reach = Reach.All, Power = 2.6f, Element = Element.Holy, Magic = true, Heal = 0.15f, Affixes = new[] { On(Ailment.Might, 3, 0.2f) } },

        // ---------------- Cuerpo a cuerpo ----------------
        new("melee_start", Role.Melee, null, 14, SkillArt.Flurry) { Reach = Reach.One, Power = 0.72f, Hits = 2 },
        Node("melee_atk", Role.Melee, null, 24, SkillArt.Smash) with { Reach = Reach.One, Power = 1.9f },
        Node("melee_win", Role.Melee, null, 20, SkillArt.Focus) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Evade, 3, 0.3f), On(Ailment.Keen, 3, 0.2f) } },
        Node("melee_luck", Role.Melee, null, 16, SkillArt.Clover) with { Reach = Reach.One, Power = 1.6f, Wild = true },
        Node("melee_rescue", Role.Melee, null, 28, SkillArt.Slash) with { Reach = Reach.One, Power = 1.65f, Finisher = true },
        Node("melee_crit", Role.Melee, null, 32, SkillArt.Slash) with { Reach = Reach.One, Power = 1.7f, SureCrit = true, Wait = 1 },
        new("melee_limit", Role.Melee, null, 0, SkillArt.Flurry) { Limit = true, Reach = Reach.All, Power = 2.7f },

        Node("mnk_fists", Role.Melee, "monk", 26, SkillArt.Fists) with { Reach = Reach.One, Power = 0.46f, Hits = 4, Element = Element.Fire, Affixes = new[] { On(Ailment.Burn, 3, 0.18f, 0.6f) } },
        Node("mnk_chakra", Role.Melee, "monk", 0, SkillArt.Focus) with { Wait = 4, Heal = 0.12f, Mana = 40 },
        Node("mnk_gates", Role.Melee, "monk", 24, SkillArt.Rage) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Might, 3, 0.32f) } },
        Node("mnk_wind", Role.Melee, "monk", 36, SkillArt.Wind) with { Reach = Reach.All, Power = 1.55f, Element = Element.Wind },
        new("monk_limit", Role.Melee, "monk", 0, SkillArt.Fists) { Limit = true, Reach = Reach.One, Power = 0.65f, Hits = 6 },

        Node("nin_stealth", Role.Melee, "ninja", 20, SkillArt.Blink) with { Quick = true, Wait = 4, Affixes = new[] { On(Ailment.Evade, 2, 0.45f), On(Ailment.Keen, 2, 0.4f) } },
        Node("nin_steal", Role.Melee, "ninja", 18, SkillArt.Coin) with { Reach = Reach.One, Power = 1.45f, Steal = true, Affixes = new[] { On(Ailment.Weak, 2, 0.2f) } },
        Node("nin_smoke", Role.Melee, "ninja", 26, SkillArt.Smoke) with { Reach = Reach.All, Power = 0.95f, Wait = 2, Affixes = new[] { On(Ailment.Blind, 3, 0.35f, 0.85f) } },
        Node("nin_shadow", Role.Melee, "ninja", 34, SkillArt.Shadow) with { Reach = Reach.One, Power = 2.2f, Drain = 0.25f },
        new("ninja_limit", Role.Melee, "ninja", 0, SkillArt.Shadow) { Limit = true, Reach = Reach.Scatter, Power = 0.62f, Hits = 7, Affixes = new[] { On(Ailment.Evade, 2, 0.4f) } },

        // ---------------- A distancia ----------------
        new("rng_start", Role.Ranged, null, 14, SkillArt.Arrow) { Reach = Reach.Scatter, Power = 0.74f, Hits = 2 },
        Node("rng_atk", Role.Ranged, null, 22, SkillArt.Arrow) with { Reach = Reach.One, Power = 1.85f },
        Node("rng_luck", Role.Ranged, null, 18, SkillArt.Clover) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Keen, 4, 0.25f), On(Ailment.Evade, 4, 0.15f) } },
        Node("rng_rare", Role.Ranged, null, 18, SkillArt.Coin) with { Reach = Reach.One, Power = 1.2f, Steal = true, Affixes = new[] { On(Ailment.Frail, 3, 0.2f) } },
        Node("rng_win", Role.Ranged, null, 28, SkillArt.Volley) with { Reach = Reach.All, Power = 1.2f },
        Node("rng_hawk", Role.Ranged, null, 32, SkillArt.Arrow) with { Reach = Reach.One, Power = 1.7f, SureCrit = true, Wait = 1 },
        new("ranged_limit", Role.Ranged, null, 0, SkillArt.Volley) { Limit = true, Reach = Reach.All, Power = 2.7f },

        Node("brd_ballad", Role.Ranged, "bard", 18, SkillArt.Song) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Regen, 4, 0.05f) } },
        Node("brd_arrow", Role.Ranged, "bard", 28, SkillArt.Arrow) with { Reach = Reach.One, Power = 1.75f, Affixes = new[] { On(Ailment.Poison, 4, 0.2f) } },
        Node("brd_song", Role.Ranged, "bard", 24, SkillArt.Song) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Might, 4, 0.22f), On(Ailment.Guard, 4, 0.15f) } },
        Node("brd_minuet", Role.Ranged, "bard", 34, SkillArt.Volley) with { Reach = Reach.Scatter, Power = 0.46f, Hits = 6, Element = Element.Wind },
        new("bard_limit", Role.Ranged, "bard", 0, SkillArt.Song) { Limit = true, Reach = Reach.All, Power = 2.4f, Element = Element.Wind, Heal = 0.15f, Affixes = new[] { On(Ailment.Might, 3, 0.2f) } },

        Node("mch_turret", Role.Ranged, "machinist", 28, SkillArt.Turret) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Ally, 4, 0.4f) } },
        Node("mch_overheat", Role.Ranged, "machinist", 22, SkillArt.Rage) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Might, 3, 0.32f) } },
        Node("mch_scrap", Role.Ranged, "machinist", 26, SkillArt.Bullet) with { Reach = Reach.All, Power = 1.1f, Element = Element.Bolt, Affixes = new[] { On(Ailment.Weak, 3, 0.2f) } },
        Node("mch_drill", Role.Ranged, "machinist", 38, SkillArt.Drill) with { Reach = Reach.One, Power = 2.4f, Affixes = new[] { On(Ailment.Frail, 2, 0.2f) } },
        new("machinist_limit", Role.Ranged, "machinist", 0, SkillArt.Bolt) { Limit = true, Reach = Reach.One, Power = 4, Element = Element.Bolt },

        // ---------------- Mago ----------------
        new("cast_start", Role.Caster, null, 12, SkillArt.Fire) { Reach = Reach.One, Power = 1.4f, Element = Element.Fire, Magic = true },
        Node("cast_mag", Role.Caster, null, 20, SkillArt.Focus) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Might, 3, 0.28f) } },
        Node("cast_win", Role.Caster, null, 0, SkillArt.Focus) with { Wait = 4, Mana = 45, Affixes = new[] { On(Ailment.Keen, 3, 0.2f), On(Ailment.Guard, 1, 0.3f) } },
        Node("cast_xp", Role.Caster, null, 20, SkillArt.Bolt) with { Reach = Reach.One, Power = 1.45f, Element = Element.Bolt, Magic = true, Affixes = new[] { On(Ailment.Frail, 3, 0.18f) } },
        Node("cast_rescue", Role.Caster, null, 26, SkillArt.Barrier) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Barrier, 4, 0.18f) } },
        Node("cast_ancient", Role.Caster, null, 40, SkillArt.Comet) with { Reach = Reach.All, Power = 1.7f, Magic = true },
        new("caster_limit", Role.Caster, null, 0, SkillArt.Comet) { Limit = true, Reach = Reach.All, Power = 2.7f, Magic = true },

        Node("blm_fire", Role.Caster, "blackmage", 28, SkillArt.Fire) with { Reach = Reach.One, Power = 2, Element = Element.Fire, Magic = true, Affixes = new[] { On(Ailment.Burn, 3, 0.18f, 0.6f) } },
        Node("blm_ice", Role.Caster, "blackmage", 20, SkillArt.Ice) with { Reach = Reach.One, Power = 1.5f, Element = Element.Ice, Magic = true, Affixes = new[] { On(Ailment.Stun, 1, 0, 0.25f) } },
        Node("blm_teleport", Role.Caster, "blackmage", 20, SkillArt.Blink) with { Quick = true, Wait = 5, Affixes = new[] { On(Ailment.Evade, 2, 0.5f) } },
        Node("blm_flare", Role.Caster, "blackmage", 46, SkillArt.Flare) with { Reach = Reach.All, Power = 2, Element = Element.Fire, Magic = true, Wait = 1 },
        new("blackmage_limit", Role.Caster, "blackmage", 0, SkillArt.Flare) { Limit = true, Reach = Reach.All, Power = 3, Element = Element.Bolt, Magic = true },

        Node("smn_summon", Role.Caster, "summoner", 28, SkillArt.Beast) with { Quick = true, Wait = 6, Affixes = new[] { On(Ailment.Ally, 5, 0.38f) } },
        Node("smn_aether", Role.Caster, "summoner", 24, SkillArt.Drain) with { Reach = Reach.One, Power = 1.5f, Magic = true, Drain = 0.4f },
        Node("smn_phoenix", Role.Caster, "summoner", 32, SkillArt.Phoenix) with { Reach = Reach.All, Power = 1.1f, Element = Element.Fire, Magic = true, Wait = 5, Affixes = new[] { On(Ailment.Regen, 3, 0.05f) } },
        Node("smn_dragon", Role.Caster, "summoner", 42, SkillArt.Dragon) with { Reach = Reach.All, Power = 1.85f, Element = Element.Bolt, Magic = true, Wait = 1 },
        new("summoner_limit", Role.Caster, "summoner", 0, SkillArt.Dragon) { Limit = true, Reach = Reach.All, Power = 2.7f, Element = Element.Fire, Magic = true, Affixes = new[] { On(Ailment.Ally, 3, 0.4f) } },
    };

    private static readonly Dictionary<string, CombatSkill> ById = All.ToDictionary(s => s.Id);

    public static CombatSkill? Get(string? id) => id != null && ById.TryGetValue(id, out var s) ? s : null;

    /// <summary>Las de un rol: la inicial, las de su rama y las de la especialización, en el orden del árbol (sin el Límite).</summary>
    public static IEnumerable<CombatSkill> Of(Role role, string? spec) => All.Where(s => s.Role == role && !s.Limit && (s.Spec == null || s.Spec == spec));

    /// <summary>El Límite: el de su especialización o, si aún no tiene, el del rol.</summary>
    public static CombatSkill LimitOf(Role role, string? spec) =>
        All.FirstOrDefault(s => s.Limit && s.Role == role && s.Spec == spec) ?? All.First(s => s.Limit && s.Role == role && s.Spec == null);

    /// <summary>Clave del nombre: el de la habilidad del árbol o el suyo.</summary>
    public static string NameKey(CombatSkill s) => s.Node != null ? "adv.skill." + s.Node : "combat." + s.Id;
}

public sealed partial class AdventureSim
{
    /// <summary>Tiene ya esa habilidad de combate (las del árbol, con al menos un punto).</summary>
    public bool Knows(CombatSkill s) => s.Node == null || Rank(s.Role, s.Node) > 0;

    /// <summary>Las habilidades de combate que tiene un rol ahora mismo, con la fuerza que les da su rango.</summary>
    public List<(CombatSkill Skill, float Boost)> Known(Role role) =>
        CombatSkills.Of(role, Spec(role)).Where(Knows).Select(s => (s, 1 + (CombatSkill.PerRank * Math.Max(0, (s.Node == null ? 1 : Rank(role, s.Node)) - 1)))).ToList();
}
