using System;
using System.Numerics;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Lo que dan los animales y los bancales, con volumen, pelusa y vetas.</summary>
public static partial class RanchPainter
{
    private static readonly uint Plum = Vg.Col(64, 34, 74);

    private static uint Deepen(uint c, float k) => Vg.Mix(Vg.Darken(c, k), Plum, k * 0.45f);

    private static void Floor(Vg v, float x, float y, float rx) => v.Soft(x, y, rx, 3, Vg.Col(44, 24, 44), 0.42f, 0.25f);

    /// <summary>Huevo moteado: luz por arriba, rebote por abajo y pecas de distinto tamaño.</summary>
    private static void Egg(Vg v, uint col, uint spots, int seed)
    {
        GardenPainter.Skin(v, col, 1.6f, new(0, -14), new(5.6f, -10.6f), new(9.4f, -2), new(9.8f, 5), new(6, 11.4f), new(0, 13.4f), new(-6, 11.4f), new(-9.8f, 5), new(-9.4f, -2), new(-5.6f, -10.6f));
        v.Soft(3.4f, 7.4f, 8, 6.6f, Deepen(col, 0.4f), 0.5f);
        for (var i = 0; i < 22; i++)
        {
            var (s, c) = MathF.SinCos((i * 2.39996f) + seed);
            var k = MathF.Sqrt((i + 0.5f) / 22);
            var r = i % 5 == 0 ? 1.5f : 0.45f + (((i * 0.618f) % 1) * 0.55f);
            v.At(new Vector2(c * 8 * k, (s * 11.6f * k) + (0.8f * (1 - k))), i).Ellipse(0, 0, r, r * 0.72f, Vg.WithAlpha(spots, i % 5 == 0 ? 0.85f : 0.6f));
        }

        v.Soft(-3.4f, -6, 5, 5.4f, White, 0.7f);
        GardenPainter.Shine(v, -6, -1, -5.8f, -7, -2.2f, -10, 1.3f, 0.9f);
        v.Stroke(7.8f, 4, 6.6f, 9, 2, 11.6f, Vg.Col(255, 255, 255, 120), 0.8f, 0);
    }

    /// <summary>Vellón: bucles en espiral de atrás adelante.</summary>
    private static void Fleece(Vg v, uint col)
    {
        var puffs = new[] { (-12f, 5f, 6.4f), (12.4f, 4.6f, 6.4f), (-9.4f, -5f, 6.6f), (9.6f, -5.6f, 6.6f), (0f, -10f, 7f), (-6f, 9.6f, 6f), (6.4f, 9.6f, 6f), (0f, 1f, 9f) };
        foreach (var (x, y, r) in puffs)
            v.Circle(x, y, r + 1.5f, Vg.Mix(L, Vg.Darken(col, 0.6f), 0.3f));
        foreach (var (x, y, r) in puffs)
        {
            v.Circle(x, y, r, Vg.Mix(col, Deepen(col, 0.3f), Math.Clamp((y + 6) / 34f, 0, 1)));
            v.Soft(x - (r * 0.3f), y - (r * 0.4f), r * 0.8f, r * 0.7f, White, 0.75f);
            v.Soft(x + (r * 0.3f), y + (r * 0.6f), r * 0.8f, r * 0.5f, Deepen(col, 0.4f), 0.4f);
        }

        for (var i = 0; i < puffs.Length; i++)
        {
            // Rizo de lana.
            var (x, y, r) = puffs[i];
            Span<Vector2> curl = stackalloc Vector2[16];
            for (var k = 0; k < curl.Length; k++)
            {
                var (s, c) = MathF.SinCos((k * 0.52f) + i);
                var q = r * (0.72f - (k * 0.042f));
                curl[k] = new Vector2(x + (c * q), y + (s * q));
            }

            v.Outline(curl, Vg.WithAlpha(Deepen(col, 0.42f), 0.6f), 0.75f, false);
        }

        for (var i = 0; i < 18; i++)
        {
            // Pelillos sueltos en el borde.
            var (s, c) = MathF.SinCos(i * MathF.Tau / 18);
            v.Stroke(c * 15, (s * 13) - 0.4f, c * 17, (s * 15) - 0.4f, (c * 18.6f) + (s * 1.4f), (s * 16) - 0.4f, Vg.WithAlpha(col, 0.8f), 0.6f, 0);
        }
    }

    /// <summary>Espiga con granos, aristas y tallo.</summary>
    private static void Spike(Vg v, uint col, uint straw, float bend, int seed)
    {
        v.Stroke(0, 11, bend * 0.3f, -4, bend, -14, L, 2.5f);
        v.Stroke(0, 11, bend * 0.3f, -4, bend, -14, straw, 1.2f);
        for (var n = 0; n < 5; n++)
        {
            var y = -7 - (n * 3.3f);
            var x = bend * (0.45f + (n * 0.15f));
            foreach (var s in new[] { -1f, 1f })
            {
                v.Stroke(x + (s * 2), y - 1, x + (s * 3.6f), y - 5, x + (s * 4.2f), y - 9.6f, Vg.WithAlpha(Vg.Mix(straw, L, 0.3f), 0.85f), 0.5f, 0);
                var g = v.At(new Vector2(x + (s * 2.2f), y), s * 0.5f);
                var c = Vg.Mix(Vg.Lighten(col, 0.16f), Vg.Darken(col, 0.14f), ((n + seed) * 0.618f) % 1);
                g.Fan(Vector2.Zero, Soft(new(0, -3.4f), new(1.7f, -0.6f), new(1.1f, 2.6f), new(-1.1f, 2.6f), new(-1.7f, -0.6f)), c, Vg.Mix(L, Vg.Darken(col, 0.6f), 0.4f), 0.8f);
                g.Stroke(0, -2.4f, 0.4f, 0, 0, 2, Vg.WithAlpha(Deepen(col, 0.4f), 0.7f), 0.4f, 0);
                g.Stroke(-0.8f, -1.6f, -1, 0, -0.6f, 1.2f, Vg.Col(255, 255, 255, 190), 0.45f, 0);
            }
        }

        v.Fan(new Vector2(bend * 1.1f, -24.4f), Soft(new(bend * 1.16f, -28), new((bend * 1.1f) + 1.6f, -24.4f), new((bend * 1.1f) + 1, -21.6f), new((bend * 1.1f) - 1, -21.6f), new((bend * 1.1f) - 1.6f, -24.4f)), col, Vg.Mix(L, Vg.Darken(col, 0.6f), 0.4f), 0.8f);
    }

    /// <summary>Los productos y las cosechas del campo; falso: sigue el dibujo de siempre.</summary>
    private static bool Goods(Vg v, string id, float t)
    {
        switch (id)
        {
            case "egg":
                Floor(v, 0, 16, 17);
                for (var i = 0; i < 26; i++)
                {
                    // Un poco de paja debajo.
                    var a = (i * 0.618f) % 1;
                    var x = -17 + (a * 34);
                    v.Stroke(x, 15.6f - (i % 3), x + 3, 13 - (i % 4), x + 8 - (i % 5 * 3), 14.4f - (i % 4 * 1.2f), Vg.Mix(Vg.Col(236, 196, 104), Vg.Col(184, 134, 66), (i * 0.755f) % 1), 1, 0.1f);
                }

                Egg(v.At(new Vector2(-7, 0.6f), -0.2f), Vg.Col(255, 232, 196), Vg.Col(160, 108, 84), 1);
                v.Soft(1.6f, 4, 6, 11, Vg.Col(60, 30, 50), 0.3f);
                Egg(v.At(new Vector2(7.6f, 2.4f), 0.16f, 0.96f), Vg.Col(255, 250, 238), Vg.Col(110, 136, 196), 4);
                for (var i = 0; i < 9; i++)
                    v.Stroke(-15 + (i * 3.6f), 17, -12 + (i * 3.6f), 13.4f, -9 + (i * 3.4f), 15.4f, i % 2 == 0 ? Vg.Col(250, 216, 126) : Vg.Col(206, 158, 80), 1.1f, 0.1f);
                return true;

            case "wool":
                Floor(v, 0, 16.4f, 17);
                Fleece(v, Vg.Col(252, 244, 230));
                return true;

            case "finewool":
            {
                Floor(v, 0, 16.4f, 17);
                Fleece(v, Vg.Col(255, 208, 192));
                var ribbon = Vg.Col(222, 84, 96);
                v.Stroke(-16, 6.6f, 0, 4.4f, 16.4f, -3, L, 5, 1);
                v.Stroke(-16, 6.6f, 0, 4.4f, 16.4f, -3, ribbon, 3.4f, 1);
                v.Stroke(-15.4f, 5.8f, 0, 3.6f, 15.8f, -3.6f, Vg.Lighten(ribbon, 0.5f), 0.6f, 1);
                v.Stroke(-15.4f, 7.6f, 0, 5.4f, 16, -1.8f, Vg.Col(255, 220, 130), 0.5f, 1);
                MogPainter.Ribbon(v, 3, 3, 0.9f, ribbon, L);
                GardenPainter.Glint(v, -9, -11, 2 + (2 * GardenPainter.Twinkle(t, 0)), White);
                GardenPainter.Glint(v, 13, -11, 1.6f + (2 * GardenPainter.Twinkle(t, 3)), Vg.Col(255, 244, 190));
                return true;
            }

            case "milk":
            {
                Floor(v, 0, 17.4f, 12);
                var glass = Vg.Col(214, 232, 248);
                GardenPainter.Skin(v, glass, 1.6f, new(-5.4f, -15), new(5.4f, -15), new(5.6f, -9), new(9.4f, -4), new(10, 2), new(10, 14), new(7.4f, 17), new(-7.4f, 17), new(-10, 14), new(-10, 2), new(-9.4f, -4), new(-5.6f, -9));

                // La leche, con la nata arriba.
                v.Fan(new Vector2(0, 6), Soft(new(-8, -3), new(0, -2.2f), new(8, -3), new(8.6f, 4), new(8.6f, 13), new(6.6f, 15.4f), new(-6.6f, 15.4f), new(-8.6f, 13), new(-8.6f, 4)), Vg.Col(255, 253, 246));
                v.Ellipse(0, -3, 8, 1.7f, Vg.Col(255, 246, 220), Vg.Col(224, 206, 178, 200), 0.5f);
                v.Soft(4.4f, 8, 5, 8, Vg.Col(188, 196, 230), 0.55f);

                // Etiqueta con una vaquita.
                Round(v, -7, 2, 7, 12.4f, 1.6f, Vg.Col(158, 206, 240), Vg.Col(70, 110, 160), 0.8f);
                v.Circle(0, 7.2f, 3.9f, White);
                foreach (var s in new[] { -1f, 1f })
                {
                    v.Ellipse(s * 3.6f, 5, 1.5f, 0.9f, Vg.Col(120, 84, 70));
                    v.Circle(s * 1.4f, 6.4f, 0.6f, L);
                }

                v.Ellipse(-1.7f, 5.2f, 1.5f, 1.3f, Vg.Col(120, 84, 70));
                v.Circle(-1.4f, 6.4f, 0.4f, White);
                v.Ellipse(0, 9, 2.4f, 1.5f, Vg.Col(255, 176, 184), Vg.Col(200, 110, 124), 0.4f);
                foreach (var s in new[] { -1f, 1f })
                    v.Circle(s * 0.8f, 9, 0.35f, Vg.Col(150, 70, 90));

                // Tapón de tela con su cordel.
                GardenPainter.Skin(v, Vg.Col(98, 158, 224), 1.5f, new(-7.4f, -13), new(-7, -17.4f), new(0, -19.4f), new(7, -17.4f), new(7.4f, -13), new(8.4f, -10.6f), new(4, -11.4f), new(0, -10.2f), new(-4, -11.4f), new(-8.4f, -10.6f));
                foreach (var (x, y) in new[] { (-4f, -16.6f), (0f, -17.6f), (4f, -16.6f), (-2f, -15f), (2.4f, -15f) })
                    v.Circle(x, y, 0.65f, White);
                v.Stroke(-7.2f, -13, 0, -12, 7.2f, -13, Vg.Col(206, 158, 100), 1.2f);
                v.Stroke(-7.2f, -13.2f, 0, -12.2f, 7.2f, -13.2f, Vg.Col(250, 216, 160), 0.4f);
                GardenPainter.Shine(v, -8.2f, -1.4f, -8.6f, 6, -8, 13.4f, 0.9f, 0.9f);
                v.Stroke(8.6f, 0, 9, 7, 8.4f, 13.6f, Vg.Col(255, 255, 255, 130), 0.7f, 0);
                return true;
            }

            case "truffle":
            {
                Floor(v, 0, 15, 17);
                var c = Vg.Col(92, 66, 64);
                GardenPainter.Skin(v, c, 1.7f, new(-15, 4), new(-13.4f, -4), new(-9, -10), new(-3, -11.4f), new(2, -13.6f), new(9, -11), new(13.6f, -5), new(15.6f, 3), new(12, 10.4f), new(4, 13.6f), new(-4, 13), new(-11, 12));

                // Verrugas en relieve, apretadas hacia el borde.
                for (var i = 0; i < 46; i++)
                {
                    var (s, k) = MathF.SinCos(i * 2.39996f);
                    var q = MathF.Sqrt((i + 0.5f) / 46);
                    var (x, y, r) = (k * 13 * q, 1 + (s * 11 * q), 2.1f - (q * 0.8f));
                    v.Circle(x + 0.3f, y + 0.5f, r, Vg.WithAlpha(Vg.Darken(c, 0.6f), 0.8f));
                    v.Circle(x, y, r * 0.88f, Vg.Mix(Vg.Lighten(c, 0.2f), Vg.Darken(c, 0.2f), Math.Clamp(((x * 0.5f) + y + 12) / 26, 0, 1)));
                    v.Circle(x - (r * 0.26f), y - (r * 0.3f), r * 0.34f, Vg.Col(255, 226, 206, (int)(150 * (1 - (q * 0.5f)))));
                }

                // Un corte que enseña el veteado.
                v.Ellipse(6, 5, 6.4f, 5.4f, Vg.Col(176, 138, 112), L, 1);
                for (var i = 0; i < 6; i++)
                {
                    var (s, k) = MathF.SinCos(i * 1.1f);
                    v.Stroke(6 + (k * 1.2f), 5 + s, 6 + (k * 3) - s, 5 + (s * 2.4f) + k, 6 + (k * 5.2f), 5 + (s * 4.4f), Vg.Col(246, 224, 196), 0.6f, 0.1f);
                }

                v.Soft(-6, -6, 7, 4, White, 0.26f);
                return true;
            }

            case "plume":
            {
                var gold = Vg.Col(255, 212, 76);
                v.Soft(0, 0, 18, 18, Vg.Col(255, 232, 140), 0.26f + (0.1f * MathF.Sin(t * 2)));
                var f = v.At(Vector2.Zero, 0.42f);
                for (var side = -1; side <= 1; side += 2)
                    for (var i = 0; i < 15; i++)
                    {
                        // Barbas sueltas, de la base a la punta.
                        var k = i / 14f;
                        var y = 9 - (k * 24);
                        var w = 9.4f * MathF.Pow(MathF.Sin(MathF.PI * (0.16f + (k * 0.8f))), 0.7f);
                        var gap = i is 4 or 9 ? 0.75f : 1;
                        var col = Vg.Mix(side < 0 ? Vg.Lighten(gold, 0.3f) : gold, Vg.Col(238, 146, 54), (1 - k) * 0.55f);
                        f.Stroke(0, y + 2, side * w * 0.6f, y + 0.6f, side * w * gap, y - 4.4f, L, 3.4f, 0.5f);
                        f.Stroke(0, y + 2, side * w * 0.6f, y + 0.6f, side * w * gap, y - 4.4f, col, 2.3f, 0.4f);
                        f.Stroke(side * 0.8f, y + 1.2f, side * w * 0.6f, y - 0.1f, side * w * gap * 0.94f, y - 4.4f, Vg.WithAlpha(Vg.Lighten(gold, 0.75f), 0.7f), 0.5f, 0);
                    }

                f.Stroke(0, 9, -4, 9.4f, -5.4f, 12.4f, Vg.Lighten(gold, 0.6f), 1.1f, 0);
                f.Stroke(0, 10, 3.6f, 10.6f, 4.6f, 13.6f, Vg.Lighten(gold, 0.6f), 1.1f, 0);
                f.Stroke(0, -17, 0.8f, 2, -0.6f, 21, L, 2.6f, 0.3f);
                f.Stroke(0, -17, 0.8f, 2, -0.6f, 21, Vg.Col(255, 246, 214), 1.3f, 0.2f);
                GardenPainter.Glint(v, 11, -11, 2 + (2.4f * GardenPainter.Twinkle(t, 1)), White);
                return true;
            }

            case "wheat" or "rice" or "goldwheat":
            {
                var c = Bloom(id);
                var straw = Vg.Mix(c, Vg.Col(176, 136, 66), 0.3f);
                Floor(v, 0, 18.6f, 9);
                if (id == "goldwheat")
                    v.Soft(0, -8, 20, 20, Vg.Col(255, 230, 120), 0.36f);
                foreach (var i in new[] { -3, 3, -2, 2, -1, 1, 0 })
                {
                    var e = v.At(new Vector2(0, 8.6f), i * 0.2f, 0.92f - (MathF.Abs(i) * 0.03f));
                    e.Stroke(0, 0, 0, 6, -i * 0.4f, 10.6f, L, 2.6f);
                    e.Stroke(0, 0, 0, 6, -i * 0.4f, 10.6f, i % 2 == 0 ? straw : Vg.Darken(straw, 0.12f), 1.4f);
                    Spike(e, c, straw, i * 0.9f, i + 5);
                }

                var band = id switch { "wheat" => Vg.Col(214, 92, 98), "rice" => Vg.Col(96, 156, 220), _ => Vg.Col(170, 116, 214) };
                Round(v, -5.4f, 4.6f, 5.4f, 9.4f, 1.8f, band, L, 1.3f);
                v.Line(-4.4f, 5.8f, 4.4f, 5.8f, Vg.Lighten(band, 0.55f), 0.7f);
                v.Line(-4.4f, 8.2f, 4.4f, 8.2f, Vg.WithAlpha(Vg.Darken(band, 0.4f), 0.7f), 0.6f);
                MogPainter.Ribbon(v, 0, 7, 0.62f, Vg.Lighten(band, 0.1f), L);
                if (id == "goldwheat")
                    GardenPainter.Glint(v, 11, -14, 5 * (0.4f + GardenPainter.Twinkle(t, 1)), Vg.Col(255, 252, 214));
                return true;
            }

            case "corn":
                GardenPainter.Produce(v.At(new Vector2(0, 0), 0.24f, 1.24f), "sun_corn", t);
                return true;
            case "potato":
                GardenPainter.Produce(v.At(new Vector2(-1, -2), 0, 1.24f), "popoto", t);
                return true;

            case "sunflower":
            {
                var c = Bloom(id);
                v.Soft(0, 1, 20, 20, Vg.Col(60, 30, 40), 0.2f);
                foreach (var a in new[] { 2.4f, 3.9f })
                    MogPainter.Leaf(v.At(Vector2.Zero, a), new Vector2(0, -20), 6, Leafy, L);
                for (var ring = 0; ring < 2; ring++)
                    for (var i = 0; i < 14; i++)
                    {
                        // Pétalos en dos coronas, con sus pliegues.
                        var p = v.At(Vector2.Zero, (i + (ring * 0.5f)) * MathF.Tau / 14);
                        var len = ring == 0 ? 19 : 16.6f;
                        var col = Vg.Mix(c, ring == 0 ? Vg.Col(232, 136, 44) : Vg.Col(255, 240, 130), ring == 0 ? 0.35f : (i % 3 * 0.16f));
                        p.Fan(new Vector2(0, -len * 0.7f), Soft(new(-1.4f, -7), new(-3, -len * 0.7f), new(0, -len), new(3, -len * 0.7f), new(1.4f, -7)), col, Vg.Mix(L, Vg.Col(150, 80, 30), 0.35f), 0.95f);
                        p.Stroke(-0.5f, -8, -0.9f, -len * 0.7f, 0, -len * 0.92f, Vg.WithAlpha(Vg.Col(206, 110, 30), 0.75f), 0.5f, 0);
                        p.Stroke(-1.5f, -9, -2, -len * 0.7f, -0.8f, -len * 0.86f, Vg.Col(255, 255, 220, 170), 0.55f, 0);
                    }

                v.Circle(0, 0, 8.8f, Vg.Col(116, 72, 48), L, 1.5f);
                for (var i = 0; i < 90; i++)
                {
                    // Pipas en espiral.
                    var (s, k) = MathF.SinCos(i * 2.39996f);
                    var q = MathF.Sqrt((i + 0.5f) / 90);
                    v.Circle(k * 8 * q, s * 8 * q, 0.62f, q < 0.45f ? Vg.Mix(Vg.Col(176, 190, 84), Vg.Col(206, 150, 70), q * 2) : Vg.Mix(Vg.Col(222, 160, 84), Vg.Col(70, 40, 34), i % 3 * 0.3f));
                }

                v.Soft(-3, -3.4f, 4.4f, 4, Vg.Col(255, 232, 170), 0.4f);
                v.Arc(0, 0, 7.8f, 7.8f, 0.2f, 1.8f, Vg.Col(50, 24, 30, 120), 1.6f);
                return true;
            }

            case "cotton":
            {
                var c = Bloom(id);
                Floor(v, 0, 18, 9);
                v.Stroke(0, 8, 0.6f, 14, -1, 19, L, 3.6f);
                v.Stroke(0, 8, 0.6f, 14, -1, 19, Vg.Col(150, 112, 80), 2);
                foreach (var a in new[] { -2.1f, 2.1f, -1.35f, 1.35f })
                    MogPainter.Leaf(v.At(new Vector2(0, 5), a), new Vector2(0, -15), 5, Vg.Col(164, 122, 84), L);
                Fleece(v.At(new Vector2(0, -3.4f), 0, 0.84f), Vg.Lighten(c, 0.2f));
                foreach (var a in new[] { -0.8f, 0.8f, 0 })
                    MogPainter.Leaf(v.At(new Vector2(0, 14.6f), a), new Vector2(0, -11), 4, Vg.Col(182, 138, 92), L);
                return true;
            }

            case "beet":
            {
                var c = Bloom(id);
                Floor(v, 0, 19.4f, 6);
                var b = v.At(new Vector2(0, 1), 0, 1.18f);
                GardenPainter.TopLeaves(b, 0, -5, 13, Leafy, Vg.Col(232, 90, 130), 5, 0.8f);
                GardenPainter.Skin(b, c, 1.4f, new(-10, 0.6f), new(-7, -4.8f), new(0, -6.6f), new(7, -4.8f), new(10, 0.6f), new(8, 7), new(3, 10.6f), new(1.2f, 13), new(0.4f, 16), new(-1, 13), new(-3, 10.6f), new(-8, 7));
                b.Soft(3, 4, 5.6f, 4.6f, Vg.Lighten(c, 0.4f), 0.5f);
                foreach (var y in new[] { -2.2f, 1.2f, 4.6f, 7.6f })
                {
                    var w = 8.4f - (MathF.Abs(y - 0.6f) * 0.7f);
                    GardenPainter.Crease(b, -w, y - 0.6f, -w * 0.2f, y + 2.4f, w * 0.8f, y + 0.6f, Vg.WithAlpha(Deepen(c, 0.42f), 0.6f), 0.7f);
                }

                GardenPainter.Shine(b, -7.8f, 1, -7.6f, -2.8f, -4, -4.4f, 1.4f, 0.85f);
                return true;
            }

            case "lavender":
            {
                var c = Bloom(id);
                Floor(v, 0, 19, 8);
                foreach (var i in new[] { -3, 3, -2, 2, -1, 1, 0 })
                {
                    var e = v.At(new Vector2(0, 10), i * 0.19f, 0.96f - (MathF.Abs(i) * 0.03f));
                    e.Stroke(0, 0, 0, 6, -i * 0.5f, 10, L, 2.2f);
                    e.Stroke(0, 0, 0, 6, -i * 0.5f, 10, Leafy, 1.1f);
                    e.Stroke(0, 0, i * 0.2f, -10, 0, -28, L, 2.2f, 0.4f);
                    e.Stroke(0, 0, i * 0.2f, -10, 0, -28, Vg.Lighten(Leafy, 0.2f), 1.1f, 0.4f);
                    for (var n = 0; n < 7; n++)
                    {
                        // Florecillas por pisos, más chicas arriba.
                        var (y, r) = (-10.6f - (n * 2.7f), 2 - (n * 0.17f));
                        foreach (var s in new[] { -1f, 1f, 0f })
                        {
                            var col = Vg.Mix(Vg.Darken(c, 0.2f), Vg.Lighten(c, 0.4f), (((n * 3) + i + s + 6) * 0.618f) % 1);
                            e.At(new Vector2(s * r * 1.05f, y - (s == 0 ? 0.7f : 0)), s * 0.6f).Ellipse(0, 0, r * 0.8f, r * 1.08f, col, Vg.Mix(L, Vg.Darken(c, 0.55f), 0.5f), 0.65f);
                            e.Circle((s * r * 1.05f) - 0.3f, y - 0.5f - (s == 0 ? 0.7f : 0), r * 0.22f, Vg.Col(255, 246, 255, 220));
                        }
                    }
                }

                Round(v, -4.6f, 6.4f, 4.6f, 10.4f, 1.6f, Vg.Col(255, 196, 130), L, 1.2f);
                MogPainter.Ribbon(v, 0, 8.6f, 0.76f, Vg.Col(255, 206, 142), L);
                return true;
            }

            case "clover":
            {
                Floor(v, 3, 19, 7);
                v.Soft(0, -2, 18, 18, Vg.Col(200, 255, 160), 0.24f);
                v.Stroke(0, 0, 2, 10, 7, 18, L, 3.8f, 1);
                v.Stroke(0, 0, 2, 10, 7, 18, Vg.Col(96, 164, 84), 2.1f, 1);
                v.Stroke(-0.4f, 1, 1.4f, 10, 6, 17, Vg.Col(190, 232, 150), 0.6f, 0);
                for (var i = 0; i < 4; i++)
                {
                    var f = v.At(new Vector2(0, -2), (i * MathF.PI / 2) + (MathF.PI / 4));
                    var g = Vg.Mix(Vg.Col(96, 186, 86), Vg.Col(150, 218, 110), i is 3 or 0 ? 0.7f : 0.15f);
                    GardenPainter.Skin(f, g, 1.5f, new(0, -1), new(-5.4f, -5.4f), new(-8.4f, -11), new(-6, -16.4f), new(-1.8f, -16.4f), new(0, -13.6f), new(1.8f, -16.4f), new(6, -16.4f), new(8.4f, -11), new(5.4f, -5.4f));
                    f.Stroke(-6, -9.6f, 0, -14.6f, 6, -9.6f, Vg.Col(220, 250, 180, 150), 1.7f, 0);
                    f.Stroke(0, -2, 0.3f, -8, 0, -13, Vg.Col(226, 250, 190), 0.8f, 0);
                    foreach (var s in new[] { -1f, 1f })
                        for (var n = 0; n < 3; n++)
                            f.Stroke(0, -4 - (n * 2.6f), s * 2, -6 - (n * 2.8f), s * (3.8f + (n * 0.6f)), -8.4f - (n * 2.6f), Vg.Col(226, 250, 190, 150), 0.45f, 0);
                }

                GardenPainter.Dew(v, -6, -9, 1.2f);
                GardenPainter.Glint(v, 9, -12, 4 * GardenPainter.Twinkle(t, 0), Vg.Col(255, 250, 200));
                return true;
            }

            case "mooncarrot":
            {
                var c = Bloom(id);
                v.Soft(0, 2, 20, 20, c, 0.34f + (0.1f * MathF.Sin(t * 2.4f)));
                var e = v.At(new Vector2(-1, 0), 0.36f, 1.12f);
                foreach (var k in new[] { -2, 2, -1, 1, 0 })
                    MogPainter.Feather(e, new Vector2(k * 0.5f, -7), new Vector2(k * 4, -19 + (MathF.Abs(k) * 1.8f)), 2.4f, Vg.Mix(Vg.Col(104, 194, 170), Vg.Col(176, 240, 206), (k + 2) / 4f), L, 1, Vg.Col(222, 255, 236));
                GardenPainter.Skin(e, c, 1.5f, new(-7, -5), new(-4, -8), new(4, -8), new(7, -5), new(5.6f, 3), new(2.6f, 11), new(0, 18), new(-2.6f, 11), new(-5.6f, 3));
                e.Soft(2, 2, 4.4f, 8, Vg.Lighten(c, 0.6f), 0.55f);
                foreach (var (x0, y, x1) in new[] { (-6f, -2.6f, -1.6f), (5.8f, 0f, 2.4f), (-4.4f, 5f, -1f), (3.4f, 7.6f, 0.6f), (-2.2f, 11f, 0f) })
                    GardenPainter.Crease(e, x0, y, (x0 + x1) / 2, y + 1.3f, x1, y + 0.4f, Deepen(c, 0.36f), 0.9f);
                GardenPainter.Shine(e, -4.8f, -4.4f, -4.8f, 0, -3.4f, 4.4f, 1.1f, 0.85f);
                e.Circle(0.4f, 0.6f, 3.2f, Vg.Col(255, 246, 196), Vg.Col(214, 176, 90), 0.5f);
                e.Circle(1.7f, 0, 2.6f, Vg.Mix(c, Vg.Lighten(c, 0.3f), 0.5f));
                GardenPainter.Glint(v, 10, -4, 2 + (2 * GardenPainter.Twinkle(t, 2)), White);
                return true;
            }
        }

        return false;
    }
}
