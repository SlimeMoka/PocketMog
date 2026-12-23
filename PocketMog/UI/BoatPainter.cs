using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// La barca del puerto. El origen es la línea de flotación, en el centro; mira a la derecha y mide unos 132 de largo por 128 de alto. Se dibuja en
/// dos tandas para que quien vaya a bordo quede dentro: <see cref="Back"/> (palo, vela, interior) y <see cref="Front"/> (costado y adornos).
/// </summary>
public static partial class BoatPainter
{
    /// <summary>Dónde se pone de pie quien va a bordo.</summary>
    public static readonly Vector2 Seat = new(24, -9);

    private const float MastX = -10;
    private const float MastTop = -139;

    private static readonly Vector2[] SheerLine = { new(-60, -27), new(-44, -20), new(-24, -16), new(0, -14.6f), new(24, -16), new(46, -22), new(68, -35) };
    private static readonly Vector2[] KeelLine = { new(-52, -2), new(-40, 7.4f), new(-20, 11), new(2, 11.8f), new(26, 10), new(44, 4), new(57, -10) };

    private readonly record struct Paint(uint Hull, uint Trim, uint Band);

    private static Paint PaintOf(string id) => id switch
    {
        "paint_coral" => new(Vg.Col(240, 122, 112), Vg.Col(255, 244, 228), Vg.Col(196, 76, 80)),
        "paint_ocean" => new(Vg.Col(66, 138, 206), Vg.Col(255, 250, 240), Vg.Col(36, 84, 148)),
        "paint_mint" => new(Vg.Col(130, 212, 184), Vg.Col(255, 250, 236), Vg.Col(70, 154, 134)),
        "paint_night" => new(Vg.Col(62, 58, 112), Vg.Col(244, 206, 112), Vg.Col(38, 34, 78)),
        "paint_pompom" => new(Vg.Col(255, 250, 244), Vg.Col(236, 84, 108), Vg.Col(248, 164, 178)),
        "paint_gold" => new(Vg.Col(246, 200, 92), Vg.Col(255, 246, 214), Vg.Col(196, 128, 44)),
        _ => new(Vg.Col(190, 126, 78), Vg.Col(246, 222, 178), Vg.Col(132, 80, 52)),
    };

    /// <summary>Un punto del costado: <paramref name="a"/>, de popa (0) a proa (1); <paramref name="b"/>, de la borda (0) a la quilla (1).</summary>
    private static Vector2 Side(float a, float b)
    {
        static Vector2 On(Vector2[] line, float a)
        {
            var k = Math.Clamp(a, 0, 1) * (line.Length - 1);
            var i = Math.Min((int)k, line.Length - 2);
            var f = k - i;
            var (p0, p1, p2, p3) = (line[Math.Max(0, i - 1)], line[i], line[i + 1], line[Math.Min(line.Length - 1, i + 2)]);
            return ((2 * p1) + ((p2 - p0) * f) + (((2 * p0) - (5 * p1) + (4 * p2) - p3) * f * f) + (((3 * p1) - p0 - (3 * p2) + p3) * f * f * f)) * 0.5f;
        }

        var (top, low) = (On(SheerLine, a), On(KeelLine, a));

        // La panza sale un poco hacia fuera a media altura.
        return Vector2.Lerp(top, low, b) + new Vector2((a - 0.5f) * 5 * MathF.Sin(b * MathF.PI), 0);
    }

    // ---------------- Entera ----------------

    /// <summary>La barca sola, sin nadie, con las partes que estén hechas (4: entera).</summary>
    public static void Whole(Vg v, BoatLook look, int built, float t, float wind = 1)
    {
        if (built < 1)
            return;
        Back(v, look, built, t, wind);
        Front(v, look, built, t);
    }

    /// <summary>Lo de detrás de quien va a bordo. <paramref name="wind"/>: lo que se hincha la vela.</summary>
    public static void Back(Vg v, BoatLook look, int built, float t, float wind = 1)
    {
        var p = PaintOf(look.Paint);
        Flagpole(v, look, built, t);

        // El interior: la borda de atrás y el fondo de tablas.
        Span<Vector2> rim = stackalloc Vector2[26];
        for (var i = 0; i < 13; i++)
        {
            var a = i / 12f;
            var q = Side(a, 0);
            var up = MathF.Sin(a * MathF.PI) * 5.6f;
            rim[i] = q - new Vector2(0, up);
            rim[25 - i] = q + new Vector2(0, 1.4f);
        }

        var wood = Vg.Col(150, 98, 64);
        v.Fan(new Vector2(4, -17), rim, Vg.Darken(wood, 0.32f), Craft.L, 2);
        for (var i = 1; i < 12; i++)
        {
            // Cuadernas.
            var q = Side(i / 12f, 0);
            var up = MathF.Sin(i / 12f * MathF.PI) * 5.2f;
            v.Line(q.X, q.Y - up + 1, q.X + 0.6f, q.Y + 0.6f, Vg.Darken(wood, 0.08f), 2.2f);
        }

        for (var i = 0; i < 12; i++)
        {
            var (q0, q1) = (Side(i / 12f, 0), Side((i + 1) / 12f, 0));
            var (u0, u1) = (MathF.Sin(i / 12f * MathF.PI) * 5.6f, MathF.Sin((i + 1) / 12f * MathF.PI) * 5.6f);
            v.Line(q0.X, q0.Y - u0, q1.X, q1.Y - u1, Craft.L, 4.2f);
            v.Line(q0.X, q0.Y - u0, q1.X, q1.Y - u1, p.Trim, 2.4f);
        }

        // Los bancos.
        foreach (var x in new[] { -36f, 44f })
            Craft.Wood(v, x - 8, -24 - (x > 0 ? 3 : 0), x + 8, -19 - (x > 0 ? 3 : 0), Craft.Oak, 1.4f, false, 1.4f);

        if (built >= 2)
            Rigging(v, look, built, t, wind);
        DeckBack(v, look, t);
    }

    public static void Front(Vg v, BoatLook look, int built, float t)
    {
        var p = PaintOf(look.Paint);
        if (built >= 4)
            Rudder(v);

        // El costado, con luz arriba y sombra abajo.
        const int cols = 18, rows = 7;
        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> col = stackalloc uint[cols * rows];
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (a, b) = (i / (cols - 1f), j / (rows - 1f));
                pts[(j * cols) + i] = Side(a, b);
                var low = b > 0.72f;
                var tone = low ? p.Band : p.Hull;
                var light = 0.24f - (b * 0.55f) + (MathF.Sin(a * MathF.PI) * 0.1f) - (MathF.Abs(a - 0.62f) * 0.12f);
                col[(j * cols) + i] = light > 0 ? Vg.Lighten(tone, light) : Vg.Darken(tone, -light);
            }
        }

        v.Sheet(cols, rows, pts, col);

        // Tablas: junta oscura y filo claro, con sus clavos; y la veta.
        for (var j = 1; j < 5; j++)
        {
            var b = j / 5f;
            for (var i = 0; i < 24; i++)
            {
                var (q0, q1) = (Side(i / 24f, b), Side((i + 1) / 24f, b));
                v.Line(q0.X, q0.Y, q1.X, q1.Y, Vg.WithAlpha(Vg.Darken(p.Hull, 0.5f), 0.75f), 1);
                v.Line(q0.X, q0.Y + 0.9f, q1.X, q1.Y + 0.9f, Vg.WithAlpha(Vg.Lighten(p.Hull, 0.5f), 0.4f), 0.7f);
            }

            for (var i = 0; i < 7; i++)
            {
                var q = Side(0.07f + (i * 0.145f) + (j % 2 * 0.06f), b - 0.1f);
                v.Circle(q.X, q.Y, 0.75f, Vg.Darken(p.Hull, 0.5f));
                v.Circle(q.X - 0.2f, q.Y - 0.25f, 0.3f, Vg.Lighten(p.Hull, 0.6f));
            }
        }

        for (var i = 0; i < 26; i++)
        {
            var (a, b) = (GardenPainter.Rnd(i, 11), 0.04f + (GardenPainter.Rnd(i, 12) * 0.62f));
            var (q0, q1) = (Side(a, b), Side(MathF.Min(1, a + 0.05f + (GardenPainter.Rnd(i, 13) * 0.05f)), b + 0.01f));
            v.Line(q0.X, q0.Y, q1.X, q1.Y, Vg.WithAlpha(i % 2 == 0 ? Vg.Darken(p.Hull, 0.3f) : Vg.Lighten(p.Hull, 0.35f), 0.4f), 0.6f);
        }

        // La franja de color bajo la borda.
        for (var i = 0; i < 24; i++)
        {
            var (q0, q1) = (Side(i / 24f, 0.13f), Side((i + 1) / 24f, 0.13f));
            v.Line(q0.X, q0.Y, q1.X, q1.Y, p.Trim, 2.6f);
        }

        Span<Vector2> edge = stackalloc Vector2[44];
        for (var i = 0; i < 22; i++)
        {
            edge[i] = Side(i / 21f, 0);
            edge[43 - i] = Side(i / 21f, 1);
        }

        v.Outline(edge, Craft.L, 2.2f);

        // Roda: el madero de la proa, y la borda.
        v.Stroke(57, -9, 65, -20, 70, -39, Craft.L, 6.4f, 0.3f);
        v.Stroke(57, -9, 65, -20, 70, -39, Craft.Walnut, 4, 0.3f);
        v.Stroke(58, -12, 64.6f, -21, 68.8f, -36, Vg.Lighten(Craft.Walnut, 0.3f), 1, 0.2f);
        for (var i = 0; i < 24; i++)
        {
            var (q0, q1) = (Side(i / 24f, 0), Side((i + 1) / 24f, 0));
            v.Line(q0.X, q0.Y, q1.X, q1.Y, Craft.L, 5.6f);
        }

        for (var i = 0; i < 24; i++)
        {
            var (q0, q1) = (Side(i / 24f, 0), Side((i + 1) / 24f, 0));
            v.Line(q0.X, q0.Y, q1.X, q1.Y, Craft.Oak, 3.4f);
            v.Line(q0.X, q0.Y - 1, q1.X, q1.Y - 1, Vg.Lighten(Craft.Oak, 0.4f), 0.9f);
        }

        // Un ojo de buey con su aro y el cabo que cuelga de la borda.
        foreach (var a in new[] { 0.3f, 0.44f })
        {
            var q = Side(a, 0.42f);
            v.Circle(q.X, q.Y, 4.2f, Craft.Gold, Craft.L, 1.2f);
            v.Circle(q.X, q.Y, 2.7f, Vg.Col(76, 118, 150), Vg.Darken(Craft.Gold, 0.4f), 0.7f);
            v.Arc(q.X, q.Y, 1.8f, 1.8f, 3.4f, 4.9f, Craft.White, 0.8f);
        }

        var rope = Vg.Col(236, 214, 170);
        for (var i = 0; i < 4; i++)
        {
            var (q0, q1) = (Side(0.5f + (i * 0.1f), 0.02f), Side(0.6f + (i * 0.1f), 0.02f));
            var mid = ((q0 + q1) / 2) + new Vector2(0, 6.4f);
            v.Curve(q0.X, q0.Y, mid.X, mid.Y + 1, q1.X, q1.Y, Vg.Darken(rope, 0.45f), 2.6f);
            v.Curve(q0.X, q0.Y, mid.X, mid.Y, q1.X, q1.Y, rope, 1.5f);
        }

        if (built >= 4)
            Anchor(v.At(Side(0.86f, 0.36f), 0.1f, 0.62f));
        DeckFront(v, look, t);
        Figure(v.At(new Vector2(70, -40)), look.Figure, t);
        Light(v, look.Light, t);
    }

    // ---------------- Palo y vela ----------------

    private static void Rigging(Vg v, BoatLook look, int built, float t, float wind)
    {
        // Jarcia.
        var rope = Vg.Col(214, 188, 142);
        foreach (var x in new[] { -54f, 62f })
        {
            v.Line(MastX, MastTop + 6, x, x > 0 ? -34 : -26, Vg.Darken(rope, 0.5f), 1.7f);
            v.Line(MastX, MastTop + 6, x, x > 0 ? -34 : -26, rope, 0.9f);
        }

        Craft.Wood(v, MastX - 3, MastTop, MastX + 3, -16, Craft.Walnut, 2, true, 1.6f);
        for (var i = 0; i < 4; i++)
        {
            var y = -34 - (i * 25);
            v.Line(MastX - 3.4f, y, MastX + 3.4f, y + 1.2f, rope, 2.2f);
        }

        Craft.Knob(v, MastX, MastTop - 3, 4, Craft.Gold);
        if (built < 3)
            return;
        Sail(v, look.Sail, t, wind);
    }

    private static void Sail(Vg v, string id, float t, float wind)
    {
        // Vela cuadrada colgada de la verga: se hincha hacia proa y ondea por abajo.
        var (main, second) = id switch
        {
            "sail_stripes" => (Vg.Col(255, 250, 238), Vg.Col(222, 78, 84)),
            "sail_moogle" => (Vg.Col(255, 244, 226), Vg.Col(236, 84, 108)),
            "sail_stars" => (Vg.Col(68, 78, 150), Vg.Col(255, 224, 120)),
            "sail_pirate" => (Vg.Col(62, 58, 72), Vg.Col(250, 246, 236)),
            "sail_rainbow" => (Vg.Col(255, 250, 244), Vg.Col(240, 120, 140)),
            _ => (Vg.Col(252, 242, 218), Vg.Col(226, 200, 156)),
        };
        const int cols = 13, rows = 10;
        var puff = (0.75f + (0.12f * MathF.Sin(t * 1.3f))) * wind;
        Vector2 At(float a, float b)
        {
            var x = -38 + (a * 60);
            var belly = MathF.Sin(b * MathF.PI * 0.86f) * MathF.Sin(MathF.PI * (0.18f + (a * 0.64f))) * 13 * puff;
            var flap = MathF.Sin((t * 3.1f) + (a * 4) + (b * 2)) * 1.5f * b * b;
            var y = -110 + (b * 72) + (MathF.Sin(a * MathF.PI) * ((b * 5.4f) - (2 * (1 - b)))) + flap - ((a - 0.5f) * 5 * (1 - b));
            return new Vector2(x + belly + (b * 3) + (flap * 0.6f), y);
        }

        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> col = stackalloc uint[cols * rows];
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (a, b) = (i / (cols - 1f), j / (rows - 1f));
                pts[(j * cols) + i] = At(a, b);
                var tone = id switch
                {
                    "sail_stripes" => ((int)(a * 5.99f) & 1) == 0 ? main : second,
                    "sail_rainbow" => Vg.Mix(main, Vg.Hsv((b * 0.8f) + 0.98f - MathF.Floor((b * 0.8f) + 0.98f), 0.5f, 1), 0.85f),
                    _ => main,
                };
                var k = (MathF.Sin((a * 5.2f) + 0.4f) * 0.09f) + 0.1f - (b * 0.16f) - (a * 0.12f);
                col[(j * cols) + i] = k > 0 ? Vg.Lighten(tone, k * 1.6f) : Vg.Darken(tone, -k);
            }
        }

        if (id == "sail_stripes")
        {
            // Las franjas, una por una, para que tengan el borde limpio.
            Span<Vector2> strip = stackalloc Vector2[2 * rows];
            Span<uint> tone = stackalloc uint[2 * rows];
            for (var s = 0; s < 6; s++)
            {
                for (var j = 0; j < rows; j++)
                {
                    for (var i = 0; i < 2; i++)
                    {
                        var (a, b) = ((s + i) / 6f, j / (rows - 1f));
                        strip[(j * 2) + i] = At(a, b);
                        tone[(j * 2) + i] = Vg.Darken(s % 2 == 0 ? main : second, (b * 0.14f) + (a * 0.06f));
                    }
                }

                v.Sheet(2, rows, strip, tone);
            }
        }
        else
        {
            v.Sheet(cols, rows, pts, col);
        }

        // Pliegues, costuras y remiendo.
        for (var k = 1; k < 6; k++)
        {
            for (var j = 0; j < 9; j++)
            {
                var (q0, q1) = (At(k / 6f, j / 9f), At(k / 6f, (j + 1) / 9f));
                v.Line(q0.X, q0.Y, q1.X, q1.Y, Vg.WithAlpha(Vg.Darken(main, 0.4f), 0.3f), 0.9f);
            }
        }

        foreach (var b in new[] { 0.06f, 0.94f })
        {
            for (var i = 0; i < 22; i++)
            {
                var (q0, q1) = (At(i / 22f, b), At((i + 0.55f) / 22f, b));
                v.Line(q0.X, q0.Y, q1.X, q1.Y, Vg.WithAlpha(second, 0.9f), 0.9f);
            }
        }

        switch (id)
        {
            case "sail_plain":
            {
                var q = At(0.74f, 0.7f);
                var s = v.At(q, 0.16f);
                Craft.Round(s, -6, -6, 6, 6, 1, second, Vg.Darken(second, 0.4f), 0.9f);
                for (var i = -1; i <= 1; i++)
                {
                    s.Line(-8, i * 4, -5, i * 4, Vg.Darken(second, 0.55f), 0.8f);
                    s.Line(5, i * 4, 8, i * 4, Vg.Darken(second, 0.55f), 0.8f);
                }

                break;
            }

            case "sail_moogle":
            {
                // Una cara de moogle bordada.
                var s = v.At(At(0.5f, 0.54f), 0.02f);
                var fur = Vg.Col(255, 255, 255);
                foreach (var k in new[] { -1, 1 })
                {
                    s.Tri(k * 5, -9, k * 14, -8, k * 12, -19, fur, second, 1.5f);
                    s.Tri(k * 7.4f, -10, k * 12, -9.4f, k * 11, -15.6f, Vg.Col(250, 176, 186));
                }

                s.Ellipse(0, 1, 15.6f, 13, fur, second, 1.7f);
                foreach (var k in new[] { -1, 1 })
                {
                    s.Curve(k * 9, 0, k * 6, -3.4f, k * 3, 0, Vg.Col(86, 56, 60), 1.5f);
                    s.Ellipse(k * 9.6f, 4.6f, 2.8f, 1.7f, Vg.Col(255, 180, 186));
                }

                s.Ellipse(0, 3.4f, 4.6f, 3.4f, Vg.Col(248, 148, 160), second, 1);
                s.Curve(-3, 8.6f, 0, 10.6f, 3, 8.6f, Vg.Col(86, 56, 60), 1.2f);
                s.Curve(0, -12, 2, -18, 0, -20, second, 1.4f);
                s.Circle(0, -23, 5.2f, second, Vg.Darken(second, 0.3f), 1.1f);
                s.Ellipse(-1.6f, -24.8f, 1.6f, 1.1f, Vg.Col(255, 220, 226));
                break;
            }

            case "sail_stars":
                for (var i = 0; i < 15; i++)
                {
                    var q = At(0.1f + (((i * 0.618f) % 1) * 0.8f), 0.12f + (i / 15f * 0.76f));
                    var wink = 0.7f + (0.3f * MathF.Sin((t * 2) + (i * 1.9f)));
                    v.Star(q.X, q.Y, (1.6f + (i % 3 * 1.1f)) * wink, i % 4 == 0 ? Craft.White : second, i);
                }

                {
                    var q = At(0.52f, 0.5f);
                    v.Circle(q.X, q.Y, 10, second, Vg.Darken(second, 0.3f), 1.2f);
                    v.Circle(q.X + 4, q.Y - 2, 8.6f, Vg.Lighten(main, 0.1f));
                    v.Star(q.X + 5, q.Y - 1, 3.4f, Craft.White, 0.2f);
                }

                break;
            case "sail_pirate":
                Skull(v.At(At(0.52f, 0.5f), 0.03f, 1.15f), second, main);
                break;
            case "sail_rainbow":
            {
                var q = At(0.5f, 0.52f);
                v.Heart(q.X, q.Y, 13, Vg.Col(255, 255, 255));
                v.Heart(q.X, q.Y, 10, Vg.Col(240, 96, 128));
                v.Ellipse(q.X - 4, q.Y - 4, 2.8f, 1.7f, Vg.Col(255, 220, 230));
                break;
            }
        }

        Span<Vector2> edge = stackalloc Vector2[44];
        var n = 0;
        for (var i = 0; i < 11; i++)
            edge[n++] = At(i / 11f, 0);
        for (var i = 0; i < 11; i++)
            edge[n++] = At(1, i / 11f);
        for (var i = 0; i < 11; i++)
            edge[n++] = At(1 - (i / 11f), 1);
        for (var i = 0; i < 11; i++)
            edge[n++] = At(0, 1 - (i / 11f));
        v.Outline(edge, Vg.Darken(main, 0.62f), 1.7f);

        // La verga y sus lazadas.
        v.Line(-43, -107, 28, -113.6f, Craft.L, 6);
        v.Line(-43, -107, 28, -113.6f, Craft.Oak, 3.8f);
        v.Line(-41, -108.2f, 27, -114.4f, Vg.Lighten(Craft.Oak, 0.45f), 1);
        for (var i = 0; i < 7; i++)
        {
            var q = At((i + 0.3f) / 6.6f, 0);
            v.Line(q.X, q.Y - 4, q.X + 1, q.Y + 2, Vg.Col(236, 214, 170), 1.8f);
        }

        foreach (var x in new[] { -43f, 28f })
            Craft.Knob(v, x, x < 0 ? -107 : -113.6f, 3, Craft.Gold);

        // Escotas: de las puntas de abajo a la borda.
        var (l, r) = (At(0, 1), At(1, 1));
        v.Curve(l.X, l.Y, l.X - 6, l.Y + 10, -50, -23, Vg.Col(214, 188, 142), 1.2f);
        v.Curve(r.X, r.Y, r.X + 10, r.Y + 6, 54, -26, Vg.Col(214, 188, 142), 1.2f);
    }

    /// <summary>La calavera de moogle de los piratas, con su pompón y dos raspas cruzadas.</summary>
    public static void Skull(Vg s, uint bone, uint dark)
    {
        for (var k = -1; k <= 1; k += 2)
        {
            s.Line(-14 * k, 15, 14 * k, 3, dark, 5);
            s.Line(-14 * k, 15, 14 * k, 3, bone, 2.8f);
            foreach (var e in new[] { -1, 1 })
            {
                var q = new Vector2(14 * k * e, 9 - (6 * e));
                s.Circle(q.X, q.Y - 1.8f, 2.3f, bone);
                s.Circle(q.X, q.Y + 1.8f, 2.3f, bone);
            }
        }

        foreach (var k in new[] { -1, 1 })
            s.Tri(k * 4, -8, k * 11, -7, k * 10, -16, bone);
        s.Ellipse(0, -2, 11.6f, 9.6f, bone);
        Craft.Round(s, -6, 4, 6, 10, 2, bone);
        foreach (var k in new[] { -1, 1 })
        {
            s.Ellipse(k * 4.6f, -1.6f, 2.8f, 3.2f, dark);
            s.Line(k * 2, 6.4f, k * 2, 10, dark, 1);
        }

        s.Tri(-1.4f, 4, 1.4f, 4, 0, 1.6f, dark);
        s.Curve(0, -11, 2, -15, 1, -17, bone, 1.6f);
        s.Circle(1, -19.4f, 3.6f, Vg.Col(226, 66, 78));
    }

    // ---------------- Timón, ancla, bandera ----------------

    private static void Rudder(Vg v)
    {
        var r = v.At(new Vector2(-57, -12), 0.12f);
        r.Poly(new Vector2[] { new(-6, -10), new(1, -10), new(3, 18), new(-9, 18), new(-10, 6) }, Craft.Walnut, Craft.L, 1.8f);
        r.Line(-6, 0, 1, 0, Craft.Gold, 2);
        r.Line(-8, 10, 2, 10, Craft.Gold, 2);
        r.Line(-4, -8, -6, 16, Vg.Lighten(Craft.Walnut, 0.24f), 0.9f);
        v.Stroke(-58, -22, -52, -30, -38, -32, Craft.L, 4.6f, 0.6f);
        v.Stroke(-58, -22, -52, -30, -38, -32, Craft.Oak, 2.8f, 0.6f);
        Craft.Knob(v, -38, -32, 2.6f, Craft.Oak);
    }

    public static void Anchor(Vg v)
    {
        var iron = Vg.Col(120, 128, 150);
        foreach (var (col, k) in new[] { (Craft.L, 2.2f), (iron, 0f) })
        {
            v.Line(0, -12, 0, 11, col, 3 + k);
            v.Line(-6, -7, 6, -7, col, 2.6f + k);
            v.Arc(0, 2, 10, 9.6f, 0.25f, MathF.PI - 0.25f, col, 3 + k);
            v.Arc(0, -15, 3.2f, 3.2f, 0, MathF.Tau, col, 1.8f + k);
        }

        foreach (var s in new[] { -1, 1 })
            v.Tri(s * 6.4f, 5, s * 13, 6, s * 10.6f, -1.6f, iron, Craft.L, 1.1f);
        v.Line(-0.9f, -11, -0.9f, 9, Vg.Lighten(iron, 0.55f), 0.9f);
    }

    private static void Flagpole(Vg v, BoatLook look, int built, float t)
    {
        if (built < 2)
            return;
        var (col, trim) = look.Flag switch
        {
            "flag_kupo" => (Vg.Col(255, 250, 242), Vg.Col(236, 84, 108)),
            "flag_anchor" => (Vg.Col(50, 104, 170), Vg.Col(255, 250, 240)),
            "flag_skull" => (Vg.Col(52, 48, 62), Vg.Col(250, 246, 236)),
            _ => (Vg.Col(226, 70, 76), Vg.Col(255, 214, 120)),
        };
        const int cols = 9, rows = 4;
        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> tone = stackalloc uint[cols * rows];
        Vector2 At(float a, float b)
        {
            var wave = MathF.Sin((a * 6) - (t * 5)) * 3 * a;
            return new Vector2(MastX - (a * 30), MastTop + 1 + (b * 17) + wave + (a * 1.4f));
        }

        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (a, b) = (i / (cols - 1f), j / (rows - 1f));
                pts[(j * cols) + i] = At(a, b);
                var k = MathF.Cos((a * 6) - (t * 5)) * 0.16f * a;
                tone[(j * cols) + i] = k > 0 ? Vg.Lighten(col, k) : Vg.Darken(col, -k);
            }
        }

        v.Sheet(cols, rows, pts, tone);
        Span<Vector2> edge = stackalloc Vector2[18];
        for (var i = 0; i < 9; i++)
        {
            edge[i] = At(i / 8f, 0);
            edge[17 - i] = At(i / 8f, 1);
        }

        v.Outline(edge, Vg.Darken(col, 0.6f), 1.4f);
        var s = v.At(At(0.5f, 0.5f), MathF.Sin(t * 5) * 0.06f);
        switch (look.Flag)
        {
            case "flag_kupo":
                s.Circle(0, 0, 4.6f, trim, Vg.Darken(trim, 0.3f), 0.9f);
                s.Ellipse(-1.4f, -1.6f, 1.4f, 0.9f, Craft.White);
                break;
            case "flag_anchor":
                s.Line(0, -4.6f, 0, 4.6f, trim, 1.5f);
                s.Line(-2.6f, -2.6f, 2.6f, -2.6f, trim, 1.3f);
                s.Arc(0, 1, 4, 3.8f, 0.2f, MathF.PI - 0.2f, trim, 1.5f);
                break;
            case "flag_skull":
                Skull(s.At(new Vector2(0, 0.6f), 0, 0.42f), trim, col);
                break;
            default:
                s.Star(0, 0, 5, trim, 0.1f);
                break;
        }
    }

    // ---------------- Mascarones ----------------

    private static void Figure(Vg v, string id, float t)
    {
        switch (id)
        {
            case "figure_none":
                Craft.Knob(v, 0.4f, 0, 3.4f, Craft.Gold);
                break;
            case "figure_pompom":
                v.Curve(0, 2, 2, -4, 6, -7, Craft.L, 3.6f);
                v.Curve(0, 2, 2, -4, 6, -7, Craft.Gold, 2);
                MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 72, 92), new Vector2(9, -12), 8.6f, Craft.L, t);
                break;
            case "figure_fish":
            {
                // Un pez dorado que salta.
                var f = v.At(new Vector2(6, -7), -0.7f);
                var gold = Craft.Gold;
                f.Fan(new Vector2(-10, 0), Craft.Soft(new(-8, 0), new(-17, -7), new(-14, 0), new(-17, 7)), Vg.Darken(gold, 0.14f), Craft.L, 1.4f);
                f.Fan(new Vector2(1, 0), Craft.Soft(new(-9, 0), new(-3, -6.4f), new(6, -5.4f), new(11, 0), new(6, 5.4f), new(-3, 6)), gold, Craft.L, 1.6f);
                f.Fan(new Vector2(0, -7), Craft.Soft(new(-4, -5), new(-3, -10), new(4, -8), new(5, -5)), Vg.Darken(gold, 0.1f), Craft.L, 1.2f);
                for (var i = 0; i < 6; i++)
                    f.Arc(-3 + (i % 3 * 3.2f), -2 + (i / 3 * 3.4f), 2, 1.8f, -1.2f, 1.2f, Vg.Darken(gold, 0.34f), 0.8f);
                f.Circle(7, -1.4f, 1.5f, Craft.L);
                f.Circle(6.6f, -1.9f, 0.55f, Craft.White);
                f.Curve(-5, -3.4f, 0, -5, 5, -3.6f, Vg.Col(255, 250, 214), 1.1f);
                break;
            }

            case "figure_paissa":
                PaissaPainter.Draw(v.At(new Vector2(4, 1), 0.12f, 0.42f), PaissaPainter.Pose.Sing, t, false);
                break;
            case "figure_mermaid":
            {
                // Una sirena moogle tallada, con la cola enroscada en la roda.
                var tail = Vg.Col(94, 190, 180);
                v.Stroke(1, -4, 3, 10, -8, 22, Craft.L, 9, 0.9f);
                v.Stroke(1, -4, 3, 10, -8, 22, tail, 6.6f, 0.9f);
                for (var i = 0; i < 6; i++)
                    v.Arc(1.6f - (i * 0.8f), -1 + (i * 3.2f), 2, 1.4f, 0.2f, 2.9f, Vg.Darken(tail, 0.34f), 0.8f);
                v.Fan(new Vector2(-9, 24), Craft.Soft(new(-8, 20), new(-17, 22), new(-15, 29), new(-9, 26), new(-6, 32), new(-3, 25)), Vg.Lighten(tail, 0.2f), Craft.L, 1.2f);
                var b = v.At(new Vector2(4, -10), 0.3f);
                var cream = Vg.Col(255, 246, 232);
                b.Ellipse(0, 4, 5, 6, cream, Craft.L, 1.4f);
                b.Curve(2, 2, 8, 0, 11, -5, Craft.L, 4);
                b.Curve(2, 2, 8, 0, 11, -5, cream, 2.4f);
                foreach (var k in new[] { -1, 1 })
                    b.Tri(k * 2, -10, k * 6.4f, -9, k * 6, -14.6f, cream, Craft.L, 1.2f);
                b.Ellipse(0, -5, 7, 6, cream, Craft.L, 1.5f);
                b.Curve(1, -5.6f, 2.6f, -7, 4, -5.6f, Craft.L, 1);
                b.Ellipse(5.6f, -3.2f, 2, 1.5f, Vg.Col(246, 150, 160));
                b.Stroke(-4, -9, -12, -4, -8, 6, Vg.Col(222, 96, 84), 4, 0.4f);
                b.Star(-3.6f, -10, 3, Vg.Col(255, 210, 110), 0.3f);
                break;
            }

            case "figure_dragon":
            {
                var jade = Vg.Col(60, 166, 148);
                v.Stroke(-2, 8, 6, 0, 1, -12, Craft.L, 11, 0.7f);
                v.Stroke(-2, 8, 6, 0, 1, -12, jade, 8.4f, 0.7f);
                for (var i = 0; i < 4; i++)
                    v.Tri(-3.4f - (i * 0.1f), -9 + (i * 4.6f), -3 + (i * 0.6f), -5 + (i * 4.6f), -9, -10 + (i * 4.6f), Craft.Gold, Craft.L, 0.9f);
                var h = v.At(new Vector2(3, -16), 0.14f);
                foreach (var k in new[] { 0f, 4f })
                    h.Stroke(-3 - k, -4, -11 - k, -7, -13 - k, -15, Craft.Gold, 3, 0.2f);
                h.Fan(new Vector2(4, 0), Craft.Soft(new(-8, -5), new(2, -8), new(9, -5), new(18, -4.4f), new(19, 0.6f), new(8, 2.4f), new(-6, 5)), jade, Craft.L, 1.7f);
                h.Fan(new Vector2(6, 5), Craft.Soft(new(-4, 4), new(7, 3.6f), new(16, 4.6f), new(10, 8), new(-2, 8.4f)), Vg.Darken(jade, 0.16f), Craft.L, 1.4f);
                for (var i = 0; i < 4; i++)
                    h.Tri(7 + (i * 3), 1.6f, 9 + (i * 3), 1.4f, 8 + (i * 3), 4.4f, Craft.White);
                h.Circle(3, -3, 2.2f, Vg.Col(255, 226, 110), Craft.L, 1);
                h.Ellipse(3.5f, -3, 0.7f, 1.7f, Craft.L);
                h.Curve(17, -2.6f, 25, -5 + MathF.Sin(t * 2), 29, 2 + MathF.Sin(t * 2), Craft.Gold, 1.4f);
                h.Circle(16.6f, -2.6f, 0.8f, Craft.L);
                break;
            }
        }
    }

    // ---------------- Luces ----------------

    private static void Light(Vg v, string id, float t)
    {
        switch (id)
        {
            case "light_lantern" or "light_storm":
            {
                var storm = id == "light_storm";
                var glow = storm ? Vg.Col(150, 214, 255) : Vg.Col(255, 208, 110);
                var s = v.At(new Vector2(-53, -44), MathF.Sin(t * 1.7f) * 0.12f);
                v.Curve(-59, -26, -62, -52, -53, -50, Craft.L, 3.4f);
                v.Curve(-59, -26, -62, -52, -53, -50, Vg.Col(110, 104, 122), 1.8f);
                s.Soft(0, 8, 24, 24, glow, 0.55f + (0.1f * MathF.Sin(t * 7)), 0.1f);
                s.Line(0, -6, 0, 0, Craft.L, 1.4f);
                Craft.Round(s, -5, 0, 5, 3, 1.2f, Vg.Col(110, 104, 122), Craft.L, 1.2f);
                Craft.Round(s, -4.4f, 3, 4.4f, 14, 2, Vg.Lighten(glow, 0.35f), Craft.L, 1.3f);
                if (storm)
                    s.Poly(new Vector2[] { new(1.4f, 4), new(-2.6f, 9), new(-0.2f, 9), new(-1.6f, 13), new(2.8f, 7.6f), new(0.4f, 7.6f) }, Vg.Col(255, 236, 110), Craft.L, 0.7f);
                else
                    Craft.Flame(s, 0, 13, 4, 8, t, 3);
                Craft.Round(s, -5.4f, 14, 5.4f, 17, 1.2f, Vg.Col(110, 104, 122), Craft.L, 1.2f);
                s.Line(-3, 5, -3, 12, Craft.White, 0.9f);
                break;
            }

            case "light_fireflies":
                // Una guirnalda de tarros con luciérnagas, del palo a la proa.
                for (var i = 0; i < 6; i++)
                {
                    var k = (i + 0.7f) / 6.4f;
                    var q = Vector2.Lerp(new Vector2(MastX, MastTop + 8), new Vector2(66, -37), k) + new Vector2(0, MathF.Sin(k * MathF.PI) * 13);
                    var s = v.At(q, MathF.Sin((t * 1.6f) + i) * 0.16f);
                    var blink = 0.55f + (0.45f * MathF.Sin((t * 2.2f) + (i * 1.7f)));
                    s.Soft(0, 5, 11, 11, Vg.Col(222, 255, 130), 0.6f * blink, 0.1f);
                    s.Line(0, -3, 0, 1, Craft.L, 1);
                    Craft.Round(s, -2.8f, 1, 2.8f, 2.8f, 0.7f, Craft.Oak, Craft.L, 0.8f);
                    Craft.Round(s, -3.4f, 2.8f, 3.4f, 10, 2, Vg.Col(214, 240, 232, 170), Vg.Col(84, 110, 120), 0.9f);
                    s.Circle(MathF.Sin((t * 2) + i) * 1.6f, 6.4f + MathF.Cos((t * 1.7f) + i), 1.3f, Vg.Mix(Vg.Col(160, 190, 80), Vg.Col(250, 255, 170), blink));
                }

                for (var i = 0; i < 16; i++)
                {
                    static Vector2 On(float k) => Vector2.Lerp(new Vector2(MastX, MastTop + 8), new Vector2(66, -37), k) + new Vector2(0, (MathF.Sin(k * MathF.PI) * 13) - 3);
                    var (q0, q1) = (On(i / 16f), On((i + 1) / 16f));
                    v.Line(q0.X, q0.Y, q1.X, q1.Y, Vg.Col(96, 74, 60), 1.1f);
                }

                break;
        }
    }

    // ---------------- Cubierta ----------------

    private static void DeckBack(Vg v, BoatLook look, float t)
    {
        var s = v.At(new Vector2(-38, -24));
        switch (look.Deck)
        {
            case "deck_barrel":
            {
                Craft.Wood(s, -9, -20, 9, 4, Craft.Oak, 4, true, 1.6f);
                foreach (var y in new[] { -15f, -2f })
                    s.Rect(-9.4f, y, 9.4f, y + 2.8f, Vg.Col(116, 120, 140), Craft.L, 0.9f);
                s.Ellipse(0, -20, 8.6f, 2.8f, Vg.Lighten(Craft.Oak, 0.2f), Craft.L, 1.3f);
                foreach (var (x, y, col) in new[] { (-3.6f, -23f, Vg.Col(240, 96, 84)), (2.6f, -23.4f, Vg.Col(255, 176, 74)), (-0.4f, -26.4f, Vg.Col(158, 206, 96)) })
                {
                    s.Circle(x, y, 3.4f, col, Vg.Darken(col, 0.5f), 1);
                    s.Ellipse(x - 1.1f, y - 1.2f, 1, 0.7f, Craft.White);
                }

                break;
            }

            case "deck_flowers":
            {
                for (var i = 0; i < 9; i++)
                {
                    var x = -13 + (i * 3.3f);
                    var h = 13 + (GardenPainter.Rnd(i, 5) * 9);
                    var sway = MathF.Sin((t * 1.5f) + i) * 1.4f;
                    s.Curve(x * 0.7f, -3, x, -h * 0.6f, x + sway, -h, Vg.Col(96, 164, 86), 1.5f);
                    var col = (i % 3) switch { 0 => Vg.Col(255, 120, 142), 1 => Vg.Col(255, 206, 92), _ => Vg.Col(186, 142, 240) };
                    for (var k = 0; k < 5; k++)
                    {
                        var (sn, cs) = MathF.SinCos((k * MathF.Tau / 5) + i);
                        s.Ellipse(x + sway + (cs * 2.1f), -h + (sn * 2.1f), 1.7f, 1.7f, col, Vg.Darken(col, 0.35f), 0.5f);
                    }

                    s.Circle(x + sway, -h, 1.2f, Vg.Col(255, 244, 190));
                }

                Craft.Wood(s, -14, -6, 14, 4, Vg.Col(120, 170, 200), 1.6f, false, 1.5f);
                break;
            }

            case "deck_gull":
                Gull(s.At(new Vector2(2, -4), 0, 0.72f), t, false, false);
                break;
            case "deck_palm":
            {
                s.Stroke(0, -3, -3, -16, 3, -30, Craft.L, 6, 0.8f);
                s.Stroke(0, -3, -3, -16, 3, -30, Vg.Col(182, 134, 88), 4, 0.8f);
                for (var i = 0; i < 5; i++)
                    s.Line(-3.4f + (i * 0.6f), -7 - (i * 4.6f), 1 + (i * 0.6f), -8 - (i * 4.6f), Vg.Col(128, 86, 58), 1);
                for (var i = 0; i < 6; i++)
                {
                    var a = -MathF.PI + (i * MathF.PI / 5) + (MathF.Sin((t * 1.2f) + i) * 0.05f);
                    var (sn, cs) = MathF.SinCos(a);
                    MogPainter.Feather(s, new Vector2(3, -30), new Vector2(3 + (cs * 19), -31 + (sn * 9) + 5), 4.6f, i % 2 == 0 ? Vg.Col(96, 176, 92) : Vg.Col(126, 200, 104), Vg.Col(46, 92, 60), 1.1f);
                }

                s.Circle(1, -28, 2.4f, Vg.Col(150, 98, 62), Craft.L, 0.9f);
                s.Circle(5, -27.4f, 2.4f, Vg.Col(150, 98, 62), Craft.L, 0.9f);
                Craft.Pot(s, 0, 4, 7.4f, 5.4f, 9, Vg.Col(214, 116, 84), Craft.Linen);
                break;
            }

            case "deck_chest":
            {
                Craft.Wood(s, -13, -8, 13, 4, Craft.Oak, 1.6f, false, 1.6f);
                s.Fan(new Vector2(0, -20), Craft.Soft(new(-13, -13), new(-13, -22), new(0, -27), new(13, -22), new(13, -13)), Vg.Darken(Craft.Oak, 0.24f), Craft.L, 1.6f);
                for (var i = 0; i < 9; i++)
                {
                    var (x, y) = (-9.6f + (i % 5 * 4.8f) + (i / 5 * 2.2f), -10 - (i / 5 * 3.2f));
                    s.Ellipse(x, y, 3, 2.3f, Craft.Gold, Vg.Darken(Craft.Gold, 0.5f), 0.9f);
                    s.Ellipse(x - 0.8f, y - 0.7f, 1, 0.5f, Craft.White);
                }

                s.Poly(new Vector2[] { new(5, -17), new(8, -14), new(5, -10), new(2, -14) }, Vg.Col(110, 206, 236), Craft.L, 1);
                foreach (var x in new[] { -9f, 9f })
                    s.Rect(x - 1.6f, -8, x + 1.6f, 4, Craft.Gold, Craft.L, 0.9f);
                Craft.Block(s, -3, -7, 3, 0, 1, Craft.Gold, 1.1f);
                break;
            }
        }
    }

    private static void DeckFront(Vg v, BoatLook look, float t)
    {
        // Un salvavidas colgado de la borda, siempre.
        var q = Side(0.16f, 0.4f);
        v.Circle(q.X, q.Y, 6.6f, Craft.White, Craft.L, 1.4f);
        for (var i = 0; i < 4; i++)
            v.Arc(q.X, q.Y, 5, 5, (i * MathF.PI / 2) + 0.4f, (i * MathF.PI / 2) + 1.1f, Vg.Col(230, 76, 78), 3);
        v.Circle(q.X, q.Y, 3, PaintOf(look.Paint).Hull, Craft.L, 1);
        v.Arc(q.X, q.Y, 5.4f, 5.4f, 3.5f, 4.5f, Craft.White, 0.8f);
    }

    // ---------------- Gaviotas ----------------

    /// <summary>Una gaviota posada o volando; las de los piratas llevan pañuelo y parche.</summary>
    public static void Gull(Vg v, float t, bool fly, bool pirate)
    {
        var white = Vg.Col(252, 252, 255);
        var gray = Vg.Col(150, 164, 186);
        var beak = Vg.Col(255, 180, 62);
        if (!fly)
        {
            foreach (var x in new[] { -2f, 3f })
            {
                v.Line(x, -5, x, 0, Vg.Darken(beak, 0.3f), 2);
                v.Line(x - 2, 0.4f, x + 3, 0.4f, Vg.Darken(beak, 0.3f), 1.6f);
            }
        }

        var up = fly ? MathF.Sin(t * 11) : 0;
        if (fly)
            Wing(-1, Vg.Darken(gray, 0.16f));

        // Cola, cuerpo y cabeza.
        for (var i = 0; i < 3; i++)
            MogPainter.Feather(v, new Vector2(-9, -11), new Vector2(-21, -10 + (i * 2.6f)), 2.6f, i == 1 ? white : Vg.Darken(white, 0.1f), Craft.L, 1);
        v.Fan(new Vector2(0, -11), Craft.Soft(new(-13, -12), new(-6, -18), new(5, -19), new(11, -14), new(9, -7), new(0, -3.6f), new(-9, -6)), white, Craft.L, 1.7f);
        v.Soft(-1, -6, 9, 3, Vg.Col(140, 160, 200), 0.4f);
        for (var i = 0; i < 6; i++)
            v.Arc(-3 + (i % 3 * 4), -9 + (i / 3 * 2.6f), 1.8f, 1.4f, 0.4f, 2.7f, Vg.Col(196, 208, 226), 0.8f);
        v.Circle(10, -21, 7, white, Craft.L, 1.7f);
        v.Ellipse(6.6f, -15.4f, 5, 3, white);
        v.Poly(new Vector2[] { new(15.4f, -23), new(24.6f, -20), new(23.6f, -17.6f), new(15.6f, -18.4f) }, beak, Craft.L, 1.3f);
        v.Line(16, -20.4f, 23, -19.4f, Vg.Darken(beak, 0.4f), 0.9f);
        v.Circle(21.6f, -18.4f, 0.9f, Vg.Col(226, 72, 60));
        if (pirate)
        {
            var red = Vg.Col(214, 58, 66);
            v.Fan(new Vector2(9, -26), Craft.Soft(new(2.6f, -23.4f), new(4, -28), new(10, -29.4f), new(16, -26), new(17, -23.6f), new(9, -25)), red, Craft.L, 1.3f);
            foreach (var (x, y) in new[] { (7f, -26.6f), (11f, -27.2f), (14f, -25.4f) })
                v.Circle(x, y, 0.8f, Craft.White);
            MogPainter.Feather(v, new Vector2(3.4f, -24), new Vector2(-4, -21 + MathF.Sin(t * 6)), 2, red, Craft.L, 0.9f);
            v.Ellipse(12.4f, -21.4f, 2.5f, 2.3f, Vg.Col(44, 38, 52), Craft.L, 0.8f);
            v.Line(4, -23, 16, -23.6f, Vg.Col(44, 38, 52), 1);
        }
        else
        {
            v.Circle(12.4f, -22, 1.7f, Craft.L);
            v.Circle(11.9f, -22.5f, 0.6f, Craft.White);
            v.Ellipse(9.4f, -18, 1.9f, 1.1f, Vg.Col(255, 190, 180, 200));
        }

        Wing(1, gray);

        void Wing(int near, uint col)
        {
            var g = v.At(new Vector2(near > 0 ? -1 : 2, -14), fly ? -up * 0.62f * near : 0.1f);
            if (!fly)
            {
                for (var i = 0; i < 4; i++)
                    MogPainter.Feather(g, new Vector2(3, -1 + i), new Vector2(-15 + (i * 1.6f), 1 + (i * 2)), 3.4f, i == 0 ? Vg.Darken(col, 0.45f) : Vg.Lighten(col, i * 0.08f), Craft.L, 1.1f);
                return;
            }

            for (var i = 6; i >= 0; i--)
            {
                var a = i / 6f;
                var tip = new Vector2(-8 + (a * -9), -27 + (a * 17)) * new Vector2(1, 1);
                MogPainter.Feather(g, new Vector2(2 - (a * 5), 0), tip, 4, i < 2 ? Vg.Darken(col, 0.5f) : Vg.Lighten(col, 0.06f * i), Craft.L, 1.1f);
            }

            g.Fan(new Vector2(-1, -5), Craft.Soft(new(5, 1), new(3, -9), new(-3, -14), new(-6, -6), new(-6, 2)), Vg.Lighten(col, 0.16f), Craft.L, 1.2f);
        }
    }

    // ---------------- El barco pirata ----------------

    /// <summary>El barco de los piratas, que mira a la izquierda. <paramref name="hurt"/>, de 0 a 1, lo que se ha llevado; <paramref name="flash"/>, el último golpe.</summary>
    public static void PirateShip(Vg v, float t, float hurt, float flash, bool captain = true, float[]? guns = null, float aim = 0)
    {
        var hull = Vg.Mix(Vg.Col(112, 70, 60), Craft.White, flash * 0.4f);
        var dark = Vg.Darken(hull, 0.36f);
        var trim = Vg.Col(232, 184, 86);

        // Los palos y las velas negras.
        foreach (var (x, top, w) in new[] { (22f, -116f, 26f), (-16f, -134f, 32f) })
        {
            Craft.Wood(v, x - 3.4f, top, x + 3.4f, -30, Craft.Walnut, 2, true, 1.7f);
            for (var s = 0; s < 2; s++)
            {
                var (y0, h, half) = (top + 12 + (s * 42), 36f, w + (s * 5));
                const int cols = 9, rows = 6;
                Span<Vector2> pts = stackalloc Vector2[cols * rows];
                Span<uint> tone = stackalloc uint[cols * rows];
                Vector2 At(float a, float b) => new(x - half + (a * half * 2) - (MathF.Sin(b * MathF.PI * 0.9f) * MathF.Sin(a * MathF.PI) * 9), y0 + (b * h) + (MathF.Sin(a * MathF.PI) * 4 * b) + (MathF.Sin((t * 2.6f) + (a * 5) + s) * b));
                var sail = Vg.Col(66, 58, 76);
                for (var j = 0; j < rows; j++)
                {
                    for (var i = 0; i < cols; i++)
                    {
                        var (a, b) = (i / (cols - 1f), j / (rows - 1f));
                        pts[(j * cols) + i] = At(a, b);
                        tone[(j * cols) + i] = Vg.Lighten(sail, 0.2f - (b * 0.14f) + (MathF.Sin(a * 6) * 0.05f));
                    }
                }

                v.Sheet(cols, rows, pts, tone);
                Span<Vector2> edge = stackalloc Vector2[36];
                for (var i = 0; i < 9; i++)
                {
                    edge[i] = At(i / 9f, 0);
                    edge[9 + i] = At(1, i / 9f);
                    edge[18 + i] = At(1 - (i / 9f), 1);
                    edge[27 + i] = At(0, 1 - (i / 9f));
                }

                v.Outline(edge, Vg.Col(28, 22, 36), 1.8f);
                for (var k = 0; k < 14; k++)
                {
                    var (q0, q1) = (At(k / 14f, 0.93f), At((k + 0.55f) / 14f, 0.93f));
                    v.Line(q0.X, q0.Y, q1.X, q1.Y, Vg.Col(176, 160, 176), 0.9f);
                }

                v.Line(x - half - 3, y0, x + half + 3, y0, Craft.L, 5);
                v.Line(x - half - 3, y0, x + half + 3, y0, Craft.Oak, 3);
                if (s == 0 && x < 0)
                    Skull(v.At(At(0.5f, 0.52f), 0, 0.86f), Vg.Col(250, 246, 236), sail);

                // Rotos según van perdiendo las ganas.
                if (hurt > 0.3f + (s * 0.25f))
                {
                    var q = At(0.74f, 0.6f);
                    v.Fan(q, new Vector2[] { q + new Vector2(-4, -3), q + new Vector2(0, -5), q + new Vector2(5, -2), q + new Vector2(3, 3), q + new Vector2(-2, 5) }, Vg.Col(150, 190, 220), Vg.Col(28, 22, 36), 1.2f);
                }
            }

            v.Poly(new Vector2[] { new(x, top - 2), new(x + 20, top + 3 + (MathF.Sin(t * 5) * 2)), new(x, top + 9) }, Vg.Col(214, 58, 66), Craft.L, 1.3f);
        }

        // El casco, con su castillo de popa a la derecha.
        var side = new Vector2[] { new(-62, -36), new(-46, -26), new(18, -24), new(30, -44), new(58, -48), new(54, -6), new(42, 10), new(-34, 12), new(-50, 0) };
        v.Fan(new Vector2(0, -8), side, hull, Craft.L, 2.4f);
        for (var i = 1; i < 6; i++)
        {
            var y = -24 + (i * 6.2f);
            v.Curve(-54 + (i * 2.4f), y - 3, 0, y + 2, 53 - (i * 1.4f), y - 3, Vg.WithAlpha(dark, 0.9f), 1.3f);
            v.Curve(-54 + (i * 2.4f), y - 1.8f, 0, y + 3.2f, 53 - (i * 1.4f), y - 1.8f, Vg.WithAlpha(Vg.Lighten(hull, 0.4f), 0.35f), 0.8f);
        }

        v.Curve(-60, -35, -20, -22, 18, -24, Craft.L, 6);
        v.Curve(-60, -35, -20, -22, 18, -24, trim, 3.6f);
        v.Line(18, -24, 30, -44, Craft.L, 6);
        v.Line(18, -24, 30, -44, trim, 3.6f);
        v.Line(30, -44, 59, -48.6f, Craft.L, 6);
        v.Line(30, -44, 59, -48.6f, trim, 3.6f);
        Craft.Round(v, 36, -38, 50, -27, 2, Vg.Col(255, 206, 110), Craft.L, 1.5f);
        v.Line(43, -38, 43, -27, Craft.L, 1.2f);
        v.Line(36, -32.6f, 50, -32.6f, Craft.L, 1.2f);
        foreach (var x in new[] { -34f, -12f, 10f })
        {
            // Cañones.
            Craft.Round(v, x - 6, -14, x + 6, -4, 1.4f, Vg.Col(48, 32, 36), Craft.L, 1.3f);
            v.Line(x, -9, x - 11, -10, Craft.L, 7.4f);
            v.Line(x, -9, x - 11, -10, Vg.Col(96, 100, 118), 5);
            v.Line(x - 1, -10.6f, x - 10, -11.6f, Vg.Col(190, 196, 214), 1);
            if (aim > 0)
            {
                // Mecha encendida: va a salir la andanada.
                v.Soft(x - 11, -10, 13, 11, Vg.Col(255, 96, 60), aim * (0.55f + (0.35f * MathF.Sin(t * 22))));
                v.Circle(x - 11.4f, -10, 2.6f, Vg.Col(255, 226, 130, (int)(255 * aim)));
            }
        }

        if (guns != null)
            for (var i = 0; i < guns.Length; i++)
                Muzzle(v.At(new Vector2(-46 + (i * 22), -10)), guns[i], i);

        if (hurt > 0.5f)
        {
            foreach (var (x, y) in new[] { (28f, -8f), (-24f, 3f) })
            {
                Craft.Wood(v, x - 9, y - 3, x + 9, y + 1.4f, Craft.Oak, 0.8f, false, 1.1f);
                Craft.Wood(v.At(new Vector2(x, y), 0.5f), -8, -2, 8, 2, Vg.Lighten(Craft.Oak, 0.2f), 0.8f, false, 1.1f);
            }
        }

        // El mascarón: una raspa enorme.
        v.Stroke(-60, -33, -72, -36, -80, -46, Craft.L, 6, 0.4f);
        v.Stroke(-60, -33, -72, -36, -80, -46, Craft.Linen, 3.6f, 0.4f);
        for (var i = 0; i < 3; i++)
            v.Line(-67 - (i * 4), -40 - (i * 2.6f), -63 - (i * 4), -31 - (i * 3), Craft.Linen, 1.8f);

        // La tripulación: gaviotas, y el capitán con su sombrero.
        Gull(v.At(new Vector2(-32, -29), 0, 0.62f), t, false, true);
        var cap = v.At(new Vector2(4, -26), MathF.Sin(t * 3) * 0.04f, 0.95f);
        if (captain)
            Captain(cap, t, hurt);
    }

    /// <summary>El capitán Picofino: una gaviota gorda, con casaca y tricornio, que mira a la izquierda.</summary>
    public static void Captain(Vg v, float t, float hurt, float? sword = null, bool dizzy = false, bool hatOn = true)
    {
        var white = Vg.Col(252, 252, 255);
        var coat = Vg.Col(170, 44, 60);
        var beak = Vg.Col(255, 176, 58);
        // Patas palmeadas, cola y casaca con solapas, charreteras y fajín.
        foreach (var s in new[] { -1, 1 })
            v.Fan(new Vector2((s * 4) - 1, 1), new Vector2[] { new((s * 4) - 6, 3), new((s * 4) - 1.4f, -1), new((s * 4) + 3, 3) }, beak, Craft.L, 1.1f);
        for (var i = 0; i < 3; i++)
            MogPainter.Feather(v, new Vector2(8, -5), new Vector2(19 - i, -5 + (i * 3.4f)), 3, Vg.Mix(white, Vg.Col(150, 160, 190), 0.4f), Craft.L, 1);
        v.Fan(new Vector2(0, -13), Craft.Soft(new(-10, 1), new(-13, -12), new(-7, -24), new(7, -24), new(13, -12), new(11, 1), new(4, -1), new(-2, 1.6f)), coat, Craft.L, 1.8f);
        v.Soft(-7, -14, 5, 9, Vg.Lighten(coat, 0.35f), 0.7f, 0.1f);
        v.Fan(new Vector2(-2.4f, -13), Craft.Soft(new(-6, -1), new(-8, -13), new(-3.4f, -22.6f), new(2.4f, -22.6f), new(2.6f, -1)), white, Vg.Darken(coat, 0.3f), 1);
        for (var i = 0; i < 3; i++)
        {
            v.Curve(-6 + i, -19 + (i * 3.2f), -4 + i, -17.4f + (i * 3.2f), -2 + i, -19 + (i * 3.2f), Vg.Col(196, 206, 226), 1);
        }

        v.Poly(new Vector2[] { new(-8.6f, -9), new(3, -8), new(3, -4.6f), new(-8, -5.4f) }, Vg.Col(56, 92, 150), Craft.L, 1);
        Craft.Round(v, -5.4f, -9.4f, -1.6f, -4.4f, 0.8f, Craft.Gold, Craft.L, 0.9f);
        v.Poly(new Vector2[] { new(3, -23), new(8, -20), new(5.4f, -14), new(2.8f, -10) }, Vg.Lighten(coat, 0.16f), Craft.L, 1);
        v.Curve(7.4f, -19.6f, 5.4f, -14, 3.4f, -10.8f, Craft.Gold, 0.9f);
        for (var i = 0; i < 3; i++)
            v.Circle(6.4f, -11.4f + (i * 4), 1.2f, Craft.Gold, Craft.L, 0.6f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 8.4f, -21.4f, 4, 2, Craft.Gold, Craft.L, 0.9f);
            for (var i = 0; i < 4; i++)
                v.Line((s * 8.4f) - 3 + (i * 2), -20.4f, (s * 8.4f) - 3 + (i * 2), -17.6f, Vg.Darken(Craft.Gold, 0.12f), 1.1f);
        }

        v.Circle(0, -30, 9, white, Craft.L, 1.8f);
        v.Soft(4, -26, 5, 4, Vg.Col(176, 190, 220), 0.7f, 0.1f);
        for (var i = 0; i < 3; i++)
            MogPainter.Feather(v, new Vector2(5, -27 + (i * 2)), new Vector2(11 - i, -25 + (i * 3)), 2.4f, white, Craft.L, 0.8f);
        v.Circle(-2, -26.6f, 1.8f, Vg.Col(255, 170, 170, 170));
        v.Poly(new Vector2[] { new(-6.4f, -32.6f), new(-20, -29), new(-19, -25.4f), new(-6.6f, -26) }, beak, Craft.L, 1.5f);
        v.Line(-7, -29.4f, -18.6f, -27.6f, Vg.Darken(beak, 0.42f), 1);
        v.Ellipse(-3.4f, -32, 3, 2.8f, Vg.Col(40, 34, 48), Craft.L, 0.9f);
        v.Line(7, -36, -8, -33, Vg.Col(40, 34, 48), 1.2f);
        if (hurt > 0.6f)
            v.Ellipse(5.4f, -31 + (MathF.Abs(MathF.Sin(t * 4)) * 5), 1.4f, 2.2f, Vg.Col(130, 206, 250));

        if (dizzy)
        {
            // El ojo bueno le da vueltas.
            v.Circle(2.6f, -32.4f, 3.3f, white, Craft.L, 0.9f);
            for (var i = 0; i < 10; i++)
            {
                var (a0, a1) = ((t * 7) + (i * 0.9f), (t * 7) + ((i + 1) * 0.9f));
                v.Line(2.6f + (MathF.Cos(a0) * i * 0.27f), -32.4f + (MathF.Sin(a0) * i * 0.27f), 2.6f + (MathF.Cos(a1) * (i + 1) * 0.27f), -32.4f + (MathF.Sin(a1) * (i + 1) * 0.27f), Craft.L, 0.8f);
            }
        }

        // El tricornio con su pluma.
        if (hatOn)
            CaptainHat(dizzy ? v.At(new Vector2(3, -38), 0.24f + (MathF.Sin(t * 6) * 0.1f)).At(new Vector2(-1, 38)) : v, t);

        // El sable en alto.
        var arm = v.At(new Vector2(-9, -14), sword ?? (-0.4f + (MathF.Sin(t * 3.4f) * 0.14f)));
        arm.Line(0, 0, -9, -4, Craft.L, 5);
        arm.Line(0, 0, -9, -4, coat, 3);
        arm.Stroke(-10, -5, -21, -11, -23, -25, Craft.L, 4.4f, 0.3f);
        arm.Stroke(-10, -5, -21, -11, -23, -25, Vg.Col(216, 224, 240), 2.6f, 0.3f);
        arm.Line(-12.6f, -1.6f, -7.6f, -8.4f, Craft.Gold, 2.4f);
    }
}
