using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>Piezas de dibujo que comparten los escenarios de los minijuegos. Medidas en unidades de la escena (alto = 330).</summary>
internal static class GameArt
{
    /// <summary>Lo que se pinta de más por fuera, para que no se vean bordes cuando tiembla la escena.</summary>
    public const float Spare = 12;

    public static void Grad(Vg v, float x0, float y0, float x1, float y1, uint top, uint bottom)
        => v.Dl.AddRectFilledMultiColor(v.P(x0, y0), v.P(x1, y1), top, top, bottom, bottom);

    public static void Side(Vg v, float x0, float y0, float x1, float y1, uint left, uint right)
        => v.Dl.AddRectFilledMultiColor(v.P(x0, y0), v.P(x1, y1), left, right, right, left);

    /// <summary>Franja de terreno de lado a lado, con el borde de arriba dado por <paramref name="top"/>.</summary>
    public static void Ground(Vg v, float w, Func<float, float> top, float bottom, uint col, uint rim = 0, float thick = 1.6f)
    {
        var n = (int)((w + (Spare * 2)) / 10) + 1;
        var d = (w + (Spare * 2)) / n;
        Span<Vector2> pts = stackalloc Vector2[Math.Min(n + 1, 128)];
        n = pts.Length - 1;
        for (var i = 0; i <= n; i++)
            pts[i] = new Vector2((i * d) - Spare, top((i * d) - Spare));
        var flags = v.Dl.Flags;
        v.Dl.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
        for (var i = 0; i < n; i++)
            v.Dl.AddQuadFilled(v.P(pts[i]), v.P(pts[i + 1]), v.P(pts[i + 1].X, bottom), v.P(pts[i].X, bottom), col);
        v.Dl.Flags = flags;
        v.Outline(pts[..(n + 1)], rim == 0 ? col : rim, thick, false);
    }

    /// <summary>Matita de hierba.</summary>
    public static void Tuft(Vg v, float x, float y, float h, uint col, float t)
    {
        var sway = MathF.Sin((t * 1.6f) + (x * 0.05f)) * h * 0.14f;
        for (var i = -2; i <= 2; i++)
            v.Curve(x + (i * h * 0.16f), y, x + (i * h * 0.2f), y - (h * 0.5f), x + (i * h * 0.34f) + sway, y - (h * (1 - (MathF.Abs(i) * 0.2f))), i % 2 == 0 ? col : Vg.Lighten(col, 0.18f), MathF.Max(1, h * 0.13f));
    }

    public static void Flower(Vg v, float x, float y, float h, uint petal, float t)
    {
        var sway = MathF.Sin((t * 1.3f) + x) * 1.4f;
        v.Curve(x, y, x, y - (h * 0.5f), x + sway, y - h, Vg.Col(84, 142, 78), 1.4f);
        MogPainter.Blossom(v, x + sway, y - h, h * 0.32f, petal, Vg.Col(255, 220, 110), Vg.Darken(petal, 0.4f), sway * 0.1f);
    }

    /// <summary>Nube con volumen; el centro en (x, y).</summary>
    public static void Cloud(Vg v, float x, float y, float k, uint light, uint shade, uint line)
    {
        ReadOnlySpan<Vector3> puffs = [new(-24, 3, 11), new(-10, -5, 14), new(8, -8, 16), new(24, 1, 12), new(0, 5, 13), new(14, 6, 11)];
        Craft.Cloud(v.At(new Vector2(x, y), 0, k), puffs, light, shade, line);
    }

    /// <summary>Moogle con los pies en (x, y). <paramref name="flip"/> lo pone mirando al otro lado.</summary>
    public static Vg Mog(Vg v, float x, float y, float k, MogLook look, in MogPose pose, float t, bool flip = false, bool shadow = true)
    {
        var m = v.At(new Vector2(x, y), 0, k);
        if (shadow)
            Craft.Shadow(m, pose.X, 0, 25 - Math.Min(12, pose.Jump * 0.12f), 4);
        if (flip)
            m.Stretch *= new Vector2(-1, 1);
        MogPainter.Draw(m, look, pose, t);
        return m;
    }

    /// <summary>Un moogle inventado, siempre el mismo para el mismo número.</summary>
    public static MogLook Friend(int seed, string? fur = null, string? pom = null, string? hat = null, string? outfit = null, string? wings = null)
    {
        var rng = new Random(seed);
        string[] furs = { "fur_white", "fur_cream", "fur_pink", "fur_sky", "fur_mint", "fur_lavender", "fur_peach", "fur_gray" };
        string[] poms = { "pom_red", "pom_blue", "pom_yellow", "pom_green", "pom_purple", "pom_orange", "pom_pink" };
        string[] wing = { "wing_purple", "wing_pink", "wing_teal", "wing_orange" };
        return new MogLook(Stage.Adult, Form.Classic, fur ?? furs[rng.Next(furs.Length)], pom ?? poms[rng.Next(poms.Length)], wings ?? wing[rng.Next(wing.Length)], hat ?? "hat_none", "acc_none")
        {
            Outfit = outfit ?? "outfit_none",
            Ears = Enum.GetValues<EarType>()[rng.Next(Enum.GetValues<EarType>().Length)],
            Busy = true,
        };
    }

    /// <summary>Postura de reposo: respira, mueve un poco las alas y parpadea.</summary>
    public static MogPose Idle(float t, float seed = 0)
    {
        var p = MogPose.Neutral;
        p.Bob = MathF.Sin((t * 2.2f) + seed) * 1;
        p.Wing = MathF.Sin((t * 2) + seed) * 0.16f;
        p.Sway = MathF.Sin((t * 1.4f) + seed) * 0.4f;
        if (((t + (seed * 1.7f)) % 3.9f) < 0.13f)
            p.Eyes = Eyes.Closed;
        return p;
    }

    /// <summary>Da saltos de alegría.</summary>
    public static MogPose Cheer(float t, float seed = 0)
    {
        var p = MogPose.Neutral;
        var k = MathF.Abs(MathF.Sin((t * 5) + seed));
        p.Jump = k * 16;
        p.Squash = k < 0.2f ? 0.07f * (1 - (k / 0.2f)) : -0.03f;
        p.Wing = MathF.Sin(t * 20) * 0.5f;
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-29, -82 + (MathF.Sin(t * 11) * 5));
        p.HandR = new Vector2(29, -82 - (MathF.Sin(t * 11) * 5));
        p.Eyes = Eyes.Happy;
        p.Mouth = Mouth.Open;
        return p;
    }

    /// <summary>Se ha quedado chafado.</summary>
    public static MogPose Glum(float t)
    {
        var p = MogPose.Neutral;
        p.Dip = 3;
        p.HeadY = 2;
        p.HeadTilt = MathF.Sin(t * 1.6f) * 0.06f;
        p.Eyes = Eyes.Sad;
        p.Mouth = Mouth.Frown;
        p.Brow = -0.7f;
        return p;
    }

    public static MogPose Dizzy(float t)
    {
        var p = MogPose.Neutral;
        p.Tilt = MathF.Sin(t * 7) * 0.13f;
        p.HeadTilt = MathF.Sin((t * 7) + 1) * 0.12f;
        p.Eyes = Eyes.Dizzy;
        p.Mouth = Mouth.Flat;
        return p;
    }

    /// <summary>Guirnalda de bombillas o banderines entre dos puntos.</summary>
    public static void Garland(Vg v, Vector2 a, Vector2 b, float sag, float t, bool lights, float step = 16)
    {
        var mid = ((a + b) / 2) + new Vector2(0, sag);
        v.Curve(a.X, a.Y, mid.X, mid.Y, b.X, b.Y, Vg.Col(96, 62, 58), 1.6f);
        var n = Math.Max(2, (int)(Vector2.Distance(a, b) / step));
        for (var i = 1; i < n; i++)
        {
            var p = MogPainter.Quad(a, mid, b, i / (float)n);
            var col = Vg.Hsv((i * 0.17f) + 0.02f, 0.55f, 0.95f);
            if (lights)
            {
                var on = 0.6f + (0.4f * MathF.Sin((t * 3) + (i * 1.9f)));
                v.Circle(p.X, p.Y + 4, 8, Vg.WithAlpha(col, 0.2f * on));
                v.Ellipse(p.X, p.Y + 4, 2.6f, 3.4f, Vg.Mix(Vg.Darken(col, 0.3f), Vg.Lighten(col, 0.5f), on), Vg.Darken(col, 0.45f), 0.9f);
                v.Rect(p.X - 1.2f, p.Y - 0.6f, p.X + 1.2f, p.Y + 1.2f, Vg.Col(96, 62, 58));
            }
            else
            {
                var w = MathF.Sin((t * 2.2f) + i) * 1.2f;
                v.Tri(p.X - 5, p.Y, p.X + 5, p.Y, p.X + w, p.Y + 11, col, Vg.Darken(col, 0.4f), 1.1f);
                v.Line(p.X - 3, p.Y + 1.6f, p.X + (w * 0.4f), p.Y + 7, Vg.Lighten(col, 0.4f), 1.1f);
            }
        }
    }

    /// <summary>Globo con su cuerda; el centro del globo en (0, 0), de unas 13 unidades de radio.</summary>
    public static void Balloon(Vg v, uint col, float t, float length = 16)
    {
        var line = ScenePainter.Ink(col);
        var sway = MathF.Sin(t * 2.4f) * 2;
        v.Curve(0, 15, sway, 15 + (length / 2), 0, 15 + length, Vg.Col(120, 92, 92), 1.2f);
        v.Tri(-2.6f, 17, 2.6f, 17, 0, 13, col, line, 1);
        v.Fan(new Vector2(0, -1), new Vector2[] { new(0, -15), new(8, -12.4f), new(12.4f, -5), new(11.4f, 3), new(6.4f, 10), new(0, 14), new(-6.4f, 10), new(-11.4f, 3), new(-12.4f, -5), new(-8, -12.4f) }, Vg.Darken(col, 0.14f), line, 1.4f);
        v.Ellipse(-1.2f, -3, 9.6f, 9.6f, col);
        v.At(new Vector2(-5, -7.4f), -0.6f).Ellipse(0, 0, 3.6f, 2, Vg.Col(255, 255, 255, 180));
    }

    /// <summary>Corazón de vida: lleno o gastado.</summary>
    public static void Life(Vg v, bool full)
    {
        v.Heart(0, 0, 11.6f, MogPainter.Line);
        v.Heart(0, 0, 9.4f, full ? Vg.Col(236, 84, 104) : Vg.Col(92, 80, 92));
        if (full)
            v.Ellipse(-3.6f, -3.4f, 2.2f, 1.6f, Vg.Col(255, 220, 222));
    }

    /// <summary>Reloj de bolsillo.</summary>
    public static void Clock(Vg v, float t)
    {
        v.Rect(-2.4f, -14, 2.4f, -10, Craft.Gold, MogPainter.Line, 1);
        v.Arc(0, -14, 3, 2.6f, 0, MathF.Tau, MogPainter.Line, 1.6f);
        v.Circle(0, 0, 11, Craft.Gold, MogPainter.Line, 1.5f);
        v.Circle(0, 0, 8.2f, Vg.Col(255, 252, 240), Vg.Darken(Craft.Gold, 0.3f), 1);
        for (var i = 0; i < 12; i += 3)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
            v.Circle(s * 6.4f, c * 6.4f, 0.8f, MogPainter.Line);
        }

        var a = t * 1.4f;
        v.Line(0, 0, MathF.Sin(a) * 5.6f, -MathF.Cos(a) * 5.6f, Vg.Col(206, 74, 74), 1.3f);
        v.Line(0, 0, 3, -2.6f, MogPainter.Line, 1.6f);
        v.Circle(0, 0, 1.2f, MogPainter.Line);
    }

    /// <summary>Lupa; el centro del cristal en (0, 0).</summary>
    public static void Lens(Vg v)
    {
        v.Line(6.4f, 6.4f, 14, 14, MogPainter.Line, 6);
        v.Line(6.8f, 6.8f, 13.6f, 13.6f, Vg.Col(176, 104, 66), 3.6f);
        v.Circle(0, 0, 9.4f, Vg.Col(206, 238, 255, 190), MogPainter.Line, 4);
        v.Arc(0, 0, 9.4f, 9.4f, 0, MathF.Tau, Craft.Gold, 2);
        v.Curve(-5.4f, -1, -5, -5, -1, -5.6f, Vg.Col(255, 255, 255, 230), 1.7f);
    }

    public static void Shield(Vg v)
    {
        var col = Vg.Col(96, 160, 224);
        v.Fan(new Vector2(0, -1), new Vector2[] { new(0, -13), new(5, -10.6f), new(11, -10), new(10.6f, 0), new(7, 7.6f), new(0, 13), new(-7, 7.6f), new(-10.6f, 0), new(-11, -10), new(-5, -10.6f) }, Vg.Darken(col, 0.16f), MogPainter.Line, 1.6f);
        v.Fan(new Vector2(0, -1), new Vector2[] { new(0, -9.6f), new(4.6f, -7.6f), new(8, -7.4f), new(7.6f, -0.4f), new(5, 5.4f), new(0, 9.6f), new(-5, 5.4f), new(-7.6f, -0.4f), new(-8, -7.4f), new(-4.6f, -7.6f) }, col, Craft.Gold, 1.4f);
        GardenPainter.FatStar(v, 0, -0.6f, 5, Vg.Col(255, 224, 120));
    }

    public static void Magnet(Vg v)
    {
        var red = Vg.Col(226, 78, 84);
        v.Arc(0, -1, 7.4f, 8, MathF.PI, MathF.Tau, MogPainter.Line, 8.4f);
        v.Line(-7.4f, -1.4f, -7.4f, 8.6f, MogPainter.Line, 8.4f);
        v.Line(7.4f, -1.4f, 7.4f, 8.6f, MogPainter.Line, 8.4f);
        v.Arc(0, -1, 7.4f, 8, MathF.PI, MathF.Tau, red, 5.6f);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Line(s * 7.4f, -1.4f, s * 7.4f, 3.4f, red, 5.6f);
            v.Line(s * 7.4f, 3.2f, s * 7.4f, 7.8f, Vg.Col(240, 240, 246), 5.6f);
        }

        v.Arc(-0.6f, -1.6f, 8, 8.8f, 3.5f, 4.5f, Vg.Col(255, 200, 196), 1.5f);
    }

    /// <summary>Burbuja que protege, con su brillo.</summary>
    public static void Bubble(Vg v, float r, float t, float alpha = 1)
    {
        var wob = 1 + (MathF.Sin(t * 5) * 0.025f);
        v.Ellipse(0, 0, r * wob, r / wob, Vg.Col(150, 214, 255, (int)(46 * alpha)), Vg.Col(206, 240, 255, (int)(210 * alpha)), 2);
        v.Arc(0, 0, r * 0.84f, r * 0.84f, 3.5f, 4.5f, Vg.Col(255, 255, 255, (int)(210 * alpha)), 2.8f);
        v.Arc(0, 0, r * 0.84f, r * 0.84f, 0.5f, 1.1f, Vg.Col(255, 210, 246, (int)(170 * alpha)), 2);
        v.Circle(-r * 0.36f, -r * 0.62f, r * 0.07f, Vg.Col(255, 255, 255, (int)(230 * alpha)));
    }

    /// <summary>Foco: un cono de luz desde arriba.</summary>
    public static void Beam(Vg v, Vector2 from, Vector2 to, float half, uint col, float alpha)
    {
        for (var i = 0; i < 3; i++)
        {
            var h = half * (1 - (i * 0.22f));
            v.Poly(new Vector2[] { from + new Vector2(-5, 0), from + new Vector2(5, 0), to + new Vector2(h, 0), to + new Vector2(-h, 0) }, Vg.WithAlpha(col, alpha));
        }
    }

    /// <summary>Tablón de madera de lado a lado, para suelos.</summary>
    public static void Planks(Vg v, float w, float y0, float y1, int rows, uint col)
    {
        var h = (y1 - y0) / rows;
        for (var r = 0; r < rows; r++)
        {
            var y = y0 + (r * h);
            var tone = Vg.Mix(col, Vg.Darken(col, 0.22f), r % 2 * 0.4f);
            v.Rect(-Spare, y, w + Spare, y + h + 0.5f, tone);
            v.Line(-Spare, y, w + Spare, y, Vg.Darken(col, 0.42f), 1.3f);
            v.Line(-Spare, y + 1.5f, w + Spare, y + 1.5f, Vg.WithAlpha(Vg.Lighten(col, 0.3f), 0.6f), 0.9f);
            for (var x = -Spare + (r * 47 % 90); x < w + Spare; x += 96)
            {
                v.Line(x, y, x, y + h, Vg.Darken(col, 0.42f), 1.3f);
                v.Curve(x + 14, y + (h * 0.5f), x + 38, y + (h * 0.3f), x + 66, y + (h * 0.56f), Vg.WithAlpha(Vg.Darken(col, 0.35f), 0.6f), 0.9f);
                v.Circle(x + 4, y + (h * 0.5f), 0.9f, Vg.Darken(col, 0.5f));
            }
        }
    }
}
