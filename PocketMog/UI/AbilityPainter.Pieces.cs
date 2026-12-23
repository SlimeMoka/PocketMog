using System;
using System.Linq;
using System.Numerics;
using V2 = System.Numerics.Vector2;

namespace PocketMog.UI;

/// <summary>Las piezas con las que se montan los iconos de habilidad y los efectos. Caben en -18..18 y se desvanecen con el color que se les da.</summary>
internal static partial class AbilityPainter
{
    private static V2[] P(params ReadOnlySpan<float> xy)
    {
        var o = new V2[xy.Length / 2];
        for (var i = 0; i < o.Length; i++)
            o[i] = new V2(xy[i * 2], xy[(i * 2) + 1]);
        return o;
    }

    private static V2[] S(params ReadOnlySpan<float> xy) => Craft.Soft(P(xy));

    private static float A(uint col) => (col >> 24) / 255f;

    /// <summary>Tinta del contorno, tan transparente como el color.</summary>
    private static uint InkOf(uint col) => Vg.WithAlpha(Ink, A(col));

    private static uint Glint(uint col, float k = 0.7f) => Vg.WithAlpha(White, A(col) * k);

    private static uint Dim(uint col, float k = 0.4f) => Vg.WithAlpha(C(40, 20, 50), A(col) * k);

    /// <summary>Tramo de aro que afina en las puntas, con su contorno: remolinos, flechas curvas, estelas. <paramref name="tail"/>: donde más ancho es (0..1).</summary>
    private static void Sweep(Vg v, float x, float y, float rx, float ry, float a0, float a1, float w, uint col, bool ink = true, float tail = 0.5f)
    {
        const int n = 26;
        Span<V2> pts = stackalloc V2[(n + 1) * 4];
        Span<uint> cols = stackalloc uint[(n + 1) * 4];
        var flat = MathF.Max(0.5f, ry / rx);
        for (var pass = ink ? 0 : 1; pass < 3; pass++)
        {
            var c = pass switch { 0 => InkOf(col), 1 => col, _ => Vg.WithAlpha(Vg.Lighten(col, 0.65f), 0.8f) };
            for (var j = 0; j <= n; j++)
            {
                var f = j / (float)n;
                var (s, co) = MathF.SinCos(a0 + ((a1 - a0) * f));
                var fat = MathF.Sqrt(MathF.Max(0, MathF.Sin(MathF.PI * (f < tail ? f / tail * 0.5f : 0.5f + ((f - tail) / (1 - tail) * 0.5f)))));
                var half = pass == 0 ? (w * 0.5f * fat) + 1.3f : pass == 1 ? w * 0.5f * fat : w * 0.12f * fat;
                var up = pass == 2 ? w * 0.18f * fat : 0;
                for (var q = 0; q < 4; q++)
                {
                    var d = up + (q switch { 0 => half + 0.35f, 1 => half, 2 => -half, _ => -half - 0.35f });
                    pts[(j * 4) + q] = new V2(x + (co * (rx + d)), y + (s * (ry + (d * flat))));
                    cols[(j * 4) + q] = q is 0 or 3 ? c & 0x00FFFFFF : c;
                }
            }

            v.Sheet(4, n + 1, pts, cols);
        }
    }

    /// <summary>Estrella con las puntas talladas: media cara a la luz y media en sombra.</summary>
    public static void Star(Vg v, float r, uint col)
    {
        const float dip = 0.5f;
        Span<V2> p = stackalloc V2[10];
        for (var i = 0; i < 10; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.PI / 5) - (MathF.PI / 2));
            p[i] = new V2(c, s) * r * (i % 2 == 0 ? 1.08f : dip);
        }

        v.Soft(0, 0, r * 1.6f, r * 1.6f, col, 0.26f);
        v.Star(0, 0, r * 1.3f, InkOf(col));
        v.Fan(V2.Zero, p, col, InkOf(col), MathF.Min(1.7f, r * 0.2f));
        for (var i = 0; i < 10; i += 2)
        {
            var (a, b) = (p[(i + 9) % 10], p[i + 1]);
            v.Tri(0, 0, a.X, a.Y, p[i].X, p[i].Y, Vg.WithAlpha(Vg.Lighten(col, i is 0 or 8 or 6 ? 0.55f : 0.3f), 0.85f));
            v.Tri(0, 0, p[i].X, p[i].Y, b.X, b.Y, Vg.WithAlpha(Vg.Darken(col, i is 2 or 4 ? 0.24f : 0.1f), 0.7f));
        }

        v.Soft(-r * 0.14f, -r * 0.2f, r * 0.4f, r * 0.36f, White, 0.8f * A(col));
    }

    private static V2[] HeartShape(float x, float y, float r)
    {
        var o = new V2[52];
        for (var i = 0; i < o.Length; i++)
        {
            var a = i * MathF.Tau / o.Length;
            var s = MathF.Sin(a);
            o[i] = new V2(x + (r * 1.04f * s * s * s), y + (r * ((-0.86f * MathF.Cos(a)) + (0.3f * MathF.Cos(2 * a)) + (0.13f * MathF.Cos(3 * a)) + (0.04f * MathF.Cos(4 * a)))));
        }

        return o;
    }

    private static void HeartIn(Vg v, float x, float y, float r, uint col)
    {
        v.Fan(new V2(x, y), HeartShape(x, y, r + 0.5f), col, InkOf(col), 2);
        v.Fan(new V2(x, y), HeartShape(x - (r * 0.05f), y - (r * 0.06f), r * 0.8f), Vg.WithAlpha(Vg.Lighten(col, 0.18f), 0.6f));
        v.Soft(x + (r * 0.3f), y + (r * 0.2f), r * 0.5f, r * 0.42f, Vg.Darken(col, 0.3f), 0.5f * A(col));
        v.Stroke(x + (r * 0.84f), y - (r * 0.1f), x + (r * 0.7f), y + (r * 0.4f), x + (r * 0.12f), y + (r * 0.84f), Vg.WithAlpha(Vg.Lighten(col, 0.55f), 0.75f), r * 0.1f);
        v.Soft(x - (r * 0.46f), y - (r * 0.42f), r * 0.36f, r * 0.26f, White, 0.95f * A(col), 0.2f);
        v.Circle(x - (r * 0.74f), y + (r * 0.02f), r * 0.06f, Glint(col, 0.9f));
    }

    /// <summary>Rayo o esquirla que sale del centro hacia arriba, con media cara más clara.</summary>
    private static void Ray(Vg v, float half, float from, float to, uint col)
    {
        v.Fan(new V2(0, (from * 0.7f) + (to * 0.3f)), P(-half, from, -half * 0.5f, (from * 0.6f) + (to * 0.4f), 0, to, half * 0.5f, (from * 0.6f) + (to * 0.4f), half, from), col, InkOf(col), 1.1f);
        v.Poly(P(-half * 0.8f, from, -half * 0.36f, (from * 0.6f) + (to * 0.4f), 0, to * 0.94f, 0, from), Vg.Lighten(col, 0.5f));
    }

    private static void Plus(Vg v, float r, uint col)
    {
        var w = r * 0.38f;
        v.Poly(P(-w, -r, w, -r, w, -w, r, -w, r, w, w, w, w, r, -w, r, -w, w, -r, w, -r, -w, -w, -w), 0, InkOf(col), 2.6f);
        Craft.Round(v, -w, -r, w, r, w * 0.5f, col);
        Craft.Round(v, -r, -w, r, w, w * 0.5f, col);
        v.Line(-w * 0.4f, -r * 0.8f, -w * 0.4f, -w, Glint(col), w * 0.3f);
        v.Line(w * 0.5f, r * 0.8f, w * 0.5f, w, Dim(col, 0.22f), w * 0.4f);
    }

    private static void Arrowhead(Vg v, uint col)
    {
        v.Fan(new V2(0, -1), P(-7.4f, 1, -6, -1.4f, 0, -8.6f, 6, -1.4f, 7.4f, 1, 2.8f, 1, 2.8f, 8, -2.8f, 8, -2.8f, 1), col, InkOf(col), 1.9f);
        v.Tri(0, -7, -5.4f, -0.4f, 0, -0.4f, Vg.WithAlpha(Vg.Lighten(col, 0.45f), 0.9f));
        v.Line(-1.4f, 0.6f, -1.4f, 6.8f, Glint(col, 0.6f), 1);
    }

    public static void Drop(Vg v, uint col)
    {
        v.Fan(new V2(0, 3), S(0, -11.6f, 2.6f, -5.6f, 6.8f, 1, 6.4f, 7.4f, 0, 10.6f, -6.4f, 7.4f, -6.8f, 1, -2.6f, -5.6f), col, InkOf(col), 1.9f);
        v.Soft(1.6f, 6.4f, 4.6f, 3, Vg.Lighten(col, 0.6f), 0.7f * A(col));
        v.Stroke(-4.8f, 5.6f, -5.8f, 0.6f, -2, -5.4f, Glint(col, 0.9f), 1.6f);
        v.Circle(-2.6f, 7, 0.8f, Glint(col, 0.8f));
    }

    public static void Eye(Vg v, uint iris)
    {
        v.Fan(V2.Zero, S(-15.6f, 0.4f, -8.6f, -6.8f, 0, -9.4f, 8.6f, -6.8f, 15.6f, 0.4f, 8.4f, 7, 0, 9, -8.4f, 7), White, Ink, 2);
        v.Soft(0, -7, 12, 4.4f, C(120, 90, 130), 0.34f);
        v.Circle(0, 0, 6.6f, iris, Ink, 1.3f);
        for (var i = 0; i < 14; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 14);
            v.Line(c * 3, s * 3, c * 5.6f, s * 5.6f, Vg.WithAlpha(i % 2 == 0 ? Vg.Lighten(iris, 0.5f) : Vg.Darken(iris, 0.3f), 0.7f), 0.7f);
        }

        v.Circle(0, 0, 3.1f, Ink);
        v.Circle(-2.2f, -2.6f, 1.9f, White);
        v.Circle(2.2f, 2.4f, 0.9f, Glint(iris, 0.8f));
        v.Stroke(-15, -0.6f, 0, -17, 15, -0.6f, Ink, 2.2f, 0.3f);
    }

    public static void Reticle(Vg v, uint col)
    {
        v.Soft(0, 0, 19, 19, col, 0.24f);
        v.Circle(0, 0, 12, 0, InkOf(col), 6);
        v.Circle(0, 0, 12, 0, col, 3.4f);
        v.Arc(0, 0, 12.8f, 12.8f, 3.3f, 5, Vg.Lighten(col, 0.7f), 1.1f);
        v.Arc(0, 0, 11.4f, 11.4f, 0.2f, 1.8f, Vg.Darken(col, 0.24f), 1);
        for (var i = 0; i < 12; i++)
        {
            if (i % 3 == 0)
                continue;
            var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
            v.Line(c * 8.8f, s * 8.8f, c * 10.4f, s * 10.4f, Vg.Lighten(col, 0.3f), 0.9f);
        }

        for (var i = 0; i < 4; i++)
        {
            var r = v.At(V2.Zero, i * MathF.PI / 2);
            r.Poly(P(-2.4f, -17.8f, 2.4f, -17.8f, 1.2f, -6.8f, -1.2f, -6.8f), col, InkOf(col), 1.4f);
            r.Line(-0.8f, -16.6f, -0.4f, -8.4f, Vg.Lighten(col, 0.6f), 0.9f);
        }

        v.Circle(0, 0, 2.8f, col, InkOf(col), 1.3f);
        v.Circle(-0.8f, -0.9f, 0.9f, White);
    }

    private static void Skull(Vg v)
    {
        v.Fan(V2.Zero, S(-10.6f, -3, -8, -10.4f, 0, -13.6f, 8, -10.4f, 10.6f, -3, 7, 3.6f, 6.4f, 9.6f, 0, 10.8f, -6.4f, 9.6f, -7, 3.6f), C(250, 244, 232), Ink, 2);
        v.Soft(3, 4, 8, 6, C(190, 160, 170), 0.5f);
        v.Soft(-3.4f, -9, 4, 2.4f, White, 1);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Ellipse(s * 4, -2.6f, 2.9f, 3.3f, Ink);
            v.Circle((s * 4) - 0.8f, -3.6f, 0.8f, C(180, 130, 170));
        }

        v.Tri(-1.4f, 3.2f, 1.4f, 3.2f, 0, 0.8f, Ink);
        foreach (var x in stackalloc[] { -3.2f, 0f, 3.2f })
            v.Line(x, 6, x, 10, Ink, 1.2f);
    }

    public static void Lock(Vg v)
    {
        v.Arc(0, -2, 6, 7.4f, -MathF.PI, 0, Ink, 5.4f);
        v.Arc(0, -2, 6, 7.4f, -MathF.PI, 0, C(196, 204, 220), 3);
        v.Arc(-0.4f, -2.4f, 6.4f, 7.8f, -2.9f, -1.3f, White, 1);
        Craft.Block(v, -9, -2, 9, 11, 3, C(236, 190, 96), 1.6f);
        Craft.Round(v, -7, 0.2f, 7, 9, 2, 0, C(196, 140, 60), 0.9f);
        foreach (var (x, y) in stackalloc[] { (-6.8f, 0.4f), (6.8f, 0.4f), (-6.8f, 8.8f), (6.8f, 8.8f) })
            v.Circle(x, y, 0.9f, C(255, 236, 170), C(150, 96, 40), 0.6f);
        v.Circle(0, 3, 2.3f, Ink);
        v.Poly(P(-0.9f, 3.4f, 0.9f, 3.4f, 1.5f, 8, -1.5f, 8), Ink);
        v.Arc(0, 3, 2.9f, 2.9f, 0.4f, 2.2f, C(255, 236, 170), 0.7f);
    }

    /// <summary>Espada con la punta hacia arriba: hoja con su vaceo, guarda con gema, puño encordado y pomo.</summary>
    public static void Sword(Vg v, uint blade)
    {
        var ink = InkOf(blade);
        v.Fan(new V2(0, -6), P(-3.5f, 6, -3.8f, -13, -2.6f, -16.4f, 0, -20.6f, 2.6f, -16.4f, 3.8f, -13, 3.5f, 6), blade, ink, 1.7f);
        v.Poly(P(-3.1f, 5.4f, -3.3f, -13, -2.2f, -16, 0, -19.4f, 0, 5.4f), Vg.Lighten(blade, 0.62f));
        v.Poly(P(3.1f, 5.4f, 3.3f, -13, 2.2f, -16, 0, -19.4f, 0, 5.4f), Vg.WithAlpha(Vg.Darken(blade, 0.2f), 0.8f));
        v.Stroke(0, 5, 0, -4, 0, -13, Vg.Darken(blade, 0.34f), 1.7f, 0.2f);
        v.Stroke(-0.4f, 4, -0.4f, -4, -0.4f, -11.4f, Vg.WithAlpha(Vg.Lighten(blade, 0.4f), 0.9f), 0.7f, 0.2f);
        v.Line(-2.4f, -12, -2.2f, -3, Glint(blade, 0.95f), 0.9f);

        // Puño de cuero encordado.
        Craft.Round(v, -2.2f, 8, 2.2f, 16, 1, C(146, 86, 64), ink, 1.5f);
        for (var i = 0; i < 3; i++)
            v.Line(-1.9f, 11.4f + (i * 2), 1.9f, 10 + (i * 2), C(214, 158, 112), 0.8f);
        v.Fan(new V2(0, 6.8f), S(-10.4f, 5, -5, 4.8f, 0, 4, 5, 4.8f, 10.4f, 5, 9.4f, 8.6f, 4.4f, 8.4f, 0, 10, -4.4f, 8.4f, -9.4f, 8.6f), Gold, ink, 1.5f);
        v.Stroke(-9, 5.8f, -4, 5.4f, 3, 5.4f, C(255, 246, 206), 1);
        v.Circle(0, 6.9f, 1.9f, C(90, 170, 240), ink, 0.8f);
        v.Circle(-0.5f, 6.4f, 0.6f, White);
        v.Circle(0, 17.2f, 2.9f, C(236, 92, 96), ink, 1.4f);
        v.Circle(-0.9f, 16.2f, 0.9f, C(255, 214, 208));
    }

    private static V2[] ShieldShape(float k) => Craft.Soft(P(0, -17.4f, 6.4f, -14.4f, 13.2f, -13, 13.6f, -3, 11.4f, 5.4f, 6.4f, 12, 0, 17.4f, -6.4f, 12, -11.4f, 5.4f, -13.6f, -3, -13.2f, -13, -6.4f, -14.4f).Select(p => p * k).ToArray());

    public static void Shield(Vg v, uint col)
    {
        var ink = InkOf(col);
        v.Fan(new V2(0, -1), ShieldShape(1), Vg.WithAlpha(Gold, A(col)), ink, 1.9f);
        v.Fan(new V2(0, -1), ShieldShape(0.78f), col, Vg.WithAlpha(C(150, 96, 40), A(col)), 1.3f);

        // Media cara a la luz y media en sombra, y los clavos del cerco.
        v.Poly(P(0, -13, -5, -11, -9.8f, -9.8f, -10.2f, -2, -8.6f, 4.4f, -5, 9, 0, 13), Glint(col, 0.2f));
        v.Soft(5, 5, 7, 8, Vg.Darken(col, 0.4f), 0.5f * A(col));
        v.Stroke(-12, 1, -13.4f, -7, -12, -12, C(255, 248, 214), 1.1f);
        v.Stroke(9.4f, 7.4f, 7, 11.4f, 1.4f, 15.6f, C(188, 126, 54), 1.2f);
        foreach (var (x, y) in stackalloc[] { (-11.7f, -11.4f), (11.7f, -11.4f), (0f, -15.4f), (-10.6f, 3.4f), (10.6f, 3.4f), (0f, 15f) })
            v.Circle(x, y, 1, C(255, 244, 200), C(160, 104, 44), 0.6f);

        // Escudo de armas: la carita de un moogle.
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Fan(new V2(s * 3.6f, -3.6f), S(s * 1.4f, -3.4f, s * 4.8f, -7, s * 5.4f, -1.4f), C(255, 246, 226), ink, 0.9f);
        v.Stroke(0, -4, 0.6f, -6.6f, 0, -8.4f, ink, 1, 0.8f);
        v.Circle(0, -9, 1.9f, C(246, 96, 112), ink, 0.8f);
        v.Circle(-0.5f, -9.6f, 0.6f, C(255, 214, 214));
        v.Ellipse(0, 0.4f, 5.4f, 4.7f, C(255, 246, 226), ink, 1);
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Arc(s * 2.2f, 0.2f, 1.1f, 1, MathF.PI, MathF.Tau, Ink, 0.8f);
        v.Circle(0, 1.7f, 1, C(236, 92, 96));
        v.Stroke(-7.6f, -8.4f, -8.8f, -3, -7.4f, 2.4f, Glint(col, 0.75f), 1.3f);
    }

    public static void Hex(Vg v, float r, uint col, float alpha)
    {
        Span<V2> p = stackalloc V2[6];
        Span<V2> q = stackalloc V2[6];
        for (var i = 0; i < 6; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 6) - (MathF.PI / 2));
            (p[i], q[i]) = (new V2(c * r, s * r), new V2(c * r * 0.74f, s * r * 0.74f));
        }

        v.Poly(p, Vg.WithAlpha(col, alpha), Vg.WithAlpha(Vg.Lighten(col, 0.6f), Math.Min(1, alpha * 2)), 1.8f);
        for (var i = 0; i < 6; i++)
        {
            var j = (i + 1) % 6;
            v.Poly([p[i], p[j], q[j], q[i]], Vg.WithAlpha(i is 4 or 5 or 0 ? White : Vg.Darken(col, 0.34f), alpha * (i is 4 or 5 ? 0.5f : 0.26f)));
        }

        v.Outline(q, Vg.WithAlpha(White, alpha * 0.55f), 0.7f);
        v.Soft(-r * 0.24f, -r * 0.3f, r * 0.4f, r * 0.3f, White, alpha * 0.8f);
        v.Soft(r * 0.24f, r * 0.36f, r * 0.36f, r * 0.22f, Vg.Lighten(col, 0.7f), alpha * 0.55f);
    }

    /// <summary>Alita de plumas: tres filas que se montan unas sobre otras.</summary>
    private static void Wing(Vg v, uint col)
    {
        var root = new V2(-10, 11);
        for (var i = 0; i < 5; i++)
        {
            var a = 0.16f + (i * 0.3f);
            var (s, c) = MathF.SinCos(a);
            MogPainter.Feather(v, root + new V2(i * 1.4f, -i * 0.6f), root + (new V2(s, -c) * (28.6f - (MathF.Abs(i - 1.2f) * 3.4f))), 3.6f, i % 2 == 0 ? col : Vg.Lighten(col, 0.4f), InkOf(col), 1.4f, Vg.WithAlpha(Vg.Darken(col, 0.24f), 0.7f));
        }

        for (var i = 0; i < 4; i++)
        {
            var (s, c) = MathF.SinCos(0.24f + (i * 0.34f));
            MogPainter.Feather(v, root + new V2(i * 1.2f, -1), root + (new V2(s, -c) * (15.6f - i)), 2.9f, Vg.Lighten(col, 0.55f), InkOf(col), 1.1f, Vg.WithAlpha(Vg.Darken(col, 0.2f), 0.6f));
        }

        v.Circle(root.X + 1, root.Y - 0.6f, 3.4f, Vg.Lighten(col, 0.6f), InkOf(col), 1.3f);
        v.Circle(root.X + 0.2f, root.Y - 1.4f, 1.1f, White);
    }

    private static void Paw(Vg v, uint col)
    {
        v.Fan(new V2(0, 6), S(0, -1.6f, 6, 1, 9.6f, 7.4f, 5, 13, 0, 11.6f, -5, 13, -9.6f, 7.4f, -6, 1), col, InkOf(col), 1.9f);
        var pad = Vg.Mix(col, C(214, 96, 110), 0.62f);
        v.Fan(new V2(0, 7), S(0, 2, 4, 4.4f, 5.6f, 8.6f, 0, 9, -5.6f, 8.6f, -4, 4.4f), pad);
        v.Soft(-2, 4.6f, 2.4f, 1.5f, White, 0.7f);
        foreach (var (x, y, a) in stackalloc[] { (-11f, -2f, -0.5f), (-4.2f, -9f, -0.16f), (4.2f, -9f, 0.16f), (11f, -2f, 0.5f) })
        {
            var p = v.At(new V2(x, y), a);
            p.Ellipse(0, 0, 3.8f, 5, col, InkOf(col), 1.7f);
            p.Ellipse(0, 0.6f, 2.2f, 3, pad);
            p.Circle(-0.8f, -0.8f, 0.7f, White);
        }
    }

    /// <summary>Flecha que apunta a la derecha.</summary>
    public static void Arrow(Vg v, uint fletch)
    {
        var ink = InkOf(fletch);
        v.Line(-15, 0, 12, 0, ink, 4.4f);
        v.Line(-15, 0, 12, 0, C(186, 126, 80), 2.4f);
        v.Line(-14, -0.6f, 11, -0.6f, C(238, 190, 140), 0.7f);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            var c = s < 0 ? Vg.Lighten(fletch, 0.2f) : fletch;
            v.Fan(new V2(-13, s * 2.6f), S(-7, s * 0.4f, -10, s * 4.4f, -14, s * 6, -20, s * 5.8f, -17.4f, s * 2.6f, -16.4f, s * 0.4f), c, ink, 1.3f);
            for (var i = 0; i < 3; i++)
                v.Line(-9.4f - (i * 2.6f), s * 0.8f, -12.6f - (i * 2.4f), s * 4.6f, Vg.WithAlpha(Vg.Darken(c, 0.3f), 0.75f), 0.7f);
        }

        // Ataduras de hilo y punta tallada.
        foreach (var x in stackalloc[] { -7f, 8.4f })
        {
            Craft.Round(v, x - 1.5f, -2, x + 1.5f, 2, 0.8f, C(236, 220, 180), ink, 0.9f);
            v.Line(x, -1.6f, x, 1.6f, C(176, 140, 96), 0.6f);
        }

        v.Fan(new V2(13, 0), P(8.6f, -5.4f, 13, -3.8f, 20, 0, 13, 3.8f, 8.6f, 5.4f, 11, 0), Steel, ink, 1.5f);
        v.Poly(P(9.4f, -4.5f, 13, -3.2f, 18.8f, 0, 11, 0), Vg.Lighten(Steel, 0.6f));
        v.Poly(P(9.4f, 4.5f, 13, 3.2f, 18.8f, 0, 11, 0), Vg.Darken(Steel, 0.18f));
        v.Line(11, 0, 19, 0, C(140, 150, 180), 0.6f);
    }

    public static void Bolt(Vg v, uint col)
    {
        var p = P(5, -19.6f, -9.4f, 2.4f, -1.4f, 2.4f, -5.6f, 19.6f, 10.6f, -5.4f, 1.8f, -5.4f);
        v.Soft(0, 0, 17, 21, Vg.Lighten(col, 0.4f), 0.42f * A(col));
        v.Fan(new V2(0, -1), p, col, InkOf(col), 2.1f);
        v.Fan(new V2(-1, -4), P(3, -14.4f, -6.6f, 0.8f, -0.2f, 0.8f, 0.2f, -6.6f), Vg.WithAlpha(Vg.Lighten(col, 0.72f), 0.95f));
        v.Poly(P(8, -4.2f, 1.6f, -4.2f, -0.6f, 1.6f, -3, 13), Vg.WithAlpha(Vg.Darken(col, 0.18f), 0.8f));
        v.Line(3.6f, -16, -6.4f, -0.4f, Glint(col, 0.95f), 1);
        v.Line(0.4f, 0.8f, -2.6f, 11.6f, Glint(col, 0.75f), 0.9f);
        foreach (var (x, y, a) in stackalloc[] { (-11f, -9f, 0.5f), (12f, 6f, 0.5f) })
        {
            var s = v.At(new V2(x, y), a, 0.24f);
            s.Fan(new V2(0, -1), p, Vg.Lighten(col, 0.4f), InkOf(col), 3.6f);
        }
    }

    /// <summary>Cristal tallado con sus caras, su veta y su brillo.</summary>
    public static void Crystal(Vg v, float w, float h, uint col)
    {
        var ink = InkOf(col);
        v.Poly(P(0, -h, w, -h * 0.46f, w * 0.84f, h * 0.6f, 0, h, -w * 0.84f, h * 0.6f, -w, -h * 0.46f), col, ink, 1.7f);
        v.Poly(P(-w * 0.9f, -h * 0.44f, -w * 0.3f, -h * 0.36f, -w * 0.24f, h * 0.7f, -w * 0.76f, h * 0.56f), Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.95f));
        v.Poly(P(w * 0.9f, -h * 0.44f, w * 0.4f, -h * 0.36f, w * 0.34f, h * 0.7f, w * 0.76f, h * 0.56f), Vg.WithAlpha(Vg.Darken(col, 0.26f), 0.9f));
        v.Poly(P(-w * 0.86f, -h * 0.48f, 0, -h * 0.93f, -w * 0.28f, -h * 0.4f), Vg.WithAlpha(Vg.Lighten(col, 0.8f), 0.95f));
        v.Poly(P(w * 0.86f, -h * 0.48f, 0, -h * 0.93f, w * 0.38f, -h * 0.4f), Vg.WithAlpha(Vg.Lighten(col, 0.16f), 0.9f));
        v.Poly(P(-w * 0.26f, -h * 0.38f, 0, -h * 0.9f, w * 0.38f, -h * 0.38f), Vg.WithAlpha(Vg.Lighten(col, 0.42f), 0.9f));
        v.Soft(w * 0.06f, h * 0.36f, w * 0.44f, h * 0.36f, Vg.Lighten(col, 0.7f), 0.6f * A(col));
        v.Stroke(-w * 0.6f, h * 0.36f, -w * 0.66f, 0, -w * 0.62f, -h * 0.28f, Glint(col, 0.95f), w * 0.16f);
        v.Line(w * 0.1f, -h * 0.16f, w * 0.02f, h * 0.2f, Glint(col, 0.55f), 0.7f);
    }

    /// <summary>Remolino de aire: anillos que se cierran hacia abajo, con las hojas que arrastra.</summary>
    public static void Swirl(Vg v, uint col, float t, float r = 15)
    {
        v.Soft(0, 0, r * 1.1f, r * 1.2f, col, 0.2f * A(col));
        for (var i = 0; i < 5; i++)
        {
            var y = (r * 1.02f) - (i * r * 0.5f);
            var rx = r * (0.24f + (i * 0.2f));
            var x = MathF.Sin((t * 4) + i) * r * 0.1f;
            var a = (t * 7) - (i * 1.1f);
            var c = i % 2 == 0 ? col : Vg.Lighten(col, 0.42f);
            Sweep(v, x, y, rx, rx * 0.34f, a + 3.4f, a + 6, r * 0.12f, Vg.Darken(c, 0.2f));
            Sweep(v, x, y, rx, rx * 0.34f, a, a + 3.7f, r * 0.23f, c);
        }

        for (var i = 0; i < 3; i++)
        {
            var (s, c) = MathF.SinCos((t * 5) + (i * 2.1f));
            var p = new V2(c * r * (0.95f - (i * 0.16f)), (s * r * 0.2f) - (r * 0.5f) + (i * r * 0.5f));
            MogPainter.Feather(v, p, p + new V2(-s * r * 0.3f, (c * r * 0.12f) - (r * 0.1f)), r * 0.08f, C(150, 214, 110, (int)(255 * A(col))), InkOf(col), 0.8f);
        }
    }

    public static void Rock(Vg v, uint col, uint crack)
    {
        v.Fan(V2.Zero, P(-13.4f, 3, -12, -6, -7, -11.6f, -1, -14, 6, -12.4f, 11.4f, -8, 14, 0, 12.4f, 7, 6, 12.6f, -3, 14, -10, 10.6f), col, InkOf(col), 1.9f);
        v.Poly(P(-12, 2.4f, -11, -5.6f, -6.6f, -10.6f, -4, -3, -7, 4), Vg.WithAlpha(Vg.Lighten(col, 0.2f), 0.9f));
        v.Poly(P(-6.6f, -10.6f, -1, -12.8f, 5.6f, -11.4f, 3, -5, -4, -3), Vg.WithAlpha(Vg.Lighten(col, 0.42f), 0.95f));
        v.Poly(P(5.6f, -11.4f, 10.6f, -7.2f, 13, 0, 6, 1, 3, -5), Vg.WithAlpha(Vg.Lighten(col, 0.08f), 0.9f));
        v.Poly(P(13, 0, 11.4f, 6.4f, 5.6f, 11.4f, 2, 6, 6, 1), Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.9f));
        v.Poly(P(5.6f, 11.4f, -2.6f, 12.8f, -9.2f, 9.8f, -7, 4, 2, 6), Vg.WithAlpha(Vg.Darken(col, 0.18f), 0.9f));
        for (var i = 0; i < 9; i++)
            v.Circle(((i * 7.3f) % 19) - 9, ((i * 5.1f) % 17) - 8, 0.5f + (i % 3 * 0.2f), Dim(col, 0.3f));

        // Grietas encendidas por dentro.
        foreach (var (w, c) in stackalloc[] { (3.4f, Vg.WithAlpha(crack, 0.35f)), (1.7f, crack), (0.7f, Vg.WithAlpha(Vg.Lighten(crack, 0.7f), 0.9f)) })
        {
            v.Outline(P(-7, 8.6f, -3.6f, 5.6f, 0, 3, -1.4f, -2.6f, 2.6f, -4.4f, 5.6f, -8), c, w, false);
            v.Outline(P(0, 3, 4, 4.4f, 7, 7.6f), c, w * 0.8f, false);
            v.Line(-1.4f, -2.6f, -6, -4.6f, c, w * 0.7f);
        }

        v.Stroke(-10.6f, -4, -8.4f, -9, -3, -11.6f, Glint(col, 0.7f), 1.1f);
    }

    /// <summary>Meteorito con su cola hacia arriba a la derecha.</summary>
    public static void Comet(Vg v, uint col, float t)
    {
        v.Soft(1, -1, 20, 20, col, 0.3f * A(col));
        var q = v.At(new V2(-5, 5), MathF.PI / 4);
        for (var i = 0; i < 4; i++)
        {
            var w = 9.6f - (i * 2.2f);
            var l = 31 + (MathF.Sin((t * 9) + (i * 1.7f)) * 2) - (i * 5.4f);
            var lean = MathF.Sin((t * 7) + i) * 2.4f;
            var c = i switch { 0 => Vg.Darken(col, 0.08f), 1 => C(255, 160, 74), 2 => C(255, 210, 110), _ => C(255, 248, 206) };
            c = Vg.WithAlpha(c, A(col));
            q.Fan(new V2(0, -2), Craft.Soft(P(-w, 1, -w * 0.84f, -l * 0.3f, -w * 0.5f, -l * 0.62f, lean, -l, w * 0.42f, -l * 0.56f, w * 0.86f, -l * 0.34f, w, 1, 0, w * 0.6f)), c, i == 0 ? InkOf(col) : 0, 1.6f);
        }

        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 1.4f) + (i * 0.27f)) % 1;
            q.Circle(-7 + (i * 4.6f), -10 - (k * 22), 1.5f * (1 - k), C(255, 236, 150, (int)(255 * A(col))));
        }

        Rock(v.At(new V2(-5, 5), t * 2, 0.72f), Vg.WithAlpha(C(134, 104, 122), A(col)), Vg.WithAlpha(C(255, 180, 80), A(col)));
    }

    /// <summary>Puño enguantado: cuatro nudillos, el pulgar cruzado y la vuelta del guante.</summary>
    public static void Fist(Vg v, uint glove)
    {
        var ink = InkOf(glove);
        var dark = Vg.Darken(glove, 0.2f);

        // La muñeca, con su ribete y sus puntadas.
        v.Fan(new V2(-1, 11), S(-8.6f, 5, 6.6f, 5, 8, 11, 7, 17, -9.6f, 17, -10, 11), dark, ink, 1.8f);
        v.Stroke(-9.4f, 13, -1, 15, 7.6f, 13, Gold, 2.2f, 0.8f);
        v.Stroke(-9.2f, 12.4f, -1, 14.4f, 7.4f, 12.4f, C(255, 246, 206), 0.7f, 0.8f);
        v.Fan(new V2(0, -2), S(-12.6f, 3, -13.6f, -4, -11, -9.6f, 0, -11, 11, -9.6f, 13, -3, 11, 4, 6, 8, -7, 8), glove, ink, 1.9f);

        // Nudillos, de atrás adelante.
        for (var i = 0; i < 4; i++)
        {
            var x = -9.2f + (i * 6);
            var y = -8.6f - (i is 1 or 2 ? 1.4f : 0);
            v.Fan(new V2(x, y), S(x - 3.2f, y + 6, x - 3.4f, y - 1, x - 2, y - 4.6f, x + 2, y - 4.6f, x + 3.4f, y - 1, x + 3.2f, y + 6, x, y + 7.4f), Vg.Lighten(glove, 0.06f), ink, 1.5f);
            v.Soft(x - 0.8f, y - 2.4f, 2.2f, 1.8f, White, 0.75f * A(glove));
            v.Stroke(x - 2, y + 2.6f, x, y + 3.8f, x + 2, y + 2.6f, Vg.WithAlpha(Vg.Darken(glove, 0.4f), 0.8f), 0.9f);
        }

        v.Fan(new V2(-1, 2), S(-12, 2, -10, -2, -3, -1.6f, 4, -2.4f, 8, 0.4f, 6.4f, 4.6f, 0, 5.4f, -8, 7), Vg.Lighten(glove, 0.2f), ink, 1.6f);
        v.Fan(new V2(5.4f, 1), S(3.4f, -0.8f, 6.4f, -0.8f, 7, 1.6f, 4.6f, 3), Vg.Lighten(glove, 0.55f));
        v.Stroke(-9.6f, 0, -4, -0.8f, 2, -0.8f, Glint(glove, 0.6f), 1.2f);
        v.Soft(6, 6, 5, 3, Vg.Darken(glove, 0.4f), 0.4f * A(glove));
    }

    public static void Card(Vg v, uint back, int seed)
    {
        Craft.Round(v, -8.4f, -12.6f, 8.4f, 12.6f, 2.6f, C(255, 250, 236), Ink, 1.6f);
        Craft.Round(v, -6.6f, -10.8f, 6.6f, 10.8f, 1.6f, back, Vg.Darken(back, 0.4f), 1);
        v.Soft(0, 0, 8, 11, Vg.Lighten(back, 0.5f), 0.55f);
        Craft.Round(v, -5.6f, -9.8f, 5.6f, 9.8f, 1.2f, 0, C(248, 212, 120), 0.8f);
        foreach (var (x, y) in stackalloc[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
        {
            v.Stroke(x * 5.4f, y * 5.6f, x * 2.4f, y * 6.4f, x * 2, y * 9.6f, C(248, 212, 120), 0.8f);
            v.Circle(x * 4.2f, y * 8.4f, 0.9f, C(255, 246, 210));
        }

        if (seed % 3 == 0)
            Star(v, 4.6f, C(255, 226, 120));
        else if (seed % 3 == 1)
            HeartIn(v, 0, 0, 4.4f, C(255, 140, 166));
        else
        {
            v.Circle(0, 0, 5, C(255, 232, 150), Vg.Darken(back, 0.5f), 0.9f);
            v.Circle(2.2f, -1.4f, 4, back);
            v.Star(2.6f, -1.4f, 1.8f, C(255, 246, 210));
        }

        v.Stroke(-7.4f, 6, -7.8f, -4, -6.4f, -11.4f, White, 1);
    }

    public static void Smoke(Vg v, uint col, float t)
    {
        ReadOnlySpan<Vector3> puffs = [new(-9, 5, 8), new(8, 6, 9), new(-6, -8, 6.4f), new(7, -7, 7), new(0, -2, 10)];
        foreach (var p in puffs)
            v.Circle(p.X + MathF.Sin((t * 2) + p.X), p.Y, p.Z + 1.6f, InkOf(col));
        foreach (var p in puffs)
            v.Circle(p.X + MathF.Sin((t * 2) + p.X), p.Y, p.Z, col);
        foreach (var p in puffs)
        {
            var x = p.X + MathF.Sin((t * 2) + p.X);
            v.Soft(x + (p.Z * 0.24f), p.Y + (p.Z * 0.44f), p.Z * 0.72f, p.Z * 0.5f, Vg.Darken(col, 0.4f), 0.5f * A(col));
            v.Soft(x - (p.Z * 0.28f), p.Y - (p.Z * 0.36f), p.Z * 0.62f, p.Z * 0.5f, Vg.Lighten(col, 0.6f), 0.85f * A(col));
            Sweep(v, x, p.Y, p.Z * 0.66f, p.Z * 0.62f, 0.5f, 2.9f, p.Z * 0.12f, Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.7f), false);
        }
    }

    public static void Clover(Vg v, float t)
    {
        var leaf = C(104, 188, 92);
        v.Stroke(0, 1, 1, 10, 7.4f, 17, Ink, 4.6f, 0.7f);
        v.Stroke(0, 1, 1, 10, 7.4f, 17, C(86, 156, 78), 2.4f, 0.8f);
        v.Stroke(0.2f, 3, 1.4f, 10, 6.6f, 15.6f, C(170, 220, 130), 0.7f);
        for (var i = 0; i < 4; i++)
        {
            var l = v.At(new V2(0, -1), (i * MathF.PI / 2) + (MathF.PI / 4) + (MathF.Sin(t * 1.6f) * 0.06f));
            var c = i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.12f);
            l.Fan(new V2(0, -8), S(0, 0.6f, -4.4f, -3.4f, -8, -9, -6.4f, -14.4f, -3, -15.4f, 0, -12.4f, 3, -15.4f, 6.4f, -14.4f, 8, -9, 4.4f, -3.4f), c, Ink, 1.6f);
            l.Soft(3, -6, 4, 4.6f, Vg.Darken(c, 0.36f), 0.45f);
            l.Stroke(-6, -9, -3, -4.6f, 0, -6.4f, C(206, 244, 170), 1.7f);
            l.Stroke(6, -9, 3, -4.6f, 0, -6.4f, C(206, 244, 170), 1.7f);
            l.Stroke(0, 0, 0, -6, 0, -11, C(60, 124, 62), 0.9f, 0.3f);
            foreach (var s in stackalloc[] { -1f, 1f })
            {
                l.Stroke(0, -4, s * 2, -6.4f, s * 5.4f, -6.8f, Vg.WithAlpha(C(60, 124, 62), 0.6f), 0.6f);
                l.Stroke(0, -7.4f, s * 1.6f, -10, s * 4.6f, -12, Vg.WithAlpha(C(60, 124, 62), 0.6f), 0.6f);
            }

            l.Soft(-3.8f, -12, 2, 1.7f, White, 0.7f);
        }
    }

    /// <summary>Moneda de moogle, con su canto estriado, que gira.</summary>
    public static void Coin(Vg v, float t)
    {
        var f = MathF.Max(0.25f, MathF.Abs(MathF.Cos(t * 2)));
        v.Ellipse(1.8f, 1, 12.6f * f, 13, C(186, 130, 58), Ink, 1.8f);
        for (var i = -4; i <= 4; i++)
        {
            var y = i * 2.7f;
            var x = 12.6f * f * MathF.Sqrt(MathF.Max(0, 1 - (y * y / 169)));
            v.Line(x, y + 0.4f, x + 1.6f, y + 1.1f, C(126, 80, 34), 0.7f);
        }

        v.Ellipse(0, 0, 12.6f * f, 13, Gold, Ink, 1.7f);
        v.Ellipse(0, 0, 9.8f * f, 10.4f, C(240, 184, 80), C(190, 130, 54), 1.2f);
        v.Arc(0, 0, 11.4f * f, 11.8f, 3.2f, 4.9f, C(255, 250, 214), 1.3f);
        v.Arc(0, 0, 9 * f, 9.6f, 0.2f, 1.8f, C(255, 236, 160), 0.9f);

        // La carita en relieve.
        var face = C(255, 236, 170);
        var low = C(186, 124, 50);
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Fan(new V2(s * 3.6f * f, -2), S(s * 1.4f * f, -2, s * 5 * f, -6, s * 5.4f * f, 0.4f), face, low, 0.8f);
        v.Line(0, -2, 0, -6, low, 0.9f);
        v.Circle(0, -7, 1.9f * MathF.Max(0.5f, f), C(246, 110, 120), low, 0.7f);
        v.Ellipse(0, 2.4f, 5.6f * f, 5, face, low, 0.9f);
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Arc(s * 2.2f * f, 2.2f, 1.1f * f, 1.1f, MathF.PI, MathF.Tau, low, 0.8f);
        v.Ellipse(0, 4, 1.1f * f, 1, C(226, 110, 84));
        v.Stroke(-6 * f, 9, 0, -2, 5 * f, -10, Vg.WithAlpha(White, 0.4f), 2);
    }

    /// <summary>Bala con su estela, hacia la derecha.</summary>
    public static void Bullet(Vg v, uint col)
    {
        v.Poly(P(-23, 0, -4, -4.8f, -4, 4.8f), Vg.WithAlpha(col, 0.5f));
        v.Poly(P(-17, 0, -4, -2.8f, -4, 2.8f), Vg.WithAlpha(Vg.Lighten(col, 0.6f), 0.8f));
        foreach (var y in stackalloc[] { -6.6f, 6.6f })
            v.Stroke(-16, y, -10, y, -4, y, Glint(col, 0.5f), 1);
        v.Fan(new V2(7, 0), S(3, -5.4f, 8, -5, 12.4f, -2.8f, 14.8f, 0, 12.4f, 2.8f, 8, 5, 3, 5.4f), C(222, 132, 84), Ink, 1.6f);
        Craft.Round(v, -6.4f, -5.7f, 4.4f, 5.7f, 1, C(236, 190, 108), Ink, 1.6f);
        Craft.Round(v, -7.4f, -6.2f, -4.6f, 6.2f, 0.8f, C(206, 152, 74), Ink, 1.2f);
        v.Line(-4, -3.2f, 3.6f, -3.2f, C(255, 248, 216), 1.7f);
        v.Line(-4, 3.6f, 3.6f, 3.6f, C(176, 118, 54), 1.4f);
        v.Line(2.6f, -5, 2.6f, 5, C(176, 118, 54), 0.9f);
        v.Stroke(6, -3, 10, -2.8f, 13, -0.6f, C(255, 220, 190), 1.2f);
    }

    public static void Drill(Vg v, float t)
    {
        Craft.Block(v, -18, -9, -6, 9, 3, C(214, 120, 92), 1.8f);
        foreach (var y in stackalloc[] { -5.6f, 5.6f })
            v.Circle(-15, y, 1.2f, C(255, 226, 170), C(120, 60, 46), 0.7f);
        for (var i = 0; i < 3; i++)
            v.Line(-12.6f, -4 + (i * 4), -9, -4 + (i * 4), C(120, 60, 46), 1.4f);
        v.Fan(new V2(2, 0), P(-6, -10.4f, 19, 0, -6, 10.4f), Steel, Ink, 1.9f);
        v.Poly(P(-5, -9, 17, 0, -5, -2.6f), Vg.Lighten(Steel, 0.6f));
        v.Poly(P(-5, 9, 17, 0, -5, 3.4f), Vg.Darken(Steel, 0.2f));

        // La espiral, que avanza al girar.
        for (var i = 0; i < 5; i++)
        {
            var x = -6 + (((i * 5) + (t * 24)) % 24);
            var h = 10 * (1 - ((x + 6) / 25));
            v.Stroke(x, -h, x + 4 + (h * 0.2f), 0, x + 2.4f, h * 0.84f, C(108, 118, 150), 2.2f, 0.4f);
            v.Stroke(x + 1.2f, -h * 0.9f, x + 5.2f + (h * 0.2f), 0, x + 3.6f, h * 0.74f, White, 0.7f, 0.3f);
        }

        Craft.Round(v, -7.4f, -10.8f, -4, 10.8f, 1.4f, C(248, 206, 98), Ink, 1.5f);
        v.Line(-6.4f, -9, -6.4f, 4, C(255, 248, 214), 0.9f);
    }

    public static void Turret(Vg v, float t)
    {
        foreach (var x in stackalloc[] { 0f, -11f, 11f })
        {
            v.Line(0, 3, x, 15.6f, Ink, 5);
            v.Line(0, 3, x, 15.6f, C(126, 132, 156), 2.8f);
            v.Line(-0.6f, 3, x - 0.6f, 14.6f, C(206, 214, 232), 0.8f);
            v.Ellipse(x, 16, 3.4f, 1.7f, C(96, 100, 126), Ink, 1.3f);
        }

        var y = MathF.Sin(t * 3);
        var g = v.At(new V2(2, -4 + y), -0.13f);
        Craft.Round(g, 2, -4, 17, 4, 1.6f, C(150, 158, 184), Ink, 1.7f);
        g.Line(4, -2, 15.4f, -2, C(232, 238, 250), 1.3f);
        g.Line(4, 2.4f, 15.4f, 2.4f, C(104, 110, 138), 1.2f);
        Craft.Round(g, 15, -5, 19, 5, 1.4f, C(248, 206, 98), Ink, 1.5f);
        g.Ellipse(18.4f, 0, 1.3f, 2.6f, Ink);
        v.Circle(-2, -3, 10, C(236, 164, 86), Ink, 1.9f);
        v.Soft(-5.4f, -7.4f, 5, 3.6f, White, 0.85f);
        v.Arc(-2, -3, 8.4f, 8.4f, 0.5f, 2.4f, C(180, 106, 52), 1.1f);
        foreach (var a in stackalloc[] { 2.2f, 3.2f, 4.2f })
            v.Circle(-2 + (MathF.Cos(a) * 7.8f), -3 + (MathF.Sin(a) * 7.8f), 0.9f, C(255, 232, 180), C(146, 82, 40), 0.6f);
        v.Circle(1, -3, 5, C(82, 92, 122), Ink, 1.4f);
        v.Circle(1, -3, 3.7f, C(120, 214, 240));
        v.Soft(1, -2, 2.6f, 2, C(220, 255, 255), 0.9f);
        v.Circle(2.2f, -4.4f, 1.1f, White);
        v.Stroke(-6, -12, -8, -14, -8, -18, Ink, 2.2f, 0.9f);
        v.Circle(-8, -18.4f, 2.6f, C(246, 92, 92), Ink, 1.2f);
        v.Circle(-8.8f, -19.2f, 0.8f, C(255, 220, 214));
    }

    /// <summary>Cabeza de carbunclo (la criatura del invocador) o de fiera, según el color.</summary>
    public static void Beast(Vg v, uint fur, float t)
    {
        var ink = InkOf(fur);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            var e = v.At(new V2(s * 8, -7), s * (0.4f + (MathF.Sin(t * 2.4f) * 0.05f)));
            e.Fan(new V2(0, -6), S(-4.6f, 3, -5.6f, -6, -2.6f, -13, 0, -18, 2.6f, -13, 5.6f, -6, 4.6f, 3), fur, ink, 1.7f);
            e.Fan(new V2(0, -5), S(-2.2f, 1, -2.8f, -6, 0, -13, 2.8f, -6, 2.2f, 1), C(250, 190, 206));
            e.Stroke(-1.4f, 0, -1.4f, -6, -0.2f, -11, C(255, 232, 238), 0.9f);
        }

        // Los mechones de las mejillas asoman por detrás de la cara.
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            for (var i = 0; i < 3; i++)
                MogPainter.Horn(v, new V2(s * 9, i * 3.4f), new V2(s * 14, 1 + (i * 3.4f)), new V2(s * (18 - (i * 1.6f)), 5 + (i * 3.6f)), new V2(s * 12, 6 + (i * 3)), new V2(s * 8, 5 + (i * 3)), i == 1 ? Vg.Lighten(fur, 0.16f) : fur, ink, 1.3f);
        }

        v.Fan(new V2(0, 3), S(-14, 2.4f, -11.4f, -6.4f, 0, -11, 11.4f, -6.4f, 14, 2.4f, 9.6f, 11.6f, 0, 15, -9.6f, 11.6f), fur, ink, 1.9f);
        v.Soft(-5, -5, 6, 4, White, 0.5f);
        v.Fan(new V2(0, 9), S(0, 4.4f, 5, 4.8f, 7.6f, 9, 4, 13, 0, 13.8f, -4, 13, -7.6f, 9, -5, 4.8f), Vg.Lighten(fur, 0.7f));
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Ellipse(s * 6, 1.4f, 3.1f, 3.9f, C(52, 34, 66), ink, 0.9f);
            v.Ellipse(s * 6, 2.8f, 2.2f, 2, C(206, 80, 110));
            v.Circle((s * 6) - 0.9f, 0, 1.2f, White);
            v.Circle((s * 6) + 0.9f, 3, 0.5f, White);
            v.Ellipse(s * 10, 6, 2.2f, 1.3f, C(250, 140, 160, 150));
        }

        v.Fan(new V2(0, 6.6f), S(-1.9f, 5.8f, 0, 5.2f, 1.9f, 5.8f, 0, 8), Ink);
        v.Stroke(0, 7.6f, -0.6f, 10, -3, 9.8f, Ink, 0.9f);
        v.Stroke(0, 7.6f, 0.6f, 10, 3, 9.8f, Ink, 0.9f);

        // El rubí de la frente.
        v.Soft(0, -5.4f, 7, 8, C(255, 90, 110), 0.5f);
        v.Poly(P(0, -11, 3.6f, -5.8f, 0, -0.8f, -3.6f, -5.8f), C(240, 70, 96), ink, 1.3f);
        v.Tri(0, -10, -2.8f, -5.8f, 0, -5.8f, C(255, 190, 196));
        v.Tri(0, -2, 2.8f, -5.8f, 0, -5.8f, C(176, 34, 74));
        v.Circle(-0.9f, -7.4f, 0.6f, White);
    }

    /// <summary>Fénix visto de frente, con las alas abiertas.</summary>
    public static void Phoenix(Vg v, float t)
    {
        var f = MathF.Sin(t * 5) * 0.12f;
        v.Soft(0, -1, 24, 21, C(255, 160, 60), 0.34f);
        for (var i = -2; i <= 2; i++)
        {
            var (s, c) = MathF.SinCos((i * 0.3f) + (f * 0.4f));
            var tip = new V2(s * 17, 5 + (c * 16) - (MathF.Abs(i) * 2));
            MogPainter.Feather(v, new V2(i * 0.8f, 7), tip, 2.5f, i % 2 == 0 ? C(255, 214, 96) : C(244, 112, 54), Ink, 1.2f, C(255, 246, 180));
            v.Circle(tip.X - (s * 2), tip.Y - (c * 2.4f), 1.1f, C(90, 180, 230), C(150, 50, 40), 0.6f);
        }

        foreach (var s in stackalloc[] { -1f, 1f })
        {
            for (var i = 4; i >= 0; i--)
            {
                var a = 0.42f + (i * 0.3f) + f;
                var (sn, cs) = MathF.SinCos(a);
                MogPainter.Feather(v, new V2(s * 3, 0), new V2(s * (3 + (sn * (23 - (i * 1.2f)))), -cs * (23 - i)), 3, (i % 3) switch { 0 => C(236, 74, 48), 1 => C(248, 136, 56), _ => C(255, 196, 84) }, Ink, 1.2f, C(255, 232, 150));
            }

            for (var i = 2; i >= 0; i--)
            {
                var (sn, cs) = MathF.SinCos(0.6f + (i * 0.44f) + f);
                MogPainter.Feather(v, new V2(s * 3, 1), new V2(s * (3 + (sn * 12)), 1 - (cs * 12)), 2.4f, C(255, 222, 120), Ink, 1, C(240, 150, 60));
            }
        }

        v.Fan(new V2(0, 1), S(-5, -3, 0, -9, 5, -3, 5, 4, 0, 11.4f, -5, 4), C(255, 180, 74), Ink, 1.6f);
        for (var i = 0; i < 3; i++)
        {
            for (var j = -1; j <= 1; j++)
                v.Arc((j * 2.4f) + (i % 2 * 1.1f), -1 + (i * 2.7f), 1.3f, 1.2f, 0.3f, 2.8f, C(222, 104, 50), 0.8f);
        }

        for (var i = -1; i <= 1; i++)
        {
            v.Stroke(i, -13, i * 3, -16, (i * 5) + (f * 4), -20.6f, i == 0 ? C(255, 226, 120) : C(246, 110, 60), 2.2f, 0.4f);
            v.Circle((i * 5) + (f * 4), -20.6f, 1.2f, C(255, 240, 170));
        }

        v.Circle(0, -9, 5.2f, C(250, 142, 58), Ink, 1.6f);
        v.Soft(-1.6f, -11.4f, 2.6f, 1.8f, White, 0.8f);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Ellipse(s * 2.1f, -9.4f, 1.1f, 1.4f, Ink);
            v.Circle((s * 2.1f) - 0.3f, -9.9f, 0.4f, White);
        }

        v.Fan(new V2(0, -6.8f), S(-1.9f, -7.8f, 0, -8.4f, 1.9f, -7.8f, 0, -4), C(255, 236, 150), Ink, 1);
    }

    /// <summary>Cabeza de dragón de perfil, mirando a la derecha.</summary>
    public static void Dragon(Vg v, uint col, float t, float open = 0.5f)
    {
        var ink = InkOf(col);
        var low = Vg.Darken(col, 0.2f);

        // Cuernos con sus anillos.
        foreach (var (x, y, l, a) in stackalloc[] { (-9f, -3f, 13f, -1.5f), (-5.4f, -9f, 16f, -1.1f) })
        {
            var h = v.At(new V2(x, y), a);
            MogPainter.Horn(h, new V2(-3, 1), new V2(-3.4f, -l * 0.6f), new V2(1.8f, -l), new V2(2.6f, -l * 0.4f), new V2(3, 1), C(250, 230, 186), ink, 1.4f);
            for (var i = 1; i < 4; i++)
                h.Stroke(-2.7f + (i * 0.5f), -l * 0.17f * i, 0, (-l * 0.17f * i) + 1.2f, 2.6f - (i * 0.2f), -l * 0.17f * i, C(190, 146, 96), 0.8f, 0.5f);
        }

        // Cuello con púas y placas.
        for (var i = 0; i < 3; i++)
            MogPainter.Horn(v, new V2(-15.4f - (i * 1), 1 + (i * 5)), new V2(-19, i * 5), new V2(-21, -3 + (i * 5.4f)), new V2(-18, 4 + (i * 5)), new V2(-16.4f, 5 + (i * 5)), C(250, 196, 110), ink, 1.1f);
        v.Fan(new V2(-9, 9), S(-17.4f, 18, -17.4f, 8, -14, 0, -7, -3.4f, 0, 5, -2, 12, -2.6f, 18), col, ink, 1.7f);
        for (var i = 0; i < 4; i++)
            v.Stroke(-7 + (i * 0.6f), 6 + (i * 3.2f), -4, 7.4f + (i * 3.2f), -1.4f, 5.6f + (i * 3.2f), C(255, 226, 160), 2.4f, 0.6f);

        // Mandíbula, boca y lengua.
        v.Fan(new V2(3, 7), S(-6, 4, 4, 6 + (open * 3), 15, 5.4f + (open * 6), 13.6f, 9.4f + (open * 6), 5, 12 + (open * 4), -4, 11), low, ink, 1.6f);
        v.Fan(new V2(5, 5), P(-3, 3, 15.4f, 2, 13.6f, 6 + (open * 6), 0, 7.4f + (open * 2)), C(136, 34, 62));
        v.Stroke(1, 6 + open, 7, 4.6f + (open * 3), 12.4f, 5 + (open * 5), C(246, 120, 130), 2.2f, 0.6f);
        foreach (var x in stackalloc[] { 6f, 10f })
            v.Tri(x - 1.1f, 6.6f + (open * 4.4f), x + 1.1f, 6.8f + (open * 4.6f), x, 3.8f + (open * 3.6f), White, ink, 0.7f);

        // El hocico.
        v.Fan(new V2(0, -3), S(-13, 2, -11, -7, -4, -12, 2, -10.4f, 7, -7, 13, -6.8f, 18.4f, -4.4f, 19, 1, 14, 4.2f, 4, 4, -5, 5.6f), col, ink, 1.8f);
        v.Fan(new V2(2, -7), S(-7, -7, -3, -10.6f, 2, -9, 7, -5.8f, 14, -5.4f, 6, -4, -1, -6), Vg.WithAlpha(Vg.Lighten(col, 0.42f), 0.85f));
        v.Soft(3, 1.4f, 10, 3, Vg.Darken(col, 0.45f), 0.5f);
        for (var i = 0; i < 7; i++)
            v.Arc(-10 + (i % 4 * 2.9f), -4 + (i / 4 * 3.4f) + (i % 2), 1.6f, 1.4f, 0.4f, 2.7f, Vg.WithAlpha(Vg.Darken(col, 0.4f), 0.8f), 0.8f);
        foreach (var (x, k) in stackalloc[] { (5f, 1f), (8.6f, 0.8f), (12f, 0.9f), (15.6f, 1.25f) })
            v.Tri(x - 1.4f, 3.4f, x + 1.4f, 3.4f, x + 0.2f, 3.6f + (3.6f * k), White, ink, 0.8f);
        v.Ellipse(15.8f, -2.6f, 1.3f, 0.9f, Ink);
        v.Arc(15.6f, -2.8f, 2.2f, 1.7f, 3.4f, 5.8f, Vg.Lighten(col, 0.4f), 0.8f);

        // El ojo, encendido bajo la ceja.
        v.Soft(1, -4, 6, 5, C(255, 220, 90), 0.5f);
        v.Fan(new V2(1, -4), S(-2.6f, -4.6f, 1, -6.2f, 4.4f, -3.8f, 1, -1.8f), C(255, 226, 90), ink, 1.2f);
        v.Ellipse(1.4f, -4, 0.8f, 1.9f, Ink);
        v.Circle(0.4f, -4.8f, 0.6f, White);
        MogPainter.Horn(v, new V2(-5, -8.4f), new V2(0, -8.6f), new V2(6.4f, -4.6f), new V2(1, -5.8f), new V2(-4, -5.6f), low, ink, 1.1f);
        if (open > 0.8f)
            v.Soft(17, 6, 7, 6, C(255, 200, 110), 0.5f + (0.2f * MathF.Sin(t * 14)));
    }

    /// <summary>Tajo: media luna de luz. <paramref name="k"/>: cuánto se ha abierto.</summary>
    public static void Cut(Vg v, uint col, float r, float k = 1)
    {
        const int n = 20;
        Span<V2> o = stackalloc V2[n + 1];
        Span<V2> pts = stackalloc V2[(n + 1) * 4];
        Span<uint> cols = stackalloc uint[(n + 1) * 4];
        for (var j = 0; j <= n; j++)
        {
            var f = j / (float)n;
            var (s, c) = MathF.SinCos(-2.5f + (3 * k * f));
            var w = MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Pow(f, 1.3f))), 0.9f) * r * 0.46f;
            o[j] = new V2(c * r, s * r);
            for (var q = 0; q < 4; q++)
            {
                var d = r - (w * q switch { 0 => 0, 1 => 0.3f, 2 => 0.66f, _ => 1f });
                pts[(j * 4) + q] = new V2(c * d, s * d);
                cols[(j * 4) + q] = q switch { 0 => Vg.WithAlpha(White, A(col)), 1 => Vg.WithAlpha(Vg.Lighten(col, 0.6f), 0.95f), 2 => Vg.WithAlpha(col, 0.7f), _ => col & 0x00FFFFFF };
            }
        }

        v.Sheet(4, n + 1, pts, cols);
        v.Outline(o, Vg.WithAlpha(White, 0.95f * A(col)), Math.Max(1.2f, r * 0.08f), false);
        for (var j = 0; j < 2; j++)
        {
            var (s, c) = MathF.SinCos(-2.2f + (3 * k * (0.3f + (j * 0.3f))));
            var (s2, c2) = MathF.SinCos(-2.2f + (3 * k * (0.52f + (j * 0.3f))));
            var q = r * (0.56f + (j * 0.08f));
            v.Stroke(c * q, s * q, (c + c2) * q * 0.54f, (s + s2) * q * 0.54f, c2 * q, s2 * q, Vg.WithAlpha(White, 0.6f * A(col)), r * 0.06f);
        }

        var (se, ce) = MathF.SinCos(-2.5f + (3 * k));
        v.Soft(ce * r, se * r, r * 0.26f, r * 0.26f, White, 0.9f * A(col));
    }

    public static void Potion(Vg v, uint liquid, float t)
    {
        var glass = S(-4, -10, 4, -10, 4.4f, -4.4f, 11, 1.6f, 12.6f, 9, 8, 15.4f, 0, 16.8f, -8, 15.4f, -12.6f, 9, -11, 1.6f, -4.4f, -4.4f);
        v.Fan(new V2(0, 6), glass, C(226, 240, 250, 226), Ink, 1.9f);
        var w = MathF.Sin(t * 2.4f);
        v.Fan(new V2(0, 9), S(-10.8f, 4 + w, -4, 3.2f + (w * 0.4f), 4, 4 - (w * 0.4f), 10.8f, 4 - w, 11, 9.4f, 7, 14.2f, 0, 15.4f, -7, 14.2f, -11, 9.4f), liquid);
        v.Soft(0, 12, 8, 4, Vg.Lighten(liquid, 0.6f), 0.7f);
        v.Stroke(-10.4f, 4 + w, 0, 4.8f, 10.4f, 4 - w, Vg.Lighten(liquid, 0.55f), 1.3f, 0.6f);
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.5f) + (i * 0.27f)) % 1;
            v.Circle(-5 + (i * 3.6f), 13.6f - (k * 8), 0.8f + (i % 2 * 0.6f), Vg.WithAlpha(White, 0.75f * (1 - (k * 0.6f))));
        }

        v.Stroke(-9.4f, 10, -10, 3, -4.6f, -1.6f, Vg.WithAlpha(White, 0.9f), 1.8f);
        v.Circle(-7.6f, 12.4f, 1, Vg.WithAlpha(White, 0.8f));
        Craft.Round(v, -5.4f, -11.4f, 5.4f, -8, 1.4f, C(236, 246, 252), Ink, 1.4f);
        Craft.Block(v, -4.2f, -17.4f, 4.2f, -11, 1.6f, C(196, 140, 96), 1.5f);
        foreach (var (x, y) in stackalloc[] { (-1.6f, -14f), (1.8f, -15.4f), (0.6f, -12.8f) })
            v.Circle(x, y, 0.6f, C(140, 90, 56));
    }
}
