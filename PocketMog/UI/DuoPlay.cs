using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Lo que hacen juntos dos moogles en casa: se buscan, se ponen uno enfrente del otro y se saludan, bailan, chocan las manos,
/// se abrazan, se pasan una pelota o juegan a pillar. Lo ve cada jugador en su casa; no se manda nada a nadie.
/// </summary>
public sealed class DuoPlay
{
    public enum Kind
    {
        Hello,
        HighFive,
        Hug,
        Dance,
        Ball,
        Tag,
    }

    /// <summary>Uno de los dos: el tuyo o un visitante.</summary>
    public sealed class Player
    {
        public required RoomWalker Walker { get; init; }

        public required Action<string> Do { get; init; }

        public required Action Stop { get; init; }

        /// <summary>Si le han interrumpido (tu moogle, porque le has mandado otra cosa).</summary>
        public Func<bool> Interrupted { get; init; } = () => false;
    }

    private static readonly string[] Dances = { "dance", "stepdance", "harvestdance", "mogdance", "balldance" };

    private readonly Random rng = new();
    private Player? a;
    private Player? b;
    private Kind kind;
    private float time;
    private bool acting;
    private int count;
    private float beat;
    private bool fromA;
    private string dance = "dance";
    private bool aChases;

    public bool Active => a != null;

    public bool With(RoomWalker w) => a?.Walker == w || b?.Walker == w;

    /// <summary>Lo separados que se ponen, según a qué jueguen.</summary>
    private float Gap => kind switch
    {
        Kind.HighFive => 88,
        Kind.Hug => 74,
        Kind.Ball => 172,
        Kind.Tag => 120,
        Kind.Dance => 112,
        _ => 100,
    };

    /// <summary>Quedan en un sitio libre entre los dos. Falso si no hay hueco.</summary>
    public bool Start(Kind what, Player one, Player two)
    {
        // «a» es siempre el de la izquierda.
        (a, b) = one.Walker.X <= two.Walker.X ? (one, two) : (two, one);
        kind = what;
        (time, count, beat, acting) = (0, 0, 0, false);
        dance = Dances[rng.Next(Dances.Length)];
        fromA = aChases = rng.Next(2) == 0;
        a.Walker.Partner = b.Walker;
        b.Walker.Partner = a.Walker;
        var half = Gap / 2;
        var middle = (a.Walker.X + b.Walker.X) / 2;
        for (var i = 0; i < 24; i++)
        {
            var m = Math.Clamp(middle + ((i % 2 == 0 ? 1 : -1) * (i / 2) * 20), half - RoomWalker.Reach, RoomWalker.Reach - half);
            foreach (var y in new[] { 44f, 52f, 60f, 36f })
            {
                if (!a.Walker.GoodSpot(m - half, y) || !b.Walker.GoodSpot(m + half, y))
                    continue;
                a.Walker.Guided = b.Walker.Guided = true;
                a.Walker.GoTo(m - half, y, 34);
                b.Walker.GoTo(m + half, y, 34);
                return true;
            }
        }

        a.Walker.Partner = b.Walker.Partner = null;
        a = b = null;
        return false;
    }

    public void Cancel()
    {
        if (a == null || b == null)
            return;
        foreach (var p in new[] { a, b })
        {
            if (!p.Interrupted())
                p.Stop();
            p.Walker.Release();
        }

        a = b = null;
    }

    public void Update(float dt)
    {
        if (a == null || b == null)
            return;
        time += dt;
        if (a.Interrupted() || b.Interrupted())
        {
            Cancel();
            return;
        }

        if (!acting)
        {
            if (time > 16 || a.Walker.Stuck || b.Walker.Stuck)
            {
                Cancel();
                return;
            }

            if (!a.Walker.Arrived || !b.Walker.Arrived)
                return;
            acting = true;
            time = 0;
            a.Walker.LookAt(b.Walker.X);
            b.Walker.LookAt(a.Walker.X);
            return;
        }

        beat -= dt;
        switch (kind)
        {
            case Kind.Hello:
                One(0, () => Both("wave"));
                if (time > 3)
                    Cancel();
                break;
            case Kind.HighFive:
                One(0.3f, () =>
                {
                    a.Do("highfive~");
                    b.Do("highfive");
                });
                One(1.7f, () => Both("cheer"));
                if (time > 4.4f)
                    Cancel();
                break;
            case Kind.Hug:
                One(0.3f, () => Both("hug"));
                if (time > 4)
                    Cancel();
                break;
            case Kind.Dance:
                One(0.3f, () => Both(dance));
                One(8, () => Both("cheer"));
                if (time > 10.6f)
                    Cancel();
                break;
            case Kind.Ball:
                Ball();
                break;
            default:
                Tag();
                break;
        }
    }

    /// <summary>Hace algo una sola vez, al llegar a ese segundo.</summary>
    private void One(float at, Action what)
    {
        var bit = 1 << (int)(at * 2);
        if (time < at || (count & bit) != 0)
            return;
        count |= bit;
        what();
    }

    private void Both(string emote)
    {
        a!.Do(emote);
        b!.Do(emote);
    }

    private const float Flight = 0.85f;
    private const int Throws = 9;

    private void Ball()
    {
        if (count >= Throws)
        {
            if (count == Throws)
            {
                count++;
                Both("cheer");
                beat = 2.4f;
            }
            else if (beat <= 0)
            {
                Cancel();
            }

            return;
        }

        if (beat > 0)
            return;

        // Quien la tiene la lanza y el otro se prepara para cogerla.
        if (count > 0)
            fromA = !fromA;
        (fromA ? a : b)!.Do("@throw");
        (fromA ? b : a)!.Do("@catch");
        count++;
        beat = Flight + 0.62f;
    }

    private void Tag()
    {
        var (hunter, prey) = aChases ? (a!, b!) : (b!, a!);
        if (beat > 0)
        {
            hunter.Walker.LookAt(prey.Walker.X);
            return;
        }

        if (time > 17 || count >= 4)
        {
            if (count < 100)
            {
                count = 100;
                Both("laugh");
                beat = 2.2f;
                return;
            }

            Cancel();
            return;
        }

        // El que huye: lejos del otro; si se queda sin sitio, le hace un quiebro y se va hacia el otro lado.
        var away = prey.Walker.X >= hunter.Walker.X ? 1 : -1;
        var room = RoomWalker.Reach - (away * prey.Walker.X);
        if (prey.Walker.Arrived || prey.Walker.Stuck || time < 0.1f)
        {
            var to = room > 70 ? prey.Walker.X + (away * Math.Min(room, 90 + (90 * (float)rng.NextDouble()))) : -away * (60 + (160 * (float)rng.NextDouble()));
            prey.Walker.GoTo(to, 34 + (28 * (float)rng.NextDouble()), 54);
        }

        hunter.Walker.GoTo(prey.Walker.X - (away * 40), prey.Walker.Y, 60);
        if (MathF.Abs(prey.Walker.X - hunter.Walker.X) > 66 || MathF.Abs(prey.Walker.Y - hunter.Walker.Y) > 16)
            return;

        // ¡Pillado! Se cambian los papeles.
        hunter.Walker.LookAt(prey.Walker.X);
        prey.Walker.LookAt(hunter.Walker.X);
        hunter.Do(away > 0 ? "@tag" : "@tag~");
        prey.Do("@hop");
        aChases = !aChases;
        count++;
        beat = 1.25f;
    }

    /// <summary>La pelota en el aire y las estrellitas al chocar las manos. <paramref name="floor"/>: el centro del rodapié.</summary>
    public void Draw(ImDrawListPtr dl, Vector2 floor, float unit, float t)
    {
        if (a == null || b == null || !acting)
            return;
        var (pa, pb) = (floor + (new Vector2(a.Walker.X, a.Walker.Y) * unit), floor + (new Vector2(b.Walker.X, b.Walker.Y) * unit));
        if (kind == Kind.HighFive && time is > 0.62f and < 1.1f)
        {
            var k = (time - 0.62f) / 0.48f;
            var at = ((pa + pb) / 2) - new Vector2(0, 94 * unit);
            for (var i = 0; i < 7; i++)
            {
                var (s, c) = MathF.SinCos((i / 7f * MathF.Tau) + 0.4f);
                var v = new Vg(dl, at + (new Vector2(c, s) * (8 + (26 * k)) * unit), unit);
                v.Star(0, 0, 5.5f * (1 - (k * 0.6f)), Vg.WithAlpha(Vg.Col(255, 220, 90), 1 - k), 0);
            }
        }

        if (kind != Kind.Ball || count is 0 or > Throws)
            return;
        var (from, to) = fromA ? (pa, pb) : (pb, pa);
        var side = fromA ? 1 : -1;
        var gone = Flight + 0.62f - beat;
        var hold = new Vector2(side * 14, -62) * unit;
        var got = new Vector2(-side * 14, -62) * unit;
        Vector2 ball;
        if (gone < 0.32f)
        {
            ball = from + hold;
        }
        else if (gone < 0.32f + Flight)
        {
            var k = (gone - 0.32f) / Flight;
            ball = Vector2.Lerp(from + hold, to + got, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 62 * unit);
        }
        else
        {
            ball = to + got;
        }

        var shade = new Vg(dl, new Vector2(ball.X, Vector2.Lerp(from, to, 0.5f).Y + (3 * unit)), unit);
        shade.Ellipse(0, 0, 11, 3, Vg.Col(40, 25, 15, 46));
        ItemPainter.Icon(new Vg(dl, ball, unit * 0.95f), "toy_ball", 0);
    }
}
