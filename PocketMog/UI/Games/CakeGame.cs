using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// La tarta gigante: el moogle lleva cada piso colgado de dos cintas y hay que soltarlo justo encima del anterior. Lo que
/// sobresale se corta; clavarlo da el doble y, si se encadena, la tarta vuelve a ensancharse. Cuanto más alta, más se balancea.
/// </summary>
internal sealed class CakeGame : SoloGame
{
    private const float High = 24, TableY = 292, Start = 118, Perfect = 5;

    private readonly List<Layer> cake = new();
    private readonly List<Scrap> scraps = new();
    private readonly List<Bird> birds = new();
    private Layer now;
    private Vector2 drop;
    private float dropSpeed;
    private bool falling;
    private float swing;
    private float swingSpeed;
    private float carryX;
    private float reload;
    /// <summary>Lo que baja la escena para que el gorro del pastelero no se meta detrás del marcador.</summary>
    private const float Down = 20;

    private float view = Down;
    private float sway;
    private float wobble;
    private float clock;
    private int lives;
    private int streak;
    private int bestStreak;
    private int perfects;
    private int points;
    private float squash;
    private float nextBird = 6;
    private float ended = -1;
    private bool won;
    private float slide;

    public CakeGame(GameHost host)
        : base(host)
    {
        lives = host.By(4, 3, 3);
        cake.Add(new Layer { X = 0, Wide = Start, Kind = Kind.Sponge, Flavor = 0 });
        now = Next();
    }

    private enum Kind
    {
        Sponge,

        /// <summary>Gelatina: tiembla y hace que se balancee más el siguiente.</summary>
        Jelly,

        /// <summary>Helado: al caer resbala un poco.</summary>
        Ice,

        /// <summary>Dorado: puntos de regalo.</summary>
        Gold,
    }

    private sealed class Layer
    {
        public float X;
        public float Wide;
        public Kind Kind;
        public int Flavor;
        public float Wob;
        public bool Star;
    }

    /// <summary>Un trozo que se cae.</summary>
    private sealed class Scrap
    {
        public Vector2 At;
        public Vector2 Vel;
        public float Wide;
        public float Turn;
        public float Spin;
        public required Layer From;
    }

    private sealed class Bird
    {
        public float X;
        public float Y;
        public int Dir;
        public bool Hit;
    }

    public override bool CountsDown => true;

    private int Goal => H.By(16, 20, 24);

    private int Floors => cake.Count - 1;

    private float Middle => W / 2;

    /// <summary>Altura de la escena a la que queda la parte de arriba de la tarta.</summary>
    private float TopY => TableY - (cake.Count * High);

    public override string Hint => now.Kind switch
    {
        Kind.Jelly => T("cake.hint_jelly"),
        Kind.Ice => T("cake.hint_ice"),
        Kind.Gold => T("cake.hint_gold"),
        _ => T("cake.hint", Goal),
    };

    public override float Left => 1 - (Floors / (float)Goal);

    private float Rope => 62;

    /// <summary>Lo que se inclina la tarta a esa altura (en unidades hacia el lado).</summary>
    private float Lean(int floor)
    {
        var up = Math.Max(0, floor - 5);
        return (MathF.Sin(clock * 0.9f) * up * up * H.By(0.022f, 0.036f, 0.052f)) + (MathF.Sin(wobble * 9) * wobble * floor * 0.5f);
    }

    private Layer Next()
    {
        var n = cake.Count;
        var kind = n < 4 ? Kind.Sponge : H.Rng.Next(100) switch { < 9 => Kind.Gold, < 24 => Kind.Jelly, < 39 => Kind.Ice, _ => Kind.Sponge };
        return new Layer { Wide = cake[^1].Wide, Kind = kind, Flavor = n % 6 };
    }

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        Common(dt);
        reload = Math.Max(0, reload - dt);

        // Pasea de lado a lado y el piso se mece por debajo.
        var reach = Math.Min(W * 0.36f, 104 + (Floors * 2.2f));
        var speed = H.By(1.02f, 1.22f, 1.42f) * (1 + (Math.Min(Floors, 20) * 0.013f));
        var before = carryX;
        swing += dt * speed;
        carryX = MathF.Sin(swing) * reach;
        var push = (carryX - before) / Math.Max(dt, 0.001f);
        var target = Math.Clamp(-push * 0.0022f, -0.34f, 0.34f) * (cake[^1].Kind == Kind.Jelly ? 1.5f : 1);
        swingSpeed += (((target - sway) * 34) - (swingSpeed * 2.6f)) * dt;
        sway += swingSpeed * dt;

        if (!falling && reload <= 0 && (input.Click || input.Space))
        {
            falling = true;
            drop = Held();
            dropSpeed = 40;
            H.Sound(SoundCue.Click);
        }

        if (falling)
        {
            dropSpeed += 900 * dt;
            drop.Y += dropSpeed * dt;
            Pigeon();
            if (drop.Y >= TopY)
                Land();
        }

        Flock(dt);
    }

    private void Common(float dt)
    {
        wobble = Math.Max(0, wobble - (dt * 1.4f));
        squash = Math.Max(0, squash - (dt * 4));
        slide *= MathF.Exp(-dt * 6);
        var goal = Down + Math.Max(0, (cake.Count * High) - 104);
        view += (goal - view) * Math.Min(1, dt * 3.4f);
        foreach (var l in cake)
            l.Wob = Math.Max(0, l.Wob - dt);
        foreach (var s in scraps)
        {
            s.Vel.Y += 560 * dt;
            s.At += s.Vel * dt;
            s.Turn += s.Spin * dt;
        }

        scraps.RemoveAll(s => s.At.Y > TableY + 90);
    }

    /// <summary>Dónde está ahora el piso que cuelga (medidas de la tarta: X desde el centro).</summary>
    private Vector2 Held()
    {
        var hand = TopY - 104;
        var (s, c) = MathF.SinCos(sway);
        return new Vector2(carryX - (s * Rope), hand + (c * Rope));
    }

    /// <summary>Un pájaro despistado empuja un poco el piso si se cruza al caer.</summary>
    private void Pigeon()
    {
        foreach (var b in birds)
        {
            if (b.Hit || MathF.Abs(b.X - drop.X) > (now.Wide / 2) + 8 || MathF.Abs(b.Y - (drop.Y - (High / 2))) > 17)
                continue;
            b.Hit = true;
            drop.X += b.Dir * 11;
            Fx.Burst(BitShape.Feather, Screen(new Vector2(b.X, b.Y)), 7, 90, Vg.Col(252, 250, 255), 3, 60, 1);
            H.Sound(SoundCue.Cranky);
        }
    }

    private void Flock(float dt)
    {
        if (Floors >= 8 && !H.Easy)
        {
            nextBird -= dt;
            if (nextBird <= 0)
            {
                nextBird = H.Dice(5, 10);
                var dir = H.Chance(0.5) ? 1 : -1;
                birds.Add(new Bird { X = -dir * ((W / 2) + 30), Y = TopY - 34, Dir = dir });
            }
        }

        foreach (var b in birds)
        {
            b.X += b.Dir * (b.Hit ? 170 : 74) * dt;
            if (b.Hit)
                b.Y -= 90 * dt;
        }

        birds.RemoveAll(b => MathF.Abs(b.X) > (W / 2) + 60);
    }

    private void Land()
    {
        falling = false;
        reload = 0.28f;
        var last = cake[^1];
        var under = last.X + Lean(cake.Count - 1);
        var x = drop.X;

        // El helado resbala hacia el lado por el que se ha ido.
        if (now.Kind == Kind.Ice)
        {
            var slip = Math.Clamp((x - under) * 0.22f, -7, 7);
            x += slip;
            slide = -slip;
        }

        var off = x - under;
        var side = MathF.Sign(off);
        var fits = last.Wide - MathF.Abs(off);
        var top = Screen(new Vector2(x, TopY));
        if (fits <= 7)
        {
            Fallen(x, side);
            return;
        }

        wobble = Math.Min(0.6f, wobble + 0.2f + (last.Kind == Kind.Jelly ? 0.2f : 0));
        squash = 1;
        last.Wob = 0.7f;
        if (MathF.Abs(off) <= Perfect)
        {
            // ¡Clavado! Con tres seguidos la tarta recupera un poco de anchura.
            streak++;
            perfects++;
            bestStreak = Math.Max(bestStreak, streak);
            now.X = last.X;
            now.Star = true;
            now.Wide = Math.Min(Start, last.Wide + (streak >= 3 ? 12 : streak == 2 ? 5 : 0));
            points += 2;
            Fx.Ring(top + new Vector2(0, -High / 2), (now.Wide / 2) + 16, Vg.Col(255, 232, 150));
            Fx.Burst(BitShape.Star, top, 9, 130, Vg.Col(255, 224, 110), 3.4f, 180, 0.8f);
            Fx.Say(top + new Vector2(0, -44), streak >= 3 ? T("cake.streak", streak) : T("cake.perfect"), Vg.Col(255, 232, 140), 1.15f);
            H.Note(Math.Min(7, streak));
        }
        else
        {
            streak = 0;
            now.X = last.X + (off / 2);
            now.Wide = fits;
            points++;
            var cut = MathF.Abs(off);
            scraps.Add(new Scrap { At = new Vector2(under + (side * ((last.Wide / 2) + (cut / 2))), TopY - (High / 2)), Vel = new Vector2(side * 46, -70), Wide = cut, Spin = side * H.Dice(2, 4.5f), From = now });
            Fx.Burst(BitShape.Smoke, Screen(new Vector2(under + (side * last.Wide / 2), TopY)), 5, 40, Vg.Col(255, 244, 232), 4, -10, 0.6f);
            H.Sound(SoundCue.Coin);
        }

        if (now.Kind == Kind.Gold)
        {
            points += 3;
            Fx.Burst(BitShape.Star, top, 14, 170, Vg.Col(255, 214, 90), 4, 160, 1);
            Fx.Say(top + new Vector2(0, -62), "+3", Vg.Col(255, 220, 110), 1.2f);
        }

        cake.Add(now);
        if (Floors >= Goal)
        {
            End(true);
            return;
        }

        now = Next();
    }

    private void Fallen(float x, int side)
    {
        streak = 0;
        lives--;
        scraps.Add(new Scrap { At = new Vector2(x, TopY - (High / 2)), Vel = new Vector2((side == 0 ? 1 : side) * 70, 60), Wide = now.Wide, Spin = side * 3, From = now });
        Fx.Shake(0.35f, 5);
        Fx.Say(Screen(new Vector2(x, TopY - 30)), T("cake.miss"), Vg.Col(255, 170, 150));
        H.Sound(SoundCue.Sad);
        if (lives <= 0)
            End(false);
        else
            now = Next();
    }

    private void End(bool done)
    {
        won = done;
        ended = 0;
        Outcome = new GameOutcome(points, points * 1.1f, 8 + Math.Min(15, Floors * 0.7f), T(done ? "cake.win" : "cake.over"), T("cake.score", Floors, Goal)) { Won = done };
        Outcome.Facts.Add(T("cake.perfects", perfects));
        if (bestStreak >= 3)
            Outcome.Facts.Add(T("game2.streak", bestStreak));
        if (done)
            Fx.Party(W, 80);
        H.Sound(done ? SoundCue.Win : SoundCue.Lose);
    }

    public override void After(float dt)
    {
        clock += dt;
        ended += dt;
        Common(dt);

        // Al acabarla, la vista baja despacio para enseñarla entera.
        carryX += (0 - carryX) * Math.Min(1, dt * 2);
        sway *= 1 - Math.Min(1, dt * 3);
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => Slice(v.At(new Vector2(0, 9), 0, 0.5f), new Layer { Wide = 40, Flavor = 1 }, 0, 0), $"{Floors}/{Goal}"));
        parts.Add(new HudPart(v => GardenPainter.FatStar(v, 0, 0, 11, Vg.Col(255, 224, 110)), points.ToString()));
        var full = lives;
        for (var i = 0; i < H.By(4, 3, 3); i++)
        {
            var on = i < full;
            parts.Add(new HudPart(v => GameArt.Life(v, on), string.Empty));
        }
    }

    // ---------------- Dibujo ----------------

    /// <summary>De las medidas de la tarta (X desde el centro, Y sin contar lo que ha subido la vista) a la escena.</summary>
    private Vector2 Screen(Vector2 p) => new(Middle + p.X, p.Y + view);

    public override void Draw(Vg v, float t)
    {
        Backdrop(v, t);

        // Mesa con mantel y la bandeja.
        var y = TableY + view;
        if (y < 360)
            Table(v, y, t);

        // Pisos, de abajo arriba; los que ya no se ven no se dibujan.
        for (var i = 0; i < cake.Count; i++)
        {
            var at = Screen(new Vector2(cake[i].X + Lean(i), TableY - (i * High)));
            if (at.Y - High > 350)
                continue;
            if (i == cake.Count - 1)
                at.X += slide;
            var press = i == cake.Count - 1 ? squash : 0;
            Slice(v.At(at), cake[i], t, press);
        }

        foreach (var s in scraps)
        {
            var piece = v.At(Screen(s.At), s.Turn);
            Slice(piece.At(new Vector2(0, High / 2)), new Layer { Wide = Math.Max(8, s.Wide), Flavor = s.From.Flavor, Kind = s.From.Kind }, t, 0);
        }

        foreach (var b in birds)
            Pigeon(v.At(Screen(new Vector2(b.X, b.Y))), b, t);

        if (Outcome is { Won: true })
            Topping(v, t);
        Carrier(v, t);
    }

    private void Carrier(Vg v, float t)
    {
        var win = Outcome is { Won: true };
        var at = Screen(new Vector2(carryX, TopY - 104));
        if (win)
            at = new Vector2(Middle + 86 + (MathF.Sin(t * 1.4f) * 10), Math.Max(118, at.Y + 34) + (MathF.Sin(t * 2.4f) * 5));
        if (falling && Outcome == null)
            Slice(v.At(Screen(drop)), now, t, 0);

        // Las cintas y el piso que lleva colgando.
        if (Outcome == null && !falling)
        {
            var held = Screen(Held());
            var show = Math.Clamp(1 - (reload / 0.28f), 0, 1);
            var half = now.Wide * 0.36f;
            foreach (var s in stackalloc[] { -1, 1 })
            {
                var top = at + new Vector2(s * 11, 3);
                var low = held + new Vector2(s * half, -High);
                v.Line(top.X, top.Y, low.X, low.Y, MogPainter.Line, 3);
                v.Line(top.X, top.Y, low.X, low.Y, Vg.Col(240, 130, 156), 1.7f);
            }

            Slice(v.At(held, sway * 0.5f, 0.6f + (0.4f * show)), now, t, 0);
        }

        var p = win ? GameArt.Cheer(t) : Outcome != null ? GameArt.Glum(t) : MogPose.Neutral;
        if (Outcome == null)
        {
            var go = MathF.Cos(swing);
            p.LookX = go * 0.7f;
            p.Tilt = go * 0.12f;
            p.Wing = MathF.Sin(t * 15) * 0.55f;
            p.LookY = 0.8f;
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-15, falling ? -34 : -12);
            p.HandR = new Vector2(15, falling ? -34 : -12);
            p.Mouth = falling ? Mouth.Open : Mouth.Smile;
            p.FootL = new Vector2(-2, MathF.Sin(t * 6) * 2);
            p.FootR = new Vector2(2, -MathF.Sin(t * 6) * 2);
        }

        p.Jump = 0;
        var look = H.Look with { Hat = "hat_chef", Accessory = H.Look.Accessory == "acc_headphones" ? "acc_none" : H.Look.Accessory };
        GameArt.Mog(v, at.X, at.Y + 6, 0.72f, look, p, t, shadow: false);
    }

    private static readonly (uint Cake, uint Cream)[] Flavors =
    {
        (Vg.Col(240, 196, 132), Vg.Col(255, 246, 232)),
        (Vg.Col(246, 170, 186), Vg.Col(255, 232, 238)),
        (Vg.Col(140, 90, 68), Vg.Col(236, 200, 168)),
        (Vg.Col(170, 208, 142), Vg.Col(244, 252, 228)),
        (Vg.Col(196, 168, 232), Vg.Col(246, 238, 255)),
        (Vg.Col(250, 206, 106), Vg.Col(255, 248, 214)),
    };

    /// <summary>Un piso de tarta con la base en (0, 0): bizcocho, crema que chorrea, relleno y adornos.</summary>
    private static void Slice(Vg v, Layer l, float t, float press)
    {
        var line = MogPainter.Line;
        var h = High * (1 - (press * 0.16f));
        var w = (l.Wide / 2) * (1 + (press * 0.03f));
        var (body, cream) = Flavors[l.Flavor % Flavors.Length];
        if (l.Kind == Kind.Gold)
            (body, cream) = (Vg.Col(250, 200, 74), Vg.Col(255, 246, 196));
        if (l.Kind == Kind.Jelly)
        {
            var jig = MathF.Sin((t * 9) + l.Flavor) * (0.8f + (l.Wob * 3));
            var col = Vg.Hsv(0.92f + (l.Flavor * 0.13f), 0.48f, 0.96f);
            v.Fan(new Vector2(0, -h / 2), new Vector2[] { new(-w, 0), new(-w + 1 + jig, -h * 0.6f), new(-w + 5 + jig, -h + 1), new(jig, -h - 0.6f), new(w - 5 + jig, -h + 1), new(w - 1 + jig, -h * 0.6f), new(w, 0) }, Vg.WithAlpha(Vg.Darken(col, 0.1f), 0.92f), line, 1.7f);
            v.Poly(new Vector2[] { new(-w + 5 + jig, -h + 4), new(w - 7 + jig, -h + 4), new(w - 9 + jig, -h * 0.55f), new(-w + 5 + jig, -h * 0.55f) }, Vg.Col(255, 255, 255, 70));
            for (var x = -w + 12; x < w - 8; x += 17)
            {
                v.Circle(x + (jig * 0.5f), -h * 0.4f, 3.4f, Vg.WithAlpha(Vg.Darken(col, 0.26f), 0.8f));
                v.Circle(x - 1 + (jig * 0.5f), -(h * 0.4f) - 1, 1.1f, Vg.Col(255, 255, 255, 170));
            }

            v.Line(-w + 7 + jig, -h + 3, -w + 7 + (jig * 0.6f), -h * 0.4f, Vg.Col(255, 255, 255, 190), 2);
            return;
        }

        var dark = Vg.Darken(body, 0.2f);
        if (l.Kind == Kind.Ice)
        {
            // Corte de helado: galleta, tres sabores y galleta.
            v.Fan(new Vector2(0, -h / 2), new Vector2[] { new(-w, 0), new(-w, -h), new(w, -h), new(w, 0) }, Vg.Col(226, 168, 104), line, 1.7f);
            var tones = new[] { Vg.Col(255, 246, 226), Vg.Col(250, 178, 194), Vg.Col(150, 104, 84) };
            for (var i = 0; i < 3; i++)
                v.Rect(-w + 1, -h + 4 + (i * (h - 8) / 3), w - 1, -h + 4 + ((i + 1) * (h - 8) / 3), tones[(i + l.Flavor) % 3]);
            for (var x = -w + 5; x < w - 2; x += 8)
            {
                v.Circle(x, -h + 2, 0.7f, Vg.Col(160, 106, 62));
                v.Circle(x, -2, 0.7f, Vg.Col(160, 106, 62));
            }

            for (var x = -w + 9; x < w - 6; x += 21)
            {
                var len = 4 + (MathF.Abs(x * 7) % 5);
                v.Line(x, -1, x, len, tones[l.Flavor % 3], 4);
            }

            v.Line(-w + 3, -h + 6, -w + 3, -7, Vg.Col(255, 255, 255, 170), 1.8f);
            return;
        }

        v.Fan(new Vector2(0, -h / 2), new Vector2[] { new(-w + 1.5f, 0), new(-w, -3), new(-w, -h + 3), new(-w + 1.5f, -h), new(w - 1.5f, -h), new(w, -h + 3), new(w, -3), new(w - 1.5f, 0) }, dark, line, 1.8f);
        v.Rect(-w + 1.4f, -h + 1.4f, w - (w * 0.16f) - 2, -1.4f, body);
        v.Rect(-w + 1.2f, -(h * 0.46f) - 1.8f, w - 1.2f, -(h * 0.46f) + 1.4f, cream);
        v.Line(-w + 1.2f, -(h * 0.46f) + 1.6f, w - 1.2f, -(h * 0.46f) + 1.6f, Vg.Darken(cream, 0.2f), 0.9f);
        for (var x = -w + 6; x < w - 4; x += 9)
            v.Circle(x + (MathF.Abs(x * 3) % 4), -3.6f - (MathF.Abs(x) % 3), 0.8f, Vg.Darken(body, 0.32f));

        // Cobertura que chorrea.
        v.Rect(-w, -h, w, -h + 5, cream);
        for (var (x, i) = (-w + 4.5f, 0); x < w - 2; x += 9, i++)
        {
            var len = 3 + ((i * 5) % 7);
            v.Ellipse(x, -h + 4 + (len * 0.5f), 4.4f, len, cream);
        }

        v.Line(-w, -h, w, -h, line, 1.7f);
        v.Line(-w + 4, -h + 2.2f, w * 0.5f, -h + 2.2f, Vg.Col(255, 255, 255, 190), 1.3f);
        if (l.Kind == Kind.Gold)
        {
            for (var x = -w + 14; x < w - 8; x += 26)
                GardenPainter.FatStar(v, x, -h * 0.3f, 4.4f, Vg.Col(255, 250, 214));
            var gl = (t * 40) % ((w * 2) + 60);
            var gx = -w + gl;
            if (gx < w - 6)
                v.Line(gx, -h + 2, gx - 6, -2, Vg.Col(255, 255, 255, 150), 3);
        }
        else if (l.Flavor % 2 == 1)
        {
            // Fresas de adorno.
            for (var x = -w + 12; x < w - 8; x += 24)
            {
                v.Circle(x, -h * 0.26f, 3.2f, Vg.Col(222, 66, 82), line, 0.9f);
                v.Circle(x - 1, (-h * 0.26f) - 1, 0.8f, Vg.Col(255, 206, 206));
            }
        }
        else
        {
            for (var (x, i) = (-w + 8, 0); x < w - 4; x += 11, i++)
                v.Line(x, -h * 0.28f, x + 2.6f, (-h * 0.28f) + 1.8f, Vg.Hsv(i * 0.23f, 0.6f, 0.95f), 1.8f);
        }

        if (l.Star)
        {
            GardenPainter.FatStar(v, -w - 6, -h / 2, 5.4f, Vg.Col(196, 126, 40));
            GardenPainter.FatStar(v, -w - 6, -h / 2, 4.2f, Vg.Col(255, 228, 120));
        }
    }

    /// <summary>La guinda y las velas, al terminarla.</summary>
    private void Topping(Vg v, float t)
    {
        var at = Screen(new Vector2(cake[^1].X + Lean(cake.Count - 1), TableY - (cake.Count * High)));
        var k = Math.Clamp(ended * 2.2f, 0, 1);
        var drop = (1 - k) * (1 - k) * -90;
        var c = v.At(at + new Vector2(0, drop));
        foreach (var x in new[] { -14f, 14f })
        {
            c.Rect(x - 2, -17, x + 2, 0, Vg.Col(250, 250, 255), MogPainter.Line, 1.2f);
            for (var i = 0; i < 3; i++)
                c.Line(x - 2, -4 - (i * 5), x + 2, -6 - (i * 5), Vg.Col(232, 96, 122), 1.5f);
            if (k >= 1)
            {
                var f = MathF.Sin((t * 12) + x) * 0.8f;
                c.Circle(x, -23, 9, Vg.Col(255, 210, 110, 60));
                c.Ellipse(x + (f * 0.4f), -23, 2.4f, 4.6f + f, Vg.Col(255, 178, 70));
                c.Ellipse(x + (f * 0.3f), -22, 1.3f, 2.6f, Vg.Col(255, 248, 196));
            }
        }

        c.Ellipse(0, -2, 9, 4, Vg.Col(255, 250, 244), MogPainter.Line, 1.2f);
        c.Circle(0, -9, 7.4f, Vg.Col(206, 40, 62), MogPainter.Line, 1.5f);
        c.Circle(-2.4f, -11.4f, 2.2f, Vg.Col(255, 190, 196));
        c.Curve(0, -15, 3, -24, 10, -26, Vg.Col(94, 134, 70), 1.7f);
    }

    private static void Pigeon(Vg v, Bird b, float t)
    {
        v.Stretch *= new Vector2(b.Dir, 1);
        var flap = MathF.Sin((t * 13) + b.Y);
        var white = Vg.Col(246, 248, 255);
        var line = MogPainter.Line;
        v.Tri(-8, 0, -18, -3, -17, 5, Vg.Darken(white, 0.12f), line, 1.3f);
        v.Ellipse(0, 0, 10.5f, 7, white, line, 1.5f);
        v.Circle(9, -5, 5.2f, white, line, 1.5f);
        v.Circle(6.4f, -3.4f, 3.6f, white);
        v.Tri(13.4f, -6, 19, -3.6f, 13.6f, -2.6f, Vg.Col(250, 176, 80), line, 1);
        v.Circle(10.4f, -6, 1.1f, line);
        v.Fan(new Vector2(-2, -4 - (flap * 5)), new Vector2[] { new(5, -2), new(1, -7 - (flap * 11)), new(-9, -5 - (flap * 13)), new(-8, 0) }, Vg.Col(214, 222, 244), line, 1.4f);
    }

    private void Table(Vg v, float y, float t)
    {
        var w = 150f;
        v.Rect(Middle - w, y + 6, Middle + w, 350, Vg.Col(250, 240, 226), MogPainter.Line, 1.8f);
        for (var x = Middle - w + 10; x < Middle + w; x += 20)
            v.Rect(x, y + 7, x + 10, 349, Vg.Col(238, 132, 146, 120));
        for (var x = Middle - w + 5; x < Middle + w; x += 10)
            v.Circle(x, y + 12, 5, Vg.Col(255, 252, 246), Vg.Col(214, 168, 160), 1);
        v.Rect(Middle - w - 5, y + 3, Middle + w + 5, y + 10, Vg.Col(255, 252, 246), MogPainter.Line, 1.6f);
        v.Ellipse(Middle, y + 1.6f, 82, 6, Vg.Col(196, 206, 224), MogPainter.Line, 1.7f);
        v.Ellipse(Middle, y - 0.4f, 74, 4, Vg.Col(236, 242, 250));

        // Ayudantes a los lados, animando.
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1 : 1;
            var p = streak >= 2 || Outcome is { Won: true } ? GameArt.Cheer(t, i) : GameArt.Idle(t, i * 2);
            p.LookX = -side * 0.8f;
            p.LookY = -0.8f;
            GameArt.Mog(v, Middle + (side * Math.Min(208, (W / 2) - 32)), y + 44, 0.8f, GameArt.Friend(31 + i, hat: "hat_chef", outfit: "outfit_chef"), p, t);
        }
    }

    /// <summary>Lo que hay detrás según se sube: cocina, tejados, nubes, atardecer y las estrellas con la luna.</summary>
    private void Backdrop(Vg v, float t)
    {
        var up = view;
        var sp = GameArt.Spare;
        uint At(float h)
        {
            (float H, uint C)[] tones =
            {
                (0, Vg.Col(176, 222, 246)), (260, Vg.Col(140, 200, 244)), (380, Vg.Col(252, 190, 152)), (480, Vg.Col(140, 100, 176)), (620, Vg.Col(34, 32, 78)),
            };
            for (var i = 1; i < tones.Length; i++)
            {
                if (h < tones[i].H)
                    return Vg.Mix(tones[i - 1].C, tones[i].C, Math.Clamp((h - tones[i - 1].H) / (tones[i].H - tones[i - 1].H), 0, 1));
            }

            return tones[^1].C;
        }

        for (var i = 0; i < 4; i++)
        {
            var (y0, y1) = (-sp + (i * 88.5f), -sp + ((i + 1) * 88.5f));
            GameArt.Grad(v, -sp, y0, W + sp, y1, At(up + 330 - y0), At(up + 330 - y1));
        }

        // Estrellas y luna.
        var night = Math.Clamp((up - 230) / 160, 0, 1);
        for (var i = 0; i < 44 && night > 0; i++)
        {
            var y = ((i * 53f) + (up * 0.3f)) % 330;
            v.Circle(i * 97 % 640 / 640f * W, y, 0.8f + (i % 3 * 0.4f), Vg.Col(255, 250, 224, (int)(220 * night * (0.55f + (0.45f * MathF.Sin((t * 2) + i))) * (1 - (y / 420)))));
        }

        if (night > 0)
        {
            var my = 40 + ((1 - night) * 60);
            v.Circle(W - 74, my + 14, 40, Vg.Col(255, 246, 214, (int)(40 * night)));
            v.Circle(W - 74, my + 14, 25, Vg.Col(252, 240, 204, (int)(255 * night)), Vg.Col(196, 176, 146, (int)(255 * night)), 1.5f);
            v.Circle(W - 82, my + 8, 4, Vg.Col(228, 210, 170, (int)(230 * night)));
            v.Circle(W - 66, my + 20, 5.4f, Vg.Col(228, 210, 170, (int)(230 * night)));
        }

        // Nubes a varias alturas.
        for (var i = 0; i < 12; i++)
        {
            var h = 330 + (i * 62);
            var y = 330 - h + (up * 1.0f) + 40;
            if (y is < -40 or > 370)
                continue;
            var x = (((i * 173f) + (t * (5 + (i % 3 * 3)))) % (W + 160)) - 80;
            var tint = Vg.Mix(Vg.Col(255, 255, 255), At(up + 200), 0.24f);
            GameArt.Cloud(v, x, y, 0.8f + (i % 3 * 0.3f), tint, Vg.Mix(tint, At(up + 200), 0.45f), 0);
        }

        // Tejados del pueblo por la ventana de arriba.
        var roof = 96 + (up * 0.82f);
        if (roof < 420)
        {
            for (var i = 0; i < (W / 92) + 1; i++)
            {
                var (x, h) = ((i * 92f) - 20, 30 + (i * 37 % 34));
                var col = (i % 3) switch { 0 => Vg.Col(208, 108, 100), 1 => Vg.Col(112, 142, 196), _ => Vg.Col(222, 166, 98) };
                v.Rect(x + 10, roof - h, x + 78, roof + 60, Vg.Col(246, 230, 206), Vg.Col(150, 112, 100), 1.4f);
                v.Tri(x, roof - h, x + 88, roof - h, x + 44, roof - h - 38, col, Vg.Darken(col, 0.45f), 1.6f);
                for (var r = 1; r < 4; r++)
                    v.Line(x + (r * 11), roof - h - (r * 9.4f), x + 88 - (r * 11), roof - h - (r * 9.4f), Vg.Darken(col, 0.2f), 1.2f);
                v.Rect(x + 34, roof - h + 10, x + 54, roof - h + 28, Vg.Col(255, 232, 150), Vg.Col(150, 112, 100), 1.4f);
                v.Line(x + 44, roof - h + 10, x + 44, roof - h + 28, Vg.Col(150, 112, 100), 1.2f);
            }
        }

        Kitchen(v, up, t);
    }

    /// <summary>La cocina de abajo: azulejos, estantes con tarros, cazos colgados y el horno.</summary>
    private void Kitchen(Vg v, float up, float t)
    {
        var top = 40 + up;
        if (top > 345)
            return;
        var sp = GameArt.Spare;
        var wood = Vg.Col(170, 112, 74);
        GameArt.Grad(v, -sp, top, W + sp, top + 310, Vg.Col(255, 240, 214), Vg.Col(248, 214, 178));
        for (var y = top + 118; y < top + 230; y += 18)
        {
            for (var x = -sp; x < W + sp; x += 18)
                v.Rect(x, y, x + 17, y + 17, ((int)(x + y) / 18 % 2) == 0 ? Vg.Col(206, 230, 232, 200) : Vg.Col(238, 246, 244, 200));
        }

        v.Rect(-sp, top + 224, W + sp, 350, Vg.Col(214, 150, 98));
        GameArt.Planks(v, W, top + 226, Math.Max(top + 228, 352), 4, Vg.Col(196, 132, 88));

        // Viga con cazos.
        Craft.Wood(v, -sp, top - 6, W + sp, top + 10, wood, 2, false, 1.8f);
        for (var i = 0; i < 5; i++)
        {
            var x = (W * 0.1f) + (i * W * 0.2f);
            if (MathF.Abs(x - Middle) < 46)
                continue;
            var sway2 = MathF.Sin((t * 1.2f) + i) * 0.05f;
            var c = v.At(new Vector2(x, top + 10), sway2);
            c.Line(0, 0, 0, 18, MogPainter.Line, 2.4f);
            if (i % 2 == 0)
            {
                c.Fan(new Vector2(0, 30), new Vector2[] { new(-13, 20), new(13, 20), new(11, 36), new(6, 41), new(-6, 41), new(-11, 36) }, Vg.Col(206, 118, 78), MogPainter.Line, 1.6f);
                c.Line(-8, 24, -7, 34, Vg.Col(255, 206, 170), 2);
            }
            else
            {
                c.Circle(0, 32, 12, Vg.Col(120, 126, 146), MogPainter.Line, 1.6f);
                c.Circle(0, 32, 8.6f, Vg.Col(86, 90, 110));
                c.Curve(-6, 29, -4, 25, 1, 25, Vg.Col(220, 226, 240), 1.6f);
            }
        }

        // Estantes con tarros de colores.
        foreach (var side in stackalloc[] { -1, 1 })
        {
            var cx = side < 0 ? Math.Min(74, W * 0.17f) : W - Math.Min(74, W * 0.17f);
            Craft.Wood(v, cx - 56, top + 104, cx + 56, top + 111, wood, 1.6f, false, 1.5f);
            for (var i = 0; i < 4; i++)
            {
                var x = cx - 40 + (i * 27);
                var col = Vg.Hsv((i * 0.21f) + (side * 0.1f) + 0.1f, 0.5f, 0.94f);
                v.Rect(x - 9, top + 82, x + 9, top + 104, Vg.Col(240, 250, 255, 210), MogPainter.Line, 1.4f);
                v.Rect(x - 7.6f, top + 88, x + 7.6f, top + 102.6f, col);
                v.Rect(x - 8, top + 77, x + 8, top + 83, Vg.Col(222, 96, 104), MogPainter.Line, 1.3f);
                v.Line(x - 5, top + 86, x - 5, top + 99, Vg.Col(255, 255, 255, 190), 1.6f);
            }
        }

        // El horno, con el fuego encendido.
        var ox = W - Math.Min(66, W * 0.15f);
        v.Rect(ox - 40, top + 154, ox + 40, top + 238, Vg.Col(122, 132, 156), MogPainter.Line, 1.9f);
        v.Rect(ox - 44, top + 148, ox + 44, top + 158, Vg.Col(94, 100, 124), MogPainter.Line, 1.7f);
        v.Rect(ox - 28, top + 178, ox + 28, top + 220, Vg.Col(60, 42, 48), MogPainter.Line, 1.8f);
        for (var i = 0; i < 4; i++)
        {
            var f = 9 + (MathF.Sin((t * 9) + (i * 2)) * 3);
            v.Ellipse(ox - 18 + (i * 12), top + 214, 6, f, Vg.Col(255, 150, 66, 230));
            v.Ellipse(ox - 18 + (i * 12), top + 216, 3.4f, f * 0.6f, Vg.Col(255, 226, 130, 230));
        }

        for (var i = 0; i < 3; i++)
            v.Circle(ox - 20 + (i * 20), top + 167, 4, Vg.Col(240, 236, 226), MogPainter.Line, 1.3f);
    }
}
