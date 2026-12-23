using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Game;

namespace PocketMog.UI.Games;

/// <summary>
/// Melodía kupo: un coro de moogles canta una melodía cada vez más larga y hay que repetirla. En normal y difícil algunas rondas
/// son al revés o a oscuras. Se puede fallar alguna vez (según la dificultad) y volver a escucharla; ir ligero llena los aplausos.
/// </summary>
internal sealed class SimonGame : SoloGame
{
    private static readonly string[] Poms = { "pom_red", "pom_yellow", "pom_green", "pom_blue", "pom_purple", "pom_orange" };
    private static readonly string[] Furs = { "fur_white", "fur_cream", "fur_mint", "fur_sky", "fur_lavender", "fur_peach" };
    private static readonly uint[] Tints =
    {
        Vg.Col(236, 84, 92), Vg.Col(250, 206, 72), Vg.Col(112, 200, 106), Vg.Col(86, 156, 236), Vg.Col(170, 118, 232), Vg.Col(246, 154, 70),
    };

    private static readonly Vector2 AgainAt = new(34, 262);

    private readonly List<int> melody = new();
    private readonly List<Tone> tones = new();
    private readonly MogLook[] singers;
    private readonly float[] lit;
    private Phase phase;
    private float clock;
    private int index;
    private float rest;
    private int lives;
    private int again;
    private float applause;
    private int wrong = -1;
    private int mistakes;
    private int hover = -1;
    private float wave;
    private float darkness;
    private Vector2 mouse;

    public SimonGame(GameHost host)
        : base(host)
    {
        lives = host.By(3, 2, 1);
        again = host.By(2, 1, 1);
        lit = new float[Singers];
        singers = Enumerable.Range(0, Singers).Select(i => GameArt.Friend(200 + i, Furs[i], Poms[i], null, i % 2 == 0 ? "outfit_bard" : "outfit_none")).ToArray();
        Grow();
    }

    private enum Phase
    {
        Listen,
        Play,
        Good,
        Miss,
        Done,
    }

    private record struct Tone(Vector2 At, float Age, uint Col, float Seed);

    private int Singers => H.Hard ? 6 : 4;

    private int Goal => Minigames.SimonGoal(H.Level);

    /// <summary>Una nota centrada en su sitio, con su borde.</summary>
    private static void Note(Vg v, float x, float y, uint col, float size)
    {
        var k = size / 16;
        foreach (var (d, c) in new[] { (0.9f, MogPainter.Line), (0, col) })
            PaissaPainter.NoteAt(v, x - (6 * k) + d, y - (8.5f * k) + d, c, size);
    }

    private (float Note, float Gap) Speed => H.By((0.6f, 0.25f), (0.4f, 0.14f), (0.32f, 0.1f));

    private bool Backwards => !H.Easy && melody.Count % 4 == 1 && melody.Count > 1;

    private bool Dark => !H.Easy && melody.Count % 4 == 3 && melody.Count > 3;

    private int Wanted => melody[Backwards ? melody.Count - 1 - index : index];

    private float Gap => Math.Min(88, (W - 50) / Singers);

    private float Size => Math.Min(0.92f, Gap / 80);

    private Vector2 At(int i)
    {
        var k = (i - ((Singers - 1) / 2f)) / (Singers / 2f);
        return new Vector2((W / 2) + ((i - ((Singers - 1) / 2f)) * Gap), 206 - (k * k * -12) - 8);
    }

    public override float Left => 1 - ((melody.Count - 1 + (phase is Phase.Good or Phase.Done ? 1 : 0)) / (float)Goal);

    public override string Hint => phase switch
    {
        Phase.Listen => T(Backwards ? "simon2.listen_back" : Dark ? "simon2.listen_dark" : "simon2.listen", melody.Count),
        Phase.Play => T(Backwards ? "simon2.play_back" : "simon2.play", melody.Count - index) + (again > 0 ? "  " + T("simon2.again") : string.Empty),
        Phase.Miss => T("simon2.miss", lives),
        _ => T("simon2.good"),
    };

    private void Grow()
    {
        // Nunca tres veces seguidas la misma nota.
        int next;
        do
            next = H.Rng.Next(Singers);
        while (melody.Count > 1 && melody[^1] == next && melody[^2] == next);
        melody.Add(next);
        Listen();
        if (Backwards)
            Fx.Say(new Vector2(W / 2, 80), T("simon2.back"), Vg.Col(190, 226, 255), 1.5f, 1.6f);
        else if (Dark)
            Fx.Say(new Vector2(W / 2, 80), T("simon2.dark"), Vg.Col(214, 190, 255), 1.5f, 1.6f);
    }

    private void Listen()
    {
        phase = Phase.Listen;
        clock = Backwards || Dark ? -1.3f : -0.6f;
        index = -1;
    }

    private void Sing(int i, float time)
    {
        lit[i] = time;
        H.Note(i);
        tones.Add(new Tone(At(i) - new Vector2(0, 74 * Size), 0, Tints[i], H.Dice(0, 6)));
    }

    public override void Update(float dt, in GameInput input)
    {
        Tick(dt);
        clock += dt;
        mouse = input.Mouse;
        hover = -1;
        switch (phase)
        {
            case Phase.Listen:
                var (note, gap) = Speed;
                if (clock < 0)
                    break;
                var now = (int)(clock / (note + gap));
                if (now >= melody.Count)
                {
                    phase = Phase.Play;
                    index = 0;
                    rest = 0;
                }
                else if (now != index)
                {
                    index = now;
                    Sing(melody[index], note);
                }

                break;
            case Phase.Play:
                rest += dt;
                for (var i = 0; i < Singers; i++)
                {
                    var p = At(i);
                    if (MathF.Abs(input.Mouse.X - p.X) < Gap * 0.48f && input.Mouse.Y > p.Y - 104 && input.Mouse.Y < p.Y + 30)
                        hover = i;
                }

                if (!input.Click)
                    break;
                if (again > 0 && Vector2.Distance(input.Mouse, AgainAt) < 24)
                {
                    again--;
                    H.Sound(SoundCue.Buy);
                    Listen();
                }
                else if (hover >= 0)
                {
                    Answer(hover);
                }

                break;
            case Phase.Good:
                if (clock > 0.95f)
                    Grow();
                break;
            case Phase.Miss:
                if (clock > 1.5f)
                {
                    wrong = -1;
                    Listen();
                }

                break;
        }
    }

    public override void After(float dt) => Tick(dt);

    private void Tick(float dt)
    {
        for (var i = 0; i < lit.Length; i++)
            lit[i] = Math.Max(0, lit[i] - dt);
        for (var i = tones.Count - 1; i >= 0; i--)
        {
            var o = tones[i];
            o.Age += dt;
            o.At += new Vector2(MathF.Sin((o.Age * 5) + o.Seed) * 22, -46) * dt;
            if (o.Age > 1.3f)
                tones.RemoveAt(i);
            else
                tones[i] = o;
        }

        wave = Math.Max(0, wave - dt);
        var dark = Dark && phase is Phase.Listen or Phase.Play && Dark ? 1 : 0;
        darkness += (dark - darkness) * Math.Min(1, dt * 4);
    }

    private void Answer(int i)
    {
        Sing(i, 0.3f);
        wave = 0.3f;
        if (Wanted != i)
        {
            Miss(i);
            return;
        }

        if (rest < 1.1f)
            applause = Math.Min(100, applause + 2.2f);
        rest = 0;
        index++;
        if (index < melody.Count)
            return;
        clock = 0;
        applause = Math.Min(100, applause + 3);
        Fx.Party(W, 14 + melody.Count);
        if (melody.Count >= Goal)
        {
            phase = Phase.Done;
            Close(true, Goal);
            return;
        }

        phase = Phase.Good;
        Fx.Say(new Vector2(W / 2, 92), T("simon2.bravo", melody.Count), Vg.Col(255, 226, 120), 1.4f);
        H.Sound(SoundCue.Celebrate);
    }

    private void Miss(int i)
    {
        wrong = i;
        lives--;
        mistakes++;
        H.Sound(SoundCue.Lose);
        Fx.Shake(0.3f, 4);
        Fx.Say(At(i) - new Vector2(0, 96), T("simon2.wrong"), Vg.Col(255, 150, 130), 1.3f);
        clock = 0;
        if (lives <= 0)
        {
            phase = Phase.Done;
            Close(false, melody.Count - 1);
            return;
        }

        phase = Phase.Miss;
    }

    private void Close(bool won, int done)
    {
        var clap = (int)MathF.Round(applause / 10);
        Outcome = new GameOutcome(done, (won ? (done * 3) + 10 : done * 3) + clap, 6 + Math.Min(18, done * 2), T(won ? "simon2.win" : "simon2.over"), T("simon2.score", done)) { Won = won || done >= Goal / 2 };
        if (clap > 0)
            Outcome.Facts.Add(T("simon2.applause", clap));
        if (won && mistakes == 0)
            Outcome.Facts.Add(T("simon2.clean"));
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => Note(v, 0, 0, Vg.Col(255, 220, 120), 25), $"{melody.Count}/{Goal}"));
        var total = H.By(3, 2, 1);
        for (var i = 0; i < total; i++)
        {
            var full = i < lives;
            parts.Add(new HudPart(v => GameArt.Life(v, full), string.Empty));
        }

        parts.Add(new HudPart(v => Clap(v), $"{applause:0}%", Vg.Col(255, 214, 150)));
    }

    private static void Clap(Vg v)
    {
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Ellipse(s * 4.4f, 1, 4.8f, 7, Vg.Col(255, 246, 236), MogPainter.Line, 1.4f);
            v.Line(s * 9, -8, s * 11.6f, -12, Vg.Col(255, 220, 120), 1.8f);
        }

        v.Line(0, -9, 0, -13.6f, Vg.Col(255, 220, 120), 1.8f);
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Concert(v, t);
        for (var i = 0; i < Singers; i++)
            Singer(v, i, t);
        Conductor(v, t);
        if (darkness > 0.02f)
        {
            v.Rect(-20, -20, W + 20, 350, Vg.Col(12, 8, 34, (int)(200 * darkness)));
            for (var i = 0; i < Singers; i++)
            {
                if (lit[i] <= 0 && hover != i)
                    continue;
                var p = At(i) - new Vector2(0, 66 * Size);
                var a = darkness * (lit[i] > 0 ? 1 : 0.35f);
                for (var k = 3; k > 0; k--)
                    v.Circle(p.X, p.Y, k * 17, Vg.WithAlpha(Tints[i], 0.2f * a));
                v.Circle(p.X, p.Y, 13, Vg.WithAlpha(Vg.Lighten(Tints[i], 0.5f), 0.8f * a));
            }
        }

        foreach (var o in tones)
        {
            var k = o.Age / 1.3f;
            PaissaPainter.NoteAt(v, o.At.X, o.At.Y, Vg.WithAlpha(MogPainter.Line, 1 - k), 27, o.Seed > 3);
            PaissaPainter.NoteAt(v, o.At.X - 0.6f, o.At.Y - 0.8f, Vg.WithAlpha(Vg.Lighten(o.Col, 0.25f), 1 - k), 24, o.Seed > 3);
        }
    }

    public override void DrawFront(Vg v, float t)
    {
        if (phase == Phase.Done)
            return;
        var ready = again > 0 && phase == Phase.Play;
        var over = ready && Vector2.Distance(mouse, AgainAt) < 24;
        var b = v.At(AgainAt, 0, ready ? 1 + (0.03f * MathF.Sin(t * 4)) : 1);
        b.Circle(0, 2, 23, Vg.Col(20, 10, 24, 110));
        b.Circle(0, 0, 22, over ? Vg.Col(255, 240, 190) : ready ? Vg.Col(250, 226, 170) : Vg.Col(140, 128, 136), Vg.Col(110, 66, 50), 2.4f);
        b.Arc(0, 0, 14, 14, -2.2f, 2.6f, MogPainter.Line, 3);
        var (s, c) = MathF.SinCos(-2.2f);
        b.Tri((c * 14) - 6, (s * 14) + 3, (c * 14) + 4, (s * 14) + 5, (c * 14) + 2, (s * 14) - 6, MogPainter.Line);
        Note(b, 0, 0, again > 0 ? Vg.Col(206, 76, 96) : Vg.Col(96, 86, 96), 17);
        if (again > 1)
        {
            b.Circle(15, -15, 7.4f, Vg.Col(206, 76, 96), Vg.Col(255, 246, 230), 1.4f);
            b.Text(12.4f, -20.4f, again.ToString(), Vg.Col(255, 255, 255), 10);
        }
    }

    private void Singer(Vg v, int i, float t)
    {
        var at = At(i);
        var k = Size;
        var on = lit[i] > 0;
        var tint = Tints[i];

        // Podio de su color, con una estrella que se enciende al cantar.
        var line = Vg.Darken(tint, 0.55f);
        var half = 31 * k;
        if (hover == i)
            v.Ellipse(at.X, at.Y + 6, half * 1.35f, 12 * k, Vg.WithAlpha(Vg.Lighten(tint, 0.5f), 0.6f));
        v.Fan(new Vector2(at.X, at.Y + (17 * k)), new Vector2[] { new(at.X - half, at.Y + 2), new(at.X + half, at.Y + 2), new(at.X + (half * 1.08f), at.Y + (32 * k)), new(at.X, at.Y + (38 * k)), new(at.X - (half * 1.08f), at.Y + (32 * k)) }, on ? tint : Vg.Darken(tint, 0.22f), line, 1.8f);
        v.Curve(at.X - half, at.Y + (26 * k), at.X, at.Y + (33 * k), at.X + half, at.Y + (26 * k), Craft.Gold, 2);
        v.Ellipse(at.X, at.Y + 2, half, 6.4f * k, on ? Vg.Lighten(tint, 0.5f) : Vg.Lighten(tint, 0.14f), line, 1.6f);
        v.Star(at.X, at.Y + (18 * k), 8 * k * (on ? 1.3f : 1), on ? Vg.Col(255, 255, 226) : Craft.Gold, on ? t * 3 : 0);
        if (on)
        {
            for (var g = 3; g > 0; g--)
                v.Circle(at.X, at.Y - (44 * k), g * 21 * k, Vg.WithAlpha(tint, 0.13f));
        }

        var p = GameArt.Idle(t, i * 1.3f);
        p.LookY = 0.3f;
        if (phase == Phase.Done && Outcome is { Won: true } || phase == Phase.Good)
        {
            p = GameArt.Cheer(t, i);
        }
        else if (wrong == i)
        {
            p.Eyes = Eyes.Tight;
            p.Mouth = Mouth.Wavy;
            p.Tilt = MathF.Sin(t * 26) * 0.06f;
        }
        else if (on)
        {
            p.Jump = 5 + (MathF.Abs(MathF.Sin(t * 9)) * 4);
            p.Squash = -0.05f;
            p.Eyes = Eyes.Happy;
            p.Mouth = Mouth.Shout;
            p.HeadTilt = MathF.Sin(t * 7) * 0.09f;
            p.Wing = MathF.Sin(t * 18) * 0.5f;
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-24, -56);
            p.HandR = new Vector2(24, -56);
        }
        else
        {
            p.Sway = MathF.Sin(t * 2.6f) * 0.7f;
            p.Tilt = MathF.Sin(t * 2.6f) * 0.03f;
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-7, -33);
            p.HandR = new Vector2(7, -33);
        }

        GameArt.Mog(v, at.X, at.Y + 2, k, singers[i], p, t);
    }

    /// <summary>Tu moogle dirige con la batuta.</summary>
    private void Conductor(Vg v, float t)
    {
        var c = new Vector2(W / 2, 306);
        v.Ellipse(c.X, c.Y + 4, 40, 8, Vg.Col(30, 12, 30, 90));
        v.Fan(new Vector2(c.X, c.Y + 6), new Vector2[] { new(c.X - 34, c.Y - 2), new(c.X + 34, c.Y - 2), new(c.X + 38, c.Y + 16), new(c.X - 38, c.Y + 16) }, Vg.Col(150, 86, 62), Vg.Col(76, 42, 40), 1.8f);
        v.Ellipse(c.X, c.Y - 2, 34, 6, Vg.Col(188, 116, 78), Vg.Col(76, 42, 40), 1.6f);
        v.Curve(c.X - 34, c.Y + 9, c.X, c.Y + 13, c.X + 34, c.Y + 9, Craft.Gold, 1.8f);

        var over = Outcome != null;
        var p = over ? (Outcome!.Won ? GameArt.Cheer(t) : GameArt.Glum(t)) : MogPose.Neutral;
        if (!over)
        {
            var beat = t * (phase == Phase.Listen ? 5.4f : 3);
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandR = new Vector2(29 + (MathF.Sin(beat) * 8), -58 - (MathF.Cos(beat * 2) * 7) - (wave > 0 ? 9 : 0));
            p.HandL = new Vector2(-28 - (MathF.Sin(beat) * 5), -52 - (MathF.Cos(beat * 2) * 4));
            p.Tilt = MathF.Sin(beat) * 0.05f;
            p.Wing = MathF.Sin(t * 5) * 0.3f;
            p.Bob = -MathF.Abs(MathF.Sin(beat)) * 1.6f;
        }

        var m = GameArt.Mog(v, c.X, c.Y - 1, 0.74f, H.Look, p, t);
        if (over)
            return;
        var hands = MogPainter.HandsAt(H.Look, p);
        var tip = hands.Right + new Vector2(9 + (MathF.Sin(t * 5) * 3), -23);
        m.Line(hands.Right.X - 1, hands.Right.Y + 3, tip.X, tip.Y, MogPainter.Line, 3.6f);
        m.Line(hands.Right.X - 1, hands.Right.Y + 3, tip.X, tip.Y, Vg.Col(255, 250, 236), 2);
        TacklePainter.Fist(m, H.Look, hands.Right, hands.R, t);
        m.Star(tip.X, tip.Y, 4 + (wave * 10), Vg.Col(255, 240, 170), t * 4);
    }

    /// <summary>Concierto al aire libre: noche estrellada, concha del escenario, bombillas, tarima y el público.</summary>
    private void Concert(Vg v, float t)
    {
        var w = W;
        var c = w / 2;
        GameArt.Grad(v, -20, -20, w + 20, 180, Vg.Col(20, 20, 62), Vg.Col(78, 60, 136));
        GameArt.Grad(v, -20, 180, w + 20, 240, Vg.Col(78, 60, 136), Vg.Col(160, 96, 150));
        for (var i = 0; i < 40; i++)
        {
            var x = ScenePainter.Rnd(i, 3) * w;
            var y = 34 + (ScenePainter.Rnd(i, 7) * 150);
            var tw = 0.4f + (0.6f * MathF.Abs(MathF.Sin((t * (0.8f + ScenePainter.Rnd(i))) + i)));
            v.Circle(x, y, 0.8f + ScenePainter.Rnd(i, 1), Vg.Col(255, 250, 226, (int)(210 * tw)));
        }

        // Luna y árboles a los lados.
        var moon = new Vector2(w * 0.12f, 72);
        v.Circle(moon.X, moon.Y, 38, Vg.Col(255, 244, 200, 26));
        v.Circle(moon.X, moon.Y, 24, Vg.Col(252, 238, 196), Vg.Col(190, 170, 160), 1.4f);
        v.Circle(moon.X - 8, moon.Y + 5, 4.4f, Vg.Col(232, 214, 174));
        v.Circle(moon.X + 8, moon.Y - 7, 3.2f, Vg.Col(232, 214, 174));
        for (var i = 0; i < 4; i++)
        {
            foreach (var s in stackalloc[] { -1, 1 })
                ScenePainter.Foliage(v, c + (s * ((w / 2) + 6 - (i * 24))), 226 - ((i % 2) * 22) - (i == 0 ? 40 : 0), 32, Vg.Col(54, 82, 104), (i * 3) + s, t);
        }

        // La concha: arcos dorados, cada vez más pequeños.
        var rx = Math.Min((w / 2) - 34, 210);
        for (var i = 0; i < 5; i++)
        {
            var k = 1 - (i * 0.13f);
            var tone = Vg.Mix(Vg.Col(250, 226, 186), Vg.Col(196, 120, 146), i / 4f);
            var pts = new Vector2[22];
            for (var a = 0; a < 22; a++)
            {
                var (sn, cs) = MathF.SinCos(MathF.PI + (a * MathF.PI / 21));
                pts[a] = new Vector2(c + (cs * rx * k), 232 + (sn * 182 * k));
            }

            v.Fan(new Vector2(c, 232), pts, tone, Vg.Col(120, 66, 84), i == 0 ? 2.6f : 1.6f);
            if (i % 2 == 0)
            {
                for (var a = 1; a < 21; a += 2)
                {
                    var on = 0.5f + (0.5f * MathF.Sin((t * 3) + a + i));
                    var q = Vector2.Lerp(pts[a], new Vector2(c, 232), 0.045f);
                    v.Circle(q.X, q.Y, 5, Vg.Col(255, 226, 130, (int)(70 * on)));
                    v.Circle(q.X, q.Y, 2, Vg.Mix(Vg.Col(240, 170, 90), Vg.Col(255, 252, 220), on));
                }
            }
        }

        // Escudo: una lira con alitas.
        var crest = v.At(new Vector2(c, 54), 0, 0.9f);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            for (var i = 0; i < 3; i++)
                crest.At(new Vector2(s * 9, 2), s > 0 ? -0.5f + (i * 0.4f) : MathF.PI + 0.5f - (i * 0.4f)).Ellipse(12, 0, 12 - (i * 2), 4, Vg.Col(255, 246, 236), Vg.Col(150, 96, 100), 1.1f);
        }

        crest.Circle(0, 0, 12, Craft.Gold, Vg.Col(120, 66, 60), 1.8f);
        Note(crest, 0, 0, Vg.Col(180, 60, 80), 19);

        // Escenario de madera, con el borde iluminado.
        GameArt.Planks(v, w, 226, 268, 3, Vg.Col(172, 108, 78));
        v.Rect(-20, 266, w + 20, 288, Vg.Col(116, 62, 66), Vg.Col(66, 34, 44), 1.8f);
        for (var x = 8f; x < w; x += 22)
        {
            var on = 0.6f + (0.4f * MathF.Sin((t * 4) - (x * 0.05f)));
            v.Circle(x, 277, 7, Vg.Col(255, 224, 130, (int)(60 * on)));
            v.Circle(x, 277, 3, Vg.Mix(Vg.Col(230, 150, 80), Vg.Col(255, 250, 214), on), Vg.Col(84, 44, 44), 1);
        }

        GameArt.Grad(v, -20, 288, w + 20, 350, Vg.Col(54, 40, 84), Vg.Col(30, 22, 56));

        // Público: siluetas de moogles con su pompón, que se mecen; más animadas con los aplausos.
        var joy = applause / 100;
        for (var row = 0; row < 2; row++)
        {
            for (var i = 0; i < (int)(w / 30) + 1; i++)
            {
                var x = (i * 30) + (row * 15);
                if (MathF.Abs(x - c) < 52)
                    continue;
                var y = 318 + (row * 16) - (MathF.Abs(MathF.Sin((t * (2 + (joy * 4))) + (i * 1.7f) + row)) * (2 + (joy * 7)));
                var col = row == 0 ? Vg.Col(44, 32, 72) : Vg.Col(30, 22, 52);
                v.Ellipse(x, y, 11, 10, col);
                v.Tri(x - 9, y - 4, x - 8, y - 14, x - 2, y - 8, col);
                v.Tri(x + 9, y - 4, x + 8, y - 14, x + 2, y - 8, col);
                v.Curve(x, y - 9, x + 2, y - 15, x + (MathF.Sin((t * 3) + i) * 2), y - 18, col, 1.6f);
                v.Circle(x + (MathF.Sin((t * 3) + i) * 2), y - 20, 4, Vg.Mix(col, Tints[i % 6], 0.45f + (joy * 0.4f)));
            }
        }
    }
}
