using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>
/// Lo que hace un vecino en un rato. Kind: «home», «sleep», «work», «visit» (en casa de otro), «shop» (en el negocio de otro), «eat» (en la cocina),
/// «spot» (en un sitio de la calle) o «stroll» (paseando de un lado a otro).
/// </summary>
public readonly record struct TownStay(string Kind, string? Building = null, string? Spot = null, int Pick = 0)
{
    public bool Outdoors => Building == null;
}

/// <summary>
/// La rutina de los vecinos: según la hora trabajan, comen, se visitan, van a sus sitios preferidos o duermen, cada uno a su manera.
/// Cambia cada pocos minutos y no se repite de un día a otro. Todos los planes se hacen a la vez, para que quien va de visita encuentre a alguien.
/// </summary>
public static class TownRoutine
{
    /// <summary>Minutos que dura cada rato.</summary>
    public const int Minutes = 8;

    /// <summary>Los que caben en un mismo sitio.</summary>
    private const int Crowd = 3;

    public static long TurnNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds() / (60 * Minutes);

    /// <summary>Parte del día: madrugada y amanecer, mañana, hora de comer, tarde, anochecer y noche.</summary>
    public static int Period(float hour) => hour switch
    {
        >= 5 and < 8 => 0,
        >= 8 and < 13 => 1,
        >= 13 and < 15 => 2,
        >= 15 and < 19 => 3,
        >= 19 and < 22 => 4,
        _ => 5,
    };

    /// <summary>Lo que suele hacer cada uno en cada parte del día, con su peso.</summary>
    private static readonly Dictionary<string, string[]> Habits = new()
    {
        ["pukla"] = new[]
        {
            "work 35 garden 20 home 15 bazaar 15 stroll 15",
            "work 50 bazaar 15 garden 12 farm 13 hall 10",
            "work 70 plaza 15 bench 15",
            "work 35 visit 20 lake 12 beds 15 stroll 18",
            "work 50 theatre 18 visit 17 fountain 15",
            "sleep 48 work 22 lamp 15 visit 15 spring 12",
        },
        ["mogtaro"] = new[]
        {
            "woods 30 hill 25 stroll 25 eat 20",
            "stroll 25 forge 20 woods 25 beach 15 post 15",
            "eat 45 bench 25 plaza 30",
            "woods 22 farm 18 forge 20 hill 20 visit 20",
            "eat 25 home 20 fountain 20 visit 35 spring 18",
            "stroll 26 sleep 34 lamp 14 stars 14 visit 12",
        },
        ["kupalo"] = new[]
        {
            "sleep 35 home 25 beds 20 stroll 20",
            "museum 35 home 20 woods 20 hall 12 statue 13",
            "eat 35 bench 35 home 30",
            "museum 25 lake 20 home 20 clock 15 visit 20",
            "home 30 theatre 25 eat 25 plaza 20 spring 18",
            "stars 42 home 20 sleep 28 museum 10",
        },
        ["momimo"] = new[]
        {
            "sleep 55 home 25 plaza 20",
            "work 40 stage 25 fountain 15 post 10 stroll 10",
            "eat 40 beach 25 plaza 35",
            "work 35 stage 25 visit 20 friend 20",
            "work 50 fountain 20 visit 30",
            "work 28 sleep 36 lamp 18 visit 18 spring 14",
        },
        ["pomkin"] = new[]
        {
            "work 40 stroll 40 bazaar 20",
            "stroll 40 work 30 hall 10 forge 10 farm 10",
            "eat 40 bench 30 beach 30",
            "stroll 35 work 30 lake 15 visit 20 spring 12",
            "eat 25 home 20 theatre 20 visit 35",
            "sleep 60 work 14 home 14 pier 12",
        },
        ["moppo"] = new[]
        {
            "sleep 45 home 25 beds 30",
            "work 50 statue 15 plaza 20 bazaar 15",
            "eat 40 work 20 fountain 40",
            "work 40 visit 25 clock 15 theatre 20",
            "theatre 35 home 25 eat 20 plaza 20 spring 25",
            "sleep 58 home 16 work 12 fountain 14",
        },
        ["mogferro"] = new[]
        {
            "work 40 hill 20 eat 25 stroll 15",
            "work 65 woods 15 post 10 bazaar 10",
            "eat 50 work 25 lake 25",
            "work 55 pier 20 visit 25",
            "eat 35 work 25 home 15 friend 25 spring 22",
            "work 30 sleep 46 lamp 24",
        },
        ["relikupo"] = new[]
        {
            "beach 35 home 30 work 35 spring 24",
            "work 55 beach 15 hall 15 woods 15",
            "eat 35 bench 30 statue 35",
            "work 45 bazaar 15 visit 25 beach 15",
            "home 25 theatre 25 work 20 statue 30",
            "sleep 45 work 25 stars 16 clock 14",
        },
    };

    /// <summary>Lo que hace falta haber construido para cada sitio y a dónde va si no está.</summary>
    private static (string? Work, string Instead) Needs(string spot) => spot switch
    {
        "fountain" => ("fountain", "plaza"),
        "bench" => ("benches", "plaza"),
        "stage" => ("stage", "plaza"),
        "clock" => ("clock", "bazaar"),
        "statue" => ("statue", "plaza"),
        "beds" => ("flowers", "garden"),
        "lamp" => ("lamps", "plaza"),
        "hill" => ("stairs", "woods"),
        RestCatalog.Spring => (RestCatalog.Spring, "hill"),
        "stars" => ("stairs", "plaza"),
        "beach" or "pier" => ("bridge", "lake"),
        _ => (null, spot),
    };

    /// <summary>Dónde está cada sitio de la calle. <paramref name="pick"/>: cuál, si hay varios (bancos, farolas...).</summary>
    public static Vector2 At(string spot, int pick)
    {
        static T Of<T>(T[] list, int i) => list[Math.Abs(i) % list.Length];
        return spot switch
        {
            "fountain" => TownMap.WorkSpots["fountain"].At() + new Vector2(pick % 2 == 0 ? -118 : 118, 34),
            "bench" => Of(TownMap.Benches, pick) + new Vector2(0, 40),
            "bazaar" => new Vector2(1556, 520),
            "garden" => new Vector2(1640, 796),
            "woods" => new Vector2(1868, 308),
            "lake" => new Vector2(3130, 884),
            "farm" => new Vector2(1640, 884),
            "stage" => TownMap.WorkSpots["stage"].At() + new Vector2(0, 78),
            "clock" => TownMap.WorkSpots["clock"].At() + new Vector2(0, 56),
            "statue" => TownMap.WorkSpots["statue"].At() + new Vector2(-70, 60),
            "beds" => Of(TownMap.Beds, pick) + new Vector2(0, 44),
            "lamp" => new Vector2(Of(TownMap.LampXs, pick) + 44, pick % 2 == 0 ? TownMap.LampY0 + 34 : TownMap.LampY1 - 34),
            "hill" => new Vector2(400, 600),
            RestCatalog.Spring => TownMap.WorkSpots[RestCatalog.Spring].At() + new Vector2(136, 18),
            "stars" => TownMap.Telescope + new Vector2(60, 60),
            "beach" => new Vector2(3820, 560),
            "pier" => new Vector2((TownMap.Pier.X + TownMap.Pier.Y) / 2, 800),
            _ => TownMap.Plaza + new Vector2(pick % 2 == 0 ? -170 : 170, 40),
        };
    }

    /// <summary>Hasta dónde se mueve mientras está allí.</summary>
    public static Vector2 Reach(string spot) => spot switch
    {
        "pier" => new Vector2(18, 60),
        "beach" or "hill" => new Vector2(130, 80),
        "plaza" => new Vector2(90, 60),
        "bazaar" => new Vector2(96, 18),
        _ => new Vector2(66, 30),
    };

    private static (long Turn, int Period, int Works) cachedFor = (-1, -1, -1);
    private static Dictionary<string, TownStay> cached = new();

    /// <summary>El plan de todos para ese rato y esa hora.</summary>
    public static IReadOnlyDictionary<string, TownStay> Plan(long turn, float hour, ICollection<string> works)
    {
        var key = (turn, Period(hour), works.Count);
        if (key == cachedFor)
            return cached;
        cached = Make(turn, key.Item2, works);
        cachedFor = key;
        return cached;
    }

    private static int Dice(string id, long turn, int salt)
    {
        var h = 17u;
        foreach (var c in id)
            h = (h * 31) + c;
        h ^= (uint)turn * 2654435761u;
        h += (uint)salt * 40503u;
        h ^= h >> 15;
        h *= 2246822519u;
        h ^= h >> 13;
        h *= 3266489917u;
        h ^= h >> 16;
        return (int)(h & 0x7FFFFFFF);
    }

    private static string Roll(string id, long turn, int period, string? not = null)
    {
        var parts = Habits[id][period].Split(' ');
        var total = 0;
        for (var i = 0; i < parts.Length; i += 2)
            total += parts[i] == not ? 0 : int.Parse(parts[i + 1]);
        var roll = Dice(id, turn, period) % total;
        for (var i = 0; i < parts.Length; i += 2)
        {
            if (parts[i] == not)
                continue;
            roll -= int.Parse(parts[i + 1]);
            if (roll < 0)
                return parts[i];
        }

        return "stroll";
    }

    private static Dictionary<string, TownStay> Make(long turn, int period, ICollection<string> works)
    {
        var plan = new Dictionary<string, TownStay>();
        var social = new List<(string Id, string What)>();
        var order = OrderCatalog.Neighbors.Select(n => n.Id).OrderBy(id => Dice(id, turn, 77)).ToList();
        int In(string? building) => plan.Count(p => p.Value.Building == building && building != null);
        int Near(string spot, int pick) => plan.Count(p => p.Value.Spot == spot && p.Value.Pick == pick);

        TownStay Out(string id, string spot)
        {
            // Solo una vuelta: el sitio de repuesto siempre está abierto o es otro que no pide obra.
            for (var i = 0; i < 2 && Needs(spot) is { Work: { } work } need && !works.Contains(work); i++)
                spot = need.Instead;
            var pick = Dice(id, turn, 5) % 6;
            if (spot is not ("bench" or "beds" or "lamp" or "plaza" or "fountain"))
                pick = 0;
            return Near(spot, pick) >= Crowd ? new TownStay("stroll", Pick: pick) : new TownStay("spot", Spot: spot, Pick: pick);
        }

        TownStay Client(string id, string shop, string kind)
            => TownMap.Building(shop)!.Owner == id ? new TownStay("work", shop) : plan.Count(p => p.Value.Building == shop && p.Value.Kind != "work") >= Crowd ? new TownStay("stroll") : new TownStay(kind, shop);

        foreach (var id in order)
        {
            // Lo mismo dos ratos seguidos, solo si es trabajar o dormir.
            var before = Roll(id, turn - 1, period);
            var what = Roll(id, turn, period, before is "work" or "sleep" ? null : before);
            var home = TownMap.HouseOf(id).Id;
            switch (what)
            {
                case "visit" or "friend":
                    social.Add((id, what));
                    break;
                case "home" or "sleep":
                    plan[id] = new TownStay(what, home);
                    break;
                case "work":
                    plan[id] = TownMap.ShopOf(id) is { } shop ? new TownStay("work", shop.Id) : new TownStay("stroll");
                    break;
                case "eat":
                    plan[id] = Client(id, "kitchen", "eat");
                    break;
                case "forge" or "hall" or "museum" or "theatre" or "post":
                    plan[id] = Client(id, what, "shop");
                    break;
                case "stroll":
                    plan[id] = new TownStay("stroll");
                    break;
                default:
                    plan[id] = Out(id, what);
                    break;
            }
        }

        // Los que quieren compañía van a donde ya hay alguien.
        foreach (var (id, what) in social)
        {
            var salt = Dice(id, turn, 9);

            // Si no hay nadie en casa, alguno de los que andan por ahí se queda en la suya para recibirle.
            if (what == "visit" && salt % 4 != 0 && !plan.Any(p => p.Value.Kind == "home")
                && plan.Where(p => p.Value.Kind is "spot" or "stroll" or "shop").OrderBy(p => Dice(p.Key, turn, 31)).Select(p => p.Key).FirstOrDefault() is { } hosting)
                plan[hosting] = new TownStay("home", TownMap.HouseOf(hosting).Id);
            var hosts = plan.Where(p => what == "visit" ? p.Value.Kind is "home" or "work" && In(p.Value.Building) < Crowd : p.Value.Spot != null && Near(p.Value.Spot, p.Value.Pick) < Crowd)
                .OrderBy(p => p.Value.Kind == "work").ThenBy(p => Dice(p.Key, turn, salt % 97)).ToList();
            if (hosts.Count == 0)
                plan[id] = Out(id, "plaza");
            else if (hosts[0].Value is { Kind: "home" } h)
                plan[id] = new TownStay("visit", h.Building);
            else
                plan[id] = hosts[0].Value.Building is { } shop ? Client(id, shop, "shop") : hosts[0].Value;
        }

        // Que siempre haya alguien por la calle: dos de día y uno de noche.
        var few = period == 5 ? 1 : 2;
        foreach (var id in order.Where(id => plan[id].Kind is "home" or "shop" or "eat" or "work").OrderBy(id => plan[id].Kind == "home" ? 1 : 0).ToList())
        {
            if (plan.Count(p => p.Value.Outdoors) >= few)
                break;
            if (plan[id].Kind != "home" || In(plan[id].Building) == 1)
                plan[id] = Out(id, period == 5 ? "lamp" : "bench");
        }

        return plan;
    }
}
