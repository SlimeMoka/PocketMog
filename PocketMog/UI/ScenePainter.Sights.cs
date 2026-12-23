using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Lo propio de cada sitio: montañas, acantilados, puentes, arcadas, catedrales, la torre de cristal, zigurats...</summary>
public static partial class ScenePainter
{
    // ---------------- Lejanía ----------------

    /// <summary>Sierra nevada a lo lejos, en dos planos.</summary>
    private static void Peaks(Ctx c, float y, float h, uint col)
    {
        var v = c.Vg;
        for (var layer = 0; layer < 2; layer++)
        {
            var n = layer == 0 ? 6 : 7;
            var tone = layer == 0 ? Vg.Lighten(col, 0.24f) : col;
            for (var i = 0; i < n; i++)
            {
                var x = (i + (Rnd(i, layer + 60) * 0.5f)) * c.W / (n - 1.2f);
                var hh = h * (layer == 0 ? 0.72f + (Rnd(i, 61) * 0.3f) : 0.42f + (Rnd(i, 62) * 0.3f));
                var half = hh * 0.95f;
                var tip = new Vector2(x, y - hh);
                v.Tri(x - half, y, x + half, y, tip.X, tip.Y, tone);
                v.Tri(x + (half * 0.1f), y, x + half, y, tip.X, tip.Y, Vg.Darken(tone, 0.1f));
                var snow = Vg.Col(250, 252, 255);
                v.Fan(new Vector2(x, y - (hh * 0.8f)), new Vector2[] { tip, new(x + (half * 0.34f), y - (hh * 0.66f)), new(x + (half * 0.2f), y - (hh * 0.7f)), new(x + (half * 0.08f), y - (hh * 0.58f)), new(x - (half * 0.06f), y - (hh * 0.69f)), new(x - (half * 0.2f), y - (hh * 0.6f)), new(x - (half * 0.36f), y - (hh * 0.64f)) }, Vg.Mix(snow, tone, 0.15f));
                v.Tri(tip.X, tip.Y, x + (half * 0.34f), y - (hh * 0.66f), x + (half * 0.1f), y - (hh * 0.68f), Vg.Mix(snow, tone, 0.45f));
                v.Line(x - half, y, tip.X, tip.Y, Vg.Lighten(tone, 0.4f), 1.2f);
            }
        }

        c.Grad(y - (h * 0.34f), y, Vg.Col(240, 244, 252, 0), Vg.Col(240, 244, 252, 130));
    }

    /// <summary>Montaña sagrada: un cono suave con la cumbre nevada.</summary>
    private static void HolyMount(Ctx c, float x, float y, float h, uint col)
    {
        var v = Stand(c, x, y);
        var half = h * 1.5f;
        ReadOnlySpan<Vector2> p = [new(-half, 0), new(-half * 0.52f, -h * 0.42f), new(-half * 0.2f, -h * 0.88f), new(-half * 0.1f, -h), new(half * 0.09f, -h * 0.98f), new(half * 0.2f, -h * 0.86f), new(half * 0.52f, -h * 0.42f), new(half, 0)];
        v.Fan(new Vector2(0, -h * 0.2f), p, col, Vg.Lighten(col, 0.3f), 1.4f);
        v.Fan(new Vector2(half * 0.2f, -h * 0.4f), new Vector2[] { new(half * 0.04f, -h * 0.97f), new(half * 0.2f, -h * 0.86f), new(half * 0.52f, -h * 0.42f), new(half, 0), new(half * 0.16f, 0) }, Vg.Darken(col, 0.09f));
        v.Fan(new Vector2(0, -h * 0.84f), new Vector2[] { new(-half * 0.1f, -h), new(half * 0.09f, -h * 0.98f), new(half * 0.3f, -h * 0.7f), new(half * 0.18f, -h * 0.66f), new(half * 0.1f, -h * 0.76f), new(0, -h * 0.58f), new(-half * 0.1f, -h * 0.74f), new(-half * 0.18f, -h * 0.62f), new(-half * 0.32f, -h * 0.68f) }, Vg.Col(252, 252, 255));
        for (var i = 0; i < 5; i++)
            v.Ellipse(-half * 0.6f + (i * half * 0.32f), -h * (0.16f + (i % 2 * 0.08f)), half * 0.24f, 3, Vg.Col(255, 255, 255, 90));
    }

    /// <summary>Islas en el horizonte.</summary>
    private static void Isles(Ctx c, float y, uint col)
    {
        var v = c.Vg;
        foreach (var (k, r, hh) in new[] { (0.36f, 44f, 13f), (0.44f, 26f, 18f), (0.88f, 38f, 12f), (0.05f, 30f, 10f) })
        {
            v.Fan(new Vector2(c.W * k, y), new Vector2[] { new((c.W * k) - r, y), new((c.W * k) - (r * 0.6f), y - (hh * 0.6f)), new((c.W * k) - (r * 0.1f), y - hh), new((c.W * k) + (r * 0.5f), y - (hh * 0.7f)), new((c.W * k) + r, y) }, Vg.Mix(col, Vg.Col(200, 226, 246), 0.45f));
            v.Curve((c.W * k) - (r * 0.6f), y - (hh * 0.6f), (c.W * k) - (r * 0.2f), y - hh, (c.W * k) + (r * 0.3f), y - (hh * 0.85f), Vg.Col(240, 250, 240, 150), 1.2f);
        }
    }

    /// <summary>Destellos sueltos que parpadean.</summary>
    private static void Sparkles(Ctx c, int n, float y0, float y1, uint col)
    {
        for (var i = 0; i < n; i++)
        {
            var tw = MathF.Sin((c.T * 1.7f) + (i * 1.9f));
            if (tw > 0)
                c.Vg.Star(Rnd(i, 111) * c.W, y0 + (Rnd(i, 112) * (y1 - y0)), 1.4f + (tw * 3), Vg.WithAlpha(col, 0.9f * tw), i);
        }
    }

    // ---------------- Suelos propios ----------------

    /// <summary>Senda de tierra que viene hacia quien mira.</summary>
    private static void Path(Ctx c, float x, uint col)
    {
        var v = c.Vg;
        v.Flat = true;
        var edge = Vg.Darken(col, 0.2f);
        Span<Vector2> p = stackalloc Vector2[12];
        for (var pass = 0; pass < 2; pass++)
        {
            var grow = pass == 0 ? 2.4f : 0;
            for (var i = 0; i < 6; i++)
            {
                var k = i / 5f;
                var y = F + 1 + (k * (H - F));
                var mid = x + (MathF.Sin(k * 3) * 9) + ((x - (c.W / 2)) * k * 0.2f);
                var half = 11 + (k * k * 34) + grow;
                p[i] = new Vector2(mid - half - (i % 2 * 2), y);
                p[11 - i] = new Vector2(mid + half + (i % 2 * 2), y);
            }

            v.Fan(new Vector2(x, F + 40), p, pass == 0 ? edge : col);
        }

        for (var i = 0; i < 12; i++)
        {
            var k = Rnd(i, 121);
            var px = x + ((Rnd(i, 122) - 0.5f) * (16 + (k * k * 50)));
            v.Ellipse(px, F + 5 + (k * 74), 2 + (k * 2.4f), 1 + k, i % 2 == 0 ? Vg.Lighten(col, 0.36f) : Vg.WithAlpha(edge, 0.8f));
        }
    }

    /// <summary>Calle nevada: adoquines que asoman entre la nieve.</summary>
    private static void SnowStreet(Ctx c)
    {
        SnowField(c, F);
        var v = c.Vg;
        for (var i = 0; i < 26; i++)
        {
            var r = Rnd(i, 131);
            var x = (c.W / 2) + ((Rnd(i, 132) - 0.5f) * c.W * (0.5f + (r * 0.4f)));
            var y = F + 12 + (r * 64);
            var half = 6 + (r * 6);
            Craft.Round(v, x - half, y, x + half, y + 3 + (r * 3), 1.6f, Vg.Col(196, 202, 222), Vg.Col(160, 170, 200), 0.9f);
            v.Curve(x - half + 1, y + 1, x, y - 1, x + half - 1, y + 1, Vg.Col(252, 254, 255), 2);
        }
    }

    private static void CaveWall(Ctx c, uint col)
    {
        var v = c.Vg;
        for (var i = 0; i < 16; i++)
        {
            var x = Rnd(i, 141) * c.W;
            var y = 20 + (Rnd(i, 142) * (F - 40));
            var r = 24 + (Rnd(i, 143) * 28);
            v.Fan(new Vector2(x, y), new Vector2[] { new(x - r, y + 4), new(x - (r * 0.5f), y - (r * 0.6f)), new(x + (r * 0.4f), y - (r * 0.7f)), new(x + r, y), new(x + (r * 0.4f), y + (r * 0.6f)), new(x - (r * 0.5f), y + (r * 0.55f)) }, Vg.WithAlpha(i % 2 == 0 ? col : Vg.Lighten(col, 0.2f), 0.3f));
        }
    }

    private static void CaveFloor(Ctx c, uint col)
    {
        var v = c.Vg;
        c.Grad(F, H, Vg.Lighten(col, 0.1f), Vg.Darken(col, 0.24f));
        for (var i = 0; i < 26; i++)
        {
            var k = Rnd(i, 151);
            var x = Rnd(i, 152) * c.W;
            var y = F + 5 + (k * 74);
            var r = 12 + (k * 20);
            var tone = Vg.Mix(col, i % 2 == 0 ? Vg.Lighten(col, 0.3f) : Vg.Darken(col, 0.24f), 0.5f);
            v.Poly(new Vector2[] { new(x - r, y), new(x - (r * 0.5f), y - (r * 0.2f)), new(x + (r * 0.6f), y - (r * 0.18f)), new(x + r, y + 1), new(x + (r * 0.4f), y + (r * 0.22f)), new(x - (r * 0.6f), y + (r * 0.2f)) }, tone, Vg.WithAlpha(Vg.Darken(col, 0.4f), 0.5f), 1);
            v.Line(x - (r * 0.46f), y - (r * 0.15f), x + (r * 0.5f), y - (r * 0.13f), Vg.Col(220, 206, 255, 90), 1);
        }
    }

    /// <summary>Jardín de grava rastrillada con losas de paso.</summary>
    private static void GravelGarden(Ctx c)
    {
        var v = c.Vg;
        var sand = Vg.Col(232, 222, 200);
        c.Grad(F, H, sand, Vg.Darken(sand, 0.08f));
        for (var i = 0; i < 9; i++)
        {
            var y = F + 5 + (i * i * 0.6f) + (i * 4);
            for (var x = -20f; x < c.W; x += 60)
            {
                v.Curve(x, y, x + 15, y - 3.4f, x + 30, y, Vg.Darken(sand, 0.15f), 1.2f);
                v.Curve(x + 30, y, x + 45, y + 3.4f, x + 60, y, Vg.Darken(sand, 0.15f), 1.2f);
                v.Curve(x, y + 1.4f, x + 15, y - 2, x + 30, y + 1.4f, Vg.Lighten(sand, 0.5f), 1);
            }
        }

        for (var i = 0; i < 5; i++)
            Orb(v, (c.W * 0.42f) + (i * 15) - (i % 2 * 12), F + 74 - (i * 13), 15 - (i * 1.8f), 5.6f - (i * 0.6f), Vg.Col(176, 174, 172), 1.1f);
        for (var i = 0; i < 7; i++)
            Tuft(c, Rnd(i, 161) * c.W, F + 7 + (Rnd(i, 162) * 74), 0.8f, Vg.Col(128, 170, 104), i);
        c.Grad(F, F + 9, Vg.Col(60, 40, 40, 46), Vg.Col(60, 40, 40, 0));
    }

    private static void SandPaving(Ctx c)
    {
        Paving(c, Vg.Col(240, 212, 160), 42);
        for (var i = 0; i < 9; i++)
            c.Vg.Ellipse(Rnd(i, 171) * c.W, F + 10 + (Rnd(i, 172) * 70), 16 + (Rnd(i, 173) * 18), 2.6f, Vg.Col(252, 230, 184, 170));
    }

    /// <summary>Plaza de losetas de colores con dibujos.</summary>
    private static void TilePlaza(Ctx c)
    {
        Paving(c, Vg.Col(228, 198, 150), 38);
        var v = c.Vg;
        Span<uint> cols = [Vg.Col(236, 110, 90), Vg.Col(72, 182, 176), Vg.Col(250, 200, 84)];
        for (var i = 0; i < 9; i++)
        {
            var x = ((i + 0.5f) * c.W / 9) + 2;
            var y = F + 25;
            var dx = Deep(c, x, y);
            v.Poly(new Vector2[] { new(dx - 11, y), new(dx, y - 5), new(dx + 11, y), new(dx, y + 5) }, cols[i % 3], Ink(cols[i % 3]), 1);
            v.Poly(new Vector2[] { new(dx - 5, y), new(dx, y - 2.3f), new(dx + 5, y), new(dx, y + 2.3f) }, Craft.Linen);
        }
    }

    // ---------------- Zona moogle ----------------

    /// <summary>Un cojín de nubes.</summary>
    private static void Puff(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x + (MathF.Sin((c.T * 0.5f) + x) * 2), y, s);
        ReadOnlySpan<Vector3> p = [new(-26, 0, 10), new(-12, -6, 13), new(5, -8, 15), new(20, -3, 12), new(32, 2, 8)];
        Craft.Cloud(v, p, Vg.Col(255, 255, 255), Vg.Col(226, 226, 248), Vg.Col(196, 200, 236));
    }

    private static void CloudBank(Ctx c, float y)
    {
        for (var i = 0; i < 9; i++)
            Puff(c, (i * c.W / 8) - 4, y - 4 - (i % 2 * 5), 1 + (Rnd(i, 4) * 0.4f));
    }

    /// <summary>Flor cuyo capullo es un pompón.</summary>
    private static void PomFlower(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y, s);
        var sway = MathF.Sin((c.T * 1.5f) + x) * 1.6f;
        v.Curve(0, 0, -1, -10, sway, -19, Vg.Col(76, 140, 84), 2);
        v.At(new Vector2(-0.4f, -6), -0.6f).Ellipse(5, 0, 5.4f, 2.2f, Vg.Col(120, 190, 108), Vg.Col(70, 130, 80), 0.9f);
        v.At(new Vector2(-0.4f, -4), MathF.PI + 0.6f).Ellipse(5, 0, 5.4f, 2.2f, Vg.Col(120, 190, 108), Vg.Col(70, 130, 80), 0.9f);
        Orb(v, sway, -23, 5, 5, Vg.Col(240, 96, 104), 1);
    }

    /// <summary>El gran árbol de los pompones.</summary>
    private static void PomTree(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var bark = Vg.Col(176, 124, 88);
        var leaf = Vg.Col(140, 206, 126);
        v.Ellipse(0, 2, 62, 6, Vg.Col(30, 60, 40, 60));
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 6, -74, s * 24, -92, s * 44, -110, Ink(bark), 13);
            v.Curve(s * 6, -74, s * 24, -92, s * 44, -110, bark, 10.6f);
        }

        Bole(v, 116, 14, bark);
        Doorway(c, v, 0, 0, 13, 23, Vg.Col(196, 118, 78), Vg.Col(222, 176, 128));
        Foliage(v, -48, -118, 36, Vg.Darken(leaf, 0.07f), 1, c.T);
        Foliage(v, 48, -116, 37, Vg.Darken(leaf, 0.05f), 2, c.T);
        Foliage(v, 0, -148, 54, leaf, 3, c.T);
        for (var i = 0; i < 13; i++)
        {
            var a = i * 2.4f;
            var d = MathF.Sqrt((i + 0.6f) / 13) * 66;
            var px = MathF.Cos(a) * d;
            var py = -136 + (MathF.Sin(a) * d * 0.62f) + (MathF.Sin((c.T * 2) + i) * 1.4f);
            v.Curve(px, py - 9, px + 1, py - 7, px, py - 4, Ink(bark), 1.2f);
            Orb(v, px, py, 6, 6, i % 4 == 0 ? Vg.Col(250, 170, 190) : Vg.Col(238, 82, 82), 1.1f);
            Shine(v, px, py, 1.6f, Vg.Col(255, 150, 130));
        }
    }

    private static void Bush(Ctx c, float x, float y, float r, uint leaf, uint bloom)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 1, r * 1.9f, 3, Vg.Col(30, 60, 40, 60));
        Foliage(v, -r, -r * 0.7f, r * 0.8f, Vg.Darken(leaf, 0.05f), 1, c.T);
        Foliage(v, r, -r * 0.7f, r * 0.8f, leaf, 2, c.T);
        Foliage(v, 0, -r, r, leaf, 3, c.T);
        for (var i = 0; i < 7; i++)
            MogPainter.Blossom(v, (Rnd(i, 3) - 0.5f) * r * 3.2f, -r * (0.4f + (Rnd(i, 4) * 1.2f)), r * 0.17f, bloom, Craft.Gold, Vg.WithAlpha(Ink(bloom), 0.7f), i);
    }

    // ---------------- Barrios ----------------

    /// <summary>Acantilado de roca con césped arriba, desde <paramref name="x0"/> hasta el borde derecho.</summary>
    private static void Cliff(Ctx c, float x0, float y, float x1, float h, uint rock, uint grass)
    {
        var v = c.Vg;
        var w = x1 - x0;
        var line = Ink(rock);
        ReadOnlySpan<Vector2> p = [new(x0, y), new(x0 + (w * 0.05f), y - (h * 0.3f)), new(x0 + (w * 0.1f), y - (h * 0.42f)), new(x0 + (w * 0.13f), y - (h * 0.72f)), new(x0 + (w * 0.19f), y - (h * 0.82f)), new(x1, y - h), new(x1, y)];
        v.Fan(new Vector2(x0 + (w * 0.6f), y - (h * 0.4f)), p, rock, line, 1.5f);
        for (var i = 0; i < 17; i++)
        {
            var k = Rnd(i, 181);
            var px = x0 + (w * (0.16f + (k * 0.8f)));
            var py = y - (h * (0.12f + (Rnd(i, 182) * 0.56f)));
            var r = 7 + (Rnd(i, 183) * 12);
            v.Fan(new Vector2(px, py), new Vector2[] { new(px - r, py), new(px - (r * 0.4f), py - (r * 0.5f)), new(px + (r * 0.6f), py - (r * 0.42f)), new(px + r, py + 2), new(px + (r * 0.2f), py + (r * 0.5f)) }, i % 2 == 0 ? Vg.WithAlpha(Vg.Lighten(rock, 0.3f), 0.7f) : Vg.WithAlpha(Vg.Darken(rock, 0.16f), 0.7f));
            v.Line(px - r, py + 1, px + (r * 0.2f), py + (r * 0.5f), Vg.WithAlpha(line, 0.5f), 1);
        }

        var top = y - (h * 0.82f);
        v.Poly(new Vector2[] { new(x0 + (w * 0.165f), top - 1), new(x1, y - h - 5), new(x1, y - h + 9), new(x0 + (w * 0.19f), top + 8) }, grass, Ink(grass), 1.3f);
        for (var i = 0; i < 24; i++)
        {
            var gx = x0 + (w * 0.18f) + (i * w * 0.82f / 24);
            var gy = top + 6 + ((y - h + 8 - (top + 6)) * i / 24f);
            v.Tri(gx, gy, gx + (w * 0.036f), gy, gx + (w * 0.018f), gy + 4 + (Rnd(i, 5) * 5), grass);
        }

        v.Line(x0 + (w * 0.18f), top + 1, x1, y - h - 2, Vg.Lighten(grass, 0.4f), 1.5f);
    }

    /// <summary>Cabaña larga de troncos vista de cerca: tejado de musgo, dos ventanas, farolillos y macetas de lavanda.</summary>
    private static void LogHouse(Ctx c, float x0, float y, float x1, float h)
    {
        var v = c.Vg;
        var wood = Vg.Col(206, 158, 114);
        var line = Ink(wood);
        var n = (int)(h / 12);
        var d = h / n;
        for (var i = 0; i < n; i++)
        {
            var (a, b) = (y - ((i + 1) * d), y - (i * d));
            var tone = Vg.Darken(wood, Rnd(i, 191) * 0.1f);
            v.Rect(x0, a, x1, b, tone);
            v.Line(x0, a + 2, x1, a + 2, Vg.Lighten(tone, 0.3f), 1.6f);
            v.Line(x0, b - 1.6f, x1, b - 1.6f, Vg.Darken(tone, 0.2f), 2.4f);
            v.Line(x0, b, x1, b, line, 1.1f);
            v.Ellipse(x0, (a + b) / 2, 5.4f, d * 0.5f, Vg.Lighten(wood, 0.24f), line, 1.2f);
            v.Ellipse(x0, (a + b) / 2, 2.8f, d * 0.26f, 0, Vg.Darken(wood, 0.24f), 0.9f);
            for (var k = 0; k < 4; k++)
            {
                var gx = x0 + 14 + (Rnd((i * 5) + k, 192) * (x1 - x0 - 40));
                v.Curve(gx, a + 5, gx + 14, a + 7, gx + 26, a + 5, Vg.WithAlpha(Vg.Darken(tone, 0.3f), 0.7f), 0.9f);
            }
        }

        var w = x1 - x0;
        c.Grad(0, 0, 0, 0);
        v.Rect(x0, y - h, x1, y - h + 12, Vg.WithAlpha(Vg.Darken(wood, 0.6f), 0.4f));
        foreach (var k in new[] { 0.2f, 0.78f })
        {
            WindowBox(c, x0 + (w * k), y - h + 30, 40, 42, Vg.Col(250, 238, 214), Vg.Col(196, 160, 236));
            FlowerBox(v, x0 + (w * k), y - h + 78, 46, Vg.Col(150, 100, 70), 1);
        }

        Doorway(c, v, x0 + (w * 0.49f), y, 32, 62, Vg.Col(124, 164, 108), Vg.Col(226, 184, 136));
        Lantern(c, x0 + (w * 0.375f), y - 62, Vg.Col(255, 200, 112));
        Lantern(c, x0 + (w * 0.605f), y - 62, Vg.Col(255, 200, 112));
        for (var i = 0; i < 3; i++)
        {
            var px = x0 + (w * (0.12f + (i * 0.08f)));
            Craft.Pot(v, px, y + 7, 8, 5.6f, 13, i % 2 == 0 ? Vg.Col(222, 134, 98) : Vg.Col(232, 206, 170), Craft.Linen);
            LavenderRow(c, px - 9, px + 9, y - 6);
        }

        // Tejado de tejas con musgo, a lo ancho.
        var moss = Vg.Col(116, 164, 100);
        var ry = y - h + 3;
        v.Poly(new Vector2[] { new(x0 - 16, ry), new(x1, ry), new(x1, ry - 58), new(x0 + 26, ry - 58) }, moss, Ink(moss), 1.6f);
        for (var r = 0; r < 6; r++)
        {
            var yy = ry - (r * 9.6f);
            for (var x = x0 - 15 + (r * 7) + (r % 2 * 6); x < x1; x += 13)
            {
                var k = Rnd((int)x, r);
                Craft.Round(v, x, yy - 10, x + 12.4f, yy, 4.4f, k > 0.8f ? Vg.Lighten(moss, 0.2f) : Vg.Darken(moss, k * 0.16f), Vg.WithAlpha(Ink(moss), 0.7f), 0.9f);
            }
        }

        Craft.Wood(v, x0 - 18, ry - 2, x1 + 4, ry + 4, Vg.Col(176, 126, 88), 1, false, 1.3f);
        for (var i = 0; i < 9; i++)
            v.Circle(x0 + 20 + (Rnd(i, 193) * (w - 30)), ry - 6 - (Rnd(i, 194) * 48), 2, i % 2 == 0 ? Vg.Col(255, 236, 160) : Vg.Col(190, 220, 130));
    }

    /// <summary>Columpio que cuelga de una rama.</summary>
    private static void Swing(Ctx c, float x, float y, float len)
    {
        var v = c.Vg.At(new Vector2(x, y), MathF.Sin(c.T * 1.1f) * 0.1f);
        var rope = Vg.Col(214, 186, 140);
        foreach (var s in new[] { -10, 10 })
        {
            v.Line(s, 0, s, len, Ink(rope), 2.4f);
            v.Line(s, 0, s, len, rope, 1.2f);
        }

        Craft.Wood(v, -14, len - 2, 14, len + 3, Vg.Col(196, 140, 96), 1.2f, false, 1.2f);
    }

    /// <summary>Casa de adobe con cúpula, vigas que asoman y puerta en arco.</summary>
    private static void ClayHouse(Ctx c, float x, float y, float w, float h, int seed)
    {
        var v = Stand(c, x, y);
        var clay = seed % 2 == 0 ? Vg.Col(240, 204, 156) : Vg.Col(232, 188, 138);
        var line = Ink(clay);
        var half = w / 2;
        v.Ellipse(3, 1, half + 6, 3, Vg.Col(110, 70, 40, 70));
        v.Ellipse(0, -h, half * 0.8f, half * 0.72f, Vg.Darken(clay, 0.07f), line, 1.4f);
        v.Curve(-half * 0.6f, -h - 4, -half * 0.5f, -h - (half * 0.54f), -half * 0.1f, -h - (half * 0.62f), Vg.Lighten(clay, 0.5f), 1.7f);
        Craft.Knob(v, 0, -h - (half * 0.76f), 2.2f);
        v.Poly(new Vector2[] { new(-half - 2, 0), new(-half + 1, -h), new(half - 1, -h), new(half + 2, 0) }, clay, line, 1.5f);
        v.Poly(new Vector2[] { new(half * 0.5f, 0), new(half * 0.56f, -h), new(half - 1.6f, -h), new(half + 1.2f, -0.6f) }, Vg.WithAlpha(Vg.Darken(clay, 0.24f), 0.6f));
        Craft.Round(v, -half - 1, -h - 3, half + 1, -h + 2, 1.4f, Vg.Lighten(clay, 0.18f), line, 1.2f);
        for (var i = 0; i < 5; i++)
            v.Circle(-half + 6 + (i * (w - 12) / 4), -h + 7, 1.7f, Vg.Col(150, 100, 70), line, 0.8f);
        Doorway(c, v, -half * 0.3f, 0, w * 0.26f, h * 0.56f, seed % 2 == 0 ? Vg.Col(86, 150, 176) : Vg.Col(196, 96, 74), Vg.Lighten(clay, 0.26f));
        Pane(c, v, half * 0.5f, -h * 0.4f, w * 0.17f, h * 0.24f, Vg.Lighten(clay, 0.26f), true);
        v.Curve(-half + 4, -h * 0.72f, -half + 7, -h * 0.64f, -half + 5, -h * 0.56f, Vg.WithAlpha(line, 0.5f), 1);
    }

    /// <summary>Galería de arcos del desierto, con celosías, cenefas de azulejo y toldos.</summary>
    private static void DesertArcade(Ctx c, float x0, float x1, float y, float h)
    {
        var v = c.Vg;
        var wall = Vg.Col(240, 202, 150);
        var line = Ink(wall);
        v.Rect(x0 - 2, y - h, x1 + 2, y, wall, line, 1.4f);
        for (var i = 0; i < 40; i++)
        {
            var (bx, by) = (Rnd(i, 201) * c.W, y - 4 - (Rnd(i, 202) * (h - 14)));
            Craft.Round(v, bx, by - 5, bx + 13, by, 1, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(wall, 0.09f) : Vg.Lighten(wall, 0.3f), 0.7f));
        }

        var big = h > 90;
        var n = big ? 3 : Math.Max(5, (int)(c.W / 74));
        var r = big ? 28 : 13f;
        for (var i = 0; i < n; i++)
        {
            var x = x0 + ((i + 0.5f) * (x1 - x0) / n);
            var ah = big ? h * 0.76f : h * 0.68f;
            var dark = Vg.Mix(Vg.Col(126, 82, 74), Vg.Col(180, 120, 80), c.Night * 0.4f);
            var trim = Vg.Lighten(wall, 0.34f);
            v.Ellipse(x, y - ah + r, r + 5, r + 6, trim, line, 1.2f);
            v.Rect(x - r - 5, y - ah + r, x + r + 5, y, trim);
            v.Line(x - r - 5, y - ah + r, x - r - 5, y, line, 1.2f);
            v.Line(x + r + 5, y - ah + r, x + r + 5, y, line, 1.2f);
            v.Ellipse(x, y - ah + r, r, r, dark, line, 1.2f);
            v.Rect(x - r, y - ah + r, x + r, y, dark);
            v.Line(x - r, y - ah + r, x - r, y, line, 1.2f);
            v.Line(x + r, y - ah + r, x + r, y, line, 1.2f);
            v.Rect(x - r + 0.8f, y - ah + r, x - (r * 0.66f), y, Vg.WithAlpha(Craft.White, 0.09f));
            for (var k = -3; k <= 3; k++)
            {
                var (s, o) = MathF.SinCos((k * 0.42f) - (MathF.PI / 2));
                v.Line(x + (o * (r + 0.6f)), y - ah + r + (s * (r + 0.6f)), x + (o * (r + 5)), y - ah + r + (s * (r + 6)), Vg.WithAlpha(line, 0.6f), 0.9f);
            }

            if (big)
            {
                // Dentro: cortina recogida, estantes con vasijas y una lamparita.
                var cloth = i % 2 == 0 ? Vg.Col(214, 92, 84) : Vg.Col(84, 146, 176);
                v.Fan(new Vector2(x - (r * 0.7f), y - (ah * 0.5f)), new Vector2[] { new(x - r + 1, y - ah + (r * 0.7f)), new(x - (r * 0.1f), y - ah + (r * 0.24f)), new(x - (r * 0.4f), y - (ah * 0.52f)), new(x - (r * 0.72f), y - (ah * 0.34f)), new(x - (r * 0.56f), y - 1), new(x - r + 1, y - 1) }, cloth, Ink(cloth), 1.1f);
                v.Curve(x - (r * 0.6f), y - ah + (r * 0.5f), x - (r * 0.5f), y - (ah * 0.56f), x - (r * 0.8f), y - (ah * 0.36f), Vg.Darken(cloth, 0.24f), 1.1f);
                v.Line(x - r + 1, y - (ah * 0.34f), x - (r * 0.68f), y - (ah * 0.34f), Craft.Gold, 2);
                Pot(c, x + 11, y - 1, i % 2 == 0 ? Vg.Col(96, 158, 184) : Vg.Col(224, 142, 98));
                Shine(v, x + 10, y - (ah * 0.6f), 3, Warm);
                v.Circle(x + 10, y - (ah * 0.6f), 3.4f, Vg.Col(255, 220, 140), line, 1);
                v.Line(x + 10, y - ah + (r * 0.4f), x + 10, y - (ah * 0.6f) - 3, line, 0.9f);
            }
            else
            {
                Shine(v, x, y - (ah * 0.5f), 3, Warm);
            }
        }

        // Cenefa de azulejos y remate almenado.
        var band = y - h + (big ? 15 : 10);
        Craft.Round(v, x0 - 2, band - 4.4f, x1 + 2, band + 4.4f, 0.4f, Vg.Col(248, 232, 204), line, 1);
        var step = 9f;
        var j = 0;
        for (var x = x0 + 4; x < x1; x += step, j++)
        {
            var tc = j % 2 == 0 ? Vg.Col(76, 158, 178) : Vg.Col(228, 124, 86);
            v.Poly(new Vector2[] { new(x - 3.6f, band), new(x, band - 3.2f), new(x + 3.6f, band), new(x, band + 3.2f) }, tc);
        }

        j = 0;
        for (var x = x0; x < x1; x += 15, j++)
        {
            Craft.Round(v, x + 1, y - h - 6, x + 12, y - h + 2, 1.4f, Vg.Lighten(wall, 0.12f), line, 1.1f);
        }

        if (!big)
            return;

        // Toldos a rayas entre arco y arco.
        for (var i = 0; i < 4; i++)
        {
            var ax = i * (x1 - x0) / 3;
            var cloth = i % 2 == 0 ? Vg.Col(236, 106, 82) : Vg.Col(250, 206, 104);
            for (var k = 0; k < 6; k++)
            {
                var sx = ax - 33 + (k * 11);
                var col = k % 2 == 0 ? cloth : Craft.Linen;
                v.Ellipse(sx + 5.5f, y - h + 33, 5.5f, 4, Vg.Darken(col, 0.08f), Ink(cloth), 0.9f);
                v.Poly(new Vector2[] { new(ax - 27 + (k * 9), y - h + 20), new(ax - 18 + (k * 9), y - h + 20), new(sx + 11, y - h + 33), new(sx, y - h + 33) }, col, Ink(cloth), 0.9f);
            }
        }
    }

    // ---------------- Oriente ----------------

    /// <summary>Puente rojo de madera en arco con barandilla.</summary>
    private static void RedBridge(Ctx c, float x0, float x1, float y, float h)
    {
        var v = c.Vg;
        var red = Vg.Col(222, 84, 74);
        var line = Ink(red);
        float Y(float k) => y - (4 * k * (1 - k) * h);
        var n = 12;
        for (var i = 0; i < n; i++)
        {
            var (a, b) = (i / (float)n, (i + 1) / (float)n);
            v.Poly(new Vector2[] { new(x0 + ((x1 - x0) * a), Y(a)), new(x0 + ((x1 - x0) * b), Y(b)), new(x0 + ((x1 - x0) * b), Y(b) + 6), new(x0 + ((x1 - x0) * a), Y(a) + 6) }, i % 2 == 0 ? Vg.Col(196, 144, 104) : Vg.Col(182, 130, 94), line, 1);
        }

        for (var i = 0; i <= 6; i++)
        {
            var k = i / 6f;
            var x = x0 + ((x1 - x0) * k);
            v.Rect(x - 1.7f, Y(k) - 15, x + 1.7f, Y(k) + 3, red, line, 1);
            Craft.Knob(v, x, Y(k) - 16.4f, 2.2f);
            if (i == 6)
                break;
            var k1 = (i + 1) / 6f;
            var xb = x0 + ((x1 - x0) * k1);
            foreach (var (o, t) in new[] { (12f, 3.2f), (6f, 2.2f) })
            {
                v.Line(x + 1.7f, Y(k) - o, xb - 1.7f, Y(k1) - o, line, t + 1.2f);
                v.Line(x + 1.7f, Y(k) - o, xb - 1.7f, Y(k1) - o, red, t);
            }
        }
    }

    /// <summary>Tapia blanca con tejadillo, detrás del jardín.</summary>
    private static void GardenWall(Ctx c, float y)
    {
        var v = c.Vg;
        var tile = Vg.Col(108, 112, 142);
        v.Rect(-2, y - 32, c.W + 2, y + 1, Vg.Col(250, 244, 232), Ink(tile), 1.2f);
        v.Rect(-2, y - 9, c.W + 2, y + 1, Vg.Col(196, 186, 176), Ink(tile), 1);
        for (var x = 30f; x < c.W; x += 96)
        {
            v.Circle(x + 14, y - 18, 6.4f, Vg.Col(176, 206, 196), Ink(tile), 1.2f);
            v.Line(x + 7.6f, y - 18, x + 20.4f, y - 18, Ink(tile), 1);
            v.Line(x + 14, y - 24.4f, x + 14, y - 11.6f, Ink(tile), 1);
            v.Rect(x - 36, y - 32, x - 33, y + 1, Vg.Col(150, 104, 80));
        }

        Craft.Round(v, -4, y - 40, c.W + 4, y - 31, 1, tile, Ink(tile), 1.4f);
        for (var x = 2f; x < c.W; x += 7)
        {
            v.Line(x, y - 39, x, y - 33, Vg.Darken(tile, 0.3f), 1);
            v.Circle(x + 3.5f, y - 32, 2.6f, Vg.Lighten(tile, 0.16f), Ink(tile), 0.8f);
        }

        v.Line(-2, y - 40.6f, c.W + 2, y - 40.6f, Vg.Lighten(tile, 0.4f), 1.4f);
    }

    /// <summary>Estanque con piedras, nenúfares y, si se quiere, carpas de colores.</summary>
    private static void Pond(Ctx c, float x, float y, float rx, float ry, bool fish)
    {
        var v = Stand(c, x, y);
        var water = Vg.Mix(Vg.Col(56, 80, 140), Vg.Col(118, 194, 214), 0.35f + (0.65f * c.Day));
        for (var i = 0; i < 18; i++)
        {
            var (s, k) = MathF.SinCos((i * MathF.Tau / 18) + 0.1f);
            if (s < 0.2f)
                Orb(v, k * (rx + 2), s * (ry + 1.4f), 7 + (Rnd(i, 7) * 3), 4 + (Rnd(i, 8) * 1.6f), Vg.Col(174, 172, 170), 1.1f);
        }

        v.Ellipse(0, 0, rx, ry, Vg.Darken(water, 0.2f), Ink(water), 1.5f);
        v.Ellipse(0, 1.4f, rx - 2, ry - 1.8f, water);
        v.Ellipse(-rx * 0.3f, -ry * 0.36f, rx * 0.4f, ry * 0.2f, Vg.WithAlpha(Craft.White, 0.3f));
        for (var i = 0; i < 3 && fish; i++)
        {
            var a = (c.T * 0.5f) + (i * 2.1f);
            var (s, k) = MathF.SinCos(a);
            var f = v.At(new Vector2(k * rx * 0.62f, (s * ry * 0.5f) + 1), MathF.Atan2(k * ry * 0.5f, -s * rx * 0.62f));
            var col = i == 0 ? Vg.Col(250, 140, 70) : i == 1 ? Vg.Col(255, 252, 246) : Vg.Col(250, 200, 90);
            var wag = MathF.Sin((c.T * 6) + i) * 1.4f;
            f.Tri(-5, 0, -11, -3 + wag, -11, 3 + wag, Vg.Lighten(col, 0.24f));
            f.Ellipse(0, 0, 7, 2.8f, col, Vg.WithAlpha(Ink(col), 0.7f), 0.8f);
            f.Ellipse(1, -0.4f, 2.4f, 1.5f, i == 1 ? Vg.Col(240, 100, 80) : Vg.Col(255, 250, 240));
        }

        for (var i = 0; i < 18; i++)
        {
            var (s, k) = MathF.SinCos((i * MathF.Tau / 18) + 0.1f);
            if (s >= 0.2f)
                Orb(v, k * (rx + 2), s * (ry + 2), 7.6f + (Rnd(i, 7) * 3), 4.4f + (Rnd(i, 8) * 1.8f), Vg.Col(186, 184, 180), 1.1f);
        }

        foreach (var (px, py) in new[] { (0.56f, -0.2f), (-0.6f, 0.26f) })
        {
            v.Ellipse(px * rx, py * ry, 7, 2.6f, Vg.Col(112, 180, 110), Vg.Col(60, 120, 76), 1);
            v.Tri(px * rx, py * ry, (px * rx) + 7, (py * ry) - 1.6f, (px * rx) + 7, (py * ry) + 0.6f, water);
            MogPainter.Blossom(v, (px * rx) - 2, (py * ry) - 2.4f, 1.9f, Vg.Col(255, 200, 220), Craft.Gold, Vg.Col(200, 110, 140));
        }
    }

    /// <summary>Tienda oriental de dos plantas con cortinilla, celosías y mostrador.</summary>
    private static void TownShop(Ctx c, float x, float y, float w, int kind)
    {
        var v = Stand(c, x, y);
        var half = w / 2;
        var wood = Vg.Col(172, 118, 82);
        var line = Ink(wood);
        var wall = Vg.Col(254, 244, 226);
        var tile = kind == 1 ? Vg.Col(190, 74, 70) : Vg.Col(84, 88, 116);
        Span<uint> dye = [Vg.Col(70, 96, 170), Vg.Col(222, 86, 78), Vg.Col(94, 158, 122)];
        v.Ellipse(2, 1, half + 8, 3.6f, Vg.Col(30, 20, 30, 70));

        void Eave(float ey, float hw, float eh)
        {
            v.Fan(new Vector2(0, ey - (eh * 0.4f)), new Vector2[] { new(-hw - 9, ey - 4), new(-hw, ey), new(hw, ey), new(hw + 9, ey - 4), new(hw - 4, ey - (eh * 0.6f)), new(hw - 11, ey - eh), new(-hw + 11, ey - eh), new(-hw + 4, ey - (eh * 0.6f)) }, tile, Ink(tile), 1.5f);
            for (var k = -7; k <= 7; k++)
                v.Curve(k * (hw - 11) / 7, ey - eh + 1, k * (hw - 7) / 7, ey - (eh * 0.5f), k * hw / 7, ey - 1, Vg.WithAlpha(k % 2 == 0 ? Vg.Darken(tile, 0.3f) : Vg.Lighten(tile, 0.3f), 0.8f), 1);
            Craft.Round(v, -hw + 9, ey - eh - 2.6f, hw - 9, ey - eh + 1, 1.2f, Vg.Lighten(tile, 0.2f), Ink(tile), 1);
        }

        // Planta de arriba.
        v.Rect(-half + 9, -104, half - 9, -62, wall, line, 1.4f);
        for (var i = -1; i <= 1; i++)
        {
            var px = i * w * 0.24f;
            v.Rect(px - (w * 0.09f), -92, px + (w * 0.09f), -70, Vg.Mix(Vg.Col(255, 248, 226), Warm, c.Night), wood, 1.6f);
            for (var k = -1; k <= 1; k++)
                v.Line(px + (k * w * 0.045f), -92, px + (k * w * 0.045f), -70, wood, 0.8f);
            v.Line(px - (w * 0.09f), -81, px + (w * 0.09f), -81, wood, 0.8f);
            Shine(v, px, -81, 3.4f, Warm);
        }

        Craft.Wood(v, -half + 5, -67, half - 5, -63, wood, 0.6f, false, 1);
        Eave(-100, half, 17);

        // Tienda: interior oscuro, estantes con género y mostrador.
        v.Rect(-half, -62, half, 0, Vg.Darken(wood, 0.5f), line, 1.5f);
        for (var row = 0; row < 2; row++)
        {
            var yy = -36 + (row * 12f);
            v.Line(-half + 6, yy, half - 6, yy, wood, 1.8f);
            var n = (int)((w - 18) / 9);
            for (var i = 0; i < n; i++)
            {
                var gx = -half + 11 + (i * (w - 22) / Math.Max(1, n - 1));
                var hue = Vg.Hsv((0.03f + (((i * 3) + (kind * 2) + row) * 0.11f)) % 1, 0.5f, 0.95f);
                if ((kind + row) % 3 == 0)
                {
                    Orb(v, gx, yy - 3.8f, 3.4f, 3.2f, hue, 0.8f);
                }
                else if ((kind + row) % 3 == 1)
                {
                    v.Curve(gx - 3, yy - 6, gx, yy + 0.8f, gx + 3, yy - 6, hue, 2);
                    v.Ellipse(gx, yy - 3, 3.4f, 2.6f, hue, Ink(hue), 0.8f);
                }
                else
                {
                    v.Tri(gx - 3.4f, yy - 0.6f, gx + 3.4f, yy - 0.6f, gx, yy - 8, hue, Ink(hue), 0.8f);
                }
            }
        }

        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * (half - 2.4f)) - 2.4f, -62, (s * (half - 2.4f)) + 2.4f, 0, Vg.Lighten(wood, 0.06f), 0.6f, true, 1.1f);
        Craft.Wood(v, -half - 2, -20, half + 2, -15, Vg.Lighten(wood, 0.22f), 1, false, 1.3f);
        for (var i = 0; i < 5; i++)
            Craft.Wood(v, -half + 2 + (i * (w - 4) / 5), -15, -half + 1.4f + ((i + 1) * (w - 4) / 5), 0, wood, 0.4f, true, 0.9f);
        Eave(-54, half + 4, 13);

        // Cortinilla teñida con un dibujo blanco en cada paño.
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (-half + 7 + (i * (w - 14) / 4), -half + 6 + ((i + 1) * (w - 14) / 4));
            var sway = MathF.Sin((c.T * 1.4f) + i + kind) * 0.8f;
            v.Poly(new Vector2[] { new(a, -54), new(b, -54), new(b + sway, -41), new(a + sway, -41) }, dye[kind % 3], Ink(dye[kind % 3]), 1);
            var m = (a + b) / 2;
            if (kind == 0)
                v.Circle(m, -47.4f, 2.6f, Craft.Linen);
            else if (kind == 1)
                v.Heart(m, -47.4f, 3, Craft.Linen);
            else
                v.Star(m, -47.4f, 3.4f, Craft.Linen);
        }

        foreach (var s in new[] { -1, 1 })
            PaperLantern(c, x + (s * (half + 6)), y - 38, 0.62f, Vg.Col(240, 92, 78));
    }

    // ---------------- Limsa ----------------

    /// <summary>Torres blancas sobre rocas en el mar, unidas por pasarelas.</summary>
    private static void SeaTowers(Ctx c, float y)
    {
        var w = c.W;
        var v = c.Vg;
        var stone = Vg.Col(252, 248, 238);
        var line = Ink(Vg.Col(206, 196, 190));
        var blue = Vg.Col(84, 138, 210);
        Span<float> xs = stackalloc float[5];
        Span<float> hs = stackalloc float[5];
        for (var i = 0; i < 5; i++)
        {
            xs[i] = (i * w / 4.5f) + 20;
            hs[i] = 80 + (i * 37 % 70);
        }

        // Pasarelas con arcos.
        for (var i = 0; i < 4; i++)
        {
            var yy = y - 36 - (i % 2 * 9);
            v.Rect(xs[i], yy, xs[i + 1], yy + 6, stone, line, 1.1f);
            for (var k = 0; k < 3; k++)
            {
                var ax = xs[i] + 24 + (k * (xs[i + 1] - xs[i] - 48) / 2);
                v.Arc(ax, yy + 17, 9, 11, MathF.PI, MathF.Tau, line, 4.4f);
                v.Arc(ax, yy + 17, 9, 11, MathF.PI, MathF.Tau, stone, 2.4f);
            }

            for (var px = xs[i] + 20; px < xs[i + 1] - 14; px += 7)
                v.Line(px, yy - 5, px, yy, line, 1);
            v.Line(xs[i] + 16, yy - 5, xs[i + 1] - 16, yy - 5, line, 1.2f);
        }

        for (var i = 0; i < 5; i++)
        {
            var t = Stand(c, xs[i], y);
            var h = hs[i];
            foreach (var (rx, rr) in new[] { (-16f, 13f), (14f, 14f), (0f, 16f) })
                Orb(t, rx, 2, rr, rr * 0.55f, Vg.Col(164, 152, 146), 1.2f);
            t.Poly(new Vector2[] { new(-18, 0), new(18, 0), new(14, -h), new(-14, -h) }, stone, line, 1.4f);
            t.Poly(new Vector2[] { new(7, 0), new(17, 0), new(13.2f, -h), new(6, -h) }, Vg.Col(120, 110, 150, 46));
            for (var k = 0; k < 9; k++)
                Craft.Round(t, -13 + (Rnd((i * 9) + k, 3) * 18), -8 - (k * (h - 14) / 9), -6 + (Rnd((i * 9) + k, 3) * 18), -4.6f - (k * (h - 14) / 9), 0.8f, Vg.Col(226, 216, 206, 190));
            Craft.Round(t, -18.4f, -h * 0.5f, 18.4f, (-h * 0.5f) + 4.4f, 1, Vg.Col(236, 228, 216), line, 1);
            Pane(c, t, 0, -h * 0.62f, 8, 14, Vg.Col(236, 228, 216), true);
            Pane(c, t, 0, -h * 0.2f, 8, 13, Vg.Col(236, 228, 216), true);
            Craft.Round(t, -18, -h - 3, 18, -h + 3, 1.2f, Vg.Col(240, 232, 220), line, 1.2f);
            Roof(t, 0, -h - 2, 21, 0.6f, 30, blue);
            Craft.Knob(t, 0, -h - 35, 2.2f);
            var wave = MathF.Sin((c.T * 3.4f) + i) * 1.6f;
            t.Line(0, -h - 36, 0, -h - 47, line, 1.2f);
            t.Fan(new Vector2(6, -h - 43), new Vector2[] { new(0, -h - 47), new(7, -h - 46 + wave), new(14, -h - 43 - wave), new(7, -h - 40 + wave), new(0, -h - 40) }, Vg.Col(232, 86, 88), Ink(Vg.Col(232, 86, 88)), 0.9f);
            for (var k = 0; k < 4; k++)
                t.Curve(-24 + (k * 13), 8, -19 + (k * 13), 5.6f + MathF.Sin((c.T * 2) + k + i), -13 + (k * 13), 8, Vg.Col(255, 255, 255, 200), 1.5f);
        }
    }

    /// <summary>Borda del barco: barandilla torneada con cabos y un salvavidas.</summary>
    private static void ShipRail(Ctx c, float y)
    {
        var v = c.Vg;
        var wood = Vg.Col(172, 116, 76);
        for (var x = 9f; x < c.W; x += 19)
            Craft.Leg(v, x, y - 25, y, 5.4f, Vg.Lighten(wood, 0.1f));
        Craft.Wood(v, -4, y - 31, c.W + 4, y - 24, wood, 1.4f, false, 1.5f);
        Craft.Wood(v, -4, y - 2, c.W + 4, y + 3, Vg.Darken(wood, 0.08f), 1, false, 1.2f);
        var rx = c.W * 0.13f;
        v.Circle(rx, y - 13, 12, Vg.Col(255, 252, 244), Ink(Vg.Col(200, 190, 190)), 1.4f);
        for (var i = 0; i < 4; i++)
            v.Arc(rx, y - 13, 8.6f, 8.6f, (i * MathF.PI / 2) + 0.5f, (i * MathF.PI / 2) + 1.1f, Vg.Col(232, 88, 84), 6);
        v.Circle(rx, y - 13, 5.4f, Vg.Mix(Vg.Col(30, 60, 110), Vg.Col(76, 158, 216), c.Day), Ink(Vg.Col(200, 190, 190)), 1.2f);
    }

    /// <summary>Palo mayor visto desde la cubierta: vela grande recogida en ondas, escala de cuerda y cofa.</summary>
    private static void Mast(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(180, 124, 82);
        var line = Ink(wood);
        var cloth = Vg.Col(254, 248, 232);
        var rope = Vg.Col(222, 196, 150);
        foreach (var s in new[] { -1, 1 })
        {
            for (var k = 0; k < 2; k++)
            {
                var o = k * 16;
                v.Line(s * (70 + o), -26, s * (4 + (k * 2)), -218, Ink(rope), 1.9f);
                v.Line(s * (70 + o), -26, s * (4 + (k * 2)), -218, rope, 1);
            }

            for (var k = 0; k < 11; k++)
            {
                var f = k / 11f;
                v.Line(s * (70 - (f * 66)), -26 - (f * 192), s * (86 - (f * 80)), -26 - (f * 192), rope, 1.1f);
            }
        }

        v.Rect(-6, -250, 6, 0, wood, line, 1.6f);
        v.Rect(1.6f, -250, 5.2f, -1, Vg.Darken(wood, 0.18f));
        for (var i = 0; i < 5; i++)
            v.Rect(-7, -30 - (i * 42), 7, -26 - (i * 42), Vg.Col(150, 150, 168), line, 1);

        var puff = 5 + (MathF.Sin(c.T * 0.9f) * 2);
        v.Fan(new Vector2(0, -140), new Vector2[] { new(-58, -196), new(58, -196), new(66 + puff, -150), new(62, -98), new(32, -92 + (puff * 0.6f)), new(0, -96), new(-32, -92 + (puff * 0.6f)), new(-62, -98), new(-66 - puff, -150) }, cloth, line, 1.8f);
        v.Fan(new Vector2(46, -146), new Vector2[] { new(40, -195), new(57, -195), new(65 + puff, -150), new(61, -99), new(44, -96) }, Vg.Col(170, 130, 130, 50));
        for (var i = -2; i <= 2; i++)
            v.Curve(i * 22, -194, i * (26 + (puff * 0.4f)), -146, i * 23, -96, Vg.Col(214, 200, 180), 1.1f);

        // Emblema de pompón en la vela.
        var red = Vg.Col(226, 92, 92);
        v.Circle(0, -140, 21, red);
        v.Circle(0, -140, 17.6f, cloth);
        v.Circle(0, -134, 8.6f, red);
        v.Curve(0, -141, 1, -148, 4, -151, red, 2);
        v.Circle(5, -153, 3.4f, red);
        foreach (var s in new[] { -1, 1 })
            v.Tri(s * 7.4f, -138, s * 2.6f, -141, s * 7.4f, -146, red);
        Craft.Wood(v, -64, -201, 64, -195, wood, 2, false, 1.4f);
        for (var i = -5; i <= 5; i++)
            v.Line(i * 11.4f, -202, i * 11.4f, -193, rope, 2);
        Craft.Wood(v, -17, -230, 17, -217, Vg.Lighten(wood, 0.08f), 2, true, 1.3f);
        Craft.Round(v, -19, -233, 19, -229, 1.4f, wood, line, 1.2f);
    }

    /// <summary>Timón de madera en su poste.</summary>
    private static void HelmWheel(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(186, 126, 80);
        Craft.Wood(v, -4.6f, -34, 4.6f, 0, Vg.Darken(wood, 0.1f), 1, true, 1.3f);
        Craft.Block(v, -10, -5, 10, 0, 1.4f, wood, 1.3f);
        var e = v.At(new Vector2(0, -42), MathF.Sin(c.T * 0.5f) * 0.4f);
        for (var i = 0; i < 8; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.PI / 4);
            e.Line(0, 0, k * 22, s * 22, Craft.L, 4.4f);
            e.Line(0, 0, k * 21.6f, s * 21.6f, wood, 2.6f);
            Craft.Knob(e, k * 22, s * 22, 2.2f, Vg.Lighten(wood, 0.1f));
        }

        e.Arc(0, 0, 14.6f, 14.6f, 0, MathF.Tau, Craft.L, 6);
        e.Arc(0, 0, 14.6f, 14.6f, 0, MathF.Tau, wood, 3.8f);
        e.Arc(0, 0, 15.6f, 15.6f, 3.4f, 5, Vg.Lighten(wood, 0.4f), 1);
        Craft.Knob(e, 0, 0, 4);
    }

    // ---------------- Gridania ----------------

    /// <summary>Tronco gigante que se pierde arriba, con hiedra, setas y una ventanita.</summary>
    private static void Giant(Ctx c, float x, float y, float half, int seed)
    {
        var v = Stand(c, x, y);
        var bark = Vg.Col(148, 110, 82);
        var line = Ink(bark);
        ReadOnlySpan<Vector2> p = [new(-half * 1.9f, 1), new(-half * 1.14f, -24), new(-half * 0.94f, -80), new(-half, -260), new(half, -260), new(half * 0.94f, -80), new(half * 1.14f, -24), new(half * 1.9f, 1), new(half * 0.7f, -2), new(0, 3), new(-half * 0.7f, -2)];
        v.Fan(new Vector2(0, -70), p, bark, line, 1.8f);
        v.Fan(new Vector2(half * 0.7f, -70), new Vector2[] { new(half * 0.34f, -260), new(half * 0.94f, -260), new(half * 0.88f, -80), new(half * 1.06f, -24), new(half * 1.7f, 0), new(half * 0.7f, -3), new(half * 0.4f, -80) }, Vg.Darken(bark, 0.18f));
        for (var i = 0; i < 9; i++)
        {
            var k = -0.8f + (i * 0.19f);
            var top = -250 + (Rnd(i, seed) * 90);
            v.Curve(k * half, top, (k + 0.14f) * half, (top - 40) / 2, k * half * 1.3f, -14 - (Rnd(i, seed + 3) * 30), Vg.WithAlpha(Vg.Darken(bark, 0.4f), 0.75f), 1.3f);
        }

        v.Curve(-half * 0.74f, -250, -half * 0.68f, -90, -half * 0.96f, -22, Vg.WithAlpha(Vg.Lighten(bark, 0.4f), 0.6f), 2);
        if (seed % 2 == 0)
            Pane(c, v, 0, -118, 12, 17, Vg.Col(206, 160, 112), true);
        else
            v.Ellipse(-half * 0.1f, -118, 5.4f, 8, Vg.Darken(bark, 0.5f), Vg.Darken(bark, 0.26f), 1.8f);

        // Hiedra en espiral y repisas de setas.
        for (var i = 0; i < 15; i++)
        {
            var k = i / 14f;
            var px = MathF.Sin((k * 7) + seed) * half * 0.9f;
            var py = -8 - (k * 190);
            v.At(new Vector2(px, py), i).Ellipse(3, 0, 4.2f, 2.8f, i % 2 == 0 ? Vg.Col(122, 188, 106) : Vg.Col(94, 164, 90), Vg.Col(58, 112, 70), 0.8f);
        }

        for (var i = 0; i < 2; i++)
        {
            var side = (seed + i) % 2 == 0 ? 1 : -1;
            v.Ellipse(side * half * 0.92f, -44 - (i * 14), 8, 3.2f, Vg.Col(240, 180, 110), Ink(Vg.Col(240, 180, 110)), 1.1f);
            v.Ellipse(side * half * 0.92f, -45 - (i * 14), 5.4f, 1.6f, Vg.Col(255, 220, 160));
        }

        for (var i = 0; i < 4; i++)
            v.Ellipse(half * (-1.4f + (i * 0.92f)), 0, half * 0.4f, 3, Vg.Col(120, 178, 96));
    }

    /// <summary>Techo de hojas en el borde de arriba.</summary>
    private static void Canopy(Ctx c, float h, uint leaf)
    {
        var n = (int)(c.W / 46) + 2;
        for (var i = 0; i < n; i++)
            Foliage(c.Vg, i * c.W / (n - 1), -10 + (Rnd(i, 211) * 8), h * 0.82f, Vg.Darken(leaf, 0.16f), i, c.T);
        for (var i = 0; i < n; i++)
            Foliage(c.Vg, (i - 0.5f) * c.W / (n - 1), -20 + (Rnd(i, 212) * 8), h * 0.8f, leaf, i + 5, c.T);
        for (var i = 0; i < 5; i++)
            Vine(c, c.W * (0.08f + (i * 0.215f)), h * 0.5f, 26 + (i % 2 * 16), i);
    }

    /// <summary>Puente colgante de cuerda y tablas, de lado a lado.</summary>
    private static void RopeBridge(Ctx c, float y, float sag)
    {
        var v = c.Vg;
        var wood = Vg.Col(190, 138, 92);
        var rope = Vg.Col(220, 192, 146);
        float Y(float k) => y - 14 + (4 * k * (1 - k) * sag) + (MathF.Sin((c.T * 0.9f) + (k * 5)) * 0.8f);
        var n = (int)(c.W / 9);
        for (var i = 0; i < n; i++)
        {
            var k = (i + 0.5f) / n;
            Craft.Block(v, (k * c.W) - 4.2f, Y(k), (k * c.W) + 4.2f, Y(k) + 5.4f, 0.8f, Vg.Darken(wood, Rnd(i, 7) * 0.16f), 1, false);
        }

        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < n; i++)
            {
                var (a, b) = (i / (float)n, (i + 1) / (float)n);
                v.Line(a * c.W, Y(a) - 17, b * c.W, Y(b) - 17, pass == 0 ? Ink(rope) : rope, pass == 0 ? 3.2f : 1.7f);
                if (pass == 1 && i % 3 == 0)
                    v.Line(a * c.W, Y(a) - 17, a * c.W, Y(a) + 1, rope, 1.2f);
            }
        }
    }

    private static void Rocks(Ctx c, float x, float y, float half)
    {
        var v = Stand(c, x, y);
        for (var i = 0; i < 6; i++)
        {
            var k = (i / 5f * 2) - 1;
            if (MathF.Abs(k) < 0.3f)
                continue;
            Orb(v, k * half, -2 + (i % 2 * 3), 11 + (Rnd(i, 3) * 5), 8 + (Rnd(i, 4) * 4), Vg.Col(160, 164, 160), 1.2f);
            v.Ellipse((k * half) - 2, -8, 7, 2.2f, Vg.Col(130, 182, 108, 230));
        }
    }

    /// <summary>Cascada que baja por un peñasco. Con <paramref name="half"/> = 0 el agua viene de más arriba de la escena y solo se ven rocas a los lados.</summary>
    private static void CragFall(Ctx c, float x, float top, float bottom, float w, float half)
    {
        var v = c.Vg;
        var rock = Vg.Col(166, 162, 156);
        var grass = Vg.Col(120, 186, 108);
        if (half > 0)
        {
            var h = bottom - top;
            v.Fan(new Vector2(x, bottom - (h * 0.4f)), Craft.Soft(new Vector2(x - half, bottom + 4), new(x - (half * 0.8f), bottom - (h * 0.5f)), new(x - (half * 0.54f), top + 5), new(x - (w * 0.4f), top - 5), new(x + (w * 0.5f), top - 4), new(x + (half * 0.6f), top + 8), new(x + (half * 0.86f), bottom - (h * 0.44f)), new(x + half, bottom + 4)), rock, Ink(rock), 1.4f);
            for (var i = 0; i < 10; i++)
            {
                var s = i % 2 == 0 ? -1 : 1;
                var k = Rnd(i, 491);
                Orb(v, x + (s * ((w * 0.62f) + (k * half * 0.3f))), top + 14 + (i * h / 12), 6 + (k * 3), 4.4f + (k * 2), Vg.Darken(rock, k * 0.1f), 0.9f);
            }

            foreach (var s in new[] { -1, 1 })
            {
                v.Ellipse(x + (s * half * 0.4f), top + 2, half * 0.28f, 5, grass, Ink(grass), 1);
                Foliage(v, x + (s * half * 0.5f), top - 5, 9, grass, s + 3, c.T);
            }
        }
        else
        {
            Craft.Round(v, x - (w * 0.98f), -10, x + (w * 0.98f), bottom, 5, Vg.Darken(rock, 0.12f), Ink(rock), 1.4f);
            for (var i = 0; i < 12; i++)
            {
                var s = i % 2 == 0 ? -1 : 1;
                var k = Rnd(i, 492);
                Orb(v, x + (s * ((w * 0.7f) + (k * 5))), 22 + (i / 2 * (bottom - 20) / 6), 9 + (k * 4), 15 + (k * 4), Vg.Darken(rock, k * 0.12f), 1.1f);
                if (k > 0.5f)
                    v.Ellipse(x + (s * ((w * 0.7f) + (k * 5))), 11 + (i / 2 * (bottom - 20) / 6), 7, 2.6f, grass);
            }
        }

        Waterfall(c, x, top, bottom, w);
        if (half > 0)
            Rocks(c, x, bottom + 2, half * 0.7f);
    }

    // ---------------- Ul'dah ----------------

    /// <summary>Arcos de herradura con columnas de mármol y farolillos.</summary>
    private static void Arches(Ctx c, float y, float h)
    {
        var v = c.Vg;
        var wall = Vg.Col(246, 214, 164);
        var line = Ink(wall);
        var step = c.W / 4;
        var r = (step / 2) - 12;
        v.Rect(-2, y - h - 26, c.W + 2, y - h + 4, wall, line, 1.4f);
        for (var i = 0; i <= 4; i++)
        {
            var x = i * step;

            // Enjutas: el trozo de muro entre arco y arco.
            v.Fan(new Vector2(x, y - h), new Vector2[] { new(x - (step / 2), y - h + 3), new(x + (step / 2), y - h + 3), new(x + (step / 2) - (r * 0.5f), y - h + 8), new(x + 18, y - h + 26), new(x + 11, y - h + 46), new(x - 11, y - h + 46), new(x - 18, y - h + 26), new(x - (step / 2) + (r * 0.5f), y - h + 8) }, wall);
            v.Curve(x + 11, y - h + 46, x + 14, y - h + 12, x + (step / 2), y - h + 3, line, 1.4f);
            v.Curve(x - 11, y - h + 46, x - 14, y - h + 12, x - (step / 2), y - h + 3, line, 1.4f);
            v.Curve(x + 7, y - h + 42, x + 9, y - h + 8, x + (step / 2), y - h - 1, Vg.Col(222, 128, 88), 2.2f);
            v.Curve(x - 7, y - h + 42, x - 9, y - h + 8, x - (step / 2), y - h - 1, Vg.Col(222, 128, 88), 2.2f);

            // Columna con basa y capitel.
            var stone = Vg.Col(252, 236, 210);
            v.Rect(x - 8, y - h + 44, x + 8, y, stone, line, 1.4f);
            v.Rect(x + 3, y - h + 44, x + 7.2f, y - 1, Vg.Darken(stone, 0.14f));
            v.Line(x - 4, y - h + 50, x - 4, y - 12, Vg.Lighten(stone, 0.7f), 1.6f);
            Craft.Block(v, x - 12, y - h + 40, x + 12, y - h + 47, 1.4f, Craft.Gold, 1.2f);
            Craft.Block(v, x - 10, y - h + 47, x + 10, y - h + 51, 1.2f, stone, 1.1f, false);
            Craft.Block(v, x - 12, y - 8, x + 12, y, 1.4f, stone, 1.2f, false);
        }

        // Friso de rombos.
        for (var x = 6f; x < c.W; x += 12)
        {
            var t = (int)(x / 12) % 2 == 0;
            v.Poly(new Vector2[] { new(x - 5, y - h - 14), new(x, y - h - 19), new(x + 5, y - h - 14), new(x, y - h - 9) }, t ? Vg.Col(76, 158, 178) : Craft.Gold, line, 0.8f);
        }

        Craft.Round(v, -3, y - h - 29, c.W + 3, y - h - 24, 1, Craft.Gold, line, 1.1f);
        Craft.Round(v, -3, y - h - 6, c.W + 3, y - h - 3, 1, Craft.Gold, line, 0.9f);
        for (var i = 0; i < 4; i++)
        {
            var x = (i + 0.5f) * step;
            v.Line(x, y - h + 3, x, y - h + 26, line, 1.1f);
            Lantern(c, x, y - h + 38, i % 2 == 0 ? Vg.Col(255, 186, 92) : Vg.Col(120, 200, 210));
        }
    }

    /// <summary>Alfombra de bazar con cojines, monedas, frutas y especias.</summary>
    private static void Bazaar(Ctx c, float x, float y, float half)
    {
        var v = Stand(c, x, y);
        var red = Vg.Col(206, 66, 74);
        v.Poly(new Vector2[] { new(-half, -7), new(half, -7), new(half + 10, 8), new(-half - 10, 8) }, red, Ink(red), 1.5f);
        v.Outline(new Vector2[] { new(-half + 4, -5), new(half - 4, -5), new(half + 3, 6), new(-half - 3, 6) }, Craft.Gold, 1.6f);
        for (var i = -6; i <= 6; i++)
            v.Poly(new Vector2[] { new((i * half * 0.14f) - 5, 0.4f), new(i * half * 0.14f, -2.6f), new((i * half * 0.14f) + 5, 0.4f), new(i * half * 0.14f, 3.4f) }, i % 2 == 0 ? Craft.Gold : Vg.Col(76, 158, 178));
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 6; i++)
                v.Line(s * (half + 1 + (i * 1.8f)), -6 + (i * 2.6f), s * (half + 6 + (i * 1.8f)), -5.6f + (i * 2.6f), Craft.Gold, 1.3f);
        }

        // Montón de monedas y joyas.
        for (var i = 0; i < 16; i++)
        {
            var row = i < 7 ? 0 : i < 12 ? 1 : 2;
            var n = row == 0 ? i : row == 1 ? i - 7 : i - 12;
            v.Ellipse((-half * 0.5f) - 21 + (row * 4) + (n * 7), -5 - (row * 4.4f), 5, 2.9f, Craft.Gold, Ink(Craft.Gold), 0.9f);
            v.Ellipse((-half * 0.5f) - 21.6f + (row * 4) + (n * 7), -5.6f - (row * 4.4f), 2.6f, 1.2f, Vg.Lighten(Craft.Gold, 0.6f));
        }

        ItemPainter.Gem(v, (-half * 0.5f) - 4, -17, 4, Vg.Col(232, 84, 120));
        ItemPainter.Gem(v, (-half * 0.5f) + 12, -13, 3.4f, Vg.Col(90, 190, 220));

        // Cesto de fruta.
        Span<uint> fruit = [Vg.Col(236, 92, 80), Vg.Col(250, 180, 80), Vg.Col(170, 206, 96), Vg.Col(176, 96, 170)];
        for (var i = 0; i < 7; i++)
            Orb(v, (half * 0.5f) - 15 + (i % 4 * 10) + (i / 4 * 5), -14 - (i / 4 * 6.6f), 5.2f, 5, fruit[i % 4], 1);
        var straw = Vg.Col(222, 172, 110);
        v.Poly(new Vector2[] { new((half * 0.5f) - 22, -13), new((half * 0.5f) + 22, -13), new((half * 0.5f) + 16, 1), new((half * 0.5f) - 16, 1) }, straw, Ink(straw), 1.3f);
        for (var i = 0; i < 6; i++)
            v.Line((half * 0.5f) - 18 + (i * 7), -12, (half * 0.5f) - 14 + (i * 5.6f), 0, Vg.Darken(straw, 0.24f), 1);
        v.Line((half * 0.5f) - 20, -7, (half * 0.5f) + 20, -7, Vg.Darken(straw, 0.24f), 1);

        // Cuencos de especias.
        for (var i = 0; i < 3; i++)
        {
            var bx = -14 + (i * 15f);
            var col = i switch { 0 => Vg.Col(240, 140, 60), 1 => Vg.Col(246, 206, 80), _ => Vg.Col(196, 82, 60) };
            v.Tri(bx - 6, -6, bx + 6, -6, bx, -14, col, Ink(col), 1);
            v.Fan(new Vector2(bx, -4), new Vector2[] { new(bx - 7, -6.4f), new(bx + 7, -6.4f), new(bx + 4, -0.6f), new(bx - 4, -0.6f) }, Vg.Col(250, 236, 214), Ink(Vg.Col(220, 190, 160)), 1);
        }
    }

    // ---------------- Ishgard ----------------

    /// <summary>La catedral: tres agujas, contrafuertes, rosetón que brilla y portal ojival.</summary>
    private static void Cathedral(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var stone = Vg.Col(196, 200, 220);
        var line = Ink(stone);
        var roof = Vg.Col(84, 102, 156);
        var snow = Vg.Col(250, 252, 255);

        void Spire(float sx, float w, float bottom, float top, float cone)
        {
            v.Rect(sx - w, -top, sx + w, -bottom, stone, line, 1.4f);
            v.Rect(sx + (w * 0.4f), -top, sx + w - 0.7f, -bottom, Vg.WithAlpha(Vg.Darken(stone, 0.24f), 0.55f));
            Pane(c, v, sx, -bottom - ((top - bottom) * 0.3f), w * 0.7f, (top - bottom) * 0.4f, Vg.Lighten(stone, 0.3f), true, false);
            v.Tri(sx - w - 3.4f, -top, sx + w + 3.4f, -top, sx, -top - cone, roof, line, 1.4f);
            v.Tri(sx + 0.6f, -top - 0.6f, sx + w + 2, -top - 0.6f, sx, -top - cone + 2, Vg.Darken(roof, 0.2f));
            v.Fan(new Vector2(sx, -top - (cone * 0.8f)), new Vector2[] { new(sx, -top - cone - 1), new(sx + (w * 0.44f), -top - (cone * 0.6f)), new(sx, -top - (cone * 0.68f)), new(sx - (w * 0.5f), -top - (cone * 0.56f)) }, snow);
            foreach (var s in new[] { -1, 1 })
                v.Tri(sx + (s * w) - 2.4f, -top, sx + (s * w) + 2.4f, -top, sx + (s * w), -top - 12, stone, line, 1);
            v.Line(sx, -top - cone, sx, -top - cone - 8, Ink(Craft.Gold), 2.4f);
            v.Line(sx, -top - cone, sx, -top - cone - 8, Craft.Gold, 1.2f);
            v.Star(sx, -top - cone - 9, 3.6f, Craft.Gold);
        }

        // Arbotantes.
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 50, -84, s * 66, -80, s * 70, -46, line, 6.4f);
            v.Curve(s * 50, -84, s * 66, -80, s * 70, -46, stone, 4.2f);
            Craft.Block(v, (s * 71) - 5, -50, (s * 71) + 5, 0, 1, stone, 1.3f, false);
            v.Tri((s * 71) - 6, -50, (s * 71) + 6, -50, s * 71, -64, roof, line, 1.1f);
            v.Tri((s * 71) - 3, -57, (s * 71) + 3, -57, s * 71, -64.6f, snow);
        }

        Spire(0, 12, 110, 176, 46);
        v.Rect(-52, -112, 52, 0, stone, line, 1.7f);
        for (var i = 0; i < 26; i++)
        {
            var (bx, by) = (-49 + (Rnd(i, 221) * 88), -106 + (Rnd(i, 222) * 100));
            Craft.Round(v, bx, by, bx + 9, by + 4, 0.8f, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(stone, 0.1f) : Vg.Lighten(stone, 0.34f), 0.75f));
        }

        v.Tri(-30, -110, 30, -110, 0, -142, stone, line, 1.5f);
        v.Curve(-30, -111, -16, -128, 0, -143, snow, 3);
        v.Curve(30, -111, 16, -128, 0, -143, snow, 3);
        Spire(-42, 10, 0, 138, 38);
        Spire(42, 10, 0, 138, 38);
        Craft.Round(v, -54, -56, 54, -52, 0.8f, Vg.Lighten(stone, 0.2f), line, 1.1f);

        // Rosetón.
        var glow = 0.75f + (0.25f * MathF.Sin(c.T * 1.2f));
        v.Circle(0, -86, 18, Vg.Lighten(stone, 0.26f), line, 1.5f);
        for (var i = 0; i < 8; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.PI / 4);
            v.Circle(k * 10, -86 + (s * 10), 4.6f, Vg.Mix(Vg.Hsv((0.55f + (i * 0.09f)) % 1, 0.45f, 0.95f), Craft.White, 0.2f * glow), line, 1);
        }

        v.Circle(0, -86, 5.6f, Vg.Col(255, 230, 150), line, 1.1f);
        v.Star(0, -86, 4, Craft.White, c.T * 0.2f);
        Shine(v, 0, -86, 9, Vg.Col(170, 200, 255));

        // Portal.
        foreach (var (r, col) in new[] { (17f, Vg.Lighten(stone, 0.26f)), (13.6f, Vg.Darken(stone, 0.1f)), (10.6f, Vg.Col(118, 84, 92)) })
        {
            v.Fan(new Vector2(0, -20), new Vector2[] { new(-r, 0), new(-r, -22), new(-r * 0.7f, -33), new(0, -30 - r), new(r * 0.7f, -33), new(r, -22), new(r, 0) }, col, line, 1.1f);
        }

        v.Line(0, -39, 0, 0, line, 1.2f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Line(s * 2, -12, s * 9, -12, Craft.Gold, 1.3f);
            v.Line(s * 2, -26, s * 9, -26, Craft.Gold, 1.3f);
            Craft.Knob(v, s * 2.6f, -18, 1.2f);
            Pane(c, v, s * 27, -12, 9, 32, Vg.Lighten(stone, 0.3f), true);
        }

        for (var i = 0; i < 3; i++)
            Craft.Round(v, -22 - (i * 5), -1 + (i * 2.6f), 22 + (i * 5), 2 + (i * 2.6f), 0.8f, Vg.Lighten(stone, 0.3f), line, 1);
        for (var i = 0; i < 10; i++)
            v.Ellipse(-46 + (i * 10.2f), -112, 6, 2.6f, snow);
    }

    /// <summary>Arco de piedra de la calle, con estandarte y nieve encima.</summary>
    private static void SnowArch(Ctx c, float x, float y, float r, float h)
    {
        var v = Stand(c, x, y);
        var stone = Vg.Col(196, 200, 220);
        var line = Ink(stone);
        var t = 13f;
        var sy = -h + r + 6;
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse((s * r) + 2, 1, 16, 3, Vg.Col(50, 60, 110, 60));
            Craft.Block(v, (s * r) - 8, sy, (s * r) + 8, 0, 1, stone, 1.5f, false);
            for (var i = 0; i < 7; i++)
                v.Line((s * r) - 7, sy + ((i + 0.5f) * -sy / 7), (s * r) + 6, sy + ((i + 0.5f) * -sy / 7), Vg.WithAlpha(line, 0.45f), 1);
            Craft.Block(v, (s * r) - 11, sy - 3, (s * r) + 11, sy + 4, 1.4f, Vg.Lighten(stone, 0.2f), 1.3f);
            Craft.Block(v, (s * r) - 11, -9, (s * r) + 11, 0, 1.4f, Vg.Lighten(stone, 0.1f), 1.3f);
            v.Ellipse(s * r, -9.4f, 11, 2.6f, Vg.Col(252, 254, 255));
        }

        v.Arc(0, sy, r, r, MathF.PI, MathF.Tau, line, t + 3);
        v.Arc(0, sy, r, r, MathF.PI, MathF.Tau, stone, t);
        v.Arc(0, sy, r - (t * 0.3f), r - (t * 0.3f), MathF.PI, MathF.Tau, Vg.Darken(stone, 0.13f), t * 0.34f);
        for (var i = 1; i < 11; i++)
        {
            var (s, k) = MathF.SinCos(MathF.PI + (i * MathF.PI / 11));
            v.Line(k * (r - (t / 2)), sy + (s * (r - (t / 2))), k * (r + (t / 2)), sy + (s * (r + (t / 2))), Vg.WithAlpha(line, 0.6f), 1.1f);
        }

        v.Arc(0, sy, r + (t * 0.5f), r + (t * 0.5f), MathF.PI * 1.16f, MathF.PI * 1.84f, Vg.Col(200, 214, 240), 5);
        v.Arc(0, sy, r + (t * 0.5f) + 1, r + (t * 0.5f) + 1, MathF.PI * 1.17f, MathF.PI * 1.83f, Vg.Col(253, 254, 255), 4);
        Craft.Block(v, -8, sy - r - 10, 8, sy - r + 8, 1.6f, Vg.Lighten(stone, 0.22f), 1.4f);
        v.Star(0, sy - r - 1, 5, Craft.Gold);
        var p = v.At(new Vector2(0, sy - r + 8));
        Craft.Rod(p, 9, 1, Craft.Gold);
        Craft.Pennant(p, 8, 2, 27, 7, Vg.Col(84, 112, 190), Craft.Gold, MathF.Sin((c.T * 1.3f) + x) * 1.4f);
        p.Star(0, 14, 4.4f, Craft.Linen);
    }

    // ---------------- Crystarium ----------------

    /// <summary>La torre de cristal: agujas facetadas que laten con luz.</summary>
    private static void CrystalTower(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var glow = 0.5f + (0.5f * MathF.Sin(c.T));
        var col = Vg.Hsv(0.58f, 0.34f, 0.94f);
        v.Ellipse(0, -110, 74, 130, Vg.Col(190, 220, 255, (int)(20 + (18 * glow))));
        v.Ellipse(0, -110, 52, 120, Vg.Col(210, 232, 255, (int)(24 + (20 * glow))));
        foreach (var (ox, r, h, turn) in new[] { (-34f, 9f, 96f, -0.12f), (34f, 9f, 88f, 0.13f), (-22f, 11f, 146f, -0.06f), (22f, 11f, 138f, 0.06f) })
            Gem(v.At(new Vector2(ox, 0), turn), r, h, Vg.Hsv(0.6f + (ox * 0.0008f), 0.32f, 0.92f));
        Gem(v, 21, 230, Vg.Mix(col, Craft.White, 0.12f * glow));

        // Anillos dorados y vetas de luz que suben.
        foreach (var (yy, r) in new[] { (-60f, 28f), (-128f, 25f) })
        {
            v.Arc(0, yy, r, 6, 0.05f, MathF.PI - 0.05f, Ink(Craft.Gold), 4.6f);
            v.Arc(0, yy, r, 6, 0.05f, MathF.PI - 0.05f, Craft.Gold, 2.6f);
            Craft.Knob(v, 0, yy + 6, 3.4f, Vg.Col(140, 214, 255));
        }

        for (var i = 0; i < 6; i++)
        {
            var k = ((c.T * 0.16f) + (i / 6f)) % 1;
            v.Star(MathF.Sin((i * 2.3f) + (c.T * 0.5f)) * (30 - (k * 18)), -16 - (k * 210), 4 * MathF.Sin(k * MathF.PI), Vg.Col(255, 255, 255, 230), i);
        }

        Shine(v, 0, -200, 9, Vg.Col(180, 220, 255));
        Shine(v, 0, -96, 7, Vg.Col(180, 220, 255));
        var stone = Vg.Col(232, 224, 244);
        for (var i = 0; i < 3; i++)
            Craft.Block(v, -56 + (i * 7), -5 - (i * 5), 56 - (i * 7), -(i * 5), 1.2f, Vg.Darken(stone, i * 0.03f), 1.3f, false);
    }

    /// <summary>Farola con un cristal flotando en su aro.</summary>
    private static void CrystalLamp(Ctx c, float x, float y, float hue)
    {
        var v = Stand(c, x, y);
        var metal = Vg.Col(172, 152, 208);
        v.Ellipse(1, 0.6f, 13, 2.8f, Vg.Col(50, 40, 90, 70));
        Craft.Block(v, -9, -6, 9, 0, 1.6f, metal, 1.2f);
        v.Rect(-2.4f, -62, 2.4f, -6, metal, Ink(metal), 1.2f);
        v.Line(-0.8f, -60, -0.8f, -8, Vg.Lighten(metal, 0.5f), 1);
        Craft.Knob(v, 0, -34, 3.6f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(0, -60, s * 26, -68, s * 19, -108, Ink(metal), 4.4f);
            v.Curve(0, -60, s * 26, -68, s * 19, -108, metal, 2.6f);
            Craft.Knob(v, s * 19, -109, 2.4f);
        }

        var bob = MathF.Sin((c.T * 1.4f) + x) * 2.4f;
        var col = Vg.Hsv(hue, 0.36f, 1);
        v.Ellipse(0, -92 + bob, 22, 28, Vg.WithAlpha(col, 0.16f));
        var g = v.At(new Vector2(0, -92 + bob));
        g.Poly(new Vector2[] { new(0, -27), new(14, -5), new(0, 24), new(-14, -5) }, col, Ink(Vg.Col(110, 120, 200)), 1.4f);
        g.Tri(0, -26, -13, -5, -3, -4, Vg.Lighten(col, 0.6f));
        g.Tri(0, -26, 13, -5, -3, -4, Vg.Lighten(col, 0.2f));
        g.Tri(0, 23, -13, -4.4f, -3, -4, Vg.Lighten(col, 0.24f));
        g.Tri(0, 23, 13, -4.4f, -3, -4, Vg.Darken(col, 0.14f));
        g.Line(-8, -7, -2, -18, Craft.White, 1.4f);
        c.Light(x, y - 92 + bob, 6, col);
    }

    // ---------------- Sharlayan ----------------

    /// <summary>El foro: escalinata, columnata y gran cúpula.</summary>
    private static void Forum(Ctx c, float x, float y, uint marble, uint dome)
    {
        var v = Stand(c, x, y);
        var line = Ink(Vg.Darken(marble, 0.16f));
        var dl = Ink(dome);

        // Cúpula con nervios y linterna.
        Craft.Block(v, -46, -118, 46, -102, 1.4f, marble, 1.4f, false);
        for (var i = -4; i <= 4; i++)
            Pane(c, v, i * 9.6f, -104, 4.4f, 10, Vg.Darken(marble, 0.08f), true, false);
        Span<Vector2> p = stackalloc Vector2[13];
        for (var i = 0; i < 13; i++)
        {
            var (s, k) = MathF.SinCos(MathF.PI + (i * MathF.PI / 12));
            p[i] = new Vector2(k * 45, -118 + (s * 38));
        }

        v.Poly(p, dome, dl, 1.6f);
        for (var i = 0; i < 6; i++)
            p[i] = new Vector2(12 + (i * 6.2f), -119 - (MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((12 + (i * 6.2f)) / 44, 2))) * 36));
        v.Fan(new Vector2(26, -124), new Vector2[] { p[0], p[1], p[2], p[3], p[4], p[5], new(43, -119), new(14, -119) }, Vg.Darken(dome, 0.15f));
        for (var i = -3; i <= 3; i++)
            v.Curve(i * 12.6f, -118, i * 12, -146, 0, -155.6f, Vg.WithAlpha(dl, 0.7f), 1.1f);
        v.Curve(-38, -126, -32, -145, -14, -152, Vg.Lighten(dome, 0.6f), 2.4f);
        Craft.Block(v, -6, -168, 6, -155, 1, marble, 1.2f, false);
        Pane(c, v, 0, -157, 5, 7, Vg.Darken(marble, 0.08f), true, false);
        v.Fan(new Vector2(0, -171), new Vector2[] { new(-8, -167.6f), new(-4, -174), new(0, -177), new(4, -174), new(8, -167.6f) }, dome, dl, 1.2f);
        Craft.Knob(v, 0, -179, 2.4f);

        // Cuerpo con columnas.
        v.Rect(-74, -86, 74, -8, Vg.Darken(marble, 0.13f), line, 1.4f);
        for (var i = -3; i < 3; i++)
            Pane(c, v, (i + 0.5f) * 22, -22, 10, 40, marble, true);
        Doorway(c, v, 0, -8, 13, 44, Vg.Col(128, 92, 80), marble);
        for (var i = -3; i <= 3; i++)
        {
            var cx = i * 22.4f;
            v.Rect(cx - 5, -82, cx + 5, -12, marble, line, 1.3f);
            v.Rect(cx + 1.6f, -82, cx + 4.4f, -12, Vg.Darken(marble, 0.1f));
            v.Line(cx - 2.4f, -80, cx - 2.4f, -14, Vg.Darken(marble, 0.14f), 0.9f);
            Craft.Round(v, cx - 7, -86, cx + 7, -81, 1.4f, marble, line, 1.1f);
            Craft.Round(v, cx - 7, -13, cx + 7, -8, 1.4f, marble, line, 1.1f);
        }

        Craft.Block(v, -78, -103, 78, -85, 1.2f, marble, 1.5f, false);
        for (var i = 0; i < 20; i++)
            v.Rect(-74 + (i * 7.6f), -97, -70 + (i * 7.6f), -91, Vg.Darken(marble, 0.13f));
        v.Tri(-32, -103, 32, -103, 0, -118, marble, line, 1.4f);
        v.Star(0, -108, 4.4f, Craft.Gold);
        for (var i = 0; i < 4; i++)
            Craft.Round(v, -80 - (i * 6), -9 + (i * 3.4f), 80 + (i * 6), -5 + (i * 3.4f), 0.8f, Vg.Darken(marble, i * 0.03f), line, 1.1f);
    }

    /// <summary>Balaustrada de mármol.</summary>
    private static void Balustrade(Ctx c, float y, uint marble)
    {
        var v = c.Vg;
        var line = Ink(Vg.Darken(marble, 0.16f));
        var gap = c.W * 0.5f;
        for (var x = 5f; x < c.W; x += 11)
        {
            if (MathF.Abs(x - gap) < 40)
                continue;
            v.Ellipse(x, y - 8, 3.6f, 6, marble, line, 1);
            v.Rect(x - 1.7f, y - 17, x + 1.7f, y - 12, marble, line, 0.9f);
        }

        foreach (var (a, b) in new[] { (-4f, gap - 42), (gap + 42, c.W + 4) })
        {
            Craft.Round(v, a, y - 21, b, y - 16, 1.2f, marble, line, 1.2f);
            Craft.Round(v, a, y - 3, b, y + 2, 1.2f, Vg.Darken(marble, 0.06f), line, 1.1f);
        }

        foreach (var s in new[] { -1, 1 })
        {
            Craft.Block(v, gap + (s * 42) - 7, y - 26, gap + (s * 42) + 7, y + 2, 1.4f, marble, 1.3f);
            Orb(v, gap + (s * 42), y - 32, 6, 6, marble, 1.2f, line);
        }
    }

    // ---------------- Tuliyollal ----------------

    /// <summary>Pirámide escalonada de piedra dorada con grecas, escalera y templo arriba.</summary>
    private static void Ziggurat(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y, s);
        var gold = Vg.Col(246, 206, 112);
        var line = Ink(gold);
        for (var i = 0; i < 5; i++)
        {
            var half = 66 - (i * 11.4f);
            var (y0, y1) = (-(i + 1) * 25f, -i * 25f);
            v.Poly(new Vector2[] { new(-half, y1), new(half, y1), new(half - 4, y0), new(-half + 4, y0) }, gold, line, 1.6f);
            v.Poly(new Vector2[] { new(half * 0.6f, y1), new(half - 0.8f, y1), new(half - 4.8f, y0), new(half * 0.58f, y0) }, Vg.Darken(gold, 0.13f));
            Craft.Round(v, -half - 1, y0 - 3, half + 1, y0 + 2.6f, 1, Vg.Lighten(gold, 0.26f), line, 1.2f);
            var n = Math.Max(2, (int)(half / 9));
            for (var k = -n; k <= n; k++)
            {
                var gx = k * (half - 6) / n;
                if (MathF.Abs(gx) < 13)
                    continue;
                var col = (k + i) % 2 == 0 ? Vg.Col(72, 182, 176) : Vg.Col(232, 112, 84);
                v.Outline(new Vector2[] { new(gx - 3, y1 - 6), new(gx - 3, y1 - 15), new(gx + 3, y1 - 15), new(gx + 3, y1 - 9), new(gx, y1 - 9) }, col, 1.7f, false);
            }
        }

        // Escalera central.
        v.Poly(new Vector2[] { new(-14, 0), new(14, 0), new(9, -125), new(-9, -125) }, Vg.Darken(gold, 0.09f), line, 1.3f);
        for (var i = 1; i < 21; i++)
        {
            var k = i / 21f;
            v.Line(-13 + (k * 5), -125 * k, 13 - (k * 5), -125 * k, i % 2 == 0 ? Vg.Lighten(gold, 0.4f) : Vg.Darken(gold, 0.3f), 1.1f);
        }

        foreach (var k in new[] { -1, 1 })
            v.Line(k * 14.6f, 0, k * 9.6f, -125, Vg.Lighten(gold, 0.36f), 2.4f);

        // Templo con techo de teja y sol.
        Craft.Block(v, -15, -146, 15, -125, 1, gold, 1.4f, false);
        v.Rect(-5, -142, 5, -125, Vg.Mix(Vg.Col(120, 80, 70), Warm, 0.3f + (0.6f * c.Night)), line, 1.1f);
        foreach (var k in new[] { -10, 10 })
            v.Rect(k - 1.8f, -145, k + 1.8f, -125, Vg.Col(232, 112, 84), line, 0.9f);
        Craft.Round(v, -20, -152, 20, -145, 1.4f, Vg.Col(72, 182, 176), line, 1.4f);
        v.Circle(0, -160, 7, Craft.Gold, line, 1.4f);
        for (var i = 0; i < 9; i++)
        {
            var (sn, cs) = MathF.SinCos(MathF.PI + ((i + 0.5f) * MathF.PI / 9));
            v.Line(cs * 9, -160 + (sn * 9), cs * 14, -160 + (sn * 14), Craft.Gold, 2);
        }

        v.Circle(-1.4f, -161.4f, 3, Vg.Lighten(Craft.Gold, 0.6f));
        Shine(v, 0, -160, 5, Vg.Col(255, 220, 120));
        Shine(v, 0, -134, 3.6f, Warm);
    }

    /// <summary>Canoa con fruta y un farolillo, que pasa por el canal.</summary>
    private static void Canoe(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y + (MathF.Sin(c.T * 1.4f) * 1));
        var wood = Vg.Col(196, 126, 78);
        var line = Ink(wood);
        Span<uint> fruit = [Vg.Col(250, 190, 80), Vg.Col(236, 100, 84), Vg.Col(160, 206, 96)];
        for (var i = 0; i < 6; i++)
            Orb(v, -13 + (i * 5.4f), -4 - (i % 2 * 3), 3.8f, 3.6f, fruit[i % 3], 0.9f);
        v.Curve(22, -2, 26, -16, 20, -21, line, 1.8f);
        Craft.Knob(v, 19, -17, 3, Vg.Col(255, 214, 120));
        Shine(v, 19, -17, 3, Warm);
        v.Fan(new Vector2(0, 3), new Vector2[] { new(-35, -8), new(-24, -1), new(24, -1), new(35, -8), new(26, 8), new(-26, 8) }, wood, line, 1.4f);
        v.Curve(-32, -5, 0, 4, 32, -5, Vg.Lighten(wood, 0.36f), 1.7f);
        for (var i = -3; i <= 3; i++)
            v.Tri((i * 7) - 3, 3, (i * 7) + 3, 3, i * 7, 6.6f, i % 2 == 0 ? Vg.Col(72, 182, 176) : Craft.Gold);
        for (var i = 0; i < 4; i++)
            v.Line(-34 + (i * 18), 9, -23 + (i * 18), 9, Vg.Col(255, 255, 255, 190), 1.5f);
    }

    /// <summary>Hoguera de campamento con piedras y un tronco para sentarse.</summary>
    private static void Campfire(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 0, 58, 13, Vg.Col(255, 170, 90, 34));
        v.Ellipse(0, 0, 36, 8, Vg.Col(255, 190, 110, 48));
        for (var i = 0; i < 9; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 9);
            if (s <= 0)
                Orb(v, k * 13, s * 3.4f, 4, 3, Vg.Col(120, 116, 136), 1);
        }

        foreach (var (a, b) in new[] { (-9f, 8f), (9f, -8f) })
        {
            v.Line(a, 0, b, -7, Ink(Vg.Col(130, 84, 62)), 5.4f);
            v.Line(a, 0, b, -7, Vg.Col(140, 92, 66), 3.4f);
        }

        Craft.Flame(v, 0, -2, 9, 25, c.T);
        Craft.Flame(v, -6, -1, 4.6f, 13, c.T, 2);
        Craft.Flame(v, 6, -1, 4.6f, 14, c.T, 4);
        for (var i = 0; i < 9; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 9);
            if (s > 0)
                Orb(v, k * 13, s * 3.4f, 4.4f, 3.4f, Vg.Col(136, 130, 146), 1);
        }

        for (var i = 0; i < 5; i++)
        {
            var k = ((c.T * 0.35f) + (i * 0.2f)) % 1;
            v.Circle(MathF.Sin((c.T * 1.3f) + (i * 2)) * 8, -18 - (k * 44), 1.1f * (1 - k) + 0.3f, Vg.Col(255, 200, 110, (int)(255 * (1 - k))));
        }

        c.Light(x, y - 10, 12, Vg.Col(255, 160, 80));
        var l = v.At(new Vector2(40, 3), 0.04f);
        var wood = Vg.Col(128, 92, 78);
        Craft.Round(l, -17, -8, 15, 2, 4.6f, wood, Ink(wood), 1.4f);
        l.Line(-12, -4, 8, -4.4f, Vg.Darken(wood, 0.3f), 1);
        l.Line(-6, -1, 11, -1.4f, Vg.Darken(wood, 0.3f), 1);
        l.Ellipse(15, -3, 3.4f, 5, Vg.Col(206, 162, 120), Ink(wood), 1.2f);
        l.Ellipse(15, -3, 1.6f, 2.6f, 0, Vg.Darken(wood, 0.1f), 0.8f);
    }
}
