using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>A qué hora crece mejor una planta.</summary>
public enum CropLight
{
    Any,
    Day,
    Night,
}

/// <summary>Cómo se dibuja la planta.</summary>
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

/// <summary>
/// Un cultivo. Los tiempos son horas reales.
/// <paramref name="Regrow"/>: cuántas cosechas da (1 = se acaba al cosechar); tras la primera vuelve a dar fruto en <paramref name="RegrowHours"/>.
/// </summary>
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

    /// <summary>El arbusto de nueces kupo da nueces para la despensa en vez de algo que vender.</summary>
    public bool GivesNuts => Id == "kupo_bush";

    /// <summary>Semilla rara: solo sale en las aventuras (no se vende en la tienda). La semilla se puede vender cara o plantar.</summary>
    public bool Rare { get; init; }

    /// <summary>Efecto de aventura (48 h) que da comerse la cosecha de una semilla rara.</summary>
    public SkillEffect? Buff { get; init; }

    /// <summary>Cultivo de temporada: sus semillas solo se venden en esa estación, y entonces crece más deprisa.</summary>
    public Season? Season { get; init; }
}

/// <summary>Calidad de una cosecha (se vende más cara).</summary>
public enum CropQuality
{
    Normal,
    Silver,
    Gold,
}

/// <summary>Hueco del huerto donde va un adorno (uno por hueco).</summary>
public enum GardenSlot
{
    Fence,
    Path,
    Left,
    Right,
    Scarecrow,
    Lights,

    /// <summary>Rincón del fondo a la derecha: estatuas, gnomos, relojes de sol.</summary>
    Corner,

    /// <summary>Macetas delante del huerto.</summary>
    Pots,

    /// <summary>La abonera: va haciendo abono sola.</summary>
    Compost,

    /// <summary>Los huecos de árbol frutal (no son adornos: se plantan en la pestaña Árboles).</summary>
    Orchard,

    /// <summary>Las colmenas (tampoco son adornos: se compran en Cultivar).</summary>
    Hive,

    /// <summary>El rincón del pícnic, que está siempre y se puede mover.</summary>
    Picnic,
}

/// <summary>
/// Árbol frutal: tarda <paramref name="GrowHours"/> en crecer y luego da <paramref name="Fruits"/> frutas de <paramref name="Fruit"/>
/// cada <paramref name="FruitHours"/>, para siempre (guarda hasta <paramref name="Cap"/> tandas). Cada tanda puede traer semillas.
/// </summary>
public sealed record TreeDef(string Id, string Fruit, float GrowHours, float FruitHours, int Fruits, int Cap, float SeedChance);

/// <summary>Un hueco de árbol del huerto.</summary>
public sealed class OrchardTree
{
    /// <summary>El árbol plantado (null: hueco libre).</summary>
    public string? Tree { get; set; }

    /// <summary>Horas que lleva creciendo.</summary>
    public float Grown { get; set; }

    /// <summary>Horas hacia la siguiente tanda de fruta (ya crecido).</summary>
    public float FruitHours { get; set; }

    /// <summary>Tandas de fruta listas para recoger.</summary>
    public int Ready { get; set; }

    /// <summary>Veces que se ha recogido fruta de este árbol.</summary>
    public int Harvests { get; set; }
}

/// <summary>Abonera: cada cuántas horas hace un saco de abono y cuántos guarda como mucho.</summary>
public readonly record struct CompostDef(float Hours, int Cap);

/// <summary>Los cultivos de Eorzea del huerto, los niveles y las parcelas.</summary>
public static class GardenCatalog
{
    /// <summary>Las frutas que caen al sacudir el árbol (las que se ven en la escena son estas, y el premio sale de ellas).</summary>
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

        // Semillas nuevas: algunas para los primeros niveles y dos para los niveles 11 y 12.
        new("garlean_garlic", 2, 12, 30, 2.5f, 7f, 1, 0, CropLight.Any, 0.6f, CropShape.Bulb, 0.1f),
        new("honey_strawberry", 3, 22, 14, 4.5f, 5f, 3, 2.5f, CropLight.Day, 1.2f, CropShape.Bush, 0.98f),
        new("frost_turnip", 4, 26, 70, 6f, 8f, 1, 0, CropLight.Night, 0.8f, CropShape.Root, 0.6f),
        new("sylkis_bud", 5, 30, 85, 7f, 6f, 1, 0, CropLight.Any, 1f, CropShape.Leafy, 0.25f),
        new("la_noscean_orange", 6, 42, 27, 9f, 8f, 4, 4.5f, CropLight.Day, 1f, CropShape.Tree, 0.08f),
        new("royal_grape", 7, 48, 33, 10f, 7f, 4, 5f, CropLight.Any, 1.1f, CropShape.Vine, 0.75f),
        new("cieldalaes_pineapple", 8, 55, 150, 14f, 9f, 1, 0, CropLight.Day, 1.2f, CropShape.Bulb, 0.14f),
        new("allagan_melon", 11, 95, 320, 26f, 12f, 1, 0, CropLight.Night, 1.4f, CropShape.Vine, 0.5f),
        new("starlight_cherry", 12, 110, 52, 20f, 10f, 5, 7f, CropLight.Night, 1.2f, CropShape.Tree, 0.95f),

        // De temporada: las semillas solo se venden en su estación (y en ella crecen un 20 % más deprisa).
        new("sakura_radish", 2, 14, 36, 2.5f, 6f, 1, 0, CropLight.Any, 0.8f, CropShape.Root, 0.93f) { Season = Pet.Season.Spring },
        new("spring_peas", 4, 24, 16, 5f, 6f, 3, 3f, CropLight.Day, 1f, CropShape.Vine, 0.3f) { Season = Pet.Season.Spring },
        new("sun_corn", 3, 20, 54, 4.5f, 5f, 1, 0, CropLight.Day, 1f, CropShape.Bush, 0.15f) { Season = Pet.Season.Summer },
        new("summer_zucchini", 5, 30, 19, 6f, 5f, 3, 3.5f, CropLight.Day, 1.1f, CropShape.Vine, 0.3f) { Season = Pet.Season.Summer },
        new("harvest_pumpkin", 4, 28, 80, 7f, 7f, 1, 0, CropLight.Any, 1f, CropShape.Bulb, 0.07f) { Season = Pet.Season.Autumn },
        new("chestnut_shroom", 6, 36, 98, 8f, 8f, 1, 0, CropLight.Night, 1f, CropShape.Mandrake, 0.08f) { Season = Pet.Season.Autumn },
        new("snow_cabbage", 3, 18, 48, 4f, 8f, 1, 0, CropLight.Any, 0.7f, CropShape.Leafy, 0.55f) { Season = Pet.Season.Winter },
        new("winter_beet", 5, 30, 88, 7f, 9f, 1, 0, CropLight.Night, 0.8f, CropShape.Root, 0.97f) { Season = Pet.Season.Winter },

        // Semillas raras de aventura: SeedPrice es lo que te dan por vender la semilla.
        new("moon_berry", 1, 260, 380, 16f, 8f, 1, 0, CropLight.Night, 1.2f, CropShape.Bush, 0.62f) { Rare = true, Buff = SkillEffect.Xp },
        new("star_shroom", 1, 280, 400, 18f, 8f, 1, 0, CropLight.Night, 1.3f, CropShape.Mandrake, 0.13f) { Rare = true, Buff = SkillEffect.Heal },
        new("cloud_melon", 1, 300, 430, 18f, 7f, 1, 0, CropLight.Day, 1.2f, CropShape.Vine, 0.45f) { Rare = true, Buff = SkillEffect.Stamina },
        new("crystal_bloom", 1, 340, 480, 20f, 9f, 1, 0, CropLight.Any, 1.4f, CropShape.Leafy, 0.55f) { Rare = true, Buff = SkillEffect.Rare },
        new("gold_pumpkin", 1, 380, 540, 22f, 9f, 1, 0, CropLight.Day, 1.4f, CropShape.Bulb, 0.11f) { Rare = true, Buff = SkillEffect.Loot },
        new("dragon_pepper", 1, 420, 600, 24f, 10f, 1, 0, CropLight.Day, 1.5f, CropShape.Vine, 0.0f) { Rare = true, Buff = SkillEffect.Win },
    };

    /// <summary>Lo que va en la cesta sin ser un cultivo: la miel de las colmenas.</summary>
    private static readonly CropDef[] Gathered =
    {
        new(HiveCatalog.Honey, 6, 0, 22, 8, 0, 1, 0, CropLight.Any, 0, CropShape.Bush, 0.11f),
    };

    private static readonly Dictionary<string, CropDef> ById = Crops.Concat(Gathered).ToDictionary(c => c.Id);

    /// <summary>Experiencia acumulada que hace falta para cada nivel (índice = nivel - 1).</summary>
    private static readonly int[] LevelXp = { 0, 40, 120, 250, 450, 720, 1080, 1550, 2150, 2900, 3800, 4900 };

    /// <summary>Lo que hace cada abonera (las demás cosas del hueco no hacen abono).</summary>
    public static CompostDef? Compost(string? id) => id switch
    {
        "gdec_compost" => new CompostDef(6, 3),
        "gdec_wormery" => new CompostDef(4, 5),
        "gdec_compost_mog" => new CompostDef(3, 6),
        _ => null,
    };

    /// <summary>Plagas como mucho por parcela.</summary>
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

    /// <summary>Experiencia del nivel actual y del siguiente (para la barra). Al máximo, los dos iguales.</summary>
    public static (int From, int To) LevelRange(int level)
        => level >= MaxLevel ? (LevelXp[^1], LevelXp[^1]) : (LevelXp[level - 1], LevelXp[level]);

    /// <summary>Parcelas abiertas: 4 al principio y una más por nivel, hasta 12.</summary>
    public static int PlotsFor(int level) => Math.Min(MaxPlots, 3 + level);

    /// <summary>Nivel que hace falta para abrir la parcela <paramref name="index"/> (desde 0).</summary>
    public static int LevelForPlot(int index) => Math.Max(1, index - 2);

    public static float SellMultiplier(CropQuality q) => q switch
    {
        CropQuality.Silver => 1.25f,
        CropQuality.Gold => 1.6f,
        _ => 1f,
    };

    public static string BasketKey(string crop, CropQuality q) => $"{crop}|{(int)q}";

    /// <summary>Huecos para árboles frutales, con el huerto al máximo.</summary>
    public const int OrchardSlots = 6;

    /// <summary>Huecos de árbol abiertos: dos al principio y uno más en los niveles 3, 6, 9 y 12.</summary>
    public static int TreesFor(int level) => Math.Min(OrchardSlots, 2 + (level / 3));

    /// <summary>Nivel que hace falta para abrir el hueco de árbol <paramref name="index"/> (desde 0).</summary>
    public static int LevelForTree(int index) => index < 2 ? 1 : (index - 1) * 3;

    /// <summary>
    /// Los 10 árboles frutales. Tres se compran; los demás se ganan con logros o los trae el moogle de aventura
    /// (ver los objetos «tree_*» de <see cref="Catalog.GardenTrees"/>). Los de fruta rara crecen más despacio y dan menos.
    /// </summary>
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

/// <summary>Una parcela del huerto.</summary>
public sealed class PlotData
{
    /// <summary>Lo plantado (null = tierra vacía).</summary>
    public string? Crop { get; set; }

    /// <summary>Horas de crecimiento acumuladas desde que se plantó (o desde la última cosecha).</summary>
    public float Growth { get; set; }

    /// <summary>Agua en la tierra (1 = recién regada, 0 = seca).</summary>
    public float Water { get; set; }

    public float Health { get; set; } = 100;

    public bool Sick { get; set; }

    public bool Dead { get; set; }

    public bool Fertilized { get; set; }

    /// <summary>Qué abono lleva (nulo: el de siempre).</summary>
    public string? Feed { get; set; }

    /// <summary>Cosechas ya dadas (para las que vuelven a dar fruto).</summary>
    public int Harvests { get; set; }

    /// <summary>Horas que lleva madura sin cosechar.</summary>
    public float RipeHours { get; set; }

    /// <summary>Horas pasadas sin agua y enferma en esta tanda (bajan la calidad).</summary>
    public float DryHours { get; set; }

    public float SickHours { get; set; }

    /// <summary>Le ha llovido mientras crecía.</summary>
    public bool Rained { get; set; }

    /// <summary>Bichos comiéndose la planta (0 = ninguno). Frenan el crecimiento, le quitan salud y bajan la calidad.</summary>
    public int Pests { get; set; }

    /// <summary>Horas con plaga en esta tanda (bajan la calidad).</summary>
    public float PestHours { get; set; }

    /// <summary>El Paissa la regó de urgencia en esta tanda: se ha salvado, pero su cosecha sale normal (ni plata ni oro).</summary>
    public bool ButlerSaved { get; set; }

    public bool Empty => Crop == null;
}

/// <summary>Todo lo del huerto que se guarda.</summary>
public sealed partial class GardenData
{
    public List<PlotData> Plots { get; set; } = new();

    /// <summary>Los huecos de árbol frutal (abiertos y por abrir).</summary>
    public List<OrchardTree> Orchard { get; set; } = new();

    /// <summary>Veces que se ha recogido fruta de los árboles, frutas en total y semillas que han dado.</summary>
    public int OrchardHarvests { get; set; }

    public int OrchardFruits { get; set; }

    public int OrchardSeeds { get; set; }

    /// <summary>Tipos de árbol que se han plantado alguna vez.</summary>
    public HashSet<string> TreesPlanted { get; set; } = new();

    /// <summary>Frutas cogidas en Sacude el árbol (en total y doradas).</summary>
    public int TreeCaught { get; set; }

    public int TreeGolden { get; set; }

    /// <summary>
    /// El mayordomo Paissa trabaja en el huerto: recoge solo lo que madura y riega de urgencia las plantas
    /// que se están muriendo de sed (no planta ni abona).
    /// </summary>
    public bool Butler { get; set; }

    /// <summary>Plantas que el Paissa ha salvado de secarse, en total.</summary>
    public int ButlerWaterings { get; set; }

    /// <summary>Plantas que salvó la última vez con el juego cerrado (para contarlo al volver).</summary>
    public int ButlerWaterAway { get; set; }

    /// <summary>Mejoras del Paissa compradas (0 a 3): zapatillas, lupa y regadera grande, en ese orden.</summary>
    public int ButlerLevel { get; set; }

    /// <summary>Aspecto que lleva el Paissa (nulo: el de siempre).</summary>
    public string? ButlerSkin { get; set; }

    /// <summary>Parcelas que el Paissa ha limpiado de bichos (con la lupa), en total.</summary>
    public int ButlerCleanings { get; set; }

    /// <summary>Cosechas que ha recogido el Paissa en total.</summary>
    public int ButlerHarvests { get; set; }

    /// <summary>Cosechas que recogió la última vez con el juego cerrado (para contarlo al volver).</summary>
    public int ButlerAway { get; set; }

    /// <summary>Semillas guardadas: cultivo → unidades.</summary>
    public Dictionary<string, int> Seeds { get; set; } = new() { ["coerthas_carrot"] = 3, ["popoto"] = 2 };

    /// <summary>Cosecha en la cesta: "cultivo|calidad" → unidades.</summary>
    public Dictionary<string, int> Basket { get; set; } = new();

    /// <summary>Adorno puesto en cada hueco del huerto.</summary>
    public Dictionary<GardenSlot, string> Decor { get; set; } = new() { [GardenSlot.Fence] = "gdec_fence_wood", [GardenSlot.Path] = "gdec_path_dirt" };

    /// <summary>
    /// Los adornos puestos que dan su bono: los elige el jugador, como mucho tres.
    /// Null en partidas de antes: entonces cuentan los que ya estaban puestos con bono.
    /// </summary>
    public List<string>? Boosted { get; set; }

    public int Fertilizer { get; set; } = 2;

    /// <summary>Sacos de los demás abonos, por id.</summary>
    public System.Collections.Generic.Dictionary<string, int>? Feeds { get; set; }

    public int Remedy { get; set; } = 1;

    public int Xp { get; set; }

    /// <summary>Experiencia de granjero del moogle (sube con cada trabajo; da puntos de habilidad).</summary>
    public double FarmXp { get; set; }

    /// <summary>Habilidades del huerto aprendidas.</summary>
    public HashSet<string> Skills { get; set; } = new();

    public int SkillResets { get; set; }

    public DateTime LastUpdate { get; set; } = DateTime.UtcNow;

    // Totales para los logros.
    public int Planted { get; set; }

    public int Harvested { get; set; }

    /// <summary>Cosechas hechas a mano (sin contar las del mayordomo Paissa): son las que cuentan para la diaria de cosechar.</summary>
    public int HandHarvested { get; set; }

    /// <summary>Cosechas que se ha comido el moogle.</summary>
    public int Eaten { get; set; }

    public int Watered { get; set; }

    public int Died { get; set; }

    public int Cured { get; set; }

    public int GoldHarvests { get; set; }

    public long Earned { get; set; }

    public int RainWaterings { get; set; }

    public bool AllPlotsGrowing { get; set; }

    public HashSet<string> CropsHarvested { get; set; } = new();

    /// <summary>Dónde ha movido el jugador cada adorno (por id): X en fracción del ancho, Y en fracción del alto. Sin entrada: su sitio de siempre.</summary>
    public Dictionary<string, FurniturePos> Moved { get; set; } = new();

    /// <summary>Horas que lleva la abonera haciendo el siguiente saco, y sacos listos para recoger.</summary>
    public float CompostHours { get; set; }

    public int CompostReady { get; set; }

    /// <summary>Sacos de abono recogidos de la abonera.</summary>
    public int CompostCollected { get; set; }

    /// <summary>Bichos aplastados con el martillo y parcelas limpiadas de plaga.</summary>
    public int Squashed { get; set; }

    public int PestsCleared { get; set; }

    /// <summary>Partidas de los minijuegos del huerto.</summary>
    public int PestGames { get; set; }

    public int TreeGames { get; set; }

    /// <summary>Cuándo se sacudió el árbol por última vez (hay que esperar para volver a hacerlo).</summary>
    public DateTime LastTreeGame { get; set; } = DateTime.MinValue;

    /// <summary>Bichos aplastados que aún no han llegado a dar abono (con Cazabichos).</summary>
    public int HunterCount { get; set; }
}

/// <summary>Qué ha pasado en el huerto, para animar, sonar, hablar y contar logros.</summary>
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

/// <summary>Resultado de una acción en el huerto.</summary>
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

/// <summary>
/// El huerto: las plantas crecen en tiempo real (también con el juego cerrado, aunque allí la tierra se seca más despacio),
/// necesitan agua (la lluvia del juego riega todo), crecen mejor de día o de noche según la planta y,
/// si se las descuida, enferman y se mueren. El moogle hace el trabajo: si duerme o está agotado, no puede.
/// </summary>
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

    /// <summary>Suma de un bono pequeño de los adornos puestos en el huerto (con el mismo tope que los muebles).</summary>
    public float DecorBonus(Func<ItemDef, float> pick)
        => Math.Min(PetSim.BonusCap, BonusRules.Sum(PlacedDecor.Where(Boosted.Contains), pick));

    /// <summary>Los adornos con el bono activo (como mucho tres, elegidos por el jugador).</summary>
    public List<string> Boosted
        => Data.Boosted ??= BonusRules.Active(PlacedDecor).Select(d => d.Id).ToList();

    /// <summary>Si este adorno está puesto y da su bono.</summary>
    public bool IsBoosted(string id) => Boosted.Contains(id) && IsPlaced(id);

    /// <summary>Activa o quita el bono de un adorno puesto. Devuelve false si ya hay tres activos.</summary>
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

    /// <summary>Se asegura de que hay 12 parcelas (las cerradas no se usan).</summary>
    public void EnsurePlots()
    {
        while (Data.Plots.Count < GardenCatalog.MaxPlots)
            Data.Plots.Add(new PlotData());
    }

    // ---------------- Tiempo ----------------

    /// <summary>
    /// Avanza el huerto hasta ahora. <paramref name="raining"/>: llueve en el juego.
    /// <paramref name="hour"/>: hora del ciclo de día (para las plantas de día o de noche).
    /// </summary>
    public void Update(DateTime nowUtc, bool raining, float hour)
    {
        EnsurePlots();
        var elapsed = (nowUtc - Data.LastUpdate).TotalHours;
        Data.LastUpdate = nowUtc;
        if (elapsed <= 0)
            return;

        // Con el juego cerrado (un salto grande) la tierra se seca y enferma a la mitad de ritmo. Como mucho 3 días.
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

            // Con el juego cerrado, el Paissa recoge cada parcela en cuanto madura (así no se estropea)
            // y riega la que se esté muriendo de sed.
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

            // Lo que recogió esta última vez (también 0, para que no se quede un número viejo); solo avisa si recogió o salvó algo.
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
        // Bendición de Nophica: las plantas pierden salud a la mitad.
        var harm = Has("g_nophica") ? 0.5f : 1f;
        var wasRipe = IsRipe(p, crop);

        // Agua.
        var feed = FertilizerCatalog.On(p);
        p.Water = Math.Max(0, p.Water - (hours * pace / crop.WaterHours * (feed?.Thirst ?? 1) * (Has("g_soil") ? 0.75f : 1f) * (1 - DecorBonus(d => d.WaterSave))));
        var dry = p.Water <= 0;
        if (dry)
        {
            p.DryHours += hours;
            p.Health -= 8 * hours * pace * harm;
        }

        // Enfermedad: más probable si está seca, débil o se ha pasado de madura.
        var risk = (0.012f * crop.Fragile) + (dry ? 0.07f : 0) + (p.Health < 60 ? 0.04f : 0) + (p.RipeHours > 24 ? 0.03f : 0);
        if (Has("g_healthy"))
            risk *= 0.6f;
        risk *= (1 - DecorBonus(d => d.SickSave)) * (feed?.Risk ?? 1);
        if (!p.Sick && rng.NextDouble() < risk * hours * pace)
        {
            p.Sick = true;
            Event?.Invoke(new GardenEvent(GardenEventKind.GotSick, index, crop.Id));
        }

        // Plagas: salen bichos de vez en cuando (más si ya hay) y cada uno frena y daña un poco.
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

    /// <summary>De día o de noche, según la planta. Sin hora (con el juego cerrado) cuenta como término medio.</summary>
    private float LightMultiplier(CropDef crop, float hour)
    {
        if (hour < 0 || crop.Light == CropLight.Any)
            return 1;
        var day = hour is >= 6 and < 18;
        // Sol y luna: crecen bien a cualquier hora (sin perder el extra de su hora buena).
        return (crop.Light == CropLight.Day) == day ? 1.3f : Has("g_sunmoon") ? 1f : 0.7f;
    }

    /// <summary>Más rápido con Raíces fuertes (+10 %) y Bendición de Nophica (+25 %).</summary>
    public float GrowthBonus => 1f + (Has("g_roots") ? 0.1f : 0) + (Has("g_nophica") ? 0.25f : 0);

    // ---------------- Estado ----------------

    /// <summary>Horas que necesita para madurar ahora (la primera vez o para volver a dar fruto).</summary>
    public static float NeedHours(PlotData p, CropDef crop) => p.Harvests > 0 && crop.RegrowHours > 0 ? crop.RegrowHours : crop.GrowHours;

    public static bool IsRipe(PlotData p, CropDef crop) => !p.Dead && p.Growth >= NeedHours(p, crop);

    public bool IsRipe(int index) => Plot(index) is { } p && GardenCatalog.Get(p.Crop) is { } c && IsRipe(p, c);

    /// <summary>Etapa para dibujar: 0 semilla, 1 brote, 2 pequeña, 3 grande, 4 lista para cosechar.</summary>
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

    /// <summary>Se puede regar: tiene planta viva y no está ya empapada (lo mismo para una parcela que para «Regar todo»).</summary>
    public static bool CanWater(PlotData p) => !p.Empty && !p.Dead && p.Water < 0.9f;

    // Energía que gasta el moogle en cada parcela (la lluvia riega gratis).
    public const float PlantCost = 3;
    public const float WaterCost = 2;
    public const float HarvestCost = 3;
    public const float CureCost = 2;
    public const float FertilizeCost = 1;
    public const float ClearCost = 2;

    public bool Has(string skill) => Data.Skills.Contains(skill);

    /// <summary>Lo que cuesta de verdad un trabajo, con las habilidades de la rama Incansable.</summary>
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

    /// <summary>Energía por debajo de la cual no trabaja (con Segundo aliento aguanta hasta casi cero).</summary>
    public float MinEnergy => Has("e_breath") ? 1 : 5;

    public int FarmLevel => GardenSkills.LevelFor(Data.FarmXp);

    /// <summary>Suma experiencia de granjero (más con Aprendiz rápido) y avisa si sube de nivel.</summary>
    private void FarmXp(double xp)
    {
        var before = FarmLevel;
        Data.FarmXp += xp * (Has("e_learn") ? 1.25 : 1);
        if (FarmLevel > before)
            Event?.Invoke(new GardenEvent(GardenEventKind.FarmLevelUp, -1, Amount: FarmLevel));
    }

    /// <summary>Aprende una habilidad gastando puntos.</summary>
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

    /// <summary>Olvida todas las habilidades (cuesta nueces) y devuelve los puntos.</summary>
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

    /// <summary>El moogle puede trabajar (existe, está despierto y le queda energía para el trabajo que cuesta <paramref name="cost"/>).</summary>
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

    /// <summary>Trabajar cansa un poquito y le gusta un poquito.</summary>
    private void Work(float energy, double xp)
    {
        // Trabajo feliz: a veces no se cansa, y siempre le alegra más.
        var happy = Has("e_happy");
        if (happy && rng.NextDouble() < 0.2)
            energy = 0;
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + (happy ? 1.4f : 0.4f));
        sim.Pet.GardenWork++;
        FarmXp(xp);
        sim.Touch();
    }

    // ---------------- Acciones ----------------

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

    /// <summary>Riega todo lo que lo necesita. Devuelve cuántas ha regado.</summary>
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

    /// <summary>Cosecha una parcela. La del mayordomo Paissa no gasta energía ni necesita al moogle, pero da lo mismo.</summary>
    private GardenResult Harvest(int index, bool butler, bool quiet = false)
    {
        if (!butler && CanWork(HarvestEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || GardenCatalog.Get(p.Crop) is not { } crop || p.Dead)
            return GardenResult.Nothing;
        if (!IsRipe(p, crop))
            return GardenResult.NotReady;

        // Si el Paissa tuvo que salvarla de la sed, sale normal: regar a tiempo sigue siendo cosa tuya.
        var quality = QualityOf(p, crop, (Has("m_eye") ? 0.1f : 0) + DecorBonus(d => d.QualityBoost), Has("p_guardian"));
        // La que salvó el Paissa sale normal; con la regadera grande, hasta de plata.
        if (p.ButlerSaved)
            quality = ButlerHas(3) && quality >= CropQuality.Silver ? CropQuality.Silver : CropQuality.Normal;
        // Varias unidades solo las plantas que vuelven a dar fruto (si no, las de una sola cosecha con forma de mata valdrían el triple).
        var amount = crop.Regrow > 1 && crop.Shape is CropShape.Vine or CropShape.Bush or CropShape.Tree ? 2 + rng.Next(2) : 1;
        if (Has("m_abundant") && rng.NextDouble() < 0.3)
            amount++;
        // Adornos de cosecha abundante: un tanto por ciento de una unidad más.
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

    // ---------------- Mayordomo Paissa ----------------

    /// <summary>Lo que cuesta reclutar al Paissa (además de los cinco objetos de aventura).</summary>
    public const int ButlerPrice = 3000;

    /// <summary>Segundos que tarda en ir hasta una parcela madura antes de recogerla.</summary>
    public const float ButlerWalkSeconds = 3.5f;

    /// <summary>Lo que tarda en llegar a una parcela: con las zapatillas, bastante menos.</summary>
    public float ButlerWalkTime => ButlerHas(1) ? 2.2f : ButlerWalkSeconds;

    /// <summary>Mejoras del Paissa, en orden: nueces y tesoros de aventura de esa rareza o mejor que gastan.</summary>
    public static readonly (string Id, int Nuts, Rarity Rarity, int Treasures)[] ButlerUpgrades =
    {
        ("shoes", 1200, Rarity.Common, 4),
        ("lens", 2000, Rarity.Rare, 3),
        ("can", 3000, Rarity.Epic, 2),
    };

    /// <summary>Tiene ya la mejora número <paramref name="level"/> (1 = zapatillas, 2 = lupa, 3 = regadera grande).</summary>
    public bool ButlerHas(int level) => Data.Butler && Data.ButlerLevel >= level;

    /// <summary>La próxima mejora que se puede comprar (null si ya las tiene todas o no tiene Paissa).</summary>
    public (string Id, int Nuts, Rarity Rarity, int Treasures)? NextButlerUpgrade =>
        Data.Butler && Data.ButlerLevel < ButlerUpgrades.Length ? ButlerUpgrades[Data.ButlerLevel] : null;

    /// <summary>Tesoros que tiene de esa rareza o mejor (los que se pueden gastar en una mejora).</summary>
    public int TreasuresFor(Rarity rarity) => sim.Adventure.Data.Treasures
        .Where(kv => AdventureCatalog.Treasure(kv.Key) is { } d && d.Rarity >= rarity)
        .Sum(kv => kv.Value);

    public bool CanUpgradeButler => NextButlerUpgrade is { } up && sim.Profile.Nuts >= up.Nuts && TreasuresFor(up.Rarity) >= up.Treasures;

    /// <summary>
    /// Compra la próxima mejora del Paissa: gasta las nueces y los tesoros (primero los de menos valor, para no
    /// gastarle los buenos).
    /// </summary>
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

    /// <summary>Horas con bichos a partir de las que el Paissa (con la lupa) va a quitarlos: los recién llegados te los deja a ti.</summary>
    public const float ButlerPestHours = 1f;

    /// <summary>Parcela con bichos desde hace rato: el Paissa con la lupa irá a quitarlos.</summary>
    public bool ButlerMustClean(int index) => ButlerHas(2) && Plot(index) is { Pests: > 0 } p && !p.Empty && !p.Dead && p.PestHours >= ButlerPestHours;

    /// <summary>Quita los bichos de una parcela (sin gastar energía ni contar como tuyo).</summary>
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

    /// <summary>Con el juego cerrado: limpia de golpe todas las que lleven rato con bichos.</summary>
    private void ButlerCleanAll()
    {
        for (var i = 0; i < OpenPlots; i++)
            ButlerClean(i, true);
    }

    /// <summary>Parcela a la que va a recoger (-1 = ninguna: se pasea y canta).</summary>
    public int ButlerTarget { get; private set; } = -1;

    /// <summary>Segundos que le quedan para llegar a la parcela.</summary>
    public float ButlerWalkLeft { get; private set; }

    /// <summary>Va a la parcela a regarla de urgencia.</summary>
    public bool ButlerWatering { get; private set; }

    /// <summary>Va a la parcela a quitarle los bichos (con la lupa).</summary>
    public bool ButlerCleaning { get; private set; }

    /// <summary>Salud por debajo de la cual el Paissa riega una planta seca, para que no se muera.</summary>
    public const float ButlerRescueHealth = 50;

    /// <summary>Agua que le echa al regarla de urgencia: media regadera.</summary>
    public const float ButlerRescueWater = 0.5f;

    /// <summary>Con la regadera grande riega antes (con más salud) y la deja llena.</summary>
    public float ButlerRescueAt => ButlerHas(3) ? 70 : ButlerRescueHealth;

    public float ButlerRescueAmount => ButlerHas(3) ? 1f : ButlerRescueWater;

    /// <summary>Planta seca a punto de morirse de sed: el Paissa la regará.</summary>
    public bool ButlerMustWater(int index) => Data.Butler && Plot(index) is { } p && !p.Empty && !p.Dead && p.Water <= 0 && p.Health < ButlerRescueAt;

    private float butlerRest;

    /// <summary>Le faltan objetos o nueces para reclutarlo.</summary>
    public bool CanRecruitButler => !Data.Butler
        && AdventureCatalog.PaissaParts.All(p => sim.Adventure.Data.PaissaParts.Contains(p.Id))
        && sim.Profile.Nuts >= ButlerPrice;

    /// <summary>Le pone un aspecto (tiene que ser tuyo).</summary>
    public bool DressButler(string id)
    {
        if (id != "paissa_none" && (Catalog.Get(id) is not { Kind: ItemKind.PaissaSkin } || !sim.Has(id)))
            return false;
        Data.ButlerSkin = id == "paissa_none" ? null : id;
        sim.Touch();
        return true;
    }

    /// <summary>Recluta al Paissa: gasta las nueces y los cinco objetos.</summary>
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

    /// <summary>Para pruebas (código secreto): consigue los cinco objetos y recluta al Paissa sin pagar. Falso si ya lo tenía.</summary>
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

    /// <summary>Al cargar otro moogle: el Paissa no sigue yendo a una parcela del huerto anterior.</summary>
    internal void ResetButlerWalk()
    {
        ButlerTarget = -1;
        ButlerWalkLeft = 0;
        ButlerWatering = ButlerCleaning = false;
        butlerRest = 0;
    }

    /// <summary>
    /// Para pruebas (código secreto): quita el Paissa y lo deja todo como antes de conseguirlo:
    /// sin objetos, sin cosechas suyas, sin mejoras y con el reclutamiento por hacer. Los logros ya ganados se quedan.
    /// Falso si no había nada que quitar.
    /// </summary>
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

    /// <summary>
    /// El Paissa trabaja: con el juego abierto va a cada parcela madura (tarda un poco en llegar) y la recoge;
    /// con el juego cerrado lo recoge todo de golpe al volver.
    /// </summary>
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

    /// <summary>
    /// Riego de urgencia: media regadera a una planta seca que se está muriendo. No gasta energía ni cuenta como
    /// riego tuyo (ni experiencia ni diarias), y la planta queda marcada para que su cosecha salga normal.
    /// </summary>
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

    /// <summary>Con el juego cerrado: riega de golpe todas las que se estén muriendo de sed.</summary>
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

        // Lo urgente primero: una planta que se muere de sed; después, los bichos (con la lupa) y lo que esté maduro.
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

    /// <summary>Calidad: salud, días sin agua, enfermedad, abono y lluvia.</summary>
    private static CropQuality QualityOf(PlotData p, CropDef crop, float bonus, bool pestsHarmless)
    {
        var need = Math.Max(1, NeedHours(p, crop));
        var pests = pestsHarmless ? 0 : p.PestHours / need * 0.5f;
        var score = (p.Health / 100f) - (p.DryHours / need * 0.6f) - (p.SickHours / need * 0.8f) - pests + (FertilizerCatalog.On(p)?.Quality ?? 0) + (p.Rained ? 0.05f : 0) + bonus;
        // La salud llena ya da 1: plata con algún bono pequeño (lluvia, adornos), oro hace falta abono o varios bonos.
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
        // Ya madura no se abona: el abono no tendría tiempo de hacer nada (y subiría la calidad de golpe).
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

    /// <summary>Quita una planta muerta (o una viva, si se quiere replantar).</summary>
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

    // ---------------- Tienda y cesta ----------------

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

    /// <summary>Cuántas unidades de esa cosecha hay en la cesta.</summary>
    public int BasketCount(string key) => Data.Basket.TryGetValue(key, out var n) ? n : 0;

    /// <summary>Saca una unidad de la cesta para comérsela (no da nueces).</summary>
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

    /// <summary>Precio de venta con las habilidades de Comercio (Regateo, Marca kupo y Rey del mercado).</summary>
    public int Price(string key)
    {
        var (crop, q) = GardenCatalog.ParseKey(key);
        if (GardenCatalog.Get(crop) is not { } c)
            return 0;
        var quality = Has("m_king") ? q switch { CropQuality.Gold => 1.8f, CropQuality.Silver => 1.5f, _ => 1f } : GardenCatalog.SellMultiplier(q);
        var bonus = 1f + (Has("m_haggle") ? 0.1f : 0) + (Has("m_brand") ? 0.15f : 0) + DecorBonus(d => d.SellBoost);
        return (int)MathF.Round(c.SellPrice * quality * bonus);
    }

    /// <summary>Semillas un 20 % más baratas con Semillas de oferta.</summary>
    public int SeedPrice(CropDef crop) => Has("m_seeds") ? Math.Max(1, (int)MathF.Round(crop.SeedPrice * 0.8f)) : crop.SeedPrice;

    /// <summary>Vende la cosecha de la cesta por nueces kupo. Devuelve las nueces ganadas.</summary>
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

    /// <summary>
    /// Pone o quita un adorno. La valla, el camino, las luces y la abonera, de uno en uno; de lo demás se pueden tener varios
    /// a la vez, sueltos por el prado. Si tiene bono y aún no hay tres activos, su bono se activa solo. Falso si ya no cabe.
    /// </summary>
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

    // ---------------- Abonera ----------------

    /// <summary>La abonera puesta (si hay), con lo que hace: Lombrices felices la acelera un 30 % y le deja guardar 2 sacos más.</summary>
    public CompostDef? CompostBin
    {
        get
        {
            if (!Data.Decor.TryGetValue(GardenSlot.Compost, out var id) || GardenCatalog.Compost(id) is not { } c)
                return null;
            return Has("p_worms") ? new CompostDef(c.Hours / 1.3f, c.Cap + 2) : c;
        }
    }

    /// <summary>La abonera hace abono con el tiempo (también con el juego cerrado). Llena, se para.</summary>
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

    /// <summary>Lo que falta para el siguiente saco (0 si está llena o no hay abonera).</summary>
    public float CompostLeft => CompostBin is { } bin && Data.CompostReady < bin.Cap ? Math.Max(0, bin.Hours - Data.CompostHours) : 0;

    /// <summary>Recoge el abono de la abonera (no cansa). Devuelve los sacos recogidos.</summary>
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

    // ---------------- Árboles frutales ----------------

    /// <summary>Los huecos de árbol, también los que aún no se han abierto (ver <see cref="OpenTrees"/>).</summary>
    public List<OrchardTree> Orchard
    {
        get
        {
            while (Data.Orchard.Count < GardenCatalog.OrchardSlots)
                Data.Orchard.Add(new OrchardTree());
            return Data.Orchard;
        }
    }

    /// <summary>Si el árbol de ese hueco ya ha crecido (da fruta).</summary>
    public bool TreeGrown(int slot) => Orchard[slot] is { Tree: { } id } o && GardenCatalog.Tree(id) is { } def && o.Grown >= def.GrowHours;

    /// <summary>Cuánto ha crecido (de 0 a 1).</summary>
    public float TreeProgress(int slot) => Orchard[slot] is { Tree: { } id } o && GardenCatalog.Tree(id) is { } def ? Math.Clamp(o.Grown / def.GrowHours, 0, 1) : 0;

    /// <summary>Horas que faltan para que crezca, o para la siguiente tanda de fruta (0 si está lleno).</summary>
    public float TreeLeft(int slot)
    {
        if (Orchard[slot] is not { Tree: { } id } o || GardenCatalog.Tree(id) is not { } def)
            return 0;
        if (o.Grown < def.GrowHours)
            return def.GrowHours - o.Grown;
        return o.Ready >= def.Cap ? 0 : Math.Max(0, def.FruitHours - o.FruitHours);
    }

    /// <summary>Si tiene ese árbol para plantar (comprado, ganado con un logro o traído de aventura).</summary>
    public bool HasTree(string id) => sim.Has(id);

    /// <summary>Si ese tipo de árbol ya está plantado en algún hueco.</summary>
    public bool TreeInUse(string id) => Orchard.Any(o => o.Tree == id);

    /// <summary>Planta un árbol en un hueco libre. Cada árbol tuyo se puede tener plantado una vez.</summary>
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

    /// <summary>Arranca el árbol de un hueco (se puede volver a plantar, pero empieza a crecer de cero).</summary>
    public bool UprootTree(int slot)
    {
        if (slot < 0 || slot >= GardenCatalog.OrchardSlots || Orchard[slot].Tree == null)
            return false;
        Orchard[slot] = new OrchardTree();
        Data.Moved.Remove("orchard" + slot);
        sim.Touch();
        return true;
    }

    /// <summary>Los árboles crecen y, ya crecidos, van echando fruta (también con el juego cerrado).</summary>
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

    /// <summary>
    /// Recoge la fruta de un árbol: cada tanda va a la cesta (a veces de plata u oro) y puede traer una semilla del fruto.
    /// Devuelve lo recogido y las semillas (vacío si no había nada).
    /// </summary>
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

    // ---------------- Minijuegos ----------------

    /// <summary>Energía que cuesta cada minijuego del huerto (se paga al empezar).</summary>
    public const float PestGameCost = 4;
    public const float TreeGameCost = 3;

    /// <summary>Horas que hay que esperar para volver a sacudir el árbol.</summary>
    public const double TreeCooldownHours = 3;

    /// <summary>Parcelas con bichos.</summary>
    public int PestPlots => Data.Plots.Take(OpenPlots).Count(p => p.Pests > 0 && !p.Dead && !p.Empty);

    /// <summary>Segundos que dura «Aplasta bichos» (5 más con Martillo firme).</summary>
    public float PestGameSeconds => Has("p_hammer") ? 35 : 30;

    /// <summary>Empieza «Aplasta bichos»: tiene que haber plaga y energía.</summary>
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

    /// <summary>
    /// Fin de «Aplasta bichos». <paramref name="cleaned"/>: parcelas que se han quedado sin bichos;
    /// con Guardián del huerto se limpian todas. Devuelve el abono ganado con Cazabichos.
    /// </summary>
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

        // Darle a las mariquitas le da pena.
        if (friendsHit > 0)
            sim.Pet.Happiness = Math.Max(0, sim.Pet.Happiness - (friendsHit * 2));
        else
            sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy(3));
        if (Level > before)
            Event?.Invoke(new GardenEvent(GardenEventKind.LevelUp, -1, Amount: Level));
        sim.Touch();
        return fert;
    }

    /// <summary>Cuánto falta para poder sacudir el árbol otra vez (cero: ya se puede).</summary>
    public TimeSpan TreeWait(DateTime nowUtc)
    {
        var left = Data.LastTreeGame.AddHours(TreeCooldownHours) - nowUtc;
        // Si el reloj se ha atrasado, no se queda esperando de más.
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

    /// <summary>
    /// Fin de «Sacude el árbol»: cada 4 frutas buenas, una cosecha a la cesta (como mucho 3, más 1 de oro si coge doradas), de las frutas que ha cogido;
    /// las doradas salen de oro. Cazabichos da una más. Devuelve lo que ha ido a la cesta.
    /// </summary>
    public List<(string Crop, CropQuality Quality)> FinishTreeGame(int fruits, int golden, IReadOnlyList<string>? picked = null)
    {
        Data.TreeCaught += fruits;
        Data.TreeGolden += golden;
        var got = new List<(string, CropQuality)>();
        // El premio sale de lo que ha cogido, no de toda la tienda: como mucho 3 y 1 de oro.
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

    // ---------------- Colocar adornos ----------------

    /// <summary>Adornos que se pueden mover por la escena (la valla, el camino y las luces van de lado a lado).</summary>
    public static bool Movable(GardenSlot slot) => slot is GardenSlot.Scarecrow or GardenSlot.Left or GardenSlot.Right or GardenSlot.Corner or GardenSlot.Pots or GardenSlot.Compost or GardenSlot.Orchard;

    /// <summary>
    /// Mueve un adorno. X: de 0 a 1, en el centro del huerto; de -1 a 0, en el prado de la izquierda, y de 1 a 2, en el de la derecha.
    /// Y: fracción del alto.
    /// </summary>
    public void Move(string id, float x, float y)
    {
        Data.Moved[id] = new FurniturePos { X = Math.Clamp(x, -0.97f, 1.97f), Y = Math.Clamp(y, 0.5f, 0.99f) };
    }

    /// <summary>Devuelve un adorno a su sitio de siempre.</summary>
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
