using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Cometas en la colina: la cometa va detrás del ratón, pero pesa y el viento también tira. Hay que meterla por los aros sin saltarse
/// ninguno, coger estrellas, aguantar las rachas y espantar los cuervos con un tirón del hilo.
/// </summary>
internal sealed class KitesGame : SoloGame
{
    private const float Total = 60, Step = 80, Tug = 2.2f, Warn = 1.2f, GustTime = 1.3f;

    private readonly List<Hoop> hoops = new();
    private readonly List<Crow> crows = new();
    private Vector2 kite;
    private Vector2 vel;
    private Vector2 gust;
    private float gustIn = 7;
    private float gustLeft;
    private float clock;
    private float scroll;
    private float next = 180;
    private float path = 0.5f;
    private float tug;
    private float tugShow;
    private float stun;
    private float crowIn = 9;
    private int row;
    private int chain;
    private int bestChain;
    private int points;
    private int stars;
    private int through;

    public KitesGame(GameHost host)
        : base(host)
    {
        kite = new Vector2(W * 0.45f, 150);
    }

    private sealed class Hoop
    {
        public Vector2 At;
        public int Row;
        public bool Star;
        public bool Last;
        public bool Done;
        public float Pop;
    }

    private sealed class Crow
    {
        public Vector2 At;
        public float Base;
        public float Phase;
        public float Scared = -1;
    }

    public override bool CountsDown => true;

    public override float Left => 1 - Math.Clamp(clock / Total, 0, 1);

    public override string Hint => stun > 0 ? T("kites.tangled") : gustIn < Warn || gustLeft > 0 ? T("kites.gust") : T("kites.hint");

    private float Speed => H.By(92f, 104f, 118f);

    private float Radius => H.By(27f, 23f, 20f);

    private float Roof => H.Top + 22;

    private float Floor => H.Low - 62;

    /// <summary>Lo que ve un jugador, para las pruebas: la cometa, el próximo aro o estrella y si hay un cuervo encima.</summary>
    public (Vector2 Kite, Vector2? Next, bool CrowNear, bool Tug, Vector2 Wind) Look => (
        kite,
        hoops.Where(h => !h.Done && h.At.X > kite.X - 12).OrderBy(h => h.At.X).Select(h => (Vector2?)h.At).FirstOrDefault(),
        crows.Any(c => c.Scared < 0 && Vector2.Distance(c.At, kite) < 70),
        tug <= 0,
        gustLeft > 0 ? gust : Vector2.Zero);

    // ---------------- Reglas ----------------

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        scroll += Speed * dt;
        tug = Math.Max(0, tug - dt);
        tugShow = Math.Max(0, tugShow - dt);
        stun = Math.Max(0, stun - dt);
        Spawn();
        Wind(dt);
        Fly(dt, input);
        Hoops(dt);
        Crows(dt);
        if (clock >= Total)
            End();
    }

    /// <summary>Filas de aros que suben y bajan, con un hueco para respirar entre una y otra.</summary>
    private void Spawn()
    {
        while (scroll + W + 60 > next)
        {
            row++;
            var n = H.Rng.Next(5, 9);
            var turn = H.Dice(0.35f, 0.7f) * (H.Chance(0.5) ? 1 : -1);
            var phase = H.Dice(0, 6);
            for (var i = 0; i < n; i++)
            {
                path = Math.Clamp(path + (MathF.Sin((i * turn) + phase) * H.By(0.1f, 0.14f, 0.18f)), 0.06f, 0.94f);
                hoops.Add(new Hoop { At = new Vector2(next - scroll, Roof + 12 + (path * (Floor - Roof - 24))), Row = row, Last = i == n - 1 });
                next += Step;
            }

            if (H.Chance(0.6))
                hoops.Add(new Hoop { At = new Vector2(next - scroll + 6, Roof + 10 + (H.Dice(0, 1) * (Floor - Roof - 20))), Star = true });
            next += 110;
        }
    }

    private void Wind(float dt)
    {
        if (gustLeft > 0)
        {
            gustLeft -= dt;
            if (H.Chance(dt * 30))
                Fx.Add(BitShape.Leaf, new Vector2(gust.X < 0 ? W + 6 : gust.X > 0 ? -6 : H.Dice(0, W), gust.Y > 0 ? 40 : H.Dice(60, 280)), gust * 0.6f, 1.4f, H.Chance(0.5) ? Vg.Col(150, 200, 110) : Vg.Col(240, 190, 90), 5, 30);
            if (gustLeft <= 0)
                gustIn = H.Dice(H.By(8f, 6.4f, 4.8f), H.By(11f, 9f, 7.4f));
            return;
        }

        var before = gustIn;
        gustIn -= dt;
        if (before >= Warn && gustIn < Warn)
        {
            var force = H.By(230f, 320f, 420f);
            gust = H.Rng.Next(4) switch { 0 => new Vector2(-force, 0), 1 => new Vector2(force, 0), 2 => new Vector2(0, -force), _ => new Vector2(0, force) };
            H.Sound(SoundCue.Clean);
        }

        if (gustIn <= 0)
            gustLeft = GustTime;
    }

    private void Fly(float dt, in GameInput input)
    {
        var want = input.Inside ? new Vector2(Math.Clamp(input.Mouse.X, 60, W - 34), Math.Clamp(input.Mouse.Y, Roof, Floor)) : kite;
        if ((input.Click || input.Space) && tug <= 0 && stun <= 0)
        {
            tug = Tug;
            tugShow = 0.4f;
            vel += new Vector2(-30, -190);
            Fx.Ring(kite, 84, Vg.Col(255, 250, 210), 0.5f);
            H.Sound(SoundCue.Play);
            foreach (var c in crows.Where(c => c.Scared < 0 && Vector2.Distance(c.At, kite) < 96))
            {
                c.Scared = 0;
                points++;
                Fx.Say(c.At, T("kites.shoo") + " +1", Vg.Col(214, 226, 255), 1.05f, 0.8f);
                Fx.Burst(BitShape.Feather, c.At, 6, 90, Vg.Col(84, 84, 112), 4, 60, 1);
            }
        }

        // Muelle con peso: llega, se pasa un poquito y vuelve.
        var pull = stun > 0 ? new Vector2(0, 150) : (want - kite) * 26;
        if (gustLeft > 0)
            pull += gust * (2.2f * MathF.Sin(Math.Clamp(gustLeft / GustTime, 0, 1) * MathF.PI));
        vel += pull * dt;
        vel *= MathF.Exp(-dt * 7.2f);
        kite += vel * dt;
        kite = new Vector2(Math.Clamp(kite.X, 40, W - 20), Math.Clamp(kite.Y, Roof - 8, Floor + 14));
    }

    private void Hoops(float dt)
    {
        for (var i = hoops.Count - 1; i >= 0; i--)
        {
            var h = hoops[i];
            var before = h.At.X - kite.X;
            h.At.X -= Speed * dt;
            if (h.Done)
            {
                h.Pop += dt;
                if (h.Pop > 0.5f)
                    hoops.RemoveAt(i);
                continue;
            }

            if (h.Star && Vector2.Distance(h.At, kite) < 26 && stun <= 0)
            {
                h.Done = true;
                stars++;
                points += 3;
                Fx.Burst(BitShape.Star, h.At, 12, 130, Vg.Col(255, 226, 110), 4, 120, 0.8f);
                Fx.Say(h.At, "+3", Vg.Col(255, 230, 120));
                H.Note(8);
            }
            else if (!h.Star && MathF.Abs(before) < 12 && MathF.Abs(h.At.Y - kite.Y) < Radius && stun <= 0)
            {
                Through(h);
            }
            else if (h.At.X < -30)
            {
                if (!h.Star)
                    chain = 0;
                hoops.RemoveAt(i);
            }
        }
    }

    private void Through(Hoop h)
    {
        h.Done = true;
        chain++;
        through++;
        bestChain = Math.Max(bestChain, chain);
        var worth = chain >= 10 ? 2 : 1;
        points += worth;
        Fx.Ring(h.At, Radius * 1.7f, Tint(h.Row));
        Fx.Burst(BitShape.Star, h.At, worth == 2 ? 6 : 3, 90, Vg.Lighten(Tint(h.Row), 0.3f), 3, 120, 0.5f);
        H.Note((chain - 1) % 9);
        if (h.Last && !hoops.Any(o => o.Row == h.Row && !o.Done && !o.Star) && chain >= 5)
        {
            points += 2;
            Fx.Say(h.At + new Vector2(0, -26), T("kites.clean") + " +2", Vg.Col(255, 236, 140), 1.2f, 1);
        }
    }

    private void Crows(float dt)
    {
        crowIn -= dt;
        if (crowIn <= 0)
        {
            crowIn = H.Dice(H.By(8f, 5.4f, 3.8f), H.By(12f, 8f, 6f));
            var y = H.Dice(Roof + 14, Floor - 10);
            crows.Add(new Crow { At = new Vector2(W + 30, y), Base = y, Phase = H.Dice(0, 6) });
            H.Sound(SoundCue.Click);
        }

        for (var i = crows.Count - 1; i >= 0; i--)
        {
            var c = crows[i];
            c.Phase += dt;
            if (c.Scared >= 0)
            {
                c.Scared += dt;
                c.At += new Vector2(150, -210) * dt;
            }
            else
            {
                c.At = new Vector2(c.At.X - ((Speed + 46) * dt), c.Base + (MathF.Sin(c.Phase * 2.2f) * 24));
                if (Vector2.Distance(c.At, kite) < 25 && stun <= 0)
                {
                    // Se enreda en la cola: un momento sin mandar y adiós a la racha.
                    stun = 1;
                    chain = 0;
                    c.Scared = 0;
                    Fx.Shake(0.25f, 4);
                    Fx.Burst(BitShape.Feather, kite, 9, 110, Vg.Col(84, 84, 112), 4, 60, 1.1f);
                    H.Sound(SoundCue.Cranky);
                }
            }

            if (c.At.X < -40 || c.At.Y < -60)
                crows.RemoveAt(i);
        }
    }

    private void End()
    {
        Outcome = new GameOutcome(points, GameStars.Pay(Math.Max(0, points - 40) * 0.44f, 44, 0.1f), 10 + Math.Min(8, bestChain / 4f), T("kites.end"), T("kites.score", points));
        Outcome.Facts.Add(T("kites.facts", through, bestChain));
        if (stars > 0)
            Outcome.Facts.Add(T("kites.stars", stars));
        Fx.Party(W, 50);
    }

    public override void After(float dt)
    {
        clock += dt;
        scroll += 30 * dt;
        var want = new Vector2(W * 0.5f, 120 + (MathF.Sin(clock * 1.4f) * 20));
        kite += (want - kite) * (1 - MathF.Exp(-dt * 2));
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => GardenPainter.FatStar(v, 0, 0, 11, Vg.Col(255, 220, 100)), points.ToString()));
        parts.Add(new HudPart(v => Ring(v, 9, Vg.Col(255, 170, 90), true, true), "x" + chain, chain >= 10 ? Vg.Col(255, 226, 120) : 0));
        var ready = 1 - (tug / Tug);
        parts.Add(new HudPart(
            v =>
            {
                Reel(v.At(new Vector2(-14, 0), 0, 0.7f), clock);
                Craft.Round(v, -3, -5, 26, 5, 4, Vg.Col(70, 52, 58), Craft.L, 1.8f);
                Craft.Round(v, -1.4f, -3.4f, -1.4f + Math.Max(1, 25.8f * ready), 3.4f, 3, ready >= 1 ? Vg.Col(140, 214, 120) : Vg.Col(150, 170, 200));
            },
            T("kites.tug"),
            0,
            3.4f));
    }

    // ---------------- Dibujo ----------------

    private static uint Tint(int row) => Vg.Hsv(((row * 0.17f) + 0.04f) % 1, 0.55f, 0.98f);

    /// <summary>Aro con cinta. Se dibuja en dos mitades para que la cometa pase por dentro.</summary>
    private static void Ring(Vg v, float r, uint col, bool back, bool front)
    {
        var w = r * 0.42f;
        var thick = r * 0.26f;
        var ink = Vg.WithAlpha(Craft.L, (col >> 24) / 255f);
        if (back)
        {
            v.Arc(0, 0, w, r, MathF.PI / 2, MathF.PI * 1.5f, ink, thick + 2.6f);
            v.Arc(0, 0, w, r, MathF.PI / 2, MathF.PI * 1.5f, Vg.Darken(col, 0.2f), thick);
        }

        if (!front)
            return;
        v.Arc(0, 0, w, r, -MathF.PI / 2, MathF.PI / 2, ink, thick + 2.6f);
        v.Arc(0, 0, w, r, -MathF.PI / 2, MathF.PI / 2, col, thick);
        v.Arc(0.6f, 0, w, r, -1, -0.2f, Vg.WithAlpha(Vg.Lighten(col, 0.6f), (col >> 24) / 255f), thick * 0.34f);
    }

    private static void Reel(Vg v, float t)
    {
        Craft.Wood(v, -4, -13, 4, 13, Craft.Oak, 2, true, 1.5f);
        Craft.Round(v, -9, -7, 9, 7, 3, Vg.Col(250, 244, 226), Craft.L, 1.6f);
        for (var i = 0; i < 4; i++)
            v.Line(-8, -4.6f + (i * 3), 8, -3.6f + (i * 3), Vg.Col(206, 188, 160), 1);
        foreach (var y in stackalloc[] { -8f, 8f })
            Craft.Round(v, -11, y - 2, 11, y + 2, 1.6f, Vg.Col(236, 110, 104), Craft.L, 1.3f);
    }

    private static void Raven(Vg v, float t, bool scared)
    {
        var col = Vg.Col(72, 70, 98);
        var flap = MathF.Sin(t * (scared ? 26 : 13));
        v.Fan(new Vector2(4, -4), Craft.Soft(new(-2, -2), new(6, -8 - (flap * 12)), new(20, -12 - (flap * 15)), new(15, -3), new(6, 2)), Vg.Darken(col, 0.2f), Craft.L, 1.5f);
        v.Poly(new Vector2[] { new(9, -2), new(22, -5), new(23, 1), new(21, 5), new(9, 3) }, col, Craft.L, 1.4f);
        v.Fan(Vector2.Zero, Craft.Soft(new(-12, 0), new(-7, -8), new(4, -7), new(13, 0), new(5, 7), new(-7, 7)), col, Craft.L, 1.7f);
        v.Circle(-10, -5, 6.8f, col, Craft.L, 1.6f);
        v.Fan(new Vector2(-10, -5), Craft.Soft(new(-15, -8), new(-24, -3.6f), new(-15, -1)), Vg.Col(250, 190, 84), Craft.L, 1.4f);
        v.Circle(-11.4f, -6.6f, 2.4f, Craft.White);
        v.Circle(-12, -6.4f, 1.3f, Craft.L);
        v.Line(-14.6f, -10.4f, -9.4f, -8.6f, Craft.L, 1.5f);
        v.Fan(new Vector2(0, -1), Craft.Soft(new(-5, -2), new(0, -10 - (flap * 13)), new(13, -15 - (flap * 17)), new(12, -4), new(5, 3)), Vg.Lighten(col, 0.12f), Craft.L, 1.6f);
    }

    /// <summary>El cielo de la colina: nubes, pinos lejanos, el pueblo abajo y la hierba de delante.</summary>
    private static void Hill(Vg v, float w, float grass, float t, float scroll, int look)
    {
        GameArt.Grad(v, -12, -20, w + 12, grass, Vg.Col(116, 188, 240), Vg.Col(246, 240, 214));
        for (var i = 0; i < 6; i++)
        {
            var k = 0.7f + (i % 3 * 0.3f);
            var x = ((((i * w * 0.23f) - (scroll * 0.12f * k)) % (w + 170)) + w + 170) % (w + 170) - 85;
            GameArt.Cloud(v, x, 66 + (i * 37 % 104), k, Craft.White, Vg.Col(208, 224, 242), Vg.Col(152, 184, 214));
        }

        GameArt.Ground(v, w, x => grass - 44 + (MathF.Sin((x + (scroll * 0.06f)) * 0.012f) * 15), 350, Vg.Col(166, 204, 186), Vg.Col(130, 176, 166), 1.4f);
        GameArt.Ground(v, w, x => grass - 24 + (MathF.Sin(((x + (scroll * 0.12f)) * 0.018f) + 2) * 11), 350, Vg.Col(140, 196, 142), Vg.Col(104, 160, 118), 1.4f);
        for (var i = 0; i < 7; i++)
        {
            // Las casitas del pueblo, chiquitinas.
            var x = ((((i * 97) + 30 - (scroll * 0.12f)) % (w + 90)) + w + 90) % (w + 90) - 45;
            var y = grass - 20 + (MathF.Sin(((x + (scroll * 0.12f)) * 0.018f) + 2) * 11);
            if (i % 3 == 2)
            {
                ScenePainter.DistantTree(v, x, y + 4, 26, 13, Vg.Col(104, 168, 116), i);
                continue;
            }

            Craft.Round(v, x - 9, y - 11, x + 9, y + 3, 1, Vg.Col(255, 240, 214), Vg.Col(130, 104, 96), 1.2f);
            v.Tri(x - 12, y - 10, x + 12, y - 10, x, y - 21, i % 2 == 0 ? Vg.Col(232, 122, 104) : Vg.Col(112, 156, 210), Vg.Col(130, 84, 84), 1.2f);
            v.Rect(x - 3, y - 6, x + 3, y + 2, Vg.Col(255, 220, 130), Vg.Col(130, 104, 96), 0.9f);
        }

        float Edge(float x) => grass + (MathF.Sin((x + (scroll * 0.5f)) * 0.024f) * 5);
        GameArt.Ground(v, w, Edge, 350, Vg.Col(122, 190, 96), Vg.Col(80, 140, 74), 2);
        GameArt.Ground(v, w, x => Edge(x) + 14, 350, Vg.Col(106, 174, 86));
        for (var i = 0; i < (w / 26) + 2; i++)
        {
            var x = (i * 26) - ((scroll * 0.5f) % 26);
            var n = (int)MathF.Floor(((scroll * 0.5f) + x) / 26) + look;
            if (n % 3 == 0)
                GameArt.Flower(v, x, Edge(x) + 9 + (ScenePainter.Rnd(n, 61) * 20), 11, Vg.Hsv(ScenePainter.Rnd(n, 62), 0.4f, 1), t);
            else
                GameArt.Tuft(v, x, Edge(x) + 5 + (ScenePainter.Rnd(n, 63) * 22), 9, Vg.Col(84, 152, 76), t);
        }
    }

    public override void Draw(Vg v, float t)
    {
        var grass = H.Low - 30;
        Hill(v, W, grass, t, scroll, 0);
        var me = new Vector2(Math.Max(46, W * 0.16f), grass + 16);
        var hand = me + new Vector2(15, -27);
        var tail = kite + new Vector2(0, 4);
        var sag = new Vector2((hand.X + tail.X) / 2, ((hand.Y + tail.Y) / 2) + (tugShow > 0 ? 2 : 34 - Math.Min(26, vel.Length() * 0.1f)));
        v.Curve(hand.X, hand.Y, sag.X, sag.Y, tail.X, tail.Y, Vg.Col(255, 255, 255, 230), 1.5f);

        foreach (var h in hoops)
        {
            if (h.Star)
                continue;
            var k = h.Done ? 1 + (h.Pop * 1.4f) : 1;
            Ring(v.At(h.At, 0, k), Radius, h.Done ? Vg.WithAlpha(Tint(h.Row), 1 - (h.Pop * 2)) : Tint(h.Row), true, false);
        }

        // La cometa, inclinada hacia donde va.
        var m = v.At(kite, Math.Clamp(vel.X * 0.0022f, -0.7f, 0.7f) + 0.18f + (stun > 0 ? MathF.Sin(t * 20) * 0.6f : 0), 0.72f);
        ScenePainter.Kite(m, 0, t);
        foreach (var h in hoops)
        {
            if (h.Star)
            {
                if (h.Done)
                    continue;
                v.Soft(h.At.X, h.At.Y, 24, 24, Vg.Col(255, 240, 150), 0.8f, 0.1f);
                GardenPainter.FatStar(v.At(h.At + new Vector2(0, MathF.Sin(t * 3) * 2), MathF.Sin(t * 2) * 0.2f), 0, 0, 12, Vg.Col(255, 220, 96));
                continue;
            }

            var k = h.Done ? 1 + (h.Pop * 1.4f) : 1;
            Ring(v.At(h.At, 0, k), Radius, h.Done ? Vg.WithAlpha(Tint(h.Row), 1 - (h.Pop * 2)) : Tint(h.Row), false, true);
        }

        foreach (var c in crows)
        {
            var r = v.At(c.At, c.Scared >= 0 ? -0.5f : MathF.Sin(c.Phase * 2.2f) * 0.14f, 0.92f);
            if (c.Scared >= 0)
                r.Stretch *= new Vector2(-1, 1);
            Raven(r, t + c.Phase, c.Scared >= 0);
        }

        // El moogle con su carrete, mirando para arriba.
        var p = Outcome != null ? GameArt.Cheer(t) : GameArt.Idle(t);
        if (Outcome == null)
        {
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(12, -36 + (tugShow * 20));
            p.HandR = new Vector2(28, -44 + (tugShow * 30));
            p.LookX = 0.7f;
            p.LookY = -0.8f;
            p.HeadTilt = -0.12f;
            p.Tilt = tugShow > 0 ? -0.18f : gustLeft > 0 ? 0.1f : 0;
            p.Eyes = stun > 0 ? Eyes.Sad : Eyes.Open;
            p.Mouth = chain >= 10 ? Mouth.Open : Mouth.Smile;
        }

        GameArt.Mog(v, me.X, me.Y, 0.58f, H.Look, p, t);
        Reel(v.At(hand + new Vector2(-1, 2), 0.5f, 0.62f), t);
    }

    /// <summary>El aviso de la racha: por dónde viene, un poco antes de que llegue.</summary>
    public override void DrawFront(Vg v, float t)
    {
        if (Outcome != null || (gustLeft <= 0 && gustIn >= Warn))
            return;
        var dir = Vector2.Normalize(gust);
        var at = new Vector2(W / 2, (Roof + Floor) / 2) - (dir * new Vector2((W / 2) - 44, ((Floor - Roof) / 2) - 12));
        var a = gustLeft > 0 ? 1 : 0.55f + (0.45f * MathF.Sin(t * 14));
        var m = v.At(at, MathF.Atan2(dir.Y, dir.X));
        for (var i = 0; i < 3; i++)
        {
            var x = -20 + (i * 15) + ((t * 30) % 15) - 7;
            m.Line(x, -11, x + 9, 0, Vg.WithAlpha(Craft.L, a), 6.6f);
            m.Line(x + 9, 0, x, 11, Vg.WithAlpha(Craft.L, a), 6.6f);
            m.Line(x, -11, x + 9, 0, Vg.WithAlpha(Craft.White, a), 3.6f);
            m.Line(x + 9, 0, x, 11, Vg.WithAlpha(Craft.White, a), 3.6f);
        }

        if (gustLeft <= 0)
            return;
        for (var i = 0; i < 8; i++)
        {
            var q = ((t * 1.3f) + (i * 0.37f)) % 1;
            var side = new Vector2(-dir.Y, dir.X);
            var mid = new Vector2(W / 2, (Roof + Floor) / 2) + (dir * ((q - 0.5f) * (MathF.Abs(dir.X) > 0.5f ? W : 240))) + (side * ((ScenePainter.Rnd(i, 66) - 0.5f) * (MathF.Abs(dir.X) > 0.5f ? 190 : W)));
            var b = mid - (dir * 40);
            v.Curve(b.X, b.Y, ((b.X + mid.X) / 2) + (side.X * 6), ((b.Y + mid.Y) / 2) + (side.Y * 6), mid.X, mid.Y, Vg.Col(255, 255, 255, (int)(170 * MathF.Sin(q * MathF.PI))), 2.2f);
        }
    }

    // ---------------- La portada ----------------

    public static void Banner(Vg v, float w, MogLook look, bool lit, float t)
    {
        var go = t * (lit ? 60 : 24);
        Hill(v.At(Vector2.Zero, 0, 0.5f), w * 2, 164, t, go, 3);
        var me = new Vector2(w * 0.24f, 96);
        var hand = me + new Vector2(15, -25);
        var kite = new Vector2((w * 0.66f) + (MathF.Sin(t * 0.9f) * 12), 32 + (MathF.Sin(t * 1.5f) * 7));
        v.Curve(hand.X, hand.Y, (hand.X + kite.X) / 2, ((hand.Y + kite.Y) / 2) + 14, kite.X, kite.Y, Craft.White, 1.2f);
        for (var i = 0; i < 2; i++)
        {
            var x = ((((i * 74) + w - (go * 1.6f)) % (w + 60)) + w + 60) % (w + 60) - 20;
            Ring(v.At(new Vector2(x, 34 + (i * 10))), 14, Tint(i + 1), true, true);
        }

        ScenePainter.Kite(v.At(kite, 0.25f + (MathF.Sin(t * 1.3f) * 0.12f), 0.56f), 0, t);
        ScenePainter.Kite(v.At(new Vector2(w * 0.9f, 26 + (MathF.Sin((t * 1.2f) + 2) * 4)), -0.2f, 0.3f), 1, t + 1);
        var p = lit ? GameArt.Cheer(t) : GameArt.Idle(t);
        if (!lit)
        {
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(12, -36);
            p.HandR = new Vector2(28, -44);
        }

        p.LookX = 0.6f;
        p.LookY = -0.7f;
        GameArt.Mog(v, me.X, me.Y, 0.56f, look, p, t);
        if (!lit)
            Reel(v.At(hand + new Vector2(-1, 2), 0.5f, 0.6f), t);
    }
}
