using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Cómo se sirve un plato (solo cambia el dibujo).</summary>
public enum DishStyle
{
    Bowl,
    Plate,
    Glass,
}

/// <summary>
/// Una receta: lo que hace falta de la cesta o del lago (cualquier calidad, menos los peces de platino) y el plato que sale.
/// <paramref name="Secret"/>: no se sabe al empezar; la enseñan los vecinos en sus encargos.
/// </summary>
public sealed record RecipeDef(string Id, (string Crop, int Count)[] Needs, DishStyle Style, bool Secret = false, Season? Season = null)
{
    /// <summary>El plato que sale (un objeto de comida de la despensa).</summary>
    public string Dish => "dish_" + Id;

    /// <summary>Lleva pescado del lago.</summary>
    public bool HasFish => Needs.Any(n => LakeCatalog.IsFishItem(n.Crop));

    /// <summary>Lleva pescado de alta mar: no se sabe nada de ella hasta que se abre el puerto.</summary>
    public bool Sea => Needs.Any(n => LakeCatalog.OfItem(n.Crop) is { Sea: true });
}

public static class CookingCatalog
{
    /// <summary>Energía que gasta tu moogle al cocinar.</summary>
    public const float CookEnergy = 2;

    /// <summary>Probabilidad de que salga una ración de más por cada ingrediente de plata y de oro.</summary>
    public const double SilverExtra = 0.06;

    public const double GoldExtra = 0.15;

    public static readonly RecipeDef[] Recipes =
    {
        new("veggie_soup", new[] { ("coerthas_carrot", 2), ("popoto", 1), ("noscean_lettuce", 1) }, DishStyle.Bowl),
        new("tomato_salad", new[] { ("ruby_tomato", 2), ("noscean_lettuce", 1), ("garlean_garlic", 1) }, DishStyle.Plate),
        new("farm_stew", new[] { ("midland_cabbage", 1), ("krakka_root", 1), ("popoto", 2) }, DishStyle.Bowl),
        new("fruit_tart", new[] { ("honey_strawberry", 2), ("mirror_apple", 1), ("sun_lemon", 1) }, DishStyle.Plate),
        new("orange_juice", new[] { ("la_noscean_orange", 3) }, DishStyle.Glass),

        // Con pescado del Lago Moguri («fish_any»: cualquiera de los que valen para cocinar).
        new("fish_skewers", new[] { ("fish_any", 2), ("ruby_tomato", 1) }, DishStyle.Plate),
        new("kupo_rolls", new[] { ("fish_any", 2), ("midland_cabbage", 1) }, DishStyle.Plate),
        new("lake_soup", new[] { ("fish_any", 2), ("popoto", 2), ("garlean_garlic", 1) }, DishStyle.Bowl),
        new("lemon_trout", new[] { ("fish_spray_trout", 1), ("sun_lemon", 1) }, DishStyle.Plate),
        new("salmon_pie", new[] { ("fish_foam_salmon", 1), ("popoto", 2), ("noscean_lettuce", 1) }, DishStyle.Plate),
        new("captain_stew", new[] { ("fish_sauna_crab", 1), ("fish_salt_sardine", 2), ("ruby_tomato", 2) }, DishStyle.Bowl),

        // Con miel de las colmenas.
        new("honey_carrots", new[] { ("coerthas_carrot", 3), ("honey", 1) }, DishStyle.Plate),
        new("honey_lemonade", new[] { ("sun_lemon", 2), ("honey", 1) }, DishStyle.Glass),
        new("honey_apples", new[] { ("mirror_apple", 2), ("honey", 1) }, DishStyle.Plate),
        new("honey_cake", new[] { ("honey", 3), ("honey_strawberry", 1), ("popoto", 1) }, DishStyle.Plate),

        // Con pescado de alta mar.
        new("harbor_casserole", new[] { ("fish_deck_mackerel", 1), ("fish_anchor_crab", 1), ("popoto", 2), ("garlean_garlic", 1) }, DishStyle.Bowl),
        new("squid_rings", new[] { ("fish_moon_squidlet", 2), ("sun_lemon", 1) }, DishStyle.Plate),
        new("reef_paella", new[] { ("fish_imperial_shrimp", 1), ("fish_coral_snapper", 1), ("ruby_tomato", 1), ("garlean_garlic", 1) }, DishStyle.Plate),

        // Secretas: las enseñan los vecinos.
        new("eggplant_gratin", new[] { ("wizard_eggplant", 2), ("garlean_garlic", 1), ("frost_turnip", 1) }, DishStyle.Plate, Secret: true),
        new("royal_parfait", new[] { ("royal_grape", 2), ("starlight_cherry", 1), ("pixie_plum", 1) }, DishStyle.Glass, Secret: true),
        new("mandrake_curry", new[] { ("mandrake", 1), ("thavnairian_onion", 1), ("kukuru_bean", 2) }, DishStyle.Bowl, Secret: true),
        new("melon_sorbet", new[] { ("allagan_melon", 1), ("sun_lemon", 1) }, DishStyle.Glass, Secret: true),
        new("pineapple_rice", new[] { ("cieldalaes_pineapple", 1), ("kukuru_bean", 1), ("sylkis_bud", 1) }, DishStyle.Plate, Secret: true),

        // De temporada: se saben siempre, pero sus ingredientes solo se plantan en su estación.
        new("spring_salad", new[] { ("sakura_radish", 2), ("spring_peas", 2), ("noscean_lettuce", 1) }, DishStyle.Plate, Season: Pet.Season.Spring),
        new("summer_skewers", new[] { ("sun_corn", 1), ("summer_zucchini", 2), ("ruby_tomato", 1) }, DishStyle.Plate, Season: Pet.Season.Summer),
        new("pumpkin_soup", new[] { ("harvest_pumpkin", 1), ("chestnut_shroom", 1), ("popoto", 1) }, DishStyle.Bowl, Season: Pet.Season.Autumn),
        new("winter_hotpot", new[] { ("snow_cabbage", 1), ("winter_beet", 1), ("krakka_root", 1) }, DishStyle.Bowl, Season: Pet.Season.Winter),
    };

    private static readonly Dictionary<string, RecipeDef> ByDish = Recipes.ToDictionary(r => r.Dish);

    public static RecipeDef? Get(string? id) => id == null ? null : Recipes.FirstOrDefault(r => r.Id == id);

    /// <summary>La receta de un plato (por el id del plato, dish_...).</summary>
    public static RecipeDef? OfDish(string? dish) => dish != null && ByDish.TryGetValue(dish, out var r) ? r : null;

    public static IEnumerable<RecipeDef> Secrets => Recipes.Where(r => r.Secret);
}

public sealed partial class GardenData
{
    /// <summary>Recetas secretas que te han enseñado los vecinos (las normales se saben siempre).</summary>
    public HashSet<string> Recipes { get; set; } = new();

    /// <summary>Platos cocinados en total.</summary>
    public int Cooked { get; set; }

    /// <summary>Recetas que ya has cocinado alguna vez.</summary>
    public HashSet<string> RecipesCooked { get; set; } = new();

    /// <summary>Estaciones en las que has cosechado algo de temporada (para el logro de las cuatro).</summary>
    public HashSet<string> SeasonsHarvested { get; set; } = new();
}

public sealed partial class GardenSim
{
    public bool KnowsRecipe(RecipeDef r) => r.Sea ? sim.Sea.Open : !r.Secret || (Data.Recipes?.Contains(r.Id) ?? false);

    /// <summary>Las recetas de las que ya se puede hablar: las de alta mar no salen hasta que hay puerto.</summary>
    public IEnumerable<RecipeDef> Cookbook => CookingCatalog.Recipes.Where(r => !r.Sea || sim.Sea.Open);

    /// <summary>Cuántas tiene en la cesta de un cultivo, de cualquier calidad.</summary>
    public int CropCount(string crop) =>
        Enum.GetValues<CropQuality>().Sum(q => BasketCount(GardenCatalog.BasketKey(crop, q)));

    /// <summary>Cuánto tiene de un ingrediente: cosechas de la cesta o peces del lago.</summary>
    public int NeedCount(string item) => LakeCatalog.IsFishItem(item) ? sim.Lake.Have(item) : CropCount(item);

    /// <summary>Lo que vale en la tienda un ingrediente (para calcular lo que pagan los vecinos).</summary>
    private static int NeedValue(string item) => item == LakeCatalog.AnyCook ? 10 : LakeCatalog.OfItem(item)?.Price ?? GardenCatalog.Get(item)?.SellPrice ?? 10;

    /// <summary>Cuántas veces se puede cocinar ahora con lo que hay en la cesta y en la nevera del lago.</summary>
    public int Portions(RecipeDef r) => r.Needs.Min(n => NeedCount(n.Crop) / n.Count);


    /// <summary>Enseña una receta secreta. Falso si ya la sabía (o no existe).</summary>
    public bool LearnRecipe(string id)
    {
        if (CookingCatalog.Get(id) is not { Secret: true } r)
            return false;
        Data.Recipes ??= new();
        return Data.Recipes.Add(r.Id);
    }

    /// <summary>
    /// Cocina un plato: gasta los ingredientes de la cesta (primero los de peor calidad) y un poco de energía,
    /// y el plato va a la despensa. Cada ingrediente de plata u oro da algo de probabilidad de una ración de más.
    /// Devuelve las raciones que han salido (0 si no se pudo; mira <paramref name="result"/>).
    /// </summary>
    public int Cook(string id, out GardenResult result)
    {
        result = GardenResult.Nothing;
        if (CookingCatalog.Get(id) is not { } r)
            return 0;
        if (!KnowsRecipe(r))
        {
            result = GardenResult.Locked;
            return 0;
        }

        if (Portions(r) < 1)
        {
            result = GardenResult.NoItem;
            return 0;
        }

        if (CanWork(CookingCatalog.CookEnergy) is var can && can != GardenResult.Ok)
        {
            result = can;
            return 0;
        }

        var extra = 0.0;
        foreach (var (crop, count) in r.Needs)
        {
            if (LakeCatalog.IsFishItem(crop))
            {
                var used = sim.Lake.Use(crop, count);
                extra += ((used.GetValueOrDefault(FishQuality.Gold) + used.GetValueOrDefault(FishQuality.Platinum)) * CookingCatalog.GoldExtra) + (used.GetValueOrDefault(FishQuality.Silver) * CookingCatalog.SilverExtra);
                continue;
            }

            var left = count;
            foreach (var q in Enum.GetValues<CropQuality>())

            {
                var key = GardenCatalog.BasketKey(crop, q);
                var take = Math.Min(left, BasketCount(key));
                if (take <= 0)
                    continue;
                Data.Basket[key] -= take;
                if (Data.Basket[key] <= 0)
                    Data.Basket.Remove(key);
                left -= take;
                extra += take * (q == CropQuality.Gold ? CookingCatalog.GoldExtra : q == CropQuality.Silver ? CookingCatalog.SilverExtra : 0);
                if (left == 0)
                    break;
            }
        }

        var portions = 1 + (rng.NextDouble() < extra ? 1 : 0);
        sim.Profile.Pantry[r.Dish] = sim.PantryCount(r.Dish) + portions;
        Work(CookingCatalog.CookEnergy, 4 + r.Needs.Sum(n => n.Count));
        Data.Cooked++;
        Data.RecipesCooked ??= new();
        Data.RecipesCooked.Add(r.Id);
        sim.Touch();
        Event?.Invoke(new GardenEvent(GardenEventKind.Cooked, -1, r.Dish, Amount: portions));
        result = GardenResult.Ok;
        return portions;
    }
}
