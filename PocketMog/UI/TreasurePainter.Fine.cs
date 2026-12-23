using System;
using System.Numerics;
using V2 = System.Numerics.Vector2;

namespace PocketMog.UI;

/// <summary>Piezas de los tesoros y sus acabados: vetas, tallas, reflejos y texturas que van encima del dibujo de cada uno.</summary>
public static partial class TreasurePainter
{
    private static uint C(int r, int g, int b, int a = 255) => Vg.Col(r, g, b, a);

    private static V2[] S(params ReadOnlySpan<float> xy)
    {
        var o = new V2[xy.Length / 2];
        for (var i = 0; i < o.Length; i++)
            o[i] = new V2(xy[i * 2], xy[(i * 2) + 1]);
        return Craft.Soft(o);
    }

    // ---------------- Piezas ----------------

    /// <summary>Destello de cuatro puntas con su halo.</summary>
    private static void Shine(Vg v, float x, float y, float r, float t, float seed = 0)
    {
        r *= 0.65f + (0.35f * MathF.Sin((t * 2.4f) + seed));
        v.Soft(x, y, r * 1.3f, r * 1.3f, W, 0.5f);
        foreach (var (dx, dy, k) in stackalloc[] { (0f, 1f, 1.35f), (1f, 0f, 1f) })
        {
            v.Poly([new(x - (dx * r * k), y - (dy * r * k)), new(x + (dy * r * 0.2f), y - (dx * r * 0.2f)), new(x + (dx * r * k), y + (dy * r * k)), new(x - (dy * r * 0.2f), y + (dx * r * 0.2f))], W);
        }
    }

    /// <summary>Halo suave que late, para lo que brilla.</summary>
    private static void Glow(Vg v, float r, uint col, float t)
        => v.Soft(0, 0, (r * 1.16f) + MathF.Sin(t * 2), (r * 1.16f) + MathF.Sin(t * 2), col, 0.62f, 0.2f);

    /// <summary>Punta de cristal con sus caras; el origen es la base.</summary>
    private static void Shard(Vg v, float x, float y, float w, float h, uint col, float turn = 0)
    {
        var c = v.At(new V2(x, y), turn);
        c.Poly([new(-w, 0), new(-w * 1.04f, -h * 0.64f), new(-w * 0.1f, -h), new(w * 1.04f, -h * 0.7f), new(w, 0), new(0, h * 0.08f)], col, L, 1.4f);
        c.Poly([new(-w * 0.86f, -0.3f), new(-w * 0.9f, -h * 0.63f), new(-w * 0.3f, -h * 0.56f), new(-w * 0.26f, h * 0.05f)], Vg.Lighten(col, 0.46f));
        c.Poly([new(w * 0.86f, -0.3f), new(w * 0.9f, -h * 0.68f), new(w * 0.4f, -h * 0.58f), new(w * 0.36f, h * 0.04f)], Vg.Darken(col, 0.24f));
        c.Tri(-w * 0.86f, -h * 0.66f, -w * 0.1f, -h * 0.96f, -w * 0.28f, -h * 0.58f, Vg.Lighten(col, 0.8f));
        c.Tri(w * 0.9f, -h * 0.7f, -w * 0.08f, -h * 0.95f, w * 0.38f, -h * 0.6f, Vg.Lighten(col, 0.1f));
        c.Tri(-w * 0.26f, -h * 0.57f, -w * 0.09f, -h * 0.94f, w * 0.38f, -h * 0.59f, Vg.Lighten(col, 0.36f));
        c.Soft(w * 0.06f, -h * 0.2f, w * 0.42f, h * 0.2f, Vg.Lighten(col, 0.75f), 0.7f);
        c.Stroke(-w * 0.62f, -h * 0.1f, -w * 0.66f, -h * 0.3f, -w * 0.64f, -h * 0.54f, W, MathF.Max(0.6f, w * 0.17f));
        if (w * v.Scale > 6)
        {
            c.Line(w * 0.12f, -h * 0.44f, -w * 0.06f, -h * 0.24f, Vg.WithAlpha(W, 0.65f), 0.6f);
            c.Line(-w * 0.06f, -h * 0.24f, w * 0.14f, -h * 0.12f, Vg.WithAlpha(W, 0.4f), 0.5f);
        }
    }

    /// <summary>Esfera pulida: sombra propia, rebote de luz abajo y ventanita de brillo.</summary>
    private static void Orb(Vg v, float x, float y, float r, uint col)
    {
        v.Circle(x, y, r, col, L, MathF.Min(1.5f, r * 0.4f));
        if (r * v.Scale < 4)
        {
            v.Circle(x - (r * 0.3f), y - (r * 0.34f), r * 0.32f, Vg.Lighten(col, 0.75f));
            return;
        }

        v.Soft(x + (r * 0.3f), y + (r * 0.36f), r * 0.6f, r * 0.54f, Vg.Darken(col, 0.42f), 0.5f);
        v.Soft(x - (r * 0.24f), y - (r * 0.28f), r * 0.66f, r * 0.6f, Vg.Lighten(col, 0.5f), 0.85f);
        v.Stroke(x + (r * 0.76f), y + (r * 0.14f), x + (r * 0.62f), y + (r * 0.68f), x + (r * 0.04f), y + (r * 0.8f), Vg.WithAlpha(Vg.Lighten(col, 0.62f), 0.9f), r * 0.13f);
        v.Soft(x - (r * 0.38f), y - (r * 0.44f), r * 0.3f, r * 0.2f, W, 1, 0.45f);
        v.Circle(x - (r * 0.62f), y - (r * 0.08f), r * 0.07f, Vg.WithAlpha(W, 0.9f));
    }

    /// <summary>Gema tallada vista de frente, con su tabla y sus facetas.</summary>
    private static void Gem(Vg v, float x, float y, float r, uint col)
    {
        var g = v.At(new V2(x, y), 0, r / 10);
        g.Poly([new(-10, -2), new(-5.6f, -8), new(5.6f, -8), new(10, -2), new(0, 10)], col, L, MathF.Min(14 / r, 5));
        g.Tri(-9.4f, -2, -4.4f, -2, 0, 9.4f, Vg.Lighten(col, 0.32f));
        g.Tri(-4.4f, -2, 0, -2, 0, 9.4f, Vg.Lighten(col, 0.14f));
        g.Tri(4.4f, -2, 0, -2, 0, 9.4f, Vg.Darken(col, 0.08f));
        g.Tri(9.4f, -2, 4.4f, -2, 0, 9.4f, Vg.Darken(col, 0.3f));
        g.Tri(-9.4f, -2, -5.4f, -7.4f, -4.4f, -2, Vg.Lighten(col, 0.6f));
        g.Tri(-5.4f, -7.4f, 0, -7.4f, -4.4f, -2, Vg.Lighten(col, 0.36f));
        g.Tri(0, -7.4f, 4.4f, -2, -4.4f, -2, Vg.Lighten(col, 0.72f));
        g.Tri(0, -7.4f, 5.4f, -7.4f, 4.4f, -2, Vg.Lighten(col, 0.2f));
        g.Tri(5.4f, -7.4f, 9.4f, -2, 4.4f, -2, Vg.Darken(col, 0.12f));
        g.Soft(-1, 3.4f, 2.4f, 3.4f, W, 0.45f);
        g.Soft(-3.4f, -5, 2.6f, 1.6f, W, 0.95f);
    }

    /// <summary>Moneda con canto estriado, orla de puntos y campo hundido.</summary>
    private static void Coin(Vg v, float x, float y, float r, uint col)
    {
        v.Circle(x + 1.2f, y + 1.5f, r, Vg.Darken(col, 0.36f), L, 1.4f);
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos(-0.6f + (i * 0.25f));
            v.Line(x + (c * r), y + (s * r), x + 1.2f + (c * r), y + 1.5f + (s * r), Vg.Darken(col, 0.6f), 0.6f);
        }

        v.Circle(x, y, r, col, L, 1.3f);
        v.Circle(x, y, r * 0.8f, Vg.Darken(col, 0.08f), Vg.Darken(col, 0.34f), 0.9f);
        for (var i = 0; i < 24; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 24);
            v.Circle(x + (c * r * 0.9f), y + (s * r * 0.9f), r * 0.032f, Vg.Darken(col, 0.3f));
        }

        v.Arc(x, y, r * 0.96f, r * 0.96f, 3.3f, 4.9f, Vg.Lighten(col, 0.75f), 0.9f);
        v.Arc(x, y, r * 0.75f, r * 0.75f, 0.2f, 1.8f, Vg.Lighten(col, 0.5f), 0.8f);
        v.Soft(x - (r * 0.3f), y - (r * 0.36f), r * 0.42f, r * 0.34f, W, 0.5f);
    }

    /// <summary>Corona de cinco puntas con forro, cincel y piedras; cada punta lleva una bolita.</summary>
    private static void Crown(Vg v, uint metal, uint tips, uint gem)
    {
        var low = Vg.Darken(metal, 0.36f);
        v.Fan(new V2(0, 3), S(-11, 5, -10, 0, 0, -2.4f, 10, 0, 11, 5, 0, 9), C(140, 40, 70), L, 1.3f);
        v.Soft(0, 0, 8, 3, C(70, 14, 44), 0.7f);
        v.Fan(new V2(0, 5), [new(-12, 8), new(-13.6f, -5), new(-7.4f, 0.8f), new(-6.6f, -9), new(-2.6f, -1.2f), new(0, -12), new(2.6f, -1.2f), new(6.6f, -9), new(7.4f, 0.8f), new(13.6f, -5), new(12, 8), new(6.4f, 10.4f), new(0, 11.3f), new(-6.4f, 10.4f)], metal, L, 1.5f);

        // Cada pico, con media cara a la luz.
        foreach (var (x, y, l, b) in stackalloc[] { (-13f, -4f, -11.6f, 4.4f), (-6.6f, -7.8f, -7f, 5.6f), (0f, -10.6f, -2.4f, 6.2f), (6.6f, -7.8f, 4f, 5.8f), (13f, -4f, 8f, 5f) })
            v.Tri(x, y, l, b * 0.4f, x * 0.92f, b, Vg.WithAlpha(Vg.Lighten(metal, 0.55f), 0.8f));
        v.Soft(8, 5, 5, 5, low, 0.4f);

        // Banda con su orla.
        v.Stroke(-11.9f, 3.6f, 0, 7, 11.9f, 3.6f, low, 1.1f, 0.8f);
        v.Stroke(-12, 7.4f, 0, 12, 12, 7.4f, low, 1, 0.8f);
        v.Stroke(-11.6f, 4.6f, 0, 8, 11.6f, 4.6f, Vg.Lighten(metal, 0.7f), 0.8f, 0.8f);
        foreach (var (x, y) in stackalloc[] { (-13.6f, -6f), (-6.6f, -10f), (0f, -13f), (6.6f, -10f), (13.6f, -6f) })
            Orb(v, x, y, 2.2f, tips);
        Gem(v, 0, 5.4f, 3.6f, gem);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            Orb(v, s * 6.2f, 6.6f, 1.5f, Vg.Mix(gem, C(90, 170, 240), 0.7f));
            Orb(v, s * 10.2f, 5.2f, 1.1f, tips);
        }
    }

    /// <summary>Frasco panzudo con corcho, burbujas y reflejo de ventana.</summary>
    private static void Flask(Vg v, uint liquid, float t)
    {
        v.Soft(0, 6, 15, 12, liquid, 0.26f);
        Craft.Round(v, -3.4f, -15.4f, 3.4f, -9.4f, 1.2f, C(206, 150, 98), L, 1.3f);
        foreach (var (x, y) in stackalloc[] { (-1.4f, -13.6f), (1.2f, -12f), (1.8f, -14.2f), (-0.4f, -11.2f) })
            v.Circle(x, y, 0.5f, C(146, 94, 58));
        v.Line(-2.2f, -14, -2.2f, -10.6f, C(246, 206, 160), 0.8f);
        v.Poly(S(-3.6f, -9, 3.6f, -9, 4.2f, -4, 10.6f, 2, 10.6f, 9, 6, 13.6f, 0, 14.4f, -6, 13.6f, -10.6f, 9, -10.6f, 2, -4.2f, -4), C(222, 242, 250, 235), L, 1.5f);
        var w = MathF.Sin(t * 2) * 0.7f;
        v.Poly(S(-9.6f, 2.4f + w, -4, 2 + (w * 0.4f), 4, 2.8f - (w * 0.4f), 9.6f, 2.4f - w, 9.2f, 8.4f, 5, 12.4f, 0, 13.2f, -5, 12.4f, -9.2f, 8.4f), liquid);
        v.Soft(0, 10.6f, 7, 3, Vg.Lighten(liquid, 0.65f), 0.8f);
        v.Soft(6, 6, 3.4f, 5, Vg.Darken(liquid, 0.36f), 0.45f);
        v.Stroke(-9, 2.6f + w, 0, 3, 9, 2.6f - w, Vg.Lighten(liquid, 0.6f), 1.1f, 0.6f);
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.4f) + (i * 0.27f)) % 1;
            v.Circle(-4.4f + (i * 3.1f), 11.4f - (k * 7), 0.6f + (i % 2 * 0.5f), Vg.WithAlpha(W, 0.8f * (1 - (k * 0.6f))), Vg.WithAlpha(Vg.Darken(liquid, 0.3f), 0.5f), 0.4f);
        }

        v.Stroke(-7.4f, 10, -9.6f, 5, -7.6f, 0.4f, W, 1.7f);
        v.Circle(-6, 11.6f, 0.7f, W);
        v.Stroke(8.2f, 3, 9.2f, 6, 7.6f, 9.4f, Vg.WithAlpha(W, 0.6f), 0.8f);
        Craft.Round(v, -4.8f, -10, 4.8f, -7.4f, 1.2f, C(236, 246, 252), L, 1.1f);
        v.Line(-3.4f, -9.2f, 1, -9.2f, W, 0.8f);
    }

    /// <summary>Pergamino enrollado por arriba y por abajo, con el papel gastado.</summary>
    private static void Scroll(Vg v, uint paper)
    {
        v.Fan(V2.Zero, [new(-10.6f, -10), new(10.6f, -10), new(10, -4), new(10.4f, -1), new(9.4f, 1), new(10.6f, 5), new(10.6f, 10), new(-10.6f, 10), new(-10, 4), new(-10.6f, 1), new(-9.6f, -2), new(-10.4f, -6)], paper, L, 1.4f);
        v.Soft(0, -8, 10, 2.6f, C(120, 74, 40), 0.42f);
        v.Soft(0, 8, 10, 2.2f, C(120, 74, 40), 0.3f);
        v.Soft(6, 3, 4, 3, C(176, 120, 66), 0.22f);
        v.Soft(-7, 5, 3, 3, C(176, 120, 66), 0.2f);
        for (var i = 0; i < 4; i++)
            v.Stroke(-8 + (i * 1.3f), -5 + (i * 3.4f), 0, -4.4f + (i * 3.4f), 8 - (i * 1.4f), -5.4f + (i * 3.4f), C(150, 100, 56, 60), 0.6f);
        foreach (var y in stackalloc[] { -11f, 11f })
        {
            Craft.Round(v, -13, y - 2.8f, 13, y + 2.8f, 2.7f, Vg.Darken(paper, 0.06f), L, 1.4f);
            v.Line(-10, y - 1.4f, 9, y - 1.4f, Vg.Lighten(paper, 0.6f), 1);
            v.Line(-10, y + 1.5f, 10, y + 1.5f, Vg.Darken(paper, 0.26f), 0.8f);
            foreach (var s in stackalloc[] { -1f, 1f })
            {
                v.Ellipse(s * 11.8f, y, 1.8f, 2.4f, Vg.Darken(paper, 0.22f), L, 0.7f);
                v.Arc(s * 11.8f, y, 0.8f, 1.2f, 0, 4.6f, Vg.Darken(paper, 0.55f), 0.6f);
            }
        }
    }

    private static void Flower(Vg v, float x, float y, float r, uint petal, uint heart, int n = 6)
    {
        for (var i = 0; i < n; i++)
        {
            var (sin, cos) = MathF.SinCos((i * MathF.Tau / n) - (MathF.PI / 2) + (MathF.PI / n));
            MogPainter.Feather(v, new V2(x, y), new V2(x + (cos * r * 0.94f), y + (sin * r * 0.94f)), r * 0.32f, Vg.Darken(petal, 0.12f), L, 1, Vg.Darken(petal, 0.3f));
        }

        for (var i = 0; i < n; i++)
        {
            var (sin, cos) = MathF.SinCos((i * MathF.Tau / n) - (MathF.PI / 2));
            MogPainter.Feather(v, new V2(x, y), new V2(x + (cos * r), y + (sin * r)), r * 0.3f, i % 2 == 0 ? petal : Vg.Lighten(petal, 0.2f), L, 1.1f, Vg.Darken(petal, 0.2f));
        }

        v.Soft(x, y, r * 0.44f, r * 0.44f, Vg.Darken(petal, 0.4f), 0.5f);
        v.Circle(x, y, r * 0.24f, heart, L, 1);
        for (var i = 0; i < 7; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / 7);
            v.Circle(x + (cos * r * 0.3f), y + (sin * r * 0.3f), r * 0.05f, Vg.Lighten(heart, 0.5f), Vg.Darken(heart, 0.4f), 0.4f);
        }

        v.Soft(x - (r * 0.07f), y - (r * 0.08f), r * 0.14f, r * 0.12f, W, 0.9f);
    }

    /// <summary>Pluma con sus barbas, sus mellas y el cañón.</summary>
    private static void Plume(Vg v, uint col, uint tip, int bars, float t)
    {
        var p = v.At(new V2(-9, 13), 0.62f + (MathF.Sin(t * 1.6f) * 0.03f));
        p.Fan(new V2(0, -17), S(-0.8f, -3, -4.6f, -8, -6.8f, -14, -5.4f, -16, -6.6f, -21, -4, -27.6f, 0.8f, -32.6f, 4, -27, 6.2f, -20.6f, 4.8f, -18.8f, 6, -13, 4, -7.4f, 0.8f, -3), col, L, 1.4f);
        for (var i = 0; i < bars; i++)
        {
            var y = -9.6f - (i * 5.2f);
            foreach (var s in stackalloc[] { -1f, 1f })
                p.Stroke(s * (5.2f - (i * 0.4f)), y - 2.6f, s * 2, y + 0.6f, 0, y + 1.6f, tip, 2.4f, 0.4f);
        }

        for (var i = 0; i < 9; i++)
        {
            var y = -6 - (i * 2.7f);
            var w = 5.6f * MathF.Sin(0.7f + (i * 0.22f));
            p.Stroke(0, y, -w * 0.5f, y - 1.4f, -w, y - 4, Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.75f), 0.6f);
            p.Stroke(0, y, w * 0.5f, y - 1.4f, w, y - 4, Vg.WithAlpha(Vg.Darken(col, 0.4f), 0.55f), 0.6f);
        }

        p.Soft(-3, -23, 2, 5, W, 0.6f);
        foreach (var (x, y) in stackalloc[] { (-2.6f, -4f), (2.4f, -3.4f), (-1.8f, -1.6f), (1.6f, -1f) })
            p.Stroke(0, y - 1, x * 0.7f, y + 0.4f, x * 1.4f, y - 0.4f, Vg.Lighten(col, 0.4f), 1.2f);
        p.Stroke(0, 3, 0.8f, -14, 0.6f, -30.6f, L, 2.2f, 0.4f);
        p.Stroke(0, 2.6f, 0.8f, -14, 0.6f, -30, C(255, 248, 232), 1.2f, 0.4f);
    }

    private static void Berries(Vg v, uint col, uint leaf)
    {
        v.Stroke(0, -4, 1, -11, 6, -14.6f, L, 3, 0.7f);
        v.Stroke(0, -4, 1, -11, 6, -14.6f, Vg.Mix(leaf, C(146, 96, 60), 0.5f), 1.5f, 0.7f);
        MogPainter.Feather(v, new V2(1, -9), new V2(-11, -13), 3.6f, leaf, L, 1.1f, Vg.Darken(leaf, 0.3f));
        MogPainter.Feather(v, new V2(2, -10), new V2(12, -8.6f), 2.6f, Vg.Lighten(leaf, 0.16f), L, 1.1f, Vg.Darken(leaf, 0.2f));
        foreach (var (x, y, r) in stackalloc[] { (-6f, 1f, 6.4f), (6.4f, 0f, 6.2f), (0.4f, 8f, 6.6f) })
        {
            Orb(v, x, y, r, col);
            v.Soft(x + 1, y + 1.6f, r * 0.8f, r * 0.7f, Vg.Lighten(col, 0.7f), 0.16f);

            // La coronita de la baya.
            var c = v.At(new V2(x + (r * 0.24f), y + (r * 0.32f)), 0.2f);
            for (var i = 0; i < 5; i++)
            {
                var (s, co) = MathF.SinCos(i * MathF.Tau / 5);
                c.Tri((co * 0.9f) - (s * 0.6f), (s * 0.7f) + (co * 0.5f), (co * 0.9f) + (s * 0.6f), (s * 0.7f) - (co * 0.5f), co * 2.4f, s * 1.9f, Vg.Darken(col, 0.42f));
            }

            c.Circle(0, 0, 0.8f, Vg.Darken(col, 0.62f));
        }
    }

    // ---------------- Acabados ----------------

    /// <summary>Vetas de madera o de piedra que siguen la forma.</summary>
    private static void Grain(Vg v, uint col, float a, params ReadOnlySpan<float> q)
    {
        for (var i = 0; i + 5 < q.Length; i += 6)
            v.Stroke(q[i], q[i + 1], q[i + 2], q[i + 3], q[i + 4], q[i + 5], Vg.WithAlpha(col, a), 0.8f);
    }

    /// <summary>Salpicado de puntitos (poros, semillas, brillos).</summary>
    private static void Specks(Vg v, uint col, float a, float r, params ReadOnlySpan<float> xy)
    {
        for (var i = 0; i + 1 < xy.Length; i += 2)
            v.Circle(xy[i], xy[i + 1], r * (0.7f + (i % 3 * 0.2f)), Vg.WithAlpha(col, a));
    }

    /// <summary>Lo que va encima de cada tesoro para rematarlo.</summary>
    private static void Finish(Vg v, string id, float t)
    {
        switch (id)
        {
            case "tr_clover":
                for (var i = 0; i < 4; i++)
                {
                    var p = v.At(V2.Zero, (i * MathF.PI / 2) + 0.12f);
                    foreach (var s in stackalloc[] { -1f, 1f })
                    {
                        p.Stroke(0, -3.4f, s * 2, -5.4f, s * 4.6f, -5.6f, C(60, 126, 62, 150), 0.6f);
                        p.Stroke(0, -6, s * 1.6f, -8.4f, s * 4, -10, C(60, 126, 62, 150), 0.6f);
                    }

                    p.Soft(-3, -9.6f, 1.8f, 1.5f, W, 0.7f);
                    p.Soft(3, -4.4f, 2.6f, 2.6f, C(40, 90, 50), 0.35f);
                }

                Orb(v, 7.4f, 3.6f, 1.5f, C(196, 236, 255));
                break;
            case "tr_honey":
                v.Soft(-4, 9, 6, 3, C(255, 244, 180), 0.7f);
                v.Stroke(-8, 9, -9, 2, -7.4f, -4.6f, W, 1.4f);
                v.Line(-9, -7.6f, 9, -7.6f, C(150, 90, 50, 150), 0.9f);
                v.Soft(-5, -11.6f, 4, 1.6f, W, 0.8f);
                v.Circle(6.2f, -1.6f, 0.7f, W);
                Specks(v, C(255, 236, 160), 0.8f, 0.8f, 7, 5, 6.4f, 9, -7, 11, 7.6f, 1.6f);
                break;
            case "tr_sunstone":
                for (var i = 0; i < 8; i++)
                {
                    var p = v.At(V2.Zero, i * MathF.Tau / 8);
                    p.Tri(-2.4f, -9.4f, 0, -9.4f, 0, -13.6f, C(255, 250, 206, 220));
                    p.Circle(0, -8, 0.7f, C(255, 250, 206));
                }

                v.Arc(0, 0, 7.4f, 7.4f, 0, MathF.Tau, C(206, 112, 34, 150), 0.8f);
                break;
            case "tr_acorn":
                Grain(v, C(140, 80, 40), 0.55f, -3, 1, -4, 6, -1.4f, 11, 3, 1, 4.6f, 6, 1.4f, 11, 5.8f, 0, 6.6f, 4, 4.4f, 8);
                for (var r = 0; r < 2; r++)
                {
                    for (var i = -2; i <= 2; i++)
                        v.Arc((i * 3.4f) + (r * 1.7f), -8 + (r * -1.8f), 1.7f, 1.7f, 0.2f, MathF.PI - 0.2f, C(98, 60, 38), 0.8f);
                }

                v.Soft(-4.4f, -8.6f, 3.4f, 1.8f, C(255, 226, 180), 0.6f);
                v.Stroke(0, -11, 0, -13, 3, -15, C(166, 112, 70), 1.4f);
                break;
            case "tr_amber":
                v.Soft(2, 9, 6, 3, C(255, 240, 170), 0.85f);
                v.Stroke(9.4f, 1, 9, 7, 4.4f, 11, C(255, 230, 150), 1.1f);
                Specks(v, C(255, 246, 200), 0.85f, 0.7f, -5.6f, 5, 6.4f, -4, -3, 9, 7.4f, 4, 3.6f, -8);
                v.Soft(-4, -7, 3, 2, W, 0.8f);
                break;
            case "tr_fairylamp":
                foreach (var x in stackalloc[] { -5.4f, 5.4f })
                    v.Line(x, -6, x, 9, C(60, 110, 70), 1);
                v.Stroke(-6.6f, 6, -7.2f, 1, -6, -4, W, 1.4f);
                v.Line(-6, 10.4f, 5, 10.4f, C(190, 230, 160), 0.9f);
                v.Stroke(-6.6f, -6.4f, -4, -9.8f, -3, -10.4f, C(190, 230, 160), 1);
                MogPainter.Feather(v, new V2(6, -8.4f), new V2(12, -12), 1.7f, C(150, 210, 120), L, 0.9f, C(70, 140, 70));
                Specks(v, C(220, 255, 230), 0.9f, 0.8f, -3.6f, -2.6f, 4, 5.6f, -2.4f, 6.4f, 3.4f, -3);
                break;
            case "tr_shell":
                for (var i = 0; i < 3; i++)
                    v.Stroke(-9.6f + (i * 1.6f), -1 + (i * 3.2f), 0, -8 + (i * 4.6f), 9.6f - (i * 1.6f), -1 + (i * 3.2f), C(255, 236, 226, 150), 1.1f);
                v.Soft(-5, -6, 4, 3, W, 0.75f);
                v.Soft(6, 4, 4, 5, C(206, 90, 120), 0.35f);
                v.Line(-3.8f, 11.2f, 3, 11.2f, W, 0.9f);
                break;
            case "tr_pearl":
                for (var i = -3; i <= 3; i++)
                {
                    v.Stroke(i * 1.6f, -11.4f + (MathF.Abs(i) * 0.6f), i * 3, -11, i * 3.4f, -8 + (MathF.Abs(i) * 1.1f), C(110, 92, 150, 170), 0.8f);
                    v.Stroke(i * 1.4f, 12.6f, i * 2.8f, 11, i * 3.4f, 8.6f - (MathF.Abs(i) * 0.5f), C(90, 76, 126, 190), 0.8f);
                }

                v.Soft(-5, -5.6f, 4, 2.4f, C(255, 220, 240), 0.9f);
                v.Soft(5, -3, 3.4f, 2, C(190, 236, 250), 0.8f);
                v.Arc(0, 3.4f, 4.4f, 4.4f, 3.4f, 5, C(226, 206, 255), 0.9f);
                break;
            case "tr_bottle":
            {
                var b = v.At(V2.Zero, 0.62f);
                b.Soft(4, 6, 3, 7, C(80, 150, 160), 0.45f);
                b.Stroke(6, -1, 6.8f, 5, 5.6f, 11, C(236, 255, 250, 190), 0.9f);
                b.Line(-2.8f, 0, 2.8f, 0, C(150, 104, 70, 170), 0.7f);
                b.Line(-2.8f, 6.4f, 2, 6.4f, C(150, 104, 70, 170), 0.7f);
                b.Circle(0, 3.4f, 1.6f, C(226, 60, 72), L, 0.7f);
                b.Stroke(-2.6f, -9.6f, -2.8f, -7, -4.8f, -5, W, 1);
                b.Line(-3, -11.4f, 3, -11.4f, C(240, 255, 250), 1.1f);
                Specks(b, C(146, 94, 58), 1, 0.5f, -1, -15.6f, 1.2f, -14, 0.2f, -12.8f);
                break;
            }

            case "tr_crystal":
                v.Soft(-6, 10.4f, 5, 1.8f, W, 0.5f);
                Specks(v, C(110, 112, 124), 0.8f, 0.7f, -8, 12, 2, 12.6f, 7.4f, 11.6f, -3, 11);
                foreach (var x in stackalloc[] { -9.4f, 9.6f })
                    Shard(v, x, 13, 1.7f, 5.4f, C(190, 226, 255), x * 0.05f);
                break;
            case "tr_geode":
                Specks(v, C(96, 82, 82), 0.8f, 0.8f, -10.6f, 1, -8.6f, 8, 0, 11.6f, 9.6f, 7, 11, -2, 5, -10.6f, -6, -9.4f);
                v.Soft(-6, -9, 4, 2.4f, W, 0.6f);
                v.Outline(S(-9, 2, -6.4f, -6, 1, -9, 7.4f, -5.6f, 9, 2, 5, 8, -3, 9), C(255, 255, 255, 200), 0.8f);
                v.Soft(0, 1, 5, 4, C(226, 160, 255), 0.45f);
                break;
            case "tr_glowstone":
                v.Soft(0, 0, 6, 5, W, 0.8f);
                v.Stroke(-8, 3, -7.4f, -4.6f, -1, -8, W, 1.5f);
                v.Stroke(9, 2.6f, 7, 7.6f, 1, 9, C(206, 252, 255, 220), 1);
                for (var i = 0; i < 4; i++)
                {
                    var k = ((t * 0.4f) + (i * 0.25f)) % 1;
                    v.Circle(-9 + (i * 6), 4 - (k * 17), 1.1f * (1 - k), C(206, 255, 255));
                }

                break;
            case "tr_coin":
                Craft.Round(v, -1.3f, -0.6f, 1.3f, 5, 0.6f, C(106, 70, 34));
                v.Line(-5.4f, -2, 0, -6.6f, C(255, 232, 170), 0.9f);
                v.Line(-7, -1.2f, 0, -7.8f, C(120, 80, 40), 0.9f);
                v.Line(7, -1.2f, 0, -7.8f, C(120, 80, 40), 0.9f);
                Specks(v, C(106, 160, 126), 0.8f, 1, 9.6f, 3, 4, 9.4f, -9.6f, 2, -5, -8.6f);
                v.Line(-9, 5, -5.6f, 8, C(150, 106, 52), 0.7f);
                break;
            case "tr_idol":
                Grain(v, C(80, 82, 96), 0.7f, 5, -10, 3.6f, -8, 6, -5.6f, -7, 1, -5, 3, -6.4f, 7);
                Specks(v, C(110, 112, 126), 0.8f, 0.8f, -5, -9, 1, -9.4f, 6, 1, -6, 8, 3, 8.4f);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Soft(s * 3.4f, -3, 4, 4, C(120, 255, 240), 0.4f + (0.16f * MathF.Sin(t * 2)));
                    v.Arc(s * 10, 1, 1.3f, 1.6f, 0, 4.7f, C(80, 82, 96), 0.7f);
                }

                v.Line(-1, 1.6f, 1, 1.6f, C(80, 82, 96), 1.2f);
                Specks(v, C(170, 214, 120), 1, 0.9f, -7.6f, 9, -4, 9.4f, 5.4f, -10, 8, -9.6f);
                for (var i = -3; i <= 3; i++)
                    v.Line(i * 2.7f, 11, i * 2.7f, 12.6f, C(96, 98, 112), 0.7f);
                break;
            case "tr_skyshard":
                Shard(v, -8, 13, 2.4f, 9, C(140, 180, 255), -0.5f);
                Shard(v, 7.4f, 13, 2, 7, C(120, 160, 250), 0.6f);
                break;
            case "tr_dandelion":
                for (var i = 0; i < 9; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 9) + 0.2f);
                    v.Circle(cos * 5, -4 + (sin * 5), 1.3f, W, C(170, 150, 200), 0.5f);
                }

                v.Soft(-3, -8, 5, 4, W, 0.6f);
                for (var i = 0; i < 6; i++)
                    v.Circle(MathF.Cos(i) * 1.6f, -4 + (MathF.Sin(i) * 1.6f), 0.5f, C(190, 130, 50));
                MogPainter.Feather(v, new V2(-0.6f, 11), new V2(-8, 8), 1.9f, Leaf, L, 1, Vg.Darken(Leaf, 0.3f));
                for (var i = 0; i < 2; i++)
                {
                    var k = ((t * 0.16f) + (i * 0.5f)) % 1;
                    var (x, y) = (8 + (k * 7), -8 - (k * 6) + MathF.Sin((t * 2) + i));
                    v.Line(x, y, x - 1, y + 3, C(200, 190, 220, (int)(255 * (1 - k))), 0.6f);
                    v.Circle(x, y, 1.2f, C(255, 255, 255, (int)(255 * (1 - k))));
                }

                break;
            case "tr_kite":
            {
                var k = v.At(new V2(1, -2), 0.5f);
                k.Tri(0, -12, 0, -2, -8.2f, -2, C(255, 255, 255, 60));
                k.Tri(0, 10, 0, -2, 8.2f, -2, C(60, 30, 70, 46));
                Craft.Stitch(k, new V2(-7, -2.6f), new V2(-0.6f, -11), W, 1.8f);
                Craft.Stitch(k, new V2(7, -2.6f), new V2(0.6f, -11), W, 1.8f);
                k.Star(-3.2f, -4.6f, 1.8f, C(255, 236, 150));
                k.Heart(3, 1.6f, 1.6f, C(255, 170, 190));
                k.Circle(0, -2, 1.1f, Gold, L, 0.7f);
                k.Stroke(-6, -3.4f, -3, -6.6f, -1.2f, -9.6f, C(255, 255, 255, 170), 1);
                break;
            }

            case "tr_windchime":
                for (var i = 0; i < 5; i++)
                {
                    var p = v.At(new V2(-8 + (i * 4), -8), MathF.Sin((t * 2) + i) * 0.06f);
                    p.Line(-1.4f, 4.4f, 1.4f, 4.4f, C(90, 70, 80, 170), 0.6f);
                    p.Line(0.8f, 5, 0.8f, 9 + (i % 2 == 0 ? 5 : 1), C(60, 80, 110, 90), 0.7f);
                }

                foreach (var x in stackalloc[] { -8f, -4f, 0f, 4f, 8f })
                    v.Circle(x, -9, 0.7f, C(250, 206, 110), L, 0.4f);
                MogPainter.Feather(v, new V2(0, 9), new V2(1 + MathF.Sin(t * 2), 15.4f), 1.5f, C(250, 150, 170), L, 0.8f, W);
                break;
            case "tr_nectar":
                MogPainter.Blossom(v, 8, -9, 4.2f, C(196, 150, 246), Gold, L, t * 0.2f);
                break;
            case "tr_rainbowpetal":
                Grain(v, W, 0.6f, 0, 12, -5, 2, -5, -7, 0, 12, 0, 0, 0, -11, 0, 12, 5, 2, 5.4f, -6);
                v.Soft(-3, -7, 3.4f, 3, W, 0.7f);
                Orb(v, 3.4f, 5.4f, 1.6f, C(206, 240, 255));
                break;
            case "tr_oldmap":
                v.Circle(-7, -1.4f, 0, 0);
                foreach (var a in stackalloc[] { 0f, 1.57f, 3.14f, 4.71f })
                    v.At(new V2(6, 1.6f), a).Tri(-0.7f, 0, 0.7f, 0, 0, -2.6f, a is 0 ? C(206, 70, 60) : C(120, 80, 50));
                v.Tri(-6.6f, 6.2f, -2, 6.2f, -4, 3, C(120, 156, 96), L, 0.6f);
                break;
            case "tr_heartwood":
                v.Arc(-4.6f, 3.6f, 2, 1.6f, 0, 5, C(120, 72, 42), 0.7f);
                v.Soft(-6, -7, 3.4f, 2.4f, C(255, 226, 180), 0.75f);
                v.Soft(0, -0.4f, 7, 6, C(190, 255, 160), 0.6f);
                v.Soft(-1.4f, -2, 1.6f, 1.2f, W, 0.9f);
                foreach (var (x, y) in stackalloc[] { (9f, 5f), (7f, 8f), (-10.4f, 3f) })
                    v.Circle(x, y, 1.1f, C(140, 200, 100), L, 0.5f);
                break;
            case "tr_lilypad":
                for (var i = 0; i < 6; i++)
                    v.Stroke(-9 + (i * 3.6f), 7 + (i % 2 * 2), -8 + (i * 3.4f), 9 + (i % 2), -9.6f + (i * 3.8f), 10.6f - (i % 2), C(70, 140, 70, 130), 0.6f);
                v.Stroke(-12, 5, -11, 9.4f, -3, 11.6f, C(206, 244, 170), 1);
                Orb(v, 8, 6, 1.7f, C(196, 236, 255));
                Orb(v, 5, 9.4f, 1.1f, C(196, 236, 255));
                break;
            case "tr_froggem":
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Circle((s * 6) - 0.5f, -6.9f, 0.6f, W);
                    v.Soft((s * 6.4f) - 1, -9, 2.4f, 1.2f, C(220, 255, 190), 0.8f);
                    v.Fan(new V2(s * 9, 11), S(s * 6, 10, s * 10, 9, s * 13, 12, s * 9, 13), C(104, 184, 96), L, 1.1f);
                }

                Specks(v, C(76, 150, 78), 0.7f, 1.1f, -9, -0.6f, 9.4f, 0, -5, -3.4f, 4.4f, -3, 0, -3.8f);
                v.Soft(-5, 0, 4, 2, C(226, 255, 196), 0.6f);
                Specks(v, C(60, 110, 60), 1, 0.5f, -1, 1.4f, 1, 1.4f);
                break;
            case "tr_mushkingcrown":
                v.Soft(0, 8, 9, 3, C(255, 220, 206), 0.4f);
                break;
            case "tr_sandglass":
                v.Soft(4, 7, 2.6f, 3, C(206, 146, 66), 0.6f);
                Specks(v, C(196, 140, 66), 0.9f, 0.5f, -3, 8, 0, 6.6f, 2.4f, 8.4f, -1, 9, 4, 8.8f, -2, -4, 1.4f, -4.4f);
                v.Stroke(-5.8f, 8.6f, -5.4f, 5.6f, -2.6f, 2.6f, C(255, 255, 255, 220), 1);
                v.Soft(4, -7.4f, 1.6f, 2.4f, W, 0.6f);
                foreach (var x in stackalloc[] { -8.8f, 8.8f })
                {
                    v.Line(x - 0.4f, -9, x - 0.4f, 9, C(226, 164, 112), 0.6f);
                    foreach (var y in stackalloc[] { -6f, 0f, 6f })
                        Orb(v, x, y, 1.5f, C(190, 120, 72));
                }

                foreach (var y in stackalloc[] { -12.4f, 12.4f })
                    Orb(v, 0, y, 1.3f, Gold);
                break;
            case "tr_cactusfruit":
                v.Soft(4, 7, 4, 5, C(150, 30, 86), 0.45f);
                v.Soft(-3.4f, -4, 3, 3, C(255, 206, 220), 0.8f);
                Specks(v, C(255, 240, 200), 1, 0.7f, -4, -2, 3, -3.4f, 0, 3, -5, 6, 5.4f, 4.6f, 1, 9);
                break;
            case "tr_sunscarab":
                v.Soft(-3.4f, 0.4f, 2.6f, 3.4f, W, 0.75f);
                v.Soft(4, 8, 4, 4, C(110, 90, 210), 0.55f);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Stroke(s * 2, 1, s * 3.4f, 6, s * 1.8f, 11.4f, C(150, 236, 226, 170), 0.8f);
                    v.Stroke(s * 5.4f, 1, s * 7, 6, s * 4.6f, 10.6f, C(30, 84, 110, 170), 0.8f);
                    v.Circle(s * 3, -4.8f, 0.8f, C(150, 90, 30));
                    MogPainter.Horn(v, new V2(s * 2.4f, -7), new V2(s * 7, -8), new V2(s * 5.4f, -14.6f), new V2(s * 5, -10), new V2(s * 3, -9), Gold, L, 0.9f);
                }

                v.Stroke(-5, -5.4f, 0, -7, 4, -6, C(255, 250, 214), 0.9f);
                break;
            case "tr_coral":
                Specks(v, C(255, 220, 206), 0.95f, 0.8f, 0, -7, -0.6f, -3, -0.4f, 1, 0.4f, 9, -5, 3, -8, -1.4f, 5, 1.4f, 8.4f, -3, -10, 1.4f, 10, 1.6f, 2.6f, -7.6f);
                foreach (var (x, y) in stackalloc[] { (0f, -11f), (-9f, -6f), (9.4f, -7f), (-13f, -1f), (13f, 0f), (4f, -12f) })
                    v.Soft(x - 0.4f, y - 0.6f, 1.5f, 1.3f, C(255, 240, 230), 0.95f);
                Specks(v, C(196, 160, 104), 0.9f, 0.6f, -5, 13, -1, 12.4f, 3, 13.6f, 6, 13);
                break;
            case "tr_seastar":
                v.Soft(-3, -4, 4, 3, C(255, 236, 190), 0.6f);
                for (var i = 0; i < 5; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 5) - (MathF.PI / 2));
                    foreach (var s in stackalloc[] { -1f, 1f })
                    {
                        for (var k = 0; k < 3; k++)
                            v.Circle((cos * (5.4f + (k * 2.4f))) - (sin * s * (2.4f - (k * 0.6f))), (sin * (5.4f + (k * 2.4f))) + (cos * s * (2.4f - (k * 0.6f))), 0.55f, C(206, 96, 40, 190));
                    }
                }

                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Circle((s * 1.8f) - 0.3f, -0.3f, 0.35f, W);
                    v.Ellipse(s * 3.6f, 1.4f, 1.2f, 0.7f, C(255, 110, 100, 170));
                }

                break;
            case "tr_mermaidcomb":
                v.Stroke(-10.6f, -4.4f, -5, -5.4f, 0, -10.4f, C(226, 255, 250), 1.2f);
                v.Stroke(-12, 0.4f, 0, 1.8f, 12, 0.4f, C(60, 150, 150), 0.9f);
                for (var i = 0; i < 8; i++)
                    v.Line(-11 + (i * 3), 2, -11 + (i * 3), 10, C(214, 255, 248), 0.5f);
                foreach (var s in stackalloc[] { -1f, 1f })
                    v.Arc(s * 4, -4.4f, 1.8f, 1.6f, 0.4f, 5.4f, C(50, 140, 142), 0.8f);
                break;
            case "tr_ore":
                v.Poly([new(-8.4f, -4.4f), new(-2, -9), new(6.4f, -7.2f), new(-1.6f, 0.4f)], C(196, 190, 206, 150));
                v.Poly([new(7.6f, -7), new(12.4f, 1), new(8.8f, 10.2f), new(-1.4f, 1)], C(70, 64, 80, 90));
                Specks(v, C(90, 84, 100), 0.8f, 0.7f, -10, 3, -6, -2.6f, 0, 11, 10, 6, 9, -1, -4, 10.6f);
                break;
            case "tr_minerlamp":
                v.Stroke(-6, 5, -6.4f, 0, -5.6f, -4, W, 1.2f);
                v.Line(-7, -8, 5, -8, C(255, 176, 146), 1);
                v.Line(-7.6f, 9.2f, 6, 9.2f, C(255, 176, 146), 1);
                for (var i = -2; i <= 2; i++)
                    v.Circle(i * 3.4f, 11.6f, 0.7f, C(250, 206, 110), L, 0.4f);
                Orb(v, 9.8f, 10.6f, 1.6f, Gold);
                break;
            case "tr_goldnugget":
                v.Soft(5, 6, 6, 5, C(190, 112, 30), 0.5f);
                Specks(v, C(196, 130, 40), 0.8f, 0.8f, -6, 2, -1, -2, 6, -3, 9.4f, 6, -8, 7, 2, 9.4f);
                v.Soft(-6, -2, 3, 2, W, 0.8f);
                v.Stroke(12, 4, 9, 9.6f, 1, 11.4f, C(255, 240, 170), 1);
                break;
            case "tr_date":
                foreach (var (x, y, a) in stackalloc[] { (-7f, 4f, 0.24f), (7f, 4f, -0.24f), (0f, 6f, 0f) })
                {
                    var p = v.At(new V2(x, y), a);
                    Grain(p, C(90, 44, 28), 0.7f, -1, -6, -0.4f, 0, -0.8f, 6, 3.4f, -3, 4, 1, 2.6f, 5, -3.6f, -1, -4, 2, -2.8f, 5);
                    p.Soft(-2, -3, 1.4f, 2.4f, C(255, 214, 160), 0.8f);
                    p.Ellipse(0, -7.4f, 2, 1.1f, C(150, 190, 90), L, 0.7f);
                }

                break;
            case "tr_oasiswater":
                v.Stroke(7.6f, -5.4f, 7, -7.6f, 8.6f, -10.6f, W, 1.1f);
                break;
            case "tr_coconut":
                for (var i = 0; i < 9; i++)
                    v.Stroke(-10 + (i * 1.7f), 4 - (i % 3 * 3), -9.6f + (i * 1.8f), 1 - (i % 3 * 3), -9 + (i * 1.7f), -2 - (i % 3 * 2.4f), C(206, 156, 112, 150), 0.6f);
                v.Soft(4, 5, 4, 2, W, 0.9f);
                v.Arc(5, 6, 7.6f, 5.6f, 0.2f, 2.9f, C(196, 146, 104), 0.9f);
                foreach (var (x, y) in stackalloc[] { (-5.3f, -5.4f), (-1.7f, -6.4f), (-3.3f, -2.8f) })
                    v.Circle(x, y, 0.4f, C(220, 180, 150));
                break;
            case "tr_pirategold":
                v.Soft(-2, -4, 2.6f, 1.6f, W, 0.9f);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Line(s * 7.6f, 7.6f, s * 3.4f, 4.6f, C(150, 100, 40), 1.6f);
                    v.Line(s * 1.6f, 3.4f, s * 1.6f, 5.6f, L, 0.7f);
                }

                break;
            case "tr_treasuremap":
                v.Soft(-3, -1, 4, 3, C(206, 236, 160), 0.6f);
                foreach (var x in stackalloc[] { -5.4f, -3.4f })
                {
                    v.Line(x, 5.4f, x, 3.6f, C(120, 80, 50), 0.7f);
                    v.Circle(x, 3, 1.2f, C(104, 170, 84), C(70, 110, 60), 0.5f);
                }

                v.Stroke(-9, 7.4f, -6, 6, -3, 7.6f, C(110, 170, 210), 0.9f);
                v.Stroke(4, 7.6f, 6.6f, 6.2f, 9, 7.6f, C(110, 170, 210), 0.9f);
                v.Arc(0, 11, 2.2f, 2.2f, 0, MathF.Tau, C(140, 26, 44), 0.6f);
                v.Star(0, 11, 1.7f, C(250, 150, 150));
                break;
            case "tr_incense":
                v.Stroke(-7.6f, 6, 0, 9, 7.6f, 6, C(120, 80, 36), 0.9f, 0.6f);
                v.Soft(-4.6f, 7, 2.6f, 2, C(255, 232, 170), 0.85f);
                for (var i = -2; i <= 2; i++)
                    v.Circle(i * 2.7f, 9.4f - (MathF.Abs(i) * 0.5f), 0.7f, C(255, 230, 150), C(120, 80, 36), 0.4f);
                foreach (var (x, a) in stackalloc[] { (-3f, -0.18f), (0f, 0f), (3f, 0.18f) })
                    v.Soft(x + (a * 40), -6, 3, 3, C(255, 150, 60), 0.7f + (0.2f * MathF.Sin((t * 4) + x)));
                break;
            case "tr_goldenmask":
                v.Soft(-5, -9, 4, 3, W, 0.8f);
                v.Soft(6, 6, 4, 5, C(180, 104, 30), 0.45f);
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    v.Circle(s * 4.6f, -1.6f, 0.8f, C(255, 246, 200));
                    v.Stroke(s * 3, 5, s * 6, 7.4f, s * 5, 10, C(176, 110, 36), 0.8f);
                    for (var i = 0; i < 3; i++)
                        v.Circle(s * (9 - (i * 0.5f)), -8 + (i * 2.6f), 0.6f, C(176, 110, 36));
                }

                v.Stroke(-6, 11, 0, 14.4f, 6, 11, C(255, 240, 170), 0.9f);
                break;
            case "tr_sunorb":
                v.Soft(-3, -6, 4, 2.6f, W, 0.6f);
                v.Line(-5, 12.6f, 5, 12.6f, C(176, 110, 40), 0.9f);
                foreach (var x in stackalloc[] { -4f, 0f, 4f })
                    Orb(v, x, 11, 0.9f, C(226, 80, 80));
                break;
            case "tr_bogpearl":
                v.Soft(4, 5, 6, 5, C(110, 220, 206), 0.4f);
                v.Soft(-5, 4, 4, 4, C(206, 130, 236), 0.4f);
                break;
            case "tr_witchbrew":
                v.Circle(-3, 6, 0.6f, C(146, 92, 190));
                v.Circle(3, 6, 0.6f, C(146, 92, 190));
                break;
            case "tr_shadowstone":
                v.Soft(0, 2, 7, 6, C(226, 120, 255), 0.4f + (0.14f * MathF.Sin(t * 2.4f)));
                v.Circle(-1.4f, 0.8f, 0.7f, W);
                v.Line(-6, -6, 0, -11.4f, C(230, 206, 255, 200), 0.8f);
                break;
            case "tr_prism":
                v.Poly([new(-0.6f, -10.6f), new(9.2f, 9.4f), new(1.8f, 9.4f)], C(150, 190, 236, 140));
                v.Soft(-4, 5, 4, 4, W, 0.7f);
                for (var i = 0; i < 4; i++)
                    v.Line(-3 + (i * 0.6f), 2 + i, 5.6f, 2.4f + (i * 1.5f), Vg.Hsv(i * 0.2f, 0.5f, 1, 150), 0.9f);
                v.Line(-1.6f, -9.4f, -9.8f, 8.2f, W, 0.9f);
                break;
            case "tr_starcrystal":
                for (var i = 0; i < 5; i++)
                {
                    var p = v.At(V2.Zero, i * MathF.Tau / 5);
                    p.Tri(0.2f, -1.4f, 3.8f, -5.6f, 0.2f, -13, C(206, 130, 40, 110));
                    p.Tri(-2.8f, -6, 0, -12, 0, -6, C(255, 255, 255, 130));
                }

                v.Soft(0, 0, 5, 5, W, 0.85f);
                break;
            case "tr_heartcrystal":
                v.Poly([new(3.4f, -2), new(10, -7), new(5, -10), new(0, -5.4f)], C(255, 150, 186, 170));
                v.Tri(-3.4f, -2, 3.4f, -2, 0, 11.4f, C(255, 110, 160, 160));
                v.Soft(-6, -7, 3.4f, 2.4f, W, 0.9f);
                v.Line(-3.4f, -2, 0, 11, C(255, 214, 230, 190), 0.7f);
                v.Line(3.4f, -2, 0, 11, C(160, 30, 86, 150), 0.7f);
                break;
            case "tr_frostberry":
                foreach (var (x, y) in stackalloc[] { (-7f, -4.4f), (6f, -5.4f), (0f, 2.6f) })
                {
                    v.Fan(new V2(x, y), S(x - 4.4f, y + 0.6f, x - 2, y - 1.4f, x + 2, y - 1.4f, x + 4.4f, y + 0.8f, x + 2, y + 1.7f, x, y + 0.9f, x - 2, y + 1.9f), W, C(170, 200, 236), 0.6f);
                    v.Soft(x + 1, y + 1, 2.4f, 0.9f, C(176, 206, 244), 0.6f);
                }

                break;
            case "tr_mammothtusk":
                v.Soft(2, 0, 7, 3, W, 0.5f);
                Grain(v, C(196, 156, 104), 0.7f, -4, 8, 4, 7, 10, -4, -5, 3, 1, 3, 6, -2);
                for (var i = 0; i < 3; i++)
                    Orb(v, -12 + (i * 2.4f), 6 - (i * 3.6f), 0.9f, C(255, 232, 150));
                break;
            case "tr_eternalice":
                v.Poly([new(0.6f, 0), new(10.2f, -5.4f), new(10.2f, 5.6f), new(0.6f, 11.6f)], C(96, 170, 226, 110));
                v.Line(-9, -5.6f, -9, 4.4f, W, 1);
                v.Line(-8, -7, -1, -11, W, 1);
                Specks(v, W, 0.8f, 0.7f, -6, 6, 5, 7, 7.4f, 0, -5, -4, 3, -7.4f);
                v.Soft(-4, -7, 4, 2, W, 0.8f);
                break;
            case "tr_obsidian":
                v.Soft(4, 11, 6, 3, C(255, 120, 60), 0.55f);
                v.Line(-7.4f, -4.4f, -10, 5.6f, C(190, 180, 220, 170), 0.8f);
                v.Line(0, 5, 3.4f, 4.4f, C(255, 170, 90), 0.8f);
                v.Soft(-4, -6, 3, 3, W, 0.5f);
                break;
            case "tr_firepepper":
                v.Soft(-5, -4, 2.6f, 3, W, 0.7f);
                v.Soft(4, 9, 5, 3, C(140, 16, 40), 0.45f);
                v.Stroke(0, -2, 3, 4, 10, 9.6f, C(255, 150, 90), 1);
                break;
            case "tr_banner":
                v.Line(-9, -13.8f, 9, -13.8f, C(214, 158, 112), 0.8f);
                foreach (var s in stackalloc[] { -1f, 1f })
                    Orb(v, s * 13.6f, -13, 2, Gold);
                v.Soft(-5, 1, 2.6f, 7, C(236, 130, 140), 0.45f);
                v.Soft(4, 2, 2.6f, 6, C(90, 20, 44), 0.45f);
                foreach (var (x, y) in stackalloc[] { (6f, 2.4f), (4f, 10f), (0.6f, 5.4f), (-3f, 13f), (-5f, 6f), (-9.6f, 9f) })
                    v.Circle(x, y, 0.8f, Gold, L, 0.5f);
                v.Line(-3.2f, -10, 3.2f, -10, C(255, 246, 206), 0.9f);
                break;
            case "tr_knightcrest":
                v.Soft(-4, -5, 3.4f, 3, C(170, 214, 255), 0.7f);
                v.Soft(5, 4, 3, 4, C(26, 50, 110), 0.5f);
                v.Stroke(-10, 0, -10.6f, -6, -9.6f, -10, W, 1);
                foreach (var (x, y) in stackalloc[] { (-9.8f, -8.6f), (9.8f, -8.6f), (0f, -11.6f), (-8.4f, 5f), (8.4f, 5f), (0f, 12.4f) })
                    v.Circle(x, y, 0.9f, C(236, 238, 246), C(96, 98, 112), 0.5f);
                foreach (var (x, y) in stackalloc[] { (-4.4f, 1.6f), (4.4f, 1.6f), (-4.4f, -6f), (4.4f, -6f) })
                    v.Star(x, y, 1.4f, C(255, 236, 160));
                break;
            case "tr_royalsceptre":
            {
                var r = v.At(V2.Zero, 0.6f);
                for (var i = 0; i < 4; i++)
                    r.Stroke(-1.6f, 2.8f + (i * 1.1f), 0, 3.6f + (i * 1.1f), 1.6f, 2.6f + (i * 1.1f), C(176, 112, 36), 0.6f, 0.6f);
                r.Soft(0, -11, 8, 8, C(190, 140, 255), 0.4f);
                r.Star(0, -11, 2, C(236, 220, 255));
                Orb(r, 0, 16.6f, 2, C(232, 76, 92));
                break;
            }

            case "tr_cloudcotton":
                foreach (var (x, y, w) in stackalloc[] { (-7f, 0f, 3f), (6f, 0f, 3f), (0f, -6f, 3.6f), (0f, 4f, 3f) })
                {
                    v.Stroke(x - w, y + 1, x, y + w, x + w, y + 0.6f, C(176, 198, 232, 200), 0.9f);
                    v.Soft(x - 1, y - 2, w, w * 0.7f, W, 1);
                }

                break;
            case "tr_skyapple":
                v.Soft(5, 8, 4, 4, C(40, 90, 190), 0.45f);
                v.Soft(-6, -3, 3, 4, W, 0.7f);
                v.Fan(new V2(0, -7), S(-3, -7.4f, 0, -5.8f, 3, -7.4f, 0, -8.6f), C(66, 120, 200));
                v.Star(6, -2, 1.6f, C(255, 250, 206));
                v.Star(-3, 0.6f, 1.1f, C(255, 250, 206));
                v.Stroke(0, -7, 0, -11, 2, -14, C(166, 112, 70), 1.4f, 0.7f);
                break;
            case "tr_windharp":
                v.Stroke(-9.6f, 10, -10.6f, -4, -8.8f, -12, C(255, 250, 214), 1);
                v.Stroke(-7, -13, 1, -9, 9, -11.6f, C(255, 250, 214), 1);
                v.Stroke(-6, 10, 5, 4.6f, 9.4f, -8, C(176, 112, 36), 0.9f);
                v.Arc(-9, 12, 2, 1.8f, 0, 5, C(176, 112, 36), 0.9f);
                MogPainter.Feather(v, new V2(-8, -13), new V2(-14, -15.4f), 1.7f, W, L, 0.9f, C(170, 200, 230));
                Specks(v, C(150, 210, 246), 1, 0.8f, -9.4f, 4, -9.6f, -2, -9, 8);
                break;
            case "tr_ember":
                v.Soft(0, 9, 8, 4, C(255, 130, 50), 0.6f + (0.2f * MathF.Sin(t * 3)));
                v.Poly([new(-11, 8.6f), new(-6.8f, 3.8f), new(-1, 5.4f), new(-6, 9)], C(170, 140, 146, 110));
                for (var i = 0; i < 4; i++)
                {
                    var k = ((t * 0.5f) + (i * 0.25f)) % 1;
                    v.Circle(-7 + (i * 5) + MathF.Sin((t * 3) + i), 2 - (k * 16), 1.1f * (1 - k), C(255, 220, 110));
                }

                break;
            case "tr_dragonscale":
                v.Soft(4, 5, 4, 6, C(96, 20, 50), 0.5f);
                v.Soft(-4, -7, 3.4f, 3, W, 0.7f);
                Grain(v, C(255, 190, 150), 0.6f, 0, 11, -5, 4, -7, -4, 0, 11, 5, 4, 7, -4);
                v.Stroke(9.4f, -3, 8, 5, 1.4f, 12.4f, C(255, 170, 110), 1.1f);
                break;
            case "tr_dragonegg":
                foreach (var (x, y, r) in stackalloc[] { (-4f, -4f, 2.4f), (4.4f, -1.4f, 2f), (-3.6f, 5.4f, 2f), (3.4f, 7f, 2.6f), (0.6f, -8.4f, 1.6f) })
                    v.Soft(x - (r * 0.3f), y - (r * 0.3f), r * 0.5f, r * 0.4f, W, 0.9f);
                v.Soft(5, 7, 4, 5, C(50, 120, 90), 0.4f);
                v.Soft(-4, -7, 2.6f, 3, W, 0.75f);
                Specks(v, C(76, 150, 104), 0.7f, 0.7f, -6.6f, 1, 0, 1, 6.6f, 3, 0, 10.6f, -1, -5, 7, -5, -7, 8);
                break;
            case "tr_snowcrown":
                foreach (var (x, h) in stackalloc[] { (-7f, 3f), (-1f, 3.6f), (6.6f, 3f) })
                    v.Tri(x - 1, 10, x + 1, 10, x, 10 + h, C(206, 236, 255), C(130, 170, 220), 0.6f);
                break;
            case "tr_auroraveil":
                v.Line(-12, -13.2f, 12, -13.2f, W, 0.9f);
                foreach (var s in stackalloc[] { -1f, 1f })
                    Orb(v, s * 14, -12.4f, 1.8f, C(196, 210, 250));
                Specks(v, W, 0.9f, 0.8f, -9, -4, -4, 3, 1, -6, 6, 5, 10, -3, -7, 8, 3, 10);
                break;
            case "tr_skythrone":
                Craft.Tufted(v, -4.4f, -6.6f, 4.4f, 1.6f, 3, 2, C(246, 206, 236), C(250, 206, 110));
                v.Stroke(-7.6f, -2, -8, -7.6f, -3.6f, -11, C(220, 206, 255), 1.1f);
                foreach (var s in stackalloc[] { -1f, 1f })
                    Orb(v, s * 10.4f, -3.6f, 1.9f, C(255, 226, 130));
                v.Line(-7, 3.4f, 4, 3.4f, W, 0.9f);
                foreach (var x in stackalloc[] { -9f, -2.6f, 4f, 10f })
                    v.Soft(x - 1, 9.6f, 2.4f, 1.6f, W, 1);
                break;
            case "tr_stardust":
                v.Soft(-5, 1.4f, 3, 3.4f, C(206, 196, 255), 0.75f);
                v.Soft(6, 9, 4, 4, C(50, 40, 120), 0.5f);
                Grain(v, C(66, 54, 136), 0.75f, -3, -3, -4, 1, -6, 3, 0, -3, 0.4f, 0, 0, 1.4f, 3, -3, 4, 1, 6, 3);
                v.Stroke(4.4f, -4, 9, -3, 9.6f, 1.4f, Gold, 1.3f, 0.5f);
                Orb(v, 9.6f, 2, 1.3f, Gold);
                break;
            case "tr_cometcake":
                for (var i = 0; i < 4; i++)
                    v.Star(-7 + (i * 4.6f), 4.4f - (i % 2), 1.1f, C(255, 246, 190));
                v.Stroke(-8.4f, 9.6f, -8.8f, 4, -8.4f, 1.6f, C(214, 226, 255), 1.1f);
                v.Soft(6, 8, 3, 4, C(50, 70, 160), 0.45f);
                v.Soft(-4, -3.4f, 4, 1.4f, W, 1);
                Specks(v, C(250, 130, 150), 1, 0.7f, -6, -1.4f, -1, -2.4f, 5, -0.6f, 7.6f, -1.6f);
                foreach (var x in stackalloc[] { -9f, -4.6f, 0f, 4.6f, 9f })
                    v.Circle(x, 10.6f, 1.3f, W, C(150, 170, 220), 0.6f);
                break;
            case "tr_fallenstar":
                v.Soft(-3, -6, 4, 3, W, 0.75f);
                v.Soft(4, 8, 4, 3, C(214, 120, 30), 0.4f);
                Specks(v, C(226, 146, 40), 0.7f, 0.6f, -7, -2, 7, -3, -4, 8, 1, 9, 0, -9);
                break;
        }
    }
}
