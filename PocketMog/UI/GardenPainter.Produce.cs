using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las cosechas (37, cada una con su dibujo) y los sobres de semillas.</summary>
public static partial class GardenPainter
{
    // ---------------- Piezas ----------------

    /// <summary>Forma blanda con volumen: contorno suavizado, sombra abajo a la derecha y color encima.</summary>
    internal static void Skin(Vg v, uint col, float thick, params Vector2[] pts)
    {
        var mid = Vector2.Zero;
        foreach (var p in pts)
            mid += p;
        mid /= pts.Length;
        MogPainter.Solid(v, mid, Craft.Soft(pts), col, Vg.Darken(col, 0.2f), L, thick, 0.89f, -0.4f, -0.5f);
    }

    internal static void Gloss(Vg v, float x, float y, float rx, float ry, uint col = 0)
        => v.Ellipse(x, y, rx, ry, col == 0 ? Vg.Col(255, 255, 255, 190) : col);

    /// <summary>Hoja de helecho: un tallo con pares de hojitas (zanahoria, hierbas).</summary>
    private static void Frond(Vg v, float x, float y, float len, float angle, uint col, int pairs = 4)
    {
        var (s, c) = MathF.SinCos(angle);
        var tip = new Vector2(x + (c * len), y + (s * len));
        v.Line(x, y, tip.X, tip.Y, L, 1.8f);
        for (var i = 1; i <= pairs; i++)
        {
            var k = i / (pairs + 0.4f);
            var p = new Vector2(x + (c * len * k), y + (s * len * k));
            var r = len * 0.36f * (1.15f - (k * 0.6f));
            foreach (var side in new[] { -1, 1 })
            {
                var (s2, c2) = MathF.SinCos(angle + (side * 0.85f));
                MogPainter.Feather(v, p, p + new Vector2(c2 * r, s2 * r), r * 0.3f, side < 0 ? col : Vg.Darken(col, 0.1f), Vg.Mix(L, col, 0.25f), 0.7f);
            }
        }

        MogPainter.Feather(v, new Vector2(x + (c * len * 0.8f), y + (s * len * 0.8f)), tip + new Vector2(c * len * 0.12f, s * len * 0.12f), len * 0.09f, Vg.Lighten(col, 0.14f), Vg.Mix(L, col, 0.25f), 0.7f);
        v.Line(x, y, tip.X, tip.Y, Vg.Darken(col, 0.16f), 0.8f);
    }

    /// <summary>Penacho de hojas anchas con tallo (rábanos, nabos, remolachas).</summary>
    internal static void TopLeaves(Vg v, float x, float y, float len, uint leaf, uint stalk, int n = 3, float spread = 0.5f)
    {
        for (var i = 0; i < n; i++)
        {
            var k = n == 1 ? 0 : ((i * 2f / (n - 1)) - 1);
            var a = (-MathF.PI / 2) + (k * spread);
            var (s, c) = MathF.SinCos(a);
            var r = len * (1 - (MathF.Abs(k) * 0.16f));
            v.Line(x + k, y, x + (c * r * 0.5f), y + (s * r * 0.5f), L, 2.4f);
            v.Line(x + k, y, x + (c * r * 0.5f), y + (s * r * 0.5f), stalk, 1.3f);
            MogPainter.Feather(v, new Vector2(x + (c * r * 0.34f), y + (s * r * 0.34f)), new Vector2(x + (c * r), y + (s * r)), len * 0.2f, i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.14f), L, 0.9f, Vg.Mix(stalk, Vg.Darken(leaf, 0.2f), 0.4f));
        }
    }

    /// <summary>Rabito con hojita de una fruta.</summary>
    internal static void Stem(Vg v, float x, float y, uint leaf, float k = 1)
    {
        v.Curve(x, y, x, y - (3 * k), x + (1.4f * k), y - (4.6f * k), L, 2.6f * k);
        v.Curve(x, y, x, y - (3 * k), x + (1.4f * k), y - (4.6f * k), Vg.Col(150, 102, 66), 1.3f * k);
        Sprig(v, x + (0.6f * k), y - (2.6f * k), 8.4f * k, -0.4f, leaf);
    }

    /// <summary>Estrellita de hojas de encima de un tomate o una fresa.</summary>
    internal static void Calyx(Vg v, float x, float y, float r, uint leaf, int n = 5, float flat = 0.62f)
    {
        for (var i = 0; i < n; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / n) - (MathF.PI / 2) + 0.3f);
            MogPainter.Feather(v, new Vector2(x, y), new Vector2(x + (c * r), y + (s * r * flat)), r * 0.24f, i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.14f), L, 0.8f);
        }

        v.Curve(x, y, x - 0.3f, y - (r * 0.5f), x + (r * 0.24f), y - (r * 0.86f), L, r * 0.34f);
        v.Curve(x, y, x - 0.3f, y - (r * 0.5f), x + (r * 0.24f), y - (r * 0.86f), Vg.Darken(leaf, 0.1f), r * 0.17f);
    }

    /// <summary>Raicillas de un bulbo.</summary>
    private static void Rootlets(Vg v, float x, float y, uint col)
    {
        for (var i = -2; i <= 2; i++)
            v.Curve(x + (i * 0.9f), y, x + (i * 1.3f), y + 1.6f, x + (i * 1.9f), y + 3 - (MathF.Abs(i) * 0.4f), Vg.Mix(L, col, 0.45f), 0.9f);
    }

    /// <summary>Calabaza de gajos con su rabo; también sirve para la dorada.</summary>
    private static void Pumpkin(Vg v, float x, float y, float r, uint col, uint leaf)
    {
        v.Ellipse(x, y, r * 1.12f, r * 0.86f, L);
        foreach (var (dx, w, d) in new[] { (-0.72f, 0.36f, 0.2f), (0.72f, 0.36f, 0.26f), (-0.38f, 0.42f, 0.08f), (0.38f, 0.42f, 0.14f), (0f, 0.42f, 0f) })
        {
            var c = Vg.Darken(col, d);
            v.Ellipse(x + (dx * r), y, w * r, r * (0.82f - (MathF.Abs(dx) * 0.16f)), Vg.Darken(c, 0.12f), Vg.Mix(L, col, 0.28f), r * 0.08f);
            v.Ellipse(x + (dx * r) - (r * 0.05f), y - (r * 0.07f), w * r * 0.74f, r * (0.68f - (MathF.Abs(dx) * 0.16f)), c);
        }

        Gloss(v, x - (r * 0.5f), y - (r * 0.36f), r * 0.12f, r * 0.2f, Vg.WithAlpha(Vg.Lighten(col, 0.75f), 0.85f));
        Gloss(v, x - (r * 0.08f), y - (r * 0.46f), r * 0.12f, r * 0.14f, Vg.WithAlpha(Vg.Lighten(col, 0.75f), 0.85f));
        v.Curve(x, y - (r * 0.72f), x - (r * 0.02f), y - (r * 1.04f), x + (r * 0.24f), y - (r * 1.16f), L, r * 0.36f);
        v.Curve(x, y - (r * 0.72f), x - (r * 0.02f), y - (r * 1.04f), x + (r * 0.24f), y - (r * 1.16f), Vg.Col(140, 160, 84), r * 0.2f);
        Sprig(v, x - (r * 0.1f), y - (r * 0.74f), r * 0.66f, -2.7f, leaf);
        v.Curve(x + (r * 0.14f), y - (r * 0.8f), x + (r * 0.7f), y - (r * 1.2f), x + (r * 0.76f), y - (r * 0.8f), Vg.Darken(leaf, 0.1f), r * 0.07f);
    }

    /// <summary>Seta con laminillas; <paramref name="spots"/> = motas del sombrero (0 círculos, 1 estrellas).</summary>
    internal static void Shroom(Vg v, float x, float y, float h, float w, uint cap, int spots, bool face)
    {
        Skin(v, Vg.Col(252, 242, 222), 1.1f, new(x - (w * 0.3f), y), new(x - (w * 0.24f), y - (h * 0.5f)), new(x - (w * 0.2f), y - h), new(x + (w * 0.2f), y - h), new(x + (w * 0.24f), y - (h * 0.5f)), new(x + (w * 0.3f), y), new(x, y + (h * 0.08f)));
        v.Ellipse(x, y - h, w, w * 0.26f, Vg.Lighten(cap, 0.6f), L, 1.1f);
        for (var i = -3; i <= 3; i++)
            v.Line(x + (i * w * 0.09f), y - h - (w * 0.06f), x + (i * w * 0.25f), y - h + (w * 0.18f), Vg.Mix(cap, Vg.Col(255, 240, 220), 0.3f), 0.7f);
        Span<Vector2> top = stackalloc Vector2[15];
        for (var i = 0; i < 15; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI + (i * MathF.PI / 14));
            top[i] = new Vector2(x + (c * w), y - h + (s * w * 0.88f));
        }

        MogPainter.Solid(v, new Vector2(x, y - h - (w * 0.34f)), top, cap, Vg.Darken(cap, 0.2f), L, 1.3f, 0.88f, -w * 0.03f, -w * 0.02f);
        foreach (var (dx, dy, r) in new[] { (-0.42f, -0.4f, 0.2f), (0.18f, -0.58f, 0.18f), (0.56f, -0.22f, 0.13f), (-0.08f, -0.16f, 0.1f) })
        {
            if (spots == 1)
                v.Star(x + (dx * w), y - h + (dy * w), r * w * 1.25f, Vg.Col(255, 252, 226), dx);
            else
                v.Ellipse(x + (dx * w), y - h + (dy * w), r * w, r * w * 0.76f, Vg.Lighten(cap, 0.62f));
        }

        if (!face)
            return;
        v.Circle(x - (w * 0.1f), y - (h * 0.56f), w * 0.045f, L);
        v.Circle(x + (w * 0.1f), y - (h * 0.56f), w * 0.045f, L);
        v.Arc(x, y - (h * 0.48f), w * 0.06f, w * 0.05f, 0.2f, 2.9f, L, 0.7f);
        v.Ellipse(x - (w * 0.17f), y - (h * 0.44f), w * 0.05f, w * 0.03f, Vg.Col(255, 170, 170));
        v.Ellipse(x + (w * 0.17f), y - (h * 0.44f), w * 0.05f, w * 0.03f, Vg.Col(255, 170, 170));
    }

    /// <summary>Ramillete de uvas o bayas redondas con brillo.</summary>
    internal static void Berry(Vg v, float x, float y, float r, uint col)
    {
        v.Circle(x, y, r, Vg.Darken(col, 0.2f), L, MathF.Max(0.8f, r * 0.24f));
        v.Circle(x - (r * 0.1f), y - (r * 0.12f), r * 0.8f, col);
        Gloss(v, x - (r * 0.36f), y - (r * 0.4f), r * 0.26f, r * 0.2f, Vg.WithAlpha(Vg.Lighten(col, 0.8f), 0.95f));
    }

    internal static float Twinkle(float t, float seed) => MathF.Max(0, MathF.Sin((t * 3) + seed));

    // ---------------- Cosechas ----------------

    /// <summary>La cosecha de un cultivo, en un cuadro de -16 a 16.</summary>
    public static void Produce(Vg v, string id, float t)
    {
        var (fruit, leaf) = ColorsOf(id);
        leaf = Fresh(leaf);
        var deep = Vg.Darken(fruit, 0.3f);
        switch (id)
        {
            case "coerthas_carrot":
                for (var i = 0; i < 4; i++)
                    Frond(v, 0, -5, 11 - (MathF.Abs(i - 1.5f) * 1.4f), -MathF.PI * (0.28f + (i * 0.147f)), i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.16f), 3);
                Skin(v, fruit, 1.4f, new(-6.2f, -4), new(-3, -6.4f), new(3, -6.4f), new(6.2f, -4), new(5, 3), new(2.2f, 10), new(0, 15.4f), new(-2.2f, 10), new(-5, 3));
                foreach (var (x0, y0, x1) in new[] { (-5.4f, -1f, -1.6f), (1.2f, 1f, 4.8f), (-4f, 4f, -0.6f), (0.4f, 6.4f, 3f), (-2f, 9f, 0.4f) })
                    v.Curve(x0, y0, (x0 + x1) / 2, y0 + 1.1f, x1, y0 + 0.4f, deep, 0.9f);
                v.Curve(-3.4f, -3.4f, -3.2f, 1, -1.8f, 4.6f, Vg.Lighten(fruit, 0.6f), 1.3f);
                break;

            case "popoto":
                Skin(v, Vg.Darken(fruit, 0.06f), 1.3f, new(4, -6), new(9.6f, -7.4f), new(13.4f, -3), new(12, 2.4f), new(7, 3));
                Skin(v, fruit, 1.4f, new(-13, 3), new(-11, -3.6f), new(-4, -5.6f), new(3, -4), new(8, 0), new(9, 6), new(5, 11), new(-3, 12), new(-10, 9.4f));
                foreach (var (x, y) in new[] { (-7f, 1f), (-1.4f, 6.4f), (4.4f, 3.4f), (-6.4f, 7.4f), (9.4f, -3.4f) })
                {
                    v.Arc(x, y, 1.5f, 1, 0.1f, 3, deep, 1);
                    v.Circle(x, y - 0.1f, 0.5f, deep);
                }

                for (var i = 0; i < 9; i++)
                    v.Circle(-10 + (Rnd(i, 401) * 17), -2.6f + (Rnd(i, 402) * 12), 0.5f, Vg.Darken(fruit, 0.18f));
                Gloss(v, -6.4f, -2.4f, 3.2f, 1.2f, Vg.WithAlpha(Vg.Lighten(fruit, 0.6f), 0.8f));
                break;

            case "kupo_bush":
                ItemPainter.Food(v, "kupo_nut", t);
                break;

            case "noscean_lettuce":
                // Roseta de hojas rizadas, de fuera a dentro.
                for (var ring = 0; ring < 3; ring++)
                {
                    var c = Vg.Mix(Vg.Col(112, 190, 84), Vg.Col(226, 246, 158), ring * 0.48f);
                    MogPainter.Fuzz(v, 0, 1.4f - (ring * 0.6f), 11.6f - (ring * 3.5f), 10.4f - (ring * 3.2f), 13 - (ring * 2), 2.2f - (ring * 0.3f), ring * 0.4f, c, Vg.Mix(L, c, 0.16f), 1.2f);
                    for (var i = 0; i < 7 - ring; i++)
                    {
                        var (s, cs) = MathF.SinCos((i * MathF.Tau / (7 - ring)) + (ring * 0.5f));
                        var r = 10.4f - (ring * 3.3f);
                        v.Line(cs * r * 0.5f, 1 + (s * r * 0.46f), cs * r, 1 + (s * r * 0.9f), Vg.Lighten(c, 0.5f), 0.9f);
                    }
                }

                v.Curve(-1.8f, 0.6f, 0, -1.6f, 1.8f, 0.2f, Vg.Col(170, 208, 104), 0.9f);
                foreach (var (x, y) in new[] { (-7f, -4f), (6f, 6.4f), (3f, -7f) })
                {
                    v.Circle(x, y, 1, Vg.Col(196, 234, 255), Vg.Col(130, 190, 220), 0.4f);
                    v.Circle(x - 0.3f, y - 0.3f, 0.3f, Craft.White);
                }

                break;

            case "midland_cabbage":
            case "snow_cabbage":
            {
                var snow = id == "snow_cabbage";
                var outer = snow ? Vg.Col(164, 210, 218) : Vg.Col(112, 180, 126);
                Skin(v, outer, 1.3f, new(-14.6f, -2), new(-11, -9), new(-4, -7), new(-2, 6), new(-6, 13), new(-13, 9));
                Skin(v, Vg.Darken(outer, 0.08f), 1.3f, new(14.6f, -2), new(11, -9), new(4, -7), new(2, 6), new(6, 13), new(13, 9));
                ScenePainter.Orb(v, 0, 1.6f, 11, 10.8f, fruit, 1.3f, L);
                Skin(v, Vg.Lighten(fruit, 0.2f), 1, new(-10, 4), new(-9.4f, -4), new(-2, -8), new(3, -3), new(0, 5), new(-4, 11));
                Skin(v, Vg.Lighten(fruit, 0.34f), 1, new(9.8f, 5), new(9.6f, -2), new(4, -6.6f), new(0, 0), new(1, 7), new(5, 11));
                var vein = Vg.Mix(outer, fruit, 0.35f);
                v.Curve(-5, 10, -6, 2, -3, -6, vein, 1);
                v.Curve(-5.8f, 4, -8, 1, -8.4f, -2, vein, 0.8f);
                v.Curve(-5.4f, 1.6f, -3, -1, 0.4f, -2.4f, vein, 0.8f);
                v.Curve(5, 10, 6, 3, 4.6f, -4.6f, vein, 1);
                v.Curve(5.6f, 4.4f, 7.6f, 2, 8.4f, -0.4f, vein, 0.8f);
                v.Curve(5.4f, 2, 3.6f, 0.4f, 1.8f, -0.4f, vein, 0.8f);
                if (!snow)
                    break;
                Frost(v, 8, -8, 4, Craft.White);
                Frost(v, -9, 7, 2.8f, Craft.White);
                Glint(v, -2, -10, 1 + Twinkle(t, 1) * 1.6f, Craft.White);
                break;
            }

            case "ruby_tomato":
                Skin(v, fruit, 1.4f, new(-11.6f, 2), new(-10, -5), new(-4, -7.4f), new(0, -6), new(4, -7.4f), new(10, -5), new(11.6f, 2), new(8, 10), new(0, 12.4f), new(-8, 10));
                v.Curve(-5, -5.6f, -8.6f, 2, -5, 9.6f, Vg.WithAlpha(deep, 0.4f), 0.9f);
                v.Curve(5, -5.6f, 8.6f, 2, 5, 9.6f, Vg.WithAlpha(deep, 0.4f), 0.9f);
                Gloss(v, -6.2f, -1.6f, 1.9f, 3);
                Gloss(v, -4.6f, 3.4f, 0.8f, 1.1f);
                Calyx(v, 0, -6, 7.4f, leaf, 6);
                break;

            case "krakka_root":
                // Raíz retorcida de color rosa con anillos y dos patitas.
                TopLeaves(v, 0, -6, 11, leaf, Vg.Col(236, 150, 200), 4, 0.8f);
                Skin(v, fruit, 1.4f, new(-6.4f, -5), new(0, -7.4f), new(6.4f, -5), new(7.6f, 1), new(5.4f, 7), new(6.4f, 14), new(3, 12.6f), new(0.6f, 8.6f), new(-3, 13), new(-7, 15), new(-5.4f, 7), new(-7.6f, 1));
                foreach (var (y, w) in new[] { (-3.6f, 5.4f), (0.4f, 6.4f), (4.2f, 5f) })
                {
                    v.Curve(-w, y, -w * 0.4f, y + 1.6f, w * 0.1f, y + 1, deep, 0.9f);
                    v.Curve(w * 0.3f, y + 1.4f, w * 0.7f, y + 1.4f, w, y, deep, 0.8f);
                }

                v.Curve(-4.4f, -4, -5.4f, -0.4f, -4, 3.4f, Vg.Lighten(fruit, 0.6f), 1.3f);
                break;

            case "kukuru_bean":
                foreach (var (x, y, a, c) in new[] { (-5.6f, -2f, -0.5f, 0.1f), (6f, -3f, 0.6f, 0f), (0.4f, 5.4f, 1.5f, -0.1f) })
                {
                    var b = v.At(new Vector2(x, y), a);
                    var col = c >= 0 ? Vg.Lighten(fruit, 0.1f + c) : fruit;
                    Skin(b, col, 1.3f, new(-1, -8), new(4, -6.4f), new(5.4f, 0), new(4, 6.4f), new(-1, 8), new(-4.8f, 5), new(-3.6f, 0), new(-4.8f, -5));
                    b.Curve(-2.6f, -4, -1.2f, 0, -2.6f, 4, Vg.Darken(col, 0.4f), 1.1f);
                    Gloss(b, 2, -3.6f, 1, 2, Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.9f));
                }

                Sprig(v, 0, -8, 7, -1.9f, leaf);
                Sprig(v, 0, -8, 7, -1.1f, Vg.Lighten(leaf, 0.15f));
                break;

            case "wizard_eggplant":
                Skin(v, fruit, 1.4f, new(-3.6f, -6), new(0, -7.6f), new(3.6f, -6), new(6, 0), new(8.6f, 6), new(6, 12.4f), new(0, 14.4f), new(-6.4f, 12), new(-8.4f, 5.6f), new(-5.6f, 0));
                Gloss(v, -4, 3, 1.5f, 4.4f, Vg.WithAlpha(Vg.Lighten(fruit, 0.65f), 0.9f));
                Gloss(v, -2.4f, 9.4f, 0.8f, 1, Vg.WithAlpha(Vg.Lighten(fruit, 0.65f), 0.9f));
                // El tallo hace de sombrero de mago.
                MogPainter.Horn(v, new Vector2(-7, -4), new Vector2(-3, -7), new Vector2(3.6f, -15.4f), new Vector2(4, -8), new Vector2(7, -4), leaf, L, 1.2f);
                for (var i = -1; i <= 1; i++)
                    MogPainter.Feather(v, new Vector2(i * 3, -5.4f), new Vector2(i * 6, 0.8f - (MathF.Abs(i) * 1.6f)), 1.7f, i == 0 ? Vg.Lighten(leaf, 0.16f) : leaf, L, 0.9f);
                v.Star(4.4f, 8, 1.6f, Vg.Col(255, 232, 140), 0.2f);
                v.Star(1, 11.4f, 1, Vg.Col(255, 232, 140), 0.6f);
                Glint(v, 9.6f, -8, 1 + (Twinkle(t, 0) * 1.8f), Vg.Col(255, 240, 170));
                break;

            case "pixie_plum":
            {
                Skin(v, fruit, 1.4f, new(0, -7), new(6, -8), new(11, -2), new(10, 6), new(4, 11.6f), new(-4, 11.6f), new(-10, 6), new(-11, -2), new(-6, -8));
                v.Curve(0, -6.6f, 3.6f, 2, 0.6f, 11, Vg.WithAlpha(deep, 0.75f), 1.1f);
                Gloss(v, -6, -1.6f, 1.8f, 3.4f);
                // Alitas de hada.
                var fl = MathF.Sin(t * 5) * 0.12f;
                foreach (var s in new[] { -1, 1 })
                {
                    var tip = new Vector2(s * (14.4f + (fl * 6)), -11 - (fl * 8));
                    MogPainter.Feather(v, new Vector2(s * 6, -4), tip, 3.4f, Vg.Col(220, 244, 255, 215), Vg.Col(120, 150, 200), 0.9f, Vg.Col(170, 204, 236));
                }

                Stem(v, 0, -6.6f, leaf, 0.9f);
                Glint(v, 7, 9, 1 + (Twinkle(t, 2) * 1.5f), Craft.White);
                break;
            }

            case "sun_lemon":
                Skin(v, fruit, 1.4f, new(-14.4f, 3.4f), new(-10.6f, 1), new(-7, -5), new(0, -7), new(7, -5.4f), new(10.4f, -1), new(14.4f, -0.6f), new(11.4f, 3.6f), new(7, 8.6f), new(0, 10.6f), new(-7, 9), new(-11, 5));
                for (var i = 0; i < 12; i++)
                    v.Circle(-8 + (Rnd(i, 411) * 16), -3 + (Rnd(i, 412) * 11), 0.5f, Vg.Darken(fruit, 0.16f));
                Gloss(v, -4.6f, -2.6f, 3.2f, 1.5f);
                Stem(v, -1, -6, leaf, 0.9f);
                for (var i = 0; i < 3; i++)
                {
                    var (s, c) = MathF.SinCos(-2.2f - (i * 0.4f));
                    v.Line(c * 13, s * 13, c * 16, s * 16, Vg.Col(255, 214, 90, (int)(130 + (110 * Twinkle(t, i)))), 1.4f);
                }

                break;

            case "mirror_apple":
                Skin(v, fruit, 1.4f, new(0, -5.4f), new(5, -7.6f), new(10.6f, -4), new(11, 3), new(7, 10.6f), new(2.4f, 12), new(0, 11), new(-2.4f, 12), new(-7, 10.6f), new(-11, 3), new(-10.6f, -4), new(-5, -7.6f));
                v.Curve(-3, -6, 0, -3.6f, 3, -6, deep, 1.2f);
                // Reflejo de espejo que barre la piel.
                v.Curve(-8, -1.6f, -8.4f, 3.6f, -5, 8, Vg.Col(255, 255, 255, 210), 2);
                v.Curve(-5, -3.4f, -5.4f, 1, -3.8f, 4.4f, Vg.Col(255, 255, 255, 150), 1.1f);
                Stem(v, 0, -5, leaf);
                Glint(v, 5.4f, 3.4f, 2.4f + (Twinkle(t, 0) * 2.2f), Craft.White);
                Glint(v, 8, -8, 1 + (Twinkle(t, 2) * 1.4f), Craft.White);
                break;

            case "mandrake":
            {
                var bob = MathF.Sin(t * 2) * 0.14f;
                for (var i = 0; i < 5; i++)
                {
                    var (s, c) = MathF.SinCos(-MathF.PI * (0.18f + (i * 0.16f)) + (bob * 0.5f));
                    MogPainter.Feather(v, new Vector2(0, -5), new Vector2(c * 11.6f, -5 + (s * 10.4f)), 2.4f, i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.16f), L, 0.9f, Vg.Darken(leaf, 0.24f));
                }

                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 7, 3, s * 12, 3 + (s * bob * 10), s * 13, -1 + (s * bob * 16), L, 4);
                    v.Curve(s * 7, 3, s * 12, 3 + (s * bob * 10), s * 13, -1 + (s * bob * 16), fruit, 2.4f);
                }

                Skin(v, fruit, 1.4f, new(-8, -2), new(0, -7), new(8, -2), new(8.6f, 5), new(6, 10), new(6, 15), new(2.6f, 14.6f), new(0, 11.6f), new(-2.6f, 14.6f), new(-6, 15), new(-6, 10), new(-8.6f, 5));
                Face(v, 0, 2.4f, 1, (t % 4) < 0.15f);
                v.Curve(-6, 9, -4.6f, 10, -3, 9.6f, Vg.Darken(fruit, 0.2f), 0.8f);
                v.Curve(3.6f, 10, 5, 10.4f, 6.2f, 9.4f, Vg.Darken(fruit, 0.2f), 0.8f);
                MogPainter.Blossom(v, 1, -8, 2.6f, Vg.Col(196, 170, 255), Craft.Gold, L);
                break;
            }

            case "thavnairian_onion":
                foreach (var (x, h) in new[] { (-2.4f, 9f), (2.6f, 8f), (0f, 11f) })
                    MogPainter.Horn(v, new Vector2(x - 1.4f, -5), new Vector2(x - 1.6f, -9), new Vector2(x * 2, -5 - h), new Vector2(x + 1.8f, -9), new Vector2(x + 1.4f, -5), x == 0 ? Vg.Lighten(leaf, 0.16f) : leaf, L, 1);
                Skin(v, fruit, 1.4f, new(-2.6f, -7), new(2.6f, -7), new(6, -3), new(11.4f, 3), new(9, 10), new(0, 13), new(-9, 10), new(-11.4f, 3), new(-6, -3));
                foreach (var k in new[] { -0.8f, -0.36f, 0.36f, 0.8f })
                    v.Curve(k * 2.6f, -6, k * 13, 3, k * 3, 12, Vg.WithAlpha(k < 0 ? Vg.Lighten(fruit, 0.4f) : deep, 0.8f), 1);
                Gloss(v, -5.6f, 1, 1.6f, 3.4f);
                // Adornos de oro de Thavnair.
                v.Curve(-10.6f, 5, 0, 9.4f, 10.6f, 5, L, 2.8f);
                v.Curve(-10.4f, 5, 0, 9.3f, 10.4f, 5, Craft.Gold, 1.5f);
                for (var i = -1; i <= 1; i++)
                    v.Circle(i * 5, 7.4f - (i * i * 0.8f), 1.2f, i == 0 ? Vg.Col(110, 214, 214) : Vg.Col(255, 120, 130), L, 0.7f);
                Rootlets(v, 0, 12.6f, Craft.Linen);
                Glint(v, 10, -6, 1 + (Twinkle(t, 0) * 2), Vg.Col(255, 240, 180));
                break;

            case "garlean_garlic":
                MogPainter.Horn(v, new Vector2(-3, -5), new Vector2(-2, -10), new Vector2(1.6f, -15), new Vector2(2, -9), new Vector2(3, -5), fruit, L, 1.2f);
                Skin(v, fruit, 1.4f, new(-3, -6), new(3, -6), new(9.4f, 0), new(11, 6), new(7, 11.4f), new(0, 12.6f), new(-7, 11.4f), new(-11, 6), new(-9.4f, 0));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 1.6f, -6, s * 7, 3, s * 3.4f, 12, Vg.Col(196, 180, 170), 1.1f);
                    v.Curve(s * 5, -2.6f, s * 9.6f, 4, s * 7, 10, Vg.Col(220, 196, 206), 0.9f);
                }

                foreach (var x in new[] { -5.6f, 0f, 5.6f })
                    v.Curve(x, 0, x * 1.1f, 4, x * 0.9f, 8, Vg.Col(206, 170, 206, 130), 1.4f);
                Gloss(v, -3.4f, 1.4f, 1, 3);
                Rootlets(v, 0, 12.2f, Vg.Col(220, 200, 160));
                break;

            case "honey_strawberry":
                Skin(v, fruit, 1.4f, new(-10, -4), new(-5, -8), new(0, -6.6f), new(5, -8), new(10, -4), new(8.6f, 3), new(4, 10.6f), new(0, 14), new(-4, 10.6f), new(-8.6f, 3));
                foreach (var (x, y) in new[] { (-6f, -1f), (-1.8f, 0.4f), (2.8f, -0.6f), (6.6f, 0.6f), (-4f, 4.4f), (0.6f, 4.8f), (4.4f, 4.4f), (-1.8f, 8.6f), (2f, 8.8f) })
                {
                    v.Ellipse(x, y, 0.8f, 1.2f, Vg.Darken(fruit, 0.24f));
                    v.Ellipse(x, y + 0.2f, 0.5f, 0.8f, Vg.Col(255, 232, 130));
                }

                // Miel que le resbala por encima.
                Skin(v, Vg.Col(255, 200, 84), 1.1f, new(-9.4f, -4), new(-5, -8), new(5, -8), new(9.4f, -4), new(7.6f, -2), new(6, 1.4f), new(4, -2.4f), new(1, -2.6f), new(-1.4f, 3), new(-3.4f, -2), new(-6.4f, -2.4f), new(-8, 0));
                Gloss(v, -5.6f, -5.4f, 2, 0.9f);
                Gloss(v, -1.5f, 0.6f, 0.4f, 1);
                Calyx(v, 0, -7.6f, 7, leaf, 6, 0.55f);
                break;

            case "frost_turnip":
            {
                TopLeaves(v, 0, -5.6f, 11, leaf, Vg.Col(206, 236, 226), 4, 0.8f);
                Skin(v, fruit, 1.4f, new(-10, -1), new(-6, -6), new(0, -7), new(6, -6), new(10, -1), new(8.4f, 6), new(3, 11), new(0.4f, 16), new(-3, 11), new(-8.4f, 6));
                Skin(v, Vg.Col(190, 158, 232), 0.01f, new(-9, -1.4f), new(-5.6f, -5.4f), new(0, -6.2f), new(5.6f, -5.4f), new(9, -1.4f), new(5, 0.8f), new(1.6f, -0.6f), new(-2, 1.4f), new(-5.6f, -0.2f));
                Gloss(v, -4.6f, -3, 2.4f, 1);
                Frost(v, 5, 5, 3.4f, Vg.Col(160, 206, 246));
                Frost(v, -4, 6.4f, 2.2f, Vg.Col(160, 206, 246));
                Glint(v, 10, 9, 1 + (Twinkle(t, 0) * 1.8f), Craft.White);
                break;
            }

            case "sylkis_bud":
                for (var i = 0; i < 5; i++)
                {
                    var k = (i - 2) * 0.42f;
                    var (s, c) = MathF.SinCos((-MathF.PI / 2) + k);
                    MogPainter.Feather(v, new Vector2(0, 12), new Vector2(c * 15.6f, 10 + (s * 19)), 4.6f, i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.16f), L, 1.1f, Vg.Darken(leaf, 0.2f));
                }

                Skin(v, fruit, 1.3f, new(0, -10), new(5, -4), new(5.6f, 3), new(0, 8.4f), new(-5.6f, 3), new(-5, -4));
                Skin(v, Vg.Lighten(fruit, 0.24f), 1, new(0, -9), new(2.6f, -3), new(0, 7), new(-3.4f, 2), new(-3, -4));
                v.Curve(3.4f, -4, 4.6f, 1, 1.6f, 6.4f, deep, 0.9f);
                foreach (var s in new[] { -1, 1 })
                    MogPainter.Feather(v, new Vector2(0, 12.4f), new Vector2(s * 8.4f, 0.6f), 3.6f, Vg.Lighten(leaf, s < 0 ? 0.28f : 0.18f), L, 1, Vg.Darken(leaf, 0.12f));
                Craft.Round(v, -2.6f, 10.4f, 2.6f, 14.6f, 1.2f, Vg.Lighten(leaf, 0.5f), L, 1);
                Glint(v, 6, -9, 1 + (Twinkle(t, 0) * 1.8f), Vg.Col(255, 244, 180));
                break;

            case "la_noscean_orange":
                ScenePainter.Orb(v, 0, 2, 11.2f, 10.8f, fruit, 1.4f, L);
                for (var i = 0; i < 16; i++)
                {
                    var (s, c) = MathF.SinCos(i * 2.4f);
                    var r = 2 + (7 * ((i * 0.618f) % 1));
                    v.Circle(c * r, 2.6f + (s * r), 0.55f, Vg.Darken(fruit, 0.18f));
                }

                Gloss(v, -4.8f, -2.8f, 2.8f, 1.9f);
                v.Star(0, -7, 2.2f, Vg.Darken(leaf, 0.1f), 0.2f);
                Stem(v, 0, -7, leaf, 0.86f);
                MogPainter.Blossom(v, -6.4f, -7.6f, 3, Craft.White, Craft.Gold, L);
                break;

            case "royal_grape":
                v.Curve(0, -6, 0, -10, 2.4f, -13.4f, L, 2.6f);
                v.Curve(0, -6, 0, -10, 2.4f, -13.4f, Vg.Col(150, 108, 70), 1.3f);
                for (var row = 0; row < 5; row++)
                {
                    var n = row == 0 ? 3 : 4 - Math.Max(0, row - 1);
                    for (var i = 0; i < n; i++)
                        Berry(v, (i - ((n - 1) / 2f)) * 5.2f, -5 + (row * 4.3f), 3.3f, (i + row) % 3 == 0 ? Vg.Lighten(fruit, 0.16f) : fruit);
                }

                VineLeaf(v, -4.6f, -9, 5.6f, leaf, -0.4f);
                v.Curve(2, -10, 7, -12, 7.6f, -8.6f, Vg.Darken(leaf, 0.1f), 0.9f);
                // Coronita real.
                v.Poly(new Vector2[] { new(3.6f, -10.4f), new(3, -15), new(5.4f, -12.8f), new(7.2f, -16), new(9, -12.8f), new(11.4f, -15), new(10.8f, -10.4f) }, Craft.Gold, L, 1);
                v.Circle(7.2f, -12, 0.8f, Vg.Col(236, 96, 120));
                break;

            case "cieldalaes_pineapple":
                for (var i = 0; i < 7; i++)
                {
                    var k = (i - 3) * 0.27f;
                    var (s, c) = MathF.SinCos((-MathF.PI / 2) + k);
                    var len = 12 - (MathF.Abs(i - 3) * 1.1f);
                    MogPainter.Feather(v, new Vector2(k * 4, -2), new Vector2(c * len, -3.4f + (s * len)), 1.7f, i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.2f), L, 0.9f, Vg.Darken(leaf, 0.2f));
                }

                Skin(v, fruit, 1.4f, new(-6, -4), new(0, -5.4f), new(6, -4), new(8.6f, 3), new(7.6f, 11), new(3, 15), new(-3, 15), new(-7.6f, 11), new(-8.6f, 3));
                for (var i = -2; i <= 3; i++)
                {
                    v.Curve(-7.6f, 1 + (i * 3.6f), 0, 3.6f + (i * 3.6f), 7.4f, 7.6f + (i * 3), i is > -2 and < 3 ? Vg.Darken(fruit, 0.28f) : Vg.Col(0, 0, 0, 0), 0.9f);
                    v.Curve(7.6f, 1 + (i * 3.6f), 0, 3.6f + (i * 3.6f), -7.4f, 7.6f + (i * 3), i is > -2 and < 3 ? Vg.Darken(fruit, 0.28f) : Vg.Col(0, 0, 0, 0), 0.9f);
                }

                for (var y = 0; y < 4; y++)
                {
                    for (var x = -1; x <= 1; x++)
                        v.Circle((x * 4.4f) + (y % 2 * 2.2f) - 1.1f, -0.6f + (y * 3.9f), 0.7f, Vg.Lighten(fruit, 0.6f));
                }

                Gloss(v, -5, 2, 1, 2.8f, Vg.WithAlpha(Vg.Lighten(fruit, 0.7f), 0.8f));
                break;

            case "allagan_melon":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(t * 2.5f));
                var line = Vg.Mix(Vg.Col(90, 200, 210), Vg.Col(214, 255, 250), glow);
                ScenePainter.Orb(v, 0, 2.6f, 12, 11.4f, Vg.Col(84, 156, 166), 1.4f, L);
                // Circuitos alaganos que se encienden.
                foreach (var pts in new[]
                {
                    new Vector2[] { new(-11, 1), new(-6, 1), new(-4, 4), new(2, 4), new(4.6f, 1), new(11, 1) },
                    new Vector2[] { new(0, -8), new(0, -3), new(-4, -1), new(-4, 4) },
                    new Vector2[] { new(2, 4), new(2, 8), new(-3, 11) },
                    new Vector2[] { new(4.6f, 1), new(4.6f, -4), new(7.4f, -5.6f) },
                })
                {
                    v.Outline(pts, Vg.Col(48, 96, 112), 2.6f, false);
                    v.Outline(pts, line, 1.1f, false);
                }

                foreach (var (x, y) in new[] { (-4f, 4f), (4.6f, 1f), (0f, -3f), (2f, 8f) })
                    v.Circle(x, y, 1.4f, line, Vg.Col(48, 96, 112), 0.7f);
                v.Circle(-4, 4, 3.4f, Vg.Col(180, 255, 250, (int)(60 * glow)));
                Gloss(v, -6.4f, -3, 1.8f, 2.8f, Vg.Col(220, 255, 255, 170));
                v.Curve(0, -8, 0, -12, 3.4f, -13.4f, L, 2.8f);
                v.Curve(0, -8, 0, -12, 3.4f, -13.4f, Vg.Col(120, 190, 150), 1.4f);
                VineLeaf(v, -4, -10.4f, 4.6f, Vg.Col(110, 190, 160), -0.3f);
                break;
            }

            case "starlight_cherry":
                foreach (var (x, y, cx) in new[] { (-5.4f, 1f, -3f), (5.4f, 3f, 4f) })
                {
                    v.Curve(x, y, cx, -8, 2, -13, L, 2.4f);
                    v.Curve(x, y, cx, -8, 2, -13, Vg.Col(120, 160, 96), 1.2f);
                }

                foreach (var (x, y) in new[] { (-5.4f, 6f), (5.4f, 8f) })
                {
                    ScenePainter.Orb(v, x, y, 6.3f, 6, fruit, 1.3f, L);
                    v.Arc(x, y - 4.6f, 2, 1.2f, 0.2f, 2.9f, deep, 1);
                    v.Star(x + 1.6f, y + 1.6f, 2, Vg.Col(255, 240, 170), t * 0.6f);
                    Gloss(v, x - 2.6f, y - 2.2f, 1.3f, 1.7f);
                }

                Sprig(v, 2, -13, 10, 0.24f, leaf);
                Sprig(v, 2, -13, 8.6f, 2.8f, Vg.Lighten(leaf, 0.16f));
                Glint(v, 12, -3, 1 + (Twinkle(t, 0) * 2), Vg.Col(255, 244, 200));
                Glint(v, -12, -3, 1 + (Twinkle(t, 2) * 1.6f), Vg.Col(255, 244, 200));
                break;

            case "sakura_radish":
                TopLeaves(v, 0, -5, 11.4f, leaf, Vg.Col(255, 206, 220), 3, 0.6f);
                Skin(v, fruit, 1.4f, new(-8.6f, -1), new(-4, -6), new(4, -6), new(8.6f, -1), new(7, 6), new(2.4f, 10.6f), new(0.6f, 16), new(-2, 10.8f), new(-7, 6));
                Skin(v, Vg.Col(255, 246, 246), 0.01f, new(-5.6f, 5.6f), new(-2.6f, 7), new(0, 5.8f), new(2.8f, 7), new(5.6f, 5.6f), new(2, 9.6f), new(0.4f, 14), new(-1.6f, 10));
                Gloss(v, -4.4f, -1.4f, 1.4f, 2.6f);
                MogPainter.Blossom(v, 7, -6, 3.7f, Vg.Col(255, 206, 222), Vg.Col(240, 110, 150), L);
                MogPainter.Blossom(v, -8.4f, -5.4f, 2.5f, Vg.Col(255, 226, 236), Vg.Col(240, 110, 150), L);
                break;

            case "spring_peas":
                Skin(v, Vg.Darken(fruit, 0.12f), 1.4f, new(-15, -3), new(-9, -5.4f), new(0, -5), new(9, -5.8f), new(14.6f, -5), new(12, 3), new(5, 8), new(-5, 8), new(-12, 4));
                Skin(v, Vg.Darken(fruit, 0.32f), 0.01f, new(-12.4f, -2.2f), new(0, -3.4f), new(12, -3.4f), new(9, 1.4f), new(0, 3), new(-9, 2));
                foreach (var (x, r) in new[] { (-8.4f, 2.8f), (-3f, 3.4f), (3.2f, 3.4f), (8.8f, 2.8f) })
                    Berry(v, x, -0.8f, r, Vg.Lighten(fruit, 0.24f));
                Skin(v, Vg.Lighten(fruit, 0.06f), 1.2f, new(-14.4f, -2), new(-8, 1.4f), new(0, 2.6f), new(8, 1), new(13.6f, -3.6f), new(11, 4), new(4, 8), new(-5, 8), new(-12, 4));
                v.Curve(-10, 4, 0, 7.4f, 9.6f, 3.6f, Vg.Lighten(fruit, 0.5f), 1);
                v.Curve(14, -4.6f, 16, -8, 12, -9.6f, L, 2);
                v.Curve(14, -4.6f, 16, -8, 12, -9.6f, leaf, 1);
                Sprig(v, 13.4f, -8.6f, 6, -2.6f, leaf);
                MogPainter.Blossom(v, -9.6f, -8, 2.8f, Craft.White, Vg.Col(206, 170, 255), L);
                break;

            case "sun_corn":
                Skin(v, fruit, 1.4f, new(0, -15), new(4.4f, -11), new(6.2f, -3), new(6, 6), new(3, 12), new(-3, 12), new(-6, 6), new(-6.2f, -3), new(-4.4f, -11));
                for (var r = 0; r < 9; r++)
                {
                    var y = -11.6f + (r * 2.6f);
                    var half = r == 0 ? 1 : 2;
                    for (var i = -half; i <= half; i++)
                        v.Ellipse(i * 2.3f, y, 1.05f, 1.1f, (i + r) % 3 == 0 ? Vg.Lighten(fruit, 0.4f) : Vg.Lighten(fruit, 0.16f), Vg.Darken(fruit, 0.24f), 0.6f);
                }

                MogPainter.Horn(v, new Vector2(1, 14.6f), new Vector2(-10, 13), new Vector2(-10.6f, -5), new Vector2(-5.4f, 1), new Vector2(0.4f, 7), leaf, L, 1.2f);
                MogPainter.Horn(v, new Vector2(-1, 14.6f), new Vector2(10, 13), new Vector2(10.8f, -3), new Vector2(5.4f, 2), new Vector2(-0.4f, 7), Vg.Lighten(leaf, 0.16f), L, 1.2f);
                v.Curve(-2, 13, -6.6f, 9, -8.4f, 0, Vg.Darken(leaf, 0.2f), 0.8f);
                v.Curve(2, 13, 6.6f, 9, 8.4f, 1.4f, Vg.Darken(leaf, 0.12f), 0.8f);
                break;

            case "summer_zucchini":
            {
                var z = v.At(Vector2.Zero, -0.35f);
                Skin(z, fruit, 1.4f, new(-13, 2), new(-10, -3.4f), new(0, -5), new(9, -3.4f), new(12.4f, 0), new(10, 5), new(0, 6.6f), new(-10, 6));
                foreach (var y in new[] { -2.4f, 0.8f, 3.8f })
                    z.Curve(-10.4f, y + 0.6f, 0, y - 0.8f, 10, y, Vg.Lighten(fruit, 0.36f), 1);
                for (var i = 0; i < 9; i++)
                    z.Circle(-9 + (i * 2.2f), -1 + (Rnd(i, 421) * 4), 0.45f, Vg.Lighten(fruit, 0.6f));
                Craft.Round(z, 11, -1.8f, 15.4f, 2.6f, 1, Vg.Col(154, 190, 96), L, 1.2f);
                Tulip(z.At(new Vector2(-12, 1.6f), -1.6f), 0, 0, 1.7f, Vg.Col(255, 208, 80));
                break;
            }

            case "harvest_pumpkin":
                Pumpkin(v, 0, 3.4f, 11.6f, fruit, leaf);
                break;

            case "gold_pumpkin":
            {
                var g = 0.5f + (0.5f * MathF.Sin(t * 2));
                v.Circle(0, 3, 15, Vg.Col(255, 230, 130, (int)(40 + (36 * g))));
                Pumpkin(v, 0, 3.4f, 11.6f, fruit, leaf);
                Glint(v, 7, -3, 2 + (Twinkle(t, 0) * 2.4f), Craft.White);
                Glint(v, -8, 7, 1 + (Twinkle(t, 2) * 2), Craft.White);
                Glint(v, 11, 9, 1 + (Twinkle(t, 4) * 1.8f), Vg.Col(255, 246, 190));
                break;
            }

            case "chestnut_shroom":
                Shroom(v, 8, 12.4f, 7, 6.4f, Vg.Lighten(fruit, 0.14f), 0, false);
                Shroom(v, -2, 13, 12, 12, fruit, 0, true);
                Tuft(v, -9, 14.4f, 0.5f, t, 1);
                break;

            case "star_shroom":
                v.Circle(0, -3, 15, Vg.Col(255, 240, 160, 46));
                Shroom(v, 0, 13, 13, 12.6f, fruit, 1, true);
                Glint(v, 11, -11, 1 + (Twinkle(t, 0) * 2.2f), Vg.Col(255, 246, 190));
                Glint(v, -12, -6, 1 + (Twinkle(t, 2) * 1.8f), Vg.Col(255, 246, 190));
                break;

            case "winter_beet":
                TopLeaves(v, 0, -5, 11.4f, leaf, Vg.Col(226, 74, 110), 3, 0.62f);
                Skin(v, fruit, 1.4f, new(-9.6f, 1), new(-5, -5.6f), new(0, -6.6f), new(5, -5.6f), new(9.6f, 1), new(7.4f, 8), new(2, 11.6f), new(0, 16), new(-2, 11.6f), new(-7.4f, 8));
                foreach (var y in new[] { -1f, 2.6f, 6f })
                    v.Curve(-5.4f, y, 0, y + 2.4f, 5.4f, y, Vg.WithAlpha(Vg.Lighten(fruit, 0.34f), 0.6f), 0.9f);
                Gloss(v, -5.4f, 0, 1.5f, 3, Vg.WithAlpha(Vg.Lighten(fruit, 0.7f), 0.85f));
                Frost(v, 9.6f, -8, 3, Vg.Col(176, 214, 246));
                break;

            case "moon_berry":
            {
                var g = 0.5f + (0.5f * MathF.Sin(t * 2));
                v.Circle(0, 2, 14, Vg.Col(180, 200, 255, (int)(40 + (30 * g))));
                v.Line(0, -4, 0.6f, -11, L, 2.2f);
                Sprig(v, 0, -9, 9, -0.4f, leaf);
                Sprig(v, 0, -9, 9, -2.7f, Vg.Lighten(leaf, 0.16f));
                foreach (var (x, y) in new[] { (0f, -3f), (-6f, 5f), (6f, 5.6f) })
                {
                    ScenePainter.Orb(v, x, y, 5.9f, 5.9f, fruit, 1.3f, L);
                    // Media luna brillante en cada baya.
                    v.Circle(x + 0.6f, y + 0.6f, 2.9f, Vg.Col(255, 246, 196));
                    v.Circle(x + 1.9f, y - 0.2f, 2.6f, Vg.Lighten(fruit, 0.04f));
                    Gloss(v, x - 2.4f, y - 2.8f, 1.1f, 0.8f);
                }

                Glint(v, 11, -7, 1 + (Twinkle(t, 0) * 2), Vg.Col(232, 240, 255));
                break;
            }

            case "cloud_melon":
            {
                var bob = MathF.Sin(t * 1.6f) * 0.7f;
                v.Ellipse(0, 14, 9, 1.4f, Vg.Col(120, 150, 190, 50));
                Craft.Cloud(v, new Vector3[] { new(-8.4f, 3 + bob, 5.6f), new(8.4f, 3 + bob, 5.6f), new(-4.4f, -2.6f + bob, 6.2f), new(4.6f, -2.8f + bob, 6), new(0, 3.4f + bob, 8) }, Vg.Col(250, 252, 255), Vg.Col(206, 224, 246), L);
                foreach (var k in new[] { -0.6f, 0f, 0.6f })
                    v.Curve(k * 9, -6 + bob, k * 16, 2 + bob, k * 9, 9 + bob, Vg.Col(156, 212, 236), 1.4f);
                v.Circle(-3, 2.4f + bob, 0.9f, L);
                v.Circle(3, 2.4f + bob, 0.9f, L);
                v.Arc(0, 3.6f + bob, 1.2f, 1, 0.2f, 2.9f, L, 0.9f);
                v.Ellipse(-5.6f, 4.4f + bob, 1.4f, 0.8f, Vg.Col(255, 184, 200));
                v.Ellipse(5.6f, 4.4f + bob, 1.4f, 0.8f, Vg.Col(255, 184, 200));
                Stem(v, 0, -8 + bob, leaf, 0.9f);
                break;
            }

            case "crystal_bloom":
                for (var ring = 0; ring < 2; ring++)
                {
                    for (var i = 0; i < 6; i++)
                    {
                        var a = ((i + (ring * 0.5f)) * MathF.Tau / 6) - (MathF.PI / 2);
                        var c = ring == 0 ? Vg.Mix(fruit, Vg.Col(170, 170, 255), i % 2 * 0.6f) : Vg.Lighten(fruit, 0.34f);
                        Shard(v, 0, 1, ring == 0 ? 14.6f : 9.6f, a + (MathF.PI / 2), c);
                    }
                }

                v.Circle(0, 1, 3.2f, Vg.Col(255, 240, 180), L, 1);
                v.Circle(-0.8f, 0.2f, 1.1f, Craft.White);
                Glint(v, 9, -8, 1.4f + (Twinkle(t, 0) * 2.4f), Craft.White);
                Glint(v, -9, 8, 1 + (Twinkle(t, 2) * 2), Craft.White);
                break;

            case "dragon_pepper":
            {
                var f = MathF.Sin(t * 9) * 0.8f;
                Craft.Flame(v, 8, -5, 3.4f, 9 + f, t);
                Skin(v, fruit, 1.4f, new(-9.6f, -7.4f), new(-3, -9), new(4, -6), new(7.6f, 1), new(6.6f, 8), new(1.6f, 14.6f), new(2, 8), new(0, 2), new(-5, -1.4f), new(-9.6f, -2.6f));
                // Escamas y crestita de dragón.
                foreach (var (x, y) in new[] { (-3f, -4.6f), (1.4f, -3.4f), (3.6f, 0.4f), (4.4f, 4.6f) })
                    v.Curve(x - 1.3f, y, x, y + 1.8f, x + 1.3f, y - 0.2f, deep, 0.9f);
                foreach (var (x, y, a) in new[] { (4f, -6.6f, -0.9f), (7f, -2f, -0.4f), (7.9f, 3f, 0f) })
                    MogPainter.Feather(v, new Vector2(x - 0.6f, y + 0.6f), new Vector2(x + (MathF.Cos(a) * 3.6f), y + (MathF.Sin(a) * 3.6f)), 1.3f, Vg.Col(255, 190, 84), L, 0.8f);
                v.Curve(-6.6f, -6.6f, -1, -7, 2.6f, -3.6f, Vg.Lighten(fruit, 0.6f), 1.3f);
                Craft.Round(v, -12, -9, -8.4f, -1.4f, 1.6f, leaf, L, 1.2f);
                v.Curve(-11.6f, -6, -14, -8, -14.4f, -11.6f, L, 3);
                v.Curve(-11.6f, -6, -14, -8, -14.4f, -11.6f, leaf, 1.6f);
                break;
            }

            default:
                Berry(v, 0, 0, 10, fruit);
                break;
        }
    }

    /// <summary>Carita de mandrágora (ojos grandes y boca abierta).</summary>
    private static void Face(Vg v, float x, float y, float k, bool blink)
    {
        foreach (var s in new[] { -1, 1 })
        {
            if (blink)
                v.Arc(x + (s * 3.2f * k), y - (0.4f * k), 1.4f * k, 1.1f * k, 0.2f, 2.9f, L, 1);
            else
            {
                v.Ellipse(x + (s * 3.2f * k), y - (0.4f * k), 1.3f * k, 1.7f * k, L);
                v.Circle(x + (s * 3.2f * k) - (0.4f * k), y - (1.1f * k), 0.5f * k, Craft.White);
            }

            v.Ellipse(x + (s * 5.6f * k), y + (1.8f * k), 1.3f * k, 0.8f * k, Vg.Col(250, 160, 140));
        }

        v.Ellipse(x, y + (2.8f * k), 1.5f * k, 1.7f * k, Vg.Col(170, 70, 76), L, 0.8f);
        v.Ellipse(x, y + (3.7f * k), 1 * k, 0.6f * k, Vg.Col(250, 140, 140));
    }

    /// <summary>Copito de escarcha.</summary>
    private static void Frost(Vg v, float x, float y, float r, uint col)
    {
        for (var i = 0; i < 6; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.PI / 3) + 0.3f);
            v.Line(x, y, x + (c * r), y + (s * r), col, r * 0.28f);
            var p = new Vector2(x + (c * r * 0.62f), y + (s * r * 0.62f));
            foreach (var k in new[] { -0.8f, 0.8f })
            {
                var (s2, c2) = MathF.SinCos((i * MathF.PI / 3) + 0.3f + k);
                v.Line(p.X, p.Y, p.X + (c2 * r * 0.34f), p.Y + (s2 * r * 0.34f), col, r * 0.2f);
            }
        }
    }

    /// <summary>Hoja de parra de cinco picos.</summary>
    private static void VineLeaf(Vg v, float x, float y, float r, uint col, float turn)
    {
        Span<Vector2> p = stackalloc Vector2[11];
        for (var i = 0; i < 10; i++)
        {
            var (s, c) = MathF.SinCos(turn + (MathF.PI / 2) + 0.36f + (i * (MathF.Tau - 0.72f) / 9));
            var k = i % 2 == 0 ? 0.72f : 1.06f;
            p[i] = new Vector2(x + (c * r * k), y + (s * r * k));
        }

        var (s0, c0) = MathF.SinCos(turn + (MathF.PI / 2));
        p[10] = new Vector2(x + (c0 * r * 0.4f), y + (s0 * r * 0.4f));
        MogPainter.Solid(v, new Vector2(x, y), p, col, Vg.Darken(col, 0.16f), Vg.Mix(L, col, 0.15f), MathF.Max(0.8f, r * 0.16f), 0.88f, -0.2f, -0.2f);
        for (var i = -1; i <= 1; i++)
        {
            var (s, c) = MathF.SinCos(turn - (MathF.PI / 2) + (i * 0.8f));
            v.Line(x + (c0 * r * 0.36f), y + (s0 * r * 0.36f), x + (c * r * 0.74f), y + (s * r * 0.74f), Vg.Darken(col, 0.26f), MathF.Max(0.6f, r * 0.08f));
        }
    }

    // ---------------- Sobres ----------------

    /// <summary>Un sobre de semillas con el dibujo del cultivo.</summary>
    public static void SeedPacket(Vg v, string id, float t)
    {
        var (fruit, leaf) = ColorsOf(id);
        var paper = Vg.Col(255, 246, 224);
        var trim = Vg.Mix(fruit, Vg.Col(255, 255, 255), 0.18f);
        Craft.Shadow(v, 0.6f, 15.4f, 11, 1.4f);
        Craft.Round(v, -11, -14, 11, 15, 1.4f, Vg.Darken(paper, 0.12f), L, 1.4f);
        Craft.Round(v, -10.2f, -13.2f, 9.6f, 13.8f, 1.2f, paper);

        // Solapa con dientes, ventanita con cielo y tierra, y cenefa.
        Span<Vector2> flap = stackalloc Vector2[13];
        flap[0] = new Vector2(-11, -14);
        flap[1] = new Vector2(11, -14);
        for (var i = 0; i < 11; i++)
            flap[i + 2] = new Vector2(11 - (i * 2.2f), i % 2 == 0 ? -9.6f : -7.8f);
        v.Fan(new Vector2(0, -12), flap, trim, L, 1.1f);
        v.Line(-9, -12.4f, 9, -12.4f, Vg.Lighten(trim, 0.5f), 0.9f);
        v.Circle(0, -10.8f, 1.5f, Craft.Linen, L, 0.8f);
        v.Circle(0, 2.6f, 8.8f, Vg.Mix(leaf, paper, 0.62f), Vg.Mix(L, leaf, 0.4f), 1);
        v.Arc(0, 2.6f, 7.6f, 7.6f, 3.4f, 5.2f, Craft.White, 0.9f);
        Produce(v.At(new Vector2(0, 2.8f), 0, 0.5f), id, t);

        // Semillitas abajo.
        foreach (var x in new[] { -7.4f, 7.4f })
            Sprig(v, x, 13, 4, x < 0 ? -0.9f : -2.2f, leaf);
        for (var i = -1; i <= 1; i++)
        {
            v.Ellipse(i * 2.8f, 13, 0.9f, 1.1f, Vg.Mix(fruit, Vg.Col(140, 92, 60), 0.6f), L, 0.6f);
        }
    }
}
