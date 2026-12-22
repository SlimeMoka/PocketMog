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

    /// <summary>El martillo de aplastar bichos, con el centro de la cabeza en el origen.</summary>
    public static void Hammer(Vg v, float swing)
    {
        // Mazo de goma: cabeza roja con aros y mango vendado.
        var line = MogPainter.Line;
        v.Rotation = swing;
        v.Line(0, 0, 0, 22, line, 5);
        v.Line(0, 0, 0, 21.4f, Vg.Col(186, 132, 82), 3.2f);
        v.Line(-0.7f, 4, -0.7f, 14, Vg.Col(222, 172, 118), 1);
        for (var y = 15f; y < 22; y += 2.2f)
            v.Line(-1.6f, y + 0.8f, 1.6f, y, Vg.Col(250, 240, 222), 1.4f);
        var red = Vg.Col(228, 84, 78);
        v.Rect(-9, -7, 9, 5, Vg.Darken(red, 0.2f), line, 1.5f);
        v.Rect(-8.4f, -6.4f, 8.4f, 2.4f, red);
        v.Line(-6, -4.4f, 5, -4.4f, Vg.Lighten(red, 0.5f), 1.6f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Rect(Math.Min(s * 8, s * 11.4f), -8, Math.Max(s * 8, s * 11.4f), 6, Vg.Col(250, 226, 160), line, 1.3f);
            v.Line((s * 9.7f) - 0.8f, -6.4f, (s * 9.7f) - 0.8f, 2, Vg.Col(255, 250, 226), 1);
        }

        v.Star(0, -1, 3.4f, Vg.Col(255, 226, 120));
    }
}
