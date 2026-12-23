using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Árboles, obras, cosas del suelo y luz del pueblo.</summary>
public static partial class ScenePainter
{
    public static void VillageProp(ImDrawListPtr dl, TownCam cam, TownProp p, float t)
    {
        var c = Ground(dl, cam, t);
        var look = Seasonal();
        var seed = (int)(p.X + (p.Y * 3));
        switch (p.Kind)
        {
            case "oak":
                Oak(c, p.X, p.Y, p.Size * 0.56f, p.Size * 0.125f, Vg.Col(146, 104, 80), seed % 2 == 0 ? look.Leaf : look.Leaf2, seed);
                break;
            case "fir":
                FirTree(c, p.X, p.Y + 4, p.Size, look.Pine, true, look.Snow);
                break;
            case "sakura" when Seasons.Now == Season.Spring:
                Sakura(c, p.X, p.Y, p.Size);
                break;
            case "sakura":
                Tree(c, p.X, p.Y, p.Size * 0.82f, Seasons.Now == Season.Autumn ? Vg.Col(244, 194, 92) : look.Leaf, Vg.Col(134, 92, 84));
                break;
            case "bush":
                Bush(c, p.X, p.Y, p.Size * 0.82f, look.Snow ? Vg.Col(212, 228, 232) : Vg.Darken(look.Leaf, 0.08f), (seed % 3) switch { 0 => Vg.Col(255, 170, 200), 1 => Vg.Col(255, 236, 150), _ => Vg.Col(196, 176, 255) });
                break;
            case "toadstool":
                Toadstool(c, p.X, p.Y, p.Size * 1.3f, p.Size * 0.9f, seed % 2 == 0 ? Vg.Col(232, 92, 92) : Vg.Col(120, 150, 226), seed);
                break;
            case "palm":
                GreatPalm(c, p.X, p.Y, p.Size, seed % 2 == 0 ? 1 : -1);
                break;
            case "rock":
                Boulder(c, p.X, p.Y, p.Size, look.Snow);
                break;
            case "greattree":
                Oak(c, p.X, p.Y, p.Size * 0.56f, p.Size * 0.15f, Vg.Col(150, 108, 82), look.Leaf, 5);
                HutDoor(c, p.X, p.Y + 2, 1.5f);
                ClubFront(c, p.X, p.Y);
                break;
        }

        SealLights(dl);
    }

    private static void Boulder(Ctx c, float x, float y, float r, bool snow)
    {
        var v = Stand(c, x, y);
        var rock = Vg.Col(178, 172, 178);
        Craft.Shadow(v, 2, 1, r * 1.15f, r * 0.22f);
        v.Fan(new Vector2(0, -r * 0.4f), Craft.Soft(new(-r, 0), new(-r * 0.92f, -r * 0.5f), new(-r * 0.4f, -r * 0.92f), new(r * 0.3f, -r * 0.86f), new(r * 0.9f, -r * 0.44f), new(r, 0), new(0, r * 0.1f)), rock, Ink(rock), 1.8f);
        v.Fan(new Vector2(-r * 0.2f, -r * 0.6f), Craft.Soft(new(-r * 0.78f, -r * 0.46f), new(-r * 0.36f, -r * 0.82f), new(r * 0.22f, -r * 0.76f), new(-r * 0.1f, -r * 0.5f)), Vg.Lighten(rock, 0.3f));
        v.Curve(r * 0.2f, -r * 0.6f, r * 0.34f, -r * 0.36f, r * 0.24f, -r * 0.1f, Vg.Darken(rock, 0.34f), 1.5f);
        v.Ellipse(-r * 0.55f, -r * 0.06f, r * 0.34f, r * 0.13f, snow ? Craft.White : Vg.Col(122, 172, 98));
        v.Ellipse(r * 0.1f, -r * 0.86f, r * 0.36f, r * 0.12f, snow ? Craft.White : Vg.Col(132, 182, 104));
    }

    // ---------------- Obras ----------------

    /// <summary>Una farola de la obra de las farolas.</summary>
    public static void VillageLamp(ImDrawListPtr dl, TownCam cam, float x, float y, float t)
    {
        LampPost(Ground(dl, cam, t), x, y, 96);
        SealLights(dl);
    }

    /// <summary>Banderines de farola a farola.</summary>
    public static void VillageBunting(ImDrawListPtr dl, TownCam cam, float x0, float x1, float y, float t) => Bunting(Ground(dl, cam, t), x0, x1, y, 11);

    public static void VillageBench(ImDrawListPtr dl, TownCam cam, Vector2 p, float t)
    {
        var v = Stand(Ground(dl, cam, t), p.X, p.Y);
        Craft.Shadow(v, 0, 0, 34);
        var iron = Vg.Col(84, 82, 104);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 25, 1, s * 21, -14, s * 26, -18, iron, 4);
            v.Curve(s * 25, -18, s * 30, -30, s * 25, -40, iron, 3.4f);
            v.Curve(s * 26, -18, s * 34, -22, s * 31, -12, iron, 2.6f);
        }

        for (var i = 0; i < 2; i++)
            Craft.Wood(v, -30, -39 + (i * 9), 30, -32 + (i * 9), Craft.Oak, 2, false, 1.5f);
        Craft.Wood(v, -31, -20, 31, -13, Vg.Lighten(Craft.Oak, 0.12f), 2, false, 1.5f);
        v.Heart(0, -37.4f, 3.4f, Vg.Col(206, 92, 84));
    }

    public static void VillageWork(ImDrawListPtr dl, TownCam cam, string id, float t)
    {
        var c = Ground(dl, cam, t);
        var p = TownMap.WorkSpots[id];
        switch (id)
        {
            case "fountain":
                Fountain(c, p.X, p.Y, 1.3f, Vg.Col(222, 214, 214));
                break;
            case "stage":
                Bandstand(c, p.X, p.Y);
                break;
            case "clock":
                StreetClock(c, p.X, p.Y);
                break;
            case "statue":
                MogStatue(c, p.X, p.Y);
                break;
            case RestCatalog.Spring:
                StreetSpring(c, p.X, p.Y);
                break;
        }

        SealLights(dl);
    }

    /// <summary>Media parte del quiosco, para poner a quien toca en medio: la tarima y lo de detrás, o los postes de delante y el tejado.</summary>
    public static void BandstandHalf(ImDrawListPtr dl, TownCam cam, bool front, float t)
    {
        var c = Ground(dl, cam, t);
        var p = TownMap.WorkSpots["stage"];
        if (front)
            BandstandFront(c, p.X, p.Y);
        else
            BandstandBack(c, p.X, p.Y, true);
        SealLights(dl);
    }

    /// <summary>Quiosco de música, con su tejadillo y su tarima.</summary>
    private static void Bandstand(Ctx c, float x, float y)
    {
        BandstandBack(c, x, y, false);
        BandstandFront(c, x, y);
    }

    private static readonly uint BandstandWood = Vg.Col(250, 244, 232);

    private static void BandstandBack(Ctx c, float x, float y, bool playing)
    {
        var v = Stand(c, x, y);
        var wood = BandstandWood;
        v.Ellipse(3, 8, 92, 24, Vg.Col(30, 30, 44, 64));
        v.Ellipse(0, 4, 84, 24, Vg.Col(176, 126, 90), Ink(Vg.Col(176, 126, 90)), 1.7f);
        v.Ellipse(0, -6, 84, 24, Vg.Col(222, 170, 118), Ink(Vg.Col(176, 126, 90)), 1.7f);
        for (var i = -4; i <= 4; i++)
            v.Line(i * 17, -6 - (MathF.Sqrt(1 - (i * i / 25f)) * 22), i * 17, -6 + (MathF.Sqrt(1 - (i * i / 25f)) * 22), Vg.Col(180, 128, 86, 170), 1.3f);
        foreach (var (px, py) in new[] { (-46f, -22f), (46f, -22f) })
            Craft.Block(v, px - 3.6f, py - 94, px + 3.6f, py, 1.4f, wood, 1.4f);
        for (var i = 0; i < 9; i++)
            Craft.Round(v, -44 + (i * 10.6f), -42, -41 + (i * 10.6f), -24, 1, wood, Ink(wood), 0.9f);
        Craft.Round(v, -48, -46, 48, -41, 2, wood, Ink(wood), 1.3f);

        if (playing)
        {
            // En pleno concierto, luz cálida bajo el tejado y sobre la tarima.
            v.Soft(0, -48, 78, 56, Vg.Col(255, 226, 150), 0.5f, 0.1f);
            v.Soft(0, -5, 66, 17, Vg.Col(255, 240, 190), 0.6f, 0.2f);
            return;
        }

        // Un atril con su partitura.
        var m = v.At(new Vector2(-24, -12));
        m.Line(0, 0, 0, -26, Craft.L, 2.6f);
        m.Poly(new Vector2[] { new(-9, -36), new(10, -38), new(8, -25), new(-8, -24) }, Craft.Linen, Craft.L, 1.4f);
        Craft.Notes(v, 12, -66, c.T, 13);
    }

    private static void BandstandFront(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var wood = BandstandWood;
        var roof = Vg.Col(224, 104, 112);
        foreach (var s in new[] { -1, 1 })
            Craft.Block(v, (s * 74) - 4, -102, (s * 74) + 4, 0, 1.6f, wood, 1.5f);
        TopRoof(v, -98, 98, 18, 46, roof, Seasons.Now == Season.Winter);
        for (var i = 0; i < 12; i++)
        {
            var col = i % 2 == 0 ? Craft.Linen : roof;
            v.Ellipse(-88 + (i * 16), -94, 8, 7, col, Ink(roof), 1.2f);
        }

        PomTop(c, v, 0, -145, Vg.Col(250, 206, 98), 8);
        foreach (var s in new[] { -1, 1 })
            Shine(v, s * 74, -84, 6, Warm);
    }

    private static void StreetClock(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var iron = Vg.Col(82, 102, 110);
        Craft.Shadow(v, 0, 1, 27, 6);
        Craft.Block(v, -19, -15, 19, 2, 3, Vg.Col(206, 200, 196), 1.6f);
        Craft.Block(v, -12, -30, 12, -14, 3, iron, 1.6f);
        Craft.Block(v, -5.4f, -100, 5.4f, -28, 2, iron, 1.6f);
        foreach (var yy in new[] { -48f, -78f })
            Craft.Knob(v, 0, yy, 8, Vg.Lighten(iron, 0.16f));
        foreach (var s in new[] { -1, 1 })
            v.Curve(0, -92, s * 24, -92, s * 21, -112, iron, 4);
        v.Circle(0, -126, 29, iron, Craft.L, 2);
        v.Circle(0, -126, 24, Vg.Mix(Vg.Col(255, 252, 240), Vg.Col(255, 230, 160), c.Night), Craft.L, 1.4f);
        for (var i = 0; i < 12; i++)
        {
            var (sn, cs) = MathF.SinCos(i * MathF.Tau / 12);
            v.Line(cs * 18, -126 + (sn * 18), cs * 22, -126 + (sn * 22), Craft.L, i % 3 == 0 ? 2.8f : 1.4f);
        }

        var minute = Hour % 1 * MathF.Tau;
        var hour = Hour % 12 / 12 * MathF.Tau;
        v.Line(0, -126, MathF.Sin(hour) * 11, -126 - (MathF.Cos(hour) * 11), Craft.L, 3.6f);
        v.Line(0, -126, MathF.Sin(minute) * 18, -126 - (MathF.Cos(minute) * 18), Vg.Col(214, 78, 84), 2.4f);
        Craft.Knob(v, 0, -126, 2.8f);
        PomTop(c, v, 0, -153, Vg.Col(232, 82, 88), 7);
        Shine(v, 0, -126, 13, Vg.Col(255, 226, 150));
    }

    /// <summary>La estatua dorada: un moogle con capa que saluda desde su pedestal.</summary>
    private static void MogStatue(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var stone = Vg.Col(214, 208, 206);
        Craft.Shadow(v, 0, 2, 40, 8);
        Craft.Block(v, -34, -13, 34, 5, 3, stone, 1.7f);
        Craft.Block(v, -26, -40, 26, -12, 3, Vg.Lighten(stone, 0.2f), 1.7f);
        Craft.Round(v, -17, -34, 17, -20, 2, Craft.Gold, Ink(Craft.Gold), 1.4f);
        v.Heart(0, -29, 5, Vg.Col(214, 84, 92));
        GoldMog(v.At(new Vector2(0, -40)), c.T);
    }

    /// <summary>Un moogle todo de oro, con la mano en alto.</summary>
    internal static void GoldMog(Vg v, float t)
    {
        var gold = Craft.Gold;
        var line = Ink(gold);
        var shade = Vg.Darken(gold, 0.18f);
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 3; i++)
                v.Ellipse(s * (22 + (i * 5)), -46 + (i * 7), 12 - (i * 2), 5, shade, line, 1.4f);
            v.Ellipse(s * 9, -3, 8, 5, shade, line, 1.5f);
        }

        v.Ellipse(0, -21, 18, 19, gold, line, 1.8f);
        v.Curve(17, -28, 26, -40, 27, -52, line, 10);
        v.Curve(17, -28, 26, -40, 27, -52, gold, 7);
        v.Curve(-15, -27, -24, -20, -17, -13, line, 9);
        v.Curve(-15, -27, -24, -20, -17, -13, gold, 6);
        v.Ellipse(0, -55, 27, 23, gold, line, 1.9f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Tri(s * 10, -74, s * 25, -67, s * 23, -87, gold, line, 1.6f);
            v.Arc(s * 9, -57, 4, 3.4f, 3.3f, 6.1f, line, 2.2f);
        }

        v.Ellipse(0, -50, 4.4f, 3.4f, Vg.Col(206, 124, 70), line, 1.2f);
        v.Arc(0, -47, 5, 4, 0.3f, 2.8f, line, 1.9f);
        v.Curve(0, -78, 2, -88, 0, -96, line, 2.6f);
        v.Circle(0, -102, 7.4f, Vg.Lighten(gold, 0.2f), line, 1.6f);
        v.Curve(-20, -62, -18, -72, -8, -75, Vg.Lighten(gold, 0.75f), 3.4f);
        v.Curve(-12, -30, -13, -22, -10, -14, Vg.Lighten(gold, 0.7f), 3);
        for (var i = 0; i < 3; i++)
        {
            var a = MathF.Max(0, MathF.Sin((t * 2) + (i * 2.1f)));
            v.Star(new[] { -24f, 20f, 4f }[i], new[] { -40f, -72f, -14f }[i], 5 * a, Vg.WithAlpha(Craft.White, a), t);
        }
    }

    // ---------------- La colina y la playa ----------------

    public static void VillageTelescope(ImDrawListPtr dl, TownCam cam, Vector2 p, float t, bool ready)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, p.X, p.Y);
        Craft.Shadow(v, 0, 1, 26, 6);
        foreach (var x in new[] { -17, 0, 17 })
        {
            v.Line(0, -38, x, x == 0 ? 3 : -1, Craft.L, 6);
            v.Line(0, -38, x, x == 0 ? 3 : -1, Craft.Walnut, 3.6f);
        }

        Craft.Knob(v, 0, -40, 6);
        var s = v.At(new Vector2(0, -44), -0.62f);
        Craft.Block(s, -24, -7, 14, 7, 3, Vg.Col(94, 132, 196), 1.7f);
        Craft.Block(s, 12, -9, 38, 9, 3, Craft.Gold, 1.7f);
        Craft.Block(s, -34, -5, -22, 5, 2, Craft.Gold, 1.6f);
        s.Line(-18, -3.4f, 8, -3.4f, Vg.Col(255, 255, 255, 150), 2);
        if (ready)
            v.Star(34, -78, 5 + (MathF.Sin(t * 3) * 1.6f), Vg.Col(255, 236, 140), t * 0.6f);
    }

    public static void VillageBell(ImDrawListPtr dl, TownCam cam, Vector2 p, float t, float ring)
    {
        var v = Stand(Ground(dl, cam, t), p.X, p.Y);
        Craft.Shadow(v, 0, 1, 36, 7);
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * 27) - 4, -78, (s * 27) + 4, 2, Craft.Walnut, 2, true, 1.6f);
        Craft.Wood(v, -38, -86, 38, -76, Craft.Oak, 3, false, 1.6f);
        TopRoof(v, -84, 46, 8, 24, Vg.Col(94, 132, 176), Seasons.Now == Season.Winter);
        var b = v.At(new Vector2(0, -76), ring > 0 ? MathF.Sin(ring * 14) * 0.5f * ring : MathF.Sin(t * 0.8f) * 0.03f);
        b.Line(0, 0, 0, 8, Craft.L, 3);
        b.Circle(0, 45, 4.4f, Vg.Col(150, 110, 60), Craft.L, 1.4f);
        b.Fan(new Vector2(0, 26), Craft.Soft(new(-6, 8), new(6, 8), new(13, 20), new(15, 34), new(21, 42), new(-21, 42), new(-15, 34), new(-13, 20)), Craft.Gold, Craft.L, 1.8f);
        b.Curve(-7, 14, -11, 24, -11, 34, Vg.Lighten(Craft.Gold, 0.7f), 2.6f);
    }

    public static void VillageBottle(ImDrawListPtr dl, TownCam cam, Vector2 p, float t)
    {
        var v = Stand(Ground(dl, cam, t), p.X, p.Y);
        v.Ellipse(0, 1, 18, 4, Vg.Col(120, 90, 50, 80));
        MessageBottle(v.At(new Vector2(0, -7), -1.25f + (MathF.Sin(t * 1.4f) * 0.05f)));
        v.Star(13, -19, 4 * MathF.Max(0, MathF.Sin(t * 2.6f)), Craft.White, t);
    }

    internal static void MessageBottle(Vg v)
    {
        var glass = Vg.Col(130, 206, 190, 200);
        v.Fan(new Vector2(0, 4), Craft.Soft(new(-8, 14), new(-8.4f, -2), new(-3.4f, -9), new(-3, -17), new(3, -17), new(3.4f, -9), new(8.4f, -2), new(8, 14)), glass, Craft.L, 1.6f);
        Craft.Round(v, -4, -5, 4, 11, 1.4f, Vg.Col(252, 240, 208), Vg.Col(170, 130, 90), 1);
        v.Line(-4, 2, 4, 2, Vg.Col(226, 84, 84), 2);
        Craft.Round(v, -3.4f, -22, 3.4f, -15, 1, Vg.Col(196, 142, 94), Craft.L, 1.2f);
        v.Curve(-5.6f, -1, -6, 5, -5.4f, 10, Vg.Col(255, 255, 255, 170), 1.6f);
    }

    // ---------------- Cosas del suelo ----------------

    /// <summary>Lo que se recoge por el pueblo. El origen es el suelo; ocupa unas 24 unidades.</summary>
    public static void Pickup(Vg v, string kind, float t)
    {
        switch (kind)
        {
            case "branch":
                v.Line(-11, -2, 10, -9, Craft.L, 6);
                v.Line(-11, -2, 10, -9, Vg.Col(170, 116, 78), 3.8f);
                v.Line(-1, -6, 3, -16, Craft.L, 4.4f);
                v.Line(-1, -6, 3, -16, Vg.Col(170, 116, 78), 2.6f);
                v.Ellipse(5, -18, 4.4f, 2.6f, Vg.Col(124, 186, 98), Vg.Col(72, 124, 66), 1);
                v.Line(-7, -4, 4, -7.6f, Vg.Col(206, 154, 110), 1.2f);
                break;
            case "stone":
                Orb(v, -4, -6, 9, 7, Vg.Col(176, 180, 196), 1.5f);
                Orb(v, 7, -4, 6, 4.6f, Vg.Col(196, 190, 190), 1.4f);
                break;
            case "flower":
                foreach (var (x, h, col) in new[] { (-6f, 13f, Vg.Col(255, 150, 180)), (6f, 14f, Vg.Col(255, 214, 100)), (0f, 19f, Vg.Col(190, 156, 250)) })
                {
                    v.Curve(0, 0, x * 0.4f, -h * 0.5f, x, -h, Vg.Col(96, 158, 86), 2);
                    MogPainter.Blossom(v, x, -h, 4.8f, col, Craft.Gold, Vg.WithAlpha(Ink(col), 0.8f));
                }

                break;
            case "feather":
                var f = v.At(new Vector2(0, -8), 0.7f + (MathF.Sin(t * 1.5f) * 0.08f));
                f.Fan(new Vector2(0, -2), Craft.Soft(new(0, 9), new(-6, 2), new(-5, -8), new(0, -15), new(5, -8), new(6, 2)), Vg.Col(240, 246, 255), Vg.Col(120, 140, 180), 1.4f);
                f.Line(0, 14, 0, -11, Vg.Col(150, 170, 206), 1.4f);
                f.Line(0, 2, -4.4f, -2, Vg.Col(150, 170, 206), 1);
                f.Line(0, -3, 4, -7, Vg.Col(150, 170, 206), 1);
                break;
            case "shell":
                var pink = Vg.Col(255, 186, 176);
                v.Fan(new Vector2(0, -6), Craft.Soft(new(-3, 0), new(-11, -7), new(-8, -15), new(0, -18), new(8, -15), new(11, -7), new(3, 0)), pink, Ink(pink), 1.5f);
                for (var i = -2; i <= 2; i++)
                    v.Line(0, -1, i * 4.4f, -15 + (MathF.Abs(i) * 1.6f), Vg.Darken(pink, 0.24f), 1.2f);
                break;

            // Encargos.
            case "mushroom":
                GardenPainter.Shroom(v, 0, 0, 15, 18, Vg.Col(232, 92, 92), 4, false);
                break;
            case "acorn":
                v.Ellipse(0, -7, 6, 7.4f, Vg.Col(196, 138, 74), Craft.L, 1.5f);
                v.Ellipse(-2, -7.6f, 1.4f, 3.2f, Vg.Col(240, 200, 140));
                v.Ellipse(0, -13, 7.2f, 4, Vg.Col(130, 88, 56), Craft.L, 1.5f);
                v.Line(0, -16, 2, -20, Craft.L, 2.2f);
                break;
            case "daisy":
                v.Line(0, 0, 0, -13, Vg.Col(96, 158, 86), 2.4f);
                v.Ellipse(-4, -4, 4.4f, 2, Vg.Col(112, 180, 92));
                for (var i = 0; i < 9; i++)
                {
                    var (sn, cs) = MathF.SinCos(i * MathF.Tau / 9);
                    v.Ellipse(cs * 6, -16 + (sn * 5.4f), 3, 2.6f, Craft.White, Vg.Col(170, 170, 200), 0.8f);
                }

                v.Circle(0, -16, 3.6f, Vg.Col(252, 206, 80), Craft.L, 1.1f);
                break;
            case "leaf":
                foreach (var (x, y, r, col) in new[] { (-5f, -5f, 0.5f, Vg.Col(236, 150, 70)), (6f, -7f, -0.6f, Vg.Col(216, 96, 70)), (0f, -11f, 0.1f, Vg.Col(246, 198, 90)) })
                {
                    var l = v.At(new Vector2(x, y), r);
                    l.Fan(Vector2.Zero, Craft.Soft(new(0, -8), new(5, -2), new(3, 5), new(0, 7), new(-3, 5), new(-5, -2)), col, Ink(col), 1.3f);
                    l.Line(0, -5, 0, 10, Ink(col), 1.2f);
                }

                break;
            case "lost":
                Craft.Block(v, -10, -14, 10, 0, 3, Vg.Col(236, 176, 96), 1.6f);
                v.Curve(-6, -14, 0, -24, 6, -14, Craft.L, 2.6f);
                v.Heart(0, -9, 5, Vg.Col(232, 86, 98));
                break;

            // Una huella de un rastro.
            case "paw":
                v.Ellipse(0, -2, 13, 6, Vg.Col(255, 226, 150, 120));
                Paw(v.At(new Vector2(0, -3)), 8, Vg.Col(120, 80, 62));
                break;

            // Historias.
            case "page":
                Paper(v, 0.12f);
                for (var i = 0; i < 4; i++)
                    v.Line(-5, -17 + (i * 4), 5 - (i % 2 * 3), -16 + (i * 4), Vg.Col(150, 120, 110), 1.2f);
                v.Circle(3, -5, 2.4f, Vg.Col(232, 120, 90, 150));
                break;
            case "map":
                Paper(v, -0.1f);
                v.Curve(-6, -5, 0, -9, -1, -13, Vg.Col(206, 84, 72), 1.6f);
                v.Line(1, -18, 5, -14, Vg.Col(206, 60, 60), 2);
                v.Line(5, -18, 1, -14, Vg.Col(206, 60, 60), 2);
                break;
            case "note":
                var bob = MathF.Sin(t * 2.2f) * 2;
                v.Ellipse(0, 0, 8, 2, Vg.Col(40, 30, 60, 70));
                var violet = Vg.Col(196, 130, 240);
                v.Ellipse(-5, -7 + bob, 5.4f, 4.2f, violet, Craft.L, 1.5f);
                v.Ellipse(8, -10 + bob, 5.4f, 4.2f, violet, Craft.L, 1.5f);
                v.Line(-1, -8 + bob, -1, -24 + bob, Craft.L, 2.6f);
                v.Line(12, -11 + bob, 12, -27 + bob, Craft.L, 2.6f);
                v.Line(-1, -24 + bob, 12, -27 + bob, Craft.L, 4.4f);
                break;
            case "letter":
                Craft.Round(v, -12, -17, 12, 0, 2, Craft.Linen, Craft.L, 1.6f);
                v.Line(-12, -17, 0, -7, Craft.L, 1.5f);
                v.Line(12, -17, 0, -7, Craft.L, 1.5f);
                v.Circle(0, -7, 3.2f, Vg.Col(226, 76, 84), Craft.L, 1);
                break;
            case "ore":
                GardenPainter.Skin(v, Vg.Col(112, 104, 122), 1.6f, new(-12, 0), new(-10, -10), new(-2, -15), new(8, -12), new(12, -2), new(8, 0));
                foreach (var (x, y) in new[] { (-5f, -8f), (4f, -9f), (5f, -3f), (-7f, -3f) })
                    v.Poly(new Vector2[] { new(x - 3, y), new(x, y - 3.4f), new(x + 3, y), new(x, y + 2.6f) }, Vg.Col(120, 214, 240), Vg.Col(60, 120, 160), 0.9f);
                break;
            case "fossil":
                Orb(v, 0, -8, 12, 9.4f, Vg.Col(206, 182, 148), 1.6f);
                v.Arc(0, -8, 7, 5.6f, 0, 5.2f, Vg.Col(140, 108, 84), 2);
                v.Arc(1, -8, 3.6f, 2.8f, 1, 6.6f, Vg.Col(140, 108, 84), 1.8f);
                break;
            default:
                TalePickup(v, kind, t);
                break;
        }
    }

    private static void Paper(Vg v, float turn)
    {
        var p = v.At(new Vector2(0, -11), turn);
        p.Fan(Vector2.Zero, new Vector2[] { new(-9, -11), new(5, -11), new(9, -7), new(9, 11), new(3, 9), new(-3, 11), new(-9, 9) }, Vg.Col(252, 240, 208), Craft.L, 1.5f);
        p.Tri(5, -11, 9, -7, 5, -7, Vg.Col(222, 200, 160), Craft.L, 1);
    }

    // ---------------- Luz y tiempo ----------------

    /// <summary>Lo último: atardecer, noche, luces y lluvia o nieve.</summary>
    public static void VillageLight(ImDrawListPtr dl, TownCam cam, float t, bool raining, bool snowing)
    {
        // De día las luces casi no se notan: no hace falta mirar cuáles se ven.
        var (day, _) = LightAt(Hour);
        if (day > 0.92f)
            Lights.Clear();
        Lighting(dl, cam.Min, cam.Max, "town", t);
        if (!raining)
            return;
        dl.AddRectFilled(cam.Min, cam.Max, Vg.Col(70, 84, 120, 38));
        var u = cam.Size.Y / 330;
        var n = (int)Math.Clamp(cam.Size.X / u * 0.24f, 40, 170);
        for (var i = 0; i < n; i++)
        {
            var speed = snowing ? 34 + (Rnd(i, 3) * 22) : 420 + (Rnd(i, 3) * 160);
            var y = ((Rnd(i, 1) * 360) + (t * speed)) % 360;
            var x = (Rnd(i, 2) * (cam.Size.X / u)) + (snowing ? MathF.Sin((t * 0.8f) + i) * 10 : -y * 0.14f);
            var p = cam.Min + (new Vector2(x, y - 15) * u);
            if (snowing)
                dl.AddCircleFilled(p, (1.2f + (Rnd(i, 4) * 1.5f)) * u, Vg.Col(255, 255, 255, 220), 8);
            else
                dl.AddLine(p, p + (new Vector2(-1.8f, 13) * u), Vg.Col(206, 226, 250, 130), 1.1f * u);
        }
    }
}
