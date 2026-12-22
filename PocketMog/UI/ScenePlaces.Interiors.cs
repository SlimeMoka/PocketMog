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

    // ---------------- Los tres de dentro de siempre ----------------

    /// <summary>Casa de moogle: tablones claros con pompones pintados, vigas y suelo de tarima.</summary>
    private static void DrawHouse(Ctx c)
    {
        var v = c.Vg;
        var w = c.W;
        var wall = Vg.Col(246, 224, 190);
        c.Band(0, F, wall);
        var n = 0;
        for (var x = -6f; x < w; x += 34, n++)
        {
            var tone = Vg.Mix(wall, n % 2 == 0 ? Vg.Col(232, 200, 158) : Vg.Col(255, 240, 214), 0.12f + (Rnd(n, 311) * 0.22f));
            v.Rect(x, 0, x + 33, F, tone);
            v.Line(x + 33.4f, 0, x + 33.4f, F, Vg.Col(204, 168, 126), 1.3f);
            v.Line(x + 1.4f, 0, x + 1.4f, F, Vg.Col(255, 246, 226, 190), 1);
            if (!Fine(c))
                continue;
            var g = 30 + (Rnd(n, 312) * 90);
            v.Curve(x + 11, g, x + 15, g + 28, x + 11, g + 58, Vg.Col(206, 168, 124, 130), 1);
            v.Curve(x + 23, g + 50, x + 20, g + 76, x + 24, g + 104, Vg.Col(206, 168, 124, 130), 1);
            if (Rnd(n, 313) > 0.55f)
            {
                v.Ellipse(x + 17, g + 80, 2.2f, 3.6f, Vg.Col(206, 160, 112, 170));
                v.Ellipse(x + 17, g + 80, 3.8f, 6, 0, Vg.Col(206, 160, 112, 120), 0.9f);
            }
        }

        // Greca de pompones pintada a media altura.
        for (var x = 12f; x < w; x += 24)
        {
            v.Curve(x - 12, F - 52, x, F - 46, x + 12, F - 52, Vg.Col(222, 168, 128, 170), 1.3f);
            v.Circle(x - 12, F - 52, 2.7f, Vg.Col(232, 118, 112, 205));
            v.Heart(x, F - 42, 2.2f, Vg.Col(232, 150, 130, 150));
        }

        WallShade(c, 0.8f);
        if (c.Wide)
        {
            foreach (var x in new[] { 78f, w - 78 })
                Beam(c, x, Craft.Oak);
            Picture(c, 37, 36, 46, 36, 0);
            Picture(c, w - 37, 36, 46, 36, 1);
        }

        Cornice(c, Craft.Oak, 9);
        if (c.Wide)
            Bunting(c, 88, w - 88, 13, 24);
        Skirting(c, Vg.Col(190, 130, 84), 12);
        Planks(c, Vg.Col(216, 162, 110), Vg.Col(164, 112, 72), 40);
    }

    /// <summary>El escenario del Platillo: telón, bombillas, la gran moneda y focos.</summary>
    private static void DrawSaucer(Ctx c)
    {
        var v = c.Vg;
        var w = c.W;
        var mid = w / 2;
        c.Grad(0, F, Vg.Col(64, 30, 92), Vg.Col(152, 60, 124));

        // Pliegues del telón de fondo.
        for (var x = 0f; x < w; x += 22)
        {
            v.Rect(x, 0, x + 8, F, Vg.Col(30, 8, 50, 46));
            v.Line(x + 14, 0, x + 14, F, Vg.Col(255, 170, 230, 26), 3);
        }

        // Rayos y focos que se mueven.
        for (var i = 0; i < 12; i++)
        {
            var a = (i * MathF.PI / 6) + (c.T * 0.06f);
            var (s0, k0) = MathF.SinCos(a);
            var (s1, k1) = MathF.SinCos(a + 0.24f);
            v.Tri(mid, 92, mid + (k0 * 112), 92 + (s0 * 112), mid + (k1 * 112), 92 + (s1 * 112), Vg.Col(255, 214, 130, 26));
        }

        foreach (var s in new[] { -1, 1 })
        {
            var aim = mid + (s * 40) + (MathF.Sin((c.T * 0.7f) + s) * 60);
            var from = mid + (s * w * 0.3f);
            v.Poly(new Vector2[] { new(from - 5, 20), new(from + 5, 20), new(aim + 34, F + 20), new(aim - 34, F + 20) }, s < 0 ? Vg.Col(255, 236, 170, 26) : Vg.Col(170, 220, 255, 26));
        }

        // La gran moneda, con ficha, muescas y estrella que gira.
        var gold = Vg.Col(246, 196, 82);
        v.Circle(mid + 3, 96, 50, Vg.Col(20, 4, 34, 90));
        v.Circle(mid, 92, 50, Vg.Darken(gold, 0.16f), Ink(gold), 2);
        v.Circle(mid - 1, 91, 47, gold);
        for (var i = 0; i < 24; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 24);
            v.Circle(mid + (k * 42.4f), 92 + (s * 42.4f), 2.1f, i % 2 == 0 ? Vg.Lighten(gold, 0.65f) : Vg.Darken(gold, 0.26f));
        }

        v.Circle(mid, 92, 37, Vg.Darken(gold, 0.2f), Ink(gold), 1.2f);
        v.Circle(mid + 0.6f, 92.8f, 35, Vg.Lighten(gold, 0.18f));
        v.Star(mid + 1.4f, 94, 29, Vg.Darken(gold, 0.26f), c.T * 0.3f);
        v.Star(mid, 92, 28, Vg.Col(255, 244, 178), c.T * 0.3f);
        v.Arc(mid, 92, 45, 45, 3.6f, 4.6f, Vg.Col(255, 255, 255, 200), 2.6f);
        var glint = (c.T * 0.4f) % 1;
        v.Star(mid - 32 + (glint * 60), 62 + (glint * 50), 8 * MathF.Sin(glint * MathF.PI), Craft.White, c.T);

        // Estrellas de los lados.
        foreach (var s in new[] { -1, 1 })
        {
            var x = mid + (s * w * 0.285f);
            v.Line(x, 14, x, 82, Vg.Col(240, 200, 110, 190), 1);
            v.Star(x + 1, 91, 15 + (MathF.Sin(c.T * 2) * s), Ink(gold), s * c.T * 0.4f);
            v.Star(x, 90, 13.6f + (MathF.Sin(c.T * 2) * s), Vg.Col(255, 222, 116), s * c.T * 0.4f);
            v.Star(x, 90, 6.6f, Vg.Col(255, 246, 196), s * c.T * 0.4f);
        }

        // Confeti.
        for (var i = 0; i < 22; i++)
        {
            var k = ((c.T * (0.05f + (Rnd(i, 321) * 0.03f))) + Rnd(i, 322)) % 1;
            var e = v.At(new Vector2((Rnd(i, 323) * w) + (MathF.Sin((c.T * 1.4f) + i) * 8), 16 + (k * (F - 30))), c.T + i);
            e.Rect(-2.2f, -1.2f, 2.2f, 1.2f, Vg.WithAlpha(Vg.Hsv(Rnd(i, 324), 0.5f, 1), 0.9f * MathF.Sin(k * MathF.PI)));
        }

        // Marquesina de bombillas que se encienden por turnos.
        var frame = Vg.Col(196, 52, 84);
        v.Rect(-2, -2, w + 2, 21, frame, Ink(frame), 1.6f);
        v.Line(0, 3, w, 3, Craft.Gold, 1.8f);
        v.Line(0, 18, w, 18, Craft.Gold, 1.8f);
        var bulbs = (int)(w / 20);
        for (var i = 0; i < bulbs; i++)
        {
            var x = (i + 0.5f) * w / bulbs;
            var on = ((int)(c.T * 4) + i) % 3 == 0;
            if (on)
                v.Circle(x, 10.6f, 7, Vg.Col(255, 226, 130, 80));
            v.Circle(x, 10.6f, 3.9f, on ? Vg.Col(255, 240, 160) : Vg.Col(186, 130, 90), Ink(frame), 1);
            v.Circle(x - 1.2f, 9.4f, 1.1f, Vg.Col(255, 255, 255, on ? 255 : 130));
        }

        // Suelo del escenario: tarima roja a franjas y canto dorado.
        c.Band(F, H, Vg.Col(120, 28, 52));
        const float step = 26;
        var j = 0;
        for (var x = mid - (MathF.Ceiling(mid / step) * step) - step; x < w + step; x += step, j++)
        {
            Tile(c, x, x + step, F, H, j % 2 == 0 ? Vg.Col(196, 56, 80) : Vg.Col(170, 42, 68));
            v.Line(Deep(c, x, F), F, Deep(c, x, H), H, Vg.Col(120, 24, 48, 170), 1);
            if (j % 2 == 0)
                v.Star(Deep(c, x + (step / 2), F + 58), F + 58, 4, Vg.Col(240, 180, 110, 150));
        }

        Gloss(c);
        Craft.Round(v, -3, F - 6, w + 3, F + 2, 1, Craft.Gold, Ink(Craft.Gold), 1.3f);
        for (var x = 8f; x < w; x += 16)
            v.Circle(x, F - 2, 1.5f, Vg.Col(255, 246, 200));
        c.Grad(F + 3, F + 14, Vg.Col(40, 4, 26, 90), Vg.Col(40, 4, 26, 0));
        if (!c.Wide)
            return;
        SideCurtain(c, 0, 62, Vg.Col(196, 46, 74), 1);
        SideCurtain(c, w, 62, Vg.Col(196, 46, 74), -1);
        foreach (var x in new[] { 108f, w - 108 })
            LampStand(c, x, F + 8, Vg.Col(240, 190, 80));
    }

    /// <summary>La gran biblioteca de los sabios: librerías en arco, ventanal y lámpara.</summary>
    private static void DrawAcademy(Ctx c)
    {
        var v = c.Vg;
        var w = c.W;
        var wall = Vg.Col(238, 228, 208);
        c.Grad(0, F, Vg.Lighten(wall, 0.2f), Vg.Darken(wall, 0.05f));
        for (var i = 0; i < 60 && Fine(c); i++)
        {
            var (x, y) = (Rnd(i, 331) * w, 16 + (Rnd(i, 332) * (F - 40)));
            Craft.Round(v, x, y, x + 20, y + 9, 1, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(wall, 0.08f) : Vg.Lighten(wall, 0.5f), 0.55f));
        }

        WallShade(c, 0.6f);
        Window(c, w * 0.5f, 26, 64, 118, Vg.Col(232, 206, 150), false, 0, arch: true);

        // Librerías con remate en arco, a los lados del ventanal.
        var wood = Vg.Col(158, 104, 68);
        var half = MathF.Min(43, w * 0.082f);
        var spots = c.Wide ? new[] { 0.085f, 0.255f, 0.745f, 0.915f } : new[] { 0.1f, 0.29f, 0.71f, 0.9f };
        for (var i = 0; i < 4; i++)
        {
            var x = w * spots[i];
            v.Ellipse(x, 48, half + 5, 27, wood, Ink(wood), 1.6f);
            v.Ellipse(x, 48, half - 4, 19, Vg.Col(94, 60, 46), Ink(wood), 1.1f);
            v.Star(x, 40, 7, Craft.Gold);
            Craft.Wood(v, x - half - 5, 47, x + half + 5, F + 1, wood, 1.4f, true, 1.6f);
            v.Rect(x - half + 1, 54, x + half - 1, F - 11, Vg.Col(84, 54, 44), Ink(wood), 1.1f);
            for (var r = 0; r < 5; r++)
            {
                var y = 54 + ((r + 1) * (F - 65) / 5);
                Books(c, x - half + 3, x + half - 3, y - 3, ((F - 65) / 5) - 6, 340 + (i * 31) + (r * 7));
                Craft.Wood(v, x - half + 1, y - 3, x + half - 1, y + 1, Vg.Lighten(wood, 0.1f), 0.4f, false, 0.9f);
            }

            Craft.Block(v, x - half - 9, 44, x + half + 9, 50, 1.4f, Vg.Lighten(wood, 0.14f), 1.3f);
            Craft.Block(v, x - half - 8, F - 8, x + half + 8, F + 2, 1.4f, Vg.Lighten(wood, 0.06f), 1.3f);
        }

        Cornice(c, Vg.Col(250, 242, 224), 10);
        if (c.Wide)
        {
            Ladder(c, 156, F + 4);
            Bust(c, w * 0.355f, F + 6);
            Globe(c, w * 0.645f, F + 8);
        }

        Marble(c, Vg.Col(246, 240, 228), Vg.Col(206, 190, 172));
        FloorRug(c, w * 0.25f, 19, Vg.Col(78, 142, 146), Craft.Gold);
        Chandelier(c, w * 0.5f, 0, 0.72f);
        if (c.Wide)
        {
            Bust(c, w * 0.355f, F + 6);
            Globe(c, w * 0.645f, F + 8);
        }

        if (c.Day > 0.3f)
            Motes(c, Vg.Col(255, 246, 206));
    }

    // ---------------- Interiores nuevos ----------------

    /// <summary>Dibuja un interior nuevo. Falso si el fondo no es de estos.</summary>
    private static bool DrawInterior(Ctx c, string id)
    {
        var v = c.Vg;
        var w = c.W;
        var wide = c.Wide;
        switch (id)
        {
            // 1. Desván humilde: vigas inclinadas, ventanuco redondo y suelo de tablas viejas.
            case "bg_in_attic":
            {
                var wall = Vg.Col(196, 164, 126);
                c.Band(0, F, wall);
                var n = 0;
                for (var x = 0f; x < w; x += 24, n++)
                {
                    var tone = Vg.Darken(wall, Rnd(n, 351) * 0.11f);
                    v.Rect(x, 0, x + 23, F, tone);
                    v.Line(x + 23.5f, 0, x + 23.5f, F, Vg.Col(136, 104, 76), 1.4f);
                    v.Line(x + 1, 0, x + 1, F, Vg.WithAlpha(Vg.Lighten(tone, 0.4f), 0.5f), 1);
                    var g = 60 + (Rnd(n, 352) * 90);
                    v.Curve(x + 9, g, x + 13, g + 24, x + 9, g + 50, Vg.Col(146, 112, 82, 130), 1);
                    if (Rnd(n, 353) > 0.66f)
                    {
                        v.Ellipse(x + 13, g + 62, 2.4f, 3.6f, Vg.Col(140, 104, 74, 190));
                        v.Ellipse(x + 13, g + 62, 4.2f, 6, 0, Vg.Col(140, 104, 74, 130), 0.9f);
                    }
                }

                WallShade(c);
                RoundWindow(c, w * 0.5f, 76, 27, Vg.Col(142, 100, 68));

                // Las dos aguas del tejado, con sus tablas y la viga del borde.
                var roof = Vg.Col(142, 104, 74);
                foreach (var s in new[] { -1, 1 })
                {
                    var e = s < 0 ? 0 : w;
                    float X(float k) => e - (s * k * w * 0.38f);
                    v.Tri(X(-0.02f), -2, X(1), -2, X(-0.02f), 128, roof);
                    for (var i = 1; i < 6; i++)
                    {
                        var k = i / 6f;
                        v.Line(X(0), 128 * (1 - k), X(1 - k), 0, Vg.Darken(roof, 0.3f), 1.4f);
                        v.Line(X(0), (128 * (1 - k)) + 2, X(1 - k), 2, Vg.WithAlpha(Vg.Lighten(roof, 0.3f), 0.6f), 1);
                    }

                    v.Line(X(-0.03f), 132, X(1.03f), -4, Craft.L, 11);
                    v.Line(X(-0.03f), 132, X(1.03f), -4, Vg.Col(168, 118, 78), 8.4f);
                    v.Line(X(-0.03f), 129.6f, X(1.03f), -6.4f, Vg.Col(206, 156, 108), 1.8f);
                    for (var i = 1; i < 5; i++)
                        v.Circle(X(i * 0.21f), 132 - (i * 0.21f * 132), 1.3f, Craft.L);
                }

                Craft.Wood(v, w * 0.3f, 10, w * 0.7f, 20, Vg.Col(168, 118, 78), 1, false, 1.5f);
                HangingLamp(c, w * 0.62f, 60);
                Skirting(c, Vg.Col(156, 112, 78), 8);
                Planks(c, Vg.Col(170, 128, 90), Vg.Col(118, 84, 58), 27);
                if (wide)
                {
                    Crate(c, 34, F + 8, 40);
                    Crate(c, 70, F + 16, 28);
                    Crate(c, 40, F - 33, 26);
                    Trunk(c, w - 46, F + 14);
                    Cobweb(c, 0, 0, 1);
                    Cobweb(c, w, 0, -1);
                }

                Straw(c, 9, Vg.Col(240, 214, 130));
                Motes(c, Vg.Col(255, 245, 200));
                return true;
            }

            // 2. Cabaña de troncos con chimenea de piedra.
            case "bg_in_cabin":
                Logs(c, Vg.Col(186, 126, 80));
                WallShade(c);
                if (wide)
                {
                    Window(c, 62, 62, 58, 64, Vg.Col(146, 96, 62), true, Vg.Col(206, 84, 80));
                    Window(c, w - 62, 62, 58, 64, Vg.Col(146, 96, 62), true, Vg.Col(206, 84, 80));
                    HangingLamp(c, 170, 62);
                    HangingLamp(c, w - 170, 62);
                }

                Fireplace(c, w * 0.5f, F, Vg.Col(176, 166, 160), Vg.Col(112, 100, 98));
                Planks(c, Vg.Col(172, 116, 74), Vg.Col(118, 76, 48), 32);
                Hearth(c);
                if (wide)
                    Firewood(c, 196, F + 6);
                return true;

            // 3. Casita de campo: papel pintado de flores y ventana con cortinas.
            case "bg_in_cottage":
                c.Band(0, F, Vg.Col(252, 240, 218));
                for (var x = 0f; x < w; x += 36)
                    v.Rect(x + 9, 0, x + 27, F, Vg.Col(255, 248, 234));
                for (var y = 20f; y < F - 50; y += 30)
                {
                    for (var x = (((int)(y / 30) % 2) * 18f) + 9; x < w + 8; x += 36)
                    {
                        var pink = ((int)(x / 18) + (int)(y / 30)) % 3 != 0;
                        v.Curve(x, y + 2, x + 3, y + 8, x + 1, y + 13, Vg.Col(146, 190, 130, 210), 1.1f);
                        v.At(new Vector2(x + 2, y + 8), 0.5f).Ellipse(3, 0, 3.4f, 1.5f, Vg.Col(160, 202, 142, 230));
                        v.At(new Vector2(x + 2, y + 9), 2.7f).Ellipse(3, 0, 3, 1.4f, Vg.Col(146, 190, 130, 230));
                        MogPainter.Blossom(v, x, y, 2.5f, pink ? Vg.Col(246, 176, 184) : Vg.Col(178, 196, 240), Vg.Col(252, 222, 130), Vg.Col(214, 140, 150, 110), x);
                    }
                }

                WallShade(c, 0.5f);
                if (wide)
                {
                    Plate(c, 66, 70, Vg.Col(130, 175, 215));
                    Plate(c, 112, 94, Vg.Col(240, 150, 150));
                    Plate(c, w - 66, 70, Vg.Col(150, 195, 130));
                    Plate(c, w - 112, 94, Vg.Col(245, 205, 110));
                }

                Cornice(c, Vg.Col(255, 252, 242), 8);
                Wainscot(c, 52, Vg.Col(182, 212, 172), 50);
                Window(c, w * 0.5f, 40, 72, 82, Vg.Col(255, 252, 244), true, Vg.Col(244, 154, 164));
                Planks(c, Vg.Col(222, 176, 126), Vg.Col(172, 126, 84), 36);
                return true;

            // 4. Habitación de posada: yeso, vigas de madera y farol.
            case "bg_in_inn":
            {
                var plaster = Vg.Col(246, 232, 204);
                c.Band(0, F, plaster);
                for (var i = 0; i < 30 && Fine(c); i++)
                {
                    var (x, y) = (Rnd(i, 361) * w, 20 + (Rnd(i, 362) * (F - 50)));
                    v.Curve(x, y, x + 12, y - 5, x + 26, y + 1, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(plaster, 0.12f) : Craft.White, 0.65f), 2);
                }

                foreach (var (x, y) in new[] { (0.36f, F - 26), (0.58f, 40f), (0.95f, 130f) })
                {
                    for (var k = 0; k < 3; k++)
                        Craft.Block(v, (w * x) - 14 + (k * 10) - (k / 2 * 15), y + (k / 2 * 7), (w * x) - 5 + (k * 10) - (k / 2 * 15), y + 6 + (k / 2 * 7), 1.4f, Vg.Col(214, 142, 110), 0.9f, false);
                }

                WallShade(c, 0.8f);
                var beam = Vg.Col(154, 102, 66);
                v.Line(w * 0.1f, 66, w * 0.45f, 12, Craft.L, 11);
                v.Line(w * 0.1f, 66, w * 0.45f, 12, beam, 8.4f);
                v.Line(w * 0.1f, 63.6f, w * 0.45f, 9.6f, Vg.Lighten(beam, 0.24f), 1.6f);
                foreach (var x in new[] { w * 0.1f, w * 0.45f, w * 0.9f })
                    Beam(c, x, beam, 7, false);
                Craft.Wood(v, -4, -3, w + 4, 15, beam, 1, false, 1.6f);
                for (var x = 18f; x < w; x += 58)
                {
                    v.Circle(x, 6, 1.5f, Craft.L);
                    v.Circle(x, 6, 0.8f, Vg.Col(196, 190, 196));
                }

                Window(c, w * 0.68f, 50, 62, 72, Vg.Col(170, 116, 76), true, Vg.Col(120, 160, 120));
                Lantern(c, w * 0.28f, 74);
                if (wide)
                {
                    Lantern(c, w * 0.835f, 74);
                    Lantern(c, 28, 74);
                    Shelf(c, 128, F - 66, 100);
                    for (var i = 0; i < 4; i++)
                        Mug(c, 94 + (i * 21), F - 66);
                }

                Skirting(c, Vg.Col(160, 108, 70), 9);
                Planks(c, Vg.Col(190, 138, 92), Vg.Col(134, 90, 58), 34);
                FloorRug(c, w * 0.29f, 20, Vg.Col(188, 76, 78), Vg.Col(250, 218, 160));
                return true;
            }

            // 5. Cocina rústica: azulejos, cacharros colgados y ristras.
            case "bg_in_kitchen":
            {
                c.Band(0, F, Vg.Col(254, 244, 222));
                WallShade(c, 0.55f);
                for (var row = 0; row < 6; row++)
                {
                    var y = F - 101 + (row * 15);
                    var n = row;
                    for (var x = -2f; x < w; x += 15, n++)
                    {
                        var blue = n % 2 == 0;
                        Craft.Round(v, x + 0.6f, y + 0.6f, x + 14.4f, y + 14.4f, 1.4f, blue ? Vg.Col(146, 192, 222) : Vg.Col(250, 252, 254), Vg.Col(170, 190, 206), 0.7f);
                        if (!Fine(c))
                            continue;
                        if (!blue)
                            MogPainter.Blossom(v, x + 7.5f, y + 7.5f, 1.7f, Vg.Col(164, 200, 228), Vg.Col(250, 220, 140), 0, 0.4f);
                        else
                            v.Line(x + 2.4f, y + 2.4f, x + 8, y + 2.4f, Vg.Col(255, 255, 255, 150), 1.2f);
                    }
                }

                Craft.Round(v, -4, F - 106, w + 4, F - 100, 1.2f, Vg.Col(94, 146, 190), Ink(Vg.Col(94, 146, 190)), 1.1f);
                Cornice(c, Vg.Col(196, 140, 92), 9);
                Craft.Wood(v, -4, 42, w + 4, 50, Vg.Col(176, 120, 78), 1, false, 1.5f);
                var copper = Vg.Col(226, 138, 88);
                var steel = Vg.Col(178, 184, 200);
                var count = wide ? 7 : 5;
                for (var i = 0; i < count; i++)
                {
                    var e = v.At(new Vector2(34 + (i * (w - 68) / (count - 1)), 48), MathF.Sin((c.T * 0.9f) + i) * 0.02f);
                    e.Curve(0, 0, 4, 5, 0, 8, Craft.L, 1.6f);
                    switch (i switch { 0 or 6 => 1, 1 or 5 => 4, 2 => 0, 4 => 2, _ => 3 })
                    {
                        case 0:
                            // Sartén de cobre.
                            Craft.Round(e, -1.8f, 8, 1.8f, 25, 1.4f, Vg.Col(110, 84, 80), Craft.L, 1.1f);
                            e.Circle(0, 36, 12.6f, Vg.Darken(copper, 0.14f), Craft.L, 1.4f);
                            e.Circle(-0.6f, 35.4f, 9.8f, copper);
                            e.Arc(0, 36, 8, 8, 3.4f, 4.6f, Vg.Lighten(copper, 0.65f), 1.8f);
                            break;
                        case 1:
                            // Cazo.
                            Craft.Round(e, -1.4f, 8, 1.4f, 27, 1.2f, steel, Craft.L, 1);
                            e.Fan(new Vector2(0, 33), new Vector2[] { new(-9, 27), new(9, 27), new(8, 34), new(4, 38.4f), new(-4, 38.4f), new(-8, 34) }, steel, Craft.L, 1.3f);
                            e.Ellipse(0, 27.4f, 9, 2.2f, Vg.Darken(steel, 0.24f), Craft.L, 1);
                            e.Line(-5, 31, -4, 35, Craft.White, 1.4f);
                            break;
                        case 2:
                            // Ristra de ajos.
                            e.Line(0, 6, 0, 46, Vg.Col(206, 176, 120), 2);
                            for (var k = 0; k < 5; k++)
                            {
                                var s = k % 2 == 0 ? -1 : 1;
                                Orb(e, s * 3.6f, 14 + (k * 8), 5.4f, 5.6f, Vg.Col(255, 248, 232), 1);
                                e.Curve(s * 3.6f, 9 + (k * 8), (s * 3.6f) - 1.6f, 14 + (k * 8), s * 3.6f, 19 + (k * 8), Vg.Col(222, 192, 200), 0.8f);
                            }

                            break;
                        case 3:
                            // Olla de cobre.
                            e.Arc(0, 14, 9, 8, MathF.PI, MathF.Tau, Craft.L, 2.6f);
                            e.Arc(0, 14, 9, 8, MathF.PI, MathF.Tau, steel, 1.3f);
                            Craft.Block(e, -12, 14, 12, 33, 4, copper, 1.4f);
                            Craft.Round(e, -13, 13, 13, 17, 1.4f, Vg.Lighten(copper, 0.2f), Craft.L, 1.1f);
                            e.Line(-8.6f, 20, -8.6f, 28, Vg.Lighten(copper, 0.65f), 1.6f);
                            break;
                        default:
                            // Manojo de hierbas y guindillas.
                            for (var k = -2; k <= 2; k++)
                                e.At(new Vector2(0, 12), k * 0.24f).Ellipse(0, 12, 2.8f, 12, k % 2 == 0 ? Vg.Col(134, 184, 112) : Vg.Col(112, 164, 100), Vg.Col(66, 112, 70), 0.9f);
                            for (var k = -1; k <= 1; k++)
                                e.At(new Vector2(k * 3, 14), k * 0.4f).Fan(new Vector2(0, 8), new Vector2[] { new(-2.4f, 2), new(2.4f, 2), new(2, 10), new(0, 18), new(-2, 10) }, Vg.Col(232, 82, 70), Vg.Col(140, 36, 44), 0.9f);
                            Craft.Round(e, -4.6f, 9, 4.6f, 13, 1.4f, Vg.Col(222, 184, 126), Craft.L, 1);
                            break;
                    }
                }

                if (wide)
                {
                    foreach (var x in new[] { 74f, w - 74 })
                    {
                        Shelf(c, x, 118, 104);
                        for (var i = 0; i < 4; i++)
                            Jar(c, x - 36 + (i * 24), 118, Vg.Hsv((x < 100 ? 0.02f : 0.25f) + (i * 0.1f), 0.5f, 0.92f));
                    }
                }

                Skirting(c, Vg.Col(196, 140, 92), 11);
                Tiles(c, Vg.Col(216, 134, 98), Vg.Col(160, 88, 66), 30);
                return true;
            }

            // 6. Taller del artesano: tablero de herramientas y virutas.
            case "bg_in_workshop":
            {
                var wall = Vg.Col(214, 190, 156);
                c.Band(0, F, wall);
                for (var y = 0f; y < F; y += 26)
                {
                    v.Rect(0, y, w, y + 25, Vg.Darken(wall, Rnd((int)y, 371) * 0.07f));
                    v.Line(0, y + 25, w, y + 25, Vg.Col(164, 134, 102), 1.4f);
                    v.Line(0, y + 1, w, y + 1, Vg.Col(240, 222, 192, 170), 1);
                    for (var i = 0; i < 4; i++)
                    {
                        var x = Rnd((int)y + i, 372) * w;
                        v.Curve(x, y + 10, x + 22, y + 14, x + 46, y + 9, Vg.Col(172, 140, 106, 140), 1);
                    }
                }

                WallShade(c, 0.9f);
                var (bx0, bx1) = (w * 0.2f, w * 0.8f);
                Craft.Frame(v, bx0, 34, bx1, 156, 6, Vg.Col(172, 118, 78), Vg.Col(224, 182, 130));
                for (var x = bx0 + 14; x < bx1 - 8 && Fine(c); x += 12)
                {
                    for (var y = 48f; y < 150; y += 12)
                        v.Circle(x, y, 1, Vg.Col(172, 128, 88));
                }

                for (var i = 0; i < 5; i++)
                    Tool(c, bx0 + ((i + 0.6f) * (bx1 - bx0) / 5.2f), 62, i switch { 4 => 0, _ => i });
                v.Circle(w * 0.36f, 131, 14, Vg.Col(190, 194, 210), Craft.L, 1.4f);
                for (var i = 0; i < 14; i++)
                {
                    var (s, k) = MathF.SinCos(i * MathF.Tau / 14);
                    v.Tri((w * 0.36f) + (k * 13.4f) - (s * 2.6f), 131 + (s * 13.4f) + (k * 2.6f), (w * 0.36f) + (k * 13.4f) + (s * 2.6f), 131 + (s * 13.4f) - (k * 2.6f), (w * 0.36f) + (k * 17.4f), 131 + (s * 17.4f), Vg.Col(190, 194, 210));
                }

                v.Circle((w * 0.36f) - 0.6f, 130.4f, 11, Vg.Col(222, 226, 236));
                Craft.Knob(v, w * 0.36f, 131, 3, Vg.Col(120, 118, 134));

                // Plano de un moogle de madera clavado en el tablero.
                var plan = v.At(new Vector2(w * 0.6f, 130), -0.03f);
                plan.Rect(-34, -17, 34, 17, Vg.Col(112, 160, 208), Craft.L, 1.2f);
                for (var i = -3; i <= 3; i++)
                    plan.Line(i * 9.4f, -16, i * 9.4f, 16, Vg.Col(170, 204, 236, 120), 0.8f);
                plan.Line(-33, 0, 33, 0, Vg.Col(170, 204, 236, 120), 0.8f);
                plan.Circle(-12, 2, 9, 0, Craft.White, 1.2f);
                plan.Line(-12, -7, -10, -12, Craft.White, 1.1f);
                plan.Circle(-9, -13, 2.4f, 0, Craft.White, 1.1f);
                plan.Line(6, -8, 28, -8, Craft.White, 1.1f);
                plan.Line(6, -2, 24, -2, Craft.White, 1.1f);
                plan.Line(6, 4, 27, 4, Craft.White, 1.1f);
                Craft.Knob(plan, 0, -14, 2, Vg.Col(232, 88, 84));

                if (wide)
                {
                    foreach (var y in new[] { 78f, 128f })
                    {
                        Shelf(c, 59, y, 98);
                        Shelf(c, w - 59, y, 98);
                    }

                    Gear(c, 34, 61, 13, c.T * 0.6f);
                    Gear(c, 61, 64, 10, -c.T * 0.78f);
                    Jar(c, 90, 78, Vg.Col(214, 140, 90));
                    for (var i = 0; i < 3; i++)
                        Craft.Wood(v, 20 + (i * 27), 111, 43 + (i * 27), 128, Vg.Col(196 - (i * 16), 142 - (i * 8), 92), 1.2f, i % 2 == 0, 1.2f);
                    for (var i = 0; i < 4; i++)
                        Jar(c, w - 95 + (i * 24), 78, Vg.Hsv(0.05f + (i * 0.17f), 0.42f, 0.92f));
                    Craft.Wood(v, w - 98, 122, w - 22, 128, Vg.Col(222, 172, 116), 1, false, 1.2f);
                    Craft.Wood(v, w - 92, 116, w - 34, 122, Vg.Col(204, 150, 98), 1, false, 1.2f);
                }

                Skirting(c, Vg.Col(172, 118, 78), 10);
                Planks(c, Vg.Col(200, 152, 104), Vg.Col(144, 102, 68), 34);
                for (var i = 0; i < 12; i++)
                {
                    // Virutas rizadas.
                    var (x, y) = (Rnd(i, 373) * w, F + 14 + (Rnd(i, 374) * 62));
                    v.Arc(x, y, 3.6f, 2.8f, 0.4f, 5.6f, Vg.Col(150, 104, 66), 2.6f);
                    v.Arc(x, y, 3.6f, 2.8f, 0.4f, 5.6f, Vg.Col(248, 214, 154), 1.4f);
                }

                return true;
            }

            // 7. Cuarto infantil: rayas pastel, nubes y estrellas.
            case "bg_in_nursery":
                for (var x = 0f; x < w; x += 24)
                {
                    v.Rect(x, 0, x + 12, F, Vg.Col(255, 232, 240));
                    v.Rect(x + 12, 0, x + 24, F, Vg.Col(232, 240, 254));
                    v.Line(x + 12, 0, x + 12, F, Vg.Col(255, 255, 255, 200), 1.4f);
                }

                WallShade(c, 0.36f);
                for (var i = 0; i < 4; i++)
                {
                    var x = 48 + (i * (w - 96) / 3);
                    var y = 56 + (i % 2 * 34) + (MathF.Sin((c.T * 0.5f) + i) * 3);
                    v.Line(x, 0, x, y - 8, Vg.Col(220, 200, 224, 200), 1);
                    Craft.Cloud(v.At(new Vector2(x, y)), [new(-15, 1, 8), new(-5, -5, 11), new(8, -3, 10), new(18, 2, 7)], Craft.White, Vg.Col(226, 232, 250), Vg.Col(190, 196, 226));
                    foreach (var s in new[] { -1, 1 })
                    {
                        v.Line(x + (s * 11), y + 8, x + (s * 11), y + 18, Vg.Col(220, 200, 224, 200), 1);
                        v.Star(x + (s * 11), y + 23, 5.4f, s < 0 ? Vg.Col(255, 224, 130) : Vg.Col(255, 190, 206), (c.T * 0.4f) + i);
                    }

                    v.Arc(x - 4, y - 1, 1.8f, 1.4f, 0.2f, 2.9f, Vg.Col(150, 130, 170), 1.1f);
                    v.Arc(x + 5, y - 1, 1.8f, 1.4f, 0.2f, 2.9f, Vg.Col(150, 130, 170), 1.1f);
                }

                if (wide)
                {
                    Window(c, w * 0.5f, 52, 62, 66, Vg.Col(255, 252, 246), true, Vg.Col(186, 206, 246));
                    Bunting(c, 0, w, 8, 20);
                }

                Wainscot(c, 40, Vg.Col(206, 232, 206), 44);
                Planks(c, Vg.Col(246, 224, 190), Vg.Col(206, 176, 140), 36);
                FloorRug(c, w * 0.27f, 19, Vg.Col(168, 206, 242), Vg.Col(255, 246, 214));
                if (wide)
                {
                    Blocks(c, 50, F + 16);
                    Ball(c, w - 52, F + 28);
                }

                return true;

            // 8. Biblioteca: estanterías llenas de libros de colores.
            case "bg_in_library":
            {
                c.Band(0, F, Vg.Col(86, 56, 46));
                var wood = Vg.Col(158, 104, 66);
                var bays = wide ? 4 : 3;
                var (from, to) = wide ? (34f, w - 34) : (4f, w - 4);
                var bay = (to - from) / bays;
                const float gap = 44;
                for (var row = 0; row < 5; row++)
                {
                    var y = 18 + ((row + 1) * gap);
                    for (var b = 0; b < bays; b++)
                        Books(c, from + (b * bay) + 7, from + ((b + 1) * bay) - 6, y, gap - 9, 400 + (row * 17) + (b * 53));
                    c.Grad(y - gap + 6, y - gap + 15, Vg.Col(30, 14, 20, 120), Vg.Col(30, 14, 20, 0));
                    Craft.Wood(v, from - 4, y, to + 4, y + 6, Vg.Lighten(wood, 0.06f), 0.5f, false, 1.1f);
                }

                for (var b = 0; b <= bays; b++)
                    Craft.Wood(v, from + (b * bay) - 5, 8, from + (b * bay) + 5, F, wood, 0.8f, true, 1.4f);
                Cornice(c, Vg.Col(176, 118, 76), 14);
                for (var b = 0; b <= bays; b++)
                {
                    Craft.Block(v, from + (b * bay) - 8, 12, from + (b * bay) + 8, 20, 1.4f, Vg.Lighten(wood, 0.18f), 1.2f);
                    MogPainter.Blossom(v, from + (b * bay), 6, 2.6f, Craft.Gold, Vg.Lighten(Craft.Gold, 0.5f), Ink(Craft.Gold));
                }

                WallShade(c, 0.5f);
                Skirting(c, Vg.Lighten(wood, 0.05f), 10);
                Planks(c, Vg.Col(164, 108, 70), Vg.Col(108, 68, 46), 32);
                FloorRug(c, w * 0.3f, 20, Vg.Col(168, 60, 74), Craft.Gold);
                if (!wide)
                    return true;
                foreach (var x in new[] { 17f, w - 17 })
                {
                    Craft.Wood(v, x - 14, 6, x + 14, F + 1, Vg.Lighten(wood, 0.04f), 1, true, 1.5f);
                    Craft.Round(v, x - 9, 34, x + 9, F - 26, 2, 0, Vg.WithAlpha(Craft.L, 0.5f), 1.2f);
                    Craft.Block(v, x - 5, 122, x + 5, 127, 1.4f, Craft.Gold, 1.2f);
                    v.Curve(x, 126, x, 134, x, 138, Craft.Gold, 2);
                    var at = Craft.Candle(v, x, 122, 3.4f, 14, c.T, x);
                    AddLight(v.P(at), 5 * v.Scale, Vg.Col(255, 200, 110));
                }

                Ladder(c, 108, F + 6);
                return true;
            }

            // 9. Salón de té de Kugane: paneles shoji y tatami.
            case "bg_in_tea":
            {
                var wood = Vg.Col(150, 98, 66);
                var paper = Vg.Mix(Vg.Col(255, 226, 170), Vg.Col(255, 250, 234), c.Day);
                c.Band(0, F, paper);

                // Sombra de bambú al otro lado del papel.
                for (var i = 0; i < 7; i++)
                {
                    var x = (w * (0.05f + (i * 0.15f))) + (Rnd(i, 381) * 14);
                    var sway = MathF.Sin((c.T * 0.7f) + i) * 3;
                    var col = Vg.Col(120, 140, 110, 44);
                    v.Curve(x, F, x + 3, F * 0.5f, x + 8 + sway, 20, col, 4);
                    for (var k = 0; k < 5; k++)
                        v.At(new Vector2(x + 4 + (sway * k * 0.2f), F - 60 - (k * 30)), (k % 2 == 0 ? -0.5f : 3.4f) + (sway * 0.03f)).Ellipse(12, 0, 12, 2.4f, col);
                }

                var panel = w / MathF.Round(w / 74);
                for (var x = 0f; x < w - 1; x += panel)
                {
                    for (var k = 1; k < 4; k++)
                        v.Line(x + (panel * k / 4), 22, x + (panel * k / 4), F - 46, Vg.Col(196, 152, 108), 1.3f);
                    for (var y = 46f; y < F - 50; y += 27)
                        v.Line(x, y, x + panel, y, Vg.Col(196, 152, 108), 1.3f);
                    Craft.Wood(v, x + 3, F - 46, x + panel - 3, F - 6, Vg.Col(198, 142, 96), 0.8f, false, 1.1f);
                    v.Ellipse(x + (panel / 2), F - 26, 9, 7, 0, Vg.Col(150, 98, 66, 170), 1.3f);
                    MogPainter.Blossom(v, x + (panel / 2), F - 26, 2.4f, Vg.Col(244, 190, 176), Craft.Gold, 0);
                }

                for (var x = 0f; x < w + 1; x += panel)
                    Craft.Wood(v, x - 4, 10, x + 4, F, wood, 0.6f, true, 1.3f);
                Craft.Wood(v, -4, 13, w + 4, 22, wood, 0.6f, false, 1.4f);
                Cornice(c, Vg.Col(128, 82, 58), 10);
                Craft.Wood(v, -4, F - 7, w + 4, F + 1, wood, 0.6f, false, 1.4f);

                // Pergamino colgado: rama de cerezo y luna.
                var s2 = v.At(new Vector2(w * 0.5f, 36), MathF.Sin(c.T * 0.6f) * 0.008f);
                Craft.Round(s2, -30, 3, 36, 131, 1, Vg.Col(60, 30, 30, 50));
                Craft.Round(s2, -33, 0, 33, 128, 1, Vg.Col(150, 176, 190), Craft.L, 1.3f);
                Craft.Round(s2, -27, 12, 27, 116, 0.6f, Vg.Col(255, 250, 238), Vg.Col(150, 130, 120), 0.9f);
                s2.Circle(9, 34, 11, Vg.Col(250, 206, 130, 200));
                var bark = Vg.Col(108, 78, 78);
                s2.Curve(-24, 104, -8, 84, -10, 66, bark, 4.4f);
                s2.Curve(-10, 68, -6, 50, 12, 48, bark, 2.8f);
                s2.Curve(-9, 60, -18, 52, -19, 40, bark, 2);
                for (var i = 0; i < 9; i++)
                    MogPainter.Blossom(s2, -20 + (Rnd(i, 382) * 38), 38 + (Rnd(i, 383) * 28), 2.9f, i % 3 == 0 ? Vg.Col(255, 232, 238) : Vg.Col(250, 178, 200), Craft.Gold, Vg.Col(214, 120, 150), i);
                Craft.Rod(s2, 37, 0, wood);
                Craft.Rod(s2, 37, 128, wood);

                Tatami(c);
                if (wide)
                {
                    foreach (var x in new[] { 124f, w - 124 })
                        PaperLantern(c, x, 48);
                    Bonsai(c, 56, F + 8);
                    PaperLamp(c, w - 54, F + 10);
                }

                return true;
            }

            // 10. Invernadero: cristaleras que dejan ver el cielo y plantas por todas partes.
            case "bg_in_greenhouse":
            {
                Sky(c, Vg.Col(140, 206, 246), Vg.Col(222, 244, 250), F);
                Clouds(c, 40, Vg.Col(255, 255, 255, 215), 0.6f);
                Hills(c, F - 6, Vg.Col(166, 216, 164), Vg.Col(146, 204, 146), 70);
                for (var i = 0; i < 6; i++)
                    Foliage(v, (i + 0.4f) * w / 5.4f, F - 30, 20 + (Rnd(i, 391) * 9), Vg.Col(136, 194, 134), i, c.T);
                var iron = Vg.Col(240, 248, 244);
                var ink = Vg.Col(134, 170, 162);
                var pane = w / MathF.Round(w / 52);
                for (var x = pane / 2; x < w; x += pane)
                {
                    v.Poly(new Vector2[] { new(x - (pane * 0.36f), 128), new(x + (pane * 0.1f), 62), new(x + (pane * 0.28f), 62), new(x - (pane * 0.18f), 128) }, Vg.Col(255, 255, 255, 46));
                    v.Arc(x, 52, pane / 2, 26, MathF.PI, MathF.Tau, ink, 4.4f);
                    v.Arc(x, 52, pane / 2, 26, MathF.PI, MathF.Tau, iron, 2.8f);
                }

                foreach (var y in new[] { 54f, 112f, 168f })
                {
                    v.Line(0, y, w, y, ink, 5);
                    v.Line(0, y, w, y, iron, 3.2f);
                }

                for (var x = 0f; x < w + 1; x += pane)
                {
                    v.Line(x, 0, x, F, ink, 6);
                    v.Line(x, 0, x, F, iron, 4);
                    foreach (var y in new[] { 54f, 112f, 168f })
                        Craft.Knob(v, x, y, 2.6f, iron);
                }

                // Zócalo de ladrillo y hiedra.
                var brick = Vg.Col(224, 160, 130);
                c.Band(F - 20, F, Ink(brick));
                for (var row = 0; row < 2; row++)
                {
                    for (var x = -10f + (row * 9); x < w; x += 18)
                        Craft.Round(v, x, F - 19.4f + (row * 9.8f), x + 17, F - 10.4f + (row * 9.8f), 1.2f, Vg.Darken(brick, Rnd((int)x, 392 + row) * 0.13f));
                }

                Craft.Block(v, -4, F - 24, w + 4, F - 18, 1, Vg.Col(248, 240, 224), 1.2f);
                Tiles(c, Vg.Col(232, 222, 202), Vg.Col(184, 170, 148), 32);
                var pots = wide ? 6 : 5;
                for (var i = 0; i < pots; i++)
                    PottedPlant(c, 24 + (i * (w - 48) / (pots - 1)), F + 3, i);
                for (var i = 0; i < (wide ? 5 : 4); i++)
                    HangingPlant(c, 60 + (i * (w - 120) / (wide ? 4 : 3)), 36 + (i % 2 * 18), i);
                Butterfly(c, w * 0.33f, 112, Vg.Col(255, 190, 90), 1);
                Butterfly(c, w * 0.7f, 134, Vg.Col(150, 190, 255), 4);
                return true;
            }

            // 11. Observatorio: cúpula con estrellas, rendija abierta y telescopio.
            case "bg_in_observatory":
                DrawObservatory(c);
                return true;

            // 12. Salón de baile: ventanales en arco, suelo de ajedrez y lámpara de araña.
            case "bg_in_ballroom":
            {
                var wall = Vg.Col(252, 236, 218);
                c.Grad(0, F, Vg.Col(255, 244, 230), wall);
                Damask(c, Vg.Col(246, 222, 200), 36);
                WallShade(c, 0.5f);
                Wainscot(c, 44, Vg.Col(250, 238, 222), 50);
                for (var i = 0; i < 3; i++)
                    Window(c, w * (0.2f + (i * 0.3f)), 34, 54, 146, Vg.Col(240, 208, 130), false, 0, arch: true);
                for (var i = 0; i < 2; i++)
                    Pilaster(c, w * (0.35f + (i * 0.3f)), Vg.Col(255, 246, 232), Craft.Gold);
                Cornice(c, Vg.Col(255, 248, 236), 12);
                for (var x = 9f; x < w; x += 18)
                    v.Heart(x, 8, 2.4f, Vg.Col(240, 204, 120));
                if (wide)
                {
                    Column(c, 30, Vg.Col(255, 248, 236), Vg.Col(218, 192, 160));
                    Column(c, w - 30, Vg.Col(255, 248, 236), Vg.Col(218, 192, 160));
                    Chandelier(c, w * 0.35f, 0, 0.62f);
                    Chandelier(c, w * 0.65f, 0, 0.62f);
                }

                Checker(c, Vg.Col(252, 246, 236), Vg.Col(94, 84, 112));
                Chandelier(c, w * 0.5f, 0, 1f);
                return true;
            }

            // 13. Sala del trono: alfombra roja, estandartes y columnas doradas.
            case "bg_in_throne":
            {
                c.Grad(0, F, Vg.Col(176, 58, 68), Vg.Col(136, 38, 52));
                Damask(c, Vg.Col(196, 80, 84), 34);
                WallShade(c);
                foreach (var x in new[] { w * 0.25f, w * 0.75f })
                {
                    var e = v.At(new Vector2(x, 22));
                    Craft.Rod(e, 21, 0, Craft.Gold);
                    Craft.Pennant(e, 18, 1, 114, 18, Vg.Col(72, 98, 184), Craft.Gold, MathF.Sin((c.T * 0.9f) + x) * 1.4f);
                    e.Star(0, 38, 11, Ink(Craft.Gold));
                    e.Star(0, 38, 9.4f, Craft.Gold);
                    e.Curve(-9, 58, 0, 66, 9, 58, Craft.Gold, 2);
                    Orb(e, 0, 78, 5, 5, Vg.Col(236, 96, 100), 1);
                }

                for (var i = 0; i < 4; i++)
                    Column(c, w * (0.12f + (i * 0.25f)), Vg.Col(250, 214, 122), Vg.Col(206, 156, 72));
                Cornice(c, Vg.Col(240, 196, 98), 9);
                Skirting(c, Vg.Col(226, 178, 84), 9);
                Tiles(c, Vg.Col(234, 222, 200), Vg.Col(186, 170, 146), 38);
                Runner(c, 40, 74, Vg.Col(204, 52, 66));
                Throne(c, w * 0.5f, F + 4);
                if (wide)
                {
                    Brazier(c, 34, F + 10);
                    Brazier(c, w - 34, F + 10);
                }

                return true;
            }

            // 14. Palacio de cristal: paredes de cristal que brillan.
            case "bg_in_crystal":
            {
                c.Grad(0, F, Vg.Col(146, 178, 240), Vg.Col(222, 234, 254));
                for (var i = 0; i < 18; i++)
                {
                    // Facetas de la pared.
                    var (x, y, r) = (Rnd(i, 401) * w, Rnd(i, 402) * F, 40 + (Rnd(i, 403) * 40));
                    v.Tri(x - r, y + (r * 0.5f), x + (r * 0.8f), y + (r * 0.7f), x + (r * 0.1f), y - r, Vg.Col(255, 255, 255, 18 + (i % 3 * 9)));
                }

                for (var i = 0; i < 10; i++)
                {
                    var x = (i + 0.5f) * w / 10;
                    var h = 104 + (Rnd(i, 404) * 58) + (i % 2 * 34);
                    var glow = 0.5f + (0.5f * MathF.Sin((c.T * 1.3f) + i));
                    Gem(v.At(new Vector2(x, F + 2), (Rnd(i, 405) - 0.5f) * 0.08f), 17, h, Vg.Mix(Vg.Hsv(0.56f + (Rnd(i, 406) * 0.18f), 0.26f, 0.97f), Craft.White, 0.16f * glow));
                    if (i % 3 == 1)
                        c.Light(x, F - (h * 0.7f), 4, Vg.Col(150, 210, 255));
                }

                Cornice(c, Vg.Col(214, 226, 252), 9);
                for (var i = 0; i < 9; i++)
                    Stalactite(c, w * (0.03f + (i * 0.118f)), 20 + (Rnd(i, 407) * 22), Vg.Col(196, 214, 250));
                Tiles(c, Vg.Col(236, 242, 255), Vg.Col(180, 200, 238), 32);
                Gloss(c);
                for (var i = 0; i < 12; i++)
                {
                    var k = ((c.T * 0.12f) + (i * 0.37f)) % 1f;
                    v.Star(Rnd(i, 408) * w, F - (k * 200), 3 * MathF.Sin(k * MathF.PI), Vg.Col(255, 255, 255, 235), c.T + i);
                }

                if (wide)
                    Chandelier(c, w * 0.5f, 0, 0.9f);
                return true;
            }

            // 15. Suite real: damasco dorado, cortinas de terciopelo y suelo de mármol.
            case "bg_in_royal":
                c.Grad(0, F, Vg.Col(158, 48, 74), Vg.Col(132, 36, 62));
                Damask(c, Vg.Col(196, 96, 94), 38);
                WallShade(c);
                Wainscot(c, 46, Vg.Col(250, 238, 220), 48);
                if (wide)
                {
                    foreach (var x in new[] { 66f, w - 66 })
                        Mirror(c, x, 106);
                }

                Window(c, w * 0.5f, 32, 82, 124, Vg.Col(246, 208, 112), true, Vg.Col(190, 48, 72), arch: true);
                Cornice(c, Vg.Col(246, 206, 112), 9);
                for (var x = 8f; x < w; x += 16)
                    v.Circle(x, 4.4f, 1.7f, Vg.Col(255, 244, 200), Ink(Craft.Gold), 0.7f);
                Marble(c, Vg.Col(250, 244, 238), Vg.Col(222, 198, 188));
                Chandelier(c, w * 0.23f, 0, 0.74f);
                Chandelier(c, w * 0.77f, 0, 0.74f);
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

    // ---------------- Lo propio de cada habitación ----------------

    private static void Straw(Ctx c, int n, uint col)
    {
        for (var i = 0; i < n; i++)
        {
            var (x, y) = (Rnd(i, 411) * c.W, F + 14 + (Rnd(i, 412) * 64));
            for (var k = 0; k < 3; k++)
                c.Vg.Line(x - 6 + (k * 2), y + (k * 1.6f), x + 7 - k, y - 2 + (k * 2.2f), k == 1 ? Vg.Darken(col, 0.2f) : col, 1.2f);
        }
    }

    /// <summary>Pared de troncos con vetas y nudos.</summary>
    private static void Logs(Ctx c, uint col)
    {
        var v = c.Vg;
        const float d = 20.35f;
        for (var i = 0; i * d < F; i++)
        {
            var y = i * d;
            var tone = Vg.Darken(col, Rnd(i, 421) * 0.1f);
            v.Rect(0, y, c.W, y + d, tone);
            v.Rect(0, y + 2.4f, c.W, y + 6.4f, Vg.WithAlpha(Vg.Lighten(tone, 0.3f), 0.7f));
            v.Rect(0, y + d - 5.4f, c.W, y + d, Vg.WithAlpha(Vg.Darken(tone, 0.34f), 0.6f));
            v.Line(0, y + d, c.W, y + d, Vg.Darken(col, 0.5f), 1.7f);
            for (var k = 0; k < 7 && Fine(c); k++)
            {
                var x = (Rnd((i * 9) + k, 422) * (c.W + 60)) - 40;
                v.Curve(x, y + 9, x + 20, y + 12 + (k % 2 * 2), x + 44, y + 9.4f, Vg.WithAlpha(Vg.Darken(tone, 0.32f), 0.6f), 1);
                if (k > 1)
                    continue;
                v.Ellipse(x + 20, y + 11, 4.6f, 3.4f, Vg.Darken(tone, 0.22f), Vg.WithAlpha(Vg.Darken(tone, 0.5f), 0.8f), 1);
                v.Ellipse(x + 20, y + 11, 2, 1.4f, Vg.Darken(tone, 0.42f));
            }
        }
    }

    /// <summary>Losa de piedra delante de la chimenea, con la luz del fuego en el suelo.</summary>
    private static void Hearth(Ctx c)
    {
        var x = c.W * 0.5f;
        var flick = 0.85f + (0.15f * MathF.Sin(c.T * 6));
        c.Vg.Ellipse(x, F + 18, 110, 20, Vg.Col(255, 180, 90, (int)(34 * flick)));
        c.Vg.Ellipse(x, F + 12, 72, 12, Vg.Col(255, 200, 110, (int)(40 * flick)));
        for (var i = 0; i < 6; i++)
            Craft.Block(c.Vg, x - 60 + (i * 20), F - 1, x - 41 + (i * 20), F + 6, 1.8f, Vg.Darken(Vg.Col(184, 174, 168), Rnd(i, 431) * 0.12f), 1.1f, false);
    }

    /// <summary>Papel adamascado: motivos florales a juego en tresbolillo.</summary>
    private static void Damask(Ctx c, uint col, float step)
    {
        var v = c.Vg;
        var row = 0;
        for (var y = 22f; y < F - 24; y += step * 0.8f, row++)
        {
            for (var x = (row % 2 * step * 0.5f) + 4; x < c.W + 10; x += step)
            {
                v.Poly(new Vector2[] { new(x, y - 9), new(x + 3.4f, y - 1), new(x, y + 5), new(x - 3.4f, y - 1) }, col);
                if (!Fine(c))
                    continue;
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(x, y + 5, x + (s * 9), y + 4, x + (s * 7), y - 5, col, 1.8f);
                    v.Curve(x, y + 7, x + (s * 6), y + 10, x + (s * 9), y + 7, col, 1.4f);
                    v.Circle(x + (s * 6.4f), y - 5.4f, 1.6f, col);
                }

                v.Circle(x, y + 9.4f, 1.6f, col);
            }
        }
    }

    /// <summary>Pilastra plana con molduras doradas.</summary>
    private static void Pilaster(Ctx c, float x, uint col, uint trim)
    {
        var v = c.Vg;
        v.Rect(x - 9, 12, x + 9, F, col, Vg.WithAlpha(Ink(trim), 0.8f), 1.2f);
        Craft.Round(v, x - 5.4f, 34, x + 5.4f, F - 26, 2, Vg.Darken(col, 0.05f), trim, 1.3f);
        MogPainter.Blossom(v, x, 60, 2.4f, Vg.Lighten(trim, 0.3f), trim, Ink(trim));
        MogPainter.Blossom(v, x, F - 44, 2.4f, Vg.Lighten(trim, 0.3f), trim, Ink(trim));
        Craft.Block(v, x - 12, 14, x + 12, 24, 1.6f, trim, 1.2f);
        Craft.Block(v, x - 12, F - 12, x + 12, F + 1, 1.6f, col, 1.2f);
    }

    /// <summary>Alfombra de pasillo que viene desde el fondo, con ribete dorado.</summary>
    private static void Runner(Ctx c, float back, float front, uint col)
    {
        var v = c.Vg;
        var x = c.W * 0.5f;
        float X(float k, float t) => x + (k * (back + ((front - back) * t)));
        v.Poly(new Vector2[] { new(X(-1, 0), F), new(X(1, 0), F), new(X(1, 1), H), new(X(-1, 1), H) }, col, Ink(col), 1.5f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Line(X(s * 0.86f, 0), F + 1, X(s * 0.86f, 1), H, Craft.Gold, 2.6f);
            v.Line(X(s * 0.77f, 0), F + 1, X(s * 0.77f, 1), H, Vg.Lighten(Craft.Gold, 0.3f), 1);
        }

        for (var i = 0; i < 4; i++)
        {
            var t = (i + 0.5f) / 4;
            var y = F + (t * (H - F));
            var k = 0.6f + (t * 0.5f);
            v.Poly(new Vector2[] { new(x - (13 * k), y), new(x, y - (6 * k)), new(x + (13 * k), y), new(x, y + (6 * k)) }, Vg.Lighten(col, 0.14f), Craft.Gold, 1.2f);
            v.Ellipse(x, y, 3.4f * k, 1.8f * k, Craft.Gold);
        }

        c.Grad(F, F + 10, Vg.Col(40, 10, 20, 70), Vg.Col(40, 10, 20, 0));
    }

    /// <summary>El trono: respaldo alto acolchado con corona y pompón, sobre dos escalones.</summary>
    private static void Throne(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var gold = Craft.Gold;
        var velvet = Vg.Col(206, 58, 74);
        v.Ellipse(0, 2, 56, 5, Vg.Col(50, 10, 20, 90));
        Craft.Block(v, -50, -7, 50, 1, 1.4f, Vg.Col(240, 228, 208), 1.4f, false);
        Craft.Block(v, -41, -14, 41, -6, 1.4f, Vg.Col(248, 238, 220), 1.4f, false);
        v.Fan(new Vector2(0, -70), Craft.Soft(new Vector2(-26, -16), new(-27, -84), new(-24, -104), new(-12, -108), new(0, -122), new(12, -108), new(24, -104), new(27, -84), new(26, -16)), gold, Craft.L, 1.7f);
        Craft.Tufted(v, -20, -98, 20, -40, 3, 4, velvet, gold);
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Knob(v, s * 26, -108, 4.4f);
            v.Curve(s * 24, -104, s * 30, -90, s * 24, -76, Vg.Lighten(gold, 0.5f), 1.4f);
            Craft.Block(v, (s * 29) - 5, -48, (s * 29) + 5, -14, 2, gold, 1.5f);
            Craft.Block(v, (s * 29) - 7, -53, (s * 29) + 7, -46, 3, velvet, 1.4f);
            Craft.Knob(v, s * 29, -20, 2.6f, Vg.Col(110, 190, 220));
        }

        Craft.Block(v, -24, -32, 24, -14, 1.6f, gold, 1.5f);
        Craft.Pillow(v, 0, -37, 46, 13, Vg.Lighten(velvet, 0.08f), gold);
        for (var i = -2; i <= 2; i++)
            ItemPainter.Gem(v, i * 9, -23, 2.7f, i % 2 == 0 ? Vg.Col(110, 190, 220) : Vg.Col(232, 90, 110));
        v.Curve(0, -121, 1, -127, 3, -130, Craft.L, 1.8f);
        Orb(v, 4, -135, 6, 6, Vg.Col(236, 74, 82), 1.3f);
        Shine(v, 4, -135, 3, Vg.Col(255, 170, 150));
    }

    /// <summary>Espejo ovalado con marco dorado.</summary>
    private static void Mirror(Ctx c, float x, float y)
    {
        var v = c.Vg;
        v.Ellipse(x + 2, y + 3, 30, 39, Vg.Col(60, 10, 30, 80));
        v.Ellipse(x, y, 30, 39, Craft.Gold, Ink(Craft.Gold), 1.6f);
        for (var i = 0; i < 20; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 20);
            v.Circle(x + (k * 27.4f), y + (s * 36.4f), 1.7f, Vg.Lighten(Craft.Gold, 0.55f));
        }

        v.Ellipse(x, y, 24.4f, 33.4f, Vg.Col(214, 226, 240), Ink(Craft.Gold), 1.3f);
        v.Ellipse(x + 2, y + 3, 21, 29, Vg.Col(230, 238, 248));
        v.Poly(new Vector2[] { new(x - 16, y + 12), new(x + 4, y - 24), new(x + 11, y - 20), new(x - 11, y + 20) }, Vg.Col(255, 255, 255, 170));
        v.Line(x - 5, y + 22, x + 15, y - 14, Vg.Col(255, 255, 255, 170), 1.6f);
        foreach (var s in new[] { -1, 1 })
            v.Curve(x, y - 40, x + (s * 10), y - 50, x + (s * 15), y - 38, Craft.Gold, 2.6f);
        v.Heart(x, y - 43, 6.4f, Ink(Craft.Gold));
        v.Heart(x, y - 43, 5, Vg.Col(236, 90, 104));
    }

    /// <summary>Suelo de tatami: esteras con trama y ribete de tela.</summary>
    private static void Tatami(Ctx c)
    {
        var v = c.Vg;
        var mat = Vg.Col(216, 214, 148);
        c.Band(F, H, Vg.Darken(mat, 0.3f));
        const float step = 88;
        var mid = F + 34;
        var row = 0;
        foreach (var (y0, y1) in new[] { (F, mid), (mid, H) })
        {
            var n = 0;
            for (var x = (c.W / 2) - (step * 4) - (row * step / 2); x < c.W + step; x += step, n++)
            {
                var tone = Vg.Mix(mat, (n + row) % 2 == 0 ? Vg.Col(232, 228, 170) : Vg.Col(196, 200, 128), 0.45f);
                Tile(c, x + 1, x + step - 1, y0 + 0.6f, y1 - 0.6f, tone);
                for (var k = 1; k < 9 && Fine(c); k++)
                {
                    var y = y0 + ((y1 - y0) * k / 9);
                    v.Line(Deep(c, x + 3, y), y, Deep(c, x + step - 3, y), y, Vg.WithAlpha(Vg.Darken(tone, 0.2f), 0.5f), 0.9f);
                }

                foreach (var (a, b) in new[] { (x + 1, x + 6), (x + step - 6, x + step - 1) })
                    Tile(c, a, b, y0 + 0.6f, y1 - 0.6f, Vg.Col(92, 128, 112));
            }

            row++;
        }

        WallFoot(c);
    }

    /// <summary>Maceta con una planta: 0 hojas grandes, 1 flores, 2 palmerita, 3 cactus con flor.</summary>
    private static void PottedPlant(Ctx c, float x, float y, int kind)
    {
        var v = Stand(c, x, y);
        var sway = MathF.Sin((c.T * 1.2f) + kind) * 0.04f;
        var leaf = Vg.Col(112, 182, 104);
        var ink = Vg.Col(56, 112, 70);
        v.Ellipse(1, 1, 17, 3, Vg.Col(50, 60, 40, 70));
        switch (kind % 4)
        {
            case 0:
                for (var i = -3; i <= 3; i++)
                {
                    var e = v.At(new Vector2(i * 1.4f, -20), (i * 0.34f) + sway);
                    var len = 38 - (MathF.Abs(i) * 4);
                    e.Fan(new Vector2(0, -len * 0.55f), Craft.Soft(new Vector2(0, 0), new(-6, -len * 0.4f), new(-5, -len * 0.72f), new(0, -len), new(5, -len * 0.72f), new(6, -len * 0.4f)), Vg.Mix(leaf, Vg.Col(160, 210, 120), (i + 3) * 0.1f), ink, 1.1f);
                    e.Line(0, -3, 0, -len + 4, Vg.Lighten(leaf, 0.4f), 1);
                }

                break;
            case 1:
                Foliage(v, 0, -32, 17, leaf, kind, c.T);
                for (var i = 0; i < 9; i++)
                    MogPainter.Blossom(v, (Rnd(i, 441) - 0.5f) * 34, -32 + ((Rnd(i, 442) - 0.5f) * 28), 2.9f, i % 2 == 0 ? Vg.Col(250, 150, 176) : Vg.Col(255, 214, 224), Craft.Gold, Vg.Col(206, 96, 132), i);
                break;
            case 2:
                for (var i = -3; i <= 3; i++)
                {
                    if (i == 0)
                        continue;
                    var s = MathF.Sign(i);
                    var len = 30 - (MathF.Abs(i) * 2);
                    var top = -52 + (MathF.Abs(i) * 9);
                    v.Curve(0, -20, s * len * 0.4f, top - 8, s * len, top + 12 + (sway * 40), ink, 2.4f);
                    for (var k = 1; k < 7; k++)
                    {
                        var u = k / 7f;
                        var p = new Vector2((2 * u * (1 - u) * s * len * 0.4f) + (u * u * s * len), (-20 * (1 - u) * (1 - u)) + (2 * u * (1 - u) * (top - 8)) + (u * u * (top + 12 + (sway * 40))));
                        v.At(p, 1.2f * s).Ellipse(0, 0, 2, 6 - u, k % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.16f), ink, 0.7f);
                    }
                }

                break;
            default:
                Orb(v, 0, -34, 10, 16, Vg.Col(126, 186, 122), 1.2f);
                Orb(v, -12, -30, 5, 8, Vg.Col(126, 186, 122), 1.1f);
                Orb(v, 12, -34, 5, 8, Vg.Col(126, 186, 122), 1.1f);
                for (var i = 0; i < 9; i++)
                    v.Star((Rnd(i, 443) - 0.5f) * 14, -34 + ((Rnd(i, 444) - 0.5f) * 24), 1.6f, Craft.Linen);
                MogPainter.Blossom(v, 0, -51, 3.6f, Vg.Col(252, 140, 160), Craft.Gold, Vg.Col(206, 80, 116));
                break;
        }

        Craft.Pot(v, 0, 1, 13, 9.6f, 22, kind % 2 == 0 ? Vg.Col(228, 142, 106) : Vg.Col(122, 178, 196), Craft.Linen);
    }

    /// <summary>El observatorio: cúpula con costillas de latón, la rendija abierta a las estrellas y un gran telescopio.</summary>
    private static void DrawObservatory(Ctx c)
    {
        var v = c.Vg;
        var w = c.W;
        var mid = w * 0.5f;
        var brass = Vg.Col(232, 190, 104);
        c.Grad(0, F, Vg.Col(42, 44, 96), Vg.Col(94, 86, 150));
        for (var i = 0; i < 8; i++)
        {
            var (a, b) = (i * w / 8, (i + 1) * w / 8);
            v.Tri(mid, -40, a, F, b, F, i % 2 == 0 ? Vg.Col(255, 255, 255, 12) : Vg.Col(10, 10, 50, 40));
        }

        // Constelaciones pintadas en la cúpula.
        for (var i = 0; i < 34; i++)
        {
            var tw = 0.5f + (0.5f * MathF.Sin((c.T * 2) + i));
            var (x, y) = (Rnd(i, 451) * w, 12 + (Rnd(i, 452) * (F - 66)));
            if (i % 5 == 0)
                v.Star(x, y, 2.4f + tw, Vg.Col(255, 240, 190, 210), i);
            else
                v.Circle(x, y, 0.7f + (tw * 0.6f), Vg.Col(255, 255, 230, (int)(120 + (120 * tw))));
        }

        void Sign(float ox, float oy, ReadOnlySpan<Vector2> p)
        {
            for (var i = 0; i < p.Length; i++)
            {
                if (i > 0)
                    v.Line(ox + p[i - 1].X, oy + p[i - 1].Y, ox + p[i].X, oy + p[i].Y, Vg.Col(210, 210, 255, 130), 1);
                v.Star(ox + p[i].X, oy + p[i].Y, 3, Vg.Col(255, 244, 200), i);
            }
        }

        // Una con forma de moogle y otra de pompón.
        Sign(w * 0.15f, 78, [new(-22, 20), new(-26, 0), new(-18, -20), new(-8, -8), new(8, -8), new(18, -20), new(26, 0), new(22, 20), new(0, 28), new(-22, 20)]);
        Sign(w * 0.8f, 60, [new(-24, 14), new(-12, 0), new(4, 4), new(16, -12), new(34, -8)]);

        v.Line(mid, F - 80, mid, F, Vg.Col(38, 32, 72), 5);
        v.Line(mid, F - 80, mid, F, Vg.Col(166, 140, 150), 2.8f);
        foreach (var a in new[] { 0, 1, 2, 3, 5, 6, 7, 8 })
        {
            var x = a * w / 8;
            v.Line(mid, -40, x, F, Vg.Col(38, 32, 72), 5);
            v.Line(mid, -40, x, F, Vg.Col(166, 140, 150), 2.8f);
        }

        foreach (var (y, dip) in new[] { (104f, 26f), (178f, 14f) })
        {
            v.Curve(-4, y + dip, mid, y - dip, w + 4, y + dip, Vg.Col(38, 32, 72), 5);
            v.Curve(-4, y + dip, mid, y - dip, w + 4, y + dip, Vg.Col(166, 140, 150), 2.8f);
        }

        // La rendija: cielo profundo con luna y vía láctea.
        var half = 36f;
        v.Poly(new Vector2[] { new(mid - (half * 0.62f), -4), new(mid + (half * 0.62f), -4), new(mid + half, F - 78), new(mid - half, F - 78) }, brass, Craft.L, 1.6f);
        v.Poly(new Vector2[] { new(mid - (half * 0.62f) + 6, -4), new(mid + (half * 0.62f) - 6, -4), new(mid + half - 6, F - 84), new(mid - half + 6, F - 84) }, Vg.Col(18, 20, 58), Craft.L, 1.2f);
        for (var i = 0; i < 26; i++)
        {
            var k = Rnd(i, 453);
            var y = 4 + (k * (F - 96));
            var x = mid + ((Rnd(i, 454) - 0.5f) * half * 1.3f);
            v.Circle(x, y, 7, Vg.Col(130, 120, 220, 14));
            v.Circle(x, y, 0.6f + (Rnd(i, 455) * 0.9f), Vg.Col(255, 255, 240));
        }

        Orb(v, mid + 3, 44, 14, 14, Vg.Col(252, 244, 210), 1.1f, Vg.Col(200, 180, 140));
        v.Circle(mid - 1, 40, 3, Vg.Col(230, 214, 172));
        v.Circle(mid + 8, 49, 2.2f, Vg.Col(230, 214, 172));
        c.Light(mid + 3, 44, 8, Vg.Col(250, 245, 220));
        ShootingStar(c, 5);

        Wainscot(c, 34, Vg.Col(112, 88, 116), 46);
        Tiles(c, Vg.Col(112, 104, 146), Vg.Col(66, 60, 96), 32);
        for (var i = 0; i < 3; i++)
            v.Ellipse(mid, F + 46, (w * 0.3f) - (i * 16), 21 - (i * 4), 0, Vg.WithAlpha(brass, 0.65f), 1.4f);
        for (var i = 0; i < 12; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 12);
            v.Star(mid + (k * ((w * 0.3f) - 8)), F + 46 + (s * 19), 2.6f, brass);
        }

        // Telescopio en su trípode.
        var t = Stand(c, w * 0.725f, F + 6);
        t.Ellipse(0, 0, 32, 4, Vg.Col(16, 12, 46, 110));
        foreach (var x in new[] { -24f, 24, 5 })
            Craft.Leg(t, x == 5 ? 1 : MathF.Sign(x) * 2, -62, 0, 4.4f, Craft.Oak, x * 0.92f);
        Craft.Knob(t, 0, -62, 5.4f, brass);
        var e2 = t.At(new Vector2(0, -68), 0.5f + (MathF.Sin(c.T * 0.3f) * 0.03f));
        Craft.Block(e2, 14, -5, 40, 5, 1.4f, brass, 1.4f);
        Craft.Block(e2, 40, -3.4f, 47, 3.4f, 1, Vg.Col(110, 78, 86), 1.2f);
        Craft.Block(e2, -26, -7.4f, 16, 7.4f, 1.6f, Vg.Col(74, 110, 170), 1.5f);
        Craft.Block(e2, -56, -10, -25, 10, 1.8f, brass, 1.5f);
        foreach (var x in new[] { -29f, 11f })
            Craft.Block(e2, x, -9.4f, x + 5, 9.4f, 1.2f, Vg.Lighten(brass, 0.2f), 1.2f);
        Craft.Block(e2, -61, -12, -55, 12, 1.8f, Vg.Lighten(brass, 0.24f), 1.4f);
        e2.Ellipse(-61, 0, 2.6f, 9.6f, Vg.Col(176, 220, 250), Craft.L, 1.1f);
        e2.Star(-6, 0, 4.4f, Vg.Col(255, 232, 160));
        if (!c.Wide)
            return;
        Orrery(c, 90, F + 2);

        // Mueble con la carta estelar.
        var m = Stand(c, w - 38, F + 6);
        Craft.Wood(m, -27, -58, 27, 0, Vg.Col(146, 100, 82), 1.4f, false, 1.6f);
        Craft.Round(m, -22, -53, 22, -28, 1.2f, Vg.Col(250, 238, 206), Craft.L, 1.2f);
        ReadOnlySpan<Vector2> chart = [new(-17, -46), new(-9, -40), new(-2, -46), new(7, -35), new(16, -42)];
        for (var i = 0; i < chart.Length; i++)
        {
            if (i > 0)
                m.Line(chart[i - 1].X, chart[i - 1].Y, chart[i].X, chart[i].Y, Vg.Col(96, 104, 170), 0.9f);
            m.Star(chart[i].X, chart[i].Y, 2.4f, Vg.Col(90, 100, 180));
        }

        foreach (var y in new[] { -24f, -12f })
        {
            Craft.Round(m, -23, y, 23, y + 9, 1, Vg.Col(170, 120, 96), Craft.L, 1.1f);
            Craft.Knob(m, 0, y + 4.5f, 1.7f);
        }
    }

    /// <summary>
    /// La mansión de mármol: columnas, escalinata, arañas de cristal y, en un pedestal,
    /// la armadura de paladín del lalafell con sus dos hojas cruzadas en la pared.
    /// </summary>
    private static void DrawMarbleMansion(Ctx c)
    {
        var v = c.Vg;
        var w = c.W;
        var mid = w * 0.5f;
        var stone = Vg.Col(252, 249, 244);
        var line = Vg.Col(164, 150, 156);
        c.Grad(0, F, Vg.Col(254, 252, 248), Vg.Col(238, 231, 226));

        // Losas de mármol en la pared, con vetas grises y doradas.
        var slab = w / MathF.Round(w / 74);
        for (var i = 0; i * slab < w; i++)
        {
            for (var r = 0; r < 3; r++)
            {
                var (x, y) = (i * slab, 14 + (r * 76f));
                v.Rect(x + 0.8f, y + 0.8f, x + slab - 0.8f, MathF.Min(F, y + 75.2f), Vg.WithAlpha(Vg.Mix(stone, Vg.Col(222, 212, 214), Rnd((i * 3) + r, 461)), 0.75f), Vg.Col(218, 208, 206), 0.9f);
                for (var k = 0; k < 2; k++)
                {
                    var a = Rnd((i * 7) + r + k, 462);
                    v.Curve(x + (a * slab), y + 1, x + (slab * (0.2f + (0.6f * (1 - a)))), y + 38, x + (slab * (0.1f + (0.7f * a))), MathF.Min(F, y + 74), k == 0 ? Vg.Col(206, 196, 200, 200) : Vg.Col(230, 206, 160, 150), 1.1f);
                }
            }
        }

        WallShade(c, 0.36f);

        // Hornacina del fondo: retablo rojo con sello dorado, sobre la escalinata.
        var arch = v.At(new Vector2(mid, F - 72));
        arch.Ellipse(0, -60, 41, 36, stone, line, 1.5f);
        arch.Rect(-41, -60, 41, 2, stone);
        arch.Line(-41, -60, -41, 2, line, 1.5f);
        arch.Line(41, -60, 41, 2, line, 1.5f);
        arch.Ellipse(0, -60, 33, 29, Vg.Col(168, 48, 72), Craft.Gold, 2.6f);
        arch.Rect(-33, -60, 33, 2, Vg.Col(168, 48, 72));
        arch.Line(-33, -60, -33, 2, Craft.Gold, 2.6f);
        arch.Line(33, -60, 33, 2, Craft.Gold, 2.6f);
        for (var i = -3; i <= 3; i++)
            arch.Curve(i * 9, -84 + (MathF.Abs(i) * 4), i * 10, -40, i * 9, 0, Vg.Col(132, 30, 56, 170), 1.8f);
        arch.Circle(0, -48, 18, Craft.Gold, Ink(Craft.Gold), 1.5f);
        arch.Circle(0, -48, 14, Vg.Lighten(Craft.Gold, 0.36f), Ink(Craft.Gold), 1);
        arch.Star(0, -48, 9.6f, Vg.Col(222, 160, 70));
        arch.Star(0, -48.6f, 8, Vg.Col(255, 248, 214));
        Craft.Block(arch, -6, -102, 6, -88, 1.6f, Craft.Gold, 1.3f);
        for (var s = 5; s >= 0; s--)
        {
            var y = F - (s * 12);
            var half = 76 - (s * 6.4f);
            Craft.Block(v, mid - half, y - 12, mid + half, y + 0.4f, 1, Vg.Darken(stone, s * 0.016f), 1.1f, false);
            v.Line(mid - half + 2, y - 10.4f, mid + half - 2, y - 10.4f, Craft.White, 1.4f);
            v.Rect(mid - 19 + (s * 1.2f), y - 12, mid + 19 - (s * 1.2f), y + 0.4f, Vg.Col(84, 108, 186), Vg.Col(50, 66, 130), 1);
            v.Line(mid - 15.4f + (s * 1.2f), y - 12, mid - 15.4f + (s * 1.2f), y, Craft.Gold, 1.6f);
            v.Line(mid + 15.4f - (s * 1.2f), y - 12, mid + 15.4f - (s * 1.2f), y, Craft.Gold, 1.6f);
        }

        // Pasamanos con balaustres y remates.
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 6; i++)
            {
                var (bx, by) = (mid + (s * (74 - (i * 6.4f))), F - 11 - (i * 12));
                v.Ellipse(bx, by - 9, 2.4f, 6, stone, line, 1);
            }

            v.Line(mid + (s * 79), F - 28, mid + (s * 40), F - 92, Ink(Craft.Gold), 5.4f);
            v.Line(mid + (s * 79), F - 28, mid + (s * 40), F - 92, Craft.Gold, 3.4f);
            Craft.Block(v, mid + (s * 82) - 6, F - 32, mid + (s * 82) + 6, F + 1, 1.4f, stone, 1.4f, false);
            Orb(v, mid + (s * 82), F - 38, 6, 6, Craft.Gold, 1.3f);
        }

        if (c.Wide)
        {
            foreach (var x in new[] { 116f, 484f })
            {
                var e = v.At(new Vector2(x, 34));
                Craft.Rod(e, 19, 0, Craft.Gold);
                Craft.Pennant(e, 16, 1, 82, 14, Vg.Col(76, 102, 186), Craft.Gold, MathF.Sin((c.T * 0.9f) + x) * 1.2f);
                e.Star(0, 34, 10, Ink(Craft.Gold));
                e.Star(0, 34, 8.6f, Craft.Gold);
                Orb(e, 0, 58, 4, 4, Vg.Col(236, 96, 100), 1);
            }
        }

        foreach (var x in new[] { w * 0.08f, w * 0.3f, w * 0.7f })
            Column(c, x, stone, Vg.Col(214, 202, 204));
        Cornice(c, Vg.Col(248, 212, 124), 8);
        Skirting(c, Vg.Col(244, 204, 112), 9);
        Marble(c, Vg.Col(252, 249, 246), Vg.Col(212, 200, 204));
        Runner(c, 58, 88, Vg.Col(84, 108, 186));
        Chandelier(c, w * 0.3f, 0, 0.8f);
        Chandelier(c, w * 0.7f, 0, 0.8f);
        if (c.Wide)
            Bust(c, 116, F + 8);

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
        var coat = Vg.Col(250, 247, 240);
        var shade = Vg.Col(220, 212, 214);
        var trim = Vg.Col(226, 184, 92);
        var sash = Vg.Col(72, 104, 178);
        var glove = Vg.Col(116, 84, 66);

        // Pedestal de mármol y poste.
        v.Ellipse(1, 2, 34, 6, Vg.Col(60, 40, 70, 70));
        Craft.Block(v, -29, -5, 29, 2, 1.8f, Vg.Col(240, 232, 226), 1.4f, false);
        Craft.Block(v, -24, -12, 24, -4, 1.8f, Vg.Col(250, 245, 240), 1.4f, false);
        Craft.Round(v, -10, -10.6f, 10, -5.4f, 1, trim, line, 0.9f);
        v.Rect(-2, -36, 2, -11, Craft.Oak, line, 1);

        // Botas blancas con banda dorada y pantalón abombado.
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Round(v, (s * 9) - 6, -31, (s * 9) + 6, -13, 2, coat, line, 1.2f);
            v.Rect((s * 9) + 2, -30, (s * 9) + 5.2f, -14, shade);
            Craft.Round(v, (s * 9) - 6.6f, -27, (s * 9) + 6.6f, -23, 1, trim, line, 0.9f);
            v.Ellipse(s * 11.4f, -14.6f, 8, 4.4f, coat, line, 1.2f);
            v.Curve((s * 11.4f) - 5, -12.4f, s * 11.4f, -11, (s * 11.4f) + 5, -12.4f, shade, 1.4f);
            Orb(v, s * 9, -37, 8.6f, 7.4f, Vg.Col(240, 230, 210), 1.2f, line);
            v.Curve((s * 9) - 3, -42, (s * 9) - 4, -37, (s * 9) - 2, -32, Vg.Col(212, 198, 180), 1);
        }

        // Faldones del abrigo con pliegues y ribete dorado.
        MogPainter.Solid(v, new Vector2(0, -50), Craft.Soft(new Vector2(-17, -61), new(17, -61), new(22, -52), new(27, -40), new(14, -36), new(0, -38), new(-14, -36), new(-27, -40), new(-22, -52)), coat, shade, line, 1.3f, 0.92f);
        v.Curve(-26, -41, -13, -36.4f, 0, -39, trim, 2);
        v.Curve(0, -39, 13, -36.4f, 26, -41, trim, 2);
        foreach (var k in new[] { -14, -6, 7, 15 })
            v.Curve(k * 0.8f, -57, k * 1.1f, -50, k * 1.3f, -41, shade, 1.2f);

        // Mangas colgando con vuelta dorada y guantes.
        foreach (var s in new[] { -1, 1 })
        {
            Orb(v, s * 22.4f, -60, 4.4f, 4.8f, glove, 1.2f, line);
            MogPainter.Solid(v, new Vector2(s * 21, -78), new Vector2[] { new(s * 15, -91), new(s * 24, -90), new(s * 28, -65), new(s * 17.6f, -64) }, coat, shade, line, 1.2f, 0.88f);
            Craft.Round(v, (s * 22.6f) - 6, -68, (s * 22.6f) + 6, -63.4f, 1.4f, trim, line, 1);
        }

        // Torso, peto dorado y cinturón con hebillas.
        MogPainter.Solid(v, new Vector2(0, -76), new Vector2[] { new(-17, -93), new(17, -93), new(20, -59), new(-20, -59) }, coat, shade, line, 1.3f, 0.92f);
        v.Fan(new Vector2(0, -80), new Vector2[] { new(-12, -92), new(12, -92), new(13.4f, -80), new(12, -70), new(0, -65), new(-12, -70), new(-13.4f, -80) }, trim, line, 1.3f);
        v.Fan(new Vector2(-1, -81), new Vector2[] { new(-10, -90), new(9, -90), new(10, -80), new(8.6f, -72), new(-1, -68), new(-10, -72), new(-11, -80) }, Vg.Col(250, 220, 142));
        v.Curve(-8, -88, -9.4f, -81, -8, -74, Vg.Col(255, 246, 206), 1.8f);
        v.Line(0, -90, 0, -67, Vg.Col(206, 160, 80), 1.1f);
        v.Curve(-9, -76, 0, -72, 9, -76, Vg.Col(206, 160, 80), 1.1f);
        Craft.Round(v, -21.4f, -64, 21.4f, -58, 1.4f, Vg.Col(196, 146, 104), line, 1.2f);
        foreach (var bx in new[] { -13f, 0, 13 })
        {
            Craft.Round(v, bx - 3.4f, -65, bx + 3.4f, -57, 1.2f, trim, line, 1);
            Craft.Round(v, bx - 1.4f, -63, bx + 1.4f, -59, 0.6f, Vg.Col(150, 104, 78));
        }

        // Banda azul cruzada y punta de la bufanda blanca.
        v.Poly(new Vector2[] { new(-17, -89), new(-12, -94), new(20, -67), new(16, -61.6f) }, sash, line, 1.1f);
        v.Line(-13, -90.6f, 17.4f, -65.4f, Vg.Col(170, 196, 240), 1.2f);
        v.Star(2, -77.6f, 3.4f, trim);
        Craft.Round(v, 7, -93, 16, -45, 1.6f, Vg.Col(255, 253, 248), line, 1.1f);
        v.Line(13.6f, -88, 13.6f, -48, shade, 1.4f);
        v.Line(8.4f, -51, 14.6f, -51, sash, 1.8f);
        for (var i = 0; i < 4; i++)
            v.Line(8.4f + (i * 2.1f), -45, 8.4f + (i * 2.1f), -41.6f, line, 1);

        // Hombreras blancas con ribete dorado y cuello de pelo.
        foreach (var s in new[] { -1, 1 })
        {
            Orb(v, s * 20, -91, 10.6f, 7, coat, 1.3f, line);
            v.Arc(s * 20, -90.4f, 8.8f, 4.8f, 0.2f, MathF.PI - 0.2f, trim, 2);
            Craft.Knob(v, s * 21, -92.4f, 1.8f, trim);
        }

        for (var i = -3; i <= 3; i++)
            Orb(v, i * 4.4f, -95 + (i % 2 == 0 ? 0 : 1.4f), 4.6f, 4.4f, Vg.Col(255, 254, 250), 1, Vg.Col(176, 162, 178));

        // Cabeza de maniquí de madera con el gorro blanco caído, pompón y estrellas.
        Orb(v, 0, -106, 10.6f, 10.4f, Vg.Col(222, 184, 138), 1.2f, line);
        v.Line(0, -104, 0, -97, Vg.Col(190, 150, 108), 1);
        v.Curve(-9, -103, 0, -100.6f, 9, -103, Vg.Col(190, 150, 108), 1);
        var pomBob = MathF.Sin(c.T * 1.5f) * 0.8f;
        MogPainter.Solid(v, new Vector2(4, -119), Craft.Soft(new Vector2(-15.4f, -109), new(-14.6f, -124), new(-4, -134), new(10, -133.4f), new(20, -126), new(26.6f, -114), new(27, -102 + pomBob), new(22.6f, -103 + pomBob), new(20, -112), new(16, -109)), coat, shade, line, 1.4f, 0.9f);
        v.Curve(-9, -126, -2, -131.4f, 7, -131, Craft.White, 1.8f);
        v.Curve(12, -128, 17, -121, 18, -113, shade, 1.3f);
        for (var i = 0; i < 7; i++)
            Orb(v, -14 + (i * 5), -108.6f + (i % 2 * 0.8f), 3.8f, 3.6f, Vg.Col(255, 254, 250), 1, Vg.Col(176, 162, 178));
        Orb(v, 25, -98 + pomBob, 6, 6, Vg.Col(255, 254, 250), 1.2f, line);
        v.Star(-8, -118, 3.8f, line);
        v.Star(-8, -118, 2.8f, trim);
        v.Star(0.6f, -122, 2.2f, trim, 0.4f);

        // Brillo de lo bien cuidada que está.
        var shine = (c.T * 0.5f) % 3;
        if (shine < 1)
            v.Star(-8 + (shine * 16), -84, 4 * MathF.Sin(shine * MathF.PI), Vg.Col(255, 255, 230, 230), c.T);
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
}
