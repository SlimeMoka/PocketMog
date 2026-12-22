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
public static class FishPainter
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

    // ---------------- Piezas ----------------

    private static void Eye(Vg v, float x, float y, float r)
    {
        if (dark)
        {
            v.Circle(x, y, r * 0.5f, Vg.Col(110, 120, 150));
            return;
        }

        v.Circle(x, y, r, Vg.Col(255, 255, 255), L, 0.7f);
        v.Circle(x + (r * 0.22f), y, r * 0.62f, Vg.Col(44, 34, 46));
        v.Circle(x + (r * 0.42f), y - (r * 0.3f), r * 0.24f, Vg.Col(255, 255, 255));
    }

    private static void Cheek(Vg v, float x, float y, float r)
    {
        if (!dark)
            v.Ellipse(x, y, r, r * 0.65f, Vg.Col(245, 130, 150, 120));
    }

    private static void Smile(Vg v, float x, float y, float r)
    {
        if (!dark)
            v.Arc(x, y, r, r * 0.8f, 0.2f, MathF.PI - 0.5f, L, 0.9f);
    }

    /// <summary>El dibujo de la piel dentro de una elipse (para los que no tienen cuerpo de pez).</summary>
    private static void Skin(Vg v, FishDef f, float cx, float cy, float rx, float ry, float t)
    {
        if (dark || f.Pattern == FishPattern.None)
            return;
        var ink = Vg.WithAlpha(C(f.Fin), 0.85f);
        switch (f.Pattern)
        {
            case FishPattern.Stripes:
            case FishPattern.Band:
            case FishPattern.Zigzag:
            {
                var n = f.Pattern == FishPattern.Band ? 1 : 3;
                for (var i = 0; i < n; i++)
                {
                    var u = n == 1 ? 0 : -0.55f + (i * 0.55f);
                    var h = MathF.Sqrt(1 - (u * u)) * ry * 0.86f;
                    var x = cx + (u * rx);
                    if (f.Pattern == FishPattern.Zigzag)
                    {
                        v.Line(x, cy - h, x + 2, cy - (h * 0.3f), ink, 1.6f);
                        v.Line(x + 2, cy - (h * 0.3f), x - 1, cy + (h * 0.3f), ink, 1.6f);
                        v.Line(x - 1, cy + (h * 0.3f), x + 1, cy + h, ink, 1.6f);
                    }
                    else
                    {
                        v.Line(x, cy - h, x, cy + h, ink, n == 1 ? 4.4f : 2);
                    }
                }

                break;
            }

            case FishPattern.Rings:
                v.Ellipse(cx, cy, rx * 0.66f, ry * 0.66f, 0, ink, 1.3f);
                v.Ellipse(cx, cy, rx * 0.34f, ry * 0.34f, 0, ink, 1.3f);
                break;
            case FishPattern.Half:
                for (var i = 0; i < 5; i++)
                    v.Line(cx - (rx * 0.8f * MathF.Cos(i * 0.28f)), cy + (ry * 0.14f) + (i * ry * 0.17f), cx + (rx * 0.8f * MathF.Cos(i * 0.28f)), cy + (ry * 0.14f) + (i * ry * 0.17f), ink, ry * 0.2f);
                break;
            default:
                ReadOnlySpan<Vector2> at = [new(-0.5f, -0.3f), new(0.05f, -0.55f), new(0.5f, -0.2f), new(-0.15f, 0.12f), new(0.32f, 0.42f), new(-0.5f, 0.42f)];
                for (var i = 0; i < at.Length; i++)
                {
                    var (x, y) = (cx + (at[i].X * rx), cy + (at[i].Y * ry));
                    if (f.Pattern == FishPattern.Stars)
                        Twinkle(v, x, y, 1.7f, i, t);
                    else if (f.Pattern == FishPattern.Scales)
                        v.Arc(x, y, 1.9f, 1.9f, -1.2f, 1.2f, ink, 0.8f);
                    else
                        v.Circle(x, y, 1 + (i % 3 * 0.45f), ink);
                }

                break;
        }
    }

    private static void Twinkle(Vg v, float x, float y, float r, int i, float t)
    {
        var k = 0.55f + (0.45f * MathF.Sin((t * 2.6f) + (i * 1.7f)));
        v.Star(x, y, r * (0.75f + (0.4f * k)), Vg.Col(255, 246, 190, (int)(130 + (125 * k))), i);
    }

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
                v.Curve(head.X, head.Y + 1, head.X + 1, head.Y - 4, head.X + 3 + sway, head.Y - 7, L, 1.1f);
                v.Circle(head.X + 3.4f + sway, head.Y - 8.4f, 3.1f, K(Vg.Col(232, 72, 88)), L, 0.8f);
                v.Circle(head.X + 2.5f + sway, head.Y - 9.4f, 0.8f, K(Vg.Col(255, 190, 195)));
                break;
            }

            case FishExtra.Leaf:
            {
                var e = v;
                e.Origin = v.P(head.X - 1, head.Y - 1.4f);
                e.Rotation = -0.5f + (MathF.Sin(t * 2) * 0.14f);
                var leaf = autumn ? Vg.Col(220, 120, 50) : Vg.Col(112, 185, 80);
                e.Ellipse(4, 0, 5, 2.4f, K(leaf), L, 0.8f);
                e.Line(0, 0, 8, 0, K(Vg.Darken(leaf, 0.3f)), 0.7f);
                break;
            }

            case FishExtra.Flower:
                for (var i = 0; i < 5; i++)
                {
                    var a = (i * MathF.Tau / 5) + (t * 0.3f);
                    v.Circle(back.X + (MathF.Cos(a) * 2.6f), back.Y - 1 + (MathF.Sin(a) * 2.6f), 2, K(Vg.Col(255, 190, 215)), L, 0.5f);
                }

                v.Circle(back.X, back.Y - 1, 1.7f, K(Vg.Col(255, 215, 90)));
                break;
            case FishExtra.Crown:
                v.Fan(new Vector2(head.X, head.Y - 1.6f), new Vector2[] { new(head.X - 5, head.Y + 0.6f), new(head.X - 5.6f, head.Y - 6), new(head.X - 2.4f, head.Y - 3), new(head.X, head.Y - 7.6f), new(head.X + 2.4f, head.Y - 3), new(head.X + 5.6f, head.Y - 6), new(head.X + 5, head.Y + 0.6f) }, K(Vg.Col(255, 208, 70)), L, 0.9f);
                v.Circle(head.X, head.Y - 2, 1.2f, K(Vg.Col(225, 65, 90)));
                v.Circle(head.X, head.Y - 7.8f, 0.9f, K(Vg.Col(255, 245, 200)));
                break;
            case FishExtra.Horn:
                v.Tri(head.X - 0.8f, head.Y + 0.6f, head.X + 4, head.Y + 1.8f, head.X + 7.4f, head.Y - 7.6f, K(Vg.Col(255, 240, 200)), L, 0.9f);
                v.Line(head.X + 1.8f, head.Y - 1.6f, head.X + 4.8f, head.Y - 0.8f, K(Vg.Col(225, 185, 110)), 0.8f);
                v.Line(head.X + 3.6f, head.Y - 4, head.X + 5.8f, head.Y - 3.4f, K(Vg.Col(225, 185, 110)), 0.8f);
                break;
            case FishExtra.Crystal:
                for (var i = -1; i <= 1; i++)
                {
                    var x = back.X + (i * 3.4f);
                    var h = i == 0 ? 7 : 4.6f;
                    v.Poly(new Vector2[] { new(x - 1.6f, back.Y + 1), new(x - 1.4f, back.Y - (h * 0.6f)), new(x + (i * 0.8f), back.Y - h), new(x + 1.6f, back.Y - (h * 0.6f)), new(x + 1.6f, back.Y + 1) }, K(Vg.Col(200, 170, 255)), L, 0.7f);
                    if (!dark)
                        v.Line(x - 0.6f, back.Y, x - 0.4f, back.Y - (h * 0.6f), Vg.Col(255, 255, 255, 190), 0.6f);
                }

                break;
            case FishExtra.Flame:
                for (var i = 0; i < 3; i++)
                {
                    var x = back.X - 4 + (i * 4);
                    var h = (i == 1 ? 7.4f : 5) + (MathF.Sin((t * 9) + (i * 2)) * 1.1f);
                    v.Tri(x - 2.6f, back.Y + 1.2f, x + 2.6f, back.Y + 1.2f, x - 1, back.Y - h, K(Vg.Col(255, 130, 50)));
                    v.Tri(x - 1.4f, back.Y + 1.2f, x + 1.4f, back.Y + 1.2f, x - 0.5f, back.Y - (h * 0.55f), K(Vg.Col(255, 220, 100)));
                }

                break;
            case FishExtra.Frost:
                if (dark)
                    break;
                for (var i = 0; i < 3; i++)
                {
                    var x = back.X - 5 + (i * 5);
                    var y = back.Y - 1.6f - (i == 1 ? 1.6f : 0);
                    for (var a = 0; a < 3; a++)
                    {
                        var (s, c) = MathF.SinCos((a * MathF.PI / 3) + (t * 0.4f));
                        v.Line(x - (c * 2.6f), y - (s * 2.6f), x + (c * 2.6f), y + (s * 2.6f), Vg.Col(255, 255, 255), 0.9f);
                    }
                }

                break;
            case FishExtra.Lamp:
            {
                var sway = MathF.Sin(t * 1.8f) * 1.2f;
                var tip = new Vector2(nose.X + 2, head.Y - 4 + sway);
                v.Curve(head.X - 2, head.Y + 1, head.X + 2, head.Y - 9, tip.X, tip.Y, L, 1.1f);
                if (!dark)
                    v.Circle(tip.X, tip.Y, 5 + MathF.Sin(t * 3), Vg.Col(255, 240, 150, 70));
                v.Circle(tip.X, tip.Y, 2.4f, K(Vg.Col(255, 240, 150)), L, 0.7f);
                break;
            }

            case FishExtra.Moon:
                v.Circle(head.X - 1, head.Y - 5, 3.4f, K(Vg.Col(255, 235, 150)), L, 0.7f);
                if (!dark)
                {
                    v.Circle(head.X, head.Y - 6, 0.8f, Vg.Col(235, 205, 110));
                    v.Circle(head.X - 2.2f, head.Y - 4.4f, 0.6f, Vg.Col(235, 205, 110));
                }

                break;
            case FishExtra.Rune:
                if (dark)
                    break;
                var glow = Vg.Col(150, 245, 230, (int)(150 + (100 * MathF.Sin(t * 2))));
                for (var i = 0; i < 3; i++)
                {
                    var x = back.X - 5 + (i * 5);
                    var y = back.Y + 5;
                    v.Line(x, y - 2.4f, x, y + 2.4f, glow, 0.9f);
                    v.Line(x, y - 2.4f, x + (i == 1 ? -1.8f : 1.8f), y - 0.4f, glow, 0.9f);
                    v.Line(x, y + 0.6f, x + 1.6f, y + 2, glow, 0.9f);
                }

                break;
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

        // u: 0 en la cola, 1 en el morro. La cola se mueve más que la cabeza.
        float Sway(float u) => MathF.Sin((t * 6) - (u * 2.4f)) * b.Wave * swim * MathF.Pow(1 - u, 1.4f);
        float Half(float u)
        {
            var k = u < b.Peak ? u / b.Peak : (1 - u) / (1 - b.Peak);
            var end = u < b.Peak ? 0.2f : 0;
            return b.High * (end + ((1 - end) * MathF.Pow(MathF.Sin(Math.Clamp(k, 0, 1) * MathF.PI / 2), b.Sharp)));
        }

        Vector2 At(float u, float side) => new((u * 2 * b.Len) - b.Len, (side * Half(u)) + Sway(u));

        var root = At(0, 0);
        Tail(v, f.Shape, root, Sway(0) - Sway(0.25f), fin, t, swim);

        // Aletas de arriba y de abajo.
        var (d0, d1, d2) = (At(0.3f, -0.8f), At(0.72f, -0.86f), At(0.36f, -1));
        var rise = f.Shape is FishShape.Tall ? 8f : f.Shape is FishShape.Sword ? 8.5f : f.Shape is FishShape.Koi ? 5.5f : 4.6f;
        v.Poly(new Vector2[] { d0, new(d2.X - 1.5f, d2.Y - rise), new((d2.X + d1.X) / 2, d2.Y - (rise * 0.75f)), d1 }, fin, L, 0.9f);
        if (f.Shape == FishShape.Tall)
        {
            var (a0, a1, a2) = (At(0.28f, 0.8f), At(0.68f, 0.86f), At(0.34f, 1));
            v.Poly(new Vector2[] { a0, a1, new((a2.X + a1.X) / 2, a2.Y + 5), new(a2.X - 2, a2.Y + 8) }, fin, L, 0.9f);
        }
        else
        {
            var (a0, a1) = (At(0.32f, 0.85f), At(0.5f, 0.9f));
            v.Tri(a0.X, a0.Y - 0.6f, a1.X, a1.Y - 0.6f, a0.X - 1, a0.Y + 4, fin, L, 0.8f);
        }

        // Cuerpo y tripa.
        const int n = 16;
        Span<Vector2> pts = stackalloc Vector2[(n * 2) + 1];
        for (var i = 0; i <= n; i++)
            pts[i] = At(i / (float)n, -1);
        for (var i = 1; i <= n; i++)
            pts[n + i] = At(1 - (i / (float)n), 1);
        v.Poly(pts, body);
        Span<Vector2> low = stackalloc Vector2[(n * 2) + 1];
        for (var i = 0; i <= n; i++)
            low[i] = At(0.06f + (i / (float)n * 0.94f), 0.3f);
        for (var i = 1; i <= n; i++)
            low[n + i] = At(0.06f + ((1 - (i / (float)n)) * 0.94f), 1);
        v.Poly(low, belly);
        Marks(v, f, b, At, Half, t);
        v.Outline(pts, L, 1.2f);

        // Cara.
        var eyeU = f.Shape is FishShape.Round or FishShape.Tall or FishShape.Angler ? 0.76f : 0.82f;
        var eye = At(eyeU, -0.24f);
        var r = f.Shape is FishShape.Slim or FishShape.Sword ? 1.9f : f.Shape == FishShape.Angler ? 2.8f : 2.5f;
        var gill = At(eyeU - 0.13f, 0);
        if (!dark && f.Shape != FishShape.Angler)
            v.Arc(gill.X - 1.4f, gill.Y, 1.6f, Half(eyeU - 0.13f) * 0.55f, -1.2f, 1.2f, Vg.WithAlpha(L, 0.55f), 0.8f);
        Eye(v, eye.X, eye.Y, r);
        Cheek(v, eye.X - 0.6f, eye.Y + r + 1.5f, 1.7f);
        var nose = At(1, 0);
        switch (f.Shape)
        {
            case FishShape.Angler:
                // Bocaza con dos dientes.
                v.Arc(nose.X - 5, nose.Y + 1, 5.2f, 3.6f, 0.1f, MathF.PI - 0.5f, L, 1.2f);
                v.Tri(nose.X - 6.6f, nose.Y + 4.3f, nose.X - 4.6f, nose.Y + 4.6f, nose.X - 5.8f, nose.Y + 1.8f, K(Vg.Col(255, 255, 250)), L, 0.5f);
                v.Tri(nose.X - 3.6f, nose.Y + 4.4f, nose.X - 1.6f, nose.Y + 3.4f, nose.X - 2.9f, nose.Y + 1.4f, K(Vg.Col(255, 255, 250)), L, 0.5f);
                break;
            case FishShape.Sword:
                v.Tri(nose.X - 2.4f, nose.Y - 1.8f, nose.X - 2.4f, nose.Y + 1.2f, nose.X + 10.5f, nose.Y - 1.4f, C(f.Fin), L, 0.9f);
                Smile(v, nose.X - 3.4f, nose.Y + 1.8f, 1.6f);
                break;
            case FishShape.Cat:
                Smile(v, nose.X - 2.6f, nose.Y + 1, 2);
                var w = MathF.Sin(t * 3) * 1.2f;
                v.Curve(nose.X - 1.4f, nose.Y + 0.6f, nose.X + 4, nose.Y + 1, nose.X + 5, nose.Y + 6 + w, L, 0.9f);
                v.Curve(nose.X - 1.4f, nose.Y, nose.X + 4, nose.Y - 2, nose.X + 7, nose.Y + 0.6f - w, L, 0.9f);
                v.Curve(nose.X - 3, nose.Y + 2.4f, nose.X - 1, nose.Y + 5, nose.X + 0.6f, nose.Y + 8 + w, L, 0.9f);
                break;
            default:
                Smile(v, nose.X - 2.4f, nose.Y + 1, 1.8f);
                break;
        }

        // Aletita del costado, que rema.
        var side = At(0.56f, 0.28f);
        var e = v;
        e.Origin = v.P(side);
        e.Rotation = 0.5f + (MathF.Sin(t * 4 * MathF.Max(0.6f, swim)) * 0.35f);
        e.Ellipse(-2.6f, 0, f.Shape == FishShape.Koi ? 4.6f : 3.3f, 1.8f, fin, L, 0.8f);

        Extra(v, f, At(eyeU - 0.06f, -1), At(0.5f, -1), nose, t);
    }

    private static void Tail(Vg v, FishShape shape, Vector2 root, float turn, uint fin, float t, float swim)
    {
        var e = v;
        e.Origin = v.P(root);
        e.Rotation = turn * 0.16f;
        switch (shape)
        {
            case FishShape.Koi:
            {
                // Cola larga de velo, en tres puntas que ondulan.
                var a = MathF.Sin(t * 3.4f) * 1.6f * swim;
                e.Fan(new Vector2(-3, 0), new Vector2[] { new(1, -1.4f), new(-5, -6), new(-10, -8 + a), new(-7.4f, -2.4f), new(-10.6f, 0.6f - a), new(-7.4f, 2.8f), new(-9.4f, 8.4f + a), new(-4.4f, 6), new(1, 1.4f) }, fin, L, 0.9f);
                break;
            }

            case FishShape.Round or FishShape.Angler or FishShape.Tall:
                e.Fan(new Vector2(-2, 0), new Vector2[] { new(1.4f, -1.8f), new(-5, -5.4f), new(-7.4f, 0), new(-5, 5.4f), new(1.4f, 1.8f) }, fin, L, 0.9f);
                break;
            case FishShape.Cat:
                e.Ellipse(-3, 0, 4.6f, 4, fin, L, 0.9f);
                break;
            default:
                e.Fan(new Vector2(-1.6f, 0), new Vector2[] { new(1.4f, -1.2f), new(-6.6f, -6.6f), new(-4.2f, 0), new(-6.6f, 6.6f), new(1.4f, 1.2f) }, fin, L, 0.9f);
                break;
        }
    }

    private static void Marks(Vg v, FishDef f, Body b, Func<float, float, Vector2> at, Func<float, float> half, float t)
    {
        if (dark)
            return;
        var ink = C(f.Fin);
        var soft = Vg.WithAlpha(ink, 0.8f);
        void Stripe(float u, float w, uint col)
        {
            ReadOnlySpan<Vector2> q = [at(u, -1), at(u + w, -1), at(u + w, 1), at(u, 1)];
            v.Poly(q, col);
        }

        switch (f.Pattern)
        {
            case FishPattern.Stripes:
                for (var i = 0; i < 3; i++)
                    Stripe(0.2f + (i * 0.19f), 0.08f, soft);
                break;
            case FishPattern.Band:
                Stripe(0.32f, 0.2f, soft);
                break;
            case FishPattern.Half:
                for (var i = 0; i < 5; i++)
                    Stripe(0.02f + (i * 0.085f), 0.09f, ink);
                break;
            case FishPattern.Zigzag:
            {
                var last = at(0.06f, 0);
                for (var i = 1; i < 8; i++)
                {
                    var p = at(0.06f + (i * 0.085f), i % 2 == 0 ? 0.25f : -0.55f);
                    v.Line(last.X, last.Y, p.X, p.Y, ink, 1.6f);
                    last = p;
                }

                break;
            }

            case FishPattern.Rings:
                for (var i = 0; i < 2; i++)
                {
                    var p = at(0.3f + (i * 0.24f), -0.12f);
                    var r = half(0.3f + (i * 0.24f)) * 0.5f;
                    v.Ellipse(p.X, p.Y, r * 0.85f, r, 0, ink, 1.3f);
                    v.Circle(p.X, p.Y, r * 0.34f, ink);
                }

                break;
            case FishPattern.Scales:
                for (var i = 0; i < 5; i++)
                {
                    for (var j = -1; j <= 1; j++)
                    {
                        var u = 0.14f + (i * 0.11f) + (j == 0 ? 0.05f : 0);
                        var p = at(u, j * 0.5f);
                        var r = half(u) * 0.28f;
                        v.Arc(p.X, p.Y, r, r, -1.3f, 1.3f, soft, 0.9f);
                    }
                }

                break;
            case FishPattern.Stars:
            case FishPattern.Spots:
                ReadOnlySpan<Vector2> spots = [new(0.2f, -0.2f), new(0.34f, -0.58f), new(0.36f, 0.2f), new(0.5f, -0.24f), new(0.6f, -0.66f), new(0.12f, 0.24f)];
                for (var i = 0; i < spots.Length; i++)
                {
                    var p = at(spots[i].X, spots[i].Y);
                    var r = half(spots[i].X) * (0.15f + (i % 3 * 0.05f));
                    if (f.Pattern == FishPattern.Stars)
                        Twinkle(v, p.X, p.Y, 1.9f, i, t);
                    else
                        v.Circle(p.X, p.Y, Math.Max(0.8f, r), ink);
                }

                break;
        }
    }

    // ---------------- Los demás ----------------

    private static void Puffer(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var puff = 1 + (MathF.Sin(t * 1.8f) * 0.05f);
        var r = 11.5f * puff;
        for (var i = 0; i < 14; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 14);
            v.Tri((c * r * 0.95f) - (s * 1.6f), (s * r * 0.95f) + (c * 1.6f), (c * r * 0.95f) + (s * 1.6f), (s * r * 0.95f) - (c * 1.6f), c * (r + 3.6f), s * (r + 3.6f), fin, L, 0.8f);
        }

        var tail = v;
        tail.Origin = v.P(-r, 0);
        tail.Rotation = MathF.Sin(t * 5) * 0.25f;
        tail.Fan(new Vector2(-2, 0), new Vector2[] { new(1, -2), new(-6, -4.6f), new(-5, 0), new(-6, 4.6f), new(1, 2) }, fin, L, 0.9f);
        v.Circle(0, 0, r, body);
        v.Ellipse(0.6f, r * 0.42f, r * 0.8f, r * 0.52f, belly);
        Skin(v, f, -2, -r * 0.3f, r * 0.72f, r * 0.5f, t);
        v.Circle(0, 0, r, 0, L, 1.2f);
        Eye(v, 5.4f, -2.6f, 3);
        Cheek(v, 4.4f, 2, 2);
        if (!dark)
            v.Circle(10, 1, 1.5f, Vg.Col(235, 140, 140), L, 0.8f);
        var e = v;
        e.Origin = v.P(-1.6f, 2);
        e.Rotation = 0.4f + (MathF.Sin(t * 9) * 0.4f);
        e.Ellipse(-3, 0, 3.6f, 2, fin, L, 0.8f);
        Extra(v, f, new(2, -r), new(-2, -r), new(r, 0), t);
    }

    private static void Flat(Vg v, FishDef f, float t, float swim)
    {
        // Visto casi desde arriba: dos alas que ondulan y cola de látigo.
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var a = MathF.Sin(t * 3 * MathF.Max(0.6f, swim)) * 2.6f;
        v.Curve(-9, 0, -16, 3 + (a * 0.6f), -22, -2 - a, L, 2.6f);
        v.Curve(-9, 0, -16, 3 + (a * 0.6f), -22, -2 - a, fin, 1.4f);
        Span<Vector2> pts = stackalloc Vector2[] { new(14, 0), new(10.5f, -4), new(2, -8 - (a * 0.4f)), new(-7, -14 - a), new(-7, -6), new(-11, 0), new(-7, 6), new(-7, 14 + a), new(2, 8 + (a * 0.4f)), new(10.5f, 4) };
        v.Fan(new Vector2(0, 0), pts, body);
        v.Tri(-7, -13.4f - a, -7, -7, -3.4f, -10.6f - (a * 0.6f), fin);
        v.Tri(-7, 13.4f + a, -7, 7, -3.4f, 10.6f + (a * 0.6f), fin);
        v.Ellipse(3, 0, 8, 4.6f, Vg.Mix(body, belly, dark ? 0 : 0.55f));
        Skin(v, f, -1, 0, 7, 7, t);
        v.Outline(pts, L, 1.2f);
        Eye(v, 8.4f, -3, 2.1f);
        Eye(v, 8.4f, 3, 2.1f);
        Cheek(v, 6, -4.6f, 1.3f);
        Cheek(v, 6, 4.6f, 1.3f);
        if (!dark)
            v.Arc(10.6f, 0, 1.2f, 1.7f, -1.2f, 1.2f, L, 0.9f);
        Extra(v, f, new(4, -7), new(0, -7), new(14, 0), t);
    }

    private static void Eel(Vg v, FishDef f, float t, float swim)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        const int n = 34;
        Vector2 At(float u)
        {
            var x = (u * 38) - 21;
            return new Vector2(x, MathF.Sin((u * 7.4f) - (t * 4 * MathF.Max(0.5f, swim))) * (6.2f - (u * 3.4f)));
        }

        float R(float u) => u < 0.5f ? 1 + (u * 5) : 3.5f + ((u - 0.5f) * 2.2f);
        for (var pass = 0; pass < 3; pass++)
        {
            for (var i = 0; i <= n; i++)
            {
                var u = i / (float)n;
                var p = At(u);
                var r = R(u);
                if (pass == 0)
                {
                    // Cresta por el lomo.
                    if (i % 3 == 1 && u is > 0.06f and < 0.86f)
                        v.Tri(p.X - 2.4f, p.Y - (r * 0.5f), p.X + 2.4f, p.Y - (r * 0.5f), p.X - 1, p.Y - r - 3.2f, fin, L, 0.7f);
                    v.Circle(p.X, p.Y, r + 0.9f, L);
                }
                else if (pass == 1)
                {
                    v.Circle(p.X, p.Y, r, body);
                }
                else
                {
                    v.Circle(p.X, p.Y + (r * 0.42f), r * 0.55f, belly);
                }
            }
        }

        if (!dark)
        {
            for (var i = 0; i < 6 && f.Pattern != FishPattern.None; i++)
            {
                var u = 0.12f + (i * 0.12f);
                var p = At(u);
                var r = R(u);
                switch (f.Pattern)
                {
                    case FishPattern.Stars:
                        Twinkle(v, p.X, p.Y - (r * 0.3f), 1.8f, i, t);
                        break;
                    case FishPattern.Spots:
                        v.Circle(p.X, p.Y - (r * 0.35f), r * 0.36f, fin);
                        break;
                    case FishPattern.Scales:
                        v.Arc(p.X, p.Y - (r * 0.2f), r * 0.5f, r * 0.55f, -1.3f, 1.3f, fin, 1);
                        break;
                    case FishPattern.Band when i != 3:
                        break;
                    case FishPattern.Zigzag:
                        v.Line(p.X - 2, p.Y - (r * 0.6f), p.X, p.Y + (r * 0.2f), fin, 1.3f);
                        v.Line(p.X, p.Y + (r * 0.2f), p.X + 2, p.Y - (r * 0.6f), fin, 1.3f);
                        break;
                    default:
                        v.Line(p.X, p.Y - (r * 0.85f), p.X, p.Y + (r * 0.7f), fin, f.Pattern == FishPattern.Band ? 5 : 1.8f);
                        break;
                }
            }
        }

        var h = At(1);
        v.Ellipse(h.X + 0.6f, h.Y, 5.4f, 5, body, L, 1.1f);
        v.Ellipse(h.X + 1, h.Y + 2.2f, 3.8f, 2.2f, belly);
        Eye(v, h.X + 1.8f, h.Y - 1.4f, 2.1f);
        Cheek(v, h.X + 0.8f, h.Y + 1.6f, 1.4f);
        Smile(v, h.X + 3.8f, h.Y + 1.4f, 1.4f);
        Extra(v, f, new(h.X - 1, h.Y - 4.6f), At(0.62f) - new Vector2(0, 4), new(h.X + 5, h.Y), t);
    }

    private static void Jelly(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var beat = MathF.Sin(t * 2.4f);
        var (rx, ry) = (12.5f + beat, 11 - (beat * 0.7f));
        for (var i = 0; i < 5; i++)
        {
            var x = -8 + (i * 4);
            var s = MathF.Sin((t * 2.6f) + (i * 0.9f)) * 2.4f;
            v.Curve(x, 1, x + s, 9, x - (s * 0.6f), 16 + (i % 2 * 2.4f), i % 2 == 0 ? fin : belly, 2.2f);
        }

        const int n = 14;
        Span<Vector2> pts = stackalloc Vector2[n + 6];
        for (var i = 0; i <= n; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI + (i * MathF.PI / n));
            pts[i] = new Vector2(c * rx, 1 + (s * ry));
        }

        for (var i = 0; i < 5; i++)
            pts[n + 1 + i] = new Vector2(rx - ((i + 0.5f) * rx * 0.4f), i % 2 == 0 ? 3.6f : 1.4f);
        v.Fan(new Vector2(0, -2), pts, dark ? body : Vg.WithAlpha(body, 0.92f), L, 1.2f);
        if (!dark)
            v.Ellipse(-5, -5.4f, 2.6f, 1.6f, Vg.Col(255, 255, 255, 150));
        Skin(v, f, 0, -5.4f, rx * 0.8f, ry * 0.45f, t);
        Eye(v, -1, -0.8f, 1.9f);
        Eye(v, 6, -0.8f, 1.9f);
        Cheek(v, -4, 0.8f, 1.4f);
        Cheek(v, 9, 0.8f, 1.4f);
        Smile(v, 2.5f, 0, 1.3f);
        Extra(v, f, new(0, 1 - ry), new(0, 1 - ry), new(9, -6), t);
    }

    private static void Squid(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        for (var i = 0; i < 6; i++)
        {
            var x = -7.5f + (i * 3);
            var s = MathF.Sin((t * 2.8f) + (i * 0.8f)) * 2;
            var len = i is 0 or 5 ? 17 : 13.6f;
            v.Curve(x * 0.7f, 5, x + s, 10, x + (s * 1.4f), len, L, 3.6f);
            v.Curve(x * 0.7f, 5, x + s, 10, x + (s * 1.4f), len, body, 2.3f);
            if (f.Pattern == FishPattern.Rings && !dark)
                v.Ellipse(x + (s * 0.8f), 10.6f, 2, 1, 0, Vg.Col(255, 215, 90), 1.2f);
        }

        v.Tri(-6, -8, 6, -8, -13, -10 + MathF.Sin(t * 3), fin, L, 0.9f);
        v.Tri(-6, -8, 6, -8, 13, -10 + MathF.Sin(t * 3), fin, L, 0.9f);
        v.Poly(new Vector2[] { new(0, -18), new(4.6f, -14), new(8, -6), new(9, 2), new(7, 7), new(-7, 7), new(-9, 2), new(-8, -6), new(-4.6f, -14) }, body, L, 1.2f);
        v.Ellipse(0, 3.4f, 6.6f, 3.2f, belly);
        if (f.Pattern != FishPattern.Rings)
            Skin(v, f, 0, -7.6f, 5.4f, 5.4f, t);
        Eye(v, -3.4f, -0.4f, 2.3f);
        Eye(v, 3.8f, -0.4f, 2.3f);
        Cheek(v, -5.6f, 2.4f, 1.4f);
        Cheek(v, 6, 2.4f, 1.4f);
        Smile(v, 0.2f, 1.6f, 1.5f);
        Extra(v, f, new(0, -17), new(0, -17), new(9, -6), t);
    }

    private static void Crab(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < 3; i++)
            {
                var k = MathF.Sin((t * 5) + (i * 1.6f) + side) * 1;
                var (x0, y0) = (side * (7 + (i * 1.2f)), 3 + (i * 1.6f));
                v.Line(x0, y0, side * (14 - i), 4.6f + (i * 2.6f) + k, L, 2.6f);
                v.Line(side * (14 - i), 4.6f + (i * 2.6f) + k, side * (15 - (i * 1.6f)), 9.4f + (i * 1.9f), L, 2);
                v.Line(x0, y0, side * (14 - i), 4.6f + (i * 2.6f) + k, body, 1.4f);
            }

            // Pinzas que saludan.
            var up = MathF.Sin((t * 2.4f) + (side * 0.8f)) * 1.8f;
            v.Line(side * 8, -1, side * 13.4f, -5 + up, L, 3.6f);
            v.Line(side * 8, -1, side * 13.4f, -5 + up, body, 2.2f);
            var claw = v;
            claw.Origin = v.P(side * 14.6f, -8.4f + up);
            claw.Rotation = side * 0.35f;
            claw.Ellipse(0, 0, 4.6f, 5.2f, fin, L, 1);
            claw.Tri(-1.7f, -6, 1.7f, -6, 0, 0.4f, dark ? Vg.Col(30, 34, 50) : Vg.WithAlpha(L, 0.9f));

            // Ojos con tallo.
            v.Line(side * 3.4f, -5, side * 3.8f, -10, L, 1.8f);
            Eye(v, side * 3.8f, -11.4f, 2.4f);
        }

        v.Ellipse(0, 1.4f, 11.4f, 8, body, L, 1.2f);
        v.Ellipse(0, 5.4f, 8, 3.4f, belly);
        Skin(v, f, 0, -1.4f, 7.6f, 3.4f, t);
        Cheek(v, -5.6f, 2.6f, 1.7f);
        Cheek(v, 5.6f, 2.6f, 1.7f);
        Smile(v, 0.4f, 2.4f, 2);
        Extra(v, f, new(0, -6), new(0, -6), new(6, -8), t);
    }

    private static void Shrimp(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var flex = MathF.Sin(t * 3) * 0.1f;

        // Abanico de la cola.
        for (var i = -1; i <= 1; i++)
        {
            var e = v;
            e.Origin = v.P(-9, 10);
            e.Rotation = 2.5f + (i * 0.5f) + flex;
            e.Ellipse(4, 0, 4.6f, 2, fin, L, 0.8f);
        }

        // Patitas y antenas.
        for (var i = 0; i < 5; i++)
        {
            var x = -3 + (i * 2.8f);
            v.Line(x, 4, x - 1 + (MathF.Sin((t * 7) + i) * 1.2f), 9.4f, L, 1.2f);
        }

        var w = MathF.Sin(t * 2) * 1.6f;
        v.Curve(11, -4, 19, -10, 14, -17 + w, L, 0.9f);
        v.Curve(11, -3, 21, -5, 22, -12 - w, L, 0.9f);

        // Segmentos de la cola a la cabeza.
        ReadOnlySpan<Vector3> seg = [new(-8.4f, 8, 3.6f), new(-10, 3.4f, 4.6f), new(-8, -1.4f, 5.4f), new(-3.6f, -3.8f, 6.2f), new(2, -3.6f, 6.8f)];
        for (var i = 0; i < seg.Length; i++)
        {
            v.Circle(seg[i].X, seg[i].Y, seg[i].Z, body, L, 1.1f);
            if (dark)
                continue;
            if (f.Pattern is FishPattern.Stripes or FishPattern.Rings)
                v.Arc(seg[i].X, seg[i].Y, seg[i].Z * 0.66f, seg[i].Z * 0.66f, 2.2f + (i * 0.35f), 4 + (i * 0.35f), fin, 1.6f);
            else if (f.Pattern == FishPattern.Band && i == 2)
                v.Circle(seg[i].X, seg[i].Y, seg[i].Z * 0.7f, fin);
        }

        v.Ellipse(8, -2, 7.4f, 5.8f, body, L, 1.1f);
        v.Ellipse(8.4f, 0.8f, 5.4f, 2.6f, belly);
        v.Tri(11, -6.6f, 13.4f, -3.4f, 19, -6.6f, fin, L, 0.8f);
        if (f.Rarity >= FishRarity.Uncommon)
        {
            // Los grandes llevan pinza.
            v.Line(10, 2.6f, 15, 6, L, 3);
            v.Ellipse(17, 7, 4.4f, 3, fin, L, 1);
            v.Tri(21.4f, 6, 21.4f, 8, 16, 7, Vg.WithAlpha(L, 0.9f));
        }

        Eye(v, 9.6f, -3.2f, 2.3f);
        Cheek(v, 8, 0.2f, 1.6f);
        Smile(v, 11.6f, 0, 1.4f);
        Extra(v, f, new(6, -8), new(-2, -10), new(15, -4), t);
    }

    private static void Seahorse(Vg v, FishDef f, float t)
    {
        var (body, belly, fin) = (C(f.Body), C(f.Belly), C(f.Fin));
        var bob = MathF.Sin(t * 2) * 0.8f;
        var s = v;
        s.Origin = v.P(0, bob);

        // Aleta del lomo, muy rápida.
        var flap = MathF.Sin(t * 14) * 1;
        s.Fan(new Vector2(-5, 0), new Vector2[] { new(-3, -4), new(-9, -4 + flap), new(-10.4f, 0), new(-9, 4 - flap), new(-3, 4) }, fin, L, 0.8f);

        // Cola en espiral y cuerpo, a base de círculos.
        const int n = 26;
        Vector2 At(float u)
        {
            if (u < 0.5f)
            {
                var a = (u * 2 * 5.4f) + 2.6f;
                var r = 1.4f + (u * 2 * 4);
                return new Vector2(1.6f + (MathF.Cos(a) * r), 13.4f + (MathF.Sin(a) * r * 0.86f));
            }

            var k = (u - 0.5f) * 2;
            var p0 = At0();
            return Vector2.Lerp(Vector2.Lerp(p0, new Vector2(-6, 4), k), Vector2.Lerp(new Vector2(-6, 4), new Vector2(0, -8), k), k);
        }

        Vector2 At0() => new(1.6f + (MathF.Cos(8) * 5.4f), 13.4f + (MathF.Sin(8) * 5.4f * 0.86f));
        float R(float u) => u < 0.5f ? 1 + (u * 4) : 3 + (MathF.Sin((u - 0.5f) * 2 * MathF.PI) * 2.6f);
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i <= n; i++)
            {
                var u = i / (float)n;
                var p = At(u);
                s.Circle(p.X, p.Y, R(u) + (pass == 0 ? 0.9f : 0), pass == 0 ? L : body);
            }
        }

        s.Ellipse(0.2f, 1, 2.8f, 5.4f, belly);
        if (!dark)
        {
            for (var i = 0; i < 4; i++)
            {
                if (f.Pattern == FishPattern.Stars)
                    Twinkle(s, -2.4f + (i % 2 * 3), -2 + (i * 3), 1.6f, i, t);
                else
                    s.Line(-2.4f, -1.6f + (i * 2.4f), 2.4f, -1.6f + (i * 2.4f), fin, 0.9f);
            }
        }

        // Cabeza con hocico y crestita.
        s.Tri(-4.6f, -13, -0.6f, -16, -4.6f, -18, fin, L, 0.8f);
        s.Tri(-2, -15.4f, 2.4f, -16, 0.6f, -20, fin, L, 0.8f);
        s.Poly(new Vector2[] { new(3, -12.6f), new(11, -10.4f), new(11.4f, -7.4f), new(3, -7.4f) }, body, L, 1);
        s.Ellipse(0, -11, 5.8f, 5.4f, body, L, 1.1f);
        s.Ellipse(1.6f, -10, 3.4f, 3.4f, body);
        Eye(s, 1.4f, -12, 2.4f);
        Cheek(s, 1.2f, -8, 1.6f);
        if (f.Id == "scarf_seahorse")
        {
            s.Line(-4, -5, 4, -5, L, 4.4f);
            s.Line(-4, -5, 4, -5, K(Vg.Col(224, 70, 84)), 3);
            s.Poly(new Vector2[] { new(-4, -5), new(-7, 2 + flap), new(-3.6f, 2.6f + flap), new(-1.4f, -4) }, K(Vg.Col(224, 70, 84)), L, 0.8f);
        }

        Extra(s, f, new(0, -16), new(-3, -4), new(11, -9), t);
    }
}
