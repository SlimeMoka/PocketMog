using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Surf en la playa: la tabla resbala sola por las olas. Manteniendo pulsado el moogle se agacha y pesa más; soltando, sale volando.
/// Hay que agacharse en las bajadas y soltar en las subidas: cuanto mejor se cae, más se corre. Tres caídas perfectas seguidas y brilla.
/// </summary>
internal sealed class SurfGame : SoloGame
{
    private const float Total = 55, Slow = 125, Top = 430, BuoyEvery = 1500, Glow = 5;

    private static readonly (int R, int G, int B)[] Rainbow = { (255, 120, 130), (255, 190, 100), (255, 240, 130), (140, 224, 150), (120, 190, 250), (190, 150, 240) };

    private readonly List<Vector2> nodes = new();
    private readonly List<Thing> things = new();
    private readonly List<Vector2> trail = new();
    private Vector2 pos;
    private Vector2 vel = new(170, 0);
    private float clock;
    private float camY;
    private float air;
    private float tilt;
    private float crouch;
    private float glow;
    private float hurt;
    private float nextBuoy = BuoyEvery;
    private bool grounded = true;
    private int combo;
    private int bestCombo;
    private int shells;
    private int points;
    private int buoys;
    private float longest;

    public SurfGame(GameHost host)
        : base(host)
    {
        nodes.Add(new Vector2(-900, 0));
        nodes.Add(new Vector2(-200, 30));
        nodes.Add(new Vector2(40, 62));
        Extend(1500);
        pos = new Vector2(60, Height(60));
    }

    private enum What
    {
        Shell,
        Star,
        Jelly,
        Buoy,
    }

    private sealed class Thing
    {
        public What What;
        public Vector2 At;
        public bool Gone;
        public int Seed;
    }

    public override bool CountsDown => true;

    public override float Left => 1 - Math.Clamp(clock / Total, 0, 1);

    public override string Hint => glow > 0 ? T("surf.glow") : T("surf.hint");

    /// <summary>Lo que ve un jugador, para las pruebas: si va por el agua, si baja y la cuesta de debajo y de un poco más allá.</summary>
    public (bool Grounded, float Vy, float Slope, float Ahead) Look => (grounded, vel.Y, Slope(pos.X), Slope(pos.X + (vel.X * 0.12f)));

    // ---------------- Las olas ----------------

    private void Extend(float to)
    {
        while (nodes[^1].X < to)
        {
            var last = nodes[^1];
            var up = nodes.Count % 2 == 0;
            var at = new Vector2(last.X + H.Dice(H.By(112f, 104f, 96f), H.By(168f, 172f, 176f)), up ? H.Dice(44, H.By(74f, 84f, 94f)) : H.Dice(-34, -8));
            nodes.Add(at);
            if (at.X < 500)
                continue;
            if (!up)
            {
                // Bajada: unas veces las conchas van pegadas al agua y otras hacen un arco por encima del valle, para el que vuele.
                var roll = H.Rng.NextDouble();
                for (var i = 0; i < 3 && roll < 0.3; i++)
                {
                    var x = last.X + ((at.X - last.X) * (0.34f + (i * 0.22f)));
                    things.Add(new Thing { What = What.Shell, At = new Vector2(x, Height(x) + 13), Seed = i });
                }

                for (var i = 0; i < 5 && roll > 0.42; i++)
                {
                    var k = (i - 2) / 2f;
                    things.Add(new Thing { What = What.Shell, At = new Vector2(at.X - 6 + (k * 62), last.Y + 38 - (k * k * 16) - (k * 8)), Seed = i });
                }

                if (H.Chance(0.36))
                    things.Add(new Thing { What = What.Star, At = new Vector2(at.X - 10, H.Dice(96, 128)), Seed = nodes.Count });
            }
            else if (H.Chance(H.By(0.06, 0.16, 0.26)))
            {
                things.Add(new Thing { What = What.Jelly, At = at + new Vector2(0, 6), Seed = nodes.Count });
            }

            while (nextBuoy < at.X)
            {
                things.Add(new Thing { What = What.Buoy, At = new Vector2(nextBuoy, 0), Seed = (int)(nextBuoy / BuoyEvery) });
                nextBuoy += BuoyEvery;
            }
        }
    }

    private int Find(float x)
    {
        var (a, b) = (0, nodes.Count - 2);
        while (a < b)
        {
            var m = (a + b + 1) / 2;
            if (nodes[m].X <= x)
                a = m;
            else
                b = m - 1;
        }

        return a;
    }

    private float Height(float x)
    {
        var i = Find(x);
        var (a, b) = (nodes[i], nodes[i + 1]);
        var k = Math.Clamp((x - a.X) / (b.X - a.X), 0, 1);
        return a.Y + ((b.Y - a.Y) * (0.5f - (0.5f * MathF.Cos(k * MathF.PI))));
    }

    private float Slope(float x)
    {
        var i = Find(x);
        var (a, b) = (nodes[i], nodes[i + 1]);
        var k = Math.Clamp((x - a.X) / (b.X - a.X), 0, 1);
        return (b.Y - a.Y) * 0.5f * MathF.PI * MathF.Sin(k * MathF.PI) / (b.X - a.X);
    }

    // ---------------- Reglas ----------------

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        glow = Math.Max(0, glow - dt);
        hurt = Math.Max(0, hurt - dt);
        var held = input.Held || input.SpaceHeld;
        crouch += ((held ? 1 : 0) - crouch) * (1 - MathF.Exp(-dt * 14));
        Move(dt, held);
        Pick();
        if (clock >= Total)
            End();
    }

    private void Move(float dt, bool held)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(dt * 120));
        var d = dt / steps;
        for (var i = 0; i < steps; i++)
        {
            vel.Y -= (held ? 1000 : 330) * d;
            pos += vel * d;
            var floor = Height(pos.X);
            if (pos.Y > floor + 1.5f)
            {
                air += d;
                if (air > 0.12f)
                    grounded = false;
                continue;
            }

            if (pos.Y <= floor || grounded)
            {
                pos.Y = Math.Max(pos.Y, floor);
                var tangent = Vector2.Normalize(new Vector2(1, Slope(pos.X)));
                var normal = new Vector2(-tangent.Y, tangent.X);
                var into = Vector2.Dot(vel, normal);
                if (!grounded)
                    Land(-into, tangent);
                if (into < 0)
                    vel -= normal * into;
                air = 0;
                grounded = true;

                // Agacharse cuesta arriba frena, y bajar de pie apenas coge velocidad: hay que hacer cada cosa a su tiempo.
                var speed = vel.Length() * MathF.Exp(-d * (held && tangent.Y > 0.12f ? 5f : !held && tangent.Y < -0.12f ? 2.6f : 0.08f));
                var want = Math.Clamp(speed, Slow, glow > 0 ? Top * 1.12f : Top);
                vel = Vector2.Normalize(vel.X < 1 ? tangent : vel) * (speed < want ? speed + Math.Min(want - speed, 1600 * d) : want);
            }
        }

        Extend(pos.X + W + 700);
        var look = MathF.Atan2(vel.Y, vel.X);
        tilt += (-look - tilt) * (1 - MathF.Exp(-dt * (grounded ? 16 : 7)));
        camY += (Math.Max(0, pos.Y - 104) - camY) * (1 - MathF.Exp(-dt * 5));
        trail.Add(pos);
        if (trail.Count > 30)
            trail.RemoveAt(0);
        if (grounded && vel.X > 230 && H.Chance(dt * 26))
            Fx.Add(BitShape.Drop, Spot + new Vector2(-16, 0), new Vector2(-H.Dice(30, 90), -H.Dice(30, 90)), 0.5f, Vg.Col(236, 252, 255), H.Dice(2, 4), 260);
    }

    /// <summary>Vuelve al agua: si cae siguiendo la cuesta, perfecto; de plano, se frena y se acaba la racha.</summary>
    private void Land(float hit, Vector2 tangent)
    {
        longest = Math.Max(longest, air);
        var angle = MathF.Abs(MathF.Atan2(vel.Y, vel.X) - MathF.Atan2(tangent.Y, tangent.X));
        var at = Spot;
        Fx.Burst(BitShape.Drop, at, (int)Math.Clamp(hit / 14, 4, 16), Math.Clamp(hit * 0.7f, 50, 170), Vg.Col(232, 250, 255), 3.4f, 320, 0.7f);
        if (air < 0.3f)
            return;
        if (vel.X > 205 && angle < H.By(0.62f, 0.52f, 0.44f) && tangent.Y < 0)
        {
            combo++;
            bestCombo = Math.Max(bestCombo, combo);
            Add(Math.Min(5, 1 + combo), at + new Vector2(0, -46), T("surf.perfect"), Vg.Col(255, 236, 140));
            vel *= 1.08f;
            H.Note(Math.Min(9, 2 + combo));
            Fx.Ring(at, 30, Vg.Col(255, 246, 180));
            if (combo % 3 == 0)
            {
                glow = Glow;
                Fx.Burst(BitShape.Star, at + new Vector2(0, -20), 16, 150, Vg.Col(255, 226, 120), 4, 120, 0.9f);
                H.Sound(SoundCue.Celebrate);
            }
        }
        else if (angle > 0.75f)
        {
            combo = 0;
            Fx.Shake(0.16f, 3);
            H.Sound(SoundCue.Clean);
        }
    }

    private void Pick()
    {
        var body = pos + new Vector2(0, 20);
        for (var i = things.Count - 1; i >= 0; i--)
        {
            var o = things[i];
            if (o.At.X < pos.X - W)
            {
                things.RemoveAt(i);
                continue;
            }

            if (o.Gone)
                continue;
            var at = Screen(o.At);
            switch (o.What)
            {
                case What.Shell when Vector2.Distance(o.At, body) < (glow > 0 ? 44 : 27):
                    o.Gone = true;
                    shells++;
                    points += glow > 0 ? 2 : 1;
                    Fx.Burst(BitShape.Star, at, 4, 80, Vg.Col(255, 206, 190), 3, 120, 0.5f);
                    H.Note(shells % 8);
                    break;
                case What.Star when Vector2.Distance(o.At, body) < 32:
                    o.Gone = true;
                    Add(3, at, string.Empty, Vg.Col(255, 230, 120));
                    Fx.Burst(BitShape.Star, at, 12, 130, Vg.Col(255, 226, 110), 4, 120, 0.8f);
                    H.Note(8);
                    break;
                case What.Jelly when MathF.Abs(o.At.X - pos.X) < 17 && pos.Y - o.At.Y is > -24 and < 15 && glow <= 0 && hurt <= 0:
                    // De un toque, a rodar: brillando se pasa por encima.
                    hurt = 1.3f;
                    combo = 0;
                    vel *= 0.45f;
                    Fx.Shake(0.3f, 5);
                    Fx.Say(at + new Vector2(0, -40), T("surf.ouch"), Vg.Col(255, 176, 200), 1.15f, 0.9f);
                    H.Sound(SoundCue.Cranky);
                    break;
                case What.Buoy when pos.X >= o.At.X:
                    o.Gone = true;
                    buoys++;
                    Add(2, new Vector2(at.X, Screen(pos).Y - 60), T("surf.buoy"), Vg.Col(190, 240, 255));
                    H.Sound(SoundCue.Coin);
                    break;
            }
        }
    }

    private void Add(int n, Vector2 at, string text, uint col)
    {
        points += n;
        Fx.Say(at, text.Length == 0 ? "+" + n : text + " +" + n, col, 1.15f, 0.9f);
    }

    private void End()
    {
        Outcome = new GameOutcome(points, GameStars.Pay(Math.Max(0, points - 20) * 0.9f, 44, 0.1f), 10 + Math.Min(8, bestCombo), T("surf.end"), T("surf.score", points));
        Outcome.Facts.Add(T("surf.facts", shells, bestCombo));
        Outcome.Facts.Add(T("surf.far", (int)(pos.X / 10), longest.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture)));
        Fx.Party(W, 50);
    }

    public override void After(float dt)
    {
        clock += dt;
        Move(dt, false);
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => GardenPainter.FatStar(v, 0, 0, 11, Vg.Col(255, 220, 100)), points.ToString()));
        parts.Add(new HudPart(v => ScenePainter.Pickup(v.At(new Vector2(0, 9), 0, 1.05f), "shell", 0), shells.ToString()));
        parts.Add(new HudPart(v => ScenePainter.WaveMark(v), "x" + combo, combo >= 2 ? Vg.Col(255, 226, 120) : 0));
    }

    // ---------------- Dibujo ----------------

    private float ShoreY => H.Low - 62;

    private Vector2 Screen(Vector2 p) => new((W * 0.27f) + p.X - pos.X, ShoreY - (p.Y - camY));

    private Vector2 Spot => Screen(pos);

    public override void Draw(Vg v, float t)
    {
        Sky(v, W, ShoreY - 96 + (camY * 0.35f), t, pos.X);
        var scroll = pos.X;

        GameArt.Grad(v, -12, ShoreY - 96 + (camY * 0.35f), W + 12, 350, Vg.Col(150, 212, 232), Vg.Col(92, 172, 214));
        for (var i = 0; i < 9; i++)
        {
            var x = ((((i * W * 0.13f) - (scroll * 0.12f)) % (W + 60)) + W + 60) % (W + 60) - 30;
            v.Line(x, ShoreY - 88 + (camY * 0.35f) + (i % 3 * 6), x + 16 + (i % 2 * 12), ShoreY - 88 + (camY * 0.35f) + (i % 3 * 6), Vg.Col(255, 255, 255, 150), 1.6f);
        }

        // Olas de detrás, cada una a su paso.
        GameArt.Ground(v, W, x => ShoreY - 60 + (camY * 0.5f) + (MathF.Sin((x + (scroll * 0.3f)) * 0.021f) * 13), 350, Vg.Col(92, 172, 214), Vg.Col(196, 234, 246), 2);
        GameArt.Ground(v, W, x => ShoreY - 34 + (camY * 0.7f) + (MathF.Sin(((x + (scroll * 0.55f)) * 0.026f) + 2) * 15), 350, Vg.Col(68, 152, 204), Vg.Col(178, 226, 244), 2.2f);

        Trail(v);
        foreach (var o in things)
        {
            var at = Screen(o.At);
            if (o.Gone || o.What == What.Buoy || at.X < -40 || at.X > W + 40)
                continue;
            Item(v, o, at, t);
        }

        foreach (var o in things)
        {
            if (o.What == What.Buoy && Screen(o.At).X is > -40 && Screen(o.At).X < W + 40)
                Buoy(v.At(new Vector2(Screen(o.At).X, ShoreY - Height(o.At.X) + camY + 6), MathF.Sin((t * 1.6f) + o.Seed) * 0.08f), t);
        }

        Rider(v.At(Spot, tilt), H.Look, t);

        // La ola por la que se va, con su espuma y sus vetas de luz.
        float Crest(float x) => ShoreY + camY - Height(x - (W * 0.27f) + pos.X);
        GameArt.Ground(v, W, x => Crest(x) + 1, 350, Vg.Col(48, 158, 200), Craft.White, 5);
        GameArt.Ground(v, W, x => Crest(x) + 7 + (MathF.Sin((x + scroll) * 0.09f) * 1.6f), 350, Vg.Col(42, 140, 190), Vg.Col(150, 224, 240), 1.8f);
        GameArt.Ground(v, W, x => (Crest(x) * 0.8f) + ((ShoreY + camY) * 0.2f) + 30 + (MathF.Sin((x + scroll) * 0.05f) * 2.4f), 350, Vg.Col(34, 118, 172), Vg.Col(74, 168, 208), 1.6f);
        GameArt.Ground(v, W, x => (Crest(x) * 0.5f) + ((ShoreY + camY) * 0.5f) + 66, 350, Vg.Col(28, 98, 152));
        for (var i = 0; i < (W / 34) + 2; i++)
        {
            var x = (i * 34) - (scroll % 34);
            var n = (int)MathF.Floor((scroll + x) / 34);
            var y = Crest(x) + 14 + (ScenePainter.Rnd(n, 91) * 26);
            v.Curve(x - 7, y, x, y - 3 + ((Crest(x + 8) - Crest(x - 8)) * 0.3f), x + 8, y + (Crest(x + 8) - Crest(x - 8)), Vg.Col(196, 240, 250, 120), 1.7f);
            v.Circle(x + 12, Crest(x + 12) + 4 + (ScenePainter.Rnd(n, 92) * 5), 1.4f + ScenePainter.Rnd(n, 93), Vg.Col(255, 255, 255, 210));
        }
    }

    /// <summary>El cielo de la playa, con su sol, sus nubes y sus islas al fondo.</summary>
    private static void Sky(Vg v, float w, float sea, float t, float scroll)
    {
        GameArt.Grad(v, -12, -20, w + 12, sea, Vg.Col(98, 188, 238), Vg.Col(236, 246, 226));
        var sun = new Vector2(w * 0.8f, 74);
        v.Soft(sun.X, sun.Y, 90, 90, Vg.Col(255, 244, 190), 0.7f, 0.1f);
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 12) + (t * 0.08f));
            v.Line(sun.X + (c * 27), sun.Y + (s * 27), sun.X + (c * (i % 2 == 0 ? 38 : 33)), sun.Y + (s * (i % 2 == 0 ? 38 : 33)), Vg.Col(255, 232, 140, 220), 3);
        }

        v.Circle(sun.X, sun.Y, 21, Vg.Col(255, 226, 116), Vg.Col(240, 184, 84), 1.8f);
        v.Arc(sun.X, sun.Y, 15, 15, 3.4f, 4.6f, Vg.Col(255, 250, 214), 2.6f);
        for (var i = 0; i < 4; i++)
        {
            var x = ((((i * w * 0.31f) - (scroll * 0.05f) - (t * 4)) % (w + 160)) + w + 160) % (w + 160) - 80;
            GameArt.Cloud(v, x, 58 + (i % 2 * 38), 0.9f + (i % 3 * 0.24f), Craft.White, Vg.Col(206, 226, 242), Vg.Col(150, 186, 214));
        }

        for (var i = 0; i < 4; i++)
        {
            var x = ((((i * 131) + (t * 24) - (scroll * 0.04f)) % (w + 60)) + w + 60) % (w + 60) - 30;
            var y = 100 + (MathF.Sin((t * 0.8f) + (i * 2)) * 14) - (i * 9);
            var flap = MathF.Sin((t * 6) + (i * 2)) * 3;
            v.Curve(x - 9, y - flap, x - 4, y - 5, x, y, Vg.Col(84, 96, 130), 2);
            v.Curve(x, y, x + 4, y - 5, x + 9, y - flap, Vg.Col(84, 96, 130), 2);
        }

        // Las islas: palmeras, su arena y su sombra en el agua.
        for (var i = 0; i < 2; i++)
        {
            var x = ((((i * w * 0.62f) + 120 - (scroll * 0.08f)) % (w + 220)) + w + 220) % (w + 220) - 110;
            var m = v.At(new Vector2(x, sea + 4), 0, i == 0 ? 1 : 0.76f);
            m.Fan(new Vector2(0, 0), Craft.Soft(new(-62, 4), new(-40, -12), new(-12, -30), new(14, -26), new(38, -10), new(62, 4)), Vg.Col(120, 182, 142), Vg.Col(76, 132, 120), 1.6f);
            m.Fan(new Vector2(0, 2), Craft.Soft(new(-70, 6), new(-46, -4), new(0, -1), new(46, -4), new(70, 6)), Vg.Col(246, 224, 170), Vg.Col(190, 160, 116), 1.4f);
            foreach (var (px, h, lean) in new[] { (-14f, 34f, -8f), (12f, 42f, 9f) })
            {
                m.Curve(px, -14, px, -14 - (h * 0.6f), px + lean, -14 - h, Vg.Col(120, 88, 72), 3.4f);
                for (var k = 0; k < 6; k++)
                {
                    var a = -2.9f + (k * 0.53f) + (MathF.Sin((t * 1.4f) + k) * 0.05f);
                    var (s, c) = MathF.SinCos(a);
                    m.Curve(px + lean, -14 - h, px + lean + (c * 12), -18 - h + (s * 8), px + lean + (c * 19), -10 - h + (s * 8), k % 2 == 0 ? Vg.Col(76, 150, 104) : Vg.Col(98, 172, 112), 3.4f);
                }
            }
        }
    }

    private void Trail(Vg v)
    {
        for (var i = 1; i < trail.Count; i++)
        {
            var (a, b) = (Screen(trail[i - 1]), Screen(trail[i]));
            var k = i / (float)trail.Count;
            if (glow <= 0)
            {
                v.Line(a.X, a.Y - 2, b.X, b.Y - 2, Vg.Col(255, 255, 255, (int)(170 * k)), 1 + (3 * k));
                continue;
            }

            for (var c = 0; c < Rainbow.Length; c++)
                v.Line(a.X, a.Y - 4 - (c * 4), b.X, b.Y - 4 - (c * 4), Vg.Col(Rainbow[c].R, Rainbow[c].G, Rainbow[c].B, (int)(230 * k)), 4.2f);
        }
    }

    /// <summary>El moogle en su tabla. El origen, donde la tabla toca el agua; la proa, hacia la derecha.</summary>
    private void Rider(Vg v, MogLook look, float t)
    {
        if (glow > 0)
            v.Soft(0, -26, 54, 48, Vg.Hsv(t * 0.5f, 0.35f, 1), 0.7f, 0.15f);
        Plank(v);
        var p = MogPose.Neutral;
        var cheer = !grounded && air > 0.3f;
        p.Squash = crouch * 0.13f;
        p.Dip = crouch * 4;
        p.Wing = grounded ? MathF.Sin(t * 5) * 0.2f : MathF.Sin(t * 22) * 0.5f;
        p.Sway = MathF.Sin(t * 5) * 0.5f;
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-33, cheer ? -74 : -44 - (crouch * -10) + (MathF.Sin(t * 6) * 3));
        p.HandR = new Vector2(33, cheer ? -78 : -40 + (crouch * 10) - (MathF.Sin(t * 6) * 3));
        p.Eyes = hurt > 0 ? Eyes.Dizzy : cheer || glow > 0 ? Eyes.Happy : Eyes.Open;
        p.Mouth = hurt > 0 ? Mouth.Flat : cheer || glow > 0 ? Mouth.Open : Mouth.Smile;
        p.LookX = 0.7f;
        p.HeadTilt = -tilt * 0.35f;
        GameArt.Mog(v, -2, -4, 0.52f, look, p, t, shadow: false);
    }

    private static void Plank(Vg v)
    {
        var b = v.At(new Vector2(-29, -1), MathF.PI / 2);
        b.Stretch *= new Vector2(0.42f, 1);
        ScenePainter.Board(b, 60, Vg.Col(255, 196, 92), Vg.Col(236, 92, 104), 0);
        v.Tri(-24, 2, -15, 2, -23, 9, Vg.Col(236, 92, 104), Craft.L, 1.4f);
    }

    private static void Item(Vg v, Thing o, Vector2 at, float t)
    {
        var bob = MathF.Sin((t * 3) + o.Seed) * 2;
        switch (o.What)
        {
            case What.Shell:
                v.Soft(at.X, at.Y + bob, 14, 14, Vg.Col(255, 236, 220), 0.5f, 0.1f);
                ScenePainter.Pickup(v.At(at + new Vector2(0, 8 + bob), MathF.Sin((t * 2) + o.Seed) * 0.15f, 0.95f), "shell", 0);
                break;
            case What.Star:
                v.Soft(at.X, at.Y + bob, 24, 24, Vg.Col(255, 240, 150), 0.8f, 0.1f);
                GardenPainter.FatStar(v.At(at + new Vector2(0, bob), MathF.Sin(t * 2) * 0.2f), 0, 0, 12, Vg.Col(255, 220, 96));
                break;
            default:
                Jelly(v.At(at + new Vector2(0, -7 + bob)), t + o.Seed);
                break;
        }
    }

    /// <summary>Una medusa con malas pulgas.</summary>
    private static void Jelly(Vg v, float t)
    {
        var col = Vg.Col(222, 136, 214);
        var line = ScenePainter.Ink(col);
        var k = MathF.Sin(t * 3);
        for (var i = -2; i <= 2; i++)
            v.Curve(i * 4.6f, 0, (i * 5) + (MathF.Sin((t * 4) + i) * 3), 7, (i * 4.4f) - (MathF.Sin((t * 4) + i) * 3), 14 + (MathF.Abs(i) % 2 * 3), i % 2 == 0 ? col : Vg.Lighten(col, 0.3f), 2.6f);
        v.Fan(new Vector2(0, -5), Craft.Soft(new(-15 - k, 2), new(-13, -10), new(0, -18 + k), new(13, -10), new(15 + k, 2), new(7, 0), new(0, 3), new(-7, 0)), col, line, 1.8f);
        v.Curve(-9, -6, -7, -13, 0, -14, Vg.Col(255, 226, 250, 200), 2);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Ellipse(s * 5, -5, 2.6f, 3, Craft.White);
            v.Circle((s * 5) - 0.6f, -4.4f, 1.5f, line);
            v.Line(s * 2.4f, -8.6f, s * 7.6f, -10.4f, line, 1.6f);
        }

        v.Curve(-2.4f, -0.4f, 0, -2.2f, 2.4f, -0.4f, line, 1.3f);
    }

    private static void Buoy(Vg v, float t)
    {
        var red = Vg.Col(238, 92, 92);
        v.Fan(new Vector2(0, -8), Craft.Soft(new(-13, 6), new(-10, -10), new(-5, -24), new(5, -24), new(10, -10), new(13, 6)), red, Craft.L, 1.9f);
        v.Poly(new Vector2[] { new(-11, -7), new(11, -7), new(8.4f, -15), new(-8.4f, -15) }, Craft.White);
        v.Line(0, -24, 0, -44, Craft.L, 3);
        var wave = MathF.Sin(t * 5) * 2;
        v.Poly(new Vector2[] { new(1, -44), new(19, -40 + wave), new(1, -33) }, Craft.Gold, Craft.L, 1.5f);
        v.Circle(0, -45, 2.6f, Craft.Gold, Craft.L, 1.2f);
        v.Curve(-8, 2, -7, -10, -3.6f, -20, Vg.Col(255, 255, 255, 150), 2);
    }

    // ---------------- La portada ----------------

    public static void Banner(Vg v, float w, MogLook look, bool lit, float t)
    {
        var go = t * (lit ? 110 : 55);
        var s = v.At(Vector2.Zero, 0, 0.5f);
        Sky(s, w * 2, 104, t, go);
        GameArt.Ground(v, w, x => 58 + (MathF.Sin((x + (go * 0.4f)) * 0.05f) * 6), 104, Vg.Col(92, 172, 214), Vg.Col(196, 234, 246), 1.6f);
        float Wave(float x) => 72 - (MathF.Sin((x + go) * 0.036f) * 11);
        var at = new Vector2(w * 0.42f, 0);
        var jump = lit ? Math.Max(0, MathF.Sin(t * 2.2f)) * 13 : 0;
        at.Y = Wave(at.X) - jump;
        var lean = MathF.Atan((Wave(at.X + 6) - Wave(at.X - 6)) / 12) * 0.8f;
        var m = v.At(at, lean, 0.62f);
        Plank(m);
        var p = lit ? GameArt.Cheer(t) : GameArt.Idle(t);
        p.Jump = 0;
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-33, lit ? -76 : -46);
        p.HandR = new Vector2(33, lit ? -76 : -42);
        p.LookX = 0.6f;
        GameArt.Mog(m, -2, -4, 0.56f, look, p, t, shadow: false);
        for (var i = 0; i < 3; i++)
        {
            var x = ((((i * 26) + (w * 0.9f) - go) % (w + 80)) + w + 80) % (w + 80) - 20;
            ScenePainter.Pickup(v.At(new Vector2(x, Wave(x) - 6), 0, 0.7f), "shell", 0);
        }

        GameArt.Ground(v, w, x => Wave(x) + 1, 104, Vg.Col(48, 158, 200), Craft.White, 3.4f);
        GameArt.Ground(v, w, x => Wave(x) + 10 + (MathF.Sin((x + go) * 0.1f) * 1.4f), 104, Vg.Col(36, 126, 178), Vg.Col(120, 206, 232), 1.4f);
    }
}
