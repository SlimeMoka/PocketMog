using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Un vecino de la ciudad: cómo es (para dibujarlo) y qué suele pedir.</summary>
public sealed record NeighborDef(string Id, string Name, Form Form, string Fur, string Pom, string Wings, bool LikesDishes)
{
    public string Hat { get; init; } = "hat_none";

    public string Accessory { get; init; } = "acc_none";

    public string Outfit { get; init; } = "outfit_none";

    /// <summary>Come por dos: pide raciones dobles de plato, o más cantidad si pide cosechas.</summary>
    public bool Hungry { get; init; }

    /// <summary>Solo quiere piezas perfectas: cosechas de plata o de oro.</summary>
    public bool Picky { get; init; }

    /// <summary>Texto que dice lo que suele pedir.</summary>
    public string AsksKey => Hungry ? "town.asks_big" : Picky ? "town.asks_silver" : LikesDishes ? "town.asks_dishes" : "town.asks_crops";
}

/// <summary>Lo que pide un encargo: <paramref name="Count"/> de un cultivo (con calidad mínima) o de un plato.</summary>
public sealed class OrderWant
{
    /// <summary>Cultivo (id de cultivo), plato (id de plato, dish_...) o pez del lago (fish_...).</summary>
    public string Item { get; set; } = string.Empty;

    public int Count { get; set; }

    /// <summary>Calidad mínima (cultivos y peces).</summary>
    public CropQuality MinQuality { get; set; }

    public bool IsDish => Item.StartsWith("dish_", StringComparison.Ordinal);

    public bool IsFish => LakeCatalog.IsFishItem(Item);
}

/// <summary>Un encargo del día.</summary>
public sealed class OrderData
{
    public string Neighbor { get; set; } = string.Empty;

    public List<OrderWant> Wants { get; set; } = new();

    public int Nuts { get; set; }

    public int Stamps { get; set; }

    /// <summary>Receta secreta que te enseña al entregarlo (si la hay).</summary>
    public string? Recipe { get; set; }

    public bool Done { get; set; }
}

public sealed partial class GardenData
{
    /// <summary>Día de juego de los encargos (cambian a las 15:00 UTC, como las diarias).</summary>
    public string? OrdersDay { get; set; }

    public List<OrderData> Orders { get; set; } = new();

    /// <summary>Encargos entregados en total.</summary>
    public int OrdersDone { get; set; }

    /// <summary>Encargos entregados a cada vecino (amistad).</summary>
    public Dictionary<string, int> Friendship { get; set; } = new();
}

public static class OrderCatalog
{
    /// <summary>Encargos por día.</summary>
    public const int PerDay = 3;

    /// <summary>Probabilidad de que uno de los encargos del día sea de pescado (si ya ha pescado alguna vez).</summary>
    public const double FishChance = 0.75;

    /// <summary>Encargos a un mismo vecino para ser su gran amigo (logro con título).</summary>
    public const int BestFriend = 5;

    public static readonly NeighborDef[] Neighbors =
    {
        new("pukla", "Pukla", Form.Chef, "fur_cream", "pom_red", "wing_orange", LikesDishes: true),
        new("mogtaro", "Mogtaro", Form.Adventurer, "fur_cocoa", "pom_green", "wing_teal", LikesDishes: false),
        new("kupalo", "Kupalo", Form.Scholar, "fur_sky", "pom_blue", "wing_purple", LikesDishes: false),
        new("momimo", "Momimo", Form.Bard, "fur_pink", "pom_purple", "wing_pink", LikesDishes: true),
        new("pomkin", "Pomkin", Form.Courier, "fur_mint", "pom_orange", "wing_teal", LikesDishes: false),
        new("moppo", "Moppo", Form.Royal, "fur_lavender", "pom_gold", "wing_angel", LikesDishes: true),
        // El herrero del pueblo y el coleccionista, dueño del museo.
        new("mogferro", "Mogferro", Form.Classic, "fur_gray", "pom_orange", "wing_bat", LikesDishes: true) { Hat = "hat_headband", Outfit = "npc_apron", Hungry = true },
        new("relikupo", "Relikupo", Form.Classic, "fur_cream", "pom_gold", "wing_purple", LikesDishes: false) { Hat = "hat_tophat", Accessory = "acc_monocle", Outfit = "outfit_tuxedo", Picky = true },
    };

    /// <summary>Quien vende en el puesto del Bazar Kupo: no pide encargos ni cuenta como vecino.</summary>
    public static readonly NeighborDef Vendor = new(TownMap.Stallkeeper, "Bazamog", Form.Classic, "fur_sand", "pom_gold", "wing_purple", LikesDishes: false) { Hat = "npc_turban", Outfit = "npc_vest" };

    /// <summary>El marinero del puerto y la enfermera de la caracola (que es una Paissa: su aspecto de aquí no se usa). Tampoco cuentan como vecinos.</summary>
    public static readonly NeighborDef Sailor = new(SeaCatalog.Sailor, "Barbamog", Form.Classic, "fur_cream", "pom_blue", "wing_teal", LikesDishes: true) { Hat = "npc_captain", Outfit = "npc_sailor" };

    public static readonly NeighborDef Nurse = new(SeaCatalog.Nurse, "Nacarina", Form.Classic, "fur_cream", "pom_red", "wing_pink", LikesDishes: false);

    public static NeighborDef? Neighbor(string? id) => Neighbors.FirstOrDefault(n => n.Id == id);
}

public sealed partial class GardenSim
{
    /// <summary>Los encargos de hoy (los crea si ha cambiado el día).</summary>
    public IReadOnlyList<OrderData> TodayOrders
    {
        get
        {
            EnsureOrders(sim.Now);
            return Data.Orders;
        }
    }

    /// <summary>Encargos de hoy que ya se pueden entregar.</summary>
    public int OrdersReady => TodayOrders.Count(o => !o.Done && CanDeliver(o));

    /// <summary>
    /// Crea los encargos del día si toca. Salen siempre los mismos para el mismo día (por si cierras y abres),
    /// y piden cosas que se pueden plantar con tu nivel de huerto.
    /// </summary>
    public void EnsureOrders(DateTime utc)
    {
        var day = DailyCatalog.GameDay(utc);
        Data.Orders ??= new();
        if (Data.OrdersDay == day && Data.Orders.Count > 0)
            return;
        Data.OrdersDay = day;
        Data.Orders.Clear();

        var r = new Random(int.Parse(day.Replace("-", string.Empty), System.Globalization.CultureInfo.InvariantCulture) ^ (sim.Profile.Generation * 7919) ^ 0x51ab);
        var crops = GardenCatalog.Crops.Where(c => !c.Rare && !c.GivesNuts && c.Level <= Level && Seasons.InSeason(c)).ToList();
        if (crops.Count == 0)
            return;
        var known = CookingCatalog.Recipes.Where(r => KnowsRecipe(r) && r.Needs.All(n => n.Crop == HiveCatalog.Honey ? Hives.Count > 0 : LakeCatalog.IsFishItem(n.Crop) ? (LakeCatalog.OfItem(n.Crop) is { Sea: true } s ? sim.Sea.RecordOf(s.Id) != null : sim.Lake.Data.Caught > 0) : GardenCatalog.Get(n.Crop) is { } c && Seasons.InSeason(c))).ToList();
        var neighbors = OrderCatalog.Neighbors.OrderBy(_ => r.Next()).Take(OrderCatalog.PerDay).ToList();

        // Una receta secreta como mucho al día, si hay alguna que se pueda cultivar entera con tu nivel.
        var secret = CookingCatalog.Secrets
            .Where(s => !KnowsRecipe(s) && s.Needs.All(n => GardenCatalog.Get(n.Crop) is { } c && c.Level <= Level && Seasons.InSeason(c)))
            .OrderBy(_ => r.Next()).FirstOrDefault();

        // Pescado: solo si ya ha pescado, y de las zonas abiertas hoy que no piden un tiempo ni una estación concretos (así siempre se puede).
        var open = LakeCatalog.OpenZones(day);
        var fishes = sim.Lake.Data.Caught > 0 && r.NextDouble() < OrderCatalog.FishChance
            ? LakeCatalog.Fish.Where(f => f.Asked && open.Contains(f.Zone) && f.Sky == FishSky.Any && f.Season == null).ToList()
            : new List<FishDef>();

        // Y de alta mar, lo que ya se ha pescado alguna vez.
        if (sim.Sea.Data.Caught > 0 && (fishes.Count > 0 || r.NextDouble() < OrderCatalog.FishChance))
            fishes.AddRange(SeaCatalog.Fish.Where(f => f.Asked && f.Sky == FishSky.Any && sim.Sea.RecordOf(f.Id) != null));
        var fishAt = fishes.Count == 0 ? -1 : secret != null ? 1 + r.Next(neighbors.Count - 1) : r.Next(neighbors.Count);

        for (var i = 0; i < neighbors.Count; i++)
        {
            var nb = neighbors[i];
            var order = new OrderData { Neighbor = nb.Id };
            double value;
            if (i == 0 && secret != null)
            {
                // Te enseña su receta si le traes sus ingredientes (de plata).
                foreach (var (crop, count) in secret.Needs)
                    order.Wants.Add(new OrderWant { Item = crop, Count = count, MinQuality = CropQuality.Silver });
                order.Recipe = secret.Id;
                value = secret.Needs.Sum(n => NeedValue(n.Crop) * n.Count * 1.25);
            }
            else if (i == fishAt)
            {
                value = 0;
                foreach (var f in fishes.OrderBy(_ => r.Next()).Take(1 + (r.NextDouble() < 0.4 ? 1 : 0)))
                {
                    var count = f.Rarity == FishRarity.Common ? 1 + r.Next(2) + (nb.Hungry ? 1 : 0) : 1;
                    var q = nb.Picky || r.NextDouble() < 0.25 ? CropQuality.Silver : CropQuality.Normal;
                    order.Wants.Add(new OrderWant { Item = f.Item, Count = count, MinQuality = q });
                    value += f.Price * 1.6 * count * (q == CropQuality.Silver ? 1.4 : 1);
                }
            }
            else if (nb.LikesDishes && known.Count > 0 && r.NextDouble() < 0.7)
            {
                var dish = known[r.Next(known.Count)];
                var count = nb.Hungry || r.NextDouble() < 0.35 ? 2 : 1;
                order.Wants.Add(new OrderWant { Item = dish.Dish, Count = count });
                value = dish.Needs.Sum(n => NeedValue(n.Crop) * n.Count) * count;
            }
            else
            {
                var kinds = 1 + (r.NextDouble() < 0.4 ? 1 : 0);
                value = 0;
                foreach (var crop in crops.OrderBy(_ => r.Next()).Take(kinds))
                {
                    var count = 2 + r.Next(Math.Max(1, 5 - kinds)) + (nb.Hungry ? 2 : 0);
                    var q = nb.Picky || (crop.Level >= 4 && r.NextDouble() < 0.35) ? CropQuality.Silver : CropQuality.Normal;
                    order.Wants.Add(new OrderWant { Item = crop.Id, Count = count, MinQuality = q });
                    value += crop.SellPrice * count * (q == CropQuality.Silver ? 1.25 : 1);
                }
            }

            // Pagan algo más que venderlo, y unos sellos.
            order.Nuts = (int)Math.Round(value * 1.5) + 20;
            order.Stamps = order.Recipe != null ? 2 : 1;
            Data.Orders.Add(order);
        }
    }

    /// <summary>Cuántas tiene de lo que pide (en la cesta o en la nevera del lago con esa calidad o mejor, o en la despensa si es un plato).</summary>
    public int HaveFor(OrderWant w) => w.IsDish
        ? sim.PantryCount(w.Item)
        : w.IsFish ? sim.Lake.Have(w.Item, (FishQuality)w.MinQuality)
        : Enum.GetValues<CropQuality>().Where(q => q >= w.MinQuality).Sum(q => BasketCount(GardenCatalog.BasketKey(w.Item, q)));

    public bool CanDeliver(OrderData o) => !o.Done && o.Wants.Count > 0 && o.Wants.All(w => HaveFor(w) >= w.Count);

    /// <summary>Entrega un encargo: gasta lo que pide (primero la calidad más baja que valga), paga y suma amistad.</summary>
    public GardenResult Deliver(int index)
    {
        var orders = TodayOrders;
        if (index < 0 || index >= orders.Count || orders[index] is not { Done: false } o)
            return GardenResult.Nothing;
        if (!CanDeliver(o))
            return GardenResult.NoItem;

        foreach (var w in o.Wants)
        {
            var left = w.Count;
            if (w.IsDish)
            {
                for (; left > 0; left--)
                    sim.TakeFromPantry(w.Item);
                continue;
            }

            if (w.IsFish)
            {
                sim.Lake.Use(w.Item, w.Count, (FishQuality)w.MinQuality);
                continue;
            }

            foreach (var q in Enum.GetValues<CropQuality>().Where(q => q >= w.MinQuality))
            {
                var key = GardenCatalog.BasketKey(w.Item, q);
                var take = Math.Min(left, BasketCount(key));
                if (take <= 0)
                    continue;
                Data.Basket[key] -= take;
                if (Data.Basket[key] <= 0)
                    Data.Basket.Remove(key);
                left -= take;
                if (left == 0)
                    break;
            }
        }

        o.Done = true;
        Data.OrdersDone++;
        Data.Friendship ??= new();
        Data.Friendship[o.Neighbor] = Data.Friendship.GetValueOrDefault(o.Neighbor) + 1;
        sim.AddNuts(o.Nuts, quiet: true);
        sim.AddStamps(o.Stamps);
        if (o.Recipe != null)
            LearnRecipe(o.Recipe);
        FarmXp(10);
        sim.Touch();
        Event?.Invoke(new GardenEvent(GardenEventKind.OrderDone, -1, o.Recipe, Amount: o.Nuts));
        return GardenResult.Ok;
    }

    public int Friendship(string neighbor) => Data.Friendship?.GetValueOrDefault(neighbor) ?? 0;
}
