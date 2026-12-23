using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Dibujos del árbol de habilidades y de la ficha: emblemas de las clases, iconos de la rama del viajero, cadenas y estandartes.</summary>
internal static class TreePainter
{
    private static readonly uint L = MogPainter.Line;

    private static uint C(int r, int g, int b, int a = 255) => Vg.Col(r, g, b, a);

    /// <summary>Emblema de una clase, en su placa.</summary>
    public static void Emblem(ImDrawListPtr dl, Vector2 min, float size, Role role, uint tint, float t, bool lit = true)
    {
        AbilityPainter.Tile(dl, min, size, lit ? tint : Vg.Mix(tint, C(110, 104, 112), 0.55f), lit ? C(246, 206, 108) : C(170, 160, 150), lit);
        var v = new Vg(dl, min + new Vector2(size / 2), size / 44);
        switch (role)
        {
            case Role.Tank:
                AbilityPainter.Shield(v.At(Vector2.Zero, 0, 0.92f), C(96, 150, 236));
                AbilityPainter.Sword(v.At(new Vector2(0, 1), 0.62f, 0.62f), C(214, 224, 240));
                break;
            case Role.Healer:
                // Bastón con hojas y corazón.
                v.Line(-9, 15, 5, -6, L, 5.4f);
                v.Line(-9, 15, 5, -6, C(166, 108, 76), 3.2f);
                v.At(new Vector2(-1, 3), -0.9f).Ellipse(0, -5, 3, 6, C(130, 214, 120), L, 1.2f);
                v.Circle(7, -8, 9.4f, C(255, 246, 226), L, 1.6f);
                v.Heart(7, -8, 6.6f, C(244, 104, 132));
                v.Circle(4.4f, -11, 1.8f, C(255, 255, 255, 190));
                break;
            case Role.Melee:
                AbilityPainter.Sword(v.At(new Vector2(1, 0), 0.75f, 0.92f), C(222, 230, 242));
                AbilityPainter.Sword(v.At(new Vector2(-1, 0), -0.75f, 0.92f), C(250, 206, 190));
                break;
            case Role.Ranged:
                v.Arc(-3, 0, 14, 16, -1.3f, 1.3f, L, 6);
                v.Arc(-3, 0, 14, 16, -1.3f, 1.3f, C(188, 122, 74), 3.6f);
                v.Line(1, -15.4f, 1, 15.4f, C(250, 246, 230), 1.6f);
                AbilityPainter.Arrow(v.At(new Vector2(0, 0), 0, 0.95f), C(238, 104, 92));
                break;
            default:
                v.Line(-11, 15, 4, -5, L, 5.4f);
                v.Line(-11, 15, 4, -5, C(110, 74, 128), 3.2f);
                AbilityPainter.Star(v.At(new Vector2(6, -7), MathF.Sin(t * 1.4f) * 0.12f), 12, C(255, 222, 110));
                for (var i = 0; i < 3; i++)
                {
                    var (s, c) = MathF.SinCos((t * 1.6f) + (i * 2.1f));
                    v.Star(6 + (c * 14), -7 + (s * 10), 2.6f, C(214, 180, 255));
                }

                break;
        }
    }

    /// <summary>Icono de una habilidad del árbol: el de la que desbloquea para los combates o, en la rama del viajero, el suyo.</summary>
    public static void Node(ImDrawListPtr dl, Vector2 min, float size, AdvSkillDef s, float t, bool open)
    {
        if (CombatSkills.Get(s.Id) is { } fight)
        {
            AbilityPainter.Icon(dl, min, size, fight, t, open);
            return;
        }

        var tint = s.Id switch
        {
            "trv_xp" => C(226, 176, 92),
            "trv_food" => C(150, 196, 108),
            "trv_stamina" => C(120, 190, 232),
            "trv_loot" => C(236, 142, 106),
            _ => C(196, 146, 244),
        };
        AbilityPainter.Tile(dl, min, size, open ? tint : C(128, 124, 136), C(200, 164, 120), open);
        var v = new Vg(dl, min + new Vector2(size / 2), size / 44);
        switch (s.Id)
        {
            case "trv_xp":
                // Mapa enrollado con su camino.
                Craft.Block(v, -14, -10, 14, 11, 2, C(250, 230, 184), 1.8f, false);
                Craft.Round(v, -17, -12, -11, 13, 3, C(226, 188, 128), L, 1.6f);
                Craft.Round(v, 11, -12, 17, 13, 3, C(226, 188, 128), L, 1.6f);
                for (var i = 0; i < 5; i++)
                    v.Circle(-7 + (i * 3.4f), 6 - (MathF.Sin(i * 1.1f) * 5) - (i * 1.2f), 1.3f, C(178, 96, 74));
                v.Line(5, -6, 10, -1, C(220, 70, 70), 2.4f);
                v.Line(10, -6, 5, -1, C(220, 70, 70), 2.4f);
                break;
            case "trv_food":
                // Mochila repleta.
                v.Ellipse(-4, -12, 6, 5, C(240, 196, 118), L, 1.6f);
                v.Circle(5, -12, 5, C(232, 92, 86), L, 1.6f);
                v.Line(5, -17, 7, -20, C(96, 150, 80), 2.4f);
                Craft.Block(v, -14, -9, 14, 16, 6, C(176, 112, 72), 1.9f);
                Craft.Block(v, -9, 3, 9, 13, 3, C(206, 142, 92), 1.4f);
                Craft.Round(v, -14, -10, 14, -1, 5, C(146, 90, 60), L, 1.6f);
                Craft.Block(v, -3, -4, 3, 3, 1.4f, C(250, 206, 96), 1.2f);
                break;
            case "trv_stamina":
                // Bota con alas.
                for (var i = 0; i < 3; i++)
                    v.At(new Vector2(-6, -4 + (i * 4)), -2.4f + (i * 0.35f) + (MathF.Sin(t * 5) * 0.12f)).Ellipse(8, 0, 8.4f - i, 3, C(255, 255, 255), L, 1.3f);
                v.Fan(new Vector2(2, 6), new Vector2[] { new(-6, -13), new(5, -13), new(5, 1), new(14, 6), new(16, 13), new(-7, 13), new(-7, 0) }, C(188, 116, 74), L, 1.9f);
                Craft.Round(v, -8, 11, 16.6f, 15, 1.6f, C(104, 66, 54), L, 1.3f);
                Craft.Round(v, -7.4f, -15, 6.4f, -9, 2.4f, C(246, 224, 190), L, 1.4f);
                break;
            case "trv_loot":
                // Lupa sobre una huella.
                v.Line(5, 6, 15, 16, L, 7.6f);
                v.Line(5, 6, 15, 16, C(176, 112, 72), 5);
                v.Circle(-3, -3, 13, C(214, 240, 252), L, 1.8f);
                v.Circle(-3, -3, 10.8f, 0, C(240, 196, 96), 2.6f);
                v.Ellipse(-3, 0, 4, 3.2f, C(120, 86, 76));
                for (var i = -1; i <= 1; i++)
                    v.Circle(-3 + (i * 4), -5.4f + (MathF.Abs(i) * 1.4f), 1.8f, C(120, 86, 76));
                v.Arc(-3, -3, 8.6f, 8.6f, 3.5f, 4.5f, C(255, 255, 255, 210), 1.8f);
                break;
            default:
                AbilityPainter.Crystal(v.At(new Vector2(0, 2)), 11, 15, C(196, 146, 250));
                v.Star(11, -11, 5 + MathF.Sin(t * 3), C(255, 246, 200));
                v.Star(-12, 8, 3.4f + MathF.Cos(t * 3), C(255, 246, 200));
                break;
        }

        if (!open)
            AbilityPainter.Locked(dl, min, size);
    }

    /// <summary>Aún no se puede aprender: el icono en sombra, para que se vea lo que es, y un candado en la esquina.</summary>
    public static void Closed(ImDrawListPtr dl, Vector2 min, float size)
    {
        dl.AddRectFilled(min, min + new Vector2(size), C(48, 42, 58, 138), size * 0.2f);
        var c = min + new Vector2(size * 0.86f, size * 0.84f);
        UiKit.Enamel(dl, c, size * 0.21f, C(92, 84, 104), size * 0.035f, 0.5f);
        UiKit.RichIcon(dl, Dalamud.Interface.FontAwesomeIcon.Lock, c, size * 0.2f, C(255, 226, 150));
    }

    /// <summary>Cadena entre dos habilidades: apagada, o encendida con luces que bajan.</summary>
    public static void Chain(ImDrawListPtr dl, Vector2 a, Vector2 b, float k, uint tint, bool lit, float t, float seed)
    {
        var len = Vector2.Distance(a, b);
        if (len < 1)
            return;
        var metal = lit ? C(246, 204, 104) : UiKit.Classic ? C(118, 124, 138) : C(120, 88, 66);
        if (lit)
        {
            dl.AddLine(a, b, Vg.WithAlpha(tint, 0.25f), 13 * k);
            dl.AddLine(a, b, Vg.WithAlpha(tint, 0.3f), 8 * k);
        }

        var n = Math.Max(2, (int)(len / (7 * k)));
        var dir = (b - a) / len;
        for (var i = 0; i < n; i++)
        {
            var p = a + (dir * (len * (i + 0.5f) / n));
            var h = len / n * 0.62f;
            if (i % 2 == 0)
            {
                dl.AddRect(p - new Vector2(3.6f * k, h), p + new Vector2(3.6f * k, h), L, 3.4f * k, ImDrawFlags.None, 4 * k);
                dl.AddRect(p - new Vector2(3.6f * k, h), p + new Vector2(3.6f * k, h), metal, 3.4f * k, ImDrawFlags.None, 2.1f * k);
            }
            else
            {
                dl.AddLine(p - (dir * h), p + (dir * h), L, 4.4f * k);
                dl.AddLine(p - (dir * h), p + (dir * h), Vg.Lighten(metal, 0.18f), 2.4f * k);
            }
        }

        if (!lit)
            return;
        var g = ((t * 0.7f) + (seed * 0.37f)) % 1;
        var c = a + (dir * (len * g));
        dl.AddCircleFilled(c, 5 * k, Vg.WithAlpha(tint, 0.5f), 16);
        dl.AddCircleFilled(c, 2.6f * k, C(255, 252, 226), 12);
    }

    /// <summary>Estandarte que cuelga en la cabecera de cada rama.</summary>
    public static void Banner(ImDrawListPtr dl, Vector2 min, Vector2 max, uint col, float k)
    {
        var cut = 9 * k;
        var mid = (min.X + max.X) / 2;
        Span<Vector2> p = stackalloc Vector2[] { min, new(max.X, min.Y), max, new(mid, max.Y - cut), new(min.X, max.Y) };
        var (top, low) = (Vg.Lighten(col, 0.06f), Vg.Darken(col, 0.38f));
        dl.AddTriangleFilled(p[0] + new Vector2(0, 3 * k), p[1] + new Vector2(0, 3 * k), new Vector2(mid, max.Y - cut + (3 * k)), C(0, 0, 0, 70));
        dl.AddRectFilledMultiColor(min, new Vector2(max.X, max.Y - cut), top, top, low, low);
        dl.AddTriangleFilled(new Vector2(min.X, max.Y - cut), new Vector2(mid, max.Y - cut), new Vector2(min.X, max.Y), low);
        dl.AddTriangleFilled(new Vector2(mid, max.Y - cut), new Vector2(max.X, max.Y - cut), max, low);
        dl.AddPolyline(ref p[0], p.Length, C(248, 212, 124, 235), ImDrawFlags.Closed, 1.8f * k);
        dl.AddLine(min - new Vector2(4 * k, 0), new Vector2(max.X + (4 * k), min.Y), L, 6 * k);
        dl.AddLine(min - new Vector2(4 * k, 0), new Vector2(max.X + (4 * k), min.Y), C(214, 160, 96), 3.6f * k);
        dl.AddCircleFilled(min - new Vector2(5 * k, 0), 4 * k, C(250, 208, 104), 12);
        dl.AddCircleFilled(new Vector2(max.X + (5 * k), min.Y), 4 * k, C(250, 208, 104), 12);
    }

    /// <summary>Gema de un punto de habilidad, puesta o vacía.</summary>
    public static void Pip(ImDrawListPtr dl, Vector2 c, float r, bool on, uint tint)
    {
        dl.AddCircleFilled(c, r + (r * 0.42f), L, 14);
        dl.AddCircleFilled(c, r * 1.12f, on ? C(250, 210, 110) : C(112, 98, 96), 14);
        dl.AddCircleFilled(c, r * 0.78f, on ? Vg.Lighten(tint, 0.15f) : C(48, 38, 40), 12);
        if (on)
            dl.AddCircleFilled(c - new Vector2(r * 0.25f), r * 0.26f, C(255, 255, 255, 220), 8);
    }
}
