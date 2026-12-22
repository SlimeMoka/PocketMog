using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los adornos grandes del huerto: agua, casitas, molino, figuras y espantapájaros. La base va en el origen.</summary>
public static partial class GardenPainter
{
    /// <summary>
    /// Un adorno suelto (barril, pozo, espantapájaros, hallazgos...) con la base en el origen.
    /// <paramref name="glow"/>: añade sus luces a las de la escena.
    /// </summary>
    public static void Object(Vg v, string id, float t, bool glow = true)
    {
        if (FindCatalog.Parse(id) is { Kind: FindKind.GardenDecor } found)
        {
            Found(v, found, t);
            return;
        }

        switch (id)
        {
            case "gdec_barrel": Barrel(v, t); break;
            case "gdec_well": Well(v, t); break;
            case "gdec_pond": Pond(v, t); break;
            case "gdec_shed": Shed(v, t, glow); break;
            case "gdec_birdhouse": BirdHouse(v, t); break;
            case "gdec_beehive": BeeHive(v, t); break;
            case "gdec_windmill": Windmill(v, t, glow); break;
            case "gdec_chocobo": Chocobo(v, t); break;
            case "gdec_sign": KupoSign(v, t); break;
            case "gdec_sunflower": Sunflowers(v, t); break;
            case "gdec_scarecrow": Scarecrow(v, t, false); break;
            case "gdec_scarecrow_mog": Scarecrow(v, t, true); break;
            case "gdec_watertower": WaterTower(v, t); break;
            case "gdec_rainbow": Rainbow(v, t, glow); break;
            case "gdec_mandrake_statue": MandrakeStatue(v, t); break;
            case "gdec_nuttree": NutTree(v, t); break;
            case "gdec_fountain": Fountain(v, t, glow); break;
            case "gdec_balloon": Balloon(v, t); break;
            default: SmallObject(v, id, t, glow); break;
        }
    }

    // ---------------- Piezas ----------------

    /// <summary>Hierba a los pies de un adorno, de <paramref name="x0"/> a <paramref name="x1"/>.</summary>
    private static void Feet(Vg v, float x0, float x1, float t, float y = 1.6f)
    {
        Tuft(v, x0, y, 0.7f, t, 2);
        Tuft(v, x0 + 5, y + 0.8f, 0.5f, t, 5, GrassLight);
        Tuft(v, x1, y, 0.75f, t, 7);
        Tuft(v, x1 - 5, y + 0.9f, 0.48f, t, 3, GrassLight);
    }

    private static void Post(Vg v, float x, float y0, float y1, float w, uint col) => Craft.Wood(v, x - (w / 2), y0, x + (w / 2), y1, col, 0.9f, true, 1.2f);

    /// <summary>Viga entre dos puntos.</summary>
    private static void Beam(Vg v, float x0, float y0, float x1, float y1, float w, uint col)
    {
        v.Line(x0, y0, x1, y1, L, w + 1.8f);
        v.Line(x0, y0, x1, y1, col, w);
        var n = Vector2.Normalize(new Vector2(y1 - y0, x0 - x1)) * w * 0.24f;
        v.Line(x0 + n.X, y0 + n.Y, x1 + n.X, y1 + n.Y, Vg.Lighten(col, 0.3f), w * 0.26f);
    }

    /// <summary>Ventanita de cuatro cristales que se enciende de noche.</summary>
    private static void Window(Vg v, float x, float y, float w, float h, uint frame, bool glow, bool round = false)
    {
        var lit = Vg.Mix(Vg.Col(158, 206, 232), Vg.Col(255, 216, 128), Dark);
        if (round)
        {
            v.Circle(x, y, (w / 2) + 1.4f, frame, L, 1);
            v.Circle(x, y, w / 2, lit);
        }
        else
        {
            Craft.Round(v, x - (w / 2) - 1.4f, y - (h / 2) - 1.4f, x + (w / 2) + 1.4f, y + (h / 2) + 1.4f, 0.8f, frame, L, 1);
            v.Rect(x - (w / 2), y - (h / 2), x + (w / 2), y + (h / 2), lit);
        }

        v.Line(x - (w * 0.34f), y - (h * 0.06f), x - (w * 0.06f), y - (h * 0.36f), Vg.Col(255, 255, 255, 190), 1);
        v.Line(x - (w / 2), y, x + (w / 2), y, frame, 0.9f);
        v.Line(x, y - (h / 2), x, y + (h / 2), frame, 0.9f);
        if (glow)
            ScenePainter.AddLight(v.P(x, y), 3 * v.Scale, Vg.Col(255, 210, 120));
    }

    /// <summary>Puertecita de tablas con arco, bisagras y pomo; la base en (x, y).</summary>
    private static void Door(Vg v, float x, float y, float w, float h, uint col)
    {
        var hw = w / 2;
        Span<Vector2> p = stackalloc Vector2[11];
        p[0] = new Vector2(x - hw, y);
        for (var i = 0; i < 9; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI + (i * MathF.PI / 8));
            p[i + 1] = new Vector2(x + (c * hw), y - h + (hw * 0.8f) + (s * hw * 0.8f));
        }

        p[10] = new Vector2(x + hw, y);
        MogPainter.Solid(v, new Vector2(x, y - (h * 0.5f)), p, col, Vg.Darken(col, 0.24f), L, 1.3f, 0.92f, -0.3f, 0.1f);
        for (var i = -1; i <= 1; i++)
            v.Line(x + (i * w * 0.22f), y - h + (hw * 0.6f), x + (i * w * 0.22f), y - 0.8f, Vg.Darken(col, 0.3f), 0.8f);
        foreach (var k in new[] { 0.24f, 0.62f })
            v.Line(x - hw + 0.6f, y - (h * k), x + (hw * 0.2f), y - (h * k), Vg.Col(98, 92, 110), 1.3f);
        Craft.Knob(v, x + (hw * 0.6f), y - (h * 0.42f), 1.1f);
    }

    /// <summary>Muro de piedras redondeadas por hiladas.</summary>
    private static void Stones(Vg v, float x0, float x1, float y0, float y1, int rows, uint col, int seed = 0)
    {
        var rh = (y1 - y0) / rows;
        for (var r = 0; r < rows; r++)
        {
            var y = y1 - (r * rh);
            var x = x0;
            for (var i = 0; x < x1 - 1; i++)
            {
                var w = MathF.Min(rh * (1.1f + (Rnd(i, r + seed) * 0.8f)) * (i == 0 && r % 2 == 1 ? 0.6f : 1), x1 - x);
                if (x1 - x - w < rh * 0.5f)
                    w = x1 - x;
                var c = Vg.Mix(col, i % 2 == 0 ? Vg.Lighten(col, 0.3f) : Vg.Darken(col, 0.2f), Rnd(i, r + seed + 7) * 0.8f);
                Craft.Round(v, x + 0.3f, y - rh + 0.3f, x + w - 0.3f, y - 0.2f, rh * 0.3f, Vg.Darken(c, 0.22f));
                Craft.Round(v, x + 0.6f, y - rh + 0.5f, x + w - 0.9f, y - 1, rh * 0.28f, c);
                v.Line(x + (w * 0.24f), y - rh + 1.3f, x + (w * 0.56f), y - rh + 1.3f, Vg.Lighten(c, 0.5f), 0.7f);
                x += w;
            }
        }
    }

    private static uint Water => Vg.Mix(Vg.Col(74, 104, 170), Vg.Col(118, 200, 232), 1 - (Dark * 0.7f));

    /// <summary>Superficie de agua ovalada con reflejos y ondas.</summary>
    private static void Pool(Vg v, float x, float y, float rx, float ry, float t, int rings = 1)
    {
        var w = Water;
        v.Ellipse(x, y, rx, ry, Vg.Darken(w, 0.24f), L, 1);
        v.Ellipse(x, y + (ry * 0.16f), rx * 0.93f, ry * 0.8f, w);
        v.Ellipse(x - (rx * 0.34f), y - (ry * 0.22f), rx * 0.34f, ry * 0.16f, Vg.Col(255, 255, 255, 150));
        for (var i = 0; i < rings; i++)
        {
            var k = ((t * 0.5f) + (i / (float)rings)) % 1;
            v.Ellipse(x + (rx * 0.24f), y + (ry * 0.1f), rx * (0.08f + (k * 0.5f)), ry * (0.08f + (k * 0.5f)), 0, Vg.Col(255, 255, 255, (int)(210 * (1 - k))), 0.9f);
        }
    }

    /// <summary>Nenúfar con su muesca y, si se quiere, su flor.</summary>
    private static void LilyPad(Vg v, float x, float y, float r, bool flower)
    {
        var g = Vg.Col(116, 188, 108);
        v.Ellipse(x, y, r, r * 0.42f, Vg.Darken(g, 0.2f), Vg.Col(50, 96, 66), 0.9f);
        v.Ellipse(x - 0.3f, y - 0.3f, r * 0.86f, r * 0.32f, g);
        v.Tri(x, y, x + (r * 1.05f), y - (r * 0.2f), x + (r * 1.05f), y + (r * 0.12f), Water);
        if (!flower)
            return;
        for (var i = -2; i <= 2; i++)
            MogPainter.Feather(v, new Vector2(x - (r * 0.2f), y - 0.4f), new Vector2(x - (r * 0.2f) + (i * 1.7f), y - 4.6f + (MathF.Abs(i) * 0.9f)), 1.1f, i % 2 == 0 ? Vg.Col(255, 196, 218) : Vg.Col(255, 226, 238), Vg.Col(190, 96, 130), 0.7f);
        v.Circle(x - (r * 0.2f), y - 0.9f, 0.9f, Craft.Gold);
    }

    // ---------------- Agua ----------------

    private static void Barrel(Vg v, float t)
    {
        var wood = Vg.Col(190, 130, 82);
        Craft.Shadow(v, 1, 0, 15, 3.4f);
        Span<Vector2> body = stackalloc Vector2[] { new(-9.6f, 0), new(-12, -7), new(-12.8f, -13), new(-12, -20), new(-10.4f, -26), new(10.4f, -26), new(12, -20), new(12.8f, -13), new(12, -7), new(9.6f, 0) };
        MogPainter.Solid(v, new Vector2(0, -13), body, wood, Vg.Darken(wood, 0.26f), L, 1.5f, 0.93f, -0.9f, 0);
        for (var i = -2; i <= 2; i++)
            v.Curve(i * 3.8f, -25, i * 4.9f, -13, i * 3.6f, -0.8f, Vg.Darken(wood, 0.34f), 0.9f);
        v.Curve(-8.8f, -24, -10.8f, -13, -8.4f, -2, Vg.Lighten(wood, 0.36f), 1.2f);
        foreach (var y in new[] { -20.4f, -5.6f })
        {
            v.Curve(-12, y, 0, y + 3.2f, 12, y, L, 4);
            v.Curve(-11.6f, y, 0, y + 3.2f, 11.6f, y, Vg.Col(150, 152, 172), 2.4f);
            v.Curve(-9, y + 0.2f, -5, y + 1.2f, -2, y + 1.3f, Vg.Col(226, 230, 242), 0.8f);
            v.Circle(5.4f, y + 1.2f, 0.7f, L);
        }

        v.Ellipse(0, -26, 10.6f, 3.4f, Vg.Lighten(wood, 0.16f), L, 1.3f);
        Pool(v, 0, -25.8f, 8.8f, 2.5f, t);
        LilyPad(v, -4, -25.6f, 3, false);

        // Cazo colgado del borde y una gota que cae de la espita.
        v.Curve(8.4f, -27, 12.6f, -33, 11.6f, -38, L, 3);
        v.Curve(8.4f, -27, 12.6f, -33, 11.6f, -38, Vg.Col(222, 168, 112), 1.5f);
        v.Circle(7.8f, -26.4f, 2.6f, Vg.Col(196, 142, 92), L, 1);
        v.Rect(-1.4f, -9.6f, 1.4f, -6.6f, Vg.Col(240, 196, 96), L, 0.9f);
        v.Line(0, -6.8f, 0, -5, Vg.Col(240, 196, 96), 1.6f);
        var d = (t * 0.9f) % 1;
        v.Ellipse(0, -4 + (d * d * 4), 0.9f, 1.4f, Vg.Col(150, 214, 250, (int)(255 * (1 - (d * 0.6f)))));
        Feet(v, -13, 13, t);
    }

    private static void Well(Vg v, float t)
    {
        var stone = Vg.Col(188, 184, 190);
        var wood = Vg.Col(178, 122, 78);
        Craft.Shadow(v, 1, 0, 23, 4);
        var rope = -37 + (MathF.Sin(t * 0.8f) * 3);

        // Boca, con el agua al fondo.
        v.Ellipse(0, -22, 18.6f, 4.6f, stone, L, 1.4f);
        v.Ellipse(0, -21.6f, 14.8f, 3, Vg.Col(52, 50, 76), L, 1);
        v.Ellipse(1, -20.8f, 9, 1.4f, Vg.Col(98, 146, 190));

        // Postes, manivela y cubo.
        Post(v, -15, -52, -20, 3.6f, wood);
        Post(v, 15, -52, -20, 3.6f, wood);
        Beam(v, -15, -46, 15, -46, 2.6f, Vg.Col(206, 152, 100));
        for (var i = 0; i < 4; i++)
            v.Line(-3 + (i * 1.9f), -48, -2.4f + (i * 1.9f), -44, Vg.Col(240, 220, 176), 1.4f);
        var (s, c) = MathF.SinCos(t * 0.8f);
        Beam(v, 17, -46, 17 + (c * 4), -46 + (s * 4), 1.4f, Vg.Col(150, 152, 172));
        Craft.Knob(v, 17 + (c * 4), -46 + (s * 4), 1.6f, Vg.Col(232, 100, 92));
        v.Line(0, -44, 0, rope, Vg.Col(240, 220, 176), 1.3f);
        v.Arc(0, rope + 2.4f, 4.2f, 3.4f, MathF.PI, MathF.Tau, Vg.Col(120, 122, 142), 1.2f);
        v.Poly(new Vector2[] { new(-5, rope + 2), new(5, rope + 2), new(3.8f, rope + 10), new(-3.8f, rope + 10) }, wood, L, 1.2f);
        v.Line(-4.6f, rope + 4.4f, 4.6f, rope + 4.4f, Vg.Col(150, 152, 172), 1.4f);
        v.Line(-2.8f, rope + 5.6f, -2.4f, rope + 8.8f, Vg.Lighten(wood, 0.34f), 0.9f);
        v.Ellipse(0, rope + 2, 4.4f, 1.1f, Water);

        // Brocal de piedra (delante del cubo).
        Craft.Round(v, -19, -21, 19, 0.6f, 2.4f, Vg.Darken(stone, 0.34f), L, 1.5f);
        Stones(v, -18.2f, 18.2f, -20, 0, 4, stone, 160);
        v.Rect(11, -20, 18.2f, 0, Vg.Col(60, 40, 70, 34));
        Craft.Block(v, -20.4f, -24, 20.4f, -19.4f, 1.6f, Vg.Lighten(stone, 0.16f), 1.3f);

        // Tejadillo.
        ScenePainter.Roof(v, 0, -50, 24, 7, 15, Vg.Col(222, 104, 84));
        Craft.Knob(v, 0, -67.4f, 2.2f);

        // Musgo y flores.
        for (var i = 0; i < 4; i++)
            v.Ellipse(-16 + (i * 2.8f), -23.6f + (i % 2 * 0.6f), 2.2f, 1.7f, i % 2 == 0 ? Vg.Col(134, 190, 100) : Vg.Col(110, 168, 88));
        Sprig(v, -14, -21, 6, 1.5f, Vg.Col(120, 184, 92));
        Sprig(v, -12, -21, 5, 1.1f, Vg.Col(98, 162, 82));
        Feet(v, -20, 20, t);
        MogPainter.Blossom(v, -22, -3, 2.6f, Vg.Col(255, 170, 200), Craft.Gold, L);
        MogPainter.Blossom(v, 22.4f, -2, 2.2f, Vg.Col(255, 248, 240), Craft.Gold, L);
    }

    private static void Pond(Vg v, float t)
    {
        for (var i = 0; i < 20; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 20) + 0.1f);
            if (s < 0.1f)
                ScenePainter.Orb(v, c * 27, -7 + (s * 7.4f), 3.8f + Rnd(i, 7), 2.6f + (Rnd(i, 8) * 0.8f), Vg.Mix(Vg.Col(196, 192, 194), Vg.Col(170, 176, 196), Rnd(i, 9)), 1);
        }

        // Juncos detrás.
        for (var i = 0; i < 4; i++)
        {
            var sway = MathF.Sin((t * 1.2f) + i) * 1.6f;
            var x = 18 + (i * 3.2f);
            var h = 24 - (MathF.Abs(i - 1.4f) * 4);
            v.Curve(x, -9, x, -9 - (h * 0.6f), x + 1 + sway, -9 - h, Vg.Darken(GrassDark, 0.24f), 2);
            v.Curve(x, -9, x, -9 - (h * 0.6f), x + 1 + sway, -9 - h, Vg.Col(124, 184, 92), 1);
            if (i % 2 == 0)
            {
                Beam(v, x + 1 + sway, -9 - h, x + 1.3f + (sway * 1.2f), -15 - h, 2.2f, Vg.Col(150, 96, 62));
                v.Line(x + 1.3f + (sway * 1.2f), -16 - h, x + 1.4f + (sway * 1.3f), -18.6f - h, GrassDark, 0.9f);
            }
        }

        MogPainter.Feather(v, new Vector2(25, -8), new Vector2(31, -20), 1.7f, Vg.Col(112, 176, 88), L, 0.8f);
        Pool(v, 0, -7, 26, 7.4f, t, 2);

        // Carpas.
        for (var i = 0; i < 2; i++)
        {
            var a = (t * 0.45f) + (i * 3.1f);
            var (s, c) = MathF.SinCos(a);
            var f = v.At(new Vector2(c * 15, -6.4f + (s * 3)), MathF.Atan2(c * 3, -s * 15), 0.62f);
            var col = i == 0 ? Vg.Col(250, 140, 74) : Vg.Col(255, 252, 246);
            var wag = MathF.Sin((t * 6) + i) * 1.4f;
            f.Tri(-5, 0, -10, -3 + wag, -10, 3 + wag, Vg.Lighten(col, 0.24f));
            f.Ellipse(0, 0, 6.4f, 2.6f, col, Vg.WithAlpha(L, 0.6f), 0.9f);
            f.Ellipse(1, -0.4f, 2.4f, 1.4f, i == 1 ? Vg.Col(240, 100, 80) : Vg.Col(255, 246, 232));
        }

        LilyPad(v, -12, -8.6f, 6, true);
        LilyPad(v, -4, -4, 4, false);

        // Ranita sobre su hoja.
        LilyPad(v, 12, -5.4f, 5.4f, false);
        var hop = MathF.Max(0, MathF.Sin(t * 1.1f) - 0.86f) * 16;
        var g = Vg.Col(130, 208, 104);
        v.Ellipse(10.6f, -7.6f - hop, 3.4f, 2.6f, g, L, 1);
        v.Ellipse(10.4f, -6.8f - hop, 2, 1.3f, Vg.Col(232, 246, 190));
        foreach (var s in new[] { -1, 1 })
        {
            v.Circle(10.6f + (s * 1.7f), -10.2f - hop, 1.3f, g, L, 0.9f);
            v.Circle(10.6f + (s * 1.7f), -10.2f - hop, 0.6f, L);
        }

        for (var i = 0; i < 20; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 20) + 0.1f);
            if (s >= 0.1f)
                ScenePainter.Orb(v, c * 27.4f, -7 + (s * 7.6f), 4.2f + Rnd(i, 7), 2.9f + Rnd(i, 8), Vg.Mix(Vg.Col(212, 206, 204), Vg.Col(184, 188, 206), Rnd(i, 9)), 1);
        }

        Feet(v, -29, 28, t, 0.4f);
        MogPainter.Blossom(v, -27, -5, 2.3f, Vg.Col(196, 176, 255), Craft.Gold, L);
    }

    private static void Fountain(Vg v, float t, bool glow)
    {
        var stone = Vg.Col(222, 218, 230);
        var w = Water;
        Craft.Shadow(v, 1, 0.6f, 29, 5);
        v.Ellipse(0, -2, 27, 6.4f, Vg.Darken(stone, 0.26f), L, 1.4f);
        v.Rect(-27, -7, 27, -2, Vg.Darken(stone, 0.18f));
        for (var i = -5; i <= 5; i++)
            v.Line(i * 4.9f, -5 + (MathF.Sqrt(1 - (i * i * 0.032f)) * 5), i * 4.9f, -1.4f + (MathF.Sqrt(1 - (i * i * 0.032f)) * 5), Vg.Darken(stone, 0.36f), 0.8f);
        v.Line(-27, -7, -27, -2, L, 1.4f);
        v.Line(27, -7, 27, -2, L, 1.4f);
        v.Ellipse(0, -7, 27, 6.4f, stone, L, 1.3f);
        v.Arc(0, -7, 25, 5.4f, 3.4f, 4.8f, Craft.White, 1);
        Pool(v, 0, -6.6f, 23, 4.8f, t, 2);

        // Columna con su plato, y un pompón de remate.
        v.Poly(new Vector2[] { new(-5, -5), new(5, -5), new(2.8f, -11), new(2.6f, -30), new(-2.6f, -30), new(-2.8f, -11) }, stone, L, 1.3f);
        v.Rect(0.8f, -29, 2.2f, -11, Vg.Darken(stone, 0.18f));
        v.Line(-1.4f, -28, -1.4f, -12, Craft.White, 0.9f);
        Craft.Round(v, -4, -20.6f, 4, -18, 1, Vg.Lighten(stone, 0.2f), L, 1);
        v.Fan(new Vector2(0, -33), new Vector2[] { new(-12.6f, -36), new(-8, -31.6f), new(0, -29.6f), new(8, -31.6f), new(12.6f, -36) }, Vg.Darken(stone, 0.1f), L, 1.3f);
        v.Ellipse(0, -36, 12.6f, 3.2f, stone, L, 1.2f);
        v.Ellipse(0, -35.8f, 10.2f, 2.1f, w);
        v.Rect(-1.4f, -41, 1.4f, -36, stone, L, 1);
        Pom(v, 0, -43.6f, 3.8f, Vg.Col(255, 150, 176));

        // Chorros.
        var jet = Vg.Col(232, 248, 255, 215);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 1, -47, s * 6, -54, s * 9, -37, jet, 1.6f);
            v.Curve(s * 12, -35, s * 18, -33, s * 19, -7, jet, 1.8f);
            v.Curve(s * 7, -33, s * 10, -28, s * 10, -5, Vg.WithAlpha(jet, 0.6f), 1.2f);
            for (var i = 0; i < 4; i++)
            {
                var k = ((t * 0.9f) + (i / 4f)) % 1;
                v.Circle(s * (12 + (k * 8)), -35 + (k * k * 28), 1, Craft.White);
                v.Circle(s * (1.4f + (k * 9)), -47 - (MathF.Sin(k * MathF.PI) * 5) + (k * 10), 0.9f, Craft.White);
            }

            v.Ellipse(s * 19, -6, 3, 1.2f, Vg.Col(255, 255, 255, 170));
        }

        Feet(v, -28, 28, t, 2.4f);
        if (glow)
            ScenePainter.AddLight(v.P(0, -36), 3 * v.Scale, Vg.Col(150, 215, 255));
    }

    private static void WaterTower(Vg v, float t)
    {
        var wood = Vg.Col(184, 128, 82);
        var leg = Vg.Col(160, 108, 70);
        Craft.Shadow(v, 1, 0, 18, 3.4f);
        Beam(v, -8, -38, -9.6f, -2, 2, Vg.Darken(leg, 0.2f));
        Beam(v, 8, -38, 9.6f, -2, 2, Vg.Darken(leg, 0.2f));
        Beam(v, -11.4f, -13, 11, -28, 1.6f, leg);
        Beam(v, 11.4f, -13, -11, -28, 1.6f, leg);
        Beam(v, -11, -40, -13, 0, 3, leg);
        Beam(v, 11, -40, 13, 0, 3, leg);
        Beam(v, -12, -13, 12, -13, 1.8f, Vg.Lighten(leg, 0.12f));
        Craft.Wood(v, -17, -42.6f, 17, -38.6f, Vg.Lighten(leg, 0.1f), 1, false, 1.2f);

        Craft.Round(v, -15, -63, 15, -42, 2, Vg.Darken(wood, 0.26f), L, 1.5f);
        Craft.Round(v, -14.4f, -62.6f, 11.6f, -42.6f, 2, wood);
        for (var i = -3; i <= 3; i++)
            v.Line(i * 4.1f, -62, i * 4.1f, -43, Vg.Darken(wood, 0.34f), 0.8f);
        v.Line(-12.6f, -61, -12.6f, -44, Vg.Lighten(wood, 0.36f), 1.1f);
        foreach (var y in new[] { -57.6f, -46.6f })
        {
            Craft.Round(v, -15.8f, y - 1.6f, 15.8f, y + 1.6f, 0.8f, Vg.Col(140, 142, 164), L, 1);
            v.Line(-13, y - 0.6f, -2, y - 0.6f, Vg.Col(222, 226, 240), 0.8f);
        }

        // Gota pintada en el centro.
        MogPainter.Horn(v, new Vector2(-2.6f, -51), new Vector2(-2.4f, -53.4f), new Vector2(0, -56.6f), new Vector2(2.4f, -53.4f), new Vector2(2.6f, -51), Vg.Col(128, 208, 246), L, 0.9f);
        v.Circle(0, -51, 2.6f, Vg.Col(128, 208, 246));
        v.Arc(0, -51, 2.7f, 2.7f, 0, MathF.PI, L, 0.9f);
        v.Circle(-0.9f, -51.4f, 0.7f, Craft.White);
        ScenePainter.Roof(v, 0, -61.6f, 19, 2, 12, Vg.Col(104, 148, 204));
        Craft.Knob(v, 0, -75.4f, 1.9f, Vg.Col(240, 110, 130));

        // Escalera de mano.
        Beam(v, -6.4f, -42, -8, 0, 1.1f, Vg.Lighten(wood, 0.2f));
        Beam(v, -1.4f, -42, -2.6f, 0, 1.1f, Vg.Lighten(wood, 0.2f));
        for (var i = 0; i < 7; i++)
            v.Line(-7.7f + (i * 0.23f), -4 - (i * 5.4f), -2.5f + (i * 0.18f), -4 - (i * 5.4f), Vg.Lighten(wood, 0.3f), 1.3f);

        // Grifo y gota.
        v.Line(15, -46, 21, -46, L, 3.4f);
        v.Line(15, -46, 21, -46, Vg.Col(238, 194, 96), 1.8f);
        v.Line(21, -46.6f, 21, -42.6f, L, 3.4f);
        v.Line(21, -46.6f, 21, -43, Vg.Col(238, 194, 96), 1.8f);
        Craft.Knob(v, 18, -49, 1.5f, Vg.Col(236, 98, 92));
        var d = (t * 0.9f) % 1;
        v.Ellipse(21, -41 + (d * d * 38), 1.2f, 2, Vg.Col(150, 214, 250, (int)(255 * (1 - (d * 0.5f)))));
        v.Ellipse(21, 0, 4 + (d * 2.4f), 1.2f, 0, Vg.Col(190, 230, 255, (int)(200 * (1 - d))), 0.9f);
        Feet(v, -15, 14, t);
    }

    // ---------------- Casitas ----------------

    private static void Shed(Vg v, float t, bool glow)
    {
        var wood = Vg.Col(194, 138, 88);
        Craft.Shadow(v, 1, 0, 31, 4);
        v.Rect(-24, -40, 24, 0, wood, L, 1.5f);
        for (var i = 0; i < 8; i++)
        {
            var x = -24 + (i * 6);
            v.Rect(x + 0.4f, -40, x + 5.8f, -0.7f, Vg.Mix(wood, Vg.Col(172, 116, 76), Rnd(i, 171) * 0.8f));
            v.Line(x + 6, -40, x + 6, 0, Vg.Darken(wood, 0.38f), 0.9f);
            v.Curve(x + 2, -34, x + 3.4f, -22, x + 2.4f, -6, Vg.Darken(wood, 0.22f), 0.7f);
            v.Line(x + 1, -36, x + 1, -5, Vg.WithAlpha(Vg.Lighten(wood, 0.34f), 0.8f), 0.7f);
        }

        v.Rect(-23.4f, -40, 23.4f, -36.6f, Vg.Col(70, 36, 50, 70));
        v.Rect(-24, -40, 24, 0, 0, L, 1.5f);
        Stones(v, -25, 25, -4.6f, 0.4f, 1, Vg.Col(186, 182, 188), 180);

        // Puerta con aspa y un corazón calado.
        Craft.Wood(v, -9.4f, -26, 7.4f, 0, Vg.Col(148, 96, 64), 0.8f, true, 1.3f);
        Beam(v, -8, -2.4f, 6, -23.6f, 2, Vg.Col(184, 126, 84));
        Beam(v, -8.6f, -24, 6.6f, -24, 2, Vg.Col(184, 126, 84));
        Beam(v, -8.6f, -2.4f, 6.6f, -2.4f, 2, Vg.Col(184, 126, 84));
        v.Heart(-3.4f, -19.4f, 2.1f, Vg.Mix(Vg.Col(74, 48, 52), Vg.Col(255, 210, 120), Dark));
        Craft.Knob(v, 4.4f, -12, 1.3f);

        Window(v, 16, -27, 8, 8.4f, Vg.Col(250, 240, 220), glow);
        Craft.Block(v, 10.4f, -21.8f, 21.6f, -18, 0.8f, Vg.Col(222, 112, 90), 1);
        for (var i = 0; i < 4; i++)
        {
            Sprig(v, 12 + (i * 2.6f), -21.6f, 3.6f, -1.2f - (i * 0.24f), Vg.Col(112, 180, 92));
            MogPainter.Blossom(v, 11.8f + (i * 2.8f), -23.6f - (i % 2 * 1.2f), 1.8f, i % 2 == 0 ? Vg.Col(255, 178, 200) : Vg.Col(255, 230, 130), Vg.Col(246, 180, 66), L);
        }

        // Rastrillo y pala apoyados.
        Beam(v, -21, -2, -17, -33, 1.4f, Vg.Col(224, 174, 116));
        v.Line(-20, -33.4f, -13.8f, -32.6f, L, 2.6f);
        v.Line(-20, -33.4f, -13.8f, -32.6f, Vg.Col(172, 176, 194), 1.4f);
        for (var i = 0; i < 4; i++)
            v.Line(-19.6f + (i * 1.9f), -33.4f + (i * 0.2f), -19.9f + (i * 1.9f), -30.6f + (i * 0.2f), Vg.Col(120, 122, 144), 1);
        Beam(v, -15.6f, -28, -14.4f, -9, 1.4f, Vg.Col(206, 152, 100));
        MogPainter.Horn(v, new Vector2(-16.8f, -9.6f), new Vector2(-17.4f, -4), new Vector2(-14, -1), new Vector2(-10.8f, -4), new Vector2(-11.8f, -9.6f), Vg.Col(190, 196, 212), L, 1.1f);

        ScenePainter.Roof(v, 0, -39, 30, 8, 22, Vg.Col(112, 160, 122));

        // Veleta de pompón.
        v.Line(0, -61, 0, -69, L, 1.4f);
        var turn = MathF.Sin(t * 0.7f) * 5;
        v.Line(-turn, -67, turn, -67, L, 1.6f);
        v.Tri(turn, -69, turn, -65, turn + (turn >= 0 ? 3.4f : -3.4f), -67, Craft.Gold, L, 0.8f);
        Pom(v, 0, -71.4f, 2.6f, Vg.Col(240, 96, 110));

        // Hiedra por la esquina.
        var ivy = Vg.Col(108, 174, 88);
        v.Curve(23, 0, 27, -18, 22, -38, Vg.Darken(ivy, 0.4f), 1.4f);
        for (var i = 0; i < 7; i++)
            Sprig(v, 24 + (MathF.Sin(i * 1.3f) * 1.4f), -4 - (i * 5), 5.4f, i % 2 == 0 ? -0.5f : -2.6f, i % 2 == 0 ? ivy : Vg.Lighten(ivy, 0.18f));
        Feet(v, -26, 27, t);
    }

    private static void BirdHouse(Vg v, float t)
    {
        var blue = Vg.Col(134, 194, 232);
        Craft.Shadow(v, 1, 0, 8, 2.4f);
        Post(v, 0, -42, 1, 4, Vg.Col(176, 122, 80));
        var ivy = Vg.Col(108, 178, 90);
        v.Curve(-2, 0, 6, -10, -1, -20, Vg.Darken(ivy, 0.4f), 1.2f);
        v.Curve(-1, -20, -6, -28, 2, -34, Vg.Darken(ivy, 0.4f), 1.2f);
        for (var i = 0; i < 6; i++)
            Sprig(v, i % 2 == 0 ? 2.4f : -2.4f, -5 - (i * 5.6f), 5, i % 2 == 0 ? -0.5f : -2.6f, i % 2 == 0 ? ivy : Vg.Lighten(ivy, 0.18f));
        MogPainter.Blossom(v, 3.6f, -22, 2, Vg.Col(255, 178, 200), Craft.Gold, L);
        Craft.Wood(v, -13, -42.4f, 13, -39.4f, Vg.Col(198, 144, 96), 0.8f, false, 1.1f);

        v.Poly(new Vector2[] { new(-10, -42), new(10, -42), new(10, -58), new(0, -67), new(-10, -58) }, blue, L, 1.4f);
        v.Poly(new Vector2[] { new(5.6f, -42.6f), new(9.4f, -42.6f), new(9.4f, -58), new(5.6f, -61.4f) }, Vg.Darken(blue, 0.18f));
        for (var i = 0; i < 3; i++)
            v.Line(-9, -46 - (i * 4.6f), 5.4f, -46 - (i * 4.6f), Vg.Darken(blue, 0.16f), 0.8f);
        v.Circle(0, -51, 4.6f, Vg.Col(255, 246, 230), L, 1);
        v.Circle(0, -51, 3.3f, Vg.Col(66, 44, 58));

        // Un pollito asomado de vez en cuando.
        var peek = MathF.Max(0, MathF.Sin(t * 0.9f)) * 3;
        if (peek > 0.8f)
        {
            v.Circle(0, -48.6f - (peek * 0.7f), 2.4f, Vg.Col(255, 226, 120));
            v.Circle(-0.9f, -49.6f - (peek * 0.7f), 0.5f, L);
            v.Circle(0.9f, -49.6f - (peek * 0.7f), 0.5f, L);
            v.Tri(-0.8f, -48.8f - (peek * 0.7f), 0.8f, -48.8f - (peek * 0.7f), 0, -47.6f - (peek * 0.7f), Vg.Col(246, 146, 62));
        }

        Beam(v, 0, -45.6f, 0, -44.4f, 1.4f, Vg.Col(206, 152, 100));
        v.Heart(0, -59.6f, 1.6f, Vg.Col(244, 120, 142));

        // Tejado a dos aguas con tejitas.
        var roof = Vg.Col(232, 112, 100);
        foreach (var s in new[] { -1, 1 })
        {
            v.Poly(new Vector2[] { new(0, -72.4f), new(s * 14.6f, -58.4f), new(s * 12.8f, -55.4f), new(0, -67.4f) }, s < 0 ? roof : Vg.Darken(roof, 0.16f), L, 1.3f);
            for (var i = 1; i < 4; i++)
                v.Line(s * i * 3.4f, -71 + (i * 3.3f), s * i * 3.1f, -66.6f + (i * 3), Vg.Darken(roof, 0.36f), 0.8f);
        }

        v.Line(-1, -71, -12.6f, -59.6f, Vg.Lighten(roof, 0.4f), 0.9f);

        // El pájaro, dando saltitos en la repisa.
        var hop = MathF.Abs(MathF.Sin(t * 3)) * 2;
        var b = v.At(new Vector2(12.6f, -44.4f - hop));
        var y = Vg.Col(255, 212, 92);
        MogPainter.Feather(b, new Vector2(-3, -1.4f), new Vector2(-8, -3.4f), 1.8f, Vg.Darken(y, 0.18f), L, 0.9f);
        b.Ellipse(0, -2, 4.4f, 3.6f, Vg.Darken(y, 0.12f), L, 1.1f);
        b.Ellipse(0.4f, -1.4f, 3, 2.2f, Vg.Col(255, 240, 190));
        b.Circle(3, -5.4f, 3, y, L, 1.1f);
        b.Ellipse(-1, -2.4f, 2.4f, 1.6f, Vg.Darken(y, 0.22f), L, 0.8f);
        b.Tri(5.6f, -6, 5.6f, -4.4f, 8.2f, -5, Vg.Col(246, 146, 62), L, 0.7f);
        b.Circle(3.8f, -6, 0.7f, L);
        b.Line(-0.8f, 1.4f, -0.8f, 3, Vg.Col(226, 130, 60), 0.9f);
        b.Line(1.2f, 1.4f, 1.2f, 3, Vg.Col(226, 130, 60), 0.9f);
        Feet(v, -6, 7, t);
    }

    private static void BeeHive(Vg v, float t)
    {
        var straw = Vg.Col(240, 196, 100);
        Craft.Shadow(v, 1, 0, 17, 3);
        Beam(v, -11.6f, -12, -13.4f, 0, 2.6f, Vg.Col(168, 114, 74));
        Beam(v, 11.6f, -12, 13.4f, 0, 2.6f, Vg.Col(168, 114, 74));
        Beam(v, -11.6f, -5, 11.6f, -5, 1.6f, Vg.Col(150, 100, 66));
        Craft.Wood(v, -17, -15.6f, 17, -11.6f, Vg.Col(196, 140, 92), 1, false, 1.3f);

        // Cesto de paja en rollos.
        for (var i = 0; i < 6; i++)
        {
            var w = 13.6f * MathF.Sqrt(1 - (i * i * 0.0256f));
            var y = -17.8f - (i * 4.3f);
            Craft.Round(v, -w, y - 2.6f, w, y + 2.6f, 2.4f, Vg.Darken(straw, 0.2f), L, 1.3f);
            Craft.Round(v, -w + 0.6f, y - 2.2f, w - 2, y + 1.1f, 1.7f, i % 2 == 0 ? straw : Vg.Lighten(straw, 0.1f));
            for (var k = -4; k <= 4; k++)
            {
                if (MathF.Abs(k * 2.9f) < w - 1.6f)
                    v.Line((k * 2.9f) - 0.8f, y + 1.7f, (k * 2.9f) + 0.8f, y - 1.6f, Vg.Darken(straw, 0.34f), 0.7f);
            }
        }

        v.Arc(0, -42, 2.6f, 2.8f, MathF.PI, MathF.Tau, L, 2.6f);
        v.Arc(0, -42, 2.6f, 2.8f, MathF.PI, MathF.Tau, straw, 1.3f);
        v.Ellipse(0, -20, 3.4f, 3, Vg.Col(96, 58, 48), L, 1);
        v.Ellipse(0, -17.4f, 4.6f, 1.1f, Vg.Col(206, 152, 100), L, 0.8f);

        // Miel que chorrea y su tarro.
        var honey = Vg.Col(255, 184, 56);
        v.Curve(7, -29, 9.4f, -26, 8.6f, -20, honey, 2.4f);
        v.Circle(8.6f, -19.4f, 1.7f, honey);
        v.Circle(8.2f, -20, 0.5f, Vg.Col(255, 240, 190));
        Craft.Round(v, -15.6f, -21.4f, -9.6f, -15.6f, 1.2f, honey, L, 1.1f);
        Craft.Round(v, -16, -23.4f, -9.2f, -20.8f, 0.8f, Vg.Col(250, 246, 236), L, 1);
        v.Rect(-14.4f, -19.6f, -10.8f, -17.2f, Vg.Col(255, 248, 226));
        v.Heart(-12.6f, -18.6f, 0.8f, Vg.Col(240, 110, 120));

        for (var i = 0; i < 3; i++)
        {
            var a = (t * (1.6f + (i * 0.5f))) + (i * 2.1f);
            Bee(v.At(new Vector2(MathF.Cos(a) * (15 + (i * 4)), -30 + (MathF.Sin(a * 1.5f) * 9)), 0, 0.9f), t + i, MathF.Sin(a) > 0 ? -1 : 1);
        }

        Feet(v, -16, 16, t);
    }

    /// <summary>Abejita regordeta mirando hacia <paramref name="dir"/>.</summary>
    private static void Bee(Vg v, float t, float dir)
    {
        var b = v;
        b.Stretch *= new Vector2(dir, 1);
        var flap = MathF.Abs(MathF.Sin(t * 26));
        b.Ellipse(-1, -3 - flap, 1.7f, 2.2f, Vg.Col(236, 246, 255, 220), Vg.Col(110, 120, 160), 0.7f);
        b.Ellipse(1.2f, -3 - (flap * 0.8f), 1.5f, 2, Vg.Col(236, 246, 255, 220), Vg.Col(110, 120, 160), 0.7f);
        b.Tri(-3, -0.7f, -3, 0.7f, -4.6f, 0, L);
        b.Ellipse(0, 0, 3.4f, 2.4f, Vg.Col(255, 208, 72), L, 0.9f);
        b.Line(-1.2f, -2, -1.2f, 2, L, 1.1f);
        b.Line(0.6f, -2.2f, 0.6f, 2.2f, L, 1.1f);
        b.Circle(2.3f, -0.4f, 0.5f, L);
    }

    private static void Windmill(Vg v, float t, bool glow)
    {
        var wall = Vg.Col(250, 238, 216);
        Craft.Shadow(v, 1, 0, 17, 3.4f);
        Span<Vector2> tower = stackalloc Vector2[] { new(-13, 0), new(-10, -32), new(-7.4f, -63), new(7.4f, -63), new(10, -32), new(13, 0) };
        v.Poly(tower, wall, L, 1.5f);
        v.Poly(new Vector2[] { new(5, 0), new(3.4f, -62.6f), new(6.8f, -62.6f), new(9.4f, -32), new(12.2f, 0) }, Vg.Darken(wall, 0.15f));
        for (var i = 0; i < 9; i++)
        {
            // Ladrillitos que asoman entre el encalado.
            var y = -12 - (Rnd(i, 191) * 46);
            var x = -7 + (Rnd(i, 192) * 11);
            Craft.Round(v, x, y, x + 3.6f, y + 1.8f, 0.5f, i % 2 == 0 ? Vg.Col(232, 176, 140) : Vg.Col(240, 206, 168));
        }

        Stones(v, -13.4f, 13.4f, -7, 0.4f, 2, Vg.Col(190, 184, 190), 196);
        Door(v, 0, 0, 8.6f, 15, Vg.Col(176, 114, 74));
        Window(v, 0, -27, 5, 5, Vg.Col(222, 168, 116), glow, true);
        Window(v, 0, -43, 3.8f, 3.8f, Vg.Col(222, 168, 116), false, true);
        Craft.Round(v, -10.4f, -34.4f, 10.4f, -32.2f, 0.8f, Vg.Col(206, 150, 100), L, 1);

        // Caperuza.
        ScenePainter.Roof(v, 0, -62, 10.6f, 1.6f, 13, Vg.Col(228, 106, 92));
        Craft.Knob(v, 0, -76.6f, 1.8f);

        // Aspas de celosía con su lona.
        var hub = new Vector2(0, -64);
        for (var i = 0; i < 4; i++)
        {
            var a = v.At(hub, (t * 0.9f) + (i * MathF.PI / 2));
            a.Poly(new Vector2[] { new(7, 0.8f), new(33.4f, 0.8f), new(33.4f, 8.4f), new(7, 6.2f) }, Vg.Col(255, 250, 240), L, 1);
            a.Poly(new Vector2[] { new(7.6f, 3.8f), new(32.8f, 5), new(32.8f, 7.8f), new(7.6f, 5.7f) }, Vg.Col(246, 170, 152));
            for (var k = 0; k < 6; k++)
                a.Line(10 + (k * 4.4f), 0.8f, 10 + (k * 4.4f), 6.6f + (k * 0.35f), Vg.Col(190, 138, 96), 0.8f);
            a.Line(2, 0, 34, 0, L, 2.8f);
            a.Line(2, 0, 33.6f, 0, Vg.Col(196, 140, 92), 1.4f);
        }

        Craft.Knob(v, hub.X, hub.Y, 3.4f);

        // Sacos de harina a la puerta.
        Sack(v.At(new Vector2(-12.6f, -6), -0.08f, 0.62f), Vg.Col(240, 220, 184));
        Sack(v.At(new Vector2(12.8f, -5), 0.1f, 0.52f), Vg.Col(228, 200, 160));
        Feet(v, -18, 18, t);
    }

    // ---------------- Figuras ----------------

    private static void Chocobo(Vg v, float t)
    {
        var bob = MathF.Sin(t * 2) * 0.9f;
        var yellow = Vg.Col(255, 218, 92);
        var shade = Vg.Col(232, 174, 62);
        var leg = Vg.Col(242, 158, 74);
        Craft.Shadow(v, 1, 0, 16, 3.2f);
        foreach (var (x, k) in new[] { (5f, 0.16f), (-4f, 0f) })
        {
            var c = Vg.Darken(leg, k);
            Beam(v, x + 0.6f, -15, x - 1.4f, -8, 2.4f, c);
            Beam(v, x - 1.4f, -8, x, -1.4f, 2, c);
            foreach (var toe in new[] { -3.4f, 1.4f, 4.6f })
                Beam(v, x, -1.6f, x + toe, 0, 1.4f, c);
        }

        // Cola en abanico.
        for (var i = 0; i < 4; i++)
        {
            var sway = MathF.Sin((t * 2) + i) * 0.8f;
            MogPainter.Feather(v, new Vector2(-12, -25 + bob), new Vector2(-28 + (i * 3.4f), -29 - (i * 4.4f) + bob + sway), 3.2f, i % 2 == 0 ? yellow : Vg.Lighten(yellow, 0.24f), L, 1.1f, shade);
        }

        // Cuerpo y cuello.
        Span<Vector2> body = stackalloc Vector2[] { new(-15, -26 + bob), new(-12, -34 + bob), new(-3, -37 + bob), new(4, -40 + bob), new(5, -48 + bob), new(12.6f, -48 + bob), new(14.4f, -38 + bob), new(15.4f, -27 + bob), new(11, -16 + bob), new(1, -12.6f + bob), new(-9, -16 + bob) };
        MogPainter.Solid(v, new Vector2(1, -26 + bob), Craft.Soft(body.ToArray()), yellow, shade, L, 1.5f, 0.92f, -0.6f, -0.8f);
        for (var i = 0; i < 4; i++)
            v.Curve(6 + (i % 2 * 3), -37 + (i * 4) + bob, 8 + (i % 2 * 3), -34 + (i * 4) + bob, 10 + (i % 2 * 3), -37 + (i * 4) + bob, shade, 1);

        // Ala plegada.
        for (var i = 2; i >= 0; i--)
            MogPainter.Feather(v, new Vector2(3, -29 + (i * 1.4f) + bob), new Vector2(-14 + (i * 2.4f), -24 + (i * 4) + bob), 3.6f, i == 0 ? Vg.Lighten(yellow, 0.16f) : yellow, L, 1.1f, shade);

        // Cabeza con cresta.
        for (var i = 0; i < 3; i++)
            MogPainter.Feather(v, new Vector2(6 - (i * 0.6f), -58 + (i * 1.4f) + bob), new Vector2(3 - (i * 4.6f), -69 + (i * 4) + bob + MathF.Sin((t * 2.4f) + i)), 2.2f, Vg.Lighten(yellow, 0.2f), L, 1.1f);
        v.Circle(9, -52 + bob, 8.4f, shade, L, 1.5f);
        v.Circle(8.6f, -52.6f + bob, 7.4f, yellow);
        v.Ellipse(9.4f, -48.4f + bob, 1.8f, 1.1f, Vg.Col(255, 158, 120, 200));
        MogPainter.Horn(v, new Vector2(15, -56 + bob), new Vector2(21, -56 + bob), new Vector2(24.6f, -50.6f + bob), new Vector2(20, -49.4f + bob), new Vector2(15.4f, -49.6f + bob), Vg.Col(248, 164, 74), L, 1.2f);
        v.Line(16, -51.6f + bob, 21.6f, -51 + bob, Vg.Darken(leg, 0.36f), 0.9f);
        v.Circle(18.4f, -53.8f + bob, 0.5f, Vg.Darken(leg, 0.5f));
        if (t % 4.4f < 0.16f)
            v.Arc(12, -53.4f + bob, 1.8f, 1.6f, 0.2f, 2.9f, L, 1.2f);
        else
        {
            v.Ellipse(12, -53.8f + bob, 1.9f, 2.5f, L);
            v.Circle(11.5f, -54.8f + bob, 0.8f, Craft.White);
            v.Circle(12.7f, -52.8f + bob, 0.4f, Vg.Col(150, 190, 240));
        }

        // Pañuelo con cascabel.
        v.Curve(3.6f, -44 + bob, 9, -39.6f + bob, 14, -43.6f + bob, L, 4.8f);
        v.Curve(3.8f, -44 + bob, 9, -39.8f + bob, 13.8f, -43.6f + bob, Vg.Col(232, 92, 104), 3);
        Craft.Knob(v, 9.6f, -39.6f + bob, 1.9f);
        Feet(v, -13, 14, t);
    }

    private static void KupoSign(Vg v, float t)
    {
        Craft.Shadow(v, 1, 0, 9, 2.4f);
        Post(v, 0, -44, 1, 4.2f, Vg.Col(164, 112, 74));
        Craft.Wood(v, -21, -41, 21, -23, Vg.Col(226, 176, 116), 2.4f, false, 1.5f);
        Craft.Round(v, -19, -39.2f, 19, -25, 1.6f, 0, Vg.WithAlpha(Vg.Col(140, 90, 60), 0.7f), 0.8f);
        foreach (var (x, y) in new[] { (-18f, -38f), (18f, -38f), (-18f, -26f), (18f, -26f) })
            v.Circle(x, y, 0.9f, Vg.Col(112, 104, 120));
        v.Text(-13.4f, -37.9f, "Kupo!", Vg.Col(255, 240, 210), 11);
        v.Text(-14, -38.5f, "Kupo!", Vg.Col(98, 56, 50), 11);
        v.Heart(16, -28.4f, 1.5f, Vg.Col(238, 104, 124));

        // Orejitas y pompón de moogle sobre la tabla.
        foreach (var s in new[] { -1, 1 })
            MogPainter.Horn(v, new Vector2(s * 15.4f, -40.8f), new Vector2(s * 17, -48), new Vector2(s * 12.6f, -50.6f), new Vector2(s * 8.4f, -46), new Vector2(s * 8, -40.8f), Craft.Linen, L, 1.2f);
        var sway = MathF.Sin(t * 1.6f) * 1.4f;
        v.Curve(0, -44, 0.6f, -49, sway, -52, L, 1.4f);
        Pom(v, sway, -55, 4, Vg.Col(240, 88, 104));

        var g = Vg.Col(108, 176, 90);
        v.Curve(-1, 0, -7, -8, -1.6f, -18, Vg.Darken(g, 0.4f), 1.2f);
        for (var i = 0; i < 4; i++)
            Sprig(v, i % 2 == 0 ? -2.6f : 2.4f, -4 - (i * 4.6f), 5, i % 2 == 0 ? -2.6f : -0.5f, i % 2 == 0 ? g : Vg.Lighten(g, 0.18f));
        MogPainter.Blossom(v, -3.4f, -18, 2.3f, Vg.Col(255, 226, 130), Vg.Col(246, 168, 66), L);
        Feet(v, -8, 9, t);
        MogPainter.Blossom(v, 7, -3, 2.3f, Vg.Col(255, 178, 200), Craft.Gold, L);
    }

    private static void Sunflowers(Vg v, float t)
    {
        var g = Vg.Col(108, 178, 88);
        Craft.Shadow(v, 1, 0, 16, 2.8f);
        foreach (var i in new[] { 1, 0, 2 })
        {
            var x = -10 + (i * 10);
            var h = 44 + (i % 2 * 13);
            var sway = MathF.Sin((t * 1.3f) + i) * 2;
            var lean = (i - 1) * 2.4f;
            v.Curve(x * 0.6f, 0, x + lean, -h * 0.5f, x + lean + (sway * 1.4f), -h, L, 3.6f);
            v.Curve(x * 0.6f, 0, x + lean, -h * 0.5f, x + lean + (sway * 1.4f), -h, g, 2.1f);
            MogPainter.Feather(v, new Vector2(x * 0.8f, -h * 0.26f), new Vector2((x * 0.8f) + 10, (-h * 0.26f) - 6 + (sway * 0.4f)), 3.8f, g, L, 1.1f, Vg.Darken(g, 0.3f));
            MogPainter.Feather(v, new Vector2(x * 0.9f, -h * 0.46f), new Vector2((x * 0.9f) - 10, (-h * 0.46f) - 5 + (sway * 0.4f)), 3.6f, Vg.Lighten(g, 0.16f), L, 1.1f, Vg.Darken(g, 0.3f));
            SunHead(v.At(new Vector2(x + lean + (sway * 1.4f), -h), sway * 0.04f), 1);
        }

        Feet(v, -11, 12, t);
    }

    /// <summary>Flor de girasol: dos coronas de pétalos y las pipas en espiral.</summary>
    private static void SunHead(Vg v, float k)
    {
        for (var ring = 0; ring < 2; ring++)
        {
            for (var p = 0; p < 12; p++)
            {
                var (s, c) = MathF.SinCos((p + (ring * 0.5f)) * MathF.Tau / 12);
                var r = (ring == 0 ? 10.2f : 8.8f) * k;
                MogPainter.Feather(v, new Vector2(c * 3 * k, s * 3 * k), new Vector2(c * r, s * r), 1.9f * k, ring == 0 ? Vg.Col(246, 178, 52) : Vg.Col(255, 216, 84), L, 0.8f);
            }
        }

        v.Circle(0, 0, 5 * k, Vg.Col(112, 68, 48), L, 1.1f);
        v.Circle(-0.3f * k, -0.3f * k, 4.1f * k, Vg.Col(152, 96, 60));
        for (var i = 1; i < 18; i++)
        {
            var (s, c) = MathF.SinCos(i * 2.4f);
            var d = MathF.Sqrt(i) * 0.94f * k;
            v.Circle(c * d, s * d, 0.45f * k, i % 2 == 0 ? Vg.Col(92, 54, 42) : Vg.Col(222, 164, 92));
        }
    }

    private static void Scarecrow(Vg v, float t, bool mog)
    {
        Craft.Shadow(v, 1, 0, 9, 2.4f);
        var w = v;
        w.Rotation = MathF.Sin(t * 1.2f) * 0.05f;
        var straw = Vg.Col(248, 212, 118);
        Post(w, 0, -50, 1, 3.8f, Vg.Col(164, 112, 74));
        Beam(w, -21, -42, 21, -42, 2.8f, Vg.Col(182, 126, 82));

        void Straw(float x, float y, float a, int n, float len)
        {
            for (var i = 0; i < n; i++)
            {
                var (s, c) = MathF.SinCos(a + ((i - ((n - 1) / 2f)) * 0.3f));
                w.Line(x, y, x + (c * len), y + (s * len), Vg.Darken(straw, 0.4f), 2.1f);
                w.Line(x, y, x + (c * (len - 0.5f)), y + (s * (len - 0.5f)), i % 2 == 0 ? straw : Vg.Lighten(straw, 0.3f), 1.1f);
            }
        }

        // Paja por las mangas y por debajo de la camisa.
        Straw(-20, -41, 2.7f, 5, 8);
        Straw(20, -41, 0.44f, 5, 8);
        for (var i = 0; i < 6; i++)
            Straw(-9 + (i * 3.6f), -21, 1.57f + ((i - 2.5f) * 0.08f), 2, 6);

        var shirt = mog ? Vg.Col(190, 122, 206) : Vg.Col(98, 146, 214);
        Span<Vector2> s0 = stackalloc Vector2[] { new(-20.6f, -46), new(-7, -48.6f), new(0, -46.6f), new(7, -48.6f), new(20.6f, -46), new(21.4f, -37.6f), new(11.6f, -36.4f), new(12.6f, -19.6f), new(6, -21.4f), new(0, -18.8f), new(-6, -21.4f), new(-12.6f, -19.6f), new(-11.6f, -36.4f), new(-21.4f, -37.6f) };
        MogPainter.Solid(w, new Vector2(0, -38), s0, shirt, Vg.Darken(shirt, 0.24f), L, 1.5f, 0.94f, -0.6f, -0.5f);
        if (mog)
        {
            foreach (var (x, y) in new[] { (-7f, -40f), (6f, -42f), (-5f, -28f), (8f, -31f), (-15f, -42f), (15.4f, -42f), (1f, -24f) })
                Glint(w, x, y, 1.8f, Vg.Col(255, 240, 180));
        }
        else
        {
            for (var x = -9f; x <= 10; x += 6)
                w.Line(x, -45.4f, x, -21.6f, Vg.WithAlpha(Vg.Lighten(shirt, 0.5f), 0.6f), 1.2f);
            for (var y = -42f; y < -22; y += 6)
                w.Line(-11, y, 11, y, Vg.WithAlpha(Vg.Darken(shirt, 0.3f), 0.6f), 1.2f);
        }

        // Parches cosidos, botones y cuerda en la cintura.
        var patch = mog ? Vg.Col(255, 206, 120) : Vg.Col(238, 128, 98);
        Craft.Round(w, 3.6f, -33.6f, 10, -27.4f, 0.8f, patch, L, 0.9f);
        Craft.Stitch(w, new Vector2(4.6f, -32.6f), new Vector2(9.4f, -32.6f), Craft.White, 1.8f);
        Craft.Stitch(w, new Vector2(4.6f, -28.4f), new Vector2(9.4f, -28.4f), Craft.White, 1.8f);
        for (var i = 0; i < 3; i++)
            w.Circle(0, -43 + (i * 5.4f), 1.1f, Vg.Col(255, 240, 210), L, 0.7f);
        w.Curve(-11.6f, -26, 0, -23.4f, 11.8f, -26, L, 2.6f);
        w.Curve(-11.6f, -26, 0, -23.4f, 11.8f, -26, Vg.Col(232, 206, 154), 1.4f);

        Straw(0, -48, 1.57f, 9, 5);
        if (mog)
        {
            ItemPainter.MogFace(w.At(new Vector2(0, -57), MathF.Sin(t * 0.9f) * 0.06f), 1.06f, Vg.Col(240, 88, 104));
            Craft.Stitch(w, new Vector2(6, -62), new Vector2(9.6f, -58), Vg.Col(190, 110, 130), 1.6f);
            MogPainter.Ribbon(w, 0, -46.4f, 0.5f, Vg.Col(255, 196, 92), L);
        }
        else
        {
            var sack = Vg.Col(246, 226, 178);
            Straw(-7, -54, 2.6f, 4, 6);
            Straw(7, -54, 0.5f, 4, 6);
            w.Circle(0, -54, 9.2f, Vg.Darken(sack, 0.14f), L, 1.5f);
            w.Circle(-0.5f, -54.6f, 8, sack);
            foreach (var s in new[] { -1, 1 })
            {
                w.Line((s * 3.4f) - 1.5f, -55.6f, (s * 3.4f) + 1.5f, -52.8f, L, 1.3f);
                w.Line((s * 3.4f) + 1.5f, -55.6f, (s * 3.4f) - 1.5f, -52.8f, L, 1.3f);
                w.Ellipse(s * 5.6f, -51, 1.7f, 1, Vg.Col(255, 162, 134, 210));
            }

            w.Tri(-1.3f, -52.6f, 1.3f, -52.6f, 0, -50.8f, Vg.Col(240, 138, 66), L, 0.8f);
            w.Curve(-4, -49.6f, 0, -46.8f, 4, -49.6f, L, 1.1f);
            for (var i = -1; i <= 1; i++)
                w.Line(i * 2.2f, -49.2f + (i == 0 ? 0.6f : 0), i * 2.2f, -47.2f + (i == 0 ? 0.6f : 0), L, 0.8f);

            // Sombrero de paja con cinta y un cuervo de visita.
            var hat = Vg.Col(232, 184, 100);
            w.Ellipse(0, -60.4f, 16.4f, 3.8f, Vg.Darken(hat, 0.2f), L, 1.4f);
            w.Ellipse(0, -60.9f, 15.4f, 2.8f, hat);
            MogPainter.Solid(w, new Vector2(0, -65), new Vector2[] { new(-8.4f, -60.6f), new(-7.6f, -67), new(-3.6f, -71), new(1.4f, -69.6f), new(5.4f, -71), new(7.8f, -66.4f), new(8.4f, -60.6f) }, hat, Vg.Darken(hat, 0.2f), L, 1.3f, 0.92f, -0.4f, 0);
            w.Curve(-8.2f, -62.4f, 0, -60, 8.2f, -62.4f, Vg.Col(222, 84, 84), 2.6f);
            for (var i = -2; i <= 2; i++)
                w.Line(i * 2.8f, -69 + MathF.Abs(i), i * 3.1f, -64, Vg.Darken(hat, 0.24f), 0.7f);
            MogPainter.Blossom(w, 6, -63, 2.3f, Craft.Linen, Craft.Gold, L);
            Crow(w.At(new Vector2(-15.6f, -46.4f), 0, 0.8f), t);
        }

        Feet(v, -8, 9, t);
    }

    /// <summary>Cuervo regordete que no se asusta de nada.</summary>
    private static void Crow(Vg v, float t)
    {
        var black = Vg.Col(84, 80, 118);
        var peck = MathF.Max(0, MathF.Sin(t * 1.7f)) * 0.2f;
        v.Line(-1, 0, -1, 2, Vg.Col(236, 160, 72), 1);
        v.Line(1.4f, 0, 1.4f, 2, Vg.Col(236, 160, 72), 1);
        MogPainter.Feather(v, new Vector2(-3, -3), new Vector2(-9.4f, -1), 2, Vg.Darken(black, 0.2f), L, 1);
        v.Ellipse(0, -4, 5, 4.4f, black, L, 1.2f);
        MogPainter.Feather(v, new Vector2(2, -5.6f), new Vector2(-6, -2), 2.4f, Vg.Lighten(black, 0.16f), L, 0.9f);
        var h = v.At(new Vector2(3, -8), peck);
        h.Circle(0, 0, 3.3f, black, L, 1.2f);
        h.Tri(2.6f, -1, 2.6f, 1.2f, 6.6f, 0.6f, Vg.Col(250, 178, 78), L, 0.9f);
        h.Circle(0.8f, -0.8f, 1.1f, Craft.White);
        h.Circle(1.1f, -0.8f, 0.6f, L);
    }

    private static void Rainbow(Vg v, float t, bool glow)
    {
        Span<uint> bands = [Vg.Col(255, 128, 138), Vg.Col(255, 184, 112), Vg.Col(255, 236, 132), Vg.Col(154, 226, 146), Vg.Col(134, 204, 250), Vg.Col(196, 164, 250)];
        v.Arc(0, 0, 36, 42, MathF.PI, MathF.Tau, Vg.WithAlpha(L, 0.75f), 1.4f);
        for (var i = 0; i < 6; i++)
        {
            v.Arc(0, 0, 34 - (i * 3.4f), 40 - (i * 3.4f), MathF.PI, MathF.Tau, bands[i], 3.8f);
            v.Arc(0, 0, 35 - (i * 3.4f), 41 - (i * 3.4f), MathF.PI * 1.12f, MathF.PI * 1.44f, Vg.Lighten(bands[i], 0.5f), 0.9f);
        }

        v.Arc(0, 0, 15.2f, 21.2f, MathF.PI, MathF.Tau, Vg.WithAlpha(L, 0.75f), 1.4f);
        for (var i = 0; i < 7; i++)
        {
            var a = MathF.PI * (1.08f + (i * 0.14f));
            var tw = MathF.Max(0, MathF.Sin((t * 2) + (i * 1.7f)));
            Glint(v, MathF.Cos(a) * (18 + (i * 2.4f)), MathF.Sin(a) * (25 + (i * 2)), 3.4f * tw, Craft.White);
        }

        foreach (var s in new[] { -1, 1 })
        {
            var y = -4 + (MathF.Sin((t * 1.2f) + s) * 0.8f);
            Craft.Cloud(v, new Vector3[] { new((s * 26) - 8, y + 1, 5), new((s * 26) - 2, y - 3, 6.6f), new((s * 26) + 6, y - 1, 5.8f), new((s * 26) + 1, y + 2, 5.4f) }, Craft.White, Vg.Col(214, 226, 246), L);
            v.Circle((s * 26) - 3, y - 0.4f, 0.9f, L);
            v.Circle((s * 26) + 2, y - 0.4f, 0.9f, L);
            v.Arc((s * 26) - 0.5f, y + 0.8f, 1.2f, 1, 0.2f, 2.9f, L, 0.9f);
            v.Ellipse((s * 26) - 5, y + 1.4f, 1.3f, 0.8f, Vg.Col(255, 176, 190));
            v.Ellipse((s * 26) + 4, y + 1.4f, 1.3f, 0.8f, Vg.Col(255, 176, 190));
        }

        if (glow)
            ScenePainter.AddLight(v.P(0, -30), 3 * v.Scale, Vg.Col(255, 240, 200));
    }

    private static void MandrakeStatue(Vg v, float t)
    {
        var bob = MathF.Sin(t * 2) * 0.8f;
        Craft.Shadow(v, 1, 0, 17, 3);
        Craft.Block(v, -16, -5, 16, 0.6f, 1.2f, Vg.Col(190, 186, 200), 1.3f);
        Craft.Block(v, -13, -11, 13, -4.6f, 1.2f, Vg.Col(212, 208, 220), 1.3f);
        Craft.Round(v, -7, -9.8f, 7, -5.8f, 0.8f, Craft.Gold, L, 0.9f);
        v.Star(0, -7.8f, 1.5f, Vg.Col(255, 250, 220));
        var skin = Vg.Col(240, 208, 156);

        // Hojas de la cabeza, por detrás.
        for (var i = 0; i < 5; i++)
        {
            var a = -MathF.PI * (0.14f + (i * 0.18f));
            var (s, c) = MathF.SinCos(a + (MathF.Sin((t * 1.6f) + i) * 0.05f));
            var len = i == 2 ? 21 : 17;
            MogPainter.Feather(v, new Vector2(c * 3, -39 + bob), new Vector2(c * len, -39 + (s * len) + bob), 4.2f, i % 2 == 0 ? Vg.Col(108, 186, 92) : Vg.Col(134, 206, 108), L, 1.2f, Vg.Col(66, 134, 70));
        }

        MogPainter.Blossom(v, 0, -43 + bob, 3.2f, Vg.Col(214, 172, 255), Craft.Gold, L);
        foreach (var s in new[] { -1, 1 })
        {
            Beam(v, s * 11.6f, -23 + bob, s * 19, -31 + bob + MathF.Sin((t * 3) + s), 3.4f, skin);
            v.Circle(s * 19, -31.6f + bob + MathF.Sin((t * 3) + s), 2.4f, skin, L, 1.1f);
            Beam(v, s * 5, -14 + bob, s * 6, -11, 4, Vg.Darken(skin, 0.1f));
        }

        Span<Vector2> body = stackalloc Vector2[] { new(-10, -38 + bob), new(0, -41.6f + bob), new(10, -38 + bob), new(14.4f, -28 + bob), new(12, -17 + bob), new(4, -11.6f + bob), new(-4, -11.6f + bob), new(-12, -17 + bob), new(-14.4f, -28 + bob) };
        MogPainter.Solid(v, new Vector2(0, -26 + bob), Craft.Soft(body.ToArray()), skin, Vg.Darken(skin, 0.2f), L, 1.5f, 0.91f, -0.7f, -0.7f);
        v.Curve(-8, -37 + bob, -4, -35.4f + bob, 0, -37 + bob, Vg.Darken(skin, 0.24f), 0.9f);
        v.Curve(4, -14.6f + bob, 7, -16 + bob, 10, -18 + bob, Vg.Darken(skin, 0.24f), 0.9f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 5, -28.6f + bob, 2, 2.7f, L);
            v.Circle((s * 5) - 0.6f, -29.8f + bob, 0.9f, Craft.White);
            v.Ellipse(s * 9, -24 + bob, 2, 1.2f, Vg.Col(255, 160, 134, 210));
        }

        v.Ellipse(0, -22 + bob, 2.8f, 3 + (MathF.Sin(t * 2) * 0.5f), Vg.Col(140, 58, 66), L, 1.1f);
        v.Ellipse(0, -20.8f + bob, 1.7f, 1.2f, Vg.Col(246, 138, 134));
        Craft.Notes(v, 18, -44, t, 12);
        Feet(v, -16, 16, t);
    }

    /// <summary>Nuez kupo con su caperuza rayada, su rabito y su brillo.</summary>
    internal static void Nut(Vg v, float x, float y, float r, uint col = 0)
    {
        var nut = col == 0 ? Vg.Col(206, 142, 78) : col;
        var cap = Vg.Darken(nut, 0.36f);
        v.Line(x, y - (r * 1.1f), x + (r * 0.2f), y - (r * 1.6f), L, r * 0.36f);
        MogPainter.Horn(v, new Vector2(x - r, y - (r * 0.3f)), new Vector2(x - (r * 0.9f), y + (r * 0.9f)), new Vector2(x, y + (r * 1.25f)), new Vector2(x + (r * 0.9f), y + (r * 0.9f)), new Vector2(x + r, y - (r * 0.3f)), Vg.Darken(nut, 0.12f), L, MathF.Max(0.8f, r * 0.26f));
        v.Ellipse(x - (r * 0.12f), y + (r * 0.18f), r * 0.7f, r * 0.72f, nut);
        v.Ellipse(x - (r * 0.38f), y + (r * 0.1f), r * 0.18f, r * 0.34f, Vg.Lighten(nut, 0.55f));
        v.Ellipse(x, y - (r * 0.48f), r * 1.16f, r * 0.68f, cap, L, MathF.Max(0.8f, r * 0.26f));
        v.Line(x - (r * 0.7f), y - (r * 0.42f), x - (r * 0.1f), y - (r * 0.94f), Vg.Lighten(cap, 0.3f), r * 0.16f);
        v.Line(x - (r * 0.1f), y - (r * 0.18f), x + (r * 0.56f), y - (r * 0.8f), Vg.Lighten(cap, 0.3f), r * 0.16f);
    }

    private static void NutTree(Vg v, float t)
    {
        Craft.Shadow(v, 1, 0, 24, 4);
        var bark = Vg.Col(172, 116, 78);
        Beam(v, -2, -30, -11, -42, 3, bark);
        Beam(v, 2, -30, 12, -42, 3, bark);
        ScenePainter.Bole(v, 36, 4.6f, bark);
        ScenePainter.Foliage(v, -11, -44, 12.4f, Vg.Col(98, 172, 92), 3, t, L);
        ScenePainter.Foliage(v, 12, -46, 12.4f, Vg.Col(104, 178, 94), 5, t, L);
        ScenePainter.Foliage(v, 0, -58, 14.6f, Vg.Col(128, 200, 102), 8, t, L);
        var sway = MathF.Sin(t * 1.2f) * 0.8f;
        var i = 0;
        foreach (var (x, y) in new[] { (-14f, -41f), (9f, -49f), (-3f, -60f), (15f, -40f), (-6f, -49f), (7f, -63f) })
        {
            Sprig(v, x + sway, y - 3, 4.6f, i % 2 == 0 ? -0.5f : -2.6f, Vg.Col(156, 216, 116));
            Nut(v, x + sway, y + (MathF.Sin((t * 1.8f) + i++) * 0.4f), 3.1f);
        }

        Nut(v.At(new Vector2(-15, -2.4f), -0.5f), 0, 0, 2.9f);
        Nut(v.At(new Vector2(16, -2), 0.8f), 0, 0, 2.6f);
        Feet(v, -19, 20, t);
    }

    private static void Balloon(Vg v, float t)
    {
        var bob = MathF.Sin(t * 0.8f) * 3;
        var tilt = MathF.Sin(t * 0.6f) * 0.03f;
        Craft.Shadow(v, 0, -1, 11 - (bob * 0.4f), 3);

        // Cuerda a una estaca.
        v.Curve(3, -30 + bob, 14, -10, 13, -2, Vg.Col(236, 214, 170), 1);
        Beam(v, 13, -3.4f, 14, 0.6f, 1.6f, Vg.Col(176, 122, 80));
        var b = v.At(new Vector2(0, -38 + bob), tilt);
        foreach (var x in new[] { -14f, -5f, 5f, 14f })
            b.Line(x, -40, x * 0.55f, -3, Vg.Mix(L, Vg.Col(170, 130, 90), 0.4f), 1);

        // Orejas, globo y franjas.
        foreach (var s in new[] { -1, 1 })
        {
            MogPainter.Horn(b, new Vector2(s * 21, -60), new Vector2(s * 30, -74), new Vector2(s * 23, -80), new Vector2(s * 12, -78), new Vector2(s * 11, -72), Craft.Linen, L, 1.4f);
            MogPainter.Horn(b, new Vector2(s * 19, -64), new Vector2(s * 25.6f, -73), new Vector2(s * 21.6f, -76.4f), new Vector2(s * 15, -75), new Vector2(s * 14, -72), Vg.Col(255, 188, 204));
        }

        Span<Vector2> env = stackalloc Vector2[] { new(-7, -34), new(-16, -40), new(-22, -50), new(-21, -62), new(-12, -73), new(0, -77), new(12, -73), new(21, -62), new(22, -50), new(16, -40), new(7, -34) };
        MogPainter.Solid(b, new Vector2(0, -55), Craft.Soft(env.ToArray()), Craft.Linen, Vg.Darken(Craft.Linen, 0.15f), L, 1.6f, 0.93f, -0.9f, -0.8f);
        var pink = Vg.Col(248, 118, 140);
        b.Fan(new Vector2(0, -39), new Vector2[] { new(-7, -34.4f), new(-15.4f, -40), new(-19.4f, -45), new(-10, -42), new(0, -40.8f), new(10, -42), new(19.4f, -45), new(15.4f, -40), new(7, -34.4f) }, pink, L, 1.1f);
        for (var i = -2; i <= 2; i++)
            b.Star(i * 6.4f, -39.4f - (MathF.Abs(i) * 1.1f), 1.7f, Vg.Col(255, 240, 180), 0.2f);
        b.Curve(-15.6f, -66, -12, -72, -6, -74, Craft.White, 1.8f);

        foreach (var s in new[] { -1, 1 })
        {
            b.Ellipse(s * 7.6f, -57, 2.1f, 2.9f, L);
            b.Circle((s * 7.6f) - 0.6f, -58.2f, 0.9f, Craft.White);
            b.Ellipse(s * 13, -51.6f, 2.6f, 1.6f, Vg.Col(255, 172, 188, 220));
        }

        b.Ellipse(0, -53, 3, 2.3f, Vg.Col(240, 104, 124), L, 1);
        b.Arc(-1.7f, -50, 1.7f, 1.4f, 0.2f, 2.9f, L, 1);
        b.Arc(1.7f, -50, 1.7f, 1.4f, 0.2f, 2.9f, L, 1);
        var sway = MathF.Sin(t * 1.5f) * 1.6f;
        b.Curve(0, -77, 0.6f, -81, sway, -83.6f, L, 1.5f);
        Pom(b, sway, -87, 4.4f, Vg.Col(240, 88, 104));

        // Barquilla de mimbre con saquitos.
        var wicker = Vg.Col(222, 172, 106);
        Craft.Round(b, -8.4f, -3, 8.4f, 9, 2, Vg.Darken(wicker, 0.24f), L, 1.4f);
        Craft.Round(b, -7.8f, -2.4f, 6.8f, 7.4f, 1.8f, wicker);
        for (var r = 0; r < 4; r++)
        {
            for (var i = 0; i < 6; i++)
                b.Curve(-7.6f + (i * 2.5f) + (r % 2 * 1.2f), 0.6f + (r * 2.2f), -6.4f + (i * 2.5f) + (r % 2 * 1.2f), 1.8f + (r * 2.2f), -5.2f + (i * 2.5f) + (r % 2 * 1.2f), 0.6f + (r * 2.2f), Vg.Darken(wicker, 0.34f), 0.8f);
        }

        Craft.Round(b, -9.2f, -4.6f, 9.2f, -1.4f, 1.2f, Vg.Lighten(wicker, 0.2f), L, 1.2f);
        foreach (var s in new[] { -1, 1 })
        {
            b.Line(s * 9, -2, s * 10, 1, L, 1);
            b.Ellipse(s * 10.2f, 3.4f, 2.2f, 2.9f, Vg.Col(200, 152, 104), L, 1);
        }

        Feet(v, -12, 9, t);
    }

    // ---------------- Hallazgos de los mapas ----------------

    /// <summary>Adornos encontrados en los mapas: parterre, estatua de moogle o seto recortado, con el color del mapa.</summary>
    private static void Found(Vg v, FindInfo f, float t)
    {
        var col = Vg.Hsv(f.Hue, 0.5f, 1);
        var mate = Vg.Hsv((f.Hue + 0.12f) % 1, 0.34f, 1);
        switch (f.Variant)
        {
            case 0:
            {
                // Parterre redondo con borde de piedras.
                Craft.Shadow(v, 1, 0.6f, 29, 6);
                v.Ellipse(0, -5, 25, 7, Vg.Col(122, 82, 58), L, 1.2f);
                v.Ellipse(0, -5.6f, 22, 5.4f, Vg.Col(148, 102, 70));
                for (var row = 0; row < 3; row++)
                {
                    for (var i = 0; i < 6 - (row % 2); i++)
                    {
                        var x = ((i - ((5 - (row % 2)) / 2f)) * 7.4f) + (Rnd(i, row) * 2);
                        var y = -8.4f + (row * 3.2f);
                        var sway = MathF.Sin((t * 1.6f) + i + row) * 0.9f;
                        var top = y - 8 - (Rnd(i, row + 4) * 5);
                        v.Curve(x, y, x, (y + top) / 2, x + sway, top, GrassDark, 1.5f);
                        Sprig(v, x, y - 2, 5, i % 2 == 0 ? -0.6f : -2.5f, i % 2 == 0 ? Vg.Col(112, 184, 92) : Vg.Col(92, 158, 84));
                        if ((i + row) % 4 == 3)
                            Tulip(v, x + sway, top + 1, 1.7f, mate);
                        else
                            MogPainter.Blossom(v, x + sway, top, 3.5f, (i + row) % 2 == 0 ? col : mate, Vg.Col(255, 226, 120), L, i);
                    }
                }

                for (var i = 0; i < 15; i++)
                {
                    var (s, c) = MathF.SinCos(0.14f + (i * (MathF.PI - 0.28f) / 14));
                    ScenePainter.Orb(v, c * 26, -5 + (s * 7), 3.6f, 2.7f, Vg.Mix(Vg.Col(214, 208, 210), col, i % 3 == 0 ? 0.24f : 0.08f), 1);
                }

                break;
            }

            case 1:
            {
                // Estatua de moogle en su pedestal.
                var stone = Vg.Mix(Vg.Col(216, 212, 222), col, 0.3f);
                Craft.Shadow(v, 1, 0, 19, 3.2f);
                Craft.Block(v, -17, -5, 17, 0.6f, 1.2f, Vg.Darken(stone, 0.12f), 1.3f);
                Craft.Block(v, -14, -11, 14, -4.6f, 1.2f, stone, 1.3f);
                v.Star(0, -7.8f, 2, Vg.Lighten(col, 0.3f));
                foreach (var s in new[] { -1, 1 })
                {
                    MogPainter.Horn(v, new Vector2(s * 9, -26), new Vector2(s * 19, -37), new Vector2(s * 23, -29), new Vector2(s * 17, -22), new Vector2(s * 9, -21), Vg.Lighten(stone, 0.12f), L, 1.2f);
                    v.Ellipse(s * 5, -12.4f, 4.6f, 2.6f, stone, L, 1.2f);
                }

                v.Ellipse(0, -21, 11, 10.4f, Vg.Darken(stone, 0.16f), L, 1.4f);
                v.Ellipse(-0.7f, -21.6f, 9.8f, 9, stone);
                foreach (var s in new[] { -1, 1 })
                    v.Ellipse(s * 8.6f, -21, 2.8f, 4.6f, Vg.Lighten(stone, 0.1f), L, 1.1f);
                v.Heart(0, -19, 3, Vg.Lighten(col, 0.16f));
                foreach (var s in new[] { -1, 1 })
                {
                    MogPainter.Horn(v, new Vector2(s * 11, -45), new Vector2(s * 16.6f, -55), new Vector2(s * 12, -58), new Vector2(s * 5, -54), new Vector2(s * 4, -50), stone, L, 1.3f);
                    v.Tri(s * 9.6f, -48.6f, s * 12, -55, s * 7, -51, Vg.Darken(stone, 0.18f));
                }

                v.Line(0, -50, 0, -57, L, 1.4f);
                Pom(v, 0, -60.6f, 4.2f, col);
                v.Ellipse(0, -40, 13.2f, 11.4f, Vg.Darken(stone, 0.16f), L, 1.5f);
                v.Ellipse(-0.8f, -40.8f, 11.9f, 9.9f, stone);
                foreach (var s in new[] { -1, 1 })
                    v.Arc(s * 5, -40, 2, 1.8f, MathF.PI + 0.2f, MathF.Tau - 0.2f, L, 1.4f);
                v.Ellipse(0, -37, 2.4f, 1.8f, Vg.Lighten(col, 0.1f), L, 0.9f);
                v.Arc(-1.3f, -34.8f, 1.3f, 1, 0.2f, 2.9f, L, 0.9f);
                v.Arc(1.3f, -34.8f, 1.3f, 1, 0.2f, 2.9f, L, 0.9f);
                v.Curve(-9, -47, -5, -50, 0, -50, Vg.Lighten(stone, 0.7f), 1.3f);
                for (var i = 0; i < 4; i++)
                    v.Ellipse(9 + (i * 1.6f), -10.8f + (i % 2), 2, 1.4f, i % 2 == 0 ? Vg.Col(136, 190, 102) : Vg.Col(112, 168, 90));
                Feet(v, -17, 17, t);
                break;
            }

            default:
            {
                // Seto recortado con forma de moogle, en su maceta.
                var green = Vg.Col(104, 178, 96);
                Craft.Shadow(v, 1, 0, 14, 3);
                v.Line(0, -10, 0, -20, L, 3);
                Craft.Pot(v, 0, 0, 9, 7, 10, Vg.Col(222, 128, 94), Vg.Col(255, 226, 180));
                foreach (var s in new[] { -1, 1 })
                    MogPainter.Fuzz(v, s * 10.6f, -51, 3.4f, 6, 9, 1.2f, s, Vg.Darken(green, 0.1f), L, 1.2f);
                MogPainter.Fuzz(v, 0, -22, 12.4f, 11.6f, 18, 1.8f, 0.2f, Vg.Darken(green, 0.2f), L, 1.3f);
                v.Ellipse(-1, -23, 11, 10, green);
                MogPainter.Fuzz(v, 0, -42, 12, 10.6f, 18, 1.8f, 0.5f, Vg.Darken(green, 0.14f), L, 1.3f);
                v.Ellipse(-1, -43, 10.8f, 9.2f, Vg.Lighten(green, 0.08f));
                for (var i = 0; i < 30; i++)
                {
                    var (s, c) = MathF.SinCos(i * 2.4f);
                    var d = 2 + (8 * ((i * 0.618f) % 1));
                    var cy = i % 2 == 0 ? -42 : -22;
                    v.Ellipse(c * d, cy + (s * d * 0.86f), 1.4f, 0.8f, i % 3 == 0 ? Vg.Darken(green, 0.3f) : Vg.Lighten(green, 0.36f));
                }

                foreach (var s in new[] { -1, 1 })
                {
                    v.Ellipse(s * 4.4f, -42.6f, 1.6f, 2.2f, L);
                    v.Circle((s * 4.4f) - 0.5f, -43.4f, 0.7f, Craft.White);
                    MogPainter.Blossom(v, s * 8, -38.4f, 2, mate, Craft.Gold, L);
                }

                v.Ellipse(0, -39, 2, 1.5f, col, L, 0.9f);
                v.Curve(0, -53, 0.8f, -57, 0, -60, L, 1.4f);
                Pom(v, 0, -63, 4.6f, col);
                foreach (var (x, y) in new[] { (-7f, -26f), (6f, -28f), (-2f, -17f), (8f, -18f) })
                    MogPainter.Blossom(v, x, y, 2.5f, col, Vg.Col(255, 230, 140), L, x);
                break;
            }
        }
    }
}
