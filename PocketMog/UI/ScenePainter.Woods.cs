using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Los doce Bosques Moguris, vistos desde el claro donde se caza: árboles al fondo, suelo despejado delante y unas plantas en primer plano.
/// Primero <see cref="Woods"/>, luego el moogle y el bicho, y al final <see cref="WoodsFront"/>.
/// </summary>
public static unsafe partial class ScenePainter
{
    /// <summary>Altura a la que empieza el suelo del claro (unidades; alto = 330).</summary>
    public const float WoodFloor = 196;

    /// <summary>Colores de cada bosque: cielo arriba y abajo, copas lejanas y suelo (lejos y cerca).</summary>
    private readonly record struct Glade(uint SkyTop, uint SkyLow, uint Far, uint Grass, uint Near);

    private static Glade GladeOf(string zone) => zone switch
    {
        "mushrooms" => new(Vg.Col(128, 168, 196), Vg.Col(226, 214, 236), Vg.Col(116, 142, 152), Vg.Col(124, 160, 122), Vg.Col(78, 112, 92)),
        "bamboo" => new(Vg.Col(164, 212, 214), Vg.Col(236, 246, 208), Vg.Col(156, 194, 132), Vg.Col(172, 196, 116), Vg.Col(112, 146, 74)),
        "cherry" => new(Vg.Col(164, 206, 246), Vg.Col(255, 232, 240), Vg.Col(240, 188, 208), Vg.Col(164, 206, 132), Vg.Col(108, 164, 98)),
        "autumn" => new(Vg.Col(140, 184, 220), Vg.Col(255, 232, 196), Vg.Col(222, 158, 92), Vg.Col(204, 168, 94), Vg.Col(152, 108, 58)),
        "jungle" => new(Vg.Col(112, 196, 208), Vg.Col(214, 242, 206), Vg.Col(70, 144, 104), Vg.Col(98, 162, 80), Vg.Col(48, 104, 60)),
        "pines" => new(Vg.Col(146, 188, 230), Vg.Col(236, 244, 252), Vg.Col(148, 176, 198), Vg.Col(240, 246, 252), Vg.Col(196, 216, 238)),
        "fireflies" => new(Vg.Col(70, 74, 140), Vg.Col(206, 154, 190), Vg.Col(84, 92, 142), Vg.Col(102, 136, 112), Vg.Col(54, 82, 84)),
        "swamp" => new(Vg.Col(134, 156, 156), Vg.Col(206, 212, 178), Vg.Col(116, 138, 118), Vg.Col(120, 138, 88), Vg.Col(68, 88, 66)),
        "oasis" => new(Vg.Col(92, 178, 238), Vg.Col(255, 238, 200), Vg.Col(234, 200, 138), Vg.Col(246, 220, 158), Vg.Col(222, 180, 112)),
        "crystals" => new(Vg.Col(112, 108, 192), Vg.Col(244, 204, 236), Vg.Col(150, 134, 206), Vg.Col(172, 162, 218), Vg.Col(106, 94, 164)),
        "greattree" => new(Vg.Col(116, 190, 216), Vg.Col(232, 246, 214), Vg.Col(126, 180, 146), Vg.Col(140, 190, 108), Vg.Col(80, 134, 78)),
        _ => new(Vg.Col(124, 194, 238), Vg.Col(232, 246, 222), Vg.Col(134, 184, 128), Vg.Col(154, 200, 104), Vg.Col(92, 146, 72)),
    };

    /// <summary>El paisaje y el suelo.</summary>
    public static void Woods(ImDrawListPtr dl, Vector2 min, Vector2 max, string zone, float time, LakeNow now)
    {
        var before = Hour;
        Hour = now.Hour;
        Lights.Clear();
        Lanterns.Clear();
        var c = new Ctx(dl, min, max, time, now.Hour);
        var g = GladeOf(zone);
        var grey = now.Sky switch { FishSky.Storm => 0.7f, FishSky.Rain => 0.5f, FishSky.Snow => 0.35f, FishSky.Fog => 0.5f, _ => 0f };
        var (top, low) = (Vg.Mix(g.SkyTop, Vg.Col(96, 108, 128), grey), Vg.Mix(g.SkyLow, Vg.Col(168, 178, 192), grey));
        if (zone == "fireflies")
        {
            // Aquí siempre está anocheciendo: estrellas y luna en vez de sol.
            c.Grad(0, WoodFloor, top, low);
            for (var i = 0; i < 26; i++)
                c.Vg.Star(((i * 83) + (i * i * 7)) % c.W, 5 + (((i * 31) + (i * i * 3)) % 90), 1 + (0.9f * (1 + MathF.Sin((time * 2) + (i * 1.9f))) / 1.4f), Vg.Col(255, 246, 210, (int)(170 * (1 - grey))), i);
        }
        else
        {
            Sky(c, top, low, WoodFloor, grey);
        }

        if (zone is not ("jungle" or "greattree" or "fireflies"))
            Clouds(c, 18, grey > 0 ? Vg.Col(150, 160, 178, 200) : Vg.Col(255, 255, 255, (int)(70 + (110 * c.Day))), now.Sky is FishSky.Wind or FishSky.Storm ? 3 : 1);
        WoodsFar(c, zone, g);
        WoodsFloor(c, zone, g);
        WoodsMid(c, zone);
        SealLights(dl);
        Hour = before;
    }

    /// <summary>Lo que va por delante: hojas del borde, el tiempo que hace y la luz de la hora.</summary>
    public static void WoodsFront(ImDrawListPtr dl, Vector2 min, Vector2 max, string zone, float time, LakeNow now)
    {
        var before = Hour;
        Hour = now.Hour;
        var c = new Ctx(dl, min, max, time, now.Hour);
        WoodsNear(c, zone);
        LakeWeather(c, now.Sky);
        SealLights(dl);
        Lighting(dl, min, max, "woods", time);
        if (now.Sky == FishSky.Storm)
        {
            var k = time % 7.3f;
            if (k < 0.35f)
                c.Band(0, H, Vg.Col(235, 240, 255, (int)(70 * (1 - (k / 0.35f)))));
        }

        Hour = before;
    }

    // ---------------- Al fondo ----------------

    private static void WoodsFar(Ctx c, string zone, Glade g)
    {
        var v = c.Vg;
        const float y = WoodFloor;
        switch (zone)
        {
            case "pines":
                for (var i = 0; i < 5; i++)
                {
                    var x = i * c.W / 4;
                    var h = 104 + (i * 37 % 34);
                    v.Tri(x - 90, y, x + 90, y, x, y - h, i % 2 == 0 ? Vg.Col(156, 180, 212) : Vg.Col(176, 198, 226));
                    v.Tri(x - 26, y - (h * 0.71f), x + 26, y - (h * 0.71f), x, y - h, Vg.Col(248, 251, 255));
                }

                for (var i = 0; i < c.W / 24; i++)
                    FirTree(c, 8 + (i * 25), y + 4, 60 + (i * 17 % 22), Vg.Mix(g.Far, Vg.Col(70, 110, 120), 0.35f), false);
                return;
            case "oasis":
                v.Ellipse(c.W * 0.2f, y + 8, 190, 54, Vg.Col(242, 214, 154));
                v.Ellipse(c.W * 0.85f, y + 8, 210, 70, Vg.Col(236, 204, 142));
                v.Ellipse(c.W * 0.52f, y + 12, 150, 40, Vg.Col(248, 224, 168));
                for (var i = 0; i < 3; i++)
                    v.Tri(c.W * 0.66f + (i * 44), y - 24, c.W * 0.66f + 58 + (i * 44), y - 24, c.W * 0.66f + 29 + (i * 44), y - 62 + (i * 9), Vg.Col(222, 186, 124));
                return;
            case "bamboo":
                for (var i = 0; i < c.W / 9; i++)
                    Cane(c, 4 + (i * 9.4f) + (i * 7 % 5), y + 4, 200, 3.2f, Vg.Mix(g.Far, g.SkyLow, 0.35f), i, false);
                for (var i = 0; i < c.W / 17; i++)
                    Cane(c, 9 + (i * 17.6f) + (i * 5 % 7), y + 6, 220, 5, g.Far, i + 40, false);
                return;
            case "crystals":
                for (var i = 0; i < 9; i++)
                    Shard(c, i * c.W / 8, y + 6, 54 + (i * 31 % 50), Vg.Mix(g.Far, g.SkyLow, 0.35f), (i % 3 - 1) * 0.16f);
                break;
            case "greattree":
                Hills(c, y + 18, Vg.Mix(g.Far, g.SkyLow, 0.5f), Vg.Mix(g.Far, g.SkyLow, 0.25f), 78);
                break;
        }

        // Dos filas de copas que se pierden en la distancia.
        for (var row = 0; row < 2; row++)
        {
            var col = Vg.Mix(g.Far, g.SkyLow, 0.5f - (row * 0.36f));
            var step = 40 - (row * 4);
            if (Vg.Fine)
            {
                for (var i = 0; i <= (c.W / step) + 1; i++)
                {
                    var x = ((i - 0.4f + (Rnd(i, row + 101) * 0.5f)) * step) + (row * 17);
                    DistantTree(c, x, y, 72 + (Rnd(i, row + 103) * 34) - (row * 24), 23 + (Rnd(i, row + 105) * 7), col, i + (row * 31));
                }

                // Maleza y bruma al pie.
                for (var i = 0; i <= c.W / 22; i++)
                    c.Vg.Clump(i * 22.6f, y - 3 + (row * 4), 13 + (Rnd(i, row + 107) * 9), 0.7f, i, new Vector3(i * 22.6f, y + 6, 30), Vg.Lighten(col, 0.12f), Vg.Darken(col, 0.05f), Vg.Darken(col, 0.2f));
                c.Grad(y - 46, y + 2, Vg.WithAlpha(g.SkyLow, 0), Vg.WithAlpha(g.SkyLow, row == 0 ? 0.62f : 0.3f));
                continue;
            }

            for (var i = 0; i <= c.W / step; i++)
            {
                var x = (i * step) + (row * 17);
                var h = 74 + (((i * 29) + (row * 13)) % 34) - (row * 22);
                v.Rect(x - 3, y - (h * 0.7f), x + 3, y + 2, Vg.Darken(col, 0.18f));
                v.Circle(x, y - h, 23, col);
                v.Circle(x - 16, y - h + 14, 18, col);
                v.Circle(x + 16, y - h + 13, 18, col);
                v.Ellipse(x - 6, y - h - 7, 11, 8, Vg.WithAlpha(Vg.Lighten(col, 0.3f), 0.45f));
            }

            c.Band(y - 34 + (row * 8), y + 2, Vg.Darken(col, 0.05f));
        }

        if (zone == "jungle")
        {
            // Farallón de roca con su cascada y la poza, metido entre la espesura.
            var x = c.W * 0.7f;
            var f = Brush(c, x, y + 2);
            var rock = Vg.Col(122, 134, 128);
            f.Blob(rock, -52, 0, -50, -46, -40, -92, -24, -122, 4, -130, 28, -120, 42, -88, 50, -44, 54, 0);
            foreach (var (rx, ry, rr, rw) in new[] { (-34f, -30f, 9f, 13f), (-30f, -74f, 7f, 10f), (32f, -54f, 8f, 12f), (36f, -16f, 8f, 13f), (26f, -96f, 6f, 9f) })
            {
                f.V.Ellipse(rx, ry, rw, rr, Vg.WithAlpha(Vg.Lighten(rock, 0.24f), 0.7f));
                f.V.Curve(rx - rw, ry + rr, rx, ry + (rr * 1.7f), rx + rw, ry + (rr * 0.8f), Vg.WithAlpha(Vg.Darken(rock, 0.45f), 0.6f), 1.4f);
            }

            f.V.Poly(new Vector2[] { new(-10, -119), new(10, -119), new(13, -60), new(17, 0), new(-17, 0), new(-13, -60) }, Vg.Col(166, 222, 238));
            f.V.Poly(new Vector2[] { new(-5, -119), new(5, -119), new(8, 0), new(-8, 0) }, Vg.Col(206, 240, 248));
            for (var i = 0; i < 6; i++)
            {
                var k = ((c.T * 70) + (i * 37)) % 104;
                var lane = -10 + (i * 4);
                f.V.Line(lane * (0.75f + (k / 200)), -116 + k, lane * (0.85f + (k / 180)), -102 + k, Vg.Col(255, 255, 255, 215), 2);
            }

            foreach (var (mx, my, mr) in new[] { (-19f, -122f, 13f), (18f, -122f, 13f), (0f, -128f, 15f), (-45f, -52f, 11f), (46f, -56f, 11f), (-54f, -6f, 14f), (56f, -6f, 14f) })
            {
                Foliage(f.V, mx, my, mr * 1.1f, Vg.Col(86, 156, 96), (int)mx, c.T);
            }

            f.V.Ellipse(0, 0, 40, 7, Vg.Col(120, 192, 212));
            for (var i = 0; i < 6; i++)
                f.V.Circle(-20 + (i * 8), -1 - MathF.Abs(MathF.Sin((c.T * 3) + i) * 4), 4.6f, Vg.Col(255, 255, 255, 200));
        }
    }

    // ---------------- El suelo ----------------

    private static void WoodsFloor(Ctx c, string zone, Glade g)
    {
        var v = c.Vg;
        c.Grad(WoodFloor, H, g.Grass, g.Near);
        for (var i = 0; i <= c.W / 34; i++)
        {
            if (Vg.Fine)
                v.Clump(i * 35, WoodFloor + 3, 25, 0.24f, i, new Vector3(i * 35, WoodFloor + 4, 26), Vg.Lighten(g.Grass, 0.16f), g.Grass, g.Grass);
            else
                v.Ellipse(i * 35, WoodFloor + 2, 24, 5 + (i * 7 % 4), g.Grass);
        }

        // Claro pisado en medio, para que se vea dónde se corre.
        var path = zone switch { "pines" => Vg.Col(255, 255, 255, 150), "oasis" => Vg.Col(255, 238, 190, 150), "crystals" => Vg.Col(214, 204, 246, 110), _ => Vg.Col(255, 240, 180, 58) };
        v.Soft(c.W * 0.5f, 270, c.W * 0.5f, 52, path, 1.25f, 0.25f);
        v.Soft(c.W * 0.5f, 268, c.W * 0.34f, 32, path, 0.7f, 0.2f);

        var n = (int)(c.W / 13);
        for (var i = 0; i < n; i++)
        {
            var y = WoodFloor + 10 + (i * 53 % 122);
            var x = ((i * 97) + (i * i * 11)) % c.W;
            var s = 0.55f + ((y - WoodFloor) / 160);
            switch (zone)
            {
                case "pines":
                    v.Ellipse(x, y, 10 * s, 2.4f * s, Vg.Col(255, 255, 255, 190));
                    break;
                case "oasis":
                    v.Curve(x, y, x + (13 * s), y - (4 * s), x + (28 * s), y, Vg.Col(214, 170, 104, 150), 1.4f);
                    break;
                case "autumn" or "cherry":
                {
                    var e = v;
                    e.Origin = c.P(x, y);
                    e.Rotation = i * 1.3f;
                    e.Ellipse(0, 0, 4.2f * s, 2 * s, zone == "cherry" ? Vg.Col(255, 196, 216, 230) : (i % 3) switch { 0 => Vg.Col(226, 110, 52), 1 => Vg.Col(244, 182, 70), _ => Vg.Col(190, 72, 46) });
                    if (i % 3 == 0)
                        Tuft(c, x + 9, y + 3, s, Vg.Darken(g.Near, 0.05f), i);
                    break;
                }

                case "crystals":
                    if (i % 4 == 0)
                        Shard(c, x, y, 9 * s, Vg.Col(236, 206, 255), (i % 3 - 1) * 0.3f);
                    else
                        Tuft(c, x, y, s, Vg.Mix(g.Near, g.Grass, 0.4f), i);
                    break;
                default:
                    Tuft(c, x, y, s, Vg.Mix(g.Near, g.Grass, i % 3 * 0.24f), i);
                    if (i % 4 == 1 && zone is "oaks" or "greattree" && i % 2 == 1)
                        Bloom(c, x + 8, y + 2, 2 * s, i % 3 == 0 ? Vg.Col(255, 255, 255) : Vg.Col(255, 214, 90));
                    break;
            }
        }
    }

    private static void Tuft(Ctx c, float x, float y, float s, uint col, int seed)
    {
        var sway = MathF.Sin((c.T * 1.4f) + (seed * 0.7f)) * 1.3f * s;
        for (var i = -1; i <= 1; i++)
            c.Vg.Curve(x + (i * 2.4f * s), y, x + (i * 2.8f * s), y - (5 * s), x + (i * 5 * s) + sway, y - ((9 - (MathF.Abs(i) * 2.4f)) * s), col, 1.9f * s);
    }

    private static void Bloom(Ctx c, float x, float y, float r, uint col)
    {
        c.Vg.Line(x, y + (r * 3), x, y, Vg.Col(80, 134, 70), 1.2f);
        for (var i = 0; i < 5; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 5);
            c.Vg.Circle(x + (k * r), y + (s * r), r * 0.78f, col);
        }

        c.Vg.Circle(x, y, r * 0.7f, Vg.Col(240, 170, 60));
    }

    // ---------------- Los árboles del claro ----------------

    private static void WoodsMid(Ctx c, string zone)
    {
        var v = c.Vg;
        const float y = WoodFloor + 12;
        var w = c.W;
        switch (zone)
        {
            case "oaks":
                Shafts(c, 4);
                Oak(c, w * 0.86f, y + 2, 118, 21, Vg.Col(134, 96, 66), Vg.Col(104, 170, 82), 3);
                HutDoor(c, w * 0.86f, y - 4, 1);
                Oak(c, w * 0.11f, y + 6, 126, 19, Vg.Col(122, 88, 62), Vg.Col(118, 182, 84), 1);
                Oak(c, w * 0.47f, y - 6, 92, 11, Vg.Col(140, 104, 74), Vg.Col(132, 192, 96), 2);
                Acorn(c, w * 0.2f, y + 12, 1);
                Acorn(c, w * 0.24f, y + 18, 0.8f);
                Acorn(c, w * 0.74f, y + 14, 0.9f);
                break;
            case "mushrooms":
                Toadstool(c, w * 0.52f, y - 4, 86, 40, Vg.Col(150, 116, 196), 2);
                Toadstool(c, w * 0.12f, y + 4, 136, 66, Vg.Col(222, 92, 84), 0);
                Toadstool(c, w * 0.87f, y + 2, 116, 58, Vg.Col(236, 148, 76), 1);
                Toadstool(c, w * 0.7f, y + 6, 50, 28, Vg.Col(94, 168, 186), 3);
                Toadstool(c, w * 0.3f, y + 6, 42, 23, Vg.Col(232, 128, 154), 4);
                HutDoor(c, w * 0.12f, y - 2, 0.86f);
                break;
            case "bamboo":
                for (var i = 0; i < 6; i++)
                    Cane(c, (w * 0.02f) + (i * 15), y + 6 + (i % 2 * 4), 240, 9, i % 2 == 0 ? Vg.Col(126, 172, 78) : Vg.Col(148, 190, 92), i, true);
                for (var i = 0; i < 7; i++)
                    Cane(c, (w * 0.76f) + (i * 16.4f), y + 6 + (i % 2 * 5), 240, 9.6f, i % 2 == 1 ? Vg.Col(126, 172, 78) : Vg.Col(148, 190, 92), i + 9, true);
                Cane(c, w * 0.46f, y - 2, 240, 7, Vg.Col(150, 190, 100), 21, true);
                Cane(c, w * 0.5f, y, 240, 7.4f, Vg.Col(134, 178, 86), 22, true);
                StoneLantern(c, w * 0.66f, y + 10, 1);
                Shoot(c, w * 0.3f, y + 12, 1);
                Shoot(c, w * 0.34f, y + 16, 0.7f);
                break;
            case "cherry":
                Pagoda(c, w * 0.56f, WoodFloor, 0.7f, Vg.Col(196, 86, 78), Vg.Col(246, 234, 216));
                Oak(c, w * 0.13f, y + 4, 112, 17, Vg.Col(112, 78, 70), Vg.Col(250, 178, 204), 5);
                Oak(c, w * 0.88f, y + 2, 120, 19, Vg.Col(104, 72, 64), Vg.Col(246, 164, 194), 6);
                Oak(c, w * 0.36f, y - 8, 78, 9, Vg.Col(120, 88, 80), Vg.Col(255, 200, 218), 7);
                PaperLantern(c, w * 0.2f, 96);
                PaperLantern(c, w * 0.79f, 88);
                StoneLantern(c, w * 0.72f, y + 10, 0.9f);
                Petals(c, Vg.Col(255, 190, 212, 230), 20);
                break;
            case "autumn":
                Oak(c, w * 0.5f, y - 8, 84, 10, Vg.Col(128, 92, 66), Vg.Col(240, 186, 74), 8);
                Oak(c, w * 0.1f, y + 5, 122, 18, Vg.Col(112, 78, 56), Vg.Col(214, 92, 48), 9);
                Oak(c, w * 0.89f, y + 3, 116, 19, Vg.Col(118, 84, 60), Vg.Col(232, 140, 54), 10);
                Fence(c, w * 0.26f, w * 0.42f, y + 4);
                LeafPile(c, w * 0.7f, y + 14, 1);
                LeafPile(c, w * 0.26f, y + 22, 0.7f);
                Pumpkin(c, w * 0.76f, y + 16, 1);
                Pumpkin(c, w * 0.8f, y + 19, 0.7f);
                Falling(c, 18);
                break;
            case "jungle":
                Shafts(c, 3);
                Oak(c, w * 0.1f, y + 6, 160, 26, Vg.Col(104, 88, 66), Vg.Col(56, 132, 76), 11);
                Oak(c, w * 0.9f, y + 4, 160, 28, Vg.Col(98, 84, 62), Vg.Col(64, 146, 82), 12);
                for (var i = 0; i < 5; i++)
                    Vine(c, w * (0.2f + (i * 0.15f)), 0, 58 + (i * 31 % 46), i);
                for (var i = 0; i < 3; i++)
                    Ruin(c, w * (0.33f + (i * 0.08f)), y + 2, 30 + (i * 23 % 32), i);
                BigLeaf(c, w * 0.2f, y + 6, 40, -0.7f, Vg.Col(66, 150, 84));
                BigLeaf(c, w * 0.2f, y + 6, 46, -0.1f, Vg.Col(82, 168, 92));
                BigLeaf(c, w * 0.2f, y + 6, 38, 0.6f, Vg.Col(60, 140, 78));
                Parrot(c, w * 0.78f, 92, 1.2f);
                break;
            case "pines":
                FirTree(c, w * 0.47f, y - 4, 112, Vg.Col(84, 134, 122), true);
                FirTree(c, w * 0.1f, y + 6, 182, Vg.Col(58, 108, 100), true);
                FirTree(c, w * 0.92f, y + 6, 190, Vg.Col(54, 102, 98), true);
                FirTree(c, w * 0.8f, y, 132, Vg.Col(70, 120, 110), true);
                SnowCabin(c, w * 0.64f, y + 4);
                Snowman(c, w * 0.28f, y + 14);
                break;
            case "fireflies":
                v.Circle(w * 0.62f, 50, 25, Vg.Col(255, 246, 214));
                v.Circle(w * 0.62f - 7, 44, 4, Vg.Col(240, 226, 186));
                v.Circle(w * 0.62f + 8, 56, 5.4f, Vg.Col(240, 226, 186));
                Willow(c, w * 0.12f, y + 6, 142, Vg.Col(92, 74, 86), Vg.Col(86, 128, 122), 1);
                Willow(c, w * 0.88f, y + 4, 150, Vg.Col(86, 70, 84), Vg.Col(78, 116, 122), 2);
                Willow(c, w * 0.42f, y - 8, 84, Vg.Col(100, 84, 98), Vg.Col(104, 134, 142), 3);
                Lantern(c, w * 0.22f, 116, Vg.Col(250, 170, 90));
                Lantern(c, w * 0.79f, 108, Vg.Col(250, 200, 100));
                FallenLog(c, w * 0.67f, y + 14);
                Firefly(c, 20, 60, 300);
                break;
            case "swamp":
                Mangrove(c, w * 0.5f, y - 4, 96, 9, 2);
                Mangrove(c, w * 0.1f, y + 10, 156, 16, 0);
                Mangrove(c, w * 0.89f, y + 8, 160, 18, 1);
                v.Ellipse(w * 0.3f, y + 20, 64, 9, Vg.Col(96, 128, 112), Vg.Col(76, 100, 78), 1.2f);
                v.Ellipse(w * 0.7f, y + 16, 54, 7, Vg.Col(96, 128, 112), Vg.Col(76, 100, 78), 1.2f);
                Pad(c, w * 0.27f, y + 20, 13, true);
                Pad(c, w * 0.34f, y + 23, 9, false);
                Pad(c, w * 0.71f, y + 17, 10, false);
                LampPost(c, w * 0.62f, y + 6, 50);
                MistBand(c, WoodFloor - 8, 28, 1);
                break;
            case "oasis":
                v.Ellipse(w * 0.55f, y + 8, 92, 13, Vg.Col(214, 180, 112));
                v.Ellipse(w * 0.55f, y + 7, 86, 11, Vg.Col(76, 184, 206), Vg.Col(232, 206, 146), 2);
                v.Ellipse(w * 0.5f, y + 4, 34, 3, Vg.Col(190, 240, 246, 170));
                Tent(c, w * 0.76f, y + 4);
                GreatPalm(c, w * 0.09f, y + 8, 158, 1);
                GreatPalm(c, w * 0.18f, y + 4, 116, -1);
                GreatPalm(c, w * 0.92f, y + 8, 168, -1);
                GreatPalm(c, w * 0.42f, y - 2, 92, 1);
                BigCactus(c, w * 0.29f, y + 12);
                break;
            case "crystals":
                CrystalTree(c, w * 0.48f, y - 6, 88, 3, Vg.Col(190, 226, 255));
                CrystalTree(c, w * 0.11f, y + 6, 146, 1, Vg.Col(214, 158, 250));
                CrystalTree(c, w * 0.89f, y + 4, 150, 2, Vg.Col(246, 166, 226));
                Crystal(c, w * 0.7f, y + 10, 34, 0.76f, 4);
                Crystal(c, w * 0.73f, y + 12, 20, 0.86f, 6);
                Crystal(c, w * 0.27f, y + 14, 24, 0.55f, 2);
                Motes(c, Vg.Col(240, 214, 255));
                break;
            default:
                GreatTrunk(c, w * 0.64f, y + 10);
                Oak(c, w * 0.08f, y + 6, 116, 15, Vg.Col(120, 92, 66), Vg.Col(104, 172, 106), 4);
                break;
        }
    }

    // ---------------- Primer plano ----------------

    private static void WoodsNear(Ctx c, string zone)
    {
        var w = c.W;
        switch (zone)
        {
            case "mushrooms":
                Toadstool(c, 14, H + 6, 40, 23, Vg.Col(224, 96, 88), 5);
                Toadstool(c, w - 16, H + 6, 34, 21, Vg.Col(150, 116, 196), 6);
                Toadstool(c, w - 42, H + 8, 24, 14, Vg.Col(236, 148, 76), 7);
                Motes(c, Vg.Col(236, 220, 255));
                break;
            case "bamboo":
                Cane(c, 5, H + 4, 340, 13, Vg.Col(108, 152, 66), 31, true);
                Cane(c, w - 7, H + 4, 340, 14, Vg.Col(116, 160, 70), 33, true);
                Tuft(c, 30, H + 1, 2, Vg.Col(96, 136, 60), 2);
                Tuft(c, w - 34, H + 1, 2.2f, Vg.Col(96, 136, 60), 5);
                break;
            case "cherry":
                Bough(c, -6, 26, 1, Vg.Col(252, 186, 210));
                Bough(c, w + 6, 40, -1, Vg.Col(248, 172, 200));
                Tuft(c, 14, H + 1, 2.2f, Vg.Col(92, 146, 84), 2);
                Tuft(c, w - 18, H + 1, 2.4f, Vg.Col(92, 146, 84), 5);
                break;
            case "autumn":
                LeafPile(c, 10, H + 4, 1.4f);
                LeafPile(c, w - 14, H + 4, 1.6f);
                break;
            case "jungle":
                BigLeaf(c, -2, H + 8, 78, 0.55f, Vg.Col(44, 118, 64));
                BigLeaf(c, -4, H + 10, 66, 1.1f, Vg.Col(56, 138, 74));
                BigLeaf(c, w + 2, H + 8, 80, -0.5f, Vg.Col(44, 118, 64));
                BigLeaf(c, w + 4, H + 10, 68, -1.05f, Vg.Col(56, 138, 74));
                break;
            case "pines":
                c.Vg.Ellipse(6, H + 6, 64, 22, Vg.Col(250, 252, 255));
                c.Vg.Ellipse(w - 6, H + 6, 74, 26, Vg.Col(250, 252, 255));
                break;
            case "fireflies":
                Fern(c, 16, H + 6);
                Fern(c, w - 20, H + 6);
                Firefly(c, 10, 190, 320);
                break;
            case "swamp":
                Reed(c, 10, H + 5, 58, 1, true);
                Reed(c, 22, H + 5, 44, 2, false);
                Reed(c, w - 12, H + 5, 62, 3, true);
                Reed(c, w - 26, H + 5, 46, 4, false);
                Reed(c, w - 38, H + 5, 34, 5, true);
                MistBand(c, 270, 20, -1);
                break;
            case "oasis":
                c.Vg.Ellipse(-4, H + 8, 70, 24, Vg.Col(232, 194, 124));
                c.Vg.Ellipse(w + 4, H + 8, 84, 28, Vg.Col(232, 194, 124));
                Tuft(c, 24, H - 8, 1.8f, Vg.Col(150, 168, 88), 3);
                Tuft(c, w - 30, H - 10, 2, Vg.Col(150, 168, 88), 6);
                break;
            case "crystals":
                Crystal(c, 12, H + 4, 48, 0.8f, 3);
                Crystal(c, 32, H + 4, 26, 0.66f, 5);
                Crystal(c, w - 14, H + 4, 54, 0.72f, 8);
                Crystal(c, w - 38, H + 4, 28, 0.84f, 1);
                break;
            default:
                Fern(c, 16, H + 6);
                Fern(c, w - 18, H + 6);
                Tuft(c, 42, H + 1, 2, Vg.Col(82, 134, 66), 2);
                Tuft(c, w - 48, H + 1, 2.2f, Vg.Col(82, 134, 66), 5);
                if (zone == "greattree")
                {
                    Bough(c, -6, 20, 1, Vg.Col(112, 180, 104));
                    Falling(c, 7);
                }

                break;
        }
    }

    // ---------------- Piezas ----------------

    private static Foe Brush(Ctx c, float x, float y)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        return new Foe(v, c.T, 1, false);
    }

    private static void Shafts(Ctx c, int n)
    {
        for (var i = 0; i < n; i++)
        {
            var x = c.W * (0.26f + (i * 0.19f));
            var k = 0.7f + (0.3f * MathF.Sin((c.T * 0.6f) + (i * 1.7f)));
            if (Vg.Fine)
            {
                c.Vg.Beam(x + 9, 0, 26, x - 46, WoodFloor + 64, 66, Vg.Col(255, 246, 190, (int)(92 * c.Day * k)));
                continue;
            }

            c.Vg.Poly(new Vector2[] { new(x, 0), new(x + 18, 0), new(x - 22, WoodFloor + 40), new(x - 64, WoodFloor + 40) }, Vg.Col(255, 248, 196, (int)(46 * c.Day * k)));
        }
    }

    /// <summary>Copa frondosa: sombra abajo, hojas con luz arriba y unas cuantas sueltas en el borde.</summary>
    private static void Crown(Ctx c, float x, float y, float r, uint leaf, int seed)
    {
        var v = c.Vg;
        if (Vg.Fine)
        {
            Leaves(v, x, y, r * 1.06f, 0.82f, leaf, seed, c.T, Vg.Mix(Vg.Darken(leaf, 0.58f), Vg.Col(44, 34, 60), 0.35f));
            return;
        }

        var sway = MathF.Sin((c.T * 0.9f) + seed) * r * 0.025f;
        ReadOnlySpan<Vector3> puffs = [new(-0.78f, 0.12f, 0.5f), new(0.78f, 0.1f, 0.52f), new(-0.42f, 0.34f, 0.5f), new(0.4f, 0.36f, 0.5f), new(-0.5f, -0.38f, 0.56f), new(0.5f, -0.4f, 0.56f), new(0, -0.62f, 0.56f), new(0, 0, 0.72f)];
        var shade = Vg.Darken(leaf, 0.3f);
        foreach (var p in puffs)
            v.Circle(x + (p.X * r) + sway, y + (p.Y * r * 0.8f) + (r * 0.09f), p.Z * r, shade);
        foreach (var p in puffs)
            v.Circle(x + (p.X * r) + sway, y + (p.Y * r * 0.8f), p.Z * r * 0.95f, Vg.Mix(leaf, shade, p.Y > 0.05f ? 0.34f : 0));
        ReadOnlySpan<Vector3> glow = [new(-0.58f, -0.52f, 0.34f), new(0.4f, -0.58f, 0.34f), new(-0.08f, -0.84f, 0.34f), new(-0.2f, -0.14f, 0.36f), new(0.66f, -0.02f, 0.24f)];
        foreach (var p in glow)
            v.Circle(x + (p.X * r) + sway, y + (p.Y * r * 0.8f), p.Z * r, Vg.WithAlpha(Vg.Lighten(leaf, 0.26f), 0.7f));

        // Hojitas dibujadas.
        for (var i = 0; i < 16; i++)
        {
            var a = (i * 2.4f) + seed;
            var d = r * (0.25f + (0.72f * ((i * 0.618f) % 1)));
            var e = v;
            e.Origin = c.P(x + (MathF.Cos(a) * d) + sway, y + (MathF.Sin(a) * d * 0.78f) - (r * 0.06f));
            e.Rotation = a + 0.7f;
            e.Ellipse(0, 0, 4.4f, 1.9f, i % 2 == 0 ? Vg.WithAlpha(Vg.Lighten(leaf, 0.42f), 0.75f) : Vg.WithAlpha(shade, 0.6f));
        }
    }

    /// <summary>Árbol grande: raíces, corteza con vetas, nudo, musgo y copa.</summary>
    private static void Oak(Ctx c, float x, float y, float h, float w, uint bark, uint leaf, int seed)
    {
        var f = Brush(c, x, y);
        c.Vg.Ellipse(x, y + 1, w * 2.3f, w * 0.4f, Vg.Col(30, 34, 30, 60));
        f.Limb(-w * 0.2f, -h * 0.82f, -w * 1.2f, -h * 1.02f, -w * 1.9f, -h * 1.26f, w * 0.42f, bark);
        f.Limb(w * 0.2f, -h * 0.86f, w * 1.1f, -h * 1.02f, w * 1.8f, -h * 1.3f, w * 0.4f, bark);
        f.Blob(bark, -w * 1.75f, 2, -w * 0.86f, -h * 0.13f, -w * 0.62f, -h * 0.5f, -w * 0.6f, -h * 1.04f, w * 0.6f, -h * 1.04f, w * 0.62f, -h * 0.5f, w * 0.9f, -h * 0.13f, w * 1.85f, 2, w * 0.5f, 0, 0, 4, -w * 0.6f, 0);
        f.Patch(Vg.WithAlpha(Vg.Darken(bark, 0.34f), 0.55f), w * 0.3f, -h * 0.98f, w * 0.52f, -h * 0.98f, w * 0.52f, -h * 0.5f, w * 0.74f, -h * 0.12f, w * 1.2f, -1, w * 0.46f, -h * 0.08f, w * 0.26f, -h * 0.5f);
        var v = f.V;
        var vein = Vg.WithAlpha(Vg.Darken(bark, 0.42f), 0.75f);
        for (var i = 0; i < 4; i++)
        {
            var k = -0.42f + (i * 0.26f);
            v.Curve(k * w, -h * (0.96f - (i % 2 * 0.2f)), (k * w) + (w * 0.14f), -h * 0.5f, k * w * 1.7f, -h * (0.1f + (i % 2 * 0.14f)), vein, Math.Max(1.1f, w * 0.07f));
        }

        if (w > 12)
        {
            v.Ellipse(-w * 0.2f, -h * 0.62f, w * 0.22f, w * 0.3f, Vg.Darken(bark, 0.55f), Vg.Darken(bark, 0.3f), 1.6f);
            v.Curve(-w * 0.48f, -h * 0.9f, -w * 0.5f, -h * 0.55f, -w * 0.66f, -h * 0.18f, Vg.WithAlpha(Vg.Lighten(bark, 0.4f), 0.5f), w * 0.09f);
        }

        for (var i = 0; i < 4; i++)
            v.Ellipse(w * (-1.2f + (i * 0.8f)), 1, w * 0.42f, w * 0.17f, Vg.WithAlpha(Vg.Mix(leaf, Vg.Col(96, 150, 70), 0.6f), 0.95f));
        Crown(c, x - (w * 1.8f), y - (h * 1.26f), h * 0.33f, Vg.Darken(leaf, 0.08f), seed);
        Crown(c, x + (w * 1.8f), y - (h * 1.3f), h * 0.33f, Vg.Darken(leaf, 0.05f), seed + 2);
        Crown(c, x, y - (h * 1.34f), h * 0.42f, leaf, seed + 1);
    }

    /// <summary>Puertecita de moogle en un tronco, con ventana encendida.</summary>
    private static void HutDoor(Ctx c, float x, float y, float s)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        v.Scale *= s;
        var line = Vg.Col(74, 48, 38);
        v.Ellipse(0, -13, 9.4f, 15, Vg.Col(196, 118, 72), line, 1.8f);
        v.Rect(-9.4f, -12, 9.4f, 2, Vg.Col(196, 118, 72));
        v.Line(-9.4f, -13, -9.4f, 2, line, 1.8f);
        v.Line(9.4f, -13, 9.4f, 2, line, 1.8f);
        v.Line(-3, -27, -3, 1, Vg.Col(150, 84, 52), 1.1f);
        v.Line(3.4f, -27, 3.4f, 1, Vg.Col(150, 84, 52), 1.1f);
        v.Circle(6, -10, 1.6f, Vg.Col(250, 214, 110), line, 0.8f);
        v.Circle(0, -20, 4, Vg.Col(255, 222, 130), line, 1.3f);
        v.Line(-4, -20, 4, -20, line, 1);
        v.Line(0, -24, 0, -16, line, 1);
        v.Rect(-13, 1, 13, 4.6f, Vg.Col(168, 164, 156), line, 1.2f);
        v.Line(0, -30, 0, -34, line, 1.2f);
        v.Circle(0, -36.4f, 3.4f, Vg.Col(232, 72, 88), line, 1);
        c.Light(x, y - (20 * s), 5 * s, Vg.Col(255, 210, 110));
    }

    private static void Acorn(Ctx c, float x, float y, float s)
    {
        var f = Brush(c, x, y);
        var v = f.V;
        v.Scale *= s;
        v.Ellipse(0, 1, 6, 1.8f, Vg.Col(30, 34, 30, 70));
        v.Ellipse(0, -4, 4.4f, 5.6f, Vg.Col(196, 138, 74), f.Line, 1);
        v.Ellipse(-1.4f, -4.4f, 1, 2.4f, Vg.Col(240, 200, 140));
        v.Ellipse(0, -8, 5.2f, 2.8f, Vg.Col(130, 88, 56), f.Line, 1);
        v.Line(0, -10.6f, 1.4f, -13, f.Line, 1.4f);
    }

    /// <summary>Seta gigante: pie con anillo, láminas y sombrero con lunares.</summary>
    private static void Toadstool(Ctx c, float x, float y, float h, float r, uint cap, int seed)
    {
        var f = Brush(c, x, y);
        var v = f.V;
        var w = r * 0.3f;
        var stem = Vg.Col(246, 234, 212);
        v.Ellipse(0, 1, r * 0.62f, r * 0.1f, Vg.Col(30, 30, 40, 70));
        f.Blob(stem, -w * 1.35f, 0, -w * 0.9f, -h * 0.4f, -w * 0.72f, -h * 0.86f, w * 0.72f, -h * 0.86f, w * 0.9f, -h * 0.4f, w * 1.4f, 0, 0, 3);
        f.Patch(Vg.Col(196, 176, 158, 150), w * 0.3f, -h * 0.8f, w * 0.68f, -h * 0.8f, w * 0.84f, -h * 0.4f, w * 1.2f, -2, w * 0.6f, -2, w * 0.4f, -h * 0.4f);
        for (var i = 0; i < 3; i++)
            v.Line(-w * 0.5f + (i * w * 0.42f), -h * 0.5f, -w * 0.62f + (i * w * 0.5f), -h * 0.12f, Vg.Col(206, 186, 166), 1.2f);
        f.Blob(Vg.Col(255, 246, 230), -w * 1.35f, -h * 0.52f, -w * 0.8f, -h * 0.64f, w * 0.8f, -h * 0.64f, w * 1.35f, -h * 0.52f, 0, -h * 0.47f);

        // Láminas de debajo y sombrero.
        var top = -h * 0.8f;
        v.Ellipse(0, top + (r * 0.04f), r * 0.96f, r * 0.2f, Vg.Darken(Vg.Mix(cap, stem, 0.6f), 0.18f), f.Line, 1.4f);
        for (var i = -6; i <= 6; i++)
            v.Line(i * r * 0.06f, top - (r * 0.06f), i * r * 0.14f, top + (r * (0.2f - (MathF.Abs(i) * 0.02f))), Vg.WithAlpha(Vg.Darken(cap, 0.4f), 0.4f), 1.1f);
        f.Blob(cap, -r * 1.03f, top, -r * 0.88f, top - (r * 0.42f), -r * 0.42f, top - (r * 0.78f), r * 0.08f, top - (r * 0.86f), r * 0.56f, top - (r * 0.7f), r * 0.92f, top - (r * 0.36f), r * 1.03f, top, r * 0.5f, top + (r * 0.05f), -r * 0.5f, top + (r * 0.05f));
        f.Patch(Vg.WithAlpha(Vg.Darken(cap, 0.3f), 0.5f), r * 0.94f, top - (r * 0.04f), r * 0.82f, top - (r * 0.38f), r * 0.5f, top - (r * 0.62f), r * 0.56f, top - (r * 0.2f), r * 0.2f, top - 1);
        ReadOnlySpan<Vector3> dots = [new(-0.52f, -0.42f, 0.15f), new(0.02f, -0.6f, 0.17f), new(0.5f, -0.42f, 0.13f), new(-0.14f, -0.22f, 0.13f), new(-0.78f, -0.14f, 0.09f), new(0.34f, -0.13f, 0.1f), new(0.76f, -0.15f, 0.08f)];
        foreach (var d in dots)
            v.Ellipse(d.X * r, top + (d.Y * r), d.Z * r, d.Z * r * 0.8f, Vg.Col(255, 246, 228), Vg.WithAlpha(Vg.Darken(cap, 0.3f), 0.7f), 1);
        v.Curve(-r * 0.76f, top - (r * 0.46f), -r * 0.52f, top - (r * 0.72f), -r * 0.12f, top - (r * 0.77f), Vg.Col(255, 255, 255, 150), Math.Max(1.4f, r * 0.05f));
        if (seed is 2 or 3 or 6 && c.Night > 0.3f)
            c.Light(x, y + top, r * 0.2f, Vg.Col(170, 220, 255));
    }

    /// <summary>Caña de bambú con nudos, brillo y, si es de las cercanas, ramitas con hojas.</summary>
    private static void Cane(Ctx c, float x, float y, float h, float w, uint col, int seed, bool leaves)
    {
        var v = c.Vg;
        var lean = ((seed * 37 % 11) - 5) * 0.6f;
        var step = 26 + (seed * 13 % 9);
        for (var k = 0f; k < h; k += step)
        {
            var (y0, y1) = (y - k, y - Math.Min(h, k + step));
            var (x0, x1) = (x + (lean * k / 60), x + (lean * (k + step) / 60));
            v.Poly(new Vector2[] { new(x0 - (w / 2), y0), new(x0 + (w / 2), y0), new(x1 + (w / 2), y1), new(x1 - (w / 2), y1) }, col);
            if (!leaves)
            {
                v.Line(x0 - (w / 2), y0, x0 + (w / 2), y0, Vg.Darken(col, 0.16f), 1);
                continue;
            }

            v.Line(x0 + (w * 0.3f), y0, x1 + (w * 0.3f), y1, Vg.Darken(col, 0.2f), w * 0.36f);
            v.Line(x0 - (w * 0.22f), y0 - 3, x1 - (w * 0.22f), y1 + 3, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.8f), w * 0.16f);
            v.Rect(x0 - (w * 0.6f), y0 - 1.6f, x0 + (w * 0.6f), y0 + 1.6f, Vg.Darken(col, 0.26f));
            v.Line(x0 - (w * 0.5f), y0 - 2.4f, x0 + (w * 0.5f), y0 - 2.4f, Vg.Lighten(col, 0.4f), 1);
        }

        if (!leaves)
            return;
        for (var i = 0; i < 3; i++)
        {
            var side = (seed + i) % 2 == 0 ? 1 : -1;
            var by = y - (h * (0.42f + (i * 0.17f)));
            var sway = MathF.Sin((c.T * 1.1f) + seed + i) * 0.09f;
            v.Curve(x, by, x + (side * 9), by - 6, x + (side * 17), by - 4, Vg.Darken(col, 0.2f), 1.5f);
            for (var j = 0; j < 4; j++)
            {
                var e = v;
                e.Origin = c.P(x + (side * (9 + (j * 3))), by - 5);
                e.Rotation = (side > 0 ? 0.2f : MathF.PI - 0.2f) + ((j - 1.4f) * 0.5f * side) + sway;
                e.Ellipse(8, 0, 8.6f, 2.1f, j % 2 == 0 ? Vg.Lighten(col, 0.14f) : Vg.Darken(col, 0.1f));
            }
        }
    }

    private static void Shoot(Ctx c, float x, float y, float s)
    {
        var f = Brush(c, x, y).At(0, 0, s, s);
        f.Blob(Vg.Col(170, 128, 84), -8, 1, -6, -12, 0, -26, 6, -12, 8, 1);
        for (var i = 0; i < 3; i++)
            f.V.Curve(-6 + i, -3 - (i * 6), 0, -9 - (i * 6), 6 - i, -3 - (i * 6), Vg.Col(112, 78, 52), 1.2f);
        f.V.Tri(-2, -23, 2, -23, 0, -31, Vg.Col(140, 186, 84));
    }

    private static void LeafPile(Ctx c, float x, float y, float s)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        v.Scale *= s;
        v.Ellipse(0, 0, 27, 6, Vg.Col(40, 30, 20, 70));
        v.Ellipse(0, -4, 24, 8, Vg.Col(188, 84, 44));
        ReadOnlySpan<uint> cols = [Vg.Col(226, 112, 50), Vg.Col(244, 180, 66), Vg.Col(196, 70, 44), Vg.Col(236, 146, 58)];
        for (var i = 0; i < 20; i++)
        {
            var a = i * 2.4f;
            var d = MathF.Sqrt(i / 20f);
            var e = v;
            e.Origin = v.P(MathF.Cos(a) * d * 22, -5 + (MathF.Sin(a) * d * 7));
            e.Rotation = a * 1.7f;
            e.Ellipse(0, 0, 4.6f, 2.5f, cols[i % 4], Vg.Col(120, 52, 32, 170), 0.8f);
            e.Line(-4, 0, 4, 0, Vg.Col(120, 52, 32, 130), 0.7f);
        }
    }

    private static void Pumpkin(Ctx c, float x, float y, float s)
    {
        var f = Brush(c, x, y).At(0, 0, s, s);
        f.V.Ellipse(0, 1, 16, 3, Vg.Col(40, 30, 20, 80));
        f.Ball(-7, -9, 8, 9, Vg.Col(232, 122, 42));
        f.Ball(7, -9, 8, 9, Vg.Col(232, 122, 42));
        f.Ball(0, -9, 7.6f, 9.8f, Vg.Col(246, 146, 56));
        f.Limb(0, -18, 1, -22, 4, -23, 2.6f, Vg.Col(104, 146, 74));
    }

    /// <summary>Hojas que caen dando vueltas.</summary>
    private static void Falling(Ctx c, int n)
    {
        for (var i = 0; i < n; i++)
        {
            var y = (((c.T * (17 + (i % 4 * 5))) + (i * 47)) % (H + 20)) - 10;
            var x = ((i * 71) % c.W) + (MathF.Sin((c.T * 1.2f) + (i * 1.7f)) * 18);
            var e = c.Vg;
            e.Origin = c.P(x, y);
            e.Rotation = (c.T * 1.6f) + i;
            e.Stretch = new Vector2(1, 0.4f + (0.6f * MathF.Abs(MathF.Cos((c.T * 2) + i))));
            e.Ellipse(0, 0, 4.4f, 2.4f, (i % 3) switch { 0 => Vg.Col(230, 116, 54), 1 => Vg.Col(246, 186, 74), _ => Vg.Col(170, 190, 84) });
        }
    }

    private static void Vine(Ctx c, float x, float y, float len, int seed)
    {
        var v = c.Vg;
        var sway = MathF.Sin((c.T * 0.8f) + seed) * 6;
        v.Curve(x, y, x + (sway * 0.3f), y + (len * 0.6f), x + sway, y + len, Vg.Col(66, 116, 62), 2.4f);
        for (var i = 1; i <= 5; i++)
        {
            var k = i / 5.4f;
            var e = v;
            e.Origin = c.P(x + (sway * k * k), y + (len * k));
            e.Rotation = i % 2 == 0 ? 0.5f : MathF.PI - 0.5f;
            e.Ellipse(5, 0, 5.4f, 2.6f, i % 2 == 0 ? Vg.Col(94, 170, 88) : Vg.Col(74, 146, 78));
        }

        if (seed % 2 == 0)
            Bloom(c, x + sway, y + len, 2.6f, Vg.Col(246, 128, 170));
    }

    /// <summary>Hoja enorme con nervios y cortes, que sale de (x, y).</summary>
    private static void BigLeaf(Ctx c, float x, float y, float len, float rot, uint col)
    {
        var f = Brush(c, x, y).At(0, 0, 1, 1, rot + (MathF.Sin(c.T + x) * 0.03f));
        var w = len * 0.34f;
        f.Blob(col, 0, -len * 0.12f, -w * 0.9f, -len * 0.3f, -w, -len * 0.6f, -w * 0.5f, -len * 0.88f, 0, -len, w * 0.5f, -len * 0.88f, w, -len * 0.6f, w * 0.9f, -len * 0.3f);
        f.V.Line(0, 0, 0, -len * 0.95f, Vg.Lighten(col, 0.4f), Math.Max(1.4f, len * 0.03f));
        for (var i = 0; i < 4; i++)
        {
            var k = len * (0.28f + (i * 0.16f));
            for (var side = -1; side <= 1; side += 2)
            {
                f.V.Curve(0, -k, side * w * 0.5f, -k - (len * 0.07f), side * w * (0.86f - (i * 0.09f)), -k - (len * 0.05f), Vg.WithAlpha(Vg.Lighten(col, 0.34f), 0.7f), 1.3f);
                f.V.Ellipse(side * w * 0.42f, -k - (len * 0.11f), w * 0.09f, len * 0.026f, Vg.WithAlpha(Vg.Darken(col, 0.45f), 0.75f));
            }
        }
    }

    /// <summary>Abeto por pisos, con agujas en el borde y nieve encima.</summary>
    private static void FirTree(Ctx c, float x, float y, float h, uint leaf, bool detail, bool snow = true)
    {
        var v = c.Vg;
        if (detail)
            v.Ellipse(x, y + 1, h * 0.22f, 4, Vg.Col(60, 80, 120, 60));
        v.Rect(x - (h * 0.04f), y - (h * 0.2f), x + (h * 0.04f), y, Vg.Col(110, 82, 68), detail ? Vg.Col(70, 52, 48) : 0, 1);
        for (var i = 0; i < 4; i++)
        {
            var by = y - (h * (0.12f + (i * 0.19f)));
            var w = h * (0.29f - (i * 0.055f));
            var top = by - (h * 0.34f);
            var col = Vg.Lighten(leaf, i * 0.05f);
            if (!detail)
            {
                v.Tri(x - w, by, x + w, by, x, top, col);
                continue;
            }

            v.Tri(x - w, by, x + w, by, x, top, Vg.Darken(col, 0.24f));
            v.Tri(x - w, by, x + (w * 0.35f), by, x, top, col);
            for (var j = 0; j < 7; j++)
            {
                var tx = x - w + (w * 2 * (j + 0.5f) / 7);
                v.Tri(tx - (w * 0.17f), by - 1, tx + (w * 0.17f), by - 1, tx, by + (h * 0.035f), j < 5 ? col : Vg.Darken(col, 0.24f));
            }

            if (!snow)
            {
                v.Line(x - (w * 0.7f), by - (h * 0.05f), x - (w * 0.28f), by - (h * 0.17f), Vg.WithAlpha(Vg.Lighten(col, 0.3f), 0.7f), 1.2f);
                continue;
            }

            // Nieve que resbala por el borde.
            var white = Vg.Col(248, 252, 255);
            v.Tri(x - (w * 0.44f), by - (h * 0.19f), x + (w * 0.42f), by - (h * 0.195f), x, top, white);
            for (var j = 0; j < 4; j++)
                v.Circle(x - (w * 0.34f) + (j * w * 0.22f), by - (h * 0.19f), h * 0.018f, white);
            v.Ellipse(x - (w * 0.74f), by - (h * 0.035f), w * 0.2f, h * 0.014f, white);
            v.Ellipse(x + (w * 0.62f), by - (h * 0.05f), w * 0.2f, h * 0.014f, Vg.Col(222, 234, 248));
        }
    }

    private static void SnowCabin(Ctx c, float x, float y)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        var line = Vg.Col(78, 54, 46);
        v.Ellipse(0, 1, 44, 5, Vg.Col(60, 80, 120, 70));
        v.Rect(-32, -34, 32, 0, Vg.Col(168, 116, 78), line, 1.4f);
        for (var i = 0; i < 4; i++)
        {
            v.Line(-32, -7 - (i * 8), 32, -7 - (i * 8), Vg.Col(122, 80, 54), 1.4f);
            v.Circle(-32, -3 - (i * 8), 3.4f, Vg.Col(214, 164, 114), line, 1);
            v.Circle(32, -3 - (i * 8), 3.4f, Vg.Col(214, 164, 114), line, 1);
        }

        v.Rect(14, -62, 23, -42, Vg.Col(150, 140, 142), line, 1.2f);
        v.Ellipse(18.5f, -62, 6.6f, 2.6f, Vg.Col(250, 252, 255));
        for (var i = 0; i < 4; i++)
        {
            var k = ((c.T * 0.25f) + (i * 0.25f)) % 1;
            v.Circle(18 + (MathF.Sin((k * 5) + i) * 4), -66 - (k * 30), 3 + (k * 6), Vg.Col(255, 255, 255, (int)(130 * (1 - k))));
        }

        v.Tri(-43, -30, 43, -30, 0, -64, Vg.Col(120, 82, 62), line, 1.4f);
        v.Poly(new Vector2[] { new(-46, -31), new(0, -67), new(46, -31), new(35, -31), new(0, -56), new(-35, -31) }[..3], Vg.Col(246, 250, 255));
        v.Tri(-33, -31, 33, -31, 0, -56, Vg.Col(176, 126, 88));
        for (var i = 0; i < 7; i++)
            v.Circle(-42 + (i * 14), -31, 4.6f, Vg.Col(246, 250, 255));
        v.Circle(0, -41, 5, Vg.Col(255, 218, 128), line, 1.2f);
        v.Rect(-7, -22, 7, 0, Vg.Col(206, 88, 78), line, 1.3f);
        v.Circle(4, -10, 1.3f, Vg.Col(250, 214, 110));
        foreach (var wx in new[] { -20f, 20f })
        {
            v.Rect(wx - 6, -21, wx + 6, -9, Vg.Col(255, 218, 128), line, 1.3f);
            v.Line(wx, -21, wx, -9, line, 1);
            v.Line(wx - 6, -15, wx + 6, -15, line, 1);
            v.Ellipse(wx, -8, 8, 2.2f, Vg.Col(250, 252, 255));
            c.Light(x + wx, y - 15, 5, Vg.Col(255, 206, 110));
        }
    }

    /// <summary>Sauce con ramas que caen como cortinas.</summary>
    private static void Willow(Ctx c, float x, float y, float h, uint bark, uint leaf, int seed)
    {
        var f = Brush(c, x, y);
        var w = h * 0.12f;
        f.V.Ellipse(0, 1, w * 2.4f, w * 0.4f, Vg.Col(20, 24, 40, 80));
        f.Blob(bark, -w * 1.6f, 2, -w * 0.8f, -h * 0.16f, -w * 0.52f, -h * 0.55f, -w * 0.6f, -h * 0.98f, w * 0.6f, -h * 0.98f, w * 0.56f, -h * 0.55f, w * 0.86f, -h * 0.16f, w * 1.7f, 2, 0, 3);
        for (var i = 0; i < 3; i++)
            f.V.Curve((i - 1) * w * 0.4f, -h * 0.9f, (i - 1) * w * 0.2f, -h * 0.5f, (i - 1) * w * 0.7f, -h * 0.1f, Vg.WithAlpha(Vg.Darken(bark, 0.4f), 0.7f), 1.5f);
        Crown(c, x, y - (h * 1.12f), h * 0.42f, leaf, seed);
        for (var i = 0; i < 15; i++)
        {
            var k = (i / 14f * 2) - 1;
            var len = h * (0.5f + (0.16f * MathF.Sin((i * 2.3f) + seed)));
            var sx = x + (k * h * 0.6f);
            var sy = y - (h * (1.2f - (MathF.Abs(k) * 0.2f)));
            var sway = MathF.Sin((c.T * 0.9f) + (i * 0.4f)) * 4;
            var col = i % 2 == 0 ? Vg.Darken(leaf, 0.14f) : Vg.Lighten(leaf, 0.1f);
            c.Vg.Curve(sx, sy, sx + (k * 9), sy + (len * 0.5f), sx + (k * 8) + sway, sy + len, col, 2.6f);
            for (var j = 1; j < 5; j++)
                c.Vg.Ellipse(sx + (k * 8 * j / 5f) + (sway * j * j / 25f) + (j % 2 == 0 ? 2.4f : -2.4f), sy + (len * j / 5f), 2, 4.4f, col);
        }
    }

    private static void FallenLog(Ctx c, float x, float y)
    {
        var f = Brush(c, x, y);
        f.V.Ellipse(0, 2, 44, 5, Vg.Col(20, 24, 40, 90));
        f.Limb(-32, -8, 0, -9, 30, -8, 17, Vg.Col(128, 98, 88));
        f.Ball(34, -8, 7, 10, Vg.Col(214, 176, 132));
        f.V.Ellipse(34, -8, 4.4f, 6.4f, 0, Vg.Col(160, 118, 84), 1.2f);
        f.V.Ellipse(34, -8, 1.8f, 2.8f, 0, Vg.Col(160, 118, 84), 1.2f);
        for (var i = 0; i < 4; i++)
            f.V.Line(-30 + (i * 13), -12 + (i % 2 * 6), -20 + (i * 13), -12 + (i % 2 * 6), Vg.Col(88, 64, 60), 1.4f);
        f.V.Ellipse(-14, -17, 13, 3.4f, Vg.Col(112, 152, 104));
        Toadstool(c, x + 9, y - 15, 13, 8, Vg.Col(120, 196, 210), 3);
        Toadstool(c, x - 2, y - 16, 9, 5.6f, Vg.Col(120, 196, 210), 3);
    }

    /// <summary>Mangle: tronco sobre raíces en arco.</summary>
    private static void Mangrove(Ctx c, float x, float y, float h, float w, int seed)
    {
        var f = Brush(c, x, y);
        var bark = Vg.Col(112, 100, 82);
        f.V.Ellipse(0, 1, w * 3.6f, w * 0.5f, Vg.Col(30, 40, 40, 80));
        for (var i = 0; i < 6; i++)
        {
            var k = (i - 2.5f) / 2.5f;
            f.Limb(k * w * 0.4f, -h * 0.34f, k * w * 2.2f, -h * 0.34f, k * w * 3.2f, 0, w * 0.34f, i % 2 == 0 ? bark : Vg.Darken(bark, 0.16f));
        }

        f.Limb(-w * 0.1f, -h * 0.9f, -w * 1.4f, -h * 1.04f, -w * 2.2f, -h * 1.24f, w * 0.4f, bark);
        f.Limb(w * 0.1f, -h * 0.9f, w * 1.3f, -h * 1.02f, w * 2.1f, -h * 1.2f, w * 0.4f, bark);
        f.Blob(bark, -w * 0.72f, -h * 0.26f, -w * 0.5f, -h * 0.6f, -w * 0.5f, -h, w * 0.5f, -h, w * 0.5f, -h * 0.6f, w * 0.72f, -h * 0.26f, 0, -h * 0.22f);
        for (var i = 0; i < 3; i++)
            f.V.Curve((i - 1) * w * 0.26f, -h * 0.92f, (i - 1) * w * 0.12f, -h * 0.6f, (i - 1) * w * 0.4f, -h * 0.32f, Vg.WithAlpha(Vg.Darken(bark, 0.42f), 0.7f), 1.4f);
        var leaf = Vg.Col(112, 142, 88);
        Crown(c, x - (w * 2.2f), y - (h * 1.2f), h * 0.3f, Vg.Darken(leaf, 0.08f), seed);
        Crown(c, x + (w * 2.1f), y - (h * 1.18f), h * 0.3f, Vg.Darken(leaf, 0.04f), seed + 4);
        Crown(c, x, y - (h * 1.3f), h * 0.36f, leaf, seed + 2);

        // Musgo colgante.
        for (var i = 0; i < 9; i++)
        {
            var mx = x + ((i - 4) * w * 0.8f);
            var len = 15 + ((i * 17) + (seed * 5)) % 20;
            c.Vg.Curve(mx, y - (h * 1.02f), mx, y - (h * 1.02f) + (len * 0.6f), mx + (MathF.Sin(c.T + i) * 2.4f), y - (h * 1.02f) + len, Vg.Col(140, 160, 112, 220), 2.6f);
        }
    }

    private static void GreatPalm(Ctx c, float x, float y, float h, int dir)
    {
        var f = Brush(c, x, y);
        var bark = Vg.Col(176, 130, 86);
        var tip = new Vector2(dir * h * 0.16f, -h);
        f.V.Ellipse(0, 1, h * 0.13f, 3.6f, Vg.Col(90, 60, 30, 80));
        f.Limb(0, -2, -dir * h * 0.05f, -h * 0.55f, tip.X, tip.Y, h * 0.066f, bark);
        for (var i = 1; i < 10; i++)
        {
            var k = i / 10f;
            var px = (2 * (1 - k) * k * -dir * h * 0.05f) + (k * k * tip.X);
            var py = (2 * (1 - k) * k * -h * 0.55f) + (k * k * -h) - ((1 - k) * (1 - k) * 2);
            f.V.Curve(px - (h * 0.034f), py, px, py + 3, px + (h * 0.034f), py, Vg.Col(120, 82, 54), 1.5f);
        }

        for (var i = 0; i < 9; i++)
        {
            var a = -0.32f - (i * (MathF.PI - 0.64f + 0.9f) / 8) + 0.45f + (MathF.Sin((c.T * 1.1f) + i) * 0.04f);
            var (s, k) = MathF.SinCos(a);
            var len = h * 0.38f;
            var mid = tip + (new Vector2(k, s) * len * 0.6f) + new Vector2(0, -len * 0.12f);
            var end = tip + (new Vector2(k, s) * len) + new Vector2(0, len * 0.42f);
            var col = i % 2 == 0 ? Vg.Col(92, 164, 84) : Vg.Col(70, 140, 74);
            for (var j = 1; j < 9; j++)
            {
                var u = j / 9f;
                var p = Vector2.Lerp(Vector2.Lerp(tip, mid, u), Vector2.Lerp(mid, end, u), u);
                var drop = len * (0.2f - (MathF.Abs(u - 0.45f) * 0.2f));
                f.V.Tri(p.X - 2.6f, p.Y, p.X + 2.6f, p.Y, p.X + (k * drop * 0.6f), p.Y + drop, col);
            }

            f.V.Curve(tip.X, tip.Y, mid.X, mid.Y, end.X, end.Y, Vg.Lighten(col, 0.24f), Math.Max(1.6f, h * 0.018f));
        }

        for (var i = 0; i < 3; i++)
            f.Ball(tip.X - 5 + (i * 5), tip.Y + 5 + (i % 2 * 2), 3.6f, 3.8f, Vg.Col(150, 96, 58), 1);
    }

    private static void Tent(Ctx c, float x, float y)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        var line = Vg.Col(110, 66, 50);
        v.Ellipse(0, 1, 46, 5, Vg.Col(120, 80, 40, 80));
        ReadOnlySpan<uint> cols = [Vg.Col(226, 98, 84), Vg.Col(252, 238, 212)];
        for (var i = 0; i < 6; i++)
            v.Tri(-39 + (i * 13), 0, -26 + (i * 13), 0, 0, -56, cols[i % 2]);
        v.Outline(new Vector2[] { new(-39, 0), new(0, -56), new(39, 0) }, line, 1.6f);
        v.Tri(-11, 0, 11, 0, 0, -34, Vg.Col(96, 60, 62), line, 1.3f);
        v.Tri(-11, 0, -20, 0, 0, -34, Vg.Col(255, 246, 226), line, 1.1f);
        v.Line(0, -56, 0, -70, line, 2);
        v.Tri(0, -70, 0, -62, 14 + (MathF.Sin(c.T * 3) * 1.6f), -66, Vg.Col(250, 200, 84), line, 1);
        c.Light(x, y - 12, 4, Vg.Col(255, 190, 100));
    }

    /// <summary>Un cristal tallado con dos caras.</summary>
    private static void Shard(Ctx c, float x, float y, float h, uint col, float rot)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        v.Rotation = rot;
        var w = h * 0.17f;
        v.Poly(new Vector2[] { new(-w, 0), new(-w, -h * 0.74f), new(0, -h), new(0, 0) }, Vg.Lighten(col, 0.22f));
        v.Poly(new Vector2[] { new(0, 0), new(0, -h), new(w, -h * 0.7f), new(w, 0) }, Vg.Darken(col, 0.12f));
        v.Line(-w * 0.5f, -h * 0.12f, -w * 0.5f, -h * 0.68f, Vg.Col(255, 255, 255, 150), Math.Max(1, h * 0.02f));
    }

    /// <summary>Árbol de cristal: tronco nacarado y copa de cristales en abanico.</summary>
    private static void CrystalTree(Ctx c, float x, float y, float h, int seed, uint col)
    {
        var f = Brush(c, x, y);
        var w = h * 0.075f;
        var bark = Vg.Col(196, 182, 226);
        f.V.Ellipse(0, 1, w * 3, w * 0.6f, Vg.Col(50, 40, 90, 80));
        f.Limb(0, -h * 0.6f, -w * 2, -h * 0.72f, -w * 3.4f, -h * 0.92f, w * 0.8f, bark);
        f.Limb(0, -h * 0.64f, w * 2, -h * 0.76f, w * 3.2f, -h * 0.96f, w * 0.8f, bark);
        f.Blob(bark, -w * 2, 2, -w * 0.9f, -h * 0.14f, -w * 0.7f, -h * 0.5f, -w * 0.6f, -h, w * 0.6f, -h, w * 0.7f, -h * 0.5f, w * 0.95f, -h * 0.14f, w * 2.1f, 2, 0, 3);
        f.V.Curve(-w * 0.2f, -h * 0.9f, w * 0.1f, -h * 0.5f, -w * 0.3f, -h * 0.1f, Vg.Col(255, 255, 255, 130), 1.8f);
        foreach (var (bx, by, r) in new[] { (-w * 3.4f, -h * 0.9f, 0.32f), (w * 3.2f, -h * 0.94f, 0.32f), (0f, -h, 0.44f) })
        {
            for (var i = 0; i < 7; i++)
            {
                var order = i % 2 == 0 ? i / 2 : 6 - (i / 2);
                var a = (order - 3) * 0.42f;
                Shard(c, x + bx, y + by, h * r * (1 - (MathF.Abs(order - 3) * 0.1f)), order % 2 == 0 ? col : Vg.Mix(col, Vg.Col(150, 220, 250), 0.45f), a);
            }

            if (c.Night > 0.3f)
                c.Light(x + bx, y + by - (h * 0.12f), h * 0.05f, col);
        }

        for (var i = 0; i < 4; i++)
        {
            var tw = MathF.Sin((c.T * 2.2f) + (i * 1.9f) + seed);
            if (tw > 0)
                c.Vg.Star(x + (((i * 37) + (seed * 13)) % 80) - 40, y - (h * (0.96f + (i * 0.09f))), 2 + (tw * 3), Vg.Col(255, 255, 255, (int)(230 * tw)), i);
        }
    }

    /// <summary>Rama que asoma por una esquina.</summary>
    private static void Bough(Ctx c, float x, float y, int dir, uint leaf)
    {
        var sway = MathF.Sin(c.T * 0.8f) * 2;
        c.Vg.Curve(x, y, x + (dir * 36), y + 2, x + (dir * 78), y + 14 + sway, Vg.Col(104, 74, 64), 5);
        c.Vg.Curve(x + (dir * 30), y + 1, x + (dir * 48), y + 14, x + (dir * 54), y + 26 + sway, Vg.Col(104, 74, 64), 3);
        for (var i = 0; i < 13; i++)
        {
            var k = i / 12f;
            var px = x + (dir * (12 + (k * 70)));
            var py = y + (k * k * 14) + (i % 3 * 7) - 5 + (sway * k);
            if (Vg.Fine)
            {
                var part = i % 2 == 0 ? leaf : Vg.Darken(leaf, 0.1f);
                c.Vg.Clump(px, py, 9, 1, i, new Vector3(px, py + 2, 12), Vg.Lighten(part, 0.4f), part, Vg.Darken(part, 0.34f));
                continue;
            }

            c.Vg.Circle(px, py, 8.4f, i % 2 == 0 ? leaf : Vg.Darken(leaf, 0.1f));
            c.Vg.Circle(px - 2, py - 3, 4, Vg.WithAlpha(Vg.Lighten(leaf, 0.4f), 0.75f));
        }
    }

    /// <summary>El Gran Árbol: un tronco descomunal con raíces, hueco con puerta, runas y farolillos.</summary>
    /// <summary>Cactus gordito con costillas, espinas y una flor.</summary>
    private static void BigCactus(Ctx c, float x, float y)
    {
        var f = Brush(c, x, y);
        var skin = Vg.Col(92, 168, 104);
        f.V.Ellipse(0, 1, 22, 4.5f, Vg.Col(120, 86, 40, 90));
        f.Limb(-7, -22, -26, -18, -23, -38, 8.5f, Vg.Darken(skin, 0.06f));
        f.Limb(7, -30, 25, -27, 22, -46, 8, Vg.Darken(skin, 0.06f));
        f.Blob(skin, -10, 1, -12, -28, -9, -56, 0, -64, 9, -56, 12, -28, 10, 1);
        for (var i = -1; i <= 1; i++)
            f.V.Curve(i * 4.4f, -57 + (MathF.Abs(i) * 4), i * 7.4f, -30, i * 5.4f, -1, Vg.WithAlpha(Vg.Darken(skin, 0.4f), 0.6f), 1.3f);
        for (var i = 0; i < 9; i++)
        {
            var (px, py) = (-6 + (i * 5 % 13), -52 + (i * 6));
            f.V.Line(px, py, px + 2.6f, py - 1.6f, Vg.Col(255, 250, 220), 0.9f);
            f.V.Line(px, py, px - 2.2f, py - 1.8f, Vg.Col(255, 250, 220), 0.9f);
        }

        for (var i = 0; i < 5; i++)
        {
            var a = (i * MathF.Tau / 5) - 1.57f;
            f.V.Ellipse(2 + (MathF.Cos(a) * 4), -66 + (MathF.Sin(a) * 3.4f), 3.2f, 2.8f, Vg.Col(246, 120, 160), Vg.Col(150, 50, 90), 0.9f);
        }

        f.V.Circle(2, -66, 2.2f, Vg.Col(255, 220, 110));
    }

    private static void GreatTrunk(Ctx c, float x, float y)
    {
        var f = Brush(c, x, y);
        var bark = Vg.Col(140, 106, 76);
        f.V.Ellipse(0, 4, 176, 13, Vg.Col(30, 40, 30, 90));
        for (var side = -1; side <= 1; side += 2)
        {
            // Raíces que se van afinando.
            f.Blob(Vg.Darken(bark, 0.1f), side * 40, -62, side * 72, -40, side * 104, -20, side * 138, -8, side * 172, 4, side * 138, 6, side * 98, 4, side * 40, 4);
            f.Blob(Vg.Darken(bark, 0.03f), side * 34, -40, side * 66, -22, side * 92, -4, side * 122, 13, side * 84, 12, side * 34, 8);
            f.Limb(side * 40, -168, side * 92, -190, side * 150, -222, 28, bark);
        }

        f.Blob(bark, -92, 6, -66, -34, -56, -96, -62, -170, -76, -240, 76, -240, 62, -170, 56, -96, 68, -34, 94, 6, 40, 4, 0, 10, -40, 4);
        f.Patch(Vg.WithAlpha(Vg.Darken(bark, 0.36f), 0.5f), 34, -236, 70, -236, 56, -168, 50, -96, 62, -34, 84, 0, 40, -10, 26, -96);
        for (var i = 0; i < 9; i++)
        {
            var k = -0.86f + (i * 0.2f);
            f.V.Curve(k * 56, -230 + (i % 3 * 26), (k * 42) + 5, -110, k * 78, -6 - (i % 2 * 18), Vg.WithAlpha(Vg.Darken(bark, 0.44f), 0.7f), 2.2f + (i % 2));
        }

        f.V.Curve(-54, -218, -46, -110, -66, -24, Vg.WithAlpha(Vg.Lighten(bark, 0.42f), 0.5f), 5);

        // Hueco con la puerta y su escalera.
        f.Blob(Vg.Darken(bark, 0.5f), -22, -2, -24, -30, -14, -52, 2, -58, 17, -50, 24, -28, 22, -2, 0, 1);
        HutDoor(c, x, y - 3, 1.24f);

        // Runas que respiran.
        for (var i = 0; i < 5; i++)
        {
            var glow = Vg.Col(170, 255, 220, (int)(150 + (100 * MathF.Sin((c.T * 1.6f) + (i * 0.9f)))));
            var (rx, ry) = (-38 + (i * 19), -78 - (MathF.Sin((i + 0.5f) * 0.62f) * 26));
            f.V.Line(rx, ry - 6, rx, ry + 6, glow, 2);
            f.V.Line(rx, ry - 6, rx + (i % 2 == 0 ? 5 : -5), ry - 1, glow, 2);
            f.V.Line(rx, ry + 1, rx + (i % 2 == 0 ? -4 : 4), ry + 5, glow, 2);
            if (c.Night > 0.3f)
                c.Light(x + rx, y + ry, 3, Vg.Col(150, 250, 210));
        }

        for (var i = 0; i < 5; i++)
            f.V.Ellipse(-90 + (i * 45), 5, 21, 5, Vg.Col(112, 168, 88));
        var leaf = Vg.Col(104, 176, 102);
        Crown(c, x - 150, y - 218, 58, Vg.Darken(leaf, 0.08f), 1);
        Crown(c, x + 150, y - 218, 58, Vg.Darken(leaf, 0.05f), 4);
        Crown(c, x - 62, y - 226, 46, leaf, 2);
        Crown(c, x + 62, y - 226, 46, leaf, 6);
        foreach (var (lx, ly) in new[] { (-112f, 82f), (106f, 74f), (-70f, 66f) })
        {
            c.Vg.Line(x + lx, 0, x + lx, ly - 10, Vg.Col(110, 84, 60), 1.4f);
            Lantern(c, x + lx, ly, Vg.Col(250, 190, 90));
        }

        for (var i = 0; i < 3; i++)
            Vine(c, x - 34 + (i * 36), 0, 44 + (i * 13), i);
    }
}
