using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Piezas de los interiores: suelos, paredes, ventanas, lámparas y los trastos que visten cada habitación.</summary>
public static partial class ScenePainter
{
    // ---------------- Suelos ----------------

    /// <summary>Tarima en perspectiva: cada tabla de su tono, con vetas, juntas y clavos.</summary>
    private static void Planks(Ctx c, uint col, uint seam, float step)
    {
        var v = c.Vg;
        c.Band(F, H, seam);
        var n = 0;
        for (var x = -step; x < c.W + step; x += step, n++)
        {
            var cut = F + 12 + (Rnd(n, 231) * 58);
            foreach (var (y0, y1, k) in new[] { (F, cut, 0), (cut, H, 1) })
            {
                var r = Rnd((n * 2) + k, 232);
                var tone = r < 0.5f ? Vg.Darken(col, r * 0.2f) : Vg.Lighten(col, (r - 0.5f) * 0.22f);
                Tile(c, x + 0.5f, x + step - 0.5f, y0 + 0.5f, y1 - 0.5f, tone);
                v.Line(Deep(c, x + 1.4f, y0), y0 + 1, Deep(c, x + 1.4f, y1), y1 - 1, Vg.WithAlpha(Vg.Lighten(tone, 0.4f), 0.55f), 1);
                if (!Fine(c))
                    continue;
                for (var g = 0; g < 2; g++)
                {
                    var gx = x + (step * (0.34f + (g * 0.32f)));
                    var (ga, gb) = (y0 + ((y1 - y0) * (0.1f + (0.2f * r))), y1 - ((y1 - y0) * (0.1f + (0.3f * Rnd(n, g + 5)))));
                    var (xa, xb) = (Deep(c, gx, ga), Deep(c, gx, gb));
                    v.Curve(xa, ga, ((xa + xb) / 2) + (g == 0 ? 1.4f : -1.4f), (ga + gb) / 2, xb, gb, Vg.WithAlpha(Vg.Darken(tone, 0.28f), 0.75f), 0.9f);
                }

                foreach (var nx in new[] { 0.2f, 0.8f })
                    v.Circle(Deep(c, x + (step * nx), cut), cut + (k == 0 ? -3 : 3), 0.8f, Vg.WithAlpha(Vg.Darken(seam, 0.3f), 0.9f));
            }
        }

        WallFoot(c);
    }

    /// <summary>Sombra de la pared sobre el suelo.</summary>
    private static void WallFoot(Ctx c)
    {
        c.Grad(F, F + 13, Vg.Col(40, 22, 30, 74), Vg.Col(40, 22, 30, 0));
        c.Vg.Line(0, F, c.W, F, Vg.Col(60, 36, 44, 190), 1.4f);
    }

    private static void Tiles(Ctx c, uint a, uint b, float step)
    {
        var v = c.Vg;
        c.Band(F, H, b);
        for (var r = 0; r < Rows.Length - 1; r++)
        {
            var (y0, y1) = (Rows[r], Rows[r + 1]);
            var n = 0;
            for (var x = -step; x < c.W + step; x += step, n++)
            {
                var k = Rnd((r * 37) + n, 241);
                var tone = k < 0.5f ? Vg.Darken(a, k * 0.12f) : Vg.Lighten(a, (k - 0.5f) * 0.2f);
                Tile(c, x + 0.7f, x + step - 0.7f, y0 + 0.6f, y1 - 0.6f, tone);
                if (!Fine(c))
                    continue;
                v.Line(Deep(c, x + 2, y0), y0 + 1.3f, Deep(c, x + step - 3, y0), y0 + 1.3f, Vg.WithAlpha(Vg.Lighten(tone, 0.5f), 0.6f), 0.9f);
                if (k > 0.9f)
                    v.Curve(Deep(c, x + (step * 0.3f), y0), y0 + 1, Deep(c, x + (step * 0.5f), y1), (y0 + y1) / 2, Deep(c, x + (step * 0.4f), y1), y1 - 1, Vg.WithAlpha(Vg.Darken(b, 0.2f), 0.7f), 0.9f);
            }
        }

        WallFoot(c);
    }

    /// <summary>Damero encerado, con reflejos.</summary>
    private static void Checker(Ctx c, uint a, uint b)
    {
        const float step = 30;
        c.Band(F, H, a);
        for (var r = 0; r < Rows.Length - 1; r++)
        {
            var n = r;
            for (var x = (c.W / 2) - (MathF.Ceiling(c.W / 2 / step) * step) - step; x < c.W + step; x += step, n++)
            {
                var tone = n % 2 == 0 ? a : b;
                Tile(c, x, x + step, Rows[r], Rows[r + 1], Rnd(n, r + 251) > 0.5f ? tone : Vg.Mix(tone, a, 0.06f));
                if (Fine(c))
                    c.Vg.Line(Deep(c, x + 2, Rows[r]), Rows[r] + 1, Deep(c, x + step - 2, Rows[r]), Rows[r] + 1, Vg.WithAlpha(Craft.White, n % 2 == 0 ? 0.7f : 0.24f), 0.9f);
            }
        }

        Gloss(c);
        WallFoot(c);
    }

    /// <summary>Brillos largos sobre un suelo pulido.</summary>
    private static void Gloss(Ctx c)
    {
        for (var i = 0; i < 4; i++)
        {
            var x = c.W * (0.12f + (i * 0.25f));
            c.Vg.Poly(new Vector2[] { new(Deep(c, x, F), F + 2), new(Deep(c, x + 15, F), F + 2), new(Deep(c, x + 26, H), H), new(Deep(c, x + 2, H), H) }, Vg.Col(255, 255, 255, 34));
        }
    }

    private static void Marble(Ctx c, uint a, uint vein)
    {
        const float step = 54;
        var v = c.Vg;
        c.Band(F, H, Vg.Darken(a, 0.16f));
        for (var r = 0; r < Rows.Length - 1; r += 2)
        {
            var (y0, y1) = (Rows[r], Rows[r + 2]);
            var n = 0;
            for (var x = -step; x < c.W + step; x += step, n++)
            {
                var k = Rnd((r * 19) + n, 261);
                Tile(c, x + 0.5f, x + step - 0.5f, y0 + 0.5f, y1 - 0.5f, Vg.Mix(a, vein, k * 0.18f));
                if (!Fine(c))
                    continue;
                for (var g = 0; g < 2; g++)
                {
                    var (p, q) = (x + (step * (0.1f + (0.4f * Rnd(n + g, r)))), x + (step * (0.55f + (0.4f * Rnd(n + g, r + 1)))));
                    v.Curve(Deep(c, p, y0), y0 + 1, Deep(c, q, y0), (y0 + y1) / 2, Deep(c, q - 5, y1), y1 - 1, Vg.WithAlpha(vein, 0.75f), 1);
                    v.Curve(Deep(c, (p + q) / 2, (y0 + y1) / 2), (y0 + y1) / 2, Deep(c, p, y1), (y0 + (y1 * 2)) / 3, Deep(c, p - 3, y1), y1 - 2, Vg.WithAlpha(vein, 0.5f), 0.8f);
                }

                v.Line(Deep(c, x + 2, y0), y0 + 1.2f, Deep(c, x + step - 2, y0), y0 + 1.2f, Craft.White, 0.9f);
                foreach (var kx in new[] { x })
                    v.Poly(new Vector2[] { new(Deep(c, kx, y1) - 4, y1), new(Deep(c, kx, y1), y1 - 1.9f), new(Deep(c, kx, y1) + 4, y1), new(Deep(c, kx, y1), y1 + 1.9f) }, Vg.Mix(vein, Craft.Gold, 0.5f));
            }
        }

        Gloss(c);
        WallFoot(c);
    }

    /// <summary>Alfombra ovalada del centro de la habitación.</summary>
    private static void FloorRug(Ctx c, float rx, float ry, uint col, uint trim)
    {
        var v = Stand(c, c.W * 0.5f, F + 46);
        Craft.Rug(v, rx, ry, col, trim);
        for (var i = 0; i < 12; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 12);
            v.Ellipse(k * rx * 0.68f, s * ry * 0.64f, 5, 1.9f, Vg.WithAlpha(trim, 0.8f));
        }

        v.Ellipse(0, 0, rx * 0.34f, ry * 0.36f, Vg.Lighten(col, 0.12f), Vg.WithAlpha(trim, 0.9f), 1.2f);
        MogPainter.DrawPom(v.At(Vector2.Zero, 0, 1), Pet.PomShape.Heart, Vg.Mix(trim, col, 0.2f), Vector2.Zero, ry * 0.2f, Ink(col), 0);
    }

    // ---------------- Paredes ----------------

    /// <summary>Sombra suave arriba y en las esquinas, para que la habitación tenga fondo.</summary>
    private static void WallShade(Ctx c, float k = 1)
    {
        c.Grad(0, 46, Vg.Col(50, 26, 40, (int)(74 * k)), Vg.Col(50, 26, 40, 0));
        var side = Vg.Col(50, 26, 40, (int)(54 * k));
        var none = Vg.Col(50, 26, 40, 0);
        c.Dl.AddRectFilledMultiColor(c.P(0, 0), c.P(44, F), side, none, none, side);
        c.Dl.AddRectFilledMultiColor(c.P(c.W - 44, 0), c.P(c.W, F), none, side, side, none);
    }

    /// <summary>Rodapié con moldura.</summary>
    private static void Skirting(Ctx c, uint col, float h = 11)
    {
        var v = c.Vg;
        v.Rect(-2, F - h, c.W + 2, F + 1, col, Ink(col), 1.2f);
        v.Line(0, F - h + 1.8f, c.W, F - h + 1.8f, Vg.Lighten(col, 0.4f), 1.4f);
        v.Line(0, F - (h * 0.36f), c.W, F - (h * 0.36f), Vg.Darken(col, 0.24f), 1);
        for (var i = 0; i < 9; i++)
        {
            var x = Rnd(i, 271) * c.W;
            v.Curve(x, F - (h * 0.6f), x + 16, F - (h * 0.7f), x + 30, F - (h * 0.6f), Vg.WithAlpha(Vg.Darken(col, 0.24f), 0.7f), 0.8f);
        }
    }

    /// <summary>Moldura del techo.</summary>
    private static void Cornice(Ctx c, uint col, float h = 10)
    {
        var v = c.Vg;
        v.Rect(-2, -3, c.W + 2, h, col, Ink(col), 1.3f);
        v.Line(0, h - 2, c.W, h - 2, Vg.Darken(col, 0.2f), 1.8f);
        v.Line(0, h * 0.3f, c.W, h * 0.3f, Vg.Lighten(col, 0.36f), 1.3f);
        c.Grad(h, h + 9, Vg.Col(50, 26, 40, 70), Vg.Col(50, 26, 40, 0));
    }

    /// <summary>Friso de paneles de madera hasta media pared.</summary>
    private static void Wainscot(Ctx c, float h, uint col, float step = 46)
    {
        var v = c.Vg;
        c.Band(F - h, F, col);
        var n = MathF.Round(c.W / step);
        var d = c.W / n;
        for (var i = 0; i < n; i++)
        {
            var x = i * d;
            v.Line(x, F - h, x, F, Vg.Darken(col, 0.18f), 1.2f);
            Craft.Round(v, x + 6, F - h + 8, x + d - 6, F - 15, 2, Vg.Lighten(col, 0.13f), Vg.WithAlpha(Ink(col), 0.65f), 1.2f);
            v.Line(x + 8, F - h + 10, x + d - 8, F - h + 10, Vg.Darken(col, 0.18f), 1.1f);
            v.Line(x + 8, F - 17, x + d - 8, F - 17, Vg.Lighten(col, 0.6f), 1.1f);
        }

        Craft.Round(v, -4, F - h - 3, c.W + 4, F - h + 3, 1.4f, Vg.Lighten(col, 0.34f), Ink(col), 1.2f);
        Skirting(c, Vg.Lighten(col, 0.2f), 10);
    }

    /// <summary>Viga vertical con su zapata y tornapuntas.</summary>
    private static void Beam(Ctx c, float x, uint col, float half = 7, bool braces = true)
    {
        var v = c.Vg;
        if (braces)
        {
            foreach (var s in new[] { -1, 1 })
            {
                v.Line(x + (s * half * 0.5f), 38, x + (s * 30), 9, Ink(col), 8);
                v.Line(x + (s * half * 0.5f), 38, x + (s * 30), 9, Vg.Darken(col, 0.08f), 5.6f);
            }
        }

        Craft.Wood(v, x - half, -3, x + half, F, col, 0.6f, true, 1.4f);
        for (var i = 0; i < 4; i++)
        {
            var y = 30 + (Rnd((int)x + i, 281) * (F - 60));
            v.Curve(x - (half * 0.4f), y, x + 1, y + 20, x - (half * 0.2f), y + 42, Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.8f), 1);
        }

        Craft.Wood(v, x - half - 3, F - 12, x + half + 3, F + 1, Vg.Lighten(col, 0.07f), 1, false, 1.3f);
    }

    /// <summary>Cuadro colgado: 0 montañas, 1 atardecer, 2 un moogle, 3 flores.</summary>
    private static void Picture(Ctx c, float x, float top, float w, float h, int kind)
    {
        var v = Stand(c, x, top);
        v.Line(-w * 0.3f, 0, 0, -9, Vg.Col(120, 90, 80), 1);
        v.Line(w * 0.3f, 0, 0, -9, Vg.Col(120, 90, 80), 1);
        Craft.Knob(v, 0, -9, 1.4f);
        v.Rect((-w / 2) + 2, 3, (w / 2) + 3, h + 3, Vg.Col(50, 26, 40, 50));
        var sky = kind switch { 1 => Vg.Col(252, 200, 150), 2 => Vg.Col(246, 214, 226), 3 => Vg.Col(250, 240, 216), _ => Vg.Col(178, 220, 244) };
        Craft.Frame(v, -w / 2, 0, w / 2, h, 4, kind % 2 == 0 ? Craft.Oak : Craft.Gold, sky);
        var (iw, ih) = ((w / 2) - 4.6f, h - 4.6f);
        switch (kind)
        {
            case 0:
            case 1:
            {
                var land = kind == 0 ? Vg.Col(120, 186, 126) : Vg.Col(206, 120, 110);
                v.Circle(iw * 0.5f, h * 0.36f, h * 0.1f, Vg.Col(255, 246, 190));
                v.Tri(-iw, ih, iw * 0.2f, ih, -iw * 0.35f, h * 0.36f, Vg.Mix(land, sky, 0.4f));
                v.Tri(-iw * 0.2f, ih, iw, ih, iw * 0.36f, h * 0.46f, Vg.Mix(land, sky, 0.2f));
                v.Tri(-iw * 0.48f, h * 0.48f, -iw * 0.22f, h * 0.48f, -iw * 0.35f, h * 0.36f, Craft.Linen);
                v.Rect(-iw, h * 0.76f, iw, ih, land);
                break;
            }

            case 2:
                ItemPainter.MogFace(v.At(new Vector2(0, h * 0.58f)), h * 0.022f, Vg.Col(236, 84, 90), true);
                break;
            default:
                for (var i = -1; i <= 1; i++)
                {
                    v.Curve(0, ih - 1, i * 3, h * 0.7f, i * iw * 0.5f, h * (0.42f + (MathF.Abs(i) * 0.08f)), Vg.Col(110, 160, 96), 1.4f);
                    MogPainter.Blossom(v, i * iw * 0.5f, h * (0.4f + (MathF.Abs(i) * 0.08f)), h * 0.075f, i == 0 ? Vg.Col(244, 130, 150) : Vg.Col(160, 150, 234), Craft.Gold, Ink(Vg.Col(200, 110, 140)));
                }

                break;
        }
    }

    // ---------------- Ventanas ----------------

    /// <summary>Lo que se ve por una ventana: cielo de la hora, nubes que pasan, estrellas y unas lomas con arbolitos.</summary>
    private static void Outside(Ctx c, Vg v, float x0, float y0, float x1, float y1)
    {
        var top = Vg.Mix(Vg.Mix(Vg.Col(24, 30, 80), Vg.Col(130, 198, 248), c.Day), Vg.Col(140, 110, 180), c.Dusk * 0.6f);
        var low = Vg.Mix(Vg.Mix(Vg.Col(64, 70, 130), Vg.Col(220, 240, 252), c.Day), Vg.Col(255, 176, 120), c.Dusk * 0.8f);
        var (w, h) = (x1 - x0, y1 - y0);
        var (a, b) = (v.P(x0, y0), v.P(x1, y1));
        c.Dl.PushClipRect(a, b, true);
        c.Dl.AddRectFilledMultiColor(a, b, top, top, low, low);
        if (c.Night > 0.3f)
        {
            for (var i = 0; i < 9; i++)
                v.Circle(x0 + (Rnd(i, 291) * w), y0 + (Rnd(i, 292) * h * 0.6f), 0.7f + (0.5f * MathF.Abs(MathF.Sin(c.T + i))), Vg.Col(255, 255, 230, (int)(240 * c.Night)));
        }

        for (var i = 0; i < 2; i++)
        {
            var cx = x0 + ((((c.T * 1.6f) + (i * w * 0.7f)) % (w + 40)) - 20);
            var cy = y0 + (h * (0.26f + (i * 0.17f)));
            var col = Vg.Mix(Vg.Col(120, 126, 180), Vg.Col(255, 255, 255), c.Day);
            foreach (var (px, py, r) in new[] { (-7f, 1f, 4f), (0f, -1.6f, 5.6f), (7f, 0.6f, 4.4f) })
                v.Circle(cx + px, cy + py, r, Vg.WithAlpha(col, 0.9f));
        }

        var far = Vg.Mix(Vg.Col(60, 84, 110), Vg.Col(150, 208, 150), c.Day);
        v.Ellipse(x0 + (w * 0.2f), y1 + (h * 0.12f), w * 0.6f, h * 0.38f, far);
        v.Ellipse(x0 + (w * 0.86f), y1 + (h * 0.14f), w * 0.56f, h * 0.32f, Vg.Darken(far, 0.1f));
        for (var i = 0; i < 3; i++)
        {
            var tx = x0 + (w * (0.18f + (i * 0.32f)));
            var ty = y1 - (h * (0.2f - (i % 2 * 0.05f)));
            v.Line(tx, ty + 4, tx, ty, Vg.Darken(far, 0.5f), 1.2f);
            v.Circle(tx, ty - 1.4f, MathF.Max(2, h * 0.045f), Vg.Darken(far, 0.2f));
        }

        c.Dl.PopClipRect();
    }

    /// <summary>Ventana con moldura, cruceta, alféizar con tiesto y cortinas recogidas; por ella se ve la hora que es.</summary>
    private static void Window(Ctx c, float cx, float top, float width, float height, uint frame, bool curtains, uint curtain, bool arch = false)
    {
        var v = c.Vg;
        var (x0, x1) = (cx - (width / 2), cx + (width / 2));
        var bottom = top + height;
        var line = Ink(frame);
        const float m = 5;
        if (arch)
        {
            var r = width / 2;
            var cy = top + r;
            v.Ellipse(cx, cy, r + m, r + m, frame, line, 1.5f);
            v.Rect(x0 - m, cy, x1 + m, bottom, frame);
            v.Line(x0 - m, cy, x0 - m, bottom, line, 1.5f);
            v.Line(x1 + m, cy, x1 + m, bottom, line, 1.5f);
            Outside(c, v, x0, cy, x1, bottom);

            // El medio punto: cielo con radios.
            var sky = Vg.Mix(Vg.Mix(Vg.Col(24, 30, 80), Vg.Col(134, 200, 248), c.Day), Vg.Col(140, 110, 180), c.Dusk * 0.6f);
            Span<Vector2> p = stackalloc Vector2[15];
            for (var i = 0; i < 15; i++)
            {
                var (s, k) = MathF.SinCos(MathF.PI + (i * MathF.PI / 14));
                p[i] = new Vector2(cx + (k * r), cy + (s * r) + (i is 0 or 14 ? 0.6f : 0));
            }

            v.Poly(p, sky, line, 1.2f);
            for (var i = 1; i < 4; i++)
            {
                var (s, k) = MathF.SinCos(MathF.PI + (i * MathF.PI / 4));
                v.Line(cx, cy, cx + (k * r), cy + (s * r), frame, 2);
            }

            v.Ellipse(cx, cy, r * 0.32f, r * 0.32f, frame, line, 1);
            v.Rect(x0, cy - 1.4f, x1, cy + 1.6f, frame);
            v.Outline(new Vector2[] { new(x0, cy), new(x0, bottom), new(x1, bottom), new(x1, cy) }, line, 1.2f, false);
            Craft.Block(v, cx - 5, top - m - 4, cx + 5, top + 3, 1.4f, Vg.Lighten(frame, 0.2f), 1.2f);
        }
        else
        {
            Craft.Frame(v, x0 - m, top - m, x1 + m, bottom + m, m, frame, 0);
            Outside(c, v, x0, top, x1, bottom);
            v.Outline(new Vector2[] { new(x0, top), new(x1, top), new(x1, bottom), new(x0, bottom) }, line, 1.2f);
        }

        // Reflejos y travesaños.
        var ty = arch ? top + (width / 2) : top;
        v.Poly(new Vector2[] { new(x0 + (width * 0.08f), bottom - 2), new(x0 + (width * 0.34f), ty + 2), new(x0 + (width * 0.48f), ty + 2), new(x0 + (width * 0.22f), bottom - 2) }, Vg.Col(255, 255, 255, 40));
        v.Line(cx, ty, cx, bottom, line, 3.8f);
        v.Line(cx, ty, cx, bottom, frame, 2.4f);
        var bars = height > 90 ? 3 : 2;
        for (var i = 1; i < bars; i++)
        {
            var y = ty + ((bottom - ty) * i / bars);
            v.Line(x0, y, x1, y, line, 3.8f);
            v.Line(x0, y, x1, y, frame, 2.4f);
        }

        Craft.Block(v, x0 - m - 5, bottom + 3, x1 + m + 5, bottom + 9, 1.4f, Vg.Lighten(frame, 0.12f), 1.3f);
        if (curtains)
        {
            var dark = Vg.Darken(curtain, 0.2f);
            var ink = Ink(curtain);
            foreach (var s in new[] { -1, 1 })
            {
                var e = v.At(new Vector2(cx + (s * width * 0.5f), top - 8));
                var sway = MathF.Sin((c.T * 0.8f) + s) * 1.2f;
                var len = height + 22;
                float X(float k) => s * k * width;
                e.Fan(new Vector2(X(0.05f), len * 0.4f), Craft.Soft(new Vector2(X(-0.36f), 0), new(X(0.24f), 0), new(X(0.27f), len * 0.4f), new(X(0.24f), len * 0.62f), new(X(0.3f) + sway, len), new(X(0.02f) + sway, len), new(X(0.1f), len * 0.62f), new(X(-0.1f), len * 0.36f)), curtain, ink, 1.5f);
                for (var i = 0; i < 4; i++)
                    e.Curve(X(-0.2f + (i * 0.12f)), 3, X(0.04f + (i * 0.06f)), len * 0.4f, X(0.12f + (i * 0.035f)), len * 0.6f, Vg.WithAlpha(i % 2 == 0 ? dark : Vg.Lighten(curtain, 0.3f), 0.85f), 1.3f);
                for (var i = 0; i < 3; i++)
                    e.Curve(X(0.13f + (i * 0.035f)), len * 0.65f, X(0.1f + (i * 0.06f)), len * 0.8f, X(0.08f + (i * 0.08f)) + sway, len - 2, Vg.WithAlpha(dark, 0.85f), 1.2f);
                Craft.Round(e, MathF.Min(X(0.09f), X(0.25f)), (len * 0.62f) - 3, MathF.Max(X(0.09f), X(0.25f)), (len * 0.62f) + 2.4f, 1.6f, Craft.Gold, Ink(Craft.Gold), 1);
            }

            // Cenefa ondulada y barra.
            var n = Math.Max(5, (int)(width / 11));
            var hw = (width * 0.75f) + 3;
            for (var i = 0; i < n; i++)
                v.Ellipse(cx - hw + ((i + 0.5f) * hw * 2 / n), top - 4, hw / n, 6.4f, Vg.Lighten(curtain, i % 2 * 0.1f), ink, 1.1f);
            Craft.Rod(v.At(new Vector2(cx, top - 9)), hw + 2, 0, Craft.Oak);
        }
        else if (!arch && width > 36)
        {
            // Tiesto en el alféizar.
            var px = cx + (width * 0.26f);
            for (var i = -2; i <= 2; i++)
                v.At(new Vector2(px, bottom - 7), (i * 0.44f) + (MathF.Sin((c.T * 1.2f) + i) * 0.04f)).Ellipse(0, -7, 2.3f, 7, i % 2 == 0 ? Vg.Col(112, 180, 104) : Vg.Col(140, 200, 116), Vg.Col(60, 116, 72), 0.9f);
            MogPainter.Blossom(v, px, bottom - 19, 2.4f, Vg.Col(248, 150, 170), Craft.Gold, Vg.Col(190, 90, 120));
            Craft.Pot(v, px, bottom + 3, 5.6f, 4, 9, Vg.Col(226, 138, 100));
        }

        Beamlight(c, cx, ty, width, bottom);
    }

    /// <summary>La claridad que entra por una ventana y cae en el suelo.</summary>
    private static void Beamlight(Ctx c, float cx, float top, float width, float bottom)
    {
        if (c.Day < 0.2f)
            return;
        var col = Vg.Mix(Vg.Col(255, 250, 214), Vg.Col(255, 190, 130), c.Dusk);
        var lean = 34f;
        c.Vg.Poly(new Vector2[] { new(cx - (width / 2) + lean, F + 12), new(cx + (width / 2) + lean, F + 12), new(cx + (width * 0.7f) + lean + 16, F + 38), new(cx - (width * 0.5f) + lean + 8, F + 38) }, Vg.WithAlpha(col, 0.2f * c.Day));
        c.Vg.Poly(new Vector2[] { new(cx - (width / 2), top), new(cx + (width / 2), top), new(cx + (width * 0.6f) + lean, F + 14), new(cx - (width / 2) + lean, F + 14) }, Vg.WithAlpha(col, 0.07f * c.Day));
    }

    /// <summary>Ventana con cortinas y jardinera (para las fachadas vistas de cerca).</summary>
    private static void WindowBox(Ctx c, float cx, float top, float w, float h, uint frame, uint curtain)
    {
        var v = c.Vg;
        var (x0, x1) = (cx - (w / 2), cx + (w / 2));
        Craft.Frame(v, x0 - 4, top - 4, x1 + 4, top + h + 4, 4, frame, Vg.Mix(Vg.Col(140, 184, 214), Vg.Col(255, 214, 130), c.Night));
        foreach (var s in new[] { -1, 1 })
        {
            v.Fan(new Vector2(cx + (s * w * 0.4f), top + 6), new Vector2[] { new(cx + (s * 1), top), new(cx + (s * w * 0.5f), top), new(cx + (s * w * 0.5f), top + h), new(cx + (s * w * 0.36f), top + h), new(cx + (s * w * 0.32f), top + (h * 0.5f)) }, Vg.WithAlpha(curtain, 0.94f), Ink(curtain), 1);
            v.Curve(cx + (s * w * 0.2f), top + 1, cx + (s * w * 0.4f), top + (h * 0.4f), cx + (s * w * 0.42f), top + h - 1, Vg.Darken(curtain, 0.2f), 1);
        }

        v.Line(cx, top, cx, top + h, frame, 2.4f);
        v.Line(x0, top + (h * 0.5f), x1, top + (h * 0.5f), frame, 2.4f);
        c.Light(cx, top + (h * 0.5f), 7, Warm);
    }

    private static void RoundWindow(Ctx c, float x, float y, float r, uint frame)
    {
        var v = c.Vg;
        v.Circle(x + 1.5f, y + 2, r + 5, Vg.Col(50, 26, 40, 60));
        v.Circle(x, y, r + 5, Vg.Darken(frame, 0.16f), Ink(frame), 1.5f);
        v.Circle(x - 0.6f, y - 0.6f, r + 3.6f, frame);
        for (var i = 0; i < 8; i++)
        {
            var (s, k) = MathF.SinCos((i + 0.5f) * MathF.PI / 4);
            v.Line(x + (k * r), y + (s * r), x + (k * (r + 5)), y + (s * (r + 5)), Ink(frame), 0.9f);
        }

        var top = Vg.Mix(Vg.Mix(Vg.Col(24, 30, 80), Vg.Col(140, 204, 248), c.Day), Vg.Col(240, 150, 130), c.Dusk * 0.6f);
        v.Circle(x, y, r, top, Ink(frame), 1.3f);
        v.Circle(x, y + (r * 0.1f), r * 0.84f, Vg.WithAlpha(Vg.Lighten(top, 0.3f), 0.5f));
        if (c.Night > 0.3f)
        {
            for (var i = 0; i < 6; i++)
                v.Circle(x + ((Rnd(i, 4) - 0.5f) * r * 1.2f), y + ((Rnd(i, 5) - 0.6f) * r), 0.8f, Vg.Col(255, 255, 230, (int)(240 * c.Night)));
        }
        else
        {
            foreach (var (px, py, pr) in new[] { (-6f, 0f, 3.6f), (0f, -2.4f, 5f), (6f, 0f, 4f) })
                v.Circle(x - 5 + px + (MathF.Sin(c.T * 0.2f) * 4), y - 3 + py, pr * r / 24, Vg.Col(255, 255, 255, (int)(230 * c.Day)));
        }

        foreach (var (a, b, d, e) in new[] { (x - r, y, x + r, y), (x, y - r, x, y + r) })
        {
            v.Line(a, b, d, e, Ink(frame), 4);
            v.Line(a, b, d, e, frame, 2.6f);
        }

        v.Arc(x, y, r - 3, r - 3, 3.5f, 4.5f, Vg.Col(255, 255, 255, 170), 1.8f);
        if (c.Day > 0.2f)
            v.Poly(new Vector2[] { new(x - r, y), new(x + r, y), new(x + r + 60, F + 24), new(x - r + 26, F + 24) }, Vg.Col(255, 246, 204, (int)(34 * c.Day)));
    }

    // ---------------- Luces ----------------

    /// <summary>Farol de hierro colgado del techo con cadena.</summary>
    private static void Lantern(Ctx c, float x, float y)
    {
        var v = c.Vg.At(new Vector2(x, 0), MathF.Sin((c.T * 1.1f) + x) * 0.02f);
        var iron = Vg.Col(92, 74, 78);
        for (var k = 4f; k < y - 16; k += 5)
            v.Ellipse(0, k, 1.3f, 2.8f, 0, Vg.Col(70, 54, 60), 1);
        v.Fan(new Vector2(0, y - 11), new Vector2[] { new(-10, y - 9), new(-5, y - 14), new(0, y - 17), new(5, y - 14), new(10, y - 9) }, iron, Craft.L, 1.3f);
        v.Rect(-7.4f, y - 9, 7.4f, y + 10, Vg.Col(255, 224, 150), Craft.L, 1.4f);
        v.Ellipse(0, y + 2, 5.4f, 7, Vg.Col(255, 244, 200));
        Craft.Flame(v, 0, y + 7, 2.6f, 10, c.T, x);
        v.Line(-2.6f, y - 9, -2.6f, y + 10, iron, 1);
        v.Line(2.6f, y - 9, 2.6f, y + 10, iron, 1);
        Craft.Round(v, -9, y + 9, 9, y + 12.6f, 1.2f, iron, Craft.L, 1.2f);
        Craft.Knob(v, 0, y + 14.6f, 1.8f);
        Shine(v, 0, y, 5, Vg.Col(255, 200, 110));
    }

    /// <summary>Lámpara de pantalla esmaltada colgada del techo.</summary>
    private static void HangingLamp(Ctx c, float x, float y)
    {
        var v = c.Vg.At(new Vector2(x, 0), MathF.Sin((c.T * 1.1f) + x) * 0.025f);
        v.Line(0, 0, 0, y - 14, Vg.Col(70, 50, 48), 1.8f);
        v.Circle(0, y + 3.4f, 5, Vg.Col(255, 240, 180), Craft.L, 1);
        var shade = Vg.Col(196, 92, 82);
        v.Fan(new Vector2(0, y - 4), new Vector2[] { new(-15, y + 2), new(-12, y - 5), new(-4, y - 12), new(4, y - 12), new(12, y - 5), new(15, y + 2) }, shade, Craft.L, 1.4f);
        v.Curve(-10.4f, y - 4, -7, y - 8.6f, -3, y - 10, Vg.Lighten(shade, 0.5f), 1.4f);
        v.Line(-14.6f, y + 1.4f, 14.6f, y + 1.4f, Vg.Lighten(shade, 0.24f), 1.6f);
        Craft.Round(v, -3, y - 16, 3, y - 11, 1, Craft.Gold, Craft.L, 1);
        v.Tri(-14, y + 3, 14, y + 3, 0, y + 3, 0);
        v.Poly(new Vector2[] { new(-13, y + 3), new(13, y + 3), new(34, y + 80), new(-34, y + 80) }, Vg.Col(255, 226, 150, 16));
        Shine(v, 0, y + 3, 6, Vg.Col(255, 200, 110));
    }

    /// <summary>Araña de brazos dorados con velas, cuentas y lágrimas de cristal.</summary>
    private static void Chandelier(Ctx c, float x, float top, float size)
    {
        var v = c.Vg.At(new Vector2(x, top), MathF.Sin((c.T * 0.7f) + x) * 0.012f, size);
        var gold = Craft.Gold;
        var line = Ink(gold);
        for (var k = 2f; k < 24; k += 5)
            v.Ellipse(0, k, 1.4f, 2.9f, 0, gold, 1.2f);
        Craft.Knob(v, 0, 26, 3.4f);
        v.Poly(new Vector2[] { new(-2.4f, 28), new(2.4f, 28), new(4.4f, 40), new(-4.4f, 40) }, gold, line, 1.1f);
        Craft.Knob(v, 0, 43, 5.4f);
        foreach (var k in new[] { -2, 2, -1, 1, 0 })
        {
            var ax = k * 17f;
            var ay = 39 - (MathF.Abs(k) * 2.4f);
            if (k != 0)
            {
                v.Curve(0, 43, ax * 0.6f, 55, ax, ay, line, 3.4f);
                v.Curve(0, 43, ax * 0.6f, 55, ax, ay, gold, 1.9f);
                v.Curve(0, 28, ax * 0.4f, 38, ax, ay + 2, Vg.Col(222, 238, 255, 190), 0.9f);
                for (var b = 1; b < 4; b++)
                {
                    var u = b / 4f;
                    v.Circle(ax * u * ((0.8f * (1 - u)) + u), (28 * (1 - u) * (1 - u)) + (38 * 2 * u * (1 - u)) + ((ay + 2) * u * u), 1.2f, Vg.Col(236, 246, 255), Vg.Col(150, 170, 210), 0.7f);
                }
            }

            Craft.Round(v, ax - 4.4f, ay - 1, ax + 4.4f, ay + 1.6f, 1, gold, line, 0.9f);
            Craft.Block(v, ax - 1.8f, ay - 9, ax + 1.8f, ay - 1, 0.8f, Craft.Linen, 0.9f, false);
            Craft.Flame(v, ax, ay - 9, 1.9f, 6.6f, c.T, ax + x);
            Shine(v, ax, ay - 12, 3, Vg.Col(255, 220, 130));
            var glint = 0.5f + (0.5f * MathF.Sin((c.T * 2) + ax));
            v.Poly(new Vector2[] { new(ax, ay + 2), new(ax + 2.4f, ay + 7), new(ax, ay + 13), new(ax - 2.4f, ay + 7) }, Vg.Mix(Vg.Col(190, 220, 250), Craft.White, glint), Vg.Col(140, 160, 210), 0.9f);
        }

        v.Poly(new Vector2[] { new(0, 48), new(3.6f, 55), new(0, 63), new(-3.6f, 55) }, Vg.Col(214, 234, 255), Vg.Col(140, 160, 210), 1);
        v.Line(-1.2f, 53, 0, 50, Craft.White, 1);
    }

    private static void LampStand(Ctx c, float x, float y, uint col)
    {
        var v = Stand(c, x, y);
        v.Ellipse(1, 0, 15, 3, Vg.Col(40, 20, 30, 80));
        Craft.Block(v, -11, -4, 11, 0, 1.6f, col, 1.3f);
        v.Rect(-1.8f, -72, 1.8f, -4, col, Ink(col), 1.1f);
        Craft.Knob(v, 0, -38, 3.2f);
        Craft.Knob(v, 0, -68, 3);
        v.Circle(0, -82, 16, Vg.Col(255, 230, 160, 50));
        v.Circle(0, -82, 10.6f, Vg.Col(255, 240, 190), Ink(col), 1.4f);
        v.Circle(-3, -85, 3.6f, Craft.White);
        v.Arc(0, -82, 10.6f, 10.6f, 0.5f, 2.6f, col, 2.6f);
        c.Light(x, y - 82, 7, Vg.Col(255, 225, 140));
    }

    /// <summary>Lámpara de papel de pie, con celosía.</summary>
    private static void PaperLamp(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(112, 74, 58);
        v.Ellipse(1, 0.6f, 20, 3, Vg.Col(40, 20, 30, 70));
        v.Rect(-14, -57, 14, -6, Vg.Col(255, 244, 214), Craft.L, 1.4f);
        v.Ellipse(0, -30, 10, 19, Vg.Col(255, 250, 232));
        foreach (var k in new[] { -14f, -4.6f, 4.6f, 14 })
            v.Line(k, -58, k, -6, wood, MathF.Abs(k) > 10 ? 2.8f : 1.2f);
        foreach (var yy in new[] { -44f, -31f, -18f })
            v.Line(-14, yy, 14, yy, wood, 1.2f);
        v.Curve(-8, -10, -6, -26, 5, -36, Vg.Col(160, 120, 110, 150), 1.3f);
        MogPainter.Blossom(v, 5, -37, 2.4f, Vg.Col(250, 170, 190), Craft.Gold, Vg.Col(200, 110, 140));
        Craft.Block(v, -17, -62, 17, -56, 1.2f, wood, 1.3f);
        Craft.Block(v, -17, -7, 17, 0, 1.2f, wood, 1.3f);
        c.Light(x, y - 31, 9, Vg.Col(255, 215, 130));
    }

    /// <summary>Farolillo redondo de papel con varillas y borla.</summary>
    private static void PaperLantern(Ctx c, float x, float y, float s = 1, uint col = 0)
    {
        col = col == 0 ? Vg.Col(240, 92, 78) : col;
        var v = c.Vg.At(new Vector2(x, y - (30 * s)), MathF.Sin((c.T * 1.2f) + x) * 0.05f, s);
        var line = Ink(col);
        v.Line(0, 0, 0, 16, Vg.Col(100, 66, 60), 1.2f);
        v.Ellipse(0, 30, 13, 14.4f, Vg.Darken(col, 0.16f), line, 1.4f);
        v.Ellipse(-0.8f, 29.4f, 10.6f, 12.8f, col);
        v.Ellipse(0, 31, 5.6f, 8, Vg.Lighten(col, 0.4f));
        for (var i = -2; i <= 2; i++)
        {
            var w = 13 * MathF.Sqrt(1 - MathF.Pow(i * 5.2f / 14.6f, 2));
            v.Curve(-w, 30 + (i * 5.2f), 0, 32 + (i * 5.4f), w, 30 + (i * 5.2f), Vg.WithAlpha(line, 0.6f), 0.9f);
        }

        v.Heart(0, 29.6f, 3.6f, Vg.WithAlpha(Craft.Linen, 0.95f));
        v.Curve(-9, 24, -8, 20, -4, 18.6f, Vg.Col(255, 255, 255, 170), 1.4f);
        Craft.Round(v, -5.4f, 14.4f, 5.4f, 17.6f, 1, Vg.Col(92, 62, 58), Craft.L, 1);
        Craft.Round(v, -5.4f, 42.4f, 5.4f, 45.6f, 1, Vg.Col(92, 62, 58), Craft.L, 1);
        v.Line(0, 45.6f, 0, 49, Craft.Gold, 1.2f);
        v.Tri(-2, 55, 2, 55, 0, 48, Craft.Gold, Ink(Craft.Gold), 0.8f);
        Shine(v, 0, 30, 5, Vg.Lighten(col, 0.3f));
    }

    private static void Brazier(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var gold = Craft.Gold;
        v.Ellipse(1, 0.6f, 20, 4, Vg.Col(40, 10, 20, 90));
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(0, -40, s * 5, -14, s * 15, 0, Craft.L, 5);
            v.Curve(0, -40, s * 5, -14, s * 15, 0, gold, 3);
        }

        v.Line(0, -40, 0, 0, Craft.L, 5);
        v.Line(0, -40, 0, 0, Vg.Darken(gold, 0.12f), 3);
        Craft.Knob(v, 0, -20, 4);
        Craft.Flame(v, 0, -52, 12, 30, c.T, x);
        Craft.Flame(v, -7, -52, 6, 16, c.T, x + 2);
        Craft.Flame(v, 7, -52, 6, 17, c.T, x + 5);
        v.Fan(new Vector2(0, -50), new Vector2[] { new(-20, -57), new(20, -57), new(15, -46), new(7, -40), new(-7, -40), new(-15, -46) }, gold, Craft.L, 1.5f);
        v.Fan(new Vector2(10, -50), new Vector2[] { new(7, -56), new(19, -56), new(14.4f, -46.4f), new(7, -41) }, Vg.Darken(gold, 0.18f));
        Craft.Round(v, -21, -59, 21, -55, 1.6f, Vg.Lighten(gold, 0.2f), Craft.L, 1.2f);
        ItemPainter.Gem(v, 0, -48.6f, 3.4f, Vg.Col(230, 80, 100));
        for (var i = 0; i < 4; i++)
        {
            var k = ((c.T * 0.5f) + (i * 0.25f)) % 1;
            v.Circle(MathF.Sin((c.T * 1.7f) + (i * 2)) * 7, -78 - (k * 34), 1.2f * (1 - k) + 0.2f, Vg.Col(255, 210, 120, (int)(255 * (1 - k))));
        }

        c.Light(x, y - 66, 10, Vg.Col(255, 160, 70));
    }

    // ---------------- Trastos ----------------

    private static void Fireplace(Ctx c, float x, float floor, uint stone, uint dark)
    {
        var v = Stand(c, x, floor);
        var line = Ink(dark);

        // Campana que sube al techo y cuerpo de piedras.
        v.Poly(new Vector2[] { new(-40, -96), new(40, -96), new(30, -floor), new(-30, -floor) }, stone, line, 1.6f);
        v.Rect(-54, -92, 54, 0, dark, line, 1.8f);
        for (var row = 0; row < 7; row++)
        {
            for (var k = 0; k < 6; k++)
            {
                var x0 = -53 + (k * 18.4f) - (row % 2 * 9);
                var (a, b) = (MathF.Max(-52.6f, x0), MathF.Min(52.6f, x0 + 17.4f));
                if (b - a < 4)
                    continue;
                Craft.Block(v, a, -90 + (row * 12.8f), b, -78.6f + (row * 12.8f), 2.6f, Vg.Mix(stone, Rnd((row * 7) + k, 301) > 0.5f ? Vg.Col(190, 170, 156) : Vg.Col(130, 126, 140), 0.28f * Rnd((row * 7) + k, 302)), 1, Fine(c));
            }
        }

        for (var row = 0; row < 7; row++)
        {
            var yy = -108 - (row * 20f);
            for (var k = 0; k < 3; k++)
                Craft.Block(v, -30 + (k * 20) + (row % 2 * 4), yy, -13 + (k * 20) + (row % 2 * 4), yy + 11, 2.4f, Vg.Lighten(stone, Rnd(row + k, 303) * 0.14f), 0.9f, false);
        }

        // Hueco en arco con el fuego.
        v.Ellipse(0, -34, 32, 25, Vg.Lighten(stone, 0.16f), line, 1.6f);
        v.Rect(-32, -34, 32, 0, Vg.Lighten(stone, 0.16f));
        v.Ellipse(0, -33, 26, 20, Vg.Col(54, 36, 40), line, 1.4f);
        v.Rect(-26, -33, 26, 0, Vg.Col(54, 36, 40));
        v.Line(-26, -33, -26, 0, line, 1.4f);
        v.Line(26, -33, 26, 0, line, 1.4f);
        v.Ellipse(0, -8, 24, 14, Vg.Col(255, 140, 70, 70));
        foreach (var (a, b) in new[] { (-17f, 14f), (17f, -14f), (-15f, 16f) })
        {
            v.Line(a, -3, b, -8, Craft.L, 7.4f);
            v.Line(a, -3, b, -8, Vg.Col(146, 94, 66), 5.2f);
        }

        Craft.Flame(v, 0, -5, 12, 29, c.T);
        Craft.Flame(v, -10, -4, 6.4f, 17, c.T, 2);
        Craft.Flame(v, 10, -4, 6.4f, 18, c.T, 4);
        for (var i = 0; i < 6; i++)
            v.Circle(-15 + (i * 6), -2.4f, 1.6f, Vg.Col(255, 150, 80, (int)(180 + (70 * MathF.Sin((c.T * 4) + i)))));
        for (var i = -2; i <= 2; i++)
            v.Line(i * 9, -9, i * 9, 1, Vg.Col(76, 66, 76), 1.7f);
        v.Line(-20, -8, 20, -8, Vg.Col(76, 66, 76), 2);

        // Repisa con reloj, velas y calcetines de moogle.
        Craft.Wood(v, -62, -100, 62, -91, Vg.Col(164, 108, 70), 1.6f, false, 1.6f);
        v.Circle(0, -112, 10.4f, Craft.Gold, Craft.L, 1.4f);
        v.Circle(0, -112, 7.8f, Craft.Linen, Craft.L, 1);
        v.Line(0, -112, 0, -117.4f, Craft.L, 1.3f);
        v.Line(0, -112, 3.6f, -110.4f, Craft.L, 1.3f);
        Craft.Round(v, -9, -102.6f, 9, -100, 0.8f, Craft.Gold, Craft.L, 1);
        foreach (var (px, h) in new[] { (-42f, 13f), (-33f, 9f), (40f, 12f) })
        {
            var at = v.P(Craft.Candle(v, px, -100, 3, h, c.T, px));
            AddLight(at, 3 * v.Scale, Vg.Col(255, 200, 110));
        }

        foreach (var (px, col) in new[] { (-46f, Vg.Col(222, 84, 84)), (46f, Vg.Col(98, 160, 112)) })
        {
            v.Fan(new Vector2(px, -80), new Vector2[] { new(px - 4, -90), new(px + 4, -90), new(px + 4, -78), new(px + 10, -74), new(px + 8, -70), new(px - 2, -70), new(px - 4, -75) }, col, Craft.L, 1.2f);
            Craft.Round(v, px - 5, -92, px + 5, -87.6f, 1.4f, Craft.Linen, Craft.L, 1.1f);
        }

        c.Light(x, floor - 16, 11, Vg.Col(255, 150, 60));
    }

    private static void Firewood(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        v.Ellipse(-2, 0.6f, 34, 3.6f, Vg.Col(40, 20, 20, 90));
        for (var row = 0; row < 3; row++)
        {
            for (var i = 0; i < 4 - row; i++)
            {
                var lx = -24 + (i * 14.6f) + (row * 7.3f);
                var ly = -7.4f - (row * 12.4f);
                var bark = Vg.Col(136, 92, 64);
                v.Circle(lx, ly, 7.4f, bark, Craft.L, 1.3f);
                v.Circle(lx, ly, 5.8f, Vg.Col(228, 184, 128));
                v.Circle(lx + 0.3f, ly + 0.2f, 3.8f, 0, Vg.Col(188, 136, 88), 0.9f);
                v.Circle(lx + 0.4f, ly + 0.3f, 1.7f, 0, Vg.Col(188, 136, 88), 0.9f);
                v.Line(lx + 0.4f, ly, lx + (MathF.Cos(i + row) * 5), ly + (MathF.Sin(i + row) * 5), Vg.Col(170, 118, 76), 0.8f);
            }
        }
    }

    private static void Tool(Ctx c, float x, float y, int kind)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(214, 150, 94);
        var steel = Vg.Col(194, 198, 214);
        Craft.Knob(v, 0, -8, 1.6f, steel);
        switch (kind)
        {
            case 0:
                // Martillo.
                Craft.Wood(v, -2.2f, 0, 2.2f, 42, wood, 1.6f, true, 1.2f);
                v.Fan(Vector2.Zero, new Vector2[] { new(-12, -4), new(-5, -4.4f), new(6, -5), new(12, -5), new(12, 5), new(6, 5), new(-5, 3), new(-13, 3) }, steel, Craft.L, 1.4f);
                v.Line(-10, -2.6f, 9, -3.2f, Craft.White, 1.2f);
                break;
            case 1:
                // Formón.
                Craft.Block(v, -3, 16, 3, 40, 2.4f, Vg.Col(222, 96, 84), 1.3f);
                Craft.Round(v, -3.4f, 13, 3.4f, 17, 1, Craft.Gold, Craft.L, 1.1f);
                v.Poly(new Vector2[] { new(-2.6f, 13), new(-3, -4), new(3, -8), new(2.6f, 13) }, steel, Craft.L, 1.2f);
                v.Line(-1, 11, -1, -3, Craft.White, 1);
                break;
            case 2:
                // Sierra.
                v.Fan(new Vector2(2, 22), new Vector2[] { new(-5, 12), new(5, 12), new(2, 46), new(-2, 46) }, steel, Craft.L, 1.2f);
                for (var i = 0; i < 8; i++)
                    v.Tri(4.6f - (i * 0.36f), 14 + (i * 4), 4.4f - (i * 0.36f), 18 + (i * 4), 7.4f - (i * 0.36f), 16 + (i * 4), steel);
                Craft.Round(v, -8, -4, 7, 13, 5, wood, Craft.L, 1.3f);
                Craft.Round(v, -4, 0, 3, 8, 2.4f, Vg.Col(176, 128, 86), Craft.L, 1.1f);
                break;
            default:
                // Llave inglesa.
                v.Rect(-2.4f, 2, 2.4f, 36, steel, Craft.L, 1.2f);
                v.Circle(0, 38, 5, steel, Craft.L, 1.2f);
                v.Circle(0, 38, 2.2f, Vg.Col(176, 128, 86), Craft.L, 1);
                v.Fan(new Vector2(0, 1), new Vector2[] { new(-7, -6), new(-3, -4), new(-3, 0), new(3, 0), new(3, -4), new(7, -6), new(8, 1), new(4, 6), new(-4, 6), new(-8, 1) }, steel, Craft.L, 1.2f);
                v.Line(-1, 6, -1, 30, Craft.White, 1);
                break;
        }
    }

    /// <summary>Columna estriada con capitel de volutas.</summary>
    private static void Column(Ctx c, float x, uint col, uint shade)
    {
        var v = c.Vg;
        var line = Ink(shade);
        v.Rect(x - 11, 16, x + 11, F - 8, col, line, 1.5f);
        v.Rect(x + 3.6f, 16, x + 10.2f, F - 8, Vg.WithAlpha(shade, 0.65f));
        foreach (var k in new[] { -7f, -3.6f, 0, 3.6f, 7 })
        {
            v.Line(x + k, 28, x + k, F - 16, Vg.WithAlpha(Vg.Darken(shade, 0.12f), 0.85f), 1.2f);
            v.Line(x + k - 1.1f, 28, x + k - 1.1f, F - 16, Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.9f), 0.9f);
        }

        Craft.Block(v, x - 14, 18, x + 14, 23, 1.6f, col, 1.3f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Circle(x + (s * 14), 13, 5.4f, col, line, 1.4f);
            v.Arc(x + (s * 14), 13, 2.8f, 2.8f, 0, 4.6f, Vg.Darken(shade, 0.1f), 1.4f);
        }

        Craft.Round(v, x - 13, 8, x + 13, 16, 1, col, line, 1.2f);
        MogPainter.Blossom(v, x, 12.6f, 2.2f, Vg.Lighten(col, 0.4f), Craft.Gold, Vg.WithAlpha(line, 0.8f));
        Craft.Block(v, x - 20, -3, x + 20, 8, 1.4f, Vg.Lighten(col, 0.1f), 1.4f);
        Craft.Block(v, x - 14, F - 17, x + 14, F - 9, 2.6f, col, 1.4f);
        Craft.Block(v, x - 18, F - 10, x + 18, F + 1, 1.4f, col, 1.4f);
    }

    private static void SideCurtain(Ctx c, float x, float w, uint col, int dir)
    {
        var v = c.Vg.At(new Vector2(x, 0));
        var sway = MathF.Sin(c.T * 0.8f) * 2;
        var dark = Vg.Darken(col, 0.24f);
        var line = Ink(col);
        float X(float k) => dir * w * k;
        v.Fan(new Vector2(X(0.16f), F * 0.5f), Craft.Soft(new Vector2(X(-0.3f), -10), new(X(1.1f), -10), new(X(0.95f), F * 0.24f), new(X(0.5f) + sway, F * 0.58f), new(X(0.46f), F * 0.66f), new(X(0.74f) + sway, F * 0.9f), new(X(0.78f) + sway, F + 6), new(X(-0.3f), F + 6)), col, line, 1.7f);
        for (var i = 0; i < 6; i++)
        {
            var k = 0.08f + (i * 0.16f);
            v.Curve(X(k), 0, X(k * 0.9f), F * 0.34f, X(k * 0.5f), F * 0.6f, i % 2 == 0 ? dark : Vg.Lighten(col, 0.22f), i % 2 == 0 ? 2.4f : 1.4f);
            v.Curve(X(k * 0.5f), F * 0.64f, X(k * 0.62f), F * 0.8f, X(k * 0.74f), F + 2, i % 2 == 0 ? dark : Vg.Lighten(col, 0.22f), i % 2 == 0 ? 2 : 1.3f);
        }

        var tie = MathF.Min(X(-0.06f), X(0.54f));
        Craft.Round(v, tie, (F * 0.62f) - 4, tie + (w * 0.6f), (F * 0.62f) + 4, 3, Craft.Gold, Craft.L, 1.3f);
        v.Line(X(0.5f), F * 0.62f, X(0.54f), (F * 0.62f) + 14, Craft.Gold, 2);
        v.Tri(X(0.54f) - 4, (F * 0.62f) + 25, X(0.54f) + 4, (F * 0.62f) + 25, X(0.54f), (F * 0.62f) + 13, Craft.Gold, Craft.L, 1);
        for (var i = 0; i < 9; i++)
            v.Circle(X(-0.2f + (i * 0.115f)), F + 4.4f, 2.2f, Craft.Gold);
    }

    private static void Trunk(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(176, 104, 70);
        v.Ellipse(1, 0.6f, 34, 4, Vg.Col(40, 20, 20, 90));
        Craft.Wood(v, -28, -23, 28, 0, wood, 1.6f, false, 1.6f);
        v.Fan(new Vector2(0, -28), new Vector2[] { new(-29, -22), new(-29, -30), new(-24, -38), new(24, -38), new(29, -30), new(29, -22) }, Vg.Lighten(wood, 0.1f), Craft.L, 1.6f);
        v.Curve(-24, -33, 0, -36, 24, -33, Vg.Lighten(wood, 0.4f), 1.5f);
        v.Line(-28, -27, 28, -27, Vg.Darken(wood, 0.2f), 1);
        foreach (var bx in new[] { -19f, 19f })
        {
            Craft.Round(v, bx - 3.4f, -38, bx + 3.4f, 0, 1, Craft.Gold, Craft.L, 1.2f);
            foreach (var yy in new[] { -33f, -18f, -5f })
                v.Circle(bx, yy, 1.1f, Vg.Darken(Craft.Gold, 0.34f));
        }

        v.Line(-28, -22.4f, 28, -22.4f, Craft.L, 1.6f);
        Craft.Round(v, -6, -28, 6, -14, 2, Craft.Gold, Craft.L, 1.3f);
        v.Circle(0, -21.6f, 1.7f, Craft.L);
        v.Line(0, -21, 0, -17, Craft.L, 1.5f);
        v.Fan(new Vector2(-10, -40), new Vector2[] { new(-16, -37), new(-14, -42), new(-4, -43), new(2, -40), new(1, -30), new(-6, -32), new(-14, -30) }, Vg.Col(146, 176, 220), Ink(Vg.Col(146, 176, 220)), 1.2f);
        v.Line(-12, -38, -10, -32, Craft.Linen, 1.3f);
        v.Line(-6, -40, -5, -33, Craft.Linen, 1.3f);
    }

    private static void Cobweb(Ctx c, float x, float y, int dir)
    {
        var col = Vg.Col(252, 250, 255, 120);
        var v = c.Vg;
        for (var i = 0; i < 5; i++)
        {
            var (s, k) = MathF.SinCos(0.08f + (i * 0.35f));
            v.Line(x, y, x + (dir * k * 62), y + (s * 62), col, 0.9f);
        }

        for (var r = 1; r <= 5; r++)
        {
            for (var i = 0; i < 4; i++)
            {
                var (s0, k0) = MathF.SinCos(0.08f + (i * 0.35f));
                var (s1, k1) = MathF.SinCos(0.08f + ((i + 1) * 0.35f));
                var d = r * 11.4f;
                v.Curve(x + (dir * k0 * d), y + (s0 * d), x + (dir * (k0 + k1) * d * 0.44f), y + ((s0 + s1) * d * 0.44f), x + (dir * k1 * d), y + (s1 * d), col, 0.9f);
            }
        }

        // Arañita simpática que sube y baja.
        var drop = 60 + (MathF.Sin((c.T * 0.6f) + dir) * 14);
        var e = v.At(new Vector2(x + (dir * 44), y + drop));
        e.Line(0, -drop + 30, 0, -4, col, 0.8f);
        for (var i = 0; i < 3; i++)
        {
            foreach (var s in new[] { -1, 1 })
                e.Curve(s * 2.4f, 0, s * (6 + i), -4 + (i * 2.4f), s * (7 + i), 1 + (i * 2), Craft.L, 0.9f);
        }

        Orb(e, 0, 0, 4.2f, 3.8f, Vg.Col(140, 116, 160), 1);
        e.Circle(-1.4f, 0.4f, 1.1f, Craft.White);
        e.Circle(1.4f, 0.4f, 1.1f, Craft.White);
        e.Circle(-1.2f, 0.7f, 0.5f, Craft.L);
        e.Circle(1.6f, 0.7f, 0.5f, Craft.L);
    }

    /// <summary>Motitas de polvo que flotan en la luz.</summary>
    private static void Motes(Ctx c, uint col)
    {
        for (var i = 0; i < 20; i++)
        {
            var k = ((c.T * 0.04f) + (i * 0.173f)) % 1f;
            c.Vg.Circle((i * 97 % c.W) + (MathF.Sin((c.T * 0.6f) + i) * 12), 230 - (k * 200), 0.8f + (Rnd(i) * 0.9f), Vg.WithAlpha(col, 0.6f * MathF.Sin(k * MathF.PI)));
        }
    }

    private static void Plate(Ctx c, float x, float y, uint col)
    {
        var v = Stand(c, x, y);
        v.Circle(1.4f, 2, 16.4f, Vg.Col(50, 26, 40, 50));
        v.Circle(0, 0, 16.4f, Craft.Linen, Craft.L, 1.4f);
        v.Circle(0, 0, 14, 0, col, 1.9f);
        v.Circle(0, 0, 10.4f, Vg.Lighten(col, 0.82f), Vg.WithAlpha(Craft.L, 0.35f), 1);
        for (var i = 0; i < 10; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 10);
            v.Circle(k * 12.2f, s * 12.2f, 1.1f, i % 2 == 0 ? col : Craft.Gold);
        }

        v.Heart(0, -0.4f, 5.4f, col);
        v.Heart(-1.4f, -1.8f, 1.7f, Vg.Lighten(col, 0.6f));
        v.Arc(0, 0, 15, 15, 3.6f, 4.4f, Craft.White, 1.5f);
    }

    private static void Mug(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(212, 152, 98);
        v.Arc(6, -7, 4.6f, 4.6f, -1.6f, 1.6f, Craft.L, 3.4f);
        v.Arc(6, -7, 4.6f, 4.6f, -1.6f, 1.6f, wood, 1.8f);
        Craft.Wood(v, -6, -14, 6, 0, wood, 1.2f, true, 1.2f);
        v.Line(-6, -10.6f, 6, -10.6f, Vg.Col(120, 118, 134), 1.5f);
        v.Line(-6, -3, 6, -3, Vg.Col(120, 118, 134), 1.5f);
        foreach (var (px, r) in new[] { (-4f, 2.6f), (0f, 3.2f), (4f, 2.6f) })
            v.Circle(px, -14.4f, r, Vg.Col(255, 252, 240), Vg.WithAlpha(Craft.L, 0.5f), 0.8f);
        v.Rect(-5, -14, 5, -12.4f, Vg.Col(255, 252, 240));
        v.Ellipse(-5, -11, 1.4f, 2.6f, Vg.Col(255, 252, 240));
    }

    private static void Shelf(Ctx c, float x, float y, float w)
    {
        var v = Stand(c, x, y);
        v.Rect((-w / 2) + 3, 6, (w / 2) + 2, 9, Vg.Col(50, 26, 40, 50));
        foreach (var sx in new[] { -w * 0.36f, w * 0.36f })
        {
            v.Fan(new Vector2(sx, 8), new Vector2[] { new(sx - 2.4f, 5), new(sx + 2.4f, 5), new(sx + 2, 12), new(sx, 17), new(sx - 2, 12) }, Craft.Walnut, Craft.L, 1.2f);
        }

        Craft.Wood(v, -w / 2, 0, w / 2, 6, Craft.Oak, 1.2f, false, 1.4f);
    }

    private static void Jar(Ctx c, float x, float y, uint col)
    {
        var v = Stand(c, x, y);
        Craft.Round(v, -8, -18, 8, 0, 3, Vg.Lighten(col, 0.55f), Craft.L, 1.3f);
        Craft.Round(v, -6.8f, -13.4f, 6.8f, -1.2f, 2.2f, col);
        for (var i = 0; i < 5; i++)
            v.Circle(-4.4f + (i * 2.3f), -4 - (i % 2 * 5), 1.3f, Vg.Lighten(col, 0.36f));
        Craft.Round(v, -5, -10.4f, 5, -4.4f, 1, Craft.Linen, Vg.WithAlpha(Craft.L, 0.55f), 0.8f);
        v.Heart(0, -7.6f, 1.9f, col);
        Craft.Round(v, -7, -22, 7, -17.4f, 1.4f, Vg.Col(232, 206, 158), Craft.L, 1.2f);
        v.Line(-6.4f, -15.6f, -6.4f, -4, Vg.Col(255, 255, 255, 190), 1.2f);
    }

    private static void Gear(Ctx c, float x, float y, float r, float rot)
    {
        var col = Vg.Col(222, 184, 108);
        var v = c.Vg.At(new Vector2(x, y), rot);
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < 9; i++)
            {
                var e = v.At(Vector2.Zero, i * MathF.Tau / 9);
                var g = pass == 0 ? 1.2f : 0;
                e.Rect((-r * 0.17f) - g, (-r * 1.24f) - g, (r * 0.17f) + g, 0, pass == 0 ? Craft.L : col);
            }

            v.Circle(0, 0, r + (pass == 0 ? 1.2f : 0), pass == 0 ? Craft.L : col);
        }

        v.Circle(-r * 0.06f, -r * 0.06f, r * 0.78f, Vg.Lighten(col, 0.22f));
        for (var i = 0; i < 5; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 5);
            v.Circle(k * r * 0.52f, s * r * 0.52f, r * 0.15f, Vg.Darken(col, 0.4f));
        }

        Craft.Knob(v, 0, 0, r * 0.27f, Vg.Col(180, 184, 200));
    }

    private static void Blocks(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 1, 32, 4, Vg.Col(60, 40, 50, 60));
        for (var i = 0; i < 3; i++)
        {
            var bx = -13 + (i < 2 ? i * 25 : 12);
            var by = i < 2 ? 0 : -23.6f;
            var col = i switch { 0 => Vg.Col(250, 156, 156), 1 => Vg.Col(156, 200, 246), _ => Vg.Col(254, 220, 128) };
            Craft.Block(v, bx - 11.6f, by - 23, bx + 11.6f, by, 2.6f, col, 1.4f);
            Craft.Round(v, bx - 8, by - 19.6f, bx + 8, by - 4, 2, Vg.Lighten(col, 0.5f), Vg.WithAlpha(Craft.L, 0.35f), 0.9f);
            if (i == 0)
                v.Star(bx, by - 11.6f, 6, col);
            else if (i == 1)
                v.Heart(bx, by - 11.6f, 5.4f, col);
            else
                ItemPainter.MogFace(v.At(new Vector2(bx, by - 11)), 0.6f, Vg.Col(236, 84, 90), true);
        }
    }

    private static void Ball(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        v.Ellipse(1, 0.4f, 16, 3.4f, Vg.Col(60, 40, 50, 80));
        Span<uint> cols = [Vg.Col(250, 130, 150), Craft.Linen, Vg.Col(130, 190, 246), Craft.Linen, Vg.Col(252, 214, 110), Craft.Linen];
        for (var i = 0; i < 6; i++)
        {
            var (a, b) = ((i * MathF.PI / 3) + 0.4f, ((i + 1) * MathF.PI / 3) + 0.4f);
            Span<Vector2> p = stackalloc Vector2[7];
            p[0] = new Vector2(-1, -16);
            for (var k = 0; k < 6; k++)
            {
                var (s, o) = MathF.SinCos(a + ((b - a) * k / 5));
                p[k + 1] = new Vector2(o * 14.6f, -14.6f + (s * 14.6f));
            }

            v.Fan(new Vector2(0, -15), p, cols[i]);
        }

        v.Arc(0, -14.6f, 12.8f, 12.8f, 0.1f, 1.7f, Vg.Col(80, 40, 80, 50), 3.6f);
        v.Circle(0, -14.6f, 14.6f, 0, Craft.L, 1.4f);
        Craft.Knob(v, -1, -16, 2.4f, Craft.Linen);
        v.Ellipse(-6, -22, 3.4f, 2.2f, Vg.Col(255, 255, 255, 220));
    }

    private static void Ladder(Ctx c, float x, float y)
    {
        var v = c.Vg.At(new Vector2(x, y), 0.075f);
        v.Ellipse(0, 1, 20, 3, Vg.Col(40, 20, 20, 80));
        for (var i = 0; i < 9; i++)
            Craft.Wood(v, -13, -16 - (i * 22), 13, -11.6f - (i * 22), Vg.Lighten(Craft.Oak, 0.1f), 1, false, 1.2f);
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * 14) - 2.6f, -210, (s * 14) + 2.6f, 0, Craft.Oak, 1, true, 1.4f);
    }

    private static void Bonsai(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(130, 82, 60);
        v.Ellipse(1, 0.6f, 30, 3.4f, Vg.Col(40, 20, 20, 70));
        Craft.Leg(v, -20, -18, 0, 6, wood, -2);
        Craft.Leg(v, 20, -18, 0, 6, wood, 2);
        Craft.Wood(v, -28, -24, 28, -17, wood, 1.4f, false, 1.4f);
        for (var pass = 0; pass < 2; pass++)
        {
            var o = pass == 0 ? 2.4f : 0;
            var col = pass == 0 ? Craft.L : Vg.Col(150, 102, 76);
            v.Curve(0, -36, -15, -50, 0, -62, col, 6.4f + o);
            v.Curve(0, -62, 8, -68, 10, -76, col, 4.4f + o);
            v.Curve(-7, -51, -16, -54, -20, -61, col, 3.2f + o);
        }

        foreach (var (px, py, r) in new[] { (-21f, -64f, 11f), (18f, -66f, 11f), (8f, -82f, 14f) })
            Foliage(v, px, py, r, Vg.Col(108, 168, 98), (int)px, c.T);
        var glaze = Vg.Col(96, 138, 190);
        v.Poly(new Vector2[] { new(-17, -36), new(17, -36), new(14, -25), new(-14, -25) }, glaze, Craft.L, 1.4f);
        Craft.Round(v, -19, -39, 19, -34, 1.6f, Vg.Lighten(glaze, 0.18f), Craft.L, 1.3f);
        v.Ellipse(0, -38.6f, 15, 2.2f, Vg.Col(130, 172, 104));
        v.Line(-12, -31, 12, -31, Vg.Lighten(glaze, 0.6f), 1.1f);
        v.Line(-13.4f, -33, -11.4f, -27, Vg.Col(255, 255, 255, 140), 1.3f);
    }

    private static void HangingPlant(Ctx c, float x, float y, int seed)
    {
        var v = c.Vg.At(new Vector2(x, 0), MathF.Sin((c.T * 0.9f) + seed) * 0.03f);
        foreach (var s in new[] { -1, 1 })
            v.Line(0, 0, s * 12, y, Vg.Col(206, 176, 132), 1.4f);
        for (var i = -3; i <= 3; i++)
        {
            var len = 16 + ((i + 3) * 7 % 14);
            var tip = new Vector2(i * 7.4f, y + len + 6);
            v.Curve(i * 3.4f, y, i * 8.4f, y + 2, tip.X, tip.Y, Vg.Col(82, 148, 84), 1.8f);
            for (var k = 1; k <= 4; k++)
            {
                var u = k / 4f;
                var p = Vector2.Lerp(Vector2.Lerp(new Vector2(i * 3.4f, y), new Vector2(i * 8.4f, y + 2), u), Vector2.Lerp(new Vector2(i * 8.4f, y + 2), tip, u), u);
                v.At(p, (k % 2 == 0 ? 0.6f : -0.6f) + 1.57f).Ellipse(2, 0, 4, 2.5f, k % 2 == 0 ? Vg.Col(130, 198, 114) : Vg.Col(104, 176, 98), Vg.Col(60, 118, 72), 0.8f);
            }
        }

        for (var i = -2; i <= 2; i++)
            v.At(new Vector2(i * 4, y - 1), i * 0.34f).Ellipse(0, -7, 3.2f, 7.4f, i % 2 == 0 ? Vg.Col(124, 192, 110) : Vg.Col(98, 170, 94), Vg.Col(60, 118, 72), 1);
        if (seed % 2 == 0)
        {
            MogPainter.Blossom(v, -6, y - 8, 2.6f, Vg.Col(250, 150, 176), Craft.Gold, Vg.Col(200, 90, 130));
            MogPainter.Blossom(v, 7, y - 6, 2.4f, Vg.Col(255, 240, 246), Craft.Gold, Vg.Col(200, 130, 160));
        }

        Craft.Pot(v, 0, y + 13, 12, 8, 13, seed % 2 == 0 ? Vg.Col(228, 140, 104) : Vg.Col(120, 178, 196), Craft.Linen);
    }

    /// <summary>Planetario de latón con los planetas dando vueltas.</summary>
    private static void Orrery(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var brass = Vg.Col(232, 190, 104);
        v.Ellipse(0, 9, 26, 4, Vg.Col(10, 10, 30, 90));
        Craft.Block(v, -19, 2, 19, 9, 2, Vg.Darken(brass, 0.1f), 1.4f);
        Craft.Block(v, -12, -5, 12, 2, 2, brass, 1.3f);
        v.Rect(-2, -68, 2, -5, brass, Craft.L, 1.2f);
        Craft.Knob(v, 0, -32, 4.4f);
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 1; i <= 3; i++)
            {
                var r = 15f * i;
                var (a0, a1) = pass == 0 ? (MathF.PI, MathF.Tau) : (0, MathF.PI);
                v.Arc(0, -74, r, r * 0.34f, a0, a1, Craft.L, 2.8f);
                v.Arc(0, -74, r, r * 0.34f, a0, a1, brass, 1.5f);
                var a = ((c.T * (1.1f / i)) + (i * 2)) % MathF.Tau;
                var back = a > MathF.PI;
                if (back != (pass == 0))
                    continue;
                var (px, py) = (MathF.Cos(a) * r, -74 + (MathF.Sin(a) * r * 0.34f));
                var pr = 3.4f + (i * 1.1f);
                Orb(v, px, py, pr, pr, i == 1 ? Vg.Col(246, 150, 100) : i == 2 ? Vg.Col(120, 190, 246) : Vg.Col(206, 172, 244), 1.1f, Craft.L);
                if (i == 3)
                    v.Ellipse(px, py, pr * 1.6f, pr * 0.44f, 0, Vg.Col(255, 232, 180), 1.2f);
            }

            if (pass == 0)
            {
                v.Circle(0, -74, 13, Vg.Col(255, 226, 140, 60));
                v.Circle(0, -74, 8.4f, Vg.Col(255, 214, 110), Craft.L, 1.3f);
                v.Circle(-1.6f, -75.6f, 5, Vg.Col(255, 242, 184));
            }
        }

        c.Light(x, y - 74, 6, Vg.Col(255, 220, 130));
    }

    private static void Bust(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var stone = Vg.Col(250, 246, 240);
        var line = Vg.Col(150, 134, 148);
        v.Ellipse(1, 1, 27, 4, Vg.Col(60, 40, 60, 60));
        v.Rect(-17, -58, 17, -6, stone, line, 1.4f);
        v.Rect(8, -57, 16.2f, -6, Vg.Darken(stone, 0.12f));
        foreach (var k in new[] { -10, -4, 2 })
            v.Line(k, -54, k, -10, Vg.Darken(stone, 0.16f), 1.2f);
        Craft.Round(v, -22, -64, 22, -57, 1.6f, stone, line, 1.4f);
        Craft.Round(v, -22, -7, 22, 0, 1.6f, stone, line, 1.4f);
        v.Star(0, -34, 6, Craft.Gold);
        v.Fan(new Vector2(0, -68), new Vector2[] { new(-17, -64), new(-14, -72), new(0, -76), new(14, -72), new(17, -64) }, stone, line, 1.4f);
        v.Curve(-9, -65, 0, -72, 9, -65, Craft.Gold, 1.7f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Tri(s * 14, -88, s * 5, -96, s * 15, -106, stone, line, 1.4f);
            v.Tri(s * 12.4f, -91, s * 7.6f, -95, s * 13, -101, Vg.Darken(stone, 0.13f));
        }

        v.Ellipse(0, -87, 15.4f, 13.6f, Vg.Darken(stone, 0.12f), line, 1.4f);
        v.Ellipse(-1.2f, -88, 13, 11.6f, stone);
        foreach (var s in new[] { -1, 1 })
            v.Arc(s * 6, -88, 2.6f, 2, 0.2f, MathF.PI - 0.2f, line, 1.4f);
        v.Ellipse(0, -84, 3, 2.2f, Vg.Darken(stone, 0.22f), line, 1);
        v.Curve(-3, -80.4f, 0, -78.6f, 3, -80.4f, line, 1.1f);
        v.Curve(0, -100, 1, -106, 3, -109, line, 1.7f);
        Orb(v, 4, -113, 5.6f, 5.6f, Craft.Gold, 1.3f);
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 4; i++)
                v.At(new Vector2(s * (14.4f - (i * 1.4f)), -90 - (i * 3.4f)), s * (0.5f + (i * 0.2f))).Ellipse(0, -1, 1.5f, 3.4f, Craft.Gold, Vg.WithAlpha(Craft.L, 0.6f), 0.7f);
        }
    }

    private static void Globe(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        v.Ellipse(1, 0.6f, 20, 3.4f, Vg.Col(40, 20, 20, 70));
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(0, -20, s * 6, -8, s * 14, 0, Craft.L, 5);
            v.Curve(0, -20, s * 6, -8, s * 14, 0, Craft.Oak, 3);
        }

        Craft.Knob(v, 0, -17, 3.4f);
        var sea = Vg.Col(120, 186, 230);
        v.Circle(0, -40, 19, Vg.Darken(sea, 0.16f), Craft.L, 1.4f);
        v.Circle(-1.4f, -41.4f, 16.4f, sea);
        c.Dl.PushClipRect(v.P(-18, -58), v.P(18, -22), true);
        for (var i = 0; i < 3; i++)
        {
            var k = (((c.T * 0.05f) + (i * 0.34f)) % 1 * 2) - 1;
            var w = MathF.Sqrt(MathF.Max(0, 1 - (k * k)));
            var yy = -48 + (i * 7.4f);
            if (MathF.Abs(k) > 0.86f)
                continue;
            v.Ellipse(k * 13, yy, 6.4f * w, 4.4f, Vg.Col(150, 206, 122), Vg.Col(86, 146, 86), 0.9f);
            v.Ellipse((k * 13) + (3 * w), yy + 4, 3.4f * w, 2.8f, Vg.Col(150, 206, 122));
        }

        c.Dl.PopClipRect();
        v.Ellipse(-6, -49, 4.4f, 2.8f, Vg.Col(255, 255, 255, 170));
        v.Arc(0, -40, 21.6f, 21.6f, -2, 1.5f, Craft.L, 4);
        v.Arc(0, -40, 21.6f, 21.6f, -2, 1.5f, Craft.Gold, 2.3f);
        Craft.Knob(v, -8, -61, 2.4f);
    }

    /// <summary>Una balda llena de libros, de <paramref name="x0"/> a <paramref name="x1"/>, apoyados en <paramref name="y"/>.</summary>
    private static void Books(Ctx c, float x0, float x1, float y, float h, int seed)
    {
        var v = c.Vg;
        var x = x0;
        for (var k = 0; x < x1 - 4; k++)
        {
            var r = Rnd(k, seed);
            if (r > 0.94f && x < x1 - 18)
            {
                // Un hueco con un adorno.
                if (k % 2 == 0)
                    Craft.Pot(v, x + 8, y, 5, 3.6f, 9, Vg.Col(116, 172, 190));
                else
                    Orb(v, x + 8, y - 5.6f, 5.6f, 5.6f, Vg.Col(190, 160, 236), 1);
                x += 17;
                continue;
            }

            var w = 5 + (Rnd(k, seed + 1) * 5);
            var bh = h * (0.66f + (Rnd(k, seed + 2) * 0.3f));
            var col = Vg.Hsv(r * 0.97f, 0.36f + (0.2f * Rnd(k, seed + 3)), 0.78f + (0.14f * Rnd(k, seed + 4)));
            if (Rnd(k, seed + 5) > 0.93f && x + bh < x1)
            {
                // Uno que se ha caído de lado, sobre los demás.
                var e = v.At(new Vector2(x + 1, y), 0.32f);
                e.Rect(0, -bh, w, 0, col, Craft.L, 1);
                x += (bh * 0.32f) + w;
                continue;
            }

            v.Rect(x, y - bh, MathF.Min(x + w, x1), y, col, Vg.WithAlpha(Craft.L, 0.85f), 0.9f);
            v.Line(x + 1.2f, y - bh + 1.4f, x + 1.2f, y - 1.4f, Vg.Lighten(col, 0.4f), 0.9f);
            foreach (var yy in new[] { y - (bh * 0.84f), y - (bh * 0.2f) })
                v.Line(x + 1, yy, MathF.Min(x + w, x1) - 1, yy, Vg.Lighten(Craft.Gold, 0.2f), 1);
            if (w > 7.4f)
                v.Star(x + (w / 2), y - (bh * 0.55f), 2, Vg.Lighten(Craft.Gold, 0.2f));
            x += w + 0.4f;
        }
    }
}
