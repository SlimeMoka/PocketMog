using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum ItemKind
{
    Food,
    Toy,
    Furniture,
    Background,
    Skin,
    Title,
    GardenDecor,

    /// <summary>Árbol frutal del huerto (se planta en uno de los dos huecos de árbol).</summary>
    GardenTree,

    /// <summary>Aspecto del mayordomo Paissa.</summary>
    PaissaSkin,
}

/// <summary>Hueco de la habitación donde va un mueble (uno por hueco).</summary>
public enum Slot
{
    None,
    FloorLeft,
    FloorRight,
    WallLeft,
    WallRight,
    Rug,
    Ceiling,
    FloorBack,

    /// <summary>Esquina de abajo a la derecha, delante de todo (algunas camas bajas).</summary>
    FloorFront,

    // Sitios de más de la casa ancha (ver FurnitureSpots). Siempre al final: se guardan en la partida.
    WallFarLeft,
    WallFarRight,
    CeilingLeft,
    CeilingRight,
    FloorFarLeft,
    FloorFarRight,
    FloorBackRight,
}

/// <summary>Parte del moogle que cambia una skin.</summary>
public enum SkinPart
{
    None,
    Fur,
    Pom,
    Wings,
    Hat,
    Accessory,
    Outfit,
}

/// <summary>
/// Un objeto del juego. El nombre se traduce con la clave "item.{Id}".
/// Price 0 y sin logro = se tiene desde el principio. Con <see cref="Achievement"/> solo se gana con ese logro.
/// </summary>
public sealed record ItemDef(string Id, ItemKind Kind, int Price)
{
    public string? Achievement { get; init; }

    // Comida: lo que suma (o resta) a cada necesidad.
    public float Hunger { get; init; }

    public float Happy { get; init; }

    public float Health { get; init; }

    public float Energy { get; init; }

    public float Hygiene { get; init; }

    public bool Sweet { get; init; }

    public bool Medicine { get; init; }

    // Mueble.
    public Slot Slot { get; init; }

    /// <summary>Mueble de descanso: cuánto más rápido recupera energía durmiendo (0.5 = +50 %).</summary>
    public float SleepBonus { get; init; }

    /// <summary>Mueble para estar tirado: cuánta menos energía gasta despierto (0.2 = -20 %).</summary>
    public float AwakeSave { get; init; }

    // Bonos pequeños (0,02 = 2 %) de muebles puestos en la casa. Varios del mismo tipo se suman, con tope.
    /// <summary>La felicidad baja este tanto más despacio.</summary>
    public float HappySave { get; init; }

    /// <summary>El hambre baja este tanto más despacio.</summary>
    public float HungerSave { get; init; }

    /// <summary>La higiene baja este tanto más despacio.</summary>
    public float HygieneSave { get; init; }

    /// <summary>La salud se recupera este tanto más deprisa.</summary>
    public float HealthBoost { get; init; }

    /// <summary>Gana cariño este tanto más deprisa.</summary>
    public float LoveBoost { get; init; }

    // Bonos pequeños de adornos puestos en el huerto.
    /// <summary>Los cultivos crecen este tanto más deprisa.</summary>
    public float GrowBoost { get; init; }

    /// <summary>La tierra se seca este tanto más despacio.</summary>
    public float WaterSave { get; init; }

    /// <summary>Las plantas enferman este tanto menos.</summary>
    public float SickSave { get; init; }

    /// <summary>La cosecha se vende este tanto más cara.</summary>
    public float SellBoost { get; init; }

    /// <summary>Las cosechas salen de mejor calidad (plata y oro) en este tanto.</summary>
    public float QualityBoost { get; init; }

    /// <summary>Más probabilidad de una unidad de más al cosechar.</summary>
    public float YieldBoost { get; init; }

    /// <summary>Salen este tanto menos plagas.</summary>
    public float PestSave { get; init; }

    /// <summary>Tiene algún bono (además de los de descanso).</summary>
    public bool HasBonus => HappySave > 0 || HungerSave > 0 || HygieneSave > 0 || HealthBoost > 0 || LoveBoost > 0 || GrowBoost > 0 || WaterSave > 0 || SickSave > 0 || SellBoost > 0 || QualityBoost > 0 || YieldBoost > 0 || PestSave > 0;

    /// <summary>Tiene algo que enseñar en azul: bonos pequeños o de descanso (camas, sofás, cojines). Los de descanso no cuentan para el límite.</summary>
    public bool ShowsBonus => HasBonus || SleepBonus > 0 || AwakeSave > 0;

    // Skin.
    public SkinPart Part { get; init; }

    // Adorno del huerto.
    public GardenSlot GardenSlot { get; init; }

    /// <summary>Hallazgo de un mapa (ver <see cref="FindCatalog"/>): ni se vende ni se gana con logros.</summary>
    public bool Found { get; init; }

    /// <summary>Mueble único de aventura: solo lo trae el moogle de un sitio concreto (ni se vende ni se gana con logros).</summary>
    public string? AdvPlace { get; init; }

    /// <summary>Se gana en el pueblo: no cuenta para «todos los muebles».</summary>
    public bool Town { get; init; }

    /// <summary>Mueble de forja: solo sale a veces en la estantería de Mogferro, en La Fragua.</summary>
    public bool Smith { get; init; }

    /// <summary>Solo de la Edición Coleccionista (se consigue con un código de canje): se ve en la tienda, pero no se compra.</summary>
    public bool Collector { get; init; }

    /// <summary>Regalo de un código secreto: no se vende, se ve en la tienda como «solo con un código» y no cuenta para los logros.</summary>
    public bool Secret { get; init; }

    /// <summary>Solo se consigue con un código (Edición Coleccionista o código secreto).</summary>
    public bool CodeOnly => Collector || Secret;

    /// <summary>Precio en sellos kupo: solo se vende en el Bazar Kupo (tienda especial), no por nueces.</summary>
    public int StampPrice { get; init; }

    public bool Special => StampPrice > 0;

    /// <summary>Bebidas de energía: tras tomar una, hay que esperar estas horas para tomar otra (de cualquier tipo).</summary>
    public float CooldownHours { get; init; }

    public bool Boost => CooldownHours > 0;

    /// <summary>Plato cocinado en el huerto (no se vende en la tienda): además da un poco más de cariño.</summary>
    public bool Homemade { get; init; }

    public bool Starter => Price == 0 && Achievement == null && !Found && !CodeOnly && !Special && AdvPlace == null;

    public string NameKey => "item." + Id;
}

public static class Catalog
{
    public static readonly ItemDef[] Foods =
    {
        new("kupo_nut", ItemKind.Food, 5) { Hunger = 15, Happy = 2 },
        new("apple", ItemKind.Food, 10) { Hunger = 18, Happy = 3, Health = 2 },
        new("carrot", ItemKind.Food, 12) { Hunger = 16, Happy = 1, Health = 4 },
        new("bread", ItemKind.Food, 15) { Hunger = 25, Happy = 2 },
        new("milk", ItemKind.Food, 15) { Hunger = 12, Happy = 3, Health = 3, Energy = 3 },
        new("tea", ItemKind.Food, 30) { Hunger = 5, Happy = 5, Energy = 8, CooldownHours = 0.5f },
        new("onigiri", ItemKind.Food, 20) { Hunger = 28, Happy = 3 },
        new("fish", ItemKind.Food, 25) { Hunger = 30, Happy = 4, Health = 3 },
        new("salad", ItemKind.Food, 30) { Hunger = 20, Happy = 1, Health = 10 },
        new("ramen", ItemKind.Food, 40) { Hunger = 45, Happy = 8, Hygiene = -4 },
        new("cookie", ItemKind.Food, 12) { Hunger = 8, Happy = 8, Sweet = true },
        new("icecream", ItemKind.Food, 25) { Hunger = 10, Happy = 12, Sweet = true },
        new("pudding", ItemKind.Food, 30) { Hunger = 15, Happy = 12, Sweet = true },
        new("cake", ItemKind.Food, 45) { Hunger = 20, Happy = 15, Health = -2, Sweet = true },
        new("feast", ItemKind.Food, 150) { Hunger = 80, Happy = 25, Health = 10, Energy = 5 },
        new("medicine", ItemKind.Food, 40) { Health = 25, Happy = -5, Medicine = true },

        // Bebidas de energía: recuperan mucha energía, pero comparten una espera larga para que no se abuse.
        new("coffee", ItemKind.Food, 60) { Hunger = 2, Happy = 3, Energy = 30, CooldownHours = 4 },
        new("energy_drink", ItemKind.Food, 120) { Happy = 5, Health = -3, Energy = 50, CooldownHours = 8 },
        // Más energía = más espera (la espera es la misma para todas: tomar una bloquea las demás ese tiempo).
        new("tea_green", ItemKind.Food, 22) { Happy = 2, Energy = 8, CooldownHours = 0.5f },
        new("energy_bar", ItemKind.Food, 35) { Hunger = 6, Energy = 12, CooldownHours = 1 },
        new("trail_mix", ItemKind.Food, 45) { Hunger = 8, Happy = 2, Energy = 16, CooldownHours = 1.5f },
        new("choco_bar", ItemKind.Food, 55) { Hunger = 4, Happy = 6, Health = -1, Energy = 20, CooldownHours = 2 },
        new("ginseng_tea", ItemKind.Food, 80) { Health = 2, Energy = 25, CooldownHours = 3 },
        new("ether", ItemKind.Food, 250) { Energy = 80, Health = 2, CooldownHours = 16 },
        new("berry_smoothie", ItemKind.Food, 100) { Hunger = 10, Happy = 4, Energy = 40, CooldownHours = 6 },
        new("mega_bar", ItemKind.Food, 160) { Hunger = 12, Happy = 2, Energy = 60, CooldownHours = 11 },
        new("hi_ether", ItemKind.Food, 400) { Health = 3, Energy = 100, CooldownHours = 24 },

        // Bazar Kupo (se pagan con sellos kupo).
        new("food_goldnut", ItemKind.Food, 0) { StampPrice = 3, Hunger = 30, Happy = 10, Health = 5 },
        new("food_starcandy", ItemKind.Food, 0) { StampPrice = 4, Hunger = 8, Happy = 25, Energy = 10, Sweet = true },
        new("food_moonmilk", ItemKind.Food, 0) { StampPrice = 5, Hunger = 15, Happy = 8, Health = 5, Energy = 30 },
        new("food_pomcake", ItemKind.Food, 0) { StampPrice = 6, Hunger = 50, Happy = 30, Health = 5, Sweet = true },
    };

    /// <summary>Juguetes: Happy = alegría que da, Energy = lo que cansa (en positivo).</summary>
    public static readonly ItemDef[] Toys =
    {
        new("toy_ball", ItemKind.Toy, 0) { Happy = 15, Energy = 8 },
        new("toy_top", ItemKind.Toy, 130) { Happy = 14, Energy = 4 },
        new("toy_yarn", ItemKind.Toy, 100) { Happy = 16, Energy = 6 },
        new("toy_bubbles", ItemKind.Toy, 160) { Happy = 18, Energy = 5 },
        new("toy_plush", ItemKind.Toy, 260) { Happy = 22, Energy = 3 },
        new("toy_drum", ItemKind.Toy, 330) { Happy = 26, Energy = 6 },
        new("toy_kite", ItemKind.Toy, 360) { Happy = 30, Energy = 8 },
        new("toy_duck", ItemKind.Toy, 0) { Happy = 25, Energy = 4, Achievement = "clean_25" },

        // Bazar Kupo.
        new("toy_balloon", ItemKind.Toy, 0) { StampPrice = 12, Happy = 26, Energy = 3 },
        new("toy_wand", ItemKind.Toy, 0) { StampPrice = 15, Happy = 30, Energy = 5 },
        new("toy_rocket", ItemKind.Toy, 0) { StampPrice = 20, Happy = 36, Energy = 7 },
    };

    public static readonly ItemDef[] Furniture =
    {
        new("furn_bed", ItemKind.Furniture, 330) { Slot = Slot.FloorLeft, SleepBonus = 0.5f },
        new("furn_bookshelf", ItemKind.Furniture, 390) { Slot = Slot.FloorLeft, HappySave = 0.04f },
        new("furn_fireplace", ItemKind.Furniture, 590) { Slot = Slot.FloorLeft, HealthBoost = 0.06f },
        new("furn_orchestrion", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "minigame_master", HappySave = 0.06f },
        new("furn_toybox", ItemKind.Furniture, 260) { Slot = Slot.FloorRight, HappySave = 0.04f },
        new("furn_bathtub", ItemKind.Furniture, 390) { Slot = Slot.FloorRight, HygieneSave = 0.06f },
        new("furn_plant", ItemKind.Furniture, 160) { Slot = Slot.FloorRight, HygieneSave = 0.04f },
        new("furn_lamp", ItemKind.Furniture, 130) { Slot = Slot.FloorRight },
        new("furn_window", ItemKind.Furniture, 0) { Slot = Slot.WallLeft },
        new("furn_painting", ItemKind.Furniture, 230) { Slot = Slot.WallLeft, HappySave = 0.03f },
        new("furn_clock", ItemKind.Furniture, 200) { Slot = Slot.WallRight },
        new("furn_shelf", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "achv_10" },
        new("furn_rug_red", ItemKind.Furniture, 0) { Slot = Slot.Rug },
        new("furn_rug_blue", ItemKind.Furniture, 120) { Slot = Slot.Rug },
        new("furn_cushion", ItemKind.Furniture, 210) { Slot = Slot.Rug, SleepBonus = 0.2f },
        new("furn_wardrobe", ItemKind.Furniture, 420) { Slot = Slot.FloorLeft, HygieneSave = 0.04f },
        new("furn_aquarium", ItemKind.Furniture, 550) { Slot = Slot.FloorLeft, HappySave = 0.05f },
        new("furn_piano", ItemKind.Furniture, 780) { Slot = Slot.FloorLeft, HappySave = 0.06f },
        new("furn_cactus", ItemKind.Furniture, 120) { Slot = Slot.FloorRight },
        new("furn_globe", ItemKind.Furniture, 290) { Slot = Slot.FloorRight },
        new("furn_primal", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "extreme_10" },
        new("furn_crystal", ItemKind.Furniture, 490) { Slot = Slot.FloorRight, HealthBoost = 0.05f },
        new("furn_mirror", ItemKind.Furniture, 260) { Slot = Slot.WallLeft, HygieneSave = 0.03f },
        new("furn_map", ItemKind.Furniture, 210) { Slot = Slot.WallLeft },
        new("furn_roulette", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "roulette_10" },
        new("furn_calendar", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "daily_all_7" },
        new("furn_poster", ItemKind.Furniture, 180) { Slot = Slot.WallRight },
        new("furn_plantshelf", ItemKind.Furniture, 230) { Slot = Slot.WallRight, HealthBoost = 0.02f },
        new("furn_trophy", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "fish_20" },
        new("furn_lake_tank", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "lake_species_36" },
        new("furn_platinum_fish", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "lake_platinum" },
        new("furn_bug_case", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "woods_species_40" },
        new("furn_firefly_jar", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "woods_platinum" },
        new("furn_stove", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "cook_100" },
        new("furn_beast_case", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "bestiary_gold" },
        new("furn_tower_model", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "tower_30" },
        new("furn_treasure", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, Achievement = "adv_treasures_all" },

        // Del pueblo: el regalo de cada vecino al acabar su historia, las piezas del museo y las fotos firmadas.
        new("furn_town_pot", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "story_pukla", HungerSave = 0.05f, Town = true },
        new("furn_town_tent", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "story_mogtaro", HappySave = 0.05f, Town = true },
        new("furn_town_lectern", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, Achievement = "story_kupalo", HappySave = 0.04f, Town = true },
        new("furn_town_harp", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "story_momimo", HappySave = 0.06f, Town = true },
        new("furn_town_mailbox", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "story_pomkin", LoveBoost = 0.04f, Town = true },
        new("furn_town_throne", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, Achievement = "story_moppo", AwakeSave = 0.25f, SleepBonus = 0.2f, Town = true },
        new("furn_town_anvil", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "story_mogferro", HealthBoost = 0.05f, Town = true },
        new("furn_town_paw", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, Achievement = "story_relikupo", LoveBoost = 0.04f, Town = true },
        // De forja: los vende Mogferro cuando le salen.
        new("furn_smith_armor", ItemKind.Furniture, 520) { Slot = Slot.FloorLeft, HappySave = 0.04f, Town = true, Smith = true },
        new("furn_smith_sword", ItemKind.Furniture, 680) { Slot = Slot.FloorBack, LoveBoost = 0.05f, Town = true, Smith = true },
        new("furn_smith_brazier", ItemKind.Furniture, 420) { Slot = Slot.FloorRight, HealthBoost = 0.05f, Town = true, Smith = true },
        new("furn_smith_shield", ItemKind.Furniture, 460) { Slot = Slot.WallLeft, HappySave = 0.04f, Town = true, Smith = true },
        new("furn_smith_horseshoe", ItemKind.Furniture, 340) { Slot = Slot.WallRight, LoveBoost = 0.03f, Town = true, Smith = true },
        new("furn_smith_lamp", ItemKind.Furniture, 560) { Slot = Slot.Ceiling, HappySave = 0.05f, Town = true, Smith = true },
        new("furn_museum_tank", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "museum_30", HappySave = 0.05f, Town = true },
        new("furn_museum_dragon", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, Achievement = "museum_100", HappySave = 0.05f, Town = true },
        new("furn_museum_urn", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "museum_230", HygieneSave = 0.05f, Town = true },
        new("furn_museum_statue", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "museum_300", LoveBoost = 0.06f, Town = true },
        new("furn_farm_tractor", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "farm_tractor_max", HappySave = 0.06f, Town = true },
        new("furn_farm_rug", ItemKind.Furniture, 0) { Slot = Slot.Rug, Achievement = "farm_beasts_all", LoveBoost = 0.04f, Town = true },
        new("furn_farm_churn", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "farm_goods_100", HungerSave = 0.04f, Town = true },
        new("furn_farm_vane", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "farm_crows_30", HappySave = 0.03f, Town = true },
        new("furn_club_castle", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, Achievement = "sand_castle", HappySave = 0.04f, Town = true },
        new("furn_club_globe", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, Achievement = "sky_all", LoveBoost = 0.05f, Town = true },
        new("furn_duo_oven", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "duo_oven", HungerSave = 0.03f, Town = true },
        new("furn_duo_race", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "duo_race", HappySave = 0.03f, Town = true },
        new("furn_duo_drawer", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "duo_drawer", LoveBoost = 0.03f, Town = true },
        new("furn_duo_anthem", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "duo_anthem", HappySave = 0.03f, Town = true },
        new("furn_case_board", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "case_6", HappySave = 0.04f, Town = true },
        new("furn_photo_pukla", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "heart_pukla", LoveBoost = 0.01f, Town = true },
        new("furn_photo_mogtaro", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "heart_mogtaro", LoveBoost = 0.01f, Town = true },
        new("furn_photo_kupalo", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "heart_kupalo", LoveBoost = 0.01f, Town = true },
        new("furn_photo_momimo", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "heart_momimo", LoveBoost = 0.01f, Town = true },
        new("furn_photo_pomkin", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "heart_pomkin", LoveBoost = 0.01f, Town = true },
        new("furn_photo_moppo", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "heart_moppo", LoveBoost = 0.01f, Town = true },
        new("furn_photo_mogferro", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, Achievement = "heart_mogferro", LoveBoost = 0.01f, Town = true },
        new("furn_photo_relikupo", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "heart_relikupo", LoveBoost = 0.01f, Town = true },
        new("furn_banner", ItemKind.Furniture, 0) { Slot = Slot.WallRight, Achievement = "raid_10" },
        new("furn_rug_round", ItemKind.Furniture, 160) { Slot = Slot.Rug },
        new("furn_rug_star", ItemKind.Furniture, 260) { Slot = Slot.Rug, HappySave = 0.02f },
        new("furn_beanbag", ItemKind.Furniture, 310) { Slot = Slot.Rug, HappySave = 0.03f },
        new("furn_chandelier", ItemKind.Furniture, 650) { Slot = Slot.Ceiling, HappySave = 0.04f },
        new("furn_garland", ItemKind.Furniture, 160) { Slot = Slot.Ceiling, HappySave = 0.02f },
        new("furn_mobile", ItemKind.Furniture, 230) { Slot = Slot.Ceiling },
        new("furn_paperlanterns", ItemKind.Furniture, 290) { Slot = Slot.Ceiling, HappySave = 0.03f },
        new("furn_teatable", ItemKind.Furniture, 230) { Slot = Slot.FloorBack, HungerSave = 0.04f },
        new("furn_chest", ItemKind.Furniture, 260) { Slot = Slot.FloorBack, HungerSave = 0.03f },
        new("furn_stampbook", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, Achievement = "stamps_100" },
        new("furn_easel", ItemKind.Furniture, 340) { Slot = Slot.FloorBack, HappySave = 0.03f },
        new("furn_plush", ItemKind.Furniture, 390) { Slot = Slot.FloorBack, LoveBoost = 0.05f },

        // Camas (a la izquierda): duerme más rápido. Cuanto mejor la cama, más se nota.
        new("furn_bed_straw", ItemKind.Furniture, 160) { Slot = Slot.FloorFront, SleepBonus = 0.2f },
        new("furn_bed_hammock", ItemKind.Furniture, 260) { Slot = Slot.FloorLeft, SleepBonus = 0.35f },
        new("furn_bed_bunk", ItemKind.Furniture, 490) { Slot = Slot.FloorLeft, SleepBonus = 0.6f },
        new("furn_bed_cloud", ItemKind.Furniture, 780) { Slot = Slot.FloorFront, SleepBonus = 0.75f },
        new("furn_bed_canopy", ItemKind.Furniture, 1150) { Slot = Slot.FloorLeft, SleepBonus = 0.9f },
        new("furn_bed_royal", ItemKind.Furniture, 1800) { Slot = Slot.FloorLeft, SleepBonus = 1.1f },

        // Sofás (al fondo): gasta menos energía despierto y echa mejores siestas.
        new("furn_sofa_bench", ItemKind.Furniture, 130) { Slot = Slot.FloorBack, AwakeSave = 0.08f, SleepBonus = 0.05f },
        new("furn_sofa_armchair", ItemKind.Furniture, 260) { Slot = Slot.FloorBack, AwakeSave = 0.12f, SleepBonus = 0.1f },
        new("furn_sofa_chester", ItemKind.Furniture, 460) { Slot = Slot.FloorBack, AwakeSave = 0.18f, SleepBonus = 0.15f },
        new("furn_sofa_corner", ItemKind.Furniture, 650) { Slot = Slot.FloorBack, AwakeSave = 0.22f, SleepBonus = 0.2f },
        new("furn_sofa_chaise", ItemKind.Furniture, 980) { Slot = Slot.FloorBack, AwakeSave = 0.28f, SleepBonus = 0.25f },
        new("furn_sofa_cloud", ItemKind.Furniture, 1450) { Slot = Slot.FloorBack, AwakeSave = 0.35f, SleepBonus = 0.3f },

        // Bazar Kupo.
        new("furn_rug_pom", ItemKind.Furniture, 0) { Slot = Slot.Rug, StampPrice = 18, LoveBoost = 0.03f },
        new("furn_starwindow", ItemKind.Furniture, 0) { Slot = Slot.WallLeft, StampPrice = 20, HealthBoost = 0.04f },
        new("furn_musicbox", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, StampPrice = 25, HappySave = 0.05f },
        new("furn_pomfountain", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, StampPrice = 30, HygieneSave = 0.05f },
        new("furn_aurora", ItemKind.Furniture, 0) { Slot = Slot.Ceiling, StampPrice = 35, HappySave = 0.06f },
        new("furn_mogthrone", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, StampPrice = 45, LoveBoost = 0.06f },

        // Muebles únicos de aventura (uno por sitio; los trae el moogle de allí).
        new("furn_adv_flowerpot", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, AdvPlace = "meadow", HappySave = 0.03f },
        new("furn_adv_lantern", ItemKind.Furniture, 0) { Slot = Slot.Ceiling, AdvPlace = "forest", HappySave = 0.04f },
        new("furn_adv_shell", ItemKind.Furniture, 0) { Slot = Slot.FloorRight, AdvPlace = "coast", HygieneSave = 0.05f },
        new("furn_adv_geode", ItemKind.Furniture, 0) { Slot = Slot.FloorBack, AdvPlace = "cave", HealthBoost = 0.05f },
        new("furn_adv_statue", ItemKind.Furniture, 0) { Slot = Slot.FloorLeft, AdvPlace = "ruins", LoveBoost = 0.06f },
        new("furn_adv_banner", ItemKind.Furniture, 0) { Slot = Slot.WallRight, AdvPlace = "mountain", HappySave = 0.05f },
    };

    public static readonly ItemDef[] Backgrounds =
    {
        new("bg_house", ItemKind.Background, 0),
        new("bg_meadow", ItemKind.Background, 390),
        new("bg_snow", ItemKind.Background, 520),
        new("bg_beach", ItemKind.Background, 650),
        new("bg_night", ItemKind.Background, 0) { Achievement = "sleep_25" },
        new("bg_crystal", ItemKind.Background, 0) { Achievement = "adult" },
        new("bg_saucer", ItemKind.Background, 0) { Achievement = "nuts_5000" },

        // Interiores, de lo más humilde a lo más lujoso.
        new("bg_in_attic", ItemKind.Background, 200),
        new("bg_in_cabin", ItemKind.Background, 290),
        new("bg_in_cottage", ItemKind.Background, 360),
        new("bg_in_inn", ItemKind.Background, 440),
        new("bg_in_kitchen", ItemKind.Background, 520),
        new("bg_in_workshop", ItemKind.Background, 590),
        new("bg_in_nursery", ItemKind.Background, 650),
        new("bg_in_library", ItemKind.Background, 780),
        new("bg_in_tea", ItemKind.Background, 910),
        new("bg_in_greenhouse", ItemKind.Background, 1050),
        new("bg_in_observatory", ItemKind.Background, 1250),
        new("bg_in_ballroom", ItemKind.Background, 1550),
        new("bg_in_throne", ItemKind.Background, 1950),
        new("bg_in_crystal", ItemKind.Background, 2450),
        new("bg_in_royal", ItemKind.Background, 3250),
        new("bg_tonberry", ItemKind.Background, 0) { Secret = true },
        new("bg_marble", ItemKind.Background, 0) { Collector = true },

        // Zonas de Eorzea: dos escenas por sitio («a» panorámica, «b» rincón).
        new("bg_moghome_a", ItemKind.Background, 0) { Achievement = "hatch" },
        new("bg_moghome_b", ItemKind.Background, 0) { Achievement = "days_7" },
        new("bg_mist_a", ItemKind.Background, 390),
        new("bg_mist_b", ItemKind.Background, 520),
        new("bg_lavender_a", ItemKind.Background, 390),
        new("bg_lavender_b", ItemKind.Background, 520),
        new("bg_goblet_a", ItemKind.Background, 390),
        new("bg_goblet_b", ItemKind.Background, 520),
        new("bg_shirogane_a", ItemKind.Background, 460),
        new("bg_shirogane_b", ItemKind.Background, 590),
        new("bg_empyreum_a", ItemKind.Background, 460),
        new("bg_empyreum_b", ItemKind.Background, 590),
        new("bg_limsa_a", ItemKind.Background, 590),
        new("bg_limsa_b", ItemKind.Background, 720),
        new("bg_gridania_a", ItemKind.Background, 590),
        new("bg_gridania_b", ItemKind.Background, 720),
        new("bg_uldah_a", ItemKind.Background, 590),
        new("bg_uldah_b", ItemKind.Background, 720),
        new("bg_ishgard_a", ItemKind.Background, 650),
        new("bg_ishgard_b", ItemKind.Background, 780),
        new("bg_kugane_a", ItemKind.Background, 650),
        new("bg_kugane_b", ItemKind.Background, 780),
        new("bg_crystarium_a", ItemKind.Background, 780),
        new("bg_crystarium_b", ItemKind.Background, 0) { Achievement = "duty_25" },
        new("bg_sharlayan_a", ItemKind.Background, 780),
        new("bg_sharlayan_b", ItemKind.Background, 0) { Achievement = "form_scholar" },
        new("bg_tuliyollal_a", ItemKind.Background, 850),
        new("bg_tuliyollal_b", ItemKind.Background, 0) { Achievement = "levelup_5" },
    };

    /// <summary>Sitios con dos escenas cada uno (id "bg_{sitio}_a" y "bg_{sitio}_b").</summary>
    public static readonly string[] Places =
    {
        "moghome", "mist", "lavender", "goblet", "shirogane", "empyreum", "limsa", "gridania", "uldah", "ishgard", "kugane", "crystarium", "sharlayan", "tuliyollal",
    };

    public static readonly ItemDef[] Skins =
    {
        new("fur_white", ItemKind.Skin, 0) { Part = SkinPart.Fur },
        new("fur_cream", ItemKind.Skin, 0) { Part = SkinPart.Fur },
        new("fur_gray", ItemKind.Skin, 0) { Part = SkinPart.Fur },
        new("fur_peach", ItemKind.Skin, 0) { Part = SkinPart.Fur },
        new("fur_sky", ItemKind.Skin, 460) { Part = SkinPart.Fur },
        new("fur_cocoa", ItemKind.Skin, 650) { Part = SkinPart.Fur },
        new("fur_pink", ItemKind.Skin, 0) { Part = SkinPart.Fur, Achievement = "pet_100" },
        new("fur_mint", ItemKind.Skin, 0) { Part = SkinPart.Fur, Achievement = "foods_all" },
        new("fur_lavender", ItemKind.Skin, 0) { Part = SkinPart.Fur, Achievement = "days_7" },
        new("fur_shadow", ItemKind.Skin, 0) { Part = SkinPart.Fur, Achievement = "form_grumpy" },
        new("fur_gold", ItemKind.Skin, 0) { Part = SkinPart.Fur, Achievement = "form_royal" },
        new("fur_eorzea", ItemKind.Skin, 0) { Part = SkinPart.Fur },
        new("fur_snow", ItemKind.Skin, 260) { Part = SkinPart.Fur },
        new("fur_sand", ItemKind.Skin, 330) { Part = SkinPart.Fur },
        new("fur_cherry", ItemKind.Skin, 390) { Part = SkinPart.Fur },
        new("fur_lemon", ItemKind.Skin, 390) { Part = SkinPart.Fur },
        new("fur_ash", ItemKind.Skin, 460) { Part = SkinPart.Fur },
        new("fur_ocean", ItemKind.Skin, 520) { Part = SkinPart.Fur },
        new("fur_moss", ItemKind.Skin, 520) { Part = SkinPart.Fur },
        new("fur_ruby", ItemKind.Skin, 0) { Part = SkinPart.Fur, Achievement = "catch_hard_30" },
        new("fur_galaxy", ItemKind.Skin, 0) { Part = SkinPart.Fur, Achievement = "cups_hard" },

        new("pom_red", ItemKind.Skin, 0) { Part = SkinPart.Pom },
        new("pom_blue", ItemKind.Skin, 0) { Part = SkinPart.Pom },
        new("pom_pink", ItemKind.Skin, 0) { Part = SkinPart.Pom },
        new("pom_purple", ItemKind.Skin, 0) { Part = SkinPart.Pom },
        new("pom_white", ItemKind.Skin, 200) { Part = SkinPart.Pom },
        new("pom_green", ItemKind.Skin, 0) { Part = SkinPart.Pom, Achievement = "feed_100" },
        new("pom_gold", ItemKind.Skin, 0) { Part = SkinPart.Pom, Achievement = "duty_25" },
        new("pom_rainbow", ItemKind.Skin, 0) { Part = SkinPart.Pom, Achievement = "forms_all" },
        new("pom_orange", ItemKind.Skin, 160) { Part = SkinPart.Pom },
        new("pom_yellow", ItemKind.Skin, 160) { Part = SkinPart.Pom },
        new("pom_cyan", ItemKind.Skin, 200) { Part = SkinPart.Pom },
        new("pom_black", ItemKind.Skin, 260) { Part = SkinPart.Pom },
        new("pom_crystal", ItemKind.Skin, 0) { Part = SkinPart.Pom, Achievement = "simon_8" },
        new("pom_fire", ItemKind.Skin, 0) { Part = SkinPart.Pom, Achievement = "games_hard_10" },

        new("wing_eorzea", ItemKind.Skin, 0) { Part = SkinPart.Wings },
        new("wing_purple", ItemKind.Skin, 0) { Part = SkinPart.Wings },
        new("wing_teal", ItemKind.Skin, 0) { Part = SkinPart.Wings },
        new("wing_pink", ItemKind.Skin, 0) { Part = SkinPart.Wings },
        new("wing_orange", ItemKind.Skin, 260) { Part = SkinPart.Wings },
        new("wing_bat", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "night_owl" },
        new("wing_fairy", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "catch_50" },
        new("wing_angel", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "perfect" },
        new("wing_butterfly", ItemKind.Skin, 390) { Part = SkinPart.Wings },
        new("wing_chocobo", ItemKind.Skin, 460) { Part = SkinPart.Wings },
        new("wing_ice", ItemKind.Skin, 520) { Part = SkinPart.Wings },
        new("wing_dragon", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "form_mage" },
        new("wing_crystal", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "backgrounds_10" },
        new("wing_leaf", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "form_gardener" },
        new("wing_heart", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "form_sweetheart" },
        new("wing_fire", ItemKind.Skin, 0) { Part = SkinPart.Wings, Achievement = "flight_15" },

        new("hat_none", ItemKind.Skin, 0) { Part = SkinPart.Hat },
        new("hat_party", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "hatch" },
        new("hat_santa", ItemKind.Skin, 330) { Part = SkinPart.Hat },
        new("hat_beret", ItemKind.Skin, 520) { Part = SkinPart.Hat },
        new("hat_flower", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "play_100" },
        new("hat_wizard", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "cups_10" },
        new("hat_tophat", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "rich" },
        new("hat_beanie", ItemKind.Skin, 260) { Part = SkinPart.Hat },
        new("hat_cap", ItemKind.Skin, 230) { Part = SkinPart.Hat },
        new("hat_straw", ItemKind.Skin, 330) { Part = SkinPart.Hat },
        new("hat_bunny", ItemKind.Skin, 390) { Part = SkinPart.Hat },
        new("hat_pirate", ItemKind.Skin, 520) { Part = SkinPart.Hat },
        new("hat_nightcap", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "form_dreamer" },
        new("hat_halo", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "days_30" },
        new("hat_chef", ItemKind.Skin, 390) { Part = SkinPart.Hat },
        new("hat_witch", ItemKind.Skin, 490) { Part = SkinPart.Hat },
        new("hat_cat", ItemKind.Skin, 340) { Part = SkinPart.Hat },
        new("hat_crown", ItemKind.Skin, 1150) { Part = SkinPart.Hat },
        new("hat_mushroom", ItemKind.Skin, 310) { Part = SkinPart.Hat },
        new("hat_viking", ItemKind.Skin, 550) { Part = SkinPart.Hat },
        new("hat_bow", ItemKind.Skin, 260) { Part = SkinPart.Hat },
        new("hat_cowboy", ItemKind.Skin, 460) { Part = SkinPart.Hat },
        new("hat_miner", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "dungeon_50" },
        new("hat_horns", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "trial_10" },
        new("hat_laurel", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "raid_50" },
        new("hat_chocobo", ItemKind.Skin, 620) { Part = SkinPart.Hat },
        new("hat_sprout", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "garden_plant_1" },
        new("hat_gardener", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "garden_harvest_10" },
        new("hat_graduation", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "memory_hard" },
        new("hat_jester", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "form_playful" },
        new("hat_bucket", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "lake_zones" },
        new("hat_explorer", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "woods_zones" },
        new("hat_antennae", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "museum_10" },
        new("hat_sleuth", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "case_1" },
        new("hat_dodo", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "farm_love" },
        new("hat_acorn", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "club_5" },
        new("hat_diver", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "museum_60" },
        new("hat_curator", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "museum_160" },
        new("hat_feather", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "adv_trips_25" },
        new("hat_seasons", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "season_all" },
        new("hat_headband", ItemKind.Skin, 0) { Part = SkinPart.Hat, Achievement = "whack_40" },

        new("acc_none", ItemKind.Skin, 0) { Part = SkinPart.Accessory },
        new("acc_ribbon", ItemKind.Skin, 200) { Part = SkinPart.Accessory },
        new("acc_scarf", ItemKind.Skin, 260) { Part = SkinPart.Accessory },
        new("acc_bowtie", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "levelup_5" },
        new("acc_glasses", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "form_scholar" },
        new("acc_bell", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "affection_max" },
        new("acc_flower", ItemKind.Skin, 200) { Part = SkinPart.Accessory },
        new("acc_monocle", ItemKind.Skin, 390) { Part = SkinPart.Accessory },
        new("acc_pearls", ItemKind.Skin, 460) { Part = SkinPart.Accessory },
        new("acc_headphones", ItemKind.Skin, 520) { Part = SkinPart.Accessory },
        new("acc_satchel", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "form_courier" },
        new("acc_lute", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "form_bard" },
        new("acc_crystal", ItemKind.Skin, 420) { Part = SkinPart.Accessory },
        new("acc_bandana", ItemKind.Skin, 180) { Part = SkinPart.Accessory },
        new("acc_medal", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "duty_100" },
        new("acc_dice", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "roulette_50" },
        new("acc_backpack", ItemKind.Skin, 360) { Part = SkinPart.Accessory },
        new("acc_umbrella", ItemKind.Skin, 340) { Part = SkinPart.Accessory },
        new("acc_leafscarf", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "garden_cure_10" },
        new("acc_plush", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "form_classic" },
        new("acc_sword", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "form_adventurer" },
        new("acc_basket", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "orders_50" },
        new("acc_cape", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "adv_wins_1000" },
        new("acc_wateringcan", ItemKind.Skin, 0) { Part = SkinPart.Accessory, Achievement = "garden_water_100" },

        new("outfit_none", ItemKind.Skin, 0) { Part = SkinPart.Outfit },
        new("outfit_sweater", ItemKind.Skin, 390) { Part = SkinPart.Outfit },
        new("outfit_overalls", ItemKind.Skin, 460) { Part = SkinPart.Outfit },
        new("outfit_pajamas", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "child" },
        new("outfit_raincoat", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "days_3" },
        new("outfit_mage", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "teen" },
        new("outfit_knight", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "duty_10" },
        new("outfit_tuxedo", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "generation_2" },
        new("outfit_hoodie", ItemKind.Skin, 390) { Part = SkinPart.Outfit },
        new("outfit_sailor", ItemKind.Skin, 520) { Part = SkinPart.Outfit },
        new("outfit_dress", ItemKind.Skin, 590) { Part = SkinPart.Outfit },
        new("outfit_kimono", ItemKind.Skin, 650) { Part = SkinPart.Outfit },
        new("outfit_courier", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "form_courier" },
        new("outfit_bard", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "form_bard" },
        new("outfit_blackrobe", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "form_mage" },
        new("outfit_starrobe", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "simon_8" },
        new("outfit_chef", ItemKind.Skin, 490) { Part = SkinPart.Outfit },
        new("outfit_witch", ItemKind.Skin, 550) { Part = SkinPart.Outfit },
        new("outfit_coat", ItemKind.Skin, 590) { Part = SkinPart.Outfit },
        new("outfit_samurai", ItemKind.Skin, 680) { Part = SkinPart.Outfit },
        new("outfit_pirate", ItemKind.Skin, 520) { Part = SkinPart.Outfit },
        new("outfit_raider", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "savage_1" },
        new("outfit_explorer", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "dungeon_100" },
        new("outfit_chocobo", ItemKind.Skin, 620) { Part = SkinPart.Outfit },
        new("outfit_ninja", ItemKind.Skin, 600) { Part = SkinPart.Outfit },
        new("outfit_royal", ItemKind.Skin, 1150) { Part = SkinPart.Outfit },
        new("outfit_gardener", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "garden_plant_50" },
        new("outfit_fruit", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "orchard_kinds_5" },
        new("outfit_angler", ItemKind.Skin, 0) { Part = SkinPart.Outfit, Achievement = "fish_20" },
    };

    /// <summary>Títulos para el nombre del moogle («{0} el Glotón»). El texto es "item.{Id}" con {0} = nombre.</summary>

    /// <summary>Adornos del huerto: se compran en la pestaña Huerto, se ganan con logros o se encuentran en los mapas.</summary>
    public static readonly ItemDef[] GardenDecor =
    {
        new("gdec_fence_wood", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Fence },
        new("gdec_fence_white", ItemKind.GardenDecor, 160) { GardenSlot = GardenSlot.Fence },
        new("gdec_fence_hedge", ItemKind.GardenDecor, 230) { GardenSlot = GardenSlot.Fence },
        new("gdec_fence_stone", ItemKind.GardenDecor, 290) { GardenSlot = GardenSlot.Fence },
        new("gdec_fence_crystal", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Fence, Achievement = "garden_crops_all" },
        new("gdec_path_dirt", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Path },
        new("gdec_path_stone", ItemKind.GardenDecor, 130) { GardenSlot = GardenSlot.Path },
        new("gdec_path_brick", ItemKind.GardenDecor, 200) { GardenSlot = GardenSlot.Path },
        new("gdec_path_flowers", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Path, Achievement = "garden_gold_10" },
        new("gdec_barrel", ItemKind.GardenDecor, 100) { GardenSlot = GardenSlot.Left, WaterSave = 0.03f },
        new("gdec_well", ItemKind.GardenDecor, 290) { GardenSlot = GardenSlot.Left, WaterSave = 0.05f },
        new("gdec_pond", ItemKind.GardenDecor, 340) { GardenSlot = GardenSlot.Left, WaterSave = 0.04f },
        new("gdec_shed", ItemKind.GardenDecor, 420) { GardenSlot = GardenSlot.Left, SellBoost = 0.04f },
        new("gdec_birdhouse", ItemKind.GardenDecor, 160) { GardenSlot = GardenSlot.Right, SickSave = 0.03f },
        new("gdec_beehive", ItemKind.GardenDecor, 310) { GardenSlot = GardenSlot.Right, GrowBoost = 0.05f },
        new("gdec_windmill", ItemKind.GardenDecor, 520) { GardenSlot = GardenSlot.Right, GrowBoost = 0.04f },
        new("gdec_chocobo", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Right, Achievement = "garden_level_5" },
        new("gdec_sign", ItemKind.GardenDecor, 80) { GardenSlot = GardenSlot.Scarecrow, SellBoost = 0.02f },
        new("gdec_sunflower", ItemKind.GardenDecor, 120) { GardenSlot = GardenSlot.Scarecrow, GrowBoost = 0.02f },
        new("gdec_scarecrow", ItemKind.GardenDecor, 200) { GardenSlot = GardenSlot.Scarecrow, SickSave = 0.04f },
        new("gdec_scarecrow_mog", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Scarecrow, Achievement = "garden_harvest_100", SickSave = 0.06f },
        new("gdec_lanterns", ItemKind.GardenDecor, 210) { GardenSlot = GardenSlot.Lights },
        new("gdec_fairylights", ItemKind.GardenDecor, 290) { GardenSlot = GardenSlot.Lights },
        new("gdec_crystal_lamps", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Lights, Achievement = "garden_level_10" },
        new("gdec_watertower", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Left, Achievement = "garden_water_100", WaterSave = 0.06f },
        new("gdec_rainbow", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Right, Achievement = "garden_rain" },
        new("gdec_mandrake_statue", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Scarecrow, Achievement = "garden_mandrake", GrowBoost = 0.06f },

        // Bazar Kupo.
        new("gdec_fence_pom", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Fence, StampPrice = 20 },
        new("gdec_starlights", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Lights, StampPrice = 22 },
        new("gdec_path_gold", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Path, StampPrice = 25 },
        new("gdec_nuttree", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Scarecrow, StampPrice = 30 },
        new("gdec_fountain", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Left, StampPrice = 35, WaterSave = 0.06f },
        new("gdec_balloon", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Right, StampPrice = 40, SellBoost = 0.05f },

        // Ampliación del huerto: rincón, macetas, abonera y más cosas con bonos de cosecha y contra plagas.
        new("gdec_gnome", ItemKind.GardenDecor, 180) { GardenSlot = GardenSlot.Corner, QualityBoost = 0.04f },
        new("gdec_sundial", ItemKind.GardenDecor, 380) { GardenSlot = GardenSlot.Corner, GrowBoost = 0.03f, QualityBoost = 0.03f },
        new("gdec_nophica", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Corner, Achievement = "garden_level_12", QualityBoost = 0.06f, GrowBoost = 0.03f },
        new("gdec_pots_herbs", ItemKind.GardenDecor, 140) { GardenSlot = GardenSlot.Pots, PestSave = 0.05f },
        new("gdec_pots_flowers", ItemKind.GardenDecor, 200) { GardenSlot = GardenSlot.Pots, YieldBoost = 0.04f },
        new("gdec_bug_hotel", ItemKind.GardenDecor, 260) { GardenSlot = GardenSlot.Pots, PestSave = 0.08f },
        new("gdec_ladybug_house", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Pots, Achievement = "garden_squash_100", PestSave = 0.1f, YieldBoost = 0.03f },
        new("gdec_greenhouse", ItemKind.GardenDecor, 640) { GardenSlot = GardenSlot.Left, GrowBoost = 0.04f, QualityBoost = 0.03f },
        new("gdec_owl_post", ItemKind.GardenDecor, 300) { GardenSlot = GardenSlot.Right, PestSave = 0.07f },
        new("gdec_compost", ItemKind.GardenDecor, 260) { GardenSlot = GardenSlot.Compost },
        new("gdec_wormery", ItemKind.GardenDecor, 720) { GardenSlot = GardenSlot.Compost },
        new("gdec_compost_mog", ItemKind.GardenDecor, 0) { GardenSlot = GardenSlot.Compost, Achievement = "garden_compost_25" },
        new("gdec_mushroom_lamps", ItemKind.GardenDecor, 240) { GardenSlot = GardenSlot.Lights },
        new("gdec_fence_bamboo", ItemKind.GardenDecor, 200) { GardenSlot = GardenSlot.Fence },
        new("gdec_path_wood", ItemKind.GardenDecor, 170) { GardenSlot = GardenSlot.Path },
    };
    /// <summary>Aspectos del mayordomo Paissa: unos los da un logro y otros se compran en el Bazar Kupo del pueblo, con nueces o con sellos.</summary>
    public static readonly ItemDef[] PaissaSkins =
    {
        new("paissa_none", ItemKind.PaissaSkin, 0),
        new("paissa_berry", ItemKind.PaissaSkin, 700),
        new("paissa_bee", ItemKind.PaissaSkin, 950),
        new("paissa_chocobo", ItemKind.PaissaSkin, 1300),
        new("paissa_pirate", ItemKind.PaissaSkin, 0) { StampPrice = 25 },
        new("paissa_night", ItemKind.PaissaSkin, 0) { StampPrice = 32 },
        new("paissa_tonberry", ItemKind.PaissaSkin, 0) { StampPrice = 40 },
        new("paissa_gala", ItemKind.PaissaSkin, 0) { Achievement = "garden_butler_100" },
        new("paissa_fisher", ItemKind.PaissaSkin, 0) { Achievement = "lake_100" },
        new("paissa_explorer", ItemKind.PaissaSkin, 0) { Achievement = "woods_100" },
        new("paissa_snow", ItemKind.PaissaSkin, 0) { Achievement = "days_30" },
        new("paissa_knight", ItemKind.PaissaSkin, 0) { Achievement = "tower_30" },
        new("paissa_moogle", ItemKind.PaissaSkin, 0) { Achievement = "town_work_all" },
        new("paissa_gold", ItemKind.PaissaSkin, 0) { Achievement = "garden_level_12" },
    };

    public static readonly ItemDef[] Titles =
    {
        new("title_none", ItemKind.Title, 0),
        new("title_friend_pukla", ItemKind.Title, 0) { Achievement = "friend_pukla" },
        new("title_friend_mogtaro", ItemKind.Title, 0) { Achievement = "friend_mogtaro" },
        new("title_friend_kupalo", ItemKind.Title, 0) { Achievement = "friend_kupalo" },
        new("title_friend_momimo", ItemKind.Title, 0) { Achievement = "friend_momimo" },
        new("title_friend_pomkin", ItemKind.Title, 0) { Achievement = "friend_pomkin" },
        new("title_friend_moppo", ItemKind.Title, 0) { Achievement = "friend_moppo" },
        new("title_friend_mogferro", ItemKind.Title, 0) { Achievement = "friend_mogferro" },
        new("title_friend_relikupo", ItemKind.Title, 0) { Achievement = "friend_relikupo" },
        new("title_lake", ItemKind.Title, 0) { Achievement = "lake_100" },
        new("title_fishlegend", ItemKind.Title, 0) { Achievement = "lake_species_all" },
        new("title_woods", ItemKind.Title, 0) { Achievement = "woods_100" },
        new("title_buglegend", ItemKind.Title, 0) { Achievement = "woods_species_all" },
        new("title_skyward", ItemKind.Title, 0) { Achievement = "tower_50" },
        new("title_starkeeper", ItemKind.Title, 0) { Achievement = "tower_100" },
        new("title_little", ItemKind.Title, 0) { Achievement = "hatch" },
        new("title_cuddly", ItemKind.Title, 0) { Achievement = "pet_25" },
        new("title_glutton", ItemKind.Title, 0) { Achievement = "feed_500" },
        new("title_gourmet", ItemKind.Title, 0) { Achievement = "foods_8" },
        new("title_playful", ItemKind.Title, 0) { Achievement = "play_50" },
        new("title_shiny", ItemKind.Title, 0) { Achievement = "clean_25" },
        new("title_dreamer", ItemKind.Title, 0) { Achievement = "sleep_25" },
        new("title_survivor", ItemKind.Title, 0) { Achievement = "cure" },
        new("title_hero", ItemKind.Title, 0) { Achievement = "duty_10" },
        new("title_champion", ItemKind.Title, 0) { Achievement = "catch_20" },
        new("title_lucky", ItemKind.Title, 0) { Achievement = "cups_10" },
        new("title_rich", ItemKind.Title, 0) { Achievement = "nuts_1000" },
        new("title_loyal", ItemKind.Title, 0) { Achievement = "days_7" },
        new("title_night", ItemKind.Title, 0) { Achievement = "night_owl" },
        new("title_chef", ItemKind.Title, 0) { Achievement = "form_chef" },
        new("title_sage", ItemKind.Title, 0) { Achievement = "form_scholar" },
        new("title_grumpy", ItemKind.Title, 0) { Achievement = "form_grumpy" },
        new("title_royal", ItemKind.Title, 0) { Achievement = "form_royal" },
        new("title_master", ItemKind.Title, 0) { Achievement = "minigame_master" },
        new("title_perfect", ItemKind.Title, 0) { Achievement = "perfect" },
        new("title_legend", ItemKind.Title, 0) { Achievement = "forms_all" },
        new("title_veteran", ItemKind.Title, 0) { Achievement = "days_30" },
        new("title_courier", ItemKind.Title, 0) { Achievement = "form_courier" },
        new("title_bard", ItemKind.Title, 0) { Achievement = "form_bard" },
        new("title_sleepyhead", ItemKind.Title, 0) { Achievement = "form_dreamer" },
        new("title_archmage", ItemKind.Title, 0) { Achievement = "form_mage" },
        new("title_timeless", ItemKind.Title, 0) { Achievement = "form_classic" },
        new("title_mischief", ItemKind.Title, 0) { Achievement = "form_playful" },
        new("title_intrepid", ItemKind.Title, 0) { Achievement = "form_adventurer" },
        new("title_orchard", ItemKind.Title, 0) { Achievement = "form_gardener" },
        new("title_sweetheart", ItemKind.Title, 0) { Achievement = "form_sweetheart" },
        new("title_pilot", ItemKind.Title, 0) { Achievement = "flight_15" },
        new("title_maestro", ItemKind.Title, 0) { Achievement = "simon_8" },
        new("title_hardcore", ItemKind.Title, 0) { Achievement = "games_hard_10" },
        new("title_explorer", ItemKind.Title, 0) { Achievement = "backgrounds_10" },
        new("title_finder", ItemKind.Title, 0) { Achievement = "find_10" },
        new("title_collector", ItemKind.Title, 0) { Achievement = "find_50" },
        new("title_cartographer", ItemKind.Title, 0) { Achievement = "map_complete_5" },
        new("title_wanderer", ItemKind.Title, 0) { Achievement = "maps_100" },
        new("title_angler", ItemKind.Title, 0) { Achievement = "fish_20" },
        new("title_sharp", ItemKind.Title, 0) { Achievement = "memory_hard" },
        new("title_quick", ItemKind.Title, 0) { Achievement = "whack_40" },
        new("title_virtuoso", ItemKind.Title, 0) { Achievement = "simon_win" },
        new("title_arcade", ItemKind.Title, 0) { Achievement = "games_all" },
        new("title_gardener", ItemKind.Title, 0) { Achievement = "garden_level_10" },
        new("title_farmer", ItemKind.Title, 0) { Achievement = "garden_harvest_500" },
        new("title_greenthumb", ItemKind.Title, 0) { Achievement = "garden_crops_all" },
        new("title_dancer", ItemKind.Title, 0) { Achievement = "mimic_dance" },
        new("title_steady", ItemKind.Title, 0) { Achievement = "daily_streak_7" },
        new("title_stamper", ItemKind.Title, 0) { Achievement = "stamps_500" },
        new("title_farmmaster", ItemKind.Title, 0) { Achievement = "farm_level_25" },
        new("title_greattree", ItemKind.Title, 0) { Achievement = "club_all" },
        new("title_nophica", ItemKind.Title, 0) { Achievement = "skill_capstone" },
        new("title_bazaar", ItemKind.Title, 0) { Achievement = "special_all" },
        new("title_duo", ItemKind.Title, 0) { Achievement = "duo_win_10" },
        new("title_tribes", ItemKind.Title, 0) { Achievement = "dailyquest_100" },
        new("title_tireless", ItemKind.Title, 0) { Achievement = "daily_streak_30" },
        new("title_triple", ItemKind.Title, 0) { Achievement = "triple_double" },
        new("title_roulette", ItemKind.Title, 0) { Achievement = "roulette_200" },
        new("title_ultimate", ItemKind.Title, 0) { Achievement = "ultimate_1" },
        new("title_delver", ItemKind.Title, 0) { Achievement = "dungeon_100" },
        new("title_primal", ItemKind.Title, 0) { Achievement = "extreme_10" },
        new("title_eorzea", ItemKind.Title, 0) { Achievement = "duty_500" },
    };

    /// <summary>
    /// Árboles frutales del huerto (ver <see cref="GardenCatalog.Trees"/>): tres en la tienda, cuatro por logros
    /// y tres que solo trae el moogle de aventura de un sitio concreto.
    /// </summary>
    public static readonly ItemDef[] GardenTrees =
    {
        new("tree_lemon", ItemKind.GardenTree, 450),
        new("tree_apple", ItemKind.GardenTree, 650),
        new("tree_orange", ItemKind.GardenTree, 550),
        new("tree_plum", ItemKind.GardenTree, 0) { Achievement = "orchard_harvest_10" },
        new("tree_cherry", ItemKind.GardenTree, 0) { Achievement = "garden_tree_10" },
        new("tree_cloud", ItemKind.GardenTree, 0) { Achievement = "garden_squash_500" },
        new("tree_dragon", ItemKind.GardenTree, 0) { Achievement = "orchard_harvest_50" },
        new("tree_moon", ItemKind.GardenTree, 0) { AdvPlace = "starfall" },
        new("tree_shroom", ItemKind.GardenTree, 0) { AdvPlace = "mushwood" },
        new("tree_crystal", ItemKind.GardenTree, 0) { AdvPlace = "crystalcave" },
    };

    /// <summary>Platos de la cocina del huerto: solo se consiguen cocinando (ver <see cref="CookingCatalog"/>).</summary>
    public static readonly ItemDef[] Dishes =
    {
        new("dish_veggie_soup", ItemKind.Food, 0) { Homemade = true, Hunger = 45, Happy = 8, Health = 12 },
        new("dish_tomato_salad", ItemKind.Food, 0) { Homemade = true, Hunger = 25, Happy = 6, Health = 18 },
        new("dish_farm_stew", ItemKind.Food, 0) { Homemade = true, Hunger = 60, Happy = 12, Energy = 6 },
        new("dish_fruit_tart", ItemKind.Food, 0) { Homemade = true, Hunger = 30, Happy = 34, Health = 3, Sweet = true },
        new("dish_orange_juice", ItemKind.Food, 0) { Homemade = true, Hunger = 6, Happy = 8, Energy = 22, CooldownHours = 2 },
        new("dish_fish_skewers", ItemKind.Food, 0) { Homemade = true, Hunger = 48, Happy = 14, Energy = 8 },
        new("dish_kupo_rolls", ItemKind.Food, 0) { Homemade = true, Hunger = 38, Happy = 22, Health = 6 },
        new("dish_lake_soup", ItemKind.Food, 0) { Homemade = true, Hunger = 62, Happy = 14, Health = 12 },
        new("dish_lemon_trout", ItemKind.Food, 0) { Homemade = true, Hunger = 45, Happy = 20, Health = 14 },
        new("dish_salmon_pie", ItemKind.Food, 0) { Homemade = true, Hunger = 70, Happy = 22, Health = 4 },
        new("dish_captain_stew", ItemKind.Food, 0) { Homemade = true, Hunger = 80, Happy = 28, Health = 10, Energy = 10 },
        new("dish_honey_carrots", ItemKind.Food, 0) { Homemade = true, Hunger = 34, Happy = 16, Health = 12 },
        new("dish_honey_lemonade", ItemKind.Food, 0) { Homemade = true, Hunger = 8, Happy = 18, Health = 6, Energy = 26, CooldownHours = 3 },
        new("dish_honey_apples", ItemKind.Food, 0) { Homemade = true, Hunger = 36, Happy = 30, Health = 6, Sweet = true },
        new("dish_harbor_casserole", ItemKind.Food, 0) { Homemade = true, Hunger = 72, Happy = 26, Health = 12, Energy = 8 },
        new("dish_squid_rings", ItemKind.Food, 0) { Homemade = true, Hunger = 34, Happy = 26, Energy = 4 },
        new("dish_reef_paella", ItemKind.Food, 0) { Homemade = true, Hunger = 84, Happy = 34, Health = 8, Energy = 12 },
        new("dish_honey_cake", ItemKind.Food, 0) { Homemade = true, Hunger = 48, Happy = 42, Energy = 6, Sweet = true },
        new("dish_eggplant_gratin", ItemKind.Food, 0) { Homemade = true, Hunger = 60, Happy = 22, Health = 14, Energy = 8 },
        new("dish_royal_parfait", ItemKind.Food, 0) { Homemade = true, Hunger = 25, Happy = 45, Health = 5, Energy = 8, Sweet = true },
        new("dish_mandrake_curry", ItemKind.Food, 0) { Homemade = true, Hunger = 85, Happy = 30, Health = 18, Energy = 45, CooldownHours = 6 },
        new("dish_melon_sorbet", ItemKind.Food, 0) { Homemade = true, Hunger = 12, Happy = 40, Energy = 35, CooldownHours = 5, Sweet = true },
        new("dish_pineapple_rice", ItemKind.Food, 0) { Homemade = true, Hunger = 65, Happy = 24, Health = 10, Energy = 10 },
        new("dish_spring_salad", ItemKind.Food, 0) { Homemade = true, Hunger = 30, Happy = 14, Health = 16 },
        new("dish_summer_skewers", ItemKind.Food, 0) { Homemade = true, Hunger = 50, Happy = 16, Energy = 6 },
        new("dish_pumpkin_soup", ItemKind.Food, 0) { Homemade = true, Hunger = 62, Happy = 24, Health = 14 },
        new("dish_winter_hotpot", ItemKind.Food, 0) { Homemade = true, Hunger = 65, Happy = 16, Health = 10, Energy = 8 },
    };

    /// <summary>Todo lo que puede estar en la despensa: la comida de la tienda y los platos cocinados.</summary>
    public static IEnumerable<ItemDef> PantryFoods => Foods.Concat(Dishes);

    public static readonly IReadOnlyDictionary<string, ItemDef> ById =
        Foods.Concat(Dishes).Concat(Toys).Concat(Furniture).Concat(Backgrounds).Concat(Skins).Concat(Titles).Concat(PaissaSkins).Concat(GardenDecor).Concat(GardenTrees)
            .GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.First()); // un id repetido no debe impedir que cargue el plugin

    public static ItemDef? Get(string? id) => id == null ? null : ById.TryGetValue(id, out var def) ? def : FindCatalog.Item(id);

    public static IEnumerable<ItemDef> SkinsFor(SkinPart part) => Skins.Where(s => s.Part == part);

    /// <summary>Skin que se lleva por defecto en cada parte.</summary>
    public static string DefaultSkin(SkinPart part) => part switch
    {
        SkinPart.Fur => "fur_white",
        SkinPart.Pom => "pom_red",
        SkinPart.Wings => "wing_purple",
        SkinPart.Hat => "hat_none",
        SkinPart.Outfit => "outfit_none",
        _ => "acc_none",
    };

    /// <summary>Objetos (no comida) que tienes desde el principio.</summary>
    public static IEnumerable<string> StarterItems =>
        Toys.Concat(Furniture).Concat(Backgrounds).Concat(Skins).Concat(Titles).Concat(PaissaSkins).Concat(GardenDecor).Where(i => i.Starter).Select(i => i.Id);

    /// <summary>Objetos que regala un logro.</summary>
    public static IEnumerable<ItemDef> RewardsOf(string achievementId) => ById.Values.Where(i => i.Achievement == achievementId);
}
