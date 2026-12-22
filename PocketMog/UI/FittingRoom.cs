using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>El probador de la vista previa: cortinas, papel pintado, tarimas y focos. El origen está abajo, en el centro; mide 330 de alto.</summary>
public static class FittingRoom
{
    private const float Floor = -92;
    private static readonly uint L = Craft.L;

    public static void Draw(Vg v, float half, float t)
    {
        // Papel pintado a rayas con pompones.
        v.Rect(-half, -330, half, Floor, Vg.Col(250, 226, 214));
        for (var x = -MathF.Ceiling(half / 44) * 44; x < half; x += 44)
        {
            v.Rect(x, -330, x + 22, Floor, Vg.Col(246, 212, 204));
            for (var y = -300f; y < Floor - 40; y += 52)
            {
                var py = y + (((int)MathF.Round(x / 44) & 1) * 26);
                v.Circle(x + 11, py, 3, Vg.Col(236, 156, 160));
                v.Line(x + 11, py + 3, x + 11, py + 9, Vg.Col(222, 160, 150), 1.2f);
            }
        }

        // Zócalo de madera.
        v.Rect(-half, Floor - 46, half, Floor, Vg.Col(206, 148, 104), L, 1.6f);
        for (var x = -MathF.Ceiling(half / 58) * 58; x < half; x += 58)
        {
            Craft.Round(v, x + 5, Floor - 39, x + 53, Floor - 8, 4, Vg.Col(190, 130, 88), Vg.Col(140, 90, 60), 1.4f);
            v.Line(x + 10, Floor - 36, x + 48, Floor - 36, Vg.Col(234, 184, 138), 1.4f);
        }

        v.Rect(-half, Floor - 51, half, Floor - 45, Vg.Col(232, 178, 126), L, 1.4f);

        // Suelo de tablas.
        v.Rect(-half, Floor, half, 0, Vg.Col(176, 116, 78), L, 1.6f);
        for (var i = 0; i < 4; i++)
        {
            var y = Floor + 4 + (i * i * 6) + (i * 8);
            v.Line(-half, y, half, y, Vg.Col(142, 90, 60), 1.4f);
            v.Line(-half, y + 1.6f, half, y + 1.6f, Vg.Col(204, 146, 104), 1);
            for (var x = -half + ((i * 71) % 90); x < half; x += 150)
                v.Line(x, y, x + (x * 0.04f), y + 12 + (i * 8), Vg.Col(142, 90, 60), 1.4f);
        }

        // Focos que caen de arriba.
        foreach (var x in stackalloc[] { -half * 0.5f, half * 0.36f })
        {
            var sway = MathF.Sin((t * 0.7f) + x) * 4;
            v.Poly(new Vector2[] { new(x - 14, -330), new(x + 14, -330), new(x + 88 + sway, -50), new(x - 88 + sway, -50) }, Vg.Col(255, 250, 214, 46));
        }

        // Cortinas a los lados y volante arriba.
        var red = Vg.Col(196, 62, 84);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            for (var i = 3; i >= 0; i--)
            {
                var (x0, x1) = (half - (i * 13) - 15, half - (i * 13) + 2);
                var w = MathF.Sin((t * 0.9f) + i) * 1.6f;
                v.Poly(new Vector2[] { new(s * x0, -330), new(s * x1, -330), new(s * (x1 + 2), -28), new(s * (x0 - 3 + w), -28) }, i % 2 == 0 ? red : Vg.Darken(red, 0.14f), L, 1.5f);
                v.Line(s * (x0 + 5), -316, s * (x0 + 4 + w), -36, Vg.Lighten(red, 0.28f), 1.8f);
            }

            Craft.Round(v, s > 0 ? half - 58 : -half - 4, -160, s > 0 ? half + 4 : -half + 58, -149, 4, Craft.Gold, L, 1.4f);
            v.Circle(s * (half - 56), -145, 6, Craft.Gold, L, 1.4f);
            v.Line(s * (half - 56), -139, s * (half - 56), -126, Craft.Gold, 4);
        }

        var n = (int)MathF.Ceiling(half / 38);
        for (var i = -n; i <= n; i++)
        {
            v.Fan(new Vector2(i * 38, -320), Craft.Soft(new(i * 38 - 20, -334), new(i * 38 + 20, -334), new(i * 38 + 18, -308), new(i * 38, -295), new(i * 38 - 18, -308)), (i & 1) == 0 ? red : Vg.Darken(red, 0.12f), L, 1.5f);
            v.Curve(i * 38 - 15, -308, i * 38, -294, i * 38 + 15, -308, Craft.Gold, 2.4f);
            v.Circle(i * 38, -295, 3.4f, Craft.Gold, L, 1.1f);
        }
    }

    /// <summary>Tarima redonda donde se sube el moogle; la dorada es la de lo que se prueba.</summary>
    public static void Podium(Vg v, float x, float r, bool gold)
    {
        var top = gold ? Vg.Col(255, 224, 140) : Vg.Col(246, 236, 226);
        var side = gold ? Vg.Col(222, 160, 74) : Vg.Col(206, 184, 172);
        var ry = r * 0.24f;
        v.Ellipse(x, -30, r + 8, ry + 3, Vg.Col(40, 20, 20, 70));
        v.Ellipse(x, -38, r, ry, side, L, 1.8f);
        v.Rect(x - r, -56, x + r, -38, side);
        v.Line(x - r, -56, x - r, -38, L, 1.8f);
        v.Line(x + r, -56, x + r, -38, L, 1.8f);
        v.Arc(x, -44, r - 1, ry, 0.12f, MathF.PI - 0.12f, Vg.Lighten(side, 0.4f), 2);
        v.Ellipse(x, -56, r, ry, top, L, 1.8f);
        v.Ellipse(x, -56, r * 0.84f, ry * 0.78f, Vg.Lighten(top, 0.45f), Vg.Darken(top, 0.16f), 1.2f);
        if (!gold)
            return;
        for (var i = 0; i < 7; i++)
        {
            var a = 0.3f + (i * (MathF.PI - 0.6f) / 6);
            v.Circle(x + (MathF.Cos(a) * r), -47 + (MathF.Sin(a) * ry), 2.6f, Vg.Col(255, 250, 220), L, 1);
        }
    }

    /// <summary>Flecha de «así pasa a estar».</summary>
    public static void Arrow(Vg v, float x, float y, float t)
    {
        x += MathF.Sin(t * 3) * 3;
        var p = new Vector2[] { new(x - 20, y - 7), new(x + 2, y - 7), new(x + 2, y - 17), new(x + 22, y), new(x + 2, y + 17), new(x + 2, y + 7), new(x - 20, y + 7) };
        v.Outline(p, L, 5);
        v.Fan(new Vector2(x + 3, y), p, Vg.Col(255, 206, 92), L, 2);
        v.Line(x - 17, y - 3.4f, x + 3, y - 3.4f, Vg.Col(255, 244, 190), 2);
    }
}
