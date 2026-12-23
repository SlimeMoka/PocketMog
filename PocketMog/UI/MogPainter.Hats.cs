using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los sombreros del moogle. Se dibujan con el origen en lo alto de la cabeza, y hacia arriba es negativo.</summary>
public static partial class MogPainter
{
    private static readonly uint Straw = Vg.Col(242, 212, 128);

    /// <summary>El sombrero que se ve: el elegido o, si no lleva ninguno, el de su forma.</summary>
    private static string HatOf(MogLook look)
    {
        if (look.Hat != "hat_none")
            return look.Hat;
        return look.GearForm switch
        {
            Form.Chef => "hat_chef",
            Form.Royal => "hat_crown",
            Form.Playful => "form_band",
            Form.Adventurer => "form_bandana",
            Form.Courier => "form_courier",
            Form.Bard => "form_bard",
            Form.Dreamer => "hat_nightcap",
            Form.Mage => "form_mage",
            Form.Gardener => "form_gardener",
            Form.Sweetheart => "form_heart",
            _ => "hat_none",
        };
    }

    /// <summary>Los que siguen el contorno de la cabeza no se agrandan: ya se adaptan solos.</summary>
    private static bool Hugs(string hat) => hat is "hat_cat" or "hat_headband" or "hat_chocobo" or "form_band" or "form_bandana";

    private static float HatScale(string hat, Geo g) => Hugs(hat) ? g.HeadRx / 31f : 1.25f * g.HeadRx / 31f;

    /// <summary>Lo que sobresale cada sombrero, para que el pompón asome siempre por encima y la antena no lo cruce.</summary>
    private static float HatRise(string hat) => hat switch
    {
        "hat_party" => 24,
        "npc_turban" => 17,
        "npc_captain" => 12,
        "hat_wizard" or "form_mage" => 28,
        "hat_witch" => 22,
        "hat_tophat" => 20,
        "hat_chef" => 23,
        "hat_jester" => 21,
        "hat_bunny" => 12,
        "hat_antennae" => 10,
        "hat_diver" or "hat_dodo" => 19,
        "hat_sleuth" => 15,
        "hat_curator" => 14,
        "hat_graduation" => 14,
        "hat_viking" or "hat_miner" or "hat_mushroom" or "hat_acorn" or "hat_explorer" => 14,
        "hat_beanie" or "hat_santa" or "hat_nightcap" => 13,
        "hat_straw" or "hat_gardener" or "form_gardener" or "hat_bucket" or "hat_feather" or "hat_cowboy" => 14,
        "hat_pirate" => 14,
        "hat_beret" or "form_bard" or "hat_cap" or "form_courier" => 9,
        _ => 0,
    };

    /// <summary>La barba del marinero: mechones blancos que siguen la mandíbula, bigote y pipa. Origen, lo alto de la cabeza.</summary>
    private static void SailorBeard(Vg v, uint line, float time)
    {
        var hair = Vg.Col(250, 250, 252);
        var shade = Vg.Col(206, 214, 230);
        var sway = MathF.Sin(time * 1.5f) * 0.5f;
        Span<Vector2> root = stackalloc Vector2[] { new(-20.4f, 21), new(-18.6f, 27), new(-14.4f, 32), new(-8.4f, 35), new(0, 36), new(8.4f, 35), new(14.4f, 32), new(18.6f, 27), new(20.4f, 21) };
        foreach (var pass in new[] { 0, 1 })
        {
            for (var i = 0; i < root.Length; i++)
            {
                var u = (i - 4) / 4f;
                var tip = root[i] + new Vector2((u * 6.4f) + (sway * (1 - MathF.Abs(u))), 9.6f - (MathF.Abs(u) * 6.4f));
                var mid = root[i] - new Vector2(u * 2, 4);
                Feather(v, mid, tip, pass == 0 ? 6.6f : 5.4f, pass == 0 ? shade : hair, line, pass == 0 ? 1.6f : 0.7f);
            }
        }

        // El bigote, por debajo de la nariz.
        foreach (var s in new[] { -1, 1 })
        {
            Feather(v, new Vector2(s * 1.4f, 27.6f), new Vector2(s * 13.6f, 31 + (MathF.Sin((time * 1.5f) + s) * 0.4f)), 4.8f, hair, line, 1.1f);
            v.Curve(s * 3, 27.6f, s * 8, 27.4f, s * 11.6f, 30, shade, 0.8f);
        }

        // La pipa, con su humo.
        var wood = Vg.Col(150, 88, 56);
        v.Stroke(6, 31.6f, 13, 35, 18.6f, 33.4f, line, 3.8f, 0.7f);
        v.Stroke(6, 31.6f, 13, 35, 18.6f, 33.4f, Vg.Col(60, 46, 50), 2.2f, 0.7f);
        Craft.Round(v, 16.4f, 26.4f, 23.4f, 35, 2.2f, wood, line, 1.2f);
        v.Ellipse(19.9f, 26.4f, 3.5f, 1.3f, Vg.Col(255, 150, 70), line, 0.9f);
        v.Line(18, 28.6f, 18, 32.6f, Vg.Lighten(wood, 0.4f), 1);
        for (var i = 0; i < 4; i++)
        {
            var f = ((time * 0.28f) + (i * 0.25f)) % 1;
            v.Circle(20 + (MathF.Sin((f * 6) + i) * 3.4f), 24 - (f * 24), 1.6f + (f * 3.4f), Vg.Col(255, 255, 255, (int)(150 * MathF.Sin(f * MathF.PI))));
        }
    }

    /// <summary>Copa redonda, con la base curvada hacia delante.</summary>
    internal static void Dome(Vg v, float rx, float y0, float h, uint col, uint line, float lean = 0, float square = 1)
    {
        const int n = 15;
        Span<Vector2> pts = stackalloc Vector2[n + 7];
        for (var i = 0; i < n; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.PI + (i * MathF.PI / (n - 1)));
            var (cx, cy) = (MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), square), MathF.Pow(MathF.Abs(sin), square));
            pts[i] = new Vector2((cx * rx) + (lean * cy), y0 - (cy * h));
        }

        for (var i = 0; i < 7; i++)
        {
            var u = 1 - ((i + 1) / 4f);
            pts[n + i] = new Vector2(u * rx, y0 + (2.6f * (1 - (u * u))));
        }

        Solid(v, new Vector2(lean * 0.4f, y0 - (h * 0.4f)), pts, col, Vg.Darken(col, 0.2f), line, 1.5f, 0.9f, -0.6f, -0.7f);
        v.Ellipse((-rx * 0.4f) + (lean * 0.6f), y0 - (h * 0.68f), rx * 0.24f, h * 0.12f, Vg.WithAlpha(White, 0.35f));
    }

    /// <summary>Ala del sombrero, con su sombra hacia la copa.</summary>
    internal static void Brim(Vg v, float y, float rx, float ry, uint col, uint line)
    {
        v.Ellipse(0, y, rx, ry, Vg.Darken(col, 0.2f), line, 1.5f);
        v.Ellipse(-0.5f, y - 0.6f, rx - 1.6f, ry - 1.3f, col);
        v.Ellipse(0, y - (ry * 0.22f), rx * 0.62f, ry * 0.62f, Vg.Darken(col, 0.24f));
    }

    /// <summary>Cinta curvada alrededor de la copa.</summary>
    internal static void Hoop(Vg v, float y, float r0, float r1, float h, uint col, uint line, float bulge = 2.6f)
    {
        const int n = 9;
        Span<Vector2> pts = stackalloc Vector2[n * 2];
        for (var i = 0; i < n; i++)
        {
            var u = -1 + (2f * i / (n - 1));
            pts[i] = new Vector2(u * r1, y - h + (bulge * (1 - (u * u))));
            pts[(n * 2) - 1 - i] = new Vector2(u * r0, y + (bulge * (1 - (u * u))));
        }

        Solid(v, new Vector2(0, y - (h / 2) + (bulge * 0.7f)), pts, col, Vg.Darken(col, 0.2f), line, 1.1f, 0.93f, -0.3f, -0.4f);
    }

    /// <summary>Diadema que sigue la cabeza.</summary>
    internal static void HeadArc(Vg v, Geo g, float open, float inset, uint col, uint line, float thick)
    {
        var (rx, ry) = (g.HeadRx - inset, g.HeadRy - inset);
        v.Arc(0, g.HeadY, rx, ry, MathF.PI + open, MathF.Tau - open, line, thick + 2.2f);
        v.Arc(0, g.HeadY, rx, ry, MathF.PI + open + 0.03f, MathF.Tau - open - 0.03f, Vg.Darken(col, 0.18f), thick);
        v.Arc(0, g.HeadY - 0.5f, rx, ry, MathF.PI + open + 0.03f, MathF.Tau - open - 0.03f, col, thick * 0.62f);
    }

    /// <summary>Trenzado de paja.</summary>
    internal static void Weave(Vg v, float rx, float y0, float h, uint col)
    {
        for (var i = 1; i < 4; i++)
        {
            var k = i / 4f;
            v.Arc(0, y0 - (h * k), rx * MathF.Sqrt(1 - (k * k)) * 0.92f, 2.2f, 0.25f, MathF.PI - 0.25f, col, 0.8f);
        }

        for (var i = -2; i <= 2; i++)
            v.Curve(i * rx * 0.36f, y0 + 1, i * rx * 0.34f, y0 - (h * 0.6f), i * rx * 0.14f, y0 - (h * 0.94f), col, 0.7f);
    }

    /// <summary>Cascabel.</summary>
    internal static void Jingle(Vg v, float x, float y, float r, uint line)
    {
        if (Vg.Fine)
        {
            v.Circle(x, y - (r * 1.02f), r * 0.34f, 0, line, r * 0.46f);
            v.Circle(x, y - (r * 1.02f), r * 0.34f, 0, Gold, r * 0.2f);
            v.Circle(x, y, r, Vg.Col(246, 184, 58), line, 1.1f);
            v.Soft(x, y + (r * 0.62f), r * 0.7f, r * 0.34f, Vg.Col(150, 78, 24), 0.55f);
            v.Stroke(x - (r * 0.95f), y - (r * 0.06f), x, y + (r * 0.36f), x + (r * 0.95f), y - (r * 0.06f), Vg.Col(120, 64, 30), r * 0.24f, 0.7f);
            v.Stroke(x - (r * 0.92f), y + (r * 0.12f), x, y + (r * 0.54f), x + (r * 0.92f), y + (r * 0.12f), Vg.Col(255, 230, 146), r * 0.13f, 0.6f);
            v.Circle(x, y + (r * 0.52f), r * 0.2f, Vg.Col(70, 34, 30));
            v.Line(x, y + (r * 0.55f), x, y + (r * 0.92f), Vg.Col(70, 34, 30), r * 0.15f);
            v.Soft(x - (r * 0.36f), y - (r * 0.46f), r * 0.38f, r * 0.26f, Vg.Col(255, 255, 240), 1, 0.3f);
            return;
        }

        v.Circle(x, y, r, GoldDark, line, 1.1f);
        v.Circle(x - (r * 0.12f), y - (r * 0.16f), r * 0.78f, Gold);
        v.Ellipse(x - (r * 0.3f), y - (r * 0.38f), r * 0.28f, r * 0.2f, Vg.Col(255, 250, 220));
        v.Line(x - (r * 0.55f), y + (r * 0.34f), x + (r * 0.55f), y + (r * 0.34f), line, 0.9f);
        v.Circle(x, y + (r * 0.36f), r * 0.2f, line);
    }

    /// <summary>Pluma de sombrero, con las barbas marcadas.</summary>
    internal static void Plume(Vg v, Vector2 from, Vector2 to, float bend, float width, uint col, uint line)
    {
        var d = to - from;
        var n = Vector2.Normalize(new Vector2(-d.Y, d.X));
        var mid = ((from + to) / 2) + (n * bend);
        Horn(v, from - (n * 0.6f), mid - (n * width), to, mid + (n * width), from + (n * 0.6f), col, line, 1.1f);
        v.Curve(from.X, from.Y, mid.X, mid.Y, to.X, to.Y, Vg.Lighten(col, 0.55f), 0.9f);
        for (var i = 2; i < 6; i++)
        {
            var p = Quad(from, mid, to, i / 7f);
            var q = Quad(from, mid, to, (i + 1.2f) / 7f);
            v.Line(p.X, p.Y, q.X + (n.X * width * 0.42f), q.Y + (n.Y * width * 0.42f), Vg.Darken(col, 0.25f), 0.7f);
            v.Line(p.X, p.Y, q.X - (n.X * width * 0.42f), q.Y - (n.Y * width * 0.42f), Vg.Darken(col, 0.25f), 0.7f);
        }
    }

    private static void DrawHat(Vg vg, MogLook look, Geo g, uint line, float time)
    {
        var hat = HatOf(look);
        if (hat == "hat_none")
            return;
        if (Hugs(hat))
        {
            DrawBand(vg, hat, g, line, time);
            return;
        }

        // El sombrero crece con la cabeza; se apoya un poco por debajo de la coronilla.
        var k = HatScale(hat, g);
        var v = vg.At(new Vector2(0, g.HeadY - g.HeadRy + 5 - (2 * k)), 0, k);
        switch (hat)
        {
            case "hat_party":
            {
                var col = Vg.Col(94, 174, 246);
                Horn(v, new Vector2(-12, 3), new Vector2(-5, -10), new Vector2(0, -24), new Vector2(5, -10), new Vector2(12, 3), Vg.Darken(col, 0.18f), line, 1.5f);
                Horn(v, new Vector2(-10.6f, 2.4f), new Vector2(-5, -9), new Vector2(-0.4f, -21.4f), new Vector2(3, -9), new Vector2(8, 3), col);
                for (var i = 0; i < 3; i++)
                {
                    var (y, w) = (-1.4f - (i * 6.6f), 9.4f - (i * 2.9f));
                    v.Curve(-w, y, 0, y + 3.4f, w, y - 1.6f, i % 2 == 0 ? Vg.Col(255, 222, 92) : Vg.Col(255, 130, 170), 2.4f);
                }

                foreach (var (x, y) in new[] { (-5f, -3.6f), (3.6f, -4.6f), (-1.6f, -11f), (2.2f, -14f) })
                    v.Circle(x, y, 0.9f, White);
                for (var i = -4; i <= 4; i++)
                    v.Circle(i * 2.9f, 3.6f + (1.4f * (1 - (i * i / 16f))), 2, i % 2 == 0 ? Vg.Col(255, 130, 170) : Vg.Col(255, 222, 92), line, 0.8f);
                break;
            }

            case "npc_captain":
            {
                // Gorra de capitán, con su ancla y sus galones, y la barba blanca que le da el nombre.
                var navy = Vg.Col(38, 62, 104);
                var white = Vg.Col(252, 250, 244);
                SailorBeard(v, line, time);
                Solid(v, new Vector2(0, -8), new Vector2[] { new(-17, 0), new(-23, -8), new(-19, -15.4f), new(-8, -18.6f), new(5, -18), new(18, -14.4f), new(23, -7.4f), new(17, 0), new(0, 3) }, white, Vg.Col(208, 214, 226), line, 1.5f, 0.92f, -0.6f, -0.7f);
                v.Curve(-18, -12, -6, -8.6f, 14, -12.4f, Vg.Col(196, 204, 220), 1.1f);
                v.Curve(-14, -14.6f, -5, -17, 4, -16.4f, Snow, 1.6f);
                Hoop(v, 3.4f, 17.4f, 18, 7.4f, navy, line);
                foreach (var y in new[] { -3f, 1.6f })
                    v.Curve(-17.4f, y, 0, y + 5.2f, 17.4f, y, Vg.Darken(Gold, 0.06f), 1.1f);

                // Visera de charol.
                Solid(v, new Vector2(0, 7.6f), new Vector2[] { new(-15.4f, 3.6f), new(0, 6.4f), new(15.4f, 3.6f), new(14, 8.6f), new(7, 11), new(0, 11.8f), new(-7, 11), new(-14, 8.6f) }, Vg.Col(48, 46, 62), Vg.Col(30, 28, 42), line, 1.4f, 0.92f);
                v.Curve(-11, 7.6f, -4, 9.6f, 3, 9.4f, Vg.Col(170, 176, 206), 1.3f);

                // El escudo: un ancla entre laureles.
                v.Circle(0, -0.6f, 5, Gold, line, 1.1f);
                v.Line(0, -3.4f, 0, 2.2f, navy, 1.3f);
                v.Line(-1.8f, -2, 1.8f, -2, navy, 1.1f);
                v.Arc(0, -0.4f, 2.8f, 2.8f, 0.3f, MathF.PI - 0.3f, navy, 1.3f);
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                        v.Ellipse(s * (6.6f + (i * 1.3f)), 1.4f - (i * 2.2f), 1.7f, 1, Gold, line, 0.5f);
                }

                break;
            }

            case "npc_turban":
            {
                // Turbante de feria: la tela da varias vueltas y se cierra con un broche y una pluma.
                var col = Vg.Col(206, 62, 78);
                var low = Vg.Col(250, 236, 208);
                Plume(v, new Vector2(3, -6), new Vector2(17 + (MathF.Sin(time * 1.6f) * 1.2f), -27), -6, 4.6f, Vg.Col(96, 186, 190), line);
                Dome(v, 17.4f, 3, 19, col, line);
                for (var i = 0; i < 4; i++)
                {
                    var u = i / 3f;
                    v.Curve(-16.6f + (i * 4.4f), 1 - (i * 5), -4 + (i * 4), -13 - (u * 5), 13.6f - (u * 7), -8 - (u * 6.6f), Vg.Darken(col, 0.32f), 1.1f);
                    v.Curve(-15.6f + (i * 4.4f), -0.4f - (i * 5), -4 + (i * 4), -14.6f - (u * 5), 12.6f - (u * 7), -9.6f - (u * 6.6f), Vg.WithAlpha(Vg.Lighten(col, 0.4f), 0.7f), 0.9f);
                }

                // La vuelta de abajo, trenzada en dos tonos.
                for (var i = -4; i <= 4; i++)
                {
                    var y = 3.6f + (2 * (1 - (i * i / 16f)));
                    var p = v.At(new Vector2(i * 4.5f, y), i * 0.06f);
                    p.Fan(Vector2.Zero, new Vector2[] { new(-3.4f, -2.6f), new(0.6f, -4.2f), new(3.8f, -2.8f), new(3.4f, 1.8f), new(-0.4f, 3.4f), new(-3.8f, 2.2f) }, i % 2 == 0 ? low : Vg.Lighten(col, 0.12f), line, 1);
                    p.Curve(-2, 1.4f, 0.4f, 0.6f, 2.4f, -1.6f, Vg.WithAlpha(Vg.Darken(i % 2 == 0 ? low : col, 0.35f), 0.8f), 0.8f);
                }

                v.Circle(0, 1.4f, 4.4f, Gold, line, 1.1f);
                v.Circle(0, 1.4f, 2.8f, Vg.Col(84, 196, 206), Vg.Darken(Gold, 0.3f), 0.7f);
                v.Ellipse(-0.9f, 0.4f, 1, 0.7f, Vg.Col(255, 255, 255, 230));
                break;
            }

            case "hat_santa":
            {
                var red = Vg.Col(218, 48, 58);
                var bob = MathF.Sin(time * 2) * 0.9f;
                Horn(v, new Vector2(-17, 3), new Vector2(-14, -16), new Vector2(21, -5 + bob), new Vector2(16, -7), new Vector2(17, 3), Vg.Darken(red, 0.2f), line, 1.5f);
                Horn(v, new Vector2(-15.4f, 3), new Vector2(-13, -14), new Vector2(18, -5.6f + bob), new Vector2(8, -6), new Vector2(11, 3), red);
                v.Curve(-1, -6.6f, 5, -7, 9, -2, Vg.Darken(red, 0.34f), 1.2f);
                v.Curve(-8, -1, -7, -5, -3, -7, Vg.Lighten(red, 0.3f), 1.4f);
                for (var i = -4; i <= 4; i++)
                    Fuzz(v, i * 4.5f, 3.4f + (1.8f * (1 - (i * i / 16f))), 3.6f, 3.4f, 9, 1.3f, i, Snow, line, 1);
                for (var i = -4; i <= 4; i++)
                    v.Ellipse(i * 4.5f, 3 + (1.8f * (1 - (i * i / 16f))), 3.6f, 2.9f, Snow);
                Fuzz(v, 22, -3 + bob, 3.8f, 3.8f, 11, 1.3f, time * 0.2f, Vg.Col(226, 228, 238), line, 1.1f);
                Fuzz(v, 21.6f, -3.5f + bob, 2.9f, 2.9f, 9, 0.8f, 0, Snow);
                break;
            }

            case "hat_jester":
            {
                // Gorro de bufón: tres puntas de colores, cada una con su cascabel.
                var a = Vg.Col(246, 132, 52);
                var b = Vg.Col(82, 160, 214);
                var jig = MathF.Sin(time * 3) * 1.4f;
                foreach (var side in new[] { -1, 1 })
                {
                    var j = side * jig;
                    var tip = new Vector2(side * 28, -4 + j);
                    Horn(v, new Vector2(side * 17, 3), new Vector2(side * 20, -5), tip, new Vector2(side * 20, -24), new Vector2(side * 3, -9), Vg.Darken(a, 0.16f), line, 1.4f);
                    Horn(v, new Vector2(side * 15, 1), new Vector2(side * 18, -6), new Vector2(side * 26, -5.4f + j), new Vector2(side * 19, -21), new Vector2(side * 5, -9), a);
                    foreach (var (x, y) in new[] { (13f, -7f), (19f, -11f), (14f, -1f) })
                        v.Poly(new Vector2[] { new((side * x) - 1.4f, y), new(side * x, y - 2), new((side * x) + 1.4f, y), new(side * x, y + 2) }, Vg.Col(255, 230, 130));
                    Jingle(v, tip.X, tip.Y + 1.6f, 3.2f, line);
                }

                Horn(v, new Vector2(-12, 3), new Vector2(-9, -12), new Vector2(jig * 0.6f, -21), new Vector2(9, -12), new Vector2(12, 3), Vg.Darken(b, 0.18f), line, 1.4f);
                Horn(v, new Vector2(-10.4f, 3), new Vector2(-8, -11), new Vector2((jig * 0.6f) - 0.4f, -19), new Vector2(6, -10), new Vector2(8, 3), b);
                foreach (var (x, y) in new[] { (-3f, -5f), (3.4f, -8f) })
                    v.Poly(new Vector2[] { new(x - 1.6f, y), new(x, y - 2.4f), new(x + 1.6f, y), new(x, y + 2.4f) }, Vg.Col(190, 226, 250));
                Hoop(v, 4.6f, 18, 18, 5, Vg.Col(255, 228, 100), line);
                for (var i = -2; i <= 2; i++)
                    v.Circle(i * 6.4f, 4.6f - (i * i * 0.5f), 1.1f, i % 2 == 0 ? a : b);
                break;
            }

            case "hat_beret":
            case "form_bard":
            {
                var bard = hat == "form_bard";
                var col = bard ? Vg.Col(80, 152, 90) : Vg.Col(168, 48, 82);
                if (bard)
                    Plume(v, new Vector2(9, -3), new Vector2(29 + MathF.Sin(time * 1.7f), -20), -5, 4.2f, Vg.Col(232, 86, 72), line);
                Horn(v, new Vector2(-18, 0), new Vector2(-24, -12), new Vector2(1, -9.6f), new Vector2(20, -9), new Vector2(17, 1), Vg.Darken(col, 0.2f));
                var pts = new Vector2[] { new(-17, 3), new(-23, -1), new(-21, -6.4f), new(-12, -9.6f), new(1, -9.8f), new(12, -7.6f), new(18, -3), new(17, 3), new(8, 5), new(-8, 5) };
                Solid(v, new Vector2(-2, -2), pts, col, Vg.Darken(col, 0.2f), line, 1.5f, 0.9f, -0.6f, -0.8f);
                v.Curve(-16, -4, -9, -8, 0, -7.6f, Vg.Lighten(col, 0.3f), 1.5f);
                v.Curve(-13, 1, -10, -4, -3, -6, Vg.Darken(col, 0.24f), 0.9f);
                v.Curve(9, 1.6f, 9, -3, 3, -6, Vg.Darken(col, 0.24f), 0.9f);
                Hoop(v, 4.8f, 16, 16.6f, 2.6f, Vg.Darken(col, 0.3f), line, 2.4f);
                v.Line(0, -9.4f, 0.8f, -12.6f, line, 2.6f);
                v.Line(0, -9.4f, 0.8f, -12.2f, col, 1.2f);
                if (bard)
                {
                    v.Circle(9.4f, -1.4f, 2.7f, Gold, line, 1);
                    v.Circle(9, -1.8f, 1.1f, Vg.Col(255, 246, 200));
                }

                break;
            }

            case "hat_flower":
            {
                for (var i = -5; i <= 5; i++)
                {
                    var y = 5 - (6.4f * (1 - (i * i / 25f)));
                    Feather(v, new Vector2(i * 4, y), new Vector2((i * 4) + 5, y + (i % 2 == 0 ? 3.4f : -3.4f)), 1.9f, i % 2 == 0 ? Vg.Col(120, 186, 96) : Vg.Col(92, 158, 82), line, 0.7f);
                }

                foreach (var (x, r, pet, h) in new[] { (-19f, 4f, 0, 0), (19f, 4f, 0, 0), (-10.4f, 4.9f, 1, 1), (10.4f, 4.9f, 1, 1), (0f, 5.8f, 2, 0) })
                    Blossom(v, x, 5 - (6.6f * (1 - (x * x / 400f))), r, pet switch { 0 => Vg.Col(255, 176, 208), 1 => Vg.Col(255, 232, 132), _ => Vg.Col(250, 146, 170) }, h == 0 ? Vg.Col(255, 214, 90) : Vg.Col(240, 146, 60), line, MathF.Sin(time + x) * 0.12f);
                break;
            }

            case "hat_wizard":
            case "form_mage":
            {
                var form = hat == "form_mage";
                var col = form ? Vg.Col(58, 58, 104) : Vg.Col(80, 80, 186);
                Brim(v, 2.4f, 23, 5.6f, col, line);
                Horn(v, new Vector2(-12.6f, 1.6f), new Vector2(-6, -13), new Vector2(3, -28), new Vector2(8, -13), new Vector2(12.6f, 1.6f), Vg.Darken(col, 0.2f), line, 1.5f);
                Horn(v, new Vector2(-11, 1.8f), new Vector2(-6, -11), new Vector2(1.6f, -25), new Vector2(5, -10), new Vector2(8, 2.4f), col);
                v.Curve(-3, -12, 3, -9.6f, 6.4f, -12.6f, Vg.Darken(col, 0.34f), 1.2f);
                v.Curve(-1, -17.4f, 2, -15.6f, 5, -17.8f, Vg.Darken(col, 0.34f), 1.1f);
                Hoop(v, 2.6f, 12.8f, 11.4f, 4.2f, form ? Vg.Col(226, 184, 76) : Vg.Col(124, 214, 230), line);
                if (form)
                {
                    v.Rect(-3, 0, 3, 5.6f, Vg.Col(250, 230, 150), line, 0.9f);
                    v.Rect(-1.4f, 1.6f, 1.4f, 4, Vg.Darken(col, 0.2f));
                    v.Star(-3, -7.6f, 2.4f, Vg.Col(170, 170, 226), 0.3f);
                }
                else
                {
                    v.Circle(0, 3, 2.5f, Vg.Col(255, 226, 104), line, 0.9f);
                    v.Star(-3.4f, -7.4f, 3.4f + (0.4f * MathF.Sin(time * 3)), Vg.Col(255, 230, 112), time * 0.6f);
                    v.Star(3, -14, 2.3f + (0.3f * MathF.Sin((time * 3) + 2)), Vg.Col(255, 230, 112), -time * 0.6f);
                    v.Circle(4.6f, -6.6f, 1.8f, Vg.Col(255, 240, 180));
                    v.Circle(5.4f, -7, 1.5f, col);
                }

                break;
            }

            case "hat_tophat":
            {
                var col = Vg.Col(56, 50, 66);
                Brim(v, 2.6f, 20, 5, col, line);
                Solid(v, new Vector2(0, -8), new Vector2[] { new(-11, 2), new(-12.6f, -18), new(-7, -19.4f), new(0, -20), new(7, -19.4f), new(12.6f, -18), new(11, 2), new(6, 4), new(0, 4.6f), new(-6, 4) }, col, Vg.Darken(col, 0.3f), line, 1.5f, 0.9f);
                v.Ellipse(0, -18, 12.4f, 2.6f, Vg.Lighten(col, 0.12f), line, 1.1f);
                v.Curve(-8.6f, -14, -8.2f, -8, -8, -4, Vg.Lighten(col, 0.36f), 1.9f);
                Hoop(v, 2, 11.2f, 11.5f, 5, Vg.Col(214, 56, 70), line);
                Ribbon(v, 8.4f, 0.4f, 0.42f, Vg.Col(232, 78, 90), line, false);
                break;
            }

            case "hat_beanie":
            {
                // Gorro de lana con canalé, vuelta y pompón.
                var col = Vg.Col(86, 158, 212);
                Dome(v, 18.6f, 4, 16, col, line);
                for (var i = -3; i <= 3; i++)
                    v.Curve(i * 5, 3, i * 4.6f, -7, i * 1.4f, -11.4f, Vg.Darken(col, 0.24f), 1.1f);
                for (var i = -4; i <= 4; i++)
                {
                    v.Line((i * 3.6f) - 1.3f, -3.6f, i * 3.6f, -2, Snow, 1.2f);
                    v.Line((i * 3.6f) + 1.3f, -3.6f, i * 3.6f, -2, Snow, 1.2f);
                }

                Hoop(v, 6, 20, 19.6f, 6.4f, Vg.Col(70, 134, 190), line);
                for (var i = -5; i <= 5; i++)
                    v.Line(i * 3.5f, 1.8f + (2.4f * (1 - (i * i / 30f))), i * 3.5f, 5 + (2.4f * (1 - (i * i / 30f))), Vg.Col(44, 100, 152), 1.1f);
                Fuzz(v, 0, -12.6f, 4.2f, 4.2f, 12, 1.4f, time * 0.2f, Vg.Col(222, 226, 238), line, 1.1f);
                Fuzz(v, -0.4f, -13.1f, 3.2f, 3.2f, 10, 0.9f, 0.4f, Snow);
                break;
            }

            case "hat_cap":
            case "form_courier":
            {
                var courier = hat == "form_courier";
                var col = courier ? Vg.Col(212, 60, 58) : Vg.Col(70, 124, 218);
                Dome(v, 17, 2.6f, 12.6f, col, line);
                v.Curve(0, -10, 1, -4, 1, 4, Vg.Darken(col, 0.26f), 0.9f);
                v.Curve(-1, -10, -9, -7, -10.6f, 3, Vg.Darken(col, 0.26f), 0.9f);
                v.Curve(1, -10, 9, -7, 11.4f, 2, Vg.Darken(col, 0.26f), 0.9f);
                v.Ellipse(0, -10.2f, 2, 1.3f, Vg.Lighten(col, 0.2f), line, 0.9f);

                // Visera.
                var peak = new Vector2[] { new(-13, 4), new(-4, 1.6f), new(6, 1.4f), new(16, 1), new(25, 3.4f), new(23, 7), new(12, 9.4f), new(0, 9), new(-10, 7) };
                Solid(v, new Vector2(5, 5), peak, courier ? Vg.Col(62, 58, 84) : Vg.Lighten(col, 0.1f), Vg.Darken(courier ? Vg.Col(62, 58, 84) : col, 0.24f), line, 1.4f, 0.88f, -0.4f, -0.5f);
                v.Curve(-7, 4.6f, 6, 3.2f, 19, 3.6f, Vg.WithAlpha(White, 0.4f), 1);
                if (courier)
                {
                    foreach (var s in new[] { -1, 1 })
                        Feather(v, new Vector2(0, -3.4f), new Vector2(s * 8, -7), 2.4f, Snow, line, 0.8f);
                    v.Heart(0, -3.6f, 3.4f, line);
                    v.Heart(0, -3.7f, 2.6f, Vg.Col(255, 226, 110));
                }
                else
                {
                    v.Circle(-1, -3.2f, 4, Snow, line, 0.9f);
                    v.Circle(-1, -2.4f, 1.8f, Vg.Col(236, 80, 72));
                    v.Line(-1, -4, -1, -6, line, 0.8f);
                }

                break;
            }

            case "hat_straw":
            case "hat_gardener":
            case "form_gardener":
            {
                var band = hat == "hat_straw" ? Vg.Col(222, 74, 72) : Vg.Col(96, 166, 92);
                var weave = Vg.WithAlpha(Vg.Darken(Straw, 0.28f), 0.85f);
                var rx = hat == "form_gardener" ? 26f : 28f;

                // Ala con el borde un poco deshilachado.
                Fuzz(v, 0, 2.6f, rx - 0.6f, 6.2f, 26, 1.1f, 0, Vg.Darken(Straw, 0.16f), line, 1.4f);
                v.Ellipse(-0.4f, 2, rx - 1.6f, 5.2f, Straw);
                v.Ellipse(0, 1.8f, rx * 0.8f, 3.9f, 0, weave, 0.8f);
                v.Ellipse(0, 1.6f, rx * 0.62f, 3, Vg.Darken(Straw, 0.22f));
                for (var i = 0; i < 14; i++)
                {
                    var (sin, cos) = MathF.SinCos(0.2f + (i * (MathF.PI - 0.4f) / 13));
                    v.Line(cos * rx * 0.66f, 2 + (sin * 3.2f), cos * rx * 0.9f, 2 + (sin * 5), weave, 0.8f);
                }

                Dome(v, 14, 1.6f, 14.6f, Straw, line);
                Weave(v, 14, 1.6f, 14.6f, weave);
                Hoop(v, 2, 14.2f, 13.8f, 4.4f, band, line);
                if (hat == "hat_straw")
                {
                    v.Poly(new Vector2[] { new(12, 0), new(19, 3.6f), new(16.6f, 5.4f), new(17, 8), new(11.6f, 2.6f) }, Vg.Darken(band, 0.14f), line, 0.9f);
                    v.Ellipse(12, 1, 1.9f, 2.1f, band, line, 0.9f);
                    break;
                }

                Feather(v, new Vector2(9.6f, 0), new Vector2(17, -5), 2, Vg.Col(130, 196, 100), line, 0.8f, Vg.Col(76, 140, 66));
                Feather(v, new Vector2(9.6f, 1), new Vector2(17, 5), 2, Vg.Col(110, 178, 88), line, 0.8f, Vg.Col(76, 140, 66));
                Blossom(v, 9.6f, 0, 4.8f, hat == "form_gardener" ? Vg.Col(255, 158, 188) : Vg.Col(255, 250, 244), Vg.Col(255, 216, 92), line, time * 0.25f);
                if (hat == "hat_gardener")
                {
                    Blossom(v, 2.4f, 2.4f, 3.2f, Vg.Col(255, 178, 204), Vg.Col(255, 216, 92), line, -time * 0.25f);
                    var flap = 0.6f + (0.4f * MathF.Sin(time * 9));
                    var (bx, by) = (-15 + (MathF.Sin(time) * 2), -9 + (MathF.Cos(time * 1.3f) * 2));
                    v.Ellipse(bx - (1.6f * flap), by - 1.6f, 1.6f * flap, 2, Vg.Col(220, 240, 255, 220), line, 0.6f);
                    v.Ellipse(bx + (1.6f * flap), by - 1.6f, 1.6f * flap, 2, Vg.Col(220, 240, 255, 220), line, 0.6f);
                    v.Ellipse(bx, by, 2.4f, 1.7f, Vg.Col(255, 210, 70), line, 0.7f);
                    v.Line(bx, by - 1.5f, bx, by + 1.5f, line, 0.8f);
                }

                break;
            }

            case "form_heart":
            {
                HeadArc(vg, g, 0.72f, 1, Vg.Col(244, 134, 174), line, 3.4f);
                var beat = 1 + (MathF.Max(0, MathF.Sin(time * 5)) * 0.12f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Heart(s * 10.4f, -0.6f, 4, line);
                    v.Heart(s * 10.4f, -0.7f, 3.1f, Vg.Col(255, 176, 202));
                }

                v.Heart(0, -4, 8.2f * beat, line);
                v.Heart(0, -4.2f, 7 * beat, Vg.Col(206, 48, 92));
                v.Heart(-0.4f, -4.8f, 5.9f * beat, Vg.Col(244, 84, 126));
                v.Ellipse(-3, -7, 1.7f, 1.2f, Vg.Col(255, 226, 236));
                break;
            }

            case "hat_bunny":
            {
                var fur = Vg.Col(252, 251, 253);
                foreach (var side in new[] { -1, 1 })
                {
                    var twitch = MathF.Max(0, MathF.Sin((time * 1.3f) + side)) * 1.6f;
                    var tip = new Vector2(side * (12 + twitch), -27);
                    Horn(v, new Vector2(side * 3.4f, 1), new Vector2(side * 1, -26), tip, new Vector2(side * 21, -22), new Vector2(side * 12.4f, 3), Vg.Col(222, 222, 234), line, 1.4f);
                    Horn(v, new Vector2(side * 4.4f, 1), new Vector2(side * 2.4f, -24), tip + new Vector2(0, 1.6f), new Vector2(side * 18, -20), new Vector2(side * 11, 2), fur);
                    Horn(v, new Vector2(side * 6, 0), new Vector2(side * 4.6f, -19), tip + new Vector2(-side * 0.6f, 6), new Vector2(side * 15.4f, -16), new Vector2(side * 9.6f, 1), Vg.Col(250, 184, 204));
                }

                HeadArc(vg, g, 0.66f, 1, fur, line, 4);
                Ribbon(v, 14, 1, 0.5f, Vg.Col(250, 130, 170), line, false);
                break;
            }

            case "hat_pirate":
            {
                // Tricornio con ribete dorado, pluma y calavera.
                var col = Vg.Col(56, 50, 62);
                Plume(v, new Vector2(15, -4), new Vector2(28 + MathF.Sin(time * 1.6f), -19), -4, 4, Vg.Col(222, 70, 70), line);
                Dome(v, 15, -1, 12, Vg.Darken(col, 0.2f), line);
                var pts = new Vector2[] { new(-28, 2), new(-21, -7), new(-10, -11.6f), new(0, -13), new(10, -11.6f), new(21, -7), new(28, 2), new(15, 4.6f), new(0, 6), new(-15, 4.6f) };
                Solid(v, new Vector2(0, -2), pts, col, Vg.Darken(col, 0.3f), line, 1.5f, 0.92f);
                v.Outline(new Vector2[] { new(-26, 1), new(-20, -5.6f), new(-10, -9.8f), new(0, -11.2f), new(10, -9.8f), new(20, -5.6f), new(26, 1) }, Gold, 1.6f, false);
                v.Curve(-22, 2.4f, 0, 7, 22, 2.4f, Gold, 1.2f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(s * -5.6f, -2.4f, s * 5.6f, 2.6f, line, 3);
                    v.Line(s * -5.4f, -2.2f, s * 5.4f, 2.4f, Snow, 1.7f);
                    v.Circle(s * 5.8f, 2.6f, 1.3f, Snow);
                    v.Circle(s * -5.8f, -2.6f, 1.3f, Snow);
                }

                v.Circle(0, -3.6f, 4.4f, Snow, line, 1);
                v.Rect(-2.2f, -0.6f, 2.2f, 1.8f, Snow, line, 0.8f);
                foreach (var s in new[] { -1, 1 })
                    v.Ellipse(s * 1.6f, -3.6f, 1.2f, 1.4f, col);
                v.Line(0, 0, 0, 1.6f, line, 0.7f);
                break;
            }

            case "hat_nightcap":
            {
                var col = Vg.Col(118, 140, 222);
                var bob = MathF.Sin(time * 1.4f) * 1.2f;
                Horn(v, new Vector2(-17, 3), new Vector2(-14, -23), new Vector2(26, 5 + bob), new Vector2(18, -4), new Vector2(17, 3), Vg.Darken(col, 0.18f), line, 1.5f);
                Horn(v, new Vector2(-15.4f, 3), new Vector2(-13, -21), new Vector2(22, 2.6f + bob), new Vector2(11, -4), new Vector2(12, 3), col);
                foreach (var (x, y, r) in new[] { (-8f, -3f, 2.4f), (1f, -5.6f, 1.8f), (9.4f, -3.4f, 1.6f), (-2.6f, 0.4f, 1.4f) })
                    v.Star(x, y, r, Vg.Col(255, 242, 160), x);
                Hoop(v, 5.4f, 18.6f, 18.4f, 5, Vg.Col(240, 242, 252), line);
                for (var i = -4; i <= 4; i++)
                    v.Line(i * 4, 3 - (i * i * 0.14f), i * 4, 6 - (i * i * 0.14f), Vg.Col(196, 204, 232), 0.9f);

                // Luna colgando de la punta.
                v.Circle(27, 8.4f + bob, 4.4f, Vg.Col(255, 240, 150), line, 1.1f);
                v.Circle(28.6f, 7.4f + bob, 3.4f, Vg.Col(236, 206, 100));
                v.Circle(28.9f, 7 + bob, 3, Vg.Col(255, 250, 214, 120));
                break;
            }

            case "hat_halo":
            {
                var glow = 0.6f + (0.4f * MathF.Sin(time * 2));
                var y = -13 + (MathF.Sin(time * 1.6f) * 0.8f);
                v.Ellipse(0, y, 16, 5.4f, 0, Vg.Col(255, 236, 150, (int)(50 + (60 * glow))), 8);
                v.Ellipse(0, y, 13.6f, 4.2f, 0, Vg.Col(206, 150, 50), 4.4f);
                v.Ellipse(0, y, 13.6f, 4.2f, 0, Vg.Col(255, 222, 104), 2.8f);
                v.Arc(0, y, 13.6f, 4.2f, 2.4f, 3.8f, Vg.Col(255, 252, 226), 1.5f);
                for (var i = 0; i < 3; i++)
                {
                    var (sin, cos) = MathF.SinCos((time * 0.7f) + (i * MathF.Tau / 3));
                    v.Star(cos * 15, y + (sin * 5), 1.4f + glow, Vg.Col(255, 250, 220), time);
                }

                break;
            }

            case "hat_witch":
            {
                var col = Vg.Col(100, 60, 146);
                var bob = MathF.Sin(time * 1.6f) * 0.7f;
                Brim(v, 2.6f, 27, 6.2f, col, line);
                Horn(v, new Vector2(-12.6f, 1.6f), new Vector2(-8, -20), new Vector2(17, -22 + bob), new Vector2(8, -12), new Vector2(12.6f, 1.6f), Vg.Darken(col, 0.2f), line, 1.5f);
                Horn(v, new Vector2(-11, 1.6f), new Vector2(-7, -18), new Vector2(14, -20.4f + bob), new Vector2(3, -11), new Vector2(7, 2), col);
                v.Curve(-5, -9, 1, -7, 6.4f, -9.6f, Vg.Darken(col, 0.34f), 1.2f);
                v.Curve(0, -14, 3, -12, 7.6f, -14, Vg.Darken(col, 0.34f), 1.1f);
                Hoop(v, 2.6f, 12.8f, 11.8f, 5, Vg.Col(246, 158, 60), line);
                v.Rect(-3.8f, -1, 3.8f, 6, Gold, line, 1);
                v.Rect(-1.9f, 0.8f, 1.9f, 4.2f, Vg.Darken(col, 0.3f));

                // Arañita que cuelga del ala.
                var drop = 5 + (MathF.Sin(time * 1.1f) * 2.4f);
                v.Line(-21, 5, -21, 5 + drop, Vg.Col(220, 210, 236), 0.7f);
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                        v.Curve(-21, 6 + drop, -21 + (s * 3), 3.8f + drop + (i * 1.2f), -21 + (s * 3.4f), 7 + drop + (i * 1.2f), line, 0.7f);
                }

                v.Circle(-21, 6.6f + drop, 1.9f, Vg.Col(70, 54, 86), line, 0.7f);
                v.Circle(-21.6f, 6.4f + drop, 0.5f, White);
                v.Circle(-20.4f, 6.4f + drop, 0.5f, White);
                break;
            }

            case "hat_crown":
            {
                var pts = new Vector2[] { new(-14.6f, 3), new(-17, -8.6f), new(-10, -3), new(-8.6f, -11), new(-3.4f, -4.4f), new(0, -14), new(3.4f, -4.4f), new(8.6f, -11), new(10, -3), new(17, -8.6f), new(14.6f, 3), new(7.4f, 5), new(0, 5.8f), new(-7.4f, 5) };
                Horn(v, new Vector2(-13, 2), new Vector2(-12, -8), new Vector2(0, -8), new Vector2(12, -8), new Vector2(13, 2), Vg.Col(196, 40, 66), line, 1);
                Solid(v, new Vector2(0, 1), pts, Gold, Vg.Darken(Gold, 0.2f), line, 1.4f, 0.88f, -0.3f, -0.2f);
                foreach (var (x, y) in new[] { (-17f, -9f), (-8.6f, -11.6f), (0f, -14.8f), (8.6f, -11.6f), (17f, -9f) })
                {
                    v.Circle(x, y, 1.9f, Snow, line, 0.9f);
                    v.Circle(x - 0.5f, y - 0.5f, 0.6f, White);
                }

                Hoop(v, 3.4f, 14.8f, 15.4f, 4.6f, Vg.Col(255, 226, 130), line);
                foreach (var (x, col, r) in new[] { (0f, Vg.Col(232, 52, 84), 2.5f), (-7.6f, Vg.Col(84, 166, 250), 1.8f), (7.6f, Vg.Col(84, 206, 130), 1.8f), (-12.4f, Vg.Col(250, 160, 70), 1.1f), (12.4f, Vg.Col(250, 160, 70), 1.1f) })
                {
                    var y = 3.5f - (x * x * 0.011f);
                    v.Ellipse(x, y, r, r * 1.05f, Vg.Darken(col, 0.24f), line, 0.8f);
                    v.Circle(x - (r * 0.2f), y - (r * 0.24f), r * 0.62f, col);
                    v.Circle(x - (r * 0.34f), y - (r * 0.42f), r * 0.24f, White);
                }

                v.Star(-12 + (((time * 5) % 30) * 0.9f), -2, MathF.Max(0, 2.4f * MathF.Sin((time * 5 % 30) / 30 * MathF.PI)), White, time);
                break;
            }

            case "hat_sprout":
            {
                var sway = MathF.Sin(time * 2) * 1.5f;
                v.Ellipse(3, 3, 6, 2.4f, Vg.Col(140, 100, 66), line, 1);
                v.Curve(3, 2.6f, 2, -6, 4 + sway, -11, line, 4);
                v.Curve(3, 2.6f, 2, -6, 4 + sway, -11, Vg.Col(110, 178, 84), 2.2f);
                Leaf(v.At(new Vector2(4 + sway, -11), 0, 0.5f), new Vector2(-24, -9), 10, Vg.Col(138, 206, 98), line);
                Leaf(v.At(new Vector2(4 + sway, -11), 0, 0.5f), new Vector2(26, -12), 11, Vg.Col(116, 190, 88), line);
                v.Circle(10.6f + sway, -15.4f, 1.1f, Vg.Col(226, 250, 255));
                break;
            }

            case "hat_mushroom":
            {
                var col = Vg.Col(228, 70, 70);
                v.Ellipse(0, 4, 19, 5, Vg.Col(222, 206, 180), line, 1.3f);
                v.Ellipse(0, 3.4f, 17.4f, 3.8f, Vg.Col(250, 240, 220));
                for (var i = -5; i <= 5; i++)
                    v.Line(i * 1.4f, 0.6f, i * 3.1f, 6.4f - (i * i * 0.09f), Vg.Col(206, 186, 156), 0.8f);
                Dome(v, 24, 0.6f, 15.4f, col, line);
                foreach (var (x, y, rx, ry) in new[] { (-10f, -7.4f, 3.8f, 3.2f), (3f, -10.6f, 4.4f, 3f), (13.6f, -4f, 3.2f, 3f), (-18.4f, -0.4f, 2.2f, 2.2f), (-1f, -1.4f, 3f, 2.4f), (20.6f, 0f, 1.4f, 1.8f) })
                {
                    v.Ellipse(x + 0.4f, y + 0.5f, rx, ry, Vg.Darken(col, 0.24f));
                    v.Ellipse(x, y, rx, ry, Snow);
                }

                break;
            }

            case "hat_viking":
            {
                // Casco vikingo de metal con cuernos.
                var metal = Vg.Col(180, 186, 200);
                foreach (var s in new[] { -1, 1 })
                {
                    Horn(v, new Vector2(s * 12, -6), new Vector2(s * 25, -7), new Vector2(s * 25, -24), new Vector2(s * 37, -3), new Vector2(s * 14, 4.6f), Vg.Col(222, 202, 164), line, 1.5f);
                    Horn(v, new Vector2(s * 13, -4.6f), new Vector2(s * 25.6f, -5.4f), new Vector2(s * 25.6f, -20.6f), new Vector2(s * 33, -3.4f), new Vector2(s * 15, 2.4f), Vg.Col(252, 243, 220));
                    foreach (var t in new[] { 0.3f, 0.46f, 0.62f })
                    {
                        var a = Quad(new Vector2(s * 12, -6), new Vector2(s * 25, -7), new Vector2(s * 25, -24), t);
                        var b = Quad(new Vector2(s * 14, 4.6f), new Vector2(s * 37, -3), new Vector2(s * 25, -24), t);
                        var m = Vector2.Lerp(a, b, 0.5f) + new Vector2(s * -1, 1.4f);
                        v.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, Vg.Col(190, 164, 122), 1);
                    }

                    v.Ellipse(s * 15.4f, 0, 2.6f, 4.6f, Gold, line, 1);
                }

                Dome(v, 18, 3.4f, 16.4f, metal, line);
                v.Poly(new Vector2[] { new(-2.4f, -12.6f), new(2.4f, -12.6f), new(3, 5), new(-3, 5) }, Vg.Col(206, 160, 80), line, 1);
                foreach (var y in new[] { -9.6f, -5.4f })
                    v.Circle(0, y, 1, Vg.Col(255, 236, 170), line, 0.6f);
                v.Curve(-11, 1, -10, -7, -5.4f, -10.6f, Vg.WithAlpha(White, 0.6f), 1.8f);
                Hoop(v, 6, 19, 18.8f, 5.4f, Vg.Col(214, 168, 86), line);
                for (var i = -3; i <= 3; i++)
                    v.Circle(i * 5.4f, 5.4f - (i * i * 0.24f), 1.2f, Vg.Col(255, 240, 190), line, 0.7f);
                break;
            }

            case "hat_bow":
                Ribbon(v, 5, -2.4f, 1.55f, Vg.Col(250, 134, 180), line);
                foreach (var (x, y) in new[] { (-5f, -7f), (-6f, 0f), (15f, -7f), (16f, 0f), (-1f, -3f), (11f, -3f) })
                    v.Circle(x, y, 1, Vg.Col(255, 230, 240));
                break;

            case "hat_cowboy":
            {
                var col = Vg.Col(170, 116, 72);
                Horn(v, new Vector2(-14, 0), new Vector2(-24, 2), new Vector2(-31, -7), new Vector2(-24, 10), new Vector2(0, 8), Vg.Darken(col, 0.2f), line, 1.4f);
                Horn(v, new Vector2(14, 0), new Vector2(24, 2), new Vector2(31, -7), new Vector2(24, 10), new Vector2(0, 8), Vg.Darken(col, 0.2f), line, 1.4f);
                v.Curve(-27, -2.4f, 0, 11, 27, -2.4f, line, 6.4f);
                v.Curve(-27, -2.6f, 0, 10.6f, 27, -2.6f, col, 4);
                var pts = new Vector2[] { new(-13.4f, 2), new(-12.6f, -8), new(-8.6f, -13.6f), new(-3.4f, -13.4f), new(0, -10.4f), new(3.4f, -13.4f), new(8.6f, -13.6f), new(12.6f, -8), new(13.4f, 2), new(6, 4.6f), new(0, 5.2f), new(-6, 4.6f) };
                Solid(v, new Vector2(0, -3), pts, col, Vg.Darken(col, 0.2f), line, 1.5f, 0.9f);
                v.Curve(-1, -9.6f, -0.4f, -5, -4, -2.6f, Vg.Darken(col, 0.3f), 1.1f);
                v.Curve(-9, -9.6f, -9.6f, -6, -9.6f, -3, Vg.Lighten(col, 0.28f), 1.5f);
                Hoop(v, 2.8f, 13.6f, 13.2f, 4.4f, Vg.Col(98, 64, 40), line);
                v.Star(0, 2.6f, 4, line);
                v.Star(0, 2.6f, 3.1f, Gold);
                break;
            }

            case "hat_miner":
            {
                var col = Vg.Col(250, 200, 62);
                Brim(v, 3, 24.6f, 5.8f, col, line);
                Dome(v, 17.6f, 2.4f, 15.6f, col, line);
                v.Curve(0, -13, 1, -5, 0, 4.6f, Vg.Darken(col, 0.26f), 2.6f);
                v.Curve(-0.8f, -12.6f, 0, -5, -0.8f, 4, Vg.Lighten(col, 0.3f), 1);
                foreach (var (x, y) in new[] { (-11f, -1f), (11.6f, -2.4f), (9.4f, 1.6f) })
                    v.Curve(x - 1.6f, y - 1, x, y + 0.6f, x + 1.4f, y - 0.4f, Vg.Darken(col, 0.3f), 0.9f);

                // Linterna encendida.
                var shine = 0.7f + (0.3f * MathF.Sin(time * 3));
                v.Circle(0, -2.4f, 13, Vg.Col(255, 246, 170, (int)(34 * shine)));
                v.Circle(0, -2.4f, 9, Vg.Col(255, 246, 170, (int)(56 * shine)));
                v.Circle(0, -2.4f, 5.4f, Vg.Col(120, 124, 140), line, 1.2f);
                v.Circle(0, -2.4f, 4, Vg.Col(255, 244, 176));
                v.Circle(-0.8f, -3.2f, 2.2f, White);
                break;
            }

            case "hat_horns":
            {
                var col = Vg.Col(206, 70, 48);
                foreach (var s in new[] { -1, 1 })
                {
                    Horn(v, new Vector2(s * 7, 1), new Vector2(s * 11, -9), new Vector2(s * 23, -19), new Vector2(s * 24, -4), new Vector2(s * 16, 5), Vg.Darken(col, 0.2f), line, 1.5f);
                    Horn(v, new Vector2(s * 8.4f, 1), new Vector2(s * 12, -8), new Vector2(s * 22, -16.4f), new Vector2(s * 20, -4), new Vector2(s * 13.6f, 3.6f), col);
                    Horn(v, new Vector2(s * 18, -12.4f), new Vector2(s * 20, -15), new Vector2(s * 23, -19), new Vector2(s * 23.4f, -14), new Vector2(s * 21.4f, -9.4f), Vg.Col(255, 206, 96));
                    for (var i = 0; i < 3; i++)
                        v.Curve(s * (9.6f + (i * 2.6f)), -2.4f - (i * 3), s * (13.6f + (i * 2.4f)), -0.6f - (i * 2.8f), s * (16.6f + (i * 2)), 1.4f - (i * 3.2f), Vg.Darken(col, 0.36f), 1);
                    var f = ((time * 0.9f) + (s * 0.25f) + 1) % 1;
                    v.Circle(s * 23, -20 - (f * 7), 1.4f * (1 - f), Vg.Col(255, 170, 70, (int)(230 * (1 - f))));
                }

                var pulse = 0.5f + (0.5f * MathF.Sin(time * 4));
                v.Circle(0, 2.6f, 5, Vg.Col(255, 150, 60, (int)(60 * pulse)));
                v.Poly(new Vector2[] { new(0, -1.6f), new(3, 2.4f), new(0, 6.6f), new(-3, 2.4f) }, Vg.Col(255, 140, 56), line, 1);
                v.Tri(0, -0.6f, -1.8f, 2.4f, 0, 2.4f, Vg.Col(255, 226, 160));
                break;
            }

            case "hat_bucket":
            {
                // Gorro de pesca, con anzuelos de plumas en la cinta.
                var col = Vg.Col(160, 174, 118);
                Brim(v, 3.4f, 25.6f, 6, Vg.Darken(col, 0.04f), line);
                Solid(v, new Vector2(0, -5), new Vector2[] { new(-16.4f, 2), new(-13, -11.6f), new(-7, -13.6f), new(0, -14.2f), new(7, -13.6f), new(13, -11.6f), new(16.4f, 2), new(8, 4.6f), new(0, 5.4f), new(-8, 4.6f) }, col, Vg.Darken(col, 0.2f), line, 1.5f, 0.91f);
                v.Curve(-12, -11, 0, -7.6f, 12, -11, Vg.Darken(col, 0.26f), 0.9f);
                foreach (var ry in new[] { 4.4f, 5.4f })
                    v.Arc(0, 3.4f, 25.6f * ry / 6, ry, 0.2f, MathF.PI - 0.2f, Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.6f), 0.7f);
                Hoop(v, 2.4f, 16.4f, 15.4f, 4.4f, Vg.Col(98, 110, 72), line);
                foreach (var (x, c) in new[] { (-10.6f, Vg.Col(244, 98, 78)), (-1f, Vg.Col(255, 212, 92)), (9f, Vg.Col(96, 196, 236)) })
                {
                    Feather(v, new Vector2(x, 1.4f), new Vector2(x + 5.4f, -6.4f), 2, c, line, 0.8f, Vg.Lighten(c, 0.5f));
                    v.Circle(x, 1.6f, 1.6f, Vg.Col(236, 238, 244), line, 0.8f);
                    v.Arc(x, 4, 1.7f, 2, -0.6f, 2.8f, Vg.Col(214, 220, 232), 0.9f);
                }

                break;
            }

            case "hat_antennae":
            {
                // Antenas de bicho en una diadema: se balancean y las puntas brillan.
                v.Curve(-19, 3, 0, -13.6f, 19, 3, line, 5);
                v.Curve(-19, 3, 0, -13.6f, 19, 3, Vg.Col(96, 178, 110), 3);
                foreach (var s in new[] { -1f, 1f })
                {
                    var sway = MathF.Sin((time * 2.6f) + s) * 2;
                    var tip = new Vector2((s * 19) + sway, -23 + MathF.Abs(sway * 0.5f));
                    v.Curve(s * 7, -4.6f, s * 8, -20, tip.X, tip.Y, line, 3.4f);
                    v.Curve(s * 7, -4.6f, s * 8, -20, tip.X, tip.Y, Vg.Col(130, 206, 130), 1.7f);
                    v.Circle(tip.X, tip.Y, 7, Vg.Col(255, 226, 120, (int)(70 + (40 * MathF.Sin(time * 3)))));
                    v.Circle(tip.X, tip.Y, 4.2f, Vg.Col(255, 212, 96), line, 1.3f);
                    v.Circle(tip.X - 1.3f, tip.Y - 1.4f, 1.3f, Vg.Col(255, 255, 255, 220));
                }

                var lady = v.At(new Vector2(0, -6.6f), MathF.Sin(time * 1.4f) * 0.15f);
                lady.Ellipse(0, 0, 4.6f, 3.6f, Vg.Col(232, 82, 76), line, 1.1f);
                lady.Line(0, -3.4f, 0, 3.4f, line, 0.9f);
                lady.Circle(0, -3.4f, 1.9f, line);
                foreach (var (x, y) in new[] { (-2.2f, -0.6f), (2.2f, -0.6f), (-1.8f, 1.7f), (1.8f, 1.7f) })
                    lady.Circle(x, y, 0.8f, line);
                break;
            }

            case "hat_sleuth":
            {
                // Gorra de detective: paño a cuadros, dos viseras, las orejeras atadas arriba y una lupa en la cinta.
                var tweed = Vg.Col(186, 142, 98);
                var dark = Vg.Col(128, 86, 66);
                foreach (var s in new[] { -1f, 1f })
                {
                    var flap = new Vector2[] { new(s * 12, 5), new(s * 23, 3), new(s * 30, 8.4f), new(s * 27, 11), new(s * 17, 9.6f) };
                    v.Fan(new Vector2(s * 21, 7), flap, Vg.Darken(tweed, 0.16f), line, 1.5f);
                    v.Curve(s * 15, 7.4f, s * 22, 6.6f, s * 27.4f, 9.4f, Vg.Lighten(tweed, 0.3f), 1.1f);
                }

                Dome(v, 20, 4, 19, tweed, line, 0, 0.9f);
                for (var i = -2; i <= 2; i++)
                {
                    var x = i * 7.2f;
                    var top = 4 - (18 * MathF.Sqrt(MathF.Max(0, 1 - (x * x / 380))));
                    v.Curve(x * 1.08f, 3.4f, x * 1.04f, (top + 4) / 2, x * 0.62f, top + 1.6f, Vg.WithAlpha(dark, 0.55f), 1.3f);
                }

                foreach (var (y, w) in new[] { (-1f, 18.4f), (-6f, 16.4f), (-10.6f, 12.6f) })
                    v.Curve(-w, y, 0, y + 3.4f, w, y, Vg.WithAlpha(dark, 0.55f), 1.3f);
                v.Curve(-14, -7, -9, -13, -2, -14.4f, Vg.Col(255, 240, 214, 130), 2);
                v.Curve(-20, 3.6f, 0, 8.4f, 20, 3.6f, line, 4.6f);
                v.Curve(-20, 3.6f, 0, 8.4f, 20, 3.6f, dark, 2.8f);

                // Las orejeras, dobladas y con su lazo.
                foreach (var s in new[] { -1f, 1f })
                {
                    v.Fan(new Vector2(s * 9, -9), new Vector2[] { new(s * 17, -3), new(s * 14.6f, -11), new(s * 7, -16.4f), new(s * 1.6f, -16), new(s * 5, -9), new(s * 11, -3.4f) }, Vg.Lighten(tweed, 0.1f), line, 1.4f);
                    v.Curve(s * 14, -5, s * 11, -11, s * 4.6f, -14.4f, Vg.WithAlpha(dark, 0.6f), 1);
                }

                foreach (var s in new[] { -1f, 1f })
                {
                    v.Fan(new Vector2(s * 4, -17.4f), new Vector2[] { new(0, -16.4f), new(s * 6.4f, -20.4f), new(s * 7.4f, -16), new(s * 5.4f, -13.8f) }, Vg.Col(214, 84, 78), line, 1.2f);
                    v.Line(0, -16, s * 4.4f, -10.6f, line, 2.6f);
                    v.Line(0, -16, s * 4.4f, -10.6f, Vg.Col(214, 84, 78), 1.3f);
                }

                v.Circle(0, -16.4f, 2.2f, Vg.Col(236, 112, 100), line, 1.1f);

                // La lupa, con su destello de vez en cuando.
                var lens = v.At(new Vector2(12.6f, 3), 0.3f);
                lens.Line(2.4f, 3.4f, 5.4f, 8.4f, line, 3.6f);
                lens.Line(2.4f, 3.4f, 5.4f, 8.4f, Vg.Col(150, 96, 62), 2);
                lens.Circle(0, 0, 5, Vg.Col(255, 206, 96), line, 1.2f);
                lens.Circle(0, 0, 3.4f, Vg.Col(178, 226, 246), line, 0.9f);
                lens.Arc(0, 0, 2.2f, 2.2f, 3.3f, 4.6f, White, 1.1f);
                var wink = MathF.Max(0, MathF.Sin(time * 1.7f));
                if (wink > 0.7f)
                    lens.Star(2.6f, -3.6f, 4 * wink, Vg.Col(255, 255, 255, 230), time);
                break;
            }

            case "hat_acorn":
            {
                // La caperuza de una bellota gigante, con su rabito y dos hojas de roble.
                var shell = Vg.Col(150, 98, 62);
                foreach (var (a, len) in new[] { (-1.05f, 15f), (0.95f, 13f) })
                    MogPainter.Leaf(v.At(new Vector2(0, -15), a + (MathF.Sin((time * 1.1f) + a) * 0.06f)), new Vector2(0, -len), 5.4f, Vg.Col(122, 178, 88), line);
                v.Curve(0, -14, 1, -20, 5, -23, line, 6);
                v.Curve(0, -14, 1, -20, 5, -23, Vg.Darken(shell, 0.12f), 3.4f);
                Dome(v, 20, 1, 17, shell, line);
                for (var row = 0; row < 4; row++)
                {
                    var y = -1.6f - (row * 3.9f);
                    var half = 17.4f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((y - 1) / -17.6f, 2)));
                    var n = 7 - row;
                    for (var i = 0; i < n; i++)
                    {
                        var x = -half + ((i + 0.5f) * 2 * half / n);
                        v.Curve(x - (half / n), y, x, y + 3.6f, x + (half / n), y, Vg.Darken(shell, 0.3f), 1.2f);
                        v.Line(x - 1, y - 0.6f, x + 1, y - 0.6f, Vg.Lighten(shell, 0.26f), 1);
                    }
                }

                v.Curve(-15, -6, -11, -12, -4, -14, Vg.Col(255, 230, 190, 150), 2);
                v.Ellipse(0, 1.6f, 21, 4.2f, Vg.Lighten(shell, 0.12f), line, 1.6f);
                v.Curve(-17, 1, -8, 3, 0, 3, Vg.Lighten(shell, 0.36f), 1.3f);
                break;
            }

            case "hat_dodo":
            {
                // Un nido de paja con un pollito de dodo que se asoma y pía.
                var straw = Vg.Col(232, 188, 98);
                var peep = MathF.Max(0, MathF.Sin(time * 1.3f));
                var chick = v.At(new Vector2(0, -7 - (peep * 2.4f)), MathF.Sin(time * 0.8f) * 0.08f);
                var fluff = Vg.Col(158, 178, 226);
                foreach (var a in new[] { -0.5f, 0f, 0.5f })
                    MogPainter.Leaf(chick.At(new Vector2(0, -11), a), new Vector2(0, -8), 2.6f, Vg.Lighten(fluff, 0.3f), line);
                chick.Ellipse(0, 0, 11.4f, 12, fluff, line, 1.5f);
                chick.Ellipse(-3.6f, -4.6f, 4, 3.2f, Vg.Lighten(fluff, 0.3f));
                foreach (var s in new[] { -1, 1 })
                {
                    chick.Circle(s * 5.2f, -2.6f, 1.9f, line);
                    chick.Circle((s * 5.2f) - 0.6f, -3.3f, 0.7f, White);
                    chick.Ellipse(s * 7.6f, 1.4f, 2, 1.2f, Vg.Col(250, 150, 170, 190));
                }

                var open = MathF.Max(0, MathF.Sin(time * 7)) * peep * 2.2f;
                chick.Ellipse(0, 3 + open, 3.2f, 2.2f, Vg.Col(226, 130, 60), line, 1);
                chick.Ellipse(0, 0.8f, 4.4f, 2.8f, Vg.Col(255, 178, 84), line, 1.1f);
                v.Ellipse(0, 2, 20, 6.6f, Vg.Darken(straw, 0.12f), line, 1.6f);
                for (var i = 0; i < 9; i++)
                {
                    var x = -17 + (i * 4.2f);
                    var y = 2.4f + (MathF.Sqrt(MathF.Max(0, 1 - (x * x / 400))) * 3);
                    v.Line(x - 3.4f, y - 1.6f, x + 3.6f, y + ((i % 3) - 1), i % 2 == 0 ? Vg.Lighten(straw, 0.28f) : Vg.Darken(straw, 0.26f), 1.5f);
                }

                v.Line(-19, 1, -24, -3, line, 2.6f);
                v.Line(-19, 1, -24, -3, straw, 1.4f);
                v.Line(18, 0, 24, -1.6f, line, 2.6f);
                v.Line(18, 0, 24, -1.6f, straw, 1.4f);
                break;
            }

            case "hat_diver":
            {
                // Casco de buzo antiguo, levantado como una visera, con un pececillo dentro.
                var brass = Vg.Col(226, 170, 84);
                Brim(v, 3.6f, 22, 5, Vg.Darken(brass, 0.12f), line);
                Dome(v, 19.4f, 2.6f, 21, brass, line, 0, 0.86f);
                foreach (var x in new[] { -17f, -9f, 9f, 17f })
                    v.Circle(x, 5.4f - (MathF.Abs(x) * 0.08f), 1.4f, Vg.Lighten(brass, 0.4f), line, 0.8f);
                v.Circle(0, -7, 9.6f, Vg.Darken(brass, 0.18f), line, 1.4f);
                v.Circle(0, -7, 7, Vg.Col(120, 200, 236), line, 1.2f);
                var swim = MathF.Sin(time * 1.6f) * 2.4f;
                var fish = v.At(new Vector2(swim, -6));
                fish.Tri(-3, 0, -6, -2.4f, -6, 2.4f, Vg.Col(255, 150, 80), line, 0.7f);
                fish.Ellipse(0, 0, 3.6f, 2.4f, Vg.Col(255, 170, 96), line, 0.9f);
                fish.Circle(1.7f, -0.5f, 0.6f, line);
                v.Arc(0, -7, 5.2f, 5.2f, 3.6f, 4.6f, Vg.Col(255, 255, 255, 220), 1.5f);
                foreach (var s in new[] { -1f, 1f })
                {
                    v.Circle(s * 14.6f, -7, 3.6f, Vg.Darken(brass, 0.1f), line, 1.2f);
                    v.Circle(s * 14.6f, -7, 1.9f, Vg.Col(120, 200, 236), line, 0.8f);
                }

                break;
            }

            case "hat_curator":
            {
                // Bombín de Relikupo con lupa, entrada del museo y una pluma de pavo real.
                var felt = Vg.Col(72, 118, 122);
                MogPainter.Leaf(v.At(new Vector2(12, -2), 0.12f + (MathF.Sin(time * 1.8f) * 0.05f)), new Vector2(7, -23), 7, Vg.Col(80, 176, 150), line);
                v.Circle(17.6f, -19.6f, 3.4f, Vg.Col(246, 206, 96), line, 0.9f);
                v.Circle(17.6f, -19.6f, 1.7f, Vg.Col(66, 110, 210));
                Brim(v, 3.4f, 25, 5.4f, Vg.Darken(felt, 0.06f), line);
                Dome(v, 16.6f, 2.4f, 15.6f, felt, line, 0, 0.82f);
                Hoop(v, 2.6f, 17, 16.4f, 4.8f, Vg.Col(196, 66, 82), line);
                var ticket = v.At(new Vector2(-9.6f, -3.4f), -0.24f);
                ticket.Rect(-4.6f, -4.6f, 4.6f, 4.4f, Vg.Col(252, 240, 206), line, 1);
                ticket.Star(0, -0.4f, 2.4f, Vg.Col(240, 180, 70));
                v.Line(7, 1, 11, 6, line, 2.6f);
                v.Circle(4.4f, -2, 4.4f, Vg.Col(196, 234, 250, 210), Vg.Col(246, 206, 96), 1.7f);
                v.Arc(4.4f, -2, 2.8f, 2.8f, 3.5f, 4.6f, Vg.Col(255, 255, 255, 230), 1);
                break;
            }

            case "hat_explorer":
            {
                // Salacot de explorador, con una mariposa que no se quiere ir.
                var col = Vg.Col(230, 206, 154);
                Brim(v, 3.4f, 27, 6.4f, Vg.Darken(col, 0.06f), line);
                Dome(v, 18.4f, 2.4f, 17, col, line, 0, 0.86f);
                foreach (var x in new[] { -9f, 0f, 9f })
                    v.Curve(x * 1.1f, 3.6f, x, -9, x * 0.3f, -13.6f, Vg.Darken(col, 0.18f), 1);
                v.Ellipse(0, -14.4f, 3.8f, 1.9f, Vg.Darken(col, 0.1f), line, 1);
                Hoop(v, 2.6f, 18.8f, 18, 4.8f, Vg.Col(150, 96, 62), line);
                v.Curve(-17, -0.6f, 0, 3, 17, -0.6f, Vg.Col(206, 150, 100), 0.8f);
                foreach (var x in new[] { -5.4f, 5.4f })
                    v.Circle(x * 0.8f, -8, 0.9f, Vg.Darken(col, 0.4f));
                var flap = 0.62f + (0.38f * MathF.Sin(time * 4));
                foreach (var s in new[] { -1f, 1f })
                {
                    v.Ellipse(12 + (s * 4 * flap), -5, 4.4f * flap, 4.8f, Vg.Col(60, 110, 190), line, 1);
                    v.Ellipse(12 + (s * 3.8f * flap), -5, 3 * flap, 3.4f, Vg.Col(120, 198, 250));
                    v.Ellipse(12 + (s * 3.2f * flap), 0.4f, 3.2f * flap, 3.2f, Vg.Col(150, 214, 252), line, 0.9f);
                    v.Curve(12, -7.6f, 12 + (s * 1), -10.6f, 12 + (s * 3), -11.4f, line, 0.8f);
                }

                v.Ellipse(12, -3, 1.2f, 4.6f, line);
                break;
            }

            case "hat_feather":
            {
                // Sombrero de viaje con una pluma larga.
                var col = Vg.Col(68, 134, 106);
                Plume(v, new Vector2(11, -2), new Vector2(25 + (MathF.Sin(time * 1.7f) * 1.4f), -25), 6, 4.6f, Vg.Col(240, 108, 84), line);
                Dome(v, 15.4f, 1.6f, 14, col, line);
                v.Curve(-5, -11, 0, -7.6f, 5, -11, Vg.Darken(col, 0.3f), 1.4f);
                var brim = new Vector2[] { new(-31, -2.6f), new(-20, -0.6f), new(-8, 1.6f), new(8, 1.6f), new(18, 0), new(28, 0.4f), new(20, 6.4f), new(8, 8.6f), new(-6, 8.6f), new(-20, 5.6f) };
                Solid(v, new Vector2(0, 4), brim, Vg.Lighten(col, 0.08f), Vg.Darken(col, 0.18f), line, 1.5f, 0.9f, -0.3f, -0.4f);
                Hoop(v, 1.2f, 15.6f, 15, 4.4f, Vg.Col(246, 208, 110), line);
                v.Circle(11.4f, 0, 3, Gold, line, 1);
                v.Circle(11.4f, 0, 1.6f, Vg.Col(90, 190, 200));
                v.Circle(10.9f, -0.6f, 0.6f, White);
                break;
            }

            case "hat_seasons":
            {
                // Corona de las cuatro estaciones: cerezo, girasol, hoja de otoño y copo de nieve.
                for (var i = -5; i <= 5; i++)
                {
                    var y = 4.6f - (5 * (1 - (i * i / 25f)));
                    Feather(v, new Vector2(i * 4, y + 1), new Vector2((i * 4) + 5.4f, y + (i % 2 == 0 ? 5 : -2.6f)), 2.1f, i % 2 == 0 ? Vg.Col(112, 184, 92) : Vg.Col(86, 156, 80), line, 0.8f);
                }

                Blossom(v, -17.4f, 1.8f, 5.2f, Vg.Col(255, 190, 212), Vg.Col(255, 232, 130), line, MathF.Sin(time) * 0.1f);
                for (var pass = 0; pass < 2; pass++)
                {
                    for (var i = 0; i < 11; i++)
                    {
                        var (sin, cos) = MathF.SinCos(i * MathF.Tau / 11);
                        if (pass == 0)
                            v.Circle(-6.2f + (cos * 4.6f), -1.8f + (sin * 4.6f), 2.3f, line);
                        else
                            v.Circle(-6.2f + (cos * 4.4f), -1.8f + (sin * 4.4f), 1.6f, Vg.Col(255, 210, 66));
                    }
                }

                v.Circle(-6.2f, -1.8f, 3.6f, Vg.Col(136, 86, 46), line, 0.8f);
                foreach (var (x, y) in new[] { (-7.4f, -2.8f), (-5.4f, -3f), (-6.4f, -1.2f), (-4.8f, -0.8f), (-7.6f, -0.6f) })
                    v.Circle(x, y, 0.5f, Vg.Col(206, 148, 86));
                v.Star(6.4f, -1.8f, 8, line, 0.3f);
                v.Star(6.4f, -1.8f, 6.6f, Vg.Col(240, 134, 58), 0.3f);
                v.Star(6, -2.2f, 3.8f, Vg.Col(255, 184, 92), 0.3f);
                v.Line(6.4f, -1.8f, 8.4f, 6, Vg.Col(150, 78, 38), 1.3f);
                var turn = MathF.Sin(time) * 0.15f;
                for (var pass = 0; pass < 2; pass++)
                {
                    for (var i = 0; i < 6; i++)
                    {
                        var (sin, cos) = MathF.SinCos(turn + (i * MathF.PI / 3));
                        var (x, y) = (17.4f + (cos * 5.8f), 1.6f + (sin * 5.8f));
                        v.Line(17.4f, 1.6f, x, y, pass == 0 ? Vg.Col(92, 146, 206) : Vg.Col(238, 250, 255), pass == 0 ? 3 : 1.5f);
                        v.Circle(x, y, pass == 0 ? 1.8f : 1.1f, pass == 0 ? Vg.Col(92, 146, 206) : Vg.Col(238, 250, 255));
                    }
                }

                break;
            }

            case "hat_laurel":
            {
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 21, 7.4f, s * 17, -2, s * 2, -1.4f, line, 2.4f);
                    v.Curve(s * 21, 7.4f, s * 17, -2, s * 2, -1.4f, Vg.Col(150, 112, 56), 1.1f);
                    for (var i = 0; i < 6; i++)
                    {
                        var p = Quad(new Vector2(s * 21, 7.4f), new Vector2(s * 17, -2), new Vector2(s * 2, -1.4f), i / 6.4f);
                        var col = i % 2 == 0 ? Vg.Col(130, 194, 96) : Vg.Col(104, 170, 82);
                        Feather(v, p, p + new Vector2(-s * (1 + i), -7.4f + (i * 0.4f)), 2.3f, col, line, 0.8f, Vg.Darken(col, 0.3f));
                        Feather(v, p, p + new Vector2(-s * 6.4f, 2.4f - (i * 0.2f)), 2, Vg.Lighten(col, 0.1f), line, 0.8f, Vg.Darken(col, 0.3f));
                    }

                    v.Circle(s * 13, 0.4f, 1.3f, Vg.Col(222, 70, 74), line, 0.7f);
                }

                v.Circle(0, -1, 3.7f, GoldDark, line, 1.1f);
                v.Circle(-0.3f, -1.4f, 2.7f, Gold);
                v.Star(0, -1, 1.9f, Vg.Col(255, 250, 220));
                break;
            }

            case "hat_graduation":
            {
                var col = Vg.Col(60, 58, 82);
                Solid(v, new Vector2(0, -1), new Vector2[] { new(-13.4f, 3), new(-13, -7), new(13, -7), new(13.4f, 3), new(6, 5.6f), new(0, 6.2f), new(-6, 5.6f) }, col, Vg.Darken(col, 0.3f), line, 1.4f);
                v.Poly(new Vector2[] { new(-24, -7.4f), new(0, 0.6f), new(24, -7.4f), new(24, -5.8f), new(0, 2.4f), new(-24, -5.8f) }, Vg.Darken(col, 0.3f), line, 1.1f);
                v.Poly(new Vector2[] { new(-24, -7.4f), new(0, -14.6f), new(24, -7.4f), new(0, 0.6f) }, Vg.Lighten(col, 0.08f), line, 1.4f);
                v.Line(-19, -7.8f, 0, -13, Vg.Lighten(col, 0.34f), 1.2f);
                var swing = MathF.Sin(time * 2) * 1.6f;
                v.Curve(0, -7.2f, 9, -8, 17.4f, -4.6f, Vg.Darken(Gold, 0.2f), 2);
                v.Curve(0, -7.4f, 9, -8.2f, 17.4f, -4.8f, Gold, 1.1f);
                v.Line(17.4f, -4.6f, 17.8f + (swing * 0.5f), 2, Gold, 1.6f);
                v.Circle(17.8f + (swing * 0.5f), 2.4f, 1.6f, Gold, line, 0.8f);
                v.Poly(new Vector2[] { new(16.4f + (swing * 0.5f), 3.4f), new(19.2f + (swing * 0.5f), 3.4f), new(20.4f + swing, 9.4f), new(15.8f + swing, 9.4f) }, Gold, line, 0.9f);
                v.Ellipse(0, -7.4f, 2, 1.1f, Gold, line, 0.8f);
                break;
            }

            case "hat_chef":
            {
                foreach (var (x, y, r) in new[] { (-10f, -11f, 8.2f), (10f, -11f, 8.2f), (0f, -15f, 9.2f) })
                    v.Circle(x, y, r, line);
                foreach (var (x, y, r) in new[] { (-10f, -11f, 7f), (10f, -11f, 7f), (0f, -15f, 8f), (0f, -8f, 8f) })
                    v.Circle(x, y, r, Vg.Col(224, 226, 236));
                foreach (var (x, y, r) in new[] { (-10.6f, -11.8f, 5.9f), (9.2f, -11.8f, 5.6f), (-0.6f, -15.8f, 6.8f), (-0.4f, -9f, 7f) })
                    v.Circle(x, y, r, Snow);
                Solid(v, new Vector2(0, -1), new Vector2[] { new(-13, 3), new(-12.4f, -6), new(12.4f, -6), new(13, 3), new(6, 5.6f), new(0, 6.2f), new(-6, 5.6f) }, Snow, Vg.Col(222, 224, 236), line, 1.4f, 0.92f);
                v.Rect(-11.2f, -9, 11, -4.4f, Snow);
                foreach (var x in new[] { -7.4f, -2.6f, 2.6f, 7.4f })
                    v.Curve(x, -1.4f, x * 1.02f, -6, x * 1.2f, -9.6f, Vg.Col(196, 200, 216), 1.1f);
                Hoop(v, 4, 13.4f, 13.2f, 4.2f, Vg.Col(222, 74, 74), line);
                break;
            }
        }
    }

    /// <summary>Diademas y cintas que siguen la cabeza.</summary>
    private static void DrawBand(Vg vg, string hat, Geo g, uint line, float time)
    {
        var top = g.HeadY - g.HeadRy;
        var k = g.HeadRx / 31f;
        var v = vg.At(new Vector2(0, top), 0, k);
        switch (hat)
        {
            case "hat_cat":
            {
                var col = Vg.Col(84, 76, 100);
                foreach (var s in new[] { -1, 1 })
                {
                    Horn(v, new Vector2(s * 6.4f, 4), new Vector2(s * 8, -10), new Vector2(s * 20, -14), new Vector2(s * 24, -2), new Vector2(s * 21.6f, 9), Vg.Darken(col, 0.24f), line, 1.5f);
                    Horn(v, new Vector2(s * 7.6f, 4), new Vector2(s * 9, -8), new Vector2(s * 19, -12), new Vector2(s * 22, -2), new Vector2(s * 20, 7), col);
                    Horn(v, new Vector2(s * 11, 4), new Vector2(s * 12, -4), new Vector2(s * 18, -7.4f), new Vector2(s * 19.4f, -1), new Vector2(s * 18, 6), Vg.Col(250, 172, 194));
                }

                HeadArc(vg, g, 0.62f, 1.4f, col, line, 3.4f);
                Jingle(v, 0, 1.4f, 3.2f, line);
                break;
            }

            case "hat_headband":
            case "form_band":
            {
                var col = hat == "form_band" ? Vg.Col(246, 134, 52) : Vg.Col(80, 150, 238);
                if (hat == "hat_headband")
                {
                    var x = -g.HeadRx + 1;
                    var y = g.HeadY - (g.HeadRy * 0.42f);
                    foreach (var (dy, len, fall, ph) in new[] { (2.2f, 15f, 9f, 0.9f), (-0.4f, 17f, 1.5f, 0f) })
                    {
                        Vector2 L(float u) => new(x - (u * len), y + dy + (u * fall) + (MathF.Sin((u * 5) - (time * 4) + ph) * 2 * u));
                        Span<Vector2> tail = stackalloc Vector2[13];
                        for (var i = 0; i < 6; i++)
                        {
                            var q = i / 5f;
                            var d = Vector2.Normalize(L(q + 0.05f) - L(q - 0.05f));
                            var n = new Vector2(d.Y, -d.X) * (1.4f + (1.3f * q));
                            (tail[i], tail[12 - i]) = (L(q) - n, L(q) + n);
                        }

                        tail[6] = L(0.82f);
                        vg.Fan(L(0.45f), tail, ph > 0 ? Vg.Darken(col, 0.14f) : col, line, 1.1f);
                        var (a, b, c) = (L(0.06f), L(0.4f), L(0.78f));
                        vg.Stroke(a.X, a.Y, b.X, b.Y, c.X, c.Y, Snow, 1.2f, 0.5f);
                    }

                    vg.Ellipse(x - 0.6f, y - 0.4f, 2.8f, 3.4f, col, line, 1.1f);
                    vg.Stroke(x + 0.8f, y - 2, x - 1.2f, y - 0.2f, x + 0.7f, y + 1.4f, Vg.Darken(col, 0.4f), 0.8f);
                }

                // Cinta de deporte: cruza la frente siguiendo la curva de la cabeza, de borde a borde.
                Vector2 Side(float h, int s) => new(s * MathF.Sqrt(1 - (h * h)) * g.HeadRx, g.HeadY - (h * g.HeadRy));
                Span<Vector2> pts = stackalloc Vector2[26];
                for (var i = 0; i < 13; i++)
                {
                    pts[i] = Quad(Side(0.6f, -1), new Vector2(0, g.HeadY - (g.HeadRy * 1.02f)), Side(0.6f, 1), i / 12f);
                    pts[25 - i] = Quad(Side(0.38f, -1), new Vector2(0, g.HeadY - (g.HeadRy * 0.74f)), Side(0.38f, 1), i / 12f);
                }

                var inset = g.HeadRy * 0.32f;
                vg.Fan(new Vector2(0, g.HeadY - g.HeadRy + inset), pts, Vg.Fine ? col : Vg.Darken(col, 0.18f), line, 1.4f);
                Span<Vector2> mid = stackalloc Vector2[13];
                for (var i = 0; i < 13; i++)
                    mid[i] = (pts[i] + pts[25 - i]) / 2;
                if (!Vg.Fine)
                    vg.Outline(mid[1..12], col, 4.6f, false);
                vg.Outline(Vg.Fine ? mid : mid[1..12], Vg.Col(240, 246, 255), Vg.Fine ? 2.1f : 1.5f, false);
                if (vg.Scale > 1.2f)
                {
                    for (var i = 0; i < 24; i++)
                    {
                        var (p, q) = (Vector2.Lerp(pts[i / 2], pts[Math.Min(12, (i / 2) + 1)], i % 2 * 0.5f), Vector2.Lerp(pts[25 - (i / 2)], pts[25 - Math.Min(12, (i / 2) + 1)], i % 2 * 0.5f));
                        var next = Vector2.Normalize(pts[Math.Min(12, (i / 2) + 1)] - pts[i / 2]) * 1.2f;
                        foreach (var s in new[] { Vector2.Lerp(p, q, 0.16f), Vector2.Lerp(p, q, 0.86f) })
                            vg.Line(s.X, s.Y, s.X + next.X, s.Y + next.Y, Vg.WithAlpha(Vg.Lighten(col, 0.55f), 0.8f), 0.55f);
                    }
                }
                if (hat == "form_band")
                {
                    vg.Star(0, g.HeadY - g.HeadRy + inset, 4.6f, line, MathF.Sin(time) * 0.2f);
                    vg.Star(0, g.HeadY - g.HeadRy + inset, 3.6f, Vg.Col(255, 226, 96), MathF.Sin(time) * 0.2f);
                }

                break;
            }

            case "form_bandana":
            {
                var col = Vg.Col(212, 68, 58);
                var f = MathF.Sin(time * 6) * 1.6f;
                var kx = g.HeadRx * 0.84f;
                var ky = g.HeadY - (g.HeadRy * 0.4f);
                vg.Poly(new Vector2[] { new(kx, ky - 1), new(kx + 12, ky - 7 + f), new(kx + 10, ky - 2 + f), new(kx + 13, ky + 1 + f), new(kx + 1, ky + 3) }, col, line, 1.1f);
                vg.Poly(new Vector2[] { new(kx, ky + 1), new(kx + 9, ky + 5 - f), new(kx + 5, ky + 6 - f), new(kx + 6, ky + 11 - f), new(kx - 1, ky + 4) }, Vg.Darken(col, 0.16f), line, 1.1f);

                // Pañuelo que cubre lo alto de la cabeza.
                Span<Vector2> pts = stackalloc Vector2[24];
                var a0 = 0.42f;
                for (var i = 0; i < 15; i++)
                {
                    var (sin, cos) = MathF.SinCos(MathF.PI + a0 + (i * (MathF.PI - (2 * a0)) / 14));
                    pts[i] = new Vector2(cos * (g.HeadRx + 1), g.HeadY + (sin * (g.HeadRy + 1.2f)));
                }

                var (l, r) = (pts[0], pts[14]);
                for (var i = 0; i < 9; i++)
                    pts[15 + i] = Quad(r, new Vector2(0, g.HeadY - (g.HeadRy * 0.62f)), l, (i + 1) / 10f);
                Solid(vg, new Vector2(0, g.HeadY - (g.HeadRy * 0.78f)), pts, col, Vg.Darken(col, 0.18f), line, 1.6f, 0.94f, 0, -0.2f);
                foreach (var (x, y) in new[] { (-13f, 5f), (-5f, 2.4f), (4f, 5.4f), (12f, 3.6f), (-19f, 9f), (19f, 9f) })
                {
                    v.Circle(x, y, 1.5f, Vg.Col(255, 226, 190));
                    v.Circle(x, y, 0.6f, col);
                }

                vg.Circle(kx, ky, 3.2f * k, Vg.Lighten(col, 0.08f), line, 1.1f);
                break;
            }

            case "hat_chocobo":
            {
                // Capucha de chocobo, con cresta, ojos y pico.
                var col = Vg.Col(255, 222, 96);
                for (var i = -1; i <= 1; i++)
                    Feather(v, new Vector2(i * 4, 2), new Vector2((i * 9) + (MathF.Sin((time * 2) + i) * 0.6f), -13 + (MathF.Abs(i) * 4)), 3, i == 0 ? col : Vg.Col(248, 200, 66), line, 1.2f, Vg.Col(206, 146, 40));
                HeadArc(vg, g, 0.4f, 1.8f, col, line, 7.4f);
                foreach (var s in new[] { -1, 1 })
                {
                    var p = new Vector2(s * MathF.Cos(0.42f) * (g.HeadRx - 1.8f), g.HeadY - (MathF.Sin(0.42f) * (g.HeadRy - 1.8f)));
                    for (var i = 0; i < 3; i++)
                        Feather(vg, p + new Vector2(s * (i - 1) * 2, 0), p + new Vector2(s * ((i * 3.4f) - 1.6f), 8 - (i * 1.2f)), 2.2f, i == 1 ? col : Vg.Col(248, 200, 66), line, 1);
                }

                foreach (var s in new[] { -1, 1 })
                {
                    foreach (var a in new[] { 0.56f, 0.82f, 1.06f })
                    {
                        var p = new Vector2(s * MathF.Cos(a) * (g.HeadRx - 1.4f), g.HeadY - (MathF.Sin(a) * (g.HeadRy - 1.4f)));
                        vg.Arc(p.X, p.Y - 1, 2.6f, 2.4f, 0.3f, 2.8f, Vg.Col(222, 164, 48), 1.1f);
                    }

                    v.Circle(s * 9.6f, 2.8f, 3, White, line, 1);
                    v.Circle(s * 9.2f, 3, 1.8f, Vg.Col(60, 110, 190));
                    v.Circle(s * 9.2f, 3, 1, line);
                    v.Circle((s * 9.2f) - 0.6f, 2.2f, 0.6f, White);
                }

                Horn(v, new Vector2(-6, 5), new Vector2(-5, 11), new Vector2(0, 15), new Vector2(5, 11), new Vector2(6, 5), Vg.Col(224, 122, 40), line, 1.2f);
                Horn(v, new Vector2(-5, 5), new Vector2(-4, 9), new Vector2(0, 11), new Vector2(4, 9), new Vector2(5, 5), Vg.Col(252, 164, 66));
                break;
            }
        }
    }
}
