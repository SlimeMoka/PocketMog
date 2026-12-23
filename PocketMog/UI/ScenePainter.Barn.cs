using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El granero por dentro: vigas, pajar, un box para cada animal con su nombre, la paja, el comedero, las manzanas y el gramófono.</summary>
public static partial class ScenePainter
{
    private static readonly uint BarnStraw = Vg.Col(244, 206, 116);

    /// <summary>Todo lo que queda detrás de los animales.</summary>
    public static void BarnInside(ImDrawListPtr dl, TownCam cam, FarmSim farm, float t)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        var c = Ground(dl, cam, t);
        var v = c.Vg;
        var n = farm.BeastRoom;
        var w = BarnMap.Width(n);
        var beam = Vg.Col(134, 82, 58);
        Shell(c, w, Vg.Col(182, 116, 82), Wallpaper.Planks, 0, Vg.Col(192, 142, 96), 0, beam);
        BarnRoof(c, cam, w, beam);
        Loft(c, beam);
        for (var i = 0; i < n; i++)
        {
            if (cam.Sees(BarnMap.Stall(i).X, 280, BarnMap.StallW, 260))
                StallBack(c, i, farm, beam);
        }

        // Paja suelta por el suelo.
        for (var i = 0; i < w / 9; i++)
        {
            var (x, y) = (Rnd(i, 131) * w, 262 + (Rnd(i, 132) * 128));
            if (!cam.Sees(x, y, 8, 8) || (MathF.Abs(x - (w / 2)) < 50 && y > 376))
                continue;
            var a = (Rnd(i, 133) - 0.5f) * 1.6f;
            v.At(new Vector2(x, y), a).Line(-5, 0, 5, 0, i % 3 == 0 ? Vg.Darken(BarnStraw, 0.22f) : i % 3 == 1 ? BarnStraw : Vg.Lighten(BarnStraw, 0.3f), 1.5f);
        }

        ToolWall(c, BarnMap.StallX + (n * BarnMap.StallW) + 60);
        if (farm.Data.Barn >= 1)
        {
            for (var x = 150f; x < w - 60; x += 190)
                Garland(c, v, x, x + 190, 40, 11);
        }

        SealLights(dl);
    }

    /// <summary>Vigas en cruz, faroles, golondrinas y el rayo de sol (o de luna) que entra por la claraboya.</summary>
    private static void BarnRoof(Ctx c, TownCam cam, float w, uint beam)
    {
        var v = c.Vg;
        for (var x = 60f; x < w; x += 190)
        {
            if (!cam.Sees(x, 200, 110, 260))
                continue;
            foreach (var s in new[] { -1, 1 })
            {
                v.Line(x + (s * 4), 70, x + (s * 56), 24, Craft.L, 13);
                v.Line(x + (s * 4), 70, x + (s * 56), 24, Vg.Darken(beam, 0.08f), 9.6f);
                v.Line(x + (s * 6), 66, x + (s * 54), 23, Vg.WithAlpha(Vg.Lighten(beam, 0.4f), 0.5f), 1.6f);
            }

            Craft.Wood(v, x - 8, 10, x + 8, FloorLine, beam, 2, true, 1.8f);
            foreach (var y in new[] { 34f, 76f })
                Craft.Knob(v, x, y, 2.6f, Vg.Col(120, 118, 136));
        }

        Craft.Wood(v, -10, 14, w + 10, 28, Vg.Lighten(beam, 0.06f), 2, false, 1.9f);

        // Claraboyas redondas y su luz.
        var sky = Vg.Mix(Vg.Col(150, 208, 244), Vg.Col(52, 58, 122), c.Night);
        for (var x = 250f; x < w - 120; x += 380)
        {
            if (!cam.Sees(x + 60, 390, 210, 420))
                continue;
            v.Circle(x, 62, 27, Vg.Lighten(beam, 0.3f), Craft.L, 2);
            v.Circle(x, 62, 21, sky, Craft.L, 1.5f);
            if (c.Night > 0.5f)
            {
                v.Circle(x + 5, 57, 8, Vg.Col(255, 246, 210));
                v.Circle(x + 9, 54, 7, sky);
                foreach (var (sx, sy) in new[] { (-9f, -7f), (-4f, 9f), (10f, 9f) })
                    v.Star(x + sx, 62 + sy, 2.4f + (0.6f * MathF.Sin((c.T * 2) + sx)), Vg.Col(255, 250, 220));
            }
            else
            {
                v.Ellipse(x - 5, 66, 9, 4, Vg.Col(255, 255, 255, 220));
                v.Ellipse(x + 4, 69, 8, 3.4f, Vg.Col(255, 255, 255, 220));
            }

            v.Line(x - 21, 62, x + 21, 62, Vg.Lighten(beam, 0.3f), 3);
            v.Line(x, 41, x, 83, Vg.Lighten(beam, 0.3f), 3);
            var ray = c.Night > 0.5f ? Vg.Col(180, 200, 255, 22) : Vg.Col(255, 240, 180, 40);
            v.Poly(new Vector2[] { new(x - 18, 74), new(x + 18, 50), new(x + 214, 384), new(x + 96, 392) }, ray);
            v.Poly(new Vector2[] { new(x - 6, 74), new(x + 14, 58), new(x + 176, 384), new(x + 116, 390) }, ray);
            for (var i = 0; i < 9; i++)
            {
                // Motas de polvo que flotan en la luz.
                var f = (Rnd(i, 141) + (c.T * 0.02f)) % 1;
                var px = x + (150 * f) + (MathF.Sin((c.T * 0.5f) + i) * 12);
                v.Circle(px, 74 + (300 * f), 1.3f, Vg.Col(255, 250, 220, (int)(150 * MathF.Sin(f * MathF.PI))));
            }
        }

        // Faroles colgados de las vigas.
        for (var x = 155f; x < w; x += 190)
        {
            if (cam.Sees(x, 110, 30, 110))
                BarnLamp(c, x);
        }

        // Nido de golondrinas en la esquina de una viga.
        var nest = v.At(new Vector2(440, 26));
        nest.Fan(new Vector2(0, -3), Craft.Soft(new(-19, -8), new(-14, 4), new(0, 7), new(14, 4), new(19, -8), new(0, -6)), Vg.Col(176, 126, 84), Craft.L, 1.6f);
        for (var i = 0; i < 6; i++)
            nest.Line(-15 + (i * 5), 3 - (i % 2 * 4), -9 + (i * 5), -2 + (i % 3 * 2), Vg.Col(214, 170, 112), 1.3f);
        for (var i = 0; i < 3; i++)
        {
            var peep = c.Night > 0.5f ? 0 : MathF.Max(0, MathF.Sin((c.T * 3) + (i * 1.9f)));
            var b = nest.At(new Vector2(-9 + (i * 9), -10 - (peep * 3)));
            b.Circle(0, 0, 5, Vg.Col(78, 84, 128), Craft.L, 1.3f);
            b.Ellipse(0, 2, 3, 2.4f, Vg.Col(255, 236, 214));
            b.Tri(-2, 0, 2, 0, 0, -2 - (peep * 4), Vg.Col(250, 176, 72), Craft.L, 0.8f);
            b.Circle(-2, -1.6f, 0.9f, Craft.L);
            b.Circle(2, -1.6f, 0.9f, Craft.L);
        }
    }

    private static void BarnLamp(Ctx c, float x)
    {
        var v = Stand(c, x, 28).At(Vector2.Zero, MathF.Sin((c.T * 0.9f) + x) * 0.035f);
        v.Line(0, 0, 0, 20, Craft.L, 2.6f);
        v.Arc(0, 26, 8, 8, MathF.PI, MathF.Tau, Vg.Col(120, 118, 136), 2.2f);
        Craft.Block(v, -9, 25, 9, 31, 2, Vg.Col(98, 96, 116), 1.4f);
        Craft.Round(v, -8, 31, 8, 50, 4, Vg.Col(255, 226, 140), Craft.L, 1.5f);
        Craft.Flame(v, 0, 48, 4.4f, 12, c.T, x);
        v.Line(-5, 34, -5, 46, Vg.Col(255, 255, 255, 170), 1.8f);
        foreach (var s in new[] { -8f, 0, 8 })
            v.Line(s, 31, s, 50, Vg.Col(98, 96, 116, s == 0 ? 90 : 255), 1.6f);
        Craft.Block(v, -10, 49, 10, 54, 2, Vg.Col(98, 96, 116), 1.4f);
        v.Soft(0, 42, 40, 38, Vg.Col(255, 214, 120), 0.24f, 0.15f);
        Shine(v, 0, 42, 26, Warm);
    }

    /// <summary>El altillo del pajar, con balas, la escalera y la polea.</summary>
    private static void Loft(Ctx c, uint beam)
    {
        var v = c.Vg;
        v.Rect(-10, 34, 172, 112, Vg.WithAlpha(Vg.Darken(beam, 0.5f), 0.5f));
        for (var i = 0; i < 3; i++)
            Hay(Stand(c, 30 + (i * 44), 116, 0.9f));
        Hay(Stand(c, 54, 90, 0.86f));
        for (var i = 0; i < 12; i++)
            v.Line(4 + (i * 14), 116, -2 + (i * 14.4f), 124 + (i % 3 * 4), BarnStraw, 2);
        Craft.Wood(v, -10, 112, 174, 124, Vg.Lighten(beam, 0.12f), 2, false, 1.8f);

        // Escalera apoyada en el altillo.
        var rail = Vg.Col(206, 150, 96);
        foreach (var (a, b) in new[] { (134f, 146f), (160f, 174f) })
        {
            v.Line(a, 100, b, 262, Craft.L, 7);
            v.Line(a, 100, b, 262, rail, 4.4f);
        }

        for (var i = 0; i < 8; i++)
        {
            var y = 112 + (i * 19.5f);
            var k = (y - 100) / 162;
            v.Line(134 + (12 * k), y, 160 + (14 * k), y, Craft.L, 5.6f);
            v.Line(135 + (12 * k), y, 159 + (14 * k), y, Vg.Lighten(rail, 0.12f), 3.2f);
        }

        // Polea con su gancho.
        var p = Stand(c, 108, 28);
        p.Circle(0, 8, 8, Vg.Col(150, 146, 164), Craft.L, 1.6f);
        p.Circle(0, 8, 2.6f, Craft.L);
        var swing = p.At(new Vector2(6, 8), MathF.Sin(c.T * 0.8f) * 0.05f);
        swing.Line(0, 0, 0, 44, Craft.L, 3);
        swing.Line(0, 0, 0, 44, Vg.Col(222, 196, 150), 1.6f);
        swing.Arc(-4, 50, 5, 6, -0.6f, 3.2f, Vg.Col(130, 128, 146), 3);
    }

    /// <summary>Un box: pared de tablas claras, ventanita, cama de paja, separadores y la placa con el nombre y el cariño.</summary>
    private static void StallBack(Ctx c, int i, FarmSim farm, uint beam)
    {
        var v = c.Vg;
        var x0 = BarnMap.StallX + (i * BarnMap.StallW);
        var x1 = x0 + BarnMap.StallW;
        var mid = (x0 + x1) / 2;
        var beast = i < farm.Data.Animals.Count ? farm.Data.Animals[i] : null;
        var pale = Vg.Col(222, 172, 122);
        v.Rect(x0, 116, x1, 240, Vg.Darken(pale, 0.16f));
        for (var k = 0; k < 6; k++)
        {
            var x = x0 + (k * BarnMap.StallW / 6);
            v.Rect(x + 0.8f, 116, x + (BarnMap.StallW / 6) - 0.8f, 240, Vg.Mix(pale, Vg.Darken(pale, 0.16f), Rnd((i * 9) + k, 151)));
            if (Rnd((i * 9) + k, 152) > 0.7f)
                v.Ellipse(x + 7, 196 + (Rnd(k, 153) * 26), 1.8f, 3, Vg.Darken(pale, 0.3f));
        }

        c.Dl.AddRectFilledMultiColor(c.P(x0, 116), c.P(x1, 142), Vg.Col(60, 30, 40, 90), Vg.Col(60, 30, 40, 90), Vg.Col(60, 30, 40, 0), Vg.Col(60, 30, 40, 0));
        if (i % 2 == 0)
        {
            Pane(c, v, mid, 178, 30, 26, Vg.Col(255, 246, 230));
        }
        else
        {
            // Herradura de la suerte y una bolsa con avena.
            v.Arc(mid - 16, 164, 8, 9, -0.9f, 4.04f, Craft.L, 6);
            v.Arc(mid - 16, 164, 8, 9, -0.9f, 4.04f, Vg.Col(176, 178, 198), 3.6f);
            v.Line(mid + 16, 148, mid + 16, 160, Craft.L, 2);
            v.Fan(new Vector2(mid + 16, 172), Craft.Soft(new(mid + 7, 161), new(mid + 6, 178), new(mid + 16, 184), new(mid + 26, 178), new(mid + 25, 161)), Vg.Col(214, 178, 126), Craft.L, 1.5f);
            v.Heart(mid + 16, 173, 4, Vg.Col(232, 96, 104));
        }

        // Cama de paja mullida.
        v.Ellipse(mid, 262, 40, 13, Vg.Darken(BarnStraw, 0.26f));
        v.Ellipse(mid, 259, 38, 11, BarnStraw);
        for (var k = 0; k < 18; k++)
        {
            var a = Rnd((i * 21) + k, 154) * MathF.Tau;
            var r = 0.5f + (Rnd((i * 21) + k, 155) * 0.6f);
            var (sx, sy) = (mid + (MathF.Cos(a) * 36 * r), 259 + (MathF.Sin(a) * 11 * r));
            v.At(new Vector2(sx, sy), (Rnd(k, 156) - 0.5f) * 1.4f).Line(-6, 0, 6, 0, k % 2 == 0 ? Vg.Lighten(BarnStraw, 0.34f) : Vg.Darken(BarnStraw, 0.16f), 1.7f);
        }

        // Separador de la derecha (y el de la izquierda en el primero).
        if (i == 0)
            Partition(v, x0, beam);
        Partition(v, x1, beam);

        // Dintel con la placa.
        Craft.Wood(v, x0 - 2, 110, x1 + 2, 122, Vg.Lighten(beam, 0.1f), 1.6f, false, 1.7f);
        var plate = v.At(new Vector2(mid, 118), MathF.Sin(i * 2.1f) * 0.02f);
        Craft.Round(plate, -37, -10, 37, 14, 4, beast == null ? Vg.Darken(Craft.Oak, 0.1f) : Vg.Lighten(Craft.Oak, 0.26f), Craft.L, 1.7f);
        plate.Line(-32, -8, 32, -8, Vg.Col(255, 255, 255, 90), 1.4f);
        foreach (var s in new[] { -1, 1 })
            Craft.Knob(plate, s * 32.6f, -5, 1.7f, Craft.Gold);
        if (beast == null)
        {
            for (var k = 0; k < 3; k++)
                plate.Circle(-9 + (k * 9), 2, 1.9f, Vg.Col(120, 82, 60));
            return;
        }

        var size = 12.5f * v.Scale;
        var wide = UiKit.Measure(beast.Name, size).X;
        if (wide > 58 * v.Scale)
        {
            size *= 58 * v.Scale / wide;
            wide = 58 * v.Scale;
        }

        UiKit.Write(c.Dl, beast.Name, size, plate.P(0, -2.6f) - new Vector2(wide, size) / 2, Vg.Col(94, 52, 40));
        for (var k = 0; k < 5; k++)
            LoveHeart(plate, -16 + (k * 8), 8.4f, 3.7f, Math.Clamp((beast.Love / 20) - k, 0, 1));
        if (beast.Love >= 80)
        {
            // Escarapela de campeón.
            var r = v.At(new Vector2(x1 - 9, 134));
            r.Poly(new Vector2[] { new(-4, 3), new(-6, 17), new(-1, 13), new(1, 4) }, Vg.Col(74, 128, 200), Craft.L, 1.2f);
            r.Poly(new Vector2[] { new(4, 3), new(6, 17), new(1, 13), new(-1, 4) }, Vg.Col(94, 150, 220), Craft.L, 1.2f);
            for (var k = 0; k < 8; k++)
                r.Circle(MathF.Cos(k * MathF.PI / 4) * 6, MathF.Sin(k * MathF.PI / 4) * 6, 3, Vg.Col(94, 150, 220), Craft.L, 1);
            r.Circle(0, 0, 6, Craft.Gold, Craft.L, 1.2f);
            r.Star(0, 0, 4, Craft.White, -MathF.PI / 2);
        }
    }

    /// <summary>Un corazón de cariño, lleno por la parte que toca.</summary>
    internal static void LoveHeart(Vg v, float x, float y, float r, float full)
    {
        v.Heart(x, y, r * 1.24f, Craft.L);
        v.Heart(x, y, r, Vg.Col(140, 104, 100));
        if (full > 0.08f)
            v.Heart(x, y, r * (0.45f + (0.55f * full)), Vg.Col(244, 84, 108));
    }

    private static void Partition(Vg v, float x, uint beam)
    {
        var board = Vg.Col(200, 92, 78);
        v.Poly(new Vector2[] { new(x - 4, 172), new(x + 4, 172), new(x + 5, 268), new(x - 5, 268) }, Vg.Darken(board, 0.2f), Craft.L, 1.7f);
        for (var y = 184f; y < 262; y += 17)
            v.Line(x - 4, y, x + 4, y + 2, Vg.Darken(board, 0.45f), 1.3f);
        Craft.Wood(v, x - 5.4f, 122, x + 5.4f, 270, Vg.Lighten(beam, 0.16f), 2, true, 1.7f);
        Craft.Knob(v, x, 172, 3.4f, Craft.Gold);
        v.Ellipse(x, 270, 9, 2.6f, Vg.Col(50, 26, 36, 90));
    }

    /// <summary>Herramientas colgadas encima del comedero.</summary>
    private static void ToolWall(Ctx c, float x)
    {
        var v = c.Vg;
        Craft.Wood(v, x - 34, 124, x + 170, 133, Craft.Walnut, 2, false, 1.6f);
        for (var i = 0; i < 6; i++)
        {
            var g = Stand(c, x - 18 + (i * 34), 131);
            Craft.Knob(g, 0, 0, 2.6f, Craft.Gold);
            switch (i)
            {
                case 0:
                    // Horca.
                    g.Line(0, 4, 0, 66, Craft.L, 5);
                    g.Line(0, 4, 0, 66, Craft.Oak, 2.8f);
                    foreach (var s in new[] { -6f, 0, 6 })
                    {
                        g.Line(s, 66, s, 86, Craft.L, 3.8f);
                        g.Line(s, 66, s, 86, Vg.Col(196, 204, 222), 2);
                    }

                    g.Line(-7, 66, 7, 66, Craft.L, 5);
                    g.Line(-6, 66, 6, 66, Vg.Col(196, 204, 222), 2.8f);
                    break;
                case 1:
                    // Collera con cascabeles.
                    g.Ellipse(0, 24, 13, 19, 0, Craft.L, 9);
                    g.Ellipse(0, 24, 13, 19, 0, Vg.Col(170, 92, 66), 6);
                    foreach (var (bx, by) in new[] { (-12f, 30f), (0f, 43f), (12f, 30f) })
                        Craft.Knob(g, bx, by, 3.6f, Craft.Gold);
                    break;
                case 2:
                    // Cepillo.
                    Craft.Round(g, -8, 6, 8, 34, 5, Craft.Oak, Craft.L, 1.6f);
                    for (var k = 0; k < 6; k++)
                        g.Line(8, 9 + (k * 4.4f), 13, 9 + (k * 4.4f), Vg.Col(246, 224, 184), 2.2f);
                    g.Heart(0, 20, 4, Vg.Col(232, 96, 104));
                    break;
                case 3:
                    // Cubo de ordeñar.
                    g.Arc(0, 20, 12, 17, MathF.PI, MathF.Tau, Vg.Col(130, 128, 146), 2.4f);
                    g.Poly(new Vector2[] { new(-13, 20), new(13, 20), new(10, 44), new(-10, 44) }, Vg.Col(206, 212, 226), Craft.L, 1.7f);
                    g.Ellipse(0, 20, 13, 3.6f, Vg.Col(246, 248, 255), Craft.L, 1.4f);
                    g.Line(-11.6f, 31, 11.6f, 31, Vg.Col(150, 158, 180), 1.6f);
                    break;
                case 4:
                    // Sombrero de paja.
                    g.Ellipse(0, 18, 18, 14, BarnStraw, Craft.L, 1.7f);
                    g.Ellipse(0, 18, 10, 8.4f, Vg.Lighten(BarnStraw, 0.2f), Craft.L, 1.4f);
                    g.Arc(0, 18, 10.6f, 9, 0, MathF.Tau, Vg.Col(214, 92, 84), 2.4f);
                    break;
                default:
                    // Tijeras de esquilar.
                    g.Arc(0, 12, 6, 8, MathF.PI, MathF.Tau, Vg.Col(130, 128, 146), 3.4f);
                    foreach (var s in new[] { -1, 1 })
                        g.Tri(s * 7.5f, 12, s * 2, 14, s * 1.4f, 42, Vg.Col(206, 212, 226), Craft.L, 1.4f);
                    break;
            }
        }
    }

    /// <summary>El montón de paja en el que se salta. <paramref name="squash"/>: lo hundido que está.</summary>
    public static void HayPile(ImDrawListPtr dl, TownCam cam, Vector2 at, float squash, float t)
    {
        var v = Stand(Ground(dl, cam, t), at.X, at.Y);
        v.Stretch *= new Vector2(1 + (squash * 0.12f), 1 - (squash * 0.3f));
        Craft.Shadow(v, 4, 3, 76, 9);
        v.Fan(new Vector2(0, -24), Craft.Soft(new(-72, 2), new(-62, -22), new(-38, -46), new(-10, -62), new(20, -58), new(46, -36), new(66, -16), new(74, 2), new(0, 7)), BarnStraw, Craft.L, 2);
        v.Fan(new Vector2(10, -12), Craft.Soft(new(-40, 3), new(-16, -18), new(20, -28), new(54, -14), new(68, 2), new(14, 6)), Vg.Darken(BarnStraw, 0.13f));
        for (var i = 0; i < 46; i++)
        {
            var x = -62 + (Rnd(i, 161) * 124);
            var top = 56 * (1 - (x * x / 5400));
            var y = -(Rnd(i, 162) * top * 0.92f);
            var a = ((Rnd(i, 163) - 0.5f) * 1.8f) + (MathF.Sin((t * 1.4f) + i) * 0.03f);
            v.At(new Vector2(x, y), a).Line(-8, 0, 8, 0, (i % 4) switch { 0 => Vg.Lighten(BarnStraw, 0.42f), 1 => Vg.Darken(BarnStraw, 0.24f), 2 => Vg.Col(222, 172, 88), _ => Vg.Lighten(BarnStraw, 0.16f) }, 1.9f);
        }

        // Pajas que se escapan por el borde.
        for (var i = 0; i < 14; i++)
        {
            var f = i / 13f;
            var a = MathF.PI * (1 + f);
            var (x, y) = (MathF.Cos(a) * 66, MathF.Sin(a) * 54);
            v.Line(x * 0.9f, (y * 0.9f) - 2, x * (1.03f + (Rnd(i, 164) * 0.08f)), (y * 1.06f) - 4, i % 2 == 0 ? BarnStraw : Vg.Darken(BarnStraw, 0.2f), 2);
        }

        var fork = v.At(new Vector2(48, -20), 0.34f);
        fork.Line(0, 0, 0, -62, Craft.L, 5.4f);
        fork.Line(0, 0, 0, -62, Craft.Oak, 3);
        Craft.Knob(fork, 0, -63, 3.4f, Vg.Col(214, 92, 84));
    }

    /// <summary>Barril de manzanas; enseña las que quedan.</summary>
    public static void AppleBarrel(ImDrawListPtr dl, TownCam cam, Vector2 at, int apples, float t)
    {
        var v = Stand(Ground(dl, cam, t), at.X, at.Y);
        Craft.Shadow(v, 2, 1, 26, 5);
        v.Ellipse(0, -44, 21, 6, Vg.Col(84, 52, 48), Craft.L, 1.7f);
        var n = Math.Min(apples, 9);
        for (var i = 0; i < n; i++)
        {
            var (row, k) = (i < 4 ? 0 : i < 7 ? 1 : 2, i < 4 ? i : i < 7 ? i - 4 : i - 7);
            var per = 4 - row;
            RanchPainter.Apple(v.At(new Vector2((k - ((per - 1) / 2f)) * 9.4f, -47 - (row * 7)), (i * 0.7f % 0.6f) - 0.3f, 0.46f), i % 3 == 1);
        }

        v.Fan(new Vector2(0, -20), Craft.Soft(new(-21, -44), new(-25, -22), new(-20, 0), new(0, 3), new(20, 0), new(25, -22), new(21, -44), new(0, -39)), Craft.Oak, Craft.L, 1.8f);
        foreach (var x in new[] { -13f, -4.4f, 4.4f, 13 })
            v.Curve(x, -40, x * 1.2f, -20, x, 1, Vg.Darken(Craft.Oak, 0.28f), 1.3f);
        foreach (var y in new[] { -34f, -9f })
        {
            v.Curve(-23.4f, y, 0, y + 5, 23.4f, y, Craft.L, 5);
            v.Curve(-23.4f, y, 0, y + 5, 23.4f, y, Vg.Col(150, 148, 168), 3);
        }

        Craft.Round(v, -11, -28, 11, -12, 3, Craft.Linen, Craft.L, 1.3f);
        RanchPainter.Apple(v.At(new Vector2(0, -19.6f), 0, 0.42f), false);
    }

    /// <summary>Gramófono sobre una caja. <paramref name="play"/>: está sonando.</summary>
    public static void Gramophone(ImDrawListPtr dl, TownCam cam, Vector2 at, bool play, float t)
    {
        var v = Stand(Ground(dl, cam, t), at.X, at.Y);
        Craft.Shadow(v, 2, 1, 26, 5);
        Craft.Wood(v, -22, -24, 22, 0, Vg.Col(206, 156, 104), 2, false, 1.7f);
        v.Line(-20, -2, 20, -22, Vg.Col(150, 104, 74), 2.4f);
        Craft.Block(v, -17, -38, 17, -24, 3, Vg.Col(150, 74, 66), 1.7f);
        Craft.Knob(v, 0, -31, 2.8f, Craft.Gold);
        var beat = play ? MathF.Sin(t * 9) : 0;
        v.Ellipse(-2, -40, 15, 3.6f, Vg.Col(52, 44, 60), Craft.L, 1.4f);
        v.Ellipse(-2, -40, 5, 1.4f, Vg.Col(232, 96, 104));
        if (play)
            v.Line(-2, -40, -2 + (MathF.Cos(t * 5) * 13), -40 + (MathF.Sin(t * 5) * 3), Vg.Col(255, 255, 255, 120), 1.2f);
        var horn = v.At(new Vector2(10, -42), -0.1f, 1 + (beat * 0.04f));
        horn.Curve(0, 0, 8, -12, -2, -22, Craft.L, 6);
        horn.Curve(0, 0, 8, -12, -2, -22, Craft.Gold, 3.4f);
        horn.Fan(new Vector2(-8, -30), Craft.Soft(new(1, -21), new(-6, -18), new(-25, -26), new(-26, -44), new(-14, -52), new(0, -42)), Craft.Gold, Craft.L, 1.8f);
        horn.At(new Vector2(-19, -39), 0.42f).Ellipse(0, 0, 9, 16, Vg.Col(196, 128, 62), Craft.L, 1.6f);
        horn.At(new Vector2(-19, -39), 0.42f).Ellipse(1, 0, 4.4f, 9, Vg.Col(110, 66, 50));
        if (play)
            Craft.Notes(v, -24, -92, t, 15);
    }

    /// <summary>Felpudo de la salida, con la flecha hacia abajo.</summary>
    public static void BarnMat(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var v = Stand(Ground(dl, cam, t), at.X, at.Y);
        Craft.Round(v, -44, -20, 44, 14, 7, Vg.Col(184, 92, 78), Craft.L, 1.9f);
        Craft.Round(v, -38, -15.4f, 38, 14, 5, Vg.Col(216, 124, 98));
        Craft.Stitch(v, new Vector2(-36, -13), new Vector2(36, -13), Vg.Col(255, 226, 170), 5);
        for (var i = 0; i < 9; i++)
        {
            foreach (var s in new[] { -1, 1 })
                v.Line(s * 44, -18 + (i * 3.6f), s * 48.4f, -18 + (i * 3.6f), BarnStraw, 1.7f);
        }

        var y = MathF.Sin(t * 3) * 1.4f;
        v.Poly(new Vector2[] { new(-4, -11 + y), new(4, -11 + y), new(4, -5 + y), new(-4, -5 + y) }, Craft.White);
        v.Tri(-9, -5 + y, 9, -5 + y, 0, 2 + y, Craft.White);
    }

    /// <summary>Puerta abierta con flecha, para el botón de salir.</summary>
    public static void DoorIcon(Vg v)
    {
        Craft.Round(v, -14, -18, 8, 18, 3, Vg.Col(255, 230, 160), Craft.L, 1.9f);
        v.Poly(new Vector2[] { new(-14, -18), new(-3, -13), new(-3, 21), new(-14, 18) }, Vg.Col(190, 92, 76), Craft.L, 1.8f);
        v.Circle(-6, 4, 1.7f, Craft.Gold);
        v.Line(1, 0, 13, 0, Craft.L, 7);
        v.Tri(10, -9, 10, 9, 21, 0, Vg.Col(120, 200, 120), Craft.L, 1.8f);
        v.Line(1, 0, 13, 0, Vg.Col(120, 200, 120), 4);
    }

    /// <summary>Luz del granero: cálida, y más íntima de noche.</summary>
    public static void BarnLight(ImDrawListPtr dl, TownCam cam, bool raining, float t)
    {
        Lighting(dl, cam.Min, cam.Max, "bg_house", t);
        if (raining)
            dl.AddRectFilled(cam.Min, cam.Max, Vg.Col(70, 84, 120, 22));
    }
}
