using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>«Sacude el árbol»: la escena, el moogle con su cesta y los marcadores. Las reglas están en <see cref="TreeShake"/>.</summary>
public sealed partial class GardenView
{
    /// <summary>Tamaño del moogle y altura (en la escena) del pie del árbol.</summary>
    private const float ShakeMog = 0.8f, TreeFoot = 288;

    private readonly List<Bit> bits = new();
    private readonly List<Flight> flights = new();
    private readonly List<string> carried = new();
    private readonly int[] grades = new int[TreeShake.Pushes];
    private TreeShake? shake;
    private int shakeRound;
    private float strain;
    private float birdT;
    private float laughT;
    private float catchT;
    private float cheerT;
    private float crateBump;
    private float fullT;

    private enum BitKind
    {
        Leaf,
        Star,
        Drop,
        Ring,
    }

    /// <summary>Una hoja, chispa o gota que salta; <c>Ring</c> es una onda que se abre.</summary>
    private record struct Bit(BitKind Kind, Vector2 Pos, Vector2 Vel, float Life, uint Col, float Seed);

    /// <summary>Fruta que vuela de la cesta al cajón.</summary>
    private record struct Flight(string Crop, Vector2 From, Vector2 To, float Age);

    /// <summary>Empieza «Sacude el árbol» (la energía ya la ha cobrado el huerto).</summary>
    public void StartTreeGame()
    {
        shake = new TreeShake();
        bits.Clear();
        flights.Clear();
        carried.Clear();
        Array.Clear(grades);
        shakeRound = 0;
        birdT = laughT = catchT = cheerT = crateBump = fullT = strain = 0;
        jobs.Clear();
        job = null;
        working = false;
    }

    /// <summary>Un paso del juego y su dibujo, a toda la escena.</summary>
    private void DrawShake(ImDrawListPtr dl, Vector2 min, Vector2 size, bool hovered, bool raining, float dt, float t)
    {
        if (shake is not { } g)
            return;
        var service = plugin.Service;
        var sim = service.Sim;
        var max = min + size;
        var s = size.Y / 330f;
        var width = size.X / s;
        var look = service.Look() with { Busy = true };
        g.Half = Math.Min(width / 2, 268);
        g.CatchY = TreeShake.Floor - ((MogPainter.HeightOf(sim.Pet.Stage) + 12) * ShakeMog);
        service.Animator.AllowWander = false;
        service.Animator.Hold = false;
        service.Animator.ExternalWalk = 0;

        if (sim.Pet.Sleeping)
            g.Stop();
        var mouse = (ImGui.GetMousePos() - min) / s;
        var goal = mouse.X > -500 && mouse.X < width + 500 ? mouse.X - (width / 2) : g.X;
        carried.Clear();
        carried.AddRange(g.Basket);
        g.Update(dt, goal, hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left));
        if (g.Round != shakeRound)
        {
            shakeRound = g.Round;
            Array.Clear(grades);
        }

        Tick(dt);
        Listen(g, sim);

        // Fondo, árbol y luz de la hora. Lo que hay que ver bien (fruta, moogle y cajón) va por delante de la luz.
        var season = Seasons.Now;
        var v = new Vg(dl, min, s);
        var o = v.At(new Vector2(width / 2, 0));
        ScenePainter.GardenSky(dl, min, max, t, raining);
        ScenePainter.SealLights(dl);
        GardenPainter.Fence(v, null, -10, width + 10, 166, t);
        ScenePainter.SealLights(dl);
        var mood = birdT <= 0 && g.Phase == ShakePhase.Enter && g.Clock < 0.9f ? TreeMood.Asleep : laughT > 0 || g.Phase is ShakePhase.Rain or ShakePhase.Done ? TreeMood.Laughing : TreeMood.Awake;
        GardenPainter.GreatTree(o.At(new Vector2(0, TreeFoot)), g.CanopyHalf + 12, g.Sway, mood, laughT > 0 ? 1 : 0.35f, season, birdT, t);
        ScenePainter.SealLights(dl);
        if (raining)
            dl.AddRectFilled(min, max, Vg.Col(60, 70, 95, 60));
        ScenePainter.Lighting(dl, min, max, "garden", t);

        foreach (var f in g.Fruits.Where(f => !f.Falling))
            Hanging(o, g, f, t);
        foreach (var f in g.Fruits)
            Landing(o, g, f, t);
        GardenPainter.FruitCrate(o.At(new Vector2(g.CrateX, 296)), g.Crate, crateBump, t);
        if (g.Phase == ShakePhase.Rain && g.Basket.Count >= TreeShake.Capacity - 2)
            CrateArrow(o, g, t);
        foreach (var (x, left) in g.Swarms)
            GardenPainter.Swarm(o.At(new Vector2(x, 300)), left, t);
        DrawShaker(o, g, look, sim.Pet.Stage, dt, t);
        foreach (var f in g.Fruits.Where(f => f.Falling))
        {
            var tilt = f.Floaty && !f.Bounced ? MathF.Cos(f.Air * 3.2f) * -0.24f : f.Kind == TreeFruitKind.Hive ? MathF.Sin(f.Turn) * 0.2f : MathF.Sin(f.Turn * 0.8f) * 0.7f;
            GardenPainter.TreeFruitArt(o.At(f.Pos, tilt), f.Kind, f.Crop, f.Floaty && !f.Bounced, t);
        }

        foreach (var f in flights)
        {
            var k = Math.Clamp(f.Age / 0.45f, 0, 1);
            var at = Vector2.Lerp(f.From, f.To, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 46);
            GardenPainter.Produce(o.At(at, k * 5, 0.5f), f.Crop, t);
        }

        DrawBits(o);
        DrawPops(v, dt, t);
        if (raining)
            Rain(v, width, t);
        else
            GardenPainter.SeasonAmbience(v, width, 340, t, season, ScenePainter.LightAt(ScenePainter.Hour).Item1);
        if (g.Phase == ShakePhase.Push)
            PowerBar(o, g, t);
        ShakeHud(dl, min, max, g, t);
        if (g.Finished)
            EndTreeGame(sim, g);
    }

    // ---------------- Lo que pasa ----------------

    private void Tick(float dt)
    {
        if (birdT > 0)
            birdT += dt;
        laughT = Math.Max(0, laughT - dt);
        catchT = Math.Max(0, catchT - dt);
        cheerT = Math.Max(0, cheerT - dt);
        fullT = Math.Max(0, fullT - dt);
        crateBump = Math.Max(0, crateBump - (dt * 3));
        for (var i = flights.Count - 1; i >= 0; i--)
        {
            var f = flights[i] with { Age = flights[i].Age + dt };
            if (f.Age > 0.45f)
                flights.RemoveAt(i);
            else
                flights[i] = f;
        }

        for (var i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            b.Life -= dt;
            b.Pos += b.Vel * dt;
            if (b.Kind == BitKind.Leaf)
                b.Vel = new Vector2((b.Vel.X * MathF.Exp(-dt * 1.6f)) + (MathF.Cos((b.Life * 4) + b.Seed) * 60 * dt), Math.Min(46, b.Vel.Y + (150 * dt)));
            else if (b.Kind != BitKind.Ring)
                b.Vel += new Vector2(0, 240 * dt);
            if (b.Life <= 0 || b.Pos.Y > 312)
                bits.RemoveAt(i);
            else
                bits[i] = b;
        }
    }

    private void Listen(TreeShake g, PetSim sim)
    {
        var sounds = plugin.Service.Sounds;
        while (g.Cues.TryDequeue(out var cue))
        {
            g.CueAt.TryDequeue(out var at);
            switch (cue)
            {
                case ShakeCue.Weak or ShakeCue.Good or ShakeCue.Perfect:
                {
                    var q = g.PushGrade;
                    grades[Math.Clamp(g.PushDone - 1, 0, TreeShake.Pushes - 1)] = q;
                    Leaves(g, 6 + (q * 9));
                    laughT = 0.4f + (q * 0.35f);
                    if (birdT <= 0)
                        birdT = 0.01f;
                    Word(new Vector2(0, 150), Loc.T("tree.push" + q), q switch { 3 => Vg.Col(255, 226, 110), 2 => Vg.Col(176, 240, 150), _ => Vg.Col(226, 226, 236) }, 1.1f);
                    if (q == 3)
                        Sparks(new Vector2(-12, 250), 14, 150, Vg.Col(255, 226, 120));
                    bits.Add(new Bit(BitKind.Ring, new Vector2(-18, 256), Vector2.Zero, 0.4f, Vg.Col(255, 255, 255, 200), 10 + (q * 9)));
                    sounds.Play(q == 3 ? SoundCue.Celebrate : q == 2 ? SoundCue.Play : SoundCue.Click);
                    break;
                }

                case ShakeCue.Loose:
                    Burst(at, 4, 40, LeafColor());
                    break;
                case ShakeCue.Catch or ShakeCue.Golden:
                    catchT = 0.22f;
                    Word(at + new Vector2(0, -16), g.Combo is > 0 and var n && n % 5 == 0 ? Loc.T("tree.combo", n) : "+1", cue == ShakeCue.Golden ? Vg.Col(255, 222, 96) : Vg.Col(255, 255, 255), 0.8f);
                    Sparks(at, cue == ShakeCue.Golden ? 18 : 5, cue == ShakeCue.Golden ? 140 : 80, cue == ShakeCue.Golden ? Vg.Col(255, 222, 96) : Vg.Col(255, 250, 214));
                    sounds.Play(cue == ShakeCue.Golden ? SoundCue.Coin : SoundCue.Click);
                    break;
                case ShakeCue.Full:
                    if (fullT <= 0)
                        Word(at + new Vector2(0, -18), Loc.T("tree.full"), Vg.Col(255, 190, 120), 1.2f);
                    fullT = 1.2f;
                    break;
                case ShakeCue.Bounce:
                    Burst(at, 5, 60, Vg.Col(150, 206, 108));
                    bits.Add(new Bit(BitKind.Ring, at, Vector2.Zero, 0.35f, Vg.Col(255, 255, 255, 170), 14));
                    break;
                case ShakeCue.Splat:
                    Splash(at, 8, Vg.Col(240, 130, 110));
                    break;
                case ShakeCue.RottenSplat:
                    Splash(at, 9, Vg.Col(130, 112, 66));
                    break;
                case ShakeCue.Rotten:
                    Splash(at, 9, Vg.Col(130, 112, 66));
                    Word(at + new Vector2(0, -20), Loc.T("tree.rotten"), Vg.Col(214, 196, 130), 1.3f);
                    sounds.Play(SoundCue.Cranky);
                    break;
                case ShakeCue.HiveBreak:
                    Splash(at, 10, Vg.Col(246, 190, 84));
                    break;
                case ShakeCue.Stung:
                    Splash(at, 8, Vg.Col(246, 190, 84));
                    Word(at + new Vector2(0, -20), Loc.T("tree.stung"), Vg.Col(255, 214, 96), 1.3f);
                    sounds.Play(SoundCue.Sad);
                    break;
                case ShakeCue.Deliver:
                    for (var i = 0; i < carried.Count; i++)
                        flights.Add(new Flight(carried[i], new Vector2(g.X + ((i % 4 * 6) - 9), g.CatchY - 4), new Vector2(g.CrateX + ((i % 5 * 8) - 16), 258), -i * 0.05f));
                    crateBump = 1;
                    cheerT = 0.6f;
                    Word(at + new Vector2(0, -30), Loc.T("tree.saved", carried.Count), Vg.Col(176, 240, 150), 1.2f);
                    sounds.Play(SoundCue.Buy);
                    break;
                case ShakeCue.Dash:
                    Burst(at, 5, 60, Vg.Col(226, 206, 170));
                    break;
                case ShakeCue.Streak:
                    Sparks(at, 16, 110, Vg.Col(255, 222, 96));
                    Word(at + new Vector2(0, -18), Loc.T("tree.streak"), Vg.Col(255, 226, 110), 1.5f);
                    laughT = 1.2f;
                    sounds.Play(SoundCue.Celebrate);
                    break;
                case ShakeCue.End:
                    if (g.Caught > 0)
                    {
                        Sparks(at, 24, 180, Vg.Col(255, 226, 120));
                        Leaves(g, 24);
                    }

                    sounds.Play(g.Caught > 0 ? SoundCue.Win : SoundCue.Sad);
                    break;
            }
        }
    }

    private static uint LeafColor() => Seasons.Now switch { Season.Autumn => Vg.Col(238, 154, 78), Season.Winter => Vg.Col(222, 236, 244), Season.Spring => Vg.Col(255, 206, 222), _ => Vg.Col(126, 196, 92) };

    private float Dice(float from, float to) => from + ((float)rng.NextDouble() * (to - from));

    private void Leaves(TreeShake g, int n)
    {
        for (var i = 0; i < n && bits.Count < 140; i++)
            bits.Add(new Bit(BitKind.Leaf, new Vector2(Dice(-1, 1) * g.CanopyHalf, Dice(80, 150)), new Vector2(Dice(-50, 50), Dice(-30, 20)), Dice(2.4f, 4.4f), i % 3 == 0 ? Vg.Lighten(LeafColor(), 0.3f) : LeafColor(), Dice(0, 6)));
    }

    private void Burst(Vector2 at, int n, float force, uint col)
    {
        for (var i = 0; i < n && bits.Count < 140; i++)
            bits.Add(new Bit(BitKind.Leaf, at, new Vector2(Dice(-force, force), Dice(-force, 0)), Dice(0.7f, 1.4f), i % 2 == 0 ? col : Vg.Lighten(col, 0.3f), Dice(0, 6)));
    }

    private void Sparks(Vector2 at, int n, float force, uint col)
    {
        for (var i = 0; i < n && bits.Count < 140; i++)
        {
            var (sin, cos) = MathF.SinCos(Dice(0, MathF.Tau));
            bits.Add(new Bit(BitKind.Star, at, new Vector2(cos * force, (sin * force) - (force * 0.4f)) * Dice(0.4f, 1), Dice(0.4f, 0.9f), i % 3 == 0 ? Vg.Lighten(col, 0.5f) : col, Dice(0, 6)));
        }
    }

    private void Splash(Vector2 at, int n, uint col)
    {
        for (var i = 0; i < n && bits.Count < 140; i++)
            bits.Add(new Bit(BitKind.Drop, at, new Vector2(Dice(-80, 80), Dice(-130, -40)), Dice(0.4f, 0.8f), i % 3 == 0 ? Vg.Lighten(col, 0.3f) : col, Dice(1.4f, 3)));
    }

    /// <summary>Palabra que sube y se borra (x desde el centro de la escena).</summary>
    private void Word(Vector2 at, string text, uint col, float life)
        => words.Add((at, text, col, life, life));

    private readonly List<(Vector2 At, string Text, uint Col, float Left, float Life)> words = new();

    private void DrawBits(Vg o)
    {
        foreach (var b in bits)
        {
            var col = Vg.WithAlpha(b.Col, Math.Min(1, b.Life * 2.4f));
            switch (b.Kind)
            {
                case BitKind.Leaf:
                    var e = o.At(b.Pos, (b.Life * 2.6f) + b.Seed);
                    e.Ellipse(0, 0, 3.8f, 1.9f, col, Vg.WithAlpha(Vg.Darken(b.Col, 0.4f), Math.Min(0.7f, b.Life * 2)), 0.6f);
                    break;
                case BitKind.Star:
                    o.Star(b.Pos.X, b.Pos.Y, 1.6f + (b.Life * 4), col, b.Life * 5);
                    break;
                case BitKind.Drop:
                    o.Circle(b.Pos.X, b.Pos.Y, b.Seed, col);
                    break;
                default:
                    var k = 1 - Math.Clamp(b.Life / 0.4f, 0, 1);
                    o.Arc(b.Pos.X, b.Pos.Y, b.Seed * (0.4f + k), b.Seed * (0.4f + k) * 0.6f, 0, MathF.Tau, Vg.WithAlpha(b.Col, 1 - k), 2.2f);
                    break;
            }
        }

        var dt = Math.Min(0.1f, ImGui.GetIO().DeltaTime);
        for (var i = words.Count - 1; i >= 0; i--)
        {
            var w = words[i];
            w.Left -= dt;
            if (w.Left <= 0)
            {
                words.RemoveAt(i);
                continue;
            }

            words[i] = w;
            var age = w.Life - w.Left;
            var size = 17 * Math.Clamp(0.5f + (age * 6), 0.5f, 1);
            var alpha = Math.Min(1, w.Left * 3);
            var px = Math.Max(size * o.Scale, ImGui.GetFontSize() * 0.95f);
            var wide = UiKit.Measure(w.Text, px);
            var at = o.P(w.At.X, w.At.Y - (age * 26)) - (wide / 2);
            UiKit.WriteOutlined(o.Dl, w.Text, px, at, Vg.WithAlpha(w.Col, alpha), Vg.WithAlpha(MogPainter.Line, alpha), px * 0.09f);
        }
    }

    // ---------------- La fruta ----------------

    private static void Hanging(Vg o, TreeShake g, TreeFruit f, float t)
    {
        var spot = g.SpotOf(f.Slot);
        var h = TreeFoot - spot.Y;
        var at = new Vector2(spot.X + TreeShake.Bend(h, g.Sway), spot.Y);
        var turn = (g.Sway * 0.014f) + (MathF.Sin((t * 1.5f) + f.Slot) * 0.05f);
        if (f.Loose >= 0)
        {
            // Se está soltando: tiembla cada vez más.
            var k = f.Loose / TreeShake.LooseTime;
            turn += MathF.Sin(t * 34) * 0.36f * k;
            at.Y += k * 4;
        }

        var grow = f.Grow < 1 ? MathF.Sin(f.Grow * MathF.PI * 0.62f) / MathF.Sin(MathF.PI * 0.62f) : 1;
        if (grow <= 0.02f)
            return;
        var stem = o.At(at + new Vector2(0, -13), turn);
        stem.Line(0, -7, 0, 4, MogPainter.Line, 2.6f);
        stem.Line(0, -7, 0, 4, Vg.Col(134, 98, 62), 1.2f);
        GardenPainter.TreeFruitArt(stem.At(new Vector2(0, 13), 0, grow), f.Kind, f.Crop, false, t);
    }

    /// <summary>Sombra donde va a caer: crece al acercarse. Roja y con una cruz si no hay que cogerla.</summary>
    private static void Landing(Vg o, TreeShake g, TreeFruit f, float t)
    {
        if (f.Loose < 0 && !f.Falling)
            return;
        var spot = g.SpotOf(f.Slot);
        var x = f.Falling ? f.Pos.X : spot.X;
        var k = f.Falling ? Math.Clamp((f.Pos.Y - spot.Y) / (TreeShake.Floor - spot.Y), 0, 1) : 0;
        var bad = f.Kind is TreeFruitKind.Rotten or TreeFruitKind.Hive;
        var col = bad ? Vg.Col(214, 44, 52) : f.Kind == TreeFruitKind.Golden ? Vg.Col(255, 206, 60) : Vg.Col(24, 34, 30);
        var r = 8 + (k * 8);
        var alpha = 0.3f + (k * 0.4f);
        o.Ellipse(x, 304, r, r * 0.3f, Vg.WithAlpha(col, alpha), Vg.WithAlpha(bad ? Vg.Col(255, 120, 110) : Vg.Col(255, 255, 255), alpha * 0.9f), 1);
        if (!bad)
            return;
        var c = Vg.WithAlpha(Vg.Col(255, 240, 230), 0.5f + (0.5f * MathF.Abs(MathF.Sin(t * 7))));
        o.Line(x - 4, 302.4f, x + 4, 305.6f, c, 1.8f);
        o.Line(x + 4, 302.4f, x - 4, 305.6f, c, 1.8f);
    }

    private static void CrateArrow(Vg o, TreeShake g, float t)
    {
        var y = 226 + (MathF.Sin(t * 7) * 4);
        o.Poly(new Vector2[] { new(g.CrateX - 4, y - 14), new(g.CrateX + 4, y - 14), new(g.CrateX + 4, y - 3), new(g.CrateX - 4, y - 3) }, Vg.Col(255, 222, 96), MogPainter.Line, 1.4f);
        o.Tri(g.CrateX - 10, y - 4, g.CrateX + 10, y - 4, g.CrateX, y + 7, Vg.Col(255, 222, 96), MogPainter.Line, 1.4f);
    }

    // ---------------- El moogle ----------------

    private void DrawShaker(Vg o, TreeShake g, MogLook look, Stage stage, float dt, float t)
    {
        var pose = MogPose.Neutral;
        var speed = g.Speed;
        var run = Math.Clamp(MathF.Abs(speed) / 190, 0, 1);
        var dir = MathF.Sign(speed);
        var pushing = g.Phase == ShakePhase.Push;
        var holding = !pushing && g.Phase != ShakePhase.Done && !(g.Phase == ShakePhase.Enter && g.Round == 0);
        strain += ((speed * 0.0011f) - strain) * (1 - MathF.Exp(-dt * 12));
        pose.Tilt = Math.Clamp(strain, -0.34f, 0.34f);
        pose.Bob = -MathF.Abs(MathF.Sin(t * 14)) * 5 * run;
        pose.Wing = MathF.Sin(t * (g.Dashing ? 44 : 10)) * (g.Dashing ? 0.9f : 0.25f);
        pose.LookX = dir * run * 0.8f;
        pose.FootL = new Vector2(MathF.Sin(t * 14) * 4, -Math.Max(0, MathF.Cos(t * 14)) * 4) * run;
        pose.FootR = new Vector2(-MathF.Sin(t * 14) * 4, -Math.Max(0, -MathF.Cos(t * 14)) * 4) * run;
        pose.Eyes = Eyes.Open;
        pose.Mouth = Mouth.Smile;

        if (pushing)
        {
            // Agarrado al tronco: coge impulso con la marca y, al empujar, se echa encima.
            var lunge = g.PushAge is >= 0 and < 0.4f ? MathF.Sin(Math.Clamp(g.PushAge / 0.4f, 0, 1) * MathF.PI) : 0;
            pose.HandR = new Vector2(27, -38);
            pose.HandL = new Vector2(19, -26);
            pose.ReachL = pose.ReachR = 1;
            pose.X = (lunge * 7) - 2 + (g.Sway * 0.12f);
            pose.Tilt = 0.06f - (0.13f * (1 - MathF.Abs(g.Marker)) * (lunge > 0 ? 0 : 1)) + (lunge * 0.24f);
            pose.Squash = lunge * 0.07f;
            pose.LookX = 0.9f;
            pose.LookY = -0.5f;
            pose.Wing = lunge > 0 ? MathF.Sin(t * 40) * 0.8f : MathF.Sin(t * 6) * 0.2f;
            pose.Eyes = lunge > 0.2f ? Eyes.Tight : g.PushAge >= 0 && g.PushGrade >= 2 && g.PushAge < 0.9f ? Eyes.Happy : Eyes.Open;
            pose.Mouth = lunge > 0.2f || (g.PushAge >= 0 && g.PushGrade == 3 && g.PushAge < 0.9f) ? Mouth.Open : Mouth.Smile;
            pose.Brow = lunge > 0 ? 0.7f : 0.2f;
        }
        else if (holding)
        {
            // La cesta en alto, cogida con las dos manos; mira a la fruta que baja.
            pose.ArmL = pose.ArmR = 26;
            var next = g.Fruits.Where(f => f.Falling && f.Vel.Y > 0 && f.Pos.Y < g.CatchY).OrderByDescending(f => f.Pos.Y).FirstOrDefault();
            if (next != null)
            {
                pose.LookX = Math.Clamp((next.Pos.X - g.X) / 60, -1, 1);
                pose.LookY = -0.8f;
            }

            var grab = catchT > 0 ? MathF.Sin(catchT / 0.22f * MathF.PI) : 0;
            pose.Dip = grab * 3;
            pose.Squash = grab * 0.06f;
            pose.Eyes = catchT > 0 || cheerT > 0 ? Eyes.Happy : Eyes.Open;
            pose.Mouth = catchT > 0 || run > 0.5f || next != null ? Mouth.Open : Mouth.Smile;
            pose.Jump = cheerT > 0 ? MathF.Abs(MathF.Sin(cheerT * 10)) * 8 : 0;
        }

        if (g.Phase == ShakePhase.Done)
        {
            var won = g.Caught > 0;
            pose.ArmL = pose.ArmR = won ? 24 + (MathF.Sin(t * 12) * 4) : 0;
            pose.Jump = won ? MathF.Abs(MathF.Sin(g.Clock * 6)) * 16 : 0;
            pose.Eyes = !won ? Eyes.Sad : g.Caught >= 12 ? Eyes.Star : Eyes.Happy;
            pose.Mouth = won ? Mouth.Open : Mouth.Frown;
            pose.LookX = 0;
        }
        else if (g.Dizzy > 0)
        {
            pose.Eyes = Eyes.Dizzy;
            pose.Mouth = Mouth.Frown;
            pose.Tilt = MathF.Sin(t * 9) * 0.13f;
            pose.X = MathF.Sin(t * 9) * 3;
        }
        else if (g.Stung > 0)
        {
            pose.Eyes = Eyes.Tight;
            pose.Mouth = Mouth.Open;
            pose.X = MathF.Sin(t * 46) * 1.5f;
        }

        var feet = new Vector2(g.X, TreeShake.Floor);
        o.Ellipse(feet.X, 302, 22 - (pose.Jump * 0.4f), 4.6f, Vg.Col(26, 30, 34, 90));
        if (g.Dashing)
        {
            for (var i = 0; i < 4; i++)
                o.Line(feet.X - (dir * (20 + (i * 4))), 290 - (i * 17), feet.X - (dir * (46 + (i % 2 * 14))), 290 - (i * 17), Vg.Col(255, 255, 255, 190 - (i * 26)), 2.6f);
        }

        var m = o.At(feet, 0, ShakeMog);
        MogPainter.Draw(m, look, pose, t);
        var hands = MogPainter.HandsAt(look, pose);
        if (holding)
        {
            var tall = MogPainter.HeightOf(stage);
            var k = MathF.Max(0.8f, MoogleSize(stage));
            var spot = Vector2.Transform(new Vector2(pose.X, -tall - 6 + (pose.Dip * 1.2f)), Matrix3x2.CreateRotation(pose.Tilt)) + new Vector2(0, (pose.Bob - pose.Jump) * k);
            var basket = m.At(spot, pose.Tilt * 0.8f, 1.95f);
            for (var i = 0; i < g.Basket.Count; i++)
            {
                var (row, col) = i < 4 ? (0, i - 1.5f) : i < 7 ? (1, i - 5f) : (2, i - 7f);
                var fruit = basket.At(new Vector2(col * 4.6f, -5 - (row * 3.8f)), (i * 0.9f % 1.2f) - 0.6f, 0.26f);
                GardenPainter.TreeFruitArt(fruit, g.GoldInBasket(i) ? TreeFruitKind.Golden : TreeFruitKind.Good, g.Basket[i], false, t);
            }

            GardenPainter.Basket(basket);
            foreach (var side in stackalloc[] { -1f, 1f })
                TacklePainter.Fist(m, look, spot + new Vector2(side * 19, 5), hands.R, t);
        }
        else if (pushing)
        {
            TacklePainter.Fist(m, look, hands.Right, hands.R, t);
            TacklePainter.Fist(m, look, hands.Left, hands.R, t);
        }

        if (g.Dizzy > 0)
        {
            for (var i = 0; i < 4; i++)
            {
                var a = (t * 5) + (i * MathF.PI / 2);
                o.Star(feet.X + (MathF.Cos(a) * 24), g.CatchY + 14 + (MathF.Sin(a) * 6), 4.4f, Vg.Col(255, 226, 110), a);
            }
        }

        if (g.Stung > 0)
        {
            for (var i = 0; i < 4; i++)
            {
                var a = (t * (5 + (i * 0.6f))) + (i * 1.6f);
                GardenPainter.HoneyBee(o.At(new Vector2(feet.X + (MathF.Cos(a) * 30), 252 + (MathF.Sin(a * 1.3f) * 26))), MathF.Sin(a) > 0 ? -1 : 1, t + i);
            }
        }

        // Cuánto falta para otro acelerón.
        if (g.Phase == ShakePhase.Rain && g.DashReady < 1)
        {
            o.Rect(feet.X - 15, 307, feet.X + 15, 310.4f, Vg.Col(20, 20, 28, 170));
            o.Rect(feet.X - 14, 307.8f, feet.X - 14 + (28 * g.DashReady), 309.6f, Vg.Col(130, 220, 255));
        }
    }

    // ---------------- Marcadores ----------------

    /// <summary>Barra de los empujones: la marca (un pompón) va y viene, y hay que pulsar en lo verde.</summary>
    private void PowerBar(Vg o, TreeShake g, float t)
    {
        const float half = 104, y0 = 307, y1 = 323;
        var (a, b) = (o.P(-half - 9, y0 - 4), o.P(half + 9, y1 + 3));
        o.Dl.AddRectFilled(a, b, Vg.Col(16, 14, 18, 150), 6);
        UiKit.Plate(o.Dl, a, b, UiKit.BeamColor, 41, 0, 1.6f, 6);
        o.Rect(-half, y0, half, y1, Vg.Col(196, 82, 70), MogPainter.Line, 1.4f);
        foreach (var (w, col) in stackalloc[] { (0.62f, Vg.Col(240, 178, 76)), (TreeShake.GoodHalf, Vg.Col(124, 200, 92)), (TreeShake.PerfectHalf, Vg.Col(214, 255, 150)) })
            o.Rect(-half * w, y0 + 0.8f, half * w, y1 - 0.8f, col);
        o.Rect(-half + 1, y0 + 1.4f, half - 1, y0 + 4.4f, Vg.Col(255, 255, 255, 70));
        o.Star(0, (y0 + y1) / 2, 4.6f, Vg.Col(255, 255, 255, 235));
        var hot = g.PushAge is >= 0 and < 0.55f;
        var m = o.At(new Vector2(g.Marker * half, y0 - 3 - (hot ? MathF.Sin(g.PushAge / 0.55f * MathF.PI) * 5 : 0)));
        m.Line(0, 2, 0, 19, MogPainter.Line, 4.2f);
        m.Line(0, 2, 0, 19, Vg.Col(255, 250, 236), 2);
        m.Circle(0, -2, 6.6f, Vg.Col(222, 62, 74), MogPainter.Line, 1.5f);
        m.Circle(-0.6f, -2.8f, 4.8f, Vg.Col(246, 96, 104));
        m.Circle(-2, -4.2f, 1.6f, Vg.Col(255, 222, 218));

        // Cómo han ido los tres empujones.
        for (var i = 0; i < TreeShake.Pushes; i++)
        {
            var c = new Vector2(half + 25 + (i * 17), (y0 + y1) / 2);
            var done = i < g.PushDone;
            o.Circle(c.X, c.Y, 7, done ? grades[i] switch { 3 => Vg.Col(255, 214, 84), 2 => Vg.Col(130, 204, 100), _ => Vg.Col(196, 104, 90) } : Vg.Col(30, 26, 34, 200), i == g.PushDone ? Vg.Col(255, 246, 210) : MogPainter.Line, 1.6f);
            if (done && grades[i] == 3)
                o.Star(c.X, c.Y, 4.6f, Vg.Col(255, 255, 255));
        }
    }

    private static string ShakeHint(TreeShake g) => g.Phase switch
    {
        ShakePhase.Enter => Loc.T(g.Round == 0 ? "tree.hint_enter" : "tree.hint_again"),
        ShakePhase.Push => Loc.T("tree.hint_push"),
        ShakePhase.Rain => g.Dizzy > 0 ? Loc.T("tree.hint_dizzy")
            : g.Stung > 0 ? Loc.T("tree.hint_stung")
            : g.Basket.Count >= TreeShake.Capacity ? Loc.T("tree.hint_full")
            : g.Round > 0 && g.Fruits.Any(f => f.Kind == TreeFruitKind.Hive && (f.Falling || f.Loose >= 0)) ? Loc.T("tree.hint_hive")
            : Loc.T("tree.hint_rain"),
        ShakePhase.Unload => Loc.T("tree.hint_unload"),
        _ => Loc.T(g.Caught > 0 ? "tree.hint_done" : "tree.hint_none"),
    };

    /// <summary>Arriba: sacudida, cesta, cajón, doradas y racha con sus dibujos; debajo, qué hay que hacer ahora.</summary>
    private void ShakeHud(ImDrawListPtr dl, Vector2 min, Vector2 max, TreeShake g, float t)
    {
        var u = UiKit.S;
        var full = g.Basket.Count >= TreeShake.Capacity;
        var white = Vg.Col(255, 248, 232);
        var parts = new List<(Action<Vg>? Icon, string Text, uint Col)>
        {
            (null, Loc.T("tree.round", g.Round + 1, TreeShake.Rounds), Vg.Col(255, 226, 140)),
            (v => GardenPainter.Basket(v.At(new Vector2(0, 2), 0, 0.92f)), $"{g.Basket.Count}/{TreeShake.Capacity}", full ? Vg.Col(255, 170, 120) : white),
            (v => GardenPainter.FruitCrate(v.At(new Vector2(0, 11), 0, 0.42f), Array.Empty<string>(), 0, t), g.Crate.Count.ToString(), white),
            (v => GardenPainter.TreeFruitArt(v.At(Vector2.Zero, 0, 0.72f), TreeFruitKind.Golden, "mirror_apple", false, 0), (g.Golden + Enumerable.Range(0, g.Basket.Count).Count(g.GoldInBasket)).ToString(), Vg.Col(255, 222, 110)),
        };
        if (g.Combo >= 3)
            parts.Add((v => v.Star(0, 0, 10, Vg.Col(255, 150, 96), t * 2), "x" + g.Combo, Vg.Col(255, 190, 130)));

        var room = max.X - min.X - (20 * u);
        var font = ImGui.GetFontSize();
        float Total(float px) => parts.Sum(p => (p.Icon == null ? 0 : px * 1.5f) + (ImGui.CalcTextSize(p.Text).X * px / font)) + ((parts.Count - 1) * px * 0.8f);
        var size = font;
        if (Total(size) + (20 * u) > room)
            size = Math.Max(font * 0.72f, size * (room - (20 * u)) / Total(size));
        var wide = Total(size);
        var a = new Vector2(((min.X + max.X) / 2) - (wide / 2) - (10 * u), min.Y + (6 * u));
        var b = new Vector2(a.X + wide + (20 * u), a.Y + (size * 1.55f) + (2 * u));
        Panel(dl, a, b, 71);
        var x = a.X + (10 * u);
        var mid = (a.Y + b.Y) / 2;
        foreach (var (icon, text, col) in parts)
        {
            if (icon != null)
            {
                icon(new Vg(dl, new Vector2(x + (size * 0.62f), mid), size / 26f));
                x += size * 1.5f;
            }

            dl.AddText(ImGui.GetFont(), size, new Vector2(x + 1, mid - (size / 2) + 1), Vg.Col(0, 0, 0, 150), text);
            dl.AddText(ImGui.GetFont(), size, new Vector2(x, mid - (size / 2)), col, text);
            x += (ImGui.CalcTextSize(text).X * size / font) + (size * 0.8f);
        }

        var lines = UiKit.WrapToWidth(ShakeHint(g), room - (24 * u));
        var lh = ImGui.GetTextLineHeight();
        var w = lines.Max(l => ImGui.CalcTextSize(l).X);
        var p0 = new Vector2(((min.X + max.X) / 2) - (w / 2) - (8 * u), b.Y + (4 * u));
        dl.AddRectFilled(p0, p0 + new Vector2(w + (16 * u), (lines.Count * lh) + (6 * u)), Vg.Col(20, 16, 22, 178), 6 * u);
        for (var i = 0; i < lines.Count; i++)
            dl.AddText(new Vector2(((min.X + max.X) / 2) - (ImGui.CalcTextSize(lines[i]).X / 2), p0.Y + (3 * u) + (i * lh)), Vg.Col(245, 242, 232), lines[i]);
    }

    /// <summary>Tabla (o losa) para los marcadores de los minijuegos, siempre opaca para que se lea sobre la escena.</summary>
    private static void Panel(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed)
    {
        dl.AddRectFilled(a, b, UiKit.Classic ? Vg.Col(40, 43, 51) : Vg.Col(60, 36, 24), 6 * UiKit.S);
        UiKit.Plate(dl, a, b, UiKit.PanelColor, seed, UiKit.Classic ? Vg.Col(150, 158, 172) : Vg.Col(214, 156, 76), 1.4f, 6, 0.7f);
    }

    private void EndTreeGame(PetSim sim, TreeShake g)
    {
        shake = null;
        bits.Clear();
        words.Clear();
        flights.Clear();
        var got = sim.Garden.FinishTreeGame(g.Caught, g.Golden, g.Crate);
        var names = got.GroupBy(x => (x.Crop, x.Quality)).Select(x =>
            $"{Loc.T("crop." + x.Key.Crop)}{(x.Key.Quality == CropQuality.Normal ? string.Empty : $" ({Loc.T("garden.q" + (int)x.Key.Quality)})")} x{x.Count()}");
        resultText = Loc.T("tree.result", g.Caught, g.Golden)
            + (g.BestCombo >= 3 ? "\n" + Loc.T("tree.result_combo", g.BestCombo) : string.Empty)
            + "\n" + (got.Count > 0 ? Loc.T("tree.result_basket", string.Join(", ", names)) : Loc.T("tree.result_none"))
            + (g.RottenHits > 0 ? "\n" + Loc.T("tree.result_rotten", g.RottenHits) : string.Empty)
            + (g.Stings > 0 ? "\n" + Loc.T("tree.result_stung", g.Stings) : string.Empty);
        resultShown = 0;
        resultUntil = (float)plugin.Service.Now + 14;
    }
}
