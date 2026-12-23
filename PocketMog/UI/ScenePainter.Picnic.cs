using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// El pícnic en el prado del huerto, visto de cerca (330 de alto): el cielo con sus nubes de formas, el prado con el árbol grande, el mantel con la
/// cesta y lo que pasa por delante.
/// </summary>
public static partial class ScenePainter
{
    private const float PicnicLawn = 140;

    /// <summary>El color del mantel, según la estación.</summary>
    internal static uint PicnicCloth => Seasons.Now switch
    {
        Season.Spring => Vg.Col(240, 122, 158),
        Season.Summer => Vg.Col(226, 74, 78),
        Season.Autumn => Vg.Col(232, 132, 58),
        _ => Vg.Col(82, 138, 204),
    };

    /// <summary>Solo el cielo: las nubes con forma van justo después, por detrás de las colinas.</summary>
    public static void PicnicSky(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        var c = new Ctx(dl, min, max, t, Hour);
        var grey = raining ? 0.7f : 0;
        Sky(c, Vg.Mix(Vg.Col(98, 180, 244), Vg.Col(128, 142, 168), grey), Vg.Mix(Vg.Col(228, 244, 248), Vg.Col(190, 198, 210), grey), PicnicLawn - 4, grey);
        SealLights(dl);
    }

    /// <summary>Las formas que toman las nubes; cada una tiene sus frases en «rest_cloud_…».</summary>
    internal static readonly string[] CloudShapes = { "pom", "fish", "heart", "chocobo", "boat", "whale", "nut", "castle", "paissa", "tonberry" };

    private static Vector3[] CloudPuffs(string id) => id switch
    {
        "pom" => new Vector3[] { new(0, 7, 21), new(-15, 9, 14), new(15, 9, 14), new(-18, -9, 9), new(18, -9, 9), new(-22, -17, 5), new(22, -17, 5), new(1, -18, 4), new(4, -25, 3), new(8, -34, 8.4f) },
        "fish" => new Vector3[] { new(0, 0, 17), new(-14, 0, 14), new(13, 1, 13), new(-26, 1, 9), new(24, 2, 8), new(32, 1, 5.4f), new(39, -8, 7.4f), new(39, 10, 7.4f), new(2, -16, 7), new(-6, 15, 5) },
        "heart" => new Vector3[] { new(-12, -8, 14), new(12, -8, 14), new(-7, 4, 13), new(7, 4, 13), new(0, 15, 10), new(0, 24, 5.4f), new(-21, -3, 7), new(21, -3, 7) },
        "chocobo" => new Vector3[] { new(6, 8, 18), new(-8, 8, 14), new(20, 4, 12), new(32, -4, 8), new(39, -12, 6), new(-15, -6, 9), new(-19, -16, 8.4f), new(-22, -26, 11), new(-35, -23, 5.4f), new(-41, -22, 3), new(-14, -37, 5), new(-21, -39, 4), new(-2, 27, 4), new(-3, 34, 3.4f), new(11, 27, 4), new(10, 34, 3.4f) },
        "boat" => new Vector3[] { new(-22, 13, 9), new(-9, 16, 10), new(5, 16, 10), new(19, 14, 10), new(31, 9, 7), new(-33, 9, 6), new(0, 2, 5), new(1, -6, 8), new(1, -17, 7), new(2, -28, 5), new(10, -8, 9), new(18, -1, 7), new(-9, -6, 6) },
        "whale" => new Vector3[] { new(0, 2, 20), new(-18, 5, 17), new(16, 5, 14), new(28, 4, 9), new(37, -2, 6), new(45, -10, 6.4f), new(49, 1, 5), new(-17, -18, 3.4f), new(-17, -25, 3.4f), new(-25, -31, 5), new(-9, -31, 5) },
        "nut" => new Vector3[] { new(0, 9, 17), new(-9, 7, 13), new(9, 7, 13), new(0, 21, 9), new(0, 29, 4), new(-17, -7, 8), new(-6, -11, 9.4f), new(6, -11, 9.4f), new(17, -7, 8), new(0, -21, 4), new(3, -27, 3) },
        "castle" => new Vector3[] { new(-22, 13, 10), new(-8, 14, 10), new(8, 14, 10), new(22, 13, 10), new(-23, 1, 9), new(23, 1, 9), new(-23, -11, 8), new(23, -11, 8), new(0, 2, 11), new(0, -11, 9.4f), new(0, -23, 7), new(0, -32, 4), new(-23, -21, 4), new(23, -21, 4) },
        "paissa" => new Vector3[] { new(0, 8, 20), new(-11, 12, 13), new(11, 12, 13), new(0, -13, 14), new(-23, 4, 7), new(23, 4, 7), new(-28, 12, 4), new(28, 12, 4), new(-3, -28, 4), new(4, -31, 3.4f), new(-8, 31, 3.6f), new(8, 31, 3.6f) },
        _ => new Vector3[] { new(0, 8, 15), new(-6, 21, 12), new(7, 21, 12), new(-15, 25, 7), new(16, 25, 7), new(0, -11, 13), new(0, -23, 5), new(-17, 6, 5), new(-24, 9, 4), new(-28, 16, 6), new(17, 7, 5), new(24, 4, 4), new(31, -1, 3), new(36, -6, 2.2f) },
    };

    /// <summary>Una nube con forma. <paramref name="found"/>: de 0 a 1, lo que brilla porque ya la han visto.</summary>
    internal static void ShapeCloud(Vg v, string id, float t, float found, bool grey)
    {
        var (day, dusk) = LightAt(Hour);
        var behind = Vg.Mix(Vg.Mix(Vg.Col(62, 68, 122), Vg.Col(168, 206, 244), day), Vg.Col(226, 150, 150), dusk * 0.7f);
        var light = Vg.Mix(grey ? Vg.Col(206, 212, 224) : Craft.White, Vg.Col(255, 208, 180), dusk * 0.55f);
        light = Vg.Mix(behind, light, 0.4f + (0.6f * Math.Max(day, dusk)));
        light = Vg.Mix(light, Vg.Col(255, 246, 206), found * 0.5f);
        var low = Vg.Mix(light, behind, 0.46f);
        var puffs = CloudPuffs(id);
        if (found > 0.01f)
            v.Soft(0, 0, 66, 54, Vg.Col(255, 232, 150), 0.5f * found, 0.1f);
        foreach (var p in puffs)
            v.Circle(p.X, p.Y + 1.6f, p.Z + 1.4f, low);
        for (var i = 0; i < puffs.Length; i++)
        {
            var p = puffs[i];
            var puff = MathF.Sin((t * 0.7f) + i) * 0.5f;
            v.Circle(p.X - (p.Z * 0.07f), p.Y - (p.Z * 0.1f), (p.Z * 0.92f) + puff, light);
        }

        // Los remolinos que le dan volumen.
        for (var i = 0; i < puffs.Length; i += 2)
        {
            var p = puffs[i];
            if (p.Z > 9)
                v.Arc(p.X, p.Y, p.Z * 0.62f, p.Z * 0.6f, 0.5f, 2.1f, Vg.WithAlpha(low, 0.75f), 1.6f);
        }

        // Lo justo para que se reconozca.
        var ink = Vg.Mix(low, Vg.Col(76, 96, 150), 0.42f);
        switch (id)
        {
            case "pom":
                v.Curve(-11, 6, -8, 9, -5, 6, ink, 2);
                v.Curve(5, 6, 8, 9, 11, 6, ink, 2);
                v.Ellipse(0, 11, 3, 2.2f, ink);
                break;
            case "fish":
                v.Circle(-20, -3, 2.2f, ink);
                v.Arc(-8, 0, 7, 9, -1, 1, ink, 1.6f);
                break;
            case "chocobo":
                v.Circle(-24, -28, 1.9f, ink);
                v.Arc(12, 6, 10, 7, 0.2f, 2.4f, ink, 1.8f);
                break;
            case "whale":
                v.Circle(-24, 1, 2, ink);
                v.Curve(-33, 10, -26, 14, -18, 11, ink, 1.7f);
                break;
            case "nut":
                v.Curve(-21, -2, 0, 5, 21, -2, ink, 1.9f);
                break;
            case "castle":
                v.Arc(0, 20, 5, 9, MathF.PI, MathF.Tau, ink, 1.8f);
                foreach (var x in new[] { -23f, 0f, 23f })
                    v.Line(x, -12, x, -7, ink, 2);
                break;
            case "paissa":
                v.Circle(-5, -15, 1.8f, ink);
                v.Circle(5, -15, 1.8f, ink);
                v.Tri(-3.4f, -10, 3.4f, -10, 0, -5, ink);
                break;
            case "tonberry":
                v.Circle(-5, -11, 2, ink);
                v.Circle(5, -11, 2, ink);
                break;
        }
    }

    /// <summary>Una estrella fugaz: la cabeza en el origen y la cola hacia atrás. <paramref name="k"/>: de 0 a 1, por dónde va.</summary>
    internal static void ShootingStar(Vg v, float k, bool wished)
    {
        var a = MathF.Sin(Math.Clamp(k, 0, 1) * MathF.PI);
        var col = wished ? Vg.Col(255, 214, 120) : Vg.Col(236, 244, 255);
        for (var i = 8; i > 0; i--)
            v.Line(i * 7, -i * 3.4f, (i - 1) * 7, -(i - 1) * 3.4f, Vg.WithAlpha(col, a * (1 - (i / 9f)) * 0.8f), 3.6f - (i * 0.36f));
        v.Soft(0, 0, 14, 14, col, 0.6f * a);
        v.Star(0, 0, 5.4f, Vg.WithAlpha(Craft.White, a), k * 5);
    }

    /// <summary>El prado: colinas, la valla del huerto, el árbol grande con sus luces y las flores de la estación.</summary>
    public static void PicnicMeadow(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining, string? fence)
    {
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        var look = Seasonal();
        HolyMount(c, c.W * 0.7f, PicnicLawn - 4, 58, Vg.Mix(Vg.Col(124, 142, 196), Vg.Col(172, 178, 216), c.Day));
        Hills(c, PicnicLawn, look.Snow ? Vg.Col(196, 212, 224) : Vg.Mix(look.Grass, Vg.Col(120, 170, 170), 0.4f), look.Snow ? Vg.Col(222, 234, 240) : Vg.Mix(look.Grass, Vg.Col(130, 188, 150), 0.3f), 58);

        // La casita del huerto, a lo lejos, con su chimenea.
        var home = Stand(c, c.W * 0.86f, PicnicLawn + 1, 1.05f);
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.2f) + (i * 0.25f)) % 1;
            home.Soft(12 + (k * 9) + (MathF.Sin((t * 0.8f) + i) * 2), -46 - (k * 30), 5 + (k * 8), 4 + (k * 6), Vg.Col(246, 246, 250), 0.6f * MathF.Sin(k * MathF.PI));
        }

        Craft.Block(home, 8, -45, 16, -26, 1.4f, Vg.Col(196, 120, 98), 1.1f);
        Craft.Block(home, -20, -24, 20, 1, 1.6f, Vg.Col(252, 240, 216), 1.3f);
        home.Fan(new Vector2(0, -30), Craft.Soft(new(-28, -22), new(-14, -36), new(0, -44), new(14, -36), new(28, -22), new(0, -24)), look.Snow ? Vg.Col(244, 248, 255) : Vg.Col(222, 104, 92), Craft.L, 1.5f);
        home.Curve(-20, -26, -8, -36, 2, -40, Vg.Col(255, 255, 255, 120), 1.4f);
        Craft.Block(home, -4, -14, 5, 1, 1.4f, Vg.Col(166, 108, 74), 1.1f);
        foreach (var x in new[] { -13f, 12.5f })
        {
            home.Rect(x - 4, -16, x + 4, -8, Vg.Mix(Vg.Col(255, 216, 120), Vg.Col(158, 206, 232), c.Day), Craft.L, 1.1f);
            home.Line(x, -16, x, -8, Craft.L, 0.9f);
        }

        AddLight(home.P(-13, -12), 9 * c.S, Warm);

        // La hierba, que se va haciendo honda hacia delante, y el caminito.
        var grass = look.Grass;
        Strip(c, x => PicnicLawn + (MathF.Sin((x * 0.016f) + 2) * 3), H, grass, Vg.Lighten(grass, 0.35f), 2.2f);
        c.Grad(180, H, Vg.WithAlpha(grass, 0), Vg.WithAlpha(Vg.Darken(grass, 0.26f), 0.85f));
        GardenPainter.Fence(v, fence, -8, c.W + 8, 170, t);
        for (var i = 0; i < 26; i++)
        {
            var (x, y) = (Rnd(i, 411) * c.W, 178 + (Rnd(i, 412) * 150));
            var k = 0.6f + ((y - 178) / 150 * 0.7f);
            if (look.Snow && i % 2 == 0)
                v.Ellipse(x, y, (9 + (Rnd(i, 413) * 14)) * k, (2.4f + (Rnd(i, 414) * 2)) * k, Vg.Col(255, 255, 255, 205));
            else
                Tuft(c, x, y, k, Vg.Darken(grass, 0.16f + (Rnd(i, 415) * 0.1f)), i);
        }

        // Luz que se cuela entre las hojas.
        if (c.Day > 0.4f && !raining)
        {
            for (var i = 0; i < 9; i++)
                v.Ellipse((c.W * 0.05f) + (i * 26) + (MathF.Sin((t * 0.5f) + i) * 3), 238 + (i * 31 % 58), 11 + (i % 3 * 4), 3.6f, Vg.Col(255, 255, 210, (int)(60 * c.Day)));
        }

        // El árbol grande, con una casita para pájaros, y otro al fondo.
        var trunk = Vg.Col(136, 94, 72);
        var far = c.W * 0.965f;
        if (Seasons.Now == Season.Spring)
        {
            Sakura(c, far, 206, 100);
            Sakura(c, c.W * 0.085f, 234, 176);
        }
        else
        {
            Tree(c, far, 206, 96, look.Leaf2, trunk);
            Tree(c, c.W * 0.085f, 234, 164, look.Leaf, trunk);
        }

        BirdHouse(Stand(c, c.W * 0.085f, 168), t, look.Snow);

        // La guirnalda de bombillas, del árbol grande al otro.
        var (from, to) = (new Vector2(c.W * 0.15f, 118), new Vector2(c.W * 0.9f, 142));
        var sag = new Vector2((from.X + to.X) / 2, 188);
        v.Curve(from.X, from.Y, sag.X, sag.Y, to.X, to.Y, Vg.Col(96, 72, 66), 1.4f);
        for (var i = 1; i < 12; i++)
        {
            var k = i / 12f;
            var p = (((1 - k) * (1 - k)) * from) + ((2 * k * (1 - k)) * sag) + ((k * k) * to);
            var sway = MathF.Sin((t * 1.3f) + i) * 0.16f;
            var b = v.At(p, sway);
            var col = (i % 4) switch { 0 => Vg.Col(255, 208, 110), 1 => Vg.Col(255, 150, 140), 2 => Vg.Col(150, 220, 200), _ => Vg.Col(190, 176, 250) };
            Craft.Round(b, -1.6f, 0, 1.6f, 3, 0.6f, Vg.Col(110, 84, 74));
            b.Ellipse(0, 6, 3.2f, 3.9f, Vg.Mix(Vg.Lighten(col, 0.4f), col, c.Day), Craft.L, 1);
            b.Ellipse(-1, 4.6f, 1, 1.3f, Craft.White);
            AddLight(b.P(0, 6), 6.4f * c.S, col);
        }

        // Las flores, las setas o el muñeco de nieve.
        for (var i = 0; i < 15; i++)
        {
            var (x, y) = (Rnd(i, 421) * c.W, 192 + (Rnd(i, 422) * 128));
            if (MathF.Abs(x - (c.W / 2)) < 158 && y > 222)
                continue;
            if (look.Snow)
                continue;
            if (Seasons.Now == Season.Autumn)
            {
                if (i % 3 == 0)
                    Toadstool(c, x, y, 9, 7, i % 2 == 0 ? Vg.Col(224, 84, 74) : Vg.Col(222, 160, 92), i);
                continue;
            }

            v.Curve(x, y, x + 1, y - 5, x, y - 9, Vg.Darken(grass, 0.3f), 1.3f);
            MogPainter.Blossom(v, x, y - 11, 3.6f, Vg.Hsv((i * 0.137f) % 1f, 0.36f, 1), Craft.Gold, Vg.Col(130, 90, 110), i);
        }

        if (look.Snow)
            Snowman(c, c.W * 0.9f, 268);
        SealLights(dl);
        Lighting(dl, min, max, "picnic", t);
    }

    /// <summary>Una casita para pájaros colgada del tronco, con quien vive dentro.</summary>
    private static void BirdHouse(Vg v, float t, bool snow)
    {
        Craft.Block(v, -8.6f, -14, 8.6f, 3, 1.6f, Vg.Col(130, 182, 206), 1.4f);
        v.Fan(new Vector2(0, -17), new Vector2[] { new(-12, -13), new(0, -23), new(12, -13) }, snow ? Craft.White : Vg.Col(226, 116, 92), Craft.L, 1.5f);
        v.Circle(0, -6.4f, 4.2f, Vg.Col(66, 44, 50), Craft.L, 1.1f);
        v.Line(0, -0.6f, 0, 2, Craft.L, 2.2f);
        var peek = Math.Clamp(MathF.Sin(t * 0.6f) * 3, 0, 1);
        if (peek > 0.02f)
        {
            v.Circle(0, -6.2f + ((1 - peek) * 4), 3.4f, Vg.Col(250, 206, 92));
            v.Circle(-1.2f, -7 + ((1 - peek) * 4), 0.7f, Craft.L);
            v.Circle(1.4f, -7 + ((1 - peek) * 4), 0.7f, Craft.L);
            v.Tri(-1.1f, -5.8f + ((1 - peek) * 4), 1.3f, -5.8f + ((1 - peek) * 4), 0.1f, -4.2f + ((1 - peek) * 4), Vg.Col(240, 130, 60));
        }
    }

    // ---------------- El mantel ----------------

    /// <summary>Un punto del mantel: <paramref name="u"/> y <paramref name="q"/>, de 0 a 1, a lo ancho y a lo hondo.</summary>
    private static Vector2 OnCloth(float mid, float u, float q, float open)
    {
        var half = (116 + (42 * q)) * open;
        return new Vector2(mid + (((u * 2) - 1) * half), 232 + (82 * q) + (MathF.Sin((u * 9) + (q * 4)) * 0.8f));
    }

    /// <summary>El mantel de cuadros, con sus flecos. <paramref name="open"/>: de 0 a 1, lo que se ha extendido ya.</summary>
    public static void PicnicBlanket(Vg v, float mid, float open, float t)
    {
        var red = PicnicCloth;
        var cream = Vg.Col(255, 250, 238);
        var soft = Vg.Mix(cream, red, 0.45f);
        const int nx = 14;
        const int ny = 6;
        open = Math.Clamp(open, 0.05f, 1);
        v.Ellipse(mid, 278, 166 * open, 50, Vg.Col(30, 60, 34, 60));

        // Los flecos, por delante y por detrás.
        for (var i = 0; i <= 44; i++)
        {
            var u = i / 44f;
            var a = OnCloth(mid, u, 1, open);
            v.Line(a.X, a.Y, a.X + (((u * 2) - 1) * 1.4f), a.Y + 5.6f, Craft.L, 2.6f);
            v.Line(a.X, a.Y, a.X + (((u * 2) - 1) * 1.4f), a.Y + 5, cream, 1.4f);
        }

        Span<Vector2> edge = stackalloc Vector2[4] { OnCloth(mid, 0, 0, open), OnCloth(mid, 1, 0, open), OnCloth(mid, 1, 1, open), OnCloth(mid, 0, 1, open) };
        v.Poly(edge, cream, Craft.L, 2.4f);
        for (var j = 0; j < ny; j++)
        {
            for (var i = 0; i < nx; i++)
            {
                if (i % 2 == 1 && j % 2 == 1)
                    continue;
                var (a, b) = (OnCloth(mid, i / (float)nx, j / (float)ny, open), OnCloth(mid, (i + 1) / (float)nx, j / (float)ny, open));
                var (d, e) = (OnCloth(mid, (i + 1) / (float)nx, (j + 1) / (float)ny, open), OnCloth(mid, i / (float)nx, (j + 1) / (float)ny, open));
                v.Dl.AddQuadFilled(v.P(a), v.P(b), v.P(d), v.P(e), i % 2 == 0 && j % 2 == 0 ? red : soft);
            }
        }

        // Los hilos de la tela y el pespunte del borde.
        for (var j = 1; j < ny * 3; j++)
        {
            var (a, b) = (OnCloth(mid, 0, j / (ny * 3f), open), OnCloth(mid, 1, j / (ny * 3f), open));
            v.Line(a.X, a.Y, b.X, b.Y, Vg.WithAlpha(cream, 0.13f), 0.8f);
        }

        foreach (var q in new[] { 0.05f, 0.95f })
        {
            var (a, b) = (OnCloth(mid, 0.02f, q, open), OnCloth(mid, 0.98f, q, open));
            Craft.Stitch(v, a, b, Vg.WithAlpha(Vg.Darken(red, 0.3f), 0.8f), 4);
        }

        // Arrugas suaves y una esquina doblada.
        v.Curve(mid - (96 * open), 250, mid - (60 * open), 262, mid - (20 * open), 256, Vg.Col(120, 60, 70, 50), 3);
        v.Curve(mid + (30 * open), 300, mid + (70 * open), 292, mid + (118 * open), 300, Vg.Col(120, 60, 70, 50), 3);
        if (open > 0.98f)
        {
            var p = OnCloth(mid, 1, 1, open);
            v.Poly(new Vector2[] { p + new Vector2(-26, -1), p + new Vector2(-2, -16), p + new Vector2(-24, -13) }, Vg.Darken(cream, 0.08f), Craft.L, 1.5f);
        }
    }

    /// <summary>La cesta de mimbre, con la servilleta, el pan y la botella asomando.</summary>
    internal static void PicnicBasket(Vg v, float t, bool open = true)
    {
        Craft.Shadow(v, 2, 2, 31, 5.4f);
        var cane = Vg.Col(218, 162, 96);
        if (open)
        {
            // La botella y la barra de pan.
            var b = v.At(new Vector2(-12, -20), -0.16f);
            var glass = Seasons.Now == Season.Winter ? Vg.Col(196, 92, 84) : Vg.Col(120, 190, 150);
            Craft.Round(b, -5, -18, 5, 4, 3.4f, glass, Craft.L, 1.5f);
            Craft.Round(b, -2.4f, -27, 2.4f, -16, 1.4f, glass, Craft.L, 1.4f);
            Craft.Block(b, -3, -31, 3, -26, 1, Vg.Col(224, 178, 120), 1.2f);
            b.Rect(-5, -11, 5, -3, Craft.Linen);
            b.Heart(0, -6.6f, 3, Vg.Col(236, 88, 110));
            b.Line(-2.8f, -15, -2.8f, -12, Vg.Col(255, 255, 255, 190), 1.4f);
            var l = v.At(new Vector2(10, -20), 0.42f);
            Craft.Round(l, -5.6f, -26, 5.6f, 6, 5.4f, Vg.Col(232, 168, 92), Craft.L, 1.6f);
            for (var i = 0; i < 4; i++)
                l.Curve(-3.6f, -19 + (i * 6), 0, -21 + (i * 6), 3.8f, -17.4f + (i * 6), Vg.Col(255, 226, 168), 2);
        }

        // El asa, el cuerpo trenzado y el borde.
        v.Arc(0, -21, 24, 24, MathF.PI, MathF.Tau, Craft.L, 5.4f);
        v.Arc(0, -21, 24, 24, MathF.PI, MathF.Tau, cane, 3.2f);
        for (var i = 0; i < 13; i++)
        {
            var (s, k) = MathF.SinCos(MathF.PI + (i * MathF.PI / 12));
            v.Line((k * 22.4f), -21 + (s * 22.4f), (k * 25.6f), -21 + (s * 25.6f), Vg.Darken(cane, 0.3f), 1);
        }

        v.Fan(new Vector2(0, -10), Craft.Soft(new(-28, -20), new(28, -20), new(25, -4), new(20, 1), new(-20, 1), new(-25, -4)), cane, Craft.L, 1.8f);
        for (var j = 0; j < 4; j++)
        {
            for (var i = 0; i < 9; i++)
            {
                var x = -21.6f + (i * 5.4f) + (j % 2 * 2.7f);
                if (MathF.Abs(x) > 24 - j)
                    continue;
                var y = -16.4f + (j * 4.4f);
                v.Curve(x - 2.6f, y, x, y - 2.2f, x + 2.6f, y, (i + j) % 2 == 0 ? Vg.Lighten(cane, 0.34f) : Vg.Darken(cane, 0.24f), 2);
            }
        }

        // La servilleta de cuadros, que cuelga.
        var red = PicnicCloth;
        v.Fan(new Vector2(2, -18), Craft.Soft(new(-16, -21), new(18, -21), new(14, -12), new(4, -5), new(-7, -12)), Craft.Linen, Craft.L, 1.4f);
        foreach (var x in new[] { -8f, 0f, 8f })
            v.Line(x, -20, x + (x * -0.16f) + 1, -12 + MathF.Abs(x * 0.2f), Vg.WithAlpha(red, 0.75f), 2);
        v.Curve(-11, -16, 1, -13, 12, -16, Vg.WithAlpha(red, 0.75f), 2);
        Craft.Round(v, -29, -23.4f, 29, -19, 2, Vg.Lighten(cane, 0.12f), Craft.L, 1.5f);
        v.Line(-26, -22, 26, -22, Vg.Col(255, 236, 190, 190), 1.1f);
        if (open)
            return;
        v.Fan(new Vector2(0, -27), Craft.Soft(new(-28, -23), new(-18, -31), new(0, -33), new(18, -31), new(28, -23)), Vg.Lighten(cane, 0.06f), Craft.L, 1.6f);
        v.Heart(0, -26 + (MathF.Sin(t * 2) * 0.3f), 3.4f, Vg.Col(236, 88, 110));
    }

    /// <summary>La jarra (de limonada o de chocolate caliente) con sus dos vasos.</summary>
    internal static void PicnicJug(Vg v, float t)
    {
        var hot = Seasons.Now == Season.Winter;
        Craft.Shadow(v, 0, 2, 20, 3.6f);
        var glass = hot ? Vg.Col(236, 104, 98) : Vg.Col(226, 246, 250, 210);
        v.Arc(10, -13, 7, 8, -1.4f, 1.5f, Craft.L, 4);
        v.Arc(10, -13, 7, 8, -1.4f, 1.5f, hot ? Vg.Darken(glass, 0.1f) : Vg.Col(200, 232, 242), 2.2f);
        v.Fan(new Vector2(0, -12), Craft.Soft(new(-8, -25), new(8, -25), new(11, -12), new(9, 0), new(-9, 0), new(-11, -12)), glass, Craft.L, 1.6f);
        if (!hot)
        {
            v.Fan(new Vector2(0, -8), Craft.Soft(new(-9.4f, -17), new(9.4f, -17), new(9.6f, -10), new(8, -1.4f), new(-8, -1.4f), new(-9.6f, -10)), Vg.Col(255, 226, 104));
            foreach (var (x, y) in new[] { (-3f, -12f), (4f, -7f) })
            {
                v.Circle(x, y, 3.6f, Vg.Col(255, 246, 180), Vg.Col(240, 190, 60), 1);
                for (var i = 0; i < 3; i++)
                {
                    var (s, k) = MathF.SinCos(i * MathF.PI / 3);
                    v.Line(x - (k * 3), y - (s * 3), x + (k * 3), y + (s * 3), Vg.Col(248, 206, 84), 0.7f);
                }
            }
        }
        else
        {
            v.Star(0, -12, 5, Vg.Col(255, 230, 170), 0.3f);
            for (var i = 0; i < 3; i++)
            {
                var k = ((t * 0.4f) + (i / 3f)) % 1;
                v.Soft(-3 + (i * 3), -28 - (k * 22), 6 + (k * 5), 5 + (k * 4), Craft.White, 0.6f * MathF.Sin(k * MathF.PI));
            }
        }

        v.Ellipse(0, -25, 8, 2.2f, Vg.Lighten(glass, 0.3f), Craft.L, 1.2f);
        v.Line(-6, -20, -7, -8, Vg.Col(255, 255, 255, 200), 1.7f);
        foreach (var x in new[] { -19f, 22f })
        {
            v.Poly(new Vector2[] { new(x - 4.6f, -11), new(x + 4.6f, -11), new(x + 3.6f, 1), new(x - 3.6f, 1) }, hot ? Vg.Col(255, 248, 236) : Vg.Col(226, 246, 250, 220), Craft.L, 1.3f);
            v.Poly(new Vector2[] { new(x - 4, -8), new(x + 4, -8), new(x + 3.2f, 0), new(x - 3.2f, 0) }, hot ? Vg.Col(150, 92, 62) : Vg.Col(255, 226, 104));
            v.Line(x + 1, -9, x + 4, -17, hot ? Vg.Col(150, 92, 62, 0) : Vg.Col(236, 96, 110), 1.6f);
        }
    }

    /// <summary>El plato grande del centro. Encima van los trozos de lo que se come.</summary>
    internal static void PicnicPlate(Vg v)
    {
        v.Ellipse(1, 3, 37, 9.4f, Vg.Col(110, 50, 60, 70));
        v.Ellipse(0, 0, 36, 10.4f, Vg.Col(214, 222, 236), Craft.L, 1.6f);
        v.Ellipse(0, -1.4f, 35, 9.6f, Craft.White);
        v.Ellipse(0, -1, 26, 6.6f, Vg.Col(232, 238, 248), Vg.Col(176, 196, 226), 1);
        for (var i = 0; i < 16; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 16);
            v.Circle(k * 30.4f, -1.2f + (s * 8.1f), 1.1f, Vg.Col(104, 156, 220));
        }
    }

    /// <summary>Un cojín en el que se sienta cada uno.</summary>
    internal static void PicnicCushion(Vg v, uint col)
    {
        v.Ellipse(0, 4, 35, 9, Vg.Col(110, 50, 60, 70));
        v.Ellipse(0, 1, 34, 9.6f, Vg.Darken(col, 0.24f), Craft.L, 1.6f);
        v.Ellipse(0, -1.6f, 33, 8.4f, col);
        v.Ellipse(0, -2, 27, 6.4f, 0, Vg.WithAlpha(Craft.White, 0.5f), 1.2f);
        foreach (var s in new[] { -1, 1 })
            Craft.Knob(v, s * 34, 0.6f, 2.6f, Craft.Gold);
    }

    /// <summary>Una hormiga con su miga. <paramref name="load"/>: lleva comida; <paramref name="flee"/>: huye.</summary>
    internal static void PicnicAnt(Vg v, float t, bool load, bool flee)
    {
        var ink = Vg.Col(74, 46, 52);
        var step = t * (flee ? 26 : 13);
        v.Ellipse(0, 1.6f, 7, 1.6f, Vg.Col(80, 40, 50, 70));
        for (var i = -1; i <= 1; i++)
        {
            var lift = MathF.Sin(step + (i * 2)) * 1.4f;
            v.Line(i * 1.6f, -1.6f, (i * 3.4f) - 1 + lift, 1.6f, ink, 1);
            v.Line(i * 1.6f, -1.6f, (i * 3.4f) + 1 - lift, 1.6f, ink, 1);
        }

        v.Ellipse(-4.4f, -2.8f, 3.4f, 2.6f, Vg.Col(104, 66, 66), ink, 0.9f);
        v.Ellipse(0, -2.6f, 2, 1.7f, ink);
        v.Circle(3.6f, -3.2f, 2.4f, Vg.Col(104, 66, 66), ink, 0.9f);
        v.Circle(4.5f, -3.7f, 0.8f, Craft.White);
        v.Curve(4.4f, -5, 6, -7.4f, 8, -7, ink, 0.8f);
        v.Curve(3.4f, -5.2f, 4, -8, 6, -8.6f, ink, 0.8f);
        if (load)
            v.Fan(new Vector2(-1, -8), Craft.Soft(new(-5, -6), new(-3, -11), new(2, -10.6f), new(4, -7), new(0, -5)), Vg.Col(248, 214, 142), Craft.L, 1);
    }

    /// <summary>La sombrilla grande para cuando llueve: <paramref name="back"/>, el palo (por detrás); si no, la tela.</summary>
    internal static void PicnicParasol(Vg v, bool back, float t)
    {
        var red = PicnicCloth;
        if (back)
        {
            Craft.Round(v, -2.8f, -134, 2.8f, 0, 1.4f, Vg.Col(232, 206, 160), Craft.L, 1.4f);
            v.Line(-0.9f, -130, -0.9f, -4, Vg.Col(255, 246, 220), 1.2f);
            return;
        }

        var sway = v.At(new Vector2(0, -126), MathF.Sin(t * 0.9f) * 0.012f);
        const int n = 8;
        for (var i = 0; i < n; i++)
        {
            var (x0, x1) = (-154 + (i * 38.5f), -154 + ((i + 1) * 38.5f));
            var col = i % 2 == 0 ? red : Vg.Col(255, 250, 238);
            sway.Poly(new Vector2[] { new(x0 * 0.1f, -44), new(x1 * 0.1f, -44), new(x1, 6 + (2 * MathF.Cos(i * 1.2f))), new((x0 + x1) / 2, 13), new(x0, 6 + (2 * MathF.Cos((i - 1) * 1.2f))) }, col, Craft.L, 1.6f);
            sway.Line(((x0 + x1) * 0.05f), -40, (x0 + x1) / 2, 8, Vg.WithAlpha(Vg.Darken(col, 0.16f), 0.6f), 1.4f);
        }

        sway.Curve(-118, -10, -60, -34, -8, -42, Vg.Col(255, 255, 255, 130), 3);
        Craft.Knob(sway, 0, -47, 5, Craft.Gold);

        // Las gotas que resbalan por el borde.
        for (var i = 0; i < 9; i++)
        {
            var k = ((t * 1.1f) + (i * 0.37f)) % 1;
            sway.Circle(-136 + (i * 34), 14 + (k * k * 90), 1.7f * (1 - (k * 0.5f)), Vg.Col(214, 236, 252, (int)(230 * (1 - k))));
        }
    }

    /// <summary>Lo de delante: hierbas altas y flores, mariposas o luciérnagas, lo que cae del cielo y la luz.</summary>
    public static void PicnicFront(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining)
    {
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        var look = Seasonal();
        var snow = look.Snow;
        foreach (var (x, y, seed) in new[] { (10f, 336f, 0), (46f, 341f, 1), (c.W - 12, 336f, 2), (c.W - 50, 341f, 3) })
        {
            for (var i = -4; i <= 4; i++)
            {
                var sway = MathF.Sin((t * 1.2f) + x + (i * 0.4f)) * 3;
                v.Curve(x + (i * 3), y, x + (i * 4.4f), y - 20, x + (i * 7.6f) + sway, y - 38 + (MathF.Abs(i) * 4), i % 2 == 0 ? Vg.Darken(look.Grass, 0.26f) : Vg.Darken(look.Grass, 0.1f), 3);
                if (!snow && i % 3 == 0 && Seasons.Now != Season.Autumn)
                    MogPainter.Blossom(v, x + (i * 7.6f) + sway, y - 40 + (MathF.Abs(i) * 4), 5, Vg.Hsv((0.9f + (seed * 0.21f)) % 1f, 0.4f, 1), Craft.Gold, Vg.Col(130, 90, 110), i);
            }

            if (snow)
                v.Ellipse(x, y - 4, 34, 11, Craft.White);
        }

        if (!raining && !snow && c.Day > 0.4f)
        {
            Butterfly(c, (c.W * 0.24f) + (MathF.Sin(t * 0.31f) * 60), 206 + (MathF.Sin(t * 0.83f) * 18), Vg.Col(255, 206, 96), 0);
            Butterfly(c, (c.W * 0.78f) + (MathF.Sin((t * 0.27f) + 2) * 50), 214 + (MathF.Sin((t * 0.71f) + 1) * 20), Vg.Col(150, 206, 250), 1.7f);
        }

        if (raining)
        {
            if (snow)
                Snow(c, 46);
            else
                PicnicRain(c);
        }
        else
        {
            GardenPainter.SeasonAmbience(v, c.W, 340, t, Seasons.Now, c.Day);
            if (c.Night > 0.4f && !snow)
                Fireflies(c, 12, 190, 316, Vg.Col(220, 255, 140));
        }

        SealLights(dl);

        // De noche, un velo suave: a los que comen los alumbra el farol del mantel.
        if (c.Night > 0.02f)
        {
            dl.AddRectFilled(min, max, Vg.Col(24, 26, 78, (int)(44 * c.Night)));
            v.Soft(c.W / 2, 262, 200, 96, Vg.Col(255, 190, 104), 0.2f * c.Night * (0.96f + (0.04f * MathF.Sin(t * 7))));
        }
    }

    /// <summary>El farol que se enciende en el mantel al anochecer.</summary>
    internal static void PicnicLantern(Vg v, float t)
    {
        v.Soft(0, -16, 46, 40, Vg.Col(255, 206, 120), 0.75f + (0.05f * MathF.Sin(t * 8)), 0.1f);
        v.Ellipse(0, 1, 11, 2.6f, Vg.Col(110, 50, 60, 80));
        v.Arc(0, -27, 7, 9, MathF.PI, MathF.Tau, Craft.L, 2.2f);
        Craft.Round(v, -9, -4, 9, 1, 2, Vg.Col(92, 130, 120), Craft.L, 1.4f);
        Craft.Round(v, -7, -24, 7, -4, 3, Vg.Col(255, 240, 184), Craft.L, 1.4f);
        Craft.Flame(v, 0, -6, 4, 13, t, 2);
        foreach (var x in new[] { -4.4f, 4.4f })
            v.Line(x, -23, x, -5, Vg.WithAlpha(Craft.L, 0.7f), 1);
        Craft.Round(v, -8.4f, -28, 8.4f, -23, 2, Vg.Col(92, 130, 120), Craft.L, 1.4f);
    }

    private static void PicnicRain(Ctx c)
    {
        for (var i = 0; i < 90; i++)
        {
            var x = ((i * 61) + (Rnd(i, 351) * 20)) % c.W;
            var y = (((c.T * (330 + (i % 5 * 40))) + (i * 53)) % (H + 30)) - 20;

            // Debajo de la sombrilla no llueve.
            if (MathF.Abs(x - (c.W / 2)) < 150 && y > 108)
                continue;
            c.Vg.Line(x, y, x - 3, y + 13, Vg.Col(222, 236, 250, 120), 1);
        }
    }

    /// <summary>El rincón del pícnic en el huerto: el mantel doblado con la cesta encima. <paramref name="done"/>: hoy ya se ha hecho.</summary>
    public static void PicnicCorner(Vg v, bool done, float t)
    {
        var red = PicnicCloth;
        v.Ellipse(1, 2, 40, 8, Vg.Col(30, 60, 34, 70));
        v.Poly(new Vector2[] { new(-30, -10), new(30, -10), new(39, 5), new(-39, 5) }, Vg.Col(255, 250, 238), Craft.L, 1.8f);
        for (var i = 0; i < 8; i++)
        {
            for (var j = 0; j < 2; j++)
            {
                if (i % 2 == 1 && j % 2 == 1)
                    continue;
                float X(float u, float q) => ((u * 2) - 1) * (30 + (9 * q));
                var (u0, u1, q0, q1) = (i / 8f, (i + 1) / 8f, j / 2f, (j + 1) / 2f);
                v.Dl.AddQuadFilled(v.P(X(u0, q0), -10 + (15 * q0)), v.P(X(u1, q0), -10 + (15 * q0)), v.P(X(u1, q1), -10 + (15 * q1)), v.P(X(u0, q1), -10 + (15 * q1)), i % 2 == 0 && j % 2 == 0 ? red : Vg.Mix(Vg.Col(255, 250, 238), red, 0.45f));
            }
        }

        PicnicBasket(v.At(new Vector2(-4, -2), 0, 0.92f), t, !done);
        if (done)
        {
            // Unas migas y un pajarito que aprovecha.
            foreach (var (x, y) in new[] { (24f, 0f), (28f, 2f), (21f, 2.6f) })
                v.Circle(x, y, 1, Vg.Col(222, 170, 104));
            var peck = MathF.Max(0, MathF.Sin(t * 3.4f)) * 0.5f;
            var b = v.At(new Vector2(33, 0), -peck * 0.7f);
            b.Fan(new Vector2(0, -5), Craft.Soft(new(-1, 0), new(5, -2), new(9, -7), new(3, -8), new(0, -12), new(-5, -10), new(-5, -4)), Vg.Col(120, 176, 226), Craft.L, 1.3f);
            b.Circle(-3, -8.6f, 0.9f, Craft.L);
            b.Tri(-6, -8.6f, -6, -6.6f, -9, -7.2f, Vg.Col(246, 170, 70), Craft.L, 0.7f);
        }
        else
        {
            v.Heart(26, -33 + (MathF.Sin(t * 2.2f) * 2), 5, Vg.Col(236, 88, 110));
        }
    }
}
