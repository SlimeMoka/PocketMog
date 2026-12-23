using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los que no tienen cuerpo de pez: globos, rayas, anguilas, medusas, calamares, cangrejos, gambas y caballitos.</summary>
public static partial class FishPainter
{
    private static void Puffer(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var puff = 1 + (MathF.Sin(t * 1.8f) * 0.05f);
        var r = 11.5f * puff;
        Fan(v, -r + 1, 0, MathF.PI + (MathF.Sin(t * 5) * 0.25f), 0.7f, 8.6f, fin, 7, 1.8f);
        Fan(v, -3, -r + 1, -2 + (MathF.Sin(t * 4) * 0.1f), 0.5f, 6, fin, 6, 2);
        Fan(v, -4, r - 1.4f, 2.2f, 0.4f, 5.4f, fin, 5, 1.4f);

        // Púas del borde, cada una con su cara de luz.
        void Spike(float a, float from, float len, float w)
        {
            var (s, c) = MathF.SinCos(a);
            var (x, y) = (c * from, s * from);
            v.Tri(x - (s * w), y + (c * w), x + (s * w), y - (c * w), c * (from + len), s * (from + len), K(Vg.Lighten(fin, 0.2f)), Edge(fin), 0.7f);
            if (!dark)
                v.Tri(x + (s * w * 0.1f), y - (c * w * 0.1f), x + (s * w), y - (c * w), c * (from + len), s * (from + len), Vg.WithAlpha(Vg.Lighten(fin, 0.65f), 0.8f));
        }

        for (var i = 0; i < 16; i++)
            Spike((i * MathF.Tau / 16) + 0.1f, r - 0.8f, 4.6f, 1.6f);
        Vector2 At(float u, float s) => new(-MathF.Cos(u * MathF.PI) * r, MathF.Sin(u * MathF.PI) * s * r);
        Model(v, 26, Rows, At, (u, s) => Vg.Mix(Coat(body, belly, s + 0.1f), Vg.Mix(Vg.Darken(body, 0.35f), Deep, 0.16f), 0.5f * MathF.Pow(1 - u, 3)), Edge(body), 0);
        if (!dark)
        {
            Skin(v, f, -2, -r * 0.34f, r * 0.72f, r * 0.5f, t);
            Gleam(v, At, 0.3f, 0.66f, -0.74f, 1.3f);

            // Púas de encima: solo la punta y su sombra.
            foreach (var (x, y) in new[] { (-7.6f, -3.4f), (-4, -8), (1.4f, -8.8f), (-8, 3.4f), (-4.4f, 7.6f), (1.6f, 8.6f), (-1.4f, -4.6f), (-4.4f, 0.8f) })
            {
                v.Soft(x + 0.5f, y + 0.9f, 1.5f, 1.1f, Deep, 0.3f);
                v.Tri(x - 0.8f, y + 0.5f, x + 0.8f, y + 0.5f, x - 0.4f, y - 2, Vg.Lighten(fin, 0.5f), Edge(fin), 0.45f);
            }
        }

        Model(v, 26, [-1, 1], At, (_, _) => 0, Edge(body));
        Eye(v, 5.2f, -2.6f, 3.3f, Iris(f));
        Cheek(v, 4, 2.4f, 2.2f);
        if (!dark)
        {
            v.Ellipse(10.4f, 1.4f, 1.9f, 1.7f, Vg.Col(236, 140, 148), MogPainter.Line, 0.7f);
            v.Ellipse(10.7f, 1.5f, 0.9f, 0.85f, Vg.Col(112, 40, 62));
            v.Ellipse(9.8f, 0.4f, 0.5f, 0.3f, Vg.Col(255, 255, 255, 210));
            v.Soft(-3.6f, 3.6f, 4, 2, Deep, 0.26f);
        }

        Fan(v, -1.6f, 2.2f, 2.8f + (MathF.Sin(t * 9) * 0.35f), 0.6f, 6.6f, fin, 6, 1.1f);
        Extra(v, f, new(2, -r), new(-2, -r), new(r, 0), t);
    }

    private static void Flat(Vg v, FishDef f, float t, float swim)
    {
        // Visto casi desde arriba: dos alas que ondulan y cola de látigo.
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var a = MathF.Sin(t * 3 * MathF.Max(0.6f, swim)) * 2.6f;
        v.Stroke(-8, 0, -16, 3 + (a * 0.6f), -23, -2 - a, Edge(body), 4, 0.16f);
        if (!dark)
            v.Stroke(-8, 0, -16, 3 + (a * 0.6f), -22.4f, -2 - a, Vg.Mix(fin, body, 0.4f), 2.4f, 0.1f);
        v.Tri(-14.6f, 0.2f + (a * 0.3f), -13, 1 + (a * 0.3f), -17.6f, -2.6f + (a * 0.3f), K(Vg.Lighten(fin, 0.4f)), Edge(fin), 0.6f);

        // Ala: redonda por delante, en punta hacia atrás.
        float Half(float u) => 14.6f * MathF.Pow(MathF.Sin(Math.Clamp(1 - u, 0, 1) * MathF.PI * 0.62f), 0.86f) * (u < 0.36f ? MathF.Pow(Math.Clamp(u / 0.36f, 0, 1), 0.62f) : 1);
        Vector2 At(float u, float s)
        {
            var wing = s * s;
            return new Vector2((u * 25) - 11 - (wing * 6 * (1 - u)), (s * Half(u)) + (MathF.Sign(s) * wing * a * (1 - u)));
        }

        ReadOnlySpan<float> rows = [-1, -0.86f, -0.66f, -0.44f, -0.2f, 0, 0.2f, 0.44f, 0.66f, 0.86f, 1];
        Model(v, 22, rows, At, (u, s) =>
        {
            var k = MathF.Abs(s);
            var c = k > 0.95f ? Vg.Lighten(fin, 0.24f) : k > 0.8f ? fin : k > 0.6f ? Vg.Mix(body, fin, 0.35f) : k > 0.4f ? body : k > 0.1f ? Vg.Lighten(body, 0.08f) : Vg.Mix(body, belly, 0.4f);
            c = s < -0.1f ? Vg.Lighten(c, 0.12f) : s > 0.5f ? Vg.Mix(Vg.Darken(c, 0.16f), Deep, 0.08f) : c;
            return Vg.Mix(c, Vg.Mix(Vg.Darken(body, 0.3f), Deep, 0.12f), 0.4f * MathF.Pow(1 - u, 4));
        }, Edge(body), 0);
        if (!dark)
        {
            // Los radios de las alas y el lomo abombado.
            foreach (var side in new[] { -1f, 1f })
            {
                for (var i = 0; i < 6; i++)
                {
                    var u = 0.24f + (i * 0.11f);
                    var (p, q, w) = (At(u + 0.06f, side * 0.34f), At(u + 0.02f, side * 0.66f), At(u, side * 0.93f));
                    v.Stroke(p.X, p.Y, q.X, q.Y, w.X, w.Y, Vg.WithAlpha(Vg.Darken(body, 0.35f), 0.4f), 0.5f, 0.2f);
                }
            }

            v.Soft(2.6f, 0.9f, 10, 5.6f, Deep, 0.2f);
            v.Soft(2.6f, -0.2f, 9, 4.6f, Vg.Lighten(Vg.Mix(body, belly, 0.5f), 0.2f), 0.85f, 0.2f);
            Skin(v, f, -1, 0, 7.4f, 7.4f, t);
            for (var i = 0; i < 6; i++)
                v.Ellipse(-8 + (i * 2.4f), 0, 0.66f, 0.5f, Vg.Lighten(body, 0.6f), Vg.WithAlpha(Edge(body), 0.7f), 0.3f);
            v.Stroke(1, -6, 8, -5.6f, 12.4f, -2, Vg.Col(255, 255, 255, 150), 0.8f, 0);
        }

        Model(v, 22, [-1, 1], At, (_, _) => 0, Edge(body));
        foreach (var side in new[] { -1f, 1f })
        {
            Eye(v, 8.2f, side * 3.1f, 2.4f, Iris(f));
            Cheek(v, 5, side * 4.4f, 1.4f);
            if (!dark)
                for (var i = 0; i < 3; i++)
                    v.Stroke(1.6f + (i * 1.2f), side * 5.8f, 1.2f + (i * 1.2f), side * 6.6f, 1.5f + (i * 1.2f), side * 7.4f, Vg.WithAlpha(Edge(body), 0.6f), 0.5f, 0.3f);
        }

        if (!dark)
            v.Stroke(10.8f, -1.7f, 12.6f, 0, 10.8f, 1.7f, MogPainter.Line, 0.8f, 0.4f);
        Extra(v, f, new(4, -7), new(0, -7), new(14, 0), t);
    }

    private static void Eel(Vg v, FishDef f, float t, float swim)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var rate = t * 4 * MathF.Max(0.5f, swim);
        Vector2 On(float u) => new((u * 42) - 21, MathF.Sin((MathF.Min(u, 0.9f) * 7.4f) - rate) * (6.2f - (MathF.Min(u, 0.9f) * 3.4f)));
        Vector2 Out(float u)
        {
            var d = On(MathF.Min(1, u + 0.02f)) - On(MathF.Max(0, u - 0.02f));
            return Vector2.Normalize(new Vector2(-d.Y, d.X));
        }

        float R(float u) => (u < 0.5f ? 0.8f + (u * 5.6f) : 3.6f + ((u - 0.5f) * 4.4f)) * (u > 0.86f ? MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((u - 0.86f) / 0.14f, 2.2f))) : 1);
        Vector2 At(float u, float s) => On(u) + (Out(u) * s * R(u));

        // Aleta seguida por el lomo y por la tripa.
        foreach (var side in new[] { 1f, -1f })
        {
            var (m, u1) = side < 0 ? (18, 0.82f) : (11, 0.5f);
            Span<Vector2> root = stackalloc Vector2[m];
            Span<Vector2> tip = stackalloc Vector2[m];
            for (var i = 0; i < m; i++)
            {
                var k = i / (m - 1f);
                var u = k * u1;
                root[i] = At(u, side * 0.7f);
                tip[i] = At(u, side) + (Out(u) * side * ((side < 0 ? 3 : 1.8f) * MathF.Min(1, (1 - k) * 4) + 0.3f)) + new Vector2(-1.6f + (MathF.Sin((t * 6) + (i * 0.9f)) * 0.3f), 0);
            }

            Fin(v, root, tip, fin, 0.2f, 0.8f);
        }

        Model(v, 44, Rows, At, (u, s) => Vg.Mix(Coat(f.Pattern == FishPattern.Half ? Vg.Mix(fin, body, Math.Clamp((u - 0.4f) / 0.1f, 0, 1)) : body, belly, s), Vg.Mix(Vg.Darken(body, 0.3f), Deep, 0.1f), 0.4f * MathF.Pow(1 - u, 3)), Edge(body), 0);
        if (!dark)
        {
            switch (f.Pattern)
            {
                case FishPattern.Stripes:
                    for (var i = 0; i < 8; i++)
                        Belt(v, At, 0.08f + (i * 0.092f), 0.036f, fin, 0.8f, 0);
                    break;
                case FishPattern.Band:
                    Belt(v, At, 0.47f, 0.15f, Vg.Lighten(fin, 0.55f), 0.98f, 0);
                    Belt(v, At, 0.47f, 0.11f, fin, 0.94f, 0);
                    break;
                case FishPattern.Zigzag:
                {
                    Span<Vector2> z = stackalloc Vector2[17];
                    for (var i = 0; i < 17; i++)
                        z[i] = At(0.04f + (i * 0.047f), i % 2 == 0 ? 0.1f : -0.62f);
                    v.Outline(z, Vg.WithAlpha(Vg.Lighten(fin, 0.6f), 0.7f), 2.2f, false);
                    v.Outline(z, fin, 1.2f, false);
                    break;
                }

                case FishPattern.Stars:
                    for (var i = 0; i < 8; i++)
                    {
                        var p = At(0.1f + (i * 0.095f), i % 2 == 0 ? -0.4f : 0.02f);
                        Twinkle(v, p.X, p.Y, i % 2 == 0 ? 1.8f : 1.2f, i, t);
                    }

                    break;
                case FishPattern.Spots:
                    for (var i = 0; i < 11; i++)
                    {
                        var u = 0.07f + (i * 0.069f);
                        var p = At(u, i % 2 == 0 ? -0.5f : -0.02f);
                        Dot(v, p.X, p.Y, R(u) * (i % 2 == 0 ? 0.3f : 0.2f), fin);
                    }

                    break;
                case FishPattern.Scales:
                case FishPattern.Rings:
                    for (var i = 0; i < 24; i++)
                    {
                        var u = 0.06f + (i * 0.032f);
                        var p = At(u, i % 2 == 0 ? -0.5f : -0.05f);
                        Scallop(v, p.X, p.Y, R(u) * 0.24f, Vg.WithAlpha(fin, 0.85f));
                    }

                    break;
            }

            Gleam(v, At, 0.6f, 0.82f, -0.6f, 0.7f);
            for (var i = 0; i < 4; i++)
                Gleam(v, At, 0.12f + (i * 0.12f), 0.18f + (i * 0.12f), -0.6f, 0.5f);

            // Agalla.
            var (g0, g1, g2) = (At(0.8f, -0.4f), At(0.775f, 0.1f), At(0.8f, 0.6f));
            v.Stroke(g0.X, g0.Y, g1.X, g1.Y, g2.X, g2.Y, Vg.WithAlpha(Edge(body), 0.75f), 0.8f, 0.3f);
        }

        Model(v, 44, [-1, 1], At, (_, _) => 0, Edge(body));
        var (e, m0) = (At(0.905f, -0.24f), At(0.965f, 0.5f));
        Eye(v, e.X, e.Y, 2.4f, Iris(f));
        Cheek(v, e.X - 1.4f, e.Y + 3.4f, 1.5f);
        Smile(v, m0.X - 0.6f, m0.Y - 0.6f, 1.6f);
        var h = On(0.9f);
        Extra(v, f, new(h.X, h.Y - 4.8f), On(0.62f) - new Vector2(0, 4), new(h.X + 5, h.Y), t);
    }

    private static void Jelly(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var beat = MathF.Sin(t * 2.4f);
        var (rx, ry) = (12.5f + beat, 11.6f - (beat * 0.7f));
        if (!dark)
            v.Soft(0, -3, 19, 17, Vg.Lighten(body, 0.4f), 0.4f);

        // Tentáculos finos por detrás y brazos con volantes por delante.
        for (var i = 0; i < 7; i++)
        {
            var x = -9.6f + (i * 3.2f);
            var s = MathF.Sin((t * 2.6f) + (i * 0.9f)) * 2.6f;
            var end = 17 + (i % 3 * 2.2f);
            v.Stroke(x, 1, x + s, 9, x - (s * 0.7f), end, dark ? Shade : Vg.WithAlpha(Vg.Darken(fin, 0.24f), 0.85f), 1.1f, 0.2f);
            if (!dark)
                v.Stroke(x - 0.2f, 1, x + s - 0.2f, 9, x - (s * 0.7f), end - 0.6f, Vg.Lighten(fin, 0.5f), 0.5f, 0.1f);
        }

        for (var i = 0; i < 3; i++)
        {
            const int n = 21;
            var x0 = -5 + (i * 5);
            Span<Vector2> pts = stackalloc Vector2[n * 3];
            Span<uint> cs = stackalloc uint[n * 3];
            var len = i == 1 ? 17.5f : 14.6f;
            for (var k = 0; k < n; k++)
            {
                var q = k / (n - 1f);
                var cx = x0 + (MathF.Sin((t * 2.2f) + i - (q * 3.4f)) * 2.4f * q);
                var w = 2.3f * (1 - (q * 0.72f));
                var y = 1 + (q * len);
                pts[k] = new Vector2(cx - w + (MathF.Sin((k * 1.05f) + (t * 3)) * 0.7f), y);
                pts[n + k] = new Vector2(cx, y);
                pts[(2 * n) + k] = new Vector2(cx + w + (MathF.Sin((k * 1.05f) + 2 + (t * 3)) * 0.7f), y);
                cs[k] = K(Vg.WithAlpha(Vg.Lighten(belly, 0.2f), 0.95f));
                cs[n + k] = K(Vg.Mix(belly, fin, 0.45f + (q * 0.2f)));
                cs[(2 * n) + k] = K(Vg.WithAlpha(Vg.Mix(belly, fin, 0.2f), 0.95f));
            }

            v.Sheet(n, 3, pts, cs);
            Span<Vector2> rim = stackalloc Vector2[n * 2];
            for (var k = 0; k < n; k++)
                (rim[k], rim[(n * 2) - 1 - k]) = (pts[k], pts[(2 * n) + k]);
            v.Outline(rim, Vg.WithAlpha(Edge(fin), 0.8f), 0.7f);
        }

        // Campana: por arriba redonda, por abajo con su volante.
        Vector2 At(float u, float s)
        {
            var (sn, c) = MathF.SinCos(MathF.PI * (1 + u));
            var top = new Vector2(c * rx, 1 + (sn * ry));
            var low = new Vector2(c * rx * 0.985f, 2.2f + (1.5f * MathF.Abs(MathF.Sin(u * MathF.PI * 6))) + (MathF.Sin(u * MathF.PI) * 1.2f));
            return Vector2.Lerp(top, low, s);
        }

        ReadOnlySpan<float> rows = [0, 0.07f, 0.2f, 0.42f, 0.68f, 0.88f, 1];
        Model(v, 30, rows, At, (u, s) =>
        {
            var c = s < 0.03f ? Vg.Lighten(body, 0.35f) : s < 0.1f ? Vg.Darken(body, 0.06f) : s < 0.3f ? Vg.Lighten(body, 0.26f) : s < 0.5f ? Vg.Lighten(body, 0.1f) : s < 0.8f ? body : s < 0.95f ? Vg.Mix(Vg.Darken(body, 0.16f), Deep, 0.06f) : Vg.Lighten(belly, 0.3f);
            c = u > 0.8f ? Vg.Mix(c, Vg.Mix(Vg.Darken(body, 0.24f), Deep, 0.1f), (u - 0.8f) * 3) : c;
            return Vg.WithAlpha(c, 0.94f);
        }, Edge(body), 0);
        if (!dark)
        {
            // Lo de dentro se transparenta: cuatro anillos y los canales.
            for (var i = 0; i < 7; i++)
            {
                var u = 0.14f + (i * 0.12f);
                var (p, q, w) = (At(u, 0.95f), At(u, 0.5f), At(0.5f + ((u - 0.5f) * 0.4f), 0.16f));
                v.Stroke(p.X, p.Y, q.X, q.Y, w.X, w.Y, Vg.WithAlpha(Vg.Lighten(body, 0.6f), 0.5f), 0.6f, 0.1f);
            }

            Skin(v, f, 0, -5.8f, rx * 0.8f, ry * 0.42f, t);
            v.Stroke(-9.2f, -3, -8, -8.4f, -2.6f, -9.4f, Vg.Col(255, 255, 255, 110), 3, 0.1f);
            v.Stroke(-8.6f, -3.6f, -7.4f, -7.8f, -3.4f, -8.8f, Vg.Col(255, 255, 255, 235), 1.2f, 0.1f);
            v.Circle(-0.8f, -9.4f, 0.6f, Vg.Col(255, 255, 255, 220));
        }

        Model(v, 30, [0, 1], At, (_, _) => 0, Edge(body));
        Eye(v, -1, -0.6f, 2.2f, Iris(f));
        Eye(v, 6, -0.6f, 2.2f, Iris(f));
        Cheek(v, -4, 1.4f, 1.5f);
        Cheek(v, 9, 1.4f, 1.5f);
        Smile(v, 2.5f, 0.4f, 1.4f);
        Extra(v, f, new(0, 1 - ry), new(0, 1 - ry), new(9, -6), t);
    }

    /// <summary>Tentáculo: un tubo que afina, con luz en un lado y ventosas en el otro.</summary>
    internal static void Arm(Vg v, Vector2 a, Vector2 bend, Vector2 b, float w0, float w1, uint col, uint under, int suckers, int face = 1)
    {
        const int n = 14;
        Vector2 On(float k) => Vector2.Lerp(Vector2.Lerp(a, bend, k), Vector2.Lerp(bend, b, k), k);
        Vector2 At(float u, float s)
        {
            var d = On(MathF.Min(1, u + 0.03f)) - On(MathF.Max(0, u - 0.03f));
            var l = d.Length();
            var o = l < 0.001f ? Vector2.UnitX : new Vector2(-d.Y, d.X) / l;
            return On(u) + (o * s * (w0 + ((w1 - w0) * u)) * (u > 0.94f ? 0.7f : 1));
        }

        ReadOnlySpan<float> rows = [-1, -0.5f, 0, 0.5f, 1];
        Model(v, n, rows, At, (u, s) =>
        {
            var k = s * face;
            return k < -0.8f ? Vg.Darken(col, 0.2f) : k < -0.2f ? Vg.Lighten(col, 0.24f) : k < 0.3f ? col : k < 0.8f ? Vg.Mix(col, under, 0.7f) : Vg.Mix(Vg.Darken(under, 0.2f), Deep, 0.08f);
        }, Edge(col), 0.8f);
        if (dark || v.Scale * w0 < 2.4f)
            return;
        for (var i = 0; i < suckers; i++)
        {
            var u = 0.24f + (i * 0.7f / suckers);
            var p = At(u, 0.48f * face);
            var r = (w0 + ((w1 - w0) * u)) * 0.34f;
            v.Circle(p.X, p.Y, r, Vg.Lighten(under, 0.4f), Vg.WithAlpha(Edge(col), 0.8f), 0.35f);
            v.Circle(p.X, p.Y, r * 0.4f, Vg.Darken(under, 0.3f));
        }
    }

    private static void Squid(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));

        // Dos brazos largos con pala y seis cortos.
        foreach (var side in new[] { -1f, 1f })
        {
            var s = MathF.Sin((t * 2.2f) + side) * 2;
            Arm(v, new(side * 4.4f, 5), new(side * (10 + s), 10), new((side * 8.4f) + s, 18.6f), 1.2f, 0.8f, body, belly, 0);
            Skin2(v, body, [new((side * 8.4f) + s - 1.7f, 18), new((side * 8.4f) + s, 16.4f), new((side * 8.4f) + s + 1.7f, 18), new((side * 8.4f) + s + 1.2f, 21), new((side * 8.4f) + s - 1.2f, 21)], 0.8f);
        }

        for (var i = 0; i < 6; i++)
        {
            var x = -6 + (i * 2.4f);
            var s = MathF.Sin((t * 2.8f) + (i * 0.8f)) * 2;
            Arm(v, new(x * 0.8f, 5.4f), new((x * 1.2f) + s, 11), new((x * 1.24f) + (s * 1.5f), 15.6f + (i % 2 * 1.4f)), 1.7f, 0.5f, body, belly, 5, x < 0 ? 1 : -1);
            if (f.Pattern == FishPattern.Rings && !dark)
                foreach (var y in new[] { 9.4f, 11.6f })
                    v.Ellipse((x * 1.1f) + (s * 0.6f), y, 1.8f, 0.9f, 0, Vg.Col(255, 215, 90), 0.9f);
        }

        // Aletas de la capucha, que ondean.
        foreach (var side in new[] { -1f, 1f })
        {
            Span<Vector2> root = stackalloc Vector2[8];
            Span<Vector2> tip = stackalloc Vector2[8];
            for (var i = 0; i < 8; i++)
            {
                var k = i / 7f;
                root[i] = new Vector2(side * (1.6f + (k * 4.6f)), -16 + (k * 11));
                tip[i] = new Vector2(side * (2 + (10.6f * MathF.Sin(MathF.Min(1, k * 1.2f) * MathF.PI * 0.72f))), -16.6f + (k * 11.6f) + (MathF.Sin((t * 4) - (k * 4)) * 0.8f));
            }

            Fin(v, root, tip, fin, 0.05f);
        }

        Vector2 At(float u, float s) => new(s * 9.2f * MathF.Pow(MathF.Sin(MathF.Min(1, u * 1.14f) * MathF.PI * 0.6f), 0.82f) * (u > 0.88f ? 1 - ((u - 0.88f) * 2) : 1), -18.6f + (u * 26));
        ReadOnlySpan<float> rows = [-1, -0.82f, -0.52f, -0.2f, 0.14f, 0.5f, 0.82f, 1];
        Model(v, 22, rows, At, (u, s) =>
        {
            var c = Vg.Mix(body, belly, Math.Clamp((u - 0.72f) * 4, 0, 0.85f));
            return s switch { < -0.95f => Vg.Darken(c, 0.16f), < -0.7f => Vg.Lighten(c, 0.1f), < -0.4f => Vg.Lighten(c, 0.34f), < 0 => Vg.Lighten(c, 0.08f), < 0.3f => c, < 0.7f => Vg.Darken(c, 0.1f), < 0.9f => Vg.Mix(Vg.Darken(c, 0.24f), Deep, 0.1f), _ => Vg.Mix(Vg.Darken(c, 0.2f), Vg.Col(150, 130, 210), 0.24f) };
        }, Edge(body), 0);
        if (!dark)
        {
            if (f.Pattern != FishPattern.Rings)
                Skin(v, f, 0, -8, 5.8f, 6.4f, t);
            if (Near(v))
                for (var i = 0; i < 22; i++)
                {
                    var p = At(0.14f + ((i * 0.618f) % 1 * 0.52f), -0.75f + ((i * 0.755f) % 1 * 1.5f));
                    v.Circle(p.X, p.Y, 0.24f + (i % 3 * 0.12f), Vg.WithAlpha(Vg.Darken(fin, 0.3f), 0.55f));
                }

            // El borde del manto, encima de la cabeza.
            v.Stroke(-8.6f, 1.4f, 0, -2.6f, 8.6f, 1.4f, Vg.WithAlpha(Vg.Mix(Vg.Darken(body, 0.45f), Deep, 0.2f), 0.55f), 1, 0.3f);
            v.Stroke(-8.4f, 0.4f, 0, -3.6f, 8.4f, 0.4f, Vg.WithAlpha(Vg.Lighten(body, 0.6f), 0.8f), 0.7f, 0.2f);
            v.Stroke(-4.6f, -4, -5, -9.6f, -1.6f, -14.6f, Vg.Col(255, 255, 255, 190), 1.1f, 0.1f);
        }

        Model(v, 22, [-1, 1], At, (_, _) => 0, Edge(body));
        Eye(v, -3.8f, 1.6f, 2.7f, Iris(f));
        Eye(v, 4.2f, 1.6f, 2.7f, Iris(f));
        Cheek(v, -5.8f, 5, 1.5f);
        Cheek(v, 6.2f, 5, 1.5f);
        Smile(v, 0.2f, 3.8f, 1.6f);
        Extra(v, f, new(0, -17), new(0, -17), new(9, -6), t);
    }

    /// <summary>Pinza: el puño y sus dos dedos con dientecillos. Mira hacia arriba.</summary>
    internal static void Claw(Vg v, float k, uint col, uint pale, float open, int side)
    {
        var e = v.At(Vector2.Zero, 0, k);
        e.Stretch = new Vector2(e.Stretch.X * side, e.Stretch.Y);
        var o = open;
        if (!dark)
            Skin2(e, Vg.Col(120, 48, 62), [new(-2.4f, -1), new(-1.6f, -5), new(1.8f, -5), new(2.4f, -1)], 0.6f);
        Skin2(e, col, [new(-3.6f, 3.6f), new(-5, 0), new(-4.4f - o, -4), new(-2 - (o * 0.4f), -7.6f), new(-1 - (o * 0.3f), -6.4f), new(-1.8f, -3.4f), new(-0.2f, -1), new(2.2f, -0.6f), new(4.6f, 0.4f), new(3.8f, 3.6f), new(0, 4.8f)], 1);
        Skin2(e, Vg.Darken(col, 0.05f), [new(1, 0.6f), new(1.4f, -3), new(1 + (o * 0.4f), -6.6f), new(2.6f + (o * 0.5f), -7), new(4.9f + o, -3.4f), new(4.8f, 0.4f), new(3, 1.6f)], 1);
        if (dark)
            return;
        for (var i = 0; i < 3; i++)
        {
            e.Circle(-1.9f, -5.4f + (i * 1.3f), 0.5f, pale, Edge(col), 0.3f);
            e.Circle(1.5f + (o * 0.2f), -5.2f + (i * 1.3f), 0.46f, pale, Edge(col), 0.3f);
        }

        e.Soft(-2.6f, 1, 2, 2, Vg.Lighten(col, 0.7f), 0.7f);
        e.Stroke(-4.2f, 0, -4.2f, -3.6f, -2.6f, -6, Vg.Col(255, 255, 255, 190), 0.8f, 0.1f);
        e.Circle(1.4f, 2.6f, 0.5f, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.8f));
        e.Circle(-0.4f, 3.4f, 0.36f, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.8f));
    }

    private static void Crab(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        foreach (var side in new[] { -1, 1 })
        {
            // Patas en dos tramos, con la punta fina.
            for (var i = 2; i >= 0; i--)
            {
                var k = MathF.Sin((t * 5) + (i * 1.6f) + side);
                var (a, b, c) = (new Vector2(side * (6.6f + (i * 1)), 3 + (i * 1.5f)), new Vector2(side * (15.4f - (i * 1.4f)), 3.6f + (i * 2.4f) + k), new Vector2(side * (16.4f - (i * 2)), 10.4f + (i * 1.7f)));
                var mid = (a + b) / 2;
                Arm(v, b, ((b + c) / 2) + new Vector2(side * 1.4f, 0), c, 1.15f, 0.25f, Vg.Darken(body, 0.08f), body, 0, side);
                Arm(v, a, mid - new Vector2(0, 1.6f), b, 1.5f, 1.15f, body, belly, 0, side);
                if (!dark)
                    v.Circle(b.X, b.Y, 1.1f, Vg.Lighten(body, 0.2f), Edge(body), 0.5f);
            }

            // Pinzas que saludan.
            var up = MathF.Sin((t * 2.4f) + (side * 0.8f)) * 1.8f;
            Arm(v, new(side * 8, -0.6f), new(side * 14, 1 + (up * 0.4f)), new(side * 14.2f, -4 + up), 1.9f, 1.6f, body, belly, 0, -side);
            var claw = v.At(new Vector2(side * 14.6f, -7.6f + up), side * 0.3f);
            Claw(claw, 1.02f, fin, belly, 0.5f + (0.5f * MathF.Sin(t * 3.1f)), side);
        }

        foreach (var side in new[] { -1, 1 })
        {
            // Ojos con tallo.
            v.Line(side * 3.4f, -5, side * 3.9f, -10, Edge(body), 2.8f);
            if (!dark)
                v.Line(side * 3.4f, -5, side * 3.9f, -10, Vg.Lighten(body, 0.1f), 1.7f);
        }

        // Caparazón ancho, con picos a los lados.
        Vector2 At(float u, float s)
        {
            var x = -MathF.Cos(u * MathF.PI);
            var y = MathF.Sin(u * MathF.PI);
            var w = 12.4f - (MathF.Max(0, s) * 3.4f * MathF.Sqrt(MathF.Max(0, y)));
            return new Vector2(x * w, 1.2f + (MathF.Pow(y, 0.7f) * s * (s < 0 ? 7.8f : 8.6f)));
        }

        foreach (var side in new[] { -1, 1 })
            foreach (var (x, y, l) in new[] { (11.4f, 0.4f, 2.6f), (10.4f, -2.2f, 2.2f), (8.6f, -4.4f, 1.8f) })
                v.Tri(side * (x - 1), y - 1.2f, side * (x - 0.6f), y + 1.4f, side * (x + l), y - 1.6f, K(Vg.Lighten(body, 0.2f)), Edge(body), 0.7f);
        Model(v, 26, Rows, At, (u, s) => Vg.Mix(Coat(body, belly, s - 0.12f), Vg.Mix(Vg.Darken(body, 0.35f), Deep, 0.12f), 0.35f * MathF.Pow(MathF.Abs((u * 2) - 1), 4)), Edge(body), 0);
        if (!dark)
        {
            Skin(v, f, 0, -1.9f, 8.2f, 3.6f, t);

            // Surcos y verruguitas de la concha.
            v.Stroke(-6.6f, -0.6f, -3.6f, 1.8f, -1.6f, 0.8f, Vg.WithAlpha(Vg.Darken(body, 0.45f), 0.4f), 0.7f, 0.1f);
            v.Stroke(6.6f, -0.6f, 3.6f, 1.8f, 1.6f, 0.8f, Vg.WithAlpha(Vg.Darken(body, 0.45f), 0.4f), 0.7f, 0.1f);
            for (var i = 0; i < 9; i++)
            {
                var p = At(0.18f + (i * 0.08f), -0.84f + (i % 2 * 0.14f));
                v.Circle(p.X, p.Y, 0.42f, Vg.Lighten(body, 0.5f), Vg.WithAlpha(Vg.Darken(body, 0.4f), 0.5f), 0.25f);
            }

            Gleam(v, At, 0.2f, 0.46f, -0.66f, 1.2f);
        }

        Model(v, 26, [-1, 1], At, (_, _) => 0, Edge(body));
        Eye(v, -3.9f, -11.4f, 2.7f, Iris(f));
        Eye(v, 3.9f, -11.4f, 2.7f, Iris(f));
        Cheek(v, -5.6f, 3.4f, 1.8f);
        Cheek(v, 5.6f, 3.4f, 1.8f);
        Smile(v, 0.2f, 3, 2.1f);
        Extra(v, f, new(0, -6), new(0, -6), new(6, -8), t);
    }

    private static void Shrimp(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var flex = MathF.Sin(t * 3) * 0.1f;

        // Abanico de la cola.
        for (var i = -1; i <= 1; i++)
            Fan(v, -8.6f, 10, 2.5f + (i * 0.62f) + flex, 0.32f, i == 0 ? 8.6f : 7.8f, fin, 5, 0.8f);

        // Patitas que reman.
        for (var i = 0; i < 6; i++)
        {
            var x = -4.4f + (i * 2.5f);
            var k = MathF.Sin((t * 7) + i) * 1.2f;
            v.Stroke(x, 3.2f, x + 0.6f, 6.6f, x - 1.4f + k, 10, Edge(body), 1.9f, 0.3f);
            if (!dark)
                v.Stroke(x, 3.2f, x + 0.6f, 6.6f, x - 1.3f + k, 9.6f, Vg.Lighten(fin, 0.15f), 1, 0.2f);
        }

        // Antenas largas y anténulas.
        var w = MathF.Sin(t * 2) * 1.6f;
        Whisker(v, fin, 12, -4, 20, -11, 13, -18.4f + w);
        Whisker(v, fin, 12.4f, -3, 23, -6, 22.6f, -14.4f - w);
        Whisker(v, fin, 13, -2, 19, -1.6f, 22, -5 + (w * 0.5f));

        // Placas, de la cola a la cabeza: cada una monta sobre la anterior.
        ReadOnlySpan<Vector4> seg = [new(-8.4f, 8, 3.8f, 1.2f), new(-10, 3.6f, 4.7f, 0.5f), new(-8.2f, -1.2f, 5.5f, -0.1f), new(-3.8f, -3.7f, 6.3f, -0.7f), new(1.8f, -3.6f, 6.9f, -1.2f)];
        for (var i = 0; i < seg.Length; i++)
        {
            var (x, y, r) = (seg[i].X, seg[i].Y, seg[i].Z);
            v.Circle(x, y, r, body, Edge(body), 0.95f);
            if (dark)
                continue;
            var (s, c) = MathF.SinCos(seg[i].W - 1.7f);
            v.Soft(x - (c * r * 0.5f), y - (s * r * 0.5f), r * 0.62f, r * 0.62f, belly, 0.8f);
            if (f.Pattern is FishPattern.Stripes or FishPattern.Rings)
                v.Arc(x, y, r * 0.7f, r * 0.7f, seg[i].W - 2.6f, seg[i].W - 0.8f, fin, 1.7f);
            else if (f.Pattern == FishPattern.Band && i == 2)
                v.Circle(x, y, r * 0.7f, fin);
            v.Arc(x, y, r * 0.86f, r * 0.86f, seg[i].W - 2.5f, seg[i].W - 0.8f, Vg.WithAlpha(Vg.Lighten(body, 0.7f), 0.85f), 0.8f);
            v.Arc(x, y, r * 0.5f, r * 0.5f, seg[i].W - 2.3f, seg[i].W - 1.1f, Vg.WithAlpha(Vg.Darken(body, 0.4f), 0.35f), 0.5f);
        }

        // Cabeza con su pico de sierra.
        Skin2(v, fin, [new(9.6f, -6.8f), new(13, -7.4f), new(20, -7.6f), new(14.6f, -4.6f), new(11, -3.6f)], 0.9f);
        if (!dark)
            for (var i = 0; i < 3; i++)
                v.Tri(11.4f + (i * 2.1f), -7, 13 + (i * 2.1f), -7.1f, 12.9f + (i * 2.1f), -8.8f, Vg.Lighten(fin, 0.3f), Edge(fin), 0.4f);
        Vector2 At(float u, float s) => new(8 - (MathF.Cos(u * MathF.PI) * 7.8f), -2 + (MathF.Sin(u * MathF.PI) * s * 6));
        Model(v, 22, Rows, At, (_, s) => Coat(body, belly, s), Edge(body), 0);
        if (!dark)
        {
            v.Stroke(3.6f, -6, 1.8f, -1.6f, 4, 2.4f, Vg.WithAlpha(Edge(body), 0.6f), 0.7f, 0.2f);
            Gleam(v, At, 0.24f, 0.62f, -0.7f, 0.9f);
        }

        Model(v, 22, [-1, 1], At, (_, _) => 0, Edge(body));
        if (f.Rarity >= FishRarity.Uncommon)
        {
            // Los grandes llevan pinza.
            Arm(v, new(9.6f, 2.4f), new(14, 7), new(16.6f, 5.6f), 1.7f, 1.4f, body, belly, 0);
            Claw(v.At(new Vector2(19.4f, 4.6f), 1.25f), 0.74f, fin, belly, 0.5f + (0.5f * MathF.Sin(t * 3)), 1);
        }

        Eye(v, 9.8f, -3.4f, 2.6f, Iris(f));
        Cheek(v, 8, 0.4f, 1.7f);
        Smile(v, 12, 0, 1.5f);
        Extra(v, f, new(6, -8), new(-2, -10), new(15, -4), t);
    }

    private static void Seahorse(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var bob = MathF.Sin(t * 2) * 0.8f;
        var s = v.At(new Vector2(0, bob));

        // Aleta del lomo, muy rápida.
        Span<Vector2> root = stackalloc Vector2[7];
        Span<Vector2> tip = stackalloc Vector2[7];
        for (var i = 0; i < 7; i++)
        {
            var k = i / 6f;
            root[i] = new Vector2(-4.4f, -5 + (k * 9));
            tip[i] = new Vector2(-6 - (5.4f * MathF.Sin((0.14f + (k * 0.72f)) * MathF.PI)), -5.6f + (k * 10) + (MathF.Sin((t * 14) + (i * 1.3f)) * 0.7f));
        }

        Fin(s, root, tip, fin);

        // La espina: del cuello a la espiral de la cola.
        Vector2 On(float u)
        {
            if (u < 0.5f)
            {
                var k = u * 2;
                var (a, b, c, d) = (new Vector2(0.4f, -9), new Vector2(-5.2f, -3.6f), new Vector2(2.6f, 3), new Vector2(-2.4f, 9));
                var q = 1 - k;
                return (a * q * q * q) + (b * 3 * q * q * k) + (c * 3 * q * k * k) + (d * k * k * k);
            }

            var w = (u - 0.5f) * 2;
            var ang = MathF.PI + 0.35f - (w * 7.4f);
            var r = 5.2f * (1 - (w * 0.82f));
            return new Vector2(2.6f + (MathF.Cos(ang) * r), 11 + (MathF.Sin(ang) * r));
        }

        float R(float u) => u < 0.5f ? 3.1f + (2.3f * MathF.Sin(MathF.Min(1, u * 2.4f) * MathF.PI)) - (u * 1.2f) : 2.5f * (1 - ((u - 0.5f) * 1.7f)) + 0.2f;
        Vector2 At(float u, float side)
        {
            var d = On(MathF.Min(1, u + 0.015f)) - On(MathF.Max(0, u - 0.015f));
            return On(u) + (Vector2.Normalize(new Vector2(d.Y, -d.X)) * side * (R(u) + (0.26f * MathF.Abs(MathF.Sin(u * 62)))));
        }

        // De la punta de la cola hacia arriba, por trozos, para que la espiral se monte bien.
        for (var part = 3; part >= 0; part--)
        {
            var (u0, u1) = (part * 0.25f, MathF.Min(1, (part * 0.25f) + 0.26f));
            Model(s, 16, Rows, (u, side) => At(u0 + ((u1 - u0) * u), -side), (_, side) => Coat(body, u1 > 0.6f ? body : belly, side), Edge(body), 0);
            Span<Vector2> l = stackalloc Vector2[17];
            foreach (var side in new[] { -1f, 1f })
            {
                for (var i = 0; i < 17; i++)
                    l[i] = At(u0 + ((u1 - u0) * i / 16f), side);
                s.Outline(l, Edge(body), 1, false);
            }
        }

        if (!dark)
        {
            // Anillos de la coraza.
            for (var i = 0; i < 26; i++)
            {
                var u = 0.05f + (i * 0.034f);
                var (a, b, c) = (At(u, -0.94f), At(u + 0.012f, 0), At(u, 0.94f));
                s.Stroke(a.X, a.Y, b.X, b.Y, c.X, c.Y, Vg.WithAlpha(f.Pattern == FishPattern.None ? Vg.Darken(body, 0.4f) : fin, 0.6f), 0.6f, 0.3f);
                s.Stroke(a.X, a.Y + 0.5f, b.X, b.Y + 0.5f, c.X, c.Y + 0.5f, Vg.WithAlpha(Vg.Lighten(body, 0.6f), 0.4f), 0.4f, 0.2f);
            }

            if (f.Pattern == FishPattern.Stars)
                for (var i = 0; i < 5; i++)
                {
                    var p = On(0.1f + (i * 0.1f));
                    Twinkle(s, p.X - 0.6f, p.Y, 1.7f, i, t);
                }
        }

        // Corona de puntas, hocico y cabeza.
        foreach (var (x, y, a, h) in new[] { (-4.6f, -13.4f, -2.6f, 4.4f), (-3f, -15.4f, -2f, 5.2f), (-0.4f, -16, -1.4f, 5.4f) })
        {
            var (sn, c) = MathF.SinCos(a);
            s.Tri(x - (sn * 1.4f), y + (c * 1.4f), x + (sn * 1.4f), y - (c * 1.4f), x + (c * h), y + (sn * h), K(Vg.Lighten(fin, 0.12f)), Edge(fin), 0.8f);
        }

        Skin2(s, body, [new(2.4f, -13), new(6, -11.6f), new(10.4f, -11.2f), new(12.4f, -11.4f), new(12.6f, -7.6f), new(10.4f, -8), new(6, -7.6f), new(2.4f, -7)], 1);
        if (!dark)
        {
            s.Ellipse(12.1f, -9.5f, 0.8f, 1.4f, Vg.Darken(body, 0.45f), Edge(body), 0.5f);
            s.Stroke(4, -11.2f, 7, -10.7f, 10.6f, -10.5f, Vg.Col(255, 255, 255, 170), 0.6f, 0.1f);
        }

        s.Ellipse(0, -11, 6, 5.6f, body, Edge(body), 1);
        if (!dark)
        {
            s.Soft(3, -8.8f, 3.6f, 2.6f, belly, 0.8f);
            s.Ellipse(3.4f, -10.2f, 2.4f, 2.6f, Vg.WithAlpha(body, 0.9f));
            s.Stroke(-4.6f, -11.6f, -3.6f, -15, 0, -15.6f, Vg.Col(255, 255, 255, 170), 0.8f, 0.1f);
        }

        Eye(s, 1.2f, -12, 2.7f, Iris(f));
        Cheek(s, 1.4f, -7.7f, 1.7f);
        if (f.Id == "scarf_seahorse")
        {
            var red = Vg.Col(224, 70, 84);
            var flap = MathF.Sin(t * 3) * 0.8f;
            Skin2(s, red, [new(-4, -4.4f), new(-6.6f, 0), new(-7.6f, 4 + flap), new(-4, 5 + flap), new(-3, 1), new(-1.4f, -3)], 0.9f);
            Skin2(s, red, [new(-4.8f, -6), new(0, -4.6f), new(4.4f, -6), new(4.6f, -3.6f), new(0, -2), new(-4.8f, -3.4f)], 0.9f);
            if (!dark)
            {
                foreach (var x in new[] { -3.2f, -0.4f, 2.4f })
                    s.Stroke(x, -5, x + 0.4f, -4, x, -2.8f, Vg.Col(255, 236, 226), 0.9f, 0.7f);
                s.Stroke(-7, 2.4f + flap, -5.4f, 2.6f + flap, -3.8f, 3.2f + flap, Vg.Col(255, 236, 226), 0.9f, 0.7f);
            }
        }

        Extra(s, f, new(0, -16), new(-3, -4), new(11, -9), t);
    }
}
