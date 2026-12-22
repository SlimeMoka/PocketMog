using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static PocketMog.UI.GardenPainter;

namespace PocketMog.UI;

/// <summary>Los objetos y escenarios de los minijuegos: vasos, cartas, bombas, nubes, madrigueras, la pista de tenis y el rincón del ahorcado.</summary>
internal static class GameProps
{
    // ---------------- Minijuegos de uno ----------------

    /// <summary>Vaso del trile, boca abajo: base en (0, 0), 44 de ancho y 40 de alto.</summary>
    public static void Cup(Vg v, bool hover, float t)
    {
        var col = hover ? Vg.Col(244, 122, 112) : Vg.Col(216, 86, 86);
        var line = Ink(col);
        v.Ellipse(0, 1, 25, 4, Vg.Col(40, 20, 30, 70));
        v.Fan(new Vector2(0, -20), new Vector2[] { new(-22, 0), new(-19, -22), new(-15, -39), new(-9, -42), new(9, -42), new(15, -39), new(19, -22), new(22, 0), new(12, 2.6f), new(-12, 2.6f) }, col, line, 2);
        v.Fan(new Vector2(14, -20), new Vector2[] { new(9, -41), new(14.2f, -38.6f), new(18, -22), new(21, -0.6f), new(12, 1.6f), new(11.6f, -20) }, Vg.Darken(col, 0.16f));

        // Banda dorada, estrella y brillo.
        v.Fan(new Vector2(0, -7), new Vector2[] { new(-21.4f, -5), new(-20.5f, -11), new(-10, -9), new(10, -9), new(20.5f, -11), new(21.4f, -5), new(10, -2.8f), new(-10, -2.8f) }, Craft.Gold, line, 1.2f);
        for (var i = -2; i <= 2; i++)
            v.Circle(i * 7.6f, -6.2f + (MathF.Abs(i) * -0.8f), 1.3f, Vg.Col(255, 246, 214));
        FatStar(v, 0, -24, 6.4f, Vg.Lighten(Craft.Gold, 0.2f));
        v.Ellipse(0, -41.4f, 9.6f, 2.4f, Vg.Lighten(col, 0.24f), line, 1.2f);
        v.Curve(-13, -36, -16.4f, -26, -18, -14, Vg.Col(255, 255, 255, 150), 2.4f);
        if (hover)
            v.Star(14, -36, 4 * Twinkle(t, 0), Vg.Col(255, 255, 230, 230), 0.2f);
    }

    /// <summary>Bomba redonda con mecha encendida, de radio 11.</summary>
    public static void Bomb(Vg v, float t, bool grumpy = false)
    {
        var iron = Vg.Col(82, 78, 104);
        var line = Vg.Col(38, 32, 48);
        v.Circle(0, 0, 11, Vg.Darken(iron, 0.2f), line, 1.6f);
        v.Circle(-0.8f, -0.9f, 9, iron);
        v.At(new Vector2(4.6f, -9.4f), 0.45f).Rect(-3.6f, -3, 3.6f, 2, Vg.Lighten(iron, 0.24f), line, 1.2f);
        v.Curve(5.6f, -12, 7, -17, 11, -16, line, 3);
        v.Curve(5.6f, -12, 7, -17, 11, -16, Vg.Col(226, 200, 150), 1.6f);
        v.Circle(11.6f, -16.4f, 4 + MathF.Sin(t * 20), Vg.Col(255, 170, 70, 120));
        v.Star(11.6f, -16.4f, 4 + MathF.Sin(t * 20), Vg.Col(255, 222, 110), t * 5);
        v.Circle(11.6f, -16.4f, 1.4f, Vg.Col(255, 255, 240));
        v.Ellipse(-4.4f, -5.2f, 2.8f, 2, Vg.Col(255, 255, 255, 170));

        // Calavera de moogle, para que se vea que no hay que tocarla.
        if (grumpy)
        {
            foreach (var s in new[] { -1, 1 })
            {
                v.Circle(s * 4, -0.6f, 2.5f, Vg.Col(255, 244, 220));
                v.Circle(s * 3.6f, -0.2f, 1.2f, Vg.Col(214, 50, 50));
                v.Line(s * 6.8f, -5, s * 1.8f, -2.8f, line, 1.7f);
            }

            v.Curve(-3.4f, 5.6f, 0, 3, 3.4f, 5.6f, Vg.Col(255, 244, 220), 1.6f);
            return;
        }

        var bone = Vg.Col(248, 240, 224);
        v.Circle(0, 0.8f, 4.6f, bone);
        v.Rect(-2.6f, 3, 2.6f, 6.6f, bone);
        v.Circle(-1.8f, 0.8f, 1.3f, line);
        v.Circle(1.8f, 0.8f, 1.3f, line);
        v.Line(0, 4.6f, 0, 6.6f, line, 0.8f);
    }

    /// <summary>Resplandor de la nuez dorada mientras cae.</summary>
    public static void GoldGlow(Vg v, float t)
    {
        v.Circle(0, 0, 17, Vg.Col(255, 226, 110, 40));
        for (var i = 0; i < 6; i++)
        {
            var (s, k) = MathF.SinCos((t * 0.8f) + (i * MathF.Tau / 6));
            v.Tri(-s * 3, k * 3, s * 3, -k * 3, k * 19, s * 19, Vg.Col(255, 236, 150, 70));
        }
    }

    /// <summary>Destellos por delante de la nuez dorada.</summary>
    public static void GoldSparks(Vg v, float t)
    {
        for (var i = 0; i < 3; i++)
        {
            var a = 0.4f + (i * 2.2f);
            v.Star(MathF.Cos(a) * 11, MathF.Sin(a) * 11, 5 * Twinkle(t * 1.6f, i * 2.1f), Vg.Col(255, 250, 200), i);
        }
    }

    // ---------------- Tenis ----------------

    /// <summary>Pelota de tenis de radio 6, girando.</summary>
    public static void TennisBall(Vg v, float turn)
    {
        var col = Vg.Col(222, 240, 84);
        v.Circle(0, 0, 6, Vg.Darken(col, 0.16f), Ink(col), 1.1f);
        v.Circle(-0.5f, -0.6f, 4.9f, col);
        var e = v.At(Vector2.Zero, turn);
        e.Curve(-5, -2.8f, 0, 1.4f, 5, -2.8f, Vg.Col(255, 255, 246), 1.3f);
        e.Curve(-4, 4, 0, 1.8f, 4, 4, Vg.Col(255, 255, 246), 1.1f);
        v.Ellipse(-2, -3, 1.5f, 1, Vg.Col(255, 255, 255, 190));
    }

    // ---------------- Ahorcado ----------------

    /// <summary>El muñeco de trapo que se va cosiendo con cada fallo (7 en total) y el poste de madera donde cuelga.</summary>
    public static void Doll(Vg v, int mistakes, float t)
    {
        var wood = Vg.Col(196, 140, 94);
        v.Ellipse(0, 152, 52, 4, Vg.Col(120, 90, 60, 60));
        Craft.Wood(v, -5, 0, 5, 150, wood, 1.4f, true);
        v.Line(3, 26, 27, 4, Craft.L, 7);
        v.Line(3, 26, 27, 4, Vg.Darken(wood, 0.08f), 4.4f);
        Craft.Wood(v, -12, -5, 92, 5, Vg.Lighten(wood, 0.08f));
        Craft.Wood(v, -44, 144, 44, 153, Vg.Darken(wood, 0.06f));
        foreach (var x in new[] { -1f, 1f })
            v.Circle(x * 2, 0, 1.2f, Vg.Col(110, 76, 60));
        Craft.Knob(v, 92, 0, 3.6f);
        if (mistakes < 1)
            return;

        // Todo lo que cuelga se balancea a la vez.
        var e = v.At(new Vector2(80, 4), MathF.Sin(t * 1.3f) * 0.05f);
        var rope = Vg.Col(222, 184, 132);
        e.Line(0, 0, 0, 22, Craft.L, 3.4f);
        e.Line(0, 0, 0, 22, rope, 1.9f);
        for (var i = 0; i < 4; i++)
            e.Line(-0.9f, 4 + (i * 5), 0.9f, 2.6f + (i * 5), Vg.Darken(rope, 0.3f), 0.9f);
        e.Circle(0, 1, 3.4f, rope, Craft.L, 1.2f);
        var cloth = Vg.Col(255, 246, 230);
        var line = Vg.Col(112, 80, 70);
        var purple = Vg.Col(178, 132, 214);

        if (mistakes >= 5)
            Wing(e, -1, purple, line);
        if (mistakes >= 6)
            Wing(e, 1, purple, line);
        if (mistakes >= 7)
        {
            foreach (var s in new[] { -1, 1 })
            {
                e.Ellipse(s * 8, 91, 7, 5.4f, cloth, line, 1.5f);
                e.Line(s * 6, 93, s * 6, 95.4f, line, 1);
                e.Line(s * 10, 93, s * 10, 95.4f, line, 1);
            }
        }

        if (mistakes >= 4)
        {
            e.Ellipse(0, 71, 15.6f, 19, Vg.Darken(cloth, 0.1f), line, 1.7f);
            e.Ellipse(-1, 70, 13.4f, 16.6f, cloth);
            e.Line(0, 58, 0, 86, Vg.Col(206, 150, 130), 1);
            for (var i = 0; i < 6; i++)
                e.Line(-2, 60 + (i * 5), 2, 60 + (i * 5), Vg.Col(206, 150, 130), 1);
            Craft.Round(e, 4, 70, 12, 78, 1, Vg.Col(246, 176, 186), Vg.Col(180, 100, 116), 1);
        }

        if (mistakes >= 3)
        {
            e.Curve(5, 22, 7, 14, 14, 9, line, 1.7f);
            MogPainter.DrawPom(e, PocketMog.Pet.PomShape.Round, Vg.Col(232, 78, 88), new Vector2(15, 6), 6, line, t);
        }

        if (mistakes >= 2)
        {
            foreach (var s in new[] { -1, 1 })
                e.Tri(s * 15, 30, s * 6, 24, s * 14, 18, cloth, line, 1.5f);
            e.Ellipse(0, 37, 18, 15.6f, Vg.Darken(cloth, 0.1f), line, 1.7f);
            e.Ellipse(-1, 36, 15.6f, 13.2f, cloth);

            // Ojos de botón; con el muñeco completo, cosidos en cruz.
            foreach (var s in new[] { -1, 1 })
            {
                if (mistakes >= 7)
                {
                    e.Line((s * 7) - 2.6f, 33, (s * 7) + 2.6f, 38, line, 1.7f);
                    e.Line((s * 7) + 2.6f, 33, (s * 7) - 2.6f, 38, line, 1.7f);
                }
                else
                {
                    e.Circle(s * 7, 35.6f, 3, Vg.Col(96, 72, 84), line, 1);
                    e.Circle((s * 7) - 0.9f, 35, 0.7f, Vg.Col(240, 230, 220));
                    e.Circle((s * 7) + 0.9f, 36.2f, 0.7f, Vg.Col(240, 230, 220));
                }
            }

            ScenePainter.Orb(e, 0, 40, 3.2f, 2.8f, Vg.Col(240, 116, 128), 1);
            e.Curve(-4, 46, 0, mistakes >= 7 ? 43.6f : 48.6f, 4, 46, line, 1.4f);
            e.Ellipse(-11.6f, 41, 2.8f, 1.8f, Vg.Col(248, 176, 176, 190));
            e.Ellipse(11.6f, 41, 2.8f, 1.8f, Vg.Col(248, 176, 176, 190));
        }
    }

    private static void Wing(Vg v, int s, uint col, uint line)
    {
        v.Fan(new Vector2(s * 20, 62), new Vector2[] { new(s * 11, 58), new(s * 24, 47), new(s * 34, 46), new(s * 31, 55), new(s * 34, 61), new(s * 27, 64), new(s * 27, 71), new(s * 12, 68) }, col, line, 1.5f);
        v.Curve(s * 13, 60, s * 22, 53, s * 30, 49, Vg.Darken(col, 0.3f), 1.1f);
        v.Curve(s * 13, 62, s * 22, 60, s * 29, 60, Vg.Darken(col, 0.3f), 1.1f);
    }

    private static uint Ink(uint col) => ScenePainter.Ink(col);
}
