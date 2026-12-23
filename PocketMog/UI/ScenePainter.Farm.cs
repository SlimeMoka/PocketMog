using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>La granja: suelo, campo, edificios y lo que hay por el prado.</summary>
public static partial class ScenePainter
{
    private static readonly uint BarnRed = Vg.Col(206, 84, 76);

    /// <summary>Todo lo que nunca tapa a nadie. Empieza la cuenta de luces.</summary>
    public static void Farm(ImDrawListPtr dl, TownCam cam, FarmSim farm, float time, bool raining)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        var c = Ground(dl, cam, time);
        var look = Seasonal();
        if (cam.Up < VillageHorizon + 30)
            VillageSky(dl, cam, time, raining, look);
        Lawn(c, cam, look);
        FarmTracks(c, cam, look);
        Pond(c, look);
        Field(c, cam, farm, look);
    }

    /// <summary>Caminos de tierra, con las rodadas del tractor.</summary>
    private static void FarmTracks(Ctx c, TownCam cam, Look look)
    {
        var v = c.Vg;
        var earth = look.Snow ? Vg.Col(216, 206, 200) : Vg.Col(224, 200, 158);
        var edge = Vg.Darken(earth, 0.18f);
        var roads = new (float X0, float X1, float Y0, float Y1)[] { (-60, 1560, 280, 356), (1062, 1200, 330, 640) };
        for (var pass = 0; pass < 2; pass++)
        {
            var g = pass == 0 ? 5f : 0;
            foreach (var (x0, x1, y0, y1) in roads)
                Craft.Round(v, x0 - g, y0 - (g * 0.7f), x1 + g, y1 + (g * 0.9f), 20, pass == 0 ? edge : earth);
        }

        var rut = Vg.WithAlpha(Vg.Darken(earth, 0.24f), 0.5f);
        foreach (var x in new[] { 1096f, 1158f })
            v.Curve(x, 352, x + 5, 490, x - 2, 636, rut, 8);
        for (var i = 0; i < 70; i++)
        {
            var (x, y) = (i < 54 ? -40 + (Rnd(i, 71) * 1590) : 1070 + (Rnd(i, 71) * 120), i < 54 ? 288 + (Rnd(i, 72) * 60) : 360 + (Rnd(i, 72) * 270));
            if (!cam.Sees(x, y, 10, 10))
                continue;
            v.Ellipse(x, y, 3 + (Rnd(i, 73) * 4), 1.6f + (Rnd(i, 74) * 1.6f), i % 2 == 0 ? Vg.Darken(earth, 0.12f) : Vg.Lighten(earth, 0.4f));
        }
    }

    private static void Pond(Ctx c, Look look)
    {
        var v = Stand(c, FarmMap.Pond.X, FarmMap.Pond.Y);
        var water = look.Snow ? Vg.Col(176, 214, 236) : Vg.Col(108, 186, 222);
        v.Ellipse(0, 1, FarmMap.PondRx + 7, FarmMap.PondRy + 5, Vg.Darken(look.Grass, 0.22f));
        v.Ellipse(0, 0, FarmMap.PondRx, FarmMap.PondRy, Vg.Darken(water, 0.18f), Ink(water), 1.4f);
        v.Ellipse(0, 4, FarmMap.PondRx - 5, FarmMap.PondRy - 6, water);
        for (var i = 0; i < 4; i++)
        {
            var k = ((c.T * 0.22f) + (i / 4f)) % 1;
            var (x, y) = (-52 + (i * 34), -10 + (i % 2 * 18));
            v.Ellipse(x, y, 5 + (k * 18), 2 + (k * 6), 0, Vg.Col(255, 255, 255, (int)(150 * (1 - k))), 1.3f);
        }

        foreach (var (x, y, r) in new[] { (-58f, 12f, 11f), (-38f, 20f, 8f), (46f, -14f, 9f) })
        {
            v.Ellipse(x, y, r, r * 0.42f, Vg.Col(108, 180, 104), Vg.Col(62, 116, 78), 1.2f);
            v.Tri(x, y, x + r, y - 1.6f, x + r, y + 1.6f, water);
        }

        MogPainter.Blossom(v, -56, 8, 5.4f, Vg.Col(255, 190, 214), Craft.Gold, Craft.L);

        // Juncos.
        foreach (var x in new[] { 78f, 84f, 91f })
        {
            var sway = MathF.Sin((c.T * 1.2f) + x) * 2;
            v.Curve(x, 8, x + 1, -12, x + sway, -30, Vg.Col(98, 156, 92), 2.4f);
            v.Line(x + sway, -30, x + (sway * 1.2f), -41, Craft.L, 6);
            v.Line(x + sway, -30, x + (sway * 1.2f), -41, Vg.Col(146, 100, 72), 3.8f);
        }

        foreach (var (x, y) in new[] { (-92f, 14f), (-80f, 26f), (88f, 20f) })
            v.Ellipse(x, y, 11, 6, Vg.Col(186, 180, 186), Ink(Vg.Col(186, 180, 186)), 1.3f);
    }

    // ---------------- El campo ----------------

    private static void Field(Ctx c, TownCam cam, FarmSim farm, Look look)
    {
        var v = c.Vg;
        const float w = FarmMap.TileW, h = FarmMap.TileH;
        var rows = farm.Rows;
        var (x0, y0, x1, y1) = (FarmMap.FieldX, FarmMap.FieldY, FarmMap.FieldRight, FarmMap.FieldY + (rows * h));
        var rim = look.Snow ? Vg.Col(206, 204, 212) : Vg.Col(150, 122, 82);
        Craft.Round(v, x0 - 13, y0 - 10, x1 + 13, y1 + 12, 12, Vg.WithAlpha(Vg.Darken(look.Grass, 0.3f), 0.5f));
        Craft.Round(v, x0 - 8, y0 - 7, x1 + 8, y1 + 8, 9, rim, Vg.Darken(rim, 0.3f), 1.4f);
        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < FarmCatalog.Columns; col++)
            {
                var (x, y) = (x0 + (col * w), y0 + (row * h));
                if (!cam.Sees(x + (w / 2), y + h, w / 2, h) || farm.Tile(col, row) is not { } t)
                    continue;
                TileGround(v, x, y, t, look, (row * 31) + col);
            }
        }

        // Franja por estrenar: hierba alta, piedras y estacas con cuerda.
        if (rows >= FarmCatalog.MaxRows)
            return;
        var y2 = y1 + 20;
        for (var i = 0; i < 26; i++)
        {
            var (x, y) = (x0 + 20 + (Rnd(i, 81) * (x1 - x0 - 40)), y2 + 6 + (Rnd(i, 82) * 40));
            if (!cam.Sees(x, y, 14, 20))
                continue;
            if (i % 5 == 0)
            {
                v.Ellipse(x, y, 9, 5.4f, Vg.Col(180, 174, 178), Ink(Vg.Col(180, 174, 178)), 1.2f);
                continue;
            }

            for (var k = -2; k <= 2; k++)
                v.Line(x + (k * 2), y, x + (k * 4) + MathF.Sin((c.T * 1.4f) + i), y - 12 + Math.Abs(k), Vg.Darken(look.Grass, 0.2f + (0.05f * (k & 1))), 1.8f);
        }

        for (var x = x0; x <= x1 + 1; x += w * 2)
        {
            v.Line(x, y2 + 50, x, y2 + 32, Craft.L, 4.6f);
            v.Line(x, y2 + 50, x, y2 + 32, Craft.Oak, 2.6f);
            if (x + (w * 2) <= x1 + 1)
                v.Curve(x, y2 + 35, x + w, y2 + 43, x + (w * 2), y2 + 35, Vg.Col(240, 226, 196), 1.6f);
        }
    }

    private static void TileGround(Vg v, float x, float y, FarmTile t, Look look, int seed)
    {
        const float w = FarmMap.TileW, h = FarmMap.TileH;
        var dirt = t.Ground switch
        {
            FarmGround.Rest => look.Snow ? Vg.Col(206, 196, 190) : Vg.Col(192, 162, 112),
            FarmGround.Plowed => Vg.Col(158, 112, 80),
            _ => t.Wet ? Vg.Col(116, 78, 62) : Vg.Col(172, 126, 90),
        };
        v.Rect(x, y, x + w, y + h, seed % 2 == 0 ? dirt : Vg.Darken(dirt, 0.035f));
        if (t.Ground == FarmGround.Rest)
        {
            // Rastrojo.
            for (var i = 0; i < 7; i++)
            {
                var (px, py) = (x + 8 + (Rnd(seed, i) * (w - 16)), y + 12 + (Rnd(seed, i + 20) * (h - 18)));
                var col = i % 3 == 0 ? Vg.Darken(look.Grass, 0.12f) : Vg.Col(228, 200, 140);
                v.Line(px - 3, py, px - 4.4f, py - 6, col, 1.7f);
                v.Line(px, py, px, py - 8, col, 1.7f);
                v.Line(px + 3, py, px + 4.6f, py - 6, col, 1.7f);
            }

            return;
        }

        for (var i = 0; i < 3; i++)
        {
            // Surcos: lomo claro y hondo oscuro.
            var fy = y + 12 + (i * 21);
            v.Rect(x, fy + 4, x + w, fy + 10, Vg.WithAlpha(Vg.Darken(dirt, 0.4f), 0.62f));
            v.Rect(x, fy - 6, x + w, fy - 1.6f, Vg.WithAlpha(Vg.Lighten(dirt, 0.24f), 0.5f));
            v.Circle(x + 10 + (Rnd(seed, i + 40) * (w - 20)), fy, 2, Vg.Lighten(dirt, 0.2f));
        }

        if (t.Wet)
            v.Ellipse(x + 22 + (Rnd(seed, 50) * 40), y + 20 + (Rnd(seed, 51) * 24), 9, 2.6f, Vg.Col(190, 224, 246, 60));
    }

    /// <summary>Señala una casilla: verde si hay faena, gris si no.</summary>
    public static void FieldMark(ImDrawListPtr dl, TownCam cam, int col, int row, bool good, float t)
    {
        var a = cam.ToScreen(new Vector2(FarmMap.FieldX + (col * FarmMap.TileW) + 3, FarmMap.FieldY + (row * FarmMap.TileH) + 3));
        var b = cam.ToScreen(new Vector2(FarmMap.FieldX + ((col + 1) * FarmMap.TileW) - 3, FarmMap.FieldY + ((row + 1) * FarmMap.TileH) - 3));
        var k = 0.7f + (0.3f * MathF.Sin(t * 5));
        var line = good ? Vg.Col(255, 244, 150, (int)(240 * k)) : Vg.Col(255, 255, 255, 80);
        dl.AddRectFilled(a, b, good ? Vg.Col(255, 244, 160, 46) : Vg.Col(255, 255, 255, 18), 5 * cam.Scale);
        dl.AddRect(a, b, line, 5 * cam.Scale, ImDrawFlags.None, 2 * cam.Scale);
    }

    // ---------------- Edificios ----------------

    public static void FarmBuilding(ImDrawListPtr dl, TownCam cam, FarmPlace p, FarmSim farm, float t)
    {
        var c = Ground(dl, cam, t);
        var snow = Seasons.Now == Season.Winter;
        var v = Stand(c, p.X, p.Y);
        switch (p.Id)
        {
            case "barn":
                Barn(c, v, p.Half - 12, farm.Data.Barn, snow);
                break;
            case "silo":
                Silo(v, farm.Data.Silo.Values, snow);
                break;
            case "garage":
                Garage(c, v, p.Half - 10, farm, snow);
                break;
            case "mill":
                Windmill(c, v, snow);
                break;
            case "market":
                Market(c, v, p.Half);
                break;
            default:
                FarmGate(c, v);
                break;
        }

        SealLights(dl);
    }

    private static void Barn(Ctx c, Vg v, float half, int level, bool snow)
    {
        var red = level >= 2 ? Vg.Col(218, 78, 74) : BarnRed;
        var trim = Vg.Col(255, 246, 230);
        Wall(v, half, 104, red, trim, 1);

        // Tejado de granero, con dos caídas a cada lado.
        var roof = Vg.Col(112, 92, 112);
        v.Poly(new Vector2[] { new(-half - 2, -104), new(-half * 0.66f, -150), new(0, -176), new(half * 0.66f, -150), new(half + 2, -104) }, red, Ink(red), 1.8f);
        for (var i = -5; i <= 5; i++)
            v.Line(i * half * 0.17f, -106, i * half * 0.17f, -168 + (Math.Abs(i) * 9.4f), Vg.WithAlpha(Vg.Darken(red, 0.3f), 0.6f), 1.3f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Poly(new Vector2[] { new(s * (half + 16), -96), new(s * (half + 7), -108), new(s * ((half * 0.66f) + 2), -158), new(s * ((half * 0.66f) - 4), -144), new(s * (half - 2), -100) }, roof, Ink(roof), 1.7f);
            v.Poly(new Vector2[] { new(s * ((half * 0.66f) + 5), -157), new(0, -188), new(0, -174), new(s * ((half * 0.66f) - 5), -145) }, roof, Ink(roof), 1.7f);
            v.Line(s * (half + 6), -107, s * ((half * 0.66f) + 1), -156, Vg.Lighten(roof, 0.3f), 1.8f);
            if (snow)
                v.Line(s * half * 0.6f, -160, 0, -187, Craft.White, 6);
        }

        // Pajar abierto, con la paja asomando.
        v.Ellipse(0, -134, 19, 19, trim, Ink(trim), 1.6f);
        v.Ellipse(0, -134, 15, 15, Vg.Col(92, 58, 56));
        for (var i = 0; i < 8; i++)
            v.Line(-12 + (i * 3.4f), -121, -15 + (i * 4.4f), -131 + (i % 2 * 4), Vg.Col(248, 212, 118), 2.6f);
        Shine(v, 0, -134, 10, Warm);

        // Portón de dos hojas, con aspas blancas.
        Craft.Round(v, -50, -82, 50, 2, 4, trim, Ink(trim), 1.7f);
        v.Rect(-44, -76, 44, 1, Vg.Col(84, 54, 56));
        foreach (var s in new[] { -1, 1 })
        {
            var (a, b) = (s * 24f, s * 45f);
            v.Rect(MathF.Min(a, b), -76, MathF.Max(a, b), 1, Vg.Darken(red, 0.08f), Ink(red), 1.4f);
            v.Line(a, -74, b, -1, trim, 3);
            v.Line(b, -74, a, -1, trim, 3);
            v.Line(a, -38, b, -38, trim, 2.6f);
            Panes(c, v, s * 76, -34, 26, 30, trim, 0, 4 + s);
        }

        for (var i = 0; i < 7; i++)
            v.Line(-20 + (i * 6), 1, -23 + (i * 7), -9 - (i % 3 * 3), Vg.Col(244, 208, 120), 2.6f);
        Shine(v, 0, -34, 18, Warm);

        // Veleta con un pompón.
        v.Line(0, -186, 0, -214, Craft.L, 3);
        var turn = MathF.Sin(c.T * 0.6f) * 0.5f;
        var arrow = v.At(new Vector2(0, -205));
        arrow.Stretch *= new Vector2(MathF.Cos(turn), 1);
        arrow.Line(-17, 0, 17, 0, Craft.L, 4);
        arrow.Line(-17, 0, 17, 0, Craft.Gold, 2.2f);
        arrow.Tri(15, -6, 15, 6, 25, 0, Craft.Gold, Craft.L, 1.3f);
        RanchPainter.Pom(v.At(new Vector2(0, -219)), 7.4f, Vg.Col(240, 76, 82), c.T);

        if (level >= 1)
            Garland(c, v, -half + 4, half - 4, -98, 12);
        if (level >= 3)
        {
            foreach (var s in new[] { -1, 1 })
                v.Star(s * 30, -98, 8, Vg.Col(255, 222, 110), 0.2f);
        }
    }

    private static void Silo(Vg v, IEnumerable<int> stored, bool snow)
    {
        var tin = Vg.Col(206, 212, 226);
        Craft.Shadow(v, 4, 2, 42, 7);
        v.Rect(-29, -134, 29, 0, tin, Ink(tin), 1.8f);
        v.Ellipse(0, 0, 29, 6, tin, Ink(tin), 1.6f);
        v.Rect(-28, -20, 28, 0, tin);
        v.Rect(-26, -134, -14, -1, Vg.Col(255, 255, 255, 120));
        v.Rect(16, -134, 28, -1, Vg.WithAlpha(Vg.Darken(tin, 0.4f), 0.36f));
        for (var y = -118; y < -4; y += 17)
            v.Curve(-29, y, 0, y + 7, 29, y, Vg.Darken(tin, 0.26f), 1.6f);
        v.Fan(new Vector2(0, -140), new Vector2[] { new(-32, -133), new(-24, -152), new(0, -166), new(24, -152), new(32, -133), new(0, -126) }, snow ? Craft.White : BarnRed, Ink(BarnRed), 1.8f);
        Craft.Knob(v, 0, -168, 4.4f, Craft.Gold);

        // Ventanita que enseña lo lleno que está.
        var total = 0;
        foreach (var n in stored)
            total += n;
        var k = MathF.Min(1, total / 200f);
        Craft.Round(v, -8, -100, 8, -28, 6, Vg.Col(92, 74, 84), Craft.L, 1.6f);
        if (total > 0)
            Craft.Round(v, -6, -30 - (66 * MathF.Max(0.12f, k)), 6, -30, 4, Vg.Col(248, 206, 104));
        v.Line(-4, -94, -4, -40, Vg.Col(255, 255, 255, 110), 2);
        foreach (var s in new[] { 20f, 27f })
            v.Line(s, -128, s, -2, Vg.Darken(tin, 0.4f), 1.6f);
        for (var y = -122; y < -6; y += 10)
            v.Line(20, y, 27, y, Vg.Darken(tin, 0.4f), 1.5f);
    }

    /// <summary>El taller del tractor: cobertizo con herramientas y un cartel con una tuerca.</summary>
    private static void Garage(Ctx c, Vg v, float half, FarmSim farm, bool snow)
    {
        var wall = Vg.Col(214, 178, 132);
        Wall(v, half, 96, wall, Craft.Walnut, 1);
        TopRoof(v, -92, half + 15, half * 0.62f, 44, Vg.Col(92, 144, 156), snow);
        Craft.Round(v, -half + 14, -76, half - 40, 2, 4, Craft.Walnut, Craft.L, 1.7f);
        v.Rect(-half + 20, -70, half - 46, 1, Vg.Col(74, 56, 66));
        v.Rect(-half + 20, -14, half - 46, 1, Vg.Col(104, 82, 84));

        // Pared del fondo con las herramientas colgadas y un banco con piezas.
        var steel = Vg.Col(196, 204, 222);
        v.Line(-60, -64, -60, -46, steel, 3.4f);
        v.Arc(-60, -66, 4, 4, 0.8f, 5.5f, steel, 3);
        Hammer(v.At(new Vector2(-40, -54)), 0.6f);
        v.Line(-22, -64, -22, -44, Vg.Col(214, 92, 84), 4);
        v.Line(-22, -50, -22, -40, steel, 2.4f);
        for (var i = 0; i < 3; i++)
            RanchPainter.Piece(v.At(new Vector2(4 + (i * 17), -55), 0, 0.32f), i == 0 ? "gear" : i == 1 ? "tire" : "plate", c.T);
        Craft.Wood(v, -72, -26, -22, -20, Craft.Oak, 1, false, 1.3f);
        v.Line(-68, -20, -68, 0, Craft.L, 3);
        v.Line(-27, -20, -27, 0, Craft.L, 3);
        RanchPainter.Piece(v.At(new Vector2(-58, -33), 0, 0.34f), "piston", c.T);
        RanchPainter.Piece(v.At(new Vector2(-38, -32), 0, 0.3f), "bolt", c.T);
        Shine(v, -8, -40, 20, Warm);

        Panes(c, v, half - 19, -34, 22, 26, Craft.Walnut, 0, 8);
        var sign = v.At(new Vector2(-8, -96), MathF.Sin(c.T) * 0.02f);
        Craft.Wood(sign, -36, -13, 36, 13, Craft.Oak, 4, false, 1.7f);
        RanchPainter.Piece(sign.At(new Vector2(-20, 0), 0, 0.5f), "gear", c.T);
        RanchPainter.Tractor(sign.At(new Vector2(12, 11), 0, 0.27f), TractorLook.Of(farm, "old"), FarmTool.None, 0, 0, false);

        // Neumáticos apilados y una lata de aceite.
        for (var i = 0; i < 3; i++)
        {
            v.Ellipse(half + 20, -4 - (i * 10), 15, 6.4f, Vg.Col(84, 74, 86), Craft.L, 1.5f);
            v.Ellipse(half + 20, -6 - (i * 10), 7, 2.7f, Vg.Col(52, 44, 56));
        }

        Craft.Block(v, -half - 17, -17, -half - 2, 2, 2, Vg.Col(98, 160, 110), 1.4f);
        v.Circle(-half - 9.4f, -7, 3.4f, Vg.Col(255, 232, 150), Craft.L, 1);
        PomTop(c, v, half * 0.5f, -138, Vg.Col(98, 186, 200), 8);
    }

    private static void Windmill(Ctx c, Vg v, bool snow)
    {
        var wall = Vg.Col(246, 234, 212);
        Craft.Shadow(v, 6, 3, 60, 9);
        v.Poly(new Vector2[] { new(-44, 0), new(-29, -128), new(29, -128), new(44, 0) }, wall, Ink(wall), 1.9f);
        v.Poly(new Vector2[] { new(18, -127), new(28, -127), new(43, -1), new(26, -1) }, Vg.WithAlpha(Vg.Darken(wall, 0.4f), 0.3f));
        for (var i = 0; i < 11; i++)
        {
            var y = -112 + (Rnd(i, 91) * 100);
            var x = (Rnd(i, 92) - 0.5f) * 52;
            Craft.Round(v, x - 7, y - 3, x + 7, y + 3, 1.4f, Vg.WithAlpha(Vg.Darken(wall, 0.14f), 0.8f));
        }

        for (var i = 0; i < 6; i++)
            Craft.Round(v, -43 + (i * 14.6f), -11, -30 + (i * 14.6f), 1, 3, Vg.Col(202, 194, 188), Ink(wall), 1.1f);
        TopRoof(v, -124, 37, 6, 40, Vg.Col(214, 116, 84), snow);
        BigDoor(c, v, 0, Vg.Col(126, 160, 96), Craft.Walnut, 36, 58);
        Pane(c, v, 0, -78, 18, 20, Craft.Walnut, true);

        // Aspas: siempre van girando, con viento o sin él.
        var hub = v.At(new Vector2(0, -122), c.T * 0.7f);
        for (var i = 0; i < 4; i++)
        {
            var a = hub.At(Vector2.Zero, i * MathF.PI / 2);
            a.Line(0, 0, 0, -78, Craft.L, 5);
            a.Line(0, 0, 0, -78, Craft.Oak, 2.8f);
            a.Poly(new Vector2[] { new(2, -20), new(21, -23), new(21, -77), new(2, -75) }, i % 2 == 0 ? Vg.Col(255, 250, 238) : Vg.Col(250, 196, 170), Craft.L, 1.5f);
            for (var y = -66; y < -22; y += 11)
                a.Line(2, y, 21, y, Vg.WithAlpha(Craft.Walnut, 0.7f), 1.2f);
            a.Line(11, -22, 11, -76, Vg.WithAlpha(Craft.Walnut, 0.7f), 1.2f);
        }

        RanchPainter.Pom(v.At(new Vector2(0, -122)), 8, Vg.Col(240, 76, 82), c.T);

        // Sacos de pienso en la puerta.
        RanchPainter.FeedSack(v.At(new Vector2(37, -8), 0.05f, 0.72f), c.T);
        RanchPainter.FeedSack(v.At(new Vector2(-38, -6), -0.06f, 0.6f), c.T);
    }

    private static void Market(Ctx c, Vg v, float half)
    {
        var (a, b) = (Vg.Col(110, 178, 108), Vg.Col(255, 250, 236));
        Craft.Shadow(v, 3, 2, half + 6, 8);
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * (half - 12)) - 4, -92, (s * (half - 12)) + 4, 2, Craft.Walnut, 1, true, 1.5f);
        v.Rect(-half + 16, -66, half - 16, -36, Vg.Col(108, 78, 70));
        Craft.Wood(v, -half + 5, -36, half - 5, -28, Craft.Oak, 2, false, 1.6f);
        Craft.Wood(v, -half + 9, -29, half - 9, 1, Craft.Walnut, 2, false, 1.6f);
        Awning(v, -half - 2, half + 2, -98, 25, a, b);
        var goods = new[] { "corn", "beet", "sunflower", "wheat", "mooncarrot" };
        for (var i = 0; i < goods.Length; i++)
        {
            var x = -half + 26 + (i * (half - 26) / 2);
            Craft.Block(v, x - 13, -46, x + 13, -35, 1.6f, Vg.Col(214, 172, 118), 1.3f);
            RanchPainter.CropIcon(v.At(new Vector2(x - 5, -51), -0.2f, 0.42f), goods[i], c.T);
            RanchPainter.CropIcon(v.At(new Vector2(x + 5, -51), 0.2f, 0.42f), goods[i], c.T);
        }

        RanchPainter.Product(v.At(new Vector2(-34, -13), 0, 0.5f), "milk", c.T);
        RanchPainter.Product(v.At(new Vector2(0, -13), 0, 0.5f), "egg", c.T);
        RanchPainter.Product(v.At(new Vector2(34, -13), 0, 0.5f), "wool", c.T);

        // Cartel con una nuez.
        v.Line(-18, -101, -18, -114, Craft.L, 2);
        v.Line(18, -101, 18, -114, Craft.L, 2);
        Craft.Wood(v, -30, -132, 30, -108, Craft.Oak, 4, false, 1.6f);
        GardenPainter.Nut(v, 0, -119, 8.6f);
        Shine(v, 0, -58, 16, Warm);
    }

    /// <summary>La salida al pueblo: un arco de tablas con herraduras y un cartel.</summary>
    private static void FarmGate(Ctx c, Vg v)
    {
        Craft.Shadow(v, 2, 2, 52, 6);
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Wood(v, (s * 40) - 6, -86, (s * 40) + 6, 3, Craft.Walnut, 2, true, 1.7f);
            PlantPot(v, s * 40, 9, 0.7f, Vg.Col(206, 120, 86), Vg.Col(112, 180, 96), s < 0 ? Vg.Col(255, 206, 90) : Vg.Col(250, 140, 170));
        }

        Craft.Wood(v, -54, -98, 54, -84, Craft.Oak, 3, false, 1.7f);
        v.Line(-20, -84, -20, -76, Craft.L, 1.8f);
        v.Line(20, -84, 20, -76, Craft.L, 1.8f);
        Craft.Wood(v, -29, -77, 29, -52, Vg.Lighten(Craft.Oak, 0.2f), 4, false, 1.6f);

        // Flecha y casita: por aquí se vuelve al pueblo.
        v.Tri(-21, -64.6f, -12, -71, -12, -58, Vg.Col(214, 92, 84), Craft.L, 1.2f);
        v.Rect(-12, -67, -4, -62, Vg.Col(214, 92, 84));
        v.Rect(4, -66, 20, -56, Vg.Col(255, 244, 222), Craft.L, 1.2f);
        v.Tri(1, -65, 23, -65, 12, -74, Vg.Col(232, 112, 92), Craft.L, 1.3f);
        PomTop(c, v, 0, -98, Vg.Col(240, 76, 82), 8);
    }

    // ---------------- Cosas del prado ----------------

    public static void FarmProp(ImDrawListPtr dl, TownCam cam, TownProp p, float t, float squash = 0)
    {
        if (p.Kind != "hay")
        {
            VillageProp(dl, cam, p, t);
            return;
        }

        var v = Stand(Ground(dl, cam, t), p.X, p.Y, p.Size);
        v.Stretch *= new Vector2(1 + (squash * 0.14f), 1 - (squash * 0.3f));
        Hay(v);
    }

    private static void Hay(Vg v)
    {
        var straw = Vg.Col(244, 206, 116);
        Craft.Shadow(v, 2, 1, 28, 5);
        v.Ellipse(8, -17, 17, 18, Vg.Darken(straw, 0.16f), Craft.L, 1.7f);
        v.Rect(-9, -35, 8, 1, Vg.Darken(straw, 0.06f));
        v.Line(-9, -35, 8, -35, Craft.L, 1.7f);
        v.Line(-9, 1, 8, 1, Craft.L, 1.7f);
        v.Ellipse(-9, -17, 17, 18, straw, Craft.L, 1.7f);
        v.Arc(-9, -17, 11, 12, 0.3f, 5.4f, Vg.Darken(straw, 0.26f), 1.7f);
        v.Arc(-9, -17, 5, 6, 0.9f, 6, Vg.Darken(straw, 0.26f), 1.6f);
        foreach (var x in new[] { 11f, 18f })
            v.Curve(x - 4, -34, x + 2, -17, x - 4, 1, Vg.Col(214, 100, 92), 2);
        for (var i = 0; i < 5; i++)
            v.Line(-20 + (i * 9), 2, -24 + (i * 10), 5, straw, 1.8f);
    }

    /// <summary>Un tramo de valla de lado a lado (abajo del prado).</summary>
    public static void FarmFence(ImDrawListPtr dl, TownCam cam, float x0, float x1, float y, float t)
    {
        var v = Stand(Ground(dl, cam, t), 0, y);
        var wood = Vg.Col(250, 244, 232);
        foreach (var h in new[] { -24f, -13f })
        {
            v.Rect(x0, h - 3, x1, h + 3, wood, Ink(wood), 1.4f);
            v.Line(x0, h - 1.4f, x1, h - 1.4f, Craft.White, 1.4f);
        }

        for (var x = x0; x <= x1 + 1; x += 33)
        {
            v.Poly(new Vector2[] { new(x - 5, 2), new(x - 5, -30), new(x, -35), new(x + 5, -30), new(x + 5, 2) }, wood, Ink(wood), 1.5f);
            v.Line(x - 2.4f, -28, x - 2.4f, 0, Craft.White, 1.4f);
        }
    }

    /// <summary>Un poste de la valla que va hacia el fondo, con sus dos travesaños hasta el siguiente.</summary>
    public static void FarmPost(ImDrawListPtr dl, TownCam cam, float x, float y, float next, float t)
    {
        var v = Stand(Ground(dl, cam, t), x, y);
        var wood = Vg.Col(250, 244, 232);
        if (next > 0)
        {
            foreach (var h in new[] { -24f, -13f })
            {
                v.Line(0, h, 0, h - next, Ink(wood), 6);
                v.Line(0, h, 0, h - next, wood, 3.6f);
            }
        }

        v.Poly(new Vector2[] { new(-4.4f, 2), new(-4.4f, -30), new(0, -35), new(4.4f, -30), new(4.4f, 2) }, wood, Ink(wood), 1.5f);
    }

    public static void Trough(ImDrawListPtr dl, TownCam cam, Vector2 at, float full, float t)
    {
        var v = Stand(Ground(dl, cam, t), at.X, at.Y);
        Craft.Shadow(v, 2, 2, 62, 7);
        foreach (var s in new[] { -1, 1 })
        {
            v.Line(s * 44, -8, s * 52, 3, Craft.L, 6);
            v.Line(s * 44, -8, s * 52, 3, Craft.Walnut, 3.6f);
        }

        v.Ellipse(0, -26, 56, 9, Vg.Darken(Craft.Oak, 0.45f), Craft.L, 1.6f);
        if (full > 0.02f)
        {
            v.Ellipse(0, -26 - (full * 3), 51, 6 + (full * 3), Vg.Col(236, 196, 108));
            for (var i = 0; i < 16; i++)
                v.Ellipse(-44 + (i * 5.8f), -28 - (full * 6 * Rnd(i, 95)), 3, 2.1f, i % 3 == 0 ? Vg.Col(255, 226, 140) : i % 3 == 1 ? Vg.Col(206, 150, 82) : Vg.Col(150, 190, 100));
        }

        v.Poly(new Vector2[] { new(-57, -25), new(57, -25), new(48, -3), new(-48, -3) }, Craft.Oak, Craft.L, 1.8f);
        v.Line(-53, -15, 53, -15, Vg.Darken(Craft.Oak, 0.34f), 1.4f);
        v.Line(-55, -23, 55, -23, Vg.Lighten(Craft.Oak, 0.3f), 1.6f);
        foreach (var x in new[] { -36f, 36f })
            v.Line(x, -25, x * 0.94f, -3, Vg.Col(120, 118, 136), 3.4f);
        v.Heart(0, -13, 5, Vg.Col(232, 96, 104));
    }

    /// <summary>Espantapájaros con cara de moogle (a los cuervos les hace gracia).</summary>
    public static void Scarecrow(ImDrawListPtr dl, TownCam cam, int hat, float spin, float t)
    {
        var v = Stand(Ground(dl, cam, t), FarmMap.Scarecrow.X, FarmMap.Scarecrow.Y);
        Craft.Shadow(v, 2, 1, 22, 4);
        var b = v.At(Vector2.Zero, MathF.Sin(t * 1.1f) * 0.03f);
        b.Stretch *= new Vector2(MathF.Cos(spin * MathF.Tau), 1);
        Craft.Wood(b, -3.4f, -70, 3.4f, 2, Craft.Walnut, 1, true, 1.5f);
        Craft.Wood(b, -44, -58, 44, -51, Craft.Walnut, 1, false, 1.5f);
        var cloth = Vg.Col(104, 146, 208);
        b.Fan(new Vector2(0, -42), new Vector2[] { new(-37, -63), new(37, -63), new(38, -46), new(18, -44), new(22, -14), new(11, -19), new(3, -12), new(-6, -19), new(-15, -12), new(-21, -17), new(-18, -44), new(-38, -46) }, cloth, Craft.L, 1.8f);
        b.Rect(-11, -40, -1, -30, Vg.Col(238, 148, 96), Craft.L, 1.2f);
        b.Rect(5, -33, 14, -24, Vg.Col(250, 214, 110), Craft.L, 1.2f);
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 4; i++)
                b.Line(s * 38, -55, s * (46 + (i % 2 * 4)), -61 + (i * 5), Vg.Col(244, 206, 116), 2.2f);
        }

        var sack = Vg.Col(238, 218, 180);
        b.Circle(0, -80, 17, sack, Craft.L, 1.8f);
        b.Line(-8, -86, -3, -81, Craft.L, 2);
        b.Line(-3, -86, -8, -81, Craft.L, 2);
        b.Circle(6, -83.4f, 2.6f, Craft.L);
        b.Circle(0, -77, 3.4f, Vg.Col(236, 84, 84), Craft.L, 1.3f);
        Craft.Stitch(b, new Vector2(-8, -71), new Vector2(8, -71), Craft.L, 3);
        ScareHat(b, hat, t);
    }

    /// <summary>Un cuervo pícaro: picotea hasta que lo espantan.</summary>
    public static void Crow(Vg v, float t, bool flying, float dir)
    {
        v.Stretch *= new Vector2(dir, 1);
        var col = Vg.Col(76, 72, 104);
        if (!flying)
            v.Ellipse(0, 1, 13, 3, Vg.Col(20, 20, 40, 70));
        var peck = flying ? 0 : MathF.Max(0, MathF.Sin(t * 5)) * 0.5f;
        if (!flying)
        {
            v.Line(-2, 0, -2, -6, Vg.Col(240, 170, 80), 2);
            v.Line(3, 0, 3, -6, Vg.Col(240, 170, 80), 2);
        }

        v.Tri(-9, -12, -22, -7, -20, -15, Vg.Darken(col, 0.2f), Craft.L, 1.4f);
        v.Ellipse(0, -12, 12, 8.4f, col, Craft.L, 1.7f);
        var w = v.At(new Vector2(-1, -15), flying ? MathF.Sin(t * 22) * 1.1f : 0);
        w.Fan(new Vector2(-4, 1), Craft.Soft(new(5, -3), new(-6, -4), new(-17, 4), new(-6, 7), new(4, 5)), Vg.Darken(col, 0.24f), Craft.L, 1.4f);
        var h = v.At(new Vector2(10, -20), peck);
        h.Circle(0, 0, 7.4f, col, Craft.L, 1.6f);
        h.Tri(5, -3, 5, 4, 17, 2, Vg.Col(248, 184, 84), Craft.L, 1.4f);
        h.Circle(1.6f, -1.6f, 2.6f, Craft.White, Craft.L, 0.9f);
        h.Circle(2.4f, -1.4f, 1.2f, Craft.L);
        h.Line(-2, -6, 4, -4.4f, Craft.L, 1.6f);
        h.Tri(-5, -5, -1, -7, -6, -11, col, Craft.L, 1.1f);
    }

    /// <summary>Cartel para ampliar el campo.</summary>
    public static void RowSign(ImDrawListPtr dl, TownCam cam, Vector2 p, float t)
    {
        var v = Stand(Ground(dl, cam, t), p.X, p.Y);
        Craft.Shadow(v, 1, 1, 14, 3);
        Craft.Wood(v, -3, -26, 3, 2, Craft.Walnut, 1, true, 1.5f);
        Craft.Wood(v, -23, -48, 23, -22, Craft.Oak, 3, false, 1.6f);
        v.Rect(-15, -34, 0, -28, Vg.Col(150, 104, 74), Craft.L, 1);
        v.Rect(-15, -42, 0, -36, Vg.Col(120, 180, 96), Craft.L, 1);
        v.Line(5, -35, 17, -35, Vg.Col(108, 200, 110), 4);
        v.Line(11, -41, 11, -29, Vg.Col(108, 200, 110), 4);
    }

    /// <summary>Entrada de la granja desde el pueblo: un arco de madera con el tractor en el cartel, su vallita y unas balas de paja.</summary>
    private static void FarmFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        v.Ellipse(0, -2, 46, 15, Vg.Col(206, 176, 132, snow ? 120 : 210));
        v.Line(-15, -14, -17, 10, Vg.Col(160, 128, 94, 120), 3);
        v.Line(15, -14, 17, 10, Vg.Col(160, 128, 94, 120), 3);
        Craft.Shadow(v, 2, 2, 90, 7);
        foreach (var s in new[] { -1, 1 })
        {
            // Vallita a cada lado del arco.
            var (from, to) = s < 0 ? (-90f, -50f) : (50f, 90f);
            Craft.Round(v, from, -25, to, -19, 1.5f, Craft.White, Craft.L, 1.3f);
            Craft.Round(v, from, -13, to, -7, 1.5f, Craft.White, Craft.L, 1.3f);
            for (var x = 0; x < 3; x++)
            {
                var px = s * (58 + (x * 13));
                v.Poly(new Vector2[] { new(px - 4, 2), new(px - 4, -29), new(px, -35), new(px + 4, -29), new(px + 4, 2) }, Craft.White, Craft.L, 1.4f);
                if (snow)
                    v.Ellipse(px, -34, 4.4f, 2.4f, Vg.Col(255, 255, 255));
            }

            Craft.Wood(v, (s * 46) - 7, -104, (s * 46) + 7, 3, Craft.Walnut, 2, true, 1.8f);
            Craft.Round(v, (s * 46) - 9, -3, (s * 46) + 9, 6, 2, Vg.Col(160, 160, 172), Craft.L, 1.5f);
            v.Line(s * 39, -80, s * 24, -100, Craft.L, 7);
            v.Line(s * 39, -80, s * 24, -100, Vg.Lighten(Craft.Walnut, 0.12f), 4);
        }

        Craft.Wood(v, -64, -116, 64, -100, Craft.Oak, 4, false, 1.8f);
        if (snow)
            Craft.Round(v, -62, -121, 62, -114, 3.4f, Vg.Col(255, 255, 255), Vg.Col(196, 212, 232), 1.1f);

        // El cartel, colgado del arco.
        v.Line(-22, -100, -22, -92, Craft.L, 1.8f);
        v.Line(22, -100, 22, -92, Craft.L, 1.8f);
        Craft.Wood(v, -32, -93, 32, -56, Vg.Lighten(Craft.Oak, 0.2f), 5, false, 1.7f);
        RanchPainter.Tractor(v.At(new Vector2(-1, -61), 0, 0.36f), new TractorLook("old", 1, 1, 0, 0, 0, 2), FarmTool.None, 0, 0, false);
        PomTop(c, v, 0, -117, Vg.Col(240, 76, 82), 9);
        Hay(v.At(new Vector2(-76, 9), 0, 0.72f));
        PlantPot(v, 74, 10, 0.72f, Vg.Col(206, 120, 86), Vg.Col(112, 180, 96), Vg.Col(255, 206, 90));
    }
}
