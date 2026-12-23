using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>La estantería de La Fragua: lo que Mogferro tiene a la venta, cada cosa en su hueco.</summary>
public static partial class ScenePainter
{
    private const float ShelfHalf = 100;
    private const float ShelfCell = 46;

    private static void SmithShelf(Ctx c, float x, float y, TownSim town)
    {
        var stock = town.SmithStock;
        var v = Stand(c, x, y);
        var wood = Vg.Col(134, 88, 62);
        var iron = Vg.Col(108, 112, 134);
        Craft.Shadow(v, 0, 2, ShelfHalf + 8, 7);

        // El cartel: un martillo y un pompón, colgado del listón de arriba.
        Craft.Block(v, -ShelfHalf - 6, -190, ShelfHalf + 6, -178, 3, Vg.Darken(wood, 0.1f), 2);
        foreach (var s in new[] { -1, 1 })
            v.Line(s * 26, -206, s * 26, -190, Vg.Col(70, 66, 84), 2.6f);
        Craft.Wood(v, -40, -224, 40, -200, Craft.Oak, 5, false, 1.8f);
        Hammer(v.At(new Vector2(-18, -211), 0.35f), 0.72f);
        v.Star(4, -212, 7, Craft.Gold, 0.2f);
        PomTop(c, v, 25, -206, Vg.Col(246, 150, 70), 5.4f);

        // El armazón, el fondo y las dos baldas.
        Craft.Wood(v, -ShelfHalf, -180, ShelfHalf, 0, wood, 4, true, 2.2f);
        for (var row = 0; row < 2; row++)
        {
            var bottom = row == 0 ? -98f : -18f;
            v.Rect(-ShelfHalf + 8, bottom - 72, ShelfHalf - 8, bottom, Vg.Col(66, 46, 52));
            for (var i = 0; i < 7; i++)
                v.Line(-ShelfHalf + 20 + (i * 27), bottom - 72, -ShelfHalf + 20 + (i * 27), bottom, Vg.Col(52, 36, 44), 1.4f);
            v.Rect(-ShelfHalf + 8, bottom - 72, ShelfHalf - 8, bottom - 64, Vg.Col(30, 18, 28, 110));
            Craft.Wood(v, -ShelfHalf + 2, bottom, ShelfHalf - 2, bottom + 9, Vg.Lighten(wood, 0.16f), 2, false, 1.8f);
            for (var i = 0; i < 5; i++)
                Craft.Knob(v, -ShelfHalf + 16 + (i * 42), bottom + 4.6f, 1.9f, iron);
        }

        foreach (var s in new[] { -1, 1 })
        {
            // Cantoneras de hierro.
            foreach (var yy in new[] { -176f, -94f, -13f })
            {
                Craft.Block(v, (s * ShelfHalf) - 7, yy, (s * ShelfHalf) + 7, yy + 14, 2, iron, 1.5f);
                Craft.Knob(v, s * ShelfHalf, yy + 7, 2.2f, Vg.Col(176, 180, 200));
            }
        }

        for (var i = 0; i < stock.Count; i++)
        {
            var w = stock[i];
            var at = new Vector2(-(ShelfCell * 1.5f) + (i % 4 * ShelfCell), i < 4 ? -98 : -18);
            if (w.Sold)
            {
                // Vendido: queda el cartelito con un pompón.
                Craft.Shadow(v, at.X, at.Y, 11, 2);
                v.Poly(new Vector2[] { new(at.X - 13, at.Y - 1), new(at.X + 13, at.Y - 1), new(at.X + 10, at.Y - 18), new(at.X - 10, at.Y - 18) }, Craft.Linen, Craft.L, 1.4f);
                v.Line(at.X - 9, at.Y - 16.4f, at.X + 9, at.Y - 16.4f, Vg.Col(222, 84, 92), 1.6f);
                var face = v.At(new Vector2(at.X, at.Y - 7.6f), 0, 0.62f);
                face.Curve(1, -5, 1, -10, 5, -11, Craft.L, 1.4f);
                face.Circle(5.4f, -11, 2.6f, Vg.Col(222, 84, 92), Craft.L, 1);
                face.Tri(-7, -2, -5.4f, -9, -1.6f, -5.4f, Craft.White, Craft.L, 1.1f);
                face.Tri(7, -2, 5.4f, -9, 1.6f, -5.4f, Craft.White, Craft.L, 1.1f);
                face.Ellipse(0, 0, 8, 6.8f, Craft.White, Craft.L, 1.3f);
                face.Curve(-5, -1, -3.4f, 0.8f, -1.8f, -1, Craft.L, 1.1f);
                face.Curve(5, -1, 3.4f, 0.8f, 1.8f, -1, Craft.L, 1.1f);
                face.Circle(0, 1, 1.7f, Vg.Col(222, 96, 110));
                continue;
            }

            var rarity = SmithCatalog.RarityOf(w);
            if (rarity != Rarity.Common)
            {
                var pulse = 0.75f + (0.25f * MathF.Sin((c.T * 2.2f) + i));
                v.Soft(at.X, at.Y - 26, 25, 27, rarity == Rarity.Epic ? Vg.Col(206, 130, 255) : Vg.Col(110, 180, 255), 0.62f * pulse);
            }

            Craft.Shadow(v, at.X, at.Y, 15, 2.6f);
            Ware(v.At(at - new Vector2(0, 26), 0, 1.24f), w, c.T);
            if (rarity == Rarity.Epic)
            {
                var k = MathF.Max(0, MathF.Sin((c.T * 1.7f) + (i * 1.3f)));
                v.Star(at.X + 13, at.Y - 44, 4.4f * k, Vg.Col(255, 246, 210, 240), c.T);
            }
        }

        // Encima, una lámpara de aceite que alumbra el género.
        var lamp = v.At(new Vector2(74, -190));
        lamp.Soft(0, -12, 40, 34, Vg.Col(255, 204, 110), 0.5f + (0.06f * MathF.Sin(c.T * 6)));
        Craft.Block(lamp, -9, -5, 9, 0, 2, iron, 1.4f);
        Craft.Round(lamp, -7, -20, 7, -5, 4, Vg.Col(255, 236, 170, 190), Craft.L, 1.4f);
        Craft.Flame(lamp, 0, -6, 4, 11, c.T, 2);
        Craft.Block(lamp, -8, -24, 8, -19, 2, iron, 1.4f);
        lamp.Arc(0, -24, 6, 7, MathF.PI, MathF.Tau, Craft.L, 2);

        // Y debajo, un cajón con retales de hierro.
        var box = v.At(new Vector2(-70, -190));
        for (var i = 0; i < 4; i++)
            box.Line(-14 + (i * 9), -6, -17 + (i * 11), -24 - (i % 2 * 6), i % 2 == 0 ? Vg.Col(190, 198, 216) : Vg.Col(206, 160, 104), 4);
        Craft.Wood(box, -20, -12, 20, 0, Craft.Oak, 2, false, 1.6f);
    }

    /// <summary>Algo de la estantería, encajado en un cuadro de -16 a 16.</summary>
    public static void Ware(Vg v, SmithWare w, float t)
    {
        switch (w.Kind)
        {
            case SmithKind.Gear:
                AdventureGear.Icon(v, w.Gear!, t);
                break;
            case SmithKind.Decor:
                ItemPainter.Icon(v, w.Item, t);
                break;
            default:
                SmithGood(v, w.Item, t);
                break;
        }
    }

    private static void SmithGood(Vg v, string id, float t)
    {
        switch (id)
        {
            case "ingot_iron":
                Ingot(v, -8, 14, Vg.Col(148, 156, 178));
                Ingot(v, 8, 14, Vg.Col(136, 144, 168));
                Ingot(v, 0, 3, Vg.Col(164, 172, 194));
                break;
            case "ingot_mythril":
            {
                var glow = 0.5f + (0.14f * MathF.Sin(t * 2.4f));
                v.Soft(0, 2, 19, 17, Vg.Col(120, 224, 255), glow);
                Ingot(v, -8, 14, Vg.Col(102, 190, 226));
                Ingot(v, 8, 14, Vg.Col(92, 178, 220));
                Ingot(v, 0, 3, Vg.Col(136, 216, 240));
                for (var i = 0; i < 3; i++)
                {
                    var k = MathF.Max(0, MathF.Sin((t * 2) + (i * 2.1f)));
                    v.Star(-11 + (i * 11), -9 + (i % 2 * 9), 3.4f * k, Craft.White, t + i);
                }

                break;
            }

            case "ore":
            {
                // Un saco atado, a rebosar de mineral con vetas de oro y algún cristal.
                foreach (var (x, y, r, turn, col) in new[] { (-8f, -3f, 6.6f, -0.3f, Vg.Col(120, 114, 138)), (8f, -3f, 6.8f, 0.35f, Vg.Col(134, 126, 148)), (0f, -8f, 8f, 0f, Vg.Col(108, 102, 126)) })
                {
                    var rock = v.At(new Vector2(x, y), turn);
                    rock.Fan(new Vector2(0, -0.5f), new Vector2[] { new(-r, r * 0.6f), new(-r * 0.9f, -r * 0.4f), new(-r * 0.3f, -r), new(r * 0.5f, -r * 0.9f), new(r, -r * 0.1f), new(r * 0.9f, r * 0.6f) }, col, Craft.L, 1.4f);
                    rock.Poly(new Vector2[] { new(-r * 0.9f, -r * 0.4f), new(-r * 0.3f, -r), new(r * 0.5f, -r * 0.9f), new(-r * 0.05f, -r * 0.25f) }, Vg.Lighten(col, 0.24f));
                    rock.Line(-r * 0.05f, -r * 0.25f, r * 0.2f, r * 0.5f, Vg.Darken(col, 0.3f), 0.9f);
                    rock.Curve(-r * 0.6f, r * 0.2f, 0, -r * 0.2f, r * 0.7f, -r * 0.3f, Vg.Col(255, 204, 96), 1.8f);
                    rock.Circle(r * 0.35f, r * 0.12f, 1.1f, Vg.Col(255, 232, 150));
                }

                foreach (var (x, y, a) in new[] { (-4f, -9f, -0.5f), (5.4f, -10f, 0.4f) })
                {
                    var gem = v.At(new Vector2(x, y), a);
                    gem.Poly(new Vector2[] { new(-2, 2), new(-2, -2.6f), new(0, -5), new(2, -2.6f), new(2, 2) }, Vg.Col(120, 214, 246), Craft.L, 0.9f);
                    gem.Line(-0.6f, 1, -0.6f, -3, Vg.Col(226, 250, 255), 0.9f);
                }

                var sack = Vg.Col(212, 176, 122);
                v.Fan(new Vector2(0, 7), Craft.Soft(new(-12, -1), new(0, 2), new(12, -1), new(16, 9), new(11, 15), new(-11, 15), new(-16, 9)), sack, Craft.L, 1.6f);
                v.Fan(new Vector2(0, 0), Craft.Soft(new(-13, -3), new(-6, 0), new(0, -1), new(6, 0), new(13, -3), new(12, 2), new(0, 4.6f), new(-12, 2)), Vg.Lighten(sack, 0.2f), Craft.L, 1.2f);
                v.Curve(-10, 5, -12, 9, -9, 13, Vg.Darken(sack, 0.2f), 1.2f);
                v.Curve(10, 5, 12, 9, 9, 13, Vg.Darken(sack, 0.2f), 1.2f);
                v.Curve(-6, 5, -7, 8, -5.6f, 11, Vg.Darken(sack, 0.14f), 1);

                // El sello de la fragua, cosido.
                Craft.Round(v, -5, 5.6f, 5, 13, 1.6f, Craft.Linen, Vg.Darken(sack, 0.4f), 1);
                Hammer(v.At(new Vector2(0, 9.4f), 0.2f), 0.24f);
                foreach (var (x, y) in new[] { (-4f, 6.6f), (4f, 6.6f), (-4f, 12f), (4f, 12f) })
                    v.Circle(x, y, 0.5f, Vg.Darken(sack, 0.4f));
                break;
            }

            case "toolbox":
            {
                // Tenazas, martillo, sierra y tablas asomando de una caja con cantoneras.
                foreach (var (x, a) in new[] { (-10f, -0.16f), (-6.6f, -0.06f) })
                {
                    var plank = v.At(new Vector2(x, 3), a);
                    Craft.Wood(plank, -2.2f, -18, 2.2f, 0, x < -8 ? Craft.Oak : Vg.Lighten(Craft.Oak, 0.18f), 0.8f, true, 1.1f);
                }

                var saw = v.At(new Vector2(8, 2), 0.42f);
                var teeth = new Vector2[14];
                (teeth[0], teeth[1]) = (new(-3, 0), new(-1.6f, -17));
                for (var i = 0; i < 12; i++)
                    teeth[i + 2] = new((i % 2 == 0 ? 4.6f : 2.6f) + (i * 0.1f), -17 + (i * 1.5f));
                saw.Fan(new Vector2(0.6f, -8), teeth, Vg.Col(206, 214, 232), Craft.L, 1.1f);
                saw.Line(-1.4f, -2, -0.4f, -15, Craft.White, 0.9f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(1 + (s * 1.4f), 2, 1 + (s * 4), -6, 1 + (s * 0.6f), -12, Craft.L, 3.2f);
                    v.Curve(1 + (s * 1.4f), 2, 1 + (s * 4), -6, 1 + (s * 0.6f), -12, Vg.Col(130, 136, 160), 1.7f);
                }

                Hammer(v.At(new Vector2(-1.6f, -8), 0.72f), 0.6f);
                var red = Vg.Col(206, 78, 66);
                Craft.Block(v, -15, 2, 15, 15, 2.4f, red, 1.6f);
                Craft.Block(v, -16, 0, 16, 5.4f, 1.8f, Vg.Lighten(red, 0.14f), 1.4f);
                var steel = Vg.Col(176, 184, 206);
                foreach (var s in new[] { -1, 1 })
                {
                    Craft.Round(v, (s * 12.6f) - 2.4f, 11, (s * 12.6f) + 2.4f, 15, 0.8f, steel, Craft.L, 0.9f);
                    Craft.Round(v, (s * 13.4f) - 2.2f, 0.4f, (s * 13.4f) + 2.2f, 5, 0.8f, steel, Craft.L, 0.9f);
                    v.Circle(s * 13.4f, 2.7f, 0.8f, Vg.Darken(steel, 0.4f));
                    v.Circle(s * 12.6f, 13, 0.8f, Vg.Darken(steel, 0.4f));
                }

                Craft.Block(v, -3.6f, 3.4f, 3.6f, 9.4f, 1.2f, Craft.Gold, 1.1f);
                v.Circle(0, 5.8f, 1.1f, Craft.L);
                v.Line(0, 5.8f, 0, 8, Craft.L, 1);
                v.Heart(-7.6f, 10.4f, 2, Vg.Col(255, 196, 178));
                v.Heart(7.6f, 10.4f, 2, Vg.Col(255, 196, 178));
                break;
            }

            default:
            {
                // La rueda de afilar: su banco, su cubeta de agua, la manivela, y chispas al girar.
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(s * 6, 0, s * 12.6f, 15, Craft.L, 5);
                    v.Line(s * 6, 0, s * 12.6f, 15, Craft.Oak, 3);
                    v.Line((s * 6) - 0.6f, 1, (s * 12.4f) - 0.6f, 14, Vg.Lighten(Craft.Oak, 0.36f), 0.9f);
                }

                v.Line(-10.4f, 10, 10.4f, 10, Craft.L, 3.6f);
                v.Line(-10.4f, 10, 10.4f, 10, Craft.Walnut, 2);
                var stone = Vg.Col(186, 178, 178);
                v.Circle(0, -4, 12, Vg.Darken(stone, 0.24f), Craft.L, 1.6f);
                v.Circle(-0.8f, -4.6f, 10.4f, stone);
                v.Circle(0, -4, 7.4f, Vg.Lighten(stone, 0.16f), Vg.Darken(stone, 0.18f), 0.9f);
                for (var i = 0; i < 14; i++)
                {
                    // El grano de la piedra da vueltas con ella.
                    var (sn, cs) = MathF.SinCos((t * 1.6f) + (i * 2.4f));
                    var r = 5 + (i * 17 % 6);
                    v.Circle(cs * r, -4 + (sn * r), 0.7f, Vg.Darken(stone, i % 2 == 0 ? 0.3f : 0.18f));
                }

                v.Arc(0, -4, 10.4f, 10.4f, 3.4f, 4.7f, Vg.Col(255, 255, 255, 150), 1.6f);
                Craft.Block(v, -9, 4, 9, 9, 1.6f, Vg.Col(112, 116, 140), 1.3f);
                v.Ellipse(0, 4.4f, 7.6f, 1.6f, Vg.Col(120, 190, 228), Craft.L, 0.9f);
                v.Circle(0, -4, 3.2f, Craft.Gold, Craft.L, 1.1f);
                var (hs, hc) = MathF.SinCos(t * 1.6f);
                v.Line(0, -4, hc * 6.6f, -4 + (hs * 6.6f), Craft.L, 3.4f);
                v.Line(0, -4, hc * 6.6f, -4 + (hs * 6.6f), Vg.Col(120, 120, 144), 1.8f);
                Craft.Knob(v, hc * 6.6f, -4 + (hs * 6.6f), 2.3f, Vg.Col(206, 78, 66));
                for (var i = 0; i < 6; i++)
                {
                    var f = ((t * 1.3f) + (i / 6f)) % 1;
                    var a = -0.9f + (i * 0.22f);
                    var (x, y) = (10 + (f * 7 * MathF.Cos(a)), -9 + (f * 9 * MathF.Sin(a)) + (f * f * 5));
                    v.Line(x, y, x - (1.6f * MathF.Cos(a)), y - (1.6f * MathF.Sin(a)), Vg.Col(255, 214, 110, (int)(255 * (1 - f))), 1.2f);
                }

                break;
            }
        }
    }

    /// <summary>Un lingote visto de esquina, con la base centrada en (x, y).</summary>
    private static void Ingot(Vg v, float x, float y, uint col)
    {
        v.Poly(new Vector2[] { new(x - 8, y), new(x + 8, y), new(x + 5.4f, y - 7), new(x - 5.4f, y - 7) }, Vg.Darken(col, 0.12f), Craft.L, 1.3f);
        v.Poly(new Vector2[] { new(x - 5.4f, y - 7), new(x + 5.4f, y - 7), new(x + 3.8f, y - 10.4f), new(x - 3.8f, y - 10.4f) }, Vg.Lighten(col, 0.3f), Craft.L, 1.1f);
        v.Line(x - 5, y - 2.2f, x - 3.6f, y - 5.4f, Vg.Lighten(col, 0.5f), 1.2f);
        v.Poly(new Vector2[] { new(x + 8, y), new(x + 5.4f, y - 7), new(x + 3.6f, y - 7), new(x + 5.4f, y) }, Vg.WithAlpha(Vg.Darken(col, 0.4f), 0.4f));
        v.Circle(x + 0.4f, y - 3, 1.7f, Vg.Darken(col, 0.34f));
        v.Curve(x - 1.4f, y - 1.8f, x - 2.4f, y - 4.4f, x + 0.2f, y - 5.6f, Vg.Darken(col, 0.34f), 0.8f);
        v.Circle(x + 0.1f, y - 3.4f, 0.6f, Vg.Lighten(col, 0.4f));
        v.Line(x - 3, y - 9.4f, x + 1.4f, y - 9.4f, Vg.Lighten(col, 0.7f), 0.9f);
    }
}
