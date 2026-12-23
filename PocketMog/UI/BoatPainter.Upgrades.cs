using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los dibujos de las mejoras de la barca, en un cuadro de 58 puntos; lucen más con cada nivel.</summary>
public static partial class BoatPainter
{
    private static uint Metal(int level) => level switch { <= 1 => Vg.Col(158, 170, 192), 2 => Vg.Col(240, 196, 96), _ => Vg.Col(140, 214, 244) };

    public static void Upgrade(Vg v, string id, int level, float t)
    {
        v.Soft(0, 21, 19, 5, Vg.Col(40, 26, 40), 0.35f);
        switch (id)
        {
            case "sails": SailsIcon(v, level, t); break;
            case "hull": HullIcon(v, level); break;
            case "hold": HoldIcon(v, level, t); break;
            case "harpoon":
                SeaView.Harpoon(v.At(new Vector2(-1, 1), -0.78f, 0.98f), level, t);
                Coil(v.At(new Vector2(12, 14), 0, 1), level);
                break;
            case "lantern": StormLantern(v, level, t); break;
            default:
                Coil(v.At(new Vector2(-11, 15), 0, 0.9f), level);
                Anchor(v.At(new Vector2(2, 1), 0.16f + (MathF.Sin(t * 1.4f) * 0.04f), 1.38f));
                if (level > 1)
                    v.Circle(2, 0, 3.4f, Metal(level), Craft.L, 1.2f);
                break;
        }

        if (level >= 3)
        {
            var k = 0.6f + (0.4f * MathF.Sin(t * 3));
            v.Star(-20, -19, 4.4f * k, Vg.Col(255, 252, 226));
            v.Star(21, -11, 3 * (1.4f - k), Vg.Col(255, 252, 226));
        }
    }

    private static void SailsIcon(Vg v, int level, float t)
    {
        for (var i = 0; i < 3; i++)
        {
            var y = -12 + (i * 11);
            var k = ((t * 0.5f) + (i * 0.33f)) % 1;
            v.Curve(-27 + (k * 5), y, -20 + (k * 5), y - 4, -13 + (k * 6), y + 1, Vg.Col(255, 255, 255, (int)(210 * MathF.Sin(k * MathF.PI))), 1.8f);
        }

        Craft.Wood(v, -2.2f, -25, 2.2f, 23, Vg.Col(170, 116, 72), upright: true);
        const int cols = 9, rows = 9;
        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> tone = stackalloc uint[cols * rows];
        var cloth = level switch { <= 1 => Vg.Col(250, 242, 222), 2 => Vg.Col(255, 220, 178), _ => Vg.Col(190, 226, 250) };
        var band = level switch { <= 1 => Vg.Col(226, 206, 170), 2 => Vg.Col(232, 112, 96), _ => Vg.Col(84, 130, 214) };
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (a, b) = (i / (cols - 1f), j / (rows - 1f));
                var puff = MathF.Sin(b * MathF.PI) * (7 + MathF.Sin(t * 2));
                pts[(j * cols) + i] = new Vector2(-15 + (a * 32) + puff - (b * 1.5f), -19 + (b * 33) + (MathF.Sin(a * MathF.PI) * 3 * b));
                var c = j is 2 or 3 or 6 ? band : cloth;
                tone[(j * cols) + i] = Vg.Mix(Vg.Darken(c, 0.24f * (1 - a)), Vg.Lighten(c, 0.3f), MathF.Exp(-MathF.Pow((a - 0.62f) / 0.24f, 2)));
            }
        }

        v.Sheet(cols, rows, pts, tone);
        Span<Vector2> rim = stackalloc Vector2[(cols + rows) * 2];
        var n = 0;
        for (var i = 0; i < cols; i++)
            rim[n++] = pts[i];
        for (var j = 0; j < rows; j++)
            rim[n++] = pts[(j * cols) + cols - 1];
        for (var i = cols - 1; i >= 0; i--)
            rim[n++] = pts[((rows - 1) * cols) + i];
        for (var j = rows - 1; j >= 0; j--)
            rim[n++] = pts[j * cols];
        for (var i = 0; i < n; i++)
            v.Line(rim[i].X, rim[i].Y, rim[(i + 1) % n].X, rim[(i + 1) % n].Y, Craft.L, 1.8f);
        foreach (var y in new[] { -20f, 14.5f })
        {
            v.Line(-19, y, 21, y, Craft.L, 5);
            v.Line(-19, y, 21, y, Vg.Col(196, 140, 88), 3);
            v.Line(-18, y - 0.8f, 20, y - 0.8f, Vg.Col(240, 200, 150), 0.9f);
            foreach (var x in new[] { -19, 21 })
                v.Circle(x, y, 2.6f, Metal(level), Craft.L, 1.1f);
        }
    }

    private static void HullIcon(Vg v, int level)
    {
        for (var i = 0; i < 4; i++)
        {
            var y = -19 + (i * 10.2f);
            var x = 23 - (i * 2.6f);
            var wood = i % 2 == 0 ? Vg.Col(196, 136, 84) : Vg.Col(180, 120, 74);
            v.Poly(new Vector2[] { new(-x, y), new(x, y), new(x - 2.6f, y + 9.6f), new(-x + 2.6f, y + 9.6f) }, wood, Craft.L, 1.9f);
            v.Line(-x + 3, y + 1.8f, x - 3, y + 1.8f, Vg.Col(240, 194, 138), 1.2f);
            v.Curve(-x + 5, y + 5.4f, -4, y + 3.6f, 3, y + 5.8f, Vg.Col(132, 84, 54, 170), 0.9f);
            v.Curve(4, y + 6.8f, 10, y + 5.4f, x - 5, y + 7, Vg.Col(132, 84, 54, 170), 0.9f);
        }

        // Un fleje de metal por nivel, con sus remaches.
        var metal = Metal(level);
        for (var i = 0; i < level; i++)
        {
            var x = level == 1 ? 0 : -12 + (i * (24f / (level - 1)));
            v.Poly(new Vector2[] { new(x - 3.4f, -21.5f), new(x + 3.4f, -21.5f), new((x * 0.86f) + 3, 22), new((x * 0.86f) - 3, 22) }, metal, Craft.L, 1.6f);
            v.Line(x - 1.6f, -19, (x * 0.86f) - 1.4f, 20, Vg.Lighten(metal, 0.6f), 1.1f);
            for (var j = 0; j < 4; j++)
                v.Circle(x * (1 - (j * 0.04f)), -16 + (j * 10.6f), 1.5f, Vg.Lighten(metal, 0.3f), Vg.Darken(metal, 0.5f), 0.8f);
        }
    }

    private static void HoldIcon(Vg v, int level, float t)
    {
        // Los peces asoman, con la caja delante.
        for (var i = 0; i < level + 1; i++)
        {
            var x = (i - (level / 2f)) * (28f / (level + 1));
            var up = MathF.Sin((t * 2) + (i * 1.7f)) * 1.2f;
            var col = (i % 4) switch { 0 => Vg.Col(96, 176, 226), 1 => Vg.Col(248, 148, 110), 2 => Vg.Col(150, 208, 130), _ => Vg.Col(222, 154, 226) };
            v.Poly(new Vector2[] { new(x - 1, -13 + up), new(x - 7, -23 + up), new(x, -19 + up), new(x + 7, -23 + up), new(x + 1, -13 + up) }, Vg.Darken(col, 0.15f), Craft.L, 1.4f);
            v.Ellipse(x, -4 + up, 6, 11, col, Craft.L, 1.6f);
            v.Soft(x - 2, -8 + up, 2.4f, 5, Vg.Col(255, 255, 255), 0.5f);
        }

        Craft.Block(v, -21, -3, 21, 21, 2, Vg.Col(190, 132, 82));
        for (var i = 0; i < 2; i++)
        {
            v.Line(-20, 5 + (i * 8), 20, 5 + (i * 8), Vg.Col(112, 70, 48), 1.3f);
            v.Line(-20, 6.3f + (i * 8), 20, 6.3f + (i * 8), Vg.Col(236, 186, 132, 150), 0.8f);
        }

        var metal = Metal(level);
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Round(v, (s * 18) - 2.6f, -4, (s * 18) + 2.6f, 22, 1.4f, metal, Craft.L, 1.3f);
            for (var j = 0; j < 3; j++)
                v.Circle(s * 18, 0 + (j * 9), 1.2f, Vg.Lighten(metal, 0.5f), Vg.Darken(metal, 0.5f), 0.7f);
        }

        v.Heart(0, 10, 6.4f, Vg.Col(112, 70, 48));
        v.Heart(0, 10, 4.8f, Vg.Col(255, 236, 206));
    }

    private static void StormLantern(Vg v, int level, float t)
    {
        var flame = 0.85f + (0.1f * MathF.Sin(t * 9)) + (0.05f * MathF.Sin(t * 23));
        var glow = level >= 3 ? Vg.Col(150, 226, 255) : Vg.Col(255, 214, 110);
        v.Soft(0, 3, 30, 29, glow, 0.5f * flame);
        var metal = level <= 1 ? Vg.Col(126, 94, 78) : Metal(level);
        v.Arc(0, -13, 9, 11, MathF.PI, MathF.Tau, Craft.L, 4);
        v.Arc(0, -13, 9, 11, MathF.PI, MathF.Tau, metal, 1.9f);
        Craft.Round(v, -10.5f, -8, 10.5f, 15, 7, Vg.Mix(glow, Vg.Col(255, 250, 226), 0.6f), Craft.L, 1.9f);
        v.Soft(0, 5, 9, 11, Vg.Col(255, 255, 240), 0.85f * flame);
        Craft.Flame(v, 0, 13, 9 * flame, 15 * flame, t);
        for (var i = -1; i <= 1; i++)
            v.Curve(i * 9, -7, i * 12, 3, i * 9, 14, metal, 1.4f);
        v.Stroke(-7, -2, -9, 4, -7, 9, Vg.Col(255, 255, 255, 210), 1.9f, 0.4f);
        v.Poly(new Vector2[] { new(-7, -15), new(7, -15), new(12.5f, -7), new(-12.5f, -7) }, metal, Craft.L, 1.8f);
        v.Line(-6, -13, 4, -13, Vg.Lighten(metal, 0.55f), 1.2f);
        Craft.Round(v, -12.5f, 14, 12.5f, 21, 2.4f, metal, Craft.L, 1.8f);
        v.Line(-10, 16, 6, 16, Vg.Lighten(metal, 0.55f), 1.2f);
    }

    /// <summary>Un rollo de cabo.</summary>
    private static void Coil(Vg v, int level)
    {
        var rope = level >= 3 ? Vg.Col(196, 224, 244) : Vg.Col(226, 194, 138);
        for (var i = 2; i >= 0; i--)
        {
            var r = 5 + (i * 2.7f);
            v.Arc(0, 0, r, r * 0.62f, 0, MathF.Tau, Craft.L, 4);
            v.Arc(0, 0, r, r * 0.62f, 0, MathF.Tau, i % 2 == 0 ? rope : Vg.Darken(rope, 0.14f), 2.5f);
        }

        for (var i = 0; i < 12; i++)
        {
            var a = i * MathF.Tau / 12;
            v.Line(MathF.Cos(a) * 9.4f, MathF.Sin(a) * 5.8f, MathF.Cos(a + 0.12f) * 11.4f, MathF.Sin(a + 0.12f) * 7.1f, Vg.Darken(rope, 0.4f), 0.8f);
        }
    }
}
