using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>
/// Un movimiento de una criatura. <see cref="Power"/>: 1 es su ataque normal. <see cref="Windup"/>: lo prepara un turno antes
/// y se ve venir, para que dé tiempo a cubrirse.
/// </summary>
public sealed record FoeMove(string Id, float Power, SkillArt Art)
{
    public Affix? Affix { get; init; }

    public bool Windup { get; init; }

    public int Hits { get; init; } = 1;

    public float Drain { get; init; }

    public float Heal { get; init; }
}

/// <summary>Cómo es cada criatura en combate: aguante, fuerza, resistencias (1 = normal) y sus dos movimientos especiales.</summary>
public sealed record FoeDef(string Id, float Hp, float Atk, float Armor, float Ward, Element[] Weak, Element[] Resist, string[] Moves);

/// <summary>Un jefe: lo que hace, en orden, al principio y cuando le queda la mitad de la vida.</summary>
public sealed record BossDef(string Id, int Floor, Element[] Weak, Element[] Resist, string[] First, string[] Rage);

/// <summary>Un tramo de diez pisos, con su paisaje y su jefe.</summary>
public sealed record TowerZone(string Id, int From, string[] Foes)
{
    public int To => From + 9;
}

public static class TowerFoes
{
    private static Affix On(Ailment a, int turns, float value, float chance = 1) => new(a, turns, value, chance);

    public static readonly FoeMove[] Moves =
    {
        new("hit", 1, SkillArt.Slash),

        // Comunes.
        new("sting", 0.75f, SkillArt.Arrow) { Affix = On(Ailment.Poison, 3, 0.25f, 0.8f) },
        new("spores", 0.55f, SkillArt.Smoke) { Affix = On(Ailment.Blind, 2, 0.3f, 0.7f) },
        new("roar", 0, SkillArt.Rage) { Affix = On(Ailment.Might, 3, 0.25f) },
        new("rush", 1.9f, SkillArt.Smash) { Windup = true },
        new("shell", 0, SkillArt.Guard) { Affix = On(Ailment.Guard, 2, 0.35f) },
        new("ember", 1.05f, SkillArt.Fire) { Affix = On(Ailment.Burn, 2, 0.25f, 0.6f) },
        new("frost", 0.9f, SkillArt.Ice) { Affix = On(Ailment.Weak, 2, 0.2f, 0.7f) },
        new("shock", 1.05f, SkillArt.Bolt) { Affix = On(Ailment.Stun, 1, 0, 0.18f) },
        new("gust", 1.15f, SkillArt.Wind),
        new("bite", 0.95f, SkillArt.Drain) { Drain = 0.6f },
        new("curse", 0.5f, SkillArt.Shadow) { Affix = On(Ailment.Frail, 3, 0.2f, 0.85f) },
        new("double", 0.62f, SkillArt.Flurry) { Hits = 2 },
        new("sap", 0, SkillArt.Heal) { Heal = 0.14f },
        new("boom", 2.2f, SkillArt.Flare) { Windup = true },

        // De los jefes.
        new("ivy_slam", 1.15f, SkillArt.Smash),
        new("ivy_roots", 0.7f, SkillArt.Stone) { Affix = On(Ailment.Weak, 2, 0.2f) },
        new("ivy_quake", 2.1f, SkillArt.Stone) { Windup = true },
        new("tome_page", 0.55f, SkillArt.Flurry) { Hits = 2 },
        new("tome_ink", 0.7f, SkillArt.Smoke) { Affix = On(Ailment.Blind, 2, 0.3f) },
        new("tome_devour", 2.1f, SkillArt.Shadow) { Windup = true, Drain = 0.4f },
        new("clock_hands", 0.55f, SkillArt.Flurry) { Hits = 2 },
        new("clock_wind", 0, SkillArt.Rage) { Affix = On(Ailment.Might, 3, 0.22f) },
        new("clock_strike", 2.3f, SkillArt.Bolt) { Windup = true },
        new("bloom_whip", 1.1f, SkillArt.Slash),
        new("bloom_pollen", 0.6f, SkillArt.Smoke) { Affix = On(Ailment.Poison, 4, 0.28f) },
        new("bloom_nectar", 0, SkillArt.Heal) { Heal = 0.07f },
        new("bloom_bite", 2.1f, SkillArt.Drain) { Windup = true },
        new("tide_tail", 1.15f, SkillArt.Smash),
        new("tide_bubble", 0.7f, SkillArt.Ice) { Affix = On(Ailment.Weak, 3, 0.2f) },
        new("tide_wave", 2.2f, SkillArt.Wind) { Windup = true },
        new("forge_fist", 1.15f, SkillArt.Fists),
        new("forge_lava", 0.8f, SkillArt.Fire) { Affix = On(Ailment.Burn, 3, 0.28f) },
        new("forge_anvil", 0, SkillArt.Guard) { Affix = On(Ailment.Guard, 2, 0.3f) },
        new("forge_erupt", 2.3f, SkillArt.Flare) { Windup = true },
        new("ice_claw", 0.58f, SkillArt.Flurry) { Hits = 2 },
        new("ice_breath", 0.8f, SkillArt.Ice) { Affix = On(Ailment.Weak, 3, 0.22f) },
        new("ice_age", 2.3f, SkillArt.Ice) { Windup = true, Affix = On(Ailment.Frail, 2, 0.15f) },
        new("count_bats", 0.5f, SkillArt.Shadow) { Hits = 2, Drain = 0.5f },
        new("count_gaze", 0.5f, SkillArt.Shadow) { Affix = On(Ailment.Frail, 3, 0.2f) },
        new("count_waltz", 2.2f, SkillArt.Slash) { Windup = true, Drain = 0.3f },
        new("storm_beak", 1.15f, SkillArt.Slash),
        new("storm_bolt", 0.9f, SkillArt.Bolt) { Affix = On(Ailment.Stun, 1, 0, 0.2f) },
        new("storm_dive", 2.4f, SkillArt.Bolt) { Windup = true },
        new("king_scepter", 1.15f, SkillArt.Smash),
        new("king_eclipse", 0.75f, SkillArt.Shadow) { Affix = On(Ailment.Frail, 3, 0.2f) },
        new("king_order", 0, SkillArt.Rage) { Affix = On(Ailment.Might, 3, 0.22f) },
        new("king_stars", 0.42f, SkillArt.Star) { Hits = 3 },
        new("king_night", 2.4f, SkillArt.Comet) { Windup = true },
    };

    private static readonly Dictionary<string, FoeMove> MoveById = Moves.ToDictionary(m => m.Id);

    public static FoeMove Move(string id) => MoveById[id];

    private static readonly Element[] None = Array.Empty<Element>();

    private static Element[] El(params Element[] e) => e;

    public static readonly FoeDef[] Foes =
    {
        new("slime", 1, 0.9f, 0.85f, 1.1f, El(Element.Fire), None, new[] { "sap", "bite" }),
        new("bunny", 0.85f, 1, 1.05f, 1, El(Element.Wind), None, new[] { "double", "rush" }),
        new("bee", 0.8f, 1.05f, 1.05f, 1.05f, El(Element.Wind, Element.Ice), None, new[] { "sting", "double" }),
        new("ladybug", 0.95f, 0.9f, 0.85f, 1.05f, El(Element.Ice), None, new[] { "shell", "gust" }),
        new("snail", 1.15f, 0.8f, 0.75f, 1.1f, El(Element.Fire, Element.Bolt), None, new[] { "shell", "sap" }),
        new("shroom", 1, 0.9f, 1, 1, El(Element.Fire), None, new[] { "spores", "sting" }),
        new("wolf", 0.95f, 1.1f, 1, 1, El(Element.Fire), None, new[] { "roar", "double" }),
        new("boar", 1.1f, 1.05f, 0.95f, 1.05f, El(Element.Ice), None, new[] { "rush", "roar" }),
        new("spider", 0.9f, 1.05f, 1, 1, El(Element.Fire), None, new[] { "sting", "bite" }),
        new("butterfly", 0.8f, 0.95f, 1.05f, 0.9f, El(Element.Ice, Element.Bolt), El(Element.Wind), new[] { "spores", "gust" }),
        new("crab", 1.1f, 1, 0.75f, 1.1f, El(Element.Bolt), None, new[] { "shell", "double" }),
        new("bird", 0.85f, 1.05f, 1.05f, 1, El(Element.Bolt), El(Element.Wind), new[] { "gust", "double" }),
        new("turtle", 1.2f, 0.85f, 0.7f, 1.1f, El(Element.Bolt, Element.Ice), None, new[] { "shell", "rush" }),
        new("jelly", 0.9f, 1, 0.9f, 1, El(Element.Bolt), None, new[] { "shock", "sting" }),
        new("ghost", 0.9f, 1, 0.85f, 1.05f, El(Element.Holy), El(Element.Ice), new[] { "curse", "bite" }),
        new("treant", 1.2f, 0.95f, 0.85f, 1.05f, El(Element.Fire), El(Element.Wind), new[] { "sap", "rush" }),
        new("frog", 0.95f, 1, 1, 1, El(Element.Ice), None, new[] { "sting", "rush" }),
        new("bat", 0.8f, 1, 1.05f, 1, El(Element.Holy, Element.Bolt), None, new[] { "bite", "spores" }),
        new("wisp", 0.8f, 1.1f, 0.85f, 1.05f, El(Element.Ice, Element.Holy), El(Element.Fire), new[] { "ember", "curse" }),
        new("golem", 1.25f, 1, 0.7f, 1.15f, El(Element.Ice), El(Element.Bolt), new[] { "rush", "shell" }),
        new("mole", 1, 1, 0.95f, 1.05f, El(Element.Ice), None, new[] { "spores", "double" }),
        new("scorpion", 1, 1.05f, 0.9f, 1.05f, El(Element.Ice), El(Element.Fire), new[] { "sting", "double" }),
        new("cactus", 1.1f, 0.95f, 0.95f, 1, El(Element.Ice), El(Element.Fire), new[] { "sting", "sap" }),
        new("snake", 0.95f, 1.05f, 1, 1, El(Element.Ice), None, new[] { "sting", "bite" }),
        new("mummy", 1.1f, 1, 0.95f, 1, El(Element.Fire, Element.Holy), None, new[] { "curse", "roar" }),
        new("armor", 1.15f, 1.05f, 0.75f, 1.1f, El(Element.Bolt, Element.Holy), None, new[] { "shell", "rush" }),
        new("octopus", 1.05f, 1, 0.95f, 1, El(Element.Bolt), None, new[] { "spores", "double" }),
        new("yeti", 1.15f, 1.05f, 0.95f, 1, El(Element.Fire), El(Element.Ice), new[] { "frost", "rush" }),
        new("penguin", 0.95f, 1, 0.95f, 1, El(Element.Fire), El(Element.Ice), new[] { "frost", "rush" }),
        new("griffin", 1.05f, 1.1f, 1, 1, El(Element.Bolt), El(Element.Wind), new[] { "gust", "roar" }),
        new("salamander", 1, 1.05f, 0.95f, 1, El(Element.Ice), El(Element.Fire), new[] { "ember", "bite" }),
        new("crystal", 1.1f, 1, 0.75f, 0.95f, El(Element.Wind), El(Element.Ice), new[] { "shock", "shell" }),
        new("drake", 1.1f, 1.1f, 0.95f, 1, El(Element.Ice), El(Element.Fire), new[] { "ember", "rush" }),
        new("bomb", 0.9f, 1, 1, 1, El(Element.Ice), El(Element.Fire), new[] { "ember", "boom" }),
        new("star", 0.95f, 1.1f, 0.95f, 0.95f, El(Element.Wind), El(Element.Holy), new[] { "shock", "boom" }),
    };

    private static readonly Dictionary<string, FoeDef> FoeById = Foes.ToDictionary(f => f.Id);

    public static FoeDef Foe(string id) => FoeById.TryGetValue(id, out var f) ? f : FoeById["slime"];

    public static readonly BossDef[] Bosses =
    {
        new("boss_ivy", 10, El(Element.Fire), El(Element.Wind), new[] { "ivy_slam", "ivy_roots", "hit", "ivy_quake" }, new[] { "ivy_slam", "ivy_quake", "ivy_roots" }),
        new("boss_tome", 20, El(Element.Fire, Element.Holy), None, new[] { "tome_page", "tome_ink", "tome_page", "tome_devour" }, new[] { "tome_page", "tome_devour", "tome_ink" }),
        new("boss_clock", 30, El(Element.Bolt), El(Element.Fire), new[] { "clock_hands", "clock_wind", "clock_hands", "clock_strike" }, new[] { "clock_hands", "clock_strike", "clock_wind", "clock_hands" }),
        new("boss_bloom", 40, El(Element.Fire, Element.Ice), None, new[] { "bloom_whip", "bloom_pollen", "bloom_whip", "bloom_bite" }, new[] { "bloom_pollen", "bloom_bite", "bloom_nectar", "bloom_whip" }),
        new("boss_tide", 50, El(Element.Bolt), El(Element.Ice), new[] { "tide_tail", "tide_bubble", "tide_tail", "tide_wave" }, new[] { "tide_bubble", "tide_wave", "tide_tail" }),
        new("boss_forge", 60, El(Element.Ice), El(Element.Fire), new[] { "forge_fist", "forge_lava", "forge_anvil", "forge_erupt" }, new[] { "forge_lava", "forge_fist", "forge_erupt" }),
        new("boss_ice", 70, El(Element.Fire), El(Element.Ice), new[] { "ice_claw", "ice_breath", "ice_claw", "ice_age" }, new[] { "ice_breath", "ice_age", "ice_claw" }),
        new("boss_count", 80, El(Element.Holy, Element.Fire), None, new[] { "count_bats", "count_gaze", "hit", "count_waltz" }, new[] { "count_bats", "count_waltz", "count_gaze" }),
        new("boss_storm", 90, El(Element.Ice), El(Element.Wind, Element.Bolt), new[] { "storm_beak", "storm_bolt", "storm_beak", "storm_dive" }, new[] { "storm_bolt", "storm_dive", "storm_beak" }),
        new("boss_king", 100, El(Element.Holy), None, new[] { "king_scepter", "king_stars", "king_eclipse", "king_night" }, new[] { "king_order", "king_stars", "king_night", "king_scepter", "king_eclipse" }),
    };

    public static BossDef? Boss(string? id) => Bosses.FirstOrDefault(b => b.Id == id);

    public static BossDef? BossAt(int floor) => Bosses.FirstOrDefault(b => b.Floor == floor);

    /// <summary>Los diez tramos, de abajo arriba, con las criaturas que viven en cada uno.</summary>
    public static readonly TowerZone[] Zones =
    {
        new("ivy", 1, new[] { "slime", "bunny", "ladybug", "snail", "bee" }),
        new("library", 11, new[] { "shroom", "spider", "bat", "ghost", "butterfly" }),
        new("clockwork", 21, new[] { "armor", "mole", "bat", "golem", "wisp" }),
        new("greenhouse", 31, new[] { "treant", "butterfly", "cactus", "bee", "shroom", "frog" }),
        new("cistern", 41, new[] { "crab", "jelly", "turtle", "octopus", "frog" }),
        new("forge", 51, new[] { "salamander", "bomb", "golem", "scorpion", "wisp" }),
        new("frost", 61, new[] { "penguin", "yeti", "wolf", "crystal" }),
        new("ballroom", 71, new[] { "ghost", "mummy", "armor", "bat", "spider" }),
        new("clouds", 81, new[] { "bird", "griffin", "drake", "jelly", "boar" }),
        new("stars", 91, new[] { "star", "crystal", "drake", "ghost", "wisp" }),
    };

    public static TowerZone ZoneOf(int floor) => Zones[Math.Clamp((floor - 1) / 10, 0, Zones.Length - 1)];
}
