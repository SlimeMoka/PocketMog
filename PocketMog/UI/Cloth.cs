using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// Telas sobre el tronco de un moogle. La altura <c>s</c> va de 0 (justo bajo la barbilla) a 1 (abajo del todo), y <c>u</c> de -1 a 1,
/// así una prenda encaja igual en un bebé, en uno regordete o en uno delgado.
/// </summary>
internal readonly struct Cloth
{
    public readonly Vg V;
    public readonly MogPainter.Torso T;
    public readonly uint Line;
    public readonly float Time;

    /// <summary>Tamaño de los adornos (1 en un adulto).</summary>
    public readonly float K;
    private readonly float top;

    public Cloth(Vg v, MogPainter.Torso t, float chin, uint line, float time)
    {
        V = v;
        T = t;
        Line = line;
        Time = time;
        top = Math.Clamp(t.V(chin), -0.95f, 0.3f);
        K = Math.Clamp((1 - top) * t.Ry / 30f, 0.5f, 1.15f);
    }

    public float S(float s) => top + (s * (1 - top));

    public Vector2 P(float u, float s) => T.At(u, S(s));

    public float Half(float s) => T.Half(S(s));

    /// <summary>La prenda entera, desde los hombros hasta la altura <paramref name="s1"/>.</summary>
    public void Body(uint col, float s1 = 1, float grow = 0.8f) => T.Wrap(V, -0.97f, S(s1), col, Line, grow);

    public void Band(float s0, float s1, uint col, float grow = 1.1f, float thick = 1.2f, float u0 = -1, float u1 = 1) => T.Wrap(V, S(s0), S(s1), col, Line, grow, thick, u0, u1);

    /// <summary>Cinta lisa, sin borde (rayas, ribetes).</summary>
    public void Stripe(float s, uint col, float thick, float u0 = -0.95f, float u1 = 0.95f) => T.Seam(V, S(s), col, thick * K, u0, u1);

    public void Drop(float u, float s0, float s1, uint col, float thick) => T.Drop(V, u, S(s0), S(s1), col, thick * K);

    /// <summary>Costura a puntadas alrededor del cuerpo.</summary>
    public void Stitch(float s, uint col, float u0 = -0.9f, float u1 = 0.9f, int n = 12)
    {
        for (var i = 0; i < n; i++)
        {
            var (a, b) = (P(u0 + ((u1 - u0) * i / n), s), P(u0 + ((u1 - u0) * (i + 0.55f) / n), s));
            V.Line(a.X, a.Y, b.X, b.Y, col, 0.8f * K);
        }
    }

    public void StitchDown(float u, float s0, float s1, uint col, int n = 7)
    {
        for (var i = 0; i < n; i++)
        {
            var (a, b) = (P(u, s0 + ((s1 - s0) * i / n)), P(u, s0 + ((s1 - s0) * (i + 0.55f) / n)));
            V.Line(a.X, a.Y, b.X, b.Y, col, 0.8f * K);
        }
    }

    /// <summary>Pieza de tela con las esquinas en (u, s): sus bordes siguen la curva del cuerpo.</summary>
    public void Piece(uint col, uint line, float thick, params ReadOnlySpan<Vector2> corners)
    {
        const int per = 5;
        Span<Vector2> pts = stackalloc Vector2[corners.Length * per];
        var mid = Vector2.Zero;
        for (var i = 0; i < corners.Length; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
            mid += P(a.X, a.Y);
            for (var j = 0; j < per; j++)
            {
                var c = Vector2.Lerp(a, b, j / (float)per);
                pts[(i * per) + j] = P(c.X, c.Y);
            }
        }

        mid /= corners.Length;
        MogPainter.Solid(V, mid, pts, col, Vg.Darken(col, 0.17f), line, thick, 0.88f, -0.3f, -0.4f);
    }

    public void Button(float u, float s, float r, uint col)
    {
        var p = P(u, s);
        r *= K;
        V.Circle(p.X, p.Y, r, Vg.Darken(col, 0.16f), Line, 0.9f);
        V.Circle(p.X - (r * 0.12f), p.Y - (r * 0.16f), r * 0.72f, col);
        V.Circle(p.X - (r * 0.32f), p.Y - (r * 0.36f), r * 0.26f, Vg.WithAlpha(Vg.Col(255, 255, 255), 0.8f));
    }

    /// <summary>Bolsillo con solapa y pespunte.</summary>
    public void Pocket(float u, float s, float w, float h, uint col, bool flap = true)
    {
        var p = P(u, s);
        w *= K;
        h *= K;
        V.Soft(p.X + (0.5f * K), p.Y + (h * 0.72f), w * 0.66f, h * 0.6f, Vg.Col(60, 32, 50), 0.4f, 0.3f);
        MogPainter.Solid(V, new Vector2(p.X, p.Y + (h / 2)), new Vector2[] { new(p.X - (w / 2), p.Y), new(p.X + (w / 2), p.Y), new(p.X + (w / 2), p.Y + (h * 0.72f)), new(p.X + (w * 0.3f), p.Y + h), new(p.X - (w * 0.3f), p.Y + h), new(p.X - (w / 2), p.Y + (h * 0.72f)) }, col, Vg.Darken(col, 0.18f), Line, 1, 0.84f, 0, -0.2f);
        if (flap)
        {
            V.Poly(new Vector2[] { new(p.X - (w * 0.56f), p.Y - (0.4f * K)), new(p.X + (w * 0.56f), p.Y - (0.4f * K)), new(p.X + (w * 0.5f), p.Y + (h * 0.26f)), new(p.X, p.Y + (h * 0.44f)), new(p.X - (w * 0.5f), p.Y + (h * 0.26f)) }, Vg.Lighten(col, 0.1f), Line, 0.9f);
            if (V.Scale > 1)
                V.Circle(p.X, p.Y + (h * 0.17f), 0.8f * K, Vg.Col(176, 112, 78), Line, 0.4f);
            return;
        }

        V.Line(p.X - (w * 0.4f), p.Y + (h * 0.22f), p.X + (w * 0.4f), p.Y + (h * 0.22f), Vg.Darken(col, 0.3f), 0.8f);
    }

    /// <summary>Arrugas suaves de la tela.</summary>
    public void Folds(uint col)
    {
        var c = Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.75f);
        foreach (var (u, s, d) in new[] { (-0.62f, 0.52f, 1f), (0.66f, 0.42f, -1f), (-0.4f, 0.86f, 1f), (0.46f, 0.84f, -1f) })
        {
            var (a, m, b) = (P(u, s), P(u + (0.1f * d), s + 0.12f), P(u + (0.24f * d), s + 0.13f));
            V.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, c, 1.1f * K);
        }
    }

    /// <summary>Falda con vuelo desde la altura <paramref name="s0"/> hasta casi el suelo. Devuelve los puntos del bajo.</summary>
    public Vector2[] Skirt(float s0, float flare, float hem, uint col, int folds = 4, bool ragged = false)
    {
        const int n = 17;
        var w = Half(s0);
        var y0 = P(1, s0).Y;
        var bottom = -hem * K;
        var wide = T.Rx * flare;
        var sway = MathF.Sin(Time * 1.5f) * 0.7f;
        var edge = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var u = 1 - (2f * i / (n - 1));
            var wave = ragged ? (i % 2 == 0 ? 2.2f : -1.6f) * K : MathF.Cos(u * folds * MathF.PI) * 0.9f * K;
            edge[i] = new Vector2((u * wide) + sway, bottom + (3.2f * K * (1 - (u * u))) + wave - 1);
        }

        var pts = new Vector2[n + 14];
        var at = 0;
        for (var i = 0; i < 7; i++)
            pts[at++] = P(-1 + (i / 3f), s0);
        for (var i = 1; i <= 4; i++)
            pts[at++] = Bow(new Vector2(w, y0), edge[0], i / 5f, 1);
        foreach (var p in edge)
            pts[at++] = p;
        for (var i = 2; i >= 0; i--)
            pts[at++] = Bow(new Vector2(-w, y0), edge[n - 1], (i + 1) / 4f, -1);
        MogPainter.Solid(V, new Vector2(sway * 0.5f, (y0 + bottom) / 2), pts, col, Vg.Darken(col, 0.2f), Line, 1.6f, 0.93f, -0.5f, -0.7f);
        var dark = Vg.WithAlpha(Vg.Darken(col, 0.32f), 0.8f);
        for (var i = 1; i < folds; i++)
        {
            var u = -1 + (2f * i / folds);
            var a = P(u * 0.8f, s0 + 0.14f);
            V.Curve(a.X, a.Y, u * w * 0.95f, (a.Y + bottom) / 2, (u * wide * 0.94f) + sway, bottom + (2.4f * K * (1 - (u * u))) - (1.4f * K), dark, 1.1f * K);
        }

        return edge;
    }

    private static Vector2 Bow(Vector2 a, Vector2 b, float k, int side) => Vector2.Lerp(a, b, k) + new Vector2(side * MathF.Sin(k * MathF.PI) * 1.2f, 0);

    /// <summary>Ribete que recorre el bajo de una falda.</summary>
    public void Hem(ReadOnlySpan<Vector2> edge, uint col, float thick, float up = 2)
    {
        Span<Vector2> pts = stackalloc Vector2[edge.Length];
        for (var i = 0; i < edge.Length; i++)
            pts[i] = new Vector2(edge[i].X * 0.965f, edge[i].Y - (up * K));
        V.Outline(pts, col, thick * K, false);
    }

    /// <summary>Cuello de pelo.</summary>
    public void Ruff(uint col, float size = 1)
    {
        var p = P(0, 0.03f);
        var w = Math.Max(Half(0.02f), T.Rx * 0.8f);
        MogPainter.Fuzz(V, 0, p.Y - 0.6f, w * 0.98f, 4.4f * K * size, 18, 2.4f * K, 0.2f, Vg.Darken(col, 0.1f), Line, 1.2f);
        MogPainter.Fuzz(V, -0.4f, p.Y - 1.2f, w * 0.9f, 3.5f * K * size, 16, 1.6f * K, 0.5f, col);
    }

    /// <summary>Cinturón con hebilla.</summary>
    public void Belt(float s, uint col, uint buckle, float h = 0.13f)
    {
        Band(s, s + h, col, 1.5f, 1.1f);
        if (buckle == 0)
            return;
        var p = P(0, s + (h / 2));
        var r = 3.4f * K;
        V.Rect(p.X - r, p.Y - (r * 0.82f), p.X + r, p.Y + (r * 0.82f), Vg.Darken(buckle, 0.22f), Line, 1);
        V.Rect(p.X - (r * 0.8f), p.Y - (r * 0.66f), p.X + (r * 0.7f), p.Y + (r * 0.5f), buckle);
        V.Rect(p.X - (r * 0.42f), p.Y - (r * 0.3f), p.X + (r * 0.42f), p.Y + (r * 0.3f), Vg.Darken(col, 0.3f));
        V.Line(p.X, p.Y, p.X + (r * 0.7f), p.Y, Vg.Lighten(buckle, 0.4f), 0.9f * K);
    }

    /// <summary>Gema engarzada.</summary>
    public void Gem(float u, float s, float r, uint col, uint setting)
    {
        var p = P(u, s);
        r *= K;
        V.Circle(p.X, p.Y, r * 1.35f, Vg.Darken(setting, 0.12f), Line, 1);
        V.Circle(p.X, p.Y, r, Vg.Darken(col, 0.3f));
        V.Circle(p.X - (r * 0.1f), p.Y - (r * 0.14f), r * 0.76f, col);
        V.Ellipse(p.X - (r * 0.3f), p.Y - (r * 0.38f), r * 0.34f, r * 0.22f, Vg.WithAlpha(Vg.Col(255, 255, 255), 0.9f));
    }

    public void Star(float u, float s, float r, uint col, float rot = 0)
    {
        var p = P(u, s);
        V.Star(p.X, p.Y, r * K, col, rot);
    }

    /// <summary>Florecita de cinco pétalos.</summary>
    public void Flower(float u, float s, float r, uint petal, uint heart, float rot = 0)
    {
        var p = P(u, s);
        MogPainter.Blossom(V, p.X, p.Y, r * K, petal, heart, Vg.WithAlpha(Vg.Darken(petal, 0.35f), 0.8f), rot);
    }

    /// <summary>Lazada de una faja: nudo y dos cabos que se mueven.</summary>
    public void Knot(float u, float s, uint col, float len = 9)
    {
        var p = P(u, s);
        var sway = MathF.Sin((Time * 2) + u) * 1.1f;
        foreach (var (dx, l) in new[] { (3.4f, 1f), (-0.6f, 0.8f) })
            V.Poly(new Vector2[] { new(p.X - (1.4f * K), p.Y), new(p.X + (1.8f * K), p.Y), new(p.X + ((dx + 2) * K) + sway, p.Y + (len * l * K)), new(p.X + ((dx - 2) * K) + sway, p.Y + ((len + 0.8f) * l * K)) }, dx > 0 ? col : Vg.Darken(col, 0.18f), Line, 1);
        V.Ellipse(p.X, p.Y, 2.8f * K, 2.4f * K, Vg.Lighten(col, 0.08f), Line, 1);
    }
}
