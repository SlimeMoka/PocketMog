using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Lo que se está haciendo en el campo.</summary>
public enum FarmTool
{
    None,
    Plow,
    Sow,
    Water,
    Harvest,
}

public enum FarmGround
{
    /// <summary>Rastrojo: hay que ararlo.</summary>
    Rest,

    /// <summary>Arado: listo para sembrar.</summary>
    Plowed,
    Sown,
}

/// <summary>Un cultivo del campo grande. Va por casillas: cada una da una unidad (dos con suerte y un buen remolque).</summary>
public sealed record FarmCrop(string Id, int Level, float Hours, int Seed, int Price, int Feed)
{
    public string NameKey => "farm.c." + Id;
}

/// <summary>Un animal: lo que cuesta, lo que da y cada cuántas horas.</summary>
public sealed record FarmBeast(string Id, int Level, int Price, string Product, float Hours, int Value)
{
    public string NameKey => "farm.a." + Id;

    public string ProductKey => "farm.p." + Product;
}

/// <summary>Una pieza para el tractor: se forja con esquirlas o sale en la torre.</summary>
public sealed record TractorPiece(string Id, int Shards, int Nuts)
{
    public string NameKey => "farm.piece." + Id;
}

/// <summary>Lo que pide un arreglo: nueces y piezas.</summary>
public sealed record TractorJob(int Nuts, (string Piece, int Count)[] Needs);

/// <summary>Un aspecto del tractor. Sin precio ni meta: el de siempre.</summary>
public sealed record TractorSkin(string Id, int Nuts, int Stamps, Func<PetSim, (long Current, long Goal)>? Win)
{
    public string NameKey => "farm.skin." + Id;

    public string AboutKey => "farm.skin." + Id + ".d";

    public string WinKey => "farm.skin." + Id + ".win";
}

public static class FarmCatalog
{
    public const int Columns = 14;
    public const int MaxRows = 6;
    public const int StartRows = 3;

    /// <summary>Energía por casilla trabajando a pie y con cada motor.</summary>
    public const float FootEnergy = 0.4f;
    private static readonly float[] EngineEnergy = { 0.3f, 0.2f, 0.14f, 0.09f };

    /// <summary>Con menos energía que esto no trabaja.</summary>
    public const float MinEnergy = 5;

    /// <summary>Lo que come cada animal al día, en raciones.</summary>
    public const float FeedPerDay = 2;
    public const int FeedPrice = 3;

    /// <summary>Un cultivo sin regar crece a la mitad.</summary>
    public const float DryGrowth = 0.5f;
    public const int CrowsPaid = 10;
    public const int MaxLevel = 10;

    private static readonly int[] LevelXp = { 0, 80, 220, 430, 720, 1100, 1600, 2250, 3050, 4000 };

    public static readonly FarmCrop[] Crops =
    {
        new("wheat", 1, 6, 1, 4, 2),
        new("corn", 2, 8, 1, 5, 3),
        new("potato", 3, 9, 2, 7, 2),
        new("sunflower", 4, 10, 2, 8, 3),
        new("cotton", 5, 12, 3, 10, 1),
        new("rice", 6, 14, 3, 11, 3),
        new("beet", 7, 15, 3, 12, 4),
        new("lavender", 8, 18, 4, 14, 1),
        new("mooncarrot", 9, 20, 5, 17, 5),
        new("goldwheat", 10, 24, 5, 19, 6),
    };

    public static readonly FarmBeast[] Beasts =
    {
        new("dodo", 1, 150, "egg", 5, 11),
        new("karakul", 2, 320, "wool", 10, 27),
        new("aurochs", 3, 480, "milk", 8, 31),
        new("boar", 4, 620, "truffle", 12, 43),
        new("chocobo", 5, 900, "plume", 12, 49),
        new("alpaca", 6, 1150, "finewool", 14, 57),
        new("korpokkur", 8, 1500, "clover", 16, 78),
    };

    /// <summary>Animales que caben y raciones que caben en el comedero, según el granero.</summary>
    public static readonly (int Nuts, int Level, int Beasts, int Trough)[] Barns = { (0, 1, 4, 16), (600, 3, 6, 24), (1500, 5, 8, 32), (3000, 8, 10, 40) };

    /// <summary>Franjas de más del campo: precio y nivel.</summary>
    public static readonly (int Nuts, int Level)[] Rows = { (500, 3), (1100, 5), (2000, 7) };

    public static readonly TractorPiece[] Pieces =
    {
        new("bolt", 1, 12),
        new("plate", 2, 25),
        new("gear", 3, 40),
        new("tire", 3, 40),
        new("piston", 5, 70),
        new("core", 10, 160),
    };

    public static readonly string[] Parts = { "engine", "wheels", "plow", "tank", "trailer", "body" };

    public const int MaxPart = 3;

    private static readonly Dictionary<string, TractorJob[]> Jobs = new()
    {
        ["engine"] = new TractorJob[] { new(60, new[] { ("bolt", 4), ("gear", 1) }), new(250, new[] { ("gear", 3), ("piston", 2) }), new(700, new[] { ("piston", 4), ("core", 1) }) },
        ["wheels"] = new TractorJob[] { new(50, new[] { ("bolt", 2), ("tire", 2) }), new(200, new[] { ("tire", 3), ("gear", 2) }), new(550, new[] { ("tire", 5), ("piston", 2) }) },
        ["plow"] = new TractorJob[] { new(60, new[] { ("plate", 2), ("bolt", 3) }), new(260, new[] { ("plate", 5), ("gear", 2) }), new(700, new[] { ("plate", 8), ("core", 1) }) },
        ["tank"] = new TractorJob[] { new(60, new[] { ("plate", 2), ("bolt", 2) }), new(240, new[] { ("plate", 4), ("piston", 1) }), new(650, new[] { ("piston", 3), ("core", 1) }) },
        ["trailer"] = new TractorJob[] { new(60, new[] { ("plate", 2), ("tire", 1) }), new(240, new[] { ("plate", 4), ("tire", 2) }), new(650, new[] { ("plate", 8), ("gear", 4) }) },
        ["body"] = new TractorJob[] { new(40, new[] { ("bolt", 4), ("plate", 1) }), new(180, new[] { ("plate", 5), ("bolt", 6) }), new(600, new[] { ("plate", 6), ("core", 1) }) },
    };

    public static readonly TractorSkin[] Skins =
    {
        new("old", 0, 0, null),
        new("loporrit", 2200, 0, s => (s.Farm.Data.Harvested.GetValueOrDefault("mooncarrot"), 100)),
        new("moogle", 0, 45, s => (s.Farm.Data.Tractor.Values.Sum(), Parts.Length * MaxPart)),
        new("chocobo", 1200, 0, s => (s.Farm.Data.Collected.GetValueOrDefault("plume"), 15)),
        new("cactuar", 1500, 0, s => (s.Farm.Data.TilesHarvested, 1000)),
        new("namazu", 0, 35, s => (s.Lake.Data.Album.Count, 60)),
        new("magitek", 0, 0, s => (s.Adventure.Data.TowerBest, 50)),
        new("pumpkin", 0, 30, s => (s.Farm.Data.CrowsTotal, 60)),
    };

    public static FarmCrop? Crop(string? id) => Crops.FirstOrDefault(c => c.Id == id);

    public static FarmBeast? Beast(string? id) => Beasts.FirstOrDefault(b => b.Id == id);

    public static FarmBeast? ByProduct(string product) => Beasts.FirstOrDefault(b => b.Product == product);

    public static TractorPiece? Piece(string id) => Pieces.FirstOrDefault(p => p.Id == id);

    public static TractorSkin Skin(string? id) => Skins.FirstOrDefault(s => s.Id == id) ?? Skins[0];

    /// <summary>Lo que pide pasar esa parte del nivel <paramref name="level"/> al siguiente (nulo: ya está al máximo).</summary>
    public static TractorJob? Job(string part, int level) => level < MaxPart ? Jobs[part][level] : null;

    public static float EnergyFor(int engine) => EngineEnergy[Math.Clamp(engine, 0, MaxPart)];

    public static int LevelFor(int xp) => LevelXp.Count(x => xp >= x);

    /// <summary>Experiencia del nivel y del siguiente (iguales al máximo).</summary>
    public static (int From, int To) LevelRange(int level) => level >= MaxLevel ? (LevelXp[^1], LevelXp[^1]) : (LevelXp[level - 1], LevelXp[level]);

    public static string ProductKey(string product, CropQuality q) => product + "|" + (int)q;

    public static (string Product, CropQuality Quality) ParseProduct(string key)
    {
        var cut = key.IndexOf('|');
        return cut < 0 ? (key, CropQuality.Normal) : (key[..cut], (CropQuality)(key[cut + 1] - '0'));
    }
}

/// <summary>Una casilla del campo.</summary>
public sealed class FarmTile
{
    public FarmGround Ground { get; set; }

    public string? Crop { get; set; }

    /// <summary>Horas crecidas.</summary>
    public float Grown { get; set; }

    public bool Wet { get; set; }
}

public sealed class FarmAnimal
{
    public int Id { get; set; }

    public string Kind { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Cariño, de 0 a 100: con más, su producto sale mejor.</summary>
    public float Love { get; set; } = 10;

    /// <summary>Horas que lleva preparando lo suyo.</summary>
    public float Made { get; set; }

    public bool Ready { get; set; }

    /// <summary>Días en que se le acarició y se le cepilló por última vez.</summary>
    public string? Petted { get; set; }

    public string? Brushed { get; set; }

    /// <summary>Último día en que se comió una manzana de premio.</summary>
    public string? Treated { get; set; }
}

/// <summary>Todo lo de la granja que se guarda.</summary>
public sealed class FarmData
{
    /// <summary>Ya se ha abierto (al llegar el huerto al máximo).</summary>
    public bool Open { get; set; }

    public int Xp { get; set; }

    public DateTime At { get; set; }

    public int RowsBought { get; set; }

    public List<FarmTile> Field { get; set; } = new();

    public List<FarmAnimal> Animals { get; set; } = new();

    public int NextId { get; set; } = 1;

    public int Barn { get; set; }

    /// <summary>Raciones que quedan en el comedero y las guardadas.</summary>
    public float Trough { get; set; } = 6;

    public int Feed { get; set; }

    /// <summary>Cosecha guardada en el silo y lo que dan los animales («egg|1»: con su calidad).</summary>
    public Dictionary<string, int> Silo { get; set; } = new();

    public Dictionary<string, int> Goods { get; set; } = new();

    /// <summary>Piezas para el tractor, nivel de cada parte y aspectos que tiene.</summary>
    public Dictionary<string, int> Pieces { get; set; } = new();

    public Dictionary<string, int> Tractor { get; set; } = new();

    public HashSet<string> Skins { get; set; } = new() { "old" };

    public string Skin { get; set; } = "old";

    /// <summary>Dónde se quedaron el moogle y el tractor.</summary>
    public float X { get; set; } = 130;

    public float Y { get; set; } = 352;

    public float TractorX { get; set; } = 1090;

    public float TractorY { get; set; } = 348;

    /// <summary>Lo último que se sembró.</summary>
    public string Seed { get; set; } = "wheat";

    public string? Day { get; set; }

    public int CrowsToday { get; set; }

    /// <summary>Tirones a la manivela antes de que el tractor arrancara.</summary>
    public int Cranks { get; set; }

    /// <summary>Manzanas guardadas para los animales, y árboles sacudidos hoy.</summary>
    public int Apples { get; set; } = 2;

    public HashSet<int> Shaken { get; set; } = new();

    /// <summary>Lo hecho hoy, encargos cumplidos hoy y animales que había al empezar el día.</summary>
    public Dictionary<string, int> Did { get; set; } = new();

    public HashSet<string> TasksToday { get; set; } = new();

    public int TaskBeasts { get; set; } = 1;

    /// <summary>El encargo que hoy sustituye al del campo, si no quedaba nada que trabajar.</summary>
    public string? TaskSwap { get; set; }

    public bool MillDone { get; set; }

    public bool HayDone { get; set; }

    public bool DogDone { get; set; }

    public bool SkipDone { get; set; }

    /// <summary>Sombrero del espantapájaros.</summary>
    public int ScareHat { get; set; }

    // Totales.
    public int TilesHarvested { get; set; }

    public Dictionary<string, int> Harvested { get; set; } = new();

    public Dictionary<string, int> Collected { get; set; } = new();

    public int CrowsTotal { get; set; }

    public int PiecesForged { get; set; }

    public int PiecesFound { get; set; }

    public int Earned { get; set; }

    public int TasksDone { get; set; }

    /// <summary>Lo recogido hoy paseando y en total.</summary>
    public HashSet<int> Foraged { get; set; } = new();

    public int ForageTotal { get; set; }

    public int ApplesTotal { get; set; }

    public int Cares { get; set; }

    public int HayJumps { get; set; }

    public int Fetches { get; set; }

    public int SkipBest { get; set; }

    public int GamesPlayed { get; set; }
}
