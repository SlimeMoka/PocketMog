using System;
using System.Numerics;
using PocketMog.UI.Games;

namespace PocketMog.UI;

/// <summary>
/// Los diez jefes de la torre. Miran a la izquierda, con los pies en (0, 0) y unas 110 unidades de alto.
/// <c>charge</c> (0 a 1): cuánto lleva preparado el golpe enorme; <c>rage</c>: está enfadado, con la mitad de la vida.
/// </summary>
internal static class TowerBosses
{
    /// <summary>Alto aproximado de cada uno, para poner encima las cifras.</summary>
    public static float Height(string id) => id switch { "boss_tome" => 96, "boss_ice" => 104, "boss_storm" => 118, "boss_king" => 126, _ => 112 };

    public static void Draw(Vg v, string id, float t, float fade, bool hurt, float charge, bool rage)
    {
        var speed = rage ? 1.35f : 1;
        var f = new Foe(v, t * speed, fade, hurt);
        if (rage && fade > 0.9f)
        {
            // Aura de enfado.
            TowerScenes.Glow(v, 0, -56, 92 + (MathF.Sin(t * 5) * 4), Vg.Col(255, 70, 70), 1.1f);
        }

        if (charge > 0)
            TowerScenes.Glow(v, 0, -56, 70 + (charge * 36) + (MathF.Sin(t * 14) * 3), Vg.Col(255, 226, 130), 1.5f * charge);
        switch (id)
        {
            case "boss_ivy": Ivy(f, charge); break;
            case "boss_tome": Tome(f, charge); break;
            case "boss_clock": Clock(f, charge); break;
            case "boss_bloom": Bloom(f, charge); break;
            case "boss_tide": Tide(f, charge); break;
            case "boss_forge": Forge(f, charge); break;
            case "boss_ice": Ice(f, charge); break;
            case "boss_count": Count(f, charge); break;
            case "boss_storm": Storm(f, charge); break;
            default: King(f, charge); break;
        }

        if (charge > 0)
        {
            // Lucecitas que se juntan mientras prepara el golpe.
            for (var i = 0; i < 12; i++)
            {
                var k = ((t * 1.1f) + (i / 12f)) % 1;
                var (s, c) = MathF.SinCos((i * 2.4f) + (t * 0.8f));
                var r = 92 * (1 - k);
                v.Circle(c * r, -56 + (s * r * 0.8f), 1.4f + (k * 1.8f), Vg.Col(255, 240, 170, (int)(230 * k * charge)));
            }
        }
    }

    // ---------------- 10: el gólem de hiedra ----------------

    private static void Ivy(Foe f, float charge)
    {
        var stone = f.C(150, 152, 144);
        var moss = f.C(112, 164, 82);
        var wood = f.C(142, 102, 74);
        var b = MathF.Sin(f.T * 1.7f) * 1.6f;
        f.Shadow(50);

        // Brazo de atrás y piernas.
        f.Limb(30, -66 + b, 50, -56, 49, -30 + b - (charge * 40), 15, Vg.Darken(stone, 0.24f));
        f.Blob(Vg.Darken(stone, 0.14f), 40, -34 + b - (charge * 40), 50, -38 + b - (charge * 40), 60, -30 + b - (charge * 40), 58, -18 + b - (charge * 40), 46, -14 + b - (charge * 40), 38, -22 + b - (charge * 40));
        f.Blob(Vg.Darken(stone, 0.18f), 8, -26, 26, -28, 33, -12, 32, 0, 7, 0, 5, -12);
        f.Blob(stone, -28, -26, -8, -28, -4, -12, -5, 0, -33, 0, -32, -12);
        foreach (var (x0, x1) in new[] { (-31f, -7f), (9f, 30f) })
            f.V.Line(x0, -5, x1, -5, Vg.Darken(stone, 0.4f), 1.4f);

        // Cuerpo de rocas.
        f.Blob(stone, -33, -34 + b, -39, -58 + b, -30, -80 + b, -4, -88 + b, 24, -82 + b, 37, -62 + b, 34, -36 + b, 18, -22 + b, -16, -21 + b);
        foreach (var (x, y, rx, ry, s) in new[] { (-20f, -38f, 11f, 8f, 0.1f), (14f, -35f, 13f, 9f, 0.16f), (24f, -58f, 9f, 11f, 0.12f), (-28f, -60f, 7f, 10f, 0.06f) })
            f.Ball(x, y + b, rx, ry, Vg.Darken(stone, s), 1.2f);
        foreach (var (x0, y0, x1, y1, x2, y2) in new[] { (-9f, -30f, -5f, -37f, -9f, -43f), (33f, -47f, 26f, -45f, 21f, -47f), (6f, -76f, 11f, -69f, 8f, -63f) })
        {
            f.V.Line(x0, y0 + b, x1, y1 + b, f.Line, 1.4f);
            f.V.Line(x1, y1 + b, x2, y2 + b, f.Line, 1.4f);
        }

        // Corazón de ámbar que late.
        var beat = 1 + (MathF.Sin(f.T * 4) * 0.07f) + (charge * 0.25f);
        f.V.Circle(-1, -54 + b, 17 * beat, f.C(255, 210, 90, 60));
        f.V.Poly(new Vector2[] { new(-1, -67 + b), new(9, -59 + b), new(9, -49 + b), new(-1, -41 + b), new(-11, -49 + b), new(-11, -59 + b) }, f.C(246, 178, 70), f.Line, 1.6f);
        f.V.Poly(new Vector2[] { new(-1, -64 + b), new(6, -58 + b), new(-1, -54 + b), new(-8, -58 + b) }, f.C(255, 234, 160));

        // Musgo y hiedra.
        f.Patch(moss, -35, -72 + b, -22, -86 + b, 0, -91 + b, 24, -85 + b, 36, -68 + b, 24, -72 + b, 14, -66 + b, 4, -76 + b, -8, -70 + b, -18, -77 + b, -27, -67 + b);
        for (var i = 0; i < 9; i++)
            f.V.Circle(-32 + (i * 8), -80 + b + (MathF.Abs(i - 4) * 2.6f), 4.6f, i % 2 == 0 ? Vg.Lighten(moss, 0.18f) : Vg.Darken(moss, 0.1f));
        foreach (var (x, len, s) in new[] { (-26f, 26f, 0f), (18f, 32f, 2f), (30f, 22f, 4f) })
        {
            for (var i = 0; i < (int)(len / 6); i++)
            {
                var y = -74 + b + (i * 6);
                var xx = x + (MathF.Sin((i * 0.9f) + s + (f.T * 1.4f)) * 2.4f);
                f.V.Circle(xx, y, 1.2f, Vg.Darken(moss, 0.4f));
                var l = f.At(xx + (i % 2 == 0 ? 2.6f : -2.6f), y, 1, 1, i % 2 == 0 ? -0.7f : 0.7f);
                l.V.Fan(new Vector2(0, 2), new Vector2[] { new(0, -2.4f), new(3, 1), new(0, 5.4f), new(-3, 1) }, i % 3 == 0 ? Vg.Lighten(moss, 0.2f) : moss, Vg.Darken(moss, 0.5f), 0.8f);
            }
        }

        // Cabeza: un tocón con ojos.
        var h = f.At(-14, -88 + b, 1, 1, MathF.Sin(f.T * 1.3f) * 0.04f);
        h.Blob(wood, -20, 4, -22, -14, -15, -25, 0, -28, 15, -25, 21, -13, 19, 4, 8, 11, -9, 11);
        h.V.Ellipse(0, -25, 14.6f, 4.4f, h.C(226, 190, 140), h.Line, 1.4f);
        h.V.Ellipse(0, -25, 9, 2.6f, 0, h.C(176, 132, 92), 1.1f);
        h.V.Ellipse(0, -25, 4, 1.2f, 0, h.C(176, 132, 92), 1);
        foreach (var x in new[] { -15f, 11f, 16f })
            h.V.Curve(x, -14, x + 2, -4, x - 1, 6, Vg.Darken(wood, 0.35f), 1.2f);
        h.V.Fan(new Vector2(-3, -6), new Vector2[] { new(-17, -12), new(-3, -8), new(11, -12), new(12, -2), new(-3, 0), new(-18, -2) }, h.C(58, 38, 42));
        h.Glow(-11, -6, 3.6f, h.C(180, 255, 130));
        h.Glow(5, -6, 3.6f, h.C(180, 255, 130));
        h.V.Line(-18, -15, -5, -9, h.Line, 3);
        h.V.Line(12, -15, 0, -9, h.Line, 3);
        h.V.Poly(new Vector2[] { new(-12, 3), new(-7, 5), new(-3, 3), new(2, 5), new(7, 3), new(4, 8), new(-8, 8) }, h.C(58, 38, 42));
        h.Limb(10, -25, 16, -34, 24, -36, 3.4f, wood);
        foreach (var (x, y) in new[] { (24f, -38f), (18f, -36f), (27f, -32f) })
            h.V.Circle(x, y, 4, moss, Vg.Darken(moss, 0.5f), 1);
        MogPainter.Blossom(h.V, -13, -25, 7, h.C(255, 176, 200), h.C(255, 226, 120), h.C(150, 80, 110), f.T * 0.1f);
        MogPainter.Blossom(h.V, -20, -19, 4.6f, h.C(255, 236, 170), h.C(255, 200, 110), h.C(150, 100, 80), 1);

        // Brazo de delante, que levanta para golpear.
        var up = charge * 58;
        f.Limb(-31, -66 + b, -52, -60 - (up * 0.4f), -50, -32 + b - up, 16, stone);
        f.Blob(stone, -40, -30 + b - up, -44, -42 + b - up, -58, -42 + b - up, -67, -30 + b - up, -64, -16 + b - up, -50, -11 + b - up, -40, -18 + b - up);
        foreach (var y in new[] { -34f, -26f, -19f })
            f.V.Line(-65, y + b - up, -57, y + b - up, Vg.Darken(stone, 0.42f), 1.4f);
        f.Patch(moss, -60, -40 + b - up, -52, -45 + b - up, -42, -41 + b - up, -47, -36 + b - up, -56, -35 + b - up);
    }

    // ---------------- 20: el tomo voraz ----------------

    private static void Tome(Foe f, float charge)
    {
        var cover = f.C(128, 58, 104);
        var gold = f.C(236, 188, 96);
        var page = f.C(252, 240, 210);
        var b = MathF.Sin(f.T * 2.2f) * 4;
        f.Shadow(44);

        // Páginas sueltas alrededor.
        for (var i = 0; i < 6; i++)
        {
            var a = (f.T * 0.8f) + (i * MathF.Tau / 6);
            var p = f.At(MathF.Cos(a) * 62, -52 + (MathF.Sin(a) * 26) + (MathF.Sin(f.T + i) * 5), 1, 1, a * 1.3f);
            p.V.Poly(new Vector2[] { new(-6, -8), new(6, -7), new(5, 8), new(-7, 7) }, Vg.WithAlpha(page, 0.92f), f.Line, 1);
            for (var j = 0; j < 4; j++)
                p.V.Line(-4, -4.6f + (j * 3), 3, -4.2f + (j * 3), f.C(150, 116, 120), 0.9f);
        }

        // Patitas con garras.
        foreach (var (x, s) in new[] { (-20f, 0f), (20f, 1.4f), (-6f, 2.8f), (8f, 4f) })
        {
            var lift = MathF.Max(0, MathF.Sin((f.T * 5) + s)) * 3;
            f.Limb(x, -20 + (b * 0.4f), x + (x > 0 ? 9 : -9), -13, x + (x > 0 ? 5 : -6), -3 - lift, 5, f.C(96, 56, 84));
            for (var j = -1; j <= 1; j++)
                f.V.Tri(x + (x > 0 ? 5 : -6) + (j * 3) - 1.5f, -3 - lift, x + (x > 0 ? 5 : -6) + (j * 3) + 1.5f, -3 - lift, x + (x > 0 ? 4 : -9) + (j * 3), 1 - lift, page, f.Line, 0.8f);
        }

        // Tapa de abajo, bloque de hojas y lengua de cinta.
        var open = 0.2f + (0.1f * MathF.Sin(f.T * 2.2f)) + (charge * 0.36f);
        var low = f.At(26, -24 + b, 1, 1, 0.04f);
        low.V.Poly(new Vector2[] { new(-72, -4), new(6, -4), new(6, 9), new(-72, 9) }, cover, f.Line, 1.8f);
        low.V.Poly(new Vector2[] { new(-68, -16), new(2, -16), new(2, -3), new(-68, -3) }, page, f.Line, 1.5f);
        for (var i = 0; i < 4; i++)
            low.V.Line(-67, -13.4f + (i * 3), 1, -13.4f + (i * 3), f.C(206, 184, 150), 0.9f);
        foreach (var x in new[] { -72f, -1f })
            Craft.Round(low.V, x, -5, x + 9, 10, 2, gold, f.Line, 1.3f);

        // Tapa de arriba, abierta como una boca.
        var top = f.At(27, -36 + b, 1, 1, open);
        var maw = new Vector2(-30, -2);
        f.V.Fan(new Vector2(-10, -38 + b), new Vector2[] { new(24, -38 + b), new(-40, -40 + b), top.At(-64, -2).V.Origin == default ? maw : ToLocal(f, top, -66, -2), ToLocal(f, top, 0, -2) }, f.C(80, 24, 52));
        for (var i = 0; i < 7; i++)
        {
            var x = -64 + (i * 9.6f);
            low.V.Tri(x, -16, x + 8, -16, x + 4, -27 - (i == 0 ? 4 : 0), page, f.Line, 1.1f);
        }

        // La lengua: el marcapáginas.
        var wag = MathF.Sin(f.T * 3) * 6;
        f.V.Curve(8, -39 + b, -28, -46 + b, -47, -36 + b + wag, f.Line, 12);
        f.V.Curve(8, -39 + b, -28, -46 + b, -47, -36 + b + wag, f.C(230, 74, 100), 9);
        f.V.Curve(6, -40 + b, -26, -47 + b, -44, -38 + b + wag, f.C(255, 150, 160), 2);
        f.V.Poly(new Vector2[] { new(-44, -41 + b + wag), new(-60, -38 + b + wag), new(-53, -34 + b + wag), new(-59, -28 + b + wag), new(-44, -31 + b + wag) }, f.C(230, 74, 100), f.Line, 1.3f);

        top.V.Poly(new Vector2[] { new(-68, -14), new(2, -14), new(2, -1), new(-68, -1) }, page, f.Line, 1.5f);
        for (var i = 0; i < 4; i++)
            top.V.Line(-67, -11.6f + (i * 3), 1, -11.6f + (i * 3), f.C(206, 184, 150), 0.9f);
        for (var i = 0; i < 7; i++)
        {
            var x = -66 + (i * 9.6f);
            top.V.Tri(x, -1.4f, x + 8, -1.4f, x + 4, 9 + (i == 0 ? 4 : 0), page, f.Line, 1.1f);
        }

        top.V.Poly(new Vector2[] { new(-73, -42), new(7, -42), new(8, -13), new(-74, -13) }, cover, f.Line, 1.9f);
        top.V.Poly(new Vector2[] { new(-70, -39), new(4, -39), new(4, -33), new(-70, -33) }, Vg.Lighten(cover, 0.16f));
        top.V.Outline(new Vector2[] { new(-67, -37), new(1, -37), new(2, -18), new(-68, -18) }, gold, 1.5f);
        foreach (var (x, y) in new[] { (-74f, -43f), (-1f, -43f), (-75f, -21f), (0f, -21f) })
            Craft.Round(top.V, x, y, x + 9, y + 9, 2, gold, f.Line, 1.3f);

        // Ojos en la tapa y cejas de herraje.
        top.Eye(-51, -28, 9, f.C(255, 190, 60), 1.1f);
        top.Eye(-27, -28, 9, f.C(255, 190, 60), 1.1f, false);
        top.V.Circle(-9, -28, 6.4f, f.C(120, 214, 220), f.Line, 1.4f);
        top.V.Circle(-11, -30.4f, 2, f.C(255, 255, 255));

        // Cuernecillos.
        top.Spike(-64, -42, -54, -42, -68, -58, gold);
        top.Spike(-20, -42, -10, -42, -8, -58, gold);
        // Lomo.
        f.V.Curve(28, -18 + b, 40, -34 + b, ToLocal(f, top, 5, -30).X, ToLocal(f, top, 5, -30).Y, f.Line, 12);
        f.V.Curve(28, -18 + b, 40, -34 + b, ToLocal(f, top, 5, -30).X, ToLocal(f, top, 5, -30).Y, Vg.Darken(cover, 0.16f), 9);
    }

    /// <summary>Un punto del pincel <paramref name="g"/> en las medidas de <paramref name="f"/> (sin girar f).</summary>
    private static Vector2 ToLocal(Foe f, Foe g, float x, float y)
    {
        var p = g.V.P(x, y);
        var (o, ex, ey) = (f.V.P(0, 0), f.V.P(1, 0), f.V.P(0, 1));
        var (a, b, d) = (ex - o, ey - o, p - o);
        var det = (a.X * b.Y) - (a.Y * b.X);
        return MathF.Abs(det) < 1e-6f ? Vector2.Zero : new Vector2(((d.X * b.Y) - (d.Y * b.X)) / det, ((a.X * d.Y) - (a.Y * d.X)) / det);
    }

    // ---------------- 30: el gran reloj ----------------

    private static void Clock(Foe f, float charge)
    {
        var wood = f.C(156, 96, 66);
        var brass = f.C(238, 186, 92);
        var steel = f.C(170, 178, 196);
        var hop = MathF.Abs(MathF.Sin(f.T * 2.6f));
        var b = -hop * 3;
        f.Shadow(38 - (hop * 3));

        // Muelles de las patas.
        foreach (var x in new[] { -16f, 16f })
        {
            for (var i = 0; i < 4; i++)
                f.V.Ellipse(x, -7 - (i * (3.6f + hop)), 6.4f, 2.4f, 0, f.Line, 3.4f);
            for (var i = 0; i < 4; i++)
                f.V.Ellipse(x, -7 - (i * (3.6f + hop)), 6.4f, 2.4f, 0, steel, 1.9f);
            f.Blob(Vg.Darken(wood, 0.1f), x - 12, 0, x - 11, -6, x, -8, x + 9, -6, x + 10, 0);
        }

        // Llave de cuerda, detrás.
        var key = f.At(31, -52 + b, 1, MathF.Cos(f.T * (2 + (charge * 8))) * 0.9f);
        key.V.Line(-4, 0, 9, 0, f.Line, 6);
        key.V.Line(-4, 0, 9, 0, brass, 3.6f);
        key.V.Circle(14, -7, 6, brass, f.Line, 1.5f);
        key.V.Circle(14, 7, 6, brass, f.Line, 1.5f);
        key.V.Circle(14, -7, 2.4f, f.C(80, 50, 50));
        key.V.Circle(14, 7, 2.4f, f.C(80, 50, 50));

        // Brazo de atrás.
        Arm(f, 26, -48 + b, 47, -44 + b, 48, -24 + b - (charge * 30), steel, brass);

        // Caja y péndulo.
        Craft.Wood(f.V, -27, -66 + b, 27, -20 + b, wood, 3, true, 1.8f);
        Craft.Block(f.V, -31, -24 + b, 31, -17 + b, 2, Vg.Darken(wood, 0.08f), 1.7f);
        Craft.Round(f.V, -17, -62 + b, 17, -27 + b, 4, f.C(58, 34, 44), f.Line, 1.6f);
        var pen = f.At(0, -66 + b, 1, 1, MathF.Sin(f.T * 4) * 0.34f);
        pen.V.Line(0, 0, 0, 27, brass, 2.4f);
        pen.V.Circle(0, 28, 7, brass, f.Line, 1.5f);
        pen.V.Circle(-2, 26, 2.4f, f.C(255, 246, 206));
        // Boca con dientes de engranaje, en la caja.
        for (var i = 0; i < 5; i++)
        {
            f.V.Tri(-17 + (i * 6.8f), -62 + b, -10.2f + (i * 6.8f), -62 + b, -13.6f + (i * 6.8f), -53 + b - (charge * 3), f.C(255, 250, 236), f.Line, 1);
            f.V.Tri(-17 + (i * 6.8f), -27 + b, -10.2f + (i * 6.8f), -27 + b, -13.6f + (i * 6.8f), -35 + b + (charge * 3), f.C(255, 250, 236), f.Line, 1);
        }

        // Esfera: la cara.
        var head = f.At(0, -88 + b, 1, 1, MathF.Sin(f.T * 2.6f) * 0.05f);
        head.V.Poly(new Vector2[] { new(-30, 6), new(-26, 22), new(26, 22), new(30, 6) }, wood, f.Line, 1.8f);
        foreach (var s in new[] { -1, 1 })
        {
            head.Ball(s * 20, -25, 8.4f, 7.4f, brass);
            head.V.Line(s * 20, -32, s * 22, -37, f.Line, 2.4f);
        }

        head.V.Line(0, -27, 0, -37, f.Line, 3);
        head.V.Circle(0, -38, 3.6f, f.C(230, 92, 80), f.Line, 1.3f);
        head.Ball(0, 0, 29, 28, Vg.Darken(brass, 0.05f), 1.9f);
        head.V.Circle(0, 0, 23.4f, f.C(255, 248, 226), f.Line, 1.5f);
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
            head.V.Line(s * 21, c * 21, s * (i % 3 == 0 ? 16.6f : 18.6f), c * (i % 3 == 0 ? 16.6f : 18.6f), f.C(120, 80, 70), i % 3 == 0 ? 2.4f : 1.3f);
        }

        head.Eyes(-10, 7, -5, 5.6f, f.C(230, 80, 66), 1.2f);
        // Las agujas hacen de bigote.
        var spin = charge * 9 * f.T;
        foreach (var (len, a, w) in new[] { (17f, 2.5f + (MathF.Sin(f.T * 2) * 0.1f) + spin, 3f), (17f, 0.6f - (MathF.Sin(f.T * 2) * 0.1f) + spin, 3f) })
        {
            var (s, c) = MathF.SinCos(a);
            head.V.Line(-1, 7, -1 + (c * len), 7 + (s * len * 0.5f), f.Line, w);
            head.V.Tri(-1 + (c * len) - (s * 2.4f), 7 + (s * len * 0.5f) + (c * 2.4f), -1 + (c * len) + (s * 2.4f), 7 + (s * len * 0.5f) - (c * 2.4f), -1 + (c * (len + 6)), 7 + (s * (len + 6) * 0.5f), f.Line);
        }

        head.V.Circle(-1, 7, 3, f.C(230, 92, 80), f.Line, 1.2f);
        head.V.Arc(-1, 12, 6, 4, 0.2f, 2.9f, f.Line, 1.5f);
        head.V.Arc(0, 0, 25.6f, 24.6f, 3.4f, 4.7f, f.C(255, 252, 230, 200), 2.2f);

        // Brazo de delante, con su martillo.
        Arm(f, -26, -50 + b, -48, -50 + b - (charge * 24), -50, -28 + b - (charge * 58), steel, brass);
        var ham = f.At(-52, -28 + b - (charge * 58), 1, 1, -0.2f + (charge * 0.9f));
        ham.V.Line(0, 10, 0, -22, f.Line, 5);
        ham.V.Line(0, 10, 0, -22, f.C(190, 136, 90), 2.8f);
        Craft.Block(ham.V, -14, -34, 12, -20, 3, brass, 1.7f);
        ham.V.Rect(-18, -32, -13, -22, steel, f.Line, 1.4f);
    }

    private static void Arm(Foe f, float x0, float y0, float x1, float y1, float x2, float y2, uint steel, uint brass)
    {
        f.Limb(x0, y0, (x0 + x1) / 2, (y0 + y1) / 2, x1, y1, 5.4f, steel);
        f.Limb(x1, y1, (x2 + x1) / 2, (y2 + y1) / 2, x2, y2, 5.4f, steel);
        f.Ball(x1, y1, 5.6f, 5.6f, brass, 1.3f);
        f.Ball(x0, y0, 6.4f, 6.4f, brass, 1.3f);
        f.Ball(x2, y2, 6.4f, 6, brass, 1.4f);
    }

    // ---------------- 40: la reina carnívora ----------------

    private static void Bloom(Foe f, float charge)
    {
        var green = f.C(104, 170, 90);
        var petal = f.C(236, 86, 128);
        var sway = MathF.Sin(f.T * 1.5f) * 4;
        f.Shadow(48);

        // Raíces y hojas de abajo.
        for (var i = -3; i <= 3; i++)
            f.Limb(i * 6, -10, i * 14, -10 - (MathF.Abs(i) * 2), (i * 17) + (MathF.Sin(f.T * 2 + i) * 2), -1, 6 - MathF.Abs(i), Vg.Darken(green, 0.24f));
        foreach (var s in new[] { 1, -1 })
        {
            var l = f.At(s * 16, -14, s, 1, 0.1f + (MathF.Sin(f.T * 1.5f + s) * 0.05f));
            l.V.Fan(new Vector2(24, -8), new Vector2[] { new(-2, 2), new(10, -14), new(28, -20), new(46, -12), new(38, -2), new(20, 5) }, green, f.Line, 1.5f);
            l.V.Curve(0, 0, 20, -8, 43, -12, Vg.Lighten(green, 0.35f), 1.7f);
            for (var i = 0; i < 3; i++)
                l.V.Line(12 + (i * 9), -5 - (i * 2), 16 + (i * 9), -13 - (i * 1.4f), Vg.Lighten(green, 0.3f), 1.1f);
        }

        // Bulbo con lunares.
        f.Blob(f.C(150, 96, 160), -21, -4, -27, -20, -17, -35, 0, -39, 17, -35, 27, -20, 21, -4, 0, 0);
        foreach (var (x, y, r) in new[] { (-14f, -18f, 3.6f), (-4f, -28f, 3f), (9f, -15f, 4f), (16f, -26f, 2.8f), (-3f, -9f, 2.6f) })
            f.V.Ellipse(x, y, r, r * 0.9f, f.C(240, 200, 236));

        // Tallo con espinas.
        f.Limb(0, -34, 14 + sway, -46, sway * 0.7f, -62, 11, green);
        f.Spike(8, -42, 9, -48, 18, -48, f.C(240, 230, 180));
        f.Spike(1, -54, 1, -60, -8, -60, f.C(240, 230, 180));

        // Brazos de zarza con mano de hoja.
        foreach (var s in new[] { 1, -1 })
        {
            var up = charge * (s < 0 ? 40 : 26);
            var (hx, hy) = (s * (48 + (MathF.Sin(f.T * 2) * 2)), -46 - up + (MathF.Sin((f.T * 2) + s) * 4));
            f.Limb(s * 4, -44, s * 30, -34 - (up * 0.3f), hx, hy, 6, Vg.Darken(green, s > 0 ? 0.16f : 0));
            for (var i = -1; i <= 1; i++)
            {
                var fin = f.At(hx, hy, 1, 1, (s * (1.5f + (i * 0.55f))) + (MathF.Sin((f.T * 3) + i) * 0.08f));
                fin.V.Fan(new Vector2(0, -9), new Vector2[] { new(-1.6f, 0), new(-5, -9), new(0, -21), new(5, -9), new(1.6f, 0) }, Vg.Lighten(green, 0.1f), f.Line, 1.2f);
                fin.V.Line(0, 0, 0, -17, Vg.Lighten(green, 0.4f), 1);
            }
        }

        // Pétalos, en dos coronas.
        var h = f.At(sway * 0.8f, -78 + (MathF.Sin(f.T * 3) * 1), 1, 1, MathF.Sin(f.T * 1.5f) * 0.06f);
        for (var ring = 0; ring < 2; ring++)
        {
            for (var i = 0; i < 9; i++)
            {
                var a = (i * MathF.Tau / 9) + (ring * 0.35f);
                var p = h.At(0, 0, 1, 1, a);
                var len = (ring == 0 ? 43 : 34) + (MathF.Sin((f.T * 2) + i) * 1.4f) + (charge * 4);
                var col = ring == 0 ? Vg.Darken(petal, 0.18f) : petal;
                p.V.Fan(new Vector2(0, -len * 0.6f), new Vector2[] { new(-5, -8), new(-11, -len * 0.6f), new(-6, -len * 0.92f), new(0, -len), new(6, -len * 0.92f), new(11, -len * 0.6f), new(5, -8) }, col, f.Line, 1.4f);
                p.V.Line(0, -16, 0, -len * 0.84f, Vg.Lighten(col, 0.4f), 1.6f);
                p.V.Circle(-4, -len * 0.7f, 1.6f, f.C(255, 220, 160, 210));
                p.V.Circle(4, -len * 0.62f, 1.3f, f.C(255, 220, 160, 210));
            }
        }

        // Cara, con una boca enorme.
        h.Ball(0, 0, 25, 24, f.C(252, 214, 118), 1.8f);
        var open = 7 + (MathF.Sin(f.T * 2.4f) * 1.6f) + (charge * 5);
        h.V.Fan(new Vector2(-4, 8), new Vector2[] { new(-22, 4), new(-13, 6), new(-3, 7), new(8, 6), new(16, 3), new(13, 8 + (open * 0.6f)), new(4, 10 + open), new(-6, 11 + open), new(-17, 8 + (open * 0.6f)) }, f.C(120, 30, 62), f.Line, 1.6f);
        h.V.Ellipse(-4, 7 + open, 9, 3.6f, f.C(250, 130, 146));
        foreach (var (x, y) in new[] { (-18f, 5f), (-11f, 6.4f), (-3f, 7f), (5f, 6.4f), (11f, 5f) })
            h.Tooth(x, y, 2.2f);
        h.Eyes(-13, 7, -7, 6.4f, f.C(150, 80, 200), 1.1f);
        foreach (var x in new[] { -19f, 13f })
        {
            h.V.Line(x, -13, x - 3, -17, f.Line, 1.4f);
            h.V.Line(x + 4, -15, x + 3, -19, f.Line, 1.4f);
        }

        h.Cheeks(-20, 14, 1, 4);
        // Corona de espinas de oro.
        h.V.Fan(new Vector2(0, -25), new Vector2[] { new(-15, -20), new(-19, -36), new(-9, -28), new(-7, -42), new(0, -30), new(7, -42), new(9, -28), new(19, -36), new(15, -20), new(0, -23) }, f.C(248, 206, 96), f.Line, 1.6f);
        foreach (var (x, y, c) in new[] { (0f, -27f, f.C(90, 200, 150)), (-9f, -24.6f, f.C(255, 130, 160)), (9f, -24.6f, f.C(255, 130, 160)) })
            h.V.Circle(x, y, 2.6f, c, f.Line, 0.9f);
        f.Sparks(0, -50, 90, 50, 8, f.C(255, 236, 140), 1.8f);
    }

    // ---------------- 50: la serpiente de la cisterna ----------------

    private static void Tide(Foe f, float charge)
    {
        var skin = f.C(66, 150, 190);
        var belly = f.C(226, 244, 226);
        var fin = f.C(120, 108, 214);
        var s = MathF.Sin(f.T * 1.6f);

        // Charco con ondas.
        f.V.Ellipse(4, -1, 60, 9, f.C(70, 150, 190, 200), f.C(200, 240, 246), 1.6f);
        for (var i = 0; i < 2; i++)
        {
            var k = ((f.T * 0.5f) + (i * 0.5f)) % 1;
            f.V.Ellipse(4, -1, 24 + (k * 36), 4 + (k * 5), 0, f.C(226, 250, 252, (int)(170 * (1 - k))), 1.4f);
        }

        // Lomos que asoman por detrás y cola.
        f.V.Fan(new Vector2(42, -8), new Vector2[] { new(26, 0), new(28, -14), new(38, -23), new(50, -21), new(58, -10), new(59, 0) }, Vg.Darken(skin, 0.1f), f.Line, 1.6f);
        for (var i = 0; i < 4; i++)
            f.Spike(31 + (i * 7), -17 - (MathF.Sin((i + 0.6f) * 0.8f) * 6), 37 + (i * 6), -18 - (MathF.Sin((i + 0.6f) * 0.8f) * 6), 38 + (i * 7), -31 - (MathF.Sin((i + 0.6f) * 0.8f) * 5), fin);
        var tail = f.At(66, -2, 1, 1, 0.3f + (s * 0.14f));
        tail.Limb(0, 0, 6, -12, 2, -26, 8, Vg.Darken(skin, 0.1f));
        tail.V.Fan(new Vector2(2, -32), new Vector2[] { new(2, -22), new(-14, -34), new(-10, -46), new(1, -38), new(10, -48), new(17, -34) }, fin, f.Line, 1.5f);

        // Cuello en S, con barriga de escamas y cresta.
        Span<Vector2> c = stackalloc Vector2[13];
        for (var i = 0; i < 13; i++)
        {
            var k = i / 12f;
            c[i] = new Vector2(8 + (MathF.Sin((k * 4.6f) + 0.4f) * 21) - (k * 14) + (s * k * 6) + (charge * k * 12), -2 - (k * 78) - (charge * k * 9));
        }

        for (var i = 1; i < 12; i++)
        {
            var d = Vector2.Normalize(c[i + 1] - c[i - 1]);
            var o = new Vector2(-d.Y, d.X);
            var w = 15 - (i * 0.45f);
            if (i % 2 == 1)
                f.V.Tri(c[i].X + (o.X * (w - 2)) - (d.X * 6), c[i].Y + (o.Y * (w - 2)) - (d.Y * 6), c[i].X + (o.X * (w - 2)) + (d.X * 6), c[i].Y + (o.Y * (w - 2)) + (d.Y * 6), c[i].X + (o.X * (w + 12)) + (d.X * 3), c[i].Y + (o.Y * (w + 12)) + (d.Y * 3), fin, f.Line, 1.3f);
        }

        for (var pass = 0; pass < 3; pass++)
        {
            for (var i = 0; i < 12; i++)
            {
                var w = 15 - (i * 0.45f);
                for (var j = 0; j < 3; j++)
                {
                    var p = Vector2.Lerp(c[i], c[i + 1], j / 3f);
                    var d = Vector2.Normalize(c[i + 1] - c[i]);
                    if (pass == 0)
                        f.V.Circle(p.X, p.Y, w + 1.5f, f.Line);
                    else if (pass == 1)
                        f.V.Circle(p.X, p.Y, w, j == 0 ? Vg.Darken(skin, 0.05f) : skin);
                    else if (j == 0)
                        f.V.Ellipse(p.X + (d.Y * w * 0.5f), p.Y - (d.X * w * 0.5f), w * 0.46f, w * 0.44f, belly, f.C(150, 190, 190), 0.9f);
                }
            }
        }

        // El agua tapa el arranque del cuello.
        f.V.Fan(new Vector2(8, 3), new Vector2[] { new(-22, 0), new(-8, -5), new(8, -3), new(24, -6), new(36, 0), new(26, 6), new(8, 8), new(-10, 6) }, f.C(92, 172, 206));
        f.V.Curve(-20, 0, -8, -6, 8, -3, f.C(226, 250, 252, 220), 1.6f);
        f.V.Curve(8, -3, 22, -7, 35, 0, f.C(226, 250, 252, 220), 1.6f);

        // Cabeza con corona de coral y bigotes.
        var h = f.At(c[12].X - 5, c[12].Y - 9, 1, 1, (s * 0.07f) - (charge * 0.2f));
        foreach (var (a, l) in new[] { (0.5f, 26f), (0.95f, 30f), (1.4f, 24f) })
        {
            var e = h.At(12, -2, 1, 1, a);
            e.V.Fan(new Vector2(0, -l * 0.5f), new Vector2[] { new(-6, 0), new(-7, -l * 0.6f), new(0, -l), new(6, -l * 0.6f), new(6, 0) }, fin, f.Line, 1.3f);
            e.V.Line(0, -2, 0, -l * 0.86f, Vg.Lighten(fin, 0.3f), 1.4f);
        }

        var open = 3 + (MathF.Max(0, MathF.Sin(f.T * 1.2f)) * 3) + (charge * 9);
        h.Blob(Vg.Darken(skin, 0.08f), -24, 6 + open, -30, 9 + open, -24, 15 + open, -6, 15 + open, 10, 8, 6, 2);
        h.V.Fan(new Vector2(-14, 6), new Vector2[] { new(-31, 3), new(4, 2), new(4, 8), new(-28, 8 + open) }, f.C(110, 34, 62));
        h.Blob(skin, -36, 2, -34, -8, -20, -15, -4, -20, 14, -16, 20, -3, 14, 8, -4, 8, -22, 6);
        foreach (var x in new[] { -31f, -24f, -17f, -10f })
            h.Tooth(x, 5.4f, 1.9f);
        h.V.Circle(-33, -4, 1.3f, f.Line);
        h.V.Circle(-29, -6, 1.3f, f.Line);
        h.Eye(-9, -8, 6.6f, f.C(255, 214, 80), 1.2f);
        h.Cheeks(2, 2, 2, 3.4f);
        foreach (var j in new[] { 0f, 1f })
            h.V.Curve(-31 + (j * 4), 2, -44 + (j * 6), 12 + (MathF.Sin((f.T * 3) + j) * 4), -36 + (j * 8), 26 + (MathF.Sin((f.T * 3) + j) * 5), Vg.Lighten(fin, 0.24f), 2.2f);
        foreach (var (x, a, l) in new[] { (-6f, -0.3f, 19f), (3f, 0f, 25f), (11f, 0.35f, 18f) })
        {
            var r = h.At(x, -17, 1, 1, a);
            r.Limb(0, 2, 0, -l * 0.5f, 1, -l, 4.4f, f.C(255, 142, 120));
            r.Limb(0, -l * 0.5f, 4, -l * 0.62f, 6, -l * 0.84f, 3, f.C(255, 142, 120));
        }

        h.V.Circle(4, -19, 4, f.C(255, 252, 244), f.Line, 1.2f);
        f.Sparks(0, -6, 110, 70, 8, f.C(206, 242, 252), 2.4f);
    }

    // ---------------- 60: el señor de la fragua ----------------

    private static void Forge(Foe f, float charge)
    {
        var rock = f.C(94, 66, 74);
        var hot = f.C(255, 150, 54);
        var core = f.C(255, 236, 140);
        var b = MathF.Sin(f.T * 1.8f) * 1.8f;
        var k = 0.7f + (0.3f * MathF.Sin(f.T * 3)) + (charge * 0.5f);
        f.Shadow(50);
        TowerScenes.Glow(f.V, 0, -52, 74, Vg.WithAlpha(hot, f.Fade), k * 1.2f);

        // Llamas a la espalda.
        foreach (var (x, y, w, h, s) in new[] { (-20f, -78f, 24f, 40f, 0f), (20f, -78f, 26f, 42f, 2f), (0f, -84f, 32f, 54f, 4f), (36f, -62f, 18f, 30f, 5f) })
            f.Flame(x, y + b, w, h * (1 + (charge * 0.3f)), f.C(236, 84, 40), hot, core, s);

        // Piernas y brazo de atrás.
        f.Blob(Vg.Darken(rock, 0.2f), 6, -26, 25, -28, 32, -12, 32, 0, 6, 0);
        f.Blob(rock, -27, -26, -7, -28, -5, -12, -4, 0, -32, 0, -31, -12);
        f.Limb(32, -66 + b, 53, -56, 50, -34 + b, 15, Vg.Darken(rock, 0.16f));
        f.Ball(51, -28 + b, 12, 11, Vg.Darken(rock, 0.1f));

        // Cuerpo con el pecho al rojo.
        f.Blob(rock, -33, -32 + b, -41, -60 + b, -32, -82 + b, -2, -90 + b, 30, -82 + b, 40, -60 + b, 33, -32 + b, 16, -20 + b, -16, -20 + b);
        f.V.Fan(new Vector2(-2, -50 + b), new Vector2[] { new(-20, -42 + b), new(-24, -60 + b), new(-12, -70 + b), new(0, -66 + b), new(14, -72 + b), new(22, -58 + b), new(17, -40 + b), new(4, -31 + b), new(-10, -32 + b) }, f.C(206, 62, 40), f.Line, 1.6f);
        f.Patch(hot, -16, -44 + b, -19, -58 + b, -8, -65 + b, 2, -61 + b, 13, -66 + b, 17, -56 + b, 12, -42 + b, 1, -36 + b);
        f.Patch(core, -9, -46 + b, -10, -55 + b, 0, -57 + b, 9, -56 + b, 8, -46 + b, 0, -41 + b);
        for (var i = 0; i < 4; i++)
        {
            f.V.Line(-20 + (i * 12), -71 + b + (i % 2 * 3), -17 + (i * 12), -32 + b, f.Line, 4.6f);
            f.V.Line(-20 + (i * 12), -71 + b + (i % 2 * 3), -17 + (i * 12), -32 + b, f.C(120, 116, 132), 2.6f);
        }

        foreach (var (x0, y0, x1, y1, x2, y2) in new[] { (-36f, -52f, -30f, -48f, -32f, -40f), (30f, -74f, 33f, -64f, 29f, -56f), (24f, -34f, 29f, -40f, 35f, -40f), (-28f, -12f, -20f, -16f, -13f, -10f), (12f, -14f, 19f, -9f, 27f, -13f) })
        {
            var c = f.C(255, 170, 70, (int)(255 * MathF.Min(1, k)));
            f.V.Line(x0, y0 + b, x1, y1 + b, c, 2);
            f.V.Line(x1, y1 + b, x2, y2 + b, c, 2);
        }

        // Hombreras de hierro.
        foreach (var s in new[] { 1, -1 })
        {
            f.V.Fan(new Vector2(s * 34, -72 + b), new Vector2[] { new(s * 22, -68 + b), new(s * 23, -83 + b), new(s * 34, -90 + b), new(s * 46, -82 + b), new(s * 50, -66 + b), new(s * 36, -61 + b) }, f.C(124, 122, 142), f.Line, 1.6f);
            f.V.Line(s * 25, -80 + b, s * 35, -87 + b, f.C(222, 224, 238), 1.8f);
            f.Spike((s * 38) - 4, -86 + b, (s * 38) + 5, -82 + b, s * 47, -100 + b, f.C(198, 200, 214));
        }

        // Cabeza: un yunque con barba de fuego.
        var hd = f.At(-13, -92 + b, 1, 1, MathF.Sin(f.T * 1.4f) * 0.04f);
        hd.Blob(rock, -17, 6, -19, -9, -10, -17, 6, -17, 16, -8, 14, 7, 0, 13);
        for (var i = 0; i < 5; i++)
        {
            var o = hd.At(-13 + (i * 6), 8, 1, -0.8f);
            o.Flame(0, 0, 10, 17 - (MathF.Abs(i - 2) * 3), f.C(240, 96, 44), hot, core, i);
        }

        hd.V.Poly(new Vector2[] { new(-30, -25), new(24, -25), new(18, -14), new(-15, -14) }, f.C(120, 122, 144), f.Line, 1.7f);
        hd.V.Line(-27, -23.4f, 21, -23.4f, f.C(224, 228, 242), 2);
        hd.V.Rect(-13, -15, 14, -10, f.C(98, 98, 120), f.Line, 1.4f);
        hd.Glow(-9, -3, 3.8f, core);
        hd.Glow(5, -3, 3.8f, core);
        hd.V.Line(-15, -9, -4, -5.4f, f.Line, 2.8f);
        hd.V.Line(11, -9, 1, -5.4f, f.Line, 2.8f);
        hd.V.Poly(new Vector2[] { new(-9, 5), new(-2, 3), new(5, 5), new(3, 9), new(-7, 9) }, core, f.Line, 1.2f);

        // Brazo de delante con el martillo al rojo.
        var up = charge * 60;
        f.Limb(-34, -66 + b, -54, -62 - (up * 0.4f), -50, -36 + b - up, 16, rock);
        var ham = f.At(-52, -34 + b - up, 1, 1, -0.5f + (charge * 1.0f));
        ham.V.Line(0, 15, 0, -30, f.Line, 7);
        ham.V.Line(0, 15, 0, -30, f.C(160, 104, 76), 4.4f);
        Craft.Block(ham.V, -20, -48, 18, -27, 4, f.C(126, 126, 148), 1.8f);
        ham.V.Rect(-25, -46, -18, -29, Vg.Mix(f.C(255, 150, 60), f.C(255, 244, 180), charge), f.Line, 1.5f);
        ham.V.Line(-14, -43, 13, -43, f.C(226, 228, 242), 2);
        f.Ball(-51, -33 + b - up, 11, 10.4f, rock);
        f.Sparks(0, -60, 100, 60, 12, f.C(255, 200, 100), 1.9f);
    }

    // ---------------- 70: el oso de la ventisca ----------------

    private static void Ice(Foe f, float charge)
    {
        var fur = f.C(222, 236, 250);
        var ice = f.C(140, 206, 246);
        var b = MathF.Sin(f.T * 1.7f) * 1.5f;
        f.Shadow(50);

        // Cristales de la espalda.
        foreach (var (x, y, l, w, a) in new[] { (30f, -66f, 42f, 9f, 0.75f), (20f, -76f, 48f, 10f, 0.4f), (38f, -52f, 32f, 8f, 1.1f), (6f, -80f, 36f, 9f, 0.1f) })
        {
            var c = f.At(x, y + b, 1, 1, a);
            c.V.Poly(new Vector2[] { new(-w, 6), new(-w * 0.8f, -l * 0.62f), new(0, -l), new(w * 0.8f, -l * 0.58f), new(w, 6) }, ice, f.Line, 1.6f);
            c.V.Poly(new Vector2[] { new(-w + 1.6f, 5), new(-w * 0.7f, -l * 0.6f), new(0, -l + 3), new(-0.5f, 5) }, f.C(212, 242, 255));
        }

        // Piernas y cola.
        f.Ball(39, -22, 8, 7.6f, fur);
        f.Blob(Vg.Darken(fur, 0.12f), 6, -24, 26, -28, 35, -14, 33, 0, 4, 0);
        f.Blob(fur, -30, -24, -8, -28, -3, -12, -6, 0, -36, 0, -36, -10);
        for (var i = 0; i < 3; i++)
            f.Spike(-35 + (i * 7), -4, -30 + (i * 7), -4, -36 + (i * 7), 1.6f, f.C(120, 160, 210), 1);

        // Brazo de atrás y cuerpo.
        f.Limb(28, -60 + b, 50, -54, 48, -34 + b - (charge * 44), 16, Vg.Darken(fur, 0.14f));
        f.Blob(fur, -33, -24 + b, -40, -50 + b, -30, -76 + b, -4, -84 + b, 24, -78 + b, 38, -54 + b, 34, -26 + b, 14, -14 + b, -14, -14 + b);
        f.Patch(f.C(246, 250, 255), -24, -28 + b, -28, -48 + b, -18, -60 + b, -2, -60 + b, 8, -46 + b, 6, -26 + b, -8, -18 + b);
        foreach (var (x, y) in new[] { (-14f, -30f), (-6f, -38f), (-18f, -42f) })
            f.V.Curve(x, y + b, x + 2, y + 5 + b, x + 6, y + 4 + b, f.C(170, 196, 226), 1.5f);

        // Cabeza con corona de carámbanos.
        var h = f.At(-14, -84 + b, 1, 1, (MathF.Sin(f.T * 1.4f) * 0.04f) + (charge * 0.1f));
        foreach (var x in new[] { -17f, 17f })
        {
            h.Ball(x, -15, 7.6f, 7.4f, fur);
            h.V.Ellipse(x, -14, 4, 4, f.C(176, 200, 236));
        }

        h.Tufts(0, 0, 21, 18, 0.1f, 1.2f, 4, 7, fur);
        h.Tufts(0, 0, 21, 18, 2, 3.1f, 4, 7, fur);
        h.Ball(0, 0, 23.4f, 20, fur, 1.7f);
        h.Ball(-9, 7, 12.6f, 9.4f, f.C(248, 252, 255), 1.3f);
        h.V.Ellipse(-14, 2.6f, 5, 3.6f, f.C(62, 70, 110), f.Line, 1);
        h.V.Circle(-15.6f, 1.6f, 1.2f, f.C(255, 255, 255));
        var open = 3 + (charge * 6) + (MathF.Max(0, MathF.Sin(f.T * 1.3f)) * 2);
        h.V.Fan(new Vector2(-10, 11), new Vector2[] { new(-19, 8.4f), new(-10, 9.6f), new(0, 8.4f), new(-3, 10 + open), new(-10, 11 + open), new(-17, 10 + open) }, f.C(110, 40, 72), f.Line, 1.3f);
        h.Tooth(-16, 9, 1.9f);
        h.Tooth(-4, 9, 1.9f);
        h.Eyes(-13, 6, -6, 4.8f, f.C(70, 160, 240), 1.3f);
        h.Cheeks(-19, 13, 3, 3.4f);
        h.V.Fan(new Vector2(0, -19), new Vector2[] { new(-16, -14), new(-21, -31), new(-11, -22), new(-8, -40), new(0, -24), new(8, -40), new(11, -22), new(21, -31), new(16, -14), new(0, -18) }, ice, f.Line, 1.6f);
        h.V.Line(-8, -36, -4, -22, f.C(240, 252, 255), 1.7f);
        h.V.Line(8, -36, 6, -22, f.C(240, 252, 255), 1.7f);
        h.V.Poly(new Vector2[] { new(0, -28), new(4.4f, -22.4f), new(0, -16.6f), new(-4.4f, -22.4f) }, f.C(120, 120, 240), f.Line, 1.2f);

        // Garra de delante, con guante de hielo.
        var up = charge * 56;
        f.Limb(-32, -62 + b, -54, -58 - (up * 0.4f), -52, -36 + b - up, 17, fur);
        f.Blob(ice, -41, -32 + b - up, -44, -45 + b - up, -56, -46 + b - up, -66, -36 + b - up, -64, -24 + b - up, -52, -20 + b - up);
        for (var i = 0; i < 3; i++)
            f.Spike(-66 + (i * 7), -30 + b - up + (i * 3), -61 + (i * 7), -25 + b - up + (i * 2), -72 + (i * 9), -13 + b - up + (i * 2), f.C(240, 250, 255));

        // Vaho y nieve.
        for (var i = 0; i < 3; i++)
        {
            var k = ((f.T * 0.6f) + (i / 3f)) % 1;
            f.V.Circle(-34 - (k * 20), -74 + b - (k * 6), 2.4f + (k * 6), f.C(240, 250, 255, (int)(130 * (1 - k))));
        }

        f.Sparks(0, 0, 120, 100, 10, f.C(255, 255, 255), 1.9f);
    }

    // ---------------- 80: el conde murciélago ----------------

    private static void Count(Foe f, float charge)
    {
        var fur = f.C(112, 88, 142);
        var cape = f.C(56, 40, 78);
        var red = f.C(196, 48, 84);
        var b = MathF.Sin(f.T * 1.8f) * 3;
        f.Shadow(40);

        // Alas de murciélago, que abre al cargar.
        var flap = MathF.Sin(f.T * 3) * 0.08f;
        foreach (var s in new[] { 1, -1 })
        {
            var w = f.At(s * 14, -64 + b, s * (0.86f + (charge * 0.24f)), 1, -0.1f - (charge * 0.22f) + flap);
            w.V.Fan(new Vector2(26, -8), new Vector2[] { new(-2, 6), new(6, -16), new(22, -36), new(40, -40), new(58, -26), new(52, -13), new(56, 4), new(42, -2), new(36, 14), new(24, 3), new(12, 18) }, f.C(92, 60, 116), f.Line, 1.7f);
            foreach (var (x, y) in new[] { (56f, 2f), (36f, 11f), (13f, 15f) })
                w.V.Curve(22, -34, 30, -14, x, y, f.C(140, 98, 160), 1.8f);
            w.V.Line(0, 2, 22, -35, f.C(140, 98, 160), 3);
            w.Spike(20, -36, 26, -37, 20, -48, f.C(240, 230, 210));
        }

        // Capa con forro rojo.
        f.V.Fan(new Vector2(0, -34 + b), new Vector2[] { new(-22, -66 + b), new(22, -66 + b), new(36, -32 + b), new(40, -2), new(26, -8), new(14, -1), new(0, -8), new(-14, -1), new(-26, -8), new(-38, -2), new(-34, -32 + b) }, cape, f.Line, 1.8f);
        f.V.Fan(new Vector2(-2, -34 + b), new Vector2[] { new(-13, -62 + b), new(11, -62 + b), new(18, -30 + b), new(20, -8), new(-2, -5), new(-24, -8), new(-21, -30 + b) }, red);
        // Piernas, chaleco y camisa.
        foreach (var x in new[] { -9f, 6f })
        {
            f.Limb(x, -20 + (b * 0.5f), x, -10, x - 1, -4, 7, f.C(70, 58, 96));
            f.Blob(f.C(40, 32, 54), x - 10, 0, x - 9, -5, x - 1, -7, x + 5, -4, x + 5, 0);
        }

        f.Blob(f.C(240, 234, 244), -18, -24 + b, -20, -46 + b, -14, -63 + b, 0, -67 + b, 13, -63 + b, 18, -46 + b, 15, -24 + b, -2, -17 + b);
        f.Patch(f.C(86, 62, 118), -18, -26 + b, -19, -46 + b, -12, -60 + b, -6, -40 + b, -5, -20 + b);
        f.Patch(f.C(86, 62, 118), 15, -26 + b, 17, -46 + b, 10, -60 + b, 3, -40 + b, 2, -20 + b);
        for (var i = 0; i < 3; i++)
            f.V.Circle(-1.6f, -45 + b + (i * 8), 1.7f, f.C(246, 200, 100), f.Line, 0.8f);
        // Lazo con un rubí.
        f.V.Poly(new Vector2[] { new(-2, -61 + b), new(-15, -68 + b), new(-15, -54 + b) }, red, f.Line, 1.4f);
        f.V.Poly(new Vector2[] { new(-2, -61 + b), new(11, -68 + b), new(11, -54 + b) }, red, f.Line, 1.4f);
        f.V.Circle(-2, -61 + b, 4, f.C(255, 112, 130), f.Line, 1.3f);
        f.V.Circle(-3.2f, -62.4f + b, 1.2f, f.C(255, 255, 255));

        // Cabeza: orejones, monóculo y sonrisa con colmillos.
        var h = f.At(-3, -83 + b, 1, 1, MathF.Sin(f.T * 1.3f) * 0.05f);
        foreach (var s in new[] { -1, 1 })
        {
            h.V.Poly(new Vector2[] { new(s * 9, -11), new(s * 32, -31), new(s * 30, -8), new(s * 20, 4) }, fur, f.Line, 1.7f);
            h.V.Poly(new Vector2[] { new(s * 14, -10), new(s * 28, -24), new(s * 26, -9), new(s * 20, -1) }, f.C(226, 150, 176));
        }

        h.Ball(0, 0, 21.4f, 18.6f, fur, 1.7f);
        h.Patch(f.C(150, 124, 178), -17, 3, -12, -3, -3, 2, 6, -3, 13, 3, 9, 13, -3, 16, -13, 13);
        h.V.Ellipse(-4, 2.6f, 3.6f, 2.6f, f.C(70, 40, 74), f.Line, 0.9f);
        h.Eyes(-12, 5, -4, 5, f.C(230, 50, 80), 1);
        h.V.Circle(5, -4, 7.2f, f.C(220, 240, 255, 50), f.C(246, 200, 100), 1.9f);
        h.V.Curve(11, 0, 17, 12, 12, 22, f.C(246, 200, 100), 1.2f);
        h.V.Fan(new Vector2(-4, 9), new Vector2[] { new(-14, 6), new(-4, 8.4f), new(6, 6), new(2, 11 + (charge * 3)), new(-4, 12.6f + (charge * 3)), new(-10, 11 + (charge * 3)) }, f.C(96, 26, 52), f.Line, 1.2f);
        h.Tooth(-10, 7.6f, 1.8f);
        h.Tooth(2, 7.6f, 1.8f);

        // Chistera.
        var hat = h.At(2, -16, 1, 1, 0.12f);
        hat.V.Ellipse(0, 0, 20, 4.6f, cape, f.Line, 1.6f);
        hat.V.Poly(new Vector2[] { new(-12, -1), new(-13.6f, -27), new(13.6f, -27), new(12, -1) }, cape, f.Line, 1.6f);
        hat.V.Poly(new Vector2[] { new(-12.4f, -9), new(12.4f, -9), new(12, -2), new(-12, -2) }, red);
        hat.V.Ellipse(0, -27, 13.6f, 3.4f, f.C(84, 64, 110), f.Line, 1.4f);
        hat.V.Line(-9, -23, -8, -11, f.C(130, 106, 160), 2);

        // Bastón con luna.
        var up = charge * 34;
        var cane = f.At(-34, -36 + b - up, 1, 1, -0.12f + (charge * 0.5f));
        cane.V.Line(0, -22, 0, 34, f.Line, 5);
        cane.V.Line(0, -22, 0, 34, f.C(120, 84, 92), 2.8f);
        cane.V.Circle(0, -28, 8, f.C(248, 220, 130), f.Line, 1.5f);
        cane.V.Circle(3, -30, 6, f.C(150, 60, 110));
        f.Limb(-15, -54 + b, -27, -52, -33, -36 + b - up, 7.4f, f.C(70, 52, 98));
        f.Ball(-34, -35 + b - up, 5.2f, 5, f.C(250, 246, 250), 1.3f);

        // Murcielaguitos que dan vueltas.
        for (var i = 0; i < 3; i++)
        {
            var a = (f.T * 1.3f) + (i * MathF.Tau / 3);
            var m = f.At(MathF.Cos(a) * 58, -72 + (MathF.Sin(a * 1.4f) * 26), 1, 1);
            var g = MathF.Sin((f.T * 14) + i) * 4;
            foreach (var s in new[] { -1, 1 })
                m.V.Poly(new Vector2[] { new(0, 0), new(s * 5, -4 - g), new(s * 11, -1 - g), new(s * 6, 2) }, cape, f.Line, 0.9f);
            m.V.Circle(0, 0, 3, fur, f.Line, 1);
        }
    }

    // ---------------- 90: el rey de la tormenta ----------------

    private static void Storm(Foe f, float charge)
    {
        var plume = f.C(78, 116, 206);
        var light = f.C(160, 204, 250);
        var gold = f.C(250, 206, 92);
        var flap = MathF.Sin(f.T * 3.2f);
        var b = (flap * 4) - 14 - (charge * 8);

        // Nube de tormenta a sus pies.
        ReadOnlySpan<Vector3> puffs = [new(-34, -4, 13), new(-16, -9, 17), new(6, -10, 19), new(28, -7, 15), new(42, -2, 11), new(0, -2, 15)];
        Craft.Cloud(f.V, puffs, f.C(168, 176, 214), f.C(118, 124, 176), Vg.WithAlpha(f.C(80, 84, 130), f.Fade));
        for (var i = 0; i < 2; i++)
        {
            if (((f.T * 1.4f) + (i * 0.5f)) % 1 < 0.3f)
            {
                var x = -20 + (i * 42);
                f.V.Outline(new Vector2[] { new(x, 2), new(x - 5, 9), new(x + 1, 9), new(x - 4, 18) }, gold, 2.4f, false);
            }
        }

        // Cola.
        for (var i = 0; i < 4; i++)
        {
            var q = f.At(24, -36 + b, 1, 1, 1.35f + (i * 0.2f) + (flap * 0.05f));
            q.V.Fan(new Vector2(0, -24), new Vector2[] { new(-4, 0), new(-6, -26), new(0, -46 + (i * 3)), new(6, -26), new(4, 0) }, i % 2 == 0 ? plume : light, f.Line, 1.4f);
            q.V.Line(0, -4, 0, -38 + (i * 3), Vg.Darken(plume, 0.3f), 1.2f);
        }

        // Alas enormes, pluma a pluma.
        foreach (var s in new[] { 1, -1 })
        {
            var w = f.At(s * 12, -58 + b, s, 1, (-0.12f - (charge * 0.3f)) - (flap * 0.2f));
            for (var i = 6; i >= 0; i--)
            {
                var p = w.At(8 + (i * 6.4f), -8 - (i * 3.4f), 1, 1, 2.5f - (i * 0.27f));
                var l = 36 - (MathF.Abs(i - 3) * 2.6f);
                p.V.Fan(new Vector2(0, -l * 0.5f), new Vector2[] { new(-4, 0), new(-6, -l * 0.6f), new(0, -l), new(6, -l * 0.6f), new(4, 0) }, i % 2 == 0 ? plume : Vg.Darken(plume, 0.14f), f.Line, 1.3f);
                p.V.Line(0, -3, 0, -l * 0.8f, light, 1.2f);
            }

            w.V.Fan(new Vector2(20, -12), new Vector2[] { new(-6, 10), new(-4, -12), new(12, -26), new(34, -36), new(53, -36), new(52, -25), new(34, -14), new(16, 4) }, light, f.Line, 1.6f);
            for (var i = 0; i < 4; i++)
                w.V.Arc(8 + (i * 10), -8 - (i * 5.6f), 5, 5, 0.2f, 2.8f, Vg.Darken(plume, 0.1f), 1.4f);
            w.Spike(47, -36, 54, -33, 60, -44, gold);
        }

        // Garras.
        foreach (var x in new[] { -8f, 10f })
        {
            f.Limb(x, -28 + b, x, -20 + b, x - 1, -14 + b, 5.4f, gold);
            for (var i = -1; i <= 1; i++)
                f.V.Tri(x - 1 + (i * 4) - 2, -14 + b, x - 1 + (i * 4) + 2, -14 + b, x - 4 + (i * 6), -4 + b, f.C(70, 60, 86), f.Line, 0.9f);
        }

        // Cuerpo.
        f.Blob(plume, -20, -34 + b, -24, -54 + b, -14, -72 + b, 4, -74 + b, 19, -58 + b, 24, -36 + b, 8, -23 + b, -10, -24 + b);
        f.Patch(f.C(240, 246, 255), -18, -36 + b, -21, -52 + b, -12, -66 + b, -2, -62 + b, 4, -44 + b, 0, -28 + b, -10, -27 + b);
        foreach (var (x, y) in new[] { (-14f, -52f), (-6f, -54f), (-12f, -43f), (-4f, -45f), (-10f, -34f) })
            f.V.Arc(x, y + b, 4, 3.4f, 0.2f, 2.9f, f.C(150, 184, 230), 1.5f);

        // Cabeza con cresta de rayo.
        var h = f.At(-8, -84 + b, 1, 1, (MathF.Sin(f.T * 1.5f) * 0.05f) - (charge * 0.16f));
        foreach (var (a, l) in new[] { (0.15f, 32f), (0.6f, 36f), (1.05f, 28f) })
        {
            var c = h.At(4, -8, 1, 1, a);
            c.V.Fan(new Vector2(1, -l * 0.5f), new Vector2[] { new(-4, 0), new(-6, -l * 0.5f), new(0, -l * 0.46f), new(-2, -l), new(8, -l * 0.42f), new(3, -l * 0.42f), new(5, 0) }, gold, f.Line, 1.4f);
        }

        h.Ball(0, 0, 16.4f, 15.4f, plume, 1.7f);
        h.V.Ellipse(-6, -1, 9, 10, f.C(240, 246, 255));
        h.V.Fan(new Vector2(-18, 2), new Vector2[] { new(-12, -5), new(-25, -5), new(-36, 3), new(-35, 12), new(-28, 5), new(-11, 5) }, gold, f.Line, 1.6f);
        h.V.Line(-12, 1.6f, -30, 2.6f, Vg.Darken(gold, 0.4f), 1.3f);
        if (charge > 0.3f || (f.T % 4) < 0.6f)
            h.V.Fan(new Vector2(-18, 8), new Vector2[] { new(-11, 5), new(-26, 6), new(-24, 12), new(-12, 10) }, Vg.Darken(gold, 0.16f), f.Line, 1.3f);
        h.Eye(-6, -4, 5.4f, f.C(255, 180, 40), 1.5f);

        // Rayos alrededor.
        for (var i = 0; i < 4; i++)
        {
            if ((((f.T * 1.7f) + (i * 0.27f)) % 1) > 0.32f + (charge * 0.4f))
                continue;
            var a = i * 1.7f + MathF.Floor(f.T * 1.7f);
            var o = new Vector2(MathF.Cos(a) * 52, -56 + b + (MathF.Sin(a) * 38));
            f.V.Outline(new Vector2[] { o, o + new Vector2(6, 7), o + new Vector2(0, 9), o + new Vector2(7, 18) }, f.C(255, 246, 170), 2.4f, false);
        }
    }

    // ---------------- 100: el rey moguri eclipsado ----------------

    private static void King(Foe f, float charge)
    {
        var fur = f.C(96, 78, 142);
        var face = f.C(148, 126, 190);
        var gold = f.C(250, 204, 92);
        var cape = f.C(126, 34, 72);
        var b = (MathF.Sin(f.T * 1.6f) * 4) - 8;
        f.Shadow(44);

        // El eclipse, a su espalda.
        var ec = f.At(4, -84 + b, 1, 1, f.T * 0.12f);
        TowerScenes.Glow(f.V, 4, -84 + b, 80, Vg.WithAlpha(f.C(255, 170, 90), f.Fade), 1.3f + charge);
        for (var i = 0; i < 16; i++)
        {
            var r = ec.At(0, 0, 1, 1, i * MathF.Tau / 16);
            r.V.Tri(-4, -43, 4, -43, 0, -54 - (i % 2 * 8) - (MathF.Sin((f.T * 3) + i) * 2) - (charge * 8), f.C(255, 196, 96, 220));
        }

        ec.V.Circle(0, 0, 45, f.C(255, 216, 120), f.Line, 1.6f);
        ec.V.Circle(0, 0, 40, f.C(44, 28, 70), f.C(150, 90, 120), 1.6f);

        // Alas negras.
        var flap = MathF.Sin(f.T * 2.6f);
        foreach (var s in new[] { 1, -1 })
        {
            var w = f.At(s * 16, -52 + b, s, 1, (flap * 0.12f) - 0.1f);
            w.V.Fan(new Vector2(24, -10), new Vector2[] { new(-4, 4), new(8, -18), new(26, -32), new(48, -32), new(42, -20), new(50, -10), new(38, -4), new(40, 9), new(25, 4), new(18, 14) }, f.C(74, 46, 110), f.Line, 1.7f);
            foreach (var (x, y) in new[] { (47f, -11f), (38f, 6f), (18f, 11f) })
                w.V.Curve(24, -30, 28, -14, x, y, f.C(150, 100, 190), 1.7f);
            w.V.Line(-2, 2, 25, -31, f.C(150, 100, 190), 2.8f);
        }

        // Capa de armiño.
        f.V.Fan(new Vector2(0, -30 + b), new Vector2[] { new(-20, -58 + b), new(20, -58 + b), new(38, -26 + b), new(45, 0), new(24, -4), new(0, -1), new(-24, -4), new(-42, 0), new(-36, -26 + b) }, cape, f.Line, 1.8f);
        for (var i = -3; i <= 3; i++)
        {
            var x = i * 13f;
            f.V.Circle(x, -3 - (MathF.Abs(i) % 2), 7, f.C(252, 246, 240), f.Line, 1.2f);
        }

        for (var i = -3; i <= 3; i++)
        {
            f.V.Circle(i * 13f, -4.4f - (MathF.Abs(i) % 2), 6, f.C(252, 246, 240));
            f.V.Ellipse(i * 13f, -4 - (MathF.Abs(i) % 2), 1.4f, 2.6f, f.C(60, 44, 66));
        }

        // Cuerpo y pies.
        foreach (var x in new[] { -11f, 10f })
            f.Ball(x, -6 + (b * 0.3f), 9.4f, 6.6f, fur);
        f.Blob(fur, -21, -14 + b, -25, -32 + b, -17, -50 + b, 0, -55 + b, 17, -50 + b, 25, -32 + b, 20, -14 + b, 0, -7 + b);
        f.Patch(face, -14, -16 + b, -16, -32 + b, -8, -44 + b, 4, -44 + b, 12, -32 + b, 10, -16 + b, -2, -11 + b);
        // Cuello de armiño y broche.
        for (var i = -3; i <= 3; i++)
            f.V.Circle(i * 7.4f, -52 + b + (6 - MathF.Abs(i * 1.8f)), 6.2f, f.C(252, 246, 240), f.Line, 1.1f);
        for (var i = -3; i <= 3; i++)
            f.V.Circle(i * 7.4f, -53 + b + (6 - MathF.Abs(i * 1.8f)), 5.4f, f.C(252, 246, 240));
        f.V.Poly(new Vector2[] { new(-2, -52 + b), new(5, -45 + b), new(-2, -37 + b), new(-9, -45 + b) }, f.C(160, 100, 240), f.Line, 1.5f);
        f.V.Poly(new Vector2[] { new(-2, -50 + b), new(2, -45 + b), new(-2, -44 + b), new(-6, -45 + b) }, f.C(224, 190, 255));

        // Brazo de atrás.
        f.Limb(20, -42 + b, 34, -36, 33, -24 + b - (charge * 30), 9, Vg.Darken(fur, 0.1f));
        f.Ball(33, -22 + b - (charge * 30), 6.6f, 6, fur);

        // Cabeza de moogle, con orejas, pompón eclipsado y corona.
        var h = f.At(-3, -78 + b, 1, 1, MathF.Sin(f.T * 1.2f) * 0.04f);
        foreach (var s in new[] { -1, 1 })
        {
            h.V.Poly(new Vector2[] { new(s * 9, -17), new(s * 27, -34), new(s * 27, -8) }, fur, f.Line, 1.7f);
            h.V.Poly(new Vector2[] { new(s * 14, -17), new(s * 24, -27), new(s * 24, -11) }, f.C(214, 120, 176));
        }

        h.Tufts(0, 2, 25, 20, 0.05f, 0.9f, 3, 7, fur);
        h.Tufts(0, 2, 25, 20, 2.2f, 3.1f, 3, 7, fur);
        h.Ball(0, 0, 27, 23, fur, 1.8f);
        h.Patch(face, -22, 2, -18, -8, -8, -9, -2, -3, 6, -9, 15, -8, 19, 2, 12, 15, -2, 19, -16, 15);
        h.Eyes(-14, 9, -1, 6.4f, f.C(255, 150, 50), 1.4f);
        h.Ball(-3, 7, 5.4f, 4.6f, f.C(214, 70, 110), 1.3f);
        h.V.Fan(new Vector2(-3, 14), new Vector2[] { new(-13, 11), new(-3, 13.4f), new(7, 11), new(3, 16 + (charge * 3)), new(-3, 18 + (charge * 3)), new(-9, 16 + (charge * 3)) }, f.C(84, 24, 60), f.Line, 1.3f);
        h.Tooth(-8, 12.4f, 1.7f);
        h.Tooth(2, 12.4f, 1.7f);
        h.Cheeks(-20, 15, 8, 3.6f);
        h.V.Fan(new Vector2(0, -23), new Vector2[] { new(-18, -14), new(-22, -36), new(-11, -26), new(0, -42), new(11, -26), new(22, -36), new(18, -14), new(0, -18.6f) }, gold, f.Line, 1.8f);
        h.V.Curve(-18, -17, 0, -22, 18, -17, Vg.Lighten(gold, 0.5f), 2);
        foreach (var (x, y, r, c) in new[] { (0f, -26f, 4f, f.C(230, 60, 90)), (-11f, -22f, 2.8f, f.C(110, 190, 250)), (11f, -22f, 2.8f, f.C(110, 190, 250)) })
        {
            h.V.Circle(x, y, r, c, f.Line, 1.1f);
            h.V.Circle(x - (r * 0.3f), y - (r * 0.35f), r * 0.32f, f.C(255, 255, 255));
        }

        foreach (var (x, y) in new[] { (-22f, -37f), (0f, -43f), (22f, -37f) })
            h.V.Circle(x, y, 2.8f, f.C(255, 240, 190), f.Line, 1.1f);
        var sway = MathF.Sin(f.T * 1.9f) * 4;
        h.V.Curve(3, -40, 8, -52, 5 + sway, -58, f.Line, 2.6f);
        TowerScenes.Glow(h.V, 5 + sway, -63, 22, Vg.WithAlpha(f.C(255, 150, 90), f.Fade), 2);
        h.Ball(5 + sway, -63, 9, 9, f.C(66, 38, 92), 1.6f);
        h.V.Arc(5 + sway, -63, 10.4f, 10.4f, 2.6f, 5.4f, f.C(255, 200, 110), 2.4f);

        // Cetro.
        var up = charge * 42;
        var sc = f.At(-38, -30 + b - up, 1, 1, -0.16f + (charge * 0.5f));
        sc.V.Line(0, -24, 0, 34, f.Line, 6);
        sc.V.Line(0, -24, 0, 34, gold, 3.6f);
        foreach (var s in new[] { -1, 1 })
            sc.V.Curve(0, -22, s * 14, -28, s * 9, -44, gold, 3.4f);
        TowerScenes.Glow(sc.V, 0, -36, 24, Vg.WithAlpha(f.C(190, 110, 255), f.Fade), 2);
        sc.V.Circle(0, -36, 7.4f, f.C(176, 100, 246), f.Line, 1.5f);
        sc.V.Circle(-2.4f, -38.4f, 2.3f, f.C(250, 230, 255));
        f.Limb(-20, -42 + b, -32, -40, -37, -29 + b - up, 9.4f, fur);
        f.Ball(-38, -28 + b - up, 7, 6.4f, fur);
        f.Sparks(0, -30, 110, 80, 9, f.C(214, 160, 255), 2);
    }
}
