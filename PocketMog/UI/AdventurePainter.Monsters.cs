using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Las criaturas de las aventuras, una a una. Miran a la izquierda (al moogle) y tienen los pies en el origen.</summary>
public static partial class AdventurePainter
{
    /// <summary>Una criatura. Origen: entre sus pies. <paramref name="fade"/>: 1 = entera, 0 = desaparecida.</summary>
    public static void Enemy(Vg v, string kind, float t, float fade = 1, bool hurt = false)
    {
        if (hurt)
            v.Origin += new Vector2(MathF.Sin(t * 60) * 2, 0);
        var f = new Foe(v, t, fade, hurt);
        switch (kind)
        {
            case "slime": Slime(f); break;
            case "bunny": Bunny(f); break;
            case "bee": Bee(f); break;
            case "ladybug": Ladybug(f); break;
            case "snail": Snail(f); break;
            case "shroom": Shroom(f); break;
            case "wolf": Wolf(f); break;
            case "boar": Boar(f); break;
            case "spider": Spider(f); break;
            case "butterfly": Butterfly(f); break;
            case "crab": Crab(f); break;
            case "bird": Gull(f); break;
            case "turtle": Turtle(f); break;
            case "jelly": Jelly(f); break;
            case "ghost": Ghost(f); break;
            case "treant": Treant(f); break;
            case "frog": Frog(f); break;
            case "bat": Bat(f); break;
            case "wisp": Wisp(f); break;
            case "golem": Golem(f); break;
            case "mole": Mole(f); break;
            case "scorpion": Scorpion(f); break;
            case "cactus": Cactus(f); break;
            case "snake": Snake(f); break;
            case "mummy": Mummy(f); break;
            case "armor": Armor(f); break;
            case "octopus": Octopus(f); break;
            case "penguin": Penguin(f); break;
            case "griffin": Griffin(f); break;
            case "salamander": Salamander(f); break;
            case "crystal": Crystal(f); break;
            case "drake": Drake(f); break;
            case "bomb": Bomb(f); break;
            case "star": FallenStar(f); break;
            default: Yeti(f); break;
        }
    }

    private static float Hop(float t) => MathF.Abs(MathF.Sin(t * 5)) * 4;

    // ---------------- Pradera y bosque ----------------

    private static void Slime(Foe f)
    {
        var b = MathF.Sin(f.T * 5);
        f.Shadow(21 + b);
        f = f.At(0, -Hop(f.T) * 0.4f, 1 + (b * 0.05f), 1 - (b * 0.07f));
        var green = f.C(112, 208, 142, 240);
        // Brotecito en la cabeza.
        f.V.Curve(1, -31, 2, -37, 5 + b, -41, f.C(80, 145, 80), 2.2f);
        f.V.Ellipse(0 + b, -41, 6, 3, f.C(130, 205, 90), f.Line, 1);
        f.V.Ellipse(10 + b, -43, 6, 3.2f, f.C(110, 190, 80), f.Line, 1);
        f.Blob(green, -23, -4, -22, -15, -13, -28, 0, -32, 13, -28, 22, -15, 23, -4, 14, 0, 0, -1, -14, 0);
        // Burbujas por dentro y brillo de gelatina.
        f.V.Circle(12, -8, 3, f.C(185, 245, 200, 150));
        f.V.Circle(16, -15, 1.8f, f.C(185, 245, 200, 150));
        f.V.Circle(-15, -7, 2.2f, f.C(185, 245, 200, 150));
        f.V.Curve(-16, -17, -13, -25, -5, -28, f.C(240, 255, 245, 210), 2.8f);
        f.V.Circle(0, -29, 1.4f, f.C(240, 255, 245, 210));
        f.Eyes(-9, 5, -15, 4.2f, f.C(40, 120, 100));
        f.Cheeks(-15, 11, -9);
        f.Mouth(-2, -10, 3.6f, open: true);
    }

    private static void Bunny(Foe f)
    {
        var hop = Hop(f.T);
        f.Shadow(16 - (hop * 0.6f));
        f = f.At(0, -hop);
        var fur = f.C(247, 238, 228);
        var pink = f.C(248, 175, 185);
        var ear = MathF.Sin(f.T * 5) * 2;
        f.Ball(14, -10, 5.5f, 5.5f, f.C(255, 252, 248), 1.2f);
        f.Blob(fur, -2, -40, -4, -52, -1 + ear, -63, 5 + ear, -62, 7, -50, 5, -40);
        f.Patch(pink, 1, -43, 0, -52, 2 + ear, -59, 4 + ear, -52, 3, -43);
        f.Blob(fur, -13, -38, -17, -50, -15 + ear, -61, -9 + ear, -60, -6, -50, -6, -39);
        f.Patch(pink, -11, -42, -13, -51, -12 + ear, -57, -9 + ear, -51, -8, -42);
        f.Ball(7, -3.5f, 9, 4, fur, 1.2f);
        f.Blob(fur, -10, -3, -11, -14, -5, -23, 6, -23, 13, -14, 13, -4, 3, -1);
        f.V.Ellipse(-4, -9, 6, 6.5f, f.C(255, 252, 247));
        f.Ball(-8, -2.5f, 6, 3, fur, 1.2f);
        f.Ball(-3, -30, 15, 13, fur);
        f.Tufts(-2, -31, 13, 12, -1.9f, -1.1f, 3, 4, fur);
        f.Eyes(-10, 3, -31, 3.8f, f.C(190, 90, 100));
        f.Cheeks(-14, 7, -26);
        f.V.Tri(-5.5f, -28, -1.5f, -28, -3.5f, -25.5f, f.C(240, 125, 145), f.Line, 0.8f);
        f.V.Arc(-5, -25, 1.7f, 1.6f, 0, MathF.PI, f.Line, 1.2f);
        f.V.Arc(-1.8f, -25, 1.7f, 1.6f, 0, MathF.PI, f.Line, 1.2f);
        f.V.Rect(-4.7f, -23.6f, -2.2f, -20.8f, f.C(255, 255, 255), f.Line, 0.7f);
    }

    private static void Bee(Foe f)
    {
        var flap = MathF.Sin(f.T * 26);
        f = f.At(0, -40 + (MathF.Sin(f.T * 4) * 5), rot: MathF.Sin(f.T * 2) * 0.06f);
        foreach (var (x, tilt) in new[] { (9f, 0.55f), (0f, 0.1f) })
        {
            var w = f.At(x, -9, 1, 0.75f + (0.25f * flap), tilt);
            w.V.Ellipse(0, -9, 6.5f, 11, w.C(214, 236, 255, 200), w.Line, 1.1f);
            w.V.Line(0, -1, 0, -15, w.C(150, 185, 220, 160), 0.9f);
            w.V.Ellipse(-2, -12, 1.8f, 4, w.C(255, 255, 255, 180));
        }

        var honey = f.C(252, 204, 64);
        var dark = f.C(72, 54, 58);
        f.Spike(16, 1, 15, 7, 24, 8, f.C(110, 90, 95));
        f.Ball(5, 2, 14, 10.5f, honey);
        foreach (var (x, h) in new[] { (3f, 10f), (9.5f, 9f), (15f, 6.4f) })
            f.V.Curve(x, 2 - h, x + 3, 2, x, 2 + h, dark, 3.6f);
        f.V.Curve(0, 11, -2, 15, -5, 15, f.Line, 1.6f);
        f.V.Curve(5, 12, 4, 16, 1, 17, f.Line, 1.6f);
        // Collar de pelo y cabeza.
        f.Tufts(-5, 0, 6, 8, -1.3f, 1.3f, 5, 3.5f, f.C(255, 236, 170));
        f.Ball(-11, -1, 9.5f, 9, honey);
        f.V.Curve(-14, -9, -17, -16, -22, -16, f.Line, 1.5f);
        f.V.Curve(-9, -10, -9, -18, -14, -20, f.Line, 1.5f);
        f.V.Circle(-22, -16, 1.9f, dark);
        f.V.Circle(-14, -20, 1.9f, dark);
        f.Eyes(-15.5f, -7, -2, 3.3f, f.C(120, 75, 40), brow: 1);
        f.Cheeks(-18, -4, 3, 2);
        f.V.Arc(-11.5f, 5.4f, 2.6f, 1.8f, MathF.PI + 0.3f, MathF.Tau - 0.3f, f.Line, 1.3f);
    }

    private static void Ladybug(Foe f)
    {
        var step = MathF.Sin(f.T * 6) * 2.5f;
        f.Shadow(24);
        foreach (var (x, k) in new[] { (-9f, 1), (2f, -1), (13f, 1) })
        {
            f.V.Curve(x, -8, x - 3 + (step * k), -6, x - 4 + (step * k), 0, f.Line, 2.8f);
            f.V.Circle(x - 4 + (step * k), -0.8f, 1.5f, f.Line);
        }

        var b = MathF.Sin(f.T * 3) * 0.6f;
        f.V.Curve(-21, -24, -24, -32, -29 + (step * 0.4f), -34, f.Line, 1.6f);
        f.V.Curve(-15, -25, -16, -34, -21 + (step * 0.4f), -38, f.Line, 1.6f);
        f.V.Circle(-29 + (step * 0.4f), -34, 2, f.C(225, 70, 65), f.Line, 0.8f);
        f.V.Circle(-21 + (step * 0.4f), -38, 2, f.C(225, 70, 65), f.Line, 0.8f);
        f.Ball(-17, -16, 10.5f, 10, f.C(74, 62, 82));
        f.Blob(f.C(236, 72, 64), -13, -7, -13, -20 - b, -4, -30 - b, 8, -32 - b, 20, -25 - b, 25, -12, 21, -5, 4, -3);
        f.V.Curve(-6, -29 - b, 8, -26, 23, -10, f.Line, 1.4f);
        foreach (var (x, y, r) in new[] { (-6f, -18f, 3.4f), (5f, -10f, 3.2f), (6f, -21.5f, 3f), (15f, -13f, 2.6f), (9f, -29f, 2f), (17f, -23f, 2f) })
            f.V.Ellipse(x, y - (b * 0.6f), r, r * 0.92f, f.C(70, 50, 60));
        f.V.Curve(-9, -20, -6, -27, 1, -29, f.C(255, 190, 180, 210), 2.4f);
        f.Eyes(-22, -13, -17, 3.6f, f.C(90, 130, 90));
        f.Cheeks(-25, -10, -12, 2);
        f.Mouth(-18, -11.5f, 2.6f);
    }

    private static void Snail(Foe f)
    {
        var slide = MathF.Sin(f.T * 2);
        var skin = f.C(238, 206, 158);
        f.V.Ellipse(8, 0.6f, 29, 1.8f, f.C(190, 235, 225, 120));
        f.Shadow(26);
        f = f.At(slide * 1.5f, 0, 1 + (slide * 0.03f));
        foreach (var (x, e) in new[] { (-17f, -13f), (-24f, -30f) })
        {
            var ex = e + (MathF.Sin((f.T * 2.4f) + x) * 1.6f);
            f.Limb(x, -20, x + ((ex - x) * 0.2f), -29, ex, -34, 2.6f, skin);
            f.Eye(ex, -37, 4, f.C(110, 80, 150));
        }

        f.Blob(skin, -29, -4, -29, -15, -24, -23, -16, -22, -11, -12, 2, -9, 18, -8, 31, -2, 18, 0, -8, 0, -22, 0);
        f.V.Curve(-20, -3.4f, 0, -1.8f, 22, -2.4f, Vg.WithAlpha(f.C(200, 160, 115), 0.8f), 1.6f);
        var shell = f.C(206, 128, 92);
        f.Ball(7, -23, 18, 17, shell);
        // Espiral.
        var prev = new Vector2(7 + 15.5f, -23);
        for (var i = 1; i <= 46; i++)
        {
            var a = i * 0.27f;
            var r = 15.5f * (1 - (i / 52f));
            var p = new Vector2(7 + (MathF.Cos(a) * r), -23 + (MathF.Sin(a) * r * 0.95f));
            f.V.Line(prev.X, prev.Y, p.X, p.Y, i % 2 == 0 ? f.C(140, 78, 62) : f.C(150, 86, 66), 2.2f);
            prev = p;
        }

        f.V.Curve(-5, -31, 0, -37, 7, -38, f.C(255, 225, 195, 220), 2.6f);
        f.Cheeks(-27, -18, -11, 2.2f);
        f.Mouth(-23.5f, -11.5f, 2.6f);
    }

    private static void Shroom(Foe f)
    {
        var hop = Hop(f.T);
        var sway = MathF.Sin(f.T * 5) * 1.5f;
        f.Shadow(15);
        var cream = f.C(252, 238, 212);
        f.Ball(-6, -2.5f - (hop * 0.5f), 5.5f, 3, f.C(215, 170, 125), 1.2f);
        f.Ball(6, -2.5f - (hop * 0.2f), 5.5f, 3, f.C(215, 170, 125), 1.2f);
        f = f.At(0, -hop, 1, 1, sway * 0.02f);
        f.Limb(-10, -13, -15, -12, -17, -16 + sway, 3.4f, cream);
        f.Limb(10, -13, 15, -12, 17, -11 - sway, 3.4f, cream);
        f.Blob(cream, -9, -4, -12, -14, -9, -26, 9, -26, 12, -14, 9, -4, 0, -2);
        f.V.Ellipse(0, -25, 21, 6, f.C(232, 196, 160), f.Line, 1.4f);
        for (var i = -4; i <= 4; i++)
            f.V.Line(i * 2.6f, -26, i * 4.4f, -21, f.C(196, 152, 118), 1);
        f.Blob(f.C(222, 78, 74), -24, -26, -21, -37, -11, -46, 0, -49, 11, -46, 21, -37, 24, -26, 12, -28.5f, 0, -29.5f, -12, -28.5f);
        foreach (var (x, y, rx, ry) in new[] { (-12f, -37f, 4.6f, 4f), (1f, -43f, 5f, 3.6f), (12f, -35f, 4f, 4f), (-1f, -33f, 2.6f, 2f), (-19f, -30f, 2.2f, 2.2f), (19f, -29.5f, 2f, 2f) })
            f.V.Ellipse(x, y, rx, ry, f.C(255, 250, 240));
        f.Eyes(-6, 4, -15, 3.4f, f.C(120, 70, 60));
        f.Cheeks(-9.5f, 7.5f, -10.5f, 2.2f);
        f.Mouth(-1, -11, 2.8f, open: true);
        f.Sparks(0, -46, 34, 13, 4, f.C(255, 235, 190, 190), 1.3f);
    }

    private static void Wolf(Foe f)
    {
        var step = MathF.Sin(f.T * 6) * 2;
        var b = MathF.Sin(f.T * 3) * 0.7f;
        var fur = f.C(146, 154, 180);
        var pale = f.C(224, 228, 240);
        f.Shadow(27, 2);
        f.Blob(fur, 21, -23, 29, -27, 35, -38 + step, 41, -37 + step, 41, -26, 34, -17, 24, -16);
        f.V.Tri(35, -38 + step, 41, -37 + step, 40, -30, pale);
        f.Limb(-4, -13, -4 - step, -6, -5 - step, -2, 4.6f, Vg.Darken(fur, 0.22f));
        f.Limb(21, -13, 24 + step, -6, 21 + step, -2, 4.6f, Vg.Darken(fur, 0.22f));
        f.Blob(fur, -12, -14, -13, -26, -4, -32 - b, 10, -31 - b, 22, -30, 27, -21, 23, -11, 8, -10);
        f.Tufts(-8, -24, 9, 9, -2.2f, -0.7f, 4, 5, Vg.Darken(fur, 0.1f));
        f.Patch(pale, -13, -20, -8, -26, -3, -19, -5, -11, -11, -11);
        f.Limb(-9, -12, -9 + step, -6, -11 + step, -2, 5, fur);
        f.Limb(15, -12, 17 - step, -6, 14 - step, -2, 5.4f, fur);
        f = f.At(-16, -32 - b, rot: -0.05f);
        f.Spike(-1, -7, 8, -5, 6, -20, fur);
        f.V.Tri(2, -8, 6, -7, 5.5f, -14, f.C(235, 170, 180));
        f.Spike(-9, -7, -1, -9, -8, -19, fur);
        f.Tufts(3, 1, 9, 9, -0.7f, 1.5f, 5, 4.5f, fur);
        f.Ball(0, 0, 11.5f, 10.5f, fur);
        f.Patch(pale, -10, 1, -4, 0, 3, 3, 1, 9, -7, 9);
        f.Blob(pale, -6, 1, -13, 0, -18, 3, -16, 7, -8, 8.5f, -3, 6);
        f.Ball(-17.5f, 1.8f, 2.6f, 2.1f, f.C(70, 58, 72), 0.8f);
        f.V.Curve(-16, 6, -11, 7.5f, -6, 5, f.Line, 1.3f);
        f.Tooth(-12, 6.4f, 1.2f);
        f.Eye(-5.5f, -2.5f, 3.2f, f.C(250, 195, 70), brow: 1);
        f.V.Line(1, -5, 5, -6, Vg.Darken(fur, 0.25f), 1.4f);
    }

    private static void Boar(Foe f)
    {
        var step = MathF.Sin(f.T * 6) * 2;
        var b = MathF.Sin(f.T * 3) * 0.7f;
        var fur = f.C(150, 104, 78);
        var dark = f.C(98, 66, 56);
        f.Shadow(27, 3);
        f.V.Curve(27, -23, 35, -28, 32, -34 + step, f.Line, 3.4f);
        f.V.Curve(27, -23, 35, -28, 32, -34 + step, fur, 1.8f);
        f.Tufts(32, -35 + step, 1, 1, -2.4f, -0.6f, 2, 5, dark);
        foreach (var (x, k, c) in new[] { (-3f, -1, 0.25f), (21f, 1, 0.25f), (-10f, 1, 0f), (14f, -1, 0f) })
        {
            f.Limb(x, -11, x, -6, x + (step * k), -3, 5.4f, Vg.Darken(fur, c));
            f.V.Rect(x - 3 + (step * k), -2.8f, x + 3 + (step * k), 0, dark, f.Line, 0.9f);
        }

        f.Tufts(6, -20, 19, 13, -2.7f, -0.4f, 9, 7, dark);
        f.Blob(fur, -15, -12, -15, -26, -4, -34 - b, 10, -34 - b, 24, -29, 30, -19, 25, -9, 8, -6);
        for (var i = 0; i < 3; i++)
            f.V.Curve(8 + (i * 6), -28 + (i * 2), 12 + (i * 6), -25 + (i * 2), 11 + (i * 6), -20 + (i * 2), f.C(206, 158, 118, 200), 1.8f);
        f = f.At(-16, -20, rot: MathF.Sin(f.T * 2) * 0.05f);
        f.Spike(-2, -10, 7, -9, 6, -20, fur);
        f.Spike(-11, -9, -5, -11, -13, -18, fur);
        f.Ball(0, 0, 13, 12, fur);
        f.Tufts(-2, -9, 6, 4, -2.4f, -0.7f, 3, 6, dark);
        f.Ball(-12, 3.5f, 6, 6.5f, f.C(232, 160, 146));
        f.V.Ellipse(-14.2f, 1.8f, 1.1f, 1.6f, f.C(120, 60, 66));
        f.V.Ellipse(-13.8f, 5.6f, 1.1f, 1.6f, f.C(120, 60, 66));
        f.V.Curve(-6, 9.5f, -11, 8, -10.5f, 0, f.Line, 4.6f);
        f.V.Curve(-6, 9.5f, -11, 8, -10.5f, 0, f.C(255, 248, 228), 2.8f);
        f.Eye(-4.5f, -4, 3, f.C(170, 80, 50), brow: 1);
        f.Cheeks(1, 1, 4, 2.4f);
    }

    private static void Spider(Foe f)
    {
        var y = -20 + (MathF.Sin(f.T * 3) * 1.4f);
        var purple = f.C(136, 104, 176);
        var dark = f.C(88, 66, 116);
        f.Shadow(26);
        for (var i = 3; i >= 0; i--)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var foot = (side * (14 + (i * 5.6f))) + (MathF.Sin((f.T * 7) + (i * 1.7f) + side) * 1.6f);
                var knee = side * (12 + (i * 4.8f));
                var ky = y - 16 + (i * 3.4f);
                f.V.Line(side * 5, y + 1, knee, ky, f.Line, 4.2f);
                f.V.Line(knee, ky, foot, -1, f.Line, 3.6f);
                f.V.Line(side * 5, y + 1, knee, ky, dark, 2.2f);
                f.V.Line(knee, ky, foot, -1, dark, 1.8f);
                f.V.Circle(knee, ky, 2, purple, f.Line, 0.8f);
            }
        }

        f.Tufts(6, y - 6, 14, 12, -2.6f, 0.5f, 8, 3.4f, purple);
        f.Ball(6, y - 6, 15, 13, purple);
        f.V.Star(9, y - 9, 6, f.C(250, 206, 110), 0.2f + (MathF.Sin(f.T * 2) * 0.1f));
        f.V.Circle(0, y - 14, 1.4f, f.C(250, 206, 110));
        f.V.Circle(16, y - 1, 1.4f, f.C(250, 206, 110));
        f.Ball(-9, y + 2, 11, 10, f.C(160, 126, 200));
        f.Eyes(-13.5f, -5, y + 1, 3.7f, f.C(200, 60, 90));
        f.V.Circle(-15, y - 5.5f, 1.6f, f.C(50, 36, 56));
        f.V.Circle(-3.4f, y - 5.5f, 1.6f, f.C(50, 36, 56));
        f.V.Circle(-15.4f, y - 6, 0.6f, f.C(255, 255, 255));
        f.V.Circle(-3.8f, y - 6, 0.6f, f.C(255, 255, 255));
        f.Cheeks(-17.5f, -1.5f, y + 6, 1.9f);
        f.V.Line(-12, y + 7, -6.5f, y + 7, f.Line, 1.3f);
        f.Tooth(-11, y + 7, 1.3f);
        f.Tooth(-7.5f, y + 7, 1.3f);
    }

    private static void Butterfly(Foe f)
    {
        var open = 0.5f + (0.5f * MathF.Abs(MathF.Sin(f.T * 5)));
        f = f.At(0, -36 + (MathF.Sin(f.T * 2.2f) * 5), rot: MathF.Sin(f.T * 1.4f) * 0.07f);
        foreach (var side in new[] { -1, 1 })
        {
            var w = f.At(side * 2, 0, side * open);
            w.Blob(w.C(178, 128, 236), 0, 2, 9, 2, 20, 6, 21, 14, 13, 19, 9, 27, 5, 19, 1, 11);
            w.V.Ellipse(12, 11, 4, 4.4f, w.C(255, 196, 224), w.C(120, 80, 180), 1);
            w.Blob(w.C(98, 140, 244), 0, -2, 4, -14, 14, -24, 26, -24, 28, -13, 21, -1, 10, 3);
            w.Patch(w.C(150, 194, 255), 5, -5, 9, -14, 17, -19, 23, -17, 20, -7, 12, -1);
            w.V.Circle(18, -13, 4.6f, w.C(255, 226, 120), w.C(70, 90, 190), 1.1f);
            w.V.Circle(18, -13, 2, w.C(90, 70, 160));
            w.V.Circle(25, -20, 1.3f, w.C(255, 255, 255, 220));
            w.V.Circle(26, -15, 1.1f, w.C(255, 255, 255, 220));
            w.V.Line(2, -3, 13, -10, w.C(70, 90, 190, 150), 1);
        }

        foreach (var side in new[] { -1, 1 })
        {
            f.V.Curve(side * 2, -17, side * 4, -27, side * 11, -28, f.Line, 1.5f);
            f.V.Circle(side * 11, -28, 2.1f, f.C(255, 206, 100), f.Line, 0.8f);
        }

        f.Blob(f.C(104, 82, 124), -3.4f, -8, -4, 4, -2, 14, 0, 18, 2, 14, 4, 4, 3.4f, -8);
        f.V.Line(-3.4f, 3, 3.4f, 3, f.C(200, 170, 225), 1.3f);
        f.V.Line(-3, 8, 3, 8, f.C(200, 170, 225), 1.3f);
        f.Ball(0, -12, 8, 7.4f, f.C(122, 98, 146));
        f.Eyes(-3.8f, 3, -12.5f, 2.9f, f.C(120, 90, 200));
        f.Cheeks(-6, 5.4f, -8.6f, 1.5f);
        f.Mouth(-0.4f, -8.8f, 1.6f);
        f.Sparks(0, 26, 40, 20, 4, f.C(255, 240, 170), 1.2f);
    }

    private static void Treant(Foe f)
    {
        var sway = MathF.Sin(f.T * 1.8f) * 2;
        var step = MathF.Sin(f.T * 6) * 1.2f;
        var bark = f.C(158, 114, 80);
        var dark = f.C(108, 74, 56);
        f.Shadow(22);
        foreach (var side in new[] { -1, 1 })
        {
            f.Limb(side * 6, -9, side * 9, -4, (side * 15) + step, -2, 5, bark);
            f.Limb(side * 3, -7, side * 4, -4, (side * 6) - step, -2, 4, bark);
        }

        f.Limb(-9, -25, -20, -24, -26, -36 + sway, 4.6f, bark);
        f.Limb(-20, -28 + (sway * 0.4f), -25, -28, -30, -29 + sway, 2.6f, bark);
        f.Limb(9, -23, 21, -22, 26, -33 - sway, 4.6f, bark);
        f.Limb(20, -26 - (sway * 0.4f), 25, -25, 30, -27 - sway, 2.6f, bark);
        foreach (var (x, y) in new[] { (-28f, -38f + sway), (28f, -35f - sway) })
        {
            f.V.Ellipse(x - 3, y, 5, 3, f.C(142, 202, 98), f.Line, 1);
            f.V.Ellipse(x + 3, y - 2, 5, 3, f.C(118, 182, 84), f.Line, 1);
        }

        f.Blob(bark, -13, -3, -11, -18, -11, -34, 0, -40, 11, -34, 11, -18, 13, -3, 0, -5);
        foreach (var (x, y0, y1) in new[] { (-8f, -34f, -28f), (8.6f, -30f, -20f), (-9f, -14f, -7f), (5f, -11f, -7f), (0f, -10f, -6f) })
            f.V.Curve(x, y0, x + 1.4f, (y0 + y1) / 2, x, y1, dark, 1.4f);
        // Copa.
        var top = f.At(sway, 0);
        foreach (var (x, y, r, g) in new[] { (-16f, -42f, 9.5f, 0f), (16f, -42f, 9.5f, 0f), (-8f, -52f, 10.5f, 0.06f), (9f, -52f, 10f, 0.06f), (0f, -45f, 13f, 0.12f) })
            top.Ball(x, y, r, r * 0.92f, Vg.Lighten(f.C(100, 170, 82), g), 1.3f);
        foreach (var (x, y) in new[] { (-14f, -46f), (7f, -54f), (14f, -42f), (-3f, -47f) })
        {
            top.V.Circle(x, y, 2.6f, f.C(232, 82, 72), f.Line, 0.8f);
            top.V.Circle(x - 0.8f, y - 0.9f, 0.8f, f.C(255, 220, 210));
        }

        f.V.Ellipse(-5.2f, -26, 4, 4.8f, f.C(66, 42, 42));
        f.V.Ellipse(4.6f, -26, 4, 4.8f, f.C(66, 42, 42));
        f.Glow(-5.2f, -25.6f, 2.2f, f.C(255, 220, 110));
        f.Glow(4.6f, -25.6f, 2.2f, f.C(255, 220, 110));
        f.V.Line(-10, -33, -2.4f, -30, dark, 2);
        f.V.Line(9.4f, -33, 1.8f, -30, dark, 2);
        f.V.Fan(new Vector2(-0.4f, -16), new Vector2[] { new(-6, -18), new(-3, -17), new(-1, -19), new(2, -17), new(6, -18), new(3.4f, -13), new(0, -14), new(-3, -12.4f) }, f.C(66, 42, 42), f.Line, 1);
    }

    // ---------------- Costa y agua ----------------

    private static void Crab(Foe f)
    {
        var b = MathF.Sin(f.T * 5);
        var shell = f.C(240, 106, 80);
        f.Shadow(24);
        foreach (var side in new[] { -1, 1 })
        {
            for (var i = 0; i < 3; i++)
                f.Limb(side * (9 + (i * 2)), -8, side * (18 + (i * 3)), -11 + (i * 2), (side * (16 + (i * 5))) + (MathF.Sin((f.T * 7) + i + side) * 1.5f), -1.5f, 2.6f, f.C(214, 86, 68));
            var lift = side * b * 2.5f;
            f.Limb(side * 13, -15, side * 24, -14, side * 23, -23 + lift, 4, shell);
            var c = f.At(side * 24, -27 + lift, side, 1, side * ((b * 0.1f) - 0.1f));
            c.Ball(0, 0, 8, 7.5f, shell);
            c.V.Tri(1, -2, -3, -10, 7, -10, f.C(214, 86, 68));
            c.Spike(-6, -5, 0, -7, -1, -14, shell);
            c.Spike(4, -6, 8, -2, 6, -13, shell);
        }

        f.V.Line(-6, -20, -7, -30, f.Line, 3.4f);
        f.V.Line(5, -20, 6, -30, f.Line, 3.4f);
        f.V.Line(-6, -20, -7, -30, shell, 1.8f);
        f.V.Line(5, -20, 6, -30, shell, 1.8f);
        f.Blob(shell, -20, -11, -18, -20 - (b * 0.4f), -8, -25 - (b * 0.4f), 8, -25 - (b * 0.4f), 18, -20 - (b * 0.4f), 20, -11, 11, -4, -11, -4);
        f.Patch(f.C(255, 216, 180), -14, -8, -7, -10, 7, -10, 14, -8, 8, -5, -8, -5);
        foreach (var (x, y, r) in new[] { (12f, -19f, 1.8f), (8f, -21.6f, 1.2f), (14.6f, -15f, 1.3f) })
            f.V.Circle(x, y, r, f.C(255, 184, 150));
        f.V.Curve(-15, -17, -13, -21, -7, -22.6f, f.C(255, 215, 195, 220), 2);
        f.Eyes(-7, 6, -32, 4, f.C(60, 110, 160));
        f.Cheeks(-13, 11, -13);
        f.Mouth(-1, -15, 3.4f, open: true);
        f.V.Circle(-15 - (b * 0.6f), -4, 1.5f, f.C(225, 245, 255, 190), f.C(150, 200, 230), 0.6f);
    }

    private static void Gull(Foe f)
    {
        var flap = MathF.Sin(f.T * 7);
        f = f.At(0, -50 + (MathF.Sin(f.T * 3) * 6), rot: MathF.Sin(f.T * 1.5f) * 0.05f);
        var white = f.C(250, 250, 252);
        var gray = f.C(176, 190, 212);
        // Ala de atrás.
        var back = f.At(3, -4, 1, flap);
        back.Blob(f.C(150, 164, 190), -4, 0, 2, -14, 14, -23, 18, -20, 12, -8, 8, 1);
        f.V.Fan(new Vector2(18, 1), new Vector2[] { new(11, -4), new(25, -5), new(22, -1), new(27, 1), new(22, 3), new(23, 7), new(11, 5) }, white, f.Line, 1.2f);
        f.Limb(4, 7, 6, 10, 9, 12, 1.8f, f.C(250, 170, 70));
        f.Limb(0, 8, 2, 11, 5, 13.5f, 1.8f, f.C(250, 170, 70));
        f.Blob(white, -14, -4, -7, -9, 5, -8, 15, -3, 15, 3, 5, 9, -7, 9, -14, 4);
        f.Ball(-13, -7, 9.5f, 9, white);
        f.Blob(f.C(255, 184, 70), -19, -9, -26, -8, -31, -4, -29, -1, -23, -3, -19, -3);
        f.V.Line(-28, -4.6f, -20, -5.6f, f.Line, 1.1f);
        f.V.Circle(-28, -2.6f, 1.3f, f.C(230, 80, 70));
        f.Eye(-14, -8.6f, 3.2f, f.C(70, 130, 180), brow: 0.6f);
        f.Cheeks(-11, -11, -3, 2.2f);
        // Ala de delante, con las puntas oscuras.
        var w = f.At(4, -2, 1, flap);
        w.Blob(f.C(70, 74, 96), 14, -20, 25, -28, 28, -25, 22, -14, 14, -12);
        w.Blob(gray, -6, 1, -3, -12, 8, -21, 19, -23, 20, -14, 12, -3, 6, 4);
        w.V.Curve(2, -3, 8, -10, 15, -17, f.C(120, 136, 166), 1.3f);
        w.V.Curve(7, -1, 12, -7, 18, -14, f.C(120, 136, 166), 1.3f);
    }

    private static void Turtle(Foe f)
    {
        var step = MathF.Sin(f.T * 3) * 2;
        var nod = MathF.Sin(f.T * 2) * 1.5f;
        var skin = f.C(162, 206, 122);
        f.Shadow(28);
        f.Spike(24, -10, 23, -5, 33, -4, skin);
        f.Ball(16 - step, -5, 6.5f, 5, Vg.Darken(skin, 0.15f), 1.2f);
        f.Ball(-9 + step, -5, 6.5f, 5, Vg.Darken(skin, 0.15f), 1.2f);
        f.Limb(-14, -11, -21, -12, -23, -18 + nod, 8, skin);
        f.Blob(f.C(232, 214, 160), -20, -9, -15, -13, 20, -13, 26, -9, 20, -5, -14, -5);
        f.Blob(f.C(92, 152, 106), -20, -12, -17, -25, -7, -34, 4, -36, 16, -33, 25, -23, 27, -12, 4, -10);
        var plate = f.C(142, 192, 122);
        f.V.Poly(new Vector2[] { new(-4, -28), new(3, -33), new(11, -28), new(8, -19), new(-1, -19) }, plate, f.C(60, 104, 78), 1.2f);
        f.V.Poly(new Vector2[] { new(-8, -29), new(-6, -20), new(-10, -14), new(-16, -16), new(-14, -24) }, plate, f.C(60, 104, 78), 1.2f);
        f.V.Poly(new Vector2[] { new(14, -28), new(20, -24), new(23, -16), new(16, -14), new(12, -20) }, plate, f.C(60, 104, 78), 1.2f);
        f.V.Poly(new Vector2[] { new(-1, -16), new(8, -16), new(11, -12.5f), new(-5, -12.5f) }, plate, f.C(60, 104, 78), 1.2f);
        f.V.Curve(-13, -26, -8, -33, 0, -34.5f, f.C(220, 245, 205, 210), 2);
        // Florecita en el caparazón.
        for (var i = 0; i < 5; i++)
            f.V.Circle(17 + (MathF.Cos(i * 1.257f) * 3), -34 + (MathF.Sin(i * 1.257f) * 3), 2.2f, f.C(255, 186, 206), f.Line, 0.6f);
        f.V.Circle(17, -34, 1.7f, f.C(255, 226, 110));
        f.Ball(-24, -22 + nod, 10, 9, skin);
        f.Eyes(-29, -20.6f, -23 + nod, 3.3f, f.C(110, 80, 50));
        f.Cheeks(-32, -17.5f, -18 + nod, 2);
        f.Mouth(-25.4f, -19 + nod, 2.6f);
        f.Ball(21 + step, -4, 6.5f, 4.5f, skin, 1.2f);
        f.Ball(-13 - step, -4, 6.5f, 4.5f, skin, 1.2f);
    }

    private static void Jelly(Foe f)
    {
        var puff = MathF.Sin(f.T * 3.6f);
        f = f.At(0, -40 + (MathF.Sin(f.T * 2.2f) * 4));
        f.V.Circle(0, -4, 25, f.C(255, 190, 235, 32));
        for (var i = -3; i <= 3; i++)
        {
            var wave = MathF.Sin((f.T * 3.4f) + (i * 0.9f)) * 3;
            var len = 27 - (MathF.Abs(i) * 3);
            f.V.Curve(i * 4.8f, 3, (i * 5.4f) + wave, 4 + (len * 0.5f), (i * 5) - wave, len, i % 2 == 0 ? f.C(250, 160, 214, 230) : f.C(196, 150, 240, 230), i % 2 == 0 ? 3 : 2);
            f.V.Circle((i * 5) - wave, len, 1.4f, f.C(255, 225, 245, 230));
        }

        var c = f.At(0, 0, 1 + (puff * 0.05f), 1 - (puff * 0.06f));
        c.Blob(f.C(244, 158, 214, 236), -21, 2, -20, -10, -11, -20, 0, -23, 11, -20, 20, -10, 21, 2, 14, 6, 7, 3, 0, 6.5f, -7, 3, -14, 6);
        foreach (var (x, y, r) in new[] { (9f, -14f, 2.8f), (14f, -7f, 2f), (3f, -18f, 1.8f) })
            c.V.Circle(x, y, r, f.C(255, 214, 240, 210));
        c.V.Curve(-15, -9, -12, -17, -4, -19.6f, f.C(255, 245, 252, 230), 2.8f);
        c.Eyes(-8, 5, -5, 3.8f, f.C(150, 70, 170));
        c.Cheeks(-13, 10, 0);
        c.Mouth(-1.6f, -1.6f, 2.6f);
        f.Sparks(0, -18, 34, 14, 3, f.C(235, 250, 255, 200), 1.5f);
    }

    private static void Octopus(Foe f)
    {
        var body = f.C(236, 112, 126);
        var b = MathF.Sin(f.T * 3);
        f.Shadow(26);
        foreach (var i in new[] { -4, 4, -3, 3, -2, 2, -1, 1 })
        {
            var wave = MathF.Sin((f.T * 3.4f) + (i * 1.3f)) * 2.4f;
            var x = i * 6.4f;
            f.Limb(i * 2.6f, -15, i * 4.6f, -6.4f, x + wave, -3.4f, 5, i % 2 == 0 ? body : Vg.Darken(body, 0.1f));
            f.V.Circle(x + wave - 1.2f, -2.8f, 1, f.C(255, 205, 205));
            f.V.Circle(x + wave + 1.4f, -3, 1, f.C(255, 205, 205));
        }

        f = f.At(0, -Hop(f.T) * 0.3f, 1 + (b * 0.02f), 1 - (b * 0.02f));
        f.Blob(body, -14, -11, -19, -26, -20, -40, -11, -51, 0, -54, 11, -51, 20, -40, 19, -26, 14, -11, 0, -8);
        foreach (var (x, y, r) in new[] { (10f, -45f, 3f), (15f, -37f, 2f), (4f, -49f, 1.9f), (-14f, -31f, 1.8f) })
            f.V.Circle(x, y, r, f.C(206, 78, 100));
        f.V.Curve(-14.5f, -38, -13, -46, -5, -49.6f, f.C(255, 214, 214, 220), 2.8f);
        f.Eyes(-8, 6, -27, 4.6f, f.C(240, 170, 60));
        f.Cheeks(-14, 12, -20, 3);
        f.Ball(-1, -17.5f, 3.6f, 3.4f, f.C(248, 160, 160), 1.1f);
        f.V.Circle(-1.4f, -17.5f, 1.5f, f.C(120, 46, 64));
    }

    private static void Frog(Foe f)
    {
        var hop = Hop(f.T);
        var green = f.C(122, 200, 92);
        var puff = 0.5f + (0.5f * MathF.Sin(f.T * 2.4f));
        f.Shadow(22 - (hop * 0.5f));
        f = f.At(0, -hop * 0.8f);
        foreach (var side in new[] { -1, 1 })
        {
            f.Ball(side * 16, -8, 7.5f, 7.5f, Vg.Darken(green, 0.08f), 1.3f);
            f.V.Fan(new Vector2(side * 17, -1.5f), new Vector2[] { new(side * 12, -4), new(side * 20, -4), new(side * 27, -1), new(side * 22, -1.4f), new(side * 23, 1), new(side * 18, -0.2f), new(side * 16, 1.2f), new(side * 13, -0.4f) }, Vg.Lighten(green, 0.12f), f.Line, 1.1f);
        }

        f.Blob(green, -18, -6, -20, -17, -15, -28, 0, -31, 15, -28, 20, -17, 18, -6, 0, -2);
        f.V.Ellipse(0, -9 - puff, 13, 6 + (puff * 1.6f), f.C(238, 244, 190), f.C(170, 200, 120), 1);
        foreach (var (x, y, r) in new[] { (13f, -24f, 2.2f), (16f, -18f, 1.6f), (4f, -28.6f, 1.6f), (-16f, -19f, 1.4f) })
            f.V.Ellipse(x, y, r, r * 0.8f, f.C(82, 158, 70));
        foreach (var side in new[] { -1, 1 })
        {
            f.Limb(side * 9, -9, side * 9, -4, side * 7, -1.4f, 3.4f, Vg.Lighten(green, 0.08f));
            f.Ball(side * 9.5f, -31, 7.4f, 7, green);
            f.Eye((side * 9.5f) - 0.6f, -31.4f, 4.8f, f.C(240, 180, 50), left: side < 0);
        }

        f.V.Curve(-13, -20, -1, -13.5f, 12, -20, f.Line, 1.6f);
        f.V.Curve(-13, -20, -14.5f, -21, -14.6f, -22, f.Line, 1.4f);
        f.V.Curve(12, -20, 13.5f, -21, 13.6f, -22, f.Line, 1.4f);
        f.Cheeks(-14, 13, -17);
        // Hoja de nenúfar en la cabeza.
        f.V.Fan(new Vector2(0, -37), new Vector2[] { new(-11, -37), new(-6, -40.5f), new(2, -41), new(10, -38.5f), new(4, -37), new(9, -35), new(0, -33.6f), new(-8, -34.5f) }, f.C(82, 172, 112), f.Line, 1.1f);
        f.V.Circle(-3, -39.6f, 2.4f, f.C(255, 180, 208), f.Line, 0.8f);
    }

    // ---------------- Cuevas, ruinas y noche ----------------

    private static void Bat(Foe f)
    {
        var w = MathF.Sin(f.T * 11);
        f = f.At(0, -60 + (MathF.Sin(f.T * 4) * 5));
        var fur = f.C(134, 104, 168);
        foreach (var side in new[] { -1, 1 })
        {
            var g = f.At(side * 5, -1, side, 1, side * (-0.12f + (w * 0.32f)));
            g.V.Fan(new Vector2(9, -1), new Vector2[] { new(0, -5), new(9, -13), new(24, -14), new(27, -3), new(22, 0), new(19, 8), new(14, 4), new(9, 11), new(5, 5), new(0, 6) }, f.C(98, 72, 132), f.Line, 1.4f);
            g.V.Fan(new Vector2(10, -2), new Vector2[] { new(2, -3), new(9, -10), new(22, -11), new(23, -3), new(18, 4), new(13, 2), new(8, 7), new(3, 3) }, f.C(192, 128, 176));
            g.V.Line(1, -4, 9, -12.4f, f.C(98, 72, 132), 2);
            g.V.Line(9, -12, 19, 6, f.C(98, 72, 132), 1.4f);
            g.V.Line(9, -12, 9, 9, f.C(98, 72, 132), 1.4f);
        }

        f.Limb(-3, 9, -4, 12, -4, 13, 2, f.C(98, 72, 132));
        f.Limb(3, 9, 4, 12, 4, 13, 2, f.C(98, 72, 132));
        f.Spike(-10, -6, -2, -10, -11, -20, fur);
        f.V.Tri(-8.4f, -9, -5, -10.4f, -9.8f, -16, f.C(236, 160, 190));
        f.Spike(2, -10, 10, -6, 11, -20, fur);
        f.V.Tri(5, -10.4f, 8.4f, -9, 9.8f, -16, f.C(236, 160, 190));
        f.Ball(0, 0, 12, 11.5f, fur);
        f.Tufts(0, 3, 9, 7, 0.6f, MathF.PI - 0.6f, 5, 3, f.C(206, 180, 226));
        f.V.Ellipse(0, 4, 8, 6, f.C(206, 180, 226));
        f.Eyes(-5.4f, 4.4f, -2.4f, 4, f.C(250, 190, 60));
        f.Cheeks(-9, 8, 3, 2);
        f.V.Curve(-4, 3.4f, -0.5f, 6, 3, 3.4f, f.Line, 1.3f);
        f.Tooth(-2.4f, 4.4f, 1);
        f.Tooth(1.4f, 4.4f, 1);
    }

    private static void Ghost(Foe f)
    {
        f = f.At(0, -32 + (MathF.Sin(f.T * 2.4f) * 4), rot: MathF.Sin(f.T * 1.6f) * 0.05f);
        f.V.Circle(0, -3, 26, f.C(190, 210, 255, 34));
        var w = MathF.Sin(f.T * 4) * 2;
        var body = f.C(232, 238, 255, 232);
        f.Blob(body, -15, 2, -23, -1 - w, -25, 5 - w, -16, 9);
        f.Blob(body, 15, 2, 23, -1 + w, 25, 5 + w, 16, 9);
        f.Blob(body, -17, 6, -17, -12, -10, -24, 0, -28, 10, -24, 17, -12, 17, 6, 17 + w, 19, 11 + w, 15, 6 + w, 21, w, 15, -6 + w, 21, -11 + w, 15, -17 + w, 19);
        f.V.Curve(-12.6f, -12, -10, -21, -3, -24.4f, f.C(255, 255, 255, 240), 2.8f);
        f.Eyes(-7.4f, 5, -8, 4.4f, f.C(110, 120, 220));
        f.Cheeks(-12.4f, 10, -1.6f, 3);
        f.Mouth(-1.4f, -2, 3.6f, open: true);
        f.V.Line(-4, 9, 4, 9, f.C(160, 175, 225, 150), 1.3f);
        f.V.Line(-7, 13, 0, 13.4f, f.C(160, 175, 225, 150), 1.3f);
        foreach (var side in new[] { -1, 1 })
        {
            var x = side * (24 + MathF.Sin((f.T * 1.7f) + side));
            var y = -15 + (MathF.Sin((f.T * 2.1f) + (side * 1.4f)) * 4);
            f.Flame(x, y + 3, 5.5f, 9, f.C(120, 160, 255, 190), f.C(180, 215, 255, 220), f.C(255, 255, 255, 230), side);
        }
    }

    private static void Wisp(Foe f)
    {
        f = f.At(MathF.Sin(f.T * 1.3f) * 3, -30 + (MathF.Sin(f.T * 2.6f) * 5));
        var pulse = 1 + (0.06f * MathF.Sin(f.T * 5));
        f.V.Circle(0, 0, 27 * pulse, f.C(110, 200, 255, 30));
        f.V.Circle(0, 0, 21 * pulse, f.C(110, 200, 255, 45));
        f.Flame(-9, 9, 17, 31, f.C(70, 150, 240), f.C(110, 200, 255), f.C(170, 230, 255), 1);
        f.Flame(9, 9, 17, 29, f.C(70, 150, 240), f.C(110, 200, 255), f.C(170, 230, 255), 3);
        f.Flame(0, 14, 32, 47, f.C(70, 150, 240), f.C(110, 200, 255), f.C(160, 226, 255), 0);
        f.V.Circle(0, 3, 12.6f, f.C(120, 208, 255));
        f.V.Ellipse(0, 5, 9.6f, 8.4f, f.C(214, 244, 255));
        f.Eyes(-5, 4, 2.6f, 3.4f, f.C(50, 110, 210));
        f.Cheeks(-8.6f, 7.6f, 7.2f, 2);
        f.Mouth(-0.6f, 6.4f, 2, open: true);
        f.Sparks(0, 2, 44, 28, 6, f.C(200, 240, 255), 1.7f);
    }

    private static void Golem(Foe f)
    {
        var b = MathF.Sin(f.T * 2);
        var stone = f.C(160, 154, 160);
        var moss = f.C(126, 176, 96);
        var rune = f.C(110, 225, 255);
        f.Shadow(25);
        foreach (var side in new[] { -1, 1 })
            f.Blob(Vg.Darken(stone, 0.12f), (side * 9) - 7, -1, (side * 9) - 7, -11, (side * 9) + 6, -12, (side * 9) + 8, -1);
        foreach (var side in new[] { -1, 1 })
        {
            var g = f.At(side * 24, -34 + (side * b * 1.4f));
            g.Ball(0, -6, 7.5f, 7.5f, stone);
            g.Blob(Vg.Darken(stone, 0.06f), -5, -1, 5, -1, 8, 13, 5, 21, -5, 21, -8, 13);
            g.V.Line(-3, 21, -3, 16.5f, f.Line, 1.2f);
            g.V.Line(1.4f, 21, 1.4f, 16.5f, f.Line, 1.2f);
        }

        f.Blob(stone, -19, -14, -21, -30, -17, -43, 0, -46, 17, -43, 21, -30, 19, -14, 0, -9);
        f.V.Fan(new Vector2(13, -41), new Vector2[] { new(2, -45.6f), new(12, -45), new(18, -42), new(20.6f, -34), new(16, -36), new(13, -33), new(10, -39), new(5, -39) }, moss, f.Line, 1);
        // Runa del pecho y grietas.
        var k = 0.6f + (0.4f * MathF.Sin(f.T * 3));
        f.V.Circle(0, -27, 10, Vg.WithAlpha(rune, 0.22f * k));
        f.V.Poly(new Vector2[] { new(0, -35), new(6, -27), new(0, -19), new(-6, -27) }, f.C(70, 74, 92), f.Line, 1.2f);
        f.V.Poly(new Vector2[] { new(0, -32), new(3.6f, -27), new(0, -22), new(-3.6f, -27) }, Vg.WithAlpha(rune, 0.6f + (0.4f * k)));
        f.V.Outline(new Vector2[] { new(-18, -33), new(-13, -31), new(-11, -26), new(-14, -22) }, f.C(110, 100, 112), 1.4f, false);
        f.V.Outline(new Vector2[] { new(18, -20), new(12, -18), new(10, -13) }, f.C(110, 100, 112), 1.4f, false);
        f = f.At(-1, -52 - (b * 0.6f));
        f.Blob(Vg.Lighten(stone, 0.06f), -13, 7, -14, -4, -9, -11, 8, -12, 14, -5, 13, 7, 0, 9);
        f.V.Fan(new Vector2(-2, -11), new Vector2[] { new(-11, -8), new(-6, -13), new(3, -14.4f), new(8, -12), new(4, -9), new(1, -6), new(-3, -9.4f), new(-6, -5) }, moss, f.Line, 1);
        f.V.Curve(1, -13, 1, -18, 4 + b, -20, f.C(90, 140, 70), 1.5f);
        f.V.Circle(4 + b, -20.4f, 2.2f, f.C(255, 220, 110), f.Line, 0.8f);
        f.V.Rect(-10.6f, -4, 8.6f, 2.4f, f.C(66, 62, 80), f.Line, 1);
        f.Glow(-5.6f, -0.8f, 2.4f, rune);
        f.Glow(4, -0.8f, 2.4f, rune);
        f.V.Line(-5, 5.6f, 3.4f, 5.6f, f.C(110, 100, 112), 1.6f);
    }

    private static void Mole(Foe f)
    {
        var dig = MathF.Sin(f.T * 6);
        var fur = f.C(128, 104, 118);
        f = f.At(0, 0);
        var m = f.At(0, -Hop(f.T) * 0.4f);
        // Pico al hombro.
        var pick = m.At(19, -18, rot: 0.35f + (dig * 0.12f));
        pick.V.Line(0, 14, 0, -22, f.Line, 4.2f);
        pick.V.Line(0, 14, 0, -22, f.C(190, 135, 84), 2.4f);
        pick.V.Fan(new Vector2(0, -21), new Vector2[] { new(-13, -15), new(-7, -22), new(0, -25), new(7, -22), new(13, -15), new(6, -18.4f), new(0, -19.6f), new(-6, -18.4f) }, f.C(190, 202, 222), f.Line, 1.2f);
        m.Blob(fur, -17, -4, -18, -20, -14, -34, 0, -40, 14, -34, 18, -20, 17, -4, 0, 0);
        m.V.Ellipse(-1, -11, 11.5f, 10, f.C(196, 170, 172));
        foreach (var side in new[] { -1, 1 })
        {
            var h = m.At(side * 17, -15 + (side * dig * 2), side);
            for (var i = -1; i <= 1; i++)
                h.Spike(5, (i * 3.6f) - 1.8f, 5, (i * 3.6f) + 1.8f, 12, i * 4.4f, f.C(255, 250, 236), 0.9f);
            h.Ball(1.4f, 0, 6.6f, 5.6f, f.C(244, 180, 172), 1.2f);
        }

        // Casco con farol.
        m.V.Tri(-5, -45, -25, -57, -27, -40, f.C(255, 246, 180, 60));
        m.Blob(f.C(250, 200, 74), -17, -33, -14, -43, -5, -49, 5, -49, 14, -43, 17, -33, 0, -35);
        m.V.Line(0, -49, 0, -36, f.C(212, 150, 46), 2.6f);
        m.V.Ellipse(0, -33.6f, 19, 3.4f, f.C(236, 176, 56), f.Line, 1.3f);
        m.Ball(-4, -41, 4.6f, 4.6f, f.C(255, 252, 214), 1.2f);
        m.Eyes(-8.4f, 5, -26.6f, 2.9f, f.C(90, 70, 90));
        m.Cheeks(-13, 10, -21.6f, 2.2f);
        m.Ball(-2, -21.6f, 4.6f, 3.8f, f.C(246, 132, 146), 1.1f);
        m.V.Line(-6, -20, -14, -19, f.Line, 0.9f);
        m.V.Line(2, -20, 10, -19, f.Line, 0.9f);
        m.V.Rect(-3.6f, -17.4f, -0.4f, -13.6f, f.C(255, 255, 250), f.Line, 0.8f);
        // Montón de tierra.
        var soil = f.C(150, 110, 82);
        foreach (var (x, y, r) in new[] { (-21f, -3f, 5.4f), (20f, -3f, 5.8f), (-12f, -4f, 6f), (11f, -4f, 6.4f), (-1f, -3f, 6.6f) })
            f.Ball(x, y, r, r * 0.8f, soil, 1.2f);
        f.V.Circle(-14, -5, 1.1f, f.C(206, 170, 130));
        f.V.Circle(9, -5.6f, 1.3f, f.C(206, 170, 130));
        f.V.Poly(new Vector2[] { new(18, -8), new(21, -5), new(18, -1.4f), new(15, -5) }, f.C(120, 210, 250), f.Line, 0.9f);
    }

    private static void Mummy(Foe f)
    {
        var cloth = f.C(240, 228, 198);
        var fold = f.C(192, 172, 134);
        var arms = MathF.Sin(f.T * 2.5f) * 2;
        var step = MathF.Sin(f.T * 5);
        f.Shadow(18);
        f.V.Curve(9, -20, 19, -18 + arms, 20, -7 + arms, f.Line, 4);
        f.V.Curve(9, -20, 19, -18 + arms, 20, -7 + arms, cloth, 2.4f);
        f.Limb(5, -13, 6, -7, 5 + step, -2.6f, 6.6f, cloth);
        f.Limb(-5, -13, -6, -7, -6 - step, -2.6f, 6.6f, cloth);
        f.Limb(7, -31, -4, -27, -19, -27 - arms, 5.6f, Vg.Darken(cloth, 0.08f));
        f.Blob(cloth, -11, -12, -12, -26, -10, -37, 0, -39, 10, -37, 12, -26, 11, -12, 0, -9);
        foreach (var (y0, y1) in new[] { (-32f, -29f), (-25f, -27f), (-20f, -17f), (-13f, -15f) })
            f.V.Curve(-11, y0, 0, y1 + 2.4f, 11, y1, fold, 1.4f);
        // Amuleto.
        f.V.Curve(-8, -36, 0, -28, 8, -36, f.C(236, 186, 70), 1.6f);
        f.Ball(0, -30, 3.4f, 3.4f, f.C(70, 180, 190), 1);
        f.Limb(-7, -32, -16, -36, -24, -34 + arms, 5.8f, cloth);
        f.V.Line(-13, -37 + (arms * 0.4f), -12, -31 + (arms * 0.4f), fold, 1.2f);
        f.V.Line(-19, -38 + (arms * 0.7f), -18, -31.6f + (arms * 0.7f), fold, 1.2f);
        f.V.Curve(-23, -31 + arms, -26, -24, -23 + arms, -19 + arms, f.Line, 3.4f);
        f.V.Curve(-23, -31 + arms, -26, -24, -23 + arms, -19 + arms, cloth, 2);
        f = f.At(0, -49, rot: MathF.Sin(f.T * 2) * 0.05f);
        f.V.Curve(9, -6, 17, -10, 20, -4 + arms, f.Line, 3.8f);
        f.V.Curve(9, -6, 17, -10, 20, -4 + arms, cloth, 2.2f);
        f.Blob(cloth, -13, 1, -11, -10, 0, -14, 11, -10, 13, 1, 9, 10, 0, 12, -9, 10);
        f.V.Curve(-10.6f, -8, 0, -9, 10, -5.6f, fold, 1.4f);
        f.V.Curve(-6, -12, 3, -12, 9.6f, -9.4f, fold, 1.4f);
        f.V.Curve(-11.6f, 6, 0, 9, 11.4f, 5, fold, 1.4f);
        f.V.Fan(new Vector2(-1, -0.6f), new Vector2[] { new(-12, -3), new(0, -4.6f), new(11.6f, -2.6f), new(11, 3.4f), new(0, 2.4f), new(-11.6f, 4) }, f.C(72, 54, 68), f.Line, 1);
        f.Glow(-5.8f, -0.4f, 2.5f, f.C(255, 214, 90));
        f.Glow(4.6f, -0.6f, 2.5f, f.C(255, 214, 90));
    }

    private static void Armor(Foe f)
    {
        var steel = f.C(158, 170, 200);
        var dark = f.C(106, 116, 148);
        var gold = f.C(240, 196, 88);
        var swing = MathF.Sin(f.T * 2.4f) * 2;
        f.Shadow(23);
        // Capa.
        f.Blob(f.C(150, 54, 76), -8, -38, 9, -38, 18 + swing, -6, 6, -4, -8, -5, -15 + (swing * 0.5f), -7);
        foreach (var side in new[] { -1, 1 })
        {
            f.Blob(dark, (side * 7) - 4.6f, -14, (side * 7) + 4.6f, -14, (side * 7) + 5, -4, (side * 7) - 5, -4);
            f.Blob(steel, (side * 7) - 7.6f, -0.4f, (side * 7) - 6, -5, (side * 7) + 4, -6, (side * 7) + 5.4f, -0.4f);
        }

        f.Blob(steel, -14, -36, 0, -40, 14, -36, 13, -22, 9, -12, -9, -12, -13, -22);
        f.V.Line(0, -38, 0, -13, dark, 1.2f);
        f.V.Star(0, -27, 6, gold, 0);
        f.V.Rect(-10, -15.6f, 10, -12, gold, f.Line, 1);
        f.Limb(14, -34, 22, -30, 20, -21 - swing, 5.4f, dark);
        f.Ball(14, -37, 7.4f, 6.6f, steel, 1.3f);
        f.V.Circle(14, -36, 1.4f, gold);

        // Brazo de la espada: por delante del cuerpo, con la espada agarrada por la empuñadura.
        var grip = new Vector2(-21, -19.4f + swing);
        f.Limb(-15.4f, -32, -23.4f, -28, grip.X, grip.Y, 5.4f, dark);
        f.Ball(-14, -37, 7.4f, 6.6f, steel, 1.3f);
        f.V.Circle(-14, -36, 1.4f, gold);
        var sw = f.At(grip.X, grip.Y, rot: -0.1f + (swing * 0.02f));
        sw.V.Rect(-1.5f, -5, 1.5f, 6.4f, f.C(120, 76, 60), f.Line, 0.9f);
        sw.V.Circle(0, 7.6f, 2.2f, gold, f.Line, 1);
        sw.V.Poly(new Vector2[] { new(-3, -6.4f), new(-3, -36), new(0, -42), new(3, -36), new(3, -6.4f) }, f.C(226, 234, 248), f.Line, 1.3f);
        sw.V.Poly(new Vector2[] { new(0.2f, -6.8f), new(0.2f, -40.4f), new(2.4f, -35.8f), new(2.4f, -6.8f) }, f.C(186, 198, 224));
        sw.V.Line(0, -8.4f, 0, -35, f.C(150, 164, 196), 1);
        sw.V.Line(-1.8f, -12, -1.8f, -33, f.C(255, 255, 255, 210), 0.9f);
        sw.Blob(gold, -8, -8.2f, -4, -7.4f, 4, -7.4f, 8, -8.2f, 7.4f, -4.4f, 0, -3.6f, -7.4f, -4.4f);
        sw.V.Circle(0, -5.8f, 1.3f, f.C(214, 70, 92), f.Line, 0.7f);

        // Guantelete cerrado alrededor de la empuñadura: puño, dedos y pulgar.
        sw.Ball(0.2f, 0.6f, 5.2f, 4.5f, steel, 1.3f);
        for (var i = 0; i < 3; i++)
            sw.V.Curve(-4, -1.3f + (i * 2), -0.4f, -0.5f + (i * 2), 2, -1.1f + (i * 2), dark, 1);
        sw.V.Curve(2.4f, -3, 4.6f, -1, 3.6f, 2.6f, dark, 1.2f);

        // Escudo.
        var sh = f.At(20, -20 - swing);
        sh.Blob(f.C(196, 74, 88), -9, -10, 0, -12, 9, -10, 9, 2, 0, 13, -9, 2);
        sh.V.Star(0, -1, 5, gold, 0);
        // Yelmo vacío, con penacho y luz dentro.
        f = f.At(-1, -49 + (MathF.Sin(f.T * 3) * 0.8f));
        f.Blob(f.C(214, 70, 92), 0, -12, 4, -20, 13, -20 + (swing * 0.5f), 21, -10 + swing, 17, -7 + swing, 9, -10);
        f.Blob(steel, -12, 2, -11, -8, 0, -14, 11, -8, 12, 2, 8, 10, 0, 11.6f, -8, 10);
        f.V.Fan(new Vector2(-1, 0), new Vector2[] { new(-11, -4), new(0, -1.6f), new(9, -4), new(8.4f, 2), new(0, 4), new(-10.4f, 2) }, f.C(48, 40, 62), f.Line, 1.1f);
        f.Glow(-5.8f, 0, 2.2f, f.C(120, 225, 255));
        f.Glow(3.8f, 0, 2.2f, f.C(120, 225, 255));
        f.V.Line(-1, -13, -1, -2.4f, gold, 2);
        for (var i = -1; i <= 1; i++)
            f.V.Line((i * 3) - 1, 6, (i * 3) - 1, 9, dark, 1.3f);
    }

    // ---------------- Desierto ----------------

    private static void Scorpion(Foe f)
    {
        var body = f.C(214, 138, 74);
        var dark = f.C(166, 96, 58);
        var sting = MathF.Sin(f.T * 4) * 2.5f;
        var step = MathF.Sin(f.T * 7);
        f.Shadow(26);
        // Cola por piezas, con aguijón.
        var pts = new Vector2[] { new(17, -13), new(26, -19), new(29, -29 + (sting * 0.3f)), new(25 + (sting * 0.5f), -39), new(16 + sting, -44) };
        for (var i = 0; i < pts.Length; i++)
            f.Ball(pts[i].X, pts[i].Y, 6.4f - (i * 0.45f), 6 - (i * 0.4f), i % 2 == 0 ? body : Vg.Lighten(body, 0.1f), 1.2f);
        f.Spike(8 + sting, -48, 14 + sting, -43, 1 + sting, -38, f.C(160, 70, 130));
        f.V.Circle(1 + sting, -36 + (MathF.Abs(sting) * 0.6f), 1.3f, f.C(170, 235, 120));
        for (var i = 0; i < 3; i++)
        {
            f.V.Curve(-4 + (i * 8), -8, -8 + (i * 8), -9, -9 + (i * 8) + (step * (i % 2 == 0 ? 1 : -1)), 0, f.Line, 3);
            f.V.Curve(-4 + (i * 8), -8, -8 + (i * 8), -9, -9 + (i * 8) + (step * (i % 2 == 0 ? 1 : -1)), -0.6f, dark, 1.6f);
        }

        f.Blob(body, -14, -6, -12, -15, 0, -19, 13, -18, 22, -12, 20, -5, 4, -3);
        for (var i = 0; i < 3; i++)
            f.V.Curve(5 + (i * 5), -17.6f + (i * 0.8f), 8 + (i * 5), -11, 5 + (i * 5), -4.6f, dark, 1.5f);
        f.Limb(-8, -8, -18, -5, -21, -12, 3.4f, dark);
        f.Limb(-6, -14, -14, -23, -22, -24, 3.4f, dark);
        foreach (var (x, y, r) in new[] { (-24f, -15f, -0.1f), (-25f, -28f, 0.1f) })
        {
            var c = f.At(x, y, rot: r + (step * 0.05f));
            c.Blob(body, 3, -5, -3, -8, -10, -6, -13, 1, -8, -2, -3, -1, 2, 1);
            c.Blob(body, 2, -1, -2, 1.4f, -6, 1.6f, -9.4f, 4, -5, 6.4f, 1, 5, 5, 1);
            c.V.Curve(-9.6f, -4, -5, -6.6f, 0, -4.6f, f.C(255, 214, 160, 200), 1.4f);
        }

        f.Ball(-8, -13, 9.4f, 8.4f, Vg.Lighten(body, 0.08f));
        f.Eyes(-12, -4.6f, -14.6f, 3.1f, f.C(180, 60, 60), brow: 0.8f);
        f.Cheeks(-15, -2, -10, 1.8f);
        f.Mouth(-8.6f, -9.6f, 2.2f);
    }

    private static void Cactus(Foe f)
    {
        var hop = Hop(f.T);
        var run = MathF.Sin(f.T * 8) * 4;
        var green = f.C(116, 194, 102);
        f.Shadow(15);
        f = f.At(0, -hop, rot: run * 0.012f);
        f.Limb(5, -12, 8, -7, 7 - run, -2.6f, 6, Vg.Darken(green, 0.12f));
        f.Limb(-5, -12, -8, -7, -7 + run, -2.6f, 6, green);
        f.Limb(9, -24, 21, -22, 19, -13 + (run * 0.4f), 6.4f, Vg.Darken(green, 0.06f));
        f.Limb(-9, -30, -21, -29, -19, -42 + (run * 0.4f), 6.4f, green);
        f.Blob(green, -11, -12, -13, -28, -11, -44, 0, -52, 11, -44, 13, -28, 11, -12, 0, -7);
        foreach (var x in new[] { -6f, 0.4f, 6.8f })
            f.V.Curve(x, -47 + MathF.Abs(x * 0.5f), x * 1.35f, -29, x, -10, f.C(82, 156, 84), 1.2f);
        foreach (var (x, y) in new[] { (-9f, -20f), (3.4f, -15f), (9f, -23f), (-3f, -44f), (9.4f, -38f), (-20f, -36f), (19f, -20f), (-4f, -12f) })
        {
            f.V.Line(x - 1.6f, y - 1.6f, x + 1.6f, y + 1.6f, f.C(248, 252, 220), 1);
            f.V.Line(x + 1.6f, y - 1.6f, x - 1.6f, y + 1.6f, f.C(248, 252, 220), 1);
        }

        f.V.Ellipse(-5.6f, -33, 2.8f, 3.8f, f.C(48, 40, 50));
        f.V.Ellipse(4, -33, 2.8f, 3.8f, f.C(48, 40, 50));
        f.V.Circle(-6.5f, -34.6f, 1, f.C(255, 255, 255));
        f.V.Circle(3.1f, -34.6f, 1, f.C(255, 255, 255));
        f.Cheeks(-9.4f, 8, -28);
        f.V.Ellipse(-0.8f, -25.4f, 2.8f, 4, f.C(110, 44, 60), f.Line, 1);
        for (var i = 0; i < 6; i++)
        {
            var a = (i * MathF.Tau / 6) + (MathF.Sin(f.T * 2) * 0.2f);
            f.V.Circle(MathF.Cos(a) * 4.4f, -54 + (MathF.Sin(a) * 3.6f), 3, f.C(250, 136, 172), f.Line, 0.7f);
        }

        f.V.Circle(0, -54, 2.6f, f.C(255, 226, 110), f.Line, 0.7f);
    }

    private static void Snake(Foe f)
    {
        var skin = f.C(222, 188, 88);
        var dark = f.C(156, 106, 62);
        var wave = MathF.Sin(f.T * 2.6f) * 2;
        f.Shadow(27, 2);
        f.Limb(20, -5, 31, -4, 34, -13 + wave, 4.4f, skin);
        foreach (var (x, y, c) in new[] { (34f, -16f, 0f), (34.4f, -19f, 0.1f), (34.6f, -21.6f, 0.2f) })
            f.V.Ellipse(x + (wave * 0.2f), y + wave, 2.8f, 2, Vg.Darken(f.C(240, 214, 150), c), f.Line, 0.9f);
        f.Blob(skin, -22, -5, -17, -11, 6, -12, 24, -11, 28, -5, 20, 0, -14, 0);
        f.Blob(skin, -14, -13, -10, -19, 6, -20, 18, -18, 21, -12, 14, -8, -8, -8);
        foreach (var (x, y) in new[] { (-13f, -5.4f), (-3f, -5.8f), (7f, -5.8f), (17f, -5.4f), (-3f, -14f), (6f, -14.4f), (14f, -13.4f) })
            f.V.Poly(new Vector2[] { new(x - 3.6f, y), new(x, y - 2.8f), new(x + 3.6f, y), new(x, y + 2.8f) }, dark);
        f.Limb(4, -17, -15, -22, -7 + wave, -37, 9, skin);
        f.V.Curve(-2, -16, -13, -22, -9.6f + wave, -36, f.C(252, 236, 180), 3);
        // Capucha de cobra y cabeza.
        f = f.At(-7 + wave, -40);
        f.Blob(skin, -4, 8, -14, 2, -14, -8, 0, -13, 13, -8, 13, 2, 4, 8);
        f.Patch(f.C(250, 232, 172), -3, 6, -10, 1, -10, -6, 0, -9, 9, -6, 9, 1, 3, 6);
        f.Blob(skin, -13, -1, -11, -10, -1, -14, 8, -10, 9, -2, 2, 4, -8, 4);
        f.V.Poly(new Vector2[] { new(-4.6f, -10.6f), new(-1, -13.4f), new(2.8f, -10.6f), new(-1, -7.6f) }, dark);
        f.Eyes(-7.4f, 3.6f, -4, 3.3f, f.C(90, 170, 80), brow: 0.8f);
        f.Cheeks(-10.4f, 6.4f, 0.4f, 1.8f);
        f.V.Curve(-7, 0.6f, -2, 3, 3, 0.6f, f.Line, 1.3f);
        f.Tooth(-5, 1.4f, 0.9f);
        f.Tooth(1, 1.4f, 0.9f);
        if (MathF.Sin(f.T * 5) > 0)
        {
            f.V.Curve(-2, 2, -4, 7, -7, 8, f.C(230, 66, 84), 1.6f);
            f.V.Line(-7, 8, -10.6f, 7, f.C(230, 66, 84), 1.2f);
            f.V.Line(-7, 8, -9.4f, 11, f.C(230, 66, 84), 1.2f);
        }
    }

    // ---------------- Montaña y nieve ----------------

    private static void Yeti(Foe f)
    {
        var b = MathF.Sin(f.T * 2.4f);
        var fur = f.C(240, 246, 255);
        var ice = f.C(172, 200, 236);
        f.Shadow(25);
        foreach (var side in new[] { -1, 1 })
        {
            f.Ball((side * 9) - 1, -3.6f, 9, 4.4f, ice, 1.3f);
            for (var i = -1; i <= 1; i++)
                f.V.Circle((side * 9) - 3 + (i * 4), -1.6f, 1.3f, f.C(110, 130, 170));
        }

        f.Tufts(0, -28, 21, 23, 0.5f, MathF.PI - 0.5f, 9, 4, fur);
        f.Tufts(0, -30, 20, 24, MathF.PI + 0.3f, MathF.Tau - 0.3f, 8, 4.4f, fur);
        f.Ball(0, -29, 22, 25, fur, 1.4f);
        foreach (var side in new[] { -1, 1 })
        {
            var a = f.At(side * 19, -36, side, 1, side * ((b * 0.1f) + 0.12f));
            a.Tufts(4, 12, 7, 13, -1.2f, 1.2f, 5, 3.6f, fur);
            a.Blob(fur, -3, -5, 5, -4, 11, 9, 11, 22, 5, 27, -1, 20, -3, 8);
            a.Ball(5.4f, 25, 5.4f, 4.4f, ice, 1.2f);
            a.V.Line(3.6f, 25, 3.6f, 29, f.Line, 1);
            a.V.Line(7, 25, 7, 29, f.Line, 1);
            // Cuernos.
            f.V.Curve(side * 11, -51, side * 21, -52, side * 20, -62, f.Line, 6);
            f.V.Curve(side * 11, -51, side * 21, -52, side * 20, -61.4f, f.C(206, 176, 140), 3.8f);
        }

        f.Patch(f.C(255, 255, 255), -11, -12, -13, -22, 0, -27, 13, -22, 11, -12, 0, -8);
        f.Blob(ice, -14, -39, -12, -48, 0, -51, 12, -48, 14, -39, 9, -31, 0, -29, -9, -31);
        f.Tufts(0, -49, 8, 4, -2.5f, -0.6f, 4, 6, fur);
        f.V.Line(-11, -47.6f, -3, -45, f.C(90, 104, 146), 3);
        f.V.Line(10, -47.6f, 2, -45, f.C(90, 104, 146), 3);
        f.Eyes(-6.4f, 4.6f, -41.4f, 3.6f, f.C(60, 120, 200));
        f.V.Ellipse(-1, -37.6f, 2.8f, 1.9f, f.C(90, 104, 146));
        f.Cheeks(-10.4f, 9, -36.4f, 2.2f);
        f.Mouth(-1, -35, 4.6f, open: true);
        f.Tooth(-3.8f, -35, 1.1f);
        f.Tooth(1.8f, -35, 1.1f);
    }

    private static void Penguin(Foe f)
    {
        var step = MathF.Sin(f.T * 5);
        var navy = f.C(74, 92, 142);
        var orange = f.C(252, 172, 66);
        f.Shadow(19);
        foreach (var side in new[] { -1, 1 })
            f.V.Fan(new Vector2(side * 7, -3), new Vector2[] { new((side * 7) - 8, -0.6f - MathF.Max(0, side * step * 2)), new((side * 7) - 4, -5), new((side * 7) + 4, -5), new((side * 7) + 5, -0.6f - MathF.Max(0, side * step * 2)), new((side * 7) + 1, -2), new((side * 7) - 3, 0.4f - MathF.Max(0, side * step * 2)) }, orange, f.Line, 1.2f);
        f = f.At(0, -2, rot: step * 0.05f);
        var wing = 0.25f + (MathF.Abs(step) * 0.3f);
        foreach (var side in new[] { -1, 1 })
        {
            var w = f.At(side * 14, -31, side, 1, -side * wing);
            w.Blob(Vg.Darken(navy, 0.08f), -2, -2, 4, -1, 7, 10, 4, 21, 0, 17, -2, 8);
        }

        f.Blob(navy, -17, -8, -18, -22, -13, -36, 0, -40, 13, -36, 18, -22, 17, -8, 0, -1);
        f.Patch(f.C(252, 253, 255), -12, -8, -13, -21, -8, -31, 0, -32, 8, -31, 13, -21, 11, -8, 0, -3);
        f.Ball(0, -43, 14, 12.6f, navy);
        f.Tufts(1, -53, 3, 2, -2.4f, -0.4f, 3, 6, navy);
        f.Patch(f.C(252, 253, 255), -1, -46, -6, -49, -11, -45, -11, -38, -2, -34, 8, -37, 9, -45, 4, -49);
        f.Eyes(-6, 4, -43, 3.3f, f.C(70, 100, 160));
        f.Cheeks(-9.6f, 7.6f, -38.4f, 2.2f);
        f.Blob(orange, -5.6f, -39.4f, -1, -41.6f, 3.6f, -39.4f, -1, -34.6f);
        f.V.Line(-4, -38.8f, 2, -38.8f, f.Line, 0.9f);
        // Bufanda al viento.
        var red = f.C(228, 82, 88);
        f.Blob(red, 8, -31, 15, -32 + step, 22, -27 + (step * 2), 21, -22 + (step * 2), 13, -26 + step);
        f.Blob(red, -14, -33, -10, -30, 0, -28.6f, 10, -30, 14, -33, 13, -27, 0, -23.6f, -13, -27);
        foreach (var x in new[] { -8f, 0f, 8f })
            f.V.Line(x, -29.4f + (MathF.Abs(x) * -0.1f), x, -24.6f - (MathF.Abs(x) * 0.16f), f.C(255, 226, 210), 1.8f);
    }

    private static void Griffin(Foe f)
    {
        var flap = MathF.Sin(f.T * 5);
        var fur = f.C(222, 168, 98);
        var white = f.C(252, 247, 238);
        var gold = f.C(250, 186, 70);
        f = f.At(0, -28 + (MathF.Sin(f.T * 2.6f) * 3));
        f.Limb(20, 1, 33, 4, 33, -9 + flap, 2.8f, fur);
        f.Tufts(33, -11 + flap, 2, 2, -2.8f, 0.4f, 4, 6, f.C(140, 90, 62));
        Wing(f.At(7, -7, 1, 1, 0.22f - (flap * 0.3f)), Vg.Darken(white, 0.16f));
        f.Limb(16, 6, 21, 11, 17, 18, 4.6f, Vg.Darken(fur, 0.18f));
        f.Limb(-3, 7, -2, 12, -5, 17, 3.2f, Vg.Darken(gold, 0.15f));
        f.Blob(fur, -10, -4, 0, -10, 14, -10, 24, -4, 24, 6, 14, 11, 0, 10, -9, 6);
        f.Limb(11, 8, 14, 14, 10, 20, 5, fur);
        f.Limb(-7, 7, -8, 13, -11, 18, 3.4f, gold);
        foreach (var i in new[] { -1, 0, 1 })
            f.V.Line(-11, 18, -14 + (i * 2.4f), 21.6f, f.Line, 1.5f);
        // Pecho y cabeza de águila.
        f.Tufts(-9, 0, 8, 9, 0.5f, 3.2f, 5, 4, white);
        f.Ball(-9, -3, 9, 11, white, 1.3f);
        f.V.Arc(-10, -1, 3, 2.4f, 0.3f, 2.8f, f.C(210, 196, 172), 1.2f);
        f.V.Arc(-6, 3, 3, 2.4f, 0.3f, 2.8f, f.C(210, 196, 172), 1.2f);
        f.Tufts(-10, -17, 9, 9, -1.6f, 0.4f, 4, 5.6f, white);
        f.Spike(-10, -24, -3, -22, -3, -33, white);
        f.Ball(-13, -16, 10.6f, 10, white);
        f.Blob(gold, -21, -20, -28, -19, -33, -12, -31, -8, -26, -11, -21, -11);
        f.V.Curve(-29, -12.6f, -25, -13.6f, -21, -13, f.Line, 1.1f);
        f.V.Circle(-25.6f, -16.4f, 0.8f, f.Line);
        f.Eye(-15.6f, -17.6f, 3.4f, f.C(240, 150, 50), brow: 1);
        f.Cheeks(-13, -13, -11, 2.2f);
        Wing(f.At(3, -7, 1, 1, -flap * 0.34f), white);
    }

    private static void Wing(Foe w, uint col)
    {
        w.V.Fan(new Vector2(7, -9), new Vector2[] { new(-6, 0), new(-3, -13), new(6, -25), new(19, -32), new(19, -26), new(24, -25), new(21, -19), new(25, -16), new(19, -12), new(20, -8), new(13, -4), new(6, 2) }, col, w.Line, 1.4f);
        w.V.Curve(0, -3, 3, -13, 13, -24, Vg.Darken(col, 0.2f), 1.4f);
        w.V.Curve(5, -2, 9, -10, 18, -18, Vg.Darken(col, 0.2f), 1.4f);
        w.V.Curve(9, -2, 13, -6, 18, -10, Vg.Darken(col, 0.2f), 1.4f);
        w.V.Curve(-3, -5, -1, -14, 7, -22, w.C(255, 255, 255, 190), 1.8f);
    }

    // ---------------- Fuego, cielo y estrellas ----------------

    private static void Salamander(Foe f)
    {
        var wig = MathF.Sin(f.T * 5) * 2;
        var body = f.C(246, 116, 66);
        var belly = f.C(255, 214, 128);
        f.Shadow(29, 3);
        f.Flame(39, -17 - wig, 13, 25, f.C(240, 80, 50, 235), f.C(255, 160, 60), f.C(255, 236, 150));
        f.Limb(16, -9, 32, -3 + wig, 38, -17 - wig, 7, body);
        foreach (var (x, k) in new[] { (-4f, 1), (15f, -1) })
            f.Limb(x, -8, x + 4, -5, x + 2 + (wig * k), -2.4f, 4.4f, Vg.Darken(body, 0.2f));
        f.Blob(body, -14, -8, -12, -17, 0, -20, 14, -18, 23, -11, 19, -5, 2, -3, -10, -3);
        f.Patch(belly, -10, -5, 0, -8, 16, -7, 12, -4, 0, -3.4f);
        for (var i = 0; i < 4; i++)
            f.Flame(-4 + (i * 6.6f), -17.4f + (i * 0.9f), 7, 10 - i, f.C(255, 150, 50), f.C(255, 200, 80), f.C(255, 240, 170), i);
        foreach (var (x, y, r) in new[] { (4f, -13f, 2.4f), (12f, -12f, 2f), (-1f, -8f, 1.5f) })
            f.V.Circle(x, y, r, f.C(255, 206, 90));
        f.Limb(-9, -7, -14, -5, -13 - wig, -2.4f, 4.6f, body);
        f.Limb(10, -7, 8, -4, 9 - wig, -2.4f, 4.6f, body);
        f = f.At(-18, -18 + (MathF.Sin(f.T * 2.4f) * 1));
        f.Blob(body, -13, 0, -11, -9, 0, -12, 10, -9, 12, 0, 7, 8, -6, 8);
        f.Patch(belly, -11, 2, 0, 3, 9, 2, 5, 7, -6, 7);
        f.Flame(1, -10, 9, 13, f.C(240, 80, 50), f.C(255, 160, 60), f.C(255, 236, 150), 5);
        f.Eyes(-6.4f, 4.6f, -3.4f, 3.8f, f.C(120, 190, 80));
        f.Cheeks(-10.4f, 8.6f, 1.4f, 2);
        f.V.Curve(-9, 2.4f, -1, 6, 7, 2.4f, f.Line, 1.4f);
        f.V.Circle(-11, -0.4f, 0.8f, f.Line);
        f.V.Circle(-9, -1.4f, 0.8f, f.Line);
        f.Tooth(-6, 3.8f, 1);
    }

    private static void Crystal(Foe f)
    {
        f = f.At(0, -33 + (MathF.Sin(f.T * 2) * 3));
        var k = 0.5f + (0.5f * MathF.Sin(f.T * 3));
        f.V.Circle(0, 0, 28, f.C(150, 215, 255, (int)(24 + (k * 16))));
        Orbit(f, back: true);
        f.V.Fan(new Vector2(0, -1), new Vector2[] { new(0, -27), new(15, -11), new(12, 13), new(0, 25), new(-12, 13), new(-15, -11) }, f.C(98, 176, 234), f.Line, 1.6f);
        f.V.Tri(0, -26, -14, -11, -3, -8, f.C(226, 248, 255));
        f.V.Tri(0, -26, 14, -11, -3, -8, f.C(166, 224, 250));
        f.V.Poly(new Vector2[] { new(-14, -11), new(-3, -8), new(-3, 12), new(-11.4f, 12.6f) }, f.C(158, 218, 250));
        f.V.Poly(new Vector2[] { new(-3, -8), new(14, -11), new(11.4f, 12.6f), new(-3, 12) }, f.C(120, 196, 242));
        f.V.Tri(-11.4f, 12.6f, -3, 12, 0, 24, f.C(110, 184, 238));
        f.V.Tri(-3, 12, 11.4f, 12.6f, 0, 24, f.C(80, 148, 214));
        f.V.Line(-11, -11, -2, -23, f.C(255, 255, 255, 230), 1.8f);
        // Cristalitos en los hombros.
        f.V.Poly(new Vector2[] { new(-13, 6), new(-20, -6), new(-15, -5), new(-10.6f, 2) }, f.C(196, 160, 250), f.Line, 1.1f);
        f.V.Poly(new Vector2[] { new(12, 8), new(20, -5), new(15, -5), new(10, 3) }, f.C(174, 136, 240), f.Line, 1.1f);
        f.Eyes(-7, 4.6f, 0.4f, 3.9f, f.C(110, 90, 220), brow: 0.5f);
        f.Cheeks(-10, 8.4f, 5.6f, 2);
        f.Mouth(-1.4f, 5.4f, 2.4f);
        f.V.Star(8, -14, 2 + (2.6f * k), f.C(255, 255, 255, 230), f.T * 0.5f);
        Orbit(f, back: false);
    }

    private static void Orbit(Foe f, bool back)
    {
        for (var i = 0; i < 3; i++)
        {
            var a = (f.T * 1.2f) + (i * MathF.Tau / 3);
            if (MathF.Sin(a) < 0 != back)
                continue;
            var x = MathF.Cos(a) * 26;
            var y = 11 + (MathF.Sin(a) * 7);
            var s = 1 + (MathF.Sin(a) * 0.2f);
            f.V.Poly(new Vector2[] { new(x, y - (8 * s)), new(x + (4.4f * s), y), new(x, y + (8 * s)), new(x - (4.4f * s), y) }, f.C(178, 140, 244), f.Line, 1.1f);
            f.V.Tri(x, y - (7 * s), x - (3.6f * s), y, x, y, f.C(230, 210, 255));
        }
    }

    private static void Drake(Foe f)
    {
        var flap = MathF.Sin(f.T * 5);
        var body = f.C(132, 108, 222);
        var belly = f.C(250, 226, 168);
        var skin = f.C(190, 160, 246);
        f = f.At(0, -33 + (MathF.Sin(f.T * 2.5f) * 3.5f));
        f.Limb(9, 7, 24, 16, 31, 3 + flap, 5.4f, body);
        f.Spike(28, 2 + flap, 35, 3 + flap, 33, -9 + flap, belly);
        foreach (var (x, rot, c) in new[] { (7f, 0.35f, 0.18f), (3f, 0f, 0f) })
        {
            var w = f.At(x, -4, 1, 1, rot - (flap * 0.32f));
            w.V.Fan(new Vector2(8, -10), new Vector2[] { new(-3, 0), new(0, -14), new(8, -29), new(16, -20), new(26, -22), new(23, -12), new(29, -6), new(20, -4), new(16, 3), new(9, -2) }, Vg.Darken(skin, c), f.Line, 1.4f);
            w.V.Line(0, -3, 8, -28, Vg.Darken(body, c), 2.6f);
            w.V.Line(2, -5, 24, -20, Vg.Darken(body, c), 1.8f);
            w.V.Line(3, -3, 26, -6.6f, Vg.Darken(body, c), 1.8f);
        }

        f.Limb(6, 10, 9, 15, 6, 17, 5, Vg.Darken(body, 0.15f));
        f.Blob(body, -10, 2, -8, -10, 2, -12, 12, -5, 13, 7, 5, 14, -5, 13);
        f.Patch(belly, -9, 3, -5, -6, 2, -4, 3, 5, 0, 12, -6, 11);
        foreach (var y in new[] { -1f, 3f, 7f })
            f.V.Curve(-7.6f, y, -3, y + 2, 2, y, f.C(216, 178, 118), 1.1f);
        f.Limb(-3, 11, -4, 16, -7, 17, 5, body);
        f.Limb(-6, 0, -12, 2, -14, 0 + (flap * 0.6f), 3.4f, body);
        f = f.At(-10, -17 + (flap * 0.4f));
        f.Spike(-1, -9, 6, -7, 9, -20, belly);
        f.Spike(-8, -8, -3, -10, -4, -20, belly);
        f.Spike(8, -4, 9, 3, 18, -4, skin);
        f.Ball(0, 0, 12, 11, body);
        f.Blob(Vg.Lighten(body, 0.12f), -7, -1, -15, 0, -17, 5, -12, 9, -4, 9, -1, 4);
        f.V.Circle(-14.6f, 2.4f, 0.9f, f.Line);
        f.V.Circle(-11.6f, 1.8f, 0.9f, f.Line);
        f.V.Curve(-15.6f, 6.6f, -9, 8, -3, 5, f.Line, 1.3f);
        f.Tooth(-10, 7, 1.1f);
        f.Eye(-4.6f, -2.6f, 4, f.C(250, 190, 70), brow: 0.6f);
        f.Cheeks(3, 3, 3.6f, 2.4f);
        // Humillo de la nariz.
        for (var i = 0; i < 2; i++)
        {
            var k = ((f.T * 0.5f) + (i * 0.5f)) % 1;
            f.V.Circle(-16 - (k * 5), 1 - (k * 13), 1.4f + (k * 2), f.C(235, 230, 245, (int)(130 * (1 - k))));
        }
    }

    private static void Bomb(Foe f)
    {
        f = f.At(0, -29 + (MathF.Sin(f.T * 3) * 3.5f));
        var swell = 1 + (MathF.Sin(f.T * 6) * 0.03f);
        var red = f.C(232, 92, 58);
        f.V.Circle(0, -2, 28, f.C(255, 170, 70, 36));
        foreach (var (x, y, w, h, s) in new[] { (-14f, -7f, 13f, 19f, 1f), (14f, -7f, 13f, 19f, 2f), (-6f, -11f, 15f, 26f, 3f), (7f, -11f, 15f, 24f, 4f) })
            f.Flame(x, y, w, h, f.C(244, 104, 44), f.C(255, 174, 60), f.C(255, 236, 140), s);
        foreach (var side in new[] { -1, 1 })
        {
            f.Ball(side * 21, 7 + (MathF.Sin((f.T * 4) + side) * 2), 5.6f, 5, red, 1.2f);
            f.Flame(side * 22, 4 + (MathF.Sin((f.T * 4) + side) * 2), 6, 8, f.C(255, 150, 50), f.C(255, 205, 90), f.C(255, 240, 170), side);
        }

        f = f.At(0, 0, swell, swell);
        f.Ball(0, 0, 18.6f, 17.8f, red, 1.5f);
        f.Patch(f.C(250, 146, 70), -13, 5, -8, -1, 0, 1, 8, -1, 13, 5, 7, 14, -7, 14);
        foreach (var (x0, y0, x1, y1, x2, y2) in new[] { (12f, -11f, 9f, -7f, 13f, -4f), (-15f, 7f, -12f, 10f, -13f, 13f) })
        {
            f.V.Line(x0, y0, x1, y1, f.C(255, 220, 110), 1.6f);
            f.V.Line(x1, y1, x2, y2, f.C(255, 220, 110), 1.6f);
        }

        f.Eyes(-7.4f, 5.6f, -4, 4.4f, f.C(250, 190, 50), brow: 1);
        f.V.Fan(new Vector2(-1, 7), new Vector2[] { new(-11, 3), new(-5, 5), new(-1, 4.4f), new(3, 5), new(9, 3), new(6, 10), new(-1, 12.4f), new(-8, 10) }, f.C(108, 34, 40), f.Line, 1.2f);
        f.V.Ellipse(-1, 10, 4.4f, 1.9f, f.C(255, 200, 90));
        f.Tooth(-7, 4.4f, 1.5f);
        f.Tooth(5, 4.4f, 1.5f);
        f.Sparks(0, -8, 38, 26, 5, f.C(255, 220, 120), 1.5f);
    }

    private static void FallenStar(Foe f)
    {
        f = f.At(0, -31 - Hop(f.T), rot: MathF.Sin(f.T * 2) * 0.1f);
        f.V.Circle(0, 0, 30, f.C(255, 235, 140, 30));
        f.V.Circle(0, 0, 24, f.C(255, 235, 140, 42));
        // Estela de cometa.
        foreach (var (i, col) in new[] { (0, f.C(150, 190, 255, 150)), (1, f.C(255, 180, 220, 150)), (2, f.C(255, 236, 160, 170)) })
            f.V.Curve(6, -4 + (i * 6), 20, -8 + (i * 5) + (MathF.Sin((f.T * 4) + i) * 2), 32, -14 + (i * 7), col, 4 - (i * 0.6f));
        Span<float> xy = stackalloc float[20];
        for (var i = 0; i < 10; i++)
        {
            var a = (i * MathF.PI / 5) - (MathF.PI / 2);
            var r = i % 2 == 0 ? 24f : 14.4f;
            xy[i * 2] = MathF.Cos(a) * r;
            xy[(i * 2) + 1] = MathF.Sin(a) * r;
        }

        f.Blob(f.C(255, 216, 88), xy);
        f.V.Curve(-6, -10, -3, -16, -0.6f, -20, f.C(255, 252, 220, 230), 2.4f);
        f.V.Circle(-9.6f, -6, 1.5f, f.C(255, 252, 220, 230));
        f.Eyes(-6, 4.6f, -1.4f, 4, f.C(120, 90, 200));
        f.Cheeks(-11, 9.6f, 4);
        f.Mouth(-1, 3.4f, 2.8f, open: true);
        for (var i = 0; i < 4; i++)
        {
            var k = ((f.T * 0.6f) + (i * 0.25f)) % 1f;
            f.V.Star(-22 + (i * 15), 6 + (k * 16), 3.4f * MathF.Sin(k * MathF.PI), f.C(255, 246, 190), f.T + i);
        }
    }
}
