using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Lo que solo sale en la pelea con los piratas: garfios, bombas, el barril del duelo y el cañón de nueces.</summary>
public static partial class BoatPainter
{
    /// <summary>El tricornio del capitán, con su pluma y su raspa.</summary>
    public static void CaptainHat(Vg v, float t)
    {
        var hat = Vg.Col(52, 44, 62);
        MogPainter.Feather(v, new Vector2(6, -41), new Vector2(19, -50 + MathF.Sin(t * 3)), 4, Vg.Col(240, 84, 96), Craft.L, 1.2f);
        v.Fan(new Vector2(0, -40), Craft.Soft(new(-16, -37), new(-9, -46), new(0, -49), new(9, -46), new(15, -38), new(0, -35.6f)), hat, Craft.L, 1.7f);
        v.Soft(-3, -44, 6, 3, Vg.Lighten(hat, 0.4f), 0.6f);
        v.Curve(-15, -37.6f, 0, -34.6f, 14, -38.4f, Craft.Gold, 1.7f);
        Skull(v.At(new Vector2(-1, -41.4f), 0, 0.28f), Vg.Col(252, 252, 255), hat);
    }

    /// <summary>El fogonazo y el humo de un cañón (<paramref name="k"/>, de 1 a 0), hacia la izquierda.</summary>
    public static void Muzzle(Vg v, float k, int seed)
    {
        if (k <= 0)
            return;
        var gone = 1 - k;
        for (var i = 0; i < 6; i++)
        {
            var a = (i * 1.3f) + seed;
            v.Soft(-6 - (gone * (14 + (i * 5))), (MathF.Sin(a) * 7) - (gone * 13), 6 + (gone * 12), 5 + (gone * 10), Vg.Col(226, 226, 236), 0.6f * k);
        }

        if (k < 0.55f)
            return;
        var f = (k - 0.55f) / 0.45f;
        v.Soft(-9, 0, 20 * f, 15 * f, Vg.Col(255, 190, 80), 0.9f * f);
        v.Star(-8, 0, 12 * f, Vg.Col(255, 206, 92), seed);
        v.Star(-8, 0, 7 * f, Vg.Col(255, 250, 220), seed + 0.5f);
    }

    /// <summary>El cañoncito de nueces de la popa. <paramref name="charge"/>, de 0 a 1.</summary>
    public static void NutCannon(Vg v, float charge, bool ready, float kick, float t)
    {
        var brass = Vg.Col(240, 190, 88);
        if (ready)
        {
            v.Soft(0, -12, 34, 30, Vg.Col(255, 220, 110), 0.5f + (0.25f * MathF.Sin(t * 7)));
            for (var i = 0; i < 5; i++)
            {
                var (sn, cs) = MathF.SinCos((t * 1.6f) + (i * MathF.Tau / 5));
                v.Star(cs * 25, -13 + (sn * 19), 3 + MathF.Sin((t * 8) + i), Vg.Col(255, 244, 180), t * 2);
            }
        }

        // La cureña con sus ruedas.
        Craft.Wood(v, -12, -8, 11, -2, Craft.Oak, 1.6f, false, 1.4f);
        foreach (var x in new[] { -8f, 7f })
        {
            v.Circle(x, -1.4f, 4.4f, Craft.Walnut, Craft.L, 1.4f);
            v.Circle(x, -1.4f, 2.4f, Vg.Lighten(Craft.Walnut, 0.3f), Vg.Darken(Craft.Walnut, 0.3f), 0.8f);
            v.Circle(x, -1.4f, 1, brass, Craft.L, 0.6f);
        }

        // El tubo, que apunta al barco y recula al disparar.
        var e = v.At(new Vector2(-1 - (kick * 5), -12), -0.42f);
        e.Fan(new Vector2(2, 0), Craft.Soft(new(-13, -5.6f), new(-4, -7), new(12, -5.4f), new(17, -6.8f), new(19.6f, -7), new(19.6f, 7), new(17, 6.8f), new(12, 5.4f), new(-4, 7), new(-13, 5.6f), new(-15.6f, 0)), brass, Craft.L, 1.7f);
        e.Soft(2, 3.4f, 14, 2.6f, Vg.Darken(brass, 0.4f), 0.7f);
        e.Curve(-12, -3.4f, 0, -5.2f, 13, -3.4f, Vg.Lighten(brass, 0.75f), 1.7f);
        foreach (var x in new[] { -7f, 5f })
        {
            e.Line(x, -6.6f, x, 6.6f, Craft.L, 3.6f);
            e.Line(x, -6, x, 6, Vg.Col(222, 78, 88), 2.2f);
        }

        e.Ellipse(19, 0, 2.6f, 6.4f, Vg.Col(60, 42, 48), Craft.L, 1.2f);

        // El pompón del culatín se va encendiendo según se carga.
        var pom = Vg.Mix(Vg.Col(150, 120, 130), Vg.Col(232, 70, 84), charge);
        e.Line(-15, 0, -18, 0, Craft.L, 2.4f);
        e.Circle(-21, 0, 4.6f, pom, Craft.L, 1.3f);
        e.Circle(-22.4f, -1.6f, 1.5f, Vg.Lighten(pom, 0.6f));
        if (charge > 0.35f)
            ItemPainter.Icon(e.At(new Vector2(22 + (ready ? MathF.Sin(t * 9) : 0), -1), 0.4f, 0.27f), "nut", t);

        // Lo cargado que está, en un arco.
        v.Arc(0, -13, 24, 24, -MathF.PI / 2, MathF.PI * 1.5f, Vg.Col(20, 26, 48, 150), 4.4f);
        if (charge > 0.01f)
            v.Arc(0, -13, 24, 24, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * charge), ready ? Vg.Col(255, 236, 130) : Vg.Col(255, 178, 84), 2.8f);
    }

    /// <summary>Un garfio de tres puntas; el origen, donde se clava, y la cuerda sale hacia arriba.</summary>
    public static void Hook(Vg v)
    {
        var steel = Vg.Col(176, 186, 206);
        v.Line(0, -15, 0, 2, Craft.L, 5);
        foreach (var s in new[] { -1f, 1f })
            v.Stroke(0, 2, s * 9, 3, s * 10, -6, Craft.L, 5, 0.6f);
        v.Line(0, -15, 0, 2, steel, 2.8f);
        foreach (var s in new[] { -1f, 1f })
        {
            v.Stroke(0, 2, s * 9, 3, s * 10, -6, steel, 2.8f, 0.6f);
            v.Poly(new Vector2[] { new((s * 10) - 3, -5), new((s * 10) + 3, -5), new((s * 10) + (s * 0.6f), -11) }, Vg.Lighten(steel, 0.35f), Craft.L, 1.1f);
        }

        v.Line(-0.8f, -13, -0.8f, 1, Craft.White, 0.8f);
        v.Circle(0, -17, 3.2f, 0, Craft.L, 3.4f);
        v.Circle(0, -17, 3.2f, 0, steel, 1.7f);
    }

    /// <summary>Una cuerda trenzada por esos puntos.</summary>
    public static void Rope(Vg v, ReadOnlySpan<Vector2> p)
    {
        for (var i = 1; i < p.Length; i++)
            v.Line(p[i - 1].X, p[i - 1].Y, p[i].X, p[i].Y, Craft.L, 4.6f);
        var rope = Vg.Col(222, 184, 124);
        for (var i = 1; i < p.Length; i++)
            v.Line(p[i - 1].X, p[i - 1].Y, p[i].X, p[i].Y, rope, 2.8f);
        for (var i = 1; i < p.Length; i++)
        {
            for (var j = 0; j < 3; j++)
            {
                var q = Vector2.Lerp(p[i - 1], p[i], (j + 0.5f) / 3);
                v.Line(q.X - 1.1f, q.Y - 1.3f, q.X + 1.1f, q.Y + 1.3f, Vg.Darken(rope, 0.36f), 0.9f);
            }
        }
    }

    /// <summary>Un grumete pirata que baja colgado de la cuerda con una pinza; el origen, su barriga.</summary>
    public static void Mate(Vg v, float t, bool falling)
    {
        if (!falling)
        {
            // La polea de la que cuelga.
            v.Line(0, -19, 0, -8, Craft.L, 3.6f);
            v.Line(0, -19, 0, -8, Craft.Oak, 2);
            v.Circle(0, -20, 4, Craft.Walnut, Craft.L, 1.3f);
            v.Circle(0, -20, 1.4f, Craft.Gold, Craft.L, 0.6f);
        }

        var e = v.At(new Vector2(0, 11), falling ? 0 : MathF.Sin(t * 3) * 0.12f, 0.82f);
        e.Stretch = new Vector2(-1, 1);
        Gull(e, t, falling, true);

        // Un cuchillo de pescado en el pico, faltaría más.
        var k = v.At(new Vector2(-20, -5), -0.2f);
        k.Poly(new Vector2[] { new(-11, -2.2f), new(2, -2.4f), new(2, 1.6f), new(-8, 1.8f) }, Vg.Col(222, 230, 244), Craft.L, 1.1f);
        k.Line(-9, -1, 1, -1.2f, Craft.White, 0.8f);
        k.Line(2, -0.4f, 7, -0.2f, Craft.L, 3.6f);
        k.Line(2, -0.4f, 7, -0.2f, Vg.Col(214, 58, 66), 2);
    }

    /// <summary>Una bomba de las que no se tocan: roja, con púas y calavera.</summary>
    public static void Bomb(Vg v, float t, float spin)
    {
        var red = Vg.Col(214, 52, 60);
        v.Soft(0, 0, 21, 21, Vg.Col(255, 70, 50), 0.45f + (0.25f * MathF.Sin(t * 14)));
        for (var i = 0; i < 8; i++)
        {
            var (sn, cs) = MathF.SinCos((i * MathF.PI / 4) + (spin * 0.25f));
            var side = new Vector2(-sn, cs) * 2.9f;
            var (a, b) = (new Vector2(cs, sn) * 9, new Vector2(cs, sn) * 15.4f);
            v.Poly(new[] { a + side, b, a - side }, Vg.Col(120, 126, 146), Craft.L, 1.1f);
        }

        v.Circle(0, 0, 11, red, Craft.L, 1.8f);
        v.Soft(3, 4, 8, 6, Vg.Darken(red, 0.5f), 0.7f);
        v.Soft(-4, -5, 5, 4, Vg.Lighten(red, 0.7f), 0.9f);
        Skull(v.At(new Vector2(0, 0.6f), 0, 0.42f), Vg.Col(255, 248, 236), red);

        // La mecha.
        v.Curve(5, -9, 9, -15, 14, -14, Craft.L, 3);
        v.Curve(5, -9, 9, -15, 14, -14, Vg.Col(232, 206, 150), 1.6f);
        v.Star(15, -14, 5.4f + MathF.Sin(t * 31), Vg.Col(255, 176, 60), t * 9);
        v.Circle(15, -14, 1.9f, Vg.Col(255, 252, 220));
    }

    /// <summary>La tabla con dos clavos que arregla el casco.</summary>
    public static void Plank(Vg v, float t)
    {
        Craft.Wood(v, -15, -5, 15, 4, Vg.Lighten(Craft.Oak, 0.12f), 1.6f, false, 1.7f);
        foreach (var x in new[] { -11f, 11f })
        {
            v.Circle(x, -0.4f, 1.7f, Vg.Col(196, 204, 220), Craft.L, 0.8f);
            v.Circle(x - 0.4f, -0.9f, 0.5f, Craft.White);
        }

        // Una cruz verde, para que se vea que es de las buenas.
        v.Circle(0, -0.4f, 5, Vg.Col(96, 186, 112), Craft.L, 1.1f);
        v.Line(-2.6f, -0.4f, 2.6f, -0.4f, Craft.White, 1.8f);
        v.Line(0, -3, 0, 2.2f, Craft.White, 1.8f);
        v.Star(12, -8, 3 + MathF.Sin(t * 6), Vg.Col(255, 250, 200), t);
    }

    /// <summary>El barril que flota, con el capitán encima. El origen, a ras de agua.</summary>
    public static void Barrel(Vg v, float t)
    {
        v.Soft(0, 6, 28, 8, Vg.Col(10, 32, 66), 0.45f);
        var wood = Craft.Oak;
        v.Fan(new Vector2(0, -6), Craft.Soft(new(-15, -18), new(15, -18), new(18.6f, -6), new(15.6f, 8), new(-15.6f, 8), new(-18.6f, -6)), wood, Craft.L, 1.9f);
        for (var i = -2; i <= 2; i++)
        {
            v.Curve(i * 6, -18, i * 7.2f, -6, i * 6.2f, 8, Vg.Darken(wood, 0.34f), 1.1f);
            v.Curve((i * 6) - 1.4f, -17, (i * 7.2f) - 1.6f, -6, (i * 6.2f) - 1.4f, 7, Vg.Lighten(wood, 0.35f), 0.7f);
        }

        v.Soft(9, -4, 7, 11, Vg.Darken(wood, 0.5f), 0.45f);
        foreach (var y in new[] { -13f, 1f })
        {
            v.Curve(-17, y, 0, y + 3.4f, 17, y, Craft.L, 4.6f);
            v.Curve(-17, y, 0, y + 3.4f, 17, y, Vg.Col(150, 160, 182), 2.8f);
            v.Curve(-13, y + 0.1f, -4, y + 2, 2, y + 2.2f, Vg.Col(232, 238, 250), 0.8f);
        }

        v.Ellipse(0, -18.4f, 15.4f, 3.8f, Vg.Lighten(wood, 0.26f), Craft.L, 1.6f);
        v.Ellipse(0, -18.4f, 10, 2, 0, Vg.Darken(wood, 0.16f), 0.9f);

        // El agua que lo rodea.
        for (var i = 0; i < 2; i++)
        {
            var k = ((t * 0.7f) + (i * 0.5f)) % 1;
            v.Ellipse(0, 6, 19 + (k * 15), 3 + (k * 3.4f), 0, Vg.Col(255, 255, 255, (int)(190 * (1 - k))), 1.4f);
        }

        v.Fan(new Vector2(0, 8), Craft.Soft(new(-22, 6), new(-12, 3.4f), new(0, 5.4f), new(12, 3.4f), new(22, 6), new(10, 11), new(-10, 11)), Vg.Col(120, 190, 226, 190));
    }
}
