using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;
using static PocketMog.UI.GardenPainter;

namespace PocketMog.UI;

/// <summary>Las comidas y bebidas de la despensa. Todas caben en un cuadro de -16 a 16 centrado en (0,0).</summary>
public static partial class ItemPainter
{
    private static readonly uint Cream = Vg.Col(255, 246, 226);
    private static readonly uint China = Vg.Col(250, 250, 255);
    private static readonly uint Herb = Vg.Col(112, 190, 84);
    private static readonly uint Choco = Vg.Col(116, 68, 46);
    private static readonly uint Red = Vg.Col(234, 70, 74);

    // ---------------- Piezas ----------------

    /// <summary>La nuez kupo entera: cuerpo, cascabillo con escamas y rabito.</summary>
    private static void Kernel(Vg v, uint shell, uint cap)
    {
        MogPainter.Solid(v, new Vector2(0, 2), Soft(new(-10.4f, -5), new(0, -6.4f), new(10.4f, -5), new(10.8f, 2), new(8, 9), new(3, 12.8f), new(0, 14.8f), new(-3, 12.8f), new(-8, 9), new(-10.8f, 2)), shell, Vg.Darken(shell, 0.24f), L, 1.6f, 0.9f, -0.6f, -0.6f);
        for (var i = 0; i < 9; i++)
        {
            // Vetas de la cáscara.
            var q = (i / 4f) - 1;
            v.Stroke(q * 7.6f, -2.4f, q * 9.6f, 4, q * 3.4f, 12 - (MathF.Abs(q) * 2), Clear(i % 2 == 0 ? Vg.Darken(shell, 0.34f) : Vg.Lighten(shell, 0.5f), 0.5f), 0.7f, 0.1f);
        }

        v.Stroke(-10, -1.6f, 0, 1, 10, -1.6f, Clear(Umbra, 0.4f), 2.2f, 0.3f);
        v.Soft(-5, 3, 2.6f, 4.4f, White, 0.45f);
        Shine(v, -7.6f, 0.6f, -7.6f, 5, -4.4f, 8.8f, 1.2f);
        v.Stroke(8.8f, 3, 7, 8, 3, 11.8f, Clear(Vg.Lighten(shell, 0.7f), 0.6f), 0.8f);
        MogPainter.Solid(v, new Vector2(0, -7), Soft(new(-12.2f, -4.4f), new(-10.4f, -9), new(-5, -12), new(0, -12.8f), new(5, -12), new(10.4f, -9), new(12.2f, -4.4f), new(6, -3), new(0, -2.4f), new(-6, -3)), cap, Vg.Darken(cap, 0.26f), L, 1.6f, 0.9f, -0.4f, -0.7f);
        for (var row = 0; row < 3; row++)
        {
            for (var i = -2; i <= 2; i++)
            {
                var x = (i * 4.2f) + ((row % 2) * 2.1f);
                if (MathF.Abs(x) < 9.8f - (row * 2.2f))
                {
                    var y = -5.8f - (row * 2.4f);
                    v.Ellipse(x, y + 0.5f, 2, 1.4f, Vg.Lighten(cap, 0.1f + (row * 0.08f)), Clear(Vg.Darken(cap, 0.5f), 0.8f), 0.6f);
                    v.Ellipse(x - 0.5f, y + 0.1f, 0.9f, 0.4f, Clear(Vg.Lighten(cap, 0.6f), 0.85f));
                }
            }
        }

        v.Curve(0, -12.4f, 0.4f, -14.6f, 2.6f, -16, L, 3.2f);
        v.Curve(0, -12.4f, 0.4f, -14.6f, 2.4f, -15.8f, Vg.Lighten(cap, 0.2f), 1.6f);
    }

    /// <summary>Rayo amarillo de las cosas que dan energía.</summary>
    private static void Bolt(Vg v, float x, float y, float k, uint col, uint line = 0)
    {
        Vector2 P(float a, float b) => new(x + (a * k), y + (b * k));
        var pts = new[] { P(1.4f, -6), P(-3.4f, 1), P(-0.6f, 1), P(-1.6f, 6), P(3.4f, -1.4f), P(0.6f, -1.4f) };
        v.Fan(P(0, 0), pts, col, line == 0 ? L : line, 1);
    }

    /// <summary>Estrella gordita de puntas redondeadas, con volumen.</summary>
    private static void SoftStar(Vg v, float x, float y, float r, uint col, uint line, float thick)
    {
        var pts = new Vector2[10];
        for (var i = 0; i < 10; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.PI / 5) - (MathF.PI / 2));
            pts[i] = new Vector2(x + (c * r * (i % 2 == 0 ? 1 : 0.58f)), y + (s * r * (i % 2 == 0 ? 1 : 0.58f)));
        }

        MogPainter.Solid(v, new Vector2(x, y), Soft(pts), col, Vg.Darken(col, 0.18f), line, thick, 0.88f, -0.3f, -0.4f);
    }

    /// <summary>Envoltorio con las puntas en zigzag, tumbado y centrado (medio ancho <paramref name="w"/>).</summary>
    private static void Wrapper(Vg v, float x0, float x1, float h, uint col, bool left, bool right)
    {
        Block(v, x0, -h, x1, h, 1.4f, col, 1.4f, false);
        v.Line(x0 + 1.6f, -h + 1.8f, x1 - 1.6f, -h + 1.8f, Vg.Lighten(col, 0.55f), 1.2f);
        foreach (var (on, x, s) in new[] { (left, x0, -1), (right, x1, 1) })
        {
            if (!on)
                continue;
            Span<Vector2> z = stackalloc Vector2[8];
            z[0] = new Vector2(x, -h);
            for (var i = 0; i < 6; i++)
                z[i + 1] = new Vector2(x + (s * (i % 2 == 0 ? 3.4f : 2)), -h + (i * h * 0.4f));
            z[7] = new Vector2(x, h);
            v.Fan(new Vector2(x + s, 0), z, Vg.Darken(col, 0.14f), L, 1.1f);
            v.Line(x + (s * 0.8f), -h + 1.6f, x + (s * 0.8f), h - 1.6f, Vg.Darken(col, 0.3f), 0.8f);
        }
    }

    // ---------------- Comidas ----------------

    public static void Food(Vg v, string id, float time)
    {
        if (id.StartsWith("crop:", StringComparison.Ordinal))
        {
            var c = v;
            c.Scale *= 0.8f;
            Produce(c, id[5..], time);
            return;
        }

        if (CookingCatalog.OfDish(id) is { } recipe)
        {
            Dish(v, recipe, time);
            return;
        }

        switch (id)
        {
            case "kupo_nut":
                Table(v, 0, 14, 8);
                Kernel(v, Vg.Col(202, 136, 80), Vg.Col(134, 86, 52));
                Leaf(v, 0.8f, -13.4f, 8.6f, 0.1f, Herb);
                break;

            case "apple":
            {
                var skin = Vg.Col(224, 44, 50);
                Table(v, 0, 13.2f, 10);
                Skin(v, skin, 1.4f, new(0, -7.4f), new(5.4f, -9.8f), new(11.4f, -7), new(13.2f, 0), new(10.4f, 8.6f), new(4.6f, 13.2f), new(0, 11.8f), new(-4.6f, 13.2f), new(-10.4f, 8.6f), new(-13.2f, 0), new(-11.4f, -7), new(-5.4f, -9.8f));

                // Mejilla dorada y las vetas que bajan desde el rabito.
                v.Soft(4.6f, 3, 6, 7, Vg.Col(255, 176, 70), 0.6f);
                for (var i = 0; i < 17; i++)
                {
                    var q = (i / 8f) - 1;
                    var len = 4 + (Rnd(i, 150) * 9);
                    v.Stroke(q * 7.6f, -6.4f + (MathF.Abs(q) * 0.6f), q * 12.4f, -3 + (len * 0.3f), q * 11, -4 + len, Clear(i % 3 == 0 ? Vg.Col(255, 190, 110) : Vg.Col(140, 10, 30), 0.36f), 0.6f, 0.05f);
                }

                Specks(v, 0, 1.4f, 11, 9.6f, 34, Clear(Vg.Col(255, 226, 170), 0.85f), 0.3f, 4);

                // El hueco del rabito.
                v.Ellipse(0, -6.6f, 4.8f, 1.7f, Vg.Col(120, 24, 26, 180));
                v.Ellipse(0, -6.3f, 3.2f, 1, Vg.Col(120, 110, 40, 160));
                v.Stroke(0, -6, 0.2f, -10, 2.4f, -13.4f, L, 2.6f, 0.8f);
                v.Stroke(0, -6, 0.2f, -10, 2.4f, -13.4f, Vg.Col(140, 92, 56), 1.6f, 0.8f);
                v.Stroke(-0.3f, -7, -0.2f, -10, 1.9f, -13, Vg.Col(214, 164, 112), 0.5f);
                Leaf(v, 0.8f, -9.6f, 11, -0.42f, Herb);

                // Reflejo de ventana.
                v.Soft(-7, -2, 3, 5, White, 0.4f);
                v.Poly(new Vector2[] { new(-9.6f, -4), new(-7, -5.6f), new(-6.6f, -1), new(-9.4f, 0) }, Clear(White, 0.9f));
                v.Poly(new Vector2[] { new(-9.4f, 1), new(-6.7f, 0.1f), new(-6.7f, 2.6f), new(-8.8f, 3.6f) }, Clear(White, 0.75f));
                v.Stroke(11.4f, 3.4f, 9.4f, 8, 5.4f, 11, Clear(Vg.Col(255, 170, 150), 0.8f), 0.8f);

                // Gota de agua.
                v.Ellipse(3.4f, 6, 1.1f, 1.4f, Clear(White, 0.36f), Clear(White, 0.9f), 0.3f);
                v.Circle(3, 5.5f, 0.35f, White);
                break;
            }

            case "carrot":
                Table(v, 0, 14, 9);
                foreach (var (x, a) in new[] { (-6.4f, 0.24f), (6.4f, -0.24f), (0f, 0f) })
                {
                    var c = v.At(new Vector2(x, 1), a, 0.84f);
                    Produce(c, "coerthas_carrot", time);
                }

                MogPainter.Ribbon(v, 0, -5.4f, 0.4f, Vg.Col(94, 160, 236), L);
                break;

            case "bread":
            {
                var crust = Vg.Col(214, 142, 68);
                var crumb = Vg.Col(255, 226, 168);
                Table(v, 0, 11.4f, 13);
                var b = v.At(Vector2.Zero, -0.24f);
                Skin(b, crust, 1.4f, new(-15, 3), new(-13, -4), new(-6, -7.6f), new(2, -8.2f), new(10, -6.4f), new(15, -1), new(14, 5), new(8, 8.4f), new(-4, 9), new(-12, 7.6f));
                b.Stroke(-13, 5.4f, 0, 11, 13, 4.6f, Clear(Vg.Col(120, 58, 26), 0.5f), 3, 0.2f);
                for (var i = 0; i < 4; i++)
                {
                    // Cada corte: borde tostado, miga y sus alveolos.
                    var x = -9.4f + (i * 6.2f);
                    Skin(b, Vg.Col(172, 98, 42), 0.7f, new(x - 2, 3.4f), new(x - 0.8f, -3), new(x + 2.8f, -6.8f), new(x + 3.6f, -2), new(x + 1.6f, 3.2f));
                    Skin(b, crumb, 0, new(x - 1.2f, 2.8f), new(x, -2.6f), new(x + 2.7f, -5.8f), new(x + 2.8f, -2), new(x + 1.2f, 2.6f));
                    b.Stroke(x + 2.2f, -4.6f, x + 1.8f, -1.4f, x + 0.4f, 2.2f, Clear(Vg.Col(222, 162, 92), 0.9f), 0.9f, 0.2f);
                    for (var k = 0; k < 6; k++)
                        b.Ellipse(x + 0.6f + ((Rnd(k, 160 + i) - 0.3f) * 1.4f), 1.6f - (k * 1.2f), 0.34f, 0.24f, Clear(Vg.Col(206, 142, 76), 0.9f));
                }

                // Harina por encima y costra agrietada.
                for (var i = 0; i < 40; i++)
                    b.Ellipse(-12.6f + (Rnd(i, 170) * 25), -4.6f + (Rnd(i, 171) * 10), 0.24f + (Rnd(i, 172) * 0.4f), 0.2f + (Rnd(i, 173) * 0.2f), Clear(Vg.Col(255, 250, 236), 0.85f));
                for (var i = 0; i < 5; i++)
                    b.Stroke(-11 + (i * 5), 6.4f, -10 + (i * 5), 5.4f, -8.6f + (i * 5), 6.2f, Clear(Vg.Col(120, 58, 26), 0.6f), 0.45f);
                Shine(b, -13, -1.6f, -10, -5.8f, -4, -7, 0.8f, 0.7f);

                // Una espiga al lado.
                v.Stroke(2, 14.4f, 8, 12, 12.8f, 4, Vg.Mix(L, Vg.Col(180, 130, 50), 0.3f), 1.8f, 0.5f);
                v.Stroke(2, 14.4f, 8, 12, 12.8f, 4, Vg.Col(224, 182, 88), 1, 0.5f);
                for (var i = 0; i < 9; i++)
                {
                    var t = i / 2;
                    var p = new Vector2(8.6f + (t * 1.1f), 10.8f - (t * 1.8f));
                    var side = i % 2 == 0 ? new Vector2(-1, -3.6f) : new Vector2(3.4f, -1.2f);
                    if (i == 8)
                        side = new Vector2(1.6f, -3.4f);
                    v.Line(p.X + side.X, p.Y + side.Y, p.X + (side.X * 1.8f), p.Y + (side.Y * 1.8f), Vg.Col(206, 158, 66), 0.5f);
                    MogPainter.Feather(v, p, p + side, 1.1f, i % 3 == 0 ? Vg.Col(255, 222, 128) : Vg.Col(244, 194, 88), L, 0.6f);
                }

                break;
            }

            case "milk":
            {
                var blue = Vg.Col(84, 150, 232);
                Table(v, 1, 14.4f, 10);
                v.Poly(new Vector2[] { new(4.6f, -5), new(10.4f, -7), new(10.4f, 11.4f), new(4.6f, 14.6f) }, Vg.Col(206, 214, 238), L, 1.2f);
                v.Fan(new Vector2(7.4f, 10), new Vector2[] { new(4.6f, 6.4f), new(6.4f, 7.4f), new(8.4f, 4.6f), new(10.4f, 5.4f), new(10.4f, 11.4f), new(4.6f, 14.6f) }, Vg.Darken(blue, 0.26f), L, 0.8f);
                v.Rect(-9, -5, 4.6f, 14.6f, Vg.Col(253, 253, 255), L, 1.3f);

                // Oleaje de leche.
                v.Fan(new Vector2(-2, 11), new Vector2[] { new(-9, 7), new(-7.4f, 5.8f), new(-5.6f, 5.6f), new(-3.6f, 6.6f), new(-2.2f, 7.8f), new(-0.4f, 8.8f), new(1.2f, 8.7f), new(3, 7.4f), new(4.6f, 6.4f), new(4.6f, 14.6f), new(-9, 14.6f) }, blue, L, 0.9f);
                v.Stroke(-8.4f, 7.6f, -5, 5, -2, 8.8f, Clear(White, 0.85f), 0.7f);
                v.Stroke(-1.4f, 9.4f, 1.4f, 10, 4, 7.8f, Clear(White, 0.85f), 0.7f);
                v.Poly(new Vector2[] { new(4.6f, -5), new(5.8f, -12), new(10.4f, -7) }, Vg.Darken(blue, 0.34f), L, 1);
                v.Poly(new Vector2[] { new(4.6f, -5), new(5.4f, -9.6f), new(7.4f, -6) }, Vg.Darken(blue, 0.18f));
                v.Poly(new Vector2[] { new(-9, -5), new(4.6f, -5), new(5.8f, -12), new(-6, -12) }, blue, L, 1.2f);
                v.Poly(new Vector2[] { new(-7.4f, -6.2f), new(-5, -11), new(-3.4f, -11), new(-5.4f, -6.2f) }, Clear(White, 0.5f));
                v.Poly(new Vector2[] { new(-6.2f, -15.6f), new(5.8f, -15.6f), new(5.8f, -12), new(-6.2f, -12) }, Vg.Lighten(blue, 0.3f), L, 1.2f);
                for (var i = 0; i < 9; i++)
                    v.Line(-5 + (i * 1.24f), -15, -5 + (i * 1.24f), -12.6f, Clear(Vg.Darken(blue, 0.2f), 0.5f), 0.4f);

                v.Line(-7.8f, -3.4f, -7.8f, 4.4f, Vg.Col(214, 226, 250), 1.2f);
                v.Line(-9, -4.2f, 4.6f, -4.2f, Clear(blue, 0.35f), 0.8f);
                MogFace(v.At(new Vector2(-2.2f, 1.4f)), 0.5f, Red, true);
                foreach (var (x, y, r1) in new[] { (-6f, 11.6f, 1.1f), (1.6f, 12, 0.8f), (-2.6f, 12.4f, 0.5f) })
                {
                    v.Circle(x, y, r1, Vg.Lighten(blue, 0.45f), Clear(White, 0.8f), 0.3f);
                    v.Circle(x - (r1 * 0.3f), y - (r1 * 0.3f), r1 * 0.26f, White);
                }

                // Gotas de frío.
                foreach (var (x, y) in new[] { (3.2f, 0f), (-8f, 9.6f), (2.6f, 4.6f), (8f, 1f) })
                    v.Ellipse(x, y, 0.45f, 0.66f, Vg.Col(196, 222, 255), Vg.Col(120, 156, 210), 0.3f);
                break;
            }

            case "tea":
            {
                Dishware(v, 11.6f, 14.4f, Cream, Vg.Col(240, 130, 156));
                Mug(v, 10, -4, 11.6f, Cream, Vg.Col(196, 108, 44));

                // Filo dorado, guirnalda de flores y rodaja de limón.
                v.Arc(0, -4, 9.7f, 3, 0.1f, 3, Vg.Darken(Gold, 0.1f), 0.7f);
                v.Stroke(-8.8f, 6.4f, -2, 9, 8.8f, 5, Vg.Col(110, 168, 96), 0.7f, 0.3f);
                foreach (var (x, y, a) in new[] { (-6.6f, 7f, -2.4f), (-3.6f, 7.8f, 0.7f), (4.4f, 6.6f, -1.2f), (6.8f, 5.8f, 0.6f) })
                    Sprig(v, x, y, 2.6f, a, Vg.Col(110, 180, 96));
                MogPainter.Blossom(v, 1, 5.4f, 3.4f, Vg.Col(255, 146, 172), Gold, Vg.Col(166, 60, 96));
                MogPainter.Blossom(v, -5, 5, 1.7f, Vg.Col(255, 196, 206), Gold, Vg.Col(166, 60, 96));
                MogPainter.Blossom(v, 6, 3, 1.5f, Vg.Col(255, 196, 206), Gold, Vg.Col(166, 60, 96));
                Wheel(v, 3.6f, -3, 3, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), 0.2f, 0.42f);
                v.Curve(-6, -3.4f, -12, -3, -12, 3, Vg.Col(120, 90, 80), 0.6f);
                v.Poly(new Vector2[] { new(-14.2f, 3), new(-12, 1.2f), new(-9.8f, 3), new(-9.8f, 8.4f), new(-14.2f, 8.4f) }, Vg.Col(255, 214, 110), L, 0.9f);
                v.Circle(-12, 3, 0.4f, L);
                v.Heart(-12, 5.8f, 1.4f, Red);

                // Cucharilla en el plato.
                v.Line(5.6f, 14.4f, 13.4f, 11.4f, Vg.Col(120, 90, 50), 1.6f);
                v.Line(5.6f, 14.4f, 13.4f, 11.4f, Gold, 0.9f);
                v.Ellipse(4.6f, 14.6f, 1.8f, 0.9f, Gold, Vg.Col(120, 90, 50), 0.5f);
                Steam(v, 0, -7, time);
                break;
            }

            case "onigiri":
            {
                Table(v, 0, 13, 12);
                Skin(v, Vg.Col(255, 254, 250), 1.5f, new(0, -14), new(4.6f, -11), new(10, -1), new(14, 7), new(12, 11.6f), new(5, 12.8f), new(-5, 12.8f), new(-12, 11.6f), new(-14, 7), new(-10, -1), new(-4.6f, -11));

                // Los granos, uno a uno.
                for (var i = 0; i < 120; i++)
                {
                    var y = -12 + (((i * 0.618034f) % 1) * 23.4f);
                    var half = MathF.Min(12, 2 + ((y + 13) * 0.6f));
                    var x = ((((i * 0.754878f) % 1) * 2) - 1) * half;
                    if (MathF.Abs(x) < 6.8f && MathF.Abs(y + 0.4f) < 3.8f)
                        continue;
                    var g = v.At(new Vector2(x, y), Rnd(i, 182) * 3.1f);
                    g.Ellipse(0.14f, 0.24f, 0.98f, 0.5f, Vg.Col(206, 206, 222, 215));
                    g.Ellipse(0, 0, 0.92f, 0.42f, White);
                }

                Berry(v, 0, -9.4f, 2.2f, Vg.Col(222, 58, 74));

                // Alga con sus fibras.
                var nori = Vg.Col(38, 70, 54);
                Skin(v, nori, 1.2f, new(-6.8f, 4.6f), new(0, 4), new(6.8f, 4.6f), new(6.4f, 13), new(0, 13.8f), new(-6.4f, 13));
                for (var i = 0; i < 26; i++)
                {
                    var (x, y) = (-5.6f + (Rnd(i, 184) * 11.2f), 5.6f + (Rnd(i, 185) * 6.8f));
                    var (s, c) = MathF.SinCos(Rnd(i, 186) * 3.1f);
                    v.Line(x - (c * 0.8f), y - (s * 0.8f), x + (c * 0.8f), y + (s * 0.8f), Clear(i % 2 == 0 ? Vg.Lighten(nori, 0.4f) : Vg.Darken(nori, 0.5f), 0.7f), 0.35f);
                }

                Shine(v, -5.4f, 11.6f, -5.8f, 8, -5.2f, 5.8f, 0.6f, 0.5f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Ellipse(s * 4.2f, -1.2f, 1.3f, 1.8f, Vg.Col(44, 30, 44));
                    v.Circle((s * 4.2f) - 0.4f, -1.9f, 0.55f, White);
                    v.Circle((s * 4.2f) + 0.4f, -0.5f, 0.26f, White);
                    v.Soft(s * 7.2f, 1.6f, 2, 1.2f, Vg.Col(255, 130, 150), 0.9f);
                }

                v.Arc(-0.9f, 0.4f, 0.9f, 0.9f, 0.1f, 3, L, 0.8f);
                v.Arc(0.9f, 0.4f, 0.9f, 0.9f, 0.1f, 3, L, 0.8f);
                break;
            }

            case "fish":
                Dishware(v, 7, 16.2f, China, Vg.Col(92, 156, 222));
                for (var i = 0; i < 5; i++)
                    Ruffle(v, new Vector2(-5 + (i * 2.6f), 7.6f), new Vector2(-12.4f + (i * 5.6f), i % 2 == 0 ? 10.4f : 3), 2.3f, i % 2 == 0 ? Vg.Col(98, 174, 76) : Vg.Col(130, 198, 92), i);
                Under(v, 0, 6.4f, 12.4f, 2.6f, 0.4f);
                Cooked(v.At(new Vector2(-0.4f, 2.4f), -0.06f, 0.98f), Vg.Col(116, 166, 214), true);
                Wheel(v, 7, 9.8f, 3.6f, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), 0.3f, 0.74f);
                Wheel(v, 11, 8.6f, 2.8f, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), 0.7f, 0.74f);
                Leaf(v, -4, 10.6f, 5.6f, -0.2f, Herb);
                foreach (var (x, y) in new[] { (-9.6f, 9f), (-7f, 10.2f), (1.8f, 11f) })
                    Berry(v, x, y, 1.1f, Vg.Col(222, 58, 60));
                Specks(v, 0, 2.6f, 10.4f, 2.6f, 12, Vg.Col(60, 96, 44), 0.3f, 6);
                Steam(v, 0, -7, time);
                break;

            case "salad":
            {
                Table(v, 0, 14, 11);
                v.Ellipse(0, 1.4f, 14.6f, 4.6f, Vg.Darken(Oak, 0.44f), L, 1.1f);
                Greens(v, -8.4f, -2.8f, 6, Vg.Col(98, 178, 70));
                Greens(v, 8.4f, -3, 6, Vg.Col(86, 164, 78), 2);
                Greens(v, 0, -5.4f, 6.8f, Vg.Col(138, 206, 86), 4);
                Slice(v, -6, -3.6f, 4, 0.9f, Red);
                Coin(v, 9, -2.4f, 3.2f, Vg.Col(78, 160, 84), Vg.Col(214, 242, 178), 0.86f, true);
                Coin(v, 6.2f, -6.4f, 2.7f, Vg.Col(78, 160, 84), Vg.Col(214, 242, 178), 0.86f, true);
                Egg(v, 0.8f, -4.6f, 4.2f, -0.3f);
                Slice(v, -1.6f, -0.4f, 3, 0.84f, Vg.Col(246, 92, 62));

                // Aros de cebolla, aceitunas y maíz.
                foreach (var (x, y) in new[] { (4.4f, -1.4f), (-9.6f, -0.8f) })
                {
                    v.Arc(x, y, 2.2f, 1.6f, 0, MathF.Tau, Vg.Col(116, 40, 110), 1.1f);
                    v.Arc(x, y, 2.2f, 1.6f, 0, MathF.Tau, Vg.Col(240, 206, 240), 0.6f);
                }

                foreach (var (x, y) in new[] { (7.4f, 0.2f), (-5f, -7f) })
                {
                    v.Ellipse(x, y, 1.5f, 1.2f, Vg.Col(74, 62, 84), L, 0.6f);
                    v.Ellipse(x + 0.1f, y, 0.6f, 0.46f, Vg.Col(226, 74, 60));
                    v.Ellipse(x - 0.6f, y - 0.5f, 0.36f, 0.2f, White);
                }

                for (var i = 0; i < 8; i++)
                {
                    var (x, y) = (-9.4f + (i * 2.7f), 0.4f + (MathF.Sin(i * 2.2f) * 1.3f));
                    v.Ellipse(x, y, 0.9f, 0.76f, Vg.Col(255, 214, 66), Vg.Col(172, 112, 24), 0.4f);
                    v.Ellipse(x - 0.26f, y - 0.24f, 0.3f, 0.2f, White);
                }

                // Cuenco de madera con sus anillos.
                Skin(v, Oak, 1.4f, new(-15, 1), new(-6, 4.4f), new(6, 4.4f), new(15, 1), new(13.6f, 7.4f), new(8, 12.8f), new(0, 14), new(-8, 12.8f), new(-13.6f, 7.4f));
                for (var i = 0; i < 4; i++)
                    v.Stroke(-13.4f + (i * 1.3f), 4.6f + (i * 2), 0, 9 + (i * 2.1f), 13.4f - (i * 1.3f), 4.6f + (i * 2), Clear(Vg.Darken(Oak, 0.36f), 0.55f), 0.5f, 0.2f);
                v.Ellipse(-4.6f, 9.8f, 1.9f, 0.9f, 0, Clear(Vg.Darken(Oak, 0.36f), 0.6f), 0.45f);
                v.Ellipse(-4.6f, 9.8f, 0.8f, 0.34f, Clear(Vg.Darken(Oak, 0.36f), 0.6f));
                v.Stroke(-14.2f, 2, 0, 7.2f, 14.2f, 2, Vg.Lighten(Oak, 0.5f), 1.1f, 0.6f);
                Shine(v, -12.6f, 5.4f, -11.6f, 9, -7.4f, 11.8f, 0.8f, 0.5f);
                break;
            }

            case "ramen":
            {
                var bowl = Vg.Col(214, 52, 50);
                var soup = Vg.Col(240, 176, 84);
                Chopsticks(v, 15.4f, -15, 4, -2, Vg.Col(120, 62, 44));
                Basin(v, -1.6f, 15.2f, 13.6f, bowl, soup);

                // Alga, fideos, huevo, naruto, brotes y panceta.
                var nori = Vg.Col(42, 74, 56);
                Skin(v, nori, 1, new(-12.6f, -11.6f), new(-6.8f, -12.8f), new(-5, -2), new(-10.6f, -0.6f));
                for (var i = 0; i < 12; i++)
                {
                    var (x, y) = (-11 + (Rnd(i, 190) * 4.4f), -10.6f + (Rnd(i, 191) * 8));
                    v.Line(x, y, x + 0.9f, y + 0.4f - (Rnd(i, 192) * 0.9f), Clear(Vg.Lighten(nori, 0.4f), 0.7f), 0.35f);
                }

                for (var i = 0; i < 9; i++)
                {
                    var x = -8.6f + (i * 1.9f);
                    var up = -4 - (MathF.Sin(i * 1.4f) * 1.5f);
                    v.Curve(x, 1.4f, x + 1.4f, up, x + 4.4f, 1, Vg.Col(172, 104, 34), 1.7f);
                    v.Curve(x, 1.4f, x + 1.4f, up, x + 4.4f, 1, Vg.Col(255, 226, 136), 1.05f);
                    v.Curve(x + 0.2f, 0.8f, x + 1.4f, up - 0.2f, x + 3.8f, 0.2f, Clear(White, 0.65f), 0.3f);
                }

                Under(v, 9, -2, 3.8f, 2.4f);
                v.Ellipse(9.2f, -2.2f, 3.8f, 2.6f, Vg.Col(170, 84, 54), L, 0.8f);
                v.Ellipse(9.2f, -2.4f, 3.2f, 2.1f, Vg.Col(228, 156, 122));
                v.Arc(9.2f, -2.4f, 2.3f, 1.4f, 2.4f, 6, Vg.Col(255, 226, 204), 0.9f);
                v.Arc(9.2f, -2.4f, 1.1f, 0.6f, 0, 4, Vg.Col(255, 226, 204), 0.6f);
                Egg(v, -4.4f, -4, 3.9f, 0.2f);

                // Naruto con su espiral.
                Under(v, 3.2f, -4.4f, 3.4f, 3);
                Span<Vector2> gear = stackalloc Vector2[36];
                for (var i = 0; i < 36; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 36);
                    var r1 = 3.3f + (MathF.Cos(i * MathF.Tau / 4) * 0.28f);
                    gear[i] = new Vector2(3.2f + (c * r1), -4.8f + (s * r1));
                }

                v.Fan(new Vector2(3.2f, -4.8f), gear, White, L, 0.8f);
                for (var i = 0; i < 22; i++)
                {
                    var (a0, a1) = (i * 0.44f, (i + 1.1f) * 0.44f);
                    var (r0, r1) = (0.2f + (i * 0.1f), 0.2f + ((i + 1.1f) * 0.1f));
                    v.Line(3.2f + (MathF.Cos(a0) * r0), -4.8f + (MathF.Sin(a0) * r0), 3.2f + (MathF.Cos(a1) * r1), -4.8f + (MathF.Sin(a1) * r1), Vg.Col(248, 96, 142), 0.75f);
                }

                Greens(v, -0.4f, -1.2f, 2.4f, Vg.Col(92, 168, 74), 2);
                Broth(v, -1.6f, 15.2f, soup);
                foreach (var (x, y) in new[] { (-8f, 0.6f), (-4f, 1.8f), (0.4f, 2.4f), (4.6f, 1.6f), (8.4f, 0.8f), (2.4f, 0.8f) })
                {
                    v.Ellipse(x, y, 1, 0.62f, Vg.Col(196, 236, 150), Vg.Col(64, 134, 56), 0.5f);
                    v.Ellipse(x, y, 0.36f, 0.22f, Vg.Col(104, 172, 80));
                }

                // Greca blanca del cuenco, en espiral cuadrada.
                v.Stroke(-13.6f, 3.6f, 0, 9.4f, 13.6f, 3.6f, Vg.Col(255, 226, 206), 0.6f, 0.5f);
                v.Stroke(-10.6f, 8.8f, 0, 13.6f, 10.6f, 8.8f, Vg.Col(255, 226, 206), 0.6f, 0.5f);
                for (var i = -3; i <= 3; i++)
                {
                    var g = v.At(new Vector2(i * 3.4f, 8.7f - (i * i * 0.27f)), i * -0.11f, 0.9f);
                    var ink = Vg.Col(255, 232, 214);
                    g.Line(-1.4f, 1.2f, -1.4f, -1.2f, ink, 0.5f);
                    g.Line(-1.4f, -1.2f, 1.3f, -1.2f, ink, 0.5f);
                    g.Line(1.3f, -1.2f, 1.3f, 0.8f, ink, 0.5f);
                    g.Line(1.3f, 0.8f, -0.5f, 0.8f, ink, 0.5f);
                    g.Line(-0.5f, 0.8f, -0.5f, -0.3f, ink, 0.5f);
                }

                Steam(v, -1, -9, time);
                break;
            }

            case "cookie":
            {
                var dough = Vg.Col(224, 160, 86);
                Table(v, 0, 12.8f, 11);
                Skin(v, dough, 1.4f, new(-2, -13), new(4, -12.4f), new(5, -8), new(9.4f, -7.6f), new(10.4f, -3), new(13.4f, -0.6f), new(12.4f, 5.6f), new(7.6f, 11), new(1, 13), new(-6, 11.8f), new(-11.4f, 7), new(-13.2f, 0), new(-11, -7.2f), new(-7, -11.4f));

                // Borde tostado, grietas y poros.
                v.Arc(0, 0, 12, 12, -0.1f, 4.4f, Clear(Vg.Col(166, 92, 38), 0.5f), 1.8f);
                v.Soft(-3, -2, 7, 6.4f, Vg.Col(255, 222, 152), 0.7f);
                Specks(v, 0, 0, 11, 11, 60, Clear(Vg.Col(164, 96, 44), 0.7f), 0.3f, 5);
                Specks(v, -0.3f, -0.3f, 11, 11, 34, Clear(Vg.Col(255, 236, 190), 0.8f), 0.26f, 9);
                foreach (var (x0, y0, cx, cy, x1, y1) in new[] { (-9f, -3f, -7f, -1.6f, -4.4f, -2f), (2f, 1f, 4f, 3.4f, 3f, 5.4f), (-3f, 5.6f, -1.6f, 7.4f, 1f, 7.6f), (6f, -4.6f, 6.6f, -2f, 9f, -1.4f) })
                {
                    v.Stroke(x0, y0, cx, cy, x1, y1, Clear(Vg.Col(140, 76, 34), 0.8f), 0.7f, 0.1f);
                    v.Stroke(x0, y0 + 0.5f, cx, cy + 0.5f, x1, y1 + 0.5f, Clear(Vg.Col(255, 232, 180), 0.7f), 0.4f, 0.1f);
                }

                foreach (var (x, y, r, a) in new[] { (-5.4f, -6f, 2.5f, 0.2f), (0.9f, -4.4f, 2f, -0.3f), (-8f, 1.8f, 2f, 0.4f), (-1f, 2.6f, 2.7f, -0.1f), (6.6f, 1.4f, 2.2f, 0.3f), (3.6f, 8f, 2.1f, 0.1f), (-4.8f, 8.2f, 1.9f, -0.4f), (9.4f, 5.4f, 1.3f, 0f) })
                    Chunk(v, x, y, r, Choco, a);

                // Marca del mordisco y migas.
                v.Stroke(4.2f, -11.8f, 4, -8.4f, 8.8f, -7.4f, Clear(Vg.Col(255, 232, 176), 0.9f), 1.2f);
                v.Stroke(9.2f, -6.8f, 9.4f, -3.4f, 12.6f, -1, Clear(Vg.Col(255, 232, 176), 0.9f), 1.2f);
                foreach (var (x, y, r) in new[] { (9f, -11f, 1.2f), (12.6f, -8f, 0.9f), (12f, -12.6f, 0.7f), (13.6f, -4.6f, 0.6f) })
                    Skin(v, dough, 0.6f, new(x - r, y), new(x, y - r), new(x + r, y - (r * 0.2f)), new(x + (r * 0.4f), y + r));
                Shine(v, -11, -2.6f, -9.6f, -8, -5, -10.6f, 0.8f, 0.6f);
                break;
            }

            case "icecream":
            {
                var cone = Vg.Col(232, 166, 88);
                v.Rotation = MathF.Sin(time * 1.6f) * 0.03f;

                // Cucurucho con su rejilla en relieve y el papelito de abajo.
                v.Poly(new Vector2[] { new(-8.4f, 0), new(8.4f, 0), new(1.2f, 15.6f), new(0, 16.4f), new(-1.2f, 15.6f) }, cone, L, 1.3f);
                for (var i = 0; i < 6; i++)
                {
                    var k = i * 2.7f;
                    foreach (var s in new[] { -1f, 1f })
                    {
                        var (x0, y0) = (s * (-7.4f + k), 0.8f);
                        var len = 14.6f - (k * 0.98f);
                        var (x1, y1) = (x0 + (s * len * 0.47f), y0 + len);
                        if (len < 2)
                            continue;
                        v.Line(x0, y0, x1, y1, Clear(Vg.Darken(cone, 0.4f), 0.85f), 0.75f);
                        v.Line(x0 - 0.35f, y0 + 0.3f, x1 - 0.35f, y1 + 0.3f, Clear(Vg.Lighten(cone, 0.6f), 0.75f), 0.35f);
                    }
                }

                v.Poly(new Vector2[] { new(4.4f, 1), new(8, 1), new(1.2f, 15), new(0.6f, 15) }, Clear(Vg.Col(130, 66, 26), 0.3f));
                Skin(v, White, 0.9f, new(-4.6f, 8), new(-3, 9.2f), new(-1.4f, 8.2f), new(0, 9.4f), new(1.6f, 8.2f), new(3, 9.2f), new(4.6f, 8), new(1.2f, 15.6f), new(0, 16.6f), new(-1.2f, 15.6f));
                foreach (var (x, y) in new[] { (-1.4f, 10.8f), (1.4f, 11f), (0f, 13.2f) })
                    v.Heart(x, y, 0.85f, Vg.Col(246, 110, 146));

                // Barquillo relleno.
                var w = v.At(new Vector2(6.6f, -11), 0.5f);
                Round(w, -1.7f, -6, 1.7f, 5, 0.7f, Vg.Col(222, 154, 88), L, 1);
                for (var i = 0; i < 5; i++)
                    w.Stroke(-1.6f, -3.6f + (i * 2), 0, -4.4f + (i * 2), 1.6f, -5.2f + (i * 2), Vg.Col(130, 72, 40), 0.6f, 0.6f);
                w.Ellipse(0, -6, 1.6f, 0.6f, Choco, L, 0.6f);
                w.Line(-1, -4.6f, -1, 4, Clear(White, 0.7f), 0.4f);

                // Bola de vainilla y bola de fresa que chorrea.
                var top = Vg.Col(255, 240, 200);
                Skin(v, top, 1.2f, new(-6.6f, -7), new(-5.2f, -11.6f), new(0, -14.2f), new(5.2f, -11.6f), new(6.6f, -7), new(3, -5), new(-3, -5));
                Specks(v, 0, -9.4f, 5.4f, 3.6f, 20, Clear(Vg.Col(96, 62, 40), 0.8f), 0.2f, 3);
                for (var i = 0; i < 3; i++)
                    v.Stroke(-4.6f, -10.4f + (i * 1.7f), 0, -11.8f + (i * 1.7f), 5, -9.6f + (i * 1.6f), Clear(i % 2 == 0 ? White : Vg.Col(222, 184, 130), 0.6f), 0.6f, 0.1f);
                var pink = Vg.Col(255, 142, 176);
                Under(v, 0, -7, 7, 2, 0.4f);
                Skin(v, pink, 1.3f, new(-9.4f, -0.6f), new(-8.2f, -5), new(-3, -8), new(3, -8), new(8.2f, -5), new(9.4f, -0.6f), new(7.4f, 1.6f), new(5, 1.4f), new(2.6f, 2), new(0, 1.6f), new(-3.6f, 2), new(-6.4f, 1.4f));
                for (var i = 0; i < 8; i++)
                    v.Ellipse(-7.6f + (i * 2.2f), 0.9f + (i % 2 * 0.4f), 1.4f, 1, Vg.Lighten(pink, 0.1f), Clear(Vg.Darken(pink, 0.36f), 0.8f), 0.45f);
                foreach (var (x, len) in new[] { (-4.6f, 3.4f), (2.4f, 5f), (6.4f, 2.4f) })
                    Drip(v, x, 1, len, 1.2f, pink);
                Specks(v, 0, -3, 7.4f, 3.6f, 14, Clear(Vg.Col(206, 40, 90), 0.75f), 0.36f, 6);
                v.Soft(-4, -5, 3, 2, White, 0.6f);
                Shine(v, -7.8f, -2, -7, -5, -3.6f, -6.8f, 0.9f);
                foreach (var (x, y, a, c) in new[] { (-3.4f, -2.4f, 0.5f, 1), (2.6f, -5.4f, -0.6f, 2), (5.4f, -2f, 0.9f, 3), (0f, -1.4f, -0.2f, 2), (-1.6f, -11.4f, 0.6f, 3), (2.6f, -10f, -0.7f, 1), (-6f, -0.6f, 1.2f, 3), (3f, -0.4f, 0.4f, 1), (-0.6f, -5.6f, 1.4f, 1), (-3.8f, -8.6f, 1f, 2) })
                {
                    var (s, q) = MathF.SinCos(a);
                    var tint = c == 1 ? Vg.Col(84, 180, 244) : c == 2 ? Vg.Col(255, 220, 70) : Vg.Col(110, 210, 116);
                    v.Line(x - q, y - s, x + q, y + s, Vg.Darken(tint, 0.45f), 1.2f);
                    v.Line(x - (q * 0.85f), y - (s * 0.85f), x + (q * 0.85f), y + (s * 0.85f), tint, 0.8f);
                    v.Line(x - (q * 0.5f), y - (s * 0.5f) - 0.2f, x + (q * 0.3f), y + (s * 0.3f) - 0.2f, White, 0.25f);
                }

                Cherry(v, -0.6f, -14.6f, 2.4f);
                v.Rotation = 0;
                break;
            }

            case "pudding":
            {
                var wob = MathF.Sin(time * 3) * 0.7f;
                var egg = Vg.Col(255, 206, 92);
                Dishware(v, 10.4f, 15.6f, China, Vg.Col(250, 160, 184));
                Under(v, 0, 11, 11, 2.4f, 0.5f);

                // Charquito de caramelo.
                Syrup(v, Vg.Col(170, 84, 26), new(-13, 10.6f), new(-8, 8.4f), new(8, 8.4f), new(13.2f, 10.8f), new(9, 13.4f), new(2, 13.2f), new(-3, 14.4f), new(-9, 13.4f));
                Skin(v, egg, 1.3f, new(-7.4f + wob, -7), new(0, -7.6f), new(7.4f + wob, -7), new(9.6f + (wob * 0.5f), 1), new(11.4f, 9.6f), new(6, 11.8f), new(-6, 11.8f), new(-11.4f, 9.6f), new(-9.6f + (wob * 0.5f), 1));

                // Las ondas del molde y la luz que lo atraviesa.
                for (var i = -3; i <= 3; i++)
                {
                    v.Stroke((i * 2.4f) + wob, -5, (i * 2.9f) + (wob * 0.5f), 2, i * 3.4f, 11 - (MathF.Abs(i) * 0.3f), Clear(Vg.Col(214, 134, 34), 0.5f), 1, 0.2f);
                    v.Stroke((i * 2.4f) + wob - 0.8f, -5, (i * 2.9f) + (wob * 0.5f) - 0.9f, 2, (i * 3.4f) - 1, 10.6f - (MathF.Abs(i) * 0.3f), Clear(Vg.Col(255, 244, 186), 0.6f), 0.7f, 0.2f);
                }

                v.Soft(5, 7, 5, 3.4f, Vg.Col(255, 246, 190), 0.55f);
                Specks(v, 0, 4, 8.4f, 6, 18, Clear(Vg.Col(196, 120, 40), 0.6f), 0.24f, 7);
                var caramel = Vg.Col(158, 74, 24);
                Skin(v, caramel, 1.1f, new(-8 + wob, -7.4f), new(-4 + wob, -9.4f), new(4 + wob, -9.4f), new(8 + wob, -7.4f), new(8.8f + wob, -3), new(6.8f + wob, -1.6f), new(4.6f + wob, -4), new(2.4f + wob, 1.4f), new(-0.4f + wob, -3.6f), new(-3.4f + wob, -1), new(-5.6f + wob, -4), new(-8 + wob, -3));
                v.Soft(-1 + wob, -6.6f, 5.4f, 1.6f, Vg.Col(240, 150, 60), 0.7f);
                foreach (var (x, y) in new[] { (2.4f, 0.4f), (-3.4f, -1.8f), (6.8f, -2.4f) })
                    v.Ellipse(x + wob - 0.3f, y, 0.4f, 0.7f, Clear(White, 0.9f));
                Shine(v, -7 + wob, -6.2f, -3 + wob, -8.4f, 3 + wob, -8.2f, 0.7f);
                Shine(v, -8.6f + (wob * 0.6f), 1, -9.6f, 5, -9.8f, 8.6f, 1);
                Whip(v, wob * 1.2f, -9.2f, 4.3f);
                Cherry(v, 0.4f + (wob * 1.4f), -15, 2.2f);
                Leaf(v, 3 + (wob * 1.2f), -10, 4, -0.5f, Herb);
                break;
            }

            case "cake":
            {
                var sponge = Vg.Col(255, 212, 128);
                Dishware(v, 10.6f, 15.8f, China, Vg.Col(255, 160, 190));
                Under(v, 0, 10, 13, 3, 0.5f);

                // Corte (izquierda) y costado con nata (derecha).
                v.Poly(new Vector2[] { new(-13, -2), new(3, 2), new(3, 13), new(-13, 8.4f) }, sponge, L, 1.2f);
                v.Poly(new Vector2[] { new(3, 2), new(13, -4), new(13, 6.4f), new(3, 13) }, Vg.Col(255, 232, 238), L, 1.2f);
                for (var i = 0; i < 70; i++)
                {
                    var t = Rnd(i, 200);
                    var y = (Rnd(i, 201) * 10) - 1.6f;
                    v.Ellipse(-12.4f + (t * 14.8f), y + (t * 4.1f), 0.24f + (Rnd(i, 202) * 0.3f), 0.2f + (Rnd(i, 203) * 0.2f), Clear(i % 3 == 0 ? Vg.Col(255, 240, 196) : Vg.Col(206, 142, 60), 0.75f));
                }

                // Las dos capas de nata con sus fresas cortadas.
                v.Poly(new Vector2[] { new(-13, 1.4f), new(3, 5.6f), new(3, 9), new(-13, 4.4f) }, Vg.Col(255, 250, 244), Vg.Col(206, 160, 130), 0.5f);
                for (var i = 0; i < 5; i++)
                {
                    var s = v.At(new Vector2(-11.2f + (i * 3.1f), 3.4f + (i * 0.86f)), 0.27f);
                    Skin(s, Vg.Col(226, 42, 60), 0.6f, new(-1.3f, -0.8f), new(0, -1.3f), new(1.3f, -0.8f), new(0.8f, 0.6f), new(0, 1.4f), new(-0.8f, 0.6f));
                    s.Ellipse(0, -0.1f, 0.6f, 0.7f, Vg.Col(255, 190, 186));
                    s.Line(0, -0.8f, 0, 0.6f, White, 0.3f);
                }

                v.Poly(new Vector2[] { new(-13, -4.4f), new(3, -0.4f), new(3, 2.6f), new(-13, -1.6f) }, Vg.Col(255, 246, 248), L, 0.8f);
                v.Poly(new Vector2[] { new(-13, -4.4f), new(6, -9.4f), new(13, -6), new(3, -0.4f) }, Vg.Col(255, 222, 232), L, 1.2f);
                v.Soft(-1, -5.4f, 6, 2, White, 0.8f);
                v.Stroke(-10.6f, -4.5f, 0, -7.4f, 6, -8.6f, White, 0.7f);

                // Peine de la nata en el costado y chorretones.
                for (var i = 0; i < 4; i++)
                    v.Stroke(3.6f, 5 + (i * 2.2f), 8, 3 + (i * 2), 12.4f, -0.6f + (i * 2), Clear(Vg.Col(226, 150, 176), 0.6f), 0.6f, 0.6f);
                foreach (var (x, y, len) in new[] { (5.4f, 0.6f, 2.6f), (8f, -1f, 4.2f), (10.8f, -2.6f, 2.8f) })
                    Drip(v, x, y, len, 1.1f, Vg.Col(255, 170, 196));

                // Cordón de nata.
                for (var i = 0; i < 4; i++)
                    Whip(v, 4.4f + (i * 2.7f), -0.8f - (i * 1.6f), 1.75f);
                for (var i = 0; i < 3; i++)
                    Berry(v, -9 + (i * 3.4f), -4.6f + (i * 0.9f), 0.95f, i == 1 ? Vg.Col(96, 104, 206) : Vg.Col(226, 42, 60));
                Whip(v, 0.4f, -5.6f, 3.8f);
                Strawberry(v, 0.8f, -11.4f, 4.2f);
                Leaf(v, 4, -7, 3.6f, -0.5f, Herb);
                Glint(v, -9, -9, 1 + (Twinkle(time, 1) * 1.4f), White);
                break;
            }

            case "feast":
            {
                var roast = Vg.Col(206, 112, 44);
                Dishware(v, 8.8f, 16.4f, Vg.Col(226, 230, 242), Gold);
                for (var i = 0; i < 8; i++)
                    Ruffle(v, new Vector2(-7 + (i * 2), 8), new Vector2(-15 + (i * 4.3f), i is 0 or 7 ? 4.4f : 12.6f - (i % 2)), 2.6f, i % 2 == 0 ? Vg.Col(96, 172, 74) : Vg.Col(132, 200, 90), i);
                Under(v, 0, 8, 11.4f, 2.4f, 0.55f);
                Skin(v, roast, 1.4f, new(-12, 3), new(-10, -4), new(-3, -8.6f), new(4, -8), new(10, -3), new(11.4f, 4), new(6, 8.4f), new(-6, 8.6f));

                // Piel crujiente: tostados, poros y glaseado.
                v.Stroke(-11, 4, 0, 11.4f, 10.6f, 5, Clear(Vg.Col(110, 44, 18), 0.6f), 3, 0.2f);
                v.Soft(-3, -4, 6.4f, 3.6f, Vg.Col(255, 196, 96), 0.75f);
                Specks(v, 0, 0, 9.6f, 6.4f, 44, Clear(Vg.Col(128, 54, 20), 0.6f), 0.28f, 4);
                v.Stroke(-2, 7, 2.4f, 1, 9, 1.6f, Clear(Vg.Col(110, 44, 18), 0.85f), 0.9f);
                v.Stroke(0.4f, -7.8f, 1.2f, -3, 0.2f, 1.4f, Clear(Vg.Col(110, 44, 18), 0.5f), 0.8f, 0.1f);
                Shine(v, -9, -1.4f, -6.6f, -5.8f, -1.6f, -7, 1.3f);
                v.Ellipse(4.6f, -5.4f, 1.6f, 0.7f, Clear(White, 0.8f));
                foreach (var (x, len) in new[] { (-6.4f, 3f), (4.4f, 3.6f), (8.2f, 2.2f) })
                    Drip(v, x, 3, len, 0.9f, Vg.Col(222, 122, 40));

                // Muslos con sus gorritos de papel rizado.
                foreach (var s in new[] { -1, 1 })
                {
                    var g = v.At(new Vector2(s * 7, 1.6f), s * 0.66f);
                    Under(g, 0, 1, 3.6f, 4.4f, 0.4f);
                    Skin(g, Vg.Lighten(roast, 0.08f), 1.2f, new(-3.7f, 3), new(-3.4f, -2), new(-1.4f, -7.4f), new(1.4f, -7.4f), new(3.4f, -2), new(3.7f, 3), new(0, 5.4f));
                    g.Soft(-0.8f, -0.6f, 1.8f, 3, Vg.Col(255, 204, 110), 0.8f);
                    Specks(g, 0, 0, 2.6f, 4, 14, Clear(Vg.Col(128, 54, 20), 0.6f), 0.26f, 8);
                    Shine(g, -2.4f, 1.6f, -2.4f, -2, -1, -5, 0.8f);
                    Round(g, -2, -11.6f, 2, -7, 0.8f, White, L, 1);
                    foreach (var q in new[] { -1.2f, 0f, 1.2f })
                        g.Line(q, -11, q, -7.4f, Vg.Col(206, 208, 226), 0.4f);
                    g.Rect(-2, -8.6f, 2, -7.6f, Red);
                    for (var i = -2; i <= 2; i++)
                        g.Arc(i * 0.95f, -12.2f, 0.62f, 1.3f, 0, MathF.Tau, i % 2 == 0 ? Vg.Col(226, 66, 72) : Vg.Col(120, 110, 140), 0.45f);
                }

                foreach (var (x, y) in new[] { (-8.4f, 9.8f), (8.4f, 9.8f), (-13f, 8.4f), (13f, 8.2f) })
                    Berry(v, x, y, 1.6f, Red);
                Chunk(v, 4.4f, 11, 2.2f, Vg.Col(250, 206, 104), 0.2f);
                Chunk(v, -4.2f, 11.2f, 2.2f, Vg.Col(250, 206, 104), -0.2f);
                Coin(v, 0.2f, 11.6f, 2.2f, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.66f);
                Wheel(v, -11, 11, 2.2f, Vg.Col(255, 150, 34), Vg.Col(255, 196, 84), 0.2f, 0.7f);
                Wheel(v, 11, 11, 2.2f, Vg.Col(255, 150, 34), Vg.Col(255, 196, 84), 0.5f, 0.7f);
                Leaf(v, 0, -7.6f, 4.4f, -1, Herb);
                Leaf(v, 0, -7.6f, 4, -2.2f, Vg.Lighten(Herb, 0.14f));
                Steam(v, 0, -10, time);
                Glint(v, 12, -11, 2.4f + (Twinkle(time, 0) * 1.6f), Vg.Col(255, 246, 190));
                break;
            }

            case "medicine":
            {
                var glass = Vg.Col(196, 238, 216);
                Table(v, 0, 14, 9.4f);
                v.Soft(5, 14.6f, 6, 1.4f, Vg.Col(96, 220, 150), 0.5f);
                Skin(v, glass, 1.4f, new(-3.4f, -7), new(3.4f, -7), new(9.4f, -2), new(9.8f, 7), new(8, 13.4f), new(0, 14.2f), new(-8, 13.4f), new(-9.8f, 7), new(-9.4f, -2));
                var wave = MathF.Sin(time * 1.6f) * 0.4f;
                Skin(v, Vg.Col(72, 188, 128), 0, new(-8.3f, 0.6f + wave), new(0, 1.4f), new(8.3f, 0.6f - wave), new(8.5f, 7), new(6.8f, 12), new(0, 12.8f), new(-6.8f, 12), new(-8.5f, 7));
                v.Stroke(-8, 0.9f + wave, 0, 1.8f, 8, 0.9f - wave, Vg.Col(196, 255, 220), 0.7f, 0.4f);
                v.Soft(4, 9, 3.6f, 3, Vg.Col(170, 255, 206), 0.6f);
                for (var i = 0; i < 6; i++)
                {
                    var f = ((time * 0.4f) + (i * 0.17f)) % 1;
                    var (x, y) = (-7 + (i * 2.8f), 11.6f - (f * 9.6f));
                    v.Circle(x, y, 0.4f + (Rnd(i, 210) * 0.5f), Vg.Col(230, 255, 240, (int)(110 * (1 - f))), Vg.Col(240, 255, 246, (int)(230 * (1 - f))), 0.25f);
                }

                // Etiqueta de papel, con las esquinas dobladas.
                Round(v, -5.9f, 1.8f, 6.1f, 11.2f, 1, Vg.Col(120, 140, 120, 110));
                Round(v, -6, 1.4f, 6, 10.8f, 1, Vg.Col(255, 250, 234), L, 0.9f);
                Round(v, -5.1f, 2.3f, 5.1f, 9.9f, 0.6f, 0, Vg.Col(206, 96, 90), 0.4f);
                Round(v, -1.3f, 3, 1.3f, 9.2f, 0.4f, Vg.Col(224, 54, 60), 0, 0);
                Round(v, -3.1f, 4.8f, 3.1f, 7.4f, 0.4f, Vg.Col(224, 54, 60), 0, 0);
                v.Line(-0.8f, 3.4f, -0.8f, 4.8f, Clear(White, 0.8f), 0.4f);
                v.Line(-2.7f, 5.3f, -1, 5.3f, Clear(White, 0.8f), 0.4f);
                v.Poly(new Vector2[] { new(6, 8.8f), new(6, 10.8f), new(4, 10.8f) }, Vg.Col(222, 212, 190), L, 0.5f);

                // Cristal: reflejos, cuello y corcho atado.
                v.Soft(-7.4f, 4, 1.2f, 6, White, 0.6f);
                Shine(v, -7.9f, 10.4f, -8.8f, 4, -7, -1, 1);
                v.Ellipse(-5.4f, -2.8f, 1.5f, 0.7f, Clear(White, 0.95f));
                v.Stroke(8.7f, 1, 9, 6, 7.4f, 11.6f, Clear(White, 0.75f), 0.6f);
                v.Rect(-3.4f, -10.4f, 3.4f, -6.4f, Vg.Lighten(glass, 0.3f), L, 1.1f);
                v.Line(-2.2f, -9.8f, -2.2f, -7, White, 0.7f);
                Round(v, -4.4f, -8.2f, 4.4f, -6.2f, 0.9f, glass, L, 1);
                v.Line(-3.4f, -7.6f, 1, -7.6f, White, 0.5f);
                var cork = Vg.Col(206, 154, 98);
                Round(v, -4, -15, 4, -10, 1.1f, cork, L, 1.2f);
                Specks(v, 0, -12.6f, 3.2f, 1.9f, 16, Clear(Vg.Darken(cork, 0.4f), 0.75f), 0.3f, 3);
                v.Line(-3, -14.2f, 1.6f, -14.2f, Clear(White, 0.75f), 0.5f);
                v.Stroke(-3.6f, -9.2f, 0, -8.4f, 3.6f, -9.2f, Vg.Col(226, 74, 80), 0.9f, 0.9f);
                MogPainter.Ribbon(v, 2.6f, -8.4f, 0.26f, Vg.Col(226, 74, 80), L);

                // Una cápsula y una pastilla al lado.
                var pill = v.At(new Vector2(11.4f, 12.8f), -0.5f);
                Under(pill, 0, 0.8f, 3, 1.4f);
                Round(pill, -3.2f, -1.6f, 3.2f, 1.6f, 1.6f, White, L, 0.9f);
                Round(pill, -3.2f, -1.6f, 0, 1.6f, 1.5f, Vg.Col(224, 54, 60), L, 0.6f);
                pill.Line(-2, -0.9f, 2, -0.9f, Clear(White, 0.95f), 0.5f);
                v.Ellipse(-11.6f, 14, 2, 1.2f, Vg.Col(255, 240, 196), L, 0.7f);
                v.Line(-12.6f, 13.6f, -10.6f, 14.2f, Vg.Col(196, 160, 100), 0.4f);
                break;
            }

            case "coffee":
            {
                var mug = Vg.Col(94, 146, 194);
                Dishware(v, 11.6f, 15, China, mug);
                Mug(v, 10.6f, -4.4f, 11.4f, mug, Vg.Col(136, 78, 42));

                // Crema con dibujo de hoja.
                v.Ellipse(0, -3.4f, 7.6f, 1.75f, Vg.Col(196, 134, 80));
                v.Ellipse(0, -3.4f, 6.2f, 1.35f, Vg.Col(255, 238, 210));
                foreach (var i in new[] { -2, -1, 0, 1, 2 })
                    v.Stroke(i * 1.9f, -4.3f + (MathF.Abs(i) * 0.12f), (i * 1.9f) + 0.6f, -3.4f, i * 1.9f, -2.5f - (MathF.Abs(i) * 0.12f), Vg.Col(170, 104, 56), 0.5f);
                v.Line(-5, -3.4f, 5, -3.4f, Vg.Col(170, 104, 56), 0.4f);
                Specks(v, 3, -3.4f, 3, 0.8f, 8, Vg.Col(110, 60, 34), 0.2f, 4);

                // Banda de punto con la carita.
                v.Stroke(-9.9f, 2.4f, 0, 5.4f, 9.9f, 2.4f, Vg.Lighten(mug, 0.6f), 0.7f, 0.6f);
                v.Stroke(-8.4f, 8.6f, 0, 11.6f, 8.4f, 8.6f, Vg.Lighten(mug, 0.6f), 0.7f, 0.6f);
                foreach (var x in new[] { -7f, 7f })
                    v.Star(x, 6, 1.1f, Vg.Lighten(mug, 0.75f), 0.2f);
                MogFace(v.At(new Vector2(0, 5.6f)), 0.54f, Red, true);
                foreach (var (x, y, a) in new[] { (-12.4f, 11.4f, 0.6f), (-8.6f, 13.8f, -0.4f), (-12.6f, 14.8f, 0.1f) })
                {
                    var b = v.At(new Vector2(x, y), a);
                    Under(b, 0, 0.6f, 2.4f, 1.4f);
                    b.Ellipse(0, 0, 2.5f, 1.7f, Vg.Col(122, 68, 42), L, 0.8f);
                    b.Stroke(-2, -0.2f, 0, 1, 2, -0.1f, Vg.Col(56, 28, 22), 0.7f);
                    b.Stroke(-1.6f, -0.7f, -0.2f, -1.2f, 1, -0.9f, Clear(Vg.Col(255, 214, 170), 0.9f), 0.45f);
                }

                // Terrón de azúcar.
                Chunk(v, 11.4f, 12, 2, Vg.Col(252, 250, 250), 0.1f);
                Steam(v, 0, -7.4f, time);
                break;
            }

            case "energy_drink":
            {
                var can = Vg.Col(44, 186, 108);
                Table(v, 0, 14.6f, 7.6f);
                Skin(v, can, 1.4f, new(-6, -13), new(6, -13), new(8, -9.4f), new(8, 10), new(6.4f, 14), new(-6.4f, 14), new(-8, 10), new(-8, -9.4f));

                // Relámpagos de fondo y franja de abajo.
                v.Fan(new Vector2(0, 9), new Vector2[] { new(-7.7f, 6), new(-3.4f, 3.4f), new(-1.8f, 6), new(2.6f, 2.6f), new(3.6f, 5), new(7.7f, 1), new(7.7f, 10), new(5.8f, 13), new(-5.8f, 13), new(-7.7f, 10) }, Vg.Col(16, 96, 82));
                v.Stroke(-7.7f, 6, -3.4f, 3, -1.8f, 6, Vg.Col(190, 255, 120), 0.6f);
                v.Stroke(-1.8f, 6, 2.6f, 2.2f, 3.6f, 5, Vg.Col(190, 255, 120), 0.6f);
                v.Stroke(3.6f, 5, 6, 2.6f, 7.7f, 1, Vg.Col(190, 255, 120), 0.6f);

                // Metal: luces y sombras verticales.
                v.Veil(new Vector2(-7.6f, -9), new Vector2(-4.4f, -10), new Vector2(-4.4f, 12), new Vector2(-7.6f, 10), Clear(White, 0), Clear(White, 0.6f), Clear(White, 0.5f), Clear(White, 0));
                v.Veil(new Vector2(-4.4f, -10), new Vector2(-2.8f, -10), new Vector2(-2.8f, 12), new Vector2(-4.4f, 12), Clear(White, 0.6f), Clear(White, 0), Clear(White, 0), Clear(White, 0.5f));
                v.Veil(new Vector2(3.4f, -10), new Vector2(7.7f, -9), new Vector2(7.7f, 10), new Vector2(3.4f, 12), Clear(Umbra, 0), Clear(Umbra, 0.5f), Clear(Umbra, 0.5f), Clear(Umbra, 0));
                v.Line(7.2f, -8, 7.2f, 9, Clear(Vg.Col(160, 255, 210), 0.8f), 0.5f);
                v.Stroke(-6.4f, 13, 0, 14.4f, 6.4f, 13, Vg.Col(206, 214, 226), 1.2f, 0.8f);

                // Tapa, anilla y borde.
                v.Ellipse(0, -13, 6.6f, 2.1f, Vg.Col(164, 172, 190), L, 1.1f);
                v.Ellipse(0, -13.2f, 5.6f, 1.6f, Vg.Col(232, 236, 244), Vg.Col(120, 128, 150), 0.4f);
                v.Ellipse(-1.6f, -13, 1.9f, 0.75f, Vg.Col(60, 64, 84));
                v.Ellipse(1.4f, -13.6f, 2.3f, 0.9f, Vg.Col(206, 212, 226), L, 0.7f);
                v.Ellipse(2, -13.6f, 0.9f, 0.36f, Vg.Col(130, 138, 160));
                v.Arc(0, -13, 6.1f, 1.8f, 3.4f, 4.5f, White, 0.5f);
                v.Circle(0.4f, -0.6f, 6.2f, Vg.Col(10, 58, 58), L, 0.9f);
                v.Circle(0.4f, -0.6f, 5.3f, 0, Vg.Col(120, 240, 150), 0.5f);
                v.Soft(0.4f, -0.6f, 4, 4.4f, Vg.Col(255, 240, 110), 0.55f);
                Bolt(v, 0.4f, -0.6f, 0.86f, Vg.Col(255, 226, 60), Vg.Col(120, 70, 10));
                foreach (var (x, y, r1) in new[] { (-6.4f, -9.4f, 0.8f), (6f, -7.6f, 0.7f), (-3f, 9.4f, 0.8f), (5f, 10.4f, 0.9f), (-5.6f, 2.4f, 0.5f), (2f, 11.4f, 0.5f), (-1.4f, -9.6f, 0.5f) })
                {
                    v.Ellipse(x, y, r1, r1 * 1.35f, Vg.Col(210, 255, 236, 150), Vg.Col(240, 255, 250), 0.25f);
                    v.Circle(x - (r1 * 0.3f), y - (r1 * 0.4f), r1 * 0.3f, White);
                }

                Glint(v, 10.8f, -8, 1.4f + (Twinkle(time, 1) * 1.8f), Vg.Col(255, 246, 170));
                break;
            }

            case "ether":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 2.5f));
                v.Soft(0, 4, 17, 16, Vg.Col(110, 170, 255), 0.4f + (0.3f * glow));
                Table(v, 0, 15, 8);
                var glass = Vg.Col(214, 232, 255);
                v.Circle(0, 4.6f, 10.8f, glass, Vg.Col(56, 60, 110), 1.3f);
                var tilt = MathF.Sin(time * 2) * 0.8f;
                Skin(v, Vg.Col(48, 104, 236), 0, new(-9.5f, 2.6f + tilt), new(-4.6f, 3.4f + (tilt * 0.4f)), new(0, 2.8f), new(4.6f, 3.4f - (tilt * 0.4f)), new(9.5f, 2.6f - tilt), new(8.6f, 8.6f), new(4.4f, 13), new(-4.4f, 13), new(-8.6f, 8.6f));

                // Éter: capas de luz y polvo de estrellas flotando.
                v.Soft(2, 9.4f, 7, 4.4f, Vg.Col(120, 214, 255), 0.85f);
                v.Soft(-3.4f, 7, 4, 2.6f, Vg.Col(170, 120, 255), 0.6f);
                v.Stroke(-9, 3 + tilt, 0, 4, 9, 3 - tilt, Vg.Col(190, 232, 255), 0.7f, 0.4f);
                for (var i = 0; i < 3; i++)
                {
                    var a = (time * 0.6f) + (i * 2.1f);
                    v.Stroke(MathF.Cos(a) * 6, 8 + (MathF.Sin(a) * 2.6f), MathF.Cos(a + 0.8f) * 4, 8 + (MathF.Sin(a + 0.8f) * 3.4f), MathF.Cos(a + 1.6f) * 6, 8 + (MathF.Sin(a + 1.6f) * 2.6f), Vg.Col(220, 244, 255, 130), 0.8f, 0.1f);
                }

                for (var i = 0; i < 9; i++)
                {
                    var f = ((time * 0.3f) + (i * 0.11f)) % 1;
                    v.Circle(((Rnd(i, 220) * 2) - 1) * 6.4f, 12.4f - (f * 9), 0.3f + (Rnd(i, 221) * 0.5f), Vg.Col(226, 246, 255, (int)(230 * MathF.Sin(f * MathF.PI))));
                }

                Glint(v, 3.4f, 7.4f, 2.2f + (glow * 1.6f), Vg.Col(240, 250, 255));
                v.Soft(-6.4f, 0, 2.4f, 4.4f, White, 0.7f);
                Shine(v, -8.8f, 7.6f, -9.6f, 1, -4.6f, -3.6f, 1.2f);
                v.Ellipse(-7, 10, 0.8f, 0.6f, White);
                v.Arc(0, 4.6f, 9.6f, 9.6f, 0.1f, 1.2f, Clear(White, 0.7f), 0.7f);

                // Cuello con anillo de plata grabada y corcho.
                v.Rect(-3.2f, -10, 3.2f, -5.2f, glass, Vg.Col(56, 60, 110), 1.2f);
                v.Line(-1.9f, -9.4f, -1.9f, -6, White, 0.7f);
                Round(v, -4.8f, -7.4f, 4.8f, -4.4f, 1, Vg.Col(188, 200, 226), L, 1.1f);
                for (var i = -2; i <= 2; i++)
                    v.Circle(i * 1.8f, -5.9f, 0.5f, i == 0 ? Vg.Col(80, 150, 255) : Vg.Col(130, 142, 176));
                v.Line(-4, -6.8f, 3, -6.8f, White, 0.4f);
                var cork = Vg.Col(206, 154, 98);
                Round(v, -3.6f, -15, 3.6f, -9.6f, 1.1f, cork, L, 1.2f);
                Specks(v, 0, -12.4f, 2.8f, 2, 14, Clear(Vg.Darken(cork, 0.4f), 0.75f), 0.3f, 3);
                v.Line(-2.6f, -14.2f, 1.4f, -14.2f, Clear(White, 0.75f), 0.5f);

                // Etiqueta colgando.
                v.Curve(4, -5.6f, 8, -6, 10, -3, Vg.Col(120, 84, 60), 0.6f);
                var tag = v.At(new Vector2(11, -0.4f), MathF.Sin(time * 1.4f) * 0.08f);
                tag.Poly(new Vector2[] { new(-2.4f, -1.8f), new(-0.9f, -3.4f), new(0.9f, -3.4f), new(2.4f, -1.8f), new(2.4f, 3.4f), new(-2.4f, 3.4f) }, Vg.Col(255, 246, 222), L, 0.8f);
                tag.Circle(0, -2.2f, 0.4f, L);
                tag.Star(0, 0.8f, 1.5f, Vg.Col(72, 130, 240), 0.2f);
                break;
            }

            case "tea_green":
            {
                Table(v, 0, 14.6f, 12);
                v.Ellipse(0, 13.6f, 13, 3.2f, Vg.Darken(Oak, 0.3f), L, 1.1f);
                v.Ellipse(0, 12.8f, 12.8f, 3, Oak);
                v.Ellipse(0, 12.8f, 11, 2.3f, 0, Clear(Vg.Darken(Oak, 0.34f), 0.6f), 0.45f);
                v.Arc(0, 12.8f, 12.2f, 2.7f, 3.4f, 4.5f, Clear(Vg.Lighten(Oak, 0.7f), 0.9f), 0.5f);
                var cup = Vg.Col(216, 232, 208);
                Mug(v, 8.8f, -3.6f, 12.4f, cup, Vg.Col(140, 196, 66), 0);

                // Cerámica moteada, esmalte que chorrea y bambú pintado.
                Specks(v, 0, 5.6f, 7.4f, 5.6f, 30, Clear(Vg.Col(120, 140, 110), 0.6f), 0.26f, 6);
                Skin(v, Vg.Col(126, 186, 160), 0, new(-8.6f, -1.6f), new(-4, 0.6f), new(4, 0.6f), new(8.6f, -1.6f), new(8.4f, 1.6f), new(6, 1.4f), new(4.6f, 3.6f), new(2.4f, 1.8f), new(-0.4f, 2.4f), new(-2.4f, 4.6f), new(-4.4f, 2), new(-6.6f, 3.2f), new(-8.4f, 1.4f));
                v.Stroke(-7.6f, -0.4f, 0, 2.2f, 7.6f, -0.4f, Clear(White, 0.6f), 0.6f, 0.3f);
                foreach (var (x, y0, y1) in new[] { (3.6f, 11.4f, 2.4f), (1.4f, 11.8f, 5f) })
                {
                    v.Line(x, y0, x + 0.6f, y1, Vg.Col(56, 124, 70), 1.7f);
                    v.Line(x, y0, x + 0.6f, y1, Vg.Col(116, 188, 104), 1.1f);
                    for (var i = 1; i < 4; i++)
                        v.Line(x - 0.6f + (i * 0.16f), y0 - (i * 2.4f), x + 1 + (i * 0.16f), y0 - (i * 2.4f), Vg.Col(44, 100, 58), 0.5f);
                }

                Sprig(v, 4, 5, 4.4f, -2.7f, Vg.Col(100, 176, 90));
                Sprig(v, 3.8f, 7.6f, 4, -0.5f, Vg.Col(100, 176, 90));
                Sprig(v, 1.8f, 7, 4.4f, 2.8f, Vg.Col(122, 196, 104));
                Shine(v, -7.2f, 4.6f, -7.4f, 8, -5.6f, 10.6f, 0.9f);
                Leaf(v, -2.4f, -2.8f, 4.4f, 0.2f, Herb);

                // Dulce de arroz y hojas de té.
                v.Ellipse(-11, 12, 2.2f, 1.5f, Vg.Col(255, 196, 208), L, 0.8f);
                v.Ellipse(-11.6f, 11.4f, 0.8f, 0.4f, White);
                Leaf(v, 9.4f, 13.4f, 4, -0.7f, Herb);
                Leaf(v, 9.4f, 13.4f, 3.6f, 0, Vg.Lighten(Herb, 0.16f));
                Steam(v, 0, -6, time);
                break;
            }

            case "energy_bar":
            {
                Table(v, 0, 11, 13);
                var b = v.At(Vector2.Zero, -0.36f);
                var oat = Vg.Col(206, 138, 66);
                Skin(b, oat, 1.2f, new(-15, -3.4f), new(-13.4f, -5.4f), new(-2, -5.4f), new(-2, 5.4f), new(-12, 5.4f), new(-14.4f, 4), new(-13.4f, 1.8f), new(-15.4f, 0));

                // Copos de avena, pasas, almendra y chocolate apretados.
                for (var i = 0; i < 34; i++)
                {
                    var f = b.At(new Vector2(-13 + (((i * 0.618034f) % 1) * 11.6f), -4.4f + (((i * 0.754878f) % 1) * 8.8f)), Rnd(i, 232) * 3.1f);
                    f.Ellipse(0.1f, 0.2f, 1, 0.62f, Clear(Vg.Col(120, 66, 26), 0.6f));
                    f.Ellipse(0, 0, 0.95f, 0.54f, i % 4 == 0 ? Vg.Col(255, 236, 190) : Vg.Col(238, 190, 116));
                    f.Line(-0.6f, 0, 0.6f, 0, Clear(Vg.Col(170, 104, 46), 0.8f), 0.24f);
                }

                foreach (var (x, y, r, k) in new[] { (-11.6f, -2.2f, 1.4f, 3), (-8f, 2f, 1.6f, 0), (-6f, -2.6f, 1.3f, 3), (-11.4f, 3f, 1.2f, 1), (-4f, 3.2f, 1.2f, 3), (-4f, -0.2f, 1.3f, 1) })
                    MixPiece(b.At(new Vector2(x, y), x), r, k);
                Shine(b, -13, -4.4f, -8, -5, -3, -4.8f, 0.5f, 0.6f);

                // Papel rasgado y envoltorio.
                b.Fan(new Vector2(0, 0), new Vector2[] { new(-3.6f, -6), new(-2.2f, -3.8f), new(-3.8f, -1.8f), new(-2.4f, 0.4f), new(-3.8f, 2.6f), new(-2.4f, 4.4f), new(-3.4f, 6), new(1, 6), new(1, -6) }, Vg.Col(232, 236, 246), L, 0.8f);
                Wrapper(b, -1.4f, 12.6f, 6.4f, Vg.Col(236, 100, 40), true, true);
                b.Poly(new Vector2[] { new(-0.6f, 2.6f), new(11.8f, 0.4f), new(11.8f, 5.6f), new(-0.6f, 5.6f) }, Vg.Col(255, 176, 60));
                b.Circle(5.6f, 0, 4.4f, Vg.Col(255, 230, 96), L, 0.9f);
                b.Circle(5.6f, 0, 3.6f, 0, Vg.Col(236, 140, 40), 0.5f);
                Bolt(b, 5.6f, 0, 0.6f, Vg.Col(230, 70, 40));
                break;
            }

            case "trail_mix":
            {
                var paper = Vg.Col(218, 166, 106);
                Table(v, 0, 14.4f, 11);
                foreach (var (x, y, r, c, a) in new[] { (-6.6f, -5.4f, 3.2f, 0, 0.4f), (0f, -8.8f, 3.4f, 1, -0.3f), (6.6f, -5.8f, 3.2f, 2, 0.5f), (-3.4f, -8.2f, 2.4f, 3, 0f), (3.6f, -8.6f, 2.6f, 0, -0.6f), (-3f, -4f, 3f, 3, 0f), (3f, -3.6f, 3.1f, 0, -0.6f), (-9f, -2.8f, 2.6f, 2, 0.2f), (9f, -2.6f, 2.5f, 3, 0f), (0f, -3f, 2.4f, 1, 0.2f) })
                {
                    Under(v, x, y + 0.8f, r, r * 0.8f, 0.34f);
                    MixPiece(v.At(new Vector2(x, y), a), r, c);
                }

                // Bolsa de papel, con sus dobleces y el borde en zigzag.
                Skin(v, paper, 1.4f, new(-11, -2.4f), new(-7.6f, -0.6f), new(-4, -2.4f), new(0, -0.6f), new(4, -2.4f), new(7.6f, -0.6f), new(11, -2.4f), new(10, 6), new(9.4f, 13.4f), new(0, 14.4f), new(-9.4f, 13.4f), new(-10, 6));
                v.Stroke(-10, -1, 0, 1.6f, 10, -1, Clear(Vg.Lighten(paper, 0.6f), 0.8f), 0.7f, 0.4f);
                foreach (var (x0, y0, cx, cy, x1, y1) in new[] { (-9f, 2f, -6.4f, 4f, -7.4f, 7f), (8.6f, 1f, 7f, 5f, 8.4f, 8f), (-6f, 13f, -4f, 11.6f, -5f, 10f), (5.6f, 13f, 6f, 11.4f, 8f, 11f) })
                {
                    v.Stroke(x0, y0, cx, cy, x1, y1, Clear(Vg.Darken(paper, 0.4f), 0.5f), 0.8f, 0.1f);
                    v.Stroke(x0 + 0.5f, y0, cx + 0.5f, cy, x1 + 0.5f, y1, Clear(Vg.Lighten(paper, 0.7f), 0.6f), 0.5f, 0.1f);
                }

                Specks(v, 0, 7, 8.6f, 6, 26, Clear(Vg.Darken(paper, 0.4f), 0.4f), 0.24f, 3);
                v.Circle(0.3f, 7.1f, 5.1f, Clear(Umbra, 0.3f));
                v.Circle(0, 6.8f, 5, Vg.Col(255, 250, 234), L, 0.9f);
                v.Circle(0, 6.8f, 4.2f, 0, Vg.Col(120, 176, 84), 0.5f);
                Kernel(v.At(new Vector2(0, 7), 0, 0.23f), Vg.Col(202, 136, 80), Vg.Col(134, 86, 52));
                foreach (var (x, y, r, c, a) in new[] { (11.8f, 12.8f, 2.4f, 1, 0.6f), (-12.4f, 13.2f, 2, 3, 0f), (13.6f, 14.8f, 1.6f, 0, 1.2f) })
                {
                    Under(v, x, y + 0.6f, r, r * 0.6f, 0.4f);
                    MixPiece(v.At(new Vector2(x, y), a), r, c);
                }

                break;
            }

            case "choco_bar":
            {
                Table(v, 0, 12.4f, 13);
                var b = v.At(Vector2.Zero, 0.26f);
                Block(b, -14.4f, -8, 6, 8, 1.4f, Vg.Darken(Choco, 0.1f), 1.3f, false);
                for (var i = 0; i < 6; i++)
                {
                    // Cada onza: bisel claro arriba, oscuro abajo y su nuez grabada.
                    var (x, y) = (-13.6f + ((i % 3) * 5.6f), -7.2f + ((i / 3) * 7.4f));
                    b.Poly(new Vector2[] { new(x, y), new(x + 5.2f, y), new(x + 4.2f, y + 1), new(x + 1, y + 1), new(x + 1, y + 5.8f), new(x, y + 6.8f) }, Vg.Lighten(Choco, 0.4f));
                    b.Poly(new Vector2[] { new(x + 5.2f, y), new(x + 5.2f, y + 6.8f), new(x, y + 6.8f), new(x + 1, y + 5.8f), new(x + 4.2f, y + 5.8f), new(x + 4.2f, y + 1) }, Vg.Darken(Choco, 0.36f));
                    b.Rect(x + 1, y + 1, x + 4.2f, y + 5.8f, Vg.Lighten(Choco, 0.1f));
                    b.Soft(x + 2, y + 2, 1.4f, 1.2f, Vg.Col(255, 200, 160), 0.5f);
                    b.Ellipse(x + 2.6f, y + 3.6f, 0.9f, 1.2f, Vg.Darken(Choco, 0.16f), Clear(Vg.Lighten(Choco, 0.4f), 0.8f), 0.3f);
                    b.Line(x + 0.6f, y + 0.4f, x + 3.4f, y + 0.4f, Clear(White, 0.55f), 0.35f);
                }

                // Papel de plata arrugado y envoltorio.
                b.Fan(new Vector2(4, 0), new Vector2[] { new(-0.4f, -8.8f), new(1.6f, -5.4f), new(-1, -2.6f), new(1.4f, 0.6f), new(-0.8f, 3.6f), new(1.6f, 6), new(-0.2f, 8.8f), new(8, 8.8f), new(8, -8.8f) }, Vg.Col(222, 228, 242), L, 1);
                foreach (var (y0, y1, k) in new[] { (-7f, -4f, 0.6f), (-3f, -1f, 0.3f), (0.6f, 3f, 0.7f), (4.4f, 7f, 0.4f) })
                {
                    b.Poly(new Vector2[] { new(1 + k, y0), new(4.2f, y0 + 0.8f), new(2.2f, y1) }, Clear(White, 0.9f));
                    b.Poly(new Vector2[] { new(2.2f, y1), new(4.2f, y0 + 0.8f), new(4.2f, y1 + 0.6f) }, Clear(Vg.Col(140, 150, 186), 0.7f));
                }

                Block(b, 4.4f, -9, 15, 9, 1, Vg.Col(222, 56, 88), 1.3f, false);
                b.Poly(new Vector2[] { new(12.6f, -8.2f), new(14.2f, -8.2f), new(14.2f, 8.2f), new(12.6f, 8.2f) }, Clear(Vg.Col(110, 10, 40), 0.35f));
                foreach (var y in new[] { -7f, 6.8f })
                {
                    b.Line(5.2f, y, 14.2f, y, Vg.Darken(Gold, 0.1f), 1);
                    b.Line(5.2f, y - 0.3f, 14.2f, y - 0.3f, Vg.Lighten(Gold, 0.6f), 0.35f);
                }

                Round(b, 6.2f, -4.6f, 13.4f, 4.6f, 1.4f, Vg.Col(255, 240, 226), Vg.Darken(Gold, 0.2f), 0.6f);
                b.Heart(9.8f, 0.2f, 2.7f, Vg.Col(226, 52, 84));
                b.Ellipse(8.7f, -0.7f, 0.7f, 0.46f, Clear(White, 0.9f));
                b.Line(5.6f, -5.6f, 5.6f, 5.6f, Clear(White, 0.6f), 0.5f);

                // Una onza suelta.
                Chunk(v, -12.6f, 11, 2.4f, Choco, 0.2f);
                break;
            }

            case "ginseng_tea":
            {
                var clay = Vg.Col(176, 70, 52);
                Table(v, 0, 14.4f, 12.4f);
                v.Ellipse(0, 13.2f, 13.4f, 3.2f, Vg.Darken(clay, 0.34f), L, 1.1f);
                v.Ellipse(0, 12.5f, 13.2f, 3, Vg.Darken(clay, 0.06f));
                v.Ellipse(0, 12.5f, 11.6f, 2.4f, 0, Gold, 0.5f);

                // Raíz de ginseng asomando, con sus raicillas y anillos.
                var root = Vg.Col(244, 206, 134);
                foreach (var (x0, y0, cx, cy, x1, y1, w) in new[] { (6f, -3f, 9f, -8f, 7.4f, -14f, 3.2f), (8f, -9f, 11f, -10f, 13f, -13.4f, 1.7f), (7.8f, -7f, 5.4f, -9f, 4.2f, -12.4f, 1.6f), (8.4f, -5f, 11f, -5.4f, 12.6f, -7.4f, 1.2f) })
                {
                    v.Stroke(x0, y0, cx, cy, x1, y1, Vg.Mix(L, Vg.Col(150, 90, 40), 0.3f), w + 1.3f, 0.5f);
                    v.Stroke(x0, y0, cx, cy, x1, y1, root, w, 0.5f);
                    v.Stroke(x0 - (w * 0.2f), y0, cx - (w * 0.2f), cy, x1 - (w * 0.16f), y1 + 0.6f, Clear(White, 0.75f), w * 0.24f, 0.3f);
                }

                for (var i = 0; i < 4; i++)
                    v.Stroke(6.8f + (i * 0.2f), -5.4f - (i * 2), 7.8f + (i * 0.1f), -5 - (i * 2), 8.8f - (i * 0.1f), -5.6f - (i * 2), Clear(Vg.Col(160, 100, 44), 0.8f), 0.4f);
                Leaf(v, 7.2f, -13.6f, 5, -1.9f, Herb);
                Leaf(v, 7.4f, -13.4f, 4.4f, -0.9f, Vg.Lighten(Herb, 0.16f));
                Mug(v, 10, -3, 12.2f, clay, Vg.Col(226, 150, 50), -1);
                Wheel(v, -3.4f, -2, 2.6f, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), 0.2f, 0.42f);
                Berry(v, 1, -1.9f, 0.9f, Vg.Col(206, 40, 44));
                Berry(v, 2.8f, -2.3f, 0.8f, Vg.Col(206, 40, 44));

                // Cenefa dorada con medallón.
                v.Stroke(-9.7f, 1.2f, 0, 4.6f, 9.7f, 1.2f, Gold, 0.8f, 0.6f);
                v.Stroke(-9.5f, 2.6f, 0, 6, 9.5f, 2.6f, Gold, 0.45f, 0.6f);
                foreach (var x in new[] { -6.6f, -4.4f, 4.8f, 7f })
                    v.Arc(x, 6.4f - (MathF.Abs(x) * 0.1f), 1, 0.9f, 0.4f, 5, Gold, 0.5f);
                v.Circle(0.4f, 7.8f, 3.1f, Gold, L, 0.8f);
                v.Circle(0.4f, 7.8f, 2.4f, clay, Vg.Darken(Gold, 0.3f), 0.4f);
                Skin(v, root, 0.4f, new(-0.4f, 6.6f), new(0.4f, 6.2f), new(1.2f, 6.6f), new(1, 8.2f), new(1.8f, 9.6f), new(0.4f, 8.8f), new(-1, 9.6f), new(-0.2f, 8.2f));
                Steam(v, -3, -6, time);
                break;
            }

            case "berry_smoothie":
            {
                Straw(v, 2.4f, 8, 7, -15.6f, Vg.Col(76, 190, 226));
                Glass(v, 9, 6, -7, 14, -5.4f, Vg.Col(176, 66, 156), Vg.Col(246, 120, 158), time);

                // Remolinos de yogur y trocitos de fruta.
                for (var i = 0; i < 3; i++)
                {
                    v.Stroke(-6.4f + (i * 0.6f), 0.4f + (i * 4.2f), -1, -2.4f + (i * 4.4f), 2, 1.4f + (i * 4), Clear(Vg.Col(255, 220, 236), 0.75f), 1.5f, 0.1f);
                    v.Stroke(2, 1.4f + (i * 4), 4, 3.4f + (i * 3.6f), 6 - (i * 0.6f), 0.6f + (i * 4), Clear(Vg.Col(255, 220, 236), 0.75f), 1.2f, 0.1f);
                }

                Specks(v, 0, 4, 6, 7.4f, 26, Clear(Vg.Col(96, 22, 90), 0.8f), 0.42f, 5);
                GlassFront(v, 9, 6, -7, 14);
                Whip(v, -1.4f, -7.2f, 6, Vg.Col(255, 244, 248));
                Berry(v, -5.6f, -8.6f, 2.5f, Vg.Col(70, 84, 196));
                Berry(v, 3.6f, -8.4f, 2, Vg.Col(70, 84, 196));

                // Frambuesa, grano a grano.
                Under(v, 0, -9.4f, 2.6f, 2);
                v.Circle(-0.4f, -10.6f, 2.6f, Vg.Col(150, 16, 56), L, 1);
                for (var i = 0; i < 12; i++)
                {
                    var (s, c) = MathF.SinCos(i * 2.4f);
                    var k = MathF.Sqrt((i + 0.5f) / 12) * 2;
                    v.Circle(-0.4f + (c * k), -10.6f + (s * k), 0.78f, Vg.Col(232, 44, 88), Vg.Col(140, 14, 50), 0.3f);
                    v.Circle(-0.65f + (c * k), -10.85f + (s * k), 0.24f, Vg.Col(255, 220, 230));
                }

                Leaf(v, -1.2f, -12.8f, 5, -2.1f, Herb);
                Leaf(v, -0.6f, -12.8f, 4.6f, -1, Vg.Lighten(Herb, 0.14f));

                // Corona de los arándanos.
                foreach (var (x, y) in new[] { (-5.3f, -9.6f), (3.9f, -9.2f) })
                    for (var i = 0; i < 5; i++)
                        v.Tri(x - 0.7f, y, x + 0.1f, y + 0.4f, x + (MathF.Cos(i * 1.26f) * 0.9f), y + (MathF.Sin(i * 1.26f) * 0.6f), Vg.Col(36, 42, 116));
                break;
            }

            case "mega_bar":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 3));
                v.Soft(0, 0, 18, 14, Vg.Col(255, 216, 96), 0.4f + (0.3f * glow));
                Table(v, 0, 12, 13);
                var b = v.At(Vector2.Zero, -0.32f);
                Wrapper(b, -12.4f, 12.4f, 7.4f, Vg.Col(48, 82, 206), true, true);

                // Franjas doradas, destellos y brillo del plástico.
                foreach (var s in new[] { -1, 1 })
                {
                    b.Poly(new Vector2[] { new(s * 11.4f, -7), new(s * 7.4f, -7), new(s * 9.6f, 7), new(s * 12, 7) }, Gold);
                    b.Line(s * 6.6f, -7, s * 8.8f, 7, Vg.Lighten(Gold, 0.5f), 0.6f);
                    b.Line(s * 11.2f, -6.6f, s * 11.8f, 6.6f, Clear(White, 0.6f), 0.4f);
                }

                for (var i = 0; i < 12; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 12) + 0.2f);
                    b.Poly(new Vector2[] { new(c * 3, s * 3), new(MathF.Cos((i * MathF.Tau / 12) + 0.06f) * 7.2f, MathF.Sin((i * MathF.Tau / 12) + 0.06f) * 6.6f), new(MathF.Cos((i * MathF.Tau / 12) + 0.34f) * 7.2f, MathF.Sin((i * MathF.Tau / 12) + 0.34f) * 6.6f) }, Clear(Vg.Col(130, 200, 255), 0.7f));
                }

                foreach (var (x0, y0, x1, y1) in new[] { (-6f, -6f, -4.6f, -2.6f), (5.4f, 6f, 4.4f, 2.6f), (-6.6f, 5.6f, -5f, 3f) })
                    b.Line(x0, y0, x1, y1, Clear(White, 0.55f), 0.7f);
                SoftStar(b, 0.3f, 0.5f, 9.4f, Vg.Col(180, 96, 20), L, 1.2f);
                SoftStar(b, 0, 0, 9.2f, Vg.Col(255, 218, 78), L, 1);
                SoftStar(b, 0, 0, 6.6f, Vg.Col(255, 236, 140), Vg.Col(222, 150, 40), 0.5f);
                b.Soft(-2.4f, -3, 3, 2, White, 0.8f);
                Bolt(b, 0, 0.4f, 0.72f, Vg.Col(230, 60, 46));
                Glint(v, 11, -9, 2 + (glow * 2), Vg.Col(255, 250, 206));
                Glint(v, -12, 8, 1.4f + ((1 - glow) * 1.8f), Vg.Col(255, 250, 206));
                break;
            }

            case "hi_ether":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 3.2f));
                v.Soft(0, 3, 18, 17, Vg.Col(196, 130, 255), 0.4f + (0.36f * glow));

                // Alitas doradas con sus plumas.
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 5; i++)
                        MogPainter.Feather(v, new Vector2(s * 7, 0.2f + (i * 1.5f)), new Vector2(s * (16.6f - (i * 1.7f)), -8.4f + (i * 3.1f)), 1.9f, i % 2 == 1 ? Vg.Lighten(Gold, 0.35f) : Gold, L, 0.8f, Vg.Darken(Gold, 0.3f));
                    Berry(v, s * 8.6f, 1.6f, 1.2f, Vg.Col(255, 130, 200));
                }

                // Frasco tallado: cada cara con su luz.
                var glass = Vg.Col(236, 220, 255);
                v.Fan(new Vector2(0, 4), new Vector2[] { new(-3.6f, -6), new(3.6f, -6), new(10, 1), new(9, 7.6f), new(0, 15.4f), new(-9, 7.6f), new(-10, 1) }, glass, Vg.Col(70, 40, 110), 1.4f);
                v.Poly(new Vector2[] { new(-3.6f, -5.4f), new(3.6f, -5.4f), new(3.6f, 1), new(-3.6f, 1) }, Clear(White, 0.5f));
                v.Poly(new Vector2[] { new(-8.8f, 2), new(-3.8f, 2.6f), new(-3.4f, 9), new(-8, 7.2f) }, Vg.Col(130, 62, 224));
                v.Poly(new Vector2[] { new(-3.8f, 2.6f), new(3.8f, 2.6f), new(3.4f, 9), new(-3.4f, 9) }, Vg.Col(176, 104, 255));
                v.Poly(new Vector2[] { new(3.8f, 2.6f), new(8.8f, 2), new(8, 7.2f), new(3.4f, 9) }, Vg.Col(112, 48, 206));
                v.Poly(new Vector2[] { new(-8, 7.2f), new(-3.4f, 9), new(0, 14) }, Vg.Col(104, 40, 196));
                v.Poly(new Vector2[] { new(-3.4f, 9), new(3.4f, 9), new(0, 14) }, Vg.Col(206, 150, 255));
                v.Poly(new Vector2[] { new(3.4f, 9), new(8, 7.2f), new(0, 14) }, Vg.Col(84, 28, 170));
                v.Soft(0, 7, 5.4f, 4.4f, Vg.Col(255, 200, 255), 0.4f + (0.35f * glow));
                foreach (var (x0, y0, x1, y1) in new[] { (-9f, 1.4f, -3.8f, 2.4f), (-3.8f, 2.4f, 3.8f, 2.4f), (3.8f, 2.4f, 9f, 1.4f), (-3.8f, 2.6f, -3.4f, 9f), (3.8f, 2.6f, 3.4f, 9f), (-3.4f, 9f, 0f, 14.2f), (3.4f, 9f, 0f, 14.2f), (-3.4f, 9f, 3.4f, 9f), (-8f, 7.2f, -3.4f, 9f), (8f, 7.2f, 3.4f, 9f) })
                    v.Line(x0, y0, x1, y1, Clear(White, 0.75f), 0.45f);
                for (var i = 0; i < 7; i++)
                {
                    var f = ((time * 0.34f) + (i * 0.14f)) % 1;
                    v.Circle(((Rnd(i, 240) * 2) - 1) * 5 * (0.4f + (f * 0.6f)), 12.4f - (f * 9), 0.3f + (Rnd(i, 241) * 0.4f), Clear(White, 0.9f * MathF.Sin(f * MathF.PI)));
                }

                v.Poly(new Vector2[] { new(-8.4f, 0.4f), new(-4, -4), new(-3.2f, -3), new(-6.8f, 0.8f) }, Clear(White, 0.95f));
                Glint(v, 2.6f, 6, 2.4f + (glow * 1.8f), White);

                // Cuello, collar grabado y tapón de rubí rosa.
                v.Rect(-2.8f, -11, 2.8f, -8, glass, L, 1);
                v.Line(-1.7f, -10.6f, -1.7f, -8.4f, White, 0.7f);
                Round(v, -4.8f, -8.6f, 4.8f, -5, 1, Gold, L, 1.1f);
                v.Line(-4, -7.9f, 3, -7.9f, Vg.Lighten(Gold, 0.75f), 0.5f);
                foreach (var (x, c) in new[] { (-2.8f, Vg.Col(120, 200, 255)), (0f, Vg.Col(255, 110, 180)), (2.8f, Vg.Col(120, 200, 255)) })
                    v.Circle(x, -6.5f, 0.75f, c, Vg.Darken(Gold, 0.4f), 0.4f);
                v.Poly(new Vector2[] { new(0, -17.4f), new(4, -13.6f), new(0, -9.8f), new(-4, -13.6f) }, Vg.Col(244, 100, 178), L, 1.1f);
                v.Poly(new Vector2[] { new(0, -16.6f), new(-3.2f, -13.6f), new(-1.1f, -13.6f) }, Vg.Col(255, 220, 240));
                v.Poly(new Vector2[] { new(0, -16.6f), new(-1.1f, -13.6f), new(1.1f, -13.6f) }, Vg.Col(255, 170, 214));
                v.Poly(new Vector2[] { new(1.1f, -13.6f), new(3.2f, -13.6f), new(0, -10.6f) }, Vg.Col(190, 46, 126));
                break;
            }

            case "food_goldnut":
            {
                v.Soft(0, -1, 18, 17, Vg.Col(255, 226, 110), 0.5f + (MathF.Sin(time * 2) * 0.16f));
                Table(v, 0, 15, 14);

                // Cojín de terciopelo con borlas.
                var velvet = Vg.Col(178, 36, 78);
                Skin(v, velvet, 1.3f, new(-15.4f, 6.4f), new(-8, 7.6f), new(0, 7), new(8, 7.6f), new(15.4f, 6.4f), new(14.4f, 11), new(15.4f, 15.6f), new(8, 15), new(0, 16), new(-8, 15), new(-15.4f, 15.6f), new(-14.4f, 11));
                v.Soft(-5, 10, 7, 2.4f, Vg.Col(255, 130, 160), 0.6f);
                v.Stroke(-14, 7.6f, 0, 9.4f, 14, 7.6f, Gold, 0.8f, 0.6f);
                v.Stroke(-14, 14.4f, 0, 14.4f, 14, 14.4f, Gold, 0.8f, 0.6f);
                foreach (var (x, y) in new[] { (-15.4f, 6.4f), (15.4f, 6.4f), (-15.4f, 15.6f), (15.4f, 15.6f) })
                {
                    Berry(v, x, y, 1.1f, Gold);
                    var s = MathF.Sign(x);
                    foreach (var d in new[] { -0.5f, 0f, 0.5f })
                        v.Line(x + (s * 0.6f), y, x + (s * 2.8f), y + (d * 2.6f) + 0.6f, Vg.Darken(Gold, 0.1f), 0.5f);
                }

                foreach (var (x0, x1) in new[] { (-9f, -5f), (9f, 5f) })
                    v.Stroke(x0, 9.4f, (x0 + x1) / 2, 10, x1, 11.6f, Clear(Vg.Col(90, 8, 40), 0.7f), 0.8f, 0.1f);
                Under(v, 0, 10, 7, 2, 0.6f);
                Kernel(v.At(new Vector2(0, -1.6f), 0, 0.88f), Vg.Col(255, 200, 60), Vg.Col(222, 140, 34));
                MogPainter.Ribbon(v, 0, -4, 0.7f, Vg.Col(226, 52, 84), L);
                v.Ellipse(-6, 1.6f, 0.9f, 2, Clear(White, 0.95f));
                Glint(v, 9.6f, -10, 2.4f + (Twinkle(time, 0) * 2), Vg.Col(255, 255, 226));
                Glint(v, -11, 0, 1.6f + (Twinkle(time, 2) * 1.8f), Vg.Col(255, 255, 226));
                break;
            }

            case "food_starcandy":
            {
                // Palito a rayas en espiral.
                v.Line(0, 3, 0, 16.4f, Vg.Mix(L, Vg.Col(200, 60, 110), 0.3f), 2.9f);
                v.Line(0, 3, 0, 16, White, 2);
                for (var i = 0; i < 6; i++)
                    v.Line(-0.95f, 6.6f + (i * 1.7f), 0.95f, 5.6f + (i * 1.7f), Vg.Col(255, 96, 150), 0.8f);
                v.Line(-0.6f, 4, -0.6f, 15.8f, Clear(White, 0.8f), 0.35f);
                var c = v.At(new Vector2(0, -3.4f), MathF.Sin(time * 1.4f) * 0.1f);
                c.Soft(0, 0, 16, 16, Vg.Col(255, 190, 230), 0.5f);
                SoftStar(c, 0, 0, 13.4f, Vg.Col(255, 116, 180), L, 1.4f);
                SoftStar(c, 0, 0.3f, 10.4f, Vg.Col(255, 170, 212), Vg.Col(214, 60, 130), 0.5f);
                SoftStar(c, 0, 0.2f, 8.4f, Vg.Col(255, 216, 76), Vg.Col(222, 120, 40), 0.7f);
                SoftStar(c, 0, 0.1f, 5, Vg.Col(104, 196, 255), Vg.Col(40, 110, 200), 0.6f);
                SoftStar(c, 0, 0, 2.2f, White, Vg.Col(120, 190, 240), 0.4f);

                // Azúcar en cristales y brillo de caramelo.
                for (var i = 0; i < 22; i++)
                {
                    var (s, q) = MathF.SinCos(i * 2.4f);
                    var r1 = 3 + (Rnd(i, 250) * 5.4f);
                    var g = c.At(new Vector2(q * r1, s * r1), i);
                    g.Rect(-0.3f, -0.3f, 0.3f, 0.3f, Clear(White, 0.9f));
                }

                c.Soft(-3.4f, -4, 4.4f, 3, White, 0.55f);
                Shine(c, -8, -2.4f, -6, -4, -3, -4.6f, 0.9f);
                Shine(c, -2.6f, -7, -1.4f, -9.4f, -0.4f, -11, 0.7f);
                MogPainter.Ribbon(v, 0, 9, 0.6f, Vg.Col(96, 180, 244), L);
                for (var i = 0; i < 3; i++)
                {
                    var a = time + (i * 2.1f);
                    Glint(v, MathF.Cos(a) * 14, -3 + (MathF.Sin(a) * 11), 1.4f + (Twinkle(time, i) * 1.4f), Vg.Col(255, 246, 180));
                }

                break;
            }

            case "food_moonmilk":
            {
                v.Soft(0, 3, 17, 16, Vg.Col(170, 190, 255), 0.6f);
                Table(v, 0, 14.6f, 8.6f);
                Skin(v, Vg.Col(222, 230, 255), 1.4f, new(-4, -9), new(4, -9), new(5, -5), new(9.4f, 0), new(9.6f, 10), new(7.4f, 14), new(-7.4f, 14), new(-9.6f, 10), new(-9.4f, 0), new(-5, -5));

                // Cielo embotellado: noche en degradado, nubes de leche, luna y constelación.
                var wave = MathF.Sin(time * 2) * 0.5f;
                Skin(v, Vg.Col(56, 62, 158), 0, new(-8.2f, 0), new(-3, -1.4f + wave), new(3, -0.4f - wave), new(8.2f, 0), new(8.4f, 9), new(6.2f, 12.8f), new(-6.2f, 12.8f), new(-8.4f, 9));
                v.Soft(0, 9, 8, 4.4f, Vg.Col(186, 130, 230), 0.8f);
                v.Soft(1, 4.4f, 5.6f, 5, Vg.Col(255, 236, 170), 0.45f);
                foreach (var (x, y, rx) in new[] { (-5f, 9.6f, 3.4f), (0f, 10.4f, 4f), (5f, 9.4f, 3.4f), (-2.6f, 11.4f, 4f), (3f, 11.6f, 3.8f) })
                    v.Ellipse(x, y, rx, 1.7f, Vg.Col(246, 244, 255), Clear(Vg.Col(170, 160, 220), 0.6f), 0.4f);
                v.Ellipse(0, 11.8f, 6.6f, 1.3f, White);
                Crescent(v, 0.4f, 4, 3.7f, Vg.Col(255, 230, 126));
                foreach (var (x0, y0, x1, y1) in new[] { (-6f, 2f, -4.4f, 5f), (-4.4f, 5f, -6.4f, 7.4f), (5f, 1.6f, 6.6f, 4.4f), (6.6f, 4.4f, 5.4f, 7f) })
                {
                    v.Line(x0, y0, x1, y1, Vg.Col(210, 220, 255, 150), 0.3f);
                    v.Circle(x0, y0, 0.45f, White);
                    v.Circle(x1, y1, 0.45f, White);
                }

                foreach (var (x, y, s) in new[] { (-3f, 1.4f, 0f), (4.4f, 8.4f, 2f), (-2.6f, 7.8f, 4f) })
                    Glint(v, x, y, 0.8f + (Twinkle(time, s) * 1.1f), Vg.Col(255, 250, 206));
                v.Soft(-7.6f, 4, 1.4f, 5.4f, White, 0.7f);
                Shine(v, -8.2f, 10, -8.8f, 3, -5.4f, -2.8f, 1);
                v.Stroke(8.6f, 2, 9, 7, 7.4f, 12.4f, Clear(White, 0.75f), 0.6f);
                var cork = Vg.Col(206, 154, 98);
                Round(v, -4, -14.8f, 4, -9, 1.2f, cork, L, 1.2f);
                Specks(v, 0, -12.2f, 3.2f, 2, 16, Clear(Vg.Darken(cork, 0.4f), 0.75f), 0.3f, 3);
                v.Line(-3, -14, 1.6f, -14, Clear(White, 0.75f), 0.5f);
                MogPainter.Ribbon(v, 0, -7.4f, 0.58f, Vg.Col(255, 196, 74), L);

                // Lunita colgando del lazo.
                v.Line(5, -5.4f, 6.6f, -2.4f, Vg.Col(150, 110, 50), 0.5f);
                Crescent(v, 7, -1, 1.7f, Gold);
                break;
            }

            case "food_pomcake":
            {
                var pink = Vg.Col(255, 150, 186);
                Dishware(v, 11.6f, 16.2f, China, Gold);
                Under(v, 0, 11.4f, 12, 2.6f, 0.5f);

                // Piso de abajo: nata estriada y chorretones de fresa.
                Skin(v, Vg.Col(255, 240, 246), 1.3f, new(-12, 2), new(0, 4.4f), new(12, 2), new(12, 9.6f), new(8, 12.4f), new(0, 13.4f), new(-8, 12.4f), new(-12, 9.6f));
                for (var i = -6; i <= 6; i++)
                {
                    var q = i / 6.6f;
                    var dip = 3 * MathF.Sqrt(1 - (q * q));
                    v.Stroke(q * 12, 3.4f + dip, q * 12, 6.4f + dip, q * 12, 9.6f + dip, Clear(Vg.Col(226, 176, 200), 0.6f), 0.5f, 0.2f);
                }

                v.Ellipse(0, 1.8f, 12.4f, 3.6f, pink, L, 1.1f);
                foreach (var (x, len) in new[] { (-11f, 3f), (-8f, 5.4f), (-4.6f, 3.2f), (-1f, 5.6f), (2.6f, 3.4f), (6f, 5.4f), (9.4f, 3.4f), (11.6f, 2.2f) })
                {
                    var y0 = 1.8f + (3.3f * MathF.Sqrt(1 - (x * x / 154)));
                    v.Tri(x - 2, y0 - 0.8f, x + 2, y0 - 0.8f, x, y0 + 2.2f, pink);
                    Drip(v, x, y0, len, 1.2f, pink);
                }

                v.Arc(0, 1.8f, 11.4f, 3.1f, 3.3f, 4.5f, Clear(White, 0.95f), 0.7f);

                // Piso de arriba, con glaseado lila.
                Under(v, 0, 1.4f, 8.4f, 2, 0.4f);
                var lilac = Vg.Col(188, 142, 246);
                Skin(v, Vg.Col(255, 248, 236), 1.3f, new(-8, -6.4f), new(0, -4.6f), new(8, -6.4f), new(8, -0.6f), new(5, 1.6f), new(0, 2.4f), new(-5, 1.6f), new(-8, -0.6f));
                v.Ellipse(0, -6.6f, 8.4f, 2.6f, lilac, L, 1.1f);
                foreach (var (x, len) in new[] { (-7.2f, 2.4f), (-4.4f, 4.4f), (-1.4f, 2.6f), (1.8f, 4.6f), (4.8f, 2.8f), (7.4f, 2f) })
                {
                    var y0 = -6.6f + (2.3f * MathF.Sqrt(1 - (x * x / 71)));
                    v.Tri(x - 1.7f, y0 - 0.7f, x + 1.7f, y0 - 0.7f, x, y0 + 1.8f, lilac);
                    Drip(v, x, y0, len, 1, lilac);
                }

                v.Arc(0, -6.6f, 7.6f, 2.1f, 3.3f, 4.5f, Clear(White, 0.95f), 0.6f);

                // Perlas, pompones de nata y cerezas.
                for (var i = -4; i <= 4; i++)
                {
                    var q = i / 4.3f;
                    var y = 10.8f + (2.7f * MathF.Sqrt(1 - (q * q)));
                    Berry(v, q * 12, y, 1.45f, i % 2 == 0 ? Vg.Col(255, 250, 252) : pink);
                }

                for (var i = 0; i < 9; i++)
                    v.Circle(-8 + (i * 2), -1.4f + (2.4f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((i - 4) / 4.4f, 2)))), 0.5f, Gold, Vg.Darken(Gold, 0.4f), 0.25f);
                foreach (var s in new[] { -1, 1 })
                {
                    Whip(v, s * 9.6f, 1.4f, 2.2f);
                    Berry(v, s * 9.6f, -2, 1.5f, Red);
                }

                // El gran pompón de arriba.
                var bob = MathF.Sin(time * 3) * 0.6f;
                v.Curve(0, -7.4f, bob * 0.4f, -9.6f, bob, -11, L, 1.4f);
                Berry(v, bob, -13, 3.6f, Vg.Col(232, 48, 78));
                foreach (var (x, y, c) in new[] { (-4f, -7f, 1), (3.6f, -6.4f, 2), (-1.6f, -5.2f, 3), (5.4f, -7.2f, 1), (-9f, 2f, 2), (0.4f, 3.6f, 1), (6.4f, 3.4f, 3) })
                    v.At(new Vector2(x, y), x).Line(-0.6f, 0, 0.6f, 0, c == 1 ? Vg.Col(84, 180, 244) : c == 2 ? Vg.Col(255, 220, 70) : Vg.Col(110, 210, 116), 0.6f);
                Glint(v, -10.6f, -8, 1.4f + (Twinkle(time, 1) * 1.6f), Gold);
                Glint(v, 10.6f, -11, 1.4f + (Twinkle(time, 3) * 1.6f), Gold);
                break;
            }

            default:
                // Algo sin dibujo propio: una fiambrera de moogle.
                Table(v, 0, 11.6f, 13);
                Block(v, -13, -5, 13, 11, 3, Vg.Col(255, 164, 192), 1.4f);
                Round(v, -13.6f, -9, 13.6f, -3, 2.4f, Vg.Col(255, 214, 226), L, 1.3f);
                v.Line(-11, -7.6f, 6, -7.6f, White, 0.8f);
                MogFace(v.At(new Vector2(0, 4)), 0.6f, Red, true);
                break;
        }
    }

    /// <summary>Un fruto seco: almendra (0), avellana (1), anacardo (2) o pasa (3).</summary>
    private static void MixPiece(Vg v, float r, int kind)
    {
        switch (kind)
        {
            case 0:
                Skin(v, Vg.Col(196, 118, 62), MathF.Max(0.6f, r * 0.3f), new(0, -r * 1.35f), new(r * 0.86f, r * 0.1f), new(0, r), new(-r * 0.86f, r * 0.1f));
                foreach (var q in new[] { -0.44f, -0.12f, 0.2f, 0.5f })
                    v.Stroke(q * r * 0.4f, -r * 0.9f, q * r * 1.2f, 0, q * r * 0.6f, r * 0.7f, Clear(q < 0 ? Vg.Col(246, 196, 140) : Vg.Col(120, 58, 28), 0.7f), r * 0.1f, 0.1f);
                v.Ellipse(-r * 0.34f, -r * 0.3f, r * 0.12f, r * 0.24f, Clear(White, 0.8f));
                break;
            case 1:
                v.Circle(0, 0, r, Vg.Col(172, 98, 50), L, MathF.Max(0.6f, r * 0.28f));
                foreach (var q in new[] { -0.6f, -0.2f, 0.24f, 0.62f })
                    v.Stroke(q * r * 0.7f, -r * 0.3f, q * r * 1.2f, r * 0.2f, q * r * 0.6f, r * 0.8f, Clear(Vg.Col(110, 54, 28), 0.6f), r * 0.09f, 0.1f);
                v.Ellipse(0, -r * 0.6f, r * 0.72f, r * 0.34f, Vg.Col(240, 206, 158), Clear(Vg.Col(120, 66, 36), 0.7f), r * 0.08f);
                Specks(v, 0, -r * 0.6f, r * 0.54f, r * 0.22f, 7, Vg.Col(196, 146, 96), r * 0.07f, 2);
                v.Ellipse(-r * 0.42f, r * 0.04f, r * 0.2f, r * 0.14f, Clear(White, 0.9f));
                break;
            case 2:
                v.Arc(0, 0, r * 0.8f, r * 0.7f, 0.2f, 3.4f, Vg.Mix(L, Vg.Col(170, 110, 50), 0.3f), r * 1.02f);
                v.Arc(0, 0, r * 0.8f, r * 0.7f, 0.26f, 3.34f, Vg.Col(248, 212, 144), r * 0.72f);
                v.Arc(0, -r * 0.06f, r * 0.92f, r * 0.84f, 1.4f, 3, Clear(White, 0.75f), r * 0.14f);
                v.Arc(0, 0, r * 0.62f, r * 0.5f, 0.5f, 2.8f, Clear(Vg.Col(190, 126, 60), 0.7f), r * 0.12f);
                break;
            default:
                Skin(v, Vg.Col(158, 34, 66), MathF.Max(0.6f, r * 0.28f), new(-r * 0.92f, 0), new(-r * 0.5f, -r * 0.66f), new(r * 0.3f, -r * 0.72f), new(r * 0.92f, -r * 0.1f), new(r * 0.5f, r * 0.66f), new(-r * 0.4f, r * 0.7f));
                foreach (var q in new[] { -0.3f, 0.1f, 0.44f })
                    v.Stroke(-r * 0.6f, q * r, 0, (q * r) - (r * 0.18f), r * 0.6f, (q * r) + (r * 0.1f), Clear(Vg.Col(84, 10, 34), 0.7f), r * 0.1f, 0.1f);
                v.Ellipse(-r * 0.3f, -r * 0.36f, r * 0.26f, r * 0.12f, Clear(Vg.Col(255, 200, 214), 0.95f));
                break;
        }
    }
}
