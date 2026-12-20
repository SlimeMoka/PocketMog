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
        "honey_strawberry" => (Vg.Col(235, 60, 75), Vg.Col(80, 160, 80)),
        "frost_turnip" => (Vg.Col(225, 235, 250), Vg.Col(90, 160, 150)),
        "sylkis_bud" => (Vg.Col(240, 215, 90), Vg.Col(110, 185, 90)),
        "la_noscean_orange" => (Vg.Col(250, 150, 40), Vg.Col(60, 140, 70)),
        "royal_grape" => (Vg.Col(140, 70, 170), Vg.Col(80, 150, 80)),
        "cieldalaes_pineapple" => (Vg.Col(240, 190, 60), Vg.Col(70, 150, 80)),
        "allagan_melon" => (Vg.Col(110, 210, 200), Vg.Col(70, 120, 130)),
        "starlight_cherry" => (Vg.Col(225, 40, 90), Vg.Col(70, 140, 115)),
        _ => (Vg.Col(200, 200, 200), Vg.Col(90, 160, 80)),
    };

    public static uint QualityColor(CropQuality q) => q switch
    {
        CropQuality.Gold => Vg.Col(255, 205, 60),
        CropQuality.Silver => Vg.Col(200, 215, 235),
        _ => Vg.Col(255, 255, 255),
    };

    // ---------------- Tierra ----------------

    /// <summary>Una parcela centrada en el origen (ancho <paramref name="w"/>, alto <paramref name="h"/>).</summary>
    public static void Soil(Vg v, float w, float h, PlotData? p, bool locked, bool hover, float t)
    {
        var dl = v.Dl;
        var r = h * 0.45f * v.Scale;
        if (locked)
        {
            dl.AddRectFilled(v.P(-w / 2, -h / 2), v.P(w / 2, h / 2), Vg.Col(80, 130, 70, 120), r);
            for (var x = -w / 2; x < w / 2; x += 7)
                v.Line(x, -h / 2, Math.Min(x + 4, w / 2), -h / 2, Vg.Col(240, 240, 220, 120), 1.2f);
            for (var x = -w / 2; x < w / 2; x += 7)
                v.Line(x, h / 2, Math.Min(x + 4, w / 2), h / 2, Vg.Col(240, 240, 220, 120), 1.2f);
            Lock(v, 0, 0, Vg.Col(240, 240, 220, 170));
            return;
        }

        var wet = p == null || p.Empty ? 0.3f : p.Water;
        var dry = Vg.Col(150, 108, 70);
        var damp = Vg.Col(92, 62, 42);
        var soil = Vg.Mix(dry, damp, Math.Clamp(wet, 0, 1));
        dl.AddRectFilled(v.P((-w / 2) - 1, (-h / 2) + 2), v.P((w / 2) + 1, (h / 2) + 3), Vg.Col(60, 40, 25, 110), r);
        dl.AddRectFilled(v.P(-w / 2, -h / 2), v.P(w / 2, h / 2), soil, r);
        dl.AddRect(v.P(-w / 2, -h / 2), v.P(w / 2, h / 2), Vg.Darken(soil, 0.35f), r, ImDrawFlags.None, v.W(1.3f));

        // Surcos.
        for (var i = 1; i <= 2; i++)
        {
            var y = (-h / 2) + (h * i / 3f);
            v.Line((-w / 2) + 5, y, (w / 2) - 5, y, Vg.Lighten(soil, 0.12f), 1.2f);
        }

        if (wet > 0.6f)
            v.Ellipse(-w * 0.22f, -h * 0.15f, w * 0.12f, h * 0.12f, Vg.Col(170, 200, 230, (int)(70 * wet)));
        if (p is { Fertilized: true, Empty: false })
        {
            for (var i = 0; i < 6; i++)
                v.Circle((-w * 0.35f) + (i * w * 0.14f), (i % 2 == 0 ? -1 : 1) * h * 0.22f, 1.3f, Vg.Col(60, 40, 20));
        }

        if (hover)
            dl.AddRect(v.P((-w / 2) - 2, (-h / 2) - 2), v.P((w / 2) + 2, (h / 2) + 2), Vg.Col(255, 225, 120, (int)(190 + (60 * MathF.Sin(t * 6)))), r, ImDrawFlags.None, v.W(2));
    }

    public static void Lock(Vg v, float x, float y, uint col)
    {
        v.Arc(x, y - 3, 3.5f, 4, MathF.PI, MathF.Tau, col, 1.6f);
        v.Rect(x - 5, y - 3, x + 5, y + 4, col);
    }

    // ---------------- Plantas ----------------

    private static void Leaf(Vg v, float x, float y, float len, float angle, uint col)
    {
        var dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var perp = new Vector2(-dir.Y, dir.X);
        var b = new Vector2(x, y);
        var tip = b + (dir * len);
        var mid = b + (dir * len * 0.45f);
        Span<Vector2> pts = stackalloc Vector2[] { b, mid + (perp * len * 0.26f), tip, mid - (perp * len * 0.26f) };
        v.Poly(pts, col, Vg.Darken(col, 0.3f), 1);
        v.Line(b.X, b.Y, tip.X - (dir.X * len * 0.2f), tip.Y - (dir.Y * len * 0.2f), Vg.Darken(col, 0.2f), 0.8f);
    }

    /// <summary>Altura aproximada de la planta (para colocar encima su aviso).</summary>
    public static float HeightOf(CropDef crop, int stage)
    {
        if (stage <= 1)
            return 10;
        var k = stage == 2 ? 0.6f : 1f;
        return crop.Shape switch
        {
            CropShape.Tree => 52 * k,
            CropShape.Vine => 48 * k,
            CropShape.Bush => 28 * k,
            CropShape.Leafy => 20 * k,
            _ => 24 * k,
        };
    }

    /// <summary>La planta, con el origen en el centro de su parcela.</summary>
    public static void Plant(Vg v, CropDef crop, PlotData p, int stage, float t)
    {
        var (fruit, baseLeaf) = ColorsOf(crop.Id);
        if (p.Dead)
        {
            Dead(v, crop, stage);
            return;
        }

        var wilt = Math.Clamp(((75 - p.Health) / 75f) + (p.Water <= 0 ? 0.25f : 0), 0, 0.85f);
        var leaf = Vg.Mix(baseLeaf, Vg.Col(185, 165, 80), wilt);
        if (p.Sick)
            leaf = Vg.Mix(leaf, Vg.Col(150, 140, 75), 0.35f);
        var sway = MathF.Sin((t * 1.6f) + (v.Origin.X * 0.05f)) * (1.2f - wilt);
        var droop = wilt * 0.5f;

        switch (stage)
        {
            case 0:
                v.Ellipse(0, -1, 7, 3.5f, Vg.Col(120, 85, 55), Vg.Col(80, 55, 35), 1);
                v.Circle(0, -3, 1.6f, Vg.Col(235, 215, 150));
                return;
            case 1:
                v.Line(0, 0, sway * 0.3f, -7, leaf, 1.6f);
                Leaf(v, sway * 0.3f, -6, 6, -MathF.PI * 0.85f + droop, leaf);
                Leaf(v, sway * 0.3f, -6, 6, -MathF.PI * 0.15f - droop, leaf);
                return;
        }

        var k = stage == 2 ? 0.6f : 1f;
        var ripe = stage == 4;
        switch (crop.Shape)
        {
            case CropShape.Root:
                for (var i = 0; i < 5; i++)
                {
                    var a = -MathF.PI * (0.18f + (i * 0.16f)) + (sway * 0.03f) + ((i < 2 ? 1 : i > 2 ? -1 : 0) * droop * 0.4f);
                    Leaf(v, 0, -2, (crop.Id == "popoto" ? 12 : 17) * k * (1 - (droop * 0.3f)), a, i % 2 == 0 ? leaf : Vg.Darken(leaf, 0.08f));
                }

                if (ripe)
                {
                    v.Ellipse(0, 0, 8, 4.5f, fruit, Vg.Darken(fruit, 0.35f), 1.2f);
                    if (crop.Id == "popoto")
                        v.Circle(-3, -1, 0.9f, Vg.Darken(fruit, 0.4f));
                }

                break;

            case CropShape.Leafy:
            {
                var big = crop.Id == "midland_cabbage";
                var head = ripe && big ? fruit : leaf;
                v.Ellipse(-7 * k, -5 * k, 9 * k, 6 * k, Vg.Darken(leaf, 0.1f), Vg.Darken(leaf, 0.35f), 1);
                v.Ellipse(7 * k, -5 * k, 9 * k, 6 * k, Vg.Darken(leaf, 0.1f), Vg.Darken(leaf, 0.35f), 1);
                v.Ellipse(0, -9 * k, (big ? 12 : 10) * k, (big ? 10 : 8) * k, head, Vg.Darken(head, 0.35f), 1.2f);
                v.Curve(-6 * k, -9 * k, 0, -16 * k, 6 * k, -9 * k, Vg.Lighten(head, 0.25f), 1.2f);
                if (ripe)
                    v.Curve(-4 * k, -5 * k, 0, -12 * k, 4 * k, -5 * k, Vg.Lighten(head, 0.35f), 1);
                break;
            }

            case CropShape.Vine:
            {
                var top = -46 * k;
                v.Line(-1, 2, -1, top, Wood, 2.4f);
                for (var i = 0; i < 4; i++)
                {
                    var y0 = -i * 11 * k;
                    var y1 = y0 - (11 * k);
                    var dx = (i % 2 == 0 ? 6 : -6) + sway;
                    v.Curve(0, y0, dx, (y0 + y1) / 2, 0, y1, leaf, 1.8f);
                    Leaf(v, dx * 0.6f, (y0 + y1) / 2, 9 * k, i % 2 == 0 ? -0.3f + droop : MathF.PI + 0.3f - droop, leaf);
                }

                if (ripe)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var fx = (i % 2 == 0 ? 7 : -7) + (sway * 0.5f);
                        var fy = (-14 * k) - (i * 11 * k);
                        switch (crop.Id)
                        {
                            case "kukuru_bean":
                                v.Ellipse(fx, fy + 4, 3, 7, fruit, Vg.Darken(fruit, 0.35f), 1);
                                break;
                            case "wizard_eggplant":
                                v.Ellipse(fx, fy + 5, 5, 8, fruit, Vg.Darken(fruit, 0.4f), 1);
                                v.Ellipse(fx, fy - 2, 3, 2, Vg.Col(90, 150, 80));
                                v.Circle(fx - 1.5f, fy + 3, 1.2f, Vg.Lighten(fruit, 0.4f));
                                break;
                            default:
                                v.Circle(fx, fy + 3, 5, fruit, Vg.Darken(fruit, 0.35f), 1);
                                v.Circle(fx - 1.5f, fy + 1.5f, 1.3f, Vg.Lighten(fruit, 0.5f));
                                v.Star(fx, fy - 1.5f, 2.2f, Vg.Col(70, 140, 60));
                                break;
                        }
                    }
                }

                break;
            }

            case CropShape.Bush:
                v.Ellipse(-6 * k, -10 * k, 11 * k, 9 * k, Vg.Darken(leaf, 0.12f), Vg.Darken(leaf, 0.35f), 1);
                v.Ellipse(6 * k, -10 * k, 11 * k, 9 * k, Vg.Darken(leaf, 0.06f), Vg.Darken(leaf, 0.35f), 1);
                v.Ellipse(0, -16 * k, 12 * k, 10 * k, leaf, Vg.Darken(leaf, 0.35f), 1);
                if (ripe)
                {
                    ReadOnlySpan<Vector2> at = stackalloc Vector2[] { new(-8, -12), new(7, -9), new(0, -20), new(-3, -8), new(9, -17) };
                    foreach (var f in at)
                    {
                        if (crop.GivesNuts)
                        {
                            v.Ellipse(f.X, f.Y, 3, 3.6f, fruit, Vg.Darken(fruit, 0.4f), 1);
                            v.Line(f.X - 2.5f, f.Y - 1.2f, f.X + 2.5f, f.Y - 1.2f, Vg.Darken(fruit, 0.4f), 0.9f);
                        }
                        else
                        {
                            v.Circle(f.X, f.Y, 3.2f, fruit, Vg.Darken(fruit, 0.35f), 1);
                            v.Circle(f.X - 1, f.Y - 1, 0.9f, Vg.Lighten(fruit, 0.5f));
                        }
                    }
                }

                break;

            case CropShape.Tree:
                v.Rect(-2.5f, 0, 2.5f, -28 * k, WoodDark);
                v.Circle(-8 * k, -32 * k, 11 * k, Vg.Darken(leaf, 0.1f));
                v.Circle(8 * k, -32 * k, 11 * k, Vg.Darken(leaf, 0.05f));
                v.Circle(sway * 0.5f, -42 * k, 13 * k, leaf, Vg.Darken(leaf, 0.3f), 1);
                if (ripe)
                {
                    ReadOnlySpan<Vector2> at = stackalloc Vector2[] { new(-10, -30), new(9, -28), new(-3, -44), new(6, -40), new(-8, -40) };
                    foreach (var f in at)
                    {
                        if (crop.Id == "sun_lemon")
                            v.Ellipse(f.X, f.Y, 4, 3, fruit, Vg.Darken(fruit, 0.3f), 1);
                        else
                            v.Circle(f.X, f.Y, 3.6f, fruit, Vg.Darken(fruit, 0.35f), 1);
                        v.Circle(f.X - 1.2f, f.Y - 1.2f, 1.1f, Vg.Col(255, 255, 255, 200));
                    }
                }

                break;

            case CropShape.Mandrake:
                for (var i = 0; i < 4; i++)
                    Leaf(v, 0, ripe ? -10 : -2, 14 * k, -MathF.PI * (0.25f + (i * 0.17f)) + (sway * 0.04f), leaf);
                if (ripe)
                {
                    var bob = MathF.Sin(t * 3) * 1.2f;
                    v.Ellipse(0, -3 + bob, 8, 7.5f, fruit, Vg.Darken(fruit, 0.4f), 1.2f);
                    var blink = (t % 4) < 0.15f;
                    if (blink)
                    {
                        v.Line(-4, -4 + bob, -1.5f, -4 + bob, Ink, 1.2f);
                        v.Line(1.5f, -4 + bob, 4, -4 + bob, Ink, 1.2f);
                    }
                    else
                    {
                        v.Circle(-3, -4 + bob, 1.3f, Ink);
                        v.Circle(3, -4 + bob, 1.3f, Ink);
                    }

                    v.Ellipse(0, 0 + bob, 1.6f, 1.2f, Vg.Col(150, 70, 70));
                }

                break;

            case CropShape.Bulb:
                for (var i = 0; i < 4; i++)
                {
                    var x = -4.5f + (i * 3);
                    v.Curve(x, -2, x + (sway * 0.6f) - ((1.5f - i) * 2), -16 * k, x - ((1.5f - i) * 4) + sway, -28 * k * (1 - (droop * 0.4f)), leaf, 2.2f);
                }

                if (ripe)
                {
                    v.Ellipse(0, -2, 8, 6.5f, fruit, Vg.Darken(fruit, 0.4f), 1.2f);
                    v.Curve(-3, -6, -1, -2, -3, 2, Vg.Lighten(fruit, 0.35f), 1);
                    v.Star(6, -9, 2.2f + MathF.Sin(t * 4), Vg.Col(255, 240, 180), t);
                }

                break;
        }

        if (p.Sick)
        {
            v.Circle(-4, -8 * k, 1.8f, Vg.Col(120, 80, 120));
            v.Circle(5, -13 * k, 1.5f, Vg.Col(120, 80, 120));
            v.Circle(1, -4 * k, 1.3f, Vg.Col(140, 100, 60));
        }

        if (ripe && !p.Sick)
        {
            var a = 0.5f + (0.5f * MathF.Sin((t * 3) + v.Origin.X));
            v.Star(10, -HeightOf(crop, 4) - 2, 2.5f + a, Vg.Col(255, 240, 160, (int)(140 + (110 * a))), t);
        }
    }

    private static void Dead(Vg v, CropDef crop, int stage)
    {
        var brown = Vg.Col(125, 100, 70);
        var k = stage <= 1 ? 0.4f : stage == 2 ? 0.7f : 1f;
        v.Curve(0, 0, 2, -14 * k, 11 * k, -9 * k, brown, 2);
        v.Curve(0, 0, -3, -10 * k, -10 * k, -4 * k, brown, 1.8f);
        Leaf(v, 11 * k, -9 * k, 7 * k, 1.2f, Vg.Col(150, 120, 80));
        Leaf(v, -10 * k, -4 * k, 6 * k, 1.9f, Vg.Col(140, 112, 75));
        if (crop.Shape is CropShape.Tree or CropShape.Vine && stage >= 2)
            v.Line(-1, 2, 3, -30 * k, Vg.Col(110, 85, 60), 2.4f);
    }

    /// <summary>Un aviso encima de la planta: sed, enferma, muerta o lista para cosechar.</summary>
    public static void Status(Vg v, string kind, float t)
    {
        var y = MathF.Sin(t * 3) * 1.5f;
        v.Circle(0, y, 8.5f, Vg.Col(255, 253, 245, 235), Vg.Col(120, 95, 70), 1.3f);
        switch (kind)
        {
            case "water":
                v.Circle(0, y + 1.5f, 3.6f, Vg.Col(80, 160, 235));
                v.Tri(-3.3f, y + 0.5f, 3.3f, y + 0.5f, 0, y - 5.5f, Vg.Col(80, 160, 235));
                break;
            case "sick":
                v.Circle(-2, y + 1, 3, Vg.Col(150, 90, 170));
                v.Circle(2.5f, y - 2, 2.2f, Vg.Col(120, 180, 90));
                v.Circle(2, y + 3, 1.4f, Vg.Col(150, 90, 170));
                break;
            case "dead":
                v.Line(-3.5f, y - 3.5f, 3.5f, y + 3.5f, Vg.Col(130, 100, 80), 2);
                v.Line(3.5f, y - 3.5f, -3.5f, y + 3.5f, Vg.Col(130, 100, 80), 2);
                break;
            case "pests":
                Bug(At(v, 0, y + 2.5f, 0.75f), 0, t, 0, 1);
                break;
            default:
                v.Star(0, y, 5, Vg.Col(250, 200, 60), t * 0.5f);
                break;
        }
    }

    // ---------------- Cosecha e iconos ----------------

    /// <summary>La cosecha de un cultivo, en un cuadro de -16 a 16.</summary>
    public static void Produce(Vg v, string id, float t)
    {
        if (MoreProduce(v, id, t))
            return;
        var (fruit, leaf) = ColorsOf(id);
        var dark = Vg.Darken(fruit, 0.4f);
        var shine = Vg.Col(255, 255, 255, 170);
        switch (id)
        {
            case "coerthas_carrot":
                v.Tri(-6, -6, 6, -6, 0, 14, fruit, dark, 1.2f);
                v.Line(-2, -2, 2, -2, dark, 1);
                v.Line(-1, 3, 2, 3, dark, 1);
                Leaf(v, 0, -6, 9, -MathF.PI * 0.62f, leaf);
                Leaf(v, 0, -6, 9, -MathF.PI * 0.38f, leaf);
                break;
            case "popoto":
                v.Ellipse(0, 2, 12, 9, fruit, dark, 1.3f);
                v.Circle(-4, 0, 1, dark);
                v.Circle(3, 4, 1, dark);
                v.Circle(5, -1, 0.9f, dark);
                break;
            case "kupo_bush":
                ItemPainter.Food(v, "kupo_nut", t);
                break;
            case "noscean_lettuce":
            case "midland_cabbage":
                v.Circle(0, 2, 12, id == "midland_cabbage" ? fruit : leaf, Vg.Darken(leaf, 0.35f), 1.3f);
                v.Curve(-8, 2, 0, -10, 8, 2, Vg.Darken(leaf, 0.2f), 1.2f);
                v.Curve(-5, 6, 0, -4, 5, 6, Vg.Darken(leaf, 0.2f), 1.1f);
                v.Line(0, -8, 0, 12, Vg.Lighten(leaf, 0.3f), 1);
                break;
            case "ruby_tomato":
            case "pixie_plum":
            case "mirror_apple":
                v.Circle(0, 2, 11, fruit, dark, 1.3f);
                v.Ellipse(-4, -2, 3, 2, shine);
                if (id == "ruby_tomato")
                    v.Star(0, -8, 4, leaf);
                else
                {
                    v.Line(0, -9, 1, -13, WoodDark, 1.6f);
                    Leaf(v, 1, -11, 7, -0.4f, leaf);
                }

                if (id == "mirror_apple")
                    v.Star(5, 5, 2 + MathF.Sin(t * 4), Vg.Col(255, 255, 255, 220), t);
                break;
            case "krakka_root":
                v.Ellipse(0, 3, 7, 11, fruit, dark, 1.3f);
                v.Line(-3, 0, 1, 0, dark, 1);
                Leaf(v, 0, -7, 8, -MathF.PI * 0.6f, leaf);
                Leaf(v, 0, -7, 8, -MathF.PI * 0.4f, leaf);
                break;
            case "kukuru_bean":
                v.Ellipse(-5, 2, 4.5f, 6, fruit, dark, 1.2f);
                v.Ellipse(4, 0, 4.5f, 6, Vg.Lighten(fruit, 0.1f), dark, 1.2f);
                v.Ellipse(0, 7, 4.5f, 5.5f, Vg.Darken(fruit, 0.1f), dark, 1.2f);
                break;
            case "wizard_eggplant":
                v.Ellipse(1, 3, 8, 11, fruit, dark, 1.3f);
                v.Ellipse(-2, -1, 2, 4, shine);
                v.Star(1, -8, 4.5f, leaf);
                break;
            case "sun_lemon":
                v.Ellipse(0, 1, 12, 9, fruit, dark, 1.3f);
                v.Circle(-12, 1, 2, fruit);
                v.Circle(12, 1, 2, fruit);
                v.Ellipse(-3, -2, 3, 1.8f, shine);
                break;
            case "mandrake":
                Leaf(v, 0, -6, 9, -MathF.PI * 0.65f, leaf);
                Leaf(v, 0, -6, 9, -MathF.PI * 0.35f, leaf);
                v.Ellipse(0, 4, 9, 10, fruit, dark, 1.3f);
                v.Circle(-3, 2, 1.3f, Ink);
                v.Circle(3, 2, 1.3f, Ink);
                v.Ellipse(0, 7, 1.8f, 1.2f, Vg.Col(150, 70, 70));
                break;
            case "thavnairian_onion":
                v.Circle(0, 4, 10, fruit, dark, 1.3f);
                v.Tri(-4, -4, 4, -4, 0, -13, fruit, dark, 1.2f);
                v.Curve(-4, 0, -2, 5, -4, 10, Vg.Lighten(fruit, 0.35f), 1);
                v.Star(7, -5, 2.5f + MathF.Sin(t * 4), Vg.Col(255, 240, 180), t);
                break;
            case "moon_berry":
                Leaf(v, 0, -8, 7, -MathF.PI * 0.4f, leaf);
                v.Circle(-4, 2, 6, fruit, dark, 1.2f);
                v.Circle(4, 3, 6, fruit, dark, 1.2f);
                v.Circle(0, -3, 6, fruit, dark, 1.2f);
                v.Arc(0, -3, 3, 3, MathF.PI, MathF.Tau, Vg.Col(255, 255, 255, 200), 1.2f);
                v.Star(8, -8, 2.5f + MathF.Sin(t * 4), Vg.Col(220, 230, 255), t);
                break;
            case "star_shroom":
                v.Rect(-3, 0, 3, 12, Vg.Col(245, 235, 210), Vg.Col(150, 130, 100), 1.1f);
                v.Ellipse(0, -1, 12, 8, fruit, dark, 1.3f);
                v.Star(0, -3, 4.5f, Vg.Col(255, 255, 230), t * 0.5f);
                v.Star(8, -10, 2.2f + MathF.Sin(t * 5), Vg.Col(255, 240, 160), t);
                break;
            case "cloud_melon":
                v.Circle(0, 3, 11, fruit, Vg.Col(150, 190, 220), 1.3f);
                v.Circle(-7, 0, 6, fruit);
                v.Circle(7, 0, 6, fruit);
                v.Curve(-6, 6, 0, 10, 6, 6, Vg.Col(150, 200, 230), 1.2f);
                v.Line(0, -8, 0, -12, leaf, 2);
                break;
            case "crystal_bloom":
                for (var i = 0; i < 5; i++)
                {
                    var a = (i / 5f * MathF.Tau) - (MathF.PI / 2);
                    v.Tri(0, 0, MathF.Cos(a - 0.35f) * 12, MathF.Sin(a - 0.35f) * 12, MathF.Cos(a + 0.35f) * 12, MathF.Sin(a + 0.35f) * 12, Vg.WithAlpha(fruit, 0.85f), Vg.Col(80, 150, 190), 1);
                }

                v.Circle(0, 0, 3.5f, Vg.Col(255, 255, 255));
                v.Star(9, -9, 2.4f + MathF.Sin(t * 4), Vg.Col(200, 245, 255), t);
                break;
            case "gold_pumpkin":
                v.Ellipse(-5, 3, 6, 9, fruit, dark, 1.2f);
                v.Ellipse(5, 3, 6, 9, fruit, dark, 1.2f);
                v.Ellipse(0, 3, 6, 10, Vg.Lighten(fruit, 0.1f), dark, 1.2f);
                v.Rect(-1.5f, -10, 1.5f, -5, Vg.Col(110, 80, 40));
                v.Star(8, -6, 2.5f + MathF.Sin(t * 4), Vg.Col(255, 245, 180), t);
                break;
            case "dragon_pepper":
                v.Curve(-6, -6, 4, -2, 2, 12, fruit, 7);
                v.Curve(-6, -6, 4, -2, 2, 12, Vg.Lighten(fruit, 0.25f), 2);
                v.Line(-7, -7, -9, -11, leaf, 2.5f);
                v.Circle(5, -9, 2 + MathF.Abs(MathF.Sin(t * 6)), Vg.Col(255, 160, 60, 200));
                break;
            default:
                v.Circle(0, 0, 10, fruit, dark, 1.3f);
                break;
        }
    }

    /// <summary>Un sobre de semillas con el dibujo del cultivo.</summary>
    public static void SeedPacket(Vg v, string id, float t)
    {
        var (fruit, _) = ColorsOf(id);
        v.Rect(-11, -14, 11, 15, Vg.Col(245, 235, 210), Vg.Col(150, 120, 90), 1.2f);
        v.Rect(-11, -14, 11, -9, Vg.Mix(fruit, Vg.Col(255, 255, 255), 0.2f));
        var f = v;
        f.Scale *= 0.55f;
        f.Origin = v.P(0, 3);
        Produce(f, id, t);
        for (var i = 0; i < 3; i++)
            v.Circle(-6 + (i * 6), 12, 0.9f, Vg.Col(150, 120, 90));
    }

    // ---------------- Herramientas ----------------

    public static void WateringCan(Vg v, float tilt)
    {
        var w = v;
        w.Rotation = tilt;
        w.Ellipse(0, 0, 9, 7, Vg.Col(110, 160, 190), Vg.Col(60, 95, 120), 1.3f);
        w.Line(-8, -2, -18, -9, Vg.Col(90, 135, 165), 2.4f);
        w.Ellipse(-19, -10, 2.5f, 1.6f, Vg.Col(90, 135, 165));
        w.Arc(3, -6, 6, 5, MathF.PI, MathF.Tau, Vg.Col(60, 95, 120), 1.8f);
    }

    public static void Basket(Vg v)
    {
        v.Arc(0, -4, 10, 10, MathF.PI, MathF.Tau, WoodDark, 1.8f);
        v.Rect(-11, -4, 11, 6, Vg.Col(200, 155, 90), WoodDark, 1.2f);
        v.Line(-11, 0, 11, 0, WoodDark, 0.9f);
        for (var x = -7; x <= 7; x += 5)
            v.Line(x, -4, x, 6, WoodDark, 0.8f);
    }

    public static void Sack(Vg v, uint col)
    {
        v.Ellipse(0, 2, 8, 7, col, Vg.Darken(col, 0.4f), 1.2f);
        v.Tri(-4, -4, 4, -4, 0, -1, col);
        v.Line(-4, -4, 4, -4, Vg.Darken(col, 0.4f), 1.4f);
    }

    public static void Bottle(Vg v)
    {
        v.Circle(0, 2, 6, Vg.Col(120, 210, 140, 220), Vg.Col(50, 110, 70), 1.2f);
        v.Rect(-2, -8, 2, -3, Vg.Col(200, 230, 210), Vg.Col(50, 110, 70), 1);
        v.Rect(-2.5f, -10, 2.5f, -8, WoodDark);
    }

    public static void Shovel(Vg v, float swing)
    {
        var w = v;
        w.Rotation = swing;
        w.Line(0, -14, 0, 6, Wood, 2.2f);
        w.Tri(-4, 6, 4, 6, 0, 14, Vg.Col(170, 175, 185), Vg.Col(100, 100, 110), 1);
    }

    // ---------------- Adornos ----------------

    /// <summary>La valla de atrás, de <paramref name="x0"/> a <paramref name="x1"/> con la base en <paramref name="y"/>.</summary>
    public static void Fence(Vg v, string? id, float x0, float x1, float y, float t, bool glow = true)
    {
        if (id == "gdec_fence_bamboo")
        {
            BambooFence(v, x0, x1, y, t);
            return;
        }

        switch (id)
        {
            case "gdec_fence_white":
                v.Rect(x0, y - 18, x1, y - 15, Vg.Col(240, 240, 235));
                v.Rect(x0, y - 8, x1, y - 5, Vg.Col(240, 240, 235));
                for (var x = x0 + 4; x < x1; x += 11)
                {
                    v.Rect(x - 3, y - 22, x + 3, y, Vg.Col(250, 250, 245), Vg.Col(170, 170, 165), 1);
                    v.Tri(x - 3, y - 22, x + 3, y - 22, x, y - 27, Vg.Col(250, 250, 245), Vg.Col(170, 170, 165), 1);
                }

                break;
            case "gdec_fence_hedge":
                for (var x = x0; x < x1 + 10; x += 16)
                    v.Ellipse(x, y - 11, 11, 12, ((int)(x / 16) % 2 == 0) ? Vg.Col(70, 135, 70) : Vg.Col(80, 145, 75), Vg.Col(45, 95, 50), 1);
                for (var x = x0 + 9; x < x1; x += 37)
                    v.Circle(x, y - 15, 2, Vg.Col(240, 140, 170));
                break;
            case "gdec_fence_stone":
                v.Rect(x0, y - 16, x1, y, Vg.Col(160, 160, 165), Vg.Col(100, 100, 110), 1);
                for (var row = 0; row < 2; row++)
                {
                    var yy = y - 8 - (row * 8);
                    v.Line(x0, yy, x1, yy, Vg.Col(110, 110, 120), 1);
                    for (var x = x0 + (row * 9); x < x1; x += 18)
                        v.Line(x, yy, x, yy + 8, Vg.Col(110, 110, 120), 1);
                }

                v.Rect(x0, y - 19, x1, y - 16, Vg.Col(130, 165, 110));
                break;
            case "gdec_fence_crystal":
                v.Rect(x0, y - 12, x1, y - 10, Vg.Col(200, 225, 255, 180));
                for (var x = x0 + 6; x < x1; x += 34)
                {
                    v.Rect(x - 2, y - 14, x + 2, y, Vg.Col(120, 120, 140));
                    var pulse = 0.6f + (0.4f * MathF.Sin((t * 2) + x));
                    Span<Vector2> gem = stackalloc Vector2[] { new(x, y - 30), new(x + 5, y - 20), new(x, y - 13), new(x - 5, y - 20) };
                    v.Poly(gem, Vg.Col(120, 200, 255, (int)(180 + (60 * pulse))), Vg.Col(60, 120, 200), 1);
                    if (glow)
                        ScenePainter.AddLight(v.P(x, y - 21), 3 * v.Scale, Vg.Col(140, 210, 255));
                }

                break;
            case "gdec_fence_pom":
                v.Rect(x0, y - 12, x1, y - 9, Vg.Col(250, 246, 240), Vg.Col(200, 190, 180), 1);
                for (var x = x0 + 4; x < x1; x += 16)
                {
                    v.Rect(x - 2, y - 20, x + 2, y, Vg.Col(250, 246, 240), Vg.Col(200, 190, 180), 1);
                    v.Circle(x, y - 22 + (MathF.Sin((t * 2) + x) * 0.6f), 3.6f, Vg.Hsv(((x * 0.021f) % 1 + 1) % 1, 0.55f, 1), Vg.Col(120, 80, 90), 0.8f);
                }

                break;
            case "gdec_fence_wood":
                v.Rect(x0, y - 16, x1, y - 13, Wood, WoodDark, 1);
                v.Rect(x0, y - 8, x1, y - 5, Wood, WoodDark, 1);
                for (var x = x0 + 3; x < x1; x += 26)
                    v.Rect(x - 2.5f, y - 22, x + 2.5f, y, Vg.Col(140, 98, 60), WoodDark, 1);
                break;
            default:
                break;
        }
    }

    /// <summary>El camino entre las dos filas de parcelas.</summary>
    public static void Path(Vg v, string? id, float x0, float x1, float y0, float y1, float t)
    {
        if (id == "gdec_path_wood")
        {
            WoodPath(v, x0, x1, y0, y1);
            return;
        }

        var mid = (y0 + y1) / 2;
        switch (id)
        {
            case "gdec_path_stone":
                v.Rect(x0, y0 + 2, x1, y1 - 2, Vg.Col(120, 160, 95, 120));
                for (var x = x0 + 8; x < x1; x += 22)
                    v.Ellipse(x, mid + ((int)(x / 22) % 2 == 0 ? -2 : 2), 9, 6, Vg.Col(175, 175, 180), Vg.Col(115, 115, 125), 1);
                break;
            case "gdec_path_brick":
                v.Rect(x0, y0, x1, y1, Vg.Col(190, 105, 80), Vg.Col(130, 70, 55), 1);
                v.Line(x0, mid, x1, mid, Vg.Col(150, 85, 65), 1);
                for (var x = x0; x < x1; x += 14)
                {
                    v.Line(x, y0, x, mid, Vg.Col(150, 85, 65), 1);
                    v.Line(x + 7, mid, x + 7, y1, Vg.Col(150, 85, 65), 1);
                }

                break;
            case "gdec_path_flowers":
                v.Rect(x0, y0 + 3, x1, y1 - 3, Vg.Col(190, 150, 100), Vg.Col(140, 105, 70), 1);
                for (var x = x0 + 4; x < x1; x += 10)
                {
                    var hue = ((x * 0.013f) % 1 + 1) % 1;
                    var sway = MathF.Sin((t * 2) + x) * 0.8f;
                    v.Circle(x + sway, y0 + 1, 2.4f, Vg.Hsv(hue, 0.55f, 1));
                    v.Circle(x + 5 - sway, y1 - 1, 2.4f, Vg.Hsv((hue + 0.4f) % 1, 0.55f, 1));
                    v.Circle(x + sway, y0 + 1, 0.9f, Vg.Col(255, 230, 120));
                    v.Circle(x + 5 - sway, y1 - 1, 0.9f, Vg.Col(255, 230, 120));
                }

                break;
            case "gdec_path_gold":
                v.Rect(x0, y0 + 1, x1, y1 - 1, Vg.Col(235, 200, 90), Vg.Col(170, 130, 50), 1);
                for (var x = x0; x < x1; x += 16)
                    v.Line(x, y0 + 1, x, y1 - 1, Vg.Col(190, 150, 60), 1);
                v.Line(x0, mid, x1, mid, Vg.Col(190, 150, 60), 1);
                for (var x = x0 + 8; x < x1; x += 32)
                {
                    var tw = 0.5f + (0.5f * MathF.Sin((t * 2) + x));
                    v.Star(x, mid - 4, 1 + tw, Vg.Col(255, 250, 220, (int)(120 + (120 * tw))), t);
                }

                break;
            case "gdec_path_dirt":
                v.Rect(x0, y0 + 2, x1, y1 - 2, Vg.Col(185, 145, 95), Vg.Col(150, 112, 75), 1);
                for (var x = x0 + 6; x < x1; x += 17)
                    v.Circle(x, mid + ((int)(x / 17) % 3) - 1, 1.3f, Vg.Col(150, 120, 90));
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Un adorno suelto (barril, pozo, espantapájaros, hallazgos...) con la base en el origen.
    /// <paramref name="glow"/>: añade sus luces a las de la escena.
    /// </summary>
    public static void Object(Vg v, string id, float t, bool glow = true)
    {
        if (FindCatalog.Parse(id) is { Kind: FindKind.GardenDecor } found)
        {
            Found(v, found, t);
            return;
        }

        if (MoreObject(v, id, t, glow))
            return;

        switch (id)
        {
            case "gdec_barrel":
                v.Rect(-11, -26, 11, 0, Vg.Col(150, 100, 60), WoodDark, 1.3f);
                v.Rect(-12, -21, 12, -18, Vg.Col(110, 110, 120));
                v.Rect(-12, -7, 12, -4, Vg.Col(110, 110, 120));
                v.Ellipse(0, -26, 11, 3.5f, Vg.Col(90, 150, 200), WoodDark, 1.2f);
                v.Ellipse(-3, -26.5f, 3, 1, Vg.Col(220, 240, 255, 180));
                break;
            case "gdec_well":
                v.Rect(-18, -22, 18, 0, Vg.Col(165, 165, 170), Vg.Col(100, 100, 110), 1.3f);
                for (var x = -12; x <= 12; x += 12)
                    v.Line(x, -22, x, 0, Vg.Col(120, 120, 128), 1);
                v.Line(-18, -11, 18, -11, Vg.Col(120, 120, 128), 1);
                v.Ellipse(0, -22, 18, 4, Vg.Col(60, 70, 90), Vg.Col(100, 100, 110), 1.2f);
                v.Line(-15, -22, -15, -52, WoodDark, 2.6f);
                v.Line(15, -22, 15, -52, WoodDark, 2.6f);
                v.Tri(-24, -50, 24, -50, 0, -66, Vg.Col(175, 85, 70), Vg.Col(120, 55, 45), 1.2f);
                v.Line(0, -50, 0, -36 + (MathF.Sin(t) * 2), Vg.Col(120, 100, 80), 1);
                v.Rect(-4, -36 + (MathF.Sin(t) * 2), 4, -29 + (MathF.Sin(t) * 2), Wood, WoodDark, 1);
                break;
            case "gdec_pond":
                v.Ellipse(0, -6, 30, 9, Vg.Col(130, 130, 120), Vg.Col(100, 100, 95), 1.3f);
                v.Ellipse(0, -6, 26, 7, Vg.Col(70, 140, 190));
                v.Ellipse(-8, -7, 6, 2, Vg.Col(80, 160, 90));
                v.Circle(-6, -8, 1.6f, Vg.Col(245, 170, 200));
                var ring = (t * 0.6f) % 1;
                v.Ellipse(9, -5, 3 + (ring * 8), 1 + (ring * 2.5f), 0, Vg.Col(220, 240, 255, (int)(200 * (1 - ring))), 1);
                for (var i = 0; i < 3; i++)
                    v.Line(22 + (i * 3), -8, 23 + (i * 3) + MathF.Sin(t + i), -26 + (i * 3), Vg.Col(90, 140, 70), 1.6f);
                break;
            case "gdec_shed":
                v.Rect(-24, -40, 24, 0, Vg.Col(170, 120, 75), WoodDark, 1.3f);
                for (var x = -18; x <= 18; x += 6)
                    v.Line(x, -40, x, 0, Vg.Col(140, 98, 60), 0.9f);
                v.Tri(-30, -40, 30, -40, 0, -62, Vg.Col(90, 120, 90), Vg.Col(60, 85, 60), 1.3f);
                v.Rect(-8, -24, 8, 0, Vg.Col(110, 75, 45), WoodDark, 1.2f);
                v.Circle(5, -12, 1.2f, Vg.Col(230, 200, 120));
                v.Rect(12, -32, 20, -24, Vg.Mix(Vg.Col(140, 170, 200), Vg.Col(255, 210, 120), 0.5f), WoodDark, 1);
                if (glow)
                    ScenePainter.AddLight(v.P(16, -28), 3 * v.Scale, Vg.Col(255, 210, 120));
                break;
            case "gdec_birdhouse":
            {
                v.Line(0, 0, 0, -40, WoodDark, 3);
                v.Rect(-10, -58, 10, -40, Vg.Col(120, 170, 210), Vg.Col(70, 110, 150), 1.2f);
                v.Tri(-13, -58, 13, -58, 0, -70, Vg.Col(200, 90, 80), Vg.Col(140, 60, 50), 1.2f);
                v.Circle(0, -50, 3.2f, Vg.Col(50, 40, 40));
                var hop = MathF.Abs(MathF.Sin(t * 3)) * 2;
                v.Ellipse(12, -42 - hop, 4, 3, Vg.Col(250, 200, 70), Vg.Col(160, 120, 40), 1);
                v.Circle(15, -44 - hop, 2.4f, Vg.Col(250, 200, 70));
                v.Tri(17, -44.5f - hop, 17, -43 - hop, 19.5f, -43.8f - hop, Vg.Col(240, 140, 50));
                break;
            }

            case "gdec_beehive":
                v.Line(-12, 0, -12, -12, WoodDark, 2.5f);
                v.Line(12, 0, 12, -12, WoodDark, 2.5f);
                v.Rect(-15, -15, 15, -12, Wood);
                for (var i = 0; i < 4; i++)
                    v.Ellipse(0, -18 - (i * 6), 13 - (i * 2.5f), 4, Vg.Col(225, 180, 90), Vg.Col(160, 120, 50), 1);
                v.Circle(0, -20, 2.5f, Vg.Col(70, 50, 30));
                for (var i = 0; i < 3; i++)
                {
                    var a = (t * (2 + i)) + (i * 2);
                    var bx = MathF.Cos(a) * (16 + (i * 4));
                    var by = -26 + (MathF.Sin(a * 1.5f) * 9);
                    v.Ellipse(bx, by, 2.2f, 1.6f, Vg.Col(250, 200, 50));
                    v.Line(bx - 0.5f, by - 1.5f, bx - 0.5f, by + 1.5f, Vg.Col(40, 30, 20), 0.8f);
                    v.Ellipse(bx, by - 2, 1.6f, 1, Vg.Col(230, 240, 255, 200));
                }

                break;
            case "gdec_windmill":
            {
                Span<Vector2> tower = stackalloc Vector2[] { new(-12, 0), new(12, 0), new(7, -64), new(-7, -64) };
                v.Poly(tower, Vg.Col(235, 225, 205), Vg.Col(150, 135, 115), 1.3f);
                v.Rect(-4, -14, 4, 0, Vg.Col(140, 95, 60), WoodDark, 1);
                v.Tri(-10, -64, 10, -64, 0, -76, Vg.Col(180, 80, 70), Vg.Col(120, 55, 45), 1.2f);
                var hub = new Vector2(0, -64);
                for (var i = 0; i < 4; i++)
                {
                    var a = (t * 1.2f) + (i * MathF.PI / 2);
                    var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                    var perp = new Vector2(-dir.Y, dir.X);
                    var a0 = hub + (dir * 4);
                    var a1 = hub + (dir * 34);
                    Span<Vector2> blade = stackalloc Vector2[] { a0, a1, a1 + (perp * 8), a0 + (perp * 5) };
                    v.Poly(blade, Vg.Col(250, 245, 235, 230), Vg.Col(140, 120, 100), 1);
                }

                v.Circle(hub.X, hub.Y, 3, WoodDark);
                break;
            }

            case "gdec_chocobo":
            {
                var bob = MathF.Sin(t * 2) * 1;
                var yellow = Vg.Col(250, 215, 80);
                var line = Vg.Col(170, 130, 40);
                v.Line(-4, 0, -5, -14, Vg.Col(230, 150, 60), 2.4f);
                v.Line(5, 0, 6, -14, Vg.Col(230, 150, 60), 2.4f);
                v.Ellipse(0, -24 + bob, 16, 13, yellow, line, 1.3f);
                v.Tri(-14, -28 + bob, -26, -36 + bob, -16, -20 + bob, yellow, line, 1);
                v.Curve(8, -32 + bob, 10, -44 + bob, 8, -50 + bob, yellow, 7);
                v.Circle(9, -52 + bob, 8, yellow, line, 1.3f);
                v.Tri(15, -54 + bob, 15, -49 + bob, 23, -51 + bob, Vg.Col(240, 160, 60), Vg.Col(170, 100, 40), 1);
                v.Circle(11, -54 + bob, 1.5f, Ink);
                v.Tri(5, -59 + bob, 9, -60 + bob, 4, -66 + bob, yellow, line, 1);
                v.Ellipse(-2, -22 + bob, 7, 5, Vg.Lighten(yellow, 0.2f));
                break;
            }

            case "gdec_sign":
                v.Line(0, 0, 0, -30, WoodDark, 3);
                v.Rect(-20, -40, 20, -24, Vg.Col(190, 145, 90), WoodDark, 1.3f);
                v.Text(-14, -38.5f, "Kupo!", Vg.Col(90, 55, 30), 11);
                break;
            case "gdec_sunflower":
                for (var i = 0; i < 3; i++)
                {
                    var x = -10 + (i * 10);
                    var h = 44 + ((i % 2) * 12);
                    var sway = MathF.Sin((t * 1.4f) + i) * 2;
                    v.Curve(x, 0, x + sway, -h / 2, x + (sway * 1.5f), -h, Vg.Col(80, 150, 70), 2);
                    Leaf(v, x, -h * 0.4f, 8, i % 2 == 0 ? -0.4f : MathF.PI + 0.4f, Vg.Col(80, 150, 70));
                    for (var p = 0; p < 10; p++)
                    {
                        var a = p * MathF.Tau / 10;
                        v.Ellipse(x + (sway * 1.5f) + (MathF.Cos(a) * 6), -h + (MathF.Sin(a) * 6), 3, 3, Vg.Col(250, 205, 50));
                    }

                    v.Circle(x + (sway * 1.5f), -h, 4.5f, Vg.Col(120, 80, 40));
                }

                break;
            case "gdec_scarecrow":
            case "gdec_scarecrow_mog":
            {
                var sway = MathF.Sin(t * 1.2f) * 0.05f;
                var w = v;
                w.Rotation = sway;
                w.Line(0, 0, 0, -58, WoodDark, 3);
                w.Line(-22, -42, 22, -42, WoodDark, 2.6f);
                Span<Vector2> shirt = stackalloc Vector2[] { new(-18, -46), new(18, -46), new(12, -20), new(-12, -20) };
                w.Poly(shirt, id == "gdec_scarecrow_mog" ? Vg.Col(170, 90, 160) : Vg.Col(90, 120, 180), Ink, 1.2f);
                w.Line(-22, -42, -26, -36, Vg.Col(230, 200, 110), 1.5f);
                w.Line(22, -42, 26, -36, Vg.Col(230, 200, 110), 1.5f);
                if (id == "gdec_scarecrow_mog")
                {
                    w.Circle(0, -56, 11, Vg.Col(252, 246, 238), Ink, 1.3f);
                    w.Ellipse(-4, -57, 1.4f, 2, Ink);
                    w.Ellipse(4, -57, 1.4f, 2, Ink);
                    w.Line(0, -67, 0, -74, Ink, 1.2f);
                    w.Circle(0, -77, 4.5f, Vg.Col(225, 70, 80), Ink, 1.1f);
                    w.Ellipse(-11, -64, 3, 6, Vg.Col(252, 246, 238), Ink, 1);
                    w.Ellipse(11, -64, 3, 6, Vg.Col(252, 246, 238), Ink, 1);
                }
                else
                {
                    w.Circle(0, -54, 9, Vg.Col(235, 215, 160), Ink, 1.2f);
                    w.Line(-4, -55, -2, -53, Ink, 1.2f);
                    w.Line(-2, -55, -4, -53, Ink, 1.2f);
                    w.Line(2, -55, 4, -53, Ink, 1.2f);
                    w.Line(4, -55, 2, -53, Ink, 1.2f);
                    w.Ellipse(0, -61, 16, 3, Vg.Col(200, 160, 80), Vg.Col(150, 110, 50), 1);
                    w.Ellipse(0, -65, 8, 5, Vg.Col(200, 160, 80), Vg.Col(150, 110, 50), 1);
                }

                break;
            }

            case "gdec_watertower":
                v.Line(-12, 0, -9, -40, WoodDark, 2.6f);
                v.Line(12, 0, 9, -40, WoodDark, 2.6f);
                v.Line(-11, -14, 11, -26, WoodDark, 1.4f);
                v.Line(11, -14, -11, -26, WoodDark, 1.4f);
                v.Rect(-15, -62, 15, -40, Vg.Col(140, 100, 65), WoodDark, 1.3f);
                v.Rect(-16, -56, 16, -53, Vg.Col(110, 110, 120));
                v.Rect(-16, -46, 16, -43, Vg.Col(110, 110, 120));
                v.Tri(-18, -62, 18, -62, 0, -74, Vg.Col(90, 120, 160), Vg.Col(60, 85, 120), 1.2f);
                v.Line(15, -44, 22, -44, Vg.Col(110, 110, 120), 2);
                var drip = (t * 1.5f) % 1;
                v.Ellipse(22, -42 + (drip * 40), 1.4f, 2.2f, Vg.Col(110, 180, 245, (int)(220 * (1 - drip))));
                break;
            case "gdec_rainbow":
                for (var i = 0; i < 6; i++)
                    v.Arc(0, 0, 34 - (i * 3.5f), 40 - (i * 3.5f), MathF.PI, MathF.Tau, Vg.Hsv(i / 6.5f, 0.55f, 1, 210), 3.4f);
                v.Ellipse(-30, -2, 9, 5, Vg.Col(250, 250, 255, 230));
                v.Ellipse(30, -2, 9, 5, Vg.Col(250, 250, 255, 230));
                if (glow)
                    ScenePainter.AddLight(v.P(0, -30), 3 * v.Scale, Vg.Col(255, 240, 200));
                break;
            case "gdec_mandrake_statue":
            {
                var bob = MathF.Sin(t * 2) * 0.8f;
                v.Rect(-14, -10, 14, 0, Vg.Col(160, 160, 170), Vg.Col(100, 100, 110), 1.2f);
                v.Ellipse(0, -26 + bob, 14, 16, Vg.Col(225, 190, 140), Vg.Col(150, 115, 80), 1.3f);
                for (var i = 0; i < 4; i++)
                    Leaf(v, 0, -40 + bob, 16, -MathF.PI * (0.25f + (i * 0.17f)), Vg.Col(80, 160, 70));
                v.Circle(-5, -28 + bob, 1.8f, Ink);
                v.Circle(5, -28 + bob, 1.8f, Ink);
                v.Ellipse(0, -21 + bob, 3, 2.2f, Vg.Col(150, 70, 70));
                v.Line(-13, -24 + bob, -20, -30 + bob, Vg.Col(225, 190, 140), 3);
                v.Line(13, -24 + bob, 20, -30 + bob, Vg.Col(225, 190, 140), 3);
                break;
            }

            case "gdec_nuttree":
            {
                var sway = MathF.Sin(t * 1.2f) * 1.2f;
                v.Rect(-4, -34, 4, 0, Vg.Col(130, 85, 50), WoodDark, 1);
                v.Circle(-10 + sway, -44, 13, Vg.Col(90, 160, 80), Vg.Col(60, 110, 55), 1);
                v.Circle(10 + sway, -46, 13, Vg.Col(100, 170, 85), Vg.Col(60, 110, 55), 1);
                v.Circle(sway, -58, 14, Vg.Col(110, 180, 90), Vg.Col(60, 110, 55), 1);
                foreach (var (x, y) in new[] { (-12f, -42f), (8f, -50f), (2f, -62f), (14f, -40f) })
                {
                    v.Ellipse(x + sway, y, 3, 3.5f, Vg.Col(170, 110, 55), Ink, 0.8f);
                    v.Ellipse(x + sway, y - 2.5f, 3, 1.4f, Vg.Col(120, 75, 38));
                }

                v.Ellipse(-14, -1, 3, 3.5f, Vg.Col(170, 110, 55), Ink, 0.8f);
                break;
            }

            case "gdec_fountain":
            {
                v.Ellipse(0, -4, 26, 7, Vg.Col(190, 190, 200), Vg.Col(120, 120, 130), 1.3f);
                v.Ellipse(0, -6, 21, 4, Vg.Col(120, 190, 235));
                v.Rect(-4, -34, 4, -6, Vg.Col(205, 205, 212), Vg.Col(120, 120, 130), 1);
                v.Ellipse(0, -34, 12, 4, Vg.Col(205, 205, 212), Vg.Col(120, 120, 130), 1);
                v.Ellipse(0, -35, 9, 2.4f, Vg.Col(140, 205, 240));
                for (var i = 0; i < 6; i++)
                {
                    var f = ((t * 0.9f) + (i / 6f)) % 1;
                    var side = i % 2 == 0 ? -1 : 1;
                    v.Circle(side * (3 + (f * 14)), -40 + (f * f * 36) - (f * 8), 1.4f, Vg.Col(170, 225, 255, (int)(230 * (1 - f))));
                }

                if (glow)
                    ScenePainter.AddLight(v.P(0, -36), 3 * v.Scale, Vg.Col(150, 215, 255));
                break;
            }

            case "gdec_balloon":
            {
                var bob = MathF.Sin(t * 0.8f) * 3;
                v.Ellipse(0, -2, 10, 3, Vg.Col(0, 0, 0, 40));
                v.Line(-8, -74 + bob, -6, -42 + bob, Ink, 1);
                v.Line(8, -74 + bob, 6, -42 + bob, Ink, 1);
                v.Rect(-8, -42 + bob, 8, -30 + bob, Wood, WoodDark, 1.2f);
                v.Circle(0, -92 + bob, 22, Vg.Col(252, 248, 242), Ink, 1.3f);
                v.Arc(0, -92 + bob, 22, 22, MathF.PI * 0.15f, MathF.PI * 0.85f, Vg.Col(230, 70, 90), 4);
                v.Circle(-7, -94 + bob, 1.8f, Ink);
                v.Circle(7, -94 + bob, 1.8f, Ink);
                v.Ellipse(-21, -104 + bob, 5, 8, Vg.Col(190, 160, 230), Ink, 1);
                v.Ellipse(21, -104 + bob, 5, 8, Vg.Col(190, 160, 230), Ink, 1);
                v.Line(0, -114 + bob, 0, -119 + bob, Ink, 1.2f);
                v.Circle(0, -122 + bob, 4, Vg.Col(230, 60, 80), Ink, 1);
                break;
            }

            case "gdec_starlights":
            {
                v.Line(0, 0, 0, -50, Vg.Col(60, 55, 70), 2.4f);
                v.Curve(0, -48, 8, -52, 12, -46, Vg.Col(60, 55, 70), 1.6f);
                var tw = 0.8f + (0.2f * MathF.Sin(t * 3));
                v.Star(12, -40, 6 * tw, Vg.Col(255, 230, 120), MathF.Sin(t) * 0.2f);
                v.Star(12, -40, 3 * tw, Vg.Col(255, 250, 220), MathF.Sin(t) * 0.2f);
                if (glow)
                    ScenePainter.AddLight(v.P(12, -40), 4 * v.Scale, Vg.Col(255, 225, 130));
                break;
            }

            case "gdec_lanterns":
                v.Line(0, 0, 0, -48, Vg.Col(60, 55, 60), 2.6f);
                v.Line(0, -46, 10, -46, Vg.Col(60, 55, 60), 2);
                v.Line(10, -46, 10, -42, Vg.Col(60, 55, 60), 1);
                v.Ellipse(10, -36, 5, 6.5f, Vg.Col(245, 150, 70), Vg.Col(150, 80, 40), 1);
                if (glow)
                    ScenePainter.AddLight(v.P(10, -36), 4 * v.Scale, Vg.Col(255, 190, 110));
                break;
            case "gdec_fairylights":
                for (var i = 0; i < 6; i++)
                {
                    var x = -25 + (i * 10);
                    var y = -30 + (MathF.Sin(i * 0.9f) * 3);
                    if (i > 0)
                        v.Line(x - 10, -30 + (MathF.Sin((i - 1) * 0.9f) * 3), x, y, Vg.Col(60, 70, 60), 1);
                    v.Circle(x, y + 3, 2.4f, Vg.Hsv(i * 0.17f % 1, 0.6f, 1));
                }

                break;
            case "gdec_crystal_lamps":
            {
                v.Rect(-6, -12, 6, 0, Vg.Col(150, 150, 165), Vg.Col(100, 100, 115), 1);
                var pulse = 0.6f + (0.4f * MathF.Sin(t * 2));
                Span<Vector2> gem = stackalloc Vector2[] { new(0, -36), new(7, -22), new(0, -12), new(-7, -22) };
                v.Poly(gem, Vg.Col(130, 210, 255, (int)(170 + (70 * pulse))), Vg.Col(60, 120, 200), 1.2f);
                v.Line(-2, -30, -4, -22, Vg.Col(255, 255, 255, 180), 1);
                if (glow)
                    ScenePainter.AddLight(v.P(0, -24), 4.5f * v.Scale, Vg.Col(140, 210, 255));
                break;
            }
        }
    }

    /// <summary>Adornos encontrados en los mapas: parterre, estatua de moogle o seto recortado, con el color del mapa.</summary>
    private static void Found(Vg v, FindInfo f, float t)
    {
        var col = Vg.Hsv(f.Hue, 0.55f, 0.95f);
        switch (f.Variant)
        {
            case 0:
                v.Ellipse(0, -4, 26, 8, Vg.Col(120, 85, 55), Vg.Col(90, 60, 40), 1.2f);
                for (var i = 0; i < 9; i++)
                {
                    var x = -20 + (i * 5);
                    var y = -7 - ((i % 3) * 2);
                    var sway = MathF.Sin((t * 2) + i) * 0.8f;
                    v.Line(x, -3, x + sway, y, Vg.Col(80, 150, 70), 1.2f);
                    v.Circle(x + sway, y, 3, i % 2 == 0 ? col : Vg.Hsv((f.Hue + 0.12f) % 1, 0.4f, 1));
                    v.Circle(x + sway, y, 1, Vg.Col(255, 235, 130));
                }

                break;
            case 1:
            {
                var stone = Vg.Mix(Vg.Col(190, 190, 195), col, 0.35f);
                var line = Vg.Darken(stone, 0.4f);
                v.Rect(-14, -10, 14, 0, Vg.Darken(stone, 0.15f), line, 1.2f);
                v.Ellipse(0, -22, 11, 12, stone, line, 1.2f);
                v.Circle(0, -40, 12, stone, line, 1.2f);
                v.Ellipse(-14, -46, 3, 7, stone, line, 1);
                v.Ellipse(14, -46, 3, 7, stone, line, 1);
                v.Line(0, -52, 0, -58, line, 1.3f);
                v.Circle(0, -61, 4, col, line, 1);
                v.Ellipse(-4, -41, 1.3f, 2, line);
                v.Ellipse(4, -41, 1.3f, 2, line);
                break;
            }

            default:
            {
                var green = Vg.Col(70, 140, 75);
                v.Rect(-8, -8, 8, 0, Vg.Col(170, 95, 70), Vg.Col(120, 65, 45), 1.2f);
                v.Ellipse(0, -22, 13, 14, green, Vg.Darken(green, 0.3f), 1.2f);
                v.Circle(0, -42, 12, Vg.Lighten(green, 0.08f), Vg.Darken(green, 0.3f), 1.2f);
                v.Ellipse(-13, -48, 3.5f, 7, green);
                v.Ellipse(13, -48, 3.5f, 7, green);
                v.Line(0, -54, 0, -59, Vg.Darken(green, 0.3f), 1.3f);
                v.Circle(0, -62, 4.5f, col, Vg.Darken(col, 0.4f), 1);
                for (var i = 0; i < 4; i++)
                    v.Circle(-8 + (i * 5), -26 + ((i % 2) * 6), 1.8f, col);
                break;
            }
        }
    }

    /// <summary>Icono de un adorno del huerto en un cuadro (para la tienda y las listas).</summary>
    public static void DecorIcon(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float t)
    {
        var size = max - min;
        dl.AddRectFilledMultiColor(min, max, Vg.Col(170, 215, 245), Vg.Col(170, 215, 245), Vg.Col(120, 180, 100), Vg.Col(120, 180, 100));
        dl.PushClipRect(min, max, true);
        var item = Catalog.Get(id);
        var slot = item?.GardenSlot ?? GardenSlot.Left;
        var v = new Vg(dl, new Vector2(min.X + (size.X / 2), max.Y - (size.Y * 0.1f)), size.Y / 80f);
        switch (slot)
        {
            case GardenSlot.Fence:
                v.Scale = size.Y / 40f;
                Fence(v, id, -30, 30, 0, t, glow: false);
                break;
            case GardenSlot.Path:
                v.Scale = size.Y / 40f;
                Path(v, id, -30, 30, -18, -2, t);
                break;
            default:
                if (id is "gdec_pond" or "gdec_fairylights")
                    v.Scale = size.Y / 50f;
                Object(v, id, t, glow: false);
                break;
        }

        dl.PopClipRect();
        dl.AddRect(min, max, Vg.Col(0, 0, 0, 120), 3, ImDrawFlags.None, 1);
    }
}
