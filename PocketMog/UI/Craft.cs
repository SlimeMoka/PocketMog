using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Piezas de carpintería y costura que comparten los muebles, los fondos y el huerto: tablas, patas, cojines, marcos, macetas, llamas...</summary>
internal static class Craft
{
    public static readonly uint L = MogPainter.Line;
    public static readonly uint Oak = Vg.Col(196, 136, 84);
    public static readonly uint Walnut = Vg.Col(146, 94, 58);
    public static readonly uint Gold = Vg.Col(248, 206, 98);
    public static readonly uint White = Vg.Col(255, 255, 255);
    public static readonly uint Linen = Vg.Col(252, 248, 238);

    /// <summary>Pasa una curva suave y cerrada por los puntos dados (para telas y cosas mullidas).</summary>
    public static Vector2[] Soft(params Vector2[] p)
    {
        const int n = 7;
        var o = new Vector2[p.Length * n];
        for (var i = 0; i < p.Length; i++)
        {
            var (a, b, c, d) = (p[(i + p.Length - 1) % p.Length], p[i], p[(i + 1) % p.Length], p[(i + 2) % p.Length]);
            for (var k = 0; k < n; k++)
                o[(i * n) + k] = Spline(a, b, c, d, k / (float)n);
        }

        return o;
    }

    private static Vector2 Spline(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        => 0.5f * ((2 * b) + ((c - a) * t) + (((2 * a) - (5 * b) + (4 * c) - d) * t * t) + (((3 * b) - a - (3 * c) + d) * t * t * t));

    /// <summary>Sombra en el suelo.</summary>
    public static void Shadow(Vg v, float x, float y, float rx, float ry = 3.6f)
    {
        v.Soft(x, y, rx * 1.14f, ry * 1.2f, Vg.Col(44, 24, 44), 0.4f, 0.25f);
    }

    /// <summary>Rectángulo de esquinas redondeadas.</summary>
    public static void Round(Vg v, float x0, float y0, float x1, float y1, float r, uint fill, uint line = 0, float thick = 1.4f)
    {
        Span<Vector2> pts = stackalloc Vector2[16];
        RoundPts(pts, x0, y0, x1, y1, r);
        v.Poly(pts, fill, line, thick);
    }

    private static void RoundPts(Span<Vector2> pts, float x0, float y0, float x1, float y1, float r)
    {
        r = MathF.Max(0.01f, MathF.Min(r, MathF.Min(x1 - x0, y1 - y0) / 2));
        for (var c = 0; c < 4; c++)
        {
            var cx = c is 0 or 3 ? x0 + r : x1 - r;
            var cy = c < 2 ? y0 + r : y1 - r;
            for (var i = 0; i < 4; i++)
            {
                var (sin, cos) = MathF.SinCos(MathF.PI + (c * MathF.PI / 2) + (i * MathF.PI / 6));
                pts[(c * 4) + i] = new Vector2(cx + (cos * r), cy + (sin * r));
            }
        }
    }

    /// <summary>Bloque con volumen: sombra abajo y a la derecha, y un brillo arriba a la izquierda.</summary>
    public static void Block(Vg v, float x0, float y0, float x1, float y1, float r, uint col, float thick = 1.5f, bool shine = true)
    {
        var d = MathF.Min(2.4f, MathF.Min(x1 - x0, y1 - y0) * 0.16f);
        Round(v, x0, y0, x1, y1, r, Vg.Fine ? col : Vg.Darken(col, 0.2f), L, thick);
        if (!Vg.Fine)
            Round(v, x0 + 0.7f, y0 + 0.7f, x1 - d, y1 - d, r, col);
        if (shine && x1 - x0 > 7 && y1 - y0 > 4)
            v.Line(x0 + r + 1.4f, y0 + 1.7f, x0 + r + 1.4f + ((x1 - x0 - (r * 2)) * 0.55f), y0 + 1.7f, Vg.Lighten(col, 0.34f), 1);
    }

    /// <summary>Tabla de madera con sus vetas y algún nudo.</summary>
    public static void Wood(Vg v, float x0, float y0, float x1, float y1, uint col, float r = 1.2f, bool upright = false, float thick = 1.5f)
    {
        Block(v, x0, y0, x1, y1, r, col, thick);
        var grain = Vg.Darken(col, 0.24f);
        var (w, h) = (x1 - x0, y1 - y0);
        if (upright)
        {
            var n = Math.Clamp((int)(w / 5), 1, 6);
            for (var i = 0; i < n; i++)
            {
                var x = x0 + ((i + 0.6f) * w / n);
                var (a, b) = (y0 + (h * (0.1f + (i * 0.37f % 0.3f))), y1 - (h * (0.08f + (i * 0.23f % 0.34f))));
                v.Curve(x, a, x + (i % 2 == 0 ? 0.9f : -0.9f), (a + b) / 2, x, b, grain, 0.8f);
            }
        }
        else
        {
            var n = Math.Clamp((int)(h / 4.5f), 1, 6);
            for (var i = 0; i < n; i++)
            {
                var y = y0 + ((i + 0.62f) * h / n);
                var (a, b) = (x0 + (w * (0.06f + (i * 0.37f % 0.3f))), x1 - (w * (0.06f + (i * 0.23f % 0.34f))));
                v.Curve(a, y, (a + b) / 2, y + (i % 2 == 0 ? 0.9f : -0.9f), b, y, grain, 0.8f);
            }
        }

        if (w > 16 && h > 16)
        {
            var k = new Vector2(x0 + (w * 0.68f), y0 + (h * 0.36f));
            v.Ellipse(k.X, k.Y, upright ? 1.3f : 2.2f, upright ? 2.2f : 1.3f, grain);
            v.Ellipse(k.X, k.Y, upright ? 0.6f : 1.1f, upright ? 1.1f : 0.6f, Vg.Darken(col, 0.42f));
        }
    }

    /// <summary>Pata torneada de <paramref name="y0"/> (arriba) a <paramref name="y1"/> (suelo).</summary>
    public static void Leg(Vg v, float x, float y0, float y1, float w, uint col, float lean = 0)
    {
        var h = y1 - y0;
        v.Poly(new Vector2[] { new(x - (w / 2), y0), new(x + (w / 2), y0), new(x + (w * 0.3f) + lean, y1), new(x - (w * 0.3f) + lean, y1) }, col, L, 1.3f);
        v.Line(x - (w * 0.18f), y0 + (h * 0.16f), x - (w * 0.1f) + lean, y1 - (h * 0.14f), Vg.Lighten(col, 0.3f), w * 0.2f);
        if (h > 7)
            Round(v, x - (w * 0.62f) + (lean * 0.3f), y0 + (h * 0.26f), x + (w * 0.62f) + (lean * 0.3f), y0 + (h * 0.26f) + MathF.Min(2.6f, h * 0.2f), 1, Vg.Lighten(col, 0.14f), L, 0.9f);
    }

    /// <summary>Bola o tirador de latón con su brillo.</summary>
    public static void Knob(Vg v, float x, float y, float r, uint col = 0)
    {
        col = col == 0 ? Gold : col;
        v.Circle(x, y, r, Vg.Darken(col, 0.16f), L, MathF.Min(1.2f, r * 0.42f));
        v.Circle(x - (r * 0.14f), y - (r * 0.16f), r * 0.7f, col);
        v.Circle(x - (r * 0.32f), y - (r * 0.36f), r * 0.28f, Vg.Lighten(col, 0.7f));
    }

    /// <summary>Almohada o cojín mullido, con las puntas hacia fuera y una costura.</summary>
    public static void Pillow(Vg v, float x, float y, float w, float h, uint col, uint trim = 0, float turn = 0)
    {
        var p = v.At(new Vector2(x, y), turn);
        Span<Vector2> pts = stackalloc Vector2[20];
        for (var i = 0; i < 20; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / 20);
            var f = 1 + (0.17f * MathF.Pow(MathF.Abs(MathF.Sin(i * MathF.Tau / 10)), 1.6f));
            pts[i] = new Vector2(cos * w * f, sin * h * f);
        }

        MogPainter.Solid(p, Vector2.Zero, pts, col, Vg.Darken(col, 0.13f), L, 1.3f, 0.88f, -0.4f, -0.6f);
        if (trim != 0)
            p.Outline(Shrink(pts, 0.86f), trim, 0.9f);
        p.Curve(-w * 0.92f, -h * 0.72f, -w * 0.66f, -h * 0.4f, -w * 0.5f, -h * 0.34f, Vg.Darken(col, 0.24f), 0.8f);
        p.Curve(w * 0.92f, h * 0.72f, w * 0.66f, h * 0.44f, w * 0.52f, h * 0.38f, Vg.Darken(col, 0.24f), 0.8f);
        p.Curve(-w * 0.4f, -h * 0.62f, 0, -h * 0.78f, w * 0.34f, -h * 0.62f, Vg.Lighten(col, 0.6f), 1);
    }

    private static Vector2[] Shrink(ReadOnlySpan<Vector2> pts, float k)
    {
        var o = new Vector2[pts.Length];
        for (var i = 0; i < o.Length; i++)
            o[i] = pts[i] * k;
        return o;
    }

    /// <summary>Puntadas de <paramref name="a"/> a <paramref name="b"/>.</summary>
    public static void Stitch(Vg v, Vector2 a, Vector2 b, uint col, float step = 3)
    {
        var len = Vector2.Distance(a, b);
        var n = Math.Max(1, (int)(len / step));
        var d = (b - a) / n;
        for (var i = 0; i < n; i++)
        {
            var p = a + (d * (i + 0.2f));
            var q = a + (d * (i + 0.75f));
            v.Line(p.X, p.Y, q.X, q.Y, col, 0.8f);
        }
    }

    /// <summary>
    /// Colcha que cae por delante: la parte de arriba (<paramref name="top"/>) y el borde ondulado que cuelga hasta <paramref name="drop"/>.
    /// <paramref name="kind"/>: 0 rombos con flores, 1 cuadros, 2 rayas, 3 retales.
    /// </summary>
    public static void Quilt(Vg v, float x0, float x1, float top, float drop, uint col, uint trim, int kind)
    {
        const int waves = 5;
        Span<Vector2> pts = stackalloc Vector2[(waves * 4) + 3];
        pts[0] = new Vector2(x0 + 1.5f, top);
        pts[1] = new Vector2(x1 - 2, top);
        for (var i = 0; i <= waves * 4; i++)
        {
            var k = i / (waves * 4f);
            pts[2 + i] = new Vector2(x1 - ((x1 - x0) * k), drop - 1.4f + (MathF.Abs(MathF.Sin(k * waves * MathF.PI)) * 2.4f));
        }

        var mid = new Vector2((x0 + x1) / 2, (top + drop) / 2);
        MogPainter.Solid(v, mid, pts, col, Vg.Darken(col, 0.2f), L, 1.4f, 0.95f, -0.3f, -0.8f);
        var w = x1 - x0;
        var h = drop - top;
        var soft = Vg.Lighten(col, 0.26f);
        var deep = Vg.Darken(col, 0.2f);
        switch (kind)
        {
            case 0:
                for (var x = x0 + 5; x < x1 - 5; x += 9)
                {
                    v.Line(x, top + 3.4f, MathF.Min(x + 7, x1 - 3), drop - 3.6f, soft, 0.8f);
                    v.Line(MathF.Min(x + 7, x1 - 3), top + 3.4f, x, drop - 3.6f, soft, 0.8f);
                    if (x + 3.5f < x1 - 4)
                        MogPainter.Blossom(v, x + 3.5f, mid.Y, 2.1f, trim, Gold, Vg.WithAlpha(L, 0.4f));
                }

                break;
            case 1:
                for (var x = x0 + 5; x < x1 - 3; x += 7)
                    v.Line(x, top + 2.6f, x, drop - 2, deep, 1.6f);
                for (var y = top + 5; y < drop - 2; y += 5)
                    v.Line(x0 + 2, y, x1 - 3, y, Vg.WithAlpha(trim, 0.8f), 1);
                break;
            case 2:
                for (var x = x0 + 6; x < x1 - 4; x += 9)
                {
                    v.Line(x, top + 2.6f, x, drop - 2, trim, 2.4f);
                    v.Line(x + 3, top + 2.6f, x + 3, drop - 2, soft, 0.8f);
                }

                break;
            default:
            {
                var i = 0;
                for (var x = x0 + 2.4f; x < x1 - 6; x += 7.4f)
                {
                    for (var y = top + 3; y < drop - 6; y += 6.6f)
                    {
                        var c = (i++ % 4) switch { 0 => soft, 1 => trim, 2 => deep, _ => Vg.Mix(col, Gold, 0.5f) };
                        Round(v, x, y, MathF.Min(x + 6.4f, x1 - 3), MathF.Min(y + 5.8f, drop - 2.4f), 1, c);
                    }
                }

                break;
            }
        }

        // Vuelta de la sábana, con su puntilla.
        Block(v, x0 - 1, top - 2.6f, x0 + MathF.Min(7, w * 0.16f), drop - (h * 0.16f), 1.6f, Linen, 1.2f, false);
        for (var y = top + 1; y < drop - (h * 0.3f); y += 3)
            v.Circle(x0 + MathF.Min(7, w * 0.16f) - 1.5f, y, 0.7f, trim);
    }

    /// <summary>Marco con moldura, ingletes y hueco interior de <paramref name="inside"/>.</summary>
    public static void Frame(Vg v, float x0, float y0, float x1, float y1, float w, uint col, uint inside)
    {
        Round(v, x0, y0, x1, y1, 1.6f, Vg.Darken(col, 0.18f), L, 1.6f);
        v.Poly(new Vector2[] { new(x0 + 0.8f, y0 + 0.8f), new(x1 - 0.8f, y0 + 0.8f), new(x1 - w, y0 + w), new(x0 + w, y0 + w) }, Vg.Lighten(col, 0.18f));
        v.Poly(new Vector2[] { new(x0 + 0.8f, y0 + 0.8f), new(x0 + w, y0 + w), new(x0 + w, y1 - w), new(x0 + 0.8f, y1 - 0.8f) }, col);
        v.Rect(x0 + w, y0 + w, x1 - w, y1 - w, inside, L, 1.2f);
        var o = w * 0.45f;
        v.Outline(new Vector2[] { new(x0 + o, y0 + o), new(x1 - o, y0 + o), new(x1 - o, y1 - o), new(x0 + o, y1 - o) }, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.8f), 0.9f);
        foreach (var (x, y) in new[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1) })
            v.Line(x, y, x + (x < x1 ? w : -w), y + (y < y1 ? w : -w), Vg.Darken(col, 0.34f), 0.8f);
    }

    /// <summary>Maceta con labio, sombra y una cenefa. <paramref name="y"/> es la base.</summary>
    public static void Pot(Vg v, float x, float y, float top, float bottom, float h, uint col, uint band = 0)
    {
        MogPainter.Solid(v, new Vector2(x, y - (h * 0.45f)), new Vector2[] { new(x - top, y - h + 2), new(x + top, y - h + 2), new(x + bottom, y - 1), new(x + (bottom * 0.7f), y), new(x - (bottom * 0.7f), y), new(x - bottom, y - 1) }, col, Vg.Darken(col, 0.22f), L, 1.4f, 0.9f, -0.6f, -0.4f);
        if (band != 0)
        {
            var yy = y - (h * 0.42f);
            var half = bottom + ((top - bottom) * 0.42f) - 1;
            for (var i = -2; i < 2; i++)
                v.Line(x + (i * half / 2), yy + (i % 2 == 0 ? 1.4f : -1.4f), x + ((i + 1) * half / 2), yy + (i % 2 == 0 ? -1.4f : 1.4f), band, 1.3f);
        }

        Block(v, x - top - 1.8f, y - h - 1.6f, x + top + 1.8f, y - h + 3.2f, 1.6f, Vg.Lighten(col, 0.08f), 1.4f);
        v.Curve(x - (top * 0.66f), y - h + 5.6f, x - (top * 0.68f), y - (h * 0.5f), x - (bottom * 0.62f), y - (h * 0.24f), Vg.WithAlpha(White, 0.45f), 1.5f);
        v.Ellipse(x, y - h - 0.4f, top * 0.86f, 1.5f, Vg.Col(92, 62, 48));
    }

    /// <summary>Llama en capas, con la base en (x, y).</summary>
    public static void Flame(Vg v, float x, float y, float w, float h, float t, float seed = 0)
    {
        void Tongue(float k, uint col, float s)
        {
            var ww = w * k;
            var hh = h * k * (0.92f + (0.08f * MathF.Sin((t * 11) + s)));
            var tip = x + (MathF.Sin((t * 6) + s) * ww * 0.3f);
            Span<Vector2> b = stackalloc Vector2[7] { new(x - (ww * 0.5f), y), new(x - ww, y - (hh * 0.2f)), new(x - (ww * 0.6f), y - (hh * 0.55f)), new(tip, y - hh), new(x + (ww * 0.64f), y - (hh * 0.5f)), new(x + ww, y - (hh * 0.18f)), new(x + (ww * 0.5f), y) };
            if (v.Rich && Vg.Fine && ww * v.Scale > 3)
                v.Fan(new Vector2(x, y - (hh * 0.25f)), Soft(b.ToArray()), col);
            else
                v.Fan(new Vector2(x, y - (hh * 0.25f)), b, col);
        }

        if (v.Rich && w * v.Scale > 5)
            v.Soft(x, y - (h * 0.4f), w * 1.9f, h * 0.86f, Vg.Col(255, 150, 60), 0.34f);
        Tongue(1, Vg.Col(244, 108, 58), seed);
        Tongue(0.7f, Vg.Col(255, 178, 76), seed + 0.8f);
        Tongue(0.4f, Vg.Col(255, 242, 176), seed + 1.9f);
        if (v.Rich && w * v.Scale > 5)
            v.Soft(x, y - (h * 0.1f), w * 0.42f, h * 0.16f, Vg.Col(255, 255, 240), 0.9f);
    }

    /// <summary>Vela con su gota de cera; la mecha queda en y - h. Devuelve dónde está la llama.</summary>
    public static Vector2 Candle(Vg v, float x, float y, float r, float h, float t, float seed = 0)
    {
        Block(v, x - r, y - h, x + r, y, r * 0.5f, Vg.Col(253, 246, 226), 1.1f, false);
        v.Line(x + (r * 0.5f), y - h + 0.6f, x + (r * 0.5f), y - (h * 0.55f), Vg.Col(255, 255, 250), r * 0.6f);
        v.Line(x, y - h, x, y - h - 1.6f, L, 0.8f);
        v.Circle(x, y - h - 4, 6, Vg.Col(255, 214, 120, 44));
        Flame(v, x, y - h - 1, r * 0.8f, 6, t, seed);
        return new Vector2(x, y - h - 4);
    }

    /// <summary>Alfombra ovalada con cenefa, brillo de pelo y flecos en los extremos.</summary>
    public static void Rug(Vg v, float rx, float ry, uint col, uint trim, bool fringe = true)
    {
        if (fringe)
        {
            foreach (var s in new[] { -1, 1 })
            {
                for (var i = -4; i <= 4; i++)
                {
                    var a = i * 0.15f;
                    var (sin, cos) = MathF.SinCos(a);
                    v.Line(s * cos * rx, sin * ry, s * ((cos * rx) + 5), (sin * ry * 1.3f) + 0.8f, L, 2);
                    v.Line(s * cos * rx, sin * ry, s * ((cos * rx) + 4.6f), (sin * ry * 1.3f) + 0.8f, trim, 1.1f);
                }
            }
        }

        v.Ellipse(0, 1, rx, ry, Vg.Darken(col, 0.34f), L, 1.5f);
        v.Ellipse(0, 0, rx - 0.8f, ry - 0.6f, col);
        v.Ellipse(0, 0, rx * 0.88f, ry * 0.84f, 0, trim, 1.8f);
        v.Ellipse(0, 0, rx * 0.82f, ry * 0.77f, 0, Vg.WithAlpha(trim, 0.55f), 0.8f);
    }

    /// <summary>Paño colgado con la parte de abajo en punta(s), que ondea <paramref name="wave"/>.</summary>
    public static void Pennant(Vg v, float half, float y0, float y1, float cut, uint col, uint trim, float wave)
    {
        var pts = new Vector2[] { new(-half, y0), new(half, y0), new(half + (wave * 0.4f), (y0 + y1) / 2), new(half + wave, y1), new(wave * 0.8f, y1 + cut), new(-half + wave, y1), new(-half + (wave * 0.4f), (y0 + y1) / 2) };
        MogPainter.Solid(v, new Vector2(wave * 0.4f, (y0 + y1) / 2), pts, col, Vg.Darken(col, 0.2f), L, 1.5f, 0.95f, -0.4f, -0.4f);
        var m = new Vector2(wave * 0.4f, (y0 + y1) / 2);
        var rim = new Vector2[pts.Length];
        for (var i = 0; i < pts.Length; i++)
            rim[i] = m + ((pts[i] - m) * new Vector2(0.86f, 0.93f));
        v.Outline(rim, trim, 1.5f);
        v.Curve(-half * 0.5f, y0 + 2, (-half * 0.4f) + wave, (y0 + y1) / 2, (-half * 0.5f) + wave, y1 - 2, Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.6f), 1.2f);
        v.Curve(half * 0.55f, y0 + 2, (half * 0.45f) + wave, (y0 + y1) / 2, (half * 0.55f) + wave, y1 - 2, Vg.WithAlpha(Vg.Lighten(col, 0.4f), 0.5f), 1.2f);
        foreach (var x in new[] { -half + wave, half + wave })
        {
            v.Line(x, y1, x, y1 + 4, trim, 1.6f);
            v.Circle(x, y1 + 1, 1.3f, trim, L, 0.7f);
        }
    }

    /// <summary>Barra de cortina o estandarte con remates.</summary>
    public static void Rod(Vg v, float half, float y, uint col)
    {
        v.Line(-half, y, half, y, L, 4.6f);
        v.Line(-half, y, half, y, col, 2.8f);
        v.Line(-half, y - 0.7f, half, y - 0.7f, Vg.Lighten(col, 0.35f), 0.8f);
        Knob(v, -half - 1, y, 3);
        Knob(v, half + 1, y, 3);
    }

    /// <summary>Copa o trofeo; origen de la base en (x, y).</summary>
    public static void Cup(Vg v, float x, float y, float k, uint col)
    {
        var c = v.At(new Vector2(x, y), 0, k);
        foreach (var s in new[] { -1, 1 })
        {
            c.Arc(s * 7, -17, 4, 4.6f, 0, MathF.Tau, L, 2.6f);
            c.Arc(s * 7, -17, 4, 4.6f, 0, MathF.Tau, col, 1.3f);
        }

        Block(c, -5, -4, 5, 0, 0.8f, Vg.Darken(col, 0.12f), 1.1f, false);
        c.Rect(-1.4f, -10, 1.4f, -4, Vg.Darken(col, 0.1f), L, 1);
        MogPainter.Solid(c, new Vector2(0, -17), new Vector2[] { new(-8, -23), new(8, -23), new(7, -15), new(4, -10.6f), new(0, -9.4f), new(-4, -10.6f), new(-7, -15) }, col, Vg.Darken(col, 0.22f), L, 1.3f, 0.88f, -0.5f, -0.3f);
        c.Ellipse(0, -23, 8, 1.8f, Vg.Darken(col, 0.3f), L, 1);
        c.Curve(-5, -20.6f, -5, -15.6f, -2.8f, -12.6f, Vg.Lighten(col, 0.7f), 1.3f);
        c.Star(0.6f, -16.4f, 2.6f, Vg.Lighten(col, 0.55f));
    }

    /// <summary>Nubecita mullida con volumen: bolas de <paramref name="puffs"/> (x, y, radio).</summary>
    public static void Cloud(Vg v, ReadOnlySpan<Vector3> puffs, uint col, uint shade, uint line)
    {
        foreach (var p in puffs)
            v.Circle(p.X, p.Y, p.Z + 1, line);
        foreach (var p in puffs)
            v.Circle(p.X, p.Y, p.Z - 0.4f, shade);
        foreach (var p in puffs)
            v.Circle(p.X - (p.Z * 0.08f), p.Y - (p.Z * 0.16f), p.Z * 0.84f, col);
    }

    /// <summary>Botones de capitoné en rombo.</summary>
    public static void Tufted(Vg v, float x0, float y0, float x1, float y1, int cols, int rows, uint col, uint button)
    {
        var deep = Vg.Darken(col, 0.24f);
        var dx = (x1 - x0) / cols;
        var dy = (y1 - y0) / rows;
        for (var r = 0; r <= rows; r++)
        {
            for (var c = 0; c < cols + (r % 2); c++)
            {
                var x = x0 + ((c + (r % 2 == 0 ? 0.5f : 0)) * dx);
                var y = y0 + (r * dy);
                if (r < rows)
                {
                    if (x - (dx / 2) >= x0 - 0.1f)
                        v.Line(x, y, x - (dx / 2), y + dy, deep, 0.8f);
                    if (x + (dx / 2) <= x1 + 0.1f)
                        v.Line(x, y, x + (dx / 2), y + dy, deep, 0.8f);
                }
            }
        }

        for (var r = 0; r <= rows; r++)
        {
            for (var c = 0; c < cols + (r % 2); c++)
                Knob(v, x0 + ((c + (r % 2 == 0 ? 0.5f : 0)) * dx), y0 + (r * dy), 1.2f, button);
        }
    }

    /// <summary>Dos notas que suben (música sonando).</summary>
    public static void Notes(Vg v, float x, float y, float time, float size = 17)
    {
        for (var i = 0; i < 2; i++)
        {
            var f = ((time * 0.4f) + (i * 0.5f)) % 1;
            PaissaPainter.NoteAt(v, x + (i * 12) + (MathF.Sin((time * 2.4f) + i) * 3), y - (f * 26), Vg.WithAlpha(i == 0 ? Vg.Col(120, 80, 170) : Vg.Col(222, 96, 140), 1 - f), size, twin: i == 1);
        }
    }
}
