using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El suelo del huerto: los bancales, la valla del fondo y el camino.</summary>
public static partial class GardenPainter
{
    private static readonly uint GrassLight = Vg.Col(156, 212, 112);
    private static readonly uint GrassDark = Vg.Col(72, 134, 70);
    private static readonly uint Plank = Vg.Col(186, 130, 84);
    private static readonly uint Rock = Vg.Col(190, 188, 192);

    internal static float Rnd(int i, int k = 0) => ScenePainter.Rnd(i, k);

    /// <summary>De 0 (día) a 1 (noche): cuánto se encienden las ventanas.</summary>
    private static float Dark => 1 - ScenePainter.LightAt(ScenePainter.Hour).Item1;

    /// <summary>Mata de hierba de cinco briznas.</summary>
    private static void Tuft(Vg v, float x, float y, float s, float t, int seed = 0, uint col = 0)
    {
        col = col == 0 ? GrassDark : col;
        var sway = MathF.Sin((t * 1.4f) + seed + (x * 0.1f)) * 0.8f * s;
        for (var i = -2; i <= 2; i++)
        {
            var h = (8 - (MathF.Abs(i) * 1.7f)) * s;
            v.Tri(x + (i * 1.3f * s) - (0.8f * s), y, x + (i * 1.3f * s) + (0.8f * s), y, x + (i * 2.5f * s) + sway, y - h, i % 2 == 0 ? col : Vg.Lighten(col, 0.22f));
        }
    }

    /// <summary>Hojita con sombra y nervio, para hiedras y ramas.</summary>
    internal static void Sprig(Vg v, float x, float y, float len, float angle, uint col)
    {
        var (s, c) = MathF.SinCos(angle);
        MogPainter.Feather(v, new Vector2(x, y), new Vector2(x + (c * len), y + (s * len)), len * 0.34f, col, Vg.Mix(L, col, 0.25f), 0.8f, Vg.Darken(col, 0.24f));
        if (len * v.Scale < 16)
            return;

        // Los nervios que salen del central y la luz de media hoja.
        Vector2 On(float k, float side) => new(x + (c * len * k) - (s * len * side), y + (s * len * k) + (c * len * side));
        for (var i = 0; i < 3; i++)
        {
            var k = 0.24f + (i * 0.17f);
            foreach (var side in new[] { -1f, 1f })
            {
                var (a, b, d) = (On(k, 0), On(k + 0.1f, side * 0.08f), On(k + 0.16f, side * (0.2f - (i * 0.035f))));
                v.Stroke(a.X, a.Y, b.X, b.Y, d.X, d.Y, Vg.WithAlpha(side < 0 ? Vg.Lighten(col, 0.55f) : Vg.Darken(col, 0.3f), 0.75f), len * 0.045f);
            }
        }
    }

    private static uint L => MogPainter.Line;

    // ---------------- Bancales ----------------

    /// <summary>Una parcela centrada en el origen (ancho <paramref name="w"/>, alto <paramref name="h"/>): bancal de tablas con sus surcos.</summary>
    public static void Soil(Vg v, float w, float h, PlotData? p, bool locked, bool hover, float t)
    {
        var (x0, y0, x1, y1) = (-w / 2, -h / 2, w / 2, h / 2);
        if (locked)
        {
            Fallow(v, w, h, t);
            return;
        }

        var wet = Math.Clamp(p == null || p.Empty ? 0.3f : p.Water, 0, 1);
        var soil = Vg.Mix(Vg.Col(172, 124, 84), Vg.Col(98, 66, 48), wet);
        Craft.Round(v, x0 - 4, y0 + 2, x1 + 4, y1 + 5.4f, 5, Vg.Col(40, 60, 34, 70));

        // Tablas: el canto de delante, más oscuro, y el borde de arriba.
        Craft.Round(v, x0 - 2.6f, y0 - 1.8f, x1 + 2.6f, y1 + 4, 3.6f, Vg.Darken(Plank, 0.24f), L, 1.3f);
        Craft.Round(v, x0 - 1.9f, y0 - 1.2f, x1 + 1.9f, y1 + 0.6f, 3.2f, Plank);
        v.Line(x0 + 2, y0 - 0.5f, x1 - 2, y0 - 0.5f, Vg.Lighten(Plank, 0.34f), 0.8f);
        for (var i = 0; i < 3; i++)
        {
            var x = x0 + (w * (0.3f + (i * 0.23f)));
            v.Line(x, y1 + 0.8f, x, y1 + 3.6f, Vg.Darken(Plank, 0.5f), 0.8f);
            v.Curve(x - (w * 0.17f), y1 + 2.4f, x - (w * 0.1f), y1 + 1.6f, x - 3, y1 + 2.3f, Vg.Darken(Plank, 0.4f), 0.7f);
            v.Circle(x - 1.6f, y1 + 2.2f, 0.5f, Vg.Col(236, 214, 184));
            v.Circle(x + 1.6f, y1 + 2.2f, 0.5f, Vg.Col(236, 214, 184));
        }

        // Tierra, con la sombra que echa la tabla de atrás.
        Craft.Round(v, x0 + 1, y0 + 1, x1 - 1, y1 - 1.6f, 2.8f, Vg.Darken(soil, 0.4f), Vg.Mix(L, soil, 0.3f), 1);
        Craft.Round(v, x0 + 1.6f, y0 + 2.8f, x1 - 1.6f, y1 - 2, 2.6f, soil);
        for (var row = 0; row < 3; row++)
        {
            var y = y0 + (h * (0.3f + (row * 0.23f)));
            v.Ellipse(0, y + 1.1f, w * 0.45f, h * 0.085f, Vg.Darken(soil, 0.26f));
            v.Ellipse(0, y, w * 0.445f, h * 0.075f, Vg.Lighten(soil, 0.1f));
            for (var i = 0; i < 7; i++)
            {
                var x = x0 + 5 + ((i + Rnd(i, row)) * (w - 10) / 7);
                v.Circle(x, y - 0.6f + Rnd(i, row + 5), 0.8f + (Rnd(i, row + 9) * 0.7f), i % 2 == 0 ? Vg.Lighten(soil, 0.22f) : Vg.Darken(soil, 0.3f));
            }
        }

        // Mojada brilla; seca se agrieta.
        if (wet > 0.55f)
        {
            for (var i = 0; i < 5; i++)
            {
                var a = (0.5f + (0.5f * MathF.Sin((t * 1.6f) + (i * 1.9f)))) * (wet - 0.35f);
                v.Ellipse(x0 + (w * (0.14f + (i * 0.18f))), y0 + (h * (0.36f + (i % 3 * 0.17f))), w * 0.045f, h * 0.035f, Vg.Col(206, 228, 250, (int)(190 * a)));
            }
        }
        else if (wet < 0.16f)
        {
            var crack = Vg.WithAlpha(Vg.Darken(soil, 0.5f), 0.8f);
            for (var i = 0; i < 4; i++)
            {
                var (x, y) = (x0 + (w * (0.16f + (i * 0.2f))), y0 + (h * (0.34f + (i % 2 * 0.2f))));
                v.Line(x, y, x + 3, y + 1.6f, crack, 0.8f);
                v.Line(x + 3, y + 1.6f, x + 6.4f, y + 0.8f, crack, 0.8f);
                v.Line(x + 3, y + 1.6f, x + 3.8f, y + 4, crack, 0.8f);
            }
        }

        if (p is { Empty: false } && FertilizerCatalog.On(p) is { } feed)
            Granules(v, w, h, feed, t);

        // Hierba que asoma por las esquinas.
        Tuft(v, x0 - 2.4f, y1 + 5, 0.55f, t, 1);
        Tuft(v, x1 + 1.6f, y1 + 5, 0.62f, t, 4);
        if (hover)
        {
            var a = 0.75f + (0.25f * MathF.Sin(t * 6));
            v.Outline(RoundRim(x0 - 4, y0 - 3.4f, x1 + 4, y1 + 5.6f, 5), Vg.Col(255, 226, 120, (int)(255 * a)), 2);
        }
    }

    private static Vector2[] RoundRim(float x0, float y0, float x1, float y1, float r)
    {
        var pts = new Vector2[16];
        for (var c = 0; c < 4; c++)
        {
            for (var i = 0; i < 4; i++)
            {
                var (s, k) = MathF.SinCos(MathF.PI + (c * MathF.PI / 2) + (i * MathF.PI / 6));
                pts[(c * 4) + i] = new Vector2((c is 0 or 3 ? x0 + r : x1 - r) + (k * r), (c < 2 ? y0 + r : y1 - r) + (s * r));
            }
        }

        return pts;
    }

    /// <summary>Bolitas de abono repartidas por los surcos, del color del saco.</summary>
    private static void Granules(Vg v, float w, float h, FertilizerDef feed, float t)
    {
        var basic = feed == FertilizerCatalog.Basic;
        var col = basic ? Vg.Col(74, 50, 38) : FertilizerColor(feed);
        for (var i = 0; i < 12; i++)
        {
            var x = (-w * 0.42f) + ((i + (Rnd(i, 3) * 0.6f)) * w * 0.07f);
            var y = (-h * 0.2f) + (Rnd(i, 4) * h * 0.46f);
            v.Circle(x, y, 1.5f, Vg.Darken(col, 0.4f));
            v.Circle(x - 0.2f, y - 0.2f, 1.1f, Vg.Lighten(col, basic ? 0.12f : 0.26f));
        }

        if (basic)
            return;
        for (var i = 0; i < 3; i++)
        {
            var k = 0.5f + (0.5f * MathF.Sin((t * 2.6f) + (i * 2.1f)));
            v.Star((-w * 0.32f) + (i * w * 0.32f), (-h * 0.16f) + (i % 2 * h * 0.24f), 1 + (k * 1.3f), Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.4f + (0.6f * k)), i);
        }
    }

    /// <summary>Terreno sin abrir: hierbajos, cuatro estacas con su cuerda y un candado.</summary>
    private static void Fallow(Vg v, float w, float h, float t)
    {
        var (x0, y0, x1, y1) = (-w / 2, -h / 2, w / 2, h / 2);
        Craft.Round(v, x0, y0, x1, y1, h * 0.4f, Vg.Col(66, 116, 62, 120));
        Craft.Round(v, x0 + 2, y0 + 1.4f, x1 - 2, y1 - 1.4f, h * 0.36f, Vg.Col(96, 152, 82, 120));
        for (var i = 0; i < 9; i++)
            Tuft(v, x0 + 7 + (Rnd(i, 51) * (w - 14)), y0 + 7 + (Rnd(i, 52) * (h - 9)), 0.6f + (Rnd(i, 53) * 0.4f), t, i, i % 3 == 0 ? Vg.Col(92, 156, 78) : GrassDark);
        for (var i = 0; i < 3; i++)
        {
            var (x, y) = (x0 + (w * (0.2f + (i * 0.32f))), y0 + (h * (0.5f + (i % 2 * 0.3f))));
            v.Circle(x, y, 1.5f, Vg.Col(255, 255, 255, 220));
            v.Circle(x, y, 0.7f, Vg.Col(255, 214, 96));
        }

        void Rope(float y)
        {
            v.Curve(x0 + 3, y - 6, 0, y - 3.4f, x1 - 3, y - 6, Vg.Mix(L, Vg.Col(120, 90, 60), 0.4f), 1.9f);
            v.Curve(x0 + 3, y - 6, 0, y - 3.4f, x1 - 3, y - 6, Vg.Col(232, 210, 168), 1);
        }

        void Peg(float x, float y)
        {
            v.Line(x, y - 8.4f, x, y, L, 3.4f);
            v.Line(x, y - 7.8f, x, y - 0.4f, Plank, 2);
            v.Circle(x, y - 8.4f, 1.6f, Vg.Lighten(Plank, 0.24f), L, 0.8f);
        }

        Rope(y0 + 3);
        Peg(x0 + 3, y0 + 3);
        Peg(x1 - 3, y0 + 3);
        Rope(y1);
        Peg(x0 + 3, y1);
        Peg(x1 - 3, y1);
        Craft.Block(v, -8, -7.4f, 8, 7.4f, 2.4f, Vg.Col(216, 168, 114), 1.2f);
        Padlock(v, 0, 0.4f);
    }

    /// <summary>Candado dorado con su ojo de cerradura.</summary>
    private static void Padlock(Vg v, float x, float y)
    {
        v.Arc(x, y - 1.6f, 3, 3.6f, MathF.PI, MathF.Tau, L, 2.6f);
        v.Arc(x, y - 1.6f, 3, 3.6f, MathF.PI, MathF.Tau, Vg.Col(212, 216, 228), 1.3f);
        Craft.Round(v, x - 4.6f, y - 1.8f, x + 4.6f, y + 5, 1.4f, Vg.Darken(Craft.Gold, 0.16f), L, 1);
        Craft.Round(v, x - 4, y - 1.2f, x + 3.6f, y + 3.6f, 1.2f, Craft.Gold);
        v.Circle(x, y + 0.9f, 1, L);
        v.Line(x, y + 1, x, y + 3, L, 0.9f);
    }

    public static uint FertilizerColor(FertilizerDef f) => Vg.Col((int)(f.Sack >> 16) & 255, (int)(f.Sack >> 8) & 255, (int)f.Sack & 255);

    public static void Lock(Vg v, float x, float y, uint col)
    {
        v.Arc(x, y - 3, 3.5f, 4, MathF.PI, MathF.Tau, col, 1.6f);
        v.Rect(x - 5, y - 3, x + 5, y + 4, col);
    }

    // ---------------- Vallas ----------------

    /// <summary>La valla de atrás, de <paramref name="x0"/> a <paramref name="x1"/> con la base en <paramref name="y"/>.</summary>
    public static void Fence(Vg v, string? id, float x0, float x1, float y, float t, bool glow = true)
    {
        if (id == null)
            return;
        v.Rect(x0, y - 1, x1, y + 2, Vg.Col(46, 84, 46, 70));
        switch (id)
        {
            case "gdec_fence_white":
                PicketFence(v, x0, x1, y);
                break;
            case "gdec_fence_hedge":
                Hedge(v, x0, x1, y, t);
                break;
            case "gdec_fence_stone":
                StoneWall(v, x0, x1, y);
                break;
            case "gdec_fence_crystal":
                CrystalFence(v, x0, x1, y, t, glow);
                break;
            case "gdec_fence_pom":
                PomFence(v, x0, x1, y, t);
                break;
            case "gdec_fence_bamboo":
                BambooFence(v, x0, x1, y, t);
                break;
            case "gdec_fence_wood":
                RailFence(v, x0, x1, y);
                break;
        }

        // Hierba al pie, para que no parezca flotar.
        var i = 0;
        for (var x = x0 + 5; x < x1; x += 13, i++)
            Tuft(v, x + (Rnd(i, 61) * 6), y + 2, 0.42f + (Rnd(i, 62) * 0.34f), t, i, i % 3 == 0 ? GrassLight : GrassDark);
    }

    private static void RailFence(Vg v, float x0, float x1, float y)
    {
        var rail = Vg.Col(190, 134, 86);
        foreach (var yy in new[] { y - 17f, y - 9f })
        {
            v.Rect(x0, yy, x1, yy + 4, Vg.Darken(rail, 0.18f), L, 1.1f);
            v.Rect(x0, yy + 0.4f, x1, yy + 2.6f, rail);
            v.Line(x0, yy + 0.7f, x1, yy + 0.7f, Vg.Lighten(rail, 0.3f), 0.7f);
        }

        var i = 0;
        for (var x = x0 + 3; x < x1; x += 26, i++)
        {
            for (var k = 0; k < 2; k++)
            {
                var yy = y - 15 + (k * 8);
                v.Curve(x + 5, yy, x + 11, yy - 0.8f, x + 17, yy + 0.3f, Vg.Darken(rail, 0.3f), 0.7f);
                v.Ellipse(x + 19.6f, yy, 1.2f, 0.7f, Vg.Darken(rail, 0.36f));
            }

            Craft.Wood(v, x - 3.2f, y - 21, x + 3.2f, y + 1, Vg.Col(170, 116, 74), 1, true, 1.2f);
            v.Poly(new Vector2[] { new(x - 3.8f, y - 20.4f), new(x - 2, y - 23.6f), new(x + 2, y - 23.6f), new(x + 3.8f, y - 20.4f) }, Vg.Col(206, 152, 102), L, 1.1f);
            v.Circle(x, y - 15, 0.7f, Vg.Col(92, 66, 60));
            v.Circle(x, y - 7, 0.7f, Vg.Col(92, 66, 60));
            if (i % 4 == 1)
                Creeper(v, x, y, i);
        }
    }

    /// <summary>Enredadera con florecillas que sube por un poste.</summary>
    private static void Creeper(Vg v, float x, float y, int seed)
    {
        var green = Vg.Col(112, 178, 92);
        v.Curve(x - 4, y, x + 6, y - 8, x - 3, y - 14, Vg.Darken(green, 0.36f), 1.3f);
        v.Curve(x - 3, y - 14, x - 6, y - 19, x + 5, y - 20, Vg.Darken(green, 0.36f), 1.3f);
        Sprig(v, x, y - 5, 5, -0.4f, green);
        Sprig(v, x + 1, y - 9, 5, -2.5f, Vg.Lighten(green, 0.14f));
        Sprig(v, x - 3, y - 14, 5, -0.7f, green);
        Sprig(v, x - 2, y - 18, 4.6f, -2.7f, Vg.Lighten(green, 0.1f));
        var petal = (seed % 3) switch { 0 => Vg.Col(255, 170, 196), 1 => Vg.Col(196, 176, 255), _ => Vg.Col(255, 226, 130) };
        MogPainter.Blossom(v, x + 3.4f, y - 19.4f, 2.4f, petal, Craft.Gold, L);
        MogPainter.Blossom(v, x - 3.6f, y - 9, 2.1f, petal, Craft.Gold, L);
    }

    private static void PicketFence(Vg v, float x0, float x1, float y)
    {
        var white = Vg.Col(252, 250, 246);
        var shade = Vg.Col(214, 212, 222);
        var line = Vg.Col(126, 118, 140);
        foreach (var yy in new[] { y - 18f, y - 8f })
        {
            v.Rect(x0, yy, x1, yy + 3.4f, shade, line, 1);
            v.Rect(x0, yy + 0.4f, x1, yy + 1.8f, white);
        }

        var i = 0;
        for (var x = x0 + 4; x < x1; x += 11, i++)
        {
            Span<Vector2> p = stackalloc Vector2[] { new(x - 3.2f, y), new(x - 3.2f, y - 21), new(x - 2, y - 24.6f), new(x, y - 27), new(x + 2, y - 24.6f), new(x + 3.2f, y - 21), new(x + 3.2f, y) };
            v.Poly(p, white, line, 1.1f);
            v.Rect(x + 1.1f, y - 21, x + 2.7f, y - 0.5f, shade);
            v.Line(x - 1.7f, y - 20.6f, x - 1.7f, y - 3, Craft.White, 0.9f);
            v.Heart(x - 0.2f, y - 20.2f, 1.3f, Vg.Col(246, 158, 178));
            v.Circle(x, y - 16.3f, 0.6f, line);
            v.Circle(x, y - 6.3f, 0.6f, line);
            if (i % 5 == 2)
            {
                // Rosal que se enreda entre dos tablas.
                var g = Vg.Col(104, 168, 92);
                v.Curve(x - 6, y, x + 8, y - 6, x + 2, y - 15, Vg.Darken(g, 0.34f), 1.3f);
                v.Curve(x + 2, y - 15, x + 6, y - 21, x + 13, y - 17, Vg.Darken(g, 0.34f), 1.3f);
                Sprig(v, x + 2, y - 5, 5, -2.6f, g);
                Sprig(v, x + 5, y - 10, 5, -0.3f, Vg.Lighten(g, 0.14f));
                Sprig(v, x + 5, y - 19, 5, -1.7f, g);
                Sprig(v, x + 11, y - 18, 4.6f, 0.9f, g);
                Rose(v, x + 12, y - 18, 3.4f, Vg.Col(242, 96, 122));
                Rose(v, x + 1.6f, y - 14, 3, Vg.Col(255, 166, 184));
                Rose(v, x - 3, y - 5, 2.7f, Vg.Col(242, 96, 122));
            }
        }
    }

    /// <summary>Rosa redonda con la espiral de pétalos.</summary>
    private static void Rose(Vg v, float x, float y, float r, uint col)
    {
        v.Circle(x, y, r, Vg.Darken(col, 0.18f), L, 0.9f);
        v.Circle(x - (r * 0.12f), y - (r * 0.14f), r * 0.76f, col);
        v.Arc(x, y, r * 0.5f, r * 0.5f, 0.4f, 4.4f, Vg.Darken(col, 0.34f), 0.7f);
        v.Circle(x, y - (r * 0.05f), r * 0.2f, Vg.Darken(col, 0.4f));
        v.Arc(x, y, r * 0.72f, r * 0.72f, 3.3f, 5, Vg.Lighten(col, 0.6f), 0.7f);
    }

    /// <summary>Tulipán de tres picos con la base en (x, y).</summary>
    private static void Tulip(Vg v, float x, float y, float k, uint col)
    {
        ReadOnlySpan<Vector2> p = [new(x - (0.9f * k), y), new(x - (2.1f * k), y - (1.6f * k)), new(x - (2 * k), y - (4.2f * k)), new(x - (0.9f * k), y - (3 * k)), new(x, y - (4.8f * k)), new(x + (0.9f * k), y - (3 * k)), new(x + (2 * k), y - (4.2f * k)), new(x + (2.1f * k), y - (1.6f * k)), new(x + (0.9f * k), y)];
        v.Fan(new Vector2(x, y - (1.6f * k)), p, col, L, 0.8f);
        v.Curve(x - (1.3f * k), y - (1.2f * k), x - (1.4f * k), y - (2.4f * k), x - (1.3f * k), y - (3.2f * k), Vg.Lighten(col, 0.6f), 0.7f);
    }

    private static void Hedge(Vg v, float x0, float x1, float y, float t)
    {
        var green = Vg.Col(98, 166, 88);
        var line = Vg.Col(38, 74, 52);
        var n = (int)((x1 - x0) / 13) + 1;
        for (var pass = 0; pass < 3; pass++)
        {
            for (var i = 0; i <= n; i++)
            {
                var x = x0 + (i * 13);
                var r = 8.6f + (Rnd(i, 71) * 1.8f);
                var yy = y - 14.5f - (Rnd(i, 72) * 1.6f);
                if (pass == 0)
                    v.Circle(x, yy, r + 1.2f, line);
                else if (pass == 1)
                {
                    v.Circle(x, yy, r, Vg.Darken(green, 0.24f));
                    v.Rect(x - 7, yy, x + 7, y, Vg.Darken(green, 0.24f));
                }
                else
                {
                    v.Ellipse(x - 0.8f, yy - 1.2f, r * 0.84f, r * 0.8f, i % 2 == 0 ? green : Vg.Lighten(green, 0.05f));
                    v.Ellipse(x + 6, y - 6, 6, 4.4f, Vg.Darken(green, 0.1f));
                    v.Ellipse(x - 2.6f, yy - 4.4f, r * 0.36f, r * 0.22f, Vg.WithAlpha(Vg.Lighten(green, 0.4f), 0.8f));
                }
            }

            if (pass == 0)
                v.Rect(x0, y - 12, x1, y + 0.8f, line);
        }

        for (var i = 0; i < n * 5; i++)
        {
            var x = x0 + (Rnd(i, 73) * (x1 - x0));
            var yy = y - 2 - (Rnd(i, 74) * 17);
            var (s, c) = MathF.SinCos(Rnd(i, 75) * 6);
            v.Line(x - (c * 1.3f), yy - (s * 1.3f), x + (c * 1.3f), yy + (s * 1.3f), i % 2 == 0 ? Vg.Lighten(green, 0.32f) : Vg.Darken(green, 0.34f), 1.3f);
        }

        Span<uint> petals = [Vg.Col(255, 158, 190), Vg.Col(255, 250, 244), Vg.Col(206, 176, 255), Vg.Col(255, 222, 118)];
        for (var i = 0; i < n; i++)
        {
            var bob = MathF.Sin((t * 1.3f) + i) * 0.3f;
            MogPainter.Blossom(v, x0 + 6 + (i * 13) + (Rnd(i, 76) * 5), y - 5 - (Rnd(i, 77) * 14) + bob, 2.4f + (Rnd(i, 78) * 0.8f), petals[i % 4], Vg.Col(250, 184, 70), line, i);
        }
    }

    private static void StoneWall(Vg v, float x0, float x1, float y)
    {
        var line = Vg.Col(84, 80, 98);
        v.Rect(x0, y - 17, x1, y + 0.6f, Vg.Col(128, 124, 138), line, 1.2f);
        for (var row = 0; row < 3; row++)
        {
            var yy = y - (row * 5.6f);
            var x = x0 - (row * 6);
            for (var i = 0; x < x1; i++)
            {
                var w = 11 + (Rnd(i, row + 81) * 8);
                var col = Vg.Mix(Rock, i % 3 == 0 ? Vg.Col(206, 190, 172) : Vg.Col(160, 166, 186), Rnd(i, row + 84) * 0.7f);
                Craft.Round(v, x + 0.5f, yy - 5.2f, x + w - 0.5f, yy - 0.3f, 1.8f, Vg.Darken(col, 0.16f));
                Craft.Round(v, x + 0.9f, yy - 5, x + w - 1.3f, yy - 1.2f, 1.6f, col);
                v.Line(x + 2.8f, yy - 4.2f, x + (w * 0.55f), yy - 4.2f, Vg.Lighten(col, 0.4f), 0.8f);
                x += w;
            }
        }

        // Losas de arriba con musgo que cuelga y alguna flor.
        var j = 0;
        for (var x = x0; x < x1; x += 25, j++)
        {
            Craft.Round(v, x, y - 20.6f, x + 24.6f, y - 16.2f, 1.6f, Vg.Col(172, 168, 176), line, 1);
            Craft.Round(v, x + 0.6f, y - 20.2f, x + 23.6f, y - 18, 1.4f, Vg.Col(218, 214, 216));
            var moss = Vg.Col(138, 186, 98);
            if (j % 2 != 0)
                continue;
            for (var i = 0; i < 6; i++)
                v.Ellipse(x + 3 + (i * 3.4f), y - 20 + (i % 2 * 0.6f), 2.8f, 1.7f + (Rnd(i, j) * 1.4f), i % 2 == 0 ? moss : Vg.Darken(moss, 0.14f));
            if (j % 4 != 0)
                continue;
            var g = Vg.Col(98, 160, 84);
            v.Curve(x + 14, y - 20, x + 20, y - 14, x + 16, y - 5, Vg.Darken(g, 0.36f), 1.2f);
            for (var i = 0; i < 4; i++)
                Sprig(v, x + 17 + (i % 2) - (i * 0.3f), y - 17 + (i * 3.6f), 4.6f, i % 2 == 0 ? 0.5f : 2.7f, i % 2 == 0 ? g : Vg.Lighten(g, 0.16f));
            MogPainter.Blossom(v, x + 8, y - 22, 2.4f, Vg.Col(255, 246, 250), Craft.Gold, line);
        }
    }

    private static void CrystalFence(Vg v, float x0, float x1, float y, float t, bool glow)
    {
        var chain = Vg.Col(176, 190, 226);
        for (var x = x0 + 6; x < x1; x += 34)
        {
            for (var k = 0; k < 2; k++)
            {
                var yy = y - 13 + (k * 7);
                v.Curve(x, yy, x + 17, yy + 5, x + 34, yy, Vg.Mix(L, chain, 0.3f), 2.4f);
                v.Curve(x, yy, x + 17, yy + 5, x + 34, yy, Vg.Lighten(chain, 0.4f), 1.1f);
            }

            var tw = 0.5f + (0.5f * MathF.Sin((t * 2) + (x * 0.3f)));
            v.Star(x + 17, y - 10.6f, 1.6f + tw, Vg.Col(255, 255, 255, (int)(110 + (130 * tw))), 0.3f);
        }

        for (var x = x0 + 6; x < x1; x += 34)
        {
            var hue = 0.52f + (0.12f * MathF.Sin(x));
            var col = Vg.Hsv(hue, 0.46f, 1);
            var pulse = 0.5f + (0.5f * MathF.Sin((t * 2) + x));
            Craft.Block(v, x - 3.4f, y - 13, x + 3.4f, y, 1.2f, Vg.Col(150, 148, 180), 1.1f);
            Craft.Block(v, x - 4.8f, y - 3, x + 4.8f, y + 0.6f, 1, Vg.Col(170, 168, 198), 1);
            v.Circle(x, y - 21, 10, Vg.WithAlpha(col, 0.12f + (0.12f * pulse)));
            Shard(v, x - 3.4f, y - 12, 6, -0.42f, Vg.Darken(col, 0.1f));
            Shard(v, x + 3.4f, y - 12, 7, 0.4f, Vg.Darken(col, 0.06f));
            Shard(v, x, y - 12, 18, 0, col);
            Craft.Round(v, x - 4.4f, y - 14, x + 4.4f, y - 11.4f, 1, Craft.Gold, L, 0.9f);
            if (glow)
                ScenePainter.AddLight(v.P(x, y - 21), 3 * v.Scale, col);
        }
    }

    /// <summary>Punta de cristal tallada con la base en (x, y).</summary>
    private static void Shard(Vg v, float x, float y, float h, float turn, uint col)
    {
        var s = v.At(new Vector2(x, y), turn);
        var w = 1.6f + (h * 0.17f);
        s.Poly(new Vector2[] { new(-w * 0.7f, 0), new(-w, -h * 0.55f), new(0, -h), new(w, -h * 0.55f), new(w * 0.7f, 0) }, Vg.Darken(col, 0.18f), Vg.Mix(L, col, 0.35f), 1);
        s.Poly(new Vector2[] { new(-w * 0.55f, -0.6f), new(-w * 0.8f, -h * 0.54f), new(0, -h * 0.94f), new(w * 0.12f, -h * 0.5f), new(0, -0.6f) }, col);
        s.Poly(new Vector2[] { new(-w * 0.55f, -h * 0.5f), new(0, -h * 0.9f), new(-w * 0.12f, -h * 0.46f) }, Vg.Lighten(col, 0.62f));
        s.Line(-w * 0.34f, -h * 0.4f, -w * 0.28f, -h * 0.12f, Vg.Lighten(col, 0.6f), 0.8f);
    }

    /// <summary>Pompón mullido con brillo.</summary>
    private static void Pom(Vg v, float x, float y, float r, uint col, float thick = 1)
    {
        MogPainter.Fuzz(v, x, y, r * 0.86f, r * 0.86f, 9, r * 0.24f, x * 0.1f, Vg.Darken(col, 0.18f), L, thick);
        v.Circle(x - (r * 0.1f), y - (r * 0.12f), r * 0.74f, col);
        v.Circle(x - (r * 0.34f), y - (r * 0.38f), r * 0.24f, Vg.Lighten(col, 0.7f));
    }

    private static void PomFence(Vg v, float x0, float x1, float y, float t)
    {
        var cream = Vg.Col(255, 248, 236);
        var line = Vg.Col(140, 108, 116);
        v.Rect(x0, y - 12.6f, x1, y - 8.6f, Vg.Darken(cream, 0.12f), line, 1);
        v.Rect(x0, y - 12.2f, x1, y - 10.2f, cream);
        for (var x = x0 + 4; x < x1; x += 32)
        {
            // Cordón con bolitas colgando de poste a poste.
            v.Curve(x, y - 17, x + 16, y - 11, x + 32, y - 17, Vg.Col(226, 98, 124), 1.1f);
            for (var i = 1; i < 6; i++)
            {
                var k = i / 6f;
                var p = MogPainter.Quad(new Vector2(x, y - 17), new Vector2(x + 16, y - 11), new Vector2(x + 32, y - 17), k);
                v.Circle(p.X, p.Y + 1.8f + (MathF.Sin((t * 2) + i + x) * 0.3f), 1.5f, Vg.Hsv(((x * 0.013f) + (i * 0.17f) + 1) % 1, 0.45f, 1), line, 0.7f);
            }
        }

        for (var x = x0 + 4; x < x1; x += 16)
        {
            Craft.Round(v, x - 2.6f, y - 19, x + 2.6f, y + 0.4f, 1, Vg.Darken(cream, 0.12f), line, 1.1f);
            v.Rect(x - 2, y - 18.4f, x + 1.1f, y - 0.4f, cream);
            for (var k = 0; k < 3; k++)
                v.Line(x - 2.2f, y - 3 - (k * 5.6f), x + 2.2f, y - 5.4f - (k * 5.6f), Vg.Col(246, 150, 168), 1.1f);
            var hue = (((x * 0.021f) % 1) + 1) % 1;
            Pom(v, x, y - 22 + (MathF.Sin((t * 2) + x) * 0.6f), 4.4f, Vg.Hsv(hue, 0.46f, 1));
        }
    }

    private static void BambooFence(Vg v, float x0, float x1, float y, float t)
    {
        var cane = Vg.Col(176, 204, 108);
        var line = Vg.Col(66, 84, 48);
        void Rail(float yy)
        {
            v.Rect(x0, yy - 1.8f, x1, yy + 1.8f, Vg.Col(188, 162, 96), line, 1);
            v.Line(x0, yy - 0.7f, x1, yy - 0.7f, Vg.Col(226, 206, 146), 0.9f);
        }

        Rail(y - 15);
        Rail(y - 6);
        var i = 0;
        for (var x = x0 + 2; x < x1; x += 7, i++)
        {
            var top = y - 21.6f - (Rnd(i, 91) * 4.6f);
            var col = Vg.Mix(cane, Vg.Col(214, 206, 128), Rnd(i, 92) * 0.6f);
            v.Rect(x - 2.6f, top, x + 2.6f, y, col, line, 0.9f);
            v.Rect(x + 0.9f, top, x + 2.2f, y - 0.4f, Vg.Darken(col, 0.16f));
            v.Line(x - 1.4f, top + 1.4f, x - 1.4f, y - 1, Vg.Lighten(col, 0.45f), 0.8f);
            foreach (var k in new[] { 0.3f, 0.66f })
            {
                var yy = top + ((y - top) * (k + (Rnd(i, 93) * 0.12f)));
                v.Line(x - 2.8f, yy, x + 2.8f, yy, line, 1.4f);
                v.Line(x - 2.3f, yy - 0.9f, x + 2.3f, yy - 0.9f, Vg.Lighten(col, 0.3f), 0.7f);
            }

            v.Ellipse(x, top, 2.6f, 1.1f, Vg.Col(236, 236, 186), line, 0.9f);
            v.Ellipse(x, top, 1.3f, 0.5f, Vg.Col(120, 128, 76));
            if (i % 3 == 0)
            {
                foreach (var yy in new[] { y - 15, y - 6 })
                {
                    v.Line(x - 2.4f, yy - 2, x + 2.4f, yy + 2, Vg.Col(96, 62, 54), 1.3f);
                    v.Line(x - 2.4f, yy + 2, x + 2.4f, yy - 2, Vg.Col(120, 78, 64), 1.3f);
                }
            }

            if (i % 7 == 3)
            {
                var s = MathF.Sin((t * 1.2f) + i) * 0.1f;
                Sprig(v, x + 2, top + 4, 7, -0.5f + s, Vg.Col(120, 184, 88));
                Sprig(v, x + 2, top + 4, 6.4f, 0.2f + s, Vg.Col(146, 204, 104));
                Sprig(v, x + 2, top + 4, 6, -1.3f + s, Vg.Col(104, 168, 80));
            }
        }
    }

    // ---------------- Caminos ----------------

    /// <summary>El camino entre las dos filas de parcelas.</summary>
    public static void Path(Vg v, string? id, float x0, float x1, float y0, float y1, float t)
    {
        if (id == null)
            return;
        var flat = v;
        flat.Flat = true;
        Craft.Round(flat, x0 - 3, y0 + 1, x1 + 3, y1 + 2.4f, 8, Vg.Col(50, 88, 48, 80));
        switch (id)
        {
            case "gdec_path_stone":
                FlagPath(v, x0, x1, y0, y1);
                break;
            case "gdec_path_brick":
                BrickPath(v, x0, x1, y0, y1);
                break;
            case "gdec_path_flowers":
                DirtPath(v, x0, x1, y0 + 2.6f, y1 - 2.6f);
                FlowerRims(v, x0, x1, y0, y1, t);
                return;
            case "gdec_path_gold":
                GoldPath(v, x0, x1, y0, y1, t);
                break;
            case "gdec_path_wood":
                WoodPath(v, x0, x1, y0, y1);
                break;
            case "gdec_path_dirt":
                DirtPath(v, x0, x1, y0, y1);
                break;
        }

        var n = (int)((x1 - x0) / 24);
        for (var i = 0; i < n; i++)
        {
            Tuft(v, x0 + 8 + (i * 24) + (Rnd(i, 101) * 12), y0 + 1.6f, 0.44f + (Rnd(i, 102) * 0.2f), t, i);
            Tuft(v, x0 + (i * 24) + (Rnd(i, 103) * 14), y1 + 2.4f, 0.55f + (Rnd(i, 104) * 0.3f), t, i + 9, i % 2 == 0 ? GrassLight : GrassDark);
        }
    }

    private static void DirtPath(Vg v, float x0, float x1, float y0, float y1)
    {
        var dirt = Vg.Col(206, 164, 114);
        var h = y1 - y0;
        Craft.Round(v, x0 - 2, y0, x1 + 2, y1, 8, Vg.Darken(dirt, 0.26f), Vg.Mix(L, dirt, 0.45f), 1.1f);
        Craft.Round(v, x0, y0 + 1.6f, x1, y1 - 0.8f, 7, dirt);
        // Rodadas de carretilla.
        foreach (var k in new[] { 0.3f, 0.7f })
        {
            v.Line(x0 + 6, y0 + (h * k), x1 - 6, y0 + (h * k), Vg.Darken(dirt, 0.12f), 3);
            v.Line(x0 + 6, y0 + (h * k) + 1.6f, x1 - 6, y0 + (h * k) + 1.6f, Vg.Lighten(dirt, 0.2f), 0.8f);
        }

        var n = (int)((x1 - x0) / 9);
        for (var i = 0; i < n; i++)
        {
            var x = x0 + 5 + (Rnd(i, 111) * (x1 - x0 - 10));
            var y = y0 + 3.4f + (Rnd(i, 112) * (h - 6));
            if (i % 3 == 0)
                ScenePainter.Orb(v, x, y, 1.7f + Rnd(i, 113), 1.1f + (Rnd(i, 113) * 0.6f), i % 2 == 0 ? Rock : Vg.Col(222, 206, 184), 0.8f);
            else
                v.Ellipse(x, y, 1.5f, 0.7f, i % 2 == 0 ? Vg.Darken(dirt, 0.2f) : Vg.Lighten(dirt, 0.26f));
        }

        // Pisaditas de moogle.
        for (var i = 0; i < (x1 - x0) / 46; i++)
        {
            var (x, y) = (x0 + 26 + (i * 46), y0 + (h * 0.5f) + (i % 2 == 0 ? -1.6f : 1.6f));
            var print = Vg.WithAlpha(Vg.Darken(dirt, 0.3f), 0.55f);
            v.Ellipse(x, y, 2.6f, 1.5f, print);
            for (var k = -1; k <= 1; k++)
                v.Circle(x + 3.4f - MathF.Abs(k * 0.4f), y + (k * 1.2f), 0.6f, print);
        }
    }

    private static void FlagPath(Vg v, float x0, float x1, float y0, float y1)
    {
        var h = y1 - y0;
        Craft.Round(v, x0 - 1, y0 + 0.6f, x1 + 1, y1, 7, Vg.Col(120, 164, 92), Vg.Col(66, 104, 62), 1);
        Span<Vector2> p = stackalloc Vector2[8];
        Span<Vector2> q = stackalloc Vector2[8];
        for (var row = 0; row < 2; row++)
        {
            var x = x0 + 2 + (row * 7);
            for (var i = 0; x < x1 - 8; i++)
            {
                var w = MathF.Min(15 + (Rnd(i, row + 121) * 9), x1 - 1 - x);
                var (cx, cy) = (x + (w / 2), y0 + (h * (row == 0 ? 0.28f : 0.73f)) + (Rnd(i, row + 123) * 1.2f) - 0.4f);
                for (var k = 0; k < 8; k++)
                {
                    var (s, c) = MathF.SinCos((k * MathF.Tau / 8) + 0.39f);
                    var f = 0.96f + (Rnd((i * 8) + k, row + 125) * 0.14f);
                    p[k] = new Vector2(cx + (c * w * 0.5f * f), cy + (s * h * 0.225f * f));
                    q[k] = new Vector2(cx - 0.4f + (c * w * 0.45f * f), cy - 0.7f + (s * h * 0.185f * f));
                }

                var col = Vg.Mix(Vg.Col(206, 202, 204), i % 2 == 0 ? Vg.Col(178, 184, 200) : Vg.Col(222, 208, 190), Rnd(i, row + 127));
                v.Fan(new Vector2(cx, cy), p, Vg.Darken(col, 0.24f), Vg.Col(92, 88, 108), 1);
                v.Fan(new Vector2(cx, cy), q, col);
                v.Line(cx - (w * 0.26f), cy - (h * 0.11f), cx + (w * 0.08f), cy - (h * 0.12f), Vg.Lighten(col, 0.55f), 0.9f);
                if (i % 3 == 1)
                {
                    v.Line(cx + 1, cy - 1, cx + 4, cy + 1, Vg.Darken(col, 0.3f), 0.7f);
                    v.Line(cx + 4, cy + 1, cx + 4.6f, cy + 2.6f, Vg.Darken(col, 0.3f), 0.7f);
                }

                x += w + 1.6f;
            }
        }
    }

    private static void BrickPath(Vg v, float x0, float x1, float y0, float y1)
    {
        var brick = Vg.Col(214, 122, 92);
        var line = Vg.Col(116, 62, 58);
        Craft.Round(v, x0 - 2, y0, x1 + 2, y1 + 0.8f, 2, Vg.Col(150, 86, 74), line, 1.2f);
        const int rows = 4;
        var rh = (y1 - y0 - 1.4f) / rows;
        for (var r = 0; r < rows; r++)
        {
            var y = y0 + 0.8f + (r * rh);
            var i = 0;
            for (var x = x0 - 1 + (r % 2 * -6); x < x1 + 1; x += 12, i++)
            {
                var (a, b) = (MathF.Max(x + 0.4f, x0 - 1), MathF.Min(x + 11.6f, x1 + 1));
                if (b - a < 1.6f)
                    continue;
                var col = Vg.Mix(Rnd(i, r + 131) > 0.75f ? Vg.Col(236, 168, 120) : brick, Vg.Col(184, 92, 82), Rnd(i, r + 135) * 0.55f);
                v.Rect(a, y + 0.3f, b, y + rh - 0.4f, Vg.Darken(col, 0.16f));
                v.Rect(a, y + 0.3f, b - 0.5f, y + rh - 1.3f, col);
                v.Line(a + 1, y + 1, b - 3, y + 1, Vg.Lighten(col, 0.34f), 0.7f);
            }
        }
    }

    private static void FlowerRims(Vg v, float x0, float x1, float y0, float y1, float t)
    {
        Span<uint> petals = [Vg.Col(255, 146, 176), Vg.Col(255, 224, 112), Vg.Col(196, 168, 255), Vg.Col(255, 252, 246), Vg.Col(255, 172, 112), Vg.Col(150, 206, 255)];
        for (var side = 0; side < 2; side++)
        {
            var i = 0;
            var yy = side == 0 ? y0 + 2.6f : y1 + 1.4f;
            for (var x = x0 + 1; x < x1; x += 7.4f, i++)
            {
                var sway = MathF.Sin((t * 1.8f) + x) * 0.7f;
                var top = yy - 3.4f - (Rnd(i, side + 141) * 3);
                Tuft(v, x, yy + 0.6f, 0.5f, t, i, i % 2 == 0 ? GrassDark : Vg.Col(98, 164, 84));
                v.Line(x, yy, x + sway, top, GrassDark, 1.1f);
                var col = petals[(i + (side * 2)) % 6];
                if (i % 4 == 2)
                {
                    // Tulipán.
                    Tulip(v, x + sway, top + 1.2f, 1.15f, col);
                }
                else
                    MogPainter.Blossom(v, x + sway, top, 2.5f, col, Vg.Col(250, 184, 70), L, i);
            }
        }
    }

    private static void GoldPath(Vg v, float x0, float x1, float y0, float y1, float t)
    {
        var gold = Vg.Col(250, 212, 112);
        var line = Vg.Col(142, 96, 50);
        Craft.Round(v, x0 - 2, y0, x1 + 2, y1 + 0.8f, 2, Vg.Col(196, 142, 62), line, 1.3f);
        var rh = (y1 - y0 - 1.2f) / 2;
        for (var r = 0; r < 2; r++)
        {
            var y = y0 + 0.7f + (r * rh);
            var i = 0;
            for (var x = x0 - 1; x < x1 - 1; x += 16, i++)
            {
                var b = MathF.Min(x + 15.5f, x1 + 1);
                if (b - x < 4)
                    continue;
                var pale = (i + r) % 2 == 0;
                var col = pale ? Vg.Col(255, 240, 190) : gold;
                v.Rect(x + 0.4f, y + 0.3f, b, y + rh - 0.3f, Vg.Darken(col, 0.2f), Vg.WithAlpha(line, 0.6f), 0.7f);
                v.Rect(x + 1, y + 0.8f, b - 0.9f, y + rh - 1.6f, col);
                v.Line(x + 2, y + 1.6f, b - 5, y + 1.6f, Vg.Lighten(col, 0.7f), 0.9f);
                var (cx, cy) = ((x + b) / 2, y + (rh / 2) - 0.4f);
                if (pale)
                {
                    v.Circle(cx, cy, 2.2f, Vg.Col(240, 110, 124), line, 0.8f);
                    v.Circle(cx - 0.6f, cy - 0.7f, 0.7f, Vg.Col(255, 206, 210));
                }
                else
                    v.Star(cx, cy, 2.9f, Vg.Col(255, 246, 206));
            }
        }

        for (var x = x0 + 8; x < x1; x += 37)
        {
            var tw = MathF.Max(0, MathF.Sin((t * 1.7f) + x));
            if (tw > 0.05f)
                Glint(v, x, y0 + 5 + (MathF.Abs(MathF.Sin(x)) * (y1 - y0 - 10)), 3.6f * tw, Vg.Col(255, 255, 240, (int)(230 * tw)));
        }
    }

    /// <summary>Destello de cuatro puntas.</summary>
    internal static void Glint(Vg v, float x, float y, float r, uint col)
    {
        v.Poly(new Vector2[] { new(x - r, y), new(x, y - (r * 0.16f)), new(x + r, y), new(x, y + (r * 0.16f)) }, col);
        v.Poly(new Vector2[] { new(x, y - r), new(x + (r * 0.16f), y), new(x, y + r), new(x - (r * 0.16f), y) }, col);
    }

    private static void WoodPath(Vg v, float x0, float x1, float y0, float y1)
    {
        var line = Vg.Col(92, 58, 50);
        Craft.Round(v, x0 - 2, y0, x1 + 2, y1 + 1.6f, 1.6f, Vg.Col(120, 78, 56), line, 1.2f);
        var i = 0;
        for (var x = x0 - 1; x < x1 - 1; x += 11, i++)
        {
            var b = MathF.Min(x + 10.4f, x1 + 1);
            if (b - x < 3)
                continue;
            var col = Vg.Mix(Vg.Col(200, 146, 98), Vg.Col(170, 116, 78), Rnd(i, 151));
            v.Rect(x, y0 + 0.8f, b, y1 - 0.4f, Vg.Darken(col, 0.18f));
            v.Rect(x + 0.3f, y0 + 1, b - 1.2f, y1 - 1.6f, col);
            v.Line(x + 1.1f, y0 + 2, x + 1.1f, y1 - 3, Vg.Lighten(col, 0.34f), 0.8f);
            for (var k = 0; k < 2; k++)
                v.Curve(x + 3.4f + (k * 3), y0 + 4 + (Rnd(i, k + 152) * 4), x + 4.6f + (k * 3), (y0 + y1) / 2, x + 3.2f + (k * 3), y1 - 5, Vg.Darken(col, 0.24f), 0.7f);
            if (i % 4 == 1)
                v.Ellipse(x + 5, y0 + 9 + (Rnd(i, 154) * 5), 1.1f, 1.7f, Vg.Darken(col, 0.36f));
            foreach (var y in new[] { y0 + 3.2f, y1 - 3.6f })
            {
                v.Circle(x + 5, y, 0.9f, line);
                v.Circle(x + 4.8f, y - 0.2f, 0.4f, Vg.Col(226, 220, 220));
            }
        }
    }
}
