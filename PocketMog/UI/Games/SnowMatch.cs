using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.UI.Games;

internal enum SnowAmmo
{
    Ball,
    Big,
    Triple,
    Icicle,

    /// <summary>Chocolate caliente: recupera vida en vez de lanzar.</summary>
    Cocoa,

    /// <summary>Levanta el muro otra vez en vez de lanzar.</summary>
    Wall,
}

/// <summary>Una jugada: desde dónde, qué y con qué ángulo (en grados) y fuerza (0 a 1). Con esto y las mismas reglas, el tiro sale igual en los dos lados.</summary>
internal readonly record struct SnowMove(SnowAmmo Ammo, float X, float Angle, float Power);

internal enum SnowHit
{
    None,

    /// <summary>Se ha ido fuera del campo.</summary>
    Gone,
    Snow,
    Wall,
    Body,
    Head,
    Gift,
}

internal enum SnowNews
{
    Hurt,
    Face,
    Break,
    Crater,
    Gift,
    Heal,
    Build,
}

/// <summary>Algo que ha pasado al caer una bola, para que el dibujo lo cuente.</summary>
internal readonly record struct SnowEvent(SnowNews Kind, int Side, int Amount, Vector2 At);

internal struct Snowball
{
    public Vector2 Pos;
    public Vector2 Vel;
    public SnowAmmo Kind;
    public int Owner;
    public bool Pierced;
}

internal sealed class SnowSide
{
    public float X;
    public float WallX;
    public int Hp = 100;
    public float Walked;
    public int Faces;

    /// <summary>Bloques de nieve de cada una de las dos columnas del muro.</summary>
    public int[] Wall = { 4, 3 };

    /// <summary>Lo que le queda de cada cosa; las bolas normales no se acaban.</summary>
    public int[] Ammo = { 99, 2, 2, 1, 1, 1 };
}

/// <summary>
/// La batalla de nieve: terreno que se hunde, muros de bloques, viento y dos moogles. Solo reglas. El campo mide siempre lo mismo y el tiempo
/// avanza a pasos fijos, para que la misma jugada dé siempre el mismo resultado.
/// </summary>
internal sealed class SnowMatch
{
    public const float Wide = 480, Step = 5, Tick = 1 / 120f, Gravity = 250, BlockW = 13, BlockH = 12, Walk = 40;
    public const int Calm = 16, Storm = 6;

    private readonly Random rng;
    private readonly float windy;

    public SnowMatch(int seed, float windy)
    {
        rng = new Random(seed);
        this.windy = windy;
        var hill = 22 + ((float)rng.NextDouble() * 74);
        var (a, b, c) = ((float)rng.NextDouble() * 6, (float)rng.NextDouble() * 6, ((float)rng.NextDouble() - 0.5f) * 50);
        for (var i = 0; i < Land.Length; i++)
        {
            var x = i * Step;
            var mid = (x - (Wide / 2) - c) / 74;
            var y = 262 - (hill * MathF.Exp(-mid * mid)) + (MathF.Sin((x * 0.021f) + a) * 8) + (MathF.Sin((x * 0.05f) + b) * 3);
            Land[i] = Math.Clamp(y, 150, 280);
        }

        Sides[0].X = 62 + ((float)rng.NextDouble() * 26);
        Sides[1].X = Wide - 62 - ((float)rng.NextDouble() * 26);
        for (var s = 0; s < 2; s++)
        {
            Sides[s].WallX = Sides[s].X + (Dir(s) * 40);
            Flat(Sides[s].X, 26);
            Flat(Sides[s].WallX, 18);
        }

        Turn = rng.Next(2);
        Blow();
    }

    /// <summary>Altura de la nieve (hacia abajo crece) cada cinco unidades.</summary>
    public float[] Land { get; } = new float[(int)(Wide / Step) + 1];

    public SnowSide[] Sides { get; } = { new(), new() };

    public int Turn { get; private set; }

    public int Turns { get; private set; }

    /// <summary>De -1 (sopla hacia la izquierda) a 1.</summary>
    public float Wind { get; private set; }

    /// <summary>Un regalo colgado de un globo: si le das, es tuyo.</summary>
    public Vector2? Gift { get; private set; }

    public bool Blizzard => Turns >= Calm;

    public bool Over => Sides[0].Hp <= 0 || Sides[1].Hp <= 0;

    public static int Dir(int side) => side == 0 ? 1 : -1;

    public float Ground(float x)
    {
        var f = Math.Clamp(x / Step, 0, Land.Length - 1.001f);
        var i = (int)f;
        return Land[i] + ((Land[i + 1] - Land[i]) * (f - i));
    }

    /// <summary>Suelo más llano alrededor de un punto, para que nadie empiece torcido.</summary>
    private void Flat(float x, float r)
    {
        var y = Ground(x);
        for (var i = 0; i < Land.Length; i++)
        {
            var d = MathF.Abs((i * Step) - x) / r;
            if (d < 1.6f)
                Land[i] += (y - Land[i]) * Math.Clamp(1.6f - d, 0, 1);
        }
    }

    private void Blow() => Wind = MathF.Round((((float)rng.NextDouble() * 2) - 1) * windy, 1);

    public bool Can(SnowAmmo a) => Sides[Turn].Ammo[(int)a] > 0;

    /// <summary>Anda un poco. Devuelve lo que ha podido moverse.</summary>
    public float Move(float dx)
    {
        var s = Sides[Turn];
        dx = Math.Clamp(dx, -(Walk - s.Walked), Walk - s.Walked);
        var (lo, hi) = Turn == 0 ? (18f, 168f) : (Wide - 168, Wide - 18);

        // El muro propio no se atraviesa.
        if (s.Wall.Sum() > 0)
            (lo, hi) = Turn == 0 ? (lo, Math.Min(hi, s.WallX - 21)) : (Math.Max(lo, s.WallX + 21), hi);
        var to = Math.Clamp(s.X + dx, Math.Min(lo, s.X), Math.Max(hi, s.X));
        var went = to - s.X;
        s.X = to;
        s.Walked += MathF.Abs(went);
        return went;
    }

    public Vector2 HandOf(int side) => new(Sides[side].X + (Dir(side) * 13), Ground(Sides[side].X) - 50);

    /// <summary>Las bolas que salen con esa jugada (tres, si son triples).</summary>
    public List<Snowball> Throw(SnowMove m)
    {
        var list = new List<Snowball>();
        var n = m.Ammo == SnowAmmo.Triple ? 3 : 1;
        for (var i = 0; i < n; i++)
        {
            var angle = (m.Angle + ((i - ((n - 1) / 2f)) * 6)) * MathF.PI / 180;
            var speed = 130 + (290 * Math.Clamp(m.Power, 0, 1));
            if (m.Ammo == SnowAmmo.Icicle)
                speed *= 1.12f;
            list.Add(new Snowball
            {
                Pos = HandOf(Turn),
                Vel = new Vector2(MathF.Cos(angle) * Dir(Turn), -MathF.Sin(angle)) * speed,
                Kind = m.Ammo,
                Owner = Turn,
            });
        }

        return list;
    }

    /// <summary>Un pasito de una bola. No cambia nada del campo.</summary>
    public SnowHit Fly(ref Snowball b)
    {
        var push = b.Kind switch { SnowAmmo.Big => 34, SnowAmmo.Icicle => 24, _ => 86 };
        b.Vel += new Vector2(Wind * push, b.Kind == SnowAmmo.Icicle ? Gravity * 0.8f : Gravity) * Tick;
        b.Pos += b.Vel * Tick;
        var p = b.Pos;
        if (p.X < -90 || p.X > Wide + 90 || p.Y > 330)
            return SnowHit.Gone;
        if (Gift is { } g && Vector2.DistanceSquared(p, g) < 17 * 17)
            return SnowHit.Gift;
        var foe = 1 - b.Owner;
        var s = Sides[foe];
        var y = Ground(s.X);
        var r = b.Kind == SnowAmmo.Big ? 5 : 2;
        if (Vector2.Distance(p, new Vector2(s.X, y - 45)) < 14 + r)
            return SnowHit.Head;
        if (Vector2.Distance(p, new Vector2(s.X, y - 19)) < 15 + r)
            return SnowHit.Body;
        if (!b.Pierced && ColumnAt(foe, p) >= 0)
            return SnowHit.Wall;
        return p.X is >= 0 and <= Wide && p.Y >= Ground(p.X) ? SnowHit.Snow : SnowHit.None;
    }

    public Vector2 Column(int side, int i)
    {
        var x = Sides[side].WallX + (Dir(side) * (i - 0.5f) * -(BlockW + 0.6f));
        return new Vector2(x, Ground(Sides[side].WallX) + 2);
    }

    private int ColumnAt(int side, Vector2 p)
    {
        for (var i = 0; i < 2; i++)
        {
            var c = Column(side, i);
            if (Sides[side].Wall[i] > 0 && MathF.Abs(p.X - c.X) < (BlockW / 2) + 2 && p.Y < c.Y && p.Y > c.Y - (Sides[side].Wall[i] * BlockH) - 2)
                return i;
        }

        return -1;
    }

    /// <summary>Lo que hace una bola al llegar. Devuelve si sigue volando (el carámbano atraviesa el muro).</summary>
    public bool Strike(ref Snowball b, SnowHit hit, List<SnowEvent> news)
    {
        var foe = 1 - b.Owner;
        var s = Sides[foe];
        if (hit == SnowHit.Gone)
            return false;
        if (hit == SnowHit.Gift)
        {
            // Lo de dentro es para quien lo tira; la bola sigue su camino.
            var what = 1 + rng.Next(5);
            Sides[b.Owner].Ammo[what]++;
            news.Add(new SnowEvent(SnowNews.Gift, b.Owner, what, Gift!.Value));
            Gift = null;
            return true;
        }

        var (body, head, splash, radius, crater, blocks) = b.Kind switch
        {
            SnowAmmo.Big => (32, 40, 18, 46f, 24f, 3),
            SnowAmmo.Triple => (13, 17, 5, 20f, 10f, 1),
            SnowAmmo.Icicle => (28, 38, 0, 0f, 8f, 1),
            _ => (24, 32, 9, 27f, 14f, 1),
        };
        if (hit == SnowHit.Wall)
        {
            var i = ColumnAt(foe, b.Pos);
            var left = blocks;
            for (var k = 0; k < 2 && left > 0; k++)
            {
                var col = k == 0 ? i : 1 - i;
                var gone = Math.Min(left, s.Wall[col]);
                s.Wall[col] -= gone;
                left -= gone;
                if (gone > 0)
                    news.Add(new SnowEvent(SnowNews.Break, foe, gone, new Vector2(Column(foe, col).X, b.Pos.Y)));
            }

            if (b.Kind == SnowAmmo.Icicle)
            {
                b.Pierced = true;
                b.Vel *= 0.94f;
                return true;
            }
        }

        if (hit is SnowHit.Body or SnowHit.Head)
        {
            var hurt = hit == SnowHit.Head ? head : body;
            s.Hp = Math.Max(0, s.Hp - hurt);
            if (hit == SnowHit.Head)
                Sides[b.Owner].Faces++;
            news.Add(new SnowEvent(hit == SnowHit.Head ? SnowNews.Face : SnowNews.Hurt, foe, hurt, b.Pos));
            return false;
        }

        // Cerca también salpica, menos si el muro tapa.
        var far = Vector2.Distance(b.Pos, new Vector2(s.X, Ground(s.X) - 24)) - 15;
        if (splash > 0 && far < radius)
        {
            var covered = s.Wall.Max() >= 2 && (b.Pos.X - s.WallX) * Dir(foe) > -4;
            var hurt = (int)MathF.Round(splash * (1 - (Math.Max(0, far) / radius * 0.6f)) * (covered ? 0.4f : 1));
            if (hurt > 0)
            {
                s.Hp = Math.Max(0, s.Hp - hurt);
                news.Add(new SnowEvent(SnowNews.Hurt, foe, hurt, new Vector2(s.X, Ground(s.X) - 40)));
            }
        }

        if (hit == SnowHit.Snow)
        {
            for (var i = 0; i < Land.Length; i++)
            {
                var d = ((i * Step) - b.Pos.X) / crater;
                if (MathF.Abs(d) < 1)
                    Land[i] = Math.Min(292, Land[i] + (crater * 0.62f * MathF.Sqrt(1 - (d * d))));
            }

            news.Add(new SnowEvent(SnowNews.Crater, foe, (int)crater, b.Pos));
        }

        return false;
    }

    /// <summary>Gasta lo que se use. El chocolate y el muro hacen efecto aquí mismo.</summary>
    public void Spend(SnowAmmo a, List<SnowEvent> news)
    {
        var s = Sides[Turn];
        if (a != SnowAmmo.Ball)
            s.Ammo[(int)a]--;
        if (a == SnowAmmo.Cocoa)
        {
            var up = Math.Min(25, 100 - s.Hp);
            s.Hp += up;
            news.Add(new SnowEvent(SnowNews.Heal, Turn, up, new Vector2(s.X, Ground(s.X) - 50)));
        }
        else if (a == SnowAmmo.Wall)
        {
            s.WallX = Math.Clamp(s.X + (Dir(Turn) * 40), 30, Wide - 30);
            (s.Wall[0], s.Wall[1]) = (4, 3);
            news.Add(new SnowEvent(SnowNews.Build, Turn, 7, new Vector2(s.WallX, Ground(s.WallX) - 20)));
        }
    }

    /// <summary>Pasa el turno: cambia el viento, puede caer un regalo y, si la partida se alarga, llega la ventisca y enfría a los dos.</summary>
    public int EndTurn()
    {
        Turn = 1 - Turn;
        Turns++;
        Sides[Turn].Walked = 0;
        Blow();
        if (Gift == null && Turns % 3 == 2)
            Gift = new Vector2(196 + ((float)rng.NextDouble() * 88), 126 + ((float)rng.NextDouble() * 36));
        if (!Blizzard)
            return 0;
        foreach (var s in Sides)
            s.Hp = Math.Max(0, s.Hp - Storm);
        return Storm;
    }
}

/// <summary>El bot de la batalla: prueba tiros en su cabeza, escoge el mejor y luego no le sale perfecto.</summary>
internal static class SnowBrain
{
    public static SnowMove Think(SnowMatch m, GameDifficulty level, Random rng)
    {
        var side = m.Turn;
        var me = m.Sides[side];
        var him = m.Sides[1 - side];
        float Roll() => (float)rng.NextDouble();
        if (me.Hp <= 58 && m.Can(SnowAmmo.Cocoa) && Roll() < (level == GameDifficulty.Easy ? 0.25f : 0.5f))
            return new SnowMove(SnowAmmo.Cocoa, me.X, 45, 0);
        if (me.Wall.Sum() <= 1 && me.Hp > 20 && m.Can(SnowAmmo.Wall) && Roll() < (level == GameDifficulty.Hard ? 0.4f : 0.2f))
            return new SnowMove(SnowAmmo.Wall, me.X, 45, 0);

        // Lo que va a tirar.
        var ammo = SnowAmmo.Ball;
        var special = level switch { GameDifficulty.Easy => 0.2f, GameDifficulty.Normal => 0.32f, _ => 0.45f };
        if (Roll() < special)
        {
            var have = new[] { SnowAmmo.Big, SnowAmmo.Triple, SnowAmmo.Icicle }.Where(m.Can).ToArray();
            if (have.Length > 0)
                ammo = have[rng.Next(have.Length)];
        }

        // Cambia de sitio de vez en cuando, para no ponerlo fácil.
        if (Roll() < 0.45f)
            m.Move((Roll() - 0.5f) * 2 * SnowMatch.Walk);
        var goal = new Vector2(him.X, m.Ground(him.X) - 32);
        var best = new SnowMove(ammo, me.X, 50, 0.6f);
        var top = float.MinValue;
        var tries = level switch { GameDifficulty.Easy => 60, GameDifficulty.Normal => 120, _ => 220 };
        for (var i = 0; i < tries; i++)
        {
            var move = new SnowMove(ammo, me.X, 18 + (Roll() * 62), 0.15f + (Roll() * 0.85f));
            var ball = m.Throw(move)[ammo == SnowAmmo.Triple ? 1 : 0];
            var hit = SnowHit.None;
            for (var k = 0; k < 900 && hit is SnowHit.None or SnowHit.Gift; k++)
            {
                hit = m.Fly(ref ball);
                if (hit == SnowHit.Wall && ammo == SnowAmmo.Icicle)
                    (ball.Pierced, hit) = (true, SnowHit.None);
            }

            var value = hit switch { SnowHit.Head => 60, SnowHit.Body => 50, SnowHit.Wall => 14, _ => 0 } - (Vector2.Distance(ball.Pos, goal) * 0.2f);
            if (value <= top)
                continue;
            (best, top) = (move, value);
        }

        // Va afinando según pasan los turnos.
        var error = level switch { GameDifficulty.Easy => 8.4f, GameDifficulty.Normal => 5f, _ => 3f } * Math.Max(0.6f, 1.25f - (m.Turns * 0.045f));
        float Bell() => Roll() + Roll() + Roll() - 1.5f;
        return best with { Angle = Math.Clamp(best.Angle + (Bell() * error), 8, 86), Power = Math.Clamp(best.Power + (Bell() * error * 0.0125f), 0.05f, 1) };
    }
}
