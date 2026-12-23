using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Las doce zonas del Lago Moguri. Se ven desde la orilla: cielo y paisaje arriba, agua abajo y, a la izquierda, el sitio
/// desde el que pesca el moogle. Primero <see cref="Lake"/>, luego el moogle y los peces, y al final <see cref="LakeFront"/>.
/// </summary>
public static unsafe partial class ScenePainter
{
    /// <summary>Altura a la que empieza el agua, altura de las tablas donde pisa el moogle y hasta dónde llegan (unidades; alto = 330).</summary>
    public const float LakeShore = 128, LakePier = 262, LakePierEnd = 126;

    /// <summary>Colores de cada zona: cielo arriba y abajo, agua clara y honda.</summary>
    private readonly record struct Waters(uint SkyTop, uint SkyLow, uint Shallow, uint Deep);

    private static Waters WatersOf(string zone) => zone switch
    {
        "reeds" => new(Vg.Col(150, 200, 215), Vg.Col(236, 236, 190), Vg.Col(150, 185, 130), Vg.Col(62, 104, 84)),
        "lilies" => new(Vg.Col(170, 205, 245), Vg.Col(255, 226, 235), Vg.Col(150, 215, 205), Vg.Col(58, 132, 142)),
        "falls" => new(Vg.Col(120, 190, 240), Vg.Col(215, 240, 250), Vg.Col(140, 225, 235), Vg.Col(38, 128, 178)),
        "forest" => new(Vg.Col(130, 180, 170), Vg.Col(215, 225, 175), Vg.Col(120, 165, 130), Vg.Col(36, 82, 76)),
        "mist" => new(Vg.Col(132, 140, 160), Vg.Col(190, 192, 196), Vg.Col(132, 146, 128), Vg.Col(56, 66, 72)),
        "ice" => new(Vg.Col(140, 185, 230), Vg.Col(232, 242, 252), Vg.Col(165, 215, 235), Vg.Col(48, 104, 160)),
        "crystal" => new(Vg.Col(44, 34, 78), Vg.Col(88, 66, 134), Vg.Col(110, 100, 200), Vg.Col(34, 34, 92)),
        "springs" => new(Vg.Col(165, 195, 225), Vg.Col(250, 225, 205), Vg.Col(150, 225, 220), Vg.Col(52, 142, 156)),
        "ruins" => new(Vg.Col(120, 175, 215), Vg.Col(240, 228, 196), Vg.Col(120, 200, 190), Vg.Col(34, 104, 122)),
        "lagoon" => new(Vg.Col(90, 180, 245), Vg.Col(205, 240, 255), Vg.Col(120, 232, 224), Vg.Col(28, 138, 192)),
        "stars" => new(Vg.Col(62, 58, 130), Vg.Col(190, 140, 200), Vg.Col(130, 120, 210), Vg.Col(38, 38, 104)),
        _ => new(Vg.Col(120, 190, 240), Vg.Col(220, 240, 250), Vg.Col(130, 205, 225), Vg.Col(44, 116, 166)),
    };

    /// <summary>El paisaje, el agua y el embarcadero.</summary>
    public static void Lake(ImDrawListPtr dl, Vector2 min, Vector2 max, string zone, float time, LakeNow now)
    {
        var before = Hour;
        Hour = now.Hour;
        Lights.Clear();
        Lanterns.Clear();
        var c = new Ctx(dl, min, max, time, now.Hour);
        var w = WatersOf(zone);
        var grey = zone == "crystal" ? 0 : now.Sky switch { FishSky.Storm => 0.75f, FishSky.Rain => 0.55f, FishSky.Snow => 0.4f, FishSky.Fog => 0.5f, _ => 0f };
        var (top, low) = (Vg.Mix(w.SkyTop, Vg.Col(96, 108, 128), grey), Vg.Mix(w.SkyLow, Vg.Col(168, 178, 192), grey));

        if (zone == "crystal")
            c.Grad(0, LakeShore, top, low);
        else
            Sky(c, top, low, LakeShore, grey);
        LakeFar(c, zone, now);
        LakeWater(c, zone, w, now, grey);
        LakePlace(c, zone);
        SealLights(dl);
        Hour = before;
    }

    /// <summary>Lo que va por delante: plantas de la orilla, el tiempo que hace y la luz de la hora.</summary>
    public static void LakeFront(ImDrawListPtr dl, Vector2 min, Vector2 max, string zone, float time, LakeNow now)
    {
        var before = Hour;
        Hour = now.Hour;
        var c = new Ctx(dl, min, max, time, now.Hour);
        LakeNear(c, zone);
        if (zone != "crystal")
            LakeWeather(c, now.Sky);
        SealLights(dl);
        Lighting(dl, min, max, zone == "crystal" ? "bg_house" : "lake", time);
        if (zone != "crystal" && now.Sky == FishSky.Storm)
        {
            // Relámpago de vez en cuando, suave para que no moleste.
            var k = time % 7.3f;
            if (k < 0.35f)
                c.Band(0, H, Vg.Col(235, 240, 255, (int)(70 * (1 - (k / 0.35f)))));
        }

        Hour = before;
    }

    // ---------------- Agua ----------------

    private static void LakeWater(Ctx c, string zone, Waters w, LakeNow now, float grey)
    {
        var v = c.Vg;
        var dim = 0.45f + (0.55f * c.Day);
        uint Tone(uint col) => Vg.Mix(Vg.Col(22, 28, 66), Vg.Mix(col, Vg.Col(96, 112, 132), grey * 0.6f), dim);
        c.Grad(LakeShore, 210, Tone(w.Shallow), Tone(Vg.Mix(w.Shallow, w.Deep, 0.7f)));
        c.Grad(210, H, Tone(Vg.Mix(w.Shallow, w.Deep, 0.7f)), Tone(w.Deep));

        // Brillo del cielo junto a la otra orilla.
        c.Grad(LakeShore, LakeShore + 16, Vg.Col(255, 255, 255, 90), Vg.Col(255, 255, 255, 0));

        if (Vg.Fine)
        {
            for (var i = 0; i < 16; i++)
            {
                var k = Rnd(i, 301);
                var y = LakeShore + 14 + (k * k * 170);
                var x = ((Rnd(i, 303) * (c.W + 160)) + (c.T * (1 + (k * 2)))) % (c.W + 160) - 80;
                v.Soft(x, y, 40 + (k * 70), 3 + (k * 9), i % 2 == 0 ? Tone(Vg.Lighten(w.Shallow, 0.35f)) : Tone(Vg.Darken(w.Deep, 0.25f)), 0.34f);
            }

            var h = Hour;
            var day = h is > 5.5f and < 19.5f;
            var sx = 30 + ((day ? (h - 5.5f) / 14f : ((h + 24 - 19.5f) % 24) / 10f) * (c.W - 60));
            var shine = (day ? Vg.Mix(Vg.Col(255, 180, 110), Vg.Col(255, 250, 214), c.Day) : Vg.Col(222, 230, 255));
            var show = zone == "crystal" ? 0 : (1 - grey) * 0.8f;
            for (var i = 0; i < 22 && show > 0.05f; i++)
            {
                var k = (i + 0.5f) / 22;
                var half = (5 + (k * 34)) * (0.45f + (0.55f * MathF.Abs(MathF.Sin((c.T * 1.3f) + (i * 2.1f)))));
                var x = sx + (MathF.Sin((c.T * 0.9f) + (i * 1.7f)) * (3 + (k * 13)));
                v.Soft(x, LakeShore + 4 + (k * k * 160), half, 0.8f + (k * 2), shine, show * (0.75f - (k * 0.5f)), 0.3f);
            }
        }

        // Olas: más juntas y finas lejos, más largas cerca.
        var wind = now.Sky is FishSky.Wind or FishSky.Storm ? 2f : 1f;
        for (var row = 0; row < 11; row++)
        {
            var k = row / 10f;
            var y = LakeShore + 7 + (k * k * 180) + (k * 10);
            var len = 9 + (k * 26);
            var step = 46 + (k * 58);
            var move = c.T * (3 + (k * 7)) * wind;
            for (var x = -step + (((row * 31) + move) % step); x < c.W; x += step)
            {
                var a = 0.5f + (0.5f * MathF.Sin((c.T * 1.6f) + (x * 0.03f) + row));
                var dy = MathF.Sin((c.T * 1.8f * wind) + (x * 0.05f)) * (0.6f + (k * 1.6f)) * wind;
                v.Curve(x, y + dy, x + (len / 2), y + dy - (1 + (k * 2)), x + len, y + dy, Vg.Col(255, 255, 255, (int)(50 + (90 * a))), 0.9f + (k * 0.9f));
            }
        }

        // Destellos.
        for (var i = 0; i < 9; i++)
        {
            var tw = MathF.Sin((c.T * 1.7f) + (i * 2.3f));
            if (tw < 0.35f)
                continue;
            v.Star(LakePierEnd + 24 + ((i * 67) % Math.Max(1, c.W - LakePierEnd - 40)), LakeShore + 16 + ((i * 43) % 150), 1.4f + (tw * 1.6f), Vg.Col(255, 255, 255, (int)(170 * tw)), i);
        }

        // Anillos de las gotas.
        if (zone == "crystal" || now.Sky is FishSky.Rain or FishSky.Storm)
        {
            var n = zone == "crystal" ? 4 : now.Sky == FishSky.Storm ? 26 : 18;
            for (var i = 0; i < n; i++)
            {
                var k = (c.T * (zone == "crystal" ? 0.4f : 1.3f)) + (i * 0.37f);
                var turn = (int)k;
                var f = k - turn;
                var x = ((i * 71) + (turn * 137)) % c.W;
                var y = LakeShore + 10 + (((i * 47) + (turn * 61)) % 188);
                var size = 0.5f + ((y - LakeShore) / 150);
                v.Ellipse(x, y, f * 11 * size, f * 3.6f * size, 0, Vg.Col(255, 255, 255, (int)(150 * (1 - f))), 1);
            }
        }
    }

    // ---------------- La otra orilla ----------------

    private static void LakeFar(Ctx c, string zone, LakeNow now)
    {
        var v = c.Vg;
        var wet = now.Sky is FishSky.Rain or FishSky.Storm or FishSky.Snow;
        var cloud = wet ? Vg.Col(150, 160, 178, 220) : Vg.Col(255, 255, 255, (int)(90 + (120 * c.Day)));
        const float s = LakeShore;
        if (zone != "crystal")
            Clouds(c, 20, cloud, now.Sky is FishSky.Wind or FishSky.Storm ? 3 : 1);
        switch (zone)
        {
            case "dock":
                Hills(c, s + 22, Vg.Col(130, 185, 145), Vg.Col(105, 168, 120), 62);
                c.Band(s - 8, s, Vg.Col(120, 175, 105));
                House(c, c.W - 150, s - 5, 38, 26, Vg.Col(240, 225, 200), Vg.Col(200, 85, 80), 18);
                House(c, c.W - 104, s - 5, 30, 20, Vg.Col(215, 230, 235), Vg.Col(85, 130, 185), 15);
                Lighthouse(c, c.W - 46, s - 4, 0.62f);
                Tree(c, 168, s - 4, 26, Vg.Col(95, 165, 90), Vg.Col(110, 78, 52));
                Tree(c, 196, s - 4, 20, Vg.Col(115, 180, 95), Vg.Col(110, 78, 52));
                break;
            case "reeds":
                Hills(c, s + 26, Vg.Col(165, 185, 125), Vg.Col(140, 170, 105), 58);
                for (var i = 0; i < c.W / 9; i++)
                    Reed(c, i * 9 + (i % 3 * 2), s + 3, 18 + (i * 7 % 17), i, i % 4 == 0);
                v.Ellipse(c.W * 0.7f, s + 2, 26, 5, Vg.Col(130, 150, 90));
                Heron(c, c.W * 0.7f, s);
                break;
            case "lilies":
                Hills(c, s + 24, Vg.Col(165, 210, 170), Vg.Col(140, 196, 150), 60);
                c.Band(s - 6, s, Vg.Col(130, 190, 120));
                Sakura(c, c.W * 0.46f, s - 2, 40);
                Sakura(c, c.W * 0.9f, s - 2, 52);
                MoonBridge(c, c.W * 0.68f, s + 5);
                Petals(c, Vg.Col(255, 195, 215, 220), 14);
                break;
            case "falls":
            {
                // Farallón con la cascada y su arcoíris.
                var x = c.W * 0.66f;
                var rock = Vg.Col(112, 124, 128);
                Crag(c, [new(x - 152, s), new(x - 124, 54), new(x - 92, 32), new(x - 60, 24), new(x - 26, 22), new(x + 28, 20), new(x + 66, 18), new(x + 98, 28), new(x + 130, 46), new(x + 196, s)], s, rock, 5);
                for (var i = 0; i < 6; i++)
                    Foliage(v, x - 108 + (i * 41), (i is 0 or 5 ? 42 : 22) + (i % 2 * 3), 15, i % 2 == 0 ? Vg.Col(90, 160, 90) : Vg.Col(105, 175, 95), i, c.T);
                v.Fan(new Vector2(x, 70), new Vector2[] { new(x - 25, 22), new(x - 12, 18), new(x + 12, 18), new(x + 25, 22), new(x + 28, 60), new(x + 32, s + 4), new(x - 32, s + 4), new(x - 28, 60) }, Vg.Col(190, 232, 245), Vg.Col(120, 172, 200), 1.2f);
                foreach (var k in new[] { -0.7f, -0.25f, 0.2f, 0.62f })
                    v.Stroke(x + (k * 23), 21, x + (k * 25), 66, x + (k * 30), s, Vg.Col(232, 248, 253, 200), 5, 0.4f);
                for (var i = 0; i < 9; i++)
                {
                    var fx = x - 24 + (i * 6);
                    var y = 26 + (((c.T * 85) + (i * 37)) % 92);
                    v.Line(fx, y, fx, Math.Min(s + 2, y + 18), Vg.Col(255, 255, 255, 210), 2.4f);
                }

                for (var i = 0; i < 9; i++)
                {
                    var puff = 0.5f + (0.5f * MathF.Sin((c.T * 3.4f) + (i * 1.3f)));
                    v.Circle(x - 34 + (i * 8.5f), s + 3 - (puff * 4), 7 + (puff * 3), Vg.Col(255, 255, 255, 150));
                }

                ReadOnlySpan<uint> arc = [Vg.Col(235, 90, 90, 120), Vg.Col(245, 175, 80, 120), Vg.Col(250, 235, 110, 120), Vg.Col(120, 210, 120, 120), Vg.Col(100, 160, 240, 120), Vg.Col(165, 115, 225, 120)];
                for (var i = 0; i < arc.Length; i++)
                    v.Arc(x, s + 4, 92 - (i * 4), 74 - (i * 4), MathF.PI, MathF.Tau, Vg.WithAlpha(arc[i], 0.2f + (0.3f * c.Day)), 4.2f);
                break;
            }

            case "forest":
                for (var i = 0; i < c.W / 26; i++)
                    Tree(c, 10 + (i * 27), s - 8 - (i % 3 * 4), 46 + (i * 13 % 18), Vg.Col(74, 122, 84), Vg.Col(80, 60, 46));
                for (var i = 0; i < c.W / 44; i++)
                    Tree(c, 30 + (i * 46), s + 2, 52 + (i * 17 % 20), i % 3 == 1 ? Vg.Col(196, 146, 66) : Vg.Col(98, 152, 82), Vg.Col(98, 70, 48));
                c.Band(s - 4, s, Vg.Col(76, 106, 62));
                for (var i = 0; i < 4; i++)
                {
                    // Rayos de sol entre las copas.
                    var x = c.W * (0.3f + (i * 0.18f));
                    v.Beam(x + 7, 0, 22, x - 30, s, 44, Vg.Col(255, 246, 190, (int)(80 * c.Day)));
                }

                MogHut(c, c.W * 0.84f, s, 0.62f);
                Firefly(c, 9, 60, 190);
                break;
            case "mist":
                for (var i = 0; i < c.W / 58; i++)
                    DeadTree(c, 26 + (i * 60), s + 2, 62 + (i * 23 % 26), i % 2 == 0 ? 1 : -1);
                c.Band(s - 3, s, Vg.Col(84, 92, 78));
                v.Rect(c.W * 0.7f, s - 24, c.W * 0.7f + 36, s, Vg.Col(96, 80, 70), Vg.Col(60, 50, 46), 1);
                v.Tri(c.W * 0.7f - 7, s - 24, c.W * 0.7f + 43, s - 24, c.W * 0.7f + 18, s - 46, Vg.Col(76, 66, 84));
                v.Rect(c.W * 0.7f + 13, s - 17, c.W * 0.7f + 23, s - 7, Vg.Col(255, 205, 110));
                c.Light(c.W * 0.7f + 18, s - 12, 4, Vg.Col(255, 205, 110));
                MistBand(c, s - 14, 26, 1);
                break;
            case "ice":
                for (var i = 0; i < 6; i++)
                {
                    var x = i * c.W / 5;
                    var h = 60 + (i * 29 % 34);
                    v.Tri(x - 66, s, x + 66, s, x, s - h, i % 2 == 0 ? Vg.Col(150, 175, 210) : Vg.Col(170, 194, 224));
                    v.Tri(x - 20, s - (h * 0.7f), x + 20, s - (h * 0.7f), x, s - h, Vg.Col(248, 251, 255));
                }

                c.Band(s - 5, s, Vg.Col(236, 244, 252));
                for (var i = 0; i < 5; i++)
                    Pine(c, 150 + (i * 27), s - 8, 30 + (i * 7 % 12), Vg.Col(76, 126, 118), true);
                Igloo(c, c.W * 0.84f, s);
                break;
            case "crystal":
                for (var i = 0; i < c.W / 34; i++)
                    Stalactite(c, 14 + (i * 36), 22 + (i * 19 % 34), Vg.Col(56, 44, 92));
                Crag(c, [new(-8, 74), new(30, 80), new(60, 92), new(120, 100), new(200, s)], s, Vg.Col(62, 50, 104), 3);
                Crag(c, [new(c.W - 210, s), new(c.W - 150, 104), new(c.W - 60, 86), new(c.W - 26, 72), new(c.W + 8, 62)], s, Vg.Col(62, 50, 104), 7);
                for (var i = 0; i < 9; i++)
                    Crystal(c, 150 + (i * 33 % Math.Max(1, c.W - 160)), s + 1, 18 + (i * 23 % 34), 0.5f + (i * 0.055f), i);
                c.Band(s - 2, s, Vg.Col(74, 62, 120));
                break;
            case "springs":
                Hills(c, s + 20, Vg.Col(196, 160, 140), Vg.Col(178, 140, 122), 66);
                Crag(c, [new(c.W * 0.49f, s), new(c.W * 0.545f, 86), new(c.W * 0.585f, 56), new(c.W * 0.6f, 44), new(c.W * 0.65f, 44), new(c.W * 0.67f, 58), new(c.W * 0.72f, 88), new(c.W * 0.8f, s)], s, Vg.Col(150, 112, 104), 9);
                v.Poly(new Vector2[] { new(c.W * 0.585f, 54), new(c.W * 0.6f, 44), new(c.W * 0.65f, 44), new(c.W * 0.668f, 54), new(c.W * 0.625f, 62) }, Vg.Col(240, 120, 70));
                c.Light(c.W * 0.625f, 50, 6, Vg.Col(255, 140, 70));
                c.Band(s - 5, s, Vg.Col(170, 140, 116));
                for (var i = 0; i < 8; i++)
                    v.Ellipse(150 + (i * 41), s, 12 + (i * 5 % 7), 6, i % 2 == 0 ? Vg.Col(140, 130, 128) : Vg.Col(160, 150, 144), Vg.Col(100, 92, 92), 1);
                StoneLantern(c, c.W * 0.4f, s - 2, 0.7f);
                Pagoda(c, c.W * 0.9f, s - 3, 0.5f, Vg.Col(190, 80, 70), Vg.Col(240, 225, 200));
                Steam(c, 9);
                break;
            case "ruins":
                Hills(c, s + 24, Vg.Col(150, 185, 150), Vg.Col(128, 168, 130), 56);
                c.Band(s - 4, s, Vg.Col(140, 160, 110));
                for (var i = 0; i < 6; i++)
                    Ruin(c, 156 + (i * 48), s + 4, 34 + (i * 37 % 40), i);
                v.Rect(c.W * 0.62f, s - 66, c.W * 0.62f + 72, s - 56, Vg.Col(206, 200, 180), Vg.Col(140, 134, 120), 1);
                v.Arc(c.W - 40, s, 30, 46, MathF.PI, MathF.Tau, Vg.Col(196, 190, 170), 9);
                break;
            case "lagoon":
                Sea(c, s - 22, s, Vg.Col(60, 160, 215));
                v.Ellipse(c.W * 0.62f, s + 2, 112, 13, Vg.Col(248, 228, 176));
                Palm(c, c.W * 0.58f, s, 58);
                Palm(c, c.W * 0.72f, s - 1, 70);
                Palm(c, c.W * 0.78f, s + 1, 46);
                Umbrella(c, c.W * 0.47f, s + 2);
                Gulls(c);
                Sailboat(c, c.W * 0.93f, s - 10, 0.55f);
                break;
            case "stars":
            {
                // Siempre se ven estrellas, hasta de día.
                for (var i = 0; i < 40; i++)
                {
                    var tw = 0.5f + (0.5f * MathF.Sin((c.T * 2) + (i * 1.9f)));
                    v.Star(((i * 83) + (i * i * 7)) % c.W, 5 + (((i * 31) + (i * i * 3)) % 100), 1 + (tw * 1.7f), Vg.Col(255, 246, 200, (int)(70 + (170 * tw))), i);
                }

                ShootingStar(c, 0);
                ShootingStar(c, 3.4f);
                for (var i = 0; i < 4; i++)
                {
                    // Islitas flotantes.
                    var x = c.W * (0.42f + (i * 0.17f));
                    var y = 62 + (i * 29 % 38) + (MathF.Sin(c.T + i) * 3);
                    var r = 24 - (i % 2 * 7);
                    v.Fan(new Vector2(x, y + (r * 0.3f)), new Vector2[] { new(x - r, y), new(x - (r * 0.74f), y + (r * 0.36f)), new(x - (r * 0.42f), y + (r * 0.44f)), new(x - (r * 0.22f), y + (r * 0.94f)), new(x + 2, y + (r * 1.18f)), new(x + (r * 0.24f), y + (r * 0.72f)), new(x + (r * 0.58f), y + (r * 0.5f)), new(x + (r * 0.8f), y + (r * 0.24f)), new(x + r, y) }, Vg.Col(132, 106, 160), Vg.Col(70, 52, 96), 1.2f);
                    v.Stroke(x - (r * 0.4f), y + 4, x - (r * 0.2f), y + (r * 0.5f), x, y + (r * 0.9f), Vg.Col(84, 64, 116, 170), 1.2f);
                    v.Clump(x, y, r * 1.06f, 0.26f, i, new Vector3(x, y, r), Vg.Col(186, 228, 178), Vg.Col(146, 200, 160), Vg.Col(96, 150, 140));
                    if (i % 2 == 0)
                        Tree(c, x, y, 22, Vg.Col(200, 150, 225), Vg.Col(110, 80, 110));
                    else
                        Crystal(c, x, y, 12, 0.6f, i);
                }

                Hills(c, s + 26, Vg.Col(112, 94, 160), Vg.Col(94, 78, 146), 54);
                c.Band(s - 3, s, Vg.Col(110, 96, 162));
                break;
            }
        }
    }

    // ---------------- Desde donde pesca ----------------

    private static void LakePlace(Ctx c, string zone)
    {
        var v = c.Vg;
        const float y = LakePier, end = LakePierEnd;
        v.Ellipse(end * 0.5f, H - 4, end * 0.75f, 20, Vg.Col(10, 24, 50, 60));
        switch (zone)
        {
            case "ice":
                v.Poly(new Vector2[] { new(-4, y - 5), new(end - 10, y - 5), new(end + 5, y + 8), new(end - 8, H + 4), new(-4, H + 4) }, Vg.Col(178, 212, 238), Vg.Col(120, 160, 200), 1.2f);
                v.Poly(new Vector2[] { new(-4, y - 5), new(end - 10, y - 5), new(end + 5, y + 8), new(end - 14, y + 16), new(-4, y + 18) }, Vg.Col(244, 250, 255));
                v.Line(20, y + 34, 58, y + 28, Vg.Col(255, 255, 255, 150), 2);
                v.Line(66, y + 48, 96, y + 42, Vg.Col(255, 255, 255, 130), 2);
                Snowman(c, 26, y + 8);
                break;
            case "ruins":
                v.Rect(-4, y - 4, end, y + 12, Vg.Col(212, 206, 186), Vg.Col(140, 134, 120), 1.2f);
                for (var i = 0; i < 3; i++)
                    v.Rect(8 + (i * 40), y + 12, 28 + (i * 40), H + 4, Vg.Col(190, 184, 166), Vg.Col(140, 134, 120), 1);
                for (var i = 0; i < 5; i++)
                    v.Ellipse(8 + (i * 26), y - 3, 9, 3.4f, Vg.Col(120, 165, 95));
                v.Line(46, y - 4, 52, y + 12, Vg.Col(150, 144, 130), 1);
                v.Line(92, y - 4, 88, y + 12, Vg.Col(150, 144, 130), 1);
                break;
            case "falls" or "crystal" or "springs" or "stars":
            {
                var rock = zone switch { "crystal" => Vg.Col(104, 88, 150), "springs" => Vg.Col(160, 146, 138), "stars" => Vg.Col(136, 112, 172), _ => Vg.Col(134, 146, 148) };
                var line = Vg.Darken(rock, 0.4f);
                Crag(c, [new(-10, y + 9), new(end - 34, y + 11), new(end - 12, y + 9), new(end + 2, y + 18), new(end + 8, y + 40), new(end + 12, H + 6)], H + 6, Vg.Darken(rock, 0.06f), 3);
                var top = Vg.Lighten(rock, 0.24f);
                v.Fan(new Vector2(40, y + 4), new Vector2[] { new(-8, y - 5), new(30, y - 6), new(end - 26, y - 4), new(end - 6, y + 2), new(end + 3, y + 10), new(end - 8, y + 15), new(end - 34, y + 13), new(end * 0.45f, y + 16), new(-8, y + 13) }, top, line, 1.4f);
                v.Soft(end * 0.4f, y + 1, end * 0.44f, 6, Vg.Lighten(top, 0.4f), 0.6f);
                for (var i = 0; i < 6; i++)
                    v.Ellipse(20 + (i * 19), y + 3 + (i * 37 % 8), 3.4f, 1.3f, Vg.Darken(top, 0.16f));
                if (zone == "falls")
                {
                    for (var i = 0; i < 4; i++)
                        v.Ellipse(6 + (i * 24), y - 2, 11, 4, Vg.Col(110, 178, 95));
                    Fern(c, 14, y);
                }
                else if (zone == "crystal")
                {
                    Crystal(c, 12, y, 34, 0.55f, 2);
                    Crystal(c, 26, y, 18, 0.72f, 5);
                }
                else if (zone == "springs")
                {
                    // Cubo y toalla.
                    v.Poly(new Vector2[] { new(8, y - 16), new(28, y - 16), new(25, y - 2), new(11, y - 2) }, Vg.Col(196, 146, 92), Vg.Col(120, 82, 50), 1.1f);
                    v.Rect(5, y - 20, 24, y - 14, Vg.Col(250, 250, 250), Vg.Col(170, 170, 180), 1);
                    v.Line(8, y - 17, 21, y - 17, Vg.Col(235, 110, 120), 1.6f);
                }
                else
                {
                    v.Circle(16, y - 6, 4, Vg.Col(255, 236, 150));
                    c.Light(16, y - 6, 5, Vg.Col(255, 236, 150));
                    v.Star(16, y - 6, 9, Vg.Col(255, 236, 150), c.T * 0.4f);
                }

                break;
            }

            case "lagoon":
                v.Ellipse(40, y + 46, 108, 52, Vg.Col(236, 210, 152));
                v.Ellipse(36, y + 42, 100, 46, Vg.Col(250, 230, 178));
                v.Curve(end - 2, y + 8, end + 16, y + 34, end + 8, H, Vg.Col(255, 255, 255, (int)(150 + (60 * MathF.Sin(c.T * 1.6f)))), 3);
                Starfish(c, 104, y + 44, Vg.Col(240, 130, 95));
                Shell(c, 30, y + 48);
                Palm(c, 6, y + 16, 104);
                break;
            default:
            {
                // Embarcadero de tablas.
                var wood = zone switch { "mist" => Vg.Col(122, 108, 98), "forest" => Vg.Col(140, 102, 70), "lilies" => Vg.Col(200, 92, 82), _ => Vg.Col(188, 142, 94) };
                var line = Vg.Darken(wood, 0.42f);
                for (var i = 0; i < 3; i++)
                {
                    var x = 14 + (i * 48);
                    v.Rect(x - 4, y + 6, x + 4, H + 4, Vg.Darken(wood, 0.22f), line, 1);
                    v.Ellipse(x, H - 10 + (MathF.Sin((c.T * 1.8f) + i) * 1.2f), 9, 2.6f, 0, Vg.Col(255, 255, 255, 130), 1);
                }

                v.Rect(-4, y + 6, end, y + 13, Vg.Darken(wood, 0.15f), line, 1.1f);
                v.Rect(-4, y - 4, end + 3, y + 7, wood, line, 1.2f);
                for (var i = 1; i < 9; i++)
                    v.Line(i * 14.6f, y - 4, (i * 14.6f) - 3, y + 7, line, 0.9f);
                if (zone == "mist")
                    LampPost(c, 12, y - 4, 44);
                else if (zone == "forest")
                    Mushrooms(c, 6, y - 4);
                else if (zone == "lilies")
                    PaperLantern(c, 14, y - 74);
                else
                {
                    v.Line(14, y - 4, 14, y - 40, line, 3);
                    v.Line(14, y - 38, 24, y - 38, line, 2);
                    Lantern(c, 24, y - 28, Vg.Col(240, 96, 88));
                    if (zone == "dock")
                    {
                        Barrel(c, 13, y - 4);
                        Sailboat(c, c.W * 0.5f, LakeShore + 26, 0.7f);
                    }
                }

                break;
            }
        }
    }

    // ---------------- Primer plano ----------------

    private static void LakeNear(Ctx c, string zone)
    {
        var v = c.Vg;
        switch (zone)
        {
            case "reeds":
                for (var i = 0; i < 12; i++)
                    Reed(c, c.W - 86 + (i * 8), H + 6, 48 + (i * 17 % 36), i, i % 2 == 0);
                break;
            case "lilies":
                Pad(c, c.W - 40, H - 22, 27, true);
                Pad(c, c.W - 98, H - 10, 20, false);
                Pad(c, c.W - 26, LakeShore + 74, 14, false);
                Pad(c, LakePierEnd + 34, H - 12, 18, true);
                break;
            case "forest":
                Fern(c, c.W - 20, H + 4);
                Fern(c, c.W - 58, H + 9);
                Mushrooms(c, c.W - 52, H + 1);
                Firefly(c, 8, 140, 300);
                break;
            case "mist":
                Reed(c, c.W - 18, H + 5, 58, 1, false);
                Reed(c, c.W - 30, H + 5, 42, 3, true);
                MistBand(c, 176, 22, -1);
                MistBand(c, 262, 28, 1.4f);
                break;
            case "ice":
                Floe(c, c.W - 46, H - 28, 32);
                Floe(c, c.W - 120, LakeShore + 34, 17);
                Floe(c, LakePierEnd + 42, H - 8, 19);
                break;
            case "crystal":
                Crystal(c, c.W - 18, H + 2, 46, 0.62f, 3);
                Crystal(c, c.W - 42, H + 2, 26, 0.5f, 7);
                Motes(c, Vg.Col(200, 180, 255));
                break;
            case "springs":
                Bamboo(c, c.W - 34, H + 2, 3);
                v.Ellipse(c.W - 84, H, 24, 12, Vg.Col(150, 140, 136), Vg.Col(100, 92, 92), 1);
                Steam(c, 6);
                break;
            case "ruins":
                v.Rect(c.W - 54, H - 34, c.W - 22, H + 4, Vg.Col(196, 190, 170), Vg.Col(140, 134, 120), 1.2f);
                v.Rect(c.W - 60, H - 42, c.W - 16, H - 32, Vg.Col(214, 208, 188), Vg.Col(140, 134, 120), 1.2f);
                v.Ellipse(c.W - 38, H - 41, 17, 4.4f, Vg.Col(120, 165, 95));
                break;
            case "lagoon":
                v.Ellipse(c.W - 14, H + 8, 62, 24, Vg.Col(250, 230, 178));
                Starfish(c, c.W - 34, H - 7, Vg.Col(245, 150, 105));
                break;
            case "falls":
                v.Ellipse(c.W - 24, H - 2, 34, 18, Vg.Col(134, 146, 148), Vg.Col(84, 94, 98), 1.2f);
                v.Ellipse(c.W - 26, H - 14, 24, 5, Vg.Col(110, 178, 95));
                break;
            case "stars":
                for (var i = 0; i < 12; i++)
                {
                    var k = ((c.T * 0.16f) + (i * 0.083f)) % 1;
                    v.Star(LakePierEnd + 10 + (i * 53 % Math.Max(1, c.W - LakePierEnd - 20)), H - (k * 200), 2.6f * MathF.Sin(k * MathF.PI), Vg.Col(255, 240, 170, (int)(210 * MathF.Sin(k * MathF.PI))), c.T + i);
                }

                break;
            default:
                Reed(c, c.W - 14, H + 5, 44, 2, true);
                Reed(c, c.W - 24, H + 5, 34, 4, false);
                Reed(c, c.W - 34, H + 5, 26, 5, true);
                break;
        }
    }

    private static void LakeWeather(Ctx c, FishSky sky)
    {
        var v = c.Vg;
        switch (sky)
        {
            case FishSky.Rain:
            case FishSky.Storm:
            {
                var (n, lean) = sky == FishSky.Storm ? (90, 9f) : (58, 4f);
                for (var i = 0; i < n; i++)
                {
                    var y = (((c.T * (420 + (i % 5 * 40))) + (i * 53)) % (H + 40)) - 20;
                    var x = (((i * 61) - (y * lean / 40)) % (c.W + 20)) + 10;
                    v.Line(x, y, x - (lean * 0.45f), y + 13, Vg.Col(215, 232, 250, 150), 1.1f);
                }

                break;
            }

            case FishSky.Snow:
                Snow(c, 54);
                break;
            case FishSky.Fog:
                MistBand(c, 100, 30, 1);
                MistBand(c, 170, 30, -1.3f);
                MistBand(c, 244, 34, 0.8f);
                break;
            case FishSky.Wind:
                for (var i = 0; i < 7; i++)
                {
                    var x = (((c.T * (150 + (i * 16))) + (i * 97)) % (c.W + 160)) - 120;
                    var y = 18 + (i * 41 % 250) + (MathF.Sin(c.T + i) * 5);
                    v.Curve(x, y, x + 34, y - 8, x + 66, y, Vg.Col(255, 255, 255, 120), 1.6f);
                    v.Arc(x + 66, y - 5, 5, 5, -1.4f, 1.5f, Vg.Col(255, 255, 255, 120), 1.6f);
                    var leaf = v;
                    leaf.Origin = c.P((x * 1.2f) + 40, y + 18);
                    leaf.Rotation = (c.T * 5) + i;
                    leaf.Ellipse(0, 0, 4, 1.8f, i % 2 == 0 ? Vg.Col(130, 185, 80) : Vg.Col(220, 160, 70));
                }

                break;
            case FishSky.Heat:
                c.Band(0, H, Vg.Col(255, 190, 90, 26));
                for (var i = 0; i < 6; i++)
                {
                    var y = LakeShore - 4 - (i * 4);
                    for (var x = 0f; x < c.W; x += 30)
                        v.Curve(x, y, x + 15, y + (MathF.Sin((c.T * 3) + (x * 0.1f) + i) * 3), x + 30, y, Vg.Col(255, 255, 255, 34), 1.4f);
                }

                break;
        }
    }

    // ---------------- Piezas del lago ----------------

    private static void Reed(Ctx c, float x, float y, float h, int seed, bool tail)
    {
        var sway = MathF.Sin((c.T * 1.2f) + (seed * 0.8f)) * h * 0.07f;
        c.Vg.Curve(x, y, x, y - (h * 0.6f), x + sway, y - h, seed % 2 == 0 ? Vg.Col(118, 160, 84) : Vg.Col(142, 176, 92), Math.Max(1.6f, h * 0.05f));
        if (tail)
            c.Vg.Ellipse(x + sway, y - h, Math.Max(1.8f, h * 0.055f), Math.Max(4, h * 0.16f), Vg.Col(138, 92, 56));
    }

    private static void Heron(Ctx c, float x, float y)
    {
        var v = c.Vg;
        var peck = MathF.Max(0, MathF.Sin(c.T * 0.7f) - 0.8f) * 24;
        v.Line(x - 2, y, x - 2, y - 14, Vg.Col(90, 80, 70), 1.4f);
        v.Line(x + 3, y, x + 3, y - 14, Vg.Col(90, 80, 70), 1.4f);
        v.Ellipse(x - 2, y - 18, 11, 6.4f, Vg.Col(240, 244, 248), Vg.Col(130, 140, 155), 1);
        v.Curve(x + 6, y - 20, x + 14, y - 28 + peck, x + 9, y - 37 + peck, Vg.Col(240, 244, 248), 3.4f);
        v.Circle(x + 10, y - 38 + peck, 3.6f, Vg.Col(240, 244, 248), Vg.Col(130, 140, 155), 0.8f);
        v.Tri(x + 13, y - 39.6f + peck, x + 13, y - 36.6f + peck, x + 23, y - 37 + peck, Vg.Col(235, 170, 70));
        v.Circle(x + 11, y - 38.8f + peck, 0.8f, Vg.Col(40, 40, 50));
    }

    private static void MoonBridge(Ctx c, float x, float y)
    {
        var v = c.Vg;
        var red = Vg.Col(206, 82, 74);
        v.Arc(x, y, 46, 24, MathF.PI, MathF.Tau, Vg.Darken(red, 0.2f), 7);
        v.Arc(x, y - 13, 46, 24, MathF.PI, MathF.Tau, red, 2.6f);
        for (var i = 0; i <= 6; i++)
        {
            var a = MathF.PI + (0.25f + (i * 0.44f));
            v.Line(x + (MathF.Cos(a) * 46), y + (MathF.Sin(a) * 24), x + (MathF.Cos(a) * 46), y - 13 + (MathF.Sin(a) * 24), red, 1.8f);
        }
    }

    private static void DeadTree(Ctx c, float x, float y, float h, int dir)
    {
        var v = c.Vg;
        var bark = Vg.Col(74, 70, 72);
        v.Curve(x, y, x + (dir * 5), y - (h * 0.5f), x - (dir * 3), y - h, bark, 6);
        v.Curve(x + (dir * 2), y - (h * 0.45f), x + (dir * 14), y - (h * 0.6f), x + (dir * 22), y - (h * 0.92f), bark, 3.2f);
        v.Curve(x, y - (h * 0.65f), x - (dir * 12), y - (h * 0.75f), x - (dir * 17), y - (h * 1.04f), bark, 2.6f);
        v.Curve(x + (dir * 12), y - (h * 0.62f), x + (dir * 24), y - (h * 0.62f), x + (dir * 28), y - (h * 0.74f), bark, 1.8f);
    }

    private static void MistBand(Ctx c, float y, float h, float speed)
    {
        for (var i = 0; i < 7; i++)
        {
            var w = c.W + 200;
            var x = (((((c.T * 9 * speed) + (i * w / 7)) % w) + w) % w) - 100;
            c.Vg.Ellipse(x, y + (i % 3 * 7), 74, h * 0.5f, Vg.Col(225, 230, 236, 44));
            c.Vg.Ellipse(x + 20, y + 4 + (i % 3 * 7), 46, h * 0.34f, Vg.Col(235, 238, 242, 44));
        }
    }

    private static void Igloo(Ctx c, float x, float y)
    {
        var v = c.Vg;
        var line = Vg.Col(140, 170, 205);
        v.Circle(x, y, 25, Vg.Col(240, 247, 253), line, 1.1f);
        v.Arc(x, y, 25, 13, MathF.PI, MathF.Tau, line, 1);
        v.Line(x, y - 25, x, y - 13, line, 1);
        v.Line(x - 13, y - 12, x - 13, y, line, 1);
        v.Circle(x + 6, y, 10, Vg.Col(222, 235, 247), line, 1.1f);
        v.Circle(x + 6, y, 6.4f, Vg.Col(255, 205, 120));
        c.Light(x + 6, y - 3, 4, Vg.Col(255, 205, 120));
    }

    private static void Floe(Ctx c, float x, float y, float r)
    {
        var by = y + (MathF.Sin((c.T * 1.3f) + x) * 1.6f);
        c.Vg.Ellipse(x, by + (r * 0.14f), r, r * 0.34f, Vg.Col(150, 196, 226));
        c.Vg.Ellipse(x, by, r, r * 0.3f, Vg.Col(242, 249, 255), Vg.Col(170, 205, 232), 1);
    }

    private static void Pad(Ctx c, float x, float y, float r, bool flower)
    {
        var v = c.Vg;
        var by = y + (MathF.Sin((c.T * 1.2f) + x) * 1.2f);
        v.Ellipse(x, by + 2, r, r * 0.38f, Vg.Col(20, 60, 70, 90));
        v.Ellipse(x, by, r, r * 0.38f, Vg.Col(104, 176, 96), Vg.Col(66, 126, 70), 1.1f);
        for (var i = 0; i < 5; i++)
        {
            var (s, k) = MathF.SinCos((i * 1.1f) + 0.5f);
            v.Line(x, by, x + (k * r * 0.8f), by + (s * r * 0.3f), Vg.Col(76, 142, 78), 0.9f);
        }

        if (!flower)
            return;
        for (var i = -2; i <= 2; i++)
        {
            var e = v;
            e.Origin = c.P(x + (r * 0.2f), by - 2);
            e.Rotation = i * 0.55f;
            e.Ellipse(0, -r * 0.24f, r * 0.13f, r * 0.27f, i % 2 == 0 ? Vg.Col(255, 200, 220) : Vg.Col(255, 172, 204), Vg.Col(214, 120, 160), 0.7f);
        }

        v.Circle(x + (r * 0.2f), by - 3, r * 0.1f, Vg.Col(255, 220, 110));
    }

    private static void Ruin(Ctx c, float x, float y, float h, int seed)
    {
        var v = c.Vg;
        var stone = seed % 2 == 0 ? Vg.Col(206, 200, 180) : Vg.Col(190, 186, 170);
        var line = Vg.Col(140, 134, 120);
        v.Rect(x - 7, y - h, x + 7, y, stone, line, 1);
        for (var i = -1; i <= 1; i++)
            v.Line(x + (i * 3.6f), y - h + 3, x + (i * 3.6f), y - 1, Vg.Darken(stone, 0.12f), 1);
        if (seed % 3 == 1)
            v.Tri(x - 8, y - h + 1, x + 8, y - h + 1, x + 4, y - h - 6, stone);
        else
            v.Rect(x - 10, y - h - 5, x + 10, y - h, Vg.Lighten(stone, 0.1f), line, 1);
        v.Ellipse(x - 2, y - 3, 8, 3.4f, Vg.Col(116, 160, 92));
    }

    private static void Steam(Ctx c, int n)
    {
        for (var i = 0; i < n; i++)
        {
            var k = ((c.T * 0.2f) + (i * 0.171f)) % 1;
            var x = LakePierEnd + 20 + ((i * 83) % Math.Max(1, c.W - LakePierEnd - 20)) + (MathF.Sin((c.T * 0.9f) + i) * 8);
            var y = LakeShore + 40 + (i * 37 % 120) - (k * 70);
            c.Vg.Circle(x, y, 9 + (k * 17), Vg.Col(255, 255, 255, (int)(66 * MathF.Sin(k * MathF.PI))));
        }
    }

    private static void Firefly(Ctx c, int n, float y0, float y1)
    {
        for (var i = 0; i < n; i++)
        {
            var x = ((i * 97) % c.W) + (MathF.Sin((c.T * 0.6f) + (i * 2)) * 18);
            var y = y0 + ((i * 41) % (y1 - y0)) + (MathF.Cos((c.T * 0.8f) + i) * 9);
            var on = MathF.Max(0, MathF.Sin((c.T * 1.6f) + (i * 1.7f)));
            if (on > 0.05f)
                c.Vg.Circle(x, y, 1.6f, Vg.Col(240, 255, 150, (int)(255 * on * (0.25f + (0.75f * c.Night)))));
            if (on > 0.4f && c.Night > 0.3f)
                c.Light(x, y, 1.6f, Vg.Col(235, 255, 140));
        }
    }
}
