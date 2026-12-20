using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Los sitios de aventura (con capas que se desplazan al caminar y luz según la hora)
/// y las criaturas que se encuentra. Todo en unidades de escena: 330 de alto.
/// </summary>
public static class AdventurePainter
{
    public const float H = 330f;

    /// <summary>Altura del suelo en la escena de aventura.</summary>
    public const float Ground = 262f;

    /// <summary>Posición repetida de algo que se desplaza: cada <paramref name="period"/> unidades, movido por el camino andado.</summary>
    private static float Loop(float x, float scroll, float factor, float period, float w)
    {
        var p = (x - (scroll * factor)) % period;
        if (p < 0)
            p += period;
        return p - 60;
    }

    /// <summary>Fondo del sitio. <paramref name="scroll"/>: lo que ha andado (las capas cercanas se mueven más).</summary>
    public static void Place(ImDrawListPtr dl, Vector2 min, Vector2 max, string place, float t, float scroll, float hour)
    {
        var s = (max.Y - min.Y) / H;
        var w = (max.X - min.X) / s;
        var v = new Vg(dl, min, s);
        var (day, dusk) = ScenePainter.LightAt(hour);
        var def = AdventureCatalog.Place(place);
        var scene = def?.SceneId ?? place;
        if (scene == "starfall")
            (day, dusk) = (0, 0);
        switch (scene)
        {
            case "forest":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(140, 200, 235), Vg.Col(210, 235, 220));
                for (var x = 0f; x < w + 200; x += 70)
                {
                    var px = Loop(x, scroll, 0.15f, w + 140, w);
                    v.Tri(px - 40, 210, px, 120 + ((x * 7) % 30), px + 40, 210, Vg.Col(60, 110, 80));
                }

                v.Rect(0, 200, w, Ground, Vg.Col(70, 120, 75));
                for (var x = 0f; x < w + 260; x += 110)
                {
                    var px = Loop(x, scroll, 0.5f, w + 220, w);
                    v.Rect(px - 6, 170, px + 6, Ground, Vg.Col(110, 75, 50));
                    v.Circle(px, 160, 34, Vg.Col(55, 125, 65));
                    v.Circle(px - 20, 172, 22, Vg.Col(65, 140, 75));
                    v.Circle(px + 20, 170, 24, Vg.Col(60, 135, 70));
                }

                GroundBand(v, w, Vg.Col(85, 140, 70), Vg.Col(120, 95, 60));
                for (var x = 0f; x < w + 200; x += 90)
                {
                    var px = Loop(x + 30, scroll, 1, w + 180, w);
                    v.Rect(px - 2, Ground + 14, px + 2, Ground + 22, Vg.Col(240, 230, 210));
                    v.Ellipse(px, Ground + 13, 8, 5, Vg.Col(220, 70, 60));
                    v.Circle(px - 3, Ground + 12, 1.4f, Vg.Col(255, 255, 255));
                }

                break;

            case "coast":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(120, 190, 240), Vg.Col(200, 230, 245));
                v.Rect(0, 170, w, 228, Vg.Col(60, 140, 200));
                for (var x = 0f; x < w + 80; x += 40)
                {
                    var px = Loop(x, scroll + (t * 12), 0.2f, w + 80, w);
                    v.Arc(px, 190 + ((x * 3) % 20), 12, 4, MathF.PI, MathF.Tau, Vg.Col(220, 240, 255, 180), 1.6f);
                }

                v.Rect(0, 222, w, Ground, Vg.Col(235, 215, 160));
                for (var x = 0f; x < w + 300; x += 160)
                {
                    var px = Loop(x, scroll, 0.6f, w + 260, w);
                    v.Curve(px, Ground, px + 10, 200, px + 4, 150, Vg.Col(140, 100, 60), 6);
                    for (var i = 0; i < 5; i++)
                    {
                        var a = -2.6f + (i * 0.55f);
                        v.Curve(px + 4, 150, px + 4 + (MathF.Cos(a) * 22), 140 + (MathF.Sin(a) * 10), px + 4 + (MathF.Cos(a) * 40), 156 + (MathF.Sin(a) * 4), Vg.Col(70, 150, 80), 4);
                    }
                }

                GroundBand(v, w, Vg.Col(240, 220, 170), Vg.Col(220, 195, 140));
                for (var x = 0f; x < w + 150; x += 75)
                {
                    var px = Loop(x + 20, scroll, 1, w + 150, w);
                    v.Ellipse(px, Ground + 20, 5, 3, Vg.Col(250, 200, 200), Vg.Col(200, 140, 140), 1);
                }

                break;

            case "cave":
                v.Rect(0, 0, w, H, Vg.Col(40, 32, 48));
                dl.AddRectFilledMultiColor(min, max, Vg.Col(30, 24, 40), Vg.Col(30, 24, 40), Vg.Col(60, 48, 60), Vg.Col(60, 48, 60));
                for (var x = 0f; x < w + 120; x += 50)
                {
                    var px = Loop(x, scroll, 0.4f, w + 100, w);
                    v.Tri(px - 14, 0, px, 40 + ((x * 11) % 45), px + 14, 0, Vg.Col(70, 58, 80));
                }

                for (var x = 0f; x < w + 260; x += 130)
                {
                    var px = Loop(x + 40, scroll, 0.7f, w + 260, w);
                    var glow = 0.6f + (0.4f * MathF.Sin((t * 2) + x));
                    v.Circle(px, Ground - 14, 26, Vg.Col(120, 200, 255, (int)(40 * glow)));
                    v.Tri(px - 10, Ground, px - 2, Ground - 34, px + 4, Ground, Vg.Col(130, 210, 255), Vg.Col(70, 120, 180), 1.2f);
                    v.Tri(px, Ground, px + 8, Ground - 22, px + 14, Ground, Vg.Col(170, 140, 255), Vg.Col(100, 80, 170), 1.2f);
                }

                GroundBand(v, w, Vg.Col(85, 70, 75), Vg.Col(65, 52, 60));
                for (var x = 0f; x < w + 300; x += 150)
                {
                    var px = Loop(x + 70, scroll, 1, w + 300, w);
                    Torch(v, dl, min, s, px, 180, t);
                }

                break;

            case "ruins":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(170, 180, 220), Vg.Col(240, 210, 190));
                for (var x = 0f; x < w + 300; x += 140)
                {
                    var px = Loop(x, scroll, 0.2f, w + 280, w);
                    v.Rect(px - 12, 120 + ((x * 5) % 40), px + 12, 215, Vg.Col(150, 145, 165));
                }

                v.Rect(0, 205, w, Ground, Vg.Col(120, 140, 100));
                for (var x = 0f; x < w + 340; x += 170)
                {
                    var px = Loop(x + 50, scroll, 0.6f, w + 340, w);
                    v.Rect(px - 50, 110, px - 34, Ground, Vg.Col(200, 190, 170), Vg.Col(140, 130, 115), 1.2f);
                    v.Rect(px + 34, 110, px + 50, Ground, Vg.Col(200, 190, 170), Vg.Col(140, 130, 115), 1.2f);
                    v.Arc(px, 112, 42, 30, MathF.PI, MathF.Tau, Vg.Col(200, 190, 170), 10);
                    v.Curve(px - 42, 120, px - 30, 160, px - 44, 200, Vg.Col(80, 140, 70), 2.5f);
                }

                GroundBand(v, w, Vg.Col(175, 165, 145), Vg.Col(150, 140, 120));
                for (var x = 0f; x < w + 60; x += 30)
                {
                    var px = Loop(x, scroll, 1, w + 60, w);
                    v.Line(px, Ground + 2, px, H, Vg.Col(130, 120, 100), 1.2f);
                }

                break;

            case "mountain":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(150, 190, 235), Vg.Col(225, 235, 245));
                for (var x = 0f; x < w + 400; x += 180)
                {
                    var px = Loop(x, scroll, 0.1f, w + 360, w);
                    var top = 70 + ((x * 3) % 40);
                    v.Tri(px - 110, 220, px, top, px + 110, 220, Vg.Col(120, 130, 160));
                    v.Tri(px - 30, top + 30, px, top, px + 30, top + 30, Vg.Col(245, 248, 255));
                }

                v.Rect(0, 210, w, Ground, Vg.Col(225, 232, 242));
                for (var x = 0f; x < w + 200; x += 95)
                {
                    var px = Loop(x + 30, scroll, 0.55f, w + 190, w);
                    v.Rect(px - 3, 205, px + 3, Ground, Vg.Col(100, 75, 55));
                    v.Tri(px - 20, 215, px, 165, px + 20, 215, Vg.Col(50, 100, 80));
                    v.Tri(px - 14, 190, px, 155, px + 14, 190, Vg.Col(60, 115, 90));
                    v.Line(px - 12, 186, px + 12, 186, Vg.Col(250, 250, 255), 2);
                }

                GroundBand(v, w, Vg.Col(240, 244, 250), Vg.Col(210, 220, 235));
                for (var i = 0; i < 30; i++)
                {
                    var y = ((t * (16 + (i % 4 * 5))) + (i * 37)) % H;
                    var x = ((i * 53) + (MathF.Sin(t + i) * 8)) % w;
                    v.Circle(x, y, 1.3f + (i % 3 * 0.5f), Vg.Col(255, 255, 255, 220));
                }

                break;

            case "swamp":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(150, 175, 160), Vg.Col(200, 215, 190));
                for (var x = 0f; x < w + 260; x += 120)
                {
                    var px = Loop(x, scroll, 0.2f, w + 240, w);
                    v.Rect(px - 5, 140, px + 5, 215, Vg.Col(80, 70, 60));
                    v.Curve(px, 150, px - 30, 160, px - 40, 200, Vg.Col(90, 120, 80), 3);
                    v.Curve(px, 150, px + 30, 160, px + 38, 196, Vg.Col(90, 120, 80), 3);
                    v.Circle(px, 140, 26, Vg.Col(70, 100, 70));
                }

                v.Rect(0, 205, w, Ground, Vg.Col(70, 100, 85));
                for (var x = 0f; x < w + 200; x += 100)
                {
                    var px = Loop(x + 20, scroll, 0.6f, w + 200, w);
                    v.Ellipse(px, 238, 30, 6, Vg.Col(80, 120, 110, 200));
                    v.Ellipse(px + 10, 236, 7, 3, Vg.Col(90, 160, 80));
                    v.Rect(px - 18, 214, px - 16, 236, Vg.Col(120, 100, 60));
                    v.Ellipse(px - 17, 212, 3, 7, Vg.Col(130, 90, 60));
                }

                GroundBand(v, w, Vg.Col(85, 115, 80), Vg.Col(110, 95, 70));
                for (var i = 0; i < 12; i++)
                {
                    var fx = ((i * 71) + (MathF.Sin((t * 0.7f) + i) * 20)) % w;
                    var fy = 150 + (MathF.Sin((t * 1.3f) + (i * 2)) * 40);
                    v.Circle(fx, fy, 1.6f, Vg.Col(220, 255, 120, (int)(120 + (100 * MathF.Sin((t * 3) + i)))));
                }

                break;

            case "desert":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(120, 180, 235), Vg.Col(250, 225, 180));
                for (var x = 0f; x < w + 400; x += 200)
                {
                    var px = Loop(x, scroll, 0.12f, w + 400, w);
                    v.Ellipse(px, 225, 150, 45, Vg.Col(225, 185, 120));
                }

                for (var x = 0f; x < w + 300; x += 150)
                {
                    var px = Loop(x + 60, scroll, 0.5f, w + 300, w);
                    v.Rect(px - 6, 180, px + 6, Ground, Vg.Col(90, 150, 80), Vg.Col(60, 110, 60), 1.2f);
                    v.Rect(px - 18, 196, px - 12, 214, Vg.Col(90, 150, 80), Vg.Col(60, 110, 60), 1);
                    v.Rect(px - 18, 212, px - 6, 218, Vg.Col(90, 150, 80));
                    v.Rect(px + 12, 190, px + 18, 206, Vg.Col(90, 150, 80), Vg.Col(60, 110, 60), 1);
                    v.Rect(px + 6, 204, px + 18, 210, Vg.Col(90, 150, 80));
                }

                GroundBand(v, w, Vg.Col(240, 205, 140), Vg.Col(220, 180, 115));
                for (var x = 0f; x < w + 120; x += 60)
                {
                    var px = Loop(x + 15, scroll, 1, w + 120, w);
                    v.Arc(px, Ground + 14, 10, 3, MathF.PI, MathF.Tau, Vg.Col(210, 170, 110), 1.2f);
                }

                break;

            case "volcano":
                Sky(dl, min, max, s, day * 0.6f, dusk, t, hour, Vg.Col(150, 110, 110), Vg.Col(240, 150, 100));
                for (var x = 0f; x < w + 500; x += 260)
                {
                    var px = Loop(x, scroll, 0.1f, w + 500, w);
                    v.Poly(new Vector2[] { new(px - 140, 225), new(px - 30, 80), new(px + 30, 80), new(px + 140, 225) }, Vg.Col(90, 60, 60));
                    v.Ellipse(px, 82, 30, 6, Vg.Col(255, 140, 50));
                    var puff = (t * 10) % 60;
                    v.Circle(px + (puff * 0.3f), 70 - puff, 10 + (puff * 0.3f), Vg.Col(120, 110, 110, (int)(150 - (puff * 2))));
                    v.Line(px - 10, 84, px - 30, 150, Vg.Col(255, 110, 40), 3);
                    v.Line(px + 12, 84, px + 24, 140, Vg.Col(255, 110, 40), 2.5f);
                }

                v.Rect(0, 210, w, Ground, Vg.Col(70, 50, 50));
                GroundBand(v, w, Vg.Col(80, 60, 55), Vg.Col(60, 45, 42));
                for (var x = 0f; x < w + 180; x += 90)
                {
                    var px = Loop(x + 25, scroll, 1, w + 180, w);
                    var glow = 0.6f + (0.4f * MathF.Sin((t * 2) + x));
                    v.Line(px - 14, Ground + 10, px + 6, Ground + 16, Vg.Col(255, 120, 40, (int)(200 * glow)), 2);
                    v.Line(px + 6, Ground + 16, px + 16, Ground + 12, Vg.Col(255, 120, 40, (int)(200 * glow)), 2);
                }

                for (var i = 0; i < 18; i++)
                {
                    var y = H - (((t * (14 + (i % 4 * 4))) + (i * 41)) % H);
                    var x = ((i * 67) + (MathF.Sin(t + i) * 10)) % w;
                    v.Circle(x, y, 1.4f, Vg.Col(255, 160, 60, 200));
                }

                break;

            case "sky":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(110, 170, 250), Vg.Col(220, 240, 255));
                for (var x = 0f; x < w + 300; x += 150)
                {
                    var px = Loop(x, scroll + (t * 6), 0.15f, w + 300, w);
                    var py = 60 + ((x * 7) % 80);
                    v.Ellipse(px, py, 40, 12, Vg.Col(255, 255, 255, 200));
                    v.Ellipse(px + 20, py - 6, 22, 10, Vg.Col(255, 255, 255, 200));
                }

                for (var x = 0f; x < w + 360; x += 180)
                {
                    var px = Loop(x + 70, scroll, 0.45f, w + 360, w);
                    var py = 160 + ((x * 3) % 30) + (MathF.Sin((t * 0.8f) + x) * 4);
                    v.Ellipse(px, py, 40, 8, Vg.Col(120, 190, 100));
                    v.Tri(px - 36, py + 2, px + 36, py + 2, px, py + 40, Vg.Col(150, 120, 90));
                    v.Circle(px - 10, py - 12, 10, Vg.Col(90, 165, 85));
                }

                v.Rect(0, 236, w, Ground, Vg.Col(240, 248, 255, 230));
                GroundBand(v, w, Vg.Col(245, 250, 255), Vg.Col(220, 232, 250));
                for (var x = 0f; x < w + 100; x += 50)
                {
                    var px = Loop(x, scroll, 1, w + 100, w);
                    v.Circle(px, Ground + 4, 14, Vg.Col(255, 255, 255));
                }

                break;

            case "starfall":
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(40, 50, 110), Vg.Col(90, 80, 150));
                for (var i = 0; i < 4; i++)
                {
                    var k = ((t * 0.35f) + (i * 0.27f)) % 1;
                    var sx = (Rand(i, 7) * w) + (k * 160);
                    var sy = 20 + (Rand(i, 8) * 80) + (k * 90);
                    var a = (int)(255 * MathF.Sin(k * MathF.PI));
                    v.Line(sx - 30, sy - 17, sx, sy, Vg.Col(255, 250, 220, a / 2), 2);
                    v.Circle(sx, sy, 2.2f, Vg.Col(255, 255, 240, a));
                }

                for (var x = 0f; x < w + 300; x += 150)
                {
                    var px = Loop(x, scroll, 0.15f, w + 300, w);
                    v.Ellipse(px, 228, 110, 50, Vg.Col(60, 70, 120));
                }

                GroundBand(v, w, Vg.Col(70, 85, 130), Vg.Col(95, 100, 150));
                for (var x = 0f; x < w + 160; x += 80)
                {
                    var px = Loop(x + 30, scroll, 1, w + 160, w);
                    var glow = 0.5f + (0.5f * MathF.Sin((t * 3) + x));
                    v.Star(px, Ground + 12, 3 + glow, Vg.Col(255, 240, 160, (int)(150 + (100 * glow))), t);
                }

                break;

            default: // meadow
                Sky(dl, min, max, s, day, dusk, t, hour, Vg.Col(130, 195, 245), Vg.Col(215, 240, 250));
                for (var x = 0f; x < w + 300; x += 150)
                {
                    var px = Loop(x, scroll, 0.15f, w + 300, w);
                    v.Ellipse(px, 225, 110, 55, Vg.Col(140, 200, 120));
                }

                for (var x = 0f; x < w + 240; x += 120)
                {
                    var px = Loop(x + 40, scroll, 0.5f, w + 240, w);
                    v.Circle(px, 228, 18, Vg.Col(90, 165, 85));
                    v.Circle(px + 16, 232, 14, Vg.Col(100, 175, 90));
                }

                GroundBand(v, w, Vg.Col(120, 190, 95), Vg.Col(205, 180, 120));
                for (var x = 0f; x < w + 120; x += 40)
                {
                    var px = Loop(x + 10, scroll, 1, w + 120, w);
                    var col = ((int)x / 40 % 3) switch { 0 => Vg.Col(255, 240, 120), 1 => Vg.Col(255, 170, 200), _ => Vg.Col(255, 255, 255) };
                    v.Line(px, Ground + 18, px, Ground + 10, Vg.Col(70, 140, 70), 1.2f);
                    v.Circle(px, Ground + 9, 2.6f, col);
                }

                break;
        }

        // Los sitios que reutilizan el dibujo de otro se tiñen de su color.
        Tint(dl, min, max, def?.Tint ?? SceneTint.None);

        // Luz de la hora (bajo tierra siempre hay penumbra y la luz de las antorchas; en la lluvia de estrellas, siempre es de noche).
        var underground = def?.Underground ?? place == "cave";
        var night = underground ? 0.35f : 1 - day;
        if (!underground && dusk > 0.01f)
            dl.AddRectFilled(min, max, Vg.Col(255, 120, 60, (int)(dusk * 45)));
        if (night > 0.01f)
            dl.AddRectFilled(min, max, Vg.Col(14, 18, 56, (int)(night * 130)));
    }


    /// <summary>Tiñe la escena (para los sitios que usan el dibujo de otro).</summary>
    private static void Tint(ImDrawListPtr dl, Vector2 min, Vector2 max, SceneTint tint)
    {
        var col = tint switch
        {
            SceneTint.Gold => Vg.Col(255, 210, 90, 40),
            SceneTint.Dark => Vg.Col(20, 30, 40, 90),
            SceneTint.Purple => Vg.Col(170, 90, 220, 50),
            SceneTint.Teal => Vg.Col(40, 200, 190, 45),
            SceneTint.Orange => Vg.Col(255, 130, 40, 55),
            SceneTint.Sunset => Vg.Col(255, 110, 80, 60),
            SceneTint.Blue => Vg.Col(90, 160, 255, 55),
            _ => 0u,
        };
        if (col != 0)
            dl.AddRectFilled(min, max, col);
    }
    /// <summary>Cielo con su color según la hora, estrellas de noche y sol o luna.</summary>
    private static void Sky(ImDrawListPtr dl, Vector2 min, Vector2 max, float s, float day, float dusk, float t, float hour, uint dayTop, uint dayBottom)
    {
        var top = Vg.Mix(Vg.Mix(Vg.Col(14, 18, 52), dayTop, day), Vg.Col(90, 80, 150), dusk * 0.7f);
        var bottom = Vg.Mix(Vg.Mix(Vg.Col(40, 44, 96), dayBottom, day), Vg.Col(250, 150, 100), dusk * 0.8f);
        var horizon = new Vector2(max.X, min.Y + (Ground * s));
        dl.AddRectFilledMultiColor(min, horizon, top, top, bottom, bottom);
        var w = (max.X - min.X) / s;
        var v = new Vg(dl, min, s);
        // Estrellas repartidas al azar (siempre en el mismo sitio) que parpadean.
        if (day < 0.9f)
        {
            for (var i = 0; i < 40; i++)
            {
                var x = Rand(i, 1) * w;
                var y = 6 + (Rand(i, 2) * 150);
                var tw = 0.5f + (0.5f * MathF.Sin((t * (1.5f + Rand(i, 3))) + (i * 1.7f)));
                var r = 0.8f + (Rand(i, 4) * 0.9f);
                v.Circle(x, y, r + (tw * 0.5f), Vg.Col(255, 255, 230, (int)((90 + (150 * tw)) * (1 - day))));
            }
        }

        // Sol de día y luna creciente de noche, cruzando el cielo con la hora.
        const float arcBase = 215f;
        if (hour is > 5.5f and < 19.5f)
        {
            var f = (hour - 5.5f) / 14f;
            var x = 30 + (f * (w - 60));
            var y = arcBase - (MathF.Sin(f * MathF.PI) * (arcBase - 45));
            var sun = Vg.Mix(Vg.Col(255, 150, 80), Vg.Col(255, 236, 140), day);
            v.Circle(x, y, 26, Vg.WithAlpha(sun, 0.25f));
            v.Circle(x, y, 18, sun);
        }
        else
        {
            var f = ((hour + 24 - 19.5f) % 24) / 10f;
            var x = 30 + (f * (w - 60));
            var y = arcBase - (MathF.Sin(f * MathF.PI) * (arcBase - 45));
            v.Circle(x, y, 22, Vg.Col(250, 245, 215, 30));
            v.Circle(x, y, 15, Vg.Col(250, 245, 215));
            v.Circle(x + 7, y - 5, 13, Vg.Mix(Vg.Col(14, 18, 52), top, 0.5f));
        }
    }


    /// <summary>Número «al azar» entre 0 y 1, siempre el mismo para el mismo i (para colocar estrellas sin que formen filas).</summary>
    private static float Rand(int i, int salt)
    {
        var x = MathF.Sin((i * 12.9898f) + (salt * 78.233f)) * 43758.5453f;
        return x - MathF.Floor(x);
    }
    /// <summary>Suelo con un camino.</summary>
    private static void GroundBand(Vg v, float w, uint grass, uint path)
    {
        v.Rect(0, Ground, w, H, grass);
        v.Rect(0, Ground + 24, w, Ground + 44, path);
    }

    private static void Torch(Vg v, ImDrawListPtr dl, Vector2 min, float s, float x, float y, float t)
    {
        var f = 0.85f + (0.15f * MathF.Sin((t * 9) + x));
        v.Circle(x, y - 10, 34 * f, Vg.Col(255, 170, 80, 40));
        v.Rect(x - 2, y - 4, x + 2, y + 18, Vg.Col(110, 80, 55));
        v.Ellipse(x, y - 9, 5 * f, 8 * f, Vg.Col(255, 190, 80));
        v.Ellipse(x, y - 7, 2.5f, 4, Vg.Col(255, 250, 200));
    }

    // ---------------- Criaturas ----------------

    /// <summary>Una criatura. Origen: entre sus pies. <paramref name="fade"/>: 1 = entera, 0 = desaparecida.</summary>
    public static void Enemy(Vg v, string kind, float t, float fade = 1, bool hurt = false)
    {
        int A(int a) => (int)(a * Math.Clamp(fade, 0, 1));
        var line = Vg.Col(60, 45, 55, A(255));
        var hop = MathF.Abs(MathF.Sin(t * 5)) * 4;
        var eye = Vg.Col(40, 30, 40, A(255));
        if (hurt)
            v.Origin += new Vector2(MathF.Sin(t * 60) * 2, 0);
        switch (kind)
        {
            case "slime":
                v.Ellipse(0, -14 - (hop * 0.5f), 20 + (hop * 0.4f), 15 - (hop * 0.3f), Vg.Col(120, 200, 140, A(235)), line, 1.4f);
                v.Circle(-6, -18 - (hop * 0.5f), 2.4f, eye);
                v.Circle(6, -18 - (hop * 0.5f), 2.4f, eye);
                v.Ellipse(-8, -24, 4, 2, Vg.Col(255, 255, 255, A(150)));
                break;
            case "bunny":
                v.Ellipse(-6, -44 - hop, 4, 12, Vg.Col(245, 240, 235, A(255)), line, 1.2f);
                v.Ellipse(6, -44 - hop, 4, 12, Vg.Col(245, 240, 235, A(255)), line, 1.2f);
                v.Ellipse(0, -18 - hop, 16, 15, Vg.Col(245, 240, 235, A(255)), line, 1.4f);
                v.Circle(-5, -22 - hop, 2, eye);
                v.Circle(5, -22 - hop, 2, eye);
                v.Circle(0, -16 - hop, 2, Vg.Col(240, 140, 150, A(255)));
                break;
            case "bee":
                var by = -40 + (MathF.Sin(t * 4) * 6);
                v.Ellipse(-6, by - 10, 8, 5, Vg.Col(230, 240, 255, A(180)), line, 1);
                v.Ellipse(6, by - 10, 8, 5, Vg.Col(230, 240, 255, A(180)), line, 1);
                v.Ellipse(0, by, 14, 10, Vg.Col(250, 210, 60, A(255)), line, 1.3f);
                v.Line(-3, by - 9, -3, by + 9, Vg.Col(60, 45, 40, A(255)), 3);
                v.Line(5, by - 8, 5, by + 8, Vg.Col(60, 45, 40, A(255)), 3);
                v.Circle(-9, by - 2, 1.8f, eye);
                break;
            case "shroom":
                v.Rect(-7, -22 - hop, 7, -hop, Vg.Col(245, 235, 215, A(255)), line, 1.2f);
                v.Ellipse(0, -26 - hop, 20, 13, Vg.Col(200, 80, 70, A(255)), line, 1.4f);
                v.Circle(-7, -30 - hop, 3, Vg.Col(255, 255, 255, A(255)));
                v.Circle(6, -32 - hop, 2.5f, Vg.Col(255, 255, 255, A(255)));
                v.Circle(-3, -12 - hop, 1.6f, eye);
                v.Circle(3, -12 - hop, 1.6f, eye);
                break;
            case "wolf":
                v.Ellipse(4, -20, 22, 11, Vg.Col(150, 150, 165, A(255)), line, 1.4f);
                v.Circle(-18, -28, 10, Vg.Col(160, 160, 175, A(255)), line, 1.3f);
                v.Tri(-24, -36, -21, -46, -16, -36, Vg.Col(150, 150, 165, A(255)), line, 1);
                v.Ellipse(-27, -26, 6, 4, Vg.Col(170, 170, 185, A(255)), line, 1);
                v.Circle(-19, -30, 1.8f, eye);
                v.Line(-6, -10, -6, 0, line, 3);
                v.Line(14, -10, 14, 0, line, 3);
                v.Curve(26, -22, 36, -30, 34, -40, Vg.Col(150, 150, 165, A(255)), 4);
                break;
            case "crab":
                v.Ellipse(0, -14 - (hop * 0.3f), 18, 11, Vg.Col(230, 100, 80, A(255)), line, 1.4f);
                v.Circle(-20, -22, 7, Vg.Col(230, 100, 80, A(255)), line, 1.2f);
                v.Circle(20, -22, 7, Vg.Col(230, 100, 80, A(255)), line, 1.2f);
                v.Line(-5, -24, -5, -30, line, 1.4f);
                v.Line(5, -24, 5, -30, line, 1.4f);
                v.Circle(-5, -31, 2.2f, eye);
                v.Circle(5, -31, 2.2f, eye);
                break;
            case "bird":
                var fy = -50 + (MathF.Sin(t * 3) * 8);
                var flap = MathF.Sin(t * 12) * 10;
                v.Ellipse(0, fy, 14, 9, Vg.Col(240, 240, 245, A(255)), line, 1.3f);
                v.Tri(-4, fy, -20, fy - 8 - flap, 6, fy - 2, Vg.Col(220, 220, 230, A(255)), line, 1);
                v.Tri(-14, fy - 2, -22, fy + 1, -14, fy + 3, Vg.Col(250, 180, 70, A(255)));
                v.Circle(-8, fy - 3, 1.6f, eye);
                break;
            case "bat":
                var ay = -60 + (MathF.Sin(t * 5) * 6);
                var w = MathF.Sin(t * 16) * 8;
                v.Tri(-4, ay, -26, ay - 8 + w, -16, ay + 6, Vg.Col(90, 70, 110, A(255)), line, 1);
                v.Tri(4, ay, 26, ay - 8 + w, 16, ay + 6, Vg.Col(90, 70, 110, A(255)), line, 1);
                v.Circle(0, ay, 8, Vg.Col(110, 85, 130, A(255)), line, 1.2f);
                v.Circle(-3, ay - 1, 1.6f, Vg.Col(255, 220, 120, A(255)));
                v.Circle(3, ay - 1, 1.6f, Vg.Col(255, 220, 120, A(255)));
                break;
            case "golem":
                v.Rect(-18, -50, 18, -10, Vg.Col(140, 130, 125, A(255)), line, 1.5f);
                v.Rect(-12, -64, 12, -48, Vg.Col(155, 145, 140, A(255)), line, 1.4f);
                v.Rect(-28, -46, -18, -22, Vg.Col(140, 130, 125, A(255)), line, 1.2f);
                v.Rect(18, -46, 28, -22, Vg.Col(140, 130, 125, A(255)), line, 1.2f);
                v.Rect(-14, -10, -4, 0, Vg.Col(130, 120, 115, A(255)), line, 1.2f);
                v.Rect(4, -10, 14, 0, Vg.Col(130, 120, 115, A(255)), line, 1.2f);
                v.Circle(-5, -57, 2, Vg.Col(120, 220, 255, A(255)));
                v.Circle(5, -57, 2, Vg.Col(120, 220, 255, A(255)));
                break;
            case "ghost":
                var gy = -30 + (MathF.Sin(t * 2.5f) * 5);
                v.Ellipse(0, gy - 8, 16, 18, Vg.Col(235, 240, 255, A(200)), Vg.Col(150, 160, 200, A(220)), 1.3f);
                v.Tri(-16, gy, -10, gy + 16, -4, gy + 2, Vg.Col(235, 240, 255, A(200)));
                v.Tri(-4, gy + 2, 2, gy + 16, 8, gy + 2, Vg.Col(235, 240, 255, A(200)));
                v.Tri(8, gy + 2, 14, gy + 14, 16, gy, Vg.Col(235, 240, 255, A(200)));
                v.Ellipse(-5, gy - 10, 2.5f, 3.5f, eye);
                v.Ellipse(5, gy - 10, 2.5f, 3.5f, eye);
                break;
            case "frog":
            {
                var jy = -hop * 1.5f;
                v.Ellipse(0, -14 + jy, 18, 13, Vg.Col(110, 190, 90, A(255)), line, 1.4f);
                v.Circle(-8, -26 + jy, 6, Vg.Col(110, 190, 90, A(255)), line, 1.2f);
                v.Circle(8, -26 + jy, 6, Vg.Col(110, 190, 90, A(255)), line, 1.2f);
                v.Circle(-8, -26 + jy, 2.4f, eye);
                v.Circle(8, -26 + jy, 2.4f, eye);
                v.Arc(0, -14 + jy, 8, 4, 0.2f, MathF.PI - 0.2f, line, 1.2f);
                v.Ellipse(-14, -2 + jy, 7, 3, Vg.Col(90, 170, 80, A(255)), line, 1);
                v.Ellipse(14, -2 + jy, 7, 3, Vg.Col(90, 170, 80, A(255)), line, 1);
                break;
            }

            case "scorpion":
            {
                var body = Vg.Col(190, 120, 60, A(255));
                v.Ellipse(0, -10, 18, 8, body, line, 1.3f);
                for (var i = -1; i <= 1; i++)
                {
                    v.Line(i * 8, -6, (i * 8) - 6, 0, line, 1.4f);
                    v.Line(i * 8, -6, (i * 8) + 6, 0, line, 1.4f);
                }

                var sting = MathF.Sin(t * 4) * 3;
                v.Curve(14, -12, 30, -24, 18 + sting, -40, body, 5);
                v.Tri(18 + sting, -40, 12 + sting, -46, 22 + sting, -46, Vg.Col(90, 50, 30, A(255)));
                v.Circle(-22, -12, 5, body, line, 1.1f);
                v.Line(-26, -16, -30, -12, line, 1.4f);
                v.Circle(-8, -12, 1.6f, eye);
                v.Circle(-3, -12, 1.6f, eye);
                break;
            }

            case "salamander":
            {
                var wig = MathF.Sin(t * 6) * 3;
                var body = Vg.Col(240, 110, 60, A(255));
                v.Curve(14, -8, 28, -4 + wig, 36, -14 - wig, body, 6);
                v.Ellipse(0, -10, 16, 8, body, line, 1.3f);
                v.Circle(-16, -14, 8, body, line, 1.2f);
                v.Circle(-18, -16, 1.8f, eye);
                v.Circle(-4, -14, 2, Vg.Col(255, 220, 80, A(255)));
                v.Circle(6, -12, 2, Vg.Col(255, 220, 80, A(255)));
                var f = 0.8f + (0.2f * MathF.Sin(t * 10));
                v.Ellipse(36, -20 - wig, 4 * f, 7 * f, Vg.Col(255, 200, 60, A(220)));
                break;
            }

            case "drake":
            {
                var wing = MathF.Sin(t * 5) * 8;
                var dy = -36 + (MathF.Sin(t * 2.5f) * 4);
                var body = Vg.Col(110, 90, 200, A(255));
                v.Tri(-4, dy - 6, -26, dy - 26 - wing, -16, dy + 2, Vg.Col(160, 140, 230, A(230)), line, 1.1f);
                v.Tri(4, dy - 6, 26, dy - 26 - wing, 16, dy + 2, Vg.Col(160, 140, 230, A(230)), line, 1.1f);
                v.Ellipse(0, dy, 14, 11, body, line, 1.4f);
                v.Curve(10, dy + 6, 22, dy + 14, 30, dy + 6, body, 4);
                v.Circle(-12, dy - 10, 8, body, line, 1.2f);
                v.Tri(-16, dy - 16, -14, dy - 24, -10, dy - 17, Vg.Col(250, 230, 160, A(255)));
                v.Circle(-14, dy - 11, 1.8f, eye);
                v.Ellipse(0, dy + 4, 7, 5, Vg.Col(230, 210, 160, A(255)));
                break;
            }

            default: // yeti
                v.Ellipse(0, -30, 22, 28, Vg.Col(245, 248, 255, A(255)), Vg.Col(150, 160, 190, A(255)), 1.5f);
                v.Ellipse(0, -40, 12, 10, Vg.Col(170, 190, 220, A(255)));
                v.Circle(-5, -42, 2, eye);
                v.Circle(5, -42, 2, eye);
                v.Rect(-4, -34, 4, -32, Vg.Col(80, 90, 120, A(255)));
                v.Ellipse(-24, -26, 7, 12, Vg.Col(245, 248, 255, A(255)), Vg.Col(150, 160, 190, A(255)), 1.2f);
                v.Ellipse(24, -26, 7, 12, Vg.Col(245, 248, 255, A(255)), Vg.Col(150, 160, 190, A(255)), 1.2f);
                break;
        }
    }

    /// <summary>Lo que hace cada rol al pelear, entre el moogle (<paramref name="from"/>) y la criatura (<paramref name="to"/>). <paramref name="k"/>: 0-1.</summary>
    public static void RoleEffect(Vg v, Role role, Vector2 from, Vector2 to, float k, float t)
    {
        switch (role)
        {
            case Role.Tank:
                var a = (int)(200 * MathF.Sin(k * MathF.PI));
                v.Arc(from.X + 22, from.Y - 30, 14, 26, -1.2f, 1.2f, Vg.Col(140, 190, 255, a), 4);
                if (k > 0.5f)
                    v.Star(to.X - 10, to.Y - 30, 7 * (1 - k) * 2, Vg.Col(255, 240, 150), t);
                break;
            case Role.Healer:
                for (var i = 0; i < 5; i++)
                {
                    var y = from.Y - 20 - (k * 50) - (i * 6);
                    v.Star(from.X - 14 + (i * 7), y, 3, Vg.Col(140, 255, 170, (int)(230 * (1 - k))), t + i);
                }

                if (k > 0.4f)
                    v.Circle(Vector2.Lerp(from, to, (k - 0.4f) / 0.6f).X, to.Y - 28, 6, Vg.Col(255, 250, 200));
                break;
            case Role.Melee:
                if (k > 0.3f)
                    v.Arc(to.X - 6, to.Y - 28, 22, 22, -2.2f + (k * 1.5f), -0.6f + (k * 1.5f), Vg.Col(255, 255, 255, (int)(255 * (1 - k))), 4);
                break;
            case Role.Ranged:
                var p = Vector2.Lerp(from + new Vector2(16, -30), to + new Vector2(-8, -28), k);
                v.Line(p.X - 14, p.Y, p.X, p.Y, Vg.Col(140, 100, 60), 2);
                v.Tri(p.X, p.Y - 3, p.X + 6, p.Y, p.X, p.Y + 3, Vg.Col(200, 200, 210));
                break;
            default:
                var q = Vector2.Lerp(from + new Vector2(16, -36), to + new Vector2(-6, -28), k);
                v.Circle(q.X, q.Y, 9, Vg.Col(190, 120, 255, 90));
                v.Circle(q.X, q.Y, 5, Vg.Col(230, 190, 255));
                break;
        }
    }
}
