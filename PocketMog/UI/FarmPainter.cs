using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Iconos de las habilidades del huerto, en la misma placa de metal y cristal que las de los combates.</summary>
internal static class FarmPainter
{
    private static readonly uint L = MogPainter.Line;

    private static uint C(int r, int g, int b, int a = 255) => Vg.Col(r, g, b, a);

    public static void Icon(ImDrawListPtr dl, Vector2 min, float size, SkillDef skill, uint tint, float t, bool open)
    {
        AbilityPainter.Tile(dl, min, size, open ? tint : C(128, 124, 136), skill.Capstone ? C(250, 206, 96) : C(200, 164, 120), open);
        var v = new Vg(dl, min + new Vector2(size / 2), size / 44);
        dl.PushClipRect(min + new Vector2(size * 0.07f), min + new Vector2(size * 0.93f), true);
        Picture(v, skill.Id, t);
        dl.PopClipRect();
        if (open)
            return;

        // Sin aprender: apagado y con un candado pequeño, para que se siga viendo lo que es.
        dl.AddRectFilled(min, min + new Vector2(size), C(52, 46, 60, 128), size * 0.2f);
        AbilityPainter.Lock(new Vg(dl, min + new Vector2(size * 0.8f, size * 0.79f), size / 72));
    }

    private static void Leaf(Vg v, float x, float y, float turn, float len, uint col)
    {
        var k = v.At(new Vector2(x, y), turn);
        k.Ellipse(len * 0.5f, 0, len * 0.52f, len * 0.26f, col, L, 1.3f);
        k.Line(1, 0, len * 0.86f, 0, Vg.Darken(col, 0.3f), 1);
        k.Ellipse(len * 0.45f, -len * 0.1f, len * 0.26f, len * 0.06f, Vg.Lighten(col, 0.35f));
    }

    private static void Soil(Vg v, float y)
    {
        Craft.Round(v, -15, y, 15, y + 9, 4, C(126, 82, 58), L, 1.6f);
        Craft.Round(v, -13.4f, y + 1.2f, 13.4f, y + 3.6f, 1.2f, C(164, 112, 76));
        foreach (var (x, dy) in new[] { (-8f, 6f), (-1f, 5.4f), (6f, 6.6f), (11f, 5f) })
            v.Circle(x, y + dy, 0.9f, C(196, 148, 104));
    }

    private static void Ladybug(Vg v, float t)
    {
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 2, -10, s * 4, -15, s * 8, -15 + MathF.Sin(t * 4), L, 1.5f);
            v.Circle(s * 8, -15 + MathF.Sin(t * 4), 1.5f, L);
            for (var i = 0; i < 3; i++)
                v.Line(s * 10, -2 + (i * 5), s * 15, -4 + (i * 6), L, 1.7f);
        }

        v.Circle(0, -8, 6.6f, C(66, 54, 70), L, 1.5f);
        v.Ellipse(0, 3, 12.4f, 12, C(232, 74, 70), L, 1.8f);
        v.Ellipse(-3.6f, -2.4f, 5.6f, 3.4f, C(255, 146, 128, 170));
        v.Line(0, -9, 0, 14.6f, L, 1.6f);
        foreach (var (x, y, r) in new[] { (-6f, 1f, 2.3f), (6f, 1f, 2.3f), (-5f, 8.4f, 2f), (5f, 8.4f, 2f), (0f, -5f, 2f) })
            v.Circle(x, y, r, C(58, 42, 56));
        foreach (var s in new[] { -1, 1 })
        {
            v.Circle(s * 3, -10, 2, C(255, 255, 255));
            v.Circle(s * 3, -9.7f, 1.1f, C(40, 32, 46));
        }
    }

    private static void Picture(Vg v, string id, float t)
    {
        var sway = MathF.Sin(t * 1.8f) * 0.09f;
        switch (id)
        {
            case "g_roots":
                // Brote con las raíces a la vista.
                foreach (var (x, y, d) in new[] { (-9f, 15f, -5f), (0f, 17f, 1f), (9f, 15f, 5f) })
                {
                    v.Curve(0, 3, d, 9, x, y, L, 3.8f);
                    v.Curve(0, 3, d, 9, x, y, C(236, 208, 160), 2);
                }

                v.Line(0, 5, 0, -7, L, 4);
                v.Line(0, 5, 0, -7, C(120, 190, 92), 2.2f);
                Leaf(v, 0, -5, -2.5f - sway, 15, C(124, 206, 98));
                Leaf(v, 0, -6, -0.6f + sway, 15, C(150, 222, 112));
                Craft.Round(v, -14, 1, 14, 5, 2, C(126, 82, 58), L, 1.4f);
                break;
            case "g_soil":
                Soil(v, 6);
                AbilityPainter.Drop(v.At(new Vector2(0, -5 + (sway * 9)), 0, 0.95f), C(96, 172, 246));
                break;
            case "g_healthy":
                AbilityPainter.Shield(v, C(104, 190, 104));
                Leaf(v, -4, 6, -1 + sway, 14, C(226, 250, 190));
                break;
            case "g_sunmoon":
                for (var i = 0; i < 8; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 8) + (t * 0.4f));
                    v.Line(-5 + (c * 10), -4 + (s * 10), -5 + (c * 13.4f), -4 + (s * 13.4f), C(255, 206, 86), 2.4f);
                }

                v.Circle(-5, -4, 8.4f, C(255, 214, 92), L, 1.6f);
                v.Circle(-7, -6.4f, 3, C(255, 244, 190));
                GardenPainter.Crescent(v, 8, 7, 9, C(206, 214, 255));
                v.Star(14, -9, 3.4f + MathF.Sin(t * 3), C(255, 255, 240));
                break;
            case "g_compost":
                GardenPainter.Sack(v.At(new Vector2(0, 1), sway * 0.4f, 1.6f), C(188, 140, 92));
                break;
            case "g_nophica":
                for (var i = 0; i < 6; i++)
                    Leaf(v, 0, 0, (i * MathF.Tau / 6) + (t * 0.15f), 18, i % 2 == 0 ? C(124, 206, 98) : C(166, 226, 122));
                AbilityPainter.Star(v, 10, C(255, 222, 110));
                break;
            case "m_haggle":
                AbilityPainter.Coin(v.At(new Vector2(-5, 6), 0, 0.72f), t);
                AbilityPainter.Coin(v.At(new Vector2(6, -4), 0, 0.72f), t + 1);
                break;
            case "m_seeds":
                // Sobre de semillas con la etiqueta del descuento.
                var pack = v.At(new Vector2(-3, 0), -0.12f);
                Craft.Round(pack, -10, -14, 10, 14, 2, C(250, 240, 214), L, 1.7f);
                Craft.Round(pack, -10, -14, 10, -8, 2, C(118, 190, 100), L, 1.3f);
                Leaf(pack, 0, 5, -2.2f, 9, C(124, 206, 98));
                Leaf(pack, 0, 5, -0.9f, 9, C(150, 222, 112));
                v.Circle(10, 9, 7, C(238, 92, 88), L, 1.5f);
                v.Line(7.4f, 11.6f, 12.6f, 6.4f, C(255, 248, 236), 1.5f);
                v.Circle(7.8f, 6.8f, 1.5f, C(255, 248, 236));
                v.Circle(12.2f, 11.2f, 1.5f, C(255, 248, 236));
                break;
            case "m_eye":
                AbilityPainter.Eye(v, C(120, 190, 96));
                v.Star(13, -11, 4 + MathF.Sin(t * 3), C(255, 246, 200));
                break;
            case "m_abundant":
                v.Circle(-6, -5, 5.4f, C(232, 92, 82), L, 1.4f);
                v.Circle(1, -8, 5.8f, C(250, 176, 74), L, 1.4f);
                v.Circle(8, -5, 5, C(150, 206, 96), L, 1.4f);
                GardenPainter.Basket(v.At(new Vector2(0, 4), 0, 1.35f));
                break;
            case "m_brand":
                AchievementPainter.Rosette(v.At(new Vector2(0, -1), 0, 0.92f), C(236, 112, 96));
                break;
            case "m_king":
                AchievementPainter.Crown(v.At(new Vector2(0, 2)));
                break;
            case "e_hands":
                AbilityPainter.Fist(v, C(110, 178, 104));
                break;
            case "e_can":
                GardenPainter.WateringCan(v.At(new Vector2(3, 1), 0, 0.85f), -0.18f + sway);
                break;
            case "e_light":
                MogPainter.Feather(v, new Vector2(-12, 14), new Vector2(12, -13), 9, C(250, 250, 255), L, 1.5f, C(170, 186, 214));
                break;
            case "e_learn":
                AchievementPainter.Book(v.At(new Vector2(0, -1), 0, 1.05f), C(92, 146, 226));
                break;
            case "e_happy":
                v.Circle(0, 0, 14.6f, C(255, 214, 92), L, 1.8f);
                v.Ellipse(-4, -6, 6.4f, 4, C(255, 242, 180, 190));
                v.Arc(-5, -1.4f, 2.8f, 3, 3.3f, 6.1f, L, 2);
                v.Arc(5, -1.4f, 2.8f, 3, 3.3f, 6.1f, L, 2);
                v.Arc(0, 3, 6, 5, 0.15f, 3, L, 2.2f);
                v.Ellipse(-9, 3.4f, 2.6f, 1.7f, C(250, 140, 120, 200));
                v.Ellipse(9, 3.4f, 2.6f, 1.7f, C(250, 140, 120, 200));
                break;
            case "p_hammer":
                GardenPainter.Hammer(v.At(new Vector2(4, -6), 0, 0.95f), 0.6f + (sway * 2));
                break;
            case "p_ladybug":
                Ladybug(v.At(Vector2.Zero, sway), t);
                break;
            case "p_worms":
                Soil(v, 6);
                for (var pass = 0; pass < 2; pass++)
                {
                    var (col, thick) = pass == 0 ? (L, 9f) : (C(244, 152, 150), 6.2f);
                    v.Curve(-9, 9, -11, -12, -1, -4, col, thick);
                    v.Curve(-1, -4, 6, 2, 9, -9 + (sway * 12), col, thick);
                    v.Circle(9, -9 + (sway * 12), thick / 2, col);
                }

                v.Circle(8, -10 + (sway * 12), 1.1f, L);
                v.Circle(11, -9.6f + (sway * 12), 1.1f, L);
                break;
            case "p_calm":
                AbilityPainter.Shield(v, C(172, 124, 206));
                Leaf(v, -5, 5, -0.8f, 14, C(124, 206, 98));
                break;
            case "p_hunter":
                Ladybug(v.At(new Vector2(0, 1), 0, 0.62f), t);
                AbilityPainter.Reticle(v, C(250, 210, 110));
                break;
            case "p_guardian":
                AbilityPainter.Dragon(v, C(112, 196, 120), t);
                break;
            default:
                AbilityPainter.Bolt(v, C(255, 222, 96));
                break;
        }
    }
}
