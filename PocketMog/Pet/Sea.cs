using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>El puerto y la barca en la partida guardada.</summary>
public sealed class SeaData
{
    /// <summary>Partes de la barca ya hechas (casco, mástil, vela y timón).</summary>
    public int Built { get; set; }

    /// <summary>Mejoras que ha hecho el marinero: cuál → nivel.</summary>
    public Dictionary<string, int> Upgrades { get; set; } = new();

    /// <summary>Adornos comprados y el puesto en cada sitio.</summary>
    public HashSet<string> Decor { get; set; } = new();

    public Dictionary<string, string> Wearing { get; set; } = new();

    /// <summary>Día en que se compró el último cesto y cuántos van.</summary>
    public string? BasketDay { get; set; }

    public int Baskets { get; set; }

    /// <summary>Lo que pide hoy el marinero.</summary>
    public string? RequestDay { get; set; }

    public List<SeaRequest> Requests { get; set; } = new();

    public int RequestsDone { get; set; }

    /// <summary>Álbum de alta mar: especie → récord.</summary>
    public Dictionary<string, FishRecord> Album { get; set; } = new();

    /// <summary>Lo que va en la bodega durante un viaje; si se corta el viaje, la barca vuelve sola con ello.</summary>
    public Dictionary<string, int> Aboard { get; set; } = new();

    public int Trips { get; set; }

    public int Caught { get; set; }

    /// <summary>Piezas sacadas con arpón, y de ellas, las grandes.</summary>
    public int Harpooned { get; set; }

    public int Bigs { get; set; }

    /// <summary>Piezas sacadas con tormenta.</summary>
    public int InStorm { get; set; }

    public int PiratesBeaten { get; set; }

    public int Surrendered { get; set; }

    public int Wrecks { get; set; }

    public double Kilos { get; set; }

    /// <summary>Nueces que ha pagado el marinero.</summary>
    public int Earned { get; set; }

    /// <summary>Última cura de la enfermera y cuántas van.</summary>
    public DateTime? HealedAt { get; set; }

    public int Heals { get; set; }

    /// <summary>Ya se han presentado el marinero y la enfermera.</summary>
    public HashSet<string> Met { get; set; } = new();
}

/// <summary>Un pedido del marinero.</summary>
public sealed class SeaRequest
{
    public string Fish { get; set; } = string.Empty;

    public int Count { get; set; }

    public FishQuality Min { get; set; }

    public int Nuts { get; set; }

    public int Stamps { get; set; }

    public string Material { get; set; } = string.Empty;

    public int Amount { get; set; }

    public bool Done { get; set; }
}

/// <summary>Una parte de la barca, con lo que hace falta para hacerla.</summary>
public sealed record BoatPart(string Id, (string Item, int Count)[] Needs)
{
    public string NameKey => "sea.part." + Id;
}

/// <summary>Una mejora de la barca, de tres niveles.</summary>
public sealed record BoatUpgrade(string Id, string MainItem, string SideItem)
{
    public string NameKey => "sea.up." + Id;
}

/// <summary>Un adorno de la barca. Sin precio ni logro, viene con ella.</summary>
public sealed record BoatDecor(string Id, string Slot, int Price)
{
    /// <summary>Logro que lo da (nulo: se compra).</summary>
    public string? Achievement { get; init; }

    /// <summary>Viene puesto de serie.</summary>
    public bool Free => Price == 0 && Achievement == null;

    public string NameKey => "sea.d." + Id;
}

public static partial class SeaCatalog
{
    public const string Sailor = "barbamog";
    public const string Nurse = "nacarina";

    /// <summary>Corazones con el marinero para que abra su cabaña.</summary>
    public const int CabinHearts = 3;

    /// <summary>Sellos que cuesta el cesto del día, y cuántas cosas trae.</summary>
    public const int BasketStamps = 2;
    public const int BasketMin = 4;
    public const int BasketMax = 6;

    /// <summary>Lo que cobra la enfermera y cada cuánto puede curar.</summary>
    public const int HealNuts = 25;
    public const int HealMinutes = 15;

    /// <summary>La caña, más lenta, saca más piezas raras; el arpón es rápido, pero las estropea un poco.</summary>
    public const float RodRare = 1.6f;
    public const float HarpoonCare = 0.6f;

    public const float TripEnergy = 6;
    public const float CatchEnergy = 3;
    public const float MissEnergy = 1;
    public const float BigEnergy = 12;

    /// <summary>Energía y salud para zarpar.</summary>
    public const float MinEnergy = 20;
    public const float MinHealth = 30;

    /// <summary>Salud que se pierde al volver heridos (nunca baja de <see cref="HurtFloor"/>).</summary>
    public const float HurtHealth = 35;
    public const float HurtFloor = 12;

    public const int MaxUpgrade = 3;

    public static readonly BoatPart[] Parts =
    {
        new("hull", new[] { ("branch", 16), ("stone", 4) }),
        new("mast", new[] { ("branch", 10), ("feather", 4) }),
        new("sail", new[] { ("feather", 12), ("shell", 4) }),
        new("rudder", new[] { ("stone", 10), ("shell", 8), ("branch", 4) }),
    };

    public static readonly BoatUpgrade[] Upgrades =
    {
        new("sails", "feather", "branch"),
        new("hull", "branch", "stone"),
        new("hold", "branch", "shell"),
        new("harpoon", "stone", "feather"),
        new("lantern", "shell", "stone"),
        new("anchor", "stone", "shell"),
    };

    /// <summary>Lo que cuesta subir al nivel <paramref name="level"/> (1 a 3): nueces, cosas y corazones con el marinero.</summary>
    public static (int Nuts, int Main, int Side, int Hearts) UpgradeCost(int level) => level switch { 1 => (120, 6, 3, 0), 2 => (350, 10, 6, 2), _ => (800, 16, 10, 4) };

    public static readonly string[] Slots = { "paint", "sail", "figure", "flag", "light", "deck" };

    public static readonly BoatDecor[] Decor =
    {
        new("paint_oak", "paint", 0),
        new("paint_coral", "paint", 60),
        new("paint_ocean", "paint", 60),
        new("paint_mint", "paint", 80),
        new("paint_night", "paint", 160),
        new("paint_pompom", "paint", 0) { Achievement = "sea_trip_10" },
        new("paint_gold", "paint", 0) { Achievement = "sea_album_all" },
        new("sail_plain", "sail", 0),
        new("sail_stripes", "sail", 80),
        new("sail_moogle", "sail", 150),
        new("sail_stars", "sail", 180),
        new("sail_pirate", "sail", 0) { Achievement = "sea_pirates_1" },
        new("sail_rainbow", "sail", 0) { Achievement = "sea_big_10" },
        new("figure_none", "figure", 0),
        new("figure_pompom", "figure", 90),
        new("figure_fish", "figure", 120),
        new("figure_paissa", "figure", 0) { Achievement = "sea_heal_5" },
        new("figure_mermaid", "figure", 280),
        new("figure_dragon", "figure", 0) { Achievement = "sea_legends" },
        new("flag_red", "flag", 0),
        new("flag_kupo", "flag", 50),
        new("flag_anchor", "flag", 50),
        new("flag_skull", "flag", 0) { Achievement = "sea_pirates_5" },
        new("light_none", "light", 0),
        new("light_lantern", "light", 70),
        new("light_fireflies", "light", 180),
        new("light_storm", "light", 0) { Achievement = "sea_storm_15" },
        new("deck_none", "deck", 0),
        new("deck_barrel", "deck", 40),
        new("deck_flowers", "deck", 70),
        new("deck_gull", "deck", 140),
        new("deck_palm", "deck", 160),
        new("deck_chest", "deck", 0) { Achievement = "sea_request_20" },
    };

    public static BoatDecor? DecorOf(string? id) => Decor.FirstOrDefault(d => d.Id == id);

    /// <summary>El adorno que da ese logro (nulo: ninguno).</summary>
    public static BoatDecor? DecorFrom(string achievement) => Decor.FirstOrDefault(d => d.Achievement == achievement);

    /// <summary>Piezas que caben en la bodega y golpes que aguanta el casco, según la mejora.</summary>
    public static int Room(int level) => level switch { 0 => 8, 1 => 12, 2 => 16, _ => 22 };

    public static int Guard(int level) => 3 + level;

    public static int Damage(int level) => level switch { 0 or 1 => 1, 2 => 2, _ => 3 };

    public static float Reload(int level) => level switch { 0 => 1.25f, 1 => 0.95f, 2 => 0.85f, _ => 0.7f };

    /// <summary>Lo que se mueve la barca con la mejora del ancla.</summary>
    public static float Sway(int level) => level switch { 0 => 1, 1 => 0.75f, 2 => 0.52f, _ => 0.32f };

    /// <summary>Lo que ayuda el farol a que se acerque lo raro.</summary>
    public static float Rare(int level) => 1 + (level * 0.2f);
}

/// <summary>Con qué aspecto va la barca (para dibujarla).</summary>
public sealed record BoatLook(string Paint, string Sail, string Figure, string Flag, string Light, string Deck)
{
    public static readonly BoatLook Plain = new("paint_oak", "sail_plain", "figure_none", "flag_red", "light_none", "deck_none");

    public BoatLook With(BoatDecor d) => d.Slot switch
    {
        "paint" => this with { Paint = d.Id },
        "sail" => this with { Sail = d.Id },
        "figure" => this with { Figure = d.Id },
        "flag" => this with { Flag = d.Id },
        "light" => this with { Light = d.Id },
        _ => this with { Deck = d.Id },
    };
}

public enum SeaResult
{
    Ok,
    Egg,
    Away,
    Asleep,
    Tired,
    Hurt,
    Closed,
    NoBoat,
    NoItem,
    NoNuts,
    NoStamps,
    NoHearts,
    Done,
}

/// <summary>El puerto: la barca, el marinero, la enfermera y lo que se trae de alta mar.</summary>
public sealed class SeaSim
{
    private readonly PetSim sim;
    private readonly Random rng;
    private bool sailing;

    public SeaSim(PetSim sim, Random rng)
    {
        this.sim = sim;
        this.rng = rng;
    }

    /// <summary>Se corta el viaje sin más: lo que iba en la bodega vuelve solo a la nevera.</summary>
    internal void Moor() => sailing = false;

    public SeaData Data
    {
        get
        {
            var d = sim.Profile.Sea ??= new();
            if (!sailing && d.Aboard.Count > 0)
            {
                // El viaje se quedó a medias (se cerró el juego): la barca ha vuelto sola con lo pescado.
                foreach (var (key, n) in d.Aboard)
                    sim.Lake.Data.Bag[key] = sim.Lake.Data.Bag.GetValueOrDefault(key) + n;
                d.Aboard.Clear();
            }

            return d;
        }
    }

    /// <summary>El puerto está abierto: hay puente a la playa.</summary>
    public bool Open => sim.Town.Has("bridge");

    public bool Ready => Data.Built >= SeaCatalog.Parts.Length;

    public int Level(string upgrade) => Data.Upgrades.GetValueOrDefault(upgrade);

    private Dictionary<string, int> Pocket => sim.Town.Data.Pocket;

    private int Hearts => sim.Town.Hearts(SeaCatalog.Sailor);

    // ---------------- La barca ----------------

    /// <summary>La parte que toca hacer (nulo: está entera).</summary>
    public BoatPart? NextPart => Ready ? null : SeaCatalog.Parts[Data.Built];

    public bool HasAll(IEnumerable<(string Item, int Count)> needs) => needs.All(n => Pocket.GetValueOrDefault(n.Item) >= n.Count);

    private bool PayNuts(int nuts)
    {
        if (sim.Profile.Nuts < nuts)
            return false;
        sim.Profile.Nuts -= nuts;
        return true;
    }

    private void Spend(IEnumerable<(string Item, int Count)> needs)
    {
        foreach (var (item, count) in needs)
            Pocket[item] = Math.Max(0, Pocket.GetValueOrDefault(item) - count);
    }

    /// <summary>Llena el bolsillo con lo que falte para acabar la barca. Falso si ya está entera.</summary>
    public bool StockForBoat()
    {
        foreach (var need in SeaCatalog.Parts.Skip(Data.Built).SelectMany(p => p.Needs).GroupBy(n => n.Item))
            Pocket[need.Key] = Math.Max(Pocket.GetValueOrDefault(need.Key), need.Sum(n => n.Count));
        return !Ready;
    }

    public SeaResult BuildNext()
    {
        if (!Open)
            return SeaResult.Closed;
        if (NextPart is not { } part)
            return SeaResult.Done;
        if (!HasAll(part.Needs))
            return SeaResult.NoItem;
        Spend(part.Needs);
        Data.Built++;
        sim.Town.AddBond(SeaCatalog.Sailor, 12);
        sim.Touch();
        return SeaResult.Ok;
    }

    public (string Item, int Count)[] UpgradeNeeds(BoatUpgrade u, int level)
    {
        var (_, main, side, _) = SeaCatalog.UpgradeCost(level);
        return new[] { (u.MainItem, main), (u.SideItem, side) };
    }

    public SeaResult CanUpgrade(BoatUpgrade u)
    {
        var next = Level(u.Id) + 1;
        if (!Ready)
            return SeaResult.NoBoat;
        if (next > SeaCatalog.MaxUpgrade)
            return SeaResult.Done;
        var cost = SeaCatalog.UpgradeCost(next);
        return Hearts < cost.Hearts ? SeaResult.NoHearts : !HasAll(UpgradeNeeds(u, next)) ? SeaResult.NoItem : sim.Profile.Nuts < cost.Nuts ? SeaResult.NoNuts : SeaResult.Ok;
    }

    public SeaResult Upgrade(BoatUpgrade u)
    {
        var can = CanUpgrade(u);
        if (can != SeaResult.Ok)
            return can;
        var next = Level(u.Id) + 1;
        if (!PayNuts(SeaCatalog.UpgradeCost(next).Nuts))
            return SeaResult.NoNuts;
        Spend(UpgradeNeeds(u, next));
        Data.Upgrades[u.Id] = next;
        sim.Town.AddBond(SeaCatalog.Sailor, 8);
        sim.Touch();
        return SeaResult.Ok;
    }

    // ---------------- Adornos ----------------

    public bool Owns(BoatDecor d) => d.Free || Data.Decor.Contains(d.Id) || (d.Achievement != null && sim.Profile.Achievements.ContainsKey(d.Achievement));

    public BoatDecor Worn(string slot)
        => SeaCatalog.DecorOf(Data.Wearing.GetValueOrDefault(slot)) is { } d && Owns(d) ? d : SeaCatalog.Decor.First(x => x.Slot == slot && x.Free);

    public BoatLook Look => new(Worn("paint").Id, Worn("sail").Id, Worn("figure").Id, Worn("flag").Id, Worn("light").Id, Worn("deck").Id);

    public SeaResult BuyDecor(BoatDecor d)
    {
        if (Owns(d) || d.Price <= 0)
            return SeaResult.Done;
        if (!PayNuts(d.Price))
            return SeaResult.NoNuts;
        Data.Decor.Add(d.Id);
        Data.Wearing[d.Slot] = d.Id;
        sim.Touch();
        return SeaResult.Ok;
    }

    public void Wear(BoatDecor d)
    {
        if (!Owns(d))
            return;
        Data.Wearing[d.Slot] = d.Id;
        sim.Touch();
    }

    // ---------------- El cesto del día ----------------

    public bool BasketReady => Data.BasketDay != DailyCatalog.GameDay(sim.Now);

    /// <summary>Compra el cesto: de 4 a 6 cosas al azar, con algo más de lo que falte para la barca.</summary>
    public List<(string Item, int Count)>? BuyBasket()
    {
        if (!BasketReady || !Open || sim.Profile.Stamps < SeaCatalog.BasketStamps)
            return null;
        sim.Profile.Stamps -= SeaCatalog.BasketStamps;
        sim.Profile.StampsSpent += SeaCatalog.BasketStamps;
        Data.BasketDay = DailyCatalog.GameDay(sim.Now);
        Data.Baskets++;
        var got = new Dictionary<string, int>();
        var count = rng.Next(SeaCatalog.BasketMin, SeaCatalog.BasketMax + 1);
        for (var i = 0; i < count; i++)
        {
            var kind = RollMaterial();
            got[kind] = got.GetValueOrDefault(kind) + 1;
        }

        foreach (var (kind, n) in got)
            Pocket[kind] = Pocket.GetValueOrDefault(kind) + n;
        sim.Touch();
        return got.Select(g => (g.Key, g.Value)).ToList();
    }

    private string RollMaterial()
    {
        // Ramas y piedras, lo más corriente; la flor es la que menos falta hace en un puerto.
        var roll = rng.NextDouble();
        return roll < 0.28 ? "branch" : roll < 0.52 ? "stone" : roll < 0.74 ? "shell" : roll < 0.93 ? "feather" : "flower";
    }

    // ---------------- Los pedidos del marinero ----------------

    public const int RequestsPerDay = 3;

    public List<SeaRequest> Requests
    {
        get
        {
            var d = Data;
            var day = DailyCatalog.GameDay(sim.Now);
            if (!Ready)
                return d.Requests;
            if (d.RequestDay == day && d.Requests.Count > 0)
                return d.Requests;
            d.RequestDay = day;
            d.Requests.Clear();
            var r = new Random(int.Parse(day.Replace("-", string.Empty), System.Globalization.CultureInfo.InvariantCulture) ^ 0x5ea1 ^ (sim.Profile.Generation * 4201));
            var zones = SeaCatalog.Zones.Where(z => z.Sails <= Level("sails")).Select(z => z.Id).ToList();

            // Nada que pida tormenta: no se puede encargar. La tercera, si ya se ha cazado alguna grande, puede ser una de ellas.
            var easy = SeaCatalog.Fish.Where(f => zones.Contains(f.Zone) && f.Hp <= 1 && f.Rarity <= FishRarity.Uncommon && f.Sky != FishSky.Storm).OrderBy(_ => r.Next()).ToList();
            var hard = SeaCatalog.Fish.Where(f => zones.Contains(f.Zone) && f.Sky != FishSky.Storm && f.Rarity == FishRarity.Rare && (f.Hp <= 1 || d.Bigs > 0)).OrderBy(_ => r.Next()).ToList();
            var picks = easy.Take(RequestsPerDay - 1).Concat(hard.Take(1)).ToList();
            foreach (var f in picks)
            {
                var count = f.Rarity switch { FishRarity.Common => 2 + r.Next(2), FishRarity.Uncommon => 1 + r.Next(2), _ => 1 };
                var min = f.Rarity != FishRarity.Rare && r.NextDouble() < 0.3 ? FishQuality.Silver : FishQuality.Bronze;
                d.Requests.Add(new SeaRequest
                {
                    Fish = f.Id,
                    Count = count,
                    Min = min,
                    Nuts = (int)Math.Round((f.Price * count * 1.9 * (min == FishQuality.Silver ? 1.4 : 1)) + 15),
                    Stamps = f.Rarity == FishRarity.Rare ? 1 : 0,
                    Material = new[] { "branch", "stone", "feather", "shell" }[r.Next(4)],
                    Amount = f.Rarity == FishRarity.Rare ? 4 : 2,
                });
            }

            sim.Touch();
            return d.Requests;
        }
    }

    public int HaveFor(SeaRequest r) => sim.Lake.Have(LakeCatalog.ItemPrefix + r.Fish, r.Min);

    public bool CanDeliver(SeaRequest r) => !r.Done && HaveFor(r) >= r.Count;

    /// <summary>Pedidos que ya se pueden entregar (para los avisos).</summary>
    public int Waiting => Open && Ready ? Requests.Count(CanDeliver) : 0;

    public bool Deliver(SeaRequest r)
    {
        if (!CanDeliver(r))
            return false;
        sim.Lake.Use(LakeCatalog.ItemPrefix + r.Fish, r.Count, r.Min);
        r.Done = true;
        Data.RequestsDone++;
        Data.Earned += r.Nuts;
        sim.AddNuts(r.Nuts, quiet: true);
        if (r.Stamps > 0)
            sim.AddStamps(r.Stamps);
        Pocket[r.Material] = Pocket.GetValueOrDefault(r.Material) + r.Amount;
        sim.Town.AddBond(SeaCatalog.Sailor, 14);
        sim.Touch();
        return true;
    }

    // ---------------- Lo pescado ----------------

    /// <summary>Lo de alta mar que hay en la nevera.</summary>
    public IEnumerable<(string Key, FishDef Fish, FishQuality Quality, int Count)> Bag => sim.Lake.Data.Bag
        .Select(b => (b.Key, Parsed: LakeCatalog.ParseKey(b.Key), b.Value))
        .Where(b => SeaCatalog.Is(b.Parsed.Fish))
        .Select(b => (b.Key, SeaCatalog.Get(b.Parsed.Fish)!, b.Parsed.Quality, b.Value));

    /// <summary>Lo que se puede vender sin quitar lo que hace falta para los pedidos de hoy.</summary>
    public IEnumerable<(string Key, int Units)> Spare()
    {
        // Lo que hace falta hoy se aparta, primero lo que pide mejor calidad y siempre de peor a mejor.
        var keep = new Dictionary<string, int>();
        var needs = Requests.Where(r => !r.Done).Select(r => (r.Fish, r.Count, r.Min))
            .Concat(sim.Garden.TodayOrders.Where(o => !o.Done).SelectMany(o => o.Wants).Where(w => w.IsFish && LakeCatalog.OfItem(w.Item) != null).Select(w => (Fish: LakeCatalog.OfItem(w.Item)!.Id, w.Count, Min: (FishQuality)w.MinQuality)));
        var bag = Bag.OrderBy(b => b.Quality).ToList();
        foreach (var need in needs.OrderByDescending(n => n.Min).ToList())
        {
            var left = need.Count;
            foreach (var (key, fish, quality, count) in bag)
            {
                if (left <= 0)
                    break;
                if (fish.Id != need.Fish || quality < need.Min)
                    continue;
                var take = Math.Min(left, count - keep.GetValueOrDefault(key));
                keep[key] = keep.GetValueOrDefault(key) + take;
                left -= take;
            }
        }

        foreach (var (key, _, _, count) in bag)
        {
            var units = count - keep.GetValueOrDefault(key);
            if (units > 0)
                yield return (key, units);
        }
    }

    public int SpareValue => Spare().Sum(x => sim.Lake.Price(x.Key) * x.Units);

    public int SellSpare() => Spare().ToList().Sum(x => sim.Lake.Sell(x.Key, x.Units));

    public int Species => Data.Album.Count(a => a.Value is { Count: > 0 } && SeaCatalog.Is(a.Key));

    public FishRecord? RecordOf(string fish) => Data.Album.GetValueOrDefault(fish) is { Count: > 0 } r ? r : null;

    /// <summary>Apunta una pieza que acaba de subir a la barca.</summary>
    public FishCatch Note(FishDef f, float size, bool storm)
    {
        var d = Data;
        var got = sim.Lake.Measure(f, size);
        d.Album.TryGetValue(f.Id, out var r);
        got = got with { New = r is not { Count: > 0 }, Record = r is { Count: > 0 } && got.Cm > r.BestCm };
        if (r == null)
            d.Album[f.Id] = r = new FishRecord();
        r.Count++;
        r.BestCm = Math.Max(r.BestCm, got.Cm);
        r.BestKg = Math.Max(r.BestKg, got.Kg);
        r.Best = (FishQuality)Math.Max((int)r.Best, (int)got.Quality);
        d.Caught++;
        d.Kilos += got.Kg;
        if (f.Hp > 0)
            d.Harpooned++;
        if (f.Hp > 1)
            d.Bigs++;
        if (storm)
            d.InStorm++;
        var key = LakeCatalog.BagKey(f.Id, got.Quality);
        d.Aboard[key] = d.Aboard.GetValueOrDefault(key) + 1;
        Tire(f.Hp > 1 ? SeaCatalog.BigEnergy : SeaCatalog.CatchEnergy, f.Hp > 1 ? 4 : 1.5f);
        return got;
    }

    public void Tire(float energy, float happy)
    {
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(happy));
        sim.Touch();
    }

    // ---------------- Los viajes ----------------

    public SeaResult CanSail() => sim.IsEgg ? SeaResult.Egg
        : sim.Away ? SeaResult.Away
        : sim.Pet.Sleeping ? SeaResult.Asleep
        : !Open ? SeaResult.Closed
        : !Ready ? SeaResult.NoBoat
        : sim.Pet.Sick || sim.Pet.Health < SeaCatalog.MinHealth ? SeaResult.Hurt
        : sim.Pet.Energy < SeaCatalog.MinEnergy ? SeaResult.Tired
        : SeaResult.Ok;

    public SeaTrip? Sail(string zone)
    {
        if (CanSail() != SeaResult.Ok || SeaCatalog.Zone(zone).Sails > Level("sails"))
            return null;
        _ = Data;
        sailing = true;
        Data.Trips++;
        Tire(SeaCatalog.TripEnergy, 2);
        return new SeaTrip(rng, this, sim, SeaCatalog.Zone(zone).Id);
    }

    /// <summary>De vuelta en el puerto: lo que queda en la bodega pasa a la nevera; si se ha vuelto malherido, se nota.</summary>
    internal void Return(SeaTrip trip)
    {
        var d = Data;
        d.Aboard.Clear();
        foreach (var c in trip.Hold)
        {
            var key = LakeCatalog.BagKey(c.Fish.Id, c.Quality);
            sim.Lake.Data.Bag[key] = sim.Lake.Data.Bag.GetValueOrDefault(key) + 1;
        }

        foreach (var (kind, n) in trip.Booty)
            Pocket[kind] = Pocket.GetValueOrDefault(kind) + n;
        if (trip.BootyNuts > 0)
            sim.AddNuts(trip.BootyNuts, quiet: true);
        if (trip.BootyStamps > 0)
            sim.AddStamps(trip.BootyStamps);
        if (trip.Hurt)
        {
            sim.Pet.Health = Math.Max(Math.Min(sim.Pet.Health, SeaCatalog.HurtFloor), sim.Pet.Health - SeaCatalog.HurtHealth);
            sim.Pet.Happiness = Math.Max(0, sim.Pet.Happiness - 8);
        }

        sailing = false;
        sim.Touch();
    }

    /// <summary>Lo que va a bordo, para que no se pierda si se cierra el juego.</summary>
    internal void Store(IEnumerable<FishCatch> hold)
    {
        var d = Data;
        d.Aboard.Clear();
        foreach (var c in hold)
        {
            var key = LakeCatalog.BagKey(c.Fish.Id, c.Quality);
            d.Aboard[key] = d.Aboard.GetValueOrDefault(key) + 1;
        }
    }

    // ---------------- La enfermera ----------------

    /// <summary>Horas que faltan para que pueda volver a curar.</summary>
    public double HealWait => Data.HealedAt is { } at && at <= sim.Now ? Math.Clamp(SeaCatalog.HealMinutes - (sim.Now - at).TotalMinutes, 0, SeaCatalog.HealMinutes) / 60 : 0;

    /// <summary>Le hace falta que le curen.</summary>
    public bool NeedsHeal => sim.Pet.Sick || sim.Pet.Health < 99.5f || sim.Adventure.Data.Injury > 0;

    public SeaResult Heal()
    {
        if (!NeedsHeal)
            return SeaResult.Done;
        if (HealWait > 0)
            return SeaResult.Tired;
        if (!PayNuts(SeaCatalog.HealNuts))
            return SeaResult.NoNuts;
        sim.Pet.Sick = false;
        sim.Pet.Health = 100;
        sim.Adventure.CareInjury(1000);
        Data.HealedAt = sim.Now;
        Data.Heals++;
        sim.Touch();
        return SeaResult.Ok;
    }
}
