using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

public enum TownKind
{
    /// <summary>Negocio de un vecino: se entra y se hacen cosas.</summary>
    Shop,

    /// <summary>Casa de un vecino: se entra a verle y a curiosear.</summary>
    House,

    /// <summary>Lleva a otra pantalla (tu casa, el huerto, el lago...).</summary>
    Gate,

    /// <summary>Puesto en la calle, con quien lo atiende detrás del mostrador: al acercarse se ve de cerca.</summary>
    Stall,

    /// <summary>Del puerto: la cabaña del marinero y la caracola de la enfermera. No cuentan con los del pueblo.</summary>
    Port,
}

/// <summary>
/// Un edificio del pueblo. (<paramref name="X"/>, <paramref name="Y"/>) es el pie de la fachada; <paramref name="Half"/>, medio ancho
/// de lo que ocupa, y <paramref name="Height"/>, lo que tapa hacia arriba.
/// </summary>
public sealed record TownBuilding(string Id, string? Owner, TownKind Kind, float X, float Y, float Half, float Height)
{
    public const float Depth = 62;

    /// <summary>Donde hay que ponerse para entrar: delante o, si está al borde del pueblo y delante no hay sitio, detrás.</summary>
    public Vector2 Door => Y + 16 > TownMap.Bottom ? new(X, Y - Depth - 4) : new(X, Y + 16);

    public string NameKey => Kind == TownKind.House ? "town.house" : "town.b." + Id;
}

/// <summary>Algo plantado en el pueblo: árboles, arbustos, rocas... <paramref name="Radius"/> 0: no estorba al pasar.</summary>
public readonly record struct TownProp(string Kind, float X, float Y, float Size, float Radius)
{
    public Vector2 At() => new(X, Y);
}

/// <summary>
/// El plano del pueblo: calles, edificios, árboles y lo que no se puede atravesar. X va de izquierda a derecha e Y, del horizonte
/// hacia delante. A la izquierda está la colina y a la derecha, pasado el río, la playa: se abren con obras.
/// </summary>
public static class TownMap
{
    public const float Width = 5300;

    /// <summary>Hasta dónde llega el plano mientras no hay puerto.</summary>
    public const float Shore = 4300;
    public const float Height = 1000;

    /// <summary>Hasta dónde se puede andar hacia el fondo y hacia delante.</summary>
    public const float Top = 262;
    public const float Bottom = 950;

    // La colina llega hasta su muro; el río separa la playa.
    public const float CliffX = 760;
    public const float CliffW = 46;
    public const float RiverX = 3330;
    public const float RiverW = 130;

    /// <summary>Paso de la escalera y del puente (de Y a Y).</summary>
    public static readonly Vector2 Stairs = new(468, 556);
    public static readonly Vector2 Bridge = new(462, 550);

    public const float SeaY = 742;
    public static readonly Vector2 Pier = new(3890, 3962);
    public const float PierEnd = 912;

    // El puerto, al final de la playa: su muelle, la barca (en el agua o en la grada, mientras se hace) y lo que tiene alrededor.
    public const float HarborX = 4310;
    public static readonly Vector2 Dock = new(4960, 5046);
    public static readonly Vector2 Boat = new(5152, 888);
    public static readonly Vector2 Cradle = new(5188, 654);
    public static readonly Vector2 Fire = new(4530, 616);
    public static readonly Vector2 Board = new(4668, 584);
    public static readonly Vector2 Basket = new(4926, 482);
    public static readonly Vector2 Lighthouse = new(5190, 430);
    public static readonly Vector2 Rack = new(5040, 520);
    public static readonly Vector2 Crates = new(4850, 662);

    /// <summary>Lo del puerto que estorba al pasar, con su radio.</summary>
    private static readonly (Vector2 At, float Radius)[] HarborSolids = { (Cradle, 66), (Fire, 26), (Board, 26), (Basket, 24), (Lighthouse, 66), (Rack, 38), (Crates, 34) };

    public static readonly Vector2 Plaza = new(1985, 520);

    /// <summary>Calles: la de los negocios, la de las casas y las que las unen.</summary>
    public static readonly (float X0, float X1, float Y0, float Y1)[] Roads =
    {
        (820, 3310, 268, 338),
        (820, 3240, 778, 848),
        (1072, 1132, 338, 778),
        (1950, 2020, 338, 778),
        (2700, 2760, 338, 778),
        (806, 1072, 482, 542),
        (1132, 1790, 482, 542),
        (2760, 3340, 478, 534),
        (3180, 3240, 848, 908),
    };

    /// <summary>La vereda que va de la calle de las casas a la puerta de tu huerto, que está al lado de tu casa.</summary>
    public static readonly Vector2[] Yard = { new(1630, 784), new(1631, 766), new(1630, 748) };

    /// <summary>Quien atiende el puesto del Bazar Kupo. No es un vecino: vive de feria en feria.</summary>
    public const string Stallkeeper = "bazamog";

    public static readonly TownBuilding[] Buildings =
    {
        // Calle de los negocios.
        new("forge", "mogferro", TownKind.Shop, 960, 250, 116, 220),
        new("kitchen", "pukla", TownKind.Shop, 1270, 250, 118, 220),
        new("hall", "moppo", TownKind.Shop, 1640, 250, 150, 262),
        new("museum", "relikupo", TownKind.Shop, 2150, 250, 172, 250),
        new("theatre", "momimo", TownKind.Shop, 2560, 250, 148, 240),
        new("post", "pomkin", TownKind.Shop, 2920, 250, 112, 216),

        // Calle de las casas.
        new("house_pukla", "pukla", TownKind.House, 950, 760, 78, 176),
        new("house_mogferro", "mogferro", TownKind.House, 1232, 760, 78, 176),
        new("house_momimo", "momimo", TownKind.House, 1432, 760, 78, 176),
        new("garden", null, TownKind.Gate, 1630, 742, 92, 118),
        new("home", null, TownKind.Gate, 1822, 760, 88, 190),
        new("house_moppo", "moppo", TownKind.House, 2215, 760, 84, 196),
        new("house_kupalo", "kupalo", TownKind.House, 2418, 760, 78, 176),
        new("house_relikupo", "relikupo", TownKind.House, 2606, 760, 78, 176),
        new("house_pomkin", "pomkin", TownKind.House, 2880, 760, 78, 176),
        new("house_mogtaro", "mogtaro", TownKind.House, 3110, 760, 78, 176),

        // El mercado: en la calle que va de la escalera a la plaza.
        new("bazaar", Stallkeeper, TownKind.Stall, 1556, 478, 106, 158),

        // Lo que lleva a otras pantallas.
        new("woods", null, TownKind.Gate, 1868, 250, 44, 150),
        new("lake", null, TownKind.Gate, 3210, 962, 104, 150),
        new("farm", null, TownKind.Gate, 1560, 962, 88, 130),

        // El puerto.
        new("conch", SeaCatalog.Nurse, TownKind.Port, 4436, 430, 100, 236),
        new("cabin", SeaCatalog.Sailor, TownKind.Port, 4776, 430, 112, 226),
    };

    /// <summary>Sitio de cada obra (para plantarse delante y para que no se atraviese). Radio 0: no estorba.</summary>
    public static readonly Dictionary<string, TownProp> WorkSpots = new()
    {
        ["fountain"] = new("fountain", 1985, 522, 1.3f, 74),
        ["stage"] = new("stage", 2330, 520, 1, 88),
        ["clock"] = new("clock", 2560, 510, 1, 34),
        ["statue"] = new("statue", 2074, 722, 1, 34),
        [RestCatalog.Spring] = new(RestCatalog.Spring, 262, 800, 1, 84),
    };

    /// <summary>Bancos de la obra de los bancos y macizos de la obra de las flores.</summary>
    public static readonly Vector2[] Benches = { new(1838, 462), new(2134, 462), new(1838, 612), new(2134, 612), new(1210, 640), new(2850, 640) };
    public static readonly Vector2[] Beds = { new(1880, 420), new(2092, 420), new(1880, 650), new(2092, 650), new(1000, 610), new(2620, 640), new(3040, 640), new(1284, 392) };
    public static readonly float[] LampXs = { 850, 1156, 1440, 1800, 2360, 2784, 3080, 3290 };

    /// <summary>Las dos filas de farolas.</summary>
    public const float LampY0 = 352;
    public const float LampY1 = 862;

    public static readonly TownProp[] Props = MakeProps().ToArray();

    private static IEnumerable<TownProp> MakeProps()
    {
        // Entre los negocios, por detrás de la calle.
        foreach (var (kind, x, y, s) in new (string, float, float, float)[]
        {
            ("oak", 815, 246, 150), ("fir", 1108, 236, 150), ("fir", 1436, 232, 164), ("fir", 1806, 226, 150), ("fir", 1932, 224, 172), ("oak", 2368, 238, 158), ("fir", 2744, 232, 156), ("oak", 3074, 244, 160), ("fir", 3170, 230, 174), ("oak", 3262, 246, 146),

            // La franja del medio: árboles sueltos, setas y rocas.
            ("sakura", 890, 420, 118), ("oak", 1010, 700, 128), ("bush", 1190, 388, 20), ("sakura", 1186, 652, 116), ("bush", 1178, 572, 18), ("oak", 1366, 436, 112), ("bush", 1418, 576, 18), ("rock", 1262, 440, 22), ("fir", 1530, 672, 128), ("bush", 1426, 452, 20), ("toadstool", 1660, 600, 34), ("sakura", 1734, 652, 118), ("rock", 1716, 574, 18), ("bush", 1628, 618, 18),
            ("bush", 1744, 440, 20), ("sakura", 2240, 420, 120), ("oak", 2240, 650, 136), ("bush", 2440, 430, 22), ("rock", 2470, 640, 24), ("fir", 2650, 620, 140), ("bush", 2650, 420, 20),
            ("sakura", 2820, 430, 116), ("oak", 2960, 630, 134), ("toadstool", 2900, 660, 30), ("rock", 3040, 420, 22), ("bush", 3120, 640, 22), ("sakura", 3240, 660, 124), ("bush", 3270, 420, 20), ("rock", 880, 660, 26),

            // Entre las casas.
            ("bush", 1052, 736, 16), ("fir", 1332, 704, 130), ("fir", 2140, 690, 132), ("bush", 2322, 752, 18), ("oak", 2996, 752, 112), ("bush", 3218, 748, 18),

            // Delante, donde acaba el pueblo.
            ("bush", 860, 936, 22), ("oak", 1020, 962, 120), ("bush", 1300, 950, 24), ("bush", 1820, 950, 22), ("oak", 2090, 966, 116), ("bush", 2360, 948, 24), ("rock", 2600, 944, 26), ("bush", 2840, 950, 22), ("oak", 3040, 962, 118),

            // La colina.
            ("greattree", 330, 420, 240), ("fir", 80, 300, 150), ("fir", 180, 280, 138), ("fir", 560, 282, 148), ("fir", 690, 300, 136), ("rock", 640, 640, 30), ("bush", 130, 560, 22), ("sakura", 120, 780, 130), ("bush", 520, 860, 24), ("rock", 250, 880, 26), ("oak", 670, 880, 126),

            // La playa.
            ("palm", 3530, 330, 132), ("palm", 3700, 300, 120), ("palm", 4030, 310, 136), ("palm", 4210, 420, 128), ("palm", 4180, 660, 120), ("rock", 3580, 660, 28), ("rock", 4090, 700, 32), ("bush", 3560, 440, 20),

            // El puerto.
            ("palm", 4312, 320, 128), ("palm", 4606, 306, 138), ("palm", 4972, 312, 126), ("rock", 4350, 676, 30), ("rock", 5262, 560, 34), ("bush", 4618, 440, 18), ("bush", 5096, 330, 22),
        })
            yield return new TownProp(kind, x, y, s, kind switch { "bush" => s * 0.9f, "rock" => s, "toadstool" => 12, "greattree" => 46, "palm" => 10, _ => 15 });
    }

    /// <summary>Cosas de las zonas que se abren: el telescopio, la campana y la botella de la playa.</summary>
    public static readonly Vector2 Telescope = new(500, 470);
    public static readonly Vector2 Bell = new(190, 640);

    /// <summary>El castillo de arena, la tabla de surf y la caracola del mirador; el poste de las cometas y la puerta del Gran Árbol.</summary>
    public static readonly Vector2 Castle = new(3660, 640);
    public static readonly Vector2 Surf = new(4064, 572);
    public static readonly Vector2 Echo = new(692, 420);
    public static readonly Vector2 Kites = new(392, 700);
    public static readonly Vector2 TreeDoor = new(330, 424);
    public static readonly Vector2 Bottle = new(3760, 700);

    /// <summary>La hamaca, entre sus dos palmeras.</summary>
    public static readonly Vector2 Hammock = new(3872, 398);

    /// <summary>La hoguera de los vecinos, en la arena, con un tronco a cada lado.</summary>
    public static readonly Vector2 Camp = new(3988, 652);

    public static TownBuilding? Building(string? id) => Buildings.FirstOrDefault(b => b.Id == id);

    public static TownBuilding HouseOf(string neighbor) => Buildings.First(b => b.Kind == TownKind.House && b.Owner == neighbor);

    public static TownBuilding? ShopOf(string neighbor) => Buildings.FirstOrDefault(b => b.Kind == TownKind.Shop && b.Owner == neighbor);

    /// <summary>Zona del pueblo en ese punto.</summary>
    public static string ZoneAt(float x) => x < CliffX + (CliffW / 2) ? "hill" : x > RiverX + (RiverW / 2) ? "beach" : "town";

    /// <summary>¿Se puede pisar ahí? <paramref name="body"/>: lo que ocupa quien pisa, hacia cada lado.</summary>
    public static bool Free(float x, float y, ICollection<string> works, float body = 13)
    {
        if (x < 34 || x > Width - 34 || y < Top || y > Bottom)
            return false;

        // El muro de la colina y el río, salvo por la escalera y el puente.
        if (x > CliffX - body && x < CliffX + CliffW + body && !(works.Contains("stairs") && y > Stairs.X + 6 && y < Stairs.Y - 4))
            return false;
        if (x > RiverX - body && x < RiverX + RiverW + body && !(works.Contains("bridge") && y > Bridge.X + 8 && y < Bridge.Y - 2))
            return false;

        // En la playa, hasta la orilla; por el muelle se llega más lejos.
        if (x >= RiverX + RiverW && y > SeaY && !(y < PierEnd && ((x > Pier.X + 10 && x < Pier.Y - 10) || (x > Dock.X + 10 && x < Dock.Y - 10))))
            return false;

        foreach (var b in Buildings)
        {
            if (x > b.X - b.Half - body && x < b.X + b.Half + body && y > b.Y - TownBuilding.Depth && y < b.Y + 8)
                return false;
        }

        foreach (var p in Props)
        {
            if (p.Radius > 0 && Hit(x, y, p.X, p.Y, p.Radius + body))
                return false;
        }

        foreach (var (id, p) in WorkSpots)
        {
            if (works.Contains(id) && Hit(x, y, p.X, p.Y, p.Radius + (body * 0.6f)))
                return false;
        }

        if (works.Contains("benches") && Any(Benches, x, y, 26 + body))
            return false;
        if (works.Contains("flowers") && Any(Beds, x, y, 30 + body))
            return false;
        if (works.Contains("lamps"))
        {
            foreach (var lx in LampXs)
            {
                if (MathF.Abs(lx - x) < 30 && (Hit(x, y, lx, LampY0, 7 + body) || Hit(x, y, lx, LampY1, 7 + body)))
                    return false;
            }
        }

        // Los carteles de las obras que faltan.
        if (!works.Contains("stairs") && Hit(x, y, CliffX + CliffW + 44, 540, 12 + body))
            return false;
        if (!works.Contains("bridge") && Hit(x, y, RiverX - 34, 506, 12 + body))
            return false;
        if (x < CliffX)
            return !Hit(x, y, Telescope.X, Telescope.Y, 16 + body) && !Hit(x, y, Bell.X, Bell.Y, 24 + body) && !Hit(x, y, Echo.X, Echo.Y, 30 + body) && !Hit(x, y, Kites.X, Kites.Y, 30 + body);
        if (x < RiverX)
            return true;
        foreach (var (p, r) in HarborSolids)
        {
            if (Hit(x, y, p.X, p.Y, r + body))
                return false;
        }

        return !Hit(x, y, Castle.X, Castle.Y, 46 + body) && !Hit(x, y, Surf.X, Surf.Y, 32 + body) && !Hit(x, y, Hammock.X, Hammock.Y, 78 + body)
            && !Hit(x, y, Camp.X, Camp.Y, 36 + body) && !Hit(x, y, Camp.X - 62, Camp.Y - 5, 20 + body) && !Hit(x, y, Camp.X + 62, Camp.Y - 5, 20 + body);
    }

    private static bool Any(Vector2[] spots, float x, float y, float r)
    {
        foreach (var p in spots)
        {
            if (Hit(x, y, p.X, p.Y, r))
                return true;
        }

        return false;
    }

    /// <summary>Dentro de una elipse el doble de ancha que de alta (vista un poco desde arriba).</summary>
    private static bool Hit(float x, float y, float cx, float cy, float r)
    {
        var dx = (x - cx) / r;
        var dy = (y - cy) / (r * 0.55f);
        return (dx * dx) + (dy * dy) < 1;
    }

    /// <summary>Queda detrás de un edificio (no se vería algo en el suelo).</summary>
    public static bool Hidden(float x, float y)
        => Buildings.Any(b => x > b.X - b.Half - 18 && x < b.X + b.Half + 18 && y < b.Y + 8 && y > b.Y - b.Height)
            || Props.Any(p => p.Radius > 0 && p.Size > 60 && MathF.Abs(x - p.X) < p.Size * 0.42f && y < p.Y + 4 && y > p.Y - (p.Size * 1.1f));

    /// <summary>Zonas en las que se puede estar con esas obras hechas.</summary>
    public static IEnumerable<string> OpenZones(ICollection<string> works)
    {
        yield return "town";
        if (works.Contains("stairs"))
            yield return "hill";
        if (works.Contains("bridge"))
            yield return "beach";
    }

    /// <summary>Un sitio libre y a la vista, lejos de <paramref name="taken"/>.</summary>
    public static Vector2 RandomSpot(Random r, ICollection<string> works, IReadOnlyList<Vector2> taken, string? zone = null, float apart = 90)
    {
        for (var i = 0; i < 600; i++)
        {
            var z = zone ?? "town";
            var (x0, x1) = z switch { "hill" => (60f, CliffX - 30), "beach" => (RiverX + RiverW + 40, Width - 60), _ => (CliffX + CliffW + 40, RiverX - 40) };
            var x = x0 + ((x1 - x0) * (float)r.NextDouble());
            var y = Top + 12 + ((Bottom - Top - 30) * (float)r.NextDouble());
            if (!Free(x, y, works, 24) || Hidden(x, y) || (i < 400 && taken.Any(p => Vector2.Distance(p, new Vector2(x, y)) < apart)))
                continue;
            return new Vector2(x, y);
        }

        return new Vector2(Plaza.X - 110, Plaza.Y + 40);
    }

    // ---------------- Caminos ----------------

    private const float Cell = 20;
    private const int Cols = (int)(Width / Cell);
    private const int Rows = (int)(Height / Cell);

    private static bool[]? grid;
    private static string gridKey = "?";

    private static bool[] Grid(ICollection<string> works)
    {
        var key = string.Join(",", works.Where(w => w is "stairs" or "bridge" or "benches" or "flowers" or "lamps" || WorkSpots.ContainsKey(w)).OrderBy(w => w, StringComparer.Ordinal));
        if (grid != null && key == gridKey)
            return grid;
        gridKey = key;
        grid = new bool[Cols * Rows];
        for (var j = 0; j < Rows; j++)
        {
            for (var i = 0; i < Cols; i++)
                grid[(j * Cols) + i] = Free((i + 0.5f) * Cell, (j + 0.5f) * Cell, works, 15);
        }

        return grid;
    }

    /// <summary>Se puede ir en línea recta de un punto al otro.</summary>
    public static bool Straight(Vector2 a, Vector2 b, ICollection<string> works)
    {
        var n = (int)(Vector2.Distance(a, b) / 8) + 1;
        for (var i = 1; i <= n; i++)
        {
            var p = Vector2.Lerp(a, b, i / (float)n);
            if (!Free(p.X, p.Y, works, 12))
                return false;
        }

        return true;
    }

    /// <summary>El punto pisable más cercano.</summary>
    public static Vector2 Nearest(Vector2 p, ICollection<string> works)
    {
        if (Free(p.X, p.Y, works))
            return p;
        for (var r = 8f; r < 420; r += 8)
        {
            Vector2? best = null;
            var least = float.MaxValue;
            for (var k = 0; k < 24; k++)
            {
                var (s, c) = MathF.SinCos(k * MathF.Tau / 24);
                var q = p + new Vector2(c * r, s * r);
                if (Free(q.X, q.Y, works) && Vector2.Distance(q, p) < least)
                    (best, least) = (q, Vector2.Distance(q, p));
            }

            if (best != null)
                return best.Value;
        }

        return new Vector2(Plaza.X - 110, Plaza.Y + 40);
    }

    /// <summary>
    /// Camino de un punto a otro rodeando lo que estorbe (sin contar el de salida). Si no se puede llegar, hasta lo más cerca posible.
    /// </summary>
    public static List<Vector2> Path(Vector2 from, Vector2 to, ICollection<string> works)
    {
        from = Nearest(from, works);
        to = Nearest(to, works);
        if (Straight(from, to, works))
            return new List<Vector2> { to };

        var g = Grid(works);
        int At(Vector2 p) => (Math.Clamp((int)(p.Y / Cell), 0, Rows - 1) * Cols) + Math.Clamp((int)(p.X / Cell), 0, Cols - 1);
        Vector2 Mid(int k) => new(((k % Cols) + 0.5f) * Cell, ((k / Cols) + 0.5f) * Cell);
        var (start, goal) = (At(from), At(to));
        var cost = new Dictionary<int, float> { [start] = 0 };
        var back = new Dictionary<int, int>();
        var open = new PriorityQueue<int, float>();
        open.Enqueue(start, 0);
        var done = new HashSet<int>();
        var (near, nearest) = (start, Vector2.Distance(Mid(start), to));
        while (open.TryDequeue(out var k, out _))
        {
            if (!done.Add(k))
                continue;
            var left = Vector2.Distance(Mid(k), to);
            if (left < nearest)
                (near, nearest) = (k, left);
            if (k == goal)
                break;
            var (ci, cj) = (k % Cols, k / Cols);
            for (var dj = -1; dj <= 1; dj++)
            {
                for (var di = -1; di <= 1; di++)
                {
                    var (i, j) = (ci + di, cj + dj);
                    if ((di == 0 && dj == 0) || i < 0 || j < 0 || i >= Cols || j >= Rows)
                        continue;
                    var n = (j * Cols) + i;
                    if ((!g[n] && n != goal) || (di != 0 && dj != 0 && (!g[(cj * Cols) + i] || !g[(j * Cols) + ci])))
                        continue;
                    var c = cost[k] + (di != 0 && dj != 0 ? 1.414f : 1);
                    if (cost.TryGetValue(n, out var old) && old <= c)
                        continue;
                    cost[n] = c;
                    back[n] = k;
                    open.Enqueue(n, c + (Vector2.Distance(Mid(n), to) / Cell));
                }
            }
        }

        var reached = near == goal || done.Contains(goal);
        var points = new List<Vector2>();
        for (var k = reached ? goal : near; k != start; k = back[k])
            points.Add(Mid(k));
        points.Reverse();
        if (reached)
            points.Add(to);

        // Atajar: del camino a cuadros se quedan solo las esquinas que hacen falta.
        var path = new List<Vector2>();
        var at = from;
        for (var i = 0; i < points.Count;)
        {
            var far = i;
            for (var j = Math.Min(points.Count - 1, i + 40); j > i; j--)
            {
                if (Straight(at, points[j], works))
                {
                    far = j;
                    break;
                }
            }

            at = points[far];
            path.Add(at);
            i = far + 1;
        }

        return path;
    }
}
