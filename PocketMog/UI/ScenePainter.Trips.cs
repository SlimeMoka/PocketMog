using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// Los sitios de las aventuras. Todo va por capas que se desplazan al caminar (lo cercano, más deprisa) y se reparte por el
/// camino con un número fijo, así que cada árbol es siempre el mismo mientras cruza la pantalla.
/// </summary>
public static partial class ScenePainter
{
    /// <summary>Altura a la que empieza el suelo por el que se camina.</summary>
    private const float Walk = 262f;

    /// <summary>Pincel de sitio con el (0, 0) puesto en (x, y) y todo a escala <paramref name="k"/>.</summary>
    private static Ctx Spot(Ctx c, float x, float y, float k = 1) => new(c, c.P(x, y), k);

    /// <summary>
    /// Reparte cosas por el camino: una cada <paramref name="step"/> unidades. A quien dibuja le llega una x que no cambia (el
    /// que se mueve es el pincel), para que las hojas y las sombras no bailen al andar.
    /// </summary>
    private static void Row(Ctx c, float off, float step, float margin, int salt, float y, float k, Action<Ctx, float, int> draw, float jitter = 0.5f)
    {
        var last = (int)MathF.Ceiling((off + c.W + margin) / step);
        for (var i = (int)MathF.Floor((off - margin) / step); i <= last; i++)
        {
            var n = ((i % 60) + 60) % 60;
            var x = ((i + ((Rnd(n, salt) - 0.5f) * jitter)) * step) - off;
            if (x < -margin || x > c.W + margin)
                continue;
            var fixedX = 40 + (n * 13f);
            draw(Spot(c, x - (fixedX * k), y, k), fixedX, n);
        }
    }

    /// <summary>Loma de lado a lado que se desplaza.</summary>
    private static void Ridge(Ctx c, float off, float y, float bottom, float high, float wave, float phase, uint col, float rim = 1.6f)
        => Strip(c, x => y - (high * (MathF.Sin(((x + off) * wave) + phase) + (0.45f * MathF.Sin(((x + off) * wave * 2.3f) + (phase * 1.7f))))), bottom, col, Vg.Lighten(col, 0.28f), rim);

    /// <summary>Un sitio de aventura entero, con la luz de la hora.</summary>
    public static void Trip(ImDrawListPtr dl, Vector2 min, Vector2 max, string place, string scene, bool underground, float t, float scroll, float hour)
    {
        var before = Hour;
        Hour = scene == "starfall" ? 0.4f : underground ? 12 : hour;
        Lights.Clear();
        Lanterns.Clear();
        var c = new Ctx(dl, min, max, t, Hour);
        switch (scene)
        {
            case "forest": TripForest(c, place, scroll); break;
            case "coast": TripCoast(c, place, scroll); break;
            case "cave": TripCave(c, place, scroll); break;
            case "ruins": TripRuins(c, place, scroll); break;
            case "mountain": TripMountain(c, place, scroll); break;
            case "swamp": TripSwamp(c, place, scroll); break;
            case "desert": TripDesert(c, place, scroll); break;
            case "volcano": TripVolcano(c, place, scroll); break;
            case "sky": TripSky(c, scroll); break;
            case "starfall": TripStarfall(c, scroll); break;
            default: TripMeadow(c, place, scroll); break;
        }

        SealLights(dl);

        // Bajo tierra siempre hay la misma penumbra; en la lluvia de estrellas, siempre es de noche, pero se ve bien.
        var night = underground ? 0.24f : scene == "starfall" ? 0.4f : c.Night;
        if (!underground && c.Dusk > 0.01f)
            dl.AddRectFilled(min, max, Vg.Col(255, 120, 60, (int)(c.Dusk * 45)));
        if (night > 0.01f)
            dl.AddRectFilled(min, max, Vg.Col(14, 18, 56, (int)(night * 130)));
        var seen = Visible(dl, Lights);
        var glow = underground ? 0.75f : 0.15f + (0.85f * c.Night);
        for (var i = 0; i < Lights.Count; i++)
        {
            if (seen[i] > 0)
                PaintLight(dl, Lights[i], glow, seen[i], t);
        }

        Lights.Clear();
        Hour = before;
    }

    // ---------------- El camino ----------------

    private enum Way
    {
        Dirt,
        Sand,
        Snow,
        Slabs,
        Rock,
        Cloud,
    }

    /// <summary>El suelo por el que se camina: terreno con su borde, senda con piedrecitas y matas delante.</summary>
    private static void Trail(Ctx c, float off, uint ground, uint path, Way way)
    {
        var v = c.Vg;
        float Edge(float x) => Walk - 2.4f + (1.6f * MathF.Sin((x + off) * 0.05f));
        float Top(float x) => 286 + (1.8f * MathF.Sin((x + off) * 0.035f)) + (0.8f * MathF.Sin((x + off) * 0.13f));
        float Low(float x) => 309 + (2 * MathF.Sin(((x + off) * 0.031f) + 2)) + (0.8f * MathF.Sin((x + off) * 0.11f));
        Strip(c, Edge, H, ground, Vg.Lighten(ground, 0.3f), 1.8f);
        c.Grad(Walk + 4, 286, Vg.WithAlpha(Vg.Lighten(ground, 0.2f), 0.5f), Vg.WithAlpha(ground, 0));

        // Borde de hierba contra el fondo.
        if (way == Way.Dirt && Fine(c))
        {
            var first = (int)MathF.Floor(off / 5);
            for (var i = first; i < first + (c.W / 5) + 2; i++)
            {
                var n = ((i % 211) + 211) % 211;
                var x = ((i + Rnd(n)) * 5) - off;
                v.Tri(x - 1.9f, Edge(x) + 1.6f, x + 1.9f, Edge(x) + 1.6f, x + (Rnd(n, 3) * 3) - 1.5f, Edge(x) - 3 - (Rnd(n, 2) * 4), n % 3 == 0 ? Vg.Lighten(ground, 0.26f) : Vg.Lighten(ground, 0.08f));
            }
        }

        if (way == Way.Slabs)
        {
            // Losas grandes: el camino entero es piedra.
            Strip(c, x => 281, 316, Vg.Darken(path, 0.24f), Vg.Darken(path, 0.4f), 1.4f);
            for (var row = 0; row < 2; row++)
            {
                var (y0, y1) = row == 0 ? (283f, 297f) : (299f, 314f);
                Row(c, off + (row * 27), 54, 60, 61 + row, 0, 1, (e, x, n) =>
                {
                    var tone = Vg.Mix(path, n % 3 == 0 ? Vg.Lighten(path, 0.24f) : Vg.Darken(path, 0.14f), 0.55f);
                    Craft.Round(e.Vg, x - 26, y0, x + 26, y1, 2.4f, tone, Vg.Darken(path, 0.42f), 1.1f);
                    e.Vg.Line(x - 22, y0 + 2, x + 21, y0 + 2, Vg.WithAlpha(Vg.Lighten(path, 0.5f), 0.7f), 1.2f);
                    if (n % 4 == 1)
                        e.Vg.Curve(x - 6, y0 + 1, x + 2, y0 + 6, x - 2, y1 - 2, Vg.WithAlpha(Vg.Darken(path, 0.45f), 0.7f), 1);
                    if (n % 5 == 2)
                        e.Vg.Ellipse(x + 20, y1 - 1.4f, 8, 2.4f, Vg.Col(116, 160, 92, 220));
                }, 0);
            }
        }
        else
        {
            Strip(c, Top, H, path, Vg.Darken(path, 0.24f), 1.8f);
            c.Grad(290, 306, Vg.WithAlpha(Vg.Lighten(path, 0.3f), 0.28f), Vg.WithAlpha(path, 0));
            Strip(c, Low, H, Vg.Darken(ground, 0.05f), Vg.Lighten(ground, 0.24f), 1.8f);
            Row(c, off, 34, 20, 62, 297, 1, (e, x, n) =>
            {
                var y = (Rnd(n, 63) * 14) - 7;
                var r = 1.6f + (Rnd(n, 64) * 2.4f);
                if (way is Way.Snow or Way.Cloud)
                {
                    e.Vg.Ellipse(x, y, r * 4, r * 0.8f, Vg.WithAlpha(Vg.Lighten(path, 0.6f), 0.7f));
                    return;
                }

                if (way == Way.Sand)
                {
                    e.Vg.Curve(x - 9, y, x, y - 3, x + 9, y, Vg.WithAlpha(Vg.Darken(path, 0.24f), 0.6f), 1.2f);
                    e.Vg.Curve(x - 6, y + 1.6f, x + 3, y - 1.4f, x + 12, y + 1.6f, Vg.WithAlpha(Vg.Lighten(path, 0.5f), 0.6f), 1.2f);
                    return;
                }

                e.Vg.Ellipse(x, y, r * 1.3f, r * 0.8f, Vg.Darken(path, 0.2f), Vg.Darken(path, 0.36f), 0.8f);
                e.Vg.Ellipse(x - (r * 0.3f), y - (r * 0.2f), r * 0.6f, r * 0.3f, Vg.Lighten(path, 0.36f));
                e.Vg.Ellipse(x + 14, y * -0.6f, 7, 1.2f, Vg.WithAlpha(Vg.Darken(path, 0.16f), 0.5f));
            });
        }

        // Manchas de luz y matas, detrás y delante de la senda.
        if (way is Way.Dirt or Way.Slabs)
        {
            Row(c, off, 19, 16, 65, 0, 1, (e, x, n) =>
            {
                var front = n % 2 == 0;
                var y = front ? 319 + (Rnd(n, 66) * 10) : 268 + (Rnd(n, 66) * 14);
                Tuft(e, x, y, front ? 1.15f : 0.8f, n % 3 == 0 ? Vg.Lighten(ground, 0.34f) : Vg.Darken(ground, 0.26f), n);
            });
        }
    }

    // ---------------- Pradera, colinas y campo de flores ----------------

    private static void TripMeadow(Ctx c, string place, float s)
    {
        var gold = place == "hills";
        var flowers = place == "flowerfield";
        var grass = gold ? Vg.Col(214, 190, 96) : flowers ? Vg.Col(134, 198, 118) : Vg.Col(136, 202, 104);
        var far = gold ? Vg.Col(206, 190, 128) : flowers ? Vg.Col(176, 180, 214) : Vg.Col(150, 200, 162);
        Sky(c, gold ? Vg.Col(120, 184, 232) : Vg.Col(116, 188, 244), gold ? Vg.Col(255, 240, 204) : flowers ? Vg.Col(252, 230, 244) : Vg.Col(222, 244, 250), 230);
        Clouds(c, 26, Vg.Col(255, 255, 255, 235));
        Ridge(c, s * 0.05f, 176, 262, 13, 0.011f, 1, Vg.Mix(far, Vg.Col(186, 214, 240), 0.45f));
        Ridge(c, s * 0.11f, 194, 262, 9, 0.014f, 3.4f, far, 2);
        Row(c, s * 0.11f, 27, 20, 3, 192, 1, (e, x, n) => PaleTree(e, x, 9 + (Rnd(n, 6) * 5), 6 + (Rnd(n, 7) * 4), Vg.Mix(Vg.Darken(far, 0.14f), Vg.Col(120, 170, 120), 0.3f)));
        Ridge(c, s * 0.2f, 212, 262, 6, 0.018f, 0.4f, Vg.Mix(far, grass, 0.6f), 2);
        if (gold)
        {
            // Molinos en lo alto y campos de trigo.
            Row(c, s * 0.2f, 330, 60, 8, 214, 0.9f, (e, x, n) => Windmill(e, x, 0, n));
            Row(c, s * 0.2f, 62, 40, 9, 218, 1, (e, x, n) => HayBale(e, x, 0, 0.55f));
        }
        else if (!flowers)
        {
            Row(c, s * 0.2f, 380, 60, 8, 216, 0.62f, (e, x, n) => MogHut(e, x, 0, 1));
            Row(c, s * 0.2f, 74, 40, 10, 217, 0.5f, (e, x, n) => Tree(e, x, 0, 52 + (n % 4 * 9), n % 5 == 0 ? Vg.Col(240, 172, 190) : Vg.Col(116, 184, 104), Vg.Col(146, 104, 78)));
        }
        else
        {
            Row(c, s * 0.2f, 300, 60, 8, 216, 0.75f, (e, x, n) => Windmill(e, x, 0, n));
        }

        // Campo del medio.
        if (flowers)
        {
            ReadOnlySpan<uint> beds = [Vg.Col(188, 164, 236), Vg.Col(168, 132, 224), Vg.Col(214, 178, 244), Vg.Col(154, 116, 214), Vg.Col(196, 150, 238)];
            for (var i = 0; i < 5; i++)
            {
                var y = 219 + (i * 8.6f) + (i * i * 0.4f);
                var k = 0.3f + (i * 0.08f);
                var bed = beds[i];
                var r = 1.7f + (i * 0.55f);
                Strip(c, x => y + (1.6f * MathF.Sin(((x + (s * k)) * 0.03f) + i)), 262, Vg.Darken(grass, 0.14f + (i % 2 * 0.06f)));
                Row(c, s * k, r * 3.1f, 6, 70 + i, y, 1, (e, x, n) =>
                {
                    var by = (Rnd(n, 71) * 2.4f) + (MathF.Sin((c.T * 1.4f) + (n * 0.7f)) * 0.5f);
                    e.Vg.Circle(x, by, r, Vg.Darken(bed, 0.14f));
                    e.Vg.Circle(x - (r * 0.2f), by - (r * 0.3f), r * 0.72f, bed);
                });
            }
        }
        else
        {
            Ridge(c, s * 0.38f, 234, 262, 4, 0.02f, 2.2f, Vg.Mix(grass, far, 0.24f), 2);
        }

        if (gold)
        {
            Row(c, s * 0.5f, 7, 8, 11, 262, 1, (e, x, n) =>
            {
                var h = 15 + (Rnd(n, 12) * 8);
                var sway = MathF.Sin((c.T * 1.5f) + (n * 0.4f)) * 2;
                var wheat = n % 2 == 0 ? Vg.Col(240, 204, 104) : Vg.Col(222, 176, 82);
                e.Vg.Curve(x, 2, x, -h * 0.6f, x + sway, -h, Vg.Darken(wheat, 0.2f), 1.3f);
                for (var i = 0; i < 3; i++)
                    e.Vg.Ellipse(x + (sway * (1 - (i * 0.1f))) + (i % 2 == 0 ? 1.2f : -1.2f), -h + (i * 2.8f), 1.4f, 2.4f, wheat);
            });
            Row(c, s * 0.5f, 240, 60, 13, 258, 1, (e, x, n) => HayBale(e, x, 0, 1));
        }
        else
        {
            Row(c, s * 0.5f, 270, 70, 14, 256, 1, (e, x, n) =>
            {
                if (n % 3 == 1)
                    Fence(e, x - 42, x + 42, 2);
                else
                    Tree(e, x, 2, 84 + (n % 3 * 8), flowers ? Vg.Col(244, 178, 206) : Vg.Col(112, 184, 96), Vg.Col(142, 100, 76));
            });
            if (!flowers)
                Row(c, s * 0.5f, 135, 60, 15, 259, 1, (e, x, n) => Bush(e, x, 0, 9 + (n % 3 * 2), Vg.Col(104, 176, 98), n % 2 == 0 ? Vg.Col(255, 246, 240) : Vg.Col(250, 164, 190)));
            else
                Row(c, s * 0.5f, 8, 8, 18, 262, 1, LavenderSpike);
        }

        Trail(c, s, grass, gold ? Vg.Col(226, 184, 124) : Vg.Col(222, 192, 138), Way.Dirt);
        Row(c, s, flowers ? 15 : 27, 12, 16, 0, 1, (e, x, n) =>
        {
            var front = n % 3 == 0;
            var y = front ? 317 + (Rnd(n, 17) * 8) : 267 + (Rnd(n, 17) * 13);
            var col = (n % 4) switch { 0 => Vg.Col(255, 236, 120), 1 => Vg.Col(255, 162, 198), 2 => Vg.Col(255, 255, 255), _ => Vg.Col(196, 164, 250) };
            Bloom(e, x, y, front ? 2.7f : 2, gold ? (n % 2 == 0 ? Vg.Col(236, 92, 80) : Vg.Col(255, 246, 226)) : col);
        });
        if (c.Day > 0.4f)
        {
            Butterfly(c, c.W * 0.24f, 206, Vg.Col(255, 186, 92), 0);
            Butterfly(c, c.W * 0.62f, 190, flowers ? Vg.Col(196, 160, 250) : Vg.Col(140, 200, 250), 4);
        }
        else
        {
            Fireflies(c, 10, 200, 280, Vg.Col(240, 255, 150));
        }
    }

    /// <summary>Una espiga de lavanda.</summary>
    private static void LavenderSpike(Ctx c, float x, int n)
    {
        var h = 16 + (Rnd(n, 12) * 11);
        var sway = MathF.Sin((c.T * 1.4f) + (n * 0.4f)) * 1.8f;
        c.Vg.Curve(x, 2, x, -h * 0.5f, x + sway, -h, n % 2 == 0 ? Vg.Col(98, 150, 92) : Vg.Col(122, 172, 104), 1.4f);
        for (var i = 0; i < 4; i++)
            c.Vg.Ellipse(x + sway + (i % 2 == 0 ? -0.8f : 0.8f), -h + 7 - (i * 3), 3 - (i * 0.4f), 2.4f, i % 2 == 0 ? Vg.Col(140, 102, 206) : Vg.Col(178, 140, 234));
    }

    private static void Windmill(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        var wall = Vg.Col(252, 240, 220);
        v.Ellipse(2, 1, 22, 3.4f, Vg.Col(60, 60, 40, 60));
        v.Fan(new Vector2(0, -26), new Vector2[] { new(-14, 0), new(-9, -52), new(9, -52), new(14, 0) }, wall, Ink(wall), 1.4f);
        v.Poly(new Vector2[] { new(5, 0), new(4, -52), new(8.4f, -52), new(13.2f, 0) }, Vg.Darken(wall, 0.12f));
        Roof(v, 0, -51, 12, 1.4f, 15, seed % 2 == 0 ? Vg.Col(222, 110, 92) : Vg.Col(112, 142, 206));
        Pane(c, v, 0, -30, 7, 9, Vg.Col(176, 126, 92), true, false);
        Doorway(c, v, 0, 0, 9, 14, Vg.Col(176, 116, 82), Vg.Col(126, 84, 66));
        for (var i = 0; i < 4; i++)
        {
            var e = v.At(new Vector2(0, -52), (c.T * 0.5f) + seed + (i * MathF.PI / 2));
            e.Line(0, 0, 0, -34, Vg.Col(126, 84, 66), 2);
            e.Poly(new Vector2[] { new(0.6f, -9), new(8, -9), new(8, -33), new(0.6f, -33) }, Vg.Col(255, 250, 238), Vg.Col(150, 112, 90), 1);
            for (var k = 1; k < 4; k++)
                e.Line(0.6f, -9 - (k * 6), 8, -9 - (k * 6), Vg.Col(206, 172, 142), 0.9f);
        }

        Craft.Knob(v, 0, -52, 3);
    }

    private static void HayBale(Ctx c, float x, float y, float k)
    {
        var v = Stand(c, x, y, k);
        var hay = Vg.Col(236, 196, 102);
        var line = Ink(hay);
        v.Ellipse(2, 1, 22, 3.4f, Vg.Col(90, 70, 30, 80));
        Craft.Round(v, -6, -26, 20, 0, 8, Vg.Darken(hay, 0.12f), line, 1.4f);
        for (var i = 0; i < 4; i++)
            v.Line(4, -23 + (i * 6), 17, -23 + (i * 6), Vg.WithAlpha(Vg.Darken(hay, 0.34f), 0.6f), 1);
        v.Ellipse(-6, -13, 12, 13, hay, line, 1.4f);
        for (var i = 0; i < 3; i++)
            v.Arc(-6, -13, 9 - (i * 3), 10 - (i * 3.2f), i, i + 5, Vg.Darken(hay, 0.24f), 1.1f);
        v.Line(8, -25.4f, 8, -0.6f, Vg.Col(206, 92, 84), 1.8f);
    }

    // ---------------- Bosque, bosque profundo y bosque de setas ----------------

    private static void TripForest(Ctx c, string place, float s)
    {
        var deep = place == "deepwood";
        var shrooms = place == "mushwood";
        var leaf = deep ? Vg.Col(64, 120, 92) : shrooms ? Vg.Col(122, 122, 176) : Vg.Col(104, 172, 90);
        var ground = deep ? Vg.Col(76, 124, 86) : shrooms ? Vg.Col(128, 142, 156) : Vg.Col(126, 184, 98);
        var mist = deep ? Vg.Col(104, 146, 146) : shrooms ? Vg.Col(206, 184, 224) : Vg.Col(200, 230, 206);
        Sky(c, deep ? Vg.Col(76, 122, 134) : shrooms ? Vg.Col(140, 130, 204) : Vg.Col(120, 192, 232), mist, 240, deep ? 0.5f : 0);

        // Tres filas de árboles, cada vez menos envueltas en bruma.
        for (var i = 0; i < 2; i++)
        {
            var tone = Vg.Mix(leaf, mist, 0.66f - (i * 0.24f));
            var y = 206 + (i * 14f);
            Row(c, s * (0.08f + (i * 0.08f)), 25 + (i * 10), 40, 20 + i, y + 8, 1, (e, x, n) =>
            {
                if (shrooms)
                    PaleCap(e, x, 44 + (n % 5 * 13), 15 + (n % 4 * 4), tone);
                else if (deep || n % 3 == 0)
                    FirTree(e, x, 0, 76 + (n % 5 * 14), tone, false, false);
                else
                    PaleTree(e, x, 60 + (n % 5 * 11), 19 + (n % 3 * 4), tone);
            });
            Ridge(c, s * (0.08f + (i * 0.08f)), y, 262, 4, 0.02f, i * 2, tone, 0.1f);
        }

        Ridge(c, s * 0.3f, 236, 262, 4, 0.022f, 1, Vg.Mix(ground, mist, 0.2f), 2);
        if (shrooms)
        {
            Row(c, s * 0.3f, 84, 60, 23, 244, 0.72f, (e, x, n) => Toadstool(e, x, 0, 54 + (n % 4 * 12), 27 + (n % 3 * 5), Vg.Hsv(0.52f + (n * 0.13f % 0.45f), 0.42f, 0.86f), 4));
            Row(c, s * 0.52f, 176, 90, 24, 260, 1, (e, x, n) =>
            {
                Toadstool(e, x, 0, 96 + (n % 4 * 16), 46 + (n % 3 * 7), Vg.Hsv(0.6f + (n * 0.19f % 0.42f), 0.5f, 0.9f), 4);
                Toadstool(e, x + 30, 2, 30, 15, Vg.Col(120, 214, 220), 3);
                Toadstool(e, x + 48, 3, 18, 9, Vg.Col(120, 214, 220), 2);
                Fern(e, x - 34, 2);
            });
        }
        else if (deep)
        {
            Row(c, s * 0.3f, 96, 60, 23, 246, 0.8f, (e, x, n) => Tree(e, x, 0, 128, Vg.Mix(leaf, mist, 0.16f), Vg.Col(98, 84, 82)));
            Row(c, s * 0.52f, 205, 90, 24, 262, 1, (e, x, n) => Giant(e, x, 0, 19 + (n % 3 * 5), (n * 2) + 1));
            Row(c, s * 0.52f, 205, 90, 25, 262, 1, (e, x, n) =>
            {
                Fern(e, x + 66, 1);
                Peeper(e, x + 92, -26 - (n % 3 * 9), n);
            }, 0.2f);
            Row(c, s * 0.52f, 44, 60, 26, -12, 1, (e, x, n) => Foliage(e.Vg, x, 0, 38 + (n % 3 * 5), Vg.Darken(leaf, n % 2 == 0 ? 0.2f : 0.08f), n, c.T));
            Row(c, s * 0.52f, 88, 30, 27, 14, 1, (e, x, n) => Vine(e, x, 0, 30 + (n % 4 * 12), (n * 2) + 1));
        }
        else
        {
            Row(c, s * 0.3f, 88, 60, 23, 244, 0.66f, (e, x, n) => Tree(e, x, 0, 108 + (n % 3 * 12), Vg.Mix(n % 4 == 0 ? Vg.Col(150, 190, 90) : leaf, mist, 0.14f), Vg.Col(150, 116, 92)));
            Shafts(c, 4);
            Row(c, s * 0.52f, 196, 100, 24, 260, 1, (e, x, n) =>
            {
                Oak(e, x, 0, 98 + (n % 3 * 8), 16, Vg.Col(140, 102, 76), n % 4 == 2 ? Vg.Col(142, 184, 82) : leaf, n);
                Fern(e, x + 48, 1);
            });
            Row(c, s * 0.52f, 260, 60, 25, 260, 1, (e, x, n) =>
            {
                if (n % 2 == 0)
                    FallenLog(e, x, 0);
                else
                    Mushrooms(e, x, 0);
            });
        }

        Trail(c, s, ground, deep ? Vg.Col(140, 116, 94) : shrooms ? Vg.Col(172, 150, 168) : Vg.Col(190, 152, 108), Way.Dirt);
        Row(c, s, 88, 40, 28, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 280 : 326;
            if (shrooms || n % 3 == 0)
                Toadstool(e, x, y, 13, 7.4f, shrooms ? Vg.Hsv(0.5f + (n * 0.17f % 0.45f), 0.46f, 0.94f) : Vg.Col(224, 84, 78), shrooms ? 3 : 1);
            else if (n % 3 == 1)
                Bloom(e, x, y - 6, 2.4f, Vg.Col(255, 250, 244));
            else
                Acorn(e, x, y - 2, 0.7f);
        });
        if (deep || c.Night > 0.5f)
            Fireflies(c, 12, 170, 285, Vg.Col(226, 255, 140));
        if (shrooms)
        {
            // Esporas de luz que suben.
            for (var i = 0; i < 18; i++)
            {
                var k = ((c.T * (0.05f + (Rnd(i, 81) * 0.05f))) + Rnd(i, 82)) % 1;
                c.Light((Rnd(i, 83) * c.W) + (MathF.Sin((c.T * 0.7f) + i) * 12), 290 - (k * 210), 1.6f, i % 2 == 0 ? Vg.Col(150, 230, 250) : Vg.Col(240, 180, 250));
                c.Vg.Circle((Rnd(i, 83) * c.W) + (MathF.Sin((c.T * 0.7f) + i) * 12), 290 - (k * 210), 1.5f, Vg.Col(240, 244, 255, (int)(230 * MathF.Sin(k * MathF.PI))));
            }
        }
    }

    /// <summary>Árbol lejano, solo la silueta con un poco de luz.</summary>
    private static void PaleTree(Ctx c, float x, float h, float r, uint col)
    {
        if (Vg.Fine)
        {
            DistantTree(c, x, 0, h, r * 1.08f, col, (int)(h * 7) + (int)(r * 3));
            return;
        }

        var v = Stand(c, x, 0);
        v.Rect(-r * 0.14f, -h, r * 0.14f, 0, Vg.Darken(col, 0.14f));
        v.Circle(-r * 0.56f, -h + (r * 0.24f), r * 0.66f, Vg.Darken(col, 0.06f));
        v.Circle(r * 0.58f, -h + (r * 0.2f), r * 0.68f, Vg.Darken(col, 0.06f));
        v.Circle(0, -h - (r * 0.3f), r * 0.86f, col);
        v.Circle(-r * 0.24f, -h - (r * 0.56f), r * 0.42f, Vg.WithAlpha(Vg.Lighten(col, 0.3f), 0.6f));
    }

    private static void PaleCap(Ctx c, float x, float h, float r, uint col)
    {
        var v = Stand(c, x, 0);
        v.Poly(new Vector2[] { new(-r * 0.22f, 0), new(-r * 0.15f, -h), new(r * 0.15f, -h), new(r * 0.24f, 0) }, Vg.Lighten(col, 0.3f));
        v.Fan(new Vector2(0, -h), new Vector2[] { new(-r, -h), new(-r * 0.84f, -h - (r * 0.44f)), new(-r * 0.4f, -h - (r * 0.76f)), new(r * 0.1f, -h - (r * 0.84f)), new(r * 0.6f, -h - (r * 0.66f)), new(r * 0.92f, -h - (r * 0.34f)), new(r, -h), new(0, -h + (r * 0.12f)) }, col, Vg.Darken(col, 0.12f), 1);
        v.Ellipse(-r * 0.36f, -h - (r * 0.4f), r * 0.16f, r * 0.12f, Vg.Lighten(col, 0.4f));
        v.Ellipse(r * 0.3f, -h - (r * 0.36f), r * 0.12f, r * 0.1f, Vg.Lighten(col, 0.4f));
    }

    /// <summary>Un par de ojillos curiosos que parpadean en la oscuridad.</summary>
    private static void Peeper(Ctx c, float x, float y, int seed)
    {
        var k = ((c.T * 0.23f) + (seed * 0.37f)) % 1;
        if (k > 0.6f)
            return;
        var open = k is > 0.28f and < 0.31f ? 0.1f : MathF.Min(1, MathF.Min(k, 0.6f - k) * 14);
        foreach (var s in new[] { -1, 1 })
        {
            c.Vg.Ellipse(x + (s * 5), y, 3.6f, 4 * open, Vg.Col(255, 236, 130), Vg.Col(60, 70, 60), 1);
            c.Vg.Ellipse(x + (s * 5) + 0.6f, y, 1.1f, 2.8f * open, Vg.Col(40, 40, 40));
        }
    }

    // ---------------- Costa, arrecife e isla ----------------

    private static void TripCoast(Ctx c, string place, float s)
    {
        var reef = place == "reef";
        var isle = place == "isle";
        var sea = reef ? Vg.Col(52, 186, 196) : isle ? Vg.Col(92, 142, 200) : Vg.Col(60, 152, 212);
        var sand = reef ? Vg.Col(244, 232, 200) : isle ? Vg.Col(248, 214, 172) : Vg.Col(248, 226, 172);
        Sky(c, isle ? Vg.Col(142, 158, 232) : Vg.Col(104, 184, 244), isle ? Vg.Col(255, 208, 186) : Vg.Col(222, 242, 250), 170);
        Clouds(c, 28, isle ? Vg.Col(255, 226, 214, 235) : Vg.Col(255, 255, 255, 235));
        Row(c, s * 0.03f, 250, 70, 30, 170, 1, (e, x, n) =>
        {
            var col = Vg.Mix(Vg.Col(120, 176, 140), isle ? Vg.Col(230, 186, 200) : Vg.Col(190, 222, 244), 0.45f);
            var r = 34 + (n % 4 * 9);
            e.Vg.Fan(new Vector2(x, 0), new Vector2[] { new(x - r, 0), new(x - (r * 0.62f), -9), new(x - (r * 0.14f), -19 - (n % 3 * 4)), new(x + (r * 0.3f), -13), new(x + (r * 0.66f), -8), new(x + r, 0) }, col, Vg.Lighten(col, 0.3f), 1.2f);
            e.Vg.Tri(x + (r * 0.1f), -16, x + (r * 0.3f), -13, x + (r * 0.5f), 0, Vg.Darken(col, 0.1f));
        });
        Sea(c, 170, 232, sea);
        Row(c, (s * 0.08f) + (c.T * 1.5f), 330, 60, 31, 192, 0.8f, (e, x, n) => Sail(e, x, MathF.Sin(c.T * 1.1f) * 1.2f, 1));
        if (isle)
            Row(c, s * 0.12f, 620, 80, 32, 206, 0.8f, (e, x, n) =>
            {
                Rocks(e, x, 2, 34);
                Lighthouse(e, x, 0, 1);
            });
        Gulls(c);
        Surf(c, 230, Vg.Darken(sand, 0.16f));
        Strip(c, x => 236 + (2 * MathF.Sin(((x + (s * 0.5f)) * 0.03f) + 1)), 262, Vg.Lighten(sand, 0.08f), Vg.Lighten(sand, 0.4f), 1.6f);
        if (reef)
        {
            // Pozas con coral y un arco de roca.
            Row(c, s * 0.3f, 360, 90, 33, 238, 1, (e, x, n) => SeaArch(e, x, 0, n));
            Row(c, s * 0.55f, 150, 70, 34, 256, 1, (e, x, n) =>
            {
                e.Vg.Ellipse(x, 0, 48, 7, Vg.Darken(sand, 0.24f));
                e.Vg.Ellipse(x, 0.6f, 45, 5.6f, Vg.Col(74, 196, 206));
                e.Vg.Ellipse(x - 12, -0.8f, 20, 1.6f, Vg.Col(210, 250, 250, 170));
                Coral(e, x - 24, 0, 1, Vg.Col(248, 122, 126), n);
                Coral(e, x + 6, -2, 1.3f, n % 2 == 0 ? Vg.Col(250, 178, 96) : Vg.Col(190, 142, 236), n + 3);
                Coral(e, x + 30, 0, 0.9f, Vg.Col(250, 156, 196), n + 7);
                Orb(e.Vg, x - 44, -2, 9, 6.4f, Vg.Col(150, 160, 168), 1.2f);
                Orb(e.Vg, x + 46, -1, 8, 5.6f, Vg.Col(164, 172, 176), 1.2f);
            });
        }
        else
        {
            Row(c, s * 0.55f, isle ? 150 : 185, 90, 34, 256, 1, (e, x, n) =>
            {
                GreatPalm(e, x, 2, 112 + (n % 3 * 14), n % 2 == 0 ? 1 : -1);
                Tuft(e, x - 9, 4, 1, Vg.Col(132, 176, 92), n);
                Tuft(e, x + 10, 4, 0.9f, Vg.Col(112, 160, 84), n + 2);
            });
            Row(c, s * 0.55f, 430, 70, 35, 260, 0.9f, (e, x, n) =>
            {
                if (isle)
                    Canoe(e, x, -6);
                else if (n % 2 == 0)
                    Umbrella(e, x, 0);
                else
                    SandCastle(e, x, 0);
            });
        }

        Trail(c, s, sand, Vg.Darken(sand, 0.1f), Way.Sand);
        Row(c, s, 62, 20, 36, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 276 : 321;
            if (n % 3 == 0)
                Starfish(e, x, y, n % 2 == 0 ? Vg.Col(248, 144, 110) : Vg.Col(244, 120, 150));
            else if (n % 3 == 1)
                Shell(e, x, y);
            else
                e.Vg.Ellipse(x, y, 4.4f, 2.6f, Vg.Col(196, 184, 170), Vg.Col(140, 126, 118), 1);
        });
    }

    private static void SeaArch(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        var rock = Vg.Col(166, 160, 172);
        var line = Ink(rock);
        if (seed % 2 == 0)
            v.Scale *= 0.85f;
        v.Fan(new Vector2(-40, -34), new Vector2[] { new(-62, 2), new(-57, -36), new(-42, -62), new(-22, -56), new(-24, -44), new(-34, -30), new(-34, 2) }, rock, line, 1.5f);
        v.Fan(new Vector2(30, -42), new Vector2[] { new(-32, -60), new(-6, -74), new(26, -70), new(48, -46), new(58, 2), new(26, 2), new(24, -28), new(12, -46), new(-8, -52), new(-26, -46) }, rock, line, 1.5f);
        v.Fan(new Vector2(42, -30), new Vector2[] { new(27, -67), new(47, -45), new(56, 1), new(42, 1), new(38, -34) }, Vg.Darken(rock, 0.16f));
        v.Fan(new Vector2(-10, -69), new Vector2[] { new(-44, -60), new(-26, -70), new(-4, -78), new(24, -75), new(38, -62), new(20, -66), new(-6, -67), new(-28, -60) }, Vg.Col(134, 190, 122), Ink(Vg.Col(134, 190, 122)), 1.2f);
        v.Curve(-52, -30, -48, -14, -52, -2, Vg.WithAlpha(Vg.Darken(rock, 0.4f), 0.6f), 1.3f);
        v.Curve(30, -56, 34, -40, 32, -24, Vg.WithAlpha(Vg.Darken(rock, 0.4f), 0.6f), 1.3f);
        for (var i = 0; i < 5; i++)
            v.Ellipse(-54 + (i * 26), 2, 11, 2.4f, Vg.Col(255, 255, 255, 200));
    }

    private static void Coral(Ctx c, float x, float y, float k, uint col, int seed)
    {
        var v = Stand(c, x, y, k);
        var line = Ink(col);
        if (seed % 3 == 0)
        {
            // Coral cerebro.
            Orb(v, 0, -6, 10, 8, col, 1.2f);
            for (var i = -1; i <= 1; i++)
                v.Curve(-7, -6 + (i * 3.4f), i * 3, -9 + (i * 3), 7, -6 + (i * 3.4f), Vg.Darken(col, 0.24f), 1.2f);
            return;
        }

        for (var pass = 0; pass < 2; pass++)
        {
            var tone = pass == 0 ? line : col;
            var w = pass == 0 ? 5.6f : 3.6f;
            for (var i = -2; i <= 2; i++)
            {
                var h = 20 - (MathF.Abs(i) * 3.4f) + (seed % 2 * 3);
                v.Curve(i * 1.6f, 0, i * 3.4f, -h * 0.5f, i * 5.6f, -h, tone, w);
                v.Circle(i * 5.6f, -h, w * 0.56f, tone);
                if (i != 0)
                {
                    v.Curve(i * 3.6f, -h * 0.5f, i * 5.4f, -h * 0.5f, i * 7.4f, -h * 0.72f, tone, w * 0.8f);
                    v.Circle(i * 7.4f, -h * 0.72f, w * 0.46f, tone);
                }
            }
        }

        for (var i = -2; i <= 2; i++)
            v.Circle((i * 5.6f) - 0.6f, -20 + (MathF.Abs(i) * 3.4f) - (seed % 2 * 3) - 0.6f, 0.9f, Vg.Lighten(col, 0.6f));
    }

    private static void SandCastle(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var sand = Vg.Col(238, 204, 142);
        var line = Ink(sand);
        v.Ellipse(0, 1, 34, 5, Vg.Darken(sand, 0.14f));
        Craft.Block(v, -20, -16, 20, 0, 1.4f, sand, 1.3f, false);
        foreach (var (px, h) in new[] { (-20f, 27f), (20f, 27f), (0f, 36f) })
        {
            Craft.Block(v, px - 7, -h, px + 7, 0, 1.4f, Vg.Lighten(sand, 0.1f), 1.3f, false);
            for (var i = -1; i <= 1; i++)
                Craft.Round(v, px + (i * 5) - 1.8f, -h - 4, px + (i * 5) + 1.8f, -h + 1, 0.6f, Vg.Lighten(sand, 0.1f), line, 1);
        }

        v.Ellipse(0, -4, 4.4f, 6.4f, Vg.Darken(sand, 0.4f), line, 1);
        v.Rect(-4.4f, -4, 4.4f, 0, Vg.Darken(sand, 0.4f));
        v.Line(0, -36, 0, -50, line, 1.3f);
        v.Tri(0, -50, 0, -43, 10 + (MathF.Sin(c.T * 3) * 1.4f), -46.5f, Vg.Col(240, 96, 104), line, 1);
    }

    // ---------------- Cueva, mina y cueva de cristal ----------------

    private static void TripCave(Ctx c, string place, float s)
    {
        var mine = place == "mine";
        var gems = place == "crystalcave";
        var rock = mine ? Vg.Col(124, 92, 78) : gems ? Vg.Col(88, 88, 148) : Vg.Col(102, 86, 118);
        c.Grad(0, 150, Vg.Darken(rock, 0.62f), Vg.Darken(rock, 0.4f));
        c.Grad(150, 262, Vg.Darken(rock, 0.4f), Vg.Darken(rock, 0.24f));
        Row(c, s * 0.12f, 34, 60, 40, 0, 1, (e, x, n) =>
        {
            var y = 30 + (Rnd(n, 41) * 190);
            var r = 20 + (Rnd(n, 42) * 26);
            e.Vg.Fan(new Vector2(x, y), new Vector2[] { new(x - r, y + 4), new(x - (r * 0.5f), y - (r * 0.6f)), new(x + (r * 0.4f), y - (r * 0.7f)), new(x + r, y), new(x + (r * 0.4f), y + (r * 0.6f)), new(x - (r * 0.5f), y + (r * 0.55f)) }, Vg.WithAlpha(n % 2 == 0 ? Vg.Lighten(rock, 0.1f) : Vg.Darken(rock, 0.5f), 0.2f));
        });

        // Columnas de roca al fondo y techo con estalactitas.
        Row(c, s * 0.2f, 118, 60, 43, 240, 1, (e, x, n) =>
        {
            var w = 13 + (n % 4 * 5);
            var tone = Vg.Darken(rock, 0.3f);
            e.Vg.Fan(new Vector2(x, -120), new Vector2[] { new(x - (w * 2), 0), new(x - (w * 0.9f), -46), new(x - (w * 0.7f), -130), new(x - (w * 1.2f), -190), new(x - (w * 2.2f), -242), new(x + (w * 2.4f), -242), new(x + (w * 1.1f), -186), new(x + (w * 0.7f), -120), new(x + w, -42), new(x + (w * 2.1f), 0) }, tone, Vg.Darken(rock, 0.5f), 1.4f);
            e.Vg.Curve(x - (w * 0.5f), -190, x - (w * 0.2f), -110, x - (w * 0.7f), -30, Vg.WithAlpha(Vg.Lighten(rock, 0.2f), 0.45f), 2);
            for (var i = 0; i < 3; i++)
                e.Vg.Curve(x - w, -60 - (i * 40), x, -55 - (i * 40), x + w, -62 - (i * 40), Vg.WithAlpha(Vg.Darken(rock, 0.55f), 0.6f), 1.4f);
        });
        Ridge(c, s * 0.3f, 230, 262, 5, 0.03f, 1, Vg.Darken(rock, 0.2f), 1.4f);
        Strip(c, x => 14 + (6 * MathF.Sin((x + (s * 0.45f)) * 0.03f)), -2, Vg.Darken(rock, 0.34f), Vg.Darken(rock, 0.55f), 2);
        Row(c, s * 0.45f, 82, 40, 44, 6, 1, (e, x, n) => Stalactite(e, x, 34 + (n % 5 * 11), Vg.Darken(rock, 0.18f)));

        if (mine)
        {
            Row(c, s * 0.6f, 190, 90, 45, 262, 1, (e, x, n) => MineFrame(e, x, 0, n), 0);
            Row(c, s * 0.6f, 190, 60, 46, 262, 1, (e, x, n) =>
            {
                if (n % 2 == 0)
                    OrePile(e, x + 95, 0, n);
                else
                    MineCart(e, x + 95, -2, n);
            }, 0.1f);
        }
        else
        {
            Row(c, s * 0.42f, gems ? 58 : 128, 40, 45, 246, 1, (e, x, n) => Crystal(e, x, 0, (gems ? 36 : 20) + (n % 4 * 8), gems ? 0.5f + (n * 0.09f % 0.36f) : 0.5f + (n % 3 * 0.12f), n));
            Row(c, s * 0.62f, gems ? 170 : 205, 70, 46, 262, 1, (e, x, n) =>
            {
                Orb(e.Vg, x - 20, -5, 17, 12, Vg.Lighten(rock, 0.04f), 1.4f);
                if (gems)
                {
                    for (var i = 0; i < 5; i++)
                        Shard(e, x - 14 + (i * 9), 1, 40 + (i % 2 * 26) + (n % 3 * 8), Vg.Hsv(0.52f + ((n + i) * 0.06f % 0.32f), 0.42f, 0.98f), (i - 2) * 0.26f);
                    e.Light(x + 4, -44, 6, Vg.Col(150, 200, 255));
                }
                else
                {
                    Crystal(e, x, 0, 44 + (n % 3 * 8), n % 2 == 0 ? 0.53f : 0.74f, n);
                    Toadstool(e, x + 30, 1, 17, 9, Vg.Col(120, 206, 220), 3);
                    e.Light(x + 30, -14, 3, Vg.Col(140, 220, 250));
                }
            });
            if (!gems)
                Row(c, s * 0.62f, 205, 40, 47, 262, 1, (e, x, n) => WallTorch(e, x + 100, -62), 0);
        }

        Trail(c, s, Vg.Darken(rock, gems ? 0.02f : 0.06f), Vg.Lighten(rock, 0.16f), Way.Rock);
        if (mine)
            Rails(c, s);
        Row(c, s, 74, 30, 48, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 279 : 325;
            if (gems || n % 4 == 0)
                Crystal(e, x, y, 11 + (n % 3 * 4), 0.52f + (n * 0.11f % 0.34f), n);
            else
                Orb(e.Vg, x, y - 2, 6 + (n % 3 * 2), 4 + (n % 3), Vg.Lighten(rock, 0.1f), 1.1f);
        });
        if (gems)
            Sparkles(c, 22, 30, 270, Vg.Col(226, 240, 255));
        else
            Motes(c, Vg.Col(255, 226, 180));
    }

    private static void WallTorch(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        Craft.Round(v, -5, -2, 5, 8, 1.6f, Vg.Col(112, 110, 128), Craft.L, 1.3f);
        v.Poly(new Vector2[] { new(-2.6f, 16), new(-4, -10), new(4, -10), new(2.6f, 16) }, Craft.Oak, Craft.L, 1.3f);
        Craft.Round(v, -6, -13, 6, -8, 1.4f, Vg.Col(128, 126, 146), Craft.L, 1.2f);
        Craft.Flame(v, 0, -11, 9, 22, c.T, x);
        c.Light(x, y - 20, 9, Vg.Col(255, 166, 80));
    }

    private static void MineFrame(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        var wood = Vg.Col(172, 122, 82);
        foreach (var side in new[] { -1, 1 })
        {
            Craft.Wood(v, (side * 58) - 7, -186, (side * 58) + 7, 2, wood, 1.4f, true);
            v.Line(side * 52, -146, side * 28, -178, Ink(wood), 8);
            v.Line(side * 52, -146, side * 28, -178, Vg.Darken(wood, 0.08f), 5.4f);
            for (var i = 0; i < 2; i++)
                v.Circle(side * 58, -176 + (i * 8), 1.5f, Vg.Col(90, 80, 86));
        }

        Craft.Wood(v, -76, -196, 76, -180, Vg.Lighten(wood, 0.06f));
        var sway = v.At(new Vector2(seed % 2 == 0 ? -14 : 16, -180), MathF.Sin((c.T * 0.9f) + seed) * 0.09f);
        sway.Line(0, 0, 0, 20, Craft.L, 1.6f);
        Craft.Round(sway, -7, 20, 7, 24, 1, Vg.Col(120, 118, 136), Craft.L, 1.2f);
        Craft.Round(sway, -6, 24, 6, 38, 2, Vg.Col(255, 214, 130), Craft.L, 1.3f);
        Craft.Flame(sway, 0, 36, 5, 9, c.T, seed);
        sway.Line(-3, 24, -3, 38, Craft.L, 0.9f);
        sway.Line(3, 24, 3, 38, Craft.L, 0.9f);
        Craft.Round(sway, -7, 37, 7, 41, 1, Vg.Col(120, 118, 136), Craft.L, 1.2f);
        var lamp = sway.P(0, 30);
        AddLight(lamp, 10 * c.S, Vg.Col(255, 186, 100));
    }

    private static void OrePile(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        var rock = Vg.Col(140, 112, 104);
        var ore = (seed % 3) switch { 0 => Vg.Col(255, 206, 96), 1 => Vg.Col(240, 146, 96), _ => Vg.Col(170, 214, 240) };
        foreach (var (px, py, r) in new[] { (-20f, -6f, 13f), (18f, -7f, 14f), (-2f, -14f, 15f), (4f, -4f, 11f) })
        {
            Orb(v, px, py, r, r * 0.8f, rock, 1.3f);
            for (var i = 0; i < 3; i++)
                Gem(v.At(new Vector2(px - 5 + (i * 5), py + 1 - (i % 2 * 5)), (i - 1) * 0.3f), 1.9f, 5.4f, ore);
        }

        // Un pico apoyado.
        v.Line(26, 0, 42, -34, Craft.L, 5);
        v.Line(26, 0, 42, -34, Craft.Oak, 3);
        v.Curve(30, -40, 44, -42, 54, -28, Craft.L, 5.4f);
        v.Curve(30, -40, 44, -42, 54, -28, Vg.Col(176, 184, 204), 3.2f);
        for (var i = 0; i < 2; i++)
        {
            var tw = MathF.Max(0, MathF.Sin((c.T * 2) + (i * 2.4f) + seed));
            v.Star(-10 + (i * 22), -18, tw * 5, Vg.Col(255, 255, 230, (int)(230 * tw)), 0.3f);
        }
    }

    private static void MineCart(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        var iron = Vg.Col(140, 142, 164);
        v.Ellipse(0, 3, 32, 4, Vg.Col(20, 14, 20, 110));
        for (var i = 0; i < 7; i++)
            Orb(v, -18 + (i * 6), -30 - (i % 2 * 5) - (i == 3 ? 5 : 0), 6.4f, 5.6f, seed % 4 == 1 ? Vg.Col(255, 206, 100) : Vg.Col(150, 210, 240), 1.1f);
        v.Poly(new Vector2[] { new(-28, -30), new(28, -30), new(21, -6), new(-21, -6) }, iron, Craft.L, 1.6f);
        v.Poly(new Vector2[] { new(12, -29), new(27, -29), new(20, -7), new(9, -7) }, Vg.Darken(iron, 0.18f));
        Craft.Round(v, -31, -33, 31, -27, 1.6f, Vg.Lighten(iron, 0.2f), Craft.L, 1.3f);
        for (var i = 0; i < 4; i++)
            v.Circle(-18 + (i * 12), -10, 1.3f, Vg.Darken(iron, 0.4f));
        foreach (var k in new[] { -13, 13 })
        {
            v.Circle(k, -2, 6, Vg.Col(98, 92, 108), Craft.L, 1.4f);
            v.Circle(k, -2, 2, Vg.Col(196, 196, 214));
        }
    }

    /// <summary>Raíles de la mina por el camino.</summary>
    private static void Rails(Ctx c, float s)
    {
        Row(c, s, 24, 20, 49, 276, 1, (e, x, n) => Craft.Wood(e.Vg, x - 5, -5, x + 5, 9, Vg.Darken(Vg.Col(150, 108, 78), Rnd(n, 50) * 0.2f), 0.8f, true, 1.1f), 0);
        foreach (var y in new[] { 273f, 281f })
        {
            c.Vg.Line(0, y, c.W, y, Craft.L, 3.6f);
            c.Vg.Line(0, y - 0.4f, c.W, y - 0.4f, Vg.Col(176, 180, 200), 1.8f);
        }
    }

    // ---------------- Ruinas, templo dorado y ciudadela ----------------

    private static void TripRuins(Ctx c, string place, float s)
    {
        var temple = place == "temple";
        var castle = place == "citadel";
        var stone = temple ? Vg.Col(240, 208, 134) : castle ? Vg.Col(132, 130, 156) : Vg.Col(214, 206, 188);
        var ground = temple ? Vg.Col(214, 184, 116) : castle ? Vg.Col(92, 100, 112) : Vg.Col(146, 176, 112);
        Sky(c, temple ? Vg.Col(112, 180, 226) : castle ? Vg.Col(98, 100, 146) : Vg.Col(140, 184, 228), temple ? Vg.Col(255, 236, 190) : castle ? Vg.Col(202, 176, 186) : Vg.Col(250, 230, 212), 236, castle ? 0.4f : 0);
        Clouds(c, 28, castle ? Vg.Col(150, 146, 176, 220) : Vg.Col(255, 252, 246, 225));
        var far = Vg.Mix(ground, castle ? Vg.Col(150, 146, 176) : Vg.Col(214, 222, 232), 0.5f);
        Ridge(c, s * 0.06f, 192, 262, 10, 0.013f, 2, far);
        if (castle)
        {
            Row(c, s * 0.12f, 300, 130, 50, 222, 1, (e, x, n) => FarKeep(e, x, 0, Vg.Mix(stone, Vg.Col(170, 156, 184), 0.4f), n));
            Ridge(c, s * 0.12f, 218, 262, 4, 0.02f, 1, Vg.Mix(ground, far, 0.4f));

            // Muralla con almenas, estandartes y antorchas.
            c.Band(172, 262, stone);
            Row(c, s * 0.5f, 30, 20, 51, 172, 1, (e, x, n) => Craft.Block(e.Vg, x - 10, -15, x + 10, 2, 1, stone, 1.4f), 0);
            c.Band(172, 178, Vg.Lighten(stone, 0.16f));
            c.Vg.Line(0, 178.6f, c.W, 178.6f, Vg.Darken(stone, 0.4f), 1.4f);
            for (var row = 0; row < 6; row++)
            {
                var y = 180 + (row * 14f);
                c.Vg.Line(0, y + 14, c.W, y + 14, Vg.WithAlpha(Vg.Darken(stone, 0.36f), 0.7f), 1.1f);
                Row(c, (s * 0.5f) + (row % 2 * 17), 34, 20, 52 + row, y, 1, (e, x, n) =>
                {
                    if (n % 4 == 0)
                        e.Vg.Rect(x + 1, 1, x + 33, 13, Vg.WithAlpha(n % 8 == 0 ? Vg.Lighten(stone, 0.2f) : Vg.Darken(stone, 0.2f), 0.5f));
                    e.Vg.Line(x, 0, x, 14, Vg.WithAlpha(Vg.Darken(stone, 0.36f), 0.7f), 1.1f);
                }, 0);
            }

            Row(c, s * 0.5f, 210, 60, 58, 262, 1, (e, x, n) => Banner(e, x, -80, n), 0);
            Row(c, s * 0.5f, 210, 60, 59, 262, 1, (e, x, n) =>
            {
                WallTorch(e, x + 105, -50);
                Pane(e, e.Vg, x + 58, -44, 13, 24, Vg.Darken(stone, 0.4f), true);
                Pane(e, e.Vg, x + 152, -44, 13, 24, Vg.Darken(stone, 0.4f), true);
            }, 0);
        }
        else
        {
            if (temple)
                Row(c, s * 0.12f, 420, 90, 50, 226, 0.92f, (e, x, n) => Ziggurat(e, x, 0, 0.8f));
            else
                Row(c, s * 0.14f, 58, 30, 50, 222, 0.8f, (e, x, n) => Ruin(e, x, 0, 34 + (n % 5 * 11), n));
            Ridge(c, s * 0.2f, 222, 262, 5, 0.02f, 1, Vg.Mix(ground, far, 0.4f), 2);
            Row(c, s * 0.32f, 120, 50, 53, 240, 0.62f, (e, x, n) =>
            {
                if (temple)
                    GreatPalm(e, x, 0, 96, n % 2 == 0 ? 1 : -1);
                else
                    Tree(e, x, 0, 78 + (n % 3 * 12), Vg.Col(134, 172, 104), Vg.Col(142, 112, 92));
            });
            Row(c, s * 0.55f, 235, 100, 54, 262, 1, (e, x, n) => OldGate(e, x, 0, stone, n, !temple));
            Row(c, s * 0.55f, 235, 60, 55, 262, 1, (e, x, n) =>
            {
                if (temple)
                    Brazier(e, x + 118, 0);
                else
                    Fallen(e, x + 116, 0, stone, n);
            }, 0.1f);
        }

        Trail(c, s, ground, castle ? Vg.Col(126, 126, 148) : stone, Way.Slabs);
        Row(c, s, 118, 30, 56, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 278 : 326;
            if (temple && n % 3 == 0)
                Pot(e, x, y, n % 2 == 0 ? Vg.Col(216, 122, 86) : Vg.Col(84, 172, 170));
            else
                Craft.Block(e.Vg.At(new Vector2(x, y), 0.12f * ((n % 3) - 1)), -8, -9, 8, 0, 1.6f, Vg.Darken(stone, 0.08f), 1.2f);
        });
        if (c.Night > 0.5f)
            Fireflies(c, castle ? 4 : 9, 190, 280, temple ? Vg.Col(255, 226, 140) : Vg.Col(214, 240, 255));
    }

    private static void OldGate(Ctx c, float x, float y, uint stone, int seed, bool ivy)
    {
        var v = Stand(c, x, y);
        var line = Ink(stone);
        var broken = seed % 3 == 1;
        v.Ellipse(0, 1, 74, 5, Vg.Col(50, 50, 50, 70));

        // Dovelas del arco (al roto le faltan unas cuantas).
        if (!broken)
        {
            for (var i = 0; i < 11; i++)
            {
                var a0 = MathF.PI + (i * MathF.PI / 11);
                var a1 = a0 + (MathF.PI / 11);
                Vector2 At(float a, float r) => new(MathF.Cos(a) * r, -104 + (MathF.Sin(a) * r * 0.86f));
                v.Poly(new[] { At(a0, 34), At(a0, 52), At(a1, 52), At(a1, 34) }, i % 2 == 0 ? stone : Vg.Darken(stone, 0.08f), line, 1.3f);
            }

            Craft.Block(v, -7, -156, 7, -134, 1.6f, Vg.Lighten(stone, 0.12f), 1.4f);
            if (ivy)
                v.Star(0, -145, 4.4f, Vg.Darken(stone, 0.26f), 0.3f);
            else
                ItemPainter.Gem(v, 0, -145, 5, Vg.Col(84, 196, 200));
        }

        foreach (var side in new[] { -1, 1 })
        {
            var top = broken && side > 0 ? -62 : -104;
            Craft.Round(v, (side * 43) - 12, top, (side * 43) + 12, 0, 1, stone, line, 1.4f);
            v.Rect((side * 43) + 5, top + 1, (side * 43) + 11, -1, Vg.Darken(stone, 0.14f));
            for (var i = 0; i < 3; i++)
                v.Line((side * 43) - 6 + (i * 5), top + 4, (side * 43) - 6 + (i * 5), -8, Vg.WithAlpha(Vg.Darken(stone, 0.34f), 0.5f), 1.2f);
            Craft.Block(v, (side * 43) - 16, -9, (side * 43) + 16, 1, 1.4f, Vg.Lighten(stone, 0.06f), 1.3f);
            if (top < -100)
            {
                Craft.Block(v, (side * 43) - 16, top - 8, (side * 43) + 16, top + 2, 1.4f, Vg.Lighten(stone, 0.1f), 1.3f);
            }
            else
            {
                v.Poly(new Vector2[] { new((side * 43) - 12, top + 1), new((side * 43) - 8, top - 8), new((side * 43) - 1, top - 3), new((side * 43) + 5, top - 12), new((side * 43) + 12, top + 1) }, stone, line, 1.3f);
            }

            if (!ivy)
            {
                // Bandas de colores del templo.
                Craft.Round(v, (side * 43) - 12.6f, -80, (side * 43) + 12.6f, -73, 0.6f, Vg.Col(72, 182, 176), line, 1);
                Craft.Round(v, (side * 43) - 12.6f, -70, (side * 43) + 12.6f, -66, 0.6f, Vg.Col(232, 112, 84), line, 1);
                continue;
            }

            for (var i = 0; i < 9; i++)
            {
                var k = i / 8f;
                var px = (side * 43) + (MathF.Sin((k * 6) + seed + side) * 11);
                var py = -5 + ((top + 8) * k);
                v.At(new Vector2(px, py), i * 1.7f).Ellipse(2.4f, 0, 4.6f, 3, i % 2 == 0 ? Vg.Col(116, 176, 98) : Vg.Col(88, 150, 84), Vg.Col(56, 104, 66), 0.8f);
            }
        }

        if (ivy && !broken)
        {
            for (var i = 0; i < 3; i++)
                Vine(Spot(c, x - 26 + (i * 24), y - 134 - (i % 2 * 12)), 0, 0, 22 + (i * 7), (seed * 2) + 1 + (i * 2));
        }
    }

    /// <summary>Columna caída, con musgo.</summary>
    private static void Fallen(Ctx c, float x, float y, uint stone, int seed)
    {
        var v = Stand(c, x, y);
        var line = Ink(stone);
        v.Ellipse(0, 1, 38, 4.4f, Vg.Col(40, 50, 40, 80));
        for (var i = 0; i < 3; i++)
        {
            var x0 = -32 + (i * 21);
            Craft.Round(v, x0, -19 + (i % 2 * 2), x0 + 19, 0, 2, Vg.Darken(stone, i * 0.04f), line, 1.3f);
            v.Line(x0 + 2, -13, x0 + 17, -13, Vg.WithAlpha(Vg.Darken(stone, 0.34f), 0.6f), 1.1f);
            v.Line(x0 + 2, -7, x0 + 17, -7, Vg.WithAlpha(Vg.Darken(stone, 0.34f), 0.6f), 1.1f);
        }

        v.Ellipse(34, -9, 7, 9.6f, Vg.Lighten(stone, 0.12f), line, 1.3f);
        v.Ellipse(34, -9, 3.6f, 5.4f, 0, Vg.Darken(stone, 0.24f), 1);
        v.Ellipse(-16, -18, 13, 3.2f, Vg.Col(120, 172, 98));
        Tuft(c, x - 34, y + 2, 1, Vg.Col(110, 160, 90), seed);
        Tuft(c, x + 40, y + 2, 1, Vg.Col(130, 178, 100), seed + 2);
    }

    /// <summary>Torreones a lo lejos.</summary>
    private static void FarKeep(Ctx c, float x, float y, uint wall, int seed)
    {
        var v = Stand(c, x, y);
        var line = Vg.Darken(wall, 0.2f);
        foreach (var (px, h, w) in new[] { (-60f, 64f, 13f), (54f, 74f, 14f), (-22f, 96f, 16f), (20f, 120f, 15f) })
        {
            v.Rect(px - w, -h, px + w, 4, wall, line, 1.1f);
            v.Rect(px + (w * 0.4f), -h + 1, px + w - 0.6f, 4, Vg.Darken(wall, 0.08f));
            v.Tri(px - w - 4, -h, px + w + 4, -h, px, -h - 36, Vg.Mix(wall, Vg.Col(110, 84, 140), 0.5f), line, 1.1f);
            v.Line(px, -h - 36, px, -h - 45, line, 1.2f);
            v.Tri(px, -h - 45, px, -h - 39, px + 8 + MathF.Sin((c.T * 3) + px), -h - 42, Vg.Col(206, 92, 104));
            v.Rect(px - 2.4f, -h + 13, px + 2.4f, -h + 22, Vg.Col(255, 216, 130));
            Shine(v, px, -h + 17, 2.6f, Vg.Col(255, 206, 120));
        }

        v.Rect(-74, -36, 68, 4, Vg.Lighten(wall, 0.04f), line, 1.1f);
        for (var i = 0; i < 10; i++)
            v.Rect(-74 + (i * 14.6f), -42, -66 + (i * 14.6f), -35, Vg.Lighten(wall, 0.04f));
    }

    private static void Banner(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        var cloth = seed % 2 == 0 ? Vg.Col(196, 70, 86) : Vg.Col(96, 88, 180);
        var line = Ink(cloth);
        var wave = MathF.Sin((c.T * 1.2f) + seed) * 1.6f;
        Craft.Round(v, -17, -5, 17, -1, 1.6f, Craft.Gold, Craft.L, 1.2f);
        v.Fan(new Vector2(0, 20), new Vector2[] { new(-13, -1), new(13, -1), new(13 + (wave * 0.4f), 28), new(12 + wave, 52), new(wave, 42), new(-14 + wave, 52), new(-13 + (wave * 0.4f), 28) }, cloth, line, 1.4f);
        v.Fan(new Vector2(9, 20), new Vector2[] { new(6, 0), new(12.2f, 0), new(12.2f + (wave * 0.4f), 28), new(11.2f + wave, 50), new(6 + wave, 46) }, Vg.Darken(cloth, 0.18f));
        v.Line(-10, 1, -10 + wave, 47, Vg.WithAlpha(Craft.Gold, 0.9f), 1.4f);
        v.Line(9.6f, 1, 9.4f + wave, 47, Vg.WithAlpha(Craft.Gold, 0.9f), 1.4f);

        // El pompón, escudo de la casa.
        v.Circle((wave * 0.3f) - 0.2f, 19, 6.4f, Craft.Gold, line, 1.1f);
        v.Circle((wave * 0.3f) - 1.6f, 17.4f, 2.4f, Vg.Lighten(Craft.Gold, 0.6f));
    }

    // ---------------- Montaña, glaciar y cumbre ----------------

    private static void TripMountain(Ctx c, string place, float s)
    {
        var ice = place == "glacier";
        var summit = place == "summit";
        var rock = ice ? Vg.Col(140, 178, 220) : summit ? Vg.Col(152, 134, 190) : Vg.Col(146, 160, 194);
        Sky(c, ice ? Vg.Col(112, 172, 230) : summit ? Vg.Col(108, 116, 206) : Vg.Col(124, 180, 236), ice ? Vg.Col(222, 242, 252) : summit ? Vg.Col(252, 214, 232) : Vg.Col(230, 240, 250), 236);
        if (ice)
            NorthLights(c);
        Clouds(c, 26, Vg.Col(255, 255, 255, 220));
        Row(c, s * 0.05f, 150, 190, 60, 236, 1, (e, x, n) => OnePeak(e, x, 128 + (n % 4 * 15), Vg.Mix(rock, Vg.Col(220, 230, 246), 0.45f), n));
        Row(c, s * 0.1f, 170, 160, 61, 240, 1, (e, x, n) => OnePeak(e, x, 78 + (n % 4 * 13), Vg.Mix(rock, Vg.Col(220, 230, 246), 0.14f), n + 3));
        c.Grad(196, 240, Vg.Col(240, 244, 252, 0), Vg.Col(240, 244, 252, 170));
        var snow = ice ? Vg.Col(226, 242, 254) : summit ? Vg.Col(240, 234, 250) : Vg.Col(242, 247, 254);
        if (summit)
        {
            // Mar de nubes por debajo de la cumbre.
            Row(c, (s * 0.16f) + (c.T * 2), 64, 50, 62, 226, 1.1f, (e, x, n) => Puff(e, x, 0, 1 + (n % 3 * 0.14f)));
            Row(c, (s * 0.26f) + (c.T * 3), 78, 60, 63, 244, 1.3f, (e, x, n) => Puff(e, x, 0, 1 + (n % 3 * 0.14f)));
        }
        else
        {
            Ridge(c, s * 0.2f, 224, 262, 6, 0.017f, 1, Vg.Mix(snow, Vg.Col(196, 216, 240), 0.5f), 2);
            Row(c, s * 0.2f, 32, 30, 64, 230, 1, (e, x, n) => FirTree(e, x, 0, 34 + (n % 4 * 7), Vg.Mix(Vg.Col(92, 148, 136), Vg.Col(200, 220, 240), 0.4f), false));
            Ridge(c, s * 0.34f, 242, 262, 4, 0.02f, 3, Vg.Mix(snow, Vg.Col(206, 222, 244), 0.4f), 2);
        }

        if (ice)
        {
            Row(c, s * 0.34f, 480, 60, 65, 250, 1, (e, x, n) => Igloo(e, x, 0));
            Row(c, s * 0.55f, 128, 70, 66, 262, 1, (e, x, n) =>
            {
                for (var i = 0; i < 5; i++)
                    Shard(e, x - 22 + (i * 11), 2, 42 + (i % 2 * 30) + (n % 4 * 9), Vg.Mix(Vg.Col(150, 212, 246), Vg.Col(196, 200, 250), Rnd(n + i, 67)), (i - 2) * 0.17f);
                e.Vg.Ellipse(x, 2, 46, 6, snow);
                e.Vg.Ellipse(x - 10, 0, 22, 3, Vg.Lighten(snow, 0.6f));
            });
        }
        else if (summit)
        {
            Row(c, s * 0.55f, 210, 110, 66, 262, 1, (e, x, n) =>
            {
                Cairn(e, x, 0, n);
                Craft.Wood(e.Vg, x + 52, -78, x + 57, 2, Vg.Col(170, 126, 96), 1, true);
                Craft.Wood(e.Vg, x + 150, -70, x + 155, 2, Vg.Col(170, 126, 96), 1, true);
                Bunting(e, x + 54, x + 152, -74, 12);
            }, 0);
        }
        else
        {
            Row(c, s * 0.55f, 84, 60, 66, 260, 1, (e, x, n) => FirTree(e, x, 2, 92 + (n % 4 * 16), Vg.Col(72, 132, 112), true));
            Row(c, s * 0.55f, 560, 60, 67, 262, 1, (e, x, n) =>
            {
                if (n % 2 == 0)
                    Snowman(e, x, 2);
                else
                    SnowCabin(e, x, 2);
            });
        }

        Trail(c, s, snow, ice ? Vg.Col(190, 220, 244) : Vg.Col(212, 222, 240), Way.Snow);
        Row(c, s, 92, 30, 68, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 278 : 325;
            if (ice && n % 3 == 0)
            {
                Crystal(e, x, y, 12, 0.55f, n);
            }
            else
            {
                Orb(e.Vg, x, y - 3, 8 + (n % 3 * 2), 5 + (n % 3), Vg.Mix(rock, Vg.Col(170, 170, 190), 0.4f), 1.1f);
                e.Vg.Ellipse(x - 1, y - 6 - (n % 3), 6 + (n % 3 * 2), 2.4f, Vg.Col(255, 255, 255));
            }
        });
        Sparkles(c, 14, 250, 325, Vg.Col(255, 255, 255));
        if (!summit)
            Snow(c, 34);
    }

    private static void OnePeak(Ctx c, float x, float h, uint tone, int seed)
    {
        var v = c.Vg;
        var half = h * 0.98f;
        var tip = new Vector2(x, -h);
        v.Fan(new Vector2(x, -h * 0.3f), new Vector2[] { new(x - half, 0), new(x - (half * 0.62f), -h * 0.36f), new(x - (half * 0.4f), -h * 0.62f), tip, new(x + (half * 0.32f), -h * 0.7f), new(x + (half * 0.56f), -h * 0.4f), new(x + half, 0) }, tone, Vg.Lighten(tone, 0.34f), 1.3f);
        v.Fan(new Vector2(x + (half * 0.4f), -h * 0.24f), new Vector2[] { tip, new(x + (half * 0.32f), -h * 0.7f), new(x + (half * 0.56f), -h * 0.4f), new(x + (half * 0.98f), 0), new(x + (half * 0.1f), 0), new(x + (half * 0.2f), -h * 0.36f), new(x + (half * 0.04f), -h * 0.64f) }, Vg.Darken(tone, 0.11f));
        var snow = Vg.Mix(Vg.Col(252, 253, 255), tone, 0.12f);
        v.Fan(new Vector2(x, -h * 0.8f), new Vector2[] { tip, new(x + (half * 0.32f), -h * 0.7f), new(x + (half * 0.37f), -h * 0.62f), new(x + (half * 0.2f), -h * 0.68f), new(x + (half * 0.08f), -h * 0.54f), new(x - (half * 0.05f), -h * 0.67f), new(x - (half * 0.2f), -h * 0.54f), new(x - (half * 0.3f), -h * 0.62f), new(x - (half * 0.4f), -h * 0.62f) }, snow);
        v.Tri(tip.X, tip.Y, x + (half * 0.32f), -h * 0.7f, x + (half * 0.08f), -h * 0.68f, Vg.Mix(snow, tone, 0.4f));
        for (var i = 0; i < 3; i++)
            v.Line(x - (half * (0.5f - (i * 0.24f))), -h * (0.34f - (i * 0.06f)), x - (half * (0.62f - (i * 0.24f))), -h * 0.12f, Vg.WithAlpha(i % 2 == seed % 2 ? snow : Vg.Darken(tone, 0.2f), 0.5f), 1.6f);
    }

    private static void Cairn(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 1, 24, 4, Vg.Col(70, 60, 110, 80));
        for (var i = 0; i < 5; i++)
        {
            var r = 19 - (i * 3.4f);
            Orb(v, (Rnd(i, seed) - 0.5f) * 5, -5 - (i * 9.4f), r, 6.4f - (i * 0.4f), Vg.Mix(Vg.Col(170, 158, 194), Vg.Col(196, 186, 204), Rnd(i, seed + 2)), 1.3f);
        }

        v.Ellipse(-1, -48, 7, 3, Vg.Col(255, 255, 255));
        v.Ellipse(-13, -10, 8, 2.6f, Vg.Col(255, 255, 255, 230));
    }

    /// <summary>Cortinas de luz del norte: se ven poco de día y mucho de noche.</summary>
    private static void NorthLights(Ctx c)
    {
        var a = 0.12f + (0.5f * c.Night);
        for (var band = 0; band < 3; band++)
        {
            var col = band switch { 0 => Vg.Col(120, 250, 200), 1 => Vg.Col(120, 210, 255), _ => Vg.Col(200, 160, 255) };
            var n = (int)(c.W / 5) + 1;
            for (var i = 0; i < n; i++)
            {
                float Y(float k) => 46 + (band * 17) + (13 * MathF.Sin((k * 0.115f) + (c.T * 0.25f) + band)) + (6 * MathF.Sin((k * 0.27f) - (c.T * 0.2f)));
                var glow = a * (0.55f + (0.45f * MathF.Sin((i * 0.21f) + (c.T * 0.8f) + (band * 2))));
                var (x0, x1) = (i * 5f, (i + 1) * 5f);
                var (y0, y1) = (Y(i), Y(i + 1));
                c.Dl.AddRectFilledMultiColor(c.P(x0, Math.Min(y0, y1) - 34), c.P(x1, (y0 + y1) / 2), Vg.WithAlpha(col, 0), Vg.WithAlpha(col, 0), Vg.WithAlpha(col, glow), Vg.WithAlpha(col, glow));
            }
        }
    }

    // ---------------- Pantano y ciénaga ----------------

    private static void TripSwamp(Ctx c, string place, float s)
    {
        var bog = place == "bog";
        var mist = bog ? Vg.Col(150, 140, 166) : Vg.Col(204, 214, 184);
        var ground = bog ? Vg.Col(92, 104, 92) : Vg.Col(124, 150, 94);
        var water = bog ? Vg.Col(86, 84, 118) : Vg.Col(96, 142, 126);
        Sky(c, bog ? Vg.Col(96, 92, 132) : Vg.Col(140, 176, 172), mist, 236, bog ? 0.6f : 0.3f);
        for (var i = 0; i < 2; i++)
        {
            var tone = Vg.Mix(bog ? Vg.Col(84, 78, 100) : Vg.Col(104, 134, 104), mist, 0.6f - (i * 0.22f));
            Row(c, s * (0.07f + (i * 0.07f)), 40 + (i * 14), 50, 70 + i, 222 + (i * 8f), 1, (e, x, n) =>
            {
                if (bog && n % 3 != 0)
                {
                    e.Vg.Curve(x, 0, x + 4, -34, x - 3, -72 - (n % 4 * 9), tone, 4);
                    e.Vg.Curve(x + 2, -34, x + 13, -44, x + 18, -66, tone, 2.4f);
                    e.Vg.Curve(x, -46, x - 10, -52, x - 14, -72, tone, 2);
                }
                else
                {
                    PaleTree(e, x, 62 + (n % 5 * 10), 20 + (n % 3 * 5), tone);
                }
            });
            Ridge(c, s * (0.07f + (i * 0.07f)), 216 + (i * 9), 262, 3, 0.02f, i, tone, 0.1f);
        }

        // La charca, con nenúfares, juncos y reflejos.
        c.Grad(226, 262, Vg.Lighten(water, 0.24f), Vg.Darken(water, 0.1f));
        c.Vg.Line(0, 226, c.W, 226, Vg.Lighten(water, 0.5f), 1.3f);
        Row(c, s * 0.4f, 46, 30, 73, 0, 1, (e, x, n) =>
        {
            var y = 232 + (Rnd(n, 74) * 22);
            e.Vg.Line(x - 12, y, x + 12, y, Vg.WithAlpha(Vg.Lighten(water, 0.6f), 0.35f + (0.25f * MathF.Sin((c.T * 1.2f) + n))), 1.2f);
        });
        Row(c, s * 0.45f, 58, 30, 75, 247, 1, (e, x, n) =>
        {
            Pad(e, x, 0, 11 + (n % 3 * 2), n % 3 == 0);
            if (n % 4 == 1)
                Frog(e, x + 1, -4, n);
        });
        Row(c, s * 0.52f, bog ? 170 : 190, 100, 76, 258, 1, (e, x, n) =>
        {
            if (bog)
                BogTree(e, x, 0, 104 + (n % 3 * 14), n);
            else
                Mangrove(e, x, 0, 92 + (n % 3 * 8), 11, n);
        });
        Row(c, s * 0.52f, 66, 30, 77, 262, 1, (e, x, n) =>
        {
            for (var i = 0; i < 5; i++)
                Reed(e, x - 10 + (i * 5), 2, 24 + (Rnd(n + i, 78) * 18), n + i, i % 2 == 0);
        });
        MistBand(c, 236, 20, 1);
        Trail(c, s, ground, bog ? Vg.Col(112, 100, 98) : Vg.Col(156, 130, 98), Way.Dirt);
        Row(c, s, 104, 40, 79, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 279 : 325;
            if (n % 3 == 0)
                Mushrooms(e, x, y);
            else
                Orb(e.Vg, x, y - 2, 8, 5, bog ? Vg.Col(120, 114, 130) : Vg.Col(140, 150, 130), 1.1f);
        });
        if (bog)
        {
            // Fuegos fatuos.
            for (var i = 0; i < 6; i++)
            {
                var x = (((Rnd(i, 80) * c.W) - (s * 0.3f)) % (c.W + 40) + c.W + 40) % (c.W + 40) - 20 + (MathF.Sin((c.T * 0.6f) + i) * 16);
                var y = 214 + (Rnd(i, 81) * 40) + (MathF.Sin((c.T * 1.1f) + (i * 2)) * 9);
                Craft.Flame(Stand(c, x, y), 0, 0, 5, 12, c.T, i);
                c.Vg.Ellipse(x, y - 4, 5, 8, Vg.Col(130, 240, 210, 150));
                c.Light(x, y - 4, 6, Vg.Col(130, 250, 210));
            }
        }
        else
        {
            Fireflies(c, 12, 180, 280, Vg.Col(226, 255, 130));
        }
    }

    private static void BogTree(Ctx c, float x, float y, float h, int seed)
    {
        var f = Brush(c, x, y);
        var bark = Vg.Col(104, 90, 108);
        var dir = seed % 2 == 0 ? 1 : -1;
        var w = h * 0.09f;
        f.V.Ellipse(0, 1, w * 3, w * 0.5f, Vg.Col(20, 20, 40, 100));
        f.Limb(dir * w * 0.2f, -h * 0.52f, dir * w * 2.4f, -h * 0.62f, dir * w * 3.8f, -h * 1.0f, w * 0.7f, bark);
        f.Limb(-dir * w * 0.2f, -h * 0.66f, -dir * w * 2, -h * 0.72f, -dir * w * 3, -h * 1.06f, w * 0.62f, bark);
        f.Limb(dir * w * 2.4f, -h * 0.66f, dir * w * 4, -h * 0.66f, dir * w * 5, -h * 0.8f, w * 0.4f, bark);
        f.Blob(bark, -w * 1.8f, 2, -w * 0.9f, -h * 0.14f, -w * 0.66f, -h * 0.5f, dir * w * 0.3f, -h * 1.06f, (dir * w * 0.3f) + (w * 0.4f), -h * 1.04f, w * 0.66f, -h * 0.5f, w, -h * 0.14f, w * 1.9f, 2, 0, 4);

        // Cara de árbol viejo: un nudo que parece bostezar.
        f.V.Ellipse(-w * 0.26f, -h * 0.4f, 2, 2.8f, Vg.Darken(bark, 0.55f));
        f.V.Ellipse(w * 0.3f, -h * 0.4f, 2, 2.8f, Vg.Darken(bark, 0.55f));
        f.V.Ellipse(0, -h * 0.31f, 2.6f, 3.6f, Vg.Darken(bark, 0.55f));
        for (var i = 0; i < 5; i++)
        {
            var mx = dir * w * (3.4f - (i * 1.5f));
            var my = -h * (0.86f - (i % 2 * 0.12f));
            f.V.Curve(mx, my, mx + 1, my + 12, mx + (MathF.Sin(c.T + i) * 3), my + 20 + (i * 3), Vg.Col(128, 144, 120, 220), 2.4f);
        }
    }

    /// <summary>Ranita que hincha los mofletes.</summary>
    private static void Frog(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        var skin = Vg.Col(132, 206, 104);
        var line = Ink(skin);
        var puff = MathF.Max(0, MathF.Sin((c.T * 1.6f) + seed));
        v.Ellipse(-5, 0.6f, 3.4f, 1.8f, Vg.Darken(skin, 0.1f), line, 0.9f);
        v.Ellipse(5, 0.6f, 3.4f, 1.8f, Vg.Darken(skin, 0.1f), line, 0.9f);
        v.Ellipse(0, -3, 6.4f, 4.6f, skin, line, 1);
        v.Ellipse(0, -0.6f, 3 + (puff * 1.6f), 2 + (puff * 1.4f), Vg.Col(244, 246, 200));
        foreach (var k in new[] { -1, 1 })
        {
            v.Circle(k * 3.4f, -7.4f, 2.4f, skin, line, 1);
            v.Circle(k * 3.4f, -7.4f, 1.2f, Vg.Col(40, 40, 40));
        }
    }

    // ---------------- Desierto y oasis ----------------

    private static void TripDesert(Ctx c, string place, float s)
    {
        var oasis = place == "oasis";
        var sand = oasis ? Vg.Col(246, 218, 154) : Vg.Col(248, 212, 142);
        Sky(c, Vg.Col(100, 176, 234), oasis ? Vg.Col(255, 240, 206) : Vg.Col(255, 230, 184), 226);
        Clouds(c, 24, Vg.Col(255, 250, 238, 150));
        Row(c, s * 0.05f, 210, 120, 80, 220, 1, (e, x, n) => Mesa(e, x, 0, 30 + (n % 4 * 9), 50 + (n % 5 * 11), Vg.Mix(Vg.Col(222, 140, 98), Vg.Col(250, 214, 180), 0.45f)));
        for (var i = 0; i < 3; i++)
        {
            var k = 0.1f + (i * 0.12f);
            var tone = Vg.Mix(Vg.Col(232, 176, 112), sand, i * 0.36f);
            Ridge(c, s * k, 208 + (i * 15), 262, 8 - (i * 2), 0.012f + (i * 0.004f), i * 2.1f, tone, 2.4f);
            var at = i;
            Row(c, s * k, 88, 50, 81 + i, 219 + (i * 14), 1, (e, x, n) =>
            {
                for (var j = 0; j < 3; j++)
                    e.Vg.Curve(x - 26 + (j * 5), j * 3.2f, x, (j * 3.2f) - 4, x + 26 + (j * 4), j * 3.2f, Vg.WithAlpha(Vg.Darken(tone, 0.16f), 0.5f), 1.2f + (at * 0.2f));
            });
        }

        if (oasis)
        {
            Row(c, s * 0.34f, 78, 50, 85, 246, 0.62f, (e, x, n) => GreatPalm(e, x, 0, 120 + (n % 3 * 14), n % 2 == 0 ? 1 : -1));
            Row(c, s * 0.52f, 340, 150, 86, 254, 1, (e, x, n) =>
            {
                // El estanque, con su orilla verde.
                e.Vg.Ellipse(x, 0, 104, 12, Vg.Col(150, 196, 104));
                e.Vg.Ellipse(x, 0, 96, 9.6f, Vg.Darken(sand, 0.2f));
                e.Vg.Ellipse(x, 0.8f, 92, 8, Vg.Col(72, 186, 200));
                e.Vg.Ellipse(x - 18, -1.4f, 50, 3.2f, Vg.Col(170, 236, 238, 190));
                for (var i = 0; i < 4; i++)
                    e.Vg.Line(x - 60 + (i * 34), -2 + (i % 2 * 4), x - 44 + (i * 34), -2 + (i % 2 * 4), Vg.Col(255, 255, 255, (int)(120 + (90 * MathF.Sin((c.T * 1.6f) + i)))), 1.3f);
                Pad(e, x + 30, 1, 11, true);
                Pad(e, x + 54, -1, 8, false);
                GreatPalm(e, x - 92, 2, 122, 1);
                GreatPalm(e, x + 98, 3, 104, -1);
                Fern(e, x - 72, 4);
                Fern(e, x + 78, 5);
                for (var i = 0; i < 4; i++)
                    Reed(e, x - 54 + (i * 5), 6, 24 + (i % 2 * 9), n + i, i % 2 == 0);
            }, 0.2f);
            Row(c, s * 0.52f, 340, 60, 87, 260, 1, (e, x, n) => Tent(e, x + 170, 0), 0.1f);
        }
        else
        {
            Row(c, s * 0.52f, 150, 60, 86, 259, 1, (e, x, n) =>
            {
                if (n % 4 == 3)
                    DryBones(e, x, 0);
                else
                    BigCactus(e, x, 0);
                Orb(e.Vg, x + 36, -3, 11, 7, Vg.Col(222, 158, 112), 1.2f);
                Orb(e.Vg, x + 50, -1, 7, 4.6f, Vg.Col(232, 170, 122), 1.1f);
            });
            Row(c, s * 0.8f, 520, 30, 87, 258, 1, (e, x, n) => Tumbleweed(e, x - ((c.T * 26) % 520), 0));
        }

        Trail(c, s, sand, Vg.Darken(sand, 0.09f), Way.Sand);
        Row(c, s, 96, 30, 88, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 277 : 324;
            if (n % 3 == 0)
                Tuft(e, x, y, 1.1f, oasis ? Vg.Col(130, 180, 90) : Vg.Col(196, 168, 96), n);
            else
                Orb(e.Vg, x, y - 2, 6 + (n % 3 * 2), 4 + (n % 2), Vg.Col(228, 170, 122), 1.1f);
        });

        // Arena que se lleva el viento.
        for (var i = 0; i < 10; i++)
        {
            var x = ((Rnd(i, 89) * (c.W + 160)) + (c.T * (50 + (i * 6)))) % (c.W + 160) - 80;
            var y = 232 + (Rnd(i, 90) * 84);
            c.Vg.Curve(x, y, x + 16, y - 3, x + 40, y, Vg.Col(255, 244, 214, 110), 1.2f);
        }
    }

    private static void DryBones(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var bone = Vg.Col(252, 244, 226);
        var line = Ink(bone);
        v.Ellipse(0, 1, 40, 4, Vg.Col(150, 100, 50, 80));
        for (var i = 0; i < 5; i++)
        {
            var h = 34 - (i * 4.4f);
            for (var pass = 0; pass < 2; pass++)
                v.Curve(-6 + (i * 10), 1, -20 + (i * 10), -h, 2 + (i * 10), -h - 3, pass == 0 ? line : bone, pass == 0 ? 5 : 2.8f);
        }

        // Calavera de bicho grandote, con flor.
        v.Fan(new Vector2(-28, -8), new Vector2[] { new(-44, 0), new(-43, -9), new(-35, -18), new(-22, -18), new(-14, -8), new(-16, 0), new(-26, -2), new(-34, 1) }, bone, line, 1.4f);
        v.Ellipse(-26, -9, 3.6f, 4, Vg.Col(110, 80, 76));
        v.Ellipse(-38, -5, 1.4f, 1, Vg.Col(110, 80, 76));
        Bloom(c, x - 18, y - 19, 2.6f, Vg.Col(246, 120, 160));
    }

    private static void Tumbleweed(Ctx c, float x, float y)
    {
        var hop = MathF.Abs(MathF.Sin(c.T * 3.2f)) * 9;
        c.Vg.Ellipse(x, y + 2, 12, 2.4f, Vg.Col(150, 100, 50, 90));
        var v = Stand(c, x, y - 11 - hop);
        v.Rotation = c.T * -4;
        for (var i = 0; i < 7; i++)
            v.Arc((i % 3 * 2) - 2, (i % 2 * 3) - 1.5f, 11 - (i % 4), 8 + (i % 3), i * 0.9f, (i * 0.9f) + 4.4f, i % 2 == 0 ? Vg.Col(186, 134, 82) : Vg.Col(150, 104, 66), 1.4f);
    }

    // ---------------- Volcán y tierra de cenizas ----------------

    private static void TripVolcano(Ctx c, string place, float s)
    {
        var ash = place == "ashland";
        var rock = ash ? Vg.Col(112, 104, 116) : Vg.Col(112, 82, 88);
        var lava = Vg.Col(255, 142, 58);
        Sky(c, ash ? Vg.Col(112, 104, 128) : Vg.Col(146, 104, 126), ash ? Vg.Col(206, 178, 172) : Vg.Col(255, 178, 128), 236, ash ? 0.5f : 0.3f);
        Clouds(c, 22, ash ? Vg.Col(140, 132, 148, 220) : Vg.Col(190, 140, 150, 220));
        Row(c, s * 0.05f, 360, 190, 90, 240, 1, (e, x, n) => FireMountain(e, x, 0, 118 + (n % 3 * 18), Vg.Mix(rock, Vg.Col(200, 150, 150), 0.3f), lava, n));
        Row(c, s * 0.12f, 92, 70, 91, 236, 1, (e, x, n) =>
        {
            var h = 40 + (n % 5 * 11);
            var tone = Vg.Mix(rock, Vg.Col(190, 140, 140), 0.16f);
            e.Vg.Fan(new Vector2(x, -h * 0.3f), new Vector2[] { new(x - 40, 0), new(x - 18, -h * 0.6f), new(x - 6, -h), new(x + 5, -h * 0.84f), new(x + 14, -h * 0.9f), new(x + 26, -h * 0.4f), new(x + 46, 0) }, tone, Vg.Lighten(tone, 0.24f), 1.4f);
            e.Vg.Fan(new Vector2(x + 18, -h * 0.3f), new Vector2[] { new(x + 5, -h * 0.84f), new(x + 14, -h * 0.9f), new(x + 26, -h * 0.4f), new(x + 45, 0), new(x + 8, 0) }, Vg.Darken(tone, 0.16f));
        });
        Ridge(c, s * 0.2f, 226, 262, 4, 0.024f, 1, Vg.Darken(rock, 0.1f), 1.6f);
        if (!ash)
        {
            // Río de lava, con costra que flota y burbujas.
            c.Grad(236, 256, Vg.Col(255, 196, 92), Vg.Col(248, 104, 48));
            c.Vg.Line(0, 236, c.W, 236, Vg.Col(255, 240, 170), 1.8f);
            Row(c, (s * 0.34f) + (c.T * 5), 52, 40, 92, 246, 1, (e, x, n) =>
            {
                e.Vg.Ellipse(x, (Rnd(n, 93) * 12) - 6, 15 + (n % 3 * 5), 2.6f, Vg.Col(176, 66, 50), Vg.Col(255, 214, 120, 160), 1);
                var pop = ((c.T * 0.6f) + (n * 0.31f)) % 1;
                if (n % 2 == 0)
                    e.Vg.Circle(x + 24, 2 - (pop * 4), 4 * pop, Vg.Col(255, 226, 130, (int)(230 * (1 - pop))), Vg.Col(255, 250, 210, (int)(230 * (1 - pop))), 1);
            });
            Row(c, s * 0.34f, 120, 30, 94, 244, 1, (e, x, n) => e.Light(x, 0, 11, lava), 0);
        }

        Row(c, s * 0.55f, ash ? 160 : 175, 80, 95, 262, 1, (e, x, n) =>
        {
            if (ash && n % 2 == 0)
            {
                DeadTree(e, x, 0, 74 + (n % 3 * 12), n % 4 == 0 ? 1 : -1);
                Orb(e.Vg, x + 34, -4, 12, 8, rock, 1.2f);
                return;
            }

            // Columnas de basalto.
            for (var i = 0; i < 6; i++)
            {
                var h = 22 + (Rnd(n + i, 96) * 36) + (i is 2 or 3 ? 14 : 0);
                var px = x - 34 + (i * 12);
                var tone = Vg.Darken(rock, i % 2 * 0.1f);
                Craft.Round(e.Vg, px - 6, -h, px + 6, 2, 1, tone, Ink(rock), 1.3f);
                e.Vg.Rect(px + 2, -h + 1, px + 5.2f, 1, Vg.Darken(tone, 0.16f));
                e.Vg.Poly(new Vector2[] { new(px - 6, -h), new(px - 3, -h - 3), new(px + 3, -h - 3), new(px + 6, -h), new(px + 3, -h + 2.4f), new(px - 3, -h + 2.4f) }, Vg.Lighten(tone, 0.2f), Ink(rock), 1);
            }

            if (!ash)
            {
                e.Vg.Curve(x - 16, -30, x - 18, -14, x - 14, 1, lava, 2.4f);
                e.Light(x - 16, -14, 5, lava);
            }
        });
        Trail(c, s, ash ? Vg.Col(128, 120, 130) : Vg.Col(116, 86, 88), ash ? Vg.Col(152, 142, 148) : Vg.Col(140, 106, 102), Way.Rock);

        // Grietas encendidas.
        Row(c, s, ash ? 150 : 82, 40, 97, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 276 : 321;
            var glow = 0.6f + (0.4f * MathF.Sin((c.T * 2) + n));
            var v = e.Vg;
            foreach (var (w, col) in new[] { (5.4f, Vg.Col(76, 50, 58)), (3f, Vg.Mix(Vg.Col(226, 84, 44), lava, glow)), (1.2f, Vg.Col(255, 236, 150, (int)(255 * glow))) })
            {
                v.Line(x - 18, y - 2, x - 6, y + 2, col, w);
                v.Line(x - 6, y + 2, x + 5, y - 1, col, w);
                v.Line(x + 5, y - 1, x + 18, y + 3, col, w);
                v.Line(x - 6, y + 2, x - 10, y + 7, col, w * 0.7f);
            }

            e.Light(x, y, 5 * glow, lava);
        });
        for (var i = 0; i < 22; i++)
        {
            var k = ((c.T * (0.06f + (Rnd(i, 98) * 0.06f))) + Rnd(i, 99)) % 1;
            var x = (Rnd(i, 100) * c.W) + (MathF.Sin((c.T * 0.9f) + i) * 14);
            if (ash)
                c.Vg.Ellipse(x, k * 325, 1.8f, 1.2f, Vg.Col(236, 230, 236, 190));
            else
                c.Vg.Circle(x, 300 - (k * 260), 1.7f - k, Vg.Col(255, 206, 110, (int)(250 * (1 - k))));
        }
    }

    private static void FireMountain(Ctx c, float x, float y, float h, uint rock, uint lava, int seed)
    {
        var v = Stand(c, x, y);
        var half = h * 1.2f;
        for (var i = 0; i < 5; i++)
        {
            var k = ((c.T * 0.06f) + (i * 0.2f)) % 1;
            v.Circle((MathF.Sin((k * 4) + i) * 7) + (k * 34), -h - 4 - (k * 74), 9 + (k * 20), Vg.Col(136, 116, 134, (int)(170 * MathF.Sin(k * MathF.PI))));
        }

        v.Fan(new Vector2(0, -h * 0.3f), new Vector2[] { new(-half, 0), new(-half * 0.5f, -h * 0.4f), new(-half * 0.25f, -h * 0.8f), new(-half * 0.17f, -h), new(half * 0.17f, -h), new(half * 0.26f, -h * 0.78f), new(half * 0.52f, -h * 0.38f), new(half, 0) }, rock, Vg.Lighten(rock, 0.24f), 1.5f);
        v.Fan(new Vector2(half * 0.34f, -h * 0.3f), new Vector2[] { new(half * 0.06f, -h), new(half * 0.17f, -h), new(half * 0.26f, -h * 0.78f), new(half * 0.52f, -h * 0.38f), new(half * 0.98f, 0), new(half * 0.2f, 0), new(half * 0.2f, -h * 0.4f) }, Vg.Darken(rock, 0.14f));
        for (var i = 0; i < 4; i++)
            v.Curve(half * (-0.2f + (i * 0.13f)), -h * 0.84f, half * (-0.3f + (i * 0.2f)), -h * 0.5f, half * (-0.5f + (i * 0.34f)), -h * 0.1f, Vg.WithAlpha(Vg.Darken(rock, 0.3f), 0.5f), 1.6f);
        v.Ellipse(0, -h, half * 0.17f, h * 0.045f, Vg.Col(255, 224, 130), lava, 2);
        foreach (var (a, b, d) in new[] { (-0.1f, -0.22f, 0.46f), (0.06f, 0.14f, 0.3f), (0.12f, 0.36f, 0.56f) })
        {
            v.Curve(half * a, -h * 0.99f, half * (a + b) * 0.6f, -h * 0.8f, half * b, -h * d, Vg.Darken(lava, 0.2f), 6);
            v.Curve(half * a, -h * 0.99f, half * (a + b) * 0.6f, -h * 0.8f, half * b, -h * d, lava, 3.8f);
            v.Curve(half * a, -h * 0.99f, half * (a + b) * 0.6f, -h * 0.8f, half * b, -h * d, Vg.Col(255, 232, 140), 1.4f);
        }

        Shine(v, 0, -h, 11, lava);
        for (var i = 0; i < 4; i++)
        {
            var k = ((c.T * 0.4f) + (i * 0.25f) + (seed * 0.13f)) % 1;
            v.Circle(((i - 1.5f) * 11 * k) + (i - 1.5f), -h - (MathF.Sin(k * MathF.PI) * 28), 2 * (1 - (k * 0.6f)), Vg.Col(255, 214, 110));
        }
    }

    // ---------------- Mar de nubes ----------------

    private static void TripSky(Ctx c, float s)
    {
        Sky(c, Vg.Col(98, 164, 246), Vg.Col(232, 240, 255), 262);

        // Arcoíris entre las nubes.
        if (c.Day > 0.2f)
        {
            ReadOnlySpan<uint> bow = [Vg.Col(250, 130, 130), Vg.Col(252, 190, 116), Vg.Col(252, 238, 140), Vg.Col(150, 220, 150), Vg.Col(140, 190, 250), Vg.Col(196, 160, 246)];
            for (var i = 0; i < 6; i++)
                c.Vg.Arc(c.W * 0.62f, 262, 168 - (i * 5), 176 - (i * 5), MathF.PI, MathF.Tau, Vg.WithAlpha(bow[i], 0.34f * c.Day), 5.4f);
        }

        Clouds(c, 24, Vg.Col(255, 255, 255, 235), 1.4f);
        Row(c, s * 0.08f, 240, 60, 110, 0, 0.62f, (e, x, n) =>
        {
            var y = 190 + (n % 4 * 26) + (MathF.Sin((c.T * 0.7f) + n) * 4);
            Isle(e, x, y, 34 + (n % 3 * 6));
            Tree(e, x, y - 2, 40, Vg.Col(150, 206, 140), Vg.Col(150, 112, 90));
        });
        Row(c, s * 0.3f, 285, 90, 111, 0, 1, (e, x, n) =>
        {
            var y = 176 + (n % 4 * 13) + (MathF.Sin((c.T * 0.8f) + (n * 2)) * 4);
            Isle(e, x, y, 50 + (n % 3 * 7));
            if (n % 3 == 0)
                MogHut(e, x + 4, y - 2, 0.72f);
            else if (n % 3 == 1)
                Waterfall(e, x + 18, y + 1, y + 78, 12);
            else
                Ruin(e, x + 20, y - 1, 34, n);
            Tree(e, x - 24, y - 1, 48 + (n % 2 * 8), n % 2 == 0 ? Vg.Col(120, 192, 112) : Vg.Col(246, 184, 210), Vg.Col(150, 112, 90));
            PomFlower(e, x + 36, y, 0.62f);
        });
        Row(c, (s * 0.44f) + (c.T * 2), 70, 60, 112, 246, 1.2f, (e, x, n) => Puff(e, x, 0, 1 + (n % 3 * 0.16f)));
        Row(c, s * 0.7f, 74, 60, 113, 264, 1.35f, (e, x, n) => Puff(e, x, 0, 1 + (n % 3 * 0.12f)));
        Trail(c, s, Vg.Col(246, 249, 255), Vg.Col(226, 234, 252), Way.Cloud);
        Row(c, s, 84, 30, 114, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 282 : 327;
            if (n % 3 == 0)
                PomFlower(e, x, y, 0.8f);
            else
                Bloom(e, x, y - 6, 2.4f, n % 3 == 1 ? Vg.Col(255, 226, 130) : Vg.Col(180, 200, 255));
        });
        Sparkles(c, 16, 60, 300, Vg.Col(255, 252, 226));
    }

    // ---------------- Lluvia de estrellas ----------------

    private static void TripStarfall(Ctx c, float s)
    {
        Sky(c, Vg.Col(40, 50, 110), Vg.Col(90, 80, 150), 240, 0, true);

        // Vía láctea y estrellas fugaces, muchas.
        for (var i = 0; i < 26; i++)
        {
            var k = i / 25f;
            c.Vg.Ellipse(k * c.W, 128 - (k * 96) + (MathF.Sin(i * 1.7f) * 8), 34, 15 + (Rnd(i, 120) * 9), Vg.Col(170, 160, 250, 15));
            c.Vg.Ellipse(k * c.W, 128 - (k * 96) + (MathF.Sin(i * 1.7f) * 6), 20, 8, Vg.Col(220, 210, 255, 17));
        }

        for (var i = 0; i < 5; i++)
        {
            var k = ((c.T * (0.22f + (Rnd(i, 121) * 0.12f))) + (i * 0.27f)) % 1;
            var x = (Rnd(i, 122) * c.W * 0.9f) + (k * 170);
            var y = 14 + (Rnd(i, 123) * 90) + (k * 84);
            var a = MathF.Sin(k * MathF.PI);
            for (var j = 0; j < 4; j++)
                c.Vg.Line(x - (52 - (j * 11)), y - (26 - (j * 5.5f)), x, y, Vg.Col(255, 246, 210, (int)(60 * a)), 1 + (j * 0.7f));
            GardenPainter.FatStar(c.Vg, x, y, 3 + (a * 2.4f), Vg.WithAlpha(Vg.Col(255, 244, 180), a), c.T * 2);
        }

        var hill = Vg.Col(98, 104, 172);
        Ridge(c, s * 0.06f, 194, 262, 12, 0.012f, 1, Vg.Darken(hill, 0.24f));
        Row(c, s * 0.06f, 30, 20, 124, 196, 1, (e, x, n) => FirTree(e, x, 6, 24 + (n % 4 * 6), Vg.Darken(hill, 0.3f), false, false));
        Ridge(c, s * 0.14f, 216, 262, 8, 0.016f, 3, Vg.Darken(hill, 0.12f), 2);
        Row(c, s * 0.14f, 340, 60, 125, 216, 0.7f, (e, x, n) =>
        {
            // Observatorio, con su cúpula abierta.
            var v = Stand(e, x, 4);
            var wall = Vg.Col(196, 190, 226);
            Craft.Block(v, -26, -34, 26, 0, 1.4f, wall, 1.4f);
            v.Arc(0, -34, 14, 14, MathF.PI, MathF.Tau, Vg.Col(120, 112, 186), 28);
            v.Arc(0, -34, 28, 28, MathF.PI, MathF.Tau, Craft.L, 1.6f);
            Craft.Round(v, -30, -37, 30, -31, 1.6f, Craft.Gold, Craft.L, 1.3f);
            v.Line(4, -46, 26, -68, Craft.L, 8);
            v.Line(4, -46, 26, -68, Vg.Col(232, 206, 140), 5.4f);
            Pane(e, v, -13, -18, 8, 12, Vg.Col(130, 106, 160), true, false);
            Doorway(e, v, 8, 0, 11, 18, Vg.Col(130, 98, 150), Vg.Col(96, 72, 126));
        });
        Ridge(c, s * 0.32f, 238, 262, 5, 0.02f, 2, hill, 2);
        Row(c, s * 0.52f, 165, 90, 126, 260, 1, (e, x, n) =>
        {
            if (n % 3 == 0)
                FallenStar(e, x, 0, n);
            else
                CrystalTree(e, x, 0, 76 + (n % 3 * 10), n, n % 2 == 0 ? Vg.Col(250, 210, 250) : Vg.Col(170, 220, 255));
        });
        Trail(c, s, Vg.Col(110, 122, 186), Vg.Col(146, 146, 206), Way.Dirt);
        Row(c, s, 46, 20, 127, 0, 1, (e, x, n) =>
        {
            var y = n % 2 == 0 ? 278 : 322;
            var glow = 0.6f + (0.4f * MathF.Sin((c.T * 2.4f) + n));
            e.Vg.Curve(x, y, x - 1, y - 6, x + 1, y - 11, Vg.Col(84, 130, 150), 1.6f);
            GardenPainter.FatStar(e.Vg, x + 1, y - 13, 4.4f, n % 3 == 0 ? Vg.Col(255, 200, 236) : Vg.Col(255, 240, 170), n);
            e.Light(x + 1, y - 13, 3.4f * glow, n % 3 == 0 ? Vg.Col(255, 190, 236) : Vg.Col(255, 236, 160));
        });
        Fireflies(c, 10, 160, 280, Vg.Col(210, 220, 255));
    }

    /// <summary>Una estrella caída, medio enterrada y con sueño.</summary>
    private static void FallenStar(Ctx c, float x, float y, int seed)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 0, 40, 6, Vg.Col(70, 76, 134));
        v.Ellipse(0, 1, 30, 4, Vg.Col(255, 230, 150, 110));
        var e = v.At(new Vector2(0, -17), 0.24f + (MathF.Sin((c.T * 0.8f) + seed) * 0.03f));
        GardenPainter.FatStar(e, 0, 0, 24, Vg.Col(255, 220, 116), 0);
        e.Curve(-9, -1, -6.4f, 1.6f, -3.8f, -1, Vg.Col(120, 80, 60), 1.6f);
        e.Curve(3.8f, -1, 6.4f, 1.6f, 9, -1, Vg.Col(120, 80, 60), 1.6f);
        e.Curve(-2.4f, 4, 0, 6, 2.4f, 4, Vg.Col(120, 80, 60), 1.4f);
        e.Circle(-9.6f, 4, 2.4f, Vg.Col(255, 160, 130, 170));
        e.Circle(9.6f, 4, 2.4f, Vg.Col(255, 160, 130, 170));
        v.Ellipse(-14, 1, 17, 4.4f, Vg.Col(122, 134, 196));
        v.Ellipse(16, 2, 15, 3.8f, Vg.Col(122, 134, 196));
        c.Light(x, y - 18, 14, Vg.Col(255, 226, 140));
    }
}
