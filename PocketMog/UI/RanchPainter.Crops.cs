using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Los cultivos del campo grande, las piezas del tractor y el pienso.</summary>
public static partial class RanchPainter
{
    private static readonly uint Leafy = Vg.Col(112, 182, 92);

    private static uint Bloom(string id) => id switch
    {
        "wheat" => Vg.Col(240, 200, 96),
        "corn" => Vg.Col(255, 212, 82),
        "potato" => Vg.Col(222, 178, 122),
        "sunflower" => Vg.Col(255, 204, 70),
        "cotton" => Vg.Col(255, 252, 246),
        "rice" => Vg.Col(232, 220, 140),
        "beet" => Vg.Col(196, 72, 118),
        "lavender" => Vg.Col(168, 130, 224),
        "mooncarrot" => Vg.Col(172, 190, 255),
        _ => Vg.Col(255, 222, 96),
    };

    public static uint CropColor(string id) => Bloom(id);

    /// <summary>
    /// Una casilla sembrada: tres matas de lado a lado (la casilla mide 88 de ancho). <paramref name="grown"/> va de 0 a 1.
    /// </summary>
    public static void FieldCrop(Vg v, string id, float grown, float t, int seed)
    {
        if (grown < 0.12f)
        {
            // Recién sembrado: semillas y algún brote.
            for (var i = 0; i < 5; i++)
                v.Circle(-34 + (i * 17), -9 + ((i * 7 % 5) * 1.4f), 1.6f, Vg.Col(240, 214, 160), L, 0.8f);
            if (grown <= 0.05f)
                return;
        }

        var ripe = grown >= 1;
        for (var i = 0; i < 3; i++)
        {
            var x = -29 + (i * 29) + ((((seed * 7) + (i * 5)) % 5) - 2);
            var sway = MathF.Sin((t * 1.5f) + (seed * 0.7f) + i) * (ripe ? 0.07f : 0.05f);
            var p = v.At(new Vector2(x, -5 - ((i % 2) * 3)), sway);
            if (grown < 0.34f)
            {
                var k = 0.5f + (grown * 1.6f);
                MogPainter.Leaf(p, new Vector2(-8 * k, -9 * k), 4 * k, Vg.Lighten(Leafy, 0.16f), L);
                MogPainter.Leaf(p, new Vector2(8 * k, -9 * k), 4 * k, Vg.Lighten(Leafy, 0.16f), L);
                continue;
            }

            Mata(p, id, Math.Min(1, grown), ripe, t, (seed * 3) + i);
        }
    }

    private static void Mata(Vg p, string id, float g, bool ripe, float t, int seed)
    {
        var bloom = Bloom(id);
        var k = 0.45f + (0.55f * g);
        switch (id)
        {
            case "wheat" or "rice" or "goldwheat":
            {
                var stalk = ripe ? Vg.Mix(bloom, Vg.Col(170, 130, 60), 0.25f) : Leafy;
                for (var i = -1; i <= 1; i++)
                {
                    var tip = new Vector2(i * 9 * k, (-34 + (Math.Abs(i) * 4)) * k);
                    p.Curve(i * 3, 0, i * 4, tip.Y * 0.5f, tip.X, tip.Y, L, 2.8f);
                    p.Curve(i * 3, 0, i * 4, tip.Y * 0.5f, tip.X, tip.Y, stalk, 1.4f);
                    if (g < 0.6f)
                        continue;
                    var ear = p.At(tip, (i * 0.34f) + (id == "rice" ? 0.7f * (i == 0 ? 1 : i) : 0));
                    var grain = ripe ? bloom : Vg.Mix(Leafy, bloom, 0.45f);
                    for (var n = 0; n < 4; n++)
                    {
                        ear.Ellipse(-2.4f, 2 - (n * 4), 2.3f, 3, grain, L, 0.9f);
                        ear.Ellipse(2.4f, 0 - (n * 4), 2.3f, 3, grain, L, 0.9f);
                    }

                    ear.Ellipse(0, -15, 2.1f, 3.4f, grain, L, 0.9f);
                    if (id == "wheat" && ripe)
                        ear.Line(0, -17, 0, -23, bloom, 1);
                }

                if (id == "goldwheat" && ripe)
                    GardenPainter.Glint(p, 6, -40, 4.6f * GardenPainter.Twinkle(t, seed), Vg.Col(255, 252, 214));
                break;
            }

            case "corn":
                p.Line(0, 0, 0, -44 * k, L, 5);
                p.Line(0, 0, 0, -44 * k, Vg.Darken(Leafy, 0.1f), 3);
                foreach (var (y, s) in new[] { (-10f, -1), (-16f, 1), (-26f, -1), (-33f, 1) })
                    MogPainter.Leaf(p.At(new Vector2(0, y * k)), new Vector2(s * 15 * k, -9 * k), 4.6f * k, Leafy, L);
                if (g > 0.6f)
                {
                    foreach (var (x, y, a) in new[] { (6f, -20f, 0.5f), (-5f, -29f, -0.45f) })
                    {
                        var c = p.At(new Vector2(x, y), a);
                        c.Ellipse(0, -5, 4.4f, 8.6f, ripe ? bloom : Vg.Mix(Leafy, bloom, 0.3f), L, 1.3f);
                        if (ripe)
                        {
                            for (var n = 0; n < 3; n++)
                                c.Line(-3, -9 + (n * 3), 3, -9 + (n * 3), Vg.Col(224, 160, 50), 0.9f);
                        }

                        MogPainter.Leaf(c.At(new Vector2(-1, 4)), new Vector2(-5, -10), 3, Leafy, L);
                        MogPainter.Leaf(c.At(new Vector2(1, 4)), new Vector2(5, -10), 3, Leafy, L);
                    }
                }

                for (var i = -1; i <= 1; i++)
                    p.Line(0, -42 * k, i * 5, -52 * k, Vg.Col(222, 190, 110), 1.6f);
                break;
            case "potato":
                Bush(p, k, Leafy);
                if (ripe)
                {
                    foreach (var (x, y) in new[] { (-8f, 1f), (3f, 3f), (10f, 0f) })
                    {
                        p.Ellipse(x, y, 5.4f, 4, bloom, L, 1.3f);
                        p.Circle(x - 1.6f, y - 0.6f, 0.7f, Vg.Darken(bloom, 0.4f));
                        p.Circle(x + 1.8f, y + 0.8f, 0.7f, Vg.Darken(bloom, 0.4f));
                    }
                }

                if (g > 0.55f)
                {
                    MogPainter.Blossom(p, -5, -21 * k, 3.6f, Craft.White, Gold, L);
                    MogPainter.Blossom(p, 7, -18 * k, 3.4f, Vg.Col(226, 200, 250), Gold, L);
                }

                break;
            case "sunflower":
            {
                p.Curve(0, 0, 3, -20 * k, 0, -40 * k, L, 4.8f);
                p.Curve(0, 0, 3, -20 * k, 0, -40 * k, Leafy, 2.8f);
                MogPainter.Leaf(p.At(new Vector2(1, -14 * k)), new Vector2(-13, -6), 5, Leafy, L);
                MogPainter.Leaf(p.At(new Vector2(1, -20 * k)), new Vector2(13, -7), 5, Leafy, L);
                var f = p.At(new Vector2(0, -43 * k), 0.1f, ripe ? 1 : 0.62f);
                if (g > 0.55f)
                {
                    for (var i = 0; i < 11; i++)
                        MogPainter.Leaf(f.At(Vector2.Zero, i * MathF.Tau / 11), new Vector2(0, -13.6f), 3.4f, ripe ? bloom : Vg.Mix(Leafy, bloom, 0.4f), L);
                    f.Circle(0, 0, 6.8f, Vg.Col(126, 80, 56), L, 1.4f);
                    if (ripe)
                    {
                        f.Circle(-2.2f, -0.6f, 1, L);
                        f.Circle(2.2f, -0.6f, 1, L);
                        f.Arc(0, 1.2f, 1.9f, 1.5f, 0.2f, 2.9f, L, 1.1f);
                    }
                }
                else
                {
                    f.Circle(0, 0, 6, Leafy, L, 1.4f);
                }

                break;
            }

            case "cotton":
                Bush(p, k * 1.05f, Vg.Col(120, 164, 96));
                if (g > 0.6f)
                {
                    foreach (var (x, y) in new[] { (-9f, -13f), (1f, -23f), (10f, -14f), (0f, -9f) })
                    {
                        var r = ripe ? 5.4f : 3;
                        p.Circle(x, y, r + 0.8f, L);
                        p.Circle(x, y, r - 0.6f, ripe ? bloom : Vg.Col(190, 214, 150));
                        if (ripe)
                            p.Arc(x, y, 2.4f, 2, 0.4f, 4, Vg.Col(206, 200, 214), 1.1f);
                    }
                }

                break;
            case "beet":
                for (var i = -1; i <= 1; i++)
                    MogPainter.Leaf(p.At(new Vector2(0, -5 * k), i * 0.5f), new Vector2(0, -25 * k), 6 * k, i == 0 ? Leafy : Vg.Darken(Leafy, 0.1f), L);
                p.Line(0, -6, 0, -24 * k, bloom, 1.6f);
                if (g > 0.55f)
                {
                    p.Ellipse(0, -2, 9 * k, 7 * k, bloom, L, 1.6f);
                    p.Ellipse(-3, -4.6f, 2.6f, 1.5f, Vg.Col(255, 200, 220, 170));
                }

                break;
            case "lavender":
                for (var i = -2; i <= 2; i++)
                {
                    var tip = new Vector2(i * 6 * k, (-32 + (Math.Abs(i) * 4)) * k);
                    p.Curve(i, 0, i * 2, tip.Y * 0.4f, tip.X, tip.Y, Vg.Darken(Leafy, 0.16f), 1.8f);
                    if (g < 0.55f)
                        continue;
                    var ear = p.At(tip, i * 0.16f);
                    ear.Ellipse(0, 0, 3.5f, 9, ripe ? bloom : Vg.Mix(Leafy, bloom, 0.4f), L, 1.1f);
                    for (var n = 0; n < 3; n++)
                        ear.Circle((n % 2 == 0 ? -1 : 1) * 1.2f, -5 + (n * 4), 1.3f, Vg.Lighten(bloom, 0.44f));
                }

                break;
            default:
                // Zanahoria lunar: asoma azulada y brilla.
                if (ripe)
                    p.Circle(0, -6, 17, Vg.WithAlpha(bloom, 0.2f + (0.1f * MathF.Sin((t * 2.4f) + seed))));
                for (var i = -1; i <= 1; i++)
                    MogPainter.Leaf(p.At(new Vector2(0, -8 * k), i * 0.44f), new Vector2(0, -20 * k), 4.4f * k, Vg.Col(126, 206, 178), L);
                if (g > 0.55f)
                {
                    p.Fan(new Vector2(0, -4), Soft(new(-7 * k, -9), new(0, -11), new(7 * k, -9), new(5, 0), new(0, 5), new(-5, 0)), bloom, L, 1.6f);
                    p.Line(-4, -6, 1, -6, Vg.Darken(bloom, 0.24f), 1.2f);
                    p.Line(-1, -2, 3, -2, Vg.Darken(bloom, 0.24f), 1.2f);
                    if (ripe)
                        GardenPainter.Glint(p, 5, -13, 4 * GardenPainter.Twinkle(t, seed), Vg.Col(244, 250, 255));
                }

                break;
        }
    }

    private static void Bush(Vg p, float k, uint leaf)
    {
        foreach (var (x, y, r) in new[] { (-9f, -7f, 8f), (9f, -7f, 8f), (0f, -14f, 9f) })
            p.Circle(x * k, y * k, (r * k) + 0.8f, L);
        foreach (var (x, y, r) in new[] { (-9f, -7f, 8f), (9f, -7f, 8f), (0f, -14f, 9f), (0f, -6f, 8f) })
            p.Circle(x * k, y * k, (r * k) - 0.6f, leaf);
        p.Arc(-4 * k, -14 * k, 5 * k, 5 * k, 3.4f, 5, Vg.Lighten(leaf, 0.4f), 1.6f);
        p.Arc(8 * k, -7 * k, 4 * k, 4 * k, 3.6f, 5.2f, Vg.Lighten(leaf, 0.3f), 1.3f);
    }

    /// <summary>Lo cosechado, centrado y de unos 40 de ancho.</summary>
    public static void CropIcon(Vg v, string id, float t)
    {
        if (!Goods(v, id, t))
            Goods(v, "mooncarrot", t);
    }

    // ---------------- Piezas del tractor ----------------

    /// <summary>Una pieza del tractor, centrada y de unos 40 de ancho.</summary>
    public static void Piece(Vg v, string id, float t)
    {
        var steel = Vg.Col(178, 184, 204);
        switch (id)
        {
            case "bolt":
            {
                var b = v.At(Vector2.Zero, 0.6f);
                Round(b, -4, -4, 4, 18, 1, steel, L, 1.7f);
                for (var y = 2; y < 17; y += 4)
                    b.Line(-4, y + 1.4f, 4, y - 1.4f, Vg.Darken(steel, 0.36f), 1.3f);
                Span<Vector2> hex = stackalloc Vector2[] { new(-10, -9), new(-6, -15), new(6, -15), new(10, -9), new(6, -3), new(-6, -3) };
                b.Poly(hex, Vg.Lighten(steel, 0.24f), L, 1.8f);
                b.Line(-5, -12, 4, -12, Craft.White, 1.6f);
                break;
            }

            case "plate":
                v.Poly(new Vector2[] { new(-17, -7), new(9, -14), new(18, 5), new(-8, 14) }, Vg.Darken(steel, 0.2f), L, 1.7f);
                v.Poly(new Vector2[] { new(-17, -11), new(9, -18), new(18, 1), new(-8, 10) }, Vg.Lighten(steel, 0.12f), L, 1.8f);
                foreach (var (x, y) in new[] { (-12f, -9f), (7f, -14f), (13f, 0f), (-6f, 6f) })
                    v.Circle(x, y, 1.8f, Vg.Col(222, 176, 96), L, 0.9f);
                v.Line(-6, -8, 6, -11, Vg.Col(255, 255, 255, 170), 2);
                break;
            case "gear":
            {
                var g = v.At(Vector2.Zero, t * 0.6f);
                for (var i = 0; i < 8; i++)
                    g.At(Vector2.Zero, i * MathF.Tau / 8).Rect(-3.6f, -18, 3.6f, -10, Vg.Col(222, 176, 96), L, 1.5f);
                g.Circle(0, 0, 13, Vg.Col(222, 176, 96), L, 1.8f);
                g.Circle(0, 0, 12, Vg.Col(222, 176, 96));
                g.Circle(0, 0, 8.6f, 0, Vg.Col(170, 122, 60), 1.3f);
                g.Circle(0, 0, 4.4f, Vg.Col(110, 84, 74), L, 1.5f);
                v.Arc(0, 0, 10.4f, 10.4f, 3.6f, 4.9f, Vg.Col(255, 246, 200), 1.8f);
                break;
            }

            case "tire":
            {
                var rubber = Vg.Col(80, 72, 84);
                for (var i = 0; i < 12; i++)
                    v.At(Vector2.Zero, i * MathF.Tau / 12).Rect(-2.4f, -18.6f, 2.4f, -14, rubber, L, 1.1f);
                v.Circle(0, 0, 16, rubber, L, 1.9f);
                v.Circle(0, 0, 12.4f, 0, Vg.Darken(rubber, 0.4f), 1.4f);
                v.Circle(0, 0, 8, Vg.Col(236, 214, 170), L, 1.7f);
                v.Circle(0, 0, 3, rubber, L, 1.2f);
                v.Arc(0, 0, 14, 14, 3.6f, 4.8f, Vg.Col(255, 255, 255, 110), 2);
                break;
            }

            case "piston":
            {
                var b = v.At(Vector2.Zero, 0.36f);
                Round(b, -2.6f, -2, 2.6f, 16, 1, Vg.Darken(steel, 0.16f), L, 1.6f);
                b.Circle(0, 15, 5.4f, steel, L, 1.6f);
                b.Circle(0, 15, 2, L);
                Round(b, -11, -18, 11, 0, 3, Vg.Lighten(steel, 0.2f), L, 1.8f);
                b.Line(-10, -13, 10, -13, Vg.Darken(steel, 0.34f), 1.6f);
                b.Line(-10, -9, 10, -9, Vg.Darken(steel, 0.34f), 1.6f);
                b.Line(-7, -4, -7, -16, Craft.White, 1.8f);
                break;
            }

            default:
            {
                var glow = 0.6f + (0.4f * MathF.Sin(t * 3));
                v.Circle(0, 0, 19, Vg.Col(110, 232, 250, (int)(60 * glow)));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Poly(new Vector2[] { new(-12, s * 13), new(12, s * 13), new(8, s * 18), new(-8, s * 18) }, Vg.Col(92, 100, 124), L, 1.7f);
                    v.Line(s * 12, -13, s * 12, 13, L, 4.4f);
                    v.Line(s * 12, -13, s * 12, 13, Vg.Col(140, 150, 176), 2.2f);
                }

                v.Poly(new Vector2[] { new(0, -13), new(8, -5), new(8, 5), new(0, 13), new(-8, 5), new(-8, -5) }, Vg.Mix(Vg.Col(70, 180, 220), Vg.Col(180, 250, 255), glow), L, 1.7f);
                v.Line(-3, -7, -3, 5, Craft.White, 1.8f);
                break;
            }
        }
    }

    /// <summary>Saco de pienso.</summary>
    /// <summary>Una manzana de unas 34 unidades de alto.</summary>
    public static void Apple(Vg v, bool green)
    {
        var skin = green ? Vg.Col(170, 212, 92) : Vg.Col(232, 74, 74);
        v.Fan(new Vector2(0, 3), Soft(new(0, -9), new(8, -13), new(16, -5), new(14, 9), new(5, 17), new(0, 15), new(-5, 17), new(-14, 9), new(-16, -5), new(-8, -13)), skin, L, 1.9f);
        v.Curve(-11, -4, -12, 4, -7, 11, Vg.Col(255, 255, 255, 150), 3);
        v.Curve(-5, -9, 0, -6, 5, -9, Vg.Darken(skin, 0.4f), 1.6f);
        v.Curve(0, -8, 0, -15, 3, -20, L, 4);
        v.Curve(0, -8, 0, -15, 3, -20, Vg.Col(150, 100, 70), 2);
        MogPainter.Leaf(v.At(new Vector2(2, -15), 0.2f), new Vector2(13, -7), 5, Vg.Col(120, 190, 96), L);
    }

    public static void FeedSack(Vg v, float t)
    {
        v.Fan(new Vector2(0, 3), Soft(new(-13, -6), new(-15, 8), new(-11, 18), new(11, 18), new(15, 8), new(13, -6), new(0, -9)), Vg.Col(224, 190, 138), L, 1.9f);
        v.Poly(new Vector2[] { new(-11, -8), new(-14, -17), new(-4, -14), new(4, -18), new(13, -15), new(11, -8) }, Vg.Col(238, 208, 160), L, 1.6f);
        v.Line(-12, -8, 12, -8, Vg.Col(214, 92, 98), 3.4f);
        v.Circle(0, 6, 7.4f, Vg.Col(255, 244, 220), L, 1.3f);
        CropIcon(v.At(new Vector2(0, 7), 0, 0.3f), "wheat", t);
    }
}
