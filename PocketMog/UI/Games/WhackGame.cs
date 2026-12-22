using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Escondite en el claro del bosque: los moogles asoman por los arbustos y hay que tocarlos con el pompón. Hay dorados, tímidos que
/// se esconden si te acercas, uno con una olla en la cabeza (dos toques) y bombas. Si se llena la barra empieza la fiesta.
/// </summary>
internal sealed class WhackGame : SoloGame
{
    private const float Seconds = 35, PartyTime = 5, Full = 12;

    private readonly Hole[] holes;
    private float clock;
    private float spawn = 0.5f;
    private float stun;
    private float swing = 1;
    private float party;
    private float meter;
    private int parties;
    private Vector2 mouse = new(200, 200);
    private int score;
    private int caught;
    private int gold;
    private int bombs;
    private int streak;
    private int bestStreak;
    private int lastSecond;

    public WhackGame(GameHost host)
        : base(host)
    {
        holes = new Hole[host.By(6, 8, 9)];
        for (var i = 0; i < holes.Length; i++)
            holes[i] = new Hole();
    }

    private enum Who
    {
        Mog,
        Gold,
        Pot,
        Shy,
        Bomb,
    }

    private sealed class Hole
    {
        public Who Who;
        public bool Busy;

        /// <summary>Lo que lleva asomado, en segundos.</summary>
        public float Age;
        public float Stay;
        public float Out;
        public float Hit = -1;
        public int Seed;
        public bool Bare;
        public float Rustle;
    }

    public override bool CountsDown => true;

    private (float Up, float Every, double Bomb, double Gold) Tuning => H.By((1.35f, 0.85f, 0.08, 0.08), (1.0f, 0.62f, 0.16, 0.08), (0.78f, 0.46f, 0.24, 0.07));

    public override string Hint => stun > 0 ? T("whack2.stun") : party > 0 ? T("whack2.party") : T("whack2.hint");

    public override float Left => 1 - (clock / Seconds);

    /// <summary>Dónde está cada escondite (la base del arbusto) y su tamaño, que crece hacia delante.</summary>
    private (Vector2 At, float K) Place(int i)
    {
        var (row, col, n) = holes.Length switch
        {
            6 => (i / 3, i % 3, 3),
            8 => i < 3 ? (0, i, 3) : i < 5 ? (1, i - 3, 2) : (2, i - 5, 3),
            _ => (i / 3, i % 3, 3),
        };
        var rows = holes.Length == 6 ? 2 : 3;
        var y = rows == 2 ? 186 + (row * 84) : 144 + (row * 65);
        var k = rows == 2 ? 0.78f + (row * 0.12f) : 0.62f + (row * 0.09f);
        var gap = Math.Min(W * 0.29f, 160) * (0.86f + (row * 0.1f));
        return (new Vector2((W / 2) + ((col - ((n - 1) / 2f)) * gap), y), k);
    }

    /// <summary>Lo que se toca del que asoma: el centro de su cabeza.</summary>
    public Vector2 HeadOf(int i)
    {
        var (at, k) = Place(i);
        return at + new Vector2(0, (-42 * k * holes[i].Out) + (8 * k));
    }

    /// <summary>Quién hay en cada escondite, para las pruebas: 0 nadie, 1 se puede tocar, 2 bomba.</summary>
    public int Seen(int i) => !holes[i].Busy || holes[i].Hit >= 0 || holes[i].Out < 0.45f ? 0 : holes[i].Who == Who.Bomb ? 2 : 1;

    public int Holes => holes.Length;

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        stun = Math.Max(0, stun - dt);
        party = Math.Max(0, party - dt);
        if (input.Inside)
            mouse = input.Mouse;
        var hurry = 1 + (clock / Seconds * 0.6f);
        spawn -= dt * hurry * (party > 0 ? 1.5f : 1);
        if (spawn <= 0)
        {
            spawn = Tuning.Every * H.Dice(0.7f, 1.3f);
            Peek();
        }

        Common(dt);
        if (input.Click && stun <= 0)
            Swing();

        var second = (int)MathF.Ceiling(Seconds - clock);
        if (second is <= 3 and > 0 && second != lastSecond)
            H.Sound(SoundCue.Click);
        lastSecond = second;
        if (clock >= Seconds)
            End();
    }

    private void Peek()
    {
        var free = new List<int>();
        for (var i = 0; i < holes.Length; i++)
        {
            if (!holes[i].Busy)
                free.Add(i);
        }

        if (free.Count == 0)
            return;
        var h = holes[free[H.Rng.Next(free.Count)]];
        var (up, _, bomb, goldy) = Tuning;
        var dice = H.Rng.NextDouble();
        h.Who = party > 0 ? (dice < 0.2 ? Who.Gold : Who.Mog)
            : dice < bomb ? Who.Bomb
            : dice < bomb + goldy ? Who.Gold
            : dice < bomb + goldy + 0.12 && clock > 5 ? Who.Pot
            : dice < bomb + goldy + 0.22 && clock > 8 && !H.Easy ? Who.Shy
            : Who.Mog;
        h.Busy = true;
        h.Age = 0;
        h.Hit = -1;
        h.Bare = false;
        h.Seed = H.Rng.Next(1, 40);
        h.Rustle = 0.5f;
        h.Stay = up * (h.Who switch { Who.Gold => 0.8f, Who.Pot => 1.6f, Who.Shy => 1.35f, _ => 1 }) / (1 + (clock / Seconds * 0.35f));
    }

    private void Common(float dt)
    {
        swing = Math.Min(1, swing + (dt * 5));
        for (var i = 0; i < holes.Length; i++)
        {
            var h = holes[i];
            h.Rustle = Math.Max(0, h.Rustle - dt);
            if (!h.Busy)
                continue;
            h.Age += dt;
            if (h.Hit >= 0)
            {
                h.Hit += dt;
                h.Out = Math.Max(0, h.Out - (h.Hit > 0.3f ? dt * 5 : 0));
                h.Busy = h.Out > 0;
                continue;
            }

            // El tímido se agacha si el pompón anda cerca sin tocarlo.
            var scared = h.Who == Who.Shy && stun <= 0 && Vector2.Distance(mouse, HeadOf(i)) is > 34 and < 80;
            var goal = h.Age < h.Stay ? (scared ? 0.35f : 1) : 0;
            h.Out += Math.Clamp(goal - h.Out, -dt * 6, dt * 7);
            if (h.Age >= h.Stay && h.Out <= 0)
            {
                h.Busy = false;
                if (h.Who != Who.Bomb)
                    streak = 0;
            }
        }
    }

    private void Swing()
    {
        swing = 0;
        var best = -1;
        var near = 999f;
        for (var i = 0; i < holes.Length; i++)
        {
            var h = holes[i];
            if (!h.Busy || h.Hit >= 0 || h.Out < 0.3f)
                continue;
            var d = Vector2.Distance(mouse, HeadOf(i)) / Place(i).K;
            if (d < 46 && d < near)
                (best, near) = (i, d);
        }

        if (best < 0)
        {
            streak = 0;
            Fx.Burst(BitShape.Leaf, mouse, 3, 60, Vg.Col(150, 200, 110), 3, 160, 0.5f);
            return;
        }

        Touch(holes[best], HeadOf(best));
    }

    private void Touch(Hole h, Vector2 at)
    {
        if (h.Who == Who.Bomb)
        {
            bombs++;
            streak = 0;
            score = Math.Max(0, score - 3);
            meter = Math.Max(0, meter - 4);
            stun = 0.7f;
            h.Hit = 0.3f;
            h.Out = 0;
            h.Busy = false;
            Fx.Shake(0.4f, 7);
            Fx.Burst(BitShape.Smoke, at, 12, 110, Vg.Col(90, 80, 96), 7, -20, 0.9f);
            Fx.Burst(BitShape.Star, at, 8, 170, Vg.Col(255, 170, 80), 4, 100, 0.6f);
            Fx.Say(at + new Vector2(0, -24), "-3", Vg.Col(255, 130, 120), 1.3f);
            H.Sound(SoundCue.Cranky);
            return;
        }

        if (h.Who == Who.Pot && !h.Bare)
        {
            // El primer toque le tira la olla.
            h.Bare = true;
            h.Stay = Math.Max(h.Stay, h.Age + 0.8f);
            Fx.Burst(BitShape.Star, at, 5, 90, Vg.Col(220, 226, 240), 3, 140, 0.5f);
            Fx.Say(at + new Vector2(0, -26), T("whack2.clang"), Vg.Col(214, 226, 246), 1, 0.7f);
            H.Sound(SoundCue.Click);
            return;
        }

        var points = h.Who switch { Who.Gold => 3, Who.Pot => 2, Who.Shy => 2, _ => 1 } + (party > 0 ? 1 : 0);
        score += points;
        caught++;
        streak++;
        bestStreak = Math.Max(bestStreak, streak);
        if (h.Who == Who.Gold)
            gold++;
        h.Hit = 0;
        var col = h.Who == Who.Gold ? Vg.Col(255, 218, 90) : Vg.Col(255, 244, 210);
        Fx.Burst(BitShape.Star, at, h.Who == Who.Gold ? 12 : 6, 120, col, 3.4f, 160, 0.7f);
        Fx.Ring(at, 34, col);
        Fx.Say(at + new Vector2(0, -26), "+" + points, col, h.Who == Who.Gold ? 1.35f : 1.1f, 0.8f);
        H.Note(Math.Min(7, streak % 8));
        if (party > 0)
            return;
        meter += h.Who == Who.Gold ? 2 : 1;
        if (meter < Full)
            return;
        meter = 0;
        party = PartyTime;
        parties++;
        foreach (var other in holes)
        {
            if (other.Who == Who.Bomb)
                other.Age = Math.Max(other.Age, other.Stay);
        }

        Fx.Party(W, 40);
        Fx.Say(new Vector2(W / 2, 96), T("whack2.party"), Vg.Col(255, 226, 130), 1.5f, 1.4f);
        H.Sound(SoundCue.Celebrate);
    }

    private void End()
    {
        Outcome = new GameOutcome(score, GameStars.Pay(score, 34, 0.16f), 8 + Math.Min(16, score / 3f), T("game2.time_up"), T("whack2.score", caught));
        Outcome.Facts.Add(T("whack2.facts", gold, bombs));
        if (bestStreak >= 5)
            Outcome.Facts.Add(T("game2.streak", bestStreak));
        if (parties > 0)
            Outcome.Facts.Add(T("whack2.parties", parties));
        foreach (var h in holes)
        {
            // Al acabar salen todos a saludar.
            (h.Busy, h.Who, h.Hit, h.Age, h.Out) = (true, h.Who == Who.Bomb ? Who.Mog : h.Who, -1, 0, h.Who == Who.Bomb ? 0 : h.Out);
            h.Seed = h.Seed == 0 ? H.Rng.Next(1, 40) : h.Seed;
        }
    }

    public override void After(float dt)
    {
        clock += dt;
        foreach (var h in holes)
        {
            h.Age += dt;
            h.Out = Math.Min(1, h.Out + (dt * 3));
        }
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 84, 96), Vector2.Zero, 10, MogPainter.Line, clock), score.ToString()));
        parts.Add(new HudPart(v => GameArt.Clock(v.At(new Vector2(0, 1), 0, 0.95f), clock), Math.Max(0, (int)MathF.Ceiling(Seconds - clock)).ToString(), Seconds - clock < 6 ? Vg.Col(255, 150, 120) : 0));
        var k = party > 0 ? 1 : meter / Full;
        parts.Add(new HudPart(v =>
        {
            v.Arc(0, 0, 10, 10, 0, MathF.Tau, MogPainter.Line, 6);
            v.Arc(0, 0, 10, 10, 0, MathF.Tau, Vg.Col(96, 78, 84), 3.6f);
            if (k > 0.02f)
                v.Arc(0, 0, 10, 10, -MathF.PI / 2, (-MathF.PI / 2) + (k * MathF.Tau), Vg.Col(255, 200, 84), 3.6f);
            v.Star(0, 0, 5, Vg.Col(255, 226, 130), clock);
        }, party > 0 ? T("whack2.party_hud") : string.Empty, Vg.Col(255, 214, 120)));
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Clearing(v, t);
        for (var i = 0; i < holes.Length; i++)
            Spot(v, i, t);
        if (party > 0)
        {
            var a = Math.Min(1, party) * 0.13f;
            v.Rect(-12, -12, W + 12, 342, Vg.WithAlpha(Vg.Hsv(t * 0.4f % 1, 0.6f, 1), a));
        }
    }

    public override void DrawFront(Vg v, float t)
    {
        if (Outcome == null)
            Wand(v.At(mouse, 0, 0.9f), t);
    }

    /// <summary>La vara con pompón con la que se toca. El centro del pompón está en el ratón.</summary>
    private void Wand(Vg v, float t)
    {
        var k = 1 - swing;
        var m = v.At(new Vector2(0, 0), -0.5f + (k * 0.8f) + (stun > 0 ? MathF.Sin(t * 30) * 0.2f : 0));
        m.Line(3, 3, 40, 40, MogPainter.Line, 7);
        m.Line(4, 4, 39, 39, Vg.Col(196, 136, 86), 4.2f);
        m.Line(4, 2.8f, 38, 36.8f, Vg.Col(236, 190, 130), 1.2f);
        for (var i = 0; i < 3; i++)
            m.Line(12 + (i * 8), 16 + (i * 8), 16 + (i * 8), 12 + (i * 8), Vg.Col(232, 84, 100), 2.4f);
        MogPainter.DrawPom(m, PomShape.Round, stun > 0 ? Vg.Col(120, 108, 118) : Vg.Col(236, 84, 96), Vector2.Zero, 13 + (k * 4), MogPainter.Line, t);
        if (k > 0.5f)
            v.Arc(0, 0, 24, 24, 0, MathF.Tau, Vg.Col(255, 255, 255, (int)(200 * k)), 2.4f);
    }

    private void Spot(Vg v, int i, float t)
    {
        var h = holes[i];
        var (at, k) = Place(i);
        var b = v.At(at, 0, k);
        Bush(b, i, t, h.Rustle, back: true);
        if (h.Busy && h.Out > 0.01f)
        {
            // Solo se ve lo que asoma por encima del arbusto.
            var min = v.P(at.X - (76 * k), -GameArt.Spare);
            var max = v.P(at.X + (76 * k), at.Y - (4 * k));
            v.Dl.PushClipRect(min, max, true);
            var rise = b.At(new Vector2(0, 74 - (62 * Ease(h.Out))));
            if (h.Who == Who.Bomb)
                Bomb(rise.At(new Vector2(0, -34)), t);
            else
                Hidden(rise, h, t);
            v.Dl.PopClipRect();
        }

        Bush(b, i, t, h.Rustle, back: false);
    }

    private static float Ease(float k) => k * k * (3 - (2 * k));

    private void Hidden(Vg v, Hole h, float t)
    {
        var look = h.Who == Who.Gold
            ? GameArt.Friend(h.Seed, "fur_gold", "pom_gold")
            : h.Who == Who.Shy ? GameArt.Friend(h.Seed, "fur_lavender", "pom_purple") : GameArt.Friend(h.Seed);
        MogPose p;
        if (Outcome != null)
        {
            p = GameArt.Cheer(t, h.Seed);
            p.Jump = 0;
        }
        else if (h.Hit >= 0)
        {
            // ¡Te pillé!
            p = MogPose.Neutral;
            p.Eyes = Eyes.Happy;
            p.Mouth = Mouth.Open;
            p.Squash = 0.16f * Math.Max(0, 1 - (h.Hit * 3));
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-27, -72);
            p.HandR = new Vector2(27, -72);
        }
        else
        {
            p = GameArt.Idle(t, h.Seed);
            p.LookX = Math.Clamp(MathF.Sin((t * 3) + h.Seed) * 1.4f, -1, 1);
            if (h.Who == Who.Shy)
            {
                p.Blush = 1;
                (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
                p.HandL = new Vector2(-14, -50);
                p.HandR = new Vector2(14, -50);
            }
            else if (h.Seed % 3 == 0)
            {
                p.Eyes = Eyes.Happy;
                p.Mouth = Mouth.Tongue;
            }
        }

        GameArt.Mog(v, 0, 0, 1, look, p, t, shadow: false);
        if (h.Who == Who.Pot && !h.Bare)
            Pot(v.At(new Vector2(0, -76)));
        if (h.Who != Who.Gold)
            return;
        for (var i = 0; i < 3; i++)
        {
            var a = (t * 2) + (i * 2.1f);
            v.Star(MathF.Cos(a) * 42, -58 + (MathF.Sin(a) * 26), 3 + MathF.Sin((t * 7) + i), Vg.Col(255, 244, 170), t * 3);
        }
    }

    /// <summary>Olla puesta de sombrero.</summary>
    private static void Pot(Vg v)
    {
        var col = Vg.Col(150, 160, 186);
        v.Arc(-29, 6, 6, 5, 1.4f, 4.9f, MogPainter.Line, 5.4f);
        v.Arc(29, 6, 6, 5, -1.7f, 1.8f, MogPainter.Line, 5.4f);
        v.Arc(-29, 6, 6, 5, 1.4f, 4.9f, Vg.Col(206, 112, 92), 2.8f);
        v.Arc(29, 6, 6, 5, -1.7f, 1.8f, Vg.Col(206, 112, 92), 2.8f);
        v.Fan(new Vector2(0, 0), new Vector2[] { new(-27, 13), new(-26, -8), new(-20, -16), new(20, -16), new(26, -8), new(27, 13) }, Vg.Darken(col, 0.14f), MogPainter.Line, 1.8f);
        v.Poly(new Vector2[] { new(-24, 11), new(-23, -7), new(-18, -13.6f), new(10, -13.6f), new(14, 11) }, col);
        v.Line(-18, -8, -19, 5, Vg.Col(240, 246, 255), 3);
        Craft.Round(v, -30, 10, 30, 16, 2.6f, Vg.Col(190, 198, 218), MogPainter.Line, 1.6f);
        v.Ellipse(0, -16, 20, 2.6f, Vg.Darken(col, 0.3f), MogPainter.Line, 1.4f);
    }

    internal static void Bomb(Vg v, float t)
    {
        var col = Vg.Col(70, 62, 84);
        v.Circle(0, 0, 27, Vg.Darken(col, 0.3f), MogPainter.Line, 2);
        v.Circle(-2, -2, 23, col);
        v.At(new Vector2(-10, -13), -0.6f).Ellipse(0, 0, 7, 3.6f, Vg.Col(200, 196, 224, 210));
        Craft.Round(v, -7, -34, 7, -25, 2, Vg.Col(120, 112, 136), MogPainter.Line, 1.6f);
        v.Curve(0, -34, 3, -46, 13, -44, MogPainter.Line, 4.4f);
        v.Curve(0, -34, 3, -46, 13, -44, Vg.Col(226, 196, 150), 2.4f);
        var f = 1 + (MathF.Sin(t * 26) * 0.25f);
        v.Star(14, -45, 9 * f, Vg.Col(255, 150, 60), t * 5);
        v.Star(14, -45, 5 * f, Vg.Col(255, 240, 160), -t * 5);

        // Cara de pocos amigos.
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Ellipse(s * 8, -1, 4.6f, 5.4f, Vg.Col(255, 236, 180));
            v.Circle(s * 7, 0, 2, MogPainter.Line);
            v.Line(s * 14, -10, s * 3, -5.4f, MogPainter.Line, 3);
        }

        v.Curve(-6, 12, 0, 7, 6, 12, Vg.Col(255, 236, 180), 2);
    }

    /// <summary>Arbusto en dos capas: la de atrás hace de hueco oscuro y la de delante tapa al que se esconde.</summary>
    internal static void Bush(Vg v, int seed, float t, float rustle, bool back)
    {
        var shake = MathF.Sin(rustle * 46) * rustle * 5;
        var leaf = (seed % 3) switch { 0 => Vg.Col(98, 168, 92), 1 => Vg.Col(120, 182, 84), _ => Vg.Col(82, 156, 110) };
        var line = Vg.Darken(leaf, 0.6f);
        if (back)
        {
            v.Ellipse(0, 12, 66, 12, Vg.Col(34, 62, 40, 90));
            v.Ellipse(shake * 0.4f, -8, 50, 17, Vg.Darken(leaf, 0.52f), line, 1.8f);
            return;
        }

        ReadOnlySpan<Vector3> puffs = [new(-46, 4, 17), new(-25, -4, 19), new(0, -5, 20), new(25, -4, 19), new(46, 4, 17), new(-34, 11, 15), new(-11, 12, 17), new(13, 12, 17), new(35, 11, 15)];
        foreach (var p in puffs)
            v.Circle(p.X + shake, p.Y + 3, p.Z + 1.8f, line);
        foreach (var p in puffs)
            v.Circle(p.X + shake, p.Y + 3, p.Z, Vg.Darken(leaf, 0.2f));
        foreach (var p in puffs)
            v.Circle(p.X + shake - 1.6f, p.Y, p.Z * 0.8f, leaf);
        for (var i = 0; i < 12; i++)
        {
            var x = -46 + (i * 8.4f) + shake;
            var y = 2 + (((i * 7) + seed) % 5 * 3.4f) - 6;
            v.Curve(x - 4, y + 2, x, y - 3, x + 4, y + 2, Vg.Lighten(leaf, 0.26f), 1.7f);
        }

        var berry = (seed % 4) switch { 0 => Vg.Col(232, 80, 96), 1 => Vg.Col(255, 246, 236), 2 => Vg.Col(250, 200, 90), _ => Vg.Col(196, 140, 232) };
        for (var i = 0; i < 5; i++)
        {
            var (x, y) = (-38 + (i * 19) + shake, 3 + (((i * 5) + seed) % 4 * 4) - 4);
            if (seed % 2 == 0)
            {
                v.Circle(x, y, 3.2f, berry, line, 1);
                v.Circle(x - 1, y - 1, 1, Vg.Col(255, 255, 255, 210));
            }
            else
            {
                MogPainter.Blossom(v, x, y, 3.8f, berry, Vg.Col(255, 214, 100), Vg.Darken(berry, 0.4f), i);
            }
        }
    }

    /// <summary>El claro: cielo entre las copas, árboles gordos, setas, luciérnagas y rayos de sol.</summary>
    private void Clearing(Vg v, float t)
    {
        var w = W;
        var sp = GameArt.Spare;
        GameArt.Grad(v, -sp, -sp, w + sp, 130, Vg.Col(166, 222, 226), Vg.Col(232, 246, 206));
        for (var i = 0; i < 4; i++)
            GameArt.Cloud(v, ((i * 170f) + (t * 5)) % (w + 120) - 60, 46 + (i % 2 * 16), 0.6f, Vg.Col(255, 255, 255, 220), Vg.Col(214, 236, 232, 220), 0);

        // Bosque lejano en dos tonos.
        for (var layer = 0; layer < 2; layer++)
        {
            var col = layer == 0 ? Vg.Col(146, 200, 164) : Vg.Col(104, 170, 126);
            for (var i = 0; i < (w / 34) + 2; i++)
            {
                var x = (i * 34) - (layer * 17);
                var h = 38 + ((i * 23 + (layer * 11)) % 26);
                v.Circle(x, 112 - h + (layer * 14), 24, col);
                v.Rect(x - 22, 112 - h + (layer * 14), x + 22, 134, col);
            }
        }

        GameArt.Ground(v, w, x => 112 + (MathF.Sin(x * 0.016f) * 5), 344, Vg.Col(150, 206, 112), Vg.Col(94, 150, 84), 2);
        GameArt.Grad(v, -sp, 118, w + sp, 342, Vg.Col(170, 218, 122, 90), Vg.Col(70, 146, 84, 150));

        // Senderos entre los arbustos y claros de luz.
        for (var i = 0; i < 9; i++)
            v.Ellipse(ScenePainter.Rnd(i, 4) * w, 150 + (ScenePainter.Rnd(i, 8) * 160), 34 + (ScenePainter.Rnd(i) * 30), 9, Vg.Col(206, 236, 150, 90));

        // Árboles a los lados.
        foreach (var s in stackalloc[] { -1, 1 })
        {
            var x = s < 0 ? 10 : w - 10;
            var bark = Vg.Col(140, 96, 74);
            v.Fan(new Vector2(x, 120), new Vector2[] { new(x - 17, 40), new(x + 17, 40), new(x + 15, 140), new(x + 30, 176), new(x - 30, 176), new(x - 15, 140) }, Vg.Darken(bark, 0.14f), Vg.Darken(bark, 0.55f), 2);
            v.Curve(x - 6, 60, x - 9, 110, x - 14, 164, Vg.Lighten(bark, 0.2f), 3);
            v.Curve(x + 6, 70, x + 4, 120, x + 12, 168, Vg.Darken(bark, 0.36f), 2);
            v.Ellipse(x - (s * 3), 112, 6.4f, 9, Vg.Darken(bark, 0.6f), Vg.Darken(bark, 0.7f), 1.6f);
            var sway = MathF.Sin((t * 0.8f) + s) * 2;
            foreach (var (dx, dy, r) in new[] { (-34f, 30f, 25f), (34f, 28f, 25f), (0f, 8f, 34f), (-18f, 42f, 21f), (20f, 42f, 21f) })
                v.Circle(x + dx + sway, dy, r + 2, Vg.Col(44, 92, 62));
            foreach (var (dx, dy, r) in new[] { (-34f, 30f, 25f), (34f, 28f, 25f), (0f, 8f, 34f), (-18f, 42f, 21f), (20f, 42f, 21f) })
            {
                v.Circle(x + dx + sway, dy, r, Vg.Col(76, 146, 88));
                v.Circle(x + dx + sway - 4, dy - 5, r * 0.72f, Vg.Col(104, 176, 100));
            }
        }

        // Setas y flores en primer término.
        for (var i = 0; i < 6; i++)
        {
            var x = 20 + (ScenePainter.Rnd(i, 12) * (w - 40));
            var y = 138 + (i * 36);
            if (i % 2 == 0)
            {
                v.Rect(x - 2.4f, y - 7, x + 2.4f, y, Vg.Col(250, 238, 218), Vg.Col(130, 96, 84), 1.1f);
                v.Fan(new Vector2(x, y - 9), new Vector2[] { new(x - 8, y - 7), new(x - 6, y - 13), new(x, y - 16), new(x + 6, y - 13), new(x + 8, y - 7) }, Vg.Col(224, 84, 82), Vg.Col(116, 40, 50), 1.3f);
                v.Circle(x - 2.4f, y - 11, 1.3f, Vg.Col(255, 246, 236));
                v.Circle(x + 3, y - 9.6f, 1.1f, Vg.Col(255, 246, 236));
            }
            else
            {
                GameArt.Flower(v, x, y, 13, Vg.Hsv(i * 0.17f, 0.4f, 1), t);
            }

            GameArt.Tuft(v, x + 12, y + 3, 9, Vg.Col(96, 166, 86), t);
        }

        for (var i = 0; i < 3; i++)
        {
            var x = w * (0.25f + (i * 0.25f));
            v.Poly(new Vector2[] { new(x, -sp), new(x + 26, -sp), new(x - 30, 230), new(x - 86, 230) }, Vg.Col(255, 252, 206, (int)(26 + (12 * MathF.Sin(t + i)))));
        }

        for (var i = 0; i < 10; i++)
        {
            var x = ((ScenePainter.Rnd(i, 21) * w) + (MathF.Sin((t * 0.7f) + i) * 18));
            var y = 110 + (ScenePainter.Rnd(i, 22) * 190) + (MathF.Cos((t * 0.9f) + (i * 2)) * 12);
            v.Circle(x, y, 1.6f, Vg.Col(255, 250, 190, (int)(150 + (100 * MathF.Sin((t * 3) + i)))));
        }
    }
}
