using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Los sitios para descansar, vistos de cerca: las termas de la colina y la hamaca de la playa. Miden 330 de alto. Se pintan por capas: primero el
/// fondo, luego quien está dentro y al final lo de delante, con el vapor, el tiempo que hace y la luz de la hora.
/// </summary>
public static partial class ScenePainter
{
    // ---------------- Las termas ----------------

    /// <summary>Donde empieza la hierba y el borde de atrás del agua.</summary>
    private const float SpaLawn = 146;
    internal const float SpaBack = 194;
    private const float SpaMiddle = 306;

    private static readonly uint SpaStone = Vg.Col(162, 156, 160);

    /// <summary>Hasta dónde llega el agua hacia cada lado a esa altura.</summary>
    internal static float SpaHalf(float w, float y)
    {
        var k = Math.Clamp((y - SpaMiddle) / (SpaMiddle - SpaBack), -1, 1);
        return w * 0.55f * MathF.Sqrt(MathF.Max(0, 1 - (y > SpaMiddle ? 0 : k * k)));
    }

    /// <summary>Color del agua: lechosa al fondo y más honda hacia delante.</summary>
    private static uint SpaWater(float y) => Vg.Mix(Vg.Col(190, 240, 228), Vg.Col(84, 184, 190), Math.Clamp((y - SpaBack) / (H - SpaBack), 0, 1));

    public static void SpaScene(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        var look = Seasonal();
        var grey = raining ? 0.6f : 0;
        Sky(c, Vg.Mix(Vg.Col(116, 190, 244), Vg.Col(126, 140, 168), grey), Vg.Mix(Vg.Col(250, 240, 224), Vg.Col(188, 196, 208), grey), 132, grey);
        Clouds(c, 26, raining ? Vg.Col(170, 178, 196, 235) : Vg.Col(255, 255, 255, (int)(110 + (110 * c.Day))));
        HolyMount(c, c.W * 0.66f, 132, 66, Vg.Mix(Vg.Col(128, 146, 200), Vg.Col(170, 176, 214), c.Day));
        Hills(c, 134, look.Snow ? Vg.Col(196, 212, 224) : Vg.Col(126, 178, 142), look.Snow ? Vg.Col(222, 234, 240) : Vg.Col(140, 192, 128), 52);
        SpaVillage(c, look.Snow);

        // La hierba de la colina.
        var grass = look.Grass;
        Strip(c, x => 137 + (MathF.Sin((x * 0.018f) + 1) * 3), H, grass, Vg.Lighten(grass, 0.35f), 2.2f);
        c.Grad(150, 262, Vg.WithAlpha(grass, 0), Vg.WithAlpha(Vg.Darken(grass, 0.24f), 0.8f));

        // Los árboles, por detrás de la valla.
        var trunk = Vg.Col(132, 92, 72);
        FirTree(c, c.W * 0.045f, 172, 118, look.Pine, true, look.Snow);
        if (Seasons.Now == Season.Spring)
            Sakura(c, c.W * 0.2f, 170, 92);
        else
            Tree(c, c.W * 0.2f, 168, 84, look.Leaf2, trunk);
        FirTree(c, c.W * 0.965f, 176, 130, look.Pine, true, look.Snow);
        Tree(c, c.W * 0.85f, 166, 76, look.Leaf, trunk);

        SpaFence(c, -6, c.W * 0.31f, 178, look.Snow, 0);
        SpaFence(c, c.W * 0.69f, c.W + 6, 178, look.Snow, 40);
        SpaGate(c, c.W * 0.5f, 186, look.Snow);

        // Los faroles, las toallas y el cubo.
        StoneLantern(c, c.W * 0.335f, 190, 0.9f);
        StoneLantern(c, c.W * 0.665f, 190, 0.9f);
        SpaBench(c, c.W * 0.86f, 208);
        for (var i = 0; i < 16; i++)
        {
            var x = Rnd(i, 311) * c.W;
            var y = 184 + (Rnd(i, 312) * 50);
            if (MathF.Abs(x - (c.W / 2)) < SpaHalf(c.W, y) + 18)
                continue;
            if (look.Snow)
                v.Ellipse(x, y, 7 + (Rnd(i, 313) * 6), 2.4f, Vg.Col(255, 255, 255, 190));
            else if (i % 3 == 0)
                MogPainter.Blossom(v, x, y - 5, 3, Vg.Hsv(0.9f + (Rnd(i, 314) * 0.2f), 0.3f, 1), Craft.Gold, Vg.Col(150, 90, 110), 0);
            else
                Tuft(c, x, y, 0.8f, Vg.Darken(grass, 0.18f), i);
        }

        SpaPool(c);
        SpaRim(c, look.Snow);
        SpaSpout(c, c.W * 0.17f, look.Snow);
        SealLights(dl);
    }

    /// <summary>El pueblo, allá abajo: tejados y ventanitas encendidas.</summary>
    private static void SpaVillage(Ctx c, bool snow)
    {
        var v = c.Vg;
        uint[] roofs = { Vg.Col(222, 112, 98), Vg.Col(108, 148, 206), Vg.Col(236, 172, 84), Vg.Col(150, 118, 190), Vg.Col(104, 170, 130) };
        for (var i = 0; i < 11; i++)
        {
            var x = c.W * (0.3f + (i * 0.041f));
            var y = 137 + (i % 3 * 1.8f);
            var h = 7 + (Rnd(i, 301) * 3);
            v.Rect(x - 6, y - h, x + 6, y + 2, Vg.Col(250, 238, 216), Vg.Col(150, 112, 104), 0.8f);
            v.Tri(x - 8.4f, y - h, x + 8.4f, y - h, x, y - h - 7, snow ? Vg.Col(246, 250, 255) : roofs[i % roofs.Length], Vg.Col(120, 84, 92), 0.8f);
            v.Rect(x - 2, y - h + 2.4f, x + 2, y - h + 6, Vg.Mix(Vg.Col(255, 216, 120), Vg.Col(150, 190, 220), c.Day));
            if (i % 2 == 0)
                c.Light(x, y - h + 4, 2.2f, Warm);
        }
    }

    /// <summary>La valla de cañas, atada con cuerda.</summary>
    private static void SpaFence(Ctx c, float x0, float x1, float y, bool snow, int seed)
    {
        var v = c.Vg;
        v.Ellipse((x0 + x1) / 2, y + 1, (x1 - x0) / 2, 5, Vg.Col(40, 60, 40, 70));
        var i = 0;
        for (var x = x0; x < x1; x += 7.4f, i++)
        {
            var col = Vg.Mix(Vg.Col(196, 176, 98), Vg.Col(158, 170, 92), Rnd(i, seed + 5));
            var h = 58 + (Rnd(i, seed + 6) * 5);
            Craft.Round(v, x - 3.4f, y - h, x + 3.4f, y, 1.6f, col, Vg.Darken(col, 0.46f), 1.1f);
            v.Line(x - 1.4f, y - h + 3, x - 1.4f, y - 2, Vg.WithAlpha(Vg.Lighten(col, 0.55f), 0.75f), 1.2f);
            for (var k = 0; k < 3; k++)
                v.Line(x - 3.2f, y - 12 - (k * 18) - (i % 3 * 4), x + 3.2f, y - 12 - (k * 18) - (i % 3 * 4), Vg.Darken(col, 0.34f), 1.2f);
            v.Ellipse(x, y - h, 3.2f, 1.2f, Vg.Lighten(col, 0.3f), Vg.Darken(col, 0.46f), 0.8f);
            if (snow)
                v.Ellipse(x, y - h - 1, 4.2f, 2.4f, Craft.White);
        }

        foreach (var yy in new[] { y - 46, y - 18 })
        {
            Craft.Round(v, x0, yy - 2.6f, x1, yy + 2.6f, 2, Vg.Col(174, 152, 84), Vg.Col(98, 76, 44), 1.1f);
            v.Line(x0, yy - 1, x1, yy - 1, Vg.Col(232, 214, 140, 190), 1);
            for (var x = x0 + 11; x < x1; x += 22)
            {
                v.Line(x - 2.4f, yy - 3.6f, x + 2.4f, yy + 3.6f, Vg.Col(96, 62, 52), 1.7f);
                v.Line(x + 2.4f, yy - 3.6f, x - 2.4f, yy + 3.6f, Vg.Col(96, 62, 52), 1.7f);
            }
        }
    }

    /// <summary>La entrada: dos postes, su tejadillo y la cortina con el dibujo del agua caliente.</summary>
    private static void SpaGate(Ctx c, float x, float y, bool snow)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 1, 44, 5, Vg.Col(40, 60, 40, 80));
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Wood(v, (s * 34) - 3.4f, -66, (s * 34) + 3.4f, 1, Vg.Col(150, 96, 70), 1.2f, true, 1.5f);
            Orb(v, s * 34, 1, 8, 4.4f, SpaStone, 1.1f);
        }

        var roof = Vg.Col(92, 104, 138);
        v.Fan(new Vector2(0, -72), Craft.Soft(new(-52, -62), new(-38, -70), new(-24, -80), new(0, -83), new(24, -80), new(38, -70), new(52, -62), new(0, -66)), roof, Craft.L, 1.9f);
        for (var i = -5; i <= 5; i++)
            v.Curve(i * 4.6f, -81 + (MathF.Abs(i) * 0.5f), i * 6.8f, -74 + (MathF.Abs(i) * 0.7f), i * 8.4f, -66, Vg.Darken(roof, 0.26f), 1.2f);
        v.Curve(-44, -65, -24, -78, 0, -81, Vg.WithAlpha(Vg.Lighten(roof, 0.5f), 0.8f), 1.7f);
        if (snow)
            v.Fan(new Vector2(0, -79), Craft.Soft(new(-40, -70), new(-24, -82), new(0, -86), new(24, -82), new(40, -70), new(18, -73), new(4, -71), new(-14, -74)), Craft.White);
        Craft.Knob(v, 0, -86, 4.6f, Vg.Col(236, 84, 100));
        Craft.Wood(v, -40, -62, 40, -56, Vg.Col(170, 112, 78), 1.4f, false, 1.4f);

        // La cortina: cuatro paños que se mueven con el aire.
        var red = Vg.Col(206, 72, 84);
        for (var i = 0; i < 4; i++)
        {
            var x0 = -29 + (i * 14.6f);
            var sway = MathF.Sin((c.T * 1.5f) + (i * 0.7f)) * 1.8f;
            v.Poly(new Vector2[] { new(x0, -57), new(x0 + 13.8f, -57), new(x0 + 13.8f + sway, -32), new(x0 + sway, -32) }, i % 2 == 0 ? red : Vg.Lighten(red, 0.06f), Craft.L, 1.2f);
            v.Line(x0 + 2.4f, -55, x0 + 2.4f + (sway * 0.9f), -34, Vg.Col(255, 170, 168, 150), 1.2f);
            v.Line(x0 + sway + 0.8f, -34.6f, x0 + 13 + sway, -34.6f, Craft.Linen, 1.4f);
        }

        SteamMark(v.At(new Vector2(MathF.Sin(c.T * 1.5f) * 0.8f, -44), 0, 0.78f), Craft.Linen);
        foreach (var s in new[] { -1, 1 })
            Lantern(c, x + (s * 44), y - 46, Vg.Col(255, 196, 120));
    }

    /// <summary>El dibujo de las termas: la pila y tres hilos de vapor.</summary>
    internal static void SteamMark(Vg v, uint col)
    {
        v.Arc(0, 2, 12, 8, -0.35f, MathF.PI + 0.35f, col, 2.8f);
        foreach (var x in new[] { -5.4f, 0f, 5.4f })
        {
            var h = x == 0 ? -12 : -9;
            v.Curve(x, 5, x + 3, 1, x, (h * 0.35f) - 1, col, 2.2f);
            v.Curve(x, (h * 0.35f) - 1, x - 3, h * 0.7f, x + 0.6f, h, col, 2.2f);
        }
    }

    /// <summary>El banco de madera con las toallas dobladas, el cubo y el cazo.</summary>
    private static void SpaBench(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 1, 42, 5, Vg.Col(40, 60, 40, 80));
        foreach (var s in new[] { -30, 30 })
            Craft.Wood(v, s - 3, -14, s + 3, 1, Vg.Col(160, 106, 74), 1, true, 1.4f);
        Craft.Wood(v, -38, -19, 38, -13, Vg.Col(206, 150, 100), 1.6f, false, 1.5f);
        uint[] cols = { Vg.Col(250, 250, 250), Vg.Col(150, 208, 224), Vg.Col(255, 190, 196) };
        for (var i = 0; i < 3; i++)
        {
            Craft.Round(v, -32 + i, -25 - (i * 5.4f), -8 - i, -19 - (i * 5.4f), 2.6f, cols[i], Vg.Darken(cols[i], 0.4f), 1.1f);
            v.Line(-29 + i, -22 - (i * 5.4f), -11 - i, -22 - (i * 5.4f), Vg.Darken(cols[i], 0.12f), 1);
        }

        SpaBucket(v.At(new Vector2(16, -19)));
        SpaBucket(v.At(new Vector2(-54, 4), 0, 0.9f));
    }

    internal static void SpaBucket(Vg v)
    {
        var wood = Vg.Col(226, 172, 112);
        v.Poly(new Vector2[] { new(-10, -13), new(10, -13), new(8.4f, 0), new(-8.4f, 0) }, wood, Craft.L, 1.4f);
        for (var i = -2; i <= 2; i++)
            v.Line(i * 3.7f, -12.4f, i * 3.1f, -0.6f, Vg.Darken(wood, 0.24f), 1);
        v.Line(-9.6f, -9.6f, 9.6f, -9.6f, Craft.Gold, 1.8f);
        v.Line(-8.8f, -3, 8.8f, -3, Craft.Gold, 1.8f);
        v.Ellipse(0, -13, 10, 2.8f, Vg.Lighten(wood, 0.16f), Craft.L, 1.3f);
        v.Ellipse(0, -13, 7.8f, 1.9f, Vg.Col(140, 214, 220));
        v.Line(4, -13, 15, -21, Craft.L, 3);
        v.Line(4, -13, 15, -21, Vg.Lighten(wood, 0.1f), 1.6f);
    }

    /// <summary>El agua, por franjas para que se vaya haciendo honda, con sus reflejos.</summary>
    private static void SpaPool(Ctx c)
    {
        var mid = c.W / 2;
        const float step = 4;
        var v = c.Vg;
        for (var y = SpaBack; y < H; y += step)
        {
            var (h0, h1) = (SpaHalf(c.W, y), SpaHalf(c.W, y + step));
            v.Dl.AddQuadFilled(v.P(mid - h0, y), v.P(mid + h0, y), v.P(mid + h1, y + step + 0.4f), v.P(mid - h1, y + step + 0.4f), SpaWater(y));
        }

        // Los reflejos del fondo y los brillos, que bailan despacio.
        for (var i = 0; i < 26; i++)
        {
            var y = SpaBack + 8 + (Rnd(i, 321) * 120);
            var half = SpaHalf(c.W, y) - 14;
            if (half < 10)
                continue;
            var x = mid + (((Rnd(i, 322) * 2) - 1) * half) + (MathF.Sin((c.T * 0.5f) + i) * 5);
            var wide = 7 + (Rnd(i, 323) * 11);
            var a = 0.35f + (0.3f * MathF.Sin((c.T * 1.1f) + (i * 1.7f)));
            v.Curve(x - wide, y, x, y + 2.4f + (MathF.Sin((c.T * 1.3f) + i) * 1.2f), x + wide, y, Vg.Col(255, 255, 255, (int)(220 * a)), 1.3f);
        }

        // La luz de los faroles, o la luna, en el agua.
        if (c.Night > 0.1f)
        {
            foreach (var x in new[] { 0.335f, 0.665f })
            {
                for (var k = 0; k < 6; k++)
                    v.Ellipse((c.W * x) + (MathF.Sin((c.T * 1.6f) + k) * 2.4f), SpaBack + 12 + (k * 9), 11 - (k * 1.2f), 1.8f, Vg.Col(255, 214, 130, (int)(130 * c.Night * (1 - (k * 0.13f)))));
            }
        }
    }

    /// <summary>Las piedras de la orilla de atrás, con musgo o nieve.</summary>
    private static void SpaRim(Ctx c, bool snow)
    {
        var v = c.Vg;
        const int n = 19;
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = pass; i <= n; i += 2)
            {
                var a = MathF.PI + (i * MathF.PI / n);
                var (s, k) = MathF.SinCos(a);
                var x = (c.W / 2) + (k * c.W * 0.557f);
                var y = SpaMiddle + (s * (SpaMiddle - SpaBack + 1));
                var r = 13 + (Rnd(i, 331) * 7) + (MathF.Abs(k) * 7);
                var col = Vg.Mix(SpaStone, i % 3 == 0 ? Vg.Col(150, 134, 138) : Vg.Col(182, 178, 176), Rnd(i, 332));
                v.Ellipse(x, y + (r * 0.4f), r * 1.1f, r * 0.34f, Vg.Col(30, 90, 100, 90));
                Orb(v, x, y - (r * 0.12f), r, r * 0.66f, col, 1.4f);
                v.Curve(x - (r * 0.56f), y - (r * 0.38f), x - (r * 0.2f), y - (r * 0.66f), x + (r * 0.26f), y - (r * 0.62f), Vg.Col(255, 255, 255, 120), 1.7f);
                if (snow)
                {
                    v.Fan(new Vector2(x, y - (r * 0.56f)), Craft.Soft(new(x - (r * 0.8f), y - (r * 0.36f)), new(x - (r * 0.3f), y - (r * 0.82f)), new(x + (r * 0.4f), y - (r * 0.8f)), new(x + (r * 0.84f), y - (r * 0.3f)), new(x + (r * 0.2f), y - (r * 0.42f))), Craft.White);
                }
                else if (i % 2 == 0)
                {
                    v.Ellipse(x + (r * 0.3f), y - (r * 0.56f), r * 0.44f, r * 0.17f, Vg.Col(122, 168, 98));
                    v.Ellipse(x + (r * 0.1f), y - (r * 0.6f), r * 0.24f, r * 0.12f, Vg.Col(158, 200, 118));
                }

                // La espumilla donde el agua toca la piedra.
                v.Arc(x, y + (r * 0.34f), r * 0.98f, r * 0.24f, 0.2f, MathF.PI - 0.2f, Vg.Col(255, 255, 255, 150), 1.3f);
            }
        }
    }

    /// <summary>La caña por la que cae el agua caliente.</summary>
    private static void SpaSpout(Ctx c, float x, bool snow)
    {
        var y = SpaMiddle - ((SpaMiddle - SpaBack) * MathF.Sqrt(1 - MathF.Pow((x - (c.W / 2)) / (c.W * 0.55f), 2)));
        var v = Stand(c, x, y);
        Orb(v, -16, -10, 21, 17, Vg.Col(148, 140, 146), 1.5f);
        Orb(v, -2, -3, 15, 11, Vg.Col(174, 168, 170), 1.4f);
        v.Curve(-28, -18, -20, -25, -10, -25, Vg.Col(255, 255, 255, 130), 2);
        v.Ellipse(-20, -24, 9, 2.6f, snow ? Craft.White : Vg.Col(126, 172, 100));
        var cane = Vg.Col(136, 176, 88);
        var g = v.At(new Vector2(-22, -36), 0.2f);
        Craft.Round(g, 0, -4.6f, 42, 4.6f, 3, cane, Vg.Darken(cane, 0.5f), 1.5f);
        g.Line(3, -2, 39, -2, Vg.WithAlpha(Vg.Lighten(cane, 0.55f), 0.8f), 1.7f);
        foreach (var k in new[] { 11f, 27f })
        {
            g.Line(k, -5, k, 5, Vg.Darken(cane, 0.36f), 2.4f);
            g.Line(k + 1.6f, -4.4f, k + 1.6f, 4.4f, Vg.Lighten(cane, 0.3f), 1);
        }

        g.Ellipse(42, 0, 2, 4.4f, Vg.Darken(cane, 0.6f));
        Craft.Wood(v, -13, -42, -8, -8, Vg.Col(150, 100, 74), 1, true, 1.4f);

        // El chorro y la espuma.
        var from = new Vector2(20, -26);
        for (var i = 0; i < 4; i++)
        {
            var off = (i - 1.5f) * 1.7f;
            v.Curve(from.X, from.Y + off, from.X + 7 + (i * 0.8f), from.Y + 6, from.X + 9 + off, 17, i % 2 == 0 ? Vg.Col(214, 246, 246, 230) : Vg.Col(150, 222, 226, 230), 3);
        }

        for (var i = 0; i < 3; i++)
        {
            var k = ((c.T * 1.9f) + (i * 0.33f)) % 1;
            v.Line(from.X + 6 + (k * 3), from.Y + 4 + (k * 34), from.X + 6.4f + (k * 3), from.Y + 11 + (k * 34), Craft.White, 1.6f);
        }

        for (var i = 0; i < 7; i++)
        {
            var k = ((c.T * 1.4f) + (i * 0.143f)) % 1;
            v.Circle(from.X + 9 + ((i - 3) * 3.4f * (0.6f + k)), 17 - (MathF.Sin(k * MathF.PI) * 6), 2.6f * (1 - (k * 0.6f)), Vg.Col(255, 255, 255, (int)(235 * (1 - k))));
        }

        for (var i = 0; i < 3; i++)
        {
            var k = ((c.T * 0.7f) + (i / 3f)) % 1;
            v.Ellipse(from.X + 9, 19, 9 + (k * 24), 2.6f + (k * 6.4f), 0, Vg.Col(255, 255, 255, (int)(190 * (1 - k))), 1.4f);
        }
    }

    /// <summary>El agua por delante de quien se baña, desde <paramref name="line"/> hacia abajo: lo de dentro se ve, pero menos.</summary>
    public static void SpaCover(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, float line)
    {
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        var mid = c.W / 2;
        const float step = 4;
        for (var y = line; y < H; y += step)
        {
            var k = Math.Clamp((y - line) / 34, 0, 1);
            var (h0, h1) = (SpaHalf(c.W, y) - 3, SpaHalf(c.W, y + step) - 3);
            v.Dl.AddQuadFilled(v.P(mid - h0, y), v.P(mid + h0, y), v.P(mid + h1, y + step), v.P(mid - h1, y + step), Vg.WithAlpha(SpaWater(y), 0.6f + (0.36f * k)));
        }
    }

    /// <summary>Las ondas alrededor de algo que está en el agua.</summary>
    public static void SpaRipples(Vg v, float x, float y, float half, float t, float seed)
    {
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.32f) + (i / 3f) + seed) % 1;
            v.Ellipse(x, y, half * (0.92f + (k * 0.7f)), half * 0.24f * (0.92f + (k * 0.8f)), 0, Vg.Col(255, 255, 255, (int)(170 * (1 - k))), 1.5f);
        }

        v.Arc(x, y, half, half * 0.24f, 0.1f, MathF.PI - 0.1f, Vg.Col(255, 255, 255, 220), 2);
        for (var i = 0; i < 7; i++)
        {
            var a = 0.3f + (i * 0.42f);
            var (s, c) = MathF.SinCos(a);
            v.Circle(x + (c * half), y + (s * half * 0.24f), 1.6f + (MathF.Sin((t * 2) + (i * 2)) * 0.7f), Craft.White);
        }
    }

    /// <summary>Lo de delante: las piedras de este lado, el vapor, lo que cae del cielo y la luz.</summary>
    public static void SpaFront(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining)
    {
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        var snow = Seasons.Now == Season.Winter;
        foreach (var (x, y, r) in new[] { (0f, 330f, 40f), (0.075f, 338f, 30f), (0.14f, 344f, 24f), (1f, 330f, 42f), (0.925f, 339f, 31f), (0.85f, 345f, 24f) })
        {
            Orb(v, x * c.W, y, r, r * 0.72f, Vg.Mix(SpaStone, Vg.Col(140, 130, 140), x < 0.5f ? 0.3f : 0.6f), 1.8f);
            v.Curve((x * c.W) - (r * 0.5f), y - (r * 0.44f), (x * c.W) - (r * 0.1f), y - (r * 0.72f), (x * c.W) + (r * 0.36f), y - (r * 0.6f), Vg.Col(255, 255, 255, 120), 2.2f);
            v.Ellipse((x * c.W) + (r * 0.2f), y - (r * 0.62f), r * 0.4f, r * 0.12f, snow ? Craft.White : Vg.Col(126, 172, 100));
        }

        if (!snow)
        {
            Fern(c, 14, 308);
            Fern(c, c.W - 16, 307);
        }

        // El vapor: borlas grandes y blandas que suben y se deshacen.
        for (var i = 0; i < 20; i++)
        {
            var k = ((t * (0.07f + (Rnd(i, 341) * 0.05f))) + (i * 0.171f)) % 1;
            var x = (c.W * (0.06f + (Rnd(i, 342) * 0.88f))) + (MathF.Sin((t * 0.5f) + (i * 1.3f)) * 12);
            var y = SpaBack + 14 + (Rnd(i, 343) * 96) - (k * 120);
            var r = 22 + (k * 40) + (Rnd(i, 344) * 14);
            v.Soft(x, y, r * 1.25f, r * 0.8f, Craft.White, 0.34f * MathF.Sin(k * MathF.PI));
        }

        switch (Seasons.Now)
        {
            case Season.Spring:
                Petals(c, Vg.Col(255, 196, 216, 230), 16);
                break;
            case Season.Autumn:
                Petals(c, Vg.Col(236, 142, 70, 230), 13);
                break;
            case Season.Winter when raining:
                Snow(c, 44);
                break;
            case Season.Winter:
                Snow(c, 14);
                break;
            default:
                Firefly(c, 12, 150, 240);
                break;
        }

        if (raining && !snow)
        {
            for (var i = 0; i < 80; i++)
            {
                var y = (((t * (330 + (i % 5 * 40))) + (i * 53)) % (H + 30)) - 20;
                var x = ((i * 61) + (Rnd(i, 351) * 20)) % c.W;
                v.Line(x, y, x - 3, y + 13, Vg.Col(222, 236, 250, 110), 1);
            }

            for (var i = 0; i < 14; i++)
            {
                var k = ((t * 1.3f) + (i * 0.137f)) % 1;
                var y = SpaBack + 14 + (Rnd(i, 352) * 116);
                v.Ellipse((c.W / 2) + (((Rnd(i, 353) * 2) - 1) * SpaHalf(c.W, y) * 0.9f), y, 2 + (k * 9), 0.7f + (k * 2.6f), 0, Vg.Col(255, 255, 255, (int)(200 * (1 - k))), 1.1f);
            }
        }

        SealLights(dl);
        Lighting(dl, min, max, "spa", t);
    }

    // ---------------- Lo que flota y quien viene a bañarse ----------------

    /// <summary>El patito de goma, con su pompón. <paramref name="quack"/>: de 1 a 0, lo que queda del cuac.</summary>
    internal static void RubberDuck(Vg v, float t, float quack)
    {
        var yellow = Vg.Col(255, 212, 74);
        var bob = MathF.Sin(t * 1.7f) * 1.2f;
        var d = v.At(new Vector2(0, bob), MathF.Sin(t * 1.3f) * 0.06f);
        d.Stretch *= new Vector2(1 + (quack * 0.16f), 1 - (quack * 0.2f));
        d.Fan(new Vector2(0, -5), Craft.Soft(new(-15, -11), new(-13, -2), new(-6, 3), new(7, 3), new(14, -3), new(12, -10), new(3, -11), new(-7, -8)), yellow, Craft.L, 1.7f);
        d.Curve(-14, -11, -18, -14, -16, -8, Craft.L, 1.6f);
        MogPainter.Horn(d, new(-9, -9), new(-14, -13), new(-20, -13), new(-17, -7), new(-12, -4), yellow, Craft.L, 1.5f);
        d.Fan(new Vector2(-1, -4), Craft.Soft(new(-8, -7), new(2, -7), new(5, -3), new(-1, 0), new(-7, -1)), Vg.Darken(yellow, 0.09f), Vg.Darken(yellow, 0.42f), 1.2f);
        d.Circle(7, -16, 9, yellow, Craft.L, 1.7f);
        d.Ellipse(3.6f, -19.4f, 3.4f, 2.4f, Vg.Col(255, 246, 186));
        d.Fan(new Vector2(16, -14), Craft.Soft(new(13, -17), new(20, -16.4f - quack), new(20, -13 + quack), new(13, -11.6f)), Vg.Col(250, 142, 62), Craft.L, 1.3f);
        d.Line(14, -14.2f, 19.4f, -14.4f, Craft.L, 1);
        if (quack > 0.05f)
        {
            d.Line(7, -18.4f, 10, -17, Craft.L, 1.5f);
            d.Line(7, -15.6f, 10, -17, Craft.L, 1.5f);
        }
        else
        {
            d.Circle(8.6f, -17.4f, 1.7f, Craft.L);
            d.Circle(8, -18, 0.6f, Craft.White);
        }

        d.Ellipse(5, -12.6f, 2, 1.2f, Vg.Col(255, 150, 120, 170));
        d.Curve(5, -24, 3, -28, 5.6f, -30, Craft.L, 1.6f);
        MogPainter.DrawPom(d, PomShape.Round, Vg.Col(236, 78, 96), new Vector2(6, -33), 4.2f, Craft.L, 0);
        v.Ellipse(0, 3 + (bob * 0.4f), 15, 3.4f, Vg.WithAlpha(SpaWater(250), 0.75f));
        v.Arc(0, 2.4f + (bob * 0.4f), 16, 3.6f, 0.15f, MathF.PI - 0.15f, Vg.Col(255, 255, 255, 230), 1.7f);
    }

    /// <summary>La bandeja que flota, con la tetera, dos vasitos y un pinchito de bolas.</summary>
    internal static void SpaTray(Vg v, float t)
    {
        var d = v.At(new Vector2(0, MathF.Sin((t * 1.2f) + 2) * 1.1f), MathF.Sin((t * 0.9f) + 1) * 0.025f);
        var wood = Vg.Col(190, 126, 84);
        d.Ellipse(0, 5, 34, 6, Vg.Col(40, 120, 130, 90));
        d.Fan(new Vector2(0, 0), Craft.Soft(new(-31, -4), new(-26, 4), new(0, 7), new(26, 4), new(31, -4), new(0, -1)), Vg.Darken(wood, 0.18f), Craft.L, 1.6f);
        d.Ellipse(0, -4, 31, 7, wood, Craft.L, 1.6f);
        d.Ellipse(0, -3.6f, 27, 5.2f, Vg.Lighten(wood, 0.16f));
        var pot = Vg.Col(104, 160, 156);
        d.Arc(-9, -15, 8, 9, MathF.PI, MathF.Tau, Craft.L, 2.6f);
        d.Curve(-1, -11, 6, -13, 7, -19, Craft.L, 5);
        d.Curve(-1, -11, 6, -13, 7, -19, pot, 3);
        d.Ellipse(-9, -11, 10.4f, 8, pot, Craft.L, 1.6f);
        d.Ellipse(-12.4f, -14, 3.4f, 2.4f, Vg.Lighten(pot, 0.5f));
        d.Ellipse(-9, -18, 5, 1.8f, Vg.Lighten(pot, 0.14f), Craft.L, 1.2f);
        Craft.Knob(d, -9, -20.4f, 1.7f);
        foreach (var x in new[] { 11f, 21f })
        {
            Craft.Round(d, x - 3.6f, -9.6f, x + 3.6f, -2.6f, 1.6f, Craft.White, Craft.L, 1.2f);
            d.Ellipse(x, -9.6f, 3.6f, 1.2f, Vg.Col(150, 190, 96), Craft.L, 1);
            var k = ((t * 0.5f) + (x * 0.07f)) % 1;
            d.Curve(x, -12 - (k * 7), x + 2, -15 - (k * 7), x, -18 - (k * 7), Vg.Col(255, 255, 255, (int)(190 * MathF.Sin(k * MathF.PI))), 1.4f);
        }

        d.Line(-27, -1.4f, -7, 0.6f, Vg.Col(226, 190, 130), 1.6f);
        foreach (var (x, col) in new[] { (-23f, Vg.Col(255, 178, 196)), (-17f, Craft.Linen), (-11f, Vg.Col(170, 212, 130)) })
            d.Circle(x, -2.4f, 3.2f, col, Craft.L, 1);
    }

    /// <summary>Lo que trae cada estación al agua: flores, nenúfares, hojas o mandarinas.</summary>
    internal static void SpaDrift(Vg v, Season season, int i, float t)
    {
        var d = v.At(new Vector2(0, MathF.Sin((t * 1.5f) + i) * 0.8f), (t * 0.08f) + i);
        d.Stretch *= new Vector2(1, 0.72f);
        switch (season)
        {
            case Season.Spring:
                MogPainter.Blossom(d, 0, 0, 6, Vg.Col(255, 196, 216), Craft.Gold, Vg.Col(206, 110, 148), 0);
                break;
            case Season.Summer:
                MogPainter.Blossom(d, 0, 0, 7.4f, i % 2 == 0 ? Vg.Col(255, 250, 240) : Vg.Col(255, 170, 130), Craft.Gold, Vg.Col(190, 120, 100), 0);
                break;
            case Season.Autumn:
                MogPainter.Leaf(d, new Vector2(0, -13), 6, i % 2 == 0 ? Vg.Col(232, 104, 66) : Vg.Col(244, 178, 78), Craft.L);
                break;
            default:
                v.Circle(0, -1, 5.4f, Vg.Col(250, 164, 58), Craft.L, 1.3f);
                v.Ellipse(-1.8f, -3, 1.8f, 1.2f, Vg.Col(255, 224, 160));
                MogPainter.Leaf(v.At(new Vector2(0.6f, -5.6f), 0.9f), new Vector2(0, -5), 2, Vg.Col(98, 164, 84), Craft.L);
                break;
        }
    }

    /// <summary>La toallita doblada en la cabeza; el origen, en la coronilla.</summary>
    internal static void SpaTowel(Vg v, uint stripe)
    {
        v.Fan(new Vector2(0, -3), Craft.Soft(new(-16, 3), new(-14, -4), new(0, -8), new(14, -4), new(16, 3), new(0, 1)), Craft.White, Craft.L, 1.6f);
        v.Fan(new Vector2(0, -6), Craft.Soft(new(-11, -4), new(-8, -9), new(8, -9), new(11, -4), new(0, -3)), Vg.Col(246, 246, 252), Craft.L, 1.4f);
        v.Curve(-10, 0, 0, -4.4f, 10, 0, stripe, 1.9f);
        v.Curve(-11, 2, 0, -1.8f, 11, 2, stripe, 1.1f);
    }

    /// <summary>La capibara, que viene, se mete y no dice nada. El origen, donde le llega el agua.</summary>
    internal static void Capybara(Vg v, float t, float nod)
    {
        var fur = Vg.Col(180, 128, 86);
        var line = Ink(fur);
        var breath = MathF.Sin(t * 1.3f);
        v.Fan(new Vector2(14, 0), Craft.Soft(new(-22, 12), new(-18, -10), new(6, -24 - breath), new(34, -20 - breath), new(48, -4), new(46, 14)), Vg.Darken(fur, 0.08f), line, 2);
        for (var i = 0; i < 9; i++)
            v.Curve(2 + (i * 4.6f), -14 + (i % 3 * 5), 4 + (i * 4.6f), -10 + (i % 3 * 5), 3 + (i * 4.6f), -6 + (i % 3 * 5), Vg.Darken(fur, 0.24f), 1.3f);
        var h = v.At(new Vector2(-10, -14 + (nod * 3) + (breath * 0.6f)), 0.02f + (nod * 0.05f));
        foreach (var x in new[] { -7f, 15f })
        {
            h.Ellipse(x, -22, 5, 5.4f, fur, line, 1.7f);
            h.Ellipse(x + 0.6f, -21.4f, 2.6f, 3, Vg.Col(226, 160, 136));
        }

        h.Fan(new Vector2(0, -2), Craft.Soft(new(-24, 2), new(-22, -11), new(-10, -20), new(8, -22), new(20, -14), new(22, 4), new(12, 16), new(-10, 17), new(-22, 12)), fur, line, 2);
        h.Fan(new Vector2(-12, 3), Craft.Soft(new(-25, 2), new(-22, -8), new(-8, -9), new(0, 0), new(-3, 12), new(-14, 16), new(-23, 11)), Vg.Lighten(fur, 0.17f));
        h.Ellipse(-19, -4.4f, 5, 3.2f, Vg.Col(94, 60, 60), line, 1.2f);
        foreach (var x in new[] { -21f, -17f })
            h.Ellipse(x, -4, 1, 1.4f, Vg.Col(44, 26, 34));
        h.Curve(-20, 6, -14, 9.4f, -8, 6.6f, line, 1.7f);
        for (var i = 0; i < 3; i++)
            h.Line(-12 + (i * 3), 1 + (i % 2 * 3), -11 + (i * 3), 1.6f + (i % 2 * 3), Vg.Darken(fur, 0.36f), 1.5f);

        // Los ojos cerrados de puro gusto; de vez en cuando abre uno.
        var peek = (t % 9) is > 6 and < 7.4f;
        h.Curve(-1, -8, 3, -5.6f, 7, -8, line, 2);
        if (peek)
        {
            h.Circle(3, -8, 2.6f, Vg.Col(40, 24, 32));
            h.Circle(2.2f, -8.8f, 0.9f, Craft.White);
        }

        h.Ellipse(8, 0, 4, 2.4f, Vg.Col(255, 150, 130, 120));

        // La mandarina, en perfecto equilibrio.
        var o = h.At(new Vector2(3, -21), breath * 0.03f);
        o.Circle(0, -6, 7, Vg.Col(250, 160, 54), Craft.L, 1.6f);
        o.Ellipse(-2.4f, -8.6f, 2.2f, 1.6f, Vg.Col(255, 226, 166));
        MogPainter.Leaf(o.At(new Vector2(0.6f, -12.6f), 0.9f), new Vector2(0, -7), 2.6f, Vg.Col(98, 164, 84), Craft.L);
    }

    // ---------------- Las termas y la hamaca, en la calle ----------------

    /// <summary>La poza, vista desde el camino: piedras, agua humeante, su farol y el cartel.</summary>
    private static void StreetSpring(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var snow = Seasons.Now == Season.Winter;
        v.Ellipse(3, 7, 98, 46, Vg.Col(40, 50, 40, 70));
        var pool = new Vector2[40];
        for (var i = 0; i < pool.Length; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / pool.Length);
            var r = 1 + (0.05f * MathF.Sin((i * 0.47f) + 1));
            pool[i] = new Vector2(k * 78 * r, s * 35 * r);
        }

        v.Fan(Vector2.Zero, pool, Vg.Col(116, 204, 204));
        v.Ellipse(0, 5, 66, 25, Vg.Col(92, 188, 194));
        v.Ellipse(-6, -12, 48, 13, Vg.Col(190, 240, 230, 170));
        for (var i = 0; i < 7; i++)
        {
            var (px, py) = (-46 + (i * 15), -14 + (i * 17 % 34));
            v.Curve(px - 9, py, px, py + 2.4f + MathF.Sin((c.T * 1.6f) + i), px + 9, py, Vg.Col(255, 255, 255, 170), 1.5f);
        }

        // Las piedras, de atrás hacia delante.
        for (var i = 0; i < 20; i++)
        {
            var a = -MathF.PI / 2 + ((i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * MathF.Tau / 20);
            var (s, k) = MathF.SinCos(a);
            var r = 11 + (Rnd(i, 361) * 5) + ((s + 1) * 1.6f);
            var col = Vg.Mix(SpaStone, Vg.Col(190, 184, 180), Rnd(i, 362));
            Orb(v, k * 82, (s * 38) - 1, r, r * 0.68f, col, 1.5f);
            v.Curve((k * 82) - (r * 0.5f), (s * 38) - (r * 0.4f), (k * 82) - (r * 0.1f), (s * 38) - (r * 0.68f), (k * 82) + (r * 0.36f), (s * 38) - (r * 0.56f), Vg.Col(255, 255, 255, 130), 1.6f);
            if (snow)
                v.Ellipse(k * 82, (s * 38) - (r * 0.56f), r * 0.66f, r * 0.24f, Craft.White);
            else if (i % 3 == 0)
                v.Ellipse((k * 82) + 2, (s * 38) - (r * 0.52f), r * 0.44f, r * 0.18f, Vg.Col(122, 168, 98));
        }

        RubberDuck(v.At(new Vector2(26 + (MathF.Sin(c.T * 0.3f) * 9), 4 + (MathF.Cos(c.T * 0.37f) * 4)), 0, 0.72f), c.T, 0);

        // El farol, los cubos y el cartel con el dibujo del vapor.
        StoneLantern(c, x + 98, y - 20, 0.92f);
        SpaBucket(v.At(new Vector2(-99, 22), 0, 0.9f));
        var g = v.At(new Vector2(-94, -14), -0.03f);
        Craft.Shadow(g, 0, 1, 16, 4);
        Craft.Wood(g, -2.6f, -44, 2.6f, 1, Craft.Walnut, 1, true, 1.4f);
        Craft.Wood(g, -19, -56, 19, -26, Craft.Oak, 3, false, 1.7f);
        SteamMark(g.At(new Vector2(0, -40), 0, 0.96f), Vg.Col(196, 66, 78));
        if (snow)
            g.Ellipse(0, -57, 19, 3, Craft.White);

        for (var i = 0; i < 7; i++)
        {
            var k = ((c.T * 0.16f) + (i * 0.143f)) % 1;
            v.Soft(-54 + (i * 18) + (MathF.Sin((c.T * 0.8f) + i) * 6), 4 - (k * 74), 16 + (k * 22), 12 + (k * 16), Craft.White, 0.42f * MathF.Sin(k * MathF.PI));
        }
    }

    /// <summary>La hamaca de la playa, colgada de dos palmeras que se inclinan una hacia la otra.</summary>
    public static void StreetHammock(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        v.Ellipse(0, 4, 70, 13, Vg.Col(120, 86, 46, 60));
        GreatPalm(c, at.X - 78, at.Y + 6, 126, -1);
        GreatPalm(c, at.X + 78, at.Y + 6, 134, 1);
        HammockNet(v.At(new Vector2(0, -32), MathF.Sin(t * 1.1f) * 0.02f), 72, 18, t, true);
        Trinket(v.At(new Vector2(-34, 14)), 5.4f, 0, Vg.Col(255, 206, 196));
        Trinket(v.At(new Vector2(40, 16)), 4.6f, 1, Vg.Col(255, 158, 104));
        SealLights(dl);
    }

    private static readonly uint[] HammockStripes = { Vg.Col(244, 108, 110), Vg.Col(255, 244, 222), Vg.Col(92, 186, 196), Vg.Col(255, 244, 222), Vg.Col(252, 200, 96), Vg.Col(255, 244, 222) };

    /// <summary>La tela a rayas con sus cuerdas y sus flecos. Mide <paramref name="half"/> hacia cada lado; <paramref name="sag"/>, lo que cuelga.</summary>
    internal static void HammockNet(Vg v, float half, float sag, float t, bool empty)
    {
        var rope = Vg.Col(226, 200, 150);
        var cloth = half * 0.74f;
        float Top(float x) => (sag * (1 - (x * x / (cloth * cloth)))) - (half * 0.16f);
        float Low(float x) => Top(x) + (sag * 0.62f) + (sag * 0.5f * MathF.Sqrt(MathF.Max(0, 1 - (x * x / (cloth * cloth)))));
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 4; i++)
            {
                var y = MathF.Max(0, Top(cloth) + (i * sag * 0.2f));
                v.Line(s * half, -half * 0.36f, s * cloth, Top(cloth) + (i * sag * 0.2f), Craft.L, half * 0.028f);
                v.Line(s * half, -half * 0.36f, s * cloth, Top(cloth) + (i * sag * 0.2f), rope, half * 0.015f);
            }

            Craft.Knob(v, s * half, -half * 0.36f, half * 0.04f, rope);
        }

        if (empty)
            v.Fan(new Vector2(0, Top(0) - 1), Arch(cloth, x => Top(x) - (sag * 0.42f * MathF.Sqrt(MathF.Max(0, 1 - (x * x / (cloth * cloth))))), Top), Vg.Col(196, 78, 92), Craft.L, 1.4f);

        // La tela, raya a raya.
        const int n = 18;
        for (var i = 0; i < n; i++)
        {
            var (x0, x1) = (-cloth + (i * cloth * 2 / n), -cloth + ((i + 1) * cloth * 2 / n));
            var col = HammockStripes[i % HammockStripes.Length];
            v.Poly(new Vector2[] { new(x0, Top(x0)), new(x1 + 0.3f, Top(x1)), new(x1 + 0.3f, Low(x1)), new(x0, Low(x0)) }, Vg.Darken(col, 0.05f * (1 + MathF.Sin(i * 0.9f))));
        }

        for (var i = 0; i < 24; i++)
        {
            var (x0, x1) = (-cloth + (i * cloth / 12), -cloth + ((i + 1) * cloth / 12));
            v.Line(x0, Top(x0), x1, Top(x1), Craft.L, 2);
            v.Line(x0, Low(x0), x1, Low(x1), Craft.L, 2);
            v.Line(x0, Top(x0) + 2.2f, x1, Top(x1) + 2.2f, Vg.Col(255, 255, 255, 150), 1.4f);
            var sway = MathF.Sin((t * 1.8f) + (i * 0.6f)) * half * 0.012f;
            v.Line(x0, Low(x0), x0 + sway, Low(x0) + (half * 0.075f), Craft.L, 1.9f);
            v.Line(x0, Low(x0), x0 + sway, Low(x0) + (half * 0.07f), Craft.Linen, 1);
        }

        foreach (var s in new[] { -1, 1 })
            v.Line(s * cloth, Top(cloth) - 1, s * cloth, Low(cloth) + 1, Craft.L, 2.4f);
    }

    internal static void ShellIcon(Vg v, float size, uint col) => Trinket(v, size, 0, col);

    /// <summary>El hueco entre dos curvas, de lado a lado.</summary>
    private static Vector2[] Arch(float half, Func<float, float> up, Func<float, float> down)
    {
        var pts = new Vector2[34];
        for (var i = 0; i < 17; i++)
        {
            var x = -half + (i * half / 8);
            pts[i] = new Vector2(x, up(x));
            pts[33 - i] = new Vector2(x, down(x));
        }

        return pts;
    }

    // ---------------- La playa, desde la hamaca ----------------

    private const float NapSea = 126;
    internal const float NapShore = 196;

    /// <summary>La raya de conchas hasta la que llega la espuma.</summary>
    internal const float NapMark = 284;

    private static float NapFoam(float reach, float x, float t) => NapShore + ((NapMark - NapShore) * reach) + (MathF.Sin((x * 0.03f) + (t * 0.7f)) * 5) + (MathF.Sin((x * 0.071f) - (t * 0.4f)) * 2.6f);

    /// <summary>El mar, la arena y la ola que sube. <paramref name="reach"/>: de 0, en la orilla, a 1, en las conchas; <paramref name="wet"/>: lo que se ha quedado mojado.</summary>
    public static void NapScene(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining, float reach, float wet, float glow)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        var grey = raining ? 0.6f : 0;
        Sky(c, Vg.Mix(Vg.Col(98, 188, 240), Vg.Col(116, 130, 160), grey), Vg.Mix(Vg.Col(240, 246, 226), Vg.Col(178, 188, 204), grey), NapSea + 2, grey);
        Clouds(c, 24, raining ? Vg.Col(164, 172, 192, 235) : Vg.Col(255, 255, 255, (int)(110 + (120 * c.Day))));
        Isles(c, NapSea + 1, Vg.Col(108, 172, 140));
        Sea(c, NapSea, NapShore + 6, Vg.Col(64, 170, 200));

        // Olitas de lejos, que se hacen grandes al acercarse.
        for (var row = 0; row < 6; row++)
        {
            var k = row / 5f;
            var y = NapSea + 8 + (k * k * 54);
            var gap = 34 + (k * 46);
            for (var x = -gap + (((row * 29) + (t * (5 + (k * 9)))) % gap); x < c.W + gap; x += gap)
                v.Curve(x, y, x + (gap * 0.25f), y - 2 - (k * 3), x + (gap * 0.52f), y, Vg.Col(255, 255, 255, (int)(90 + (110 * k))), 1 + (k * 1.4f));
        }

        // Un velero que cruza muy despacio.
        var sail = v.At(new Vector2((((t * 3.2f) + (c.W * 0.7f)) % (c.W + 80)) - 40, NapSea + 7 + (MathF.Sin(t) * 0.8f)), MathF.Sin(t * 0.9f) * 0.04f);
        sail.Fan(new Vector2(0, -1), Craft.Soft(new(-12, -4), new(12, -4), new(7, 2), new(-7, 2)), Vg.Col(176, 106, 76), Craft.L, 1.1f);
        sail.Tri(0, -5, 0, -26, 12, -6, Craft.White, Craft.L, 1.1f);
        sail.Tri(-1.4f, -5, -1.4f, -22, -10, -6, Vg.Col(250, 130, 120), Craft.L, 1.1f);

        // La arena, con su franja mojada.
        Strip(c, x => NapShore + (MathF.Sin((x * 0.02f) + 1) * 4), H, Sand, Vg.Lighten(Sand, 0.4f), 1.2f);
        c.Grad(250, H, Vg.WithAlpha(Sand, 0), Vg.WithAlpha(Vg.Darken(Sand, 0.18f), 0.9f));
        if (wet > 0.02f)
            Strip2(c, x => NapShore - 2, x => NapFoam(wet, x, t) + 3, Vg.WithAlpha(Vg.Darken(Sand, 0.22f), 0.75f));
        for (var i = 0; i < 60; i++)
            v.Circle(Rnd(i, 371) * c.W, NapShore + 14 + (Rnd(i, 372) * 116), 0.8f + (Rnd(i, 373) * 0.8f), i % 3 == 0 ? Vg.Col(255, 246, 214) : Vg.Darken(Sand, 0.24f));
        for (var i = 0; i < 9; i++)
        {
            var (x, y) = (Rnd(i, 374) * c.W, 296 + (Rnd(i, 375) * 28));
            v.Curve(x - 16, y, x, y - 3.4f, x + 16, y, Vg.WithAlpha(Vg.Darken(Sand, 0.24f), 0.6f), 1.4f);
        }

        // Las conchas que marcan hasta dónde llega el agua; brillan cuando toca mecer.
        var n = (int)(c.W / 34);
        for (var i = 0; i <= n; i++)
        {
            var x = (i + 0.5f) * c.W / (n + 1);
            var y = NapMark + (MathF.Sin(x * 0.03f) * 4) + (i % 2 * 3);
            if (glow > 0.02f)
                v.Soft(x, y, 17, 13, Vg.Col(255, 250, 200), 0.85f * glow, 0.2f);
            v.Ellipse(x + 1, y + 4, 6, 1.8f, Vg.Col(120, 86, 46, 90));
            Trinket(v.At(new Vector2(x, y), ((Rnd(i, 376) - 0.5f) * 1.2f), 1 + (glow * 0.2f)), 5.6f + (Rnd(i, 377) * 1.6f), i % 3 == 1 ? 1 : 0, (i % 4) switch { 0 => Vg.Col(255, 204, 196), 1 => Vg.Col(255, 158, 104), 2 => Vg.Col(214, 196, 240), _ => Vg.Col(255, 236, 210) });
        }

        // La lengua de agua, transparente, con su encaje de espuma.
        if (reach > 0.01f)
        {
            Strip2(c, x => NapShore - 3, x => NapFoam(reach, x, t), Vg.Col(122, 214, 222, 175));
            Strip2(c, x => NapShore - 3, x => (NapShore + NapFoam(reach, x, t)) / 2, Vg.Col(84, 188, 206, 130));
            for (var x = -6f; x < c.W + 8; x += 7)
            {
                var y = NapFoam(reach, x, t);
                v.Circle(x, y - 2, 4.2f + (MathF.Sin((x * 0.9f) + (t * 2)) * 1.4f), Craft.White);
                if (((int)(x / 7) % 3) == 0)
                    v.Ellipse(x + 3, y - 11 - (MathF.Sin(x) * 3), 4.4f, 1.8f, 0, Vg.Col(255, 255, 255, 170), 1.2f);
            }

            for (var x = -20f; x < c.W + 20; x += 44)
                v.Curve(x, NapFoam(reach * 0.55f, x, t), x + 12, NapFoam(reach * 0.55f, x + 12, t) + 4, x + 26, NapFoam(reach * 0.55f, x + 26, t), Vg.Col(255, 255, 255, 190), 1.7f);
        }

        // Las dos palmeras y sus cocos.
        var side = NapSide(c.W);
        v.Ellipse(c.W / 2, 292, side * 0.66f, 9, Vg.Col(110, 78, 44, 80));
        GreatPalm(c, (c.W / 2) - side, 296, 216, -1);
        GreatPalm(c, (c.W / 2) + side, 296, 226, 1);
        SealLights(dl);
    }

    /// <summary>Distancia del centro a cada palmera.</summary>
    internal static float NapSide(float w) => MathF.Min(172, (w / 2) - 34);

    /// <summary>Franja entre dos curvas, de lado a lado.</summary>
    private static void Strip2(Ctx c, Func<float, float> top, Func<float, float> bottom, uint col)
    {
        const float step = 8;
        var flags = c.Dl.Flags;
        c.Dl.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
        for (var x = -step; x < c.W + step; x += step)
            c.Dl.AddQuadFilled(c.P(x, top(x)), c.P(x + step, top(x + step)), c.P(x + step, bottom(x + step)), c.P(x, bottom(x)), col);
        c.Dl.Flags = flags;
    }

    /// <summary>Lo de delante de la playa: hierbas de la duna, lluvia y luz.</summary>
    public static void NapFront(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining)
    {
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        foreach (var (x, y) in new[] { (12f, 334f), (44f, 338f), (c.W - 14, 334f), (c.W - 52, 338f) })
        {
            for (var i = -4; i <= 4; i++)
            {
                var sway = MathF.Sin((t * 1.4f) + x + (i * 0.4f)) * 3;
                v.Curve(x + (i * 2.4f), y, x + (i * 4), y - 20, x + (i * 7.4f) + sway, y - 36 + (MathF.Abs(i) * 3), i % 2 == 0 ? Vg.Col(126, 168, 88) : Vg.Col(158, 192, 104), 2.6f);
            }
        }

        if (raining)
        {
            for (var i = 0; i < 90; i++)
            {
                var y = (((t * (330 + (i % 5 * 40))) + (i * 53)) % (H + 30)) - 20;
                v.Line(((i * 61) + (Rnd(i, 351) * 20)) % c.W, y, (((i * 61) + (Rnd(i, 351) * 20)) % c.W) - 3, y + 13, Vg.Col(222, 236, 250, 110), 1);
            }
        }

        SealLights(dl);
        Lighting(dl, min, max, "nap", t);
    }

    /// <summary>El cangrejo que viene a pellizcar. <paramref name="scared"/>: sale corriendo.</summary>
    internal static void NapCrab(Vg v, float t, bool scared)
    {
        var red = Vg.Col(238, 100, 82);
        var step = t * (scared ? 22 : 9);
        v.Ellipse(0, 3, 17, 3.4f, Vg.Col(120, 86, 46, 90));
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 3; i++)
            {
                var lift = MathF.Max(0, MathF.Sin(step + (i * 2.1f) + s)) * 3;
                v.Curve(s * 9, -4, s * (16 + (i * 2)), -9 - lift + (i * 2), s * (16 + (i * 3.4f)), 2 - lift, Craft.L, 3.4f);
                v.Curve(s * 9, -4, s * (16 + (i * 2)), -9 - lift + (i * 2), s * (16 + (i * 3.4f)), 2 - lift, red, 1.8f);
            }

            // Las pinzas, arriba si se asusta.
            var hand = new Vector2(s * (17 + MathF.Sin(t * 4)), scared ? -24 - (MathF.Sin(t * 20) * 2) : -15 + (MathF.Sin((t * 3) + s) * 2));
            v.Line(s * 9, -8, hand.X, hand.Y, Craft.L, 4.6f);
            v.Line(s * 9, -8, hand.X, hand.Y, red, 2.8f);
            var p = v.At(hand, s * 0.3f);
            p.Fan(new Vector2(0, -4), Craft.Soft(new(-5.4f, 0), new(-6, -8), new(-1.4f, -11), new(-0.6f, -5), new(2, -10), new(6, -6), new(5, 1)), Vg.Lighten(red, 0.08f), Craft.L, 1.6f);
        }

        v.Fan(new Vector2(0, -7), Craft.Soft(new(-14, -7), new(-9, -15), new(0, -17), new(9, -15), new(14, -7), new(8, 1), new(-8, 1)), red, Craft.L, 1.9f);
        v.Curve(-9, -11, -5, -14.6f, 2, -15, Vg.Col(255, 190, 170), 2);
        foreach (var s in new[] { -1, 1 })
        {
            v.Line(s * 4, -14, s * 4.6f, -20, Craft.L, 2.4f);
            v.Circle(s * 4.8f, -22, 3.4f, Craft.White, Craft.L, 1.3f);
            v.Circle((s * 4.8f) - 0.8f, -22 + (scared ? 0 : 0.6f), scared ? 1 : 1.7f, Craft.L);
        }

        if (scared)
            v.Ellipse(0, -5, 2, 2.6f, Craft.L);
        else
            v.Curve(-3, -6, 0, -3.4f, 3, -6, Craft.L, 1.6f);
        v.Star(-7, -8, 2, Vg.Col(255, 170, 140), 0.3f);
    }
}
