using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Dibuja el huerto: la tierra de cada parcela, las plantas en cada etapa (sanas, secas, enfermas o muertas),
/// la cosecha, las herramientas del moogle y los adornos. Todo en unidades de la escena (330 de alto).
/// </summary>
public static partial class GardenPainter
{
    private static readonly uint Ink = MogPainter.Line;
    private static readonly uint Wood = Vg.Col(150, 105, 65);
    private static readonly uint WoodDark = Vg.Col(105, 72, 45);

    /// <summary>Color del fruto y de la hoja de cada cultivo.</summary>
    public static (uint Fruit, uint Leaf) ColorsOf(string id) => id switch
    {
        "coerthas_carrot" => (Vg.Col(240, 130, 40), Vg.Col(90, 170, 70)),
        "popoto" => (Vg.Col(200, 155, 100), Vg.Col(100, 160, 80)),
        "kupo_bush" => (Vg.Col(165, 100, 60), Vg.Col(80, 150, 80)),
        "noscean_lettuce" => (Vg.Col(175, 225, 115), Vg.Col(120, 190, 80)),
        "midland_cabbage" => (Vg.Col(160, 205, 160), Vg.Col(90, 160, 110)),
        "ruby_tomato" => (Vg.Col(225, 50, 50), Vg.Col(70, 150, 70)),
        "krakka_root" => (Vg.Col(215, 105, 175), Vg.Col(110, 160, 90)),
        "kukuru_bean" => (Vg.Col(150, 95, 55), Vg.Col(90, 150, 70)),
        "wizard_eggplant" => (Vg.Col(115, 60, 165), Vg.Col(80, 140, 80)),
        "pixie_plum" => (Vg.Col(205, 90, 195), Vg.Col(80, 150, 90)),
        "sun_lemon" => (Vg.Col(250, 220, 60), Vg.Col(70, 150, 70)),
        "mirror_apple" => (Vg.Col(220, 60, 80), Vg.Col(70, 140, 70)),
        "mandrake" => (Vg.Col(225, 190, 140), Vg.Col(80, 160, 70)),
        "thavnairian_onion" => (Vg.Col(175, 70, 145), Vg.Col(110, 170, 90)),
        "moon_berry" => (Vg.Col(150, 170, 255), Vg.Col(70, 120, 150)),
        "star_shroom" => (Vg.Col(255, 215, 90), Vg.Col(120, 150, 90)),
        "cloud_melon" => (Vg.Col(235, 245, 255), Vg.Col(120, 190, 210)),
        "crystal_bloom" => (Vg.Col(140, 230, 255), Vg.Col(90, 170, 170)),
        "gold_pumpkin" => (Vg.Col(250, 190, 50), Vg.Col(90, 140, 60)),
        "dragon_pepper" => (Vg.Col(235, 45, 40), Vg.Col(60, 130, 60)),
        "garlean_garlic" => (Vg.Col(245, 240, 225), Vg.Col(110, 170, 90)),
        HiveCatalog.Honey => (Vg.Col(255, 190, 60), Vg.Col(120, 184, 96)),
        "honey_strawberry" => (Vg.Col(235, 60, 75), Vg.Col(80, 160, 80)),
        "frost_turnip" => (Vg.Col(225, 235, 250), Vg.Col(90, 160, 150)),
        "sylkis_bud" => (Vg.Col(240, 215, 90), Vg.Col(110, 185, 90)),
        "la_noscean_orange" => (Vg.Col(250, 150, 40), Vg.Col(60, 140, 70)),
        "royal_grape" => (Vg.Col(140, 70, 170), Vg.Col(80, 150, 80)),
        "cieldalaes_pineapple" => (Vg.Col(240, 190, 60), Vg.Col(70, 150, 80)),
        "allagan_melon" => (Vg.Col(110, 210, 200), Vg.Col(70, 120, 130)),
        "starlight_cherry" => (Vg.Col(225, 40, 90), Vg.Col(70, 140, 115)),
        _ => SeasonColors(id),
    };

    public static uint QualityColor(CropQuality q) => q switch
    {
        CropQuality.Gold => Vg.Col(255, 205, 60),
        CropQuality.Silver => Vg.Col(200, 215, 235),
        _ => Vg.Col(255, 255, 255),
    };

    // ---------------- Herramientas ----------------

    /// <summary>De dónde sale el agua (el centro de la alcachofa), respecto al origen de la regadera inclinada así.</summary>
    public static Vector2 CanRose(float tilt)
    {
        var (sin, cos) = MathF.SinCos(tilt);
        return new Vector2((-20 * cos) + (10.6f * sin), (-20 * sin) - (10.6f * cos));
    }

    public static void WateringCan(Vg v, float tilt)
    {
        v.Rotation = tilt;
        MogPainter.WateringCan(v, MogPainter.Line);
    }

    /// <summary>Cesta de mimbre trenzado, con el asa y un paño.</summary>
    public static void Basket(Vg v)
    {
        var line = MogPainter.Line;
        var wicker = Vg.Col(222, 176, 108);
        var dark = Vg.Darken(wicker, 0.24f);
        v.Arc(0, -4, 9.6f, 10.4f, MathF.PI, MathF.Tau, line, 3.2f);
        v.Arc(0, -4, 9.6f, 10.4f, MathF.PI, MathF.Tau, dark, 1.7f);
        for (var a = 3.5f; a < 6.1f; a += 0.42f)
            v.Line(MathF.Cos(a) * 8.8f, -4 + (MathF.Sin(a) * 9.6f), MathF.Cos(a + 0.12f) * 10.4f, -4 + (MathF.Sin(a + 0.12f) * 11.2f), line, 0.7f);
        MogPainter.Solid(v, new Vector2(0, 1), new Vector2[] { new(-11, -4), new(11, -4), new(9.6f, 4.6f), new(7.6f, 7), new(0, 7.8f), new(-7.6f, 7), new(-9.6f, 4.6f) }, wicker, dark, line, 1.3f, 0.92f, -0.4f, -0.5f);
        for (var row = 0; row < 3; row++)
        {
            for (var i = -4; i <= 4; i++)
            {
                var x = (i * 2.4f) + (row % 2 * 1.2f);
                var y = -0.6f + (row * 2.8f);
                if (MathF.Abs(x) < 9.4f - (row * 0.8f))
                    v.Curve(x - 1.2f, y, x, y + 1.1f, x + 1.2f, y, dark, 0.8f);
            }
        }

        // Paño de cuadros que asoma por el borde.
        v.Poly(new Vector2[] { new(-7, -4), new(3, -4), new(0.4f, 0.4f), new(-2, -1.4f), new(-4.6f, 0.8f) }, Vg.Col(250, 244, 236), line, 0.9f);
        v.Line(-5.4f, -3.4f, -3.6f, -0.6f, Vg.Col(226, 96, 92), 0.9f);
        v.Line(-1.4f, -3.4f, -0.6f, -1, Vg.Col(226, 96, 92), 0.9f);
        v.Line(-6, -2.4f, 1.6f, -2.4f, Vg.Col(226, 96, 92), 0.9f);
        v.Rect(-11.8f, -5.4f, 11.8f, -3.2f, wicker, line, 1);
        for (var x = -10f; x < 11; x += 2.6f)
            v.Line(x, -5, x + 1, -3.6f, dark, 0.8f);
    }

    /// <summary>Saquito de tela atado, con su etiqueta: semillas o abono según el color.</summary>
    public static void Sack(Vg v, uint col)
    {
        var line = MogPainter.Line;
        MogPainter.Horn(v, new Vector2(-2, -4.6f), new Vector2(-6, -6), new Vector2(-6.4f, -10), new Vector2(-1.6f, -8.6f), new Vector2(0, -5), Vg.Lighten(col, 0.1f), line, 1.1f);
        MogPainter.Horn(v, new Vector2(2, -4.6f), new Vector2(6, -6), new Vector2(6.2f, -9.6f), new Vector2(1.6f, -8.8f), new Vector2(0, -5), Vg.Darken(col, 0.08f), line, 1.1f);
        MogPainter.Solid(v, new Vector2(0, 2.4f), new Vector2[] { new(-3.4f, -4.4f), new(3.4f, -4.4f), new(7, -0.4f), new(8.8f, 4.4f), new(7.4f, 8.4f), new(0, 9.4f), new(-7.4f, 8.4f), new(-8.8f, 4.4f), new(-7, -0.4f) }, col, Vg.Darken(col, 0.22f), line, 1.4f, 0.9f, -0.5f, -0.6f);
        v.Curve(-3, -2.6f, -5.4f, 0, -6, 3, Vg.Darken(col, 0.3f), 0.8f);
        v.Curve(3, -2.6f, 5, -0.4f, 6, 2.4f, Vg.Darken(col, 0.3f), 0.8f);
        v.Line(-3.8f, -4.4f, 3.8f, -4.4f, line, 3);
        v.Line(-3.4f, -4.4f, 3.4f, -4.4f, Vg.Col(214, 92, 80), 1.6f);
        v.Circle(0, 3.4f, 3.7f, Vg.Col(252, 246, 230), line, 0.9f);
        MogPainter.Feather(v, new Vector2(-1.8f, 5.2f), new Vector2(2.4f, 1.2f), 1.5f, Vg.Col(120, 188, 96), line, 0.7f, Vg.Col(72, 134, 68));
    }

    /// <summary>Frasco de remedio con su corcho, líquido verde que burbujea y una cruz.</summary>
    public static void Bottle(Vg v)
    {
        var line = MogPainter.Line;
        v.Circle(0, 2.4f, 6.9f, Vg.Col(222, 244, 232, 235), line, 1.4f);
        v.Rect(-2.4f, -8.2f, 2.4f, -3.4f, Vg.Col(222, 244, 232, 235), line, 1.2f);
        v.Rect(-1.6f, -5, 1.6f, -2, Vg.Col(222, 244, 232));
        Span<Vector2> juice = stackalloc Vector2[12];
        for (var i = 0; i < 12; i++)
        {
            var (sin, cos) = MathF.SinCos(-0.1f + (i * (MathF.PI + 0.2f) / 11));
            juice[i] = new Vector2(cos * 5.8f, 2.4f + (sin * 5.8f));
        }

        v.Poly(juice, Vg.Col(112, 206, 136));
        v.Ellipse(0, 2, 5.8f, 1.2f, Vg.Col(170, 236, 178));
        v.Circle(-2.6f, 5, 0.8f, Vg.Col(206, 250, 212));
        v.Circle(2.8f, 4, 0.6f, Vg.Col(206, 250, 212));
        v.Rect(-0.9f, 2.6f, 0.9f, 7, Vg.Col(255, 255, 255));
        v.Rect(-2.2f, 3.9f, 2.2f, 5.7f, Vg.Col(255, 255, 255));
        v.Curve(-4.8f, 0.6f, -4.4f, -2, -2.2f, -3, Vg.Col(255, 255, 255), 1.2f);
        v.Rect(-3.2f, -9.2f, 3.2f, -7.6f, Vg.Col(222, 244, 232), line, 0.9f);
        v.Rect(-2, -12, 2, -9, Vg.Col(206, 156, 104), line, 1);
        v.Line(-0.8f, -11.2f, -0.8f, -9.8f, Vg.Col(240, 204, 156), 0.8f);
    }

    /// <summary>Pala de jardín con mango de madera.</summary>
    public static void Shovel(Vg v, float swing)
    {
        var line = MogPainter.Line;
        v.Rotation = swing;
        v.Line(0, -14, 0, 6, line, 4.2f);
        v.Line(0, -13.4f, 0, 6, Vg.Col(186, 132, 82), 2.4f);
        v.Line(-0.5f, -13, -0.5f, 5, Vg.Col(222, 172, 118), 0.8f);
        v.Line(-4, -14.6f, 4, -14.6f, line, 4);
        v.Line(-3.6f, -14.6f, 3.6f, -14.6f, Vg.Col(214, 92, 80), 2.2f);
        MogPainter.Horn(v, new Vector2(-4.8f, 5), new Vector2(-5.6f, 12), new Vector2(0, 17.4f), new Vector2(5.6f, 12), new Vector2(4.8f, 5), Vg.Col(170, 178, 194), line, 1.3f);
        MogPainter.Horn(v, new Vector2(-3.8f, 5.8f), new Vector2(-4.4f, 11.6f), new Vector2(-0.2f, 15.8f), new Vector2(0.4f, 11), new Vector2(0.2f, 5.8f), Vg.Col(222, 228, 240));
        v.Rect(-1.9f, 2.4f, 1.9f, 7, Vg.Col(140, 148, 166), line, 1);
    }
}
