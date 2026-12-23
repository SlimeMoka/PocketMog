using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>Lo que comparten los minijuegos de la granja: el paisaje, las vallas, el perrito, el zorro y las balas de paja.</summary>
internal static class FarmStage
{
    private static readonly uint L = Craft.L;

    /// <summary>Cielo, sol, nubes, sierras, bosquecillos, molino y granero, hasta la altura <paramref name="y"/>. <paramref name="shift"/>: lo que se ha desplazado la vista.</summary>
    public static void Far(Vg v, float w, float y, float t, float shift = 0)
    {
        GameArt.Grad(v, -12, -12, w + 12, y * 0.62f, Vg.Col(112, 192, 240), Vg.Col(198, 232, 246));
        GameArt.Grad(v, -12, y * 0.6f, w + 12, y + 4, Vg.Col(198, 232, 246), Vg.Col(255, 238, 206));
        var sun = v.At(new Vector2(w * 0.8f, y * 0.24f), t * 0.05f);
        for (var i = 3; i > 0; i--)
            sun.Circle(0, 0, 14 + (i * 9), Vg.Col(255, 244, 190, (byte)(20 + ((3 - i) * 16))));
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
            sun.Line(c * 16, s * 16, c * (21 + (i % 2 * 4)), s * (21 + (i % 2 * 4)), Vg.Col(255, 232, 140, 190), 2);
        }

        sun.Circle(0, 0, 12.6f, Vg.Col(255, 226, 118), Vg.Col(240, 178, 84), 1.4f);
        sun.Ellipse(-4, -4, 4, 3, Vg.Col(255, 250, 214, 210));
        for (var i = 0; i < 4; i++)
        {
            var x = Wrap((w * (0.12f + (i * 0.29f))) + (t * (3 + i)) - (shift * 0.03f), w + 120) - 60;
            GameArt.Cloud(v, x, (y * 0.2f) + (i % 2 * y * 0.17f), 0.5f + (i % 3 * 0.13f), Vg.Col(255, 255, 255), Vg.Col(214, 230, 246), 0);
        }

        // Pájaros a lo lejos.
        for (var i = 0; i < 3; i++)
        {
            var (x, by) = (Wrap((t * 14) + (i * 26), w + 160) - 40, (y * 0.34f) + (MathF.Sin(t + i) * 3) + (i * 5));
            var f = MathF.Sin((t * 7) + i) * 2.4f;
            v.Curve(x - 5, by - f, x - 2, by - 2, x, by, Vg.Col(92, 104, 142), 1.3f);
            v.Curve(x, by, x + 2, by - 2, x + 5, by - f, Vg.Col(92, 104, 142), 1.3f);
        }

        // Sierras de tres tonos, cada una a su paso.
        GameArt.Ground(v, w, x => (y * 0.62f) + (MathF.Sin((x + (shift * 0.05f)) * 0.017f) * 10) + (MathF.Sin((x + (shift * 0.05f)) * 0.041f) * 4), y + 2, Vg.Col(160, 200, 208), Vg.Col(140, 184, 198), 1.2f);
        GameArt.Ground(v, w, x => (y * 0.75f) + (MathF.Sin(((x + (shift * 0.11f)) * 0.021f) + 2) * 8), y + 2, Vg.Col(150, 204, 158), Vg.Col(122, 180, 138), 1.2f);
        for (var i = 0; i < 7; i++)
        {
            // Campos de labor en las lomas.
            var x = Wrap((i * w / 5) - (shift * 0.11f), w + 160) - 80;
            var top = (y * 0.75f) + (MathF.Sin(((x + (shift * 0.11f)) * 0.021f) + 2) * 8);
            var col = i % 3 == 0 ? Vg.Col(236, 208, 116) : i % 3 == 1 ? Vg.Col(176, 214, 122) : Vg.Col(212, 178, 126);
            v.Poly(new Vector2[] { new(x - 24, top + 7), new(x + 20, top + 5), new(x + 30, top + 17), new(x - 30, top + 19) }, col);
            for (var k = 0; k < 4; k++)
                v.Line(x - 18 + (k * 11), top + 7, x - 22 + (k * 13), top + 17, Vg.Darken(col, 0.16f), 1);
        }

        Windmill(v.At(new Vector2(Wrap((w * 0.2f) - (shift * 0.16f), w + 200) - 60, y * 0.94f), 0, 0.62f), t);
        FarBarn(v.At(new Vector2(Wrap((w * 0.66f) - (shift * 0.16f), w + 200) - 60, y * 0.95f), 0, 0.62f));
        for (var i = 0; i < 13; i++)
        {
            var x = Wrap((i * (w + 90) / 13) - (shift * 0.2f), w + 90) - 45;
            ScenePainter.DistantTree(v, x, y + 1, 15 + (i * 7 % 10), 11 + (i * 5 % 5), i % 3 == 0 ? Vg.Col(108, 172, 118) : i % 3 == 1 ? Vg.Col(88, 156, 112) : Vg.Col(130, 188, 112), i);
        }
    }

    public static float Wrap(float x, float n) => x - (MathF.Floor(x / n) * n);

    public static void Windmill(Vg v, float t)
    {
        v.Poly(new Vector2[] { new(-13, 0), new(-8, -42), new(8, -42), new(13, 0) }, Vg.Col(250, 238, 216), L, 1.8f);
        v.Poly(new Vector2[] { new(5, 0), new(3, -42), new(8, -42), new(13, 0) }, Vg.Col(206, 178, 162, 130));
        foreach (var (x, y) in new[] { (-7f, -10f), (4f, -18f), (-3f, -26f), (6f, -6f) })
            v.Line(x - 2, y, x + 2, y, Vg.Col(196, 170, 150), 1.2f);
        v.Fan(new Vector2(0, -46), new Vector2[] { new(-12, -41), new(0, -58), new(12, -41) }, Vg.Col(206, 92, 84), L, 1.8f);
        Craft.Round(v, -4, -12, 4, 0, 3, Vg.Col(112, 152, 106), L, 1.4f);
        v.Circle(0, -30, 3.4f, Vg.Col(150, 206, 236), L, 1.3f);
        var hub = v.At(new Vector2(0, -44), t * 0.7f);
        for (var i = 0; i < 4; i++)
        {
            var b = hub.At(Vector2.Zero, i * MathF.PI / 2);
            b.Line(0, 0, 0, -27, L, 2.6f);
            b.Rect(0.8f, -27, 8, -7, Vg.Col(255, 246, 226), L, 1.2f);
            for (var k = 0; k < 3; k++)
                b.Line(1, -12 - (k * 5), 8, -12 - (k * 5), Vg.Col(206, 176, 148), 1);
        }

        hub.Circle(0, 0, 3, Craft.Gold, L, 1.3f);
    }

    private static void FarBarn(Vg v)
    {
        var red = Vg.Col(206, 82, 78);
        v.Poly(new Vector2[] { new(-28, 0), new(-28, -22), new(0, -40), new(28, -22), new(28, 0) }, red, L, 1.8f);
        for (var x = -22; x <= 22; x += 6)
            v.Line(x, -1, x, -21 - ((28 - MathF.Abs(x)) * 0.3f), Vg.Darken(red, 0.16f), 1);
        v.Poly(new Vector2[] { new(-34, -20), new(0, -45), new(34, -20), new(30, -16), new(0, -38), new(-30, -16) }, Vg.Col(252, 240, 224), L, 1.6f);
        v.Rect(-10, -17, 10, 0, Vg.Darken(red, 0.24f), Vg.Col(252, 240, 224), 2);
        v.Line(-10, -17, 10, 0, Vg.Col(252, 240, 224), 1.7f);
        v.Line(10, -17, -10, 0, Vg.Col(252, 240, 224), 1.7f);
        v.Circle(0, -28, 3.6f, Vg.Col(255, 230, 150), L, 1.3f);
        Craft.Round(v, 32, -38, 45, 0, 3, Vg.Col(204, 210, 224), L, 1.6f);
        v.Fan(new Vector2(38.5f, -40), Craft.Soft(new(32, -38), new(38.5f, -48), new(45, -38)), Vg.Col(160, 170, 196), L, 1.5f);
        foreach (var y in new[] { -28, -18, -8 })
            v.Line(33, y, 44, y, Vg.Col(160, 170, 196), 1.2f);
    }

    /// <summary>Prado con briznas, tréboles y florecillas entre esas alturas.</summary>
    public static void Meadow(Vg v, float w, float y0, float y1, float t, int seed = 3)
    {
        GameArt.Grad(v, -12, y0, w + 12, y1, Vg.Col(172, 216, 116), Vg.Col(112, 178, 92));
        for (var i = 0; i < 9; i++)
        {
            var (x, y) = (Hash(i, seed) * w, y0 + 10 + (Hash(i, seed + 1) * (y1 - y0 - 16)));
            v.Ellipse(x, y, 40 + (Hash(i, seed + 2) * 26), 7 + (Hash(i, seed + 3) * 5), i % 2 == 0 ? Vg.Col(196, 230, 134, 90) : Vg.Col(96, 162, 88, 70));
        }

        var n = (int)(w * (y1 - y0) / 640);
        for (var i = 0; i < n; i++)
        {
            var (x, d) = (Hash(i, seed + 4) * w, Hash(i, seed + 5));
            var y = y0 + 8 + (d * (y1 - y0 - 8));
            if (i % 6 == 0)
                GameArt.Flower(v, x, y, 9 + (d * 6), (i / 6 % 4) switch { 0 => Vg.Col(255, 255, 255), 1 => Vg.Col(255, 196, 214), 2 => Vg.Col(255, 226, 120), _ => Vg.Col(196, 184, 250) }, t);
            else if (i % 7 == 0)
                v.Ellipse(x, y, 3.4f, 2.2f, Vg.Col(196, 190, 186), Vg.Col(122, 112, 118), 1);
            else
                GameArt.Tuft(v, x, y, 6 + (d * 6), i % 2 == 0 ? Vg.Col(92, 160, 84) : Vg.Col(120, 184, 92), t);
        }
    }

    public static float Hash(int i, int seed)
    {
        var x = MathF.Sin((i * 127.1f) + (seed * 311.7f)) * 43758.547f;
        return x - MathF.Floor(x);
    }

    /// <summary>Poste de valla con su remate, con el pie en (x, y).</summary>
    public static void Post(Vg v, float x, float y, float h, bool cap = false)
    {
        v.Ellipse(x, y, 4.4f, 1.5f, Vg.Col(40, 60, 30, 80));
        Craft.Round(v, x - 2.8f, y - h, x + 2.8f, y, 1.6f, Vg.Col(252, 244, 230), L, 1.4f);
        v.Line(x - 1.2f, y - h + 2.4f, x - 1.2f, y - 2, Vg.Col(255, 255, 255), 1);
        v.Line(x + 1.5f, y - h + 3, x + 1.5f, y - 1.4f, Vg.Col(206, 190, 180), 1);
        if (cap)
            v.Circle(x, y - h - 1.6f, 3, Craft.Gold, L, 1.2f);
    }

    /// <summary>Tramo de valla entre dos postes: dos travesaños con sus clavos.</summary>
    public static void Rail(Vg v, Vector2 a, Vector2 b, float h)
    {
        foreach (var k in new[] { 0.78f, 0.4f })
        {
            var d = new Vector2(0, -h * k);
            v.Line(a.X, a.Y + d.Y, b.X, b.Y + d.Y, L, 5);
            v.Line(a.X, a.Y + d.Y, b.X, b.Y + d.Y, Vg.Col(246, 234, 216), 2.8f);
            v.Line(a.X, a.Y + d.Y - 0.8f, b.X, b.Y + d.Y - 0.8f, Vg.Col(255, 255, 255), 0.9f);
        }
    }

    public static void Dog(Vg v, Vector2 at, float k, float face, float step, float run, float joy, float t, bool bark = false)
    {
        var d = v.At(at, 0, k);
        d.Stretch *= new Vector2(face, 1);
        ScenePainter.Dog(d, step, run, false, joy, false, t);
        if (!bark)
            return;
        for (var i = 0; i < 3; i++)
            d.Line(31 + (i == 1 ? 2 : 0), -27 + (i * 6), 39 + (i == 1 ? 3 : 0), -31 + (i * 9), Vg.Col(255, 246, 200), 2.4f);
    }

    /// <summary>El zorrillo que alborota el rebaño: mira a la derecha, con el origen entre las patas.</summary>
    public static void Fox(Vg v, float step, bool scared, float t)
    {
        var fur = Vg.Col(240, 134, 66);
        var cream = Vg.Col(255, 242, 220);
        var sock = Vg.Col(92, 62, 66);
        v.Ellipse(0, 1, 22, 3.8f, Vg.Col(30, 24, 40, 70));
        var bob = -MathF.Abs(MathF.Sin(step)) * 3;
        foreach (var (x, ph) in new[] { (-10f, 0f), (-5f, 2.4f), (8f, MathF.PI), (12f, 5f) })
        {
            var leg = v.At(new Vector2(x, -9 + bob), MathF.Sin(step + ph) * 0.7f);
            Craft.Round(leg, -2.4f, -2, 2.4f, 10, 2, fur, L, 1.4f);
            Craft.Round(leg, -2.4f, 5, 2.4f, 10, 2, sock);
        }

        var b = v.At(new Vector2(0, bob), MathF.Sin(step * 2) * 0.04f);
        var tail = b.At(new Vector2(-14, -14), -0.2f + (MathF.Sin(t * 5) * 0.2f));
        tail.Fan(new Vector2(-10, -4), Craft.Soft(new(2, 2), new(-8, 4), new(-21, -1), new(-27, -11), new(-15, -11), new(-3, -5)), fur, L, 1.7f);
        tail.Fan(new Vector2(-22, -7), Craft.Soft(new(-17, -1), new(-27, -11), new(-16, -10.6f), new(-18, -6)), cream);
        b.Fan(new Vector2(-1, -14), Craft.Soft(new(-15, -11), new(-13, -20), new(0, -21), new(13, -20), new(14, -10), new(0, -6)), fur, L, 1.7f);
        b.Ellipse(1, -9.4f, 9, 2.8f, cream);
        for (var i = 0; i < 4; i++)
            b.Line(-9 + (i * 5), -19, -11 + (i * 5), -16, Vg.Darken(fur, 0.2f), 1.1f);
        var h = b.At(new Vector2(14, -22), scared ? -0.2f : 0.06f);
        foreach (var x in new[] { -5f, 4f })
        {
            h.Tri(x - 4, -5, x + 4, -6, x - 1, -16, fur, L, 1.5f);
            h.Tri(x - 1.8f, -6.4f, x + 1.8f, -6.8f, x - 0.8f, -12, sock);
        }

        h.Fan(Vector2.Zero, Craft.Soft(new(-9, 0), new(-6, -8), new(4, -8.6f), new(9, -1), new(17, 3), new(9, 7), new(-4, 7)), fur, L, 1.7f);
        h.Fan(new Vector2(5, 4), Craft.Soft(new(-5, 6), new(2, 1), new(10, 0.6f), new(16.4f, 3), new(9, 6.4f)), cream);
        h.Circle(16.6f, 2.6f, 1.9f, L);
        if (scared)
        {
            h.Circle(3, -2, 3, Craft.White, L, 1.2f);
            h.Circle(3.8f, -2, 1.2f, L);
        }
        else
        {
            h.Ellipse(3, -1.6f, 1.7f, 2.2f, L);
            h.Circle(3.6f, -2.4f, 0.7f, Craft.White);
            h.Line(0.4f, -5.4f, 5.4f, -4, L, 1.3f);
        }

        h.Curve(9, 5, 12, 6.4f, 15, 4.6f, L, 1.1f);
    }

    /// <summary>Bala de paja redonda, de lado, de unas 34 de alto y con el pie en el origen.</summary>
    public static void Bale(Vg v, int seed)
    {
        var straw = Vg.Col(240, 200, 104);
        v.Ellipse(0, 0, 22, 4, Vg.Col(40, 40, 20, 80));
        v.Ellipse(5, -16, 17, 16, Vg.Darken(straw, 0.16f), L, 1.8f);
        v.Rect(-4, -32, 5, 0, Vg.Darken(straw, 0.08f));
        v.Line(-4, -32, 5, -32, L, 1.8f);
        v.Line(-4, 0, 5, 0, L, 1.8f);
        foreach (var x in new[] { 8f, 14f })
            v.Arc(x - 9, -16, 16, 15.6f, -1.2f, 1.2f, Vg.Col(214, 92, 84), 2);
        v.Ellipse(-4, -16, 14, 16, straw, L, 1.8f);
        for (var i = 0; i < 4; i++)
            v.Arc(-4, -16, 11.4f - (i * 2.8f), 13 - (i * 3.2f), i, i + 4.7f, Vg.Darken(straw, 0.22f), 1.3f);
        v.Arc(-4, -16, 11.6f, 13.6f, 3.6f, 4.8f, Vg.Col(255, 244, 190), 1.8f);
        for (var i = 0; i < 7; i++)
        {
            var (s, c) = MathF.SinCos((i * 0.9f) + seed);
            v.Line(-4 + (c * 13), -16 + (s * 15), -4 + (c * 17), -16 + (s * 19), Vg.Col(252, 220, 130), 1.4f);
        }
    }
}
