using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

public static partial class ScenePainter
{
    /// <summary>Altura del horizonte del huerto (unidades).</summary>
    public const float GardenHorizon = 150f;

    /// <summary>Fondo del huerto: cielo con la hora (gris si llueve), colinas, árboles, la casita y la hierba.</summary>
    public static void GardenSky(ImDrawListPtr dl, Vector2 min, Vector2 max, float time, bool raining)
    {
        Lights.Clear();
        var c = new Ctx(dl, min, max, time, Hour);
        var hz = GardenHorizon;
        Sky(c, raining ? Vg.Col(140, 150, 165) : Vg.Col(110, 170, 235), raining ? Vg.Col(185, 190, 200) : Vg.Col(200, 230, 250), hz);
        if (raining)
            c.Band(0, hz, Vg.Col(95, 100, 115, 110));
        Clouds(c, 28, raining ? Vg.Col(110, 115, 130, 235) : Vg.Col(255, 255, 255, 200), raining ? 2.5f : 1);
        if (raining)
            Clouds(c, 60, Vg.Col(125, 130, 145, 220), 1.6f);
        Hills(c, hz, Vg.Col(125, 175, 115), Vg.Col(105, 160, 100), 70);
        for (var i = 0; i < 6; i++)
            Tree(c, (c.W * (0.03f + (i * 0.19f))) + ((i % 2) * 14), hz + 2, 20 + ((i % 3) * 6), Vg.Col(70, 130, 80), Vg.Col(110, 80, 60));
        House(c, c.W * 0.62f, hz - 2, 38, 24, Vg.Col(235, 220, 195), Vg.Col(190, 85, 75), 16);
        c.Grad(hz - 4, H, Vg.Col(135, 192, 105), Vg.Col(98, 160, 82));
        for (var i = 0; i < 46; i++)
        {
            var x = (i * 37 % (int)Math.Max(1, c.W)) + 3;
            var y = hz + 8 + (i * 53 % (int)(H - hz - 10));
            var sway = MathF.Sin((time * 1.5f) + i) * 1.2f;
            c.Vg.Line(x, y, x - 2 + sway, y - 6, Vg.Col(80, 140, 70), 1.2f);
            c.Vg.Line(x + 2, y, x + 3 + sway, y - 5, Vg.Col(80, 140, 70), 1.2f);
        }
    }
}
