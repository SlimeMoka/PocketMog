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
                var soup = Vg.Col(250, 186, 96);
                Basin(v, -2, 15, 13, Vg.Col(255, 236, 206), soup);
                Greens(v, 8, -4, 4.4f, Herb);
                Coin(v, -8, -2.4f, 3.6f, Vg.Col(255, 136, 50), Vg.Col(255, 172, 86), 0.74f);
                Chunk(v, -1, -4, 3.2f, Vg.Col(252, 222, 136), 0.24f);
                Coin(v, 3, -1.4f, 3, Vg.Col(255, 136, 50), Vg.Col(255, 172, 86), 0.74f);
                Broth(v, -2, 15, soup);
                for (var i = 0; i < 5; i++)
                    v.Circle(-6 + (i * 3), 0.6f + (i % 2), 0.7f, Vg.Col(94, 170, 70));
                foreach (var i in new[] { -1, 0, 1 })
                    Sprig(v, i * 5.4f, 8.6f - (MathF.Abs(i) * 1.2f), 4.2f, -1.57f + (i * 0.4f), i == 0 ? Vg.Col(255, 140, 60) : Herb);
                Steam(v, -1, -8, time);
                break;
            }

            case "tomato_salad":
                Dishware(v, 5.4f, 16, China, Red);
                for (var i = 0; i < 7; i++)
                {
                    var (s, c) = MathF.SinCos(3.5f + (i * 0.9f));
                    Slice(v, c * 8.4f, 4.6f + (s * 3.6f), 4.2f, 0.72f, i % 2 == 0 ? Red : Vg.Col(255, 104, 74));
                }

                Greens(v, 0, 1, 5.4f, Herb);
                Slice(v, 0.4f, -1.6f, 4, 0.78f, Red);
                Skin(v, Cream, 0.9f, new(4.6f, 1.6f), new(6.4f, -1.6f), new(8, 1.4f), new(6.4f, 2.8f));
                Skin(v, Cream, 0.9f, new(-7.6f, 6.4f), new(-6, 3.6f), new(-4.4f, 6), new(-6, 7.4f));
                Sprig(v, 0, -3, 6, -1, Vg.Col(76, 166, 78));
                Sprig(v, 0, -3, 5.4f, -2.3f, Vg.Col(104, 186, 84));
                foreach (var (x, y) in new[] { (11.6f, 6.6f), (-11f, 8f), (3f, 9.4f) })
                    v.Circle(x, y, 0.9f, Vg.Col(248, 206, 80), Vg.Col(196, 140, 40), 0.5f);
                break;

            case "farm_stew":
            {
                var pot = Vg.Col(178, 100, 70);
                var soup = Vg.Col(190, 112, 62);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Arc(s * 14, 1.4f, 3, 2.6f, 0, MathF.Tau, L, 3.4f);
                    v.Arc(s * 14, 1.4f, 3, 2.6f, 0, MathF.Tau, Vg.Darken(pot, 0.1f), 1.6f);
                }

                Basin(v, -2, 14, 14, pot, soup);
                Greens(v, -7, -3.4f, 4.6f, Vg.Col(150, 206, 108));
                Chunk(v, -0.6f, -3.6f, 3.4f, Vg.Col(246, 212, 130), -0.2f);
                Chunk(v, 6.6f, -3.4f, 3, Vg.Col(218, 112, 180), 0.3f);
                Chunk(v, 2.6f, -1, 2.4f, Vg.Col(150, 86, 58), 0.1f);
                Broth(v, -2, 14, soup);
                Sprig(v, 1, -5, 4.6f, -1.2f, Herb);
                v.Curve(-12.6f, 4.4f, 0, 7.6f, 12.6f, 4.4f, Vg.Lighten(pot, 0.4f), 1.4f);
                for (var i = -2; i <= 2; i++)
                    v.Circle(i * 4.2f, 9 - (MathF.Abs(i) * 0.8f), 0.9f, Vg.Lighten(pot, 0.5f));
                Steam(v, 0, -8, time);
                break;
            }

            case "fruit_tart":
            {
                var crust = Vg.Col(232, 172, 96);
                Dishware(v, 7.4f, 15.6f, China, Vg.Col(250, 170, 190));
                Span<Vector2> rim = stackalloc Vector2[26];
                for (var i = 0; i < rim.Length; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / rim.Length);
                    var k = i % 2 == 0 ? 13.6f : 12.4f;
                    rim[i] = new Vector2(c * k, 3.4f + (s * k * 0.52f));
                }

                v.Ellipse(0, 6, 12.4f, 6, Vg.Darken(crust, 0.24f), L, 1.3f);
                v.Fan(new Vector2(0, 3), rim, crust, L, 1.4f);
                v.Ellipse(0, 2.4f, 10.8f, 5, Vg.Col(255, 230, 140), Vg.Darken(crust, 0.3f), 1);
                for (var i = 0; i < 6; i++)
                {
                    // Gajos de manzana en abanico.
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 6) + 0.4f);
                    var p = v.At(new Vector2(c * 7, 2 + (s * 3)), MathF.Atan2(s, c) + 1.2f);
                    p.Ellipse(0, 0, 3.4f, 1.6f, Vg.Col(255, 244, 206), L, 0.9f);
                    p.Curve(-3, -0.4f, 0, -1.8f, 3, -0.4f, Red, 1.1f);
                }

                foreach (var (x, y, k) in new[] { (-3.6f, -0.4f, 3f), (3.6f, -0.2f, 3f), (0f, 2.6f, 3f), (0.2f, -3.4f, 3.4f) })
                    Strawberry(v, x, y, k);
                Wheel(v, 8.4f, -0.6f, 3, Vg.Col(255, 214, 64), Vg.Col(255, 240, 120), 0.2f, 0.8f);
                v.Curve(-9, 0.6f, -6, -2, -2, -2.4f, Vg.Col(255, 255, 255, 170), 1);
                Sprig(v, -7, -0.4f, 4.6f, -2.2f, Herb);
                break;
            }

            case "orange_juice":
            {
                var juice = Vg.Col(255, 168, 44);
                v.Ellipse(0, 14.6f, 8, 1.7f, Vg.Col(40, 24, 36, 50));
                v.Line(-2, 6, -7, -15, L, 3.4f);
                v.Line(-2, 6, -7, -15, Vg.Col(255, 122, 142), 2);
                for (var i = 0; i < 4; i++)
                    v.Line(-3.8f - (i * 0.7f), -4 - (i * 3), -5.4f - (i * 0.7f), -4.6f - (i * 3), White, 0.9f);
                Skin(v, Vg.Col(232, 246, 255, 215), 1.6f, new(-8.6f, -8), new(8.6f, -8), new(7.8f, 4), new(6.4f, 14), new(-6.4f, 14), new(-7.8f, 4));
                v.Fan(new Vector2(0, 5), new Vector2[] { new(-7.4f, -3.4f), new(-3, -4.4f), new(2, -3), new(7.4f, -4), new(6.8f, 4), new(5.4f, 12.6f), new(-5.4f, 12.6f), new(-6.8f, 4) }, juice);
                v.Fan(new Vector2(0, 10), new Vector2[] { new(-6.4f, 6), new(0, 8), new(6.4f, 6), new(5.4f, 12.6f), new(-5.4f, 12.6f) }, Vg.Col(255, 140, 40));
                foreach (var (x, y, a) in new[] { (-2.4f, -2.4f, 0.3f), (3f, -1f, -0.4f) })
                {
                    var c = v.At(new Vector2(x, y), a);
                    Round(c, -2.6f, -2.4f, 2.6f, 2.4f, 0.8f, Vg.Col(255, 236, 196, 210), White, 0.9f);
                }

                v.Line(-6, -5, -4.8f, 10, Vg.Col(255, 255, 255, 215), 1.5f);
                v.Ellipse(0, -8, 8.6f, 2, Vg.Col(255, 255, 255, 80), L, 1.2f);
                Wheel(v, 7.6f, -9.4f, 5.6f, Vg.Col(255, 156, 40), Vg.Col(255, 196, 90), 0.2f);
                Sprig(v, 3.6f, -13, 5.4f, -2, Herb);
                break;
            }

            case "fish_skewers":
                Dishware(v, 9.4f, 15, Vg.Col(196, 146, 100));
                for (var i = 0; i < 2; i++)
                {
                    var e = v.At(new Vector2(i == 0 ? -4.4f : 5, i == 0 ? 1.6f : -0.6f), -1.02f);
                    e.Line(-15, 0, 16.4f, 0, L, 2.8f);
                    e.Line(-15, 0, 16.4f, 0, Vg.Col(226, 182, 122), 1.5f);
                    Cooked(e.At(new Vector2(2.6f, 0), 0, 0.62f), i == 0 ? Vg.Col(240, 158, 96) : Vg.Col(140, 178, 214), true);
                    Berry(e, -9.4f, 0, 3, Red);
                    Coin(e, 14, 0, 2.6f, Vg.Col(110, 180, 80), Vg.Col(214, 240, 170), 1);
                }

                Wheel(v, 11, 9.6f, 3.4f, Vg.Col(255, 214, 64), Vg.Col(255, 240, 120), 0, 0.7f);
                Greens(v, -11, 9.4f, 3, Herb);
                Steam(v, 0, -10, time);
                break;

            case "kupo_rolls":
            {
                // Tabla con rollitos; uno lleva orejas y pompón.
                v.Ellipse(0, 13.6f, 14, 2, Vg.Col(40, 24, 36, 50));
                Wood(v, -15.6f, 7, 15.6f, 11.6f, Oak, 1.6f);
                foreach (var x in new[] { -11, 11 })
                    Block(v, x - 2, 11.4f, x + 2, 14, 0.8f, Vg.Darken(Oak, 0.2f), 1.1f, false);
                var nori = Vg.Col(62, 104, 80);
                foreach (var (x, y, k) in new[] { (-9.4f, 1.4f, 5.4f), (9.4f, 1.4f, 5.4f), (0f, 0f, 6.8f) })
                {
                    if (x == 0)
                    {
                        foreach (var s in new[] { -1, 1 })
                            v.Tri(s * 5.6f, -2.4f, s * 1.8f, -5.6f, s * 5.8f, -9.4f, nori, L, 1.1f);
                        v.Curve(0, -6, 0.4f, -8.6f, 1.6f, -10, L, 1.4f);
                        Berry(v, 2, -11.8f, 2.6f, Red);
                    }

                    v.Circle(x, y, k, Vg.Darken(nori, 0.12f), L, 1.3f);
                    v.Circle(x, y, k * 0.84f, White);
                    for (var i = 0; i < 9; i++)
                    {
                        var (s, c) = MathF.SinCos(i * 0.7f);
                        v.Line(x + (c * k * 0.66f), y + (s * k * 0.66f), x + (c * k * 0.74f) + 0.6f, y + (s * k * 0.74f), Vg.Col(212, 216, 228), 0.8f);
                    }

                    if (x != 0)
                    {
                        Skin(v, Vg.Col(255, 142, 110), 0.8f, new(x - 2.4f, y + 0.4f), new(x - 0.4f, y - 2.2f), new(x + 2.4f, y - 1), new(x + 1.4f, y + 1.6f));
                        v.Line(x - 1.2f, y - 0.4f, x + 1, y - 0.6f, Vg.Col(255, 210, 190), 0.8f);
                        v.Circle(x + 0.4f, y + 2.6f, 1, Herb, L, 0.6f);
                        continue;
                    }

                    v.Arc(-2.2f, -0.6f, 1.2f, 1.1f, MathF.PI + 0.3f, MathF.Tau - 0.3f, L, 1.1f);
                    v.Arc(2.2f, -0.6f, 1.2f, 1.1f, MathF.PI + 0.3f, MathF.Tau - 0.3f, L, 1.1f);
                    v.Ellipse(0, 1, 1.2f, 0.9f, Red);
                    v.Arc(0, 2, 1.2f, 0.9f, 0.3f, 2.8f, L, 0.9f);
                    v.Ellipse(-3.8f, 1.4f, 1, 0.6f, Vg.Col(255, 170, 180));
                    v.Ellipse(3.8f, 1.4f, 1, 0.6f, Vg.Col(255, 170, 180));
                }

                Chopsticks(v, 15, -15, 4, -8.6f, Vg.Col(214, 92, 84));
                break;
            }

            case "lake_soup":
            {
                var bowl = Vg.Col(92, 152, 218);
                var soup = Vg.Col(255, 238, 200);
                var fin = Vg.Col(126, 186, 214);

                // Cola del pez asomando y la cabeza al otro lado.
                Skin(v, fin, 1.3f, new(7, 0), new(8.4f, -6), new(6.4f, -12.4f), new(10.4f, -10), new(14.6f, -11.4f), new(12, -5.6f), new(11.6f, 0));
                v.Line(9.4f, -3, 8.8f, -9.4f, Vg.Darken(fin, 0.3f), 0.8f);
                v.Line(10, -3, 12, -8.6f, Vg.Darken(fin, 0.3f), 0.8f);
                Basin(v, -1.4f, 15, 13, bowl, soup);
                Skin(v, fin, 1.3f, new(-12, 0), new(-11.4f, -6), new(-7, -9.4f), new(-2.6f, -6), new(-2, 0));
                v.Circle(-7.4f, -5, 1.7f, White, L, 0.9f);
                v.Circle(-7.4f, -5.2f, 0.8f, L);
                v.Arc(-7.2f, -2.4f, 1.6f, 1, 0.2f, 2.9f, L, 1);
                Chunk(v, 2, -3, 3, Vg.Col(252, 214, 116), 0.2f);
                Skin(v, Cream, 0.9f, new(5, -0.6f), new(6.6f, -3.8f), new(8.2f, -0.6f), new(6.6f, 0.6f));
                Broth(v, -1.4f, 15, soup);
                for (var i = 0; i < 5; i++)
                    v.Circle(-8 + (i * 3.8f), 1 + (i % 2), 0.8f, Herb);
                for (var i = -2; i <= 2; i++)
                    v.Arc((i * 5) - 0.6f, 6.4f - (MathF.Abs(i) * 0.8f), 2.6f, 2, 0.3f, 2.8f, Vg.Lighten(bowl, 0.6f), 1.2f);
                Steam(v, 0, -9, time);
                break;
            }

            case "lemon_trout":
                Dishware(v, 5, 16.4f, China, Vg.Col(255, 208, 70));
                for (var i = 0; i < 4; i++)
                    Sprig(v, -9 + (i * 5.4f), 7.6f, 7, i % 2 == 0 ? -0.5f : -2.6f, i % 2 == 0 ? Herb : Vg.Col(84, 160, 78));
                Cooked(v.At(new Vector2(-0.6f, 1.6f), -0.08f), Vg.Col(250, 168, 122), false);
                for (var i = 0; i < 3; i++)
                    Wheel(v, -4.4f + (i * 4.4f), 0.6f - (i * 0.4f), 3, Vg.Col(255, 212, 60), Vg.Col(255, 242, 130), i, 0.86f);
                Skin(v, Vg.Col(255, 214, 64), 1.1f, new(6, 9.6f), new(9.4f, 7.4f), new(13, 7.6f), new(11.4f, 10.4f), new(8.4f, 11));
                v.Line(7.4f, 9.6f, 11.6f, 8.6f, Vg.Col(255, 250, 190), 1.2f);
                Glint(v, -10, -8, 1.2f + (Twinkle(time, 0) * 1.4f), Vg.Col(255, 246, 170));
                Steam(v, 1, -6, time);
                break;

            case "salmon_pie":
            {
                // Empanada con forma de pez y un trozo cortado que enseña el relleno.
                var crust = Vg.Col(236, 176, 96);
                var dark = Vg.Darken(crust, 0.34f);
                v.Ellipse(0, 12.6f, 15, 2.2f, Vg.Col(40, 24, 36, 50));
                Wood(v, -16, 7.6f, 16, 12, Oak, 1.6f);
                Skin(v, Vg.Darken(crust, 0.08f), 1.5f, new(8, 0.6f), new(11.4f, -6), new(16, -8), new(14.6f, -0.4f), new(16, 7), new(11, 5.4f));
                v.Line(10.4f, 0, 14.4f, -5.4f, dark, 1);
                v.Line(10.4f, 1.4f, 14.4f, 5, dark, 1);
                Skin(v, crust, 1.6f, new(-15.4f, 1), new(-12, -6), new(-5, -9.4f), new(3, -8), new(9.4f, -1.6f), new(9.4f, 3), new(4, 7.6f), new(-6, 8.6f), new(-13, 6.4f));
                v.Curve(-9.4f, -7, -6, 0, -9, 7, dark, 1.2f);
                for (var i = 0; i < 7; i++)
                    v.Arc(-4 + ((i % 3) * 3.8f) + ((i / 3) * 1.6f), -4 + ((i / 3) * 3.6f), 1.9f, 1.7f, 0.2f, 2.9f, dark, 1);
                v.Circle(-11.4f, -0.8f, 1.6f, Vg.Col(66, 44, 40), L, 0.8f);
                v.Circle(-11.8f, -1.3f, 0.5f, White);
                v.Curve(-14.6f, 3, -13, 4.4f, -11.4f, 3.6f, dark, 1.2f);
                v.Curve(-12.4f, -4.4f, -7, -8, 0, -7.6f, Vg.Col(255, 230, 170), 1.8f);
                Skin(v, Vg.Col(255, 142, 112), 1.2f, new(3, 1.6f), new(7.4f, 0.6f), new(9.8f, 2.8f), new(7, 7), new(2.6f, 7.2f));
                v.Curve(3.8f, 5.8f, 6, 5.4f, 8, 3.4f, Vg.Col(255, 226, 206), 1.3f);
                v.Circle(4.8f, 3.4f, 0.9f, Herb);
                Greens(v, -13, 9, 2.8f, Herb);
                Steam(v, -2, -10, time);
                break;
            }

            case "captain_stew":
            {
                var copper = Vg.Col(222, 132, 84);
                var soup = Vg.Col(232, 92, 58);
                var crab = Vg.Col(238, 92, 72);
                foreach (var s in new[] { -1, 1 })
                {
                    // Pinzas del cangrejo.
                    var c = v.At(new Vector2(s * 6.4f, -6), s * 0.24f);
                    c.Line(0, 6, 0, 0, L, 4.4f);
                    c.Line(0, 6, 0, 0, crab, 2.6f);
                    Skin(c, crab, 1.3f, new(-3.4f, 0), new(-4, -5), new(-1.4f, -9.4f), new(-0.4f, -4.6f), new(2.6f, -8), new(4, -3.6f), new(2.8f, 0.6f), new(0, 1.6f));
                    c.Curve(-2.6f, -1, -2.8f, -4, -1.8f, -6.4f, Vg.Lighten(crab, 0.6f), 1);
                    v.Arc(s * 14, 2, 2.8f, 2.4f, 0, MathF.Tau, L, 3.4f);
                    v.Arc(s * 14, 2, 2.8f, 2.4f, 0, MathF.Tau, Gold, 1.6f);
                }

                Basin(v, -1.6f, 14, 13.6f, copper, soup);
                Skin(v, Vg.Col(170, 200, 224), 1.1f, new(-2, 0), new(-1.4f, -5), new(-3.4f, -9.4f), new(0, -7.6f), new(3.4f, -9.4f), new(1.6f, -5), new(2.2f, 0));
                Slice(v, -7.4f, -1.4f, 3.2f, 0.7f, Red);
                Coin(v, 6.6f, -1.2f, 2.8f, Vg.Col(255, 206, 80), Vg.Col(255, 236, 150), 0.7f);
                Broth(v, -1.6f, 14, soup);

                // Ancla en la olla.
                v.Circle(0, 4.8f, 1.1f, 0, Cream, 1);
                v.Line(0, 5.8f, 0, 11, Cream, 1.4f);
                v.Line(-1.8f, 7.2f, 1.8f, 7.2f, Cream, 1.1f);
                v.Arc(0, 8, 3.2f, 3, 0.2f, 2.94f, Cream, 1.4f);
                Steam(v, 0, -10, time);
                break;
            }

            case "eggplant_gratin":
            {
                var dish = Vg.Col(98, 142, 206);
                var cheese = Vg.Col(255, 210, 104);
                v.Ellipse(0, 11.4f, 14, 2.2f, Vg.Col(40, 24, 36, 50));
                foreach (var s in new[] { -1, 1 })
                    Round(v, (s * 14.4f) - 2.4f, 0, (s * 14.4f) + 2.4f, 3.6f, 1.6f, Vg.Darken(dish, 0.12f), L, 1.3f);
                Skin(v, dish, 1.6f, new(-14, 0), new(0, 2), new(14, 0), new(12.4f, 8), new(8, 11.6f), new(-8, 11.6f), new(-12.4f, 8));
                v.Curve(-11, 5, 0, 8, 11, 5, Vg.Lighten(dish, 0.5f), 1.1f);
                v.Ellipse(0, 0, 14, 5.4f, Vg.Lighten(dish, 0.35f), L, 1.4f);
                v.Ellipse(0, 0, 12, 4.2f, Vg.Darken(cheese, 0.24f));
                foreach (var (x, y) in new[] { (-7.4f, -0.6f), (-2.6f, -1.8f), (2.8f, -1.8f), (7.6f, -0.6f), (-4.6f, 1.6f), (0.4f, 1.2f), (5.2f, 1.6f) })
                    Coin(v, x, y - 0.6f, 3.4f, Vg.Col(128, 74, 178), Vg.Col(246, 232, 196), 0.62f);
                Skin(v, Vg.Col(255, 214, 112, 235), 0.9f, new(-10, 1), new(-6, -1.6f), new(-2, 0), new(1, -3), new(5, -0.6f), new(9.6f, 0.6f), new(6.4f, 2.2f), new(4, 5.4f), new(2, 2.4f), new(-2, 2.6f), new(-5, 6.4f), new(-6.4f, 2.4f));
                foreach (var (x, y) in new[] { (-5f, 0.6f), (1f, -0.6f), (5.4f, 1f), (-1f, 1.4f) })
                    v.Ellipse(x, y, 1.3f, 0.7f, Vg.Col(206, 124, 56, 200));
                Sprig(v, 0, -1.6f, 5, -1.1f, Herb);
                Sprig(v, 0, -1.6f, 4.4f, -2.1f, Herb);
                Steam(v, 0, -6, time);
                break;
            }

            case "royal_parfait":
            {
                v.Ellipse(0, 15, 7, 1.6f, Gold, L, 1.2f);
                v.Rect(-1.4f, 9, 1.4f, 14.6f, Gold, L, 1.1f);
                v.Circle(0, 11, 1.9f, Gold, L, 1);
                Skin(v, Vg.Col(236, 244, 255, 220), 1.5f, new(-9, -5.4f), new(9, -5.4f), new(7, 3), new(3, 9.4f), new(-3, 9.4f), new(-7, 3));
                var layers = new[] { Vg.Col(148, 82, 190), Cream, Vg.Col(232, 92, 150), Vg.Col(255, 226, 170), Vg.Col(120, 66, 170) };
                for (var i = 0; i < layers.Length; i++)
                {
                    var (y0, y1) = (-4 + (i * 2.5f), -1.4f + (i * 2.5f));
                    float W(float y) => 8 - (MathF.Max(0, y + 4) * MathF.Max(0, y + 4) * 0.036f);
                    v.Poly(new Vector2[] { new(-W(y0), y0), new(W(y0), y0), new(W(y1), y1), new(-W(y1), y1) }, layers[i]);
                }

                v.Line(-6.4f, -2, -4.2f, 4.6f, Vg.Col(255, 255, 255, 220), 1.4f);
                v.Ellipse(0, -5.4f, 9, 2.4f, Vg.Col(255, 255, 255, 120), L, 1.2f);
                Whip(v, 0, -6, 6.6f);
                foreach (var (x, y) in new[] { (-6.4f, -7.4f), (-3.6f, -6f), (-5f, -10f) })
                    Berry(v, x, y, 2.2f, Vg.Col(142, 78, 196));
                Berry(v, 5.6f, -7, 2.6f, Vg.Col(206, 84, 172));

                // Una coronita de barquillo.
                var w = v.At(new Vector2(0.6f, -15), 0.06f);
                w.Fan(new Vector2(0, 2), new Vector2[] { new(-4.4f, 4), new(-5, -1), new(-2.2f, 1), new(0, -2.6f), new(2.2f, 1), new(5, -1), new(4.4f, 4) }, Gold, L, 1.1f);
                w.Circle(0, 2, 0.8f, Red);
                Glint(v, 10, -11, 1.4f + (Twinkle(time, 0) * 1.6f), Vg.Col(255, 246, 180));
                break;
            }

            case "mandrake_curry":
            {
                Dishware(v, 6.6f, 16.4f, China, Vg.Col(120, 180, 110));
                var curry = Vg.Col(196, 118, 46);
                Skin(v, curry, 1.1f, new(-13, 6.4f), new(-9, 2.6f), new(0, 2), new(9, 2.8f), new(13, 6.4f), new(8, 10.4f), new(-1, 11), new(-8, 10.2f));
                v.Curve(-10.6f, 5, -6, 3.6f, -1, 3.6f, Vg.Lighten(curry, 0.45f), 1.1f);

                // Mandrágora de arroz.
                TopLeaves(v, 0, -7, 9, Herb, Vg.Col(170, 210, 120), 5, 0.9f);
                Skin(v, Vg.Col(255, 252, 240), 1.5f, new(-7.4f, 5.4f), new(-7, -1.4f), new(-3.6f, -7), new(3.6f, -7), new(7, -1.4f), new(7.4f, 5.4f), new(0, 7.4f));
                for (var i = 0; i < 8; i++)
                    v.Line(-4.6f + (MathF.Sin(i * 2.1f) * 1.6f) + (i * 1.1f), -4.6f + (MathF.Cos(i * 2.9f) * 1.4f) + (i % 3 * 3.4f), -3.8f + (MathF.Sin(i * 2.1f) * 1.6f) + (i * 1.1f), -4.8f + (MathF.Cos(i * 2.9f) * 1.4f) + (i % 3 * 3.4f), Vg.Col(216, 212, 206), 0.9f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Circle(s * 2.8f, -1.6f, 1.1f, L);
                    v.Circle((s * 2.8f) - 0.3f, -2, 0.4f, White);
                    v.Ellipse(s * 4.8f, 0.6f, 1.2f, 0.7f, Vg.Col(255, 160, 160));
                }

                v.Ellipse(0, 1, 1.3f, 1.5f, Vg.Col(170, 60, 60), L, 0.8f);
                foreach (var (x, y) in new[] { (-9.6f, 6.6f), (-6.4f, 9f), (4f, 9.4f), (9.8f, 6.4f) })
                    v.Ellipse(x, y, 1.7f, 1.2f, Vg.Col(152, 62, 50), L, 0.8f);
                Coin(v, 8, 9, 2.2f, Vg.Col(255, 140, 56), Vg.Col(255, 178, 92), 0.7f);
                Coin(v, -1.4f, 9.4f, 2, Vg.Col(255, 140, 56), Vg.Col(255, 178, 92), 0.7f);
                Steam(v, 8, -3, time);
                break;
            }

            case "melon_sorbet":
            {
                var rind = Vg.Col(98, 206, 194);
                var flesh = Vg.Col(196, 250, 226);
                v.Ellipse(0, 13.6f, 11, 2, Vg.Col(40, 24, 36, 50));
                Skin(v, rind, 1.6f, new(-13.4f, 0), new(0, 1.6f), new(13.4f, 0), new(11.4f, 7.4f), new(6, 12.6f), new(0, 13.8f), new(-6, 12.6f), new(-11.4f, 7.4f));
                for (var i = -2; i <= 2; i++)
                    v.Curve(i * 5, 3.6f - (MathF.Abs(i) * 0.4f), i * 4.6f, 8, i * 2.4f, 12.4f, i % 2 == 0 ? Vg.Lighten(rind, 0.5f) : Vg.Darken(rind, 0.2f), 1.1f);
                v.Ellipse(0, 0, 13.4f, 4, flesh, L, 1.5f);
                v.Ellipse(0, 0.4f, 11, 2.8f, Vg.Darken(flesh, 0.12f));
                v.Line(8, -2, 13.4f, -12, L, 2.4f);
                v.Line(8, -2, 13.4f, -12, Vg.Col(222, 228, 240), 1.3f);
                foreach (var (x, y, r1, c) in new[] { (-5.4f, -3f, 5.4f, Vg.Col(160, 240, 214)), (5f, -2.8f, 5.2f, Vg.Col(255, 246, 170)), (0f, -8.4f, 5.4f, Vg.Col(206, 252, 236)) })
                {
                    v.Circle(x, y, r1, Vg.Darken(c, 0.14f), L, 1.3f);
                    v.Circle(x - 0.4f, y - 0.5f, r1 * 0.86f, c);
                    v.Arc(x, y, r1 * 0.6f, r1 * 0.6f, 3.4f, 4.7f, White, 1.4f);
                    v.Circle(x + (r1 * 0.3f), y + (r1 * 0.2f), 0.5f, White);
                }

                v.Ellipse(0, 1.8f, 9, 1.6f, Vg.Col(170, 236, 214));
                Wheel(v, -8.4f, -7.4f, 3.8f, Vg.Col(255, 212, 60), Vg.Col(255, 240, 130), 0.3f);
                Sprig(v, 0.4f, -13, 5, -0.8f, Herb);
                Sprig(v, 0.4f, -13, 4.4f, -2.2f, Herb);
                Glint(v, 5, -11, 1.4f + (Twinkle(time, 2) * 1.4f), White);
                break;
            }

            case "pineapple_rice":
            {
                // Media piña como barca.
                var rind = Vg.Col(232, 168, 56);
                v.Ellipse(-1, 13, 13, 2, Vg.Col(40, 24, 36, 50));
                for (var i = 0; i < 6; i++)
                    MogPainter.Feather(v, new Vector2(10, 4), new Vector2(16.4f - (MathF.Abs(i - 2) * 0.8f), -8.6f + (i * 4)), 1.8f, i % 2 == 0 ? Herb : Vg.Col(70, 146, 84), L, 0.9f);
                Skin(v, rind, 1.6f, new(-14.6f, 1), new(-2, 2.6f), new(11, 1.4f), new(11, 7), new(5, 11.8f), new(-4, 13), new(-11.4f, 9.4f));
                for (var i = 0; i < 6; i++)
                {
                    v.Line(-11 + (i * 3.8f), 3.6f, -8 + (i * 3.4f), 11, Vg.Darken(rind, 0.34f), 0.9f);
                    v.Line(-7.4f + (i * 3.6f), 3.6f, -10 + (i * 3.4f), 10, Vg.Darken(rind, 0.34f), 0.9f);
                }

                v.Ellipse(-1.8f, 1.4f, 12.8f, 3.8f, Vg.Col(255, 226, 96), L, 1.4f);
                Skin(v, Vg.Col(255, 238, 190), 1.3f, new(-11, 1.4f), new(-8.4f, -5), new(-2, -8.4f), new(4.6f, -5.4f), new(8, 1), new(-1, 3));
                for (var i = 0; i < 11; i++)
                    v.Line(-8 + (i * 1.4f), -1.4f + (MathF.Sin(i * 2.3f) * 2.6f), -7.2f + (i * 1.4f), -1.8f + (MathF.Sin(i * 2.3f) * 2.6f), Vg.Col(255, 254, 244), 1.1f);
                foreach (var (x, y, a) in new[] { (-6f, -2f, 0.3f), (1.6f, -4f, -0.3f), (5f, -0.4f, 0.4f) })
                    Chunk(v, x, y, 1.9f, Vg.Col(255, 206, 60), a);
                foreach (var (x, y) in new[] { (-2.4f, -1f), (-4f, -5f), (2.8f, 0f) })
                    v.Ellipse(x, y, 1.4f, 1, Vg.Col(152, 62, 50), L, 0.7f);
                MogPainter.Blossom(v, -1.6f, -9, 3.4f, Vg.Col(250, 226, 110), Vg.Col(255, 160, 70), L);
                Sprig(v, 1.4f, -8, 4.6f, -0.3f, Herb);
                Steam(v, -8, -7, time);
                break;
            }

            case "spring_salad":
            {
                var bowl = Vg.Col(255, 184, 206);
                Greens(v, -8, -3.4f, 6, Vg.Col(140, 210, 96));
                Greens(v, 8, -3.4f, 6, Vg.Col(116, 194, 90), 3);
                Greens(v, 0, -6, 6.6f, Vg.Col(164, 222, 110), 5);
                Coin(v, -5.4f, -4.6f, 3.6f, Vg.Col(246, 96, 146), White, 0.9f);
                Coin(v, 4.4f, -6.2f, 3.6f, Vg.Col(246, 96, 146), White, 0.9f);
                Coin(v, 0.4f, -2.4f, 3.2f, Vg.Col(246, 96, 146), White, 0.84f);

                // Vaina abierta con sus guisantes.
                Skin(v, Vg.Col(104, 184, 76), 1, new(4.4f, -1.6f), new(8, -3.6f), new(13, -5.6f), new(10.6f, -1), new(6.6f, 0.4f));
                for (var i = 0; i < 3; i++)
                    Berry(v, 7 + (i * 2), -1.8f - (i * 0.9f), 1.2f, Vg.Col(160, 226, 100));
                foreach (var (x, y) in new[] { (-9.4f, -0.6f), (-2.6f, -7.6f), (-3f, 0f) })
                    Berry(v, x, y, 1.3f, Vg.Col(150, 218, 94));
                Skin(v, bowl, 1.6f, new(-15, 0.6f), new(-6, 2.2f), new(6, 2.2f), new(15, 0.6f), new(13.6f, 7.4f), new(8, 12.6f), new(0, 13.8f), new(-8, 12.6f), new(-13.6f, 7.4f));
                v.Curve(-13, 4, 0, 6.8f, 13, 4, White, 1.2f);
                foreach (var (x, y, r1) in new[] { (-7f, 8.4f, 2.2f), (0.6f, 10f, 2.6f), (7.8f, 8f, 2.2f) })
                    MogPainter.Blossom(v, x, y, r1, White, Vg.Col(255, 120, 160), Vg.Col(200, 90, 130));
                for (var i = 0; i < 3; i++)
                {
                    var f = ((time * 0.24f) + (i * 0.34f)) % 1;
                    v.Ellipse(-10 + (i * 9) + (MathF.Sin((time * 2) + i) * 2), -15 + (f * 16), 1.3f, 0.8f, Vg.Col(255, 170, 200, (int)(230 * MathF.Sin(f * MathF.PI))));
                }

                break;
            }

            case "summer_skewers":
                Dishware(v, 9.6f, 15.4f, Vg.Col(255, 220, 120), Vg.Col(240, 130, 70));
                for (var i = 0; i < 2; i++)
                {
                    var e = v.At(new Vector2(i == 0 ? -4.6f : 5, i == 0 ? 1.6f : -0.4f), -1.02f);
                    e.Line(-15.4f, 0, 16.6f, 0, L, 2.8f);
                    e.Line(-15.4f, 0, 16.6f, 0, Vg.Col(226, 182, 122), 1.5f);
                    for (var j = 0; j < 4; j++)
                    {
                        var x = -9 + (j * 6.4f);
                        if ((j + i) % 3 == 0)
                        {
                            // Rueda de maíz.
                            Round(e, x - 2.8f, -3.8f, x + 2.8f, 3.8f, 1.2f, Vg.Col(255, 206, 64), L, 1.2f);
                            for (var q = 0; q < 6; q++)
                                e.Ellipse(x - 1.4f + ((q % 2) * 2.7f), -2.4f + ((q / 2) * 2.4f), 1.1f, 0.9f, Vg.Col(255, 236, 130), Vg.Col(222, 152, 40), 0.6f);
                        }
                        else if ((j + i) % 3 == 1)
                        {
                            Round(e, x - 2.6f, -3.6f, x + 2.6f, 3.6f, 1.2f, Vg.Col(92, 166, 82), L, 1.2f);
                            e.Rect(x - 1.8f, -2.4f, x + 1.8f, 2.4f, Vg.Col(214, 240, 168));
                            e.Line(x - 1.4f, -1.4f, x + 1, 1.8f, Vg.Col(140, 90, 60, 200), 1);
                        }
                        else
                        {
                            Berry(e, x, 0, 3.5f, Red);
                        }
                    }
                }

                Sprig(v, 9, 10.6f, 6, -0.4f, Herb);
                Steam(v, 1, -10, time);
                break;

            case "pumpkin_soup":
            {
                // Servida en la propia calabaza.
                var shell = Vg.Col(246, 144, 48);
                var soup = Vg.Col(255, 184, 84);
                v.Ellipse(0, 14, 12, 2, Vg.Col(40, 24, 36, 50));
                var lid = v.At(new Vector2(11.6f, 9.6f), 0.5f, 0.62f);
                Skin(lid, shell, 1.8f, new(-7, 1), new(-4, -3), new(4, -3), new(7, 1), new(0, 3));
                lid.Curve(0, -2, 0, -6, 3, -7, L, 3.6f);
                lid.Curve(0, -2, 0, -6, 3, -7, Vg.Col(140, 160, 84), 1.9f);
                v.Ellipse(-1, 6, 13, 8.4f, L);
                foreach (var (x, w, d) in new[] { (-8.6f, 4.6f, 0.2f), (6.6f, 4.6f, 0.24f), (-5f, 5.4f, 0.08f), (3f, 5.4f, 0.13f), (-1f, 5.4f, 0f) })
                {
                    v.Ellipse(x, 6, w, 7.8f - (MathF.Abs(x + 1) * 0.12f), Vg.Darken(shell, d + 0.1f), Vg.Mix(L, shell, 0.3f), 0.8f);
                    v.Ellipse(x - 0.5f, 5.4f, w * 0.72f, 6.4f - (MathF.Abs(x + 1) * 0.12f), Vg.Darken(shell, d));
                }

                v.Ellipse(-1, -0.6f, 11, 3.8f, Vg.Lighten(shell, 0.3f), L, 1.5f);
                v.Ellipse(-1, -0.2f, 9.4f, 2.8f, Vg.Darken(soup, 0.2f));
                v.Ellipse(-1, 0.2f, 9.2f, 2.5f, soup);
                v.Arc(1.4f, 0.2f, 4, 1.2f, 0.4f, 5.6f, Cream, 1.2f);
                v.Arc(1.4f, 0.2f, 1.8f, 0.5f, 0.4f, 5, Cream, 0.9f);
                Shroom(v, -5.4f, 0.4f, 3.6f, 3.8f, Vg.Col(186, 112, 66), 0, false);
                foreach (var (x, y) in new[] { (5.4f, 0f), (3f, 1.4f), (-1.4f, 1.6f) })
                    v.Ellipse(x, y, 1, 0.5f, Vg.Col(150, 196, 100), L, 0.5f);
                Sprig(v, 1.4f, -0.4f, 4.4f, -1.1f, Herb);

                // Carita tallada sonriente.
                foreach (var s in new[] { -1, 1 })
                    v.Ellipse(-1 + (s * 4), 6, 1.1f, 1.5f, L);
                v.Arc(-1, 7.4f, 2, 1.8f, 0.2f, 2.94f, L, 1.3f);
                Steam(v, 0, -5, time);
                break;
            }

            case "winter_hotpot":
            {
                var clay = Vg.Col(92, 118, 176);
                var soup = Vg.Col(250, 214, 224);
                v.Ellipse(0, 13.8f, 11, 2.2f, Vg.Col(120, 80, 60), L, 1.2f);
                foreach (var s in new[] { -1, 1 })
                    Round(v, (s * 14.4f) - 2, 0.6f, (s * 14.4f) + 2, 4, 1.4f, Vg.Darken(clay, 0.16f), L, 1.3f);
                Basin(v, -1.8f, 14.4f, 14, clay, soup);
                Greens(v, -7.4f, -4, 5, Vg.Col(226, 244, 236));
                Greens(v, 7.6f, -3.6f, 4.4f, Vg.Col(214, 240, 222), 3);
                Coin(v, -1.4f, -4.6f, 3.8f, Vg.Col(168, 42, 92), Vg.Col(222, 88, 134), 0.86f);
                Chunk(v, 3.4f, -2, 2.6f, Vg.Col(222, 130, 190), 0.2f);
                Coin(v, -4, -1.2f, 2.8f, Vg.Col(168, 42, 92), Vg.Col(222, 88, 134), 0.74f);
                Broth(v, -1.8f, 14.4f, soup);
                for (var i = 0; i < 4; i++)
                {
                    var f = ((time * 0.9f) + (i * 0.25f)) % 1;
                    v.Circle(-7 + (i * 4.8f), 0.6f + (i % 2), 0.5f + f, 0, Vg.WithAlpha(White, 1 - f), 0.9f);
                }

                // Copos de nieve pintados.
                foreach (var (x, y, r1) in new[] { (0f, 7f, 2.8f), (-7.4f, 5.4f, 1.9f), (7.4f, 5.4f, 1.9f) })
                    for (var i = 0; i < 3; i++)
                    {
                        var (s, c) = MathF.SinCos(i * MathF.PI / 3);
                        v.Line(x - (c * r1), y - (s * r1), x + (c * r1), y + (s * r1), Vg.Col(226, 240, 255), 1);
                    }

                Steam(v, 0, -9, time);
                break;
            }

            default:
                PlainDish(v, r, time);
                break;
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
