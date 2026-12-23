using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Silueta del bicho (para dibujarlo).</summary>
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

/// <summary>Cómo se mueve y cómo huye.</summary>
public enum BugMood
{
    /// <summary>Revolotea sin rumbo, despacio.</summary>
    Flutter,

    /// <summary>Se queda quieto en el aire, tiembla y sale disparado.</summary>
    Dart,

    /// <summary>Va por el suelo a saltos: hay que esperarlo donde cae.</summary>
    Hop,

    /// <summary>Anda por el suelo; si se asusta, corre un rato.</summary>
    Crawl,

    /// <summary>Se apaga y aparece en otro sitio.</summary>
    Blink,

    /// <summary>Vuela en círculos.</summary>
    Spiral,
}

/// <summary>Una especie de los bosques. Rarezas, medallas, dibujos y adornos son los mismos que los de los peces.</summary>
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
    /// <summary>Variante de la silueta (cuernos, colas de las alas...).</summary>
    public int Style { get; init; }

    public FishPattern Pattern { get; init; }

    public FishExtra Extra { get; init; }

    public FishTime Time { get; init; }

    public FishSky Sky { get; init; }

    public Season? Season { get; init; }

    public string NameKey => "bug." + Id;

    /// <summary>Lo que pagan por uno repetido de bronce.</summary>
    public int Price => Rarity switch { FishRarity.Common => 9, FishRarity.Uncommon => 18, FishRarity.Rare => 40, _ => 85 };

    /// <summary>Va siempre por el suelo.</summary>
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

    /// <summary>Los bosques abiertos un día de juego: por tandas, como las zonas del lago, pero con su propio sorteo.</summary>
    public static string[] OpenZones(string gameDay) => LakeCatalog.OpenFrom(gameDay, Zones.Select(z => z.Id).ToArray(), 0x3f51);

    public static bool Out(BugDef b, LakeNow now) => LakeCatalog.TimeOk(b.Time, now) && LakeCatalog.SkyOk(b.Sky, now) && (b.Season == null || b.Season == now.Season);

    public static float Weight(BugDef b) => LakeCatalog.Weight(b.Rarity, b.Sky);

    public static int PriceOf(BugDef b, FishQuality q) => LakeCatalog.PriceOf(b.Price, q);
}

/// <summary>Un bicho recién cazado: medida (cm), peso (g), medalla y lo que tiene de nuevo.</summary>
public sealed record BugCatch(BugDef Bug, float Cm, float Grams, FishQuality Quality)
{
    public bool New { get; init; }

    public bool Record { get; init; }
}

/// <summary>Lo que se apunta de cada especie en el álbum.</summary>
public sealed class BugRecord
{
    public int Count { get; set; }

    public float BestCm { get; set; }

    public float BestGrams { get; set; }

    public FishQuality Best { get; set; }
}

/// <summary>Los bosques en la partida guardada.</summary>
public sealed class WoodsData
{
    /// <summary>Bichos guardados: «bicho|medalla» → cuántos.</summary>
    public Dictionary<string, int> Box { get; set; } = new();

    /// <summary>Álbum: especie → récord.</summary>
    public Dictionary<string, BugRecord> Album { get; set; } = new();

    public int Caught { get; set; }

    public int Platinum { get; set; }

    /// <summary>Bosques donde ha cazado algo.</summary>
    public HashSet<string> Zones { get; set; } = new();

    /// <summary>Redes compradas o encontradas (la de mimbre la tiene siempre; las de logro no se apuntan) y la que usa.</summary>
    public HashSet<string>? Nets { get; set; }

    public string? Net { get; set; }

    /// <summary>Viajes ganados en sitios donde sale la mejor red, sin encontrarla.</summary>
    public int NetTrips { get; set; }
}

/// <summary>
/// Los Bosques Moguris: qué sale en cada bosque, cuánto mide lo que se caza y qué se hace con ello. Los bichos no valen para recetas
/// ni encargos: el mejor de cada especie se guarda siempre para el museo y los repetidos se pueden vender.
/// </summary>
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

    /// <summary>Hora de Eorzea y tiempo que hace: los mismos que en el lago.</summary>
    public LakeNow Now => sim.Lake.Now;

    public string[] OpenToday => WoodsCatalog.OpenZones(DailyCatalog.GameDay(sim.Now));

    public bool IsOpen(string zone) => OpenToday.Contains(zone);

    public ActionResult CanHunt() => sim.Lake.CanFish();

    /// <summary>Bichos del bosque que pueden salir ahora.</summary>
    public IEnumerable<BugDef> Around(string zone) => WoodsCatalog.InZone(zone).Where(b => WoodsCatalog.Out(b, Now));

    /// <summary>Sortea uno de los que pueden salir. Los que faltan en el álbum salen un poco más.</summary>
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

    /// <summary>Lo grande que es (0-1). Cazarlo bien (<paramref name="skill"/>, 0-1) sube las posibilidades de uno grande, como en la pesca.</summary>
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

    /// <summary>Guarda lo cazado en la caja y en el álbum, y cansa un poco al moogle.</summary>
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

    /// <summary>Se ha escapado: cansa menos.</summary>
    public void Miss() => Tire(WoodsCatalog.MissEnergy, 0);

    private void Tire(float energy, float happy)
    {
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(happy));
        sim.Touch();
    }

    // ---------------- La caja ----------------

    public int Total => Data.Box.Values.Sum();

    /// <summary>Es la mejor medalla que hay guardada de esa especie: de esa pila siempre queda uno para el museo.</summary>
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

    /// <summary>Los que se pueden vender de esa pila.</summary>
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

    /// <summary>Lo que darían todos los repetidos.</summary>
    public int SpareValue => Data.Box.Keys.Sum(k => Price(k) * Sellable(k));

    public int SellSpare() => Data.Box.Keys.Select(k => (Key: k, Units: Sellable(k))).ToList().Sum(x => Sell(x.Key, x.Units));

    // ---------------- Álbum ----------------

    public int Species => Data.Album.Count(kv => kv.Value is { Count: > 0 } && WoodsCatalog.Get(kv.Key) != null);

    public int SpeciesIn(string zone) => WoodsCatalog.InZone(zone).Count(b => RecordOf(b.Id) != null);

    public BugRecord? RecordOf(string bug) => Data.Album.GetValueOrDefault(bug) is { Count: > 0 } r ? r : null;
}
