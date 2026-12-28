using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum BugShape
{
    Butterfly,
    Moth,
    Beetle,
    Stag,
    Ladybug,
    Dragonfly,
    Hopper,
    Mantis,
    Firefly,
    Snail,
    Caterpillar,
    Bee,
    Spider,
    Stick,
    Ant,
    Cicada,
}

public enum BugMood
{
    Flutter,

    Dart,

    Hop,

    Crawl,

    Blink,

    Spiral,
}

public sealed record BugDef(
    string Id,
    string Zone,
    FishRarity Rarity,
    BugShape Shape,
    BugMood Mood,
    float MinCm,
    float MaxCm,
    float MaxG,
    uint Body,
    uint Light,
    uint Mark)
{
    public int Style { get; init; }

    public FishPattern Pattern { get; init; }

    public FishExtra Extra { get; init; }

    public FishTime Time { get; init; }

    public FishSky Sky { get; init; }

    public Season? Season { get; init; }

    public string NameKey => "bug." + Id;

    public int Price => Rarity switch { FishRarity.Common => 9, FishRarity.Uncommon => 18, FishRarity.Rare => 40, _ => 85 };

    public bool Ground => Mood is BugMood.Hop or BugMood.Crawl;
}

public sealed record WoodZoneDef(string Id, uint Accent)
{
    public string NameKey => "woods.zone." + Id;
}

public static partial class WoodsCatalog
{
    public const int OpenPerDay = LakeCatalog.OpenPerDay;

    public const float CatchEnergy = LakeCatalog.CatchEnergy;

    public const float MissEnergy = LakeCatalog.MissEnergy;

    public const float MinEnergy = LakeCatalog.MinEnergy;

    public static readonly WoodZoneDef[] Zones =
    {
        new("oaks", 0x8CC25E),
        new("mushrooms", 0xE07A6A),
        new("bamboo", 0xA8CC6A),
        new("cherry", 0xF6A4C4),
        new("autumn", 0xE8923C),
        new("jungle", 0x3CB878),
        new("pines", 0xBFDFF6),
        new("fireflies", 0xE8E070),
        new("swamp", 0x86A878),
        new("oasis", 0xF2C860),
        new("crystals", 0xB890F0),
        new("greattree", 0x78C8A0),
    };

    private static readonly Dictionary<string, BugDef> ById = Bugs.ToDictionary(b => b.Id);

    public static BugDef? Get(string? id) => id != null && ById.TryGetValue(id, out var b) ? b : null;

    public static WoodZoneDef? Zone(string? id) => Zones.FirstOrDefault(z => z.Id == id);

    public static IEnumerable<BugDef> InZone(string zone) => Bugs.Where(b => b.Zone == zone);

    public static string[] OpenZones(string gameDay) => LakeCatalog.OpenFrom(gameDay, Zones.Select(z => z.Id).ToArray(), 0x3f51);

    public static bool Out(BugDef b, LakeNow now) => LakeCatalog.TimeOk(b.Time, now) && LakeCatalog.SkyOk(b.Sky, now) && (b.Season == null || b.Season == now.Season);

    public static float Weight(BugDef b) => LakeCatalog.Weight(b.Rarity, b.Sky);

    public static int PriceOf(BugDef b, FishQuality q) => LakeCatalog.PriceOf(b.Price, q);
}

public sealed record BugCatch(BugDef Bug, float Cm, float Grams, FishQuality Quality)
{
    public bool New { get; init; }

    public bool Record { get; init; }
}

public sealed class BugRecord
{
    public int Count { get; set; }

    public float BestCm { get; set; }

    public float BestGrams { get; set; }

    public FishQuality Best { get; set; }
}

public sealed class WoodsData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public Dictionary<string, int> Box { get; set; } = new();

    public Dictionary<string, BugRecord> Album { get; set; } = new();

    public int Caught { get; set; }

    public int Platinum { get; set; }

    public HashSet<string> Zones { get; set; } = new();

    public HashSet<string>? Nets { get; set; }

    public string? Net { get; set; }

    public int NetTrips { get; set; }
}

public sealed partial class WoodsSim
{
    private readonly PetSim sim;
    private readonly Random rng;

    public WoodsSim(PetSim sim, Random rng)
    {
        this.sim = sim;
        this.rng = rng;
    }

    public WoodsData Data
    {
        get
        {
            var d = sim.Profile.Woods ??= new();
            d.Box ??= new();
            d.Album ??= new();
            d.Zones ??= new();
            return d;
        }
    }

    public LakeNow Now => sim.Lake.Now;

    public string[] OpenToday => WoodsCatalog.OpenZones(DailyCatalog.GameDay(sim.Now));

    public bool IsOpen(string zone) => OpenToday.Contains(zone);

    public ActionResult CanHunt() => sim.Lake.CanFish();

    public IEnumerable<BugDef> Around(string zone) => WoodsCatalog.InZone(zone).Where(b => WoodsCatalog.Out(b, Now));

    public BugDef Pick(string zone)
    {
        var pool = Around(zone).ToList();
        if (pool.Count == 0)
            pool = WoodsCatalog.InZone(zone).Where(b => b.Rarity == FishRarity.Common).ToList();
        float W(BugDef b) => WoodsCatalog.Weight(b) * (Data.Album.ContainsKey(b.Id) ? 1 : 1.3f);
        var roll = (float)rng.NextDouble() * pool.Sum(W);
        foreach (var b in pool)
        {
            roll -= W(b);
            if (roll <= 0)
                return b;
        }

        return pool[^1];
    }

    public float RollSize(float skill) => sim.Lake.RollSize(skill);

    public BugCatch Measure(BugDef b, float size)
    {
        size = Math.Clamp(size, 0, 1);
        var cm = MathF.Round(b.MinCm + ((b.MaxCm - b.MinCm) * size), 2);
        var ratio = cm / b.MaxCm;
        var grams = b.MaxG * ratio * ratio * ratio * (0.93f + ((float)rng.NextDouble() * 0.14f));
        var r = RecordOf(b.Id);
        return new BugCatch(b, cm, Math.Max(0.01f, MathF.Round(grams, 2)), LakeCatalog.QualityOf(size)) { New = r == null, Record = r != null && cm > r.BestCm };
    }

    public BugCatch Land(BugDef b, float size)
    {
        var got = Measure(b, size);
        var key = LakeCatalog.BagKey(b.Id, got.Quality);
        Data.Box[key] = Data.Box.GetValueOrDefault(key) + 1;
        if (!Data.Album.TryGetValue(b.Id, out var r) || r == null)
            Data.Album[b.Id] = r = new BugRecord();
        r.Count++;
        r.BestCm = Math.Max(r.BestCm, got.Cm);
        r.BestGrams = Math.Max(r.BestGrams, got.Grams);
        r.Best = (FishQuality)Math.Max((int)r.Best, (int)got.Quality);
        Data.Caught++;
        if (got.Quality == FishQuality.Platinum)
            Data.Platinum++;
        Data.Zones.Add(b.Zone);
        Tire(WoodsCatalog.CatchEnergy, 1.5f);
        return got;
    }

    public void Miss() => Tire(WoodsCatalog.MissEnergy, 0);

    private void Tire(float energy, float happy)
    {
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(happy));
        sim.Touch();
    }

    public int Total => Data.Box.Values.Sum();

    public bool Kept(string key)
    {
        var (id, q) = LakeCatalog.ParseKey(key);
        for (var better = (int)q + 1; better <= (int)FishQuality.Platinum; better++)
        {
            if (Data.Box.GetValueOrDefault(LakeCatalog.BagKey(id, (FishQuality)better)) > 0)
                return false;
        }

        return Data.Box.GetValueOrDefault(key) > 0;
    }

    public int Sellable(string key) => Math.Max(0, Data.Box.GetValueOrDefault(key) - (Kept(key) ? 1 : 0));

    public int Price(string key)
    {
        var (id, q) = LakeCatalog.ParseKey(key);
        return WoodsCatalog.Get(id) is { } b ? WoodsCatalog.PriceOf(b, q) : 0;
    }

    public int Sell(string key, int units)
    {
        units = Math.Min(units, Sellable(key));
        if (units <= 0)
            return 0;
        var nuts = Price(key) * units;
        var left = Data.Box[key] - units;
        if (left > 0)
            Data.Box[key] = left;
        else
            Data.Box.Remove(key);
        sim.AddNuts(nuts, quiet: true);
        sim.Touch();
        return nuts;
    }

    public int SpareValue => Data.Box.Keys.Sum(k => Price(k) * Sellable(k));

    public int SellSpare() => Data.Box.Keys.Select(k => (Key: k, Units: Sellable(k))).ToList().Sum(x => Sell(x.Key, x.Units));

    public int Species => Data.Album.Count(kv => kv.Value is { Count: > 0 } && WoodsCatalog.Get(kv.Key) != null);

    public int SpeciesIn(string zone) => WoodsCatalog.InZone(zone).Count(b => RecordOf(b.Id) != null);

    public BugRecord? RecordOf(string bug) => Data.Album.GetValueOrDefault(bug) is { Count: > 0 } r ? r : null;
}
