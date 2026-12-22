using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// Dibujo vectorial sencillo sobre una lista de dibujo de ImGui, con su propio sistema de
/// coordenadas: origen, escala, estiramiento (para el «squash») y giro.
/// </summary>
public struct Vg
{
    public ImDrawListPtr Dl;
    public Vector2 Origin;
    public float Scale;
    public Vector2 Stretch;
    private float cos;
    private float sin;

    public Vg(ImDrawListPtr dl, Vector2 origin, float scale)
    {
        Dl = dl;
        Origin = origin;
        Scale = scale;
        Stretch = Vector2.One;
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

    public static uint Darken(uint c, float f) => Mix(c, Col(30, 20, 30, (int)((c >> 24) & 0xFF)), f);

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
        if (px < 0.2f)
            return;
        var n = px < 1.2f ? 6 : px < 2.4f ? 8 : px < 4.5f ? 10 : Math.Clamp((int)px, 12, 48);
        if ((fill >> 24) != 0)
        {
            for (var i = 0; i < n; i++)
            {
                var a = i * MathF.Tau / n;
                Dl.PathLineTo(P(cx + (MathF.Cos(a) * rx), cy + (MathF.Sin(a) * ry)));
            }

            Dl.PathFillConvex(fill);
        }

        if ((stroke >> 24) != 0)
        {
            for (var i = 0; i < n; i++)
            {
                var a = i * MathF.Tau / n;
                Dl.PathLineTo(P(cx + (MathF.Cos(a) * rx), cy + (MathF.Sin(a) * ry)));
            }

            Dl.PathStroke(stroke, ImDrawFlags.Closed, W(thick));
        }
    }

    public readonly void Circle(float cx, float cy, float r, uint fill, uint stroke = 0, float thick = 1.6f) => Ellipse(cx, cy, r, r, fill, stroke, thick);

    /// <summary>Polígono convexo.</summary>
    public readonly void Poly(ReadOnlySpan<Vector2> pts, uint fill, uint stroke = 0, float thick = 1.6f)
    {
        if ((fill >> 24) != 0)
        {
            foreach (var p in pts)
                Dl.PathLineTo(P(p));
            Dl.PathFillConvex(fill);
        }

        Outline(pts, stroke, thick);
    }

    /// <summary>Pasa los puntos a pantalla y se salta los que caen casi encima del anterior (en miniaturas sobran más de la mitad).</summary>
    private readonly int Thin(ReadOnlySpan<Vector2> pts, Span<Vector2> to)
    {
        var n = 0;
        for (var i = 0; i < pts.Length; i++)
        {
            var p = P(pts[i]);
            if (n > 0 && i < pts.Length - 1 && Vector2.DistanceSquared(p, to[n - 1]) < 0.8f)
                continue;
            to[n++] = p;
        }

        return n;
    }

    /// <summary>Polígono en estrella alrededor de <paramref name="center"/> (vale para formas cóncavas como las alas).</summary>
    public readonly void Fan(Vector2 center, ReadOnlySpan<Vector2> pts, uint fill, uint stroke = 0, float thick = 1.6f)
    {
        if ((fill >> 24) != 0)
        {
            // Sin suavizar cada triángulo: si no, se ven rayitas donde se juntan. El borde se suaviza aparte.
            var c = P(center);
            var flags = Dl.Flags;
            Dl.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
            Span<Vector2> on = pts.Length <= 128 ? stackalloc Vector2[pts.Length] : new Vector2[pts.Length];
            on = on[..Thin(pts, on)];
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
        if ((stroke >> 24) == 0)
            return;
        Span<Vector2> on = pts.Length <= 128 ? stackalloc Vector2[pts.Length] : new Vector2[pts.Length];
        foreach (var p in on[..Thin(pts, on)])
            Dl.PathLineTo(p);
        Dl.PathStroke(stroke, closed ? ImDrawFlags.Closed : ImDrawFlags.None, W(thick));
    }

    public readonly void Rect(float x0, float y0, float x1, float y1, uint fill, uint stroke = 0, float thick = 1.6f)
        => Poly(new Vector2[] { new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1) }, fill, stroke, thick);

    public readonly void Tri(float x0, float y0, float x1, float y1, float x2, float y2, uint fill, uint stroke = 0, float thick = 1.6f)
    {
        if ((fill >> 24) != 0)
            Dl.AddTriangleFilled(P(x0, y0), P(x1, y1), P(x2, y2), fill);
        if ((stroke >> 24) != 0)
            Outline(new Vector2[] { new(x0, y0), new(x1, y1), new(x2, y2) }, stroke, thick);
    }

    public readonly void Line(float x0, float y0, float x1, float y1, uint col, float thick = 1.6f)
        => Dl.AddLine(P(x0, y0), P(x1, y1), col, W(thick));

    public readonly void Curve(float x0, float y0, float cx, float cy, float x1, float y1, uint col, float thick = 1.6f)
        => Dl.AddBezierQuadratic(P(x0, y0), P(cx, cy), P(x1, y1), col, W(thick));

    /// <summary>Arco de elipse (ángulos en radianes, 0 = derecha, sentido horario en pantalla).</summary>
    public readonly void Arc(float cx, float cy, float rx, float ry, float a0, float a1, uint col, float thick = 1.6f)
    {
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
        Circle(x - (r * 0.5f), y - (r * 0.2f), r * 0.55f, fill);
        Circle(x + (r * 0.5f), y - (r * 0.2f), r * 0.55f, fill);
        Tri(x - (r * 1.02f), y, x + (r * 1.02f), y, x, y + r, fill);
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
