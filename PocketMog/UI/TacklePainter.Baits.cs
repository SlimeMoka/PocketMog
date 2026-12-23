using System;
using System.Numerics;
using V2 = System.Numerics.Vector2;

namespace PocketMog.UI;

/// <summary>Los cebos, uno a uno.</summary>
internal static partial class TacklePainter
{
    private static readonly uint Snow = Vg.Col(255, 255, 255);
    private static readonly uint Edge = Vg.Col(74, 44, 48);

    private static V2[] S(params ReadOnlySpan<float> xy)
    {
        var o = new V2[xy.Length / 2];
        for (var i = 0; i < o.Length; i++)
            o[i] = new V2(xy[i * 2], xy[(i * 2) + 1]);
        return Craft.Soft(o);
    }

    /// <summary>Ojito brillante de los bichos del bote.</summary>
    private static void Peep(Vg v, float x, float y, float r, uint iris)
    {
        v.Ellipse(x, y, r, r * 1.16f, Snow, Edge, 0.9f);
        v.Circle(x + (r * 0.14f), y + (r * 0.12f), r * 0.72f, iris);
        v.Circle(x + (r * 0.14f), y + (r * 0.12f), r * 0.42f, Edge);
        v.Circle(x - (r * 0.24f), y - (r * 0.4f), r * 0.3f, Snow);
    }

    /// <summary>Icono de un cebo, dentro de ±22 unidades.</summary>
    public static void Bait(Vg v, string id, float t)
    {
        switch (id)
        {
            case "worm":
                Worm(v, t);
                break;
            case "dough":
                Dough(v);
                break;
            case "shrimp":
                Shrimp(v, t);
                break;
            case "glowfly":
                Glowfly(v, t);
                break;
            case "amber":
                AmberDrop(v, t);
                break;
            case "feather":
                FireFeather(v, t);
                break;
            case "comet":
                CometBit(v, t);
                break;
            default:
                Hook(v, 0, 0, 1);
                break;
        }
    }

    private static void Worm(Vg v, float t)
    {
        var w = MathF.Sin(t * 3) * 1.6f;
        var skin = Vg.Col(244, 146, 152);
        v.Fan(new V2(0, 15), S(-19, 16, -12, 12, 0, 11.4f, 12, 12.4f, 19, 16.4f, 10, 20, -10, 20), Vg.Col(128, 84, 60), Edge, 1.4f);
        foreach (var (x, y, r) in stackalloc[] { (-13f, 15.4f, 1.3f), (3f, 14.4f, 1f), (12f, 17f, 1.4f), (-4f, 18f, 1.1f) })
            v.Circle(x, y, r, Vg.Col(176, 124, 90));

        // Los anillos, de la cola a la cabeza.
        const int n = 15;
        Span<V2> at = stackalloc V2[n];
        for (var i = 0; i < n; i++)
        {
            var f = i / (n - 1f);
            at[i] = new V2(-15 + (f * 26), 6 - (MathF.Sin((f * 5.6f) + 0.2f) * 8.4f) - (f * 4) + (w * f));
        }

        for (var i = 0; i < n; i++)
            v.Circle(at[i].X, at[i].Y, 2.8f + (MathF.Min(i, 5) * 0.42f) + 1.2f, Edge);
        for (var i = 0; i < n; i++)
        {
            var r = 2.8f + (MathF.Min(i, 5) * 0.42f);
            var c = i is 7 or 8 or 9 ? Vg.Col(250, 184, 176) : skin;
            v.Circle(at[i].X, at[i].Y, r, c);
            v.Soft(at[i].X + 0.6f, at[i].Y + (r * 0.5f), r * 0.8f, r * 0.44f, Vg.Col(190, 80, 104), 0.5f);
            v.Soft(at[i].X - 0.4f, at[i].Y - (r * 0.46f), r * 0.6f, r * 0.34f, Snow, 0.75f);
            if (i > 0)
            {
                var d = V2.Normalize(at[i] - at[i - 1]);
                var side = new V2(-d.Y, d.X) * r * 0.8f;
                var m = (at[i] + at[i - 1]) / 2;
                v.Stroke(m.X - side.X, m.Y - side.Y, m.X + (d.X * 0.8f), m.Y + (d.Y * 0.8f), m.X + side.X, m.Y + side.Y, Vg.Col(196, 88, 108, 180), 0.8f);
            }
        }

        var h = at[n - 1] + new V2(1.4f, -1);
        v.Circle(h.X, h.Y, 6.4f, skin, Edge, 1.4f);
        v.Soft(h.X - 1.6f, h.Y - 3, 3.4f, 2, Snow, 0.85f);
        v.Soft(h.X + 1, h.Y + 3.6f, 4, 2, Vg.Col(190, 80, 104), 0.4f);
        Peep(v, h.X - 1.4f, h.Y - 0.8f, 2, Vg.Col(110, 72, 60));
        Peep(v, h.X + 3.2f, h.Y - 0.8f, 2, Vg.Col(110, 72, 60));
        v.Stroke(h.X - 0.4f, h.Y + 2.6f, h.X + 1, h.Y + 4.2f, h.X + 2.6f, h.Y + 2.6f, Edge, 0.9f, 0.5f);
        v.Ellipse(h.X - 3.8f, h.Y + 2, 1.2f, 0.8f, Vg.Col(255, 104, 124, 170));
    }

    private static void Dough(Vg v)
    {
        var crust = Vg.Col(246, 212, 150);
        v.Soft(0, 16, 18, 4, Vg.Col(110, 70, 50), 0.4f);
        foreach (var (x, y, r) in stackalloc[] { (-14f, 13f, 4.6f), (14f, 14f, 3.8f) })
        {
            v.Fan(new V2(x, y), S(x - r, y, x - (r * 0.5f), y - (r * 0.8f), x + (r * 0.5f), y - (r * 0.74f), x + r, y + (r * 0.2f), x, y + (r * 0.8f)), crust, Edge, 1.3f);
            v.Soft(x - 1, y - 1.4f, r * 0.5f, r * 0.34f, Snow, 0.8f);
            v.Ellipse(x + 0.8f, y + 0.4f, 0.8f, 1.1f, Vg.Col(176, 110, 56));
        }

        v.Fan(new V2(0, 1), S(-15, 3, -13.4f, -6, -6, -12.4f, 3, -12.8f, 11, -8.4f, 14.8f, 1, 12.4f, 10, 4, 14.4f, -6, 14, -13, 10), crust, Edge, 1.7f);
        v.Soft(5, 8, 10, 6, Vg.Col(196, 126, 66), 0.6f);
        v.Soft(-5, -6, 8, 5, Vg.Col(255, 248, 222), 0.95f);
        v.Stroke(13, 2, 11, 9, 4, 12.6f, Vg.Col(255, 232, 180), 1.2f);

        // Huellas de los dedos y pliegues de la masa.
        v.Stroke(-10, 4, -5, 8, 1, 6, Vg.Col(204, 146, 86), 1.2f);
        v.Stroke(2, -9, 7, -6, 8, -1, Vg.Col(214, 158, 98), 1.1f);
        v.Stroke(-11.4f, -2, -9, 0, -6, -1, Vg.Col(214, 158, 98), 1);
        foreach (var (x, y, a) in stackalloc[] { (-6f, -3f, 0.4f), (3f, -5f, -0.5f), (8f, 3f, 0.9f), (-2f, 3.4f, -0.2f), (-9f, 7f, 0.7f), (3f, 10f, 1.4f), (-1f, -9.4f, 1.1f), (10f, -4f, 0.2f) })
        {
            var s = v.At(new V2(x, y), a);
            s.Ellipse(0, 0, 1.7f, 2.7f, Vg.Col(188, 122, 62), Vg.Col(120, 72, 42), 0.8f);
            s.Ellipse(-0.5f, -0.8f, 0.5f, 1, Vg.Col(250, 212, 156));
        }

        foreach (var (x, y) in stackalloc[] { (-7f, 1f), (6f, -1f), (0f, 7f), (10f, 7f), (-4f, 11f), (-11f, 3f) })
            v.Circle(x, y, 0.6f, Vg.Col(116, 150, 70));
    }

    private static void Shrimp(Vg v, float t)
    {
        var shell = Vg.Col(252, 152, 112);
        var dark = Vg.Col(212, 92, 76);
        var wave = MathF.Sin(t * 2) * 1.4f;

        // Antenas y patitas por detrás.
        v.Stroke(12, -7, 21, -12 + wave, 17, -21 + wave, dark, 1.3f, 0.3f);
        v.Stroke(13, -6, 24, -8, 22, -16 - wave, dark, 1.3f, 0.3f);
        for (var i = 0; i < 5; i++)
            v.Stroke(-4 + (i * 3.4f), 0, -5 + (i * 3.4f), 4, -7 + (i * 3.4f) + MathF.Sin((t * 5) + i), 8, dark, 1.7f, 0.4f);

        // La cola en abanico.
        foreach (var (a, l) in stackalloc[] { (1.05f, 11f), (1.5f, 12.4f), (1.95f, 11f) })
        {
            var (s, c) = MathF.SinCos(a - 0.4f);
            MogPainter.Feather(v, new V2(-4, 11.6f), new V2(-3 + (c * l), 12 + (s * l * 0.62f)), 3, shell, Edge, 1.2f, dark);
        }

        // El cuerpo, placa a placa desde la cola.
        const int n = 7;
        for (var i = 0; i < n; i++)
        {
            var f = i / (n - 1f);
            var a = 1.95f + (f * 2.85f);
            var (s, c) = MathF.SinCos(a);
            var p = v.At(new V2(-1 + (c * 9.6f), 3 + (s * 9.6f)), a + MathF.PI);
            var r = 3.4f + (f * 3.2f);
            p.Fan(V2.Zero, S(-r, -3.4f, 0, -4.4f, r * 0.9f, -2.6f, r * 0.9f, 3, 0, 4.4f, -r, 3.4f), i % 2 == 0 ? shell : Vg.Lighten(shell, 0.12f), Edge, 1.4f);
            p.Soft(-r * 0.5f, -0.6f, r * 0.4f, 2.6f, Snow, 0.7f);
            p.Stroke(-r * 0.8f, 2.8f, 0, 3.6f, r * 0.7f, 2.4f, Vg.WithAlpha(dark, 0.9f), 1);
            p.Soft(r * 0.5f, 0, r * 0.4f, 2.6f, Vg.Col(255, 226, 196), 0.6f);
        }

        // La cabeza, con su pincho.
        MogPainter.Horn(v, new V2(6, -10), new V2(12, -13), new V2(19, -11.6f), new V2(14, -9.4f), new V2(9, -7), shell, Edge, 1.2f);
        v.Fan(new V2(6, -5), S(-3, -8, 2, -12.6f, 9, -11.4f, 14, -7, 13, -2.6f, 7, 0.6f, 0, 0), shell, Edge, 1.5f);
        v.Soft(3, -8.6f, 5, 2.6f, Snow, 0.8f);
        v.Soft(6, -1.6f, 5, 2, dark, 0.45f);
        v.Stroke(1, -11, -1, -6, 1.4f, -0.6f, dark, 1.1f, 0.4f);
        Peep(v, 9, -6, 2.6f, Vg.Col(70, 74, 120));
        v.Ellipse(5, -3.2f, 1.6f, 1, Vg.Col(255, 92, 96, 150));
        v.Stroke(9.6f, -2.4f, 10.8f, -1.4f, 12, -2.6f, Edge, 0.8f, 0.5f);
    }

    private static void Glowfly(Vg v, float t)
    {
        var lit = 0.6f + (0.4f * MathF.Sin(t * 3));
        v.Soft(0, 9, 19, 17, Vg.Col(255, 244, 120), 0.4f + (0.3f * lit));
        var flap = MathF.Sin(t * 16) * 0.12f;
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            foreach (var (a, l, w) in stackalloc[] { (1.9f, 14f, 3.6f), (1.2f, 19f, 5f) })
            {
                var g = v.At(new V2(s * 2, -2), s * (a + flap));
                g.Fan(new V2(0, -l * 0.55f), S(-0.6f, -1, -w, -l * 0.5f, -w * 0.7f, -l * 0.9f, 0, -l, w * 0.8f, -l * 0.86f, w, -l * 0.5f, 0.6f, -1), Vg.Col(222, 244, 255, 205), Edge, 1.1f);
                g.Stroke(0, -1, 0.3f, -l * 0.5f, 0, -l * 0.92f, Vg.Col(130, 176, 214, 190), 0.8f);
                g.Stroke(0, -l * 0.3f, w * 0.4f, -l * 0.5f, w * 0.7f, -l * 0.7f, Vg.Col(130, 176, 214, 160), 0.6f);
                g.Stroke(0, -l * 0.3f, -w * 0.4f, -l * 0.5f, -w * 0.7f, -l * 0.7f, Vg.Col(130, 176, 214, 160), 0.6f);
                g.Soft(-w * 0.3f, -l * 0.7f, w * 0.4f, l * 0.16f, Snow, 0.9f);
            }

            for (var i = 0; i < 2; i++)
                v.Stroke(s * 4, 1 + (i * 2), s * 8, 2 + (i * 3), s * 8.6f, 6 + (i * 3), Edge, 1.3f, 0.4f);
            v.Stroke(s * 2, -9, s * 4, -15, s * 8, -16.4f, Edge, 1.3f, 0.6f);
            v.Circle(s * 8.2f, -16.4f, 1.4f, Vg.Col(255, 240, 140), Edge, 0.7f);
        }

        // El farolillo.
        var glow = Vg.Mix(Vg.Col(232, 206, 70), Vg.Col(255, 248, 140), lit);
        v.Fan(new V2(0, 9), S(-5.8f, 2, -7, 8, -5, 14.6f, 0, 18, 5, 14.6f, 7, 8, 5.8f, 2), glow, Edge, 1.5f);
        v.Soft(0, 10, 5, 6, Snow, 0.5f + (0.5f * lit));
        for (var i = 0; i < 3; i++)
            v.Stroke(-6.4f + (i * 0.6f), 6 + (i * 3.6f), 0, 8.2f + (i * 3.6f), 6.4f - (i * 0.6f), 6 + (i * 3.6f), Vg.Col(190, 140, 40, 200), 1, 0.4f);

        v.Fan(new V2(0, -3), S(-6.6f, -3, -4.6f, -8.6f, 0, -10, 4.6f, -8.6f, 6.6f, -3, 4.6f, 2.4f, 0, 3.6f, -4.6f, 2.4f), Vg.Col(92, 80, 116), Edge, 1.5f);
        v.Soft(-2, -7.4f, 3, 1.6f, Vg.Col(196, 186, 226), 0.85f);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            Peep(v, s * 2.9f, -3.6f, 2.5f, Vg.Col(120, 204, 122));
            v.Ellipse(s * 4.8f, 0, 1.2f, 0.7f, Vg.Col(255, 140, 160, 190));
        }

        v.Stroke(-1.2f, 0, 0, 1.2f, 1.2f, 0, Vg.Col(255, 226, 226), 0.8f, 0.5f);
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.3f) + (i * 0.25f)) % 1;
            v.Soft(-13 + (i * 8.6f), 16 - (k * 16), 1.8f, 1.8f, Vg.Col(255, 250, 170), 1 - k, 0.3f);
        }
    }

    private static void AmberDrop(Vg v, float t)
    {
        var resin = Vg.Col(248, 176, 66);
        v.Soft(0, 2, 22, 22, Vg.Col(255, 196, 90), 0.42f);
        v.Fan(new V2(0, 4), S(0, -20, 3.6f, -13, 10.4f, -5, 14, 4, 11, 13.4f, 0, 18, -11, 13.4f, -14, 4, -10.4f, -5, -3.6f, -13), resin, Edge, 1.7f);
        v.Soft(0, 7, 10, 9, Vg.Col(255, 232, 140), 0.85f);
        v.Soft(6, 11, 6, 4, Vg.Col(206, 104, 30), 0.45f);

        // La larva, acurrucada y roncando.
        var grub = Vg.Col(255, 240, 206);
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < 6; i++)
            {
                var (s, c) = MathF.SinCos(2.9f - (i * 0.56f));
                var (x, y, r) = ((c * 6.4f) + 0.6f, 5 + (s * 4.6f), 2.5f + (i * 0.26f));
                if (pass == 0)
                {
                    v.Circle(x, y, r + 1, Vg.Col(150, 92, 40));
                    continue;
                }

                v.Circle(x, y, r, grub);
                v.Soft(x, y + (r * 0.5f), r * 0.7f, r * 0.4f, Vg.Col(222, 160, 90), 0.6f);
                v.Arc(x, y, r * 0.8f, r * 0.8f, -0.6f, 0.9f, Vg.Col(206, 150, 90, 170), 0.6f);
            }
        }

        v.Circle(5, 1.4f, 4.6f, grub, Vg.Col(150, 92, 40), 1.1f);
        v.Soft(3.6f, -0.6f, 2.4f, 1.6f, Snow, 0.9f);
        foreach (var x in stackalloc[] { 3.4f, 6.8f })
            v.Stroke(x - 1.1f, 1.4f, x, 2.6f, x + 1.1f, 1.4f, Vg.Col(110, 66, 40), 0.9f, 0.6f);
        v.Ellipse(2.4f, 3.4f, 1, 0.6f, Vg.Col(255, 130, 120, 170));
        v.Circle(5.2f, 3.8f, 0.6f, Vg.Col(150, 80, 60));

        // Reflejos de la resina, burbujas y una hojita atrapada.
        v.Stroke(-9.6f, 9, -11.4f, 0, -4.4f, -9, Snow, 2.4f, 0.1f);
        v.Circle(-7, 12.4f, 1, Vg.WithAlpha(Snow, 0.9f));
        v.Stroke(12, 5, 10.4f, 12, 3, 15.6f, Vg.Col(255, 226, 150), 1.4f);
        foreach (var (x, y, r) in stackalloc[] { (-2f, -9f, 1.1f), (2.4f, -6f, 0.8f), (-6f, -1f, 0.8f), (8f, 9f, 0.9f), (0.4f, -13f, 0.7f) })
            v.Circle(x, y, r, Vg.Col(255, 244, 190, 170), Vg.Col(200, 120, 40, 150), 0.5f);
        MogPainter.Feather(v, new V2(-5, 14.6f), new V2(1.4f, 13), 1.3f, Vg.Col(150, 150, 60), Vg.Col(120, 90, 30), 0.7f);
        for (var i = 0; i < 3; i++)
            Glimmer(v, -13 + (i * 13), -12 + (i % 2 * 20), 3.4f * MathF.Max(0, MathF.Sin((t * 2) + (i * 2.1f))), Vg.Col(255, 250, 206));
    }

    private static void Glimmer(Vg v, float x, float y, float r, uint col)
    {
        if (r < 0.3f)
            return;
        v.Soft(x, y, r, r, col, 0.6f);
        v.Stroke(x, y - r, x, y, x, y + r, col, r * 0.36f);
        v.Stroke(x - (r * 0.8f), y, x, y, x + (r * 0.8f), y, col, r * 0.36f);
    }

    private static void FireFeather(Vg v, float t)
    {
        var sway = MathF.Sin(t * 2.4f) * 0.05f;
        v.Soft(2, -3, 19, 21, Vg.Col(255, 150, 60), 0.5f);
        Hook(v, -8, 9, 0.62f);
        var p = v.At(new V2(-6, 11), 0.5f + sway);

        // Barbas largas de fuego, de fuera adentro.
        for (var i = 5; i >= 0; i--)
        {
            foreach (var s in stackalloc[] { -1f, 1f })
            {
                var y = -4 - (i * 3.7f);
                MogPainter.Feather(p, new V2(0, y), new V2(s * (8.4f - (i * 0.7f)), y - 8.4f + (MathF.Sin((t * 3) + i) * 0.5f)), 2.7f, i % 2 == 0 ? Vg.Col(240, 76, 54) : Vg.Col(250, 128, 56), Edge, 1.1f, Vg.Col(255, 196, 90));
            }
        }

        MogPainter.Feather(p, new V2(0, -24), new V2(0, -35), 3, Vg.Col(240, 76, 54), Edge, 1.1f, Vg.Col(255, 196, 90));
        p.Fan(new V2(0, -16), S(-0.6f, -4, -3.6f, -11, -3, -20, 0, -29, 3, -20, 3.6f, -11, 0.6f, -4), Vg.Col(255, 178, 66), Vg.Col(200, 70, 40), 0.9f);
        p.Fan(new V2(0, -15), S(-0.4f, -5, -2, -11, -1.6f, -17, 0, -23, 1.6f, -17, 2, -11, 0.4f, -5), Vg.Col(255, 240, 150));
        p.Stroke(0, 1, 0.4f, -16, 0, -33, Vg.Col(176, 60, 40), 1.6f, 0.4f);
        p.Stroke(0, 1, 0.4f, -16, 0, -31, Vg.Col(255, 244, 206), 0.8f, 0.4f);

        // El ojo de la punta, como los de un pavo real de fuego.
        p.Circle(0, -26, 2.7f, Vg.Col(90, 190, 230), Vg.Col(150, 50, 40), 0.9f);
        p.Circle(0, -26, 1.3f, Vg.Col(44, 74, 150));
        p.Circle(-0.7f, -26.8f, 0.6f, Snow);

        // El hilo que la ata al anzuelo.
        Craft.Round(p, -2.6f, -4, 2.6f, 1.6f, 1, Vg.Col(240, 200, 98), Edge, 1.2f);
        for (var i = 0; i < 3; i++)
            p.Line(-2.2f, -2.4f + (i * 1.5f), 2.2f, -3 + (i * 1.5f), Vg.Col(176, 116, 44), 0.7f);
        for (var i = 0; i < 5; i++)
        {
            var k = ((t * 0.5f) + (i * 0.2f)) % 1;
            v.Soft(-8 + (i * 5) + (MathF.Sin((t * 3) + i) * 1.4f), 4 - (k * 24), 1.7f * (1 - k) + 0.3f, 1.7f * (1 - k) + 0.3f, Vg.Col(255, 220, 110), 1 - k, 0.4f);
        }
    }

    private static void CometBit(Vg v, float t)
    {
        v.Soft(5, 6, 19, 19, Vg.Col(170, 214, 255), 0.6f);
        var q = v.At(new V2(5, 6), -MathF.PI / 4);
        for (var i = 0; i < 4; i++)
        {
            var w = 9.4f - (i * 2.2f);
            var l = 32 - (i * 5) + (MathF.Sin((t * 4) + (i * 1.6f)) * 1.8f);
            var lean = MathF.Sin((t * 3) + i) * 2;
            var c = i switch { 0 => Vg.Col(140, 116, 236, 215), 1 => Vg.Col(112, 176, 255, 225), 2 => Vg.Col(170, 232, 255, 235), _ => Vg.Col(244, 254, 255) };
            q.Fan(new V2(0, -3), S(-w, 1, -w * 0.8f, -l * 0.34f, -w * 0.34f, -l * 0.66f, lean, -l, w * 0.36f, -l * 0.6f, w * 0.84f, -l * 0.36f, w, 1, 0, w * 0.6f), c, i == 0 ? Vg.Col(66, 52, 120) : 0, 1.3f);
        }

        foreach (var x in stackalloc[] { -4f, 0.6f, 4.4f })
            q.Stroke(x, -8, x * 0.8f, -15, x * 0.3f, -22, Vg.WithAlpha(Snow, 0.6f), 0.8f);

        // La roca celeste, con sus cráteres y la estrella dentro.
        var edge = Vg.Col(48, 44, 96);
        v.Fan(new V2(5, 6), S(-4.6f, 7, -3.4f, 0, 2, -4, 9, -3.4f, 14.4f, 2, 15, 9, 10, 15, 3, 16, -3, 12.6f), Vg.Col(112, 160, 240), edge, 1.6f);
        v.Soft(1.4f, 1, 6, 5, Vg.Col(214, 240, 255), 0.95f);
        v.Soft(10, 11, 5.6f, 5, Vg.Col(64, 62, 160), 0.55f);
        foreach (var (x, y, r) in stackalloc[] { (12f, 5f, 1.7f), (-1f, 10f, 1.4f), (9f, 13.4f, 1.3f), (0f, 4f, 0.9f) })
        {
            v.Circle(x, y, r, Vg.Col(78, 98, 196));
            v.Arc(x, y, r, r, 0.2f, 2.6f, Vg.Col(206, 232, 255), 0.6f);
        }

        var s0 = v.At(new V2(5.4f, 6.4f), MathF.Sin(t * 1.4f) * 0.2f);
        s0.Soft(0, 0, 9, 9, Vg.Col(255, 248, 190), 0.8f);
        s0.Star(0, 0, 7.6f, Vg.Col(146, 96, 40));
        s0.Star(0, 0, 6.2f, Vg.Col(255, 234, 140));
        s0.Star(-0.4f, -0.5f, 3.4f, Vg.Col(255, 252, 226));
        v.Stroke(-3, 6.4f, -2.2f, 0.6f, 3, -2.8f, Snow, 1.3f);
        for (var i = 0; i < 4; i++)
            Glimmer(v, -16 + (i * 10), 12 - (i * 9) + (i % 2 * 12), 3.4f * MathF.Max(0, MathF.Sin((t * 2.4f) + (i * 1.7f))), Vg.Col(236, 248, 255));
    }

    /// <summary>El anzuelo solo, con su ojal, su púa y un cabo de hilo.</summary>
    private static void Hook(Vg v, float x, float y, float k)
    {
        var h = v.At(new V2(x, y), 0, k);
        var steel = Vg.Col(186, 198, 218);
        h.Stroke(4, -18, 9, -24, 16, -20, Vg.Col(236, 240, 250), 1.2f, 0.4f);
        for (var pass = 0; pass < 3; pass++)
        {
            var (c, w, o) = pass switch { 0 => (Edge, 5.4f, 0f), 1 => (steel, 3, 0f), _ => (Snow, 0.9f, -0.7f) };
            h.Line(4 + o, -13, 4 + o, 6, c, w);
            h.Arc(-4, 6, 8 + o, 9 + o, pass == 2 ? 0.1f : 0, MathF.PI, c, w);
            h.Line(-12 - o, 6, -12 - o, pass == 0 ? 0 : 1, c, w);
            if (pass < 2)
                h.Arc(4, -16.4f, 3, 3, 0, MathF.Tau, c, pass == 0 ? 4.6f : 2.2f);
        }

        h.Fan(new V2(-11.6f, 1), [new(-13.8f, 3), new(-12.4f, -7), new(-5.4f, 4.4f), new(-10, 3)], steel, Edge, 1.3f);
        h.Line(-12, -3.6f, -11.4f, 2, Snow, 0.9f);
        h.Arc(-4, 6, 9, 10, 0.5f, 1.9f, Vg.Col(120, 130, 164), 0.9f);
        h.Soft(-1, 13.6f, 3, 1.4f, Snow, 0.9f);
    }
}
