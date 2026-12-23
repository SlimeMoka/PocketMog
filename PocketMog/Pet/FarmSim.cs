using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Algo que ha pasado en la granja y hay que contar.</summary>
public readonly record struct FarmNews(string Key, string? What = null, int Amount = 0);

/// <summary>La granja: animales, campo grande, silo y tractor.</summary>
public sealed partial class FarmSim
{
    private readonly PetSim sim;
    private readonly Random rng;

    public FarmSim(PetSim sim, Random rng)
    {
        this.sim = sim;
        this.rng = rng;
    }

    public FarmData Data => sim.Profile.Farm;

    public Queue<FarmNews> News { get; } = new();

    // ---------------- Abrirla y su nivel ----------------

    /// <summary>Nivel del huerto que hace falta para abrirla.</summary>
    public static int GardenLevel => GardenCatalog.MaxLevel;

    public bool Open => Data.Open;

    public int Level => FarmCatalog.LevelFor(Data.Xp);

    private void Learn(int xp)
    {
        var before = Level;
        Data.Xp += xp;
        if (Level > before)
            News.Enqueue(new FarmNews("level", null, Level));
    }

    // ---------------- El tiempo ----------------

    /// <summary>Avanza hasta ahora, también lo que ha pasado con el juego cerrado.</summary>
    public void Update(DateTime now, bool raining)
    {
        var d = Data;
        if (!d.Open)
        {
            if (sim.Garden.Level < GardenLevel)
                return;
            d.Open = true;
            d.At = now;
            News.Enqueue(new FarmNews("open"));
            sim.Touch();
        }

        FixField();
        var day = DailyCatalog.GameDay(now);
        if (d.Day != day)
        {
            d.Day = day;
            d.CrowsToday = 0;
            d.TaskBeasts = d.Animals.Count;
            NewDay();
        }

        var hours = (float)(now - d.At).TotalHours;
        if (hours < 0 || d.At == default)
        {
            d.At = now;
            return;
        }

        if (hours < 1f / 3600)
            return;
        d.At = now;
        if (raining && hours < 0.1f)
        {
            foreach (var t in d.Field.Where(t => t.Ground == FarmGround.Sown))
                t.Wet = true;
        }

        foreach (var t in d.Field)
        {
            if (t.Ground == FarmGround.Sown && FarmCatalog.Crop(t.Crop) is { } c)
                t.Grown = Math.Min(c.Hours, t.Grown + (hours * (t.Wet ? 1 : FarmCatalog.DryGrowth)));
        }

        Feeding(hours);
        CheckLand();
        CheckSkins();
    }

    /// <summary>Los animales comen del comedero; mientras hay comida van haciendo lo suyo. Si se acaba, esperan: nunca enferman.</summary>
    private void Feeding(float hours)
    {
        var d = Data;
        if (d.Animals.Count == 0)
            return;
        var rate = d.Animals.Count * FarmCatalog.FeedPerDay / 24;
        var fed = Math.Min(hours, d.Trough / rate);
        d.Trough = Math.Max(0, d.Trough - (rate * hours));
        foreach (var a in d.Animals)
        {
            if (FarmCatalog.Beast(a.Kind) is not { } b)
                continue;
            a.Love = Math.Clamp(a.Love + (fed * 0.08f) - ((hours - fed) * 0.12f), 0, 100);
            if (a.Ready)
                continue;
            a.Made += fed;
            if (a.Made < b.Hours)
                continue;
            a.Made = 0;
            a.Ready = true;
        }
    }

    private void FixField()
    {
        var d = Data;
        var want = Rows * FarmCatalog.Columns;
        while (d.Field.Count < want)
            d.Field.Add(new FarmTile());
    }

    // ---------------- El campo ----------------

    public int Rows => FarmCatalog.StartRows + Data.RowsBought;

    public FarmTile? Tile(int col, int row)
    {
        if (col < 0 || row < 0 || col >= FarmCatalog.Columns || row >= Rows)
            return null;
        FixField();
        return Data.Field[(row * FarmCatalog.Columns) + col];
    }

    public static bool Ripe(FarmTile t) => t.Ground == FarmGround.Sown && FarmCatalog.Crop(t.Crop) is { } c && t.Grown >= c.Hours - 0.0001f;

    public int RipeTiles => Data.Open ? Data.Field.Count(Ripe) : 0;

    /// <summary>¿Hay algo que hacer ahí con esa herramienta? Nunca estropea lo que ya está hecho.</summary>
    public bool Needs(FarmTile t, FarmTool tool) => tool switch
    {
        FarmTool.Plow => t.Ground == FarmGround.Rest,
        FarmTool.Sow => t.Ground == FarmGround.Plowed,
        FarmTool.Water => t is { Ground: FarmGround.Sown, Wet: false } && !Ripe(t),
        FarmTool.Harvest => Ripe(t),
        _ => false,
    };

    /// <summary>Casillas que esperan esa faena.</summary>
    public int Left(FarmTool tool) => Data.Field.Count(t => Needs(t, tool));

    /// <summary>Energía que cuesta cada casilla, a pie o con el tractor.</summary>
    public float EnergyPerTile(bool driving) => driving ? FarmCatalog.EnergyFor(Part("engine")) : FarmCatalog.FootEnergy;

    public bool Rested => sim.Pet.Energy >= FarmCatalog.MinEnergy;

    /// <summary>Trabaja una casilla. Devuelve lo que sale: unidades cosechadas (o 1 si es otra faena); 0 si no se puede.</summary>
    public int Work(int col, int row, FarmTool tool, string? seed, bool driving)
    {
        if (Tile(col, row) is not { } t || !Needs(t, tool) || !Rested || sim.Away || sim.Pet.Sleeping)
            return 0;
        var made = 1;
        switch (tool)
        {
            case FarmTool.Plow:
                t.Ground = FarmGround.Plowed;
                break;
            case FarmTool.Sow:
                if (FarmCatalog.Crop(seed) is not { } c || Level < c.Level || sim.Profile.Nuts < c.Seed)
                    return 0;
                sim.Profile.Nuts -= c.Seed;
                (t.Ground, t.Crop, t.Grown, t.Wet) = (FarmGround.Sown, c.Id, 0, false);
                break;
            case FarmTool.Water:
                t.Wet = true;
                break;
            default:
                var crop = FarmCatalog.Crop(t.Crop)!;
                if (driving && rng.NextDouble() < TrailerLuck)
                    made = 2;
                Data.Silo[crop.Id] = Data.Silo.GetValueOrDefault(crop.Id) + made;
                Data.Harvested[crop.Id] = Data.Harvested.GetValueOrDefault(crop.Id) + made;
                Data.TilesHarvested++;
                (t.Ground, t.Crop, t.Grown, t.Wet) = (FarmGround.Rest, null, 0, false);

                // Los cultivos de más nivel enseñan algo más, y la buena carrocería también; así, llegar al máximo lleva unas semanas.
                Learn(1 + (rng.NextDouble() < crop.Level * 0.06 ? 1 : 0) + (driving && rng.NextDouble() < Part("body") * 0.1f * (1 + (crop.Level * 0.06f)) ? 1 : 0));
                break;
        }

        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - EnergyPerTile(driving));
        Did("tiles");
        if (driving)
            Did("drive");
        return made;
    }

    /// <summary>Espanta un cuervo de lo que está maduro. Paga una nuez los diez primeros del día.</summary>
    public bool Shoo()
    {
        if (Data.CrowsToday >= FarmCatalog.CrowsPaid)
            return false;
        Data.CrowsTotal++;
        Data.CrowsToday++;
        sim.AddNuts(1, quiet: true);
        return true;
    }

    public (int Nuts, int Level)? NextRow => Data.RowsBought < FarmCatalog.Rows.Length ? FarmCatalog.Rows[Data.RowsBought] : null;

    public bool BuyRow()
    {
        if (NextRow is not { } r || Level < r.Level || !Pay(r.Nuts))
            return false;
        Data.RowsBought++;
        FixField();
        sim.Touch();
        return true;
    }

    // ---------------- Los animales ----------------

    public int BeastRoom => FarmCatalog.Barns[Data.Barn].Beasts;

    public int TroughRoom => FarmCatalog.Barns[Data.Barn].Trough;

    /// <summary>Horas que aguanta el comedero (nulo si no hay animales).</summary>
    public float? TroughHours => Data.Animals.Count == 0 ? null : Data.Trough * 24 / (Data.Animals.Count * FarmCatalog.FeedPerDay);

    public (int Nuts, int Level, int Beasts, int Trough)? NextBarn => Data.Barn + 1 < FarmCatalog.Barns.Length ? FarmCatalog.Barns[Data.Barn + 1] : null;

    public bool BuyBarn()
    {
        if (NextBarn is not { } b || Level < b.Level || !Pay(b.Nuts))
            return false;
        Data.Barn++;
        sim.Touch();
        return true;
    }

    public FarmAnimal? BuyBeast(string kind, string name)
    {
        if (FarmCatalog.Beast(kind) is not { } b || Level < b.Level || Data.Animals.Count >= BeastRoom || !Pay(b.Price))
            return null;
        var a = new FarmAnimal { Id = Data.NextId++, Kind = kind, Name = name };
        Data.Animals.Add(a);
        sim.Touch();
        return a;
    }

    public bool PettedToday(FarmAnimal a) => a.Petted == Data.Day;

    public bool BrushedToday(FarmAnimal a) => a.Brushed == Data.Day;

    /// <summary>Lo acaricia. Solo suma cariño una vez al día.</summary>
    public bool Pet(FarmAnimal a)
    {
        if (PettedToday(a))
            return false;
        a.Petted = Data.Day;
        a.Love = Math.Min(100, a.Love + 4);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 1);
        Did("pet");
        Cared(a);
        sim.Touch();
        return true;
    }

    public bool Brush(FarmAnimal a)
    {
        if (BrushedToday(a))
            return false;
        a.Brushed = Data.Day;
        a.Love = Math.Min(100, a.Love + 5);
        Cared(a);
        sim.Touch();
        return true;
    }

    /// <summary>Recoge lo que tiene listo. Con más cariño, sale de plata u oro más a menudo.</summary>
    public (string Product, CropQuality Quality)? Collect(FarmAnimal a)
    {
        if (!a.Ready || FarmCatalog.Beast(a.Kind) is not { } b)
            return null;
        a.Ready = false;
        a.Made = 0;
        var roll = rng.NextDouble() * 100;
        var q = roll < (a.Love - 50) * 0.9f ? CropQuality.Gold : roll < a.Love + 5 ? CropQuality.Silver : CropQuality.Normal;
        var key = FarmCatalog.ProductKey(b.Product, q);
        Data.Goods[key] = Data.Goods.GetValueOrDefault(key) + 1;
        Data.Collected[b.Product] = Data.Collected.GetValueOrDefault(b.Product) + 1;
        Learn(4 + b.Level);
        sim.Touch();
        return (b.Product, q);
    }

    public int ReadyBeasts => Data.Open ? Data.Animals.Count(a => a.Ready) : 0;

    /// <summary>Lo que espera en la granja: cosecha madura (cuenta una vez), animales con algo listo y comedero vacío.</summary>
    public int Waiting => !Data.Open ? 0 : ReadyBeasts + (RipeTiles > 0 ? 1 : 0) + (Hungry ? 1 : 0);

    public bool Hungry => Data.Open && Data.Animals.Count > 0 && Data.Trough <= 0;

    /// <summary>Echa al comedero todo lo que cabe.</summary>
    public int FillTrough()
    {
        var n = Math.Min(Data.Feed, (int)MathF.Ceiling(TroughRoom - Data.Trough));
        if (n <= 0)
            return 0;
        Data.Feed -= n;
        Data.Trough = Math.Min(TroughRoom, Data.Trough + n);
        sim.Touch();
        return n;
    }

    public bool BuyFeed(int n)
    {
        if (n <= 0 || !Pay(n * FarmCatalog.FeedPrice))
            return false;
        Data.Feed += n;
        sim.Touch();
        return true;
    }

    /// <summary>El molino hace pienso con lo que haya en el silo.</summary>
    public int Grind(string crop, int n)
    {
        if (FarmCatalog.Crop(crop) is not { } c || !Take(Data.Silo, crop, n))
            return 0;
        Data.Feed += c.Feed * n;
        sim.Touch();
        return c.Feed * n;
    }

    // ---------------- Vender ----------------

    public static int GoodPrice(string key)
    {
        var (product, q) = FarmCatalog.ParseProduct(key);
        return (int)MathF.Round((FarmCatalog.ByProduct(product)?.Value ?? 0) * GardenCatalog.SellMultiplier(q));
    }

    public int SellCrop(string crop, int n)
    {
        if (FarmCatalog.Crop(crop) is not { } c || !Take(Data.Silo, crop, n))
            return 0;
        return Earn(c.Price * n);
    }

    public int SellGood(string key, int n)
    {
        var price = GoodPrice(key);
        return price <= 0 || !Take(Data.Goods, key, n) ? 0 : Earn(price * n);
    }

    private int Earn(int nuts)
    {
        sim.AddNuts(nuts, quiet: true);
        Data.Earned += nuts;
        sim.Touch();
        return nuts;
    }

    private bool Pay(int nuts)
    {
        if (sim.Profile.Nuts < nuts)
            return false;
        sim.Profile.Nuts -= nuts;
        return true;
    }

    private static bool Take(Dictionary<string, int> from, string key, int n)
    {
        var have = from.GetValueOrDefault(key);
        if (n <= 0 || have < n)
            return false;
        if (have == n)
            from.Remove(key);
        else
            from[key] = have - n;
        return true;
    }

    // ---------------- El tractor ----------------

    public int Part(string id) => Data.Tractor.GetValueOrDefault(id);

    /// <summary>Arranca cuando se le han arreglado el motor y las ruedas.</summary>
    public bool Drives => Part("engine") > 0 && Part("wheels") > 0;

    /// <summary>Partes arregladas del todo, de 0 a 1.</summary>
    public float Shape => Data.Tractor.Values.Sum() / (float)(FarmCatalog.Parts.Length * FarmCatalog.MaxPart);

    /// <summary>La parte del tractor con la que se hace cada faena.</summary>
    public static string PartFor(FarmTool tool) => tool switch { FarmTool.Water => "tank", FarmTool.Harvest => "trailer", _ => "plow" };

    /// <summary>Surcos que trabaja de una pasada (0: le falta esa parte).</summary>
    public int Width(FarmTool tool) => tool == FarmTool.None ? 0 : Part(PartFor(tool));

    public float DriveSpeed => 150 + (45 * Part("engine")) + (15 * Part("wheels"));

    /// <summary>Con malas ruedas, en el campo va más despacio.</summary>
    public float FieldGrip => Part("wheels") switch { >= 3 => 1, 2 => 0.86f, 1 => 0.7f, _ => 0.5f };

    /// <summary>Probabilidad de que una casilla cosechada con el remolque dé dos.</summary>
    public float TrailerLuck => Part("trailer") switch { >= 3 => 0.2f, 2 => 0.1f, _ => 0 };

    public ForgeCost PieceCost(TractorPiece p)
    {
        var k = 1 - sim.Town.ForgeDiscount;
        return new ForgeCost((int)MathF.Ceiling(p.Nuts * k), p.Shards);
    }

    /// <summary>Mogferro forja una pieza.</summary>
    public bool ForgePiece(string id)
    {
        if (FarmCatalog.Piece(id) is not { } p)
            return false;
        var cost = PieceCost(p);
        if (!sim.Town.Affords(cost))
            return false;
        sim.Profile.Nuts -= cost.Nuts;
        sim.Town.Data.Shards -= cost.Shards;
        Data.Pieces[id] = Data.Pieces.GetValueOrDefault(id) + 1;
        Data.PiecesForged++;
        sim.Touch();
        return true;
    }

    /// <summary>Una pieza que aparece en la torre (nulo si la granja no está abierta o no hay suerte).</summary>
    public string? TowerPiece(bool boss, bool first)
    {
        if (!Data.Open)
            return null;
        string? id = null;
        if (boss)
            id = first || rng.NextDouble() < 0.3 ? "core" : "piston";
        else if (rng.NextDouble() < 0.7)
            id = FarmCatalog.Pieces[rng.Next(4)].Id;
        if (id == null)
            return null;
        Data.Pieces[id] = Data.Pieces.GetValueOrDefault(id) + 1;
        Data.PiecesFound++;
        return id;
    }

    public bool CanFix(string part) => FarmCatalog.Job(part, Part(part)) is { } j && sim.Profile.Nuts >= j.Nuts && j.Needs.All(n => Data.Pieces.GetValueOrDefault(n.Piece) >= n.Count);

    /// <summary>Repara una parte del tractor o la mejora.</summary>
    public bool Fix(string part)
    {
        if (!CanFix(part))
            return false;
        var drove = Drives;
        var job = FarmCatalog.Job(part, Part(part))!;
        sim.Profile.Nuts -= job.Nuts;
        foreach (var (piece, count) in job.Needs)
            Take(Data.Pieces, piece, count);
        Data.Tractor[part] = Part(part) + 1;
        Learn(10);
        if (!drove && Drives)
            News.Enqueue(new FarmNews("starts"));
        CheckSkins();
        sim.Touch();
        return true;
    }

    /// <summary>Los aspectos que se ganan llegan solos.</summary>
    private void CheckSkins()
    {
        foreach (var s in FarmCatalog.Skins)
        {
            if (s.Win == null || Data.Skins.Contains(s.Id))
                continue;
            var (cur, goal) = s.Win(sim);
            if (cur < goal)
                continue;
            Data.Skins.Add(s.Id);
            News.Enqueue(new FarmNews("skin", s.Id));
            sim.Touch();
        }
    }

    public bool BuySkin(string id)
    {
        var s = FarmCatalog.Skin(id);
        if (Data.Skins.Contains(id) || (s.Nuts == 0 && s.Stamps == 0))
            return false;
        if (s.Stamps > 0)
        {
            if (sim.Profile.Stamps < s.Stamps)
                return false;
            sim.Profile.Stamps -= s.Stamps;
            sim.Profile.StampsSpent += s.Stamps;
        }
        else if (!Pay(s.Nuts))
        {
            return false;
        }

        Data.Skins.Add(id);
        Data.Skin = id;
        sim.Touch();
        return true;
    }

    public void UseSkin(string id)
    {
        if (!Data.Skins.Contains(id))
            return;
        Data.Skin = id;
        sim.Touch();
    }
}
