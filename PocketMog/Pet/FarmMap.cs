using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>Un sitio de la granja en el que se hace algo. (X, Y): el centro de su base.</summary>
public sealed record FarmPlace(string Id, float X, float Y, float Half, float Height)
{
    public Vector2 Stand => new(X, Y + 38);
}

/// <summary>Plano de la granja: edificios arriba, el prado de los animales en medio y el campo grande abajo.</summary>
public static class FarmMap
{
    public const float Width = 1700;
    public const float Height = 1130;
    public const float Top = 282;
    public const float Bottom = 1086;

    /// <summary>El campo: esquina de arriba a la izquierda y tamaño de cada casilla.</summary>
    public const float FieldX = 234;
    public const float FieldY = 650;
    public const float TileW = 88;
    public const float TileH = 64;

    /// <summary>El prado, con valla por abajo y por la derecha.</summary>
    public const float MeadowLeft = 170;
    public const float MeadowRight = 985;
    public const float MeadowTop = 372;
    public const float MeadowBottom = 606;

    public static readonly Vector2 Pond = new(318, 486);
    public const float PondRx = 96;
    public const float PondRy = 36;

    /// <summary>Donde se aparca el tractor.</summary>
    public static readonly Vector2 Parking = new(1090, 348);
    public static readonly Vector2 Entry = new(130, 352);
    public static readonly Vector2 Trough = new(812, 424);
    public static readonly Vector2 Scarecrow = new(1540, 742);

    public static readonly FarmPlace[] Places =
    {
        new("gate", 84, 318, 46, 96),
        new("mill", 304, 250, 62, 190),
        new("barn", 604, 250, 122, 190),
        new("silo", 768, 250, 36, 176),
        new("garage", 1060, 250, 104, 150),
        new("market", 1360, 262, 84, 118),
    };

    public static readonly TownProp[] Props =
    {
        new("oak", 176, 262, 140, 0), new("fir", 432, 238, 130, 0), new("fir", 884, 234, 146, 0), new("oak", 1218, 240, 138, 0), new("sakura", 1500, 246, 136, 0), new("fir", 1600, 236, 156, 0),
        new("bush", 930, 262, 20, 0), new("bush", 1476, 306, 20, 0), new("rock", 1640, 340, 26, 0),
        new("sakura", 96, 520, 118, 0), new("bush", 26, 650, 22, 0), new("oak", 110, 790, 132, 0), new("rock", 160, 900, 24, 0), new("fir", 80, 1010, 136, 0),
        new("oak", 1622, 560, 128, 0), new("bush", 1580, 612, 20, 0), new("toadstool", 1652, 620, 30, 0), new("fir", 1640, 900, 140, 0), new("bush", 1600, 1040, 24, 0), new("sakura", 1530, 1092, 112, 0),
        new("hay", 1236, 420, 1, 0), new("hay", 1286, 432, 1, 0), new("hay", 1260, 402, 0.9f, 0), new("hay", 1590, 800, 1, 0),
        new("bush", 700, 396, 18, 0), new("rock", 214, 548, 18, 0),
    };

    /// <summary>Árboles que se pueden sacudir: su número en <see cref="Props"/>.</summary>
    public static readonly int[] Trees = Enumerable.Range(0, Props.Length).Where(i => Props[i].Kind is "oak" or "sakura").ToArray();

    /// <summary>Rincones donde puede salir algo que recoger; los dos primeros, a la orilla del estanque.</summary>
    public static readonly Vector2[] ForageSpots =
    {
        new(236, 536), new(404, 538),
        new(76, 442), new(64, 700), new(150, 846), new(130, 950), new(214, 1062), new(560, 624), new(1040, 470), new(1150, 540),
        new(1010, 592), new(1330, 380), new(1440, 330), new(1560, 420), new(1656, 480), new(1510, 620), new(1636, 760), new(1580, 960), new(1420, 1062), new(700, 340),
    };

    /// <summary>La caseta del perrito, el tablón de encargos y juegos, y la campana de la comida.</summary>
    public static readonly Vector2 Kennel = new(472, 268);
    public static readonly Vector2 Board = new(836, 264);
    public static readonly Vector2 Bell = new(914, 418);

    /// <summary>Por dónde entran y salen los animales del granero.</summary>
    public static readonly Vector2 BarnDoor = new(604, 262);

    public static FarmPlace? Place(string id) => Places.FirstOrDefault(p => p.Id == id);

    public static float FieldRight => FieldX + (FarmCatalog.Columns * TileW);

    /// <summary>Casilla que hay en ese punto (puede caer fuera del campo).</summary>
    public static (int Col, int Row) TileAt(Vector2 p) => ((int)MathF.Floor((p.X - FieldX) / TileW), (int)MathF.Floor((p.Y - FieldY) / TileH));

    public static Vector2 Center(int col, int row) => new(FieldX + ((col + 0.5f) * TileW), FieldY + ((row + 0.5f) * TileH));

    private static bool InPond(float x, float y, float body)
    {
        var (dx, dy) = ((x - Pond.X) / (PondRx + body), (y - Pond.Y) / (PondRy + (body * 0.5f)));
        return (dx * dx) + (dy * dy) < 1;
    }

    /// <summary>Lo que corta el paso al tractor donde el camino llega al prado: dos barreras unidas a la valla, cada una con un hueco para ir a pie.</summary>
    public static readonly (Vector2 A, Vector2 B)[] Barriers =
    {
        (new(942, 316), new(MeadowRight, 376)),
        (new(98, MeadowBottom), new(MeadowLeft, MeadowBottom)),
    };

    /// <summary>La señal de cada barrera y hacia dónde queda su hueco.</summary>
    public static readonly (Vector2 At, Vector2 Way)[] Signs =
    {
        (new(1012, 392), new(-1, -0.8f)),
        (new(136, MeadowBottom + 4), new(-1, 0)),
    };

    private static bool Barred(Vector2 p)
    {
        foreach (var (a, b) in Barriers)
        {
            var d = b - a;
            var k = Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0, 1);
            if (Vector2.DistanceSquared(p, a + (d * k)) < 64)
                return true;
        }

        return false;
    }

    /// <summary>¿Se puede pisar ahí?</summary>
    public static bool Free(Vector2 p) => Open(p) && !Barred(p);

    /// <summary>Lo mismo para los animales y el perro, que se cuelan por debajo de las barreras.</summary>
    public static bool Open(Vector2 p) => p.X > 40 && p.X < Width - 40 && p.Y > Top && p.Y < Bottom && !InPond(p.X, p.Y, 8);

    /// <summary>Por dónde pasa el tractor: ni por el prado ni por la arboleda.</summary>
    public static bool FreeForTractor(Vector2 p) => p.X > 118 && p.X < Width - 118 && p.Y > 318 && p.Y < Bottom - 8 && (p.X > MeadowRight + 78 || p.Y > MeadowBottom + 22);

    /// <summary>¿Está al otro lado de una barrera, donde el tractor no llega?</summary>
    public static bool BehindBarrier(Vector2 p) => p.X < MeadowRight + 78 && p.Y < MeadowBottom + 22 && p.Y > Top - 40;

    /// <summary>¿Cabe un animal ahí?</summary>
    public static bool Pasture(Vector2 p) => p.X > MeadowLeft + 30 && p.X < MeadowRight - 44 && p.Y > MeadowTop && p.Y < MeadowBottom - 20 && !InPond(p.X, p.Y, 26)
        && (MathF.Abs(p.X - Trough.X) > 74 || MathF.Abs(p.Y - Trough.Y) > 16);

    /// <summary>El punto libre más cercano.</summary>
    public static Vector2 Nearest(Vector2 p, Func<Vector2, bool> free)
    {
        if (free(p))
            return p;
        for (var r = 12f; r < 1800; r += 14)
        {
            for (var i = 0; i < 20; i++)
            {
                var (s, c) = MathF.SinCos(i * MathF.Tau / 20);
                var q = p + new Vector2(c * r, s * r);
                if (free(q))
                    return q;
            }
        }

        return Entry;
    }
}
