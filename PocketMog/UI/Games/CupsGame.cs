using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Localization;

namespace PocketMog.UI.Games;

/// <summary>
/// Trile de pompones: cinco trucos de un moogle mago. Cada uno trae su trampa (humo, dos pompones, pompón saltarín...).
/// Fallar no acaba la función, y una vez por partida la lupa descarta un vaso vacío.
/// </summary>
internal sealed class CupsGame : SoloGame
{
    private const int Rounds = 5;
    private const float TableY = 236, ShowTime = 1.7f, RevealTime = 2.1f;

    private static readonly Vector2 LensAt = new(34, 262);

    private readonly List<Move> moves = new();
    private int[] slotOf = Array.Empty<int>();
    private bool[] open = Array.Empty<bool>();
    private int red;
    private int blue = -1;
    private bool askBlue;
    private Phase phase = Phase.Show;
    private float clock;
    private int step;
    private int picked = -1;
    private int hover = -1;
    private Vector2 mouse;
    private bool lens = true;
    private int streak;
    private float smoke;
    private bool good;
    private float flourish;

    public CupsGame(GameHost host)
        : base(host) => Next();

    private enum Phase
    {
        Show,
        Shuffle,
        Pick,
        Reveal,
    }

    private enum Trick
    {
        Swap,
        Double,
        Turn,
        Fake,
        Hop,
    }

    private enum Twist
    {
        None,
        Smoke,
        Two,
        Hop,
        Grand,
    }

    /// <summary>Un movimiento de vasos, por huecos: A y B se cambian (C y D son la otra pareja o el tercero del giro).</summary>
    private readonly record struct Move(Trick Trick, int A, int B, int C, int D, float Time);

    public int Round { get; private set; }

    /// <summary>Trucos acertados.</summary>
    public int Right { get; private set; }

    public int BestStreak { get; private set; }

    private int Count => H.By(3, 4, 5);

    private Twist Now => Round switch
    {
        2 => Twist.Smoke,
        3 => Twist.Two,
        4 => Twist.Hop,
        5 => Twist.Grand,
        _ => Twist.None,
    };

    private float SwapTime => H.By(Math.Max(0.3f, 0.55f - (Round * 0.04f)), Math.Max(0.2f, 0.42f - (Round * 0.04f)), Math.Max(0.17f, 0.34f - (Round * 0.03f)));

    private float Gap => Math.Min(84, (W - 116) / Count);

    private float SlotX(float slot) => (W / 2) + ((slot - ((Count - 1) / 2f)) * Gap);

    public override string Hint => phase switch
    {
        Phase.Show => T("cups2.twist_" + Now.ToString().ToLowerInvariant()),
        Phase.Shuffle => T("cups2.watch"),
        Phase.Pick => T(blue < 0 ? "game.cups_pick" : askBlue ? "cups2.pick_blue" : "cups2.pick_red") + (lens ? "  " + T("cups2.lens") : string.Empty),
        _ => T(good ? "cups2.good" : "cups2.bad"),
    };

    private void Next()
    {
        Round++;
        var n = Count;
        slotOf = Enumerable.Range(0, n).ToArray();
        open = new bool[n];
        red = H.Rng.Next(n);
        blue = Now is Twist.Two or Twist.Grand ? (red + 1 + H.Rng.Next(n - 1)) % n : -1;
        askBlue = blue >= 0 && H.Chance(0.5);
        picked = -1;
        step = 0;
        clock = 0;
        phase = Phase.Show;
        Plan();
    }

    /// <summary>Decide todos los movimientos del truco antes de empezar.</summary>
    private void Plan()
    {
        moves.Clear();
        var n = Count;
        var total = H.By(3 + Round, 4 + (Round * 2), 6 + (Round * 2));
        var hops = Now is Twist.Hop ? H.By(1, 2, 3) : Now is Twist.Grand ? H.By(1, 1, 2) : 0;
        for (var i = 0; i < total; i++)
        {
            var o = Enumerable.Range(0, n).OrderBy(_ => H.Rng.Next()).ToArray();
            var time = SwapTime;
            var roll = H.Rng.NextDouble();
            if (Round >= 3 && roll < H.By(0.12, 0.2, 0.26))
                moves.Add(new Move(Trick.Turn, o[0], o[1], o[2], -1, time * 1.5f));
            else if (Round >= 2 && roll < H.By(0.2, 0.34, 0.42))
                moves.Add(new Move(Trick.Fake, o[0], o[1], -1, -1, time * 1.1f));
            else if (n >= 4 && roll > 1 - H.By(0, 0.2, 0.42))
                moves.Add(new Move(Trick.Double, o[0], o[1], o[2], o[3], time));
            else
                moves.Add(new Move(Trick.Swap, o[0], o[1], -1, -1, time));
        }

        for (var i = 0; i < hops; i++)
        {
            var at = 1 + (int)((i + 0.5f) * total / hops);
            moves.Insert(Math.Min(at, moves.Count), new Move(Trick.Hop, 0, 0, -1, -1, 0.85f));
        }
    }

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        mouse = input.Mouse;
        smoke = Math.Max(0, smoke - (dt * 0.5f));
        flourish = Math.Max(0, flourish - dt);
        switch (phase)
        {
            case Phase.Show:
                if (clock >= ShowTime)
                    Go(Phase.Shuffle);
                break;
            case Phase.Shuffle:
                if (Now is Twist.Smoke or Twist.Grand && step >= moves.Count / 3 && step <= (moves.Count * 2 / 3))
                    smoke = Math.Min(1, smoke + (dt * 2.4f));
                if (step >= moves.Count)
                {
                    Go(Phase.Pick);
                    smoke = Math.Min(smoke, 0.5f);
                    break;
                }

                if (clock >= moves[step].Time)
                    Land();
                break;
            case Phase.Pick:
                hover = -1;
                for (var i = 0; i < Count; i++)
                {
                    if (!open[i] && MathF.Abs(mouse.X - SlotX(slotOf[i])) < Math.Min(30, Gap / 2) && mouse.Y is > 176 and < 262)
                        hover = i;
                }

                if (!input.Click)
                    break;
                if (hover >= 0)
                    Choose(hover);
                else if (lens && Vector2.Distance(mouse, LensAt) < 25)
                    UseLens();
                break;
            default:
                if (clock < RevealTime)
                    break;
                if (Round >= Rounds)
                    End();
                else
                    Next();
                break;
        }
    }

    private void Go(Phase next)
    {
        phase = next;
        clock = 0;
        hover = -1;
        if (next == Phase.Shuffle)
        {
            flourish = 0.5f;
            H.Sound(SoundCue.Play);
        }
    }

    /// <summary>Aplica el movimiento que acaba de terminar.</summary>
    private void Land()
    {
        var m = moves[step];
        int At(int slot) => Array.IndexOf(slotOf, slot);
        switch (m.Trick)
        {
            case Trick.Swap:
            {
                var (a, b) = (At(m.A), At(m.B));
                (slotOf[a], slotOf[b]) = (m.B, m.A);
                break;
            }

            case Trick.Double:
            {
                var (a, b, c, d) = (At(m.A), At(m.B), At(m.C), At(m.D));
                (slotOf[a], slotOf[b], slotOf[c], slotOf[d]) = (m.B, m.A, m.D, m.C);
                break;
            }

            case Trick.Turn:
            {
                var (a, b, c) = (At(m.A), At(m.B), At(m.C));
                (slotOf[a], slotOf[b], slotOf[c]) = (m.B, m.C, m.A);
                break;
            }

            case Trick.Hop:
                red = HopTo;
                break;
        }

        step++;
        clock = 0;
        if (step < moves.Count)
        {
            if (moves[step].Trick == Trick.Hop)
            {
                // El pompón rojo salta a otro vaso; no cae donde está el azul.
                do
                    HopTo = H.Rng.Next(Count);
                while (HopTo == red || HopTo == blue);
                H.Sound(SoundCue.Speak);
            }
            else if (step % 2 == 0)
            {
                H.Sound(SoundCue.Click);
            }
        }
    }

    private int HopTo { get; set; }

    private void UseLens()
    {
        var target = askBlue ? blue : red;
        var empty = Enumerable.Range(0, Count).Where(i => i != target && i != red && i != blue && !open[i]).ToList();
        if (empty.Count == 0)
            empty = Enumerable.Range(0, Count).Where(i => i != target && !open[i]).ToList();
        if (empty.Count == 0)
            return;
        lens = false;
        var cup = empty[H.Rng.Next(empty.Count)];
        open[cup] = true;
        var at = new Vector2(SlotX(slotOf[cup]), 210);
        Fx.Ring(at, 36, Vg.Col(190, 232, 255));
        Fx.Say(at - new Vector2(0, 34), T("cups2.not_here"), Vg.Col(190, 232, 255));
        H.Sound(SoundCue.Buy);
    }

    private void Choose(int cup)
    {
        picked = cup;
        good = cup == (askBlue ? blue : red);
        Go(Phase.Reveal);
        var at = new Vector2(SlotX(slotOf[cup]), 214);
        if (good)
        {
            Right++;
            streak++;
            BestStreak = Math.Max(BestStreak, streak);
            Fx.Burst(BitShape.Confetti, at, 30, 170, 0, 3.4f, 200, 1.3f);
            Fx.Burst(BitShape.Star, at, 14, 140, Vg.Col(255, 220, 100), 4);
            Fx.Say(at - new Vector2(0, 46), T(streak >= 3 ? "cups2.streak" : "cups2.yes", streak), Vg.Col(255, 226, 110), 1.4f, 1.3f);
            H.Sound(SoundCue.Win);
            return;
        }

        streak = 0;
        Fx.Burst(BitShape.Smoke, at, 10, 60, Vg.Col(190, 180, 210), 6, 0, 0.7f);
        Fx.Say(at - new Vector2(0, 46), T("cups2.no"), Vg.Col(255, 160, 140), 1.2f, 1.2f);
        H.Sound(SoundCue.Lose);
    }

    private void End()
    {
        Outcome = new GameOutcome(Right, (Right * 9) + (Right == Rounds ? 10 : 0), 6 + (Right * 4), T(Right == Rounds ? "cups2.perfect" : "cups2.over"), T("cups2.score", Right, Rounds)) { Won = Right > 0 };
        if (BestStreak >= 2)
            Outcome.Facts.Add(T("game2.streak", BestStreak));
        if (lens)
            Outcome.Facts.Add(T("cups2.no_lens"));
    }

    public override float Left => 1 - ((Round - 1 + (phase == Phase.Reveal ? 1 : 0)) / (float)Rounds);

    public override void After(float dt) => clock += dt;

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(null, $"{T("game.round")} {Round}/{Rounds}", Vg.Col(255, 226, 140)));
        parts.Add(new HudPart(v => Pompom(v.At(Vector2.Zero, 0, 1.15f), false, 0), Right.ToString()));
        if (streak >= 2)
            parts.Add(new HudPart(v => v.Star(0, 0, 10, Vg.Col(255, 150, 96), clock * 2), "x" + streak, Vg.Col(255, 196, 136)));
    }

    // ---------------- Dibujo ----------------

    private static void Pompom(Vg v, bool isBlue, float t)
    {
        var col = isBlue ? Vg.Col(84, 142, 232) : Vg.Col(232, 74, 84);
        var line = ScenePainter.Ink(col);
        MogPainter.Fuzz(v, 0, 0, 8.6f, 8.6f, 14, 2.2f, MathF.Sin(t * 2) * 0.1f, Vg.Darken(col, 0.14f), line, 1.2f);
        v.Circle(-0.7f, -0.8f, 7.2f, col);
        v.Ellipse(-2.8f, -3.2f, 2.7f, 2, Vg.Lighten(col, 0.65f));
    }

    /// <summary>Dónde está cada vaso a mitad del movimiento, con su altura, tamaño e inclinación.</summary>
    private (Vector2 At, float Scale, float Tilt) CupAt(int cup)
    {
        var slot = slotOf[cup];
        var home = new Vector2(SlotX(slot), TableY + 9);
        if (phase != Phase.Shuffle || step >= moves.Count)
            return (home, 1.2f, 0);
        var m = moves[step];
        var k = Math.Clamp(clock / m.Time, 0, 1);
        var e = k * k * (3 - (2 * k));
        (Vector2, float, float) Go(int from, int to, bool front, float amount)
        {
            var arc = MathF.Sin(amount * MathF.PI);
            var x = SlotX(from) + ((SlotX(to) - SlotX(from)) * amount);
            var side = Math.Sign(to - from);
            return (new Vector2(x, home.Y + (front ? arc * 17 : -arc * 13)), 1.2f + (front ? arc * 0.12f : -arc * 0.12f), side * arc * 0.16f);
        }

        switch (m.Trick)
        {
            case Trick.Swap or Trick.Double:
                if (slot == m.A)
                    return Go(m.A, m.B, true, e);
                if (slot == m.B)
                    return Go(m.B, m.A, false, e);
                if (slot == m.C)
                    return Go(m.C, m.D, true, e);
                if (slot == m.D)
                    return Go(m.D, m.C, false, e);
                break;
            case Trick.Turn:
                if (slot == m.A)
                    return Go(m.A, m.B, true, e);
                if (slot == m.B)
                    return Go(m.B, m.C, false, e);
                if (slot == m.C)
                    return Go(m.C, m.A, m.C > m.A, e);
                break;
            case Trick.Fake:
                var f = MathF.Sin(k * MathF.PI) * 0.42f;
                if (slot == m.A)
                    return Go(m.A, m.B, true, f);
                if (slot == m.B)
                    return Go(m.B, m.A, false, f);
                break;
        }

        return (home, 1.2f, 0);
    }

    /// <summary>Lo levantado que está el vaso (0-1).</summary>
    private float LiftOf(int cup)
    {
        static float Up(float t, float up, float down, float end) => t < up ? 1 - MathF.Pow(1 - (t / up), 3) : t < down ? 1 : Math.Max(0, 1 - ((t - down) / Math.Max(0.01f, end - down)));
        if (Outcome != null)
            return cup == red || cup == blue || cup == picked ? 1 : 0;
        if (open[cup])
            return 1;
        switch (phase)
        {
            case Phase.Show:
                return Up(clock, 0.25f, ShowTime - 0.45f, ShowTime - 0.1f);
            case Phase.Shuffle when step < moves.Count && moves[step].Trick == Trick.Hop && (cup == red || cup == HopTo):
                var k = clock / moves[step].Time;
                return Math.Clamp(MathF.Sin(Math.Clamp(k, 0, 1) * MathF.PI) * 2, 0, 1) * 0.6f;
            case Phase.Reveal:
                return cup == picked ? Up(clock, 0.25f, RevealTime - 0.3f, RevealTime) : clock > 0.55f ? Up(clock - 0.55f, 0.25f, RevealTime - 0.85f, RevealTime - 0.55f) : 0;
            default:
                return 0;
        }
    }

    public override void Draw(Vg v, float t)
    {
        Stage(v, t);
        Magician(v, t);
        Table(v, t);

        // Los de detrás primero: el orden lo da la altura en la mesa.
        foreach (var cup in Enumerable.Range(0, Count).OrderBy(i => CupAt(i).At.Y))
        {
            var (at, size, tilt) = CupAt(cup);
            var lift = LiftOf(cup);
            v.Ellipse(at.X, at.Y + 1, 27 * (1 - (lift * 0.15f)), 5, Vg.Col(40, 14, 40, 70));
            var hopping = phase == Phase.Shuffle && step < moves.Count && moves[step].Trick == Trick.Hop;
            if (lift > 0.02f && (cup == blue || (cup == red && !hopping)))
            {
                var bounce = phase == Phase.Reveal && good ? MathF.Abs(MathF.Sin(clock * 6)) * 7 : 0;
                Pompom(v.At(at - new Vector2(0, 9 + bounce), 0, 1.15f), cup == blue, t);
            }

            var c = v.At(at - new Vector2(0, lift * 46), tilt + (lift * (cup % 2 == 0 ? 0.24f : -0.24f)), size);
            GameProps.Cup(c, cup == hover, t);
        }

        if (phase == Phase.Shuffle && step < moves.Count && moves[step].Trick == Trick.Hop)
        {
            var k = Math.Clamp(((clock / moves[step].Time) - 0.15f) / 0.7f, 0, 1);
            var a = new Vector2(SlotX(slotOf[red]), TableY);
            var b = new Vector2(SlotX(slotOf[HopTo]), TableY);
            var p = Vector2.Lerp(a, b, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 54);
            Pompom(v.At(p, k * 6, 1.15f), false, t);
        }

        if (smoke > 0.01f)
            Smoke(v, t);
        Audience(v, t);
    }

    public override void DrawFront(Vg v, float t)
    {
        if (!lens && phase != Phase.Pick)
            return;
        var ready = lens && phase == Phase.Pick;
        var over = ready && Vector2.Distance(mouse, LensAt) < 25;
        var b = v.At(LensAt, 0, ready ? 1 + (0.04f * MathF.Sin(t * 5)) : 1);
        b.Circle(0, 2, 23, Vg.Col(20, 10, 24, 110));
        b.Circle(0, 0, 22, over ? Vg.Col(255, 240, 190) : ready ? Vg.Col(250, 226, 170) : Vg.Col(140, 128, 136), Vg.Col(110, 66, 50), 2.4f);
        b.Circle(0, 0, 18.4f, 0, Vg.Col(255, 255, 255, 150), 1.2f);
        GameArt.Lens(b.At(new Vector2(-2.6f, -2.6f), 0, 0.92f));
        if (!lens)
        {
            b.Circle(0, 0, 22, Vg.Col(50, 40, 54, 150));
            b.Line(-13, 13, 13, -13, Vg.Col(230, 110, 100), 4);
        }
    }

    private void Smoke(Vg v, float t)
    {
        for (var i = 0; i < 16; i++)
        {
            var x = ((i * 0.618f) % 1 * (Gap * Count)) + SlotX(-0.5f) + (MathF.Sin((t * 1.4f) + i) * 12);
            var y = 214 + (MathF.Sin((t * 1.1f) + (i * 2.3f)) * 14) + ((i % 4) * 7) - 10;
            var r = 19 + ((i % 3) * 5);
            v.Circle(x, y, r, Vg.Col(206, 178, 236, (int)(86 * smoke)));
            v.Circle(x - (r * 0.2f), y - (r * 0.25f), r * 0.7f, Vg.Col(238, 222, 255, (int)(70 * smoke)));
        }
    }

    private void Magician(Vg v, float t)
    {
        var look = GameArt.Friend(77, "fur_white", "pom_purple", "hat_tophat", "outfit_tuxedo", "wing_purple");
        var p = GameArt.Idle(t, 1);
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-27, -44 + (MathF.Sin(t * 2) * 1.5f));
        p.HandR = new Vector2(29, -50 + (MathF.Sin(t * 2.3f) * 1.5f));
        p.Mouth = Mouth.Grin;
        p.LookY = 0.4f;
        if (phase == Phase.Shuffle && step < moves.Count)
        {
            var k = MathF.Sin(t * 9);
            p.HandL = new Vector2(-30 + (k * 9), -32 - (MathF.Cos(t * 9) * 6));
            p.HandR = new Vector2(30 + (k * 9), -34 + (MathF.Cos(t * 9) * 6));
            p.Tilt = k * 0.06f;
            p.LookX = k;
            p.Eyes = Eyes.Half;
        }
        else if (phase == Phase.Pick)
        {
            p.HandL = new Vector2(-34, -58);
            p.HandR = new Vector2(34, -58);
            p.HeadTilt = MathF.Sin(t * 2) * 0.1f;
            p.Mouth = Mouth.Smile;
        }
        else if (phase == Phase.Reveal || Outcome != null)
        {
            if (good)
            {
                p.Eyes = Eyes.Wide;
                p.Mouth = Mouth.Open;
                p.HandL = new Vector2(-20, -72);
                p.HandR = new Vector2(20, -72);
            }
            else
            {
                p.Eyes = Eyes.Happy;
                p.Mouth = Mouth.Open;
                p.Bob = MathF.Abs(MathF.Sin(t * 9)) * -3;
            }
        }

        var m = GameArt.Mog(v, W / 2, TableY + 10, 1.12f, look, p, t, shadow: false);
        var hands = MogPainter.HandsAt(look, p);
        var tip = hands.Right + new Vector2(12, -17);
        m.Line(hands.Right.X - 3, hands.Right.Y + 4, tip.X, tip.Y, MogPainter.Line, 4.4f);
        m.Line(hands.Right.X - 3, hands.Right.Y + 4, tip.X, tip.Y, Vg.Col(66, 56, 84), 2.6f);
        var end = Vector2.Lerp(hands.Right, tip, 0.76f);
        m.Line(end.X, end.Y, tip.X, tip.Y, Vg.Col(255, 252, 246), 2.6f);
        TacklePainter.Fist(m, look, hands.Right, hands.R, t);
        if (flourish > 0 || phase == Phase.Shuffle)
        {
            m.Star(tip.X, tip.Y, 7 + (MathF.Sin(t * 12) * 2), Vg.Col(255, 236, 150), t * 3);
            if (H.Chance(0.12))
                Fx.Add(BitShape.Star, new Vector2(W / 2, TableY + 10) + (tip * 1.12f), new Vector2(H.Dice(-24, 24), H.Dice(-30, 10)), 0.7f, Vg.Col(255, 230, 150), 2.4f, 60);
        }
    }

    /// <summary>Teatro: telón de terciopelo, focos, estrellas colgando, tarima y candilejas.</summary>
    private void Stage(Vg v, float t)
    {
        var w = W;
        GameArt.Grad(v, -20, -20, w + 20, 270, Vg.Col(52, 28, 78), Vg.Col(126, 62, 120));

        // Paño de fondo con pliegues, luna y estrellas colgadas de hilos.
        for (var x = -10f; x < w + 20; x += 26)
        {
            v.Rect(x, -20, x + 11, 262, Vg.Col(255, 200, 255, 10));
            v.Line(x, -20, x, 262, Vg.Col(40, 16, 60, 60), 2);
        }

        for (var i = 0; i < 9; i++)
        {
            var x = w * (0.13f + (i * 0.0925f));
            var y = 62 + (MathF.Sin(i * 2.4f) * 24) + (MathF.Sin((t * 1.1f) + i) * 2);
            v.Line(x, -10, x, y, Vg.Col(255, 236, 190, 70), 0.9f);
            GardenPainter.FatStar(v, x, y, i % 3 == 0 ? 8 : 5.4f, Vg.Mix(Vg.Col(240, 196, 96), Vg.Col(255, 244, 190), 0.5f + (0.5f * MathF.Sin((t * 2) + i))), MathF.Sin(t + i) * 0.2f);
        }

        var moon = v.At(new Vector2(w / 2, 112), MathF.Sin(t * 0.8f) * 0.03f);
        moon.Circle(0, 0, 66, Vg.Col(255, 226, 150, 34));
        moon.Circle(0, 0, 54, Vg.Col(244, 206, 116), Vg.Col(140, 90, 60), 2);
        moon.Circle(-3, -3, 48, Vg.Col(255, 226, 144));
        moon.Circle(-22, 14, 8, Vg.Col(244, 206, 116));
        moon.Circle(26, -20, 6, Vg.Col(244, 206, 116));

        // Tarima.
        GameArt.Planks(v, w, 262, 340, 4, Vg.Col(176, 112, 72));
        v.Ellipse(w / 2, 292, w * 0.4f, 27, Vg.Col(255, 236, 180, 40));

        // Focos.
        foreach (var s in stackalloc[] { -1, 1 })
        {
            var from = new Vector2((w / 2) + (s * w * 0.4f), 6);
            GameArt.Beam(v, from, new Vector2((w / 2) + (s * 14) + (MathF.Sin((t * 0.8f) + s) * 14), 292), 82, Vg.Col(255, 246, 200), 0.055f);
        }

        // Telón a los lados y arriba, con su fleco dorado.
        var red = Vg.Col(188, 50, 70);
        var deep = Vg.Col(136, 30, 58);
        var line = Vg.Col(84, 20, 44);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            var edge = s < 0 ? -14f : w + 14;
            for (var i = 0; i < 4; i++)
            {
                var a = edge - (s * i * 15f);
                var b = a - (s * 17);
                var sway = MathF.Sin((t * 0.9f) + i) * 1.6f;
                v.Fan(new Vector2((a + b) / 2, 130), new Vector2[] { new(a, -20), new(b, -20), new(b - (s * 3) + sway, 120), new(b + (s * (5 + (i * 3))) + sway, 180), new(b + (s * 2) + sway, 302), new(a, 302) }, i % 2 == 0 ? red : Vg.Mix(red, deep, 0.5f), line, 1.4f);
                v.Curve(((a + b) / 2) - (s * 2), -10, ((a + b) / 2) - (s * 3) + sway, 130, ((a + b) / 2) + (s * 3) + sway, 296, Vg.WithAlpha(Vg.Lighten(red, 0.3f), 0.5f), 2);
            }

            v.Rect(edge - (s * 66), 172, edge, 182, Craft.Gold, line, 1.2f);
            Craft.Knob(v, edge - (s * 62), 177, 6);
        }

        var n = Math.Max(4, (int)(w / 74));
        for (var i = 0; i < n; i++)
        {
            var x0 = (w * i / n) - 1;
            var x1 = (w * (i + 1) / n) + 1;
            var mid = (x0 + x1) / 2;
            var pts = new Vector2[11];
            for (var k = 0; k < 9; k++)
            {
                var f = k / 8f;
                pts[k] = new Vector2(x0 + ((x1 - x0) * f), 26 + (MathF.Sin(f * MathF.PI) * 22));
            }

            (pts[9], pts[10]) = (new Vector2(x1, -20), new Vector2(x0, -20));
            v.Fan(new Vector2(mid, 8), pts, red, line, 1.6f);
            for (var k = 1; k < 4; k++)
                v.Curve(mid + ((k - 2) * 5), -10, mid + ((k - 2) * 12), 16, mid + ((k - 2) * 19), 38, Vg.WithAlpha(deep, 0.75f), 2);
            for (var k = 0; k < 8; k++)
            {
                var (p, q) = (pts[k], pts[k + 1]);
                v.Line(p.X, p.Y, q.X, q.Y, Craft.Gold, 3);
                v.Line((p.X + q.X) / 2, (p.Y + q.Y) / 2, (p.X + q.X) / 2, ((p.Y + q.Y) / 2) + 6, Craft.Gold, 1.4f);
            }

            Craft.Knob(v, x0 + 1, 24, 4);
        }
    }

    private void Table(Vg v, float t)
    {
        var half = Math.Min((W / 2) - 28, (Gap * Count / 2) + 20);
        var c = W / 2;
        var cloth = Vg.Col(74, 60, 150);
        var line = Vg.Col(38, 26, 84);
        v.Ellipse(c, 304, half * 1.02f, 9, Vg.Col(50, 20, 30, 90));
        var hem = new Vector2[17];
        for (var i = 0; i < 15; i++)
        {
            var f = i / 14f;
            hem[i] = new Vector2(c + half - (f * half * 2), 296 + (i % 2 == 0 ? 3 : -3));
        }

        (hem[15], hem[16]) = (new Vector2(c - half, TableY + 4), new Vector2(c + half, TableY + 4));
        v.Fan(new Vector2(c, 262), hem, cloth, line, 1.8f);
        for (var i = 0; i < 14; i++)
        {
            var x = c - half + ((i + 0.5f) * half * 2 / 14);
            v.Curve(x, TableY + 14, x + 2, 268, x + (i % 2 == 0 ? 3 : -3), 294, Vg.WithAlpha(i % 2 == 0 ? line : Vg.Lighten(cloth, 0.3f), 0.45f), 2);
        }

        for (var i = 0; i < 7; i++)
            v.Star(c - half + 24 + (i * ((half * 2) - 48) / 6), 272 + (i % 2 * 9), i % 2 == 0 ? 7 : 5, Vg.WithAlpha(Craft.Gold, 0.8f + (0.2f * MathF.Sin((t * 2) + i))), i);
        v.Curve(c - half, 292, c, 297, c + half, 292, Craft.Gold, 2);
        v.Ellipse(c, TableY + 6, half + 5, 17, Vg.Darken(cloth, 0.2f), line, 1.8f);
        v.Ellipse(c, TableY + 4, half + 2, 14.6f, Vg.Lighten(cloth, 0.12f));
        v.Ellipse(c, TableY + 4, half - 7, 11.4f, 0, Vg.WithAlpha(Craft.Gold, 0.8f), 1.4f);
        v.Ellipse(c - (half * 0.35f), TableY - 1, half * 0.36f, 3.4f, Vg.Col(255, 255, 255, 34));
    }

    /// <summary>Tu moogle en primera fila y las candilejas.</summary>
    private void Audience(Vg v, float t)
    {
        for (var x = 26f; x < W - 80; x += 44)
        {
            v.Circle(x, 316, 15 + (MathF.Sin((t * 3) + x) * 1.6f), Vg.Col(255, 226, 140, 40));
            v.Fan(new Vector2(x, 322), new Vector2[] { new(x - 11, 330), new(x - 9, 319), new(x, 313), new(x + 9, 319), new(x + 11, 330) }, Craft.Gold, Vg.Col(120, 76, 50), 1.4f);
            v.Circle(x, 320, 3, Vg.Col(255, 252, 220));
        }

        var p = Outcome is { Won: true } || (phase == Phase.Reveal && good) ? GameArt.Cheer(t) : phase == Phase.Reveal || Outcome != null ? GameArt.Glum(t) : GameArt.Idle(t);
        if (phase is Phase.Shuffle or Phase.Pick)
        {
            p.LookX = phase == Phase.Shuffle ? -0.5f + (MathF.Sin(t * 8) * 0.5f) : -0.7f;
            p.LookY = -0.3f;
            p.Eyes = phase == Phase.Shuffle ? Eyes.Wide : p.Eyes;
            (p.ReachL, p.Free) = (1, true);
            p.HandL = new Vector2(-9, -42);
            p.HeadTilt = -0.06f;
        }

        GameArt.Mog(v, W - 40, 312, 0.66f, H.Look, p, t);
    }
}
