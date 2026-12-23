using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Con lo que se modelan los peces: cuerpos con todos sus tonos, aletas con radios, ojos con iris, escamas y adornos.</summary>
public static partial class FishPainter
{
    private static readonly uint Snow = Vg.Col(255, 255, 255);

    private static readonly uint Deep = Vg.Col(34, 30, 74);

    /// <summary>Hay sitio para lo menudo (escamas, radios, poros).</summary>
    private static bool Near(Vg v) => !dark && v.Scale > 1.75f;

    private static uint Edge(uint col) => dark ? L : Vg.Mix(MogPainter.Line, Vg.Darken(col, 0.62f), 0.55f);

    // ---------------- Cuerpos ----------------

    /// <summary>Alturas del cuerpo en las que cambia el tono: -1 el lomo, 1 la tripa.</summary>
    private static ReadOnlySpan<float> Rows => [-1, -0.84f, -0.6f, -0.34f, -0.06f, 0.18f, 0.4f, 0.62f, 0.84f, 1];

    /// <summary>La luz que le toca a un color según la altura del cuerpo en la que está.</summary>
    private static uint Lit(uint col, float s) => s switch
    {
        <= -0.95f => Vg.Mix(Vg.Darken(col, 0.4f), Deep, 0.18f),
        <= -0.75f => Vg.Mix(Vg.Darken(col, 0.2f), Deep, 0.06f),
        <= -0.5f => Vg.Lighten(col, 0.2f),
        <= -0.25f => Vg.Lighten(col, 0.1f),
        <= 0.3f => col,
        <= 0.7f => Vg.Darken(col, 0.05f),
        <= 0.9f => Vg.Mix(Vg.Darken(col, 0.14f), Deep, 0.05f),
        _ => Vg.Mix(Vg.Darken(col, 0.3f), Vg.Col(120, 110, 190), 0.24f),
    };

    /// <summary>De lomo a tripa sin corte.</summary>
    private static uint Coat(uint body, uint belly, float s) => Lit(Vg.Mix(body, belly, Math.Clamp((s + 0.02f) / 0.52f, 0, 1)), s);

    /// <summary>Un cuerpo: de u = 0 (cola) a 1 (morro) y de s = -1 (lomo) a 1 (tripa), con el color que le toque a cada punto.</summary>
    private static void Model(Vg v, int n, ReadOnlySpan<float> rows, Func<float, float, Vector2> at, Func<float, float, uint> col, uint line, float thick = 1.1f)
    {
        var m = rows.Length;
        Span<Vector2> pts = stackalloc Vector2[(n + 1) * m];
        Span<uint> cs = stackalloc uint[(n + 1) * m];
        for (var j = 0; j < m; j++)
        {
            for (var i = 0; i <= n; i++)
            {
                var u = i / (float)n;
                pts[(j * (n + 1)) + i] = at(u, rows[j]);
                cs[(j * (n + 1)) + i] = dark ? Shade : col(u, rows[j]);
            }
        }

        v.Sheet(n + 1, m, pts, cs);
        if (thick <= 0)
            return;
        Span<Vector2> rim = stackalloc Vector2[(n + 1) * 2];
        for (var i = 0; i <= n; i++)
        {
            rim[i] = pts[i];
            rim[(n * 2) + 1 - i] = pts[((m - 1) * (n + 1)) + i];
        }

        v.Outline(rim, line, thick);
    }

    /// <summary>Franja que rodea el cuerpo, con el borde blando y la misma luz que él.</summary>
    private static void Belt(Vg v, Func<float, float, Vector2> at, float u, float w, uint col, float low = 0.72f, float lean = 0.03f)
    {
        ReadOnlySpan<float> ss = [-0.97f, -0.7f, -0.35f, 0, 0.32f, 0.6f, 1];
        ReadOnlySpan<float> us = [-0.62f, -0.42f, 0.42f, 0.62f];
        Span<Vector2> pts = stackalloc Vector2[ss.Length * 4];
        Span<uint> cs = stackalloc uint[ss.Length * 4];
        for (var j = 0; j < ss.Length; j++)
        {
            var s = ss[j] < 0 ? ss[j] : ss[j] * low;
            var thin = 1 - (MathF.Max(0, s) * 0.62f);
            var a = 1 - (0.75f * MathF.Max(0, s / MathF.Max(0.1f, low)));
            for (var i = 0; i < 4; i++)
            {
                pts[(j * 4) + i] = at(Math.Clamp(u + (us[i] * w * thin) - (MathF.Abs(s) * lean), 0.005f, 0.995f), s);
                cs[(j * 4) + i] = Vg.WithAlpha(Lit(col, s), i is 0 or 3 ? 0 : 0.94f * a);
            }
        }

        v.Sheet(4, ss.Length, pts, cs);
    }

    /// <summary>Luz mojada del lomo.</summary>
    private static void Gleam(Vg v, Func<float, float, Vector2> at, float u0, float u1, float s = -0.62f, float w = 0.9f)
    {
        if (dark)
            return;
        var (a, b, c) = (at(u0, s), at((u0 + u1) / 2, s - 0.05f), at(u1, s));
        var k = (b * 2) - ((a + c) / 2);
        v.Stroke(a.X, a.Y, k.X, k.Y, c.X, c.Y, Vg.WithAlpha(Snow, 0.26f), w * 2.4f, 0);
        v.Stroke(a.X, a.Y, k.X, k.Y, c.X, c.Y, Vg.WithAlpha(Snow, 0.7f), w * 0.8f, 0);
    }

    // ---------------- Aletas ----------------

    /// <summary>Aleta: una tela entre la raíz y las puntas de sus radios, más clara y fina hacia fuera.</summary>
    private static void Fin(Vg v, ReadOnlySpan<Vector2> root, ReadOnlySpan<Vector2> tip, uint col, float dip = 0.1f, float thick = 0.9f, uint hem = 0)
    {
        var m = root.Length;
        var w = (m * 2) - 1;
        Span<Vector2> pts = stackalloc Vector2[w * 4];
        Span<uint> cs = stackalloc uint[w * 4];
        ReadOnlySpan<float> ks = [0, 0.4f, 0.78f, 1];
        for (var i = 0; i < w; i++)
        {
            var (a, b) = (root[i / 2], tip[i / 2]);
            if (i % 2 == 1)
            {
                a = (a + root[(i / 2) + 1]) / 2;
                b = Vector2.Lerp((b + tip[(i / 2) + 1]) / 2, a, dip);
            }

            for (var j = 0; j < 4; j++)
            {
                pts[(j * w) + i] = Vector2.Lerp(a, b, ks[j]);
                var c = j switch { 0 => Vg.Mix(Vg.Darken(col, 0.3f), Deep, 0.1f), 1 => col, 2 => Vg.Lighten(col, 0.2f), _ => hem != 0 ? hem : Vg.Lighten(col, 0.4f) };
                cs[(j * w) + i] = dark ? Shade : i % 2 == 1 ? Vg.WithAlpha(Vg.Lighten(c, 0.08f), 0.94f) : c;
            }
        }

        v.Sheet(w, 4, pts, cs);
        if (!dark)
        {
            for (var i = 0; i < m; i++)
            {
                if (v.Scale < 1.3f && i % 2 == 1)
                    continue;
                var (a, b) = (root[i], Vector2.Lerp(root[i], tip[i], 0.95f));
                v.Stroke(a.X, a.Y, (a.X + b.X) / 2, (a.Y + b.Y) / 2, b.X, b.Y, Vg.WithAlpha(Vg.Darken(col, 0.42f), 0.6f), 0.5f, 0.4f);
            }
        }

        Span<Vector2> rim = stackalloc Vector2[w + m];
        pts.Slice(3 * w, w).CopyTo(rim);
        for (var i = 0; i < m; i++)
            rim[w + i] = root[m - 1 - i];
        v.Outline(rim, Edge(col), thick);
    }

    /// <summary>Aleta de abanico, desde un punto. <paramref name="mid"/>: hacia dónde mira; <paramref name="open"/>: medio ángulo.</summary>
    private static void Fan(Vg v, float x, float y, float mid, float open, float len, uint col, int m = 6, float width = 1.2f, float fork = 0, float curl = 0, uint hem = 0, float thick = 0.9f)
    {
        Span<Vector2> root = stackalloc Vector2[m];
        Span<Vector2> tip = stackalloc Vector2[m];
        var (s0, c0) = MathF.SinCos(mid);
        for (var i = 0; i < m; i++)
        {
            var k = (i / (m - 1f) * 2) - 1;
            root[i] = new Vector2(x - (s0 * k * width), y + (c0 * k * width));
            var l = len * (1 - fork + (fork * MathF.Pow(MathF.Abs(k), 1.4f))) * (fork == 0 ? 1 - (0.12f * k * k) : 1);
            var (s, c) = MathF.SinCos(mid + (k * open) + curl);
            tip[i] = new Vector2(x, y) + new Vector2(c * l, s * l);
        }

        Fin(v, root, tip, col, 0.07f, thick, hem);
    }

    // ---------------- Cara ----------------

    private static void Eye(Vg v, float x, float y, float r, uint iris = 0)
    {
        if (dark)
        {
            v.Circle(x, y, r * 0.5f, Vg.Col(110, 120, 150));
            return;
        }

        iris = iris == 0 ? Vg.Col(232, 168, 62) : iris;
        v.Soft(x + (r * 0.14f), y + (r * 0.2f), r * 1.5f, r * 1.5f, Deep, 0.24f, 0.4f);
        var f = v;
        f.Flat = true;
        f.Circle(x, y, r, Vg.Col(255, 254, 250), MogPainter.Line, MathF.Max(0.5f, r * 0.26f));
        f.Ellipse(x, y - (r * 0.5f), r * 0.74f, r * 0.3f, Vg.Col(196, 200, 226, 150));
        var (px, py) = (x + (r * 0.16f), y + (r * 0.04f));
        f.Circle(px, py, r * 0.72f, Vg.Darken(iris, 0.42f));
        f.Circle(px, py + (r * 0.05f), r * 0.63f, iris);
        f.Soft(px, py + (r * 0.36f), r * 0.44f, r * 0.28f, Vg.Lighten(iris, 0.7f), 0.95f);
        f.Circle(px, py - (r * 0.03f), r * 0.45f, Vg.Col(26, 20, 34));
        f.Circle(px + (r * 0.24f), py - (r * 0.3f), r * 0.23f, Snow);
        f.Circle(px - (r * 0.26f), py + (r * 0.26f), r * 0.11f, Vg.Col(255, 255, 255, 220));
    }

    private static uint Iris(FishDef f) => Vg.Mix(C(f.Fin), Vg.Col(255, 190, 70), 0.35f);

    private static void Cheek(Vg v, float x, float y, float r)
    {
        if (dark)
            return;
        v.Soft(x, y, r * 1.5f, r, Vg.Col(250, 112, 134), 0.75f, 0.2f);
        if (r * v.Scale > 5)
            v.Ellipse(x - (r * 0.4f), y - (r * 0.24f), r * 0.2f, r * 0.12f, Vg.Col(255, 255, 255, 190));
    }

    private static void Smile(Vg v, float x, float y, float r)
    {
        if (dark)
            return;
        v.Stroke(x + (r * 0.95f), y + (r * 0.1f), x + (r * 0.1f), y + (r * 1.4f), x - r, y + (r * 0.2f), MogPainter.Line, 0.9f, 0.3f);
        v.Stroke(x + (r * 0.7f), y + (r * 0.75f), x + (r * 0.05f), y + (r * 1.65f), x - (r * 0.7f), y + (r * 0.8f), Vg.Col(255, 255, 255, 120), 0.5f, 0.1f);
    }

    // ---------------- La piel ----------------

    /// <summary>Lunar con su borde de luz.</summary>
    private static void Dot(Vg v, float x, float y, float r, uint col)
    {
        v.Soft(x, y, r * 1.5f, r * 1.4f, Vg.Lighten(col, 0.55f), 0.55f, 0.5f);
        var f = v;
        f.Flat = true;
        f.Ellipse(x, y, r, r * 0.9f, col);
        f.Soft(x - (r * 0.2f), y - (r * 0.3f), r * 0.6f, r * 0.45f, Vg.Lighten(col, 0.6f), 0.6f);
    }

    /// <summary>Ocelo: anillo claro, anillo de color y centro oscuro con su luz.</summary>
    private static void Ocellus(Vg v, float x, float y, float r, uint col)
    {
        var f = v;
        f.Flat = true;
        f.Soft(x, y, r * 1.36f, r * 1.36f, Vg.Lighten(col, 0.7f), 0.8f, 0.6f);
        f.Circle(x, y, r, col);
        f.Circle(x, y, r * 0.68f, Vg.Lighten(col, 0.62f));
        f.Circle(x, y, r * 0.42f, Vg.Mix(Vg.Darken(col, 0.5f), Deep, 0.4f));
        f.Circle(x - (r * 0.14f), y - (r * 0.16f), r * 0.13f, Snow);
    }

    /// <summary>El dibujo de la piel dentro de una elipse (para los que no tienen cuerpo de pez).</summary>
    private static void Skin(Vg v, FishDef f, float cx, float cy, float rx, float ry, float t)
    {
        if (dark || f.Pattern == FishPattern.None)
            return;
        var ink = Vg.WithAlpha(C(f.Fin), 0.9f);
        switch (f.Pattern)
        {
            case FishPattern.Stripes:
            case FishPattern.Band:
            case FishPattern.Zigzag:
            {
                var n = f.Pattern == FishPattern.Band ? 1 : 5;
                for (var i = 0; i < n; i++)
                {
                    var u = n == 1 ? 0 : -0.7f + (i * 0.35f);
                    var h = MathF.Sqrt(1 - (u * u)) * ry * 0.92f;
                    var x = cx + (u * rx);
                    if (f.Pattern == FishPattern.Zigzag)
                    {
                        var w = rx * 0.12f;
                        v.Outline([new(x, cy - h), new(x + w, cy - (h * 0.34f)), new(x - w, cy + (h * 0.3f)), new(x + (w * 0.4f), cy + h)], ink, rx * 0.1f, false);
                    }
                    else
                    {
                        v.Stroke(x, cy - h, x + (u * rx * 0.26f), cy, x, cy + h, ink, n == 1 ? rx * 0.52f : rx * 0.17f, 0.4f);
                    }
                }

                break;
            }

            case FishPattern.Rings:
                v.Ellipse(cx, cy, rx * 0.72f, ry * 0.72f, 0, Vg.WithAlpha(Vg.Lighten(ink, 0.6f), 0.7f), 2);
                v.Ellipse(cx, cy, rx * 0.72f, ry * 0.72f, 0, ink, 1.2f);
                v.Ellipse(cx, cy, rx * 0.4f, ry * 0.4f, 0, ink, 1.1f);
                v.Ellipse(cx, cy, rx * 0.16f, ry * 0.16f, ink);
                break;
            case FishPattern.Half:
                v.Soft(cx, cy + (ry * 0.5f), rx * 1.1f, ry * 0.8f, ink, 0.95f, 0.5f);
                break;
            case FishPattern.Scales:
            {
                var r = rx * 0.2f;
                for (var j = -2; j <= 2; j++)
                {
                    for (var i = -3; i <= 3; i++)
                    {
                        var (x, y) = ((i + (j % 2 == 0 ? 0 : 0.5f)) * r * 1.7f, j * r * 1.2f);
                        if ((x * x / (rx * rx)) + (y * y / (ry * ry)) < 0.72f)
                            Scallop(v, cx + x, cy + y, r, ink);
                    }
                }

                break;
            }

            default:
                ReadOnlySpan<Vector3> at = [new(-0.5f, -0.3f, 1), new(0.05f, -0.6f, 0.8f), new(0.55f, -0.2f, 1.15f), new(-0.12f, 0.08f, 1.3f), new(0.34f, 0.46f, 0.8f), new(-0.5f, 0.45f, 0.75f), new(0.2f, -0.18f, 0.5f), new(-0.8f, 0.04f, 0.6f), new(0.78f, 0.24f, 0.5f)];
                for (var i = 0; i < at.Length; i++)
                {
                    var (x, y) = (cx + (at[i].X * rx), cy + (at[i].Y * ry));
                    if (f.Pattern == FishPattern.Stars)
                        Twinkle(v, x, y, 1.9f * at[i].Z, i, t);
                    else
                        Dot(v, x, y, MathF.Min(rx, ry) * 0.2f * at[i].Z, ink);
                }

                break;
        }
    }

    /// <summary>Una escama suelta: medio círculo con su canto claro.</summary>
    private static void Scallop(Vg v, float x, float y, float r, uint col)
    {
        v.Stroke(x - (r * 0.1f), y - r, x - (r * 1.9f), y, x - (r * 0.1f), y + r, col, r * 0.5f, 0.2f);
        v.Stroke(x + (r * 0.24f), y - (r * 0.8f), x - (r * 1.2f), y, x + (r * 0.24f), y + (r * 0.8f), Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.7f), r * 0.24f, 0.1f);
    }

    private static void Twinkle(Vg v, float x, float y, float r, int i, float t)
    {
        var k = 0.55f + (0.45f * MathF.Sin((t * 2.6f) + (i * 1.7f)));
        v.Soft(x, y, r * 1.8f, r * 1.8f, Vg.Col(255, 236, 150), 0.3f + (0.4f * k));
        v.Star(x, y, r * (0.75f + (0.4f * k)), Vg.Col(255, 247, 200, (int)(170 + (85 * k))), i);
        v.Circle(x, y, r * 0.24f, Snow);
    }

    // ---------------- Adornos ----------------

    /// <summary>El adorno. <paramref name="head"/>: lo alto de la cabeza; <paramref name="back"/>: el lomo; <paramref name="nose"/>: el morro.</summary>
    private static void Extra(Vg v, FishDef f, Vector2 head, Vector2 back, Vector2 nose, float t) => Extra(v, f.Extra, f.Season == Season.Autumn, head, back, nose, t);

    /// <summary>Los mismos adornos para otras criaturas (los bichos de los bosques).</summary>
    internal static void Adorn(Vg v, FishExtra extra, bool autumn, Vector2 head, Vector2 back, Vector2 nose, float t, bool silhouette)
    {
        dark = silhouette;
        Extra(v, extra, autumn, head, back, nose, t);
        dark = false;
    }

    private static void Extra(Vg v, FishExtra extra, bool autumn, Vector2 head, Vector2 back, Vector2 nose, float t)
    {
        switch (extra)
        {
            case FishExtra.Pom:
            {
                var sway = MathF.Sin(t * 2.4f) * 1.2f;
                var (x, y) = (head.X + 3.4f + sway, head.Y - 8.4f);
                v.Curve(head.X, head.Y + 1, head.X + 1, head.Y - 4, x, y + 1, L, 1.5f);
                if (!dark)
                    v.Curve(head.X, head.Y + 1, head.X + 1, head.Y - 4, x, y + 1, Vg.Col(196, 150, 110), 0.7f);
                var red = Vg.Col(232, 72, 88);
                MogPainter.Fuzz(v, x, y, 3.1f, 3.1f, 13, 0.9f, t * 0.4f, K(red), L, 0.8f);
                if (dark)
                    break;
                v.Soft(x + 0.8f, y + 1, 2.4f, 2, Vg.Darken(red, 0.4f), 0.5f);
                v.Soft(x - 1, y - 1.2f, 1.8f, 1.5f, Vg.Col(255, 200, 200), 0.9f);
                v.Ellipse(x - 1.1f, y - 1.4f, 0.6f, 0.42f, Snow);
                break;
            }

            case FishExtra.Leaf:
            {
                var leaf = autumn ? Vg.Col(222, 118, 48) : Vg.Col(112, 185, 80);
                var a = -0.5f + (MathF.Sin(t * 2) * 0.14f);
                if (dark)
                {
                    v.At(new Vector2(head.X - 1, head.Y - 1.4f), a).Ellipse(4, 0, 5, 2.4f, Shade, L, 0.8f);
                    break;
                }

                GardenPainter.Sprig(v, head.X - 1, head.Y - 1, 6.4f, a - 1.5f, Vg.Darken(leaf, 0.12f));
                GardenPainter.Sprig(v, head.X - 1, head.Y - 1, 10.4f, a, leaf);
                v.Circle(head.X - 0.8f, head.Y - 1, 0.9f, Vg.Lighten(leaf, 0.3f), Edge(leaf), 0.5f);
                break;
            }

            case FishExtra.Flower:
                if (dark)
                {
                    v.Circle(back.X, back.Y - 1, 4, Shade, L, 0.6f);
                    break;
                }

                GardenPainter.Sprig(v, back.X, back.Y - 0.4f, 6, 2.7f, Vg.Col(112, 185, 90));
                GardenPainter.Sprig(v, back.X, back.Y - 0.4f, 6, 0.35f, Vg.Col(112, 185, 90));
                MogPainter.Blossom(v, back.X, back.Y - 1.4f, 4.7f, Vg.Col(255, 176, 206), Vg.Col(255, 214, 90), L, t * 0.3f);
                break;
            case FishExtra.Crown:
                Crown(v, head.X, head.Y, t);
                break;
            case FishExtra.Horn:
            {
                var (a, b, tip) = (new Vector2(head.X - 1.2f, head.Y + 0.6f), new Vector2(head.X + 3.6f, head.Y + 2), new Vector2(head.X + 7.6f, head.Y - 8.6f));
                v.Tri(a.X, a.Y, b.X, b.Y, tip.X, tip.Y, K(Vg.Col(255, 240, 206)), L, 0.9f);
                if (dark)
                    break;
                for (var i = 0; i < 5; i++)
                {
                    var k = 0.1f + (i * 0.17f);
                    var (p, q) = (Vector2.Lerp(a, tip, k), Vector2.Lerp(b, tip, k + 0.09f));
                    v.Stroke(p.X, p.Y, ((p.X + q.X) / 2) + 0.4f, ((p.Y + q.Y) / 2) + 0.7f, q.X, q.Y, Vg.Col(214, 164, 92), 0.7f, 0.5f);
                }

                v.Line(a.X + 1.4f, a.Y - 0.8f, tip.X - 0.7f, tip.Y + 1.8f, Vg.Col(255, 255, 255, 210), 0.6f);
                break;
            }

            case FishExtra.Crystal:
                if (!dark)
                    v.Soft(back.X, back.Y - 3, 9, 7, Vg.Col(190, 150, 255), 0.45f);
                foreach (var (dx, h, lean) in new[] { (-4.6f, 4.2f, -1.8f), (4.4f, 4.6f, 1.8f), (-1.9f, 6.4f, -0.7f), (1.4f, 8.8f, 0.5f) })
                    Shard(v, back.X + dx, back.Y + 1.2f, h, 1.5f, lean, Vg.Col(188, 148, 255));
                break;
            case FishExtra.Flame:
                for (var i = 0; i < 3; i++)
                {
                    var x = back.X - 4 + (i * 4);
                    var h = i == 1 ? 9.4f : 6.4f;
                    if (dark)
                    {
                        v.Tri(x - 2.6f, back.Y + 1.2f, x + 2.6f, back.Y + 1.2f, x - 1, back.Y - h, Shade);
                        continue;
                    }

                    v.Soft(x, back.Y - (h * 0.4f), 4.4f, h * 0.9f, Vg.Col(255, 150, 60), 0.4f);
                    Craft.Flame(v, x, back.Y + 1.4f, 2.5f, h, t, i * 1.7f);
                }

                break;
            case FishExtra.Frost:
                if (dark)
                    break;
                v.Soft(back.X, back.Y - 0.6f, 9, 3.6f, Snow, 0.8f, 0.2f);
                for (var i = 0; i < 3; i++)
                    Flake(v, back.X - 5.4f + (i * 5.4f), back.Y - 2.4f - (i == 1 ? 1.8f : 0), i == 1 ? 3.3f : 2.6f, (t * 0.4f) + i);
                break;
            case FishExtra.Lamp:
            {
                var sway = MathF.Sin(t * 1.8f) * 1.2f;
                var tip = new Vector2(nose.X + 2, head.Y - 4 + sway);
                v.Curve(head.X - 2, head.Y + 1, head.X + 2, head.Y - 9, tip.X, tip.Y, L, 1.6f);
                if (!dark)
                {
                    v.Curve(head.X - 2, head.Y + 1, head.X + 2, head.Y - 9, tip.X, tip.Y, Vg.Col(150, 130, 120), 0.7f);
                    v.Soft(tip.X, tip.Y, 8.4f + MathF.Sin(t * 3), 8.4f + MathF.Sin(t * 3), Vg.Col(255, 236, 130), 0.75f);
                }

                v.Circle(tip.X, tip.Y, 2.6f, K(Vg.Col(255, 232, 120)), Edge(Vg.Col(230, 170, 60)), 0.7f);
                if (dark)
                    break;
                v.Soft(tip.X, tip.Y, 1.9f, 1.9f, Snow, 0.95f, 0.3f);
                v.Circle(tip.X - 0.8f, tip.Y - 0.9f, 0.5f, Snow);
                break;
            }

            case FishExtra.Moon:
            {
                var (x, y) = (head.X - 1, head.Y - 5);
                if (!dark)
                    v.Soft(x, y, 7, 7, Vg.Col(255, 236, 150), 0.6f);
                v.Circle(x, y, 3.6f, K(Vg.Col(255, 236, 158)), Edge(Vg.Col(226, 178, 80)), 0.7f);
                if (dark)
                    break;
                foreach (var (dx, dy, r) in new[] { (1.2f, -1.2f, 0.8f), (-1.3f, 0.6f, 0.7f), (0.9f, 1.4f, 0.5f), (-0.6f, -1.9f, 0.36f) })
                {
                    v.Circle(x + dx, y + dy, r, Vg.Col(228, 194, 104));
                    v.Arc(x + dx, y + dy, r, r, 0.2f, 2.2f, Vg.Col(255, 252, 214), 0.3f);
                }

                v.Arc(x, y, 2.9f, 2.9f, 3.4f, 4.7f, Vg.Col(255, 255, 255, 220), 0.6f);
                break;
            }

            case FishExtra.Rune:
                if (dark)
                    break;
                var glow = 0.65f + (0.35f * MathF.Sin(t * 2));
                for (var i = 0; i < 3; i++)
                {
                    var (x, y) = (back.X - 5 + (i * 5), back.Y + 5);
                    v.Soft(x, y, 3.4f, 4, Vg.Col(120, 245, 225), 0.5f * glow);
                    foreach (var (col, w) in new[] { (Vg.Col(60, 190, 190, (int)(230 * glow)), 1.3f), (Vg.Col(224, 255, 250, (int)(255 * glow)), 0.6f) })
                    {
                        v.Line(x, y - 2.4f, x, y + 2.4f, col, w);
                        v.Line(x, y - 2.4f, x + (i == 1 ? -1.8f : 1.8f), y - 0.4f, col, w);
                        v.Line(x, y + 0.6f, x + 1.6f, y + 2, col, w);
                    }
                }

                break;
        }
    }

    /// <summary>Corona de oro con sus piedras, su forro y su brillo.</summary>
    private static void Crown(Vg v, float x, float y, float t)
    {
        var gold = Vg.Col(255, 204, 72);
        if (!dark)
            v.Ellipse(x, y + 0.4f, 4.9f, 1.4f, Vg.Darken(gold, 0.5f), Edge(gold), 0.6f);
        v.Fan(new Vector2(x, y - 1.4f), new Vector2[] { new(x - 5, y + 0.4f), new(x - 6, y - 6.4f), new(x - 3.2f, y - 3), new(x, y - 8.4f), new(x + 3.2f, y - 3), new(x + 6, y - 6.4f), new(x + 5, y + 0.4f), new(x + 2.6f, y + 1.6f), new(x, y + 2), new(x - 2.6f, y + 1.6f) }, K(gold), Edge(gold), 0.9f);
        if (dark)
            return;
        v.Stroke(x - 5, y - 0.9f, x, y + 1, x + 5, y - 0.9f, Vg.Darken(gold, 0.3f), 0.5f, 0.6f);
        v.Stroke(x - 5, y - 0.4f, x, y + 1.5f, x + 5, y - 0.4f, Vg.Col(255, 246, 190), 0.5f, 0.6f);
        v.Line(x - 5.4f, y - 5, x - 4.6f, y - 1.6f, Vg.Col(255, 255, 230, 220), 0.6f);
        foreach (var (dx, dy, r, col) in new[] { (0f, -2.2f, 1.35f, Vg.Col(228, 56, 86)), (-3.3f, -1.4f, 0.85f, Vg.Col(74, 150, 236)), (3.3f, -1.4f, 0.85f, Vg.Col(74, 150, 236)), (-6, -6.8f, 0.95f, Vg.Col(255, 244, 226)), (6, -6.8f, 0.95f, Vg.Col(255, 244, 226)), (0, -8.9f, 1.15f, Vg.Col(255, 244, 226)) })
        {
            v.Circle(x + dx, y + dy, r, col, Edge(gold), 0.45f);
            v.Circle(x + dx - (r * 0.32f), y + dy - (r * 0.34f), r * 0.3f, Snow);
        }

        var k = GardenPainter.Twinkle(t, 0.6f);
        if (k > 0)
            GardenPainter.Glint(v, x + 3, y - 4.6f, 2.6f * k, Vg.WithAlpha(Snow, k));
    }

    /// <summary>Cristal tallado: cara con luz, cara en sombra y arista.</summary>
    internal static void Shard(Vg v, float x, float y, float h, float w, float lean, uint col)
    {
        Vector2 On(float k, float side) => new(x + (lean * k) + (side * w), y - (h * k));
        var (a, b, c, tip, d, e) = (On(0, -1), On(0, 1), On(0.62f, 1.06f), On(1, 0.1f), On(0.68f, -1.06f), On(0, 0.2f));
        var mid = On(0.6f, 0.2f);
        if (dark)
        {
            v.Poly([a, d, tip, c, b], Shade, L, 0.7f);
            return;
        }

        var f = v;
        f.Flat = true;
        f.Poly([a, d, tip, c, b], col, Edge(col), 0.75f);
        f.Veil(a, d, mid, e, Vg.Lighten(col, 0.2f), Vg.Lighten(col, 0.72f), Vg.Lighten(col, 0.4f), col);
        f.Veil(e, mid, c, b, Vg.Darken(col, 0.16f), Vg.Darken(col, 0.04f), Vg.Darken(col, 0.14f), Vg.Mix(Vg.Darken(col, 0.36f), Deep, 0.2f));
        f.Veil(d, tip, tip, mid, Vg.Lighten(col, 0.85f), Snow, Snow, Vg.Lighten(col, 0.5f));
        f.Veil(mid, tip, tip, c, Vg.Lighten(col, 0.3f), Vg.Lighten(col, 0.6f), Vg.Lighten(col, 0.6f), Vg.Darken(col, 0.06f));
        f.Line(e.X, e.Y, mid.X, mid.Y, Vg.Col(255, 255, 255, 170), 0.35f);
        f.Line(mid.X, mid.Y, tip.X, tip.Y, Vg.Col(255, 255, 255, 220), 0.35f);
    }

    /// <summary>Copo de nieve de seis brazos con sus ramitas.</summary>
    internal static void Flake(Vg v, float x, float y, float r, float turn)
    {
        v.Soft(x, y, r * 1.3f, r * 1.3f, Vg.Col(150, 205, 255), 0.5f);
        for (var pass = 0; pass < 2; pass++)
        {
            var col = pass == 0 ? Vg.Col(96, 158, 222, 210) : Snow;
            var w = pass == 0 ? 1.1f : 0.6f;
            for (var a = 0; a < 6; a++)
            {
                var (s, c) = MathF.SinCos((a * MathF.PI / 3) + turn);
                v.Line(x, y, x + (c * r), y + (s * r), col, w);
                foreach (var side in stackalloc[] { -1f, 1f })
                {
                    var (s2, c2) = MathF.SinCos((a * MathF.PI / 3) + turn + (side * 0.9f));
                    v.Line(x + (c * r * 0.55f), y + (s * r * 0.55f), x + (c * r * 0.55f) + (c2 * r * 0.34f), y + (s * r * 0.55f) + (s2 * r * 0.34f), col, w * 0.85f);
                }
            }
        }
    }
}
