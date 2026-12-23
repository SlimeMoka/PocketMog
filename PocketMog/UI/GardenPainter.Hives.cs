using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las colmenas del huerto, sus panales, las abejas y el tarro de miel.</summary>
public static partial class GardenPainter
{
    private static readonly uint HoneyGold = Vg.Col(255, 184, 56);

    /// <summary>
    /// Una colmena con la base en el origen: la caja de madera con tejado, la de dos pisos y la de tronco hueco.
    /// <paramref name="ready"/>: tarros listos, que se ven en la miel que asoma.
    /// </summary>
    public static void Hive(Vg v, int kind, int ready, float t)
    {
        Craft.Shadow(v, 1, 1, 26, 5);
        switch (kind)
        {
            case 0: BoxHive(v, ready, t); break;
            case 1: TowerHive(v, ready, t); break;
            default: LogHive(v, ready, t); break;
        }

        Tuft(v, -22, 2, 0.75f, t, 3);
        Tuft(v, 22, 2.4f, 0.7f, t, 8, GrassLight);
        Lavender(v.At(new Vector2(-25, 3), 0, 0.8f), t, 1);
        Lavender(v.At(new Vector2(26, 4), 0, 0.7f), t, 4);
    }

    /// <summary>Las abejas de una colmena, dando vueltas entre la entrada y las flores.</summary>
    public static void HiveBees(Vg v, int kind, float t, bool awake)
    {
        var n = awake ? 4 + kind : 1;
        for (var i = 0; i < n; i++)
        {
            var a = (t * (0.7f + (i % 3 * 0.18f))) + (i * 1.7f) + kind;
            var at = new Vector2(MathF.Cos(a) * (18 + (i * 4)), -30 + (MathF.Sin(a * 1.7f) * (10 + (i * 2))));
            HoneyBee(v.At(at, 0, 0.62f), -MathF.Sin(a) > 0 ? 1 : -1, t + i);
        }
    }

    /// <summary>Un ramito de lavanda.</summary>
    private static void Lavender(Vg v, float t, int seed)
    {
        for (var i = -2; i <= 2; i++)
        {
            var sway = MathF.Sin((t * 1.5f) + seed + i) * 0.7f;
            var top = new Vector2((i * 2.8f) + sway, -15 + (MathF.Abs(i) * 2.4f));
            v.Curve(i * 0.9f, 0, i * 1.6f, -6, top.X, top.Y + 4, Vg.Col(96, 150, 92), 1.1f);
            for (var k = 0; k < 4; k++)
            {
                var c = k % 2 == 0 ? Vg.Col(164, 128, 220) : Vg.Col(190, 158, 238);
                v.Ellipse(top.X - (i * 0.24f * k), top.Y + (k * 1.9f), 1.7f - (k == 0 ? 0.6f : 0), 1.3f, c, Vg.Col(96, 70, 146), 0.5f);
            }
        }
    }

    /// <summary>Un trozo de panal: celdas de seis lados, unas llenas y otras tapadas con cera.</summary>
    private static void Comb(Vg v, float x0, float y0, float x1, float y1, float r, int full)
    {
        var wax = Vg.Col(238, 168, 60);
        Craft.Round(v, x0, y0, x1, y1, r * 0.8f, Vg.Darken(wax, 0.2f), L, 1);
        var (dx, dy) = (r * 1.76f, r * 1.52f);
        var row = 0;
        Span<Vector2> hex = stackalloc Vector2[6];
        for (var y = y0 + r + 0.3f; y < y1 - (r * 0.6f); y += dy, row++)
        {
            var i = 0;
            for (var x = x0 + r + (row % 2 * dx * 0.5f); x < x1 - (r * 0.7f); x += dx, i++)
            {
                for (var k = 0; k < 6; k++)
                {
                    var (s, c) = MathF.SinCos((k * MathF.Tau / 6) + (MathF.PI / 6));
                    hex[k] = new Vector2(x + (c * r * 0.86f), y + (s * r * 0.86f));
                }

                var filled = ((row * 3) + (i * 5)) % 9 < 3 + (full * 2);
                var cell = filled ? HoneyGold : Vg.Col(150, 88, 42);
                v.Fan(new Vector2(x, y), hex, cell);
                if (filled)
                    v.Circle(x - (r * 0.26f), y - (r * 0.28f), r * 0.2f, Vg.Col(255, 246, 200));
            }
        }
    }

    /// <summary>Miel que chorrea desde un borde, con su gota.</summary>
    private static void Drip(Vg v, float x, float y, float len, float t, float seed)
    {
        var fall = (t * 0.22f) + seed;
        fall -= MathF.Floor(fall);
        var l = len * (0.8f + (0.2f * MathF.Sin((t * 0.9f) + seed)));
        v.Line(x, y, x, y + l, Vg.Darken(HoneyGold, 0.22f), 3.2f);
        v.Line(x, y, x, y + l, HoneyGold, 2.2f);
        v.Circle(x, y + l, 1.9f, HoneyGold, Vg.Darken(HoneyGold, 0.3f), 0.5f);
        v.Circle(x - 0.5f, y + l - 0.6f, 0.5f, Vg.Col(255, 250, 220));
        if (fall < 0.4f)
            v.Ellipse(x, y + l + (fall * 26), 1, 1.5f, Vg.WithAlpha(HoneyGold, 1 - (fall * 2)));
    }

    /// <summary>Caja de madera con tejado de tablas, porche para las abejas y un panal apoyado al lado.</summary>
    private static void BoxHive(Vg v, int ready, float t)
    {
        var wood = Vg.Col(250, 214, 122);
        var roof = Vg.Col(226, 118, 92);
        foreach (var x in new[] { -13.6f, 13.6f })
            Craft.Wood(v, x - 1.8f, -9, x + 1.8f, 1, Vg.Col(170, 118, 80), 0.8f, true, 1.2f);
        for (var i = 0; i < 3; i++)
            Craft.Wood(v, -16, -15.6f - (i * 7), 16, -8.6f - (i * 7), i % 2 == 0 ? wood : Vg.Darken(wood, 0.06f), 0.9f, false, 1.3f);
        foreach (var x in new[] { -14.4f, 14.4f })
        {
            Craft.Wood(v, x - 1.7f, -30, x + 1.7f, -8.4f, Vg.Col(255, 240, 206), 0.7f, true, 1);
            v.Circle(x, -12, 0.5f, L);
            v.Circle(x, -26.4f, 0.5f, L);
        }

        // Porche y entrada.
        v.Ellipse(0, -12.6f, 7, 2.6f, Vg.Col(84, 52, 46), L, 1);
        Craft.Wood(v, -10, -10.4f, 10, -7.8f, Vg.Col(206, 152, 104), 0.8f, false, 1.1f);

        // Florecita pintada.
        MogPainter.Blossom(v, 0, -21.6f, 4, Vg.Col(255, 252, 246), Vg.Col(255, 176, 74), L);
        Sprig(v, -4.6f, -20.6f, 4.4f, 2.7f, Vg.Col(120, 184, 96));
        Sprig(v, 4.6f, -20.6f, 4.4f, 0.4f, Vg.Col(120, 184, 96));

        // Tejado a dos aguas, en tablas.
        foreach (var s in new[] { -1, 1 })
        {
            Skin(v, s < 0 ? roof : Vg.Darken(roof, 0.12f), 1.4f, new(0, -45), new(s * 21, -31.4f), new(s * 20, -27.8f), new(0, -39.4f));
            for (var i = 1; i < 4; i++)
                v.Line(s * i * 5, -44 + (i * 3.3f), s * i * 4.8f, -40.2f + (i * 2.9f), Vg.Darken(roof, 0.34f), 0.9f);
        }

        Skin(v, Vg.Darken(wood, 0.1f), 1.1f, new(0, -39), new(13, -31), new(-13, -31));
        v.Circle(0, -33.6f, 2, Vg.Col(84, 52, 46), L, 0.9f);
        v.Curve(-1.6f, -43.2f, -9, -38.6f, -18, -32, Vg.Lighten(roof, 0.45f), 1);
        Craft.Knob(v, 0, -46, 2.2f, Vg.Col(255, 214, 100));

        // Un marco con su panal, apoyado en la caja.
        var f = v.At(new Vector2(22, -1), 0.2f);
        Craft.Frame(f, -7.4f, -17, 7.4f, 0, 1.8f, Vg.Col(190, 132, 86), Vg.Col(150, 88, 42));
        Comb(f, -5.4f, -14.8f, 5.4f, -2, 2.1f, ready);
        if (ready > 0)
        {
            Drip(v, 6.6f, -10.6f, 4.6f, t, 0.2f);
            Drip(v, -7, -10.6f, 2.8f + ready, t, 0.7f);
        }
    }

    /// <summary>Colmena de dos pisos azul y blanca, con ventanita al panal y veleta de abeja.</summary>
    private static void TowerHive(Vg v, int ready, float t)
    {
        var blue = Vg.Col(130, 188, 226);
        var cream = Vg.Col(255, 246, 226);
        foreach (var x in new[] { -13f, 0f, 13f })
            Craft.Wood(v, x - 1.9f, -7, x + 1.9f, 1, Vg.Col(160, 112, 78), 0.8f, true, 1.2f);
        Craft.Wood(v, -19, -9.4f, 19, -6, Vg.Col(196, 142, 96), 1, false, 1.3f);
        void Box(float y0, float y1, float w, uint col)
        {
            Craft.Block(v, -w, y0, w, y1, 1.4f, col, 1.4f);
            for (var y = y0 + 5; y < y1 - 2; y += 5)
                v.Line(-w + 1.4f, y, w - 1.4f, y, Vg.Darken(col, 0.16f), 0.8f);
            foreach (var s in new[] { -1, 1 })
            {
                Craft.Round(v, (s * w) - 1.5f, y0 + 0.8f, (s * w) + 1.5f, y1 - 0.8f, 0.8f, cream, L, 0.9f);
                v.Ellipse(s * (w - 5.4f), (y0 + y1) / 2, 2, 0.9f, Vg.Darken(col, 0.4f), L, 0.6f);
            }
        }

        Box(-27, -9, 16, blue);
        Box(-43, -27, 14.4f, cream);

        // Entrada de abajo, con su tablita.
        v.Ellipse(0, -12, 6.4f, 2.4f, Vg.Col(74, 48, 50), L, 1);
        Craft.Wood(v, -9, -10.2f, 9, -7.8f, Vg.Col(214, 160, 110), 0.8f, false, 1);
        MogPainter.Blossom(v, 0, -20.4f, 3.4f, Vg.Col(255, 226, 120), Vg.Col(222, 132, 60), L);

        // La ventanita que deja ver el panal.
        Craft.Frame(v, -8.4f, -40, 8.4f, -29.6f, 1.5f, Vg.Col(176, 122, 82), Vg.Col(150, 88, 42));
        Comb(v, -6.8f, -38.4f, 6.8f, -31.2f, 1.9f, ready);
        v.Line(-5.4f, -32.4f, -1.6f, -37.4f, Vg.Col(255, 255, 255, 120), 1.4f);

        // Tejadillo y veleta.
        Craft.Block(v, -18.4f, -47.4f, 18.4f, -43, 1.4f, Vg.Col(94, 142, 186), 1.4f);
        v.Line(-16, -46.4f, 15, -46.4f, Vg.Col(190, 224, 244), 0.9f);
        var turn = MathF.Sin(t * 0.7f) * 0.25f;
        v.Line(0, -47, 0, -56, L, 2.2f);
        v.Line(0, -47, 0, -56, Vg.Col(222, 172, 74), 1.1f);
        HoneyBee(v.At(new Vector2(0, -58.6f), turn, 0.86f), 1, 0);
        if (ready > 0)
        {
            Drip(v, 5, -30, 3 + ready, t, 0.4f);
            Drip(v, -3.6f, -30, 2.4f, t, 0.9f);
        }
    }

    /// <summary>Tronco hueco a la antigua, con tejadillo de musgo y los panales a la vista.</summary>
    private static void LogHive(Vg v, int ready, float t)
    {
        var bark = Vg.Col(150, 106, 78);
        var moss = Vg.Col(120, 176, 92);
        Skin(v, bark, 1.6f, new(-17, 0), new(-15.4f, -12), new(-16.4f, -30), new(-14, -47), new(0, -49), new(14, -47), new(16.4f, -30), new(15.4f, -12), new(18, 0), new(8, 2), new(-8, 2));
        for (var i = 0; i < 9; i++)
        {
            var x = -13 + (i * 3.2f);
            v.Curve(x, -45 + (Rnd(i, 711) * 4), x + (Rnd(i, 712) * 2) - 1, -24, x + (Rnd(i, 713) * 1.6f), -1.6f, Vg.Darken(bark, i % 2 == 0 ? 0.3f : 0.18f), 1);
        }

        v.Curve(-13.4f, -42, -14.6f, -24, -13.4f, -8, Vg.Lighten(bark, 0.3f), 1.4f);

        // El hueco con tres panales colgando.
        var hole = Vg.Col(66, 40, 40);
        Skin(v, Vg.Lighten(bark, 0.28f), 1.2f, new(-10.4f, -9), new(-11, -26), new(-7, -38.6f), new(0, -41), new(7, -38.6f), new(11, -26), new(10.4f, -9), new(0, -6));
        Skin(v, hole, 0.8f, new(-8.2f, -10.6f), new(-8.8f, -26), new(-5.6f, -36), new(0, -38), new(5.6f, -36), new(8.8f, -26), new(8.2f, -10.6f), new(0, -8.4f));
        Comb(v, -7.4f, -33, -2.8f, -16.4f, 1.6f, ready);
        Comb(v, 2.8f, -33, 7.4f, -18, 1.6f, ready);
        Comb(v, -2.4f, -36, 2.4f, -13, 1.6f, ready);
        if (ready > 0)
        {
            Drip(v, 0, -13.4f, 2 + ready, t, 0.1f);
            Drip(v, 5, -18.4f, 3, t, 0.6f);
        }

        // Tejadillo de corteza y musgo, con setitas.
        Skin(v, Vg.Darken(bark, 0.16f), 1.5f, new(-21, -44), new(-14, -53), new(0, -58), new(14, -53), new(21, -44), new(14, -44.6f), new(0, -48), new(-14, -44.6f));
        Skin(v, moss, 1.2f, new(-18.4f, -46.6f), new(-12, -54), new(0, -59.4f), new(13, -54), new(18, -47), new(12, -49), new(7, -47), new(1, -51), new(-6, -48.6f), new(-11, -50.4f));
        for (var i = 0; i < 8; i++)
            v.Circle(-13 + (i * 3.7f), -51.4f - (MathF.Sin(i * 0.46f) * 4), 0.9f, i % 2 == 0 ? Vg.Lighten(moss, 0.3f) : Vg.Darken(moss, 0.2f));
        foreach (var (x, y, k) in new[] { (-9f, -53.6f, 1f), (-5.4f, -56f, 0.7f) })
        {
            var m = v.At(new Vector2(x, y), -0.1f, k);
            Craft.Round(m, -1.2f, -4, 1.2f, 0.6f, 0.9f, Vg.Col(255, 244, 222), L, 0.9f);
            Skin(m, Vg.Col(232, 92, 84), 1, new(-4, -3.6f), new(-2.4f, -6.8f), new(2.4f, -6.8f), new(4, -3.6f), new(0, -3));
            m.Circle(-1.2f, -5.2f, 0.7f, Craft.White);
            m.Circle(1.5f, -4.6f, 0.5f, Craft.White);
        }

        MogPainter.Blossom(v, 10, -53, 3, Vg.Col(255, 206, 222), Vg.Col(255, 214, 96), L);
        v.Ellipse(14.8f, -3, 5, 2.4f, Vg.Darken(bark, 0.1f), L, 1.1f);
        v.Ellipse(15.4f, -3.4f, 3, 1.3f, Vg.Lighten(bark, 0.3f));
    }

    /// <summary>La miel recogida: tarro con tela, cucharón y una abejita curiosa (cuadro de -16 a 16).</summary>
    private static void HoneyJar(Vg v, float t)
    {
        v.Ellipse(0, 13.6f, 11, 2, Vg.Col(40, 24, 36, 50));

        // Cucharón de miel detrás.
        v.Line(5, -4, 12.4f, -14.4f, L, 3.2f);
        v.Line(5, -4, 12.4f, -14.4f, Vg.Col(214, 156, 100), 1.9f);

        Skin(v, Vg.Col(255, 190, 60), 1.5f, new(-8, -6), new(8, -6), new(10.6f, -2), new(10.8f, 8), new(8, 13), new(-8, 13), new(-10.8f, 8), new(-10.6f, -2));
        v.Fan(new Vector2(-2.6f, 3.4f), Craft.Soft(new Vector2[] { new(-7.4f, -4), new(3, -4), new(5, 0), new(4, 9), new(0, 11.4f), new(-7.6f, 11), new(-9.4f, 7), new(-9.2f, -1) }), Vg.Col(255, 216, 116, 150));
        foreach (var (x, y, r) in new[] { (6.6f, 6f, 1.1f), (7.4f, 1.4f, 0.7f), (-1f, 9.4f, 0.8f) })
            v.Circle(x, y, r, Vg.Col(255, 236, 168));
        v.Curve(-8.6f, -1, -9.4f, 4, -8, 9.4f, Vg.Col(255, 252, 230, 230), 1.7f);

        // Etiqueta con una celdilla.
        Craft.Round(v, -5.4f, 0.6f, 5.8f, 9.4f, 1.4f, Vg.Col(255, 250, 236), L, 1);
        Span<Vector2> hex = stackalloc Vector2[6];
        foreach (var (hx, hy) in new[] { (-1.6f, 3.8f), (2.2f, 3.8f), (0.3f, 7f) })
        {
            for (var k = 0; k < 6; k++)
            {
                var (s, c) = MathF.SinCos((k * MathF.Tau / 6) + (MathF.PI / 6));
                hex[k] = new Vector2(hx + (c * 2), hy + (s * 2));
            }

            v.Fan(new Vector2(hx, hy), hex, HoneyGold, Vg.Col(176, 104, 38), 0.8f);
        }

        // Tapa de tela a cuadros, atada con cordel.
        var cloth = Vg.Col(240, 112, 108);
        Skin(v, cloth, 1.4f, new(-8, -11.4f), new(0, -13), new(8, -11.4f), new(9, -7.4f), new(12, -3.6f), new(7, -4.6f), new(3, -2.8f), new(-1, -4.6f), new(-5, -2.8f), new(-8, -4.8f), new(-12, -3.4f), new(-9, -7.4f));
        for (var i = -2; i <= 2; i++)
            v.Line(i * 3.4f, -11.8f, i * 4, -4.8f, Vg.Col(255, 226, 214, 200), 1);
        v.Line(-8, -9.4f, 8, -9.4f, Vg.Col(255, 226, 214, 200), 1);
        v.Line(-9, -7, 9, -7, Vg.Col(196, 146, 92), 1.6f);
        v.Curve(-1, -7, -5, -9.4f, -4.4f, -5.4f, Vg.Col(196, 146, 92), 1.1f);
        v.Curve(1, -7, 5, -9.4f, 4.4f, -5.4f, Vg.Col(196, 146, 92), 1.1f);
        HoneyBee(v.At(new Vector2(-9.6f, -12.6f + (MathF.Sin(t * 3) * 1.1f)), 0, 0.6f), 1, t);
    }
}
