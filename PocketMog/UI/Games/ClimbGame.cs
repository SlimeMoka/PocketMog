using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// A la copa: el moogle rebota solo de rama en rama y con el ratón se lleva a los lados. Las setas lanzan más, las hojas secas se rompen,
/// los columpios se mueven y los escarabajos pinchan (salvo si se les cae encima). Con un clic, aleteo de emergencia.
/// </summary>
internal sealed class ClimbGame : SoloGame
{
    private const float Gravity = 640, Bounce = 338, Spring = 545, MostFlaps = 3;

    private readonly List<Step> steps = new();
    private readonly List<Bit> bits = new();
    private readonly List<Bug> bugs = new();
    private float goal;
    private Vector2 pos = new(0, 20);
    private Vector2 vel = new(0, Bounce);
    private float cam;
    private float clock;
    private float land;
    private float hurt;
    private float saved;
    private float built;
    private float lastX;
    private float done;
    private float best;
    private int lives = 3;
    private int flaps = 2;
    private int acorns;
    private int points;
    private int popped;
    private bool top;

    public ClimbGame(GameHost host)
        : base(host)
    {
        goal = host.By(1700f, 2200f, 2700f);
        steps.Add(new Step { At = new Vector2(0, 0), Half = 90, Kind = Kind.Branch });
        built = 0;
        Build(700);
    }

    private enum Kind
    {
        Branch,
        Mushroom,
        Leaf,
        Swing,
        Nest,
    }

    private sealed class Step
    {
        public Vector2 At;
        public Kind Kind;
        public float Half = 27;
        public float Phase;
        public float Dent;
        public float Broken = -1;
        public float Base;
    }

    private sealed class Bit
    {
        public Vector2 At;
        public int What;
        public bool Gone;
    }

    private sealed class Bug
    {
        public Vector2 At;
        public float Base;
        public float Wide;
        public float Phase;
        public float Dead = -1;
    }

    public override float Left => 1 - Math.Clamp(best / goal, 0, 1);

    public override string Hint => saved > 0 ? T("climb.saved") : T("climb.hint");

    /// <summary>Media anchura de la copa por donde se sube.</summary>
    private float Half => Math.Min(168, (W / 2) - 34);

    /// <summary>Lo que ve un jugador, para las pruebas: su sitio en la escena, si cae, cuánto cae al centro la mejor rama y si hay peligro.</summary>
    public (Vector2 At, float Vy, float Aim, bool Danger, int Flaps) Look
    {
        get
        {
            var reach = pos.Y + (vel.Y > 0 ? vel.Y * vel.Y / (2 * Gravity) : 0);
            var pick = steps.Where(s => s.Broken < 0 && s.At.Y < reach - 6 && s.At.Y > cam - 20).OrderByDescending(s => s.At.Y - (MathF.Abs(s.At.X - pos.X) * 0.25f) - (s.Kind == Kind.Leaf ? 12 : 0)).FirstOrDefault();
            var aim = pick?.At.X ?? 0;
            return (Screen(pos), vel.Y, Screen(new Vector2(aim, 0)).X, vel.Y < -120 && (pick == null || MathF.Abs(aim - pos.X) > 60 || pos.Y < cam + 30), flaps);
        }
    }

    // ---------------- El árbol ----------------

    private void Build(float to)
    {
        while (built < to && built < goal)
        {
            var hard = built / goal;
            var gap = Math.Min(71, H.Dice(46, H.By(62f, 68f, 74f)) + (hard * 6));
            built += gap;
            if (built >= goal - 30)
            {
                goal = built;
                steps.Add(new Step { At = new Vector2(0, goal), Half = 74, Kind = Kind.Nest });
                return;
            }

            var x = Math.Clamp(lastX + (H.Dice(50, 128) * (H.Chance(0.5) ? 1 : -1)), -Half + 30, Half - 30);
            if (MathF.Abs(x - lastX) < 40)
                x = lastX + (lastX > 0 ? -84 : 84);
            var roll = H.Rng.NextDouble();
            var kind = built < 160 ? Kind.Branch : roll < 0.11 ? Kind.Mushroom : roll < 0.11 + H.By(0.08, 0.15, 0.22) ? Kind.Leaf : roll < 0.11 + H.By(0.18, 0.3, 0.42) ? Kind.Swing : Kind.Branch;
            var s = new Step { At = new Vector2(x, built), Base = x, Kind = kind, Phase = H.Dice(0, 6), Half = kind == Kind.Mushroom ? 22 : H.By(31f, 27f, 24f) };
            steps.Add(s);

            // Debajo de una hoja que se rompe siempre queda otra rama buena cerca.
            lastX = x;
            if (kind == Kind.Leaf)
            {
                var near = x + (x > 0 ? -82 : 82);
                steps.Add(new Step { At = new Vector2(near, built - 6), Kind = Kind.Branch, Half = 25 });
                lastX = (x + near) / 2;
            }

            if (H.Chance(0.44))
                bits.Add(new Bit { At = new Vector2(x + H.Dice(-12, 12), built + H.Dice(24, 40)), What = 0 });
            else if (kind == Kind.Mushroom)
                for (var i = 0; i < 4; i++)
                    bits.Add(new Bit { At = new Vector2(x, built + 70 + (i * 26)), What = 0 });
            else if (H.Chance(0.1))
                bits.Add(new Bit { At = new Vector2(-x, built + H.Dice(30, 60)), What = 1 });
            else if (H.Chance(0.12))
                bits.Add(new Bit { At = new Vector2(-x * 0.6f, built + H.Dice(30, 60)), What = 2 });
            if (built > 320 && H.Chance(H.By(0.06, 0.12, 0.18)))
                bugs.Add(new Bug { At = new Vector2(0, built + 30), Base = built + 30, Wide = H.Dice(50, Half - 20), Phase = H.Dice(0, 6) });
        }
    }

    // ---------------- Reglas ----------------

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        land = Math.Max(0, land - (dt * 3));
        hurt = Math.Max(0, hurt - dt);
        foreach (var s in steps)
        {
            s.Dent = Math.Max(0, s.Dent - (dt * 4));
            if (s.Broken >= 0)
                s.Broken += dt;
            if (s.Kind == Kind.Swing)
                s.At.X = Math.Clamp(s.Base + (MathF.Sin((clock * 1.2f) + s.Phase) * 46), -Half + 20, Half - 20);
        }

        foreach (var b in bugs)
        {
            b.Phase += dt;
            if (b.Dead >= 0)
                b.Dead += dt;
            else
                b.At = new Vector2(MathF.Sin(b.Phase * 0.9f) * b.Wide, b.Base + (MathF.Sin(b.Phase * 3) * 6));
        }

        if (done > 0)
        {
            done += dt;
            if (done > 1.6f)
                End();
            return;
        }

        var want = input.Inside ? Math.Clamp(input.Mouse.X - (W / 2), -Half, Half) : pos.X;
        vel.X += (Math.Clamp((want - pos.X) * 7, -340, 340) - vel.X) * (1 - MathF.Exp(-dt * 11));
        pos.X = Math.Clamp(pos.X + (vel.X * dt), -Half - 6, Half + 6);
        if (saved > 0)
        {
            Lift(dt);
            return;
        }

        if ((input.Click || input.Space) && flaps > 0)
        {
            flaps--;
            vel.Y = Math.Max(vel.Y, 0) * 0.3f + 305;
            Fx.Burst(BitShape.Feather, Screen(pos) + new Vector2(0, -20), 7, 80, Vg.Col(255, 255, 255), 4, 40, 1);
            H.Sound(SoundCue.Play);
        }

        var before = pos.Y;
        vel.Y -= Gravity * dt;
        pos.Y += vel.Y * dt;
        if (vel.Y < 0)
            Fall(before);
        Touch();
        if (Outcome != null)
            return;
        best = Math.Max(best, pos.Y);
        cam = Math.Max(cam, pos.Y - 104);
        Build(cam + 700);
        steps.RemoveAll(s => s.At.Y < cam - 160 || s.Broken > 0.6f);
        bits.RemoveAll(b => b.Gone || b.At.Y < cam - 120);
        bugs.RemoveAll(b => b.At.Y < cam - 120 || b.Dead > 0.8f);
        if (pos.Y < cam - 50)
            Drop();
    }

    private void Fall(float before)
    {
        foreach (var s in steps.OrderByDescending(s => s.At.Y))
        {
            if (s.Broken >= 0 || before < s.At.Y || pos.Y > s.At.Y || MathF.Abs(pos.X - s.At.X) > s.Half + 9)
                continue;
            pos.Y = s.At.Y;
            s.Dent = 1;
            land = 1;
            if (s.Kind == Kind.Nest)
            {
                Arrive();
                return;
            }

            var at = Screen(pos);
            vel.Y = s.Kind == Kind.Mushroom ? Spring : Bounce;
            switch (s.Kind)
            {
                case Kind.Mushroom:
                    Fx.Say(at + new Vector2(0, -50), T("climb.boing"), Vg.Col(255, 206, 190), 1.15f, 0.7f);
                    Fx.Burst(BitShape.Star, at, 8, 120, Vg.Col(255, 220, 200), 3, 160, 0.6f);
                    H.Note(7);
                    break;
                case Kind.Leaf:
                    s.Broken = 0;
                    Fx.Burst(BitShape.Leaf, at, 9, 100, Vg.Col(232, 160, 80), 5, 120, 1);
                    H.Sound(SoundCue.Clean);
                    break;
                default:
                    Fx.Burst(BitShape.Leaf, at, 2, 50, Vg.Col(140, 196, 104), 4, 120, 0.8f);
                    H.Note((int)(pos.Y / 60) % 6);
                    break;
            }

            return;
        }
    }

    private void Touch()
    {
        var body = pos + new Vector2(0, 22);
        foreach (var b in bits)
        {
            if (b.Gone || Vector2.Distance(b.At, body) > 27)
                continue;
            b.Gone = true;
            var at = Screen(b.At);
            switch (b.What)
            {
                case 0:
                    acorns++;
                    points++;
                    Fx.Burst(BitShape.Star, at, 3, 70, Vg.Col(255, 226, 150), 3, 120, 0.5f);
                    H.Note(4 + (acorns % 5));
                    break;
                case 1:
                    flaps = (int)Math.Min(MostFlaps, flaps + 1);
                    Fx.Say(at, T("climb.feather"), Vg.Col(214, 236, 255), 1.05f, 0.9f);
                    H.Sound(SoundCue.Pet);
                    break;
                default:
                    points += 4;
                    Fx.Say(at, "+4", Vg.Col(255, 230, 120));
                    Fx.Burst(BitShape.Star, at, 12, 120, Vg.Col(255, 226, 110), 4, 120, 0.8f);
                    H.Note(8);
                    break;
            }
        }

        foreach (var b in bugs)
        {
            if (b.Dead >= 0 || hurt > 0 || Vector2.Distance(b.At, body) > 28)
                continue;
            if (vel.Y < 0 && pos.Y > b.At.Y - 4)
            {
                b.Dead = 0;
                popped++;
                points += 3;
                vel.Y = Bounce * 1.1f;
                Fx.Say(Screen(b.At), T("climb.stomp") + " +3", Vg.Col(200, 255, 180), 1.1f, 0.9f);
                H.Sound(SoundCue.Coin);
                continue;
            }

            Hurt(Screen(b.At));
            vel.Y = Math.Min(vel.Y, 60);
        }
    }

    private void Hurt(Vector2 at)
    {
        lives--;
        hurt = 1.4f;
        Fx.Shake(0.3f, 5);
        Fx.Burst(BitShape.Heart, at, 5, 90, Vg.Col(255, 120, 140), 4, 120, 0.8f);
        H.Sound(SoundCue.Cranky);
        if (lives <= 0)
            End();
    }

    /// <summary>Se ha caído: pierde un corazón y una burbuja lo devuelve a la rama más cercana.</summary>
    private void Drop()
    {
        Hurt(new Vector2(Screen(pos).X, H.Low - 20));
        if (lives <= 0)
            return;
        saved = 1.4f;
        pos.Y = cam - 20;
        vel = Vector2.Zero;
    }

    private void Lift(float dt)
    {
        saved -= dt;
        var to = steps.Where(s => s.Broken < 0 && s.Kind is Kind.Branch or Kind.Nest && s.At.Y > cam + 50).OrderBy(s => s.At.Y).FirstOrDefault();
        var aim = to == null ? new Vector2(0, cam + 100) : to.At + new Vector2(0, 34);
        pos += (aim - pos) * (1 - MathF.Exp(-dt * 4.4f));
        if (saved > 0)
            return;
        saved = 0;
        vel = new Vector2(0, 40);
        Fx.Ring(Screen(pos) + new Vector2(0, -20), 34, Vg.Col(200, 236, 255));
    }

    private void Arrive()
    {
        top = true;
        done = 0.01f;
        vel = Vector2.Zero;
        best = goal;
        Fx.Party(W, 80);
        Fx.Say(Screen(pos) + new Vector2(0, -70), T("climb.top"), Vg.Col(255, 236, 140), 1.6f, 1.6f);
        H.Sound(SoundCue.Win);
    }

    private void End()
    {
        points += (int)(best / goal * 20) + (top ? (lives * 3) + 4 : 0);
        Outcome = new GameOutcome(points, GameStars.Pay(points * 0.95f, 44, 0.1f), 8 + (top ? 10 : 3), T(top ? "climb.end" : "climb.fell"), T("climb.score", points)) { Won = top };
        Outcome.Facts.Add(T("climb.facts", (int)(best / 40), (int)(goal / 40), acorns));
        if (popped > 0)
            Outcome.Facts.Add(T("climb.bugs", popped));
    }

    public override void After(float dt) => clock += dt;

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v =>
        {
            for (var i = 0; i < 3; i++)
                GameArt.Life(v.At(new Vector2(-17 + (i * 17), 0), 0, 0.66f), i < lives);
        }, string.Empty, 0, 3.1f));
        parts.Add(new HudPart(v => Acorn(v.At(new Vector2(0, 1), 0, 1.1f)), points.ToString()));
        parts.Add(new HudPart(v => Feather(v.At(Vector2.Zero, 0.5f, 1.1f)), "x" + flaps, flaps == 0 ? Vg.Col(200, 180, 170) : 0));
        parts.Add(new HudPart(v => Pennon(v), $"{(int)(best / 40)}/{(int)(goal / 40)} m"));
    }

    // ---------------- Dibujo ----------------

    private Vector2 Screen(Vector2 p) => new((W / 2) + p.X, H.Low - 22 - (p.Y - cam));

    private static void Acorn(Vg v)
    {
        var nut = Vg.Col(206, 140, 80);
        v.Fan(new Vector2(0, 2), Craft.Soft(new(-6.4f, -2), new(-5.4f, 5), new(0, 10), new(5.4f, 5), new(6.4f, -2)), nut, Craft.L, 1.6f);
        v.Curve(-3.4f, 0, -3.4f, 4, -1, 7, Vg.Col(255, 226, 176, 220), 1.6f);
        v.Fan(new Vector2(0, -4), Craft.Soft(new(-8, -1.6f), new(-6, -8), new(0, -10), new(6, -8), new(8, -1.6f), new(0, 0)), Vg.Col(136, 92, 64), Craft.L, 1.6f);
        v.Line(0, -9, 1.6f, -13, Craft.L, 2.6f);
    }

    private static void Pennon(Vg v)
    {
        v.Line(-6, 12, -6, -12, Craft.L, 4);
        v.Line(-6, 12, -6, -12, Craft.Gold, 2);
        v.Poly(new Vector2[] { new(-4.6f, -12), new(11, -6.6f), new(-4.6f, -1) }, Vg.Col(240, 106, 110), Craft.L, 1.5f);
    }

    private static void Feather(Vg v)
    {
        v.Fan(new Vector2(0, -2), Craft.Soft(new(0, 9), new(-5.4f, 2), new(-4.6f, -7), new(1, -13), new(5, -6), new(4.4f, 3)), Craft.White, Craft.L, 1.5f);
        v.Line(0.4f, 12, 0.8f, -9, Vg.Col(150, 170, 206), 1.5f);
        foreach (var y in stackalloc[] { -4f, 1f, 5f })
        {
            v.Line(0.4f, y + 2, -3.6f, y - 1, Vg.Col(190, 206, 232), 1.1f);
            v.Line(0.4f, y + 2, 3.6f, y - 2, Vg.Col(190, 206, 232), 1.1f);
        }
    }

    /// <summary>El fondo: al principio, el bosque; más arriba, el cielo; y en la copa, las primeras estrellas.</summary>
    private static void Sky(Vg v, float w, float k, float cam, float t)
    {
        var up = k < 0.6f ? Vg.Mix(Vg.Col(104, 184, 178), Vg.Col(104, 178, 240), k / 0.6f) : Vg.Mix(Vg.Col(104, 178, 240), Vg.Col(112, 104, 194), (k - 0.6f) / 0.4f);
        var down = k < 0.6f ? Vg.Mix(Vg.Col(206, 236, 176), Vg.Col(232, 244, 230), k / 0.6f) : Vg.Mix(Vg.Col(232, 244, 230), Vg.Col(255, 190, 160), (k - 0.6f) / 0.4f);
        GameArt.Grad(v, -12, -20, w + 12, 350, up, down);
        for (var i = 0; i < 26 && k > 0.65f; i++)
            v.Star(ScenePainter.Rnd(i, 51) * w, ScenePainter.Rnd(i, 52) * 200, 1.6f + (MathF.Abs(MathF.Sin((t * 2) + i)) * 1.4f), Vg.Col(255, 250, 214, (int)(255 * Math.Min(1, (k - 0.65f) * 5))));

        // Copas de otros árboles, que se van quedando abajo.
        for (var i = 0; i < 9; i++)
        {
            var y = 150 + (i % 3 * 56) + (cam * 0.22f);
            var x = (ScenePainter.Rnd(i, 53) * 60) + (i * w / 8.4f) - 20;
            if (y < 440)
                ScenePainter.DistantTree(v, x, y + 90, 100, 44, Vg.Mix(Vg.Col(126, 190, 140), Vg.Col(168, 214, 186), i % 3 / 2f), i);
        }

        for (var i = 0; i < 6; i++)
        {
            var y = ((i * 97) + (cam * (0.3f + (i % 3 * 0.08f)))) % 470 - 60;
            var x = ((((i * 151) + (t * (5 + i))) % (w + 140)) + w + 140) % (w + 140) - 70;
            if (k > 0.2f)
                GameArt.Cloud(v, x, y, 0.8f + (i % 3 * 0.3f), Vg.Col(255, 255, 255, 235), Vg.Mix(Vg.Col(208, 226, 242), Vg.Col(236, 190, 206), k), Vg.Mix(Vg.Col(156, 190, 218), Vg.Col(176, 140, 190), k));
        }
    }

    private static void Trunk(Vg v, float w, float k, float cam, float t)
    {
        var half = 66 - (k * 26);
        var bark = Vg.Col(158, 112, 80);
        var line = ScenePainter.Ink(bark);
        var c = w / 2;
        v.Rect(c - half - 1.6f, -20, c + half + 1.6f, 350, line);
        GameArt.Side(v, c - half, -20, c, 350, Vg.Darken(bark, 0.16f), Vg.Lighten(bark, 0.1f));
        GameArt.Side(v, c, -20, c + half, 350, Vg.Lighten(bark, 0.1f), Vg.Darken(bark, 0.26f));
        var first = (int)MathF.Floor(cam / 74) - 1;
        for (var n = first; n < first + 7; n++)
        {
            var y = 310 - ((n * 74) - cam);
            for (var j = 0; j < 4; j++)
            {
                var x = c - half + ((j + 0.3f + (ScenePainter.Rnd((n * 5) + j, 54) * 0.5f)) * half / 2);
                v.Curve(x, y, x + ((ScenePainter.Rnd((n * 3) + j, 55) - 0.5f) * 16), y - 26, x + 2, y - 50, Vg.Darken(bark, 0.3f), 2);
                v.Curve(x + 3.4f, y - 4, x + 3.4f + ((ScenePainter.Rnd((n * 3) + j, 55) - 0.5f) * 16), y - 26, x + 5, y - 44, Vg.Lighten(bark, 0.24f), 1.4f);
            }

            var pick = (int)(ScenePainter.Rnd(n, 56) * 5);
            var at = new Vector2(c + ((ScenePainter.Rnd(n, 57) - 0.5f) * half), y - 30);
            if (pick == 0)
            {
                // Una ventanita encendida: aquí vive alguien.
                var m = v.At(at);
                m.Circle(0, 0, 13, Craft.Walnut, Craft.L, 2);
                m.Circle(0, 0, 9, Vg.Col(255, 224, 130), Craft.L, 1.4f);
                m.Line(-9, 0, 9, 0, Craft.Walnut, 2.4f);
                m.Line(0, -9, 0, 9, Craft.Walnut, 2.4f);
                Craft.Wood(m, -13, 11, 13, 16, Craft.Oak, 1.4f, false, 1.4f);
                MogPainter.Blossom(m, -7, 10, 4, Vg.Col(255, 150, 176), Craft.Gold, Craft.L);
                MogPainter.Blossom(m, 7, 10, 4, Vg.Col(196, 170, 240), Craft.Gold, Craft.L);
            }
            else if (pick == 1)
            {
                for (var i = 3; i >= 1; i--)
                    v.Ellipse(at.X, at.Y, i * 4.4f, i * 5.6f, Vg.Darken(bark, i % 2 == 1 ? 0.26f : 0.1f), Vg.Darken(bark, 0.4f), 1.1f);
            }
            else if (pick == 2)
            {
                for (var i = 0; i < 4; i++)
                    v.Ellipse(at.X - 12 + (i * 8), at.Y + (i % 2 * 5), 9, 5, i % 2 == 0 ? Vg.Col(126, 184, 98) : Vg.Col(104, 162, 86));
            }
        }
    }

    private static void Platform(Vg v, Step s, float x, float y, float centre, float t)
    {
        var sink = MathF.Sin(s.Dent * MathF.PI) * 5;
        var side = x < centre ? -1 : 1;
        var h = s.Half;
        switch (s.Kind)
        {
            case Kind.Mushroom:
            {
                var m = v.At(new Vector2(x, y + sink));
                Craft.Round(m, -7, 6, 7, 22, 4, Craft.Linen, Craft.L, 1.8f);
                m.Fan(new Vector2(0, 4), Craft.Soft(new(-h - 2, 8), new(-h + 3, -1 + sink), new(0, -5 + (sink * 1.4f)), new(h - 3, -1 + sink), new(h + 2, 8), new(0, 12)), Vg.Col(236, 98, 92), Craft.L, 2);
                foreach (var (dx, dy, r) in new[] { (-12f, 4f, 3.6f), (1f, 1.4f, 4f), (13f, 5f, 3f) })
                    m.Ellipse(dx, dy + (sink * 0.6f), r, r * 0.7f, Craft.White);
                Branch(v, x, y + 22, centre, 5);
                break;
            }

            case Kind.Leaf:
            {
                var a = s.Broken >= 0 ? Math.Max(0, 1 - (s.Broken * 2)) : 1;
                var m = v.At(new Vector2(x, y + 3 + sink + (Math.Max(0, s.Broken) * 60)), MathF.Sin((t * 1.6f) + s.Phase) * 0.05f);
                var col = Vg.WithAlpha(Vg.Col(232, 158, 78), a);
                m.Fan(Vector2.Zero, Craft.Soft(new(-h - 4, -3), new(-h * 0.4f, -7), new(h * 0.5f, -5), new(h + 6, -1), new(h * 0.4f, 7), new(-h * 0.5f, 6)), col, Vg.WithAlpha(ScenePainter.Ink(col), a), 1.9f);
                m.Curve(-h, -2, 0, 1, h + 3, -1, Vg.WithAlpha(Vg.Col(178, 102, 52), a), 1.8f);
                for (var i = -2; i <= 2; i++)
                    m.Line(i * h * 0.34f, 0, (i * h * 0.34f) + 6, -4.4f, Vg.WithAlpha(Vg.Col(178, 102, 52), a), 1.2f);
                m.Line(-h * 0.2f, 6, 1, 1, Vg.WithAlpha(Craft.L, a * 0.7f), 1.4f);
                break;
            }

            case Kind.Swing:
            {
                // Lo lleva un pájaro por el aire: las cuerdas se juntan en un aro y él lo agarra con las patas.
                var way = MathF.Cos((t * 1.2f) + s.Phase);
                var m = v.At(new Vector2(x, y + sink));
                var ring = new Vector2(way * 3, -39 + (MathF.Sin((t * 9) + s.Phase) * 1.4f));
                Carrier(m.At(ring, 0, 0.9f), way, t + s.Phase, s.Dent);
                foreach (var d in stackalloc[] { -1, 1 })
                {
                    m.Line(d * (h - 5), 2, ring.X + (d * 2), ring.Y + 4, Craft.L, 3.6f);
                    m.Line(d * (h - 5), 2, ring.X + (d * 2), ring.Y + 4, Vg.Col(236, 210, 158), 1.9f);
                    m.Circle(d * (h - 5), 2, 3.1f, Vg.Col(222, 190, 134), Craft.L, 1.3f);
                }

                m.Circle(ring.X, ring.Y + 1, 4.6f, 0, Craft.L, 3.8f);
                m.Circle(ring.X, ring.Y + 1, 4.6f, 0, Craft.Gold, 2);
                Craft.Wood(m, -h, -1, h, 7, Vg.Col(222, 160, 98), 2.4f, false, 1.8f);
                for (var i = 0; i < 4; i++)
                    MogPainter.Leaf(m.At(new Vector2(-h + 6 + (i * (h - 6) * 0.66f), 7), 2.7f + (i * 0.3f)), new Vector2(0, -10), 4, Vg.Col(136, 194, 104), Vg.Col(78, 130, 70));
                break;
            }

            case Kind.Nest:
            {
                var m = v.At(new Vector2(x, y));
                Craft.Wood(m, -h, 0, h, 11, Craft.Oak, 2.4f, false, 2);
                for (var i = 0; i < 9; i++)
                    m.Line(-h + 6 + (i * h * 0.236f), 1, -h + 6 + (i * h * 0.236f), 10, Craft.Walnut, 1.6f);
                foreach (var d in stackalloc[] { -1, 1 })
                {
                    Craft.Wood(m, (d * (h - 6)) - 3, -34, (d * (h - 6)) + 3, 2, Craft.Walnut, 1.4f, true, 1.6f);
                    m.Circle(d * (h - 6), -40, 7, Vg.Col(255, 224, 130), Craft.L, 1.7f);
                    m.Soft(d * (h - 6), -40, 20, 20, Vg.Col(255, 230, 140), 0.6f, 0.1f);
                }

                m.Line(h - 26, 0, h - 26, -78, Craft.L, 4.4f);
                m.Line(h - 26, 0, h - 26, -78, Craft.Gold, 2.4f);
                var wave = MathF.Sin(t * 4) * 3;
                m.Fan(new Vector2(h - 42, -66), Craft.Soft(new(h - 27, -78), new(h - 42, -76 + wave), new(h - 62, -78 - wave), new(h - 60, -56 - wave), new(h - 42, -55 + wave), new(h - 27, -57)), Vg.Col(240, 106, 110), Craft.L, 1.8f);
                m.Heart(h - 44, -66, 6, Craft.White);
                break;
            }

            default:
                Branch(v, x, y + sink, centre, 9);
                var b = v.At(new Vector2(x, y + sink));
                Craft.Round(b, -h, -1, h, 10, 5, Vg.Col(150, 104, 74), Craft.L, 1.9f);
                b.Line(-h + 5, 1.6f, h - 5, 1.6f, Vg.Col(206, 158, 112), 2);
                for (var i = 0; i < 5; i++)
                {
                    var k = (i - 2) / 2f;
                    MogPainter.Leaf(b.At(new Vector2(k * h, 8 + (i % 2)), MathF.PI + (k * -0.9f) + (MathF.Sin((t * 1.5f) + i + s.Phase) * 0.06f)), new Vector2(0, -15), 6, i % 2 == 0 ? Vg.Col(126, 186, 96) : Vg.Col(150, 204, 110), Vg.Col(70, 122, 66));
                }

                MogPainter.Leaf(b.At(new Vector2(side * (h - 2), 2), side * 1.1f), new Vector2(0, -16), 6, Vg.Col(160, 212, 116), Vg.Col(70, 122, 66));
                break;
        }
    }

    /// <summary>De dónde sale: del tronco, adelgazando.</summary>
    private static void Branch(Vg v, float x, float y, float centre, float thick)
    {
        if (MathF.Abs(x - centre) < 40)
            return;
        var from = centre + (x < centre ? -34 : 34);
        v.Curve(from, y + 26, (from + x) / 2, y + 20, x, y + 5, Craft.L, thick + 3);
        v.Curve(from, y + 26, (from + x) / 2, y + 20, x, y + 5, Vg.Col(146, 102, 72), thick);
        v.Curve(from, y + 24, (from + x) / 2, y + 18, x, y + 3, Vg.Col(188, 140, 100), thick * 0.24f);
    }

    /// <summary>Escarabajo volador con cara de mal genio.</summary>
    private static void Beetle(Vg v, float t, float dead)
    {
        var a = dead >= 0 ? Math.Max(0, 1 - (dead * 1.3f)) : 1;
        var col = Vg.WithAlpha(Vg.Col(112, 124, 214), a);
        var ink = Vg.WithAlpha(Craft.L, a);
        var flap = MathF.Sin(t * 34) * 0.4f;
        foreach (var s in stackalloc[] { -1, 1 })
            v.At(new Vector2(s * 6, -7), s * (0.9f + flap)).Ellipse(0, -9, 5, 11, Vg.WithAlpha(Vg.Col(224, 240, 255, 190), a), Vg.WithAlpha(Vg.Col(120, 140, 190), a), 1.2f);
        v.Ellipse(0, 1, 14, 10.4f, col, ink, 1.9f);
        v.Line(0, -9, 0, 11, Vg.WithAlpha(Vg.Col(66, 74, 150), a), 1.8f);
        foreach (var (x, y) in new[] { (-7f, 2f), (7f, 2f), (-4f, 7f), (4f, 7f) })
            v.Circle(x, y, 1.8f, Vg.WithAlpha(Vg.Col(178, 190, 255), a));
        v.Curve(-9, -3, -7, -7, -2, -7.4f, Vg.WithAlpha(Vg.Col(220, 226, 255), a), 1.8f);
        v.Fan(new Vector2(0, -7), Craft.Soft(new(-8, -5), new(-5, -13), new(0, -14.6f), new(5, -13), new(8, -5), new(0, -2.4f)), Vg.WithAlpha(Vg.Col(76, 78, 122), a), ink, 1.7f);
        v.Curve(0, -14, 1, -21, 5, -23, ink, 3);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Circle(s * 3.4f, -8, 2.4f, Vg.WithAlpha(Craft.White, a));
            v.Circle(s * 3.1f, -7.6f, 1.2f, ink);
            v.Line(s * 1.2f, -11.4f, s * 6, -10, ink, 1.4f);
        }
    }

    public override void Draw(Vg v, float t)
    {
        var k = Math.Clamp(cam / goal, 0, 1);
        Sky(v, W, k, cam, t);
        Trunk(v, W, k, cam, t);

        // El suelo, mientras se ve.
        var ground = Screen(Vector2.Zero).Y + 4;
        foreach (var s in steps.OrderBy(s => s.At.Y))
        {
            var at = Screen(s.At);
            if (at.Y is < -110 or > 380)
                continue;
            if (s.At.Y <= 0)
            {
                GameArt.Ground(v, W, x => ground + (MathF.Sin(x * 0.03f) * 2) + (s.Dent * 2), 350, Vg.Col(124, 190, 98), Vg.Col(76, 134, 72), 2.2f);
                for (var i = 0; i < W / 22; i++)
                    GameArt.Tuft(v, i * 22, ground + 4, 9, Vg.Col(88, 156, 78), t);
                continue;
            }

            Platform(v, s, at.X, at.Y, W / 2, t);
        }

        foreach (var b in bits)
        {
            if (b.Gone)
                continue;
            var at = Screen(b.At) + new Vector2(0, MathF.Sin((t * 3) + b.At.Y) * 2);
            v.Soft(at.X, at.Y, 16, 16, b.What == 1 ? Vg.Col(214, 236, 255) : Vg.Col(255, 240, 170), 0.6f, 0.1f);
            if (b.What == 0)
                Acorn(v.At(at, 0.2f, 0.9f));
            else if (b.What == 1)
                Feather(v.At(at, 0.4f, 1.1f));
            else
                GardenPainter.FatStar(v, at.X, at.Y, 12, Vg.Col(255, 220, 96));
        }

        foreach (var b in bugs)
        {
            var at = Screen(b.At) + new Vector2(0, b.Dead > 0 ? b.Dead * b.Dead * 260 : 0);
            Beetle(v.At(at, b.Dead > 0 ? b.Dead * 8 : MathF.Cos(b.Phase * 0.9f) * 0.2f), t, b.Dead);
        }

        Mog(v, t);

        // Hojas de la copa por delante, en los bordes.
        for (var i = 0; i < 8; i++)
        {
            var left = i % 2 == 0;
            var y = ((((i * 61) + (cam * 1.12f)) % 440) + 440) % 440 - 50;
            var x = left ? -6f : W + 6;
            var sway = MathF.Sin((t * 1.1f) + i) * 0.06f;
            var m = v.At(new Vector2(x, y), (left ? 1.2f : -1.2f) + sway, 1.5f);
            for (var j = -2; j <= 2; j++)
                MogPainter.Leaf(m.At(Vector2.Zero, j * 0.42f), new Vector2(0, -26 + (Math.Abs(j) * 4)), 8, j % 2 == 0 ? Vg.Col(94, 156, 84) : Vg.Col(116, 176, 94), Vg.Col(52, 98, 58));
        }
    }

    private void Mog(Vg v, float t)
    {
        var at = Screen(pos);
        var p = MogPose.Neutral;
        if (done > 0)
        {
            p = GameArt.Cheer(t);
        }
        else
        {
            var rise = Math.Clamp(vel.Y / Bounce, -1, 1);
            p.Squash = land > 0 ? 0.16f * land : -0.05f * MathF.Abs(rise);
            p.Wing = MathF.Sin(t * (vel.Y > 0 ? 24 : 12)) * 0.5f;
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-30, -48 - (rise * 26));
            p.HandR = new Vector2(30, -48 - (rise * 26));
            p.Tilt = Math.Clamp(vel.X * 0.0007f, -0.24f, 0.24f);
            p.LookY = rise > 0 ? -0.6f : 0.4f;
            p.LookX = Math.Clamp(vel.X * 0.005f, -1, 1);
            p.Eyes = hurt > 0.5f ? Eyes.Tight : vel.Y > 380 ? Eyes.Happy : vel.Y < -260 ? Eyes.Wide : Eyes.Open;
            p.Mouth = vel.Y > 380 || vel.Y < -260 ? Mouth.Open : Mouth.Smile;
        }

        if (hurt > 0 && saved <= 0 && MathF.Sin(t * 30) > 0.4f && Outcome == null)
            return;
        GameArt.Mog(v, at.X, at.Y, 0.52f, H.Look, p, t, vel.X < -20, false);
        if (saved > 0)
            GameArt.Bubble(v.At(at + new Vector2(0, -22)), 36, t);
    }

    /// <summary>El pájaro que lleva el columpio, sujeto al aro (0, 0). Mira hacia donde va; con el moogle encima, aletea con todas sus fuerzas.</summary>
    private static void Carrier(Vg v, float way, float t, float load)
    {
        // Se da la vuelta poco a poco al cambiar de lado.
        var dir = Math.Clamp(way * 5, -1, 1);
        if (MathF.Abs(dir) < 0.35f)
            dir = dir < 0 ? -0.35f : 0.35f;
        var b = v.At(new Vector2(0, -17 - (MathF.Sin(t * 9) * 1.2f)), MathF.Abs(way) * 0.07f * MathF.Sign(way));
        b.Stretch *= new Vector2(dir, 1);
        var (blue, deep, cream, beak) = (Vg.Col(104, 168, 226), Vg.Col(70, 126, 192), Vg.Col(255, 244, 222), Vg.Col(250, 180, 84));
        var ink = ScenePainter.Ink(blue);
        var beat = MathF.Sin(t * (load > 0.05f ? 26 : 15));

        // Ala de detrás y cola.
        Wing(b.At(new Vector2(3, -7), 0.16f), beat * 0.9f, Vg.Darken(deep, 0.1f), ink, 0.86f);
        foreach (var (turn, len) in new[] { (0.34f, 17f), (0.12f, 20f), (-0.1f, 17f) })
        {
            var q = b.At(new Vector2(-10, 1), turn - (beat * 0.05f));
            q.Fan(new Vector2(-6, 0), Craft.Soft(new(2, -3), new(-len * 0.6f, -4), new(-len, -1.6f), new(-len, 2), new(-len * 0.6f, 3.6f), new(2, 3)), deep, ink, 1.5f);
            q.Line(-3, 0, -len + 4, 0.2f, Vg.WithAlpha(ink, 0.5f), 1);
        }

        // Patas, agarradas al aro.
        foreach (var x in stackalloc[] { -2.6f, 2.8f })
        {
            b.Line(x, 8, x * 0.9f, 15, ScenePainter.Ink(beak), 3.4f);
            b.Line(x, 8, x * 0.9f, 15, beak, 1.8f);
            for (var i = -1; i <= 1; i++)
                b.Curve(x * 0.9f, 14.4f, (x * 0.9f) + (i * 2.4f), 15, (x * 0.9f) + (i * 1.9f), 18.4f, beak, 1.7f);
        }

        // Cuerpo redondito con la tripa clara.
        b.Fan(new Vector2(0, 0), Craft.Soft(new(-13, -1), new(-8, -9), new(3, -11.5f), new(12, -6), new(13.5f, 2), new(7, 9.4f), new(-4, 9.6f), new(-11, 5)), blue, ink, 1.9f);
        b.Fan(new Vector2(4, 4), Craft.Soft(new(-5, 6.4f), new(0, 1), new(8, -1.6f), new(12, 1.4f), new(7, 8), new(0, 8.6f)), cream);
        foreach (var (x, y) in new[] { (1f, 4.4f), (5f, 3f), (4f, 6.4f) })
            b.Curve(x - 1.6f, y, x, y + 1.8f, x + 1.6f, y, Vg.Col(232, 206, 170), 1.1f);

        // Cabeza, con su cresta.
        var h = b.At(new Vector2(11, -11), (MathF.Sin(t * 2.3f) * 0.06f) + (load * 0.12f));
        foreach (var (x, y, turn) in new[] { (-4f, -7.4f, -0.5f), (-1.4f, -8.6f, -0.16f), (1.6f, -8.4f, 0.16f) })
            h.At(new Vector2(x, y), turn + (beat * 0.08f)).Fan(new Vector2(0, -3), Craft.Soft(new(-1.8f, 1), new(-1.6f, -4), new(0, -7.4f), new(1.6f, -4), new(1.8f, 1)), deep, ink, 1.2f);
        h.Circle(0, 0, 9.4f, blue, ink, 1.8f);
        h.Ellipse(3.4f, 3, 5.4f, 4.6f, cream);
        h.Ellipse(-3.4f, -4.8f, 3.6f, 1.8f, Vg.WithAlpha(Craft.White, 0.34f));
        h.Fan(new Vector2(10, 1.6f), Craft.Soft(new(7, -1.4f), new(11, -1), new(15.4f, 1.8f), new(11, 3), new(7, 3.2f)), beak, ScenePainter.Ink(beak), 1.4f);
        h.Line(8.4f, 1.6f, 13.4f, 1.9f, ScenePainter.Ink(beak), 1);
        h.Ellipse(1.4f, 4.4f, 2.5f, 1.6f, Vg.Col(255, 156, 160, 190));
        if (load > 0.05f)
        {
            // Aprieta los ojos: ¡cómo pesa!
            h.Line(2, -3.6f, 5.4f, -1.8f, Craft.L, 1.7f);
            h.Line(2, 0, 5.4f, -1.8f, Craft.L, 1.7f);
            h.Fan(new Vector2(-7, -9), Craft.Soft(new(-7, -13), new(-5, -8.6f), new(-7, -6.6f), new(-9, -8.6f)), Vg.Col(170, 220, 255), Vg.Col(90, 150, 210), 1);
        }
        else if (t % 3.4f < 0.14f)
        {
            h.Curve(1.8f, -1.6f, 3.8f, 0.2f, 5.8f, -1.6f, Craft.L, 1.6f);
        }
        else
        {
            h.Ellipse(3.8f, -1.6f, 2.5f, 3, Craft.L);
            h.Circle(4.7f, -2.8f, 1, Craft.White);
            h.Circle(3.1f, -0.4f, 0.5f, Vg.Col(180, 210, 250));
        }

        Wing(b.At(new Vector2(-1, -6)), beat, deep, ink, 1);
    }

    /// <summary>Un ala abierta, con sus tres filas de plumas. <paramref name="beat"/>: de -1 (abajo) a 1 (arriba).</summary>
    private static void Wing(Vg v, float beat, uint col, uint ink, float k)
    {
        var w = v.At(Vector2.Zero, -0.35f, k);
        w.Stretch *= new Vector2(1, 0.3f + (0.7f * MathF.Abs(beat)));
        if (beat < 0)
            w.Stretch *= new Vector2(1, -0.72f);
        for (var i = 4; i >= 0; i--)
        {
            var q = w.At(new Vector2(-1 - (i * 0.6f), -4), -0.02f - (i * 0.24f));
            var len = 27 - (i * 2.6f);
            q.Fan(new Vector2(0, -len * 0.5f), Craft.Soft(new(-3.4f, 0), new(-4, -len * 0.6f), new(-1, -len), new(2.4f, -len * 0.7f), new(3.4f, 0)), i % 2 == 0 ? col : Vg.Lighten(col, 0.1f), ink, 1.3f);
            q.Line(0, -5, -0.6f, -len + 5, Vg.WithAlpha(ink, 0.4f), 0.9f);
        }

        w.Fan(new Vector2(-1, -6), Craft.Soft(new(5, 3), new(5, -7), new(2, -14), new(-3, -13), new(-9, -8), new(-9, 1), new(-2, 5)), Vg.Lighten(col, 0.24f), ink, 1.3f);
        foreach (var (x, y) in new[] { (-5f, -5f), (-1f, -8f), (1f, -3f) })
            w.Curve(x - 2, y, x, y - 2.4f, x + 2, y, Vg.WithAlpha(ink, 0.4f), 1);
    }

    // ---------------- La portada ----------------

    public static void Banner(Vg v, float w, MogLook look, bool lit, float t)
    {
        var up = t * (lit ? 34 : 14);
        var s = v.At(Vector2.Zero, 0, 0.5f);
        Sky(s, w * 2, 0.45f, 300 + up, t);
        Trunk(s, w * 2, 0.5f, 300 + up, t);
        foreach (var (x, y, kind) in new[] { (0.24f, 80f, Kind.Branch), (0.78f, 92f, Kind.Mushroom), (0.74f, 42f, Kind.Swing) })
            Platform(s, new Step { Kind = kind, Half = 34, Phase = x * 9 }, w * 2 * x, y * 2, w, t);
        foreach (var (x, y) in new[] { (0.26f, 36f), (0.4f, 22f), (0.62f, 26f) })
            Acorn(v.At(new Vector2(w * x, y + (MathF.Sin((t * 3) + (x * 9)) * 2)), 0.2f, 0.62f));
        var hop = MathF.Abs(MathF.Sin(t * 2.6f));
        var p = MogPose.Neutral;
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-30, -52 - (hop * 24));
        p.HandR = new Vector2(30, -52 - (hop * 24));
        p.Wing = MathF.Sin(t * 20) * 0.5f;
        p.Squash = hop < 0.2f ? 0.1f : -0.03f;
        p.Eyes = lit ? Eyes.Happy : Eyes.Open;
        p.Mouth = lit ? Mouth.Open : Mouth.Smile;
        GameArt.Mog(v, w * 0.24f, 79 - (hop * 24), 0.46f, look, p, t, shadow: false);
    }
}
