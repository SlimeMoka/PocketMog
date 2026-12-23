using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Al redil: llevas al perro pastor con el ratón y los animales se apartan de él. Hay que meterlos por la puerta del cercado; un clic
/// ladra y los espabila. Cada animal tiene su genio, entre tanda y tanda sube la cosa y a veces asoma un zorro que los desperdiga.
/// </summary>
internal sealed class HerdGame : SoloGame
{
    private const float Seconds = 60, BarkEvery = 1.5f, BarkReach = 118;

    private static readonly (string Kind, int Points, float Speed, float Fear)[] Kinds =
    {
        ("karakul", 1, 84, 76), ("dodo", 1, 98, 84), ("alpaca", 1, 92, 80), ("boar", 2, 112, 74), ("aurochs", 2, 66, 54), ("chocobo", 2, 128, 92), ("korpokkur", 3, 104, 98),
    };

    private readonly List<Beast> herd = new();
    private readonly List<(float Y, Action Draw)> stack = new();
    private Vector2 dog;
    private Vector2 dogSpeed;
    private float dogFace = 1;
    private float dogStep;
    private float bark;
    private float barkAge = 9;
    private Vector2 barkAt;
    private Thief? fox;
    private float foxIn = 15;
    private float clock;
    private int wave;
    private int waves;
    private int score;
    private int home;
    private int chased;
    private int chain;
    private int bestChain;
    private float sinceHome = 9;
    private float between;
    private float cheer;
    private int lastSecond;

    public HerdGame(GameHost host)
        : base(host)
    {
        dog = new Vector2(W * 0.36f, 230);
        NewWave();
    }

    private sealed class Beast
    {
        public int Type;
        public Vector2 At;
        public Vector2 Speed;
        public Vector2 Roam;
        public float Think;
        public float Face = 1;
        public float Step;
        public float Boost;
        public float Fear;
        public bool In;
        public float Age;
        public int Seed;

        public (string Kind, int Points, float Speed, float Fear) Def => Kinds[Type];
    }

    private sealed class Thief
    {
        public Vector2 At;
        public float Face = 1;
        public float Step;
        public bool Away;
        public float Age;
    }

    public override bool CountsDown => true;

    public override float Left => 1 - (clock / Seconds);

    public override string Hint => between > 0 ? T("herd.next") : fox is { Away: false } ? T("herd.fox") : T("herd.hint");

    private float FieldTop => H.Top + 78;

    private float FieldBottom => H.Low - 6;

    private float PenX => W - Math.Clamp(W * 0.235f, 96, 150);

    private float GateY => (FieldTop + FieldBottom) / 2 + 8;

    private const float GateHalf = 31, PenHalf = 66;

    /// <summary>Lo que ve un jugador, para las pruebas.</summary>
    public (Vector2 Dog, Vector2 Gate, IEnumerable<Vector2> Out, Vector2? Fox, bool CanBark) Look => (dog, new Vector2(PenX, GateY), herd.Where(b => !b.In).Select(b => b.At), fox is { Away: false } f ? f.At : null, bark <= 0);

    private void NewWave()
    {
        wave++;
        herd.RemoveAll(b => b.In && b.Age > 1);
        var n = Math.Min(H.By(3, 4, 5) + (wave / 2), H.By(5, 7, 8));
        for (var i = 0; i < n; i++)
        {
            var top = Math.Min(Kinds.Length, 2 + wave + H.By(0, 1, 1));
            herd.Add(new Beast
            {
                Type = H.Rng.Next(top),
                At = new Vector2(H.Dice(-60, -20), H.Dice(FieldTop + 16, FieldBottom - 16)),
                Roam = new Vector2(H.Dice(W * 0.12f, PenX - 90), H.Dice(FieldTop + 20, FieldBottom - 16)),
                Think = 2.6f,
                Seed = H.Rng.Next(1, 90),
            });
        }
    }

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        sinceHome += dt;
        barkAge += dt;
        bark = Math.Max(0, bark - dt);
        cheer = Math.Max(0, cheer - dt);

        // El perro corre hacia el ratón, con su impulso.
        var want = Vector2.Zero;
        if (input.Inside)
        {
            var d = input.Mouse - new Vector2(0, -8) - dog;
            if (d.Length() > 5)
                want = Vector2.Normalize(d) * Math.Min(250, d.Length() * 5);
        }

        dogSpeed += (want - dogSpeed) * (1 - MathF.Exp(-dt * 11));
        dog += dogSpeed * dt;
        dog = new Vector2(Math.Clamp(dog.X, 16, PenX - 12), Math.Clamp(dog.Y, FieldTop, FieldBottom));
        dogStep += dogSpeed.Length() * dt * 0.09f;
        if (MathF.Abs(dogSpeed.X) > 22)
            dogFace = MathF.Sign(dogSpeed.X);
        if (input.Click && bark <= 0)
            Bark();

        foreach (var b in herd)
            Move(b, dt);
        MoveFox(dt);

        if (between > 0)
        {
            between -= dt;
            if (between <= 0)
                NewWave();
        }
        else if (herd.All(b => b.In))
        {
            waves++;
            between = 1.1f;
            score += 3;
            cheer = 1.6f;
            Fx.Party(W, 26);
            Fx.Say(new Vector2(W / 2, FieldTop + 26), T("herd.clear"), Vg.Col(255, 232, 140), 1.5f, 1.2f);
            H.Sound(SoundCue.Celebrate);
        }

        var second = (int)MathF.Ceiling(Seconds - clock);
        if (second is <= 3 and > 0 && second != lastSecond)
            H.Sound(SoundCue.Click);
        lastSecond = second;
        if (clock >= Seconds)
            End();
    }

    private void Bark()
    {
        bark = BarkEvery;
        barkAge = 0;
        barkAt = dog;
        H.Voice("dog");
        Fx.Ring(dog + new Vector2(dogFace * 14, -16), BarkReach, Vg.Col(255, 246, 200), 0.5f);
        Fx.Say(dog + new Vector2(dogFace * 22, -42), T("herd.woof"), Vg.Col(255, 246, 210), 1.15f, 0.6f);
        foreach (var b in herd.Where(b => !b.In && Vector2.Distance(b.At, dog) < BarkReach))
            b.Boost = 0.75f;
        if (fox is not { Away: false } f || Vector2.Distance(f.At, dog) > BarkReach + 12)
            return;
        f.Away = true;
        chased++;
        score += 3;
        Fx.Say(f.At + new Vector2(0, -34), "+3", Vg.Col(255, 200, 120), 1.35f);
        Fx.Burst(BitShape.Smoke, f.At, 6, 70, Vg.Col(230, 214, 180), 5, -10, 0.6f);
        H.Sound(SoundCue.Coin);
    }

    private void Move(Beast b, float dt)
    {
        b.Age += dt;
        b.Boost = Math.Max(0, b.Boost - dt);
        var def = b.Def;
        if (b.In)
        {
            // Dentro, cada uno busca su hueco y se queda tan a gusto.
            var to = b.Roam - b.At;
            b.Speed += ((to.Length() > 3 ? Vector2.Normalize(to) * 58 : Vector2.Zero) - b.Speed) * Math.Min(1, dt * 7);
            b.At += b.Speed * dt;
            b.Step += b.Speed.Length() * dt * 0.16f;
            return;
        }

        var gate = new Vector2(PenX, GateY);
        var away = b.At - dog;
        var far = away.Length();
        var reach = def.Fear + (b.Boost > 0 ? 40 : 0);
        var want = Vector2.Zero;
        b.Fear += ((far < reach ? 1 : 0) - b.Fear) * Math.Min(1, dt * 6);
        if (far < reach)
        {
            var push = 1 - (far / reach);
            var dir = far > 0.1f ? away / far : new Vector2(1, 0);

            // Se arrima a los suyos mientras huye, y cerca de la puerta se deja llevar dentro.
            var near = herd.Where(o => o != b && !o.In && Vector2.Distance(o.At, b.At) < 90).ToList();
            if (near.Count > 0)
            {
                var mid = near.Aggregate(Vector2.Zero, (s, o) => s + o.At) / near.Count;
                if (Vector2.Distance(mid, b.At) > 24)
                    dir += Vector2.Normalize(mid - b.At) * 0.28f;
            }

            var g = gate + new Vector2(20, 0) - b.At;
            if (g.Length() < 120 && Vector2.Dot(Vector2.Normalize(g), dir) > -0.1f)
                dir += Vector2.Normalize(g) * H.By(1.1f, 0.85f, 0.65f);
            want = Vector2.Normalize(dir) * def.Speed * (0.55f + (push * 0.75f)) * (b.Boost > 0 ? 1.5f : 1) * H.By(0.94f, 1f, 1.08f);
        }
        else
        {
            b.Think -= dt;
            if (b.Think <= 0)
            {
                b.Think = H.Dice(1.6f, 4);
                b.Roam = new Vector2(Math.Clamp(b.At.X + H.Dice(-70, 60), 40, PenX - 40), Math.Clamp(b.At.Y + H.Dice(-44, 44), FieldTop + 8, FieldBottom - 6));

                // El jabalí se arranca cuando le da la gana.
                if (def.Kind == "boar" && H.Chance(0.4))
                    (b.Boost, b.Roam) = (0.9f, new Vector2(H.Dice(40, PenX - 60), H.Dice(FieldTop + 8, FieldBottom - 6)));
            }

            var to = b.Roam - b.At;
            if (to.Length() > 5)
                want = Vector2.Normalize(to) * (b.At.X < 14 ? 80 : b.Boost > 0 ? 130 : 22);
        }

        if (fox is { Away: false } f && Vector2.Distance(f.At, b.At) < 62)
            want = Vector2.Normalize(b.At - f.At + new Vector2(-0.1f, 0)) * def.Speed * 1.25f;
        foreach (var o in herd)
        {
            var gap = b.At - o.At;
            if (o != b && o.In == b.In && gap.Length() is > 0.1f and < 25)
                want += Vector2.Normalize(gap) * (25 - gap.Length()) * 5;
        }

        // Al borde no se empotra: se escurre a lo largo, hacia el centro.
        var c = new Vector2(PenX * 0.5f, GateY);
        if ((b.At.Y < FieldTop + 6 && want.Y < 0) || (b.At.Y > FieldBottom - 6 && want.Y > 0))
        {
            var side = MathF.Abs(want.X) > 14 ? MathF.Sign(want.X) : MathF.Sign(c.X - b.At.X);
            want = new Vector2(side * Math.Max(MathF.Abs(want.X), MathF.Abs(want.Y) * 0.8f), want.Y * -0.12f);
        }

        if ((b.At.X < 30 && want.X < 0 && b.Age > 3) || (b.At.X > PenX - 20 && want.X > 0 && MathF.Abs(b.At.Y - GateY) > GateHalf - 5))
        {
            var side = b.At.X > PenX - 40 ? MathF.Sign(GateY - b.At.Y) : MathF.Abs(want.Y) > 14 ? MathF.Sign(want.Y) : MathF.Sign(c.Y - b.At.Y);
            want = new Vector2(want.X * -0.12f, side * Math.Max(MathF.Abs(want.Y), MathF.Abs(want.X) * 0.8f));
        }

        b.Speed += (want - b.Speed) * (1 - MathF.Exp(-dt * 8));
        b.At += b.Speed * dt;
        b.At.Y = Math.Clamp(b.At.Y, FieldTop + 2, FieldBottom - 2);
        if (b.Age > 3)
            b.At.X = Math.Max(24, b.At.X);
        if (b.At.X > PenX - 14 && MathF.Abs(b.At.Y - GateY) > GateHalf)
            b.At.X = PenX - 14;
        b.Step += b.Speed.Length() * dt * 0.16f;
        if (MathF.Abs(b.Speed.X) > 9)
            b.Face = MathF.Sign(b.Speed.X);
        if (b.At.X > PenX + 6)
            Home(b);
    }

    private void Home(Beast b)
    {
        b.In = true;
        b.Age = 0;
        b.Roam = new Vector2(H.Dice(PenX + 26, W - 22), H.Dice(GateY - PenHalf + 24, GateY + PenHalf - 8));
        home++;
        chain = sinceHome < 2.4f ? chain + 1 : 1;
        bestChain = Math.Max(bestChain, chain);
        sinceHome = 0;
        cheer = 0.9f;
        var points = b.Def.Points + (chain >= 3 ? 1 : 0);
        score += points;
        var at = b.At + new Vector2(4, -RanchPainter.BeastHeight(b.Def.Kind) * 0.62f);
        Fx.Burst(BitShape.Heart, at, 4, 60, Vg.Col(255, 128, 146), 4, 40, 0.8f);
        Fx.Burst(BitShape.Star, at, 5, 90, Vg.Col(255, 226, 130), 3, 140, 0.6f);
        Fx.Say(at, chain >= 3 ? $"+{points} x{chain}" : "+" + points, chain >= 3 ? Vg.Col(255, 206, 96) : Vg.Col(255, 246, 214), chain >= 3 ? 1.3f : 1.1f, 0.9f);
        H.Voice(b.Def.Kind);
    }

    private void MoveFox(float dt)
    {
        if (H.Easy)
            return;
        if (fox == null)
        {
            foxIn -= dt;
            if (foxIn > 0 || clock > Seconds - 7)
                return;
            foxIn = H.By(20f, 15f, 11f);
            fox = new Thief { At = new Vector2(-24, H.Dice(FieldTop + 14, FieldBottom - 10)) };
            H.Sound(SoundCue.Cranky);
            return;
        }

        var f = fox;
        f.Age += dt;
        var prey = herd.Where(b => !b.In).OrderBy(b => Vector2.Distance(b.At, f.At)).FirstOrDefault();
        if (f.Age > 9)
            f.Away = true;
        var to = f.Away || prey == null ? new Vector2(-60, f.At.Y) : prey.At;
        var d = to - f.At;
        var speed = f.Away ? 190 : H.By(60f, 74f, 92f);
        if (d.Length() > 2)
            f.At += Vector2.Normalize(d) * speed * dt;
        f.Step += speed * dt * 0.13f;
        if (MathF.Abs(d.X) > 2)
            f.Face = MathF.Sign(d.X);
        if (f.Away && f.At.X < -40)
            fox = null;
    }

    private void End()
    {
        Outcome = new GameOutcome(score, GameStars.Pay(score * 1.35f, 44, 0.1f), 8 + Math.Min(16, score / 3f), T("game2.time_up"), T("herd.score", home));
        Outcome.Facts.Add(T("herd.facts", waves));
        if (chased > 0)
            Outcome.Facts.Add(T("herd.foxes", chased));
        if (bestChain >= 3)
            Outcome.Facts.Add(T("game2.streak", bestChain));
    }

    public override void After(float dt)
    {
        clock += dt;
        cheer = 1;
        dogStep += dt * 9;
        foreach (var b in herd)
        {
            b.Speed *= 0.9f;
            b.Fear = 0;
        }
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => RanchPainter.Beast(v.At(new Vector2(-2, 11), 0, 0.42f), "karakul", default, clock, 0), score.ToString()));
        parts.Add(new HudPart(v => GameArt.Clock(v.At(new Vector2(0, 1), 0, 0.95f), clock), Math.Max(0, (int)MathF.Ceiling(Seconds - clock)).ToString(), Seconds - clock < 6 ? Vg.Col(255, 150, 120) : 0));
        var k = 1 - (bark / BarkEvery);
        parts.Add(new HudPart(
            v =>
            {
                v.Arc(0, 0, 10, 10, 0, MathF.Tau, MogPainter.Line, 6);
                v.Arc(0, 0, 10, 10, 0, MathF.Tau, Vg.Col(96, 78, 84), 3.6f);
                if (k > 0.02f)
                    v.Arc(0, 0, 10, 10, -MathF.PI / 2, (-MathF.PI / 2) + (k * MathF.Tau), k >= 1 ? Vg.Col(140, 216, 120) : Vg.Col(255, 200, 84), 3.6f);
                for (var i = 0; i < 3; i++)
                    v.Ellipse(-3.4f + (i * 3.4f), -2.6f - (i == 1 ? 1.4f : 0), 1.5f, 1.9f, Vg.Col(255, 240, 214));
                v.Ellipse(0, 2.4f, 3.6f, 2.8f, Vg.Col(255, 240, 214));
            },
            T(k >= 1 ? "herd.bark_ready" : "herd.bark"),
            k >= 1 ? Vg.Col(190, 236, 160) : 0));
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        var y0 = FieldTop - 22;
        FarmStage.Far(v, W, y0, t);
        FarmStage.Meadow(v, W, y0, 342, t);
        Path(v);

        // Seto y valla del fondo, con setas, un cubo y mariposas.
        for (var i = 0; i < (W / 25) + 2; i++)
            ScenePainter.Foliage(v, (i * 25) - 6, y0 + 3, 13 + (i * 5 % 5), i % 2 == 0 ? Vg.Col(100, 170, 100) : Vg.Col(122, 186, 106), i, t);
        for (var i = 0; i < W / 34; i++)
        {
            FarmStage.Rail(v, new Vector2(i * 34, y0 + 14), new Vector2((i * 34) + 34, y0 + 14), 19);
            FarmStage.Post(v, i * 34, y0 + 14, 21);
        }

        for (var i = 0; i < 3; i++)
            Butterfly(v, new Vector2((W * (0.2f + (i * 0.2f))) + (MathF.Sin((t * 0.6f) + i) * 40), y0 + 40 + (MathF.Sin((t * 1.1f) + (i * 2)) * 16) + (i * 34)), i, t);

        stack.Clear();
        foreach (var b in herd)
            stack.Add((b.At.Y, () => DrawBeast(v, b, t)));
        stack.Add((dog.Y, () => FarmStage.Dog(v, dog, 0.86f, dogFace, dogStep, Math.Clamp(dogSpeed.Length() / 150, 0, 1), cheer > 0 && dogSpeed.Length() < 30 ? 1 : 0, t, barkAge < 0.3f)));
        if (fox is { } f)
        {
            stack.Add((f.At.Y, () =>
            {
                var m = v.At(f.At, 0, 0.9f);
                m.Stretch *= new Vector2(f.Face, 1);
                FarmStage.Fox(m, f.Step, f.Away, t);
                if (!f.Away)
                    Alarm(v, f.At + new Vector2(0, -44), t);
            }));
        }

        Pen(v, t);
        stack.Sort((a, b) => a.Y.CompareTo(b.Y));
        foreach (var (_, draw) in stack)
            draw();
        GameArt.Ground(v, W, x => 316 + (MathF.Sin(x * 0.06f) * 2), 342, Vg.Col(88, 152, 80), Vg.Col(60, 112, 62), 1.6f);
        for (var i = 0; i < (W / 17) + 1; i++)
        {
            if (i % 5 == 2)
                GameArt.Flower(v, i * 17, 326, 15, i % 2 == 0 ? Vg.Col(255, 180, 200) : Vg.Col(255, 232, 130), t);
            else
                GameArt.Tuft(v, i * 17, 325, 13 + (i * 7 % 6), Vg.Col(76, 142, 74), t);
        }
    }

    private void Path(Vg v)
    {
        // Vereda de tierra que serpentea hasta la puerta, con su orla de hierba, rodadas y piedras.
        var dirt = Vg.Col(222, 186, 132);
        var x1 = PenX + 4;
        const int n = 26;
        Span<Vector2> top = stackalloc Vector2[n + 1];
        Span<Vector2> low = stackalloc Vector2[n + 1];
        for (var i = 0; i <= n; i++)
        {
            var k = i / (float)n;
            var x = -14 + (k * (x1 + 14));
            var ease = k * k * (3 - (2 * k));
            var mid = GateY + (48 * (1 - ease)) + (MathF.Sin(k * 7) * 7 * (1 - k));
            var half = 19 + (MathF.Sin((k * 11) + 1) * 2) + (4 * k);
            (top[i], low[i]) = (new Vector2(x, mid - half), new Vector2(x, mid + half));
        }

        for (var i = 0; i < n; i++)
            v.Dl.AddQuadFilled(v.P(top[i]), v.P(top[i + 1]), v.P(low[i + 1]), v.P(low[i]), dirt);
        for (var i = 0; i < n; i++)
        {
            var (a, b) = (Vector2.Lerp(top[i], low[i], 0.62f), Vector2.Lerp(top[i + 1], low[i + 1], 0.62f));
            v.Dl.AddQuadFilled(v.P(a), v.P(b), v.P(low[i + 1]), v.P(low[i]), Vg.Col(202, 162, 110));
        }

        v.Outline(top, Vg.Col(164, 128, 86), 1.7f, false);
        v.Outline(low, Vg.Col(164, 128, 86), 1.7f, false);
        for (var i = 0; i < n; i++)
        {
            GameArt.Tuft(v, top[i].X + 5, top[i].Y + 1.4f, 5 + (i * 5 % 4), i % 2 == 0 ? Vg.Col(110, 176, 90) : Vg.Col(134, 192, 98), 0);
            var y = float.Lerp(top[i].Y, low[i].Y, 0.24f + (FarmStage.Hash(i, 91) * 0.5f));
            if (i % 4 == 3)
            {
                v.Ellipse(top[i].X, y, 3.6f, 2.4f, Vg.Col(210, 200, 190), Vg.Col(140, 118, 104), 1.1f);
                v.Line(top[i].X - 1.6f, y - 0.8f, top[i].X + 0.6f, y - 1.2f, Craft.White, 0.9f);
                continue;
            }

            // Huellas de pezuña: dos deditos.
            v.Ellipse(top[i].X, y - 1.4f, 2, 1.1f, Vg.Col(182, 142, 96));
            v.Ellipse(top[i].X, y + 1.4f, 2, 1.1f, Vg.Col(182, 142, 96));
        }

        for (var i = 0; i < n; i++)
            GameArt.Tuft(v, low[i].X + 9, low[i].Y + 3, 6 + (i * 7 % 4), i % 2 == 0 ? Vg.Col(94, 162, 84) : Vg.Col(120, 182, 92), 0);
    }

    private static void Butterfly(Vg v, Vector2 at, int i, float t)
    {
        var m = v.At(at, MathF.Sin(t + i) * 0.3f);
        var flap = 0.35f + (MathF.Abs(MathF.Sin((t * 9) + i)) * 0.65f);
        var col = i switch { 0 => Vg.Col(255, 196, 96), 1 => Vg.Col(164, 188, 255), _ => Vg.Col(255, 168, 204) };
        foreach (var s in new[] { -1, 1 })
        {
            m.Ellipse(s * 3 * flap, -2, 3 * flap, 3.4f, col, Craft.L, 1);
            m.Ellipse(s * 2.3f * flap, 2, 2 * flap, 2.4f, Vg.Lighten(col, 0.3f), Craft.L, 0.9f);
        }

        m.Line(0, -3, 0, 3, Craft.L, 1.5f);
    }

    private static void Alarm(Vg v, Vector2 at, float t)
    {
        var m = v.At(at, 0, 1 + (MathF.Sin(t * 12) * 0.1f));
        m.Circle(0, 0, 8, Vg.Col(236, 88, 84), Craft.L, 1.6f);
        m.Line(0, -4, 0, 1, Craft.White, 2.6f);
        m.Circle(0, 4, 1.4f, Craft.White);
    }

    private void DrawBeast(Vg v, Beast b, float t)
    {
        var fast = b.Speed.Length();
        var m = v.At(b.At, 0, 0.62f + ((b.At.Y - FieldTop) / 210 * 0.08f));
        var kind = b.Def.Kind;
        Craft.Shadow(m, 0, 0, RanchPainter.BeastHalf(kind) * 0.9f, 4);
        m.Stretch *= new Vector2(b.Face, 1);
        RanchPainter.Beast(m, kind, new BeastPose(b.Step, fast > 7, !b.In && fast < 4 && b.Think > 1.2f, false, false, b.In && b.Age < 1 ? 1 : 0, b.In), t + b.Seed, b.Seed);
        if (b.Fear < 0.4f || b.In)
            return;

        // Gotitas de susto.
        var h = -RanchPainter.BeastHeight(kind) - 4;
        for (var i = 0; i < 2; i++)
        {
            var q = ((t * 2) + (i * 0.5f)) % 1;
            m.Ellipse(-6 - (i * 7) - (q * 5), h - (q * 6), 1.7f, 2.6f, Vg.WithAlpha(Vg.Col(150, 214, 250), 1 - q), Vg.WithAlpha(Craft.L, 1 - q), 1);
        }
    }

    private void Pen(Vg v, float t)
    {
        var (x0, y0, y1, g) = (PenX, GateY - PenHalf, GateY + PenHalf, GateY);

        // Suelo de paja del cercado, con su comedero.
        GameArt.Grad(v, x0 + 1, y0, W + 12, y1, Vg.Col(240, 216, 150), Vg.Col(222, 186, 116));
        for (var i = 0; i < 34; i++)
        {
            var (x, y) = (x0 + 6 + (FarmStage.Hash(i, 21) * (W - x0)), y0 + 4 + (FarmStage.Hash(i, 22) * (y1 - y0 - 8)));
            var (s, c) = MathF.SinCos(FarmStage.Hash(i, 23) * 3);
            v.Line(x - (c * 4), y - (s * 2), x + (c * 4), y + (s * 2), i % 2 == 0 ? Vg.Col(255, 240, 180) : Vg.Col(196, 156, 90), 1.3f);
        }

        var box = v.At(new Vector2((x0 + W) / 2 + 6, y0 + 15), 0, 0.8f);
        Craft.Wood(box, -30, -10, 30, 2, Craft.Oak, 2);
        for (var i = 0; i < 9; i++)
            box.Curve(-26 + (i * 6.4f), -9, -25 + (i * 6.4f), -14, -21 + (i * 6.4f) + (i % 2 * 3), -15, i % 2 == 0 ? Vg.Col(150, 200, 96) : Vg.Col(240, 208, 110), 2);

        // Valla del fondo; la de los lados y la de delante van por capas con los animales.
        for (var x = x0; x < W + 20; x += 30)
        {
            FarmStage.Rail(v, new Vector2(x, y0), new Vector2(x + 30, y0), 19);
            FarmStage.Post(v, x, y0, 22);
        }

        stack.Add((g - GateHalf, () =>
        {
            FarmStage.Rail(v, new Vector2(x0, y0), new Vector2(x0, g - GateHalf), 19);
            FarmStage.Post(v, x0, g - GateHalf, 40, true);
        }));
        stack.Add((y1, () =>
        {
            FarmStage.Rail(v, new Vector2(x0, g + GateHalf), new Vector2(x0, y1), 19);
            for (var x = x0; x < W + 20; x += 30)
            {
                FarmStage.Rail(v, new Vector2(x, y1), new Vector2(x + 30, y1), 19);
                FarmStage.Post(v, x, y1, 22);
            }
        }));
        stack.Add((g + GateHalf, () =>
        {
            FarmStage.Post(v, x0, g + GateHalf, 40, true);
            GameArt.Garland(v, new Vector2(x0, g - GateHalf - 38), new Vector2(x0, g + GateHalf - 38), 0, t, true, 12);

            // Las flechas de la entrada.
            var k = (t * 1.4f) % 1;
            for (var i = 0; i < 2; i++)
            {
                var a = v.At(new Vector2(x0 - 34 + (((k + (i * 0.5f)) % 1) * 28), g));
                var fade = MathF.Sin(((k + (i * 0.5f)) % 1) * MathF.PI);
                a.Line(-4, -7, 3, 0, Vg.Col(255, 250, 220, (byte)(210 * fade)), 3.2f);
                a.Line(-4, 7, 3, 0, Vg.Col(255, 250, 220, (byte)(210 * fade)), 3.2f);
            }
        }));

        // Tu moogle lleva la cuenta junto a la puerta.
        var me = new Vector2(x0 + 22, y0 - 5);
        stack.Add((y0 - 4, () =>
        {
            GameArt.Mog(v, me.X, me.Y, 0.62f, H.Look, cheer > 0 ? GameArt.Cheer(t) : GameArt.Idle(t), t, true);
            var sign = v.At(new Vector2(me.X + 42, y0 - 14));
            v.Line(me.X + 42, y0, me.X + 42, y0 - 12, Craft.L, 5);
            v.Line(me.X + 42, y0, me.X + 42, y0 - 12, Craft.Walnut, 2.6f);
            Craft.Wood(sign, -20, -22, 20, 4, Vg.Lighten(Craft.Oak, 0.14f), 3);
            var text = $"{herd.Count(b => b.In)}/{herd.Count}";
            var px = 14 * v.Scale;
            var size = UiKit.Measure(text, px);
            UiKit.Write(v.Dl, text, px, sign.P(0, -9) - (size / 2), Craft.L);
        }));
    }

    public override void DrawFront(Vg v, float t)
    {
        if (barkAge > 0.5f)
            return;
        var q = barkAge / 0.5f;
        v.Arc(barkAt.X, barkAt.Y - 10, BarkReach * q, BarkReach * q * 0.62f, 0, MathF.Tau, Vg.Col(255, 250, 210, (byte)(150 * (1 - q))), 3);
    }

    /// <summary>La escena de su tarjeta.</summary>
    public static void Banner(Vg v, float w, MogLook look, bool lit, float t)
    {
        FarmStage.Far(v, w, 46, t);
        FarmStage.Meadow(v, w, 46, 112, t, 8);
        var run = t * (lit ? 9 : 5);
        var hop = lit ? 1f : 0.5f;
        for (var i = 0; i < 3; i++)
        {
            var m = v.At(new Vector2((w * (0.4f + (i * 0.14f))) + (MathF.Sin((t * 1.4f) + i) * 5), 76 + (i % 2 * 12)), 0, 0.56f);
            RanchPainter.Beast(m, i switch { 0 => "karakul", 1 => "dodo", _ => "boar" }, new BeastPose(run + i, true, false, false, false, 0), t, i);
        }

        FarmStage.Dog(v, new Vector2((w * 0.2f) + (MathF.Sin(t * 1.4f) * 7), 88), 0.8f, 1, run, hop, 0, t, (t % 2.2f) < 0.4f);
        for (var i = 0; i < 5; i++)
        {
            var x = (w * 0.8f) + (i * 17);
            FarmStage.Rail(v, new Vector2(x, 92), new Vector2(x + 17, 92), 17);
            FarmStage.Post(v, x, 92, i == 0 ? 32 : 19, i == 0);
        }

        GameArt.Mog(v, w * 0.9f, 88, 0.52f, look, lit ? GameArt.Cheer(t) : GameArt.Idle(t), t, true);
        for (var i = 3; i < 5; i++)
            FarmStage.Post(v, (w * 0.8f) + (i * 17) - 34, 98, 18);
        for (var i = 0; i < w / 22; i++)
            GameArt.Tuft(v, i * 22, 101, 9, Vg.Col(76, 142, 74), t);
    }
}
