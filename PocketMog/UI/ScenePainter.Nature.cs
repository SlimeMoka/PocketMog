using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>Cielo, tierra, agua y plantas que comparten los fondos de la casa, el lago, los bosques y el huerto.</summary>
public static partial class ScenePainter
{
    /// <summary>Número fijo entre 0 y 1 para repartir detalles siempre igual.</summary>
    internal static float Rnd(int i, int k = 0)
    {
        var n = MathF.Sin((i * 12.9898f) + (k * 78.233f) + 1.7f) * 43758.547f;
        return n - MathF.Floor(n);
    }

    /// <summary>Contorno suave que pega con el color (los fondos van más suaves que los muebles y el moogle).</summary>
    internal static uint Ink(uint col) => Vg.Mix(Vg.Darken(col, 0.5f), Vg.Col(58, 36, 52), 0.35f);

    /// <summary>Pincel con el origen en (x, y).</summary>
    private static Vg Stand(Ctx c, float x, float y, float s = 1)
    {
        var v = c.Vg;
        v.Origin = c.P(x, y);
        v.Scale *= s;
        return v;
    }

    /// <summary>¿Se dibuja lo bastante grande como para que se vean los detalles finos? (En las miniaturas no.)</summary>
    private static bool Fine(Ctx c) => c.S > 0.42f;

    /// <summary>
    /// Pared de roca con la cresta que se le dé: caras de luz y de sombra, grietas y salientes, y una bruma al pie.
    /// </summary>
    private static void Crag(Ctx c, ReadOnlySpan<Vector2> crest, float bottom, uint rock, int seed) => Crag(c.Vg, crest, bottom, rock, seed);

    internal static void Crag(Vg v, ReadOnlySpan<Vector2> crest, float bottom, uint rock, int seed)
    {
        var (lit, dim) = (Vg.Mix(Vg.Lighten(rock, 0.24f), Vg.Col(255, 236, 206), 0.12f), Vg.Mix(Vg.Darken(rock, 0.3f), Vg.Col(60, 54, 110), 0.16f));
        var (x0, x1) = (crest[0].X, crest[^1].X);
        Span<Vector2> body = stackalloc Vector2[crest.Length + 2];
        crest.CopyTo(body);
        (body[^2], body[^1]) = (new Vector2(x1, bottom), new Vector2(x0, bottom));
        v.Fan(new Vector2((x0 + x1) / 2, bottom - 1), body, Vg.Mix(rock, dim, 0.5f));
        var cols = Math.Max(3, (int)((x1 - x0) / 17));
        const int rows = 5;
        Span<Vector2> net = stackalloc Vector2[(cols + 1) * (rows + 1)];
        for (var i = 0; i <= cols; i++)
        {
            var x = x0 + ((x1 - x0) * i / cols);
            var y = bottom;
            for (var j = 0; j + 1 < crest.Length; j++)
            {
                if (x >= crest[j].X && x <= crest[j + 1].X)
                    y = crest[j].Y + ((crest[j + 1].Y - crest[j].Y) * (x - crest[j].X) / MathF.Max(0.01f, crest[j + 1].X - crest[j].X));
            }

            for (var j = 0; j <= rows; j++)
            {
                var k = j / (float)rows;
                var loose = j is > 0 and < rows && i > 0 && i < cols ? 1 : 0;
                net[(i * (rows + 1)) + j] = new Vector2(x + ((Rnd(seed + (i * 7) + j, 201) - 0.5f) * 15 * loose), y + ((bottom - y) * Math.Clamp(k + ((Rnd(seed + (i * 5) + j, 203) - 0.5f) * 0.17f * loose), 0, 1)));
            }
        }

        // Facetas: cada una mira hacia un lado y coge más o menos luz.
        for (var i = 0; i < cols; i++)
        {
            for (var j = 0; j < rows; j++)
            {
                var (a, b, d, e) = (net[(i * (rows + 1)) + j], net[((i + 1) * (rows + 1)) + j], net[((i + 1) * (rows + 1)) + j + 1], net[(i * (rows + 1)) + j + 1]);
                uint Face(int half)
                {
                    var k = Rnd(seed + (i * 11) + (j * 3) + half, 205);
                    var t = 0.62f - (j * 0.09f) - (i / (float)cols * 0.24f) + ((k - 0.5f) * 0.6f);
                    return t > 0.5f ? Vg.Mix(rock, lit, MathF.Min(1, (t - 0.5f) * 2)) : Vg.Mix(rock, dim, MathF.Min(1, (0.5f - t) * 2));
                }

                var (f0, f1) = (Face(0), Face(1));
                v.Veil(a, b, d, d, f0, f0, Vg.Darken(f0, 0.08f), Vg.Darken(f0, 0.08f));
                v.Veil(a, d, e, e, f1, Vg.Darken(f1, 0.08f), Vg.Darken(f1, 0.08f), Vg.Darken(f1, 0.08f));
                if (Rnd(seed + (i * 3) + (j * 17), 207) > 0.6f)
                    v.Stroke(a.X, a.Y, (a.X + d.X) / 2, (a.Y + d.Y) / 2, d.X, d.Y, Vg.WithAlpha(dim, 0.55f), 1.1f, 0.1f);
                else if (Rnd(seed + (i * 5) + (j * 13), 209) > 0.6f)
                    v.Stroke(e.X, e.Y, (a.X + e.X) / 2, (a.Y + e.Y) / 2, a.X, a.Y, Vg.WithAlpha(Vg.Lighten(lit, 0.3f), 0.5f), 1, 0.1f);
            }
        }

        v.Outline(crest, Vg.Mix(Vg.Darken(rock, 0.55f), Vg.Col(50, 36, 70), 0.3f), 1.6f, false);
        var low = crest[0];
        foreach (var p in crest)
            low = p.Y < low.Y ? p : low;
        var haze = Vg.WithAlpha(Vg.Lighten(rock, 0.6f), 0.3f);
        v.Veil(new Vector2(crest[0].X, bottom - ((bottom - low.Y) * 0.3f)), new Vector2(crest[^1].X, bottom - ((bottom - low.Y) * 0.3f)), new Vector2(crest[^1].X, bottom), new Vector2(crest[0].X, bottom), haze & 0x00FFFFFF, haze & 0x00FFFFFF, haze, haze);
    }

    /// <summary>Bola con sombra y brillo.</summary>
    internal static void Orb(Vg v, float x, float y, float rx, float ry, uint col, float thick = 1.2f, uint line = 0)
    {
        if (Vg.Fine && v.Rich && rx * v.Scale > 9)
        {
            v.Ellipse(x, y, rx, ry, col, line == 0 ? Ink(col) : line, thick);
            v.Soft(x + (rx * 0.34f), y + (ry * 0.44f), rx * 0.5f, ry * 0.4f, Vg.Lighten(col, 0.4f), 0.45f);
            v.Soft(x - (rx * 0.32f), y - (ry * 0.4f), rx * 0.52f, ry * 0.42f, Vg.Lighten(col, 0.8f), 0.55f);
            v.At(new Vector2(x - (rx * 0.4f), y - (ry * 0.46f)), -0.6f).Ellipse(0, 0, rx * 0.22f, ry * 0.13f, Vg.Col(255, 255, 255, 235));
            v.Circle(x - (rx * 0.1f), y - (ry * 0.66f), rx * 0.055f, Vg.Col(255, 255, 255, 230));
            return;
        }

        v.Ellipse(x, y, rx, ry, Vg.Darken(col, 0.2f), line == 0 ? Ink(col) : line, thick);
        v.Ellipse(x - (rx * 0.08f), y - (ry * 0.1f), rx * 0.82f, ry * 0.8f, col);
        v.Ellipse(x - (rx * 0.36f), y - (ry * 0.44f), rx * 0.24f, ry * 0.18f, Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.75f));
    }

    /// <summary>Franja de terreno de lado a lado: el borde de arriba lo da <paramref name="top"/> y abajo llega a <paramref name="bottom"/>.</summary>
    private static void Strip(Ctx c, Func<float, float> top, float bottom, uint col, uint rim = 0, float thick = 1.6f)
    {
        var n = (int)(c.W / 9) + 1;
        var d = c.W / n;
        var pts = new Vector2[n + 1];
        for (var i = 0; i <= n; i++)
            pts[i] = new Vector2(i * d, top(i * d));
        var flags = c.Dl.Flags;
        c.Dl.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
        for (var i = 0; i < n; i++)
            c.Dl.AddQuadFilled(c.P(pts[i].X, pts[i].Y), c.P(pts[i + 1].X, pts[i + 1].Y), c.P(pts[i + 1].X, bottom), c.P(pts[i].X, bottom), col);
        c.Dl.Flags = flags;
        if (Vg.Fine && bottom > F * 0.2f)
        {
            // Un poco más claro en la cresta y con sombra al bajar.
            var (lit, dim) = (Vg.WithAlpha(Vg.Lighten(col, 0.34f), 0.5f), Vg.WithAlpha(Vg.Darken(col, 0.2f), 0.4f));
            for (var i = 0; i < n; i++)
            {
                var (a, b) = (pts[i], pts[i + 1]);
                var deep = MathF.Max(2, (bottom - MathF.Min(a.Y, b.Y)) * 0.5f);
                c.Vg.Veil(a, b, new Vector2(b.X, MathF.Min(bottom, b.Y + deep)), new Vector2(a.X, MathF.Min(bottom, a.Y + deep)), lit, lit, lit & 0x00FFFFFF, lit & 0x00FFFFFF);
                c.Vg.Veil(new Vector2(a.X, MathF.Min(bottom, a.Y + deep)), new Vector2(b.X, MathF.Min(bottom, b.Y + deep)), new Vector2(b.X, bottom), new Vector2(a.X, bottom), dim & 0x00FFFFFF, dim & 0x00FFFFFF, dim, dim);
            }
        }

        c.Vg.Outline(pts, rim == 0 ? col : rim, thick, false);
    }

    // ---------------- Cielo ----------------

    /// <summary>Cielo con su color de día, que se va al atardecer y a la noche, con sol, luna y estrellas.</summary>
    private static void Sky(Ctx c, uint dayTop, uint dayBottom, float horizon = F, float cloudy = 0, bool always = false)
    {
        var show = Math.Clamp(1 - (cloudy * 1.6f), 0, 1);
        var top = Vg.Mix(Vg.Mix(Vg.Col(14, 18, 52), dayTop, c.Day), Vg.Col(90, 80, 150), c.Dusk * 0.7f);
        var bottom = Vg.Mix(Vg.Mix(Vg.Col(40, 44, 96), dayBottom, c.Day), Vg.Col(250, 150, 100), c.Dusk * 0.8f);
        var mid = Vg.Mix(Vg.Mix(top, bottom, 0.45f), Vg.Col(236, 130, 150), c.Dusk * 0.4f);
        c.Grad(0, horizon * 0.52f, top, mid);
        c.Grad(horizon * 0.52f, horizon, mid, bottom);
        var v = c.Vg;

        // Estrellas; unas pocas, más grandes y con destello.
        var dark = always ? 1 : c.Night;
        if (dark > 0.05f)
        {
            for (var i = 0; i < 46; i++)
            {
                var x = Rnd(i, 3) * c.W;
                var y = 5 + (Rnd(i, 7) * horizon * 0.74f);
                var tw = 0.5f + (0.5f * MathF.Sin((c.T * (1.2f + Rnd(i))) + i));
                var col = i % 5 == 0 ? Vg.Col(255, 226, 190) : i % 5 == 1 ? Vg.Col(200, 220, 255) : Vg.Col(255, 255, 236);
                var a = (0.4f + (0.55f * tw)) * dark * show;
                if (i % 9 == 0)
                {
                    var r = 3 + (tw * 2.4f);
                    v.Line(x - r, y, x + r, y, Vg.WithAlpha(col, a * 0.7f), 0.9f);
                    v.Line(x, y - r, x, y + r, Vg.WithAlpha(col, a * 0.7f), 0.9f);
                    v.Circle(x, y, 1.5f, Vg.WithAlpha(col, a));
                }
                else
                {
                    v.Circle(x, y, 0.7f + (0.6f * Rnd(i, 1)), Vg.WithAlpha(col, a));
                }
            }
        }

        // Sol de día y luna de noche, cruzando el cielo con la hora (donde siempre es de noche, solo luna).
        var h = Hour;
        var day = h is > 5.5f and < 19.5f;
        var f = day ? (h - 5.5f) / 14f : ((h + 24 - 19.5f) % 24) / 10f;
        var sx = 30 + (f * (c.W - 60));
        var sy = horizon - 30 - (MathF.Sin(f * MathF.PI) * (horizon - 70));
        if (day && !always)
        {
            var sun = Vg.Mix(Vg.Col(255, 150, 80), Vg.Col(255, 230, 128), c.Day);
            if (Vg.Fine)
            {
                SunDisc(v, sx, sy, 17, sun, show, c.T);
                return;
            }

            v.Circle(sx, sy, 46, Vg.WithAlpha(sun, 0.09f * show));
            v.Circle(sx, sy, 34, Vg.WithAlpha(sun, 0.13f * show));
            v.Circle(sx, sy, 25, Vg.WithAlpha(sun, 0.26f * show));
            for (var i = 0; i < 8; i++)
            {
                var (s0, k0) = MathF.SinCos((c.T * 0.06f) + (i * MathF.PI / 4));
                var r = i % 2 == 0 ? 34 : 29;
                v.Tri(sx - (s0 * 4), sy + (k0 * 4), sx + (s0 * 4), sy - (k0 * 4), sx + (k0 * r), sy + (s0 * r), Vg.WithAlpha(sun, 0.24f * show));
            }

            v.Circle(sx, sy, 17, Vg.WithAlpha(Vg.Mix(sun, Vg.Col(255, 170, 70), 0.22f), show));
            v.Circle(sx - 0.8f, sy - 0.8f, 15, Vg.WithAlpha(sun, show));
            v.Circle(sx - 3.6f, sy - 4, 8.4f, Vg.WithAlpha(Vg.Lighten(sun, 0.5f), 0.7f * show));
        }
        else
        {
            var moon = Vg.Col(252, 246, 220);
            if (Vg.Fine)
            {
                v.Soft(sx, sy, 86, 86, Vg.Col(196, 210, 255), 0.26f * show);
                v.Soft(sx, sy, 34, 34, moon, 0.4f * show, 0.4f);
                var disc = v;
                disc.Flat = true;
                disc.Circle(sx, sy, 17, Vg.WithAlpha(Vg.Col(222, 214, 214), show));
                v.Soft(sx - 2.4f, sy - 2.4f, 16, 16, moon, show, 0.6f);
                foreach (var (mx, my, mr) in new[] { (4f, -6f, 3.4f), (-6f, 3f, 4f), (4f, 6f, 2.6f), (-3f, -8f, 1.8f), (9f, 1f, 1.8f), (-10f, -4f, 1.4f) })
                {
                    v.Soft(sx + mx, sy + my, mr * 1.1f, mr * 1.05f, Vg.Col(206, 196, 190), 0.8f * show, 0.6f);
                    v.Soft(sx + mx + 0.7f, sy + my + 0.8f, mr * 0.8f, mr * 0.7f, Vg.Col(246, 240, 222), 0.8f * show, 0.3f);
                }

                return;
            }

            v.Circle(sx, sy, 40, Vg.WithAlpha(moon, 0.06f * show));
            v.Circle(sx, sy, 27, Vg.WithAlpha(moon, 0.12f * show));
            v.Circle(sx, sy, 17, Vg.WithAlpha(Vg.Col(214, 206, 196), show));
            v.Circle(sx - 1.6f, sy - 1.2f, 15, Vg.WithAlpha(moon, show));
            foreach (var (mx, my, mr) in new[] { (4f, -6f, 3.4f), (-6f, 3f, 4f), (4f, 6f, 2.6f), (-3f, -8f, 1.8f), (9f, 1f, 1.8f) })
            {
                v.Circle(sx + mx, sy + my, mr, Vg.WithAlpha(Vg.Col(226, 216, 196), 0.85f * show));
                v.Circle(sx + mx + 0.5f, sy + my + 0.5f, mr * 0.72f, Vg.WithAlpha(Vg.Col(236, 228, 206), show));
            }
        }
    }

    /// <summary>Sol que deslumbra: halo que se deshace, rayos que respiran y el disco casi blanco por dentro.</summary>
    internal static void SunDisc(Vg v, float x, float y, float r, uint sun, float show, float t)
    {
        var u = r / 17;
        v.Soft(x, y, 92 * u, 92 * u, sun, 0.3f * show);
        v.Soft(x, y, 48 * u, 48 * u, Vg.Lighten(sun, 0.3f), 0.55f * show, 0.2f);
        for (var i = 0; i < 12; i++)
        {
            var (s0, k0) = MathF.SinCos((t * 0.05f) + (i * MathF.PI / 6));
            var far = ((i % 2 == 0 ? 52 : 38) + (3 * MathF.Sin((t * 0.9f) + (i * 1.7f)))) * u;
            var (tip, side) = (new Vector2(x + (k0 * far), y + (s0 * far)), new Vector2(-s0, k0) * 5 * u);
            var glow = Vg.WithAlpha(Vg.Lighten(sun, 0.4f), 0.4f * show);
            v.Veil(new Vector2(x, y) - side, new Vector2(x, y) + side, tip, tip, glow, glow, glow & 0x00FFFFFF, glow & 0x00FFFFFF);
        }

        var disc = v;
        disc.Flat = true;
        disc.Circle(x, y, r, Vg.WithAlpha(Vg.Mix(sun, Vg.Col(255, 176, 70), 0.3f), show));
        v.Soft(x, y, r * 0.98f, r * 0.98f, Vg.Mix(sun, Vg.Col(255, 246, 190), 0.6f), show, 0.45f);
        v.Soft(x - (3 * u), y - (3.4f * u), 9 * u, 9 * u, Vg.Col(255, 255, 240), 0.9f * show, 0.2f);
    }

    /// <summary>Nubes de algodón con volumen, que cruzan despacio.</summary>
    private static void Clouds(Ctx c, float y, uint col, float speed = 1)
    {
        var a = ((col >> 24) & 0xFF) / 255f;
        var behind = Vg.Mix(Vg.Mix(Vg.Col(62, 68, 122), Vg.Col(180, 214, 246), c.Day), Vg.Col(226, 150, 150), c.Dusk * 0.7f);
        var light = Vg.Mix(col | 0xFF000000, Vg.Col(255, 208, 180), c.Dusk * 0.55f);
        light = Vg.Mix(behind, light, 0.3f + (0.7f * a));
        var low = Vg.Mix(light, Vg.Mix(Vg.Col(120, 140, 200), Vg.Col(206, 110, 140), c.Dusk), 0.26f);
        for (var i = 0; i < 4; i++)
        {
            var far = i == 3;
            var k = far ? 0.55f : 0.9f + (i % 2 * 0.3f);
            var x = (((c.T * (far ? 3 : 6 + (i * 2)) * speed) + (i * 160) + (far ? 60 : 0)) % (c.W + 140)) - 70;
            var v = Stand(c, x, far ? y - 14 : y + (i * 26), k);
            var bob = MathF.Sin((c.T * 0.5f) + i) * 0.8f;
            ReadOnlySpan<Vector3> p = [new(-25, 2, 8), new(-13, -3, 11), new(3, -8 + bob, 14), new(17, -2, 10.6f), new(28, 3, 7)];
            foreach (var q in p)
                v.Circle(q.X, q.Y, q.Z, low);
            v.Rect(-27, 2, 29, 9.4f, low);
            v.Ellipse(1, 9, 30, 2.6f, low);
            foreach (var q in p)
                v.Circle(q.X - (q.Z * 0.1f), q.Y - (q.Z * 0.18f), q.Z * 0.82f, light);
            v.Rect(-22, 0, 22, 4, light);
            v.Curve(-20, 5, -10, 8, 0, 5.4f, Vg.WithAlpha(light, 0.9f), 1.6f);
            v.Arc(3, -8 + bob, 9.6f, 9.6f, -2.5f, -1.2f, Vg.WithAlpha(Vg.Lighten(light, (col & 0xFF) < 160 ? 0.16f : 0.8f), 0.9f), 2);
        }
    }

    private static void Snow(Ctx c, int n = 40)
    {
        for (var i = 0; i < n; i++)
        {
            var speed = 18 + (i % 5 * 6);
            var y = ((c.T * speed) + (i * 37)) % H;
            var x = ((i * 47) % c.W) + (MathF.Sin((c.T * 0.8f) + i) * 8);
            if (i % 8 == 0 && Fine(c))
            {
                // Un copo de verdad, de los que se ven de cerca.
                var v = Stand(c, x, y);
                for (var k = 0; k < 3; k++)
                {
                    var (s, o) = MathF.SinCos((c.T * 0.5f) + i + (k * MathF.PI / 3));
                    v.Line(-o * 3.4f, -s * 3.4f, o * 3.4f, s * 3.4f, Vg.Col(255, 255, 255, 235), 0.9f);
                }

                v.Circle(0, 0, 1.1f, Vg.Col(255, 255, 255));
            }
            else
            {
                c.Vg.Circle(x, y, 1.2f + (i % 3 * 0.6f), Vg.Col(255, 255, 255, i % 3 == 0 ? 170 : 225));
            }
        }
    }

    private static void Petals(Ctx c, uint col, int n = 22)
    {
        for (var i = 0; i < n; i++)
        {
            var y = ((c.T * (14 + (i % 4 * 5))) + (i * 41)) % H;
            var x = ((i * 59) + (c.T * 10)) % c.W;
            var e = c.Vg;
            e.Origin = c.P(x + (MathF.Sin((c.T * 1.5f) + i) * 10), y);
            e.Rotation = (c.T * 2) + i;
            var flat = 0.5f + (0.5f * MathF.Abs(MathF.Sin((c.T * 1.3f) + i)));
            e.Ellipse(0, 0, 3, 1.9f * flat, i % 3 == 0 ? Vg.Darken(col, 0.08f) : col);
            e.Line(-2.2f, 0, 0.6f, 0, Vg.Lighten(col, 0.5f), 0.7f);
        }
    }

    // ---------------- Agua ----------------

    private static void Sea(Ctx c, float y0, float y1, uint col)
    {
        var deep = Vg.Mix(Vg.Col(20, 30, 70), col, 0.35f + (0.65f * c.Day));
        deep = Vg.Mix(deep, Vg.Col(190, 110, 130), c.Dusk * 0.25f);
        c.Grad(y0, y1, Vg.Lighten(deep, 0.3f), deep);
        var v = c.Vg;
        v.Line(0, y0, c.W, y0, Vg.Lighten(deep, 0.55f), 1.2f);

        // Camino de brillos bajo el sol o la luna.
        var f = Hour is > 5.5f and < 19.5f ? (Hour - 5.5f) / 14f : ((Hour + 24 - 19.5f) % 24) / 10f;
        var sx = 30 + (f * (c.W - 60));
        var glow = Hour is > 5.5f and < 19.5f ? Vg.Mix(Vg.Col(255, 190, 130), Vg.Col(255, 252, 226), c.Day) : Vg.Col(236, 236, 250);
        var span = y1 - y0;
        for (var i = 0; i < 12; i++)
        {
            var k = (i + 0.5f) / 12;
            var half = (4 + (k * 15)) * (0.6f + (0.4f * MathF.Sin((c.T * 2.4f) + (i * 1.9f))));
            var x = sx + (MathF.Sin((c.T * 1.1f) + (i * 2.3f)) * 5 * k);
            v.Line(x - half, y0 + 1.5f + (k * (span - 3)), x + half, y0 + 1.5f + (k * (span - 3)), Vg.WithAlpha(glow, 0.5f), 1.4f);
        }

        // Olitas con su cresta: más grandes cuanto más cerca.
        var n = (int)(c.W * span / 900) + 8;
        for (var i = 0; i < n; i++)
        {
            var k = Rnd(i, 4);
            var x = ((Rnd(i, 9) * c.W) + (c.T * (2 + (4 * k)))) % (c.W + 20) - 10;
            var y = y0 + 4 + (k * (span - 7)) + (MathF.Sin((c.T * 1.8f) + i) * 0.8f);
            var r = 4 + (k * 7);
            var a = 0.35f + (0.35f * MathF.Sin((c.T * 1.4f) + (i * 1.3f)));
            v.Curve(x - r, y, x - (r * 0.4f), y - 2.2f, x, y, Vg.WithAlpha(Vg.Lighten(deep, 0.7f), 0.35f + a), 1.3f);
            v.Curve(x, y, x + (r * 0.4f), y - 2.2f, x + r, y, Vg.WithAlpha(Vg.Lighten(deep, 0.7f), 0.35f + a), 1.3f);
        }
    }

    /// <summary>Espuma que va y viene en la orilla.</summary>
    private static void Surf(Ctx c, float y, uint wet)
    {
        var tide = MathF.Sin(c.T * 0.7f);
        Strip(c, x => y - 4 + (tide * 2.4f) + (MathF.Sin((x * 0.045f) + (c.T * 0.4f)) * 2.2f), y + 7, wet, Vg.Col(255, 255, 255, 235), 3);
        for (var i = 0; i < 26; i++)
        {
            var x = Rnd(i, 2) * c.W;
            var yy = y - 3 + (tide * 2.4f) + (MathF.Sin((x * 0.045f) + (c.T * 0.4f)) * 2.2f);
            c.Vg.Circle(x, yy + (Rnd(i, 5) * 3), 0.8f + (Rnd(i) * 1.1f), Vg.Col(255, 255, 255, 220));
        }
    }

    /// <summary>Cascada: chorros, espuma abajo y neblina.</summary>
    private static void Waterfall(Ctx c, float x, float top, float bottom, float w)
    {
        var v = c.Vg;
        var deep = Vg.Col(120, 190, 226);
        v.Rect(x - (w / 2), top, x + (w / 2), bottom, deep);
        for (var i = 0; i < 7; i++)
        {
            var sx = x - (w / 2) + ((i + 0.5f) * w / 7);
            v.Line(sx, top + 1, sx, bottom, i % 2 == 0 ? Vg.Col(176, 222, 244) : Vg.Col(146, 208, 238), w / 9);
            for (var k = 0; k < 4; k++)
            {
                var fall = ((c.T * (0.75f + (i % 3 * 0.12f))) + (k * 0.25f) + (i * 0.37f)) % 1;
                var y0 = top + (fall * (bottom - top));
                v.Line(sx, y0, sx, MathF.Min(bottom, y0 + 12), Vg.Col(255, 255, 255, 200), 1.3f);
            }
        }

        v.Curve(x - (w / 2), top, x, top - 4, x + (w / 2), top, Vg.Col(240, 252, 255), 3);
        for (var i = 0; i < 9; i++)
        {
            var k = i / 8f;
            var r = 4 + (2 * MathF.Sin((c.T * 4) + i));
            v.Circle(x + ((k - 0.5f) * w * 1.5f), bottom - 1 + (i % 2 * 2), r, Vg.Col(246, 253, 255, 210));
        }
    }

    // ---------------- Montes y suelos ----------------

    /// <summary>Lomas en dos planos, con el borde iluminado, sombras suaves y arbolitos a lo lejos.</summary>
    private static void Hills(Ctx c, float baseY, uint back, uint front, float r = 80)
    {
        var top = baseY + 30 - r;
        var far = Vg.Mix(back, Vg.Mix(Vg.Col(120, 140, 190), Vg.Col(196, 222, 244), c.Day), 0.4f);
        float Far(float x) => top + 4 + (r * 0.16f * (1 + MathF.Sin((x * 0.016f) + 1.2f) + (0.5f * MathF.Sin((x * 0.037f) + 0.4f))));
        float Mid(float x) => top + (r * 0.3f) + (r * 0.15f * (MathF.Sin((x * 0.013f) + 3.6f) + (0.45f * MathF.Sin((x * 0.031f) + 2))));
        Strip(c, Far, baseY, far, Vg.Lighten(far, 0.25f));
        for (var i = 0; i < 9 && r > 50; i++)
        {
            var x = (Rnd(i, 21) * c.W * 0.96f) + 6;
            var y = Far(x);
            var k = 3 + (Rnd(i, 22) * 2.4f);
            c.Vg.Ellipse(x, y - k, k * 0.8f, k * 1.3f, Vg.Darken(far, 0.12f));
        }

        Strip(c, Mid, baseY, back, Vg.Lighten(back, 0.3f), 2);
        for (var i = 0; i < 5; i++)
        {
            var x = (c.W * (0.05f + (i * 0.25f))) + (i % 2 * 20);
            var rr = r * (0.82f + (i % 3 * 0.12f));
            var col = i % 2 == 0 ? Vg.Mix(back, front, 0.35f) : front;
            var y = baseY + (rr * 0.42f);
            c.Dl.PushClipRect(c.Min, new Vector2(c.Max.X, c.Min.Y + (baseY * c.S)), true);
            c.Vg.Ellipse(x, y, rr * 1.35f, rr, Vg.Darken(col, 0.12f), Vg.Lighten(col, 0.28f), 1.8f);
            c.Vg.Ellipse(x - (rr * 0.12f), y + 3, rr * 1.18f, rr * 0.94f, col);
            for (var k = 0; k < 7; k++)
            {
                var a = -2.5f + (Rnd((i * 7) + k, 5) * 1.9f);
                var d = 0.55f + (0.35f * Rnd((i * 7) + k, 6));
                var (px, py) = (x + (MathF.Cos(a) * rr * 1.3f * d), y + (MathF.Sin(a) * rr * d));
                c.Vg.Curve(px - 3, py, px - 1, py - 2.6f, px + 0.6f, py, Vg.WithAlpha(Vg.Lighten(col, 0.35f), 0.7f), 1.1f);
                c.Vg.Curve(px + 0.6f, py, px + 2, py - 2.6f, px + 4, py, Vg.WithAlpha(Vg.Darken(col, 0.22f), 0.6f), 1.1f);
            }

            c.Dl.PopClipRect();
        }
    }

    /// <summary>Pradera desde la altura <paramref name="y"/> hasta abajo: hierba con luces, matas y, si se quiere, flores.</summary>
    private static void Meadow(Ctx c, float y, uint col, int flowers = 0, int tufts = 26)
    {
        var v = c.Vg;
        c.Grad(y, H, Vg.Lighten(col, 0.1f), Vg.Darken(col, 0.12f));
        for (var i = 0; i < 9; i++)
        {
            var px = Rnd(i, 11) * c.W;
            var py = y + 10 + (Rnd(i, 12) * (H - y - 14));
            v.Ellipse(px, py, 34 + (Rnd(i, 13) * 34), 3.4f + (Rnd(i, 14) * 4), i % 2 == 0 ? Vg.WithAlpha(Vg.Lighten(col, 0.3f), 0.35f) : Vg.WithAlpha(Vg.Darken(col, 0.24f), 0.25f));
        }

        // Borde de hierba contra el fondo.
        if (Fine(c))
        {
            var n = (int)(c.W / 5);
            for (var i = 0; i < n; i++)
            {
                var x = (i + Rnd(i)) * 5;
                var h = 3 + (Rnd(i, 2) * 4);
                v.Tri(x - 1.8f, y + 1.4f, x + 1.8f, y + 1.4f, x + (Rnd(i, 3) * 3) - 1.5f, y - h, i % 3 == 0 ? Vg.Lighten(col, 0.24f) : Vg.Lighten(col, 0.08f));
            }
        }

        for (var i = 0; i < tufts; i++)
        {
            var k = Rnd(i, 32);
            var py = y + 9 + (k * (H - y - 12));
            Tuft(c, Rnd(i, 31) * c.W, py, 0.7f + (k * 0.5f), i % 2 == 0 ? Vg.Lighten(col, 0.3f) : Vg.Darken(col, 0.26f), i);
        }

        Span<uint> petals = [Vg.Col(255, 236, 120), Vg.Col(255, 160, 196), Vg.Col(255, 255, 255), Vg.Col(196, 160, 250)];
        for (var i = 0; i < flowers; i++)
        {
            var k = Rnd(i, 42);
            Bloom(c, Rnd(i, 41) * c.W, y + 6 + (k * (H - y - 16)), 1.7f + (k * 1.2f), petals[i % 4]);
        }
    }

    /// <summary>Nieve blanda con montoncitos, sombras azules y destellos.</summary>
    private static void SnowField(Ctx c, float y)
    {
        var v = c.Vg;
        c.Grad(y, H, Vg.Col(250, 252, 255), Vg.Col(222, 232, 248));
        Strip(c, x => y - 3 + (MathF.Sin(x * 0.03f) * 2.4f) + (MathF.Sin((x * 0.071f) + 2) * 1.4f), y + 4, Vg.Col(250, 252, 255), Vg.Col(255, 255, 255), 2);
        for (var i = 0; i < 8; i++)
        {
            var x = Rnd(i, 51) * c.W;
            var py = y + 14 + (Rnd(i, 52) * (H - y - 20));
            var r = 26 + (Rnd(i, 53) * 30);
            v.Ellipse(x, py + 2, r, 5.4f, Vg.Col(196, 212, 238, 120));
            v.Ellipse(x - 2, py, r * 0.95f, 4.6f, Vg.Col(252, 254, 255));
        }

        for (var i = 0; i < 12; i++)
        {
            var tw = MathF.Sin((c.T * 1.8f) + (i * 2.1f));
            if (tw > 0.2f)
                v.Star(Rnd(i, 61) * c.W, y + 8 + (Rnd(i, 62) * (H - y - 14)), 1.2f + (tw * 1.8f), Vg.Col(255, 255, 255, (int)(255 * tw)), i);
        }
    }

    /// <summary>Huellas de pompones en la nieve o la arena, que cruzan en diagonal.</summary>
    private static void Prints(Ctx c, float x0, float y0, float x1, float y1, int n, uint col)
    {
        for (var i = 0; i < n; i++)
        {
            var k = i / (n - 1f);
            var x = x0 + ((x1 - x0) * k);
            var y = y0 + ((y1 - y0) * k) + (i % 2 * 5);
            c.Vg.Ellipse(x, y, 3.4f, 1.9f, col);
            c.Vg.Circle(x + 3, y - 1.8f, 0.9f, col);
            c.Vg.Circle(x + 4.4f, y, 0.9f, col);
            c.Vg.Circle(x + 3, y + 1.6f, 0.9f, col);
        }
    }

    /// <summary>Arena con ondas del viento, granos y piedrecitas.</summary>
    private static void SandField(Ctx c, float y, uint col)
    {
        var v = c.Vg;
        c.Grad(y, H, Vg.Lighten(col, 0.14f), Vg.Darken(col, 0.09f));
        for (var i = 0; i < 22; i++)
        {
            var k = Rnd(i, 71);
            var x = Rnd(i, 72) * c.W;
            var py = y + 8 + (k * (H - y - 12));
            var r = 13 + (k * 20);
            v.Curve(x - r, py, x - (r * 0.3f), py - 3.4f, x + (r * 0.2f), py, Vg.WithAlpha(Vg.Darken(col, 0.2f), 0.55f), 1.2f);
            v.Curve(x - r, py + 1.6f, x - (r * 0.3f), py - 1.8f, x + (r * 0.2f), py + 1.6f, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.7f), 1.1f);
        }

        for (var i = 0; i < 30; i++)
            v.Circle(Rnd(i, 73) * c.W, y + 5 + (Rnd(i, 74) * (H - y - 8)), 0.7f + (Rnd(i, 75) * 0.6f), i % 2 == 0 ? Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.7f) : Vg.WithAlpha(Vg.Lighten(col, 0.6f), 0.9f));
        for (var i = 0; i < 6; i++)
            Orb(v, Rnd(i, 76) * c.W, y + 9 + (Rnd(i, 77) * (H - y - 16)), 2.6f + (Rnd(i) * 1.6f), 1.9f, Vg.Mix(col, Vg.Col(150, 130, 120), 0.5f), 0.8f);
    }

    /// <summary>Dónde cae un punto de la pared (x) a la profundidad <paramref name="y"/> del suelo: las líneas se abren hacia quien mira.</summary>
    private static float Deep(Ctx c, float x, float y) => (c.W / 2) + ((x - (c.W / 2)) * (1 + (0.42f * (y - F) / (H - F))));

    /// <summary>Filas del suelo: cada una más ancha que la anterior.</summary>
    private static readonly float[] Rows = { F, F + 8, F + 18.5f, F + 32, F + 49, F + 70, H + 2 };

    private static void Tile(Ctx c, float x0, float x1, float y0, float y1, uint col)
        => c.Dl.AddQuadFilled(c.P(Deep(c, x0, y0), y0), c.P(Deep(c, x1, y0), y0), c.P(Deep(c, x1, y1), y1), c.P(Deep(c, x0, y1), y1), col);

    /// <summary>Adoquines o losas al aire libre, en perspectiva, a matajunta y cada una de su tono.</summary>
    private static void Paving(Ctx c, uint col, float step = 34, bool grass = false)
    {
        var v = c.Vg;
        var seam = Vg.Darken(col, 0.26f);
        c.Band(F, H, seam);
        for (var r = 0; r < Rows.Length - 1; r++)
        {
            var (y0, y1) = (Rows[r], Rows[r + 1]);
            var gap = 0.5f + (r * 0.13f);
            var n = 0;
            for (var x = -(r % 2 * step * 0.5f); x < c.W; x += step, n++)
            {
                var k = Rnd((r * 40) + n, 81);
                var tone = k < 0.5f ? Vg.Darken(col, k * 0.14f) : Vg.Lighten(col, (k - 0.5f) * 0.24f);
                Tile(c, x + gap, x + step - gap, y0 + gap, y1 - gap, tone);
                if (!Fine(c))
                    continue;
                v.Line(Deep(c, x + 2.4f, y0), y0 + gap + 0.7f, Deep(c, x + step - 3, y0), y0 + gap + 0.7f, Vg.WithAlpha(Vg.Lighten(tone, 0.5f), 0.55f), 0.9f);
                if (k > 0.86f)
                {
                    var cx = Deep(c, x + (step * 0.5f), y0);
                    v.Curve(cx, y0 + gap, cx + 4, (y0 + y1) / 2, cx - 1, y1 - gap - 1, Vg.WithAlpha(seam, 0.8f), 0.9f);
                }

                if (grass && k is > 0.3f and < 0.46f)
                    Tuft(c, Deep(c, x, y1), y1 + 1, 0.6f, Vg.Col(110, 160, 92), n);
            }
        }

        c.Grad(F, F + 12, Vg.Col(40, 30, 50, 50), Vg.Col(40, 30, 50, 0));
    }

    /// <summary>Muelle o cubierta: tablas de lado a lado, con clavos y vetas.</summary>
    private static void Boards(Ctx c, uint col)
    {
        var v = c.Vg;
        var seam = Vg.Darken(col, 0.42f);
        c.Band(F, H, seam);
        for (var r = 0; r < Rows.Length - 1; r++)
        {
            var (y0, y1) = (Rows[r], Rows[r + 1]);
            var step = c.W / 3.3f;
            var n = 0;
            for (var x = -(Rnd(r, 91) * step); x < c.W * 1.05f; x += step, n++)
            {
                var k = Rnd((r * 9) + n, 92);
                var tone = k < 0.5f ? Vg.Darken(col, k * 0.22f) : Vg.Lighten(col, (k - 0.5f) * 0.22f);
                Tile(c, x + 0.7f, x + step - 0.7f, y0 + 0.7f, y1 - 0.4f, tone);
                var (a, b) = (Deep(c, x, y0), Deep(c, x + step, y0));
                v.Line(a + 1, y0 + 1.3f, b - 1, y0 + 1.3f, Vg.WithAlpha(Vg.Lighten(tone, 0.4f), 0.7f), 1);
                if (!Fine(c))
                    continue;
                for (var g = 1; g < 2 + (r / 2); g++)
                {
                    var gy = y0 + ((y1 - y0) * g / (2 + (r / 2f)));
                    var gx = a + ((b - a) * (0.1f + (0.3f * Rnd((r * 9) + n, g))));
                    v.Curve(gx, gy, gx + 24, gy + 1.6f, gx + 34 + (40 * k), gy, Vg.WithAlpha(Vg.Darken(tone, 0.34f), 0.8f), 0.9f);
                }

                foreach (var nx in new[] { a + 4, b - 4 })
                    v.Circle(nx, (y0 + y1) / 2, 1.1f, Vg.WithAlpha(seam, 0.9f));
            }
        }

        c.Grad(F, F + 12, Vg.Col(40, 24, 30, 60), Vg.Col(40, 24, 30, 0));
    }

    // ---------------- Árboles y plantas ----------------

    /// <summary>Árbol a lo lejos: matas suaves sin contorno, teñidas por el aire.</summary>
    private static void DistantTree(Ctx c, float x, float y, float h, float r, uint col, int seed) => DistantTree(c.Vg, x, y, h, r, col, seed);

    internal static void DistantTree(Vg v, float x, float y, float h, float r, uint col, int seed)
    {
        var trunk = Vg.Darken(Vg.Mix(col, Vg.Col(120, 90, 100), 0.4f), 0.16f);
        v.Stroke(x, y + 2, x + (r * 0.08f), y - (h * 0.4f), x, y - h, trunk, r * 0.3f, 0.8f);
        v.Stroke(x, y - (h * 0.5f), x + (r * 0.1f), y - (h * 0.7f), x + (r * 0.55f), y - (h * 0.9f), trunk, r * 0.14f, 0.6f);
        var whole = new Vector3(x, y - h, r * 1.25f);
        var (hi, low) = (Vg.Lighten(col, 0.24f), Vg.Mix(Vg.Darken(col, 0.2f), Vg.Col(70, 80, 140), 0.14f));
        ReadOnlySpan<Vector3> puffs = [new(-0.7f, 0.34f, 0.56f), new(0.72f, 0.3f, 0.58f), new(0.04f, 0.4f, 0.6f), new(-0.42f, -0.24f, 0.58f), new(0.44f, -0.28f, 0.56f), new(0, -0.62f, 0.52f)];
        foreach (var p in puffs)
        {
            var j = Rnd(seed, (int)(p.X * 20) + 90) * 0.16f;
            v.Clump(x + ((p.X + j) * r), y - h + ((p.Y - j) * r), p.Z * r * (0.92f + j), 0.92f, seed + (p.X * 9), whole, hi, col, low);
        }
    }

    /// <summary>Copa frondosa: matas de borde ondulado con la luz de arriba a la izquierda, hojas sueltas y sombras entre ellas.</summary>
    internal static void Leaves(Vg v, float x, float y, float r, float squash, uint leaf, int seed, float t, uint line)
    {
        var sway = MathF.Sin((t * 0.9f) + seed) * r * 0.025f;
        x += sway;
        ReadOnlySpan<Vector3> puffs = [new(-0.72f, 0.2f, 0.42f), new(0.72f, 0.18f, 0.43f), new(-0.34f, 0.44f, 0.42f), new(0.36f, 0.45f, 0.42f), new(-0.52f, -0.34f, 0.44f), new(0.54f, -0.36f, 0.44f), new(0.02f, 0.06f, 0.56f), new(0.02f, -0.6f, 0.46f), new(-0.3f, -0.18f, 0.4f), new(0.34f, -0.1f, 0.36f)];
        var px = r * v.Scale;
        var hi = Vg.Mix(Vg.Lighten(leaf, 0.34f), Vg.Col(255, 246, 170), 0.16f);
        var low = Vg.Mix(Vg.Darken(leaf, 0.4f), Vg.Col(44, 50, 104), 0.2f);
        var whole = new Vector3(x, y, r);
        var rim = MathF.Max(0.9f, r * 0.032f);
        if (line != 0)
        {
            for (var i = 0; i < 8; i++)
                v.Clump(x + (puffs[i].X * r), y + (puffs[i].Y * r * squash), (puffs[i].Z * r) + rim, squash, seed + i, whole, line, line, line);
        }

        for (var i = 0; i < puffs.Length; i++)
        {
            var p = puffs[i];
            if (px < 9 && i > 7)
                break;
            var (cx, cy, cr) = (x + (p.X * r), y + (p.Y * r * squash), p.Z * r);
            if (i > 5 && px > 9)
                v.Soft(cx + (cr * 0.12f), cy + (cr * 0.26f), cr * 1.16f, cr * 1.12f * squash, low, 0.62f, 0.62f);
            v.Clump(cx, cy, cr, squash, seed + i, whole, hi, leaf, low);
        }

        if (px < 15)
            return;

        // Hojas: claras donde da el sol, y ribetes oscuros por debajo de cada mata.
        var dark = Vg.WithAlpha(low, 0.6f);
        var tip = Vg.Mix(hi, Vg.Col(255, 255, 226), 0.3f);
        for (var i = 0; i < puffs.Length; i++)
        {
            var p = puffs[i];
            var (cx, cy, cr) = (x + (p.X * r), y + (p.Y * r * squash), p.Z * r);
            var k = MathF.Min(5, cr * 0.26f);
            for (var j = 0; j < 3; j++)
            {
                var a = -2.5f + (j * 0.62f) + (Rnd((seed * 7) + (i * 3) + j, 7) * 0.4f);
                var (s, c) = MathF.SinCos(a);
                var d = cr * (0.42f + (0.34f * Rnd((seed * 5) + (i * 3) + j, 9)));
                var (hx, hy) = (cx + (c * d), cy + (s * d * squash));
                v.Stroke(hx - (k * 0.7f), hy + (k * 0.34f), hx - (k * 0.1f), hy - (k * 0.5f), hx + (k * 0.6f), hy + (k * 0.14f), Vg.WithAlpha(tip, p.Y > 0.15f ? 0.34f : 0.8f), k * 0.42f, 0.1f);
                var (s2, c2) = MathF.SinCos(0.3f + (j * 0.8f));
                var (gx, gy) = (cx + (c2 * cr * 0.66f), cy + (s2 * cr * 0.66f * squash));
                if (j < 2)
                    v.Stroke(gx - (k * 0.7f), gy - (k * 0.2f), gx, gy + (k * 0.6f), gx + (k * 0.7f), gy - (k * 0.3f), dark, k * 0.3f, 0.1f);
            }
        }
    }

    /// <summary>Copa redonda con contorno, sombra, luces y hojitas.</summary>
    internal static void Foliage(Vg v, float x, float y, float r, uint leaf, int seed, float t, uint line = 0)
    {
        if (Vg.Fine && !v.Flat)
        {
            Leaves(v, x, y, r, 1, leaf, seed, t, line == 0 ? Vg.Mix(Vg.Darken(leaf, 0.58f), Vg.Col(44, 34, 60), 0.35f) : line);
            return;
        }

        line = line == 0 ? Vg.Mix(Vg.Darken(leaf, 0.46f), Vg.Col(40, 60, 60), 0.3f) : line;
        var sway = MathF.Sin((t * 0.9f) + seed) * r * 0.025f;
        ReadOnlySpan<Vector3> puffs = [new(-0.74f, 0.14f, 0.42f), new(0.74f, 0.12f, 0.44f), new(-0.36f, 0.4f, 0.42f), new(0.38f, 0.42f, 0.42f), new(-0.5f, -0.38f, 0.46f), new(0.5f, -0.4f, 0.46f), new(0, -0.62f, 0.46f), new(0, 0, 0.7f)];
        var shade = Vg.Darken(leaf, 0.24f);
        var rim = MathF.Max(0.9f, r * 0.03f);
        foreach (var p in puffs)
            v.Circle(x + (p.X * r) + sway, y + (p.Y * r), (p.Z * r) + rim, line);
        foreach (var p in puffs)
            v.Circle(x + (p.X * r) + sway, y + (p.Y * r), p.Z * r, shade);
        for (var i = 0; i < puffs.Length; i++)
        {
            var p = puffs[i];
            v.Circle(x + ((p.X - 0.05f) * r) + sway, y + ((p.Y - 0.1f) * r), p.Z * r * 0.86f, p.Y > 0.05f ? Vg.Mix(leaf, shade, 0.3f) : leaf);
        }

        ReadOnlySpan<Vector3> glow = [new(-0.58f, -0.56f, 0.24f), new(0.4f, -0.6f, 0.25f), new(-0.1f, -0.86f, 0.24f), new(-0.2f, -0.18f, 0.28f), new(0.66f, -0.06f, 0.18f)];
        foreach (var p in glow)
            v.Circle(x + (p.X * r) + sway, y + (p.Y * r), p.Z * r, Vg.WithAlpha(Vg.Lighten(leaf, 0.26f), 0.75f));
        if (r * v.Scale < 15)
            return;
        var n = r > 34 ? 26 : 14;
        for (var i = 0; i < n; i++)
        {
            var a = (i * 2.4f) + seed;
            var d = r * (0.2f + (0.8f * ((i * 0.618f) % 1)));
            var e = v.At(new Vector2(x + (MathF.Cos(a) * d) + sway, y + (MathF.Sin(a) * d * 0.9f) - (r * 0.06f)), a + 0.7f);
            var k = MathF.Min(4.4f, r * 0.12f);
            e.Ellipse(0, 0, k, k * 0.44f, i % 3 != 0 ? Vg.WithAlpha(Vg.Lighten(leaf, 0.42f), 0.8f) : Vg.WithAlpha(line, 0.42f));
        }
    }

    /// <summary>Tronco con raíces, vetas y dos ramas; de (0, 0) hacia arriba.</summary>
    internal static void Bole(Vg v, float h, float w, uint bark)
    {
        var line = Ink(bark);
        ReadOnlySpan<Vector2> p = [new(-w * 2.3f, 1), new(-w * 1.15f, -h * 0.13f), new(-w * 0.8f, -h * 0.55f), new(-w * 0.9f, -h), new(w * 0.9f, -h), new(w * 0.8f, -h * 0.55f), new(w * 1.15f, -h * 0.13f), new(w * 2.3f, 1), new(w * 0.7f, 0), new(0, 2), new(-w * 0.7f, 0)];
        v.Fan(new Vector2(0, -h * 0.4f), p, bark, line, MathF.Max(1.1f, w * 0.16f));
        ReadOnlySpan<Vector2> s = [new(w * 0.2f, -h), new(w * 0.78f, -h), new(w * 0.7f, -h * 0.55f), new(w * 1.05f, -h * 0.12f), new(w * 2, 0), new(w * 0.6f, -1)];
        v.Fan(new Vector2(w * 0.5f, -h * 0.4f), s, Vg.Darken(bark, 0.2f));
        if (w * v.Scale < 3)
            return;
        var vein = Vg.WithAlpha(Vg.Darken(bark, 0.42f), 0.8f);
        for (var i = 0; i < 4; i++)
        {
            var k = -0.5f + (i * 0.3f);
            v.Curve(k * w, -h * (0.95f - (i % 2 * 0.2f)), (k + 0.14f) * w, -h * 0.5f, k * w * 1.6f, -h * (0.08f + (i % 2 * 0.14f)), vein, 1);
        }

        v.Ellipse(-w * 0.1f, -h * 0.46f, w * 0.26f, w * 0.4f, Vg.Darken(bark, 0.5f), Vg.Darken(bark, 0.3f), 1);
        v.Curve(-w * 0.62f, -h * 0.9f, -w * 0.58f, -h * 0.5f, -w * 0.86f, -h * 0.14f, Vg.WithAlpha(Vg.Lighten(bark, 0.4f), 0.7f), MathF.Max(1, w * 0.12f));
    }

    private static void Tree(Ctx c, float x, float y, float size, uint leaf, uint trunk)
    {
        var v = Stand(c, x, y);
        if (size > 30)
            v.Ellipse(0, 1.5f, size * 0.46f, size * 0.05f, Vg.Col(30, 40, 40, 60));
        var w = size * 0.1f;
        v.Curve(-w * 0.3f, -size * 0.5f, -size * 0.16f, -size * 0.62f, -size * 0.36f, -size * 0.8f, Ink(trunk), (w * 0.8f) + 2);
        v.Curve(w * 0.3f, -size * 0.52f, size * 0.16f, -size * 0.62f, size * 0.36f, -size * 0.8f, Ink(trunk), (w * 0.8f) + 2);
        v.Curve(-w * 0.3f, -size * 0.5f, -size * 0.16f, -size * 0.62f, -size * 0.36f, -size * 0.8f, trunk, w * 0.8f);
        v.Curve(w * 0.3f, -size * 0.52f, size * 0.16f, -size * 0.62f, size * 0.36f, -size * 0.8f, Vg.Darken(trunk, 0.15f), w * 0.8f);
        Bole(v, size * 0.8f, w, trunk);
        var seed = (int)x;
        Foliage(v, -size * 0.42f, -size * 0.8f, size * 0.32f, Vg.Darken(leaf, 0.1f), seed, c.T);
        Foliage(v, size * 0.43f, -size * 0.78f, size * 0.33f, Vg.Darken(leaf, 0.06f), seed + 1, c.T);
        Foliage(v, 0, -size * 1.05f, size * 0.46f, leaf, seed + 2, c.T);
    }

    private static void Pine(Ctx c, float x, float y, float size, uint leaf, bool snow) => FirTree(c, x, y + 8, size * 1.14f, leaf, true, snow);

    private static void Palm(Ctx c, float x, float y, float h) => GreatPalm(c, x, y, h * 1.06f, x < c.W / 2 ? 1 : -1);

    private static void Cactus(Ctx c, float x, float y) => BigCactus(c, x, y);

    /// <summary>Cerezo en flor: tronco retorcido, copa de flores y pétalos en el suelo.</summary>
    private static void Sakura(Ctx c, float x, float y, float size)
    {
        var v = Stand(c, x, y);
        var bark = Vg.Col(112, 76, 70);
        var line = Ink(bark);
        var pink = Vg.Col(252, 184, 208);
        var ink = Vg.Col(196, 104, 142);
        var s = size;
        v.Ellipse(0, 2, s * 0.5f, s * 0.055f, Vg.Col(60, 30, 50, 55));
        for (var pass = 0; pass < 2; pass++)
        {
            var col = pass == 0 ? line : bark;
            var o = pass == 0 ? 2.2f : 0;
            v.Curve(0, 0, -s * 0.12f, -s * 0.34f, s * 0.02f, -s * 0.66f, col, (s * 0.12f) + o);
            v.Curve(-s * 0.05f, -s * 0.36f, -s * 0.22f, -s * 0.44f, -s * 0.4f, -s * 0.7f, col, (s * 0.06f) + o);
            v.Curve(-s * 0.02f, -s * 0.46f, s * 0.16f, -s * 0.5f, s * 0.4f, -s * 0.72f, col, (s * 0.055f) + o);
            v.Tri(-s * 0.13f, 1, s * 0.13f, 1, -s * 0.02f, -s * 0.2f, bark, pass == 0 ? line : 0, 1.4f);
        }

        v.Curve(-s * 0.02f, -s * 0.06f, -s * 0.11f, -s * 0.34f, 0, -s * 0.6f, Vg.Lighten(bark, 0.24f), s * 0.022f);
        for (var i = 0; i < 3 && s > 40; i++)
            v.Line(-s * 0.08f, -s * (0.2f + (i * 0.1f)), s * 0.01f, -s * (0.21f + (i * 0.1f)), Vg.Darken(bark, 0.4f), 1);
        Foliage(v, -s * 0.46f, -s * 0.74f, s * 0.3f, Vg.Darken(pink, 0.05f), 1, c.T, ink);
        Foliage(v, s * 0.46f, -s * 0.76f, s * 0.32f, Vg.Mix(pink, Vg.Col(255, 206, 224), 0.5f), 2, c.T, ink);
        Foliage(v, s * 0.06f, -s * 0.6f, s * 0.24f, Vg.Darken(pink, 0.09f), 4, c.T, ink);
        Foliage(v, 0, -s * 0.98f, s * 0.42f, pink, 3, c.T, ink);
        for (var i = 0; i < 15 && s > 34; i++)
        {
            var a = i * 2.4f;
            var d = s * 0.72f * MathF.Sqrt((i + 0.5f) / 15);
            MogPainter.Blossom(v, MathF.Cos(a) * d, (-s * 0.82f) + (MathF.Sin(a) * d * 0.55f), s * 0.034f, Vg.Col(255, 240, 246), Vg.Col(240, 120, 150), Vg.WithAlpha(ink, 0.6f), i);
        }

        for (var i = 0; i < 10; i++)
            v.Ellipse((Rnd(i, 5) - 0.5f) * s * 1.1f, 1 + (Rnd(i, 6) * 5), 1.9f, 1, Vg.WithAlpha(pink, 0.9f));
    }

    private static void Bamboo(Ctx c, float x, float y, int n)
    {
        for (var i = 0; i < n; i++)
            Cane(c, x - 20 + (i * 11), y + (i % 2 * 3), 130 + (i * 37 % 60), 5.4f, i % 2 == 0 ? Vg.Col(126, 178, 92) : Vg.Col(104, 156, 80), i + (int)x, true);
        for (var i = 0; i < n; i++)
            Tuft(c, x - 22 + (i * 12), y + 4, 1, Vg.Col(96, 146, 78), i);
    }

    private static void Mushrooms(Ctx c, float x, float y)
    {
        Toadstool(c, x + 26, y + 1, 13, 7, Vg.Col(216, 82, 78), 0);
        Toadstool(c, x, y, 17, 9.4f, Vg.Col(222, 84, 76), 1);
        Toadstool(c, x + 14, y + 4, 11, 6.6f, Vg.Col(236, 160, 82), 4);
        Tuft(c, x - 8, y + 3, 0.8f, Vg.Col(84, 142, 74), 3);
        Tuft(c, x + 34, y + 4, 0.8f, Vg.Col(96, 156, 82), 5);
    }

    private static void Fern(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        for (var i = 0; i < 7; i++)
        {
            var order = i % 2 == 0 ? 3 - (i / 2) : -3 + (i / 2);
            var sway = MathF.Sin((c.T * 1.1f) + order) * 1.5f;
            var tip = new Vector2((order * 9.6f) + sway, -24 + (Math.Abs(order) * 5.4f));
            var mid = new Vector2(order * 4.6f, -21 + (Math.Abs(order) * 1.4f));
            var col = i % 2 == 0 ? Vg.Col(84, 150, 80) : Vg.Col(104, 174, 92);
            v.Curve(0, 0, mid.X, mid.Y, tip.X, tip.Y, Vg.Darken(col, 0.36f), 2.2f);
            for (var k = 2; k < 9; k++)
            {
                var u = k / 9f;
                var p = Vector2.Lerp(Vector2.Lerp(Vector2.Zero, mid, u), Vector2.Lerp(mid, tip, u), u);
                var len = 5.6f * (1.1f - u);
                foreach (var s in new[] { -1, 1 })
                    v.At(p, MathF.Atan2(tip.Y - mid.Y, tip.X - mid.X) + (s * 1.05f)).Ellipse(len * 0.7f, 0, len, 1.3f, col);
            }

            v.Curve(0, 0, mid.X, mid.Y, tip.X, tip.Y, Vg.Lighten(col, 0.3f), 1);
        }
    }

    /// <summary>Mata de lavanda en fila.</summary>
    private static void LavenderRow(Ctx c, float x0, float x1, float y)
    {
        var v = c.Vg;
        var step = Fine(c) ? 6.4f : 10;
        var i = 0;
        for (var x = x0 + 4; x < x1; x += step, i++)
        {
            var sway = MathF.Sin((c.T * 1.4f) + (x * 0.2f)) * 1.8f;
            var h = 15 + (Rnd(i, 8) * 11);
            var yy = y + (i % 3 * 2);
            v.Curve(x, yy, x, yy - (h * 0.5f), x + sway, yy - h, i % 2 == 0 ? Vg.Col(98, 150, 92) : Vg.Col(122, 172, 104), 1.4f);
            v.Curve(x, yy - 2, x - 3, yy - 6, x - 5, yy - 9, Vg.Col(112, 162, 100), 1.3f);
            for (var k = 0; k < 5; k++)
            {
                var kx = x + (sway * (0.7f + (k * 0.1f)));
                var ky = yy - h + 5 - (k * 2.8f);
                var r = 2.7f - (k * 0.3f);
                v.Circle(kx - 1.1f, ky, r, Vg.Col(136, 98, 202));
                v.Circle(kx + 0.9f, ky - 0.4f, r * 0.9f, k % 2 == 0 ? Vg.Col(170, 130, 230) : Vg.Col(190, 156, 242));
            }
        }
    }

    /// <summary>Arbusto redondo con pompones rojos.</summary>
    private static void PomBush(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        v.Ellipse(0, 1, 28, 4, Vg.Col(30, 60, 40, 60));
        Foliage(v, -13, -9, 11, Vg.Col(104, 178, 104), 1, c.T);
        Foliage(v, 13, -9, 11, Vg.Col(108, 182, 106), 2, c.T);
        Foliage(v, 0, -13, 14, Vg.Col(122, 194, 114), 3, c.T);
        for (var i = 0; i < 6; i++)
            Orb(v, -19 + (i * 7.6f), -9 - (i % 2 * 9) + (MathF.Sin((c.T * 2) + i) * 0.8f), 3.7f, 3.7f, Vg.Col(236, 78, 76), 0.9f);
    }

    private static void Starfish(Ctx c, float x, float y, uint col)
    {
        var v = Stand(c, x, y);
        v.Rotation = 0.3f;
        v.Star(0.6f, 1, 9.4f, Vg.WithAlpha(Ink(col), 0.35f));
        v.Star(0, 0, 9.2f, Ink(col));
        v.Star(0, 0, 7.6f, col);
        for (var i = 0; i < 5; i++)
        {
            var (s, k) = MathF.SinCos((i * MathF.Tau / 5) - (MathF.PI / 2));
            v.Circle(k * 2.4f, s * 2.4f, 0.8f, Vg.Lighten(col, 0.5f));
            v.Circle(k * 4.6f, s * 4.6f, 0.6f, Vg.Lighten(col, 0.5f));
        }
    }

    private static void Shell(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var pink = Vg.Col(255, 212, 204);
        var line = Ink(pink);
        Span<Vector2> p = stackalloc Vector2[13];
        for (var i = 0; i < 11; i++)
        {
            var (s, k) = MathF.SinCos(MathF.PI + (i * MathF.PI / 10));
            var r = 9 + (i % 2 * 0.9f);
            p[i] = new Vector2(k * r, (s * r) + 2);
        }

        p[11] = new Vector2(3, 6);
        p[12] = new Vector2(-3, 6);
        v.Poly(p, pink, line, 1.2f);
        for (var i = -2; i <= 2; i++)
            v.Line(i * 0.9f, 5, i * 3.6f, -5.4f + (Math.Abs(i) * 1.4f), Vg.Col(232, 156, 156), 1);
        v.Curve(-6, -1, -4, -5, 0, -5.6f, Vg.Col(255, 246, 240), 1.3f);
    }

    /// <summary>Estrella fugaz que cruza el cielo cada pocos segundos.</summary>
    private static void ShootingStar(Ctx c, float phase)
    {
        var k = ((c.T + phase) % 7f) / 1.1f;
        if (k > 1)
            return;
        var x = 120 + (k * 260) + (phase * 20);
        var y = 24 + (k * 66);
        var a = MathF.Sin(k * MathF.PI);
        for (var i = 0; i < 5; i++)
            c.Vg.Line(x - (46 - (i * 9)), y - (12 - (i * 2.4f)), x, y, Vg.Col(255, 250, 215, (int)(56 * a)), 0.8f + (i * 0.5f));
        c.Vg.Star(x, y, 5, Vg.Col(255, 255, 240, (int)(255 * a)), c.T * 3);
    }

    /// <summary>Luciérnagas o polvillo de luz que van a su aire.</summary>
    private static void Fireflies(Ctx c, int n, float y0, float y1, uint col)
    {
        for (var i = 0; i < n; i++)
        {
            var a = (c.T * (0.24f + (Rnd(i) * 0.14f))) + (i * 2.1f);
            c.Light((Rnd(i, 3) * c.W) + (MathF.Sin(a) * 26), y0 + (Rnd(i, 4) * (y1 - y0)) + (MathF.Cos(a * 1.4f) * 18), 1.3f + (0.8f * MathF.Abs(MathF.Sin(a * 3))), col);
        }
    }

    // ---------------- Cristales ----------------

    private static void Crystal(Ctx c, float x, float y, float h, float hue, int seed)
    {
        var glow = 0.6f + (0.4f * MathF.Sin((c.T * 1.5f) + seed));
        var col = Vg.Hsv(hue % 1f, 0.42f, 0.8f + (0.2f * glow));
        var v = Stand(c, x, y);
        var r = 4 + (h * 0.1f);
        v.Rotation = (Rnd(seed, 17) - 0.5f) * 0.1f;
        v.Ellipse(0, 0, r * 1.9f, r * 0.42f, Vg.WithAlpha(col, 0.35f));
        Gem(v, r, h + (r * 1.6f), col);
        if (h > 26)
        {
            var side = seed % 2 == 0 ? 1 : -1;
            Gem(v.At(new Vector2(side * r * 1.15f, 1), side * 0.3f), r * 0.55f, h * 0.44f, Vg.Hsv((hue + 0.05f) % 1f, 0.4f, 0.92f));
            Gem(v.At(new Vector2(-side * r * 1.1f, 1.4f), -side * 0.38f), r * 0.45f, h * 0.3f, Vg.Hsv((hue + 0.95f) % 1f, 0.4f, 0.9f));
        }

        c.Light(x, y - (h * 0.8f), 2 + (h * 0.02f), col);
    }

    /// <summary>Cristal tallado de tres caras, de (0, 0) hacia arriba.</summary>
    private static void Gem(Vg v, float r, float h, uint col)
    {
        var cut = MathF.Min(h * 0.3f, r * 1.9f);
        var top = -h;
        var m = r * 0.24f;
        v.Poly(new Vector2[] { new(-r, 0), new(-r, top + cut), new(0, top), new(r, top + (cut * 1.12f)), new(r, 0), new(0, r * 0.34f) }, col, Vg.Mix(Vg.Darken(col, 0.36f), Vg.Col(90, 80, 160), 0.4f), MathF.Max(1, r * 0.12f));
        v.Poly(new Vector2[] { new(-r + 0.7f, 0), new(-r + 0.7f, top + cut), new(-m, top + (cut * 0.9f)), new(-m, r * 0.24f) }, Vg.Lighten(col, 0.34f));
        v.Poly(new Vector2[] { new(m * 2, r * 0.2f), new(m * 2, top + cut), new(r - 0.7f, top + (cut * 1.12f)), new(r - 0.7f, 0) }, Vg.Darken(col, 0.16f));
        v.Tri(-r + 1, top + cut, -m, top + (cut * 0.9f), 0, top + 1, Vg.Lighten(col, 0.6f));
        v.Line(-r * 0.62f, -h * 0.12f, -r * 0.62f, top + (cut * 1.5f), Vg.Col(255, 255, 255, 190), MathF.Max(0.9f, r * 0.14f));
        v.Line(m, top + (cut * 1.1f), m, -h * 0.1f, Vg.Col(255, 255, 255, 80), 1);
    }

    private static void Stalactite(Ctx c, float x, float h, uint col)
    {
        var v = Stand(c, x, 0);
        void Spike(float sx, float w, float len)
        {
            v.Tri(sx - w, 0, sx + w, 0, sx + (w * 0.1f), len, col, Vg.Darken(col, 0.3f), 1.2f);
            v.Tri(sx - w + 1, 0, sx - (w * 0.2f), 0, sx, len - 2, Vg.Lighten(col, 0.16f));
            v.Tri(sx + (w * 0.4f), 0, sx + w - 1, 0, sx + (w * 0.12f), len - 2, Vg.Darken(col, 0.18f));
            for (var i = 1; i < 4; i++)
                v.Curve(sx - (w * (1 - (i * 0.24f))), len * i * 0.24f, sx, (len * i * 0.24f) + 3, sx + (w * (1 - (i * 0.24f))), len * i * 0.24f, Vg.WithAlpha(Vg.Lighten(col, 0.3f), 0.5f), 1);
        }

        Spike(17, 8, h * 0.6f);
        Spike(-15, 6, h * 0.42f);
        Spike(0, 13, h);
        var drop = ((c.T * 0.3f) + (x * 0.013f)) % 1;
        v.Ellipse(1, h + (drop * drop * 120), 1.1f, 1.8f, Vg.Col(200, 226, 255, (int)(200 * (1 - drop))));
    }

    // ---------------- Animalitos ----------------

    private static void Butterfly(Ctx c, float x, float y, uint col, float phase)
    {
        var t = c.T + phase;
        var v = Stand(c, x + (MathF.Sin(t * 0.7f) * 34), y + (MathF.Sin(t * 1.3f) * 14));
        v.Rotation = MathF.Cos(t * 0.7f) * 0.3f;
        var open = 0.3f + (0.7f * MathF.Abs(MathF.Sin(t * 9)));
        var line = Ink(col);
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 4 * open, 3.6f, 3.4f * open, 3.2f, Vg.Darken(col, 0.14f), line, 0.8f);
            v.Ellipse(s * 5 * open, -2.4f, 5 * open, 4.6f, col, line, 0.9f);
            v.Circle(s * 5.8f * open, -3, 1.6f * open, Vg.Lighten(col, 0.6f));
        }

        v.Line(0, -4.6f, 0, 5, line, 1.8f);
        v.Curve(0, -4.6f, -1, -7, -3, -8, line, 0.7f);
        v.Curve(0, -4.6f, 1, -7, 3, -8, line, 0.7f);
    }

    private static void Gulls(Ctx c)
    {
        for (var i = 0; i < 3; i++)
        {
            var x = (((c.T * (14 + (i * 4))) + (i * 120)) % (c.W + 40)) - 20;
            var y = 60 + (i * 22) + (MathF.Sin((c.T * 2) + i) * 5);
            var flap = MathF.Sin((c.T * (4 + i)) + i) * 4;
            var v = Stand(c, x, y, 0.9f + (i * 0.1f));
            var line = Vg.Col(96, 100, 128);
            var white = Vg.Col(252, 252, 255);
            foreach (var s in new[] { -1, 1 })
            {
                v.Fan(new Vector2(s * 5, -1 - (flap * 0.4f)), new Vector2[] { new(0, -1.6f), new(s * 6, -3.4f - flap), new(s * 13, -1.4f - (flap * 1.3f)), new(s * 6.4f, 0.2f - (flap * 0.6f)), new(0, 1.8f) }, white, line, 1);
                v.Tri(s * 9, -2.6f - (flap * 1.1f), s * 13, -1.4f - (flap * 1.3f), s * 9, -0.6f - (flap * 0.9f), Vg.Col(130, 136, 160));
            }

            v.Tri(-4, 0, -4, 1.6f, -8.4f, 1.4f, white, line, 0.8f);
            v.Ellipse(0, 0.4f, 5.2f, 2.2f, white, line, 1);
            v.Circle(5, -0.4f, 2, white, line, 0.8f);
            v.Tri(6.6f, -1, 6.6f, 0.4f, 9.6f, 0.2f, Vg.Col(250, 180, 80));
            v.Circle(5.4f, -0.8f, 0.5f, Vg.Col(40, 40, 60));
        }
    }

    private static void Parrot(Ctx c, float x, float y, float phase)
    {
        var t = c.T + phase;
        var dir = MathF.Cos(t * 0.5f) >= 0 ? 1 : -1;
        var v = Stand(c, x + (MathF.Sin(t * 0.5f) * 60), y + (MathF.Sin(t * 1.1f) * 10));
        v.Rotation = -dir * 0.12f;
        float X(float px) => px * dir;
        var red = Vg.Col(236, 78, 70);
        var line = Ink(red);
        var flap = MathF.Sin(t * 8);

        // Ala de atrás, cola de plumas, cuerpo, cabeza y ala de delante.
        void Wing(float ox, float k)
        {
            Span<uint> cols = [Vg.Col(66, 136, 226), Vg.Col(252, 208, 80), red];
            for (var i = 0; i < 3; i++)
            {
                var len = (17 - (i * 4)) * k;
                v.Fan(new Vector2(X(ox - (len * 0.2f)), -flap * len * 0.4f), new Vector2[] { new(X(ox + 5), -1), new(X(ox - 1), (-flap * len) - 3), new(X(ox - (len * 0.62f)), (-flap * len * 0.9f) - 1), new(X(ox - 6), 1) }, cols[i], line, 0.8f);
            }
        }

        Wing(1, 0.8f);
        foreach (var (dy, col) in new[] { (7f, Vg.Col(66, 136, 226)), (4.6f, Vg.Col(252, 208, 80)), (2.4f, red) })
            v.Fan(new Vector2(X(-14), dy * 0.6f), new Vector2[] { new(X(-6), -1), new(X(-7), 3), new(X(-25), dy + 1.6f), new(X(-24), dy - 1) }, col, line, 0.8f);
        v.Ellipse(0, 0, 10.4f, 5.8f, red, line, 1.1f);
        v.Ellipse(X(1), 2, 7, 3, Vg.Lighten(red, 0.2f));
        v.Circle(X(10), -4, 5.2f, red, line, 1.1f);
        v.Ellipse(X(11.6f), -3.6f, 2.8f, 3, Vg.Col(255, 246, 236));
        v.Circle(X(11.6f), -4.6f, 1.1f, Vg.Col(34, 26, 36));
        v.Fan(new Vector2(X(16), -3.4f), new Vector2[] { new(X(14), -6), new(X(18), -5), new(X(18.4f), -1), new(X(14.6f), -1.8f) }, Vg.Col(255, 224, 150), line, 0.8f);
        Wing(0, 1);
    }

    private static void Snowman(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var white = Vg.Col(253, 254, 255);
        var line = Vg.Col(120, 136, 178);
        var coal = Vg.Col(52, 46, 66);
        v.Ellipse(2, 1, 26, 5, Vg.Col(130, 150, 196, 110));
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(s * 11, -38, s * 18, -42, s * 25, -49, Vg.Col(96, 64, 52), 2.4f);
            v.Line(s * 20, -44, s * 26, -43, Vg.Col(96, 64, 52), 1.6f);
        }

        foreach (var (yy, r) in new[] { (-14f, 17f), (-37f, 13f), (-56f, 10.4f) })
        {
            v.Circle(0, yy, r, Vg.Col(204, 218, 242), line, 1.4f);
            v.Circle(-1.6f, yy - 1.6f, r * 0.86f, white);
        }

        foreach (var yy in new[] { -40f, -34f, -18f })
            v.Circle(0, yy, 1.5f, coal);
        v.Circle(-3.8f, -58.4f, 1.5f, coal);
        v.Circle(3.8f, -58.4f, 1.5f, coal);
        v.Circle(-4.2f, -59, 0.5f, Craft.White);
        v.Circle(3.4f, -59, 0.5f, Craft.White);
        v.Tri(-0.6f, -57, -0.6f, -53.6f, 9.4f, -54.4f, Vg.Col(246, 142, 62), Vg.Col(170, 84, 36), 1);
        v.Curve(-4, -51.4f, 0, -49.4f, 4, -51.4f, coal, 1.1f);
        v.Circle(-6.6f, -54, 1.7f, Vg.Col(255, 170, 180, 170));
        v.Circle(6.8f, -51.6f, 1.6f, Vg.Col(255, 170, 180, 170));

        // Bufanda de rayas y gorro con pompón de moogle.
        var red = Vg.Col(222, 72, 78);
        Craft.Round(v, -10, -49, 10, -43.6f, 2.4f, red, Ink(red), 1.2f);
        Craft.Round(v, 3, -46, 9, -31 + MathF.Sin(c.T * 1.6f), 1.4f, red, Ink(red), 1.2f);
        for (var i = 0; i < 3; i++)
            v.Line(3.6f, -41.6f + (i * 4), 8.6f, -41.6f + (i * 4), Craft.Linen, 1.4f);
        for (var i = -1; i <= 1; i++)
            v.Line(i * 5.4f, -48.4f, i * 5.4f, -44.2f, Craft.Linen, 1.4f);
        v.Fan(new Vector2(0, -67), new Vector2[] { new(-9.6f, -63), new(-7, -72), new(0, -76), new(7, -72), new(9.6f, -63) }, Vg.Col(92, 128, 206), Vg.Col(48, 62, 120), 1.2f);
        Craft.Round(v, -10.8f, -65.4f, 10.8f, -61, 1.8f, Craft.Linen, line, 1.1f);
        Orb(v, 0.6f, -78, 4.6f, 4.6f, Vg.Col(236, 78, 76), 1);
    }
}
