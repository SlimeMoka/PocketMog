using System;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Los recuerdos de las historias entre vecinos y el corcho de los casos.</summary>
public static partial class ItemPainter
{
    /// <summary>Medio cuerpo de un vecino para una foto.</summary>
    private static void Sitter(Vg v, string neighbor, Eyes eyes, Mouth mouth, float t)
    {
        if (OrderCatalog.Neighbors.FirstOrDefault(n => n.Id == neighbor) is not { } nb)
            return;
        var pose = MogPose.Neutral;
        pose.Eyes = eyes;
        pose.Mouth = mouth;
        var look = new MogLook(Stage.Adult, nb.Form, nb.Fur, nb.Pom, nb.Wings, nb.Hat, nb.Accessory) { Body = BodyType.Round, Outfit = nb.Outfit };
        MogPainter.Draw(v, look, pose, t);
        NeighborPainter.Front(v, look, pose, nb.Id, t);
    }

    /// <summary>La foto del día en que acabó una historia de dos: los dos juntos, donde pasó.</summary>
    private static void DuoPhoto(Vg v, string tale, float t)
    {
        if (TaleCatalog.Duo(tale) is not { } duo)
            return;
        const float X = 33.6f;
        const float Top = -58.6f;
        const float Low = -13f;
        var (wall, floor) = tale switch
        {
            "duo_oven" => (Vg.Col(250, 206, 158), Vg.Col(178, 112, 80)),
            "duo_race" => (Vg.Col(158, 214, 240), Vg.Col(156, 204, 120)),
            "duo_drawer" => (Vg.Col(196, 184, 222), Vg.Col(140, 104, 92)),
            _ => (Vg.Col(150, 60, 84), Vg.Col(198, 142, 92)),
        };
        Frame(v, -39, -64, 39, 0, 5.4f, tale switch { "duo_oven" => Walnut, "duo_race" => Vg.Lighten(Oak, 0.1f), "duo_drawer" => Vg.Darken(Walnut, 0.14f), _ => Gold }, wall);
        v.Rect(-X, -27, X, Low, floor);
        var a = v.P(-X, Top);
        var b = v.P(X, Low);
        v.Dl.PushClipRect(Vector2.Min(a, b), Vector2.Max(a, b), true);
        switch (tale)
        {
            case "duo_oven":
            {
                // El horno de piedra, encendido, con la campanita en el tiro.
                var stone = Vg.Col(206, 182, 168);
                v.Fan(new Vector2(0, -34), Soft(new(-15, -22), new(-15, -40), new(-8, -50), new(0, -52), new(8, -50), new(15, -40), new(15, -22)), stone, L, 1.4f);
                v.Fan(new Vector2(0, -30), Soft(new(-9, -23), new(-9, -34), new(0, -40), new(9, -34), new(9, -23)), Vg.Col(74, 40, 44), L, 1.2f);
                for (var i = 0; i < 3; i++)
                    Flame(v, -5 + (i * 5), -23, 3.4f, 9 + (i % 2 * 3), t, i * 1.4f);
                var ring = v.At(new Vector2(0, -52), MathF.Sin(t * 5) * 0.2f);
                ring.Line(0, -6, 0, 0, L, 1.4f);
                ring.Fan(new Vector2(0, 3), Soft(new(-4.4f, 6), new(-3, 0), new(0, -1.4f), new(3, 0), new(4.4f, 6)), Gold, L, 1.1f);
                Knob(ring, 0, 7, 1.2f, Gold);
                break;
            }

            case "duo_race":
            {
                // La pancarta de la meta, con sus cuadros, y nubes.
                foreach (var (x, y, r) in new[] { (-18f, -49f, 5f), (-12f, -51f, 6f), (21f, -46f, 5f) })
                    v.Circle(x, y, r, Vg.Col(255, 255, 255, 220));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(s * 29, Low, s * 29, -54, L, 3.6f);
                    v.Line(s * 29, Low, s * 29, -54, Oak, 2);
                }

                v.Rect(-29, -56, 29, -46, White, L, 1.3f);
                for (var i = 0; i < 12; i++)
                    v.Rect(-29 + (i * 4.83f), i % 2 == 0 ? -56 : -51, -24.2f + (i * 4.83f), i % 2 == 0 ? -51 : -46, Vg.Col(70, 62, 84));
                break;
            }

            case "duo_drawer":
            {
                // Estantes con libros y una vitrina con el chiste húmedo.
                foreach (var y in new[] { -47f, -34f })
                {
                    for (var i = 0; i < 13; i++)
                    {
                        var h = 7 + ((i * 5 % 4) * 1.1f);
                        v.Rect(-32 + (i * 5), y - h, -28 + (i * 5), y, Vg.Hsv((i * 0.17f) + (y * 0.01f) + 1, 0.42f, 0.78f), L, 0.8f);
                    }

                    v.Rect(-X, y, X, y + 2, Walnut, L, 0.9f);
                }

                break;
            }

            default:
            {
                // El telón, un foco y notas al vuelo.
                for (var i = 0; i < 8; i++)
                    v.Curve(-32 + (i * 9), Top, -30 + (i * 9), -42, -33 + (i * 9), Low, Vg.Col(108, 34, 62), 2);
                v.Soft(0, -34, 40, 30, Vg.Col(255, 230, 150), 0.45f);
                foreach (var (x, y) in new[] { (-3f, -49f), (4f, -54f), (28f, -52f), (-29f, -50f) })
                {
                    var n = v.At(new Vector2(x, y + (MathF.Sin((t * 2) + x) * 1.6f)));
                    n.Line(1.8f, 0, 1.8f, -6, White, 1.2f);
                    n.Line(1.8f, -6, 4.4f, -4.6f, White, 1.2f);
                    n.Ellipse(0, 0, 2.2f, 1.7f, White);
                }

                break;
            }
        }

        var open = tale == "duo_anthem" ? Mouth.Open : Mouth.Smile;
        Sitter(v.At(new Vector2(-15, -7), -0.05f, 0.38f), duo.Owner, Eyes.Happy, tale == "duo_race" ? Mouth.Open : open, t);
        Sitter(v.At(new Vector2(15.4f, -7), 0.05f, 0.38f), duo.Other, tale == "duo_drawer" ? Eyes.Open : Eyes.Happy, tale == "duo_drawer" ? Mouth.Smile : Mouth.Open, t + 2);
        switch (tale)
        {
            case "duo_oven":
                Bread(v.At(new Vector2(0, -16)));
                break;
            case "duo_race":
                v.Rect(-9, -19, 9, Low, Vg.Col(238, 110, 96), L, 1.1f);
                for (var i = 0; i < 3; i++)
                    v.Line(-6 + (i * 6), -19, -6 + (i * 6), Low, Vg.Col(255, 236, 220), 1.6f);
                Bread(v.At(new Vector2(0, -19), 0, 0.6f));
                break;
            case "duo_drawer":
                Wood(v, -13, -18, 13, Low, Oak, 1.6f, false, 1.2f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Fan(new Vector2(s * 8, -20), Soft(new((s * 8) - 3.4f, -23), new((s * 8) + 3.4f, -23), new((s * 8) + 2.4f, -18), new((s * 8) - 2.4f, -18)), White, L, 1);
                    v.Curve(s * 8, -25, (s * 8) + MathF.Sin(t * 2), -28, s * 8, -31, Vg.Col(255, 255, 255, 170), 1.1f);
                }

                v.Poly(new Vector2[] { new(-4.6f, -21), new(0, -19.6f), new(0, -17), new(-4.6f, -18.4f) }, Linen, L, 0.9f);
                v.Poly(new Vector2[] { new(4.6f, -21), new(0, -19.6f), new(0, -17), new(4.6f, -18.4f) }, Linen, L, 0.9f);
                break;
            default:
                foreach (var (x, y) in new[] { (-8f, -15f), (0f, -16f), (8f, -15f) })
                {
                    v.Circle(x, y, 3.4f, Vg.Col(226, 158, 84), L, 1);
                    v.Circle(x - 1, y - 1.2f, 1, Vg.Col(255, 230, 180));
                }

                break;
        }

        // El brillo del cristal.
        v.Poly(new Vector2[] { new(-28, Top), new(-18, Top), new(-34, -30), new(-34, -46) }, Vg.Col(255, 255, 255, 46));
        v.Dl.PopClipRect();
        v.Rect(-X, Low, X, -5.4f, Linen, L, 1);
        var (one, two) = (TownView.ColorOf(duo.Owner), TownView.ColorOf(duo.Other));
        v.Curve(-26, -8, -21, -12.4f, -17, -7.4f, one, 1.3f);
        v.Curve(-17, -7.4f, -12, -12, -7, -8, one, 1.3f);
        v.Heart(0, -9, 3, Vg.Col(240, 100, 130));
        v.Curve(7, -8, 12, -12.4f, 16, -7.4f, two, 1.3f);
        v.Curve(16, -7.4f, 21, -12, 26, -8, two, 1.3f);
        foreach (var x in new[] { -34.8f, 34.8f })
            Knob(v, x, -60, 2, tale == "duo_anthem" ? Vg.Col(232, 92, 110) : Gold);
    }

    private static void Bread(Vg v)
    {
        v.Fan(new Vector2(0, 0), Soft(new(-8, 2), new(-7, -4), new(0, -6), new(7, -4), new(8, 2), new(0, 3.6f)), Vg.Col(222, 154, 82), L, 1.2f);
        v.Curve(-5, -2.4f, 0, -4.6f, 5, -2.6f, Vg.Col(255, 212, 146), 1.6f);
        foreach (var x in new[] { -3.4f, 0.4f, 4f })
            v.Line(x - 1, -3.4f, x + 0.6f, 0.4f, Vg.Col(150, 92, 56), 1);
    }

    /// <summary>El corcho de los casos: fotos con chinchetas, hilo rojo y todas las flechas hacia la tarta.</summary>
    private static void CaseBoard(Vg v, float t)
    {
        var cork = Vg.Col(214, 164, 108);
        Frame(v, -42, -66, 42, 0, 5, Walnut, cork);
        for (var i = 0; i < 40; i++)
            v.Circle(-35 + ((i * 37) % 70), -60 + ((i * 23) % 54), 0.8f + (i % 3 * 0.4f), i % 2 == 0 ? Vg.Darken(cork, 0.16f) : Vg.Lighten(cork, 0.2f));
        var pins = new Vector2[] { new(-26, -49), new(1, -52), new(27, -48), new(-25, -19), new(26, -20) };
        var ids = new[] { "mogtaro", "momimo", "moppo", null, null };
        for (var i = 0; i < pins.Length; i++)
        {
            var p = v.At(pins[i], ((i * 7 % 5) - 2) * 0.05f);
            p.Rect(-8.4f, -8, 9.6f, 13.4f, Vg.Col(60, 30, 20, 70));
            p.Rect(-9, -9, 9, 12, Vg.Col(253, 248, 236), L, 1.1f);
            if (ids[i] is { } id)
            {
                p.Rect(-7, -7, 7, 7, NeighborPainter.Colors(id).Wall, L, 0.8f);
                var a = p.P(-7, -7);
                var b = p.P(7, 7);
                p.Dl.PushClipRect(Vector2.Min(a, b), Vector2.Max(a, b), true);
                Sitter(p.At(new Vector2(0, 11), 0, 0.2f), id, i == 2 ? Eyes.Open : Eyes.Happy, Mouth.Smile, t + i);
                p.Dl.PopClipRect();
                p.Line(-5, 9.6f, 5, 9.6f, Vg.Col(140, 120, 150), 1);
                continue;
            }

            if (i == 3)
                ScenePainter.Paw(p.At(new Vector2(0, 2)), 5.4f, Vg.Col(150, 92, 66));
            else
                for (var k = 0; k < 5; k++)
                    p.Line(-6, -5 + (k * 3.4f), 6 - (k % 3 * 2.6f), -5 + (k * 3.4f), Vg.Col(130, 116, 160), 1);
        }

        // La tarta, en el centro de todo.
        var cake = v.At(new Vector2(0, -15));
        cake.Ellipse(0, 7, 13, 3, White, L, 1.1f);
        Round(cake, -9.6f, -4, 9.6f, 7, 2.4f, Vg.Col(240, 190, 130), L, 1.3f);
        cake.Fan(new Vector2(0, -4), Soft(new(-10, -1), new(-9.6f, -6), new(0, -7.4f), new(9.6f, -6), new(10, -1), new(6, 1.6f), new(3, -1), new(-1, 2), new(-5, -0.6f)), Vg.Col(255, 178, 196), L, 1.2f);
        cake.Circle(0, -9, 3, Vg.Col(232, 62, 74), L, 1.1f);
        cake.Circle(-1, -10, 0.9f, White);

        // El hilo rojo de chincheta en chincheta, y de cada una a la tarta.
        var red = Vg.Col(214, 52, 60);
        for (var i = 0; i < pins.Length; i++)
        {
            var from = pins[i] - new Vector2(0, 8);
            var mid = Vector2.Lerp(from, new Vector2(0, -26), 0.5f) + new Vector2(0, 2.4f + (MathF.Sin((t * 1.4f) + i) * 0.6f));
            v.Curve(from.X, from.Y, mid.X, mid.Y, 0, -26, red, 1.3f);
        }

        v.Curve(pins[0].X, pins[0].Y - 8, -12, -56, pins[1].X, pins[1].Y - 8, red, 1.3f);
        v.Curve(pins[1].X, pins[1].Y - 8, 14, -56, pins[2].X, pins[2].Y - 8, red, 1.3f);
        for (var i = 0; i < pins.Length; i++)
            Knob(v, pins[i].X, pins[i].Y - 8, 2, new[] { Vg.Col(90, 170, 230), Gold, Vg.Col(130, 200, 110), Vg.Col(236, 130, 70), Vg.Col(190, 130, 230) }[i]);
        v.Circle(0, -26, 2.2f, red, L, 1);
    }
}
