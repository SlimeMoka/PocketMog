using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los diez tesoros del Club del Gran Árbol, su ardilla y las constelaciones del atlas.</summary>
internal static class ClubPainter
{
    private static readonly uint L = Craft.L;

    /// <summary>Un tesoro en una caja de 44 × 44, con el centro en el origen y los pies en y = 21.</summary>
    public static void Treasure(Vg v, string id, float t)
    {
        Craft.Shadow(v, 0, 21, 16, 3);
        switch (id)
        {
            case "jar":
            {
                // El bote de conchas.
                var glass = Vg.Col(176, 222, 236, 120);
                v.Fan(new Vector2(0, 6), Craft.Soft(new(-13, 20), new(-14.6f, 2), new(-9, -9), new(9, -9), new(14.6f, 2), new(13, 20)), Vg.Col(226, 246, 252, 150), L, 1.7f);
                ReadOnlySpan<(float X, float Y, float R, uint Col)> bits =
                [
                    (-8, 15, 5, Vg.Col(255, 178, 176)), (1, 16, 5, Vg.Col(255, 226, 170)), (9, 15, 4.6f, Vg.Col(180, 214, 244)), (-5, 8, 4.8f, Vg.Col(214, 190, 246)),
                    (4, 8.6f, 5, Vg.Col(255, 190, 150)), (10, 6.4f, 3.8f, Vg.Col(255, 178, 176)), (-1, 2, 4.4f, Vg.Col(255, 240, 214)),
                ];
                foreach (var (x, y, r, col) in bits)
                    Shell(v.At(new Vector2(x, y), x * 0.12f), r, col);
                v.Fan(new Vector2(0, 6), Craft.Soft(new(-13, 20), new(-14.6f, 2), new(-9, -9), new(9, -9), new(14.6f, 2), new(13, 20)), Vg.WithAlpha(glass, 0.4f), L, 1.7f);
                v.Curve(-11, 14, -12, 3, -8, -5, Vg.Col(255, 255, 255, 220), 2);
                Craft.Round(v, -9.6f, -15, 9.6f, -8, 2.4f, Craft.Oak, L, 1.6f);
                v.Ellipse(0, -15, 9.4f, 2.6f, Vg.Lighten(Craft.Oak, 0.24f), L, 1.3f);
                v.Curve(-10, -7.6f, 0, -4.6f, 10, -7.6f, Vg.Col(240, 92, 110), 2.4f);
                v.Tri(7, -6.6f, 15, -11, 14, -2, Vg.Col(240, 92, 110), L, 1);
                break;
            }

            case "flag":
            {
                // La bandera del castillo, clavada en su montoncito.
                v.Fan(new Vector2(0, 18), Craft.Soft(new(-16, 21), new(-9, 14), new(0, 11), new(9, 14), new(16, 21)), Vg.Col(240, 206, 142), Vg.Col(150, 108, 60), 1.5f);
                v.Line(-7, 15, -7, -19, L, 4);
                v.Line(-7, 15, -7, -19, Craft.Oak, 2.2f);
                var (a, b) = (MathF.Sin(t * 3.4f) * 1.4f, MathF.Sin((t * 3.4f) - 1.2f) * 2);
                v.Fan(new Vector2(4, -10), Craft.Soft(new(-7, -18), new(5, -19 + a), new(18, -14 + b), new(13, -9 + b), new(17, -3 + b), new(4, -2 + a), new(-7, -2)), Vg.Col(240, 92, 110), L, 1.6f);
                v.Curve(-5, -15, 4, -16 + a, 13, -13 + b, Vg.Col(255, 178, 176), 1.8f);
                Tower(v.At(new Vector2(3, -6 + a), 0, 0.5f));
                Craft.Knob(v, -7, -20, 2.8f, Craft.Gold);
                break;
            }

            case "board":
            {
                Craft.Wood(v, -12, 15, 12, 21, Craft.Walnut, 1.6f, false, 1.4f);
                ScenePainter.Board(v.At(new Vector2(0, 18), 0.06f + (MathF.Sin(t * 1.2f) * 0.02f), 0.53f), 72, Vg.Col(96, 190, 220), Vg.Col(255, 246, 214), 0);
                v.Star(12, -14, 3.6f * MathF.Max(0, MathF.Sin(t * 2.4f)), Craft.White, t);
                break;
            }

            case "fluff":
            {
                // Un diente de león eterno, bajo su campana.
                Craft.Wood(v, -15, 15, 15, 21, Craft.Walnut, 2.4f, false, 1.5f);
                v.Curve(0, 15, 1, 4, 0, -4, Vg.Col(98, 164, 84), 2);
                MogPainter.Leaf(v.At(new Vector2(0, 14), -0.9f), new Vector2(0, -9), 2.6f, Vg.Col(120, 184, 98), Vg.Col(60, 110, 62));
                MogPainter.Leaf(v.At(new Vector2(0, 14), 0.9f), new Vector2(0, -8), 2.4f, Vg.Col(120, 184, 98), Vg.Col(60, 110, 62));
                v.Soft(0, -5, 13, 13, Craft.White, 0.6f, 0.3f);
                for (var i = 0; i < 16; i++)
                {
                    var (s, k) = MathF.SinCos(i * MathF.Tau / 16);
                    v.Line(0, -5, k * 7.6f, -5 + (s * 7.6f), Craft.White, 0.8f);
                    v.Circle(k * 7.8f, -5 + (s * 7.8f), 1.3f, Craft.White, Vg.Col(160, 172, 206), 0.5f);
                }

                v.Circle(0, -5, 1.8f, Vg.Col(172, 148, 108), L, 0.8f);
                v.Fan(new Vector2(0, 0), Craft.Soft(new(-13, 15), new(-13, -6), new(-8, -17), new(0, -20), new(8, -17), new(13, -6), new(13, 15)), Vg.Col(206, 236, 250, 60), Vg.Col(96, 130, 160), 1.5f);
                v.Curve(-9.6f, 8, -10.4f, -7, -5, -15, Vg.Col(255, 255, 255, 220), 1.9f);
                Craft.Knob(v, 0, -21, 2.4f, Craft.Gold);
                for (var i = 0; i < 2; i++)
                {
                    var q = ((t * 0.2f) + (i * 0.5f)) % 1;
                    ScenePainter.Seedling(v.At(new Vector2((i == 0 ? -6 : 6) + (MathF.Sin(t + i) * 2), 11 - (q * 18)), 0.2f, 0.5f), MathF.Sin(q * MathF.PI));
                }

                break;
            }

            case "horn":
            {
                // La caracolita del eco, en su cojín.
                Craft.Pillow(v.At(new Vector2(0, 16)), 0, 0, 32, 11, Vg.Col(120, 134, 206), Craft.Gold);
                var c = Vg.Col(255, 226, 206);
                var h = v.At(new Vector2(-1, 1), -0.2f);
                h.Fan(new Vector2(0, 0), Craft.Soft(new(-19, 5), new(-12, -3), new(-2, -9), new(10, -11), new(12, 8), new(0, 9), new(-12, 7)), c, L, 1.6f);
                foreach (var (x, y) in new[] { (-9f, 4f), (-3f, 6.6f), (4f, 8f) })
                    h.Curve(x, -y - 1, x + 4, 0, x + 1, y, Vg.Darken(c, 0.26f), 1.3f);
                h.Ellipse(11.6f, -1.6f, 5.4f, 9.8f, Vg.Col(255, 158, 156), L, 1.6f);
                h.Ellipse(12.4f, -1.6f, 3, 6.6f, Vg.Col(170, 84, 96));
                h.Curve(-11, -1, -2, -6, 5, -8, Craft.White, 1.8f);
                var q1 = (t * 0.6f) % 1;
                h.Arc(15 + (q1 * 8), -2, 3 + (q1 * 5), 6 + (q1 * 8), -1, 1, Vg.Col(255, 214, 120, (int)(255 * (1 - q1))), 1.8f);
                break;
            }

            case "kite":
                Craft.Wood(v, -14, 16, 14, 21, Craft.Oak, 1.6f, false, 1.4f);
                v.Line(0, 17, 0, -4, L, 3.6f);
                v.Line(0, 17, 0, -4, Craft.Walnut, 2);
                ScenePainter.Kite(v.At(new Vector2(0, -7), 0.16f + (MathF.Sin(t * 1.4f) * 0.06f), 0.5f), 0, t);
                break;
            case "acorn":
            {
                // La bellota de oro de la copa.
                Craft.Wood(v, -11, 14, 11, 21, Craft.Walnut, 2, false, 1.4f);
                v.Soft(0, -1, 20, 20, Vg.Col(255, 226, 120), 0.4f, 0.1f);
                v.Fan(new Vector2(0, 2), Craft.Soft(new(-10, -4), new(-9, 7), new(0, 16), new(9, 7), new(10, -4)), Craft.Gold, L, 1.8f);
                v.Curve(-6, -1, -6.4f, 6, -2, 11, Vg.Col(255, 250, 220), 2.4f);
                v.Fan(new Vector2(0, -7), Craft.Soft(new(-12.4f, -4), new(-9, -12), new(0, -15), new(9, -12), new(12.4f, -4), new(0, -1)), Vg.Col(206, 142, 58), L, 1.8f);
                for (var j = 0; j < 2; j++)
                {
                    for (var i = -2; i <= 2; i++)
                        v.Arc((i * 4.4f) + (j * 2.2f) - 1, -9 + (j * 4), 2.4f, 2, 0.2f, 2.9f, Vg.Col(150, 94, 40), 1);
                }

                v.Curve(0, -14, 1, -18, 4, -20, L, 3);
                v.Star(9, -13, 4.4f * MathF.Max(0, MathF.Sin(t * 2)), Craft.White, t);
                break;
            }

            case "chart":
            {
                // El mapa del cielo, medio desenrollado.
                var blue = Vg.Col(66, 84, 146);
                v.Poly(new Vector2[] { new(-15, -14), new(15, -14), new(15, 15), new(-15, 15) }, blue, L, 1.6f);
                var f = SkyCatalog.All[0];
                Figure(v.At(new Vector2(0, 0), 0, 0.27f), f, 1, Vg.Col(255, 240, 170), t);
                for (var i = 0; i < 7; i++)
                    v.Circle(-12 + (ScenePainter.Rnd(i, 51) * 24), -11 + (ScenePainter.Rnd(i, 52) * 22), 0.7f, Vg.Col(200, 214, 255));
                foreach (var y in new[] { -16f, 17f })
                {
                    Craft.Round(v, -17, y - 3.4f, 17, y + 3.4f, 3, Vg.Col(250, 234, 200), L, 1.5f);
                    Craft.Knob(v, -19, y, 2.6f, Craft.Gold);
                    Craft.Knob(v, 19, y, 2.6f, Craft.Gold);
                }

                break;
            }

            case "globe":
            {
                // La esfera celeste, que gira.
                Craft.Wood(v, -10, 16, 10, 21, Craft.Walnut, 1.6f, false, 1.4f);
                v.Line(0, 17, 0, 12, L, 4);
                v.Arc(0, -3, 16.6f, 16.6f, -0.5f, MathF.PI + 0.5f, L, 4.2f);
                v.Arc(0, -3, 16.6f, 16.6f, -0.5f, MathF.PI + 0.5f, Craft.Gold, 2.4f);
                v.Circle(0, -3, 13.4f, Vg.Col(58, 72, 140), L, 1.7f);
                v.Ellipse(-3, -6, 9, 8, Vg.Col(92, 112, 190, 150));
                for (var i = 0; i < 14; i++)
                {
                    var a = (ScenePainter.Rnd(i, 61) * MathF.Tau) + (t * 0.5f);
                    var (s, k) = MathF.SinCos(a);
                    if (k < 0.1f)
                        continue;
                    var y = (ScenePainter.Rnd(i, 62) - 0.5f) * 21;
                    var r = MathF.Sqrt(MathF.Max(0, 156 - (y * y)));
                    v.Star(s * r, y - 3, 1.4f + (k * 1.2f), Vg.Col(255, 240, 170), a);
                }

                v.Ellipse(0, -3, 13.4f, 3.6f, 0, Vg.Col(255, 226, 140, 200), 1.3f);
                v.Curve(-9, -10, -5, -14, 1, -14.6f, Vg.Col(255, 255, 255, 200), 1.9f);
                Craft.Knob(v, 0, -20, 2.4f, Craft.Gold);
                break;
            }

            default:
            {
                // La copa del club, con sus cuatro gemas.
                var gold = Craft.Gold;
                Craft.Block(v, -10, 15, 10, 21, 1.6f, Craft.Walnut, 1.5f);
                v.Fan(new Vector2(0, 12), Craft.Soft(new(-6, 15), new(-2.4f, 9), new(-2, 4), new(2, 4), new(2.4f, 9), new(6, 15)), gold, L, 1.6f);
                foreach (var s in new[] { -1, 1 })
                    v.Arc(s * 12, -8, 5.6f, 6.6f, s < 0 ? 1.2f : -2, s < 0 ? 5.1f : 1.9f, L, 4);
                foreach (var s in new[] { -1, 1 })
                    v.Arc(s * 12, -8, 5.6f, 6.6f, s < 0 ? 1.2f : -2, s < 0 ? 5.1f : 1.9f, gold, 2.2f);
                v.Fan(new Vector2(0, -6), Craft.Soft(new(-13, -17), new(-11.6f, -5), new(-5, 4), new(0, 5.6f), new(5, 4), new(11.6f, -5), new(13, -17)), gold, L, 1.8f);
                v.Ellipse(0, -17, 13, 3, Vg.Lighten(gold, 0.4f), L, 1.6f);
                v.Curve(-9.4f, -13, -8.6f, -4, -3, 1, Vg.Col(255, 252, 226), 2.4f);
                v.Star(0, -8, 5.4f, Vg.Col(240, 92, 110), 0);
                ReadOnlySpan<uint> gems = [Vg.Col(96, 190, 220), Vg.Col(156, 126, 220), Vg.Col(120, 196, 110), Vg.Col(66, 84, 146)];
                for (var i = 0; i < 4; i++)
                    v.Circle(-6 + (i * 4), 18, 1.7f, gems[i], L, 0.8f);
                v.Star(11, -20, 4 * MathF.Max(0, MathF.Sin(t * 2.2f)), Craft.White, t);
                break;
            }
        }
    }

    /// <summary>El hueco de lo que falta: su peana vacía y un papelito con una interrogación.</summary>
    public static void Missing(Vg v, float t, float seed)
    {
        v.Ellipse(0, 19, 14, 3, Vg.Col(40, 24, 20, 70));
        var p = v.At(new Vector2(0, 4), (MathF.Sin(seed * 2.7f) * 0.08f) + (MathF.Sin((t * 0.8f) + seed) * 0.02f));
        p.Poly(new Vector2[] { new(-9, -12), new(9, -12), new(9, 9), new(5, 13), new(-9, 13) }, Vg.Col(246, 232, 202), Vg.Col(132, 98, 70), 1.4f);
        p.Tri(9, 9, 5, 13, 5, 9, Vg.Col(214, 192, 154), Vg.Col(132, 98, 70), 1);
        p.Arc(0, -4, 4, 4, -2.8f, 1.2f, Vg.Col(170, 128, 92), 2.4f);
        p.Line(1, -0.4f, 0, 3.4f, Vg.Col(170, 128, 92), 2.4f);
        p.Circle(0, 7.6f, 1.5f, Vg.Col(170, 128, 92));
        p.Circle(0, -12, 2, Vg.Col(232, 96, 104), L, 0.9f);
    }

    private static void Shell(Vg v, float r, uint col)
    {
        v.Fan(Vector2.Zero, Craft.Soft(new(-r * 0.3f, r * 0.8f), new(-r, -r * 0.1f), new(-r * 0.6f, -r * 0.8f), new(0, -r), new(r * 0.6f, -r * 0.8f), new(r, -r * 0.1f), new(r * 0.3f, r * 0.8f)), col, Vg.Darken(col, 0.44f), 1);
        for (var i = -1; i <= 1; i++)
            v.Line(0, r * 0.7f, i * r * 0.5f, -r * 0.6f, Vg.Darken(col, 0.2f), 0.8f);
    }

    private static void Tower(Vg v)
    {
        var c = Vg.Col(255, 236, 190);
        v.Poly(new Vector2[] { new(-7, 6), new(7, 6), new(6, -6), new(8, -6), new(8, -11), new(4, -11), new(4, -8), new(2, -8), new(2, -11), new(-2, -11), new(-2, -8), new(-4, -8), new(-4, -11), new(-8, -11), new(-8, -6), new(-6, -6) }, c);
        v.Ellipse(0, 3, 2.4f, 3.4f, Vg.Col(240, 92, 110));
    }

    /// <summary>Una constelación en su caja de 100 × 80, centrada. <paramref name="lit"/>: cuánto del dibujo se ve ya unido (0-1).</summary>
    public static void Figure(Vg v, SkyFigure f, float lit, uint col, float t)
    {
        var n = f.Stars.Length;
        var steps = f.Closed ? n : n - 1;
        for (var i = 0; i < steps; i++)
        {
            var k = Math.Clamp((lit * steps) - i, 0, 1);
            if (k <= 0)
                break;
            var (a, b) = (f.Stars[i] - new Vector2(50, 40), f.Stars[(i + 1) % n] - new Vector2(50, 40));
            var e = Vector2.Lerp(a, b, k);
            v.Line(a.X, a.Y, e.X, e.Y, Vg.WithAlpha(col, 0.3f), 5);
            v.Line(a.X, a.Y, e.X, e.Y, Vg.WithAlpha(col, 0.95f), 1.8f);
        }

        for (var i = 0; i < n; i++)
        {
            var p = f.Stars[i] - new Vector2(50, 40);
            var tw = 1 + (0.16f * MathF.Sin((t * 3) + (i * 1.9f)));
            v.Soft(p.X, p.Y, 9, 9, col, 0.5f, 0.05f);
            v.Star(p.X, p.Y, 5.2f * tw, Vg.Lighten(col, 0.5f), i);
        }
    }

    /// <summary>Avellana, la ardilla del club: bufanda de hojas, gorro de bellota y una cola enorme. Los pies en el origen; mide unas 88 unidades.</summary>
    public static void Squirrel(Vg v, float t, bool talk = false)
    {
        var fur = Vg.Col(206, 122, 72);
        var pale = Vg.Col(255, 234, 204);
        var line = ScenePainter.Ink(fur);
        var br = MathF.Sin(t * 2) * 0.8f;
        var wag = MathF.Sin(t * 1.5f) * 0.05f;

        // La cola.
        var q = v.At(new Vector2(15, -6), wag);
        q.Fan(new Vector2(22, -36), Craft.Soft(new(-6, 2), new(10, 4), new(30, -6), new(41, -28), new(37, -56), new(20, -70), new(4, -64), new(2, -52), new(12, -52), new(18, -42), new(12, -26), new(0, -14)), fur, line, 2.2f);
        q.Fan(new Vector2(26, -36), Craft.Soft(new(14, -3), new(28, -14), new(33, -32), new(28, -52), new(16, -62), new(8, -59), new(18, -52), new(24, -42), new(20, -22)), Vg.Lighten(fur, 0.24f));
        foreach (var (x0, y0, x1, y1) in new[] { (30f, -10f, 36f, -16f), (37f, -30f, 40f, -40f), (30f, -60f, 22f, -67f) })
            q.Line(x0, y0, x1, y1, Vg.Darken(fur, 0.2f), 1.6f);
        q.Curve(24, -14, 33, -34, 22, -56, Vg.Col(255, 206, 156, 200), 3);

        // El cuerpo.
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 9.4f, -2.4f, 9, 4.4f, fur, line, 1.8f);
            v.Line((s * 9.4f) - 2, -3, (s * 9.4f) - 2.4f, 0.4f, line, 1.2f);
            v.Line((s * 9.4f) + 2, -3, (s * 9.4f) + 2.4f, 0.4f, line, 1.2f);
        }

        v.Fan(new Vector2(0, -18), Craft.Soft(new(-15, -3), new(-17, -14), new(-11, -31), new(0, -36), new(11, -31), new(17, -14), new(15, -3), new(0, -0.6f)), fur, line, 2.1f);
        v.Fan(new Vector2(0, -15), Craft.Soft(new(-9.6f, -4), new(-10.4f, -14), new(-6, -27), new(0, -30), new(6, -27), new(10.4f, -14), new(9.6f, -4), new(0, -2.4f)), pale);

        // La nuez que guarda entre las manos.
        ItemPainter.Food(v.At(new Vector2(0, -17 + br), 0, 0.82f), "kupo_nut", t);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 12, -27, s * 17, -19, s * 9, -15 + br, line, 8.4f);
            v.Curve(s * 12, -27, s * 17, -19, s * 9, -15 + br, fur, 5.2f);
            v.Circle(s * 8.4f, -15 + br, 3.4f, Vg.Lighten(fur, 0.14f), line, 1.4f);
        }

        // La cabeza.
        var h = v.At(new Vector2(0, -50 + (br * 0.6f)), MathF.Sin(t * 0.9f) * 0.04f);
        foreach (var s in new[] { -1, 1 })
        {
            h.Fan(new Vector2(s * 13, -14), Craft.Soft(new(s * 5, -12), new(s * 11, -28), new(s * 17, -31), new(s * 20, -20), new(s * 18, -6)), fur, line, 2);
            h.Fan(new Vector2(s * 14, -15), Craft.Soft(new(s * 9.6f, -13), new(s * 13.4f, -23), new(s * 16.4f, -24), new(s * 16.4f, -10)), Vg.Col(255, 186, 162));
        }

        h.Ellipse(0, 0, 21, 17.4f, fur, line, 2.1f);
        foreach (var s in new[] { -1, 1 })
            h.Ellipse(s * 9.6f, 6.6f, 9.4f, 8, pale);
        h.Ellipse(0, 7, 8, 7, pale);
        foreach (var s in new[] { -1, 1 })
        {
            var blink = (t % 4.1f) < 0.13f;
            if (blink)
            {
                h.Curve(s * 12.6f, -1, s * 9, 1.4f, s * 5.4f, -1, line, 2);
            }
            else
            {
                h.Ellipse(s * 9, -1.4f, 4.4f, 5.4f, Vg.Col(56, 34, 40));
                h.Circle((s * 9) - 1.4f, -3.6f, 1.7f, Craft.White);
                h.Circle((s * 9) + 1.6f, 0.8f, 0.8f, Vg.Col(255, 255, 255, 190));
            }

            h.Ellipse(s * 15, 5.4f, 3.4f, 2.1f, Vg.Col(255, 140, 130, 150));
            h.Line(s * 6.6f, -9.4f, s * 11.6f, -10.2f, Vg.Darken(fur, 0.34f), 1.9f);
            for (var i = 0; i < 2; i++)
                h.Line(s * 15, 7.6f + (i * 2.4f), s * 23.6f, 6 + (i * 4), Vg.Col(120, 74, 56, 190), 0.9f);
        }

        h.Fan(new Vector2(0, 3), Craft.Soft(new(-2.8f, 1.8f), new(2.8f, 1.8f), new(0, 5)), Vg.Col(110, 60, 58), line, 1);
        if (talk && MathF.Sin(t * 15) > 0)
        {
            h.Ellipse(0, 9, 3, 3.2f, Vg.Col(150, 60, 66), line, 1.2f);
        }
        else
        {
            h.Curve(0, 5, -1, 8.4f, -4.4f, 7.6f, line, 1.5f);
            h.Curve(0, 5, 1, 8.4f, 4.4f, 7.6f, line, 1.5f);
        }

        Craft.Round(h, -1.9f, 7.6f, 1.9f, 10.8f, 0.7f, Craft.White, line, 0.9f);

        // Gorro de bellota y bufanda de hojas.
        var cap = Vg.Col(142, 96, 60);
        h.Fan(new Vector2(0, -16), Craft.Soft(new(-15, -11), new(-11, -20), new(0, -25), new(11, -20), new(15, -11), new(0, -8.4f)), cap, line, 2);
        for (var j = 0; j < 2; j++)
        {
            for (var i = -2; i <= 2; i++)
                h.Arc((i * 5.4f) + (j * 2.7f) - 1.2f, -18 + (j * 5), 2.8f, 2.2f, 0.2f, 2.9f, Vg.Darken(cap, 0.3f), 1.2f);
        }

        h.Curve(-10, -17, -4, -22, 3, -22.4f, Vg.Col(206, 160, 116), 1.8f);
        h.Curve(0, -24, 1, -29, 5, -31, line, 3.4f);
        MogPainter.Leaf(h.At(new Vector2(4, -30), 1.1f), new Vector2(0, -10), 3, Vg.Col(140, 196, 98), Vg.Col(70, 120, 62));
        for (var i = 0; i < 6; i++)
        {
            var x = -12.5f + (i * 5);
            MogPainter.Leaf(v.At(new Vector2(x, -35.4f + (MathF.Abs(x) * -0.16f) + (br * 0.4f)), MathF.PI + (x * -0.05f)), new Vector2(0, -8.6f), 3.4f, i % 2 == 0 ? Vg.Col(120, 184, 98) : Vg.Col(232, 176, 88), i % 2 == 0 ? Vg.Col(60, 110, 62) : Vg.Col(150, 96, 44));
        }
    }
}
