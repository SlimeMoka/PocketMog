using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Dibuja comidas, juguetes y muebles. Las comidas y juguetes caben en un cuadro de -16 a 16, centrado en (0,0).</summary>
public static class ItemPainter
{
    private static readonly uint L = MogPainter.Line;

    /// <summary>Icono de un objeto para listas y botones (cuadro de <paramref name="size"/> píxeles).</summary>
    public static void Icon(Vg vg, string id, float time)
    {
        var found = Pet.FindCatalog.Parse(id);
        if (id.StartsWith("furn_", StringComparison.Ordinal) || found?.Kind == Pet.FindKind.Furniture)
        {
            var f = vg;
            f.Scale *= 0.32f;
            f.Origin += new Vector2(0, 16 * vg.Scale);
            if (Pet.Catalog.Get(id)?.Slot == Pet.Slot.Ceiling)
            {
                // Los de techo cuelgan hacia abajo desde arriba del cuadro.
                f.Origin -= new Vector2(0, 30 * vg.Scale);
                if (id is "furn_garland" or "furn_paperlanterns")
                    f.Scale *= 0.45f;
            }
            Furniture(f, id, time, icon: true);
            return;
        }

        if (id.StartsWith("gdec_", StringComparison.Ordinal) || found?.Kind == Pet.FindKind.GardenDecor)
        {
            GardenPainter.DecorIcon(vg.Dl, vg.P(-16, -16), vg.P(16, 16), id, time);
            return;
        }

        if (id.StartsWith("bg_", StringComparison.Ordinal))
        {
            var rect = (vg.P(-16, -16), vg.P(16, 16));
            ScenePainter.Thumbnail(vg.Dl, rect.Item1, rect.Item2, id, time);
            return;
        }

        if (id.StartsWith("toy_", StringComparison.Ordinal) || found?.Kind == Pet.FindKind.Toy)
            Toy(vg, id, time);
        else
            Food(vg, id, time);
    }


    /// <summary>
    /// La nuez del dinero: una nuez kupo dorada con brillo, distinta de la nuez de comer (marrón).
    /// Se dibuja en un cuadro de unas 30 unidades centrado en el origen.
    /// </summary>
    public static void GoldNut(Vg v, float time)
    {
        var edge = Vg.Col(150, 100, 20);
        v.Ellipse(0, 2, 11, 12, Vg.Col(240, 190, 50), edge, 1.4f);
        v.Ellipse(0, -7, 11, 5, Vg.Col(200, 145, 30), edge, 1.2f);
        v.Line(-6, -7, 6, -7, Vg.Col(170, 115, 25), 1f);
        v.Line(0, -12, 2, -16, edge, 2);
        v.Ellipse(-4, 2, 3, 6, Vg.Col(255, 240, 170));
        v.Circle(4, 7, 1.6f, Vg.Col(255, 250, 220));
        var glint = 0.5f + (0.5f * MathF.Sin(time * 2.2f));
        v.Star(8, -10, 2.5f + (1.5f * glint), Vg.Col(255, 255, 230, (int)(140 + (115 * glint))), time * 0.8f);
    }
    /// <summary>
    /// Plato cocinado: cuenco, plato o vaso con el ingrediente principal encima (dibujado como en el huerto),
    /// un toque del segundo ingrediente y vapor si es caliente.
    /// </summary>
    private static void Dish(Vg v, RecipeDef r, float time)
    {
        var main = r.Needs[0].Crop;
        var side = r.Needs.Length > 1 ? r.Needs[1].Crop : main;
        var hue = GardenCatalog.Get(main)?.Hue ?? 0.1f;
        var tint = Vg.Hsv(hue, 0.55f, 0.9f);
        switch (r.Style)
        {
            case DishStyle.Bowl:
            {
                // Cuenco con caldo del color del ingrediente y vapor.
                v.Ellipse(0, 0, 13, 4, Vg.Darken(tint, 0.15f), L, 1.2f);
                v.Poly(new Vector2[] { new(-14, 0), new(14, 0), new(9, 11), new(-9, 11) }, Vg.Col(245, 240, 230), L, 1.4f);
                v.Line(-11, 4, 11, 4, Vg.Col(200, 80, 70), 1.6f);
                var p = v;
                p.Scale *= 0.42f;
                p.Origin = v.P(-4, -3);
                GardenPainter.Produce(p, main, time);
                var q = v;
                q.Scale *= 0.32f;
                q.Origin = v.P(6, -2);
                GardenPainter.Produce(q, side, time + 1);
                Steam(v, time);
                break;
            }

            case DishStyle.Glass:
            {
                // Vaso o copa con el zumo o el postre y una pajita.
                v.Poly(new Vector2[] { new(-8, -10), new(8, -10), new(6, 12), new(-6, 12) }, Vg.Col(225, 240, 250, 150), L, 1.3f);
                v.Poly(new Vector2[] { new(-7.4f, -4), new(7.4f, -4), new(5.8f, 11), new(-5.8f, 11) }, tint);
                v.Ellipse(-3, -1, 1.5f, 4, Vg.Col(255, 255, 255, 120));
                v.Line(3, -6, 8, -16, Vg.Col(230, 80, 110), 2);
                var p = v;
                p.Scale *= 0.36f;
                p.Origin = v.P(-5, -9);
                GardenPainter.Produce(p, side, time);
                break;
            }

            default:
            {
                // Plato llano con el ingrediente principal y una hojita.
                v.Ellipse(0, 7, 15, 5, Vg.Col(240, 240, 245), L, 1.3f);
                v.Ellipse(0, 6, 10, 3, Vg.Col(225, 225, 235));
                var p = v;
                p.Scale *= 0.5f;
                p.Origin = v.P(-2, 4);
                GardenPainter.Produce(p, main, time);
                var q = v;
                q.Scale *= 0.34f;
                q.Origin = v.P(8, 5);
                GardenPainter.Produce(q, side, time + 1);
                v.Ellipse(-10, 4, 3, 1.5f, Vg.Col(110, 190, 80));
                break;
            }
        }
    }

    /// <summary>Tres hilos de vapor que suben ondulando.</summary>
    private static void Steam(Vg v, float time)
    {
        for (var i = -1; i <= 1; i++)
        {
            var ph = (time * 1.6f) + i;
            var a = (int)(110 + (MathF.Sin(ph) * 50));
            v.Curve(i * 5, -6, (i * 5) + (MathF.Sin(ph * 1.3f) * 4), -12, i * 5, -18, Vg.Col(255, 255, 255, a), 1.4f);
        }
    }

    public static void Food(Vg v, string id, float time)
    {
        if (id.StartsWith("crop:", StringComparison.Ordinal))
        {
            var c = v;
            c.Scale *= 0.8f;
            GardenPainter.Produce(c, id[5..], time);
            return;
        }

        if (CookingCatalog.OfDish(id) is { } recipe)
        {
            Dish(v, recipe, time);
            return;
        }

        switch (id)
        {
            case "kupo_nut":
                v.Ellipse(0, 2, 11, 12, Vg.Col(160, 100, 52), L);
                v.Ellipse(0, -7, 11, 5, Vg.Col(120, 74, 38), L, 1.2f);
                v.Line(0, -12, 2, -16, L, 2);
                v.Ellipse(-4, 2, 3, 5, Vg.Col(205, 150, 95));
                break;
            case "apple":
                v.Circle(0, 2, 12, Vg.Col(220, 50, 55), L);
                v.Line(0, -9, 2, -15, L, 2);
                v.Ellipse(6, -12, 5, 2.5f, Vg.Col(90, 170, 70));
                v.Ellipse(-5, -2, 3, 4, Vg.Col(255, 255, 255, 120));
                break;
            case "carrot":
                v.Tri(-8, -6, 8, -6, 0, 15, Vg.Col(245, 140, 40), L, 1.4f);
                v.Line(-4, 0, 1, 0, Vg.Col(200, 100, 30), 1.2f);
                v.Line(-1, 6, 3, 6, Vg.Col(200, 100, 30), 1.2f);
                v.Ellipse(-4, -11, 2.5f, 6, Vg.Col(90, 180, 70));
                v.Ellipse(3, -11, 2.5f, 6, Vg.Col(70, 160, 60));
                break;
            case "bread":
                v.Ellipse(0, 3, 14, 9, Vg.Col(222, 160, 80), L);
                for (var i = -1; i <= 1; i++)
                    v.Line((i * 6) - 2, 0, (i * 6) + 2, -2, Vg.Col(170, 110, 50), 1.6f);
                break;
            case "milk":
                v.Poly(new Vector2[] { new(-7, -6), new(7, -6), new(8, 14), new(-8, 14) }, Vg.Col(250, 250, 255), L);
                v.Poly(new Vector2[] { new(-7, -6), new(0, -14), new(7, -6) }, Vg.Col(120, 170, 230), L, 1.2f);
                v.Circle(0, 5, 3.5f, Vg.Col(120, 170, 230));
                break;
            case "tea":
                v.Poly(new Vector2[] { new(-10, -4), new(10, -4), new(7, 12), new(-7, 12) }, Vg.Col(245, 245, 240), L);
                v.Ellipse(0, -4, 10, 3, Vg.Col(170, 110, 60), L, 1.2f);
                v.Arc(12, 3, 4, 5, -1.4f, 1.4f, L, 1.8f);
                Steam(v, 0, -10, time);
                break;
            case "onigiri":
                v.Poly(new Vector2[] { new(0, -13), new(12, 10), new(-12, 10) }, Vg.Col(252, 252, 248), L, 1.6f);
                v.Rect(-6, 3, 6, 11, Vg.Col(40, 60, 50));
                break;
            case "fish":
                v.Ellipse(-2, 0, 12, 7, Vg.Col(120, 170, 220), L);
                v.Tri(9, 0, 16, -7, 16, 7, Vg.Col(100, 150, 210), L, 1.2f);
                v.Circle(-8, -2, 1.8f, L);
                v.Arc(-3, 0, 3, 5, -1.2f, 1.2f, Vg.Col(80, 120, 180), 1.2f);
                break;
            case "salad":
                v.Ellipse(0, 4, 14, 8, Vg.Col(240, 240, 235), L);
                v.Circle(-6, -1, 5, Vg.Col(110, 190, 80));
                v.Circle(3, -3, 5, Vg.Col(90, 170, 70));
                v.Circle(7, 0, 3, Vg.Col(230, 60, 60));
                v.Circle(-1, 1, 2.5f, Vg.Col(255, 200, 60));
                break;
            case "ramen":
                v.Arc(0, -2, 14, 14, 0, MathF.PI, L, 1.6f);
                v.Poly(new Vector2[] { new(-14, -2), new(14, -2), new(9, 10), new(-9, 10) }, Vg.Col(230, 80, 60), L);
                v.Ellipse(0, -2, 14, 4, Vg.Col(245, 210, 140), L, 1.2f);
                v.Circle(-5, -3, 3, Vg.Col(255, 240, 200));
                v.Line(4, -14, 9, 0, Vg.Col(140, 90, 50), 1.6f);
                v.Line(7, -15, 11, -1, Vg.Col(140, 90, 50), 1.6f);
                Steam(v, -3, -8, time);
                break;
            case "cookie":
                v.Circle(0, 0, 12, Vg.Col(215, 160, 90), L);
                v.Circle(-4, -3, 1.8f, Vg.Col(100, 60, 30));
                v.Circle(4, -1, 1.8f, Vg.Col(100, 60, 30));
                v.Circle(-1, 5, 1.8f, Vg.Col(100, 60, 30));
                v.Circle(5, 5, 1.4f, Vg.Col(100, 60, 30));
                break;
            case "icecream":
                v.Tri(-7, 0, 7, 0, 0, 16, Vg.Col(225, 170, 100), L, 1.4f);
                v.Circle(0, -4, 7.5f, Vg.Col(255, 190, 210), L, 1.4f);
                v.Circle(0, -11, 5.5f, Vg.Col(250, 245, 220), L, 1.4f);
                v.Circle(1, -16, 2, Vg.Col(220, 40, 60));
                break;
            case "pudding":
                v.Poly(new Vector2[] { new(-8, -8), new(8, -8), new(12, 10), new(-12, 10) }, Vg.Col(250, 215, 120), L);
                v.Ellipse(0, -8, 8, 3, Vg.Col(150, 90, 40), L, 1.2f);
                v.Ellipse(0, 10, 14, 3, Vg.Col(240, 240, 250), L, 1.2f);
                break;
            case "cake":
                v.Poly(new Vector2[] { new(-12, -2), new(12, -6), new(12, 10), new(-12, 12) }, Vg.Col(250, 235, 210), L);
                v.Poly(new Vector2[] { new(-12, -2), new(12, -6), new(12, -1), new(-12, 3) }, Vg.Col(255, 170, 200));
                v.Circle(2, -9, 3.5f, Vg.Col(225, 40, 60), L, 1f);
                break;
            case "feast":
                v.Ellipse(0, 6, 15, 6, Vg.Col(235, 235, 240), L);
                v.Ellipse(0, -1, 11, 8, Vg.Col(200, 120, 60), L);
                v.Ellipse(-3, -4, 4, 2.5f, Vg.Col(240, 180, 110));
                v.Line(8, -6, 13, -12, Vg.Col(250, 250, 250), 3);
                v.Circle(-9, 2, 3, Vg.Col(110, 190, 80));
                v.Star(10, -14, 3, Vg.Col(255, 220, 80), time);
                break;
            case "food_goldnut":
                v.Circle(0, 1, 14, Vg.Col(255, 230, 120, 60));
                v.Ellipse(0, 2, 11, 12, Vg.Col(240, 195, 70), L);
                v.Ellipse(0, -7, 11, 5, Vg.Col(200, 150, 40), L, 1.2f);
                v.Line(0, -12, 2, -16, L, 2);
                v.Ellipse(-4, 2, 3, 5, Vg.Col(255, 240, 170));
                v.Star(8, -10, 2.5f + MathF.Sin(time * 3), Vg.Col(255, 255, 220), time);
                break;
            case "food_starcandy":
                v.Line(0, 4, 4, 16, Vg.Col(240, 240, 245), 2.4f);
                v.Star(0, -2, 12, Vg.Col(255, 150, 200), MathF.Sin(time) * 0.2f);
                v.Star(0, -2, 6, Vg.Col(255, 220, 240), MathF.Sin(time) * 0.2f);
                v.Circle(-3, -5, 1.6f, Vg.Col(255, 255, 255));
                break;
            case "food_moonmilk":
                v.Poly(new Vector2[] { new(-7, -8), new(7, -8), new(9, 13), new(-9, 13) }, Vg.Col(225, 230, 255), L);
                v.Rect(-5, -13, 5, -8, Vg.Col(120, 130, 200), L, 1f);
                v.Circle(0, 3, 5, Vg.Col(250, 240, 170));
                v.Circle(2, 1, 4.2f, Vg.Col(225, 230, 255));
                v.Star(-4, -3, 1.6f, Vg.Col(250, 240, 170), time);
                break;
            case "food_pomcake":
                v.Ellipse(0, 11, 15, 4, Vg.Col(235, 235, 245), L, 1.2f);
                v.Rect(-12, -2, 12, 10, Vg.Col(250, 225, 235), L);
                v.Rect(-9, -10, 9, -2, Vg.Col(250, 240, 245), L);
                v.Curve(-12, 1, -6, 5, 0, 1, Vg.Col(240, 130, 170), 2);
                v.Curve(0, 1, 6, 5, 12, 1, Vg.Col(240, 130, 170), 2);
                v.Line(0, -10, 0, -14, L, 1.2f);
                v.Circle(0, -16 + (MathF.Sin(time * 3) * 0.8f), 3.5f, Vg.Col(230, 60, 80), L, 1f);
                break;
            case "coffee":
                v.Ellipse(0, 12, 13, 3, Vg.Col(235, 235, 240), L, 1.2f);
                v.Poly(new Vector2[] { new(-10, -4), new(10, -4), new(8, 11), new(-8, 11) }, Vg.Col(250, 248, 242), L);
                v.Ellipse(0, -4, 10, 3, Vg.Col(110, 65, 35), L, 1.2f);
                v.Ellipse(-2, -4.5f, 4, 1.2f, Vg.Col(200, 160, 120));
                v.Arc(11, 3, 4, 5, -1.4f, 1.4f, L, 1.8f);
                v.Heart(0, 4, 3, Vg.Col(200, 120, 90));
                Steam(v, 0, -10, time);
                break;
            case "energy_drink":
                v.Rect(-7, -12, 7, 13, Vg.Col(80, 200, 120), L);
                v.Ellipse(0, -12, 7, 2.4f, Vg.Col(190, 195, 205), L, 1f);
                v.Ellipse(0, 13, 7, 2.4f, Vg.Col(60, 160, 95), L, 1f);
                v.Poly(new Vector2[] { new(1, -7), new(-4, 2), new(0, 2), new(-2, 9), new(4, -1), new(0, -1) }, Vg.Col(255, 235, 80));
                v.Line(4, -15, 6, -12, Vg.Col(170, 175, 185), 1.6f);
                break;
            case "ether":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 2.5f));
                v.Circle(0, 4, 14, Vg.Col(120, 170, 255, (int)(30 + (40 * glow))));
                v.Rect(-3, -14, 3, -8, Vg.Col(160, 120, 80), L, 1f);
                v.Rect(-4, -9, 4, -5, Vg.Col(200, 210, 230), L, 1f);
                v.Circle(0, 5, 10, Vg.Col(80, 130, 240), L);
                v.Ellipse(0, 8, 8, 5, Vg.Col(60, 100, 220));
                v.Circle(-4, 1, 2.6f, Vg.Col(220, 235, 255, 200));
                v.Star(5, 6, 1.6f + glow, Vg.Col(220, 240, 255), time);
                break;
            }

            case "tea_green":
                v.Ellipse(0, 12, 12, 3, Vg.Col(225, 235, 225), L, 1.2f);
                v.Poly(new Vector2[] { new(-9, 0), new(9, 0), new(7, 11), new(-7, 11) }, Vg.Col(245, 250, 240), L);
                v.Ellipse(0, 0, 9, 2.6f, Vg.Col(150, 200, 90), L, 1.2f);
                v.Line(5, -1, 9, -13, Vg.Col(200, 190, 170), 1.2f);
                v.Rect(7, -16, 12, -11, Vg.Col(120, 180, 90), L, 1f);
                Steam(v, -2, -6, time);
                break;
            case "energy_bar":
                v.Rotation = -0.25f;
                v.Rect(-14, -5, 14, 5, Vg.Col(230, 120, 60), L);
                v.Rect(-4, -5, 6, 5, Vg.Col(250, 220, 90), L, 1f);
                v.Poly(new Vector2[] { new(2, -3), new(-1, 1), new(1, 1), new(0, 4), new(3, 0), new(1, 0) }, Vg.Col(230, 120, 60));
                v.Line(-14, -3, -16, -5, L, 1.2f);
                v.Line(14, 3, 16, 5, L, 1.2f);
                v.Rotation = 0;
                break;
            case "trail_mix":
                v.Ellipse(0, 6, 13, 7, Vg.Col(200, 150, 95), L);
                v.Ellipse(0, 2, 11, 3.5f, Vg.Col(140, 95, 55));
                v.Ellipse(-5, 1, 3, 2, Vg.Col(190, 130, 70), L, 0.8f);
                v.Ellipse(2, 0, 2.6f, 1.8f, Vg.Col(235, 210, 160), L, 0.8f);
                v.Circle(6, 2, 1.8f, Vg.Col(180, 50, 70), L, 0.8f);
                v.Circle(-1, 3, 1.6f, Vg.Col(110, 70, 40), L, 0.8f);
                v.Ellipse(-7, -1, 2.2f, 1.4f, Vg.Col(230, 200, 140), L, 0.8f);
                break;
            case "choco_bar":
                v.Rotation = 0.2f;
                v.Rect(-12, -7, 12, 7, Vg.Col(110, 60, 35), L);
                v.Line(-4, -7, -4, 7, Vg.Col(80, 40, 20), 1.2f);
                v.Line(4, -7, 4, 7, Vg.Col(80, 40, 20), 1.2f);
                v.Line(-12, 0, 12, 0, Vg.Col(80, 40, 20), 1.2f);
                v.Poly(new Vector2[] { new(2, -8), new(14, -8), new(14, 8), new(6, 8) }, Vg.Col(220, 70, 90), L, 1.2f);
                v.Heart(10, 0, 2.6f, Vg.Col(255, 220, 230));
                v.Rotation = 0;
                break;
            case "ginseng_tea":
                v.Ellipse(0, 12, 12, 3, Vg.Col(230, 220, 200), L, 1.2f);
                v.Poly(new Vector2[] { new(-10, -2), new(10, -2), new(7, 11), new(-7, 11) }, Vg.Col(170, 70, 60), L);
                v.Ellipse(0, -2, 10, 3, Vg.Col(200, 150, 70), L, 1.2f);
                v.Curve(-3, -3, -1, -8, 2, -5, Vg.Col(230, 200, 140), 1.6f);
                v.Arc(-11, 4, 3.5f, 4.5f, 1.7f, 4.6f, L, 1.6f);
                Steam(v, 0, -8, time);
                break;
            case "berry_smoothie":
                v.Poly(new Vector2[] { new(-8, -8), new(8, -8), new(6, 13), new(-6, 13) }, Vg.Col(240, 240, 250, 200), L);
                v.Poly(new Vector2[] { new(-7.5f, -3), new(7.5f, -3), new(6, 12), new(-6, 12) }, Vg.Col(190, 80, 160));
                v.Ellipse(0, -7, 8, 2.5f, Vg.Col(250, 240, 245), L, 1f);
                v.Line(2, -7, 6, -17, Vg.Col(90, 200, 220), 2f);
                v.Circle(-3, -9, 2.4f, Vg.Col(60, 70, 160), L, 0.8f);
                v.Circle(1, -10, 2, Vg.Col(220, 40, 70), L, 0.8f);
                break;
            case "mega_bar":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 3));
                v.Circle(0, 0, 15, Vg.Col(255, 210, 80, (int)(20 + (30 * glow))));
                v.Rotation = -0.3f;
                v.Rect(-15, -6, 15, 6, Vg.Col(60, 90, 200), L);
                v.Rect(-15, -6, -9, 6, Vg.Col(230, 200, 70), L, 1f);
                v.Rect(9, -6, 15, 6, Vg.Col(230, 200, 70), L, 1f);
                v.Star(0, 0, 4.2f, Vg.Col(255, 230, 90), time);
                v.Rotation = 0;
                break;
            }

            case "hi_ether":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 3.2f));
                v.Circle(0, 3, 16, Vg.Col(200, 140, 255, (int)(35 + (45 * glow))));
                v.Rect(-3, -15, 3, -9, Vg.Col(200, 170, 90), L, 1f);
                v.Rect(-5, -10, 5, -6, Vg.Col(240, 220, 150), L, 1f);
                v.Poly(new Vector2[] { new(-5, -6), new(5, -6), new(11, 6), new(0, 14), new(-11, 6) }, Vg.Col(150, 90, 230), L);
                v.Poly(new Vector2[] { new(-8, 4), new(8, 4), new(0, 12) }, Vg.Col(120, 60, 210));
                v.Circle(-4, -1, 2.4f, Vg.Col(240, 225, 255, 210));
                v.Star(6, -2, 1.8f + glow, Vg.Col(255, 240, 255), time);
                v.Star(-6, 8, 1.2f + (glow * 0.6f), Vg.Col(255, 240, 255), time + 1);
                break;
            }

            case "medicine":
                v.Rect(-6, -4, 6, 14, Vg.Col(230, 245, 255), L);
                v.Rect(-7, -10, 7, -4, Vg.Col(120, 200, 140), L, 1.2f);
                v.Rect(-1.5f, 1, 1.5f, 10, Vg.Col(230, 70, 80));
                v.Rect(-4.5f, 4, 4.5f, 7, Vg.Col(230, 70, 80));
                break;
            default:
                v.Circle(0, 0, 10, Vg.Col(200, 200, 200), L);
                break;
        }
    }

    public static void Toy(Vg v, string id, float time)
    {
        if (Pet.FindCatalog.Parse(id) is { } found)
        {
            FoundToy(v, found, time);
            return;
        }

        switch (id)
        {
            case "toy_ball":
                v.Circle(0, 0, 12, Vg.Col(240, 90, 80), L);
                v.Arc(0, 0, 12, 5, 0, MathF.PI, Vg.Col(255, 255, 255), 3f);
                v.Ellipse(-4, -5, 3, 2, Vg.Col(255, 255, 255, 140));
                break;
            case "toy_top":
                v.Poly(new Vector2[] { new(-12, -3), new(12, -3), new(0, 14) }, Vg.Col(120, 190, 240), L);
                v.Ellipse(0, -3, 12, 4, Vg.Col(250, 200, 70), L, 1.2f);
                v.Line(0, -7, 0, -14, L, 2.4f);
                break;
            case "toy_yarn":
                v.Circle(0, 0, 12, Vg.Col(200, 120, 220), L);
                v.Arc(0, 0, 9, 12, -1.2f, 1.2f, Vg.Col(160, 80, 190), 1.4f);
                v.Arc(0, 0, 12, 7, 0.3f, 2.6f, Vg.Col(160, 80, 190), 1.4f);
                v.Curve(10, 7, 16, 12, 12, 16, Vg.Col(200, 120, 220), 1.6f);
                break;
            case "toy_bubbles":
                v.Line(-8, 14, 2, -2, Vg.Col(120, 200, 140), 2.4f);
                v.Circle(5, -6, 6, 0, Vg.Col(120, 200, 140), 2f);
                for (var i = 0; i < 3; i++)
                {
                    var f = ((time * 0.5f) + (i / 3f)) % 1;
                    v.Circle(8 + (i * 3), -10 - (f * 8), 2 + (i * 0.8f), Vg.Col(180, 230, 255, 90), Vg.Col(140, 200, 255, 200), 1f);
                }

                break;
            case "toy_plush":
                v.Ellipse(0, 4, 10, 9, Vg.Col(250, 215, 80), L);
                v.Circle(0, -7, 7, Vg.Col(250, 215, 80), L);
                v.Tri(5, -8, 12, -6, 5, -4, Vg.Col(240, 150, 50), L, 1f);
                v.Circle(2, -9, 1.3f, L);
                v.Ellipse(-7, 3, 4, 6, Vg.Col(240, 195, 60), L, 1f);
                v.Line(-3, -13, -6, -17, L, 1.4f);
                break;
            case "toy_drum":
                v.Rect(-11, -4, 11, 10, Vg.Col(220, 70, 70), L);
                v.Ellipse(0, -4, 11, 4, Vg.Col(250, 240, 220), L, 1.4f);
                v.Ellipse(0, 10, 11, 4, Vg.Col(220, 70, 70), L, 1.4f);
                v.Line(-11, -1, 11, 8, Vg.Col(255, 220, 90), 1.4f);
                v.Line(4, -10, 14, -16, Vg.Col(160, 110, 60), 2);
                break;
            case "toy_kite":
                v.Poly(new Vector2[] { new(0, -15), new(10, -3), new(0, 9), new(-10, -3) }, Vg.Col(120, 180, 250), L);
                v.Line(0, -15, 0, 9, L, 1);
                v.Line(-10, -3, 10, -3, L, 1);
                v.Curve(0, 9, 5, 13, -2, 16, L, 1.2f);
                break;
            case "toy_balloon":
            {
                var bob = MathF.Sin(time * 2) * 1.2f;
                v.Curve(0, 6 + bob, 3, 10, -1, 16, L, 1);
                v.Ellipse(0, -4 + bob, 10, 11, Vg.Col(252, 248, 242), L);
                v.Ellipse(-9, -9 + bob, 3, 5, Vg.Col(252, 248, 242), L, 1f);
                v.Ellipse(9, -9 + bob, 3, 5, Vg.Col(252, 248, 242), L, 1f);
                v.Circle(-3, -4 + bob, 1.2f, L);
                v.Circle(3, -4 + bob, 1.2f, L);
                v.Circle(0, -16 + bob, 2.8f, Vg.Col(230, 60, 80), L, 1f);
                break;
            }

            case "toy_wand":
                v.Line(-9, 14, 3, -4, Vg.Col(170, 120, 230), 2.6f);
                v.Circle(5, -7, 6, Vg.Col(230, 60, 80), L, 1.2f);
                v.Circle(3, -9, 1.8f, Vg.Col(255, 170, 180));
                for (var i = 0; i < 3; i++)
                {
                    var a = (time * 2) + (i * 2.1f);
                    v.Star(5 + (MathF.Cos(a) * 11), -7 + (MathF.Sin(a) * 9), 1.8f, Vg.Col(255, 240, 150), time);
                }

                break;
            case "toy_rocket":
                v.Poly(new Vector2[] { new(0, -16), new(6, -6), new(6, 8), new(-6, 8), new(-6, -6) }, Vg.Col(240, 240, 245), L);
                v.Tri(-6, 2, -11, 11, -6, 8, Vg.Col(230, 70, 80), L, 1f);
                v.Tri(6, 2, 11, 11, 6, 8, Vg.Col(230, 70, 80), L, 1f);
                v.Circle(0, -4, 3, Vg.Col(120, 190, 240), L, 1f);
                v.Ellipse(0, 12 + (MathF.Sin(time * 12) * 0.8f), 3, 4, Vg.Col(255, 170, 60));
                break;
            case "toy_duck":
                v.Ellipse(0, 4, 12, 8, Vg.Col(255, 220, 60), L);
                v.Circle(5, -6, 6.5f, Vg.Col(255, 220, 60), L);
                v.Ellipse(12, -5, 4, 2, Vg.Col(250, 140, 40), L, 1f);
                v.Circle(6, -8, 1.3f, L);
                break;
        }
    }

    private static void Steam(Vg v, float x, float y, float time)
    {
        for (var i = 0; i < 2; i++)
        {
            var f = ((time * 0.6f) + (i * 0.5f)) % 1;
            var col = Vg.Col(255, 255, 255, (int)(160 * (1 - f)));
            v.Curve(x + (i * 5) - 2, y - (f * 6), x + (i * 5) + 2, y - 4 - (f * 6), x + (i * 5) - 1, y - 8 - (f * 6), col, 1.4f);
        }
    }

    /// <summary>
    /// Mueble con origen abajo en el centro (en el suelo o, para los de pared, en su borde inferior).
    /// Tamaño típico: 60-110 unidades de alto.
    /// </summary>
    public static void Furniture(Vg v, string id, float time, bool icon = false)
    {
        if (Pet.FindCatalog.Parse(id) is { } found)
        {
            FoundFurniture(v, found, time);
            return;
        }

        var wood = Vg.Col(176, 118, 70);
        var woodD = Vg.Col(128, 82, 46);
        switch (id)
        {
            case "furn_bed":
                v.Rect(-48, -50, -40, 0, woodD, L);
                v.Rect(-44, -26, 46, -8, wood, L);
                v.Rect(-40, -34, 42, -24, Vg.Col(250, 250, 245), L, 1.2f);
                v.Ellipse(-28, -36, 11, 6, Vg.Col(255, 255, 255), L, 1.2f);
                v.Rect(-14, -36, 44, -24, Vg.Col(120, 160, 220), L, 1.2f);
                v.Rect(40, -34, 48, 0, woodD, L);
                break;
            case "furn_bed_straw":
                v.Ellipse(0, -8, 44, 9, Vg.Col(225, 195, 110), L);
                for (var i = 0; i < 9; i++)
                    v.Line(-38 + (i * 9), -12 + (i % 2 * 3), -30 + (i * 9), -4, Vg.Col(190, 150, 70), 1.2f);
                v.Ellipse(-26, -16, 12, 5, Vg.Col(235, 225, 200), L, 1.2f);
                v.Rect(-10, -18, 38, -11, Vg.Col(150, 120, 90), L, 1f);
                break;
            case "furn_bed_hammock":
                v.Line(-46, -60, -46, 0, woodD, 4);
                v.Line(46, -60, 46, 0, woodD, 4);
                v.Line(-46, -52, -34, -34, Vg.Col(200, 180, 140), 1.4f);
                v.Line(46, -52, 34, -34, Vg.Col(200, 180, 140), 1.4f);
                v.Curve(-36, -36, 0, -4, 36, -36, Vg.Col(230, 110, 90), 9);
                v.Curve(-36, -38, 0, -8, 36, -38, Vg.Col(250, 210, 90), 2.5f);
                v.Ellipse(-22, -28, 8, 4, Vg.Col(250, 245, 235), L, 1f);
                break;
            case "furn_bed_bunk":
                v.Rect(-46, -92, -40, 0, woodD, L);
                v.Rect(40, -92, 46, 0, woodD, L);
                v.Rect(-44, -22, 44, -8, wood, L);
                v.Rect(-40, -30, 40, -22, Vg.Col(250, 250, 245), L, 1f);
                v.Rect(-12, -31, 40, -22, Vg.Col(110, 170, 120), L, 1f);
                v.Rect(-44, -66, 44, -54, wood, L);
                v.Rect(-40, -74, 40, -66, Vg.Col(250, 250, 245), L, 1f);
                v.Rect(-12, -75, 40, -66, Vg.Col(220, 130, 90), L, 1f);
                v.Line(30, -54, 30, -22, woodD, 2.5f);
                v.Line(38, -54, 38, -22, woodD, 2.5f);
                for (var i = 0; i < 3; i++)
                    v.Line(30, -46 + (i * 9), 38, -46 + (i * 9), woodD, 2);
                break;
            case "furn_bed_cloud":
            {
                var bob = icon ? 0 : MathF.Sin(time * 1.5f) * 2;
                v.Ellipse(0, -10 + bob, 46, 12, Vg.Col(255, 255, 255), Vg.Col(170, 180, 210), 1.6f);
                v.Circle(-28, -20 + bob, 13, Vg.Col(255, 255, 255), Vg.Col(170, 180, 210), 1.6f);
                v.Circle(-6, -24 + bob, 15, Vg.Col(255, 255, 255), Vg.Col(170, 180, 210), 1.6f);
                v.Circle(20, -21 + bob, 13, Vg.Col(255, 255, 255), Vg.Col(170, 180, 210), 1.6f);
                v.Ellipse(0, -14 + bob, 40, 8, Vg.Col(255, 255, 255));
                v.Star(-34, -40 + bob, 3, Vg.Col(255, 230, 120), time);
                v.Star(30, -42 + bob, 2.4f, Vg.Col(255, 230, 120), time + 1);
                break;
            }

            case "furn_bed_canopy":
                v.Rect(-46, -96, -42, 0, woodD, L);
                v.Rect(42, -96, 46, 0, woodD, L);
                v.Rect(-48, -100, 48, -92, wood, L);
                v.Poly(new Vector2[] { new(-42, -92), new(-26, -92), new(-36, -40), new(-42, -36) }, Vg.Col(220, 120, 160, 200), L, 1f);
                v.Poly(new Vector2[] { new(42, -92), new(26, -92), new(36, -40), new(42, -36) }, Vg.Col(220, 120, 160, 200), L, 1f);
                v.Rect(-44, -26, 44, -8, wood, L);
                v.Rect(-40, -34, 42, -24, Vg.Col(255, 250, 250), L, 1.2f);
                v.Ellipse(-26, -36, 11, 6, Vg.Col(255, 255, 255), L, 1.2f);
                v.Rect(-12, -36, 42, -24, Vg.Col(200, 90, 140), L, 1.2f);
                v.Heart(14, -30, 3, Vg.Col(255, 210, 230));
                break;
            case "furn_bed_royal":
            {
                var gold = Vg.Col(240, 200, 80);
                v.Poly(new Vector2[] { new(-48, -70), new(-38, -78), new(-28, -70), new(-28, -10), new(-48, -10) }, Vg.Col(150, 40, 70), L);
                v.Star(-38, -62, 4, gold, time);
                v.Rect(-48, -26, 48, -6, Vg.Col(130, 35, 60), L);
                v.Rect(-48, -8, 48, -2, gold, L, 1f);
                v.Rect(-44, -36, 46, -24, Vg.Col(255, 250, 240), L, 1.2f);
                v.Ellipse(-30, -38, 11, 6, Vg.Col(255, 255, 255), L, 1.2f);
                v.Rect(-16, -38, 46, -24, Vg.Col(120, 60, 170), L, 1.2f);
                v.Line(-16, -31, 46, -31, gold, 1.4f);
                v.Rect(42, -40, 48, 0, Vg.Col(150, 40, 70), L);
                v.Circle(45, -42, 3.5f, gold, L, 1f);
                break;
            }

            case "furn_sofa_bench":
                v.Rect(-36, -20, 36, -12, wood, L);
                v.Line(-30, -12, -32, 0, woodD, 3);
                v.Line(30, -12, 32, 0, woodD, 3);
                v.Rect(-34, -26, 34, -19, Vg.Col(120, 170, 200), L, 1.2f);
                v.Line(-10, -26, -10, -19, L, 0.8f);
                v.Line(12, -26, 12, -19, L, 0.8f);
                break;
            case "furn_sofa_armchair":
                v.Rect(-22, -46, 22, -18, Vg.Col(170, 90, 60), L);
                v.Rect(-28, -30, -18, -4, Vg.Col(150, 75, 50), L);
                v.Rect(18, -30, 28, -4, Vg.Col(150, 75, 50), L);
                v.Rect(-18, -20, 18, -8, Vg.Col(190, 110, 75), L, 1.2f);
                v.Line(-22, -4, -24, 0, woodD, 2.5f);
                v.Line(22, -4, 24, 0, woodD, 2.5f);
                v.Rect(-8, -40, 8, -28, Vg.Col(240, 220, 160), L, 1f);
                break;
            case "furn_sofa_chester":
            {
                var leather = Vg.Col(120, 60, 40);
                v.Rect(-40, -38, 40, -18, leather, L);
                for (var i = 0; i < 4; i++)
                    v.Circle(-27 + (i * 18), -29, 1.4f, Vg.Col(70, 35, 20));
                v.Ellipse(-40, -22, 7, 14, Vg.Col(105, 50, 32), L);
                v.Ellipse(40, -22, 7, 14, Vg.Col(105, 50, 32), L);
                v.Rect(-34, -20, 34, -6, Vg.Col(140, 72, 48), L, 1.2f);
                v.Line(0, -20, 0, -6, L, 0.8f);
                v.Circle(-34, -2, 2.5f, Vg.Col(220, 180, 90), L, 0.8f);
                v.Circle(34, -2, 2.5f, Vg.Col(220, 180, 90), L, 0.8f);
                break;
            }

            case "furn_sofa_corner":
            {
                var fabric = Vg.Col(110, 140, 110);
                v.Rect(-46, -40, 30, -20, fabric, L);
                v.Rect(24, -40, 46, -6, Vg.Col(95, 125, 95), L);
                v.Rect(-48, -24, -40, -4, Vg.Col(95, 125, 95), L);
                v.Rect(-40, -20, 24, -6, Vg.Col(130, 160, 125), L, 1.2f);
                v.Line(-18, -20, -18, -6, L, 0.8f);
                v.Line(4, -20, 4, -6, L, 0.8f);
                v.Rect(-34, -36, -20, -24, Vg.Col(240, 200, 120), L, 1f);
                v.Rect(30, -36, 42, -24, Vg.Col(230, 130, 110), L, 1f);
                break;
            }

            case "furn_sofa_chaise":
            {
                var velvet = Vg.Col(140, 60, 150);
                v.Curve(-44, -14, -44, -52, -20, -40, velvet, 10);
                v.Rect(-40, -22, 40, -8, velvet, L);
                v.Curve(-42, -18, -42, -50, -22, -40, L, 1.4f);
                v.Rect(-36, -26, 38, -20, Vg.Col(170, 90, 180), L, 1f);
                v.Line(-36, -8, -38, 0, Vg.Col(220, 180, 90), 2.5f);
                v.Line(36, -8, 38, 0, Vg.Col(220, 180, 90), 2.5f);
                v.Ellipse(24, -28, 8, 4, Vg.Col(240, 200, 120), L, 1f);
                break;
            }

            case "furn_sofa_cloud":
            {
                var bob = icon ? 0 : MathF.Sin(time * 1.8f) * 1.5f;
                var c = Vg.Col(245, 240, 255);
                var line = Vg.Col(170, 160, 210);
                v.Circle(-30, -28 + bob, 13, c, line, 1.5f);
                v.Circle(-8, -34 + bob, 15, c, line, 1.5f);
                v.Circle(16, -33 + bob, 14, c, line, 1.5f);
                v.Circle(34, -24 + bob, 11, c, line, 1.5f);
                v.Ellipse(0, -14 + bob, 44, 10, c, line, 1.5f);
                v.Ellipse(0, -18 + bob, 40, 8, c);
                v.Circle(-34, -14 + bob, 4, Vg.Col(230, 70, 80), L, 1f);
                v.Line(-34, -18 + bob, -30, -26 + bob, L, 1f);
                break;
            }

            case "furn_bookshelf":
                v.Rect(-30, -100, 30, 0, wood, L);
                for (var s = 0; s < 3; s++)
                {
                    var y = -96 + (s * 32);
                    v.Rect(-26, y, 26, y + 28, woodD);
                    for (var b = 0; b < 6; b++)
                    {
                        var c = Vg.Hsv((b * 0.17f) + (s * 0.3f), 0.5f, 0.85f);
                        var h = 20 + ((b * 7 + s * 3) % 7);
                        v.Rect(-24 + (b * 8), y + 28 - h, -18 + (b * 8), y + 28, c, L, 0.8f);
                    }
                }

                break;
            case "furn_fireplace":
            {
                var brick = Vg.Col(180, 90, 70);
                v.Rect(-38, -70, 38, 0, brick, L);
                v.Rect(-42, -76, 42, -68, Vg.Col(120, 80, 60), L);
                v.Rect(-24, -46, 24, 0, Vg.Col(40, 30, 30), L);
                var flick = MathF.Sin(time * 9) * 2;
                v.Tri(-14, 0, 0, 0, -7, -22 - flick, Vg.Col(250, 140, 40));
                v.Tri(-4, 0, 14, 0, 6, -28 + flick, Vg.Col(250, 110, 40));
                v.Tri(-6, 0, 6, 0, 0, -16 - flick, Vg.Col(255, 220, 90));
                break;
            }

            case "furn_orchestrion":
            {
                v.Rect(-30, -64, 30, 0, Vg.Col(140, 70, 60), L);
                v.Ellipse(0, -64, 30, 10, Vg.Col(170, 90, 70), L);
                v.Circle(0, -34, 16, Vg.Col(240, 210, 120), L);
                v.Circle(0, -34, 5, Vg.Col(140, 70, 60));
                v.Line(0, -34, MathF.Cos(time * 2) * 14, -34 + (MathF.Sin(time * 2) * 14), L, 1.4f);
                if (!icon)
                {
                    var f = (time * 0.4f) % 1;
                    PaissaPainter.NoteAt(v, 14 + (f * 10), -80 - (f * 26), Vg.Col(120, 80, 160, (int)(255 * (1 - f))), 18);
                }

                break;
            }

            case "furn_toybox":
                v.Rect(-30, -38, 30, 0, Vg.Col(230, 160, 70), L);
                v.Rect(-32, -44, 32, -36, Vg.Col(200, 120, 50), L);
                v.Circle(-12, -50, 8, Vg.Col(240, 90, 80), L);
                v.Star(12, -52, 8, Vg.Col(255, 220, 80), time * 0.5f);
                v.Star(0, -20, 7, Vg.Col(255, 240, 200));
                break;
            case "furn_bathtub":
                v.Ellipse(0, -24, 40, 10, Vg.Col(240, 245, 250), L);
                v.Poly(new Vector2[] { new(-40, -24), new(40, -24), new(32, -4), new(-32, -4) }, Vg.Col(240, 245, 250), L);
                v.Ellipse(0, -25, 34, 6, Vg.Col(170, 220, 250));
                v.Circle(-16, -30, 5, Vg.Col(255, 255, 255, 220));
                v.Circle(-8, -33, 4, Vg.Col(255, 255, 255, 220));
                v.Line(-28, -4, -30, 0, L, 3);
                v.Line(28, -4, 30, 0, L, 3);
                break;
            case "furn_plant":
            {
                v.Poly(new Vector2[] { new(-14, -24), new(14, -24), new(10, 0), new(-10, 0) }, Vg.Col(200, 110, 70), L);
                var sway = MathF.Sin(time * 1.3f) * 2;
                v.Ellipse(-8 + sway, -40, 6, 16, Vg.Col(90, 170, 80), L, 1.2f);
                v.Ellipse(8 + sway, -42, 6, 16, Vg.Col(70, 150, 70), L, 1.2f);
                v.Ellipse(sway, -50, 6, 18, Vg.Col(100, 185, 90), L, 1.2f);
                break;
            }

            case "furn_lamp":
                v.Rect(-3, -70, 3, 0, Vg.Col(90, 80, 70));
                v.Ellipse(0, 0, 14, 4, Vg.Col(90, 80, 70));
                v.Poly(new Vector2[] { new(-10, -96), new(10, -96), new(20, -70), new(-20, -70) }, Vg.Col(250, 225, 150), L);
                if (!icon)
                {
                    v.Circle(0, -70, 30, Vg.Col(255, 240, 180, 40));
                    ScenePainter.AddLight(v.P(0, -82), 9 * v.Scale, Vg.Col(255, 225, 150));
                }
                break;
            case "furn_window":
            {
                // El cielo de la ventana sigue la hora: día azul, atardecer naranja y noche con luna y estrellas.
                var (day, dusk) = ScenePainter.LightAt(ScenePainter.Hour);
                var night = 1 - day;
                var sky = Vg.Mix(Vg.Mix(Vg.Col(22, 28, 68), Vg.Col(150, 205, 245), day), Vg.Col(250, 150, 105), dusk * 0.75f);
                var skyLow = Vg.Mix(Vg.Mix(Vg.Col(40, 46, 100), Vg.Col(200, 230, 250), day), Vg.Col(255, 205, 140), dusk * 0.8f);
                v.Rect(-34, -66, 34, 0, sky, L, 2);
                v.Rect(-32, -22, 32, -2, Vg.WithAlpha(skyLow, 0.8f));
                if (night > 0.35f)
                {
                    var a = Math.Clamp((night - 0.35f) * 1.6f, 0, 1);
                    for (var i = 0; i < 7; i++)
                    {
                        var tw = 0.5f + (0.5f * MathF.Sin((time * 2) + (i * 1.7f)));
                        v.Circle(-28 + (i * 9.3f % 56), -60 + (i * 13 % 34), 0.9f + (tw * 0.5f), Vg.Col(255, 250, 220, (int)(a * (130 + (120 * tw)))));
                    }

                    v.Circle(18, -50, 7, Vg.Col(250, 245, 215, (int)(a * 255)));
                    v.Circle(21, -53, 6, Vg.Mix(sky, Vg.Col(250, 245, 215), 0.15f * (1 - a)));
                }
                else if (dusk > 0.3f)
                {
                    v.Circle(-14, -10, 9, Vg.Col(255, 150, 80, (int)(dusk * 230)));
                }
                else
                {
                    v.Circle(20, -52, 6, Vg.Col(255, 236, 140, (int)(day * 230)));
                }

                var cloud = (time * 4) % 90;
                v.Ellipse(-40 + cloud, -46, 10, 5, Vg.WithAlpha(Vg.Mix(Vg.Col(90, 96, 140), Vg.Col(255, 255, 255), day), 0.85f));
                v.Line(0, -66, 0, 0, wood, 4);
                v.Line(-34, -33, 34, -33, wood, 4);
                v.Rect(-38, -70, 38, -66, wood, L, 1.2f);
                v.Rect(-38, 0, 38, 5, wood, L, 1.2f);
                break;
            }

            case "furn_painting":
                v.Rect(-30, -50, 30, 0, Vg.Col(200, 160, 60), L, 2);
                v.Rect(-25, -45, 25, -5, Vg.Col(170, 215, 240));
                v.Tri(-25, -5, -5, -30, 15, -5, Vg.Col(110, 170, 100));
                v.Tri(0, -5, 14, -22, 25, -5, Vg.Col(90, 150, 90));
                v.Circle(14, -35, 5, Vg.Col(255, 220, 90));
                break;
            case "furn_clock":
            {
                v.Circle(0, -24, 22, Vg.Col(240, 230, 210), L, 2.2f);
                var now = Game.GameClock.RealNow;
                var ha = ((now.Hour % 12) + (now.Minute / 60f)) / 12f * MathF.Tau;
                var ma = now.Minute / 60f * MathF.Tau;
                v.Line(0, -24, MathF.Sin(ha) * 10, -24 - (MathF.Cos(ha) * 10), L, 2.4f);
                v.Line(0, -24, MathF.Sin(ma) * 16, -24 - (MathF.Cos(ma) * 16), L, 1.6f);
                v.Circle(0, -24, 2, L);
                break;
            }

            case "furn_shelf":
                v.Rect(-40, -6, 40, 0, wood, L);
                v.Tri(-34, -6, -34, 6, -26, -6, woodD);
                v.Tri(34, -6, 34, 6, 26, -6, woodD);
                for (var i = 0; i < 3; i++)
                {
                    var x = -22 + (i * 22);
                    var col = i == 0 ? Vg.Col(200, 120, 70) : i == 1 ? Vg.Col(250, 205, 70) : Vg.Col(200, 210, 225);
                    v.Rect(x - 4, -10, x + 4, -6, col, L, 1f);
                    v.Rect(x - 1.5f, -16, x + 1.5f, -10, col);
                    v.Poly(new Vector2[] { new(x - 8, -28), new(x + 8, -28), new(x + 5, -16), new(x - 5, -16) }, col, L, 1.2f);
                }

                break;
            case "furn_rug_red":
                v.Ellipse(0, 0, 70, 13, Vg.Col(200, 70, 70), Vg.Col(150, 40, 40), 1.4f);
                v.Ellipse(0, 0, 56, 9, 0, Vg.Col(250, 210, 120), 1.6f);
                break;
            case "furn_rug_blue":
                v.Ellipse(0, 0, 70, 13, Vg.Col(80, 120, 200), Vg.Col(50, 80, 150), 1.4f);
                v.Ellipse(0, 0, 56, 9, 0, Vg.Col(240, 240, 250), 1.6f);
                break;
            case "furn_wardrobe":
                v.Rect(-30, -96, 30, 0, wood, L);
                v.Rect(-34, -100, 34, -94, woodD, L);
                v.Line(0, -92, 0, -4, woodD, 1.6f);
                v.Rect(-26, -88, -3, -8, Vg.Lighten(wood, 0.08f), L, 1);
                v.Rect(3, -88, 26, -8, Vg.Lighten(wood, 0.08f), L, 1);
                v.Circle(-6, -48, 2, Vg.Col(240, 200, 90));
                v.Circle(6, -48, 2, Vg.Col(240, 200, 90));
                break;
            case "furn_aquarium":
            {
                v.Rect(-38, -26, 38, 0, woodD, L);
                v.Rect(-36, -76, 36, -26, Vg.Col(120, 190, 230, 200), L, 1.6f);
                v.Rect(-36, -76, 36, -70, Vg.Col(170, 220, 245, 160));
                for (var i = 0; i < 3; i++)
                    v.Curve(-26 + (i * 22), -26, -30 + (i * 22) + (MathF.Sin(time + i) * 3), -40, -24 + (i * 22), -52, Vg.Col(70, 160, 90), 2.4f);
                for (var i = 0; i < 2; i++)
                {
                    var fx = MathF.Sin((time * 0.8f) + (i * 2.4f)) * 24;
                    var fy = -48 + (i * 12) + (MathF.Sin(time * 1.7f + i) * 3);
                    var dir = MathF.Cos((time * 0.8f) + (i * 2.4f)) > 0 ? 1 : -1;
                    var col = i == 0 ? Vg.Col(250, 150, 60) : Vg.Col(240, 220, 80);
                    v.Ellipse(fx, fy, 6, 3.5f, col, L, 0.8f);
                    v.Tri(fx - (dir * 5), fy, fx - (dir * 10), fy - 4, fx - (dir * 10), fy + 4, col);
                }

                if (!icon)
                {
                    var b = (time * 0.7f) % 1;
                    v.Circle(14, -30 - (b * 40), 1.6f, Vg.Col(240, 250, 255, (int)(200 * (1 - b))));
                }

                break;
            }

            case "furn_piano":
                v.Rect(-44, -70, 44, -22, Vg.Col(45, 35, 40), L);
                v.Rect(-44, -26, 44, -18, Vg.Col(60, 50, 55), L);
                for (var k = 0; k < 11; k++)
                    v.Rect(-40 + (k * 7.4f), -26, -34 + (k * 7.4f), -20, Vg.Col(250, 250, 245), Vg.Col(120, 120, 120), 0.6f);
                v.Line(-38, -18, -38, 0, Vg.Col(45, 35, 40), 3);
                v.Line(38, -18, 38, 0, Vg.Col(45, 35, 40), 3);
                v.Rect(-14, -64, 14, -48, Vg.Col(245, 240, 225), L, 1);
                if (!icon)
                {
                    var f = (time * 0.5f) % 1;
                    PaissaPainter.NoteAt(v, 20 + (f * 8), -84 - (f * 20), Vg.Col(120, 80, 160, (int)(255 * (1 - f))), 16, twin: true);
                }

                break;
            case "furn_cactus":
                v.Poly(new Vector2[] { new(-12, -18), new(12, -18), new(9, 0), new(-9, 0) }, Vg.Col(210, 130, 80), L);
                v.Rect(-6, -54, 6, -18, Vg.Col(90, 160, 90), L, 1.2f);
                v.Ellipse(0, -54, 6, 4, Vg.Col(90, 160, 90), L, 1.2f);
                v.Rect(-16, -40, -6, -34, Vg.Col(90, 160, 90));
                v.Rect(-16, -48, -11, -34, Vg.Col(90, 160, 90), L, 1);
                v.Circle(0, -58, 3.4f, Vg.Col(250, 120, 170));
                break;
            case "furn_globe":
            {
                v.Line(0, 0, 0, -18, woodD, 3);
                v.Ellipse(0, 0, 12, 3, woodD);
                v.Circle(0, -38, 18, Vg.Col(90, 150, 220), L, 1.4f);
                var spin = (time * 0.4f) % 1;
                v.Ellipse(-14 + (spin * 28), -42, 6, 8, Vg.Col(110, 180, 100));
                v.Ellipse(-6 + ((spin + 0.5f) % 1 * 24), -32, 5, 4, Vg.Col(110, 180, 100));
                v.Arc(0, -38, 22, 22, MathF.PI * 0.6f, MathF.PI * 1.4f, Vg.Col(200, 160, 80), 2);
                break;
            }

            case "furn_crystal":
            {
                v.Rect(-14, -12, 14, 0, Vg.Col(150, 140, 160), L);
                var bob = MathF.Sin(time * 1.5f) * 3;
                v.Poly(new Vector2[] { new(0, -70 + bob), new(12, -46 + bob), new(0, -22 + bob), new(-12, -46 + bob) }, Vg.Col(120, 210, 250, 230), Vg.Col(60, 120, 200), 1.6f);
                v.Line(-4, -58 + bob, -7, -46 + bob, Vg.Col(255, 255, 255, 190), 1.2f);
                if (!icon)
                    ScenePainter.AddLight(v.P(0, -46 + bob), 8 * v.Scale, Vg.Col(140, 210, 255));
                break;
            }

            case "furn_mirror":
                v.Ellipse(0, -30, 22, 30, Vg.Col(200, 160, 70), L, 2);
                v.Ellipse(0, -30, 17, 25, Vg.Col(200, 225, 240));
                v.Line(-8, -44, 4, -52, Vg.Col(255, 255, 255, 200), 2);
                v.Line(-10, -36, 0, -42, Vg.Col(255, 255, 255, 150), 1.4f);
                break;
            case "furn_map":
                v.Rect(-34, -46, 34, 0, Vg.Col(235, 215, 170), Vg.Col(150, 120, 80), 1.4f);
                v.Ellipse(-14, -26, 12, 9, Vg.Col(150, 190, 120));
                v.Ellipse(12, -18, 10, 7, Vg.Col(150, 190, 120));
                v.Ellipse(16, -34, 7, 5, Vg.Col(150, 190, 120));
                v.Line(-14, -26, 12, -18, Vg.Col(200, 60, 60), 1.2f);
                v.Line(12, -18, 16, -34, Vg.Col(200, 60, 60), 1.2f);
                v.Text(6, -30, "x", Vg.Col(200, 60, 60), 12);
                v.Circle(-30, -42, 2, Vg.Col(200, 60, 60));
                v.Circle(30, -42, 2, Vg.Col(200, 60, 60));
                break;
            case "furn_poster":
                v.Rect(-24, -60, 24, 0, Vg.Col(250, 240, 230), L, 1.4f);
                v.Rect(-20, -56, 20, -14, Vg.Col(250, 200, 220));
                v.Circle(0, -36, 11, Vg.Col(252, 248, 242), L, 1.2f);
                v.Circle(-4, -37, 1.4f, L);
                v.Circle(4, -37, 1.4f, L);
                v.Ellipse(0, -32, 2.4f, 1.6f, Vg.Col(225, 90, 100));
                v.Line(0, -47, 0, -52, L, 1.2f);
                v.Circle(0, -54, 3, Vg.Col(225, 70, 80));
                v.Text(-15, -12, "KUPO!", Vg.Col(200, 70, 110), 10);
                break;
            case "furn_plantshelf":
                v.Rect(-40, -6, 40, 0, wood, L);
                for (var i = 0; i < 3; i++)
                {
                    var x = -24 + (i * 24);
                    v.Poly(new Vector2[] { new(x - 7, -18), new(x + 7, -18), new(x + 5, -6), new(x - 5, -6) }, Vg.Col(200, 120, 80), L, 1);
                    var sway = MathF.Sin((time * 1.2f) + i) * 1.5f;
                    v.Curve(x - 3, -18, x - 10 + sway, -14, x - 12 + sway, -2, Vg.Col(90, 170, 80), 2.6f);
                    v.Ellipse(x + 2 + sway, -24, 5, 7, Vg.Col(100, 180, 90), L, 0.8f);
                }

                break;
            case "furn_trophy":
                v.Rect(-24, -8, 24, 0, woodD, L);
                v.Ellipse(0, -30, 22, 16, Vg.Col(120, 170, 220), L, 1.4f);
                v.Tri(18, -30, 30, -40, 30, -20, Vg.Col(120, 170, 220), L, 1.2f);
                v.Circle(-10, -34, 2.4f, L);
                v.Arc(-2, -24, 6, 3, 0, MathF.PI, L, 1.2f);
                v.Line(0, -14, 0, -8, woodD, 3);
                break;
            case "furn_rug_round":
                v.Ellipse(0, 0, 54, 14, Vg.Col(120, 180, 140), Vg.Col(80, 130, 100), 1.4f);
                v.Ellipse(0, 0, 40, 10, 0, Vg.Col(240, 230, 200), 1.4f);
                v.Ellipse(0, 0, 24, 6, 0, Vg.Col(240, 230, 200), 1.2f);
                break;
            case "furn_rug_star":
                v.Ellipse(0, 0, 66, 13, Vg.Col(60, 50, 110), Vg.Col(40, 30, 80), 1.4f);
                for (var i = 0; i < 7; i++)
                    v.Star(-48 + (i * 16), ((i % 2) * 6) - 3, 3.2f, Vg.Col(255, 230, 120), (time * 0.4f) + i);
                break;
            case "furn_beanbag":
                v.Ellipse(0, -12, 36, 16, Vg.Col(240, 180, 80), L, 1.4f);
                v.Ellipse(-6, -20, 22, 9, Vg.Col(250, 200, 110));
                v.Curve(-20, -10, 0, -4, 20, -10, Vg.Darken(Vg.Col(240, 180, 80), 0.2f), 1.2f);
                break;
            case "furn_chandelier":
            {
                v.Line(0, 0, 0, 30, Vg.Col(90, 80, 70), 2);
                v.Ellipse(0, 36, 30, 7, Vg.Col(230, 190, 80), L, 1.4f);
                for (var i = -2; i <= 2; i++)
                {
                    var x = i * 13f;
                    v.Rect(x - 2, 24, x + 2, 32, Vg.Col(250, 245, 230));
                    var flick = MathF.Sin((time * 8) + i) * 1;
                    v.Ellipse(x, 21 - flick, 2, 3.5f, Vg.Col(255, 200, 90));
                    if (!icon)
                        ScenePainter.AddLight(v.P(x, 21), 3.5f * v.Scale, Vg.Col(255, 210, 130));
                }

                for (var i = -1; i <= 1; i++)
                    v.Poly(new Vector2[] { new(i * 18, 42), new((i * 18) + 3, 47), new(i * 18, 53), new((i * 18) - 3, 47) }, Vg.Col(200, 230, 255, 220));
                break;
            }

            case "furn_garland":
                for (var i = 0; i < 9; i++)
                {
                    var x = -120 + (i * 30);
                    var y = 12 + (MathF.Sin(i * MathF.PI / 8) * 10);
                    if (i > 0)
                        v.Curve(x - 30, 12 + (MathF.Sin((i - 1) * MathF.PI / 8) * 10), x - 15, y + 8, x, y, Vg.Col(120, 90, 70), 1.2f);
                    var col = Vg.Hsv(i * 0.13f % 1, 0.5f, 0.95f);
                    v.Tri(x - 7, y, x + 7, y, x, y + 14, col, L, 0.8f);
                }

                break;
            case "furn_mobile":
            {
                v.Line(0, 0, 0, 20, Vg.Col(120, 100, 80), 1.2f);
                var spin = time * 0.8f;
                v.Line(-26 * MathF.Cos(spin), 20, 26 * MathF.Cos(spin), 20, Vg.Col(150, 110, 70), 2);
                for (var i = 0; i < 3; i++)
                {
                    var x = (i - 1) * 26 * MathF.Cos(spin);
                    var len = 14 + (i * 4);
                    v.Line(x, 20, x, 20 + len, Vg.Col(120, 100, 80), 1);
                    if (i == 1)
                    {
                        v.Circle(x, 26 + len, 6, Vg.Col(252, 248, 242), L, 1);
                        v.Circle(x, 17 + len, 2.4f, Vg.Col(225, 70, 80));
                    }
                    else
                    {
                        v.Star(x, 26 + len, 5, i == 0 ? Vg.Col(255, 220, 90) : Vg.Col(180, 200, 255), spin);
                    }
                }

                break;
            }

            case "furn_paperlanterns":
                for (var i = -2; i <= 2; i++)
                {
                    var x = i * 34f;
                    var len = 18 + (Math.Abs(i) * 6);
                    var sway = MathF.Sin((time * 1.3f) + i) * 2;
                    v.Line(x, 0, x + sway, len, Vg.Col(80, 70, 60), 1);
                    var col = i % 2 == 0 ? Vg.Col(240, 90, 70) : Vg.Col(250, 200, 90);
                    v.Ellipse(x + sway, len + 9, 8, 10, col, L, 1);
                    v.Line(x + sway - 8, len + 9, x + sway + 8, len + 9, Vg.Darken(col, 0.2f), 0.8f);
                    if (!icon)
                        ScenePainter.AddLight(v.P(x + sway, len + 9), 4 * v.Scale, Vg.Lighten(col, 0.3f));
                }

                break;
            case "furn_teatable":
                v.Ellipse(0, -26, 26, 6, wood, L, 1.4f);
                v.Line(-16, -24, -18, 0, woodD, 3);
                v.Line(16, -24, 18, 0, woodD, 3);
                v.Ellipse(-6, -32, 7, 4, Vg.Col(250, 250, 250), L, 1);
                v.Rect(-11, -38, -1, -32, Vg.Col(250, 250, 250), L, 1);
                v.Line(-1, -36, 4, -38, L, 1.2f);
                v.Ellipse(10, -29, 5, 2, Vg.Col(250, 250, 250), L, 0.8f);
                if (!icon)
                {
                    var s = (time * 0.8f) % 1;
                    v.Curve(-6, -40 - (s * 10), -9, -44 - (s * 10), -6, -48 - (s * 10), Vg.Col(255, 255, 255, (int)(150 * (1 - s))), 1.2f);
                }

                break;
            case "furn_primal":
            {
                v.Rect(-16, -14, 16, 0, Vg.Col(130, 125, 140), L, 1.2f);
                v.Rect(-12, -20, 12, -14, Vg.Col(150, 145, 160), L, 1);
                v.Ellipse(0, -40, 11, 18, Vg.Col(160, 70, 50), L, 1.4f);
                v.Circle(0, -60, 8, Vg.Col(170, 80, 55), L, 1.2f);
                v.Tri(-6, -64, -14, -78, -2, -66, Vg.Col(240, 190, 80), L, 1);
                v.Tri(6, -64, 14, -78, 2, -66, Vg.Col(240, 190, 80), L, 1);
                var glow = 0.6f + (0.4f * MathF.Sin(time * 2));
                v.Circle(-3, -61, 1.4f, Vg.Col(255, 200, 80, (int)(255 * glow)));
                v.Circle(3, -61, 1.4f, Vg.Col(255, 200, 80, (int)(255 * glow)));
                if (!icon)
                    ScenePainter.AddLight(v.P(0, -60), 5 * v.Scale, Vg.Col(255, 150, 70));
                break;
            }

            case "furn_roulette":
            {
                var spin = icon ? 0 : time * 0.5f;
                v.Circle(0, -30, 26, Vg.Col(120, 80, 50), L, 1.6f);
                for (var i = 0; i < 8; i++)
                {
                    var a0 = spin + (i * MathF.Tau / 8);
                    var a1 = a0 + (MathF.Tau / 8);
                    var col = i % 2 == 0 ? Vg.Col(230, 70, 80) : Vg.Col(250, 240, 225);
                    v.Poly(new Vector2[] { new(0, -30), new(MathF.Cos(a0) * 22, -30 + (MathF.Sin(a0) * 22)), new(MathF.Cos((a0 + a1) / 2) * 22, -30 + (MathF.Sin((a0 + a1) / 2) * 22)), new(MathF.Cos(a1) * 22, -30 + (MathF.Sin(a1) * 22)) }, col);
                }

                v.Circle(0, -30, 4, Vg.Col(240, 200, 80), L, 1);
                v.Tri(-4, -58, 4, -58, 0, -50, Vg.Col(240, 200, 80), L, 1);
                break;
            }

            case "furn_banner":
            {
                var wave = icon ? 0 : MathF.Sin(time * 1.6f) * 2;
                v.Line(-22, -64, 22, -64, woodD, 3);
                v.Poly(new Vector2[] { new(-18, -64), new(18, -64), new(18 + wave, -14), new(0, -4), new(-18 + wave, -14) }, Vg.Col(60, 70, 150), L, 1.3f);
                v.Rect(-18, -60, 18, -56, Vg.Col(240, 200, 80));
                v.Star(wave * 0.5f, -36, 8, Vg.Col(240, 200, 80), 0);
                break;
            }

            case "furn_calendar":
                v.Rect(-22, -54, 22, 0, Vg.Col(252, 248, 240), L, 1.4f);
                v.Rect(-22, -54, 22, -42, Vg.Col(220, 70, 80), L, 1.2f);
                v.Circle(0, -58, 3, Vg.Col(225, 70, 80));
                v.Line(0, -55, 0, -54, L, 1);
                for (var r = 0; r < 4; r++)
                {
                    for (var c = 0; c < 5; c++)
                    {
                        var done = (r * 5) + c < 11;
                        v.Rect(-18 + (c * 7.5f), -38 + (r * 9), -13 + (c * 7.5f), -33 + (r * 9), done ? Vg.Col(120, 190, 120) : Vg.Col(225, 220, 210));
                    }
                }

                break;
            // ---- Muebles únicos de aventura ----
            case "furn_adv_flowerpot":
            {
                // Maceta de barro con flores silvestres de la pradera.
                v.Poly(new Vector2[] { new(-16, -22), new(16, -22), new(12, 0), new(-12, 0) }, Vg.Col(190, 120, 80), L);
                v.Rect(-18, -27, 18, -21, Vg.Col(170, 105, 70), L, 1);
                var sway = MathF.Sin(time * 1.5f) * 1.5f;
                var cols = new[] { Vg.Col(250, 120, 150), Vg.Col(250, 215, 90), Vg.Col(160, 140, 240), Vg.Col(255, 255, 255) };
                for (var i = 0; i < 4; i++)
                {
                    var x = -12 + (i * 8) + sway;
                    var y = -44 - ((i % 2) * 8);
                    v.Line(-12 + (i * 8), -27, x, y, Vg.Col(80, 150, 70), 1.6f);
                    for (var k = 0; k < 5; k++)
                    {
                        var a = k / 5f * MathF.Tau;
                        v.Circle(x + (MathF.Cos(a) * 3.5f), y + (MathF.Sin(a) * 3.5f), 2.6f, cols[i]);
                    }

                    v.Circle(x, y, 1.8f, Vg.Col(240, 180, 60));
                }

                break;
            }

            case "furn_adv_lantern":
            {
                // Farol del bosque con luciérnagas dentro.
                var sway = MathF.Sin(time * 1.1f) * 2;
                v.Line(0, 0, sway, 20, Vg.Col(80, 70, 60), 1.2f);
                v.Rect(sway - 10, 20, sway + 10, 46, Vg.Col(255, 240, 170, 90), Vg.Col(90, 70, 50), 1.6f);
                v.Tri(sway - 13, 20, sway + 13, 20, sway, 12, Vg.Col(110, 85, 55), L, 1);
                v.Rect(sway - 12, 46, sway + 12, 50, Vg.Col(110, 85, 55), L, 1);
                for (var i = 0; i < 4; i++)
                {
                    var t = (time * 1.7f) + (i * 1.9f);
                    var fx = sway + (MathF.Sin(t) * 6);
                    var fy = 33 + (MathF.Cos(t * 1.3f) * 8);
                    v.Circle(fx, fy, 1.6f, Vg.Col(220, 255, 120, (int)(150 + (100 * MathF.Abs(MathF.Sin(t * 2))))));
                }

                if (!icon)
                    ScenePainter.AddLight(v.P(sway, 33), 6 * v.Scale, Vg.Col(220, 255, 140));
                break;
            }

            case "furn_adv_shell":
            {
                // Caracola gigante de la costa, con una perla.
                v.Ellipse(0, -2, 30, 5, Vg.Col(0, 0, 0, 40));
                v.Poly(new Vector2[] { new(-30, -4), new(-20, -30), new(0, -40), new(20, -30), new(30, -4) }, Vg.Col(250, 205, 200), L, 1.4f);
                for (var i = -2; i <= 2; i++)
                    v.Line(0, -4, i * 12, -32 + (Math.Abs(i) * 6), Vg.Col(220, 150, 150), 1.2f);
                v.Circle(0, -8, 5, Vg.Col(250, 250, 255), L, 1);
                v.Circle(-1.5f, -9.5f, 1.4f, Vg.Col(255, 255, 255));
                break;
            }

            case "furn_adv_geode":
            {
                // Geoda de la cueva: brilla y cura un poco.
                v.Ellipse(0, -16, 22, 17, Vg.Col(120, 105, 120), L, 1.6f);
                v.Ellipse(0, -16, 16, 12, Vg.Col(70, 50, 100));
                var glow = 0.6f + (0.4f * MathF.Sin(time * 2));
                for (var i = 0; i < 6; i++)
                {
                    var a = i / 6f * MathF.Tau;
                    var x = MathF.Cos(a) * 8;
                    var y = -16 + (MathF.Sin(a) * 6);
                    v.Tri(x - 3, y + 3, x + 3, y + 3, x * 0.4f, y - 4, Vg.Col(180, 140, 250, (int)(160 + (90 * glow))));
                }

                v.Star(0, -16, 4, Vg.Col(240, 220, 255), time);
                if (!icon)
                    ScenePainter.AddLight(v.P(0, -16), 6 * v.Scale * glow, Vg.Col(190, 150, 255));
                break;
            }

            case "furn_adv_statue":
            {
                // Estatua de un moogle antiguo de las ruinas.
                var stone = Vg.Col(190, 185, 170);
                var dark = Vg.Col(140, 135, 120);
                v.Rect(-20, -12, 20, 0, dark, L, 1.4f);
                v.Ellipse(0, -30, 13, 16, stone, L, 1.4f);
                v.Ellipse(0, -56, 17, 14, stone, L, 1.4f);
                v.Tri(-14, -36, -26, -28, -14, -26, dark, L, 1);
                v.Tri(14, -36, 26, -28, 14, -26, dark, L, 1);
                v.Line(0, -70, 0, -80, L, 1.4f);
                v.Circle(0, -83, 4, dark, L, 1);
                v.Line(-7, -58, -3, -58, L, 1.4f);
                v.Line(3, -58, 7, -58, L, 1.4f);
                v.Line(-12, -50, -4, -64, Vg.Col(120, 160, 90, 160), 1);
                v.Circle(10, -4, 3, Vg.Col(110, 160, 90, 180));
                break;
            }

            case "furn_adv_banner":
            {
                // Estandarte de la cumbre de la montaña.
                v.Line(-24, -58, 24, -58, woodD, 3);
                var wave = MathF.Sin(time * 1.6f) * 2;
                v.Poly(new Vector2[] { new(-20, -58), new(20, -58), new(20 + wave, -8), new(0, -16), new(-20 + wave, -8) }, Vg.Col(70, 110, 190), L, 1.4f);
                v.Rect(-20, -54, 20, -50, Vg.Col(240, 210, 90));
                v.Tri(-10, -24, 10, -24, 0, -44, Vg.Col(250, 250, 250), L, 1);
                v.Tri(-4, -38, 4, -38, 0, -44, Vg.Col(200, 230, 255));
                v.Circle(-24, -58, 3, Vg.Col(240, 210, 90), L, 1);
                v.Circle(24, -58, 3, Vg.Col(240, 210, 90), L, 1);
                break;
            }

            case "furn_stampbook":
                v.Line(-10, 0, 0, -30, woodD, 2.4f);
                v.Line(10, 0, 0, -30, woodD, 2.4f);
                v.Poly(new Vector2[] { new(-26, -30), new(0, -34), new(0, -56), new(-26, -52) }, Vg.Col(250, 245, 230), L, 1.2f);
                v.Poly(new Vector2[] { new(26, -30), new(0, -34), new(0, -56), new(26, -52) }, Vg.Col(250, 245, 230), L, 1.2f);
                v.Rect(-21, -50, -13, -42, Vg.Col(245, 150, 180), Vg.Col(200, 90, 120), 1);
                v.Rect(-11, -48, -4, -40, Vg.Col(140, 200, 240), Vg.Col(80, 140, 200), 1);
                v.Rect(5, -48, 12, -41, Vg.Col(250, 210, 100), Vg.Col(200, 150, 50), 1);
                v.Circle(-17, -46, 1.4f, Vg.Col(230, 50, 70));
                break;
            case "furn_rug_pom":
                v.Ellipse(0, 0, 64, 14, Vg.Col(250, 246, 240), Vg.Col(200, 190, 180), 1.4f);
                v.Ellipse(0, 0, 50, 10, Vg.Col(255, 215, 225));
                for (var i = 0; i < 8; i++)
                {
                    var a = i * MathF.Tau / 8;
                    v.Circle(MathF.Cos(a) * 58, MathF.Sin(a) * 12, 3.4f, Vg.Col(230, 70, 90));
                }

                v.Circle(0, 0, 6, Vg.Col(230, 70, 90), L, 1);
                break;
            case "furn_starwindow":
            {
                v.Ellipse(0, -36, 30, 36, Vg.Col(40, 40, 95), Vg.Col(200, 170, 90), 3);
                for (var i = 0; i < 9; i++)
                {
                    var tw = 0.5f + (0.5f * MathF.Sin((time * 2) + i));
                    v.Star(-18 + (i * 37 % 36), -60 + (i * 23 % 48), 1.4f + tw, Vg.Col(255, 245, 190, (int)(140 + (110 * tw))), time * 0.3f);
                }

                v.Circle(12, -52, 6, Vg.Col(250, 240, 200));
                v.Circle(15, -54, 5, Vg.Col(40, 40, 95));
                v.Line(0, -72, 0, 0, Vg.Col(200, 170, 90), 2);
                v.Line(-30, -36, 30, -36, Vg.Col(200, 170, 90), 2);
                v.Rect(-34, 0, 34, 5, Vg.Col(200, 170, 90), L, 1);
                if (!icon)
                    ScenePainter.AddLight(v.P(12, -52), 4 * v.Scale, Vg.Col(240, 240, 200));
                break;
            }

            case "furn_musicbox":
            {
                v.Rect(-24, -24, 24, 0, Vg.Col(200, 120, 150), L);
                v.Rect(-24, -14, 24, -10, Vg.Col(240, 200, 90));
                v.Poly(new Vector2[] { new(-24, -24), new(24, -24), new(18, -38), new(-18, -38) }, Vg.Col(220, 150, 175), L, 1.2f);
                var spin = time * 1.5f;
                v.Line(0, -38, 0, -46, L, 1.2f);
                v.Ellipse(0, -48, 4 * MathF.Abs(MathF.Cos(spin)) + 1, 5, Vg.Col(252, 248, 242), L, 1);
                v.Circle(0, -55, 2.4f, Vg.Col(230, 60, 80));
                v.Line(26, -12, 32, -12, L, 1.6f);
                v.Line(32, -16, 32, -8, L, 1.6f);
                if (!icon)
                {
                    for (var i = 0; i < 2; i++)
                    {
                        var f = ((time * 0.5f) + (i * 0.5f)) % 1;
                        var col = Vg.Col(120, 80, 160, (int)(220 * (1 - f)));
                        var x = 10 + (i * 12) + (MathF.Sin((time * 3) + i) * 3);
                        var y = -50 - (f * 24);
                        v.Circle(x, y, 2.2f, col);
                        v.Line(x + 2, y, x + 2, y - 7, col, 1.2f);
                    }
                }

                break;
            }

            case "furn_pomfountain":
            {
                v.Ellipse(0, -2, 30, 8, Vg.Col(210, 210, 220), L, 1.4f);
                v.Ellipse(0, -4, 25, 5, Vg.Col(140, 200, 240));
                v.Rect(-5, -40, 5, -4, Vg.Col(225, 225, 232), L, 1.2f);
                v.Ellipse(0, -40, 16, 5, Vg.Col(225, 225, 232), L, 1.2f);
                v.Ellipse(0, -41, 12, 3, Vg.Col(160, 215, 245));
                var bob = MathF.Sin(time * 3) * 2;
                v.Circle(0, -54 + bob, 7, Vg.Col(240, 80, 110), L, 1.2f);
                v.Circle(-2, -56 + bob, 2, Vg.Col(255, 180, 190));
                for (var i = 0; i < 4; i++)
                {
                    var f = ((time * 0.8f) + (i * 0.25f)) % 1;
                    var side = i % 2 == 0 ? -1 : 1;
                    v.Circle(side * (6 + (f * 16)), -46 + (f * f * 40) - (f * 10), 1.6f, Vg.Col(170, 225, 255, (int)(230 * (1 - f))));
                }

                if (!icon)
                    ScenePainter.AddLight(v.P(0, -54), 4 * v.Scale, Vg.Col(255, 140, 170));
                break;
            }

            case "furn_aurora":
                for (var i = 0; i < 5; i++)
                {
                    var wave = MathF.Sin((time * 1.2f) + i) * 4;
                    var x = -40 + (i * 20);
                    v.Curve(x, 0, x + wave, 18, x - wave, 36 + (i % 2 * 6), Vg.Hsv(0.45f + (i * 0.08f), 0.5f, 1, 200), 5);
                    if (!icon)
                        ScenePainter.AddLight(v.P(x - wave, 36 + (i % 2 * 6)), 3 * v.Scale, Vg.Hsv(0.45f + (i * 0.08f), 0.5f, 1));
                }

                v.Line(-46, 0, 46, 0, Vg.Col(200, 170, 90), 2.4f);
                break;
            case "furn_mogthrone":
                v.Rect(-26, -96, 26, -30, Vg.Col(200, 40, 60), L, 1.6f);
                v.Arc(0, -96, 26, 16, MathF.PI, MathF.Tau, Vg.Col(240, 200, 90), 4);
                v.Circle(0, -116, 7, Vg.Col(230, 60, 80), L, 1.2f);
                v.Line(0, -112, 0, -106, L, 1.2f);
                v.Rect(-34, -34, 34, -20, Vg.Col(240, 200, 90), L, 1.4f);
                v.Ellipse(0, -36, 28, 6, Vg.Col(250, 230, 240), L, 1.2f);
                v.Rect(-34, -20, -26, 0, Vg.Col(240, 200, 90), L, 1.2f);
                v.Rect(26, -20, 34, 0, Vg.Col(240, 200, 90), L, 1.2f);
                v.Rect(-40, -60, -30, -30, Vg.Col(240, 200, 90), L, 1.2f);
                v.Rect(30, -60, 40, -30, Vg.Col(240, 200, 90), L, 1.2f);
                v.Star(0, -72, 8, Vg.Col(255, 230, 130), 0);
                break;
            case "furn_chest":
                v.Rect(-24, -26, 24, 0, wood, L);
                v.Arc(0, -26, 24, 10, MathF.PI, MathF.Tau, woodD, 4);
                v.Rect(-24, -14, 24, -10, Vg.Col(180, 150, 80));
                v.Rect(-4, -22, 4, -10, Vg.Col(240, 200, 90), L, 1);
                if (!icon)
                    v.Star(14, -38, 2 + MathF.Sin(time * 3), Vg.Col(255, 240, 160), time);
                break;
            case "furn_easel":
                v.Line(-14, 0, -4, -64, woodD, 2.6f);
                v.Line(14, 0, 4, -64, woodD, 2.6f);
                v.Line(0, -60, 0, 0, woodD, 2);
                v.Rect(-20, -60, 20, -24, Vg.Col(250, 248, 240), L, 1.2f);
                v.Circle(-6, -44, 6, Vg.Col(250, 180, 80));
                v.Ellipse(8, -36, 8, 5, Vg.Col(120, 180, 240));
                v.Line(-14, -30, 14, -30, Vg.Col(110, 170, 100), 2);
                break;
            case "furn_plush":
                v.Ellipse(0, -14, 16, 14, Vg.Col(252, 248, 242), L, 1.4f);
                v.Circle(0, -36, 14, Vg.Col(252, 248, 242), L, 1.4f);
                v.Ellipse(-14, -42, 4, 7, Vg.Col(252, 248, 242), L, 1);
                v.Ellipse(14, -42, 4, 7, Vg.Col(252, 248, 242), L, 1);
                v.Circle(-5, -37, 1.8f, L);
                v.Circle(5, -37, 1.8f, L);
                v.Ellipse(0, -31, 2.6f, 1.8f, Vg.Col(225, 90, 100));
                v.Line(0, -50, 0, -56, L, 1.2f);
                v.Circle(0, -59, 4, Vg.Col(225, 70, 80), L, 1);
                v.Ellipse(-20, -22, 6, 4, Vg.Col(190, 160, 230), L, 1);
                v.Ellipse(20, -22, 6, 4, Vg.Col(190, 160, 230), L, 1);
                break;
            case "furn_cushion":
                v.Ellipse(0, -6, 42, 11, Vg.Col(240, 150, 190), L);
                v.Ellipse(0, -9, 34, 6, Vg.Col(250, 185, 215));
                v.Circle(0, -8, 3, Vg.Col(200, 100, 150));
                break;
        }
    }

    /// <summary>Juguete encontrado en un mapa: un cristal, un peluche de estrella o un orbe, del color del mapa.</summary>
    private static void FoundToy(Vg v, Pet.FindInfo f, float time)
    {
        var col = Vg.Hsv(f.Hue, 0.6f, 0.95f);
        var glow = 0.5f + (0.5f * MathF.Sin(time * 2.5f));
        switch (f.Variant)
        {
            case 0:
                v.Circle(0, 0, 15, Vg.WithAlpha(col, 0.18f + (0.12f * glow)));
                v.Poly(new Vector2[] { new(0, -15), new(8, -3), new(4, 13), new(-4, 13), new(-8, -3) }, Vg.Lighten(col, 0.25f), L, 1.4f);
                v.Line(0, -15, 0, 13, Vg.Col(255, 255, 255, 140), 1.2f);
                v.Star(7, -10, 3 + glow, Vg.Col(255, 255, 255), time);
                break;
            case 1:
                v.Star(0, 1, 15, col, MathF.Sin(time) * 0.15f);
                v.Circle(-4, 0, 1.6f, L);
                v.Circle(4, 0, 1.6f, L);
                v.Arc(0, 3, 3, 2, 0.2f, MathF.PI - 0.2f, L, 1.2f);
                break;
            default:
                v.Rect(-2, 6, 2, 14, Vg.Col(120, 90, 60));
                v.Circle(0, -1, 11, Vg.Lighten(col, 0.2f * glow), L, 1.4f);
                v.Circle(-4, -5, 3, Vg.Col(255, 255, 255, 170));
                v.Ellipse(0, 14, 9, 2.5f, Vg.Col(150, 110, 70), L, 1.1f);
                break;
        }
    }

    /// <summary>Mueble encontrado en un mapa: un estandarte, un cuadro del lugar o una alfombra, del color del mapa.</summary>
    private static void FoundFurniture(Vg v, Pet.FindInfo f, float time)
    {
        var col = Vg.Hsv(f.Hue, 0.6f, 0.85f);
        switch (f.Variant)
        {
            case 0:
            {
                var sway = MathF.Sin(time * 1.3f) * 1.5f;
                v.Line(-26, -84, 26, -84, Vg.Col(140, 100, 60), 3);
                v.Poly(new Vector2[] { new(-20, -84), new(20, -84), new(20 + sway, -10), new(0 + sway, -22), new(-20 + sway, -10) }, col, L, 1.6f);
                v.Star(sway * 0.5f, -55, 10, Vg.Col(250, 225, 120), 0);
                v.Circle(-26, -84, 3, Vg.Col(220, 180, 80));
                v.Circle(26, -84, 3, Vg.Col(220, 180, 80));
                break;
            }

            case 1:
            {
                v.Rect(-34, -56, 34, 0, Vg.Col(200, 160, 60), L, 2);
                v.Rect(-29, -51, 29, -5, Vg.Hsv(f.Hue, 0.25f, 0.95f));
                v.Tri(-29, -5, -8, -34, 12, -5, Vg.Darken(col, 0.1f));
                v.Tri(0, -5, 16, -26, 29, -5, col);
                v.Circle(16, -40, 5, Vg.Col(255, 235, 150));
                v.Heart(-18, -40, 4, Vg.Col(230, 70, 80));
                break;
            }

            default:
                v.Ellipse(0, 0, 64, 15, col, L, 1.6f);
                v.Ellipse(0, 0, 50, 10, Vg.Lighten(col, 0.25f));
                v.Ellipse(0, 0, 32, 6, Vg.Darken(col, 0.1f));
                v.Star(0, 0, 5, Vg.Col(255, 240, 170), 0);
                break;
        }
    }
}
