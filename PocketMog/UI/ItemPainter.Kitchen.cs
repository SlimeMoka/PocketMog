using System;
using System.Numerics;
using static PocketMog.UI.Craft;
using static PocketMog.UI.GardenPainter;

namespace PocketMog.UI;

/// <summary>Las piezas con las que se montan las comidas: vajilla con su esmalte, caldos, verduras cortadas, cristal, nata, miel, vapor...</summary>
public static partial class ItemPainter
{
    private static readonly uint Umbra = Vg.Col(62, 28, 40);

    private static uint Clear(uint col, float k) => Vg.WithAlpha(col, k);

    // ---------------- Luz y sombra ----------------

    /// <summary>Sombra que una cosa deja en lo que tiene debajo.</summary>
    private static void Under(Vg v, float x, float y, float rx, float ry, float k = 0.36f)
        => v.Soft(x + (rx * 0.12f), y + (ry * 0.24f), rx * 1.26f, ry * 1.3f, Umbra, k, 0.4f);

    /// <summary>Sombra en la mesa.</summary>
    private static void Table(Vg v, float x, float y, float rx, float ry = 2.4f)
    {
        v.Soft(x, y, rx * 1.2f, ry * 1.35f, Vg.Col(44, 24, 44), 0.34f, 0.2f);
        v.Soft(x, y - (ry * 0.2f), rx * 0.86f, ry * 0.7f, Vg.Col(44, 24, 44), 0.36f, 0.4f);
    }

    /// <summary>Brillo húmedo: un halo suave y, dentro, el reflejo nítido.</summary>
    private static void Wet(Vg v, float x, float y, float rx, float ry, float turn = 0, float k = 0.9f)
    {
        var e = v.At(new Vector2(x, y), turn);
        e.Soft(0, 0, rx * 1.7f, ry * 1.8f, White, k * 0.42f);
        e.Ellipse(0, 0, rx, ry, Clear(White, MathF.Max(0.6f, k)));
    }

    /// <summary>Trazo de luz que sigue un borde.</summary>
    private static void Shine(Vg v, float x0, float y0, float cx, float cy, float x1, float y1, float thick, float k = 0.85f)
    {
        v.Stroke(x0, y0, cx, cy, x1, y1, Clear(White, k * 0.3f), thick * 2.4f);
        v.Stroke(x0, y0, cx, cy, x1, y1, Clear(White, k), thick);
    }

    /// <summary>Poros, migas o motas repartidas por una elipse.</summary>
    private static void Specks(Vg v, float x, float y, float rx, float ry, int n, uint col, float r, int seed)
    {
        for (var i = 0; i < n; i++)
        {
            var (s, c) = MathF.SinCos((i * 2.4f) + seed);
            var k = MathF.Sqrt((i + 0.5f) / n);
            v.Ellipse(x + (c * rx * k), y + (s * ry * k), r * (0.7f + (Rnd(i, seed) * 0.7f)), r * (0.5f + (Rnd(i, seed + 1) * 0.5f)), col);
        }
    }

    /// <summary>Vapor: hilos que suben ondulando, blandos por los bordes, y se deshacen.</summary>
    private static void Steam(Vg v, float x, float y, float time)
    {
        const int n = 12;
        for (var i = 0; i < 3; i++)
        {
            var len = i == 1 ? 10.4f : 8;
            var bx = x + ((i - 1) * 4.4f);
            var by = y + (i == 1 ? 0.6f : 1.6f);
            var last = new Vector2(bx, by);
            var fade = 0f;
            for (var k = 1; k <= n; k++)
            {
                var t = k / (float)n;
                var p = new Vector2(bx + (MathF.Sin((t * 5.4f) - (time * 1.7f) + (i * 2)) * (0.5f + (t * 1.5f))), by - (t * len));
                var a = MathF.Sin(t * MathF.PI) * (0.5f + (0.16f * MathF.Sin((time * 1.3f) + i)));
                var w = 0.5f + (t * 1.5f);
                foreach (var s in new[] { -1f, 1f })
                    v.Veil(last, p, p + new Vector2(s * w, 0), last + new Vector2(s * (w - 0.12f), 0), Clear(White, fade), Clear(White, a), Clear(White, 0), Clear(White, 0));
                (last, fade) = (p, a);
            }
        }
    }

    // ---------------- Vajilla ----------------

    /// <summary>Plato llano de porcelana visto un poco desde arriba, con su cenefa.</summary>
    private static void Dishware(Vg v, float y, float rx, uint col, uint trim = 0)
    {
        var ry = rx * 0.35f;
        Table(v, 0, y + (ry * 0.62f), rx * 0.92f, 3);

        // El canto, el ala y el hondo.
        v.Ellipse(0, y + 1.1f, rx, ry, Vg.Mix(Vg.Darken(col, 0.3f), Vg.Col(120, 110, 160), 0.24f), L, 1.3f);
        v.Ellipse(0, y, rx - 0.3f, ry - 0.1f, col);
        if (trim != 0)
        {
            v.Ellipse(0, y, rx * 0.93f, ry * 0.92f, 0, trim, 0.9f);
            v.Ellipse(0, y, rx * 0.87f, ry * 0.855f, 0, Clear(trim, 0.7f), 0.4f);
            for (var i = 0; i < 26; i++)
            {
                var (s, c) = MathF.SinCos(i * MathF.Tau / 26);
                v.Ellipse(c * rx * 0.8f, y + (s * ry * 0.77f), 0.42f, 0.26f, Clear(trim, 0.85f));
            }
        }

        v.Ellipse(0, y + 0.2f, rx * 0.72f, ry * 0.66f, Vg.Mix(Vg.Darken(col, 0.17f), Vg.Col(150, 140, 190), 0.2f));
        v.Ellipse(0.1f, y + 0.55f, rx * 0.69f, ry * 0.59f, Vg.Lighten(col, 0.3f));

        // Reflejos del esmalte.
        v.Arc(0, y, rx * 0.96f, ry * 0.95f, 3.5f, 4.5f, Clear(White, 0.95f), 0.7f);
        v.Arc(0, y + 0.3f, rx * 0.97f, ry * 0.98f, 0.35f, 1.2f, Clear(White, 0.75f), 0.45f);
    }

    /// <summary>Cuenco con el caldo dentro. Después de los tropezones se llama a <see cref="Broth"/> para que queden medio hundidos.</summary>
    private static void Basin(Vg v, float y, float rx, float h, uint col, uint soup)
    {
        Table(v, 0, y + h + 0.9f, rx * 0.76f, 2.4f);

        // El pie.
        Round(v, -rx * 0.46f, y + h - 2.2f, rx * 0.46f, y + h + 1, 0.9f, Vg.Darken(col, 0.24f), L, 1.1f);
        v.Line(-rx * 0.34f, y + h + 0.2f, rx * 0.1f, y + h + 0.2f, Clear(Vg.Lighten(col, 0.4f), 0.8f), 0.4f);

        Skin(v, col, 1.4f, new(-rx, y), new(-rx * 0.4f, y + (rx * 0.16f)), new(rx * 0.4f, y + (rx * 0.16f)), new(rx, y), new(rx * 0.92f, y + (h * 0.44f)), new(rx * 0.62f, y + (h * 0.86f)), new(0, y + h), new(-rx * 0.62f, y + (h * 0.86f)), new(-rx * 0.92f, y + (h * 0.44f)));

        // Sombra bajo el borde, reflejo de ventana a la izquierda y luz de rebote a la derecha.
        v.Stroke(-rx * 0.92f, y + (rx * 0.17f), 0, y + (rx * 0.58f), rx * 0.92f, y + (rx * 0.17f), Clear(Umbra, 0.22f), 1.9f, 0.3f);
        Shine(v, -rx * 0.84f, y + (h * 0.3f), -rx * 0.8f, y + (h * 0.62f), -rx * 0.5f, y + (h * 0.86f), 1, 0.8f);
        v.Stroke(rx * 0.88f, y + (h * 0.4f), rx * 0.76f, y + (h * 0.74f), rx * 0.42f, y + (h * 0.94f), Clear(Vg.Lighten(col, 0.55f), 0.75f), 0.7f);

        // El borde, con su canto claro, y la pared de dentro en sombra.
        v.Ellipse(0, y, rx, rx * 0.36f, Vg.Lighten(col, 0.42f), L, 1.3f);
        v.Ellipse(0, y + 0.35f, rx * 0.91f, rx * 0.305f, Vg.Mix(Vg.Darken(col, 0.42f), Umbra, 0.2f));
        v.Arc(0, y, rx * 0.955f, rx * 0.332f, 3.4f, 4.6f, Clear(White, 0.95f), 0.6f);
        v.Ellipse(0, y + 0.9f, rx * 0.86f, rx * 0.26f, Vg.Darken(soup, 0.3f));
        v.Ellipse(0, y + 1.05f, rx * 0.835f, rx * 0.24f, soup);
        v.Soft(-rx * 0.2f, y + 0.6f, rx * 0.5f, rx * 0.1f, Vg.Lighten(soup, 0.6f), 0.6f);
    }

    /// <summary>El caldo de delante, que tapa la base de los tropezones, con sus reflejos y sus gotitas de aceite.</summary>
    private static void Broth(Vg v, float y, float rx, uint soup)
    {
        Span<Vector2> p = stackalloc Vector2[26];
        for (var i = 0; i < 13; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.PI / 12);
            p[i] = new Vector2(c * rx * 0.83f, y + 1.05f + (s * rx * 0.24f));
        }

        for (var i = 0; i < 13; i++)
            p[13 + i] = new Vector2((-0.76f + (i * 0.1267f)) * rx, y + 1.7f + (MathF.Sin(i * 1.9f) * 0.34f));
        var from = v;
        from.Flat = true;
        from.Fan(new Vector2(0, y + 2.4f), p, soup);
        v.Soft(0, y + (rx * 0.21f), rx * 0.62f, rx * 0.08f, Vg.Darken(soup, 0.3f), 0.34f);
        v.Stroke(-rx * 0.6f, y + (rx * 0.16f), -rx * 0.1f, y + (rx * 0.29f), rx * 0.36f, y + (rx * 0.235f), Clear(Vg.Lighten(soup, 0.62f), 0.9f), 0.7f);
        foreach (var (a, b, r) in new[] { (0.56f, 0.1f, 0.9f), (0.44f, 0.135f, 0.5f), (-0.66f, 0.09f, 0.7f), (-0.36f, 0.15f, 0.45f), (0.1f, 0.15f, 0.55f) })
        {
            v.Ellipse(a * rx, y + (b * rx), r, r * 0.6f, Vg.Lighten(soup, 0.36f), Clear(Vg.Darken(soup, 0.3f), 0.6f), 0.3f);
            v.Ellipse((a * rx) - (r * 0.3f), y + (b * rx) - (r * 0.16f), r * 0.3f, r * 0.2f, White);
        }
    }

    /// <summary>Taza con asa: cuerpo esmaltado, borde y bebida.</summary>
    private static void Mug(Vg v, float w, float top, float bottom, uint col, uint drink, int handle = 1)
    {
        var mid = (top + bottom) / 2;
        if (handle != 0)
        {
            var (a, b) = (handle > 0 ? -1.5f : 1.64f, handle > 0 ? 1.5f : 4.64f);
            v.Arc(handle * (w - 0.6f), mid - 0.6f, 5, 4.8f, a, b, Vg.Mix(L, Vg.Darken(col, 0.6f), 0.5f), 4);
            v.Arc(handle * (w - 0.6f), mid - 0.6f, 5, 4.8f, a, b, Vg.Darken(col, 0.14f), 2.6f);
            v.Arc(handle * (w - 0.6f), mid - 1, 5.2f, 4.8f, a + 0.2f, b - 1, Clear(Vg.Lighten(col, 0.7f), 0.95f), 0.8f);
        }

        Skin(v, col, 1.4f, new(-w, top), new(-w * 0.4f, top + 1.4f), new(w * 0.4f, top + 1.4f), new(w, top), new(w * 0.98f, mid), new(w * 0.74f, bottom - 1), new(w * 0.4f, bottom), new(-w * 0.4f, bottom), new(-w * 0.74f, bottom - 1), new(-w * 0.98f, mid));
        v.Stroke(-w * 0.92f, top + 1.8f, 0, top + (w * 0.56f), w * 0.92f, top + 1.8f, Clear(Umbra, 0.18f), 1.6f, 0.3f);
        Shine(v, -w * 0.8f, top + 3.4f, -w * 0.86f, mid + 1, -w * 0.6f, bottom - 2.6f, 1.2f);
        v.Stroke(w * 0.88f, top + 4, w * 0.86f, mid + 2, w * 0.62f, bottom - 2, Clear(Vg.Lighten(col, 0.6f), 0.7f), 0.7f);
        v.Ellipse(0, top, w, w * 0.32f, Vg.Lighten(col, 0.5f), L, 1.2f);
        v.Ellipse(0, top + 0.4f, w * 0.88f, w * 0.255f, Vg.Mix(Vg.Darken(col, 0.4f), Umbra, 0.2f));
        v.Arc(0, top, w * 0.94f, w * 0.29f, 3.4f, 4.7f, White, 0.6f);
        v.Ellipse(0, top + 0.8f, w * 0.82f, w * 0.21f, Vg.Darken(drink, 0.26f));
        v.Ellipse(0, top + 0.95f, w * 0.78f, w * 0.185f, drink);
        v.Soft(-w * 0.2f, top + 0.7f, w * 0.46f, w * 0.09f, Vg.Lighten(drink, 0.65f), 0.75f);
        v.Arc(0, top + 0.9f, w * 0.7f, w * 0.15f, 0.3f, 1.3f, Clear(Vg.Lighten(drink, 0.7f), 0.9f), 0.5f);
        v.Circle(w * 0.36f, top + 0.4f, 0.5f, Vg.Lighten(drink, 0.5f), Clear(Vg.Darken(drink, 0.3f), 0.6f), 0.3f);
        v.Circle(w * 0.48f, top + 0.8f, 0.34f, Vg.Lighten(drink, 0.5f), Clear(Vg.Darken(drink, 0.3f), 0.6f), 0.3f);
    }

    /// <summary>Palillos lacados apoyados en el cuenco.</summary>
    private static void Chopsticks(Vg v, float x0, float y0, float x1, float y1, uint col)
    {
        for (var i = 0; i < 2; i++)
        {
            var o = i * 2.6f;
            var (a, b) = (new Vector2(x0 + o, y0 + (o * 0.4f)), new Vector2(x1 + (o * 0.5f), y1 + o));
            Vector2 K(float k) => Vector2.Lerp(a, b, k);
            v.Line(a.X, a.Y, b.X, b.Y, Vg.Mix(L, Vg.Darken(col, 0.6f), 0.5f), 2.4f);
            v.Line(a.X, a.Y, b.X, b.Y, col, 1.5f);
            var (c0, c1) = (K(0.06f), K(0.26f));
            v.Line(c0.X, c0.Y, c1.X, c1.Y, Gold, 1.5f);
            var (d0, d1) = (K(0.13f), K(0.18f));
            v.Line(d0.X, d0.Y, d1.X, d1.Y, col, 1.5f);
            var (e0, e1) = (K(0.04f), K(0.9f));
            v.Line(e0.X - 0.35f, e0.Y - 0.3f, e1.X - 0.35f, e1.Y - 0.3f, Clear(White, 0.6f), 0.45f);
        }
    }

    /// <summary>Pajita a rayas, con su brillo.</summary>
    private static void Straw(Vg v, float x0, float y0, float x1, float y1, uint col)
    {
        v.Line(x0, y0, x1, y1, Vg.Mix(L, Vg.Darken(col, 0.6f), 0.5f), 3.1f);
        v.Line(x0, y0, x1, y1, White, 2.1f);
        var d = new Vector2(x1 - x0, y1 - y0);
        var n = (int)(d.Length() / 2.6f);
        for (var i = 0; i < n; i++)
        {
            var p = new Vector2(x0, y0) + (d * ((i + 0.3f) / n));
            var q = p + (d * (0.5f / n));
            v.Line(p.X, p.Y, q.X, q.Y, col, 2.1f);
        }

        v.Line(x0 - 0.5f, y0, x1 - 0.5f, y1, Clear(White, 0.75f), 0.5f);
        v.Ellipse(x1, y1, 1.15f, 0.6f, Vg.Darken(col, 0.45f), Vg.Mix(L, col, 0.3f), 0.5f);
    }

    /// <summary>Vaso de cristal con su bebida en dos tonos. <paramref name="w0"/>: medio ancho de arriba; <paramref name="w1"/>: el de abajo.</summary>
    private static void Glass(Vg v, float w0, float w1, float top, float bottom, float fill, uint drink, uint low, float time)
    {
        float W(float y) => w0 + ((w1 - w0) * (y - top) / (bottom - top));
        Table(v, 0.6f, bottom + 0.5f, w1 * 1.3f, 2);

        // La luz que pasa por la bebida y cae en la mesa.
        v.Soft(w1 * 0.7f, bottom + 0.9f, w1 * 0.9f, 1.4f, drink, 0.6f);
        var edge = Vg.Col(104, 128, 158);
        v.Poly(new Vector2[] { new(-w0, top), new(w0, top), new(w1, bottom - 1), new(w1 - 1.2f, bottom + 0.6f), new(-w1 + 1.2f, bottom + 0.6f), new(-w1, bottom - 1) }, Vg.Col(222, 240, 250, 150), edge, 1.4f);

        // Bebida: más densa abajo, clara por el centro.
        const int rows = 6;
        for (var i = 0; i < rows; i++)
        {
            var (y0, y1) = (fill + ((bottom - 1.6f - fill) * i / rows), fill + ((bottom - 1.6f - fill) * (i + 1) / rows));
            var (c0, c1) = (Vg.Mix(drink, low, i / (float)rows), Vg.Mix(drink, low, (i + 1f) / rows));
            var (a, b) = (W(y0) - 1, W(y1) - 1);
            foreach (var s in new[] { -1f, 1f })
                v.Veil(new Vector2(s * a, y0), new Vector2(0, y0), new Vector2(0, y1), new Vector2(s * b, y1), Vg.Darken(c0, 0.16f), Vg.Lighten(c0, 0.2f), Vg.Lighten(c1, 0.2f), Vg.Darken(c1, 0.16f));
        }

        var f = W(fill) - 1;
        v.Ellipse(0, fill, f, f * 0.2f, Vg.Lighten(drink, 0.4f), Clear(Vg.Darken(drink, 0.2f), 0.8f), 0.4f);
        for (var i = 0; i < 6; i++)
        {
            // Burbujas que suben.
            var k = ((time * 0.3f) + Rnd(i, 71)) % 1;
            var y = bottom - 2.4f - (k * (bottom - 3.4f - fill));
            var x = (Rnd(i, 72) - 0.5f) * 1.5f * (W(y) - 1);
            v.Circle(x, y, 0.4f + (Rnd(i, 73) * 0.3f), Clear(White, 0.55f), Clear(White, 0.9f), 0.25f);
        }
    }

    /// <summary>Lo de delante del vaso: culo grueso, reflejos y borde.</summary>
    private static void GlassFront(Vg v, float w0, float w1, float top, float bottom)
    {
        var h = bottom - top;
        float W(float y) => w0 + ((w1 - w0) * (y - top) / h);
        v.Ellipse(0, bottom - 0.9f, w1 - 0.8f, 1.1f, Clear(White, 0.62f));
        v.Arc(0, bottom - 0.9f, w1 - 0.9f, 1.1f, 0.2f, 2.9f, Vg.Col(120, 146, 176, 190), 0.4f);
        var (a, b) = (top + (h * 0.13f), top + (h * 0.84f));
        v.Poly(new Vector2[] { new(-W(a) + 1.2f, a), new(-W(a) + 3, a), new(-W(b) + 2.5f, b), new(-W(b) + 1.3f, b) }, Clear(White, 0.62f));
        v.Poly(new Vector2[] { new(-W(a) + 3.7f, a + 1), new(-W(a) + 4.2f, a + 1), new(-W(b) + 3.4f, b - 3), new(-W(b) + 3, b - 3) }, Clear(White, 0.6f));
        v.Line(W(a) - 1.1f, a + 1, W(b) - 1.1f, b, Clear(White, 0.6f), 0.6f);
        v.Ellipse(0, top, w0, w0 * 0.23f, Vg.Col(255, 255, 255, 60), Vg.Col(104, 128, 158), 1.1f);
        v.Arc(0, top, w0 * 0.96f, w0 * 0.21f, 0.3f, 2.8f, Clear(White, 0.95f), 0.5f);

        // Gotas de frío por fuera.
        foreach (var (x, y, r) in new[] { (0.62f, 0.34f, 0.6f), (0.42f, 0.62f, 0.45f), (-0.2f, 0.74f, 0.4f), (0.7f, 0.7f, 0.5f), (0.12f, 0.46f, 0.32f) })
        {
            var (px, py) = (x * W(top + (h * y)), top + (h * y));
            v.Ellipse(px, py, r, r * 1.3f, Clear(White, 0.6f), Vg.Col(120, 146, 176, 150), 0.25f);
            v.Circle(px - (r * 0.25f), py - (r * 0.4f), r * 0.3f, White);
        }
    }

    /// <summary>Cubito de hielo, con sus caras y sus reflejos.</summary>
    private static void Ice(Vg v, float x, float y, float r, float turn)
    {
        var c = v.At(new Vector2(x, y), turn);
        Round(c, -r, -r, r, r, r * 0.34f, Vg.Col(236, 248, 255, 178), Vg.Col(255, 255, 255, 235), 0.6f);
        c.Poly(new Vector2[] { new(-r * 0.7f, -r * 0.74f), new(r * 0.5f, -r * 0.74f), new(r * 0.16f, -r * 0.3f), new(-r * 0.66f, -r * 0.26f) }, Clear(White, 0.8f));
        c.Line(r * 0.6f, -r * 0.4f, r * 0.6f, r * 0.6f, Clear(White, 0.6f), 0.5f);
        c.Line(-r * 0.4f, r * 0.62f, r * 0.3f, r * 0.62f, Vg.Col(150, 190, 220, 150), 0.4f);
    }

    // ---------------- Ingredientes ----------------

    /// <summary>Rodaja de cítrico: corteza con poros, blanco y gajos con su fibra.</summary>
    private static void Wheel(Vg v, float x, float y, float r, uint rind, uint flesh, float turn = 0, float flat = 1)
    {
        v.Ellipse(x + (r * 0.05f), y + (r * 0.14f), r, r * flat, Vg.Darken(rind, 0.24f), L, MathF.Max(0.7f, r * 0.18f));
        var f = v;
        f.Flat = true;
        f.Ellipse(x, y, r * 0.97f, r * 0.97f * flat, rind);
        f.Ellipse(x, y, r * 0.84f, r * 0.84f * flat, Vg.Lighten(rind, 0.84f));
        const int n = 8;
        Span<Vector2> g = stackalloc Vector2[7];
        for (var i = 0; i < n; i++)
        {
            var a = turn + (i * MathF.Tau / n);
            for (var k = 0; k < 7; k++)
            {
                var (rr, da) = k switch { 0 => (0.14f, 0f), 1 => (0.46f, -0.3f), 2 => (0.7f, -0.33f), 3 => (0.76f, -0.12f), 4 => (0.76f, 0.12f), 5 => (0.7f, 0.33f), _ => (0.46f, 0.3f) };
                var (s, c) = MathF.SinCos(a + da);
                g[k] = new Vector2(x + (c * rr * r), y + (s * rr * r * flat));
            }

            f.Poly(g, flesh);
            if (r * v.Scale < 9)
                continue;
            var (s1, c1) = MathF.SinCos(a);
            v.Stroke(x + (c1 * r * 0.26f), y + (s1 * r * 0.26f * flat), x + (c1 * r * 0.5f), y + (s1 * r * 0.5f * flat), x + (c1 * r * 0.72f), y + (s1 * r * 0.72f * flat), Clear(Vg.Darken(rind, 0.06f), 0.5f), r * 0.1f);
            v.Stroke(x + (MathF.Cos(a + 0.16f) * r * 0.36f), y + (MathF.Sin(a + 0.16f) * r * 0.36f * flat), x + (c1 * r * 0.55f), y + (s1 * r * 0.55f * flat), x + (MathF.Cos(a + 0.14f) * r * 0.7f), y + (MathF.Sin(a + 0.14f) * r * 0.7f * flat), Clear(White, 0.7f), r * 0.05f);
        }

        f.Ellipse(x, y, r * 0.11f, r * 0.11f * flat, Vg.Lighten(rind, 0.9f));
        v.Arc(x, y, r * 0.91f, r * 0.91f * flat, 3.4f, 4.7f, Clear(White, 0.85f), r * 0.07f);
    }

    /// <summary>Rodaja de tomate con sus huecos de gelatina y sus pepitas.</summary>
    private static void Slice(Vg v, float x, float y, float r, float flat, uint col)
    {
        Under(v, x, y + (r * 0.2f), r, r * flat, 0.3f);
        v.Ellipse(x, y + (r * 0.18f), r, r * flat, Vg.Darken(col, 0.32f), L, MathF.Max(0.6f, r * 0.17f));
        var f = v;
        f.Flat = true;
        f.Ellipse(x, y, r * 0.97f, r * flat * 0.95f, Vg.Darken(col, 0.04f));
        f.Ellipse(x, y, r * 0.86f, r * flat * 0.83f, Vg.Lighten(col, 0.24f));
        const int n = 5;
        for (var i = 0; i < n; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / n) + 0.5f);
            var e = v.At(new Vector2(x + (c * r * 0.47f), y + (s * r * 0.47f * flat)), 0);
            e.Stretch *= new Vector2(1, flat);
            var q = e.At(Vector2.Zero, (i * MathF.Tau / n) + 0.5f);
            q.Ellipse(0, 0, r * 0.27f, r * 0.23f, Vg.Mix(col, Vg.Col(255, 150, 70), 0.6f), Clear(Vg.Darken(col, 0.2f), 0.7f), r * 0.05f);
            foreach (var k in new[] { -1f, 0f, 1f })
                q.Ellipse(r * 0.06f * (1 - MathF.Abs(k)), k * r * 0.12f, r * 0.075f, r * 0.05f, Vg.Col(255, 240, 186));
        }

        f.Ellipse(x, y, r * 0.13f, r * 0.13f * flat, Vg.Lighten(col, 0.5f));
        v.Arc(x, y, r * 0.88f, r * 0.86f * flat, 3.3f, 4.6f, Clear(White, 0.9f), r * 0.09f);
        v.Ellipse(x + (r * 0.4f), y - (r * 0.4f * flat), r * 0.11f, r * 0.08f * flat, Clear(White, 0.85f));
    }

    /// <summary>Moneda de verdura (zanahoria, pepino, calabacín, rábano): canto, borde de un color y centro de otro, con sus radios.</summary>
    private static void Coin(Vg v, float x, float y, float r, uint edge, uint inside, float flat = 0.6f, bool seeds = false)
    {
        Under(v, x, y + (r * 0.24f), r, r * flat, 0.3f);
        v.Ellipse(x, y + (r * 0.26f), r, r * flat, Vg.Darken(edge, 0.3f), L, MathF.Max(0.6f, r * 0.2f));
        var f = v;
        f.Flat = true;
        f.Ellipse(x, y, r * 0.97f, r * flat * 0.95f, edge);
        f.Ellipse(x, y, r * 0.8f, r * flat * 0.78f, inside);
        v.Soft(x - (r * 0.2f), y - (r * 0.24f * flat), r * 0.6f, r * 0.5f * flat, Vg.Lighten(inside, 0.6f), 0.7f);
        for (var i = 0; i < 9; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 9) + 0.2f);
            if (seeds)
            {
                var (sx, sy) = (x + (c * r * 0.46f), y + (s * r * 0.46f * flat));
                v.Ellipse(sx, sy, r * 0.11f, r * 0.09f * flat, Vg.Lighten(inside, 0.75f), Clear(Vg.Darken(edge, 0.1f), 0.6f), r * 0.04f);
            }
            else
            {
                v.Stroke(x + (c * r * 0.28f), y + (s * r * 0.28f * flat), x + (c * r * 0.5f), y + (s * r * 0.5f * flat), x + (c * r * 0.74f), y + (s * r * 0.74f * flat), Clear(Vg.Mix(edge, inside, 0.3f), 0.8f), r * 0.07f);
            }
        }

        if (!seeds)
            f.Ellipse(x, y, r * 0.24f, r * 0.24f * flat, Vg.Mix(edge, inside, 0.45f));
        v.Arc(x, y, r * 0.88f, r * 0.86f * flat, 3.3f, 4.7f, Clear(White, 0.85f), r * 0.09f);
    }

    /// <summary>Hoja de ensalada de borde rizado, de la raíz a la punta, con su nervio y sus venas.</summary>
    private static void Ruffle(Vg v, Vector2 root, Vector2 tip, float width, uint col, float seed)
    {
        const int n = 11;
        var d = tip - root;
        var o = new Vector2(-d.Y, d.X) / MathF.Max(0.01f, d.Length()) * width;
        Span<Vector2> p = stackalloc Vector2[(n * 2) + 1];
        Vector2 Edge(float t, float side, float inset)
        {
            var w = MathF.Pow(MathF.Sin(MathF.PI * MathF.Min(1, (0.07f + (t * 0.86f)))), 0.62f) * (0.55f + (0.45f * t)) * (1 + (inset * 0.17f * MathF.Sin((t * 21) + seed + (side * 1.3f))));
            return root + (d * t * (1 - (0.05f * (1 - inset)))) + (o * (side * w));
        }

        for (var i = 0; i < n; i++)
        {
            p[i] = Edge(i / (n - 1f), -1, 1);
            p[(n * 2) - i] = Edge(i / (n - 1f), 1, 1);
        }

        p[n] = tip + (d * 0.07f);
        var mid = root + (d * 0.58f);
        v.Fan(mid, p, col, L, 0.85f);
        var big = width * v.Scale > 9;
        if (big)
        {
            // El rizo del borde coge la luz.
            for (var i = 2; i < n - 1; i++)
            {
                var (a, b) = (Edge(i / (n - 1f), -1, 0.9f), Edge((i + 0.9f) / (n - 1f), -1, 0.9f));
                var c = Vector2.Lerp((a + b) / 2, mid, 0.22f);
                v.Stroke(a.X, a.Y, c.X, c.Y, b.X, b.Y, Clear(Vg.Lighten(col, 0.6f), 0.7f), width * 0.13f);
            }
        }

        var end = root + (d * 0.9f);
        v.Stroke(root.X, root.Y, mid.X, mid.Y, end.X, end.Y, Clear(Vg.Lighten(col, 0.78f), 0.95f), width * 0.26f, 0.2f);
        if (!big)
            return;
        for (var i = 0; i < 4; i++)
        {
            var t = 0.24f + (i * 0.17f);
            foreach (var side in new[] { -1f, 1f })
            {
                var a = root + (d * t);
                var b = Vector2.Lerp(a, Edge(MathF.Min(0.96f, t + 0.16f), side, 0), 0.82f);
                var c = ((a + b) / 2) + (d * 0.03f);
                v.Stroke(a.X, a.Y, c.X, c.Y, b.X, b.Y, Clear(Vg.Lighten(col, 0.66f), 0.7f), width * 0.09f, 0.2f);
            }
        }
    }

    /// <summary>Mata de lechuga: hojas rizadas en abanico, las de detrás más oscuras.</summary>
    private static void Greens(Vg v, float x, float y, float r, uint col, float seed = 0)
    {
        Under(v, x, y, r, r * 0.8f, 0.24f);
        for (var i = 0; i < 6; i++)
        {
            var k = i switch { 0 => -1f, 1 => 1f, 2 => -0.56f, 3 => 0.56f, 4 => -0.12f, _ => 0.24f };
            var (s, c) = MathF.SinCos((-MathF.PI / 2) + (k * 1.7f) + (MathF.Sin(seed + i) * 0.12f));
            var len = r * (i < 4 ? 1.22f : 0.94f);
            var root = new Vector2(x - (c * r * 0.1f), y + (r * 0.44f));
            Ruffle(v, root, new Vector2(x + (c * len), y + (r * 0.24f) + (s * len)), r * (i < 4 ? 0.46f : 0.42f), i < 2 ? Vg.Darken(col, 0.18f) : i < 4 ? col : Vg.Lighten(col, 0.24f), seed + (i * 1.7f));
        }
    }

    /// <summary>Dado de tubérculo o de carne visto desde arriba: tres caras, cantos comidos y brillo de guiso.</summary>
    private static void Chunk(Vg v, float x, float y, float r, uint col, float turn = 0)
    {
        Under(v, x, y + (r * 0.4f), r, r * 0.7f);
        var c = v.At(new Vector2(x, y), turn);
        Vector2 Q(float a, float b) => new(a * r, b * r);
        var line = MathF.Max(0.6f, r * 0.26f);

        // Silueta, cara de arriba, frente y costado.
        c.Poly(new[] { Q(-1, -0.42f), Q(-0.86f, -0.62f), Q(-0.1f, -0.98f), Q(0.16f, -0.98f), Q(0.92f, -0.66f), Q(1.02f, -0.48f), Q(0.98f, 0.42f), Q(0.84f, 0.6f), Q(0.12f, 0.96f), Q(-0.1f, 0.96f), Q(-0.88f, 0.6f), Q(-1, 0.42f) }, Vg.Darken(col, 0.14f), L, line);
        var f = c;
        f.Flat = true;
        f.Poly(new[] { Q(0.06f, -0.08f), Q(0.94f, -0.46f), Q(0.9f, 0.42f), Q(0.06f, 0.84f) }, Vg.Mix(Vg.Darken(col, 0.3f), Umbra, 0.1f));
        f.Poly(new[] { Q(-0.9f, -0.42f), Q(0, -0.06f), Q(0, 0.84f), Q(-0.88f, 0.42f) }, Vg.Darken(col, 0.06f));
        f.Poly(new[] { Q(-0.86f, -0.5f), Q(-0.04f, -0.88f), Q(0.12f, -0.88f), Q(0.88f, -0.54f), Q(0.1f, -0.16f), Q(-0.06f, -0.16f) }, Vg.Lighten(col, 0.34f));
        c.Stroke(-r * 0.86f, -r * 0.42f, -r * 0.4f, -r * 0.24f, r * 0.02f, -r * 0.08f, Clear(White, 0.75f), r * 0.1f);
        c.Stroke(r * 0.02f, -r * 0.04f, r * 0.04f, r * 0.4f, r * 0.02f, r * 0.8f, Clear(Vg.Lighten(col, 0.5f), 0.6f), r * 0.08f);
        c.Ellipse(-r * 0.2f, -r * 0.58f, r * 0.26f, r * 0.1f, Clear(White, 0.85f));
        foreach (var (a, b) in new[] { (-0.62f, 0.12f), (-0.32f, 0.4f), (-0.58f, 0.36f), (0.4f, 0.24f), (0.66f, -0.02f) })
            c.Ellipse(a * r, b * r, r * 0.06f, r * 0.045f, Clear(Vg.Darken(col, 0.42f), 0.6f));
    }

    /// <summary>Huevo de yema tierna, partido.</summary>
    private static void Egg(Vg v, float x, float y, float r, float turn = 0)
    {
        Under(v, x, y, r, r * 0.8f);
        var c = v.At(new Vector2(x, y), turn);
        c.Ellipse(0, r * 0.1f, r, r * 0.8f, Vg.Col(232, 220, 214), L, 0.95f);
        c.Ellipse(0, 0, r * 0.96f, r * 0.74f, Vg.Col(255, 253, 248));
        c.Ellipse(r * 0.07f, r * 0.02f, r * 0.57f, r * 0.49f, Vg.Col(236, 146, 32));
        c.Ellipse(r * 0.07f, r * 0.01f, r * 0.49f, r * 0.42f, Vg.Col(255, 184, 48));
        c.Soft(r * 0.14f, r * 0.12f, r * 0.34f, r * 0.24f, Vg.Col(255, 120, 20), 0.6f);
        c.Ellipse(-r * 0.1f, -r * 0.14f, r * 0.17f, r * 0.09f, Clear(White, 0.95f));
        c.Arc(0, 0, r * 0.84f, r * 0.62f, 3.3f, 4.6f, White, r * 0.08f);
    }

    /// <summary>Pescado ya cocinado, de lado y mirando a la izquierda (de -15 a 15).</summary>
    private static void Cooked(Vg v, uint col, bool grill)
    {
        var (belly, back) = (Vg.Lighten(col, 0.55f), Vg.Darken(col, 0.24f));
        Skin(v, Vg.Darken(col, 0.1f), 1.1f, new(9, 0), new(12.6f, -4), new(16.2f, -6.4f), new(14.4f, 0), new(16.2f, 5.6f), new(12.4f, 3.8f));
        for (var i = -2; i <= 2; i++)
            v.Stroke(11, i * 0.3f, 13, i * 1.2f, 15 - (MathF.Abs(i) < 1 ? 1 : 0), i * 2.4f, Clear(Vg.Darken(col, 0.42f), 0.75f), 0.5f);
        Skin(v, Vg.Darken(col, 0.14f), 1, new(-4.6f, -4), new(-1, -8.6f), new(5, -7.6f), new(6.4f, -3.4f));
        for (var i = 0; i < 5; i++)
            v.Stroke(-3 + (i * 1.9f), -4.4f, -1.6f + (i * 1.6f), -6, -0.4f + (i * 1.3f), -7.7f, Clear(Vg.Darken(col, 0.42f), 0.75f), 0.45f);
        Skin(v, Vg.Darken(col, 0.14f), 0.9f, new(-3, 4.4f), new(0, 7.4f), new(3.4f, 4.2f));
        Skin(v, col, 1.3f, new(-15, 0.6f), new(-11, -4), new(-4, -6), new(4, -4.6f), new(11, -0.8f), new(11, 0.8f), new(4, 4.4f), new(-4, 5.6f), new(-11, 4.4f));

        // Lomo tostado y vientre claro.
        v.Stroke(-11, -3.2f, -2, -6.4f, 9, -1.2f, Clear(back, 0.6f), 2.6f, 0.2f);
        v.Stroke(-10.6f, 2.8f, -2, 6, 8, 1.6f, Clear(belly, 0.92f), 2.6f, 0.2f);
        for (var row = 0; row < 3; row++)
        {
            for (var i = 0; i < 6; i++)
            {
                var (sx, sy) = (-5.4f + (i * 2.4f) + ((row % 2) * 1.2f), -2.4f + (row * 2));
                v.Arc(sx, sy, 1.3f, 1.2f, -1.35f, 1.35f, Clear(back, 0.7f), 0.5f);
                v.Arc(sx - 0.35f, sy, 1.2f, 1, -1, 0.3f, Clear(belly, 0.7f), 0.35f);
            }
        }

        // Agalla y aleta del costado.
        v.Stroke(-7.4f, -4.2f, -5.2f, 0, -7.6f, 4.2f, Clear(Vg.Darken(col, 0.5f), 0.9f), 1);
        Skin(v, Vg.Darken(col, 0.06f), 0.8f, new(-4.6f, 0.8f), new(-1.6f, -0.2f), new(0.4f, 1.8f), new(-2, 3), new(-4.4f, 2.4f));
        if (grill)
        {
            for (var i = 0; i < 4; i++)
            {
                var gx = -3.4f + (i * 3.4f);
                v.Stroke(gx + 1, -4.6f + (i * 0.7f), gx, 0, gx - 0.8f, 4.2f - (i * 0.6f), Vg.Col(146, 74, 34, 130), 2);
                v.Stroke(gx + 1, -4.4f + (i * 0.7f), gx, 0, gx - 0.8f, 4 - (i * 0.6f), Vg.Col(88, 42, 28, 230), 1);
            }
        }

        v.Circle(-11, -0.8f, 1.75f, Vg.Col(250, 246, 236), L, 0.8f);
        v.Circle(-11.2f, -0.7f, 1, Vg.Col(52, 38, 48));
        v.Circle(-11.6f, -1.1f, 0.36f, White);
        v.Stroke(-14.7f, 1.4f, -13.4f, 2.3f, -12, 1.8f, L, 0.8f);
        Shine(v, -9.4f, -3.9f, -3, -6, 4, -3.4f, 0.75f, 0.85f);
    }

    /// <summary>Fresa entera con sus pepitas y su corona de hojas.</summary>
    private static void Strawberry(Vg v, float x, float y, float r, uint col = 0)
    {
        col = col == 0 ? Red : col;
        Under(v, x, y + (r * 0.3f), r * 0.9f, r * 0.8f, 0.3f);
        Skin(v, col, MathF.Max(0.8f, r * 0.24f), new(x - r, y - (r * 0.3f)), new(x - (r * 0.4f), y - (r * 0.8f)), new(x + (r * 0.4f), y - (r * 0.8f)), new(x + r, y - (r * 0.3f)), new(x + (r * 0.62f), y + (r * 0.6f)), new(x, y + (r * 1.22f)), new(x - (r * 0.62f), y + (r * 0.6f)));
        foreach (var (a, b) in new[] { (-0.6f, -0.16f), (-0.18f, -0.24f), (0.26f, -0.22f), (0.64f, -0.12f), (-0.4f, 0.2f), (0.02f, 0.16f), (0.44f, 0.22f), (-0.2f, 0.58f), (0.22f, 0.58f), (0, 0.92f) })
        {
            v.Ellipse(x + (a * r), y + (b * r) + (r * 0.03f), r * 0.1f, r * 0.13f, Clear(Vg.Darken(col, 0.42f), 0.75f));
            v.Ellipse(x + (a * r), y + (b * r), r * 0.065f, r * 0.1f, Vg.Col(255, 230, 130));
        }

        Wet(v, x - (r * 0.42f), y - (r * 0.34f), r * 0.24f, r * 0.13f, -0.6f);
        foreach (var i in new[] { -2, 2, -1, 1, 0 })
            MogPainter.Feather(v, new Vector2(x, y - (r * 0.62f)), new Vector2(x + (i * r * 0.42f), y - (r * (1.28f - (MathF.Abs(i) * 0.33f)))), r * 0.2f, i % 2 == 0 ? Herb : Vg.Lighten(Herb, 0.2f), L, 0.6f);
    }

    /// <summary>Copo de nata montada, en espiral, con los surcos de la boquilla.</summary>
    private static void Whip(Vg v, float x, float y, float r, uint col = 0)
    {
        col = col == 0 ? Vg.Col(255, 249, 238) : col;
        var line = Vg.Mix(L, Vg.Darken(col, 0.4f), 0.62f);
        var groove = Clear(Vg.Mix(col, Vg.Col(206, 160, 172), 0.5f), 0.55f);
        Under(v, x, y + (r * 0.1f), r, r * 0.46f, 0.26f);
        foreach (var (dy, w, h, lean) in new[] { (0f, 1f, 0.48f, 0f), (-0.46f, 0.74f, 0.4f, 0.06f), (-0.88f, 0.47f, 0.3f, 0.02f) })
        {
            var (cx, cy) = (x + (lean * r), y + (dy * r));
            v.Ellipse(cx, cy, w * r, h * r, col, line, MathF.Min(0.75f, r * 0.2f));
            for (var i = -1; i <= 2; i++)
            {
                var gx = cx + ((i - 0.3f) * w * r * 0.46f);
                v.Stroke(gx - (r * 0.16f), cy - (h * r * 0.1f), gx + (r * 0.04f), cy + (h * r * 0.5f), gx + (r * 0.26f), cy + (h * r * 0.66f), groove, r * 0.11f, 0.05f);
            }

            v.Stroke(cx - (w * r * 0.82f), cy + (h * r * 0.1f), cx - (w * r * 0.74f), cy - (h * r * 0.6f), cx - (w * r * 0.1f), cy - (h * r * 0.76f), White, r * 0.13f);
        }

        Skin(v, col, MathF.Min(0.7f, r * 0.18f), new(x - (r * 0.26f), y - (r * 1.02f)), new(x - (r * 0.1f), y - (r * 1.34f)), new(x + (r * 0.26f), y - (r * 1.7f)), new(x + (r * 0.24f), y - (r * 1.28f)), new(x + (r * 0.32f), y - (r * 1)), new(x, y - (r * 0.9f)));
    }

    /// <summary>Cereza con su rabito.</summary>
    private static void Cherry(Vg v, float x, float y, float r)
    {
        Under(v, x, y + (r * 0.4f), r, r * 0.8f, 0.3f);
        v.Curve(x, y - (r * 0.6f), x + (r * 0.2f), y - (r * 2), x + (r * 1.5f), y - (r * 2.5f), L, 1.1f);
        v.Curve(x, y - (r * 0.6f), x + (r * 0.2f), y - (r * 2), x + (r * 1.5f), y - (r * 2.5f), Vg.Col(126, 150, 72), 0.6f);
        Berry(v, x, y, r, Vg.Col(222, 34, 62));
        v.Stroke(x - (r * 0.3f), y - (r * 0.56f), x, y - (r * 0.36f), x + (r * 0.34f), y - (r * 0.58f), Clear(Vg.Col(110, 10, 34), 0.75f), r * 0.16f);
    }

    /// <summary>Miel o sirope: masa dorada y transparente, con el canto oscuro y la luz atravesándola.</summary>
    private static void Syrup(Vg v, uint col, params Vector2[] pts)
    {
        Skin(v, col, 0.9f, pts);
        var (lo, hi) = (pts[0], pts[0]);
        foreach (var p in pts)
            (lo, hi) = (Vector2.Min(lo, p), Vector2.Max(hi, p));
        var (m, d) = ((lo + hi) / 2, hi - lo);
        v.Soft(m.X + (d.X * 0.08f), m.Y + (d.Y * 0.06f), d.X * 0.3f, d.Y * 0.18f, Vg.Lighten(col, 0.55f), 0.55f);
    }

    /// <summary>Chorretón de miel que cae y acaba en una gota.</summary>
    private static void Drip(Vg v, float x, float y, float len, float w, uint col)
    {
        v.Stroke(x, y, x, y + (len * 0.5f), x, y + len, Vg.Darken(col, 0.4f), w * 1.5f, 0.75f);
        v.Circle(x, y + len, w * 0.92f, col, Vg.Darken(col, 0.44f), w * 0.34f);
        v.Stroke(x, y - (w * 0.4f), x, y + (len * 0.5f), x, y + len, col, w * 1.15f, 0.8f);
        v.Stroke(x - (w * 0.24f), y, x - (w * 0.24f), y + (len * 0.5f), x - (w * 0.24f), y + (len * 0.86f), Clear(Vg.Lighten(col, 0.72f), 0.9f), w * 0.3f);
        v.Ellipse(x - (w * 0.28f), y + len - (w * 0.1f), w * 0.24f, w * 0.32f, Clear(White, 0.95f));
    }

    /// <summary>Anilla rebozada: el agujero, el canto de calamar y la costra con sus migas.</summary>
    private static void Ring(Vg v, float x, float y, float rx, float ry, float turn, uint crust)
    {
        var o = v.At(new Vector2(x, y), turn);
        Under(o, 0, 1.4f, rx, ry, 0.5f);
        var w = ry * 0.62f;
        o.Arc(0, 0.5f, rx - (w * 0.5f), ry - (w * 0.5f), 0, MathF.Tau, Vg.Mix(L, Vg.Darken(crust, 0.4f), 0.45f), w + 1.3f);
        o.Arc(0, 0.5f, rx - (w * 0.5f), ry - (w * 0.5f), 0, MathF.Tau, Vg.Darken(crust, 0.2f), w);
        o.Arc(0, 0, rx - (w * 0.5f), ry - (w * 0.5f), 0, MathF.Tau, crust, w * 0.86f);

        // El blanco del calamar asoma por dentro.
        o.Arc(0, 0.7f, rx - (w * 1.02f), ry - (w * 0.98f), 3.5f, 5.9f, Vg.Col(255, 246, 226), w * 0.26f);
        for (var i = 0; i < 26; i++)
        {
            var (s, c) = MathF.SinCos((i * 0.2417f) + (Rnd(i, (int)(x * 3)) * 0.2f));
            var k = 0.28f + (Rnd(i, 7) * 0.5f);
            var at = new Vector2(c * (rx - (w * k)), (s * (ry - (w * k))) + 0.1f);
            o.Ellipse(at.X, at.Y + 0.12f, 0.52f, 0.36f, Clear(Vg.Col(168, 92, 32), 0.7f));
            o.Ellipse(at.X, at.Y, 0.46f, 0.32f, i % 3 == 0 ? Vg.Col(255, 226, 150) : i % 3 == 1 ? Vg.Lighten(crust, 0.2f) : Vg.Darken(crust, 0.12f));
        }

        o.Arc(0, -0.2f, rx - (w * 0.34f), ry - (w * 0.34f), 3.5f, 4.7f, Clear(White, 0.75f), 0.55f);
    }

    /// <summary>Gamba entera, enroscada y con los bigotes al aire.</summary>
    private static void Prawn(Vg v, float x, float y, float turn, float flip)
    {
        var o = v.At(new Vector2(x, y), turn);
        var col = Vg.Col(255, 134, 104);
        var edge = Vg.Mix(L, Vg.Darken(col, 0.4f), 0.35f);
        Under(o, 0, 2.4f, 4.2f, 1.6f, 0.45f);
        foreach (var k in new[] { 0f, 0.5f })
            o.Stroke(flip * 3, -2, flip * (6 + k), -4 - (k * 2), flip * (7.4f + k), -1 + (k * 3), edge, 0.55f, 0.2f);
        for (var i = 0; i < 4; i++)
        {
            var (s, c) = MathF.SinCos(0.5f + (i * 0.6f));
            o.Line(flip * c * 1.8f, s * 1.4f, flip * c * 0.6f, 0.5f + (s * 0.5f), edge, 0.6f);
        }

        // Cola, cuerpo a segmentos y cabeza.
        foreach (var a in new[] { -0.5f, 0.3f })
            Skin(o.At(new Vector2(flip * -2.4f, 2.6f), a + (flip * 0.6f)), Vg.Lighten(col, 0.1f), 0.8f, new(-0.7f, 0), new(-1.2f, 2.4f), new(0, 3.2f), new(1.2f, 2.4f), new(0.7f, 0));
        for (var i = 0; i < 7; i++)
        {
            var g = 2.2f + (i * 0.56f);
            var p = new Vector2(flip * MathF.Cos(g) * 3.2f, (-MathF.Sin(-g) * 2.8f));
            o.Circle(p.X, p.Y, 1.55f + (i * 0.1f), i % 2 == 0 ? col : Vg.Lighten(col, 0.26f), edge, 0.7f);
        }

        Skin(o, col, 0.9f, new(flip * 1.4f, -3.6f), new(flip * 3.6f, -3.4f), new(flip * 5.6f, -1), new(flip * 3.6f, 0), new(flip * 1.6f, -0.8f));
        o.Circle(flip * 3.9f, -2, 0.62f, Vg.Col(40, 24, 40));
        o.Circle((flip * 3.9f) - 0.2f, -2.2f, 0.2f, White);
        o.Arc(0, -0.2f, 3.6f, 3.2f, 3.7f, 4.9f, Clear(White, 0.8f), 0.6f);
    }

    /// <summary>Hoja de menta, laurel o albahaca, con sus nervios.</summary>
    private static void Leaf(Vg v, float x, float y, float len, float angle, uint col)
    {
        Under(v, x + (MathF.Cos(angle) * len * 0.5f), y + (MathF.Sin(angle) * len * 0.5f), len * 0.4f, len * 0.3f, 0.2f);
        Sprig(v, x, y, len, angle, col);
    }
}
