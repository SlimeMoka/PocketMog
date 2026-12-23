using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Gran Premio de la Granja: cuatro tractores, cuatro calles. Con el ratón se cambia de calle y manteniendo pulsado se gasta zanahoria en
/// ir a toda mecha. Hay balas de paja, barro, rampas, charcos de nueces y zanahorias; los rivales también saben esquivar.
/// </summary>
internal sealed class RaceGame : SoloGame
{
    private const float Base = 150, Fast = 226, Muddy = 82, Size = 0.52f;

    private readonly List<Thing> things = new();
    private readonly List<(float Y, Action Draw)> stack = new();
    private readonly Kart[] karts = new Kart[4];
    private readonly float length;
    private float clock;
    private float cam;
    private int nuts;
    private int jumps;
    private int crashes;
    private int place;
    private float finished;
    private float cheer;
    private int lastPlace = 4;

    public RaceGame(GameHost host)
        : base(host)
    {
        length = host.By(5000f, 5700f, 6200f);
        string[] skins = { "chocobo", "cactuar", "pumpkin", "namazu", "loporrit", "moogle" };
        var turn = host.Rng.Next(skins.Length);
        for (var i = 0; i < 4; i++)
        {
            karts[i] = new Kart
            {
                Lane = i,
                X = i % 2 * -26,
                Y = LaneY(i),
                Me = i == 1,
                Look = i == 1 ? host.Tractor : TractorLook.New(skins[(turn + i) % skins.Length]),
                Who = i == 1 ? host.Look : GameArt.Friend(40 + (turn * 5) + (i * 11)),
                Turbo = 0.5f,
                Pace = host.By(0.9f, 0.965f, 1.01f) + ((i - 1.5f) * 0.012f),
            };
        }

        Track();
    }

    private enum What
    {
        Bale,
        Mud,
        Ramp,
        Nut,
        Carrot,
    }

    private sealed class Thing
    {
        public What What;
        public float X;
        public int Lane;
        public bool Gone;
        public float Hit = -1;
        public int Seed;
    }

    private sealed class Kart
    {
        public bool Me;
        public float X;
        public float Y;
        public float V;
        public int Lane;
        public float Think;
        public float Turbo;
        public bool Boosting;
        public float Stun;
        public float Mud;
        public float Air = -1;
        public float Roll;
        public float Pace = 1;
        public float Rush;
        public float Bump;
        public float End;
        public TractorLook Look;
        public MogLook Who = MogLook.Default;

        public float Height => Air < 0 ? 0 : MathF.Sin(Air / 0.8f * MathF.PI) * 34;
    }

    private Kart Mine => karts[1];

    public override bool CountsDown => true;

    public override float Left => 1 - Math.Clamp(Mine.X / length, 0, 1);

    public override string Hint => finished > 0 ? T("race.done") : Mine.Mud > 0 ? T("race.mud") : T("race.hint");

    private float RoadTop => H.Top + 104;

    private float RoadBottom => H.Low - 2;

    public float LaneY(int i) => RoadTop + ((i + 0.72f) * (RoadBottom - RoadTop) / 4);

    /// <summary>Lo que ve un jugador, para las pruebas: su sitio, su zanahoria y lo que viene.</summary>
    public (float X, float Y, float Turbo, IEnumerable<(string Kind, float X, int Lane)> Ahead) Look => (Mine.X, Mine.Y, Mine.Turbo, things.Where(o => !o.Gone && o.X > Mine.X && o.X < Mine.X + 300).Select(o => (o.What.ToString(), o.X, o.Lane)));

    private void Track()
    {
        // Nunca se cierran las cuatro calles: en cada tramo queda al menos una libre.
        for (var x = 420f; x < length - 180; x += H.Dice(118, 176))
        {
            var lanes = Enumerable.Range(0, 4).OrderBy(_ => H.Rng.Next()).ToArray();
            var n = H.Rng.Next(1, H.By(3, 4, 4));
            for (var i = 0; i < n; i++)
            {
                var d = H.Rng.NextDouble();
                var what = d < H.By(0.22, 0.28, 0.33) ? What.Bale : d < H.By(0.36, 0.44, 0.5) ? What.Mud : d < 0.62 ? What.Ramp : d < 0.76 ? What.Carrot : What.Nut;
                var at = x + H.Dice(-14, 14);
                if (what != What.Nut)
                {
                    things.Add(new Thing { What = what, X = at, Lane = lanes[i], Seed = H.Rng.Next(90) });
                    continue;
                }

                for (var k = 0; k < 3; k++)
                    things.Add(new Thing { What = What.Nut, X = at + (k * 24), Lane = lanes[i], Seed = k });
            }
        }
    }

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        cheer = Math.Max(0, cheer - dt);
        if (clock <= dt * 1.5f)
            H.Voice("tractor_start");
        foreach (var k in karts)
        {
            if (k.Me)
                Drive(k, dt, input);
            else
                Think(k, dt);
            Run(k, dt);
        }

        Bumps(dt);
        foreach (var o in things)
        {
            if (o.Hit >= 0)
                o.Hit += dt;
        }

        cam = Mine.X;
        var now = 1 + karts.Count(k => !k.Me && (k.End > 0 ? Mine.End <= 0 || k.End < Mine.End : k.X > Mine.X));
        if (now < lastPlace && clock > 2 && finished <= 0)
        {
            Fx.Say(Spot(Mine) + new Vector2(0, -62), T("race.pass"), Vg.Col(255, 232, 140), 1.15f, 0.8f);
            H.Note(4 + (4 - now));
        }

        lastPlace = now;
        if (Mine.End > 0)
        {
            if (finished <= 0)
            {
                place = now;
                cheer = 3;
                Fx.Party(W, place == 1 ? 90 : 40);
                Fx.Say(new Vector2(W / 2, RoadTop + 30), T("race.place", place), Vg.Col(255, 232, 140), 1.7f, 1.8f);
                H.Sound(place == 1 ? SoundCue.Win : SoundCue.Celebrate);
            }

            finished += dt;
            if (finished > 1.9f)
                End();
        }
    }

    private void Drive(Kart k, float dt, in GameInput input)
    {
        if (k.End > 0)
            return;
        if (input.Inside)
        {
            var y = Math.Clamp(input.Mouse.Y + 10, LaneY(0) - 8, LaneY(3) + 6);
            k.Y += Math.Clamp(y - k.Y, -190 * dt, 190 * dt) * (k.Air >= 0 ? 0.4f : 1);
        }

        k.Boosting = (input.Held || input.SpaceHeld) && k.Turbo > 0 && k.Stun <= 0 && k.Mud <= 0;
        k.Lane = Enumerable.Range(0, 4).MinBy(i => MathF.Abs(LaneY(i) - k.Y));
    }

    private void Think(Kart k, float dt)
    {
        k.Think -= dt;
        k.Y += Math.Clamp(LaneY(k.Lane) - k.Y, -120 * dt, 120 * dt) * (k.Air >= 0 ? 0.3f : 1);
        if (k.Think > 0)
            return;
        k.Think = H.Dice(0.22f, 0.4f);
        var (best, most) = (k.Lane, -99f);
        for (var i = 0; i < 4; i++)
        {
            var worth = -MathF.Abs(i - k.Lane) * 0.7f;
            foreach (var o in things)
            {
                var gap = o.X - k.X;
                if (o.Gone || o.Lane != i || gap is < 6 or > 190)
                    continue;
                var near = 1.4f - (gap / 190);
                worth += near * o.What switch { What.Bale => -5, What.Mud => -4, What.Ramp => 1.4f, What.Carrot => 2, _ => 0.8f };
            }

            foreach (var o in karts)
            {
                if (o != k && MathF.Abs(o.Y - LaneY(i)) < 14 && o.X - k.X is > -30 and < 80)
                    worth -= 2;
            }

            if (worth > most)
                (best, most) = (i, worth);
        }

        // De vez en cuando se despistan, más cuanto más fácil.
        if (!H.Chance(H.By(0.34, 0.2, 0.1)))
            k.Lane = Math.Clamp(best, k.Lane - 1, k.Lane + 1);
        k.Boosting = k.Turbo > (k.Boosting ? 0.05f : 0.55f) && H.Chance(H.By(0.35, 0.55, 0.8));
    }

    private void Run(Kart k, float dt)
    {
        k.Stun = Math.Max(0, k.Stun - dt);
        k.Mud = Math.Max(0, k.Mud - dt);
        k.Rush = Math.Max(0, k.Rush - dt);
        k.Bump = Math.Max(0, k.Bump - dt);
        if (k.Boosting)
            k.Turbo = Math.Max(0, k.Turbo - (dt * 0.42f));
        if (k.Turbo <= 0)
            k.Boosting = false;
        var want = k.Stun > 0 ? 40 : k.Mud > 0 ? Muddy : k.Boosting ? Fast : k.Rush > 0 ? Fast * 0.92f : Base;
        if (!k.Me)
        {
            // Si se escapan mucho aflojan, y si se quedan atrás aprietan: siempre hay carrera.
            var gap = k.X - Mine.X;
            want *= k.Pace * (gap > 170 ? 0.92f : gap < -200 ? 1.08f : 1);
        }

        if (k.End > 0)
            want = Math.Max(0, 120 - ((clock - k.End) * 70));
        k.V += (want - k.V) * (1 - MathF.Exp(-dt * (want < k.V ? 5 : 2.6f)));
        k.X += k.V * dt;
        k.Roll += k.V * dt / (23 * Size);
        if (k.Air >= 0)
        {
            k.Air += dt;
            if (k.Air > 0.8f)
            {
                k.Air = -1;
                Puff(k, 6);
                if (k.Me)
                    Fx.Shake(0.15f, 3);
            }
        }

        if (k.End <= 0 && k.X >= length)
            k.End = clock;
        if (k.Air >= 0 || k.End > 0)
            return;
        foreach (var o in things)
        {
            if (o.Gone || MathF.Abs(o.X - k.X - 6) > (o.What == What.Mud ? 26 : o.What == What.Ramp ? 16 : 22) || MathF.Abs(LaneY(o.Lane) - k.Y) > (o.What is What.Nut or What.Carrot ? 19 : 15))
                continue;
            Meet(k, o);
        }
    }

    private void Meet(Kart k, Thing o)
    {
        var at = new Vector2(ScreenX(o.X), LaneY(o.Lane));
        var seen = at.X > -40 && at.X < W + 40;
        switch (o.What)
        {
            case What.Bale when k.Bump <= 0:
                o.Gone = true;
                o.Hit = 0;
                k.Stun = 0.6f;
                k.Bump = 1.1f;
                k.Boosting = false;
                if (seen)
                    Fx.Burst(BitShape.Leaf, at + new Vector2(0, -14), 14, 150, Vg.Col(244, 206, 108), 4, 240, 0.9f);
                if (!k.Me)
                    break;
                crashes++;
                Fx.Shake(0.35f, 6);
                Fx.Say(at + new Vector2(0, -44), T("race.crash"), Vg.Col(255, 170, 130), 1.2f, 0.8f);
                H.Sound(SoundCue.Cranky);
                break;
            case What.Mud:
                if (k.Mud <= 0 && seen)
                    Fx.Burst(BitShape.Drop, at + new Vector2(0, -6), 9, 110, Vg.Col(132, 92, 66), 3.6f, 260, 0.7f);
                if (k.Mud <= 0 && k.Me)
                    H.Sound(SoundCue.Clean);
                k.Mud = 0.16f;
                break;
            case What.Ramp:
                k.Air = 0;
                k.Rush = 1.1f;
                if (!k.Me)
                    break;
                jumps++;
                Fx.Say(at + new Vector2(0, -52), T("race.jump"), Vg.Col(180, 226, 255), 1.2f, 0.8f);
                H.Sound(SoundCue.Play);
                break;
            case What.Carrot:
                o.Gone = true;
                k.Turbo = Math.Min(1, k.Turbo + 0.36f);
                if (seen)
                    Fx.Burst(BitShape.Star, at + new Vector2(0, -12), 5, 80, Vg.Col(255, 176, 92), 3, 120, 0.5f);
                if (k.Me)
                    H.Note(6);
                break;
            case What.Nut when k.Me:
                o.Gone = true;
                nuts++;
                Fx.Burst(BitShape.Star, at + new Vector2(0, -12), 4, 80, Vg.Col(255, 226, 130), 3, 140, 0.5f);
                Fx.Say(at + new Vector2(0, -30), "+1", Vg.Col(255, 244, 210), 1, 0.6f);
                H.Note(nuts % 8);
                break;
        }
    }

    /// <summary>El que llega por detrás a otro se queda pegado y le da un empujoncito; de lado, se separan.</summary>
    private void Bumps(float dt)
    {
        foreach (var a in karts)
        {
            foreach (var b in karts)
            {
                if (a == b || a.Air >= 0 || b.Air >= 0 || a.X >= b.X || b.X - a.X > 62 || MathF.Abs(a.Y - b.Y) > 13)
                    continue;
                if (a.V > b.V)
                {
                    b.V += (a.V - b.V) * 0.3f;
                    a.V = Math.Min(a.V, b.V * 0.94f);
                }

                var side = a.Y <= b.Y ? -1 : 1;
                if (a.Me)
                    b.Y = Math.Clamp(b.Y - (side * 26 * dt), LaneY(0) - 6, LaneY(3) + 6);
                else
                    a.Y = Math.Clamp(a.Y + (side * 26 * dt), LaneY(0) - 6, LaneY(3) + 6);
            }
        }
    }

    private void Puff(Kart k, int n) => Fx.Burst(BitShape.Smoke, Spot(k) + new Vector2(-14, -2), n, 50, Vg.Col(226, 196, 150), 5, -10, 0.6f);

    private void End()
    {
        var points = place switch { 1 => 24, 2 => 16, 3 => 10, _ => 5 };
        points += nuts + jumps;
        Outcome = new GameOutcome(points, GameStars.Pay(points * 0.68f, 44, 0.1f), 8 + (place == 1 ? 12 : 6) + Math.Min(6, nuts / 3f), T("race.place", place), T("race.score", nuts, jumps));
        Outcome.Facts.Add(crashes == 0 ? T("race.clean") : T("race.facts", crashes));
    }

    public override void After(float dt)
    {
        clock += dt;
        cheer = 1;
        foreach (var k in karts)
            Run(k, dt);
        cam = Mine.X;
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => Trophy(v, lastPlace), $"{(finished > 0 ? place : lastPlace)}/4", lastPlace == 1 ? Vg.Col(255, 226, 120) : 0));
        parts.Add(new HudPart(v => ItemPainter.Food(v.At(Vector2.Zero, 0, 0.62f), "kupo_nut", clock), nuts.ToString()));
        var k = Mine.Turbo;
        parts.Add(new HudPart(
            v =>
            {
                Carrot(v.At(new Vector2(-14, 1), 0.5f, 0.6f));
                Craft.Round(v, -5, -5, 28, 5, 4, Vg.Col(70, 52, 58), Craft.L, 1.8f);
                if (k > 0.04f)
                    Craft.Round(v, -3.4f, -3.4f, -3.4f + (29.8f * k), 3.4f, 3, Mine.Boosting ? Vg.Hsv(0.05f + (MathF.Sin(clock * 20) * 0.03f), 0.75f, 1) : Vg.Col(255, 158, 74));
            },
            T("race.turbo"),
            0,
            3.4f));
    }

    // ---------------- Dibujo ----------------

    private float ScreenX(float x) => (W * 0.3f) + x - cam;

    private Vector2 Spot(Kart k) => new(ScreenX(k.X), k.Y - k.Height);

    public override void Draw(Vg v, float t)
    {
        var y = RoadTop;
        FarmStage.Far(v, W, y - 34, t, cam);
        Crowd(v, y, t);
        Road(v, y, t);
        stack.Clear();
        foreach (var o in things)
        {
            var x = ScreenX(o.X);
            if (x < -50 || x > W + 50 || (o.Gone && o.Hit is < 0 or > 0.5f))
                continue;
            if (o.What == What.Mud)
                Mud(v.At(new Vector2(x, LaneY(o.Lane))), o.Seed, t);
            else
                stack.Add((LaneY(o.Lane) - (o.What == What.Ramp ? 9 : 0), () => Item(v, o, x, t)));
        }

        foreach (var k in karts)
        {
            var x = ScreenX(k.X);
            if (x > -90 && x < W + 90)
                stack.Add((k.Y + 0.1f, () => DrawKart(v, k, t)));
        }

        Arch(v, ScreenX(60), false, t);
        Arch(v, ScreenX(length), true, t);
        stack.Sort((a, b) => a.Y.CompareTo(b.Y));
        foreach (var (_, draw) in stack)
            draw();
        Front(v, t);
    }

    private void Crowd(Vg v, float y, float t)
    {
        // Talud de hierba, gradería de paja y moogles que animan.
        GameArt.Grad(v, -12, y - 36, W + 12, y + 4, Vg.Col(172, 216, 116), Vg.Col(126, 188, 96));
        var gap = 62f;
        var first = (int)MathF.Floor((cam - (W * 0.3f) - 40) / gap);
        for (var i = first; i < first + (W / gap) + 3; i++)
        {
            var x = ScreenX(i * gap);
            var kind = (int)(FarmStage.Hash(i, 61) * 6);
            if (kind < 4)
            {
                var hop = MathF.Abs(MathF.Sin((t * 5) + i)) * 4;
                GameArt.Mog(v, x, y - 13 - hop, 0.5f, GameArt.Friend(100 + (((i % 9) + 9) % 9)), GameArt.Cheer(t, i), t, i % 2 == 0, false);
                if (kind == 0)
                {
                    var flag = v.At(new Vector2(x + 16, y - 30 - hop), MathF.Sin((t * 6) + i) * 0.24f);
                    flag.Line(0, 14, 0, -14, Craft.L, 3.4f);
                    flag.Line(0, 14, 0, -14, Craft.Oak, 1.7f);
                    flag.Fan(new Vector2(7, -8), new Vector2[] { new(0, -14), new(15, -11 + (MathF.Sin(t * 9) * 1.4f)), new(0, -3) }, Vg.Hsv(FarmStage.Hash(i, 62), 0.5f, 0.96f), Craft.L, 1.3f);
                }
            }
            else if (kind == 4)
            {
                FarmStage.Bale(v.At(new Vector2(x, y - 10), 0, 0.8f), i);
            }
            else
            {
                RanchPainter.Beast(v.At(new Vector2(x, y - 12), 0, 0.52f), i % 2 == 0 ? "alpaca" : "karakul", new BeastPose(0, false, false, false, false, 1), t + i, i);
            }
        }

        var step = 34f;
        first = (int)MathF.Floor((cam - (W * 0.3f) - 40) / step);
        for (var i = first; i < first + (W / step) + 3; i++)
        {
            var x = ScreenX(i * step);
            FarmStage.Rail(v, new Vector2(x, y), new Vector2(x + step, y), 17);
            FarmStage.Post(v, x, y, 20, i % 4 == 0);
            if (i % 4 == 0)
            {
                // Banderitas entre los postes altos.
                for (var k = 0; k < 8; k++)
                {
                    var q = (k + 0.5f) / 8;
                    var (fx, fy) = (x + (q * step * 4), y - 21 + (MathF.Sin(q * MathF.PI) * 7));
                    v.Tri(fx - 4.6f, fy, fx + 4.6f, fy, fx + (MathF.Sin((t * 4) + k) * 1.2f), fy + 8, Vg.Hsv((k * 0.13f) + 0.02f, 0.48f, 0.97f), Craft.L, 1);
                }
            }
        }
    }

    private void Road(Vg v, float y, float t)
    {
        GameArt.Grad(v, -12, y + 1, W + 12, 342, Vg.Col(226, 188, 132), Vg.Col(196, 150, 100));
        v.Line(-12, y + 1, W + 12, y + 1, Vg.Col(150, 110, 78), 2);
        var from = cam - (W * 0.3f) - 30;
        for (var lane = 0; lane < 4; lane++)
        {
            // Rodadas de cada calle y, entre calle y calle, matas y piedras.
            var ly = LaneY(lane);
            foreach (var d in new[] { -9f, 3f })
            {
                v.Rect(-12, ly + d, W + 12, ly + d + 3.6f, Vg.Col(176, 130, 88, 120));
                for (var x = MathF.Floor(from / 11) * 11; x < from + W + 60; x += 11)
                    v.Line(ScreenX(x), ly + d + 0.4f, ScreenX(x) + 4, ly + d + 3.2f, Vg.Col(150, 108, 74, 150), 1.2f);
            }

            if (lane == 3)
                break;
            var mid = (ly + LaneY(lane + 1)) / 2;
            for (var i = (int)MathF.Floor(from / 29); i < ((from + W + 60) / 29) + 1; i++)
            {
                var x = ScreenX((i * 29) + (FarmStage.Hash(i, lane + 70) * 12));
                if ((i + lane) % 4 == 0)
                    v.Ellipse(x, mid - 2, 3.6f, 2.4f, Vg.Col(206, 194, 182), Vg.Col(130, 106, 92), 1.1f);
                else
                    GameArt.Tuft(v, x, mid, 6, i % 2 == 0 ? Vg.Col(128, 176, 88) : Vg.Col(154, 192, 96), t);
            }
        }

        for (var i = (int)MathF.Floor(from / 23); i < ((from + W + 60) / 23) + 1; i++)
            v.Ellipse(ScreenX(i * 23), y + 8 + (FarmStage.Hash(i, 77) * (RoadBottom - y)), 2 + (FarmStage.Hash(i, 78) * 2), 1.3f, i % 2 == 0 ? Vg.Col(240, 210, 160) : Vg.Col(168, 124, 84));
    }

    private static void Mud(Vg v, int seed, float t)
    {
        var mud = Vg.Col(126, 86, 62);
        var pts = Craft.Soft(new(-34, 0), new(-24, -9), new(-4, -11), new(18, -10), new(34, -2), new(26, 8), new(4, 11), new(-20, 9));
        v.Fan(Vector2.Zero, pts, mud, Vg.Col(78, 52, 44), 1.7f);
        v.Ellipse(-6, -2, 20, 5.4f, Vg.Lighten(mud, 0.12f));
        v.Curve(-20, -5, -8, -8.6f, 8, -7, Vg.Col(255, 240, 220, 150), 1.8f);
        for (var i = 0; i < 4; i++)
        {
            var q = ((t * 0.7f) + (i * 0.25f) + (seed * 0.1f)) % 1;
            v.Ellipse(-18 + (i * 12), 1 + (i % 2 * 3), 3.6f * q, 2.2f * q, 0, Vg.WithAlpha(Vg.Col(226, 190, 156), 1 - q), 1.3f);
        }
    }

    private void Item(Vg v, Thing o, float x, float t)
    {
        var m = v.At(new Vector2(x, LaneY(o.Lane)));
        switch (o.What)
        {
            case What.Bale when o.Gone:
                m.Ellipse(0, 0, 20, 5, Vg.WithAlpha(Vg.Col(240, 204, 112), 1 - (o.Hit * 2)));
                break;
            case What.Bale:
                FarmStage.Bale(m.At(new Vector2(0, 4)), o.Seed);
                break;
            case What.Ramp:
                // Tablones sobre una bala, con flechas que se encienden.
                var side = Vg.Darken(Craft.Oak, 0.2f);
                m.Ellipse(2, 12, 30, 5, Vg.Col(60, 40, 30, 90));
                m.Poly(new Vector2[] { new(-28, 12), new(22, -10), new(22, 12) }, side, Craft.L, 1.8f);
                m.Line(6, 11, 6, -2, Craft.L, 1.6f);
                m.Line(-10, 11, -10, 5, Craft.L, 1.6f);
                m.Poly(new Vector2[] { new(-28, 12), new(-22, -3), new(28, -25), new(22, -10) }, Vg.Lighten(Craft.Oak, 0.2f), Craft.L, 1.8f);
                for (var i = 1; i < 5; i++)
                {
                    var a = Vector2.Lerp(new(-28, 12), new(22, -10), i / 5f);
                    var b = Vector2.Lerp(new(-22, -3), new(28, -25), i / 5f);
                    m.Line(a.X, a.Y, b.X, b.Y, Vg.Darken(Craft.Oak, 0.24f), 1.3f);
                }

                for (var i = 0; i < 3; i++)
                {
                    var on = (int)(t * 6) % 3 == i;
                    var c = Vector2.Lerp(new(-25, 4), new(25, -17.5f), 0.24f + (i * 0.26f));
                    var col = on ? Vg.Col(255, 240, 130) : Vg.Col(226, 92, 88);
                    m.Line(c.X - 4, c.Y - 3.4f, c.X + 3, c.Y - 1.4f, col, 2.8f);
                    m.Line(c.X + 3, c.Y - 1.4f, c.X - 1.4f, c.Y + 5, col, 2.8f);
                }

                break;
            case What.Carrot:
                m.Ellipse(0, 2, 10, 3, Vg.Col(60, 40, 30, 80));
                var c1 = m.At(new Vector2(0, -16 - (MathF.Sin((t * 4) + o.X) * 3)), 0.3f + (MathF.Sin(t * 3) * 0.16f), 0.86f);
                c1.Circle(0, 0, 20, Vg.Col(255, 214, 130, 60));
                Carrot(c1);
                break;
            default:
                m.Ellipse(0, 2, 8, 2.6f, Vg.Col(60, 40, 30, 80));
                ItemPainter.Food(m.At(new Vector2(0, -12 - (MathF.Sin((t * 4) + (o.X * 0.05f)) * 3)), MathF.Sin(t * 2) * 0.2f, 0.5f), "kupo_nut", t);
                break;
        }
    }

    private void DrawKart(Vg v, Kart k, float t)
    {
        var at = new Vector2(ScreenX(k.X), k.Y);
        var up = k.Height;
        v.Ellipse(at.X, at.Y + 1, 32 - (up * 0.3f), 4.4f, Vg.Col(60, 40, 30, 90));
        var tilt = k.Air >= 0 ? -0.22f + (k.Air * 0.5f) : k.Stun > 0 ? MathF.Sin(k.Stun * 40) * 0.07f : k.Boosting ? -0.05f : 0;
        var m = v.At(at - new Vector2(0, up), tilt, Size);
        if (k.Boosting)
        {
            // Fuego de zanahoria por el tubo y rayas de velocidad.
            for (var i = 0; i < 3; i++)
            {
                var q = ((t * 5) + (i / 3f)) % 1;
                m.Ellipse(-52 - (q * 34), -26 - (i * 5), 12 * (1 - q), 7 * (1 - q), i == 1 ? Vg.Col(255, 238, 150, 220) : Vg.Col(255, 150, 66, 200));
                m.Line(-70 - (q * 40), -50 + (i * 22), -96 - (q * 50), -50 + (i * 22), Vg.WithAlpha(Craft.White, 0.7f * (1 - q)), 2.6f);
            }
        }

        var pose = k.Stun > 0 ? GameArt.Dizzy(t) : k.Me && cheer > 0 ? GameArt.Cheer(t) : GameArt.Idle(t, k.Lane);
        RanchPainter.Tractor(m, k.Look, FarmTool.None, k.Roll, t, k.V > 8 && k.Air < 0, 0, null, d => MogPainter.Draw(d.At(Vector2.Zero, 0, 0.9f), k.Me ? H.Look : k.Who, pose, t));
        if (k.V > 90 && k.Air < 0 && (int)(k.X / 34) != (int)((k.X - (k.V / 60)) / 34))
            Puff(k, 1);
        if (k.Mud > 0)
        {
            foreach (var (x, y, r) in new[] { (-30f, -40f, 5f), (10f, -30f, 4f), (34f, -34f, 4.6f), (-8f, -24f, 3.6f) })
                m.Ellipse(x, y, r, r * 0.8f, Vg.Col(126, 86, 62), Vg.Col(78, 52, 44), 1.4f);
        }

        if (!k.Me || finished > 0)
            return;

        // Flechita para no perderse de vista.
        var a = v.At(new Vector2(at.X - 8, at.Y - up - 66 - (MathF.Abs(MathF.Sin(t * 4)) * 4)));
        a.Tri(-6, -8, 6, -8, 0, 2, Vg.Col(255, 226, 110), Craft.L, 1.7f);
        a.Line(-3, -6.4f, 2, -6.4f, Craft.White, 1.4f);
    }

    /// <summary>Arco de salida o de meta, con los pies a los dos lados del camino y su línea a cuadros.</summary>
    private void Arch(Vg v, float x, bool goal, float t)
    {
        if (x < -120 || x > W + 120)
            return;
        // La línea cruza el camino un poco en diagonal y la portada queda detrás, de cara.
        const float lean = 14, half = 66;
        var (y0, y1) = (RoadTop + 2, RoadBottom);
        float At(float y) => x + lean - (2 * lean * (y - y0) / (y1 - y0));
        for (var i = 0; i < 12; i++)
        {
            for (var k = 0; k < 3; k++)
            {
                var (a, b) = (y0 + (i * (y1 - y0) / 12), y0 + ((i + 1) * (y1 - y0) / 12));
                var d = -12 + (k * 8);
                v.Poly(new Vector2[] { new(At(a) + d, a), new(At(a) + d + 8, a), new(At(b) + d + 8, b), new(At(b) + d, b) }, (i + k) % 2 == 0 ? Vg.Col(66, 54, 66, 215) : Vg.Col(255, 252, 244, 235));
            }
        }

        var main = goal ? Vg.Col(226, 84, 88) : Vg.Col(96, 168, 104);
        void Pole(float px, float y)
        {
            v.Ellipse(px, y + 1, 11, 3.4f, Vg.Col(60, 40, 30, 90));
            Craft.Round(v, px - 9, y - 7, px + 9, y + 2, 2.4f, Craft.Walnut, Craft.L, 1.8f);
            Craft.Round(v, px - 4.4f, y - 112, px + 4.4f, y - 5, 3, Vg.Col(252, 242, 226), Craft.L, 1.8f);
            for (var i = 0; i < 6; i++)
                v.Poly(new Vector2[] { new(px - 3.6f, y - 12 - (i * 17)), new(px + 3.6f, y - 18 - (i * 17)), new(px + 3.6f, y - 11 - (i * 17)), new(px - 3.6f, y - 5 - (i * 17)) }, main);
            v.Line(px - 2.4f, y - 109, px - 2.4f, y - 9, Vg.Col(255, 255, 255, 170), 1.2f);
            GardenPainter.FatStar(v, px, y - 119, 10.5f, Craft.L);
            GardenPainter.FatStar(v, px, y - 119, 8.4f, Craft.Gold);
            for (var i = 0; i < 3; i++)
                MogPainter.Blossom(v, px - 6 + (i * 6), y - 8, 3.4f, i == 1 ? Vg.Col(255, 226, 120) : Vg.Col(255, 178, 204), Craft.Gold, Craft.L);
        }

        var c = At(y0);
        stack.Add((y0 - 1, () =>
        {
            Pole(c - half, y0);
            Pole(c + half, y0);

            // La pancarta ondea de un poste al otro: orla dorada, cuadros a los lados y el emblema en el centro.
            const int n = 16;
            Vector2 Edge(float k, float down) => new(c - half + (k * half * 2), y0 - 106 + down + (MathF.Sin((k * 7) + (t * 3)) * 1.6f) + (MathF.Sin(k * MathF.PI) * 5));
            void Band(float a, float b, uint col)
            {
                for (var i = 0; i < n; i++)
                    v.Dl.AddQuadFilled(v.P(Edge(i / (float)n, a)), v.P(Edge((i + 1) / (float)n, a)), v.P(Edge((i + 1) / (float)n, b)), v.P(Edge(i / (float)n, b)), col);
            }

            Band(-1.6f, 39.6f, Craft.L);
            Band(0, 38, Craft.Gold);
            Band(3, 35, main);
            Band(3, 10, Vg.Lighten(main, 0.2f));
            Band(30, 35, Vg.Darken(main, 0.16f));
            for (var i = 0; i < n; i++)
            {
                if (i is > 4 and < 11)
                    continue;
                for (var r = 0; r < 4; r++)
                {
                    if ((i + r) % 2 != 0)
                        continue;
                    var (a, b, y) = (i / (float)n, (i + 1) / (float)n, 3 + (r * 8f));
                    v.Dl.AddQuadFilled(v.P(Edge(a, y)), v.P(Edge(b, y)), v.P(Edge(b, y + 8)), v.P(Edge(a, y + 8)), Vg.Col(255, 252, 244));
                }
            }

            // Flecos con borlas.
            for (var i = 0; i <= n; i += 2)
            {
                var e = Edge(i / (float)n, 40);
                v.Line(e.X, e.Y, e.X, e.Y + 5, Craft.L, 3);
                v.Line(e.X, e.Y, e.X, e.Y + 5, Craft.Gold, 1.5f);
                v.Circle(e.X, e.Y + 7, 2.6f, i % 4 == 0 ? Vg.Col(255, 178, 204) : Vg.Col(150, 200, 246), Craft.L, 1.1f);
            }

            var mid = v.At(Edge(0.5f, 19), 0, 1.24f);
            foreach (var s in new[] { -1, 1 })
            {
                for (var i = 0; i < 3; i++)
                    MogPainter.Leaf(mid.At(new Vector2(s * 12, 5 - (i * 5)), s * (0.7f + (i * 0.3f))), new Vector2(s * 5, -7), 4, i % 2 == 0 ? Vg.Col(120, 186, 96) : Vg.Col(156, 208, 110), Craft.L);
            }

            mid.Circle(0, 0, 15, Vg.Col(255, 248, 226), Craft.L, 1.7f);
            mid.Circle(0, 0, 12.4f, Vg.Col(255, 236, 184), Craft.Gold, 1.4f);
            if (goal)
                Trophy(mid.At(new Vector2(0, 1)), 1);
            else
                ItemPainter.Food(mid.At(Vector2.Zero, MathF.Sin(t * 2) * 0.12f, 0.6f), "kupo_nut", t);
        }));
        stack.Add((y1 + 1, () =>
        {
            // Mojón con su banderín, delante.
            var b = v.At(new Vector2(At(y1) - 2, y1 + 3));
            b.Ellipse(0, 0, 10, 3, Vg.Col(60, 40, 30, 90));
            b.Line(0, 0, 0, -44, Craft.L, 5);
            b.Line(0, 0, 0, -44, Vg.Col(252, 242, 226), 2.8f);
            var w = MathF.Sin(t * 5) * 2;
            b.Fan(new Vector2(10, -34), new Vector2[] { new(1, -44), new(24, -37 + w), new(1, -27) }, main, Craft.L, 1.6f);
            b.Star(8, -35.4f, 3.4f, Craft.White, 0.2f);
            b.Circle(0, -45, 3.4f, Craft.Gold, Craft.L, 1.3f);
        }));
    }

    private void Front(Vg v, float t)
    {
        GameArt.Ground(v, W, x => Math.Max(RoadBottom + 10, 316) + (MathF.Sin((x + cam) * 0.05f) * 2), 342, Vg.Col(104, 168, 84), Vg.Col(66, 118, 62), 1.8f);
        var from = cam * 1.25f;
        for (var i = (int)MathF.Floor((from - 40) / 26); i < ((from + W + 40) / 26) + 1; i++)
        {
            var x = (i * 26) - from;
            if (((i % 6) + 6) % 6 == 0)
                GameArt.Flower(v, x, 334, 17, FarmStage.Hash(i, 81) < 0.5f ? Vg.Col(255, 188, 206) : Vg.Col(255, 236, 140), t);
            else
                GameArt.Tuft(v, x, 334, 13 + (FarmStage.Hash(i, 82) * 7), Vg.Col(84, 148, 74), t);
        }
    }

    private static void Carrot(Vg v)
    {
        for (var i = -1; i <= 1; i++)
            MogPainter.Leaf(v.At(new Vector2(0, -8), i * 0.5f), new Vector2(0, -13), 5, i == 0 ? Vg.Col(140, 200, 96) : Vg.Col(104, 172, 84), Craft.L);
        var col = Vg.Col(255, 150, 66);
        v.Fan(new Vector2(0, 0), Craft.Soft(new(-8, -6), new(0, -10), new(8, -6), new(5, 7), new(0, 18), new(-5, 7)), col, Craft.L, 1.7f);
        foreach (var (x0, x1, y) in new[] { (-6f, -1f, -1f), (1.6f, 5.6f, 3f), (-3.6f, 0f, 8f) })
            v.Line(x0, y, x1, y + 0.6f, Vg.Darken(col, 0.24f), 1.4f);
        v.Curve(-4.6f, -5, -4, 0, -2.4f, 5, Vg.Col(255, 220, 170), 1.6f);
    }

    private static void Trophy(Vg v, int place)
    {
        var col = place switch { 1 => Vg.Col(255, 212, 92), 2 => Vg.Col(216, 222, 236), 3 => Vg.Col(222, 154, 104), _ => Vg.Col(168, 156, 160) };
        foreach (var s in new[] { -1, 1 })
            v.Arc(s * 6.4f, -4, 4, 4.4f, 0, MathF.Tau, Craft.L, 3.6f);
        foreach (var s in new[] { -1, 1 })
            v.Arc(s * 6.4f, -4, 4, 4.4f, 0, MathF.Tau, col, 1.7f);
        v.Fan(new Vector2(0, -4), Craft.Soft(new(-7, -10), new(7, -10), new(6, -1), new(0, 4), new(-6, -1)), col, Craft.L, 1.6f);
        v.Rect(-1.6f, 3, 1.6f, 7, col, Craft.L, 1.2f);
        Craft.Round(v, -6, 6, 6, 10, 1.4f, Craft.Walnut, Craft.L, 1.4f);
        v.Line(-3.6f, -7.6f, -3, -2, Craft.White, 1.6f);
    }

    /// <summary>La escena de su tarjeta.</summary>
    public static void Banner(Vg v, float w, MogLook look, bool lit, float t)
    {
        var go = t * (lit ? 120 : 60);
        FarmStage.Far(v, w, 46, t, go);
        GameArt.Grad(v, 0, 44, w, 60, Vg.Col(172, 216, 116), Vg.Col(126, 188, 96));
        for (var i = 0; i < (w / 24) + 2; i++)
        {
            var x = (i * 24) - (go % 24);
            FarmStage.Rail(v, new Vector2(x, 58), new Vector2(x + 24, 58), 13);
            FarmStage.Post(v, x, 58, 15);
        }

        GameArt.Grad(v, 0, 58, w, 104, Vg.Col(226, 188, 132), Vg.Col(196, 150, 100));
        for (var i = 0; i < (w / 13) + 2; i++)
        {
            foreach (var y in new[] { 70f, 78f, 88f, 97f })
                v.Line((i * 13) - (go % 13), y, (i * 13) - (go % 13) + 5, y + 2, Vg.Col(160, 116, 80, 150), 1.4f);
        }

        void Kart(float x, float y, TractorLook k, MogLook who, float seed)
        {
            var m = v.At(new Vector2(x + (MathF.Sin((t * 1.3f) + seed) * 9), y), 0, 0.44f);
            for (var i = 0; i < 3 && lit; i++)
            {
                var q = ((t * 5) + (i / 3f)) % 1;
                m.Line(-70 - (q * 40), -50 + (i * 22), -96 - (q * 50), -50 + (i * 22), Vg.WithAlpha(Craft.White, 0.8f * (1 - q)), 3);
            }

            RanchPainter.Tractor(m, k, FarmTool.None, go / 10, t, true, 0, null, d => MogPainter.Draw(d.At(Vector2.Zero, 0, 0.9f), who, GameArt.Idle(t, seed), t));
        }

        Kart(w * 0.72f, 78, TractorLook.New("chocobo"), GameArt.Friend(51), 2);
        Kart(w * 0.34f, 96, TractorLook.New("old"), look, 0);
    }
}
