using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// Fondos de interior, de lo más humilde a lo más lujoso, y la mansión de mármol secreta
/// (con la armadura de paladín del lalafell expuesta).
/// </summary>
public static partial class ScenePainter
{
    /// <summary>Los interiores nuevos, en orden de menos a más lujo.</summary>
    public static readonly string[] Interiors =
    {
        "bg_in_attic", "bg_in_cabin", "bg_in_cottage", "bg_in_inn", "bg_in_kitchen", "bg_in_workshop", "bg_in_nursery",
        "bg_in_library", "bg_in_tea", "bg_in_greenhouse", "bg_in_observatory", "bg_in_ballroom", "bg_in_throne",
        "bg_in_crystal", "bg_in_royal",
    };

    private static bool IsNewInterior(string id) => id.StartsWith("bg_in_", StringComparison.Ordinal) || id == "bg_marble" || id == TonberryBg;

    /// <summary>Dibuja un interior nuevo. Falso si el fondo no es de estos.</summary>
    private static bool DrawInterior(Ctx c, string id)
    {
        var vg = c.Vg;
        var w = c.W;
        switch (id)
        {
            // 1. Desván humilde: vigas inclinadas, ventanuco redondo y suelo de tablas viejas.
            case "bg_in_attic":
                c.Band(0, F, Vg.Col(176, 150, 118));
                for (var x = 0f; x < w; x += 22)
                    vg.Line(x, 0, x, F, Vg.Col(160, 134, 104), 1.2f);
                vg.Poly(new Vector2[] { new(0, 0), new(w * 0.35f, 0), new(0, 120) }, Vg.Col(120, 92, 66));
                vg.Poly(new Vector2[] { new(w, 0), new(w * 0.65f, 0), new(w, 120) }, Vg.Col(120, 92, 66));
                vg.Line(0, 120, w * 0.35f, 0, Vg.Col(90, 66, 46), 6);
                vg.Line(w, 120, w * 0.65f, 0, Vg.Col(90, 66, 46), 6);
                RoundWindow(c, w * 0.5f, 70, 24, Vg.Col(110, 80, 55));
                Planks(c, Vg.Col(150, 116, 82), Vg.Col(124, 94, 64), 26);
                for (var i = 0; i < 4; i++)
                    vg.Line((i * 53 % (int)w) + 12, F + 20 + (i * 17 % 50), (i * 53 % (int)w) + 26, F + 18 + (i * 17 % 50), Vg.Col(220, 200, 120), 1.4f);
                return true;

            // 2. Cabaña de troncos con chimenea de piedra.
            case "bg_in_cabin":
                for (var y = 0f; y < F; y += 18)
                {
                    c.Band(y, y + 18, (int)(y / 18) % 2 == 0 ? Vg.Col(150, 100, 60) : Vg.Col(140, 92, 55));
                    vg.Line(0, y + 17, w, y + 17, Vg.Col(100, 64, 38), 2);
                    for (var x = ((int)(y / 18) % 2) * 40f; x < w; x += 90)
                        vg.Ellipse(x + 20, y + 9, 5, 4, Vg.Col(120, 78, 45));
                }

                Fireplace(c, w * 0.5f, F, Vg.Col(140, 135, 130), Vg.Col(100, 96, 92));
                Planks(c, Vg.Col(130, 90, 55), Vg.Col(105, 70, 42), 30);
                return true;

            // 3. Casita de campo: papel pintado de flores y ventana con cortinas.
            case "bg_in_cottage":
                c.Band(0, F, Vg.Col(240, 228, 205));
                for (var y = 14f; y < F - 30; y += 30)
                {
                    for (var x = ((int)(y / 30) % 2) * 18f; x < w; x += 36)
                    {
                        vg.Circle(x, y, 3.2f, Vg.Col(235, 160, 170));
                        vg.Circle(x, y, 1.2f, Vg.Col(250, 220, 120));
                        vg.Ellipse(x + 5, y + 3, 3, 1.5f, Vg.Col(140, 190, 120));
                    }
                }

                c.Band(F - 44, F, Vg.Col(170, 200, 160));
                c.Band(F - 46, F - 43, Vg.Col(250, 250, 245));
                Window(c, w * 0.5f, 40, 70, 80, Vg.Col(250, 250, 245), true, Vg.Col(240, 140, 150));
                Planks(c, Vg.Col(205, 160, 112), Vg.Col(180, 135, 92), 36);
                return true;

            // 4. Habitación de posada: yeso, vigas de madera y farol.
            case "bg_in_inn":
                c.Band(0, F, Vg.Col(230, 220, 195));
                foreach (var x in new[] { w * 0.1f, w * 0.45f, w * 0.9f })
                    vg.Rect(x - 6, 0, x + 6, F, Vg.Col(120, 82, 50));
                c.Band(0, 14, Vg.Col(110, 75, 45));
                vg.Line(w * 0.1f, 60, w * 0.45f, 14, Vg.Col(120, 82, 50), 8);
                Window(c, w * 0.68f, 50, 60, 70, Vg.Col(120, 82, 50), false, 0);
                Lantern(c, w * 0.28f, 70);
                Planks(c, Vg.Col(160, 115, 72), Vg.Col(135, 95, 58), 32);
                vg.Ellipse(w * 0.5f, F + 48, w * 0.32f, 18, Vg.Col(150, 60, 60, 150));
                return true;

            // 5. Cocina rústica: azulejos, cacharros colgados y ristras.
            case "bg_in_kitchen":
                c.Band(0, F, Vg.Col(245, 238, 220));
                for (var y = F - 90; y < F; y += 15)
                {
                    for (var x = 0f; x < w; x += 15)
                        vg.Rect(x + 1, y + 1, x + 14, y + 14, ((int)(x / 15) + (int)(y / 15)) % 2 == 0 ? Vg.Col(130, 175, 210) : Vg.Col(240, 245, 250));
                }

                vg.Rect(0, 46, w, 52, Vg.Col(120, 82, 50));
                for (var i = 0; i < 5; i++)
                {
                    var x = 30 + (i * (w - 60) / 4);
                    vg.Line(x, 52, x, 64, Vg.Col(80, 80, 85), 1.2f);
                    if (i % 2 == 0)
                        vg.Ellipse(x, 74, 12, 10, Vg.Col(200, 120, 70), Vg.Col(130, 70, 40), 1.2f);
                    else
                        vg.Circle(x, 72, 9, Vg.Col(150, 150, 160), Vg.Col(90, 90, 100), 1.2f);
                }

                for (var i = 0; i < 5; i++)
                    vg.Ellipse(w - 30, 70 + (i * 9), 5, 5, Vg.Col(240, 230, 200), Vg.Col(190, 170, 130), 1);
                Tiles(c, Vg.Col(190, 110, 80), Vg.Col(170, 95, 68), 28);
                return true;

            // 6. Taller del artesano: tablero de herramientas y virutas.
            case "bg_in_workshop":
                c.Band(0, F, Vg.Col(190, 170, 140));
                vg.Rect(w * 0.2f, 40, w * 0.8f, 150, Vg.Col(200, 160, 110), Vg.Col(130, 95, 60), 2);
                for (var x = w * 0.2f + 10; x < w * 0.8f; x += 12)
                {
                    for (var y = 50f; y < 145; y += 12)
                        vg.Circle(x, y, 1, Vg.Col(150, 115, 75));
                }

                Tool(c, w * 0.3f, 60, 0);
                Tool(c, w * 0.42f, 60, 1);
                Tool(c, w * 0.55f, 60, 2);
                Tool(c, w * 0.68f, 60, 0);
                vg.Circle(w * 0.36f, 120, 12, Vg.Col(160, 160, 170), Vg.Col(90, 90, 100), 1.4f);
                vg.Rect(w * 0.5f, 110, w * 0.72f, 132, Vg.Col(170, 120, 70), Vg.Col(110, 75, 45), 1.2f);
                Planks(c, Vg.Col(170, 130, 88), Vg.Col(145, 108, 70), 34);
                for (var i = 0; i < 8; i++)
                    vg.Curve((i * 47 % (int)w) + 5, F + 30 + (i * 11 % 50), (i * 47 % (int)w) + 9, F + 24 + (i * 11 % 50), (i * 47 % (int)w) + 13, F + 30 + (i * 11 % 50), Vg.Col(230, 200, 140), 1.6f);
                return true;

            // 7. Cuarto infantil: rayas pastel, nubes y estrellas.
            case "bg_in_nursery":
                for (var x = 0f; x < w; x += 24)
                    vg.Rect(x, 0, x + 12, F, Vg.Col(250, 225, 235));
                for (var x = 12f; x < w; x += 24)
                    vg.Rect(x, 0, x + 12, F, Vg.Col(225, 235, 250));
                for (var i = 0; i < 4; i++)
                {
                    var x = 40 + (i * (w - 80) / 3);
                    var y = 40 + (i % 2 * 26) + (MathF.Sin((c.T * 0.5f) + i) * 3);
                    vg.Ellipse(x, y, 22, 9, Vg.Col(255, 255, 255, 230));
                    vg.Ellipse(x - 8, y - 6, 10, 8, Vg.Col(255, 255, 255, 230));
                    vg.Star(x + 26, y + 18, 5, Vg.Col(255, 225, 120), c.T * 0.4f + i);
                }

                c.Band(F - 30, F, Vg.Col(200, 225, 200));
                Planks(c, Vg.Col(235, 215, 185), Vg.Col(215, 195, 165), 36);
                vg.Ellipse(w * 0.5f, F + 46, w * 0.3f, 16, Vg.Col(170, 210, 240, 200));
                return true;

            // 8. Biblioteca: estanterías llenas de libros de colores.
            case "bg_in_library":
                c.Band(0, F, Vg.Col(110, 70, 45));
                for (var shelf = 0; shelf < 5; shelf++)
                {
                    var y = 20 + (shelf * 44);
                    if (y > F - 20)
                        break;
                    vg.Rect(0, y + 36, w, y + 42, Vg.Col(80, 50, 30));
                    var x = 4f;
                    var k = shelf * 7;
                    while (x < w - 6)
                    {
                        var bw = 6 + (k * 7 % 6);
                        var bh = 26 + (k * 5 % 10);
                        var hue = (k * 0.137f) % 1;
                        vg.Rect(x, y + 36 - bh, x + bw, y + 36, Vg.Hsv(hue, 0.45f, 0.6f), Vg.Col(50, 30, 20), 0.8f);
                        vg.Line(x + 1, y + 40 - bh, x + bw - 1, y + 40 - bh, Vg.Col(230, 200, 120), 0.8f);
                        x += bw + 1;
                        k++;
                    }
                }

                Planks(c, Vg.Col(120, 80, 50), Vg.Col(100, 65, 40), 30);
                vg.Ellipse(w * 0.5f, F + 46, w * 0.34f, 17, Vg.Col(120, 40, 50, 200));
                return true;

            // 9. Salón de té de Kugane: paneles shoji y tatami.
            case "bg_in_tea":
                c.Band(0, F, Vg.Col(245, 238, 215));
                for (var x = 0f; x < w; x += 60)
                {
                    vg.Rect(x, 0, x + 4, F, Vg.Col(110, 70, 45));
                    for (var y = 20f; y < F; y += 26)
                        vg.Line(x, y, x + 60, y, Vg.Col(200, 180, 140), 1);
                    vg.Line(x + 30, 0, x + 30, F, Vg.Col(200, 180, 140), 1);
                }

                c.Band(0, 12, Vg.Col(90, 55, 35));
                vg.Rect(w * 0.42f, 40, w * 0.58f, 160, Vg.Col(240, 235, 220), Vg.Col(110, 70, 45), 2);
                vg.Curve(w * 0.46f, 140, w * 0.5f, 60, w * 0.54f, 70, Vg.Col(70, 70, 80), 2);
                vg.Circle(w * 0.53f, 70, 7, Vg.Col(230, 120, 150));
                c.Band(F, H, Vg.Col(200, 200, 140));
                for (var x = 0f; x < w; x += 70)
                {
                    vg.Rect(x, F, x + 70, H, 0, Vg.Col(110, 90, 50), 2);
                    vg.Line(x, (F + H) / 2, x + 70, (F + H) / 2, Vg.Col(160, 150, 100), 1);
                }

                return true;

            // 10. Invernadero: cristaleras que dejan ver el cielo y plantas por todas partes.
            case "bg_in_greenhouse":
            {
                Sky(c, Vg.Col(150, 210, 245), Vg.Col(215, 240, 250), F);
                Clouds(c, 30, Vg.Col(255, 255, 255, 200), 0.6f);
                for (var x = 0f; x <= w; x += 44)
                    vg.Line(x, 0, x, F, Vg.Col(240, 245, 245), 3);
                for (var y = 0f; y < F; y += 50)
                    vg.Line(0, y, w, y, Vg.Col(240, 245, 245), 3);
                for (var i = 0; i < 6; i++)
                {
                    var x = 20 + (i * (w - 40) / 5);
                    var sway = MathF.Sin((c.T * 1.2f) + i) * 2;
                    vg.Rect(x - 12, F - 24, x + 12, F, Vg.Col(190, 110, 80), Vg.Col(130, 70, 50), 1.2f);
                    for (var l = 0; l < 5; l++)
                        vg.Ellipse(x + ((l - 2) * 6) + sway, F - 34 - (l % 2 * 10), 6, 12, Vg.Col(90 + (l * 15), 170, 90), Vg.Col(60, 120, 60), 1);
                    if (i % 2 == 0)
                        vg.Circle(x + sway, F - 50, 4, Vg.Col(240, 130, 170));
                }

                Tiles(c, Vg.Col(200, 195, 180), Vg.Col(180, 175, 160), 30);
                return true;
            }

            // 11. Observatorio: cúpula con estrellas, rendija abierta y telescopio.
            case "bg_in_observatory":
            {
                c.Grad(0, F, Vg.Col(25, 25, 60), Vg.Col(60, 55, 100));
                for (var i = 0; i < 40; i++)
                {
                    var x = (i * 53 % (int)w) + 3;
                    var y = (i * 29 % (int)(F - 40)) + 4;
                    var tw = 0.5f + (0.5f * MathF.Sin((c.T * 2) + i));
                    vg.Circle(x, y, 0.8f + tw, Vg.Col(255, 255, 230, (int)(120 + (120 * tw))));
                }

                // Costillas de la cúpula.
                for (var a = 0; a <= 8; a++)
                    vg.Line(w * 0.5f, -30, a * w / 8, F, Vg.Col(110, 100, 150), 2);
                vg.Rect(w * 0.44f, 0, w * 0.56f, F - 80, Vg.Col(15, 15, 40));
                vg.Circle(w * 0.5f, 40, 10, Vg.Col(250, 245, 220));
                c.Light(w * 0.5f, 40, 6, Vg.Col(250, 245, 220));
                vg.Line(w * 0.68f, F, w * 0.72f, F - 60, Vg.Col(90, 80, 70), 3);
                vg.Line(w * 0.76f, F, w * 0.72f, F - 60, Vg.Col(90, 80, 70), 3);
                vg.Line(w * 0.62f, F - 100, w * 0.8f, F - 50, Vg.Col(190, 150, 70), 8);
                vg.Circle(w * 0.62f, F - 100, 5, Vg.Col(160, 200, 240));
                Tiles(c, Vg.Col(80, 75, 100), Vg.Col(65, 60, 85), 30);
                return true;
            }

            // 12. Salón de baile: ventanales en arco, suelo de ajedrez y lámpara de araña.
            case "bg_in_ballroom":
                c.Band(0, F, Vg.Col(245, 230, 210));
                for (var i = 0; i < 3; i++)
                {
                    var x = w * (0.2f + (i * 0.3f));
                    Window(c, x, 30, 50, 150, Vg.Col(220, 190, 110), false, 0, arch: true);
                    vg.Rect(x - 36, 0, x - 30, F, Vg.Col(235, 215, 185));
                    vg.Rect(x + 30, 0, x + 36, F, Vg.Col(235, 215, 185));
                }

                c.Band(F - 14, F, Vg.Col(210, 180, 120));
                Chandelier(c, w * 0.5f, 0, 1f);
                Checker(c, Vg.Col(245, 240, 230), Vg.Col(60, 55, 70));
                return true;

            // 13. Sala del trono: alfombra roja, estandartes y columnas doradas.
            case "bg_in_throne":
                c.Grad(0, F, Vg.Col(150, 40, 50), Vg.Col(110, 25, 35));
                for (var i = 0; i < 4; i++)
                {
                    var x = w * (0.12f + (i * 0.25f));
                    Column(c, x, Vg.Col(240, 200, 90), Vg.Col(190, 145, 50));
                }

                foreach (var x in new[] { w * 0.25f, w * 0.75f })
                {
                    vg.Poly(new Vector2[] { new(x - 16, 20), new(x + 16, 20), new(x + 16, 120), new(x, 132), new(x - 16, 120) }, Vg.Col(50, 70, 150), Vg.Col(240, 200, 90), 2);
                    vg.Star(x, 70, 9, Vg.Col(240, 200, 90), 0);
                }

                vg.Poly(new Vector2[] { new(w * 0.5f - 26, F), new(w * 0.5f + 26, F), new(w * 0.5f + 20, F - 80), new(w * 0.5f, F - 100), new(w * 0.5f - 20, F - 80) }, Vg.Col(240, 200, 90), Vg.Col(170, 125, 40), 2);
                vg.Rect(w * 0.5f - 16, F - 70, w * 0.5f + 16, F - 30, Vg.Col(170, 30, 45));
                Tiles(c, Vg.Col(200, 190, 170), Vg.Col(180, 170, 150), 36);
                vg.Poly(new Vector2[] { new(w * 0.5f - 34, F), new(w * 0.5f + 34, F), new(w * 0.5f + 70, H), new(w * 0.5f - 70, H) }, Vg.Col(180, 30, 45));
                return true;

            // 14. Palacio de cristal: paredes de cristal que brillan.
            case "bg_in_crystal":
                c.Grad(0, F, Vg.Col(150, 190, 240), Vg.Col(200, 225, 250));
                for (var i = 0; i < 9; i++)
                {
                    var x = (i * w / 8) + (i % 2 * 10);
                    var hgt = 120 + (i * 37 % 80);
                    var glow = 0.6f + (0.4f * MathF.Sin((c.T * 1.3f) + i));
                    var col = Vg.Col(180, 220, 255, (int)(140 + (80 * glow)));
                    vg.Poly(new Vector2[] { new(x - 18, F), new(x - 12, F - hgt), new(x, F - hgt - 26), new(x + 12, F - hgt), new(x + 18, F) }, col, Vg.Col(255, 255, 255, 180), 1.4f);
                    vg.Line(x - 6, F - hgt + 10, x - 9, F - 20, Vg.Col(255, 255, 255, 160), 1.4f);
                    if (i % 3 == 0)
                        c.Light(x, F - hgt, 4, Vg.Col(150, 210, 255));
                }

                Tiles(c, Vg.Col(225, 235, 250), Vg.Col(200, 215, 240), 30);
                return true;

            // 15. Suite real: damasco dorado, cortinas de terciopelo y suelo de mármol.
            case "bg_in_royal":
                c.Band(0, F, Vg.Col(120, 30, 50));
                for (var y = 16f; y < F - 20; y += 32)
                {
                    for (var x = ((int)(y / 32) % 2) * 22f; x < w; x += 44)
                    {
                        vg.Poly(new Vector2[] { new(x, y - 9), new(x + 6, y), new(x, y + 9), new(x - 6, y) }, Vg.Col(200, 150, 70, 150));
                        vg.Circle(x, y, 1.6f, Vg.Col(240, 200, 110));
                    }
                }

                Window(c, w * 0.5f, 30, 80, 120, Vg.Col(240, 200, 90), false, 0, arch: true);
                foreach (var side in new[] { -1, 1 })
                {
                    var x = (w * 0.5f) + (side * 56);
                    vg.Poly(new Vector2[] { new(x - 18, 22), new(x + 18, 22), new(x + 10 * side, 170), new(x - 10 * side, 170) }, Vg.Col(150, 20, 40), Vg.Col(90, 10, 25), 1.4f);
                    vg.Circle(x, 120, 4, Vg.Col(240, 200, 90));
                }

                vg.Rect(w * 0.5f - 80, 16, w * 0.5f + 80, 26, Vg.Col(240, 200, 90), Vg.Col(170, 125, 40), 1.4f);
                Chandelier(c, w * 0.2f, 0, 0.7f);
                Chandelier(c, w * 0.8f, 0, 0.7f);
                c.Band(F - 12, F, Vg.Col(240, 200, 90));
                Marble(c, Vg.Col(240, 236, 230), Vg.Col(200, 190, 185));
                return true;

            case "bg_marble":
                DrawMarbleMansion(c);
                return true;

            case TonberryBg:
                DrawTonberryDen(c);
                return true;
        }

        return false;
    }

    /// <summary>
    /// La mansión de mármol: columnas, escalinata, arañas de cristal y, en un pedestal,
    /// la armadura de paladín del lalafell con sus dos hojas cruzadas en la pared.
    /// </summary>
    private static void DrawMarbleMansion(Ctx c)
    {
        var vg = c.Vg;
        var w = c.W;
        c.Grad(0, F, Vg.Col(250, 248, 244), Vg.Col(232, 226, 218));
        for (var i = 0; i < 12; i++)
        {
            var x = i * 37 % (int)w;
            vg.Curve(x, 0, x + 30, 60 + (i * 9 % 50), x - 10, F, Vg.Col(205, 198, 190, 120), 1.2f);
        }

        // Escalinata al fondo con barandillas.
        for (var s = 0; s < 6; s++)
        {
            var y = F - (s * 12);
            var half = 70 - (s * 7);
            vg.Rect((w * 0.5f) - half, y - 12, (w * 0.5f) + half, y, Vg.Col(245 - (s * 3), 242 - (s * 3), 236 - (s * 3)), Vg.Col(200, 192, 182), 1);
        }

        vg.Rect((w * 0.5f) - 28, F - 72 - 70, (w * 0.5f) + 28, F - 72, Vg.Col(120, 30, 50), Vg.Col(240, 200, 90), 2);
        vg.Circle(w * 0.5f, F - 107, 14, Vg.Col(240, 200, 90), Vg.Col(170, 125, 40), 1.5f);
        vg.Star(w * 0.5f, F - 107, 8, Vg.Col(255, 245, 200), 0);

        foreach (var x in new[] { w * 0.08f, w * 0.3f, w * 0.7f })
            Column(c, x, Vg.Col(245, 242, 236), Vg.Col(200, 192, 182));

        Chandelier(c, w * 0.3f, 0, 0.8f);
        Chandelier(c, w * 0.7f, 0, 0.8f);
        c.Band(F - 10, F, Vg.Col(240, 200, 90));
        Marble(c, Vg.Col(248, 246, 242), Vg.Col(215, 208, 200));
        vg.Poly(new Vector2[] { new(w * 0.5f - 60, F), new(w * 0.5f + 60, F), new(w * 0.5f + 90, H), new(w * 0.5f - 90, H) }, Vg.Col(60, 80, 150, 220));
        vg.Line(w * 0.5f - 52, F + 4, w * 0.5f - 80, H, Vg.Col(240, 200, 90), 2);
        vg.Line(w * 0.5f + 52, F + 4, w * 0.5f + 80, H, Vg.Col(240, 200, 90), 2);

        // La armadura va aparte, en Foreground, para que ningún mueble la tape.
    }

    /// <summary>
    /// Lo que va delante de los muebles: en la mansión de mármol, la armadura de paladín en el borde derecho
    /// con sus dos hojas cruzadas encima, para que ningún mueble la tape.
    /// </summary>
    public static void Foreground(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float time)
    {
        if (id != "bg_marble")
            return;
        var c = new Ctx(dl, min, max, time, Hour);
        var ax = c.W - 34;
        Blade(c, ax, 72, 0.55f);
        Blade(c, ax, 72, -0.55f);
        PaladinArmor(c, ax, F + 4);
    }

    /// <summary>La armadura del lalafell en su maniquí: gorro blanco con pompón y estrellas, abrigo blanco, peto dorado, banda azul.</summary>
    private static void PaladinArmor(Ctx c, float x, float y)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        var line = Vg.Col(94, 74, 110);
        var coat = Vg.Col(246, 243, 235);
        var coatShade = Vg.Col(221, 214, 200);
        var trim = Vg.Col(201, 168, 90);
        var sash = Vg.Col(61, 93, 154);
        var glove = Vg.Col(92, 68, 52);

        // Pedestal y poste.
        v.Ellipse(0, 0, 30, 7, Vg.Col(200, 192, 182), Vg.Col(160, 150, 140), 1.2f);
        v.Rect(-24, -10, 24, 0, Vg.Col(235, 230, 222), Vg.Col(170, 160, 150), 1.2f);
        v.Rect(-2, -30, 2, -10, Vg.Col(120, 90, 60));

        // Botas blancas con banda dorada y pantalón abombado.
        foreach (var s in new[] { -1, 1 })
        {
            v.Rect((s * 9) - 6, -30, (s * 9) + 6, -12, Vg.Col(251, 250, 246), line, 1);
            v.Rect((s * 9) - 6, -25, (s * 9) + 6, -22, trim);
            v.Ellipse((s * 10) + (s * 2), -13, 8, 4, Vg.Col(251, 250, 246), line, 1);
            v.Ellipse(s * 9, -36, 8, 7, Vg.Col(236, 229, 211), line, 1);
        }

        // Faldones del abrigo con ribete dorado.
        v.Poly(new Vector2[] { new(-20, -58), new(20, -58), new(25, -40), new(0, -36), new(-25, -40) }, coat, line, 1.2f);
        v.Curve(-23, -42, 0, -37, 23, -42, trim, 1.6f);

        // Torso, peto dorado y cinturón.
        v.Poly(new Vector2[] { new(-17, -92), new(17, -92), new(20, -58), new(-20, -58) }, coat, line, 1.2f);
        v.Poly(new Vector2[] { new(-11, -91), new(11, -91), new(12, -70), new(0, -66), new(-12, -70) }, Vg.Col(232, 208, 150), Vg.Col(168, 138, 72), 1.2f);
        v.Line(0, -90, 0, -67, Vg.Col(168, 138, 72), 1);
        v.Rect(-21, -63, 21, -58, Vg.Col(241, 236, 224), line, 1);
        foreach (var bx in new[] { -13f, -2f, 9f })
            v.Rect(bx, -63.5f, bx + 5, -57.5f, 0, trim, 1.2f);

        // Banda azul cruzada y bufanda blanca.
        v.Poly(new Vector2[] { new(-17, -90), new(-13, -93), new(19, -66), new(16, -62) }, sash);
        v.Line(-13, -89, 16, -66, Vg.Col(169, 192, 232), 0.8f);
        v.Rect(7, -93, 16, -44, Vg.Col(251, 249, 243), line, 0.8f);
        v.Line(9, -50, 14, -50, coatShade, 1.2f);

        // Mangas colgando con guantes.
        foreach (var s in new[] { -1, 1 })
        {
            v.Poly(new Vector2[] { new(s * 17, -90), new(s * 24, -88), new(s * 25, -64), new(s * 19, -64) }, coat, line, 1);
            v.Circle(s * 22, -61, 4, glove);
        }

        // Hombreras blancas con ribete dorado y cuello de pelo.
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 20, -91, 10, 6, coat, line, 1.2f);
            v.Arc(s * 20, -90, 9, 4, 0.2f, MathF.PI - 0.2f, trim, 1.4f);
        }

        for (var i = -2; i <= 2; i++)
            v.Circle(i * 5, -95, 5, Vg.Col(253, 252, 248));

        // Cabeza de maniquí con el gorro blanco caído, pompón y estrellas.
        v.Circle(0, -106, 10, Vg.Col(200, 170, 130), Vg.Col(150, 120, 90), 1);
        v.Poly(new Vector2[] { new(-15, -108), new(-14, -124), new(-4, -133), new(10, -132), new(19, -124), new(22, -112), new(16, -106) }, Vg.Col(251, 248, 241), line, 1.2f);
        v.Rect(-15, -112, 17, -106, Vg.Col(241, 235, 223), line, 1);
        v.Curve(19, -120, 26, -112, 25, -102, Vg.Col(251, 248, 241), 5);
        var pomBob = MathF.Sin(c.T * 1.5f) * 0.8f;
        v.Circle(25, -98 + pomBob, 5.5f, Vg.Col(253, 252, 248), line, 1);
        v.Star(-9, -113, 3.2f, Vg.Col(240, 200, 90), 0);
        v.Star(-3, -111, 2, Vg.Col(240, 200, 90), 0.4f);

        // Brillo de lo bien cuidada que está.
        var shine = (c.T * 0.5f) % 3;
        if (shine < 1)
            v.Star(-8 + (shine * 16), -84, 2 + (MathF.Sin(shine * MathF.PI) * 2), Vg.Col(255, 255, 230, 220), c.T);
    }

    /// <summary>Una de las hojas del lalafell: filo morado oscuro y flor turquesa en la guarda.</summary>
    private static void Blade(Ctx c, float x, float y, float angle)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        v.Rotation = angle;
        v.Rect(-1.6f, 18, 1.6f, 28, Vg.Col(58, 48, 72));
        v.Ellipse(0, 16, 6, 2, Vg.Col(58, 48, 72));
        v.Poly(new Vector2[] { new(-3, 15), new(3, 15), new(4, -10), new(0, -26), new(-5, -8) }, Vg.Col(60, 50, 80), Vg.Col(28, 22, 38), 1);
        v.Line(1.5f, 12, 0.5f, -20, Vg.Col(161, 143, 203), 0.8f);
        for (var i = 0; i < 5; i++)
        {
            var a = i * MathF.Tau / 5;
            v.Ellipse(MathF.Cos(a) * 2.6f, 16 + (MathF.Sin(a) * 2.6f), 1.8f, 1.8f, Vg.Col(43, 142, 147));
        }

        v.Circle(0, 16, 1.4f, Vg.Col(155, 227, 217));
    }

    // ---------------- Piezas ----------------

    private static void Planks(Ctx c, uint col, uint seam, float step)
    {
        c.Band(F, H, col);
        for (var x = 0f; x < c.W + 12; x += step)
            c.Vg.Line(x, F, x - 12, H, seam, 1.2f);
        c.Vg.Line(0, F, c.W, F, Vg.Darken(col, 0.25f), 2);
    }

    private static void Tiles(Ctx c, uint a, uint b, float step)
    {
        c.Band(F, H, a);
        for (var x = 0f; x < c.W; x += step)
            c.Vg.Line(x, F, x, H, b, 1);
        for (var y = F; y < H; y += step * 0.5f)
            c.Vg.Line(0, y, c.W, y, b, 1);
    }

    private static void Checker(Ctx c, uint a, uint b)
    {
        c.Band(F, H, a);
        var row = 0;
        for (var y = F; y < H; y += 14, row++)
        {
            for (var x = (row % 2) * 24f; x < c.W; x += 48)
                c.Vg.Rect(x, y, x + 24, y + 14, b);
        }
    }

    private static void Marble(Ctx c, uint a, uint vein)
    {
        c.Band(F, H, a);
        for (var x = 0f; x < c.W; x += 60)
            c.Vg.Line(x, F, x, H, Vg.Darken(a, 0.08f), 1);
        for (var i = 0; i < 10; i++)
        {
            var x = i * 47 % (int)c.W;
            c.Vg.Curve(x, F + 4, x + 20, F + 30 + (i * 7 % 30), x + 50, H - 4, vein, 1);
        }
    }

    /// <summary>Ventana con el cielo de la hora detrás (de día azul, de noche con estrellas).</summary>
    private static void Window(Ctx c, float cx, float top, float width, float height, uint frame, bool curtains, uint curtain, bool arch = false)
    {
        var v = c.Vg;
        var x0 = cx - (width / 2);
        var x1 = cx + (width / 2);
        var bottom = top + height;
        var sky = Vg.Mix(Vg.Mix(Vg.Col(30, 35, 80), Vg.Col(150, 205, 245), c.Day), Vg.Col(250, 160, 110), c.Dusk * 0.6f);
        if (arch)
            v.Ellipse(cx, top + (width / 2), width / 2, width / 2, sky, frame, 3);
        v.Rect(x0, top + (arch ? width / 2 : 0), x1, bottom, sky, frame, 3);
        if (c.Night > 0.4f)
        {
            for (var i = 0; i < 6; i++)
                v.Circle(x0 + 6 + (i * 17 % (int)(width - 10)), top + 8 + (i * 23 % (int)(height - 16)), 1, Vg.Col(255, 255, 230, (int)(220 * c.Night)));
        }
        else
        {
            v.Ellipse(x0 + (width * 0.35f), top + (height * 0.4f), width * 0.2f, 5, Vg.Col(255, 255, 255, (int)(200 * c.Day)));
        }

        v.Line(cx, top + (arch ? 6 : 0), cx, bottom, frame, 2.5f);
        v.Line(x0, top + (height * 0.55f), x1, top + (height * 0.55f), frame, 2.5f);
        v.Rect(x0 - 5, bottom, x1 + 5, bottom + 5, frame);
        if (curtains)
        {
            v.Poly(new Vector2[] { new(x0 - 8, top - 4), new(x0 + 10, top - 4), new(x0 + 2, bottom), new(x0 - 10, bottom) }, curtain);
            v.Poly(new Vector2[] { new(x1 - 10, top - 4), new(x1 + 8, top - 4), new(x1 + 10, bottom), new(x1 - 2, bottom) }, curtain);
            v.Rect(x0 - 12, top - 7, x1 + 12, top - 3, Vg.Darken(curtain, 0.3f));
        }
    }

    private static void RoundWindow(Ctx c, float x, float y, float r, uint frame)
    {
        var sky = Vg.Mix(Vg.Col(30, 35, 80), Vg.Col(150, 205, 245), c.Day);
        c.Vg.Circle(x, y, r, sky, frame, 4);
        c.Vg.Line(x - r, y, x + r, y, frame, 2.5f);
        c.Vg.Line(x, y - r, x, y + r, frame, 2.5f);
    }

    private static void Fireplace(Ctx c, float x, float floor, uint stone, uint dark)
    {
        var v = c.Vg;
        v.Rect(x - 50, floor - 90, x + 50, floor, stone, dark, 2);
        for (var y = floor - 80; y < floor; y += 14)
        {
            for (var sx = x - 46 + ((int)(y / 14) % 2 * 10); sx < x + 46; sx += 20)
                v.Rect(sx, y, sx + 18, y + 12, Vg.Lighten(stone, 0.08f), dark, 0.8f);
        }

        v.Rect(x - 58, floor - 96, x + 58, floor - 88, Vg.Col(110, 72, 42));
        v.Rect(x - 28, floor - 50, x + 28, floor, Vg.Col(40, 30, 28));
        var flick = MathF.Sin(c.T * 9) * 2;
        v.Ellipse(x, floor - 14, 18, 12 + flick, Vg.Col(240, 120, 40));
        v.Ellipse(x, floor - 10, 10, 8 - flick, Vg.Col(255, 220, 90));
        c.Light(x, floor - 16, 8, Vg.Col(255, 150, 60));
    }

    private static void Lantern(Ctx c, float x, float y)
    {
        var v = c.Vg;
        v.Line(x, 14, x, y - 10, Vg.Col(60, 50, 40), 1.2f);
        v.Rect(x - 7, y - 10, x + 7, y + 10, Vg.Col(255, 210, 120, 220), Vg.Col(70, 55, 40), 1.4f);
        c.Light(x, y, 5, Vg.Col(255, 200, 110));
    }

    private static void Tool(Ctx c, float x, float y, int kind)
    {
        var v = c.Vg;
        switch (kind)
        {
            case 0:
                v.Line(x, y, x, y + 40, Vg.Col(140, 95, 55), 3);
                v.Rect(x - 8, y - 4, x + 8, y + 4, Vg.Col(140, 140, 150), Vg.Col(80, 80, 90), 1);
                break;
            case 1:
                v.Line(x, y, x, y + 38, Vg.Col(140, 95, 55), 3);
                v.Tri(x - 4, y + 2, x + 4, y + 2, x, y - 10, Vg.Col(170, 170, 180));
                break;
            default:
                v.Arc(x, y + 14, 9, 14, -MathF.PI / 2, MathF.PI / 2, Vg.Col(150, 150, 160), 2.5f);
                v.Line(x, y, x, y + 28, Vg.Col(170, 170, 180), 1.2f);
                break;
        }
    }

    private static void Column(Ctx c, float x, uint col, uint shade)
    {
        var v = c.Vg;
        v.Rect(x - 12, 12, x + 12, F, col, shade, 1.2f);
        v.Line(x - 5, 16, x - 5, F - 6, shade, 1);
        v.Line(x + 5, 16, x + 5, F - 6, shade, 1);
        v.Rect(x - 17, 4, x + 17, 14, col, shade, 1.2f);
        v.Rect(x - 17, F - 8, x + 17, F, col, shade, 1.2f);
    }

    private static void Chandelier(Ctx c, float x, float top, float size)
    {
        var v = c.Vg;
        v.Line(x, top, x, top + (30 * size), Vg.Col(190, 150, 60), 1.5f);
        v.Ellipse(x, top + (36 * size), 30 * size, 7 * size, 0, Vg.Col(220, 180, 80), 2);
        for (var i = -2; i <= 2; i++)
        {
            var cx = x + (i * 13 * size);
            var cy = top + (36 * size) + (MathF.Abs(i) * -2 * size);
            v.Circle(cx, cy - (5 * size), 2.6f * size, Vg.Col(255, 230, 140));
            v.Poly(new Vector2[] { new(cx, cy), new(cx + (2 * size), cy + (5 * size)), new(cx, cy + (10 * size)), new(cx - (2 * size), cy + (5 * size)) }, Vg.Col(200, 230, 255, 200));
            c.Light(cx, cy - (5 * size), 3 * size, Vg.Col(255, 220, 130));
        }
    }
}
