using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;
using static PocketMog.UI.GardenPainter;

namespace PocketMog.UI;

/// <summary>Los platos cocinados: cada receta tiene su vajilla, sus ingredientes y su presentación.</summary>
public static partial class ItemPainter
{
    private static void Dish(Vg v, RecipeDef r, float time)
    {
        switch (r.Id)
        {
            case "veggie_soup":
            {
                var soup = Vg.Col(250, 184, 92);
                Basin(v, -2.4f, 15.4f, 13.4f, Vg.Col(255, 238, 212), soup);
                Coin(v, -9.6f, -3.4f, 3, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.66f);
                Chunk(v, -4.6f, -5, 3, Vg.Col(250, 218, 130), 0.1f);
                Greens(v, 9, -4.6f, 3.6f, Vg.Col(98, 176, 78));
                Coin(v, 4.2f, -5, 3.3f, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.7f);
                Chunk(v, 0.6f, -2.4f, 2.7f, Vg.Col(250, 218, 130), -0.2f);
                Coin(v, -5.6f, -1.2f, 2.9f, Vg.Col(108, 178, 82), Vg.Col(226, 246, 184), 0.66f, true);
                Broth(v, -2.4f, 15.4f, soup);
                foreach (var (x, y) in new[] { (-9.8f, -0.4f), (-1.6f, 0.9f), (3.4f, 0.2f), (7f, -0.8f), (9.6f, -1.6f), (0.8f, -6.4f) })
                    Berry(v, x, y, 0.95f, Vg.Col(120, 196, 76));
                Leaf(v, 3.4f, -1, 5.2f, -0.5f, Herb);

                // Cenefa pintada: zanahorias y hojitas.
                v.Stroke(-13.4f, 3.4f, 0, 8.6f, 13.4f, 3.4f, Vg.Col(232, 128, 70), 0.8f, 0.4f);
                for (var i = -2; i <= 2; i++)
                {
                    var c = v.At(new Vector2(i * 4.4f, 8 - (MathF.Abs(i) * 0.9f)), i * -0.2f, 0.9f);
                    if (i % 2 != 0)
                    {
                        Sprig(c, -1.6f, 0.4f, 3.6f, -0.3f, Vg.Col(96, 164, 84));
                        continue;
                    }

                    Sprig(c, 0, -1, 2, -2, Vg.Col(96, 164, 84));
                    Sprig(c, 0, -1, 2, -1.1f, Vg.Col(96, 164, 84));
                    Skin(c, Vg.Col(248, 138, 56), 0.5f, new(-1.2f, -1), new(0, -1.5f), new(1.2f, -1), new(0.6f, 1), new(0, 2.6f), new(-0.6f, 1));
                }

                Steam(v, -1, -9, time);
                break;
            }

            case "tomato_salad":
            {
                Dishware(v, 5.6f, 16.2f, China, Vg.Col(120, 176, 90));
                for (var i = 0; i < 6; i++)
                    Ruffle(v, new Vector2(0, 4.6f), new Vector2(MathF.Cos((i * 1.05f) + 0.3f) * 12, 4.4f + (MathF.Sin((i * 1.05f) + 0.3f) * 5)), 2.8f, i % 2 == 0 ? Vg.Col(104, 178, 74) : Vg.Col(136, 200, 92), i);
                for (var i = 0; i < 8; i++)
                {
                    var (s, c) = MathF.SinCos(3.6f + (i * 0.79f));
                    Slice(v, c * 7.8f, 3.6f + (s * 3.4f), 3.7f, 0.7f, i % 2 == 0 ? Red : Vg.Col(246, 92, 62));
                }

                // Bolitas de queso con aceite y un tomate enano partido.
                foreach (var (x, y, r1) in new[] { (-3.4f, 0.8f, 2.5f), (3.6f, 1.4f, 2.6f), (0.4f, 4.2f, 2.3f) })
                {
                    Under(v, x, y, r1, r1 * 0.9f);
                    v.Ellipse(x, y, r1, r1 * 0.92f, Vg.Col(255, 252, 242), Vg.Mix(L, Vg.Col(170, 140, 120), 0.5f), 0.7f);
                    Wet(v, x - (r1 * 0.36f), y - (r1 * 0.4f), r1 * 0.24f, r1 * 0.14f, -0.5f);
                }

                Slice(v, 0.4f, -1.4f, 3.6f, 0.76f, Red);
                Leaf(v, 0, -2.4f, 6.6f, -0.9f, Vg.Col(82, 168, 74));
                Leaf(v, 0, -2.4f, 6, -2.3f, Vg.Col(110, 188, 84));
                Leaf(v, 0, -2.2f, 5, -1.6f, Vg.Col(136, 206, 96));
                foreach (var (x, y) in new[] { (-10f, 7.4f), (-6.4f, 9f), (9.6f, 7.6f), (5.4f, 9.4f), (11.6f, 4.6f) })
                    v.Ellipse(x, y, 0.8f, 0.5f, Vg.Col(240, 204, 72, 220), Vg.Col(196, 150, 40), 0.3f);
                Specks(v, 0, 2.6f, 9.4f, 4.6f, 18, Vg.Col(54, 40, 44, 230), 0.24f, 3);
                break;
            }

            case "farm_stew":
            {
                var pot = Vg.Col(184, 98, 66);
                var soup = Vg.Col(178, 96, 50);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Arc(s * 14, 1.6f, 3, 2.6f, 0, MathF.Tau, Vg.Mix(L, pot, 0.2f), 3);
                    v.Arc(s * 14, 1.6f, 3, 2.6f, 0, MathF.Tau, Vg.Darken(pot, 0.1f), 1.9f);
                    v.Arc((s * 14) - 0.2f, 1.2f, 3, 2.6f, 3.4f, 5, Vg.Lighten(pot, 0.5f), 0.5f);
                }

                Basin(v, -2.4f, 14.6f, 14.4f, pot, soup);
                Greens(v, -9, -3.8f, 3.4f, Vg.Col(136, 196, 92));
                Chunk(v, -3.4f, -5.4f, 3.2f, Vg.Col(246, 208, 118), 0.1f);
                Chunk(v, 4, -5.6f, 3.1f, Vg.Col(140, 74, 48), -0.1f);
                Coin(v, 9, -3.4f, 3, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.68f);
                Chunk(v, 0.6f, -2.8f, 2.9f, Vg.Col(152, 82, 52), 0.2f);
                Chunk(v, 6, -1.8f, 2.6f, Vg.Col(206, 96, 168), -0.2f);
                Coin(v, -6.4f, -1.6f, 2.8f, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.68f);
                Broth(v, -2.4f, 14.6f, soup);
                foreach (var (x, y) in new[] { (-3f, 0.4f), (2.8f, 0.8f), (9f, -0.9f), (-9.8f, -0.8f) })
                    Berry(v, x, y, 0.9f, Vg.Col(126, 192, 80));
                Leaf(v, -1.4f, -3, 5.4f, -0.9f, Herb);
                Specks(v, 0, -1.6f, 10, 2.6f, 16, Vg.Col(96, 146, 60), 0.26f, 5);

                // Barro: dos filetes y una greca de puntos.
                v.Stroke(-13, 3.6f, 0, 9.2f, 13, 3.6f, Vg.Lighten(pot, 0.45f), 0.9f, 0.4f);
                v.Stroke(-10.4f, 7.6f, 0, 12.4f, 10.4f, 7.6f, Vg.Darken(pot, 0.34f), 0.7f, 0.4f);
                for (var i = -3; i <= 3; i++)
                    v.Ellipse(i * 3.1f, 8.2f - (MathF.Abs(i) * MathF.Abs(i) * 0.24f), 0.75f, 0.85f, Vg.Lighten(pot, 0.62f), Clear(Vg.Darken(pot, 0.4f), 0.7f), 0.3f);
                Steam(v, 0, -9, time);
                break;
            }

            case "fruit_tart":
            {
                var crust = Vg.Col(230, 164, 86);
                Dishware(v, 7.8f, 16, China, Vg.Col(250, 160, 184));

                // La masa, rizada por todo el borde.
                v.Ellipse(0, 6.6f, 12.4f, 5.2f, Vg.Darken(crust, 0.3f), L, 1.2f);
                for (var i = 0; i < 28; i++)
                {
                    var a = i * MathF.Tau / 28;
                    var (s, c) = MathF.SinCos(a);
                    if (s < -0.1f)
                        continue;
                    v.Stroke(c * 12.6f, 3.4f + (s * 5), c * 12.4f, 5.6f + (s * 5), c * 11.6f, 7 + (s * 4.6f), Clear(Vg.Darken(crust, 0.4f), 0.8f), 0.6f);
                }

                for (var i = 0; i < 24; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 24) - (MathF.PI / 2));
                    v.Ellipse(c * 12.4f, 3 + (s * 5.4f), 1.95f, 1.5f, Vg.Mix(crust, Vg.Col(196, 118, 52), Rnd(i, 81) * 0.4f), Vg.Mix(L, crust, 0.34f), 0.55f);
                    v.Ellipse((c * 12.4f) - 0.4f, 2.6f + (s * 5.4f), 0.7f, 0.4f, Clear(Vg.Lighten(crust, 0.7f), 0.9f));
                }

                v.Ellipse(0, 3, 11, 4.7f, Vg.Col(255, 226, 132), Clear(Vg.Darken(crust, 0.34f), 0.9f), 0.7f);
                v.Arc(0, 3, 10.3f, 4.2f, 3.4f, 5.9f, Clear(Vg.Darken(crust, 0.4f), 0.4f), 0.8f);
                for (var i = 0; i < 9; i++)
                {
                    // Gajos de manzana en abanico, con su piel roja.
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 9) + 0.4f);
                    var p = v.At(new Vector2(c * 7.6f, 2.8f + (s * 2.9f)), MathF.Atan2(s * 0.6f, c) + 1.3f);
                    p.Ellipse(0, 0, 3.1f, 1.4f, Vg.Col(255, 246, 210), Vg.Col(206, 150, 80), 0.5f);
                    p.Curve(-2.9f, -0.4f, 0, -1.9f, 2.9f, -0.4f, Red, 0.8f);
                    p.Stroke(-1.8f, 0.1f, 0, 0.6f, 1.8f, 0.1f, Vg.Col(236, 206, 140), 0.3f);
                }

                foreach (var (x, y, c) in new[] { (-8.4f, 0.4f, 1), (8.6f, 0.6f, 0), (-6f, 5.4f, 0), (6.6f, 5.2f, 1), (0.4f, 6.4f, 1) })
                    Berry(v, x, y, 1.45f, c == 0 ? Vg.Col(84, 92, 196) : Vg.Col(178, 40, 96));
                foreach (var (x, y, r1) in new[] { (0f, -3.6f, 3.3f), (-3.8f, -0.6f, 3.2f), (3.9f, -0.4f, 3.2f), (0.1f, 1.8f, 3.4f) })
                    Strawberry(v, x, y, r1);
                Wheel(v, 7.6f, -2.8f, 2.7f, Vg.Col(255, 208, 50), Vg.Col(255, 238, 120), 0.2f, 0.84f);
                Leaf(v, -5.6f, -3.4f, 4.6f, -2.3f, Herb);
                Leaf(v, -5.4f, -3.4f, 4, -1.4f, Vg.Lighten(Herb, 0.16f));

                // Azúcar glas.
                Specks(v, 0, 1.6f, 11.6f, 5, 24, Clear(White, 0.9f), 0.26f, 9);
                break;
            }

            case "orange_juice":
            {
                Straw(v, -0.6f, 9, -5.4f, -15.4f, Vg.Col(246, 92, 116));
                Glass(v, 8.8f, 6.4f, -8, 14, -5.6f, Vg.Col(255, 178, 48), Vg.Col(255, 118, 26), time);
                Ice(v, -2.6f, -4, 2.7f, 0.3f);
                Ice(v, 3, -3.4f, 2.6f, -0.4f);
                Ice(v, -0.6f, 0.4f, 2.4f, 0.12f);
                Wheel(v, 2.6f, 6.4f, 3.2f, Vg.Col(255, 150, 34), Vg.Col(255, 196, 84), 0.5f, 0.92f);
                GlassFront(v, 8.8f, 6.4f, -8, 14);
                Leaf(v, 3.4f, -11.6f, 5.6f, -2.1f, Herb);
                Wheel(v, 7.8f, -9.6f, 5.6f, Vg.Col(255, 146, 28), Vg.Col(255, 190, 76), 0.2f);
                Leaf(v, 4, -11, 4.6f, -1.3f, Vg.Lighten(Herb, 0.16f));
                break;
            }

            case "fish_skewers":
                v.Ellipse(0, 11, 15.4f, 4.4f, Vg.Darken(Oak, 0.3f), L, 1.2f);
                v.Ellipse(0, 10, 15.2f, 4.4f, Oak);
                v.Ellipse(0, 10, 13.4f, 3.5f, 0, Clear(Vg.Darken(Oak, 0.3f), 0.6f), 0.5f);
                v.Ellipse(-1, 10, 8.4f, 2, 0, Clear(Vg.Darken(Oak, 0.3f), 0.45f), 0.4f);
                v.Arc(0, 10, 14.6f, 4, 3.5f, 4.6f, Clear(Vg.Lighten(Oak, 0.7f), 0.9f), 0.6f);
                for (var i = 0; i < 3; i++)
                    Ruffle(v, new Vector2(-4 + (i * 3), 10.4f), new Vector2(-11.4f + (i * 10), 9.4f + (i % 2 * 2)), 2.6f, i % 2 == 0 ? Herb : Vg.Col(130, 200, 90), i);
                for (var i = 0; i < 2; i++)
                {
                    var e = v.At(new Vector2(i == 0 ? -4.6f : 5.2f, i == 0 ? 1.4f : -0.6f), -1.04f);
                    e.Line(-15, 0, 16.6f, 0, Vg.Mix(L, Oak, 0.2f), 2);
                    e.Line(-15, 0, 16.6f, 0, Vg.Col(236, 196, 136), 1.2f);
                    Coin(e, 14.4f, 0, 2.5f, Vg.Col(98, 170, 74), Vg.Col(218, 242, 174), 1, true);
                    Cooked(e.At(new Vector2(3, 0), 0, 0.62f), i == 0 ? Vg.Col(240, 152, 88) : Vg.Col(140, 176, 210), true);
                    Berry(e, -8.6f, 0, 2.6f, Red);
                    Coin(e, -12.6f, 0, 2, Vg.Col(255, 196, 60), Vg.Col(255, 230, 130), 1);
                }

                Wheel(v, 11, 9, 3.6f, Vg.Col(255, 208, 50), Vg.Col(255, 238, 120), 0, 0.72f);
                Specks(v, 2, 11, 9, 1.8f, 12, Vg.Col(92, 142, 58), 0.3f, 2);
                Steam(v, -2, -11, time);
                break;

            case "kupo_rolls":
            {
                // Tabla con rollitos; el del centro lleva orejas y pompón.
                Table(v, 0, 14.4f, 14, 2);
                foreach (var x in new[] { -11, 11 })
                    Block(v, x - 2, 11, x + 2, 14.4f, 0.8f, Vg.Darken(Oak, 0.24f), 1.1f, false);
                Wood(v, -15.8f, 7.4f, 15.8f, 11.8f, Oak, 1.6f);
                var nori = Vg.Col(44, 84, 66);
                void Roll(float x, float y, float k)
                {
                    Under(v, x, y + (k * 0.6f), k, k * 0.6f, 0.4f);
                    v.Circle(x + 0.5f, y + 0.5f, k, Vg.Darken(nori, 0.3f), L, 1.1f);
                    v.Circle(x, y, k * 0.97f, nori);
                    v.Arc(x, y, k * 0.92f, k * 0.92f, 3.3f, 4.8f, Clear(Vg.Lighten(nori, 0.5f), 0.9f), 0.5f);
                    var f = v;
                    f.Flat = true;
                    f.Circle(x, y, k * 0.84f, Vg.Col(255, 254, 250));

                    // Cada grano, con su sombra.
                    for (var i = 0; i < 26; i++)
                    {
                        var r1 = k * (i < 16 ? 0.72f : 0.54f);
                        var a = i < 16 ? i * MathF.Tau / 16 : (i * MathF.Tau / 10) + 0.3f;
                        var (s, c) = MathF.SinCos(a);
                        var g = v.At(new Vector2(x + (c * r1), y + (s * r1)), a + 0.9f + (Rnd(i, 91) * 1.2f));
                        g.Ellipse(0.1f, 0.16f, k * 0.12f, k * 0.075f, Vg.Col(206, 208, 222));
                        g.Ellipse(0, 0, k * 0.115f, k * 0.068f, White);
                    }
                }

                foreach (var x in new[] { -9.6f, 9.6f })
                {
                    Roll(x, 1.6f, 5.8f);
                    Skin(v, Vg.Col(255, 130, 96), 0.7f, new(x - 2.6f, 2.4f), new(x - 1.6f, -0.6f), new(x + 1.2f, -1), new(x + 1.6f, 1.6f), new(x - 0.4f, 3.2f));
                    v.Stroke(x - 2, 1.8f, x - 0.8f, 0.8f, x + 0.8f, -0.6f, Vg.Col(255, 214, 196), 0.45f);
                    v.Stroke(x - 1.4f, 2.7f, x, 1.8f, x + 1.4f, 0.6f, Vg.Col(255, 214, 196), 0.45f);
                    Coin(v, x + 1.6f, 3.4f, 1.6f, Vg.Col(98, 170, 74), Vg.Col(218, 242, 174), 0.9f, true);
                }

                foreach (var s in new[] { -1, 1 })
                {
                    v.Tri(s * 5.8f, -2.4f, s * 1.8f, -5.6f, s * 6, -9.8f, nori, L, 1.1f);
                    v.Tri(s * 5, -4, s * 3.2f, -5.4f, s * 5.4f, -7.8f, Vg.Col(255, 170, 180));
                }

                v.Curve(0, -6, 0.4f, -8.6f, 1.6f, -10, Vg.Mix(L, nori, 0.3f), 1.2f);
                Roll(0, 0, 7);
                v.Ellipse(0, 0.6f, 4.6f, 3.6f, Vg.Col(255, 254, 250));
                Berry(v, 2, -12, 2.8f, Red);
                v.Arc(-2.2f, -0.4f, 1.2f, 1.1f, MathF.PI + 0.3f, MathF.Tau - 0.3f, L, 0.9f);
                v.Arc(2.2f, -0.4f, 1.2f, 1.1f, MathF.PI + 0.3f, MathF.Tau - 0.3f, L, 0.9f);
                v.Ellipse(0, 1, 1.1f, 0.8f, Red);
                v.Arc(0, 1.9f, 1.2f, 0.9f, 0.3f, 2.8f, L, 0.8f);
                foreach (var s in new[] { -1, 1 })
                    v.Soft(s * 3.6f, 1.6f, 1.3f, 0.9f, Vg.Col(255, 130, 150), 0.8f);
                Chopsticks(v, 15, -15, 4.6f, -8.6f, Vg.Col(206, 70, 70));

                // Jengibre y wasabi.
                v.Ellipse(-14, 6.4f, 1.7f, 1.1f, Vg.Col(255, 178, 186), L, 0.6f);
                v.Arc(-14, 6.4f, 1, 0.6f, 3, 6, White, 0.4f);
                v.Ellipse(14.2f, 6.2f, 1.5f, 1.3f, Vg.Col(158, 208, 96), L, 0.6f);
                break;
            }

            case "lake_soup":
            {
                var bowl = Vg.Col(78, 138, 210);
                var soup = Vg.Col(255, 236, 196);
                var fin = Vg.Col(112, 176, 210);
                Basin(v, -2, 15.4f, 13.6f, bowl, soup);

                // La cola a un lado y la cabeza al otro.
                Skin(v, fin, 1.1f, new(7, -0.6f), new(8, -6), new(5.6f, -12.8f), new(10, -10.4f), new(14.8f, -12), new(12, -5.6f), new(11.4f, -0.6f));
                for (var i = -2; i <= 2; i++)
                    v.Stroke(9.4f, -3.4f, 9.6f + (i * 0.8f), -7, 10 + (i * 1.9f), -10.8f + (MathF.Abs(i) < 1 ? 1.4f : 0), Clear(Vg.Darken(fin, 0.4f), 0.7f), 0.5f);
                Skin(v, fin, 1.2f, new(-13, -0.6f), new(-12.6f, -6), new(-8.4f, -10.4f), new(-3.4f, -7), new(-2.4f, -0.6f));
                v.Stroke(-4.6f, -7.4f, -6.4f, -4, -4.6f, -0.8f, Clear(Vg.Darken(fin, 0.45f), 0.8f), 0.7f);
                for (var i = 0; i < 4; i++)
                    v.Arc(-3.9f + ((i % 2) * 0.6f), -5.6f + (i * 1.3f), 0.8f, 0.7f, -1.2f, 1.2f, Clear(Vg.Darken(fin, 0.35f), 0.7f), 0.4f);
                v.Circle(-8.4f, -5.4f, 1.8f, White, L, 0.8f);
                v.Circle(-8.4f, -5.4f, 1, Vg.Col(44, 42, 60));
                v.Circle(-8.9f, -5.9f, 0.36f, White);
                v.Arc(-9, -2.6f, 1.5f, 1, 0.2f, 2.9f, L, 0.8f);
                Shine(v, -12, -5, -11.4f, -8, -8.8f, -9.4f, 0.7f);
                Chunk(v, 0.2f, -4.6f, 2.9f, Vg.Col(250, 210, 112), 0.1f);
                Coin(v, 4.6f, -4, 2.8f, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.7f);
                Chunk(v, 3, -1.4f, 2.4f, Vg.Col(250, 210, 112), -0.2f);
                Broth(v, -2, 15.4f, soup);
                Specks(v, 0, 0, 10, 2.4f, 15, Vg.Col(86, 164, 74), 0.42f, 4);
                Leaf(v, -1.6f, -1.4f, 4.6f, -0.7f, Herb);

                // Olas pintadas a pincel.
                for (var row = 0; row < 2; row++)
                {
                    for (var i = -3; i <= 3; i++)
                    {
                        var (x, y) = ((i * 3.7f) + (row * 1.8f), 6.8f + (row * 2.6f) - (MathF.Abs(i + (row * 0.5f)) * MathF.Abs(i + (row * 0.5f)) * 0.26f));
                        if (MathF.Abs(x) > 11.4f - (row * 2.4f))
                            continue;
                        v.Arc(x, y, 1.9f, 1.6f, 3.3f, 6.1f, Vg.Lighten(bowl, 0.72f), 0.6f);
                        v.Arc(x, y, 1.1f, 0.9f, 3.3f, 6.1f, Vg.Lighten(bowl, 0.5f), 0.45f);
                    }
                }

                Steam(v, 1, -10, time);
                break;
            }

            case "lemon_trout":
                Dishware(v, 5.4f, 16.4f, China, Vg.Col(246, 194, 56));
                for (var i = 0; i < 6; i++)
                    Ruffle(v, new Vector2(-7 + (i * 2.8f), 6.6f), new Vector2(-12 + (i * 4.8f), i % 2 == 0 ? 10 : 1.4f), 2.2f, i % 2 == 0 ? Vg.Col(98, 174, 76) : Vg.Col(130, 198, 92), i);
                Under(v, 0, 5.4f, 13, 3, 0.4f);
                Cooked(v.At(new Vector2(-0.4f, 1.8f), -0.08f, 1.02f), Vg.Col(248, 158, 108), false);
                for (var i = 0; i < 4; i++)
                    Wheel(v, -5.4f + (i * 3.8f), 0.8f - (i * 0.34f), 2.8f, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), i * 0.7f, 0.88f);
                Leaf(v, -4.6f, -2.2f, 4.4f, -0.7f, Herb);
                Leaf(v, 2, -2.8f, 4, -0.4f, Vg.Lighten(Herb, 0.14f));
                foreach (var (x, y) in new[] { (-9f, 7f), (-3.4f, 8.6f), (4f, 8.4f) })
                    Berry(v, x, y, 1.1f, Vg.Col(222, 58, 60));

                // Gajo para exprimir.
                Skin(v, Vg.Col(255, 206, 50), 0.9f, new(6.4f, 9.4f), new(8.4f, 6.8f), new(12, 5.8f), new(13.4f, 7.4f), new(11.4f, 9.8f), new(8.6f, 10.6f));
                v.Poly(new Vector2[] { new(7.4f, 9), new(9, 7.4f), new(12, 6.7f), new(12.3f, 7.4f), new(10, 8.7f) }, Vg.Col(255, 244, 156));
                foreach (var k in new[] { 0.3f, 0.6f })
                    v.Line(7.6f + (k * 1.4f), 9 - (k * 1.6f), 9 + (k * 2.6f), 8.9f - (k * 1.2f), White, 0.35f);
                Specks(v, 0, 2, 11, 3, 14, Vg.Col(70, 120, 54), 0.28f, 6);
                Glint(v, -10, -7.4f, 1.2f + (Twinkle(time, 0) * 1.4f), Vg.Col(255, 246, 170));
                Steam(v, 1, -7, time);
                break;

            case "salmon_pie":
            {
                // Empanada con forma de pez y un trozo cortado que enseña el relleno.
                var crust = Vg.Col(232, 164, 82);
                var dark = Vg.Col(158, 88, 38);
                Table(v, 0, 13, 15, 2.2f);
                Wood(v, -16, 8, 16, 12.6f, Oak, 1.6f);
                Under(v, 0, 8, 13, 1.8f, 0.45f);
                Skin(v, Vg.Darken(crust, 0.08f), 1.3f, new(8, 0.6f), new(11.4f, -6), new(16, -8.4f), new(14.6f, -0.4f), new(16, 7.4f), new(11, 5.4f));
                foreach (var (y0, y1) in new[] { (-0.4f, -6), (0.2f, -3), (0.6f, 0), (1.2f, 3), (2f, 5.6f) })
                    v.Stroke(10, y0, 12, (y0 + y1) / 2, 14.8f, y1, Clear(dark, 0.7f), 0.7f);
                Skin(v, crust, 1.4f, new(-15.4f, 1), new(-12, -6), new(-5, -9.6f), new(3, -8.2f), new(9.4f, -1.6f), new(9.4f, 3), new(4, 7.8f), new(-6, 8.8f), new(-13, 6.4f));

                // Tostado por arriba y por los bordes.
                v.Stroke(-12, -5, -4, -10.6f, 5, -6.4f, Clear(dark, 0.4f), 2.6f, 0.2f);
                v.Stroke(-12, 6, -3, 9.6f, 5, 6.4f, Clear(dark, 0.34f), 2, 0.2f);
                v.Stroke(-9.4f, -7, -6.4f, 0, -9, 7.2f, Clear(dark, 0.95f), 1);
                v.Stroke(-10.1f, -6.6f, -7.2f, 0, -9.7f, 6.8f, Clear(Vg.Lighten(crust, 0.6f), 0.8f), 0.6f);
                for (var row = 0; row < 4; row++)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var (x, y) = (-4.6f + (i * 3.1f) + ((row % 2) * 1.5f), -5 + (row * 3));
                        if (x > 6.4f || (x > 1.4f && y > 0.4f))
                            continue;
                        v.Arc(x, y, 1.8f, 1.7f, 0.2f, 2.94f, Clear(dark, 0.85f), 0.75f);
                        v.Arc(x, y - 0.6f, 1.5f, 1.4f, 0.5f, 2.6f, Clear(Vg.Lighten(crust, 0.65f), 0.8f), 0.45f);
                    }
                }

                // Repulgue por la barriga.
                for (var i = 0; i < 9; i++)
                    v.Stroke(-11 + (i * 1.5f), 7.4f + (MathF.Sin(i * 0.4f) * 0.8f), -10.6f + (i * 1.5f), 6.4f + (MathF.Sin(i * 0.4f) * 0.8f), -9.8f + (i * 1.5f), 6.2f + (MathF.Sin(i * 0.4f) * 0.8f), Clear(dark, 0.8f), 0.6f);
                v.Circle(-11.6f, -1, 1.7f, Vg.Col(56, 36, 34), L, 0.7f);
                v.Circle(-12.1f, -1.5f, 0.55f, White);
                v.Stroke(-14.8f, 3, -13, 4.6f, -11.2f, 3.6f, Clear(dark, 0.95f), 0.9f);
                Shine(v, -12.6f, -4, -7.4f, -8.6f, -0.4f, -8, 0.9f, 0.75f);
                for (var i = 0; i < 9; i++)
                    v.At(new Vector2(-6 + (Rnd(i, 95) * 10), -7 + (Rnd(i, 96) * 4)), Rnd(i, 97) * 3).Ellipse(0, 0, 0.55f, 0.28f, Vg.Col(255, 244, 214), Clear(dark, 0.6f), 0.2f);

                // El corte: salmón, crema y eneldo.
                Skin(v, Vg.Darken(crust, 0.2f), 1, new(2, 1.4f), new(7.4f, 0), new(10.2f, 2.6f), new(7.4f, 7.6f), new(2, 8));
                Skin(v, Vg.Col(255, 240, 214), 0, new(2.8f, 2.2f), new(7.2f, 1), new(9.2f, 2.8f), new(6.8f, 6.8f), new(2.8f, 7));
                Skin(v, Vg.Col(255, 126, 92), 0.6f, new(3, 3.4f), new(6.8f, 2.2f), new(8.4f, 3.2f), new(6.4f, 5.8f), new(3, 6));
                foreach (var k in new[] { 0f, 1.1f })
                    v.Stroke(3.4f, 4.4f + k, 5.6f, 4.2f + k, 7.6f - k, 3 + k, Vg.Col(255, 210, 190), 0.4f);
                Specks(v, 5.4f, 4.2f, 2.8f, 2, 7, Vg.Col(82, 152, 66), 0.36f, 7);
                Ruffle(v, new Vector2(-12, 10.6f), new Vector2(-15.4f, 6.6f), 1.8f, Herb, 1);
                Ruffle(v, new Vector2(-12, 10.6f), new Vector2(-11, 6), 1.8f, Vg.Lighten(Herb, 0.18f), 2);
                Steam(v, -2, -11, time);
                break;
            }

            case "captain_stew":
            {
                var copper = Vg.Col(222, 126, 76);
                var soup = Vg.Col(232, 84, 48);
                var crab = Vg.Col(240, 84, 60);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Arc(s * 14.2f, 2, 2.8f, 2.4f, 0, MathF.Tau, Vg.Mix(L, Gold, 0.2f), 3);
                    v.Arc(s * 14.2f, 2, 2.8f, 2.4f, 0, MathF.Tau, Gold, 1.8f);
                    v.Arc(s * 14.2f, 1.7f, 2.8f, 2.4f, 3.4f, 5, White, 0.5f);
                }

                Basin(v, -2, 14.6f, 14.2f, copper, soup);
                foreach (var s in new[] { -1, 1 })
                {
                    // Pinzas del cangrejo.
                    var c = v.At(new Vector2(s * 7, -5.4f), s * 0.3f);
                    c.Line(0, 5.4f, 0, 0, Vg.Mix(L, crab, 0.2f), 3.8f);
                    c.Line(0, 5.4f, 0, 0, crab, 2.6f);
                    c.Line(-1, 3, 1, 3, Vg.Darken(crab, 0.4f), 0.5f);
                    Skin(c, crab, 1.1f, new(-3.6f, 0), new(-4.4f, -5), new(-1.4f, -10), new(-0.6f, -5), new(0.4f, -4.4f), new(2.8f, -8.4f), new(4.4f, -3.8f), new(3, 0.6f), new(0, 1.8f));
                    c.Stroke(-3, -1, -3.4f, -5, -1.8f, -7.6f, Clear(White, 0.8f), 0.7f);
                    c.Soft(1, -1, 2, 1.6f, Vg.Col(255, 220, 180), 0.5f);
                    foreach (var (x, y) in new[] { (-1.8f, -2.4f), (-2.2f, -4.4f), (1.8f, -2.6f), (0f, -0.6f), (2.6f, -4.4f) })
                        c.Circle(x, y, 0.3f, Vg.Lighten(crab, 0.62f));
                    c.Poly(new Vector2[] { new(-1.4f, -10), new(-1.9f, -8), new(-1, -8) }, Vg.Col(70, 40, 50));
                    c.Poly(new Vector2[] { new(2.8f, -8.4f), new(2, -6.8f), new(3.2f, -6.8f) }, Vg.Col(70, 40, 50));
                }

                // Gamba, mejillón, tomate y maíz.
                v.Arc(-1, -4.4f, 3, 2.8f, 2.6f, 6.2f, Vg.Mix(L, Vg.Col(255, 140, 110), 0.2f), 3.2f);
                v.Arc(-1, -4.4f, 3, 2.8f, 2.7f, 6.1f, Vg.Col(255, 156, 122), 2.2f);
                for (var i = 0; i < 5; i++)
                {
                    var (s, c) = MathF.SinCos(3 + (i * 0.62f));
                    v.Line(-1 + (c * 2), -4.4f + (s * 1.8f), -1 + (c * 4), -4.4f + (s * 3.8f), Clear(White, 0.75f), 0.45f);
                }

                Skin(v, Vg.Col(58, 58, 92), 0.9f, new(2.4f, -1.6f), new(3, -5), new(6, -6), new(7.6f, -3.4f), new(5.6f, -0.8f));
                v.Ellipse(5, -3.2f, 1.7f, 1.2f, Vg.Col(255, 178, 84), Vg.Col(190, 110, 40), 0.4f);
                Slice(v, -8, -1.6f, 2.8f, 0.7f, Red);
                Coin(v, 8.8f, -1.6f, 2.5f, Vg.Col(255, 198, 60), Vg.Col(255, 236, 150), 0.7f, true);
                Broth(v, -2, 14.6f, soup);
                Specks(v, 0, 0.2f, 9.4f, 2.2f, 14, Vg.Col(108, 176, 74), 0.36f, 8);

                // Ancla grabada.
                foreach (var (o, ink) in new[] { (0.35f, Vg.Darken(copper, 0.44f)), (0f, Vg.Col(255, 240, 206)) })
                {
                    var a = v.At(new Vector2(o, o));
                    a.Circle(0, 5, 1, 0, ink, 0.8f);
                    a.Line(0, 6, 0, 11.4f, ink, 1.2f);
                    a.Line(-1.8f, 7.4f, 1.8f, 7.4f, ink, 0.9f);
                    a.Arc(0, 8.4f, 3.2f, 3, 0.15f, 2.99f, ink, 1.1f);
                    a.Tri(-4, 9.2f, -2.4f, 8.4f, -3.4f, 7.4f, ink);
                    a.Tri(4, 9.2f, 2.4f, 8.4f, 3.4f, 7.4f, ink);
                }

                foreach (var x in new[] { -9.4f, 9.4f })
                    Knob(v, x, 5.6f, 0.9f);
                Steam(v, 0, -10, time);
                break;
            }

            case "eggplant_gratin":
            {
                var dish = Vg.Col(98, 142, 206);
                var cheese = Vg.Col(255, 206, 96);
                Table(v, 0, 11.8f, 13, 2.4f);
                foreach (var s in new[] { -1, 1 })
                {
                    Skin(v, Vg.Darken(dish, 0.1f), 1.1f, new(s * 12.6f, -0.6f), new(s * 15.6f, -0.4f), new(s * 17, 1.6f), new(s * 15.4f, 3.6f), new(s * 12.4f, 3.4f));
                    v.Stroke(s * 13.6f, 0.4f, s * 15, 0.3f, s * 16, 1.4f, Clear(Vg.Lighten(dish, 0.6f), 0.9f), 0.6f);
                }

                Skin(v, dish, 1.4f, new(-14, 0), new(-6, 4), new(6, 4), new(14, 0), new(12.8f, 7), new(9.4f, 11.2f), new(0, 12), new(-9.4f, 11.2f), new(-12.8f, 7));
                v.Stroke(-12.6f, 2.6f, 0, 8.6f, 12.6f, 2.6f, Clear(Umbra, 0.24f), 2, 0.3f);
                Shine(v, -12, 4.4f, -11.6f, 8, -8.4f, 10, 0.9f);

                // Margaritas pintadas en el frente.
                foreach (var (x, y, r1) in new[] { (-6.4f, 8.2f, 1.7f), (0f, 9.2f, 1.9f), (6.4f, 8.2f, 1.7f) })
                    MogPainter.Blossom(v, x, y, r1, White, Vg.Col(255, 206, 80), Vg.Darken(dish, 0.35f));
                v.Ellipse(0, 0, 14, 5.8f, Vg.Lighten(dish, 0.42f), L, 1.2f);
                v.Arc(0, 0, 13.3f, 5.3f, 3.4f, 4.6f, White, 0.6f);
                v.Ellipse(0, 0.3f, 12.4f, 4.8f, Vg.Col(120, 60, 34));
                v.Ellipse(0, 0.6f, 12, 4.4f, Vg.Col(232, 150, 60));

                // Rodajas de berenjena en escamas, y el queso fundido entre ellas.
                for (var row = 0; row < 3; row++)
                {
                    for (var i = 0; i < 6 - (row % 2); i++)
                    {
                        var x = -8.4f + (i * 3.3f) + (row % 2 * 1.6f);
                        var y = -2.6f + (row * 2.1f) + (MathF.Abs(x) * 0.05f);
                        Coin(v, x, y, 2.7f, Vg.Col(112, 58, 160), Vg.Col(250, 236, 196), 0.62f, true);
                    }
                }

                Skin(v, cheese, 0.8f, new(-11, 0.4f), new(-8, -2.4f), new(-4.6f, -1), new(-2, -3.6f), new(1.6f, -1.8f), new(4.6f, -3.4f), new(8, -1.4f), new(11, 0.8f), new(8, 2.2f), new(6.4f, 4.6f), new(4.6f, 2.2f), new(1.6f, 1.6f), new(-0.6f, 3.8f), new(-3, 1.8f), new(-6, 4.4f), new(-7.6f, 2));
                foreach (var (x, y, r1) in new[] { (-6.4f, -0.4f, 1.5f), (-1.4f, -1.4f, 1.7f), (3.4f, -0.6f, 1.6f), (7.4f, 0.4f, 1.3f), (-3.4f, 0.8f, 1), (1.4f, 0.6f, 1) })
                {
                    // Burbujas tostadas.
                    v.Ellipse(x, y, r1, r1 * 0.6f, Vg.Col(222, 132, 48, 235));
                    v.Ellipse(x, y, r1 * 0.6f, r1 * 0.34f, Vg.Col(172, 84, 34, 220));
                    v.Ellipse(x - (r1 * 0.3f), y - (r1 * 0.24f), r1 * 0.22f, r1 * 0.12f, White);
                }

                Shine(v, -8.4f, -1.2f, -6.4f, -2.4f, -4.6f, -0.4f, 0.5f);
                Shine(v, 2, -1.8f, 4.4f, -3, 6.6f, -1.6f, 0.5f);

                // El hilo de queso que rebosa.
                Drip(v, 8.6f, 2.6f, 4.4f, 1.1f, cheese);
                Drip(v, 10.2f, 1.8f, 2.6f, 0.9f, cheese);
                Specks(v, 0, 0.4f, 9.4f, 2.8f, 14, Vg.Col(86, 146, 58), 0.32f, 5);
                Leaf(v, 0, -1.8f, 5.4f, -1, Herb);
                Leaf(v, 0, -1.8f, 5, -2.2f, Vg.Lighten(Herb, 0.14f));
                Steam(v, 0, -7, time);
                break;
            }

            case "royal_parfait":
            {
                Table(v, 0, 15.6f, 7);
                v.Ellipse(0, 15.4f, 7, 1.9f, Vg.Darken(Gold, 0.3f), L, 1);
                v.Ellipse(0, 14.7f, 6.8f, 1.8f, Gold);
                v.Arc(0, 14.7f, 5.8f, 1.3f, 3.3f, 5, White, 0.5f);
                Skin(v, Gold, 1, new(-1.6f, 8.6f), new(1.6f, 8.6f), new(1.1f, 11.4f), new(2.6f, 14.6f), new(-2.6f, 14.6f), new(-1.1f, 11.4f));
                v.Ellipse(0, 11, 2.2f, 1.2f, Gold, L, 0.9f);
                v.Ellipse(-0.7f, 10.7f, 0.7f, 0.3f, White);
                float W(float y) => 8.4f - (MathF.Max(0, y + 5) * MathF.Max(0, y + 5) * 0.036f);
                Skin(v, Vg.Col(226, 238, 252, 190), 1.3f, new(-9.4f, -5.6f), new(9.4f, -5.6f), new(7.8f, 2.4f), new(3.4f, 9.4f), new(-3.4f, 9.4f), new(-7.8f, 2.4f));

                // Capas onduladas, cada una con su miga o su fruta.
                var layers = new[] { Cream, Vg.Col(154, 84, 196), Vg.Col(255, 226, 164), Vg.Col(236, 88, 146), Cream, Vg.Col(112, 58, 164) };
                for (var i = 0; i < layers.Length; i++)
                {
                    var y0 = -4.6f + (i * 2.2f);
                    var y1 = i == layers.Length - 1 ? 8.6f : y0 + 2.8f;
                    Span<Vector2> p = stackalloc Vector2[16];
                    for (var k = 0; k < 8; k++)
                    {
                        var t = (k / 3.5f) - 1;
                        p[k] = new Vector2(t * W(y0), y0 + (MathF.Sin((k * 1.7f) + i) * 0.36f));
                        p[15 - k] = new Vector2(t * W(y1), y1);
                    }

                    v.Fan(new Vector2(0, (y0 + y1) / 2), p, layers[i]);
                    for (var k = 0; k < 5; k++)
                        v.Ellipse((-0.7f + (k * 0.35f)) * W(y0), y0 + 1.2f + (k % 2 * 0.4f), 0.5f, 0.36f, Clear(i % 2 == 0 ? Vg.Darken(layers[i], 0.18f) : Vg.Lighten(layers[i], 0.5f), 0.8f));
                }

                v.Poly(new Vector2[] { new(-7.4f, -3), new(-5.8f, -3), new(-3.4f, 5), new(-4.4f, 4.6f) }, Clear(White, 0.75f));
                v.Stroke(7.2f, -2.4f, 6.4f, 2, 3.6f, 6.6f, Clear(White, 0.7f), 0.6f);
                v.Ellipse(0, -5.6f, 9.4f, 2.5f, Vg.Col(255, 255, 255, 130), Vg.Col(120, 128, 170), 1.1f);
                v.Arc(0, -5.6f, 9, 2.2f, 0.3f, 2.8f, White, 0.5f);
                Whip(v, 0, -6.4f, 6.6f);
                foreach (var (x, y, r1) in new[] { (-7.4f, -7f, 2.2f), (-4.2f, -6f, 2.2f), (-6f, -10.2f, 2.2f) })
                    Berry(v, x, y, r1, Vg.Col(132, 66, 190));
                Strawberry(v, 5.8f, -7.6f, 3);
                Leaf(v, -2.6f, -8.4f, 4, -0.4f, Herb);

                // Barquillo enrollado y coronita.
                var stick = v.At(new Vector2(7, -13.4f), 0.5f);
                Round(stick, -1.2f, -4.6f, 1.2f, 4.4f, 0.6f, Vg.Col(226, 160, 88), L, 0.9f);
                for (var i = 0; i < 5; i++)
                    stick.Stroke(-1.1f, -3 + (i * 1.7f), 0, -3.4f + (i * 1.7f), 1.1f, -4 + (i * 1.7f), Vg.Col(130, 72, 40), 0.5f);
                var w = v.At(new Vector2(0.2f, -16), 0.06f);
                w.Fan(new Vector2(0, 2), new Vector2[] { new(-4.4f, 4), new(-5, -1), new(-2.2f, 1), new(0, -2.8f), new(2.2f, 1), new(5, -1), new(4.4f, 4), new(0, 4.8f) }, Gold, L, 1);
                w.Stroke(-4.2f, 3, 0, 3.9f, 4.2f, 3, Vg.Darken(Gold, 0.35f), 0.5f);
                foreach (var (x, y) in new[] { (-5f, -1f), (0f, -2.8f), (5f, -1f) })
                    Berry(w, x, y, 0.95f, Vg.Col(240, 244, 255));
                Berry(w, 0, 1.8f, 1.1f, Red);
                Berry(w, -2.8f, 2, 0.75f, Vg.Col(90, 150, 240));
                Berry(w, 2.8f, 2, 0.75f, Vg.Col(90, 150, 240));
                Glint(v, 11, -11, 1.4f + (Twinkle(time, 0) * 1.6f), Vg.Col(255, 246, 180));
                break;
            }

            case "mandrake_curry":
            {
                Dishware(v, 6.6f, 16.4f, China, Vg.Col(120, 180, 110));
                var curry = Vg.Col(198, 116, 42);
                Skin(v, curry, 0.9f, new(-13, 6.4f), new(-10, 3), new(0, 2), new(9.4f, 3), new(13, 6.4f), new(8.4f, 9.9f), new(-1, 10.8f), new(-8.4f, 9.8f));
                v.Soft(-4, 7.4f, 6, 1.6f, Vg.Lighten(curry, 0.5f), 0.55f);
                Shine(v, -11.4f, 6, -8, 3.7f, -4, 3.5f, 0.7f);
                foreach (var (x, y, r1) in new[] { (-3f, 10f, 0.8f), (11f, 6.6f, 0.7f), (6f, 4f, 0.6f), (-11.4f, 7.4f, 0.55f) })
                    v.Ellipse(x, y, r1, r1 * 0.6f, Vg.Lighten(curry, 0.36f), Vg.Darken(curry, 0.3f), 0.3f);

                // La mandrágora, hecha de arroz grano a grano.
                Under(v, 0, 5.4f, 7.4f, 2.2f, 0.5f);
                TopLeaves(v, 0, -7, 9, Herb, Vg.Col(170, 210, 120), 5, 0.9f);
                var rice = Vg.Col(255, 253, 245);
                Skin(v, rice, 1.2f, new(-7.4f, 5.4f), new(-7, -1.4f), new(-3.6f, -7), new(3.6f, -7), new(7, -1.4f), new(7.4f, 5.4f), new(0, 7.4f));
                for (var i = 0; i < 46; i++)
                {
                    var (s, c) = MathF.SinCos(i * 2.4f);
                    var k = MathF.Sqrt((i + 0.5f) / 46);
                    var (x, y) = (c * k * 6.3f, 0.2f + (s * k * 6.4f));
                    if (y < -2.6f && MathF.Abs(x) > 5.4f + ((y + 2.6f) * 0.6f))
                        continue;
                    var g = v.At(new Vector2(x, y), Rnd(i, 101) * 3);
                    g.Ellipse(0.12f, 0.2f, 0.86f, 0.42f, Vg.Col(206, 198, 204, 210));
                    g.Ellipse(0, 0, 0.8f, 0.36f, White);
                }

                foreach (var s in new[] { -1, 1 })
                {
                    v.Circle(s * 2.8f, -1.6f, 1.2f, Vg.Col(44, 32, 44));
                    v.Circle((s * 2.8f) - 0.36f, -2.05f, 0.42f, White);
                    v.Circle((s * 2.8f) + 0.4f, -1.2f, 0.2f, White);
                    v.Soft(s * 4.7f, 0.7f, 1.5f, 1, Vg.Col(255, 130, 140), 0.9f);
                }

                v.Ellipse(0, 1.2f, 1.4f, 1.6f, Vg.Col(150, 44, 54), L, 0.7f);
                v.Ellipse(0, 2, 0.8f, 0.6f, Vg.Col(255, 140, 140));

                // Bracitos de mandrágora.
                foreach (var s in new[] { -1, 1 })
                    Skin(v, rice, 0.9f, new(s * 6, 1.4f), new(s * 8.4f, 0.2f), new(s * 9.4f, 1.2f), new(s * 8.2f, 2.8f), new(s * 6.4f, 3.6f));
                foreach (var (x, y, a) in new[] { (-9.6f, 6.6f, 0.3f), (-5.4f, 9f, -0.2f), (4.4f, 9.2f, 0.2f) })
                {
                    var b = v.At(new Vector2(x, y), a);
                    Under(b, 0, 0.4f, 1.7f, 1.1f);
                    b.Ellipse(0, 0, 1.8f, 1.2f, Vg.Col(156, 54, 46), L, 0.6f);
                    b.Ellipse(-0.5f, -0.4f, 0.6f, 0.26f, Clear(White, 0.9f));
                }

                Chunk(v, 10, 5.6f, 2.2f, Vg.Col(250, 214, 124), 0.1f);
                Coin(v, 7.8f, 8.4f, 2.3f, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.7f);
                Coin(v, -1.2f, 9.2f, 2.2f, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.7f);
                Specks(v, 0, 7.6f, 11, 2.6f, 12, Vg.Col(92, 156, 62), 0.36f, 3);
                Steam(v, 9, -3, time);
                break;
            }

            case "harbor_casserole":
            {
                // Cazuela de barro con la caballa asomando, un cangrejo entero y popotos.
                var clay = Vg.Col(196, 98, 62);
                var soup = Vg.Col(240, 156, 62);
                var crab = Vg.Col(88, 122, 184);
                foreach (var s in new[] { -1, 1 })
                {
                    Skin(v, clay, 1.2f, new(s * 13.4f, -1.4f), new(s * 17, -2.6f), new(s * 18.2f, 0.4f), new(s * 16.6f, 3), new(s * 13.2f, 3.4f));
                    v.Ellipse(s * 15.8f, 0.6f, 1.1f, 1.2f, Vg.Darken(clay, 0.5f));
                }

                Basin(v, -2, 15, 13.4f, clay, soup);
                v.Stroke(-13.6f, 5.4f, 0, 11.4f, 13.6f, 5.4f, Vg.Col(248, 214, 160), 1.2f, 0.5f);
                for (var i = -4; i <= 4; i++)
                    v.Circle(i * 2.7f, 11 - (i * i * 0.21f), 0.62f, Vg.Col(248, 214, 160));

                // La cola de la caballa, con sus rayas.
                var tail = v.At(new Vector2(-8.4f, -4), -0.5f);
                Skin(tail, Vg.Col(86, 168, 164), 1.1f, new(-3.4f, 4), new(-2.2f, -1.4f), new(-1, -4.6f), new(-5, -9.6f), new(-0.4f, -8.2f), new(0.4f, -7.6f), new(1.2f, -8.2f), new(5.4f, -9.4f), new(1.6f, -4.6f), new(2.6f, -1.4f), new(3.6f, 4));
                tail.Poly(new Vector2[] { new(0.4f, 4), new(0.6f, -3.6f), new(1.4f, -4), new(2.4f, -1), new(3.2f, 4) }, Clear(Vg.Col(240, 248, 240), 0.7f));
                foreach (var y in new[] { -2.6f, -0.2f, 2.2f })
                    tail.Stroke(-2.2f - (y * 0.2f), y, -0.6f, y - 1.2f, 1, y, Clear(Vg.Col(26, 76, 84), 0.75f), 0.75f);
                foreach (var s in new[] { -1, 1 })
                    tail.Stroke(s * 0.7f, -5, s * 1.6f, -7, s * 3.6f, -8.8f, Clear(Vg.Col(26, 76, 84), 0.5f), 0.5f);
                Shine(tail, -2.4f, 2, -2, -1, -1, -3.6f, 0.5f);

                // Popotos con su punto tostado.
                foreach (var (x, y, z, a) in new[] { (-2.6f, -4.8f, 3.3f, 0.2f), (9.6f, -3.6f, 3, -0.3f), (-9f, -1.2f, 2.7f, 0.4f) })
                {
                    Under(v, x, y + 1.4f, z, z * 0.5f, 0.4f);
                    Chunk(v, x, y, z, Vg.Col(250, 216, 124), a);
                    v.Soft(x + 0.6f, y + 0.6f, z * 0.6f, z * 0.4f, Vg.Col(210, 128, 48), 0.45f);
                }

                // El cangrejo ancla, colorado solo por los bordes del guiso.
                var c = v.At(new Vector2(3.4f, -5.2f), 0.08f);
                Under(c, 0, 3, 6, 1.8f, 0.5f);
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                    {
                        c.Stroke(s * 3.6f, 1, s * (6.4f + (i * 0.4f)), -1.6f + (i * 1.5f), s * (7.2f + (i * 0.2f)), 2.2f + (i * 0.7f), Vg.Mix(L, crab, 0.2f), 1.9f, 0.4f);
                        c.Stroke(s * 3.6f, 1, s * (6.4f + (i * 0.4f)), -1.6f + (i * 1.5f), s * (7.2f + (i * 0.2f)), 2.2f + (i * 0.7f), Vg.Lighten(crab, 0.08f), 1.1f, 0.4f);
                    }

                    c.Stroke(s * 3.4f, -1, s * 6, -2, s * 5.8f, -4.6f, Vg.Mix(L, crab, 0.2f), 2.6f);
                    c.Stroke(s * 3.4f, -1, s * 6, -2, s * 5.8f, -4.6f, crab, 1.7f);
                    var k = c.At(new Vector2(s * 5.8f, -5), s * 0.2f);
                    Skin(k, crab, 1, new(-2.2f, 0.6f), new(-2.8f, -2.4f), new(-1.2f, -5.4f), new(-0.3f, -2.8f), new(0.4f, -2.8f), new(1.6f, -5.2f), new(2.7f, -2.4f), new(2, 0.6f), new(0, 1.4f));
                    k.Stroke(-1.9f, -0.8f, -2, -2.4f, -1.3f, -4, Clear(White, 0.8f), 0.5f);
                }

                Skin(c, crab, 1.2f, new(-5, 0.4f), new(-3.8f, -2.8f), new(0, -3.8f), new(3.8f, -2.8f), new(5, 0.4f), new(3.2f, 2.8f), new(0, 3.4f), new(-3.2f, 2.8f));
                c.Soft(0, 2, 3.6f, 1.2f, Vg.Col(255, 190, 120), 0.6f);
                foreach (var (x, y) in new[] { (-2.6f, -1.4f), (-1.4f, -2.5f), (1.2f, -2.2f), (2.8f, -1), (0f, -1.2f) })
                    c.Circle(x, y, 0.42f, Vg.Lighten(crab, 0.5f));
                foreach (var s in new[] { -1, 1 })
                {
                    c.Line(s * 1.3f, -2.8f, s * 1.5f, -4.8f, Vg.Mix(L, crab, 0.3f), 0.9f);
                    c.Circle(s * 1.5f, -5.1f, 1, Vg.Col(40, 26, 44), L, 0.4f);
                    c.Circle((s * 1.5f) - 0.3f, -5.4f, 0.32f, White);
                }

                Shine(c, -3.8f, -0.8f, -3, -2.6f, -0.8f, -3.1f, 0.6f);
                Broth(v, -2, 15, soup);
                foreach (var (x, y, z) in new[] { (-5.4f, 0.8f, 0.9f), (6.4f, 0.6f, 0.8f), (1f, 1.6f, 0.7f), (-10.4f, 0f, 0.6f) })
                    v.Ellipse(x, y, z, z * 0.55f, Clear(Vg.Col(255, 226, 140), 0.85f), Clear(Vg.Darken(soup, 0.3f), 0.5f), 0.25f);
                Specks(v, 0, -0.2f, 11, 2, 12, Vg.Col(74, 146, 66), 0.4f, 6);
                Leaf(v, -5.6f, -0.6f, 5, -2.6f, Herb);
                Leaf(v, -5.4f, -0.8f, 4, -1.7f, Vg.Lighten(Herb, 0.16f));
                Steam(v, 0, -11, time);
                break;
            }

            case "squid_rings":
            {
                // Montón de anillas rebozadas con su limón y su salsita.
                Dishware(v, 6.4f, 16.6f, China, Vg.Col(88, 158, 210));
                foreach (var (x, y, a) in new[] { (-11.4f, 6.4f, -2.7f), (-10.6f, 7.6f, 2.8f), (10.4f, 9f, 0.4f) })
                    Leaf(v, x, y, 4.6f, a, Herb);

                var crust = Vg.Col(240, 172, 72);
                foreach (var (x, y, rx, ry, a) in new[]
                {
                    (-5.6f, 7.4f, 5f, 3.1f, 0.12f), (3.4f, 8.4f, 5.2f, 3.2f, -0.1f), (-1f, 3.4f, 5.1f, 3.3f, 0.06f), (-7.4f, 2.4f, 4.4f, 3f, -0.3f),
                    (5.4f, 3f, 4.6f, 3.1f, 0.24f), (-3.8f, -1.6f, 4.7f, 3.2f, 0.16f), (2.4f, -2.6f, 4.4f, 3f, -0.2f), (-0.8f, -6.6f, 4.3f, 3.1f, 0.1f),
                })
                    Ring(v, x, y, rx, ry, a, crust);

                // Gajo de limón y cuenquito de salsa.
                Wheel(v, 11.6f, 2.6f, 4.4f, Vg.Col(255, 206, 40), Vg.Col(255, 240, 124), 0.3f);
                Wheel(v, 9.6f, 5.6f, 3.8f, Vg.Col(255, 206, 40), Vg.Col(255, 240, 124), 0.9f, 0.86f);
                var cup = v.At(new Vector2(-11, 0.6f));
                Under(cup, 0, 4.6f, 4.4f, 1.6f, 0.5f);
                Skin(cup, Vg.Col(116, 178, 222), 1.1f, new(-4.4f, 0), new(4.4f, 0), new(3.6f, 3.6f), new(1.6f, 5), new(-1.6f, 5), new(-3.6f, 3.6f));
                cup.Ellipse(0, 0, 4.5f, 1.8f, Vg.Col(236, 246, 252), L, 1);
                cup.Ellipse(0, 0.2f, 3.7f, 1.3f, Vg.Col(252, 232, 178));
                cup.Stroke(-2.2f, 0.3f, 0, -0.9f, 2, 0.4f, Clear(White, 0.9f), 0.5f);
                Specks(cup, 0, 0.3f, 2.8f, 0.8f, 6, Vg.Col(84, 154, 74), 0.3f, 2);
                Shine(cup, -3.2f, 1.6f, -2.8f, 3.2f, -1.8f, 4, 0.5f);
                Specks(v, 0, 3, 9, 7, 16, Vg.Col(76, 146, 66), 0.36f, 9);
                Steam(v, -1, -10, time);
                break;
            }

            case "reef_paella":
            {
                // Paellera negra de dos asas, con el arroz de azafrán.
                var iron = Vg.Col(74, 74, 92);
                Table(v, 0, 11.4f, 15.6f, 2.8f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Arc(s * 15.8f, 3.2f, 2.8f, 2.6f, 0, MathF.Tau, L, 2.9f);
                    v.Arc(s * 15.8f, 3.2f, 2.8f, 2.6f, 0, MathF.Tau, Red, 1.8f);
                    v.Arc(s * 15.8f, 3, 2.8f, 2.6f, 3.6f, 5, Clear(White, 0.85f), 0.5f);
                }

                v.Ellipse(0, 5.6f, 16, 8.4f, Vg.Darken(iron, 0.3f), L, 1.3f);
                v.Ellipse(0, 3.2f, 16.2f, 8.4f, Vg.Lighten(iron, 0.22f), L, 1.3f);
                v.Ellipse(0, 3.5f, 15, 7.5f, Vg.Darken(iron, 0.3f));
                v.Arc(0, 3.2f, 15.6f, 7.9f, 3.5f, 4.5f, Clear(White, 0.8f), 0.6f);

                var rice = Vg.Col(250, 190, 54);
                v.Ellipse(0, 4, 14.6f, 7, Vg.Darken(rice, 0.24f));
                v.Ellipse(0, 3.5f, 14.4f, 6.8f, rice);
                v.Soft(-4, 1.8f, 8, 3, Vg.Lighten(rice, 0.4f), 0.6f);
                v.Soft(6, 6.6f, 7, 2.4f, Vg.Col(206, 112, 30), 0.4f);
                for (var i = 0; i < 120; i++)
                {
                    var (s, c) = MathF.SinCos(i * 2.4f);
                    var k = MathF.Sqrt((i + 0.5f) / 120);
                    var g = v.At(new Vector2(c * 13.8f * k, 3.6f + (s * 6.3f * k)), Rnd(i, 4) * 3.1f);
                    g.Ellipse(0, 0.16f, 0.86f, 0.42f, Clear(Vg.Darken(rice, 0.36f), 0.8f));
                    g.Ellipse(0, 0, 0.8f, 0.36f, i % 4 == 0 ? Vg.Col(255, 240, 176) : i % 3 == 0 ? Vg.Darken(rice, 0.08f) : Vg.Lighten(rice, 0.28f));
                }

                // Guisantes, tiras de pimiento y perejil.
                foreach (var (x, y) in new[] { (-11.6f, 3.4f), (-9.4f, 6.4f), (-6f, 0.2f), (-1.8f, 7.8f), (2.6f, 7.6f), (6.6f, 0f), (9.8f, 5.6f), (12f, 3.2f), (-3.6f, 4.8f), (5.2f, 6f) })
                    Berry(v, x, y, 0.95f, Vg.Col(112, 190, 74));
                foreach (var (x, y, a) in new[] { (-9.6f, 1.2f, 0.4f), (7.8f, 7f, -0.4f), (0.4f, 0f, 0.1f), (10.6f, 1.4f, 0.7f) })
                {
                    var p = v.At(new Vector2(x, y), a);
                    p.Stroke(-2.4f, 0.4f, 0, -1.2f, 2.4f, 0.4f, Vg.Mix(L, Red, 0.4f), 1.7f, 0.5f);
                    p.Stroke(-2.4f, 0.3f, 0, -1.3f, 2.4f, 0.3f, Red, 1.1f, 0.5f);
                    p.Stroke(-1.6f, -0.1f, 0, -1.2f, 1.2f, -0.4f, Clear(White, 0.75f), 0.3f);
                }

                // El pargo, en lomos con su piel roja a rombos.
                foreach (var (x, y, a) in new[] { (0.2f, 6.4f, -0.08f) })
                {
                    var f = v.At(new Vector2(x, y), a);
                    Under(f, 0, 1.6f, 4.2f, 1.4f, 0.5f);
                    Skin(f, Vg.Col(255, 240, 226), 1, new(-4, 1.8f), new(-3.8f, -0.6f), new(0, -1.6f), new(3.8f, -0.6f), new(4, 1.8f), new(0, 2.6f));
                    Skin(f, Vg.Col(240, 100, 104), 0.9f, new(-4, 0.2f), new(-3, -2), new(0, -2.8f), new(3, -2), new(4, 0.2f), new(0, 0.6f));
                    for (var i = -2; i <= 2; i++)
                        f.Stroke(i * 1.4f, -2.4f + (i * i * 0.2f), (i * 1.4f) + 0.5f, -1, (i * 1.4f) + 0.2f, 0.2f, Clear(Vg.Col(150, 34, 50), 0.55f), 0.45f);
                    Shine(f, -2.8f, -1.6f, -0.6f, -2.5f, 1.4f, -2.3f, 0.5f);
                }

                // Gambas imperiales puestas en rueda, con los bigotes para fuera.
                foreach (var (x, y, a, flip) in new[] { (0f, -0.2f, 0.1f, 1f), (-7.4f, 4.4f, -0.3f, -1f), (7.6f, 4.4f, 0.3f, 1f) })
                    Prawn(v, x, y, a, flip);

                foreach (var (x, y, a) in new[] { (-8.4f, -1.8f, 0.3f), (8.6f, -1.6f, -0.3f) })
                    Wheel(v, x, y, 3.6f, Vg.Col(255, 206, 40), Vg.Col(255, 240, 124), a, 0.8f);
                Leaf(v, -2.6f, 3.6f, 3.6f, 2.6f, Herb);
                Leaf(v, 4, 7.8f, 3.6f, 0.4f, Vg.Lighten(Herb, 0.16f));
                Specks(v, 0, 3.6f, 12, 4.4f, 14, Vg.Col(76, 146, 66), 0.34f, 5);
                Steam(v, 0, -7, time);
                break;
            }

            case "honey_carrots":
            {
                var honey = Vg.Col(248, 164, 36);
                Dishware(v, 6.4f, 16.4f, China, Vg.Col(240, 178, 64));
                Syrup(v, Clear(honey, 0.94f), new(-12, 6), new(-7, 3), new(0, 2.6f), new(8, 3.2f), new(12.4f, 6.4f), new(8, 10), new(2.4f, 9.6f), new(-2, 11), new(-8, 9.8f));
                foreach (var (x, y, a, k) in new[] { (-1f, 0.6f, -0.24f, 0.98f), (-2.6f, 4, 0.12f, 1f), (2.6f, 6.6f, -0.1f, 0.96f) })
                {
                    var c = v.At(new Vector2(x, y), a, k);
                    Under(c, 0, 1.8f, 9.4f, 1.8f, 0.5f);

                    // El rabito verde que se le deja al asarlas.
                    for (var i = 0; i < 5; i++)
                    {
                        var g = (i - 2) * 0.24f;
                        c.Stroke(9, g * 2, 11.4f, g * 4, 14 - (MathF.Abs(i - 2) * 0.7f), (g * 11) - 0.4f, Vg.Mix(L, Vg.Darken(Herb, 0.4f), 0.6f), 1.5f, 0.3f);
                        c.Stroke(9, g * 2, 11.4f, g * 4, 14 - (MathF.Abs(i - 2) * 0.7f), (g * 11) - 0.4f, i % 2 == 0 ? Herb : Vg.Lighten(Herb, 0.3f), 0.9f, 0.3f);
                    }

                    Skin(c, Vg.Col(252, 124, 34), 1.2f, new(8.8f, -2.7f), new(10, 0), new(8.8f, 2.7f), new(1, 2.4f), new(-7, 1.3f), new(-11.4f, 0.2f), new(-7, -1.3f), new(1, -2.6f));
                    c.Stroke(-8, 1, 0, 2.4f, 8.4f, 1.8f, Clear(Vg.Col(196, 70, 20), 0.6f), 1.3f, 0.2f);
                    foreach (var i in new[] { -6.4f, -3.6f, -0.6f, 2.4f, 5f, 7.4f })
                    {
                        var h = 0.9f + ((i + 8) * 0.1f);
                        c.Stroke(i, -h, i + 0.8f, -h * 0.3f, i + 0.5f, h * 0.4f, Clear(Vg.Col(184, 72, 22), 0.8f), 0.45f);
                    }

                    // Marcas del horno y capa de miel.
                    foreach (var i in new[] { -4.4f, 1.4f, 6.2f })
                        c.Stroke(i, -1.6f, i + 0.4f, 0.4f, i, 1.8f, Clear(Vg.Col(120, 52, 24), 0.55f), 1);
                    c.Stroke(-8, -0.7f, 0, -2.1f, 8, -1.7f, Clear(Vg.Col(255, 226, 130), 0.9f), 1.2f);
                    Shine(c, -5.6f, -0.9f, 0, -1.8f, 6.6f, -1.6f, 0.5f);
                }

                // El hilo cae del cucharón y se remansa sobre las zanahorias.
                Syrup(v, honey, new(-3, 0.2f), new(-0.4f, -1.6f), new(3.4f, -1.4f), new(5, 0.4f), new(3.4f, 2.6f), new(2.6f, 5), new(1.4f, 2.4f), new(-1, 2));
                Drip(v, 6.6f, 5.4f, 4, 1.1f, honey);
                HoneyPour(v, 1, -13.6f, 13, time);
                foreach (var (x, y) in new[] { (-6.4f, 2.6f), (-3.4f, 6.4f), (5.6f, 3f), (1.6f, 7.4f), (-8f, 7.4f), (9.4f, 6.6f), (-1.4f, 9.4f) })
                {
                    var s = v.At(new Vector2(x, y), x);
                    s.Ellipse(0, 0, 0.75f, 0.42f, Vg.Col(255, 248, 222), Vg.Col(180, 116, 52), 0.3f);
                }

                foreach (var (x, y, a) in new[] { (-9.6f, 4.6f, -0.6f), (-9.6f, 4.6f, -1.7f), (9.6f, 8.8f, 0.2f) })
                    Leaf(v, x, y, 3.4f, a, Vg.Col(96, 168, 82));
                Steam(v, -8, -5, time);
                break;
            }

            case "honey_lemonade":
            {
                // Tarro con asa, limón y miel que baja hasta el fondo.
                v.Arc(8.6f, 3.4f, 4.4f, 5.2f, 0, MathF.Tau, Vg.Col(104, 128, 158), 3);
                v.Arc(8.6f, 3.4f, 4.4f, 5.2f, 0, MathF.Tau, Vg.Col(226, 242, 252), 1.9f);
                v.Arc(8.8f, 3, 4.6f, 5.2f, 4.6f, 6.4f, White, 0.7f);
                Straw(v, 0.6f, 9, -4.4f, -15.4f, Vg.Col(96, 186, 104));
                Glass(v, 8.6f, 8.2f, -8, 13.8f, -5, Vg.Col(255, 230, 96), Vg.Col(250, 160, 34), time);

                // La miel que aún no se ha disuelto.
                foreach (var (x, k) in new[] { (-3.6f, 0f), (1.4f, 2.1f), (4.6f, 4f) })
                {
                    var sway = MathF.Sin((time * 0.9f) + k) * 0.8f;
                    v.Stroke(x, 5, x + 1.4f + sway, 8, x - 0.4f, 11.6f, Clear(Vg.Col(224, 122, 16), 0.5f), 1.6f, 0.1f);
                }

                Ice(v, -3.6f, -2.8f, 2.7f, 0.3f);
                Ice(v, 3.2f, -2.2f, 2.7f, -0.35f);
                Ice(v, -0.2f, 1.6f, 2.5f, 0.12f);
                Wheel(v, 3.2f, 6.4f, 3.6f, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), 0.3f, 0.94f);
                Wheel(v, -4, 7.6f, 3, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), 0.7f, 0.9f);
                GlassFront(v, 8.6f, 8.2f, -8, 13.8f);

                // Cordel con una hojita.
                v.Stroke(-8.5f, -5.6f, 0, -3.4f, 8.5f, -5.6f, Vg.Mix(L, Vg.Col(200, 150, 90), 0.4f), 1.3f, 0.9f);
                v.Stroke(-8.5f, -5.7f, 0, -3.5f, 8.5f, -5.7f, Vg.Col(232, 190, 126), 0.8f, 0.9f);
                Leaf(v, 3, -11.4f, 5.6f, -2.1f, Herb);
                Wheel(v, 7.6f, -9.8f, 5.6f, Vg.Col(255, 206, 40), Vg.Col(255, 240, 124), 0.2f);
                Leaf(v, 3.6f, -11, 4.6f, -1.3f, Vg.Lighten(Herb, 0.16f));

                // Miel por el borde.
                v.Stroke(-8.4f, -7.8f, -5, -6, -0.6f, -6.2f, Vg.Col(248, 166, 40), 1.5f, 0.5f);
                Drip(v, -6.6f, -6.8f, 5, 1, Vg.Col(250, 172, 44));
                Drip(v, -3.2f, -6.2f, 2.8f, 0.8f, Vg.Col(250, 172, 44));
                HoneyBee(v.At(new Vector2(-11, -11 + MathF.Sin(time * 3)), 0, 0.62f), 1, time);
                break;
            }

            case "honey_apples":
            {
                var honey = Vg.Col(250, 168, 40);
                Dishware(v, 7.4f, 16.4f, China, Vg.Col(222, 96, 84));
                Syrup(v, Clear(honey, 0.94f), new(-13, 7), new(-8, 4), new(0, 3.6f), new(8.4f, 4), new(13, 7.4f), new(8.6f, 11), new(1, 10.8f), new(-3, 12), new(-9, 10.8f));
                foreach (var (x, y, k, seed) in new[] { (-6.2f, 1.6f, 0.94f, 3), (6.4f, 2.4f, 1.02f, 8) })
                {
                    var a = v.At(new Vector2(x, y), 0, k);
                    var skin = Vg.Col(206, 54, 46);
                    Under(a, 0, 5.4f, 6.4f, 1.8f, 0.55f);
                    Skin(a, skin, 1.3f, new(-7, -4), new(-3.4f, -6.4f), new(0, -5.6f), new(3.4f, -6.4f), new(7, -4), new(7.6f, 1), new(4.8f, 5.8f), new(1.6f, 6.6f), new(0, 6), new(-1.6f, 6.6f), new(-4.8f, 5.8f), new(-7.6f, 1));

                    // Piel asada: vetas, arrugas y zonas doradas.
                    a.Soft(2.6f, 1.6f, 4, 3.4f, Vg.Col(255, 170, 70), 0.55f);
                    for (var i = 0; i < 9; i++)
                    {
                        var q = (i / 4f) - 1;
                        a.Stroke(q * 4.4f, -3.4f, q * 7.6f, 0.6f, q * 3.6f, 5, Clear(i % 2 == 0 ? Vg.Col(255, 176, 100) : Vg.Col(130, 26, 30), 0.4f), 0.55f, 0.1f);
                    }

                    Specks(a, 0, 1, 6, 4.4f, 16, Clear(Vg.Col(255, 222, 160), 0.75f), 0.24f, seed);

                    // El corazón vaciado, lleno de miel, pasas y nuez.
                    a.Ellipse(0, -4.6f, 4.9f, 2.1f, Vg.Col(255, 236, 190), L, 0.9f);
                    a.Ellipse(0, -4.4f, 3.9f, 1.55f, Vg.Col(196, 112, 30));
                    a.Ellipse(0, -4.2f, 3.6f, 1.3f, honey);
                    a.Soft(-1, -4.5f, 2, 0.7f, Vg.Col(255, 236, 160), 0.8f);
                    a.Ellipse(-1.6f, -4.4f, 0.9f, 0.62f, Vg.Col(96, 44, 58), L, 0.4f);
                    a.Ellipse(1.9f, -4, 0.8f, 0.56f, Vg.Col(96, 44, 58), L, 0.4f);
                    foreach (var (dx, len) in new[] { (-3.4f, 4.6f), (-0.8f, 6.8f), (1.6f, 3.8f), (3.8f, 5.4f) })
                        Drip(a, dx, -3.6f + (MathF.Abs(dx) * -0.14f), len, 1.15f, honey);
                    Shine(a, -6, -2.6f, -6.6f, 1, -4.6f, 4, 0.95f);

                    // Ramita de canela, enrollada.
                    var c = a.At(new Vector2(1.4f, -4.4f), 0.34f);
                    var bark = Vg.Col(168, 98, 56);
                    c.Line(0, 0.4f, 0, -8.6f, L, 3.5f);
                    c.Line(0, 0.4f, 0, -8.6f, bark, 2.5f);
                    c.Line(-0.7f, 0, -0.7f, -8.4f, Clear(Vg.Lighten(bark, 0.55f), 0.9f), 0.5f);
                    c.Line(0.3f, 0, 0.3f, -8.4f, Vg.Darken(bark, 0.4f), 0.4f);
                    c.Ellipse(0, -8.8f, 1.7f, 0.9f, Vg.Lighten(bark, 0.2f), L, 0.7f);
                    c.Arc(0.4f, -8.8f, 0.8f, 0.42f, 0, 5, Vg.Darken(bark, 0.5f), 0.4f);
                }

                // Nueces garrapiñadas y anís estrellado.
                foreach (var (x, y, a) in new[] { (-12f, 8.4f, 0.3f), (0.2f, 10.2f, -0.2f), (12.4f, 8.2f, 0.6f) })
                {
                    var n = v.At(new Vector2(x, y), a);
                    Under(n, 0, 0.4f, 1.7f, 1.1f);
                    Skin(n, Vg.Col(206, 144, 86), 0.7f, new(-1.9f, 0), new(-1, -1.3f), new(0, -0.9f), new(1, -1.3f), new(1.9f, 0), new(1, 1.2f), new(0, 0.8f), new(-1, 1.2f));
                    n.Stroke(-1.2f, 0, 0, 0.3f, 1.2f, 0, Vg.Col(126, 72, 40), 0.4f);
                }

                for (var i = 0; i < 8; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.PI / 4);
                    MogPainter.Feather(v, new Vector2(0, 5.8f), new Vector2(c * 2.6f, 5.8f + (s * 1.8f)), 0.55f, Vg.Col(140, 78, 48), L, 0.4f);
                    v.Ellipse(c * 1.4f, 5.8f + (s * 1), 0.3f, 0.2f, Vg.Col(240, 180, 90));
                }

                Leaf(v, -0.4f, 8.2f, 3.4f, -2.7f, Herb);
                Steam(v, -8, -9, time);
                break;
            }

            case "honey_cake":
            {
                var sponge = Vg.Col(238, 178, 92);
                var honey = Vg.Col(250, 170, 40);
                Dishware(v, 10.6f, 15.8f, China, Vg.Col(246, 190, 80));
                Under(v, 0, 10, 12, 2.4f, 0.5f);
                for (var i = 0; i < 3; i++)
                {
                    // Cada piso es un disco: costado con miga y crema que asoma.
                    var y = 9.4f - (i * 5.2f);
                    var w = 11.8f - (i * 0.7f);
                    var h = w * 0.24f;
                    var tone = i % 2 == 0 ? sponge : Vg.Lighten(sponge, 0.1f);
                    Skin(v, tone, 1.2f, new(-w, y - 3.4f), new(-w, y - 0.6f), new(-w * 0.72f, y + (h * 0.66f)), new(0, y + h), new(w * 0.72f, y + (h * 0.66f)), new(w, y - 0.6f), new(w, y - 3.4f), new(0, y - 2.6f));
                    v.Stroke(-w * 0.96f, y - 0.2f, 0, y + (h * 1.9f), w * 0.96f, y - 0.2f, Clear(Vg.Col(170, 92, 34), 0.6f), 1, 0.3f);
                    for (var k = 0; k < 22; k++)
                    {
                        var q = (Rnd(k, 110 + i) * 1.84f) - 0.92f;
                        var dip = h * MathF.Sqrt(1 - (q * q));
                        v.Ellipse(q * w, y - 2.2f + dip + ((Rnd(k, 120 + i) - 0.5f) * 1.9f), 0.26f + (Rnd(k, 130) * 0.34f), 0.2f + (Rnd(k, 131) * 0.2f), Clear(Vg.Darken(tone, 0.34f), 0.7f));
                    }

                    // La crema, a pellizcos.
                    for (var k = 0; k < 13; k++)
                    {
                        var q = (k / 6f) - 1;
                        var dip = h * MathF.Sqrt(MathF.Max(0, 1 - (q * q)));
                        v.Ellipse(q * w * 0.98f, y - 4 + dip, 1.25f, 0.95f, Cream, Vg.Mix(L, Vg.Col(190, 140, 90), 0.5f), 0.5f);
                        v.Ellipse((q * w * 0.98f) - 0.3f, y - 4.3f + dip, 0.45f, 0.24f, White);
                    }
                }

                // La miel de arriba, que baja por los lados.
                v.Ellipse(0, -5.4f, 10.4f, 2.8f, honey, L, 1);
                foreach (var (x, len) in new[] { (-9.4f, 4f), (-6.6f, 8.6f), (-3.4f, 5f), (0.2f, 11f), (3.4f, 6f), (6.4f, 9.4f), (9.2f, 3.6f) })
                {
                    var y0 = -5.2f + (2.6f * MathF.Sqrt(1 - (x * x / 108)));
                    v.Tri(x - 2.1f, y0 - 0.9f, x + 2.1f, y0 - 0.9f, x, y0 + 2.4f, honey);
                    Drip(v, x, y0, len, 1.35f, honey);
                }

                v.Soft(-2, -5.8f, 6.4f, 1.3f, Vg.Col(255, 240, 170), 0.7f);
                v.Arc(0, -5.4f, 9.4f, 2.3f, 3.3f, 4.7f, Clear(White, 0.95f), 0.6f);

                // Un trocito de panal, nata y la fresa.
                foreach (var (x, y) in new[] { (5f, -7.4f), (7f, -6.4f), (7f, -8.6f) })
                {
                    Span<Vector2> hex = stackalloc Vector2[6];
                    for (var i = 0; i < 6; i++)
                        hex[i] = new Vector2(x + (MathF.Cos((i * MathF.PI / 3) + 0.52f) * 1.34f), y + (MathF.Sin((i * MathF.PI / 3) + 0.52f) * 1.24f));
                    v.Poly(hex, Vg.Col(255, 206, 84), Vg.Col(166, 92, 24), 0.55f);
                    v.Ellipse(x, y, 0.76f, 0.66f, Vg.Col(232, 140, 28));
                    v.Ellipse(x - 0.26f, y - 0.3f, 0.26f, 0.16f, White);
                }

                Whip(v, -6, -6.4f, 2.8f);
                Strawberry(v, -0.4f, -9.4f, 4);
                Leaf(v, 2.4f, -7, 3.4f, -0.5f, Herb);
                HoneyBee(v.At(new Vector2(11.6f, -13 + MathF.Sin(time * 3)), 0, 0.66f), -1, time);

                // Almendra fileteada al pie.
                for (var i = -4; i <= 4; i++)
                {
                    var q = i / 4.4f;
                    v.At(new Vector2(q * 12, 9.8f + (2.6f * MathF.Sqrt(1 - (q * q)))), i * 0.34f).Ellipse(0, 0, 1.2f, 0.62f, Vg.Col(255, 242, 214), Vg.Col(170, 108, 60), 0.45f);
                }

                break;
            }

            case "melon_sorbet":
            {
                var rind = Vg.Col(86, 190, 150);
                var flesh = Vg.Col(196, 250, 206);
                Table(v, 0, 13.8f, 10);
                Skin(v, rind, 1.4f, new(-13.6f, 0), new(-6, 3.4f), new(6, 3.4f), new(13.6f, 0), new(11.8f, 7.4f), new(6.4f, 12.8f), new(0, 14), new(-6.4f, 12.8f), new(-11.8f, 7.4f));

                // La red de la corteza.
                for (var i = -4; i <= 4; i++)
                {
                    var q = i / 4.6f;
                    v.Stroke(q * 13.4f, 1.6f + (3.6f * MathF.Sqrt(1 - (q * q))), q * 12.8f, 8, q * 5, 13.2f, Clear(i % 2 == 0 ? Vg.Lighten(rind, 0.55f) : Vg.Darken(rind, 0.26f), 0.8f), i % 2 == 0 ? 0.9f : 1.3f, 0.2f);
                }

                foreach (var (y, w, d) in new[] { (5.4f, 11.6f, 4.4f), (8.8f, 9, 3.4f) })
                    v.Stroke(-w, y - 1.4f, 0, y + d, w, y - 1.4f, Clear(Vg.Lighten(rind, 0.55f), 0.55f), 0.6f, 0.2f);
                Shine(v, -11.4f, 4, -10.4f, 8.4f, -6, 11.6f, 0.9f, 0.7f);
                v.Ellipse(0, 0, 13.6f, 4.8f, Vg.Lighten(rind, 0.2f), L, 1.2f);
                v.Ellipse(0, 0.1f, 12.7f, 4.3f, flesh);
                v.Ellipse(0, 0.6f, 11, 3.4f, Vg.Darken(flesh, 0.18f));
                v.Ellipse(0, 0.9f, 10.6f, 3.1f, Vg.Col(255, 236, 170));

                // Cucharilla de plata.
                v.Line(7.6f, -1, 13.4f, -13, Vg.Col(84, 88, 116), 2.2f);
                v.Line(7.6f, -1, 13.4f, -13, Vg.Col(214, 222, 238), 1.4f);
                v.Line(7.4f, -1.4f, 13, -12.8f, White, 0.4f);
                v.Circle(13.6f, -13.4f, 1.3f, Vg.Col(214, 222, 238), Vg.Col(84, 88, 116), 0.6f);
                foreach (var (x, y, r1, c, seed) in new[] { (-5.4f, -2.6f, 5.4f, Vg.Col(150, 236, 180), 3), (5f, -2.4f, 5.2f, Vg.Col(255, 240, 150), 5), (0f, -8.2f, 5.4f, Vg.Col(206, 252, 226), 7) })
                {
                    // Bola de sorbete: el faldón rugoso y los cristales de hielo.
                    Under(v, x, y + (r1 * 0.6f), r1, r1 * 0.5f, 0.3f);
                    v.Circle(x, y, r1, c, L, 1.1f);
                    for (var i = 0; i < 9; i++)
                        v.Ellipse(x + ((i - 4) * r1 * 0.24f), y + (r1 * 0.78f) - (MathF.Abs(i - 4) * r1 * 0.05f), r1 * 0.2f, r1 * 0.16f, Vg.Lighten(c, 0.12f), Clear(Vg.Darken(c, 0.4f), 0.8f), 0.4f);
                    for (var i = 0; i < 4; i++)
                        v.Stroke(x - (r1 * 0.5f), y - (r1 * 0.3f) + (i * r1 * 0.24f), x, y - (r1 * 0.44f) + (i * r1 * 0.24f), x + (r1 * 0.66f), y - (r1 * 0.2f) + (i * r1 * 0.2f), Clear(i % 2 == 0 ? White : Vg.Darken(c, 0.24f), 0.45f), r1 * 0.09f, 0.1f);
                    Specks(v, x, y, r1 * 0.8f, r1 * 0.7f, 16, Clear(White, 0.9f), 0.26f, seed);
                    Wet(v, x - (r1 * 0.42f), y - (r1 * 0.46f), r1 * 0.24f, r1 * 0.14f, -0.6f);
                }

                foreach (var (x, y, c) in new[] { (-9.4f, 1.8f, Vg.Col(255, 170, 90)), (-1.4f, 2.6f, Vg.Col(160, 226, 130)), (3f, 2.8f, Vg.Col(255, 170, 90)), (9.6f, 1.6f, Vg.Col(160, 226, 130)) })
                    Berry(v, x, y, 1.7f, c);
                Wheel(v, -8.8f, -7.6f, 4, Vg.Col(255, 206, 44), Vg.Col(255, 240, 124), 0.3f);
                Leaf(v, 0.4f, -12.8f, 5.4f, -0.8f, Herb);
                Leaf(v, 0.4f, -12.8f, 5, -2.2f, Vg.Lighten(Herb, 0.14f));
                Glint(v, 5, -11, 1.4f + (Twinkle(time, 2) * 1.4f), White);
                break;
            }

            case "pineapple_rice":
            {
                // Media piña como barca, con su penacho a la derecha.
                var rind = Vg.Col(228, 158, 48);
                Table(v, -1, 13.2f, 12);
                for (var i = 0; i < 9; i++)
                {
                    var a = -1.25f + (i * 0.3f);
                    var len = 9.4f - (MathF.Abs(i - 4) * 0.7f);
                    MogPainter.Feather(v, new Vector2(9.6f, 4.6f), new Vector2(9.6f + (MathF.Cos(a) * len), 4.6f + (MathF.Sin(a) * len)), 1.7f, i % 3 == 0 ? Herb : i % 3 == 1 ? Vg.Col(70, 146, 84) : Vg.Col(96, 172, 96), L, 0.8f);
                }

                Skin(v, rind, 1.4f, new(-14.6f, 1), new(-6, 4.4f), new(4, 4.4f), new(11.4f, 1.4f), new(11.2f, 7), new(5, 11.8f), new(-4, 13), new(-11.4f, 9.4f));

                // Los ojos de la piña, cada uno con su punta.
                for (var row = 0; row < 3; row++)
                {
                    for (var i = 0; i < 7 - row; i++)
                    {
                        var (x, y) = (-11 + (i * 3.5f) + (row * 1.75f), 5 + (row * 2.7f) - (MathF.Abs(i - 3 + (row * 0.5f)) * 0.42f));
                        if (x > 9.6f - row)
                            continue;
                        v.Poly(new Vector2[] { new(x - 1.6f, y), new(x, y - 1.3f), new(x + 1.6f, y), new(x, y + 1.3f) }, Vg.Lighten(rind, 0.2f), Vg.Darken(rind, 0.42f), 0.55f);
                        v.Tri(x - 0.4f, y + 0.3f, x + 0.4f, y + 0.3f, x + 0.1f, y - 0.9f, Vg.Col(146, 92, 34));
                        v.Ellipse(x - 0.6f, y - 0.4f, 0.4f, 0.2f, Clear(White, 0.8f));
                    }
                }

                v.Ellipse(-1.7f, 1.4f, 13, 4.4f, Vg.Col(255, 216, 72), L, 1.2f);
                v.Arc(-1.7f, 1.4f, 12.2f, 3.9f, 3.4f, 4.6f, Clear(White, 0.9f), 0.6f);
                v.Ellipse(-1.7f, 1.8f, 11.4f, 3.4f, Vg.Col(222, 158, 40));
                Skin(v, Vg.Col(255, 230, 164), 1, new(-12, 2), new(-9.4f, -4.4f), new(-2, -8), new(5.4f, -4.8f), new(9, 1.6f), new(4, 4.4f), new(-6, 4.6f));
                for (var i = 0; i < 54; i++)
                {
                    var (s, c) = MathF.SinCos(i * 2.4f);
                    var k = MathF.Sqrt((i + 0.5f) / 54);
                    var (x, y) = (-1.6f + (c * k * 9.4f), -0.8f + (s * k * 5));
                    if (y < -3.6f && MathF.Abs(x + 2) > 6)
                        continue;
                    var g = v.At(new Vector2(x, y), Rnd(i, 104) * 3);
                    g.Ellipse(0.12f, 0.22f, 0.92f, 0.44f, Vg.Col(206, 150, 70, 220));
                    g.Ellipse(0, 0, 0.86f, 0.36f, i % 5 == 0 ? Vg.Col(255, 226, 130) : Vg.Col(255, 252, 238));
                }

                foreach (var (x, y, a) in new[] { (-6.4f, -1.6f, 0.3f), (1.6f, -4f, -0.3f), (5.4f, 0f, 0.4f), (-1f, 1.8f, 0.1f) })
                    Chunk(v, x, y, 1.9f, Vg.Col(255, 206, 60), a);
                foreach (var (x, y) in new[] { (-3f, -2f), (-4.4f, -5.2f), (2.8f, 0.4f), (-8.4f, 1.4f), (5.6f, -3f) })
                {
                    v.Ellipse(x, y, 1.4f, 1, Vg.Col(152, 52, 48), L, 0.55f);
                    v.Ellipse(x - 0.4f, y - 0.34f, 0.44f, 0.2f, Clear(White, 0.9f));
                }

                foreach (var (x, y) in new[] { (-6f, 1.6f), (0.8f, -1.4f), (3.8f, 2.4f), (-1.6f, -4.8f) })
                    Berry(v, x, y, 0.85f, Vg.Col(120, 196, 76));
                Leaf(v, 1, -7.4f, 5, -0.3f, Herb);
                Leaf(v, -4, -7.4f, 4.4f, -2.8f, Vg.Lighten(Herb, 0.14f));
                MogPainter.Blossom(v, -1.6f, -9, 3.6f, Vg.Col(252, 228, 110), Vg.Col(255, 150, 60), L);
                Steam(v, -9, -6, time);
                break;
            }

            case "spring_salad":
            {
                var bowl = Vg.Col(255, 176, 202);
                Table(v, 0, 14, 10);
                v.Ellipse(0, 1.2f, 14.6f, 4.6f, Vg.Darken(bowl, 0.4f), L, 1.1f);
                Greens(v, -8.4f, -2.8f, 5.8f, Vg.Col(130, 200, 88));
                Greens(v, 8.4f, -2.8f, 5.8f, Vg.Col(108, 186, 84), 3);
                Greens(v, 0, -5, 6.4f, Vg.Col(160, 220, 104), 5);
                Coin(v, -5.4f, -4.4f, 3.5f, Vg.Col(240, 74, 130), White, 0.9f);
                Coin(v, 4.2f, -5.6f, 3.5f, Vg.Col(240, 74, 130), White, 0.9f);
                Coin(v, 0.2f, -2, 3.2f, Vg.Col(240, 74, 130), White, 0.86f);

                // Espárragos.
                foreach (var (x, a) in new[] { (-10.4f, -0.5f), (-9f, -0.3f) })
                {
                    var e = v.At(new Vector2(x, -2), a);
                    var green = Vg.Col(118, 180, 74);
                    e.Line(0, 1, 0, -8, L, 2.7f);
                    e.Line(0, 1, 0, -8, green, 1.8f);
                    e.Line(-0.4f, 1, -0.4f, -7, Clear(White, 0.6f), 0.4f);
                    foreach (var y in new[] { -2f, -4.6f })
                        e.Tri(-0.7f, y, 0.7f, y, 0, y - 1.6f, Vg.Darken(green, 0.3f));
                    Skin(e, Vg.Darken(green, 0.14f), 0.7f, new(-1.3f, -7), new(-0.9f, -9.4f), new(0, -11), new(0.9f, -9.4f), new(1.3f, -7), new(0, -6.4f));
                    e.Stroke(-0.8f, -7.4f, 0, -8.4f, 0.7f, -9.2f, Vg.Lighten(green, 0.5f), 0.4f);
                }

                // Vaina abierta con sus guisantes.
                Under(v, 8.8f, -2, 4.4f, 1.8f);
                Skin(v, Vg.Col(96, 174, 68), 0.9f, new(4, -1), new(7.8f, -3.8f), new(13.4f, -6.2f), new(11, -1), new(6.8f, 0.8f));
                Skin(v, Vg.Col(176, 226, 128), 0, new(5, -1), new(8, -3), new(12.4f, -5.2f), new(10.4f, -1.6f), new(7, 0));
                for (var i = 0; i < 4; i++)
                    Berry(v, 6.6f + (i * 1.7f), -1.1f - (i * 0.95f), 1.15f, Vg.Col(138, 212, 82));
                Slice(v, -3, 0.4f, 2.5f, 0.76f, Red);
                Egg(v, 3.8f, -0.4f, 2.8f, 0.2f);
                Skin(v, bowl, 1.4f, new(-15, 0.6f), new(-6, 4), new(6, 4), new(15, 0.6f), new(13.6f, 7.4f), new(8, 12.8f), new(0, 14), new(-8, 12.8f), new(-13.6f, 7.4f));
                v.Stroke(-14.2f, 1.6f, 0, 6.8f, 14.2f, 1.6f, White, 1.1f, 0.6f);
                Shine(v, -13, 4.4f, -12, 9, -7.4f, 11.8f, 0.9f);
                v.Stroke(13, 5, 11.4f, 9, 7, 12, Clear(Vg.Lighten(bowl, 0.7f), 0.8f), 0.7f);

                // Rama de cerezo pintada.
                v.Stroke(-10.4f, 10, -2, 7.4f, 10.4f, 7.4f, Vg.Col(150, 92, 84), 0.8f, 0.3f);
                foreach (var (x, y, r1) in new[] { (-6.8f, 8.6f, 2.1f), (0.4f, 9.6f, 2.6f), (7.6f, 8f, 2.1f) })
                    MogPainter.Blossom(v, x, y, r1, White, Vg.Col(255, 110, 150), Vg.Col(206, 92, 134));
                foreach (var (x, y) in new[] { (-3.4f, 6.8f), (4f, 6.6f), (-10.6f, 7f), (10.6f, 5.8f) })
                    v.Ellipse(x, y, 0.8f, 0.55f, White);
                for (var i = 0; i < 3; i++)
                {
                    var f = ((time * 0.24f) + (i * 0.34f)) % 1;
                    var petal = v.At(new Vector2(-10 + (i * 9) + (MathF.Sin((time * 2) + i) * 2), -15 + (f * 16)), time + i);
                    petal.Ellipse(0, 0, 1.3f, 0.8f, Vg.Col(255, 170, 200, (int)(230 * MathF.Sin(f * MathF.PI))));
                }

                break;
            }

            case "summer_skewers":
                Dishware(v, 9.6f, 15.8f, Vg.Col(255, 224, 134), Vg.Col(232, 116, 62));
                for (var i = 0; i < 5; i++)
                    Ruffle(v, new Vector2(-4 + (i * 2.4f), 9.4f), new Vector2(-10.6f + (i * 5.4f), i % 2 == 0 ? 12.4f : 7), 2.2f, i % 2 == 0 ? Vg.Col(104, 180, 76) : Vg.Col(140, 206, 96), i);
                for (var i = 0; i < 2; i++)
                {
                    var e = v.At(new Vector2(i == 0 ? -4.8f : 5, i == 0 ? 1.6f : -0.4f), -1.02f);
                    e.Line(-15.4f, 0, 16.6f, 0, Vg.Mix(L, Oak, 0.2f), 2);
                    e.Line(-15.4f, 0, 16.6f, 0, Vg.Col(236, 196, 136), 1.2f);
                    for (var j = 0; j < 4; j++)
                    {
                        var x = -9 + (j * 6);
                        Under(e, x, 1, 2.8f, 3.6f, 0.4f);
                        if ((j + i) % 3 == 0)
                        {
                            // Rueda de maíz asado, grano a grano.
                            Round(e, x - 2.7f, -3.8f, x + 2.7f, 3.8f, 1.2f, Vg.Col(214, 142, 34), L, 1.1f);
                            for (var q = 0; q < 12; q++)
                            {
                                var (gx, gy) = (x - 1.7f + ((q % 3) * 1.7f), -2.8f + ((q / 3) * 1.9f));
                                var burnt = Rnd(q, 140 + j + i) > 0.7f;
                                e.Ellipse(gx, gy, 0.84f, 0.92f, burnt ? Vg.Col(222, 142, 40) : Vg.Col(255, 220, 84), Vg.Col(168, 96, 20), 0.4f);
                                e.Ellipse(gx - 0.24f, gy - 0.34f, 0.3f, 0.24f, White);
                            }
                        }
                        else if ((j + i) % 3 == 1)
                        {
                            // Calabacín con las marcas de la parrilla.
                            Round(e, x - 2.5f, -3.6f, x + 2.5f, 3.6f, 1.3f, Vg.Col(76, 148, 66), L, 1.1f);
                            Round(e, x - 1.8f, -2.8f, x + 1.8f, 2.8f, 1, Vg.Col(222, 242, 172), 0, 0);
                            foreach (var q in new[] { -1.5f, 0.3f, 2f })
                                e.Stroke(x - 1.6f, q - 0.5f, x, q, x + 1.6f, q + 0.4f, Clear(Vg.Col(120, 66, 34), 0.85f), 0.6f);
                            Shine(e, x - 1.9f, 2, x - 2.1f, 0, x - 1.8f, -2.4f, 0.4f);
                        }
                        else
                        {
                            Berry(e, x, 0, 3.4f, Red);
                            e.Stroke(x - 1, 1.6f, x + 0.2f, 2.2f, x + 1.4f, 1.4f, Clear(Vg.Col(110, 30, 30), 0.6f), 0.6f);
                        }
                    }
                }

                // Salsita en su cuenco.
                v.Ellipse(11, 10.6f, 3.6f, 2, Vg.Col(206, 92, 60), L, 0.9f);
                v.Ellipse(11, 10, 3.5f, 1.6f, Vg.Col(255, 236, 206), Vg.Col(160, 90, 60), 0.4f);
                v.Ellipse(11, 10.1f, 2.8f, 1.1f, Vg.Col(250, 170, 60));
                v.Ellipse(10.2f, 9.8f, 0.8f, 0.24f, White);
                Specks(v, 0, 10, 9, 2.2f, 12, Vg.Col(150, 60, 40), 0.3f, 2);
                Steam(v, 1, -11, time);
                break;

            case "pumpkin_soup":
            {
                // Servida en la propia calabaza.
                var shell = Vg.Col(244, 136, 40);
                var soup = Vg.Col(255, 180, 74);
                Table(v, 0, 14, 13);
                var lid = v.At(new Vector2(12, 9.6f), 0.5f, 0.66f);
                Skin(lid, shell, 1.5f, new(-7, 1), new(-4, -3), new(4, -3), new(7, 1), new(0, 3));
                foreach (var q in new[] { -3.6f, 0f, 3.6f })
                    lid.Stroke(q * 0.4f, -3, q, -1, q * 1.4f, 1.8f, Clear(Vg.Darken(shell, 0.36f), 0.8f), 0.7f);
                lid.Stroke(0, -2, 0, -6, 3.4f, -7.4f, L, 3.8f, 0.8f);
                lid.Stroke(0, -2, 0, -6, 3.4f, -7.4f, Vg.Col(132, 156, 76), 2.4f, 0.8f);
                v.Ellipse(-1, 6, 13, 8.4f, Vg.Mix(L, shell, 0.2f));
                foreach (var (x, w, d) in new[] { (-9f, 4.4f, 0.24f), (7f, 4.4f, 0.3f), (-5.4f, 5.2f, 0.1f), (3.4f, 5.2f, 0.16f), (-1f, 5.2f, 0f) })
                {
                    var h = 7.9f - (MathF.Abs(x + 1) * 0.12f);
                    v.Ellipse(x, 6, w, h, Vg.Darken(shell, d), Vg.Mix(L, shell, 0.36f), 0.8f);
                    v.Stroke(x - (w * 0.5f), 1.4f, x - (w * 0.76f), 6, x - (w * 0.4f), 11, Clear(Vg.Lighten(shell, 0.6f), 0.65f - d), 0.9f, 0.1f);
                    v.Stroke(x + (w * 0.3f), 2, x + (w * 0.5f), 6, x + (w * 0.24f), 11.6f, Clear(Vg.Darken(shell, 0.4f), 0.35f), 0.7f, 0.1f);
                }

                v.Ellipse(-1, -0.6f, 11.4f, 4.4f, Vg.Col(255, 214, 130), L, 1.2f);
                v.Arc(-1, -0.6f, 10.8f, 4, 3.3f, 4.6f, White, 0.5f);
                v.Ellipse(-1, -0.2f, 10, 3.5f, Vg.Col(176, 82, 26));
                v.Ellipse(-1, 0.2f, 9.7f, 3.1f, soup);
                v.Soft(-4, -0.4f, 5, 1.2f, Vg.Col(255, 236, 170), 0.8f);

                // Espiral de nata.
                for (var i = 0; i < 3; i++)
                    v.Arc(1.8f, 0.3f, 4.8f - (i * 1.5f), 1.6f - (i * 0.5f), 0.3f + (i * 0.6f), 5.4f + (i * 0.6f), Cream, 0.8f);
                foreach (var a in new[] { 0.6f, 2.2f, 3.9f, 5.3f })
                    v.Line(1.8f + (MathF.Cos(a) * 1), 0.3f + (MathF.Sin(a) * 0.3f), 1.8f + (MathF.Cos(a) * 5), 0.3f + (MathF.Sin(a) * 1.7f), Clear(soup, 0.9f), 0.4f);
                Shroom(v, -5.8f, 0.6f, 3.6f, 3.8f, Vg.Col(186, 112, 66), 0, false);
                Shroom(v, -8, 0.8f, 2.4f, 2.6f, Vg.Col(206, 138, 84), 0, false);
                foreach (var (x, y, a) in new[] { (6f, -0.8f, 0.3f), (4.4f, 1.8f, -0.3f), (-1.4f, 2.2f, 0.2f), (-0.4f, -1.6f, -0.2f), (7.4f, 0.8f, 0.6f) })
                {
                    var s = v.At(new Vector2(x, y), a);
                    s.Ellipse(0, 0, 1.05f, 0.56f, Vg.Col(160, 206, 104), Vg.Col(66, 98, 40), 0.45f);
                    s.Ellipse(-0.3f, -0.16f, 0.34f, 0.12f, White);
                }

                Leaf(v, 1.6f, 0, 4.8f, -1.1f, Herb);
                Leaf(v, 1.6f, 0, 4, -2, Vg.Lighten(Herb, 0.14f));

                // Carita tallada sonriente, iluminada por dentro.
                var glow = Vg.Col(255, 226, 120);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Soft(-1 + (s * 4), 6, 2, 2.2f, glow, 0.6f);
                    v.Ellipse(-1 + (s * 4), 6, 1.3f, 1.7f, Vg.Col(96, 38, 22), Vg.Mix(L, shell, 0.2f), 0.5f);
                    v.Ellipse(-1.4f + (s * 4), 5.4f, 0.5f, 0.6f, White);
                    v.Soft(-1 + (s * 6.4f), 8, 1.4f, 0.9f, Vg.Col(255, 96, 70), 0.7f);
                }

                Skin(v, Vg.Col(96, 38, 22), 0.5f, new(-3.6f, 8), new(-1, 8.8f), new(1.6f, 8), new(0.6f, 10), new(-1, 10.6f), new(-2.6f, 10));
                v.Poly(new Vector2[] { new(-1.8f, 8.7f), new(-0.4f, 8.7f), new(-0.6f, 9.5f), new(-1.6f, 9.5f) }, shell);
                Steam(v, 0, -5, time);
                break;
            }

            case "winter_hotpot":
            {
                var clay = Vg.Col(80, 106, 170);
                var soup = Vg.Col(250, 206, 218);
                Table(v, 0, 14.6f, 12);
                v.Ellipse(0, 13.8f, 11.4f, 2.6f, Vg.Darken(Oak, 0.24f), L, 1);
                v.Ellipse(0, 13.2f, 11.2f, 2.4f, Oak);
                foreach (var s in new[] { -1, 1 })
                {
                    Skin(v, Vg.Darken(clay, 0.1f), 1.1f, new(s * 12.6f, -0.6f), new(s * 16, 0), new(s * 17, 2), new(s * 15.6f, 4.4f), new(s * 12.4f, 4));
                    v.Stroke(s * 13.4f, 0.6f, s * 15, 0.6f, s * 16, 1.8f, Clear(Vg.Lighten(clay, 0.6f), 0.9f), 0.6f);
                }

                Basin(v, -1.8f, 14.4f, 13.6f, clay, soup);
                Greens(v, -8, -3.4f, 4.4f, Vg.Col(206, 232, 196));
                Coin(v, -1.6f, -5, 3.6f, Vg.Col(150, 26, 78), Vg.Col(222, 76, 128), 0.86f);
                Greens(v, 8.6f, -3, 3.8f, Vg.Col(196, 226, 186), 3);

                // Seta con estrella tallada, tofu y langostino.
                Under(v, 4, -4, 3, 2);
                v.Ellipse(4, -4.6f, 3.2f, 2.4f, Vg.Col(158, 98, 62), L, 0.9f);
                for (var i = 0; i < 3; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.PI / 3) + 0.4f);
                    v.Line(4 - (c * 1.8f), -4.8f - (s * 1.3f), 4 + (c * 1.8f), -4.8f + (s * 1.3f), Vg.Col(255, 240, 212), 0.7f);
                }

                Chunk(v, 0.8f, -1.8f, 2.4f, Vg.Col(255, 246, 222), 0.1f);
                Coin(v, -5, -1.2f, 2.8f, Vg.Col(255, 132, 44), Vg.Col(255, 176, 90), 0.74f);
                Chunk(v, 5.6f, -1, 2.3f, Vg.Col(214, 116, 176), -0.2f);
                Broth(v, -1.8f, 14.4f, soup);
                foreach (var (x, y) in new[] { (-2.4f, 0.8f), (3f, 1.2f), (8.6f, 0f), (-8.8f, 0.2f) })
                    v.Ellipse(x, y, 0.9f, 0.5f, 0, Vg.Col(96, 178, 88), 0.5f);
                for (var i = 0; i < 5; i++)
                {
                    var f = ((time * 0.9f) + (i * 0.21f)) % 1;
                    v.Circle(-8 + (i * 4), 0.7f + (i % 2 * 0.8f), 0.4f + (f * 0.9f), Clear(White, 0.3f * (1 - f)), Clear(White, 1 - f), 0.4f);
                }

                // Copos de nieve pintados, con sus barbas.
                v.Stroke(-13.2f, 4, 0, 9.4f, 13.2f, 4, Vg.Lighten(clay, 0.6f), 0.6f, 0.4f);
                foreach (var (x, y, r1) in new[] { (0f, 9.2f, 2.5f), (-7f, 7.6f, 1.9f), (7f, 7.6f, 1.9f) })
                {
                    for (var i = 0; i < 6; i++)
                    {
                        var a = i * MathF.PI / 3;
                        var (s, c) = MathF.SinCos(a);
                        var ink = Vg.Col(232, 244, 255);
                        v.Line(x, y, x + (c * r1), y + (s * r1), ink, 0.55f);
                        foreach (var d in new[] { -0.7f, 0.7f })
                            v.Line(x + (c * r1 * 0.58f), y + (s * r1 * 0.58f), x + (c * r1 * 0.58f) + (MathF.Cos(a + d) * r1 * 0.34f), y + (s * r1 * 0.58f) + (MathF.Sin(a + d) * r1 * 0.34f), ink, 0.45f);
                    }
                }

                foreach (var (x, y) in new[] { (-3.6f, 7.4f), (3.6f, 7.4f), (-10f, 5.4f), (10f, 5.4f), (-4f, 10.8f), (4f, 10.8f) })
                    v.Circle(x, y, 0.4f, Vg.Col(232, 244, 255));
                Steam(v, 0, -9, time);
                break;
            }

            default:
                PlainDish(v, r, time);
                break;
        }
    }

    /// <summary>Cucharón de miel que va soltando un hilo dorado.</summary>
    private static void HoneyPour(Vg v, float x, float y, float fall, float time)
    {
        var honey = Vg.Col(250, 170, 40);
        var sway = MathF.Sin(time * 1.6f) * 0.5f;

        // El hilo, ancho arriba y fino abajo, con los pliegues que hace al caer.
        v.Stroke(x, y, x + (sway * 1.4f), y + (fall * 0.5f), x + sway, y + fall, Vg.Darken(honey, 0.42f), 2.5f, 0.5f);
        v.Stroke(x, y, x + (sway * 1.4f), y + (fall * 0.5f), x + sway, y + fall, honey, 1.7f, 0.5f);
        v.Stroke(x - 0.35f, y + 1, x - 0.35f + (sway * 1.4f), y + (fall * 0.5f), x + sway - 0.2f, y + (fall * 0.92f), Clear(Vg.Col(255, 246, 196), 0.95f), 0.5f);
        for (var i = 0; i < 3; i++)
            v.Ellipse(x + sway, y + fall - (i * 0.75f), 1.7f - (i * 0.4f), 0.62f, Vg.Lighten(honey, 0.12f * i), Vg.Darken(honey, 0.42f), 0.35f);

        // Mango torneado.
        v.Line(x + 2.4f, y - 0.8f, x + 13, y - 3.6f, Vg.Mix(L, Oak, 0.2f), 2.5f);
        v.Line(x + 2.4f, y - 0.8f, x + 13, y - 3.6f, Vg.Col(214, 156, 96), 1.6f);
        v.Line(x + 2.6f, y - 1.2f, x + 12.8f, y - 3.9f, Vg.Col(255, 222, 170), 0.45f);
        v.Circle(x + 13.2f, y - 3.7f, 1.3f, Vg.Col(214, 156, 96), Vg.Mix(L, Oak, 0.2f), 0.6f);
        for (var i = 4; i >= 0; i--)
        {
            // Los discos, con miel entre uno y otro.
            var d = v.At(new Vector2(x + (i * 1.15f) - 1.8f, y - (i * 0.3f) + 0.3f), -0.26f);
            var r1 = 2.7f - (MathF.Abs(i - 2) * 0.42f);
            d.Ellipse(0, 0, 0.85f, r1, Vg.Col(206, 146, 86), Vg.Mix(L, Oak, 0.2f), 0.5f);
            d.Ellipse(-0.1f, r1 * 0.24f, 0.75f, r1 * 0.72f, honey);
            d.Ellipse(-0.24f, -r1 * 0.3f, 0.2f, r1 * 0.3f, Clear(White, 0.9f));
        }
    }

    /// <summary>Una receta sin dibujo propio: su vajilla con los dos primeros ingredientes encima.</summary>
    private static void PlainDish(Vg v, RecipeDef r, float time)
    {
        var main = r.Needs[0].Crop;
        var side = r.Needs.Length > 1 ? r.Needs[1].Crop : main;
        var hue = (GardenCatalog.Get(main) ?? GardenCatalog.Get(side))?.Hue ?? 0.1f;
        var tint = Vg.Hsv(hue, 0.5f, 0.95f);
        if (r.Style == DishStyle.Plate)
            Dishware(v, 7, 16, China, tint);
        else
            Basin(v, -1.6f, 15, 14, Cream, tint);
        Piece(v.At(new Vector2(-4, -1), 0, 0.46f), main, time);
        Piece(v.At(new Vector2(6, 0), 0, 0.36f), side, time + 1);
        if (r.Style != DishStyle.Plate)
            Broth(v, -1.6f, 15, tint);
        if (r.Style == DishStyle.Bowl)
            Steam(v, 0, -9, time);
    }

    private static void Piece(Vg v, string item, float time)
    {
        if (LakeCatalog.IsFishItem(item))
            FishPainter.Item(v, item, 0);
        else
            Produce(v, item, time);
    }
}
