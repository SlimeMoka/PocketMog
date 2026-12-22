using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Parejas a la hora del té: se enseñan un momento las cartas y luego hay que encontrarlas de dos en dos. Entre los dulces hay
/// parejas con truco: la lupa enseña todas un instante, el reloj da tiempo y el tomberi cambia dos cartas de sitio.
/// </summary>
internal sealed class MemoryGame : SoloGame
{
    private const float PeekTime = 2.6f;

    private static readonly string[] Treats = { "kupo_nut", "cookie", "cake", "apple", "pudding", "icecream", "candy", "honey", "pancakes", "chocolate", "strawberry", "tea" };

    private readonly Card[] cards;
    private readonly int cols;
    private readonly int rows;
    private readonly int pairs;
    private float clock;
    private float peek = PeekTime;
    private float lens;
    private float left;
    private int first = -1;
    private int second = -1;
    private float wait;
    private int found;
    private int misses;
    private int streak;
    private int bestStreak;
    private int bonus;
    private int hover = -1;
    private bool swapped;
    private (int A, int B) swap = (-1, -1);
    private float swapTime = -1;
    private float pleased;
    private float upset;

    public MemoryGame(GameHost host)
        : base(host)
    {
        (cols, rows) = host.By((4, 3), (4, 4), (5, 4));
        pairs = cols * rows / 2;
        left = host.By(100f, 90f, 80f);
        cards = new Card[cols * rows];
        var faces = new List<string>();
        var foods = PickFoods(host.Rng, pairs);
        for (var i = 0; i < pairs; i++)
            faces.Add(foods[i]);
        faces[0] = "@lens";
        if (!host.Easy)
        {
            faces[1] = "@clock";
            faces[2] = "@tomberi";
        }

        faces.AddRange(faces.ToArray());
        for (var i = faces.Count - 1; i > 0; i--)
        {
            var j = host.Rng.Next(i + 1);
            (faces[i], faces[j]) = (faces[j], faces[i]);
        }

        for (var i = 0; i < cards.Length; i++)
            cards[i] = new Card { Face = faces[i], Deal = 0.04f * i };
    }

    private sealed class Card
    {
        public required string Face;

        /// <summary>De 0 (boca abajo) a 1 (boca arriba).</summary>
        public float Flip;
        public bool Up;
        public bool Found;
        public float Pop;
        public float Shake;
        public float Deal;
    }

    /// <summary>Parejas encontradas y fallos, para las pruebas.</summary>
    public (int Found, int Misses) State => (found, misses);

    public override string Hint => peek > 0 ? T("memory2.peek") : lens > 0 ? T("memory2.lens") : swapTime >= 0 ? T("memory2.swap") : T("memory2.hint");

    public override float Left => Math.Clamp(left / H.By(100f, 90f, 80f), 0, 1);

    private static List<string> PickFoods(Random rng, int n)
    {
        var all = new List<string>();
        foreach (var f in Catalog.Foods)
        {
            if (f.Kind == ItemKind.Food && f.Id != "medicine")
                all.Add(f.Id);
        }

        if (all.Count < n)
            all.AddRange(Treats);
        for (var i = all.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (all[i], all[j]) = (all[j], all[i]);
        }

        return all.GetRange(0, n);
    }

    // ---------------- Reglas ----------------

    private float CardH => 246f / rows;

    private Vector2 CardSize => new(Math.Min((CardH - 7) * 0.84f, (W - 132) / cols - 6), CardH - 7);

    private Vector2 Spot(int i)
    {
        var size = CardSize;
        var step = new Vector2(size.X + 8, CardH);
        return new Vector2((W / 2) + (((i % cols) - ((cols - 1) / 2f)) * step.X), 46 + (CardH * ((i / cols) + 0.5f)));
    }

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        Common(dt);
        if (peek > 0)
        {
            peek -= dt;
            if (peek <= 0)
                H.Sound(SoundCue.Click);
            return;
        }

        if (lens > 0)
        {
            lens -= dt;
            return;
        }

        if (swapTime >= 0)
        {
            swapTime += dt * 1.2f;
            if (swapTime < 1)
                return;
            (cards[swap.A], cards[swap.B]) = (cards[swap.B], cards[swap.A]);
            swapTime = -1;
        }

        left -= dt;
        if (left <= 0)
        {
            End(false);
            return;
        }

        if (wait > 0)
        {
            wait -= dt;
            if (wait <= 0)
                Check();
            return;
        }

        hover = At(input.Mouse);
        if (!input.Click || hover < 0 || cards[hover].Found || cards[hover].Up)
            return;
        cards[hover].Up = true;
        H.Sound(SoundCue.Click);
        if (first < 0)
        {
            first = hover;
            Tomberi();
        }
        else
        {
            second = hover;
            wait = cards[first].Face == cards[second].Face ? 0.42f : 0.95f;
        }
    }

    private void Common(float dt)
    {
        pleased = Math.Max(0, pleased - dt);
        upset = Math.Max(0, upset - dt);
        foreach (var c in cards)
        {
            c.Deal = Math.Max(0, c.Deal - dt);
            var up = c.Up || c.Found || peek > 0.3f || lens > 0.3f;
            c.Flip += Math.Clamp((up ? 1 : 0) - c.Flip, -dt * 5, dt * 5);
            c.Pop = Math.Max(0, c.Pop - (dt * 2.4f));
            c.Shake = Math.Max(0, c.Shake - (dt * 2.6f));
        }
    }

    public int At(Vector2 m)
    {
        var half = (CardSize / 2) + new Vector2(2, 2);
        for (var i = 0; i < cards.Length; i++)
        {
            var d = m - Spot(i);
            if (MathF.Abs(d.X) < half.X && MathF.Abs(d.Y) < half.Y)
                return i;
        }

        return -1;
    }

    /// <summary>La primera vez que sale, el tomberi cambia de sitio dos cartas tapadas, a la vista de todos.</summary>
    private void Tomberi()
    {
        if (swapped || cards[first].Face != "@tomberi")
            return;
        var free = new List<int>();
        for (var i = 0; i < cards.Length; i++)
        {
            if (!cards[i].Found && !cards[i].Up)
                free.Add(i);
        }

        swapped = true;
        if (free.Count < 3)
            return;
        var a = H.Rng.Next(free.Count);
        var b = (a + 1 + H.Rng.Next(free.Count - 1)) % free.Count;
        swap = (free[a], free[b]);
        swapTime = 0;
        upset = 1.2f;
        H.Sound(SoundCue.Cranky);
    }

    private void Check()
    {
        var (a, b) = (cards[first], cards[second]);
        var mid = (Spot(first) + Spot(second)) / 2;
        if (a.Face != b.Face)
        {
            a.Up = b.Up = false;
            a.Shake = b.Shake = 1;
            misses++;
            streak = 0;
            upset = 0.9f;
            H.Sound(SoundCue.Sad);
            first = second = -1;
            return;
        }

        a.Found = b.Found = true;
        a.Pop = b.Pop = 1;
        found++;
        streak++;
        bestStreak = Math.Max(bestStreak, streak);
        pleased = 1.2f;
        H.Note(Math.Min(7, found));
        foreach (var i in new[] { first, second })
        {
            Fx.Burst(BitShape.Star, Spot(i), 6, 90, Vg.Col(255, 226, 120), 3, 120, 0.7f);
            Fx.Ring(Spot(i), 34, Vg.Col(255, 240, 180));
        }

        if (streak >= 2)
        {
            bonus += 3;
            Fx.Say(mid, T("memory2.streak", streak), Vg.Col(255, 224, 130));
        }

        switch (a.Face)
        {
            case "@lens" when found < pairs:
                lens = 1.5f;
                break;
            case "@clock":
                left = Math.Min(left + 10, H.By(100f, 90f, 80f));
                Fx.Say(mid + new Vector2(0, -22), T("memory2.clock"), Vg.Col(150, 230, 255));
                break;
        }

        first = second = -1;
        if (found == pairs)
            End(true);
    }

    private void End(bool all)
    {
        var points = Math.Max(0, (found * 10) + (all ? (int)left : 0) + bonus - (misses * 2));
        Outcome = new GameOutcome(points, all ? (pairs * 3) + (left / 3) : found * 3, all ? 10 + pairs : 6 + found, T(all ? "memory2.win" : "game2.time_up"), T("memory2.score", found, pairs)) { Won = all };
        Outcome.Facts.Add(T("memory2.misses", misses));
        if (all)
            Outcome.Facts.Add(T("memory2.left", (int)left));
        if (bestStreak >= 3)
            Outcome.Facts.Add(T("game2.streak", bestStreak));
        if (all)
            Fx.Party(W);
        H.Sound(all ? SoundCue.Win : SoundCue.Lose);
    }

    public override void After(float dt)
    {
        clock += dt;
        Common(dt);
        foreach (var c in cards)
            c.Up = true;
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => Back(v, new Vector2(17, 23)), $"{found}/{pairs}"));
        parts.Add(new HudPart(v => GameArt.Clock(v.At(new Vector2(0, 1), 0, 0.95f), clock), Math.Max(0, (int)MathF.Ceiling(left)).ToString(), left < 12 ? Vg.Col(255, 150, 120) : 0));
        if (misses > 0)
            parts.Add(new HudPart(v => Cross(v, 7), misses.ToString()));
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Room(v, t);

        // Los dos anfitriones, a los lados de la mesa.
        var side = Math.Max(30, ((W / 2) - ((cols * (CardSize.X + 8)) / 2)) / 2);
        var chef = pleased > 0 ? GameArt.Cheer(t, 1) : upset > 0 ? GameArt.Glum(t) : GameArt.Idle(t, 3);
        chef.LookX = 0.8f;
        GameArt.Mog(v, side, 246, 0.66f, GameArt.Friend(12, "fur_cream", "pom_pink", "hat_chef", "outfit_chef"), chef, t);
        var you = Outcome != null ? (Outcome.Won ? GameArt.Cheer(t) : GameArt.Glum(t)) : pleased > 0 ? GameArt.Cheer(t) : upset > 0 ? Think(t) : GameArt.Idle(t);
        you.LookX = you.LookX == 0 ? -0.8f : you.LookX;
        GameArt.Mog(v, W - side, 246, 0.66f, H.Look, you, t);
        TeaTable(v, t);

        for (var i = 0; i < cards.Length; i++)
        {
            if (swapTime < 0 || (i != swap.A && i != swap.B))
                DrawCard(v, i, Spot(i), t);
        }

        if (swapTime >= 0)
        {
            // Las dos que cambian pasan por encima de las demás, una por arriba y otra por abajo.
            var k = swapTime * swapTime * (3 - (2 * swapTime));
            var (a, b) = (Spot(swap.A), Spot(swap.B));
            var side2 = new Vector2(-(b - a).Y, (b - a).X);
            var bow = side2.LengthSquared() > 1 ? Vector2.Normalize(side2) * MathF.Sin(k * MathF.PI) * 30 : Vector2.Zero;
            DrawCard(v, swap.A, Vector2.Lerp(a, b, k) + bow, t, 1.1f);
            DrawCard(v, swap.B, Vector2.Lerp(b, a, k) - bow, t, 1.1f);
        }
    }

    private static MogPose Think(float t)
    {
        var p = GameArt.Idle(t);
        p.ReachR = 1;
        p.HandR = new Vector2(12, -42);
        p.HeadTilt = 0.1f;
        p.Mouth = Mouth.Flat;
        p.LookX = -0.8f;
        p.LookY = -0.4f;
        return p;
    }

    private void DrawCard(Vg v, int i, Vector2 at, float t, float big = 1)
    {
        var c = cards[i];
        var size = CardSize;

        // Se reparten desde arriba al empezar.
        var deal = Math.Clamp(c.Deal * 3, 0, 1);
        at.Y -= deal * 210;
        var tilt = (c.Shake > 0 ? MathF.Sin(c.Shake * 24) * 0.09f * c.Shake : 0) + (deal * 0.5f);
        var pop = 1 + (MathF.Sin(c.Pop * MathF.PI) * 0.16f);
        var over = hover == i && Outcome == null && !c.Up && !c.Found && peek <= 0 && wait <= 0;
        var lift = over ? 3 : 0;
        var turn = c.Flip * MathF.PI;
        var wide = Math.Max(0.05f, MathF.Abs(MathF.Cos(turn)));
        var m = v.At(at + new Vector2(0, -lift - (MathF.Sin(turn) * 7)), tilt, pop * big);
        v.Ellipse(at.X, at.Y + (size.Y * 0.47f), size.X * 0.5f * Math.Max(0.4f, wide), 4 + (lift * 0.4f), Vg.Col(60, 30, 30, 60));
        m.Stretch *= new Vector2(wide, 1);
        if (MathF.Cos(turn) > 0)
            Back(m, size, over);
        else
            Front(m, size, c, t);
    }

    /// <summary>El dorso: rojo cereza con cenefa dorada y un pompón.</summary>
    internal static void Back(Vg v, Vector2 size, bool lit = false)
    {
        var (w, h) = (size.X / 2, size.Y / 2);
        var col = lit ? Vg.Col(222, 92, 108) : Vg.Col(196, 66, 88);
        Craft.Round(v, -w, -h, w, h, size.X * 0.13f, Vg.Col(255, 248, 232), MogPainter.Line, 1.7f);
        var e = size.X * 0.075f;
        Craft.Round(v, -w + e, -h + e, w - e, h - e, size.X * 0.08f, col, Craft.Gold, 1.2f);
        if (size.X < 24)
        {
            v.Circle(0, 0, size.X * 0.2f, Vg.Col(255, 226, 226));
            return;
        }

        // Rombos y esquinas.
        foreach (var sy in stackalloc[] { -1, 1 })
        {
            foreach (var sx in stackalloc[] { -1, 1 })
            {
                v.Line(0, sy * h * 0.72f, sx * w * 0.66f, 0, Vg.Col(255, 214, 160, 120), 1.2f);
                v.Circle(sx * w * 0.62f, sy * h * 0.72f, size.X * 0.045f, Craft.Gold);
            }
        }

        var r = size.X * 0.17f;
        foreach (var s in stackalloc[] { -1, 1 })
            v.Fan(new Vector2(s * r * 1.5f, -1), new Vector2[] { new(s * r * 0.7f, 1), new(s * r * 1.3f, -r * 1.1f), new(s * r * 2.3f, -r * 0.9f), new(s * r * 1.9f, r * 0.1f), new(s * r * 1.4f, r * 0.7f) }, Vg.Col(255, 226, 190), MogPainter.Line, 1);
        MogPainter.DrawPom(v, PomShape.Round, Vg.Col(250, 226, 130), Vector2.Zero, r, MogPainter.Line, 0);
    }

    private static void Front(Vg v, Vector2 size, Card c, float t)
    {
        var (w, h) = (size.X / 2, size.Y / 2);
        var special = c.Face[0] == '@';
        var tint = c.Face switch { "@lens" => Vg.Col(214, 238, 255), "@clock" => Vg.Col(255, 240, 200), "@tomberi" => Vg.Col(206, 232, 206), _ => Vg.Col(255, 246, 236) };
        Craft.Round(v, -w, -h, w, h, size.X * 0.13f, c.Found ? Vg.Col(255, 232, 160) : Vg.Col(255, 253, 246), MogPainter.Line, 1.7f);
        var e = size.X * 0.075f;
        Craft.Round(v, -w + e, -h + e, w - e, h - e, size.X * 0.08f, tint, special ? Craft.Gold : Vg.Col(236, 196, 170), 1.2f);
        foreach (var s in stackalloc[] { -1, 1 })
            v.Heart(s * (w - (e * 2.6f)), s * (h - (e * 2.8f)), size.X * 0.05f, Vg.Col(236, 120, 134));
        var k = Math.Min(size.X / 48, size.Y / 54);
        var bob = c.Found ? MathF.Sin((t * 3) + c.Face.Length) * 1.4f : 0;
        var m = v.At(new Vector2(0, bob), 0, k);
        switch (c.Face)
        {
            case "@lens":
                GameArt.Lens(m.At(new Vector2(-2, -2), 0, 1.3f));
                break;
            case "@clock":
                GameArt.Clock(m.At(new Vector2(0, 2), 0, 1.4f), t);
                break;
            case "@tomberi":
                ScenePainter.TonberryFigure(m.At(new Vector2(0, 19), 0, 0.62f), t, 1, false);
                break;
            default:
                ItemPainter.Food(m.At(Vector2.Zero, 0, 1.12f), c.Face, t);
                break;
        }
    }

    private static void Cross(Vg v, float r)
    {
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Line(-r, -r * s, r, r * s, MogPainter.Line, 6);
            v.Line(-r * 0.92f, -r * s * 0.92f, r * 0.92f, r * s * 0.92f, Vg.Col(236, 96, 96), 3.4f);
        }
    }

    /// <summary>Salón de té: papel de flores, ventana con jardín, estante con teteras y guirnalda.</summary>
    private void Room(Vg v, float t)
    {
        var sp = GameArt.Spare;
        var w = W;
        GameArt.Grad(v, -sp, -sp, w + sp, 200, Vg.Col(250, 218, 212), Vg.Col(255, 238, 222));
        for (var i = 0; i < (w / 26) + 1; i++)
        {
            v.Rect((i * 26) - 6, -sp, (i * 26) + 4, 170, Vg.Col(255, 246, 236, 110));
            for (var j = 0; j < 5; j++)
                MogPainter.Blossom(v, (i * 26) + 12, 22 + (j * 34) + (i % 2 * 17), 2.6f, Vg.Col(244, 160, 176, 190), Vg.Col(255, 230, 150), Vg.Col(214, 128, 146, 150));
        }

        // Ventanas a los lados con el cielo y las colinas.
        foreach (var s in stackalloc[] { -1, 1 })
        {
            var x = (w / 2) + (s * ((w / 2) - 40));
            v.Rect(x - 30, 48, x + 30, 122, Vg.Col(178, 224, 246));
            v.Ellipse(x - 8, 124, 30, 18, Vg.Col(150, 200, 126));
            v.Ellipse(x + 18, 126, 22, 14, Vg.Col(120, 180, 112));
            v.Rect(x - 30, 122, x + 30, 134, Vg.Col(255, 238, 222));
            GameArt.Cloud(v, x - 6 + (MathF.Sin(t * 0.2f) * 9), 72, 0.4f, Vg.Col(255, 255, 255), Vg.Col(214, 232, 244), 0);
            Craft.Wood(v, x - 34, 44, x + 34, 50, Vg.Col(206, 142, 100), 1.6f, false, 1.4f);
            Craft.Wood(v, x - 36, 120, x + 36, 127, Vg.Col(206, 142, 100), 1.6f, false, 1.4f);
            v.Line(x - 31, 50, x - 31, 120, Vg.Col(150, 92, 70), 3.4f);
            v.Line(x + 31, 50, x + 31, 120, Vg.Col(150, 92, 70), 3.4f);
            v.Line(x, 50, x, 120, Vg.Col(186, 124, 90), 2.4f);
            v.Line(x - 30, 84, x + 30, 84, Vg.Col(186, 124, 90), 2.4f);
            foreach (var c in stackalloc[] { -1, 1 })
            {
                var sway = MathF.Sin((t * 1.1f) + c) * 1.4f;
                v.Fan(new Vector2(x + (c * 28), 70), new Vector2[] { new(x + (c * 36), 47), new(x + (c * 10), 47), new(x + (c * 18), 66), new(x + (c * 29), 84), new(x + (c * 26) + sway, 106), new(x + (c * 37) + sway, 106) }, Vg.Col(240, 134, 150), Vg.Col(150, 70, 90), 1.4f);
                v.Line(x + (c * 23), 80, x + (c * 37), 82, Craft.Gold, 2.4f);
            }
        }

        GameArt.Garland(v, new Vector2(-sp, 40), new Vector2(w / 2, 36), 16, t, false);
        GameArt.Garland(v, new Vector2(w / 2, 36), new Vector2(w + sp, 40), 16, t, false);
        v.Rect(-sp, 168, w + sp, 172, Vg.Col(206, 142, 100));
        GameArt.Planks(v, w, 172, 344, 6, Vg.Col(214, 158, 112));
    }

    /// <summary>La mesa donde están las cartas, con mantel de encaje, tetera y dulces en las esquinas.</summary>
    private void TeaTable(Vg v, float t)
    {
        var half = Math.Min((W / 2) - 14, ((cols * (CardSize.X + 8)) / 2) + 16);
        var c = W / 2;
        v.Ellipse(c, 316, half + 14, 12, Vg.Col(70, 36, 34, 70));
        Craft.Round(v, c - half - 7, 37, c + half + 7, 312, 18, Vg.Col(150, 92, 66), Vg.Col(84, 46, 44), 2.2f);
        Craft.Round(v, c - half, 41, c + half, 300, 14, Vg.Col(206, 234, 222), Vg.Col(110, 160, 150), 1.4f);
        for (var x = c - half + 10; x < c + half - 4; x += 12)
        {
            v.Circle(x, 300, 5, Vg.Col(255, 253, 246), Vg.Col(150, 190, 180), 1);
            v.Circle(x, 41.5f, 3.4f, Vg.Col(255, 253, 246));
        }

        for (var y = 58f; y < 292; y += 26)
        {
            for (var (x, i) = (c - half + 16, 0); x < c + half - 10; x += 26, i++)
                v.Circle(x + ((int)(y / 26) % 2 * 13), y, 1.6f, Vg.Col(255, 255, 255, 150));
        }
    }
}
