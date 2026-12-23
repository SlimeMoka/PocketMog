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

/// <summary>Calidad de una pieza: sale de lo grande que es dentro de su especie.</summary>
public enum FishQuality
{
    Bronze,
    Silver,
    Gold,
    Platinum,
}

/// <summary>Silueta del pez (para dibujarlo).</summary>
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

    // Solo en alta mar.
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

/// <summary>Adorno que lleva el pez.</summary>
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

/// <summary>Cómo pelea cuando pica.</summary>
public enum FishMood
{
    /// <summary>Tira poco y despacio.</summary>
    Calm,

    /// <summary>Tirones cortos y muy seguidos.</summary>
    Nervous,

    /// <summary>Tirones largos y fuertes.</summary>
    Strong,

    /// <summary>Salta fuera del agua: hay que aflojar.</summary>
    Jumper,

    /// <summary>Se hunde y afloja el hilo de golpe: hay que recoger.</summary>
    Diver,
}

/// <summary>Hora de Eorzea a la que sale.</summary>
public enum FishTime
{
    Any,
    Day,
    Night,

    /// <summary>Al amanecer y al atardecer.</summary>
    Twilight,
}

/// <summary>Tiempo que tiene que hacer donde está el personaje.</summary>
public enum FishSky
{
    Any,
    Clear,
    Rain,

    /// <summary>Tormenta (con rayos).</summary>
    Storm,
    Snow,
    Fog,
    Wind,
    Heat,
}

/// <summary>Una especie del lago.</summary>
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

    /// <summary>Vale para las recetas que piden «pescado para cocinar».</summary>
    public bool Cook { get; init; }

    /// <summary>Los vecinos lo piden en sus encargos.</summary>
    public bool Asked { get; init; }

    public FishTime Time { get; init; }

    public FishSky Sky { get; init; }

    public Season? Season { get; init; }

    /// <summary>Se saca con arpón: los tiros que aguanta (0: con caña).</summary>
    public int Hp { get; init; }

    /// <summary>Precio de las criaturas grandes, que no siguen la tabla.</summary>
    public int Worth { get; init; }

    /// <summary>Es de alta mar, no del lago.</summary>
    public bool Sea => Zone.StartsWith("sea_", StringComparison.Ordinal);

    public string NameKey => "fish." + Id;

    /// <summary>Como se escribe en recetas y encargos.</summary>
    public string Item => LakeCatalog.ItemPrefix + Id;

    /// <summary>Lo que paga la tienda por uno de bronce.</summary>
    public int Price => Worth > 0 ? Worth
        : Sea ? Rarity switch { FishRarity.Common => 10, FishRarity.Uncommon => 20, FishRarity.Rare => 43, _ => 95 }
        : Rarity switch { FishRarity.Common => 9, FishRarity.Uncommon => 18, FishRarity.Rare => 40, _ => 85 };
}

/// <summary>Una zona del lago.</summary>
public sealed record LakeZoneDef(string Id, uint Accent)
{
    public string NameKey => "lake.zone." + Id;
}

/// <summary>El momento: hora de Eorzea, tiempo y estación. Decide qué peces salen.</summary>
public readonly record struct LakeNow(float Hour, FishSky Sky, Season Season)
{
    public bool Twilight => Hour is (>= 5 and < 7) or (>= 17 and < 20);

    public bool Night => Hour is >= 20 or < 5;

    public bool Day => Hour is >= 7 and < 17;
}

public static partial class LakeCatalog
{
    public const string ItemPrefix = "fish_";

    /// <summary>Lo que piden las recetas que aceptan cualquier pez de cocina.</summary>
    public const string AnyCook = "fish_any";

    /// <summary>Zonas abiertas cada día.</summary>
    public const int OpenPerDay = 4;

    /// <summary>Energía que gasta sacar un pez y la que gasta si se escapa.</summary>
    public const float CatchEnergy = 3;

    public const float MissEnergy = 1;

    /// <summary>Energía mínima para lanzar la caña.</summary>
    public const float MinEnergy = 5;

    /// <summary>Tamaño (0-1 entre el más pequeño y el más grande de su especie) desde el que es de plata, oro y platino.</summary>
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

    /// <summary>Un pez por su id, del lago o de alta mar.</summary>
    public static FishDef? Get(string? id) => id != null && ById.TryGetValue(id, out var f) ? f : SeaCatalog.Get(id);

    /// <summary>El pez de un ingrediente o de un encargo (fish_...).</summary>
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

    /// <summary>
    /// Las zonas abiertas un día de juego. Salen al azar, pero por tandas: se barajan las 12 y cada día abren 4, así que en los tres días
    /// de la tanda se abren todas una vez. Nunca se repite una zona dos días seguidos, tampoco al cambiar de tanda.
    /// </summary>
    public static string[] OpenZones(string gameDay) => OpenFrom(gameDay, Zones.Select(z => z.Id).ToArray(), 0x1a6e);

    /// <summary>El mismo reparto por tandas para cualquier lista de zonas (<paramref name="seed"/>: para que cada sitio tenga su sorteo).</summary>
    public static string[] OpenFrom(string gameDay, string[] zones, int seed)
    {
        var n = DateTime.ParseExact(gameDay, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).Subtract(DateTime.UnixEpoch).Days;
        var days = zones.Length / OpenPerDay;
        var (batch, day) = (n / days, n % days);
        var order = Shuffled(zones, batch, seed);

        // Las del último día de la tanda anterior, si caen en los primeros días de esta, pasan al segundo.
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

    /// <summary>Si puede salir ahora.</summary>
    public static bool Bites(FishDef f, LakeNow now) => TimeOk(f.Time, now) && SkyOk(f.Sky, now) && (f.Season == null || f.Season == now.Season);

    public static bool TimeOk(FishTime time, LakeNow now) => time switch
    {
        FishTime.Day => now.Day,
        FishTime.Night => now.Night,
        FishTime.Twilight => now.Twilight,
        _ => true,
    };

    /// <summary>Con tormenta también llueve.</summary>
    public static bool SkyOk(FishSky sky, LakeNow now) => sky == FishSky.Any || sky == now.Sky || (sky == FishSky.Rain && now.Sky == FishSky.Storm);

    /// <summary>Lo que cuenta cada rareza en el sorteo. Los que piden algo especial, cuando se cumple, salen algo más.</summary>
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

/// <summary>Un pez recién sacado: medida (cm), peso (kg), calidad y lo que tiene de nuevo.</summary>
public sealed record FishCatch(FishDef Fish, float Cm, float Kg, FishQuality Quality)
{
    /// <summary>Primera vez que lo pesca.</summary>
    public bool New { get; init; }

    /// <summary>Más grande que cualquiera de esa especie hasta ahora.</summary>
    public bool Record { get; init; }
}

/// <summary>Lo que se apunta de cada especie en el álbum.</summary>
public sealed class FishRecord
{
    public int Count { get; set; }

    public float BestCm { get; set; }

    public float BestKg { get; set; }

    public FishQuality Best { get; set; }
}

/// <summary>El lago en la partida guardada.</summary>
public sealed class LakeData
{
    /// <summary>Peces guardados: «pez|calidad» → cuántos.</summary>
    public Dictionary<string, int> Bag { get; set; } = new();

    /// <summary>Álbum: especie → récord.</summary>
    public Dictionary<string, FishRecord> Album { get; set; } = new();

    /// <summary>Peces sacados en total.</summary>
    public int Caught { get; set; }

    /// <summary>Peces de platino sacados en total.</summary>
    public int Platinum { get; set; }

    /// <summary>Zonas donde ha pescado algo.</summary>
    public HashSet<string> Zones { get; set; } = new();

    /// <summary>Kilos sacados en total.</summary>
    public double Kilos { get; set; }

    /// <summary>Cañas compradas o encontradas (la de junco la tiene siempre; las de logro no se apuntan) y la que usa.</summary>
    public HashSet<string>? Rods { get; set; }

    public string? Rod { get; set; }

    /// <summary>Cebos que quedan y el que lleva puesto.</summary>
    public Dictionary<string, int>? Baits { get; set; }

    public string? Bait { get; set; }

    /// <summary>Viajes ganados en sitios donde sale la mejor caña, sin encontrarla.</summary>
    public int RodTrips { get; set; }
}

/// <summary>El Lago Moguri: qué sale en cada zona, cuánto mide lo que se pesca y qué se hace con ello.</summary>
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

    /// <summary>Tiempo que hace ahora (lo pone el servicio).</summary>
    public FishSky Sky { get; set; } = FishSky.Any;

    /// <summary>Hora de Eorzea de la escena (la pone el servicio).</summary>
    public float Hour { get; set; } = 12;

    public LakeNow Now => new(Hour, Sky, Seasons.Now);

    public string[] OpenToday => LakeCatalog.OpenZones(DailyCatalog.GameDay(sim.Now));

    public bool IsOpen(string zone) => OpenToday.Contains(zone);

    public ActionResult CanFish() => sim.IsEgg ? ActionResult.Egg
        : sim.Away ? ActionResult.Away
        : sim.Pet.Sleeping ? ActionResult.Asleep
        : sim.Pet.Energy < LakeCatalog.MinEnergy ? ActionResult.Tired
        : ActionResult.Ok;

    /// <summary>Peces de la zona que pueden picar ahora.</summary>
    public IEnumerable<FishDef> Biting(string zone) => LakeCatalog.InZone(zone).Where(f => LakeCatalog.Bites(f, Now));

    /// <summary>Sortea un pez de los que pueden picar. Los que faltan en el álbum salen un poco más.</summary>
    public FishDef Pick(string zone) => Pick(zone, 1);

    /// <summary>Lo mismo, con los raros más dispuestos a picar (por el cebo).</summary>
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

    /// <summary>
    /// Lo grande que es el pez (0-1). Casi todos salen pequeños o medianos; pescar bien (<paramref name="skill"/>, 0-1: enganche a tiempo y
    /// el hilo en la zona dorada) sube las posibilidades de uno grande.
    /// </summary>
    public float RollSize(float skill) => MathF.Pow((float)rng.NextDouble(), 1.7f - (0.9f * Math.Clamp(skill, 0, 1)));

    /// <summary>Medida, peso y calidad de una pieza, sin guardarla.</summary>
    public FishCatch Measure(FishDef f, float size)
    {
        size = Math.Clamp(size, 0, 1);
        var cm = f.MinCm + ((f.MaxCm - f.MinCm) * size);
        var ratio = cm / f.MaxCm;
        var kg = f.MaxKg * ratio * ratio * ratio * (0.93f + ((float)rng.NextDouble() * 0.14f));
        Data.Album.TryGetValue(f.Id, out var r);
        return new FishCatch(f, MathF.Round(cm, 1), Math.Max(0.001f, MathF.Round(kg, 3)), LakeCatalog.QualityOf(size)) { New = r is not { Count: > 0 }, Record = r is { Count: > 0 } && MathF.Round(cm, 1) > r.BestCm };
    }

    /// <summary>Guarda lo pescado en la nevera y en el álbum, y cansa un poco al moogle.</summary>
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

    /// <summary>Se ha escapado: cansa menos.</summary>
    public void Miss() => Tire(LakeCatalog.MissEnergy, 0);

    private void Tire(float energy, float happy)
    {
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(happy));
        sim.Touch();
    }

    // ---------------- La nevera ----------------

    public int Count(string fish, FishQuality q) => Data.Bag.GetValueOrDefault(LakeCatalog.BagKey(fish, q));

    public int CountFrom(string fish, FishQuality min) => Enum.GetValues<FishQuality>().Where(q => q >= min && (q != FishQuality.Platinum || SeaCatalog.Is(fish))).Sum(q => Count(fish, q));

    /// <summary>Peces guardados en total.</summary>
    public int Total => Data.Bag.Values.Sum();

    /// <summary>Lo que se puede vender de esa pila: de cada pez de platino se guarda siempre uno para el museo.</summary>
    public int Sellable(string key)
    {
        var n = Data.Bag.GetValueOrDefault(key);
        var (id, q) = LakeCatalog.ParseKey(key);

        // Los de alta mar no van al museo: no hay que guardar ninguno.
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

    /// <summary>Lo que daría «Vender lo que sobra»: todo menos los de platino y los que piden hoy los vecinos.</summary>
    public int SpareValue => Spare().Sum(x => Price(x.Key) * x.Units);

    public int SellSpare() => Spare().ToList().Sum(x => Sell(x.Key, x.Units));

    private IEnumerable<(string Key, int Units)> Spare()
    {
        // Lo que hace falta para los encargos de hoy se aparta (de peor a mejor calidad, como al entregar).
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

    // ---------------- Recetas y encargos ----------------

    /// <summary>Cuántos hay para una receta o un encargo (los de platino del lago no se tocan: son para el museo). «fish_any»: cualquiera de cocina.</summary>
    public int Have(string item, FishQuality min = FishQuality.Bronze) => item == LakeCatalog.AnyCook
        ? LakeCatalog.Fish.Where(f => f.Cook).Concat(SeaCatalog.Cooked).Sum(f => CountFrom(f.Id, min))
        : LakeCatalog.OfItem(item) is { } f ? CountFrom(f.Id, min) : 0;

    /// <summary>Gasta peces para una receta o un encargo, primero los de peor calidad y más baratos. Devuelve los gastados de cada calidad.</summary>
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

    // ---------------- Álbum ----------------

    public int Species => Data.Album.Count(kv => kv.Value is { Count: > 0 } && LakeCatalog.Get(kv.Key) is { Sea: false });

    public int SpeciesIn(string zone) => LakeCatalog.InZone(zone).Count(f => Data.Album.GetValueOrDefault(f.Id) is { Count: > 0 });

    public FishRecord? RecordOf(string fish) => Data.Album.GetValueOrDefault(fish) is { Count: > 0 } r ? r : null;
}
