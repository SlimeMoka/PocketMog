using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;
using static PocketMog.UI.GardenPainter;

namespace PocketMog.UI;

/// <summary>Las comidas y bebidas de la despensa. Todas caben en un cuadro de -16 a 16 centrado en (0,0).</summary>
public static partial class ItemPainter
{
    private static readonly uint Cream = Vg.Col(255, 246, 226);
    private static readonly uint China = Vg.Col(250, 250, 255);
    private static readonly uint Herb = Vg.Col(112, 190, 84);
    private static readonly uint Choco = Vg.Col(116, 68, 46);
    private static readonly uint Red = Vg.Col(234, 70, 74);

    // ---------------- Piezas ----------------

    /// <summary>Vapor: dos hilos ondulados que suben y se deshacen.</summary>
    private static void Steam(Vg v, float x, float y, float time)
    {
        for (var i = 0; i < 3; i++)
        {
            var f = ((time * 0.45f) + (i / 3f)) % 1;
            var a = MathF.Sin(f * MathF.PI);
            var bx = x + ((i - 1) * 5) + (MathF.Sin(time + (i * 2)) * 0.8f);
            var by = y - (f * 5);
            var s = MathF.Sin((time * 1.4f) + (i * 2.3f)) * 2.4f;
            v.Curve(bx, by, bx + s + 1.4f, by - 2.4f, bx, by - 4.6f, Vg.Col(255, 255, 255, (int)(200 * a)), 1.7f);
            v.Curve(bx, by - 4.6f, bx - s - 1.4f, by - 6.6f, bx + (s * 0.3f), by - 8.8f, Vg.Col(255, 255, 255, (int)(140 * a)), 1.2f);
        }
    }

    /// <summary>Plato llano visto un poco desde arriba, con su cenefa.</summary>
    private static void Dishware(Vg v, float y, float rx, uint col, uint trim = 0)
    {
        v.Ellipse(0, y + 1.7f, rx * 0.8f, 3.4f, Vg.Col(40, 24, 36, 50));
        v.Ellipse(0, y + 0.8f, rx, rx * 0.36f, Vg.Darken(col, 0.2f), L, 1.4f);
        v.Ellipse(0, y, rx - 0.4f, rx * 0.34f, col);
        if (trim != 0)
            v.Ellipse(0, y, rx * 0.86f, rx * 0.28f, 0, trim, 0.9f);
        v.Ellipse(0, y + 0.3f, rx * 0.7f, rx * 0.2f, Vg.Darken(col, 0.07f));
        v.Arc(0, y, rx * 0.93f, rx * 0.31f, 3.4f, 4.5f, White, 1);
    }

    /// <summary>Cuenco con el caldo dentro. Después de los tropezones se llama a <see cref="Broth"/> para que queden medio hundidos.</summary>
    private static void Basin(Vg v, float y, float rx, float h, uint col, uint soup)
    {
        v.Ellipse(0, y + h + 0.6f, rx * 0.66f, 2.4f, Vg.Col(40, 24, 36, 50));
        v.Poly(new Vector2[] { new(-rx * 0.42f, y + h - 2), new(rx * 0.42f, y + h - 2), new(rx * 0.48f, y + h + 0.8f), new(-rx * 0.48f, y + h + 0.8f) }, Vg.Darken(col, 0.22f), L, 1.2f);
        Skin(v, col, 1.5f, new(-rx, y), new(-rx * 0.4f, y + (rx * 0.12f)), new(rx * 0.4f, y + (rx * 0.12f)), new(rx, y), new(rx * 0.92f, y + (h * 0.44f)), new(rx * 0.62f, y + (h * 0.86f)), new(0, y + h), new(-rx * 0.62f, y + (h * 0.86f)), new(-rx * 0.92f, y + (h * 0.44f)));
        v.Curve(-rx * 0.84f, y + (h * 0.36f), -rx * 0.72f, y + (h * 0.66f), -rx * 0.46f, y + (h * 0.84f), Vg.WithAlpha(White, 0.65f), 1.3f);
        v.Ellipse(0, y, rx, rx * 0.3f, Vg.Lighten(col, 0.3f), L, 1.4f);
        v.Ellipse(0, y + 0.5f, rx * 0.86f, rx * 0.225f, Vg.Darken(soup, 0.24f));
        v.Ellipse(0, y + 0.9f, rx * 0.84f, rx * 0.2f, soup);
    }

    /// <summary>El caldo de delante, que tapa la base de los tropezones, con sus reflejos.</summary>
    private static void Broth(Vg v, float y, float rx, uint soup)
    {
        Span<Vector2> p = stackalloc Vector2[16];
        for (var i = 0; i < 9; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.PI / 8);
            p[i] = new Vector2(c * rx * 0.84f, y + 0.9f + (s * rx * 0.2f));
        }

        for (var i = 0; i < 7; i++)
            p[9 + i] = new Vector2((-0.72f + (i * 0.24f)) * rx, y + 1.5f + (i % 2 * 0.5f));
        v.Fan(new Vector2(0, y + 2), p, soup);
        v.Curve(-rx * 0.5f, y + (rx * 0.13f), 0, y + (rx * 0.2f), rx * 0.4f, y + (rx * 0.14f), Vg.Lighten(soup, 0.4f), 0.9f);
        v.Circle(rx * 0.56f, y + 1.8f, 0.7f, Vg.Lighten(soup, 0.55f));
        v.Circle(-rx * 0.62f, y + 1.6f, 0.5f, Vg.Lighten(soup, 0.55f));
    }

    /// <summary>Rodaja de cítrico: corteza, blanco y gajos.</summary>
    private static void Wheel(Vg v, float x, float y, float r, uint rind, uint flesh, float turn = 0, float flat = 1)
    {
        v.Ellipse(x, y, r, r * flat, rind, L, MathF.Max(0.8f, r * 0.2f));
        v.Ellipse(x, y, r * 0.8f, r * 0.8f * flat, Vg.Lighten(rind, 0.75f));
        for (var i = 0; i < 6; i++)
        {
            var a = turn + (i * MathF.Tau / 6);
            var (s0, c0) = MathF.SinCos(a - 0.42f);
            var (s1, c1) = MathF.SinCos(a);
            var (s2, c2) = MathF.SinCos(a + 0.42f);
            var (o, q) = (r * 0.7f, r * 0.14f);
            v.Poly(new Vector2[] { new(x + (c1 * q), y + (s1 * q * flat)), new(x + (c0 * o), y + (s0 * o * flat)), new(x + (c1 * o * 1.04f), y + (s1 * o * 1.04f * flat)), new(x + (c2 * o), y + (s2 * o * flat)) }, flesh);
        }
    }

    /// <summary>Rodaja de tomate con sus huecos de semillas.</summary>
    private static void Slice(Vg v, float x, float y, float r, float flat, uint col)
    {
        v.Ellipse(x, y + (r * 0.16f), r, r * flat, Vg.Darken(col, 0.26f), L, MathF.Max(0.8f, r * 0.2f));
        v.Ellipse(x, y, r * 0.94f, r * flat * 0.92f, Vg.Lighten(col, 0.12f));
        for (var i = 0; i < 4; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.PI / 2) + 0.7f);
            v.Ellipse(x + (c * r * 0.46f), y + (s * r * 0.46f * flat), r * 0.26f, r * 0.24f * flat, Vg.Mix(col, Vg.Col(255, 176, 110), 0.55f));
            v.Circle(x + (c * r * 0.46f), y + (s * r * 0.46f * flat), r * 0.08f, Vg.Col(255, 238, 180));
        }
    }

    /// <summary>Moneda de verdura (zanahoria, pepino, calabacín, rábano): borde de un color y centro de otro.</summary>
    private static void Coin(Vg v, float x, float y, float r, uint edge, uint inside, float flat = 0.6f, bool seeds = false)
    {
        v.Ellipse(x, y + (r * 0.22f), r, r * flat, Vg.Darken(edge, 0.2f), L, MathF.Max(0.7f, r * 0.24f));
        v.Ellipse(x, y, r * 0.95f, r * flat * 0.92f, edge);
        v.Ellipse(x, y, r * 0.72f, r * flat * 0.7f, inside);
        if (seeds)
        {
            for (var i = 0; i < 5; i++)
            {
                var (s, c) = MathF.SinCos(i * MathF.Tau / 5);
                v.Circle(x + (c * r * 0.38f), y + (s * r * 0.38f * flat), r * 0.09f, Vg.Mix(edge, inside, 0.4f));
            }
        }
        else
        {
            v.Ellipse(x, y, r * 0.24f, r * 0.24f * flat, Vg.Mix(edge, inside, 0.5f));
        }
    }

    /// <summary>Mata rizada de lechuga u otra verdura de hoja.</summary>
    private static void Greens(Vg v, float x, float y, float r, uint col, float seed = 0)
    {
        Span<Vector2> p = stackalloc Vector2[18];
        for (var i = 0; i < p.Length; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / p.Length);
            var k = r * (i % 2 == 0 ? 1.04f : 0.84f) * (1 + (MathF.Sin((i * 1.9f) + seed) * 0.08f));
            p[i] = new Vector2(x + (c * k), y + (s * k * 0.82f));
        }

        v.Fan(new Vector2(x, y), p, col, L, 1.1f);
        v.Ellipse(x - (r * 0.05f), y - (r * 0.06f), r * 0.7f, r * 0.54f, Vg.Lighten(col, 0.26f));
        for (var i = -1; i <= 1; i++)
            v.Curve(x, y + (r * 0.5f), x + (i * r * 0.24f), y, x + (i * r * 0.52f), y - (r * 0.44f), Vg.Lighten(col, 0.62f), 0.8f);
    }

    /// <summary>Trocito de tubérculo o carne: un dado redondeado con su cara de arriba más clara.</summary>
    private static void Chunk(Vg v, float x, float y, float r, uint col, float turn = 0)
    {
        var c = v.At(new Vector2(x, y), turn);
        Round(c, -r, -r * 0.8f, r, r * 0.8f, r * 0.36f, Vg.Darken(col, 0.16f), L, 1);
        Round(c, -r * 0.84f, -r * 0.7f, r * 0.8f, r * 0.24f, r * 0.3f, col);
        c.Line(-r * 0.5f, -r * 0.44f, r * 0.1f, -r * 0.44f, Vg.Lighten(col, 0.55f), 0.8f);
    }

    /// <summary>Huevo duro partido.</summary>
    private static void Egg(Vg v, float x, float y, float r, float turn = 0)
    {
        var c = v.At(new Vector2(x, y), turn);
        c.Ellipse(0, 0, r, r * 0.78f, White, L, 1);
        c.Ellipse(r * 0.08f, r * 0.02f, r * 0.52f, r * 0.46f, Vg.Col(255, 176, 52));
        c.Ellipse(-r * 0.06f, -r * 0.1f, r * 0.2f, r * 0.14f, Vg.Col(255, 226, 130));
    }

    /// <summary>Taza con asa: cuerpo, borde y bebida.</summary>
    private static void Mug(Vg v, float w, float top, float bottom, uint col, uint drink, int handle = 1)
    {
        var mid = (top + bottom) / 2;
        if (handle != 0)
        {
            v.Arc(handle * (w - 0.6f), mid - 0.6f, 5, 4.8f, handle > 0 ? -1.5f : 1.64f, handle > 0 ? 1.5f : 4.64f, L, 4.4f);
            v.Arc(handle * (w - 0.6f), mid - 0.6f, 5, 4.8f, handle > 0 ? -1.5f : 1.64f, handle > 0 ? 1.5f : 4.64f, Vg.Darken(col, 0.08f), 2.2f);
        }

        Skin(v, col, 1.5f, new(-w, top), new(-w * 0.4f, top + 1.4f), new(w * 0.4f, top + 1.4f), new(w, top), new(w * 0.98f, mid), new(w * 0.74f, bottom - 1), new(w * 0.4f, bottom), new(-w * 0.4f, bottom), new(-w * 0.74f, bottom - 1), new(-w * 0.98f, mid));
        v.Line(-w * 0.78f, top + 4, -w * 0.7f, bottom - 4.4f, Vg.WithAlpha(White, 0.75f), 1.5f);
        v.Ellipse(0, top, w, w * 0.32f, Vg.Lighten(col, 0.4f), L, 1.3f);
        v.Ellipse(0, top + 0.5f, w * 0.84f, w * 0.235f, Vg.Darken(drink, 0.2f));
        v.Ellipse(0, top + 0.8f, w * 0.8f, w * 0.2f, drink);
        v.Arc(0, top + 0.6f, w * 0.66f, w * 0.14f, 3.5f, 4.7f, Vg.Lighten(drink, 0.5f), 0.9f);
    }

    /// <summary>Palillos cruzados sobre el cuenco.</summary>
    private static void Chopsticks(Vg v, float x0, float y0, float x1, float y1, uint col)
    {
        for (var i = 0; i < 2; i++)
        {
            var o = i * 2.6f;
            v.Line(x0 + o, y0 + (o * 0.4f), x1 + (o * 0.5f), y1 + o, L, 2.7f);
            v.Line(x0 + o, y0 + (o * 0.4f), x1 + (o * 0.5f), y1 + o, col, 1.4f);
            v.Line(x1 + (o * 0.5f), y1 + o, x1 + (o * 0.5f) + ((x0 - x1) * 0.18f), y1 + o + ((y0 - y1) * 0.18f), Gold, 1.4f);
        }
    }

    /// <summary>Pescado ya cocinado, de lado y mirando a la izquierda (de -15 a 15).</summary>
    private static void Cooked(Vg v, uint col, bool grill)
    {
        var belly = Vg.Lighten(col, 0.5f);
        Skin(v, Vg.Darken(col, 0.14f), 1.2f, new(9, 0), new(12.6f, -4), new(16, -6), new(14.6f, 0), new(16, 5.4f), new(12.4f, 3.8f));
        Skin(v, Vg.Darken(col, 0.18f), 1.1f, new(-4, -4), new(0, -8.4f), new(5, -7.4f), new(6, -3.4f));
        Skin(v, col, 1.4f, new(-15, 0.6f), new(-11, -4), new(-4, -6), new(4, -4.6f), new(11, -0.8f), new(11, 0.8f), new(4, 4.4f), new(-4, 5.6f), new(-11, 4.4f));
        v.Curve(-11, 3, -2, 5.4f, 7, 2, belly, 2.6f);
        v.Curve(-7.4f, -4, -5.4f, 0, -7.6f, 4, Vg.Darken(col, 0.4f), 1.1f);
        for (var i = 0; i < 6; i++)
            v.Arc(-3.4f + ((i % 3) * 3.7f), -2 + ((i / 3) * 2.6f), 1.4f, 1.2f, -1.3f, 1.3f, Vg.Darken(col, 0.24f), 0.8f);
        if (grill)
        {
            for (var i = 0; i < 3; i++)
                v.Line(-3.6f + (i * 4), -4.4f + (i * 0.6f), -5 + (i * 4), 3.4f - (i * 0.4f), Vg.Col(112, 60, 40, 210), 1.3f);
        }

        v.Circle(-11, -0.6f, 1.7f, White, L, 0.9f);
        v.Circle(-11.2f, -0.5f, 0.8f, L);
        v.Curve(-14.6f, 1.4f, -13.4f, 2.2f, -12.2f, 1.8f, L, 0.9f);
        v.Curve(-9, -4, -3, -5.6f, 3, -3.6f, Vg.WithAlpha(White, 0.7f), 1);
    }

    /// <summary>Fresa entera con sus pepitas.</summary>
    private static void Strawberry(Vg v, float x, float y, float r, uint col = 0)
    {
        col = col == 0 ? Red : col;
        Skin(v, col, MathF.Max(0.9f, r * 0.26f), new(x - r, y - (r * 0.3f)), new(x - (r * 0.4f), y - (r * 0.8f)), new(x + (r * 0.4f), y - (r * 0.8f)), new(x + r, y - (r * 0.3f)), new(x + (r * 0.56f), y + (r * 0.62f)), new(x, y + (r * 1.2f)), new(x - (r * 0.56f), y + (r * 0.62f)));
        foreach (var (a, b) in new[] { (-0.4f, -0.1f), (0.36f, -0.12f), (0f, 0.36f) })
            v.Ellipse(x + (a * r), y + (b * r), r * 0.1f, r * 0.16f, Vg.Col(255, 232, 140));
        for (var i = -1; i <= 1; i++)
            MogPainter.Feather(v, new Vector2(x, y - (r * 0.6f)), new Vector2(x + (i * r * 0.8f), y - (r * (1.24f - (MathF.Abs(i) * 0.5f)))), r * 0.24f, Herb, L, 0.7f);
    }

    /// <summary>Copo de nata montada.</summary>
    private static void Whip(Vg v, float x, float y, float r, uint col = 0)
    {
        col = col == 0 ? Cream : col;
        v.Ellipse(x, y, r, r * 0.52f, Vg.Darken(col, 0.08f), L, 1);
        v.Ellipse(x + (r * 0.08f), y - (r * 0.46f), r * 0.72f, r * 0.42f, Vg.Darken(col, 0.04f), L, 1);
        v.Ellipse(x, y - (r * 0.24f), r * 0.76f, r * 0.3f, col);
        Skin(v, col, 1, new(x - (r * 0.42f), y - (r * 0.74f)), new(x - (r * 0.12f), y - (r * 1.2f)), new(x + (r * 0.24f), y - (r * 1.6f)), new(x + (r * 0.34f), y - (r * 1.1f)), new(x + (r * 0.44f), y - (r * 0.74f)), new(x, y - (r * 0.6f)));
    }

    /// <summary>Cereza con su rabito.</summary>
    private static void Cherry(Vg v, float x, float y, float r)
    {
        v.Curve(x, y - (r * 0.6f), x + (r * 0.2f), y - (r * 2), x + (r * 1.5f), y - (r * 2.5f), L, 1.2f);
        Berry(v, x, y, r, Vg.Col(226, 42, 70));
    }

    /// <summary>La nuez kupo entera: cuerpo, cascabillo con escamas y rabito.</summary>
    private static void Kernel(Vg v, uint shell, uint cap)
    {
        MogPainter.Solid(v, new Vector2(0, 2), Soft(new(-10.4f, -5), new(0, -6.4f), new(10.4f, -5), new(10.8f, 2), new(8, 9), new(3, 12.8f), new(0, 14.8f), new(-3, 12.8f), new(-8, 9), new(-10.8f, 2)), shell, Vg.Darken(shell, 0.24f), L, 1.6f, 0.9f, -0.6f, -0.6f);
        v.Curve(-7, 0, -7.2f, 5, -3.6f, 9.4f, Vg.Lighten(shell, 0.6f), 2.3f);
        v.Curve(0.6f, -2, 2.4f, 5, 0.8f, 12, Vg.Darken(shell, 0.2f), 1);
        v.Curve(4.6f, -2, 7, 4, 4, 9.6f, Vg.Darken(shell, 0.2f), 1);
        MogPainter.Solid(v, new Vector2(0, -7), Soft(new(-12.2f, -4.4f), new(-10.4f, -9), new(-5, -12), new(0, -12.8f), new(5, -12), new(10.4f, -9), new(12.2f, -4.4f), new(6, -3), new(0, -2.4f), new(-6, -3)), cap, Vg.Darken(cap, 0.26f), L, 1.6f, 0.9f, -0.4f, -0.7f);
        for (var row = 0; row < 3; row++)
        {
            for (var i = -2; i <= 2; i++)
            {
                var x = (i * 4.2f) + ((row % 2) * 2.1f);
                if (MathF.Abs(x) < 9.8f - (row * 2.2f))
                    v.Arc(x, -5.8f - (row * 2.4f), 2.1f, 1.8f, 0.2f, MathF.PI - 0.2f, Vg.Lighten(cap, 0.34f), 1);
            }
        }

        v.Curve(0, -12.4f, 0.4f, -14.6f, 2.6f, -16, L, 3.2f);
        v.Curve(0, -12.4f, 0.4f, -14.6f, 2.4f, -15.8f, Vg.Lighten(cap, 0.2f), 1.6f);
    }

    /// <summary>Rayo amarillo de las cosas que dan energía.</summary>
    private static void Bolt(Vg v, float x, float y, float k, uint col, uint line = 0)
    {
        Vector2 P(float a, float b) => new(x + (a * k), y + (b * k));
        var pts = new[] { P(1.4f, -6), P(-3.4f, 1), P(-0.6f, 1), P(-1.6f, 6), P(3.4f, -1.4f), P(0.6f, -1.4f) };
        v.Fan(P(0, 0), pts, col, line == 0 ? L : line, 1);
    }

    /// <summary>Estrella gordita de puntas redondeadas, con volumen.</summary>
    private static void SoftStar(Vg v, float x, float y, float r, uint col, uint line, float thick)
    {
        var pts = new Vector2[10];
        for (var i = 0; i < 10; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.PI / 5) - (MathF.PI / 2));
            pts[i] = new Vector2(x + (c * r * (i % 2 == 0 ? 1 : 0.58f)), y + (s * r * (i % 2 == 0 ? 1 : 0.58f)));
        }

        MogPainter.Solid(v, new Vector2(x, y), Soft(pts), col, Vg.Darken(col, 0.18f), line, thick, 0.88f, -0.3f, -0.4f);
    }

    /// <summary>Envoltorio con las puntas en zigzag, tumbado y centrado (medio ancho <paramref name="w"/>).</summary>
    private static void Wrapper(Vg v, float x0, float x1, float h, uint col, bool left, bool right)
    {
        Block(v, x0, -h, x1, h, 1.4f, col, 1.4f, false);
        v.Line(x0 + 1.6f, -h + 1.8f, x1 - 1.6f, -h + 1.8f, Vg.Lighten(col, 0.55f), 1.2f);
        foreach (var (on, x, s) in new[] { (left, x0, -1), (right, x1, 1) })
        {
            if (!on)
                continue;
            Span<Vector2> z = stackalloc Vector2[8];
            z[0] = new Vector2(x, -h);
            for (var i = 0; i < 6; i++)
                z[i + 1] = new Vector2(x + (s * (i % 2 == 0 ? 3.4f : 2)), -h + (i * h * 0.4f));
            z[7] = new Vector2(x, h);
            v.Fan(new Vector2(x + s, 0), z, Vg.Darken(col, 0.14f), L, 1.1f);
            v.Line(x + (s * 0.8f), -h + 1.6f, x + (s * 0.8f), h - 1.6f, Vg.Darken(col, 0.3f), 0.8f);
        }
    }

    // ---------------- Comidas ----------------

    public static void Food(Vg v, string id, float time)
    {
        if (id.StartsWith("crop:", StringComparison.Ordinal))
        {
            var c = v;
            c.Scale *= 0.8f;
            Produce(c, id[5..], time);
            return;
        }

        if (CookingCatalog.OfDish(id) is { } recipe)
        {
            Dish(v, recipe, time);
            return;
        }

        switch (id)
        {
            case "kupo_nut":
                Kernel(v, Vg.Col(202, 136, 80), Vg.Col(134, 86, 52));
                Sprig(v, 0.8f, -13.4f, 8.6f, 0.1f, Herb);
                break;

            case "apple":
            {
                var skin = Vg.Col(232, 58, 62);
                Skin(v, skin, 1.6f, new(0, -7.4f), new(5.4f, -9.8f), new(11.4f, -7), new(13, 0), new(10, 8.6f), new(4.4f, 13.4f), new(0, 12), new(-4.4f, 13.4f), new(-10, 8.6f), new(-13, 0), new(-11.4f, -7), new(-5.4f, -9.8f));
                v.Ellipse(4.6f, 4, 4.6f, 6, Vg.Col(255, 150, 90, 70));
                for (var i = 0; i < 9; i++)
                    v.Circle(MathF.Sin(i * 2.4f) * (3 + i), 2 + (MathF.Cos(i * 2.4f) * (2 + (i * 0.7f))), 0.5f, Vg.Col(255, 206, 150, 220));
                v.Curve(-4, -7.6f, 0, -4.4f, 4, -7.6f, Vg.Darken(skin, 0.4f), 1.5f);
                v.Curve(-9.4f, 1.6f, -10, -3.6f, -6.6f, -6, Vg.Col(255, 226, 220), 2.2f);
                v.Circle(-8.6f, 4.4f, 0.9f, Vg.Col(255, 226, 220));
                GardenPainter.Stem(v, 0, -6.4f, Herb, 1.5f);
                break;
            }

            case "carrot":
                foreach (var (x, a) in new[] { (-3.4f, -0.4f), (3.4f, 0.4f) })
                {
                    var c = v.At(new Vector2(x, 0), a, 0.92f);
                    Produce(c, "coerthas_carrot", time);
                }

                MogPainter.Ribbon(v, 0, 3.4f, 0.62f, Vg.Col(94, 160, 236), L);
                break;

            case "bread":
            {
                var crust = Vg.Col(222, 156, 84);
                var b = v.At(Vector2.Zero, -0.28f);
                Skin(b, crust, 1.6f, new(-15, 3), new(-13, -4), new(-6, -7.6f), new(2, -8.2f), new(10, -6.4f), new(15, -1), new(14, 5), new(8, 8.4f), new(-4, 9), new(-12, 7.6f));
                for (var i = 0; i < 4; i++)
                {
                    var x = -9.4f + (i * 6.2f);
                    Skin(b, Vg.Col(255, 226, 170), 0.9f, new(x - 1.2f, 2.6f), new(x + 0.2f, -2.8f), new(x + 2.8f, -6), new(x + 2.6f, -2), new(x + 1, 2.4f));
                    b.Curve(x - 0.2f, 1.2f, x + 1.2f, -2.4f, x + 2.4f, -4.4f, Vg.Col(240, 194, 126), 0.8f);
                }

                for (var i = 0; i < 12; i++)
                    b.Circle(-11 + (i * 2), 5 + (MathF.Sin(i * 2.7f) * 2), 0.5f, Vg.Col(255, 246, 226, 220));
                b.Curve(-12, -2, -9, -5.6f, -4, -6.6f, Vg.Lighten(crust, 0.6f), 1.2f);

                // Una espiga al lado.
                v.Curve(4, 14, 9, 11, 13, 4, L, 2);
                v.Curve(4, 14, 9, 11, 13, 4, Vg.Col(214, 172, 80), 1);
                for (var i = 0; i < 6; i++)
                {
                    var p = new Vector2(9.4f + ((i / 2) * 1.5f), 10.2f - ((i / 2) * 2.4f));
                    MogPainter.Feather(v, p, p + (i % 2 == 0 ? new Vector2(-1.6f, -4) : new Vector2(4, -1.4f)), 1.3f, Vg.Col(250, 206, 104), L, 0.7f);
                }

                break;
            }

            case "milk":
            {
                var blue = Vg.Col(108, 168, 236);
                v.Ellipse(0, 14.6f, 11, 2, Vg.Col(40, 24, 36, 50));
                v.Poly(new Vector2[] { new(4.6f, -5), new(10, -7), new(10, 11.6f), new(4.6f, 14.6f) }, Vg.Col(214, 222, 240), L, 1.4f);
                v.Poly(new Vector2[] { new(4.6f, 5), new(10, 2.6f), new(10, 11.6f), new(4.6f, 14.6f) }, Vg.Darken(blue, 0.24f), L, 1);
                v.Rect(-9, -5, 4.6f, 14.6f, Vg.Col(252, 252, 255), L, 1.5f);
                v.Fan(new Vector2(-2, 11), new Vector2[] { new(-9, 7), new(-5.6f, 5.6f), new(-2.2f, 7.4f), new(1.2f, 8.6f), new(4.6f, 6.4f), new(4.6f, 14.6f), new(-9, 14.6f) }, blue, L, 1.1f);
                v.Poly(new Vector2[] { new(4.6f, -5), new(5.6f, -12), new(10, -7) }, Vg.Darken(blue, 0.3f), L, 1.2f);
                v.Poly(new Vector2[] { new(-9, -5), new(4.6f, -5), new(5.6f, -12), new(-6, -12) }, blue, L, 1.4f);
                v.Poly(new Vector2[] { new(-6.2f, -15.4f), new(5.6f, -15.4f), new(5.6f, -12), new(-6.2f, -12) }, Vg.Lighten(blue, 0.3f), L, 1.3f);
                v.Line(-7.4f, -6.4f, -5, -10.6f, Vg.Lighten(blue, 0.6f), 1.1f);
                v.Line(-7.4f, -3, -7.4f, 4, Vg.Col(222, 232, 250), 1.6f);
                MogFace(v.At(new Vector2(-2.2f, 1.4f)), 0.5f, Red, true);
                v.Circle(-5.6f, 11.4f, 1, Vg.Lighten(blue, 0.55f));
                v.Circle(1.6f, 12, 0.7f, Vg.Lighten(blue, 0.55f));
                break;
            }

            case "tea":
            {
                Dishware(v, 11.6f, 14, Cream, Vg.Col(240, 140, 160));
                Mug(v, 10, -4, 11.6f, Cream, Vg.Col(196, 118, 56));
                MogPainter.Blossom(v, 1.6f, 4.8f, 3.4f, Vg.Col(255, 150, 176), Gold, L);
                Sprig(v, -1.4f, 7, 4.4f, 2.8f, Herb);
                v.Curve(-6, -3.4f, -12, -3, -12, 3, L, 0.9f);
                v.Poly(new Vector2[] { new(-14, 3), new(-12, 1.4f), new(-10, 3), new(-10, 8), new(-14, 8) }, Vg.Col(255, 214, 110), L, 1);
                v.Heart(-12, 5.2f, 1.5f, Red);
                Steam(v, 0, -7, time);
                break;
            }

            case "onigiri":
            {
                Skin(v, Vg.Col(255, 254, 250), 1.7f, new(0, -14), new(4.6f, -11), new(10, -1), new(14, 7), new(12, 11.6f), new(5, 12.8f), new(-5, 12.8f), new(-12, 11.6f), new(-14, 7), new(-10, -1), new(-4.6f, -11));
                for (var i = 0; i < 15; i++)
                {
                    var y = -9.4f + (i * 1.1f);
                    var x = MathF.Sin(i * 2.5f) * (y + 15) * 0.42f;
                    v.Curve(x - 0.9f, y, x, y - 0.8f, x + 0.9f, y - 0.1f, Vg.Col(214, 216, 226), 1);
                }

                // Umeboshi arriba, alga y una carita.
                Berry(v, 0, -9.6f, 2.2f, Vg.Col(232, 82, 88));
                Skin(v, Vg.Col(52, 82, 66), 1.3f, new(-6.6f, 4.6f), new(0, 3.8f), new(6.6f, 4.6f), new(6.2f, 13), new(0, 13.8f), new(-6.2f, 13));
                v.Line(-4.6f, 6.4f, -4.4f, 11.6f, Vg.Col(100, 140, 112), 1);
                for (var i = 0; i < 5; i++)
                    v.Circle(-2.4f + (i * 1.7f), 7 + (MathF.Sin(i * 3) * 2.2f), 0.4f, Vg.Col(120, 160, 128));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Ellipse(s * 4.2f, -1.4f, 1.1f, 1.6f, L);
                    v.Circle((s * 4.2f) - 0.4f, -2, 0.5f, White);
                    v.Ellipse(s * 7, 1.4f, 1.8f, 1, Vg.Col(255, 166, 176, 220));
                }

                v.Arc(0, 0, 1.5f, 1.3f, 0.2f, 2.9f, L, 1.1f);
                break;
            }

            case "fish":
                Dishware(v, 7.6f, 15.6f, China, Vg.Col(110, 170, 226));
                Greens(v, -9, 6, 4, Herb);
                Cooked(v.At(new Vector2(-0.4f, 1.6f), -0.06f, 0.94f), Vg.Col(124, 176, 228), true);
                Wheel(v, 6.4f, 9.4f, 3.8f, Vg.Col(255, 216, 70), Vg.Col(255, 238, 120), 0.3f, 0.7f);
                Sprig(v, -4, 10.4f, 7, -0.2f, Herb);
                break;

            case "salad":
            {
                Greens(v, -8, -3, 6.4f, Vg.Col(104, 184, 76));
                Greens(v, 8, -3.4f, 6.4f, Vg.Col(92, 172, 84), 2);
                Greens(v, 0, -6.4f, 7, Vg.Col(134, 204, 88), 4);
                Slice(v, -5.4f, -3.4f, 4.2f, 0.9f, Red);
                Egg(v, 3.4f, -5.6f, 4.4f, -0.3f);
                Coin(v, 9.4f, -1.4f, 3.4f, Vg.Col(78, 160, 84), Vg.Col(206, 238, 170), 0.86f, true);
                Coin(v, 0, -1, 2.8f, Vg.Col(255, 150, 60), Vg.Col(255, 182, 96), 0.8f);
                for (var i = 0; i < 6; i++)
                    v.Circle(-10 + (i * 3.6f), -1 + (MathF.Sin(i * 2.2f) * 1.6f), 1, Vg.Col(255, 220, 84), L, 0.6f);
                Skin(v, Oak, 1.6f, new(-15, 1), new(-6, 2.6f), new(6, 2.6f), new(15, 1), new(13.6f, 7.4f), new(8, 12.8f), new(0, 14), new(-8, 12.8f), new(-13.6f, 7.4f));
                v.Curve(-13.4f, 4, 0, 7, 13.4f, 4, Vg.Lighten(Oak, 0.4f), 1.1f);
                v.Curve(-11, 8.6f, 0, 11.4f, 11, 8.6f, Vg.Darken(Oak, 0.2f), 0.9f);
                break;
            }

            case "ramen":
            {
                var bowl = Vg.Col(226, 74, 66);
                var soup = Vg.Col(246, 196, 116);
                Chopsticks(v, 15.4f, -15, 2, -1, Vg.Col(170, 104, 66));
                Basin(v, -1.6f, 15, 14, bowl, soup);

                // Alga, huevo, naruto, carne y fideos.
                Skin(v, Vg.Col(56, 88, 70), 1.1f, new(-12, -11.6f), new(-6.4f, -12.6f), new(-5, -2), new(-10.4f, -1));
                v.Line(-10.4f, -10.4f, -9, -3, Vg.Col(100, 142, 112), 0.9f);
                for (var i = 0; i < 4; i++)
                {
                    v.Curve(-7 + (i * 3.2f), 0.6f, -5 + (i * 3), -5.4f, -1 + (i * 3), 0.4f, Vg.Darken(soup, 0.44f), 2.4f);
                    v.Curve(-7 + (i * 3.2f), 0.6f, -5 + (i * 3), -5.4f, -1 + (i * 3), 0.4f, Vg.Col(255, 236, 170), 1.4f);
                }

                Egg(v, -3.6f, -3.6f, 4, 0.2f);
                v.Circle(4.6f, -3.6f, 3.4f, White, L, 1);
                v.Arc(4.6f, -3.6f, 1.7f, 1.6f, 0.4f, 5.4f, Vg.Col(255, 130, 160), 1.1f);
                v.Ellipse(9.4f, -1.4f, 3, 2, Vg.Col(206, 132, 96), L, 0.9f);
                v.Arc(9.4f, -1.4f, 1.8f, 1, 2.6f, 5.6f, Vg.Col(255, 212, 182), 1);
                Broth(v, -1.6f, 15, soup);
                for (var i = 0; i < 5; i++)
                    v.Circle(-7 + (i * 3.4f), 0.6f + (i % 2), 0.9f, Vg.Col(126, 200, 92), Vg.Col(70, 130, 60), 0.6f);

                // Greca blanca del cuenco.
                for (var i = -2; i <= 2; i++)
                    v.Arc(i * 4.6f, 7.2f - (MathF.Abs(i) * 0.9f), 1.8f, 1.6f, 0.3f, 4.8f, Vg.Col(255, 230, 220), 1);
                Steam(v, -1, -8, time);
                break;
            }

            case "cookie":
            {
                var dough = Vg.Col(226, 168, 98);
                v.Ellipse(0, 12.6f, 11, 2, Vg.Col(40, 24, 36, 46));
                Skin(v, dough, 1.6f, new(-2, -13), new(4, -12.4f), new(5, -8), new(9.4f, -7.6f), new(10.4f, -3), new(13.4f, -0.6f), new(12.4f, 5.6f), new(7.6f, 11), new(1, 13), new(-6, 11.8f), new(-11.4f, 7), new(-13.2f, 0), new(-11, -7.2f), new(-7, -11.4f));
                v.Arc(0, 0, 10.4f, 10.4f, 2.4f, 4, Vg.Lighten(dough, 0.45f), 1.4f);
                foreach (var (x, y, r) in new[] { (-5.4f, -5.4f, 2.4f), (1.4f, -4f, 2f), (-7.4f, 1.8f, 1.9f), (-1f, 3f, 2.6f), (6.6f, 1.4f, 2.1f), (3.4f, 7.8f, 2f), (-4.6f, 8f, 1.8f) })
                {
                    Skin(v, Choco, 0.9f, new(x - r, y + (r * 0.3f)), new(x - (r * 0.3f), y - r), new(x + r, y - (r * 0.2f)), new(x + (r * 0.4f), y + (r * 0.9f)));
                    v.Circle(x - (r * 0.24f), y - (r * 0.28f), r * 0.26f, Vg.Lighten(Choco, 0.55f));
                }

                foreach (var (x, y) in new[] { (9f, -11f), (12.6f, -8f), (12f, -12.6f) })
                    v.Circle(x, y, 1, dough, L, 0.7f);
                break;
            }

            case "icecream":
            {
                var cone = Vg.Col(236, 178, 104);
                var tip = new Vector2[] { new(-8, 1), new(8, 1), new(1, 16), new(-1, 16) };
                v.Rotation = MathF.Sin(time * 1.6f) * 0.03f;
                v.Poly(tip, Vg.Darken(cone, 0.1f), L, 1.5f);
                for (var i = 0; i < 3; i++)
                {
                    var k = i * 3.8f;
                    v.Line(-7 + k, 1.6f, 1.4f + (k * 0.2f), 14 - (i * 3.6f), Vg.Darken(cone, 0.3f), 0.9f);
                    v.Line(7 - k, 1.6f, -1.4f - (k * 0.2f), 14 - (i * 3.6f), Vg.Darken(cone, 0.3f), 0.9f);
                }

                // Barquillo, bola de vainilla y bola de fresa chorreando.
                var w = v.At(new Vector2(6.4f, -11), 0.5f);
                Block(w, -1.6f, -6, 1.6f, 5, 0.8f, Vg.Col(222, 154, 88), 1.1f);
                w.Line(-1, -3, 1, -3, Vg.Darken(cone, 0.4f), 0.7f);
                w.Line(-1, 0, 1, 0, Vg.Darken(cone, 0.4f), 0.7f);
                var top = Vg.Col(255, 244, 212);
                Skin(v, top, 1.4f, new(-6.4f, -7), new(-5, -11.6f), new(0, -14), new(5, -11.6f), new(6.4f, -7), new(3, -5), new(-3, -5));
                v.Arc(-1, -9, 4, 3.6f, 3.3f, 4.6f, White, 1.2f);
                var pink = Vg.Col(255, 158, 186);
                Skin(v, pink, 1.5f, new(-9, -0.4f), new(-8, -5), new(-3, -8), new(3, -8), new(8, -5), new(9, -0.4f), new(7, 2.4f), new(4.6f, 1), new(2, 5), new(-0.6f, 1.4f), new(-4, 3.4f), new(-6.4f, 1));
                v.Arc(-1.4f, -1.6f, 5.6f, 4.6f, 3.3f, 4.4f, Vg.Lighten(pink, 0.65f), 1.5f);
                foreach (var (x, y, a, c) in new[] { (-3.4f, -1.6f, 0.5f, 0x01), (2.6f, -4.4f, -0.6f, 0x02), (5.4f, -0.6f, 0.9f, 0x03), (0f, -0.6f, -0.2f, 0x02), (-1.6f, -11f, 0.6f, 0x03), (2.4f, -9f, -0.7f, 0x01) })
                {
                    var (s, q) = MathF.SinCos(a);
                    v.Line(x - q, y - s, x + q, y + s, c == 1 ? Vg.Col(104, 190, 240) : c == 2 ? Vg.Col(255, 224, 90) : Vg.Col(130, 214, 130), 1.1f);
                }

                Cherry(v, -0.6f, -14, 2.4f);
                v.Rotation = 0;
                break;
            }

            case "pudding":
            {
                var wob = MathF.Sin(time * 3) * 0.7f;
                var egg = Vg.Col(255, 214, 112);
                Dishware(v, 10.6f, 15, China, Vg.Col(250, 170, 190));
                Skin(v, egg, 1.5f, new(-7.4f + wob, -7), new(0, -7.6f), new(7.4f + wob, -7), new(9.4f + (wob * 0.5f), 1), new(11.4f, 10), new(6, 12.4f), new(-6, 12.4f), new(-11.4f, 10), new(-9.4f + (wob * 0.5f), 1));
                v.Curve(-8 + (wob * 0.6f), 0, -9, 4, -9.4f, 8.6f, Vg.Col(255, 246, 200), 1.6f);
                var caramel = Vg.Col(166, 88, 40);
                Skin(v, caramel, 1.3f, new(-8 + wob, -7.4f), new(-4 + wob, -9.6f), new(4 + wob, -9.6f), new(8 + wob, -7.4f), new(8.6f + wob, -3), new(6.6f + wob, -1.6f), new(4.6f + wob, -4), new(2.4f + wob, 1.4f), new(-0.4f + wob, -3.6f), new(-3.4f + wob, -1), new(-5.6f + wob, -4), new(-8 + wob, -3));
                v.Curve(-5 + wob, -7.4f, 0 + wob, -9, 4 + wob, -8, Vg.Col(240, 176, 104), 1.2f);
                Whip(v, wob * 1.2f, -9.4f, 4.2f);
                Cherry(v, 0.6f + (wob * 1.4f), -15, 2);
                break;
            }

            case "cake":
            {
                var sponge = Vg.Col(255, 220, 146);
                Dishware(v, 10.6f, 15.4f, China, Vg.Col(255, 170, 196));
                v.Poly(new Vector2[] { new(-13, -2), new(3, 2), new(3, 13), new(-13, 8.4f) }, sponge, L, 1.4f);
                v.Poly(new Vector2[] { new(3, 2), new(13, -4), new(13, 6.4f), new(3, 13) }, Cream, L, 1.4f);
                v.Poly(new Vector2[] { new(-13, 1.6f), new(3, 5.8f), new(3, 8.4f), new(-13, 4) }, Cream);
                for (var i = 0; i < 4; i++)
                    v.Ellipse(-10.6f + (i * 3.8f), 3.6f + (i * 1.04f), 1.5f, 1.1f, Red);
                v.Poly(new Vector2[] { new(-13, -4.4f), new(3, -0.4f), new(3, 2.6f), new(-13, -1.6f) }, Vg.Col(255, 244, 246), L, 0.9f);
                v.Poly(new Vector2[] { new(-13, -4.4f), new(6, -9.4f), new(13, -6), new(3, -0.4f) }, Vg.Col(255, 226, 234), L, 1.4f);
                v.Curve(-9, -4.6f, 0, -7.4f, 6, -8.4f, White, 1.2f);
                for (var i = 0; i < 3; i++)
                    v.Ellipse(4.4f + (i * 3.4f), -0.6f - (i * 2), 2, 1.7f, White, L, 0.9f);
                Whip(v, 1, -5.6f, 4);
                Strawberry(v, 1.4f, -11.6f, 4);
                break;
            }

            case "feast":
            {
                var roast = Vg.Col(212, 128, 62);
                Dishware(v, 8.6f, 16, Vg.Col(222, 228, 240), Gold);
                Greens(v, -11.4f, 6, 4.2f, Herb);
                Greens(v, 11.4f, 6.4f, 4.2f, Vg.Col(96, 178, 80), 2);
                Greens(v, 0, 9.6f, 4, Herb, 4);
                Skin(v, roast, 1.6f, new(-12, 3), new(-10, -4), new(-3, -8.6f), new(4, -8), new(10, -3), new(11.4f, 4), new(6, 8.4f), new(-6, 8.6f));
                v.Curve(-9, -1.4f, -6.6f, -5.4f, -1.6f, -6.6f, Vg.Col(255, 212, 140), 2);
                v.Curve(-2, 7, 2.4f, 1, 9, 1.6f, Vg.Darken(roast, 0.3f), 1.1f);

                // Muslos con sus gorritos de papel.
                foreach (var s in new[] { -1, 1 })
                {
                    var g = v.At(new Vector2(s * 7, 1.6f), s * 0.66f);
                    Skin(g, Vg.Lighten(roast, 0.1f), 1.4f, new(-3.6f, 3), new(-3.4f, -2), new(-1.4f, -7.4f), new(1.4f, -7.4f), new(3.4f, -2), new(3.6f, 3), new(0, 5.4f));
                    g.Curve(-2, 1.6f, -2, -2, -0.8f, -5, Vg.Col(255, 214, 150), 1.3f);
                    Round(g, -2, -12, 2, -7, 1, White, L, 1.1f);
                    for (var i = -1; i <= 1; i++)
                        g.Line(i * 1.6f, -12, i * 2.6f, -14, i == 0 ? Red : White, 1.4f);
                }

                foreach (var (x, y) in new[] { (-7.4f, 9.4f), (7f, 9.8f), (-13.4f, 8.4f) })
                    Berry(v, x, y, 2, Red);
                Chunk(v, 3.6f, 11, 2, Vg.Col(252, 214, 116), 0.3f);
                Chunk(v, -3.4f, 11, 2, Vg.Col(255, 158, 70), -0.3f);
                Steam(v, 0, -9, time);
                Glint(v, 12, -10, 2.4f + (Twinkle(time, 0) * 1.6f), Vg.Col(255, 246, 190));
                break;
            }

            case "medicine":
            {
                var glass = Vg.Col(176, 232, 200);
                v.Ellipse(0, 14, 12, 2, Vg.Col(40, 24, 36, 46));
                Skin(v, glass, 1.6f, new(-3.4f, -7), new(3.4f, -7), new(9.4f, -2), new(9.8f, 7), new(8, 13.4f), new(0, 14.2f), new(-8, 13.4f), new(-9.8f, 7), new(-9.4f, -2));
                Skin(v, Vg.Col(96, 200, 146), 0, new(-8.2f, 0.6f), new(0, 1.6f), new(8.2f, 0.6f), new(8.4f, 7), new(6.8f, 12), new(0, 12.8f), new(-6.8f, 12), new(-8.4f, 7));
                for (var i = 0; i < 3; i++)
                {
                    var f = ((time * 0.5f) + (i * 0.33f)) % 1;
                    v.Circle(-5 + (i * 5.4f), 11 - (f * 9), 0.8f, Vg.Col(230, 255, 240, (int)(220 * (1 - f))));
                }

                Round(v, -5.8f, 1.4f, 5.8f, 10.6f, 1.4f, Cream, L, 1.1f);
                v.Rect(-1.4f, 2.6f, 1.4f, 9.4f, Red);
                v.Rect(-3.4f, 4.6f, 3.4f, 7.4f, Red);
                v.Curve(-7.8f, 10, -8.6f, 4, -7, -0.6f, Vg.Col(255, 255, 255, 220), 1.4f);
                v.Rect(-3.4f, -10.4f, 3.4f, -6.4f, Vg.Lighten(glass, 0.3f), L, 1.3f);
                Block(v, -4.6f, -15, 4.6f, -10, 1.2f, Vg.Col(206, 156, 104), 1.3f);

                // Una cápsula al lado.
                v.Line(8.4f, 14, 13, 11.4f, L, 5.4f);
                v.Line(8.4f, 14, 13, 11.4f, White, 3.2f);
                v.Line(8.4f, 14, 10.7f, 12.7f, Red, 3.2f);
                v.Line(8.4f, 13.2f, 12.6f, 10.8f, Vg.Col(255, 255, 255, 170), 0.8f);
                break;
            }

            case "coffee":
            {
                var mug = Vg.Col(120, 168, 206);
                Dishware(v, 11.6f, 14.4f, China, mug);
                Mug(v, 10.4f, -4.4f, 11.4f, mug, Vg.Col(150, 94, 58));
                v.Ellipse(0, -3.6f, 6, 1.6f, Vg.Col(246, 222, 186));
                v.Heart(0, -3.6f, 1.6f, Vg.Col(150, 94, 58));
                MogFace(v.At(new Vector2(0.4f, 4.6f)), 0.56f, Red, true);
                foreach (var (x, y, a) in new[] { (-11.4f, 12f, 0.6f), (-7.4f, 13.8f, -0.4f) })
                {
                    var b = v.At(new Vector2(x, y), a);
                    b.Ellipse(0, 0, 2.6f, 1.8f, Choco, L, 0.9f);
                    b.Curve(-2, 0, 0, 0.9f, 2, 0, Vg.Darken(Choco, 0.5f), 0.8f);
                }

                Steam(v, 0, -7.4f, time);
                break;
            }

            case "energy_drink":
            {
                var can = Vg.Col(70, 206, 130);
                v.Ellipse(0, 14.6f, 8, 1.8f, Vg.Col(40, 24, 36, 50));
                Skin(v, can, 1.6f, new(-6, -13), new(6, -13), new(8, -9.4f), new(8, 10), new(6.4f, 14), new(-6.4f, 14), new(-8, 10), new(-8, -9.4f));
                v.Fan(new Vector2(2, 8), new Vector2[] { new(-7.6f, 6), new(-2, 3), new(3, 6), new(7.6f, 1), new(7.6f, 10), new(5.8f, 13), new(-5.8f, 13), new(-7.6f, 10) }, Vg.Col(34, 122, 104));
                v.Rect(4.6f, -9, 6.6f, 9, Vg.Col(20, 90, 70, 70));
                v.Line(-5.8f, -8, -5.8f, 9, Vg.Col(220, 255, 236), 1.6f);
                v.Ellipse(0, -13, 6.4f, 1.9f, Vg.Col(214, 220, 230), L, 1.2f);
                v.Ellipse(0.4f, -13.2f, 2.4f, 0.8f, Vg.Col(150, 158, 176));
                v.Line(-1.4f, -13.6f, 2.6f, -14.4f, L, 1.7f);
                v.Line(-1.4f, -13.6f, 2.6f, -14.4f, Vg.Col(236, 240, 248), 0.8f);
                v.Circle(0.4f, 0, 6, Vg.Col(20, 78, 74), L, 1);
                Bolt(v, 0.4f, 0, 1, Vg.Col(255, 232, 80));
                foreach (var (x, y) in new[] { (-6.4f, -10.4f), (6.2f, -8f), (-3f, 10.4f), (5f, 10.8f) })
                    v.Ellipse(x, y, 0.8f, 1.1f, Vg.Col(232, 255, 246, 220));
                Glint(v, 10.4f, -8, 1.4f + (Twinkle(time, 1) * 1.8f), Vg.Col(255, 246, 170));
                break;
            }

            case "ether":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 2.5f));
                v.Circle(0, 4, 15.6f, Vg.Col(120, 170, 255, (int)(24 + (36 * glow))));
                var glass = Vg.Col(206, 226, 255);
                v.Circle(0, 4.6f, 10.8f, glass, L, 1.7f);
                Skin(v, Vg.Col(74, 128, 244), 0, new(-9.2f, 3 + (MathF.Sin(time * 2) * 0.8f)), new(0, 3.6f), new(9.2f, 3 - (MathF.Sin(time * 2) * 0.8f)), new(8.4f, 8.6f), new(4, 13), new(-4, 13), new(-8.4f, 8.6f));
                v.Ellipse(1.6f, 10, 5.4f, 2.6f, Vg.Col(120, 178, 255, 170));
                for (var i = 0; i < 4; i++)
                {
                    var f = ((time * 0.45f) + (i * 0.25f)) % 1;
                    v.Circle(-5 + (i * 3.4f), 12 - (f * 8), 0.9f, Vg.Col(226, 240, 255, (int)(230 * (1 - f))));
                }

                Glint(v, 3.4f, 7.4f, 2.4f + (glow * 1.4f), Vg.Col(236, 246, 255));
                v.Curve(-8.4f, 7.6f, -9.4f, 1, -4.4f, -3, White, 1.9f);
                v.Circle(-6.6f, 9.8f, 0.8f, White);
                v.Rect(-3.2f, -10, 3.2f, -5.2f, glass, L, 1.4f);
                Round(v, -4.6f, -7, 4.6f, -4.6f, 1, Vg.Col(170, 186, 214), L, 1.2f);
                Block(v, -3.8f, -15, 3.8f, -9.6f, 1.2f, Vg.Col(204, 152, 100), 1.3f);

                // Etiqueta colgando.
                v.Curve(4, -5.6f, 8, -6, 10, -3, L, 0.9f);
                v.Poly(new Vector2[] { new(8.4f, -3), new(12.6f, -3.6f), new(13.4f, 2), new(9.2f, 2.6f) }, Cream, L, 1);
                v.Star(11, -0.6f, 1.6f, Vg.Col(94, 150, 240), 0.2f);
                break;
            }

            case "tea_green":
            {
                v.Ellipse(0, 13.4f, 12.6f, 3, Vg.Col(170, 116, 78), L, 1.3f);
                v.Ellipse(0, 12.8f, 11, 2.2f, Vg.Col(200, 146, 98));
                var cup = Vg.Col(226, 240, 220);
                Mug(v, 8.6f, -3.6f, 12.4f, cup, Vg.Col(156, 206, 92), 0);
                v.Curve(-8, 5.4f, 0, 8, 8, 5.4f, Vg.Col(118, 176, 150), 1.4f);

                // Bambú pintado y una hojita flotando.
                v.Line(2.6f, 11, 3.4f, 0, Vg.Col(92, 160, 96), 1.6f);
                v.Line(2.2f, 5, 4, 5, Vg.Col(60, 116, 72), 0.8f);
                Sprig(v, 3.2f, 3, 5, -2.7f, Vg.Col(108, 180, 98));
                Sprig(v, 3, 7, 4.4f, -0.4f, Vg.Col(108, 180, 98));
                Sprig(v, -1.6f, -2.6f, 4.6f, 0.2f, Herb);
                Steam(v, 0, -6, time);
                Sprig(v, -11.4f, 13, 6, -1, Herb);
                break;
            }

            case "energy_bar":
            {
                var b = v.At(Vector2.Zero, -0.36f);
                var oat = Vg.Col(218, 158, 90);
                Skin(b, oat, 1.4f, new(-15, -3.4f), new(-12, -5.4f), new(-2, -5.4f), new(-2, 5.4f), new(-12, 5.4f), new(-15.4f, 3));
                foreach (var (x, y, r, c) in new[] { (-12f, -2f, 1.3f, 0), (-9f, 1.8f, 1.5f, 1), (-6.4f, -2.4f, 1.4f, 2), (-12.4f, 2.6f, 1.1f, 2), (-5f, 2.4f, 1.1f, 0), (-9.4f, -3f, 0.9f, 1) })
                    b.Ellipse(x, y, r * 1.2f, r, c == 0 ? Vg.Col(255, 230, 170) : c == 1 ? Vg.Col(190, 50, 70) : Vg.Col(150, 92, 52), L, 0.7f);
                Wrapper(b, -2, 12.6f, 6.4f, Vg.Col(240, 120, 56), true, true);
                b.Circle(5.6f, 0, 4.4f, Vg.Col(255, 226, 96), L, 1);
                Bolt(b, 5.6f, 0, 0.62f, Vg.Col(236, 92, 46));
                b.Line(0, 3.8f, 1.4f, 3.8f, Vg.Col(255, 210, 160), 1);
                break;
            }

            case "trail_mix":
            {
                var paper = Vg.Col(222, 176, 122);
                v.Ellipse(0, 14.4f, 12, 1.9f, Vg.Col(40, 24, 36, 50));
                foreach (var (x, y, r, c, a) in new[] { (-6.6f, -5.4f, 3.2f, 0, 0.4f), (0f, -8.6f, 3.4f, 1, -0.3f), (6.6f, -5.8f, 3.2f, 2, 0.5f), (-3f, -4f, 3f, 3, 0f), (3f, -3.6f, 3.1f, 0, -0.6f), (-9f, -2.4f, 2.4f, 2, 0.2f), (9f, -2.4f, 2.4f, 3, 0f) })
                    MixPiece(v.At(new Vector2(x, y), a), r, c);
                Skin(v, paper, 1.6f, new(-11, -2.4f), new(-7.6f, -0.6f), new(-4, -2.4f), new(0, -0.6f), new(4, -2.4f), new(7.6f, -0.6f), new(11, -2.4f), new(10, 6), new(9.4f, 13.4f), new(0, 14.4f), new(-9.4f, 13.4f), new(-10, 6));
                v.Line(-8.6f, 2, -8, 11.4f, Vg.Lighten(paper, 0.5f), 1.4f);
                v.Circle(0.4f, 6.8f, 4.8f, Cream, L, 1.1f);
                Kernel(v.At(new Vector2(0.4f, 7), 0, 0.24f), Vg.Col(202, 136, 80), Vg.Col(134, 86, 52));
                MixPiece(v.At(new Vector2(11.6f, 12.8f), 0.6f), 2.4f, 1);
                MixPiece(v.At(new Vector2(-12.4f, 13.2f), 0), 2, 3);
                break;
            }

            case "choco_bar":
            {
                var b = v.At(Vector2.Zero, 0.26f);
                Block(b, -14, -8, 6, 8, 1.6f, Choco, 1.5f, false);
                for (var i = 0; i < 6; i++)
                {
                    var (x, y) = (-13 + ((i % 3) * 5.4f), -7 + ((i / 3) * 7));
                    if (x > 2)
                        continue;
                    Round(b, x + 0.4f, y + 0.4f, x + 5, y + 6.4f, 1, Vg.Darken(Choco, 0.24f));
                    Round(b, x + 0.6f, y + 0.4f, x + 4.4f, y + 5.6f, 1, Vg.Lighten(Choco, 0.12f));
                    b.Line(x + 1.4f, y + 1.6f, x + 3.4f, y + 1.6f, Vg.Lighten(Choco, 0.5f), 0.9f);
                }

                // Papel de plata y envoltorio.
                b.Fan(new Vector2(4, 0), new Vector2[] { new(-0.4f, -8.6f), new(1.6f, -5), new(-1, -2.4f), new(1.4f, 0.6f), new(-0.8f, 3.4f), new(1.6f, 6), new(-0.2f, 8.6f), new(8, 8.6f), new(8, -8.6f) }, Vg.Col(226, 230, 240), L, 1.2f);
                b.Line(2.6f, -6, 2.4f, 6, White, 1);
                Block(b, 4.4f, -8.8f, 15, 8.8f, 1.2f, Vg.Col(228, 74, 102), 1.5f, false);
                b.Line(6, -7, 13.6f, -7, Vg.Col(255, 180, 196), 1.2f);
                b.Heart(9.8f, 0, 3, Vg.Col(255, 226, 234));
                b.Line(5.8f, 6.4f, 13.6f, 6.4f, Gold, 1.2f);
                break;
            }

            case "ginseng_tea":
            {
                var clay = Vg.Col(186, 84, 66);
                v.Ellipse(0, 13, 13, 3, Vg.Darken(clay, 0.3f), L, 1.3f);
                v.Ellipse(0, 12.4f, 11.6f, 2.2f, Vg.Darken(clay, 0.1f));

                // Raíz de ginseng asomando.
                var root = Vg.Col(244, 212, 150);
                v.Curve(6, -3, 9, -8, 7.4f, -14, L, 4.4f);
                v.Curve(6, -3, 9, -8, 7.4f, -14, root, 2.8f);
                v.Curve(8, -9, 11, -10, 12.6f, -13, L, 2.4f);
                v.Curve(8, -9, 11, -10, 12.6f, -13, root, 1.2f);
                v.Curve(7.8f, -7, 5.4f, -9, 4.4f, -12, L, 2.2f);
                v.Curve(7.8f, -7, 5.4f, -9, 4.4f, -12, root, 1.1f);
                Sprig(v, 7.4f, -13.4f, 4.4f, -1.9f, Herb);
                Mug(v, 10, -3, 12.2f, clay, Vg.Col(222, 160, 74), -1);
                v.Curve(-9.4f, 1.6f, 0, 4.6f, 9.4f, 1.6f, Gold, 1.1f);
                v.Circle(0.4f, 7.2f, 2.8f, Gold, L, 0.9f);
                v.Arc(0.4f, 7.2f, 1.4f, 1.4f, 0.6f, 5.2f, clay, 1);
                Steam(v, -3, -6, time);
                break;
            }

            case "berry_smoothie":
            {
                v.Ellipse(0, 14.6f, 8, 1.7f, Vg.Col(40, 24, 36, 50));
                v.Line(3, 2, 7.4f, -15.4f, L, 3.6f);
                v.Line(3, 2, 7.4f, -15.4f, Vg.Col(120, 214, 236), 2.2f);
                for (var i = 0; i < 4; i++)
                    v.Line(4.6f + (i * 0.8f), -5.6f - (i * 2.8f), 6.4f + (i * 0.8f), -6 - (i * 2.8f), White, 1);
                Skin(v, Vg.Col(196, 82, 166), 1.6f, new(-9, -7), new(0, -6), new(9, -7), new(8, 3), new(6, 13), new(0, 14.2f), new(-6, 13), new(-8, 3));
                v.Fan(new Vector2(0, 9), new Vector2[] { new(-7.4f, 4), new(-3, 6), new(1, 3.6f), new(5, 6), new(7.4f, 3.6f), new(5.6f, 12.4f), new(0, 13.2f), new(-5.6f, 12.4f) }, Vg.Col(246, 134, 170));
                foreach (var (x, y) in new[] { (-3f, 0f), (2.4f, 8f), (4f, -1f), (-2f, 10f) })
                    v.Circle(x, y, 0.7f, Vg.Col(120, 40, 110));
                v.Line(-6.6f, -3, -5, 10, Vg.Col(255, 226, 246), 1.6f);
                v.Ellipse(0, -7, 9, 2.6f, Vg.Col(255, 236, 246), L, 1.3f);
                Whip(v, -1.4f, -7.4f, 5);
                Berry(v, -5.6f, -9, 2.4f, Vg.Col(84, 96, 206));
                Berry(v, 2.6f, -9.4f, 2.2f, Vg.Col(230, 52, 88));
                Berry(v, -2, -12.4f, 1.9f, Vg.Col(84, 96, 206));
                Sprig(v, 0, -14, 4.4f, -0.7f, Herb);
                break;
            }

            case "mega_bar":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 3));
                v.Circle(0, 0, 16, Vg.Col(255, 216, 96, (int)(20 + (36 * glow))));
                var b = v.At(Vector2.Zero, -0.32f);
                Wrapper(b, -12.4f, 12.4f, 7.4f, Vg.Col(62, 98, 214), true, true);
                b.Poly(new Vector2[] { new(-11, -7), new(-6.4f, -7), new(-9.4f, 7), new(-11.6f, 7) }, Vg.Col(255, 212, 88));
                b.Poly(new Vector2[] { new(9.4f, -7), new(11.6f, -7), new(11, 7), new(6.4f, 7) }, Vg.Col(255, 212, 88));
                SoftStar(b, 0, 0, 9.6f, Vg.Col(255, 226, 104), L, 1.3f);
                Bolt(b, 0, 0.4f, 0.72f, Vg.Col(232, 82, 60));
                Glint(v, 11, -9, 2 + (glow * 2), Vg.Col(255, 250, 206));
                Glint(v, -12, 8, 1.4f + ((1 - glow) * 1.8f), Vg.Col(255, 250, 206));
                break;
            }

            case "hi_ether":
            {
                var glow = 0.5f + (0.5f * MathF.Sin(time * 3.2f));
                v.Circle(0, 3, 16, Vg.Col(206, 146, 255, (int)(26 + (42 * glow))));

                // Alitas doradas a los lados.
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                        MogPainter.Feather(v, new Vector2(s * 7, 0.4f + (i * 2.4f)), new Vector2(s * (15.4f - (i * 1.6f)), -7 + (i * 4.4f)), 2.4f, i == 1 ? Vg.Lighten(Gold, 0.3f) : Gold, L, 0.9f);
                }

                var glass = Vg.Col(236, 218, 255);
                v.Fan(new Vector2(0, 4), new Vector2[] { new(-3.6f, -6), new(3.6f, -6), new(10, 1), new(9, 7.6f), new(0, 15), new(-9, 7.6f), new(-10, 1) }, glass, L, 1.7f);
                v.Fan(new Vector2(0, 6), new Vector2[] { new(-8.6f, 1.4f), new(0, 2.6f), new(8.6f, 1.4f), new(7.8f, 7), new(0, 13.4f), new(-7.8f, 7) }, Vg.Col(158, 92, 240));
                v.Poly(new Vector2[] { new(-3.6f, 2.2f), new(3.6f, 2.2f), new(0, 13.4f) }, Vg.Col(196, 138, 255));
                v.Line(-9, 1, -3.6f, 2.4f, Vg.Col(255, 255, 255, 190), 1);
                v.Line(9, 1, 3.6f, 2.4f, Vg.Col(255, 255, 255, 190), 1);
                v.Curve(-7.6f, 0.4f, -6, -2.4f, -3.4f, -4.4f, White, 1.6f);
                Glint(v, 2.6f, 6, 2.6f + (glow * 1.8f), White);
                Round(v, -4.6f, -8.4f, 4.6f, -5.2f, 1, Gold, L, 1.2f);
                v.Rect(-2.8f, -11, 2.8f, -8, glass, L, 1.2f);
                v.Poly(new Vector2[] { new(0, -17), new(3.8f, -13.4f), new(0, -10), new(-3.8f, -13.4f) }, Vg.Col(255, 150, 210), L, 1.3f);
                v.Poly(new Vector2[] { new(0, -16), new(-2.6f, -13.4f), new(0, -12.6f) }, Vg.Col(255, 220, 240));
                break;
            }

            case "food_goldnut":
            {
                v.Circle(0, 0, 16, Vg.Col(255, 232, 130, (int)(50 + (MathF.Sin(time * 2) * 20))));
                Pillow(v, 0, 11, 15, 6, Vg.Col(196, 60, 96), Gold);
                Kernel(v.At(new Vector2(0, -1.6f), 0, 0.88f), Vg.Col(255, 208, 84), Vg.Col(226, 156, 52));
                MogPainter.Ribbon(v, 0, -4, 0.7f, Vg.Col(236, 74, 100), L);
                Glint(v, 9.6f, -10, 2.4f + (Twinkle(time, 0) * 2), Vg.Col(255, 255, 226));
                Glint(v, -11, 0, 1.6f + (Twinkle(time, 2) * 1.8f), Vg.Col(255, 255, 226));
                break;
            }

            case "food_starcandy":
            {
                v.Line(0, 3, 0, 16, L, 3.4f);
                v.Line(0, 3, 0, 15.6f, White, 2);
                for (var i = 0; i < 3; i++)
                    v.Line(-0.9f, 11.4f + (i * 1.7f), 0.9f, 10.6f + (i * 1.7f), Vg.Col(255, 130, 176), 0.9f);
                var c = v.At(new Vector2(0, -3.4f), MathF.Sin(time * 1.4f) * 0.1f);
                SoftStar(c, 0, 0, 13.4f, Vg.Col(255, 142, 196), L, 1.6f);
                SoftStar(c, 0, 0, 8.6f, Vg.Col(255, 226, 110), Vg.Col(214, 96, 150), 0.9f);
                SoftStar(c, 0, 0, 4.4f, Vg.Col(140, 212, 255), Vg.Col(222, 160, 60), 0.8f);
                c.Curve(-6.4f, -1, -5, -4, -2, -6, Vg.Col(255, 255, 255, 230), 1.6f);
                MogPainter.Ribbon(v, 0, 9, 0.6f, Vg.Col(130, 206, 250), L);
                for (var i = 0; i < 3; i++)
                {
                    var a = time + (i * 2.1f);
                    Glint(v, MathF.Cos(a) * 14, -3 + (MathF.Sin(a) * 11), 1.4f + (Twinkle(time, i) * 1.4f), Vg.Col(255, 246, 180));
                }

                break;
            }

            case "food_moonmilk":
            {
                v.Circle(0, 3, 15.4f, Vg.Col(190, 206, 255, 50));
                v.Ellipse(0, 14.6f, 9, 1.8f, Vg.Col(40, 24, 36, 50));
                Skin(v, Vg.Col(232, 236, 255), 1.6f, new(-4, -9), new(4, -9), new(5, -5), new(9.4f, 0), new(9.6f, 10), new(7.4f, 14), new(-7.4f, 14), new(-9.6f, 10), new(-9.4f, 0), new(-5, -5));
                var night = Vg.Col(98, 108, 204);
                Skin(v, night, 0, new(-7.8f, 0), new(-3, -1.4f + (MathF.Sin(time * 2) * 0.5f)), new(3, -0.4f - (MathF.Sin(time * 2) * 0.5f)), new(7.8f, 0), new(8, 9), new(6, 12.6f), new(-6, 12.6f), new(-8, 9));
                Skin(v, Vg.Col(238, 240, 255), 0, new(-7.6f, 9.4f), new(-3, 8.4f), new(2, 9.8f), new(7.6f, 8.6f), new(6, 12.6f), new(-6, 12.6f));
                Crescent(v, 0.4f, 4.2f, 3.8f, Vg.Col(255, 236, 150));
                foreach (var (x, y, s) in new[] { (-5.4f, 3f, 0f), (5.4f, 2f, 2f), (-4f, 7.4f, 4f) })
                    Glint(v, x, y, 1 + (Twinkle(time, s) * 1.1f), Vg.Col(255, 250, 206));
                v.Curve(-8, 8, -8.4f, 2, -5.4f, -2.4f, White, 1.4f);
                Block(v, -4.6f, -14.6f, 4.6f, -9, 1.4f, Vg.Col(214, 164, 112), 1.3f);
                MogPainter.Ribbon(v, 0, -7.4f, 0.58f, Vg.Col(255, 206, 104), L);
                break;
            }

            case "food_pomcake":
            {
                var pink = Vg.Col(255, 178, 202);
                Dishware(v, 11.6f, 15.6f, China, Gold);
                Skin(v, Vg.Col(255, 240, 246), 1.5f, new(-12, 2.6f), new(0, 3.6f), new(12, 2.6f), new(12, 10.4f), new(0, 13.4f), new(-12, 10.4f));
                Skin(v, pink, 1.2f, new(-12.4f, 2.4f), new(0, 0), new(12.4f, 2.4f), new(12, 5.6f), new(9, 4.6f), new(6.4f, 8), new(3.4f, 5.4f), new(0, 8.8f), new(-3.4f, 5.4f), new(-6.4f, 8), new(-9, 4.6f), new(-12, 5.6f));
                Skin(v, Vg.Col(255, 246, 236), 1.5f, new(-8, -6.4f), new(0, -5.6f), new(8, -6.4f), new(8, 0.6f), new(0, 2.6f), new(-8, 0.6f));
                Skin(v, Vg.Col(206, 172, 250), 1.2f, new(-8.4f, -6.6f), new(0, -8.6f), new(8.4f, -6.6f), new(8, -3.6f), new(5.4f, -4.4f), new(3, -1.8f), new(0, -4), new(-3, -1.8f), new(-5.4f, -4.4f), new(-8, -3.6f));

                // Pompones de nata alrededor y el gran pompón de arriba.
                for (var i = -2; i <= 2; i++)
                    v.Circle(i * 5.4f, 11.6f - (MathF.Abs(i) * 0.9f), 1.9f, i % 2 == 0 ? White : pink, L, 0.9f);
                foreach (var s in new[] { -1, 1 })
                    Berry(v, s * 9.8f, 1, 1.9f, Red);
                var bob = MathF.Sin(time * 3) * 0.6f;
                v.Curve(0, -7.4f, bob * 0.4f, -9.6f, bob, -11, L, 1.6f);
                Berry(v, bob, -13, 3.6f, Vg.Col(240, 72, 96));
                Glint(v, -10.6f, -8, 1.4f + (Twinkle(time, 1) * 1.6f), Gold);
                Glint(v, 10.6f, -11, 1.4f + (Twinkle(time, 3) * 1.6f), Gold);
                break;
            }

            default:
                // Algo sin dibujo propio: una fiambrera de moogle.
                Block(v, -13, -5, 13, 11, 3, Vg.Col(255, 178, 202), 1.6f);
                Round(v, -13.6f, -9, 13.6f, -3, 2.4f, Vg.Col(255, 214, 226), L, 1.5f);
                MogFace(v.At(new Vector2(0, 4)), 0.6f, Red, true);
                break;
        }
    }

    /// <summary>Un fruto seco: almendra (0), avellana (1), anacardo (2) o pasa (3).</summary>
    private static void MixPiece(Vg v, float r, int kind)
    {
        switch (kind)
        {
            case 0:
                Skin(v, Vg.Col(206, 136, 82), 1, new(0, -r * 1.3f), new(r * 0.9f, r * 0.1f), new(0, r), new(-r * 0.9f, r * 0.1f));
                v.Line(-r * 0.2f, -r * 0.7f, -r * 0.3f, r * 0.5f, Vg.Col(240, 190, 140), 0.8f);
                break;
            case 1:
                v.Circle(0, 0, r, Vg.Col(178, 108, 62), L, 1);
                v.Ellipse(0, -r * 0.6f, r * 0.7f, r * 0.34f, Vg.Col(240, 206, 158));
                v.Circle(-r * 0.36f, 0, r * 0.2f, Vg.Col(230, 172, 122));
                break;
            case 2:
                v.Arc(0, 0, r * 0.8f, r * 0.7f, 0.2f, 3.4f, L, r * 1.1f);
                v.Arc(0, 0, r * 0.8f, r * 0.7f, 0.24f, 3.36f, Vg.Col(250, 222, 164), r * 0.7f);
                break;
            default:
                v.Ellipse(0, 0, r * 0.9f, r * 0.74f, Vg.Col(170, 48, 78), L, 1);
                v.Curve(-r * 0.4f, -r * 0.2f, 0, -r * 0.5f, r * 0.4f, -r * 0.2f, Vg.Col(236, 128, 150), 0.8f);
                break;
        }
    }
}
