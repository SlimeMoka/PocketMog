using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>Una obra del pueblo: lo que cuesta y los materiales que hacen falta.</summary>
public sealed record WorkDef(string Id, int Nuts, (string Item, int Count)[] Needs)
{
    /// <summary>Obra que tiene que estar hecha antes.</summary>
    public string? After { get; init; }
}

public enum GiftTaste
{
    Normal,
    Like,
    Love,
}

/// <summary>Algo que ha pasado en el pueblo y hay que contar en pantalla.</summary>
public readonly record struct TownNews(string Key, string? Who = null, int Nuts = 0, int Stamps = 0, int Amount = 0, string? Item = null);

public static class TownCatalog
{
    public const int ErrandsPerDay = 3;
    public const int ParcelsPerDay = 3;
    public const int QuizPerDay = 3;
    public const int BasePickups = 12;

    /// <summary>Lo que sale en el pueblo todos los días, pase lo que pase; el resto es al azar.</summary>
    public static readonly string[] DailyPickups = { "branch", "branch", "branch", "stone", "stone", "flower", "flower", "feather", "feather" };
    public const int MaxHearts = 10;

    /// <summary>Corazones con los que ya son buenos amigos: ese vecino hace un regalo.</summary>
    public const int FriendHearts = 5;
    public const int Chapters = 4;

    /// <summary>Puntos de cariño para cada corazón.</summary>
    public static readonly int[] HeartAt = { 60, 150, 260, 390, 540, 710, 900, 1110, 1340, 1600 };

    /// <summary>Los de antes, cuando solo había cinco: sirven para pasar las partidas a los de ahora.</summary>
    public static readonly int[] OldHeartAt = { 40, 110, 220, 370, 580 };

    /// <summary>Lo que como mucho suman al día la fragua y las donaciones al museo.</summary>
    public const int CraftBondPerDay = 10;

    /// <summary>Lo que regala cada vecino con <see cref="FriendHearts"/> corazones: tres raciones de algo suyo.</summary>
    public static string FriendGift(string neighbor) => neighbor switch
    {
        "pukla" => "dish_farm_stew",
        "mogtaro" => "trail_mix",
        "kupalo" => "coffee",
        "momimo" => "food_starcandy",
        "pomkin" => "energy_drink",
        "moppo" => "cake",
        "mogferro" => "ramen",
        SeaCatalog.Sailor => "dish_harbor_casserole",
        SeaCatalog.Nurse => "medicine",
        _ => "tea_green",
    };

    public const int FriendGiftCount = 3;

    /// <summary>Lo que trae cada corazón: nueces y sellos.</summary>
    public static (int Nuts, int Stamps) HeartPay(int heart) => (Math.Min(heart * 20, 100), heart switch { MaxHearts => 10, FriendHearts => 5, >= 3 => 2, _ => 1 });

    public const int TalkBond = 8;
    public const int ChatBond = 3;
    public const int ErrandBond = 20;
    public const int StoryBond = 30;

    /// <summary>Lo que se recoge por el pueblo.</summary>
    public static readonly string[] Pickups = { "branch", "stone", "flower", "feather", "shell" };

    public static readonly WorkDef[] Works =
    {
        new("flowers", 200, new[] { ("flower", 8) }),
        new("benches", 200, new[] { ("branch", 10) }),
        new("lamps", 300, new[] { ("stone", 6), ("branch", 6) }),
        new("bridge", 500, new[] { ("branch", 14), ("stone", 6) }),
        new("stairs", 500, new[] { ("stone", 16) }),
        new("bunting", 350, new[] { ("feather", 8), ("branch", 6) }) { After = "lamps" },
        new("fountain", 700, new[] { ("stone", 18), ("flower", 6) }) { After = "flowers" },
        new("stage", 800, new[] { ("branch", 18), ("feather", 6) }) { After = "benches" },
        new(RestCatalog.Spring, 900, new[] { ("stone", 20), ("branch", 10), ("flower", 6) }) { After = "stairs" },
        new("clock", 1000, new[] { ("stone", 18), ("shell", 10) }) { After = "bridge" },
        new("statue", 1500, new[] { ("stone", 24), ("shell", 12), ("flower", 12) }) { After = "fountain" },
    };

    public static WorkDef? Work(string id) => Works.FirstOrDefault(w => w.Id == id);

    /// <summary>Corazones que hacen falta para cada capítulo.</summary>
    public static int HeartsFor(int chapter) => chapter switch { 1 => 0, 2 => 2, 3 => 5, _ => 8 };

    /// <summary>Lo que paga cada capítulo (el último, además, su regalo).</summary>
    public static (int Nuts, int Stamps) StoryPay(int chapter) => chapter switch { 1 => (40, 1), 2 => (60, 1), 3 => (90, 2), _ => (150, 4) };

    public static int HeartsOf(int bond) => HeartAt.Count(p => bond >= p);

    /// <summary>Lo que más le gusta a cada uno (objetos concretos) y lo que le gusta en general (clases de cosas).</summary>
    private static readonly Dictionary<string, (string[] Loves, string[] Likes)> Tastes = new()
    {
        ["pukla"] = (new[] { "thavnairian_onion", "garlean_garlic", "star_shroom", "sun_corn", "honey", "tr_honey" }, new[] { "crop", "fish" }),
        ["mogtaro"] = (new[] { "energy_bar", "trail_mix", "tr_fairylamp", "feather", "dish_farm_stew" }, new[] { "treasure", "dish" }),
        ["kupalo"] = (new[] { "coffee", "tea", "tr_amber", "wizard_eggplant", "moon_berry" }, new[] { "bug", "treasure" }),
        ["momimo"] = (new[] { "flower", "honey_strawberry", "food_starcandy", "tr_pearl", "dish_royal_parfait" }, new[] { "sweet", "flower" }),
        ["pomkin"] = (new[] { "energy_drink", "choco_bar", "feather", "dish_orange_juice", "dish_kupo_rolls" }, new[] { "food", "dish" }),
        ["moppo"] = (new[] { "royal_grape", "cake", "tr_sunstone", "dish_fruit_tart", "food_pomcake" }, new[] { "sweet", "treasure" }),
        ["mogferro"] = (new[] { "feast", "ramen", "stone", "dish_mandrake_curry", "popoto" }, new[] { "dish", "food" }),
        ["relikupo"] = (new[] { "shell", "tr_geode", "tr_bottle", "crystal_bloom", "tea_green" }, new[] { "treasure", "bug" }),
        [SeaCatalog.Sailor] = (new[] { "dish_captain_stew", "dish_harbor_casserole", "tr_bottle", "coffee", "feather" }, new[] { "fish", "dish" }),
        [SeaCatalog.Nurse] = (new[] { "honey", "tr_pearl", "flower", "tea_green", "dish_honey_lemonade" }, new[] { "flower", "sweet" }),
    };

    public static GiftTaste Taste(string neighbor, string item, string kind)
    {
        var (loves, likes) = Tastes[neighbor];
        return loves.Contains(item) ? GiftTaste.Love : likes.Contains(kind) ? GiftTaste.Like : GiftTaste.Normal;
    }

    public static int GiftBond(GiftTaste taste) => taste switch { GiftTaste.Love => 20, GiftTaste.Like => 12, _ => 6 };

    /// <summary>Contratos de Mogtaro: contador y cuánto hay que subirlo.</summary>
    public static readonly (string What, int Need)[] Contracts = { ("wins", 6), ("trips", 1), ("treasures", 2), ("adventures", 2), ("wins", 10) };

    public const int ContractNuts = 60;
    public const int ContractShards = 4;
}

/// <summary>Algo que se puede regalar o ver en la lista de regalos: de dónde sale, su id y cuántos hay.</summary>
public readonly record struct GiftOption(string Kind, string Item, string Key, int Count);

/// <summary>El pueblo: vecinos, cariño, recados, historias, obras y lo que se recoge paseando.</summary>
public sealed partial class TownSim
{
    private readonly PetSim sim;
    private readonly Random rng;

    public TownSim(PetSim sim, Random rng)
    {
        this.sim = sim;
        this.rng = rng;
    }

    public TownData Data
    {
        get
        {
            var d = sim.Profile.Town ??= new TownData();
            if (d.BondScale == 0)
                Rescale(d);
            return d;
        }
    }

    /// <summary>Lo que hay que contar en pantalla (premios, corazones nuevos...). Lo va sacando la escena.</summary>
    public Queue<TownNews> News { get; } = new();

    private void Tell(TownNews news)
    {
        if (News.Count < 12)
            News.Enqueue(news);
    }

    private void Pay(int nuts, int stamps)
    {
        if (nuts > 0)
            sim.AddNuts(nuts, quiet: true);
        if (stamps > 0)
            sim.AddStamps(stamps);
    }

    public bool Has(string work) => Data.Works.Contains(work);

    /// <summary>Se puede salir a pasear (ni huevo, ni dormido, ni de aventura).</summary>
    public bool CanWalk => !sim.IsEgg && !sim.Away && !sim.Pet.Sleeping;

    // ---------------- El día ----------------

    /// <summary>Prepara lo de hoy si ha cambiado el día (a la misma hora que los encargos y las diarias).</summary>
    public void EnsureDay()
    {
        var day = DailyCatalog.GameDay(sim.Now);
        var d = Data;
        if (!swept)
        {
            // Si el plano ha cambiado con la versión, lo que quedó debajo de una casa se aparta.
            swept = true;
            ClearBuried();
        }

        EnsureCase();
        if (d.Day == day)
        {
            EnsureOutdoors();
            return;
        }

        d.Day = day;
        d.TalksToday.Clear();
        d.GiftsToday.Clear();
        d.DoneToday.Clear();
        d.CraftToday.Clear();
        d.ParcelsToday = 0;
        d.Soaked = 0;
        d.QuizStep = d.QuizHits = 0;

        var r = DayRandom(0x7031);

        // Los recados que están en marcha se quedan hasta que los acabe; los demás son nuevos cada día.
        d.Errands.RemoveAll(e => e.State is ErrandState.Offered or ErrandState.Done);
        var busy = d.Errands.Select(e => e.Neighbor).ToHashSet();

        // Cada día, recados de clases distintas.
        var kinds = new Queue<ErrandKind>(Enum.GetValues<ErrandKind>().Where(k => d.Errands.All(e => e.Kind != k)).OrderBy(_ => r.Next()));
        foreach (var nb in OrderCatalog.Neighbors.Where(n => !busy.Contains(n.Id)).OrderBy(_ => r.Next()).Take(Math.Max(0, TownCatalog.ErrandsPerDay - busy.Count)).ToList())
            d.Errands.Add(MakeErrand(nb.Id, kinds.Dequeue(), r));

        d.Pickups.Clear();
        AddPickups(TownCatalog.BasePickups + (d.Works.Count / 2), r);
        EnsureOutdoors();
        sim.Touch();
    }

    private bool swept;

    /// <summary>Se ha cargado otra partida: hay que volver a mirar su plano.</summary>
    internal void Reloaded() => swept = false;

    /// <summary>Aparta lo que está en el suelo donde ahora hay algo construido.</summary>
    private void ClearBuried()
    {
        var d = Data;
        foreach (var p in d.Pickups.Where(p => !p.Taken && !TownMap.Free(p.X, p.Y, d.Works)))
            (p.X, p.Y) = Spot(p.At);
        foreach (var s in d.Errands.Where(e => e.Kind != ErrandKind.Hide).SelectMany(e => e.Spots).Concat(d.Digs).Concat(d.Fluffs).Concat(CaseSpots).Concat(d.Stories.Values.SelectMany(s => s.Spots)).Where(s => !s.Done && !TownMap.Free(s.X, s.Y, d.Works)))
            (s.X, s.Y) = Spot(s.At);

        (float, float) Spot(Vector2 from)
        {
            var q = TownMap.Nearest(from, d.Works);
            return (q.X, q.Y);
        }
    }

    private Random DayRandom(int salt) => new(int.Parse((Data.Day ?? DailyCatalog.GameDay(sim.Now)).Replace("-", string.Empty), System.Globalization.CultureInfo.InvariantCulture) ^ salt ^ (sim.Profile.Generation * 6151));

    private void AddPickups(int count, Random r, string? only = null)
    {
        var d = Data;
        var zones = only != null ? new[] { only } : TownMap.OpenZones(d.Works).ToArray();

        // Lo fijo del día: de todo un poco en el pueblo y, con la playa abierta, una concha.
        var sure = new Queue<string>(only == null ? TownCatalog.DailyPickups.OrderBy(_ => r.Next()) : Array.Empty<string>());
        var shell = only == null && zones.Contains("beach");
        for (var i = 0; i < count; i++)
        {
            // Con la colina o la playa abiertas, una parte sale allí.
            var zone = i == 3 && shell ? "beach" : i % 4 == 3 ? zones[r.Next(zones.Length)] : zones[0];
            var at = TownMap.RandomSpot(r, d.Works, Taken(), zone);
            var roll = r.NextDouble();
            var kind = zone switch
            {
                "beach" when i == 3 && shell => "shell",
                "town" when sure.Count > 0 => sure.Dequeue(),
                "beach" => roll < 0.7 ? "shell" : roll < 0.88 ? "stone" : "feather",
                "hill" => roll < 0.4 ? "stone" : roll < 0.65 ? "feather" : roll < 0.85 ? "branch" : "flower",
                _ => roll < 0.32 ? "branch" : roll < 0.6 ? "stone" : roll < 0.82 ? "flower" : "feather",
            };
            d.Pickups.Add(new TownPickup { Kind = kind, X = at.X, Y = at.Y });
        }
    }

    /// <summary>Sitios donde ya hay algo en el suelo.</summary>
    private List<Vector2> Taken() => Data.Pickups.Where(p => !p.Taken).Select(p => p.At)
        .Concat(Data.Errands.SelectMany(e => e.Spots).Concat(CaseSpots).Where(s => !s.Done).Select(s => s.At))
        .Concat(Data.Stories.Values.SelectMany(s => s.Spots).Where(s => !s.Done).Select(s => s.At)).ToList();

    private IEnumerable<TownPoint> CaseSpots => Data.Case?.Clues.Where(c => c.Spot != null && !c.Found).Select(c => c.Spot!) ?? Array.Empty<TownPoint>();

    /// <summary>Un sitio libre a un lado de la puerta de un edificio.</summary>
    private TownPoint PlaceSpot(string building, int side)
    {
        var at = TownMap.Nearest(TownMap.Building(building)!.Door + new Vector2(side * 58, 16), Data.Works);
        return new TownPoint { X = at.X, Y = at.Y };
    }

    private List<TownPoint> Scatter(int count, Random r)
    {
        var taken = Taken();
        var spots = new List<TownPoint>();
        for (var i = 0; i < count; i++)
        {
            var at = TownMap.RandomSpot(r, Data.Works, taken, apart: 150);
            taken.Add(at);
            spots.Add(new TownPoint { X = at.X, Y = at.Y });
        }

        return spots;
    }

    /// <summary>Recoge algo del suelo. Devuelve lo que era.</summary>
    public string? Pick(int index)
    {
        var d = Data;
        if (index < 0 || index >= d.Pickups.Count || d.Pickups[index] is not { Taken: false } p)
            return null;
        p.Taken = true;
        d.Pocket[p.Kind] = d.Pocket.GetValueOrDefault(p.Kind) + 1;
        d.Picked++;
        sim.Touch();
        return p.Kind;
    }

    // ---------------- Cariño ----------------

    public int Bond(string neighbor) => Data.Bond.GetValueOrDefault(neighbor);

    public int Hearts(string neighbor) => TownCatalog.HeartsOf(Bond(neighbor));

    /// <summary>De 0 a 1: lo que lleva hacia el corazón siguiente.</summary>
    public float ToNextHeart(string neighbor)
    {
        var h = Hearts(neighbor);
        if (h >= TownCatalog.MaxHearts)
            return 1;
        var from = h == 0 ? 0 : TownCatalog.HeartAt[h - 1];
        return Math.Clamp((Bond(neighbor) - from) / (float)(TownCatalog.HeartAt[h] - from), 0, 1);
    }

    public void AddBond(string neighbor, int points)
    {
        var d = Data;
        d.Bond[neighbor] = Math.Clamp(Bond(neighbor) + points, 0, 9999);
        var now = Hearts(neighbor);
        for (var h = d.Hearts.GetValueOrDefault(neighbor) + 1; h <= now; h++)
        {
            // Cada corazón nuevo trae un detalle; el último, además, su foto dedicada (es un logro).
            d.Hearts[neighbor] = h;
            var (nuts, stamps) = TownCatalog.HeartPay(h);
            Pay(nuts, stamps);
            Tell(new TownNews(h == TownCatalog.MaxHearts ? "heart_max" : "heart", neighbor, nuts, stamps, h));
        }

        // Al hacerse buenos amigos, un regalo suyo (una sola vez).
        if (now >= TownCatalog.FriendHearts && d.FriendGifts.Add(neighbor))
        {
            var gift = TownCatalog.FriendGift(neighbor);
            sim.Profile.Pantry[gift] = sim.PantryCount(gift) + TownCatalog.FriendGiftCount;
            Tell(new TownNews("heart_gift", neighbor, Amount: TownCatalog.FriendGiftCount, Item: gift));
        }

        sim.Touch();
    }

    /// <summary>Cariño por usar la fragua o donar al museo: suma hasta un tope al día.</summary>
    private void AddCraftBond(string neighbor, int points)
    {
        EnsureDay();
        var today = Data.CraftToday.GetValueOrDefault(neighbor);
        points = Math.Min(points, TownCatalog.CraftBondPerDay - today);
        if (points <= 0)
            return;
        Data.CraftToday[neighbor] = today + points;
        AddBond(neighbor, points);
    }

    /// <summary>Pasa el cariño de cuando había cinco corazones a los diez de ahora: se conservan los corazones y lo que se llevaba hacia el siguiente.</summary>
    private static void Rescale(TownData d)
    {
        d.BondScale = 2;
        var (old, now) = (TownCatalog.OldHeartAt, TownCatalog.HeartAt);
        foreach (var (who, points) in d.Bond.ToList())
        {
            var h = old.Count(p => points >= p);
            var from = h == 0 ? 0 : old[h - 1];
            var part = h < old.Length ? (points - from) / (float)(old[h] - from) : Math.Min(0.9f, (points - from) / 300f);
            var low = h == 0 ? 0 : now[h - 1];
            d.Bond[who] = Math.Min(now[h] - 1, low + (int)(part * (now[h] - low)));
        }
    }

    /// <summary>Saluda a un vecino. La primera vez del día suma cariño.</summary>
    public bool Greet(string neighbor)
    {
        EnsureDay();
        var d = Data;
        var first = !d.TalksToday.ContainsKey(neighbor);
        if (first)
        {
            d.TalksToday[neighbor] = 0;
            d.Talks++;
            sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 2);
            AddBond(neighbor, TownCatalog.TalkBond);
        }

        return first;
    }

    /// <summary>Han tenido una charla: las tres primeras del día con cada vecino suman cariño.</summary>
    public void Chatted(string neighbor, string? charla)
    {
        var d = Data;
        var n = d.TalksToday.GetValueOrDefault(neighbor);
        d.TalksToday[neighbor] = n + 1;
        d.Talks++;
        if (charla != null)
            d.Heard.Add(neighbor + ":" + charla);
        if (n < 3)
            AddBond(neighbor, TownCatalog.ChatBond);
        sim.Touch();
    }

    // ---------------- Regalos ----------------

    /// <summary>Lo que se le puede regalar a alguien: comida, cosechas, peces, bichos, tesoros y lo recogido por el pueblo.</summary>
    public List<GiftOption> GiftOptions()
    {
        var list = new List<GiftOption>();
        foreach (var (id, n) in sim.Profile.Pantry.Where(p => p.Value > 0 && p.Key != "medicine"))
        {
            var item = Catalog.Get(id);
            if (item != null)
                list.Add(new GiftOption(item.Homemade ? "dish" : item.Sweet ? "sweet" : "food", id, id, n));
        }

        foreach (var (key, n) in sim.Garden.Data.Basket.Where(p => p.Value > 0))
            list.Add(new GiftOption("crop", GardenCatalog.ParseKey(key).Crop, key, n));
        foreach (var (id, n) in Data.Pocket.Where(p => p.Value > 0))
            list.Add(new GiftOption(id == "flower" ? "flower" : "pocket", id, id, n));
        foreach (var (key, _) in sim.Lake.Data.Bag.Where(p => p.Value > 0))
        {
            if (sim.Lake.Sellable(key) is > 0 and var n)
                list.Add(new GiftOption("fish", LakeCatalog.ItemPrefix + LakeCatalog.ParseKey(key).Fish, key, n));
        }

        foreach (var (key, _) in sim.Woods.Data.Box.Where(p => p.Value > 0))
        {
            if (sim.Woods.Sellable(key) is > 0 and var n)
                list.Add(new GiftOption("bug", LakeCatalog.ParseKey(key).Fish, key, n));
        }

        foreach (var (id, n) in sim.Adventure.Data.Treasures.Where(p => p.Value > 0))
            list.Add(new GiftOption("treasure", id, id, n));
        return list;
    }

    public bool Gifted(string neighbor) => Data.GiftsToday.Contains(neighbor);

    /// <summary>Le regala una unidad (una vez al día a cada vecino). Devuelve cuánto le ha gustado, o nulo si no se puede.</summary>
    public GiftTaste? Give(string neighbor, GiftOption gift)
    {
        EnsureDay();
        if (Gifted(neighbor) || !Spend(gift))
            return null;
        var taste = TownCatalog.Taste(neighbor, gift.Item, gift.Kind);
        Data.GiftsToday.Add(neighbor);
        Data.Gifts++;
        AddBond(neighbor, TownCatalog.GiftBond(taste));
        return taste;
    }

    private bool Spend(GiftOption g)
    {
        static bool Take(Dictionary<string, int> from, string key)
        {
            if (from.GetValueOrDefault(key) <= 0)
                return false;
            if (--from[key] <= 0)
                from.Remove(key);
            return true;
        }

        return g.Kind switch
        {
            "crop" => Take(sim.Garden.Data.Basket, g.Key),
            "fish" => Take(sim.Lake.Data.Bag, g.Key),
            "bug" => Take(sim.Woods.Data.Box, g.Key),
            "treasure" => Take(sim.Adventure.Data.Treasures, g.Key),
            "pocket" or "flower" => Take(Data.Pocket, g.Key),
            _ => Take(sim.Profile.Pantry, g.Key),
        };
    }

    // ---------------- Obras ----------------

    public bool WorkUnlocked(WorkDef w) => w.After == null || Has(w.After);

    public bool CanBuild(WorkDef w) => !Has(w.Id) && WorkUnlocked(w) && sim.Profile.Nuts >= w.Nuts && w.Needs.All(n => Data.Pocket.GetValueOrDefault(n.Item) >= n.Count);

    public bool Build(string id)
    {
        if (TownCatalog.Work(id) is not { } w || !CanBuild(w))
            return false;
        var d = Data;
        sim.Profile.Nuts -= w.Nuts;
        foreach (var (item, count) in w.Needs)
        {
            d.Pocket[item] -= count;
            if (d.Pocket[item] <= 0)
                d.Pocket.Remove(item);
        }

        d.Works.Add(w.Id);

        // Al abrir una zona aparecen cosas en ella el mismo día. Y si algo ha quedado debajo de la obra, se aparta.
        if (w.Id is "bridge" or "stairs")
            AddPickups(5, rng, w.Id == "bridge" ? "beach" : "hill");
        ClearBuried();
        var here = TownMap.Nearest(new Vector2(d.X, d.Y), d.Works);
        (d.X, d.Y) = (here.X, here.Y);
        Pay(0, 2);
        Tell(new TownNews("work", null, 0, 2, 0, w.Id));
        AddBond("moppo", 15);
        return true;
    }

    /// <summary>Llena el bolsillo con lo que falte para todas las obras por hacer. Devuelve las nueces que faltarían.</summary>
    public int StockForWorks()
    {
        var left = TownCatalog.Works.Where(w => !Has(w.Id)).ToList();
        foreach (var need in left.SelectMany(w => w.Needs).GroupBy(n => n.Item))
            Data.Pocket[need.Key] = Math.Max(Data.Pocket.GetValueOrDefault(need.Key), need.Sum(n => n.Count));
        return Math.Max(0, left.Sum(w => w.Nuts) - sim.Profile.Nuts);
    }

    // ---------------- Avisos ----------------

    /// <summary>Vecinos que tienen algo que decir: un recado nuevo o hecho, o su historia.</summary>
    public int Waiting
    {
        get
        {
            if (!sim.Pet.Created || sim.IsEgg)
                return 0;
            EnsureDay();
            return OrderCatalog.Neighbors.Count(n => Mark(n.Id) is '?');
        }
    }

    /// <summary>Lo que lleva encima de la cabeza: «?» para entregar algo ya hecho, «!» si quiere pedir algo, nada si no.</summary>
    public char? Mark(string neighbor)
    {
        if (neighbor is TownMap.Stallkeeper or SeaCatalog.Nurse)
            return null;
        if (neighbor == SeaCatalog.Sailor)
            return !sim.Sea.Open ? null : sim.Sea.Waiting > 0 ? '?' : !sim.Sea.Data.Met.Contains(neighbor) || (sim.Sea.NextPart is { } part && sim.Sea.HasAll(part.Needs)) ? '!' : null;
        var tales = TalesOf(neighbor).ToList();
        if (ErrandOf(neighbor) is { State: ErrandState.Ready } || tales.Any(id => StoryOf(id).Active && StoryDone(id)) || (CaseVictim == neighbor && CaseReady))
            return '?';
        if (ErrandOf(neighbor) is { State: ErrandState.Offered } || tales.Any(StoryReady) || (CaseVictim == neighbor && Data.Case is { Active: false }))
            return '!';
        return null;
    }
}
