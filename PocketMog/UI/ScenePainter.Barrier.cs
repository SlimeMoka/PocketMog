using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las barreras de la granja que cortan el paso al tractor, con su señal.</summary>
public static partial class ScenePainter
{
    private static readonly uint SignRed = Vg.Col(222, 66, 66);

    /// <summary>Un tramo de barrera entre dos puntos del suelo, de rayas rojas y blancas. <paramref name="bump"/>: cuánto tiembla (0 a 1).</summary>
    public static void Barrier(ImDrawListPtr dl, TownCam cam, Vector2 a, Vector2 b, bool first, bool last, float bump, float t)
    {
        var c = Ground(dl, cam, t);
        var shake = bump * MathF.Sin(t * 46) * 2.2f;
        var v = Stand(c, a.X + shake, a.Y);
        var d = b - a;
        var len = d.Length();
        var paint = Vg.Col(255, 250, 242);
        v.Poly(new Vector2[] { new(-3, 1), new(d.X - 3, d.Y + 1), new(d.X + 9, d.Y + 5), new(9, 5) }, Vg.Col(40, 30, 50, 50));
        foreach (var h in new[] { 33f, 17f })
        {
            const float high = 11;
            Vector2 At(float k, float up) => (d * k) - new Vector2(0, h - high + up);

            // Canto de arriba, para que la tabla tenga grosor.
            v.Poly(new[] { At(0, high) + new Vector2(0, 0), At(1, high), At(1, high) + new Vector2(2.4f, -2.6f), At(0, high) + new Vector2(2.4f, -2.6f) }, Vg.Darken(paint, 0.12f), Craft.L, 1.2f);
            v.Poly(new[] { At(0, 0), At(1, 0), At(1, high), At(0, high) }, paint, Craft.L, 1.6f);
            var n = Math.Max(2, (int)MathF.Round(len / 13));
            for (var i = 0; i < n; i += 2)
            {
                var (k0, k1) = (i / (float)n, (i + 1) / (float)n);
                var lean = 0.34f / n;
                v.Poly(new[] { At(MathF.Max(0.02f, k0 - lean), 1), At(MathF.Min(0.98f, k1 - lean), 1), At(MathF.Min(0.98f, k1 + lean), high - 1), At(MathF.Max(0.02f, k0 + lean), high - 1) }, SignRed);
            }

            v.Line(At(0.03f, high - 2.4f).X, At(0.03f, high - 2.4f).Y, At(0.97f, high - 2.4f).X, At(0.97f, high - 2.4f).Y, Vg.Col(255, 255, 255, 120), 1.6f);
            v.Line(At(0.03f, 1.8f).X, At(0.03f, 1.8f).Y, At(0.97f, 1.8f).X, At(0.97f, 1.8f).Y, Vg.Col(90, 40, 60, 60), 1.8f);
        }

        if (first)
            BarrierPost(v, 0, 0, t, a.X);
        if (last)
            BarrierPost(v, d.X, d.Y, t, b.X);
    }

    /// <summary>Poste con su lucecita, que parpadea despacio.</summary>
    private static void BarrierPost(Vg v, float x, float y, float t, float seed)
    {
        var p = v.At(new Vector2(x, y));
        Craft.Shadow(p, 1, 2, 11, 3);
        Craft.Wood(p, -4.6f, -40, 4.6f, 2, Craft.Oak, 1, true, 1.6f);
        Craft.Round(p, -5.4f, -31, 5.4f, -26, 1.4f, Craft.White, Craft.L, 1.1f);
        Craft.Round(p, -5.4f, -14, 5.4f, -9, 1.4f, Craft.White, Craft.L, 1.1f);
        for (var i = 0; i < 3; i++)
            GameTuft(p, -7 + (i * 7), 3, 5 + (i % 2 * 2), t);
        var lit = MathF.Max(0, MathF.Sin((t * 2.4f) + seed));
        if (lit > 0.2f)
            p.Soft(0, -47, 15, 15, Vg.Col(255, 186, 70), 0.42f * lit, 0.1f);
        Craft.Round(p, -5, -43, 5, -39, 1.4f, Vg.Col(92, 88, 108), Craft.L, 1.2f);
        p.Fan(new Vector2(0, -46), Craft.Soft(new(-4.6f, -43), new(-4.4f, -49), new(0, -52.4f), new(4.4f, -49), new(4.6f, -43)), Vg.Mix(Vg.Col(236, 138, 52), Vg.Col(255, 220, 120), lit), Craft.L, 1.4f);
        p.Ellipse(-1.6f, -48.6f, 1.2f, 1.8f, Vg.Col(255, 255, 255, 210));
    }

    private static void GameTuft(Vg v, float x, float y, float h, float t)
    {
        var sway = MathF.Sin((t * 1.4f) + x) * 0.8f;
        foreach (var k in new[] { -1, 0, 1 })
            v.Line(x, y, x + (k * 2.4f) + sway, y - h + Math.Abs(k), Vg.Col(88, 156, 78), 1.5f);
    }

    /// <summary>La señal: tractores no, y debajo un cartelito verde con la cabeza de un moogle y la flecha hacia el hueco.</summary>
    public static void NoTractorSign(ImDrawListPtr dl, TownCam cam, Vector2 at, Vector2 way, float bump, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y).At(Vector2.Zero, bump * MathF.Sin(t * 38) * 0.05f);
        Craft.Shadow(v, 2, 2, 15, 3.6f);
        Craft.Wood(v, -3.6f, -94, 3.6f, 2, Craft.Walnut, 1, true, 1.7f);
        for (var i = 0; i < 3; i++)
            GameTuft(v, -8 + (i * 8), 4, 6 + (i % 2 * 2), t);

        var s = v.At(new Vector2(0, -80));
        s.Circle(1.6f, 2, 25, Vg.Col(40, 30, 50, 60));
        s.Circle(0, 0, 25, SignRed, Craft.L, 2);
        s.Arc(0, 0, 22.6f, 22.6f, 3.5f, 5.3f, Vg.Col(255, 170, 160, 190), 2);
        s.Circle(0, 0, 18.6f, Vg.Col(255, 252, 244), Vg.Darken(SignRed, 0.3f), 1.1f);

        // El tractor, en silueta con su relieve.
        var ink = Vg.Col(64, 58, 82);
        s.Poly(new Vector2[] { new(-9, -10), new(2, -10), new(2.6f, -3), new(12, -2), new(12, 5), new(-10, 5) }, ink);
        s.Poly(new Vector2[] { new(-6.6f, -7.8f), new(0, -7.8f), new(0.6f, -2.6f), new(-6.6f, -2.6f) }, Vg.Col(176, 214, 232));
        s.Line(8, -2, 8, -9, ink, 2.2f);
        s.Circle(-5.4f, 5, 7, ink, Vg.Col(255, 252, 244), 1.4f);
        s.Circle(-5.4f, 5, 2.6f, Vg.Col(255, 252, 244));
        s.Circle(9, 7.4f, 4.4f, ink, Vg.Col(255, 252, 244), 1.3f);
        s.Circle(9, 7.4f, 1.6f, Vg.Col(255, 252, 244));
        s.Line(-13.4f, -13.4f, 13.4f, 13.4f, Vg.Darken(SignRed, 0.3f), 6);
        s.Line(-13.4f, -13.4f, 13.4f, 13.4f, SignRed, 4.2f);
        foreach (var y in new[] { -21.6f, 21.6f })
            s.Circle(0, y, 1.3f, Vg.Col(255, 226, 214), Craft.L, 0.8f);

        // Por aquí se pasa a pie.
        var g = v.At(new Vector2(0, -42));
        Craft.Round(g, -20, -11, 20, 11, 4, Vg.Col(86, 166, 104), Craft.L, 1.8f);
        Craft.Round(g, -17.6f, -8.8f, 17.6f, 8.8f, 3, 0, Vg.Col(236, 250, 230), 1.2f);
        var dir = Vector2.Normalize(way);
        var side = dir.X < 0 ? 1 : -1;
        var m = g.At(new Vector2(side * 8, 1.4f), 0, 0.92f);
        foreach (var e in new[] { -1, 1 })
            m.Tri(e * 6.2f, -1, e * 1.6f, -5.4f, e * 5.8f, -8, Craft.White);
        m.Circle(0, 0, 6.2f, Craft.White);
        m.Line(0, -6, 0.8f, -8.4f, Craft.White, 1.2f);
        m.Circle(1, -9.4f, 2, Vg.Col(236, 88, 100));
        foreach (var e in new[] { -1, 1 })
            m.Circle(e * 2.4f, -0.4f, 0.9f, ink);
        m.Ellipse(0, 1.8f, 1.5f, 1.1f, Vg.Col(236, 88, 100));
        var nudge = MathF.Max(0, MathF.Sin(t * 3)) * 1.6f;
        var arrow = g.At(new Vector2(-side * 7.4f, 0) + (dir * nudge), MathF.Atan2(dir.Y, dir.X));
        arrow.Line(-6, 0, 2, 0, Craft.White, 3);
        arrow.Tri(1, -5, 1, 5, 7.4f, 0, Craft.White);
    }
}
