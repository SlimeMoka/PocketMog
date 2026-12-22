using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Los tesoros de las aventuras, cada uno con su dibujo. Caben en un cuadro de -16 a 16, centrado en (0,0).</summary>
public static class TreasurePainter
{
    private static readonly uint L = Craft.L;
    private static readonly uint W = Craft.White;
    private static readonly uint Gold = Vg.Col(250, 200, 78);
    private static readonly uint Leaf = Vg.Col(116, 190, 92);
    private static readonly uint Stone = Vg.Col(172, 174, 184);

    // ---------------- Piezas ----------------

    private static void Soft(Vg v, float x, float y, uint col, params Vector2[] pts)
        => MogPainter.Solid(v, new Vector2(x, y), Craft.Soft(pts), col, Vg.Darken(col, 0.2f), L, 1.5f, 0.88f);

    private static void Hard(Vg v, float x, float y, uint col, params Vector2[] pts)
        => MogPainter.Solid(v, new Vector2(x, y), pts, col, Vg.Darken(col, 0.22f), L, 1.5f, 0.88f);

    private static void Shine(Vg v, float x, float y, float r, float t, float seed = 0)
        => v.Star(x, y, r * (0.65f + (0.35f * MathF.Sin((t * 2.4f) + seed))), W, 0.3f);

    /// <summary>Halo suave que late, para lo que brilla.</summary>
    private static void Glow(Vg v, float r, uint col, float t)
    {
        r += MathF.Sin(t * 2) * 0.5f;
        v.Circle(0, 0, r, Vg.WithAlpha(col, 0.13f));
        v.Circle(0, 0, r * 0.86f, Vg.WithAlpha(col, 0.17f));
        v.Circle(0, 0, r * 0.7f, Vg.WithAlpha(col, 0.22f));
    }

    /// <summary>Punta de cristal con sus caras; el origen es la base.</summary>
    private static void Shard(Vg v, float x, float y, float w, float h, uint col, float turn = 0)
    {
        var c = v.At(new Vector2(x, y), turn);
        c.Poly(new Vector2[] { new(-w, 0), new(-w, -h * 0.66f), new(0, -h), new(w, -h * 0.66f), new(w, 0), new(0, h * 0.08f) }, col, L, 1.5f);
        c.Poly(new Vector2[] { new(-w + 0.7f, -0.4f), new(-w + 0.7f, -h * 0.64f), new(-w * 0.25f, -h * 0.56f), new(-w * 0.25f, 0.2f) }, Vg.Lighten(col, 0.42f));
        c.Poly(new Vector2[] { new(w - 0.7f, -0.4f), new(w - 0.7f, -h * 0.64f), new(w * 0.35f, -h * 0.56f), new(w * 0.35f, 0.2f) }, Vg.Darken(col, 0.2f));
        c.Tri(-w * 0.8f, -h * 0.68f, 0, -h + 1.4f, -w * 0.25f, -h * 0.58f, Vg.Lighten(col, 0.7f));
        c.Line(-w * 0.55f, -h * 0.14f, -w * 0.55f, -h * 0.44f, Vg.Col(255, 255, 255, 220), 1);
    }

    private static void Orb(Vg v, float x, float y, float r, uint col)
    {
        v.Circle(x, y, r, Vg.Darken(col, 0.24f), L, 1.5f);
        v.Circle(x - (r * 0.08f), y - (r * 0.1f), r * 0.84f, col);
        v.Circle(x - (r * 0.2f), y - (r * 0.24f), r * 0.55f, Vg.Lighten(col, 0.24f));
        v.Arc(x, y, r * 0.78f, r * 0.78f, 0.5f, 1.9f, Vg.Lighten(col, 0.4f), 1.2f);
        v.Ellipse(x - (r * 0.36f), y - (r * 0.42f), r * 0.24f, r * 0.16f, W);
    }

    /// <summary>Gema tallada vista de frente.</summary>
    private static void Gem(Vg v, float x, float y, float r, uint col)
    {
        v.Poly(new Vector2[] { new(x - r, y - (r * 0.2f)), new(x - (r * 0.56f), y - (r * 0.8f)), new(x + (r * 0.56f), y - (r * 0.8f)), new(x + r, y - (r * 0.2f)), new(x, y + r) }, col, L, 1.4f);
        v.Tri(x - (r * 0.9f), y - (r * 0.2f), x - (r * 0.4f), y - (r * 0.2f), x, y + (r * 0.9f), Vg.Lighten(col, 0.3f));
        v.Tri(x + (r * 0.9f), y - (r * 0.2f), x + (r * 0.4f), y - (r * 0.2f), x, y + (r * 0.9f), Vg.Darken(col, 0.2f));
        v.Poly(new Vector2[] { new(x - (r * 0.4f), y - (r * 0.22f)), new(x - (r * 0.3f), y - (r * 0.7f)), new(x + (r * 0.3f), y - (r * 0.7f)), new(x + (r * 0.4f), y - (r * 0.22f)) }, Vg.Lighten(col, 0.55f));
        v.Line(x - r, y - (r * 0.2f), x + r, y - (r * 0.2f), Vg.WithAlpha(L, 0.5f), 0.8f);
    }

    private static void Coin(Vg v, float x, float y, float r, uint col)
    {
        v.Circle(x + 1, y + 1.4f, r, Vg.Darken(col, 0.36f), L, 1.4f);
        v.Circle(x, y, r, col, L, 1.4f);
        v.Arc(x, y, r * 0.78f, r * 0.78f, 0, MathF.Tau, Vg.Darken(col, 0.24f), 1.1f);
        v.Arc(x, y, r * 0.9f, r * 0.9f, 3.4f, 4.7f, Vg.Lighten(col, 0.6f), 1.2f);
    }

    /// <summary>Corona de cinco puntas; cada punta lleva una bolita.</summary>
    private static void Crown(Vg v, uint metal, uint tips, uint gem)
    {
        v.Ellipse(0, 7, 11.6f, 3.4f, Vg.Darken(metal, 0.4f), L, 1.3f);
        var p = new Vector2[] { new(-12, 8), new(-13.6f, -5), new(-7.4f, 0.6f), new(-6.6f, -9), new(-2.6f, -1.6f), new(0, -12), new(2.6f, -1.6f), new(6.6f, -9), new(7.4f, 0.6f), new(13.6f, -5), new(12, 8), new(0, 11.4f) };
        v.Fan(new Vector2(0, 5), p, Vg.Darken(metal, 0.16f), L, 1.5f);
        v.Fan(new Vector2(-0.6f, 4), new Vector2[] { new(-11, 6), new(-12.2f, -2.6f), new(-7.2f, 2), new(-6.4f, -6), new(-2.6f, 0), new(-0.4f, -8.6f), new(2, 0), new(5.8f, -6), new(6.8f, 2), new(11.4f, -2.6f), new(10.4f, 6), new(0, 9) }, metal);
        v.Curve(-11.6f, 4.6f, 0, 8, 11.6f, 4.6f, Vg.Darken(metal, 0.3f), 1.2f);
        foreach (var (x, y) in stackalloc[] { (-13.6f, -6f), (-6.6f, -10f), (0f, -13f), (6.6f, -10f), (13.6f, -6f) })
            Orb(v, x, y, 2.1f, tips);
        Gem(v, 0, 3.4f, 3.2f, gem);
        v.Circle(-7, 5, 1.3f, tips, L, 0.7f);
        v.Circle(7, 5, 1.3f, tips, L, 0.7f);
    }

    /// <summary>Frasco panzudo con corcho.</summary>
    private static void Flask(Vg v, uint liquid, float t)
    {
        Craft.Round(v, -3.4f, -15, 3.4f, -9.4f, 1.2f, Vg.Col(206, 150, 98), L, 1.3f);
        v.Line(-1.6f, -13.6f, -1.6f, -10.6f, Vg.Col(240, 196, 146), 1);
        v.Poly(Craft.Soft(new(-3.6f, -9), new(3.6f, -9), new(4.4f, -4), new(11, 3), new(9.4f, 12), new(0, 14.4f), new(-9.4f, 12), new(-11, 3), new(-4.4f, -4)), Vg.Col(222, 242, 250), L, 1.5f);
        var w = MathF.Sin(t * 2) * 0.7f;
        v.Poly(Craft.Soft(new(-9.6f, 2 + w), new(0, 3), new(9.6f, 2 - w), new(8.2f, 11), new(0, 13), new(-8.2f, 11)), liquid);
        v.Ellipse(-3, 6, 2.4f, 1.6f, Vg.Lighten(liquid, 0.4f));
        v.Circle(3.4f, 7 - ((t * 3) % 4), 1.1f, Vg.Lighten(liquid, 0.6f));
        v.Curve(-8, 1, -8.6f, 6, -6, 9.6f, Vg.Col(255, 255, 255, 220), 1.6f);
        Craft.Round(v, -4.6f, -9.8f, 4.6f, -7.6f, 1, Vg.Col(236, 246, 252), L, 1.1f);
    }

    /// <summary>Pergamino enrollado por arriba y por abajo.</summary>
    private static void Scroll(Vg v, uint paper)
    {
        Hard(v, 0, 0, paper, new(-10.6f, -10), new(10.6f, -10), new(10, 0), new(10.6f, 10), new(-10.6f, 10), new(-10, 0));
        foreach (var y in stackalloc[] { -11f, 11f })
        {
            Craft.Round(v, -13, y - 2.8f, 13, y + 2.8f, 2.6f, Vg.Darken(paper, 0.1f), L, 1.4f);
            v.Line(-10, y - 1.2f, 9, y - 1.2f, Vg.Lighten(paper, 0.5f), 1.1f);
            v.Circle(12, y, 1.5f, Vg.Darken(paper, 0.34f), L, 0.7f);
        }
    }

    private static void Flower(Vg v, float x, float y, float r, uint petal, uint heart, int n = 6)
    {
        for (var i = 0; i < n; i++)
        {
            var (sin, cos) = MathF.SinCos((i * MathF.Tau / n) - (MathF.PI / 2));
            MogPainter.Feather(v, new Vector2(x, y), new Vector2(x + (cos * r), y + (sin * r)), r * 0.32f, i % 2 == 0 ? petal : Vg.Lighten(petal, 0.18f), L, 1.1f, Vg.Darken(petal, 0.18f));
        }

        v.Circle(x, y, r * 0.26f, heart, L, 1);
        v.Circle(x - (r * 0.07f), y - (r * 0.08f), r * 0.1f, W);
    }

    private static void Plume(Vg v, uint col, uint tip, int bars, float t)
    {
        var p = v.At(new Vector2(-9, 13), 0.62f + (MathF.Sin(t * 1.6f) * 0.03f));
        MogPainter.Feather(p, new Vector2(0, -4), new Vector2(0, -31), 6.6f, col, L, 1.5f, Vg.Darken(col, 0.3f));
        for (var i = 0; i < bars; i++)
        {
            var y = -11 - (i * 5.4f);
            p.Curve(-4.4f + (i * 0.6f), y - 1, -1, y + 1.6f, 0, y + 1.6f, tip, 1.6f);
            p.Curve(4.4f - (i * 0.6f), y - 1, 1, y + 1.6f, 0, y + 1.6f, tip, 1.6f);
        }

        p.Line(-5.2f, -13, -2, -11, L, 1);
        p.Line(4.8f, -18, 2, -16, L, 1);
        p.Line(0, 2, 0, -28, Vg.Col(255, 250, 240), 1.3f);
    }

    private static void Berries(Vg v, uint col, uint leaf)
    {
        v.Curve(0, -6, 1, -11, 5, -14, L, 3);
        v.Curve(0, -6, 1, -11, 5, -14, Vg.Darken(leaf, 0.2f), 1.4f);
        MogPainter.Feather(v, new Vector2(1, -9), new Vector2(-10, -13), 3.2f, leaf, L, 1.1f, Vg.Darken(leaf, 0.3f));
        Orb(v, -6, 1, 6.4f, Vg.Darken(col, 0.08f));
        Orb(v, 6.4f, 0, 6.2f, col);
        Orb(v, 0.4f, 8, 6.6f, col);
        foreach (var (x, y) in stackalloc[] { (-6f, 1f), (6.4f, 0f), (0.4f, 8f) })
            v.Star(x + 1.6f, y + 2, 1.6f, Vg.Darken(col, 0.4f));
    }

    // ---------------- Cada tesoro ----------------

    public static void Draw(Vg v, string id, float t)
    {
        switch (id)
        {
            case "tr_clover":
                v.Curve(0, 2, 2, 9, 6, 14, L, 3.4f);
                v.Curve(0, 2, 2, 9, 6, 14, Vg.Darken(Leaf, 0.1f), 1.8f);
                for (var i = 0; i < 4; i++)
                {
                    var p = v.At(new Vector2(0, 0), (i * MathF.PI / 2) + 0.12f);
                    p.Fan(new Vector2(0, -6), Craft.Soft(new(0, -0.4f), new(5.6f, -4.6f), new(6.4f, -10), new(2.8f, -12.4f), new(0, -10), new(-2.8f, -12.4f), new(-6.4f, -10), new(-5.6f, -4.6f)), i % 2 == 0 ? Leaf : Vg.Lighten(Leaf, 0.12f), L, 1.4f);
                    p.Curve(-3.6f, -7.6f, 0, -4.6f, 3.6f, -7.6f, Vg.Lighten(Leaf, 0.5f), 1.3f);
                    p.Line(0, -1, 0, -8.6f, Vg.Darken(Leaf, 0.24f), 0.8f);
                }

                Shine(v, 9, -11, 3, t);
                break;
            case "tr_honey":
                Craft.Round(v, -10, -8, 10, 13, 5, Vg.Col(226, 142, 34), L, 1.5f);
                Craft.Round(v, -8.8f, -7, 7.6f, 11.4f, 4, Vg.Col(252, 188, 62));
                v.Ellipse(-4.6f, 0, 1.6f, 5, Vg.Col(255, 240, 180, 220));
                Craft.Round(v, -9.6f, -13.6f, 9.6f, -7, 2, Vg.Col(255, 248, 232), L, 1.4f);
                for (var i = -2; i <= 2; i++)
                    v.Line(i * 3.6f, -12.8f, i * 3.6f, -7.8f, Vg.Col(232, 96, 96), 1.6f);
                v.Poly(Craft.Soft(new(4, -7), new(9, -7), new(8.6f, -1), new(6.4f, 1.6f), new(4.6f, -1)), Vg.Col(255, 206, 90), L, 1);
                v.Poly(new Vector2[] { new(-4, 2), new(4, 2), new(6, 6), new(4, 10), new(-4, 10), new(-6, 6) }, Vg.Col(255, 246, 214), L, 1);
                GardenPainter.HoneyBee(v.At(new Vector2(0, 6.4f), 0, 0.72f), 1, t);
                break;
            case "tr_sunstone":
                Glow(v, 16, Vg.Col(255, 210, 90), t);
                for (var i = 0; i < 8; i++)
                {
                    var p = v.At(Vector2.Zero, i * MathF.Tau / 8);
                    p.Tri(-3, -8.6f, 3, -8.6f, 0, -14.6f, i % 2 == 0 ? Gold : Vg.Col(255, 166, 66), L, 1.1f);
                }

                Orb(v, 0, 0, 9.4f, Vg.Col(255, 178, 58));
                v.Star(0, 0.6f, 4.4f, Vg.Col(255, 246, 196), t * 0.3f);
                break;
            case "tr_acorn":
                Soft(v, 0, 4, Vg.Col(210, 142, 78), new(-8.6f, -3), new(0, -4.4f), new(8.6f, -3), new(7.4f, 6), new(0, 14.4f), new(-7.4f, 6));
                v.Curve(-5, 0, -6, 5, -2, 9.6f, Vg.Col(248, 206, 146), 1.8f);
                Soft(v, 0, -6, Vg.Col(140, 92, 56), new(-10.4f, -3), new(-8, -9), new(0, -11.6f), new(8, -9), new(10.4f, -3), new(0, -1.4f));
                for (var i = -2; i <= 2; i++)
                    v.Arc(i * 3.6f, -5.6f, 2, 2.2f, 0.2f, MathF.PI - 0.2f, Vg.Col(192, 140, 92), 1);
                v.Curve(0, -11, 0, -13, 3, -15, L, 3);

                // Una carita de moogle tallada.
                v.Arc(-2.8f, 3.4f, 1.3f, 1.2f, MathF.PI, MathF.Tau, L, 1.1f);
                v.Arc(2.8f, 3.4f, 1.3f, 1.2f, MathF.PI, MathF.Tau, L, 1.1f);
                v.Circle(0, 5.4f, 1.3f, Vg.Col(232, 86, 92), L, 0.7f);
                break;
            case "tr_amber":
                Soft(v, 0, 1, Vg.Col(240, 152, 46), new(-10, 4), new(-9, -6), new(-2, -13), new(6, -11), new(11, -2), new(8, 9), new(0, 13), new(-7, 11));
                v.Poly(Craft.Soft(new(-7, 1), new(-5, -6), new(0, -9.6f), new(5, -6), new(6, 2), new(0, 8)), Vg.Col(255, 196, 92, 200));
                GardenPainter.HoneyBee(v.At(new Vector2(0.6f, 1), 0.5f, 0.86f), 1, 0);
                v.Poly(new Vector2[] { new(-7, 1), new(-5, -6), new(0, -9.6f), new(5, -6), new(6, 2), new(0, 8) }, Vg.Col(255, 170, 60, 70));
                v.Curve(-7, -2, -5.4f, -7.6f, -0.6f, -10.4f, Vg.Col(255, 246, 214), 1.8f);
                break;
            case "tr_fairylamp":
            {
                var glow = Vg.Col(160, 255, 210);
                Glow(v, 16, glow, t);
                v.Arc(0, -11, 4, 4, MathF.PI, MathF.Tau, L, 2.6f);
                v.Arc(0, -11, 4, 4, MathF.PI, MathF.Tau, Gold, 1.2f);
                Craft.Round(v, -8, -7, 8, 10, 5, Vg.Col(214, 252, 236), L, 1.5f);
                v.Circle(0, 2, 5.4f + (MathF.Sin(t * 3) * 0.5f), Vg.WithAlpha(glow, 0.8f));
                v.Ellipse(-2.6f, 1, 2.6f, 1.6f, Vg.Col(255, 255, 255, 220));
                v.Ellipse(2.6f, 1, 2.6f, 1.6f, Vg.Col(255, 255, 255, 220));
                v.Circle(0, 2.4f, 1.9f, Vg.Col(255, 250, 170), L, 0.8f);
                Hard(v, 0, -8, Vg.Col(98, 160, 92), new(-9.4f, -5.6f), new(-4, -11.4f), new(4, -11.4f), new(9.4f, -5.6f));
                Craft.Round(v, -8.6f, 9, 8.6f, 13, 1.6f, Vg.Col(98, 160, 92), L, 1.4f);
                Shine(v, 10, -4, 3, t);
                break;
            }

            case "tr_shell":
            {
                var pink = Vg.Col(255, 172, 176);
                v.Fan(new Vector2(0, 2), Craft.Soft(new(-3, 12), new(-12, 3), new(-11.4f, -5), new(-6, -11), new(0, -12.6f), new(6, -11), new(11.4f, -5), new(12, 3), new(3, 12)), pink, L, 1.6f);
                for (var i = -3; i <= 3; i++)
                {
                    v.Curve(i * 0.7f, 11, i * 3, 2, i * 3.6f, -10 + (MathF.Abs(i) * 1.8f), Vg.Darken(pink, 0.24f), 1.3f);
                    v.Curve((i * 0.7f) - 0.6f, 10, (i * 3) - 1.2f, 2, (i * 3.6f) - 1.4f, -9 + (MathF.Abs(i) * 1.8f), Vg.Col(255, 226, 222), 1);
                }

                Craft.Round(v, -5.4f, 10, 5.4f, 14, 2, Vg.Col(255, 206, 196), L, 1.4f);
                break;
            }

            case "tr_pearl":
                v.Fan(new Vector2(0, 8), Craft.Soft(new(-13, 4), new(-8, 11), new(0, 13.4f), new(8, 11), new(13, 4), new(0, 7)), Vg.Col(140, 126, 176), L, 1.5f);
                v.Fan(new Vector2(0, -4), Craft.Soft(new(-13, 3), new(-11, -7), new(0, -13), new(11, -7), new(13, 3), new(0, 5.4f)), Vg.Col(172, 156, 208), L, 1.5f);
                v.Fan(new Vector2(0, -2), Craft.Soft(new(-10.6f, 2), new(-8.6f, -5.6f), new(0, -10), new(8.6f, -5.6f), new(10.6f, 2), new(0, 4)), Vg.Col(246, 226, 244));
                Orb(v, 0, 3.4f, 6.2f, Vg.Col(120, 178, 240));
                Shine(v, 4, -0.6f, 2.6f, t);
                break;
            case "tr_bottle":
            {
                var b = v.At(Vector2.Zero, 0.62f);
                Craft.Round(b, -2.6f, -17, 2.6f, -11, 1, Vg.Col(206, 150, 98), L, 1.3f);
                b.Poly(Craft.Soft(new(-3, -12), new(3, -12), new(3.6f, -7), new(7.4f, -3), new(7.4f, 12), new(0, 13.6f), new(-7.4f, 12), new(-7.4f, -3), new(-3.6f, -7)), Vg.Col(168, 220, 216), L, 1.5f);
                Craft.Round(b, -4, -3, 4, 10, 1.6f, Vg.Col(255, 240, 206), L, 1.1f);
                b.Line(-4, 3.4f, 4, 3.4f, Vg.Col(226, 74, 82), 1.8f);
                b.Line(-5.8f, -1, -5.8f, 9, Vg.Col(255, 255, 255, 210), 1.4f);
                Shine(v, 9, 9, 2.8f, t);
                break;
            }

            case "tr_crystal":
                Shard(v, -6.4f, 11, 3.6f, 15, Vg.Col(120, 196, 240), -0.36f);
                Shard(v, 6.6f, 11, 3.4f, 13, Vg.Col(150, 170, 246), 0.4f);
                Shard(v, 0, 12, 4.6f, 25, Vg.Col(136, 214, 250));
                Soft(v, 0, 12, Stone, new(-12, 12), new(-8, 8.6f), new(0, 9.6f), new(8, 8.6f), new(12, 12), new(0, 14.6f));
                Shine(v, 6, -9, 3, t);
                break;
            case "tr_geode":
                Soft(v, 0, 1, Vg.Col(146, 130, 126), new(-13, 3), new(-10, -8), new(0, -13), new(10, -9), new(13, 1), new(9, 11), new(-2, 13), new(-10, 10));
                v.Poly(Craft.Soft(new(-9, 2), new(-6.4f, -6), new(1, -9), new(7.4f, -5.6f), new(9, 2), new(5, 8), new(-3, 9)), Vg.Col(240, 226, 246), L, 1.1f);
                v.Poly(Craft.Soft(new(-7, 2), new(-5, -4.4f), new(1, -7), new(6, -4), new(7, 2), new(4, 6.4f), new(-2, 7)), Vg.Col(120, 74, 168));
                foreach (var (x, y, a) in stackalloc[] { (-3.6f, 4f, -0.7f), (0f, 5f, 0f), (3.6f, 4f, 0.7f), (-4f, 0.6f, -1.2f), (4.4f, 0.4f, 1.2f) })
                    Shard(v.At(Vector2.Zero, 0, 1), x, y, 1.7f, 6.6f, Vg.Col(196, 140, 240), a);
                Shine(v, 1, -3, 2.6f, t);
                break;
            case "tr_glowstone":
                Glow(v, 16, Vg.Col(140, 240, 255), t);
                Soft(v, 0, 1, Vg.Col(108, 206, 226), new(-10, 4), new(-8, -6), new(0, -10), new(8, -7), new(10.6f, 2), new(6, 10), new(-5, 10));
                v.Poly(Craft.Soft(new(-6, 2), new(-4, -4), new(1, -6), new(6, -3), new(6, 3), new(0, 6)), Vg.Col(206, 252, 255));
                v.Line(-7, 5, -1, 1, Vg.Col(74, 150, 184), 1.1f);
                v.Line(-1, 1, 3, 8, Vg.Col(74, 150, 184), 1.1f);
                v.Line(-1, 1, 5, -6, Vg.Col(74, 150, 184), 1.1f);
                Shine(v, -4, -5, 3, t);
                break;
            case "tr_coin":
                Coin(v, 0, 0, 12.4f, Vg.Col(212, 164, 92));
                Hard(v, 0, 0, Vg.Col(176, 128, 66), new(-5.4f, 5), new(-5.4f, -2), new(0, -6.6f), new(5.4f, -2), new(5.4f, 5));
                v.Line(-2.4f, 4, -2.4f, -1, Vg.Col(240, 204, 140), 1.4f);
                v.Line(2.4f, 4, 2.4f, -1, Vg.Col(240, 204, 140), 1.4f);
                v.Ellipse(8, 7.4f, 2.6f, 1.8f, Vg.Col(120, 176, 140, 220));
                v.Ellipse(-8.6f, -6, 2, 1.4f, Vg.Col(120, 176, 140, 200));
                break;
            case "tr_idol":
                Craft.Block(v, -10, 9, 10, 14, 1.6f, Vg.Darken(Stone, 0.12f));
                Craft.Block(v, -8, -11, 8, 10, 4, Stone);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    Craft.Block(v, (s * 10) - 2.4f, -4, (s * 10) + 2.4f, 5, 1.6f, Vg.Darken(Stone, 0.06f));
                    v.Ellipse(s * 3.4f, -3.4f, 2.3f, 2.6f, Vg.Darken(Stone, 0.44f), L, 0.9f);
                    v.Circle(s * 3.4f, -3, 1, Vg.Col(120, 230, 220));
                }

                v.Line(-6.4f, -7.4f, 6.4f, -7.4f, Vg.Darken(Stone, 0.34f), 1.4f);
                Craft.Round(v, -4.6f, 3.4f, 4.6f, 6.6f, 1, Vg.Darken(Stone, 0.44f), L, 0.9f);
                foreach (var x in stackalloc[] { -2.2f, 0.2f, 2.6f })
                    v.Line(x, 3.6f, x, 6.4f, Vg.Lighten(Stone, 0.3f), 1);
                Orb(v, 0, -13, 2.6f, Vg.Darken(Stone, 0.06f));
                v.Ellipse(-6, 9.6f, 3.4f, 1.5f, Vg.Col(128, 184, 92));
                v.Ellipse(6.6f, -9.6f, 2.6f, 1.3f, Vg.Col(128, 184, 92));
                break;
            case "tr_crown":
                Crown(v, Gold, Vg.Col(255, 240, 200), Vg.Col(232, 70, 88));
                Shine(v, 9, -11, 3, t);
                break;
            case "tr_feather":
                Plume(v, Vg.Col(236, 246, 255), Vg.Col(150, 200, 240), 3, t);
                break;
            case "tr_icelily":
                v.Curve(0, 3, 0, 9, -2, 14, L, 3.4f);
                v.Curve(0, 3, 0, 9, -2, 14, Vg.Col(120, 196, 190), 1.7f);
                MogPainter.Feather(v, new Vector2(-1, 12), new Vector2(9.6f, 7), 2.6f, Vg.Col(140, 214, 200), L, 1.1f);
                Flower(v, 0, -3, 12, Vg.Col(174, 226, 250), Vg.Col(255, 244, 180));
                Shine(v, 7, -10, 3, t);
                Shine(v, -8, 2, 2.2f, t, 2);
                break;
            case "tr_skyshard":
                Glow(v, 16, Vg.Col(140, 180, 255), t);
                Shard(v, 0, 13, 6.4f, 27, Vg.Col(96, 142, 240), 0.2f);
                foreach (var (x, y, r) in stackalloc[] { (1f, -5f, 1.7f), (3.4f, 2f, 1.3f), (-0.8f, 6f, 1.5f) })
                    v.Star(x, y, r + 0.6f, Vg.Col(255, 250, 200), t);
                break;
            case "tr_dandelion":
                v.Curve(0, 0, 1, 8, -2, 15, L, 3);
                v.Curve(0, 0, 1, 8, -2, 15, Leaf, 1.5f);
                for (var i = 0; i < 16; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.Tau / 16);
                    var r = i % 2 == 0 ? 11.4f : 8;
                    v.Line(0, -4, cos * r, -4 + (sin * r), Vg.Col(226, 214, 240), 0.9f);
                    v.Circle(cos * r, -4 + (sin * r), 1.9f, i % 2 == 0 ? Vg.Col(255, 255, 255) : Vg.Col(230, 214, 255), Vg.Col(150, 130, 180), 0.7f);
                }

                v.Circle(0, -4, 3, Vg.Col(244, 206, 110), L, 1.1f);
                break;
            case "tr_kite":
            {
                var k = v.At(new Vector2(1, -2), 0.5f);
                k.Poly(new Vector2[] { new(0, -13), new(9, -2), new(0, 11), new(-9, -2) }, Vg.Col(236, 96, 96), L, 1.5f);
                k.Tri(0, -12, 0, -2, 8.2f, -2, Vg.Col(255, 206, 96));
                k.Tri(0, 10, 0, -2, -8.2f, -2, Vg.Col(120, 186, 240));
                k.Line(0, -13, 0, 11, L, 1.2f);
                k.Line(-9, -2, 9, -2, L, 1.2f);
                v.Curve(-4.4f, 7.6f, -2, 14, -12, 12.6f, L, 1.2f);
                MogPainter.Ribbon(v, -6, 12.6f, 0.36f, Vg.Col(255, 206, 96), L, false);
                MogPainter.Ribbon(v, -12, 12.4f, 0.36f, Vg.Col(120, 186, 240), L, false);
                break;
            }

            case "tr_windchime":
                v.Line(0, -15.6f, 0, -11, L, 1.4f);
                Craft.Wood(v, -11, -12, 11, -8, Craft.Oak);
                for (var i = 0; i < 5; i++)
                {
                    var x = -8 + (i * 4);
                    var len = 9 + (i % 2 == 0 ? 5 : 1) + (i == 2 ? 3 : 0);
                    var p = v.At(new Vector2(x, -8), MathF.Sin((t * 2) + i) * 0.06f);
                    p.Line(0, 0, 0, 3, L, 0.9f);
                    Craft.Round(p, -1.5f, 2.4f, 1.5f, 2.4f + len, 1.4f, i % 2 == 0 ? Vg.Col(176, 226, 240) : Gold, L, 1.1f);
                    p.Line(-0.5f, 4, -0.5f, len, W, 0.8f);
                }

                break;
            case "tr_nectar":
                Flask(v, Vg.Col(186, 142, 236), t);
                foreach (var (x, y) in stackalloc[] { (7f, -8f), (9f, -5f), (6.4f, -11f), (9f, -10f) })
                    v.Circle(x, y, 1.9f, Vg.Col(166, 116, 224), L, 0.8f);
                v.Curve(5, -4, 7, -7, 7.6f, -12, Leaf, 1.1f);
                break;
            case "tr_rainbowpetal":
                for (var i = 0; i < 6; i++)
                {
                    var k = 1 - (i * 0.15f);
                    v.Fan(new Vector2(0, 2 * k), Craft.Soft(new(0, 14 * k), new(-10 * k, 3 * k), new(-7 * k, -9 * k), new(0, -14 * k), new(8 * k, -8 * k), new(9.6f * k, 3 * k)), Vg.Hsv(i / 6f, 0.5f, 1), i == 0 ? L : 0, 1.5f);
                }

                v.Curve(-5.6f, 1, -5.4f, -6, -1, -10, Vg.Col(255, 255, 255, 230), 1.6f);
                Shine(v, 7, -9, 3, t);
                break;
            case "tr_fairycrown":
                v.Arc(0, 2, 11, 7.4f, 0, MathF.Tau, L, 4.4f);
                v.Arc(0, 2, 11, 7.4f, 0, MathF.Tau, Vg.Darken(Leaf, 0.06f), 2.4f);
                for (var i = 0; i < 9; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 9) + 0.2f);
                    MogPainter.Blossom(v, cos * 11, 2 + (sin * 7.4f), 4.4f, (i % 3) switch { 0 => Vg.Col(255, 178, 206), 1 => Vg.Col(255, 246, 226), _ => Vg.Col(190, 172, 250) }, Gold, L, i);
                }

                Shine(v, 0, -9, 3, t);
                Shine(v, 12, -7, 2.4f, t, 2);
                break;
            case "tr_owlfeather":
                Plume(v, Vg.Col(196, 156, 116), Vg.Col(110, 78, 58), 4, t);
                break;
            case "tr_oldmap":
                Scroll(v, Vg.Col(232, 204, 152));
                foreach (var (x, y) in stackalloc[] { (-6f, -4f), (-3f, -1f), (0f, 0f), (3f, -1.6f) })
                    v.Circle(x, y, 0.9f, Vg.Col(140, 90, 60));
                v.Tri(-8, 6, -3, 6, -5.4f, 1.6f, Vg.Col(150, 180, 110), L, 0.8f);
                v.Curve(1, 6, 4, 3, 8, 6, Vg.Col(110, 160, 200), 1.4f);
                v.Line(4.4f, -5, 7.4f, -2, Vg.Col(214, 64, 64), 1.7f);
                v.Line(7.4f, -5, 4.4f, -2, Vg.Col(214, 64, 64), 1.7f);
                break;
            case "tr_heartwood":
                Glow(v, 15.6f, Vg.Col(150, 240, 140), t);
                Soft(v, 0, 0, Vg.Col(176, 116, 72), new(0, 13), new(-11, 2), new(-11, -7), new(-5, -11), new(0, -6.6f), new(5, -11), new(11, -7), new(11, 2));
                v.Curve(-7.4f, -4, -6, 3, 0, 8.4f, Vg.Col(222, 166, 112), 1.4f);
                v.Curve(-3.6f, -6, -3, 1, 0, 5, Vg.Darken(Vg.Col(176, 116, 72), 0.3f), 1.1f);
                v.Curve(6.6f, -5, 5, 2, 1.6f, 6, Vg.Darken(Vg.Col(176, 116, 72), 0.3f), 1.1f);
                v.Heart(0, -0.4f, 4.4f + (MathF.Sin(t * 3) * 0.5f), Vg.Col(170, 250, 150));
                MogPainter.Feather(v, new Vector2(1, -7), new Vector2(8, -15), 2.6f, Leaf, L, 1.1f);
                MogPainter.Feather(v, new Vector2(-1, -7), new Vector2(-6, -15), 2.4f, Vg.Lighten(Leaf, 0.2f), L, 1.1f);
                break;
            case "tr_lilypad":
                v.Fan(new Vector2(0, 5), new Vector2[] { new(0, 5), new(13, -0.6f), new(13.4f, 6), new(9, 11), new(0, 13), new(-9, 11), new(-13.4f, 6), new(-11, 0), new(-4, -2.4f), new(3, -2.6f) }, Leaf, L, 1.5f);
                foreach (var (x, y) in stackalloc[] { (-10f, 4f), (-8f, 9f), (0f, 11f), (8f, 9f), (11f, 4f) })
                    v.Line(0, 5, x, y, Vg.Darken(Leaf, 0.2f), 1);
                Flower(v, -1, -3.6f, 9.4f, Vg.Col(255, 178, 208), Gold, 7);
                break;
            case "tr_swampberry":
                Berries(v, Vg.Col(126, 92, 200), Vg.Col(120, 168, 92));
                break;
            case "tr_froggem":
                Soft(v, 0, 4, Vg.Col(120, 200, 110), new(-12, 6), new(-10, -3), new(0, -5), new(10, -3), new(12, 6), new(6, 12), new(-6, 12));
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Circle(s * 6.4f, -6, 4.4f, Vg.Col(120, 200, 110), L, 1.5f);
                    v.Circle(s * 6.4f, -6.4f, 2.7f, W, L, 0.9f);
                    v.Circle(s * 6, -6.2f, 1.4f, L);
                    v.Ellipse(s * 9, 3, 2, 1.3f, Vg.Col(255, 160, 150));
                }

                v.Arc(0, 0, 5, 3, 0.3f, 2.84f, L, 1.3f);
                Gem(v, 0, 7.6f, 5, Vg.Col(70, 214, 160));
                Shine(v, 3.6f, 4, 2.4f, t);
                break;
            case "tr_sporecap":
                GardenPainter.Shroom(v, 0, 13, 12, 13, Vg.Col(196, 128, 86), 5, false);
                for (var i = 0; i < 5; i++)
                    v.Circle(-10 + (i * 5), 10 - (((t * 5) + (i * 7)) % 18), 1, Vg.Col(255, 236, 190, 200));
                break;
            case "tr_glowshroom":
                Glow(v, 16, Vg.Col(120, 220, 255), t);
                GardenPainter.Shroom(v, 6, 13, 8, 7, Vg.Col(130, 160, 250), 2, false);
                GardenPainter.Shroom(v, -3, 13, 14, 10, Vg.Col(96, 210, 240), 4, false);
                Shine(v, 8, -8, 3, t);
                break;
            case "tr_mushkingcrown":
                Crown(v, Vg.Col(236, 92, 92), Vg.Col(255, 246, 226), Vg.Col(150, 230, 120));
                foreach (var (x, y, r) in stackalloc[] { (-6.6f, -1f, 1.5f), (6f, -1f, 1.4f), (0f, -4.6f, 1.5f), (-10f, 2f, 1.2f), (10f, 2f, 1.2f) })
                    v.Circle(x, y, r, Vg.Col(255, 246, 232));
                break;
            case "tr_sandglass":
                v.Poly(Craft.Soft(new(-7.4f, -10), new(7.4f, -10), new(6.6f, -5), new(1.4f, 0), new(6.6f, 5), new(7.4f, 10), new(-7.4f, 10), new(-6.6f, 5), new(-1.4f, 0), new(-6.6f, -5)), Vg.Col(226, 244, 250), L, 1.4f);
                v.Poly(new Vector2[] { new(-5, -5.4f), new(5, -5.4f), new(1, -0.8f), new(-1, -0.8f) }, Vg.Col(246, 206, 120));
                v.Poly(new Vector2[] { new(-6.4f, 9.4f), new(-4, 5.6f), new(0, 3.6f), new(4, 5.6f), new(6.4f, 9.4f) }, Vg.Col(246, 206, 120));
                v.Line(0, -1, 0, 6, Vg.Col(246, 206, 120), 1);
                v.Line(-5, -8.6f, -4.6f, -5.4f, W, 1.3f);
                foreach (var y in stackalloc[] { -12.4f, 12.4f })
                    Craft.Wood(v, -10, y - 2.2f, 10, y + 2.2f, Vg.Col(190, 120, 72));
                foreach (var x in stackalloc[] { -8.8f, 8.8f })
                    v.Line(x, -10, x, 10, Vg.Col(146, 90, 54), 1.7f);
                break;
            case "tr_cactusfruit":
                Soft(v, 0, 2, Vg.Col(228, 84, 126), new(-8.6f, 4), new(-7, -6), new(0, -9.6f), new(7, -6), new(8.6f, 4), new(5, 12), new(-5, 12));
                foreach (var (x, y) in stackalloc[] { (-4f, -2f), (3f, -3.4f), (0f, 3f), (-5f, 6f), (5.4f, 4.6f), (1f, 9f) })
                {
                    v.Line(x - 1.6f, y - 1.6f, x + 1.6f, y + 1.6f, Vg.Col(255, 236, 200), 0.9f);
                    v.Line(x + 1.6f, y - 1.6f, x - 1.6f, y + 1.6f, Vg.Col(255, 236, 200), 0.9f);
                }

                GardenPainter.Gloss(v, -4.4f, -1, 1.6f, 3.4f);
                Flower(v, 0, -10, 5.6f, Vg.Col(255, 206, 96), Vg.Col(250, 150, 70), 5);
                break;
            case "tr_sunscarab":
            {
                var shell = Vg.Col(70, 170, 190);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    foreach (var (y, d) in stackalloc[] { (-3f, -3f), (2f, 1f), (7f, 5f) })
                    {
                        v.Line(s * 7, y, s * 13, y + d, L, 2.6f);
                        v.Line(s * 7, y, s * 13, y + d, Gold, 1.1f);
                    }
                }

                v.Ellipse(0, 4, 9, 10, Vg.Darken(shell, 0.2f), L, 1.5f);
                v.Ellipse(-0.8f, 3.2f, 7.6f, 8.6f, shell);
                v.Line(0, -3, 0, 13.6f, L, 1.3f);
                v.Curve(-6, 0, -6.4f, 5, -4, 9, Vg.Col(190, 244, 240), 1.6f);
                v.Curve(3, 0, 5.4f, 5, 3, 10, Vg.Darken(shell, 0.3f), 1);
                v.Ellipse(0, -4.4f, 6.4f, 3.6f, Gold, L, 1.4f);
                Orb(v, 0, -10.6f, 4.8f, Vg.Col(255, 166, 60));
                Shine(v, 4, -13, 2.8f, t);
                break;
            }

            case "tr_coral":
            {
                var c = Vg.Col(255, 124, 118);
                for (var pass = 0; pass < 2; pass++)
                {
                    var (col, w) = pass == 0 ? (L, 6.2f) : (c, 3.6f);
                    v.Curve(0, 13, -1, 4, 0, -11, col, w);
                    v.Curve(0, 6, -8, 3, -9, -6, col, w);
                    v.Curve(0, 3, 7, 1, 9.4f, -7, col, w);
                    v.Curve(-6, 2, -11, 2, -13, -1, col, w * 0.86f);
                    v.Curve(6, 1.6f, 11, 2, 13, 0, col, w * 0.86f);
                    v.Curve(0, -3, 3, -6, 4, -12, col, w * 0.8f);
                    foreach (var (x, y) in stackalloc[] { (0f, -11f), (-9f, -6f), (9.4f, -7f), (-13f, -1f), (13f, 0f), (4f, -12f) })
                        v.Circle(x, y, w * 0.52f, col);
                }

                v.Curve(-0.8f, 10, -1.6f, 3, -0.8f, -9, Vg.Col(255, 206, 194), 1.2f);
                Soft(v, 0, 13, Vg.Col(236, 214, 170), new(-9, 13), new(0, 10.6f), new(9, 13), new(0, 15.6f));
                break;
            }

            case "tr_seastar":
            {
                var c = Vg.Col(255, 160, 84);
                Span<Vector2> p = stackalloc Vector2[10];
                for (var i = 0; i < 10; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.PI / 5) - (MathF.PI / 2));
                    p[i] = new Vector2(cos, sin) * (i % 2 == 0 ? 14.4f : 6.4f);
                }

                MogPainter.Solid(v, Vector2.Zero, Craft.Soft(p.ToArray()), c, Vg.Darken(c, 0.2f), L, 1.6f, 0.86f);
                for (var i = 0; i < 5; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 5) - (MathF.PI / 2));
                    for (var k = 1; k < 4; k++)
                        v.Circle(cos * k * 3.2f, sin * k * 3.2f, 1.2f - (k * 0.15f), Vg.Col(255, 226, 176));
                }

                v.Circle(-1.8f, 0, 0.9f, L);
                v.Circle(1.8f, 0, 0.9f, L);
                v.Arc(0, 1, 1.4f, 1.2f, 0.2f, 2.9f, L, 0.9f);
                break;
            }

            case "tr_mermaidcomb":
            {
                var c = Vg.Col(120, 214, 206);
                for (var i = 0; i < 8; i++)
                    Craft.Round(v, -11.4f + (i * 3), 0, -9.6f + (i * 3), 13 - (MathF.Abs(i - 3.5f) * 0.8f), 0.8f, c, L, 1);
                Soft(v, 0, -3, c, new(-13, 1), new(-11, -6), new(-5, -7), new(0, -12), new(5, -7), new(11, -6), new(13, 1), new(0, 2.6f));
                foreach (var (x, r) in stackalloc[] { (-7.6f, 1.8f), (0f, 3f), (7.6f, 1.8f) })
                    Orb(v, x, -3 - (r * 0.4f), r, Vg.Col(255, 226, 238));
                Shine(v, 9, -9, 3, t);
                break;
            }

            case "tr_ore":
                Hard(v, 0, 1, Vg.Col(134, 128, 142), new(-13, 5), new(-9, -5), new(-2, -10), new(7, -8), new(13, 1), new(9, 11), new(-7, 12));
                v.Line(-9, -5, -2, 1, Vg.Col(96, 90, 106), 1.1f);
                v.Line(-2, 1, 9, 11, Vg.Col(96, 90, 106), 1.1f);
                v.Line(-2, 1, 7, -8, Vg.Col(96, 90, 106), 1.1f);
                foreach (var (x, y, r) in stackalloc[] { (-6f, 4f, 3.4f), (3f, -4f, 3f), (6f, 4f, 3.6f), (-1f, 8f, 2.4f) })
                    Gem(v, x, y, r, Vg.Col(110, 220, 210));
                Shine(v, 4, -8, 3, t);
                break;
            case "tr_minerlamp":
                Glow(v, 15, Vg.Col(255, 214, 110), t);
                v.Arc(0, -8, 5.4f, 6.4f, MathF.PI, MathF.Tau, L, 3);
                v.Arc(0, -8, 5.4f, 6.4f, MathF.PI, MathF.Tau, Stone, 1.4f);
                Craft.Round(v, -7, -6, 7, 8, 2, Vg.Col(255, 240, 190), L, 1.4f);
                Craft.Flame(v, 0, 7, 5.4f, 10, t);
                foreach (var x in stackalloc[] { -4.4f, 4.4f })
                    v.Line(x, -6, x, 8, Vg.Col(96, 90, 106), 1.2f);
                Craft.Block(v, -8.6f, -9, 8.6f, -5, 1.4f, Vg.Col(196, 96, 72));
                Craft.Block(v, -9.4f, 7.6f, 9.4f, 13.6f, 1.8f, Vg.Col(196, 96, 72));
                break;
            case "tr_goldnugget":
                Soft(v, 0, 1, Gold, new(-13, 5), new(-11, -4), new(-4, -7), new(0, -12), new(8, -9), new(9, -2), new(13.6f, 3), new(9, 11), new(-2, 13), new(-10, 11));
                v.Curve(-9, 1, -7, -4, -2, -5, Vg.Col(255, 246, 196), 2);
                v.Curve(-1, 2, 4, 4, 8.6f, 1, Vg.Darken(Gold, 0.24f), 1.4f);
                v.Curve(-6, 8, -2, 6, 1, 9, Vg.Darken(Gold, 0.24f), 1.4f);
                v.Ellipse(4, -6, 2.6f, 1.6f, Vg.Col(255, 246, 196));
                Shine(v, 9, -10, 3.6f, t);
                Shine(v, -10, -7, 2.6f, t, 2);
                break;
            case "tr_date":
                v.Curve(2, -15, 0, -8, -6, -2, L, 3);
                v.Curve(2, -15, 0, -8, 6, -2, L, 3);
                v.Curve(2, -15, 0, -8, -6, -2, Leaf, 1.4f);
                v.Curve(2, -15, 0, -8, 6, -2, Leaf, 1.4f);
                foreach (var (x, y, a) in stackalloc[] { (-7f, 4f, 0.24f), (7f, 4f, -0.24f), (0f, 6f, 0f) })
                {
                    var p = v.At(new Vector2(x, y), a);
                    Soft(p, 0, 0, Vg.Col(152, 84, 50), new(0, -8), new(4.8f, -4), new(5, 4), new(0, 8.4f), new(-5, 4), new(-4.8f, -4));
                    p.Curve(-2.4f, -4, -3.2f, 0, -2, 4, Vg.Col(226, 150, 96), 1.4f);
                    p.Curve(1.6f, -3, 2.6f, 1, 1.4f, 5, Vg.Col(104, 54, 36), 0.9f);
                }

                break;
            case "tr_oasiswater":
                Flask(v, Vg.Col(96, 196, 240), t);
                v.Fan(new Vector2(9, -7), Craft.Soft(new(9, -13.6f), new(13, -7), new(9, -3.4f), new(5, -7)), Vg.Col(130, 214, 250), L, 1.1f);
                break;
            case "tr_mirage":
                Flask(v, Vg.Col(255, 196, 140), t);

                // Dentro, una palmera en miniatura.
                v.Ellipse(0, 10, 6.4f, 1.9f, Vg.Col(246, 222, 150));
                v.Curve(0, 9.6f, 1.6f, 5, 0.4f, 1.4f, Vg.Col(146, 92, 58), 1.5f);
                foreach (var a in stackalloc[] { -2.8f, -2.2f, -0.9f, -0.3f })
                    v.Curve(0.4f, 1.4f, 0.4f + (MathF.Cos(a) * 3), 1.4f + (MathF.Sin(a) * 3), 0.4f + (MathF.Cos(a) * 5), 3, Vg.Darken(Leaf, 0.1f), 1.5f);
                Shine(v, 9, -8, 3, t);
                break;
            case "tr_coconut":
                Orb(v, -2, 2, 11, Vg.Col(146, 96, 62));
                for (var i = 0; i < 7; i++)
                    v.Curve(-9 + (i * 2), -2 - (i % 2 * 3), -8 + (i * 2.2f), 4, -7 + (i * 2), 9, Vg.Col(106, 66, 44), 0.9f);
                v.Ellipse(5, 6.4f, 8.6f, 6.6f, Vg.Col(126, 80, 52), L, 1.5f);
                v.Ellipse(5, 5.8f, 6.8f, 4.8f, W, L, 0.9f);
                v.Ellipse(5, 6.4f, 4.6f, 3, Vg.Col(222, 240, 246));
                foreach (var (x, y) in stackalloc[] { (-5f, -5f), (-1.4f, -6f), (-3f, -2.4f) })
                    v.Circle(x, y, 1.3f, L);
                break;
            case "tr_pirategold":
                Coin(v, 0, 0, 12.6f, Gold);
                v.Ellipse(0, -1.4f, 5.4f, 5, Vg.Col(255, 248, 226), L, 1.1f);
                Craft.Round(v, -2.8f, 2.4f, 2.8f, 6, 1, Vg.Col(255, 248, 226), L, 1);
                v.Circle(-2.1f, -1.2f, 1.5f, L);
                v.Circle(2.1f, -1.2f, 1.5f, L);
                v.Tri(-0.8f, 2, 0.8f, 2, 0, 0.6f, L);
                v.Line(0, 3.4f, 0, 5.6f, L, 0.8f);
                Shine(v, 9, -9, 3, t);
                break;
            case "tr_treasuremap":
                Scroll(v, Vg.Col(246, 224, 168));
                v.Poly(Craft.Soft(new(-8, 3), new(-5, -5), new(2, -6), new(8, -2), new(6, 5), new(-2, 7)), Vg.Col(168, 206, 130), Vg.Col(120, 90, 60), 1);
                foreach (var (x, y) in stackalloc[] { (-5f, 2f), (-2.6f, 0f), (0f, 0.8f), (2f, -1f) })
                    v.Circle(x, y, 0.9f, Vg.Col(120, 72, 48));
                v.Line(3, -4.6f, 6.4f, -1.2f, Vg.Col(222, 58, 62), 2);
                v.Line(6.4f, -4.6f, 3, -1.2f, Vg.Col(222, 58, 62), 2);
                v.Circle(0, 11, 3.4f, Vg.Col(206, 52, 66), L, 1.2f);
                v.Circle(-0.6f, 10.4f, 1.3f, Vg.Col(246, 130, 136));
                Shine(v, 10, -7, 3, t);
                break;
            case "tr_incense":
                Craft.Cup(v, 0, 13, 0.01f, Gold);
                Soft(v, 0, 8, Vg.Col(196, 148, 72), new(-9.4f, 4), new(9.4f, 4), new(7, 11), new(0, 13), new(-7, 11));
                foreach (var x in stackalloc[] { -5f, 5f })
                    v.Line(x, 11.6f, x * 1.3f, 15, L, 2.4f);
                v.Ellipse(0, 4, 9.4f, 2.4f, Vg.Col(120, 84, 52), L, 1.2f);
                foreach (var (x, a) in stackalloc[] { (-3f, -0.18f), (0f, 0f), (3f, 0.18f) })
                {
                    v.Line(x, 4, x + (a * 40), -6, Vg.Col(170, 82, 66), 1.7f);
                    v.Circle(x + (a * 40), -6, 1.2f, Vg.Col(255, 170, 80));
                    var w = MathF.Sin((t * 1.8f) + x) * 3;
                    v.Curve(x + (a * 40), -7, x + (a * 40) + w, -11, x + (a * 40) - (w * 0.4f), -15, Vg.Col(222, 214, 236, 190), 1.7f);
                }

                break;
            case "tr_goldenmask":
                Soft(v, 0, 0, Gold, new(0, 14), new(-8.6f, 7), new(-10.6f, -5), new(-6, -12), new(0, -13.4f), new(6, -12), new(10.6f, -5), new(8.6f, 7));
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Poly(Craft.Soft(new(s * 1.8f, -1.4f), new(s * 5, -4), new(s * 8, -2), new(s * 5, 0.4f)), Vg.Col(74, 46, 60), L, 1);
                    v.Curve(s * 1.6f, -5, s * 5, -7.6f, s * 8.6f, -5, Vg.Darken(Gold, 0.36f), 1.4f);
                    v.Circle(s * 6.4f, 4, 1.5f, Vg.Col(222, 72, 84), L, 0.7f);
                }

                v.Line(0, -2, 0, 3, Vg.Darken(Gold, 0.3f), 1.5f);
                v.Curve(-3.4f, 7, 0, 9.6f, 3.4f, 7, L, 1.4f);
                Gem(v, 0, -9, 3, Vg.Col(84, 196, 220));
                Shine(v, 8, -10, 3, t);
                break;
            case "tr_sunorb":
                Glow(v, 16, Vg.Col(255, 190, 80), t);
                Orb(v, 0, -2, 10, Vg.Col(255, 160, 56));
                v.Curve(-6, 0, -1, -5 + MathF.Sin(t), 6, -2, Vg.Col(255, 230, 140), 1.8f);
                v.Curve(-5, 4, 1, 1, 6, 3, Vg.Col(255, 230, 140), 1.4f);
                Soft(v, 0, 11, Gold, new(-8, 7.4f), new(0, 9.6f), new(8, 7.4f), new(6, 14), new(-6, 14));
                break;
            case "tr_bogpearl":
                Orb(v, 0, 1, 11, Vg.Col(78, 70, 104));
                v.Arc(0, 1, 8, 8, 0.2f, 1.6f, Vg.Col(140, 220, 200), 1.6f);
                v.Arc(0, 1, 9, 9, 2.4f, 3.2f, Vg.Col(210, 150, 230), 1.4f);
                Shine(v, 7, -8, 3, t);
                break;
            case "tr_witchbrew":
                Flask(v, Vg.Col(132, 214, 96), t);
                Hard(v, 0, 6, Vg.Col(255, 246, 226), new(-5, 3.4f), new(5, 3.4f), new(5, 10), new(-5, 10));
                v.Star(0, 6.8f, 2.6f, Vg.Col(146, 92, 190), t * 0.4f);
                for (var i = 0; i < 3; i++)
                {
                    var k = ((t * 0.5f) + (i / 3f)) % 1;
                    v.Circle(-7 + (i * 7), -6 - (k * 9), 1.8f - (k * 0.8f), Vg.Col(170, 240, 130, (int)(220 * (1 - k))));
                }

                break;
            case "tr_shadowstone":
                for (var i = 0; i < 5; i++)
                {
                    var a = (i * MathF.Tau / 5) + (t * 0.5f);
                    v.Ellipse(MathF.Cos(a) * 8, 1 + (MathF.Sin(a) * 8), 6.4f, 5, Vg.Col(96, 60, 140, 80));
                }

                Hard(v, 0, 1, Vg.Col(74, 56, 104), new(-9, 5), new(-7, -7), new(1, -13), new(9, -5), new(8, 7), new(0, 13));
                v.Tri(-7, -7, 1, -13, 0, -2, Vg.Col(150, 116, 200));
                v.Tri(-7, -7, 0, -2, -9, 5, Vg.Col(110, 84, 156));
                v.Tri(0, -2, 8, 7, 0, 13, Vg.Col(52, 38, 78));
                v.Ellipse(0, 2, 4, 2.6f, Vg.Col(222, 130, 255), L, 0.9f);
                v.Ellipse(0, 2, 1.1f, 2.4f, L);
                break;
            case "tr_prism":
                for (var i = 0; i < 5; i++)
                    v.Poly(new Vector2[] { new(5, 1 + (i * 1.4f)), new(15.6f, -3 + (i * 3.4f)), new(15.6f, 0.4f + (i * 3.4f)), new(5, 2.4f + (i * 1.4f)) }, Vg.Hsv(i * 0.16f, 0.6f, 1, 230));
                v.Line(-15.6f, 3, -4, 1, Vg.Col(255, 255, 255, 230), 1.8f);
                v.Poly(new Vector2[] { new(-1, -12), new(10, 10), new(-12, 10) }, Vg.Col(206, 232, 250), L, 1.6f);
                v.Tri(-1, -10.4f, -1, 9, -10, 9, Vg.Col(240, 250, 255));
                v.Line(-1, -11, 1.6f, 9.6f, Vg.Col(140, 180, 220), 1);
                break;
            case "tr_starcrystal":
            {
                Glow(v, 15, Vg.Col(255, 230, 140), t);
                var c = Vg.Col(255, 214, 110);
                for (var i = 0; i < 5; i++)
                {
                    var p = v.At(Vector2.Zero, i * MathF.Tau / 5);
                    p.Poly(new Vector2[] { new(0, 0), new(-4.6f, -5.6f), new(0, -14.4f), new(4.6f, -5.6f) }, c, L, 1.4f);
                    p.Tri(0, -0.6f, -3.8f, -5.6f, 0, -13, Vg.Lighten(c, 0.46f));
                }

                v.Circle(0, 0, 2.8f, Vg.Col(255, 252, 226));
                Shine(v, 9, -10, 3, t);
                break;
            }

            case "tr_heartcrystal":
                Glow(v, 16, Vg.Col(255, 150, 190), t);
                Hard(v, 0, 0, Vg.Col(246, 92, 140), new(0, 13), new(-12, 0), new(-10.6f, -8), new(-5, -11), new(0, -6), new(5, -11), new(10.6f, -8), new(12, 0));
                v.Tri(-10, -7, -5, -10, -3.4f, -2, Vg.Col(255, 196, 216));
                v.Tri(-10.6f, -1, -3.4f, -2, 0, 11, Vg.Col(255, 142, 178));
                v.Tri(10.6f, -1, 3.4f, -2, 0, 11, Vg.Col(204, 58, 112));
                v.Tri(-3.4f, -2, 3.4f, -2, 0, -5, Vg.Col(255, 220, 232));
                Shine(v, 7, -9, 3, t);
                break;
            case "tr_frostberry":
                Berries(v, Vg.Col(130, 188, 240), Vg.Col(150, 214, 210));
                foreach (var (x, y) in stackalloc[] { (-7f, -3.4f), (6f, -4.4f), (0f, 3.4f) })
                    v.Ellipse(x, y, 3.4f, 1.4f, W);
                break;
            case "tr_mammothtusk":
            {
                var ivory = Vg.Col(252, 240, 214);
                MogPainter.Horn(v, new Vector2(-12, 5), new Vector2(-6, 16), new Vector2(13, -13), new Vector2(3, 5), new Vector2(-5, -1), ivory, L, 1.6f);
                v.Curve(-6, 6, 2, 6, 9.6f, -6, Vg.Col(222, 196, 156), 1.3f);
                Craft.Block(v.At(new Vector2(-9.6f, 2.4f), -0.66f), -5.4f, -2.6f, 5.4f, 2.6f, 1.4f, Gold);
                v.Circle(-9.6f, 2.4f, 1.6f, Vg.Col(96, 190, 220), L, 0.8f);
                break;
            }

            case "tr_eternalice":
                Glow(v, 15, Vg.Col(170, 226, 255), t);
                v.Poly(new Vector2[] { new(0, -13), new(11, -7), new(11, 6), new(0, 13), new(-11, 6), new(-11, -7) }, Vg.Col(150, 212, 246), L, 1.6f);
                v.Poly(new Vector2[] { new(0, -12), new(10, -6.8f), new(0, -1), new(-10, -6.8f) }, Vg.Col(232, 250, 255));
                v.Poly(new Vector2[] { new(-10.2f, -5.4f), new(-0.6f, 0), new(-0.6f, 11.6f), new(-10.2f, 5.6f) }, Vg.Col(190, 232, 252));
                for (var i = 0; i < 6; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.PI / 3);
                    v.Line(0, 1, cos * 6, 1 + (sin * 6), W, 1.4f);
                    v.Line(cos * 4, 1 + (sin * 4), (cos * 5) - (sin * 1.8f), 1 + (sin * 5) + (cos * 1.8f), W, 1);
                }

                break;
            case "tr_obsidian":
                Hard(v, 0, 1, Vg.Col(64, 58, 78), new(-11, 7), new(-8, -5), new(-1, -13), new(7, -7), new(12, 5), new(4, 12), new(-6, 12));
                v.Tri(-8, -5, -1, -13, -2, 2, Vg.Col(150, 140, 176));
                v.Tri(-1, -13, 7, -7, -2, 2, Vg.Col(98, 90, 120));
                v.Tri(-8, -5, -2, 2, -11, 7, Vg.Col(84, 76, 104));
                v.Tri(-2, 2, 12, 5, 4, 12, Vg.Col(44, 40, 56));
                v.Line(-6.4f, -5, -2, -10.4f, Vg.Col(236, 230, 250), 1.2f);
                v.Line(-2, 2, 4, 11, Vg.Col(255, 130, 70), 1.2f);
                break;
            case "tr_firepepper":
                Craft.Flame(v, 5, -3, 7, 13, t);
                Soft(v, -1, 2, Vg.Col(232, 62, 50), new(-9, -7), new(-3, -9), new(2, -4), new(5, 4), new(13, 11), new(4, 12), new(-5, 7), new(-10, 0));
                v.Curve(-6, -3, -4, 4, 2, 7.4f, Vg.Col(255, 170, 130), 1.8f);
                GardenPainter.Calyx(v, -6.4f, -8, 4.4f, Leaf);
                v.Curve(-6.4f, -9, -8, -12, -6, -15, L, 3.2f);
                v.Curve(-6.4f, -9, -8, -12, -6, -15, Leaf, 1.6f);
                break;
            case "tr_phoenixfeather":
                Glow(v, 16, Vg.Col(255, 150, 70), t);
                Plume(v, Vg.Col(255, 132, 58), Vg.Col(255, 226, 120), 4, t);
                for (var i = 0; i < 4; i++)
                {
                    var k = ((t * 0.6f) + (i / 4f)) % 1;
                    v.Circle(-7 + (i * 5), 8 - (k * 20), 1.6f * (1 - k), Vg.Col(255, 206, 90, (int)(240 * (1 - k))));
                }

                break;
            case "tr_banner":
            {
                Craft.Round(v, -13, -14.6f, 13, -11.6f, 1.4f, Craft.Walnut, L, 1.3f);
                var red = Vg.Col(170, 62, 78);
                v.Fan(new Vector2(0, -2), new Vector2[] { new(-9.6f, -12), new(9.6f, -12), new(9.6f, 5), new(6, 2.4f), new(4, 10), new(0.6f, 5.4f), new(-3, 13), new(-5, 6), new(-9.6f, 9) }, red, L, 1.5f);
                v.Line(-7.6f, -11, -7.6f, 6, Gold, 1.3f);
                v.Line(7.6f, -11, 7.6f, 2.4f, Gold, 1.3f);
                Hard(v, 0, -3, Gold, new(-4.4f, -8), new(4.4f, -8), new(4.4f, -3), new(0, 2.4f), new(-4.4f, -3));
                v.Circle(0, -4.4f, 1.9f, red, L, 0.8f);
                break;
            }

            case "tr_knightcrest":
                Soft(v, 0, 0, Stone, new(-11, -10), new(0, -13), new(11, -10), new(11, 0), new(0, 14), new(-11, 0));
                v.Fan(new Vector2(0, -1), Craft.Soft(new(-8.4f, -7.6f), new(0, -10), new(8.4f, -7.6f), new(8.2f, 0), new(0, 10.6f), new(-8.2f, 0)), Vg.Col(70, 116, 190), L, 1);
                v.Line(0, -9, 0, 8, Vg.Col(255, 240, 200), 2.4f);
                v.Line(-6.6f, -3, 6.6f, -3, Vg.Col(255, 240, 200), 2.4f);
                Gem(v, 0, -3, 3.4f, Vg.Col(232, 74, 88));
                break;
            case "tr_royalsceptre":
            {
                var r = v.At(new Vector2(0, 0), 0.6f);
                Craft.Round(r, -1.9f, -6, 1.9f, 16, 1.6f, Gold, L, 1.4f);
                r.Line(-0.7f, -4, -0.7f, 14, Vg.Col(255, 246, 200), 0.9f);
                foreach (var y in stackalloc[] { 1f, 7f, 14.6f })
                    Craft.Round(r, -3, y - 1.1f, 3, y + 1.1f, 1, Vg.Col(196, 72, 96), L, 1);
                foreach (var s in stackalloc[] { -1f, 1f })
                    MogPainter.Horn(r, new Vector2(s * 1, -4), new Vector2(s * 8, -4), new Vector2(s * 7, -13), new Vector2(s * 5.4f, -7), new Vector2(s * 0.6f, -7), Gold, L, 1.2f);
                Orb(r, 0, -11, 4.8f, Vg.Col(146, 96, 222));
                Shine(v, 11, -9, 3, t);
                break;
            }

            case "tr_cloudcotton":
                v.Curve(0, 6, 0, 11, -3, 15, L, 3.2f);
                v.Curve(0, 6, 0, 11, -3, 15, Vg.Col(166, 122, 84), 1.5f);
                Craft.Cloud(v, new Vector3[] { new(-7, 1, 6.6f), new(7, 1, 6.4f), new(0, -5, 7.6f), new(0, 4, 6.8f) }, W, Vg.Col(206, 222, 244), L);
                foreach (var s in stackalloc[] { -1f, 1f })
                    MogPainter.Feather(v, new Vector2(0, 9), new Vector2(s * 9, 9.6f), 2.6f, Leaf, L, 1.1f);
                break;
            case "tr_skyapple":
                Soft(v, 0, 2, Vg.Col(120, 190, 250), new(0, -7), new(-6, -9), new(-11, -3), new(-9, 7), new(-3.4f, 13), new(0, 11.6f), new(3.4f, 13), new(9, 7), new(11, -3), new(6, -9));
                Craft.Cloud(v, new Vector3[] { new(-3, 5, 2.6f), new(1, 4, 3.2f), new(4.6f, 5.4f, 2.3f) }, W, Vg.Col(226, 240, 255), 0);
                GardenPainter.Gloss(v, -6, -2, 1.7f, 3.2f);
                v.Curve(0, -7, 0, -11, 2, -14, L, 3);
                MogPainter.Feather(v, new Vector2(0.6f, -9.6f), new Vector2(10, -13), 2.8f, Gold, L, 1.1f);
                break;
            case "tr_windharp":
                for (var i = 0; i < 6; i++)
                    v.Line(-5 + (i * 2.7f), -9.6f + (i * 0.7f), -5 + (i * 2.7f), 9.6f - (i * 2), Vg.Col(200, 240, 255), 0.9f);
                v.Curve(-9, 12, -10, -4, -8, -13, L, 5.6f);
                v.Curve(-8, -13, 1, -8, 11, -11, L, 5.6f);
                v.Curve(-9, 12, 6, 6, 11, -11, L, 5.6f);
                v.Curve(-9, 12, -10, -4, -8, -13, Gold, 3);
                v.Curve(-8, -13, 1, -8, 11, -11, Gold, 3);
                v.Curve(-9, 12, 6, 6, 11, -11, Vg.Darken(Gold, 0.12f), 3);
                Orb(v, 11, -11, 2.8f, Vg.Col(130, 210, 246));
                Shine(v, 9, 6, 2.8f, t);
                break;
            case "tr_ember":
                Craft.Flame(v, 0, 6, 9, 20, t);
                Hard(v, 0, 8, Vg.Col(92, 70, 74), new(-12, 9), new(-7, 3), new(1, 5), new(8, 2.4f), new(12, 9), new(6, 14), new(-6, 14));
                v.Line(-8, 9, -2, 8, Vg.Col(255, 170, 70), 1.5f);
                v.Line(-2, 8, 2, 12, Vg.Col(255, 170, 70), 1.5f);
                v.Line(3, 8, 8, 7, Vg.Col(255, 120, 60), 1.5f);
                break;
            case "tr_dragonscale":
                Soft(v, 0, 0, Vg.Col(196, 66, 74), new(0, 14.4f), new(-8, 6), new(-10.6f, -4), new(-6, -11), new(0, -13), new(6, -11), new(10.6f, -4), new(8, 6));
                foreach (var (y, w) in stackalloc[] { (-6f, 7.6f), (-0.6f, 8f), (4.8f, 6f) })
                    v.Curve(-w, y, 0, y + 6, w, y, Vg.Col(130, 36, 54), 1.4f);
                v.Curve(-7.6f, -4, -5.6f, -9, -1, -10.8f, Vg.Col(255, 186, 160), 2);
                v.Line(0, -9, 0, 11, Vg.Col(240, 120, 100), 1.1f);
                Shine(v, 7, -9, 2.8f, t);
                break;
            case "tr_dragonegg":
                Soft(v, 0, 1, Vg.Col(120, 196, 140), new(0, -13.6f), new(7, -8), new(10.4f, 3), new(6.4f, 11.4f), new(0, 13.6f), new(-6.4f, 11.4f), new(-10.4f, 3), new(-7, -8));
                foreach (var (x, y, r) in stackalloc[] { (-4f, -4f, 2.4f), (4.4f, -1.4f, 2f), (-3.6f, 5.4f, 2f), (3.4f, 7f, 2.6f), (0.6f, -8.4f, 1.6f) })
                    v.Ellipse(x, y, r, r * 0.86f, Vg.Col(246, 226, 130), L, 0.8f);
                v.Curve(-7, 0, -7, -5, -4, -9, Vg.Col(222, 250, 226), 1.8f);
                var shake = MathF.Sin(t * 1.3f) > 0.86f ? 1f : 0;
                v.Outline(new Vector2[] { new(4, -11), new(2, -7.4f), new(5, -6), new(3 + shake, -3) }, L, 1.2f, false);
                break;
            case "tr_snowcrown":
                Crown(v, Vg.Col(206, 232, 250), W, Vg.Col(96, 170, 240));
                foreach (var (x, y) in stackalloc[] { (-9f, 8f), (-3f, 9.6f), (4f, 9.4f), (10f, 7.6f) })
                    v.Ellipse(x, y, 3.6f, 1.9f, W);
                Shine(v, 6, -4, 2.8f, t);
                break;
            case "tr_auroraveil":
                for (var i = 0; i < 5; i++)
                {
                    var x = -11 + (i * 4.8f);
                    var w = MathF.Sin((t * 1.4f) + i) * 1.6f;
                    var col = Vg.Hsv(0.4f + (i * 0.09f), 0.45f, 1);
                    v.Fan(new Vector2(x + 1.4f, 0), Craft.Soft(new(x - 1.6f, -12), new(x + 4, -12), new(x + 5 + w, 0), new(x + 4 + w, 12), new(x + 1, 14 - (i % 2 * 2)), new(x - 2 + w, 11), new(x - 1 - w, 0)), col, L, 1.2f);
                    v.Curve(x, -10, x + 1 - w, 0, x + w, 9, Vg.Col(255, 255, 255, 170), 1.2f);
                }

                Craft.Round(v, -14, -14, 14, -11, 1.4f, Vg.Col(222, 230, 250), L, 1.3f);
                Shine(v, 9, 8, 2.8f, t);
                break;
            case "tr_skythrone":
                Soft(v, 0, -4, Vg.Col(150, 130, 226), new(-8, 5), new(-9, -8), new(-4, -12), new(0, -15), new(4, -12), new(9, -8), new(8, 5));
                v.Fan(new Vector2(0, -3), Craft.Soft(new(-5.4f, 4), new(-6, -6), new(0, -10), new(6, -6), new(5.4f, 4)), Vg.Col(246, 206, 236), L, 1);
                v.Star(0, -11, 2.6f, Gold);
                Craft.Block(v, -9, 2, 9, 7, 2, Vg.Col(246, 206, 236));
                foreach (var s in stackalloc[] { -1f, 1f })
                    Craft.Block(v, (s * 10.4f) - 2.2f, -3, (s * 10.4f) + 2.2f, 8, 1.8f, Gold);
                Craft.Cloud(v, new Vector3[] { new(-9, 11, 4.6f), new(-2.6f, 11.4f, 5), new(4, 11, 4.8f), new(10, 11.4f, 4) }, W, Vg.Col(206, 222, 244), L);
                break;
            case "tr_stardust":
                Soft(v, 0, 5, Vg.Col(110, 96, 190), new(-5, -4), new(5, -4), new(11, 5), new(7, 13), new(0, 14.4f), new(-7, 13), new(-11, 5));
                Soft(v, 0, -6, Vg.Col(130, 116, 210), new(-5, -4), new(-7, -9), new(-2, -7.4f), new(0, -10), new(2, -7.4f), new(7, -9), new(5, -4));
                v.Line(-5.4f, -4, 5.4f, -4, Gold, 2.2f);
                v.Star(0, 5, 5, Vg.Col(255, 236, 140), t * 0.3f);
                for (var i = 0; i < 6; i++)
                {
                    var a = i * 1.1f;
                    Shine(v, MathF.Sin(a * 2) * 11, -12 + (i % 3 * 3), 1.9f, t, i);
                }

                break;
            case "tr_cometcake":
                v.Ellipse(0, 11, 13.4f, 3.4f, Vg.Col(236, 240, 250), L, 1.3f);
                Craft.Round(v, -10, -3, 10, 11, 3, Vg.Col(120, 150, 232), L, 1.5f);
                v.Poly(Craft.Soft(new(-10, -3), new(0, -5.6f), new(10, -3), new(9.6f, 1), new(6, 3), new(3, 0.4f), new(0, 4), new(-3.4f, 0.8f), new(-7, 3), new(-9.6f, 0)), Vg.Col(255, 246, 236), L, 1);
                v.Line(-9, 7, 9, 7, Vg.Col(170, 196, 250), 1.8f);
                v.Poly(new Vector2[] { new(3, -8), new(-12, -14.6f), new(-1, -4.6f) }, Vg.Col(255, 206, 120, 220));
                v.Star(3, -8, 5.4f, Gold, 0.3f);
                v.Star(2.6f, -8.4f, 2.6f, Vg.Col(255, 250, 214), 0.3f);
                break;
            case "tr_fallenstar":
                Glow(v, 16, Vg.Col(255, 226, 110), t);
                {
                    Span<Vector2> p = stackalloc Vector2[10];
                    for (var i = 0; i < 10; i++)
                    {
                        var (sin, cos) = MathF.SinCos((i * MathF.PI / 5) - (MathF.PI / 2) + 0.16f);
                        p[i] = new Vector2(cos, sin) * (i % 2 == 0 ? 14.6f : 7.4f);
                    }

                    MogPainter.Solid(v, Vector2.Zero, Craft.Soft(p.ToArray()), Vg.Col(255, 220, 96), Vg.Col(240, 168, 52), L, 1.6f, 0.86f);
                }

                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Ellipse(s * 3, -0.4f, 1.3f, 2, L);
                    v.Circle((s * 3) - 0.4f, -1.2f, 0.6f, W);
                    v.Ellipse(s * 5.6f, 2.4f, 1.6f, 1, Vg.Col(255, 150, 110));
                }

                v.Arc(0, 2, 2, 1.8f, 0.2f, 2.94f, L, 1.2f);
                Shine(v, 11, -9, 3, t);
                break;
            default:
                Gem(v, 0, 0, 11, Vg.Col(140, 200, 240));
                break;
        }
    }
}
