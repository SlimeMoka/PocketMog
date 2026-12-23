using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Los peces del Lago Moguri. Cada uno se monta con su silueta, sus tres colores, un dibujo en la piel y un adorno.
/// Miran a la derecha y caben en un cuadro de unas 48 unidades centrado en el origen.
/// </summary>
public static partial class FishPainter
{
    /// <summary>Todo en sombra: los que aún no se han pescado.</summary>
    private static bool dark;

    private static readonly uint Shade = Vg.Col(62, 70, 96);

    private static uint L => dark ? Vg.Col(46, 52, 74) : MogPainter.Line;

    /// <summary>Contorno de los peces con cuerpo de pez: medio largo, medio alto, dónde está lo más ancho (0 cola, 1 morro) y lo afilado que es.</summary>
    private readonly record struct Body(float Len, float High, float Peak, float Sharp, float Wave);

    private static uint C(uint rgb) => dark ? Shade : Vg.Col((int)(rgb >> 16) & 255, (int)(rgb >> 8) & 255, (int)rgb & 255);

    private static uint K(uint col) => dark ? Shade : col;

    /// <summary>Dibuja el pez. <paramref name="swim"/>: lo que mueve la cola (1 normal, más si pelea).</summary>
    public static void Draw(Vg v, FishDef f, float t, float swim = 1, bool silhouette = false)
    {
        dark = silhouette;
        v.Flat |= silhouette;
        try
        {
            switch (f.Shape)
            {
                case FishShape.Puffer:
                    Puffer(v, f, t);
                    break;
                case FishShape.Flat:
                    Flat(v, f, t, swim);
                    break;
                case FishShape.Eel:
                    Eel(v, f, t, swim);
                    break;
                case FishShape.Jelly:
                    Jelly(v, f, t);
                    break;
                case FishShape.Squid:
                    Squid(v, f, t);
                    break;
                case FishShape.Crab:
                    Crab(v, f, t);
                    break;
                case FishShape.Shrimp:
                    Shrimp(v, f, t);
                    break;
                case FishShape.Seahorse:
                    Seahorse(v, f, t);
                    break;
                case FishShape.Shark:
                    Shark(v, f, t, swim);
                    break;
                case FishShape.Manta:
                    Manta(v, f, t, swim);
                    break;
                case FishShape.Octopus:
                    Octopus(v, f, t);
                    break;
                case FishShape.Armored:
                    Armored(v, f, t, swim);
                    break;
                case FishShape.Dragon:
                    Dragon(v, f, t, swim);
                    break;
                default:
                    Swimmer(v, f, t, swim);
                    break;
            }
        }
        finally
        {
            dark = false;
        }
    }

    /// <summary>Un ingrediente de pescado (recetas y platos): el pez o, si vale cualquiera, un pescadito.</summary>
    public static void Item(Vg v, string item, float t)
    {
        var f = LakeCatalog.OfItem(item) ?? LakeCatalog.Fish[0];
        Draw(v, f, t, 0.5f);
    }

    /// <summary>Color de cada calidad.</summary>
    public static uint QualityColor(FishQuality q) => q switch
    {
        FishQuality.Platinum => Vg.Col(190, 236, 255),
        FishQuality.Gold => Vg.Col(255, 208, 76),
        FishQuality.Silver => Vg.Col(205, 212, 228),
        _ => Vg.Col(214, 142, 86),
    };

    /// <summary>Medalla de la calidad, con su cinta. Cabe en un círculo de radio 8 más la cinta.</summary>
    public static void Medal(Vg v, FishQuality q, float t)
    {
        var col = QualityColor(q);
        var edge = Vg.Darken(col, 0.5f);
        var ribbon = q switch { FishQuality.Platinum => Vg.Col(140, 110, 230), FishQuality.Gold => Vg.Col(225, 75, 80), FishQuality.Silver => Vg.Col(80, 130, 215), _ => Vg.Col(95, 160, 90) };
        v.Poly(new Vector2[] { new(-5, 3), new(-1, 5), new(-3, 13), new(-5, 10.4f), new(-8, 11) }, ribbon, edge, 0.7f);
        v.Poly(new Vector2[] { new(5, 3), new(8, 11), new(5, 10.4f), new(3, 13), new(1, 5) }, Vg.Darken(ribbon, 0.12f), edge, 0.7f);
        v.Circle(0, 0, 7.4f, col, edge, 1.1f);
        v.Circle(0, 0, 5.2f, Vg.Lighten(col, 0.3f), Vg.Darken(col, 0.2f), 0.7f);
        v.Star(0, 0, 3.7f, Vg.Darken(col, 0.32f));
        v.Arc(0, 0, 6.2f, 6.2f, MathF.PI * 1.05f, MathF.PI * 1.45f, Vg.Col(255, 255, 255, 220), 1);
        if (q == FishQuality.Platinum)
        {
            var k = 0.5f + (0.5f * MathF.Sin(t * 4));
            v.Star(5.6f, -5.4f, 2 + (2 * k), Vg.Col(255, 255, 255, (int)(140 + (115 * k))), t);
        }
    }

    // ---------------- Con cuerpo de pez ----------------

    private static Body BodyOf(FishShape s) => s switch
    {
        FishShape.Slim => new(16, 5.2f, 0.58f, 0.8f, 1.2f),
        FishShape.Round => new(12.5f, 9.6f, 0.55f, 0.55f, 0.7f),
        FishShape.Tall => new(10.5f, 11.5f, 0.52f, 0.75f, 0.5f),
        FishShape.Cat => new(15.5f, 6.8f, 0.72f, 0.6f, 1.1f),
        FishShape.Angler => new(13, 9.4f, 0.64f, 0.55f, 0.6f),
        FishShape.Koi => new(14, 6.4f, 0.6f, 0.65f, 1.4f),
        FishShape.Sword => new(13.5f, 5.8f, 0.62f, 0.75f, 0.9f),
        _ => new(14, 7.6f, 0.57f, 0.65f, 1f),
    };

    private static void Swimmer(Vg v, FishDef f, float t, float swim)
    {
        var b = BodyOf(f.Shape);
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var shape = f.Shape;

        // u: 0 en la cola, 1 en el morro. La cola se mueve más que la cabeza.
        float Sway(float u) => MathF.Sin((t * 6) - (u * 2.4f)) * b.Wave * swim * MathF.Pow(1 - u, 1.4f);
        float Half(float u)
        {
            var k = u < b.Peak ? u / b.Peak : (1 - u) / (1 - b.Peak);
            var end = u < b.Peak ? 0.2f : 0;
            return b.High * (end + ((1 - end) * MathF.Pow(MathF.Sin(Math.Clamp(k, 0, 1) * MathF.PI / 2), b.Sharp)));
        }

        Vector2 At(float u, float side) => new((u * 2 * b.Len) - b.Len, (side * Half(u)) + Sway(u));

        if (!dark && f.Rarity == FishRarity.Legend)
            v.Soft(0, 0, 25, 19, Vg.Lighten(fin, 0.5f), 0.3f + (0.08f * MathF.Sin(t * 2)));

        var root = At(0, 0);
        Tail(v, shape, root, Sway(0) - Sway(0.25f), fin, t, swim);
        Fins(v, shape, At, fin, t, swim);

        // Mitad de atrás de otro color, si toca.
        var half = f.Pattern == FishPattern.Half;
        uint Base(float u) => half ? Vg.Mix(fin, body, Math.Clamp((u - 0.4f) / 0.12f, 0, 1)) : body;
        Model(v, 26, Rows, At, (u, s) =>
        {
            var c = Coat(Base(u), belly, s);

            // La cola en sombra, la cabeza con más luz.
            c = Vg.Mix(c, Vg.Mix(Vg.Darken(Base(u), 0.3f), Deep, 0.12f), 0.42f * MathF.Pow(1 - u, 3));
            return u > 0.66f && s < 0.3f ? Vg.Lighten(c, 0.1f) : c;
        }, Edge(body), 0);
        if (!dark)
        {
            Scaled(v, At, Half, b.Len, f.Pattern == FishPattern.Scales ? fin : 0, body);
            Marks(v, f, At, Half, t);

            // Línea del costado y luz del lomo.
            var (l0, l1, l2) = (At(0.05f, -0.02f), At(0.36f, -0.24f), At(0.62f, -0.16f));
            v.Stroke(l0.X, l0.Y, l1.X, l1.Y, l2.X, l2.Y, Vg.WithAlpha(Vg.Darken(body, 0.4f), 0.4f), 0.5f, 0.2f);
            Gleam(v, At, 0.3f, 0.66f, -0.66f, b.High * 0.13f);
        }

        Model(v, 26, [-1, 1], At, (_, _) => 0, Edge(body));

        // Cara.
        var eyeU = shape is FishShape.Round or FishShape.Tall or FishShape.Angler ? 0.76f : 0.82f;
        var eye = At(eyeU, -0.24f);
        var r = shape is FishShape.Slim or FishShape.Sword ? 2.1f : shape == FishShape.Angler ? 3f : 2.8f;
        if (!dark)
        {
            // Opérculo: la tapa de la agalla, con su sombra detrás.
            var g = eyeU - (shape == FishShape.Angler ? 0.2f : 0.16f);
            var (g0, g1, g2) = (At(g + 0.05f, -0.6f), At(g - 0.09f, 0.05f), At(g + 0.07f, 0.72f));
            v.Stroke(g0.X - 0.6f, g0.Y, g1.X - 0.9f, g1.Y, g2.X - 0.6f, g2.Y, Vg.WithAlpha(Vg.Mix(Vg.Darken(body, 0.5f), Deep, 0.3f), 0.3f), 2, 0.2f);
            v.Stroke(g0.X, g0.Y, g1.X, g1.Y, g2.X, g2.Y, Vg.WithAlpha(Edge(body), 0.8f), 0.8f, 0.2f);
            v.Stroke(g0.X + 0.8f, g0.Y + 0.4f, g1.X + 0.9f, g1.Y, g2.X + 0.7f, g2.Y - 0.6f, Vg.Col(255, 255, 255, 120), 0.6f, 0.1f);
        }

        Eye(v, eye.X, eye.Y, r, Iris(f));
        Cheek(v, eye.X - 0.8f, eye.Y + r + 1.3f, 1.8f);
        var nose = At(1, 0);
        switch (shape)
        {
            case FishShape.Angler:
                Jaws(v, nose, belly);
                break;
            case FishShape.Sword:
            {
                Skin2(v, fin, [new(nose.X - 3, nose.Y - 2.1f), new(nose.X + 1.4f, nose.Y - 1.7f), new(nose.X + 11, nose.Y - 1.5f), new(nose.X + 1.4f, nose.Y - 0.1f), new(nose.X - 3, nose.Y + 1.3f)]);
                if (!dark)
                    v.Line(nose.X - 1, nose.Y - 1.3f, nose.X + 7.6f, nose.Y - 1.45f, Vg.Col(255, 255, 255, 170), 0.5f);
                Smile(v, nose.X - 3.4f, nose.Y + 1.8f, 1.7f);
                break;
            }

            case FishShape.Cat:
                Smile(v, nose.X - 2.8f, nose.Y + 1, 2.1f);
                var w = MathF.Sin(t * 3) * 1.2f;
                Whisker(v, body, nose.X - 1.4f, nose.Y + 0.4f, nose.X + 4, nose.Y - 2, nose.X + 8, nose.Y + 0.8f - w);
                Whisker(v, body, nose.X - 1.4f, nose.Y + 1, nose.X + 4, nose.Y + 1, nose.X + 5.6f, nose.Y + 6.6f + w);
                Whisker(v, body, nose.X - 3, nose.Y + 2.6f, nose.X - 1, nose.Y + 5, nose.X + 0.6f, nose.Y + 8.4f + w);
                break;
            default:
                Smile(v, nose.X - 2.6f, nose.Y + 0.9f, 1.9f);
                if (!dark)
                    v.Circle(nose.X - 1.7f, nose.Y - 1.3f, 0.32f, Vg.WithAlpha(Edge(body), 0.8f));
                break;
        }

        // Aleta del costado, que rema.
        var side = At(0.55f, 0.3f);
        if (!dark)
            v.Soft(side.X - 2, side.Y + 1.3f, 3.6f, 1.9f, Deep, 0.26f);
        Fan(v, side.X, side.Y, 2.7f - (MathF.Sin(t * 4 * MathF.Max(0.6f, swim)) * 0.3f), 0.5f, shape == FishShape.Koi ? 8 : 6.2f, fin, 5, 0.9f, 0, 0, 0, 0.8f);

        Extra(v, f, At(eyeU - 0.06f, -1), At(0.5f, -1), nose, t);
        if (!dark && f.Rarity == FishRarity.Legend)
            Sparkle(v, t);
    }

    private static void Sparkle(Vg v, float t)
    {
        for (var i = 0; i < 4; i++)
        {
            var k = GardenPainter.Twinkle(t, i * 1.9f);
            if (k > 0.05f)
                GardenPainter.Glint(v, -13 + (i * 8.6f), (i % 2 == 0 ? -8 : 7) + (i * 0.8f), 3.2f * k, Vg.WithAlpha(Snow, k));
        }
    }

    /// <summary>Pieza lisa de contorno suave.</summary>
    private static void Skin2(Vg v, uint col, Vector2[] pts, float thick = 0.9f)
    {
        var mid = Vector2.Zero;
        foreach (var p in pts)
            mid += p;
        var on = Craft.Soft(pts);
        if (dark)
            v.Fan(mid / pts.Length, on, Shade, L, thick);
        else
            MogPainter.Solid(v, mid / pts.Length, on, col, Vg.Darken(col, 0.2f), Edge(col), thick, 0.89f, -0.2f, -0.3f);
    }

    private static void Whisker(Vg v, uint body, float x0, float y0, float cx, float cy, float x1, float y1)
    {
        v.Stroke(x0, y0, cx, cy, x1, y1, Edge(body), 1.5f, 0.3f);
        if (!dark)
            v.Stroke(x0, y0, cx, cy, x1, y1, Vg.Lighten(body, 0.3f), 0.7f, 0.1f);
    }

    /// <summary>Bocaza con sus dientes.</summary>
    private static void Jaws(Vg v, Vector2 nose, uint belly)
    {
        if (dark)
            return;
        var (x, y) = (nose.X, nose.Y);
        v.Fan(new Vector2(x - 4.6f, y + 2.8f), Craft.Soft(new(x - 10, y + 2.4f), new(x - 5, y + 1.6f), new(x - 0.7f, y + 0.4f), new(x - 1.6f, y + 3.4f), new(x - 5, y + 5.2f), new(x - 8.4f, y + 4.4f)), Vg.Col(108, 34, 58), MogPainter.Line, 0.8f);
        v.Soft(x - 4.4f, y + 4.2f, 2.8f, 1.2f, Vg.Col(240, 120, 130), 0.9f, 0.3f);
        foreach (var (dx, dy, h) in new[] { (-8.2f, 1.9f, 1.9f), (-5.8f, 1.7f, 2.7f), (-3.4f, 1.3f, 2.1f), (-1.6f, 0.9f, 1.6f) })
            v.Tri(x + dx - 0.8f, y + dy, x + dx + 0.8f, y + dy - 0.2f, x + dx + 0.1f, y + dy + h, Snow, MogPainter.Line, 0.4f);
        foreach (var (dx, dy, h) in new[] { (-6.9f, 5f, 1.9f), (-3f, 4.6f, 2.1f) })
            v.Tri(x + dx - 0.7f, y + dy, x + dx + 0.7f, y + dy, x + dx, y + dy - h, Vg.Col(255, 252, 236), MogPainter.Line, 0.4f);
        v.Stroke(x - 9.6f, y + 4.4f, x - 5, y + 7.4f, x - 1, y + 3.6f, Vg.WithAlpha(Vg.Lighten(belly, 0.5f), 0.8f), 0.8f, 0.2f);
    }

    /// <summary>Aletas del lomo y de la tripa.</summary>
    private static void Fins(Vg v, FishShape shape, Func<float, float, Vector2> at, uint fin, float t, float swim)
    {
        void Ridge(float u0, float u1, float side, int m, Func<float, float> rise, float lean, float wave = 0.4f)
        {
            Span<Vector2> root = stackalloc Vector2[m];
            Span<Vector2> tip = stackalloc Vector2[m];
            for (var i = 0; i < m; i++)
            {
                var k = i / (m - 1f);
                root[i] = at(u0 + ((u1 - u0) * k), side * 0.86f);
                tip[i] = at(u0 + ((u1 - u0) * k), side) + new Vector2((-lean * rise(k) * 0.6f) + (MathF.Sin((t * 5) + (k * 4)) * wave * swim), side * rise(k));
            }

            Fin(v, root, tip, fin);
        }

        switch (shape)
        {
            case FishShape.Tall:
                Ridge(0.16f, 0.74f, -1, 9, k => 2.4f + (8.4f * MathF.Exp(-MathF.Pow((k - 0.34f) / 0.3f, 2))), 0.8f);
                Ridge(0.16f, 0.66f, 1, 8, k => 2.2f + (8 * MathF.Exp(-MathF.Pow((k - 0.32f) / 0.32f, 2))), 0.9f);
                break;
            case FishShape.Sword:
                Ridge(0.3f, 0.76f, -1, 9, k => 2 + (7.6f * MathF.Pow(k, 1.4f) * (1 - MathF.Pow(k, 9) * 0.4f)), 0.7f);
                Ridge(0.14f, 0.34f, 1, 5, k => 1.4f + (3.4f * k), 0.9f);
                break;
            case FishShape.Koi:
                Ridge(0.22f, 0.7f, -1, 9, k => 2.6f + (4.6f * MathF.Sin(MathF.Min(1, k * 1.25f) * MathF.PI * 0.62f)), 0.9f, 0.7f);
                Ridge(0.2f, 0.4f, 1, 5, k => 2.4f + (3.4f * k), 1, 0.6f);
                break;
            case FishShape.Slim:
                Ridge(0.36f, 0.62f, -1, 6, k => 1 + (3.8f * k), 0.9f);
                Ridge(0.2f, 0.36f, 1, 5, k => 0.8f + (2.6f * k), 0.8f);
                break;
            case FishShape.Cat:
                Ridge(0.56f, 0.74f, -1, 5, k => 1.6f + (4.6f * k), 0.9f);
                Ridge(0.12f, 0.46f, 1, 7, k => 1.8f + (1.6f * MathF.Sin(k * MathF.PI)), 0.8f);
                break;
            case FishShape.Angler:
                Ridge(0.18f, 0.56f, -1, 7, k => 1.6f + (4 * MathF.Sin((0.2f + (k * 0.8f)) * MathF.PI)), 0.8f);
                Ridge(0.2f, 0.44f, 1, 5, k => 1.4f + (2.6f * k), 0.8f);
                break;
            default:
                Ridge(0.24f, 0.72f, -1, 9, k => 1.8f + (3.6f * MathF.Sin((0.12f + (k * 0.76f)) * MathF.PI)) + (k > 0.5f ? 0.8f : 0), 0.8f);
                Ridge(0.18f, 0.38f, 1, 5, k => 1.2f + (3 * k), 0.8f);
                break;
        }

        // Ventrales, un par más adelante.
        if (shape is not (FishShape.Tall or FishShape.Angler))
        {
            var p = at(0.6f, 0.82f);
            Fan(v, p.X, p.Y, 2.1f + (MathF.Sin((t * 4) + 1) * 0.12f), 0.4f, shape == FishShape.Koi ? 7 : 4.8f, Vg.Darken(fin, 0.08f), 4, 0.9f, 0, 0, 0, 0.8f);
        }
    }

    private static void Tail(Vg v, FishShape shape, Vector2 root, float turn, uint fin, float t, float swim)
    {
        var e = v.At(new Vector2(root.X + 1.2f, root.Y), turn * 0.16f);
        switch (shape)
        {
            case FishShape.Koi:
            {
                // Cola larga de velo: dos lóbulos que ondulan.
                const int m = 13;
                Span<Vector2> from = stackalloc Vector2[m];
                Span<Vector2> to = stackalloc Vector2[m];
                for (var i = 0; i < m; i++)
                {
                    var k = (i / (m - 1f) * 2) - 1;
                    var a = MathF.Sin((t * 3.4f) + (k * 2.4f)) * 1.6f * swim;
                    from[i] = new Vector2(0, k * 1.5f);
                    var len = 6.4f + (7.6f * MathF.Pow(MathF.Abs(k), 0.8f)) - (3 * MathF.Pow(MathF.Abs(k), 6));
                    var (s, c) = MathF.SinCos(k * 1.02f);
                    to[i] = new Vector2(-c * len, (s * len) + a);
                }

                Fin(e, from, to, fin, 0.08f);
                break;
            }

            case FishShape.Round or FishShape.Angler or FishShape.Tall:
                Fan(e, 0, 0, MathF.PI, 0.66f, 9.4f, fin, 8, 1.9f);
                break;
            case FishShape.Cat:
                Fan(e, 0, 0, MathF.PI, 0.78f, 8.6f, fin, 8, 1.7f);
                break;
            case FishShape.Slim or FishShape.Sword:
                Fan(e, 0, 0, MathF.PI, 0.86f, 10.6f, fin, 9, 1.2f, 0.62f);
                break;
            default:
                Fan(e, 0, 0, MathF.PI, 0.8f, 10.2f, fin, 9, 1.6f, 0.44f);
                break;
        }
    }

    /// <summary>Escamas por todo el costado: menudas en cualquiera (solo de cerca) y grandes en los que las lucen.</summary>
    private static void Scaled(Vg v, Func<float, float, Vector2> at, Func<float, float> half, float len, uint bold, uint body)
    {
        if (bold == 0 && !Near(v))
            return;
        var step = bold != 0 ? 0.074f : 0.05f;
        var rows = bold != 0 ? 5 : 7;
        for (var j = 0; j < rows; j++)
        {
            var s = -0.74f + (j * (bold != 0 ? 0.3f : 0.2f));
            for (var i = 0; ; i++)
            {
                var u = 0.08f + (i * step) + (j % 2 == 0 ? 0 : step / 2);
                if (u > 0.6f)
                    break;
                var p = at(u, s);
                var r = MathF.Min(half(u) * (bold != 0 ? 0.19f : 0.125f), step * len * 1.3f);
                if (bold != 0)
                    Scallop(v, p.X, p.Y, r, Vg.WithAlpha(Lit(bold, s), 0.85f));
                else
                    v.Stroke(p.X, p.Y - r, p.X - (r * 1.7f), p.Y, p.X, p.Y + r, Vg.WithAlpha(s < -0.1f ? Vg.Lighten(body, 0.55f) : Vg.Darken(body, 0.3f), 0.34f), r * 0.34f, 0.2f);
            }
        }
    }

    private static void Marks(Vg v, FishDef f, Func<float, float, Vector2> at, Func<float, float> half, float t)
    {
        var ink = C(f.Fin);
        switch (f.Pattern)
        {
            case FishPattern.Stripes:
                for (var i = 0; i < 4; i++)
                    Belt(v, at, 0.13f + (i * 0.145f), 0.075f, ink, 0.86f);
                break;
            case FishPattern.Band:
                Belt(v, at, 0.41f, 0.25f, Vg.Lighten(ink, 0.55f), 0.98f);
                Belt(v, at, 0.41f, 0.19f, ink, 0.94f);
                break;
            case FishPattern.Zigzag:
            {
                Span<Vector2> z = stackalloc Vector2[9];
                for (var i = 0; i < 9; i++)
                    z[i] = at(0.05f + (i * 0.072f), i % 2 == 0 ? 0.18f : -0.56f);
                v.Outline(z, Vg.WithAlpha(Vg.Lighten(ink, 0.6f), 0.7f), 2.8f, false);
                v.Outline(z, ink, 1.6f, false);
                break;
            }

            case FishPattern.Rings:
                foreach (var (u, s, k) in new[] { (0.29f, -0.14f, 0.5f), (0.52f, -0.24f, 0.4f), (0.13f, -0.05f, 0.5f), (0.43f, 0.36f, 0.2f) })
                {
                    var p = at(u, s);
                    Ocellus(v, p.X, p.Y, half(u) * k, ink);
                }

                break;
            case FishPattern.Stars:
            case FishPattern.Spots:
                ReadOnlySpan<Vector3> spots = [new(0.2f, -0.2f, 1), new(0.34f, -0.6f, 0.9f), new(0.36f, 0.12f, 1.1f), new(0.5f, -0.3f, 1.25f), new(0.6f, -0.72f, 0.7f), new(0.12f, 0.2f, 0.7f), new(0.27f, 0.42f, 0.55f), new(0.46f, 0.3f, 0.6f), new(0.22f, -0.68f, 0.55f), new(0.43f, -0.8f, 0.5f)];
                for (var i = 0; i < spots.Length; i++)
                {
                    var p = at(spots[i].X, spots[i].Y);
                    if (f.Pattern == FishPattern.Stars)
                        Twinkle(v, p.X, p.Y, 1.8f * spots[i].Z, i, t);
                    else
                        Dot(v, p.X, p.Y, MathF.Max(0.6f, half(spots[i].X) * 0.17f * spots[i].Z), ink);
                }

                break;
        }
    }
}
