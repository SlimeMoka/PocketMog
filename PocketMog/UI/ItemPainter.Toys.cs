using System;
using System.Numerics;
using static PocketMog.UI.Craft;
using static PocketMog.UI.GardenPainter;

namespace PocketMog.UI;

/// <summary>Los juguetes. Caben en un cuadro de -16 a 16 centrado en (0,0).</summary>
public static partial class ItemPainter
{
    public static void Toy(Vg v, string id, float time)
    {
        if (Pet.FindCatalog.Parse(id) is { } found)
        {
            FoundToy(v, found, time);
            return;
        }

        switch (id)
        {
            case "toy_ball":
                Ball(v, 13.4f, time * 0.6f);
                break;

            case "toy_top":
            {
                var spin = v.At(new Vector2(0, 14), MathF.Sin(time * 5) * 0.09f);
                v.Ellipse(0, 14.6f, 7, 1.6f, Vg.Col(40, 24, 36, 60));
                var body = Vg.Col(92, 168, 240);
                spin.Line(0, 0, 0, -4, L, 3.4f);
                spin.Line(0, 0, 0, -4, Vg.Col(210, 216, 228), 1.8f);
                Skin(spin, body, 1.6f, new(-13, -16), new(-9.6f, -10.4f), new(-4, -5.4f), new(0, -2.6f), new(4, -5.4f), new(9.6f, -10.4f), new(13, -16), new(6, -14), new(-6, -14));

                // Rayas en espiral que corren al girar.
                for (var i = 0; i < 5; i++)
                {
                    var f = ((i * 0.2f) + (time * 0.7f)) % 1;
                    var x = -11 + (f * 22);
                    spin.Curve(x, -14.6f + (MathF.Abs(x) * 0.02f), x * 0.7f, -9, x * 0.1f, -4, i % 2 == 0 ? Vg.Col(255, 220, 92) : White, 1.6f);
                }

                spin.Ellipse(0, -16, 13.2f, 4, Vg.Col(255, 206, 80), L, 1.6f);
                spin.Ellipse(0, -16.6f, 9.6f, 2.6f, Vg.Col(255, 122, 120), L, 0.9f);
                spin.Ellipse(0, -17, 5.6f, 1.5f, Vg.Col(255, 240, 190), L, 0.8f);
                spin.Rect(-1.2f, -25, 1.2f, -17, Oak, L, 1.2f);
                Berry(spin, 0, -26.6f, 3, Red);
                spin.Curve(-10.6f, -15.4f, -8, -10.6f, -4.4f, -7, Vg.Col(222, 242, 255), 1.4f);
                foreach (var s in new[] { -1, 1 })
                    v.Arc(s * 12, 11, 3, 1.6f, s > 0 ? -1 : 2.1f, s > 0 ? 1 : 4.1f, Vg.Col(170, 150, 170, 170), 1);
                break;
            }

            case "toy_yarn":
            {
                var wool = Vg.Col(206, 130, 232);
                v.Ellipse(0, 13.6f, 11, 2, Vg.Col(40, 24, 36, 50));

                // Agujas clavadas por detrás.
                foreach (var (x, c) in new[] { (-1, Vg.Col(120, 200, 226)), (1, Vg.Col(255, 170, 120)) })
                {
                    v.Line(x * -7, 9, x * 11, -13, L, 2.8f);
                    v.Line(x * -7, 9, x * 11, -13, c, 1.5f);
                    v.Circle(x * 11.4f, -13.6f, 2.1f, c, L, 1);
                }

                v.Curve(8, 10, 13, 16, 15.6f, 10, L, 3);
                v.Curve(8, 10, 13, 16, 15.6f, 10, wool, 1.6f);
                v.Circle(0, 2, 11.8f, wool, L, 1.5f);
                foreach (var (turn, from, to) in new[] { (0.9f, -9, 9), (-0.7f, -4, 9), (0.15f, -9, 1) })
                {
                    var w = v.At(new Vector2(0, 2), turn);
                    for (var i = from; i <= to; i++)
                    {
                        var y = i * 1.2f;
                        var h = MathF.Sqrt(MathF.Max(0, 128 - (y * y)));
                        var sag = MathF.Min(2.6f, h * h * 0.8f / ((2 * MathF.Abs(y)) + 3));
                        w.Stroke(-h, y, 0, y + (sag * 2), h, y, Vg.Mix(Vg.Darken(wool, 0.4f), Vg.Col(70, 40, 110), 0.2f), 1.5f, 0.5f);
                        w.Stroke(-h, y - 0.25f, 0, y + (sag * 2) - 0.3f, h, y - 0.25f, i % 3 == 0 ? Vg.Lighten(wool, 0.24f) : wool, 1.02f, 0.5f);

                        // La hebra está torcida.
                        for (var k = -3; k <= 3 && h > 5; k++)
                        {
                            var u = (k + (i % 2 * 0.5f)) / 4f;
                            var yy = y + (sag * (1 - (u * u)));
                            w.Line((u * h) - 0.4f, yy + 0.35f, (u * h) + 0.4f, yy - 0.35f, Vg.WithAlpha(Vg.Lighten(wool, 0.65f), 0.8f), 0.34f);
                        }
                    }
                }

                v.Soft(-4, -3, 7, 6, White, 0.34f);
                v.Soft(5, 8, 7, 6, Vg.Col(70, 30, 110), 0.34f);
                v.Circle(0, 2, 11.8f, 0, L, 1.4f);
                break;
            }

            case "toy_bubbles":
            {
                var soap = Vg.Col(112, 206, 190);
                v.Ellipse(-3, 14.6f, 7.4f, 1.6f, Vg.Col(40, 24, 36, 50));
                BubbleWand(v.At(new Vector2(-1, -2), 0.5f));
                Skin(v, soap, 1.5f, new(-9.4f, 0), new(3.4f, 0), new(4.4f, 5), new(3.6f, 13), new(-3, 14.4f), new(-9.6f, 13), new(-10.4f, 5));
                Block(v, -8, -3, 2, 0.8f, 1, Vg.Col(255, 206, 90), 1.3f);
                Round(v, -8, 4, 2, 11, 1.4f, White, L, 1);
                v.Circle(-4.4f, 7.6f, 2, Vg.Col(170, 226, 250), Vg.Col(92, 160, 210), 0.8f);
                v.Circle(-0.8f, 6, 1.2f, Vg.Col(255, 200, 226), Vg.Col(206, 120, 170), 0.7f);
                v.Line(-8.8f, 3, -8.8f, 10, Vg.Col(222, 255, 248), 1.2f);
                for (var i = 0; i < 4; i++)
                {
                    var f = ((time * 0.35f) + (i * 0.25f)) % 1;
                    Bubble(v, 8 + (MathF.Sin((time * 1.4f) + (i * 2)) * 3) + (i % 2 * 2), -6 - (f * 9), (1.4f + (i % 3 * 0.8f)) * MathF.Min(1, f * 5), 1 - (f * f));
                }

                break;
            }

            case "toy_plush":
            {
                // Peluche de chocobo con sus costuras.
                var down = Vg.Col(255, 218, 92);
                var deep = Vg.Darken(down, 0.3f);
                v.Ellipse(0, 15, 10, 1.6f, Vg.Col(40, 24, 36, 50));
                for (var i = 0; i < 3; i++)
                    MogPainter.Feather(v, new Vector2(-7, 6), new Vector2(-14.6f + (i * 1.6f), 1.6f - (i * 3)), 2.2f, i == 1 ? Vg.Lighten(down, 0.3f) : down, L, 1);
                foreach (var s in new[] { -1, 1 })
                    Skin(v, Vg.Col(255, 158, 66), 1.2f, new((s * 4.6f) - 3, 15), new((s * 4.6f) - 2, 12.4f), new((s * 4.6f) + 2, 12.4f), new((s * 4.6f) + 3.4f, 15), new(s * 4.6f, 15.6f));
                Skin(v, down, 1.6f, new(-9.4f, 6), new(-7, 0), new(0, -2.4f), new(7, 0), new(9.4f, 6), new(7.4f, 12), new(0, 14), new(-7.4f, 12));
                v.Ellipse(1, 7.6f, 5.4f, 5, Vg.Lighten(down, 0.55f));
                Stitch(v, new Vector2(1, 3.4f), new Vector2(1, 12), deep, 2);
                Skin(v, Vg.Lighten(down, 0.1f), 1.2f, new(-8.6f, 3), new(-4.6f, 2), new(-3.6f, 6), new(-6.4f, 10), new(-9.6f, 8));
                foreach (var (x, y) in new[] { (-2.4f, -16f), (0.8f, -17f), (-5f, -14f) })
                    MogPainter.Feather(v, new Vector2(-0.6f, -11), new Vector2(x, y), 1.5f, down, L, 1);
                v.Circle(0, -6.4f, 7.4f, Vg.Darken(down, 0.12f), L, 1.6f);
                v.Circle(-0.3f, -6.8f, 6.5f, down);
                Skin(v, Vg.Col(255, 150, 62), 1.3f, new(2.4f, -6.6f), new(7, -8), new(12.6f, -5), new(7.6f, -3), new(3, -3.4f));
                v.Curve(3.4f, -5, 7.4f, -4.8f, 11.4f, -5, Vg.Darken(Vg.Col(255, 150, 62), 0.36f), 0.9f);

                // Un ojo de botón y otro bordado.
                v.Circle(1.2f, -9, 1.8f, Vg.Col(70, 50, 60), L, 0.8f);
                v.Circle(0.8f, -9.5f, 0.6f, White);
                v.Ellipse(-1.6f, -4.6f, 1.6f, 0.9f, Vg.Col(255, 160, 140));
                v.Line(-5.4f, -9.4f, -2.4f, -9.4f, L, 1.2f);
                v.Line(-5, -10.6f, -4.6f, -8.4f, L, 0.8f);
                v.Line(-3.2f, -10.6f, -3, -8.4f, L, 0.8f);
                MogPainter.Ribbon(v, -1, 0.4f, 0.62f, Vg.Col(94, 168, 240), L);
                break;
            }

            case "toy_drum":
            {
                Drum(v);
                var hit = MathF.Abs(MathF.Sin(time * 5));
                var hit2 = MathF.Abs(MathF.Cos(time * 5));
                Drumstick(v, new Vector2(14.4f, -13.4f), new Vector2(3.6f, -4.4f - (hit * 3)));
                Drumstick(v, new Vector2(-14.4f, -13.4f), new Vector2(-3.6f, -4.4f - (hit2 * 3)));
                break;
            }

            case "toy_kite":
                Kite(v.At(new Vector2(0, -3), MathF.Sin(time * 1.6f) * 0.08f), time);
                break;

            case "toy_balloon":
            {
                var bob = MathF.Sin(time * 2) * 1.2f;
                v.Curve(0, 7 + bob, 3.4f, 11, -0.6f, 16, L, 1.2f);
                MogBalloon(v.At(new Vector2(0, -3 + bob), MathF.Sin(time * 1.4f) * 0.05f));
                break;
            }

            case "toy_wand":
                PomWand(v.At(new Vector2(-9, 14), 0.56f), 25, time);
                break;

            case "toy_rocket":
                Rocket(v.At(Vector2.Zero, 0.3f, 0.92f), time);
                break;

            case "toy_duck":
                v.Ellipse(0, 11.4f, 15.6f, 3.2f, Vg.Col(150, 214, 246, 150));
                v.Arc(0, 11.4f, 15, 2.9f, 0.3f, 2.8f, Vg.Col(236, 250, 255, 220), 1.1f);
                Duck(v, MathF.Sin(time * 2) * 0.05f);
                break;
        }
    }

    internal static void Drum(Vg v)
    {
        var side = Vg.Col(232, 76, 84);
        v.Ellipse(0, 14.4f, 12.4f, 2, Vg.Col(40, 24, 36, 50));
        Skin(v, side, 1.6f, new(-12, -2), new(0, 0), new(12, -2), new(12, 10), new(0, 13.8f), new(-12, 10));
        for (var i = 0; i < 5; i++)
        {
            var (a, b) = (-10.6f + (i * 5.3f), -8 + (i * 5.3f));
            v.Line(a, 1.6f, MathF.Min(11, b), 10.8f, Cream, 1.3f);
            if (i < 4)
                v.Line(b, 10.8f, a + 5.3f, 1.6f, Cream, 1.3f);
        }

        SoftStar(v, 0, 6.4f, 4.2f, Gold, L, 1.1f);
        v.Curve(-12, 9.4f, 0, 14.4f, 12, 9.4f, L, 4.4f);
        v.Curve(-12, 9.4f, 0, 14.4f, 12, 9.4f, Gold, 2.4f);
        v.Ellipse(0, -1.4f, 12.6f, 4.4f, Gold, L, 1.6f);
        v.Ellipse(0, -2.6f, 11.4f, 3.7f, Cream, L, 1.1f);
        v.Arc(0, -2.6f, 8.4f, 2.4f, 3.4f, 4.8f, White, 1.2f);
    }

    /// <summary>Patito de goma con antena de moogle.</summary>
    internal static void Duck(Vg v, float turn)
    {
        var rubber = Vg.Col(255, 220, 74);
        var sway = v.At(new Vector2(0, 8), turn);
        Skin(sway, rubber, 1.6f, new(-13.4f, -6), new(-9.4f, -4.4f), new(-3, -6.4f), new(6, -5), new(11, -1.4f), new(9.6f, 3.4f), new(0, 5), new(-9.6f, 3), new(-12.6f, -1));
        Skin(sway, Vg.Lighten(rubber, 0.16f), 1.2f, new(-7.4f, -2.4f), new(-2, -4), new(2.6f, -2), new(0, 1.4f), new(-5, 1.4f));
        sway.Curve(-5, 0, -2, 0.8f, 1, -0.8f, Vg.Darken(rubber, 0.2f), 1);
        sway.Circle(5, -12, 7.6f, Vg.Darken(rubber, 0.12f), L, 1.6f);
        sway.Circle(4.7f, -12.4f, 6.7f, rubber);
        Skin(sway, Vg.Col(255, 144, 58), 1.3f, new(9.4f, -12), new(13, -13.4f), new(16, -11.4f), new(13.4f, -9.4f), new(9.8f, -9.6f));
        sway.Curve(10.4f, -11, 13, -10.6f, 15, -11.4f, Vg.Col(196, 92, 36), 0.9f);
        sway.Ellipse(6.6f, -13.6f, 1.4f, 2, L);
        sway.Circle(6.2f, -14.4f, 0.6f, White);
        sway.Ellipse(4.4f, -10, 1.7f, 1, Vg.Col(255, 170, 130));
        sway.Curve(-0.4f, -13, 0.4f, -16.6f, 3.4f, -18, Vg.Col(255, 250, 206), 1.5f);

        // Antenita con pompón, como un moogle.
        sway.Curve(4.6f, -19, 4.4f, -21, 5.4f, -22, L, 1.4f);
        Berry(sway, 6, -23.4f, 2.4f, Red);
    }

    /// <summary>Pelota de playa: seis gajos de colores que giran con <paramref name="turn"/>.</summary>
    internal static void Ball(Vg v, float r, float turn)
    {
        var b = v.At(Vector2.Zero, 0.42f);
        b.Circle(0, 0, r, White, L, 1.7f);
        const int rows = 13;
        const int cols = 6;
        Span<Vector2> p = stackalloc Vector2[rows * cols];
        Span<uint> cs = stackalloc uint[rows * cols];
        for (var i = 0; i < 6; i++)
        {
            var lon0 = Wrap(turn + (i * MathF.Tau / 6));
            var a = MathF.Max(-MathF.PI / 2, lon0);
            var c = MathF.Min(MathF.PI / 2, lon0 + (MathF.Tau / 6));
            if (a >= c)
                continue;
            var col = i switch { 0 => Vg.Col(248, 84, 92), 2 => Vg.Col(76, 162, 244), 4 => Vg.Col(255, 206, 70), _ => Vg.Col(255, 252, 244) };
            for (var k = 0; k < rows; k++)
            {
                var (s, q) = MathF.SinCos(-1.5f + (k * 3f / (rows - 1)));
                for (var j = 0; j < cols; j++)
                {
                    var lon = a + ((c - a) * j / (cols - 1));
                    var (nx, ny) = (MathF.Sin(lon) * q, s);
                    p[(k * cols) + j] = new Vector2(nx, ny) * (r - 0.5f);

                    // La luz viene de arriba a la izquierda (la pelota está girada).
                    var lit = (nx * -0.72f) + (ny * -0.42f) + (MathF.Cos(lon) * q * 0.55f);
                    cs[(k * cols) + j] = lit > 0.5f ? Vg.Lighten(col, (lit - 0.5f) * 0.7f) : Vg.Mix(col, Vg.Mix(Vg.Darken(col, 0.45f), Vg.Col(70, 40, 110), 0.2f), MathF.Min(1, (0.5f - lit) * 0.8f));
                }
            }

            b.Sheet(cols, rows, p, cs);
            for (var side = 0; side < 2; side++)
            {
                if (side == 0 ? a > lon0 : c < lon0 + (MathF.Tau / 6))
                    continue;
                Span<Vector2> seam = stackalloc Vector2[rows];
                for (var k = 0; k < rows; k++)
                    seam[k] = p[(k * cols) + (side * (cols - 1))];
                b.Outline(seam, Vg.WithAlpha(L, 0.62f), 0.55f, false);
            }
        }

        b.Circle(0, 0, r, 0, L, 1.5f);
        b.Circle(0, -r * 0.94f, r * 0.16f, Cream, L, 0.9f);
        Shine(v, -r * 0.72f, -r * 0.1f, -r * 0.66f, -r * 0.56f, -r * 0.2f, -r * 0.72f, r * 0.13f, 0.9f);
        v.Stroke(r * 0.86f, r * 0.2f, r * 0.7f, r * 0.74f, r * 0.14f, r * 0.88f, Vg.Col(255, 255, 255, 120), r * 0.07f, 0);
    }

    private static float Wrap(float a)
    {
        a = ((a % MathF.Tau) + MathF.Tau) % MathF.Tau;
        return a > MathF.PI ? a - MathF.Tau : a;
    }

    internal static void Bubble(Vg v, float x, float y, float r, float alpha)
    {
        if (r < 0.3f)
            return;
        v.Circle(x, y, r, Vg.Col(206, 236, 255, (int)(60 * alpha)), Vg.Col(120, 184, 236, (int)(220 * alpha)), MathF.Min(0.9f, r * 0.24f));
        v.Arc(x, y, r * 0.78f, r * 0.78f, 0.1f, 1.5f, Vg.Col(255, 170, 226, (int)(200 * alpha)), r * 0.2f);
        v.Arc(x, y, r * 0.78f, r * 0.78f, 1.5f, 2.6f, Vg.Col(255, 236, 150, (int)(170 * alpha)), r * 0.18f);
        v.Arc(x, y, r * 0.78f, r * 0.78f, 2.6f, 3.6f, Vg.Col(150, 250, 210, (int)(150 * alpha)), r * 0.16f);
        v.Stroke(x - (r * 0.62f), y - (r * 0.1f), x - (r * 0.5f), y - (r * 0.56f), x - (r * 0.06f), y - (r * 0.66f), Vg.Col(255, 255, 255, (int)(240 * alpha)), r * 0.2f, 0.2f);
        v.Circle(x + (r * 0.4f), y + (r * 0.36f), r * 0.1f, Vg.Col(255, 255, 255, (int)(220 * alpha)));
    }

    /// <summary>Aro de hacer pompas; se sujeta por el origen y apunta hacia arriba.</summary>
    internal static void BubbleWand(Vg v)
    {
        var col = Vg.Col(255, 130, 170);
        v.Line(0, 3, 0, -10, L, 3);
        v.Line(0, 3, 0, -10, col, 1.6f);
        v.Circle(0, -14, 4.2f, Vg.Col(196, 236, 255, 120), L, 3);
        v.Circle(0, -14, 4.2f, 0, col, 1.5f);
        v.Arc(0, -14, 2.4f, 2.4f, 3.4f, 4.8f, White, 0.9f);
    }

    /// <summary>Baqueta de tambor desde la mano hasta la punta.</summary>
    internal static void Drumstick(Vg v, Vector2 hand, Vector2 tip)
    {
        v.Line(hand.X, hand.Y, tip.X, tip.Y, L, 3);
        v.Line(hand.X, hand.Y, tip.X, tip.Y, Oak, 1.6f);
        v.Circle(tip.X, tip.Y, 1.9f, Cream, L, 1.1f);
    }

    /// <summary>Cometa con cara de moogle y cola de lacitos (la punta de abajo queda en (0,12)).</summary>
    internal static void Kite(Vg v, float time)
    {
        Vector2 Tail(float k) => new((MathF.Sin((time * 3) + (k * 5)) * 2.6f * k) + (k * 3), 12 + (k * 8));
        for (var i = 0; i < 6; i++)
        {
            var (a, b) = (Tail(i / 6f), Tail((i + 1) / 6f));
            v.Line(a.X, a.Y, b.X, b.Y, L, 1.2f);
        }

        for (var i = 1; i <= 2; i++)
        {
            var p = Tail((i * 0.46f) + 0.04f);
            MogPainter.Ribbon(v.At(p, MathF.Sin((time * 3) + i) * 0.3f), 0, 0, 0.42f, i == 1 ? Vg.Col(255, 210, 90) : Vg.Col(255, 130, 160), L, false);
        }

        var (blue, sky) = (Vg.Col(76, 142, 236), Vg.Col(146, 206, 255));
        v.Soft(1, 2, 12, 12, Vg.Col(40, 60, 120), 0.16f);
        foreach (var (a, b, c) in new[] { (new Vector2(0, -12.6f), new Vector2(11.6f, -1), blue), (new Vector2(0, -12.6f), new Vector2(-11.6f, -1), sky), (new Vector2(0, 12.4f), new Vector2(-11.6f, -1), blue), (new Vector2(0, 12.4f), new Vector2(11.6f, -1), sky) })
        {
            // Cada paño se comba un poco hacia dentro y tiene su franja.
            var mid = (a + b) * 0.47f;
            v.Fan(new Vector2(b.X * 0.3f, a.Y * 0.3f), new Vector2[] { new(0, -1), a, Vector2.Lerp(a, mid, 0.6f), mid, Vector2.Lerp(b, mid, 0.6f), b }, c, L, 1.1f);
            v.Veil(Vector2.Lerp(new(0, -1), a, 0.62f), Vector2.Lerp(new(0, -1), a, 0.78f), Vector2.Lerp(new(0, -1), b, 0.78f), Vector2.Lerp(new(0, -1), b, 0.62f), Vg.Col(255, 255, 255, 170), Vg.Col(255, 255, 255, 170), Vg.Col(255, 255, 255, 90), Vg.Col(255, 255, 255, 90));
            v.Stroke(a.X * 0.96f, a.Y * 0.95f, mid.X * 0.95f, mid.Y * 0.95f, b.X * 0.95f, b.Y * 0.95f, Vg.Col(255, 255, 255, 120), 0.5f, 0);
        }

        v.Line(0, -12.4f, 0, 12.2f, L, 1.7f);
        v.Line(0, -12.2f, 0, 12, Oak, 0.8f);
        v.Line(-11.4f, -1, 11.4f, -1, L, 1.7f);
        v.Line(-11.2f, -1, 11.2f, -1, Oak, 0.8f);
        foreach (var (x, y) in new[] { (11.4f, -1f), (-11.4f, -1f), (0f, 12.2f) })
            v.Circle(x, y, 1.1f, Gold, L, 0.6f);
        MogFace(v.At(new Vector2(0, -0.6f)), 0.62f, Red, true);
    }

    /// <summary>Globo con cara de moogle; el nudo queda en (0,10).</summary>
    internal static void MogBalloon(Vg v)
    {
        var fur = Vg.Col(255, 250, 244);
        foreach (var s in new[] { -1, 1 })
            Skin(v, fur, 1.4f, new(s * 9.4f, -4), new(s * 11, -11), new(s * 7, -12.4f), new(s * 3, -7));
        v.Tri(-2, 10.6f, 2, 10.6f, 0, 7.6f, Vg.Col(255, 170, 190), L, 1.1f);
        Skin(v, fur, 1.6f, new(-11, -1.6f), new(-7.6f, -8.6f), new(0, -11), new(7.6f, -8.6f), new(11, -1.6f), new(7, 5), new(0, 8.4f), new(-7, 5));
        v.Curve(-9, -2, -7.4f, -7, -3, -8.8f, White, 2);
        v.Curve(0, -11, 0.4f, -12, 1.4f, -12.8f, L, 1.5f);
        Berry(v, 1.8f, -14, 2.8f, Red);
        foreach (var s in new[] { -1, 1 })
        {
            v.Arc(s * 3.8f, -2, 1.7f, 1.5f, MathF.PI + 0.3f, MathF.Tau - 0.3f, L, 1.4f);
            v.Ellipse(s * 6.6f, 0.8f, 1.6f, 1, Vg.Col(255, 170, 186));
        }

        v.Ellipse(0, 0.2f, 1.8f, 1.3f, Red, L, 0.7f);
        v.Arc(0, 1.8f, 1.7f, 1.4f, 0.3f, 2.84f, L, 1.1f);
    }

    /// <summary>Varita de pompón: se sujeta por el origen y sube <paramref name="len"/> unidades.</summary>
    internal static void PomWand(Vg v, float len, float time)
    {
        v.Line(0, 2, 0, -len + 6, L, 3.6f);
        v.Line(0, 2, 0, -len + 6, Vg.Col(178, 130, 240), 2.1f);
        for (var i = 0; i < 4; i++)
            v.Line(-1, -(i * (len - 8) / 4), 1, -(i * (len - 8) / 4) - 1.8f, Vg.Col(255, 226, 120), 1);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(0, -len + 8, s * 4, -len + 10, (s * 5) + MathF.Sin(time * 3), -len + 15, L, 2.6f);
            v.Curve(0, -len + 8, s * 4, -len + 10, (s * 5) + MathF.Sin(time * 3), -len + 15, Vg.Col(255, 214, 96), 1.3f);
        }

        MogPainter.Ribbon(v, 0, -len + 7.4f, 0.6f, Vg.Col(255, 214, 96), L, false);
        var red = Vg.Col(240, 72, 96);
        v.Circle(0, -len, 6.9f, Vg.Mix(L, Vg.Darken(red, 0.6f), 0.4f));
        v.Circle(0, -len, 5.4f, red);
        for (var i = 0; i < 80; i++)
        {
            var (s, c) = MathF.SinCos((i * 2.39996f) + (time * 0.1f));
            var q = MathF.Sqrt(1 - ((i + 0.5f) / 80));
            var (x, y) = (c * 6 * q, s * 6 * q);
            var lit = Math.Clamp(0.5f - ((x + (y * 1.3f)) / 15), 0, 1);
            v.Stroke(x * 0.6f, -len + (y * 0.6f), x, -len + y - 0.6f, x * 1.16f, -len + (y * 1.16f), Vg.Mix(Vg.Darken(red, 0.34f), Vg.Lighten(red, 0.5f), lit), 1.5f, 0.3f);
        }

        v.Soft(-2, -len - 2.4f, 2.8f, 2.4f, Vg.Col(255, 226, 232), 0.75f);
        for (var i = 0; i < 3; i++)
        {
            var a = (time * 2) + (i * 2.1f);
            Glint(v, MathF.Cos(a) * 11, -len + (MathF.Sin(a) * 8.6f), 1.8f + (Twinkle(time, i * 2) * 1.2f), Vg.Col(255, 246, 160));
        }
    }

    /// <summary>Cohete de juguete con un moogle en la ventanilla y su llama.</summary>
    internal static void Rocket(Vg v, float time)
    {
        var shell = Vg.Col(246, 248, 255);
        Flame(v.At(new Vector2(0, 9), MathF.PI), 0, 0, 6, 8.6f + MathF.Sin(time * 14), time);
        foreach (var s in new[] { -1, 1 })
            Skin(v, Red, 1.3f, new(s * 5, 1), new(s * 9.4f, 5), new(s * 10.4f, 11.6f), new(s * 7, 9.8f), new(s * 4.4f, 9));
        Skin(v, shell, 1.6f, new(0, -16.4f), new(4.6f, -10.6f), new(7, -3), new(6, 6), new(4, 9.6f), new(-4, 9.6f), new(-6, 6), new(-7, -3), new(-4.6f, -10.6f));
        Skin(v, Red, 1.3f, new(0, -16.8f), new(3.4f, -12.8f), new(5, -9.4f), new(0, -8.4f), new(-5, -9.4f), new(-3.4f, -12.8f));
        v.Curve(-2.6f, -10.8f, -2, -13, -0.6f, -14.8f, Vg.Col(255, 200, 200), 1.1f);
        v.Poly(new Vector2[] { new(-6, 5), new(6, 5), new(5.2f, 7.8f), new(-5.2f, 7.8f) }, Vg.Col(255, 208, 84), L, 0.9f);
        v.Circle(0, -1.6f, 4.8f, Gold, L, 1.2f);
        v.Circle(0, -1.6f, 3.6f, Vg.Col(150, 214, 250), L, 0.9f);
        MogFace(v.At(new Vector2(0, -0.8f)), 0.28f, Red, true);
        v.Line(-5.4f, -4, -5, 3.4f, Vg.Col(214, 222, 240), 1.2f);
        v.Rect(-3.4f, 9.4f, 3.4f, 11, Vg.Col(120, 126, 146), L, 1.1f);
        Skin(v, Vg.Darken(Red, 0.1f), 1.1f, new(-1.2f, 5), new(0, 3.6f), new(1.2f, 5), new(1.4f, 11), new(-1.4f, 11));
    }
}
