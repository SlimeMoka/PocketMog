using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// Pincel para las criaturas de las aventuras: cuerpos con volumen (borde en sombra, luz arriba a la izquierda), ojos que parpadean,
/// patas y cuernos. Todo se desvanece con <see cref="Fade"/> y pone cara de dolor con <see cref="Hurt"/>.
/// </summary>
internal readonly struct Foe
{
    public readonly Vg V;
    public readonly float T;
    public readonly float Fade;
    public readonly bool Hurt;
    public readonly uint Line;

    public Foe(Vg v, float t, float fade, bool hurt, uint line = 0)
    {
        V = v;
        T = t;
        Fade = Math.Clamp(fade, 0, 1);
        Hurt = hurt;
        Line = Vg.WithAlpha(line == 0 ? Vg.Col(58, 44, 56) : line, Fade);
    }

    public uint C(int r, int g, int b, int a = 255) => Vg.Col(r, g, b, (int)(a * Fade));

    /// <summary>El mismo pincel movido, girado y estirado.</summary>
    public Foe At(float x, float y, float sx = 1, float sy = 1, float rot = 0)
    {
        var v = V;
        v.Origin = V.P(x, y);
        v.Stretch = new Vector2(V.Stretch.X * sx, V.Stretch.Y * sy);
        v.Rotation = rot;
        return new Foe(v, T, Fade, Hurt, Line | 0xFF000000);
    }

    public void Shadow(float rx, float x = 0) => V.Soft(x, 0.5f, rx * 1.15f, rx * 0.17f, C(40, 22, 46), 0.42f, 0.2f);

    /// <summary>Bola con volumen.</summary>
    public void Ball(float x, float y, float rx, float ry, uint col, float thick = 1.4f)
    {
        if (Vg.Fine)
        {
            V.Ellipse(x, y, rx, ry, col, Line, thick);
            V.Soft(x - (rx * 0.34f), y - (ry * 0.46f), rx * 0.4f, ry * 0.26f, Vg.Lighten(col, 0.7f), 0.6f * Fade);
            return;
        }

        V.Ellipse(x, y, rx, ry, Vg.Darken(col, 0.2f), Line, thick);
        V.Ellipse(x - (rx * 0.07f), y - (ry * 0.08f), rx * 0.86f, ry * 0.85f, col);
        V.Ellipse(x - (rx * 0.3f), y - (ry * 0.42f), rx * 0.4f, ry * 0.26f, Vg.WithAlpha(Vg.Lighten(col, 0.55f), 0.6f));
    }

    /// <summary>Cuerpo de contorno suave que pasa por los puntos (x, y seguidos). Tiene que verse entero desde su centro.</summary>
    public void Blob(uint col, params ReadOnlySpan<float> xy) => Shape(col, true, 1.4f, xy);

    /// <summary>Mancha suave, sin borde ni volumen (barrigas, dibujos de la piel).</summary>
    public void Patch(uint col, params ReadOnlySpan<float> xy) => Shape(col, false, 0, xy);

    private void Shape(uint col, bool volume, float thick, ReadOnlySpan<float> xy)
    {
        const int steps = 5;
        var n = xy.Length / 2;
        Span<Vector2> pts = stackalloc Vector2[n * steps];
        var mid = Vector2.Zero;
        for (var i = 0; i < n; i++)
        {
            var a = Pt(xy, i - 1, n);
            var b = Pt(xy, i, n);
            var c = Pt(xy, i + 1, n);
            var d = Pt(xy, i + 2, n);
            mid += b / n;
            for (var j = 0; j < steps; j++)
            {
                var u = j / (float)steps;
                pts[(i * steps) + j] = 0.5f * ((2 * b) + ((c - a) * u) + (((2 * a) - (5 * b) + (4 * c) - d) * u * u) + (((3 * b) - a - (3 * c) + d) * u * u * u));
            }
        }

        if (!volume)
        {
            V.Fan(mid, pts, col);
            return;
        }

        if (Vg.Fine)
        {
            V.Fan(mid, pts, col, Line, thick);
            return;
        }

        V.Fan(mid, pts, Vg.Darken(col, 0.2f), Line, thick);
        Span<Vector2> inner = stackalloc Vector2[pts.Length];
        for (var i = 0; i < pts.Length; i++)
            inner[i] = mid + ((pts[i] - mid) * 0.87f) + new Vector2(-0.7f, -0.9f);
        V.Fan(mid, inner, col);
    }

    private static Vector2 Pt(ReadOnlySpan<float> xy, int i, int n)
    {
        i = ((i % n) + n) % n;
        return new Vector2(xy[i * 2], xy[(i * 2) + 1]);
    }

    /// <summary>Pata, brazo o cola: un tubo curvo con borde y brillo.</summary>
    public void Limb(float x0, float y0, float cx, float cy, float x1, float y1, float w, uint col)
    {
        // Muy doblado (un codo cerrado), una línea gruesa sacaría picos: se hace con tramos redondos.
        var (ax, ay, bx, by) = (cx - x0, cy - y0, x1 - cx, y1 - cy);
        if ((ax * bx) + (ay * by) < 0.45f * MathF.Sqrt(((ax * ax) + (ay * ay)) * ((bx * bx) + (by * by))))
        {
            for (var pass = 0; pass < 2; pass++)
            {
                var (c, r) = pass == 0 ? (Line, (w / 2) + 1.1f) : (col, w / 2);
                var last = new Vector2(x0, y0);
                V.Circle(x0, y0, r, c);
                for (var i = 1; i <= 9; i++)
                {
                    var p = MogPainter.Quad(new Vector2(x0, y0), new Vector2(cx, cy), new Vector2(x1, y1), i / 9f);
                    V.Line(last.X, last.Y, p.X, p.Y, c, r * 2);
                    V.Circle(p.X, p.Y, r, c);
                    last = p;
                }
            }

            return;
        }

        V.Circle(x0, y0, (w / 2) + 1.1f, Line);
        V.Circle(x1, y1, (w / 2) + 1.1f, Line);
        V.Curve(x0, y0, cx, cy, x1, y1, Line, w + 2.2f);
        V.Circle(x0, y0, w / 2, col);
        V.Circle(x1, y1, w / 2, col);
        V.Curve(x0, y0, cx, cy, x1, y1, col, w);
        var o = w * 0.2f;
        V.Curve(x0 - o, y0 - o, cx - o, cy - o, x1 - o, y1 - o, Vg.WithAlpha(Vg.Lighten(col, 0.35f), 0.55f), w * 0.28f);
    }

    /// <summary>Cuerno, diente u oreja: triángulo con media cara más clara. El último punto es la punta.</summary>
    public void Spike(float x0, float y0, float x1, float y1, float tx, float ty, uint col, float thick = 1.2f)
    {
        V.Tri(x0, y0, x1, y1, tx, ty, Vg.Darken(col, 0.14f), Line, thick);
        V.Tri(x0, y0, (x0 + x1) / 2, (y0 + y1) / 2, tx, ty, Vg.Lighten(col, 0.12f));
    }

    /// <summary>Ojo con iris de color y brillos. <paramref name="brow"/>: ceja, positiva si está enfadada (baja hacia el centro).</summary>
    public void Eye(float x, float y, float r, uint iris, float brow = 0, bool left = true)
    {
        var side = left ? 1 : -1;
        if (Hurt)
        {
            V.Line(x - (side * r * 0.7f), y - (r * 0.7f), x + (side * r * 0.6f), y, Line, 1.6f);
            V.Line(x + (side * r * 0.6f), y, x - (side * r * 0.7f), y + (r * 0.7f), Line, 1.6f);
            return;
        }

        var blink = (T % 3.7f) is > 3.55f;
        if (blink)
        {
            V.Arc(x, y - (r * 0.2f), r * 0.85f, r * 0.55f, 0.15f, MathF.PI - 0.15f, Line, 1.5f);
        }
        else
        {
            V.Ellipse(x, y, r, r * 1.12f, C(255, 255, 255), Line, 1);
            V.Ellipse(x - (r * 0.16f), y + (r * 0.06f), r * 0.74f, r * 0.86f, iris);
            V.Ellipse(x - (r * 0.2f), y + (r * 0.1f), r * 0.44f, r * 0.56f, C(38, 28, 42));
            V.Circle(x - (r * 0.42f), y - (r * 0.4f), r * 0.27f, C(255, 255, 255));
            V.Circle(x + (r * 0.12f), y + (r * 0.45f), r * 0.14f, C(255, 255, 255, 200));
        }

        if (brow != 0)
            V.Line(x - (side * r * 1.1f), y - (r * (1.35f + (brow * 0.45f))), x + (side * r * 0.9f), y - (r * (1.35f - (brow * 0.35f))), Line, 1.7f);
    }

    public void Eyes(float x0, float x1, float y, float r, uint iris, float brow = 0)
    {
        Eye(x0, y, r, iris, brow);
        Eye(x1, y, r, iris, brow, left: false);
    }

    /// <summary>Ojo que brilla (golems, momias, armaduras).</summary>
    public void Glow(float x, float y, float r, uint col)
    {
        var k = 0.75f + (0.25f * MathF.Sin(T * 3));
        V.Circle(x, y, r * 2.1f, Vg.WithAlpha(col, 0.22f * k));
        if (Hurt)
        {
            V.Line(x - r, y, x + r, y, col, 1.8f);
            return;
        }

        V.Circle(x, y, r, col);
        V.Circle(x - (r * 0.2f), y - (r * 0.2f), r * 0.5f, C(255, 255, 255, 230));
    }

    public void Cheeks(float x0, float x1, float y, float r = 2.6f)
    {
        V.Ellipse(x0, y, r, r * 0.65f, C(250, 120, 130, 130));
        V.Ellipse(x1, y, r, r * 0.65f, C(250, 120, 130, 130));
    }

    /// <summary>Boca: sonrisa cerrada o, si abre, con lengua.</summary>
    public void Mouth(float x, float y, float w, bool open = false)
    {
        if (Hurt)
        {
            V.Ellipse(x, y + (w * 0.3f), w * 0.45f, w * 0.5f, C(110, 45, 60), Line, 1);
            return;
        }

        if (!open)
        {
            V.Arc(x, y, w, w * 0.7f, 0.2f, MathF.PI - 0.2f, Line, 1.4f);
            return;
        }

        V.Poly(new Vector2[] { new(x - w, y), new(x + w, y), new(x + (w * 0.72f), y + (w * 0.75f)), new(x, y + (w * 1.05f)), new(x - (w * 0.72f), y + (w * 0.75f)) }, C(120, 45, 62), Line, 1.2f);
        V.Ellipse(x, y + (w * 0.7f), w * 0.48f, w * 0.24f, C(245, 125, 135));
    }

    public void Tooth(float x, float y, float s) => V.Tri(x - s, y, x + s, y, x, y + (s * 1.9f), C(255, 252, 240), Line, 0.7f);

    /// <summary>Mechones de pelo en punta por un arco de elipse.</summary>
    public void Tufts(float x, float y, float rx, float ry, float a0, float a1, int n, float len, uint col)
    {
        for (var i = 0; i < n; i++)
        {
            var a = a0 + ((a1 - a0) * (i + 0.5f) / n);
            var h = MathF.Abs(a1 - a0) / n * 0.62f;
            var k = len * (i % 2 == 0 ? 1 : 0.72f);
            V.Tri(x + (MathF.Cos(a - h) * rx), y + (MathF.Sin(a - h) * ry), x + (MathF.Cos(a + h) * rx), y + (MathF.Sin(a + h) * ry), x + (MathF.Cos(a) * (rx + k)), y + (MathF.Sin(a) * (ry + k)), col, Line, 1);
        }
    }

    /// <summary>Chispas que suben (fuego, magia).</summary>
    public void Sparks(float x, float y, float w, float h, int n, uint col, float r = 1.6f)
    {
        for (var i = 0; i < n; i++)
        {
            var k = ((T * 0.6f) + (i / (float)n)) % 1f;
            V.Circle(x + (w * (((i * 0.618f) % 1f) - 0.5f)) + (MathF.Sin((T * 3) + i) * 1.5f), y - (k * h), r * (1 - (k * 0.5f)), Vg.WithAlpha(col, MathF.Sin(k * MathF.PI)));
        }
    }

    /// <summary>Llama de tres capas con la base en (x, y).</summary>
    public void Flame(float x, float y, float w, float h, uint outer, uint mid, uint core, float seed = 0)
    {
        var f = MathF.Sin((T * 9) + seed) * w * 0.16f;
        var g = 1 + (0.09f * MathF.Sin((T * 11) + (seed * 2)));
        Patch(outer, x - (w * 0.5f), y - (h * 0.18f), x - (w * 0.4f), y - (h * 0.5f), x + f, y - (h * g), x + (w * 0.4f), y - (h * 0.45f), x + (w * 0.5f), y - (h * 0.16f), x, y + (h * 0.05f));
        Patch(mid, x - (w * 0.33f), y - (h * 0.14f), x - (w * 0.24f), y - (h * 0.4f), x + (f * 0.7f), y - (h * 0.72f * g), x + (w * 0.25f), y - (h * 0.36f), x + (w * 0.33f), y - (h * 0.13f), x, y + (h * 0.02f));
        Patch(core, x - (w * 0.18f), y - (h * 0.1f), x + (f * 0.3f), y - (h * 0.42f * g), x + (w * 0.18f), y - (h * 0.1f), x, y);
    }
}
