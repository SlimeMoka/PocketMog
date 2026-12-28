using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum Role
{
    Tank,
    Healer,
    Melee,
    Ranged,
    Caster,
}

public enum GearSlot
{
    Head,
    Weapon,
    Body,
}

public enum Rarity
{
    Common,
    Rare,
    Epic,
}

public enum AdvOutcome
{
    Success,

    Partial,

    Fail,

    Recalled,
}

public enum AdvEventKind
{
    Walk,
    Win,
    Lose,
    Find,
    Rest,
    Retreat,

    Choice,
}

public sealed class GearItem
{
    public string Id { get; set; } = string.Empty;

    public string Base { get; set; } = string.Empty;

    public GearSlot Slot { get; set; }

    public Rarity Rarity { get; set; }

    public int Level { get; set; } = 1;

    public Role? Role { get; set; }

    public int Atk { get; set; }

    public int Mag { get; set; }

    public int Def { get; set; }

    public int Hp { get; set; }

    public int Luck { get; set; }

    public string? Kupo { get; set; }

    public int Temper { get; set; }

    public int[]? Raw { get; set; }

    public string? Look { get; set; }
}

public sealed class AdvEvent
{
    public double At { get; set; }

    public AdvEventKind Kind { get; set; }

    public string? Enemy { get; set; }

    public bool Rescued { get; set; }

    public bool Healed { get; set; }

    public GearItem? Loot { get; set; }

    public bool Small { get; set; }

    public string? Bait { get; set; }

    public string? Treasure { get; set; }

    public string? Seed { get; set; }

    public string? Furniture { get; set; }

    public string? Paissa { get; set; }

    public string? Question { get; set; }

    public int Option { get; set; }

    public bool Auto { get; set; }

    public string? Result { get; set; }

    public bool Hurt { get; set; }

    public bool Rested { get; set; }

    public int Xp { get; set; }
}

public sealed class ActiveAdventure
{
    public string Place { get; set; } = string.Empty;

    public double Hours { get; set; }

    public Role Role { get; set; }

    public DateTime StartUtc { get; set; }

    public DateTime EndUtc { get; set; }

    public List<AdvEvent> Events { get; set; } = new();

    public List<AdvQuestion> Questions { get; set; } = new();

    public AdvOutcome Outcome { get; set; }

    public int Xp { get; set; }

    public int Wounds { get; set; }
}

public sealed class AdventureResult
{
    public string Place { get; set; } = string.Empty;

    public Role Role { get; set; }

    public double Hours { get; set; }

    public AdvOutcome Outcome { get; set; }

    public int Xp { get; set; }

    public int LevelsGained { get; set; }

    public int Wins { get; set; }

    public int Losses { get; set; }

    public List<GearItem> Loot { get; set; } = new();

    public List<string> Treasures { get; set; } = new();

    public List<string> Seeds { get; set; } = new();

    public string? Furniture { get; set; }

    public string? Paissa { get; set; }

    public Dictionary<string, int>? Baits { get; set; }

    public string? Rod { get; set; }

    public string? Net { get; set; }

    public float Love { get; set; }

    public int Injured { get; set; }

    public int GearLeft { get; set; }

    public DateTime? BackUtc { get; set; }

    public bool Seen { get; set; }
}

public sealed partial class AdventureData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public Role Role { get; set; } = Role.Tank;

    public Dictionary<Role, int> Xp { get; set; } = new();

    public Dictionary<GearSlot, string> Equipped { get; set; } = new();

    public List<GearItem> Bag { get; set; } = new();

    public Dictionary<string, int> Treasures { get; set; } = new();

    public ActiveAdventure? Active { get; set; }

    public AdventureResult? Last { get; set; }

    public List<AdventureResult> History { get; set; } = new();

    public int Count { get; set; }

    public int Successes { get; set; }

    public bool StarterGiven { get; set; }

    public Dictionary<Role, string> Specs { get; set; } = new();

    public Dictionary<string, int> Skills { get; set; } = new();

    public List<AdvBuff> Buffs { get; set; } = new();

    public int Injury { get; set; }

    public float InjuryCare { get; set; }

    public int WinsTotal { get; set; }

    public int Answered { get; set; }

    public int TreasuresFound { get; set; }

    public List<string> PaissaParts { get; set; } = new();

    public HashSet<string> TreasuresSeen { get; set; } = new();

    public HashSet<string> PlacesDone { get; set; } = new();
}

public sealed record PlaceDef(string Id, int Level, string[] Enemies)
{
    public string? Scene { get; init; }

    public string SceneId => Scene ?? Id;

    public bool Underground => SceneId == "cave";
}

public sealed record TreasureDef(string Id, string Place, Rarity Rarity, int Price, SkillEffect? Eat = null);

public sealed class AdvBuff
{
    public SkillEffect Effect { get; set; }

    public float Value { get; set; }

    public DateTime UntilUtc { get; set; }

    public string Source { get; set; } = string.Empty;
}

public sealed record GearBase(string Id, GearSlot Slot, Role? Role, float Atk, float Mag, float Def, float Hp, float Luck)
{
    public string? Family { get; init; }

    public string FamilyId => Family ?? Id;

    public string? Spec { get; init; }
}

public static class AdventureCatalog
{
    public const int MaxLevel = 50;

    public const int BagSize = 60;

    public const int HistorySize = 5;

    public const double MinCountedHours = 0.25;

    public static readonly double[] Durations = { 0.5, 1, 2, 4, 8 };

    public const float MinNeed = 40;

    public const float RecallTired = 15;

    public const float RecallSad = 15;

    public static readonly PlaceDef[] Places =
    {
        new("meadow", 1, new[] { "slime", "bunny", "bee", "ladybug" }),
        new("forest", 5, new[] { "shroom", "wolf", "bee", "boar", "spider" }),
        new("coast", 10, new[] { "crab", "slime", "bird", "turtle", "jelly" }),
        new("cave", 15, new[] { "bat", "slime", "golem", "spider", "mole" }),
        new("ruins", 20, new[] { "ghost", "golem", "bat", "mummy", "armor" }),
        new("mountain", 25, new[] { "yeti", "bird", "wolf", "penguin", "griffin" }),

        new("hills", 3, new[] { "bunny", "bee", "slime", "snail", "ladybug" }) { Scene = "meadow" },
        new("flowerfield", 7, new[] { "bee", "bunny", "shroom", "butterfly", "ladybug" }) { Scene = "meadow" },
        new("deepwood", 12, new[] { "wolf", "shroom", "ghost", "boar", "treant" }) { Scene = "forest" },
        new("swamp", 14, new[] { "frog", "slime", "bat", "snail", "wisp" }),
        new("mushwood", 17, new[] { "shroom", "slime", "bat", "treant", "butterfly" }) { Scene = "forest" },
        new("desert", 18, new[] { "scorpion", "bird", "golem", "cactus", "snake" }),
        new("reef", 22, new[] { "crab", "frog", "bird", "jelly", "octopus" }) { Scene = "coast" },
        new("mine", 27, new[] { "golem", "bat", "salamander", "mole", "crystal" }) { Scene = "cave" },
        new("oasis", 28, new[] { "scorpion", "frog", "bird", "cactus", "snake" }) { Scene = "desert" },
        new("isle", 30, new[] { "crab", "bird", "ghost", "turtle", "octopus" }) { Scene = "coast" },
        new("temple", 32, new[] { "ghost", "golem", "scorpion", "mummy", "snake" }) { Scene = "ruins" },
        new("bog", 33, new[] { "frog", "ghost", "slime", "wisp", "snail" }) { Scene = "swamp" },
        new("crystalcave", 35, new[] { "golem", "bat", "ghost", "crystal", "spider" }) { Scene = "cave" },
        new("glacier", 37, new[] { "yeti", "wolf", "bird", "penguin" }) { Scene = "mountain" },
        new("volcano", 38, new[] { "salamander", "golem", "drake", "bomb" }),
        new("citadel", 40, new[] { "ghost", "golem", "drake", "armor", "mummy" }) { Scene = "ruins" },
        new("sky", 42, new[] { "bird", "drake", "ghost", "griffin", "star" }),
        new("ashland", 43, new[] { "salamander", "drake", "golem", "bomb" }) { Scene = "volcano" },
        new("summit", 45, new[] { "yeti", "drake", "bird", "griffin" }) { Scene = "mountain" },
        new("starfall", 50, new[] { "ghost", "drake", "golem", "star", "crystal" }),
    };

    private static readonly GearBase[] Core =
    {
        new("cap", GearSlot.Head, null, 0.4f, 0.4f, 0.6f, 0.6f, 0.6f),
        new("helm", GearSlot.Head, null, 0.3f, 0, 1.2f, 1, 0),
        new("hood", GearSlot.Head, null, 0.5f, 0.3f, 0.4f, 0.4f, 1),
        new("circlet", GearSlot.Head, null, 0, 1.2f, 0.4f, 0.6f, 0.3f),
        new("tunic", GearSlot.Body, null, 0.6f, 0.6f, 0.8f, 1, 0.4f),
        new("plate", GearSlot.Body, null, 0.4f, 0, 1.8f, 1.6f, 0),
        new("leather", GearSlot.Body, null, 1, 0, 0.8f, 0.8f, 0.8f),
        new("robe", GearSlot.Body, null, 0, 1.6f, 0.6f, 0.8f, 0.4f),
        new("sword", GearSlot.Weapon, Role.Tank, 1.2f, 0, 1.2f, 1, 0),
        new("staff", GearSlot.Weapon, Role.Healer, 0.2f, 1.8f, 0.6f, 0.8f, 0.2f),
        new("axe", GearSlot.Weapon, Role.Melee, 2, 0, 0.4f, 0.6f, 0.4f),
        new("bow", GearSlot.Weapon, Role.Ranged, 1.8f, 0, 0.2f, 0.4f, 1),
        new("rod", GearSlot.Weapon, Role.Caster, 0, 2, 0.2f, 0.6f, 0.6f),
        new("daggers", GearSlot.Weapon, Role.Melee, 1.8f, 0, 0.3f, 0.5f, 0.9f) { Spec = "ninja" },
        new("wraps", GearSlot.Weapon, Role.Melee, 1.9f, 0, 0.5f, 0.8f, 0.3f) { Spec = "monk" },
        new("greataxe", GearSlot.Weapon, Role.Tank, 1.6f, 0, 1.0f, 1.0f, 0) { Spec = "warrior" },
        new("globe", GearSlot.Weapon, Role.Healer, 0.2f, 1.8f, 0.5f, 0.8f, 0.4f) { Spec = "astrologian" },
        new("gun", GearSlot.Weapon, Role.Ranged, 1.9f, 0, 0.2f, 0.4f, 0.9f) { Spec = "machinist" },
        new("flamerod", GearSlot.Weapon, Role.Caster, 0, 2.1f, 0.1f, 0.5f, 0.5f) { Spec = "blackmage" },
        new("tome", GearSlot.Weapon, Role.Caster, 0.1f, 1.9f, 0.3f, 0.7f, 0.6f) { Spec = "summoner" },
    };

    private static readonly (string Family, string[] Ids)[] Looks =
    {
        ("cap", new[] { "cap_wide", "cap_beret", "cap_bandana" }),
        ("helm", new[] { "helm_horned", "helm_winged", "helm_plumed" }),
        ("hood", new[] { "hood_cat", "hood_scarf", "hood_wizard" }),
        ("circlet", new[] { "circlet_laurel", "circlet_tiara", "circlet_flowers" }),
        ("tunic", new[] { "tunic_cape", "tunic_sash", "tunic_quilted" }),
        ("plate", new[] { "plate_pauldron", "plate_gold", "plate_chain" }),
        ("leather", new[] { "leather_straps", "leather_fur", "leather_hunter" }),
        ("robe", new[] { "robe_rope", "robe_night", "robe_mantle" }),
        ("sword", new[] { "sword_kite", "sword_round", "sword_moogle" }),
        ("staff", new[] { "staff_flower", "staff_ring", "staff_moon" }),
        ("axe", new[] { "axe_double", "axe_wood", "axe_bearded" }),
        ("bow", new[] { "bow_recurve", "bow_long", "bow_leaf" }),
        ("rod", new[] { "rod_crystal", "rod_twisted", "rod_moon" }),
        ("daggers", new[] { "daggers_kunai", "daggers_curved", "daggers_crystal" }),
        ("wraps", new[] { "wraps_iron", "wraps_tiger", "wraps_spirit" }),
        ("greataxe", new[] { "greataxe_double", "greataxe_crescent", "greataxe_rune" }),
        ("globe", new[] { "globe_cards", "globe_planet", "globe_sun" }),
        ("gun", new[] { "gun_rifle", "gun_blaster", "gun_cannon" }),
        ("flamerod", new[] { "flamerod_ice", "flamerod_thunder", "flamerod_dark" }),
        ("tome", new[] { "tome_red", "tome_scroll", "tome_star" }),
    };

    public static readonly GearBase[] Bases = Core
        .Concat(Looks.SelectMany(l => l.Ids.Select(id => Core.First(c => c.Id == l.Family) with { Id = id, Family = l.Family })))
        .ToArray();


    public static readonly TreasureDef[] Treasures =
    {
        new("tr_clover", "meadow", Rarity.Common, 29),
        new("tr_honey", "meadow", Rarity.Rare, 110, SkillEffect.Xp),
        new("tr_sunstone", "meadow", Rarity.Epic, 310),
        new("tr_acorn", "forest", Rarity.Common, 34, SkillEffect.Stamina),
        new("tr_amber", "forest", Rarity.Rare, 120),
        new("tr_fairylamp", "forest", Rarity.Epic, 340),
        new("tr_shell", "coast", Rarity.Common, 40),
        new("tr_pearl", "coast", Rarity.Rare, 135),
        new("tr_bottle", "coast", Rarity.Epic, 380),
        new("tr_crystal", "cave", Rarity.Common, 46),
        new("tr_geode", "cave", Rarity.Rare, 155),
        new("tr_glowstone", "cave", Rarity.Epic, 420),
        new("tr_coin", "ruins", Rarity.Common, 52),
        new("tr_idol", "ruins", Rarity.Rare, 170),
        new("tr_crown", "ruins", Rarity.Epic, 460),
        new("tr_feather", "mountain", Rarity.Common, 58),
        new("tr_icelily", "mountain", Rarity.Rare, 185),
        new("tr_skyshard", "mountain", Rarity.Epic, 500),

        new("tr_dandelion", "hills", Rarity.Common, 32),
        new("tr_kite", "hills", Rarity.Rare, 115),
        new("tr_windchime", "hills", Rarity.Epic, 330),
        new("tr_nectar", "flowerfield", Rarity.Common, 36, SkillEffect.Food),
        new("tr_rainbowpetal", "flowerfield", Rarity.Rare, 125),
        new("tr_fairycrown", "flowerfield", Rarity.Epic, 360),
        new("tr_owlfeather", "deepwood", Rarity.Common, 42),
        new("tr_oldmap", "deepwood", Rarity.Rare, 145, SkillEffect.Loot),
        new("tr_heartwood", "deepwood", Rarity.Epic, 400),
        new("tr_lilypad", "swamp", Rarity.Common, 45),
        new("tr_swampberry", "swamp", Rarity.Rare, 150, SkillEffect.Heal),
        new("tr_froggem", "swamp", Rarity.Epic, 410),
        new("tr_sporecap", "mushwood", Rarity.Common, 48, SkillEffect.Stamina),
        new("tr_glowshroom", "mushwood", Rarity.Rare, 160),
        new("tr_mushkingcrown", "mushwood", Rarity.Epic, 430),
        new("tr_sandglass", "desert", Rarity.Common, 50),
        new("tr_cactusfruit", "desert", Rarity.Rare, 165, SkillEffect.Grit),
        new("tr_sunscarab", "desert", Rarity.Epic, 440),
        new("tr_coral", "reef", Rarity.Common, 54),
        new("tr_seastar", "reef", Rarity.Rare, 175),
        new("tr_mermaidcomb", "reef", Rarity.Epic, 470),
        new("tr_ore", "mine", Rarity.Common, 60),
        new("tr_minerlamp", "mine", Rarity.Rare, 190),
        new("tr_goldnugget", "mine", Rarity.Epic, 510),
        new("tr_date", "oasis", Rarity.Common, 62, SkillEffect.Hp),
        new("tr_oasiswater", "oasis", Rarity.Rare, 195, SkillEffect.Heal),
        new("tr_mirage", "oasis", Rarity.Epic, 520),
        new("tr_coconut", "isle", Rarity.Common, 64, SkillEffect.Stamina),
        new("tr_pirategold", "isle", Rarity.Rare, 200),
        new("tr_treasuremap", "isle", Rarity.Epic, 530, SkillEffect.Rare),
        new("tr_incense", "temple", Rarity.Common, 66),
        new("tr_goldenmask", "temple", Rarity.Rare, 205),
        new("tr_sunorb", "temple", Rarity.Epic, 550),
        new("tr_bogpearl", "bog", Rarity.Common, 68),
        new("tr_witchbrew", "bog", Rarity.Rare, 210, SkillEffect.Mag),
        new("tr_shadowstone", "bog", Rarity.Epic, 560),
        new("tr_prism", "crystalcave", Rarity.Common, 70),
        new("tr_starcrystal", "crystalcave", Rarity.Rare, 215),
        new("tr_heartcrystal", "crystalcave", Rarity.Epic, 570),
        new("tr_frostberry", "glacier", Rarity.Common, 72, SkillEffect.Def),
        new("tr_mammothtusk", "glacier", Rarity.Rare, 225),
        new("tr_eternalice", "glacier", Rarity.Epic, 590),
        new("tr_obsidian", "volcano", Rarity.Common, 74),
        new("tr_firepepper", "volcano", Rarity.Rare, 225, SkillEffect.Atk),
        new("tr_phoenixfeather", "volcano", Rarity.Epic, 590),
        new("tr_banner", "citadel", Rarity.Common, 76),
        new("tr_knightcrest", "citadel", Rarity.Rare, 235),
        new("tr_royalsceptre", "citadel", Rarity.Epic, 610),
        new("tr_cloudcotton", "sky", Rarity.Common, 78),
        new("tr_skyapple", "sky", Rarity.Rare, 240, SkillEffect.Luck),
        new("tr_windharp", "sky", Rarity.Epic, 620),
        new("tr_ember", "ashland", Rarity.Common, 80),
        new("tr_dragonscale", "ashland", Rarity.Rare, 245),
        new("tr_dragonegg", "ashland", Rarity.Epic, 630),
        new("tr_snowcrown", "summit", Rarity.Common, 82),
        new("tr_auroraveil", "summit", Rarity.Rare, 250),
        new("tr_skythrone", "summit", Rarity.Epic, 650),
        new("tr_stardust", "starfall", Rarity.Common, 88),
        new("tr_cometcake", "starfall", Rarity.Rare, 265, SkillEffect.Xp),
        new("tr_fallenstar", "starfall", Rarity.Epic, 690),
    };

    public static TreasureDef? Treasure(string? id) => Treasures.FirstOrDefault(t => t.Id == id);

    public const double SeedChance = 0.06;

    public const double FurnitureChance = 0.04;

    public static readonly (string Id, string[] Places, double Chance)[] PaissaParts =
    {
        ("pp_whistle", new[] { "desert", "oasis" }, 0.1),
        ("pp_bowtie", new[] { "ruins", "mine" }, 0.1),
        ("pp_nest", new[] { "deepwood", "mushwood" }, 0.1),
        ("pp_feather", new[] { "mountain", "isle" }, 0.1),
        ("pp_score", new[] { "cave", "reef" }, 0.1),
    };

    public static readonly Dictionary<string, string> PlaceSeeds = new()
    {
        ["meadow"] = "moon_berry",
        ["forest"] = "star_shroom",
        ["coast"] = "cloud_melon",
        ["cave"] = "crystal_bloom",
        ["ruins"] = "gold_pumpkin",
        ["mountain"] = "dragon_pepper",
    };

    public static int GearPrice(GearItem g) => (int)((10 + (g.Level * 1.1f)) * (g.Rarity switch { Rarity.Epic => 3f, Rarity.Rare => 1.8f, _ => 1f }));
    public static PlaceDef? Place(string? id) => Places.FirstOrDefault(p => p.Id == id);

    public static GearBase? Base(string id) => Bases.FirstOrDefault(b => b.Id == id);

    public static int XpFor(int level)
    {
        var n = Limit.Clamp(level, 1, MaxLevel) - 1;
        return (40 * n) + (12 * n * n);
    }

    public static int LevelFor(int xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= XpFor(level + 1))
            level++;
        return level;
    }

    public static (float Atk, float Mag, float Def, float Hp, float Luck) RoleStats(Role role, int l) => role switch
    {
        Role.Tank => (2 + l, 1 + (0.3f * l), 4 + (2 * l), 30 + (8 * l), 1 + (0.2f * l)),
        Role.Healer => (1 + (0.5f * l), 3 + (1.6f * l), 2 + l, 25 + (6 * l), 2 + (0.3f * l)),
        Role.Melee => (4 + (2 * l), 1, 2 + (0.8f * l), 25 + (6 * l), 2 + (0.4f * l)),
        Role.Ranged => (3 + (1.8f * l), 1, 1 + (0.6f * l), 22 + (5 * l), 3 + (0.6f * l)),
        _ => (1, 4 + (2 * l), 1 + (0.5f * l), 20 + (5 * l), 2 + (0.4f * l)),
    };

    public static float Power(float atk, float mag, float def, float hp) => atk + mag + (def * 0.8f) + (hp / 6);

    public static float Difficulty(int level)
    {
        var (a, m, d, h, _) = RoleStats(Role.Melee, level);
        return Power(a, m, d, h) + (0.8f * 3 * 2.5f * GearBudget(level));
    }

    public static float GearBudget(int level) => 1 + (level * 0.35f);

    public static float FormBonus(Form form, Role role) => (form, role) switch
    {
        (Form.Adventurer, _) => 0.06f,
        (Form.Royal or Form.Classic, Role.Tank) => 0.1f,
        (Form.Scholar or Form.Chef, Role.Healer) => 0.1f,
        (Form.Grumpy or Form.Playful, Role.Melee) => 0.1f,
        (Form.Bard or Form.Courier, Role.Ranged) => 0.1f,
        (Form.Mage or Form.Dreamer, Role.Caster) => 0.1f,
        (Form.Gardener, Role.Healer) => 0.1f,
        (Form.Sweetheart, Role.Tank) => 0.1f,
        _ => 0f,
    };

    public static GearItem MakeGear(Random rng, GearBase b, int level, Rarity rarity)
    {
        var mult = rarity switch { Rarity.Epic => 1.8f, Rarity.Rare => 1.35f, _ => 1f };
        var budget = GearBudget(level) * mult;
        int Stat(float weight, float scale = 1) => weight <= 0 ? 0 : Math.Max(1, (int)MathF.Round(budget * weight * scale * (0.85f + ((float)rng.NextDouble() * 0.3f))));
        return new GearItem
        {
            Id = Guid.NewGuid().ToString("N")[..10],
            Base = b.Id,
            Slot = b.Slot,
            Role = b.Role,
            Rarity = rarity,
            Level = level,
            Atk = Stat(b.Atk),
            Mag = Stat(b.Mag),
            Def = Stat(b.Def),
            Hp = Stat(b.Hp, 4),
            Luck = Stat(b.Luck),
        };
    }
}

public sealed partial class AdventureSim
{
    private readonly PetSim sim;
    private readonly Random rng;

    private float rareBoost = 1;

    public AdventureSim(PetSim sim, Random rng)
    {
        this.sim = sim;
        this.rng = rng;
    }

    public AdventureData Data => sim.Profile.Adventure;

    public bool Away => Data.Active != null;

    public bool HasNews => Data.Last is { Seen: false };

    public int Level(Role role) => AdventureCatalog.LevelFor(Data.Xp.GetValueOrDefault(role));

    public int Level() => Level(Data.Role);

    public GearItem? Equipped(GearSlot slot)
        => Data.Equipped.TryGetValue(slot, out var id) ? Data.Bag.FirstOrDefault(g => g.Id == id) : null;

    public (int Atk, int Mag, int Def, int Hp, int Luck, float Power) Stats(Role? forRole = null)
    {
        RefreshKupoGear();
        var role = forRole ?? Data.Role;
        var (a, m, d, h, l) = AdventureCatalog.RoleStats(role, Level(role));
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            if (Equipped(slot) is not { } g || (g.Role != null && g.Role != role))
                continue;
            a += g.Atk;
            m += g.Mag;
            d += g.Def;
            h += g.Hp;
            l += g.Luck;
        }

        a *= 1 + (Effect(role, SkillEffect.Atk) / 100);
        m *= 1 + (Effect(role, SkillEffect.Mag) / 100);
        d *= 1 + (Effect(role, SkillEffect.Def) / 100);
        h *= 1 + (Effect(role, SkillEffect.Hp) / 100);
        l *= 1 + (Effect(role, SkillEffect.Luck) / 100);

        var bonus = 1 + FormBonus(role);
        var power = AdventureCatalog.Power(a, m, d, h) * bonus;
        return ((int)a, (int)m, (int)d, (int)h, (int)l, power);
    }

    public float FormBonus(Role role) => sim.Pet.Stage == Stage.Adult ? AdventureCatalog.FormBonus(sim.Pet.Form, role) + (sim.Pet.Ascended ? 0.05f : 0) : 0;

    public float Ratio(PlaceDef place) => Stats().Power / AdventureCatalog.Difficulty(place.Level);

    public float WinChance(PlaceDef place) => Math.Clamp(0.75f + ((Ratio(place) - 1) * 1.1f) + (Effect(Data.Role, SkillEffect.Win) / 100) - (0.05f * Data.Injury), 0.1f, 0.97f);

    public void SetRole(Role role)
    {
        if (Away || Data.Tower != null)
            return;
        Data.Role = role;
        sim.Touch();
    }

    public bool Equip(string id)
    {
        if (Away || Data.Bag.FirstOrDefault(g => g.Id == id) is not { } g || (g.Role != null && g.Role != Data.Role))
            return false;
        Data.Equipped[g.Slot] = g.Id;
        sim.Touch();
        return true;
    }

    public void Unequip(GearSlot slot)
    {
        if (Away)
            return;
        Data.Equipped.Remove(slot);
        sim.Touch();
    }

    public void Discard(string id)
    {
        if (Away)
            return;
        foreach (var (slot, eq) in Data.Equipped.ToList())
        {
            if (eq == id)
                Data.Equipped.Remove(slot);
        }

        Data.Bag.RemoveAll(g => g.Id == id);
        sim.Touch();
    }


    public void EnsureStarter()
    {
        if (Data.StarterGiven)
            return;
        Data.StarterGiven = true;
        foreach (var id in new[] { "cap", "tunic", "sword", "staff", "axe", "bow", "rod" })
        {
            var g = AdventureCatalog.MakeGear(rng, AdventureCatalog.Base(id)!, 1, Rarity.Common);
            Data.Bag.Add(g);
            if (g.Role == null || g.Role == Data.Role)
                Data.Equipped[g.Slot] = g.Id;
        }

        sim.Touch();
    }

    public string? Spec(Role role) => Data.Specs.GetValueOrDefault(role);

    private static string Key(Role role, string skill) => $"{role}:{skill}";

    public int Rank(Role role, string skill) => Data.Skills.GetValueOrDefault(Key(role, skill));

    public int Spent(Role role) => Data.Skills.Where(kv => kv.Key.StartsWith(role + ":", StringComparison.Ordinal)).Sum(kv => kv.Value);

    public int Points(Role role) => Math.Max(0, Level(role) - 1 - Spent(role));

    public float Effect(Role role, SkillEffect effect)
    {
        var total = 0f;
        foreach (var (key, rank) in Data.Skills)
        {
            var colon = key.IndexOf(':');
            if (colon < 0 || key[..colon] != role.ToString() || SkillCatalog.Skill(key[(colon + 1)..]) is not { } s || s.Effect != effect)
                continue;
            total += s.PerRank * rank;
        }

        if (SkillCatalog.Spec(Spec(role)) is { } spec)
            total += spec.Passive.Where(p => p.Effect == effect).Sum(p => p.Value);

        total += KupoPerks(role, effect);

        total += ActiveBuffs.Where(b => b.Effect == effect).Sum(b => b.Value);
        return total;
    }

    public string? CantLearn(Role role, AdvSkillDef s)
    {
        if (Away)
            return "adv.skill_away";
        if (!SkillCatalog.Fits(s, role) || (s.Spec != null && s.Spec != Spec(role)))
            return "adv.skill_spec";
        if (Rank(role, s.Id) >= s.MaxRank)
            return "adv.skill_max";
        if (Level(role) < s.MinLevel)
            return "adv.skill_level";
        if (s.Tier > 0 && SkillCatalog.Branch(s.Branch, role, Spec(role)).Where(o => o.Tier == s.Tier - 1).Sum(o => Rank(role, o.Id)) <= 0)
            return "adv.skill_prev";
        if (Points(role) <= 0)
            return "adv.skill_points";
        return null;
    }

    public bool Learn(Role role, string id)
    {
        if (SkillCatalog.Skill(id) is not { } s || CantLearn(role, s) != null)
            return false;
        Data.Skills[Key(role, id)] = Rank(role, id) + 1;
        sim.Touch();
        return true;
    }

    public bool SetSpec(Role role, string id)
    {
        if (Away || SkillCatalog.Spec(id) is not { } spec || spec.Role != role || Level(role) < SkillCatalog.SpecLevel)
            return false;
        if (Spec(role) is { } old && old != id)
        {
            foreach (var s in SkillCatalog.Skills.Where(s => s.Spec == old))
                Data.Skills.Remove(Key(role, s.Id));
        }

        Data.Specs[role] = id;
        sim.Touch();
        return true;
    }

    public bool ResetSkills(Role role)
    {
        var cost = SkillCatalog.ResetCost(Level(role));
        if (Away || Spent(role) == 0 || sim.Profile.Nuts < cost)
            return false;
        sim.Profile.Nuts -= cost;
        foreach (var key in Data.Skills.Keys.Where(k => k.StartsWith(role + ":", StringComparison.Ordinal)).ToList())
            Data.Skills.Remove(key);
        sim.Touch();
        return true;
    }
    public string? CantGo()
    {
        var pet = sim.Pet;
        if (Data.Tower != null)
            return "adv.why_tower";
        if (Away)
            return "adv.why_away";
        if (!pet.Created || pet.Stage is Stage.Egg or Stage.Baby)
            return "adv.why_baby";
        if (pet.Sleeping)
            return "adv.why_asleep";
        if (pet.Sick)
            return "adv.why_sick";
        if (Data.Injury >= InjuryBlock)
            return "adv.why_injured";
        if (pet.Energy < AdventureCatalog.MinNeed)
            return "adv.why_tired";
        if (pet.Hunger < AdventureCatalog.MinNeed)
            return "adv.why_hungry";
        if (pet.Health < AdventureCatalog.MinNeed)
            return "adv.why_hurt";
        return null;
    }

    public bool Start(string placeId, double hours)
    {
        if (CantGo() != null || AdventureCatalog.Place(placeId) is not { } place || !AdventureCatalog.Durations.Contains(hours))
            return false;

        var stats = Stats();
        var win = WinChance(place);
        var role = Data.Role;
        var maxLosses = (role is Role.Tank or Role.Healer ? 4 : 3) + (int)Effect(role, SkillEffect.Grit);
        var lootMult = 1 + (Effect(role, SkillEffect.Loot) / 100);
        var rescue = Effect(role, SkillEffect.Rescue) / 100;
        var heal = Math.Min(0.6f, Effect(role, SkillEffect.Heal) / 100);
        rareBoost = 1 + (Effect(role, SkillEffect.Rare) / 100);
        var count = Math.Clamp((int)Math.Round(hours * 3.5, MidpointRounding.AwayFromZero), 2, 28);
        var adv = new ActiveAdventure { Place = place.Id, Hours = hours, Role = role, StartUtc = sim.Now };
        var level = Level();
        var xpWin = 6 + (place.Level * 2);
        var losses = 0;
        var luck = stats.Luck;

        for (var i = 0; i < count; i++)
        {
            var at = hours * (i + 0.5 + ((rng.NextDouble() - 0.5) * 0.6)) / count;
            var roll = rng.NextDouble();
            var ev = new AdvEvent { At = at };
            if (roll < 0.58)
            {
                ev.Enemy = place.Enemies[rng.Next(place.Enemies.Length)];
                if (rng.NextDouble() < win)
                {
                    ev.Kind = AdvEventKind.Win;
                    adv.Xp += xpWin;
                    if (rng.NextDouble() < (0.25 + (luck * 0.002)) * lootMult)
                    {
                        if (rng.NextDouble() < 0.6)
                            ev.Treasure = RollTreasure(place, luck);
                        else
                            ev.Loot = RollLoot(place, luck);
                    }
                }
                else if (rng.NextDouble() < rescue)
                {
                    ev.Kind = AdvEventKind.Win;
                    ev.Rescued = true;
                    adv.Xp += xpWin;
                }
                else
                {
                    ev.Kind = AdvEventKind.Lose;

                    if (rng.NextDouble() < heal)
                        ev.Healed = true;
                    else
                        losses++;
                }
            }
            else if (roll < 0.58 + Math.Min(0.3, 0.17 * lootMult))
            {
                ev.Kind = AdvEventKind.Find;
                var fr = rng.NextDouble();
                if (PaissaPartOf(place, adv) is { } part && rng.NextDouble() < part.Chance * rareBoost)
                    ev.Paissa = part.Id;
                else if (FurnitureOf(place, adv) is { } furn && rng.NextDouble() < AdventureCatalog.FurnitureChance * rareBoost)
                    ev.Furniture = furn;
                else if (fr < AdventureCatalog.SeedChance * rareBoost)
                    ev.Seed = RollSeed(place);
                else if (fr < 0.55)
                    ev.Treasure = RollTreasure(place, luck);
                else
                    ev.Loot = RollLoot(place, luck);
                adv.Xp += 3;
            }
            else
            {
                ev.Kind = rng.NextDouble() < 0.5 ? AdvEventKind.Rest : AdvEventKind.Walk;
                adv.Xp += 2;
            }

            adv.Events.Add(ev);

            if (losses >= maxLosses)
            {
                var retreatAt = at + Math.Min(0.25, hours * 0.05);
                adv.Events.Add(new AdvEvent { At = retreatAt, Kind = AdvEventKind.Retreat });
                adv.Outcome = (i + 1) < count / 2 ? AdvOutcome.Fail : AdvOutcome.Partial;
                adv.EndUtc = adv.StartUtc.AddHours(retreatAt + Math.Min(0.25, hours * 0.05));
                break;
            }
        }

        if (losses < maxLosses)
        {
            adv.Outcome = AdvOutcome.Success;
            adv.EndUtc = adv.StartUtc.AddHours(hours);
            adv.Xp += (int)(xpWin * hours);
        }

        var lastAt = adv.Events.FirstOrDefault(e => e.Kind == AdvEventKind.Retreat)?.At ?? (adv.EndUtc - adv.StartUtc).TotalHours;
        var asks = hours switch { < 1 => 1, <= 1 => 2, <= 2 => 3, <= 4 => 4, _ => 6 };
        var pool = QuestionCatalog.All.Where(x => x.Place == null || x.Place == place.Id || x.Place == place.SceneId).OrderBy(x => rng.NextDouble() * (x.Place != null ? 0.4 : 1)).ToList();
        for (var q = 0; q < asks; q++)
        {
            var qAt = lastAt * (0.12 + (0.7 * (q + (rng.NextDouble() * 0.3)) / asks));

            var window = Math.Min(QuestionCatalog.Window, Math.Min(lastAt * 0.45 / asks, (lastAt - qAt) * 0.8));
            if (window >= 0.03)
                adv.Questions.Add(new AdvQuestion { At = qAt, Deadline = qAt + window, Id = pool[q % pool.Count].Id });
        }

        FillTheWay(adv, place, lastAt);

        if (level > place.Level + 10)
            adv.Xp = Math.Max(1, adv.Xp / 3);
        adv.Xp = (int)(adv.Xp * (1 + FormBonus(role) + (Effect(role, SkillEffect.Xp) / 100)));
        adv.Wounds = losses;
        Data.Active = adv;
        sim.Pet.Sleeping = false;
        sim.Touch();
        return true;
    }

    private void FillTheWay(ActiveAdventure adv, PlaceDef place, double end)
    {
        var step = adv.Hours switch { < 1 => 0.065, <= 1 => 0.085, <= 2 => 0.12, <= 4 => 0.16, _ => 0.2 };
        var small = new List<AdvEvent> { new() { At = Math.Min(end * 0.5, 0.02 + (rng.NextDouble() * 0.015)) } };
        var from = small[0].At;
        foreach (var to in adv.Events.Select(e => e.At).Append(end).ToList())
        {
            var gap = to - from;
            var n = (int)Math.Round(gap / step) - 1;
            for (var i = 1; i <= n; i++)
                small.Add(new AdvEvent { At = from + (gap * (i + ((rng.NextDouble() - 0.5) * 0.5)) / (n + 1)) });
            from = Math.Max(from, to);
        }

        var chest = adv.Events.Any(e => e.Kind == AdvEventKind.Find) ? -1 : small.Count > 1 ? 1 + rng.Next(small.Count - 1) : -1;
        for (var i = 0; i < small.Count; i++)
        {
            var ev = small[i];
            ev.Small = true;
            var roll = i == 0 ? 0 : i == chest ? 0.7 : rng.NextDouble();
            if (roll < 0.6)
            {
                ev.Kind = AdvEventKind.Win;
                ev.Enemy = place.Enemies[rng.Next(place.Enemies.Length)];
            }
            else if (roll < 0.85)
            {
                ev.Kind = AdvEventKind.Find;
                ev.Bait = rng.NextDouble() < 0.7 ? "worm" : "dough";
            }
            else
            {
                ev.Kind = AdvEventKind.Rest;
            }
        }

        adv.Events = adv.Events.Concat(small).OrderBy(e => e.At).ToList();
    }

    private GearItem RollLoot(PlaceDef place, int luck)
    {
        var r = rng.NextDouble() * 100;
        var epic = (5 + (luck * 0.08)) * rareBoost;
        var rare = (25 + (luck * 0.2)) * rareBoost;
        var rarity = r < epic ? Rarity.Epic : r < epic + rare ? Rarity.Rare : Rarity.Common;

        var spec = Spec(Data.Role);
        var pool = AdventureCatalog.Bases.Where(b => b.Family == null
            && (b.Spec == null ? b.Role == null || b.Role == Data.Role || rng.NextDouble() < 0.25 : b.Role == Data.Role && b.Spec == spec)).ToArray();
        var family = pool[rng.Next(pool.Length)].Id;
        var looks = AdventureCatalog.Bases.Where(x => x.FamilyId == family).ToArray();
        var b = looks[rng.Next(looks.Length)];
        var level = Limit.Clamp(place.Level + rng.Next(0, 5), 1, AdventureCatalog.MaxLevel);
        return AdventureCatalog.MakeGear(rng, b, level, rarity);
    }


    private string RollTreasure(PlaceDef place, int luck)
    {
        var r = rng.NextDouble() * 100;
        var epic = (4 + (luck * 0.06)) * rareBoost;
        var rare = (22 + (luck * 0.15)) * rareBoost;
        var rarity = r < epic ? Rarity.Epic : r < epic + rare ? Rarity.Rare : Rarity.Common;
        return AdventureCatalog.Treasures.First(t => t.Place == place.Id && t.Rarity == rarity).Id;
    }

    public int TreasureCount(string id) => Data.Treasures.GetValueOrDefault(id);

    public int SellTreasure(string id, int units)
    {
        if (AdventureCatalog.Treasure(id) is not { } t || TreasureCount(id) <= 0)
            return 0;
        units = Math.Min(units, TreasureCount(id));
        Data.Treasures[id] = TreasureCount(id) - units;
        if (Data.Treasures[id] <= 0)
            Data.Treasures.Remove(id);
        var nuts = t.Price * units;
        sim.AddNuts(nuts, quiet: true);
        sim.Touch();
        return nuts;
    }

    public int SellGear(string id)
    {
        if (Away || Data.Bag.FirstOrDefault(g => g.Id == id) is not { } g)
            return 0;
        Discard(id);
        var nuts = AdventureCatalog.GearPrice(g);
        sim.AddNuts(nuts, quiet: true);
        return nuts;
    }


    public bool Recall()
    {
        if (Data.Active is not { } a || AdventureCatalog.Place(a.Place) is not { } place)
            return false;
        DecideExpired();
        a.Questions.Clear();
        var done = SoFar.ToList();
        if (done.Any(e => e.Kind == AdvEventKind.Retreat))
            return FinishNow();

        var xpWin = 6 + (place.Level * 2);
        var xp = done.Where(e => !e.Small).Sum(e => e.Kind switch { AdvEventKind.Win => xpWin, AdvEventKind.Find => 3, AdvEventKind.Lose => 0, AdvEventKind.Choice => 0, _ => 2 });
        var choiceXp = done.Where(e => e.Kind == AdvEventKind.Choice).Sum(e => e.Xp);
        if (Level(a.Role) > place.Level + 10)
            xp = Math.Max(done.Any(e => !e.Small) ? 1 : 0, xp / 3);
        a.Xp = (int)(xp * (1 + FormBonus(a.Role) + (Effect(a.Role, SkillEffect.Xp) / 100))) + choiceXp;
        a.Events = done;
        a.Wounds = done.Count(e => (e.Kind == AdvEventKind.Lose || e.Hurt) && !e.Healed);
        a.Outcome = AdvOutcome.Recalled;
        a.Hours = Elapsed;
        a.EndUtc = sim.Now;
        return CheckReturn();
    }

    public bool RaiseTo(int level)
    {
        var role = Data.Role;
        if (Level(role) >= level)
            return false;
        Data.Xp[role] = AdventureCatalog.XpFor(Math.Min(level, AdventureCatalog.MaxLevel));
        sim.Touch();
        return true;
    }
    public bool FinishNow()
    {
        if (Data.Active is not { } a)
            return false;
        var shift = a.EndUtc - sim.Now;
        a.StartUtc -= shift;
        a.EndUtc = sim.Now;
        return CheckReturn();
    }


    public const int InjuryBlock = 2;

    public const float CarePerLevel = 20;

    public void CareInjury(float points)
    {
        if (Data.Injury <= 0 || points <= 0 || Away)
            return;
        Data.InjuryCare += points;
        var before = Data.Injury;
        while (Data.Injury > 0 && Data.InjuryCare >= CarePerLevel)
        {
            Data.InjuryCare -= CarePerLevel;
            Data.Injury--;
        }

        if (Data.Injury == 0)
            Data.InjuryCare = 0;

        if (Data.Injury != before)
            sim.Touch();
    }

    public void HealOverTime(double hours)
    {
        if (Data.Injury > 0 && !Away && sim.Pet.Health >= 60)
            CareInjury((float)(hours * 1.5));
    }


    private (string Id, double Chance)? PaissaPartOf(PlaceDef place, ActiveAdventure trip)
    {
        if (sim.Garden.Data.Butler)
            return null;
        foreach (var (id, places, chance) in AdventureCatalog.PaissaParts)
        {
            if (places.Contains(place.Id) && !Data.PaissaParts.Contains(id) && !trip.Events.Any(e => e.Paissa == id))
                return (id, chance);
        }

        return null;
    }

    private string? FurnitureOf(PlaceDef place, ActiveAdventure trip)
    {
        var item = Catalog.Furniture.Concat(Catalog.GardenTrees).FirstOrDefault(f => f.AdvPlace == place.Id && !sim.Has(f.Id) && !trip.Events.Any(e => e.Furniture == f.Id));
        return item?.Id;
    }

    private string RollSeed(PlaceDef place)
    {
        var rare = GardenCatalog.Crops.Where(c => c.Rare).ToArray();
        if (AdventureCatalog.PlaceSeeds.TryGetValue(place.Id, out var fav) && rng.NextDouble() < 0.7)
            return fav;
        return rare[rng.Next(rare.Length)].Id;
    }

    public int SeedCount(string cropId) => sim.Garden.Data.Seeds.TryGetValue(cropId, out var n) ? n : 0;

    public int SellSeed(string cropId)
    {
        if (GardenCatalog.Get(cropId) is not { Rare: true } crop || SeedCount(cropId) <= 0)
            return 0;
        var seeds = sim.Garden.Data.Seeds;
        seeds[cropId] = seeds[cropId] - 1;
        if (seeds[cropId] <= 0)
            seeds.Remove(cropId);
        sim.AddNuts(crop.SeedPrice, quiet: true);
        sim.Touch();
        return crop.SeedPrice;
    }

    public static float CropBuffValue(SkillEffect effect, CropQuality quality)
    {
        var q = quality switch { CropQuality.Gold => 1.6f, CropQuality.Silver => 1.25f, _ => 1f };
        var baseValue = effect switch
        {
            SkillEffect.Win => 5f,
            SkillEffect.Heal => 10f,
            _ => 20f,
        };
        return MathF.Round(baseValue * q);
    }

    public const double CropBuffHours = 48;

    public void AddBuff(SkillEffect effect, float value, double hours, string source)
    {
        Data.Buffs.RemoveAll(b => b.UntilUtc <= sim.Now);
        var old = Data.Buffs.FirstOrDefault(b => b.Effect == effect);
        var until = sim.Now.AddHours(hours);
        if (old != null)
        {
            if (value >= old.Value)
                old.Source = source;
            old.Value = Math.Max(old.Value, value);
            old.UntilUtc = old.UntilUtc > until ? old.UntilUtc : until;
        }
        else
        {
            Data.Buffs.Add(new AdvBuff { Effect = effect, Value = value, UntilUtc = until, Source = source });
        }

        sim.Touch();
    }

    public IEnumerable<AdvBuff> ActiveBuffs => Data.Buffs.Where(b => b.UntilUtc > sim.Now);

    public static (float Hunger, float Happy, float Health, float Value, double Hours) EatValues(TreasureDef t)
    {
        var k = t.Rarity switch { Rarity.Epic => 2, Rarity.Rare => 1, _ => 0 };
        var mult = new[] { 1f, 1.8f, 3f }[k];
        var baseValue = t.Eat switch
        {
            SkillEffect.Win => 4f,
            SkillEffect.Atk or SkillEffect.Mag or SkillEffect.Def or SkillEffect.Hp => 6f,
            SkillEffect.Luck => 10f,
            SkillEffect.Heal or SkillEffect.Rescue => 6f,
            SkillEffect.Grit => 1f,
            _ => 15f,
        };
        var value = t.Eat == SkillEffect.Grit ? 1 : MathF.Round(baseValue * mult);
        return (new[] { 12f, 22f, 35f }[k], new[] { 4f, 8f, 15f }[k], new[] { 3f, 6f, 12f }[k], value, new[] { 6d, 12d, 24d }[k]);
    }

    public string? EatTreasure(string id)
    {
        if (AdventureCatalog.Treasure(id) is not { Eat: { } effect } t || TreasureCount(id) <= 0)
            return "adv.eat_cant";
        var pet = sim.Pet;
        if (Away)
            return "adv.eat_away";
        if (pet.Sleeping)
            return "adv.eat_asleep";
        if (pet.Hunger >= 97)
            return "adv.eat_full";

        var (hunger, happy, health, value, hours) = EatValues(t);
        Data.Treasures[id] = TreasureCount(id) - 1;
        if (Data.Treasures[id] <= 0)
            Data.Treasures.Remove(id);
        pet.Hunger = Math.Min(100, pet.Hunger + hunger);
        pet.Happiness = Math.Min(100, pet.Happiness + sim.MealJoy(happy));
        pet.Health = Math.Min(pet.Sick ? 60 : 100, pet.Health + health);
        CareInjury(health);

        AddBuff(effect, value, hours, id);
        return null;
    }

    public AdvQuestion? OpenQuestion
    {
        get
        {
            if (Data.Active is not { } a)
                return null;
            var e = Elapsed;
            return a.Questions.FirstOrDefault(q => q.At <= e && e < q.Deadline);
        }
    }

    public double QuestionLeft(AdvQuestion q) => Math.Max(0, q.Deadline - Elapsed);

    public AdvEvent? Answer(int option)
    {
        if (Data.Active is not { } a || OpenQuestion is not { } q)
            return null;
        Data.Answered++;
        return Resolve(a, q, option, false, Elapsed);
    }

    public void DecideExpired()
    {
        if (Data.Active is not { } a)
            return;
        var e = Elapsed;
        foreach (var q in a.Questions.Where(q => q.Deadline <= e).OrderBy(q => q.At).ToList())
        {
            var n = QuestionCatalog.Get(q.Id)?.Options.Length ?? 2;
            Resolve(a, q, rng.Next(n), true, q.Deadline);
        }
    }

    private AdvEvent Resolve(ActiveAdventure a, AdvQuestion q, int option, bool auto, double at)
    {
        a.Questions.Remove(q);
        var def = QuestionCatalog.Get(q.Id);
        var options = def?.Options ?? new[] { ChoiceKind.Safe };
        option = Limit.Clamp(option, 0, options.Length - 1);
        var ev = new AdvEvent { At = at, Kind = AdvEventKind.Choice, Question = q.Id, Option = option, Auto = auto };
        if (AdventureCatalog.Place(a.Place) is not { } place)
            return ev;

        var luck = Stats(a.Role).Luck;
        var mult = 1 + FormBonus(a.Role) + (Effect(a.Role, SkillEffect.Xp) / 100);
        var xpWin = 6 + (place.Level * 2);
        rareBoost = 1 + (Effect(a.Role, SkillEffect.Rare) / 100);
        switch (options[option])
        {
            case ChoiceKind.Safe:
                ev.Result = "calm";
                ev.Xp = (int)(xpWin * mult);
                break;
            case ChoiceKind.Rest:
                ev.Result = "rest";
                ev.Rested = true;
                ev.Xp = (int)(2 * mult);
                break;
            case ChoiceKind.Explore:
            {
                var r = rng.NextDouble();
                if (r < AdventureCatalog.SeedChance * 1.5 * rareBoost)
                {
                    ev.Seed = RollSeed(place);
                    ev.Result = "found";
                }
                else if (r < 0.45)
                {
                    ev.Loot = RollLoot(place, luck);
                    ev.Result = "found";
                }
                else if (r < 0.75)
                {
                    ev.Treasure = RollTreasure(place, luck);
                    ev.Result = "found";
                }
                else
                {
                    ev.Result = "nothing";
                }

                ev.Xp = (int)(3 * mult);
                break;
            }

            default:
                if (rng.NextDouble() < 0.55 + (luck * 0.002))
                {
                    rareBoost *= 1.8f;
                    ev.Treasure = RollTreasure(place, luck);
                    ev.Result = "good";
                    ev.Xp = (int)(xpWin * mult);
                }
                else
                {
                    ev.Hurt = true;
                    ev.Healed = rng.NextDouble() < Math.Min(0.6f, Effect(a.Role, SkillEffect.Heal) / 100);
                    ev.Result = ev.Healed ? "healed" : "bad";
                    if (!ev.Healed)
                        a.Wounds++;
                }

                break;
        }

        a.Xp += ev.Xp;
        var index = a.Events.FindIndex(x => x.At > at);
        a.Events.Insert(index < 0 ? a.Events.Count : index, ev);
        sim.Touch();
        return ev;
    }

    public double Elapsed => Data.Active is { } a ? Math.Max(0, (sim.Now - a.StartUtc).TotalHours) : 0;

    public IEnumerable<AdvEvent> SoFar => Data.Active is { } a ? a.Events.Where(e => e.At <= Elapsed) : Enumerable.Empty<AdvEvent>();

    public bool CheckReturn()
    {
        if (Data.Active is not { } a || sim.Now < a.EndUtc)
            return false;

        DecideExpired();
        a.Questions.Clear();
        var level0 = Level(a.Role);
        var loot = a.Outcome == AdvOutcome.Fail ? new List<GearItem>() : a.Events.Where(e => e.Loot != null).Select(e => e.Loot!).ToList();
        var space = Math.Max(0, AdventureCatalog.BagSize - Data.Bag.Count);
        var kept = loot.Take(space).ToList();
        var gearLeft = loot.Count - kept.Count;
        loot = kept;
        Data.Bag.AddRange(loot);
        var treasures = a.Outcome == AdvOutcome.Fail ? new List<string>() : a.Events.Where(e => e.Treasure != null).Select(e => e.Treasure!).ToList();
        foreach (var t in treasures)
            Data.Treasures[t] = TreasureCount(t) + 1;
        var seedsFound = a.Outcome == AdvOutcome.Fail ? new List<string>() : a.Events.Where(e => e.Seed != null).Select(e => e.Seed!).ToList();
        foreach (var sd in seedsFound)
            sim.Garden.Data.Seeds[sd] = SeedCount(sd) + 1;
        var furnFound = a.Outcome == AdvOutcome.Fail ? null : a.Events.Select(e => e.Furniture).FirstOrDefault(x => x != null);
        if (furnFound != null)
            sim.Profile.Owned.Add(furnFound);
        var paissaFound = a.Outcome == AdvOutcome.Fail ? null : a.Events.Select(e => e.Paissa).FirstOrDefault(x => x != null && !Data.PaissaParts.Contains(x));
        if (paissaFound is { } pf && !sim.Garden.Data.Butler)
            Data.PaissaParts.Add(pf);
        var tackle = (Baits: (Dictionary<string, int>?)null, Rod: (string?)null);
        string? netFound = null;
        if (a.Outcome != AdvOutcome.Fail && (a.Outcome != AdvOutcome.Recalled || a.Hours >= AdventureCatalog.MinCountedHours))
        {
            var (level, won) = (AdventureCatalog.Place(a.Place)?.Level ?? 1, a.Outcome == AdvOutcome.Success);
            tackle = sim.Lake.FindTackle(level, a.Hours, won, rng);

            if (tackle.Rod == null)
                netFound = sim.Woods.FindNet(level, a.Hours, won, rng);
        }

        var xp = a.Outcome == AdvOutcome.Fail ? a.Xp / 3 : a.Xp;
        Data.Xp[a.Role] = Math.Min(AdventureCatalog.XpFor(AdventureCatalog.MaxLevel), Data.Xp.GetValueOrDefault(a.Role) + xp);
        if (a.Outcome != AdvOutcome.Recalled || a.Hours >= AdventureCatalog.MinCountedHours)
            Data.Count++;
        if (a.Outcome == AdvOutcome.Success)
        {
            Data.Successes++;
            Data.PlacesDone.Add(a.Place);
        }

        if (a.Outcome != AdvOutcome.Fail)
        {
            foreach (var bait in a.Events.Where(e => e.Bait != null).Select(e => e.Bait!))
            {
                var baits = tackle.Baits ?? new();
                baits[bait] = baits.GetValueOrDefault(bait) + 1;
                sim.Lake.AddBait(bait, 1);
                tackle.Baits = baits;
            }
        }

        Data.WinsTotal += a.Events.Count(e => e.Kind == AdvEventKind.Win && !e.Small);
        CountBestiary(a);
        Data.TreasuresFound += treasures.Count;
        foreach (var t in treasures)
            Data.TreasuresSeen.Add(t);

        var pet = sim.Pet;
        var h = (float)a.Hours;
        var food = 1 - Math.Min(0.6f, Effect(a.Role, SkillEffect.Food) / 100);
        var stamina = 1 - Math.Min(0.6f, Effect(a.Role, SkillEffect.Stamina) / 100);
        if (a.Events.Any(e => e.Rested))
            stamina *= 0.7f;
        var mend = 1 - Math.Min(0.8f, Effect(a.Role, SkillEffect.Mend) / 100);
        pet.Hunger = Math.Max(5, pet.Hunger - ((8 + (7 * h)) * food));
        var recalled = a.Outcome == AdvOutcome.Recalled;
        pet.Energy = Math.Max(5, pet.Energy - (((10 + (8 * h)) * stamina) + (recalled ? AdventureCatalog.RecallTired : 0)));
        pet.Hygiene = Math.Max(5, pet.Hygiene - (5 + (4 * h)));
        pet.Health = Math.Max(10, pet.Health - (a.Wounds * 12 * mend));

        var hurt = a.Wounds * mend;
        var injured = hurt >= 3.5f ? 2 : hurt >= 1.5f ? 1 : 0;
        if (a.Outcome == AdvOutcome.Fail)
            injured = Math.Max(injured, 1);
        injured = Math.Min(injured, 3 - Data.Injury);
        if (injured > 0)
        {
            Data.Injury += injured;
            Data.InjuryCare = 0;
        }
        pet.Happiness = Math.Clamp(pet.Happiness + a.Outcome switch { AdvOutcome.Success => 8, AdvOutcome.Partial => 0, AdvOutcome.Recalled => -AdventureCatalog.RecallSad, _ => -8 }, 0, 100);

        var love = a.Outcome switch { AdvOutcome.Success => 3 + (1.5f * h), AdvOutcome.Partial => 2 + h, AdvOutcome.Recalled => 1 + (0.5f * h), _ => 2 + (0.5f * h) };
        var before = pet.Affection;
        sim.Love(love);

        Data.Last = new AdventureResult
        {
            Place = a.Place,
            Role = a.Role,
            Hours = a.Hours,
            Outcome = a.Outcome,
            Xp = xp,
            LevelsGained = Level(a.Role) - level0,
            Wins = a.Events.Count(e => e.Kind == AdvEventKind.Win && !e.Small),
            Losses = a.Events.Count(e => e.Kind == AdvEventKind.Lose),
            Loot = loot,
            Treasures = treasures,
            Seeds = seedsFound,
            Furniture = furnFound,
            Paissa = sim.Garden.Data.Butler ? null : paissaFound,
            Baits = tackle.Baits is { Count: > 0 } ? tackle.Baits : null,
            Rod = tackle.Rod,
            Net = netFound,
            GearLeft = gearLeft,
            BackUtc = sim.Now,
            Love = pet.Affection - before,
            Injured = injured,
        };
        Data.History ??= new();
        Data.History.Insert(0, Data.Last);
        if (Data.History.Count > AdventureCatalog.HistorySize)
            Data.History.RemoveRange(AdventureCatalog.HistorySize, Data.History.Count - AdventureCatalog.HistorySize);
        Data.Active = null;
        sim.Touch();
        return true;
    }

    public void MarkSeen()
    {
        if (Data.Last != null)
            Data.Last.Seen = true;
        sim.Touch();
    }
}
