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

    private static bool SeasonProduce(Vg v, string id, float t)
    {
        var (fruit, leaf) = SeasonColors(id);
        var dark = Vg.Darken(fruit, 0.4f);
        var shine = Vg.Col(255, 255, 255, 160);
        switch (id)
        {
            case "sakura_radish":
                // Rábano rosa con punta blanca y una flor de cerezo.
                v.Ellipse(0, 2, 9, 10, fruit, dark, 1.3f);
                v.Tri(-4, 9, 4, 9, 0, 16, Vg.Col(250, 245, 245), dark, 1);
                Leaf(v, 0, -7, 9, -MathF.PI * 0.6f, leaf);
                Leaf(v, 0, -7, 9, -MathF.PI * 0.4f, leaf);
                Blossom(v, 8, -8, 3.2f, Vg.Col(255, 200, 215));
                return true;
            case "spring_peas":
                // Vaina abierta con guisantes.
                v.Ellipse(0, 2, 13, 6, Vg.Darken(fruit, 0.15f), dark, 1.3f);
                for (var i = -1; i <= 1; i++)
                    v.Circle(i * 7, 2, 3.6f, fruit, dark, 1);
                v.Curve(12, 0, 15, -5, 11, -9, leaf, 1.4f);
                return true;
            case "sun_corn":
                // Mazorca con hojas.
                v.Ellipse(0, 0, 6, 13, fruit, dark, 1.3f);
                for (var y = -9; y <= 9; y += 4)
                    v.Line(-5, y, 5, y, Vg.Darken(fruit, 0.2f), 1);
                v.Line(0, -12, 0, 12, Vg.Darken(fruit, 0.2f), 1);
                Leaf(v, 0, 12, 13, -MathF.PI * 0.72f, leaf);
                Leaf(v, 0, 12, 13, -MathF.PI * 0.28f, leaf);
                return true;
            case "summer_zucchini":
                // Calabacín alargado con flor amarilla.
                v.Ellipse(0, 2, 14, 5.5f, fruit, dark, 1.3f);
                v.Line(-10, 1, 10, 1, Vg.Lighten(fruit, 0.25f), 1);
                Blossom(v, -14, 1, 3.6f, Vg.Col(250, 200, 60));
                v.Rect(12, 0, 15, 4, Vg.Col(120, 150, 70));
                return true;
            case "harvest_pumpkin":
                // Calabaza con gajos y rabito.
                v.Ellipse(-6, 3, 7, 10, Vg.Darken(fruit, 0.1f), dark, 1.2f);
                v.Ellipse(6, 3, 7, 10, Vg.Darken(fruit, 0.1f), dark, 1.2f);
                v.Ellipse(0, 3, 7, 11, fruit, dark, 1.2f);
                v.Rect(-1.5f, -11, 1.5f, -6, Vg.Col(110, 90, 50));
                Leaf(v, 1, -8, 8, -MathF.PI * 0.15f, leaf);
                return true;
            case "chestnut_shroom":
                // Seta marrón de sombrero redondo.
                v.Rect(-3.5f, 0, 3.5f, 12, Vg.Col(240, 230, 210), Vg.Col(170, 150, 120), 1.2f);
                v.Ellipse(0, -1, 13, 8, fruit, dark, 1.3f);
                v.Ellipse(-4, -4, 4, 2, shine);
                v.Circle(5, -2, 1.3f, Vg.Lighten(fruit, 0.3f));
                return true;
            case "snow_cabbage":
                // Col blanca con escarcha.
                v.Circle(0, 2, 12, fruit, Vg.Darken(leaf, 0.3f), 1.3f);
                v.Curve(-8, 2, 0, -10, 8, 2, Vg.Darken(leaf, 0.1f), 1.2f);
                v.Curve(-5, 6, 0, -4, 5, 6, Vg.Darken(leaf, 0.1f), 1.1f);
                Snowflake(v, 7, -7, 3, Vg.Col(255, 255, 255, 230));
                return true;
            case "winter_beet":
                // Remolacha granate con hojas de tallo rojo.
                v.Circle(0, 3, 10, fruit, dark, 1.3f);
                v.Tri(-3, 11, 3, 11, 0, 17, fruit, dark, 1);
                v.Line(-2, -6, -5, -13, Vg.Col(190, 50, 80), 1.6f);
                v.Line(2, -6, 5, -13, Vg.Col(190, 50, 80), 1.6f);
                Leaf(v, -5, -13, 7, -MathF.PI * 0.7f, leaf);
                Leaf(v, 5, -13, 7, -MathF.PI * 0.3f, leaf);
                v.Ellipse(-4, 0, 2.5f, 3.5f, shine);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Florecita de cinco pétalos.</summary>
    private static void Blossom(Vg v, float x, float y, float r, uint col)
    {
        for (var i = 0; i < 5; i++)
        {
            var a = i * MathF.PI * 2 / 5;
            v.Circle(x + (MathF.Cos(a) * r), y + (MathF.Sin(a) * r), r * 0.75f, col);
        }

        v.Circle(x, y, r * 0.45f, Vg.Col(255, 230, 120));
    }

    /// <summary>Copo de nieve de seis brazos.</summary>
    private static void Snowflake(Vg v, float x, float y, float r, uint col)
    {
        for (var i = 0; i < 3; i++)
        {
            var a = i * MathF.PI / 3;
            v.Line(x - (MathF.Cos(a) * r), y - (MathF.Sin(a) * r), x + (MathF.Cos(a) * r), y + (MathF.Sin(a) * r), col, 1.1f);
        }
    }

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
                    p.Ellipse(0, 0, 3.2f, 1.8f, Vg.Col(255, 190, 210, 190));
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
                    v.Ellipse(x - 3, y, flap, 4, col);
                    v.Ellipse(x + 3, y, flap, 4, col);
                    v.Line(x, y - 3, x, y + 3, Vg.Col(70, 50, 40, 220), 1.2f);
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
                    p.Ellipse(0, 0, 4.5f, 2.4f, col);
                    p.Line(-4.5f, 0, 4.5f, 0, Vg.Darken(col, 0.3f), 0.8f);
                }

                break;
            default:
                for (var i = 0; i < 40; i++)
                {
                    var y = ((t * (18 + (i % 5 * 5))) + (i * 29)) % (height + 10) - 5;
                    var x = ((i * 47) + (MathF.Sin((t * 0.9f) + i) * 12)) % (width + 10) - 5;
                    v.Circle(x, y, 1.2f + (i % 3 * 0.5f), Vg.Col(255, 255, 255, 200));
                }

                break;
        }
    }
}
