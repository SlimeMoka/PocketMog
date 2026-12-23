using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Algo de una habitación con lo que se puede hacer algo: (X, Y) es donde se planta el moogle; medio ancho y alto, lo que ocupa.</summary>
public sealed record RoomSpot(string Id, float X, float Y, float Half, float Height, float Base = 250);

/// <summary>Un mueble (o su dueño) que no se atraviesa: de qué X a qué X y hasta dónde llega hacia delante. Detrás no hay paso.</summary>
public readonly record struct RoomSolid(float X0, float X1, float Front);

/// <summary>Una habitación por dentro. Mide <see cref="Width"/> × 400; el suelo empieza en <see cref="Floor"/>.</summary>
public sealed record TownRoom(string Id, float Width, Vector2 Host, RoomSpot[] Spots)
{
    public const float Height = 400;
    public const float Floor = 236;

    /// <summary>Hasta dónde se puede andar.</summary>
    public const float Top = 280;
    public const float Bottom = 386;

    /// <summary>Por dónde se entra: abajo, en el felpudo (o en un lado, en las salas del museo).</summary>
    public Vector2 Entry { get; init; } = new(Width / 2, 372);

    private Vector2[]? guests;

    /// <summary>Donde se ponen las visitas: sin tapar al dueño, la salida ni los muebles que se usan.</summary>
    public Vector2[] Guests => guests ??= FindGuests();

    private Vector2[] FindGuests()
    {
        // El sitio libre más apartado de los demás, tres veces.
        var found = new List<Vector2>();
        while (found.Count < 3)
        {
            var (best, score) = (Nearest(new Vector2(80, 340)), float.MinValue);
            for (var y = 318f; y <= 366; y += 8)
            {
                for (var x = 56f; x <= Width - 56; x += 8)
                {
                    var p = new Vector2(x, y);
                    if (!Free(p))
                        continue;
                    var s = MathF.Min(MathF.Abs(x - (Width / 2)) - 14, MathF.Abs(x - Host.X) - 24);
                    foreach (var o in found)
                        s = MathF.Min(s, MathF.Abs(o.X - x) - 10);
                    foreach (var o in Spots)
                        s = MathF.Min(s, (MathF.Abs(o.X - x) * 0.4f) + 52);
                    s = MathF.Min(s, 92) - (MathF.Abs(y - 334 - (found.Count * 6)) * 0.12f);
                    if (s > score)
                        (best, score) = (p, s);
                }
            }

            found.Add(best);
        }

        return found.ToArray();
    }

    /// <summary>Al salir se vuelve a esta habitación (nulo: a la calle).</summary>
    public string? Back { get; init; }

    /// <summary>Lo que hay en medio, ya con sitio para el cuerpo.</summary>
    public RoomSolid[] Solids { get; init; } = Array.Empty<RoomSolid>();

    public bool Free(Vector2 p)
    {
        // Con un pelo de margen: pegado a la pared también se puede estar.
        const float hair = 0.02f;
        if (p.X < 26 - hair || p.X > Width - 26 + hair || p.Y < Top - hair || p.Y > Bottom + hair)
            return false;
        foreach (var s in Solids)
        {
            if (p.X > s.X0 + hair && p.X < s.X1 - hair && p.Y < s.Front - hair)
                return false;
        }

        return true;
    }

    /// <summary>El sitio pisable más cercano: dentro de la sala y por delante de lo que haya.</summary>
    public Vector2 Nearest(Vector2 p)
    {
        p = new Vector2(Math.Clamp(p.X, 26, Width - 26), Math.Clamp(p.Y, Top, Bottom));
        foreach (var s in Solids)
        {
            if (p.X > s.X0 && p.X < s.X1)
                p.Y = MathF.Max(p.Y, s.Front);
        }

        return p;
    }

    public bool Straight(Vector2 a, Vector2 b)
    {
        var n = (int)(Vector2.Distance(a, b)) + 1;
        for (var i = 0; i <= n; i++)
        {
            if (!Free(Vector2.Lerp(a, b, i / (float)n)))
                return false;
        }

        return true;
    }

    /// <summary>El camino más corto de un punto a otro, doblando las esquinas de los muebles (sin contar el de salida).</summary>
    public List<Vector2> Path(Vector2 from, Vector2 to)
    {
        (from, to) = (Nearest(from), Nearest(to));
        if (Straight(from, to))
            return new List<Vector2> { to };
        var nodes = new List<Vector2> { from, to };
        foreach (var s in Solids)
        {
            foreach (var x in new[] { s.X0 - 1, s.X1 + 1 })
            {
                var p = new Vector2(x, s.Front + 1);
                if (Free(p))
                    nodes.Add(p);
            }
        }

        var far = Enumerable.Repeat(float.MaxValue, nodes.Count).ToArray();
        var back = new int[nodes.Count];
        var done = new bool[nodes.Count];
        far[0] = 0;
        while (true)
        {
            var k = -1;
            for (var i = 0; i < nodes.Count; i++)
            {
                if (!done[i] && far[i] < float.MaxValue && (k < 0 || far[i] < far[k]))
                    k = i;
            }

            if (k is < 0 or 1)
                break;
            done[k] = true;
            for (var i = 1; i < nodes.Count; i++)
            {
                var d = far[k] + Vector2.Distance(nodes[k], nodes[i]);
                if (!done[i] && d < far[i] && Straight(nodes[k], nodes[i]))
                    (far[i], back[i]) = (d, k);
            }
        }

        var path = new List<Vector2>();
        if (far[1] == float.MaxValue)
            return path;
        for (var k = 1; k != 0; k = back[k])
            path.Add(nodes[k]);
        path.Reverse();
        return path;
    }
}

public static class TownRooms
{
    /// <summary>Ancho de cada colección en las salas del museo.</summary>
    public const float SetWidth = 250;

    public static string WingRoom(MuseumWing wing) => "museum_" + wing.ToString().ToLowerInvariant();

    public static MuseumWing? WingOf(string room)
    {
        foreach (var w in Enum.GetValues<MuseumWing>())
        {
            if (room == WingRoom(w))
                return w;
        }

        return null;
    }

    /// <summary>Dónde martillea Mogferro, junto a su yunque.</summary>
    private static readonly Vector2 ForgeHost = new(306, 286);

    private static readonly Dictionary<string, TownRoom> Rooms = Make().ToDictionary(r => r.Id);

    public static TownRoom Get(string id) => Rooms[id];

    public static bool Exists(string id) => Rooms.ContainsKey(id);

    /// <summary>El mostrador: tapa el paso hasta la pared, con el dueño detrás.</summary>
    private static RoomSolid Counter(Vector2 host, float half) => new(host.X - half - 20, host.X + half + 20, host.Y + 33);

    /// <summary>El dueño, cuando no tiene mostrador.</summary>
    private static RoomSolid Person(Vector2 host) => new(host.X - 36, host.X + 36, host.Y + 14);

    private static IEnumerable<TownRoom> Make()
    {
        yield return new TownRoom("kitchen", 660, new Vector2(330, 262), new RoomSpot[] { new("serve", 330, 300, 84, 92), new("shelf", 566, 284, 58, 150) }) { Solids = new[] { Counter(new(330, 262), 88) } };
        yield return new TownRoom("post", 660, new Vector2(330, 262), new RoomSpot[] { new("serve", 330, 300, 90, 92), new("shelf", 100, 284, 74, 160) }) { Solids = new[] { Counter(new(330, 262), 94), new RoomSolid(480, 640, 288) } };
        yield return new TownRoom("theatre", 700, new Vector2(560, 292), new RoomSpot[] { new("serve", 330, 296, 130, 170) }) { Solids = new[] { Person(new(560, 292)) } };
        yield return new TownRoom("hall", 680, new Vector2(340, 262), new RoomSpot[] { new("serve", 340, 300, 84, 92), new("shelf", 590, 284, 66, 150) }) { Solids = new[] { Counter(new(340, 262), 88) } };
        yield return new TownRoom("forge", 910, ForgeHost, new RoomSpot[] { new("serve", 366, 312, 40, 66, 294), new("shelf", 590, 284, 66, 150), new("stock", 786, 290, 100, 190, 262) })
        {
            // Mogferro, el yunque y el barril de templar.
            Solids = new[] { Person(ForgeHost), new RoomSolid(312, 420, 308), new RoomSolid(438, 502, 288) },
        };
        yield return new TownRoom("museum", 760, new Vector2(380, 264), new RoomSpot[]
        {
            new("serve", 380, 302, 72, 92),
            new("wing_fish", 88, 278, 42, 120), new("wing_bugs", 206, 278, 42, 120), new("wing_treasures", 554, 278, 42, 120), new("wing_crops", 672, 278, 42, 120),
        }) { Solids = new[] { Counter(new(380, 264), 76) } };

        // El puesto del bazar, en plena calle: cada clase de género, en su sitio (en el orden de los apartados de la tienda).
        yield return new TownRoom("bazaar", 940, new Vector2(470, 242), new RoomSpot[]
        {
            new("home", 100, 290, 66, 150, 262), new("garden", 252, 290, 62, 140, 262), new("food", 402, 308, 34, 60, 290), new("toys", 538, 308, 34, 60, 290),
            new("adventure", 682, 290, 56, 140, 262), new("tackle", 784, 290, 42, 130, 262), new("paissa", 874, 290, 40, 100, 262),
        }) { Solids = new[] { Counter(new(470, 262), 100) } };

        // El club de dentro del Gran Árbol: Avellana en su tocón, los tesoros en las baldas y la escala que sube a la copa.
        yield return new TownRoom("treehouse", 760, new Vector2(380, 262), new RoomSpot[]
        {
            new("squirrel", 380, 298, 44, 104, 288), new("shelf", 153, 286, 112, 190, 240), new("shelf2", 538, 286, 78, 190, 240), new("climb", 686, 292, 44, 230, 256),
        }) { Solids = new[] { new RoomSolid(318, 442, 296) } };

        // El puerto: la cabaña de Barbamog y la caracola de Nacarina.
        yield return new TownRoom("cabin", 720, new Vector2(470, 300), new RoomSpot[] { new("gear", 112, 290, 84, 180, 240), new("banner", 340, 288, 104, OnWall), new("bunk", 616, 292, 82, 130, 262) }) { Solids = new[] { Person(new(470, 300)) } };
        yield return new TownRoom("conch", 660, new Vector2(330, 262), new RoomSpot[] { new("serve", 330, 300, 84, 92), new("bed", 112, 288, 82, 110, 258), new("jars", 560, 286, 66, 170, 246) }) { Solids = new[] { Counter(new(330, 262), 84) } };

        foreach (var wing in Enum.GetValues<MuseumWing>())
        {
            var sets = MuseumCatalog.InWing(wing).ToArray();
            yield return new TownRoom(WingRoom(wing), (sets.Length * SetWidth) + 150, new Vector2(-400, 0), sets.Select((s, i) => new RoomSpot("set:" + s.Id, SetX(i), 292, 108, 222)).ToArray())
            {
                Entry = new Vector2(62, 330),
                Back = "museum",
            };
        }

        foreach (var nb in OrderCatalog.Neighbors)
            yield return new TownRoom("house_" + nb.Id, 620, new Vector2(HostX(nb.Id), 300), HouseSpots(nb.Id)) { Solids = new[] { Person(new(HostX(nb.Id), 300)) } };
    }

    public static float SetX(int index) => 140 + ((index + 0.5f) * SetWidth);

    private static float HostX(string id) => id switch { "moppo" or "relikupo" => 412, _ => 212 };

    /// <summary>Alto de lo que cuelga de la pared, contado desde el suelo.</summary>
    public const float OnWall = 210;

    /// <summary>Los tres objetos de cada casa; los que cuelgan de la pared se pueden pulsar allí arriba.</summary>
    private static RoomSpot[] HouseSpots(string id)
    {
        var wall = id switch { "pukla" => "13", "mogtaro" or "pomkin" => "1", "moppo" => "2", "kupalo" or "momimo" => "3", _ => string.Empty };
        float High(char n) => wall.Contains(n) ? OnWall : 130;
        return new RoomSpot[] { new("obj1", 108, 288, 66, High('1')), new("obj2", 312, 288, 62, High('2')), new("obj3", 512, 288, 66, High('3')) };
    }
}
