using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;
using PocketMog.UI.Games;

namespace PocketMog.UI;

/// <summary>Las salas de la torre: un paisaje para cada tramo de diez pisos, y la torre vista desde fuera. Medidas de escena (alto = 330).</summary>
internal static partial class TowerScenes
{
    public const float H = 330;

    /// <summary>Altura a la que la pared se junta con el suelo.</summary>
    public const float F = 206;

    private const float Out = GameArt.Spare;

    private static uint C(int r, int g, int b, int a = 255) => Vg.Col(r, g, b, a);

    /// <summary>Número «al azar» de 0 a 1, siempre el mismo para el mismo sitio.</summary>
    private static float Rnd(int i, int salt)
    {
        var x = MathF.Sin((i * 127.1f) + (salt * 311.7f)) * 43758.547f;
        return x - MathF.Floor(x);
    }

    public static void Draw(Vg v, string zone, float w, float t, bool boss)
    {
        switch (zone)
        {
            case "ivy": Ivy(v, w, t); break;
            case "library": Library(v, w, t); break;
            case "clockwork": Clockwork(v, w, t); break;
            case "greenhouse": Greenhouse(v, w, t); break;
            case "cistern": Cistern(v, w, t); break;
            case "forge": Forge(v, w, t); break;
            case "frost": Frost(v, w, t); break;
            case "ballroom": Ballroom(v, w, t); break;
            case "clouds": Clouds(v, w, t); break;
            default: Stars(v, w, t); break;
        }

        // La sala del jefe es más oscura, con el suelo iluminado.
        if (boss)
        {
            GameArt.Grad(v, -Out, -Out, w + Out, 120, C(14, 8, 24, 150), C(14, 8, 24, 0));
            GameArt.Side(v, -Out, -Out, w * 0.2f, H + Out, C(14, 8, 24, 130), C(14, 8, 24, 0));
            GameArt.Side(v, w * 0.8f, -Out, w + Out, H + Out, C(14, 8, 24, 0), C(14, 8, 24, 130));
        }

        GameArt.Grad(v, -Out, H - 40, w + Out, H + Out, C(16, 10, 24, 0), C(16, 10, 24, 96));
    }

    // ---------------- Piezas ----------------

    /// <summary>Resplandor redondo que se deshace hacia fuera.</summary>
    public static void Glow(Vg v, float x, float y, float r, uint col, float k = 1)
    {
        const int n = 28;
        var dl = v.Dl;
        var uv = ImGui.GetFontTexUvWhitePixel();
        var (inner, mid, outer) = (Vg.WithAlpha(col, 0.34f * k), Vg.WithAlpha(col, 0.13f * k), Vg.WithAlpha(col, 0));
        dl.PrimReserve(n * 9, (n * 2) + 1);
        var first = (ushort)dl.VtxCurrentIdx;
        dl.PrimWriteVtx(v.P(x, y), uv, inner);
        for (var i = 0; i < n; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / n);
            dl.PrimWriteVtx(v.P(x + (c * r * 0.45f), y + (s * r * 0.45f)), uv, mid);
            dl.PrimWriteVtx(v.P(x + (c * r), y + (s * r)), uv, outer);
        }

        for (var i = 0; i < n; i++)
        {
            var (a, b) = (1 + (i * 2), 1 + ((i + 1) % n * 2));
            foreach (var j in stackalloc[] { 0, a, b, a, a + 1, b + 1, a, b + 1, b })
                dl.PrimWriteIdx((ushort)(first + j));
        }
    }

    /// <summary>Cinta de luz ondulada, transparente por arriba y por abajo.</summary>
    private static void Ribbon(Vg v, float x0, float x1, int n, Func<float, float> top, Func<float, float> height, uint col)
    {
        var dl = v.Dl;
        var uv = ImGui.GetFontTexUvWhitePixel();
        dl.PrimReserve(n * 12, (n + 1) * 3);
        var first = (ushort)dl.VtxCurrentIdx;
        for (var i = 0; i <= n; i++)
        {
            var x = x0 + ((x1 - x0) * i / n);
            var (y, h) = (top(x), height(x));
            dl.PrimWriteVtx(v.P(x, y), uv, Vg.WithAlpha(col, 0));
            dl.PrimWriteVtx(v.P(x, y + (h * 0.72f)), uv, col);
            dl.PrimWriteVtx(v.P(x, y + h), uv, Vg.WithAlpha(col, 0));
        }

        for (var i = 0; i < n; i++)
        {
            var a = i * 3;
            foreach (var j in stackalloc[] { a, a + 3, a + 4, a, a + 4, a + 1, a + 1, a + 4, a + 5, a + 1, a + 5, a + 2 })
                dl.PrimWriteIdx((ushort)(first + j));
        }
    }

    /// <summary>Puntos de un arco de medio punto con la base en <paramref name="y"/>.</summary>
    private static int ArchPts(Span<Vector2> p, float x, float y, float half, float h, float rise = 1)
    {
        p[0] = new Vector2(x - half, y);
        const int n = 14;
        for (var i = 0; i <= n; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI * i / n);
            p[1 + i] = new Vector2(x - (c * half), y - h + (half * rise) - (s * half * rise));
        }

        p[n + 2] = new Vector2(x + half, y);
        return n + 3;
    }

    private static void Arch(Vg v, float x, float y, float half, float h, uint fill, uint line = 0, float thick = 1.6f, float rise = 1)
    {
        Span<Vector2> p = stackalloc Vector2[20];
        var n = ArchPts(p, x, y, half, h, rise);
        v.Poly(p[..n], fill, line, thick);
    }

    /// <summary>Arco con su marco de dovelas.</summary>
    private static void StoneArch(Vg v, float x, float y, float half, float h, float rim, uint stone, uint line, float rise = 1)
    {
        Arch(v, x, y, half + rim, h + rim, Vg.Darken(stone, 0.12f), line, 1.8f, rise);
        for (var i = 0; i <= 10; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI * i / 10);
            var top = y - h + (half * rise);
            v.Line(x - (c * half), top - (s * half * rise), x - (c * (half + rim)), top - (s * (half + rim) * rise), Vg.WithAlpha(line, 0.55f), 1.2f);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            for (var yy = y - 16; yy > y - h + (half * rise); yy -= 18)
                v.Line(x + (side * half), yy, x + (side * (half + rim)), yy, Vg.WithAlpha(line, 0.55f), 1.2f);
        }

        Span<Vector2> p = stackalloc Vector2[20];
        var n = ArchPts(p, x - 1, y, half + rim - 2, h + rim - 2, rise);
        v.Outline(p[1..(n - 6)], Vg.WithAlpha(Vg.Lighten(stone, 0.5f), 0.6f), 1.4f, false);
    }

    /// <summary>Hiladas de piedra o ladrillo: solo se pintan algunas piezas sueltas y las juntas.</summary>
    private static void Bricks(Vg v, float w, float y0, float y1, float bw, float bh, uint col, int seed, float joint = 0.35f)
    {
        var row = 0;
        for (var y = y0; y < y1; y += bh, row++)
        {
            var end = Math.Min(y1, y + bh);
            v.Line(-Out, y, w + Out, y, Vg.WithAlpha(Vg.Darken(col, 0.4f), joint), 1.1f);
            var k = 0;
            for (var x = -Out - (row % 2 * bw / 2); x < w + Out; x += bw, k++)
            {
                var r = Rnd(k + (row * 37), seed);
                if (r < 0.34f)
                    Craft.Round(v, x + 1.4f, y + 1.4f, x + bw - 1.4f, end - 1.2f, 2.4f, Vg.WithAlpha(r < 0.17f ? Vg.Lighten(col, 0.16f) : Vg.Darken(col, 0.16f), 0.65f));
                v.Line(x, y, x, end, Vg.WithAlpha(Vg.Darken(col, 0.4f), joint), 1.1f);
                if (r is > 0.34f and < 0.6f)
                    v.Line(x + 4, y + 3, x + (bw * 0.6f), y + 3, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.22f), 1.3f);
            }
        }
    }

    private static readonly float[] Rows = { 0, 9, 21, 37, 59, 88, 124, 140 };

    /// <summary>Suelo de losas en perspectiva; <paramref name="b"/> es el color de las losas alternas.</summary>
    private static void Tiles(Vg v, float w, uint far, uint near, uint b, uint line, bool checker = true, float size = 74)
    {
        GameArt.Grad(v, -Out, F, w + Out, H + Out, far, near);
        const float vy = F - 104;
        var cx = w / 2;
        float X(int i, float y) => cx + (i * size * (y - vy) / (H - vy));
        var n = (int)MathF.Ceiling(((w / 2) + Out) / (X(1, F) - cx)) + 1;
        var flags = v.Dl.Flags;
        for (var r = 0; r < Rows.Length - 1; r++)
        {
            var (y0, y1) = (F + Rows[r], F + Rows[r + 1]);
            for (var i = -n; i < n; i++)
            {
                if (X(i + 1, y1) < -Out && X(i + 1, y0) < -Out)
                    continue;
                if (X(i, y1) > w + Out && X(i, y0) > w + Out)
                    continue;
                var paint = checker ? ((i + r) & 1) == 0 : Rnd(i + 50 + (r * 41), 5) < 0.3f;
                if (paint)
                {
                    v.Dl.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
                    v.Dl.AddQuadFilled(v.P(X(i, y0), y0), v.P(X(i + 1, y0), y0), v.P(X(i + 1, y1), y1), v.P(X(i, y1), y1), b);
                    v.Dl.Flags = flags;
                }

                if (!Vg.Fine || X(i + 1, y1) < 0 || X(i, y1) > w)
                    continue;
                var shade = Rnd(i + 90 + (r * 37), 21);
                if (shade is < 0.3f or > 0.72f)
                {
                    var tone = shade < 0.3f ? Vg.WithAlpha(Vg.Darken(near, 0.5f), 0.16f) : Vg.WithAlpha(Vg.Lighten(far, 0.6f), 0.16f);
                    v.Veil(new Vector2(X(i, y0), y0), new Vector2(X(i + 1, y0), y0), new Vector2(X(i + 1, y1), y1), new Vector2(X(i, y1), y1), tone, tone, tone, tone);
                }

                var edge = Vg.WithAlpha(Vg.Lighten(far, 0.75f), 0.3f);
                v.Line(X(i, y0 + 1.6f) + 2, y0 + 1.6f, X(i + 1, y0 + 1.6f) - 2, y0 + 1.6f, edge, 1);
                if (r >= 2 && Rnd(i + 70 + (r * 23), 31) < 0.16f)
                {
                    var (kx, ky) = (X(i, y0) + ((X(i + 1, y0) - X(i, y0)) * 0.3f), y0 + 2);
                    var hair = Vg.WithAlpha(Vg.Darken(near, 0.55f), 0.55f);
                    v.Stroke(kx, ky, kx + 7, ky + ((y1 - y0) * 0.2f), kx + 4, ky + ((y1 - y0) * 0.42f), hair, 1.2f, 0.4f);
                    v.Stroke(kx + 5, ky + ((y1 - y0) * 0.26f), kx + 12, ky + ((y1 - y0) * 0.3f), kx + 17, ky + ((y1 - y0) * 0.44f), hair, 0.9f, 0.4f);
                }
            }
        }

        if (Vg.Fine)
            v.Soft(cx, F + 62, w * 0.4f, 44, Vg.Lighten(far, 0.7f), 0.24f, 0.1f);

        if (line != 0)
        {
            for (var r = 1; r < Rows.Length - 1; r++)
                v.Line(-Out, F + Rows[r], w + Out, F + Rows[r], line, 0.8f + (r * 0.16f));
            for (var i = -n; i <= n; i++)
                v.Line(X(i, F), F, X(i, H + Out), H + Out, line, 1);
        }

        v.Line(-Out, F, w + Out, F, Vg.Darken(far, 0.45f), 2.2f);
        GameArt.Grad(v, -Out, F, w + Out, F + 16, C(20, 12, 26, 70), C(20, 12, 26, 0));
    }

    /// <summary>Zócalo de piedra al pie de la pared.</summary>
    private static void Skirting(Vg v, float w, uint col, uint line, float h = 14)
    {
        GameArt.Grad(v, -Out, F - h, w + Out, F, Vg.Lighten(col, 0.08f), Vg.Darken(col, 0.18f));
        v.Line(-Out, F - h, w + Out, F - h, line, 1.8f);
        v.Line(-Out, F - h + 2.4f, w + Out, F - h + 2.4f, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.5f), 1.2f);
    }

    private static void Column(Vg v, float x, float y0, float y1, float half, uint col, uint line, bool flutes = true)
    {
        GameArt.Side(v, x - half, y0, x, y1, Vg.Darken(col, 0.1f), Vg.Lighten(col, 0.16f));
        GameArt.Side(v, x, y0, x + half, y1, Vg.Lighten(col, 0.16f), Vg.Darken(col, 0.3f));
        if (flutes)
        {
            for (var i = -1; i <= 1; i++)
                v.Line(x + (i * half * 0.5f), y0 + 4, x + (i * half * 0.5f), y1 - 4, Vg.WithAlpha(Vg.Darken(col, 0.45f), 0.35f), 1.3f);
        }

        v.Line(x - half, y0, x - half, y1, line, 1.6f);
        v.Line(x + half, y0, x + half, y1, line, 1.6f);
        foreach (var (y, up) in new[] { (y0, -1f), (y1, 1f) })
        {
            Craft.Block(v, x - half - 4, Math.Min(y, y + (up * 6)), x + half + 4, Math.Max(y, y + (up * 6)), 2, col, 1.5f);
            Craft.Block(v, x - half - 7, Math.Min(y + (up * 6), y + (up * 12)), x + half + 7, Math.Max(y + (up * 6), y + (up * 12)), 2, col, 1.5f);
        }
    }

    private static void Torch(Vg v, float x, float y, float t, float seed)
    {
        Glow(v, x, y - 12, 52 + (MathF.Sin((t * 7) + seed) * 3), C(255, 176, 90), 1.3f);
        v.Line(x - 5, y + 16, x, y + 6, MogPainter.Line, 4.4f);
        v.Line(x - 5, y + 16, x, y + 6, C(108, 104, 122), 2.2f);
        v.Poly(new Vector2[] { new(x - 5.5f, y - 4), new(x + 5.5f, y - 4), new(x + 3, y + 11), new(x - 3, y + 11) }, C(134, 90, 62), MogPainter.Line, 1.4f);
        v.Line(x - 5, y + 0.4f, x + 5, y + 0.4f, C(232, 190, 104), 2.2f);
        Craft.Flame(v, x, y - 4, 10, 20, t, seed);
    }

    /// <summary>Hiedra que cuelga de un punto, con sus hojas.</summary>
    private static void Vine(Vg v, float x, float y, float len, uint leaf, float t, float seed)
    {
        var n = Math.Max(3, (int)(len / 9));
        var last = new Vector2(x, y);
        for (var i = 1; i <= n; i++)
        {
            var k = i / (float)n;
            var p = new Vector2(x + (MathF.Sin((k * 3.4f) + seed + (t * 0.9f * k)) * 5 * k), y + (len * k));
            v.Line(last.X, last.Y, p.X, p.Y, Vg.Darken(leaf, 0.35f), 1.5f);
            var side = i % 2 == 0 ? 1 : -1;
            var l = v.At(p, (side * 0.9f) + (MathF.Sin((t * 1.3f) + i + seed) * 0.14f));
            var c = Rnd(i, (int)(seed * 10)) < 0.4f ? Vg.Lighten(leaf, 0.2f) : leaf;
            l.Fan(new Vector2(0, 4), new Vector2[] { new(0, 0), new(4, 1.6f), new(4.4f, 5), new(0, 10), new(-4.4f, 5), new(-4, 1.6f) }, c, Vg.Darken(leaf, 0.5f), 0.9f);
            l.Line(0, 1, 0, 7.6f, Vg.WithAlpha(Vg.Lighten(leaf, 0.5f), 0.6f), 0.8f);
            last = p;
        }
    }

    /// <summary>Estandarte con el pompón de la torre.</summary>
    private static void Banner(Vg v, float x, float y, float k, uint col, uint trim, float t)
    {
        var b = v.At(new Vector2(x, y), MathF.Sin((t * 0.9f) + x) * 0.012f, k);
        Craft.Rod(b, 21, 0, C(214, 172, 92));
        Craft.Pennant(b, 17, 2, 66, 12, col, trim, MathF.Sin((t * 1.4f) + x) * 1.6f);
        b.Line(0, 19, 0, 32, trim, 1.6f);
        b.Circle(0, 17, 6.2f, trim, Vg.Darken(col, 0.4f), 1.2f);
        b.Circle(-1.8f, 15, 2, Vg.WithAlpha(C(255, 255, 255), 0.6f));
        b.Fan(new Vector2(0, 38), new Vector2[] { new(-9, 34), new(-4, 34), new(0, 31), new(4, 34), new(9, 34), new(6.4f, 42), new(0, 46), new(-6.4f, 42) }, trim, Vg.Darken(col, 0.4f), 1.1f);
    }

    private static void Motes(Vg v, float w, float t, int n, uint col, float y0, float y1, float speed = 6, float r = 1.5f)
    {
        for (var i = 0; i < n; i++)
        {
            var k = ((t * speed / (y1 - y0) * (0.6f + Rnd(i, 3))) + Rnd(i, 4)) % 1;
            var x = (Rnd(i, 5) * w) + (MathF.Sin((t * 0.7f) + (i * 2.1f)) * 12);
            v.Circle(x, y1 - (k * (y1 - y0)), r * (0.6f + (Rnd(i, 6) * 0.8f)), Vg.WithAlpha(col, MathF.Sin(k * MathF.PI)));
        }
    }

    // ---------------- 1: el zaguán de hiedra ----------------

    private static void Ivy(Vg v, float w, float t)
    {
        var stone = C(142, 150, 146);
        var line = C(62, 62, 72);
        var leaf = C(96, 158, 84);
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(120, 130, 136), C(160, 168, 154));
        Bricks(v, w, -Out, F - 14, 46, 23, stone, 1);

        // Arcos abiertos al jardín.
        var gap = Math.Clamp(w * 0.31f, 130, 220);
        for (var i = -1; i <= 1; i++)
        {
            var x = (w / 2) + (i * gap);
            StoneArch(v, x, F - 14, 40, 138, 13, C(176, 178, 166), line);
            Arch(v, x, F - 14, 40, 138, C(182, 226, 232));
            v.Dl.PushClipRect(v.P(x - 39, 40), v.P(x + 39, F - 14), true);
            ScenePainter.SunDisc(v, x + 14 - (i * 10), 84, 13, C(255, 232, 160), 0.9f, t);
            foreach (var (dx, h, r, c) in new[] { (-30f, 62f, 21f, 0.5f), (24f, 56f, 23f, 0.4f), (-4f, 40f, 19f, 0.2f), (40f, 36f, 18f, 0.1f) })
                ScenePainter.DistantTree(v, x + dx, 184, h, r, Vg.Mix(C(112, 178, 108), C(190, 226, 214), c), (int)(dx + r));
            GameArt.Grad(v, x - 40, 172, x + 40, F - 12, C(150, 202, 118), C(112, 168, 94));
            for (var j = 0; j < 4; j++)
                GameArt.Flower(v, x - 30 + (j * 19), F - 14, 12 + (Rnd(j, i + 9) * 8), j % 2 == 0 ? C(255, 188, 208) : C(255, 240, 200), t);
            v.Dl.PopClipRect();
            Span<Vector2> rim = stackalloc Vector2[20];
            v.Outline(rim[..ArchPts(rim, x, F - 14, 40, 138)], line, 1.8f, false);
            Vine(v, x - 48, 62, 66 + (Rnd(i + 2, 7) * 40), leaf, t, i + 2);
            Vine(v, x + 49, 58, 50 + (Rnd(i + 2, 8) * 60), leaf, t, i + 5.4f);
            GameArt.Beam(v, new Vector2(x, 90), new Vector2(x - 60, 300), 40, C(255, 252, 214), 0.12f);
        }

        // Mata de hiedra por arriba.
        for (var i = 0; i < (int)(w / 26) + 2; i++)
        {
            var x = (i * 26) - 6;
            ScenePainter.Foliage(v, x, -4 + (Rnd(i, 2) * 6), 20, Vg.Darken(leaf, 0.2f + (Rnd(i, 9) * 0.1f)), i, t);
            if (i % 2 == 0)
                Vine(v, x + 8, 6, 18 + (Rnd(i, 1) * 40), Vg.Darken(leaf, 0.08f), t, i * 1.7f);
        }

        for (var i = 0; i < (int)(w / 26) + 2; i++)
            v.Circle((i * 26) + 6, -8 + (Rnd(i, 3) * 5), 14, leaf);

        Torch(v, (w / 2) - (gap / 2), 108, t, 1);
        Torch(v, (w / 2) + (gap / 2), 108, t, 4);
        Skirting(v, w, stone, line);
        Tiles(v, w, C(150, 156, 146), C(112, 122, 114), C(176, 180, 162, 150), C(70, 78, 74, 110), false);

        // Musgo y brotes entre las losas.
        for (var i = 0; i < 16; i++)
        {
            var (x, y) = (Rnd(i, 21) * w, F + 8 + (Rnd(i, 22) * 112));
            v.Ellipse(x, y, 9 + (Rnd(i, 23) * 12), 2.4f + ((y - F) * 0.022f), C(112, 164, 88, 150));
            if (i % 3 == 0)
                GameArt.Tuft(v, x, y + 1, 7 + ((y - F) * 0.05f), C(104, 162, 82), t);
        }

        foreach (var (x, k) in new[] { (12f, 1.15f), (w - 12, 1.3f) })
        {
            Craft.Pot(v, x, F + 26, 15 * k, 10 * k, 22 * k, C(190, 120, 86));
            for (var i = -3; i <= 3; i++)
                v.Curve(x + (i * 2), F + 6, x + (i * 7), F - 24, x + (i * 13) + (MathF.Sin(t + i) * 1.5f), F - 14 + (MathF.Abs(i) * 6), i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.16f), 5);
        }

        Motes(v, w, t, 14, C(255, 250, 200, 190), 40, 300);
    }

    // ---------------- 2: la biblioteca torcida ----------------

    private static void Library(Vg v, float w, float t)
    {
        var wood = C(134, 86, 60);
        var line = C(56, 34, 40);
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(74, 50, 66), C(118, 78, 78));
        for (var x = -Out; x < w + Out; x += 24)
        {
            v.Line(x, -Out, x, F, C(56, 36, 52, 120), 1.2f);
            if ((int)(x / 24) % 2 == 0)
                v.Heart(x + 12, 40 + (Rnd((int)x, 2) * 90), 3.4f, C(150, 100, 96, 70));
        }

        // Ventana redonda con la luna.
        var wx = w / 2;
        Glow(v, wx, 70, 92, C(160, 176, 250), 1.2f);
        v.Circle(wx, 70, 47, Vg.Darken(wood, 0.1f), line, 2.2f);
        v.Circle(wx, 70, 39, C(58, 66, 122), line, 1.6f);
        v.Circle(wx + 11, 62, 17, C(250, 242, 206));
        v.Circle(wx + 5, 57, 14.6f, C(58, 66, 122));
        for (var i = 0; i < 9; i++)
        {
            var (s, c) = MathF.SinCos(i * 2.4f);
            v.Star(wx + (c * (10 + (i * 2.8f))), 70 + (s * (10 + (i * 2.6f))), 1.6f, C(255, 250, 220, (int)(130 + (110 * MathF.Sin((t * 2) + i)))));
        }

        v.Line(wx - 39, 70, wx + 39, 70, wood, 3.4f);
        v.Line(wx, 31, wx, 109, wood, 3.4f);
        v.Circle(wx, 70, 39, 0, line, 1.6f);
        GameArt.Beam(v, new Vector2(wx, 76), new Vector2(wx - 40, 300), 34, C(190, 204, 255), 0.16f);

        // Estanterías inclinadas, a cada lado.
        var side = Math.Max(96, (w - 118) / 2);
        for (var s = 0; s < 2; s++)
        {
            var n = Math.Max(1, (int)(side / 104));
            var sw = side / n;
            for (var i = 0; i < n; i++)
            {
                var x = s == 0 ? sw * (i + 0.5f) : w - (sw * (i + 0.5f));
                Shelf(v.At(new Vector2(x, F), (Rnd(i, s + 4) - 0.5f) * 0.13f), sw * 0.47f, 176 - (Rnd(i, s + 6) * 26), wood, line, (i * 7) + (s * 31), t);
            }
        }

        // Libros que vuelan.
        for (var i = 0; i < 4; i++)
        {
            var a = (t * (0.24f + (i * 0.05f))) + (i * 1.9f);
            var p = new Vector2(wx + (MathF.Cos(a) * w * 0.34f), 78 + (MathF.Sin(a * 1.6f) * 34) + (i * 9));
            FlyingBook(v.At(p, MathF.Sin(a) * 0.2f, 0.9f + (i * 0.08f)), t, i, i switch { 0 => C(214, 96, 92), 1 => C(92, 140, 206), 2 => C(110, 170, 112), _ => C(212, 164, 82) });
        }

        Skirting(v, w, wood, line);
        GameArt.Grad(v, -Out, F, w + Out, H + Out, C(142, 92, 64), C(104, 64, 50));
        var row = 0;
        for (var i = 0; i < Rows.Length - 1; i++, row++)
        {
            var (y0, y1) = (F + Rows[i], F + Rows[i + 1]);
            v.Line(-Out, y0, w + Out, y0, C(70, 40, 36, 170), 1 + (i * 0.2f));
            v.Line(-Out, y0 + 1.6f, w + Out, y0 + 1.6f, C(214, 156, 112, 60), 1);
            for (var x = Rnd(i, 3) * 90; x < w; x += 90 + (i * 14))
                v.Line(x, y0, x, y1, C(70, 40, 36, 150), 1.2f);
        }

        // Alfombra larga.
        var (rw, rn) = (w * 0.36f, w * 0.5f);
        v.Poly(new Vector2[] { new(wx - rw, F + 14), new(wx + rw, F + 14), new(wx + rn, H - 26), new(wx - rn, H - 26) }, C(126, 48, 70), line, 1.8f);
        v.Poly(new Vector2[] { new(wx - rw + 9, F + 19), new(wx + rw - 9, F + 19), new(wx + rn - 13, H - 33), new(wx - rn + 13, H - 33) }, C(158, 62, 82), C(236, 192, 110), 1.8f);
        for (var i = -3; i <= 3; i++)
            v.Fan(new Vector2(wx + (i * rn * 0.25f), F + 60), new Vector2[] { new(wx + (i * rn * 0.25f) - 15, F + 60), new(wx + (i * rn * 0.25f), F + 53), new(wx + (i * rn * 0.25f) + 15, F + 60), new(wx + (i * rn * 0.25f), F + 67) }, i % 2 == 0 ? C(236, 192, 110, 200) : C(110, 38, 62, 220));

        // Velas que flotan y montones de libros.
        for (var i = 0; i < 5; i++)
        {
            var x = w * (0.1f + (i * 0.2f));
            var y = 34 + (Rnd(i, 12) * 40) + (MathF.Sin((t * 1.1f) + (i * 2)) * 4);
            Glow(v, x, y - 6, 28, C(255, 200, 110), 1.2f);
            Craft.Candle(v, x, y + 12, 3.4f, 12, t, i);
        }

        foreach (var (x, n) in new[] { (18f, 5), (w - 20, 4) })
        {
            for (var i = 0; i < n; i++)
                Craft.Block(v, x - 17 + (Rnd(i, 14) * 6), F + 32 - (i * 7), x + 15 + (Rnd(i, 15) * 6), F + 39 - (i * 7), 1.6f, Book(i + (int)x), 1.3f);
        }

        Motes(v, w, t, 10, C(255, 226, 160, 170), 30, 290, 5);
    }

    private static uint Book(int i) => (i % 8) switch
    {
        0 => C(196, 84, 84), 1 => C(84, 128, 188), 2 => C(100, 156, 104), 3 => C(214, 166, 84), 4 => C(146, 104, 176), 5 => C(220, 134, 92), 6 => C(84, 158, 158), _ => C(188, 110, 140),
    };

    private static void Shelf(Vg v, float half, float h, uint wood, uint line, int seed, float t)
    {
        Craft.Block(v, -half, -h, half, 0, 3, wood, 1.8f);
        v.Rect(-half + 6, -h + 8, half - 6, -6, C(58, 34, 42));
        Craft.Block(v, -half - 4, -h - 6, half + 4, -h + 4, 3, Vg.Lighten(wood, 0.08f), 1.6f);
        v.Circle(0, -h - 7, 5, C(222, 178, 96), line, 1.3f);
        const int rows = 5;
        var rh = (h - 16) / rows;
        for (var r = 0; r < rows; r++)
        {
            var y = -6 - (r * rh);
            var x = -half + 8f;
            var i = 0;
            while (x < half - 13)
            {
                var k = Rnd(i + (r * 17), seed);
                var bw = 5 + (k * 5);
                var bh = rh * (0.58f + (Rnd(i, seed + r) * 0.26f));
                if (k > 0.9f)
                {
                    // Hueco con un adorno.
                    v.Circle(x + 6, y - 7, 5, C(120, 190, 200), line, 1);
                    v.Circle(x + 4.4f, y - 8.6f, 1.5f, C(255, 255, 255, 170));
                    x += 14;
                    i++;
                    continue;
                }

                var col = Book(i + (r * 3) + seed);
                var lean = k is > 0.4f and < 0.5f ? 3.2f : 0;
                v.Poly(new Vector2[] { new(x + lean, y - bh), new(x + bw + lean, y - bh), new(x + bw, y - 2), new(x, y - 2) }, col, line, 0.9f);
                v.Line(x + 1.4f + (lean * 0.8f), y - (bh * 0.8f), x + bw - 1.4f + (lean * 0.8f), y - (bh * 0.8f), C(250, 220, 150, 190), 1.2f);
                v.Line(x + 1.6f + lean, y - bh + 2, x + 1.6f, y - 4, Vg.WithAlpha(C(255, 255, 255), 0.22f), 1);
                x += bw + 0.6f + lean;
                i++;
            }

            Craft.Block(v, -half + 3, y - 3, half - 3, y + 1, 1, Vg.Lighten(wood, 0.05f), 1.2f);
        }
    }

    private static void FlyingBook(Vg v, float t, int seed, uint col)
    {
        var flap = 5 + (MathF.Sin((t * 7) + seed) * 6);
        foreach (var s in new[] { -1, 1 })
        {
            v.Poly(new Vector2[] { new(0, 3), new(s * 15, 3 - flap), new(s * 15, -9 - flap), new(0, -8) }, Vg.Darken(col, 0.1f), C(56, 34, 40), 1.4f);
            v.Poly(new Vector2[] { new(0, 1), new(s * 13, 0.4f - flap), new(s * 13, -9.4f - flap), new(0, -9.6f) }, C(255, 246, 224), C(56, 34, 40), 0.9f);
            for (var i = 0; i < 3; i++)
                v.Line(s * 2.6f, -6.6f + (i * 2.4f), s * 11, -7 - (flap * 0.86f) + (i * 2.4f), C(150, 126, 120, 150), 0.8f);
        }
    }

    // ---------------- 3: el taller de relojería ----------------

    private static void Clockwork(Vg v, float w, float t)
    {
        var line = C(54, 38, 42);
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(76, 58, 62), C(132, 96, 78));
        // Planchas con remaches.
        for (var x = -Out; x < w + Out; x += 78)
        {
            for (var y = -Out; y < F; y += 62)
            {
                Craft.Round(v, x + 2, y + 2, x + 76, y + 60, 4, C(150, 108, 84, 60 + (int)(Rnd((int)x, (int)y) * 50)), C(58, 40, 44, 130), 1.3f);
                foreach (var (dx, dy) in new[] { (8, 8), (70, 8), (8, 54), (70, 54) })
                    v.Circle(x + dx, y + dy, 1.9f, C(208, 158, 112, 170));
            }
        }

        // Engranajes del fondo, encajados unos con otros.
        var cx = w / 2;
        var turn = t * 0.35f;
        Gear(v, cx - 126, 66, 47, 14, turn, C(150, 102, 72), line);
        Gear(v, cx - 188, 138, 40, 12, -turn * 1.17f, C(126, 86, 68), line);
        Gear(v, cx + 126, 70, 50, 14, -turn, C(158, 108, 74), line);
        Gear(v, cx + 194, 134, 38, 12, turn * 1.2f, C(126, 86, 68), line);
        Gear(v, 12, 40, 34, 10, turn * 1.4f, C(168, 122, 82), line);
        Gear(v, w - 14, 34, 36, 10, -turn * 1.4f, C(168, 122, 82), line);

        // Tuberías con vapor.
        foreach (var (x, s) in new[] { (Math.Max(22, cx - 262), 1f), (Math.Min(w - 22, cx + 262), -1f) })
        {
            v.Line(x, F, x, 96, line, 15);
            v.Line(x, F, x, 96, C(196, 128, 92), 12);
            v.Line(x - 3, F, x - 3, 98, C(248, 196, 150, 180), 2.4f);
            foreach (var y in new[] { 104f, 146f, 188f })
                Craft.Block(v, x - 10, y - 4, x + 10, y + 4, 2, C(214, 150, 104), 1.4f);
            for (var i = 0; i < 4; i++)
            {
                var k = ((t * 0.5f) + (i * 0.25f)) % 1;
                v.Circle(x + (s * k * 14) + (MathF.Sin(i * 3) * 3), 90 - (k * 50), 5 + (k * 13), C(244, 236, 230, (int)(110 * (1 - k))));
            }
        }

        // El gran reloj, con su péndulo.
        Craft.Block(v, cx - 40, 96, cx + 40, F, 4, C(140, 88, 62), 2);
        v.Rect(cx - 30, 112, cx + 30, F - 12, C(62, 38, 42), line, 1.6f);
        var swing = MathF.Sin(t * 2.1f) * 0.32f;
        var pen = v.At(new Vector2(cx, 104), -swing);
        pen.Line(0, 0, 0, 66, C(226, 180, 100), 2.6f);
        pen.Circle(0, 70, 11, C(240, 194, 96), line, 1.5f);
        pen.Circle(-3, 67, 4, C(255, 240, 190, 190));
        Craft.Round(v, cx - 30, 112, cx + 30, F - 12, 1, C(190, 226, 240, 26));
        v.Line(cx - 24, 176, cx - 6, 118, C(255, 255, 255, 46), 5);
        v.Circle(cx, 66, 51, C(178, 116, 74), line, 2.2f);
        v.Circle(cx, 66, 45, C(226, 170, 96), line, 1.2f);
        v.Circle(cx, 66, 39, C(255, 246, 222), line, 1.5f);
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
            v.Line(cx + (s * 34), 66 - (c * 34), cx + (s * (i % 3 == 0 ? 26 : 30)), 66 - (c * (i % 3 == 0 ? 26 : 30)), line, i % 3 == 0 ? 3 : 1.6f);
        }

        var tick = MathF.Floor(t * 1.4f) * 0.105f;
        v.Line(cx, 66, cx + (MathF.Sin(tick) * 27), 66 - (MathF.Cos(tick) * 27), line, 3);
        v.Line(cx, 66, cx + (MathF.Sin(tick / 12) * 17), 66 - (MathF.Cos(tick / 12) * 17), line, 4);
        v.Circle(cx, 66, 4.6f, C(226, 98, 84), line, 1.3f);
        v.Circle(cx, 13, 6, C(226, 98, 84), line, 1.4f);

        Skirting(v, w, C(124, 92, 80), line, 12);
        Tiles(v, w, C(126, 100, 92), C(88, 68, 68), C(148, 116, 100, 170), C(60, 44, 48, 140));
        for (var i = 0; i < 14; i++)
            v.Circle((i * w / 13f), F + 47, 2, C(222, 178, 128, 130));

        foreach (var (x, k, s) in new[] { (26f, 1f, 1f), (w - 30, 1.15f, -1f) })
        {
            var g = v.At(new Vector2(x, F + 24), s * 0.2f, k);
            g.Ellipse(0, 9, 26, 4, C(30, 18, 26, 80));
            Gear(g, 0, -8, 19, 9, 0.3f, C(176, 126, 86), line);
        }

        Glow(v, cx, 66, 120, C(255, 214, 140), 0.7f);
        Motes(v, w, t, 10, C(255, 216, 150, 190), 60, 300, 9);
    }

    private static void Gear(Vg v, float x, float y, float r, int teeth, float a, uint col, uint line)
    {
        var g = v.At(new Vector2(x, y), a);
        Span<Vector2> p = stackalloc Vector2[teeth * 4];
        for (var i = 0; i < teeth; i++)
        {
            var b = i * MathF.Tau / teeth;
            var d = MathF.Tau / teeth;
            foreach (var (j, o, rr) in new[] { (0, 0f, r * 0.84f), (1, 0.16f, r), (2, 0.42f, r), (3, 0.58f, r * 0.84f) })
            {
                var (s, c) = MathF.SinCos(b + (d * o));
                p[(i * 4) + j] = new Vector2(c * rr, s * rr);
            }
        }

        g.Fan(Vector2.Zero, p, Vg.Darken(col, 0.14f), line, 1.6f);
        g.Circle(0, 0, r * 0.76f, col);
        g.Circle(0, 0, r * 0.62f, Vg.Darken(col, 0.2f), Vg.WithAlpha(line, 0.7f), 1.2f);
        for (var i = 0; i < 5; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 5);
            g.Line(0, 0, c * r * 0.66f, s * r * 0.66f, Vg.Lighten(col, 0.06f), r * 0.17f);
        }

        g.Circle(0, 0, r * 0.24f, Vg.Lighten(col, 0.2f), line, 1.4f);
        g.Circle(0, 0, r * 0.1f, line);
        v.Arc(x, y, r * 0.8f, r * 0.8f, 3.5f, 5, Vg.WithAlpha(C(255, 240, 210), 0.4f), 2);
    }

    // ---------------- 4: el invernadero de cristal ----------------

    private static void Greenhouse(Vg v, float w, float t)
    {
        var iron = C(238, 246, 240);
        var ironLine = C(92, 126, 120);
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(142, 212, 226), C(222, 246, 220));
        for (var i = 0; i < 4; i++)
            GameArt.Cloud(v, ((i * w * 0.31f) + (t * 3)) % (w + 120) - 60, 34 + (i % 2 * 30), 0.8f, C(255, 255, 255, 190), C(226, 242, 246, 190), 0);
        for (var i = 0; i < (int)(w / 40) + 2; i++)
            ScenePainter.DistantTree(v, (i * 40) - 10, F, 44 + (Rnd(i, 4) * 34), 25, i % 2 == 0 ? C(142, 202, 142) : C(166, 216, 156), i);

        // Cristales con su armazón blanco y bóveda.
        var n = Math.Max(4, (int)(w / 92));
        var pw = w / n;
        for (var i = 0; i < n; i++)
        {
            var x = (i + 0.5f) * pw;
            Arch(v, x, F - 12, pw / 2, 176, C(214, 246, 250, 40), 0, 1, 0.7f);
            v.Line(x - (pw * 0.3f), 150, x + (pw * 0.05f), 62, C(255, 255, 255, 80), 9);
            v.Line(x - (pw * 0.12f), 158, x + (pw * 0.18f), 82, C(255, 255, 255, 56), 4);
            Span<Vector2> p = stackalloc Vector2[20];
            var c = ArchPts(p, x, F - 12, pw / 2, 176, 0.7f);
            v.Outline(p[..c], ironLine, 6.4f, false);
            v.Outline(p[..c], iron, 4, false);
            foreach (var y in new[] { 98f, 146f })
            {
                v.Line(x - (pw / 2), y, x + (pw / 2), y, ironLine, 4.4f);
                v.Line(x - (pw / 2), y, x + (pw / 2), y, iron, 2.4f);
            }

            v.Line(x, 30, x, F - 12, ironLine, 3.6f);
            v.Line(x, 30, x, F - 12, iron, 2);
            // Volutas.
            v.Arc(x - 7, 40, 7, 7, 0, 5, iron, 2);
            v.Arc(x + 7, 40, 7, 7, -1.9f, MathF.PI, iron, 2);
        }

        GameArt.Beam(v, new Vector2(w * 0.72f, -10), new Vector2(w * 0.4f, 320), 60, C(255, 255, 224), 0.2f);
        GameArt.Beam(v, new Vector2(w * 0.4f, -10), new Vector2(w * 0.12f, 320), 40, C(255, 255, 224), 0.15f);

        // Macetas colgantes.
        for (var i = 0; i < 3; i++)
        {
            var x = w * (0.2f + (i * 0.3f));
            var sway = MathF.Sin((t * 0.9f) + (i * 2)) * 0.05f;
            var p = v.At(new Vector2(x, -4), sway);
            var y = 40 + (i % 2 * 16);
            p.Line(0, 0, -10, y, C(120, 92, 72), 1.3f);
            p.Line(0, 0, 10, y, C(120, 92, 72), 1.3f);
            for (var j = 0; j < 3; j++)
                Vine(p, -9 + (j * 9), y + 8, 30 + (j * 7), C(98, 168, 96), t, i + j);
            Craft.Pot(p, 0, y, 13, 9, 14, C(220, 144, 104));
            for (var j = -2; j <= 2; j++)
                MogPainter.Blossom(p, j * 6, y - 4 - (MathF.Cos(j) * 3), 5, j % 2 == 0 ? C(255, 170, 196) : C(255, 214, 130), C(255, 240, 170), C(150, 80, 100), j);
        }

        Skirting(v, w, C(206, 160, 128), C(110, 76, 70), 12);
        Tiles(v, w, C(214, 158, 122), C(176, 116, 94), C(232, 180, 142, 190), C(120, 74, 66, 120));

        // Hojas gigantes a los lados y capullos.
        foreach (var s in new[] { -1, 1 })
        {
            var x = s < 0 ? -4f : w + 4;
            for (var i = 0; i < 5; i++)
            {
                var a = (s * (0.25f + (i * 0.3f))) + (MathF.Sin((t * 0.8f) + i) * 0.03f);
                BigLeaf(v.At(new Vector2(x, F + 34), -a, 1.25f - (i * 0.1f)), i % 2 == 0 ? C(86, 158, 92) : C(112, 182, 100));
            }

            var b = v.At(new Vector2(x - (s * 34), F + 36), s * 0.1f);
            b.Curve(0, 0, -s * 6, -26, 0, -48, C(70, 128, 74), 5);
            for (var i = 0; i < 5; i++)
                b.Fan(new Vector2(0, -58), new Vector2[] { new(-12 + (i * 3), -44), new(-15 + (i * 6), -60), new(-6 + (i * 3), -78), new(-2 + (i * 4), -60) }, i % 2 == 0 ? C(240, 122, 158) : C(255, 160, 184), C(130, 58, 88), 1.2f);
        }

        // Mariposas.
        for (var i = 0; i < 3; i++)
        {
            var p = new Vector2((w * (0.3f + (i * 0.2f))) + (MathF.Sin((t * 0.6f) + (i * 2)) * 50), 120 + (MathF.Cos((t * 0.9f) + i) * 26));
            var f = 0.3f + (0.7f * MathF.Abs(MathF.Sin((t * 8) + i)));
            foreach (var s in new[] { -1, 1 })
            {
                v.Ellipse(p.X + (s * 3.4f * f), p.Y - 2, 3.4f * f, 4, i == 0 ? C(255, 200, 90) : i == 1 ? C(150, 180, 255) : C(255, 150, 190), C(80, 60, 80), 0.8f);
                v.Ellipse(p.X + (s * 2.6f * f), p.Y + 2.6f, 2.4f * f, 2.6f, C(255, 244, 220), C(80, 60, 80), 0.8f);
            }
        }

        Motes(v, w, t, 12, C(255, 255, 220, 200), 40, 300);
    }

    private static void BigLeaf(Vg v, uint col)
    {
        v.Fan(new Vector2(0, -50), new Vector2[] { new(0, 0), new(-9, -16), new(-19, -38), new(-20, -62), new(-11, -86), new(0, -104), new(11, -86), new(20, -62), new(19, -38), new(9, -16) }, col, Vg.Darken(col, 0.5f), 1.6f);
        v.Fan(new Vector2(6, -52), new Vector2[] { new(0, -6), new(0, -100), new(10, -84), new(17, -62), new(16, -38), new(7, -16) }, Vg.Darken(col, 0.12f));
        v.Line(0, 0, 0, -98, Vg.Lighten(col, 0.36f), 2.2f);
        for (var i = 0; i < 5; i++)
        {
            v.Curve(0, -18 - (i * 14), -8, -28 - (i * 14), -15 + (i * 1.4f), -36 - (i * 13), Vg.WithAlpha(Vg.Lighten(col, 0.36f), 0.8f), 1.2f);
            v.Curve(0, -18 - (i * 14), 8, -28 - (i * 14), 15 - (i * 1.4f), -36 - (i * 13), Vg.WithAlpha(Vg.Lighten(col, 0.36f), 0.6f), 1.2f);
        }
    }

    // ---------------- 5: la cisterna de la luna ----------------

    private static void Cistern(Vg v, float w, float t)
    {
        var stone = C(74, 104, 140);
        var line = C(26, 34, 64);
        var cx = w / 2;
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(26, 38, 78), C(52, 98, 138));
        Bricks(v, w, -Out, 170, 52, 26, C(58, 84, 124), 6, 0.3f);

        // Claraboya con la luna y su chorro de luz.
        Glow(v, cx, 26, 130, C(180, 224, 255), 1.6f);
        v.Ellipse(cx, 22, 58, 24, Vg.Darken(stone, 0.2f), line, 2);
        v.Ellipse(cx, 21, 49, 18.4f, C(28, 38, 84), line, 1.4f);
        v.Circle(cx, 21, 14, C(255, 252, 226));
        v.Circle(cx - 4, 18, 2.6f, C(230, 224, 200));
        v.Circle(cx + 5, 24, 1.9f, C(230, 224, 200));

        // Bóvedas y columnas en dos planos.
        var gap = Math.Clamp(w / 5f, 96, 140);
        for (var i = -4; i <= 4; i++)
        {
            var x = cx + (i * gap) + (gap / 2);
            Span<Vector2> p = stackalloc Vector2[20];
            var n = ArchPts(p, x, 150, gap / 2, 122, 0.8f);
            v.Outline(p[1..(n - 1)], line, 13, false);
            v.Outline(p[1..(n - 1)], C(84, 116, 150), 9.6f, false);
            v.Outline(p[1..(n - 1)], C(140, 182, 206, 130), 2, false);
        }

        for (var i = -4; i <= 4; i++)
        {
            var x = cx + (i * gap);
            Column(v, x, 88, 160, 9, stone, line);
            // Reflejo en el agua.
            GameArt.Grad(v, x - 9, 172, x + 9, F + 8, C(96, 136, 172, 110), C(96, 136, 172, 0));
        }

        GameArt.Beam(v, new Vector2(cx, 16), new Vector2(cx, 190), 44, C(206, 236, 255), 0.26f);

        // El agua, con la luna reflejada y ondas.
        GameArt.Grad(v, -Out, 168, w + Out, F + 2, C(40, 98, 140), C(66, 146, 176));
        v.Line(-Out, 168, w + Out, 168, C(150, 214, 230, 150), 1.6f);
        v.Ellipse(cx + (MathF.Sin(t * 1.4f) * 2), 186, 34, 6, C(240, 252, 236, 150));
        for (var i = 0; i < 22; i++)
        {
            var x = ((Rnd(i, 1) * w) + (t * (4 + (Rnd(i, 2) * 6)))) % (w + 40) - 20;
            var y = 173 + (Rnd(i, 3) * 30);
            v.Line(x, y, x + 12 + (Rnd(i, 4) * 20), y, C(196, 240, 244, 60 + (int)(70 * MathF.Abs(MathF.Sin(t + i)))), 1.3f);
        }

        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.4f) + (i * 0.33f)) % 1;
            v.Ellipse(cx - (w * 0.27f) + (i * w * 0.27f), 190, 5 + (k * 24), 1.2f + (k * 4), 0, C(214, 246, 250, (int)(150 * (1 - k))), 1.3f);
        }

        // Nenúfares farol.
        foreach (var (x, y, k) in new[] { (w * 0.13f, 191f, 1f), (w * 0.37f, 182f, 0.7f), (w * 0.64f, 183f, 0.75f), (w * 0.88f, 192f, 1.05f) })
        {
            var l = v.At(new Vector2(x, y + (MathF.Sin((t * 1.2f) + x) * 1.2f)), 0, k);
            Glow(l, 0, -8, 34, C(255, 220, 150), 1.7f);
            l.Ellipse(0, 1, 19, 4.6f, C(70, 146, 116), line, 1.3f);
            for (var i = -2; i <= 2; i++)
                l.Fan(new Vector2(i * 4, -6), new Vector2[] { new((i * 3) - 3, 0), new((i * 6) - 2.6f, -9), new(i * 6, -14 + (MathF.Abs(i) * 2.4f)), new((i * 6) + 2.6f, -9), new((i * 3) + 3, 0) }, i % 2 == 0 ? C(255, 206, 224) : C(255, 232, 238), C(150, 84, 120), 1);
            l.Circle(0, -7, 2.8f, C(255, 236, 150));
        }

        // Gotas que caen del techo.
        for (var i = 0; i < 6; i++)
        {
            var k = ((t * 0.6f) + Rnd(i, 7)) % 1;
            v.Ellipse(Rnd(i, 8) * w, 20 + (k * k * 150), 1, 3, C(190, 232, 250, 190));
        }

        Tiles(v, w, C(92, 126, 158), C(56, 78, 116), C(116, 152, 178, 130), C(30, 42, 78, 140), false, 86);
        Craft.Round(v, -Out - 4, F - 5, w + Out + 4, F + 7, 3, C(122, 158, 184), line, 1.7f);
        v.Line(-Out, F - 2, w + Out, F - 2, C(214, 240, 246, 150), 1.4f);
        for (var i = 0; i < 6; i++)
            v.Ellipse(Rnd(i, 31) * w, F + 24 + (Rnd(i, 32) * 90), 20 + (Rnd(i, 33) * 22), 3 + (Rnd(i, 34) * 3), C(150, 208, 226, 70), C(206, 240, 246, 80), 1);
        Motes(v, w, t, 14, C(190, 240, 255, 200), 40, 300, 7);
    }

    // ---------------- 6: la fragua de brasas ----------------

    private static void Forge(Vg v, float w, float t)
    {
        var rock = C(86, 58, 64);
        var line = C(38, 22, 32);
        var cx = w / 2;
        var pulse = 0.85f + (0.15f * MathF.Sin(t * 2.2f));
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(48, 28, 42), C(122, 62, 56));
        Bricks(v, w, -Out, F - 12, 50, 27, rock, 11, 0.45f);

        // Cascadas de lava.
        foreach (var x in new[] { w * 0.11f, w * 0.89f })
        {
            Glow(v, x, 120, 84, C(255, 130, 50), 1.7f * pulse);
            v.Rect(x - 17, -Out, x + 17, F - 4, line);
            GameArt.Side(v, x - 14, -Out, x, F - 4, C(226, 74, 34), C(255, 180, 66));
            GameArt.Side(v, x, -Out, x + 14, F - 4, C(255, 180, 66), C(226, 74, 34));
            for (var i = 0; i < 7; i++)
            {
                var y = ((t * 46) + (i * 34)) % 236 - 14;
                v.Ellipse(x - 8 + (Rnd(i, 3) * 16), y, 3, 9, C(255, 240, 150, 210));
            }

            v.Ellipse(x, F - 3, 30, 7, C(255, 156, 56), line, 1.6f);
            v.Ellipse(x, F - 4, 20, 4, C(255, 232, 130));
        }

        // El horno, con su boca de fuego.
        Glow(v, cx, 146, 150, C(255, 130, 50), 1.7f * pulse);
        v.Poly(new Vector2[] { new(cx - 38, 40), new(cx + 38, 40), new(cx + 30, -Out), new(cx - 30, -Out) }, C(108, 74, 76), line, 2);
        StoneArch(v, cx, F - 8, 52, 132, 17, C(134, 92, 86), line, 0.86f);
        Arch(v, cx, F - 8, 52, 132, C(58, 20, 28), line, 2, 0.86f);
        v.Dl.PushClipRect(v.P(cx - 51, 60), v.P(cx + 51, F - 8), true);
        v.Soft(cx, F - 16, 74, 96, C(236, 70, 30), 1, 0.3f);
        v.Soft(cx, F - 14, 52, 62, C(255, 150, 60), 0.9f * pulse, 0.2f);
        for (var i = -3; i <= 3; i++)
            Craft.Flame(v, cx + (i * 14), F - 4, 21, 62 + (MathF.Cos(i) * 24), t, i * 1.3f);
        for (var i = 0; i < 9; i++)
            v.Circle(cx - 44 + (i * 11), F - 8 - (Rnd(i, 5) * 5), 8, i % 2 == 0 ? C(255, 148, 60) : C(110, 40, 40), line, 1.2f);
        v.Dl.PopClipRect();
        for (var i = -2; i <= 2; i++)
            v.Line(cx + (i * 20), F - 40, cx + (i * 20), F - 8, line, 4);
        v.Line(cx - 50, F - 38, cx + 50, F - 38, line, 5);
        v.Line(cx - 50, F - 39, cx + 50, F - 39, C(170, 124, 112), 2);

        // Cadenas con ganchos.
        for (var i = 0; i < 4; i++)
        {
            var x = i switch { 0 => w * 0.22f, 1 => w * 0.31f, 2 => w * 0.7f, _ => w * 0.79f };
            var c = v.At(new Vector2(x, -10), MathF.Sin((t * 0.8f) + i) * 0.04f);
            var len = 60 + (i % 2 * 34);
            for (var y = 0; y < len; y += 9)
                c.Ellipse(0, y, y % 2 == 0 ? 3.4f : 1.6f, 5.4f, 0, C(150, 128, 132), 2);
            if (i % 2 == 0)
            {
                c.Arc(3, len + 7, 7, 8, -0.4f, 3.4f, line, 5);
                c.Arc(3, len + 7, 7, 8, -0.4f, 3.4f, C(184, 160, 160), 3);
            }
            else
            {
                Craft.Pot(c, 0, len + 2, 16, 12, 20, C(100, 82, 90));
                c.Ellipse(0, len + 3, 13, 3.4f, C(255, 176, 70));
                Glow(c, 0, len, 26, C(255, 160, 70), 1.4f);
            }
        }

        Skirting(v, w, C(100, 70, 72), line, 12);
        Tiles(v, w, C(94, 62, 66), C(58, 38, 48), C(110, 76, 76, 140), 0, false);

        // Grietas encendidas.
        for (var i = 0; i < 9; i++)
        {
            var x = Rnd(i, 41) * w;
            var y = F + 14 + (Rnd(i, 42) * 100);
            var k = 0.55f + (0.45f * MathF.Sin((t * 1.8f) + i));
            Span<Vector2> p = stackalloc Vector2[6];
            for (var j = 0; j < 6; j++)
                p[j] = new Vector2(x + ((j - 2.5f) * (11 + (Rnd(i, 43) * 8))), y + ((Rnd((i * 7) + j, 44) - 0.5f) * 10));
            v.Outline(p, C(32, 16, 24), 5, false);
            v.Outline(p, C(255, 110, 44, (int)(170 + (80 * k))), 3, false);
            v.Outline(p, C(255, 226, 130, (int)(220 * k)), 1.2f, false);
        }

        // Yunque con su espada a medias.
        var a = v.At(new Vector2(Math.Max(34, w * 0.1f), F + 34));
        a.Ellipse(0, 1, 32, 5, C(20, 10, 18, 110));
        Craft.Block(a, -14, -14, 14, 0, 2, C(126, 82, 62), 1.6f);
        a.Poly(new Vector2[] { new(-22, -28), new(26, -28), new(12, -20), new(10, -13), new(-10, -13), new(-12, -20) }, C(120, 122, 140), line, 1.7f);
        a.Line(-20, -27, 22, -27, C(226, 230, 240, 200), 1.8f);
        a.Line(-26, -31, 14, -31, C(255, 150, 60), 4.6f);
        a.Line(-24, -31.4f, 12, -31.4f, C(255, 240, 170), 1.8f);
        Motes(v, w, t, 26, C(255, 184, 84, 240), 20, 310, 34, 1.7f);
    }

    // ---------------- 7: la galería de hielo ----------------

    private static void Frost(Vg v, float w, float t)
    {
        var ice = C(180, 222, 246);
        var line = C(74, 106, 156);
        var cx = w / 2;
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(96, 138, 200), C(204, 234, 250));

        // Ventanales con la aurora.
        var n = Math.Max(3, (int)(w / 150));
        var pw = w / n;
        for (var i = 0; i < n; i++)
        {
            var x = (i + 0.5f) * pw;
            Arch(v, x, F - 12, (pw / 2) - 17, 182, C(38, 52, 112), line, 2.4f, 1.2f);
            v.Dl.PushClipRect(v.P(x - (pw / 2) + 19, 40), v.P(x + (pw / 2) - 19, F - 13), true);
            for (var j = 0; j < 12; j++)
                v.Star(x - (pw / 2) + (Rnd(j, i) * pw), 50 + (Rnd(j, i + 9) * 90), 1.5f, C(255, 255, 255, 120 + (int)(110 * MathF.Sin((t * 2) + j))));
            for (var j = 0; j < 3; j++)
            {
                var o = j * 1.7f;
                Ribbon(v, x - (pw / 2), x + (pw / 2), 22, ax => 62 + (j * 15) + (MathF.Sin((ax * 0.03f) + (t * 0.5f) + o) * 13), ax => 52 + (MathF.Sin((ax * 0.045f) + (t * 0.7f) + o) * 14), j == 1 ? C(176, 150, 255, 130) : C(110, 246, 206, 140));
            }

            ScenePainter.Crag(v, [new(x - (pw * 0.6f), 176), new(x - (pw * 0.34f), 158), new(x - (pw * 0.2f), 146), new(x - (pw * 0.04f), 166), new(x + (pw * 0.12f), 182), new(x + (pw * 0.3f), F)], F, C(140, 176, 222), i + 3);
            ScenePainter.Crag(v, [new(x - (pw * 0.14f), F - 8), new(x + (pw * 0.06f), 172), new(x + (pw * 0.18f), 156), new(x + (pw * 0.3f), 132), new(x + (pw * 0.42f), 154), new(x + (pw * 0.62f), 172)], F, C(170, 202, 236), i + 8);
            v.Fan(new Vector2(x + (pw * 0.3f), 142), new Vector2[] { new(x + (pw * 0.2f), 153), new(x + (pw * 0.3f), 131), new(x + (pw * 0.41f), 152), new(x + (pw * 0.36f), 150), new(x + (pw * 0.32f), 158), new(x + (pw * 0.27f), 149) }, C(250, 254, 255));
            v.Fan(new Vector2(x - (pw * 0.2f), 152), new Vector2[] { new(x - (pw * 0.29f), 156), new(x - (pw * 0.2f), 145), new(x - (pw * 0.11f), 158), new(x - (pw * 0.16f), 157), new(x - (pw * 0.2f), 163), new(x - (pw * 0.24f), 156) }, C(232, 242, 255));
            v.Dl.PopClipRect();
            v.Line(x, 34, x, F - 12, line, 4.4f);
            v.Line(x, 34, x, F - 12, C(224, 244, 255), 2.4f);
            v.Line(x - (pw / 2) + 17, 120, x + (pw / 2) - 17, 120, line, 4.4f);
            v.Line(x - (pw / 2) + 17, 120, x + (pw / 2) - 17, 120, C(224, 244, 255), 2.4f);
        }

        for (var i = 0; i <= n; i++)
        {
            Column(v, i * pw, 34, F - 12, 11, ice, line, false);
            v.Line((i * pw) - 4, 44, (i * pw) - 7, 160, C(255, 255, 255, 170), 2.6f);
            v.Line((i * pw) + 3, 90, (i * pw) + 5, 180, C(255, 255, 255, 90), 1.6f);
        }

        // Carámbanos del techo.
        GameArt.Grad(v, -Out, -Out, w + Out, 16, C(232, 248, 255), C(196, 230, 250));
        for (var i = 0; i < (int)(w / 15) + 2; i++)
        {
            var x = (i * 15) - 4;
            var l = 12 + (Rnd(i, 6) * 34);
            v.Tri(x - 7, 14, x + 7, 14, x, 14 + l, C(212, 240, 254), line, 1.1f);
            v.Tri(x - 5, 14, x - 0.6f, 14, x - 0.4f, 10 + l, C(255, 255, 255, 190));
        }

        // Estatua de hielo de un moogle.
        Skirting(v, w, C(170, 210, 238), line, 12);
        Tiles(v, w, C(190, 226, 246), C(128, 172, 216), C(224, 244, 254, 150), C(94, 134, 186, 90));
        for (var i = 0; i <= n; i++)
            GameArt.Grad(v, (i * pw) - 11, F + 1, (i * pw) + 11, F + 54, C(236, 250, 255, 130), C(236, 250, 255, 0));

        foreach (var s in new[] { -1, 1 })
        {
            var x = s < 0 ? Math.Max(20, w * 0.05f) : w - Math.Max(20, w * 0.05f);
            foreach (var (dx, hh, ww) in new[] { (-12f, 44f, 9f), (10f, 58f, 11f), (0f, 80f, 13f) })
            {
                var y = F + 32;
                v.Poly(new Vector2[] { new(x + dx - ww, y), new(x + dx - (ww * 0.7f), y - (hh * 0.7f)), new(x + dx, y - hh), new(x + dx + (ww * 0.8f), y - (hh * 0.66f)), new(x + dx + ww, y) }, C(166, 214, 246), line, 1.5f);
                v.Poly(new Vector2[] { new(x + dx - ww + 2, y - 1), new(x + dx - (ww * 0.6f), y - (hh * 0.68f)), new(x + dx, y - hh + 3), new(x + dx - 1, y - 1) }, C(224, 244, 255));
            }
        }

        for (var i = 0; i < 30; i++)
        {
            var k = ((t * 0.08f * (0.7f + Rnd(i, 2))) + Rnd(i, 3)) % 1;
            v.Circle((Rnd(i, 4) * w) + (MathF.Sin((t * 0.9f) + i) * 14), k * 330, 1.2f + (Rnd(i, 5) * 1.4f), C(255, 255, 255, 220));
        }

        Glow(v, cx, 250, 150, C(255, 255, 255), 0.5f);
    }

    // ---------------- 8: el salón de baile encantado ----------------

    private static void Ballroom(Vg v, float w, float t)
    {
        var line = C(34, 22, 48);
        var cx = w / 2;
        var flash = MathF.Max(0, 1 - ((t % 9.4f) * 5)) * 0.8f;
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(54, 34, 78), C(104, 64, 112));
        for (var x = -Out; x < w + Out; x += 30)
        {
            GameArt.Side(v, x, -Out, x + 15, F, C(82, 52, 104, 90), C(82, 52, 104, 0));
            v.Fan(new Vector2(x + 15, 62 + ((int)(x / 30) % 2 * 30)), new Vector2[] { new(x + 15, 52 + ((int)(x / 30) % 2 * 30)), new(x + 20, 62 + ((int)(x / 30) % 2 * 30)), new(x + 15, 72 + ((int)(x / 30) % 2 * 30)), new(x + 10, 62 + ((int)(x / 30) % 2 * 30)) }, C(150, 104, 156, 80));
        }

        // Ventanales con luna y relámpagos, y cortinones.
        var gap = Math.Clamp(w * 0.33f, 150, 230);
        for (var i = -1; i <= 1; i++)
        {
            var x = cx + (i * gap);
            Arch(v, x, F - 12, 42, 178, C(196, 156, 96), line, 2.2f);
            Arch(v, x, F - 12, 36, 170, Vg.Mix(C(34, 42, 96), C(206, 214, 255), flash), line, 1.5f);
            if (i == -1)
            {
                Glow(v, x + 6, 82, 44, C(226, 214, 255), 1.4f);
                v.Circle(x + 6, 82, 14, C(246, 236, 250));
                v.Circle(x + 2, 78, 2.4f, C(214, 200, 226));
            }

            for (var j = 0; j < 3; j++)
                v.Ellipse(x - 20 + (((t * 4) + (j * 26)) % 52), 110 + (j * 13), 15, 4, C(120, 116, 170, 110));
            v.Line(x, 24, x, F - 12, C(196, 156, 96), 3);
            foreach (var y in new[] { 74f, 112f, 150f })
                v.Line(x - 36, y, x + 36, y, C(196, 156, 96), 2.4f);
            foreach (var s in new[] { -1, 1 })
            {
                var sway = MathF.Sin((t * 0.8f) + i + s) * 2;
                v.Fan(new Vector2(x + (s * 44), 90), new Vector2[] { new(x + (s * 12), 8), new(x + (s * 66), 8), new(x + (s * 62), 70), new(x + (s * 58) + sway, F - 10), new(x + (s * 38) + sway, F - 10), new(x + (s * 42), 118), new(x + (s * 26), 70) }, C(140, 42, 84), line, 1.7f);
                foreach (var d in new[] { 0f, 7f, 14f })
                    v.Curve(x + (s * (28 + d)), 12, x + (s * (44 + (d * 0.6f))), 90, x + (s * (43 + (d * 0.8f))) + sway, F - 12, C(196, 76, 116, 150), 2);
                Craft.Round(v, x + (s * 50) - 11, 115, x + (s * 50) + 11, 122, 3, C(240, 196, 104), line, 1.3f);
            }

            Craft.Round(v, x - 70, 2, x + 70, 12, 4, C(214, 168, 92), line, 1.6f);
        }

        // Retratos: los ojos te siguen.
        foreach (var s in new[] { -1, 1 })
        {
            var x = cx + (s * gap / 2);
            var p = v.At(new Vector2(x, 76), s * 0.06f);
            Craft.Frame(p, -21, -27, 21, 27, 6, C(222, 176, 92), C(88, 70, 108));
            p.Fan(new Vector2(0, 6), new Vector2[] { new(-12, 21), new(-10, -2), new(-9, -13), new(-4, -7), new(4, -7), new(9, -13), new(10, -2), new(12, 21) }, C(196, 188, 214), line, 1.2f);
            var look = MathF.Sin(t * 0.5f) * 2;
            foreach (var e in new[] { -4.4f, 4.4f })
            {
                p.Circle(e, 0, 3, C(255, 246, 200));
                p.Circle(e + (look * 0.5f), 0, 1.4f, C(170, 40, 60));
            }

            p.Circle(0, 6, 1.8f, C(200, 100, 120));
        }

        // Lámpara de araña torcida.
        var ch = v.At(new Vector2(cx, -8), MathF.Sin(t * 0.7f) * 0.06f);
        ch.Line(0, 0, 0, 34, C(196, 156, 96), 2.6f);
        Glow(ch, 0, 52, 90, C(150, 255, 220), 1.5f);
        ch.Ellipse(0, 44, 10, 12, C(222, 176, 92), line, 1.5f);
        ch.Ellipse(0, 58, 52, 8, 0, line, 5.4f);
        ch.Ellipse(0, 58, 52, 8, 0, C(222, 176, 92), 3.2f);
        for (var i = -2; i <= 2; i++)
        {
            ch.Curve(0, 48, i * 14, 64, i * 25, 56, C(222, 176, 92), 2.4f);
            Craft.Candle(ch, i * 25, 56 - (MathF.Abs(i) % 2 * 3), 2.8f, 9, t, i);
            ch.Circle(i * 25, 44 - (MathF.Abs(i) % 2 * 3), 4, C(120, 255, 214, 130));
            ch.Tri((i * 25) - 2.4f, 63, (i * 25) + 2.4f, 63, i * 25, 72, C(206, 236, 255, 220), line, 0.8f);
        }

        Skirting(v, w, C(120, 74, 92), line, 13);
        Tiles(v, w, C(96, 70, 112), C(58, 40, 78), C(196, 176, 206, 170), 0);

        // Fantasmitas que bailan al fondo.
        for (var i = 0; i < 3; i++)
        {
            var a = (t * 0.5f) + (i * MathF.Tau / 3);
            var g = v.At(new Vector2(cx + (MathF.Cos(a) * w * 0.32f), 178 + (MathF.Sin(a) * 8)), MathF.Sin(t + i) * 0.12f, 0.8f);
            var col = C(214, 226, 255, 70 + (int)(30 * MathF.Sin(a)));
            g.Fan(new Vector2(0, -14), new Vector2[] { new(-11, 8), new(-12, -16), new(-7, -28), new(0, -31), new(7, -28), new(12, -16), new(11, 8), new(6, 3), new(0, 9), new(-6, 3) }, col, C(255, 255, 255, 80), 1.1f);
            g.Circle(-4, -18, 1.8f, C(50, 40, 90, 150));
            g.Circle(4, -18, 1.8f, C(50, 40, 90, 150));
        }

        // Niebla por el suelo.
        for (var i = 0; i < 6; i++)
            v.Ellipse(((i * w / 5) + (t * (5 + i))) % (w + 160) - 80, F + 34 + (Rnd(i, 3) * 80), 74, 9, C(196, 180, 236, 34));
        Motes(v, w, t, 12, C(150, 255, 214, 200), 50, 300, 8);
    }

    // ---------------- 9: el jardín de las nubes ----------------

    private static void Clouds(Vg v, float w, float t)
    {
        var marble = C(246, 242, 236);
        var line = C(128, 126, 164);
        var cx = w / 2;
        GameArt.Grad(v, -Out, -Out, w + Out, F + 10, C(112, 178, 246), C(255, 232, 220));

        // Sol, arcoíris e islas flotantes.
        ScenePainter.SunDisc(v, w * 0.8f, 54, 20, C(255, 232, 160), 1, t);
        var hues = new[] { C(255, 150, 150, 110), C(255, 204, 130, 110), C(255, 246, 150, 110), C(160, 232, 170, 110), C(140, 200, 255, 110), C(200, 170, 255, 110) };
        for (var i = 0; i < 6; i++)
            v.Arc(cx - (w * 0.06f), 214, (w * 0.4f) - (i * 6), 178 - (i * 6), -MathF.PI, 0, hues[i], 6);
        foreach (var (x, y, k, s) in new[] { (w * 0.17f, 98f, 1f, 1), (w * 0.52f, 70f, 0.7f, 2), (w * 0.86f, 132f, 0.85f, 3) })
            Island(v.At(new Vector2(x, y + (MathF.Sin((t * 0.7f) + s) * 4)), 0, k), t, s);
        for (var i = 0; i < 5; i++)
            GameArt.Cloud(v, (((i * w * 0.27f) + (t * (3 + (i % 2 * 3)))) % (w + 180)) - 90, 34 + (i * 31 % 118), 0.8f + (i % 3 * 0.24f), C(255, 255, 255), C(222, 230, 250), 0);

        // Columnata de mármol, con alguna columna rota.
        var n = Math.Max(4, (int)(w / 104));
        for (var i = 0; i <= n; i++)
        {
            var x = i * w / n;
            var broken = i % 3 == 2;
            Column(v, x, broken ? 132 : 62, F - 12, 11, marble, line);
            if (broken)
                v.Poly(new Vector2[] { new(x - 12, 122), new(x - 6, 112), new(x + 2, 118), new(x + 9, 108), new(x + 12, 122) }, marble, line, 1.5f);
            Vine(v, x + 8, broken ? 126 : 56, 44 + (Rnd(i, 4) * 36), C(118, 178, 110), t, i);
            for (var j = 0; j < 3; j++)
                MogPainter.Blossom(v, x + 9 + (MathF.Sin(j * 2) * 5), (broken ? 134 : 66) + (j * 15), 4, C(255, 188, 214), C(255, 240, 180), C(170, 96, 130), j);
        }

        for (var i = 0; i < n; i++)
        {
            if (i % 3 == 2 || (i + 1) % 3 == 2)
                continue;
            var (x0, x1) = (i * w / n, (i + 1) * w / n);
            Craft.Block(v, x0 - 14, 36, x1 + 14, 50, 2, marble, 1.6f);
            for (var x = x0; x < x1; x += 12)
                v.Rect(x, 40, x + 6, 46, C(214, 210, 226));
        }

        // Suelo: nubes y un camino de mármol.
        Tiles(v, w, C(240, 238, 246), C(204, 206, 232), C(255, 252, 244, 190), C(160, 160, 200, 110));
        // Los bordes de nube son bolas pegadas: primero todas las sombras y luego todas las luces.
        foreach (var (y, step, r, soft) in new[] { (F + 1, 21f, 13f, 11f), (H + 4, 34f, 22f, 16f) })
        {
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < (int)(w / step) + 3; i++)
                {
                    var rr = r + (Rnd(i, (int)step) * soft * (0.5f + (0.5f * MathF.Sin(i * 0.9f))));
                    v.Circle((i * step) - 14 - (pass * 1.5f), y - (pass * 3.4f), rr - (pass * 1.6f), pass == 0 ? C(208, 218, 244) : C(255, 255, 255));
                }
            }
        }

        // Pájaros lejanos y plumas.
        for (var i = 0; i < 4; i++)
        {
            var (x, y) = ((((i * 90) + (t * 16)) % (w + 60)) - 30, 60 + (i * 14) + (MathF.Sin(t + i) * 5));
            var f = MathF.Sin((t * 7) + i) * 4;
            v.Curve(x - 9, y - f, x - 4, y - 5, x, y, C(96, 108, 160), 1.8f);
            v.Curve(x + 9, y - f, x + 4, y - 5, x, y, C(96, 108, 160), 1.8f);
        }

        Motes(v, w, t, 14, C(255, 255, 255, 230), 40, 310, 8, 1.8f);
    }

    private static void Island(Vg v, float t, int seed)
    {
        v.Fan(new Vector2(0, 8), new Vector2[] { new(-36, 0), new(36, 0), new(27, 12), new(15, 17), new(8, 32), new(-3, 38), new(-9, 24), new(-22, 17) }, C(178, 148, 150), C(110, 90, 122), 1.6f);
        v.Fan(new Vector2(-8, 8), new Vector2[] { new(-32, 2), new(4, 2), new(0, 26), new(-7, 22), new(-20, 14) }, C(206, 176, 170));
        v.Ellipse(0, 0, 37, 8, C(140, 202, 128), C(84, 130, 98), 1.5f);
        v.Ellipse(-6, -2, 25, 4, C(176, 226, 148));
        v.Stroke(-12, 14, -8, 22, -4, 34, C(120, 96, 118, 190), 1.4f);
        v.Stroke(14, 12, 10, 20, 6, 28, C(120, 96, 118, 170), 1.2f);
        v.Stroke(-24, 12, -20, 15, -15, 20, C(236, 210, 200, 190), 1.6f);
        v.Curve(13, -2, 12, -14, 15, -24, C(140, 98, 86), 4);
        ScenePainter.Foliage(v, 15, -30, 15, C(255, 190, 210), seed * 7, t);
        if (seed == 1)
        {
            // Una casita con su chimenea.
            v.Rect(-23, -17, -5, -1, C(255, 246, 226), C(120, 96, 120), 1.3f);
            v.Tri(-27, -16, -1, -16, -14, -28, C(226, 112, 106), C(120, 60, 80), 1.3f);
            v.Rect(-17, -10, -11, -1, C(150, 104, 90));
            v.Circle(-14, -21, 1.8f, C(255, 236, 160));
        }
        else
        {
            for (var i = 0; i < 3; i++)
                GameArt.Flower(v, -24 + (i * 9), 0, 9 + (i % 2 * 4), i % 2 == 0 ? C(255, 230, 140) : C(190, 180, 255), t);
        }

        // Cascadita.
        for (var i = 0; i < 3; i++)
            v.Line(-29 + (i * 2.2f), 4, -30 + (i * 2.2f), 28 + (MathF.Sin((t * 6) + i) * 4), C(214, 242, 255, 170), 1.8f);
    }

    // ---------------- 10: el observatorio ----------------

    private static void Stars(Vg v, float w, float t)
    {
        var gold = C(232, 190, 104);
        var line = C(24, 20, 56);
        var cx = w / 2;
        GameArt.Grad(v, -Out, -Out, w + Out, F, C(20, 16, 58), C(74, 52, 128));

        // Nebulosas y estrellas.
        foreach (var (x, y, r, c) in new[] { (w * 0.22f, 70f, 90f, C(214, 110, 220)), (w * 0.7f, 50f, 110f, C(90, 140, 255)), (w * 0.5f, 130f, 100f, C(150, 100, 240)) })
            Glow(v, x, y, r, c, 0.85f);
        for (var i = 0; i < 70; i++)
        {
            var (x, y) = (Rnd(i, 1) * w, Rnd(i, 2) * 196);
            var a = 0.4f + (0.6f * MathF.Abs(MathF.Sin((t * (0.6f + Rnd(i, 3))) + i)));
            if (i % 7 == 0)
                v.Star(x, y, 3.2f, C(255, 246, 206, (int)(255 * a)));
            else
                v.Circle(x, y, 0.8f + (Rnd(i, 4) * 0.7f), C(255, 255, 255, (int)(230 * a)));
        }

        // La constelación del moogle.
        var m = v.At(new Vector2(cx, 86), MathF.Sin(t * 0.2f) * 0.05f);
        Span<Vector2> p = stackalloc Vector2[] { new(0, -16), new(-13, -14), new(-19, -26), new(-24, -8), new(-22, 6), new(-10, 14), new(0, 16), new(10, 14), new(22, 6), new(24, -8), new(19, -26), new(13, -14) };
        m.Outline(p, C(186, 200, 255, 130), 1.4f);
        m.Line(0, -16, 0, -36, C(186, 200, 255, 130), 1.4f);
        foreach (var q in p)
            m.Star(q.X, q.Y, 3, C(255, 246, 206));
        m.Circle(0, -40, 5.4f, C(255, 150, 170, 210));
        Glow(m, 0, -40, 17, C(255, 160, 180), 2);

        // Estrella fugaz.
        var k = (t % 5.6f) / 0.9f;
        if (k < 1)
        {
            var s = new Vector2((w * 0.86f) - (k * w * 0.5f), 16 + (k * 78));
            for (var i = 0; i < 9; i++)
                v.Circle(s.X + (i * 5), s.Y - (i * 1.9f), 2.6f - (i * 0.25f), C(255, 246, 206, (int)(230 * (1 - k) * (1 - (i / 9f)))));
        }

        // Costillas de la cúpula.
        for (var i = 0; i < 7; i++)
        {
            var x = i * w / 6;
            v.Curve(x, F - 10, x + ((cx - x) * 0.2f), 70, cx + ((x - cx) * 0.3f), -Out, line, 9);
            v.Curve(x, F - 10, x + ((cx - x) * 0.2f), 70, cx + ((x - cx) * 0.3f), -Out, C(120, 92, 146), 6);
            v.Curve(x - 1, F - 10, x - 1 + ((cx - x) * 0.2f), 70, cx - 1 + ((x - cx) * 0.3f), -Out, C(220, 184, 220, 130), 1.6f);
        }

        // Esfera armilar que gira, a un lado, y el gran telescopio, al otro.
        var o = v.At(new Vector2(w * 0.16f, 132));
        Craft.Pot(o, 0, 46, 9, 17, 28, C(140, 102, 150));
        o.Line(0, 46, 0, 32, line, 6);
        o.Line(0, 46, 0, 32, gold, 3.4f);
        Glow(o, 0, 0, 50, C(255, 220, 130), 1.3f);
        o.Circle(0, 0, 9, C(255, 208, 96), line, 1.5f);
        o.Circle(-2.6f, -3, 3, C(255, 246, 200));
        for (var i = 0; i < 3; i++)
        {
            var r = 20 + (i * 8);
            var ring = o.At(Vector2.Zero, 0.4f + (i * 1.1f));
            ring.Ellipse(0, 0, r, r * 0.42f, 0, line, 3.4f);
            ring.Ellipse(0, 0, r, r * 0.42f, 0, gold, 1.9f);
            var (s, c) = MathF.SinCos((t * (0.9f - (i * 0.2f))) + (i * 2));
            ring.Circle(c * r, s * r * 0.42f, 3.4f + i, i switch { 0 => C(240, 128, 110), 1 => C(120, 190, 240), _ => C(176, 220, 150) }, line, 1.2f);
        }

        var tel = v.At(new Vector2(w * 0.86f, 150));
        tel.Line(0, 0, -17, F - 158, line, 6);
        tel.Line(0, 0, 17, F - 158, line, 6);
        tel.Line(0, 0, -17, F - 158, C(150, 104, 90), 3.6f);
        tel.Line(0, 0, 17, F - 158, C(150, 104, 90), 3.6f);
        var tube = tel.At(new Vector2(0, -4), 0.62f + (MathF.Sin(t * 0.3f) * 0.05f));
        tube.Poly(new Vector2[] { new(-62, -15), new(-10, -11), new(-10, 11), new(-62, 15) }, C(108, 84, 150), line, 1.8f);
        tube.Poly(new Vector2[] { new(-12, -9), new(34, -7), new(34, 7), new(-12, 9) }, C(132, 104, 172), line, 1.8f);
        tube.Rect(34, -5, 46, 5, gold, line, 1.6f);
        foreach (var x in new[] { -62f, -34f, -12f, 14f })
            Craft.Round(tube, x - 3, -17 + (MathF.Abs(x + 62) * 0.09f), x + 3, 17 - (MathF.Abs(x + 62) * 0.09f), 2, gold, line, 1.3f);
        tube.Ellipse(-65, 0, 3, 13, C(180, 226, 255), line, 1.2f);
        tube.Line(-56, -10, 30, -4.6f, C(230, 214, 250, 160), 2.2f);

        Skirting(v, w, C(100, 74, 136), line, 12);
        Tiles(v, w, C(74, 58, 128), C(40, 32, 84), C(98, 78, 156, 160), C(226, 188, 112, 60));

        // Estrella de oro incrustada en el suelo.
        var f = v.At(new Vector2(cx, F + 62));
        f.Ellipse(0, 0, 118, 30, 0, C(232, 190, 104, 170), 2);
        f.Ellipse(0, 0, 104, 26, 0, C(232, 190, 104, 110), 1.2f);
        Span<Vector2> star = stackalloc Vector2[16];
        for (var i = 0; i < 16; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 16) - (MathF.PI / 2));
            var r = i % 2 == 1 ? 0.3f : i % 4 == 0 ? 1 : 0.62f;
            star[i] = new Vector2(c * 98 * r, s * 24 * r);
        }

        f.Fan(Vector2.Zero, star, C(232, 190, 104, 90), C(255, 226, 150, 170), 1.2f);
        Motes(v, w, t, 16, C(255, 236, 170, 220), 60, 310, 7);
    }
}
