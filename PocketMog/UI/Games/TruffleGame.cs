using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Trufas a la vista: el cerdito cava donde le digas y cada hoyo vacío enseña cuántas trufas hay alrededor. Hay que encontrarlas todas
/// antes de quedarse sin palas; con el clic derecho olfatea un sitio sin cavar. Son tres claros, cada uno más difícil.
/// </summary>
internal sealed class TruffleGame : SoloGame
{
    private const int Clearings = 3;

    private Cell[] cells = [];
    private int cols;
    private int rows;
    private int board;
    private int digs;
    private int sniffs;
    private int left;
    private int score;
    private int found;
    private int stinky;
    private int perfect;
    private int hover = -1;
    private int target = -1;
    private bool sniffing;
    private Vector2 pig = new(60, 200);
    private float pigFace = 1;
    private float pigStep;
    private bool walking;
    private float dig;
    private float end;
    private bool cleared;
    private float cheer;
    private float glum;
    private float clock;

    public TruffleGame(GameHost host)
        : base(host) => Lay();

    private enum What
    {
        Empty,
        Truffle,
        White,
        Stinky,
    }

    private struct Cell
    {
        public What What;
        public bool Open;

        /// <summary>Trufas alrededor (contando la propia, si se ha olfateado).</summary>
        public int Near;
        public bool Smelt;
        public float Age;
        public bool Shown;
    }

    public override string Hint => end > 0 ? T(cleared ? "truffle.cleared" : "truffle.out") : T("truffle.hint");

    public override float Left => -1;

    private float Side => Math.Min((W - 118) / cols, (Bottom - TopY) / rows * 1.18f);

    private float Tall => (Bottom - TopY) / rows;

    private float TopY => H.Top + 42;

    private float Bottom => H.Low - 10;

    /// <summary>Lo que ve un jugador, para las pruebas: casillas (abierta, número o -1), columnas, palas y olfateos.</summary>
    public (int Cols, int Rows, int Digs, int Sniffs, bool Ready) Look => (cols, rows, digs, sniffs, target < 0 && end <= 0 && dig <= 0);

    public (bool Open, bool Smelt, int Near, bool Truffle) Seen(int i) => (cells[i].Open, cells[i].Smelt, cells[i].Near, cells[i].Open && cells[i].What is What.Truffle or What.White);

    public Vector2 At(int i) => new(((W - 74) / 2) + (((i % cols) - ((cols - 1) / 2f)) * Side) + 6, TopY + (((i / cols) + 0.62f) * Tall));

    private void Lay()
    {
        board++;
        (cols, rows) = H.By((6, 4), (7, 5), (8, 5));
        cells = new Cell[cols * rows];
        left = H.By(4, 5, 6) + board - 1;
        digs = H.By(8, 8, 7) + (board / 2);
        sniffs = H.By(3, 3, 2);
        end = 0;
        target = -1;
        var spots = new List<int>();
        for (var i = 0; i < cells.Length; i++)
            spots.Add(i);
        int Take()
        {
            var k = H.Rng.Next(spots.Count);
            var at = spots[k];
            spots.RemoveAt(k);
            return at;
        }

        for (var i = 0; i < left; i++)
            cells[Take()].What = i == 0 ? What.White : What.Truffle;
        for (var i = 0; i < H.By(2, 3, 4) + board - 1; i++)
            cells[Take()].What = What.Stinky;
        for (var i = 0; i < cells.Length; i++)
            cells[i].Near = Count(i);

        // Para empezar con algo, un hoyo ya abierto cerca del centro.
        var best = -1;
        for (var i = 0; i < cells.Length; i++)
        {
            if (cells[i].What == What.Empty && cells[i].Near > 0 && (best < 0 || Vector2.Distance(At(i), new Vector2(W / 2, 200)) < Vector2.Distance(At(best), new Vector2(W / 2, 200))))
                best = i;
        }

        if (best >= 0)
            cells[best].Open = true;
    }

    private int Count(int i)
    {
        var n = 0;
        foreach (var k in Around(i))
            n += cells[k].What is What.Truffle or What.White ? 1 : 0;
        return n;
    }

    private IEnumerable<int> Around(int i)
    {
        var (c, r) = (i % cols, i / cols);
        for (var y = Math.Max(0, r - 1); y <= Math.Min(rows - 1, r + 1); y++)
        {
            for (var x = Math.Max(0, c - 1); x <= Math.Min(cols - 1, c + 1); x++)
            {
                if ((y * cols) + x != i)
                    yield return (y * cols) + x;
            }
        }
    }

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        cheer = Math.Max(0, cheer - dt);
        glum = Math.Max(0, glum - dt);
        for (var i = 0; i < cells.Length; i++)
        {
            if (cells[i].Open || cells[i].Shown)
                cells[i].Age += dt;
        }

        hover = -1;
        if (input.Inside)
        {
            for (var i = 0; i < cells.Length; i++)
            {
                var d = input.Mouse - At(i);
                if (MathF.Abs(d.X) < Side / 2 && MathF.Abs(d.Y) < Tall / 2)
                    hover = i;
            }
        }

        if (end > 0)
        {
            end -= dt;
            if (end > 0)
                return;
            if (board >= Clearings)
                End();
            else
                Lay();
            return;
        }

        if (dig > 0)
        {
            dig -= dt;
            if (dig <= 0)
                Arrived();
            return;
        }

        // Se puede cambiar de idea mientras el cerdito va de camino.
        if (hover >= 0 && !cells[hover].Open)
        {
            if (input.Click)
                (target, sniffing) = (hover, false);
            else if (input.RightClick && sniffs > 0 && !cells[hover].Smelt)
                (target, sniffing) = (hover, true);
        }

        walking = false;
        if (target < 0)
            return;
        var to = At(target) + new Vector2(At(target).X > pig.X ? -Side * 0.42f : Side * 0.42f, 3);
        var gap = to - pig;
        if (gap.Length() > 4)
        {
            walking = true;
            var step = Math.Min(gap.Length(), 330 * dt);
            pig += Vector2.Normalize(gap) * step;
            pigStep += step * 0.17f;
            if (MathF.Abs(gap.X) > 2)
                pigFace = MathF.Sign(gap.X);
            return;
        }

        pigFace = At(target).X >= pig.X ? 1 : -1;
        dig = sniffing ? 0.45f : 0.38f;
        H.Sound(SoundCue.Click);
        if (!sniffing)
            Fx.Burst(BitShape.Smoke, At(target), 5, 60, Vg.Col(170, 124, 84), 4, 80, 0.5f);
    }

    private void Arrived()
    {
        var i = target;
        target = -1;
        if (i < 0)
            return;
        var at = At(i) + new Vector2(0, -8);
        if (sniffing)
        {
            sniffs--;
            cells[i].Smelt = true;
            Fx.Ring(at, 30, Vg.Col(214, 190, 250));
            H.Note(5);
            if (cells[i].What is What.Truffle or What.White)
            {
                Fx.Say(at + new Vector2(0, -14), T("truffle.here"), Vg.Col(255, 226, 130), 1.25f, 1.1f);
                cells[i].Shown = true;
            }
            else
            {
                Fx.Say(at + new Vector2(0, -14), T(cells[i].What == What.Stinky ? "truffle.yuck" : "truffle.nothing"), Vg.Col(222, 214, 240), 1.1f, 1);
            }

            return;
        }

        digs--;
        ref var c = ref cells[i];
        c.Open = true;
        c.Age = 0;
        Fx.Burst(BitShape.Leaf, at, 5, 90, Vg.Col(120, 176, 90), 3.4f, 200, 0.7f);
        switch (c.What)
        {
            case What.Truffle:
            case What.White:
                var points = c.What == What.White ? 8 : 4;
                score += points;
                found++;
                left--;
                cheer = 1;
                Fx.Burst(BitShape.Star, at, c.What == What.White ? 14 : 8, 130, c.What == What.White ? Vg.Col(255, 240, 200) : Vg.Col(255, 208, 110), 3.6f, 180, 0.8f);
                Fx.Ring(at, 36, Vg.Col(255, 232, 150));
                Fx.Say(at + new Vector2(0, -16), "+" + points, c.What == What.White ? Vg.Col(255, 236, 160) : Vg.Col(255, 246, 220), c.What == What.White ? 1.5f : 1.2f);

                // Acertar devuelve la pala.
                digs++;
                H.Note(Math.Min(7, found % 8));
                break;
            case What.Stinky:
                stinky++;
                digs = Math.Max(0, digs - 1);
                glum = 1.1f;
                Fx.Shake(0.25f, 4);
                Fx.Burst(BitShape.Smoke, at, 12, 80, Vg.Col(170, 200, 96), 8, -24, 1.1f);
                Fx.Say(at + new Vector2(0, -16), T("truffle.stinky"), Vg.Col(214, 236, 130), 1.15f, 1);
                H.Sound(SoundCue.Cranky);
                break;
            default:
                H.Note(1);
                if (c.Near == 0)
                    Spread(i);
                break;
        }

        if (left <= 0)
        {
            cleared = true;
            var bonus = 4 + digs;
            score += bonus;
            perfect += stinky == 0 ? 1 : 0;
            end = 2;
            cheer = 2;
            Fx.Party(W, 34);
            Fx.Say(new Vector2(W / 2, TopY + 40), T("truffle.bonus", bonus), Vg.Col(255, 232, 140), 1.45f, 1.6f);
            H.Sound(SoundCue.Celebrate);
        }
        else if (digs <= 0)
        {
            cleared = false;
            end = 2.4f;
            glum = 2.4f;
            for (var k = 0; k < cells.Length; k++)
                cells[k].Shown |= cells[k].What is What.Truffle or What.White;
            H.Voice("boar");
        }
    }

    /// <summary>Un hoyo sin olor abre también los de alrededor: ahí no hay nada.</summary>
    private void Spread(int from)
    {
        var open = new Queue<int>();
        open.Enqueue(from);
        while (open.TryDequeue(out var i))
        {
            foreach (var k in Around(i))
            {
                if (cells[k].Open || cells[k].What != What.Empty)
                    continue;
                cells[k].Open = true;
                cells[k].Age = 0;
                Fx.Burst(BitShape.Leaf, At(k), 2, 60, Vg.Col(120, 176, 90), 3, 180, 0.5f);
                if (cells[k].Near == 0)
                    open.Enqueue(k);
            }
        }
    }

    private void End()
    {
        Outcome = new GameOutcome(score, GameStars.Pay(score * 0.45f, 44, 0.1f), 8 + Math.Min(16, score / 4f), T("truffle.end"), T("truffle.score", found));
        if (stinky > 0)
            Outcome.Facts.Add(T("truffle.facts", stinky));
        else
            Outcome.Facts.Add(T("truffle.clean"));
    }

    public override void After(float dt)
    {
        clock += dt;
        cheer = 1;
        glum = 0;
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => RanchPainter.Product(v.At(Vector2.Zero, 0, 0.62f), "truffle", clock), score.ToString()));
        parts.Add(new HudPart(v => Spade(v.At(new Vector2(0, 0), 0.5f, 0.62f)), digs.ToString(), digs <= 2 ? Vg.Col(255, 150, 120) : 0));
        parts.Add(new HudPart(v => Snout(v), sniffs.ToString(), sniffs == 0 ? Vg.Col(170, 150, 150) : 0));
        parts.Add(new HudPart(null, T("truffle.board", board, Clearings)));
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Woods(v, W, TopY - 4, t);
        for (var i = 0; i < cells.Length; i++)
        {
            Patch(v, i, t);

            // El cerdito va entre las filas, por delante de la suya.
            if (i % cols == cols - 1 && (int)Math.Clamp((pig.Y - TopY) / Tall, 0, rows - 1) == i / cols)
                Pig(v, t);
        }

        Basket(v, t);
        for (var i = 0; i < (W / 19) + 1; i++)
        {
            if (i % 6 == 3)
                Toadstool(v.At(new Vector2(i * 19, 328), 0, 0.8f), Vg.Col(222, 88, 82));
            else
                GameArt.Tuft(v, i * 19, 331, 15 + (i * 7 % 6), Vg.Col(56, 116, 74), t);
        }
    }

    private static void Woods(Vg v, float w, float y, float t)
    {
        GameArt.Grad(v, -12, -12, w + 12, y + 6, Vg.Col(92, 156, 150), Vg.Col(206, 232, 178));

        // Tres hileras de árboles que se pierden en la niebla.
        for (var row = 0; row < 3; row++)
        {
            var n = 11 - (row * 2);
            for (var i = 0; i < n; i++)
            {
                var x = ((i + (row * 0.5f)) * (w + 40) / (n - 1)) - 20;
                ScenePainter.DistantTree(v, x, y + 2, 44 + (row * 8) + (i * 7 % 13), 24 + (row * 5), row switch { 0 => Vg.Col(136, 194, 168), 1 => Vg.Col(98, 168, 134), _ => Vg.Col(66, 138, 104) }, i + (row * 7));
            }

            GameArt.Grad(v, -12, y - 34 + (row * 8), w + 12, y + 4, Vg.Col(214, 238, 200, 0), Vg.Col(214, 238, 200, 84));
        }

        // Rayos de sol entre las copas.
        for (var i = 0; i < 4; i++)
        {
            var x = w * (0.16f + (i * 0.23f));
            var a = 0.12f + (MathF.Sin((t * 0.6f) + i) * 0.05f);
            GameArt.Beam(v, new Vector2(x, -10), new Vector2(x - 46, 300), 26, Vg.Col(255, 246, 190), a);
        }

        GameArt.Grad(v, -12, y, w + 12, 342, Vg.Col(140, 190, 104), Vg.Col(84, 146, 86));
        for (var i = 0; i < 110; i++)
        {
            var (x, d) = (FarmStage.Hash(i, 31) * w, FarmStage.Hash(i, 32));
            var gy = y + 6 + (d * (330 - y));
            if (i % 16 == 0)
                Toadstool(v.At(new Vector2(x, gy), 0, 0.45f + (d * 0.2f)), i % 32 == 0 ? Vg.Col(222, 88, 82) : Vg.Col(214, 160, 100));
            else if (i % 7 == 0)
                Leaf(v, x, gy, i, Vg.Col(222, 150, 74));
            else
                GameArt.Tuft(v, x, gy, 6 + (d * 6), i % 2 == 0 ? Vg.Col(72, 134, 80) : Vg.Col(104, 164, 84), t);
        }

        // Dos robles a los lados, con sus raíces y un búho.
        Oak(v.At(new Vector2(4, y + 34)), t, 1);
        Oak(v.At(new Vector2(w - 2, y + 26)), t, -1);

        // Motas de luz.
        for (var i = 0; i < 12; i++)
        {
            var (x, q) = ((FarmStage.Hash(i, 41) * w) + (MathF.Sin(t + i) * 9), ((t * 0.06f) + FarmStage.Hash(i, 42)) % 1);
            v.Circle(x, 300 - (q * 240), 1.5f, Vg.Col(255, 250, 200, (byte)(150 * MathF.Sin(q * MathF.PI))));
        }
    }

    private static void Oak(Vg v, float t, int side)
    {
        var bark = Vg.Col(132, 92, 76);
        var m = v;
        m.Stretch *= new Vector2(side, 1);
        m.Fan(new Vector2(0, -40), Craft.Soft(new(-24, -110), new(14, -110), new(15, -44), new(22, -12), new(44, 2), new(20, 3), new(8, -2), new(-24, 5)), bark, Craft.L, 2);
        foreach (var (x, y, l) in new[] { (4f, -84f, 26f), (9f, -54f, 22f), (0f, -46f, 18f), (12f, -28f, 14f), (3f, -20f, 13f) })
            m.Curve(x, y, x + 2.4f, y + (l * 0.5f), x + 0.6f, y + l, Vg.Darken(bark, 0.28f), 1.7f);
        m.Curve(12, -96, 13, -50, 20, -14, Vg.Lighten(bark, 0.24f), 1.7f);
        m.Ellipse(3, -62, 6.6f, 9, Vg.Darken(bark, 0.5f), Craft.L, 1.6f);
        if (side > 0)
        {
            var blink = t % 4 < 0.14f;
            foreach (var x in new[] { 0.4f, 5.6f })
            {
                m.Circle(x, -63, 2.3f, Vg.Col(255, 236, 130));
                if (!blink)
                    m.Circle(x, -63, 1.1f, Craft.L);
            }
        }

        foreach (var (x, y, r) in new[] { (-10f, -116f, 26f), (20f, -122f, 27f), (42f, -108f, 19f) })
            ScenePainter.Foliage(m, x, y, r, Vg.Col(82, 156, 92), (int)x, t);
        for (var i = 0; i < 4; i++)
            m.Ellipse(16 + (i * 6), -5 + (i * 2), 5, 2.4f, Vg.Col(118, 172, 86));
    }

    private static void Toadstool(Vg v, uint cap)
    {
        Craft.Round(v, -3, -10, 3, 0, 2.4f, Vg.Col(255, 244, 224), Craft.L, 1.4f);
        v.Fan(new Vector2(0, -12), Craft.Soft(new(-11, -8), new(-8, -17), new(0, -21), new(8, -17), new(11, -8), new(0, -7)), cap, Craft.L, 1.6f);
        foreach (var (x, y, r) in new[] { (-5f, -12f, 1.7f), (1f, -17f, 1.9f), (6f, -11.4f, 1.5f) })
            v.Circle(x, y, r, Vg.Col(255, 250, 240));
        v.Curve(-7.4f, -14, -5, -18, -1, -19, Vg.Col(255, 255, 255, 150), 1.3f);
    }

    private static void Leaf(Vg v, float x, float y, int i, uint col)
        => MogPainter.Leaf(v.At(new Vector2(x, y), i * 1.3f), new Vector2(0, -8), 4, col, Craft.L);

    private void Patch(Vg v, int i, float t)
    {
        ref var c = ref cells[i];
        var at = At(i);
        var (hw, hh) = (Side * 0.46f, Tall * 0.42f);
        var m = v.At(at);
        var lit = hover == i && !c.Open && end <= 0;
        if (!c.Open)
        {
            // Un rodal de tierra con hojarasca, distinto en cada sitio.
            var earth = Vg.Col(176, 128, 88);
            var k = lit ? 1.05f : 1;
            m.Ellipse(0, 2.4f, hw * k, hh * k, Vg.Col(40, 70, 40, 90));
            m.Ellipse(0, 0, hw * k, hh * k, lit ? Vg.Lighten(earth, 0.2f) : earth, lit ? Vg.Col(255, 236, 150) : Vg.Darken(earth, 0.44f), lit ? 2.4f : 1.5f);
            m.Ellipse(-hw * 0.12f, -hh * 0.2f, hw * 0.74f, hh * 0.6f, Vg.Lighten(earth, lit ? 0.32f : 0.14f));
            for (var q = 0; q < 6; q++)
            {
                var (s, cs) = MathF.SinCos((q * 1.05f) + (FarmStage.Hash(i, 51) * 6));
                var r = 0.4f + (FarmStage.Hash((i * 7) + q, 52) * 0.4f);
                if (q % 3 == 0)
                    Leaf(m, cs * hw * r, s * hh * r, i + q, q == 0 ? Vg.Col(226, 144, 70) : Vg.Col(206, 178, 84));
                else
                    m.Ellipse(cs * hw * r, s * hh * r, 1.8f, 1.2f, Vg.Darken(earth, 0.26f));
            }

            for (var q = 0; q < 5; q++)
                GameArt.Tuft(m, (q - 2) * hw * 0.42f, hh * (0.98f - (MathF.Abs(q - 2) * 0.13f)), 6.4f, q % 2 == 0 ? Vg.Col(84, 148, 80) : Vg.Col(114, 174, 88), t);
            if (c.Shown)
                Peek(m.At(new Vector2(0, -2)), c.What, t);
            else if (c.Smelt)
                Badge(m.At(new Vector2(0, -3)), c.Near, true);
            if (target == i)
            {
                var a = m.At(new Vector2(0, -20 - (MathF.Abs(MathF.Sin(t * 6)) * 4)));
                a.Tri(-6, -8, 6, -8, 0, 2, sniffing ? Vg.Col(196, 168, 246) : Vg.Col(255, 222, 110), Craft.L, 1.6f);
            }

            return;
        }

        // El hoyo, con su reborde de tierra removida.
        var soil = Vg.Col(150, 104, 72);
        var grow = Math.Min(1, 0.5f + (c.Age * 4));
        for (var q = 0; q < 11; q++)
        {
            var (s, cs) = MathF.SinCos(q * MathF.Tau / 11);
            m.Ellipse(cs * hw * 0.86f * grow, s * hh * 0.86f * grow, 6.4f + (q * 3 % 4), 4.4f, q % 2 == 0 ? soil : Vg.Lighten(soil, 0.14f), Vg.Darken(soil, 0.46f), 1.2f);
        }

        m.Ellipse(0, 0, hw * 0.76f * grow, hh * 0.76f * grow, Vg.Col(84, 56, 50), Vg.Col(54, 36, 40), 1.6f);
        m.Ellipse(0, hh * 0.16f, hw * 0.62f * grow, hh * 0.52f * grow, Vg.Col(108, 74, 58));
        for (var q = 0; q < 3; q++)
            m.Curve((q - 1) * hw * 0.4f, -hh * 0.66f, ((q - 1) * hw * 0.4f) + 2, -hh * 0.4f, (q - 1) * hw * 0.34f, -hh * 0.2f, Vg.Col(196, 156, 112), 1.4f);
        if (c.What == What.Stinky)
            Stinker(m, t);
        else if (c.What == What.Empty)
            Badge(m, c.Near, false);
        else
            Peek(m.At(new Vector2(0, -4 - (MathF.Max(0, 1 - (c.Age * 2.4f)) * -10))), c.What, t);
    }

    private static void Peek(Vg v, What what, float t)
    {
        var bob = v.At(new Vector2(0, MathF.Sin(t * 3) * 1.2f), 0, what == What.White ? 0.9f : 0.8f);
        for (var i = 0; i < 8; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 8) + (t * 0.8f));
            bob.Line(c * 17, s * 17, c * 23, s * 23, Vg.Col(255, 236, 150, 170), 2.4f);
        }

        if (what != What.White)
        {
            RanchPainter.Product(bob, "truffle", t);
            return;
        }

        // La blanca, la más buscada.
        var col = Vg.Col(250, 232, 196);
        bob.Fan(Vector2.Zero, Craft.Soft(new(-15, 1), new(-13, -10), new(-3, -15), new(9, -13), new(16, -3), new(13, 9), new(2, 14), new(-11, 11)), col, Craft.L, 1.8f);
        foreach (var (x, y, r) in new[] { (-6f, -4f, 3f), (5f, -6f, 2.6f), (8f, 4f, 3f), (-3f, 6f, 2.6f), (-10f, 4f, 2f) })
            bob.Arc(x, y, r, r * 0.8f, 0.4f, 4.4f, Vg.Darken(col, 0.24f), 1.4f);
        bob.Curve(-10, -7, -5, -12, 3, -12, Craft.White, 2);
        bob.Star(11, -12, 5 + MathF.Sin(t * 5), Vg.Col(255, 248, 200), t);
    }

    /// <summary>La chapita con el número de trufas que huelen cerca.</summary>
    private static void Badge(Vg v, int n, bool smelt)
    {
        if (n == 0 && !smelt)
            return;
        var col = n switch { 0 => Vg.Col(216, 208, 204), 1 => Vg.Col(150, 210, 240), 2 => Vg.Col(156, 218, 138), 3 => Vg.Col(255, 212, 108), 4 => Vg.Col(255, 166, 96), _ => Vg.Col(248, 122, 118) };
        v.Circle(0, 1.6f, 11.4f, Vg.Col(30, 20, 24, 120));
        v.Circle(0, 0, 11, Craft.Walnut, Craft.L, 1.7f);
        v.Circle(0, 0, 8.6f, col, Vg.Darken(col, 0.3f), 1.2f);
        v.Arc(0, 0, 6.8f, 6.8f, 3.5f, 4.9f, Vg.Col(255, 255, 255, 190), 1.6f);
        var px = 14.5f * v.Scale;
        var text = n.ToString();
        var size = UiKit.Measure(text, px);
        UiKit.Write(v.Dl, text, px, v.P(0, 0) - (size / 2), Vg.Col(58, 40, 48));
        if (smelt)
            Snout(v.At(new Vector2(10, -9), 0, 0.6f));
    }

    private static void Snout(Vg v)
    {
        v.Ellipse(0, 0, 9.4f, 7.4f, Vg.Col(255, 178, 178), Craft.L, 1.6f);
        v.Ellipse(-3.2f, 0.4f, 1.7f, 2.6f, Vg.Col(150, 76, 88));
        v.Ellipse(3.2f, 0.4f, 1.7f, 2.6f, Vg.Col(150, 76, 88));
        v.Curve(-5.4f, -4, -2, -6, 2.4f, -5.4f, Vg.Col(255, 255, 255, 190), 1.4f);
    }

    private static void Spade(Vg v)
    {
        Craft.Round(v, -2.2f, -17, 2.2f, 4, 1.6f, Craft.Oak, Craft.L, 1.5f);
        Craft.Round(v, -6, -21, 6, -16.6f, 2, Vg.Col(214, 92, 84), Craft.L, 1.5f);
        v.Fan(new Vector2(0, 9), Craft.Soft(new(-7, 3), new(7, 3), new(6, 12), new(0, 19), new(-6, 12)), Vg.Col(206, 214, 230), Craft.L, 1.6f);
        v.Line(-3, 6, -2.4f, 12, Craft.White, 1.6f);
    }

    private static void Stinker(Vg v, float t)
    {
        var m = v.At(new Vector2(0, 6), 0, 0.92f);
        Toadstool(m, Vg.Col(150, 172, 84));
        m.Arc(-3, -4.6f, 1.5f, 1.2f, MathF.PI + 0.3f, MathF.Tau - 0.3f, Craft.L, 1.2f);
        m.Arc(3, -4.6f, 1.5f, 1.2f, MathF.PI + 0.3f, MathF.Tau - 0.3f, Craft.L, 1.2f);
        for (var i = 0; i < 3; i++)
        {
            var q = ((t * 0.5f) + (i / 3f)) % 1;
            var x = (i - 1) * 9;
            m.Curve(x, -20 - (q * 12), x + 5, -25 - (q * 12), x, -30 - (q * 12), Vg.WithAlpha(Vg.Col(180, 210, 96), MathF.Sin(q * MathF.PI)), 2.4f);
        }
    }

    private void Pig(Vg v, float t)
    {
        var busy = dig > 0;
        var hop = cheer > 0 ? MathF.Abs(MathF.Sin(t * 9)) * 7 : 0;
        var m = v.At(pig + new Vector2(busy ? MathF.Sin(t * 40) * 1.2f : 0, -hop), busy ? 0.1f * pigFace : 0, 0.82f);
        Craft.Shadow(m, 0, hop, 24, 4);
        m.Stretch *= new Vector2(pigFace, 1);
        RanchPainter.Beast(m, "boar", new BeastPose(pigStep, walking, busy, false, false, 0, cheer > 0), t, 0);

        // Un pañuelo de buscador y su lámpara.
        m.Curve(7, -26, 11, -12, 19, -13, Craft.L, 6.4f);
        m.Curve(7, -26, 11, -12, 19, -13, Vg.Col(92, 160, 220), 4);
        m.Tri(9, -17, 17, -13, 9, -7, Vg.Col(92, 160, 220), Craft.L, 1.4f);
        if (busy && !sniffing)
        {
            for (var i = 0; i < 4; i++)
            {
                var q = ((t * 3) + (i * 0.25f)) % 1;
                m.Circle(22 - (q * 34), -6 - (MathF.Sin(q * MathF.PI) * 20), 2.6f - q, Vg.Col(150, 104, 72), Craft.L, 1);
            }
        }
        else if (busy)
        {
            for (var i = 0; i < 3; i++)
            {
                var q = ((t * 1.6f) + (i / 3f)) % 1;
                m.Arc(30, -14, 5 + (q * 14), 4 + (q * 10), -0.7f, 0.7f, Vg.WithAlpha(Vg.Col(222, 204, 255), 1 - q), 2.4f);
            }
        }
    }

    private void Basket(Vg v, float t)
    {
        // Tu moogle, con el cesto donde van cayendo.
        var x = W - 46;
        var y = Math.Min(292, H.Low - 14);
        GameArt.Mog(v, x, y, 0.86f, H.Look, glum > 0 ? GameArt.Glum(t) : cheer > 0 ? GameArt.Cheer(t) : GameArt.Idle(t), t, true);
        var m = v.At(new Vector2(x - 2, y + 15), 0, 0.86f);
        Craft.Shadow(m, 0, 1, 27, 4);
        m.Arc(0, -17, 20, 22, MathF.PI, MathF.Tau, Craft.L, 5);
        m.Arc(0, -17, 20, 22, MathF.PI, MathF.Tau, Vg.Col(206, 150, 92), 2.6f);
        for (var i = 0; i < Math.Min(found, 9); i++)
            RanchPainter.Product(m.At(new Vector2(-14 + (i % 5 * 7) + (i / 5 * 4), -19 - (i / 5 * 7)), i, 0.36f), "truffle", 0);
        m.Poly(new Vector2[] { new(-23, -19), new(23, -19), new(18, 0), new(-18, 0) }, Vg.Col(222, 168, 104), Craft.L, 1.8f);
        for (var r = 0; r < 3; r++)
        {
            for (var i = 0; i < 6; i++)
                m.Curve(-19 + (i * 7) + (r % 2 * 2), -16 + (r * 5.4f), -16 + (i * 7) + (r % 2 * 2), -13.4f + (r * 5.4f), -13 + (i * 7) + (r % 2 * 2), -16 + (r * 5.4f), Vg.Col(170, 116, 70), 1.5f);
        }

        Craft.Round(m, -25, -22, 25, -17, 2.4f, Vg.Col(238, 190, 124), Craft.L, 1.6f);
        m.Poly(new Vector2[] { new(4, -20), new(20, -20), new(16, -8), new(11, -12), new(6, -7) }, Vg.Col(222, 92, 96), Craft.L, 1.4f);
        foreach (var (dx, dy) in new[] { (9f, -17f), (15f, -16f), (12f, -13f) })
            m.Circle(dx, dy, 1.1f, Craft.White);
    }

    /// <summary>La escena de su tarjeta.</summary>
    public static void Banner(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 60, Vg.Col(98, 164, 152), Vg.Col(204, 232, 178));
        for (var row = 0; row < 2; row++)
        {
            for (var i = 0; i < 9; i++)
                ScenePainter.DistantTree(v, (i + (row * 0.5f)) * w / 8, 56, 32 + (row * 6) + (i * 7 % 9), 18, row == 0 ? Vg.Col(120, 184, 154) : Vg.Col(74, 146, 108), i);
        }

        GameArt.Beam(v, new Vector2(w * 0.4f, -6), new Vector2(w * 0.3f, 100), 16, Vg.Col(255, 246, 190), 0.18f);
        GameArt.Grad(v, 0, 54, w, 104, Vg.Col(140, 190, 104), Vg.Col(84, 146, 86));
        for (var i = 0; i < 3; i++)
        {
            var m = v.At(new Vector2(w * (0.36f + (i * 0.17f)), 82), 0, 0.92f);
            for (var q = 0; q < 9; q++)
            {
                var (s, c) = MathF.SinCos(q * MathF.Tau / 9);
                m.Ellipse(c * 17, s * 8, 5, 3.6f, Vg.Col(160, 112, 78), Vg.Col(82, 56, 48), 1.1f);
            }

            m.Ellipse(0, 0, 15, 7, Vg.Col(84, 56, 50), Vg.Col(54, 36, 40), 1.4f);
            if (i == 1)
                Peek(m.At(new Vector2(0, -8 - (MathF.Abs(MathF.Sin(t * (lit ? 4 : 2))) * 7)), 0, 0.78f), What.Truffle, t);
            else
                Badge(m.At(new Vector2(0, -2), 0, 0.92f), i == 0 ? 1 : 2, false);
        }

        var pig = v.At(new Vector2(w * 0.17f, 92), 0, 0.86f);
        RanchPainter.Beast(pig, "boar", new BeastPose(t * 6, lit, !lit, false, false, 0, lit), t, 0);
        GameArt.Mog(v, w * 0.87f, 94, 0.62f, look, lit ? GameArt.Cheer(t) : GameArt.Idle(t), t, true);
        for (var i = 0; i < w / 24; i++)
            GameArt.Tuft(v, i * 24, 102, 9, Vg.Col(56, 116, 74), t);
        Toadstool(v.At(new Vector2(w * 0.04f, 98), 0, 0.8f), Vg.Col(222, 88, 82));
    }
}
