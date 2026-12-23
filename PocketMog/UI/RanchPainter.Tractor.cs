using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Cómo está el tractor: aspecto, nivel de cada parte y lo que está haciendo.</summary>
public readonly record struct TractorLook(string Skin, int Engine, int Wheels, int Plow, int Tank, int Trailer, int Body)
{
    public static TractorLook Of(FarmSim farm, string? skin = null)
        => new(skin ?? farm.Data.Skin, farm.Part("engine"), farm.Part("wheels"), farm.Part("plow"), farm.Part("tank"), farm.Part("trailer"), farm.Part("body"));

    public static TractorLook New(string skin) => new(skin, 3, 3, 3, 3, 3, 3);
}

/// <summary>El tractor: el viejo de moogle, que mejora con cada arreglo, y sus otros aspectos. Mira a la derecha, con el origen entre las ruedas.</summary>
public static partial class RanchPainter
{
    private readonly record struct Paint(uint Main, uint Trim, uint Hub, uint Seat, uint Tyre);

    private static Paint PaintOf(string skin, int body) => skin switch
    {
        "loporrit" => new(Vg.Col(134, 126, 212), Vg.Col(255, 222, 120), Vg.Col(255, 232, 160), Vg.Col(246, 242, 255), Vg.Col(214, 210, 226)),
        "moogle" => new(Vg.Col(255, 252, 246), Vg.Col(232, 74, 82), Vg.Col(250, 206, 96), Vg.Col(168, 116, 214), Vg.Col(92, 76, 92)),
        "chocobo" => new(Vg.Col(255, 212, 82), Vg.Col(244, 160, 60), Vg.Col(255, 240, 180), Vg.Col(120, 176, 96), Vg.Col(98, 76, 66)),
        "cactuar" => new(Vg.Col(122, 198, 104), Vg.Col(78, 152, 84), Vg.Col(255, 220, 120), Vg.Col(232, 196, 132), Vg.Col(84, 78, 74)),
        "namazu" => new(Vg.Col(112, 136, 172), Vg.Col(232, 222, 206), Vg.Col(244, 196, 84), Vg.Col(206, 72, 70), Vg.Col(72, 70, 88)),
        "magitek" => new(Vg.Col(92, 100, 124), Vg.Col(196, 66, 74), Vg.Col(110, 232, 250), Vg.Col(66, 62, 84), Vg.Col(56, 58, 74)),
        "pumpkin" => new(Vg.Col(246, 146, 62), Vg.Col(98, 158, 82), Vg.Col(255, 226, 130), Vg.Col(120, 82, 150), Vg.Col(90, 68, 76)),
        _ => body switch
        {
            0 => new(Vg.Col(188, 104, 84), Vg.Col(222, 202, 172), Vg.Col(186, 158, 118), Vg.Col(134, 100, 84), Vg.Col(98, 88, 88)),
            1 => new(Vg.Col(204, 92, 78), Vg.Col(238, 220, 188), Vg.Col(218, 186, 120), Vg.Col(140, 96, 80), Vg.Col(88, 78, 82)),
            2 => new(Vg.Col(222, 76, 72), Vg.Col(250, 238, 212), Vg.Col(246, 206, 104), Vg.Col(146, 92, 72), Vg.Col(80, 70, 78)),
            _ => new(Vg.Col(232, 62, 70), Vg.Col(255, 248, 230), Vg.Col(255, 214, 96), Vg.Col(150, 92, 176), Vg.Col(74, 64, 76)),
        },
    };

    /// <summary>
    /// Dibuja el tractor. <paramref name="roll"/>: giro de las ruedas; <paramref name="tool"/>: lo que lleva enganchado;
    /// <paramref name="load"/>: lo lleno que va el remolque; <paramref name="driver"/>: quien va sentado, con el origen en el asiento.
    /// </summary>
    public static void Tractor(Vg v, TractorLook k, FarmTool tool, float roll, float t, bool moving, float load = 0, string? crop = null, Action<Vg>? driver = null, bool lights = false)
    {
        var p = PaintOf(k.Skin, k.Body);
        var old = k.Skin == "old";
        var worn = old && k.Body == 0;
        var shake = k.Engine > 0 ? MathF.Sin(t * (moving ? 34 : 22)) * (moving ? 0.8f : 0.4f) * (k.Engine == 1 ? 1.5f : 0.7f) : 0;
        var hop = moving ? MathF.Abs(MathF.Sin(roll * 1.5f)) * (k.Wheels <= 1 ? 1.8f : 0.8f) : 0;

        v.Ellipse(2, 1, 66, 7, Vg.Col(30, 24, 40, 74));
        Hitch(v, k, p, tool, roll, t, moving, load, crop);

        var b = v.At(new Vector2(0, shake - hop), worn && k.Wheels == 0 ? 0.04f : 0);
        Behind(b, k, p, t);

        // Chasis y morro.
        Round(b, -34, -28, 50, -17, 3, Vg.Darken(p.Main, 0.34f), L, 1.8f);
        Exhaust(b, k, p, t, moving);
        Hood(b, k, p, t, worn);

        // Asiento, quien conduce y volante.
        Round(b, -38, -66, -29, -36, 4, p.Seat, L, 1.6f);
        Round(b, -36, -41, -8, -33, 3, Vg.Lighten(p.Seat, 0.16f), L, 1.6f);
        driver?.Invoke(b.At(new Vector2(-19, -37)));
        b.Line(4, -36, -2, -57, L, 4);
        b.Line(4, -36, -2, -57, Vg.Col(120, 116, 134), 2);
        var wheel = b.At(new Vector2(-3, -58), -0.5f);
        wheel.Ellipse(0, 0, 9, 3.4f, 0, L, 4.4f);
        wheel.Ellipse(0, 0, 9, 3.4f, 0, worn ? Vg.Col(150, 120, 96) : p.Trim, 2.2f);

        // Guardabarros sobre la rueda de atrás.
        Span<Vector2> fender = stackalloc Vector2[14];
        for (var i = 0; i < 7; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI + 0.12f + (i * (MathF.PI - 0.5f) / 6));
            fender[i] = new Vector2(-24 + (c * 32), -23 + (s * 31));
            fender[13 - i] = new Vector2(-24 + (c * 25), -23 + (s * 24));
        }

        for (var i = 0; i < 6; i++)
            b.Poly(new[] { fender[i], fender[i + 1], fender[12 - i], fender[13 - i] }, p.Main);
        b.Outline(fender, L, 1.8f);
        b.Arc(-24, -23, 29.4f, 28.6f, MathF.PI + 0.5f, MathF.PI + 1.5f, Vg.WithAlpha(Craft.White, 0.6f), 1.8f);
        if (worn)
        {
            Patch(b, -34, -49, 9, 7, -0.6f);
            b.Ellipse(-6, -44, 3.4f, 2.4f, Vg.Col(150, 84, 52, 190));
        }

        if (old && k.Body >= 3)
            b.Star(-24, -50, 5, Vg.Col(255, 220, 110), 0.2f);

        Wheel(v.At(new Vector2(-24, -23)), 23, k, p, roll, true);
        Wheel(v.At(new Vector2(38, -14)), 14, k, p, roll * 1.64f, false);
        Front(b, k, p, t);

        // Farol: en los que tienen cara va más abajo, para no taparla.
        var lamp = b.At(k.Skin is "loporrit" or "moogle" or "chocobo" or "cactuar" or "namazu" or "pumpkin" ? new Vector2(60, -24) : new Vector2(57, -39), worn ? 0.5f : 0);
        lamp.Circle(0, 0, 5.4f, p.Trim, L, 1.6f);
        lamp.Circle(0.8f, 0, 3.4f, lights || k.Engine > 0 ? Vg.Col(255, 240, 160) : Vg.Col(170, 164, 160), L, 1);
        if (worn)
            lamp.Line(-1, -2.6f, 2, 2.4f, L, 0.9f);
        if (lights)
        {
            b.Poly(new Vector2[] { new(61, -42), new(122, -58), new(122, -4), new(61, -35) }, Vg.Col(255, 240, 170, 34));
            ScenePainter.AddLight(b.P(96, -28), 21 * b.Scale, Vg.Col(255, 226, 150));
        }
    }

    /// <summary>Parche cosido (o soldado como se pudo).</summary>
    private static void Patch(Vg v, float x, float y, float w, float h, float turn)
    {
        var q = v.At(new Vector2(x, y), turn);
        q.Rect(-w / 2, -h / 2, w / 2, h / 2, Vg.Col(206, 176, 130), L, 1.1f);
        Stitch(q, new Vector2(-w / 2, -h / 2), new Vector2(w / 2, -h / 2), L, 2.4f);
        Stitch(q, new Vector2(-w / 2, h / 2), new Vector2(w / 2, h / 2), L, 2.4f);
    }

    /// <summary>Lo que asoma por detrás del cuerpo: alas, cola, antena.</summary>
    private static void Behind(Vg b, TractorLook k, Paint p, float t)
    {
        var flap = MathF.Sin(t * 3.4f);
        switch (k.Skin)
        {
            case "old" when k.Body >= 3:
                // Banderines de fiesta, porque se los ha ganado: por detrás de quien conduce.
                b.Line(-40, -40, -46, -94, L, 3);
                b.Line(-40, -40, -46, -94, Vg.Col(214, 180, 130), 1.4f);
                b.Curve(-46, -94, -14, -76, 21, -80, L, 1);
                for (var i = 0; i < 7; i++)
                {
                    var u = (i + 0.5f) / 7;
                    var (x, y) = (-46 + (u * 67), (-94 * (1 - u) * (1 - u)) + (2 * u * (1 - u) * -76) + (u * u * -80));
                    b.Tri(x - 3.8f, y, x + 3.8f, y, x + (flap * 1.4f), y + 8, Vg.Hsv(i * 0.15f, 0.5f, 1), L, 0.8f);
                }

                break;
            case "moogle":
                foreach (var (x, s) in new[] { (-46f, 1f), (-38f, 0.74f) })
                {
                    var w = b.At(new Vector2(x, -52), (0.12f * flap) - 0.1f, s);
                    w.Fan(new Vector2(-8, -8), new Vector2[] { new(8, 4), new(4, -22), new(-14, -30), new(-12, -18), new(-26, -18), new(-19, -7), new(-28, 0), new(-14, 2), new(-14, 10) }, Vg.Col(170, 116, 214), L, 1.7f);
                    w.Line(6, 0, -12, -24, Vg.Col(120, 76, 170), 1.3f);
                    w.Line(5, 1, -22, -15, Vg.Col(120, 76, 170), 1.3f);
                    w.Line(4, 2, -22, 0, Vg.Col(120, 76, 170), 1.3f);
                }

                break;
            case "loporrit":
                // El respaldo es un conejo de peluche: orejas larguísimas (una se dobla) y una cola de algodón.
                b.Circle(-50, -31, 9, L);
                for (var i = 0; i < 6; i++)
                    b.Circle(-50 + (MathF.Cos(i * MathF.PI / 3) * 5), -31 + (MathF.Sin(i * MathF.PI / 3) * 5), 5, Craft.White);
                b.Ellipse(-48, -27, 6, 4, Vg.Col(216, 206, 238));
                foreach (var (x, a, bent) in new[] { (-39f, -0.34f, true), (-31f, -0.06f, false) })
                {
                    var ear = b.At(new Vector2(x, -62), a + (flap * 0.05f));
                    var tip = bent ? new Vector2(-15, -39) : new Vector2(1, -48);
                    ear.Curve(0, 2, bent ? 3 : -2, -38, tip.X, tip.Y, L, 14.6f);
                    ear.Circle(tip.X, tip.Y, 7.3f, L);
                    ear.Curve(0, 2, bent ? 3 : -2, -38, tip.X, tip.Y, Craft.White, 11);
                    ear.Circle(tip.X, tip.Y, 5.5f, Craft.White);
                    ear.Curve(0, 0, bent ? 3 : -2, -36, tip.X * 0.86f, tip.Y * 0.94f, Vg.Col(250, 178, 204), 5);
                }

                Round(b, -46, -72, -24, -52, 9, Craft.White, L, 1.7f);
                break;
            case "chocobo":
                for (var i = 0; i < 4; i++)
                    MogPainter.Leaf(b.At(new Vector2(-36, -40), -0.5f + (i * 0.36f) + (flap * 0.05f)), new Vector2(-26, -14), 8, i % 2 == 0 ? Vg.Col(255, 226, 120) : p.Main, L);
                break;
            case "namazu":
                var tail = b.At(new Vector2(-40, -36), flap * 0.12f);
                tail.Fan(new Vector2(-14, -8), Soft(new(4, -6), new(-10, -14), new(-26, -28), new(-24, -8), new(-30, 6), new(-10, 2), new(4, 4)), p.Main, L, 1.7f);
                break;
            case "pumpkin":
                b.Curve(-36, -44, -52, -66, -44, -84, L, 5);
                b.Curve(-36, -44, -52, -66, -44, -84, p.Trim, 3);
                b.Arc(-40, -84, 5, 5, 1.6f, 6, p.Trim, 2.4f);
                MogPainter.Leaf(b.At(new Vector2(-46, -66), flap * 0.08f), new Vector2(-16, -8), 7, p.Trim, L);
                break;
            case "magitek":
                Block(b, -48, -58, -30, -34, 3, Vg.Darken(p.Main, 0.16f), 1.6f);
                b.Circle(-42, -50, 3, Vg.Col(110, 232, 250), L, 1);
                b.Circle(-42, -41, 3, Vg.Col(110, 232, 250), L, 1);
                break;
        }
    }

    private static void Exhaust(Vg b, TractorLook k, Paint p, float t, bool moving)
    {
        var pipes = k.Skin is "loporrit" or "pumpkin" ? 1 : Math.Max(1, k.Engine >= 2 ? 2 : 1);
        for (var i = 0; i < pipes; i++)
        {
            var x = 22 + (i * 9);
            var top = -76 - (i * 5) - (k.Engine >= 3 ? 4 : 0);
            var metal = k.Engine switch { 0 => Vg.Col(146, 112, 92), 1 => Vg.Col(148, 144, 156), 2 => Vg.Col(186, 188, 204), _ => Vg.Col(222, 226, 242) };
            if (k.Skin == "loporrit")
            {
                // El tubo es una zanahoria.
                b.Tri(x - 6, top + 6, x + 6, top + 6, x, -44, Vg.Col(255, 156, 72), L, 1.6f);
                b.Line(x - 3, top + 15, x + 2, top + 15, Vg.Col(214, 112, 48), 1.2f);
                b.Line(x - 1, top + 22, x + 3, top + 22, Vg.Col(214, 112, 48), 1.2f);
                foreach (var s in new[] { -0.5f, 0, 0.5f })
                    MogPainter.Leaf(b.At(new Vector2(x, top + 6), s), new Vector2(0, -13), 5, Vg.Col(120, 190, 100), L);
            }
            else
            {
                Round(b, x - 3, top, x + 3, -42, 1.4f, metal, L, 1.5f);
                b.Line(x - 1, top + 3, x - 1, -46, Vg.Lighten(metal, 0.5f), 1);
                var lid = MathF.Max(0, MathF.Sin(t * 18)) * (k.Engine > 0 ? 0.5f : 0);
                b.At(new Vector2(x - 3, top), -lid).Line(0, -1, 7, -1, L, 2.6f);
                if (k.Engine == 0)
                    Patch(b, x, -58, 9, 6, 0.1f);
            }

            if (k.Engine <= 0)
                continue;
            for (var n = 0; n < 4; n++)
            {
                var q = ((t * (moving ? 1.3f : 0.7f)) + (n / 4f) + (i * 0.13f)) % 1;
                var smoke = k.Skin switch
                {
                    "magitek" => Vg.Col(120, 230, 250),
                    "moogle" => Vg.Col(255, 210, 230),
                    "pumpkin" => Vg.Col(200, 160, 240),
                    _ => k.Engine == 1 ? Vg.Col(150, 140, 146) : Vg.Col(244, 244, 248),
                };
                var (sx, sy) = (x - (q * (moving ? 34 : 9)) + (MathF.Sin((q * 6) + n) * 3), top - 5 - (q * 30));
                if (k.Skin == "moogle")
                    b.Heart(sx, sy, 2.4f + (q * 3.4f), Vg.WithAlpha(Vg.Col(250, 140, 170), 0.8f * (1 - q)));
                else if (k.Skin == "loporrit")
                    b.Star(sx, sy, 3 + (q * 4), Vg.WithAlpha(n % 2 == 0 ? Vg.Col(255, 230, 140) : Vg.Col(190, 200, 255), 0.95f * (1 - q)), (q * 3) + n);
                else
                    b.Circle(sx, sy, 2.4f + (q * 6), Vg.WithAlpha(smoke, 0.62f * (1 - q)));
            }

            if (k.Engine >= 3 && moving && k.Skin != "loporrit")
                Flame(b, x, top + 1, 4, 9 + (MathF.Sin(t * 30) * 2), t, i);
        }
    }

    private static void Hood(Vg b, TractorLook k, Paint p, float t, bool worn)
    {
        switch (k.Skin)
        {
            case "pumpkin":
                for (var i = 0; i < 5; i++)
                    b.Ellipse(12 + (i * 9.5f), -40, 10, 19 - (MathF.Abs(i - 2) * 1.6f), i % 2 == 0 ? p.Main : Vg.Lighten(p.Main, 0.12f), Vg.Darken(p.Main, 0.4f), 1.3f);
                b.Curve(8, -56, 30, -64, 52, -54, L, 1.6f);
                Block(b, 27, -67, 34, -58, 2, p.Trim, 1.4f);
                break;
            case "loporrit":
                // Cápsula lunar: planchas remachadas, faldón dorado, ojo de buey y estrellas.
                b.Fan(new Vector2(28, -38), Soft(new(0, -21), new(-1, -48), new(8, -60), new(28, -62), new(48, -54), new(62, -38), new(60, -24), new(30, -19)), p.Main, L, 1.9f);
                b.Curve(6, -54, 20, -60, 40, -56, Vg.Col(255, 255, 255, 170), 2.6f);
                b.Curve(37, -60, 43, -42, 38, -21, Vg.Darken(p.Main, 0.34f), 1.5f);
                b.Poly(new Vector2[] { new(1, -29), new(61, -30), new(58, -20), new(3, -20) }, p.Trim, L, 1.5f);
                for (var i = 0; i < 6; i++)
                    Knob(b, 8 + (i * 9.4f), -25, 1.5f, Vg.Col(255, 246, 200));
                b.Circle(18, -43, 11, p.Trim, L, 1.6f);
                b.Circle(18, -43, 8, Vg.Col(58, 60, 120), L, 1.2f);
                foreach (var (x, y) in new[] { (13.4f, -47f), (22.6f, -46f), (21f, -38f) })
                    b.Star(x, y, 1.7f, Vg.Col(255, 246, 200));
                b.Tri(14.6f, -46, 19, -47, 18.6f, -37.6f, Vg.Col(255, 156, 72), L, 0.8f);
                b.Line(16.6f, -47, 15.6f, -50, Vg.Col(130, 206, 110), 1.8f);
                b.Line(16.8f, -47, 18.4f, -50, Vg.Col(130, 206, 110), 1.8f);
                b.Arc(18, -43, 6, 6, 3.5f, 4.7f, Vg.Col(255, 255, 255, 200), 1.4f);
                b.Star(33, -52, 3.4f, Vg.Col(255, 236, 160), 0.2f);
                b.Star(33, -38, 2.4f, Vg.Col(255, 236, 160), 0.5f);
                break;
            case "moogle" or "chocobo" or "cactuar" or "namazu":
                b.Fan(new Vector2(30, -40), Soft(new(2, -22), new(2, -46), new(12, -58), new(34, -61), new(54, -54), new(60, -40), new(56, -24), new(30, -20)), p.Main, L, 1.9f);
                b.Curve(9, -51, 22, -57, 40, -56, Vg.Col(255, 255, 255, 190), 2.4f);
                break;
            case "magitek":
                b.Poly(new Vector2[] { new(2, -20), new(2, -52), new(14, -60), new(46, -56), new(60, -40), new(60, -22) }, p.Main, L, 1.9f);
                b.Line(4, -40, 58, -36, Vg.Darken(p.Main, 0.4f), 1.4f);
                b.Line(30, -58, 30, -21, Vg.Darken(p.Main, 0.4f), 1.4f);
                Block(b, 40, -50, 70, -42, 2, Vg.Lighten(p.Main, 0.14f), 1.5f);
                b.Circle(70, -46, 4 + (MathF.Sin(t * 4) * 0.8f), Vg.Col(120, 240, 255), L, 1.2f);
                b.Poly(new Vector2[] { new(12, -30), new(26, -30), new(22, -24), new(8, -24) }, p.Trim, L, 1.1f);
                break;
            default:
                // El de siempre: morro con rejilla y tapa. Cuanto más arreglado, más recto y más brillante.
                Round(b, 2, -54, 56, -22, 6, p.Main, L, 1.9f);
                Round(b, 2, -57, 54, -47, 4, k.Engine == 0 ? Vg.Darken(p.Main, 0.1f) : Vg.Lighten(p.Main, 0.12f), L, 1.7f);
                for (var i = 0; i < 4; i++)
                    b.Line(14 + (i * 7), -40, 14 + (i * 7), -28, Vg.Darken(p.Main, 0.42f), 2.2f);
                b.Line(3, -25, 55, -25, p.Trim, 2.6f);
                if (worn)
                {
                    Patch(b, 44, -36, 12, 10, 0.2f);
                    Patch(b, 12, -51, 10, 7, -0.15f);
                    b.Ellipse(29, -51, 5, 2.6f, Vg.Col(150, 84, 52, 190));
                    b.Ellipse(50, -48, 3, 2, Vg.Col(150, 84, 52, 190));
                    b.Curve(20, -57, 24, -52, 21, -47, Vg.Darken(p.Main, 0.5f), 1.2f);
                }
                else
                {
                    b.Curve(7, -54, 26, -55.4f, 48, -54, Vg.Col(255, 255, 255, k.Body >= 2 ? 220 : 120), 1.9f);
                }

                if (k.Body >= 2)
                {
                    // Estampado de pompón en la chapa.
                    b.Circle(46, -36, 5.6f, p.Trim, L, 1.1f);
                    b.Circle(46, -36, 3.4f, Vg.Col(244, 190, 80));
                }

                break;
        }
    }

    private static void Wheel(Vg v, float r, TractorLook k, Paint p, float roll, bool rear)
    {
        var flat = k.Wheels == 0 ? 0.9f : 1;
        var w = v;
        if (k.Wheels == 0)
        {
            w = v.At(new Vector2(0, r * 0.1f));
            w.Stretch *= new Vector2(1.06f, flat);
        }

        if (k.Skin == "loporrit")
        {
            Moon(w, r, p, roll);
            return;
        }

        // Tacos.
        var n = rear ? 14 : 10;
        var lug = k.Wheels switch { 0 => 0, 1 => r * 0.05f, 2 => r * 0.1f, _ => r * 0.13f };
        if (lug > 0)
        {
            for (var i = 0; i < n; i++)
            {
                var q = w.At(Vector2.Zero, roll + (i * MathF.Tau / n));
                q.Rect(-r * 0.12f, -r - lug, r * 0.12f, -r * 0.82f, p.Tyre, L, 1.1f);
            }
        }

        w.Circle(0, 0, r, p.Tyre, L, 1.9f);
        w.Circle(0, 0, r * 0.78f, 0, Vg.Darken(p.Tyre, 0.35f), 1.4f);
        w.Arc(0, 0, r * 0.88f, r * 0.88f, 3.6f, 4.9f, Vg.Col(255, 255, 255, 80), 2);
        w.Circle(0, 0, r * 0.6f, p.Hub, L, 1.6f);
        var h = w.At(Vector2.Zero, roll);
        switch (k.Skin)
        {
            case "magitek":
                for (var i = 0; i < 3; i++)
                    h.At(Vector2.Zero, i * MathF.Tau / 3).Rect(-r * 0.09f, -r * 0.54f, r * 0.09f, 0, Vg.Col(66, 74, 96));
                h.Circle(0, 0, r * 0.22f, Vg.Col(230, 254, 255), L, 1.2f);
                break;
            case "moogle":
                h.Heart(0, -r * 0.06f, r * 0.3f, Vg.Col(240, 90, 110));
                break;
            default:
                for (var i = 0; i < 6; i++)
                    h.At(Vector2.Zero, i * MathF.Tau / 6).Line(0, -r * 0.2f, 0, -r * 0.52f, Vg.Darken(p.Hub, 0.36f), rear ? 2.6f : 1.8f);
                h.Circle(0, 0, r * 0.2f, Vg.Lighten(p.Hub, 0.3f), L, 1.2f);
                if (k.Wheels >= 3)
                    h.Star(0, 0, r * 0.17f, Vg.Col(240, 90, 90), 0);
                break;
        }

        if (k.Wheels == 0)
        {
            Patch(w, r * 0.62f, -r * 0.6f, r * 0.42f, r * 0.3f, 0.8f);
            if (rear)
                Patch(w, -r * 0.8f, r * 0.1f, r * 0.34f, r * 0.28f, 1.4f);
        }
    }

    /// <summary>Rueda del tractor loporrit: una luna entera, con sus cráteres, que va dando vueltas.</summary>
    private static void Moon(Vg w, float r, Paint p, float roll)
    {
        w.Circle(0, 0, r + 1.4f, p.Tyre, L, 2);
        w.Arc(0, 0, r * 0.86f, r * 0.86f, 0.1f, 1.7f, Vg.Darken(p.Tyre, 0.2f), r * 0.14f);
        w.Arc(0, 0, r * 0.84f, r * 0.84f, 3.5f, 4.7f, Vg.Col(255, 255, 255, 200), 2);
        var h = w.At(Vector2.Zero, roll);
        foreach (var (a, d, s) in new[] { (0.3f, 0.72f, 0.17f), (1.5f, 0.78f, 0.11f), (2.5f, 0.68f, 0.2f), (3.7f, 0.78f, 0.12f), (4.6f, 0.7f, 0.16f), (5.6f, 0.8f, 0.09f) })
        {
            var (x, y) = (MathF.Cos(a) * r * d, MathF.Sin(a) * r * d);
            h.Circle(x, y, r * s, Vg.Darken(p.Tyre, 0.2f), Vg.Darken(p.Tyre, 0.42f), 1);
            h.Circle(x + (r * 0.02f), y + (r * 0.03f), r * s * 0.62f, Vg.Darken(p.Tyre, 0.1f));
        }

        // Buje: huella de conejo.
        w.Circle(0, 0, r * 0.42f, p.Hub, L, 1.5f);
        h.Ellipse(0, r * 0.1f, r * 0.15f, r * 0.12f, Vg.Col(244, 140, 170));
        foreach (var x in new[] { -0.17f, 0, 0.17f })
            h.Circle(x * r, r * (x == 0 ? -0.16f : -0.09f), r * 0.07f, Vg.Col(244, 140, 170));
    }

    /// <summary>La luna del morro: una media luna dorada que va dormida.</summary>
    private static void Crescent(Vg v, float r, uint col, float t)
    {
        const int n = 12;
        Span<Vector2> ring = stackalloc Vector2[n * 2];
        for (var i = 0; i < n; i++)
        {
            var f = i / (n - 1f);
            var a = -1.95f + (f * 3.9f);
            var (s, c) = MathF.SinCos(a);
            ring[i] = new Vector2(c * r, s * r);
            var fat = MathF.Sin(f * MathF.PI) * 0.62f;
            ring[(n * 2) - 1 - i] = new Vector2((c * r) - (fat * r) - (r * 0.02f), s * r * (1 - (fat * 0.24f)));
        }

        for (var i = 0; i < n - 1; i++)
            v.Poly(new[] { ring[i], ring[i + 1], ring[(n * 2) - 2 - i], ring[(n * 2) - 1 - i] }, col);
        v.Outline(ring, L, 1.8f);
        v.Arc(0, 0, r * 0.86f, r * 0.86f, -1.2f, -0.2f, Vg.Col(255, 255, 255, 190), 2);
        v.Arc(r * 0.66f, -r * 0.16f, r * 0.13f, r * 0.12f, 0.2f, MathF.PI - 0.2f, L, 1.5f);
        v.Ellipse(r * 0.62f, r * 0.16f, r * 0.12f, r * 0.08f, Vg.Col(255, 150, 130, 180));
        v.Arc(r * 0.8f, r * 0.2f, r * 0.12f, r * 0.1f, 0.4f, 2.4f, L, 1.3f);
    }

    /// <summary>La cara y los adornos de delante.</summary>
    private static void Front(Vg b, TractorLook k, Paint p, float t)
    {
        var blink = (t % 4.2f) < 0.14f;
        void Eye(float x, float y, float r)
        {
            if (blink)
            {
                b.Line(x - r, y, x + r, y, L, 1.6f);
                return;
            }

            b.Ellipse(x, y, r * 0.8f, r, L);
            b.Circle(x - (r * 0.2f), y - (r * 0.36f), r * 0.32f, Craft.White);
        }

        var wag = MathF.Sin(t * 5) * 0.09f;
        switch (k.Skin)
        {
            case "loporrit":
            {
                // Media luna dorada de mascarón y una estrella que se mece colgada de ella.
                var moon = b.At(new Vector2(60, -52), 0.12f + (wag * 0.2f));
                Crescent(moon, 17, Vg.Col(255, 216, 104), t);
                var star = moon.At(new Vector2(-4, -15), wag * 3);
                star.Line(0, 0, 0, 7, L, 1.2f);
                GardenPainter.FatStar(star, 0, 12, 5.6f, Vg.Col(255, 244, 190));
                break;
            }

            case "moogle":
            {
                var ear = b.At(new Vector2(22, -57), -0.2f);
                ear.Tri(-7, 3, 7, 1, -1, -17, p.Main, L, 1.7f);
                ear.Tri(-3.4f, 0, 3.4f, -1, -0.6f, -11, Vg.Col(250, 180, 196));
                ear = b.At(new Vector2(46, -56), 0.3f);
                ear.Tri(-7, 1, 7, 3, 1, -17, p.Main, L, 1.7f);
                ear.Tri(-3.4f, -1, 3.4f, 0, 0.6f, -11, Vg.Col(250, 180, 196));
                b.Curve(34, -60, 36, -74, 42, -80, L, 3.4f);
                b.Curve(34, -60, 36, -74, 42, -80, Vg.Col(120, 90, 80), 1.6f);
                Pom(b.At(new Vector2(42 + (wag * 20), -86)), 9.4f, p.Trim, t);
                Eye(33, -44, 3.4f);
                Eye(52, -44, 3);
                b.Circle(44, -38, 4.2f, Vg.Col(236, 76, 84), L, 1.3f);
                b.Circle(42.8f, -39.4f, 1.3f, Craft.White);
                b.Curve(37, -33, 41, -29.4f, 44, -33, L, 1.4f);
                b.Curve(44, -33, 47, -29.4f, 51, -33, L, 1.4f);
                b.Ellipse(27, -37, 4, 2.4f, Vg.Col(255, 150, 160, 150));
                break;
            }

            case "chocobo":
                for (var i = 0; i < 3; i++)
                    MogPainter.Leaf(b.At(new Vector2(28 + (i * 4), -59), -0.6f + (i * 0.4f) + wag), new Vector2(-3, -17), 6, i == 1 ? Vg.Col(255, 232, 130) : p.Main, L);
                Eye(42, -45, 4);
                b.Fan(new Vector2(60, -40), Soft(new(50, -46), new(62, -47), new(72, -39), new(62, -34), new(50, -34)), p.Trim, L, 1.7f);
                b.Line(53, -39.6f, 69, -39.4f, Vg.Darken(p.Trim, 0.4f), 1.3f);
                b.Ellipse(36, -37, 4, 2.4f, Vg.Col(255, 150, 120, 150));
                break;
            case "cactuar":
                foreach (var (x, y) in new[] { (10f, -50f), (20f, -58f), (32f, -61f), (12f, -32f), (58f, -50f), (24f, -27f) })
                {
                    b.Line(x - 3, y, x + 3, y, Vg.Col(250, 250, 220), 1.4f);
                    b.Line(x, y - 3, x, y + 3, Vg.Col(250, 250, 220), 1.4f);
                }

                b.Circle(36, -44, 3.6f, L);
                b.Circle(51, -44, 3.6f, L);
                b.Ellipse(43.6f, -34, 3.4f, 5, L);
                MogPainter.Blossom(b, 38, -64, 6, Vg.Col(255, 130, 170), Gold, L);
                break;
            case "namazu":
                b.Fan(new Vector2(46, -32), Soft(new(26, -36), new(46, -39), new(62, -36), new(60, -24), new(44, -22), new(28, -25)), p.Trim, L, 1.5f);
                b.Curve(30, -32, 46, -28, 61, -32, L, 1.5f);
                foreach (var x in new[] { 34f, 53f })
                {
                    b.Circle(x, -50, 6.4f, Craft.White, L, 1.5f);
                    b.Circle(x + 1.4f, -49.6f, blink ? 0.8f : 3.2f, L);
                }

                b.Curve(60, -34, 74, -36, 76, -24 + (wag * 30), L, 2.4f);
                b.Curve(30, -34, 18, -34, 14, -22 + (wag * 30), L, 2.4f);
                foreach (var x in new[] { 14f, 21f })
                    b.Circle(x, -46, 2.4f, Vg.Darken(p.Main, 0.2f));
                Round(b, 5, -36, 22, -26, 2, Vg.Col(206, 72, 70), L, 1.2f);
                b.Circle(13.4f, -31, 3, Vg.Col(255, 226, 120), L, 0.9f);
                break;
            case "magitek":
            {
                var glow = 0.6f + (0.4f * MathF.Sin(t * 3));
                b.Circle(20, -42, 7, Vg.Col(255, 80, 90, (int)(60 * glow)));
                b.Circle(20, -42, 4, Vg.Mix(Vg.Col(180, 50, 60), Vg.Col(255, 150, 150), glow), L, 1.3f);
                break;
            }

            case "pumpkin":
            {
                var lit = Vg.Mix(Vg.Col(255, 200, 90), Vg.Col(255, 244, 170), 0.5f + (0.5f * MathF.Sin((t * 7) + MathF.Sin(t * 3))));
                b.Tri(26, -42, 35, -42, 31, -50, lit, L, 1.2f);
                b.Tri(43, -42, 52, -42, 47, -50, lit, L, 1.2f);
                b.Poly(new Vector2[] { new(23, -36), new(55, -36), new(48, -27), new(31, -27) }, lit, L, 1.2f);
                b.Rect(35, -36, 39, -32.4f, p.Main, L, 0.9f);
                b.Rect(43, -30.4f, 47, -27, p.Main, L, 0.9f);
                break;
            }

            default:
            {
                // La antena del pompón: caída de viejo, tiesa cuando ya está como nuevo.
                var lift = k.Body switch { 0 => 0.2f, 1 => 0.55f, 2 => 0.85f, _ => 1 };
                var tip = new Vector2(60 - (lift * 12) + (wag * 18), -56 - (lift * 27));
                b.Curve(47, -56, 48, -58 - (lift * 24), tip.X, tip.Y, L, 3.2f);
                b.Curve(47, -56, 48, -58 - (lift * 24), tip.X, tip.Y, Vg.Col(140, 110, 92), 1.5f);
                Pom(b.At(tip), 6.4f + (lift * 2), k.Body switch { 0 => Vg.Col(190, 130, 118), 1 => Vg.Col(220, 104, 96), _ => Vg.Col(244, 72, 80) }, t);
                break;
            }
        }
    }

    internal static void Pom(Vg v, float r, uint col, float t)
    {
        Span<Vector2> pts = stackalloc Vector2[22];
        for (var i = 0; i < pts.Length; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / pts.Length);
            var q = i % 2 == 0 ? r : r * 0.86f;
            pts[i] = new Vector2(c * q, s * q);
        }

        v.Fan(Vector2.Zero, pts, col, L, 1.5f);
        v.Ellipse(-r * 0.3f, -r * 0.34f, r * 0.36f, r * 0.28f, Vg.Lighten(col, 0.42f));
    }

    /// <summary>Lo que lleva detrás: el arado, la cuba de riego o el remolque.</summary>
    private static void Hitch(Vg v, TractorLook k, Paint p, FarmTool tool, float roll, float t, bool moving, float load, string? crop)
    {
        var level = tool switch { FarmTool.Plow or FarmTool.Sow => k.Plow, FarmTool.Water => k.Tank, FarmTool.Harvest => k.Trailer, _ => 0 };
        if (level <= 0)
            return;
        var bounce = moving ? MathF.Sin(roll * 2.2f) * 1.1f : 0;
        v.Line(-46, -20, -66, -16 + bounce, L, 5);
        v.Line(-46, -20, -66, -16 + bounce, Vg.Col(140, 136, 152), 2.6f);
        var h = v.At(new Vector2(-88, bounce));
        v.Ellipse(-88, 1, 34, 5, Vg.Col(30, 24, 40, 60));
        Implement(h, k, p, tool, roll, t, moving, load, crop);
    }

    private static void Implement(Vg h, TractorLook k, Paint p, FarmTool tool, float roll, float t, bool moving, float load, string? crop)
    {
        var level = tool switch { FarmTool.Water => k.Tank, FarmTool.Harvest => k.Trailer, _ => k.Plow };
        var metal = level switch { 1 => Vg.Col(160, 136, 118), 2 => Vg.Col(170, 176, 194), _ => Vg.Col(206, 212, 232) };
        switch (tool)
        {
            case FarmTool.Plow or FarmTool.Sow:
            {
                Round(h, -26, -22, 24, -14, 2, tool == FarmTool.Sow ? p.Trim : p.Main, L, 1.6f);
                for (var i = 0; i < 3; i++)
                {
                    var x = -18 + (i * 17);
                    h.Line(x, -14, x - 4, -6, L, 3.4f);
                    var d = h.At(new Vector2(x - 5, -4), roll * 1.4f);
                    d.Circle(0, 0, 8.4f, metal, L, 1.5f);
                    for (var q = 0; q < 4; q++)
                        d.At(Vector2.Zero, q * MathF.PI / 2).Line(0, -3, 0, -7, Vg.Darken(metal, 0.36f), 1.3f);
                    d.Circle(0, 0, 2.2f, p.Hub, L, 1);
                    if (moving && tool == FarmTool.Plow)
                    {
                        for (var q = 0; q < 3; q++)
                        {
                            var u = ((t * 3.4f) + (q / 3f) + (i * 0.2f)) % 1;
                            h.Circle(x - 8 - (u * 16), -4 - (MathF.Sin(u * MathF.PI) * 14), 2.4f * (1 - (u * 0.5f)), Vg.Col(140, 96, 70, (int)(255 * (1 - u))));
                        }
                    }
                }

                if (tool == FarmTool.Sow)
                {
                    // Tolvas con la semilla.
                    foreach (var x in new[] { -16f, 1f, 18f })
                    {
                        h.Poly(new Vector2[] { new(x - 8, -40), new(x + 8, -40), new(x + 4, -22), new(x - 4, -22) }, Vg.Lighten(metal, 0.1f), L, 1.5f);
                        h.Ellipse(x, -40, 8, 2.8f, Vg.Col(240, 206, 120), L, 1.2f);
                    }
                }

                if (level >= 3)
                    h.Star(-1, -18, 4, Vg.Col(255, 220, 110), 0);
                break;
            }

            case FarmTool.Water:
            {
                Round(h, -27, -44, 23, -14, 13, level == 1 ? Vg.Col(176, 132, 92) : p.Trim, L, 1.8f);
                foreach (var x in new[] { -14f, 10f })
                    h.Line(x, -43, x, -15, level == 1 ? Vg.Col(116, 112, 126) : p.Main, 3);
                h.Curve(-20, -39, -4, -42, 14, -40, Vg.Col(255, 255, 255, 170), 2);
                Block(h, -7, -50, 3, -43, 1.6f, metal, 1.3f);
                Round(h, -40, -17, -26, -12, 2, metal, L, 1.4f);
                if (moving || load > 0)
                {
                    for (var i = 0; i < 9; i++)
                    {
                        var u = ((t * 1.9f) + (i / 9f)) % 1;
                        h.Circle(-40 - (u * 15) - ((i % 3) * 3), -13 + (u * u * 13) - (MathF.Sin(u * 3) * 5), 1.9f, Vg.Col(130, 206, 250, 230));
                    }
                }

                SmallWheel(h, -12, 9, p, roll);
                SmallWheel(h, 10, 9, p, roll);
                if (level >= 3)
                    h.Star(-2, -29, 5, Vg.Col(120, 200, 250), 0);
                break;
            }

            default:
            {
                // Remolque de tablas con la cosecha.
                var wood = level == 1 ? Vg.Col(176, 132, 92) : level == 2 ? Oak : Vg.Lighten(Oak, 0.18f);
                if (load > 0)
                {
                    var n = 3 + (int)(MathF.Min(1, load) * 5);
                    for (var i = 0; i < n; i++)
                        CropIcon(h.At(new Vector2(-22 + (i * 42f / n) + 3, -38 - ((i % 2) * 5) - (MathF.Min(1, load) * 4)), ((i % 3) - 1) * 0.3f, 0.56f), crop ?? "wheat", t);
                }

                h.Poly(new Vector2[] { new(-31, -37), new(27, -37), new(23, -13), new(-27, -13) }, wood, L, 1.8f);
                h.Line(-30, -29, 25.6f, -29, Vg.Darken(wood, 0.34f), 1.3f);
                h.Line(-28.6f, -21, 24.4f, -21, Vg.Darken(wood, 0.34f), 1.3f);
                foreach (var x in new[] { -18f, 14f })
                    h.Line(x, -37, x, -13, p.Main, 3.2f);
                if (level >= 3)
                    h.Heart(-2, -26, 5, Vg.Col(240, 90, 110));
                SmallWheel(h, -14, 10, p, roll);
                SmallWheel(h, 12, 10, p, roll);
                break;
            }
        }
    }

    private static void SmallWheel(Vg h, float x, float r, Paint p, float roll)
    {
        h.Circle(x, -r, r, p.Tyre, L, 1.6f);
        var w = h.At(new Vector2(x, -r), roll * 23 / r);
        w.Circle(0, 0, r * 0.56f, p.Hub, L, 1.1f);
        w.Line(0, -r * 0.5f, 0, r * 0.5f, Vg.Darken(p.Hub, 0.36f), 1.2f);
        w.Line(-r * 0.5f, 0, r * 0.5f, 0, Vg.Darken(p.Hub, 0.36f), 1.2f);
    }
}
