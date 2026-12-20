using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Los fondos: los de siempre y los de cada zona de Eorzea (dos escenas por zona).</summary>
public static partial class ScenePainter
{
    private static void DrawClassic(Ctx c, string id)
    {
        var vg = c.Vg;
        switch (id)
        {
            case "bg_meadow":
                Sky(c, Vg.Col(130, 195, 245), Vg.Col(200, 230, 250));
                Clouds(c, 40, Vg.Col(255, 255, 255, 230));
                Hills(c, F, Vg.Col(140, 200, 110), Vg.Col(120, 185, 95));
                c.Band(F, H, Vg.Col(110, 180, 90));
                for (var i = 0; i < 14; i++)
                {
                    var x = (i * 37 % (int)c.W) + 10;
                    var y = F + 10 + (i * 13 % 60);
                    var petal = i % 3 == 0 ? Vg.Col(255, 240, 120) : i % 3 == 1 ? Vg.Col(255, 170, 200) : Vg.Col(255, 255, 255);
                    vg.Circle(x, y, 3, petal);
                    vg.Circle(x, y, 1.2f, Vg.Col(240, 160, 60));
                }

                break;
            case "bg_snow":
                Sky(c, Vg.Col(160, 185, 220), Vg.Col(220, 230, 245));
                Hills(c, F, Vg.Col(235, 240, 250), Vg.Col(215, 225, 240));
                c.Band(F, H, Vg.Col(245, 248, 255));
                for (var i = 0; i < 3; i++)
                    Pine(c, 40 + (i * 120), F - 4, 70, Vg.Col(60, 120, 90), true);
                Snow(c);
                break;
            case "bg_beach":
                Sky(c, Vg.Col(90, 180, 240), Vg.Col(190, 230, 250));
                Clouds(c, 40, Vg.Col(255, 255, 255, 200), 0.6f);
                Sea(c, F - 34, F, Vg.Col(60, 150, 210));
                c.Band(F, H, Vg.Col(240, 215, 160));
                Palm(c, c.W - 50, F + 30, 120);
                break;
            case "bg_night":
                Sky(c, Vg.Col(20, 24, 60), Vg.Col(50, 50, 100));
                Hills(c, F, Vg.Col(40, 60, 70), Vg.Col(30, 50, 60));
                c.Band(F, H, Vg.Col(40, 70, 60));
                for (var i = 0; i < 6; i++)
                {
                    var t = (c.T * 0.3f) + (i * 1.7f);
                    var x = ((i * 70) + (MathF.Sin(t) * 30) + 20) % c.W;
                    var y = F - 40 + (MathF.Cos(t * 1.3f) * 25);
                    c.Light(x, y, 2, Vg.Col(220, 255, 120));
                }

                break;
            case "bg_crystal":
                c.Grad(0, F, Vg.Col(60, 40, 110), Vg.Col(130, 90, 180));
                c.Band(F, H, Vg.Col(80, 60, 130));
                for (var i = 0; i < 7; i++)
                {
                    var x = 20 + (i * 60 % (int)c.W);
                    var hgt = 50 + (i * 23 % 60);
                    var glow = 0.6f + (0.4f * MathF.Sin((c.T * 1.5f) + i));
                    var col = Vg.Hsv(0.55f + (i * 0.05f), 0.45f, 0.7f + (0.3f * glow), 220);
                    vg.Poly(new Vector2[] { new(x - 10, F), new(x - 6, F - hgt), new(x, F - hgt - 14), new(x + 6, F - hgt), new(x + 10, F) }, col, Vg.Col(255, 255, 255, 120), 1);
                    c.Light(x, F - hgt, 3, col);
                }

                break;
            case "bg_saucer":
                c.Grad(0, F, Vg.Col(70, 30, 80), Vg.Col(120, 50, 100));
                for (var i = 0; i < 18; i++)
                {
                    var on = ((int)(c.T * 4) + i) % 3 == 0;
                    vg.Circle(10 + (i * c.W / 18), 14, 4, on ? Vg.Col(255, 230, 120) : Vg.Col(140, 90, 60));
                }

                vg.Circle(c.W / 2, 90, 46, Vg.Col(240, 190, 60), Vg.Col(180, 120, 30), 3);
                vg.Star(c.W / 2, 90, 30, Vg.Col(255, 240, 160), c.T * 0.3f);
                c.Band(F, H, Vg.Col(150, 40, 60));
                for (var x = 0f; x < c.W; x += 30)
                    vg.Rect(x, F, x + 15, H, Vg.Col(170, 50, 70));
                break;
            default:
                // Casa de moogle: pared de madera con tablones, ventana al exterior y suelo de madera.
                c.Band(0, F, Vg.Col(236, 214, 180));
                for (var x = 0f; x < c.W; x += 34)
                    vg.Line(x, 0, x, F, Vg.Col(214, 188, 150), 1.5f);
                c.Band(F - 10, F, Vg.Col(170, 115, 70));
                c.Band(F, H, Vg.Col(200, 150, 100));
                for (var x = 0f; x < c.W + 12; x += 40)
                    vg.Line(x, F, x - 12, H, Vg.Col(175, 125, 80), 1.2f);
                break;
        }
    }

    private static void DrawPlace(Ctx c, string place, bool b)
    {
        var vg = c.Vg;
        var w = c.W;
        switch (place)
        {
            // ---------- Zona moogle: nubes, islas flotantes y casitas con pompón ----------
            case "moghome":
                Sky(c, Vg.Col(170, 200, 250), Vg.Col(250, 225, 240));
                Clouds(c, 30, Vg.Col(255, 255, 255, 235), 0.5f);
                if (!b)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var x = 60 + (i * (w - 120) / 2);
                        var y = 90 + (i % 2 * 30) + (MathF.Sin((c.T * 0.6f) + i) * 4);
                        vg.Tri(x - 34, y, x + 34, y, x, y + 40, Vg.Col(150, 120, 100));
                        vg.Ellipse(x, y, 36, 8, Vg.Col(130, 200, 120));
                        MogHut(c, x, y - 2, 0.55f);
                    }

                    for (var i = 0; i < 6; i++)
                        vg.Ellipse((i * w / 5) + 10, F + 6, 46, 16, Vg.Col(255, 255, 255, 220));
                }
                else
                {
                    // Árbol de pompones gigante.
                    var x = w * 0.5f;
                    vg.Rect(x - 12, F - 120, x + 12, F, Vg.Col(150, 105, 70));
                    vg.Circle(x, F - 140, 60, Vg.Col(120, 190, 110));
                    vg.Circle(x - 45, F - 115, 38, Vg.Col(110, 180, 100));
                    vg.Circle(x + 45, F - 112, 40, Vg.Col(115, 185, 105));
                    for (var i = 0; i < 9; i++)
                    {
                        var a = i * 0.7f;
                        var px = x + (MathF.Cos(a) * (30 + (i * 5)));
                        var py = F - 130 + (MathF.Sin(a * 1.3f) * 35) + (MathF.Sin(c.T * 2 + i) * 1.5f);
                        vg.Circle(px, py, 6, Vg.Col(230, 68, 60), Vg.Col(160, 40, 40), 1);
                        c.Light(px, py, 2, Vg.Col(255, 140, 120));
                    }

                    MogHut(c, 70, F, 0.9f);
                    MogHut(c, w - 70, F, 0.8f);
                }

                c.Band(F, H, Vg.Col(140, 205, 130));
                for (var i = 0; i < 7; i++)
                    vg.Ellipse((i * w / 6) + 15, H - 10, 34, 12, Vg.Col(255, 255, 255, 200));
                break;

            // ---------- Barrio residencial junto al mar ----------
            case "mist":
                Sky(c, Vg.Col(110, 180, 240), Vg.Col(200, 230, 250));
                Ground(c, Vg.Col(120, 185, 100), Vg.Col(105, 165, 88));
                Clouds(c, 35, Vg.Col(255, 255, 255, 220));
                if (!b)
                {
                    Sea(c, F - 60, F, Vg.Col(60, 140, 200));
                    vg.Poly(new Vector2[] { new(w * 0.45f, F), new(w * 0.55f, F - 70), new(w, F - 90), new(w, F) }, Vg.Col(150, 140, 120));
                    vg.Poly(new Vector2[] { new(w * 0.55f, F - 70), new(w, F - 90), new(w, F - 80), new(w * 0.57f, F - 62) }, Vg.Col(110, 175, 95));
                    for (var i = 0; i < 3; i++)
                        House(c, (w * 0.62f) + (i * 50), F - 68 - (i * 6), 36, 30, Vg.Col(245, 240, 228), Vg.Col(196, 70, 60), 18);
                    // Faro.
                    var lx = w * 0.18f;
                    vg.Poly(new Vector2[] { new(lx - 12, F - 40), new(lx + 12, F - 40), new(lx + 7, F - 130), new(lx - 7, F - 130) }, Vg.Col(245, 245, 240), Vg.Col(170, 170, 160), 1);
                    vg.Rect(lx - 11, F - 90, lx + 11, F - 80, Vg.Col(200, 60, 50));
                    vg.Rect(lx - 9, F - 145, lx + 9, F - 130, Vg.Col(250, 230, 150));
                    c.Light(lx, F - 138, 6, Vg.Col(255, 230, 140));
                    vg.Ellipse(lx, F - 40, 30, 8, Vg.Col(150, 140, 120));
                }
                else
                {
                    Sea(c, F - 40, F - 10, Vg.Col(60, 140, 200));
                    House(c, w * 0.7f, F, 130, 110, Vg.Col(245, 240, 228), Vg.Col(196, 70, 60), 50);
                    vg.Rect((w * 0.7f) - 14, F - 50, (w * 0.7f) + 14, F, Vg.Col(140, 90, 60));
                    Lantern(c, (w * 0.7f) - 24, F - 60, Vg.Col(255, 200, 110));
                    for (var x = 0f; x < w * 0.5f; x += 14)
                        vg.Rect(x, F - 26, x + 7, F, Vg.Col(250, 250, 245), Vg.Col(190, 190, 180), 1);
                    vg.Line(0, F - 20, w * 0.5f, F - 20, Vg.Col(250, 250, 245), 3);
                }

                break;

            // ---------- Barrio residencial del bosque con lavanda ----------
            case "lavender":
                Sky(c, Vg.Col(150, 200, 235), Vg.Col(215, 235, 240));
                Ground(c, Vg.Col(110, 160, 90), Vg.Col(95, 140, 78));
                if (!b)
                {
                    for (var i = 0; i < 6; i++)
                        Tree(c, (i * w / 5) + 10, F - 30, 70 + (i % 3 * 12), Vg.Col(70, 130, 70), Vg.Col(110, 80, 55));
                    House(c, w * 0.5f, F - 20, 70, 50, Vg.Col(210, 180, 140), Vg.Col(90, 130, 80), 30);
                    c.Band(F - 30, F, Vg.Col(140, 110, 190));
                    for (var x = 0f; x < w; x += 10)
                        vg.Circle(x, F - 26 + ((int)x % 3 * 3), 3, Vg.Col(170, 130, 220));
                }
                else
                {
                    Tree(c, w * 0.15f, F, 120, Vg.Col(80, 140, 75), Vg.Col(110, 80, 55));
                    vg.Rect(w * 0.4f, F - 120, w, F, Vg.Col(190, 150, 110), Vg.Col(140, 100, 70), 1.5f);
                    for (var y = F - 110; y < F; y += 14)
                        vg.Line(w * 0.4f, y, w, y, Vg.Col(160, 120, 85), 1.2f);
                    vg.Tri((w * 0.4f) - 10, F - 120, w + 10, F - 120, w * 0.7f, F - 170, Vg.Col(90, 130, 80));
                    Lantern(c, w * 0.5f, F - 80, Vg.Col(255, 190, 100));
                    Lantern(c, w * 0.9f, F - 80, Vg.Col(255, 190, 100));
                    for (var i = 0; i < 3; i++)
                    {
                        var px = (w * 0.47f) + (i * 40);
                        vg.Rect(px - 8, F - 14, px + 8, F, Vg.Col(170, 100, 70), Vg.Col(120, 70, 50), 1);
                        for (var k = 0; k < 5; k++)
                            vg.Circle(px - 6 + (k * 3), F - 18 - (k % 2 * 5), 2.4f, Vg.Col(160, 120, 220));
                    }
                }

                break;

            // ---------- Barrio residencial del desierto ----------
            case "goblet":
                Sky(c, Vg.Col(120, 180, 235), Vg.Col(250, 220, 170));
                Ground(c, Vg.Col(230, 200, 150), Vg.Col(210, 180, 130), 30, 0);
                if (!b)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var x = (i * w / 2.4f) + 30;
                        vg.Poly(new Vector2[] { new(x - 50, F), new(x - 40, F - 90 - (i * 15)), new(x + 40, F - 95 - (i * 15)), new(x + 55, F) }, Vg.Col(200, 110, 70));
                        vg.Rect(x - 40, F - 95 - (i * 15), x + 40, F - 88 - (i * 15), Vg.Col(170, 90, 60));
                    }

                    for (var i = 0; i < 3; i++)
                    {
                        var x = (w * 0.3f) + (i * 60);
                        vg.Rect(x - 18, F - 40, x + 18, F, Vg.Col(225, 185, 135), Vg.Col(180, 140, 95), 1);
                        vg.Ellipse(x, F - 40, 18, 10, Vg.Col(210, 165, 115));
                        c.Light(x, F - 22, 3, Vg.Col(255, 200, 110));
                    }

                    Cactus(c, w - 40, F + 10);
                }
                else
                {
                    vg.Rect(0, F - 110, w, F, Vg.Col(225, 185, 135), Vg.Col(180, 140, 95), 1);
                    for (var i = 0; i < 3; i++)
                    {
                        var x = (i + 0.5f) * w / 3;
                        vg.Ellipse(x, F - 60, 26, 36, Vg.Col(120, 80, 60));
                        vg.Rect(x - 26, F - 60, x + 26, F, Vg.Col(120, 80, 60));
                    }

                    // Toldos de tela.
                    for (var i = 0; i < 4; i++)
                    {
                        var col = i % 2 == 0 ? Vg.Col(220, 90, 60) : Vg.Col(240, 200, 90);
                        vg.Poly(new Vector2[] { new(i * w / 4, F - 120), new((i + 1) * w / 4, F - 120), new(((i + 1) * w / 4) - 6, F - 100), new((i * w / 4) + 6, F - 100) }, col);
                    }

                    Lantern(c, w * 0.33f, F - 80, Vg.Col(255, 180, 80));
                    Lantern(c, w * 0.66f, F - 80, Vg.Col(255, 180, 80));
                    Palm(c, w - 30, F + 10, 110);
                }

                break;

            // ---------- Barrio residencial de estilo oriental ----------
            case "shirogane":
                Sky(c, Vg.Col(140, 190, 240), Vg.Col(240, 220, 230));
                Ground(c, Vg.Col(200, 190, 160), Vg.Col(180, 170, 140), 30, 6);
                if (!b)
                {
                    Sea(c, F - 50, F, Vg.Col(70, 150, 200));
                    for (var i = 0; i < 3; i++)
                        Pagoda(c, (w * 0.55f) + (i * 55), F - 10, 0.55f, Vg.Col(60, 60, 70), Vg.Col(245, 235, 220));
                    Sakura(c, w * 0.15f, F + 5, 80);
                    vg.Curve(w * 0.3f, F, w * 0.4f, F - 30, w * 0.5f, F, Vg.Col(190, 60, 50), 4);
                }
                else
                {
                    Sakura(c, w * 0.25f, F, 120);
                    // Linterna de piedra y estanque.
                    var lx = w * 0.7f;
                    vg.Rect(lx - 4, F - 50, lx + 4, F, Vg.Col(150, 150, 145));
                    vg.Rect(lx - 12, F - 66, lx + 12, F - 50, Vg.Col(170, 170, 165), Vg.Col(120, 120, 115), 1);
                    vg.Tri(lx - 18, F - 66, lx + 18, F - 66, lx, F - 80, Vg.Col(140, 140, 135));
                    c.Light(lx, F - 58, 4, Vg.Col(255, 210, 130));
                    vg.Ellipse(w * 0.55f, F + 30, 60, 14, Vg.Col(90, 160, 190));
                    for (var i = 0; i < 2; i++)
                    {
                        var a = (c.T * 0.8f) + (i * 3);
                        vg.Ellipse((w * 0.55f) + (MathF.Cos(a) * 35), F + 30 + (MathF.Sin(a) * 6), 6, 3, i == 0 ? Vg.Col(250, 140, 60) : Vg.Col(250, 250, 250));
                    }
                }

                Petals(c, Vg.Col(255, 190, 210));
                break;

            // ---------- Barrio residencial nevado y señorial ----------
            case "empyreum":
                Sky(c, Vg.Col(150, 175, 215), Vg.Col(215, 225, 240));
                Ground(c, Vg.Col(235, 238, 245), Vg.Col(205, 210, 222), 26, 0);
                if (!b)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i * w / 3.5f) + 30;
                        Manor(c, x, F - 10, 0.7f + (i % 2 * 0.2f));
                    }

                    Clouds(c, 160, Vg.Col(255, 255, 255, 160), 0.4f);
                }
                else
                {
                    // Plaza con fuente y farolas.
                    Manor(c, w * 0.25f, F - 20, 1.1f);
                    Manor(c, w * 0.8f, F - 20, 1f);
                    vg.Ellipse(w * 0.5f, F + 20, 50, 12, Vg.Col(190, 195, 210), Vg.Col(140, 145, 160), 1.5f);
                    vg.Rect((w * 0.5f) - 6, F - 20, (w * 0.5f) + 6, F + 18, Vg.Col(200, 205, 220));
                    vg.Ellipse(w * 0.5f, F - 20, 20, 6, Vg.Col(140, 180, 220));
                    LampPost(c, w * 0.12f, F + 30, 80);
                    LampPost(c, w * 0.88f, F + 30, 80);
                }

                Snow(c, 30);
                break;

            // ---------- Ciudad portuaria de piedra blanca ----------
            case "limsa":
                Sky(c, Vg.Col(100, 175, 240), Vg.Col(200, 230, 250));
                Boards(c, Vg.Col(170, 120, 75));
                Clouds(c, 30, Vg.Col(255, 255, 255, 220));
                if (!b)
                {
                    Sea(c, F - 40, F, Vg.Col(50, 130, 200));
                    for (var i = 0; i < 5; i++)
                    {
                        var x = (i * w / 4.5f) + 20;
                        var h = 80 + (i * 37 % 70);
                        vg.Rect(x - 16, F - 40 - h, x + 16, F - 40, Vg.Col(240, 236, 225), Vg.Col(190, 185, 170), 1);
                        vg.Tri(x - 20, F - 40 - h, x + 20, F - 40 - h, x, F - 40 - h - 22, Vg.Col(60, 110, 180));
                        c.Light(x, F - 40 - (h * 0.6f), 3, Vg.Col(255, 210, 120));
                    }

                    Sail(c, w * 0.75f, F - 30, 1f);
                    Gulls(c);
                }
                else
                {
                    // Cubierta de barco.
                    Sea(c, F - 80, F, Vg.Col(50, 130, 200));
                    Sail(c, w * 0.35f, F, 1.8f);
                    vg.Rect(0, F - 26, w, F - 20, Vg.Col(140, 90, 55));
                    for (var x = 10f; x < w; x += 24)
                        vg.Rect(x, F - 20, x + 5, F, Vg.Col(150, 100, 60));
                    vg.Ellipse(w * 0.82f, F + 20, 14, 18, Vg.Col(160, 110, 65), Vg.Col(110, 75, 45), 1.4f);
                    Lantern(c, w * 0.7f, F - 50, Vg.Col(255, 200, 110));
                    Gulls(c);
                }

                break;

            // ---------- Ciudad del bosque ----------
            case "gridania":
                Sky(c, Vg.Col(150, 200, 225), Vg.Col(215, 235, 220));
                Ground(c, Vg.Col(100, 150, 85), Vg.Col(85, 130, 72));
                if (!b)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i * w / 3) + 10;
                        vg.Rect(x - 18, 0, x + 18, F, Vg.Col(110, 80, 55), Vg.Col(80, 58, 40), 1);
                        vg.Circle(x, 20, 60, Vg.Col(70, 130, 70));
                    }

                    vg.Curve(0, F - 70, w * 0.5f, F - 90, w, F - 70, Vg.Col(150, 110, 70), 6);
                    // Cascada.
                    vg.Rect(w * 0.55f, F - 120, (w * 0.55f) + 26, F, Vg.Col(170, 215, 240, 220));
                    for (var i = 0; i < 4; i++)
                        vg.Line((w * 0.55f) + 4 + (i * 6), F - 120 + ((c.T * 60 + (i * 20)) % 120), (w * 0.55f) + 4 + (i * 6), F - 110 + ((c.T * 60 + (i * 20)) % 120), Vg.Col(255, 255, 255, 200), 1.5f);
                    Lantern(c, w * 0.3f, F - 60, Vg.Col(255, 220, 140));
                }
                else
                {
                    vg.Ellipse(w * 0.5f, 10, w * 0.7f, 60, Vg.Col(70, 130, 70));
                    for (var i = 0; i < 3; i++)
                    {
                        var x = (i + 0.5f) * w / 3;
                        vg.Rect(x - 34, F - 50, x + 34, F, Vg.Col(170, 125, 80), Vg.Col(120, 85, 55), 1.2f);
                        vg.Poly(new Vector2[] { new(x - 40, F - 50), new(x + 40, F - 50), new(x + 30, F - 72), new(x - 30, F - 72) }, i % 2 == 0 ? Vg.Col(200, 170, 100) : Vg.Col(120, 160, 90));
                        Lantern(c, x, F - 88, Vg.Col(255, 220, 140));
                    }
                }

                break;

            // ---------- Ciudad del desierto, dorada ----------
            case "uldah":
                Sky(c, Vg.Col(110, 170, 235), Vg.Col(250, 215, 160));
                Ground(c, Vg.Col(225, 195, 140), Vg.Col(200, 170, 120), 34, 0);
                if (!b)
                {
                    vg.Rect(0, F - 70, w, F, Vg.Col(215, 180, 125), Vg.Col(170, 135, 90), 1);
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i * w / 3.2f) + 30;
                        var h = 60 + (i * 29 % 50);
                        vg.Rect(x - 20, F - 70 - h, x + 20, F - 70, Vg.Col(225, 190, 135), Vg.Col(170, 135, 90), 1);
                        vg.Ellipse(x, F - 70 - h, 20, 22, Vg.Col(240, 195, 70), Vg.Col(190, 145, 40), 1.2f);
                        c.Light(x, F - 70 - (h * 0.5f), 3, Vg.Col(255, 200, 110));
                    }
                }
                else
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i + 0.5f) * w / 4;
                        vg.Rect(x - 6, F - 130, x + 6, F, Vg.Col(225, 190, 135));
                        vg.Arc(x + (w / 8), F - 110, w / 8, 30, MathF.PI, MathF.Tau, Vg.Col(225, 190, 135), 8);
                        Lantern(c, x + (w / 8), F - 85, Vg.Col(255, 180, 80));
                    }

                    vg.Rect(w * 0.2f, F - 4, w * 0.8f, F + 4, Vg.Col(170, 40, 50));
                    for (var i = 0; i < 6; i++)
                        vg.Circle((w * 0.3f) + (i * 12), F - 8 - (i % 2 * 4), 4, Vg.Col(250, 210, 70), Vg.Col(190, 150, 40), 1);
                }

                break;

            // ---------- Ciudad nevada de catedrales ----------
            case "ishgard":
                Sky(c, Vg.Col(130, 150, 190), Vg.Col(200, 210, 230));
                Ground(c, Vg.Col(225, 228, 238), Vg.Col(190, 195, 210), 30, 0);
                if (!b)
                {
                    var x = w * 0.5f;
                    vg.Rect(x - 50, F - 120, x + 50, F, Vg.Col(170, 175, 190), Vg.Col(120, 125, 140), 1.5f);
                    for (var i = -1; i <= 1; i++)
                    {
                        var sx = x + (i * 40);
                        var h = i == 0 ? 190 : 150;
                        vg.Rect(sx - 10, F - h, sx + 10, F - 100, Vg.Col(160, 165, 182));
                        vg.Tri(sx - 13, F - h, sx + 13, F - h, sx, F - h - 40, Vg.Col(70, 80, 110));
                    }

                    vg.Circle(x, F - 85, 14, Vg.Col(120, 160, 220), Vg.Col(90, 95, 110), 2);
                    c.Light(x, F - 85, 8, Vg.Col(160, 190, 255));
                    Manor(c, 50, F, 0.8f);
                    Manor(c, w - 50, F, 0.8f);
                }
                else
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var ax = (i + 0.5f) * w / 3;
                        vg.Arc(ax, F - 60, 45, 60, MathF.PI, MathF.Tau, Vg.Col(160, 165, 182), 12);
                        vg.Rect(ax - 6, F - 140, ax + 6, F - 120, Vg.Col(60, 80, 140));
                        vg.Tri(ax - 6, F - 120, ax + 6, F - 120, ax, F - 112, Vg.Col(60, 80, 140));
                    }

                    LampPost(c, w * 0.33f, F + 25, 70);
                    LampPost(c, w * 0.66f, F + 25, 70);
                }

                Snow(c);
                break;

            // ---------- Ciudad portuaria de estilo oriental ----------
            case "kugane":
                Sky(c, Vg.Col(130, 185, 240), Vg.Col(245, 215, 200));
                Boards(c, Vg.Col(160, 115, 75));
                if (!b)
                {
                    Sea(c, F - 30, F, Vg.Col(60, 140, 200));
                    Pagoda(c, w * 0.5f, F - 20, 1.3f, Vg.Col(170, 50, 50), Vg.Col(250, 240, 225));
                    Pagoda(c, w * 0.15f, F - 10, 0.6f, Vg.Col(60, 60, 70), Vg.Col(245, 235, 220));
                    Pagoda(c, w * 0.85f, F - 10, 0.6f, Vg.Col(60, 60, 70), Vg.Col(245, 235, 220));
                }
                else
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var x = (i + 0.5f) * w / 3;
                        vg.Rect(x - 38, F - 90, x + 38, F, Vg.Col(160, 110, 70), Vg.Col(110, 75, 45), 1.2f);
                        vg.Poly(new Vector2[] { new(x - 46, F - 90), new(x + 46, F - 90), new(x + 34, F - 108), new(x - 34, F - 108) }, Vg.Col(60, 60, 70));
                        vg.Rect(x - 30, F - 70, x + 30, F - 40, Vg.Col(245, 235, 220));
                    }

                    vg.Curve(0, 40, w * 0.5f, 80, w, 40, Vg.Col(60, 40, 30), 1.2f);
                    for (var i = 1; i < 8; i++)
                    {
                        var f = i / 8f;
                        var y = 40 + (MathF.Sin(f * MathF.PI) * 20);
                        Lantern(c, f * w, y + 8, Vg.Col(240, 70, 60));
                    }
                }

                Petals(c, Vg.Col(255, 190, 210), 12);
                break;

            // ---------- Ciudad del cristal ----------
            case "crystarium":
                Sky(c, Vg.Col(140, 150, 230), Vg.Col(230, 210, 240));
                Ground(c, Vg.Col(190, 185, 215), Vg.Col(165, 160, 195), 30, 0);
                if (!b)
                {
                    var x = w * 0.5f;
                    var glow = 0.7f + (0.3f * MathF.Sin(c.T));
                    vg.Poly(new Vector2[] { new(x - 30, F), new(x - 16, F - 220), new(x, F - 260), new(x + 16, F - 220), new(x + 30, F) }, Vg.Hsv(0.6f, 0.35f, 0.9f * glow, 235), Vg.Col(255, 255, 255, 180), 1.5f);
                    vg.Line(x, F - 250, x, F, Vg.Col(255, 255, 255, 120), 2);
                    c.Light(x, F - 200, 8, Vg.Col(180, 220, 255));
                    for (var i = 0; i < 4; i++)
                    {
                        var hx = (i < 2 ? i * 60 : w - ((i - 2) * 60)) + 30;
                        House(c, hx, F, 44, 40, Vg.Col(200, 190, 210), Vg.Col(110, 120, 190), 20);
                    }
                }
                else
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i + 0.5f) * w / 4;
                        vg.Rect(x - 3, F - 70, x + 3, F, Vg.Col(160, 140, 190));
                        var col = Vg.Hsv(0.55f + (i * 0.04f), 0.4f, 1f, 200);
                        vg.Poly(new Vector2[] { new(x, F - 120), new(x + 22, F - 85), new(x, F - 60), new(x - 22, F - 85) }, col, Vg.Col(255, 255, 255, 160), 1);
                        c.Light(x, F - 90, 5, col);
                    }

                    vg.Ellipse(w * 0.5f, F + 25, 50, 12, Vg.Col(170, 200, 240), Vg.Col(130, 140, 200), 1.5f);
                }

                break;

            // ---------- Ciudad de sabios: mármol y biblioteca ----------
            case "sharlayan":
                Ground(c, Vg.Col(232, 228, 218), Vg.Col(210, 205, 195), 36, 0);
                if (!b)
                {
                    Sky(c, Vg.Col(120, 185, 240), Vg.Col(220, 235, 245));
                    Sea(c, F - 40, F, Vg.Col(60, 150, 200));
                    var x = w * 0.5f;
                    vg.Rect(x - 70, F - 100, x + 70, F - 30, Vg.Col(245, 243, 235), Vg.Col(190, 188, 180), 1);
                    for (var i = -3; i <= 3; i++)
                        vg.Rect(x + (i * 20) - 4, F - 95, x + (i * 20) + 4, F - 35, Vg.Col(230, 228, 220));
                    vg.Ellipse(x, F - 100, 50, 30, Vg.Col(90, 170, 160), Vg.Col(60, 120, 115), 1.5f);
                    vg.Rect(x - 75, F - 104, x + 75, F - 98, Vg.Col(235, 232, 222));
                    House(c, 40, F - 30, 50, 40, Vg.Col(245, 243, 235), Vg.Col(90, 170, 160), 20);
                    House(c, w - 40, F - 30, 50, 40, Vg.Col(245, 243, 235), Vg.Col(90, 170, 160), 20);
                    c.Band(F - 30, F, Vg.Col(225, 222, 212));
                }
                else
                {
                    // Biblioteca por dentro.
                    c.Band(0, F, Vg.Col(225, 215, 195));
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i * w / 3) - 10;
                        vg.Rect(x - 30, 20, x + 30, F, Vg.Col(120, 80, 50), Vg.Col(80, 55, 35), 1.2f);
                        for (var y = 30f; y < F - 10; y += 26)
                        {
                            for (var k = 0; k < 6; k++)
                                vg.Rect(x - 26 + (k * 9), y, x - 19 + (k * 9), y + 20, Vg.Hsv(((i * 6) + k) * 0.13f, 0.5f, 0.7f));
                            vg.Line(x - 30, y + 21, x + 30, y + 21, Vg.Col(90, 60, 40), 2);
                        }
                    }

                    vg.Ellipse(w * 0.5f, 50, 30, 40, Vg.Col(200, 225, 250), Vg.Col(150, 130, 100), 2);
                    Lantern(c, w * 0.5f, 120, Vg.Col(255, 220, 150));
                }

                break;

            // ---------- Ciudad tropical de torres doradas ----------
            case "tuliyollal":
                Sky(c, Vg.Col(90, 180, 240), Vg.Col(240, 230, 190));
                Ground(c, Vg.Col(200, 175, 130), Vg.Col(175, 150, 110), 30, 0);
                if (!b)
                {
                    var x = w * 0.5f;
                    for (var i = 0; i < 5; i++)
                    {
                        var tw = 90 - (i * 16);
                        vg.Rect(x - tw / 2, F - 30 - ((i + 1) * 30), x + tw / 2, F - 30 - (i * 30), Vg.Col(230, 190, 90), Vg.Col(180, 140, 50), 1.2f);
                    }

                    c.Light(x, F - 180, 6, Vg.Col(255, 220, 120));
                    vg.Rect(w * 0.15f, F - 100, (w * 0.15f) + 18, F, Vg.Col(170, 220, 240, 220));
                    Palm(c, w * 0.08f, F, 110);
                    Palm(c, w * 0.88f, F, 120);
                    c.Band(F - 30, F, Vg.Col(80, 170, 190));
                }
                else
                {
                    c.Band(F - 40, F, Vg.Col(70, 160, 190));
                    for (var i = 0; i < 4; i++)
                    {
                        var x = (i + 0.5f) * w / 4;
                        var col = Vg.Hsv(i * 0.22f, 0.6f, 0.95f);
                        vg.Rect(x - 4, F - 110, x - 1, F - 40, Vg.Col(140, 100, 60));
                        vg.Rect(x + 30, F - 110, x + 33, F - 40, Vg.Col(140, 100, 60));
                        vg.Poly(new Vector2[] { new(x - 8, F - 110), new(x + 38, F - 110), new(x + 30, F - 90), new(x, F - 90) }, col);
                        Lantern(c, x + 15, F - 80, Vg.Col(255, 200, 100));
                    }

                    var bx = (c.T * 12 % (w + 60)) - 30;
                    vg.Poly(new Vector2[] { new(bx - 22, F - 26), new(bx + 22, F - 26), new(bx + 14, F - 16), new(bx - 14, F - 16) }, Vg.Col(150, 100, 60));
                }

                break;
        }
    }

    // ---------------- Piezas de las zonas ----------------

    private static void MogHut(Ctx c, float x, float y, float s)
    {
        var vg = c.Vg;
        vg.Ellipse(x, y - (22 * s), 30 * s, 26 * s, Vg.Col(240, 225, 200), Vg.Col(170, 140, 110), 1.2f);
        vg.Ellipse(x, y - (40 * s), 32 * s, 12 * s, Vg.Col(190, 120, 90));
        vg.Ellipse(x, y - (10 * s), 8 * s, 10 * s, Vg.Col(120, 80, 60));
        vg.Line(x, y - (48 * s), x + (4 * s), y - (70 * s), Vg.Col(90, 60, 45), 1.6f);
        vg.Circle(x + (4 * s), y - (74 * s), 6 * s, Vg.Col(230, 68, 60), Vg.Col(160, 40, 40), 1);
        c.Light(x, y - (12 * s), 3 * s, Vg.Col(255, 210, 130));
    }

    private static void Cactus(Ctx c, float x, float y)
    {
        var col = Vg.Col(90, 150, 80);
        c.Vg.Rect(x - 6, y - 50, x + 6, y, col);
        c.Vg.Circle(x, y - 50, 6, col);
        c.Vg.Rect(x - 18, y - 32, x - 12, y - 20, col);
        c.Vg.Rect(x - 18, y - 22, x - 6, y - 16, col);
        c.Vg.Rect(x + 12, y - 40, x + 18, y - 26, col);
        c.Vg.Rect(x + 6, y - 28, x + 18, y - 22, col);
    }

    private static void Sakura(Ctx c, float x, float y, float size)
    {
        c.Vg.Curve(x, y, x - 8, y - (size * 0.5f), x + 4, y - (size * 0.8f), Vg.Col(90, 60, 50), 7);
        foreach (var (dx, dy, r) in new[] { (0f, -0.95f, 0.45f), (-0.45f, -0.75f, 0.35f), (0.45f, -0.78f, 0.38f), (0.1f, -0.6f, 0.3f) })
            c.Vg.Circle(x + (dx * size), y + (dy * size), r * size, Vg.Col(250, 185, 205));
    }

    private static void Pagoda(Ctx c, float x, float y, float s, uint roof, uint wall)
    {
        var vg = c.Vg;
        for (var i = 0; i < 3; i++)
        {
            var w = (40 - (i * 8)) * s;
            var by = y - (i * 34 * s);
            vg.Rect(x - (w * 0.7f), by - (26 * s), x + (w * 0.7f), by, wall, Vg.Darken(wall, 0.3f), 1);
            vg.Poly(new Vector2[] { new(x - w - (8 * s), by - (24 * s)), new(x + w + (8 * s), by - (24 * s)), new(x + (w * 0.6f), by - (36 * s)), new(x - (w * 0.6f), by - (36 * s)) }, roof);
            c.Light(x, by - (12 * s), 2.5f * s, Vg.Col(255, 200, 120));
        }

        vg.Line(x, y - (102 * s), x, y - (120 * s), roof, 2);
    }

    private static void Manor(Ctx c, float x, float y, float s)
    {
        var vg = c.Vg;
        vg.Rect(x - (30 * s), y - (70 * s), x + (30 * s), y, Vg.Col(200, 200, 212), Vg.Col(150, 150, 165), 1);
        vg.Tri(x - (36 * s), y - (70 * s), x + (36 * s), y - (70 * s), x, y - (110 * s), Vg.Col(60, 80, 130));
        vg.Tri(x - (22 * s), y - (90 * s), x + (22 * s), y - (90 * s), x, y - (104 * s), Vg.Col(245, 248, 255));
        for (var i = -1; i <= 1; i += 2)
        {
            vg.Rect(x + (i * 14 * s) - (6 * s), y - (55 * s), x + (i * 14 * s) + (6 * s), y - (35 * s), Vg.Mix(Vg.Col(120, 150, 190), Vg.Col(255, 210, 130), c.Night));
            c.Light(x + (i * 14 * s), y - (45 * s), 3 * s, Vg.Col(255, 210, 130));
        }
    }

    private static void Sail(Ctx c, float x, float y, float s)
    {
        var vg = c.Vg;
        var sway = MathF.Sin(c.T * 0.8f) * 2 * s;
        vg.Poly(new Vector2[] { new(x - (40 * s), y - (10 * s)), new(x + (40 * s), y - (10 * s)), new(x + (30 * s), y + (6 * s)), new(x - (30 * s), y + (6 * s)) }, Vg.Col(130, 85, 50));
        vg.Line(x, y - (10 * s), x + sway, y - (110 * s), Vg.Col(110, 75, 45), 3 * s);
        vg.Tri(x + sway + 2, y - (105 * s), x + sway + 2, y - (25 * s), x + (40 * s), y - (35 * s), Vg.Col(245, 240, 225));
        vg.Tri(x + sway - 2, y - (95 * s), x + sway - 2, y - (30 * s), x - (30 * s), y - (40 * s), Vg.Col(235, 230, 215));
    }

    private static void Gulls(Ctx c)
    {
        for (var i = 0; i < 3; i++)
        {
            var x = ((c.T * (14 + (i * 4))) + (i * 120)) % (c.W + 40) - 20;
            var y = 60 + (i * 22) + (MathF.Sin((c.T * 2) + i) * 5);
            var flap = MathF.Sin((c.T * 6) + i) * 3;
            c.Vg.Line(x - 7, y - flap, x, y, Vg.Col(70, 70, 80), 1.4f);
            c.Vg.Line(x, y, x + 7, y - flap, Vg.Col(70, 70, 80), 1.4f);
        }
    }
}
