using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum CropLight
{
    Any,
    Day,
    Night,
}

public enum CropShape
{
    Root,
    Leafy,
    Vine,
    Bush,
    Tree,
    Mandrake,
    Bulb,
}

public sealed record CropDef(
    string Id,
    int Level,
    int SeedPrice,
    int SellPrice,
    float GrowHours,
    float WaterHours,
    int Regrow,
    float RegrowHours,
    CropLight Light,
    float Fragile,
    CropShape Shape,
    float Hue)
{
    public string NameKey => "crop." + Id;

    public bool GivesNuts => Id == "kupo_bush";

    public bool Rare { get; init; }

    public SkillEffect? Buff { get; init; }

    public Season? Season { get; init; }
}

public enum CropQuality
{
    Normal,
    Silver,
    Gold,
}

public enum GardenSlot
{
    Fence,
    Path,
    Left,
    Right,
    Scarecrow,
    Lights,

    Corner,

    Pots,

    Compost,

    Orchard,

    Hive,

    Picnic,
}

public sealed record TreeDef(string Id, string Fruit, float GrowHours, float FruitHours, int Fruits, int Cap, float SeedChance);

public sealed class OrchardTree
{
    public string? Tree { get; set; }

    public float Grown { get; set; }

    public float FruitHours { get; set; }

    public int Ready { get; set; }

    public int Harvests { get; set; }
}

public readonly record struct CompostDef(float Hours, int Cap);

public static class GardenCatalog
{
    public static readonly string[] ShakeFruits = { "mirror_apple", "sun_lemon", "la_noscean_orange", "pixie_plum", "starlight_cherry", "ruby_tomato" };

    public const int MaxPlots = 12;
    public const int FertilizerPrice = 20;
    public const int RemedyPrice = 35;

    public static readonly CropDef[] Crops =
    {
        new("coerthas_carrot", 1, 6, 14, 1f, 6f, 1, 0, CropLight.Any, 0.6f, CropShape.Root, 0.07f),
        new("popoto", 1, 8, 19, 1.5f, 7f, 1, 0, CropLight.Any, 0.7f, CropShape.Root, 0.11f),
        new("kupo_bush", 1, 15, 0, 3f, 6f, 4, 2.5f, CropLight.Any, 0.8f, CropShape.Bush, 0.08f),
        new("noscean_lettuce", 2, 10, 25, 2f, 5f, 1, 0, CropLight.Any, 1f, CropShape.Leafy, 0.3f),
        new("midland_cabbage", 2, 14, 38, 3f, 6f, 1, 0, CropLight.Any, 1f, CropShape.Leafy, 0.36f),
        new("ruby_tomato", 3, 18, 12, 4f, 5f, 3, 2.5f, CropLight.Day, 1.2f, CropShape.Vine, 0.0f),
        new("krakka_root", 3, 20, 62, 5f, 8f, 1, 0, CropLight.Night, 0.9f, CropShape.Root, 0.92f),
        new("kukuru_bean", 4, 24, 17, 6f, 6f, 3, 3f, CropLight.Any, 1f, CropShape.Vine, 0.12f),
        new("wizard_eggplant", 5, 32, 110, 8f, 6f, 1, 0, CropLight.Night, 1.1f, CropShape.Vine, 0.78f),
        new("pixie_plum", 6, 30, 24, 8f, 7f, 3, 4f, CropLight.Day, 1.1f, CropShape.Bush, 0.85f),
        new("sun_lemon", 7, 40, 30, 10f, 8f, 4, 5f, CropLight.Day, 1f, CropShape.Tree, 0.15f),
        new("mirror_apple", 8, 45, 37, 12f, 9f, 4, 6f, CropLight.Any, 1f, CropShape.Tree, 0.98f),
        new("mandrake", 9, 60, 190, 18f, 10f, 1, 0, CropLight.Night, 1.5f, CropShape.Mandrake, 0.25f),
        new("thavnairian_onion", 10, 80, 250, 24f, 12f, 1, 0, CropLight.Any, 1.3f, CropShape.Bulb, 0.82f),

        new("garlean_garlic", 2, 12, 30, 2.5f, 7f, 1, 0, CropLight.Any, 0.6f, CropShape.Bulb, 0.1f),
        new("honey_strawberry", 3, 22, 14, 4.5f, 5f, 3, 2.5f, CropLight.Day, 1.2f, CropShape.Bush, 0.98f),
        new("frost_turnip", 4, 26, 70, 6f, 8f, 1, 0, CropLight.Night, 0.8f, CropShape.Root, 0.6f),
        new("sylkis_bud", 5, 30, 85, 7f, 6f, 1, 0, CropLight.Any, 1f, CropShape.Leafy, 0.25f),
        new("la_noscean_orange", 6, 42, 27, 9f, 8f, 4, 4.5f, CropLight.Day, 1f, CropShape.Tree, 0.08f),
        new("royal_grape", 7, 48, 33, 10f, 7f, 4, 5f, CropLight.Any, 1.1f, CropShape.Vine, 0.75f),
        new("cieldalaes_pineapple", 8, 55, 150, 14f, 9f, 1, 0, CropLight.Day, 1.2f, CropShape.Bulb, 0.14f),
        new("allagan_melon", 11, 95, 320, 26f, 12f, 1, 0, CropLight.Night, 1.4f, CropShape.Vine, 0.5f),
        new("starlight_cherry", 12, 110, 52, 20f, 10f, 5, 7f, CropLight.Night, 1.2f, CropShape.Tree, 0.95f),

        new("sakura_radish", 2, 14, 36, 2.5f, 6f, 1, 0, CropLight.Any, 0.8f, CropShape.Root, 0.93f) { Season = Pet.Season.Spring },
        new("spring_peas", 4, 24, 16, 5f, 6f, 3, 3f, CropLight.Day, 1f, CropShape.Vine, 0.3f) { Season = Pet.Season.Spring },
        new("sun_corn", 3, 20, 54, 4.5f, 5f, 1, 0, CropLight.Day, 1f, CropShape.Bush, 0.15f) { Season = Pet.Season.Summer },
        new("summer_zucchini", 5, 30, 19, 6f, 5f, 3, 3.5f, CropLight.Day, 1.1f, CropShape.Vine, 0.3f) { Season = Pet.Season.Summer },
        new("harvest_pumpkin", 4, 28, 80, 7f, 7f, 1, 0, CropLight.Any, 1f, CropShape.Bulb, 0.07f) { Season = Pet.Season.Autumn },
        new("chestnut_shroom", 6, 36, 98, 8f, 8f, 1, 0, CropLight.Night, 1f, CropShape.Mandrake, 0.08f) { Season = Pet.Season.Autumn },
        new("snow_cabbage", 3, 18, 48, 4f, 8f, 1, 0, CropLight.Any, 0.7f, CropShape.Leafy, 0.55f) { Season = Pet.Season.Winter },
        new("winter_beet", 5, 30, 88, 7f, 9f, 1, 0, CropLight.Night, 0.8f, CropShape.Root, 0.97f) { Season = Pet.Season.Winter },

        new("moon_berry", 1, 260, 380, 16f, 8f, 1, 0, CropLight.Night, 1.2f, CropShape.Bush, 0.62f) { Rare = true, Buff = SkillEffect.Xp },
        new("star_shroom", 1, 280, 400, 18f, 8f, 1, 0, CropLight.Night, 1.3f, CropShape.Mandrake, 0.13f) { Rare = true, Buff = SkillEffect.Heal },
        new("cloud_melon", 1, 300, 430, 18f, 7f, 1, 0, CropLight.Day, 1.2f, CropShape.Vine, 0.45f) { Rare = true, Buff = SkillEffect.Stamina },
        new("crystal_bloom", 1, 340, 480, 20f, 9f, 1, 0, CropLight.Any, 1.4f, CropShape.Leafy, 0.55f) { Rare = true, Buff = SkillEffect.Rare },
        new("gold_pumpkin", 1, 380, 540, 22f, 9f, 1, 0, CropLight.Day, 1.4f, CropShape.Bulb, 0.11f) { Rare = true, Buff = SkillEffect.Loot },
        new("dragon_pepper", 1, 420, 600, 24f, 10f, 1, 0, CropLight.Day, 1.5f, CropShape.Vine, 0.0f) { Rare = true, Buff = SkillEffect.Win },
    };

    private static readonly CropDef[] Gathered =
    {
        new(HiveCatalog.Honey, 6, 0, 22, 8, 0, 1, 0, CropLight.Any, 0, CropShape.Bush, 0.11f),
    };

    private static readonly Dictionary<string, CropDef> ById = Crops.Concat(Gathered).ToDictionary(c => c.Id);

    private static readonly int[] LevelXp = { 0, 40, 120, 250, 450, 720, 1080, 1550, 2150, 2900, 3800, 4900 };

    public static CompostDef? Compost(string? id) => id switch
    {
        "gdec_compost" => new CompostDef(6, 3),
        "gdec_wormery" => new CompostDef(4, 5),
        "gdec_compost_mog" => new CompostDef(3, 6),
        _ => null,
    };

    public const int MaxPests = 4;

    public static int MaxLevel => LevelXp.Length;

    public static CropDef? Get(string? id) => id != null && ById.TryGetValue(id, out var c) ? c : null;

    public static int LevelFor(int xp)
    {
        var level = 1;
        for (var i = 1; i < LevelXp.Length; i++)
        {
            if (xp >= LevelXp[i])
                level = i + 1;
        }

        return level;
    }

    public static (int From, int To) LevelRange(int level)
        => level >= MaxLevel ? (LevelXp[^1], LevelXp[^1]) : (LevelXp[level - 1], LevelXp[level]);

    public static int PlotsFor(int level) => Math.Min(MaxPlots, 3 + level);

    public static int LevelForPlot(int index) => Math.Max(1, index - 2);

    public static float SellMultiplier(CropQuality q) => q switch
    {
        CropQuality.Silver => 1.25f,
        CropQuality.Gold => 1.6f,
        _ => 1f,
    };

    public static string BasketKey(string crop, CropQuality q) => $"{crop}|{(int)q}";

    public const int OrchardSlots = 6;

    public static int TreesFor(int level) => Math.Min(OrchardSlots, 2 + (level / 3));

    public static int LevelForTree(int index) => index < 2 ? 1 : (index - 1) * 3;

    public static readonly TreeDef[] Trees =
    {
        new("tree_lemon", "sun_lemon", 30, 8, 1, 3, 0.5f),
        new("tree_apple", "mirror_apple", 36, 9, 1, 3, 0.5f),
        new("tree_orange", "la_noscean_orange", 42, 7, 1, 3, 0.5f),
        new("tree_plum", "pixie_plum", 40, 8, 2, 3, 0.5f),
        new("tree_cherry", "starlight_cherry", 54, 9, 1, 3, 0.4f),
        new("tree_cloud", "cloud_melon", 72, 44, 1, 2, 0.25f),
        new("tree_dragon", "dragon_pepper", 72, 54, 1, 2, 0.25f),
        new("tree_moon", "moon_berry", 72, 42, 1, 2, 0.25f),
        new("tree_shroom", "star_shroom", 72, 42, 1, 2, 0.25f),
        new("tree_crystal", "crystal_bloom", 72, 48, 1, 2, 0.25f),
    };

    public static TreeDef? Tree(string? id) => id == null ? null : Array.Find(Trees, x => x.Id == id);

    public static (string Crop, CropQuality Quality) ParseKey(string key)
    {
        var bar = key.IndexOf('|');
        return bar < 0 ? (key, CropQuality.Normal) : (key[..bar], (CropQuality)int.Parse(key[(bar + 1)..]));
    }
}

public sealed class PlotData
{
    public string? Crop { get; set; }

    public float Growth { get; set; }

    public float Water { get; set; }

    public float Health { get; set; } = 100;

    public bool Sick { get; set; }

    public bool Dead { get; set; }

    public bool Fertilized { get; set; }

    public string? Feed { get; set; }

    public int Harvests { get; set; }

    public float RipeHours { get; set; }

    public float DryHours { get; set; }

    public float SickHours { get; set; }

    public bool Rained { get; set; }

    public int Pests { get; set; }

    public float PestHours { get; set; }

    public bool ButlerSaved { get; set; }

    public bool Empty => Crop == null;
}

public sealed partial class GardenData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public List<PlotData> Plots { get; set; } = new();

    public List<OrchardTree> Orchard { get; set; } = new();

    public int OrchardHarvests { get; set; }

    public int OrchardFruits { get; set; }

    public int OrchardSeeds { get; set; }

    public HashSet<string> TreesPlanted { get; set; } = new();

    public int TreeCaught { get; set; }

    public int TreeGolden { get; set; }

    public bool Butler { get; set; }

    public int ButlerWaterings { get; set; }

    public int ButlerWaterAway { get; set; }

    public int ButlerLevel { get; set; }

    public string? ButlerSkin { get; set; }

    public int ButlerCleanings { get; set; }

    public int ButlerHarvests { get; set; }

    public int ButlerAway { get; set; }

    public Dictionary<string, int> Seeds { get; set; } = new() { ["coerthas_carrot"] = 3, ["popoto"] = 2 };

    public Dictionary<string, int> Basket { get; set; } = new();

    public Dictionary<GardenSlot, string> Decor { get; set; } = new() { [GardenSlot.Fence] = "gdec_fence_wood", [GardenSlot.Path] = "gdec_path_dirt" };

    public List<string>? Boosted { get; set; }

    public int Fertilizer { get; set; } = 2;

    public System.Collections.Generic.Dictionary<string, int>? Feeds { get; set; }

    public int Remedy { get; set; } = 1;

    public int Xp { get; set; }

    public double FarmXp { get; set; }

    public HashSet<string> Skills { get; set; } = new();

    public int SkillResets { get; set; }

    public DateTime LastUpdate { get; set; } = DateTime.UtcNow;

    public int Planted { get; set; }

    public int Harvested { get; set; }

    public int HandHarvested { get; set; }

    public int Eaten { get; set; }

    public int Watered { get; set; }

    public int Died { get; set; }

    public int Cured { get; set; }

    public int GoldHarvests { get; set; }

    public long Earned { get; set; }

    public int RainWaterings { get; set; }

    public bool AllPlotsGrowing { get; set; }

    public HashSet<string> CropsHarvested { get; set; } = new();

    public Dictionary<string, FurniturePos> Moved { get; set; } = new();

    public float CompostHours { get; set; }

    public int CompostReady { get; set; }

    public int CompostCollected { get; set; }

    public int Squashed { get; set; }

    public int PestsCleared { get; set; }

    public int PestGames { get; set; }

    public int TreeGames { get; set; }

    public DateTime LastTreeGame { get; set; } = DateTime.MinValue;

    public int HunterCount { get; set; }
}

public enum GardenEventKind
{
    Planted,
    Watered,
    Harvested,
    Died,
    GotSick,
    Cured,
    Fertilized,
    Cleared,
    Ripe,
    LevelUp,
    Rain,
    Sold,
    FarmLevelUp,
    GotPests,
    PestsCleared,
    CompostReady,
    CompostCollected,
    TreeGrown,
    TreeFruit,
    ButlerHarvested,
    ButlerAway,
    ButlerJoined,
    ButlerWatered,
    ButlerCleaned,
    ButlerUpgraded,
    Cooked,
    OrderDone,
    HiveBought,
    HoneyReady,
    HoneyCollected,
}

public readonly record struct GardenEvent(GardenEventKind Kind, int Plot, string? Crop = null, CropQuality Quality = CropQuality.Normal, int Amount = 0);

public enum GardenResult
{
    Ok,
    NoMoogle,
    Asleep,
    Tired,
    Locked,
    Busy,
    Empty,
    NoSeeds,
    NotReady,
    NoItem,
    NotSick,
    NoNuts,
    Nothing,
    Away,
    Cooldown,
}

public sealed partial class GardenSim
{
    private readonly PetSim sim;
    private readonly Random rng;
    private bool wasRaining;

    public GardenSim(PetSim sim, Random? rng = null)
    {
        this.sim = sim;
        this.rng = rng ?? new Random();
    }

    public event Action<GardenEvent>? Event;

    public float DecorBonus(Func<ItemDef, float> pick)
        => Math.Min(PetSim.BonusCap, BonusRules.Sum(PlacedDecor.Where(Boosted.Contains), pick));

    public List<string> Boosted
        => Data.Boosted ??= BonusRules.Active(PlacedDecor).Select(d => d.Id).ToList();

    public bool IsBoosted(string id) => Boosted.Contains(id) && IsPlaced(id);

    public bool ToggleBoost(string id)
    {
        if (Boosted.Remove(id))
        {
            sim.Touch();
            return true;
        }

        if (Catalog.Get(id) is not { HasBonus: true } || !IsPlaced(id))
            return true;
        Boosted.RemoveAll(b => !IsPlaced(b));
        if (Boosted.Count >= BonusRules.MaxItems)
            return false;
        Boosted.Add(id);
        sim.Touch();
        return true;
    }

    public GardenData Data => sim.Profile.Garden;

    public int Level => GardenCatalog.LevelFor(Data.Xp);

    public int OpenPlots => GardenCatalog.PlotsFor(Level);

    public bool Raining { get; private set; }

    public void EnsurePlots()
    {
        while (Data.Plots.Count < GardenCatalog.MaxPlots)
            Data.Plots.Add(new PlotData());
    }

    public void Update(DateTime nowUtc, bool raining, float hour)
    {
        EnsurePlots();
        var elapsed = (nowUtc - Data.LastUpdate).TotalHours;
        Data.LastUpdate = nowUtc;
        if (elapsed <= 0)
            return;

        var offline = elapsed > 0.2;
        elapsed = Math.Min(elapsed, 72);
        MakeCompost((float)elapsed);
        var butlerHours = elapsed;
        var butlerAway = 0;
        var butlerWater = 0;
        GrowOrchard((float)elapsed);
        MakeHoney((float)elapsed);
        Raining = raining && !offline;
        if (Raining)
            Rain(!wasRaining);
        wasRaining = Raining;

        while (elapsed > 0)
        {
            var step = (float)Math.Min(elapsed, 0.25);
            elapsed -= step;
            for (var i = 0; i < OpenPlots; i++)
                Grow(i, Data.Plots[i], step, offline, offline ? -1 : hour);

            if (offline && Data.Butler)
            {
                butlerAway += ButlerHarvestRipe();
                butlerWater += ButlerRescueAll();
                ButlerCleanAll();
            }
        }

        if (offline)
        {
            ButlerTarget = -1;
            ButlerWatering = ButlerCleaning = false;

            if (Data.Butler)
            {
                Data.ButlerAway = butlerAway;
                Data.ButlerWaterAway = butlerWater;
            }

            if (butlerAway > 0 || butlerWater > 0)
                Event?.Invoke(new GardenEvent(GardenEventKind.ButlerAway, -1, Amount: butlerAway));
        }
        else
        {
            ButlerWork(butlerHours);
        }

        var growing = Data.Plots.Take(OpenPlots).All(p => !p.Empty && !p.Dead);
        if (growing && OpenPlots >= 6 && !Data.AllPlotsGrowing)
        {
            Data.AllPlotsGrowing = true;
            sim.Touch();
        }
    }

    private void Rain(bool started)
    {
        var any = false;
        for (var i = 0; i < OpenPlots; i++)
        {
            var p = Data.Plots[i];
            if (p.Empty || p.Dead)
                continue;
            if (p.Water < 0.95f)
                any = true;
            p.Water = 1;
            p.Rained = true;
        }

        if (started && any)
        {
            Data.RainWaterings++;
            Event?.Invoke(new GardenEvent(GardenEventKind.Rain, -1));
            sim.Touch();
        }
    }

    private void Grow(int index, PlotData p, float hours, bool offline, float hour)
    {
        if (p.Empty || p.Dead || GardenCatalog.Get(p.Crop) is not { } crop)
            return;

        var pace = offline ? 0.5f : 1f;
        var harm = Has("g_nophica") ? 0.5f : 1f;
        var wasRipe = IsRipe(p, crop);

        var feed = FertilizerCatalog.On(p);
        p.Water = Math.Max(0, p.Water - (hours * pace / crop.WaterHours * (feed?.Thirst ?? 1) * (Has("g_soil") ? 0.75f : 1f) * (1 - DecorBonus(d => d.WaterSave))));
        var dry = p.Water <= 0;
        if (dry)
        {
            p.DryHours += hours;
            p.Health -= 8 * hours * pace * harm;
        }

        var risk = (0.012f * crop.Fragile) + (dry ? 0.07f : 0) + (p.Health < 60 ? 0.04f : 0) + (p.RipeHours > 24 ? 0.03f : 0);
        if (Has("g_healthy"))
            risk *= 0.6f;
        risk *= (1 - DecorBonus(d => d.SickSave)) * (feed?.Risk ?? 1);
        if (!p.Sick && rng.NextDouble() < risk * hours * pace)
        {
            p.Sick = true;
            Event?.Invoke(new GardenEvent(GardenEventKind.GotSick, index, crop.Id));
        }

        var pestRisk = p.Pests > 0 ? 0.06f : 0.018f * crop.Fragile;
        pestRisk *= (1 - DecorBonus(d => d.PestSave)) * (Has("p_ladybug") ? 0.7f : 1f) * (feed?.Risk ?? 1);
        if (!wasRipe && p.Pests < GardenCatalog.MaxPests && rng.NextDouble() < pestRisk * hours * pace)
        {
            p.Pests++;
            if (p.Pests == 1)
                Event?.Invoke(new GardenEvent(GardenEventKind.GotPests, index, crop.Id));
        }

        var bite = Has("p_calm") ? 0.5f : 1f;
        if (p.Pests > 0)
        {
            p.PestHours += hours;
            p.Health -= 1.5f * p.Pests * hours * pace * harm * bite;
        }

        if (p.Sick)
        {
            p.SickHours += hours;
            p.Health -= 5 * hours * pace * harm;
        }
        else if (!dry)
        {
            p.Health = Math.Min(100, p.Health + ((p.Pests > 0 ? 2 : 4) * hours));
            var pests = 1 - (0.12f * p.Pests * bite);
            if (!wasRipe)
                p.Growth += hours * LightMultiplier(crop, hour) * (feed == null ? 1f : 1 + feed.Speed + (Has("g_compost") ? 0.25f : 0)) * GrowthBonus * (1 + DecorBonus(d => d.GrowBoost)) * pests * (crop.Season == Seasons.Now ? Seasons.InSeasonGrowth : 1f);
        }

        if (IsRipe(p, crop))
        {
            if (!wasRipe)
                Event?.Invoke(new GardenEvent(GardenEventKind.Ripe, index, crop.Id));
            p.RipeHours += hours;
            if (p.RipeHours > 24)
                p.Health -= 3 * hours * pace * harm;
        }

        if (p.Health <= 0)
        {
            p.Health = 0;
            p.Dead = true;
            p.Sick = false;
            p.Pests = 0;
            Data.Died++;
            Event?.Invoke(new GardenEvent(GardenEventKind.Died, index, crop.Id));
            sim.Touch();
        }
    }

    private float LightMultiplier(CropDef crop, float hour)
    {
        if (hour < 0 || crop.Light == CropLight.Any)
            return 1;
        var day = hour is >= 6 and < 18;
        return (crop.Light == CropLight.Day) == day ? 1.3f : Has("g_sunmoon") ? 1f : 0.7f;
    }

    public float GrowthBonus => 1f + (Has("g_roots") ? 0.1f : 0) + (Has("g_nophica") ? 0.25f : 0);

    public static float NeedHours(PlotData p, CropDef crop) => p.Harvests > 0 && crop.RegrowHours > 0 ? crop.RegrowHours : crop.GrowHours;

    public static bool IsRipe(PlotData p, CropDef crop) => !p.Dead && p.Growth >= NeedHours(p, crop);

    public bool IsRipe(int index) => Plot(index) is { } p && GardenCatalog.Get(p.Crop) is { } c && IsRipe(p, c);

    public static int Stage(PlotData p, CropDef crop)
    {
        if (IsRipe(p, crop))
            return 4;
        if (p.Harvests > 0)
            return 3;
        var k = p.Growth / crop.GrowHours;
        return k < 0.15f ? 0 : k < 0.45f ? 1 : k < 0.75f ? 2 : 3;
    }

    public PlotData? Plot(int index) => index >= 0 && index < OpenPlots ? Data.Plots[index] : null;

    public bool Thirsty(PlotData p) => !p.Empty && !p.Dead && p.Water < 0.15f;

    public static bool CanWater(PlotData p) => !p.Empty && !p.Dead && p.Water < 0.9f;

    public const float PlantCost = 3;
    public const float WaterCost = 2;
    public const float HarvestCost = 3;
    public const float CureCost = 2;
    public const float FertilizeCost = 1;
    public const float ClearCost = 2;

    public bool Has(string skill) => Data.Skills.Contains(skill);

    private float Cost(float baseCost, string? cheaper)
    {
        var c = baseCost - (cheaper != null && Has(cheaper) ? 1 : 0);
        if (Has("e_breath"))
            c *= 0.5f;
        return Math.Max(0.5f, c);
    }

    public float PlantEnergy => Cost(PlantCost, "e_hands");
    public float WaterEnergy => Cost(WaterCost, "e_can");
    public float HarvestEnergy => Cost(HarvestCost, "e_light");
    public float CureEnergy => Cost(CureCost, null);
    public float FertilizeEnergy => Cost(FertilizeCost, null);
    public float ClearEnergy => Cost(ClearCost, "e_hands");

    public float MinEnergy => Has("e_breath") ? 1 : 5;

    public int FarmLevel => GardenSkills.LevelFor(Data.FarmXp);

    private void FarmXp(double xp)
    {
        var before = FarmLevel;
        Data.FarmXp += xp * (Has("e_learn") ? 1.25 : 1);
        if (FarmLevel > before)
            Event?.Invoke(new GardenEvent(GardenEventKind.FarmLevelUp, -1, Amount: FarmLevel));
    }

    public SkillResult Learn(string id)
    {
        var r = GardenSkills.Check(Data, id);
        if (r != SkillResult.Ok)
            return r;
        Data.Skills.Add(id);
        if (GardenSkills.Get(id) is { Capstone: true })
            sim.Profile.Flags.Add("skill_capstone");
        sim.Touch();
        return SkillResult.Ok;
    }

    public SkillResult ResetSkills()
    {
        if (Data.Skills.Count == 0)
            return SkillResult.Nothing;
        if (sim.Profile.Nuts < GardenSkills.ResetPrice)
            return SkillResult.NoNuts;
        sim.Profile.Nuts -= GardenSkills.ResetPrice;
        Data.Skills.Clear();
        Data.SkillResets++;
        sim.Touch();
        return SkillResult.Ok;
    }

    public GardenResult CanWork(float cost = 0)
    {
        var pet = sim.Pet;
        if (!pet.Created || pet.Stage == Pet.Stage.Egg)
            return GardenResult.NoMoogle;
        if (sim.Away)
            return GardenResult.Away;
        if (pet.Sleeping)
            return GardenResult.Asleep;
        if (pet.Energy < Math.Max(MinEnergy, cost))
            return GardenResult.Tired;
        return GardenResult.Ok;
    }

    private void Work(float energy, double xp)
    {
        var happy = Has("e_happy");
        if (happy && rng.NextDouble() < 0.2)
            energy = 0;
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + (happy ? 1.4f : 0.4f));
        sim.Pet.GardenWork++;
        FarmXp(xp);
        sim.Touch();
    }

    public GardenResult Plant(int index, string cropId)
    {
        if (CanWork(PlantEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p)
            return GardenResult.Locked;
        if (!p.Empty)
            return GardenResult.Busy;
        if (GardenCatalog.Get(cropId) is not { } crop || !Data.Seeds.TryGetValue(cropId, out var n) || n <= 0)
            return GardenResult.NoSeeds;

        Data.Seeds[cropId] = n - 1;
        if (n - 1 <= 0)
            Data.Seeds.Remove(cropId);
        p.Crop = crop.Id;
        p.Growth = 0;
        p.Water = Raining ? 1 : 0.35f;
        p.Health = 100;
        p.Sick = p.Dead = p.Fertilized = p.Rained = p.ButlerSaved = false;
        p.Feed = null;
        if (Has("g_compost") && rng.NextDouble() < 0.25)
            p.Fertilized = true;
        p.Harvests = 0;
        p.Pests = 0;
        p.RipeHours = p.DryHours = p.SickHours = p.PestHours = 0;
        Data.Planted++;
        Work(PlantEnergy, GardenSkills.XpPlant);
        Event?.Invoke(new GardenEvent(GardenEventKind.Planted, index, crop.Id));
        return GardenResult.Ok;
    }

    public GardenResult Water(int index)
    {
        if (CanWork(WaterEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty || p.Dead)
            return GardenResult.Nothing;
        if (!CanWater(p))
            return GardenResult.Nothing;
        p.Water = 1;
        Data.Watered++;
        Work(WaterEnergy, GardenSkills.XpWater);
        Event?.Invoke(new GardenEvent(GardenEventKind.Watered, index, p.Crop));
        return GardenResult.Ok;
    }

    public int WaterAll()
    {
        var count = 0;
        for (var i = 0; i < OpenPlots; i++)
        {
            if (CanWater(Data.Plots[i]) && Water(i) == GardenResult.Ok)
                count++;
        }

        return count;
    }

    public GardenResult Harvest(int index) => Harvest(index, false);

    private GardenResult Harvest(int index, bool butler, bool quiet = false)
    {
        if (!butler && CanWork(HarvestEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || GardenCatalog.Get(p.Crop) is not { } crop || p.Dead)
            return GardenResult.Nothing;
        if (!IsRipe(p, crop))
            return GardenResult.NotReady;

        var quality = QualityOf(p, crop, (Has("m_eye") ? 0.1f : 0) + DecorBonus(d => d.QualityBoost), Has("p_guardian"));
        if (p.ButlerSaved)
            quality = ButlerHas(3) && quality >= CropQuality.Silver ? CropQuality.Silver : CropQuality.Normal;
        var amount = crop.Regrow > 1 && crop.Shape is CropShape.Vine or CropShape.Bush or CropShape.Tree ? 2 + rng.Next(2) : 1;
        if (Has("m_abundant") && rng.NextDouble() < 0.3)
            amount++;
        if (rng.NextDouble() < DecorBonus(d => d.YieldBoost) * 4)
            amount++;
        if (FertilizerCatalog.On(p) is { Bounty: > 0 } rich && rng.NextDouble() < rich.Bounty)
            amount++;
        if (crop.GivesNuts)
        {
            sim.Profile.Pantry["kupo_nut"] = sim.PantryCount("kupo_nut") + amount + 1;
        }
        else
        {
            var key = GardenCatalog.BasketKey(crop.Id, quality);
            Data.Basket[key] = (Data.Basket.TryGetValue(key, out var have) ? have : 0) + amount;
        }

        var before = Level;
        Data.Xp += Math.Max(2, (crop.SellPrice + crop.SeedPrice) / 3) + (quality == CropQuality.Gold ? 5 : 0);
        Data.Harvested++;
        if (crop.Season is { } season && season == Seasons.Now)
        {
            Data.SeasonsHarvested ??= new();
            Data.SeasonsHarvested.Add(season.ToString());
        }
        if (!butler)
            Data.HandHarvested++;
        Data.CropsHarvested.Add(crop.Id);
        if (quality == CropQuality.Gold)
            Data.GoldHarvests++;

        p.Harvests++;
        if (p.Harvests >= crop.Regrow)
        {
            p.Crop = null;
            p.Pests = 0;
            p.Water = Math.Min(p.Water, 0.5f);
        }
        else
        {
            p.Growth = 0;
            p.RipeHours = 0;
            p.DryHours = p.SickHours = p.PestHours = 0;
            p.Fertilized = p.ButlerSaved = false;
            p.Feed = null;
        }

        if (butler)
        {
            Data.ButlerHarvests++;
            FarmXp(GardenSkills.XpHarvest);
            sim.Touch();
        }
        else
        {
            Work(HarvestEnergy, GardenSkills.XpHarvest);
        }

        if (!quiet)
            Event?.Invoke(new GardenEvent(butler ? GardenEventKind.ButlerHarvested : GardenEventKind.Harvested, index, crop.Id, quality, amount));
        if (Level > before)
            Event?.Invoke(new GardenEvent(GardenEventKind.LevelUp, -1, Amount: Level));
        return GardenResult.Ok;
    }

    public const int ButlerPrice = 3000;

    public const float ButlerWalkSeconds = 3.5f;

    public float ButlerWalkTime => ButlerHas(1) ? 2.2f : ButlerWalkSeconds;

    public static readonly (string Id, int Nuts, Rarity Rarity, int Treasures)[] ButlerUpgrades =
    {
        ("shoes", 1200, Rarity.Common, 4),
        ("lens", 2000, Rarity.Rare, 3),
        ("can", 3000, Rarity.Epic, 2),
    };

    public bool ButlerHas(int level) => Data.Butler && Data.ButlerLevel >= level;

    public (string Id, int Nuts, Rarity Rarity, int Treasures)? NextButlerUpgrade =>
        Data.Butler && Data.ButlerLevel < ButlerUpgrades.Length ? ButlerUpgrades[Data.ButlerLevel] : null;

    public int TreasuresFor(Rarity rarity) => sim.Adventure.Data.Treasures
        .Where(kv => AdventureCatalog.Treasure(kv.Key) is { } d && d.Rarity >= rarity)
        .Sum(kv => kv.Value);

    public bool CanUpgradeButler => NextButlerUpgrade is { } up && sim.Profile.Nuts >= up.Nuts && TreasuresFor(up.Rarity) >= up.Treasures;

    public GardenResult UpgradeButler()
    {
        if (NextButlerUpgrade is not { } up)
            return GardenResult.Nothing;
        if (sim.Profile.Nuts < up.Nuts)
            return GardenResult.NoNuts;
        if (TreasuresFor(up.Rarity) < up.Treasures)
            return GardenResult.NoItem;

        var bag = sim.Adventure.Data.Treasures;
        var pick = bag.Where(kv => kv.Value > 0 && AdventureCatalog.Treasure(kv.Key) is { } d && d.Rarity >= up.Rarity)
            .OrderBy(kv => AdventureCatalog.Treasure(kv.Key)!.Price).Select(kv => kv.Key).ToList();
        var left = up.Treasures;
        foreach (var id in pick)
        {
            var take = Math.Min(left, bag[id]);
            bag[id] -= take;
            if (bag[id] <= 0)
                bag.Remove(id);
            left -= take;
            if (left == 0)
                break;
        }

        sim.Profile.Nuts -= up.Nuts;
        Data.ButlerLevel++;
        sim.Touch();
        Event?.Invoke(new GardenEvent(GardenEventKind.ButlerUpgraded, -1, up.Id, Amount: Data.ButlerLevel));
        return GardenResult.Ok;
    }

    public const float ButlerPestHours = 1f;

    public bool ButlerMustClean(int index) => ButlerHas(2) && Plot(index) is { Pests: > 0 } p && !p.Empty && !p.Dead && p.PestHours >= ButlerPestHours;

    private void ButlerClean(int index, bool quiet)
    {
        if (!ButlerMustClean(index) || Plot(index) is not { } p)
            return;
        p.Pests = 0;
        p.PestHours *= 0.5f;
        Data.ButlerCleanings++;
        sim.Touch();
        if (!quiet)
            Event?.Invoke(new GardenEvent(GardenEventKind.ButlerCleaned, index, p.Crop));
    }

    private void ButlerCleanAll()
    {
        for (var i = 0; i < OpenPlots; i++)
            ButlerClean(i, true);
    }

    public int ButlerTarget { get; private set; } = -1;

    public float ButlerWalkLeft { get; private set; }

    public bool ButlerWatering { get; private set; }

    public bool ButlerCleaning { get; private set; }

    public const float ButlerRescueHealth = 50;

    public const float ButlerRescueWater = 0.5f;

    public float ButlerRescueAt => ButlerHas(3) ? 70 : ButlerRescueHealth;

    public float ButlerRescueAmount => ButlerHas(3) ? 1f : ButlerRescueWater;

    public bool ButlerMustWater(int index) => Data.Butler && Plot(index) is { } p && !p.Empty && !p.Dead && p.Water <= 0 && p.Health < ButlerRescueAt;

    private float butlerRest;

    public bool CanRecruitButler => !Data.Butler
        && AdventureCatalog.PaissaParts.All(p => sim.Adventure.Data.PaissaParts.Contains(p.Id))
        && sim.Profile.Nuts >= ButlerPrice;

    public bool DressButler(string id)
    {
        if (id != "paissa_none" && (Catalog.Get(id) is not { Kind: ItemKind.PaissaSkin } || !sim.Has(id)))
            return false;
        Data.ButlerSkin = id == "paissa_none" ? null : id;
        sim.Touch();
        return true;
    }

    public GardenResult RecruitButler()
    {
        if (Data.Butler)
            return GardenResult.Nothing;
        if (!AdventureCatalog.PaissaParts.All(p => sim.Adventure.Data.PaissaParts.Contains(p.Id)))
            return GardenResult.NoItem;
        if (sim.Profile.Nuts < ButlerPrice)
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= ButlerPrice;
        foreach (var (id, _, _) in AdventureCatalog.PaissaParts)
            sim.Adventure.Data.PaissaParts.Remove(id);
        Data.Butler = true;
        sim.Touch();
        Event?.Invoke(new GardenEvent(GardenEventKind.ButlerJoined, -1));
        return GardenResult.Ok;
    }

    public bool GiveButler()
    {
        if (Data.Butler)
            return false;
        foreach (var (id, _, _) in AdventureCatalog.PaissaParts)
            sim.Adventure.Data.PaissaParts.Remove(id);
        Data.Butler = true;
        sim.Touch();
        Event?.Invoke(new GardenEvent(GardenEventKind.ButlerJoined, -1));
        return true;
    }

    internal void ResetButlerWalk()
    {
        ButlerTarget = -1;
        ButlerWalkLeft = 0;
        ButlerWatering = ButlerCleaning = false;
        butlerRest = 0;
    }

    public bool TakeButler()
    {
        var parts = sim.Adventure.Data.PaissaParts;
        if (!Data.Butler && parts.Count == 0)
            return false;
        parts.Clear();
        Data.Butler = false;
        Data.ButlerHarvests = 0;
        Data.ButlerAway = 0;
        Data.ButlerWaterings = 0;
        Data.ButlerWaterAway = 0;
        Data.ButlerLevel = 0;
        Data.ButlerCleanings = 0;
        ResetButlerWalk();
        sim.Touch();
        return true;
    }

    private int ButlerHarvestRipe()
    {
        var n = 0;
        for (var i = 0; i < OpenPlots; i++)
        {
            if (IsRipe(i) && Harvest(i, true, quiet: true) == GardenResult.Ok)
                n++;
        }

        return n;
    }

    private void ButlerRescue(int index, bool quiet)
    {
        if (!ButlerMustWater(index) || Plot(index) is not { } p)
            return;
        p.Water = ButlerRescueAmount;
        p.ButlerSaved = true;
        Data.ButlerWaterings++;
        sim.Touch();
        if (!quiet)
            Event?.Invoke(new GardenEvent(GardenEventKind.ButlerWatered, index, p.Crop));
    }

    private int ButlerRescueAll()
    {
        var n = 0;
        for (var i = 0; i < OpenPlots; i++)
        {
            if (!ButlerMustWater(i))
                continue;
            ButlerRescue(i, true);
            n++;
        }

        return n;
    }

    private void ButlerWork(double hours)
    {
        if (!Data.Butler)
            return;

        var seconds = (float)(hours * 3600);
        if (ButlerTarget >= 0)
        {
            if (ButlerWatering ? !ButlerMustWater(ButlerTarget) : ButlerCleaning ? !ButlerMustClean(ButlerTarget) : !IsRipe(ButlerTarget))
            {
                ButlerTarget = -1;
                ButlerWatering = ButlerCleaning = false;
                return;
            }

            ButlerWalkLeft -= seconds;
            if (ButlerWalkLeft <= 0)
            {
                if (ButlerWatering)
                    ButlerRescue(ButlerTarget, false);
                else if (ButlerCleaning)
                    ButlerClean(ButlerTarget, false);
                else
                    Harvest(ButlerTarget, true);
                ButlerTarget = -1;
                ButlerWatering = ButlerCleaning = false;
                butlerRest = ButlerHas(1) ? 0.8f : 1.5f;
            }

            return;
        }

        if (butlerRest > 0)
        {
            butlerRest -= seconds;
            return;
        }

        for (var i = 0; i < OpenPlots; i++)
        {
            if (ButlerMustWater(i))
            {
                GoTo(i, water: true, clean: false);
                return;
            }
        }

        for (var i = 0; i < OpenPlots; i++)
        {
            if (ButlerMustClean(i))
            {
                GoTo(i, water: false, clean: true);
                return;
            }
        }

        for (var i = 0; i < OpenPlots; i++)
        {
            if (IsRipe(i))
            {
                GoTo(i, water: false, clean: false);
                break;
            }
        }

        void GoTo(int i, bool water, bool clean)
        {
            ButlerTarget = i;
            ButlerWatering = water;
            ButlerCleaning = clean;
            ButlerWalkLeft = ButlerWalkTime;
        }
    }

    public int HarvestAll()
    {
        var count = 0;
        for (var i = 0; i < OpenPlots; i++)
        {
            if (IsRipe(i) && Harvest(i) == GardenResult.Ok)
                count++;
        }

        return count;
    }

    private static CropQuality QualityOf(PlotData p, CropDef crop, float bonus, bool pestsHarmless)
    {
        var need = Math.Max(1, NeedHours(p, crop));
        var pests = pestsHarmless ? 0 : p.PestHours / need * 0.5f;
        var score = (p.Health / 100f) - (p.DryHours / need * 0.6f) - (p.SickHours / need * 0.8f) - pests + (FertilizerCatalog.On(p)?.Quality ?? 0) + (p.Rained ? 0.05f : 0) + bonus;
        return score >= 1.15f ? CropQuality.Gold : score >= 0.95f ? CropQuality.Silver : CropQuality.Normal;
    }

    public GardenResult Cure(int index)
    {
        if (CanWork(CureEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty || p.Dead)
            return GardenResult.Nothing;
        if (!p.Sick)
            return GardenResult.NotSick;
        if (Data.Remedy <= 0)
            return GardenResult.NoItem;
        Data.Remedy--;
        p.Sick = false;
        p.Health = Math.Min(100, p.Health + 25);
        Data.Cured++;
        Work(CureEnergy, GardenSkills.XpCure);
        Event?.Invoke(new GardenEvent(GardenEventKind.Cured, index, p.Crop));
        return GardenResult.Ok;
    }

    public GardenResult Fertilize(int index, FertilizerDef? with = null)
    {
        with ??= FertilizerCatalog.Basic;
        if (CanWork(FertilizeEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty || p.Dead || p.Fertilized || (GardenCatalog.Get(p.Crop) is { } c && IsRipe(p, c)))
            return GardenResult.Nothing;
        if (FertilizerCount(with) <= 0)
            return GardenResult.NoItem;
        AddFertilizer(with, -1);
        p.Fertilized = true;
        p.Feed = with == FertilizerCatalog.Basic ? null : with.Id;
        Work(FertilizeEnergy, GardenSkills.XpFertilize);
        Event?.Invoke(new GardenEvent(GardenEventKind.Fertilized, index, p.Crop));
        return GardenResult.Ok;
    }

    public GardenResult Clear(int index)
    {
        if (CanWork(ClearEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty)
            return GardenResult.Nothing;
        p.Crop = null;
        p.Dead = p.Sick = false;
        p.Pests = 0;
        p.PestHours = 0;
        p.Health = 100;
        Work(ClearEnergy, GardenSkills.XpClear);
        Event?.Invoke(new GardenEvent(GardenEventKind.Cleared, index));
        return GardenResult.Ok;
    }

    public GardenResult BuySeeds(string cropId, int units)
    {
        if (GardenCatalog.Get(cropId) is not { } crop || crop.Rare)
            return GardenResult.NoSeeds;
        if (crop.Level > Level)
            return GardenResult.Locked;
        if (!Seasons.InSeason(crop))
            return GardenResult.Locked;
        var cost = SeedPrice(crop) * units;
        if (sim.Profile.Nuts < cost)
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= cost;
        Data.Seeds[cropId] = (Data.Seeds.TryGetValue(cropId, out var n) ? n : 0) + units;
        sim.Profile.Flags.Add("bought");
        sim.Touch();
        return GardenResult.Ok;
    }

    public GardenResult BuyRemedy(int units)
    {
        var cost = GardenCatalog.RemedyPrice * units;
        if (sim.Profile.Nuts < cost)
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= cost;
        Data.Remedy += units;
        sim.Touch();
        return GardenResult.Ok;
    }

    public static int PriceOf(string key)
    {
        var (crop, q) = GardenCatalog.ParseKey(key);
        return GardenCatalog.Get(crop) is { } c ? (int)MathF.Round(c.SellPrice * GardenCatalog.SellMultiplier(q)) : 0;
    }

    public int BasketValue => Data.Basket.Sum(kv => Price(kv.Key) * kv.Value);

    public int BasketCount(string key) => Data.Basket.TryGetValue(key, out var n) ? n : 0;

    internal bool TakeFromBasket(string key)
    {
        if (!Data.Basket.TryGetValue(key, out var have) || have <= 0)
            return false;
        if (have <= 1)
            Data.Basket.Remove(key);
        else
            Data.Basket[key] = have - 1;
        Data.Eaten++;
        return true;
    }

    public int Price(string key)
    {
        var (crop, q) = GardenCatalog.ParseKey(key);
        if (GardenCatalog.Get(crop) is not { } c)
            return 0;
        var quality = Has("m_king") ? q switch { CropQuality.Gold => 1.8f, CropQuality.Silver => 1.5f, _ => 1f } : GardenCatalog.SellMultiplier(q);
        var bonus = 1f + (Has("m_haggle") ? 0.1f : 0) + (Has("m_brand") ? 0.15f : 0) + DecorBonus(d => d.SellBoost);
        return (int)MathF.Round(c.SellPrice * quality * bonus);
    }

    public int SeedPrice(CropDef crop) => Has("m_seeds") ? Math.Max(1, (int)MathF.Round(crop.SeedPrice * 0.8f)) : crop.SeedPrice;

    public int Sell(string key, int units)
    {
        if (!Data.Basket.TryGetValue(key, out var have) || have <= 0)
            return 0;
        units = Math.Min(units, have);
        var nuts = Price(key) * units;
        if (have - units <= 0)
            Data.Basket.Remove(key);
        else
            Data.Basket[key] = have - units;
        Data.Earned += nuts;
        sim.AddNuts(nuts, quiet: true);
        Event?.Invoke(new GardenEvent(GardenEventKind.Sold, -1, Amount: nuts));
        sim.Touch();
        return nuts;
    }

    public int SellAll() => Data.Basket.Keys.ToList().Sum(k => Sell(k, int.MaxValue));

    public bool ToggleDecor(string id)
    {
        if (Catalog.Get(id) is not { Kind: ItemKind.GardenDecor } item || !sim.Has(id))
            return true;
        var extra = Data.Extra ??= new();
        if (extra.Remove(id))
        {
            Boosted.Remove(id);
            sim.Touch();
            return true;
        }

        if (Data.Decor.TryGetValue(item.GardenSlot, out var cur) && cur == id)
        {
            Data.Decor.Remove(item.GardenSlot);
            Boosted.Remove(id);
            sim.Touch();
            return true;
        }

        if (cur != null && Stackable(item.GardenSlot))
        {
            if (extra.Count >= MaxExtra)
                return false;
            extra.Add(id);
            if (!Data.Moved.ContainsKey(id))
                DropExtra(id);
        }
        else
        {
            if (cur != null)
                Boosted.Remove(cur);
            Data.Decor[item.GardenSlot] = id;
        }

        if (item.HasBonus && Boosted.Count < BonusRules.MaxItems && !Boosted.Contains(id))
            Boosted.Add(id);
        sim.Touch();
        return true;
    }

    public CompostDef? CompostBin
    {
        get
        {
            if (!Data.Decor.TryGetValue(GardenSlot.Compost, out var id) || GardenCatalog.Compost(id) is not { } c)
                return null;
            return Has("p_worms") ? new CompostDef(c.Hours / 1.3f, c.Cap + 2) : c;
        }
    }

    private void MakeCompost(float hours)
    {
        if (CompostBin is not { } bin)
            return;
        if (Data.CompostReady >= bin.Cap)
        {
            Data.CompostHours = 0;
            return;
        }

        Data.CompostHours += hours;
        var before = Data.CompostReady;
        while (Data.CompostHours >= bin.Hours && Data.CompostReady < bin.Cap)
        {
            Data.CompostHours -= bin.Hours;
            Data.CompostReady++;
        }

        if (Data.CompostReady > before)
        {
            Event?.Invoke(new GardenEvent(GardenEventKind.CompostReady, -1, Amount: Data.CompostReady));
            sim.Touch();
        }
    }

    public float CompostLeft => CompostBin is { } bin && Data.CompostReady < bin.Cap ? Math.Max(0, bin.Hours - Data.CompostHours) : 0;

    public int CollectCompost()
    {
        var n = Data.CompostReady;
        if (n <= 0)
            return 0;
        Data.CompostReady = 0;
        Data.Fertilizer += n;
        Data.CompostCollected += n;
        FarmXp(n * 0.5);
        Event?.Invoke(new GardenEvent(GardenEventKind.CompostCollected, -1, Amount: n));
        sim.Touch();
        return n;
    }

    public List<OrchardTree> Orchard
    {
        get
        {
            while (Data.Orchard.Count < GardenCatalog.OrchardSlots)
                Data.Orchard.Add(new OrchardTree());
            return Data.Orchard;
        }
    }

    public bool TreeGrown(int slot) => Orchard[slot] is { Tree: { } id } o && GardenCatalog.Tree(id) is { } def && o.Grown >= def.GrowHours;

    public float TreeProgress(int slot) => Orchard[slot] is { Tree: { } id } o && GardenCatalog.Tree(id) is { } def ? Math.Clamp(o.Grown / def.GrowHours, 0, 1) : 0;

    public float TreeLeft(int slot)
    {
        if (Orchard[slot] is not { Tree: { } id } o || GardenCatalog.Tree(id) is not { } def)
            return 0;
        if (o.Grown < def.GrowHours)
            return def.GrowHours - o.Grown;
        return o.Ready >= def.Cap ? 0 : Math.Max(0, def.FruitHours - o.FruitHours);
    }

    public bool HasTree(string id) => sim.Has(id);

    public bool TreeInUse(string id) => Orchard.Any(o => o.Tree == id);

    public bool PlantTree(int slot, string id)
    {
        if (slot < 0 || slot >= OpenTrees || GardenCatalog.Tree(id) == null || !HasTree(id) || TreeInUse(id))
            return false;
        var o = Orchard[slot];
        if (o.Tree != null)
            return false;
        o.Tree = id;
        o.Grown = 0;
        o.FruitHours = 0;
        o.Ready = 0;
        o.Harvests = 0;
        Data.TreesPlanted.Add(id);
        FarmXp(3);
        Event?.Invoke(new GardenEvent(GardenEventKind.Planted, -1, id));
        sim.Touch();
        return true;
    }

    public bool UprootTree(int slot)
    {
        if (slot < 0 || slot >= GardenCatalog.OrchardSlots || Orchard[slot].Tree == null)
            return false;
        Orchard[slot] = new OrchardTree();
        Data.Moved.Remove("orchard" + slot);
        sim.Touch();
        return true;
    }

    private void GrowOrchard(float hours)
    {
        for (var i = 0; i < Orchard.Count; i++)
        {
            var o = Orchard[i];
            if (GardenCatalog.Tree(o.Tree) is not { } def)
                continue;
            var left = hours;
            if (o.Grown < def.GrowHours)
            {
                var add = Math.Min(left, def.GrowHours - o.Grown);
                o.Grown += add;
                left -= add;
                if (o.Grown >= def.GrowHours)
                {
                    Event?.Invoke(new GardenEvent(GardenEventKind.TreeGrown, i, def.Fruit));
                    sim.Touch();
                }
            }

            if (o.Grown < def.GrowHours || left <= 0)
                continue;
            if (o.Ready >= def.Cap)
            {
                o.FruitHours = 0;
                continue;
            }

            o.FruitHours += left;
            var before = o.Ready;
            while (o.FruitHours >= def.FruitHours && o.Ready < def.Cap)
            {
                o.FruitHours -= def.FruitHours;
                o.Ready++;
            }

            if (o.Ready > before)
            {
                Event?.Invoke(new GardenEvent(GardenEventKind.TreeFruit, i, def.Fruit, Amount: o.Ready));
                sim.Touch();
            }
        }
    }

    public (List<(string Crop, CropQuality Quality, int Amount)> Fruit, int Seeds) CollectTree(int slot)
    {
        var got = new List<(string, CropQuality, int)>();
        if (slot < 0 || slot >= Orchard.Count || Orchard[slot] is not { Ready: > 0 } o || GardenCatalog.Tree(o.Tree) is not { } def || GardenCatalog.Get(def.Fruit) is not { } crop)
            return (got, 0);

        var seeds = 0;
        var boost = DecorBonus(d => d.QualityBoost);
        for (var i = 0; i < o.Ready; i++)
        {
            var roll = rng.NextDouble();
            var q = roll < 0.05 + boost ? CropQuality.Gold : roll < 0.2 + (boost * 2) ? CropQuality.Silver : CropQuality.Normal;
            var amount = def.Fruits + (rng.NextDouble() < DecorBonus(d => d.YieldBoost) * 4 ? 1 : 0);
            var key = GardenCatalog.BasketKey(crop.Id, q);
            Data.Basket[key] = (Data.Basket.TryGetValue(key, out var have) ? have : 0) + amount;
            got.Add((crop.Id, q, amount));
            Data.OrchardFruits += amount;
            Data.Xp += Math.Max(2, crop.SellPrice / 10);
            Data.CropsHarvested.Add(crop.Id);
            if (q == CropQuality.Gold)
                Data.GoldHarvests++;
            if (rng.NextDouble() < def.SeedChance)
                seeds++;
        }

        if (seeds > 0)
        {
            Data.Seeds[crop.Id] = (Data.Seeds.TryGetValue(crop.Id, out var s) ? s : 0) + seeds;
            Data.OrchardSeeds += seeds;
        }

        FarmXp(o.Ready);
        Data.OrchardHarvests++;
        o.Harvests++;
        o.Ready = 0;
        Event?.Invoke(new GardenEvent(GardenEventKind.Harvested, -1, crop.Id, got[^1].Item2, got.Sum(g => g.Item3)));
        sim.Touch();
        return (got, seeds);
    }

    public const float PestGameCost = 4;
    public const float TreeGameCost = 3;

    public const double TreeCooldownHours = 3;

    public int PestPlots => Data.Plots.Take(OpenPlots).Count(p => p.Pests > 0 && !p.Dead && !p.Empty);

    public float PestGameSeconds => Has("p_hammer") ? 35 : 30;

    public GardenResult StartPestGame()
    {
        if (CanWork(PestGameCost) is var can && can != GardenResult.Ok)
            return can;
        if (PestPlots == 0)
            return GardenResult.Nothing;
        Work(PestGameCost, 0);
        Data.PestGames++;
        return GardenResult.Ok;
    }

    public int FinishPestGame(IReadOnlyCollection<int> cleaned, int squashed, int friendsHit)
    {
        var plots = Has("p_guardian") ? Enumerable.Range(0, OpenPlots).ToList() : cleaned.ToList();
        var count = 0;
        foreach (var i in plots)
        {
            if (Plot(i) is not { Pests: > 0 } p)
                continue;
            p.Pests = 0;
            p.PestHours *= 0.5f;
            count++;
            Event?.Invoke(new GardenEvent(GardenEventKind.PestsCleared, i, p.Crop));
        }

        Data.Squashed += squashed;
        Data.PestsCleared += count;
        var before = Level;
        Data.Xp += count * 3;
        FarmXp((squashed * 1.5) + (count * 4));
        var fert = 0;
        if (Has("p_hunter"))
        {
            Data.HunterCount += squashed;
            fert = Data.HunterCount / 8;
            Data.HunterCount %= 8;
            Data.Fertilizer += fert;
        }

        if (friendsHit > 0)
            sim.Pet.Happiness = Math.Max(0, sim.Pet.Happiness - (friendsHit * 2));
        else
            sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(3));
        if (Level > before)
            Event?.Invoke(new GardenEvent(GardenEventKind.LevelUp, -1, Amount: Level));
        sim.Touch();
        return fert;
    }

    public TimeSpan TreeWait(DateTime nowUtc)
    {
        var left = Data.LastTreeGame.AddHours(TreeCooldownHours) - nowUtc;
        return left > TimeSpan.Zero && left.TotalHours <= TreeCooldownHours ? left : TimeSpan.Zero;
    }

    public GardenResult StartTreeGame(DateTime nowUtc)
    {
        if (CanWork(TreeGameCost) is var can && can != GardenResult.Ok)
            return can;
        if (TreeWait(nowUtc) > TimeSpan.Zero)
            return GardenResult.Cooldown;
        Data.LastTreeGame = nowUtc;
        Data.TreeGames++;
        Work(TreeGameCost, 0);
        return GardenResult.Ok;
    }

    public List<(string Crop, CropQuality Quality)> FinishTreeGame(int fruits, int golden, IReadOnlyList<string>? picked = null)
    {
        Data.TreeCaught += fruits;
        Data.TreeGolden += golden;
        var got = new List<(string, CropQuality)>();
        var pool = (picked is { Count: > 0 } ? picked : GardenCatalog.ShakeFruits).Select(GardenCatalog.Get).OfType<CropDef>().ToList();
        if (pool.Count == 0)
            return got;
        var units = Math.Min(3, (fruits / 4) + (Has("p_hunter") && fruits > 0 ? 1 : 0));
        for (var i = 0; i < units + Math.Min(1, golden); i++)
        {
            var crop = pool[rng.Next(pool.Count)];
            var q = i >= units ? CropQuality.Gold : rng.NextDouble() < 0.25 ? CropQuality.Silver : CropQuality.Normal;
            var key = GardenCatalog.BasketKey(crop.Id, q);
            Data.Basket[key] = (Data.Basket.TryGetValue(key, out var have) ? have : 0) + 1;
            got.Add((crop.Id, q));
        }

        FarmXp(fruits + (golden * 3));
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(4));
        sim.Touch();
        return got;
    }

    public static bool Movable(GardenSlot slot) => slot is GardenSlot.Scarecrow or GardenSlot.Left or GardenSlot.Right or GardenSlot.Corner or GardenSlot.Pots or GardenSlot.Compost or GardenSlot.Orchard;

    public void Move(string id, float x, float y)
    {
        Data.Moved[id] = new FurniturePos { X = Math.Clamp(x, -0.97f, 1.97f), Y = Math.Clamp(y, 0.5f, 0.99f) };
    }

    public bool ResetPlace(string id)
    {
        if (!Data.Moved.Remove(id))
            return false;
        if (Data.Extra?.Contains(id) == true)
            DropExtra(id);
        sim.Touch();
        return true;
    }
}
