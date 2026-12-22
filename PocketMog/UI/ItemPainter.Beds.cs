using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Camas y asientos. Origen abajo en el centro, en el suelo.</summary>
public static partial class ItemPainter
{
    /// <summary>Colchón con su sábana y las costuras del canto.</summary>
    private static void Mattress(Vg v, float x0, float y0, float x1, float y1)
    {
        Block(v, x0, y0, x1, y1, 2.6f, Linen, 1.3f);
        for (var x = x0 + 5; x < x1 - 3; x += 7)
            v.Line(x, y0 + 3, x, y1 - 1.6f, Vg.Col(222, 210, 200), 0.8f);
    }

    private static bool Bed(Vg v, string id, float time, bool icon)
    {
        switch (id)
        {
            case "furn_bed":
            {
                // Cama de roble con cabecero labrado y colcha de flores.
                Shadow(v, 0, 0, 52);
                Leg(v, -44, -10, 0, 6, Walnut);
                Leg(v, 44, -10, 0, 6, Walnut);
                Wood(v, -44, -22, 46, -7, Oak);
                Mattress(v, -40, -33, 43, -20);
                Pillow(v, -27, -36, 11, 5, White, Vg.Col(190, 214, 242), -0.06f);
                Quilt(v, -13, 44, -37, -15, Vg.Col(112, 158, 222), Vg.Col(255, 240, 246), 0);
                Wood(v, -49, -50, -40, -4, Walnut, 2, true);
                Knob(v, -44.5f, -53, 3.6f, Oak);
                v.Heart(-44.4f, -41, 2.6f, Vg.Lighten(Walnut, 0.36f));
                Wood(v, 41, -36, 49, -4, Walnut, 2, true);
                Knob(v, 45, -39, 3.4f, Oak);
                break;
            }

            case "furn_bed_straw":
            {
                // Montón de paja atado, con una manta de retales y una margarita.
                Shadow(v, 0, 0, 50, 4);
                var straw = Vg.Col(240, 206, 116);
                var deep = Vg.Col(196, 150, 70);
                for (var i = 0; i < 15; i++)
                {
                    var x = -45 + (i * 6.4f);
                    v.Line(x, -5, x + (i % 2 == 0 ? -5.4f : 5), 1.4f - (i % 3), L, 2.4f);
                    v.Line(x, -5, x + (i % 2 == 0 ? -5 : 4.6f), 1 - (i % 3), straw, 1.3f);
                }

                MogPainter.Fuzz(v, 0, -9, 41, 7, 26, 3.4f, 0.2f, straw, L, 1.4f);
                v.Ellipse(-1, -10.4f, 38, 5.4f, Vg.Lighten(straw, 0.24f));
                for (var i = 0; i < 16; i++)
                {
                    var x = -37 + (i * 4.8f);
                    v.Line(x, -12 + (i * 5 % 4), x + (i % 2 == 0 ? 6 : -5), -6 + (i * 3 % 4), i % 3 == 0 ? Vg.Lighten(straw, 0.5f) : deep, 0.9f);
                }

                Pillow(v, -25, -17, 12, 4.8f, Vg.Col(246, 234, 208), Vg.Col(214, 150, 96), 0.05f);
                Quilt(v, -10, 38, -19, -3, Vg.Col(186, 122, 92), Vg.Col(148, 178, 128), 3);
                MogPainter.Blossom(v, 42, -9, 3.6f, White, Gold, Vg.WithAlpha(L, 0.6f), time * 0.1f);
                break;
            }

            case "furn_bed_hammock":
            {
                // Hamaca de tela trenzada entre dos postes, que se mece un poco.
                var sway = icon ? 0 : MathF.Sin(time * 1.1f) * 2.2f;
                foreach (var s in new[] { -1, 1 })
                {
                    Shadow(v, s * 46, 0, 9, 2.4f);
                    v.Line(s * 46, -3, s * 37, 0, L, 5);
                    v.Line(s * 46, -3, s * 37, 0, Walnut, 3);
                    Wood(v, (s * 46) - 3, -64, (s * 46) + 3, 0, Oak, 1.4f, true);
                    Knob(v, s * 46, -66, 3.6f, Walnut);
                    for (var i = 0; i < 3; i++)
                    {
                        v.Line(s * 45, -53, (s * 34) + sway, -37 + (i * 3), L, 1.8f);
                        v.Line(s * 45, -53, (s * 34) + sway, -37 + (i * 3), Vg.Col(240, 222, 178), 0.9f);
                    }

                    for (var i = 0; i < 3; i++)
                        v.Line((s * 44) - 2, -54 + (i * 1.8f), (s * 44) + 5, -54 + (i * 1.8f), Vg.Col(240, 222, 178), 1.1f);
                }

                // La tela: dos bordes y rayas que siguen la caída.
                Vector2 Edge(float k, float d) => new(-37 + (k * 74) + sway, -38 + (MathF.Sin(k * MathF.PI) * d));
                Span<Vector2> cloth = stackalloc Vector2[26];
                for (var i = 0; i < 13; i++)
                {
                    cloth[i] = Edge(i / 12f, 16);
                    cloth[25 - i] = Edge(i / 12f, 27);
                }

                v.Fan(new Vector2(sway, -16.4f), cloth, Vg.Col(236, 104, 88), L, 1.5f);
                foreach (var (d, col, w) in new[] { (18.4f, Vg.Col(255, 206, 96), 1.7f), (21.4f, Vg.Col(92, 178, 176), 1.6f), (24.4f, Vg.Col(255, 240, 214), 1.4f) })
                {
                    for (var i = 1; i < 11; i++)
                    {
                        var (a, b) = (Edge(i / 12f, d), Edge((i + 1) / 12f, d));
                        v.Line(a.X, a.Y, b.X, b.Y, col, w);
                    }
                }

                for (var i = 1; i < 12; i++)
                {
                    var p = Edge(i / 12f, 27);
                    v.Line(p.X, p.Y, p.X + (sway * 0.3f), p.Y + 5, L, 1.7f);
                    v.Line(p.X, p.Y, p.X + (sway * 0.3f), p.Y + 4.6f, Vg.Col(255, 206, 96), 1);
                }

                Pillow(v, -21 + sway, -30, 9, 4.6f, Vg.Col(255, 248, 234), Vg.Col(236, 104, 88), 0.4f);
                break;
            }

            case "furn_bed_bunk":
            {
                // Litera con dos colchas, escalera y un banderín.
                Shadow(v, 0, 0, 50);
                Mattress(v, -40, -30, 41, -18);
                Pillow(v, -28, -33, 9.6f, 4.2f, White, Vg.Col(170, 214, 178));
                Quilt(v, -14, 41, -34, -15, Vg.Col(104, 178, 128), Vg.Col(240, 250, 228), 1);
                Wood(v, -44, -20, 44, -8, Oak);
                Mattress(v, -40, -75, 41, -63);
                Pillow(v, -28, -78, 9.6f, 4.2f, White, Vg.Col(250, 204, 168));
                Quilt(v, -14, 41, -79, -60, Vg.Col(238, 146, 98), Vg.Col(255, 240, 214), 2);
                Wood(v, -44, -65, 44, -53, Oak);
                foreach (var x in new[] { -46.5f, 39.5f })
                {
                    Wood(v, x, -92, x + 7, 0, Walnut, 1.6f, true);
                    Knob(v, x + 3.5f, -94.4f, 3.4f, Oak);
                }

                foreach (var x in new[] { 22f, 34f })
                {
                    v.Line(x, -58, x, -1, L, 4.4f);
                    v.Line(x, -58, x, -1.4f, Vg.Lighten(Oak, 0.14f), 2.7f);
                }

                for (var i = 0; i < 5; i++)
                {
                    v.Line(22, -49 + (i * 10), 34, -49 + (i * 10), L, 3.6f);
                    v.Line(22, -49 + (i * 10), 34, -49 + (i * 10), Vg.Lighten(Oak, 0.3f), 2);
                }

                v.Tri(-39, -50, -29, -50, -34, -41, Vg.Col(250, 206, 96), L, 1);
                v.Tri(-28, -50, -18, -50, -23, -41, Vg.Col(120, 188, 236), L, 1);
                break;
            }

            case "furn_bed_cloud":
            {
                // Nube con almohada, arcoíris pequeño y estrellas que titilan.
                var bob = icon ? 0 : MathF.Sin(time * 1.5f) * 2;
                Shadow(v, 0, 0, 42 - bob, 3);
                var w = v.At(new Vector2(0, bob));
                var line = Vg.Col(140, 154, 200);
                foreach (var (r, col) in new[] { (17f, Vg.Col(255, 158, 170)), (14.4f, Vg.Col(255, 216, 130)), (11.8f, Vg.Col(158, 224, 170)), (9.2f, Vg.Col(150, 200, 250)) })
                    w.Arc(26, -24, r, r, MathF.PI, MathF.Tau, col, 2.8f);
                Cloud(w, stackalloc Vector3[] { new(-32, -16, 13), new(-15, -22, 14), new(5, -20, 14), new(23, -18, 13), new(36, -12, 10), new(-40, -9, 7), new(-20, -9, 9), new(0, -8, 9), new(20, -8, 9) }, White, Vg.Col(214, 226, 250), line);
                w.Ellipse(0, -15, 34, 6, White);
                w.Curve(-30, -13, -22, -9, -14, -12, Vg.Col(196, 210, 242), 1.3f);
                w.Curve(8, -11, 16, -7, 25, -10.4f, Vg.Col(196, 210, 242), 1.3f);
                Pillow(w, -24, -28, 11, 5, Vg.Col(255, 226, 238), Vg.Col(255, 176, 206), -0.1f);
                foreach (var (x, y, r, k) in new[] { (-38f, -40f, 3.4f, 0f), (4f, -44f, 2.6f, 2f), (44f, -36f, 3f, 4f) })
                    w.Star(x, y, r + (MathF.Sin((time * 2.6f) + k) * 0.8f), Vg.Col(255, 226, 118), (time * 0.6f) + k);
                break;
            }

            case "furn_bed_canopy":
            {
                // Dosel con cortinas recogidas, guirnalda y colcha de corazones.
                Shadow(v, 0, 0, 52);
                var rose = Vg.Col(238, 146, 184);
                Leg(v, -44, -10, 0, 6, Walnut);
                Leg(v, 44, -10, 0, 6, Walnut);
                v.Rect(-42, -92, 42, -34, Vg.Col(255, 214, 230, 90));
                for (var x = -34f; x < 40; x += 11)
                    v.Curve(x, -90, x + 2, -62, x, -36, Vg.Col(244, 176, 206, 130), 1.3f);
                Wood(v, -44, -22, 44, -7, Oak);
                Mattress(v, -41, -33, 42, -20);
                Pillow(v, -28, -37, 11, 5.4f, White, rose, -0.06f);
                Pillow(v, -17, -36, 6, 4.4f, Vg.Col(255, 206, 224), 0, 0.2f);
                Quilt(v, -10, 42, -37, -15, Vg.Col(214, 98, 150), Vg.Col(255, 224, 236), 2);
                foreach (var x in new[] { 4f, 18f, 32f })
                    v.Heart(x, -25, 3, Vg.Col(255, 236, 244));
                foreach (var s in new[] { -1, 1 })
                {
                    Wood(v, (s * 45) - 2.6f, -96, (s * 45) + 2.6f, -4, Walnut, 1.4f, true);
                    var wave = icon ? 0 : MathF.Sin((time * 1.2f) + s) * 0.8f;
                    var pts = Soft(new(s * 43, -93), new(s * 20, -93), new((s * 25) + wave, -74), new((s * 37) + wave, -56), new((s * 32) + wave, -40), new(s * 34, -30), new(s * 44, -30));
                    MogPainter.Solid(v, new Vector2(s * 38, -66), pts, rose, Vg.Darken(rose, 0.16f), L, 1.3f, 0.92f, -0.3f, -0.3f);
                    v.Curve(s * 28, -91, (s * 33) + wave, -72, s * 39, -58, Vg.Darken(rose, 0.24f), 1);
                    v.Curve(s * 36, -91, s * 40, -74, s * 41, -58, Vg.Darken(rose, 0.24f), 1);
                    v.Curve(s * 38, -54, s * 36, -44, s * 37, -32, Vg.Darken(rose, 0.24f), 1);
                    MogPainter.Ribbon(v, s * 38, -56, 0.5f, Gold, L, false);
                }

                Wood(v, -50, -102, 50, -94, Oak, 2);
                for (var i = 0; i < 9; i++)
                    v.Arc(-40 + (i * 10), -94, 5, 5, 0, MathF.PI, L, 3);
                for (var i = 0; i < 9; i++)
                {
                    v.Arc(-40 + (i * 10), -94, 4.6f, 4.4f, 0, MathF.PI, Vg.Lighten(rose, 0.3f), 1.8f);
                    v.Circle(-35 + (i * 10), -92.6f, 1.2f, i < 8 ? Gold : 0);
                }

                Knob(v, -45, -104.6f, 3);
                Knob(v, 45, -104.6f, 3);
                break;
            }

            case "furn_bed_royal":
            {
                // Cama real: cabecero capitoné con corona, colcha morada y oro.
                Shadow(v, 0, 0, 54);
                var wine = Vg.Col(168, 48, 82);
                foreach (var x in new[] { -42f, 42f })
                    Knob(v, x, -2.6f, 3.4f);
                Block(v, -50, -26, 50, -5, 2, wine);
                for (var x = -40f; x < 44; x += 14)
                {
                    v.Curve(x - 6, -18, x, -11, x + 6, -18, Gold, 1.2f);
                    v.Circle(x, -12, 1.2f, Vg.Lighten(Gold, 0.4f));
                }

                Block(v, -51, -8, 51, -4, 1.4f, Gold, 1.2f);
                Mattress(v, -44, -37, 46, -23);
                Pillow(v, -30, -41, 12, 5.8f, White, Gold, -0.08f);
                Pillow(v, -20, -39, 7, 4.8f, Vg.Col(206, 160, 240), Gold, 0.15f);
                Quilt(v, -10, 47, -41, -18, Vg.Col(130, 74, 184), Gold, 0);
                MogPainter.Solid(v, new Vector2(-40, -40), new Vector2[] { new(-51, -8), new(-51, -66), new(-47, -73), new(-40, -78), new(-33, -73), new(-29, -66), new(-29, -8) }, wine, Vg.Darken(wine, 0.22f), Gold, 3, 0.9f, -0.3f, 0);
                v.Outline(new Vector2[] { new(-52, -7), new(-52, -66.6f), new(-48, -74.4f), new(-40, -79.8f), new(-32, -74.4f), new(-28, -66.6f), new(-28, -7) }, L, 1.2f);
                Tufted(v, -48, -62, -32, -14, 2, 5, wine, Gold);
                Crown(v.At(new Vector2(-40, -78), 0, 0.72f));
                Block(v, 44, -44, 52, -3, 2, wine);
                v.Line(48, -38, 48, -9, Gold, 1.4f);
                Knob(v, 48, -47, 4);
                break;
            }

            default:
                return false;
        }

        return true;
    }

    /// <summary>Corona pequeña; origen en el centro de la base.</summary>
    private static void Crown(Vg v)
    {
        MogPainter.Solid(v, new Vector2(0, -4), new Vector2[] { new(-9, 0), new(-11, -10), new(-5.4f, -5.4f), new(0, -13), new(5.4f, -5.4f), new(11, -10), new(9, 0) }, Gold, Vg.Darken(Gold, 0.2f), L, 1.4f, 0.86f, -0.3f, -0.2f);
        Block(v, -9.6f, -2, 9.6f, 1.6f, 1, Vg.Lighten(Gold, 0.12f), 1.1f, false);
        v.Circle(0, -0.2f, 1.3f, Vg.Col(236, 76, 104));
        v.Circle(-5.4f, -0.2f, 1, Vg.Col(110, 190, 246));
        v.Circle(5.4f, -0.2f, 1, Vg.Col(110, 190, 246));
        foreach (var (x, y) in new[] { (-11f, -11f), (0f, -14f), (11f, -11f) })
            v.Circle(x, y, 1.7f, Vg.Col(255, 246, 214), L, 0.9f);
    }

    private static bool Seat(Vg v, string id, float time, bool icon)
    {
        switch (id)
        {
            case "furn_sofa_bench":
            {
                // Banco de madera con cojines y un mantel de ganchillo.
                Shadow(v, 0, 0, 40);
                foreach (var s in new[] { -1, 1 })
                {
                    Leg(v, s * 30, -13, 0, 6, Walnut, s * 2);
                    v.Line(s * 30, -8, s * 19, -13, L, 3);
                    v.Line(s * 30, -8, s * 19, -13, Walnut, 1.6f);
                }

                Wood(v, -39, -19, 39, -12, Oak, 2);
                var blue = Vg.Col(116, 172, 208);
                for (var i = 0; i < 3; i++)
                {
                    var x = -36 + (i * 24.4f);
                    var col = i == 1 ? Vg.Col(252, 232, 196) : blue;
                    Block(v, x, -27, x + 23.4f, -18.4f, 3.4f, col, 1.4f);
                    Stitch(v, new Vector2(x + 3, -20.6f), new Vector2(x + 20, -20.6f), i == 1 ? blue : White);
                    MogPainter.Blossom(v, x + 11.7f, -23.6f, 2.4f, i == 1 ? Vg.Col(244, 150, 160) : White, Gold, Vg.WithAlpha(L, 0.5f));
                }

                break;
            }

            case "furn_sofa_armchair":
            {
                // Sillón de orejas de terciopelo, con cojín y tapete.
                Shadow(v, 0, 0, 32);
                var fab = Vg.Col(206, 116, 84);
                Leg(v, -21, -6, 0, 5, Walnut, -1);
                Leg(v, 21, -6, 0, 5, Walnut, 1);
                MogPainter.Solid(v, new Vector2(0, -32), Soft(new(-22, -12), new(-25, -38), new(-23, -48), new(-14, -52.6f), new(0, -54), new(14, -52.6f), new(23, -48), new(25, -38), new(22, -12)), fab, Vg.Darken(fab, 0.2f), L, 1.6f, 0.91f, -0.6f, -0.8f);
                Tufted(v, -15, -46, 15, -29, 3, 2, fab, Vg.Darken(fab, 0.3f));
                v.Poly(new Vector2[] { new(-11, -53.4f), new(11, -53.4f), new(8, -45), new(0, -41.6f), new(-8, -45) }, Vg.Col(255, 246, 228), L, 1);
                v.Circle(0, -46.6f, 1.6f, fab);
                Stitch(v, new Vector2(-8, -47), new Vector2(0, -43.4f), fab, 2.4f);
                Stitch(v, new Vector2(8, -47), new Vector2(0, -43.4f), fab, 2.4f);
                Block(v, -20, -13, 20, -5, 2, Vg.Darken(fab, 0.1f));
                Block(v, -19, -23, 19, -11, 4, Vg.Lighten(fab, 0.16f));
                foreach (var s in new[] { -1, 1 })
                {
                    Block(v, (s * 24.4f) - 6.4f, -30, (s * 24.4f) + 6.4f, -4, 5, fab);
                    v.Circle(s * 24.4f, -25, 3.6f, Vg.Darken(fab, 0.12f), L, 0.9f);
                    v.Circle(s * 24.4f, -25, 1.2f, Gold);
                }

                Pillow(v, 6, -28, 8, 7, Vg.Col(250, 218, 130), Vg.Col(255, 246, 214), 0.24f);
                break;
            }

            case "furn_sofa_chester":
            {
                // Chester de cuero: capitoné, brazos enrollados y tachuelas.
                Shadow(v, 0, 0, 48);
                var hide = Vg.Col(154, 82, 54);
                foreach (var x in new[] { -34f, 34f })
                    Knob(v, x, -2.4f, 3.2f);
                Block(v, -42, -42, 42, -16, 5, hide);
                Tufted(v, -33, -38, 33, -24, 5, 2, hide, Vg.Lighten(hide, 0.2f));
                Block(v, -37, -13, 37, -4, 2, Vg.Darken(hide, 0.12f));
                Block(v, -36, -23, 0.4f, -11, 3.6f, Vg.Lighten(hide, 0.12f));
                Block(v, 0, -23, 36.4f, -11, 3.6f, Vg.Lighten(hide, 0.12f));
                foreach (var s in new[] { -1, 1 })
                {
                    Block(v, (s * 40) - 6, -30, (s * 40) + 6, -4, 2.6f, hide);
                    v.Circle(s * 41, -30, 8, Vg.Darken(hide, 0.16f), L, 1.5f);
                    v.Circle(s * 41, -30.6f, 6.4f, hide);
                    v.Arc(s * 41, -30, 3.8f, 3.8f, 0.4f, 5.4f, Vg.Darken(hide, 0.34f), 1.1f);
                    for (var i = 0; i < 5; i++)
                        v.Circle(s * 41, -19 + (i * 3.2f), 0.9f, Gold);
                }

                break;
            }

            case "furn_sofa_corner":
            {
                // Rinconera verde con cojines y una manta colgada del brazo.
                Shadow(v, 0, 0, 52);
                var sage = Vg.Col(134, 172, 132);
                foreach (var x in new[] { -44f, 42f })
                    Leg(v, x, -6, 0, 4.4f, Walnut);
                Block(v, -44, -43, 32, -16, 5, sage);
                v.Line(-18, -40, -18, -24, Vg.Darken(sage, 0.24f), 1);
                v.Line(6, -40, 6, -24, Vg.Darken(sage, 0.24f), 1);
                Block(v, 22, -43, 49, -5, 5, Vg.Darken(sage, 0.06f));
                Block(v, -42, -13, 27, -4, 2, Vg.Darken(sage, 0.12f));
                for (var i = 0; i < 3; i++)
                    Block(v, -40 + (i * 21.6f), -23, -18.8f + (i * 21.6f), -11, 3.4f, Vg.Lighten(sage, 0.18f));
                Block(v, 26, -25, 47, -8, 3.6f, Vg.Lighten(sage, 0.18f));
                Block(v, -51, -29, -39, -4, 5, sage);
                Pillow(v, -28, -29, 7.6f, 7, Vg.Col(252, 214, 128), White, -0.2f);
                Pillow(v, -14, -28, 6.4f, 6, Vg.Col(255, 248, 232), Vg.Col(232, 128, 112), 0.16f);
                Pillow(v, 36, -31, 7.6f, 7, Vg.Col(238, 138, 118), White, 0.2f);
                v.Poly(new Vector2[] { new(8, -44), new(20, -44), new(21, -26), new(9, -27) }, Vg.Col(246, 238, 222), L, 1.2f);
                v.Line(8.8f, -39, 20.2f, -39, Vg.Col(232, 128, 112), 1.4f);
                v.Line(9, -34, 20.4f, -34, Vg.Col(120, 170, 200), 1.4f);
                for (var i = 0; i < 5; i++)
                    v.Line(9.8f + (i * 2.6f), -27, 9.8f + (i * 2.6f), -23.6f, Vg.Col(246, 238, 222), 1.1f);
                break;
            }

            case "furn_sofa_chaise":
            {
                // Diván de terciopelo con voluta y patas doradas.
                Shadow(v, 0, 0, 46);
                var plum = Vg.Col(164, 82, 178);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 34, -8, s * 42, -6, s * 40, 0, L, 4.4f);
                    v.Curve(s * 34, -8, s * 42, -6, s * 40, -0.4f, Gold, 2.6f);
                }

                MogPainter.Solid(v, new Vector2(-32, -26), Soft(new(-40, -10), new(-45, -26), new(-46, -40), new(-41, -50), new(-31, -53), new(-23, -49), new(-22, -42), new(-28, -38), new(-26, -28), new(-18, -20), new(-14, -10)), plum, Vg.Darken(plum, 0.2f), L, 1.6f, 0.9f, -0.4f, -0.5f);
                v.Circle(-29, -44.6f, 5.4f, Vg.Lighten(plum, 0.12f), L, 1.2f);
                v.Arc(-29, -44.6f, 2.8f, 2.8f, 0.2f, 5, Vg.Darken(plum, 0.3f), 1);
                v.Curve(-41, -44, -42, -30, -36, -20, Vg.Lighten(plum, 0.36f), 1.4f);
                Block(v, -40, -17, 42, -7, 3, plum);
                Block(v, -34, -25, 42, -14, 4.6f, Vg.Lighten(plum, 0.18f));
                Tufted(v, -24, -21.4f, 36, -18, 6, 1, Vg.Lighten(plum, 0.18f), Gold);
                Block(v, -41, -9.4f, 43, -6.4f, 1.2f, Gold, 1.1f, false);
                v.Ellipse(29, -29, 11, 4.8f, Vg.Col(252, 214, 128), L, 1.3f);
                v.Line(21, -32, 21, -26, Vg.Darken(Gold, 0.24f), 1);
                v.Line(37, -32, 37, -26, Vg.Darken(Gold, 0.24f), 1);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Circle(29 + (s * 11.4f), -29, 1.6f, plum, L, 0.9f);
                    v.Line(29 + (s * 12), -28, 29 + (s * 13.4f), -23, Gold, 1.6f);
                }

                break;
            }

            case "furn_sofa_cloud":
            {
                // Sofá nube con mofletes, manta de estrellas y pompón.
                var bob = icon ? 0 : MathF.Sin(time * 1.8f) * 1.5f;
                Shadow(v, 0, 0, 42 - bob, 3);
                var w = v.At(new Vector2(0, bob));
                var line = Vg.Col(140, 128, 190);
                var pale = Vg.Col(250, 246, 255);
                var soft = Vg.Col(222, 212, 246);
                Cloud(w, stackalloc Vector3[] { new(-30, -28, 13), new(-9, -34, 15), new(15, -33, 14), new(32, -25, 12) }, pale, soft, line);
                w.Rect(-36, -26, 36, -14, pale);
                Cloud(w, stackalloc Vector3[] { new(-40, -15, 9), new(-24, -11, 9), new(-8, -10, 9.4f), new(9, -10, 9.4f), new(25, -11, 9), new(41, -15, 9) }, White, soft, line);
                w.Ellipse(0, -15, 33, 5, White);
                w.Arc(-8, -28, 2.4f, 2.2f, 0.3f, MathF.PI - 0.3f, line, 1.3f);
                w.Arc(8, -28, 2.4f, 2.2f, 0.3f, MathF.PI - 0.3f, line, 1.3f);
                w.Arc(0, -26, 2, 1.8f, 0.3f, MathF.PI - 0.3f, line, 1.1f);
                w.Ellipse(-13, -25, 2.8f, 1.7f, Vg.Col(255, 176, 200, 200));
                w.Ellipse(13, -25, 2.8f, 1.7f, Vg.Col(255, 176, 200, 200));
                w.Curve(-40, -24, -39, -34, -34, -42, line, 1.4f);
                MogPainter.DrawPom(w, PomShape.Round, Vg.Col(236, 84, 100), new Vector2(-33, -44), 4.6f, L, time);
                Pillow(w, 27, -21, 8, 6, Vg.Col(255, 232, 160), White, 0.2f);
                w.Star(27, -21, 3.4f, Vg.Col(255, 250, 226), 0.2f);
                break;
            }

            case "furn_mogthrone":
            {
                // Trono moguri: alas doradas, terciopelo capitoné y un pompón de corona.
                Shadow(v, 0, 0, 46, 4.4f);
                var velvet = Vg.Col(214, 52, 74);
                foreach (var s in new[] { -1, 1 })
                {
                    // Alas a los lados del respaldo.
                    var wing = v.At(new Vector2(s * 26, -82));
                    wing.Stretch = new Vector2(s, 1);
                    for (var i = 0; i < 4; i++)
                        MogPainter.Feather(wing, new Vector2(-2, 8 - (i * 2)), new Vector2(19 - (i * 1.6f), 9 - (i * 8)), 4, Vg.Mix(Gold, White, i * 0.16f), L, 1.2f, Vg.Darken(Gold, 0.24f));
                    Leg(v, s * 31, -20, 0, 9, Gold, s * 2);
                }

                var back = new Vector2[] { new(-28, -30), new(-28, -92), new(-22, -103), new(-10, -109), new(0, -111), new(10, -109), new(22, -103), new(28, -92), new(28, -30) };
                MogPainter.Solid(v, new Vector2(0, -68), back, Gold, Vg.Darken(Gold, 0.2f), L, 1.7f, 0.95f, -0.4f, -0.4f);
                var pad = new Vector2[] { new(-21, -34), new(-21, -90), new(-16, -98), new(-8, -102), new(0, -103.4f), new(8, -102), new(16, -98), new(21, -90), new(21, -34) };
                MogPainter.Solid(v, new Vector2(0, -68), pad, velvet, Vg.Darken(velvet, 0.2f), L, 1.3f, 0.93f, -0.4f, -0.6f);
                Tufted(v, -15, -92, 15, -44, 3, 5, velvet, Gold);
                v.Star(0, -71, 9.4f, L);
                v.Star(0, -71, 8, Vg.Col(255, 236, 156));
                v.Line(0, -111, 0, -116, L, 2);
                MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 84, 100), new Vector2(0, -119), 6.6f, L, time);
                Block(v, -36, -34, 36, -19, 2.6f, Gold);
                for (var i = -2; i <= 2; i++)
                {
                    v.Circle(i * 13, -25.6f, 2.8f, i % 2 == 0 ? Vg.Col(116, 190, 246) : Vg.Col(240, 90, 120), L, 1);
                    v.Circle((i * 13) - 0.8f, -26.5f, 0.8f, White);
                }

                Block(v, -28, -43, 28, -32, 5, Vg.Col(255, 240, 246));
                Stitch(v, new Vector2(-22, -35), new Vector2(22, -35), velvet);
                foreach (var s in new[] { -1, 1 })
                {
                    Block(v, (s * 34) - 4, -56, (s * 34) + 4, -30, 2, Gold);
                    Block(v, (s * 34) - 6, -62, (s * 34) + 6, -54, 3.6f, velvet);
                    Knob(v, s * 34, -46, 2.2f, Vg.Col(116, 190, 246));
                }

                break;
            }

            case "furn_beanbag":
            {
                // Puf mullido de gajos con su asa.
                Shadow(v, 0, 1, 37, 4);
                var sun = Vg.Col(248, 190, 92);
                MogPainter.Solid(v, new Vector2(0, -11), Soft(new(-36, -5), new(-33, -14), new(-24, -23), new(-12, -28), new(0, -29.6f), new(12, -28), new(24, -23), new(33, -14), new(36, -5), new(30, 2), new(14, 4.4f), new(-14, 4.4f), new(-30, 2)), sun, Vg.Darken(sun, 0.18f), L, 1.6f, 0.92f, -0.6f, -1);
                foreach (var x in new[] { -25f, -9f, 9f, 25f })
                    v.Curve(0, -29, x * 1.25f, -16, x * 0.96f, 2.6f, Vg.Darken(sun, 0.22f), 1.1f);
                v.Ellipse(-7, -21, 13, 4.6f, Vg.Lighten(sun, 0.36f));
                v.Curve(-20, -8, -4, -3, 14, -9, Vg.Darken(sun, 0.2f), 1.2f);
                v.Arc(0, -29.6f, 5, 4, MathF.PI, MathF.Tau, L, 3.6f);
                v.Arc(0, -29.6f, 5, 4, MathF.PI, MathF.Tau, Vg.Col(236, 112, 92), 2);
                break;
            }

            case "furn_cushion":
            {
                // Cojín enorme de suelo, con borlas y un corazón bordado.
                Shadow(v, 0, 3, 43, 4);
                var pink = Vg.Col(248, 164, 200);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(s * 41, -4, s * 48, 1, L, 3.2f);
                    v.Line(s * 41, -4, s * 47.6f, 0.7f, Gold, 1.9f);
                    v.Circle(s * 41, -4.4f, 2, Gold, L, 1);
                }

                MogPainter.Solid(v, new Vector2(0, -6), Soft(new(-42, -5), new(-34, -13), new(-16, -17), new(0, -17.8f), new(16, -17), new(34, -13), new(42, -5), new(33, 2.6f), new(14, 5), new(-14, 5), new(-33, 2.6f)), pink, Vg.Darken(pink, 0.16f), L, 1.6f, 0.93f, -0.5f, -0.9f);
                v.Ellipse(0, -8, 31, 6.4f, 0, White, 1.1f);
                Stitch(v, new Vector2(-36, 0), new Vector2(36, 0), Vg.Col(255, 224, 238));
                foreach (var x in new[] { -21f, 21f })
                    MogPainter.Blossom(v, x, -8.4f, 3, White, Gold, Vg.WithAlpha(L, 0.4f));
                v.Heart(0, -8.6f, 5, Vg.Col(226, 92, 144));
                v.Heart(-0.6f, -9, 2.8f, Vg.Col(255, 168, 200));
                break;
            }

            default:
                return false;
        }

        return true;
    }
}
