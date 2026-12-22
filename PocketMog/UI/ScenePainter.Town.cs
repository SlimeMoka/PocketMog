using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Casas, torres, barcos, puestos, farolas y cacharros de los fondos de fuera.</summary>
public static partial class ScenePainter
{
    /// <summary>Una luz de noche en coordenadas del pincel.</summary>
    private static void Shine(Vg v, float x, float y, float r, uint col) => AddLight(v.P(x, y), r * v.Scale, col);

    private static readonly uint Warm = Vg.Col(255, 210, 120);

    /// <summary>Ventanita de un edificio: cristal que se enciende de noche, marco, cruceta y alféizar.</summary>
    private static void Pane(Ctx c, Vg v, float x, float y, float w, float h, uint frame, bool arch = false, bool sill = true)
    {
        var glass = Vg.Mix(Vg.Col(126, 170, 206), Vg.Col(255, 214, 124), c.Night);
        var line = Ink(frame);
        var (x0, x1) = (x - (w / 2), x + (w / 2));
        if (arch)
        {
            v.Ellipse(x, y - h + (w / 2), (w / 2) + 1.2f, (w / 2) + 1.4f, frame, line, 1);
            v.Rect(x0 - 1.2f, y - h + (w / 2), x1 + 1.2f, y, frame);
            v.Line(x0 - 1.2f, y - h + (w / 2), x0 - 1.2f, y, line, 1);
            v.Line(x1 + 1.2f, y - h + (w / 2), x1 + 1.2f, y, line, 1);
            v.Ellipse(x, y - h + (w / 2), w / 2, w / 2, glass);
            v.Rect(x0, y - h + (w / 2), x1, y, glass);
        }
        else
        {
            v.Rect(x0 - 1.4f, y - h - 1.4f, x1 + 1.4f, y + 1, frame, line, 1);
            v.Rect(x0, y - h, x1, y, glass);
        }

        v.Tri(x0 + 0.5f, y - (h * 0.2f), x0 + 0.5f, y - (h * 0.72f), x0 + (w * 0.6f), y - (h * 0.72f), Vg.WithAlpha(Craft.White, 0.3f));
        v.Line(x, y - h, x, y, frame, 1.1f);
        v.Line(x0, y - (h * 0.5f), x1, y - (h * 0.5f), frame, 1.1f);
        if (sill)
            Craft.Round(v, x0 - 2.6f, y, x1 + 2.6f, y + 2.2f, 0.7f, Vg.Lighten(frame, 0.12f), line, 0.9f);
        Shine(v, x, y - (h * 0.5f), MathF.Min(w, h) * 0.34f, Warm);
    }

    /// <summary>Jardinera con flores bajo una ventana.</summary>
    private static void FlowerBox(Vg v, float x, float y, float w, uint box, int seed)
    {
        var n = Math.Max(3, (int)(w / 3));
        for (var i = 0; i < n; i++)
        {
            var fx = x - (w / 2) + ((i + 0.5f) * w / n);
            v.Circle(fx, y - 1.4f, 2, Vg.Col(106, 172, 96));
        }

        for (var i = 0; i < n; i++)
        {
            var fx = x - (w / 2) + ((i + 0.5f) * w / n);
            v.Circle(fx, y - 2.6f - (i % 2 * 1.3f), 1.5f, ((i + seed) % 3) switch { 0 => Vg.Col(246, 110, 130), 1 => Vg.Col(255, 220, 110), _ => Vg.Col(250, 246, 255) });
        }

        Craft.Round(v, x - (w / 2) - 1, y, x + (w / 2) + 1, y + 3.6f, 0.8f, box, Ink(box), 0.9f);
    }

    /// <summary>Puerta redonda de madera con bisagras, tirador y ventanuco.</summary>
    private static void Doorway(Ctx c, Vg v, float x, float y, float w, float h, uint col, uint frame)
    {
        var line = Ink(col);
        var r = w / 2;
        v.Ellipse(x, y - h + r, r + 2.2f, r + 2.4f, frame, line, 1.1f);
        v.Rect(x - r - 2.2f, y - h + r, x + r + 2.2f, y, frame);
        v.Line(x - r - 2.2f, y - h + r, x - r - 2.2f, y, line, 1.1f);
        v.Line(x + r + 2.2f, y - h + r, x + r + 2.2f, y, line, 1.1f);
        v.Ellipse(x, y - h + r, r, r, col, line, 0.9f);
        v.Rect(x - r, y - h + r, x + r, y, col);
        for (var i = -1; i <= 1; i++)
            v.Line(x + (i * r * 0.5f), y - h + (MathF.Abs(i) * r * 0.2f) + 1, x + (i * r * 0.5f), y - 0.5f, Vg.Darken(col, 0.22f), 0.9f);
        v.Line(x - r, y - (h * 0.24f), x + (r * 0.3f), y - (h * 0.24f), Vg.Col(84, 74, 84), 1.2f);
        v.Line(x - r, y - (h * 0.62f), x + (r * 0.3f), y - (h * 0.62f), Vg.Col(84, 74, 84), 1.2f);
        v.Circle(x, y - h + (r * 1.05f), r * 0.34f, Vg.Mix(Vg.Col(150, 196, 222), Warm, c.Night), line, 0.9f);
        Craft.Knob(v, x + (r * 0.62f), y - (h * 0.4f), MathF.Max(0.9f, r * 0.16f));
        Craft.Round(v, x - r - 4, y - 1, x + r + 4, y + 2, 0.8f, Vg.Col(190, 184, 178), line, 0.9f);
    }

    /// <summary>Humo de chimenea que se deshace.</summary>
    internal static void Smoke(Vg v, float x, float y, float t, float k = 1)
    {
        for (var i = 0; i < 4; i++)
        {
            var f = ((t * 0.16f) + (i * 0.25f)) % 1;
            v.Circle(x + (MathF.Sin((f * 5) + i) * 3 * k) + (f * 7 * k), y - (f * 26 * k), (1.6f + (f * 4.4f)) * k, Vg.Col(250, 250, 255, (int)(150 * (1 - f) * MathF.Min(1, f * 6))));
        }
    }

    /// <summary>Tejado a cuatro aguas con sus hileras de tejas, cumbrera y alero en sombra. De (0, y) hacia arriba.</summary>
    internal static void Roof(Vg v, float x, float y, float half, float ridge, float h, uint col, bool scales = true)
    {
        var line = Ink(col);
        v.Poly(new Vector2[] { new(x - half, y), new(x + half, y), new(x + half - 1, y + 2.6f), new(x - half + 1, y + 2.6f) }, Vg.Darken(col, 0.34f), line, 1);
        ReadOnlySpan<Vector2> p = [new(x - half, y), new(x - (half * 0.62f) - (ridge * 0.2f), y - (h * 0.5f)), new(x - ridge, y - h), new(x + ridge, y - h), new(x + (half * 0.62f) + (ridge * 0.2f), y - (h * 0.5f)), new(x + half, y)];
        v.Fan(new Vector2(x, y - (h * 0.3f)), p, col, line, 1.4f);
        float Half(float k) => k < 0.5f ? half + (((half * 0.62f) + (ridge * 0.2f) - half) * k * 2) : (half * 0.62f) + (ridge * 0.2f) + ((ridge - (half * 0.62f) - (ridge * 0.2f)) * (k - 0.5f) * 2);
        if (scales && h * v.Scale > 9)
        {
            var rows = Math.Clamp((int)(h / 6), 2, 7);
            for (var r = 0; r < rows; r++)
            {
                var k = r / (float)rows;
                var yy = y - (h * k) - 1;
                var w = Half(k) - 1.6f;
                var n = Math.Max(3, (int)(w * 2 / 6.4f));
                var d = w * 2 / n;
                for (var i = 0; i < n; i++)
                {
                    var tx = x - w + (i * d);
                    if (Rnd((r * 31) + i, n) is > 0.72f and var shade)
                        v.Rect(tx + 0.4f, yy - (h / rows) + 2, tx + d - 0.4f, yy, Vg.WithAlpha(shade > 0.86f ? Vg.Lighten(col, 0.24f) : Vg.Darken(col, 0.16f), 0.7f));
                    v.Curve(tx, yy - 2, tx + (d / 2), yy + 1.6f, tx + d, yy - 2, Vg.WithAlpha(Vg.Darken(col, 0.32f), 0.85f), 0.9f);
                }
            }
        }

        v.Line(x - half + 2, y - 1.4f, x - (half * 0.62f) - (ridge * 0.2f) + 1.4f, y - (h * 0.5f), Vg.Lighten(col, 0.34f), 1.1f);
        Craft.Round(v, x - ridge - 1.6f, y - h - 1.8f, x + ridge + 1.6f, y - h + 1.2f, 1.2f, Vg.Lighten(col, 0.14f), line, 1.1f);
    }

    /// <summary>Casita con zócalo de piedra, tejado de tejas, chimenea que echa humo, puerta y ventanas con flores.</summary>
    private static void House(Ctx c, float x, float y, float w, float h, uint wall, uint roof, float roofH, bool windows = true)
    {
        var v = Stand(c, x, y);
        var half = w / 2;
        var line = Ink(wall);
        var big = w >= 34;
        v.Ellipse(2, 1.4f, half + 6, 3, Vg.Col(30, 30, 40, 50));

        // Chimenea, por detrás del tejado.
        if (roofH > 14)
        {
            var cx = half * 0.42f;
            var brick = Vg.Mix(Vg.Col(176, 120, 104), wall, 0.3f);
            Smoke(v, cx, -h - roofH - 5, c.T + x, big ? 1 : 0.6f);
            v.Rect(cx - (w * 0.05f) - 1.4f, -h - roofH - 2, cx + (w * 0.05f) + 1.4f, -h - (roofH * 0.3f), brick, Ink(brick), 1);
            Craft.Round(v, cx - (w * 0.05f) - 2.6f, -h - roofH - 5, cx + (w * 0.05f) + 2.6f, -h - roofH - 1.6f, 0.8f, Vg.Lighten(brick, 0.2f), Ink(brick), 1);
        }

        // Pared con sombra bajo el alero, vigas en las esquinas y piedras abajo.
        v.Rect(-half, -h, half, 0, wall, line, 1.2f);
        v.Rect(half * 0.72f, -h, half - 0.6f, -0.6f, Vg.WithAlpha(Vg.Darken(wall, 0.24f), 0.5f));
        v.Rect(-half + 0.6f, -h, half - 0.6f, -h + (h * 0.13f), Vg.WithAlpha(Vg.Darken(wall, 0.4f), 0.45f));
        if (big)
        {
            var beam = Vg.Mix(Vg.Darken(wall, 0.36f), Vg.Col(140, 96, 66), 0.5f);
            v.Rect(-half, -h, -half + (w * 0.05f), 0, beam);
            v.Rect(half - (w * 0.05f), -h, half, 0, beam);
            for (var i = 0; i < 9; i++)
            {
                var sx = -half + ((i + 0.5f) * w / 9);
                Craft.Round(v, sx - (w / 19), -h * 0.1f - (i % 2), sx + (w / 19), 0, 1, Vg.Darken(Vg.Col(196, 188, 180), Rnd(i, (int)x) * 0.18f), line, 0.8f);
            }
        }

        if (windows)
        {
            var frame = Vg.Lighten(Vg.Mix(wall, Vg.Col(255, 255, 255), 0.4f), 0.2f);
            var ww = w * 0.17f;
            var wh = h * 0.32f;
            foreach (var s in new[] { -1, 1 })
            {
                var wx = s * w * (big ? 0.3f : 0.22f);
                if (big && w > 60)
                {
                    foreach (var k in new[] { -1, 1 })
                    {
                        var sx = wx + (k * ((ww / 2) + 4.6f));
                        Craft.Round(v, sx - 2.8f, (-h * 0.4f) - wh - 1, sx + 2.8f, (-h * 0.4f) + 1, 0.6f, Vg.Mix(roof, wall, 0.2f), Ink(roof), 0.9f);
                        for (var i = 0; i < 4; i++)
                            v.Line(sx - 1.6f, (-h * 0.4f) - (wh * (0.18f + (i * 0.22f))), sx + 1.6f, (-h * 0.4f) - (wh * (0.18f + (i * 0.22f))), Vg.Darken(roof, 0.3f), 0.8f);
                    }
                }

                Pane(c, v, wx, -h * 0.4f, ww, wh, frame);
                if (big)
                    FlowerBox(v, wx, (-h * 0.4f) + 2.4f, ww + 3, Vg.Col(164, 110, 76), (int)x);
            }

            Doorway(c, v, 0, 0, w * 0.18f, h * 0.5f, Vg.Col(166, 104, 66), Vg.Mix(wall, Vg.Col(150, 120, 100), 0.4f));
        }

        Roof(v, 0, -h + 2, half + (w * 0.1f) + 2, half * 0.42f, roofH, roof);
        if (roofH > 20)
        {
            // Buhardilla redonda.
            v.Circle(0, -h - (roofH * 0.4f), roofH * 0.17f, Vg.Lighten(wall, 0.2f), Ink(roof), 1.1f);
            v.Circle(0, -h - (roofH * 0.4f), roofH * 0.115f, Vg.Mix(Vg.Col(126, 170, 206), Warm, c.Night));
            v.Line(-roofH * 0.11f, -h - (roofH * 0.4f), roofH * 0.11f, -h - (roofH * 0.4f), Vg.Lighten(wall, 0.2f), 0.9f);
            v.Line(0, -h - (roofH * 0.51f), 0, -h - (roofH * 0.29f), Vg.Lighten(wall, 0.2f), 0.9f);
        }
    }

    /// <summary>Casita de moogle: redonda, con techo de paja, puerta y un pompón que se mece en lo alto.</summary>
    private static void MogHut(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y, s);
        var wall = Vg.Col(250, 232, 204);
        var line = Ink(wall);
        var straw = Vg.Col(214, 134, 98);
        v.Ellipse(2, 1, 36, 5, Vg.Col(40, 50, 40, 60));
        v.Ellipse(0, -21, 30, 23, Vg.Darken(wall, 0.18f), line, 1.8f);
        v.Ellipse(-2, -22, 26.6f, 20.4f, wall);
        for (var i = 0; i < 7; i++)
            Orb(v, -26 + (i * 8.7f), -1.6f - (MathF.Abs(i - 3) * 0.7f), 4.8f, 3.4f, Vg.Darken(Vg.Col(196, 190, 186), i % 2 * 0.1f), 1);
        Doorway(c, v, 0, 0, 14, 23, Vg.Col(172, 104, 70), Vg.Col(206, 160, 116));
        foreach (var k in new[] { -1, 1 })
        {
            v.Circle(k * 18, -22, 5, Vg.Col(206, 160, 116), line, 1.2f);
            v.Circle(k * 18, -22, 3.4f, Vg.Mix(Vg.Col(140, 188, 216), Warm, c.Night));
            v.Line((k * 18) - 3.4f, -22, (k * 18) + 3.4f, -22, Vg.Col(206, 160, 116), 1);
            v.Line(k * 18, -25.4f, k * 18, -18.6f, Vg.Col(206, 160, 116), 1);
            Shine(v, k * 18, -22, 2.4f, Warm);
        }

        // Techo de paja en tres capas, con flecos.
        for (var r = 0; r < 3; r++)
        {
            var w = 37 - (r * 10.5f);
            var yy = -33 - (r * 9);
            var col = Vg.Lighten(straw, r * 0.07f);
            Span<Vector2> p = stackalloc Vector2[17];
            for (var i = 0; i < 9; i++)
            {
                var (sn, cs) = MathF.SinCos(MathF.PI + (i * MathF.PI / 8));
                p[i] = new Vector2(cs * w, yy + (sn * 15));
            }

            for (var i = 0; i < 8; i++)
                p[9 + i] = new Vector2(w - ((i + 0.5f) * w / 4), yy + (i % 2 == 0 ? 4.6f : 1.8f));
            v.Fan(new Vector2(0, yy - 4), p, col, Ink(straw), 1.6f);
            for (var i = -4; i <= 4; i++)
                v.Curve(i * w * 0.1f, yy - 11, i * w * 0.17f, yy - 6, i * w * 0.21f, yy + 1, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(col, 0.26f) : Vg.Lighten(col, 0.36f), 0.85f), 1.1f);
        }

        var sway = MathF.Sin((c.T * 1.4f) + x) * 2;
        v.Curve(0, -64, 1, -72, 4 + sway, -79, Ink(straw), 3);
        v.Curve(0, -64, 1, -72, 4 + sway, -79, Vg.Col(170, 112, 82), 1.5f);
        MogPainter.DrawPom(v, Pet.PomShape.Round, Vg.Col(236, 78, 80), new Vector2(4 + sway, -84), 7.4f, Ink(Vg.Col(236, 78, 80)), c.T);
        Shine(v, 0, -16, 2.6f, Warm);
    }

    /// <summary>Isla que flota: césped arriba, roca por debajo y raíces colgando.</summary>
    private static void Isle(Ctx c, float x, float y, float r)
    {
        var v = Stand(c, x, y);
        var rock = Vg.Col(172, 142, 126);
        var line = Ink(rock);
        v.Fan(new Vector2(0, r * 0.3f), new Vector2[] { new(-r, 0), new(-r * 0.76f, r * 0.34f), new(-r * 0.5f, r * 0.46f), new(-r * 0.34f, r * 0.86f), new(-r * 0.06f, r * 1.24f), new(r * 0.16f, r * 0.9f), new(r * 0.4f, r * 0.66f), new(r * 0.62f, r * 0.38f), new(r, 0) }, rock, line, 1.4f);
        v.Fan(new Vector2(r * 0.3f, r * 0.2f), new Vector2[] { new(r * 0.06f, 0), new(-r * 0.06f, r * 1.18f), new(r * 0.16f, r * 0.88f), new(r * 0.4f, r * 0.64f), new(r * 0.62f, r * 0.36f), new(r * 0.95f, 0) }, Vg.Darken(rock, 0.16f));
        v.Line(-r * 0.5f, r * 0.16f, -r * 0.34f, r * 0.44f, Vg.Darken(rock, 0.3f), 1.1f);
        v.Line(-r * 0.12f, r * 0.24f, -r * 0.16f, r * 0.62f, Vg.Darken(rock, 0.3f), 1.1f);
        v.Line(r * 0.36f, r * 0.14f, r * 0.24f, r * 0.42f, Vg.Darken(rock, 0.36f), 1.1f);
        var grass = Vg.Col(134, 204, 122);
        for (var i = 0; i < 9; i++)
        {
            var gx = -r + ((i + 0.5f) * r * 2 / 9);
            v.Tri(gx - (r * 0.13f), 0, gx + (r * 0.13f), 0, gx, r * (0.16f + (Rnd(i, (int)r) * 0.14f)), Vg.Darken(grass, 0.12f));
        }

        v.Ellipse(0, 0, r * 1.04f, r * 0.2f, grass, Ink(grass), 1.3f);
        v.Ellipse(-r * 0.1f, -r * 0.03f, r * 0.8f, r * 0.12f, Vg.Lighten(grass, 0.2f));
    }

    /// <summary>Torre oriental: tejados de alero curvado, celosías encendidas, vigas y remate dorado.</summary>
    private static void Pagoda(Ctx c, float x, float y, float s, uint roof, uint wall)
    {
        var v = Stand(c, x, y, s);
        var line = Ink(roof);
        var beam = Vg.Mix(roof, Vg.Col(150, 64, 54), 0.6f);
        v.Ellipse(2, 1, 40, 4, Vg.Col(30, 30, 40, 55));
        Craft.Round(v, -36, -4, 36, 1, 1, Vg.Col(196, 192, 186), Ink(Vg.Col(196, 192, 186)), 1.3f);
        for (var i = 0; i < 3; i++)
        {
            var w = 40 - (i * 8f);
            var by = -4 - (i * 34f);
            var hw = w * 0.7f;
            v.Rect(-hw, by - 26, hw, by, wall, line, 1.4f);
            v.Rect(-hw + 0.8f, by - 26, hw - 0.8f, by - 20, Vg.WithAlpha(Vg.Darken(wall, 0.4f), 0.5f));
            foreach (var k in new[] { -1, 0, 1 })
            {
                if (k == 0 && i == 0)
                {
                    Craft.Round(v, -6, by - 18, 6, by, 0.6f, Vg.Col(120, 74, 62), line, 1);
                    v.Line(0, by - 18, 0, by, line, 0.9f);
                    continue;
                }

                var (px, pw) = (k * hw * 0.58f, hw * 0.34f);
                v.Rect(px - (pw / 2), by - 18, px + (pw / 2), by - 5, Vg.Mix(Vg.Col(255, 246, 222), Warm, c.Night), beam, 1.1f);
                v.Line(px, by - 18, px, by - 5, beam, 0.8f);
                v.Line(px - (pw / 2), by - 11.5f, px + (pw / 2), by - 11.5f, beam, 0.8f);
                Shine(v, px, by - 12, 2.2f, Vg.Col(255, 200, 120));
            }

            foreach (var k in new[] { -1, 1 })
                v.Rect((k * hw) - 1.6f, by - 26, (k * hw) + 1.6f, by, beam, line, 0.8f);
            if (i > 0)
            {
                v.Line(-hw - 5, by - 4, hw + 5, by - 4, beam, 1.5f);
                for (var k = -4; k <= 4; k++)
                    v.Line(k * (hw + 4) / 4, by - 4, k * (hw + 4) / 4, by + 1, beam, 1.1f);
            }

            // Tejado con las puntas hacia arriba.
            var ew = w + 10;
            var y0 = by - 23;
            v.Fan(new Vector2(0, y0 - 5), new Vector2[] { new(-ew, y0 - 4.6f), new(-ew * 0.8f, y0 - 0.4f), new(-ew * 0.4f, y0 + 1.6f), new(ew * 0.4f, y0 + 1.6f), new(ew * 0.8f, y0 - 0.4f), new(ew, y0 - 4.6f), new(w * 0.76f, y0 - 7), new(w * 0.56f, y0 - 14), new(-w * 0.56f, y0 - 14), new(-w * 0.76f, y0 - 7) }, roof, line, 1.5f);
            for (var k = -5; k <= 5; k++)
                v.Curve(k * w * 0.105f, y0 - 13, k * w * 0.14f, y0 - 6, k * w * 0.19f, y0 - (MathF.Abs(k) * 0.4f), Vg.WithAlpha(k % 2 == 0 ? Vg.Darken(roof, 0.3f) : Vg.Lighten(roof, 0.3f), 0.8f), 1);
            Craft.Round(v, (-w * 0.56f) - 2, y0 - 16, (w * 0.56f) + 2, y0 - 12.8f, 1, Vg.Lighten(roof, 0.18f), line, 1);
            foreach (var k in new[] { -1, 1 })
            {
                Craft.Knob(v, k * ew, y0 - 5.4f, 1.8f);
                var sway = MathF.Sin((c.T * 1.6f) + i + k) * 0.8f;
                v.Line(k * ew * 0.9f, y0 - 1.4f, (k * ew * 0.9f) + sway, y0 + 5, line, 0.8f);
                v.Ellipse((k * ew * 0.9f) + sway, y0 + 7, 2, 2.6f, Vg.Col(240, 92, 76), line, 0.8f);
            }
        }

        v.Line(0, -112, 0, -128, Ink(Craft.Gold), 3);
        v.Line(0, -112, 0, -128, Craft.Gold, 1.6f);
        for (var i = 0; i < 3; i++)
            v.Ellipse(0, -115 - (i * 4), 4.4f - i, 1.3f, Craft.Gold, Ink(Craft.Gold), 0.8f);
        Craft.Knob(v, 0, -130, 2.4f);
    }

    /// <summary>Casa señorial de piedra: tejado empinado con nieve, buhardilla, ventanas en punta y portalón.</summary>
    private static void Manor(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y, s);
        var stone = Vg.Col(204, 204, 218);
        var line = Ink(stone);
        var roof = Vg.Col(74, 96, 150);
        var white = Vg.Col(250, 252, 255);
        v.Ellipse(2, 1, 42, 4, Vg.Col(40, 50, 90, 60));
        Smoke(v, 20, -112, c.T + x);
        v.Rect(16, -110, 24, -78, Vg.Darken(stone, 0.14f), line, 1.3f);
        Craft.Round(v, 14, -112, 26, -107, 1.6f, white, line, 1);

        // Sillares.
        v.Rect(-30, -72, 30, 0, stone, line, 1.6f);
        v.Rect(20, -72, 29.4f, -0.8f, Vg.WithAlpha(Vg.Darken(stone, 0.26f), 0.45f));
        for (var i = 0; i < 16 && s * c.S > 0.3f; i++)
        {
            var (bx, by) = (-27 + (Rnd(i, 101) * 46), -68 + (i * 4.2f));
            Craft.Round(v, bx, by, bx + 7, by + 3.4f, 0.7f, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(stone, 0.13f) : Vg.Lighten(stone, 0.4f), 0.75f));
        }

        foreach (var k in new[] { -1, 1 })
        {
            v.Rect((k * 30) - 3.4f, -72, (k * 30) + 3.4f, 0, Vg.Darken(stone, 0.08f), line, 1.2f);
            v.Tri((k * 30) - 4.4f, -72, (k * 30) + 4.4f, -72, k * 30, -86, roof, line, 1.1f);
            v.Tri((k * 30) - 2.2f, -79, (k * 30) + 2.2f, -79, k * 30, -86, white);
            Pane(c, v, k * 15, -34, 9, 24, Vg.Lighten(stone, 0.3f), true);
        }

        Craft.Round(v, -34, -32.4f, 34, -29, 0.8f, Vg.Lighten(stone, 0.2f), line, 1);
        Doorway(c, v, 0, 0, 13, 24, Vg.Col(104, 78, 88), Vg.Lighten(stone, 0.16f));

        // Tejado, nieve con borde ondulado y buhardilla.
        v.Tri(-38, -70, 38, -70, 0, -114, roof, line, 1.7f);
        for (var i = 1; i < 6; i++)
        {
            var yy = -70 - (i * 7);
            var w = 38 * (1 - (i * 7 / 44f));
            for (var k = 0; k < 8; k++)
                v.Curve(-w + (k * w / 4), yy + 5, -w + ((k + 0.5f) * w / 4), yy + 8, -w + ((k + 1) * w / 4), yy + 5, Vg.WithAlpha(Vg.Darken(roof, 0.3f), 0.8f), 0.9f);
        }

        v.Fan(new Vector2(0, -98), new Vector2[] { new(0, -115), new(-19, -93), new(-14, -89.6f), new(-9, -93), new(-4, -88), new(2, -92), new(8, -88.6f), new(13, -92.6f), new(19, -93) }, white, Vg.Col(150, 166, 206), 1);
        v.Poly(new Vector2[] { new(-39, -69), new(-27, -82), new(-20, -78), new(-24, -71), new(-31, -67) }, white, Vg.Col(150, 166, 206), 0.9f);
        v.Poly(new Vector2[] { new(39, -69), new(27, -82), new(20, -78), new(24, -71), new(31, -67) }, Vg.Col(232, 238, 250), Vg.Col(150, 166, 206), 0.9f);
        for (var i = 0; i < 9; i++)
            v.Tri(-33 + (i * 8), -68.6f, -30.6f + (i * 8), -68.6f, -31.8f + (i * 8), -64 + (i % 3 * 1.4f), Vg.Col(214, 232, 250));
        v.Rect(-7, -86, 7, -71, stone, line, 1.1f);
        v.Tri(-9.6f, -85, 9.6f, -85, 0, -97, roof, line, 1.1f);
        v.Tri(-5, -90.6f, 5, -90.6f, 0, -97.4f, white);
        Pane(c, v, 0, -73, 6, 9, Vg.Lighten(stone, 0.3f), true, false);
        v.Line(0, -114, 0, -124, line, 1.6f);
        v.Star(0, -125, 4, Craft.Gold, 0);
    }

    /// <summary>Velero: casco de tablas, velas hinchadas con costuras, jarcias, gallardete y reflejo.</summary>
    private static void Sail(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y, s);
        v.Rotation = MathF.Sin(c.T * 0.8f) * 0.02f;
        var hull = Vg.Col(158, 100, 64);
        var line = Ink(hull);
        var cloth = Vg.Col(252, 246, 230);
        var puff = 3 + (MathF.Sin(c.T * 0.9f) * 1.4f);
        v.Ellipse(0, 8, 40, 3.4f, Vg.Col(20, 40, 80, 70));

        v.Line(0, -10, 0, -112, line, 4.4f);
        v.Line(0, -10, 0, -112, Vg.Col(176, 122, 80), 2.6f);
        v.Line(-38, -12, 0, -106, Vg.WithAlpha(line, 0.7f), 0.9f);
        v.Line(40, -14, 0, -106, Vg.WithAlpha(line, 0.7f), 0.9f);

        // Vela mayor con rayas y foque.
        v.Fan(new Vector2(14, -52), new Vector2[] { new(3, -104), new(18 + puff, -78), new(33 + puff, -50), new(39, -27), new(20, -25), new(3, -23) }, cloth, line, 1.4f);
        v.Fan(new Vector2(16, -40), new Vector2[] { new(3, -52), new(32 + puff, -52), new(36.4f + puff, -39), new(3, -39) }, Vg.Col(232, 100, 92));
        v.Fan(new Vector2(26, -48), new Vector2[] { new(12, -88), new(18 + puff, -78), new(33 + puff, -50), new(39, -27), new(30, -26), new(26, -52) }, Vg.Col(170, 130, 130, 60));
        foreach (var yy in new[] { -78f, -65f, -32f })
            v.Curve(3, yy, 12, yy + 1.4f, (22 + ((yy + 78) * 0.36f)) + puff - 5, yy + 1, Vg.Col(212, 198, 176), 1);
        v.Fan(new Vector2(-12, -48), new Vector2[] { new(-3, -96), new(-14 - puff, -66), new(-31, -31), new(-3, -29) }, Vg.Darken(cloth, 0.05f), line, 1.4f);
        v.Curve(-4, -66, -9, -64, -13 - puff, -65, Vg.Col(212, 198, 176), 1);
        v.Curve(-4, -48, -12, -46, -21 - puff, -47, Vg.Col(212, 198, 176), 1);
        v.Line(-2, -24, 41, -24, line, 3.2f);
        v.Line(-2, -24, 41, -24, Vg.Col(176, 122, 80), 1.7f);
        var wave = MathF.Sin(c.T * 4) * 2;
        v.Fan(new Vector2(-6, -110), new Vector2[] { new(0, -114), new(-9, -112 + wave), new(-20, -109 - wave), new(-9, -107 + wave), new(0, -106) }, Vg.Col(232, 80, 84), line, 1);

        // Casco.
        v.Fan(new Vector2(0, -4), new Vector2[] { new(-43, -15), new(-34, -11), new(0, -9.6f), new(34, -11), new(46, -16), new(36, 2), new(28, 8), new(-26, 8), new(-35, 2) }, hull, line, 1.7f);
        v.Curve(-42, -13, 0, -5, 44, -14, Vg.Lighten(hull, 0.34f), 2);
        v.Curve(-38, -5, 0, 1.6f, 40, -6, Vg.Darken(hull, 0.28f), 1);
        v.Curve(-34, 1, 0, 6, 35, 0, Vg.Darken(hull, 0.28f), 1);
        for (var i = -1; i <= 1; i++)
            v.Circle(i * 15, -1.4f, 2.5f, Vg.Mix(Vg.Col(150, 200, 230), Warm, c.Night), Craft.Gold, 1.2f);
        for (var i = 0; i < 5; i++)
        {
            var k = MathF.Sin((c.T * 1.8f) + i);
            v.Line(-34 + (i * 16) + (k * 3), 9, -24 + (i * 16) + (k * 3), 9, Vg.Col(255, 255, 255, 190), 1.6f);
        }
    }

    private static void Sailboat(Ctx c, float x, float y, float s) => Sail(c, x, y + (MathF.Sin(c.T * 1.1f) * 1.2f), s);

    /// <summary>Faro con franjas, balconcillo, linterna que gira y rocas.</summary>
    private static void Lighthouse(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y, s);
        var white = Vg.Col(250, 248, 242);
        var red = Vg.Col(222, 78, 72);
        var line = Ink(Vg.Col(190, 170, 170));

        // Haz de luz.
        var a = MathF.Sin(c.T * 0.7f);
        if (c.Night > 0.1f)
        {
            v.Tri(0, -97, a * 160, -120, a * 160, -76, Vg.Col(255, 240, 170, (int)(60 * c.Night)));
            v.Tri(0, -97, a * 110, -110, a * 110, -86, Vg.Col(255, 246, 200, (int)(70 * c.Night)));
        }

        foreach (var (rx, ry, rr) in new[] { (-22f, 0f, 11f), (20f, 1f, 12f), (-6f, 3f, 14f), (10f, 4f, 10f) })
            Orb(v, rx, ry, rr, rr * 0.62f, Vg.Col(160, 146, 138), 1.2f);
        v.Poly(new Vector2[] { new(-13, 0), new(13, 0), new(7.6f, -88), new(-7.6f, -88) }, white, line, 1.5f);
        foreach (var (y0, y1) in new[] { (-12f, -28f), (-46f, -62f) })
        {
            var (w0, w1) = (13 + (y0 * 0.0614f), 13 + (y1 * 0.0614f));
            v.Poly(new Vector2[] { new(-w0, y0), new(w0, y0), new(w1, y1), new(-w1, y1) }, red);
        }

        v.Poly(new Vector2[] { new(5, 0), new(12.4f, 0), new(7, -88), new(3, -88) }, Vg.Col(90, 60, 90, 50));
        Doorway(c, v, 0, 0, 7, 11, Vg.Col(134, 88, 66), white);
        Pane(c, v, 0, -34, 4, 6, white, true, false);
        Pane(c, v, 0, -66, 4, 6, white, true, false);
        Craft.Round(v, -11.6f, -91, 11.6f, -87, 1, Vg.Col(96, 88, 106), line, 1.2f);
        for (var i = -3; i <= 3; i++)
            v.Line(i * 3.6f, -97, i * 3.6f, -91, Vg.Col(96, 88, 106), 0.8f);
        v.Line(-11, -97, 11, -97, Vg.Col(96, 88, 106), 1.1f);
        v.Rect(-6.4f, -104, 6.4f, -91, Vg.Col(255, 240, 172), line, 1.2f);
        v.Line(-2, -104, -2, -91, Vg.Col(96, 88, 106), 0.9f);
        v.Line(2, -104, 2, -91, Vg.Col(96, 88, 106), 0.9f);
        v.Fan(new Vector2(0, -107), new Vector2[] { new(-9, -103.4f), new(-6, -110), new(0, -114), new(6, -110), new(9, -103.4f) }, red, line, 1.3f);
        Craft.Knob(v, 0, -115.6f, 1.9f);
        Shine(v, 0, -97, 6, Vg.Col(255, 230, 140));
        for (var i = 0; i < 6; i++)
            v.Curve(-32 + (i * 11), 7, -28 + (i * 11), 4.6f + MathF.Sin((c.T * 2) + i), -22 + (i * 11), 7, Vg.Col(255, 255, 255, 210), 1.6f);
    }

    /// <summary>Farolillo de cristal colgado de un cordón.</summary>
    private static void Lantern(Ctx c, float x, float y, uint col)
    {
        var sway = MathF.Sin((c.T * 1.3f) + (x * 0.7f)) * 0.06f;
        var v = c.Vg.At(new Vector2(x, y - 14), sway);
        var line = Ink(col);
        var iron = Vg.Col(86, 66, 66);
        v.Line(0, -1, 0, 5, iron, 1.2f);
        v.Ellipse(0, 14, 7, 8, Vg.Darken(col, 0.18f), line, 1.3f);
        v.Ellipse(-0.6f, 13.6f, 5.6f, 6.8f, col);
        v.Ellipse(0, 14.6f, 3, 4.2f, Vg.Lighten(col, 0.55f));
        v.Curve(-3, 6.8f, -7, 14, -3, 21, Vg.WithAlpha(line, 0.6f), 0.8f);
        v.Curve(3, 6.8f, 7, 14, 3, 21, Vg.WithAlpha(line, 0.6f), 0.8f);
        Craft.Round(v, -4, 4.4f, 4, 7.2f, 0.9f, iron, line, 0.8f);
        Craft.Round(v, -3.4f, 20.8f, 3.4f, 23, 0.8f, iron, line, 0.8f);
        v.Line(0, 23, 0, 28, Craft.Gold, 1.4f);
        v.Circle(-2.8f, 10.6f, 1.2f, Vg.Col(255, 255, 255, 190));
        Shine(v, 0, 14, 4.2f, Vg.Lighten(col, 0.3f));
    }

    /// <summary>Farola de hierro con basa, volutas y farol de cristal.</summary>
    private static void LampPost(Ctx c, float x, float y, float h)
    {
        var v = Stand(c, x, y);
        var iron = Vg.Col(74, 72, 96);
        var line = Vg.Col(38, 34, 56);
        var k = Math.Clamp(h / 76, 0.6f, 1.2f);
        v.Ellipse(1, 0.6f, 11 * k, 2.4f * k, Vg.Col(20, 20, 40, 70));
        Craft.Round(v, -6.6f * k, -4 * k, 6.6f * k, 0, 1.2f, iron, line, 1.1f);
        Craft.Round(v, -4.6f * k, -11 * k, 4.6f * k, -4 * k, 1.4f, Vg.Lighten(iron, 0.1f), line, 1.1f);
        v.Rect(-1.9f * k, -h, 1.9f * k, -10 * k, iron, line, 1);
        v.Line(-0.6f * k, -h + 2, -0.6f * k, -12 * k, Vg.Lighten(iron, 0.4f), 0.9f);
        Craft.Knob(v, 0, -h * 0.5f, 2.9f * k, Vg.Lighten(iron, 0.15f));
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(0, -h * 0.84f, s * 8 * k, -h * 0.86f, s * 7 * k, -h * 0.95f, line, 2.2f * k);
            v.Curve(0, -h * 0.84f, s * 8 * k, -h * 0.86f, s * 7 * k, -h * 0.95f, iron, 1.2f * k);
        }

        var g = v.At(new Vector2(0, -h), 0, k);
        g.Poly(new Vector2[] { new(-4.6f, 0), new(4.6f, 0), new(7, -13), new(-7, -13) }, Vg.Mix(Vg.Col(236, 234, 214), Vg.Col(255, 226, 140), 0.3f + (0.7f * c.Night)), line, 1.3f);
        g.Tri(-3.6f, -1.4f, -5.6f, -12, -1.4f, -12, Vg.Col(255, 255, 255, 130));
        g.Line(0, 0, 0, -13, line, 0.9f);
        Craft.Flame(g, 0, -2, 1.6f, 6, c.T, x);
        Craft.Round(g, -5.6f, -1, 5.6f, 1.6f, 0.8f, iron, line, 1);
        g.Fan(new Vector2(0, -15), new Vector2[] { new(-8.4f, -12.6f), new(-4, -17.4f), new(0, -20), new(4, -17.4f), new(8.4f, -12.6f) }, iron, line, 1.2f);
        Craft.Knob(g, 0, -21, 1.8f);
        c.Light(x, y - h - (7 * k), 4.4f * k, Vg.Col(255, 220, 140));
    }

    private static void StoneLantern(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y, s);
        var stone = Vg.Col(176, 176, 172);
        var line = Ink(stone);
        v.Ellipse(1, 1, 18, 3.4f, Vg.Col(30, 40, 40, 70));
        Craft.Block(v, -13, -5, 13, 0, 1.6f, stone, 1.2f, false);
        v.Poly(new Vector2[] { new(-6, -5), new(6, -5), new(4, -34), new(-4, -34) }, Vg.Darken(stone, 0.08f), line, 1.3f);
        v.Line(-2, -31, -3, -8, Vg.Lighten(stone, 0.4f), 1.2f);
        Craft.Block(v, -12, -39, 12, -33.6f, 1.6f, stone, 1.2f, false);
        v.Rect(-9, -55, 9, -39, stone, line, 1.3f);
        v.Rect(-5.4f, -52.4f, 5.4f, -41.4f, Vg.Mix(Vg.Col(250, 226, 170), Vg.Col(255, 206, 110), c.Night), line, 1.1f);
        v.Line(0, -52.4f, 0, -41.4f, line, 0.9f);
        v.Line(-5.4f, -47, 5.4f, -47, line, 0.9f);
        v.Fan(new Vector2(0, -59), new Vector2[] { new(-20, -57), new(-15, -54), new(15, -54), new(20, -57), new(11, -61), new(5, -68), new(-5, -68), new(-11, -61) }, Vg.Darken(stone, 0.06f), line, 1.4f);
        v.Curve(-15, -58, -9, -61, -5, -66, Vg.Lighten(stone, 0.45f), 1.4f);
        Orb(v, 0, -70.6f, 3.4f, 3.8f, stone, 1.1f);
        foreach (var (mx, my) in new[] { (-11f, -56f), (9f, -34.6f), (-9f, -2f), (4f, -20f) })
            v.Ellipse(mx, my, 3.4f, 1.4f, Vg.Col(116, 156, 96, 220));
        Shine(v, 0, -47, 4, Vg.Col(255, 210, 130));
    }

    private static void Fence(Ctx c, float x0, float x1, float y)
    {
        var v = c.Vg;
        var col = Vg.Col(254, 250, 242);
        var line = Vg.Col(168, 150, 150);
        foreach (var yy in new[] { y - 15.6f, y - 7.6f })
            Craft.Round(v, x0, yy, x1, yy + 3.6f, 0.6f, Vg.Darken(col, 0.07f), line, 0.9f);
        var i = 0;
        for (var x = x0 + 4; x < x1; x += 10.4f, i++)
        {
            var h = 21 + (Rnd(i, 7) * 1.6f);
            v.Ellipse(x + 1, y + 0.6f, 5, 1.3f, Vg.Col(40, 60, 40, 60));
            v.Poly(new Vector2[] { new(x - 3.4f, y), new(x - 3.4f, y - h), new(x, y - h - 4.4f), new(x + 3.4f, y - h), new(x + 3.4f, y) }, col, line, 1);
            v.Rect(x + 1.4f, y - h + 0.6f, x + 2.8f, y - 0.6f, Vg.Darken(col, 0.13f));
            v.Circle(x - 0.4f, y - 13.8f, 0.6f, line);
            v.Circle(x - 0.4f, y - 5.8f, 0.6f, line);
        }
    }

    /// <summary>Sombrilla de playa abierta, con su toalla.</summary>
    private static void Umbrella(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var line = Vg.Col(140, 66, 74);
        v.Ellipse(8, 3, 40, 5.4f, Vg.Col(150, 110, 60, 80));
        var towel = Vg.Col(112, 186, 226);
        v.Poly(new Vector2[] { new(14, 6), new(54, 6), new(64, 17), new(20, 17) }, towel, Ink(towel), 1.2f);
        for (var i = 0; i < 4; i++)
            v.Line(22 + (i * 9.4f), 6.6f, 28 + (i * 10), 16.4f, Vg.Col(246, 250, 255), 2);
        var p = v.At(Vector2.Zero, -0.1f + (MathF.Sin(c.T * 0.8f) * 0.008f));
        p.Line(0, 2, 0, -84, line, 4);
        p.Line(0, 2, 0, -84, Vg.Col(250, 246, 240), 2.4f);
        ReadOnlySpan<uint> cols = [Vg.Col(240, 98, 94), Vg.Col(255, 250, 242)];
        for (var i = 0; i < 6; i++)
        {
            var (a, b) = ((i / 3f) - 1, ((i + 1) / 3f) - 1);
            Vector2 E(float k) => new(k * 45, -57 - (MathF.Sqrt(MathF.Max(0, 1 - (k * k))) * 4));
            Vector2 M(float k) => new(k * 36, -75 - (MathF.Sqrt(MathF.Max(0, 1 - (k * k))) * 7));
            p.Fan(Vector2.Lerp(M(a), E(b), 0.5f), new Vector2[] { new(0, -92), M(a), E(a), new(E((a + b) / 2).X, E((a + b) / 2).Y + 3.6f), E(b), M(b) }, cols[i % 2], line, 1.1f);
        }

        p.Curve(-28, -78, -16, -88, -4, -89.6f, Vg.Col(255, 255, 255, 170), 1.8f);
        Craft.Knob(p, 0, -94, 2.4f);
    }

    private static void Barrel(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(178, 122, 78);
        var line = Ink(wood);
        v.Ellipse(2, 0.6f, 18, 3.4f, Vg.Col(30, 20, 20, 80));
        ReadOnlySpan<Vector2> p = [new(-11.6f, 0), new(-15, -12), new(-15.4f, -20), new(-15, -28), new(-11.6f, -40), new(11.6f, -40), new(15, -28), new(15.4f, -20), new(15, -12), new(11.6f, 0)];
        v.Poly(p, wood, line, 1.6f);
        v.Poly(new Vector2[] { new(5, -0.8f), new(7, -20), new(5, -39), new(11, -39), new(14.4f, -28), new(14.8f, -20), new(14.4f, -12), new(11, -0.8f) }, Vg.Darken(wood, 0.18f));
        for (var i = -2; i <= 2; i++)
            v.Curve(i * 4.6f, -39, i * 6.2f, -20, i * 4.6f, -1, Vg.Darken(wood, 0.34f), 1);
        v.Curve(-9.4f, -37, -12.6f, -20, -9.4f, -4, Vg.Lighten(wood, 0.34f), 1.6f);
        foreach (var yy in new[] { -32f, -10f })
        {
            v.Curve(-14.6f, yy, 0, yy + 4.4f, 14.6f, yy, line, 4.6f);
            v.Curve(-14.2f, yy, 0, yy + 4.4f, 14.2f, yy, Vg.Col(142, 142, 160), 2.6f);
        }

        v.Ellipse(0, -40, 11.6f, 3, Vg.Lighten(wood, 0.16f), line, 1.3f);
        v.Ellipse(0, -40, 8.6f, 2, 0, Vg.Darken(wood, 0.24f), 0.9f);
    }

    private static void Bollard(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(140, 98, 66);
        v.Ellipse(1, 0.6f, 11, 2.6f, Vg.Col(30, 20, 20, 80));
        Craft.Wood(v, -7.4f, -25, 7.4f, 0, wood, 1.6f, true);
        v.Ellipse(0, -25, 9, 3.8f, Vg.Lighten(wood, 0.16f), Ink(wood), 1.4f);
        v.Ellipse(0, -25, 5.4f, 2, 0, Vg.Darken(wood, 0.3f), 0.9f);
        var rope = Vg.Col(222, 196, 146);
        foreach (var yy in new[] { -17f, -13f })
        {
            v.Curve(-8, yy, 0, yy + 4, 8, yy, Ink(rope), 4.2f);
            v.Curve(-8, yy, 0, yy + 4, 8, yy, rope, 2.6f);
        }
    }

    private static void Crate(Ctx c, float x, float y, float s)
    {
        var v = Stand(c, x, y);
        var col = Vg.Col(200, 152, 100);
        var h = s / 2;
        v.Ellipse(2, 0.6f, h + 4, 3, Vg.Col(30, 20, 20, 70));
        Craft.Block(v, -h, -s, h, 0, 1, Vg.Darken(col, 0.16f), 1.5f, false);
        var n = 3;
        for (var i = 0; i < n; i++)
            Craft.Wood(v, -h + 2, -s + 2 + (i * (s - 4) / n), h - 2, -s + 1.4f + ((i + 1) * (s - 4) / n), Vg.Darken(col, i * 0.04f), 0.6f, false, 0.9f);
        var a = new Vector2(-h + 4, -4);
        var b = new Vector2(h - 4, -s + 4);
        v.Line(a.X, a.Y, b.X, b.Y, Ink(col), (s * 0.13f) + 2);
        v.Line(a.X, a.Y, b.X, b.Y, Vg.Lighten(col, 0.1f), s * 0.13f);
        foreach (var k in new[] { -1, 1 })
            Craft.Wood(v, k < 0 ? -h : h - (s * 0.17f), -s, k < 0 ? -h + (s * 0.17f) : h, 0, col, 0.8f, true, 1.1f);
        foreach (var yy in new[] { -s, -s * 0.17f })
            Craft.Wood(v, -h, yy, h, yy + (s * 0.17f), Vg.Lighten(col, 0.06f), 0.8f, false, 1.1f);
        foreach (var kx in new[] { -h + (s * 0.085f), h - (s * 0.085f) })
        {
            foreach (var ky in new[] { -s * 0.915f, -s * 0.085f })
                v.Circle(kx, ky, 1, Vg.Col(96, 84, 94));
        }
    }

    /// <summary>Tinaja de barro con cenefa.</summary>
    private static void Pot(Ctx c, float x, float y, uint col)
    {
        var v = Stand(c, x, y);
        var line = Ink(col);
        v.Ellipse(2, 0.4f, 14, 3, Vg.Col(30, 20, 20, 70));
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 6, -28, s * 15, -27, s * 11, -18, line, 3.8f);
            v.Curve(s * 6, -28, s * 15, -27, s * 11, -18, Vg.Darken(col, 0.06f), 2);
        }

        ReadOnlySpan<Vector2> p = [new(-7, 0), new(-12, -7), new(-14, -14), new(-12, -21), new(-6, -26), new(-6, -31), new(6, -31), new(6, -26), new(12, -21), new(14, -14), new(12, -7), new(7, 0)];
        v.Poly(p, col, line, 1.5f);
        v.Poly(new Vector2[] { new(3, -0.8f), new(6, -8), new(6, -20), new(3, -26), new(5.4f, -26), new(11.4f, -21), new(13.2f, -14), new(11.4f, -7), new(6.6f, -0.8f) }, Vg.Darken(col, 0.18f));
        v.Line(-13.4f, -17.6f, 13.4f, -17.6f, Vg.Lighten(col, 0.5f), 1.2f);
        v.Line(-13.2f, -10.6f, 13.2f, -10.6f, Vg.Lighten(col, 0.5f), 1.2f);
        for (var i = 0; i < 6; i++)
            v.Tri(-12 + (i * 4), -11.4f, -8 + (i * 4), -11.4f, -10 + (i * 4), -16.6f, i % 2 == 0 ? Vg.Lighten(col, 0.42f) : Vg.Darken(col, 0.3f));
        Craft.Round(v, -8.4f, -33.6f, 8.4f, -29.8f, 1.4f, Vg.Lighten(col, 0.1f), line, 1.2f);
        v.Curve(-7, -23, -10, -19, -10, -14, Vg.Col(255, 255, 255, 130), 1.7f);
    }

    /// <summary>Fuente de piedra con dos platos y chorros.</summary>
    private static void Fountain(Ctx c, float x, float y, float s, uint stone)
    {
        var v = Stand(c, x, y, s);
        var line = Ink(stone);
        var water = Vg.Mix(Vg.Col(70, 90, 160), Vg.Col(146, 204, 236), 0.4f + (0.6f * c.Day));
        v.Ellipse(2, 5, 60, 13, Vg.Col(30, 40, 80, 60));
        v.Ellipse(0, 2, 54, 13, Vg.Darken(stone, 0.18f), line, 1.6f);
        v.Ellipse(0, -2, 54, 13, stone, line, 1.4f);
        v.Ellipse(0, -2, 47, 10, water, line, 1.2f);
        for (var i = 0; i < 3; i++)
        {
            var k = ((c.T * 0.5f) + (i / 3f)) % 1;
            v.Ellipse(0, -1, 12 + (k * 32), 3 + (k * 6), 0, Vg.Col(255, 255, 255, (int)(170 * (1 - k))), 1.2f);
        }

        v.Poly(new Vector2[] { new(-9, 0), new(9, 0), new(5, -12), new(5, -30), new(-5, -30), new(-5, -12) }, stone, line, 1.4f);
        v.Line(-2.4f, -28, -2.4f, -12, Vg.Lighten(stone, 0.5f), 1.4f);
        v.Fan(new Vector2(0, -35), new Vector2[] { new(-22, -38), new(-14, -31), new(0, -28), new(14, -31), new(22, -38) }, Vg.Darken(stone, 0.06f), line, 1.4f);
        v.Ellipse(0, -38, 22, 5, stone, line, 1.3f);
        v.Ellipse(0, -38, 18, 3.6f, water);
        Craft.Knob(v, 0, -48, 5, Vg.Lighten(stone, 0.2f));
        v.Rect(-2.4f, -45, 2.4f, -38, stone, line, 1);
        for (var side = -1; side <= 1; side += 2)
        {
            v.Curve(side * 1, -52, side * 12, -66, side * 17, -39, Vg.Col(226, 244, 255, 190), 2);
            v.Curve(side * 21, -37, side * 32, -34, side * 35, -4, Vg.Col(226, 244, 255, 190), 2.4f);
            for (var i = 0; i < 4; i++)
            {
                var k = ((c.T * 0.9f) + (i / 4f)) % 1;
                v.Circle(side * (21 + (k * 14)), -37 + (k * k * 33), 1.3f, Craft.White);
                v.Circle(side * (2 + (k * 15)), -52 - (MathF.Sin(k * MathF.PI) * 11) + (k * 13), 1.2f, Craft.White);
            }

            v.Circle(side * 35, -4, 3, Vg.Col(255, 255, 255, 190));
        }
    }

    /// <summary>Puesto de mercado: mostrador de tablas, toldo a rayas con ondas, género a la vista y farolillo.</summary>
    private static void Stall(Ctx c, float x, float y, float w, uint wood, uint cloth, int kind)
    {
        var v = Stand(c, x, y);
        var h = w / 2;
        var line = Ink(wood);
        var trim = Craft.Linen;
        v.Ellipse(2, 1.4f, h + 8, 3.6f, Vg.Col(30, 20, 30, 70));
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * (h - 2)) - 2.4f, -84, (s * (h - 2)) + 2.4f, 0, wood, 0.8f, true, 1.1f);
        v.Rect(-h + 4, -80, h - 4, -28, Vg.WithAlpha(Vg.Darken(wood, 0.55f), 0.85f));
        Craft.Wood(v, -h + 4, -56, h - 4, -52.6f, Vg.Lighten(wood, 0.1f), 0.4f, false, 0.9f);

        // Género: arriba y en el mostrador.
        for (var row = 0; row < 2; row++)
        {
            var yy = row == 0 ? -56.4f : -30.4f;
            var n = (int)((w - 14) / 9);
            for (var i = 0; i < n; i++)
            {
                var gx = -h + 11 + (i * (w - 22) / Math.Max(1, n - 1));
                var hue = Vg.Hsv((0.02f + (((i * 2) + kind + (row * 3)) * 0.13f)) % 1, 0.55f, 0.94f);
                switch ((kind + row) % 4)
                {
                    case 0:
                        Orb(v, gx, yy - 3.4f, 4, 3.8f, hue, 0.9f);
                        v.Curve(gx, yy - 7, gx + 1, yy - 9, gx + 3, yy - 9, Vg.Col(96, 150, 80), 1.2f);
                        break;
                    case 1:
                        Craft.Block(v, gx - 3, yy - 8, gx + 3, yy, 1.6f, hue, 0.9f, false);
                        Craft.Block(v, gx - 2, yy - 10.4f, gx + 2, yy - 8, 0.6f, Vg.Col(206, 162, 112), 0.8f, false);
                        break;
                    case 2:
                        v.Ellipse(gx, yy - 2.6f, 4.4f, 3, Vg.Col(232, 178, 108), Ink(Vg.Col(232, 178, 108)), 0.9f);
                        v.Line(gx - 1.6f, yy - 4.4f, gx - 0.4f, yy - 1.4f, Vg.Col(180, 118, 66), 0.9f);
                        v.Line(gx + 1, yy - 4.4f, gx + 2.2f, yy - 1.4f, Vg.Col(180, 118, 66), 0.9f);
                        break;
                    default:
                        v.Circle(gx, yy - 4, 3.2f, hue, Ink(hue), 0.9f);
                        for (var k = 0; k < 5; k++)
                            v.Circle(gx + (MathF.Cos(k * MathF.Tau / 5) * 2.8f), yy - 4 + (MathF.Sin(k * MathF.Tau / 5) * 2.8f), 1.5f, Vg.Lighten(hue, 0.3f));
                        v.Line(gx, yy - 1, gx, yy, Vg.Col(96, 150, 80), 1.2f);
                        break;
                }
            }
        }

        // Mostrador con faldón.
        Craft.Wood(v, -h, -31, h, -26, Vg.Lighten(wood, 0.16f), 1, false, 1.3f);
        var planks = Math.Max(3, (int)(w / 11));
        for (var i = 0; i < planks; i++)
            Craft.Wood(v, -h + 2 + (i * (w - 4) / planks), -26, -h + 1.4f + ((i + 1) * (w - 4) / planks), 0, Vg.Darken(wood, Rnd(i, kind) * 0.14f), 0.5f, true, 0.9f);
        v.Fan(new Vector2(0, -20), new Vector2[] { new(-h * 0.5f, -26), new(h * 0.5f, -26), new(h * 0.36f, -16), new(0, -11), new(-h * 0.36f, -16) }, cloth, Ink(cloth), 1.1f);
        v.Star(0, -19.6f, 4.2f, trim);

        // Toldo.
        var stripes = Math.Max(5, (int)(w / 11)) | 1;
        var d = (w + 12) / stripes;
        for (var i = 0; i < stripes; i++)
        {
            var x0 = -h - 6 + (i * d);
            var k0 = (-h + 4) + (i * (w - 8) / stripes);
            var k1 = (-h + 4) + ((i + 1) * (w - 8) / stripes);
            var col = i % 2 == 0 ? cloth : trim;
            v.Ellipse(x0 + (d / 2), -77.6f, d / 2, 4.6f, Vg.Darken(col, 0.1f), Ink(cloth), 1);
            v.Poly(new Vector2[] { new(k0, -97), new(k1, -97), new(x0 + d, -78), new(x0, -78) }, col, Ink(cloth), 0.9f);
        }

        Craft.Round(v, -h + 2, -99.6f, h - 2, -95.6f, 1.2f, Vg.Lighten(wood, 0.1f), line, 1.1f);
        Lantern(c, x, y - 64, Vg.Lighten(Warm, 0.1f));
    }

    /// <summary>Colina de cactus y mesetas del desierto: roca por capas.</summary>
    private static void Mesa(Ctx c, float x, float y, float half, float h, uint rock)
    {
        var v = Stand(c, x, y);
        var line = Ink(rock);
        ReadOnlySpan<Vector2> p = [new(-half * 1.25f, 0), new(-half * 1.02f, -h * 0.4f), new(-half * 0.94f, -h * 0.72f), new(-half * 0.8f, -h * 0.94f), new(-half * 0.6f, -h), new(half * 0.62f, -h * 1.02f), new(half * 0.84f, -h * 0.94f), new(half * 0.96f, -h * 0.66f), new(half * 1.1f, -h * 0.34f), new(half * 1.36f, 0)];
        v.Fan(new Vector2(0, -h * 0.4f), p, rock, line, 1.4f);
        v.Fan(new Vector2(half * 0.7f, -h * 0.4f), new Vector2[] { new(half * 0.3f, -h * 1.0f), new(half * 0.62f, -h), new(half * 0.82f, -h * 0.92f), new(half * 0.94f, -h * 0.66f), new(half * 1.08f, -h * 0.34f), new(half * 1.32f, 0), new(half * 0.46f, 0), new(half * 0.5f, -h * 0.5f) }, Vg.Darken(rock, 0.17f));
        foreach (var (k, a) in new[] { (0.9f, 0.3f), (0.74f, -0.2f), (0.56f, 0.24f), (0.36f, -0.16f), (0.18f, 0.2f) })
        {
            var w = half * (1.2f - (k * 0.42f));
            v.Curve(-w * 0.94f, -h * k, 0, (-h * k) + 4, w * 0.96f, -h * k, Vg.WithAlpha(a > 0 ? Vg.Lighten(rock, 0.34f) : Vg.Darken(rock, 0.3f), 0.75f), 2.2f);
        }

        for (var i = 0; i < 4; i++)
            v.Curve(half * (-0.7f + (i * 0.42f)), -h * 0.96f, half * (-0.8f + (i * 0.44f)), -h * 0.6f, half * (-0.76f + (i * 0.46f)), -h * (0.4f - (i % 2 * 0.2f)), Vg.WithAlpha(Vg.Darken(rock, 0.4f), 0.5f), 1.2f);
        v.Curve(-half * 0.6f, -h, 0, (-h * 1.02f) - 1, half * 0.62f, -h * 1.02f, Vg.Lighten(rock, 0.4f), 2);
    }

    /// <summary>Torre con cúpula de cebolla dorada y remate.</summary>
    private static void DomeTower(Ctx c, float x, float y, float half, float h, uint wall, uint dome)
    {
        var v = Stand(c, x, y);
        var line = Ink(wall);
        v.Rect(-half, -h, half, 0, wall, line, 1.3f);
        v.Rect(half * 0.4f, -h, half - 0.6f, 0, Vg.WithAlpha(Vg.Darken(wall, 0.3f), 0.45f));
        for (var i = 0; i < 10; i++)
        {
            var (bx, by) = (-half + 2 + (Rnd(i, (int)x) * (half * 1.5f)), -h + 6 + (i * (h - 8) / 10));
            v.Rect(bx, by, bx + 5, by + 2.4f, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(wall, 0.16f) : Vg.Lighten(wall, 0.4f), 0.7f));
        }

        Pane(c, v, 0, -h * 0.4f, half * 0.62f, h * 0.26f, Vg.Lighten(wall, 0.24f), true);
        Craft.Round(v, -half - 3, -h - 3, half + 3, -h + 2, 1, Vg.Lighten(wall, 0.16f), line, 1.1f);
        for (var i = -2; i <= 2; i++)
            v.Circle(i * half * 0.42f, -h - 0.4f, half * 0.07f, Vg.Col(96, 160, 176));
        var gl = Ink(dome);
        ReadOnlySpan<Vector2> p = [new(-half * 0.8f, -h - 3), new(-half * 1.08f, -h - (half * 0.6f)), new(-half * 0.94f, -h - (half * 1.1f)), new(-half * 0.4f, -h - (half * 1.6f)), new(0, -h - (half * 2.1f)), new(half * 0.4f, -h - (half * 1.6f)), new(half * 0.94f, -h - (half * 1.1f)), new(half * 1.08f, -h - (half * 0.6f)), new(half * 0.8f, -h - 3)];
        v.Fan(new Vector2(0, -h - (half * 0.7f)), p, dome, gl, 1.4f);
        foreach (var k in new[] { -0.55f, 0, 0.55f })
            v.Curve(k * half * 0.9f, -h - 3, k * half * 1.6f, -h - (half * 0.9f), 0, -h - (half * 1.98f), Vg.WithAlpha(Vg.Darken(dome, 0.26f), 0.8f), 1);
        v.Curve(-half * 0.8f, -h - (half * 0.6f), -half * 0.76f, -h - (half * 1.04f), -half * 0.36f, -h - (half * 1.44f), Vg.Lighten(dome, 0.7f), MathF.Max(1.2f, half * 0.09f));
        v.Line(0, -h - (half * 2.1f), 0, -h - (half * 2.1f) - 7, gl, 1.6f);
        v.Arc(0, -h - (half * 2.1f) - 9, 3, 3, -0.6f, 3.8f, Craft.Gold, 1.6f);
    }

    /// <summary>Banderines de tela con ondas, de lado a lado.</summary>
    private static void Bunting(Ctx c, float x0, float x1, float y, float sag)
    {
        var v = c.Vg;
        var n = Math.Max(3, (int)((x1 - x0) / 26));
        v.Curve(x0, y, (x0 + x1) / 2, y + (sag * 2), x1, y, Vg.Col(120, 86, 76), 2);
        v.Curve(x0, y, (x0 + x1) / 2, y + (sag * 2), x1, y, Vg.Col(214, 180, 142), 0.9f);
        for (var i = 1; i < n; i++)
        {
            var f = i / (float)n;
            var sway = MathF.Sin((c.T * 1.6f) + i) * 0.12f;
            var p = v.At(new Vector2(x0 + ((x1 - x0) * f), y + (4 * f * (1 - f) * sag)), sway + ((0.5f - f) * sag * 0.012f));
            var col = Vg.Hsv(((i * 0.19f) + 0.95f) % 1f, 0.42f, 0.97f);
            p.Tri(-7.4f, 0, 7.4f, 0, 0, 16, col, Ink(col), 1.1f);
            p.Tri(1.4f, 0.8f, 6.4f, 0.8f, 0.2f, 14, Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.4f));
            if (i % 3 == 0)
                p.Heart(0, 5, 2.4f, Craft.Linen);
            else if (i % 3 == 1)
                p.Star(0, 5, 3, Craft.Linen);
            else
                p.Circle(0, 4.6f, 1.9f, Craft.Linen);
        }
    }
}
