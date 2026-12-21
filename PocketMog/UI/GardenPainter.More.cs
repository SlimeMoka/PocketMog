using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Dibujos de la ampliación del huerto: cultivos nuevos, adornos nuevos, abonera, bichos y los minijuegos.</summary>
public static partial class GardenPainter
{
    private static Vg At(Vg v, float x, float y, float k)
    {
        var o = v;
        o.Origin = v.P(x, y);
        o.Scale *= k;
        return o;
    }

    // ---------------- Cultivos nuevos ----------------

    private static bool MoreProduce(Vg v, string id, float t)
    {
        if (SeasonProduce(v, id, t))
            return true;
        var (fruit, leaf) = ColorsOf(id);
        var dark = Vg.Darken(fruit, 0.4f);
        var shine = Vg.Col(255, 255, 255, 170);
        switch (id)
        {
            case "garlean_garlic":
                v.Ellipse(0, 4, 11, 9, fruit, Vg.Col(170, 160, 140), 1.3f);
                v.Curve(-4, -3, -6, 4, -3, 12, Vg.Col(200, 190, 170), 1);
                v.Curve(4, -3, 6, 4, 3, 12, Vg.Col(200, 190, 170), 1);
                v.Tri(-3, -4, 3, -4, 0, -13, fruit, Vg.Col(170, 160, 140), 1.1f);
                v.Line(-4, 12, -5, 15, Vg.Col(190, 170, 130), 1);
                v.Line(0, 13, 0, 16, Vg.Col(190, 170, 130), 1);
                v.Line(4, 12, 5, 15, Vg.Col(190, 170, 130), 1);
                return true;
            case "honey_strawberry":
                v.Tri(-10, -4, 10, -4, 0, 14, fruit, dark, 1.3f);
                v.Circle(-5, -3, 5.2f, fruit);
                v.Circle(5, -3, 5.2f, fruit);
                for (var i = 0; i < 6; i++)
                    v.Circle(-5 + ((i % 3) * 5), 1 + ((i / 3) * 5), 0.8f, Vg.Col(255, 230, 120));
                v.Star(0, -8, 5, leaf);
                v.Circle(-6, -10, 1.6f, Vg.Col(255, 200, 70, 220));
                return true;
            case "frost_turnip":
                v.Circle(0, 3, 10, fruit, Vg.Col(130, 150, 190), 1.3f);
                v.Ellipse(0, -3, 9, 4, Vg.Col(190, 140, 220));
                v.Line(0, 13, 1, 17, Vg.Col(150, 160, 190), 1.2f);
                Leaf(v, 0, -6, 9, -MathF.PI * 0.62f, leaf);
                Leaf(v, 0, -6, 9, -MathF.PI * 0.38f, leaf);
                v.Star(7, 5, 2 + MathF.Sin(t * 4), Vg.Col(230, 245, 255), t);
                return true;
            case "sylkis_bud":
                for (var i = 0; i < 5; i++)
                    Leaf(v, 0, 8, 14, -MathF.PI * (0.2f + (i * 0.15f)), i % 2 == 0 ? leaf : Vg.Darken(leaf, 0.1f));
                v.Circle(0, -3, 5, fruit, dark, 1.2f);
                v.Circle(-1.5f, -4.5f, 1.4f, Vg.Lighten(fruit, 0.5f));
                return true;
            case "la_noscean_orange":
                v.Circle(0, 2, 11, fruit, dark, 1.3f);
                for (var i = 0; i < 5; i++)
                    v.Circle(-5 + (i * 2.5f), -1 + ((i % 2) * 6), 0.7f, Vg.Darken(fruit, 0.2f));
                v.Ellipse(-4, -2, 3, 2, shine);
                v.Line(0, -9, 1, -12, WoodDark, 1.5f);
                Leaf(v, 1, -11, 7, -0.3f, leaf);
                return true;
            case "royal_grape":
                v.Line(0, -12, 0, -7, WoodDark, 1.5f);
                Leaf(v, 1, -10, 7, -0.4f, leaf);
                for (var row = 0; row < 4; row++)
                {
                    for (var i = 0; i <= 3 - row; i++)
                    {
                        var x = (i * 5.5f) - ((3 - row) * 2.75f);
                        v.Circle(x, -5 + (row * 5), 3.4f, fruit, dark, 1);
                        v.Circle(x - 1, -6 + (row * 5), 0.9f, Vg.Col(255, 255, 255, 150));
                    }
                }

                v.Star(7, -10, 2 + MathF.Sin(t * 4), Vg.Col(255, 230, 160), t);
                return true;
            case "cieldalaes_pineapple":
                for (var i = 0; i < 5; i++)
                    Leaf(v, 0, -6, 11, -MathF.PI * (0.25f + (i * 0.125f)), leaf);
                v.Ellipse(0, 5, 9, 11, fruit, dark, 1.3f);
                for (var i = -1; i <= 1; i++)
                {
                    v.Line(-8, 1 + (i * 6), 8, 7 + (i * 6), Vg.Darken(fruit, 0.25f), 0.9f);
                    v.Line(8, 1 + (i * 6), -8, 7 + (i * 6), Vg.Darken(fruit, 0.25f), 0.9f);
                }

                return true;
            case "allagan_melon":
                v.Circle(0, 3, 12, fruit, Vg.Col(50, 110, 120), 1.3f);
                for (var i = -1; i <= 1; i++)
                    v.Curve(i * 6, -8, (i * 9) + (i == 0 ? 0 : i * 2), 3, i * 6, 14, Vg.Col(60, 140, 150), 1.2f);
                v.Ellipse(-4, -2, 3, 2, shine);
                v.Line(0, -9, 0, -13, leaf, 2);
                // Brillo de cristal alagano.
                var glowA = 0.5f + (0.5f * MathF.Sin(t * 2.5f));
                v.Circle(0, 3, 4 + glowA, Vg.Col(180, 255, 250, (int)(60 + (80 * glowA))));
                return true;
            case "starlight_cherry":
                v.Curve(-5, 2, -2, -10, 2, -13, Vg.Col(90, 120, 80), 1.4f);
                v.Curve(5, 4, 3, -8, 2, -13, Vg.Col(90, 120, 80), 1.4f);
                v.Circle(-5, 5, 6, fruit, dark, 1.2f);
                v.Circle(5, 7, 6, fruit, dark, 1.2f);
                v.Circle(-7, 3, 1.5f, shine);
                v.Circle(3, 5, 1.5f, shine);
                Leaf(v, 2, -13, 8, -0.2f, leaf);
                v.Star(9, -6, 2.4f + MathF.Sin(t * 4), Vg.Col(255, 240, 200), t);
                return true;
            default:
                return false;
        }
    }

    // ---------------- Valla y camino nuevos ----------------

    private static void BambooFence(Vg v, float x0, float x1, float y, float t)
    {
        var cane = Vg.Col(170, 190, 100);
        var dark = Vg.Col(110, 130, 60);
        v.Line(x0, y - 15, x1, y - 15, Vg.Col(140, 110, 70), 2);
        v.Line(x0, y - 7, x1, y - 7, Vg.Col(140, 110, 70), 2);
        for (var x = x0 + 2; x < x1; x += 7)
        {
            var top = y - 22 - (((int)(x / 7) % 3) * 2);
            v.Rect(x - 2.6f, top, x + 2.6f, y, cane, dark, 0.9f);
            v.Line(x - 2.6f, top + 8, x + 2.6f, top + 8, dark, 0.9f);
            v.Ellipse(x, top, 2.6f, 1, Vg.Col(220, 230, 170), dark, 0.8f);
        }
    }

    private static void WoodPath(Vg v, float x0, float x1, float y0, float y1)
    {
        v.Rect(x0, y0 + 1, x1, y1 - 1, Vg.Col(175, 125, 80), Vg.Col(120, 80, 50), 1);
        for (var x = x0; x < x1; x += 11)
        {
            v.Line(x, y0 + 1, x, y1 - 1, Vg.Col(130, 90, 55), 1);
            v.Circle(x + 5.5f, y0 + 4, 0.7f, Vg.Col(110, 75, 45));
            v.Circle(x + 5.5f, y1 - 4, 0.7f, Vg.Col(110, 75, 45));
        }
    }

    // ---------------- Adornos nuevos ----------------

    private static bool MoreObject(Vg v, string id, float t, bool glow)
    {
        switch (id)
        {
            case "gdec_gnome":
            {
                // Gnomo moogle con regadera pequeña.
                v.Ellipse(0, -1, 12, 3, Vg.Col(0, 0, 0, 40));
                v.Ellipse(0, -12, 9, 11, Vg.Col(90, 140, 200), Ink, 1.2f);
                v.Rect(-9, -6, 9, -3, Vg.Col(110, 80, 50));
                v.Circle(0, -27, 9, Vg.Col(252, 246, 238), Ink, 1.2f);
                v.Ellipse(-3, -27, 1.2f, 1.8f, Ink);
                v.Ellipse(3, -27, 1.2f, 1.8f, Ink);
                v.Circle(0, -24, 1.6f, Vg.Col(230, 120, 130));
                v.Ellipse(-6, -23, 1.8f, 1, Vg.Col(255, 170, 180, 160));
                v.Ellipse(6, -23, 1.8f, 1, Vg.Col(255, 170, 180, 160));
                v.Tri(-9, -32, 9, -32, 2, -52, Vg.Col(220, 70, 70), Ink, 1.2f);
                v.Circle(2, -53, 3.2f, Vg.Col(240, 110, 150), Ink, 1);
                v.Ellipse(-12, -14, 3, 4, Vg.Col(252, 246, 238), Ink, 1);
                WateringCan(At(v, 13, -11, 0.45f), -0.4f);
                return true;
            }

            case "gdec_sundial":
            {
                var stone = Vg.Col(200, 195, 185);
                var line = Vg.Col(130, 125, 120);
                v.Rect(-7, -26, 7, 0, stone, line, 1.2f);
                v.Rect(-10, -4, 10, 0, Vg.Darken(stone, 0.1f), line, 1);
                v.Ellipse(0, -28, 16, 5, Vg.Lighten(stone, 0.1f), line, 1.2f);
                for (var i = 0; i < 12; i++)
                {
                    var a = i / 12f * MathF.Tau;
                    v.Circle(MathF.Cos(a) * 12, -28 + (MathF.Sin(a) * 3.6f), 0.7f, line);
                }

                v.Tri(-1, -28, 1, -28, 0, -40, Vg.Col(200, 170, 80), Vg.Col(140, 110, 40), 1);
                // La sombra gira con el tiempo.
                var sa = (t * 0.2f) % MathF.Tau;
                v.Line(0, -28, MathF.Cos(sa) * 11, -28 + (MathF.Sin(sa) * 3.2f), Vg.Col(60, 60, 70, 140), 2);
                return true;
            }

            case "gdec_nophica":
            {
                // Estatua de Nophica: diosa con una gavilla, sobre pedestal.
                var stone = Vg.Col(225, 220, 205);
                var line = Vg.Col(140, 135, 120);
                v.Rect(-14, -12, 14, 0, Vg.Darken(stone, 0.12f), line, 1.2f);
                v.Rect(-16, -14, 16, -11, stone, line, 1);
                Span<Vector2> robe = stackalloc Vector2[] { new(-11, -14), new(11, -14), new(6, -44), new(-6, -44) };
                v.Poly(robe, stone, line, 1.2f);
                v.Circle(0, -50, 7, stone, line, 1.2f);
                v.Ellipse(0, -55, 8, 4, Vg.Col(215, 200, 150), line, 1);
                v.Line(-6, -40, -14, -30, line, 2);
                v.Line(6, -40, 13, -34, line, 2);
                // Gavilla de trigo dorado.
                for (var i = -2; i <= 2; i++)
                    v.Line(13, -26, 13 + (i * 2), -44, Vg.Col(230, 190, 80), 1.4f);
                v.Line(10, -32, 16, -32, Vg.Col(180, 140, 60), 1.4f);
                var a = 0.5f + (0.5f * MathF.Sin(t * 2));
                v.Star(-12, -58, 2 + a, Vg.Col(255, 240, 170, (int)(150 + (100 * a))), t);
                if (glow)
                    ScenePainter.AddLight(v.P(0, -40), 4 * v.Scale, Vg.Col(255, 235, 170));
                return true;
            }

            case "gdec_pots_herbs":
            case "gdec_pots_flowers":
            {
                var flowers = id == "gdec_pots_flowers";
                for (var i = -1; i <= 1; i++)
                {
                    var x = i * 22f;
                    var h = i == 0 ? 15 : 12;
                    var clay = Vg.Col(200, 110, 75);
                    Span<Vector2> pot = stackalloc Vector2[] { new(x - 9, -h), new(x + 9, -h), new(x + 6.5f, 0), new(x - 6.5f, 0) };
                    v.Poly(pot, clay, Vg.Col(140, 70, 45), 1.1f);
                    v.Rect(x - 10, -h - 3, x + 10, -h, Vg.Lighten(clay, 0.1f), Vg.Col(140, 70, 45), 1);
                    var sway = MathF.Sin((t * 2) + i) * 0.8f;
                    if (flowers)
                    {
                        for (var f = -1; f <= 1; f++)
                        {
                            var fx = x + (f * 4.5f) + sway;
                            var fy = -h - 9 - (MathF.Abs(f) == 0 ? 4 : 0);
                            v.Line(x + (f * 3), -h - 3, fx, fy, Vg.Col(80, 150, 70), 1.2f);
                            v.Circle(fx, fy, 3.2f, Vg.Hsv((0.9f + (i * 0.12f) + (f * 0.05f)) % 1, 0.55f, 1));
                            v.Circle(fx, fy, 1, Vg.Col(255, 230, 120));
                        }
                    }
                    else
                    {
                        for (var f = 0; f < 5; f++)
                            Leaf(v, x, -h - 2, 9, -MathF.PI * (0.15f + (f * 0.17f)) + (sway * 0.05f), f % 2 == 0 ? Vg.Col(90, 160, 90) : Vg.Col(120, 180, 100));
                    }
                }

                return true;
            }

            case "gdec_bug_hotel":
            {
                // Hotel de insectos: casita de madera con huecos de cañas y piñas.
                v.Rect(-16, -34, 16, 0, Vg.Col(170, 125, 80), WoodDark, 1.3f);
                v.Tri(-20, -34, 20, -34, 0, -48, Vg.Col(140, 95, 60), WoodDark, 1.2f);
                v.Line(-16, -23, 16, -23, WoodDark, 1.2f);
                v.Line(-16, -12, 16, -12, WoodDark, 1.2f);
                v.Line(0, -34, 0, -23, WoodDark, 1.2f);
                for (var i = 0; i < 4; i++)
                    v.Circle(-12 + (i * 3.5f), -28.5f, 1.4f, Vg.Col(70, 50, 30), Vg.Col(220, 190, 140), 0.8f);
                for (var i = 0; i < 4; i++)
                    v.Circle(3 + (i * 3.5f), -28.5f, 1.4f, Vg.Col(70, 50, 30), Vg.Col(220, 190, 140), 0.8f);
                v.Ellipse(-7, -17.5f, 6, 4, Vg.Col(150, 100, 60), Vg.Col(100, 70, 40), 1);
                v.Ellipse(7, -17.5f, 6, 4, Vg.Col(150, 100, 60), Vg.Col(100, 70, 40), 1);
                for (var i = 0; i < 6; i++)
                    v.Line(-14 + (i * 5.5f), -11, -14 + (i * 5.5f), -1, Vg.Col(200, 170, 110), 1.6f);
                var fly = t * 1.5f;
                Bug(At(v, MathF.Cos(fly) * 22, -40 + (MathF.Sin(fly * 2) * 5), 0.55f), 3, t, 0, 1);
                return true;
            }

            case "gdec_ladybug_house":
            {
                // Casita con forma de mariquita gigante.
                v.Ellipse(0, -16, 20, 16, Vg.Col(225, 50, 50), Ink, 1.3f);
                v.Line(0, -32, 0, 0, Ink, 1.3f);
                v.Circle(-9, -20, 3, Ink);
                v.Circle(9, -20, 3, Ink);
                v.Circle(-10, -9, 2.6f, Ink);
                v.Circle(10, -9, 2.6f, Ink);
                v.Circle(-6, -28, 2, Ink);
                v.Circle(6, -28, 2, Ink);
                v.Ellipse(0, -32, 9, 6, Vg.Col(50, 45, 50), Ink, 1.2f);
                v.Circle(-3, -33, 1.4f, Vg.Col(255, 255, 255));
                v.Circle(3, -33, 1.4f, Vg.Col(255, 255, 255));
                v.Rect(-3.5f, -9, 3.5f, 0, Vg.Col(120, 80, 50), Ink, 1);
                for (var i = 0; i < 2; i++)
                {
                    var a = (t * (1.1f + (i * 0.3f))) + (i * 3);
                    Bug(At(v, MathF.Cos(a) * 26, -34 + (MathF.Sin(a * 1.7f) * 6), 0.5f), 3, t + i, 0, 1);
                }

                return true;
            }

            case "gdec_greenhouse":
            {
                var frame = Vg.Col(235, 235, 230);
                var glass = Vg.Col(190, 225, 240, 150);
                v.Rect(-30, -34, 30, 0, glass, frame, 1.6f);
                Span<Vector2> roof = stackalloc Vector2[] { new(-32, -34), new(32, -34), new(20, -52), new(-20, -52) };
                v.Poly(roof, Vg.Col(200, 232, 245, 150), frame, 1.6f);
                for (var x = -15; x <= 15; x += 15)
                    v.Line(x, -34, x * 0.66f, -52, frame, 1.2f);
                for (var x = -20; x <= 20; x += 10)
                    v.Line(x, -34, x, 0, frame, 1.1f);
                // Plantas dentro.
                for (var i = 0; i < 5; i++)
                {
                    var x = -22 + (i * 11);
                    v.Ellipse(x, -8, 5, 7, Vg.Col(80, 160, 80, 220));
                    v.Circle(x + 2, -11, 1.6f, Vg.Hsv(i * 0.17f % 1, 0.6f, 1));
                }

                v.Line(-24, -30, -10, -46, Vg.Col(255, 255, 255, 160), 1.5f);
                return true;
            }

            case "gdec_owl_post":
            {
                v.Line(0, 0, 0, -44, WoodDark, 3.4f);
                v.Line(-10, -44, 10, -44, WoodDark, 2.4f);
                var blink = (t % 5) < 0.18f;
                var owl = Vg.Col(150, 115, 80);
                v.Ellipse(0, -55, 9, 11, owl, Ink, 1.2f);
                v.Ellipse(0, -52, 5.5f, 7, Vg.Col(220, 200, 160));
                v.Tri(-8, -63, -4, -64, -8, -70, owl, Ink, 1);
                v.Tri(8, -63, 4, -64, 8, -70, owl, Ink, 1);
                if (blink)
                {
                    v.Line(-6, -59, -2, -59, Ink, 1.2f);
                    v.Line(2, -59, 6, -59, Ink, 1.2f);
                }
                else
                {
                    v.Circle(-4, -59, 3, Vg.Col(255, 230, 120), Ink, 1);
                    v.Circle(4, -59, 3, Vg.Col(255, 230, 120), Ink, 1);
                    v.Circle(-4, -59, 1.2f, Ink);
                    v.Circle(4, -59, 1.2f, Ink);
                }

                v.Tri(-1.5f, -56, 1.5f, -56, 0, -53, Vg.Col(230, 160, 60));
                return true;
            }

            case "gdec_compost":
            {
                // Abonera de tablas con tierra y peladuras.
                v.Rect(-20, -26, 20, 0, Vg.Col(160, 115, 70), WoodDark, 1.3f);
                for (var y = -20; y < 0; y += 7)
                    v.Line(-20, y, 20, y, WoodDark, 1);
                v.Ellipse(0, -26, 19, 5, Vg.Col(95, 65, 40), WoodDark, 1);
                v.Circle(-7, -28, 2.4f, Vg.Col(240, 140, 50));
                v.Circle(5, -28.5f, 2, Vg.Col(120, 180, 80));
                v.Ellipse(9, -27, 3, 1.4f, Vg.Col(230, 220, 120));
                Steam(v, t, -32);
                return true;
            }

            case "gdec_wormery":
            {
                // Vermicompostador: tres cajones apilados con una lombriz asomando.
                var box = Vg.Col(90, 140, 110);
                for (var i = 0; i < 3; i++)
                {
                    var y = -(i * 12f);
                    v.Rect(-18, y - 11, 18, y, Vg.Darken(box, i * 0.06f), Vg.Col(50, 85, 65), 1.2f);
                    v.Line(-12, y - 5.5f, 12, y - 5.5f, Vg.Col(60, 100, 75), 1);
                }

                v.Rect(-20, -38, 20, -35, Vg.Col(70, 115, 90), Vg.Col(50, 85, 65), 1);
                var wig = MathF.Sin(t * 4) * 2;
                v.Curve(8, -38, 10 + wig, -45, 14, -44, Vg.Col(230, 140, 150), 2.6f);
                v.Circle(14, -44, 1.6f, Vg.Col(230, 140, 150));
                v.Circle(14.5f, -44.5f, 0.5f, Ink);
                v.Rect(-4, -4, 4, -1, Vg.Col(200, 200, 205), Vg.Col(120, 120, 130), 0.8f);
                Steam(v, t, -40);
                return true;
            }

            case "gdec_compost_mog":
            {
                // Abonera moguri: barril con orejas y pompón, de los que salen sacos.
                v.Rect(-17, -30, 17, 0, Vg.Col(170, 120, 80), WoodDark, 1.3f);
                v.Rect(-18, -24, 18, -21, Vg.Col(230, 190, 90));
                v.Rect(-18, -9, 18, -6, Vg.Col(230, 190, 90));
                v.Ellipse(0, -30, 17, 5, Vg.Col(95, 65, 40), WoodDark, 1);
                v.Tri(-16, -30, -8, -30, -14, -44, Vg.Col(252, 246, 238), Ink, 1.1f);
                v.Tri(16, -30, 8, -30, 14, -44, Vg.Col(252, 246, 238), Ink, 1.1f);
                v.Line(0, -34, 0, -46, Ink, 1.2f);
                v.Circle(0, -49, 4.5f, Vg.Col(225, 70, 80), Ink, 1.1f);
                v.Ellipse(-5, -16, 1.4f, 2, Ink);
                v.Ellipse(5, -16, 1.4f, 2, Ink);
                v.Circle(0, -13, 1.8f, Vg.Col(230, 120, 130));
                Steam(v, t, -36);
                return true;
            }

            case "gdec_mushroom_lamps":
            {
                // Setas que brillan de noche (se ponen dos, como los farolillos).
                for (var i = 0; i < 3; i++)
                {
                    var x = (i - 1) * 9f;
                    var h = i == 1 ? 22 : 14;
                    var col = Vg.Hsv(0.55f + (i * 0.08f), 0.5f, 1);
                    v.Rect(x - 1.8f, -h, x + 1.8f, 0, Vg.Col(240, 235, 220), Vg.Col(170, 160, 140), 0.8f);
                    v.Ellipse(x, -h, i == 1 ? 9 : 6, i == 1 ? 6 : 4, col, Vg.Darken(col, 0.4f), 1);
                    v.Circle(x - 2, -h - 1, 1.1f, Vg.Col(255, 255, 255, 200));
                    if (glow)
                        ScenePainter.AddLight(v.P(x, -h), 3 * v.Scale, col);
                }

                return true;
            }

            default:
                return false;
        }
    }

    /// <summary>Vapor que sale del abono (está calentito).</summary>
    private static void Steam(Vg v, float t, float y)
    {
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.5f) + (i * 0.33f)) % 1;
            var x = -8 + (i * 8) + (MathF.Sin((t * 2) + i) * 2);
            v.Circle(x, y - (k * 16), 2 + (k * 3), Vg.Col(255, 255, 255, (int)(90 * (1 - k))));
        }
    }

    // ---------------- Plagas y minijuegos ----------------

    /// <summary>Los bichos que se ven sobre una planta con plaga (uno por cada plaga, moviéndose).</summary>
    public static void Pests(Vg v, CropDef crop, int stage, int count, float t)
    {
        var high = Math.Max(8, HeightOf(crop, stage));
        for (var i = 0; i < count; i++)
        {
            var a = (t * (0.7f + (i * 0.23f))) + (i * 1.9f);
            var x = MathF.Sin(a) * (6 + (i * 2));
            var y = -4 - ((0.25f + (0.18f * i)) * high) + (MathF.Cos(a * 1.3f) * 2);
            Bug(At(v, x, y, 0.55f), i % 2, t + i, 0, 1);
        }
    }

    /// <summary>
    /// Un bicho, centrado en el origen. <paramref name="kind"/>: 0 pulgón, 1 oruga, 2 escarabajo, 3 mariquita.
    /// <paramref name="squash"/>: de 0 a 1, aplastado. <paramref name="hp"/>: al escarabajo con 1 se le ve el caparazón roto.
    /// </summary>
    public static void Bug(Vg v, int kind, float t, float squash, int hp)
    {
        if (squash > 0)
        {
            var a = 1 - squash;
            v.Ellipse(0, 2, 9 + (squash * 3), 3, Vg.Col(140, 190, 80, (int)(200 * a)));
            for (var i = 0; i < 5; i++)
                v.Circle(MathF.Cos(i * 1.3f) * 9, 2 + (MathF.Sin(i * 1.3f) * 3), 1.2f, Vg.Col(140, 190, 80, (int)(200 * a)));
            v.Star(0, -6 - (squash * 6), 3, Vg.Col(255, 255, 255, (int)(230 * a)), t * 4);
            return;
        }

        var wig = MathF.Sin(t * 10) * 0.8f;
        switch (kind)
        {
            case 1:
            {
                // Oruga: bolitas verdes que se mueven en onda.
                for (var i = 3; i >= 0; i--)
                {
                    var x = -6 + (i * 4);
                    var y = MathF.Sin((t * 8) + i) * 1.4f;
                    v.Circle(x, y, i == 3 ? 3.6f : 3.2f, Vg.Col(130, 200, 80), Vg.Col(70, 120, 40), 0.9f);
                }

                v.Circle(7, -1, 0.9f, Ink);
                v.Line(6, -3, 5, -6, Ink, 0.8f);
                v.Line(8, -3, 9, -6, Ink, 0.8f);
                break;
            }

            case 2:
            {
                // Escarabajo: caparazón morado brillante (hace falta darle dos veces).
                for (var i = -1; i <= 1; i++)
                {
                    v.Line(-3, i * 2.5f, -8, (i * 3.5f) + wig, Ink, 0.9f);
                    v.Line(3, i * 2.5f, 8, (i * 3.5f) - wig, Ink, 0.9f);
                }

                v.Ellipse(0, 0, 6, 7, Vg.Col(110, 70, 160), Ink, 1);
                v.Line(0, -6, 0, 7, Ink, 0.8f);
                v.Circle(0, -7, 3, Vg.Col(60, 40, 80), Ink, 0.8f);
                v.Ellipse(-2, -2, 1.5f, 2.5f, Vg.Col(220, 200, 255, 160));
                if (hp <= 1)
                {
                    v.Line(-4, 1, 1, 3, Vg.Col(255, 255, 255, 200), 1);
                    v.Line(1, 3, 3, -1, Vg.Col(255, 255, 255, 200), 1);
                }

                break;
            }

            case 3:
            {
                // Mariquita amiga.
                v.Ellipse(0, 0, 6, 5.5f, Vg.Col(225, 50, 50), Ink, 1);
                v.Line(0, -5, 0, 5, Ink, 0.8f);
                v.Circle(-2.8f, -1, 1.2f, Ink);
                v.Circle(2.8f, 1, 1.2f, Ink);
                v.Circle(-2.2f, 2.6f, 0.9f, Ink);
                v.Circle(0, -5.5f, 2.6f, Ink);
                v.Circle(-0.9f, -6, 0.6f, Vg.Col(255, 255, 255));
                v.Circle(0.9f, -6, 0.6f, Vg.Col(255, 255, 255));
                break;
            }

            default:
            {
                // Pulgón: verde claro con patitas.
                v.Line(-3, 2, -6, 4 + wig, Ink, 0.8f);
                v.Line(3, 2, 6, 4 - wig, Ink, 0.8f);
                v.Ellipse(0, 0, 4.5f, 3.6f, Vg.Col(170, 220, 90), Vg.Col(90, 130, 40), 0.9f);
                v.Circle(3.6f, -1, 2.2f, Vg.Col(150, 200, 80), Vg.Col(90, 130, 40), 0.8f);
                v.Circle(4.3f, -1.4f, 0.6f, Ink);
                v.Line(4.5f, -3, 6, -5.5f, Ink, 0.7f);
                break;
            }
        }
    }

    /// <summary>El martillo de aplastar bichos, con el centro de la cabeza en el origen.</summary>
    public static void Hammer(Vg v, float swing)
    {
        var w = v;
        w.Rotation = swing;
        w.Line(0, 0, 0, 22, Wood, 3.2f);
        w.Line(0, 16, 0, 22, Vg.Col(200, 60, 60), 3.6f);
        w.Rect(-9, -6, 9, 4, Vg.Col(170, 175, 185), Vg.Col(90, 95, 105), 1.2f);
        w.Rect(-10, -7, -7, 5, Vg.Col(140, 145, 155), Vg.Col(90, 95, 105), 1);
        w.Rect(7, -7, 10, 5, Vg.Col(140, 145, 155), Vg.Col(90, 95, 105), 1);
        w.Line(-6, -4, 4, -4, Vg.Col(230, 235, 240), 1);
    }

    /// <summary>Fruta podrida con gusanito (no hay que cogerla).</summary>
    public static void RottenFruit(Vg v, float t)
    {
        v.Circle(0, 2, 10, Vg.Col(150, 125, 80), Vg.Col(90, 70, 45), 1.3f);
        v.Circle(-3, 4, 3, Vg.Col(110, 90, 55));
        v.Circle(4, -1, 2, Vg.Col(110, 90, 55));
        var wig = MathF.Sin(t * 6) * 1.5f;
        v.Curve(4, -4, 8 + wig, -10, 11, -8, Vg.Col(230, 150, 160), 2.2f);
        v.Circle(11, -8, 1.3f, Vg.Col(230, 150, 160));
        v.Line(0, -8, 1, -12, WoodDark, 1.5f);
    }

    /// <summary>El árbol grande de «Sacude el árbol», con la base en el origen.</summary>
    public static void BigTree(Vg v, float width, float shake, float t)
    {
        var bark = Vg.Col(130, 90, 55);
        var barkDark = Vg.Col(90, 60, 35);
        Span<Vector2> trunk = stackalloc Vector2[] { new(-16, 0), new(16, 0), new(10, -130), new(-10, -130) };
        v.Poly(trunk, bark, barkDark, 1.5f);
        v.Line(-4, -20, -2, -90, barkDark, 1.2f);
        v.Line(5, -40, 6, -110, barkDark, 1.2f);
        v.Line(-8, -110, -40, -150, bark, 7);
        v.Line(8, -112, 44, -148, bark, 7);
        var leaf = Vg.Col(80, 150, 75);
        var half = width * 0.36f;
        for (var i = 0; i < 9; i++)
        {
            var x = -half + (i * (half * 2 / 8)) + (shake * ((i % 2 == 0) ? 1 : -1));
            var y = -172 + (MathF.Sin(i * 1.7f) * 12);
            v.Circle(x, y, 34, Vg.Darken(leaf, 0.08f * (i % 3)), Vg.Darken(leaf, 0.3f), 1.2f);
        }

        for (var i = 0; i < 7; i++)
        {
            var x = -half * 0.8f + (i * (half * 1.6f / 6)) - (shake * 0.6f);
            v.Circle(x, -150 + (MathF.Cos(i * 2.1f) * 8), 26, Vg.Lighten(leaf, 0.06f));
        }

        // Frutas colgando.
        for (var i = 0; i < 12; i++)
        {
            var x = -half * 0.9f + (i * (half * 1.8f / 11)) + (shake * 0.8f);
            var y = -140 - ((i * 37) % 40);
            v.Circle(x, y, 4.5f, ColorsOf(i % 2 == 0 ? "mirror_apple" : "la_noscean_orange").Fruit, Vg.Col(120, 40, 40), 1);
            v.Circle(x - 1.4f, y - 1.4f, 1.2f, Vg.Col(255, 255, 255, 180));
        }
    }

    // ---------------- Árboles frutales ----------------

    /// <summary>Hueco de árbol vacío: tierra con un cartelito.</summary>
    public static void OrchardEmpty(Vg v, float t)
    {
        v.Ellipse(0, 0, 26, 7, Vg.Col(120, 85, 55), Vg.Col(85, 60, 40), 1.2f);
        v.Ellipse(0, -1, 20, 4.5f, Vg.Col(140, 100, 65));
        v.Line(14, 0, 14, -22, WoodDark, 2);
        v.Rect(5, -30, 23, -20, Vg.Col(225, 195, 140), WoodDark, 1);
        v.Leaf0(14, -25, t);
    }

    private static void Leaf0(this Vg v, float x, float y, float t) => Leaf(v, x - 3, y + 1, 5, -0.6f + (MathF.Sin(t * 2) * 0.05f), Vg.Col(110, 170, 90));

    /// <summary>
    /// Árbol frutal con la base en el origen. <paramref name="growth"/>: de 0 (recién plantado) a 1 (crecido).
    /// <paramref name="fruit"/>: frutas que se ven colgando (las tandas listas).
    /// </summary>
    public static void FruitTree(Vg v, string id, float growth, int fruit, float t)
    {
        var def = GardenCatalog.Tree(id);
        v.Ellipse(0, 0, 24, 6, Vg.Col(0, 0, 0, 40));
        if (growth < 0.3f)
        {
            // Arbolito recién plantado: un palito con hojas que va creciendo.
            var h = 10 + (growth / 0.3f * 18);
            v.Ellipse(0, 0, 12, 3.5f, Vg.Col(120, 85, 55));
            v.Line(0, 0, 0, -h, Vg.Col(130, 95, 60), 2.2f);
            var sway = MathF.Sin(t * 2) * 0.08f;
            Leaf(v, 0, -h + 2, 8, -MathF.PI * 0.75f + sway, Vg.Col(110, 175, 90));
            Leaf(v, 0, -h + 2, 8, -MathF.PI * 0.25f + sway, Vg.Col(110, 175, 90));
            Leaf(v, 0, -h * 0.55f, 6, -MathF.PI * 0.85f + sway, Vg.Col(95, 160, 80));
            v.Line(-6, 0, 0, -h * 0.7f, Vg.Col(170, 140, 100), 1);
            return;
        }

        var k = 0.45f + (0.55f * Math.Clamp((growth - 0.3f) / 0.7f, 0, 1));
        var w = v;
        w.Scale *= k;
        var sw = MathF.Sin(t * 1.3f) * 1.2f;
        switch (id)
        {
            case "tree_shroom":
            {
                // Seta gigante: tronco blanco y sombrero de estrellas.
                Span<Vector2> stem = stackalloc Vector2[] { new(-9, 0), new(9, 0), new(6, -58), new(-6, -58) };
                w.Poly(stem, Vg.Col(240, 232, 215), Vg.Col(170, 160, 140), 1.3f);
                w.Ellipse(0, -60, 40, 22, Vg.Col(120, 80, 170), Vg.Col(70, 45, 110), 1.4f);
                w.Ellipse(0, -52, 36, 6, Vg.Col(225, 210, 240));
                for (var i = 0; i < 6; i++)
                    w.Star(-28 + (i * 11), -66 + ((i % 2) * 7), 2.4f + MathF.Sin(t * 3 + i), Vg.Col(255, 240, 170), t + i);
                break;
            }

            case "tree_crystal":
            {
                Trunk(w, Vg.Col(140, 150, 170), Vg.Col(90, 95, 115));
                for (var i = 0; i < 7; i++)
                {
                    var a = -MathF.PI / 2 + ((i - 3) * 0.38f);
                    var len = 26 + ((i % 3) * 7);
                    var bx = MathF.Cos(a) * 8;
                    var by = -62 + (MathF.Sin(a) * 4);
                    Span<Vector2> shard = stackalloc Vector2[] { new(bx - 5, by), new(bx + 5, by), new(bx + (MathF.Cos(a) * len), by + (MathF.Sin(a) * len)) };
                    w.Poly(shard, Vg.Col(150, 225, 245, 190), Vg.Col(80, 160, 200), 1.1f);
                }

                var g = 0.5f + (0.5f * MathF.Sin(t * 2));
                w.Circle(0, -78, 26, Vg.Col(180, 240, 255, (int)(30 + (30 * g))));
                break;
            }

            case "tree_cloud":
                Trunk(w, Vg.Col(200, 195, 190), Vg.Col(140, 135, 130));
                Crown(w, Vg.Col(245, 248, 255), Vg.Col(190, 205, 230), sw, puffy: true);
                break;
            case "tree_dragon":
            {
                Trunk(w, Vg.Col(110, 60, 50), Vg.Col(70, 35, 30));
                Crown(w, Vg.Col(225, 95, 55), Vg.Col(150, 50, 35), sw, puffy: false);
                var f = 0.85f + (0.15f * MathF.Sin(t * 7));
                for (var i = 0; i < 3; i++)
                    w.Ellipse(-16 + (i * 16), -104 - (i % 2 * 4), 4 * f, 8 * f, Vg.Col(255, 200, 80, 200));
                break;
            }

            case "tree_moon":
            {
                Trunk(w, Vg.Col(95, 85, 120), Vg.Col(60, 55, 85));
                Crown(w, Vg.Col(75, 85, 165), Vg.Col(45, 50, 110), sw, puffy: false);
                for (var i = 0; i < 5; i++)
                    w.Star(-22 + (i * 11), -96 + ((i * 13) % 30), 2 + MathF.Sin((t * 2.5f) + i), Vg.Col(230, 235, 255), t + i);
                break;
            }

            case "tree_cherry":
                Trunk(w, Vg.Col(120, 80, 70), Vg.Col(80, 50, 45));
                Crown(w, Vg.Col(240, 175, 205), Vg.Col(200, 120, 160), sw, puffy: false);
                break;
            case "tree_plum":
                Trunk(w, Wood, WoodDark);
                Crown(w, Vg.Col(105, 150, 85), Vg.Col(60, 100, 55), sw, puffy: false);
                break;
            case "tree_lemon":
                Trunk(w, Wood, WoodDark);
                Crown(w, Vg.Col(110, 175, 80), Vg.Col(65, 120, 50), sw, puffy: false);
                break;
            default:
                Trunk(w, Wood, WoodDark);
                Crown(w, Vg.Col(80, 150, 75), Vg.Col(45, 100, 45), sw, puffy: false);
                break;
        }

        // Frutas colgando cuando hay tandas listas.
        if (def == null || growth < 1 || fruit <= 0)
            return;
        ReadOnlySpan<Vector2> spots = stackalloc Vector2[] { new(-18, -70), new(16, -74), new(-4, -92), new(22, -92), new(-24, -90), new(4, -64) };
        var n = Math.Min(spots.Length, fruit * 2);
        for (var i = 0; i < n; i++)
        {
            var p = spots[i];
            var fv = w;
            fv.Origin = w.P(p.X + (sw * 0.6f), p.Y + (MathF.Sin((t * 2) + i) * 0.8f));
            fv.Scale *= 0.42f;
            Produce(fv, def.Fruit, t);
        }
    }

    private static void Trunk(Vg v, uint col, uint line)
    {
        Span<Vector2> trunk = stackalloc Vector2[] { new(-8, 0), new(8, 0), new(5, -58), new(-5, -58) };
        v.Poly(trunk, col, line, 1.3f);
        v.Line(-3, -46, -16, -64, col, 4);
        v.Line(3, -50, 15, -66, col, 4);
        v.Line(-2, -14, -1, -40, line, 0.9f);
    }

    private static void Crown(Vg v, uint col, uint line, float sway, bool puffy)
    {
        ReadOnlySpan<Vector3> puffs = stackalloc Vector3[] { new(-22, -72, 18), new(22, -74, 18), new(0, -96, 22), new(-12, -86, 20), new(13, -88, 20), new(0, -70, 18) };
        foreach (var p in puffs)
            v.Circle(p.X + sway, p.Y, p.Z + (puffy ? 2 : 0), col, line, 1.2f);
        foreach (var p in puffs)
            v.Circle(p.X + sway, p.Y, p.Z - 1.4f, col);
        v.Circle(-8 + sway, -94, 7, Vg.Lighten(col, puffy ? 0.02f : 0.12f));
        v.Circle(12 + sway, -80, 5, Vg.Lighten(col, puffy ? 0.02f : 0.1f));
    }

    /// <summary>Icono de un árbol frutal (crecido y con fruta) en un recuadro.</summary>
    public static void TreeIcon(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float t)
    {
        var size = max - min;
        dl.AddRectFilledMultiColor(min, max, Vg.Col(170, 215, 245), Vg.Col(170, 215, 245), Vg.Col(120, 180, 100), Vg.Col(120, 180, 100));
        dl.PushClipRect(min, max, true);
        FruitTree(new Vg(dl, new Vector2(min.X + (size.X / 2), max.Y - (size.Y * 0.08f)), size.Y / 130f), id, 1, 2, t);
        dl.PopClipRect();
    }
}
