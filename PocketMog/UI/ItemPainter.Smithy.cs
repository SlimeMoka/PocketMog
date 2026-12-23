using System;
using System.Numerics;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Los muebles de forja que vende Mogferro.</summary>
public static partial class ItemPainter
{
    private static bool Smithy(Vg v, string id, float t)
    {
        var steel = Vg.Col(176, 186, 210);
        var iron = Vg.Col(84, 84, 104);
        switch (id)
        {
            case "furn_smith_armor":
            {
                // Una armadura de moogle en su maniquí, con pompón y todo.
                Shadow(v, 0, 0, 30);
                Block(v, -20, -6, 20, 0, 2.4f, Walnut);
                v.Line(0, -6, 0, -24, L, 7);
                v.Line(0, -6, 0, -24, Oak, 4.4f);

                // La capa y las alas de chapa, por detrás.
                v.Fan(new Vector2(0, -32), Soft(new(-15, -50), new(15, -50), new(23, -14), new(9, -10), new(0, -14), new(-9, -10), new(-23, -14)), Vg.Col(186, 62, 76), L, 1.6f);
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                        v.Fan(new Vector2(s * (22 + (i * 2)), -47 + (i * 7)), new Vector2[] { new(s * 15, -46 + (i * 5)), new(s * (33 - (i * 3)), -58 + (i * 11)), new(s * (30 - (i * 3)), -47 + (i * 10)), new(s * 16, -38 + (i * 4)) }, Vg.Lighten(steel, 0.2f - (i * 0.08f)), L, 1.3f);
                }

                // El peto, con su corazón, y los faldones.
                v.Fan(new Vector2(0, -36), Soft(new(-17, -51), new(0, -54), new(17, -51), new(19, -34), new(12, -20), new(-12, -20), new(-19, -34)), steel, L, 1.8f);
                for (var i = -1; i <= 1; i++)
                    v.Poly(new Vector2[] { new((i * 9) - 5, -22), new((i * 9) + 5, -22), new((i * 9) + 4, -11), new(i * 9, -8), new((i * 9) - 4, -11) }, Vg.Darken(steel, 0.08f), L, 1.3f);
                v.Line(-13, -23, 13, -23, Gold, 3.4f);
                v.Curve(-13, -46, -14, -36, -9, -27, Vg.Col(255, 255, 255, 170), 2);
                v.Heart(0, -38, 7.4f, L);
                v.Heart(0, -38, 6, Vg.Col(228, 84, 96));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Ellipse(s * 18, -47, 8, 6.4f, Vg.Lighten(steel, 0.1f), L, 1.5f);
                    v.Arc(s * 18, -47, 5, 4, MathF.PI, MathF.Tau, Gold, 1.6f);
                }

                // El yelmo, con orejitas, y el pompón en su muelle.
                var nod = v.At(new Vector2(0, -54), MathF.Sin(t * 1.1f) * 0.02f);
                foreach (var s in new[] { -1, 1 })
                    nod.Tri(s * 14, -20, s * 5, -30, s * 17, -34, Vg.Darken(steel, 0.05f), L, 1.5f);
                nod.Fan(new Vector2(0, -15), Soft(new(-17, -4), new(-19, -18), new(-9, -31), new(9, -31), new(19, -18), new(17, -4), new(0, 1)), Vg.Lighten(steel, 0.06f), L, 1.8f);
                nod.Fan(new Vector2(0, -12), Soft(new(-12, -16), new(12, -16), new(11, -8), new(0, -4), new(-11, -8)), Vg.Col(44, 36, 58));
                for (var i = -1; i <= 1; i++)
                    nod.Line(i * 6, -17, i * 5.4f, -6, Vg.Darken(steel, 0.2f), 2);
                nod.Curve(-13, -20, -11, -28, -3, -29, Vg.Col(255, 255, 255, 190), 2);
                nod.Line(-16, -17, 16, -17, Gold, 2.4f);
                var pom = new Vector2(8 + (MathF.Sin(t * 1.6f) * 1.6f), -47);
                nod.Curve(0, -31, 1, -41, pom.X, pom.Y, L, 2.2f);
                nod.Circle(pom.X, pom.Y, 6.4f, Vg.Col(236, 90, 98), L, 1.5f);
                nod.Circle(pom.X - 2, pom.Y - 2, 1.9f, Vg.Col(255, 196, 196));
                return true;
            }

            case "furn_smith_sword":
            {
                // La espada clavada en la roca: brilla, pero no sale.
                Shadow(v, 0, 0, 34);
                var hum = 0.5f + (0.14f * MathF.Sin(t * 1.8f));
                v.Soft(0, -44, 26, 46, Vg.Col(140, 214, 255), hum);
                v.Poly(new Vector2[] { new(-5, -18), new(5, -18), new(4.6f, -60), new(-4.6f, -60) }, Vg.Col(214, 226, 244), L, 1.6f);
                v.Line(0, -20, 0, -58, Vg.Col(150, 170, 206), 1.8f);
                for (var i = 0; i < 3; i++)
                {
                    var lit = 0.4f + (0.6f * MathF.Max(0, MathF.Sin((t * 2) - (i * 0.9f))));
                    v.Star(0, -27 - (i * 11), 2.6f, Vg.Col(110, 224, 255, (int)(255 * lit)), t * 0.3f);
                }

                v.Curve(-15, -65, 0, -57, 15, -65, L, 7);
                v.Curve(-15, -65, 0, -57, 15, -65, Gold, 4.4f);
                v.Line(0, -62, 0, -76, L, 6.4f);
                v.Line(0, -62, 0, -76, Vg.Col(150, 64, 84), 4.2f);
                v.Circle(0, -80, 6, Vg.Col(236, 90, 98), L, 1.5f);
                v.Circle(-2, -82, 1.8f, Vg.Col(255, 206, 206));
                var rock = Vg.Col(146, 142, 158);
                v.Fan(new Vector2(0, -9), new Vector2[] { new(-29, 0), new(-26, -11), new(-15, -19), new(-3, -17), new(7, -22), new(20, -15), new(29, 0) }, rock, L, 1.8f);
                v.Poly(new Vector2[] { new(-3, -17), new(7, -22), new(11, -10), new(1, -7) }, Vg.Lighten(rock, 0.16f));
                v.Line(1, -7, 11, -10, Vg.Darken(rock, 0.24f), 1.2f);
                v.Line(-15, -19, -11, -8, Vg.Darken(rock, 0.24f), 1.2f);
                foreach (var (x, r) in new[] { (-22f, 5f), (-15f, 4f), (21f, 5f) })
                    v.Ellipse(x, -2, r, 3, Vg.Col(118, 170, 92), L, 1);
                return true;
            }

            case "furn_smith_brazier":
            {
                // Un brasero de hierro con patas de garra.
                Shadow(v, 0, 0, 27);
                var glow = 0.52f + (0.08f * MathF.Sin(t * 7));
                v.Soft(0, -52, 40, 38, Vg.Col(255, 160, 70), glow);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 11, -30, s * 22, -16, s * 17, 0, L, 6);
                    v.Curve(s * 11, -30, s * 22, -16, s * 17, 0, iron, 3.6f);
                    Knob(v, s * 17, -1.4f, 3, Gold);
                }

                v.Line(0, -28, 0, 0, L, 5.6f);
                v.Line(0, -28, 0, 0, iron, 3.4f);
                v.Ellipse(0, -13, 15, 3.2f, 0, L, 3.6f);
                v.Ellipse(0, -13, 15, 3.2f, 0, Vg.Lighten(iron, 0.16f), 1.8f);
                for (var i = 0; i < 5; i++)
                    Flame(v, -15 + (i * 7.5f), -40, 8, 24 + (i % 2 * 9), t, i * 1.4f);
                for (var i = 0; i < 7; i++)
                    v.Ellipse(-16 + (i * 5.4f), -41 + (i % 2 * 1.6f), 4.4f, 3.2f, i % 2 == 0 ? Vg.Col(255, 142, 62) : Vg.Col(92, 58, 62), L, 0.9f);
                v.Fan(new Vector2(0, -34), Soft(new(-24, -41), new(24, -41), new(19, -29), new(0, -24), new(-19, -29)), iron, L, 1.8f);
                v.Curve(-18, -37, -14, -30, -4, -28, Vg.Lighten(iron, 0.4f), 1.8f);
                Block(v, -26, -44, 26, -39, 2, Vg.Lighten(iron, 0.1f), 1.5f);
                for (var i = -1; i <= 1; i++)
                    v.Heart(i * 12, -33, 3.6f, Vg.Col(255, 170, 80));
                for (var i = 0; i < 5; i++)
                {
                    var f = ((t * 0.5f) + (i / 5f)) % 1;
                    v.Circle(-10 + (i * 5) + (MathF.Sin((f * 8) + i) * 4), -58 - (f * 30), 1.7f * (1 - f), Vg.Col(255, 220, 120, (int)(255 * (1 - f))));
                }

                return true;
            }

            case "furn_smith_shield":
            {
                // El escudo del pueblo sobre dos espadas cruzadas.
                foreach (var s in new[] { -1, 1 })
                {
                    var w = v.At(new Vector2(0, -30), s * 0.72f);
                    w.Line(0, 26, 0, -38, L, 6.4f);
                    w.Line(0, 26, 0, -38, Vg.Col(214, 222, 240), 4);
                    w.Tri(-2, -37, 2, -37, 0, -42, Vg.Col(214, 222, 240), L, 1);
                    w.Line(-7, 22, 7, 22, Gold, 3.4f);
                    w.Line(0, 22, 0, 32, Walnut, 4);
                    Knob(w, 0, 33, 2.6f, Gold);
                }

                var edge = Soft(new(-23, -52), new(0, -58), new(23, -52), new(22, -26), new(0, -4), new(-22, -26));
                v.Fan(new Vector2(0, -32), edge, Gold, L, 1.9f);
                var face = Soft(new(-18, -48), new(0, -53), new(18, -48), new(17, -27), new(0, -10), new(-17, -27));
                v.Fan(new Vector2(0, -32), face, Vg.Col(74, 116, 180), L, 1.3f);
                v.Poly(new Vector2[] { new(0, -53), new(18, -48), new(17, -30), new(0, -30) }, Vg.Col(218, 84, 92));
                v.Poly(new Vector2[] { new(-17, -30), new(0, -30), new(0, -10), new(-15, -25) }, Vg.Col(218, 84, 92));
                v.Circle(0, -31, 9.6f, Gold, L, 1.5f);

                // Una carita de moogle en relieve.
                v.Ellipse(0, -30, 6.4f, 5.4f, Vg.Col(255, 244, 222), L, 1.1f);
                v.Circle(0, -29, 1.7f, Vg.Col(222, 96, 110));
                v.Line(-4, -32, -1.8f, -32, L, 1.1f);
                v.Line(4, -32, 1.8f, -32, L, 1.1f);
                v.Circle(3, -39, 2.4f, Vg.Col(236, 90, 98), L, 0.9f);
                foreach (var (x, y) in new[] { (-17f, -45f), (17f, -45f), (-15f, -25f), (15f, -25f) })
                    Knob(v, x, y, 1.9f, Gold);
                v.Curve(-14, -46, -16, -38, -13, -30, Vg.Col(255, 255, 255, 130), 2);
                var g = MathF.Max(0, MathF.Sin(t * 1.3f));
                v.Star(-12, -48, 4.6f * g, White, t);
                return true;
            }

            case "furn_smith_horseshoe":
            {
                // Una herradura de dodo, enorme, con lazo y campanillas.
                v.Line(0, -62, 0, -54, L, 1.8f);
                Knob(v, 0, -62, 2.6f, Gold);
                var sway = v.At(new Vector2(0, -56), MathF.Sin(t * 0.9f) * 0.03f);
                sway.Arc(0, 24, 17, 20, 2.3f, 7.12f, L, 13);
                sway.Arc(0, 24, 17, 20, 2.3f, 7.12f, Vg.Col(214, 176, 112), 9.6f);
                sway.Arc(-1, 22, 17, 20, 3.3f, 4.9f, Vg.Col(255, 232, 180), 2);
                for (var i = 0; i < 7; i++)
                {
                    var (sn, cs) = MathF.SinCos(2.6f + (i * 0.7f));
                    sway.Circle(cs * 17, 24 + (sn * 20), 1.8f, Vg.Col(110, 76, 58));
                }

                foreach (var s in new[] { -1, 1 })
                {
                    sway.Fan(new Vector2(s * 6, 3), Soft(new(0, 3), new(s * 6, -4), new(s * 14, -5), new(s * 13, 5), new(s * 6, 7)), Vg.Col(214, 72, 92), L, 1.4f);
                    sway.Poly(new Vector2[] { new(s * 1, 5), new(s * 5, 6), new(s * 9, 18), new(s * 5, 16), new(s * 2, 19) }, Vg.Col(190, 56, 78), L, 1.2f);
                }

                sway.Circle(0, 3, 3.6f, Vg.Col(236, 104, 118), L, 1.2f);
                foreach (var s in new[] { -1, 1 })
                {
                    var bell = sway.At(new Vector2(s * 13, 40), MathF.Sin((t * 2.4f) + s) * 0.16f);
                    bell.Line(0, 0, 0, 5, L, 1.4f);
                    bell.Fan(new Vector2(0, 9), Soft(new(-2, 4), new(2, 4), new(4.6f, 12), new(-4.6f, 12)), Gold, L, 1.2f);
                    bell.Circle(0, 13, 1.5f, L);
                }

                return true;
            }

            case "furn_smith_lamp":
            {
                // Una corona de hierro con seis velas, colgada de cadenas.
                var p = v.At(Vector2.Zero, MathF.Sin(t * 0.8f) * 0.025f);
                p.Soft(0, 34, 52, 30, Vg.Col(255, 206, 120), 0.4f + (0.05f * MathF.Sin(t * 5)));
                for (var i = 0; i < 3; i++)
                    p.Ellipse(0, 2 + (i * 5), 1.8f, 3, 0, iron, 1.7f);
                Knob(p, 0, 17, 3.4f, Gold);
                foreach (var x in new[] { -28f, -10f, 10f, 28f })
                    p.Line(0, 17, x, 40, Vg.Col(70, 68, 88), 1.9f);
                foreach (var (x, y) in new[] { (-19f, 35f), (0f, 34f), (19f, 35f) })
                    Candle(p, x, y, 2.6f, 9, t, x);
                p.Ellipse(0, 41, 34, 8, 0, L, 7.4f);
                p.Ellipse(0, 41, 34, 8, 0, iron, 4.6f);
                p.Arc(0, 40, 34, 8, 0.4f, 2.7f, Vg.Lighten(iron, 0.4f), 1.2f);
                foreach (var (x, y) in new[] { (-31f, 42f), (-11f, 48f), (11f, 48f), (31f, 42f) })
                {
                    Block(p, x - 5, y - 5, x + 5, y - 2, 1.2f, Gold, 1.1f);
                    Candle(p, x, y - 5, 3, 11, t, x);
                    p.Line(x, y + 1, x, y + 6, L, 1.6f);
                    p.Heart(x, y + 9, 3.4f, Vg.Col(226, 86, 96));
                }

                return true;
            }
        }

        return false;
    }
}
