using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>Los dibujos de «Cuidados»: bañera con espuma, moogle mimado, luna dormilona, sol que despierta y jarabe.</summary>
public static class CarePainter
{
    private static readonly uint L = MogPainter.Line;
    private static readonly uint Blush = Vg.Col(245, 150, 165, 190);

    /// <summary>Ojitos cerrados y contentos, sonrisa y coloretes, para cualquier cosa con cara.</summary>
    private static void Face(Vg v, float x, float y, float s, bool asleep = false)
    {
        var (a0, a1) = asleep ? (0.3f, MathF.PI - 0.3f) : (MathF.PI + 0.3f, MathF.Tau - 0.3f);
        v.Arc(x - (3.6f * s), y, 1.7f * s, 1.6f * s, a0, a1, L, 1.1f * s);
        v.Arc(x + (3.6f * s), y, 1.7f * s, 1.6f * s, a0, a1, L, 1.1f * s);
        v.Arc(x, y + (1.8f * s), 1.5f * s, 1.3f * s, 0.2f, MathF.PI - 0.2f, L, 1f * s);
        v.Ellipse(x - (6f * s), y + (2.2f * s), 1.6f * s, 1.1f * s, Blush);
        v.Ellipse(x + (6f * s), y + (2.2f * s), 1.6f * s, 1.1f * s, Blush);
    }

    /// <summary>Bañera con patas, espuma, un patito y pompas que suben. Cabe en un cuadro de unas 36 unidades.</summary>
    public static void Bath(Vg v, float t)
    {
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.35f) + (i * 0.33f)) % 1;
            v.Circle(-7 + (i * 8) + (MathF.Sin((t * 2) + i) * 1.2f), -4 - (k * 11), 1.4f + (i % 2 * 0.7f), Vg.Col(190, 230, 250, (int)(190 * (1 - k))), Vg.Col(120, 185, 225, (int)(230 * (1 - k))), 0.7f);
        }

        // Patito que se mece en el agua.
        var d = v;
        d.Origin = v.P(3, -3 + (MathF.Sin(t * 2.4f) * 0.7f));
        d.Rotation = MathF.Sin(t * 1.8f) * 0.1f;
        d.Ellipse(1, 1, 5.5f, 4, Vg.Col(255, 215, 80), L, 0.9f);
        d.Circle(-2, -4, 3.4f, Vg.Col(255, 215, 80), L, 0.9f);
        d.Ellipse(-5.6f, -3.4f, 2, 1, Vg.Col(245, 140, 60), L, 0.6f);
        d.Circle(-2.9f, -4.8f, 0.7f, L);

        v.Ellipse(-9, 13, 2, 2.6f, Vg.Col(240, 195, 90), L, 0.9f);
        v.Ellipse(9, 13, 2, 2.6f, Vg.Col(240, 195, 90), L, 0.9f);
        v.Poly(new Vector2[] { new(-15, 0), new(15, 0), new(13.4f, 7), new(9, 12), new(-9, 12), new(-13.4f, 7) }, Vg.Col(250, 252, 255), L, 1.3f);
        v.Poly(new Vector2[] { new(-12.6f, 8), new(12.6f, 8), new(9, 11.4f), new(-9, 11.4f) }, Vg.Col(205, 225, 242));
        for (var i = 0; i < 6; i++)
            v.Circle(-12 + (i * 4.8f), 0.2f + (MathF.Sin((t * 1.7f) + (i * 1.3f)) * 0.5f), 3 + (i % 2 * 0.7f), Vg.Col(232, 246, 255), Vg.Col(150, 200, 230), 0.7f);
        Face(v, 0, 6, 0.75f);
    }

    /// <summary>Carita de moogle con los ojos cerrados de gusto, su pompón y un corazón que late.</summary>
    public static void Pet(Vg v, float t)
    {
        var tilt = MathF.Sin(t * 2.6f) * 0.08f;
        var h = v;
        h.Origin = v.P(-2, 4);
        h.Rotation = tilt;
        h.Curve(0, -9, 1, -13, 4, -15, L, 1.2f);
        h.Circle(5, -16.5f, 3.6f, Vg.Col(232, 80, 90), L, 1);
        h.Circle(3.9f, -17.6f, 1, Vg.Col(255, 190, 195));
        h.Tri(-10, -4, -5, -9, -11, -12, Vg.Col(252, 246, 240), L, 1);
        h.Tri(10, -4, 5, -9, 11, -12, Vg.Col(252, 246, 240), L, 1);
        h.Ellipse(0, 0, 11.5f, 10, Vg.Col(252, 246, 240), L, 1.2f);
        h.Circle(0, 0.4f, 1.9f, Vg.Col(222, 84, 78));
        h.Arc(-5, -1, 2, 1.9f, MathF.PI + 0.2f, MathF.Tau - 0.2f, L, 1.2f);
        h.Arc(5, -1, 2, 1.9f, MathF.PI + 0.2f, MathF.Tau - 0.2f, L, 1.2f);
        h.Arc(0, 3.6f, 2, 1.7f, 0.2f, MathF.PI - 0.2f, L, 1.1f);
        h.Ellipse(-7.6f, 3, 2, 1.4f, Blush);
        h.Ellipse(7.6f, 3, 2, 1.4f, Blush);

        var beat = 1 + (MathF.Max(0, MathF.Sin(t * 5)) * 0.18f);
        v.Heart(12, -7, 5.4f * beat, L);
        v.Heart(12, -7, 4.4f * beat, Vg.Col(245, 95, 130));
        v.Circle(10.4f, -8.6f, 0.9f, Vg.Col(255, 215, 225));
    }

    /// <summary>Luna dormida con gorro de noche.</summary>
    public static void Moon(Vg v, float t)
    {
        var bob = MathF.Sin(t * 1.5f) * 0.6f;
        var c = Vg.Col(255, 226, 125);
        v.Circle(-1, 2 + bob, 11.5f, c, L, 1.2f);
        v.Circle(-5, 6 + bob, 2, Vg.Col(240, 200, 95));
        v.Circle(5, -1 + bob, 1.3f, Vg.Col(240, 200, 95));
        Face(v, -1, 3 + bob, 0.95f, asleep: true);
        var sway = MathF.Sin(t * 1.9f);
        v.Fan(new Vector2(0, -8 + bob), new Vector2[] { new(-11, -4 + bob), new(-5, -13 + bob), new(5, -14 + bob), new(12, -7 + bob + sway), new(6, -8.5f + bob), new(8.6f, -4.4f + bob), new(0, -7 + bob) }, Vg.Col(120, 130, 220), L, 1);
        v.Line(-10.6f, -3.4f + bob, 8.4f, -4 + bob, Vg.Col(245, 246, 255), 3);
        v.Circle(12.6f, -5 + bob + sway, 2.3f, Vg.Col(250, 250, 255), L, 0.8f);
        for (var i = 0; i < 2; i++)
        {
            var k = ((t * 0.4f) + (i * 0.5f)) % 1;
            v.Text(9 + (i * 2) + (k * 3), 1 - (k * 9), "z", Vg.Col(150, 160, 240, (int)(255 * (1 - k))), 9 - (i * 2));
        }
    }

    /// <summary>Sol sonriente con los rayos girando despacio.</summary>
    public static void Sun(Vg v, float t)
    {
        for (var i = 0; i < 8; i++)
        {
            var r = v;
            r.Flat = true;
            r.Rotation = (t * 0.5f) + (i * MathF.PI / 4);
            var len = 15.5f + (MathF.Sin((t * 3) + i) * 0.8f);
            r.Tri(-3, -9, 3, -9, 0, -len, i % 2 == 0 ? Vg.Col(255, 175, 65) : Vg.Col(255, 205, 85), L, 0.8f);
        }

        v.Circle(0, 0, 10, Vg.Col(255, 218, 95), L, 1.2f);
        v.Ellipse(-4, -5, 2.6f, 1.6f, Vg.Col(255, 243, 185));
        Face(v, 0, -0.4f, 0.95f);
    }

    /// <summary>Frasco de jarabe con cara, una cruz en forma de corazón y una pastilla al lado.</summary>
    public static void Medicine(Vg v, float t)
    {
        var b = v;
        b.Origin = v.P(-3, 0);
        b.Rotation = MathF.Sin(t * 1.6f) * 0.05f;
        b.Rect(-4, -15, 4, -9.4f, Vg.Col(245, 246, 250), L, 1.1f);
        b.Line(-1.4f, -14, -1.4f, -10.6f, Vg.Col(200, 205, 215), 0.8f);
        b.Line(1.4f, -14, 1.4f, -10.6f, Vg.Col(200, 205, 215), 0.8f);
        b.Poly(new Vector2[] { new(-4.4f, -9.4f), new(4.4f, -9.4f), new(9, -5), new(9, 12), new(7, 14), new(-7, 14), new(-9, 12), new(-9, -5) }, Vg.Col(245, 130, 165), L, 1.2f);
        b.Ellipse(-6.4f, -1, 1, 4, Vg.Col(255, 200, 218));
        b.Rect(-7, -1, 7, 9.6f, Vg.Col(255, 252, 246), L, 0.7f);
        Face(b, 0, 3.4f, 0.8f);
        b.Heart(0, -5, 2.6f, Vg.Col(255, 240, 245));

        var p = v;
        p.Origin = v.P(11, 9 + (MathF.Sin(t * 2.2f) * 0.5f));
        p.Rotation = 0.7f;
        p.Circle(0, -3.6f, 3.4f, Vg.Col(110, 200, 190), L, 0.9f);
        p.Circle(0, 3.6f, 3.4f, Vg.Col(255, 252, 246), L, 0.9f);
        p.Rect(-3.1f, -3.6f, 3.1f, 0, Vg.Col(110, 200, 190));
        p.Rect(-3.1f, 0, 3.1f, 3.6f, Vg.Col(255, 252, 246));
        p.Line(-3.4f, -3.6f, -3.4f, 3.6f, L, 0.9f);
        p.Line(3.4f, -3.6f, 3.4f, 3.6f, L, 0.9f);
        p.Line(-3.2f, 0, 3.2f, 0, L, 0.8f);
    }
}
