using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las cosechas con más miga: piel con poros, pliegues con relieve, hojas rizadas y gajos.</summary>
public static partial class GardenPainter
{
    private static readonly uint Dusk = Vg.Col(56, 26, 56);

    /// <summary>Pliegue con relieve: el surco y, justo debajo, el canto que coge la luz.</summary>
    internal static void Crease(Vg v, float x0, float y0, float cx, float cy, float x1, float y1, uint col, float w = 0.9f)
    {
        v.Stroke(x0 + 0.1f, y0 + (w * 0.75f), cx + 0.1f, cy + (w * 0.8f), x1 + 0.1f, y1 + (w * 0.75f), Vg.Col(255, 255, 255, 84), w * 0.8f, 0);
        v.Stroke(x0, y0, cx, cy, x1, y1, col, w * 1.15f, 0);
    }

    /// <summary>Reflejo alargado: halo y trazo nítido.</summary>
    internal static void Shine(Vg v, float x0, float y0, float cx, float cy, float x1, float y1, float w, float k = 0.85f)
    {
        v.Stroke(x0, y0, cx, cy, x1, y1, Vg.Col(255, 255, 255, (int)(80 * k)), w * 2.5f, 0);
        v.Stroke(x0, y0, cx, cy, x1, y1, Vg.Col(255, 255, 255, (int)(255 * k)), w, 0);
    }

    /// <summary>Sombra en lo que tiene debajo.</summary>
    private static void Rest(Vg v, float x, float y, float rx)
    {
        v.Soft(x, y, rx * 1.15f, 2.6f, Vg.Col(44, 24, 44), 0.34f, 0.2f);
        v.Soft(x, y - 0.3f, rx * 0.8f, 1.5f, Vg.Col(44, 24, 44), 0.34f, 0.4f);
    }

    /// <summary>Poros repartidos por una elipse, con su puntito de luz si se ven de cerca.</summary>
    internal static void Pores(Vg v, float x, float y, float rx, float ry, int n, uint col, float r)
    {
        var near = r * v.Scale > 1.4f;
        for (var i = 0; i < n; i++)
        {
            var (s, c) = MathF.SinCos(i * 2.39996f);
            var k = MathF.Sqrt((i + 0.5f) / n);
            var (px, py, q) = (x + (c * rx * k), y + (s * ry * k), r * (0.7f + (0.5f * ((i * 0.618f) % 1))));
            v.Circle(px, py, q, col);
            if (near)
                v.Circle(px + (q * 0.5f), py + (q * 0.6f), q * 0.5f, Vg.Col(255, 255, 255, 90));
        }
    }

    /// <summary>Luz que atraviesa la pulpa por abajo y brillo ancho por arriba.</summary>
    internal static void Juicy(Vg v, float x, float y, float rx, float ry, uint col)
    {
        v.Soft(x + (rx * 0.3f), y + (ry * 0.42f), rx * 0.56f, ry * 0.42f, Vg.Lighten(col, 0.42f), 0.5f);
        v.Soft(x - (rx * 0.34f), y - (ry * 0.4f), rx * 0.5f, ry * 0.42f, Vg.Lighten(col, 0.7f), 0.5f);
    }

    /// <summary>Hoja rizada en abanico (lechugas y coles): nervio claro que se ramifica y borde ondulado.</summary>
    internal static void Curl(Vg v, Vector2 root, Vector2 tip, float w, uint col, uint rib, float frill, int seed)
    {
        var d = tip - root;
        var len = d.Length();
        var (a, n) = (d / len, new Vector2(-d.Y, d.X) / len);
        const int m = 34;
        Span<Vector2> p = stackalloc Vector2[m];
        for (var i = 0; i < m; i++)
        {
            var k = i / (m - 1f);
            var ang = (k - 0.5f) * MathF.PI * 1.56f;
            var (s, c) = MathF.SinCos(ang);
            var r = 1 + (frill * MathF.Sin((k * 40) + seed)) + (frill * 0.5f * MathF.Sin((k * 71) + (seed * 2)));
            p[i] = root + (a * len * (0.5f + (0.5f * c * r))) + (n * w * s * r);
        }

        var mid = root + (a * len * 0.52f);
        v.Fan(mid, p, col, Vg.Mix(L, Vg.Darken(col, 0.6f), 0.5f), 0.95f);
        v.Soft(root.X + (a.X * len * 0.2f), root.Y + (a.Y * len * 0.2f), w * 0.7f, w * 0.6f, Vg.Mix(Vg.Darken(col, 0.4f), Dusk, 0.2f), 0.45f);
        var top = root + (a * len * 0.86f);
        v.Stroke(root.X, root.Y, mid.X, mid.Y, top.X, top.Y, rib, w * 0.15f, 0.2f);
        for (var i = 0; i < 4; i++)
        {
            var q = root + (a * len * (0.24f + (i * 0.14f)));
            foreach (var side in stackalloc[] { -1f, 1f })
            {
                var e = q + (a * len * 0.17f) + (n * side * w * (0.72f - (i * 0.09f)));
                var b = q + (a * len * 0.03f) + (n * side * w * 0.34f);
                v.Stroke(q.X, q.Y, b.X, b.Y, e.X, e.Y, Vg.WithAlpha(rib, 0.8f), w * 0.075f, 0.1f);
            }
        }
    }

    /// <summary>Gota de rocío.</summary>
    internal static void Dew(Vg v, float x, float y, float r)
    {
        v.Soft(x + (r * 0.3f), y + (r * 0.5f), r * 1.4f, r * 1.2f, Dusk, 0.3f);
        v.Circle(x, y, r, Vg.Col(190, 230, 255, 235), Vg.Col(86, 146, 190), r * 0.24f);
        v.Soft(x + (r * 0.2f), y + (r * 0.35f), r * 0.6f, r * 0.45f, Vg.Col(255, 255, 255), 0.9f);
        v.Circle(x - (r * 0.34f), y - (r * 0.36f), r * 0.26f, Vg.Col(255, 255, 255));
    }

    /// <summary>Las que se dibujan aquí; falso: sigue <see cref="Produce"/>.</summary>
    private static bool Harvest(Vg v, string id, uint fruit, uint leaf, float t)
    {
        var deep = Vg.Mix(Vg.Darken(fruit, 0.42f), Dusk, 0.16f);
        var pale = Vg.Lighten(fruit, 0.6f);
        switch (id)
        {
            case "coerthas_carrot":
                Rest(v, 0, 15, 4);
                for (var pass = 0; pass < 2; pass++)
                    for (var i = 0; i < 5 - pass; i++)
                    {
                        var k = i - (2 - (pass * 0.5f));
                        Frond(v, k * 0.7f, -5.4f, 12.4f - (MathF.Abs(k) * 1.5f) - (pass * 2.4f), (-MathF.PI / 2) + (k * 0.42f), Vg.Mix(leaf, pass == 0 ? Vg.Darken(leaf, 0.24f) : Vg.Lighten(leaf, 0.3f), 0.7f), 5);
                    }

                Skin(v, fruit, 1.3f, new(-6.8f, -3.6f), new(-5.4f, -6), new(-1.8f, -6.8f), new(1.8f, -6.8f), new(5.4f, -6), new(6.8f, -3.6f), new(5.4f, 3), new(2.6f, 9.6f), new(0.9f, 14), new(0.3f, 16.4f), new(-0.9f, 13.6f), new(-2.6f, 9.4f), new(-5.4f, 3));
                Juicy(v, 0, 0, 6, 7, fruit);
                v.Ellipse(0, -6, 3.4f, 0.9f, Vg.WithAlpha(deep, 0.7f));
                foreach (var (x0, y0, x1, w) in new[] { (-5.8f, -2f, -1.2f, 1f), (6f, -0.6f, 1.6f, 1f), (-5f, 2.2f, -1.8f, 0.9f), (4.6f, 4.2f, 0.6f, 1f), (-3.8f, 5.6f, -0.4f, 0.9f), (3f, 8f, 0.4f, 0.8f), (-2.2f, 9.8f, 0.2f, 0.8f), (1.5f, 12f, 0f, 0.6f) })
                    Crease(v, x0, y0, (x0 + x1) / 2, y0 + 1.3f, x1, y0 + 0.5f, deep, w);
                foreach (var (x, y, s) in new[] { (-4.6f, 4.6f, -1f), (3.6f, 6.8f, 1f), (-1.8f, 11.4f, -1f) })
                    v.Stroke(x, y, x + (s * 1.6f), y + 0.2f, x + (s * 2.4f), y + 1.4f, Vg.Darken(fruit, 0.24f), 0.45f, 0);
                Shine(v, -4.2f, -4.2f, -4.2f, 0.4f, -2.8f, 4.4f, 1.2f);
                Shine(v, -2.2f, 6.4f, -1.8f, 8, -1.2f, 9.6f, 0.7f, 0.7f);
                return true;

            case "popoto":
                Rest(v, 0, 11.6f, 11);
                foreach (var (b, k) in new[] { (v.At(new Vector2(8.6f, -3.4f), 0.5f, 0.62f), 0.12f), (v.At(new Vector2(-1.8f, 3), 0.12f), 0f) })
                {
                    var col = Vg.Darken(fruit, k);
                    b.Soft(1, 2.6f, 13, 9.4f, Dusk, 0.3f, 0.5f);
                    Skin(b, col, 1.3f, new(-12, 1), new(-10.6f, -5.4f), new(-4, -8.2f), new(3, -7), new(9, -5.6f), new(12, 0.6f), new(9.6f, 6.6f), new(3, 8), new(-4, 8.6f), new(-10, 6.4f));
                    Juicy(b, 0, 0, 11, 7.4f, col);
                    foreach (var (x, y, r) in new[] { (-6.6f, -1f, 1f), (0.4f, 3.2f, 1.1f), (5.8f, -1.6f, 0.9f), (-4.6f, 4.8f, 0.7f), (7.4f, 3.4f, 0.7f), (0.6f, -4.4f, 0.7f) })
                    {
                        // Los ojos de la patata: hoyuelo, ceja y brote.
                        b.Soft(x, y, 2.2f * r, 1.4f * r, deep, 0.5f);
                        Crease(b, x - (1.8f * r), y - 0.3f, x, y - (1.5f * r), x + (1.8f * r), y - 0.3f, deep, 0.8f * r);
                        b.Circle(x, y + 0.2f, 0.5f * r, Vg.Lighten(col, 0.5f), deep, 0.3f);
                    }

                    Pores(b, 0, 0, 10, 6.6f, 30, Vg.WithAlpha(deep, 0.5f), 0.34f);
                    Shine(b, -8.4f, -3.6f, -5.6f, -6.4f, -1, -6.4f, 1.1f, 0.6f);
                }

                v.Soft(-9, 10, 3, 1.2f, Vg.Col(96, 62, 44), 0.7f, 0.4f);
                return true;

            case "noscean_lettuce":
                Rest(v, 0, 13.4f, 10);
                for (var ring = 0; ring < 4; ring++)
                {
                    var c = Vg.Mix(Vg.Col(88, 166, 66), Vg.Col(232, 248, 168), ring * 0.32f);
                    var n = 9 - (ring * 2);
                    var r = 14.4f - (ring * 3.2f);
                    for (var i = 0; i < n; i++)
                    {
                        // De atrás hacia delante, para que las de delante tapen.
                        var o = i % 2 == 0 ? i / 2 : -(i / 2) - 1;
                        var a = (-MathF.PI / 2) + ((o + (ring % 2 * 0.5f)) * MathF.Tau / n);
                        var (s, cs) = MathF.SinCos(a);
                        Curl(v, new Vector2(cs * r * 0.1f, 1.6f + (s * r * 0.1f)), new Vector2(cs * r, 1.4f + (s * r * 0.92f)), r * 0.42f, Vg.Mix(c, Vg.Darken(c, 0.14f), i % 2), Vg.Lighten(c, 0.6f), 0.09f, i + (ring * 5));
                    }
                }

                v.Soft(0, 1, 3, 2.6f, Vg.Col(250, 255, 206), 0.7f);
                Dew(v, -7.6f, -5, 1.1f);
                Dew(v, 7, 5.6f, 1.2f);
                Dew(v, 3.6f, -8.4f, 0.8f);
                return true;

            case "midland_cabbage":
            case "snow_cabbage":
            {
                var snow = id == "snow_cabbage";
                var outer = snow ? Vg.Col(146, 198, 214) : Vg.Col(92, 164, 104);
                var rib = Vg.Lighten(fruit, 0.62f);
                Rest(v, 0, 13, 12);
                Curl(v, new Vector2(-2, 11), new Vector2(-14.6f, -7), 8, outer, rib, 0.05f, 2);
                Curl(v, new Vector2(2, 11), new Vector2(14.6f, -7), 8, Vg.Darken(outer, 0.08f), rib, 0.05f, 5);
                v.Soft(0, 3, 13, 12, Dusk, 0.32f, 0.5f);
                v.Circle(0, 0.8f, 11.4f, fruit, Vg.Mix(L, Vg.Darken(outer, 0.6f), 0.5f), 1.2f);

                // Hojas que envuelven el cogollo, una sobre otra.
                Curl(v, new Vector2(3, 12), new Vector2(3.6f, -10.4f), 8.4f, Vg.Lighten(fruit, 0.16f), rib, 0.02f, 1);
                Curl(v, new Vector2(6.4f, 11.4f), new Vector2(9, -7), 5.6f, Vg.Lighten(fruit, 0.06f), rib, 0.025f, 3);
                Curl(v, new Vector2(-3.4f, 12.4f), new Vector2(-5.6f, -8.8f), 7.6f, Vg.Lighten(fruit, 0.3f), rib, 0.022f, 8);
                Shine(v, -10.4f, 1, -10.4f, -4, -7, -7.4f, 0.9f, 0.7f);
                Curl(v, new Vector2(-3, 13.4f), new Vector2(-13.4f, 4.6f), 5, Vg.Lighten(outer, 0.16f), rib, 0.06f, 4);
                Curl(v, new Vector2(3, 13.4f), new Vector2(13.4f, 4.6f), 5, Vg.Lighten(outer, 0.06f), rib, 0.06f, 9);
                if (!snow)
                {
                    Dew(v, 4.6f, -4.6f, 1);
                    Dew(v, -9.6f, 6.4f, 0.9f);
                    return true;
                }

                v.Soft(-3, -9.6f, 7, 2.2f, Craft.White, 0.95f, 0.3f);
                v.Soft(9, -7, 4, 1.6f, Craft.White, 0.9f, 0.3f);
                Frost(v, 9, -9, 4, Craft.White);
                Frost(v, -10, 8, 2.8f, Craft.White);
                Glint(v, -2, -11, 1 + (Twinkle(t, 1) * 1.6f), Craft.White);
                return true;
            }

            case "ruby_tomato":
                Rest(v, 0, 12.4f, 8);
                Skin(v, fruit, 1.3f, new(-12, 1.6f), new(-10.4f, -4.6f), new(-5, -7.4f), new(0, -6), new(5, -7.4f), new(10.4f, -4.6f), new(12, 1.6f), new(9, 9), new(3.4f, 12.4f), new(-3.4f, 12.4f), new(-9, 9));
                foreach (var s in new[] { -1f, 1f })
                {
                    v.Stroke(s * 3.6f, -6, s * 8.4f, 2, s * 4, 11.6f, Vg.WithAlpha(deep, 0.34f), 2, 0);
                    v.Stroke(s * 7.6f, -5.6f, s * 12, 2, s * 8.4f, 8, Vg.WithAlpha(deep, 0.22f), 1.4f, 0);
                }

                Juicy(v, 0, 2, 11, 10, fruit);
                Shine(v, -9, 0, -8.8f, -3.8f, -5.4f, -4.8f, 1.9f, 0.95f);
                Gloss(v, -9.2f, 3, 0.7f, 1);
                v.Stroke(9.6f, 4, 8.4f, 8, 4.6f, 10.4f, Vg.Col(255, 206, 180, 170), 0.8f, 0);
                v.Soft(0, -5, 7, 2.4f, deep, 0.5f);
                Calyx(v, 0, -6.4f, 8.4f, leaf, 7);
                Dew(v, 5.4f, 0.6f, 1.1f);
                return true;

            case "krakka_root":
                Rest(v, 0, 15, 6);
                TopLeaves(v, 0, -6, 12, leaf, Vg.Col(236, 150, 200), 5, 0.9f);
                Skin(v, fruit, 1.3f, new(-6.6f, -4.6f), new(-2.6f, -7.2f), new(2.6f, -7.2f), new(6.6f, -4.6f), new(8, 0.6f), new(5.8f, 6.6f), new(6.2f, 11), new(7.8f, 15.4f), new(4, 14.2f), new(0.8f, 8.8f), new(-2.4f, 13), new(-6.8f, 16), new(-5.6f, 10), new(-5.8f, 6), new(-8, 0.6f));
                Juicy(v, 0, 0, 7, 7, fruit);
                foreach (var (y, w) in new[] { (-4.2f, 5.6f), (-1f, 7f), (2.4f, 6.8f), (5.6f, 5.4f) })
                {
                    Crease(v, -w, y, -w * 0.4f, y + 1.8f, w * 0.14f, y + 1.1f, deep, 1);
                    Crease(v, w * 0.36f, y + 1.5f, w * 0.72f, y + 1.5f, w, y - 0.1f, deep, 0.9f);
                }

                Crease(v, 3.4f, 10.6f, 4.6f, 11.2f, 5.8f, 10.8f, deep, 0.8f);
                Crease(v, -5.6f, 11.4f, -4, 11.8f, -3, 10.6f, deep, 0.8f);
                foreach (var (x, y, s) in new[] { (-7.4f, 3f, -1f), (7f, 4f, 1f), (6.6f, 12.4f, 1f), (-6.4f, 13f, -1f) })
                    v.Stroke(x, y, x + (s * 1.8f), y + 0.2f, x + (s * 2.8f), y + 1.6f, Vg.Darken(fruit, 0.26f), 0.6f, 0);
                Shine(v, -4.8f, -4.6f, -6.4f, -0.6f, -5, 3, 1.2f, 0.8f);
                return true;

            case "kukuru_bean":
                Rest(v, 0, 12.4f, 9);
                Sprig(v, 0, -7, 9.4f, -2.1f, leaf);
                Sprig(v, 0, -7, 9.4f, -1, Vg.Lighten(leaf, 0.15f));
                foreach (var (x, y, a, c) in new[] { (-6.4f, -1.6f, -0.45f, 0.12f), (6.6f, -2f, 0.5f, 0.02f), (0.2f, 6f, 1.5f, -0.06f) })
                {
                    var b = v.At(new Vector2(x, y), a);
                    var col = c >= 0 ? Vg.Lighten(fruit, c) : Vg.Darken(fruit, -c);
                    b.Soft(0.8f, 1.4f, 6.6f, 9.4f, Dusk, 0.32f, 0.5f);
                    Skin(b, col, 1.3f, new(-1, -8.4f), new(3.4f, -7.4f), new(5.8f, -2), new(5.6f, 3), new(3.4f, 7.4f), new(-1, 8.4f), new(-5, 5.6f), new(-4, 0), new(-5, -5.6f));
                    Juicy(b, 1, 0, 5, 7.6f, col);

                    // La hendidura del cacao, honda y con su canto.
                    b.Stroke(-2.6f, -5.4f, -0.6f, 0, -2.6f, 5.4f, deep, 1.9f, 0);
                    b.Stroke(-1.7f, -5, 0.4f, 0, -1.7f, 5, Vg.WithAlpha(Vg.Lighten(col, 0.6f), 0.7f), 0.6f, 0);
                    foreach (var (px, py) in new[] { (1.4f, -5.6f), (3.8f, 1.4f), (1.6f, 5f), (4f, -2.6f) })
                        b.Stroke(px - 0.9f, py + 0.6f, px, py, px + 0.7f, py + 0.9f, Vg.WithAlpha(deep, 0.5f), 0.5f, 0);
                    Shine(b, 1.8f, -5.6f, 4, -3.8f, 4.2f, -0.6f, 1, 0.75f);
                }

                return true;

            case "sun_lemon":
                Rest(v, 0, 11, 9);
                for (var i = 0; i < 5; i++)
                {
                    var (s, c) = MathF.SinCos(-2.62f - (i * 0.32f) + 0.9f);
                    v.Stroke(c * 12.6f, (s * 12.6f) + 1, c * 14.4f, (s * 14.4f) + 1, c * 16.4f, (s * 16.4f) + 1, Vg.Col(255, 206, 74, (int)(140 + (110 * Twinkle(t, i)))), 1.3f, 0.2f);
                }

                Skin(v, fruit, 1.3f, new(-14.6f, 3.4f), new(-12.4f, 1.4f), new(-10, -2), new(-6, -5.8f), new(0, -7.2f), new(6, -6), new(10, -2.4f), new(12.4f, 0), new(14.8f, -0.4f), new(14.4f, 2.4f), new(11.4f, 4.4f), new(7, 8.8f), new(0, 10.8f), new(-6.6f, 9.4f), new(-11, 6));
                Juicy(v, 0, 1.6f, 10, 8, fruit);
                Pores(v, 0, 2, 10, 7, 46, Vg.WithAlpha(Vg.Darken(fruit, 0.3f), 0.5f), 0.36f);
                Crease(v, 11.4f, 1, 12, 2.2f, 11.4f, 3.6f, Vg.WithAlpha(deep, 0.6f), 0.7f);
                Crease(v, -11.6f, 2.4f, -12, 3.6f, -11.2f, 5, Vg.WithAlpha(deep, 0.6f), 0.7f);
                Shine(v, -8.6f, -0.8f, -6.4f, -4.6f, -1.8f, -5.2f, 1.6f, 0.95f);
                v.Stroke(9.8f, 3.4f, 6.4f, 8, 1.4f, 9.2f, Vg.Col(255, 255, 214, 200), 0.8f, 0);
                v.Soft(-1, -6, 3, 1.4f, deep, 0.5f);
                Stem(v, -1, -6, leaf);
                return true;

            case "mirror_apple":
                Rest(v, 0, 12, 7);
                Skin(v, fruit, 1.3f, new(0, -5), new(2.6f, -7.4f), new(7, -7.8f), new(11, -4), new(11.6f, 2), new(8.8f, 9), new(4.4f, 12.4f), new(0, 11), new(-4.4f, 12.4f), new(-8.8f, 9), new(-11.6f, 2), new(-11, -4), new(-7, -7.8f), new(-2.6f, -7.4f));
                Juicy(v, 0, 2, 11, 10, fruit);

                // Vetas doradas que bajan desde el rabo.
                for (var i = 0; i < 9; i++)
                {
                    var k = (i - 4) / 4f;
                    v.Stroke(k * 3, -5.4f + (MathF.Abs(k) * -1.2f), k * 11, -1, k * 10.4f, 4.4f + (i % 2 * 2.4f), Vg.Col(255, 206, 120, 74), 0.9f, 0);
                }

                Pores(v, 1, 3, 9, 7, 22, Vg.Col(255, 226, 170, 130), 0.3f);
                v.Soft(0, -5, 4.6f, 1.8f, deep, 0.75f, 0.2f);

                // El reflejo de espejo: una ventana de dos hojas.
                v.Poly(new Vector2[] { new(-9, -3.4f), new(-6.4f, -5.4f), new(-5.6f, 1.6f), new(-8.6f, 2.4f) }, Vg.Col(255, 255, 255, 205));
                v.Poly(new Vector2[] { new(-5.6f, -5.6f), new(-3.8f, -6), new(-3.4f, 1), new(-4.9f, 1.4f) }, Vg.Col(255, 255, 255, 160));
                v.Stroke(9.8f, 3, 8.4f, 8.4f, 4.4f, 10.8f, Vg.Col(255, 196, 190, 190), 0.9f, 0);
                Stem(v, 0, -5, leaf);
                Glint(v, 5.4f, 3.4f, 2.4f + (Twinkle(t, 0) * 2.2f), Craft.White);
                Glint(v, 9, -9, 1 + (Twinkle(t, 2) * 1.4f), Craft.White);
                return true;

            case "garlean_garlic":
                Rest(v, 0, 13, 7);
                Rootlets(v, 0, 12, Vg.Col(206, 178, 136));
                Skin(v, fruit, 1.3f, new(-1.6f, -9), new(-0.4f, -13.4f), new(1.8f, -15.4f), new(2, -12), new(2.6f, -8), new(5.6f, -4), new(10, 0.4f), new(11.4f, 5.8f), new(8, 11), new(3, 12.8f), new(-3, 12.8f), new(-8, 11), new(-11.4f, 5.8f), new(-10, 0.4f), new(-5, -4));

                // Los dientes, cada uno con su volumen.
                foreach (var (x, w, k) in new[] { (-7.4f, 3.4f, 0.1f), (7.4f, 3.4f, 0.14f), (-3.8f, 3.8f, 0.03f), (3.9f, 3.8f, 0.07f), (0f, 3.8f, 0f) })
                {
                    v.Fan(new Vector2(x, 5), Craft.Soft(new Vector2(x * 0.24f, -6.4f), new((x * 0.7f) + (w * 0.8f), -0.6f), new(x + w, 5), new((x * 0.86f) + (w * 0.6f), 11), new((x * 0.7f), 12.4f), new((x * 0.86f) - (w * 0.6f), 11), new(x - w, 5), new((x * 0.7f) - (w * 0.8f), -0.6f)), Vg.Darken(fruit, k), Vg.WithAlpha(Vg.Col(150, 118, 130), 0.75f), 0.7f);
                    v.Soft(x - 0.6f, 9, w * 0.8f, 3, Vg.Col(196, 142, 196), 0.42f);
                    foreach (var o in new[] { -0.4f, 0.1f, 0.5f })
                        v.Stroke((x * 0.4f) + (o * 1.2f), -3.4f, x + (o * w * 1.3f), 4, (x * 0.8f) + (o * w), 11, Vg.Col(178, 130, 172, 90), 0.4f, 0);
                }

                Shine(v, -2.2f, 0, -3, 4, -1.8f, 7.4f, 1, 0.9f);
                Shine(v, -8.6f, 2.4f, -9.4f, 5, -8.4f, 7.6f, 0.7f, 0.7f);
                foreach (var o in new[] { -0.7f, 0.2f, 1 })
                    v.Stroke(1.6f, -14, o, -9, o * 1.8f, -5, Vg.Col(176, 146, 130, 170), 0.45f, 0);
                v.Stroke(6, -2.6f, 9.4f, -4.4f, 11.6f, -2, Vg.Col(236, 222, 226, 230), 1.8f, 0);
                v.Stroke(6, -2.6f, 9.4f, -4.4f, 11.6f, -2, Vg.Col(178, 150, 160, 200), 0.4f, 0);
                return true;

            case "sylkis_bud":
                Rest(v, 0, 14.6f, 6);
                for (var i = 0; i < 6; i++)
                {
                    var o = i % 2 == 0 ? (i / 2f) - 2.5f : 2.5f - (i / 2);
                    var (s, c) = MathF.SinCos((-MathF.PI / 2) + (o * 0.36f));
                    MogPainter.Feather(v, new Vector2(0, 12), new Vector2(c * 16.4f, 10 + (s * 20)), 4.6f, i % 2 == 0 ? Vg.Darken(leaf, 0.12f) : leaf, L, 1.1f, Vg.Lighten(leaf, 0.4f));
                }

                for (var i = 0; i < 5; i++)
                {
                    // Pétalos dorados cerrados.
                    var x = i switch { 0 => -3.4f, 1 => 3.4f, 2 => -1.8f, 3 => 1.9f, _ => 0f };
                    var c = Vg.Mix(Vg.Darken(fruit, 0.12f), Vg.Lighten(fruit, 0.3f), i / 4f);
                    Skin(v, c, 1, new(x * 0.4f, -10.6f + (MathF.Abs(x) * 0.5f)), new((x * 1.1f) + 2.8f, -3), new((x * 1.2f) + 2.6f, 3.4f), new(x * 0.5f, 9), new((x * 1.2f) - 2.6f, 3.4f), new((x * 1.1f) - 2.8f, -3));
                    foreach (var o in new[] { -0.9f, 0f, 0.9f })
                        v.Stroke(x * 0.5f, 7, (x * 1.15f) + (o * 1.6f), 0, (x * 0.6f) + (o * 0.6f), -6.6f, Vg.WithAlpha(deep, 0.3f), 0.45f, 0);
                }

                Shine(v, -1.4f, -6, -2.6f, -1.6f, -1.6f, 3, 0.9f, 0.9f);
                v.Soft(0, 1, 7, 8, Vg.Col(255, 240, 150), 0.24f + (0.1f * MathF.Sin(t * 2)));
                foreach (var s in new[] { -1, 1 })
                    MogPainter.Feather(v, new Vector2(0, 13), new Vector2(s * 9, 0.6f), 3.8f, Vg.Lighten(leaf, s < 0 ? 0.24f : 0.14f), L, 1, Vg.Lighten(leaf, 0.6f));
                Craft.Round(v, -2.8f, 10.6f, 2.8f, 14.8f, 1.3f, Vg.Lighten(leaf, 0.44f), L, 1);
                foreach (var x in new[] { -1.3f, 0f, 1.3f })
                    v.Line(x, 11.6f, x, 14, Vg.WithAlpha(Vg.Darken(leaf, 0.3f), 0.5f), 0.4f);
                Glint(v, 6, -9, 1 + (Twinkle(t, 0) * 1.8f), Vg.Col(255, 244, 180));
                return true;

            case "la_noscean_orange":
                Rest(v, 0, 13, 8);
                v.Circle(0, 1.8f, 11.4f, fruit, L, 1.3f);
                Juicy(v, 0, 1.8f, 11.4f, 11.4f, fruit);
                Pores(v, 0, 1.8f, 10.2f, 10.2f, 64, Vg.WithAlpha(Vg.Darken(fruit, 0.3f), 0.5f), 0.36f);
                Shine(v, -8.4f, 0, -7.8f, -4.8f, -3.4f, -6.4f, 1.8f, 0.95f);
                Gloss(v, -8.4f, 3, 0.6f, 0.9f);
                v.Stroke(9.4f, 4.4f, 7.6f, 9.4f, 2.6f, 11.4f, Vg.Col(255, 230, 170, 200), 0.9f, 0);
                v.Soft(0, -7.4f, 3.6f, 1.6f, deep, 0.6f);
                v.Star(0, -7.6f, 2.3f, Vg.Darken(leaf, 0.1f), 0.2f);
                Stem(v, 0, -7.4f, leaf, 0.95f);
                MogPainter.Blossom(v, -7, -7.4f, 4, Craft.White, Craft.Gold, L);
                return true;

            case "cieldalaes_pineapple":
                Rest(v, 0, 15.4f, 6);
                for (var row = 0; row < 3; row++)
                    for (var i = 0; i < 7 - (row * 2); i++)
                    {
                        var k = i - (3 - row);
                        var (s, c) = MathF.SinCos((-MathF.PI / 2) + (k * (0.34f - (row * 0.05f))));
                        var len = 13 - (MathF.Abs(k) * 1.3f) - (row * 2.8f);
                        MogPainter.Feather(v, new Vector2(k * 0.9f, -2), new Vector2(c * len * 0.9f, -3 + (s * len)), 1.8f, Vg.Mix(Vg.Darken(leaf, 0.2f), Vg.Lighten(leaf, 0.24f), (row * 0.4f) + (i % 2 * 0.2f)), L, 0.8f, Vg.Lighten(leaf, 0.5f));
                    }

                Skin(v, fruit, 1.3f, new(-6, -3.6f), new(0, -5), new(6, -3.6f), new(8.8f, 2), new(8.6f, 8), new(6, 13.4f), new(0, 15.6f), new(-6, 13.4f), new(-8.6f, 8), new(-8.8f, 2));

                // Rombos en relieve, cada uno con su espina.
                for (var row = 0; row < 7; row++)
                    for (var i = -2; i <= 2; i++)
                    {
                        var y = -2.2f + (row * 2.65f);
                        var half = 8.6f * MathF.Sqrt(MathF.Max(0.05f, 1 - MathF.Pow((y - 5.2f) / 10.8f, 2)));
                        var u = (i + (row % 2 * 0.5f)) / 2.35f;
                        if (MathF.Abs(u) > 0.95f || y > 13.4f)
                            continue;
                        var x = MathF.Sin(u * 1.5f) * half;
                        var w = 2.3f * MathF.Cos(u * 1.25f);
                        var c = Vg.Mix(Vg.Lighten(fruit, 0.22f), Vg.Darken(fruit, 0.2f), (u + 1) / 2);
                        v.Poly(new Vector2[] { new(x - w, y), new(x, y - 2.3f), new(x + w, y), new(x, y + 2.3f) }, c, Vg.WithAlpha(deep, 0.85f), 0.5f);
                        v.Tri(x - (w * 0.3f), y + 0.5f, x + (w * 0.3f), y + 0.5f, x, y - 1.2f, Vg.Lighten(fruit, 0.7f), Vg.WithAlpha(deep, 0.7f), 0.3f);
                    }

                v.Outline(Craft.Soft(new Vector2(-6, -3.6f), new(0, -5), new(6, -3.6f), new(8.8f, 2), new(8.6f, 8), new(6, 13.4f), new(0, 15.6f), new(-6, 13.4f), new(-8.6f, 8), new(-8.8f, 2)), L, 1.2f);
                Shine(v, -6.6f, 0, -8, 4, -6.6f, 8.4f, 1.2f, 0.6f);
                return true;

            case "summer_zucchini":
            {
                Rest(v, 0, 9, 12);
                var z = v.At(Vector2.Zero, -0.35f);
                Tulip(z.At(new Vector2(-12, 1.4f), -1.6f), 0, 0, 2, Vg.Col(255, 200, 70));
                Skin(z, fruit, 1.3f, new(-13.4f, 1.6f), new(-11.6f, -3), new(-6, -5), new(2, -4.8f), new(9, -3.4f), new(12.4f, 0), new(10.6f, 4.6f), new(3, 6.6f), new(-6, 7), new(-11.6f, 5.6f));
                foreach (var (y, w) in new[] { (-3.4f, 0.8f), (-1f, 1.3f), (1.6f, 1.4f), (4.2f, 1.1f) })
                {
                    z.Stroke(-11, y + 0.8f, 0, y - 0.9f, 10.8f, y * 0.8f, Vg.WithAlpha(Vg.Lighten(fruit, 0.4f), 0.8f), w, 0.1f);
                    z.Stroke(-10.4f, y + 1.7f, 0, y + 0.1f, 10.4f, (y * 0.8f) + 0.8f, Vg.WithAlpha(Vg.Darken(fruit, 0.36f), 0.4f), 0.5f, 0);
                }

                Pores(z, 0, 1, 10.6f, 4.8f, 40, Vg.WithAlpha(Vg.Lighten(fruit, 0.7f), 0.8f), 0.3f);
                Shine(z, -9, -2.4f, -2, -4.4f, 5, -3.6f, 0.9f, 0.7f);
                Skin(z, Vg.Col(158, 192, 100), 1.1f, new(10.6f, -2.6f), new(14, -2.4f), new(16.4f, -2.8f), new(16.6f, 1.8f), new(14, 1.8f), new(10.8f, 3.2f));
                foreach (var y in new[] { -1.3f, 0f, 1.2f })
                    z.Stroke(11, y * 1.2f, 13.6f, y, 16, y * 1.2f, Vg.Col(96, 132, 62, 170), 0.5f, 0.1f);
                z.Ellipse(16.4f, -0.5f, 0.8f, 2, Vg.Col(206, 220, 150), L, 0.6f);
                return true;
            }

            case "winter_beet":
                Rest(v, 0, 15.6f, 5);
                TopLeaves(v, 0, -5, 12.4f, leaf, Vg.Col(226, 74, 110), 5, 0.8f);
                Skin(v, fruit, 1.3f, new(-10, 0.6f), new(-7, -4.6f), new(0, -6.8f), new(7, -4.6f), new(10, 0.6f), new(8, 7), new(3, 10.6f), new(1.2f, 14), new(0.6f, 17), new(-1, 13.6f), new(-3, 10.6f), new(-8, 7));
                Juicy(v, 0, 1, 9.4f, 8, fruit);
                foreach (var y in new[] { -2.2f, 1.2f, 4.6f, 7.6f })
                {
                    var w = 8.4f - (MathF.Abs(y - 0.6f) * 0.7f);
                    Crease(v, -w, y - 0.6f, -w * 0.2f, y + 2.4f, w * 0.8f, y + 0.6f, Vg.WithAlpha(deep, 0.55f), 0.7f);
                }

                foreach (var (x, y, s) in new[] { (-6.6f, 7.6f, -1f), (6f, 8.2f, 1f), (1.6f, 12.6f, 1f) })
                    v.Stroke(x, y, x + (s * 1.6f), y + 0.6f, x + (s * 2.4f), y + 2.2f, Vg.Darken(fruit, 0.2f), 0.55f, 0);
                Shine(v, -7.8f, 1, -7.6f, -2.8f, -4, -4.4f, 1.4f, 0.85f);
                Frost(v, 10.4f, -8, 3.4f, Vg.Col(176, 214, 246));
                Frost(v, -10.4f, 9, 2.2f, Vg.Col(176, 214, 246));
                return true;

            case "dragon_pepper":
            {
                Rest(v, 2, 14.6f, 6);
                var f = MathF.Sin(t * 9) * 0.8f;
                v.Soft(9.4f, -8, 7, 8, Vg.Col(255, 170, 70), 0.4f);
                Craft.Flame(v, 9.4f, -4.4f, 3.8f, 11 + f, t);
                foreach (var (x, y, a, h) in new[] { (3.6f, -7f, -1.1f, 4.4f), (7.2f, -2.8f, -0.5f, 5f), (8.4f, 2f, -0.1f, 4.6f), (7.6f, 6.8f, 0.3f, 3.6f) })
                {
                    var (s, c) = MathF.SinCos(a);
                    v.Tri(x - (s * -1.7f), y - (c * 1.7f), x + (s * -1.7f), y + (c * 1.7f), x + (c * h), y + (s * h), Vg.Col(255, 184, 76), L, 0.8f);
                }

                FishPainter.Arm(v, new Vector2(-9, -5.6f), new Vector2(13.6f, -9.4f), new Vector2(1, 15.6f), 5.4f, 0.5f, fruit, Vg.Darken(fruit, 0.12f), 0);
                v.Soft(5, 3, 2.6f, 6, Vg.Col(255, 150, 70), 0.5f);
                foreach (var (x, y) in new[] { (-4.4f, -5.6f), (-0.6f, -5.6f), (2.8f, -4.6f), (0.6f, -3f), (5.4f, -2.2f), (3.4f, -0.8f), (6f, 0.8f), (4.2f, 2.8f), (6f, 4.2f), (4.4f, 6.4f), (3.8f, 9.2f) })
                    Crease(v, x - 1.4f, y - 0.4f, x, y + 1.9f, x + 1.4f, y - 0.4f, deep, 0.8f);
                Shine(v, -7, -7, -0.4f, -8, 3.8f, -4, 1.1f, 0.85f);
                Skin(v, leaf, 1.1f, new(-12.4f, -8.4f), new(-9.4f, -9.6f), new(-6.8f, -8.4f), new(-7.6f, -6.4f), new(-6.4f, -4.6f), new(-8, -3.4f), new(-8.6f, -1), new(-11.4f, -1.8f), new(-12.8f, -5));
                v.Curve(-11.6f, -6, -14, -8, -14.6f, -12, L, 3);
                v.Curve(-11.6f, -6, -14, -8, -14.6f, -12, leaf, 1.7f);
                v.Stroke(-12, -6.6f, -13.6f, -8.4f, -14.3f, -11.4f, Vg.Lighten(leaf, 0.5f), 0.5f, 0.1f);
                return true;
            }
        }

        return false;
    }
}
