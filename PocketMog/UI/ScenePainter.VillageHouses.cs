using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los negocios, las casas y las entradas del pueblo, vistos desde la calle.</summary>
public static partial class ScenePainter
{
    /// <summary>Dibuja un edificio. <paramref name="open"/>: hay alguien dentro (o se puede entrar), con la luz encendida.</summary>
    public static void VillageBuilding(ImDrawListPtr dl, TownCam cam, TownBuilding b, float t)
    {
        var c = Ground(dl, cam, t);
        var snow = Seasons.Now == Season.Winter;
        switch (b.Id)
        {
            case "forge": ForgeFront(c, b, snow); break;
            case "kitchen": KitchenFront(c, b, snow); break;
            case "hall": HallFront(c, b, snow); break;
            case "museum": MuseumFront(c, b, snow); break;
            case "theatre": TheatreFront(c, b, snow); break;
            case "post": PostFront(c, b, snow); break;
            case "home": HomeFront(c, b, snow); break;
            case "bazaar": BazaarFront(c, b, snow); break;
            case "garden": GardenFront(c, b, snow); break;
            case "woods": WoodsFront(c, b); break;
            case "farm": FarmFront(c, b, snow); break;
            case "lake": LakeFront(c, b, snow); break;
            case "conch": ConchFront(c, b, snow); break;
            case "cabin": CabinFront(c, b, snow); break;
            default: HouseFront(c, b, snow); break;
        }

        SealLights(dl);
    }

    // ---------------- Piezas ----------------

    /// <summary>Pared con zócalo de piedra, sombra del alero y vigas o sillares en las esquinas.</summary>
    private static void Wall(Vg v, float half, float h, uint wall, uint beam, int kind)
    {
        var line = Ink(wall);
        v.Ellipse(4, 3, half + 14, 8, Vg.Col(30, 30, 44, 64));
        v.Rect(-half, -h, half, 0, wall, line, 1.8f);
        switch (kind)
        {
            case 0:
                // Enlucido con algún ladrillo a la vista.
                for (var i = 0; i < 12; i++)
                {
                    var (x, y) = (-half + 12 + (Rnd(i, (int)half) * ((half * 2) - 34)), -h + 24 + (Rnd(i, (int)h) * (h - 48)));
                    Craft.Round(v, x, y, x + 13, y + 5.4f, 1.2f, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(wall, 0.12f) : Vg.Lighten(wall, 0.4f), 0.75f));
                }

                break;
            case 1:
                // Tablas a lo largo.
                for (var y = -h + 11; y < -4; y += 11)
                {
                    v.Line(-half + 1, y, half - 1, y, Vg.WithAlpha(Vg.Darken(wall, 0.3f), 0.75f), 1.3f);
                    v.Line(-half + 1, y + 1.6f, half - 1, y + 1.6f, Vg.WithAlpha(Vg.Lighten(wall, 0.4f), 0.6f), 1);
                }

                break;
            case 2:
                // Sillares.
                for (var j = 0; j * 13 < h; j++)
                {
                    for (var i = 0; i * 25 < half * 2; i++)
                    {
                        var x = -half + (i * 25) - (j % 2 * 12);
                        var (x0, x1) = (MathF.Max(-half + 1, x + 1), MathF.Min(half - 1, x + 24));
                        if (x1 - x0 < 4)
                            continue;
                        Craft.Round(v, x0, -h + (j * 13) + 1, x1, MathF.Min(-1, -h + (j * 13) + 12), 2, Vg.Mix(wall, Rnd((i * 7) + j, (int)half) > 0.5f ? Vg.Lighten(wall, 0.24f) : Vg.Darken(wall, 0.16f), Rnd((i * 5) + j, 4)));
                    }
                }

                break;
        }

        v.Rect(half * 0.8f, -h, half - 1, -1, Vg.WithAlpha(Vg.Darken(wall, 0.3f), 0.34f));
        v.Rect(-half + 1, -h, half - 1, -h + 15, Vg.WithAlpha(Vg.Darken(wall, 0.42f), 0.42f));
        if (beam != 0)
        {
            foreach (var s in new[] { -1, 1 })
                Craft.Wood(v, (s * (half - 4)) - 4.4f, -h, (s * (half - 4)) + 4.4f, 0, beam, 1, true, 1.3f);
        }

        // Zócalo.
        var n = (int)(half * 2 / 17);
        for (var i = 0; i < n; i++)
        {
            var x = -half + ((i + 0.5f) * half * 2 / n);
            Craft.Round(v, x - (half / n) - 0.4f, -12 - (i % 2 * 2.4f), x + (half / n) + 0.4f, 1, 3, Vg.Darken(Vg.Col(202, 194, 188), Rnd(i, (int)h) * 0.2f), line, 1.1f);
        }
    }

    /// <summary>Tejado con nieve encima en invierno.</summary>
    private static void TopRoof(Vg v, float y, float half, float ridge, float h, uint col, bool snow, float x = 0)
    {
        Roof(v, x, y, half, ridge, h, col);
        if (!snow)
            return;
        var mid = (half * 0.62f) + (ridge * 0.2f);
        var p = new List<Vector2> { new(x - ridge - 3, y - h - 5), new(x + ridge + 3, y - h - 5), new(x + mid, y - (h * 0.52f)) };
        const int n = 9;
        for (var i = 0; i <= n; i++)
            p.Add(new Vector2(x + mid - (i * mid * 2 / n), y - (h * (i % 2 == 0 ? 0.4f : 0.5f))));
        p.Add(new Vector2(x - mid, y - (h * 0.52f)));
        v.Fan(new Vector2(x, y - (h * 0.72f)), p.ToArray(), Vg.Col(248, 252, 255), Vg.Col(176, 196, 220), 1.4f);
        for (var i = 0; i < 7; i++)
            v.Line(x - half + 9 + (i * half * 2 / 7), y + 2, x - half + 9 + (i * half * 2 / 7), y + 8 + (i % 3 * 4), Vg.Col(226, 242, 255, 220), 2);
    }

    /// <summary>Puerta del tamaño de un moogle, con escalón, farol y felpudo.</summary>
    private static void BigDoor(Ctx c, Vg v, float x, uint col, uint frame, float w = 46, float h = 76)
    {
        Craft.Round(v, x - (w / 2) - 11, -3, x + (w / 2) + 11, 7, 3, Vg.Col(206, 200, 194), Ink(Vg.Col(206, 200, 194)), 1.3f);
        Doorway(c, v, x, 0, w, h, col, frame);
        Craft.Round(v, x - 17, 7.4f, x + 17, 14, 2, Vg.Col(196, 138, 96), Vg.Col(132, 84, 60), 1);
        v.Heart(x, 9.4f, 3, Vg.Col(240, 220, 190));
    }

    /// <summary>Letrero colgado de un brazo de hierro. Devuelve el lienzo, para dibujar en él (unas 34 × 26 unidades).</summary>
    private static Vg HangingSign(Ctx c, Vg v, float x, float y, int dir, uint board)
    {
        var iron = Vg.Col(72, 66, 84);
        v.Line(x, y, x + (dir * 44), y, iron, 3.4f);
        v.Curve(x, y + 16, x + (dir * 20), y + 13, x + (dir * 27), y, iron, 2.4f);
        Craft.Knob(v, x + (dir * 45), y, 3, iron);
        var s = v.At(new Vector2(x + (dir * 25), y), MathF.Sin((c.T * 1.1f) + x) * 0.05f);
        s.Line(-12, 0, -12, 8, iron, 1.6f);
        s.Line(12, 0, 12, 8, iron, 1.6f);
        Craft.Wood(s, -21, 7, 21, 38, board, 4, false, 1.7f);
        var g = s.At(new Vector2(0, 22.6f));
        return g;
    }

    /// <summary>Toldo a rayas sobre un escaparate.</summary>
    private static void Awning(Vg v, float x0, float x1, float y, float drop, uint a, uint b)
    {
        var n = Math.Max(4, (int)((x1 - x0) / 13));
        var d = (x1 - x0) / n;
        for (var i = 0; i < n; i++)
        {
            var col = i % 2 == 0 ? a : b;
            var (l, r) = (x0 + (i * d), x0 + ((i + 1) * d));
            v.Ellipse((l + r) / 2, y + drop, d / 2, 6, Vg.Darken(col, 0.08f), Ink(a), 1.1f);
            v.Poly(new Vector2[] { new(l + 2, y), new(r + (i == n - 1 ? -2 : 2), y), new(r, y + drop), new(l, y + drop) }, col, Ink(a), 1);
        }

        v.Rect(x0, y + drop + 5, x1, y + drop + 11, Vg.Col(40, 30, 50, 34));
        Craft.Round(v, x0 + 1, y - 4, x1 - 1, y + 2, 1.6f, Vg.Lighten(a, 0.2f), Ink(a), 1.2f);
    }

    /// <summary>Escaparate ancho con lo que se vende dentro (lo pinta <paramref name="inside"/>, con el origen en la repisa).</summary>
    private static void ShopWindow(Ctx c, Vg v, float x, float y, float w, float h, uint frame, Action<Vg> inside)
    {
        var line = Ink(frame);
        Craft.Round(v, x - (w / 2) - 5, y - h - 5, x + (w / 2) + 5, y + 5, 3, frame, line, 1.6f);
        v.Rect(x - (w / 2), y - h, x + (w / 2), y, Vg.Mix(Vg.Col(98, 116, 140), Vg.Col(250, 206, 130), 0.25f + (0.6f * c.Night)));
        v.Rect(x - (w / 2), y - 7, x + (w / 2), y, Vg.Darken(frame, 0.24f));
        inside(v.At(new Vector2(x, y - 7)));
        v.Poly(new Vector2[] { new(x - (w * 0.44f), y - 2), new(x - (w * 0.2f), y - h + 1), new(x - (w * 0.06f), y - h + 1), new(x - (w * 0.3f), y - 2) }, Vg.Col(255, 255, 255, 46));
        v.Line(x, y - h, x, y, frame, 2.6f);
        Craft.Round(v, x - (w / 2) - 9, y + 3, x + (w / 2) + 9, y + 9, 2, Vg.Lighten(frame, 0.16f), line, 1.3f);
        Shine(v, x, y - (h * 0.5f), h * 0.36f, Warm);
    }

    private static void Panes(Ctx c, Vg v, float x, float y, float w, float h, uint frame, uint shutter, int seed, bool arch = false)
    {
        if (shutter != 0)
        {
            foreach (var k in new[] { -1, 1 })
            {
                var sx = x + (k * ((w / 2) + 9));
                Craft.Round(v, sx - 6, y - h - 1, sx + 6, y + 1, 1.4f, shutter, Ink(shutter), 1.2f);
                for (var i = 0; i < 5; i++)
                    v.Line(sx - 4, y - (h * (0.14f + (i * 0.18f))), sx + 4, y - (h * (0.14f + (i * 0.18f))), Vg.Darken(shutter, 0.3f), 1.2f);
            }
        }

        Pane(c, v, x, y, w, h, frame, arch);

        // Visillos.
        foreach (var k in new[] { -1, 1 })
            v.Fan(new Vector2(x + (k * w * 0.36f), y - (h * 0.7f)), new Vector2[] { new(x + (k * w * 0.48f), y - h + (arch ? w * 0.3f : 1)), new(x + (k * w * 0.1f), y - h + (arch ? w * 0.12f : 1)), new(x + (k * w * 0.3f), y - (h * 0.5f)), new(x + (k * w * 0.46f), y - (h * 0.2f)) }, Vg.Col(255, 250, 244, 190));
        FlowerBox(v, x, y + 3, w + 8, Vg.Col(170, 112, 78), seed);
    }

    /// <summary>Remate con un pompón que se mece.</summary>
    private static void PomTop(Ctx c, Vg v, float x, float y, uint pom, float r = 9)
    {
        var sway = MathF.Sin((c.T * 1.3f) + x + y) * 2.4f;
        v.Curve(x, y, x + 1, y - 10, x + sway, y - 18, Craft.L, 3.6f);
        v.Curve(x, y, x + 1, y - 10, x + sway, y - 18, Vg.Col(170, 112, 82), 2);
        MogPainter.DrawPom(v, PomShape.Round, pom, new Vector2(x + sway, y - 18 - (r * 0.8f)), r, Ink(pom), c.T);
    }

    private static void PlantPot(Vg v, float x, float y, float k, uint pot, uint leaf, uint bloom)
    {
        var p = v.At(new Vector2(x, y), 0, k);
        Craft.Shadow(p, 0, 1, 13);
        for (var i = 0; i < 7; i++)
        {
            var a = -MathF.PI + ((i + 0.5f) * MathF.PI / 7);
            var (sn, cs) = MathF.SinCos(a);
            p.Curve(0, -13, cs * 6, -18 + (sn * 8), cs * 15, -20 + (sn * 12), leaf, 3.4f);
            p.Circle(cs * 15, -21 + (sn * 12), 3.4f, bloom, Vg.WithAlpha(Ink(bloom), 0.6f), 0.8f);
        }

        Craft.Pot(p, 0, 0, 10, 7, 15, pot);
    }

    // ---------------- Negocios ----------------

    private static void ForgeFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 14;
        var wall = Vg.Col(158, 148, 156);
        var roof = Vg.Col(96, 88, 116);

        // Chimenea grande de la fragua, con chispas.
        var brick = Vg.Col(170, 104, 90);
        Smoke(v, half * 0.56f, -218, c.T, 1.9f);
        Craft.Block(v, (half * 0.56f) - 17, -212, (half * 0.56f) + 17, -96, 2, brick, 1.6f);
        for (var i = 0; i < 12; i++)
            Craft.Round(v, (half * 0.56f) - 14 + (i % 2 * 15), -204 + (i / 2 * 14), (half * 0.56f) - 2 + (i % 2 * 15), -197 + (i / 2 * 14), 1, Vg.WithAlpha(i % 3 == 0 ? Vg.Lighten(brick, 0.2f) : Vg.Darken(brick, 0.2f), 0.8f));
        Craft.Block(v, (half * 0.56f) - 21, -220, (half * 0.56f) + 21, -209, 2, Vg.Lighten(brick, 0.16f), 1.6f);
        for (var i = 0; i < 6; i++)
        {
            var f = ((c.T * 0.5f) + (i / 6f)) % 1;
            v.Circle((half * 0.56f) + (MathF.Sin((f * 9) + (i * 2)) * 9), -222 - (f * 44), 1.7f * (1 - f), Vg.Col(255, 200, 90, (int)(255 * (1 - f))));
        }

        Wall(v, half, 116, wall, 0, 2);
        TopRoof(v, -112, half + 18, half * 0.5f, 64, roof, snow);

        // Arco abierto con el fuego dentro.
        var ax = -half * 0.42f;
        v.Ellipse(ax, -58, 39, 40, Vg.Col(120, 108, 116), Ink(wall), 1.8f);
        v.Rect(ax - 39, -58, ax + 39, 0, Vg.Col(120, 108, 116));
        v.Ellipse(ax, -57, 32, 33, Vg.Col(56, 36, 42));
        v.Rect(ax - 32, -57, ax + 32, -1, Vg.Col(56, 36, 42));
        var glow = 0.6f + (0.2f * MathF.Sin(c.T * 7)) + (0.1f * MathF.Sin(c.T * 13));
        v.Ellipse(ax, -20, 28, 26, Vg.Col(255, 130, 50, (int)(90 * glow)));
        Craft.Round(v, ax - 24, -20, ax + 24, -2, 3, Vg.Col(104, 84, 90), Craft.L, 1.4f);
        for (var i = 0; i < 5; i++)
            v.Ellipse(ax - 16 + (i * 8), -20, 6, 3.6f, i % 2 == 0 ? Vg.Col(255, 150, 60) : Vg.Col(200, 70, 50));
        Craft.Flame(v, ax - 9, -20, 8, 22, c.T, 1);
        Craft.Flame(v, ax + 8, -20, 9, 27, c.T, 2);
        Shine(v, ax, -30, 17, Vg.Col(255, 150, 70));
        for (var i = 0; i < 9; i++)
        {
            var (sn, cs) = MathF.SinCos(MathF.PI + (i * MathF.PI / 8));
            v.Line(ax + (cs * 32), -57 + (sn * 33), ax + (cs * 39), -58 + (sn * 40), Ink(wall), 1.4f);
        }

        BigDoor(c, v, half * 0.5f, Vg.Col(126, 78, 62), Vg.Col(104, 92, 104));
        var sign = HangingSign(c, v, half - 6, -104, 1, Vg.Col(196, 140, 92));
        Hammer(sign, 0.9f);

        // El yunque, el tonel con agua y las armas apoyadas.
        Craft.Wood(v, -half - 20, -18, -half + 6, 2, Craft.Walnut, 3, true, 1.6f);
        Anvil(v, -half - 7, -18, 0.9f);
        Barrel(new Ctx(c, c.P(b.X + half + 16, b.Y + 4), 1.4f), 0, 0);
        v.Line(half + 7, 2, half + 17, -46, Craft.L, 5);
        v.Line(half + 7, 2, half + 17, -46, Vg.Col(206, 214, 230), 3);
        v.Line(half + 11, -33, half + 22, -31, Craft.Gold, 3.6f);
        PomTop(c, v, -half * 0.3f, -182, Vg.Col(246, 150, 70));
    }

    internal static void Hammer(Vg v, float k)
    {
        var h = v.At(Vector2.Zero, -0.6f, k);
        h.Line(0, 14, 0, -6, Craft.L, 6);
        h.Line(0, 14, 0, -6, Vg.Col(150, 96, 62), 3.6f);
        Craft.Block(h, -11, -15, 11, -4, 2, Vg.Col(196, 204, 222), 1.6f);
    }

    internal static void Anvil(Vg v, float x, float y, float k)
    {
        var a = v.At(new Vector2(x, y), 0, k);
        var steel = Vg.Col(124, 130, 152);
        a.Poly(new Vector2[] { new(-10, 0), new(10, 0), new(6, -7), new(-6, -7) }, Vg.Darken(steel, 0.2f), Craft.L, 1.5f);
        a.Fan(new Vector2(2, -14), new Vector2[] { new(-24, -19), new(16, -20), new(16, -8), new(-8, -7), new(-14, -12) }, steel, Craft.L, 1.6f);
        a.Line(-16, -17.4f, 13, -18, Vg.Lighten(steel, 0.6f), 2);
    }

    private static void KitchenFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 12;
        var wall = Vg.Col(255, 236, 200);
        var roof = Vg.Col(226, 110, 84);
        Wall(v, half, 112, wall, Vg.Col(166, 108, 74), 0);
        TopRoof(v, -108, half + 18, half * 0.46f, 60, roof, snow);

        // La marmita, humeante, en lo alto del tejado.
        var pot = Vg.Col(92, 104, 136);
        for (var i = 0; i < 6; i++)
        {
            var f = ((c.T * 0.22f) + (i / 6f)) % 1;
            v.Circle((MathF.Sin((f * 6) + (i * 1.7f)) * 13), -212 - (f * 42), 5 + (f * 10), Vg.Col(255, 255, 255, (int)(170 * MathF.Sin(f * MathF.PI))));
        }

        v.Fan(new Vector2(0, -186), new Vector2[] { new(-31, -204), new(31, -204), new(33, -188), new(24, -172), new(0, -166), new(-24, -172), new(-33, -188) }, pot, Craft.L, 2);
        v.Curve(-26, -198, -28, -184, -16, -174, Vg.Lighten(pot, 0.5f), 3);
        v.Ellipse(0, -205, 34, 8, Vg.Lighten(pot, 0.2f), Craft.L, 2);
        v.Ellipse(0, -205, 28, 5.4f, Vg.Col(246, 160, 84));
        for (var i = 0; i < 4; i++)
            v.Circle(-16 + (i * 11), -205 + (MathF.Sin((c.T * 4) + i) * 1.4f), 2.6f, Vg.Col(255, 210, 140));
        foreach (var s in new[] { -1, 1 })
            v.Arc(s * 36, -190, 6, 7, s < 0 ? 1.4f : -1.7f, s < 0 ? 4.9f : 1.7f, Craft.L, 3.4f);
        var spoon = v.At(new Vector2(14, -207), 0.45f + (MathF.Sin(c.T * 1.6f) * 0.12f));
        spoon.Line(0, 0, 0, -30, Craft.L, 5.4f);
        spoon.Line(0, 0, 0, -30, Craft.Oak, 3.2f);

        // Escaparate con platos y la puerta.
        ShopWindow(c, v, -half * 0.44f, -26, 70, 44, Vg.Col(176, 112, 76), w =>
        {
            Craft.Pot(w, -20, 0, 9, 7, 12, Vg.Col(226, 110, 84));
            w.Ellipse(0, -3, 11, 3, Craft.White, Craft.L, 1.1f);
            w.Ellipse(0, -7, 8, 5, Vg.Col(240, 186, 110), Craft.L, 1.1f);
            w.Ellipse(20, -2, 9, 2.4f, Craft.White, Craft.L, 1.1f);
            Orb(w, 20, -8, 6, 6, Vg.Col(232, 92, 92), 1.1f);
        });
        Awning(v, (-half * 0.44f) - 46, (-half * 0.44f) + 46, -92, 20, Vg.Col(232, 88, 84), Craft.Linen);
        BigDoor(c, v, half * 0.52f, Vg.Col(196, 104, 72), Vg.Col(150, 100, 70));
        var sign = HangingSign(c, v, half - 6, -104, 1, Vg.Col(214, 158, 104));
        sign.Fan(new Vector2(0, 3), new Vector2[] { new(-12, -3), new(12, -3), new(10, 7), new(5, 11), new(-5, 11), new(-10, 7) }, pot, Craft.L, 1.6f);
        sign.Ellipse(0, -3, 13, 3, Vg.Lighten(pot, 0.3f), Craft.L, 1.3f);
        sign.Heart(0, -11, 5, Vg.Col(232, 88, 100));

        // Mesita de la terraza y pizarra del menú.
        var m = v.At(new Vector2(-half - 12, 6));
        Craft.Shadow(m, 0, 0, 24);
        m.Line(0, 0, 0, -78, Craft.L, 4);
        m.Line(0, 0, 0, -78, Vg.Col(200, 150, 104), 2.4f);
        m.Ellipse(0, -24, 24, 6, Vg.Col(222, 168, 116), Craft.L, 1.6f);
        Craft.Cup(m, -9, -26, 0.7f, Vg.Col(250, 250, 250));
        for (var i = 0; i < 6; i++)
        {
            var (x0, x1) = (-34 + (i * 11.4f), -34 + ((i + 1) * 11.4f));
            m.Tri(x0, -62, x1, -62, 0, -84, i % 2 == 0 ? Vg.Col(232, 88, 84) : Craft.Linen, Ink(Vg.Col(232, 88, 84)), 1);
            m.Ellipse((x0 + x1) / 2, -61.6f, 5.7f, 3, i % 2 == 0 ? Vg.Col(214, 76, 74) : Craft.Linen, Ink(Vg.Col(232, 88, 84)), 0.9f);
        }

        Craft.Knob(m, 0, -86, 3);
        var board = v.At(new Vector2(half + 15, 8), 0.04f);
        Craft.Wood(board, -14, -42, 14, 0, Craft.Oak, 2, false, 1.5f);
        board.Rect(-11, -38, 11, -8, Vg.Col(58, 74, 70));
        for (var i = 0; i < 4; i++)
            board.Line(-7, -32 + (i * 6), 4 + (i % 2 * 4), -32 + (i * 6), Vg.Col(240, 240, 230, 200), 1.4f);
    }

    private static void HallFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 16;
        var wall = Vg.Col(250, 240, 224);
        var trim = Vg.Col(236, 196, 104);
        var roof = Vg.Col(150, 108, 190);

        // Cuerpo central más alto, con su frontón y la corona.
        Wall(v, half, 118, wall, 0, 0);
        TopRoof(v, -114, half + 18, half * 0.66f, 52, roof, snow);
        v.Rect(-46, -176, 46, -100, Vg.Lighten(wall, 0.2f), Ink(wall), 1.8f);
        TopRoof(v, -172, 60, 16, 48, Vg.Darken(roof, 0.08f), snow);
        var crown = v.At(new Vector2(0, -224), 0, 0.9f);
        crown.Fan(new Vector2(0, -6), new Vector2[] { new(-22, 0), new(-26, -21), new(-12, -11), new(0, -28), new(12, -11), new(26, -21), new(22, 0) }, Craft.Gold, Ink(Craft.Gold), 1.8f);
        foreach (var (x, y) in new[] { (-26f, -23f), (0f, -31f), (26f, -23f) })
            Craft.Knob(crown, x, y, 4.4f, Vg.Col(236, 84, 100));
        crown.Rect(-22, -5, 22, 0, Vg.Lighten(Craft.Gold, 0.3f), Ink(Craft.Gold), 1.4f);

        // Balcón con el escudo de un pompón, desde donde da los discursos.
        Pane(c, v, 0, -118, 32, 42, trim, true, false);
        Craft.Round(v, -38, -112, 38, -104, 2, Vg.Lighten(wall, 0.3f), Ink(wall), 1.5f);
        for (var i = 0; i < 8; i++)
            Craft.Round(v, -35 + (i * 9.2f), -126, -31 + (i * 9.2f), -111, 1.6f, wall, Ink(wall), 1.1f);
        Craft.Round(v, -40, -130, 40, -124, 2, trim, Ink(trim), 1.4f);

        // Columnas y ventanas.
        foreach (var s in new[] { -1, 1 })
        {
            Panes(c, v, s * half * 0.6f, -34, 28, 42, trim, Vg.Col(170, 130, 206), s + 3, true);
            Craft.Block(v, (s * 40) - 6, -100, (s * 40) + 6, -6, 2, Vg.Lighten(wall, 0.4f), 1.5f);
            Craft.Block(v, (s * 40) - 9, -104, (s * 40) + 9, -96, 1.6f, trim, 1.4f);
            Craft.Block(v, (s * 40) - 9, -8, (s * 40) + 9, 2, 1.6f, trim, 1.4f);

            // Estandartes.
            var wave = MathF.Sin((c.T * 1.5f) + s) * 1.6f;
            var bx = s * half * 0.9f;
            v.Fan(new Vector2(bx, -70), new Vector2[] { new(bx - 10, -100), new(bx + 10, -100), new(bx + 10 + wave, -46), new(bx + wave, -54), new(bx - 10 + wave, -46) }, Vg.Col(206, 82, 110), Ink(Vg.Col(206, 82, 110)), 1.4f);
            v.Circle(bx + (wave * 0.4f), -78, 5, Craft.Gold, Ink(Craft.Gold), 1);
            PlantPot(v, s * (half + 14), 4, 1.25f, Vg.Col(236, 196, 104), Vg.Col(104, 172, 98), Vg.Col(246, 130, 160));
        }

        Craft.Round(v, -52, -3, 52, 8, 3, Vg.Col(220, 212, 206), Ink(Vg.Col(220, 212, 206)), 1.4f);
        BigDoor(c, v, 0, Vg.Col(152, 84, 104), trim, 50, 82);
    }

    private static void MuseumFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 18;
        var stone = Vg.Col(228, 222, 212);
        var line = Ink(stone);
        var teal = Vg.Col(86, 146, 156);

        // Cúpula de cristal detrás del frontón.
        v.Ellipse(0, -170, 52, 60, Vg.Mix(Vg.Col(150, 206, 220), Warm, c.Night * 0.7f), Ink(teal), 2);
        for (var i = -2; i <= 2; i++)
            v.Curve(i * 22, -150, i * 24, -200, 0, -230, teal, 2.2f);
        v.Curve(-50, -184, 0, -196, 50, -184, teal, 2.2f);
        v.Curve(-38, -210, 0, -220, 38, -210, teal, 2);
        v.Ellipse(-22, -204, 7, 14, Vg.Col(255, 255, 255, 120));
        Shine(v, 0, -190, 22, Vg.Col(255, 226, 160));
        PomTop(c, v, 0, -228, Vg.Col(248, 206, 98), 8);

        Wall(v, half, 116, stone, 0, 2);

        // Frontón con un relieve: pez, pompón y mariposa.
        v.Poly(new Vector2[] { new(-half - 14, -116), new(half + 14, -116), new(half + 14, -128), new(-half - 14, -128) }, Vg.Lighten(stone, 0.3f), line, 1.8f);
        v.Fan(new Vector2(0, -144), new Vector2[] { new(-half - 10, -128), new(half + 10, -128), new(0, -178) }, stone, line, 1.9f);
        v.Fan(new Vector2(0, -144), new Vector2[] { new(-half + 24, -132), new(half - 24, -132), new(0, -168) }, teal, line, 1.4f);
        MogPainter.DrawPom(v, PomShape.Round, Vg.Col(248, 206, 98), new Vector2(0, -148), 9, Ink(Craft.Gold), c.T);
        v.Ellipse(-38, -139, 11, 5.4f, Vg.Lighten(stone, 0.4f), line, 1.2f);
        v.Tri(-48, -139, -57, -145, -57, -133, Vg.Lighten(stone, 0.4f), line, 1.2f);
        v.Circle(-31, -140, 1.4f, line);
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(38 + (s * 7), -142, 6.4f, 5.4f, Vg.Lighten(stone, 0.4f), line, 1.2f);
            v.Ellipse(38 + (s * 5), -135, 4.4f, 3.6f, Vg.Lighten(stone, 0.4f), line, 1.2f);
        }

        v.Line(38, -146, 38, -132, line, 2.4f);
        if (snow)
        {
            v.Line(-half - 10, -129, 0, -180, Craft.White, 6);
            v.Line(half + 10, -129, 0, -180, Craft.White, 6);
        }

        // Escalinata, columnas y pancartas.
        for (var i = 0; i < 3; i++)
            Craft.Round(v, -62 - (i * 9), -4 + (i * 5), 62 + (i * 9), 3 + (i * 5), 2, Vg.Lighten(stone, 0.22f - (i * 0.1f)), line, 1.3f);
        foreach (var x in new[] { -half + 14, -46, 46, half - 14 })
        {
            Craft.Block(v, x - 9, -110, x + 9, -4, 2, Vg.Lighten(stone, 0.36f), 1.6f);
            for (var i = -1; i <= 1; i++)
                v.Line(x + (i * 4.4f), -102, x + (i * 4.4f), -10, Vg.WithAlpha(Vg.Darken(stone, 0.3f), 0.7f), 1.4f);
            Craft.Block(v, x - 13, -117, x + 13, -108, 2, stone, 1.5f);
            Craft.Block(v, x - 13, -8, x + 13, 0, 2, stone, 1.5f);
        }

        foreach (var s in new[] { -1, 1 })
        {
            var bx = s * ((half + 32) / 2f);
            var wave = MathF.Sin((c.T * 1.2f) + s) * 1.5f;
            var col = s < 0 ? Vg.Col(74, 128, 176) : Vg.Col(206, 122, 84);
            v.Fan(new Vector2(bx, -64), new Vector2[] { new(bx - 19, -102), new(bx + 19, -102), new(bx + 19 + wave, -30), new(bx + wave, -38), new(bx - 19 + wave, -30) }, col, Ink(col), 1.6f);
            if (s < 0)
            {
                v.Ellipse(bx, -68, 13, 7, Craft.Linen, Ink(col), 1.2f);
                v.Tri(bx - 11, -68, bx - 20, -75, bx - 20, -61, Craft.Linen, Ink(col), 1.2f);
                v.Circle(bx + 7, -69.6f, 1.6f, Ink(col));
            }
            else
            {
                foreach (var k in new[] { -1, 1 })
                {
                    v.Ellipse(bx + (k * 8), -73, 8, 8, Craft.Linen, Ink(col), 1.2f);
                    v.Ellipse(bx + (k * 6), -61, 5.4f, 5.4f, Craft.Linen, Ink(col), 1.2f);
                }

                v.Line(bx, -80, bx, -56, Ink(col), 3);
            }
        }

        BigDoor(c, v, 0, Vg.Col(92, 74, 88), Vg.Col(196, 164, 108), 50, 82);
    }

    private static void TheatreFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 16;
        var wall = Vg.Col(150, 104, 178);
        var red = Vg.Col(206, 62, 88);
        Wall(v, half, 122, wall, 0, 1);

        // Fachada curva con marquesina de bombillas.
        v.Fan(new Vector2(0, -140), new Vector2[] { new(-half - 6, -118), new(-half - 6, -146), new(-half * 0.72f, -150), new(-half * 0.6f, -182), new(-half * 0.3f, -192), new(0, -210), new(half * 0.3f, -192), new(half * 0.6f, -182), new(half * 0.72f, -150), new(half + 6, -146), new(half + 6, -118) }, Vg.Col(124, 82, 154), Ink(wall), 2);
        v.Fan(new Vector2(0, -140), new Vector2[] { new(-half * 0.62f, -132), new(-half * 0.5f, -174), new(-half * 0.24f, -183), new(0, -198), new(half * 0.24f, -183), new(half * 0.5f, -174), new(half * 0.62f, -132) }, Vg.Col(250, 214, 122), Ink(Craft.Gold), 1.6f);

        // Las dos caretas: contenta y triste.
        foreach (var s in new[] { -1, 1 })
        {
            var m = v.At(new Vector2(s * 22, -156), s * 0.16f);
            var col = s < 0 ? Craft.Linen : Vg.Col(206, 176, 236);
            m.Fan(new Vector2(0, 0), Craft.Soft(new(-15, -15), new(0, -12), new(15, -15), new(14, 5), new(0, 19), new(-14, 5)), col, Ink(col), 1.6f);
            foreach (var k in new[] { -1, 1 })
                m.Arc(k * 6, -2, 3.4f, 3, s < 0 ? 3.3f : 0.2f, s < 0 ? 6.1f : 2.9f, Craft.L, 2);
            m.Arc(0, s < 0 ? 5 : 12, 6, 5, s < 0 ? 0.2f : 3.4f, s < 0 ? 2.9f : 6, Craft.L, 2.2f);
        }

        if (snow)
        {
            v.Curve(-half * 0.6f, -184, -half * 0.3f, -196, 0, -212, Craft.White, 7);
            v.Curve(half * 0.6f, -184, half * 0.3f, -196, 0, -212, Craft.White, 7);
        }

        PomTop(c, v, 0, -208, Vg.Col(246, 130, 176));
        Craft.Block(v, -half - 12, -126, half + 12, -108, 3, red, 1.8f);
        for (var i = 0; i < 15; i++)
        {
            var x = -half - 4 + (i * (half + 4) * 2 / 14);
            var on = ((int)(c.T * 3) + i) % 3 != 0;
            v.Circle(x, -117, 3.8f, on ? Vg.Col(255, 240, 170) : Vg.Col(214, 170, 90), Ink(red), 1);
            if (on)
                Shine(v, x, -117, 3.4f, Vg.Col(255, 226, 140));
        }

        // Carteles y telón asomando por la puerta doble.
        foreach (var s in new[] { -1, 1 })
        {
            var x = s * half * 0.66f;
            Craft.Round(v, x - 23, -92, x + 23, -24, 2, Craft.Gold, Ink(Craft.Gold), 1.6f);
            v.Rect(x - 19, -88, x + 19, -28, s < 0 ? Vg.Col(60, 58, 110) : Vg.Col(236, 128, 130));
            if (s < 0)
            {
                v.Circle(x, -62, 14, Vg.Col(255, 236, 170));
                v.Line(x + 3, -54, x + 3, -74, Vg.Col(60, 58, 110), 3);
                v.Curve(x + 3, -74, x + 10, -72, x + 10, -64, Vg.Col(60, 58, 110), 2.6f);
                v.Ellipse(x - 1, -53, 5, 4, Vg.Col(60, 58, 110));
            }
            else
            {
                v.Circle(x, -54, 13, Craft.Linen, Ink(red), 1.4f);
                MogPainter.DrawPom(v, PomShape.Round, Vg.Col(246, 90, 100), new Vector2(x, -76), 6, Ink(red), c.T);
                v.Line(x, -67, x, -70, Craft.L, 2);
                v.Circle(x - 5, -55, 1.6f, Craft.L);
                v.Circle(x + 5, -55, 1.6f, Craft.L);
                v.Ellipse(x, -50, 3, 2, Vg.Col(236, 128, 130));
            }

            PlantPot(v, s * (half + 14), 4, 1.15f, Vg.Col(250, 214, 122), Vg.Col(98, 160, 104), Vg.Col(196, 150, 250));
        }

        v.Ellipse(0, -62, 40, 36, Craft.Gold, Ink(Craft.Gold), 1.6f);
        v.Rect(-40, -62, 40, 0, Craft.Gold);
        v.Ellipse(0, -61, 34, 31, Vg.Col(60, 32, 54));
        v.Rect(-34, -61, 34, 0, Vg.Col(60, 32, 54));
        foreach (var s in new[] { -1, 1 })
        {
            v.Fan(new Vector2(s * 26, -40), new Vector2[] { new(s * 34, -70), new(s * 6, -88), new(s * 12, -50), new(s * 24, -32), new(s * 20, -1), new(s * 34, -1) }, red, Ink(red), 1.4f);
            v.Curve(s * 28, -74, s * 27, -50, s * 30, -4, Vg.Darken(red, 0.28f), 1.8f);
            v.Line(s * 21, -30, s * 34, -34, Craft.Gold, 3);
        }

        Shine(v, 0, -34, 13, Vg.Col(255, 200, 140));
        Craft.Round(v, -48, -3, 48, 7, 3, Vg.Col(206, 200, 206), Ink(wall), 1.4f);
        v.Rect(-15, 0, 15, 15, Vg.Col(214, 70, 92));
        v.Line(-15, 0, -15, 15, Craft.Gold, 2);
        v.Line(15, 0, 15, 15, Craft.Gold, 2);
    }

    private static void PostFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 14;
        var wall = Vg.Col(176, 222, 212);
        var roof = Vg.Col(240, 146, 76);
        Wall(v, half, 110, wall, Vg.Col(250, 246, 234), 1);
        TopRoof(v, -106, half + 18, half * 0.44f, 60, roof, snow);

        // Un sobre enorme con sello de pompón, en el tejado.
        var e = v.At(new Vector2(0, -160), -0.05f + (MathF.Sin(c.T * 0.9f) * 0.015f));
        Craft.Round(e, -42, -30, 42, 26, 4, Craft.Linen, Craft.L, 2);
        e.Line(-41, 25, -8, -2, Vg.Col(206, 194, 180), 2);
        e.Line(41, 25, 8, -2, Vg.Col(206, 194, 180), 2);
        e.Fan(new Vector2(0, -20), new Vector2[] { new(-41, -29), new(41, -29), new(6, 4), new(-6, 4) }, Vg.Col(255, 254, 248), Craft.L, 1.7f);
        e.Circle(0, 2, 9.4f, Vg.Col(226, 76, 84), Ink(Vg.Col(226, 76, 84)), 1.6f);
        MogPainter.DrawPom(e, PomShape.Round, Vg.Col(250, 140, 140), new Vector2(0, 2), 4.4f, Ink(Vg.Col(226, 76, 84)), c.T);
        foreach (var s in new[] { -1, 1 })
        {
            var flap = 0.3f + (MathF.Sin(c.T * 3) * 0.16f);
            var w = e.At(new Vector2(s * 43, -8), s * -flap);
            for (var i = 0; i < 3; i++)
                w.Ellipse(s * (11 + (i * 5)), -7 + (i * 7), 14 - (i * 2.4f), 5.4f, Craft.White, Craft.L, 1.4f);
        }

        ShopWindow(c, v, -half * 0.42f, -28, 64, 44, Vg.Col(250, 246, 234), w =>
        {
            Craft.Block(w, -26, -15, -8, 0, 1.4f, Vg.Col(214, 164, 110), 1.3f);
            w.Line(-17, -15, -17, 0, Vg.Col(232, 92, 92), 2);
            Craft.Block(w, -22, -25, -11, -15, 1.4f, Vg.Col(196, 146, 96), 1.3f);
            Craft.Round(w, 6, -13, 26, 0, 1.4f, Craft.Linen, Craft.L, 1.2f);
            w.Line(6, -13, 16, -5, Craft.L, 1.1f);
            w.Line(26, -13, 16, -5, Craft.L, 1.1f);
        });
        Awning(v, (-half * 0.42f) - 42, (-half * 0.42f) + 42, -92, 18, Vg.Col(240, 146, 76), Craft.Linen);
        BigDoor(c, v, half * 0.52f, Vg.Col(64, 140, 142), Vg.Col(250, 246, 234));
        var sign = HangingSign(c, v, half - 6, -102, 1, Vg.Col(250, 232, 190));
        Craft.Round(sign, -12, -8, 12, 9, 1.6f, Craft.White, Craft.L, 1.5f);
        sign.Line(-12, -8, 0, 2, Craft.L, 1.5f);
        sign.Line(12, -8, 0, 2, Craft.L, 1.5f);

        // Buzón de la calle y paquetes.
        var box = v.At(new Vector2(half + 17, 5));
        var red = Vg.Col(226, 76, 74);
        Craft.Shadow(box, 0, 0, 14);
        Craft.Block(box, -10, -40, 10, 0, 3, red, 1.7f);
        box.Ellipse(0, -40, 11.6f, 8.4f, red, Ink(red), 1.7f);
        Craft.Round(box, -7, -35, 7, -31, 1.4f, Vg.Col(80, 34, 44));
        MogPainter.DrawPom(box, PomShape.Round, Craft.Linen, new Vector2(0, -19), 4.6f, Ink(red), c.T);
        Crate(c, b.X - half - 14, b.Y + 4, 27);
        var pk = v.At(new Vector2(-half - 13, -22));
        Craft.Block(pk, -10, -15, 9, 0, 1.6f, Vg.Col(222, 176, 122), 1.4f);
        pk.Line(-1, -15, -1, 0, Vg.Col(232, 92, 92), 2.2f);
    }

    // ---------------- Casas ----------------

    private static (uint Wall, uint Roof, uint Door, uint Frame, uint Shutter, int Kind) Style(string owner) => owner switch
    {
        "pukla" => (Vg.Col(255, 228, 184), Vg.Col(222, 118, 74), Vg.Col(206, 96, 70), Vg.Col(255, 248, 232), Vg.Col(130, 176, 100), 0),
        "mogferro" => (Vg.Col(170, 158, 156), Vg.Col(108, 84, 92), Vg.Col(150, 84, 58), Vg.Col(200, 184, 172), Vg.Col(176, 96, 74), 2),
        "momimo" => (Vg.Col(255, 206, 222), Vg.Col(158, 108, 196), Vg.Col(232, 112, 156), Vg.Col(255, 250, 252), Vg.Col(180, 134, 216), 1),
        "moppo" => (Vg.Col(240, 232, 252), Vg.Col(196, 82, 112), Vg.Col(126, 86, 164), Vg.Col(246, 208, 116), Vg.Col(196, 82, 112), 0),
        "kupalo" => (Vg.Col(206, 222, 240), Vg.Col(76, 104, 160), Vg.Col(142, 96, 70), Vg.Col(246, 240, 226), Vg.Col(94, 122, 176), 0),
        "relikupo" => (Vg.Col(216, 214, 200), Vg.Col(82, 134, 134), Vg.Col(96, 78, 92), Vg.Col(206, 170, 108), Vg.Col(98, 150, 148), 2),
        "pomkin" => (Vg.Col(190, 234, 212), Vg.Col(246, 158, 88), Vg.Col(70, 150, 150), Vg.Col(255, 252, 242), Vg.Col(246, 158, 88), 1),
        _ => (Vg.Col(206, 158, 108), Vg.Col(112, 142, 84), Vg.Col(140, 86, 58), Vg.Col(236, 206, 160), Vg.Col(128, 156, 92), 1),
    };

    private static void HouseFront(Ctx c, TownBuilding b, bool snow)
    {
        var owner = b.Owner ?? "mogtaro";
        var (wall, roof, door, frame, shutter, kind) = Style(owner);
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 8;
        var h = owner == "moppo" ? 104f : 92f;
        var seed = (int)b.X;

        // Chimenea.
        var brick = Vg.Mix(Vg.Col(180, 122, 106), wall, 0.3f);
        Smoke(v, half * 0.5f, -h - 66, c.T + seed, 1.3f);
        Craft.Block(v, (half * 0.5f) - 9, -h - 62, (half * 0.5f) + 9, -h - 10, 1.6f, brick, 1.4f);
        Craft.Block(v, (half * 0.5f) - 12, -h - 67, (half * 0.5f) + 12, -h - 59, 1.6f, Vg.Lighten(brick, 0.2f), 1.4f);

        Wall(v, half, h, wall, kind == 2 ? 0 : Vg.Mix(Vg.Darken(wall, 0.4f), Vg.Col(150, 100, 70), 0.5f), kind);
        TopRoof(v, -h + 4, half + 15, half * 0.4f, 56, roof, snow);

        // Buhardilla con ventana redonda.
        v.Circle(0, -h - 20, 14, Vg.Lighten(wall, 0.2f), Ink(roof), 1.6f);
        v.Circle(0, -h - 20, 9.6f, Vg.Mix(Vg.Col(126, 170, 206), Warm, c.Night), Ink(roof), 1);
        v.Line(-9.6f, -h - 20, 9.6f, -h - 20, frame, 1.6f);
        v.Line(0, -h - 29.6f, 0, -h - 10.4f, frame, 1.6f);
        Shine(v, 0, -h - 20, 6, Warm);

        // Puerta a un lado y ventana al otro (cambia de lado según la casa).
        var side = owner is "mogferro" or "kupalo" or "pomkin" or "moppo" ? -1 : 1;
        Panes(c, v, side * -half * 0.46f, -26, 34, 38, frame, shutter, seed);
        BigDoor(c, v, 0, door, frame, 40, 70);
        Panes(c, v, side * half * 0.66f, -30, 19, 30, frame, 0, seed + 1, true);

        // Lo que delata a cada vecino.
        switch (owner)
        {
            case "pukla":
                // Ristras de ajos y hierbas, y un huertecillo de macetas.
                for (var i = 0; i < 5; i++)
                {
                    v.Line(-half + 3, -h + 12 + (i * 8), -half + 3, -h + 20 + (i * 8), Vg.Col(180, 150, 100), 2);
                    Orb(v, -half + 3 + (i % 2 == 0 ? -4 : 4), -h + 18 + (i * 8), 5, 4.6f, Vg.Col(250, 240, 226), 1.1f);
                }

                PlantPot(v, -half - 13, 4, 1.1f, Vg.Col(222, 118, 74), Vg.Col(96, 166, 90), Vg.Col(236, 84, 84));
                PlantPot(v, half + 13, 4, 0.95f, Vg.Col(246, 196, 104), Vg.Col(110, 176, 96), Vg.Col(255, 210, 90));
                break;
            case "mogferro":
                // Herradura en la puerta, leña y un peluche asomado.
                v.Arc(0, -80, 8, 8, 0.6f, 5.7f - 3.2f, Vg.Col(196, 204, 222), 3.6f);
                for (var i = 0; i < 6; i++)
                {
                    var (x, y) = (half + 7 + (i % 3 * 11) - (i / 3 * -5.5f), -5 - (i / 3 * 9.4f));
                    v.Circle(x, y, 5.6f, Vg.Col(222, 172, 118), Vg.Col(120, 78, 54), 1.5f);
                    v.Circle(x, y, 2.6f, Vg.Col(196, 140, 92));
                }

                Anvil(v, -half - 16, 3, 0.85f);
                break;
            case "momimo":
                // Nota musical en la veleta y guirnalda de luces.
                v.Line(-half * 0.3f, -h - 54, -half * 0.3f, -h - 84, Craft.L, 2.6f);
                var note = v.At(new Vector2(-half * 0.3f, -h - 88), MathF.Sin(c.T * 0.8f) * 0.3f);
                note.Ellipse(-5, 2, 5, 4, Craft.Gold, Craft.L, 1.4f);
                note.Ellipse(9, -1, 5, 4, Craft.Gold, Craft.L, 1.4f);
                note.Line(-1, 1, -1, -16, Craft.L, 2.4f);
                note.Line(13, -2, 13, -19, Craft.L, 2.4f);
                note.Line(-1, -16, 13, -19, Craft.L, 4);
                Garland(c, v, -half - 6, half + 6, -h + 10, 12);
                PlantPot(v, half + 12, 4, 1, Vg.Col(180, 134, 216), Vg.Col(108, 172, 110), Vg.Col(255, 150, 190));
                break;
            case "moppo":
                // Corona, león de seto... con pompón y farolitos.
                var k = v.At(new Vector2(0, -h - 54), 0, 0.62f);
                k.Fan(new Vector2(0, -6), new Vector2[] { new(-22, 0), new(-26, -21), new(-12, -11), new(0, -28), new(12, -11), new(26, -21), new(22, 0) }, Craft.Gold, Ink(Craft.Gold), 2.2f);
                Craft.Knob(k, 0, -31, 5, Vg.Col(120, 190, 240));
                foreach (var s in new[] { -1, 1 })
                {
                    var leaf = snow ? Vg.Col(206, 224, 226) : Vg.Col(98, 164, 92);
                    Craft.Pot(v, s * (half + 14), 4, 9, 7, 12, Craft.Gold);
                    Foliage(v, s * (half + 14), -20, 13, leaf, 3 + s, c.T);
                    Foliage(v, s * (half + 14), -40, 9, Vg.Lighten(leaf, 0.08f), 5 + s, c.T);
                    MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 84, 100), new Vector2(s * (half + 14), -54), 5, Ink(Vg.Col(236, 84, 100)), c.T);
                }

                break;
            case "kupalo":
                // Observatorio: cúpula con telescopio y libros en el alféizar.
                v.Ellipse(half * -0.34f, -h - 50, 24, 22, Vg.Col(120, 150, 200), Ink(roof), 1.7f);
                v.Rect((half * -0.34f) - 25, -h - 50, (half * -0.34f) + 25, -h - 40, Vg.Col(150, 176, 216), Ink(roof), 1.5f);
                v.Curve((half * -0.34f) - 15, -h - 62, (half * -0.34f) - 8, -h - 70, half * -0.34f, -h - 71, Vg.Col(255, 255, 255, 170), 2.4f);
                var tube = v.At(new Vector2((half * -0.34f) + 4, -h - 62), 0.9f + (MathF.Sin(c.T * 0.3f) * 0.12f));
                Craft.Block(tube, -5, -34, 5, 4, 1.6f, Craft.Gold, 1.5f);
                Craft.Block(tube, -7, -40, 7, -32, 1.6f, Vg.Col(94, 122, 176), 1.5f);
                for (var i = 0; i < 4; i++)
                    Craft.Block(v, half + 5, -5 - (i * 6), half + 25 - (i % 2 * 4), 1 - (i * 6), 1.2f, new[] { Vg.Col(206, 92, 92), Vg.Col(92, 142, 196), Vg.Col(236, 190, 96), Vg.Col(112, 168, 112) }[i], 1.2f);
                break;
            case "relikupo":
                // Jarrones y una vasija rota pegada con mimo.
                foreach (var (x, col, s) in new[] { (-half - 14f, Vg.Col(196, 118, 84), 1.25f), (half + 13f, Vg.Col(96, 150, 170), 1f) })
                {
                    var p = v.At(new Vector2(x, 4), 0, s);
                    Craft.Shadow(p, 0, 0, 12);
                    p.Fan(new Vector2(0, -14), Craft.Soft(new(-6, 0), new(-12, -14), new(-6, -26), new(-7, -31), new(7, -31), new(6, -26), new(12, -14), new(6, 0)), col, Ink(col), 1.6f);
                    p.Line(-11, -17, 11, -17, Craft.Linen, 2.6f);
                    for (var i = 0; i < 4; i++)
                        p.Tri(-9 + (i * 5), -11, -5 + (i * 5), -11, -7 + (i * 5), -15, Craft.Linen);
                    p.Curve(-2, -29, 3, -22, -1, -18, Craft.Gold, 1.2f);
                }

                Craft.Round(v, -24, -88, 24, -76, 2, Craft.Gold, Ink(Craft.Gold), 1.4f);
                for (var i = 0; i < 5; i++)
                    v.Line(-17 + (i * 8), -84.6f, -13 + (i * 8), -79.4f, Ink(Craft.Gold), 1.6f);
                break;
            case "pomkin":
                // Buzón repleto y una bici apoyada.
                var m = v.At(new Vector2(-half - 13, 4));
                Craft.Wood(m, -3, -26, 3, 0, Craft.Walnut, 1, true, 1.3f);
                Craft.Block(m, -14, -46, 14, -26, 6, Vg.Col(246, 158, 88), 1.6f);
                Craft.Round(m, -10, -54, 6, -40, 1.2f, Craft.White, Craft.L, 1.2f);
                Craft.Round(m, -3, -51, 12, -39, 1.2f, Craft.Linen, Craft.L, 1.2f);
                m.Rect(-13, -40, 13, -28, Vg.Col(246, 158, 88));
                m.Line(14, -38, 20, -46, Vg.Col(226, 76, 74), 3.4f);
                Bicycle(v.At(new Vector2(half + 22, 5)));
                break;
            default:
                // Mogtaro: banderín con un mapa, escudo y mochila.
                v.Line(half * -0.3f, -h - 50, half * -0.3f, -h - 92, Craft.L, 3);
                var wave = MathF.Sin(c.T * 2.6f) * 3;
                v.Fan(new Vector2((half * -0.3f) + 16, -h - 78), new Vector2[] { new(half * -0.3f, -h - 92), new((half * -0.3f) + 34, -h - 88 + wave), new((half * -0.3f) + 26, -h - 78 + wave), new((half * -0.3f) + 34, -h - 68 + wave), new(half * -0.3f, -h - 68) }, Vg.Col(232, 92, 84), Ink(Vg.Col(232, 92, 84)), 1.5f);
                v.Star((half * -0.3f) + 12, -h - 79 + (wave * 0.4f), 6, Craft.Linen);
                var sh = v.At(new Vector2(half + 12, 4), 0.16f);
                sh.Fan(new Vector2(0, -20), Craft.Soft(new(-15, -36), new(0, -40), new(15, -36), new(14, -14), new(0, 0), new(-14, -14)), Vg.Col(94, 150, 206), Craft.L, 1.7f);
                sh.Line(0, -38, 0, -3, Craft.Gold, 3);
                sh.Line(-13, -24, 13, -24, Craft.Gold, 3);
                Barrel(new Ctx(c, c.P(b.X - half - 14, b.Y + 4), 1.15f), 0, 0);
                break;
        }
    }

    private static void Bicycle(Vg v)
    {
        Craft.Shadow(v, 0, 0, 24);
        foreach (var x in new[] { -14, 14 })
        {
            v.Circle(x, -11, 10, 0, Craft.L, 3);
            v.Circle(x, -11, 10, 0, Vg.Col(120, 124, 140), 1.3f);
            for (var i = 0; i < 4; i++)
            {
                var (s, c) = MathF.SinCos(i * MathF.PI / 4);
                v.Line(x - (c * 9), -11 - (s * 9), x + (c * 9), -11 + (s * 9), Vg.Col(170, 176, 190, 180), 0.8f);
            }
        }

        var col = Vg.Col(70, 160, 156);
        v.Line(-14, -11, -4, -26, col, 2.8f);
        v.Line(-4, -26, 10, -26, col, 2.8f);
        v.Line(-14, -11, 1, -11, col, 2.8f);
        v.Line(1, -11, 10, -26, col, 2.8f);
        v.Line(1, -11, -4, -26, col, 2.8f);
        v.Line(14, -11, 9, -32, col, 2.8f);
        v.Line(4, -33, 13, -34, Craft.L, 2.6f);
        v.Ellipse(-5, -29, 6, 2.4f, Vg.Col(150, 90, 60), Craft.L, 1.1f);
        Craft.Block(v, 11, -31, 25, -20, 2, Vg.Col(222, 172, 112), 1.2f);
    }

    /// <summary>Guirnalda de bombillas de colores.</summary>
    private static void Garland(Ctx c, Vg v, float x0, float x1, float y, float sag)
    {
        v.Curve(x0, y, (x0 + x1) / 2, y + (sag * 2), x1, y, Vg.Col(90, 70, 90), 1.3f);
        var n = (int)((x1 - x0) / 16);
        for (var i = 1; i < n; i++)
        {
            var f = i / (float)n;
            var (x, py) = (x0 + ((x1 - x0) * f), y + (4 * f * (1 - f) * sag) + 3.4f);
            var col = Vg.Hsv(i * 0.17f, 0.5f, 1);
            v.Ellipse(x, py, 2.8f, 3.8f, col, Vg.WithAlpha(Ink(col), 0.8f), 0.9f);
            if (i % 2 == 0)
                Shine(v, x, py, 2.8f, col);
        }
    }

    // ---------------- Lo que lleva a otras pantallas ----------------

    /// <summary>Tu casa: la choza de moogle, en grande, con cartel de corazón.</summary>
    private static void HomeFront(Ctx c, TownBuilding b, bool snow)
    {
        MogHut(c, b.X, b.Y, 2.1f);
        var v = Stand(c, b.X, b.Y);
        if (snow)
        {
            // La nieve se queda en lo alto y en los hombros de cada capa de paja, pegada al tejado.
            var u = Stand(c, b.X, b.Y, 2.1f);
            var (white, edge) = (Vg.Col(248, 252, 255), Vg.Col(176, 196, 220));
            for (var r = 0; r < 2; r++)
            {
                var (w, y) = (37 - (r * 10.5f), -33 - (r * 9));
                foreach (var side in new[] { -1, 1 })
                {
                    var p = new List<Vector2>();
                    for (var i = 0; i <= 5; i++)
                    {
                        var (sn, cs) = MathF.SinCos(0.2f + (i * 0.13f));
                        p.Add(new Vector2(side * cs * (w + 0.8f), y - (sn * 16)));
                    }

                    for (var i = 5; i >= 0; i--)
                    {
                        var (sn, cs) = MathF.SinCos(0.2f + (i * 0.13f));
                        p.Add(new Vector2(side * ((cs * w) - 2.4f), y - (sn * 15) + (i % 2 == 0 ? 5.4f : 3)));
                    }

                    u.Fan((p[2] + p[3] + p[8] + p[9]) / 4, p.ToArray(), white, edge, 0.8f);
                }
            }

            var top = new List<Vector2>();
            for (var i = 0; i <= 10; i++)
            {
                var (sn, cs) = MathF.SinCos(0.42f + (i * (MathF.PI - 0.84f) / 10));
                top.Add(new Vector2(-cs * 16.8f, -51 - (sn * 16.4f)));
            }

            for (var i = 0; i <= 6; i++)
                top.Add(new Vector2(14 - (i * 28 / 6f), i % 2 == 0 ? -56.5f : -53));
            u.Fan(new Vector2(0, -60), top.ToArray(), white, edge, 0.8f);
        }

        PlantPot(v, -72, 5, 1.2f, Vg.Col(236, 110, 110), Vg.Col(104, 172, 96), Vg.Col(255, 214, 100));
        var s = v.At(new Vector2(74, 6));
        Craft.Shadow(s, 0, 0, 14);
        Craft.Wood(s, -3, -40, 3, 0, Craft.Walnut, 1, true, 1.4f);
        Craft.Wood(s, -20, -54, 20, -28, Craft.Oak, 5, false, 1.6f);
        s.Heart(0, -43, 9, Vg.Col(236, 92, 104));
        Craft.Round(v, -17, 6, 17, 13, 2, Vg.Col(232, 128, 120), Ink(Vg.Col(232, 128, 120)), 1);
    }

    /// <summary>La puerta del huerto: arco con rosas, valla y un espantapájaros moogle.</summary>
    private static void GardenFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var soil = Vg.Col(146, 102, 76);
        const float half = 90;

        // La hierba segada del corral y la valla del fondo (la que tengas puesta en el huerto).
        Craft.Round(v, -half, -82, half, 3, 12, snow ? Vg.Col(227, 237, 243) : Vg.Col(112, 176, 92, 170));
        if (snow)
        {
            // Montoncitos de nieve y alguna brizna que asoma.
            for (var i = 0; i < 9; i++)
            {
                var (x, y) = (-half + 12 + (i * 21), -34 - (i % 3 * 17));
                v.Ellipse(x, y, 11, 2.6f, Vg.Col(246, 251, 255));
                v.Line(x + 6, y - 1, x + 7, y - 5, Vg.Col(132, 170, 128), 1.2f);
                v.Line(x + 6, y - 1, x + 4, y - 4, Vg.Col(132, 170, 128), 1.2f);
            }
        }

        // El camino sigue por dentro, entre los bancales.
        var earth = snow ? Vg.Col(216, 206, 200) : Vg.Col(228, 206, 168);
        Craft.Round(v, -20, -72, 20, 5, 9, Vg.Darken(earth, 0.2f));
        Craft.Round(v, -17.5f, -70, 17.5f, 6, 8, earth);
        for (var k = 0; k < 4; k++)
            YardSlab(v, k % 2 == 0 ? 2.5f : -2.5f, -6 - (k * 17), snow, k);

        var fence = Yard?.Data.Decor.GetValueOrDefault(GardenSlot.Fence) ?? "gdec_fence_white";
        GardenPainter.Fence(v.At(new Vector2(0, -80), 0, 0.72f), fence, -half / 0.72f, half / 0.72f, 0, c.T, false);

        // Tus parcelas, con lo que tienes plantado de verdad.
        var plots = Yard?.Data.Plots;
        for (var row = 0; row < 2; row++)
        {
            // Dos bancales de tierra por fila, con el paso en medio.
            var y = row == 0 ? -52 : -21;
            foreach (var s in new[] { -1, 1 })
            {
                var (x0, x1) = s < 0 ? (-half + 5, -25f) : (25f, half - 5);
                Craft.Round(v, x0, y - 6, x1, y + 8, 5, Vg.Darken(soil, 0.32f));
                Craft.Round(v, x0, y - 7, x1, y + 5.6f, 5, Vg.Darken(soil, 0.12f), Ink(soil), 1.1f);
                for (var i = 0; i < 3; i++)
                    v.Line(x0 + 6, y - 4 + (i * 4), x1 - 6, y - 4 + (i * 4), Vg.WithAlpha(Vg.Darken(soil, 0.3f), 0.5f), 1);
            }

            for (var k = 0; k < 6; k++)
            {
                // Las seis primeras van delante, como en el huerto.
                var i = row == 0 ? k + 6 : k;
                var p = plots != null && i < plots.Count ? plots[i] : null;
                var at = new Vector2(k < 3 ? -half + 15 + (k * 20) : half - 15 - ((5 - k) * 20), y);
                v.Ellipse(at.X, at.Y - 0.4f, 8.6f, 4, p?.Water > 0.25f ? Vg.Darken(soil, 0.3f) : Vg.Lighten(soil, 0.1f));
                if (p == null || GardenCatalog.Get(p.Crop) is not { } crop)
                    continue;
                GardenPainter.Plant(v.At(at, 0, 0.42f), crop, p, GardenSim.Stage(p, crop), c.T + i);

            }
        }

        // Valla de delante y arco en medio, con el letrero.
        var g = v.At(new Vector2(0, 3), 0, 0.56f);
        GardenPainter.Fence(g, fence, -half / 0.56f, -27 / 0.56f, 0, c.T, false);
        GardenPainter.Fence(g, fence, 27 / 0.56f, half / 0.56f, 0, c.T, false);
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * 24) - 3.4f, -70, (s * 24) + 3.4f, 4, Craft.Walnut, 1.4f, true, 1.5f);
        v.Arc(0, -68, 24, 24, MathF.PI, MathF.Tau, Craft.L, 7);
        v.Arc(0, -68, 24, 24, MathF.PI, MathF.Tau, Craft.Walnut, 4.4f);
        for (var i = 0; i <= 12; i++)
        {
            var (sn, cs) = MathF.SinCos(MathF.PI + (i * MathF.PI / 12));
            var (x, y) = (cs * 25, -68 + (sn * 25));
            v.Ellipse(x, y, 6, 4.4f, Vg.Col(104, 172, 92), Vg.Col(66, 122, 66), 1);
            if (i % 2 == 0)
                MogPainter.Blossom(v, x, y - 1, 4, i % 4 == 0 ? Vg.Col(250, 130, 160) : Vg.Col(255, 220, 120), Craft.Gold, Vg.Col(150, 80, 90, 160));
        }

        Craft.Wood(v, -21, -84, 21, -66, Craft.Oak, 3, false, 1.4f);
        var w = v.At(new Vector2(0, -75), 0, 0.42f);
        w.Origin += new Vector2(0, 4 * w.Scale);
        GardenPainter.Produce(w, "coerthas_carrot", c.T);
    }

    /// <summary>El huerto del jugador: en el pueblo se ve detrás de su casa tal como está.</summary>
    internal static GardenSim? Yard { get; set; }

    /// <summary>El paso a los Bosques Moguris: dos árboles que se dan la mano y un cartel con una mariposa.</summary>
    private static void WoodsFront(Ctx c, TownBuilding b)
    {
        var look = Seasonal();
        var v = Stand(c, b.X, b.Y);
        v.Ellipse(0, -30, 34, 46, Vg.Col(44, 74, 60, 170));
        v.Ellipse(0, -28, 26, 38, Vg.Col(30, 54, 48, 200));
        v.Poly(new Vector2[] { new(-13, -26), new(13, -26), new(30, 14), new(-30, 14) }, Vg.Col(212, 188, 146));
        Shine(v, 0, -30, 11, Vg.Col(190, 255, 170));
        var bark = Vg.Col(134, 94, 72);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 42, 4, s * 48, -58, s * 14, -108, Craft.L, 17);
            v.Curve(s * 42, 4, s * 48, -58, s * 14, -108, bark, 13.4f);
            v.Curve(s * 39, 0, s * 45, -56, s * 16, -100, Vg.Lighten(bark, 0.2f), 3);
            foreach (var k in new[] { -1, 1 })
                v.Curve(s * 42, -4, (s * 42) + (k * 7), 2, (s * 42) + (k * 15), 6, bark, 6);
            Foliage(v, s * 40, -112, 25, Vg.Darken(look.Leaf, 0.1f), 3 + s, c.T);
        }

        Foliage(v, 0, -126, 30, look.Leaf, 9, c.T);
        for (var i = 0; i < 5; i++)
        {
            var x = -24 + (i * 12);
            v.Curve(x, -104, x + 2, -92, x + (MathF.Sin(c.T + i) * 2), -80 - (i % 2 * 9), Vg.Col(96, 156, 84), 2);
            v.Circle(x + (MathF.Sin(c.T + i) * 2), -79 - (i % 2 * 9), 2.6f, Vg.Col(255, 236, 150));
            Shine(v, x, -79 - (i % 2 * 9), 2.6f, Vg.Col(200, 255, 150));
        }

        var sign = v.At(new Vector2(0, -92));
        Craft.Wood(sign, -22, -12, 22, 12, Craft.Oak, 4, false, 1.6f);
        var flap = 0.6f + (0.4f * MathF.Abs(MathF.Sin(c.T * 3)));
        foreach (var s in new[] { -1, 1 })
        {
            sign.Ellipse(s * 7 * flap, -3, 7 * flap, 6, Vg.Col(250, 170, 84), Craft.L, 1.3f);
            sign.Ellipse(s * 5 * flap, 5, 5 * flap, 4.4f, Vg.Col(252, 206, 110), Craft.L, 1.2f);
        }

        sign.Line(0, -7, 0, 8, Craft.L, 2.6f);
    }

    /// <summary>El embarcadero del Lago Moguri: agua, pasarela y un cartel con un pez.</summary>
    private static void LakeFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var water = Vg.Mix(Vg.Col(56, 84, 150), snow ? Vg.Col(150, 204, 230) : Vg.Col(96, 184, 226), 0.35f + (0.65f * c.Day));
        var sand = snow ? Vg.Col(206, 212, 222) : Vg.Col(222, 196, 146);

        // La cala: un recodo del río, con su orilla de arena, que se junta con él por la derecha.
        Vector2[] Shore(float grow)
        {
            var p = new Vector2[28];
            for (var i = 0; i <= 25; i++)
            {
                var a = -1.571f + (i * MathF.PI / 25);
                var (sn, cs) = MathF.SinCos(a);
                p[i] = new Vector2(34 - (cs * (128 + grow + (MathF.Sin(a * 5) * 4))), 8 + (sn * (58 + (grow * 0.7f) + (MathF.Cos(a * 7) * 1.6f))));
            }

            p[26] = new Vector2(grow > 0 ? 122 : 146, p[25].Y);
            p[27] = new Vector2(grow > 0 ? 122 : 146, p[0].Y);
            return p;
        }

        var heart = new Vector2(40, 8);
        v.Fan(heart, Shore(11), Vg.Darken(sand, 0.2f));
        v.Fan(heart, Shore(9), sand);
        v.Fan(heart, Shore(1.6f), Vg.Darken(water, 0.34f));
        v.Fan(heart, Shore(0), water);
        var rim = Shore(-3);
        for (var i = 1; i <= 16; i++)
            v.Line(rim[i - 1].X, rim[i - 1].Y + 2, rim[i].X, rim[i].Y + 2, Vg.WithAlpha(Vg.Darken(water, 0.3f), 0.5f), 5);
        rim = Shore(-9);
        for (var i = 2; i <= 17; i++)
        {
            if (i % 4 != 0)
                v.Line(rim[i - 1].X, rim[i - 1].Y + 4 + MathF.Sin((c.T * 1.6f) + i), rim[i].X, rim[i].Y + 4 + MathF.Sin((c.T * 1.6f) + i + 1), Vg.Col(255, 255, 255, 130), 1.5f);
        }

        // Piedras y conchas en la arena.
        foreach (var (x, y, r) in new[] { (-101f, 2f, 7f), (-96f, 13f, 5f), (-74f, -39f, 4.4f), (60f, -53f, 6f), (72f, -54f, 4.4f), (104f, -52f, 7f) })
            Orb(v, x, y, r, r * 0.68f, snow ? Vg.Col(222, 228, 238) : Vg.Col(180, 172, 172), 1);

        // Sombras de peces que dan vueltas, y ondas.
        for (var i = 0; i < 3; i++)
        {
            var a = (c.T * (0.34f + (i * 0.07f))) + (i * 2.1f);
            var (sn, cs) = MathF.SinCos(a);
            var at = new Vector2((i == 1 ? 82 : -58) + (cs * (i == 1 ? 26 : 17)), (i == 1 ? 24 : 4) + (sn * 9));
            var way = MathF.Sign(-sn) == 0 ? 1 : MathF.Sign(-sn);
            var shade = Vg.WithAlpha(Vg.Darken(water, 0.5f), 0.55f);
            v.Ellipse(at.X, at.Y, 7.4f, 2.7f, shade);
            v.Tri(at.X - (way * 6), at.Y, at.X - (way * 11.5f), at.Y - 3, at.X - (way * 11.5f), at.Y + 3, shade);
        }

        for (var i = 0; i < 3; i++)
        {
            var k = ((c.T * 0.28f) + (i / 3f)) % 1;
            v.Ellipse(-47, 17, 4 + (k * 20), 1.6f + (k * 7), 0, Vg.Col(255, 255, 255, (int)(150 * (1 - k))), 1.2f);
        }

        // Nenúfares; en invierno, placas de hielo.
        foreach (var (x, y, r, flower) in new[] { (-72f, -14f, 9f, true), (-52f, -22f, 6.4f, false), (-84f, 6f, 6.8f, false), (108f, -20f, 9f, true), (92f, -28f, 6, false) })
        {
            var bob = MathF.Sin((c.T * 1.1f) + x) * 0.8f;
            if (snow)
            {
                v.Poly(new Vector2[] { new(x - r, y + bob), new(x - (r * 0.3f), y - (r * 0.5f) + bob), new(x + (r * 0.8f), y - (r * 0.36f) + bob), new(x + r, y + (r * 0.2f) + bob), new(x, y + (r * 0.5f) + bob) }, Vg.Col(236, 246, 252), Vg.Col(170, 200, 222), 1);
                continue;
            }

            v.Ellipse(x, y + bob, r, r * 0.48f, Vg.Col(98, 170, 100), Vg.Col(58, 112, 76), 1.1f);
            v.Tri(x, y + bob, x + r + 1, y + bob - 2, x + r, y + bob + 2.4f, water);
            if (flower)
                MogPainter.Blossom(v, x - 2, y + bob - 3, 4.6f, Vg.Col(255, 190, 212), Craft.Gold, Vg.Col(190, 100, 140));
        }

        LakeHut(c, v.At(new Vector2(-68, -40)), snow);
        LakeJetty(c, v, water, snow);
        LakeBoat(c, v.At(new Vector2(66, 6 + (MathF.Sin(c.T * 1.3f) * 1.3f)), MathF.Sin(c.T * 0.9f) * 0.03f), water, snow);

        // Un patito que va y viene.
        var swim = MathF.Sin(c.T * 0.3f);
        var duck = v.At(new Vector2(-64 + (swim * 14), 3 + (MathF.Sin(c.T * 1.7f) * 0.8f)), 0, 0.9f);
        var to = MathF.Cos(c.T * 0.3f) >= 0 ? 1 : -1;
        var down = Vg.Col(255, 216, 96);
        duck.Ellipse(0, 1.6f, 11, 3, Vg.Col(255, 255, 255, 110));
        duck.Ellipse(0, -2, 8.4f, 5, down, Ink(down), 1.2f);
        duck.Tri(-to * 6, -4, -to * 11, -8, -to * 8, -1, down, Ink(down), 1);
        duck.Circle(to * 6, -9, 4.6f, down, Ink(down), 1.2f);
        duck.Tri(to * 10, -10, to * 14.6f, -8.4f, to * 10, -7, Vg.Col(244, 142, 70), Ink(Vg.Col(244, 142, 70)), 0.9f);
        duck.Circle(to * 7.2f, -10, 0.9f, Craft.L);
        duck.Curve(-to * 3, -3, to * 1, 0, to * 4, -3, Vg.Darken(down, 0.2f), 1.3f);

        // Juncos de la orilla.
        foreach (var (x, y, n) in new[] { (-98f, 24f, 4), (94f, -44f, 4), (44f, -45f, 3) })
        {
            for (var i = 0; i < n; i++)
            {
                var sway = MathF.Sin(c.T + i + x) * 2;
                var px = x + (i * 5);
                var h = 28 + (i * 37 % 13);
                v.Curve(px, y, px, y - (h * 0.6f), px + 2 + sway, y - h, snow ? Vg.Col(150, 170, 128) : Vg.Col(108, 158, 88), 2.1f);
                v.Curve(px + 1, y, px + 4, y - (h * 0.3f), px + 7 + sway, y - (h * 0.52f), snow ? Vg.Col(168, 186, 148) : Vg.Col(132, 182, 100), 1.8f);
                if (i % 2 == 0)
                    v.Ellipse(px + 2 + sway, y - h - 1, 2.4f, 6, Vg.Col(146, 94, 60), Craft.L, 0.9f);
                if (snow && i % 2 == 0)
                    v.Ellipse(px + 2 + sway, y - h - 6.4f, 2.4f, 1.8f, Craft.White);
            }
        }

        LakeArch(c, v.At(new Vector2(0, -50)), snow);
    }

    /// <summary>La caseta de los cebos: tejado azul, ventana con mostrador, salvavidas y las cañas apoyadas.</summary>
    private static void LakeHut(Ctx c, Vg v, bool snow)
    {
        var wall = Vg.Col(196, 146, 104);
        Craft.Shadow(v, 0, 1, 34);
        for (var i = 0; i < 5; i++)
            Craft.Wood(v, -25 + (i * 10), -42, -15 + (i * 10), 0, i % 2 == 0 ? wall : Vg.Darken(wall, 0.07f), 0.6f, true, 1);
        Craft.Wood(v, -27, -4, 27, 1, Craft.Walnut, 1, false, 1.2f);
        TopRoof(v, -40, 33, 13, 26, Vg.Col(92, 140, 186), snow);

        // La ventana, con su luz y su mostrador.
        Craft.Round(v, -19, -35, 5, -16, 2, Vg.Mix(Vg.Col(84, 70, 84), Vg.Col(255, 214, 130), c.Night), Craft.L, 1.4f);
        foreach (var (x, col) in new[] { (-14f, Vg.Col(240, 120, 120)), (-7f, Vg.Col(120, 200, 150)), (0f, Vg.Col(250, 200, 96)) })
        {
            Craft.Round(v, x - 2.4f, -23, x + 2.4f, -16.6f, 1, col, Ink(col), 0.9f);
            Craft.Round(v, x - 1.6f, -25, x + 1.6f, -23, 0.6f, Craft.White, Ink(col), 0.7f);
        }

        Craft.Wood(v, -22, -17, 8, -13, Craft.Oak, 1, false, 1.2f);
        Awning(v, -21, 7, -37, 8, Vg.Col(255, 250, 240), Vg.Col(232, 104, 104));
        Shine(v, -7, -25, 8, Warm);

        // El salvavidas.
        v.Circle(16.6f, -25, 7, Craft.White, Craft.L, 1.2f);
        for (var i = 0; i < 4; i++)
        {
            var (sn, cs) = MathF.SinCos(0.785f + (i * MathF.PI / 2));
            v.Line(16.6f + (cs * 3.6f), -25 + (sn * 3.6f), 16.6f + (cs * 6.4f), -25 + (sn * 6.4f), Vg.Col(232, 96, 96), 3.2f);
        }

        v.Circle(16.6f, -25, 3, Vg.Darken(wall, 0.2f), Craft.L, 1);

        // Cañas apoyadas y un cubo con la pesca.
        v.Line(-31, 1, -24, -50, Vg.Col(150, 100, 62), 2);
        v.Line(-34, 1, -31, -46, Vg.Col(186, 134, 84), 2);
        v.Circle(-30, -8, 2.6f, Vg.Col(150, 156, 172), Craft.L, 0.9f);
        v.Circle(-33.6f, -7, 2.4f, Vg.Col(222, 110, 110), Craft.L, 0.9f);
        var tin = Vg.Col(148, 176, 200);
        v.Ellipse(-14.6f, -10, 3, 5, Vg.Col(120, 186, 226), Craft.L, 1);
        v.Tri(-14.6f, -13, -18.4f, -18.6f, -11, -18.6f, Vg.Col(120, 186, 226), Craft.L, 1);
        v.Ellipse(-9, -9, 2.8f, 4.6f, Vg.Col(246, 160, 110), Craft.L, 1);
        v.Tri(-9, -12, -12, -16.6f, -5.6f, -16.6f, Vg.Col(246, 160, 110), Craft.L, 1);
        v.Poly(new Vector2[] { new(-20, -9), new(-4, -9), new(-6, 3), new(-18, 3) }, tin, Ink(tin), 1.3f);
        v.Line(-19.4f, -5, -4.6f, -5, Vg.Darken(tin, 0.25f), 1.4f);
    }

    /// <summary>El embarcadero de tablas, que baja al agua, con la silla y el cubo de quien pesca en la punta.</summary>
    private static void LakeJetty(Ctx c, Vg v, uint water, bool snow)
    {
        v.Poly(new Vector2[] { new(-15, -30), new(27, -30), new(27, 24), new(-15, 24) }, Vg.WithAlpha(Vg.Darken(water, 0.5f), 0.4f));
        foreach (var x in new[] { -20f, 20f })
        {
            for (var i = 0; i < 2; i++)
            {
                var y = i == 0 ? -14 : 20;
                Craft.Wood(v, x - 3, y - 6, x + 3, y + 9, Vg.Darken(Craft.Walnut, 0.1f), 1, true, 1.2f);
                v.Ellipse(x, y + 9, 6, 2, 0, Vg.Col(255, 255, 255, 150), 1.1f);
            }
        }

        for (var i = 0; i < 11; i++)
        {
            var y = -58 + (i * 7.4f);
            var skew = (Rnd(i, 331) - 0.5f) * 3;
            var col = Vg.Mix(Craft.Oak, Craft.Walnut, 0.1f + (Rnd(i, 332) * 0.32f));
            Craft.Wood(v, -21 + skew, y, 21 + skew, y + 7, col, 1.2f, false, 1.1f);
            v.Circle(-16 + skew, y + 3.4f, 0.8f, Craft.L);
            v.Circle(16 + skew, y + 3.4f, 0.8f, Craft.L);
            if (snow && i % 3 != 1)
                v.Ellipse(i % 2 == 0 ? -12 + skew : 13 + skew, y + 1.6f, 6 + (Rnd(i, 333) * 4), 1.7f, Craft.White);
        }

        // Postes con cuerda.
        foreach (var x in new[] { -23f, 23f })
        {
            v.Curve(x, -46, x * 1.03f, -20, x, -12, Vg.Col(120, 88, 60), 2.8f);
            v.Curve(x, -46, x * 1.03f, -20, x, -12, Vg.Col(222, 190, 140), 1.5f);
            v.Curve(x, -12, x * 1.03f, 9, x, 13, Vg.Col(120, 88, 60), 2.8f);
            v.Curve(x, -12, x * 1.03f, 9, x, 13, Vg.Col(222, 190, 140), 1.5f);
            foreach (var y in new[] { -8f, 21f })
            {
                Craft.Wood(v, x - 3.2f, y - 21, x + 3.2f, y + 2, Craft.Walnut, 1.4f, true, 1.3f);
                v.Ellipse(x, y - 21, 4, 2, snow ? Craft.White : Vg.Lighten(Craft.Walnut, 0.25f), Craft.L, 1);
            }
        }

        // Banqueta, cubo y una caña echada.
        v = v.At(new Vector2(0, -9));
        Craft.Wood(v, -11, 11, 1, 15, Craft.Oak, 1.4f, false, 1.2f);
        v.Line(-9, 15, -10, 22, Craft.L, 2);
        v.Line(-1, 15, 0, 22, Craft.L, 2);
        var red = Vg.Col(226, 108, 104);
        v.Poly(new Vector2[] { new(5, 11), new(15, 11), new(13.6f, 21), new(6.4f, 21) }, red, Ink(red), 1.2f);
        v.Ellipse(10, 11, 5, 1.9f, Vg.Lighten(water, 0.2f), Ink(red), 1.1f);
        var tip = new Vector2(-37, 8 + (MathF.Sin(c.T * 1.5f) * 1.2f));
        v.Curve(4, 28, -14, 8, tip.X, tip.Y, Vg.Col(120, 78, 50), 2.2f);
        var bite = MathF.Sin(c.T * 2.1f) * 1.2f;
        v.Curve(tip.X, tip.Y, tip.X - 5, tip.Y + 10, -46, 23 + bite, Vg.Col(255, 255, 255, 190), 1);
        v.Ellipse(-46, 26.4f, 6, 2, 0, Vg.Col(255, 255, 255, 150), 1);
        v.Circle(-46, 24 + bite, 2.8f, Vg.Col(236, 84, 84), Craft.L, 1);
    }

    /// <summary>La barquita amarrada, con su farolillo y un pompón en la proa.</summary>
    private static void LakeBoat(Ctx c, Vg v, uint water, bool snow)
    {
        var hull = Vg.Col(92, 160, 176);
        v.Ellipse(1, 13, 38, 7, Vg.WithAlpha(Vg.Darken(water, 0.5f), 0.4f));
        v.Curve(-30, -4, -38, 4, -45, -10, Vg.Col(222, 190, 140), 1.5f);
        v.Fan(new Vector2(0, -3), new Vector2[] { new(-32, -8), new(-14, -12), new(14, -12), new(34, -10), new(22, -3), new(-22, -3) }, Vg.Darken(Craft.Walnut, 0.12f), Craft.L, 1.4f);
        Craft.Wood(v, -14, -10, -6, -1, Craft.Oak, 1, true, 1);
        Craft.Wood(v, 8, -10, 16, -1, Craft.Oak, 1, true, 1);
        v.Fan(new Vector2(0, 4), new Vector2[] { new(-34, -9), new(-22, -3.6f), new(0, -1.8f), new(22, -4), new(37, -12), new(31, 6), new(20, 13), new(-18, 13), new(-28, 5) }, hull, Ink(hull), 1.7f);
        v.Curve(-31, -4, 0, 5, 34, -6, Craft.White, 3);
        v.Curve(-28, 4, 0, 10, 30, 3, Vg.Darken(hull, 0.18f), 1.4f);
        v.Heart(0, 7, 3.4f, Vg.Col(240, 110, 126));
        if (snow)
            v.Curve(-31, -8, -12, -3, 2, -2.4f, Craft.White, 3);

        // Remo, farolillo y pompón.
        v.Line(-20, -14, 13, 1, Craft.L, 3.6f);
        v.Line(-20, -14, 13, 1, Craft.Oak, 2);
        v.Ellipse(-22, -15, 5, 2.6f, Craft.Oak, Craft.L, 1.1f);
        v.Curve(35, -10, 40, -26, 32, -30, Craft.L, 2.6f);
        var g = Vg.Mix(Vg.Col(255, 226, 150), Vg.Col(255, 240, 170), c.Night);
        Craft.Round(v, 28.6f, -28, 35, -19, 2, g, Craft.L, 1.2f);
        Shine(v, 31.8f, -23, 7, Warm);
        v.Circle(38, -14, 4.6f, Vg.Col(236, 84, 90), Ink(Vg.Col(236, 84, 90)), 1.1f);
        v.Circle(36.6f, -15.6f, 1.4f, Vg.Col(255, 170, 170));
        for (var i = 0; i < 2; i++)
            v.Curve(-26 + (i * 30), 15, -14 + (i * 30), 18 + (MathF.Sin(c.T * 2 + i) * 1), -4 + (i * 30), 15, Vg.Col(255, 255, 255, 170), 1.5f);
    }

    /// <summary>La puerta del lago: dos postes con farolillos, una red con boyas y el cartel del pez.</summary>
    private static void LakeArch(Ctx c, Vg v, bool snow)
    {
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Shadow(v, s * 33, 1, 8);
            Craft.Wood(v, (s * 33) - 4, -112, (s * 33) + 4, 2, Craft.Walnut, 1.6f, true, 1.5f);
            v.Line((s * 33) - 4, -20, (s * 33) + 4, -17, Vg.Col(226, 196, 146), 2);
            v.Line((s * 33) - 4, -16, (s * 33) + 4, -13, Vg.Col(226, 196, 146), 2);

            // Farolillo colgado hacia fuera.
            var swing = v.At(new Vector2(s * 45, -88), MathF.Sin((c.T * 1.2f) + s) * 0.08f);
            v.Line(s * 35, -92, s * 45, -92, Craft.L, 2.6f);
            swing.Line(0, -4, 0, 1, Craft.L, 1.3f);
            Craft.Round(swing, -4.6f, 1, 4.6f, 13, 2.4f, Vg.Mix(Vg.Col(255, 230, 160), Vg.Col(255, 244, 180), c.Night), Craft.L, 1.3f);
            swing.Line(-5.4f, 1, 5.4f, 1, Craft.L, 2.4f);
            swing.Line(-5.4f, 13, 5.4f, 13, Craft.L, 2);
            Shine(swing, 0, 7, 9, Warm);
        }

        Craft.Wood(v, -44, -116, 44, -108, Craft.Walnut, 2, false, 1.5f);
        if (snow)
        {
            for (var i = 0; i < 7; i++)
                v.Ellipse(-38 + (i * 12.6f), -116.6f, 8.4f, 2.8f + (i % 2 * 0.8f), Craft.White);
        }

        // Una cuerda con boyas de colores.
        for (var i = 0; i < 9; i++)
        {
            var (x, x2) = (-30 + (i * 60 / 9f), -30 + ((i + 1) * 60 / 9f));
            float Dip(float at) => -106 + ((1 - (at * at / 900)) * 15);
            v.Line(x, Dip(x), x2, Dip(x2), Vg.Col(222, 190, 140), 1.4f);
            if (i is > 0 and < 9 && i % 2 == 0 || i is 1 or 7)
            {
                var col = (i % 4) switch { 0 => Vg.Col(236, 96, 96), 1 => Vg.Col(250, 200, 90), 2 => Vg.Col(110, 190, 160), _ => Vg.Col(120, 160, 230) };
                v.Circle(x, Dip(x) + 2, 3, col, Ink(col), 0.9f);
            }
        }

        // El cartel: un pez azul en una tabla, con su pompón.
        Craft.Wood(v, -27, -138, 27, -112, Craft.Oak, 6, false, 1.8f);
        var fish = Vg.Col(112, 182, 226);
        v.Tri(-9, -125, -18, -132, -18, -118, fish, Craft.L, 1.4f);
        v.Ellipse(2, -125, 12.6f, 7.4f, fish, Craft.L, 1.5f);
        v.Ellipse(2, -122.6f, 9, 3.6f, Vg.Lighten(fish, 0.45f));
        v.Curve(-1, -131, 1, -125, -1, -119.4f, Vg.Darken(fish, 0.25f), 1.3f);
        v.Circle(8.6f, -126.6f, 1.7f, Craft.L);
        v.Circle(9, -127.2f, 0.6f, Craft.White);
        v.Curve(9, -122.4f, 11, -121.6f, 12.4f, -123.2f, Craft.L, 1.1f);
        if (snow)
            v.Curve(-24, -138, 0, -141, 24, -138, Craft.White, 4);
        PomTop(c, v, 0, -139, Vg.Col(100, 170, 230), 6);
    }
}
