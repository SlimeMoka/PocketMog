using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum FishRarity
{
    Common,
    Uncommon,
    Rare,
    Legend,
}

public enum FishQuality
{
    Bronze,
    Silver,
    Gold,
    Platinum,
}

public enum FishShape
{
    Classic,
    Slim,
    Round,
    Tall,
    Flat,
    Eel,
    Cat,
    Angler,
    Puffer,
    Koi,
    Sword,
    Jelly,
    Squid,
    Crab,
    Shrimp,
    Seahorse,

    Shark,
    Manta,
    Octopus,
    Armored,
    Dragon,
}

public enum FishPattern
{
    None,
    Stripes,
    Spots,
    Scales,
    Band,
    Half,
    Stars,
    Zigzag,
    Rings,
}

public enum FishExtra
{
    None,
    Pom,
    Leaf,
    Flower,
    Crown,
    Horn,
    Crystal,
    Flame,
    Frost,
    Lamp,
    Moon,
    Rune,
}

public enum FishMood
{
    Calm,

    Nervous,

    Strong,

    Jumper,

    Diver,
}

public enum FishTime
{
    Any,
    Day,
    Night,

    Twilight,
}

public enum FishSky
{
    Any,
    Clear,
    Rain,

    Storm,
    Snow,
    Fog,
    Wind,
    Heat,
}

public sealed record FishDef(
    string Id,
    string Zone,
    FishRarity Rarity,
    FishShape Shape,
    FishMood Mood,
    float MinCm,
    float MaxCm,
    float MaxKg,
    uint Body,
    uint Belly,
    uint Fin)
{
    public FishPattern Pattern { get; init; }

    public FishExtra Extra { get; init; }

    public bool Cook { get; init; }

    public bool Asked { get; init; }

    public FishTime Time { get; init; }

    public FishSky Sky { get; init; }

    public Season? Season { get; init; }

    public int Hp { get; init; }

    public int Worth { get; init; }

    public bool Sea => Zone.StartsWith("sea_", StringComparison.Ordinal);

    public string NameKey => "fish." + Id;

    public string Item => LakeCatalog.ItemPrefix + Id;

    public int Price => Worth > 0 ? Worth
        : Sea ? Rarity switch { FishRarity.Common => 10, FishRarity.Uncommon => 20, FishRarity.Rare => 43, _ => 95 }
        : Rarity switch { FishRarity.Common => 9, FishRarity.Uncommon => 18, FishRarity.Rare => 40, _ => 85 };
}

public sealed record LakeZoneDef(string Id, uint Accent)
{
    public string NameKey => "lake.zone." + Id;
}

public readonly record struct LakeNow(float Hour, FishSky Sky, Season Season)
{
    public bool Twilight => Hour is (>= 5 and < 7) or (>= 17 and < 20);

    public bool Night => Hour is >= 20 or < 5;

    public bool Day => Hour is >= 7 and < 17;
}

public static partial class LakeCatalog
{
    public const string ItemPrefix = "fish_";

    public const string AnyCook = "fish_any";

    public const int OpenPerDay = 4;

    public const float CatchEnergy = 3;

    public const float MissEnergy = 1;

    public const float MinEnergy = 5;

    public static readonly float[] QualityAt = { 0.55f, 0.82f, 0.96f };

    private static readonly float[] PriceMult = { 1f, 1.4f, 2f, 3f };

    public static readonly LakeZoneDef[] Zones =
    {
        new("dock", 0xD9A25E),
        new("reeds", 0xA9C46C),
        new("lilies", 0xF29AC0),
        new("falls", 0x7FD8E0),
        new("forest", 0x7FB262),
        new("mist", 0xA59AC8),
        new("ice", 0xBFE2F8),
        new("crystal", 0xB48CF0),
        new("springs", 0xF08A5A),
        new("ruins", 0xC8B88A),
        new("lagoon", 0x4FC8C0),
        new("stars", 0x7F8CF0),
    };

    private static readonly Dictionary<string, FishDef> ById = Fish.ToDictionary(f => f.Id);

    public static FishDef? Get(string? id) => id != null && ById.TryGetValue(id, out var f) ? f : SeaCatalog.Get(id);

    public static FishDef? OfItem(string? item) => item != null && item.StartsWith(ItemPrefix, StringComparison.Ordinal) ? Get(item[ItemPrefix.Length..]) : null;

    public static bool IsFishItem(string item) => item == AnyCook || OfItem(item) != null;

    public static LakeZoneDef? Zone(string? id) => Zones.FirstOrDefault(z => z.Id == id);

    public static IEnumerable<FishDef> InZone(string zone) => Fish.Where(f => f.Zone == zone);

    public static string BagKey(string fish, FishQuality q) => $"{fish}|{(int)q}";

    public static (string Fish, FishQuality Quality) ParseKey(string key)
    {
        var bar = key.IndexOf('|');
        return bar < 0 || !int.TryParse(key[(bar + 1)..], out var q) ? (bar < 0 ? key : key[..bar], FishQuality.Bronze) : (key[..bar], (FishQuality)Math.Clamp(q, 0, 3));
    }

    public static string[] OpenZones(string gameDay) => OpenFrom(gameDay, Zones.Select(z => z.Id).ToArray(), 0x1a6e);

    public static string[] OpenFrom(string gameDay, string[] zones, int seed)
    {
        var n = DateTime.ParseExact(gameDay, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).Subtract(DateTime.UnixEpoch).Days;
        var days = zones.Length / OpenPerDay;
        var (batch, day) = (n / days, n % days);
        var order = Shuffled(zones, batch, seed);

        var closed = Shuffled(zones, batch - 1, seed)[^OpenPerDay..];
        var last = order[^OpenPerDay..];
        order = order[..^OpenPerDay].OrderBy(z => closed.Contains(z)).Concat(last).ToArray();
        return order.Skip(day * OpenPerDay).Take(OpenPerDay).OrderBy(z => Array.IndexOf(zones, z)).ToArray();
    }

    private static string[] Shuffled(string[] zones, int batch, int seed)
    {
        var r = new Random((batch * 7349) ^ seed);
        return zones.OrderBy(_ => r.Next()).ToArray();
    }

    public static bool Bites(FishDef f, LakeNow now) => TimeOk(f.Time, now) && SkyOk(f.Sky, now) && (f.Season == null || f.Season == now.Season);

    public static bool TimeOk(FishTime time, LakeNow now) => time switch
    {
        FishTime.Day => now.Day,
        FishTime.Night => now.Night,
        FishTime.Twilight => now.Twilight,
        _ => true,
    };

    public static bool SkyOk(FishSky sky, LakeNow now) => sky == FishSky.Any || sky == now.Sky || (sky == FishSky.Rain && now.Sky == FishSky.Storm);

    public static float Weight(FishDef f) => Weight(f.Rarity, f.Sky);

    public static float Weight(FishRarity rarity, FishSky sky)
    {
        var w = rarity switch { FishRarity.Common => 100f, FishRarity.Uncommon => 45f, FishRarity.Rare => 26f, _ => 9f };
        return rarity >= FishRarity.Rare && sky is not (FishSky.Any or FishSky.Clear) ? w * 1.6f : w;
    }

    public static FishQuality QualityOf(float size) => size >= QualityAt[2] ? FishQuality.Platinum : size >= QualityAt[1] ? FishQuality.Gold : size >= QualityAt[0] ? FishQuality.Silver : FishQuality.Bronze;

    public static int PriceOf(FishDef f, FishQuality q) => PriceOf(f.Price, q);

    public static int PriceOf(int bronze, FishQuality q) => (int)MathF.Round(bronze * PriceMult[(int)q]);
}

public sealed record FishCatch(FishDef Fish, float Cm, float Kg, FishQuality Quality)
{
    public bool New { get; init; }

    public bool Record { get; init; }
}

public sealed class FishRecord
{
    public int Count { get; set; }

    public float BestCm { get; set; }

    public float BestKg { get; set; }

    public FishQuality Best { get; set; }
}

public sealed class LakeData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public Dictionary<string, int> Bag { get; set; } = new();

    public Dictionary<string, FishRecord> Album { get; set; } = new();

    public int Caught { get; set; }

    public int Platinum { get; set; }

    public HashSet<string> Zones { get; set; } = new();

    public double Kilos { get; set; }

    public HashSet<string>? Rods { get; set; }

    public string? Rod { get; set; }

    public Dictionary<string, int>? Baits { get; set; }

    public string? Bait { get; set; }

    public int RodTrips { get; set; }
}

public sealed partial class LakeSim
{
    private readonly PetSim sim;
    private readonly Random rng;

    public LakeSim(PetSim sim, Random rng)
    {
        this.sim = sim;
        this.rng = rng;
    }

    public LakeData Data
    {
        get
        {
            var d = sim.Profile.Lake ??= new();
            d.Bag ??= new();
            d.Album ??= new();
            d.Zones ??= new();
            return d;
        }
    }

    public FishSky Sky { get; set; } = FishSky.Any;

    public float Hour { get; set; } = 12;

    public LakeNow Now => new(Hour, Sky, Seasons.Now);

    public string[] OpenToday => LakeCatalog.OpenZones(DailyCatalog.GameDay(sim.Now));

    public bool IsOpen(string zone) => OpenToday.Contains(zone);

    public ActionResult CanFish() => sim.IsEgg ? ActionResult.Egg
        : sim.Away ? ActionResult.Away
        : sim.Pet.Sleeping ? ActionResult.Asleep
        : sim.Pet.Energy < LakeCatalog.MinEnergy ? ActionResult.Tired
        : ActionResult.Ok;

    public IEnumerable<FishDef> Biting(string zone) => LakeCatalog.InZone(zone).Where(f => LakeCatalog.Bites(f, Now));

    public FishDef Pick(string zone) => Pick(zone, 1);

    private FishDef Pick(string zone, float rare)
    {
        var pool = Biting(zone).ToList();
        if (pool.Count == 0)
            pool = LakeCatalog.InZone(zone).Where(f => f.Rarity == FishRarity.Common).ToList();
        float W(FishDef f) => LakeCatalog.Weight(f) * (Data.Album.ContainsKey(f.Id) ? 1 : 1.3f) * (f.Rarity switch { FishRarity.Common => 1, FishRarity.Uncommon => 1 + ((rare - 1) * 0.5f), _ => rare });
        var roll = (float)rng.NextDouble() * pool.Sum(W);
        foreach (var f in pool)
        {
            roll -= W(f);
            if (roll <= 0)
                return f;
        }

        return pool[^1];
    }

    public float RollSize(float skill) => MathF.Pow((float)rng.NextDouble(), 1.7f - (0.9f * Math.Clamp(skill, 0, 1)));

    public FishCatch Measure(FishDef f, float size)
    {
        size = Math.Clamp(size, 0, 1);
        var cm = f.MinCm + ((f.MaxCm - f.MinCm) * size);
        var ratio = cm / f.MaxCm;
        var kg = f.MaxKg * ratio * ratio * ratio * (0.93f + ((float)rng.NextDouble() * 0.14f));
        Data.Album.TryGetValue(f.Id, out var r);
        return new FishCatch(f, MathF.Round(cm, 1), Math.Max(0.001f, MathF.Round(kg, 3)), LakeCatalog.QualityOf(size)) { New = r is not { Count: > 0 }, Record = r is { Count: > 0 } && MathF.Round(cm, 1) > r.BestCm };
    }

    public FishCatch Land(FishDef f, float size)
    {
        var got = Measure(f, size);
        var key = LakeCatalog.BagKey(f.Id, got.Quality);
        Data.Bag[key] = Data.Bag.GetValueOrDefault(key) + 1;
        if (!Data.Album.TryGetValue(f.Id, out var r) || r == null)
            Data.Album[f.Id] = r = new FishRecord();
        r.Count++;
        r.BestCm = Math.Max(r.BestCm, got.Cm);
        r.BestKg = Math.Max(r.BestKg, got.Kg);
        r.Best = (FishQuality)Math.Max((int)r.Best, (int)got.Quality);
        Data.Caught++;
        Data.Kilos += got.Kg;
        if (got.Quality == FishQuality.Platinum)
            Data.Platinum++;
        Data.Zones.Add(f.Zone);
        Tire(LakeCatalog.CatchEnergy, 1.5f);
        return got;
    }

    public void Miss() => Tire(LakeCatalog.MissEnergy, 0);

    private void Tire(float energy, float happy)
    {
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(happy));
        sim.Touch();
    }

    public int Count(string fish, FishQuality q) => Data.Bag.GetValueOrDefault(LakeCatalog.BagKey(fish, q));

    public int CountFrom(string fish, FishQuality min) => Enum.GetValues<FishQuality>().Where(q => q >= min && (q != FishQuality.Platinum || SeaCatalog.Is(fish))).Sum(q => Count(fish, q));

    public int Total => Data.Bag.Values.Sum();

    public int Sellable(string key)
    {
        var n = Data.Bag.GetValueOrDefault(key);
        var (id, q) = LakeCatalog.ParseKey(key);

        return q == FishQuality.Platinum && !SeaCatalog.Is(id) ? Math.Max(0, n - 1) : n;
    }

    public int Price(string key)
    {
        var (id, q) = LakeCatalog.ParseKey(key);
        return LakeCatalog.Get(id) is { } f ? LakeCatalog.PriceOf(f, q) : 0;
    }

    public int Sell(string key, int units)
    {
        units = Math.Min(units, Sellable(key));
        if (units <= 0)
            return 0;
        var nuts = Price(key) * units;
        Take(key, units);
        sim.AddNuts(nuts, quiet: true);
        sim.Touch();
        return nuts;
    }

    public int SpareValue => Spare().Sum(x => Price(x.Key) * x.Units);

    public int SellSpare() => Spare().ToList().Sum(x => Sell(x.Key, x.Units));

    private IEnumerable<(string Key, int Units)> Spare()
    {
        var keep = new Dictionary<string, int>();
        foreach (var w in sim.Garden.TodayOrders.Where(o => !o.Done).SelectMany(o => o.Wants))
        {
            if (LakeCatalog.OfItem(w.Item) is not { } f)
                continue;
            var left = w.Count;
            foreach (var q in new[] { FishQuality.Bronze, FishQuality.Silver, FishQuality.Gold })
            {
                if ((int)q < (int)w.MinQuality || left <= 0)
                    continue;
                var key = LakeCatalog.BagKey(f.Id, q);
                var take = Math.Min(left, Data.Bag.GetValueOrDefault(key) - keep.GetValueOrDefault(key));
                if (take <= 0)
                    continue;
                keep[key] = keep.GetValueOrDefault(key) + take;
                left -= take;
            }
        }

        foreach (var (key, n) in Data.Bag)
        {
            var units = n - keep.GetValueOrDefault(key);
            if (units > 0 && LakeCatalog.ParseKey(key).Quality != FishQuality.Platinum && !SeaCatalog.Is(LakeCatalog.ParseKey(key).Fish) && Price(key) > 0)
                yield return (key, units);
        }
    }

    public int Have(string item, FishQuality min = FishQuality.Bronze) => item == LakeCatalog.AnyCook
        ? LakeCatalog.Fish.Where(f => f.Cook).Concat(SeaCatalog.Cooked).Sum(f => CountFrom(f.Id, min))
        : LakeCatalog.OfItem(item) is { } f ? CountFrom(f.Id, min) : 0;

    public Dictionary<FishQuality, int> Use(string item, int count, FishQuality min = FishQuality.Bronze)
    {
        var used = new Dictionary<FishQuality, int>();
        var fish = item == LakeCatalog.AnyCook ? LakeCatalog.Fish.Where(f => f.Cook).Concat(SeaCatalog.Cooked).ToArray() : LakeCatalog.OfItem(item) is { } one ? new[] { one } : Array.Empty<FishDef>();
        foreach (var q in new[] { FishQuality.Bronze, FishQuality.Silver, FishQuality.Gold, FishQuality.Platinum }.Where(q => q >= min))
        {
            foreach (var f in fish.Where(f => q != FishQuality.Platinum || f.Sea).OrderBy(f => f.Price).ThenByDescending(f => Count(f.Id, q)))
            {
                var take = Math.Min(count, Count(f.Id, q));
                if (take <= 0)
                    continue;
                Take(LakeCatalog.BagKey(f.Id, q), take);
                used[q] = used.GetValueOrDefault(q) + take;
                count -= take;
            }
        }

        return used;
    }

    private void Take(string key, int units)
    {
        var left = Data.Bag.GetValueOrDefault(key) - units;
        if (left > 0)
            Data.Bag[key] = left;
        else
            Data.Bag.Remove(key);
    }

    public int Species => Data.Album.Count(kv => kv.Value is { Count: > 0 } && LakeCatalog.Get(kv.Key) is { Sea: false });

    public int SpeciesIn(string zone) => LakeCatalog.InZone(zone).Count(f => Data.Album.GetValueOrDefault(f.Id) is { Count: > 0 });

    public FishRecord? RecordOf(string fish) => Data.Album.GetValueOrDefault(fish) is { Count: > 0 } r ? r : null;
}
