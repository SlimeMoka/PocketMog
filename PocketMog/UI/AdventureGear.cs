using System;
using System.Numerics;
using PocketMog.Pet;
using M = PocketMog.UI.MogPainter;

namespace PocketMog.UI;

/// <summary>
/// Cómo se ven las piezas de equipo de aventura sobre el moogle. Cada tipo tiene su dibujo; la rareza se nota en los
/// detalles: las raras tiran a azul y las épicas a morado, con chispitas.
/// Aquí están los cascos; las armaduras y las armas, en sus propios archivos.
/// </summary>
public static partial class AdventureGear
{
    private static readonly uint Gold = Vg.Col(250, 208, 88);
    private static readonly uint Steel = Vg.Col(196, 204, 220);
    private static readonly uint Wood = Vg.Col(166, 116, 72);
    private static readonly uint Snow = Vg.Col(252, 250, 244);
    private static readonly uint Shine = Vg.Col(255, 255, 255);

    private static uint Trim(Rarity r, uint common) => r switch
    {
        Rarity.Epic => Vg.Col(196, 130, 255),
        Rarity.Rare => Vg.Col(98, 170, 250),
        _ => common,
    };

    /// <summary>Metal de las joyas: oro, plata azulada o lila.</summary>
    private static uint Jewel(Rarity r) => r switch
    {
        Rarity.Epic => Vg.Col(222, 192, 252),
        Rarity.Rare => Vg.Col(190, 216, 248),
        _ => Gold,
    };

    /// <summary>Tiñe el color principal: azulado si es rara, morado si es épica.</summary>
    private static uint Tone(uint col, Rarity r) => r switch
    {
        Rarity.Epic => Vg.Mix(col, Vg.Col(170, 100, 240), 0.45f),
        Rarity.Rare => Vg.Mix(col, Vg.Col(70, 130, 230), 0.4f),
        _ => col,
    };

    /// <summary>Brillo de las piezas épicas: unas chispitas que giran alrededor.</summary>
    private static void Sparkle(Vg vg, Rarity r, float cx, float cy, float rx, float ry, float time)
    {
        if (r != Rarity.Epic)
            return;
        for (var i = 0; i < 3; i++)
        {
            var (sin, cos) = MathF.SinCos((time * 1.6f) + (i * MathF.Tau / 3));
            var k = 0.5f + (0.5f * MathF.Sin((time * 4) + i));
            vg.Star(cx + (cos * rx), cy + (sin * ry), 2.2f + k, Vg.Col(240, 218, 255, (int)(120 + (120 * k))), time + i);
        }
    }

    /// <summary>Piedra preciosa tallada en rombo.</summary>
    private static void Gem(Vg v, float x, float y, float r, uint col, uint line)
    {
        v.Poly(new Vector2[] { new(x, y - (r * 1.25f)), new(x + r, y), new(x, y + (r * 1.25f)), new(x - r, y) }, Vg.Darken(col, 0.16f), line, 1);
        v.Tri(x, y - (r * 0.95f), x - (r * 0.72f), y, x, y, Vg.Lighten(col, 0.5f));
        v.Tri(x, y - (r * 0.95f), x + (r * 0.72f), y, x, y, col);
        v.Circle(x - (r * 0.3f), y - (r * 0.34f), r * 0.2f, Shine);
    }

    // ---------------- Cascos ----------------

    /// <summary>Lo que sobresale el casco por encima de la cabeza (con cabeza de 31 de medio ancho), para que el pompón asome.</summary>
    internal static float Rise(string id) => id switch
    {
        "cap" or "cap_wide" => 13,
        "cap_beret" => 10,
        "helm_plumed" => 20,
        "helm" => 12,
        "helm_horned" or "helm_winged" or "hood_cat" or "hood_scarf" => 6,
        "hood" => 13,
        "hood_wizard" => 18,
        "circlet_tiara" => 8,
        _ => 0,
    };

    /// <summary>Casquete que sigue la cabeza: por arriba la envuelve y por abajo se curva sobre la frente.</summary>
    private static Vector2[] Shell(float ry, float side, float brow, float grow)
    {
        var pts = new Vector2[27];
        var (rx, h) = (31 * grow, ry * grow);
        var a0 = MathF.Asin(Math.Clamp(side, -0.9f, 0.9f));
        for (var i = 0; i < 17; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.PI + a0 + (i * (MathF.PI - (2 * a0)) / 16));
            pts[i] = new Vector2(cos * rx, sin * h);
        }

        for (var i = 0; i < 10; i++)
            pts[17 + i] = M.Quad(pts[16], new Vector2(0, -ry * ((2 * brow) - side)), pts[0], (i + 1) / 11f);
        return pts;
    }

    /// <summary>Tira que sigue el borde de abajo de un casquete.</summary>
    private static void Rim(Vg v, float ry, float side, float brow, float grow, uint col, uint line, float thick)
    {
        var pts = Shell(ry, side, brow, grow);
        Span<Vector2> edge = stackalloc Vector2[12];
        edge[0] = pts[16];
        for (var i = 0; i < 10; i++)
            edge[i + 1] = pts[17 + i];
        edge[11] = pts[0];
        v.Outline(edge, line, thick + 2.2f, false);
        v.Outline(edge, Vg.Darken(col, 0.18f), thick, false);
        for (var i = 0; i < edge.Length; i++)
            edge[i].Y -= thick * 0.16f;
        v.Outline(edge, col, thick * 0.6f, false);
    }

    /// <summary>Punto del borde de abajo de un casquete (k de 0 a 1, de izquierda a derecha).</summary>
    private static Vector2 OnRim(float ry, float side, float brow, float grow, float k)
    {
        var x = MathF.Cos(MathF.Asin(side)) * 31 * grow;
        return M.Quad(new Vector2(-x, -side * ry * grow), new Vector2(0, -ry * ((2 * brow) - side)), new Vector2(x, -side * ry * grow), k);
    }

    /// <summary>Yelmo de metal: casquete, brillo, remaches y protector de nariz.</summary>
    private static void Helm(Vg v, float ry, uint steel, uint band, uint line, bool nose = true)
    {
        M.Solid(v, new Vector2(0, -ry * 0.72f), Shell(ry, 0.3f, 0.46f, 1.06f), steel, Vg.Darken(steel, 0.24f), line, 1.8f, 0.93f, -0.7f, -0.8f);
        v.Curve(-21, -ry * 0.56f, -18, -ry * 0.92f, -9, -ry * 1, Vg.WithAlpha(Shine, 0.75f), 2.6f);
        v.Curve(9, -ry * 0.98f, 13, -ry * 0.8f, 14, -ry * 0.56f, Vg.Darken(steel, 0.26f), 1);
        v.Curve(-3, -ry * 1.04f, -8, -ry * 0.8f, -9, -ry * 0.54f, Vg.Darken(steel, 0.26f), 1);
        if (nose)
        {
            M.Horn(v, new Vector2(-3.6f, -ry * 0.5f), new Vector2(-3.4f, -ry * 0.2f), new Vector2(0, -ry * 0.02f), new Vector2(3.4f, -ry * 0.2f), new Vector2(3.6f, -ry * 0.5f), steel, line, 1.3f);
            v.Line(-1, -ry * 0.44f, -0.6f, -ry * 0.14f, Vg.WithAlpha(Shine, 0.8f), 1.1f);
        }

        Rim(v, ry, 0.3f, 0.46f, 1.06f, band, line, 4);
        for (var i = 1; i < 8; i++)
        {
            if (i == 4)
                continue;
            var p = OnRim(ry, 0.3f, 0.46f, 1.06f, i / 8f);
            v.Circle(p.X, p.Y, 1.3f, Vg.Lighten(band, 0.55f), line, 0.7f);
        }
    }

    /// <summary>Capucha hueca: envuelve la cabeza y deja la cara al aire, con el forro más claro por dentro.</summary>
    private static void Hood(Vg v, float ry, uint cloth, uint lining, uint line, float time)
    {
        const int n = 25;
        Span<Vector2> outer = stackalloc Vector2[n];
        Span<Vector2> inner = stackalloc Vector2[n];
        Span<Vector2> mid = stackalloc Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var k = i / (float)(n - 1);
            var (sin, cos) = MathF.SinCos(MathF.PI - 0.62f + (k * (MathF.PI + 1.24f)));
            outer[i] = new Vector2(cos * 34.4f, (sin * ry * 1.12f) - 0.6f);
            inner[i] = new Vector2(cos * 26.6f, (sin * ry * 0.78f) + 2.6f);
            mid[i] = Vector2.Lerp(inner[i], outer[i], 0.24f);
        }

        void Strip(ReadOnlySpan<Vector2> a, ReadOnlySpan<Vector2> b, uint col)
        {
            for (var i = 0; i + 1 < n; i++)
                v.Fan((a[i] + b[i + 1]) / 2, new[] { a[i], a[i + 1], b[i + 1], b[i] }, col);
        }

        Strip(inner, outer, cloth);
        Strip(inner, mid, lining);

        // Sombra por el borde de abajo a la derecha y pliegues.
        Span<Vector2> low = stackalloc Vector2[9];
        for (var i = 0; i < 9; i++)
            low[i] = Vector2.Lerp(outer[n - 9 + i], inner[n - 9 + i], 0.13f);
        v.Outline(low, Vg.WithAlpha(Vg.Darken(cloth, 0.3f), 0.8f), 3, false);
        foreach (var i in new[] { 5, 8, 16, 19 })
        {
            var (a, b) = (Vector2.Lerp(inner[i], outer[i], 0.36f), Vector2.Lerp(inner[i], outer[i], 0.86f));
            v.Curve(a.X, a.Y, (a.X + b.X) / 2, ((a.Y + b.Y) / 2) + 1.6f, b.X, b.Y, Vg.Darken(cloth, 0.3f), 1.1f);
        }

        v.Curve(-24, -ry * 0.7f, -18, -ry * 0.98f, -8, -ry * 1.04f, Vg.WithAlpha(Vg.Lighten(cloth, 0.5f), 0.6f), 2);
        v.Outline(outer, line, 1.8f, false);
        v.Outline(inner, line, 1.3f, false);
        v.Outline(mid, Vg.WithAlpha(line, 0.55f), 0.9f, false);
        v.Line(inner[0].X, inner[0].Y, outer[0].X, outer[0].Y, line, 1.8f);
        v.Line(inner[n - 1].X, inner[n - 1].Y, outer[n - 1].X, outer[n - 1].Y, line, 1.8f);
        for (var i = 1; i < n - 1; i += 2)
        {
            var (a, b) = (Vector2.Lerp(mid[i], outer[i], 0.16f), Vector2.Lerp(mid[i + 1], outer[i + 1], 0.16f));
            v.Line(a.X, a.Y, b.X, b.Y, Vg.Lighten(cloth, 0.45f), 0.8f);
        }
    }

    public static void Head(Vg vg, string id, Rarity rarity, float hy, float rx, float ry, uint line, float time)
    {
        // Todo se dibuja para una cabeza de 31 de medio ancho y se escala a la que toque.
        var k = rx / 31f;
        var v = vg.At(new Vector2(0, hy), 0, k);
        ry /= k;
        var hat = v.At(new Vector2(0, -ry + 2.5f), 0, 1.25f);
        uint T(uint c) => Tone(c, rarity);
        switch (id)
        {
            case "helm":
            {
                // Yelmo con cresta de cepillo.
                var col = Trim(rarity, Vg.Col(222, 74, 70));
                for (var i = 0; i < 9; i++)
                {
                    var a = -2.5f + (i * 0.235f);
                    var (sin, cos) = MathF.SinCos(a);
                    M.Horn(v, new Vector2((cos * 14) - 3, (sin * ry * 0.4f) - (ry * 0.68f)), new Vector2((cos * 17) - 3, (sin * ry * 0.7f) - (ry * 0.66f)), new Vector2(cos * 21, (sin * ry * 0.86f) - (ry * 0.62f)), new Vector2((cos * 17) + 3, (sin * ry * 0.7f) - (ry * 0.64f)), new Vector2((cos * 14) + 3, (sin * ry * 0.4f) - (ry * 0.66f)), i % 2 == 0 ? col : Vg.Darken(col, 0.16f), line, 1.2f);
                }

                Helm(v, ry, T(Steel), Trim(rarity, Vg.Col(160, 168, 188)), line);
                break;
            }

            case "helm_horned":
            {
                foreach (var s in new[] { -1, 1 })
                {
                    M.Horn(v, new Vector2(s * 22, -ry * 0.82f), new Vector2(s * 40, -ry * 0.8f), new Vector2(s * 40, -ry * 1.66f), new Vector2(s * 53, -ry * 0.6f), new Vector2(s * 27, -ry * 0.36f), Vg.Col(220, 200, 160), line, 1.6f);
                    M.Horn(v, new Vector2(s * 23, -ry * 0.76f), new Vector2(s * 40, -ry * 0.74f), new Vector2(s * 40.6f, -ry * 1.5f), new Vector2(s * 48, -ry * 0.64f), new Vector2(s * 27, -ry * 0.44f), Vg.Col(252, 243, 218));
                    for (var i = 0; i < 3; i++)
                    {
                        var t = 0.26f + (i * 0.15f);
                        var a = M.Quad(new Vector2(s * 22, -ry * 0.82f), new Vector2(s * 40, -ry * 0.8f), new Vector2(s * 40, -ry * 1.66f), t);
                        var b = M.Quad(new Vector2(s * 27, -ry * 0.36f), new Vector2(s * 53, -ry * 0.6f), new Vector2(s * 40, -ry * 1.66f), t);
                        v.Curve(a.X, a.Y, ((a.X + b.X) / 2) - (s * 1), ((a.Y + b.Y) / 2) + 1.4f, b.X, b.Y, Vg.Col(188, 160, 116), 1);
                    }

                    v.Ellipse(s * 25.4f, -ry * 0.62f, 3.6f, 6, Gold, line, 1.1f);
                }

                Helm(v, ry, T(Steel), T(Vg.Col(150, 158, 178)), line);
                break;
            }

            case "helm_winged":
            {
                foreach (var s in new[] { -1, 1 })
                {
                    var o = new Vector2(s * 25, -ry * 0.52f);
                    for (var i = 0; i < 5; i++)
                    {
                        var (sin, cos) = MathF.SinCos(-0.1f - (i * 0.3f) + (MathF.Sin(time * 3) * 0.05f));
                        M.Feather(v, o, o + new Vector2(s * cos * (15 + (i * 2.4f)), sin * (15 + (i * 2.4f))), 3, i % 2 == 0 ? Snow : Vg.Col(226, 232, 246), line, 1.1f, Vg.Col(190, 198, 222));
                    }

                    v.Circle(o.X, o.Y, 4, Gold, line, 1.1f);
                    v.Circle(o.X - 0.6f, o.Y - 0.8f, 1.6f, Vg.Col(255, 246, 206));
                }

                Helm(v, ry, T(Steel), Gold, line, false);
                Gem(v, 0, -ry * 0.48f, 5, Trim(rarity, Vg.Col(90, 190, 240)), line);
                break;
            }

            case "helm_plumed":
            {
                var red = Trim(rarity, Vg.Col(224, 78, 74));
                var sway = MathF.Sin(time * 1.8f);
                M.Plume(v, new Vector2(-2, -ry * 0.94f), new Vector2(-17 + sway, -ry * 1.6f), 3, 5, red, line);
                M.Plume(v, new Vector2(2, -ry * 0.94f), new Vector2(17 + sway, -ry * 1.6f), -3, 5, red, line);
                M.Plume(v, new Vector2(0, -ry * 0.92f), new Vector2(sway * 1.4f, -ry * 1.72f), 1, 5.4f, Snow, line);
                Helm(v, ry, T(Steel), Gold, line);
                v.Ellipse(0, -ry * 0.98f, 5, 3.4f, Gold, line, 1.1f);
                v.Curve(-15, -ry * 0.62f, 0, -ry * 0.92f, 15, -ry * 0.62f, Vg.Darken(Gold, 0.1f), 1.6f);
                break;
            }

            case "hood":
            {
                var cloth = rarity switch { Rarity.Epic => Vg.Col(124, 82, 168), Rarity.Rare => Vg.Col(70, 104, 160), _ => Vg.Col(100, 134, 90) };
                M.Horn(v, new Vector2(-11, -ry * 1.02f), new Vector2(-4, -ry * 1.4f), new Vector2(13, -ry * 1.44f), new Vector2(9, -ry * 1.24f), new Vector2(13, -ry * 0.98f), Vg.Darken(cloth, 0.08f), line, 1.6f);
                Hood(v, ry, cloth, Trim(rarity, Vg.Lighten(cloth, 0.3f)), line, time);
                Gem(v, 0, -ry * 0.86f, 3.4f, Trim(rarity, Vg.Col(240, 190, 90)), line);
                break;
            }

            case "hood_cat":
            {
                var cloth = T(Vg.Col(94, 88, 112));
                foreach (var s in new[] { -1, 1 })
                {
                    M.Horn(v, new Vector2(s * 8, -ry * 1.04f), new Vector2(s * 12, -ry * 1.44f), new Vector2(s * 25, -ry * 1.56f), new Vector2(s * 33, -ry * 1.1f), new Vector2(s * 29, -ry * 0.6f), Vg.Darken(cloth, 0.14f), line, 1.6f);
                    M.Horn(v, new Vector2(s * 9.6f, -ry * 1.04f), new Vector2(s * 13, -ry * 1.4f), new Vector2(s * 24.4f, -ry * 1.48f), new Vector2(s * 30.6f, -ry * 1.08f), new Vector2(s * 27.6f, -ry * 0.66f), cloth);
                    M.Horn(v, new Vector2(s * 14, -ry * 1), new Vector2(s * 16.6f, -ry * 1.24f), new Vector2(s * 23.6f, -ry * 1.32f), new Vector2(s * 27, -ry * 1.04f), new Vector2(s * 25, -ry * 0.76f), Vg.Col(250, 172, 194));
                }

                Hood(v, ry, cloth, Vg.Col(250, 200, 214), line, time);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Ellipse(s * 7, -ry * 0.92f, 1.6f, 2.1f, line);
                    v.Circle((s * 7) - 0.5f, (-ry * 0.92f) - 0.7f, 0.6f, Shine);
                }

                v.Tri(-1.6f, -ry * 0.87f, 1.6f, -ry * 0.87f, 0, -ry * 0.81f, Vg.Col(250, 150, 170), line, 0.8f);
                break;
            }

            case "hood_scarf":
            {
                var cloth = T(Vg.Col(144, 112, 82));
                Hood(v, ry, cloth, Vg.Lighten(cloth, 0.34f), line, time);
                var red = Trim(rarity, Vg.Col(222, 80, 70));
                var y = ry * 0.93f;
                var sway = MathF.Sin(time * 1.8f) * 1.2f;
                M.Solid(v, new Vector2(12, y + 9), new Vector2[] { new(8, y), new(16, y), new(18 + sway, y + 17), new(10 + sway, y + 18) }, Vg.Darken(red, 0.14f), Vg.Darken(red, 0.32f), line, 1.3f);
                foreach (var r in new[] { 0.5f, 0.76f })
                    v.Line(9.4f + (sway * r), y + (17 * r), 16.4f + (sway * r), y + (16.4f * r), Snow, 1.6f);
                M.Solid(v, new Vector2(0, y + 1), new Vector2[] { new(-23, y - 6), new(-12, y - 1), new(0, y + 0.6f), new(12, y - 1), new(23, y - 6), new(24, y + 1), new(13, y + 6.6f), new(0, y + 8.4f), new(-13, y + 6.6f), new(-24, y + 1) }, red, Vg.Darken(red, 0.2f), line, 1.4f);
                foreach (var x in new[] { -15f, -7f, 1f })
                    v.Curve(x, y - 0.4f, x + 3, y + 2.6f, x + 1.6f, y + 6.6f, Vg.Darken(red, 0.28f), 1.1f);
                v.Ellipse(12, y + 2.6f, 4.6f, 5, Vg.Lighten(red, 0.08f), line, 1.2f);
                break;
            }

            case "hood_wizard":
            {
                var cloth = T(Vg.Col(82, 78, 172));
                var bob = MathF.Sin(time * 2) * 1.4f;
                M.Horn(v, new Vector2(12, -ry * 1.52f), new Vector2(32, -ry * 1.66f), new Vector2(38, (-ry * 1.08f) + bob), new Vector2(29, -ry * 1.36f), new Vector2(16, -ry * 1.28f), Vg.Darken(cloth, 0.2f), line, 1.6f);
                M.Horn(v, new Vector2(-17, -ry * 0.96f), new Vector2(-5, -ry * 1.6f), new Vector2(23, -ry * 1.56f), new Vector2(14, -ry * 1.3f), new Vector2(21, -ry * 0.82f), Vg.Darken(cloth, 0.08f), line, 1.6f);
                v.Curve(0, -ry * 1.34f, 7, -ry * 1.3f, 11, -ry * 1.14f, Vg.Darken(cloth, 0.36f), 1.2f);
                v.Line(38, (-ry * 1.1f) + bob, 38, (-ry * 0.96f) + (bob * 1.5f), Gold, 1.4f);
                M.Fuzz(v, 38, (-ry * 0.88f) + (bob * 1.5f), 3.4f, 3.4f, 10, 1.1f, 0, Gold, line, 1);
                Hood(v, ry, cloth, Vg.Col(250, 220, 130), line, time);
                foreach (var (x, y, r) in new[] { (-19f, -0.84f, 3.4f), (0f, -0.99f, 3f), (19f, -0.8f, 2.8f), (-29.6f, -0.24f, 2.4f), (30f, -0.2f, 2.6f) })
                    v.Star(x, y * ry, r * (0.9f + (0.1f * MathF.Sin((time * 3) + x))), Vg.Col(255, 236, 140), x);
                break;
            }

            case "circlet":
            {
                var g = Jewel(rarity);
                Rim(v, ry, 0.34f, 0.62f, 1, g, line, 2.8f);
                foreach (var s in new[] { -1, 1 })
                {
                    var p = new Vector2(s * 8, -ry * 0.62f);
                    v.Arc(p.X, p.Y - 1.6f, 2.8f, 2.8f, 0, 5, line, 2.8f);
                    v.Arc(p.X, p.Y - 1.6f, 2.8f, 2.8f, 0, 5, g, 1.4f);
                }

                v.Circle(0, -ry * 0.62f, 5.6f, Vg.Darken(g, 0.14f), line, 1.2f);
                Gem(v, 0, -ry * 0.62f, 4.2f, Trim(rarity, Vg.Col(120, 220, 150)), line);
                break;
            }

            case "circlet_laurel":
            {
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 8; i++)
                    {
                        var p = OnRim(ry, 0.3f, 0.74f, 1.01f, 0.5f + (s * (0.47f - (i * 0.058f))));
                        var col = T(i % 2 == 0 ? Vg.Col(128, 192, 94) : Vg.Col(100, 166, 80));
                        M.Feather(v, p, p + new Vector2(-s * (2.4f + (i * 0.5f)), -8 + (i * 0.3f)), 2.7f, col, line, 0.9f, Vg.Darken(col, 0.3f));
                        M.Feather(v, p, p + new Vector2(-s * 7.4f, 2.6f - (i * 0.24f)), 2.4f, Vg.Lighten(col, 0.1f), line, 0.9f, Vg.Darken(col, 0.3f));
                    }
                }

                Gem(v, 0, -ry * 0.76f, 3.6f, Trim(rarity, Gold), line);
                break;
            }

            case "circlet_tiara":
            {
                var g = Jewel(rarity);
                foreach (var (x, h, r) in new[] { (-12.6f, 9f, 2.6f), (12.6f, 9f, 2.6f), (0f, 14f, 3.4f) })
                {
                    var y = (-ry * 0.66f) + (x * x * 0.018f);
                    M.Horn(v, new Vector2(x - 6.4f, y), new Vector2(x - 4, y - (h * 0.52f)), new Vector2(x, y - h), new Vector2(x + 4, y - (h * 0.52f)), new Vector2(x + 6.4f, y), g, line, 1.3f);
                    v.Curve(x - 4, y - 1, x - 1.4f, y - 3.4f, x - 0.6f, y - (h * 0.7f), Vg.Lighten(g, 0.5f), 1);
                    Gem(v, x, y - 3.4f, r, x == 0 ? Trim(rarity, Vg.Col(236, 84, 120)) : Vg.Col(110, 210, 160), line);
                    v.Circle(x, y - h, 1.5f, Snow, line, 0.8f);
                }

                Rim(v, ry, 0.34f, 0.64f, 1, g, line, 3);
                for (var i = 1; i < 8; i++)
                {
                    var p = OnRim(ry, 0.34f, 0.64f, 1, i / 8f);
                    v.Circle(p.X, p.Y, 1.1f, Vg.Lighten(g, 0.6f));
                }

                break;
            }

            case "circlet_flowers":
            {
                for (var i = 0; i < 12; i++)
                {
                    var p = OnRim(ry, 0.34f, 0.76f, 1.01f, 0.04f + (i * 0.084f));
                    M.Feather(v, p, p + new Vector2(5 - (i % 2 * 9), i % 2 == 0 ? 5 : -5.4f), 2.2f, i % 3 == 0 ? Vg.Col(126, 192, 98) : Vg.Col(94, 160, 82), line, 0.8f);
                }

                var petals = new[] { Vg.Col(255, 172, 206), Snow, T(Vg.Col(196, 156, 250)), Vg.Col(255, 190, 150), Snow, Vg.Col(255, 172, 206) };
                for (var i = 0; i < 7; i++)
                {
                    var p = OnRim(ry, 0.34f, 0.76f, 1.01f, 0.07f + (i * 0.1433f));
                    var big = 1 - (MathF.Abs(i - 3) / 6f);
                    M.Blossom(v, p.X, p.Y, 6.6f * big + 0.6f, petals[i % petals.Length], Vg.Col(255, 212, 90), line, (MathF.Sin(time + i) * 0.12f) + i);
                }

                break;
            }

            case "cap_wide":
            {
                var felt = T(Vg.Col(116, 104, 96));
                M.Brim(hat, 3, 30, 6.4f, felt, line);
                M.Dome(hat, 14.4f, 2, 13, felt, line, 0, 0.8f);
                hat.Curve(-5, -9.8f, 0, -6.6f, 5, -9.8f, Vg.Darken(felt, 0.3f), 1.3f);
                M.Hoop(hat, 2.4f, 14.6f, 14.4f, 4.4f, Trim(rarity, Vg.Col(206, 84, 64)), line);
                hat.Rect(-3, -0.4f, 3, 4.8f, Gold, line, 1);
                hat.Rect(-1.4f, 1, 1.4f, 3.4f, Vg.Darken(felt, 0.4f));
                hat.Curve(-26, 4, -14, 7.6f, 0, 7.8f, Vg.Lighten(felt, 0.3f), 1.1f);
                break;
            }

            case "cap_beret":
            {
                var felt = T(Vg.Col(176, 66, 92));
                M.Solid(hat, new Vector2(-2, -2), new Vector2[] { new(-17, 3), new(-23.6f, -1), new(-21.6f, -6.8f), new(-12, -10), new(1, -10.2f), new(12, -8), new(18, -3), new(17, 3), new(8, 5), new(-8, 5) }, felt, Vg.Darken(felt, 0.2f), line, 1.5f, 0.9f, -0.6f, -0.8f);
                hat.Curve(-17, -4.4f, -9, -8.6f, 0, -8, Vg.Lighten(felt, 0.36f), 1.5f);
                hat.Curve(-13, 1, -10, -4, -3, -6, Vg.Darken(felt, 0.24f), 0.9f);
                M.Hoop(hat, 4.8f, 16, 16.6f, 2.6f, Vg.Darken(felt, 0.36f), line, 2.4f);
                hat.Line(0, -9.8f, 0.8f, -13, line, 2.6f);
                hat.Line(0, -9.8f, 0.8f, -12.6f, felt, 1.2f);
                M.Feather(hat, new Vector2(10, 0), new Vector2(16.4f, -9), 2.2f, Snow, line, 0.9f, Vg.Col(200, 206, 226));
                hat.Circle(10, -0.4f, 3.7f, Gold, line, 1.1f);
                Gem(hat, 10, -0.4f, 2.1f, Trim(rarity, Vg.Col(98, 200, 160)), line);
                break;
            }

            case "cap_bandana":
            {
                var cloth = T(Vg.Col(218, 78, 62));
                var f = MathF.Sin(time * 5) * 1.6f;
                var (kx, ky) = (27.4f, -ry * 0.36f);
                v.Poly(new Vector2[] { new(kx, ky - 1), new(kx + 13, ky - 7 + f), new(kx + 11, ky - 2 + f), new(kx + 14, ky + 2 + f), new(kx + 1, ky + 3) }, cloth, line, 1.2f);
                v.Poly(new Vector2[] { new(kx, ky + 1), new(kx + 9, ky + 6 - f), new(kx + 5, ky + 7 - f), new(kx + 6, ky + 13 - f), new(kx - 1, ky + 4) }, Vg.Darken(cloth, 0.16f), line, 1.2f);
                M.Solid(v, new Vector2(0, -ry * 0.76f), Shell(ry, 0.34f, 0.5f, 1.04f), cloth, Vg.Darken(cloth, 0.2f), line, 1.7f, 0.94f, -0.4f, -0.5f);
                for (var i = 1; i < 8; i++)
                {
                    foreach (var r in new[] { 0.6f, 0.86f })
                    {
                        var p = OnRim(ry, 0.34f, 0.5f, 1.04f, (i + (r > 0.7f ? 0.5f : 0)) / 8.5f);
                        var q = Vector2.Lerp(p, new Vector2(p.X * 0.7f, -ry * 0.98f), r - 0.42f);
                        v.Circle(q.X, q.Y, 1.7f, Snow);
                    }
                }

                Rim(v, ry, 0.34f, 0.5f, 1.04f, Vg.Lighten(cloth, 0.1f), line, 3);
                v.Circle(kx, ky, 3.6f, Vg.Lighten(cloth, 0.08f), line, 1.2f);
                break;
            }

            default:
            {
                // Gorrito de viaje de fieltro con su pluma.
                var felt = rarity switch { Rarity.Epic => Vg.Col(136, 92, 188), Rarity.Rare => Vg.Col(80, 124, 188), _ => Vg.Col(176, 122, 78) };
                M.Plume(hat, new Vector2(11, 0), new Vector2(25 + MathF.Sin(time * 1.8f), -16), -4, 4.2f, Trim(rarity, Vg.Col(230, 92, 78)), line);
                M.Dome(hat, 16.6f, 2.6f, 13.4f, felt, line);
                hat.Curve(-5, -10, 0, -7, 5, -10, Vg.Darken(felt, 0.3f), 1.2f);
                M.Brim(hat, 4.2f, 26, 5.4f, Vg.Lighten(felt, 0.06f), line);
                M.Hoop(hat, 2, 16.6f, 16.2f, 3.6f, Trim(rarity, Vg.Col(240, 212, 136)), line);
                hat.Circle(11.4f, 0.6f, 2.8f, Gold, line, 1);
                hat.Circle(10.9f, 0, 1, Vg.Col(255, 248, 212));
                break;
            }
        }

        Sparkle(v, rarity, 0, -ry * 0.62f, 32, ry * 0.5f, time);
    }
}
