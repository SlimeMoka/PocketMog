using System;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Muebles grandes: estanterías, armarios, chimenea, música, vitrinas y acuarios. Origen abajo en el centro.</summary>
public static partial class ItemPainter
{
    /// <summary>Un libro de pie con sus nervios y su título.</summary>
    private static void Book(Vg v, float x, float y, float w, float h, uint col, int kind, float lean = 0)
    {
        var b = v.At(new Vector2(x, y), lean);
        Block(b, 0, -h, w, 0, 0.8f, col, 1, false);
        b.Line(1.2f, -h + 1.6f, 1.2f, -1.6f, Vg.Lighten(col, 0.36f), 0.8f);
        var trim = Vg.Lighten(col, 0.6f);
        if (kind % 3 != 1)
        {
            b.Line(0.8f, -h + 4, w - 0.8f, -h + 4, trim, 0.9f);
            b.Line(0.8f, -3.4f, w - 0.8f, -3.4f, trim, 0.9f);
        }

        if (kind % 3 == 1)
            b.Rect(1.6f, -h * 0.74f, w - 1.4f, -h * 0.44f, trim);
        else if (kind % 3 == 2)
            b.Star(w / 2, -h * 0.5f, 1.5f, Gold);
    }

    /// <summary>Cristal con sus reflejos en diagonal.</summary>
    private static void Glass(Vg v, float x0, float y0, float x1, float y1, float a = 0.3f)
    {
        var (w, h) = (x1 - x0, y1 - y0);
        var s = MathF.Min(w * 0.5f, h * 0.8f);
        v.Poly(new Vector2[] { new(x0 + (w * 0.16f), y0), new(x0 + (w * 0.34f), y0), new(x0, y0 + (s * 1.4f)), new(x0, y0 + (s * 0.66f)) }, Vg.WithAlpha(White, a));
        v.Poly(new Vector2[] { new(x0 + (w * 0.42f), y0), new(x0 + (w * 0.48f), y0), new(x0, y0 + (s * 1.96f)), new(x0, y0 + (s * 1.7f)) }, Vg.WithAlpha(White, a * 0.7f));
    }

    /// <summary>Agua con reflejos, arena, piedras y algas: el interior de un acuario.</summary>
    private static void Water(Vg v, float x0, float y0, float x1, float y1, float time, uint top, uint deep)
    {
        const int bands = 6;
        for (var i = 0; i < bands; i++)
            v.Rect(x0, y0 + ((y1 - y0) * i / bands), x1, y0 + ((y1 - y0) * (i + 1) / bands) + 0.4f, Vg.Mix(top, deep, i / (bands - 1f)));
        var w = x1 - x0;
        for (var i = 0; i < 3; i++)
        {
            var x = x0 + (w * (0.2f + (i * 0.28f))) + (MathF.Sin((time * 0.5f) + i) * 3);
            v.Poly(new Vector2[] { new(x, y0), new(x + 6, y0), new(x - 3, y1 - 5), new(x - 13, y1 - 5) }, Vg.Col(255, 255, 255, 26));
        }

        // Superficie ondulada.
        for (var i = 0; i < 8; i++)
        {
            var (a, b) = (x0 + (w * i / 8), x0 + (w * (i + 1) / 8));
            v.Curve(a, y0 + 1.6f, (a + b) / 2, y0 + 1.6f + (MathF.Sin((time * 2) + i) * 1.6f), b, y0 + 1.6f, Vg.Col(240, 252, 255, 210), 1.3f);
        }

        // Arena con dos tonos y guijarros.
        var sand = Vg.Col(240, 216, 160);
        for (var i = 0; i < 5; i++)
            v.Ellipse(x0 + (w * (i + 0.5f) / 5), y1 - 1, w / 8.4f, 4 + (i % 2), Vg.Darken(sand, 0.1f));
        v.Rect(x0, y1 - 3.4f, x1, y1, sand);
        for (var i = 0; i < 9; i++)
            v.Circle(x0 + (w * ((i * 0.37f) % 0.94f)) + 2, y1 - 1.6f - (i % 2), 0.8f, Vg.Darken(sand, 0.24f));
    }

    /// <summary>Alga de cinta que se mece.</summary>
    private static void Weed(Vg v, float x, float y, float h, float time, uint col)
    {
        for (var i = 0; i < 3; i++)
        {
            var hh = h * (1 - (i * 0.22f));
            var s = MathF.Sin((time * 1.1f) + x + i) * 2.4f;
            var dx = (i - 1) * 3.2f;
            v.Curve(x + (dx * 0.4f), y, x + dx - s, y - (hh * 0.5f), x + dx + s, y - hh, Vg.Darken(col, 0.4f), 3.2f);
            v.Curve(x + (dx * 0.4f), y, x + dx - s, y - (hh * 0.5f), x + dx + s, y - hh + 0.6f, i == 1 ? Vg.Lighten(col, 0.16f) : col, 1.9f);
        }
    }

    private static void Swim(Vg v, string fish, float x, float y, float k, bool right, float time)
    {
        if (LakeCatalog.Get(fish) is not { } f)
            return;
        var s = v.At(new Vector2(x, y), 0, k);
        s.Stretch = new Vector2(right ? 1 : -1, 1);
        FishPainter.Draw(s, f, time);
    }

    private static bool Cabinet(Vg v, string id, float time, bool icon)
    {
        switch (id)
        {
            case "furn_bookshelf":
            {
                Shadow(v, 0, 0, 36);
                Block(v, -31, -4, 31, 0, 1, Vg.Darken(Walnut, 0.1f));
                Wood(v, -32, -98, 32, -2, Oak, 2, true);
                var cols = new[] { Vg.Col(226, 98, 98), Vg.Col(92, 154, 206), Vg.Col(240, 190, 92), Vg.Col(116, 178, 128), Vg.Col(168, 122, 206), Vg.Col(238, 144, 104), Vg.Col(88, 178, 178) };
                for (var s = 0; s < 3; s++)
                {
                    var y = -92 + (s * 30.4f);
                    v.Rect(-27, y, 27, y + 27, Vg.Col(98, 62, 44), L, 1.2f);
                    v.Rect(-27, y, 27, y + 4, Vg.Col(70, 42, 34, 150));
                    var x = -26f;
                    for (var b = 0; b < 8 && x < 24; b++)
                    {
                        var w = 5 + ((b * 5 + s * 2) % 3);
                        var h = 17 + ((b * 7 + s * 3) % 7);
                        // Un hueco en cada balda para un recuerdo.
                        if ((s == 0 && b == 5) || (s == 1 && b == 2) || (s == 2 && b == 4))
                        {
                            var c = new Vector2(x + 6, y + 27);
                            if (s == 0)
                            {
                                Pot(v, c.X, c.Y, 4.4f, 3, 7, Vg.Col(222, 130, 92));
                                foreach (var a in new[] { -0.7f, 0f, 0.7f })
                                    MogPainter.Feather(v, c + new Vector2(0, -8), c + new Vector2(MathF.Sin(a) * 7, -8 - (MathF.Cos(a) * 8)), 1.8f, Vg.Col(120, 194, 112), L, 0.9f);
                            }
                            else if (s == 1)
                            {
                                v.Rect(c.X - 4, c.Y - 3, c.X + 4, c.Y, Gold, L, 0.9f);
                                v.Circle(c.X, c.Y - 8, 5, Vg.Col(174, 224, 246), L, 1.1f);
                                v.Star(c.X, c.Y - 8 + (MathF.Sin(time * 2) * 0.6f), 2.2f, White, time * 0.5f);
                                v.Circle(c.X - 1.8f, c.Y - 10, 1.1f, White);
                            }
                            else
                            {
                                v.Circle(c.X, c.Y - 5, 4.6f, Linen, L, 1.1f);
                                v.Circle(c.X - 1.6f, c.Y - 5.4f, 0.7f, L);
                                v.Circle(c.X + 1.6f, c.Y - 5.4f, 0.7f, L);
                                v.Circle(c.X, c.Y - 4, 0.9f, Vg.Col(232, 100, 120));
                                v.Line(c.X, c.Y - 9.6f, c.X, c.Y - 12, L, 0.9f);
                                v.Circle(c.X, c.Y - 13.4f, 2, Vg.Col(236, 84, 100), L, 0.8f);
                            }

                            x += 12.4f;
                            continue;
                        }

                        if (x + w > 26.4f)
                            break;
                        Book(v, x, y + 27, w, h, cols[(b + (s * 3)) % cols.Length], b + s);
                        x += w + 0.4f;
                    }

                    Block(v, -29, y + 26, 29, y + 29.4f, 0.8f, Vg.Lighten(Oak, 0.1f), 1.1f, false);
                }

                Wood(v, -36, -103, 36, -96, Walnut, 1.6f);
                Block(v, -33, -97, 33, -94.4f, 0.8f, Vg.Lighten(Oak, 0.16f), 1, false);
                break;
            }

            case "furn_fireplace":
            {
                Shadow(v, 0, 0, 50);
                var brick = Vg.Col(206, 118, 94);
                Round(v, -40, -70, 40, 0, 1.6f, Vg.Darken(brick, 0.32f), L, 1.7f);
                for (var r = 0; r < 9; r++)
                {
                    var y = -69 + (r * 7.6f);
                    for (var x = -39f - ((r % 2) * 6.5f); x < 39; x += 13)
                    {
                        var (a, b) = (MathF.Max(x, -39) + 0.4f, MathF.Min(x + 12.2f, 39) - 0.4f);
                        if (b - a < 1.5f)
                            continue;
                        var tone = ((r * 5) + (int)(x + 60)) % 4;
                        Round(v, a, y + 0.4f, b, y + 7, 1, tone switch { 0 => Vg.Lighten(brick, 0.14f), 1 => Vg.Darken(brick, 0.1f), _ => brick });
                    }
                }

                // Boca en arco con dovelas de piedra.
                var stone = Vg.Col(220, 208, 196);
                Span<Vector2> mouth = stackalloc Vector2[15];
                Span<Vector2> ring = stackalloc Vector2[15];
                mouth[0] = new Vector2(-24, 0);
                mouth[14] = new Vector2(24, 0);
                ring[0] = new Vector2(-30, 0);
                ring[14] = new Vector2(30, 0);
                for (var i = 0; i < 13; i++)
                {
                    var (sin, cos) = MathF.SinCos(MathF.PI + (i * MathF.PI / 12));
                    mouth[i + 1] = new Vector2(cos * 24, -28 + (sin * 19));
                    ring[i + 1] = new Vector2(cos * 30, -28 + (sin * 25));
                }

                v.Fan(new Vector2(0, -20), ring, stone, L, 1.5f);
                for (var i = 1; i < 14; i += 2)
                    v.Line(mouth[i].X, mouth[i].Y, ring[i].X, ring[i].Y, Vg.Darken(stone, 0.34f), 1);
                foreach (var y in new[] { -9f, -19f })
                {
                    v.Line(-30, y, -24, y, Vg.Darken(stone, 0.34f), 1);
                    v.Line(24, y, 30, y, Vg.Darken(stone, 0.34f), 1);
                }

                v.Fan(new Vector2(0, -20), mouth, Vg.Col(58, 34, 38), L, 1.4f);
                var glow = icon ? 0.8f : 0.8f + (0.2f * MathF.Sin(time * 7));
                v.Ellipse(0, -9, 21, 10, Vg.Col(255, 136, 60, (int)(70 * glow)));
                v.Ellipse(0, -7, 14, 7, Vg.Col(255, 186, 90, (int)(80 * glow)));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(s * 13, -2.4f, -s * 9, -7, L, 6);
                    v.Line(s * 13, -2.4f, -s * 9, -7, Walnut, 4.2f);
                    v.Circle(s * 13, -2.4f, 2.4f, Vg.Lighten(Oak, 0.3f), L, 0.9f);
                    v.Arc(s * 13, -2.4f, 1.1f, 1.1f, 0, MathF.Tau, Walnut, 0.7f);
                }

                Flame(v, -8, -5, 6, 19, time, 1);
                Flame(v, 8, -5, 6, 17, time, 3.1f);
                Flame(v, 0, -4, 8, 27, time, 5);
                if (!icon)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var f = ((time * 0.55f) + (i * 0.25f)) % 1;
                        v.Circle((MathF.Sin((i * 2.4f) + (time * 2)) * 9), -14 - (f * 26), 0.9f, Vg.Col(255, 214, 110, (int)(230 * (1 - f))));
                    }

                    ScenePainter.AddLight(v.P(0, -16), 10 * v.Scale * glow, Vg.Col(255, 170, 90));
                }

                Block(v, -44, -2.6f, 44, 1.4f, 1, stone, 1.3f, false);
                Wood(v, -46, -78, 46, -69, Walnut, 2);
                Block(v, -42, -70.6f, 42, -67.6f, 0.8f, Vg.Lighten(Walnut, 0.2f), 1.1f, false);
                // Sobre la repisa: velas, un marco y un calcetín colgado.
                var c1 = Candle(v, -36, -78, 2.4f, 10, time, 0.4f);
                Candle(v, -29, -78, 2.4f, 6, time, 2);
                if (!icon)
                    ScenePainter.AddLight(v.P(c1), 3 * v.Scale, Vg.Col(255, 220, 140));
                Frame(v, 16, -94, 34, -78, 2.4f, Gold, Vg.Col(190, 224, 244));
                v.Heart(25, -86, 3.4f, Vg.Col(236, 100, 124));
                Pot(v, 0, -78, 4.6f, 3.4f, 7, Vg.Col(120, 170, 206), White);
                foreach (var (x, y, c) in new[] { (-4f, -91f, Vg.Col(250, 170, 186)), (4f, -91f, Vg.Col(255, 220, 130)), (0f, -94f, White) })
                {
                    v.Line(0, -86, x, y, Vg.Col(96, 158, 88), 1.2f);
                    MogPainter.Blossom(v, x, y, 3.2f, c, Gold, Vg.WithAlpha(L, 0.6f));
                }

                var sock = new Vector2[] { new(-37, -67), new(-29, -67), new(-29, -54), new(-24, -50), new(-26, -46), new(-33, -46), new(-37, -51) };
                MogPainter.Solid(v, new Vector2(-32, -57), sock, Vg.Col(226, 70, 82), Vg.Col(180, 46, 62), L, 1.3f, 0.86f, -0.3f, -0.3f);
                Block(v, -38, -69, -28, -64, 1.4f, White, 1.1f, false);
                break;
            }

            case "furn_orchestrion":
            {
                Shadow(v, 0, 0, 38);
                var red = Vg.Col(182, 84, 72);
                foreach (var x in new[] { -25f, 25f })
                    Knob(v, x, -2, 3);
                var body = Soft(new(-31, -4), new(-31, -30), new(-31, -58), new(-24, -76), new(0, -84), new(24, -76), new(31, -58), new(31, -30), new(31, -4), new(0, -3));
                MogPainter.Solid(v, new Vector2(0, -40), body, red, Vg.Darken(red, 0.24f), L, 1.7f, 0.94f, -0.5f, -0.5f);
                // Tubos de órgano arriba.
                for (var i = -2; i <= 2; i++)
                {
                    var h = 15 - (Math.Abs(i) * 3.4f);
                    Block(v, (i * 7.6f) - 3, -61 - h, (i * 7.6f) + 3, -57, 2.4f, Gold, 1.1f, false);
                    v.Line((i * 7.6f) - 1.4f, -59 - h, (i * 7.6f) - 1.4f, -59, Vg.Lighten(Gold, 0.6f), 1);
                    v.Ellipse(i * 7.6f, -60, 1.6f, 1, Vg.Darken(Gold, 0.5f));
                }

                Block(v, -29, -57.4f, 29, -53.4f, 1.4f, Gold, 1.2f);
                // Disco que gira detrás de una rejilla en flor.
                v.Circle(0, -34, 17.6f, Gold, L, 1.5f);
                v.Circle(0, -34, 15, Vg.Col(66, 42, 62), L, 1.2f);
                var spin = icon ? 0.5f : time * 1.6f;
                for (var i = 0; i < 8; i++)
                {
                    var (sin, cos) = MathF.SinCos(spin + (i * MathF.Tau / 8));
                    MogPainter.Feather(v, new Vector2(cos * 3, -34 + (sin * 3)), new Vector2(cos * 14, -34 + (sin * 14)), 3.4f, i % 2 == 0 ? Vg.Col(250, 220, 140) : Vg.Col(240, 168, 120), Vg.Darken(Gold, 0.5f), 0.8f);
                }

                Knob(v, 0, -34, 4);
                Block(v, -29, -14, 29, -10, 1.4f, Gold, 1.2f);
                foreach (var x in new[] { -20f, 0f, 20f })
                    v.Star(x, -7, 2.4f, Vg.Lighten(Gold, 0.2f));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 24, -50, s * 19, -46, s * 23, -42, Gold, 1.6f);
                    v.Curve(s * 24, -18, s * 19, -22, s * 23, -26, Gold, 1.6f);
                }

                v.Line(31, -30, 37, -30, L, 3);
                v.Line(37, -30, 37 + (MathF.Cos(spin) * 1.2f), -30 + (MathF.Sin(spin) * 6), L, 3);
                Knob(v, 37 + (MathF.Cos(spin) * 1.2f), -30 + (MathF.Sin(spin) * 6), 2.4f);
                if (!icon)
                    Notes(v, 14, -86, time);
                break;
            }

            case "furn_wardrobe":
            {
                Shadow(v, 0, 0, 38);
                foreach (var x in new[] { -26f, 26f })
                    Leg(v, x, -7, 0, 6, Walnut);
                Wood(v, -32, -96, 32, -5, Oak, 2, true);
                foreach (var s in new[] { -1, 1 })
                {
                    var (a, b) = s < 0 ? (-28f, -1f) : (1f, 28f);
                    Wood(v, a, -90, b, -22, Vg.Lighten(Oak, 0.1f), 1.6f, true, 1.3f);
                    // Panel en arco: uno con espejo, el otro con una rama labrada.
                    var cx = (a + b) / 2;
                    var pane = Soft(new(cx - 9, -30), new(cx - 9, -54), new(cx - 9, -76), new(cx, -84), new(cx + 9, -76), new(cx + 9, -54), new(cx + 9, -30), new(cx, -29));
                    if (s < 0)
                    {
                        v.Fan(new Vector2(cx, -56), pane, Vg.Col(206, 230, 244), L, 1.2f);
                        v.Line(cx - 5, -62, cx + 3, -74, White, 2.4f);
                        v.Line(cx - 5, -54, cx + 5, -69, Vg.WithAlpha(White, 0.7f), 1.2f);
                    }
                    else
                    {
                        v.Fan(new Vector2(cx, -56), pane, Vg.Lighten(Oak, 0.22f), Vg.Darken(Oak, 0.4f), 1.2f);
                        v.Curve(cx - 1, -34, cx + 4, -54, cx - 1, -76, Vg.Darken(Oak, 0.36f), 1.3f);
                        for (var i = 0; i < 5; i++)
                        {
                            var y = -40 - (i * 8);
                            var d = i % 2 == 0 ? 1 : -1;
                            MogPainter.Feather(v, new Vector2(cx + 1, y), new Vector2(cx + 1 + (d * 6), y - 5), 2, Vg.Col(148, 188, 118), Vg.Darken(Oak, 0.4f), 0.8f);
                        }

                        MogPainter.Blossom(v, cx - 1, -77, 3, Vg.Col(250, 190, 196), Gold, Vg.WithAlpha(L, 0.5f));
                    }

                    Knob(v, s * 4, -52, 2);
                    v.Line(s * 4, -50, s * 4, -46, Gold, 1.6f);
                }

                Wood(v, -28, -20, 28, -8, Vg.Lighten(Oak, 0.06f), 1.4f);
                Knob(v, -12, -14, 2.2f);
                Knob(v, 12, -14, 2.2f);
                Wood(v, -36, -101, 36, -94, Walnut, 1.8f);
                MogPainter.Solid(v, new Vector2(0, -103), Soft(new(-20, -100.6f), new(-12, -104), new(0, -109), new(12, -104), new(20, -100.6f)), Walnut, Vg.Darken(Walnut, 0.2f), L, 1.4f, 0.86f, -0.2f, -0.2f);
                v.Heart(0, -104, 2.6f, Gold);
                break;
            }

            case "furn_aquarium":
            {
                Shadow(v, 0, 0, 44);
                Water(v, -36, -74, 36, -26, time, Vg.Col(172, 230, 248), Vg.Col(80, 164, 214));
                Weed(v, -28, -29, 28, time, Vg.Col(96, 190, 120));
                Weed(v, 27, -29, 22, time, Vg.Col(226, 116, 150));
                Weed(v, -17, -29, 14, time, Vg.Col(150, 206, 100));
                // Castillo de piedra y burbujas.
                var stone = Vg.Col(196, 190, 210);
                Block(v, 1, -41, 17, -29, 0.6f, stone, 1.1f, false);
                foreach (var x in new[] { 1f, 13f })
                {
                    Block(v, x - 1.4f, -46, x + 5.4f, -29, 0.6f, Vg.Lighten(stone, 0.14f), 1.1f, false);
                    v.Tri(x - 2.6f, -46, x + 6.6f, -46, x + 2, -53, Vg.Col(232, 118, 112), L, 1.1f);
                    v.Rect(x + 1, -42, x + 3, -38, Vg.Col(76, 84, 120));
                }

                Round(v, 6.4f, -36, 11.6f, -29, 2.4f, Vg.Col(76, 84, 120), L, 0.9f);
                for (var i = 0; i < 2; i++)
                {
                    var ph = (time * 0.8f) + (i * 2.4f);
                    GoldFish(v, MathF.Sin(ph) * 24, -58 + (i * 11) + (MathF.Sin((time * 1.7f) + i) * 2.4f), MathF.Cos(ph) > 0, i == 0 ? Vg.Col(255, 156, 74) : Vg.Col(255, 226, 104), time + i);
                }

                if (!icon)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var b = ((time * 0.5f) + (i / 3f)) % 1;
                        v.Circle(-7 + (MathF.Sin((time * 3) + i) * 1.6f), -31 - (b * 40), 1.2f + (b * 0.9f), Vg.Col(255, 255, 255, 60), Vg.Col(255, 255, 255, (int)(220 * (1 - (b * 0.6f)))), 0.8f);
                    }
                }

                Glass(v, -36, -72, 36, -27, 0.26f);
                v.Outline(new Vector2[] { new(-37, -76), new(37, -76), new(37, -25), new(-37, -25) }, L, 3.4f);
                v.Outline(new Vector2[] { new(-37, -76), new(37, -76), new(37, -25), new(-37, -25) }, Vg.Col(214, 238, 248), 1.4f);
                Block(v, -40, -80, 40, -74, 1.8f, Vg.Col(108, 126, 160));
                v.Line(-20, -77, 20, -77, Vg.Col(255, 246, 190), 1.4f);
                Wood(v, -40, -27, 40, -3, Walnut, 1.8f);
                foreach (var s in new[] { -1, 1 })
                {
                    Wood(v, s < 0 ? -36 : 2, -22, s < 0 ? -2 : 36, -7, Oak, 1.4f, false, 1.2f);
                    Knob(v, s * 6, -14.6f, 1.9f);
                    Leg(v, s * 34, -4, 0, 5, Walnut);
                }

                break;
            }

            case "furn_piano":
            {
                Shadow(v, 0, 0, 48);
                var ebony = Vg.Col(74, 58, 74);
                foreach (var s in new[] { -1, 1 })
                    Leg(v, s * 39, -19, 0, 8, ebony);
                Block(v, -30, -10, 30, -6, 1.4f, Vg.Darken(ebony, 0.12f), 1.2f);
                for (var i = -1; i <= 1; i++)
                {
                    v.Line(i * 5, -7, i * 5, -2, Vg.Darken(Gold, 0.3f), 2);
                    v.Ellipse(i * 5, -1.4f, 2.2f, 1.2f, Gold, L, 0.8f);
                }

                Block(v, -44, -68, 44, -22, 2, ebony, 1.7f);
                Round(v, -39, -63, 39, -39, 1.4f, Vg.Lighten(ebony, 0.1f), Vg.Darken(ebony, 0.4f), 1);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 35, -43, s * 26, -44, s * 28, -52, Gold, 1.4f);
                    v.Curve(s * 28, -52, s * 31, -58, s * 34, -53, Gold, 1.4f);
                    v.Circle(s * 35, -43, 1.4f, Gold);
                }

                // Atril con partitura.
                v.Poly(new Vector2[] { new(-15, -60), new(-0.6f, -58), new(-0.6f, -41), new(-15, -43) }, Linen, L, 1.1f);
                v.Poly(new Vector2[] { new(15, -60), new(0.6f, -58), new(0.6f, -41), new(15, -43) }, Linen, L, 1.1f);
                for (var i = 0; i < 4; i++)
                {
                    v.Line(-13, -56 + (i * 3.4f), -3, -54.6f + (i * 3.4f), Vg.Col(170, 160, 170), 0.7f);
                    v.Line(3, -54.6f + (i * 3.4f), 13, -56 + (i * 3.4f), Vg.Col(170, 160, 170), 0.7f);
                    v.Circle(-11 + (i * 2.6f), -53 + ((i * 5) % 4 * 1.6f), 1, L);
                    v.Circle(4 + (i * 2.6f), -52 + ((i * 3) % 4 * 1.6f), 1, L);
                }

                Block(v, -17, -41.6f, 17, -38.6f, 1, Vg.Lighten(ebony, 0.2f), 1, false);
                // Teclado: las teclas se hunden solas al ritmo.
                Block(v, -47, -30, 47, -18, 2, Vg.Lighten(ebony, 0.06f), 1.5f);
                var down = icon ? -1 : (int)(time * 4) * 5 % 14;
                for (var k = 0; k < 14; k++)
                {
                    var x = -42 + (k * 6);
                    var d = k == down ? 0.9f : 0;
                    Round(v, x + 0.2f, -28.4f + d, x + 5.8f, -20.4f + d, 0.8f, k == down ? Vg.Col(255, 232, 180) : Vg.Col(255, 253, 246), Vg.Col(130, 116, 130), 0.7f);
                }

                for (var k = 0; k < 13; k++)
                {
                    if (k % 7 is 2 or 6)
                        continue;
                    Round(v, -37.8f + (k * 6), -28.6f, -34.2f + (k * 6), -23.8f, 0.6f, L);
                }

                Block(v, -47, -72, 47, -66, 1.8f, Vg.Lighten(ebony, 0.08f), 1.5f);
                var fl = Candle(v, -36, -72, 2.2f, 8, time);
                Pot(v, 32, -72, 5, 3.6f, 8, Vg.Col(236, 146, 166), White);
                foreach (var a in new[] { -0.8f, -0.25f, 0.3f, 0.85f })
                    MogPainter.Feather(v, new Vector2(32, -81), new Vector2(32 + (MathF.Sin(a) * 10), -81 - (MathF.Cos(a) * 11)), 2.4f, Vg.Col(122, 190, 116), L, 1);
                if (!icon)
                {
                    ScenePainter.AddLight(v.P(fl), 3 * v.Scale, Vg.Col(255, 220, 140));
                    Notes(v, 2, -80, time);
                }

                break;
            }

            case "furn_stove":
            {
                Shadow(v, 0, 0, 40);
                var iron = Vg.Col(96, 104, 126);
                Block(v, 13, -92, 23, -46, 1, iron, 1.4f);
                Block(v, 11, -80, 25, -76, 1.2f, Vg.Lighten(iron, 0.18f), 1.1f);
                Block(v, 9, -98, 27, -91, 2, Vg.Lighten(iron, 0.1f), 1.4f);
                foreach (var x in new[] { -26f, 26f })
                    v.Curve(x, -6, x * 1.18f, -4, x * 1.12f, 0, L, 5);
                Block(v, -33, -45, 33, -4, 3, iron, 1.7f);
                Round(v, -26, -36, 9, -10, 4, Vg.Lighten(iron, 0.14f), L, 1.3f);
                Round(v, -22, -32, 5, -13, 3, Vg.Col(56, 32, 38), L, 1.2f);
                for (var i = 0; i < 3; i++)
                    Flame(v, -16 + (i * 7.6f), -13, 4, 12 + ((i % 2) * 4), time, i * 1.9f);
                for (var i = 0; i < 4; i++)
                    v.Line(-18.4f + (i * 6.2f), -32, -18.4f + (i * 6.2f), -13, Vg.Darken(iron, 0.34f), 1.4f);
                v.Line(-14, -35.6f, -3, -35.6f, Gold, 1.8f);
                foreach (var y in new[] { -34f, -23f, -12f })
                {
                    Knob(v, 21, y, 3.4f);
                    v.Line(21, y, 21 + (MathF.Sin(y) * 2), y - 2, L, 0.9f);
                }

                Block(v, -37, -50, 37, -43.6f, 2, Vg.Lighten(iron, 0.2f), 1.5f);
                // Olla esmaltada con su guiso, y una tetera pequeña.
                var enamel = Vg.Col(228, 96, 84);
                var bump = icon ? 0 : MathF.Sin(time * 9) * 0.3f;
                foreach (var s in new[] { -1, 1 })
                    v.Arc(-13 + (s * 17), -60, 3.2f, 3, 0, MathF.Tau, L, 2.6f);
                MogPainter.Solid(v, new Vector2(-13, -58), Soft(new(-29, -67), new(-28, -58), new(-24, -51), new(-13, -50), new(-2, -51), new(2, -58), new(3, -67), new(-13, -66)), enamel, Vg.Darken(enamel, 0.24f), L, 1.5f, 0.9f, -0.5f, -0.4f);
                v.Line(-25, -57.4f, -1, -57.4f, Vg.Col(255, 236, 214), 1.6f);
                v.Ellipse(-13, -67, 16.4f, 4, Vg.Lighten(enamel, 0.24f), L, 1.4f);
                v.Ellipse(-13, -66.6f, 13.6f, 2.8f, Vg.Col(246, 190, 104));
                v.Circle(-19, -67 + bump, 2, Vg.Col(236, 120, 74), L, 0.7f);
                v.Circle(-12, -66 - bump, 2.2f, Vg.Col(140, 196, 98), L, 0.7f);
                v.Circle(-6, -67 + bump, 1.8f, Vg.Col(255, 240, 210), L, 0.7f);
                v.Line(-16, -68, -26, -80, L, 3.2f);
                v.Line(-16, -68, -26, -80, Oak, 1.8f);
                if (!icon)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var f = ((time * 0.36f) + (i / 4f)) % 1;
                        v.Circle(-17 + (i * 3) + (MathF.Sin((time * 1.8f) + i) * 3), -72 - (f * 22), 2.2f + (f * 3.6f), Vg.Col(255, 255, 255, (int)(130 * (1 - f))));
                    }

                    ScenePainter.AddLight(v.P(-8, -20), 7 * v.Scale, Vg.Col(255, 160, 80));
                }

                break;
            }

            default:
                return false;
        }

        return true;
    }

    /// <summary>Pececito de colores de acuario, con cola de velo.</summary>
    private static void GoldFish(Vg v, float x, float y, bool right, uint col, float time)
    {
        var f = v.At(new Vector2(x, y));
        f.Stretch = new Vector2(right ? 1 : -1, 1);
        var flap = MathF.Sin(time * 7) * 1.4f;
        var soft = Vg.Lighten(col, 0.3f);
        MogPainter.Feather(f, new Vector2(-5, 0), new Vector2(-13, -4 + flap), 3, soft, L, 0.9f);
        MogPainter.Feather(f, new Vector2(-5, 0), new Vector2(-12, 5 + flap), 3, soft, L, 0.9f);
        f.Tri(-2, -3, 3, -3.4f, -2.6f, -7, soft, L, 0.9f);
        f.Ellipse(0, 0, 6.6f, 4.4f, Vg.Darken(col, 0.12f), L, 1.1f);
        f.Ellipse(-0.2f, -0.6f, 5.4f, 3.2f, col);
        f.Ellipse(0.8f, 1.6f, 3.4f, 1.4f, Vg.Lighten(col, 0.5f));
        f.Arc(0.4f, 0, 1.8f, 2.6f, -1, 1, Vg.Darken(col, 0.3f), 0.8f);
        f.Circle(3.6f, -1, 1.2f, L);
        f.Circle(3.9f, -1.4f, 0.45f, White);
    }

    private static bool Showcase(Vg v, string id, float time, bool icon)
    {
        switch (id)
        {
            case "furn_lake_tank":
            {
                Shadow(v, 0, 0, 54, 4.4f);
                Water(v, -45, -82, 45, -20, time, Vg.Col(150, 218, 244), Vg.Col(48, 122, 184));
                Weed(v, -37, -23, 34, time, Vg.Col(84, 178, 118));
                Weed(v, 38, -23, 38, time, Vg.Col(110, 190, 104));
                Weed(v, -26, -23, 18, time, Vg.Col(206, 112, 160));
                // Rocas y un arco de coral.
                var coral = Vg.Col(250, 140, 128);
                foreach (var (x, h, k) in new[] { (26f, 14f, 0.5f), (30f, 18f, 0f), (34f, 12f, -0.5f) })
                {
                    v.Curve(30, -23, x, -24 - (h * 0.4f), x - (k * 3), -23 - h, L, 4.4f);
                    v.Curve(30, -23, x, -24 - (h * 0.4f), x - (k * 3), -23 - h, coral, 2.8f);
                    v.Circle(x - (k * 3), -23 - h, 1.7f, Vg.Lighten(coral, 0.4f), L, 0.8f);
                }

                v.Ellipse(-10, -23, 8, 4.6f, Vg.Col(132, 138, 164), L, 1.1f);
                v.Ellipse(-11, -24.4f, 5, 2, Vg.Col(166, 172, 196));
                // Cofrecito que se abre y suelta burbujas.
                var open = icon ? 0.4f : MathF.Max(0, MathF.Sin(time * 0.9f));
                Block(v, 4, -31, 19, -22, 1, Vg.Col(176, 112, 64), 1.1f);
                v.Ellipse(11.5f, -31, 6, 1.6f, Gold);
                var lid = v.At(new Vector2(19, -31), open * 0.7f);
                Block(lid, -15, -5, 0, 0, 1.6f, Vg.Col(196, 130, 76), 1.1f);
                v.Circle(11.5f, -28, 1.3f, Gold, L, 0.7f);
                var p0 = time * 0.5f;
                Swim(v, "blizzard_char", MathF.Sin(p0) * 25, -68 + (MathF.Sin(p0 * 2.3f) * 2), 0.42f, MathF.Cos(p0) >= 0, time);
                Swim(v, "veil_dancer", MathF.Sin(p0 + 3.4f) * 26, -49 + (MathF.Sin(p0 * 1.9f) * 3), 0.44f, MathF.Cos(p0 + 3.4f) >= 0, time + 2);
                Swim(v, "basket_crab", -18 + (MathF.Sin(p0 + 2.2f) * 7), -30, 0.36f, true, time + 1);
                if (!icon)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var b = ((time * 0.4f) + (i / 4f)) % 1;
                        v.Circle(11 + (MathF.Sin((time * 3) + (i * 2)) * 2), -36 - (b * 42), 1.2f + b, Vg.Col(255, 255, 255, 60), Vg.Col(255, 255, 255, (int)(220 * (1 - (b * 0.7f)))), 0.8f);
                    }
                }

                Glass(v, -45, -80, 45, -21, 0.2f);
                foreach (var x in new[] { -46f, 46f })
                    Block(v, x - 2.4f, -84, x + 2.4f, -18, 1, Gold, 1.2f, false);
                Wood(v, -50, -91, 50, -82, Walnut, 2);
                Wood(v, -50, -21, 50, -2, Walnut, 2);
                Wood(v, -45, -17.4f, 45, -5.4f, Oak, 1.4f, false, 1.1f);
                Round(v, -13, -16, 13, -6.6f, 1.6f, Gold, L, 1.1f);
                Swim(v, "blizzard_char", 0, -11.4f, 0.17f, true, 0);
                foreach (var s in new[] { -1, 1 })
                {
                    Knob(v, s * 28, -11.4f, 2);
                    Knob(v, s * 44, -1.4f, 2.8f, Walnut);
                }

                break;
            }

            case "furn_platinum_fish":
            {
                // Pez de platino sobre su placa tallada.
                MogPainter.Solid(v, new Vector2(0, -34), Soft(new(-42, -34), new(-36, -50), new(-20, -57), new(0, -61), new(20, -57), new(36, -50), new(42, -34), new(36, -18), new(20, -10), new(0, -7), new(-20, -10), new(-36, -18)), Walnut, Vg.Darken(Walnut, 0.24f), L, 1.8f, 0.94f, -0.4f, -0.5f);
                v.Ellipse(0, -35, 35, 20.6f, Oak, Vg.Darken(Walnut, 0.4f), 1.3f);
                foreach (var y in new[] { -46f, -40f, -29f, -23f })
                    v.Curve(-24, y, 0, y + 1.6f, 24, y - 0.6f, Vg.Darken(Oak, 0.16f), 0.9f);
                foreach (var s in new[] { -1, 1 })
                {
                    MogPainter.Feather(v, new Vector2(s * 12, -11), new Vector2(s * 26, -13), 2.6f, Gold, L, 1, Vg.Darken(Gold, 0.3f));
                    MogPainter.Feather(v, new Vector2(s * 22, -13), new Vector2(s * 34, -20), 2.6f, Gold, L, 1, Vg.Darken(Gold, 0.3f));
                }

                var plat = Vg.Col(214, 230, 244);
                var dark = Vg.Col(104, 126, 158);
                foreach (var d in new[] { -1, 1 })
                    MogPainter.Feather(v, new Vector2(13, -35), new Vector2(31, -35 + (d * 11)), 4.4f, plat, dark, 1.3f, Vg.WithAlpha(dark, 0.6f));
                MogPainter.Horn(v, new Vector2(-9, -44), new Vector2(-2, -54), new Vector2(9, -53), new Vector2(9, -47), new Vector2(8, -43), plat, dark, 1.2f);
                for (var i = 0; i < 3; i++)
                    v.Line(-3 + (i * 4), -45, 1 + (i * 3.4f), -51, Vg.WithAlpha(dark, 0.6f), 0.8f);
                MogPainter.Solid(v, new Vector2(-3, -35), Soft(new(-24, -34), new(-18, -42), new(-6, -46), new(8, -43), new(18, -36), new(8, -28), new(-6, -25), new(-18, -28)), plat, Vg.Mix(plat, dark, 0.4f), dark, 1.5f, 0.88f, -0.4f, -0.7f);
                for (var c = 0; c < 4; c++)
                {
                    for (var r = 0; r < 3; r++)
                        v.Arc(-5 + (c * 5) + ((r % 2) * 2.2f), -39.4f + (r * 4), 2.2f, 2.2f, 0.1f, MathF.PI - 0.1f, Vg.WithAlpha(dark, 0.55f), 0.8f);
                }

                v.Curve(-18, -40, -6, -44, 8, -41, White, 2);
                v.Arc(-13, -35, 3.6f, 7, -1.2f, 1.2f, dark, 1.2f);
                v.Circle(-17, -37, 2.4f, Vg.Col(58, 66, 98));
                v.Circle(-17.6f, -37.8f, 0.9f, White);
                Round(v, -13, -18, 13, -11, 1.4f, Gold, L, 1.2f);
                v.Line(-9, -15.6f, 9, -15.6f, Vg.Darken(Gold, 0.4f), 0.9f);
                v.Line(-6, -13.4f, 6, -13.4f, Vg.Darken(Gold, 0.4f), 0.9f);
                for (var i = 0; i < 2; i++)
                {
                    var tw = MathF.Max(0, MathF.Sin((time * 2) + (i * 2.6f)));
                    v.Star(i == 0 ? 11 : -14, i == 0 ? -45 : -29, 4.6f * tw, White, time * 0.4f);
                }

                break;
            }

            case "furn_bug_case":
            {
                // Vitrina con láminas de bichos (los de verdad siguen vivos).
                Frame(v, -42, -68, 42, -6, 6, Oak, Vg.Col(253, 246, 228));
                var show = new[] { "oaks", "cherry", "jungle", "crystals" };
                for (var i = 0; i < show.Length; i++)
                {
                    var (x, y) = (i % 2 == 0 ? -18f : 18f, i < 2 ? -50f : -25f);
                    Round(v, x - 15.4f, y - 10.4f, x + 15.4f, y + 10.8f, 1.6f, Vg.Hsv(0.09f + (i * 0.19f), 0.13f, 0.98f), Vg.Col(210, 190, 156), 1);
                    foreach (var (cx, cy) in new[] { (-13f, -8f), (13f, -8f) })
                        v.Circle(x + cx, y + cy, 1, Vg.Darken(Gold, 0.2f));
                    var bug = WoodsCatalog.InZone(show[i]).OrderByDescending(b => b.Rarity).First();
                    BugPainter.Draw(v.At(new Vector2(x, y - 0.6f), 0, 0.42f), bug, time * 0.5f, 0.4f);
                    v.Line(x - 7, y + 8.6f, x + 7, y + 8.6f, Vg.Col(196, 160, 104), 1.4f);
                }

                Glass(v, -36, -62, 36, -12, 0.3f);
                foreach (var (x, y) in new[] { (-39f, -65f), (39f, -65f), (39f, -9f), (-39f, -9f) })
                    MogPainter.Leaf(v.At(new Vector2(x, y), 0, 0.5f), new Vector2(x > 0 ? -9 : 9, y > -30 ? -7 : 7), 4, Vg.Col(140, 196, 116), L);
                Knob(v, 0, -9, 2);
                break;
            }

            case "furn_beast_case":
            {
                Shadow(v, 0, 0, 40);
                foreach (var x in new[] { -28f, 28f })
                    Knob(v, x, -2.4f, 3, Walnut);
                Wood(v, -34, -101, 34, -4, Oak, 2, true);
                Round(v, -28, -95, 28, -10, 1.6f, Vg.Col(62, 70, 110), L, 1.3f);
                for (var i = 0; i < 3; i++)
                {
                    var y = -69 + (i * 28.6f);
                    v.Ellipse(0, y - 12, 26, 11, Vg.Col(120, 134, 190, 70));
                    Block(v, -28, y, 28, y + 3.4f, 0.8f, Vg.Lighten(Oak, 0.2f), 1, false);
                }

                var show = new[] { "cave_bat", "mushroom", "slime", "cactuar", "dragon", "bomb" };
                for (var i = 0; i < 6; i++)
                {
                    var hop = icon ? 0 : MathF.Abs(MathF.Sin((time * 1.4f) + i)) * 1.2f;
                    var at = new Vector2(i % 2 == 0 ? -14 : 14, -69 + (i / 2 * 28.6f));
                    Figurine(v.At(at), i, hop, time);
                }

                v.Line(0, -95, 0, -10, L, 4.4f);
                v.Line(0, -95, 0, -10, Oak, 2.6f);
                Knob(v, -4, -52, 1.8f);
                Knob(v, 4, -52, 1.8f);
                Glass(v, -28, -95, -2, -10, 0.2f);
                Glass(v, 2, -95, 28, -10, 0.2f);
                Wood(v, -38, -107, 38, -99, Walnut, 2);
                Round(v, -10, -106, 10, -100, 1.4f, Gold, L, 1);
                foreach (var x in new[] { -4.6f, 0f, 4.6f })
                    v.Circle(x, -103, 1.1f, Vg.Darken(Gold, 0.4f));
                break;
            }

            case "furn_tower_model":
            {
                Shadow(v, 0, 0, 36);
                foreach (var s in new[] { -1, 1 })
                    Leg(v, s * 25, -21, 0, 5, Walnut, s * 2);
                Wood(v, -33, -27, 33, -20.6f, Oak, 2);
                Block(v, -28, -30, 28, -26, 1.6f, Vg.Lighten(Walnut, 0.1f), 1.2f);
                MogPainter.Solid(v, new Vector2(0, -31), Soft(new(-26, -29), new(-20, -34), new(0, -36), new(20, -34), new(26, -29), new(0, -27)), Vg.Col(140, 200, 116), Vg.Col(96, 158, 90), L, 1.3f, 0.86f, 0, -0.6f);
                foreach (var (x, r) in new[] { (-20f, 3.4f), (20f, 3.8f), (15f, 2.8f) })
                {
                    v.Line(x, -31, x, -34, Walnut, 1.6f);
                    v.Circle(x, -36, r, Vg.Col(96, 168, 96), L, 1);
                    v.Circle(x - 0.8f, -37, r * 0.5f, Vg.Col(146, 206, 128));
                }

                var stone = Vg.Col(206, 198, 222);
                for (var i = 0; i < 4; i++)
                {
                    var w = 14.6f - (i * 2.5f);
                    var y = -31 - (i * 16.6f);
                    MogPainter.Solid(v, new Vector2(0, y - 8), new Vector2[] { new(-w, y), new(-w + 1.4f, y - 15), new(w - 1.4f, y - 15), new(w, y) }, stone, Vg.Darken(stone, 0.18f), L, 1.3f, 0.9f, -0.5f, -0.2f);
                    for (var k = 0; k < 4; k++)
                    {
                        var bx = (((k * 7) + (i * 3)) % 11 / 11f * 2 * (w - 5)) - (w - 5);
                        v.Rect(bx - 1.6f, y - 3.4f - (k * 3), bx + 1.6f, y - 1.8f - (k * 3), Vg.Darken(stone, 0.12f));
                    }

                    Block(v, -w - 1.8f, y - 17.6f, w + 1.8f, y - 14, 1, Vg.Lighten(stone, 0.3f), 1.1f, false);
                    var on = 0.65f + (0.35f * MathF.Sin((time * 2) + (i * 1.7f)));
                    if (i == 0)
                    {
                        Round(v, -3.8f, y - 10, 3.8f, y, 3, Vg.Col(148, 96, 62), L, 1.1f);
                        v.Line(0, y - 9, 0, y - 0.6f, Vg.Col(96, 58, 42), 0.8f);
                        v.Circle(1.6f, y - 4.4f, 0.7f, Gold);
                    }
                    else
                    {
                        v.Circle(0, y - 8, 5, Vg.Col(255, 214, 110, (int)(60 * on)));
                        Round(v, -2.6f, y - 11.4f, 2.6f, y - 4.6f, 2.2f, Vg.Mix(Vg.Col(120, 90, 90), Vg.Col(255, 224, 130), on), L, 1);
                        v.Line(0, y - 11, 0, y - 5, L, 0.7f);
                    }
                }

                var roof = Vg.Col(150, 104, 200);
                MogPainter.Horn(v, new Vector2(-10, -97), new Vector2(-4, -104), new Vector2(0, -118), new Vector2(4, -104), new Vector2(10, -97), Vg.Darken(roof, 0.14f), L, 1.4f);
                MogPainter.Horn(v, new Vector2(-7, -98), new Vector2(-3, -104), new Vector2(-0.4f, -115), new Vector2(1, -104), new Vector2(3, -98), roof);
                v.Line(0, -117, 0, -126, L, 1.6f);
                var flag = icon ? 0 : MathF.Sin(time * 3) * 1.5f;
                v.Poly(new Vector2[] { new(0, -126), new(11, -123.6f + flag), new(8, -121.6f + flag), new(0, -119) }, Vg.Col(238, 92, 104), L, 1);
                var cx = icon ? 0 : MathF.Sin(time * 0.6f) * 3;
                foreach (var (x, y) in new[] { (-19f, -66f), (17f, -88f) })
                    Cloud(v.At(new Vector2(x + cx, y)), stackalloc Vector3[] { new(-4, 0, 3), new(0, -2, 4), new(5, 0, 3) }, White, Vg.Col(222, 230, 246), Vg.Col(150, 160, 196));
                break;
            }

            case "furn_treasure":
            {
                Shadow(v, 0, 0, 50);
                var edge = Vg.Darken(Gold, 0.44f);
                // Tapa abierta por detrás.
                MogPainter.Solid(v, new Vector2(0, -48), Soft(new(-35, -32), new(-34, -50), new(-24, -61), new(0, -64), new(24, -61), new(34, -50), new(35, -32), new(0, -31)), Walnut, Vg.Darken(Walnut, 0.24f), L, 1.7f, 0.94f, 0, -0.4f);
                MogPainter.Solid(v, new Vector2(0, -44), Soft(new(-29, -32), new(-28, -48), new(-20, -56), new(0, -58), new(20, -56), new(28, -48), new(29, -32), new(0, -31)), Vg.Col(160, 58, 74), Vg.Col(112, 36, 56), L, 1.2f, 0.92f, 0, 0.8f);
                foreach (var x in new[] { -16f, 16f })
                    v.Line(x, -61, x, -56, Gold, 4);
                // Montón de monedas.
                v.Ellipse(0, -30, 29, 13, Vg.Darken(Gold, 0.16f), edge, 1.4f);
                for (var i = 0; i < 17; i++)
                {
                    var x = -23 + (i * 13.7f % 46);
                    var y = -40 + MathF.Abs(x * 0.24f) + (i * 5 % 9);
                    v.Ellipse(x, y, 4.8f, 3, i % 3 == 0 ? Vg.Lighten(Gold, 0.3f) : Gold, edge, 0.9f);
                    v.Ellipse(x - 0.4f, y - 0.3f, 2.8f, 1.6f, 0, Vg.WithAlpha(edge, 0.6f), 0.7f);
                }

                Cup(v, 17, -36, 0.78f, Vg.Lighten(Gold, 0.1f));
                Crown(v.At(new Vector2(-2, -42), -0.14f, 0.92f));
                Gem(v, -18, -41, 6, Vg.Col(108, 200, 250));
                Gem(v, 7, -38, 4, Vg.Col(120, 220, 150));
                v.Circle(-8, -36, 4, Vg.Col(240, 84, 112), L, 1);
                v.Circle(-9.2f, -37.2f, 1.2f, Vg.Col(255, 206, 218));
                for (var i = 0; i < 6; i++)
                    v.Circle(20 + (MathF.Sin(i * 0.7f) * 5), -34 + (i * 3), 1.5f, Vg.Col(255, 250, 244), L, 0.7f);
                // Caja con herrajes.
                Wood(v, -36, -28, 36, -1, Oak, 2);
                foreach (var y in new[] { -19f, -10f })
                    v.Line(-35, y, 35, y, Vg.Darken(Oak, 0.36f), 1.1f);
                Block(v, -37, -30, 37, -24.6f, 1.2f, Gold, 1.3f);
                foreach (var x in new[] { -31f, -17f, 17f, 31f })
                {
                    Block(v, x - 3.4f, -29.6f, x + 3.4f, 0, 1, Gold, 1.2f, false);
                    v.Circle(x, -26.6f, 0.9f, edge);
                    v.Circle(x, -3.6f, 0.9f, edge);
                }

                MogPainter.Solid(v, new Vector2(0, -20), Soft(new(-7, -29), new(7, -29), new(8, -20), new(0, -11), new(-8, -20)), Vg.Lighten(Gold, 0.2f), Gold, L, 1.3f, 0.86f, -0.3f, -0.4f);
                v.Circle(0, -21.6f, 2, L);
                v.Tri(-1.2f, -21, 1.2f, -21, 0, -16, L);
                foreach (var (x, y) in new[] { (-44f, -1f), (43f, -1f), (49f, 0f), (46f, -4f) })
                    v.Ellipse(x, y, 4.8f, 2.4f, Gold, edge, 1);
                for (var i = 0; i < 4; i++)
                {
                    var tw = MathF.Max(0, MathF.Sin((time * 1.7f) + (i * 1.9f)));
                    v.Star(-20 + (i * 14), -44 - ((i % 2) * 9), 4.8f * tw, Vg.Col(255, 255, 236), time * 0.4f);
                }

                break;
            }

            case "furn_chest":
            {
                Shadow(v, 0, 0, 30);
                MogPainter.Solid(v, new Vector2(0, -28), Soft(new(-26, -22), new(-26, -30), new(-20, -38), new(0, -41), new(20, -38), new(26, -30), new(26, -22), new(0, -21)), Vg.Lighten(Walnut, 0.06f), Vg.Darken(Walnut, 0.2f), L, 1.6f, 0.92f, -0.3f, -0.5f);
                v.Curve(-22, -31, 0, -37, 22, -31, Vg.Darken(Walnut, 0.3f), 1);
                Wood(v, -26, -22, 26, -1, Oak, 1.8f);
                v.Line(-25, -11, 25, -11, Vg.Darken(Oak, 0.36f), 1.1f);
                Block(v, -27, -25, 27, -20.4f, 1.2f, Gold, 1.2f);
                foreach (var x in new[] { -20f, 20f })
                {
                    v.Curve(x - 2.4f, -22, x - 2.6f, -34, x * 0.84f, -40, Gold, 3.4f);
                    Block(v, x - 3, -24, x + 3, 0, 1, Gold, 1.1f, false);
                    v.Circle(x, -4, 0.9f, Vg.Darken(Gold, 0.5f));
                    v.Circle(x, -15, 0.9f, Vg.Darken(Gold, 0.5f));
                }

                Block(v, -5, -27, 5, -13, 2, Vg.Lighten(Gold, 0.16f), 1.3f);
                v.Circle(0, -21, 1.7f, L);
                v.Tri(-1, -20, 1, -20, 0, -16, L);
                if (!icon)
                {
                    v.Star(15, -39, MathF.Max(0, 3 + (MathF.Sin(time * 3) * 2)), Vg.Col(255, 244, 180), time);
                    v.Star(-18, -30, MathF.Max(0, MathF.Sin((time * 2.2f) + 2) * 3), White, time);
                }

                break;
            }

            default:
                return false;
        }

        return true;
    }

    /// <summary>Gema tallada.</summary>
    internal static void Gem(Vg v, float x, float y, float r, uint col)
    {
        var g = v.At(new Vector2(x, y), 0, r / 6);
        g.Poly(new Vector2[] { new(-6, -2), new(-3.4f, -6), new(3.4f, -6), new(6, -2), new(0, 6.6f) }, col, L, 1.3f);
        g.Tri(-6, -2, -2, -2, 0, 6.6f, Vg.Darken(col, 0.16f));
        g.Tri(2, -2, 6, -2, 0, 6.6f, Vg.Darken(col, 0.26f));
        g.Poly(new Vector2[] { new(-3.4f, -6), new(3.4f, -6), new(2, -2), new(-2, -2) }, Vg.Lighten(col, 0.5f));
        g.Tri(-6, -2, -3.4f, -6, -2, -2, Vg.Lighten(col, 0.3f));
    }

    /// <summary>Las seis figuritas de la vitrina del bestiario, con los pies en el origen.</summary>
    private static void Figurine(Vg v, int kind, float hop, float time)
    {
        v.Ellipse(0, -0.4f, 8, 1.6f, Gold, L, 0.8f);
        switch (kind)
        {
            case 0:
            {
                var fur = Vg.Col(158, 128, 222);
                foreach (var s in new[] { -1, 1 })
                    v.Poly(new Vector2[] { new(s * 3, -13 - hop), new(s * 12, -19 - hop), new(s * 11, -11 - hop), new(s * 8, -12 - hop), new(s * 6, -8 - hop), new(s * 4, -10 - hop) }, Vg.Darken(fur, 0.16f), L, 1);
                foreach (var s in new[] { -1, 1 })
                    v.Tri(s * 1.4f, -16 - hop, s * 5, -15 - hop, s * 4.4f, -21 - hop, fur, L, 1);
                v.Circle(0, -12 - hop, 5.6f, fur, L, 1.1f);
                v.Circle(-2, -13 - hop, 1.2f, Vg.Col(255, 236, 130));
                v.Circle(2, -13 - hop, 1.2f, Vg.Col(255, 236, 130));
                v.Tri(-1.6f, -9.6f - hop, -0.2f, -9.6f - hop, -0.9f, -7.6f - hop, White);
                v.Tri(0.2f, -9.6f - hop, 1.6f, -9.6f - hop, 0.9f, -7.6f - hop, White);
                break;
            }

            case 1:
                Block(v, -4, -9, 4, 0, 2.6f, Vg.Col(252, 240, 218), 1.1f, false);
                v.Circle(-1.6f, -5, 0.8f, L);
                v.Circle(1.6f, -5, 0.8f, L);
                MogPainter.Solid(v, new Vector2(0, -11), Soft(new(-10, -8), new(-7, -16), new(0, -19), new(7, -16), new(10, -8), new(0, -7)), Vg.Col(236, 88, 84), Vg.Col(186, 56, 66), L, 1.2f, 0.88f, -0.4f, -0.4f);
                foreach (var (x, y, r) in new[] { (-4f, -13f, 1.7f), (2.6f, -15.4f, 1.4f), (5f, -10.4f, 1.2f) })
                    v.Circle(x, y, r, White);
                break;
            case 2:
            {
                var goo = Vg.Col(122, 218, 160);
                MogPainter.Solid(v, new Vector2(0, -6), Soft(new(-9, -1), new(-8, -8 - hop), new(0, -14 - (hop * 1.6f)), new(8, -8 - hop), new(9, -1), new(0, 0)), goo, Vg.Darken(goo, 0.2f), L, 1.2f, 0.88f, -0.3f, -0.5f);
                v.Ellipse(-3, -9 - hop, 1.6f, 2.2f, Vg.Lighten(goo, 0.7f));
                v.Circle(-2.6f, -5 - hop, 1, L);
                v.Circle(2.6f, -5 - hop, 1, L);
                v.Arc(0, -4 - hop, 1.4f, 1.2f, 0.2f, 2.9f, L, 0.9f);
                break;
            }

            case 3:
            {
                var green = Vg.Col(122, 200, 112);
                foreach (var (a, b, c, d) in new[] { (-3f, -11f, -8f, -15f), (3f, -11f, 8f, -8f), (-2f, -4f, -5f, 0f), (2f, -4f, 6f, -2f) })
                {
                    v.Line(a, b, c, d, L, 4);
                    v.Line(a, b, c, d, green, 2.4f);
                }

                Block(v, -4, -19, 4, -3, 3.8f, green, 1.1f, false);
                v.Circle(-1.6f, -14, 0.9f, L);
                v.Circle(1.6f, -14, 0.9f, L);
                v.Ellipse(0, -10.6f, 0.9f, 1.4f, L);
                for (var i = -1; i <= 1; i++)
                    v.Line(i * 1.4f, -18.6f, i * 2.4f, -21.4f, L, 0.8f);
                break;
            }

            case 4:
            {
                var egg = Vg.Col(240, 142, 104);
                v.Ellipse(0, -1.6f, 8.6f, 2.6f, Vg.Col(222, 184, 110), L, 1);
                MogPainter.Solid(v, new Vector2(0, -9), Soft(new(-6.6f, -6), new(-5, -14), new(0, -19), new(5, -14), new(6.6f, -6), new(0, -1)), egg, Vg.Darken(egg, 0.2f), L, 1.2f, 0.88f, -0.4f, -0.4f);
                foreach (var (x, y, r) in new[] { (-2.4f, -12f, 1.7f), (2.4f, -8f, 1.5f), (-1.6f, -5f, 1.2f), (2f, -14f, 0.9f) })
                    v.Circle(x, y, r, Vg.Col(255, 220, 150));
                break;
            }

            default:
            {
                var bomb = Vg.Col(246, 120, 74);
                Flame(v, 0, -13, 6, 10, time, 2);
                v.Circle(0, -8, 7, Vg.Darken(bomb, 0.16f), L, 1.2f);
                v.Circle(-0.5f, -8.6f, 5.6f, bomb);
                v.Tri(-4.6f, -10.6f, -1, -9, -4, -8, Vg.Col(255, 240, 150), L, 0.8f);
                v.Tri(4.6f, -10.6f, 1, -9, 4, -8, Vg.Col(255, 240, 150), L, 0.8f);
                v.Curve(-3.4f, -5, 0, -2.4f, 3.4f, -5, L, 1.4f);
                break;
            }
        }
    }
}
