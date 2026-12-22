using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Iconos de lo que se gana y se gasta: la nuez de oro, el sello kupo y la Poción de fantasía.</summary>
public static partial class ItemPainter
{
    /// <summary>
    /// La nuez del dinero: una nuez kupo de oro con su cascabillo labrado, distinta de la nuez de comer (marrón).
    /// Se dibuja en un cuadro de unas 30 unidades centrado en el origen.
    /// </summary>
    public static void GoldNut(Vg v, float time)
    {
        var line = Vg.Col(122, 74, 24);
        var gold = Vg.Col(250, 200, 70);
        MogPainter.Solid(v, new Vector2(0, 2), new Vector2[] { new(-10.6f, -5), new(0, -6.4f), new(10.6f, -5), new(11, 2), new(8, 9.4f), new(3, 13), new(0, 14.8f), new(-3, 13), new(-8, 9.4f), new(-11, 2) }, gold, Vg.Col(226, 156, 40), line, 1.6f, 0.86f, -1, -1);
        v.Curve(-6.6f, 0, -7, 5, -3.4f, 9.6f, Vg.Col(255, 246, 190), 2.4f);
        v.Curve(3.6f, 11, 8, 7.4f, 8.6f, 2, Vg.Col(255, 222, 120), 1.2f);

        // Cascabillo con escamas.
        MogPainter.Solid(v, new Vector2(0, -7), new Vector2[] { new(-12.4f, -4.4f), new(-10.6f, -9), new(-5, -12), new(0, -12.8f), new(5, -12), new(10.6f, -9), new(12.4f, -4.4f), new(6, -3), new(0, -2.4f), new(-6, -3) }, Vg.Col(222, 146, 44), Vg.Col(182, 106, 32), line, 1.6f, 0.9f, -0.6f, -0.8f);
        for (var row = 0; row < 2; row++)
        {
            for (var i = -2; i <= 2; i++)
            {
                var x = (i * 4.2f) + (row * 2.1f);
                if (MathF.Abs(x) < 9.6f - (row * 2))
                    v.Arc(x, -6.6f - (row * 3), 2.1f, 2, 0.2f, MathF.PI - 0.2f, Vg.Col(255, 206, 110), 1);
            }
        }

        v.Curve(0, -12.4f, 0.4f, -14.6f, 2.6f, -16, line, 3.2f);
        v.Curve(0, -12.4f, 0.4f, -14.6f, 2.4f, -15.8f, Vg.Col(206, 130, 46), 1.6f);
        var glint = 0.5f + (0.5f * MathF.Sin(time * 2.2f));
        v.Star(8, -10, 2.5f + (1.5f * glint), Vg.Col(255, 255, 230, (int)(140 + (115 * glint))), time * 0.8f);
    }

    /// <summary>El sello kupo: un sello de lacre rosa con la carita de un moogle. Cuadro de unas 30 unidades.</summary>
    public static void KupoStamp(Vg v, float time)
    {
        var line = Vg.Col(126, 42, 78);
        var wax = Vg.Col(246, 134, 170);
        Span<Vector2> edge = stackalloc Vector2[28];
        for (var i = 0; i < edge.Length; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / edge.Length);
            var r = 13.4f + (MathF.Sin((i * MathF.Tau / 7) + 0.6f) * 1.3f);
            edge[i] = new Vector2(cos * r, sin * r);
        }

        v.Fan(Vector2.Zero, edge, wax, line, 1.7f);
        v.Arc(0, 0, 12.2f, 12.2f, 3.5f, 5, Vg.Col(255, 214, 228), 1.6f);
        v.Circle(0, 0, 9.8f, Vg.Col(226, 98, 142), line, 1);
        v.Arc(0, 0, 9, 9, 0.4f, 2.4f, Vg.Col(255, 170, 198), 1);

        // Carita en relieve: orejas, pompón, ojos cerrados y nariz.
        var pale = Vg.Col(255, 226, 236);
        foreach (var s in new[] { -1, 1 })
            v.Tri(s * 5.4f, -1.6f, s * 1.6f, -3.6f, s * 5, -6.6f, pale, line, 0.8f);
        v.Curve(0, -3, 0.2f, -5, 0.6f, -6, line, 1.1f);
        v.Ellipse(0, 1.8f, 6.2f, 5, pale, line, 0.9f);
        v.Circle(0.8f, -7, 2.2f, Vg.Col(255, 92, 112), line, 0.9f);
        v.Circle(0.2f, -7.6f, 0.7f, Vg.Col(255, 210, 216));
        v.Arc(-2.8f, 1.4f, 1.2f, 1.1f, MathF.PI + 0.3f, MathF.Tau - 0.3f, line, 0.9f);
        v.Arc(2.8f, 1.4f, 1.2f, 1.1f, MathF.PI + 0.3f, MathF.Tau - 0.3f, line, 0.9f);
        v.Ellipse(0, 2.8f, 1.2f, 0.9f, Vg.Col(255, 92, 112));
        v.Arc(0, 3.8f, 1.2f, 0.9f, 0.3f, MathF.PI - 0.3f, line, 0.7f);
        var glint = MathF.Max(0, MathF.Sin(time * 1.6f));
        v.Star(-8.6f, -8.6f, 2.8f * glint, Vg.Col(255, 250, 252, (int)(230 * glint)), time);
    }

    /// <summary>Poción de fantasía: frasco facetado con remolinos lilas y rosas que cambian de color, lazo y corcho dorado. Cuadro de unas 34 unidades.</summary>
    public static void Fantasia(Vg v, float time)
    {
        var line = MogPainter.Line;
        var glass = Vg.Col(238, 226, 255);
        v.Circle(0, 3, 16, Vg.Hsv(0.8f + (MathF.Sin(time * 0.7f) * 0.06f), 0.4f, 1, 40));
        var body = new Vector2[] { new(-3.8f, -7), new(3.8f, -7), new(10, -1), new(12.4f, 5), new(10, 11.4f), new(5, 14.8f), new(-5, 14.8f), new(-10, 11.4f), new(-12.4f, 5), new(-10, -1) };
        v.Fan(new Vector2(0, 5), body, glass, line, 1.7f);

        // Líquido: tres capas que se mueven y cambian de tono.
        Span<Vector2> juice = stackalloc Vector2[8] { new(-10.4f, 2.4f), new(10.4f, 2.4f), new(11, 5.2f), new(8.8f, 10.6f), new(4.4f, 13.4f), new(-4.4f, 13.4f), new(-8.8f, 10.6f), new(-11, 5.2f) };
        juice[0].Y += MathF.Sin(time * 2) * 0.9f;
        juice[1].Y -= MathF.Sin(time * 2) * 0.9f;
        v.Fan(new Vector2(0, 7), juice, Vg.Hsv(0.76f + (MathF.Sin(time * 0.8f) * 0.05f), 0.58f, 0.96f));
        for (var i = 0; i < 3; i++)
        {
            var a = (time * (0.8f + (i * 0.2f))) + (i * 2.1f);
            var c = new Vector2(MathF.Cos(a) * 4, 8 + (MathF.Sin(a) * 2));
            v.Arc(c.X, c.Y, 4 - i, 2.6f - (i * 0.5f), a, a + 4, Vg.Hsv(0.86f + (i * 0.05f), 0.36f, 1, 220), 1.4f);
        }

        for (var i = 0; i < 4; i++)
        {
            var up = ((time * 0.5f) + (i * 0.25f)) % 1;
            v.Circle(-6 + (i * 4), 12 - (up * 9), 0.9f, Vg.Col(255, 240, 255, (int)(230 * (1 - up))));
        }

        // Facetas y brillo del cristal.
        v.Line(-10, -0.6f, -5, 3, Vg.Col(255, 255, 255, 130), 0.9f);
        v.Line(10, -0.6f, 5, 3, Vg.Col(255, 255, 255, 130), 0.9f);
        v.Line(-5, 3, 5, 3, Vg.Col(255, 255, 255, 110), 0.9f);
        v.Curve(-9.6f, 8.4f, -11, 4.6f, -8.4f, 0.4f, Vg.Col(255, 255, 255, 235), 1.8f);
        v.Circle(-7.4f, 10.6f, 0.9f, Vg.Col(255, 255, 255, 235));

        // Cuello, lazo y tapón.
        v.Rect(-3.4f, -12, 3.4f, -6.4f, glass, line, 1.4f);
        v.Line(-1.8f, -11, -1.8f, -7.6f, Vg.Col(255, 255, 255), 1.1f);
        var bow = Vg.Col(255, 122, 164);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(0, -6.6f, s * 3, -3.4f, s * 5.4f, -2.2f, line, 3);
            v.Curve(0, -6.6f, s * 3, -3.4f, s * 5.2f, -2.4f, bow, 1.6f);
            v.Ellipse(s * 4, -7.6f, 3.6f, 2.3f, bow, line, 1.1f);
            v.Ellipse(s * 4.4f, -7.8f, 1.5f, 0.8f, Vg.Darken(bow, 0.22f));
        }

        v.Circle(0, -7.2f, 1.7f, Vg.Lighten(bow, 0.25f), line, 1);
        v.Rect(-4.6f, -14, 4.6f, -11.2f, Vg.Col(250, 208, 98), line, 1.2f);
        v.Circle(0, -16.2f, 2.8f, Vg.Col(250, 208, 98), line, 1.2f);
        v.Circle(-0.8f, -17, 0.9f, Vg.Col(255, 248, 210));
        v.Star(11, -7, 2.4f + MathF.Sin(time * 4), Vg.Col(255, 250, 214, 235), time);
        v.Star(-12, -3, 1.8f + (MathF.Sin((time * 3) + 2) * 0.8f), Vg.Col(255, 220, 250, 235), -time);
    }

    /// <summary>Caja de regalo con lazo; origen en el suelo, unas 24 unidades de ancho.</summary>
    public static void GiftBox(Vg v, uint col, uint ribbon)
    {
        var line = MogPainter.Line;
        v.Ellipse(0, 0, 14, 2.8f, Vg.Col(40, 20, 40, 60));
        MogPainter.Solid(v, new Vector2(0, -8), new Vector2[] { new(-11, -15), new(11, -15), new(10.4f, 0), new(-10.4f, 0) }, col, Vg.Darken(col, 0.18f), line, 1.4f, 0.92f, -0.4f, -0.5f);
        v.Rect(-2.4f, -15, 2.4f, 0, ribbon, line, 0.9f);
        v.Rect(-12.4f, -19, 12.4f, -14, Vg.Lighten(col, 0.14f), line, 1.4f);
        v.Rect(-2.8f, -19, 2.8f, -14, Vg.Lighten(ribbon, 0.12f), line, 0.9f);
        v.Line(-10.6f, -17.6f, -5, -17.6f, Vg.Col(255, 255, 255, 170), 1);
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 5, -22, 5, 3, ribbon, line, 1.2f);
            v.Ellipse(s * 5.4f, -22.2f, 2.2f, 1.1f, Vg.Darken(ribbon, 0.24f));
        }

        v.Circle(0, -21, 2.2f, Vg.Lighten(ribbon, 0.2f), line, 1.1f);
    }
}
