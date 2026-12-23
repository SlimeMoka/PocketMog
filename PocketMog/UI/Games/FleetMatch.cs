using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.UI.Games;

internal enum FleetPower
{
    Cannon,

    /// <summary>Catalejo: enseña lo que hay en un cuadro de 3 por 3.</summary>
    Scope,

    /// <summary>Salva: dispara en cruz a cinco casillas.</summary>
    Salvo,

    /// <summary>Escudo: el próximo disparo que acierte rebota.</summary>
    Shield,

    /// <summary>Viento a favor: un dirigible entero se va a otro sitio.</summary>
    Breeze,
}

/// <summary>Una jugada: qué se usa y en qué casilla (la del centro).</summary>
internal readonly record struct FleetMove(FleetPower Power, int Cell);

/// <summary>Lo que se sabe de una casilla del cielo del rival.</summary>
internal enum FleetMark
{
    Fog,
    Miss,

    /// <summary>Vacía, vista con el catalejo o porque está pegada a uno hundido.</summary>
    Clear,

    /// <summary>Hay un dirigible, sin tocar todavía.</summary>
    Seen,
    Hit,
    Sunk,
}

internal enum FleetNews
{
    Miss,
    Hit,
    Sunk,
    Blocked,
    Seen,
    Clear,
    Moved,
    Shielded,
}

internal readonly record struct FleetEvent(FleetNews Kind, int Cell);

internal sealed class Airship
{
    public int X;
    public int Y;
    public int Length;

    /// <summary>De arriba abajo en vez de a lo ancho.</summary>
    public bool Down;

    /// <summary>Un bit por cada parte tocada.</summary>
    public int Hits;

    public bool Sunk => Hits == (1 << Length) - 1;

    public IEnumerable<int> Cells() => Enumerable.Range(0, Length).Select(i => Down ? ((Y + i) * FleetMatch.Size) + X : (Y * FleetMatch.Size) + X + i);
}

internal sealed class FleetSide
{
    public List<Airship> Ships { get; } = new();

    /// <summary>Lo que el otro sabe de este cielo.</summary>
    public FleetMark[] Marks { get; } = new FleetMark[FleetMatch.Size * FleetMatch.Size];

    public int Sparks { get; set; } = 2;

    public bool Shield { get; set; }

    public int Sunk => Ships.Count(s => s.Sunk);
}

/// <summary>
/// La flota en la niebla: dos cielos de ocho por ocho con cuatro dirigibles que no pueden tocarse y tres islas donde no cabe nada. Acertar
/// deja repetir y da chispas, que pagan los poderes. Solo reglas, sin dibujo.
/// </summary>
internal sealed class FleetMatch
{
    public const int Size = 8, MostSparks = 8;

    public static readonly int[] Fleet = { 4, 3, 3, 2 };

    private static readonly int[] Prices = { 0, 3, 4, 3, 3 };

    private readonly Random rng;

    public FleetMatch(int seed)
    {
        rng = new Random(seed);
        while (Islands.Count < 3)
        {
            var c = rng.Next(Size * Size);
            if (Islands.All(i => Math.Abs((i % Size) - (c % Size)) > 1 || Math.Abs((i / Size) - (c / Size)) > 1))
                Islands.Add(c);
        }

        Turn = rng.Next(2);
        Shuffle(0);
        Shuffle(1);
    }

    /// <summary>Las islas están en el mismo sitio en los dos cielos.</summary>
    public HashSet<int> Islands { get; } = new();

    public FleetSide[] Sides { get; } = { new(), new() };

    public int Turn { get; private set; }

    public bool Over => Sides.Any(s => s.Sunk == Fleet.Length);

    public static int Price(FleetPower p) => Prices[(int)p];

    public void Shuffle(int side)
    {
        var s = Sides[side];
        for (var again = true; again;)
        {
            again = false;
            s.Ships.Clear();
            foreach (var n in Fleet)
            {
                var spots = Spots(side, n, null).ToList();
                if (spots.Count == 0)
                {
                    again = true;
                    break;
                }

                var (x, y, down) = spots[rng.Next(spots.Count)];
                s.Ships.Add(new Airship { X = x, Y = y, Down = down, Length = n });
            }
        }
    }

    private IEnumerable<(int X, int Y, bool Down)> Spots(int side, int length, Airship? skip)
    {
        for (var c = 0; c < Size * Size; c++)
        {
            for (var d = 0; d < 2; d++)
            {
                if (Fits(side, c % Size, c / Size, length, d == 1, skip))
                    yield return (c % Size, c / Size, d == 1);
            }
        }
    }

    /// <summary>Cabe si no se sale, no pisa una isla y no toca a otro dirigible, ni en diagonal.</summary>
    public bool Fits(int side, int x, int y, int length, bool down, Airship? skip)
    {
        if (x < 0 || y < 0 || (down ? x >= Size || y + length > Size : y >= Size || x + length > Size))
            return false;
        var (x1, y1) = down ? (x, y + length - 1) : (x + length - 1, y);
        for (var i = 0; i < length; i++)
        {
            if (Islands.Contains(((down ? y + i : y) * Size) + (down ? x : x + i)))
                return false;
        }

        return Sides[side].Ships.All(o =>
        {
            if (o == skip)
                return true;
            var (ox, oy) = o.Down ? (o.X, o.Y + o.Length - 1) : (o.X + o.Length - 1, o.Y);
            return o.X > x1 + 1 || ox < x - 1 || o.Y > y1 + 1 || oy < y - 1;
        });
    }

    public static IEnumerable<int> Around(int cell, bool cross)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var (x, y) = ((cell % Size) + dx, (cell / Size) + dy);
                if ((!cross || dx == 0 || dy == 0) && x is >= 0 and < Size && y is >= 0 and < Size)
                    yield return (y * Size) + x;
            }
        }
    }

    /// <summary>Casillas a las que llega un poder.</summary>
    public IEnumerable<int> Area(FleetPower p, int cell) => (p switch
    {
        FleetPower.Scope => Around(cell, false),
        FleetPower.Salvo => Around(cell, true),
        _ => new[] { cell },
    }).Where(c => !Islands.Contains(c));

    public static bool Open(FleetMark m) => m is FleetMark.Fog or FleetMark.Seen;

    public Airship? ShipAt(int side, int cell) => Sides[side].Ships.FirstOrDefault(s => s.Cells().Contains(cell));

    public bool Can(FleetMove m)
    {
        var me = Sides[Turn];
        if (me.Sparks < Price(m.Power) || m.Cell is < 0 or >= Size * Size)
            return false;
        var marks = Sides[1 - Turn].Marks;
        return m.Power switch
        {
            FleetPower.Cannon => !Islands.Contains(m.Cell) && Open(marks[m.Cell]),
            FleetPower.Scope => Area(m.Power, m.Cell).Any(c => marks[c] == FleetMark.Fog),
            FleetPower.Salvo => Area(m.Power, m.Cell).Any(c => Open(marks[c])),
            FleetPower.Shield => !me.Shield,
            _ => ShipAt(Turn, m.Cell) is { Hits: 0 } ship && Calm(ship).Any(),
        };
    }

    /// <summary>Sitios con niebla adonde puede irse un dirigible.</summary>
    private IEnumerable<(int X, int Y, bool Down)> Calm(Airship ship) => Spots(Turn, ship.Length, ship)
        .Where(s => (s.X != ship.X || s.Y != ship.Y || s.Down != ship.Down) && new Airship { X = s.X, Y = s.Y, Down = s.Down, Length = ship.Length }.Cells().All(c => Sides[Turn].Marks[c] == FleetMark.Fog));

    /// <summary>Hace la jugada y dice qué ha pasado. Si no se repite, el turno pasa y el otro gana una chispa.</summary>
    public List<FleetEvent> Play(FleetMove m)
    {
        var news = new List<FleetEvent>();
        var me = Sides[Turn];
        var him = Sides[1 - Turn];
        me.Sparks -= Price(m.Power);
        var again = true;
        switch (m.Power)
        {
            case FleetPower.Cannon:
                again = Shoot(him, m.Cell, news);
                if (again)
                    me.Sparks = Math.Min(MostSparks, me.Sparks + 1);
                break;
            case FleetPower.Salvo:
                foreach (var c in Area(m.Power, m.Cell).Where(c => Open(him.Marks[c])).ToList())
                {
                    // Uno de los disparos puede hundirlo y despejar los de al lado.
                    if (Open(him.Marks[c]))
                        Shoot(him, c, news);
                }

                again = false;
                break;
            case FleetPower.Scope:
                foreach (var c in Area(m.Power, m.Cell).Where(c => him.Marks[c] == FleetMark.Fog).ToList())
                {
                    var ship = ShipAt(1 - Turn, c) != null;
                    him.Marks[c] = ship ? FleetMark.Seen : FleetMark.Clear;
                    news.Add(new FleetEvent(ship ? FleetNews.Seen : FleetNews.Clear, c));
                }

                break;
            case FleetPower.Shield:
                me.Shield = true;
                news.Add(new FleetEvent(FleetNews.Shielded, m.Cell));
                break;
            default:
                var moved = ShipAt(Turn, m.Cell)!;
                var spots = Calm(moved).ToList();
                foreach (var c in moved.Cells())
                    me.Marks[c] = FleetMark.Fog;
                (moved.X, moved.Y, moved.Down) = spots[rng.Next(spots.Count)];
                news.Add(new FleetEvent(FleetNews.Moved, moved.Cells().First()));
                break;
        }

        if (again || Over)
            return news;
        Turn = 1 - Turn;
        Sides[Turn].Sparks = Math.Min(MostSparks, Sides[Turn].Sparks + 1);
        return news;
    }

    /// <summary>Un disparo. Devuelve si ha dado.</summary>
    private static bool Shoot(FleetSide him, int cell, List<FleetEvent> news)
    {
        var ship = him.Ships.FirstOrDefault(s => s.Cells().Contains(cell));
        if (ship == null)
        {
            him.Marks[cell] = FleetMark.Miss;
            news.Add(new FleetEvent(FleetNews.Miss, cell));
            return false;
        }

        if (him.Shield)
        {
            // Rebota, pero ahora ya se sabe que ahí hay algo.
            him.Shield = false;
            him.Marks[cell] = FleetMark.Seen;
            news.Add(new FleetEvent(FleetNews.Blocked, cell));
            return false;
        }

        ship.Hits |= 1 << ship.Cells().ToList().IndexOf(cell);
        him.Marks[cell] = FleetMark.Hit;
        if (!ship.Sunk)
        {
            news.Add(new FleetEvent(FleetNews.Hit, cell));
            return true;
        }

        news.Add(new FleetEvent(FleetNews.Sunk, cell));
        foreach (var c in ship.Cells())
        {
            him.Marks[c] = FleetMark.Sunk;
            foreach (var n in Around(c, false))
            {
                if (him.Marks[n] == FleetMark.Fog)
                    him.Marks[n] = FleetMark.Clear;
            }
        }

        return true;
    }
}

/// <summary>El bot de la flota: solo mira lo que se ve en tu cielo y calcula dónde pueden caber los que quedan.</summary>
internal static class FleetBrain
{
    public static FleetMove Think(FleetMatch m, GameDifficulty level, Random rng)
    {
        var side = m.Turn;
        var me = m.Sides[side];
        var marks = m.Sides[1 - side].Marks;
        var heat = Heat(m, 1 - side);
        var hunting = marks.Any(k => k is FleetMark.Hit or FleetMark.Seen);
        bool Roll(double p) => rng.NextDouble() < p;
        T By<T>(T easy, T normal, T hard) => level switch { GameDifficulty.Easy => easy, GameDifficulty.Hard => hard, _ => normal };

        // Poderes, según lo listo que sea.
        if (Roll(By(0.12, 0.3, 0.55)))
        {
            var cells = Enumerable.Range(0, marks.Length).ToList();
            int Best(FleetPower p) => cells.OrderByDescending(c => m.Area(p, c).Sum(a => FleetMatch.Open(marks[a]) ? heat[a] : 0)).First();
            var options = new List<FleetMove>();
            if (!hunting)
                options.Add(new FleetMove(FleetPower.Scope, Best(FleetPower.Scope)));
            if (hunting || me.Sparks >= 6)
                options.Add(new FleetMove(FleetPower.Salvo, Best(FleetPower.Salvo)));
            if (me.Ships.Any(s => s.Hits != 0 && !s.Sunk) || me.Sparks >= 7)
                options.Add(new FleetMove(FleetPower.Shield, 0));
            if (me.Ships.FirstOrDefault(s => s.Hits == 0 && s.Cells().Any(c => me.Marks[c] == FleetMark.Seen)) is { } found)
                options.Add(new FleetMove(FleetPower.Breeze, found.Cells().First()));
            options.RemoveAll(o => !m.Can(o));
            if (options.Count > 0)
                return options[rng.Next(options.Count)];
        }

        var open = Enumerable.Range(0, marks.Length).Where(c => m.Can(new FleetMove(FleetPower.Cannon, c))).ToList();
        if (open.FirstOrDefault(c => marks[c] == FleetMark.Seen, -1) is >= 0 and var seen && Roll(By(0.7, 1, 1)))
            return new FleetMove(FleetPower.Cannon, seen);
        if (Roll(By(hunting ? 0.4 : 0.8, hunting ? 0.1 : 0.35, 0)))
            return new FleetMove(FleetPower.Cannon, open[rng.Next(open.Count)]);
        var top = open.Max(c => heat[c]);
        var good = open.Where(c => heat[c] >= top * By(0.55f, 0.8f, 0.97f)).ToList();
        return new FleetMove(FleetPower.Cannon, good[rng.Next(good.Count)]);
    }

    /// <summary>Cuántas maneras hay de que un dirigible pase por cada casilla, con lo que se sabe.</summary>
    private static float[] Heat(FleetMatch m, int side)
    {
        var marks = m.Sides[side].Marks;
        var heat = new float[marks.Length];
        const int n = FleetMatch.Size;
        foreach (var ship in m.Sides[side].Ships.Where(s => !s.Sunk))
        {
            for (var c = 0; c < marks.Length; c++)
            {
                for (var d = 0; d < 2; d++)
                {
                    if (d == 0 ? (c % n) + ship.Length > n : (c / n) + ship.Length > n)
                        continue;
                    var known = 0;
                    var ok = true;
                    for (var i = 0; i < ship.Length && ok; i++)
                    {
                        var at = c + (i * (d == 0 ? 1 : n));
                        ok = !m.Islands.Contains(at) && marks[at] is FleetMark.Fog or FleetMark.Hit or FleetMark.Seen;
                        if (marks[at] is FleetMark.Hit or FleetMark.Seen)
                            known++;
                    }

                    if (!ok)
                        continue;
                    var w = known == 0 ? 1 : 30f * known * known;
                    for (var i = 0; i < ship.Length; i++)
                        heat[c + (i * (d == 0 ? 1 : n))] += w;
                }
            }
        }

        return heat;
    }
}
