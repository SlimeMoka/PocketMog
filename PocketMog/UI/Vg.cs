using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// Dibujo vectorial sencillo sobre una lista de dibujo de ImGui, con su propio sistema de
/// coordenadas: origen, escala, estiramiento (para el «squash») y giro.
/// </summary>
public partial struct Vg
{
    public ImDrawListPtr Dl;
    public Vector2 Origin;
    public float Scale;
    public Vector2 Stretch;

    /// <summary>Sin volumen: suelos, caminos, soles, resplandores y todo lo que no es un bulto.</summary>
    public bool Flat;

    /// <summary>Acabado de ilustración: contornos finos del color de cada cosa y un toque de luz en lo redondo. Los moogles llevan el suyo.</summary>
    public bool Rich;
    private float cos;
    private float sin;

    public Vg(ImDrawListPtr dl, Vector2 origin, float scale)
    {
        Dl = dl;
        Origin = origin;
        Scale = scale;
        Stretch = Vector2.One;
        Flat = false;
        Rich = true;
        cos = 1;
        sin = 0;
    }

    public float Rotation
    {
        set
        {
            cos = MathF.Cos(value);
            sin = MathF.Sin(value);
        }
    }

    /// <summary>El mismo lienzo, con el origen en un punto del dibujo, girado <paramref name="turn"/> más y a otra escala.</summary>
    public readonly Vg At(Vector2 p, float turn = 0, float scale = 1)
    {
        var v = this;
        v.Origin = P(p);
        v.Scale = Scale * scale;
        var (s, c) = MathF.SinCos(Stretch.X < 0 ? -turn : turn);
        (v.cos, v.sin) = ((cos * c) - (sin * s), (sin * c) + (cos * s));
        return v;
    }

    /// <summary>Punto local → pantalla.</summary>
    public readonly Vector2 P(float x, float y)
    {
        x *= Stretch.X;
        y *= Stretch.Y;
        return Origin + (new Vector2((x * cos) - (y * sin), (x * sin) + (y * cos)) * Scale);
    }

    public readonly Vector2 P(Vector2 v) => P(v.X, v.Y);

    public readonly float W(float width) => Math.Max(0.6f, width * Scale);

    public static uint Col(int r, int g, int b, int a = 255) => (uint)((a << 24) | (b << 16) | (g << 8) | r);

    public static uint Col(Vector4 c) => Col((int)(c.X * 255), (int)(c.Y * 255), (int)(c.Z * 255), (int)(c.W * 255));

    public static uint WithAlpha(uint col, float alpha) => (col & 0x00FFFFFF) | ((uint)(Math.Clamp(alpha, 0, 1) * ((col >> 24) & 0xFF)) << 24);

    /// <summary>Mezcla dos colores (t = 0 → a, 1 → b).</summary>
    public static uint Mix(uint a, uint b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        int Ch(int shift) => (int)((((a >> shift) & 0xFF) * (1 - t)) + (((b >> shift) & 0xFF) * t));
        return (uint)(Ch(0) | (Ch(8) << 8) | (Ch(16) << 16) | (Ch(24) << 24));
    }

    /// <summary>Oscurece sin apagar el color: las sombras tiran a violeta.</summary>
    public static uint Darken(uint c, float f)
    {
        f = Math.Clamp(f, 0, 1);
        var (r, g, b) = (c & 0xFF, (c >> 8) & 0xFF, (c >> 16) & 0xFF);
        return Col((int)((r * (1 - (f * 0.9f))) + (f * 14)), (int)((g * (1 - f)) + (f * 14)), (int)((b * (1 - (f * 0.84f))) + (f * 14)), (int)(c >> 24));
    }

    public static uint Lighten(uint c, float f) => Mix(c, Col(255, 255, 255, (int)((c >> 24) & 0xFF)), f);

    public static uint Hsv(float h, float s, float v, int a = 255)
    {
        h = ((h % 1) + 1) % 1;
        var i = (int)(h * 6);
        var f = (h * 6) - i;
        float p = v * (1 - s), q = v * (1 - (f * s)), t = v * (1 - ((1 - f) * s));
        var (r, g, b) = (i % 6) switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q),
        };
        return Col((int)(r * 255), (int)(g * 255), (int)(b * 255), a);
    }

    // ---------------- Formas ----------------

    public readonly void Ellipse(float cx, float cy, float rx, float ry, uint fill, uint stroke = 0, float thick = 1.6f)
    {
        // Lo que apenas ocupa unos píxeles se dibuja con menos puntos: no se nota y las listas de miniaturas pesan la mitad.
        var px = (MathF.Abs(rx) + MathF.Abs(ry)) * Scale * 0.5f;
        if (px < 0.2f || Hidden(P(cx, cy), (MathF.Max(MathF.Abs(rx), MathF.Abs(ry)) * Wide) + W(thick)))
            return;
        var n = px < 1.2f ? 6 : px < 2.4f ? 8 : px < 4.5f ? 10 : Math.Clamp((int)px, 12, 48);
        if (Fine && px >= ((stroke >> 24) == 0 && (fill >> 24) < 150 ? 2.6f : 3.4f))
        {
            // Lo translúcido sin borde son luces, sombras y brillos: se deshacen en vez de recortarse.
            if (!Flat && (stroke >> 24) == 0 && (fill >> 24) is > 0 and < 150)
            {
                Soft(cx, cy, rx * 1.2f, ry * 1.2f, fill, 1, 0.28f);
                return;
            }

            n = px < 9 ? 14 : Math.Clamp((int)(px * 0.55f) + 12, 18, 56);
            Span<Vector2> on = stackalloc Vector2[n];
            var mid = P(cx, cy);
            var (ax, ay) = (P(cx + rx, cy) - mid, P(cx, cy + ry) - mid);
            var unit = Round(n);
            for (var i = 0; i < n; i++)
                on[i] = mid + (ax * unit[i].X) + (ay * unit[i].Y);

            var k = Depth(fill, px);
            if (k > 0)
            {
                Mound(mid, on, fill, px, k);
                if (Rich && (stroke >> 24) != 0)
                    Rim(mid, on, fill, px, k);
            }
            else if ((fill >> 24) != 0)
            {
                foreach (var p in on)
                    Dl.PathLineTo(p);
                Dl.PathFillConvex(fill);
            }

            if ((stroke >> 24) != 0)
                Ink(on, Tint(stroke, fill), W(thick));
            return;
        }

        if ((fill >> 24) != 0)
        {
            foreach (var o in Round(n))
                Dl.PathLineTo(P(cx + (o.X * rx), cy + (o.Y * ry)));
            Dl.PathFillConvex(fill);
        }

        if ((stroke >> 24) != 0)
        {
            foreach (var o in Round(n))
                Dl.PathLineTo(P(cx + (o.X * rx), cy + (o.Y * ry)));
            Dl.PathStroke(stroke, ImDrawFlags.Closed, W(thick));
        }
    }

    public readonly void Circle(float cx, float cy, float r, uint fill, uint stroke = 0, float thick = 1.6f) => Ellipse(cx, cy, r, r, fill, stroke, thick);

    /// <summary>Polígono convexo.</summary>
    public readonly void Poly(ReadOnlySpan<Vector2> pts, uint fill, uint stroke = 0, float thick = 1.6f)
    {
        if (Beyond(pts, thick))
            return;
        if ((fill >> 24) != 0)
        {
            foreach (var p in pts)
                Dl.PathLineTo(P(p));
            var from = Dl.VtxBuffer.Size;
            Dl.PathFillConvex(fill);
            var px = Reach(pts);
            var k = Depth(fill, px, (stroke >> 24) != 0 ? 0.8f : 0.42f * (1 - Step(26, 60, px)));
            if (k > 0)
                Slant(from, fill, k);
        }

        Outline(pts, Tint(stroke, fill), thick);
    }

    private readonly bool Beyond(ReadOnlySpan<Vector2> pts, float thick)
    {
        unsafe
        {
            if (cropList == 0 || cropList != (nint)Dl.Handle || pts.Length == 0)
                return false;
        }

        var (lo, hi) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var q in pts)
        {
            var p = P(q);
            lo = Vector2.Min(lo, p);
            hi = Vector2.Max(hi, p);
        }

        return Hidden(lo - new Vector2(W(thick)), hi + new Vector2(W(thick)));
    }

    /// <summary>Lo que ocupa una forma en pantalla, de lado a lado, entre dos.</summary>
    private readonly float Reach(ReadOnlySpan<Vector2> pts)
    {
        var (lo, hi) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var p in pts)
        {
            lo = Vector2.Min(lo, p);
            hi = Vector2.Max(hi, p);
        }

        var d = hi - lo;
        return MathF.Sqrt(MathF.Max(0, d.X * d.Y)) * Scale * 0.5f;
    }

    /// <summary>Pasa los puntos a pantalla y se salta los que caen casi encima del anterior (en miniaturas sobran más de la mitad).</summary>
    private readonly int Thin(ReadOnlySpan<Vector2> pts, Span<Vector2> to)
    {
        var n = 0;
        for (var i = 0; i < pts.Length; i++)
        {
            var p = P(pts[i]);
            if (n > 0 && i < pts.Length - 1 && Vector2.DistanceSquared(p, to[n - 1]) < 2.4f)
                continue;
            to[n++] = p;
        }

        return n;
    }

    /// <summary>Polígono en estrella alrededor de <paramref name="center"/> (vale para formas cóncavas como las alas).</summary>
    public readonly void Fan(Vector2 center, ReadOnlySpan<Vector2> pts, uint fill, uint stroke = 0, float thick = 1.6f)
    {
        if (Beyond(pts, thick))
            return;
        if ((fill >> 24) != 0)
        {
            // Sin suavizar cada triángulo: si no, se ven rayitas donde se juntan. El borde se suaviza aparte.
            var c = P(center);
            var flags = Dl.Flags;
            Dl.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
            Span<Vector2> on = pts.Length <= 128 ? stackalloc Vector2[pts.Length] : new Vector2[pts.Length];
            on = on[..Thin(pts, on)];
            var px = Reach(pts);
            var k = Depth(fill, px);
            if (k > 0)
            {
                Dl.Flags = flags;
                Mound(c, on, fill, px, k);
                if (Rich && (stroke >> 24) != 0)
                    Rim(c, on, fill, px, k);
                Outline(pts, Tint(stroke, fill), thick);
                return;
            }

            for (var i = 0; i < on.Length; i++)
                Dl.AddTriangleFilled(c, on[i], on[(i + 1) % on.Length], fill);
            Dl.Flags = flags;
            if ((stroke >> 24) == 0 && (fill >> 24) == 255)
            {
                foreach (var p in on)
                    Dl.PathLineTo(p);
                Dl.PathStroke(fill, ImDrawFlags.Closed, 1);
            }
        }

        Outline(pts, stroke, thick);
    }

    public readonly void Outline(ReadOnlySpan<Vector2> pts, uint stroke, float thick = 1.6f, bool closed = true)
    {
        if ((stroke >> 24) == 0 || Beyond(pts, thick))
            return;
        Span<Vector2> on = pts.Length <= 128 ? stackalloc Vector2[pts.Length] : new Vector2[pts.Length];
        on = on[..Thin(pts, on)];
        if (Fine && closed && on.Length > 2)
        {
            if (on.Length > 3 && Vector2.DistanceSquared(on[0], on[^1]) < 0.8f)
                on = on[..^1];
            Ink(on, stroke, W(thick));
            return;
        }

        foreach (var p in on)
            Dl.PathLineTo(p);
        Dl.PathStroke(stroke, closed ? ImDrawFlags.Closed : ImDrawFlags.None, W(thick));
    }

    public readonly void Rect(float x0, float y0, float x1, float y1, uint fill, uint stroke = 0, float thick = 1.6f)
        => Poly(new Vector2[] { new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1) }, fill, stroke, thick);

    public readonly void Tri(float x0, float y0, float x1, float y1, float x2, float y2, uint fill, uint stroke = 0, float thick = 1.6f)
    {
        if ((fill >> 24) != 0)
        {
            var from = Dl.VtxBuffer.Size;
            Dl.AddTriangleFilled(P(x0, y0), P(x1, y1), P(x2, y2), fill);
            var k = Depth(fill, MathF.Sqrt(MathF.Abs(((x1 - x0) * (y2 - y0)) - ((y1 - y0) * (x2 - x0)))) * Scale * 0.5f, 0.8f);
            if (k > 0)
                Slant(from, fill, k);
        }

        if ((stroke >> 24) != 0)
            Outline([new(x0, y0), new(x1, y1), new(x2, y2)], Tint(stroke, fill), thick);
    }

    public readonly void Line(float x0, float y0, float x1, float y1, uint col, float thick = 1.6f)
    {
        var (a, b, w) = (P(x0, y0), P(x1, y1), W(thick));
        if (Hidden([a, b], w))
            return;
        var k = w < 4.5f || Vector2.DistanceSquared(a, b) < w * w * 0.2f ? 0 : Depth(col, w, 0.75f);
        if (k > 0)
            Tube(a, (a + b) / 2, b, false, w, col, k);
        else
            Dl.AddLine(a, b, col, w);
    }

    public readonly void Curve(float x0, float y0, float cx, float cy, float x1, float y1, uint col, float thick = 1.6f)
    {
        var (a, c, b, w) = (P(x0, y0), P(cx, cy), P(x1, y1), W(thick));
        if (Hidden([a, c, b], w))
            return;
        var k = w < 4.5f ? 0 : Depth(col, w, 0.85f);
        if (k > 0)
        {
            if (Rich)
            {
                // Las puntas, redondas.
                Dl.AddCircleFilled(a, (w * 0.5f) - 0.2f, col);
                Dl.AddCircleFilled(b, (w * 0.5f) - 0.2f, col);
            }

            Tube(a, c, b, true, w, col, k);
        }
        else if (Fine && !Flat && w < 4.5f)
            Ribbon(a, c, b, col, thick * Scale, 0.55f);
        else
            Dl.AddBezierQuadratic(a, c, b, col, w);
    }

    /// <summary>Arco de elipse (ángulos en radianes, 0 = derecha, sentido horario en pantalla).</summary>
    public readonly void Arc(float cx, float cy, float rx, float ry, float a0, float a1, uint col, float thick = 1.6f)
    {
        if (Hidden(P(cx, cy), (MathF.Max(MathF.Abs(rx), MathF.Abs(ry)) * Wide) + W(thick)))
            return;
        var n = Math.Clamp((int)(MathF.Abs(a1 - a0) * (rx + ry) * Scale * 0.5f / 1.5f), 5, 16 + (int)Math.Max(0, (((rx + ry) * Scale * 0.5f) - 14) * 0.6f));
        for (var i = 0; i <= n; i++)
        {
            var a = a0 + ((a1 - a0) * i / n);
            Dl.PathLineTo(P(cx + (MathF.Cos(a) * rx), cy + (MathF.Sin(a) * ry)));
        }

        Dl.PathStroke(col, ImDrawFlags.None, W(thick));
    }

    /// <summary>Corazón centrado en (x, y).</summary>
    public readonly void Heart(float x, float y, float r, uint fill)
    {
        Span<Vector2> pts = stackalloc Vector2[r * Scale < 4 ? 14 : 26];
        for (var i = 0; i < pts.Length; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / pts.Length);
            pts[i] = new Vector2(x + (r * 1.04f * s * s * s), y + (r * ((-0.86f * c) + (0.3f * MathF.Cos(i * 2 * MathF.Tau / pts.Length)) + (0.13f * MathF.Cos(i * 3 * MathF.Tau / pts.Length)) + (0.04f * MathF.Cos(i * 4 * MathF.Tau / pts.Length)))));
        }

        Fan(new Vector2(x, y), pts, fill);
    }

    /// <summary>Estrella de cinco puntas.</summary>
    public readonly void Star(float x, float y, float r, uint fill, float rot = 0)
    {
        Span<Vector2> pts = stackalloc Vector2[10];
        for (var i = 0; i < 10; i++)
        {
            var a = rot - (MathF.PI / 2) + (i * MathF.PI / 5);
            var rr = i % 2 == 0 ? r : r * 0.45f;
            pts[i] = new Vector2(x + (MathF.Cos(a) * rr), y + (MathF.Sin(a) * rr));
        }

        Fan(new Vector2(x, y), pts, fill);
    }

    public readonly void Text(float x, float y, string text, uint col, float size)
    {
        UiKit.Write(Dl, text, size * Scale, P(x, y), col);
    }
}
