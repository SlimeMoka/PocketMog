using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los cultivos de temporada (dibujos y colores) y el ambiente de cada estación en el huerto.</summary>
public static partial class GardenPainter
{
    private static (uint Fruit, uint Leaf) SeasonColors(string id) => id switch
    {
        "sakura_radish" => (Vg.Col(245, 150, 185), Vg.Col(100, 175, 85)),
        "spring_peas" => (Vg.Col(130, 205, 90), Vg.Col(85, 160, 70)),
        "sun_corn" => (Vg.Col(250, 210, 70), Vg.Col(110, 170, 70)),
        "summer_zucchini" => (Vg.Col(80, 150, 70), Vg.Col(95, 165, 75)),
        "harvest_pumpkin" => (Vg.Col(240, 130, 40), Vg.Col(90, 140, 60)),
        "chestnut_shroom" => (Vg.Col(160, 100, 60), Vg.Col(120, 150, 90)),
        "snow_cabbage" => (Vg.Col(215, 235, 245), Vg.Col(140, 190, 200)),
        "winter_beet" => (Vg.Col(160, 30, 70), Vg.Col(80, 140, 90)),
        _ => (Vg.Col(200, 200, 200), Vg.Col(90, 160, 80)),
    };

    /// <summary>
    /// Ambiente de la estación sobre la escena del huerto: pétalos en primavera, mariposas de día en verano,
    /// hojas en otoño y nieve en invierno. Se dibuja encima de todo, con poca opacidad para no tapar nada.
    /// </summary>
    public static void SeasonAmbience(Vg v, float width, float height, float t, Season season, float daylight)
    {
        switch (season)
        {
            case Season.Spring:
                for (var i = 0; i < 16; i++)
                {
                    var y = ((t * (22 + (i % 4 * 6))) + (i * 41)) % (height + 20) - 10;
                    var x = ((i * 67) + (MathF.Sin((t * 0.8f) + i) * 24) + (t * 12)) % (width + 20) - 10;
                    var rot = (t * 1.5f) + i;
                    var p = v;
                    p.Origin = v.P(x, y);
                    p.Rotation = rot;
                    p.Fan(new Vector2(0, 0.6f), [new(0, 3.6f), new(-2.4f, 0.6f), new(-1.9f, -2.4f), new(-0.5f, -3.4f), new(0, -2.4f), new(0.5f, -3.4f), new(1.9f, -2.4f), new(2.4f, 0.6f)], Vg.Col(255, 200, 218, 225), Vg.Col(224, 132, 164, 200), 0.6f);
                    p.Line(0, 2.6f, 0, -0.6f, Vg.Col(240, 150, 182, 200), 0.6f);
                }

                break;
            case Season.Summer:
                if (daylight < 0.5f)
                    break;
                for (var i = 0; i < 4; i++)
                {
                    var x = (width * (0.15f + (i * 0.22f))) + (MathF.Sin((t * 0.6f) + (i * 2)) * 40);
                    var y = (height * 0.45f) + (MathF.Sin((t * 0.9f) + (i * 1.7f)) * 30);
                    var flap = MathF.Abs(MathF.Sin(t * 12 + i)) * 4 + 1;
                    var col = i % 2 == 0 ? Vg.Col(255, 200, 90, 220) : Vg.Col(160, 200, 255, 220);
                    var b = v.At(new Vector2(x, y), MathF.Sin((t * 0.9f) + i) * 0.4f);
                    foreach (var side in new[] { -1, 1 })
                    {
                        MogPainter.Feather(b, new Vector2(side * 0.4f, 0), new Vector2(side * (1.4f + (flap * 1.1f)), -4.4f), 2.6f, col, L, 0.8f);
                        MogPainter.Feather(b, new Vector2(side * 0.4f, 0.6f), new Vector2(side * (1 + (flap * 0.8f)), 3.6f), 2, Vg.Lighten(col, 0.3f), L, 0.8f);
                        b.Circle(side * (0.8f + (flap * 0.6f)), -2.4f, 0.8f, Vg.Col(255, 255, 255, 220));
                        b.Curve(side * 0.2f, -2.4f, side * 0.6f, -4.4f, side * 1.6f, -5, L, 0.6f);
                    }

                    b.Line(0, -2.4f, 0, 2.6f, L, 1.5f);
                }

                break;
            case Season.Autumn:
                for (var i = 0; i < 14; i++)
                {
                    var y = ((t * (26 + (i % 3 * 8))) + (i * 53)) % (height + 20) - 10;
                    var x = ((i * 79) + (MathF.Sin((t * 0.7f) + i) * 30)) % (width + 20) - 10;
                    var col = (i % 3) switch { 0 => Vg.Col(230, 120, 40, 210), 1 => Vg.Col(210, 80, 40, 210), _ => Vg.Col(235, 180, 60, 210) };
                    var p = v;
                    p.Origin = v.P(x, y);
                    p.Rotation = (t * 1.2f) + i;
                    MogPainter.Feather(p, new Vector2(-4.4f, 0), new Vector2(4.4f, 0), 2.6f, col, Vg.Darken(col, 0.42f), 0.7f, Vg.Darken(col, 0.28f));
                    p.Line(-6, 0.4f, -4.2f, 0, Vg.Darken(col, 0.42f), 0.8f);
                }

                break;
            default:
                for (var i = 0; i < 40; i++)
                {
                    var y = ((t * (18 + (i % 5 * 5))) + (i * 29)) % (height + 10) - 5;
                    var x = ((i * 47) + (MathF.Sin((t * 0.9f) + i) * 12)) % (width + 10) - 5;
                    if (i % 5 == 0)
                        Frost(v.At(new Vector2(x, y), t + i), 0, 0, 3, Vg.Col(255, 255, 255, 235));
                    else
                        v.Circle(x, y, 1.2f + (i % 3 * 0.5f), Vg.Col(255, 255, 255, 215));
                }

                break;
        }
    }
}
