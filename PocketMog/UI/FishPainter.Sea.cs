using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las siluetas que solo se ven en alta mar: tiburones, mantas, pulpos, celacantos acorazados y dragones.</summary>
public static partial class FishPainter
{
    private static float Bell(float k, float at, float wide) => MathF.Exp(-MathF.Pow((k - at) / wide, 2));

    /// <summary>Halo de los legendarios.</summary>
    private static void Aura(Vg v, FishDef f, float t)
    {
        if (!dark && f.Rarity == FishRarity.Legend)
            v.Soft(0, 0, 27, 21, Vg.Lighten(C(f.Fin), 0.4f), 0.3f + (0.08f * MathF.Sin(t * 2)));
    }

    // ---------------- Tiburón ----------------

    private static void Shark(Vg v, FishDef f, float t, float swim)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        float Sway(float u) => MathF.Sin((t * 4.4f) - (u * 2.8f)) * 1.9f * swim * MathF.Pow(1 - u, 1.5f);
        float Half(float u) => u < 0.6f
            ? 1.1f + (6.2f * MathF.Pow(MathF.Sin(u / 0.6f * MathF.PI / 2), 1.25f))
            : 7.3f * MathF.Pow(MathF.Cos((u - 0.6f) / 0.4f * MathF.PI / 2), 0.56f);
        Vector2 At(float u, float s) => new(-19 + (u * 41), (s * Half(u) * (s > 0 ? 0.92f : 1)) + Sway(u) - (u > 0.72f ? (u - 0.72f) * 6 : 0));

        // La cola, con el lóbulo de arriba más largo.
        var tail = v.At(At(0.02f, 0), (Sway(0) - Sway(0.25f)) * 0.14f);
        Fin(tail, [new(1.4f, -1.2f), new(0.8f, -1), new(0.2f, -0.4f), new(0.4f, 0.4f), new(1.2f, 1.1f)], [new(-3, -12.4f), new(-6.4f, -10.6f), new(-3.4f, -2.4f), new(-4.6f, 5), new(-1.8f, 7)], fin, 0.05f);

        // Lomo, segunda aleta y anal.
        void Sail(float u0, float u1, float side, float rise, float lean)
        {
            Span<Vector2> root = stackalloc Vector2[7];
            Span<Vector2> tip = stackalloc Vector2[7];
            for (var i = 0; i < 7; i++)
            {
                var k = i / 6f;
                root[i] = At(u0 + ((u1 - u0) * k), side * 0.84f);
                var h = rise * MathF.Pow(MathF.Sin(MathF.Min(1, (1 - k) * 1.15f) * MathF.PI * 0.62f), 1.1f);
                tip[i] = At(u0 + ((u1 - u0) * k), side) + new Vector2(-lean * (0.3f + (1 - k)) * h * 0.42f, side * h);
            }

            Fin(v, root, tip, fin, 0.02f);
        }

        Sail(0.44f, 0.66f, -1, 11, 0.9f);
        Sail(0.13f, 0.22f, -1, 3.6f, 1);
        Sail(0.16f, 0.26f, 1, 3.4f, 1);
        Fan(v, At(0.5f, 0.7f).X - 2, At(0.5f, 0.7f).Y, 2.5f, 0.24f, 9, Vg.Darken(fin, 0.24f), 4, 0.9f, 0, 0, 0, 0.8f);

        uint Tone(float u, float s)
        {
            // La tripa blanca con el borde ondulado, sin mezclarse con el lomo.
            var line = 0.2f + (0.09f * MathF.Sin(u * 19)) - (u > 0.8f ? 0.06f : 0);
            var c = Vg.Mix(body, belly, Math.Clamp((s - line) * 9, 0, 1));
            return Vg.Mix(Lit(c, s), Vg.Mix(Vg.Darken(body, 0.35f), Deep, 0.12f), 0.35f * MathF.Pow(1 - u, 3));
        }

        Model(v, 30, [-1, -0.86f, -0.62f, -0.36f, -0.1f, 0.08f, 0.18f, 0.28f, 0.42f, 0.66f, 0.86f, 1], At, Tone, Edge(body), 0);
        if (!dark)
        {
            for (var i = 0; i < 5; i++)
            {
                var (a, m, b) = (At(0.63f + (i * 0.026f), -0.36f), At(0.612f + (i * 0.026f), 0), At(0.64f + (i * 0.026f), 0.32f));
                v.Stroke(a.X, a.Y, m.X, m.Y, b.X, b.Y, Vg.WithAlpha(Vg.Darken(body, 0.5f), 0.85f), 0.85f, 0.2f);
                v.Stroke(a.X + 0.6f, a.Y, m.X + 0.6f, m.Y, b.X + 0.6f, b.Y, Vg.Col(255, 255, 255, 90), 0.4f, 0.1f);
            }

            // Cicatrices de viejo lobo de mar y pecas del morro.
            var c = At(0.36f, -0.42f);
            v.Stroke(c.X - 3, c.Y - 1.4f, c.X, c.Y, c.X + 3.6f, c.Y - 0.4f, Vg.WithAlpha(Vg.Lighten(body, 0.6f), 0.85f), 0.7f, 0.1f);
            for (var i = 0; i < 3; i++)
                v.Line(c.X - 1.6f + (i * 1.7f), c.Y - 1.6f, c.X - 1 + (i * 1.7f), c.Y + 0.7f, Vg.WithAlpha(Vg.Lighten(body, 0.6f), 0.8f), 0.5f);
            for (var i = 0; i < 9; i++)
            {
                var p = At(0.86f + ((i * 0.618f) % 1 * 0.1f), -0.7f + ((i * 0.37f) % 1 * 0.7f));
                v.Circle(p.X, p.Y, 0.24f, Vg.WithAlpha(Vg.Darken(body, 0.5f), 0.8f));
            }

            Gleam(v, At, 0.3f, 0.78f, -0.66f, 1);
        }

        Model(v, 30, [-1, 1], At, (_, _) => 0, Edge(body));

        // Sonrisa llena de dientes.
        var jaw = At(0.86f, 0.5f);
        if (!dark)
        {
            var (x, y) = (jaw.X, jaw.Y);
            v.Fan(new Vector2(x - 0.6f, y), Craft.Soft(new(x - 5.4f, y - 0.8f), new(x - 1, y - 1), new(x + 3.4f, y - 2.6f), new(x + 1.4f, y + 0.8f), new(x - 2.4f, y + 1.6f)), Vg.Col(120, 38, 60), MogPainter.Line, 0.8f);
            for (var i = 0; i < 5; i++)
                v.Tri(x - 4.6f + (i * 1.5f), y - 0.9f - (i * 0.24f), x - 3.3f + (i * 1.5f), y - 1 - (i * 0.28f), x - 3.9f + (i * 1.5f), y + 0.7f - (i * 0.24f), Snow, MogPainter.Line, 0.35f);
            for (var i = 0; i < 3; i++)
                v.Tri(x - 3 + (i * 1.5f), y + 1.3f - (i * 0.3f), x - 1.9f + (i * 1.5f), y + 1.1f - (i * 0.3f), x - 2.5f + (i * 1.5f), y - (i * 0.3f), Snow, MogPainter.Line, 0.35f);
        }

        var eye = At(0.83f, -0.3f);
        Eye(v, eye.X, eye.Y, 2, Vg.Col(255, 196, 70));
        if (!dark)
            v.Stroke(eye.X - 2.6f, eye.Y - 1.9f, eye.X, eye.Y - 2.6f, eye.X + 2.5f, eye.Y - 0.7f, Edge(body), 1.3f, 0.2f);
        Cheek(v, eye.X - 1.6f, eye.Y + 3.2f, 1.6f);
        var side = At(0.58f, 0.42f);
        Fan(v, side.X, side.Y, 2.35f - (MathF.Sin(t * 2.4f) * 0.16f), 0.3f, 12, fin, 5, 1, 0, 0, 0, 0.9f);
        Extra(v, f, At(0.8f, -1), At(0.5f, -1), At(1, 0), t);
    }

    // ---------------- Manta ----------------

    private static void Manta(Vg v, FishDef f, float t, float swim)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        Aura(v, f, t);

        // Vista tres cuartos: el ala de atrás asoma, la de delante bate.
        var beat = MathF.Sin(t * 2.4f * MathF.Max(0.7f, swim));
        for (var i = 0; i < 2; i++)
        {
            var (w, col) = i == 0 ? (3.2f, Edge(body)) : (1.7f, Vg.Darken(body, 0.1f));
            v.Stroke(-9, 1, -17, 2 + (MathF.Sin(t * 3) * 2), -25, -1 + (MathF.Sin((t * 3) - 1) * 4), col, w, 0.12f);
        }

        // Un rombo de puntas echadas hacia atrás; las alas suben y bajan, y la de atrás se ve más corta.
        float Span(float u) => u < 0.56f ? 1.2f + (18.4f * MathF.Pow(u / 0.56f, 1.5f)) : 3.4f + (16.2f * MathF.Pow(MathF.Cos((u - 0.56f) / 0.44f * MathF.PI / 2), 0.9f));
        Vector2 At(float u, float s)
        {
            var k = MathF.Abs(s);
            var y = s * Span(u) * (s < 0 ? 0.8f - (0.1f * beat) : 0.92f + (0.1f * beat));
            return new Vector2(-13 + (u * 26) - (k * k * (4.6f + (u * 4))), y + (k * k * k * beat * (s < 0 ? -2.6f : 2)));
        }

        Model(v, 26, [-1, -0.9f, -0.7f, -0.48f, -0.28f, -0.12f, 0.04f, 0.2f, 0.36f, 0.56f, 0.76f, 0.92f, 1], At, (u, s) =>
        {
            var k = MathF.Abs(s);
            var c = Vg.Mix(body, fin, Math.Clamp((k - 0.2f) * 0.9f, 0, 0.7f));
            c = s < 0 ? Vg.Darken(c, 0.1f * k) : c;

            // El lomo abultado, con luz por arriba y sombra por abajo.
            c = s is > -0.3f and < 0 ? Vg.Lighten(c, 0.3f) : s is >= 0 and < 0.1f ? Vg.Lighten(c, 0.12f) : s is > 0.15f and < 0.4f ? Vg.Mix(Vg.Darken(c, 0.16f), Deep, 0.08f) : c;
            c = k > 0.86f ? Vg.Mix(c, belly, 0.45f) : c;
            return u > 0.86f ? Vg.Lighten(c, 0.14f) : Vg.Mix(c, Vg.Mix(Vg.Darken(body, 0.4f), Deep, 0.2f), 0.4f * MathF.Pow(1 - u, 2));
        }, Edge(body), 1.1f);
        if (!dark)
        {
            foreach (var d in new[] { -1f, 1f })
            {
                for (var i = 0; i < 5; i++)
                {
                    var (a, m, b) = (At(0.3f + (i * 0.11f), d * 0.32f), At(0.34f + (i * 0.1f), d * 0.6f), At(0.42f + (i * 0.07f), d * 0.88f));
                    v.Stroke(a.X, a.Y, m.X, m.Y, b.X, b.Y, Vg.WithAlpha(Vg.Darken(fin, 0.35f), 0.4f), 0.6f, 0.1f);
                }

                for (var i = 0; i < 8; i++)
                {
                    var p = At(0.3f + ((i * 0.618f) % 1 * 0.44f), d * (0.26f + ((i * 0.755f) % 1 * 0.54f)));
                    var r = 0.7f + (i % 3 * 0.35f);
                    switch (f.Pattern)
                    {
                        case FishPattern.Stars:
                            v.Star(p.X, p.Y, r * 1.5f, Vg.WithAlpha(belly, 0.95f), i);
                            break;
                        case FishPattern.Rings:
                            v.Circle(p.X, p.Y, r * 1.2f, Vg.WithAlpha(belly, 0.25f), Vg.WithAlpha(belly, 0.8f), 0.6f);
                            break;
                        default:
                            v.Circle(p.X, p.Y, r, Vg.WithAlpha(Vg.Darken(body, 0.32f), 0.6f));
                            break;
                    }
                }
            }

            var (g0, g1, g2) = (At(0.24f, -0.14f), At(0.56f, -0.2f), At(0.84f, -0.3f));
            v.Stroke(g0.X, g0.Y, g1.X, g1.Y, g2.X, g2.Y, Vg.Col(255, 255, 255, 170), 1.1f, 0.05f);
        }

        // Los cuernos del morro, que se enrollan.
        foreach (var s in new[] { -1, 1 })
        {
            var a = new Vector2(11.4f, s * 2.8f);
            v.Stroke(a.X, a.Y, a.X + 5.4f, a.Y - 0.4f, a.X + 5.6f, a.Y + 3.4f, Edge(body), 3.2f, 0.45f);
            v.Stroke(a.X, a.Y, a.X + 5.4f, a.Y - 0.4f, a.X + 5.6f, a.Y + 3.2f, K(Vg.Lighten(body, s < 0 ? 0 : 0.16f)), 1.8f, 0.4f);
        }

        Eye(v, 8, -2.8f, 1.9f, Iris(f));
        Eye(v, 8.4f, 2.6f, 2.1f, Iris(f));
        Cheek(v, 5.6f, 4.4f, 1.4f);
        Smile(v, 11.6f, 0.4f, 1.3f);
        Extra(v, f, new(5, -5), new(-2, -6), new(13, 0), t);
        if (!dark && f.Rarity == FishRarity.Legend)
            Sparkle(v, t);
    }

    // ---------------- Pulpo y kraken ----------------

    private static void Octopus(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var legend = f.Rarity == FishRarity.Legend;
        Aura(v, f, t);

        // Los tentáculos de detrás, y luego los de delante, cada uno a su aire.
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < 4; i++)
            {
                var side = i < 2 ? -1f : 1f;
                var far = i % 2 == 0;
                var s = MathF.Sin((t * 1.9f) + (i * 1.7f) + (pass * 0.9f)) * 2.4f;
                var root = new Vector2(side * (far ? 6.4f : 2.6f), 5.4f + pass);
                var reach = pass == 0 ? (far ? 20 : 12) : far ? 14.5f : 6;
                var drop = pass == 0 ? (far ? 5 : 16) : far ? 15 : 19.5f;
                var tip = new Vector2((side * reach) + s, drop + (s * 0.4f));
                var bend = new Vector2(side * ((reach * 0.62f) + 2), 13 + (pass * 2) - (s * 0.6f));
                var col = pass == 0 ? Vg.Darken(body, 0.2f) : body;
                Arm(v, root, bend, tip, 3.1f, 0.9f, col, belly, 7, side < 0 ? 1 : -1);

                // La punta se enrosca.
                var curl = new Vector2(tip.X + (side * 1.8f), tip.Y - 1.6f);
                v.Arc(curl.X, curl.Y, 1.9f, 1.9f, side > 0 ? 2.6f : -2.2f, side > 0 ? 6 : 1.2f, Edge(body), 2);
                v.Arc(curl.X, curl.Y, 1.9f, 1.9f, side > 0 ? 2.6f : -2.2f, side > 0 ? 6 : 1.2f, K(col), 1);
            }
        }

        // La cabezota.
        var puff = 1 + (0.03f * MathF.Sin(t * 1.9f));
        Vector2 At(float u, float s) => new(s * puff * (u < 0.52f ? 11.8f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((0.52f - u) / 0.52f, 2.2f))) : 11.8f - (4.4f * MathF.Pow(MathF.Sin((u - 0.52f) / 0.48f * MathF.PI / 2), 2))), -19.4f + (u * 28));
        Model(v, 24, [-1, -0.84f, -0.56f, -0.24f, 0.1f, 0.46f, 0.78f, 1], At, (u, s) =>
        {
            var c = Vg.Mix(Vg.Lighten(body, 0.06f), fin, Math.Clamp((0.3f - u) * 1.6f, 0, 0.4f));
            return s switch { < -0.95f => Vg.Darken(c, 0.18f), < -0.7f => Vg.Lighten(c, 0.12f), < -0.4f => Vg.Lighten(c, 0.36f), < 0 => Vg.Lighten(c, 0.1f), < 0.3f => c, < 0.7f => Vg.Darken(c, 0.12f), _ => Vg.Mix(Vg.Darken(c, 0.26f), Vg.Col(150, 130, 210), 0.16f) };
        }, Edge(body), 1.1f);
        if (!dark)
        {
            for (var i = 0; i < 11; i++)
            {
                var p = At(0.1f + ((i * 0.618f) % 1 * 0.42f), -0.74f + ((i * 0.755f) % 1 * 1.5f));
                var r = 0.8f + (i % 3 * 0.45f);
                if (f.Pattern == FishPattern.Rings)
                {
                    v.Circle(p.X, p.Y, r + 0.6f, Vg.WithAlpha(Vg.Lighten(fin, 0.24f), 0.85f), Vg.WithAlpha(Vg.Darken(fin, 0.4f), 0.8f), 0.5f);
                    v.Circle(p.X, p.Y, r * 0.5f, Vg.WithAlpha(Vg.Darken(body, 0.3f), 0.9f));
                }
                else
                {
                    v.Circle(p.X, p.Y, r, Vg.WithAlpha(Vg.Darken(fin, 0.12f), 0.7f));
                    v.Circle(p.X - (r * 0.3f), p.Y - (r * 0.3f), r * 0.35f, Vg.Col(255, 255, 255, 90));
                }
            }

            v.Stroke(-8.4f, -6, -8.4f, -12.6f, -3.4f, -16.2f, Vg.Col(255, 255, 255, 190), 1.4f, 0.1f);
            v.Circle(-7.4f, -2.6f, 0.7f, Vg.Col(255, 255, 255, 170));
        }

        Eye(v, -4.4f, 1, 3, Iris(f));
        Eye(v, 4.6f, 1, 3, Iris(f));
        if (legend && !dark)
        {
            v.Stroke(-8, -3.4f, -5, -4, -1.6f, -1.8f, Edge(body), 1.5f, 0.2f);
            v.Stroke(8, -3.4f, 5, -4, 1.8f, -1.8f, Edge(body), 1.5f, 0.2f);
        }

        Cheek(v, -7, 4.6f, 1.7f);
        Cheek(v, 7.2f, 4.6f, 1.7f);
        if (!dark)
        {
            // El sifón, que sopla burbujitas.
            v.Circle(0.1f, 5, 1.7f, Vg.Darken(body, 0.2f), Edge(body), 0.9f);
            v.Circle(0.1f, 5, 0.8f, Vg.Col(90, 34, 60));
            var k = (t * 0.6f) % 1;
            v.Circle(2 + (k * 4), 3 - (k * 9), 0.7f + (k * 0.8f), Vg.Col(255, 255, 255, (int)(90 * (1 - k))), Vg.Col(255, 255, 255, (int)(200 * (1 - k))), 0.4f);
        }

        Extra(v, f, new(0, -17.6f), new(0, -17.6f), new(10, -4), t);
        if (!dark && legend)
            Sparkle(v, t);
    }

    // ---------------- Celacanto acorazado ----------------

    private static void Armored(Vg v, FishDef f, float t, float swim)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        float Sway(float u) => MathF.Sin((t * 3.4f) - (u * 2.4f)) * 1.1f * swim * MathF.Pow(1 - u, 1.4f);
        float Half(float u) => u < 0.6f ? 2.6f + (6.8f * MathF.Pow(MathF.Sin(u / 0.6f * MathF.PI / 2), 0.8f)) : 9.4f * MathF.Pow(MathF.Cos((u - 0.6f) / 0.4f * MathF.PI / 2), 0.42f);
        Vector2 At(float u, float s) => new(-15 + (u * 34), (s * Half(u)) + Sway(u));

        // Cola redonda de tres lóbulos y aletas carnosas, como los de antes.
        var root = At(0, 0);
        Fan(v, root.X + 1.6f, root.Y, 3.14f, 0.95f, 10, fin, 9, 1.1f, 0, 0, 0, 0.9f);
        Fan(v, root.X - 3, root.Y, 3.14f, 0.3f, 10, Vg.Lighten(fin, 0.12f), 4, 1, 0, 0, 0, 0.8f);
        foreach (var (u, s, mid, len) in new[] { (0.62f, -0.9f, -2.1f, 9f), (0.26f, -0.9f, -2.3f, 7.4f), (0.24f, 0.86f, 2.3f, 7.4f), (0.46f, 0.9f, 2.1f, 7f) })
        {
            var p = At(u, s);
            var (sin, cos) = MathF.SinCos(mid);
            var q = p + new Vector2(cos * 3.2f, sin * 3.2f);
            v.Stroke(p.X, p.Y, (p.X + q.X) / 2, (p.Y + q.Y) / 2, q.X, q.Y, Edge(body), 5, 0.9f);
            v.Stroke(p.X, p.Y, (p.X + q.X) / 2, (p.Y + q.Y) / 2, q.X, q.Y, K(Vg.Darken(body, 0.1f)), 3.4f, 0.9f);
            Fan(v, q.X, q.Y, mid + (MathF.Sin((t * 3) + (u * 9)) * 0.14f), 0.62f, len, fin, 6, 1, 0, 0, 0, 0.8f);
        }

        Model(v, 28, Rows, At, (u, s) => Vg.Mix(Coat(body, belly, s), Vg.Mix(Vg.Darken(body, 0.4f), Deep, 0.2f), 0.3f * MathF.Pow(1 - u, 2)), Edge(body), 0);
        if (!dark)
        {
            // Placas de hierro remachadas, una fila encima de otra.
            for (var j = 0; j < 4; j++)
            {
                for (var i = 0; i < 8; i++)
                {
                    var u = 0.08f + (i * 0.072f) + (j % 2 * 0.036f);
                    var s = -0.74f + (j * 0.42f);
                    var (a, b, c, d) = (At(u, s - 0.2f), At(u + 0.078f, s - 0.2f), At(u + 0.078f, s + 0.24f), At(u, s + 0.24f));
                    var m = (a + b + c + d) / 4;
                    var tone = Vg.Mix(body, belly, Math.Clamp(j * 0.2f, 0, 0.6f));
                    MogPainter.Solid(v, m, Craft.Soft(new Vector2(d.X - 1.2f, (a.Y + d.Y) / 2), a, b, c, d), Vg.Lighten(tone, 0.1f + (i % 3 * 0.05f)), Vg.Darken(tone, 0.24f), Vg.WithAlpha(Edge(body), 0.85f), 0.55f, 0.86f, -0.3f, -0.4f);
                    v.Circle(m.X - 0.9f, m.Y, 0.34f, Vg.WithAlpha(Vg.Darken(tone, 0.5f), 0.9f));
                }
            }

            // Runas que laten.
            var glow = 0.55f + (0.45f * MathF.Sin(t * 2.2f));
            for (var i = 0; i < 4; i++)
            {
                var p = At(0.2f + (i * 0.13f), 0.02f);
                v.Soft(p.X, p.Y, 2.4f, 2.4f, Vg.Col(110, 230, 255), 0.5f * glow);
                v.Poly(new Vector2[] { p + new Vector2(0, -1.7f), p + new Vector2(1.2f, 0), p + new Vector2(0, 1.7f), p + new Vector2(-1.2f, 0) }, Vg.Mix(Vg.Col(60, 120, 160), Vg.Col(190, 250, 255), glow), Edge(body), 0.4f);
            }
        }

        // El yelmo.
        Model(v, 12, Rows, (u, s) => At(0.68f + (u * 0.32f), s * 1.02f), (u, s) => Lit(Vg.Lighten(Vg.Mix(body, Vg.Col(180, 196, 206), 0.4f), 0.05f), s), Edge(body), 1.1f);
        if (!dark)
        {
            var (h0, h1, h2) = (At(0.74f, -0.98f), At(0.7f, 0), At(0.74f, 0.98f));
            v.Stroke(h0.X, h0.Y, h1.X - 1, h1.Y, h2.X, h2.Y, Vg.WithAlpha(Edge(body), 0.8f), 0.9f, 0.3f);
            for (var i = 0; i < 5; i++)
            {
                var p = At(0.712f, -0.7f + (i * 0.35f));
                v.Circle(p.X, p.Y, 0.66f, Vg.Col(226, 200, 140), Edge(body), 0.4f);
            }

            v.Stroke(At(0.8f, -0.7f).X, At(0.8f, -0.7f).Y, At(0.9f, -0.7f).X, At(0.9f, -0.72f).Y, At(0.96f, -0.4f).X, At(0.96f, -0.4f).Y, Vg.Col(255, 255, 255, 170), 1, 0.2f);
        }

        var eye = At(0.84f, -0.22f);
        Eye(v, eye.X, eye.Y, 2.8f, Vg.Col(110, 220, 250));
        Cheek(v, eye.X - 1, eye.Y + 4.4f, 1.6f);
        var lip = At(0.96f, 0.3f);
        if (!dark)
            v.Stroke(lip.X - 5.6f, lip.Y + 2.6f, lip.X - 2, lip.Y + 0.2f, lip.X + 1, lip.Y + 0.8f, Edge(body), 1, 0.2f);
        var side = At(0.62f, 0.4f);
        Fan(v, side.X, side.Y, 2.5f - (MathF.Sin(t * 2.6f) * 0.2f), 0.6f, 8.4f, fin, 7, 1.1f, 0, 0, 0, 0.9f);
        if (f.Extra != FishExtra.Rune)
            Extra(v, f, At(0.8f, -1), At(0.5f, -1), At(1, 0), t);
    }

    // ---------------- Dragón marino ----------------

    private static void Dragon(Vg v, FishDef f, float t, float swim)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        Aura(v, f, t);

        // Cuerpo de serpiente en ese: de la cola (0) al cuello (1).
        Vector2 Mid(float u)
        {
            var x = -22 + (u * 31);
            var y = (MathF.Sin((u * 7.2f) - (t * 2.2f * MathF.Max(0.6f, swim))) * (6.6f - (u * 2.4f))) + 4 - (u * u * 11);
            return new Vector2(x, y);
        }

        float Half(float u) => 0.7f + (4.4f * MathF.Pow(MathF.Sin(MathF.Min(1, 0.1f + (u * 0.9f)) * MathF.PI * 0.62f), 1.1f));
        Vector2 At(float u, float s)
        {
            var d = Mid(MathF.Min(1, u + 0.02f)) - Mid(MathF.Max(0, u - 0.02f));
            var n = Vector2.Normalize(new Vector2(-d.Y, d.X));
            return Mid(u) + (n * s * Half(u));
        }

        // Crin de llamas por el lomo y abanico de la cola.
        const int m = 19;
        Span<Vector2> root = stackalloc Vector2[m];
        Span<Vector2> tip = stackalloc Vector2[m];
        for (var i = 0; i < m; i++)
        {
            var u = 0.04f + (i / (m - 1f) * 0.94f);
            root[i] = At(u, -0.8f);
            var h = (i % 2 == 0 ? 4.2f : 2.4f) * (0.6f + (0.4f * MathF.Sin(u * MathF.PI)));
            tip[i] = root[i] + (Vector2.Normalize(At(u, -1) - At(u, 0)) * h) + new Vector2(-0.7f + (MathF.Sin((t * 5) + i) * 0.4f), 0);
        }

        Fin(v, root, tip, fin, 0.02f);
        var end = Mid(0);
        var back = Mid(0.06f) - end;
        Fan(v, end.X + 1, end.Y, MathF.Atan2(-back.Y, -back.X), 0.8f, 8, fin, 7, 1.1f, 0.3f, 0, 0, 0.9f);

        Model(v, 44, Rows, At, (u, s) =>
        {
            var c = Vg.Mix(body, belly, Math.Clamp((s - 0.24f) * 5, 0, 1));
            return Vg.Mix(Lit(c, s), Vg.Mix(Vg.Darken(body, 0.35f), Deep, 0.15f), 0.3f * MathF.Pow(1 - u, 2));
        }, Edge(body), 1.1f);
        if (!dark)
        {
            for (var i = 0; i < 24; i++)
            {
                // Escamas en media luna y anillas de la tripa.
                var u = 0.06f + (i * 0.039f);
                foreach (var s in new[] { -0.55f, -0.12f })
                {
                    var p = At(u + (s < -0.3f ? 0.018f : 0), s);
                    v.Arc(p.X, p.Y, 1.15f, 1.15f, -1.4f, 1.4f, Vg.WithAlpha(Vg.Darken(body, 0.45f), 0.6f), 0.5f);
                    v.Arc(p.X - 0.4f, p.Y, 1, 1, -1, 1, Vg.WithAlpha(Vg.Lighten(body, 0.6f), 0.5f), 0.4f);
                }

                var (a, b) = (At(u, 0.42f), At(u - 0.006f, 0.92f));
                v.Line(a.X, a.Y, b.X, b.Y, Vg.WithAlpha(Vg.Darken(belly, 0.35f), 0.7f), 0.5f);
            }

            Gleam(v, At, 0.4f, 0.92f, -0.6f, 0.8f);
        }

        // Una aleta a modo de ala.
        var wing = At(0.68f, 0.1f);
        Fan(v, wing.X, wing.Y, 2.2f + (MathF.Sin(t * 3) * 0.3f), 0.6f, 9.5f, fin, 6, 1.1f, 0.2f, 0, 0, 0.9f);

        // Cabeza: hocico largo, bigotes, barba y cuernos dorados.
        var h0 = Mid(1);
        var e = v.At(h0 + new Vector2(1.6f, -0.6f), (MathF.Sin(t * 2.2f) * 0.06f) + 0.1f);
        var gold = Vg.Col(250, 206, 104);
        foreach (var k in new[] { 0, 1 })
        {
            var x = k * 2.6f;
            e.Stroke(-1 + x, -4.4f, -4 + x, -10, -8.6f + x, -11.6f, Edge(body), 2.8f, 0.2f);
            e.Stroke(-1 + x, -4.4f, -4 + x, -10, -8.6f + x, -11.6f, K(k == 0 ? Vg.Darken(gold, 0.16f) : gold), 1.6f, 0.16f);
            e.Stroke(-3.4f + x, -8, -3 + x, -10.6f, -1.4f + x, -12, Edge(body), 1.8f, 0.2f);
            e.Stroke(-3.4f + x, -8, -3 + x, -10.6f, -1.4f + x, -12, K(gold), 0.9f, 0.16f);
        }

        Fan(e, -2.6f, 0.4f, 2.9f + (MathF.Sin(t * 3) * 0.1f), 0.7f, 7.4f, fin, 7, 1.1f, 0.2f, 0, 0, 0.9f);
        Skin2(e, body, [new(-5, -2.4f), new(-2.4f, -5.4f), new(2.4f, -5.2f), new(5.4f, -2.6f), new(11, -2.2f), new(12.6f, 0.2f), new(10.6f, 2.2f), new(5, 2.6f), new(1.4f, 4.8f), new(-3.4f, 4)], 1.1f);
        if (!dark)
        {
            e.Fan(new Vector2(5, 3), Craft.Soft(new(0.4f, 3.4f), new(5, 1.9f), new(10.8f, 1.7f), new(9.4f, 3.6f), new(3.4f, 5)), Vg.Col(130, 40, 60), MogPainter.Line, 0.8f);
            foreach (var x in new[] { 4.6f, 7f, 9.4f })
                e.Tri(x - 0.7f, 2, x + 0.7f, 1.9f, x + 0.1f, 3.6f, Snow, MogPainter.Line, 0.35f);
            e.Stroke(2, 5, 5.4f, 5.7f, 9.6f, 4, Edge(body), 1.8f, 0.3f);
            e.Stroke(2, 5, 5.4f, 5.6f, 9.4f, 3.9f, belly, 1, 0.3f);
            e.Circle(11, -0.9f, 0.5f, Edge(body));
            e.Soft(1, -3.4f, 3, 1.4f, Snow, 0.5f, 0.1f);
        }

        foreach (var s in new[] { 0, 1 })
            Whisker(e, fin, 10.4f, 0.8f + s, 15, -2 + (s * 5) + MathF.Sin((t * 2.4f) + s), 16.4f, 5 + (s * 4) + (MathF.Sin((t * 2.4f) - 1) * 1.6f));
        Fan(e, 0.4f, 4.6f, 2, 0.5f, 5.4f, Vg.Lighten(fin, 0.2f), 5, 1, 0, 0, 0, 0.7f);
        Eye(e, 3, -1.6f, 2, Vg.Col(255, 200, 80));
        if (!dark)
            e.Stroke(0.4f, -4, 3, -4.4f, 5.6f, -2.4f, Edge(body), 1.3f, 0.2f);
        Cheek(e, 0.6f, 1.6f, 1.4f);
        if (!dark)
            Sparkle(v, t);
    }
}
