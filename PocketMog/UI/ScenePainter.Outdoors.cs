using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Lo que se usa en la playa y en la colina: el castillo que crece, las burbujas, la tabla, las cometas, la caracola del eco y la casa del Gran Árbol.</summary>
public static partial class ScenePainter
{
    private static readonly uint Sand = Vg.Col(240, 206, 142);

    // ---------------- El castillo de arena ----------------

    /// <summary>El castillo, que gana algo en cada piso: muralla, torres, torreón, conchas, foso y banderas.</summary>
    public static void SandCastle(ImDrawListPtr dl, TownCam cam, Vector2 at, int stage, float grow, float t)
    {
        var c = Ground(dl, cam, t);
        CastleBody(Stand(c, at.X, at.Y), stage, grow, t);
        if (stage >= CastleFlags)
        {
            foreach (var x in new[] { -28f, 28f })
                c.Light(at.X + x, at.Y - 10, 5, Vg.Col(255, 214, 120));
        }

        SealLights(dl);
    }

    /// <summary>El dibujo del castillo; también es el de la maqueta que se pone en casa.</summary>
    internal static void CastleBody(Vg v, int stage, float grow, float t)
    {
        var line = Ink(Sand);
        var wet = Vg.Darken(Sand, 0.16f);
        var pop = 1 + (MathF.Sin(MathF.Min(1, grow) * MathF.PI) * 0.12f);

        // La base: un montón de arena, y el foso cuando toca.
        v.Ellipse(3, 3, 62, 14, Vg.Col(120, 86, 46, 70));
        if (stage >= 5)
        {
            v.Ellipse(0, 1, 62, 15, wet, line, 1.5f);
            v.Ellipse(0, 1, 56, 12, Vg.Col(96, 190, 216), Vg.Col(60, 130, 170), 1.2f);
            for (var i = 0; i < 5; i++)
            {
                var a = (i * 1.26f) + (t * 0.3f);
                v.Ellipse(MathF.Cos(a) * 52, 1 + (MathF.Sin(a) * 10.6f), 4, 1.2f, Vg.Col(255, 255, 255, 170));
            }
        }

        v.Ellipse(0, 0, 48, 10.5f, wet, line, 1.5f);
        v.Ellipse(-3, -1.4f, 43, 8, Sand);

        if (stage >= 3)
        {
            // El torreón de atrás.
            Tower(v.At(new Vector2(0, -4), 0, stage == 3 ? pop : 1), 0, 14, 70, line, 3, t);
            v.Ellipse(0, -56, 3.4f, 5.4f, Vg.Darken(Sand, 0.42f), line, 1);
        }

        if (stage >= 2)
        {
            foreach (var s in new[] { -1, 1 })
                Tower(v.At(new Vector2(s * 36, -3), 0, stage == 2 ? pop : 1), 0, 9.6f, 42, line, 2, t);
        }

        foreach (var s in new[] { -1, 1 })
            Tower(v, s * 21, 9.4f, 28, line, 2, t);
        Tower(v, 0, 13, stage >= 3 ? 34 : 42, line, 3, t);

        if (stage >= 1)
        {
            // La muralla, con sus almenas.
            var w = v.At(new Vector2(0, 3), 0, stage == 1 ? pop : 1);
            w.Poly(new Vector2[] { new(-46, 0), new(46, 0), new(44, -15), new(-44, -15) }, Sand, line, 1.6f);
            for (var i = 0; i < 9; i++)
                Craft.Round(w, -44 + (i * 10.1f), -20, -37.6f + (i * 10.1f), -14, 1, Sand, line, 1.2f);
            w.Rect(-43, -15.4f, 43, -13.6f, Sand);
            w.Line(-44, -11.4f, 44, -11.4f, Vg.Darken(Sand, 0.14f), 1.4f);
            for (var i = 0; i < 12; i++)
                w.Circle(-40 + (i * 7.3f), -4 - (Rnd(i, 21) * 4), 0.9f, Vg.Darken(Sand, 0.2f));
        }

        // La puerta: un arco con su concha.
        var g = v.At(new Vector2(0, stage >= 1 ? 3 : 0));
        g.Fan(new Vector2(0, -5), Craft.Soft(new(-7, 0), new(-7, -9), new(0, -15), new(7, -9), new(7, 0)), Vg.Darken(Sand, 0.46f), line, 1.5f);
        g.Line(-3, -1, -3, -11, Vg.Col(150, 100, 66), 1.6f);
        g.Line(3, -1, 3, -11, Vg.Col(150, 100, 66), 1.6f);
        g.Line(-6, -6, 6, -6, Vg.Col(150, 100, 66), 1.4f);

        if (stage >= 4)
        {
            // Conchas y estrellas de mar pegadas por todas partes.
            var pink = Vg.Col(255, 178, 176);
            foreach (var (x, y, r, k) in new[] { (0f, -21f, 5.4f, 0), (-21f, -20f, 4f, 1), (21f, -20f, 4f, 2), (-36f, -26f, 3.8f, 0), (36f, -26f, 3.8f, 0), (-12f, -7f, 3.6f, 2), (12.6f, -7f, 3.6f, 1), (-31f, -6f, 3.6f, 0), (31f, -6f, 3.6f, 0) })
                Trinket(v.At(new Vector2(x, y)), r, k, k == 0 ? pink : k == 1 ? Vg.Col(255, 158, 104) : Vg.Col(190, 224, 240));
        }

        if (stage >= 5)
        {
            // El puente de palitos.
            for (var i = 0; i < 5; i++)
                Craft.Wood(v, -8, 4 + (i * 2.7f), 8, 6.8f + (i * 2.7f), i % 2 == 0 ? Craft.Oak : Vg.Lighten(Craft.Oak, 0.14f), 0.8f, false, 1);
        }

        // Banderas: una al principio, tres con pompón al final.
        if (stage >= CastleFlags)
        {
            Flag(v, 0, -80, 17, Vg.Col(240, 92, 110), t, 0);
            foreach (var s in new[] { -1, 1 })
                Flag(v, s * 36, -50, 13, s < 0 ? Vg.Col(120, 186, 240) : Vg.Col(255, 206, 96), t, s * 2);
            foreach (var x in new[] { -28f, 28f })
                v.Circle(x, -10, 3.6f, Vg.Col(255, 226, 130), Craft.L, 1.1f);

            var wink = MathF.Max(0, MathF.Sin(t * 2.2f));
            v.Star(26, -72, 4 * wink, Craft.White, t);
            v.Star(-24, -60, 3.4f * MathF.Max(0, MathF.Sin((t * 2.2f) + 2)), Vg.Col(255, 240, 170), -t);
        }
        else
        {
            Flag(v, 0, stage >= 3 ? -80 : -47, 13, Vg.Col(240, 100, 100), t, 0);
        }

        if (stage < TownSim.CastleTop)
            Bucket(v.At(new Vector2(58, 7)), t);
        Trinket(v.At(new Vector2(-56, 9), 0.4f), 5.4f, 0, Vg.Col(255, 212, 204));
    }

    private const int CastleFlags = TownSim.CastleTop;

    /// <summary>Una torre con forma de cubo dado la vuelta: rayas de la pala, almenas y ventanita.</summary>
    private static void Tower(Vg v, float x, float w, float h, uint line, int teeth, float t)
    {
        var top = w * 0.82f;
        v.Poly(new Vector2[] { new(x - w, 0), new(x + w, 0), new(x + top, -h), new(x - top, -h) }, Sand, line, 1.6f);
        v.Poly(new Vector2[] { new(x + (w * 0.4f), -0.6f), new(x + w - 0.8f, -0.6f), new(x + top - 0.8f, -h + 1), new(x + (top * 0.4f), -h + 1) }, Vg.WithAlpha(Vg.Darken(Sand, 0.22f), 0.6f));
        v.Line(x - (w * 0.72f), -2, x - (top * 0.7f), -h + 3, Vg.Col(255, 244, 206, 190), 1.8f);
        for (var i = 1; i < 3; i++)
            v.Curve(x - w + (i * 1.2f), -h * i * 0.32f, x, (-h * i * 0.32f) + 2.4f, x + w - (i * 1.2f), -h * i * 0.32f, Vg.Darken(Sand, 0.13f), 1.1f);
        var step = top * 2 / ((teeth * 2) - 1);
        for (var i = 0; i < teeth; i++)
            Craft.Round(v, x - top + (i * step * 2), -h - 5, x - top + (i * step * 2) + step, -h + 1, 0.9f, Sand, line, 1.2f);
        v.Rect(x - top + 0.8f, -h - 0.2f, x + top - 0.8f, -h + 1.6f, Sand);
        v.Ellipse(x, -h * 0.62f, 2.2f, 3.6f, Vg.Darken(Sand, 0.46f), line, 0.9f);
    }

    private static void Flag(Vg v, float x, float y, float size, uint col, float t, float seed)
    {
        v.Line(x, y + (size * 0.9f), x, y - (size * 0.6f), Craft.L, 2.6f);
        v.Line(x, y + (size * 0.9f), x, y - (size * 0.6f), Craft.Oak, 1.3f);
        var (a, b) = (MathF.Sin((t * 4) + seed) * 1.6f, MathF.Sin((t * 4) + seed - 1.2f) * 2.4f);
        v.Fan(new Vector2(x + (size * 0.4f), y - (size * 0.2f)), new Vector2[] { new(x, y - (size * 0.6f)), new(x + (size * 0.5f), y - (size * 0.5f) + a), new(x + size, y - (size * 0.18f) + b), new(x + (size * 0.5f), y + (size * 0.06f) + a), new(x, y + (size * 0.1f)) }, col, Craft.L, 1.2f);
        v.Circle(x, y - (size * 0.68f), 2.2f, Vg.Col(255, 96, 116), Craft.L, 1);
    }

    /// <summary>Conchita (0), estrella de mar (1) o cristal pulido por el mar (2).</summary>
    private static void Trinket(Vg v, float r, int kind, uint col)
    {
        var line = Vg.Darken(col, 0.44f);
        switch (kind)
        {
            case 0:
                v.Fan(Vector2.Zero, Craft.Soft(new(-r * 0.3f, r * 0.8f), new(-r, -r * 0.1f), new(-r * 0.6f, -r * 0.8f), new(0, -r), new(r * 0.6f, -r * 0.8f), new(r, -r * 0.1f), new(r * 0.3f, r * 0.8f)), col, line, 1.1f);
                for (var i = -1; i <= 1; i++)
                    v.Line(0, r * 0.7f, i * r * 0.5f, -r * 0.7f, Vg.Darken(col, 0.2f), 0.9f);
                break;
            case 1:
                v.Star(0, 0, r * 1.4f, line, 0.3f);
                v.Star(0, 0, r * 1.1f, col, 0.3f);
                v.Circle(0, 0, r * 0.22f, Vg.Lighten(col, 0.5f));
                break;
            default:
                v.Ellipse(0, 0, r, r * 0.76f, col, line, 1.1f);
                v.Ellipse(-r * 0.3f, -r * 0.24f, r * 0.34f, r * 0.2f, Craft.White);
                break;
        }
    }

    /// <summary>El cubo y la pala.</summary>
    private static void Bucket(Vg v, float t)
    {
        var red = Vg.Col(236, 98, 92);
        v.Ellipse(1, 1, 13, 3.4f, Vg.Col(120, 86, 46, 80));
        v.Line(14, 0, 22, -21, Craft.L, 4.4f);
        v.Line(14, 0, 22, -21, Vg.Col(255, 206, 96), 2.6f);
        v.Fan(new Vector2(13, -1), Craft.Soft(new(9, -7), new(16, -5), new(16, 3), new(10, 4)), Vg.Col(120, 186, 240), Craft.L, 1.3f);
        v.Poly(new Vector2[] { new(-8, 0), new(6, 0), new(9, -15), new(-11, -15) }, red, Craft.L, 1.6f);
        v.Line(-7.6f, -3, -9, -13, Vg.Col(255, 200, 190), 1.6f);
        v.Ellipse(-1, -15, 10, 3, Vg.Lighten(red, 0.2f), Craft.L, 1.3f);
        v.Ellipse(-1, -15.6f, 7.8f, 2.4f, Sand);
        v.Arc(-1, -15, 10, 10, 3.5f, 5.92f, Craft.L, 1.6f);
        v.Star(-1.4f, -7, 3.2f, Vg.Col(255, 226, 120), 0);
    }

    // ---------------- Las burbujas de la arena ----------------

    /// <summary>Un montoncito del que salen burbujas (o el hoyo que queda después de escarbar).</summary>
    public static void DigSpot(ImDrawListPtr dl, TownCam cam, Vector2 at, bool done, float since, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        if (done)
        {
            v.Ellipse(0, 0, 15, 5.6f, Vg.Darken(Sand, 0.1f), Vg.Darken(Sand, 0.3f), 1.2f);
            v.Ellipse(0, 0.6f, 10.6f, 3.6f, Vg.Darken(Sand, 0.4f));
            foreach (var (x, y, r) in new[] { (-15f, 2f, 4.4f), (15f, 3f, 5f), (6f, 6f, 3.6f) })
                v.Ellipse(x, y, r, r * 0.5f, Sand, Vg.Darken(Sand, 0.3f), 1);
            for (var i = 0; i < 9 && since < 0.7f; i++)
            {
                var k = since / 0.7f;
                var a = (i * 0.7f) + 0.2f;
                v.Circle(MathF.Cos(a) * k * 30, -(MathF.Sin(k * MathF.PI) * (18 + (i % 3 * 8))) - 2, 2.4f * (1 - (k * 0.5f)), Vg.WithAlpha(Sand, 1 - (k * 0.6f)));
            }

            return;
        }

        v.Ellipse(1, 2, 17, 5, Vg.Col(120, 86, 46, 60));
        v.Fan(new Vector2(0, -2), Craft.Soft(new(-15, 2), new(-9, -4), new(0, -7), new(9, -4), new(15, 2), new(0, 4)), Vg.Lighten(Sand, 0.12f), Vg.Darken(Sand, 0.34f), 1.4f);
        v.Curve(-8, -2.4f, 0, -5.6f, 6, -3, Vg.Col(255, 250, 226), 1.6f);
        foreach (var x in new[] { -4f, 3.6f })
            v.Ellipse(x, -2.4f, 1.9f, 1.1f, Vg.Darken(Sand, 0.5f));
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.55f) + (i * 0.27f) + (at.X * 0.013f)) % 1;
            var (x, y, r) = (-4 + (i % 2 * 7.6f) + (MathF.Sin((k * 7) + i) * 2.4f), -4 - (k * 25), 1.6f + (k * 3));
            var a = MathF.Min(1, (1 - k) * 3);
            v.Circle(x, y, r, Vg.Col(190, 236, 255, (int)(110 * a)), Vg.Col(120, 190, 226, (int)(230 * a)), 1.1f);
            v.Circle(x - (r * 0.32f), y - (r * 0.34f), r * 0.24f, Vg.Col(255, 255, 255, (int)(255 * a)));
        }
    }

    // ---------------- Los dientes de león ----------------

    public static void Dandelion(ImDrawListPtr dl, TownCam cam, Vector2 at, bool done, float since, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        var sway = MathF.Sin((t * 1.3f) + at.X) * 2;
        var green = Vg.Col(98, 164, 84);
        v.Ellipse(0, 1, 13, 3, Vg.Col(40, 60, 40, 60));
        foreach (var (x, turn) in new[] { (-3f, -1.1f), (3f, 1.1f), (-1f, -0.5f), (1f, 0.5f) })
            MogPainter.Leaf(v.At(new Vector2(x, 0), turn), new Vector2(0, -13), 3.6f, green, Ink(green));
        foreach (var (x, h, r) in new[] { (0f, 32f, 9.4f), (-11f, 21f, 6.4f), (10f, 18f, 5.4f) })
        {
            var tip = new Vector2(x + (sway * h / 30), -h);
            v.Curve(x * 0.3f, 0, x * 0.4f, -h * 0.6f, tip.X, tip.Y, Ink(green), 3);
            v.Curve(x * 0.3f, 0, x * 0.4f, -h * 0.6f, tip.X, tip.Y, green, 1.7f);
            v.Circle(tip.X, tip.Y, 1.9f, Vg.Col(172, 148, 108), Craft.L, 0.8f);
            if (!done)
            {
                v.Soft(tip.X, tip.Y, r * 1.5f, r * 1.5f, Craft.White, 0.5f, 0.3f);
                for (var i = 0; i < 16; i++)
                {
                    var (s, k) = MathF.SinCos(i * MathF.Tau / 16);
                    v.Line(tip.X, tip.Y, tip.X + (k * r), tip.Y + (s * r), Vg.Col(255, 255, 255, 200), 0.8f);
                    v.Circle(tip.X + (k * r), tip.Y + (s * r), 1.5f, Craft.White, Vg.Col(170, 180, 206), 0.6f);
                }

                continue;
            }

            // Los vilanos se van volando.
            for (var i = 0; i < 10 && since < 3; i++)
            {
                var k = since / 3;
                var a = i * 0.63f;
                var p = tip + new Vector2((MathF.Cos(a) * r) + (k * (70 + (i * 13))), (MathF.Sin(a) * r) - (MathF.Sqrt(k) * (34 + (i * 7))) + (MathF.Sin((since * 4) + i) * 4));
                Seedling(v.At(p, 0.5f + (MathF.Sin((since * 3) + i) * 0.3f)), 1 - (k * k));
            }
        }
    }

    /// <summary>Un vilano con su semilla.</summary>
    internal static void Seedling(Vg v, float a)
    {
        v.Line(0, 5, 0, -2, Vg.Col(150, 126, 96, (int)(255 * a)), 1.1f);
        for (var i = -2; i <= 2; i++)
            v.Line(0, -2, i * 2.2f, -6 + (Math.Abs(i) * 0.9f), Vg.Col(255, 255, 255, (int)(255 * a)), 1);
        v.Ellipse(0, 5.6f, 1, 1.8f, Vg.Col(140, 104, 70, (int)(255 * a)));
    }

    // ---------------- El puesto de surf ----------------

    /// <summary>Dos tablas clavadas en la arena bajo una sombrilla de palma, con su cartel de la ola.</summary>
    public static void SurfStand(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        Craft.Shadow(v, 2, 2, 46, 7);

        // La sombrilla.
        Craft.Wood(v, -3.4f, -96, 3.4f, 2, Craft.Oak, 1.4f, true, 1.7f);
        var straw = Vg.Col(232, 194, 112);
        for (var j = 0; j < 3; j++)
        {
            var (y, w) = (-78 - (j * 11), 46 - (j * 13));
            for (var i = -5; i <= 5; i++)
            {
                var x = i * w / 5.4f;
                var drop = 9 + (Rnd((i * 3) + j, 44) * 6) + (MathF.Sin((t * 1.5f) + i) * 0.8f);
                v.Tri(x - (w * 0.13f), y, x + (w * 0.13f), y, x * 1.08f, y + drop, i % 2 == 0 ? straw : Vg.Darken(straw, 0.12f), Craft.L, 1.1f);
            }

            v.Fan(new Vector2(0, y - 4), Craft.Soft(new(-w, y + 2), new(-w * 0.55f, y - 9), new(0, y - 13), new(w * 0.55f, y - 9), new(w, y + 2), new(0, y + 4)), Vg.Lighten(straw, 0.06f * j), Craft.L, 1.7f);
            for (var i = -3; i <= 3; i++)
                v.Line(i * w * 0.12f, y - 10 + (Math.Abs(i) * 1.1f), i * w * 0.27f, y + 1, Vg.Darken(straw, 0.2f), 1.1f);
        }

        Craft.Knob(v, 0, -114, 4.4f, Vg.Col(240, 92, 110));

        // Las tablas.
        Board(v.At(new Vector2(-24, 2), -0.07f), 74, Vg.Col(96, 190, 220), Vg.Col(255, 246, 214), 0);
        Board(v.At(new Vector2(23, 3), 0.08f), 66, Vg.Col(255, 142, 122), Vg.Col(255, 226, 120), 1);

        // Cartel con una ola y una flor.
        var s = v.At(new Vector2(0, -34), MathF.Sin(t * 1.2f) * 0.03f);
        s.Line(-9, -13, -3, -24, Craft.Linen, 1.4f);
        s.Line(9, -13, 3, -24, Craft.Linen, 1.4f);
        Craft.Wood(s, -16, -14, 16, 9, Craft.Oak, 3, false, 1.6f);
        WaveMark(s.At(new Vector2(0, -2), 0, 0.92f));
        MogPainter.Blossom(v, 17, -46, 5, Vg.Col(255, 150, 176), Craft.Gold, Craft.L);
        foreach (var x in new[] { -33f, -13f, 12f, 34f })
            v.Ellipse(x, 3, 8, 3, Sand, Vg.Darken(Sand, 0.28f), 1);
    }

    /// <summary>Una tabla de pie: el pie en el origen.</summary>
    internal static void Board(Vg v, float h, uint col, uint band, int kind)
    {
        v.Fan(new Vector2(0, -h * 0.5f), Craft.Soft(new(-7, 0), new(-11, -h * 0.4f), new(-8.6f, -h * 0.78f), new(0, -h), new(8.6f, -h * 0.78f), new(11, -h * 0.4f), new(7, 0)), col, Craft.L, 1.9f);
        v.Fan(new Vector2(0, -h * 0.5f), Craft.Soft(new(-3.6f, -4), new(-6.6f, -h * 0.4f), new(-5, -h * 0.76f), new(0, -h * 0.9f), new(5, -h * 0.76f), new(6.6f, -h * 0.4f), new(3.6f, -4)), Vg.Lighten(col, 0.22f));
        v.Line(0, -3, 0, -h * 0.95f, Vg.Darken(col, 0.24f), 1.2f);
        if (kind == 0)
        {
            for (var i = 0; i < 2; i++)
                v.Curve(-10, (-h * 0.36f) - (i * 7), 0, (-h * 0.36f) - 7 - (i * 7), 10, (-h * 0.36f) - (i * 7), band, 3.4f);
            v.Star(0, -h * 0.7f, 5.4f, band, 0.2f);
        }
        else
        {
            v.Circle(0, -h * 0.56f, 6.4f, band, Vg.Darken(band, 0.3f), 1);
            for (var i = 0; i < 8; i++)
            {
                var (s, k) = MathF.SinCos(i * MathF.Tau / 8);
                v.Line(k * 7.8f, (-h * 0.56f) + (s * 7.8f), k * 9.6f, (-h * 0.56f) + (s * 9.6f), band, 1.5f);
            }

            v.Heart(0, -h * 0.26f, 4.4f, band);
        }

        v.Curve(-8, -h * 0.3f, -9.4f, -h * 0.5f, -6.4f, -h * 0.78f, Vg.Col(255, 255, 255, 170), 1.8f);
    }

    /// <summary>La ola del cartel.</summary>
    internal static void WaveMark(Vg v)
    {
        var sea = Vg.Col(86, 176, 214);
        v.Fan(new Vector2(-2, 3), Craft.Soft(new(-13, 7), new(-11, -2), new(-2, -8), new(7, -5), new(8, 1), new(3, 1), new(2, 5), new(13, 7)), sea, Craft.L, 1.3f);
        v.Curve(-9, 3, -5, -5, 3, -5, Craft.White, 1.7f);
        v.Circle(7, 1.4f, 1.5f, Craft.White);
        v.Circle(10, -2, 1.1f, Craft.White);
    }

    // ---------------- Las cometas ----------------

    /// <summary>Un poste con dos cometas ya en el aire, un carrete y otra colgada, lista para salir.</summary>
    public static void KiteRack(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        Craft.Shadow(v, 1, 2, 40, 6);
        foreach (var (x, y, k, id) in new[] { (-58f, -138f, 0.72f, 0), (44f, -156f, 0.6f, 1) })
        {
            var p = new Vector2(x + (MathF.Sin((t * 0.8f) + id) * 9), y + (MathF.Sin((t * 1.3f) + (id * 2)) * 7));
            v.Curve(id == 0 ? -22 : 22, -52, (p.X * 0.7f) + (id == 0 ? -4 : 4), p.Y * 0.62f, p.X, p.Y + 6, Vg.Col(255, 255, 255, 210), 1.2f);
            Kite(v.At(p, (id == 0 ? -0.3f : 0.34f) + (MathF.Sin((t * 1.1f) + id) * 0.12f), k), id, t);
        }

        foreach (var x in new[] { -30f, 30f })
            Craft.Wood(v, x - 3.4f, -58, x + 3.4f, 2, Craft.Walnut, 1.4f, true, 1.6f);
        Craft.Wood(v, -38, -56, 38, -49, Craft.Oak, 2, false, 1.6f);
        foreach (var x in new[] { -30f, 30f })
            Craft.Knob(v, x, -61, 4, Craft.Gold);

        // La que espera colgada y el carrete.
        Kite(v.At(new Vector2(-8, -26), 0.1f + (MathF.Sin(t * 1.6f) * 0.05f), 0.74f), 2, t);
        var r = v.At(new Vector2(18, -28));
        r.Line(0, -21, 0, -10, Craft.Linen, 1.3f);
        Craft.Block(r, -9, -11, 9, -7, 1.4f, Craft.Oak, 1.3f);
        Craft.Block(r, -9, 7, 9, 11, 1.4f, Craft.Oak, 1.3f);
        Craft.Round(r, -6.4f, -7, 6.4f, 7, 2, Vg.Col(255, 246, 226), Craft.L, 1.3f);
        for (var i = -2; i <= 2; i++)
            r.Line(-5.8f, (i * 2.7f) + 0.8f, 5.8f, (i * 2.7f) - 0.8f, Vg.Col(206, 186, 160), 1);
        for (var i = 0; i < 3; i++)
            GameTuft(v, -32 + (i * 31), 3, 7, t);
    }

    /// <summary>Una cometa: rombo (0 y 2) o pez (1), con su cola de lacitos. El centro en el origen.</summary>
    internal static void Kite(Vg v, int kind, float t)
    {
        var (a, b) = kind switch { 0 => (Vg.Col(244, 106, 112), Vg.Col(255, 210, 104)), 1 => (Vg.Col(104, 186, 226), Vg.Col(255, 246, 214)), 2 => (Vg.Col(156, 126, 220), Vg.Col(255, 176, 196)), _ => (Vg.Col(116, 196, 130), Vg.Col(255, 240, 160)) };

        // La cola.
        var last = new Vector2(0, 26);
        for (var i = 1; i <= 7; i++)
        {
            var p = new Vector2(MathF.Sin((t * 4) - (i * 0.9f)) * (1.4f + (i * 1.1f)), 26 + (i * 8));
            v.Line(last.X, last.Y, p.X, p.Y, Craft.L, 1.7f);
            last = p;
            if (i % 2 != 0)
                continue;
            var col = i % 4 == 0 ? a : b;
            var bow = v.At(p, MathF.Sin((t * 4) - i) * 0.5f);
            bow.Tri(0, 0, -7, -4, -7, 4, col, Craft.L, 1.1f);
            bow.Tri(0, 0, 7, -4, 7, 4, col, Craft.L, 1.1f);
        }

        if (kind == 1)
        {
            v.Fan(new Vector2(0, 2), Craft.Soft(new(0, -27), new(14, -12), new(15, 6), new(6, 20), new(0, 25), new(-6, 20), new(-15, 6), new(-14, -12)), a, Craft.L, 2);
            v.Fan(new Vector2(0, 25), new Vector2[] { new(0, 20), new(12, 33), new(0, 29), new(-12, 33) }, b, Craft.L, 1.6f);
            foreach (var s in new[] { -1, 1 })
            {
                v.Fan(new Vector2(s * 17, 0), new Vector2[] { new(s * 14, -6), new(s * 25, -2), new(s * 15, 7) }, b, Craft.L, 1.5f);
                v.Circle(s * 6, -12, 4, Craft.White, Craft.L, 1.2f);
                v.Circle(s * 6, -11.4f, 2, Craft.L);
            }

            for (var i = 0; i < 3; i++)
                v.Arc(0, 0 + (i * 7), 9 - (i * 2), 5, 0.3f, 2.84f, b, 2);
            return;
        }

        v.Tri(0, -30, -21, -4, 0, -4, a);
        v.Tri(0, -30, 21, -4, 0, -4, b);
        v.Tri(-21, -4, 0, -4, 0, 28, b);
        v.Tri(21, -4, 0, -4, 0, 28, a);
        v.Outline(new Vector2[] { new(0, -30), new(21, -4), new(0, 28), new(-21, -4) }, Craft.L, 2);
        v.Line(0, -30, 0, 28, Craft.L, 1.5f);
        v.Line(-21, -4, 21, -4, Craft.L, 1.5f);
        v.Line(-2.6f, -23, -15, -7, Vg.Col(255, 255, 255, 170), 1.8f);

        // La carita de moogle.
        v.Circle(0, -4, 8.4f, Craft.White, Craft.L, 1.5f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Tri(s * 7, -7, s * 3, -11.4f, s * 8, -14.6f, Craft.White, Craft.L, 1.2f);
            v.Curve(s * 5, -5, s * 3.4f, -6.4f, s * 1.8f, -5, Craft.L, 1.3f);
        }

        v.Circle(0, -1.8f, 1.8f, Vg.Col(240, 92, 110), Craft.L, 0.9f);
    }

    // ---------------- La caracola del eco ----------------

    /// <summary>El mirador: tarima con barandilla y una caracola enorme que apunta al valle.</summary>
    public static void EchoShell(ImDrawListPtr dl, TownCam cam, Vector2 at, float since, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        Craft.Shadow(v, 2, 3, 46, 7);
        for (var i = 0; i < 4; i++)
            Craft.Wood(v, -38, -9 + (i * 4), 40, -4.6f + (i * 4), i % 2 == 0 ? Craft.Oak : Vg.Lighten(Craft.Oak, 0.1f), 1, false, 1.2f);
        foreach (var x in new[] { -34f, 0f, 36f })
            Craft.Wood(v, x - 2.6f, -44, x + 2.6f, -6, Craft.Walnut, 1.2f, true, 1.5f);
        foreach (var y in new[] { -40f, -26f })
            Craft.Wood(v, -36, y - 2.6f, 38, y + 2.6f, Craft.Oak, 1.4f, false, 1.5f);

        // La horquilla y la caracola.
        var hum = since < 1.6f ? MathF.Sin(t * 40) * (1.6f - since) * 1.4f : 0;
        v.Line(-6, -4, -10, -36, Craft.L, 6.6f);
        v.Line(-6, -4, -10, -36, Craft.Walnut, 4);
        v.Line(8, -4, 4, -40, Craft.L, 6.6f);
        v.Line(8, -4, 4, -40, Craft.Walnut, 4);
        var s = v.At(new Vector2(-2 + hum, -48), -0.12f + (MathF.Sin(t * 0.9f) * 0.012f));
        var shell = Vg.Col(255, 226, 206);
        var pink = Vg.Col(255, 158, 156);
        s.Fan(new Vector2(-4, 0), Craft.Soft(new(-44, 6), new(-34, -3), new(-18, -13), new(6, -20), new(26, -22), new(28, 14), new(8, 16), new(-16, 12), new(-36, 9)), shell, Craft.L, 2.1f);
        foreach (var (x, h) in new[] { (-31f, 5f), (-20f, 9f), (-7f, 13f), (8f, 16f) })
        {
            s.Curve(x, -h + 1, x + 7, 0, x + 1, h - 3, Vg.Darken(shell, 0.26f), 1.7f);
            s.Tri(x + 1, -h + 1, x + 9, -h - 1, x + 6, -h - 7, shell, Craft.L, 1.3f);
        }

        s.Curve(-30, 1, -8, -10, 14, -14, Vg.Col(255, 255, 255, 200), 2.6f);
        s.Ellipse(27, -4, 11, 20, pink, Craft.L, 2.1f);
        s.Ellipse(28, -4, 7.4f, 15, Vg.Darken(pink, 0.3f));
        s.Ellipse(29.4f, -4, 4.4f, 10, Vg.Darken(pink, 0.52f));
        s.Arc(27, -4, 9.4f, 17.6f, 3.6f, 4.9f, Vg.Col(255, 232, 226), 1.9f);
        s.Circle(-45, 6.4f, 4, Craft.Gold, Craft.L, 1.4f);
        for (var i = 0; i < 3 && since < 1.8f; i++)
        {
            var k = (since - (i * 0.22f)) / 1.2f;
            if (k is > 0 and < 1)
                s.Arc(36 + (k * 46), -4, 6 + (k * 14), 12 + (k * 30), -1, 1, Vg.Col(255, 246, 214, (int)(255 * (1 - k))), 2.6f);
        }

        // Un pañuelo atado y la hierba de alrededor.
        v.Fan(new Vector2(36, -34), new Vector2[] { new(33, -42), new(46, -37 + (MathF.Sin(t * 4) * 2)), new(43, -28), new(34, -34) }, Vg.Col(240, 100, 112), Craft.L, 1.3f);
        for (var i = 0; i < 4; i++)
            GameTuft(v, -36 + (i * 25), 7, 7, t);
    }

    // ---------------- La casa del Gran Árbol ----------------

    /// <summary>Lo que cuelga del Gran Árbol: ventanas, balcón con cubo y polea, farolillos y el cartel del club.</summary>
    private static void ClubFront(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var warm = Vg.Mix(Vg.Col(176, 214, 232), Vg.Col(255, 218, 124), 1 - c.Day);

        // Ventana redonda con flores.
        var w = v.At(new Vector2(-4, -86));
        w.Circle(0, 0, 13, Vg.Darken(Craft.Oak, 0.1f), Craft.L, 1.9f);
        w.Circle(0, 0, 9.6f, warm, Craft.L, 1.4f);
        w.Tri(-7, -5, 1, -8.6f, -8.6f, 3, Vg.Col(255, 255, 255, 130));
        w.Line(-9.6f, 0, 9.6f, 0, Craft.L, 1.7f);
        w.Line(0, -9.6f, 0, 9.6f, Craft.L, 1.7f);
        Craft.Wood(w, -13, 11, 13, 17, Craft.Walnut, 1.4f, false, 1.4f);
        for (var i = 0; i < 4; i++)
            MogPainter.Blossom(w, -9 + (i * 6), 10 - (i % 2 * 2.4f), 3.6f, i % 2 == 0 ? Vg.Col(255, 150, 176) : Vg.Col(255, 226, 120), Craft.White, Craft.L);
        c.Light(x - 4, y - 86, 9, Vg.Col(255, 210, 110));

        // Una plataforma en la rama derecha, con su barandilla, su catalejo y un cubo que sube y baja.
        var p = v.At(new Vector2(52, -122));
        Craft.Wood(p, -30, 0, 34, 6, Craft.Oak, 1.6f, false, 1.7f);
        p.Line(-20, 6, -32, 24, Craft.L, 5);
        p.Line(-20, 6, -32, 24, Craft.Walnut, 2.8f);
        p.Line(18, 6, -4, 26, Craft.L, 5);
        p.Line(18, 6, -4, 26, Craft.Walnut, 2.8f);
        for (var i = 0; i < 5; i++)
            Craft.Wood(p, -28 + (i * 14.4f), -19, -24.6f + (i * 14.4f), 1, Craft.Walnut, 1, true, 1.3f);
        Craft.Wood(p, -30, -22, 34, -17.6f, Craft.Oak, 1.4f, false, 1.5f);
        var glass = p.At(new Vector2(6, -27), -0.3f);
        Craft.Block(glass, -10, -3, 6, 3, 1.4f, Vg.Col(94, 132, 196), 1.3f);
        Craft.Block(glass, 5, -4.2f, 14, 4.2f, 1.4f, Craft.Gold, 1.3f);
        var drop = 40 + (MathF.Sin(c.T * 0.5f) * 26);
        p.Circle(30, 8, 3.4f, Craft.Gold, Craft.L, 1.3f);
        p.Line(30, 10, 30, drop, Vg.Col(236, 214, 170), 1.7f);
        var b = p.At(new Vector2(30, drop), MathF.Sin(c.T * 1.7f) * 0.07f);
        b.Arc(0, 6, 7, 8, MathF.PI, MathF.Tau, Craft.L, 1.4f);
        b.Poly(new Vector2[] { new(-8, 6), new(8, 6), new(6, 18), new(-6, 18) }, Craft.Oak, Craft.L, 1.6f);
        b.Line(-7, 11, 7, 11, Vg.Col(150, 150, 170), 1.8f);
        foreach (var dx in new[] { -3.4f, 3f })
        {
            b.Ellipse(dx, 3.6f, 3.4f, 4, Vg.Col(196, 138, 74), Craft.L, 1.1f);
            b.Ellipse(dx, 1, 3.9f, 2, Vg.Col(130, 88, 56), Craft.L, 1.1f);
        }

        // La cuerda de nudos, al otro lado.
        var sway = MathF.Sin(c.T * 0.8f) * 3;
        v.Curve(-58, -158, -58 + (sway * 0.4f), -80, -58 + sway, -20, Craft.L, 3.6f);
        v.Curve(-58, -158, -58 + (sway * 0.4f), -80, -58 + sway, -20, Vg.Col(230, 200, 150), 2);
        for (var i = 0; i < 6; i++)
            v.Ellipse(-58 + (sway * i * i / 36f), -118 + (i * 17), 4, 3.2f, Vg.Col(230, 200, 150), Craft.L, 1.2f);

        // Farolillos de la puerta y el cartel.
        foreach (var s in new[] { -1, 1 })
        {
            var l = v.At(new Vector2(s * 25, -44), MathF.Sin((c.T * 1.4f) + s) * 0.07f);
            l.Line(0, -10, 0, 0, Craft.L, 1.6f);
            l.Fan(new Vector2(0, 6), Craft.Soft(new(-6, 1), new(6, 1), new(8, 7), new(5, 13), new(-5, 13), new(-8, 7)), s < 0 ? Vg.Col(255, 170, 96) : Vg.Col(255, 206, 104), Craft.L, 1.5f);
            l.Line(-2.4f, 2, -2.8f, 12, Vg.Col(255, 240, 200, 200), 1.5f);
            Craft.Round(l, -4, -1, 4, 2, 1, Craft.Walnut, Craft.L, 1.1f);
            c.Light(x + (s * 25), y - 37, 7, Vg.Col(255, 200, 104));
        }

        var sign = v.At(new Vector2(0, -56), -0.03f);
        Craft.Wood(sign, -19, -8, 19, 7, Vg.Lighten(Craft.Oak, 0.1f), 2.6f, false, 1.6f);
        sign.Ellipse(-9, 1, 3.6f, 4.4f, Vg.Col(196, 138, 74), Craft.L, 1.1f);
        sign.Ellipse(-9, -2.4f, 4.2f, 2.2f, Vg.Col(130, 88, 56), Craft.L, 1.1f);
        sign.Star(1.4f, 0, 5, Vg.Col(255, 226, 110), 0);
        sign.Heart(11, -1.6f, 4, Vg.Col(240, 100, 120));
    }
}
