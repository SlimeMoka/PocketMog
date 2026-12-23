using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Herramientas de mano, sus iconos y los brazos anchos de los aperos.</summary>
public static partial class RanchPainter
{
    /// <summary>La herramienta en la mano: el origen es por donde se agarra y apunta a la derecha.</summary>
    public static void Tool(Vg v, FarmTool tool, string seed, bool working, float t)
    {
        var steel = Vg.Col(196, 204, 222);
        switch (tool)
        {
            case FarmTool.Plow:
                v.Line(-6, 16, 9, -26, L, 5.4f);
                v.Line(-6, 16, 9, -26, Vg.Col(190, 134, 88), 3.2f);
                v.Poly(new Vector2[] { new(6, -29), new(12, -27), new(26, -17), new(22, -13), new(8, -22) }, steel, L, 1.6f);
                v.Line(11, -25, 22, -17, Craft.White, 1.4f);
                break;
            case FarmTool.Sow:
                FeedSack(v.At(new Vector2(6, 4), 0.1f, 0.62f), t);
                if (working)
                {
                    for (var i = 0; i < 6; i++)
                    {
                        var k = ((t * 2.4f) + (i / 6f)) % 1;
                        v.Circle(12 + (k * 20), -4 - (MathF.Sin(k * MathF.PI) * 10) + (k * k * 26), 1.7f, Vg.Col(240, 206, 120), L, 0.7f);
                    }
                }

                break;
            case FarmTool.Water:
            {
                var can = Vg.Col(98, 176, 214);
                var c = v.At(new Vector2(10, 6), working ? 0.4f : 0);
                c.Arc(-8, -5, 9, 10, 1.7f, 4.6f, L, 4.6f);
                c.Arc(-8, -5, 9, 10, 1.7f, 4.6f, Vg.Darken(can, 0.16f), 2.4f);
                c.Line(9, 2, 23, -9, L, 6);
                c.Line(9, 2, 23, -9, can, 3.6f);
                c.At(new Vector2(24, -10), -0.7f).Ellipse(0, 0, 3, 6, Vg.Lighten(can, 0.2f), L, 1.4f);
                Round(c, -10, -12, 11, 9, 3, can, L, 1.7f);
                c.Line(-6, -8, -6, 5, Vg.Col(255, 255, 255, 170), 2);
                if (working)
                {
                    for (var i = 0; i < 7; i++)
                    {
                        var k = ((t * 2.2f) + (i / 7f)) % 1;
                        v.Circle(33 + (k * 9) + (i % 3 * 3), 6 + (k * k * 28), 1.9f, Vg.Col(140, 212, 252, 235));
                    }
                }

                break;
            }

            case FarmTool.Harvest:
                v.Line(-2, 9, 3, -9, L, 6);
                v.Line(-2, 9, 3, -9, Vg.Col(190, 134, 88), 3.8f);
                v.Fan(new Vector2(16, -24), new Vector2[] { new(1, -10), new(5, -24), new(16, -33), new(30, -30), new(18, -27), new(11, -20), new(7, -9) }, steel, L, 1.6f);
                v.Curve(5, -17, 10, -28, 22, -31, Craft.White, 1.3f);
                break;
        }
    }

    /// <summary>Icono de una faena, centrado y de unos 40 de ancho.</summary>
    public static void ToolIcon(Vg v, FarmTool tool, string seed, float t)
    {
        switch (tool)
        {
            case FarmTool.Plow:
                Round(v, -18, 9, 18, 16, 2.4f, Vg.Col(140, 96, 70), L, 1.4f);
                Tool(v.At(new Vector2(-6, 2), 0.1f, 0.9f), tool, seed, false, t);
                break;
            case FarmTool.Sow:
                FeedSack(v.At(new Vector2(-4, 0), 0, 0.86f), t);
                CropIcon(v.At(new Vector2(11, 8), 0, 0.5f), seed, t);
                break;
            case FarmTool.Water:
                Tool(v.At(new Vector2(-15, -3), 0, 1.05f), tool, seed, false, t);
                foreach (var (x, y) in new[] { (12f, 6f), (17f, 12f), (10f, 15f) })
                    v.Circle(x, y, 2.6f, Vg.Col(140, 212, 252), L, 1);
                break;
            default:
                CropIcon(v.At(new Vector2(-6, 2), -0.1f, 0.72f), "wheat", t);
                Tool(v.At(new Vector2(4, 12), 0, 0.8f), FarmTool.Harvest, seed, false, t);
                break;
        }
    }

    /// <summary>Otro cuerpo del apero sobre el surco de al lado, unido por un brazo que mide <paramref name="link"/> hacia el del medio.</summary>
    public static void Arm(Vg v, TractorLook k, FarmTool tool, float roll, float t, bool moving, float link)
    {
        var p = PaintOf(k.Skin, k.Body);
        v.Line(-2, -17, -2, link - 17, L, 6);
        v.Line(-2, -17, -2, link - 17, Vg.Col(150, 146, 164), 3.4f);
        if (tool is FarmTool.Plow or FarmTool.Sow)
        {
            // El mismo apero, sin la barra de enganche.
            Implement(v, k, p, tool, roll, t, moving, 0, null);
            return;
        }

        v.Ellipse(-2, 1, 16, 3, Vg.Col(30, 24, 40, 60));
        if (tool == FarmTool.Water)
        {
            Round(v, -12, -21, 8, -13, 2.4f, Vg.Col(186, 192, 210), L, 1.5f);
            if (moving)
            {
                for (var i = 0; i < 12; i++)
                {
                    var u = ((t * 1.9f) + (i / 12f)) % 1;
                    v.Circle(-2 + (((i % 6) - 2.5f) * 7 * (0.4f + u)), -13 - (MathF.Sin(u * 3) * 7) + (u * u * 14), 1.9f, Vg.Col(130, 206, 250, 230));
                }
            }

            return;
        }

        // Molinete que siega y echa la cosecha al remolque.
        var w = v.At(new Vector2(-2, -13), roll * 2);
        for (var i = 0; i < 6; i++)
        {
            var a = w.At(Vector2.Zero, i * MathF.Tau / 6);
            a.Line(0, 0, 0, -13, L, 3);
            a.Rect(-4, -15, 4, -11, p.Main, L, 1.2f);
        }

        v.Circle(-2, -13, 4, p.Hub, L, 1.4f);
    }
}
