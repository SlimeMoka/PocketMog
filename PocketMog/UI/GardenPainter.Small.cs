using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los adornos pequeños del huerto (farolas, macetas, casitas de bichos, aboneras...), los bichos y los iconos.</summary>
public static partial class GardenPainter
{
    private static void SmallObject(Vg v, string id, float t, bool glow)
    {
        switch (id)
        {
            case "gdec_gnome": Gnome(v, t); break;
            case "gdec_sundial": Sundial(v, t); break;
            case "gdec_nophica": Nophica(v, t, glow); break;
            case "gdec_pots_herbs": Pots(v, t, false); break;
            case "gdec_pots_flowers": Pots(v, t, true); break;
            case "gdec_bug_hotel": BugHotel(v, t); break;
            case "gdec_ladybug_house": LadybugHouse(v, t); break;
            case "gdec_greenhouse": Greenhouse(v, t, glow); break;
            case "gdec_owl_post": OwlPost(v, t); break;
            case "gdec_compost": Compost(v, t); break;
            case "gdec_wormery": Wormery(v, t); break;
            case "gdec_compost_mog": CompostMog(v, t); break;
            case "gdec_mushroom_lamps": MushroomLamps(v, t, glow); break;
            case "gdec_starlights": StarLamp(v, t, glow); break;
            case "gdec_lanterns": LanternPost(v, t, glow); break;
            case "gdec_crystal_lamps": CrystalLamp(v, t, glow); break;
            case "gdec_fairylights": FairyLights(v, t); break;
        }
    }

    // ---------------- Luces ----------------

    /// <summary>Bombillita de guirnalda con su casquillo; (x, y) es donde cuelga del cable.</summary>
    internal static void Bulb(Vg v, float x, float y, uint col, float t)
    {
        var on = 0.6f + (0.4f * MathF.Sin((t * 2.4f) + x));
        v.Circle(x, y + 4, 5.4f, Vg.WithAlpha(col, 0.2f * on));
        MogPainter.Horn(v, new Vector2(x - 1, y + 1.4f), new Vector2(x - 3.6f, y + 5.4f), new Vector2(x, y + 7), new Vector2(x + 3.6f, y + 5.4f), new Vector2(x + 1, y + 1.4f), col, L, 0.9f);
        v.Ellipse(x - 0.6f, y + 4, 0.6f, 1.1f, Vg.Lighten(col, 0.8f));
        v.Rect(x - 1.2f, y - 0.2f, x + 1.2f, y + 1.8f, Vg.Col(96, 118, 96), L, 0.7f);
    }

    private static void FairyLights(Vg v, float t)
    {
        foreach (var s in new[] { -1, 1 })
        {
            Beam(v, s * 27, -31, s * 27, 0, 1.8f, Vg.Col(182, 126, 82));
            Craft.Knob(v, s * 27, -32, 1.8f, Vg.Col(240, 110, 130));
            Tuft(v, s * 27, 1, 0.6f, t, s);
        }

        var a = new Vector2(-27, -30);
        var c = new Vector2(0, -16);
        var b = new Vector2(27, -30);
        v.Curve(a.X, a.Y, c.X, c.Y, b.X, b.Y, Vg.Mix(L, Vg.Col(70, 110, 80), 0.5f), 1.3f);
        for (var i = 1; i < 7; i++)
        {
            var p = MogPainter.Quad(a, c, b, i / 7f);
            if (i % 2 == 0)
                Sprig(v, p.X - 3, p.Y, 3.6f, -1, Vg.Col(112, 180, 92));
            Bulb(v, p.X, p.Y, Vg.Hsv(i * 0.17f % 1, 0.52f, 1), t);
        }
    }

    /// <summary>Pie de farola de hierro con su base torneada.</summary>
    private static void LampPole(Vg v, float h, uint iron)
    {
        Craft.Shadow(v, 0.6f, 0, 7, 2);
        Craft.Round(v, -5, -3, 5, 0.6f, 1.2f, iron, L, 1.1f);
        Craft.Round(v, -3.4f, -6.4f, 3.4f, -2.6f, 1.2f, Vg.Lighten(iron, 0.1f), L, 1.1f);
        v.Line(0, -5, 0, -h, L, 3.8f);
        v.Line(0, -5, 0, -h + 0.6f, iron, 2.2f);
        v.Line(-0.6f, -7, -0.6f, -h + 1, Vg.Lighten(iron, 0.45f), 0.7f);
        Craft.Knob(v, 0, -h * 0.46f, 1.9f);
    }

    private static void StarLamp(Vg v, float t, bool glow)
    {
        var iron = Vg.Col(104, 98, 142);
        LampPole(v, 50, iron);
        v.Curve(0, -49, 2, -59, 10, -54, L, 3);
        v.Curve(0, -49, 2, -59, 10, -54, iron, 1.5f);
        v.Curve(10, -54, 13.6f, -51.4f, 12, -48.4f, L, 2.4f);
        v.Curve(10, -54, 13.6f, -51.4f, 12, -48.4f, iron, 1.1f);
        v.Curve(0, -44, 5, -45, 6, -51, iron, 1.1f);
        var tw = 0.8f + (0.2f * MathF.Sin(t * 3));
        var turn = MathF.Sin(t) * 0.2f;
        v.Circle(12, -40, 11 * tw, Vg.Col(255, 232, 140, 46));
        v.Circle(12, -40, 8 * tw, Vg.Col(255, 240, 170, 60));
        FatStar(v, 12, -40, 7.4f, Craft.Gold, turn);
        v.Circle(10.6f, -40.4f, 0.8f, L);
        v.Circle(13.4f, -40.4f, 0.8f, L);
        v.Arc(12, -39.2f, 1.1f, 0.9f, 0.2f, 2.9f, L, 0.8f);
        Glint(v, 5.4f, -47, 2 * tw, Craft.White);
        Glint(v, 19, -35, 1.7f * (1.6f - tw), Craft.White);
        Tuft(v, -5, 1.4f, 0.55f, t, 1);
        Tuft(v, 5, 1.8f, 0.5f, t, 3, GrassLight);
        if (glow)
            ScenePainter.AddLight(v.P(12, -40), 4 * v.Scale, Vg.Col(255, 225, 130));
    }

    /// <summary>Estrella rechoncha de puntas redondas con volumen.</summary>
    internal static void FatStar(Vg v, float x, float y, float r, uint col, float turn = 0)
    {
        Span<Vector2> p = stackalloc Vector2[20];
        for (var i = 0; i < 20; i++)
        {
            var (s, c) = MathF.SinCos(turn - (MathF.PI / 2) + (i * MathF.Tau / 20));
            var f = (i % 4) switch { 0 => 1f, 2 => 0.62f, _ => 0.86f };
            p[i] = new Vector2(x + (c * r * f), y + (s * r * f));
        }

        MogPainter.Solid(v, new Vector2(x, y), p, col, Vg.Darken(col, 0.18f), L, MathF.Max(0.8f, r * 0.17f), 0.86f, -r * 0.06f, -r * 0.08f);
        v.Curve(x - (r * 0.5f), y - (r * 0.18f), x - (r * 0.2f), y - (r * 0.3f), x - (r * 0.06f), y - (r * 0.62f), Vg.Lighten(col, 0.7f), r * 0.13f);
    }

    private static void LanternPost(Vg v, float t, bool glow)
    {
        var wood = Vg.Col(164, 104, 78);
        Craft.Shadow(v, 0.6f, 0, 7, 2);
        Post(v, 0, -50, 1, 3.8f, wood);
        Beam(v, -4, -46, 13, -46, 2.4f, Vg.Lighten(wood, 0.12f));
        Beam(v, 1, -39.4f, 7, -45, 1.6f, wood);
        Craft.Round(v, -2.8f, -52, 2.8f, -49.4f, 1, Vg.Col(222, 100, 88), L, 1);
        var g = v.At(new Vector2(10, -45), MathF.Sin(t * 1.3f) * 0.07f);
        g.Line(0, 0, 0, 3.6f, L, 1.2f);
        var paper = Vg.Mix(Vg.Col(255, 178, 98), Vg.Col(255, 212, 132), Dark);
        g.Circle(0, 9.6f, 11, Vg.Col(255, 200, 110, (int)(36 + (30 * Dark))));
        g.Ellipse(0, 9.6f, 6, 6.4f, Vg.Darken(paper, 0.16f), L, 1.2f);
        g.Ellipse(-0.4f, 9.2f, 5, 5.6f, paper);
        g.Ellipse(0, 10, 2.6f, 3.4f, Vg.Lighten(paper, 0.5f));
        for (var i = -1; i <= 1; i++)
            g.Curve(-5.7f, 9.6f + (i * 3.2f), 0, 11 + (i * 3.4f), 5.7f, 9.6f + (i * 3.2f), Vg.WithAlpha(Vg.Darken(paper, 0.4f), 0.8f), 0.8f);
        Craft.Round(g, -3.2f, 2.6f, 3.2f, 4.6f, 0.7f, Vg.Col(222, 100, 88), L, 0.9f);
        Craft.Round(g, -2.8f, 14.8f, 2.8f, 16.6f, 0.7f, Vg.Col(222, 100, 88), L, 0.9f);
        g.Line(0, 16.6f, 0, 19, Craft.Gold, 1);
        for (var i = -1; i <= 1; i++)
            g.Line(0, 19, i * 1.1f, 22.4f, Vg.Col(232, 96, 96), 0.9f);
        Pom(v, 0, -54.4f, 2.7f, Vg.Col(255, 206, 112), 0.9f);
        Tuft(v, -4, 1.4f, 0.55f, t, 1);
        Tuft(v, 4, 1.8f, 0.5f, t, 3, GrassLight);
        if (glow)
            ScenePainter.AddLight(v.P(10, -36), 4 * v.Scale, Vg.Col(255, 190, 110));
    }

    private static void CrystalLamp(Vg v, float t, bool glow)
    {
        var blue = Vg.Col(142, 216, 255);
        var pulse = 0.6f + (0.4f * MathF.Sin(t * 2));
        Craft.Shadow(v, 0.6f, 0, 9, 2.2f);
        v.Circle(0, -24, 16, Vg.WithAlpha(blue, 0.1f + (0.12f * pulse)));
        Craft.Block(v, -8, -4, 8, 0.6f, 1.2f, Vg.Col(170, 166, 196), 1.2f);
        Craft.Block(v, -6, -11, 6, -3.6f, 1.2f, Vg.Col(196, 192, 220), 1.2f);
        v.Heart(0, -7.8f, 1.5f, blue);
        Shard(v, -4, -10.4f, 10, -0.5f, Vg.Col(176, 170, 255));
        Shard(v, 4, -10.4f, 12, 0.46f, Vg.Col(150, 236, 236));
        Shard(v, 0, -11, 26, 0, blue);
        Craft.Round(v, -6.6f, -13, 6.6f, -10, 1, Craft.Gold, L, 1);
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.35f) + (i / 3f)) % 1;
            Glint(v, -8 + (i * 8), -16 - (k * 24), 1.8f * MathF.Sin(k * MathF.PI), Craft.White);
        }

        Tuft(v, -8, 1.4f, 0.55f, t, 1);
        Tuft(v, 8, 1.8f, 0.5f, t, 3, GrassLight);
        if (glow)
            ScenePainter.AddLight(v.P(0, -24), 4.5f * v.Scale, Vg.Col(140, 210, 255));
    }

    private static void MushroomLamps(Vg v, float t, bool glow)
    {
        Craft.Shadow(v, 0, 0, 16, 2.8f);
        foreach (var i in new[] { 1, 0, 2 })
        {
            var x = (i - 1) * 10f;
            var h = i == 1 ? 21 : 12 + (i * 1.4f);
            var w = i == 1 ? 10.4f : 7.2f;
            var col = Vg.Hsv(0.54f + (i * 0.1f), 0.42f, 1);
            var pulse = 0.5f + (0.5f * MathF.Sin((t * 1.7f) + i));
            v.Circle(x, -h, w * 1.4f, Vg.WithAlpha(col, 0.1f + (0.12f * pulse)));
            v.Poly(new Vector2[] { new(x - 2.6f, 0.6f), new(x + 2.6f, 0.6f), new(x + 1.9f, -h), new(x - 1.9f, -h) }, Vg.Col(255, 246, 232), L, 1.1f);
            v.Line(x + 1.3f, -0.6f, x + 1, -h + 1, Vg.Col(222, 206, 206), 1);
            v.Curve(x - 3.4f, -h + 3.4f, x, -h + 6, x + 3.4f, -h + 3.4f, L, 2.4f);
            v.Curve(x - 3.2f, -h + 3.2f, x, -h + 5.6f, x + 3.2f, -h + 3.2f, Vg.Col(255, 250, 242), 1.3f);
            v.Ellipse(x, -h + 1, w, 2.4f, Vg.Lighten(col, 0.55f), L, 1.1f);
            for (var k = -3; k <= 3; k++)
                v.Line(x + (k * w * 0.1f), -h + 0.6f, x + (k * w * 0.26f), -h + 2.2f, Vg.Darken(col, 0.16f), 0.7f);
            Span<Vector2> cap = stackalloc Vector2[13];
            for (var k = 0; k < 13; k++)
            {
                var (s, c) = MathF.SinCos(MathF.PI + (k * MathF.PI / 12));
                cap[k] = new Vector2(x + (c * w), -h + 1.4f + (s * w * 0.86f));
            }

            MogPainter.Solid(v, new Vector2(x, -h - (w * 0.3f)), cap, col, Vg.Darken(col, 0.2f), L, 1.3f, 0.88f, -0.4f, -0.3f);
            v.Ellipse(x - (w * 0.4f), -h - (w * 0.36f), w * 0.2f, w * 0.15f, Vg.Lighten(col, 0.75f));
            v.Ellipse(x + (w * 0.2f), -h - (w * 0.52f), w * 0.17f, w * 0.12f, Vg.Lighten(col, 0.75f));
            v.Ellipse(x + (w * 0.56f), -h - (w * 0.16f), w * 0.12f, w * 0.1f, Vg.Lighten(col, 0.75f));
            if (i == 1)
            {
                v.Circle(x - 1, -h + 9.4f, 0.6f, L);
                v.Circle(x + 1, -h + 9.4f, 0.6f, L);
                v.Arc(x, -h + 10.2f, 0.8f, 0.6f, 0.2f, 2.9f, L, 0.7f);
            }

            var up = ((t * 0.4f) + (i * 0.33f)) % 1;
            v.Circle(x + (MathF.Sin((t * 2) + i) * 3), -h - w - (up * 11), 0.9f, Vg.Lighten(Vg.WithAlpha(col, 1 - up), 0.5f));
            if (glow)
                ScenePainter.AddLight(v.P(x, -h), 3 * v.Scale, col);
        }

        Feet(v, -13, 13, t);
    }

    // ---------------- Figuras ----------------

    private static void Gnome(Vg v, float t)
    {
        Craft.Shadow(v, 1, 0, 14, 3);
        var coat = Vg.Col(92, 152, 222);
        foreach (var s in new[] { -1, 1 })
            v.Ellipse(s * 4.6f, -1.8f, 4.6f, 2.6f, Vg.Col(146, 94, 64), L, 1.2f);
        MogPainter.Solid(v, new Vector2(0, -11), new Vector2[] { new(-9.6f, -3), new(-9.8f, -10), new(-6.6f, -18), new(0, -20), new(6.6f, -18), new(9.8f, -10), new(9.6f, -3), new(0, -1.6f) }, coat, Vg.Darken(coat, 0.22f), L, 1.4f, 0.92f, -0.6f, -0.2f);
        Craft.Round(v, -9.8f, -8.4f, 9.8f, -5, 0.8f, Vg.Col(138, 88, 60), L, 1);
        Craft.Round(v, -2.4f, -9, 2.4f, -4.4f, 0.8f, Craft.Gold, L, 0.9f);
        foreach (var y in new[] { -15.6f, -12f })
            v.Circle(0, y, 0.9f, Craft.Gold, L, 0.6f);

        // Bracito saludando y el otro con la regadera.
        var wave = MathF.Sin(t * 2.2f) * 0.14f;
        Beam(v, -7.4f, -15, -12.6f, -19 + (wave * 10), 4, coat);
        v.Circle(-13.4f, -20.4f + (wave * 10), 2.7f, Craft.Linen, L, 1.1f);
        Beam(v, 7.4f, -15, 11.6f, -11.4f, 4, coat);

        // Cabeza, orejas y gorro.
        foreach (var s in new[] { -1, 1 })
            MogPainter.Horn(v, new Vector2(s * 8.6f, -30), new Vector2(s * 15, -35), new Vector2(s * 14.6f, -38), new Vector2(s * 9, -36.6f), new Vector2(s * 5.6f, -34), Craft.Linen, L, 1.2f);
        v.Ellipse(0, -27, 10.4f, 9, Vg.Darken(Craft.Linen, 0.12f), L, 1.4f);
        v.Ellipse(-0.6f, -27.6f, 9.2f, 7.8f, Craft.Linen);

        // Barbita de lana.
        MogPainter.Horn(v, new Vector2(-7.4f, -24.6f), new Vector2(-6.4f, -16), new Vector2(0, -12.4f), new Vector2(6.4f, -16), new Vector2(7.4f, -24.6f), Craft.White, L, 1.1f);
        for (var i = -1; i <= 1; i++)
            v.Curve(i * 2.6f, -20.6f, (i * 2.6f) + 0.6f, -18, i * 1.6f, -15.4f, Vg.Col(214, 212, 226), 0.8f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 3.8f, -27.4f, 1.4f, 1.9f, L);
            v.Circle((s * 3.8f) - 0.4f, -28.2f, 0.6f, Craft.White);
            v.Ellipse(s * 6.8f, -24.4f, 1.8f, 1.1f, Vg.Col(255, 168, 180));
        }

        v.Ellipse(0, -24.4f, 2, 1.5f, Vg.Col(240, 104, 124), L, 0.9f);
        var tip = MathF.Sin(t * 1.4f) * 0.8f;
        var red = Vg.Col(236, 88, 88);
        MogPainter.Horn(v, new Vector2(-10, -31.4f), new Vector2(-7, -42), new Vector2(4 + tip, -53), new Vector2(7, -42), new Vector2(10, -31.4f), Vg.Darken(red, 0.18f), L, 1.4f);
        MogPainter.Horn(v, new Vector2(-8.8f, -32), new Vector2(-6.4f, -41), new Vector2(3 + tip, -51), new Vector2(3.4f, -42), new Vector2(5.6f, -32), red);
        v.Curve(-10.6f, -31, 0, -27.6f, 10.6f, -31, L, 4.6f);
        v.Curve(-10.4f, -31, 0, -27.7f, 10.4f, -31, Craft.White, 3);
        v.Curve(-5, -36, -3, -41, 0, -45, Vg.Lighten(red, 0.5f), 1);
        Pom(v, 4.4f + tip, -54, 3.6f, Vg.Col(255, 196, 92));
        WateringCan(At(v, 14.6f, -10, 0.48f), -0.35f + (MathF.Sin(t * 1.1f) * 0.12f));
        v.Circle(11.8f, -10.8f, 2.6f, Craft.Linen, L, 1.1f);
        Feet(v, -11, 12, t);
        MogPainter.Blossom(v, 16, -2.4f, 2.2f, Vg.Col(255, 226, 130), Vg.Col(246, 168, 66), L);
    }

    private static void Sundial(Vg v, float t)
    {
        var stone = Vg.Col(224, 218, 212);
        Craft.Shadow(v, 1, 0, 14, 3);
        Craft.Block(v, -12, -4, 12, 0.6f, 1.2f, Vg.Darken(stone, 0.1f), 1.3f);
        v.Poly(new Vector2[] { new(-8, -4), new(8, -4), new(5, -9), new(5, -21), new(8, -25), new(-8, -25), new(-5, -21), new(-5, -9) }, stone, L, 1.4f);
        v.Poly(new Vector2[] { new(2, -4.6f), new(7, -4.6f), new(4.4f, -9), new(4.4f, -21), new(2.4f, -21) }, Vg.Darken(stone, 0.16f));
        v.Line(-3.4f, -20, -3.4f, -10, Craft.White, 1);
        var ivy = Vg.Col(110, 178, 92);
        v.Curve(-6, -4, 5, -9, -4, -15, Vg.Darken(ivy, 0.4f), 1.2f);
        v.Curve(-4, -15, -9, -20, 2, -24, Vg.Darken(ivy, 0.4f), 1.2f);
        for (var i = 0; i < 5; i++)
            Sprig(v, i % 2 == 0 ? 1.4f : -4, -6 - (i * 4), 4.6f, i % 2 == 0 ? -0.5f : -2.6f, i % 2 == 0 ? ivy : Vg.Lighten(ivy, 0.18f));

        v.Ellipse(0, -26.4f, 17, 5.6f, Vg.Darken(stone, 0.24f), L, 1.4f);
        v.Ellipse(0, -28, 17, 5.6f, stone, L, 1.3f);
        v.Ellipse(0, -28, 14.4f, 4.6f, Vg.Lighten(stone, 0.4f), Vg.Col(196, 156, 84), 1);
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos(i / 12f * MathF.Tau);
            if (i % 3 == 0)
                v.Circle(c * 12, -28 + (s * 3.7f), 1.1f, Vg.Col(236, 112, 108));
            else
                v.Line(c * 11, -28 + (s * 3.3f), c * 13, -28 + (s * 4), Vg.Col(150, 116, 84), 1);
        }

        // La sombra gira con el tiempo.
        var (ss, sc) = MathF.SinCos((t * 0.2f) % MathF.Tau);
        v.Tri(-1.4f, -28, 1.4f, -28, sc * 11, -28 + (ss * 3.2f), Vg.Col(80, 60, 110, 130));
        MogPainter.Horn(v, new Vector2(-4, -28), new Vector2(-3, -36), new Vector2(3.4f, -42), new Vector2(3.4f, -34), new Vector2(3, -28), Vg.Darken(Craft.Gold, 0.14f), L, 1.2f);
        v.Curve(-2, -29.6f, -1, -35, 2, -39, Vg.Lighten(Craft.Gold, 0.6f), 1);
        v.Circle(0.8f, -32, 1.4f, Vg.Lighten(stone, 0.4f), L, 0.8f);
        Feet(v, -13, 13, t);
    }

    private static void Nophica(Vg v, float t, bool glow)
    {
        var stone = Vg.Col(238, 232, 222);
        var shade = Vg.Darken(stone, 0.16f);
        Craft.Shadow(v, 1, 0, 20, 3.4f);
        Craft.Block(v, -18, -5, 18, 0.6f, 1.2f, Vg.Darken(stone, 0.14f), 1.3f);
        Craft.Block(v, -15, -13, 15, -4.6f, 1.2f, stone, 1.3f);
        Sprig(v, -1, -8.6f, 6, -2.7f, Vg.Col(222, 182, 92));
        Sprig(v, 1, -8.6f, 6, -0.44f, Vg.Col(222, 182, 92));

        // Halo.
        var a = 0.5f + (0.5f * MathF.Sin(t * 2));
        v.Ellipse(0, -52, 13, 13, 0, Vg.Col(255, 226, 130, (int)(150 + (90 * a))), 1.6f);
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 12) + (t * 0.1f));
            v.Line(c * 14.4f, -52 + (s * 14.4f), c * (16 + a), -52 + (s * (16 + a)), Vg.Col(255, 232, 150, 220), 1.2f);
        }

        // Melena larga por detrás, túnica con pliegues y brazos.
        MogPainter.Horn(v, new Vector2(-7, -56), new Vector2(-13, -40), new Vector2(-9, -27), new Vector2(-4, -34), new Vector2(-3, -46), Vg.Col(232, 214, 170), L, 1.2f);
        MogPainter.Horn(v, new Vector2(7, -56), new Vector2(13, -40), new Vector2(9, -27), new Vector2(4, -34), new Vector2(3, -46), Vg.Col(232, 214, 170), L, 1.2f);
        Span<Vector2> robe = stackalloc Vector2[] { new(-13, -13), new(-10.4f, -24), new(-6, -34), new(-7, -42), new(-3, -45), new(3, -45), new(7, -42), new(6, -34), new(10.4f, -24), new(13, -13), new(6, -12), new(0, -13.4f), new(-6, -12) };
        MogPainter.Solid(v, new Vector2(0, -28), robe, stone, shade, L, 1.4f, 0.93f, -0.6f, -0.2f);
        foreach (var (x0, x1) in new[] { (-3f, -8f), (0f, -1f), (3f, 6.6f) })
            v.Curve(x0, -33, x0 * 1.4f, -24, x1, -14.4f, Vg.Darken(stone, 0.28f), 0.9f);
        v.Curve(-6.4f, -34.4f, 0, -31.6f, 6.4f, -34.4f, Vg.Col(222, 182, 92), 1.8f);

        // Gavilla de trigo en brazos.
        for (var i = -2; i <= 2; i++)
        {
            var sway = MathF.Sin((t * 1.4f) + i) * 0.5f;
            var (tx, ty) = (11.4f + (i * 2.7f) + sway, -50 + MathF.Abs(i * 1.5f));
            v.Curve(9.4f + (i * 0.4f), -24, 10 + i, -38, tx, ty, Vg.Darken(Craft.Gold, 0.3f), 1.6f);
            v.Curve(9.4f + (i * 0.4f), -24, 10 + i, -38, tx, ty, Craft.Gold, 0.9f);
            for (var k = 0; k < 4; k++)
                v.Ellipse(tx + (k % 2 == 0 ? -0.9f : 0.9f), ty + (k * 1.7f), 1.1f, 1.5f, k % 2 == 0 ? Craft.Gold : Vg.Lighten(Craft.Gold, 0.3f), Vg.Darken(Craft.Gold, 0.45f), 0.6f);
        }

        v.Line(6.8f, -31, 12.4f, -31, L, 2.6f);
        v.Line(7.2f, -31, 12, -31, Vg.Col(236, 112, 118), 1.4f);
        Beam(v, 6, -40, 12.4f, -32.6f, 3, stone);
        v.Circle(12.4f, -32, 1.9f, Vg.Lighten(stone, 0.3f), L, 0.9f);
        Beam(v, -6, -40, -13, -44, 3, stone);
        v.Circle(-13.8f, -44.6f, 1.9f, Vg.Lighten(stone, 0.3f), L, 0.9f);

        // Cara serena y corona de flores.
        v.Circle(0, -51, 6.8f, shade, L, 1.4f);
        v.Circle(-0.4f, -51.4f, 5.8f, Vg.Lighten(stone, 0.4f));
        foreach (var s in new[] { -1, 1 })
        {
            v.Arc(s * 2.5f, -51, 1.2f, 1, 0.2f, 2.9f, L, 1);
            v.Ellipse(s * 4, -48.6f, 1.1f, 0.7f, Vg.Col(255, 188, 180));
        }

        v.Arc(0, -48.8f, 1.2f, 0.9f, 0.2f, 2.9f, L, 0.9f);
        MogPainter.Horn(v, new Vector2(-7, -51), new Vector2(-7.6f, -59), new Vector2(0, -59.4f), new Vector2(7.6f, -59), new Vector2(7, -51), Vg.Col(232, 214, 170), L, 1.1f);
        v.Ellipse(0, -51, 4.6f, 3.2f, Vg.Lighten(stone, 0.4f));
        foreach (var s in new[] { -1, 1 })
            v.Arc(s * 2.4f, -51.4f, 1.2f, 1, 0.2f, 2.9f, L, 1);
        for (var i = -2; i <= 2; i++)
            MogPainter.Blossom(v, i * 3, -56.4f + (i * i * 0.5f), 2.1f, i % 2 == 0 ? Vg.Col(255, 190, 208) : Vg.Col(255, 246, 232), Craft.Gold, L);

        // Mariposa de luz en la mano.
        var fl = MathF.Abs(MathF.Sin(t * 5)) * 2;
        v.Circle(-14, -51, 4.6f, Vg.Col(255, 240, 170, 60));
        v.Ellipse(-15.6f, -51, 1 + (fl * 0.6f), 2, Vg.Col(255, 232, 140), L, 0.7f);
        v.Ellipse(-12.6f, -51, 1 + (fl * 0.6f), 2, Vg.Col(255, 232, 140), L, 0.7f);
        Feet(v, -18, 18, t);
        MogPainter.Blossom(v, -19, -3, 2.3f, Vg.Col(255, 190, 208), Craft.Gold, L);
        if (glow)
            ScenePainter.AddLight(v.P(0, -40), 4 * v.Scale, Vg.Col(255, 235, 170));
    }

    private static void OwlPost(Vg v, float t)
    {
        Craft.Shadow(v, 1, 0, 8, 2.2f);
        var wood = Vg.Col(168, 114, 76);
        Post(v, 0, -46, 1, 4.6f, wood);
        Beam(v, -12, -44.6f, 12, -44.6f, 3, Vg.Lighten(wood, 0.14f));
        Beam(v, 1, -33, 8, -43, 1.8f, wood);
        var g = Vg.Col(110, 178, 90);
        Sprig(v, 2, -14, 6, -0.6f, g);
        Sprig(v, -2, -22, 6, -2.5f, Vg.Lighten(g, 0.18f));
        ScenePainter.Orb(v, -7, -0.6f, 3, 2.2f, Rock, 1);

        var owl = Vg.Col(178, 132, 92);
        var bob = MathF.Sin(t * 1.4f) * 0.4f;
        var turn = Math.Clamp(MathF.Sin(t * 0.6f) * 3, -1, 1) * 1.6f;
        MogPainter.Feather(v, new Vector2(-1.6f, -47), new Vector2(-2.6f, -37), 2.2f, Vg.Darken(owl, 0.24f), L, 1);
        MogPainter.Feather(v, new Vector2(1.6f, -47), new Vector2(2.6f, -37), 2.2f, Vg.Darken(owl, 0.24f), L, 1);
        v.Ellipse(0, -54 + bob, 9.4f, 10.4f, Vg.Darken(owl, 0.2f), L, 1.4f);
        v.Ellipse(-0.6f, -54.6f + bob, 8.4f, 9.2f, owl);
        v.Ellipse(0, -51 + bob, 6, 6.4f, Vg.Col(246, 226, 188));
        for (var r = 0; r < 3; r++)
        {
            for (var i = 0; i < 3 - (r % 2); i++)
            {
                var x = (i - ((2 - (r % 2)) / 2f)) * 3;
                v.Curve(x - 1.1f, -53 + (r * 2.4f) + bob, x, -51.4f + (r * 2.4f) + bob, x + 1.1f, -53 + (r * 2.4f) + bob, Vg.Col(196, 146, 100), 0.9f);
            }
        }

        foreach (var s in new[] { -1, 1 })
        {
            MogPainter.Feather(v, new Vector2(s * 7, -58 + bob), new Vector2(s * 9.4f, -45.6f + bob), 3, Vg.Darken(owl, 0.1f), L, 1.1f, Vg.Darken(owl, 0.34f));
            for (var k = -1; k <= 1; k++)
                v.Line((s * 3) + (k * 1.2f), -45.4f, (s * 3) + (k * 1.3f), -43.4f, Vg.Col(250, 178, 78), 1.2f);
        }

        // Cabeza que mira a los lados.
        foreach (var s in new[] { -1, 1 })
            MogPainter.Horn(v, new Vector2((s * 8.4f) + (turn * 0.5f), -61 + bob), new Vector2((s * 10.4f) + (turn * 0.5f), -67 + bob), new Vector2((s * 8.6f) + (turn * 0.6f), -70 + bob), new Vector2(s * 4, -68 + bob), new Vector2(s * 2.4f, -65 + bob), Vg.Darken(owl, 0.12f), L, 1.2f);
        v.Ellipse(turn * 0.5f, -60 + bob, 9.8f, 7.4f, owl, L, 1.3f);
        var blink = (t % 5) < 0.18f;
        foreach (var s in new[] { -1, 1 })
        {
            var x = (s * 3.9f) + turn;
            v.Circle(x, -60 + bob, 4.1f, Vg.Col(252, 238, 208), Vg.Darken(owl, 0.3f), 0.9f);
            if (blink)
            {
                v.Arc(x, -60.4f + bob, 2, 1.4f, 0.2f, 2.9f, L, 1.2f);
                continue;
            }

            v.Circle(x, -60 + bob, 3, Vg.Col(255, 212, 92), L, 0.9f);
            v.Circle(x + (turn * 0.3f), -60 + bob, 1.6f, L);
            v.Circle(x + (turn * 0.3f) - 0.6f, -60.8f + bob, 0.6f, Craft.White);
        }

        v.Poly(new Vector2[] { new(turn - 1.5f, -58.4f + bob), new(turn, -59.4f + bob), new(turn + 1.5f, -58.4f + bob), new(turn, -55 + bob) }, Vg.Col(250, 178, 78), L, 0.9f);

        // Birrete de sabio, un poco ladeado.
        v.Poly(new Vector2[] { new(-8 + turn, -67 + bob), new(0.6f + turn, -70.4f + bob), new(8.6f + turn, -67.4f + bob), new(0 + turn, -64.4f + bob) }, Vg.Col(108, 104, 164), L, 1.1f);
        v.Curve(0.4f + turn, -67.4f + bob, 5 + turn, -67.4f + bob, 6.6f + turn, -63.4f + bob, Craft.Gold, 1);
        v.Circle(6.6f + turn, -62.8f + bob, 1.1f, Craft.Gold, L, 0.7f);
        Feet(v, -5, 6, t);
    }

    // ---------------- Macetas e invernadero ----------------

    private static void Pots(Vg v, float t, bool flowers)
    {
        Craft.Shadow(v, 0, 0, 34, 3.4f);
        Span<uint> clay = [Vg.Col(222, 126, 92), Vg.Col(120, 178, 214), Vg.Col(238, 184, 104)];
        for (var i = 0; i < 3; i++)
        {
            var x = (i - 1) * 22f;
            var h = i == 1 ? 15 : 12;
            var sway = MathF.Sin((t * 1.8f) + i) * 0.8f;
            var g = Vg.Col(108, 180, 92);
            if (flowers)
            {
                for (var f = 0; f < 5; f++)
                {
                    var fx = x + ((f - 2) * 3.7f) + sway;
                    var fy = -h - 9 - (f % 2 == 0 ? 0 : 4.4f) - (f == 2 ? 6 : 0);
                    v.Curve(x + ((f - 2) * 1.4f), -h, x + ((f - 2) * 2), (-h + fy) / 2, fx, fy, L, 2);
                    v.Curve(x + ((f - 2) * 1.4f), -h, x + ((f - 2) * 2), (-h + fy) / 2, fx, fy, g, 1.1f);
                }

                foreach (var f in new[] { -1, 1 })
                    MogPainter.Feather(v, new Vector2(x + (f * 2), -h), new Vector2(x + (f * 11), -h - 5 + (sway * 0.4f)), 2.4f, f < 0 ? g : Vg.Lighten(g, 0.16f), L, 1, Vg.Darken(g, 0.3f));
                for (var f = 0; f < 5; f++)
                {
                    var fx = x + ((f - 2) * 3.7f) + sway;
                    var fy = -h - 9 - (f % 2 == 0 ? 0 : 4.4f) - (f == 2 ? 6 : 0);
                    var col = Vg.Hsv((0.86f + (i * 0.13f) + (f * 0.03f)) % 1, 0.42f, 1);
                    if (i == 1)
                        Rose(v, fx, fy, 3.5f, Vg.Hsv((0.94f + (f * 0.02f)) % 1, 0.5f, 1));
                    else
                        MogPainter.Blossom(v, fx, fy, 3.7f, col, Vg.Col(255, 226, 120), L, f);
                }
            }
            else
            {
                switch (i)
                {
                    case 0:
                        // Romero: ramitas con agujas y florecillas lilas.
                        for (var f = -2; f <= 2; f++)
                        {
                            var tip = new Vector2(x + (f * 4.6f) + sway, -h - 13 + (MathF.Abs(f) * 2.2f));
                            v.Curve(x + f, -h, x + (f * 2), -h - 6, tip.X, tip.Y, Vg.Col(92, 130, 96), 1.6f);
                            for (var k = 1; k < 6; k++)
                            {
                                var p = MogPainter.Quad(new Vector2(x + f, -h), new Vector2(x + (f * 2), -h - 6), tip, k / 5.5f);
                                v.Line(p.X, p.Y, p.X - 2.6f, p.Y - 2, L, 1.7f);
                                v.Line(p.X, p.Y, p.X + 2.6f, p.Y - 2, L, 1.7f);
                                v.Line(p.X, p.Y, p.X - 2.4f, p.Y - 1.9f, Vg.Col(128, 186, 134), 1);
                                v.Line(p.X, p.Y, p.X + 2.4f, p.Y - 1.9f, Vg.Col(150, 206, 150), 1);
                            }

                            v.Circle(tip.X, tip.Y, 1.2f, Vg.Col(196, 176, 255), L, 0.6f);
                        }

                        break;
                    case 1:
                        // Albahaca: hojas anchas en penacho.
                        for (var r = 0; r < 3; r++)
                        {
                            for (var f = 0; f < 5 - r; f++)
                            {
                                var a = -MathF.PI * (0.12f + ((f + 0.5f) * 0.76f / (5 - r)));
                                var (s, c) = MathF.SinCos(a + (sway * 0.04f));
                                var len = 12 - (r * 1.6f);
                                MogPainter.Feather(v, new Vector2(x + (c * 2), -h - (r * 4.4f)), new Vector2(x + (c * len), -h - (r * 4.4f) + (s * len * 0.8f)), 3.2f, Vg.Lighten(Vg.Col(98, 178, 82), r * 0.14f), L, 1, Vg.Col(66, 132, 64));
                            }
                        }

                        break;
                    default:
                        // Menta: matita redonda y mullida.
                        MogPainter.Fuzz(v, x + (sway * 0.4f), -h - 6, 9, 7, 14, 1.8f, 0.3f, Vg.Col(96, 178, 134), L, 1.2f);
                        v.Ellipse(x - 0.8f + (sway * 0.4f), -h - 7, 7.8f, 5.8f, Vg.Col(132, 212, 162));
                        for (var f = 0; f < 11; f++)
                        {
                            var (s, c) = MathF.SinCos(f * 2.4f);
                            var d = 1.6f + (6 * ((f * 0.618f) % 1));
                            Sprig(v, x + (c * d) - 1, -h - 6.4f + (s * d * 0.7f), 3.4f, f * 2.4f, f % 2 == 0 ? Vg.Col(174, 236, 190) : Vg.Col(112, 194, 146));
                        }

                        break;
                }
            }

            Craft.Pot(v, x, 0, i == 1 ? 9 : 8, i == 1 ? 6.8f : 6, h, clay[i], Vg.Lighten(clay[i], 0.6f));
            if (flowers)
                continue;

            // Cartelito con el nombre de la hierba.
            v.Line(x + 5.6f, -h + 3, x + 5.6f, -h - 5, L, 1.8f);
            Craft.Round(v, x + 2.4f, -h - 8, x + 9, -h - 3.6f, 0.8f, Vg.Col(255, 244, 218), L, 0.9f);
            v.Line(x + 3.8f, -h - 6.4f, x + 7.6f, -h - 6.4f, g, 0.8f);
            v.Line(x + 3.8f, -h - 5, x + 6.4f, -h - 5, g, 0.8f);
        }

        Feet(v, -33, 33, t);
    }

    private static void Greenhouse(Vg v, float t, bool glow)
    {
        var frame = Vg.Col(252, 250, 246);
        var trim = Vg.Col(120, 176, 156);
        Craft.Shadow(v, 1, 0, 36, 4.4f);

        // Fondo de cristal y las plantas de dentro.
        v.Rect(-30, -35, 30, -5, Vg.Mix(Vg.Col(196, 232, 240, 225), Vg.Col(255, 224, 160, 235), Dark * 0.8f), L, 1.4f);
        Span<Vector2> roof = stackalloc Vector2[] { new(-33, -34), new(33, -34), new(21, -54), new(-21, -54) };
        v.Poly(roof, Vg.Mix(Vg.Col(216, 242, 248, 220), Vg.Col(255, 232, 180, 230), Dark * 0.7f), L, 1.4f);
        v.Rect(-29, -13.6f, 29, -11, Vg.Col(196, 142, 94), L, 0.9f);
        for (var i = 0; i < 5; i++)
        {
            var x = -23 + (i * 11.5f);
            var sway = MathF.Sin((t * 1.4f) + i) * 0.4f;
            v.Poly(new Vector2[] { new(x - 3.4f, -17), new(x + 3.4f, -17), new(x + 2.4f, -13), new(x - 2.4f, -13) }, i % 2 == 0 ? Vg.Col(226, 130, 96) : Vg.Col(244, 190, 110), L, 0.9f);
            for (var f = 0; f < 5; f++)
            {
                var (s, c) = MathF.SinCos(-MathF.PI * (0.14f + (f * 0.18f)));
                MogPainter.Feather(v, new Vector2(x, -17), new Vector2(x + (c * 7) + sway, -17 + (s * (9 + (i % 2 * 3)))), 1.9f, f % 2 == 0 ? Vg.Col(108, 186, 96) : Vg.Col(142, 212, 116), L, 0.8f);
            }

            var fruit = Vg.Hsv(i * 0.17f % 1, 0.5f, 1);
            if (i % 2 == 0)
                MogPainter.Blossom(v, x + sway, -26, 2.8f, fruit, Craft.Gold, L);
            else
            {
                foreach (var (fx, fy) in new[] { (-3f, -23f), (2.6f, -26f), (0.4f, -20.6f) })
                    ScenePainter.Orb(v, x + fx + sway, fy, 1.8f, 1.8f, fruit, 0.8f, L);
            }
        }

        // Cestas colgantes.
        foreach (var x in new[] { -12f, 12f })
        {
            v.Line(x, -46, x, -38, L, 0.9f);
            v.Poly(new Vector2[] { new(x - 3.6f, -39), new(x + 3.6f, -39), new(x + 2, -36), new(x - 2, -36) }, Vg.Col(206, 152, 100), L, 0.9f);
            for (var f = 0; f < 4; f++)
                Sprig(v, x + ((f - 1.5f) * 1.8f), -38.6f, 4.6f, f < 2 ? 2.4f : 0.7f, Vg.Col(126, 200, 110));
            v.Circle(x - 2, -40, 1.3f, Vg.Col(255, 160, 184), L, 0.6f);
            v.Circle(x + 1.6f, -40.4f, 1.3f, Vg.Col(255, 226, 120), L, 0.6f);
        }

        // Zócalo de ladrillo y estructura blanca.
        Craft.Round(v, -31, -6, 31, 0.6f, 1, Vg.Col(150, 86, 74), L, 1.3f);
        for (var r = 0; r < 2; r++)
        {
            for (var i = 0; i < 10; i++)
            {
                var x = -30.4f + (i * 6.1f) + (r * -2.6f);
                var (a, b) = (MathF.Max(-30.4f, x), MathF.Min(30.4f, x + 5.6f));
                Craft.Round(v, a, -2.6f - (r * 2.9f), b, 0 - (r * 2.9f), 0.4f, Rnd(i, r + 201) > 0.6f ? Vg.Col(240, 168, 128) : Vg.Col(218, 128, 100));
            }
        }

        void Bar(float x0, float y0, float x1, float y1, float w = 1.5f)
        {
            v.Line(x0, y0, x1, y1, Vg.Mix(L, trim, 0.3f), w + 1.3f);
            v.Line(x0, y0, x1, y1, frame, w);
        }

        for (var x = -20; x <= 20; x += 10)
        {
            if (x != 0)
                Bar(x, -34, x, -6);
            Bar(x * 1.08f, -34, x * 0.7f, -54);
        }

        Bar(-30, -24, -7, -24);
        Bar(7, -24, 30, -24);
        Bar(-30, -34, -30, -5.6f, 2);
        Bar(30, -34, 30, -5.6f, 2);
        Bar(-27, -44, 27, -44);
        Bar(-33, -34, -21, -54, 2);
        Bar(33, -34, 21, -54, 2);
        Craft.Round(v, -34.6f, -36, 34.6f, -32.8f, 1, trim, L, 1.2f);
        Craft.Round(v, -22.6f, -56, 22.6f, -53, 1, trim, L, 1.2f);
        for (var i = -3; i <= 3; i++)
            Craft.Knob(v, i * 7, -57, 1.2f, frame);

        // Puerta de cristal con tirador y corazón.
        v.Rect(-7, -31, 7, 0, Vg.WithAlpha(Craft.White, 0.34f), L, 1.2f);
        Bar(-6, -30.4f, -6, -0.6f, 1.6f);
        Bar(6, -30.4f, 6, -0.6f, 1.6f);
        Bar(-6, -30, 6, -30, 1.6f);
        Bar(-6, -14, 6, -14);
        v.Rect(-5.4f, -13.4f, 5.4f, -1, trim, L, 0.9f);
        v.Heart(0, -7.6f, 2.2f, frame);
        Craft.Knob(v, 4, -17, 1.1f);

        // Reflejos.
        foreach (var (x, y, k) in new[] { (-26f, -28f, 1f), (13f, -28f, 0.8f), (-22f, -40f, 0.7f), (16f, -47f, 0.6f) })
        {
            v.Line(x, y + (6 * k), x + (5 * k), y - (3 * k), Vg.Col(255, 255, 255, 190), 1.6f);
            v.Line(x + (2.6f * k), y + (6 * k), x + (6.4f * k), y, Vg.Col(255, 255, 255, 130), 0.9f);
        }

        Feet(v, -32, 32, t);
        MogPainter.Blossom(v, -34, -3, 2.4f, Vg.Col(255, 178, 200), Craft.Gold, L);
        MogPainter.Blossom(v, 34, -2.6f, 2.2f, Vg.Col(196, 176, 255), Craft.Gold, L);
        if (glow)
            ScenePainter.AddLight(v.P(0, -26), 5 * v.Scale, Vg.Col(255, 220, 150));
    }

    // ---------------- Casitas de bichos ----------------

    private static void BugHotel(Vg v, float t)
    {
        var wood = Vg.Col(206, 152, 100);
        Craft.Shadow(v, 1, 0, 20, 3);
        foreach (var s in new[] { -1, 1 })
            Post(v, s * 12, -4, 1, 3.4f, Vg.Col(160, 108, 72));
        Craft.Round(v, -17, -35, 17, -2.4f, 1.2f, wood, L, 1.5f);
        v.Rect(-15, -33.6f, 15, -4, Vg.Col(96, 60, 50));

        // Piso de abajo: cañas; en medio: piñas y ladrillo; arriba: troncos con agujeros.
        for (var i = 0; i < 9; i++)
        {
            for (var r = 0; r < 3; r++)
            {
                var x = -13.2f + (i * 3.3f) + (r % 2 * 1.6f);
                if (x > 14)
                    continue;
                v.Circle(x, -5.6f - (r * 2.8f), 1.7f, Vg.Col(240, 214, 146), L, 0.7f);
                v.Circle(x, -5.6f - (r * 2.8f), 0.7f, Vg.Col(92, 56, 44));
            }
        }

        foreach (var x in new[] { -9f, 0f, 9f })
        {
            for (var k = 0; k < 4; k++)
            {
                var w = 3.6f - (k * 0.7f);
                v.Curve(x - w, -16 - (k * 1.7f), x, -13.6f - (k * 1.7f), x + w, -16 - (k * 1.7f), L, 3);
                v.Curve(x - w, -16 - (k * 1.7f), x, -13.8f - (k * 1.7f), x + w, -16 - (k * 1.7f), k % 2 == 0 ? Vg.Col(186, 128, 82) : Vg.Col(212, 158, 106), 1.7f);
            }
        }

        foreach (var x in new[] { -10.4f, -3.4f, 3.8f, 10.8f })
        {
            v.Circle(x, -28, 3.5f, Vg.Col(222, 176, 118), L, 1);
            v.Circle(x, -28, 2.4f, 0, Vg.Col(182, 130, 84), 0.7f);
            foreach (var (dx, dy) in new[] { (0f, 0f), (1.3f, 1f), (-1.2f, 1.1f), (0.5f, -1.5f) })
                v.Circle(x + dx, -28 + dy, 0.6f, Vg.Col(86, 52, 44));
        }

        Craft.Wood(v, -16.4f, -24.4f, 16.4f, -22, wood, 0.6f, false, 1);
        Craft.Wood(v, -16.4f, -13.4f, 16.4f, -11, wood, 0.6f, false, 1);
        v.Rect(-17, -35, -14.4f, -2.4f, Vg.Lighten(wood, 0.16f), L, 1);
        v.Rect(14.4f, -35, 17, -2.4f, Vg.Darken(wood, 0.12f), L, 1);

        // Tejado de musgo y letrerito con llave.
        ScenePainter.Roof(v, 0, -34, 21, 3, 14, Vg.Col(136, 186, 104));
        MogPainter.Blossom(v, -10, -41, 2, Vg.Col(255, 196, 214), Craft.Gold, L);
        MogPainter.Blossom(v, 7, -45, 1.8f, Vg.Col(255, 246, 236), Craft.Gold, L);
        Craft.Round(v, -6, -41.6f, 6, -36, 1, Vg.Col(255, 242, 214), L, 1);
        v.Circle(-2.6f, -38.8f, 1.5f, 0, Vg.Col(222, 164, 62), 1.1f);
        v.Line(-1.1f, -38.8f, 3.6f, -38.8f, Vg.Col(222, 164, 62), 1.1f);
        v.Line(2.4f, -38.8f, 2.4f, -37.2f, Vg.Col(222, 164, 62), 1);
        v.Line(3.6f, -38.8f, 3.6f, -37.4f, Vg.Col(222, 164, 62), 1);
        var fly = t * 1.3f;
        Bug(At(v, MathF.Cos(fly) * 22, -44 + (MathF.Sin(fly * 2) * 5), 0.55f), 3, t, 0, 1);
        Bee(v.At(new Vector2(MathF.Sin(t * 0.9f) * 19, -20 + (MathF.Sin(t * 2.2f) * 6)), 0, 0.8f), t, MathF.Cos(t * 0.9f) > 0 ? 1 : -1);
        Feet(v, -17, 17, t);
    }

    private static void LadybugHouse(Vg v, float t)
    {
        var red = Vg.Col(238, 82, 84);
        Craft.Shadow(v, 1, 0, 23, 3.6f);
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 3; i++)
                Beam(v, s * (13 + (i * 1.4f)), -8 + (i * 2.4f), s * (21 - (i * 0.6f)), -3 + (i * 1.6f), 2, Vg.Col(92, 76, 96));
        }

        // Cabeza asomando por arriba, con antenas.
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 3, -38, s * 5, -45, s * 9, -45.6f + MathF.Sin((t * 2) + s), L, 1.6f);
            Craft.Knob(v, s * 9.4f, -46 + MathF.Sin((t * 2) + s), 1.7f);
        }

        v.Ellipse(0, -33.4f, 10.4f, 7.4f, Vg.Col(88, 74, 96), L, 1.5f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Circle(s * 4.2f, -35, 2.7f, Craft.White, L, 1);
            v.Circle((s * 4.2f) + 0.4f, -34.7f, 1.4f, L);
            v.Circle((s * 4.2f) - 0.1f, -35.4f, 0.5f, Craft.White);
        }

        Span<Vector2> shell = stackalloc Vector2[17];
        for (var i = 0; i < 17; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI + (i * MathF.PI / 16));
            shell[i] = new Vector2(c * 20.6f, -1 + (s * 30));
        }

        MogPainter.Solid(v, new Vector2(0, -12), shell, red, Vg.Darken(red, 0.22f), L, 1.7f, 0.93f, -0.9f, -0.2f);
        v.Curve(0, -31, 0.6f, -18, 0, -1, L, 1.4f);
        foreach (var (x, y, r) in new[] { (-9.6f, -20f, 3.2f), (9.6f, -20f, 3.2f), (-15f, -9f, 2.7f), (15f, -9f, 2.7f), (-5.4f, -27f, 2.1f), (5.4f, -27f, 2.1f) })
            v.Ellipse(x, y, r, r * 1.1f, Vg.Col(84, 58, 80));
        v.Curve(-16, -14, -14, -22, -8, -26.6f, Vg.Lighten(red, 0.6f), 1.8f);
        Door(v, 0, 0, 9, 14, Vg.Col(196, 136, 90));
        Craft.Round(v, -6.4f, -0.8f, 6.4f, 1.6f, 0.8f, Rock, L, 1);
        Window(v, -9.6f, -12, 3.4f, 3.4f, Craft.Linen, false, true);
        Window(v, 9.6f, -12, 3.4f, 3.4f, Craft.Linen, false, true);
        for (var i = 0; i < 2; i++)
        {
            var a = (t * (1.1f + (i * 0.3f))) + (i * 3);
            Bug(At(v, MathF.Cos(a) * 26, -36 + (MathF.Sin(a * 1.7f) * 6), 0.5f), 3, t + i, 0, 1);
        }

        Feet(v, -20, 20, t);
    }

    // ---------------- Aboneras ----------------

    private static void Peels(Vg v, float y, float w)
    {
        var earth = Vg.Col(116, 78, 58);
        v.Ellipse(0, y, w, 4.6f, Vg.Darken(earth, 0.3f), L, 1.3f);
        MogPainter.Horn(v, new Vector2(-w * 0.9f, y), new Vector2(-w * 0.5f, y - 6), new Vector2(-w * 0.05f, y - 6), new Vector2(w * 0.5f, y - 6), new Vector2(w * 0.9f, y), earth, L, 1.1f);
        v.Ellipse(0, y + 0.4f, w * 0.88f, 3.2f, earth);
        for (var i = 0; i < 12; i++)
            v.Circle((Rnd(i, 211) - 0.5f) * w * 1.5f, y - 2.4f + (Rnd(i, 212) * 4.4f), 0.9f, i % 2 == 0 ? Vg.Lighten(earth, 0.24f) : Vg.Darken(earth, 0.34f));

        // Cáscara de plátano, corazón de manzana, zanahoria y hojas.
        for (var i = -1; i <= 1; i++)
            MogPainter.Feather(v, new Vector2(w * 0.5f, y - 4.4f), new Vector2((w * 0.5f) + (i * 4.4f), y - 0.6f + (MathF.Abs(i) * -0.8f)), 1.5f, Vg.Col(255, 224, 106), L, 0.8f);
        v.Ellipse(-w * 0.42f, y - 3, 2.6f, 1.4f, Vg.Col(255, 244, 212), L, 0.8f);
        v.Ellipse(-w * 0.42f, y - 4.9f, 2.4f, 1, Vg.Col(236, 88, 88), L, 0.8f);
        v.Line(-w * 0.42f, y - 5.4f, (-w * 0.42f) + 0.6f, y - 7.4f, L, 1);
        MogPainter.Horn(v, new Vector2(-1.4f, y - 5.4f), new Vector2(2, y - 5), new Vector2(5.4f, y - 1.6f), new Vector2(1, y - 1.6f), new Vector2(-2, y - 3.6f), Vg.Col(250, 146, 70), L, 0.9f);
        Sprig(v, -1.6f, y - 4.6f, 4, -2.6f, Vg.Col(124, 194, 98));
        Sprig(v, -w * 0.8f, y - 0.6f, 4.6f, -0.9f, Vg.Col(150, 208, 110));
    }

    private static void Compost(Vg v, float t)
    {
        var wood = Vg.Col(188, 134, 88);
        Craft.Shadow(v, 1, 0, 24, 3.6f);
        Peels(v, -25.4f, 18.4f);
        for (var i = 0; i < 4; i++)
        {
            var y = -(i * 6.4f);
            Craft.Wood(v, -20, y - 5.6f, 20, y, Vg.Mix(wood, Vg.Col(164, 110, 74), Rnd(i, 215)), 0.9f, false, 1.2f);
        }

        foreach (var s in new[] { -1, 1 })
        {
            Post(v, s * 19, -29, 1, 4.4f, Vg.Col(160, 108, 72));
            for (var i = 0; i < 4; i++)
                v.Circle(s * 19, -3 - (i * 6.4f), 0.7f, Vg.Col(232, 224, 224));
        }

        // Horca clavada en el montón y cartelito con la hoja.
        Beam(v, 9, -28, 14.6f, -44, 1.5f, Vg.Col(224, 174, 116));
        v.Line(12.6f, -44.6f, 17, -43.2f, L, 2.6f);
        v.Line(13, -44.4f, 16.6f, -43.3f, Vg.Col(236, 98, 92), 1.3f);
        Craft.Round(v, -7, -17.6f, 7, -8.4f, 1.4f, Vg.Col(255, 242, 214), L, 1.1f);
        Sprig(v, -4, -10.6f, 9, -0.56f, Vg.Col(116, 186, 94));
        Steam(v, t, -33);
        Feet(v, -21, 21, t);
    }

    private static void Wormery(Vg v, float t)
    {
        var box = Vg.Col(118, 186, 150);
        Craft.Shadow(v, 1, 0, 22, 3.4f);
        foreach (var s in new[] { -1, 1 })
            Post(v, s * 13, -4, 1, 4, Vg.Darken(box, 0.34f));
        for (var i = 0; i < 3; i++)
        {
            var y = -2.6f - (i * 11.2f);
            Craft.Block(v, -18, y - 10.6f, 18, y, 1.8f, Vg.Mix(box, Vg.Col(160, 214, 176), i * 0.34f), 1.3f);
            Craft.Round(v, -19.4f, y - 11, 19.4f, y - 8.4f, 1, Vg.Lighten(box, 0.24f), L, 1.1f);
            for (var k = -2; k <= 2; k++)
            {
                if (i == 1 && k == 0)
                    continue;
                v.Circle(k * 6, y - 4.4f, 1.1f, Vg.Darken(box, 0.5f));
            }
        }

        // Ventanita por la que se ve la tierra con túneles.
        Craft.Round(v, -6, -21.6f, 6, -15, 1.4f, Vg.Col(128, 86, 62), L, 1.1f);
        v.Curve(-5, -17, -1, -21, 1, -17.4f, Vg.Col(84, 54, 46), 1.3f);
        v.Curve(1, -17.4f, 3, -15.6f, 5, -19, Vg.Col(84, 54, 46), 1.3f);
        var cr = MathF.Sin(t * 1.4f);
        v.Curve(-3 + cr, -18.6f, -1.6f + cr, -20, 0.4f + cr, -18.8f, Vg.Col(248, 158, 168), 1.6f);

        // Tapa con lombriz sonriente.
        Craft.Block(v, -20, -39.6f, 20, -35.4f, 1.6f, Vg.Darken(box, 0.16f), 1.3f);
        Craft.Knob(v, -8, -41, 1.9f);
        var wig = MathF.Sin(t * 4) * 1.6f;
        var pink = Vg.Col(250, 164, 174);
        v.Ellipse(8, -39.4f, 3.4f, 1.2f, Vg.Col(84, 54, 46), L, 0.8f);
        v.Curve(8, -39.6f, 7 + wig, -47, 12.4f + (wig * 0.5f), -48.4f, L, 5.6f);
        v.Curve(8, -39.6f, 7 + wig, -47, 12.4f + (wig * 0.5f), -48.4f, pink, 3.8f);
        v.Circle(12.6f + (wig * 0.5f), -48.6f, 3.4f, pink, L, 1.1f);
        v.Circle(11.8f + (wig * 0.5f), -49.6f, 0.7f, L);
        v.Circle(14.2f + (wig * 0.5f), -49.4f, 0.7f, L);
        v.Arc(13 + (wig * 0.5f), -48, 1, 0.8f, 0.2f, 2.9f, L, 0.8f);
        for (var i = 0; i < 2; i++)
        {
            var p = MogPainter.Quad(new Vector2(8, -39.6f), new Vector2(7 + wig, -47), new Vector2(12.4f, -48.4f), 0.24f + (i * 0.24f));
            v.Line(p.X - 1.6f, p.Y, p.X + 1.6f, p.Y - 0.4f, Vg.Darken(pink, 0.24f), 0.8f);
        }

        // Grifo del jugo de lombriz, con su tarrito.
        v.Line(-14, -6, -14, -3.6f, L, 3.2f);
        v.Line(-14, -6.4f, -14, -4, Vg.Col(238, 194, 96), 1.7f);
        var d = (t * 0.7f) % 1;
        v.Ellipse(-14, -3 + (d * 2.4f), 0.8f, 1.1f, Vg.Col(170, 116, 62, (int)(255 * (1 - (d * 0.5f)))));
        Steam(v, t, -42);
        Feet(v, -19, 19, t);
    }

    private static void CompostMog(Vg v, float t)
    {
        var wood = Vg.Col(206, 148, 98);
        Craft.Shadow(v, 1, 0, 21, 3.6f);
        foreach (var s in new[] { -1, 1 })
        {
            MogPainter.Horn(v, new Vector2(s * 15.4f, -28), new Vector2(s * 21, -39), new Vector2(s * 16, -45), new Vector2(s * 9, -40), new Vector2(s * 7, -31), Craft.Linen, L, 1.4f);
            v.Tri(s * 14, -33, s * 16, -41, s * 10, -34, Vg.Col(255, 182, 196));
        }

        Peels(v, -29.6f, 15.4f);
        Span<Vector2> body = stackalloc Vector2[] { new(-14, 0), new(-17, -8), new(-18, -15), new(-17.4f, -23), new(-16, -29.6f), new(16, -29.6f), new(17.4f, -23), new(18, -15), new(17, -8), new(14, 0) };
        MogPainter.Solid(v, new Vector2(0, -15), body, wood, Vg.Darken(wood, 0.24f), L, 1.6f, 0.94f, -0.9f, 0);
        for (var i = -2; i <= 2; i++)
            v.Curve(i * 5.6f, -29, i * 6.8f, -15, i * 5.2f, -1, Vg.Darken(wood, 0.28f), 0.9f);
        foreach (var y in new[] { -25f, -4.4f })
        {
            v.Curve(-17, y, 0, y + 3.4f, 17, y, L, 4.6f);
            v.Curve(-16.8f, y, 0, y + 3.4f, 16.8f, y, Craft.Gold, 3);
            v.Curve(-13, y - 0.2f, -7, y + 1, -3, y + 1.2f, Vg.Lighten(Craft.Gold, 0.6f), 0.8f);
        }

        // Carita de moogle.
        v.Ellipse(0, -13.4f, 10.4f, 7.4f, Vg.Darken(Craft.Linen, 0.1f), L, 1.2f);
        v.Ellipse(-0.4f, -13.8f, 9.4f, 6.4f, Craft.Linen);
        var blink = (t % 4.6f) < 0.16f;
        foreach (var s in new[] { -1, 1 })
        {
            if (blink)
                v.Arc(s * 4.2f, -14.4f, 1.5f, 1.1f, 0.2f, 2.9f, L, 1.1f);
            else
            {
                v.Ellipse(s * 4.2f, -14.6f, 1.5f, 2.1f, L);
                v.Circle((s * 4.2f) - 0.5f, -15.4f, 0.6f, Craft.White);
            }

            v.Ellipse(s * 7, -11.6f, 1.8f, 1, Vg.Col(255, 172, 186));
        }

        v.Ellipse(0, -12.2f, 2.1f, 1.6f, Vg.Col(240, 104, 124), L, 0.9f);
        v.Arc(-1.1f, -10.2f, 1.1f, 0.9f, 0.2f, 2.9f, L, 0.8f);
        v.Arc(1.1f, -10.2f, 1.1f, 0.9f, 0.2f, 2.9f, L, 0.8f);
        var sway = MathF.Sin(t * 1.6f) * 1.4f;
        v.Curve(0, -33, 0.8f, -42, sway, -46, L, 1.5f);
        Pom(v, sway, -49.4f, 4.6f, Vg.Col(240, 88, 104));
        Sack(v.At(new Vector2(20, -5), 0.06f, 0.6f), Vg.Col(196, 150, 104));
        Steam(v, t, -38);
        Feet(v, -17, 16, t);
    }

    /// <summary>Vapor que sale del abono (está calentito).</summary>
    private static void Steam(Vg v, float t, float y)
    {
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.5f) + (i * 0.33f)) % 1;
            var x = -8 + (i * 8) + (MathF.Sin((t * 2) + i) * 2);
            var a = (int)(120 * MathF.Sin(k * MathF.PI));
            v.Circle(x, y - (k * 14), 1.8f + (k * 3), Vg.Col(255, 255, 255, a));
            v.Circle(x + 2.4f, y - 1.6f - (k * 14), 1.2f + (k * 2), Vg.Col(255, 255, 255, a));
        }
    }

    // ---------------- Bichos ----------------

    /// <summary>
    /// Un bicho, centrado en el origen. <paramref name="kind"/>: 0 pulgón, 1 oruga, 2 escarabajo, 3 mariquita.
    /// <paramref name="squash"/>: de 0 a 1, aplastado. <paramref name="hp"/>: al escarabajo con 1 se le ve el caparazón roto.
    /// </summary>
    public static void Bug(Vg v, int kind, float t, float squash, int hp)
    {
        if (squash > 0)
        {
            var a = 1 - squash;
            var goo = Vg.Col(170, 216, 96, (int)(235 * a));
            v.Ellipse(0, 2, 9 + (squash * 3), 3.4f, goo, Vg.Col(92, 130, 52, (int)(235 * a)), 1);
            v.Ellipse(-2, 1.2f, 4, 1.2f, Vg.Col(220, 246, 160, (int)(200 * a)));
            for (var i = 0; i < 7; i++)
            {
                var (s, c) = MathF.SinCos(i * 0.9f);
                v.Circle(c * (9 + (squash * 7)), 1 + (s * (3 + (squash * 5))), 1.5f * a, goo);
            }

            for (var i = 0; i < 3; i++)
                v.Star(-6 + (i * 6), -7 - (squash * 8) + (i % 2 * 3), 2.6f, Vg.Col(255, 240, 160, (int)(240 * a)), (t * 4) + i);
            return;
        }

        var wig = MathF.Sin(t * 10) * 0.8f;
        switch (kind)
        {
            case 1:
            {
                // Oruga: bolitas que se mueven en onda, con zapatitos y antenas.
                var g = Vg.Col(154, 216, 98);
                for (var i = 0; i < 4; i++)
                {
                    var y = MathF.Sin((t * 8) + i) * 1.4f;
                    v.Ellipse(-7 + (i * 4), y + 3.2f, 1.2f, 0.9f, Vg.Col(250, 170, 90), L, 0.7f);
                    v.Circle(-7 + (i * 4), y, 3.3f, i % 2 == 0 ? g : Vg.Lighten(g, 0.24f), L, 1);
                    v.Circle(-7.8f + (i * 4), y - 1, 0.8f, Vg.Lighten(g, 0.65f));
                }

                var hy = MathF.Sin((t * 8) + 4) * 1.4f;
                v.Curve(7, hy - 3, 6, hy - 6, 4.6f, hy - 7, L, 1);
                v.Curve(9, hy - 3, 9.6f, hy - 6, 11, hy - 7, L, 1);
                v.Circle(4.6f, hy - 7, 1, Vg.Col(255, 160, 184), L, 0.6f);
                v.Circle(11, hy - 7, 1, Vg.Col(255, 160, 184), L, 0.6f);
                v.Circle(8, hy, 3.9f, Vg.Lighten(g, 0.12f), L, 1.1f);
                v.Circle(6.8f, hy - 0.7f, 0.8f, L);
                v.Circle(9.6f, hy - 0.7f, 0.8f, L);
                v.Arc(8.2f, hy + 0.7f, 1, 0.8f, 0.2f, 2.9f, L, 0.8f);
                break;
            }

            case 2:
            {
                // Escarabajo: caparazón morado brillante con cuerno (hace falta darle dos veces).
                var p = Vg.Col(150, 104, 212);
                for (var i = -1; i <= 1; i++)
                {
                    v.Curve(-4, i * 2.5f, -7, (i * 3) - 1.6f, -9, (i * 3.8f) + wig, L, 1.4f);
                    v.Curve(4, i * 2.5f, 7, (i * 3) - 1.6f, 9, (i * 3.8f) - wig, L, 1.4f);
                }

                v.Curve(0, -8, 0.4f, -12, 2.6f, -13, L, 2.4f);
                v.Circle(0, -7, 3.6f, Vg.Col(104, 80, 140), L, 1.1f);
                v.Circle(-1.4f, -8, 0.9f, Craft.White);
                v.Circle(1.4f, -8, 0.9f, Craft.White);
                v.Circle(-1.3f, -8.1f, 0.5f, L);
                v.Circle(1.5f, -8.1f, 0.5f, L);
                v.Ellipse(0, 0.6f, 6.6f, 7.2f, Vg.Darken(p, 0.2f), L, 1.2f);
                v.Ellipse(-0.4f, 0, 5.6f, 6.2f, p);
                v.Line(0, -6, 0, 7.4f, L, 1);
                v.Curve(-4, 2, -4.6f, -2, -2, -4.6f, Vg.Lighten(p, 0.7f), 1.2f);
                v.Circle(3, 2.6f, 1, Vg.Col(255, 214, 120));
                v.Circle(-3, 3.6f, 1, Vg.Col(255, 214, 120));
                if (hp <= 1)
                {
                    v.Outline(new Vector2[] { new(-5, 0), new(-2, 2), new(0, -0.6f), new(2.4f, 2.4f), new(5, -1) }, Craft.White, 1.2f, false);
                    Craft.Stitch(v, new Vector2(1, -3.4f), new Vector2(4.4f, -5), Vg.Col(255, 236, 200), 1.4f);
                }

                break;
            }

            case 3:
            {
                // Mariquita amiga, con las alas abiertas a ratos.
                var red = Vg.Col(240, 84, 82);
                var fl = MathF.Abs(MathF.Sin(t * 18)) * 2;
                v.Ellipse(-5.4f, 1 - fl, 4, 2, Vg.Col(226, 240, 255, 190), Vg.Col(120, 130, 170), 0.6f);
                v.Ellipse(5.4f, 1 - fl, 4, 2, Vg.Col(226, 240, 255, 190), Vg.Col(120, 130, 170), 0.6f);
                v.Curve(-1, -7, -2, -9.6f, -3.6f, -9.8f, L, 0.9f);
                v.Curve(1, -7, 2, -9.6f, 3.6f, -9.8f, L, 0.9f);
                v.Circle(0, -5.4f, 3, Vg.Col(86, 70, 92), L, 1);
                v.Circle(-1.2f, -6, 0.8f, Craft.White);
                v.Circle(1.2f, -6, 0.8f, Craft.White);
                v.Ellipse(0, 0, 6.2f, 5.7f, Vg.Darken(red, 0.18f), L, 1.1f);
                v.Ellipse(-0.4f, -0.5f, 5.3f, 4.8f, red);
                v.Line(0, -5, 0, 5.4f, L, 0.9f);
                v.Circle(-3, -1, 1.3f, L);
                v.Circle(3, -1, 1.3f, L);
                v.Circle(-2.2f, 2.8f, 1, L);
                v.Circle(2.2f, 2.8f, 1, L);
                v.Curve(-3.8f, -2.8f, -2.6f, -4, -1.2f, -4.2f, Vg.Lighten(red, 0.7f), 0.9f);
                break;
            }

            default:
            {
                // Pulgón regordete, verde claro, con patitas.
                var g = Vg.Col(194, 232, 116);
                for (var i = -1; i <= 1; i++)
                    v.Line(i * 2.6f, 2.4f, (i * 3.8f) + (i % 2 == 0 ? wig : -wig), 5.4f, L, 1.1f);
                v.Curve(-4, -1.6f, -6, -3.6f, -7.4f, -3, L, 1);
                v.Ellipse(-0.6f, 0, 5, 4, Vg.Darken(g, 0.16f), L, 1.1f);
                v.Ellipse(-1, -0.5f, 4.2f, 3.2f, g);
                v.Curve(-3, -1.8f, -1.6f, -3, 0, -3, Craft.White, 0.9f);
                v.Curve(5, -3, 5.4f, -6, 7.4f, -7, L, 0.9f);
                v.Curve(3.4f, -3, 3, -6, 4.4f, -7.4f, L, 0.9f);
                v.Circle(4, -1, 2.8f, Vg.Lighten(g, 0.12f), L, 1.1f);
                v.Circle(5, -1.5f, 0.8f, L);
                v.Circle(3, -1.5f, 0.7f, L);
                v.Ellipse(4, 0.6f, 0.9f, 0.5f, Vg.Col(255, 150, 160));
                break;
            }
        }
    }

    // ---------------- Icono ----------------

    /// <summary>Icono de un adorno del huerto en un cuadro (para la tienda y las listas).</summary>
    public static void DecorIcon(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float t)
    {
        var size = max - min;
        var item = Catalog.Get(id);
        var slot = item?.GardenSlot ?? GardenSlot.Left;
        var v = new Vg(dl, new Vector2(min.X + (size.X / 2), max.Y - (size.Y * 0.1f)), size.Y / 80f);
        dl.PushClipRect(min, max, true);
        IconGround(v);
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
                else if (id is "gdec_windmill" or "gdec_balloon")
                    v.Scale = size.Y / 122f;
                Object(v, id, t, glow: false);
                break;
        }

        dl.PopClipRect();
        dl.AddRect(min, max, Vg.Col(0, 0, 0, 120), 3, ImDrawFlags.None, 1);
    }

    /// <summary>Fondo de los iconos del huerto: cielo, colina y hierba (unidades: 80 de alto, el suelo en el origen).</summary>
    public static void IconGround(ImDrawListPtr dl, Vector2 min, Vector2 max)
        => IconGround(new Vg(dl, new Vector2(min.X + ((max.X - min.X) / 2), max.Y - ((max.Y - min.Y) * 0.1f)), (max.Y - min.Y) / 80f));

    private static void IconGround(Vg v)
    {
        v.Dl.AddRectFilledMultiColor(v.P(-80, -74), v.P(80, -10), Vg.Col(158, 212, 250), Vg.Col(158, 212, 250), Vg.Col(226, 244, 252), Vg.Col(226, 244, 252));
        v.Ellipse(-24, 6, 42, 32, Vg.Col(172, 214, 140));
        v.Ellipse(30, 8, 40, 26, Vg.Col(154, 204, 126));
        v.Dl.AddRectFilledMultiColor(v.P(-80, -13), v.P(80, 10), Vg.Col(146, 204, 110), Vg.Col(146, 204, 110), Vg.Col(110, 172, 92), Vg.Col(110, 172, 92));
        v.Ellipse(20, -60, 9, 3.6f, Vg.Col(255, 255, 255, 210));
        v.Ellipse(25, -62, 5, 3.6f, Vg.Col(255, 255, 255, 210));
    }
}
