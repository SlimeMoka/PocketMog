using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El puerto: el muelle, la grada, el faro, la caracola de la enfermera y la cabaña del marinero, por fuera y por dentro.</summary>
public static partial class ScenePainter
{
    private static readonly uint Cord = Vg.Col(232, 208, 160);
    private static readonly uint Steel = Vg.Col(120, 128, 150);

    // ---------------- La caracola gigante ----------------

    /// <summary>Las vueltas de la caracola: centro, radios y cuánto gira cada una, de abajo arriba.</summary>
    private static readonly (float X, float Y, float Rx, float Ry)[] Whorls =
    {
        (-4, -58, 97, 66), (6, -112, 78, 48), (15, -151, 60, 37), (23, -181, 45, 28), (30, -204, 32, 20.5f), (36, -221, 21, 14), (41, -234, 12.4f, 9),
    };

    private static void ConchFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var cream = Vg.Col(255, 236, 214);
        var coral = Vg.Col(246, 158, 134);
        var line = Vg.Col(150, 84, 82);
        v.Ellipse(6, 3, 116, 15, Vg.Col(96, 66, 44, 74));

        // Arena amontonada por detrás.
        for (var i = 0; i < 9; i++)
            v.Ellipse(-104 + (i * 26), 1, 24, 7 + (Rnd(i, 71) * 4), Vg.Mix(Sand, Craft.White, 0.2f + (Rnd(i, 72) * 0.2f)));

        Span<Vector2> pts = stackalloc Vector2[15 * 9];
        Span<uint> tone = stackalloc uint[15 * 9];
        for (var k = 0; k < Whorls.Length; k++)
        {
            var (x, y, rx, ry) = Whorls[k];

            // Los pinchos romos del hombro, los de atrás.
            var n = 9 - k;
            for (var i = 0; i < n; i++)
            {
                var a = MathF.PI + ((i + 0.5f) * MathF.PI / n);
                var (sn, cs) = MathF.SinCos(a);
                var root = new Vector2(x + (cs * rx * 0.93f), y + (sn * ry * 0.8f));
                var tip = root + new Vector2(cs * (17 - (k * 2)), (sn * (15 - (k * 1.8f))) - 3);
                v.Stroke(root.X, root.Y, (root.X + tip.X) / 2, (root.Y + tip.Y) / 2 - 1, tip.X, tip.Y, line, 15 - (k * 1.8f), 0.25f);
                v.Stroke(root.X, root.Y, (root.X + tip.X) / 2, (root.Y + tip.Y) / 2 - 1, tip.X, tip.Y, Vg.Lighten(cream, 0.2f), 11.4f - (k * 1.5f), 0.25f);
            }

            // La vuelta, con el volumen pintado: luz arriba a la izquierda y coral hacia la costura.
            for (var j = 0; j < 9; j++)
            {
                for (var i = 0; i < 15; i++)
                {
                    var (u, w) = ((i / 7f) - 1, (j / 4f) - 1);
                    var half = MathF.Sqrt(MathF.Max(0, 1 - (w * w)));
                    pts[(j * 15) + i] = new Vector2(x + (u * rx * half), y + (w * ry));
                    var stripe = 0.5f + (0.5f * MathF.Sin((w * 7.5f) + (u * 1.1f) + k));
                    var col = Vg.Mix(cream, coral, (stripe * stripe * 0.62f) + (MathF.Max(0, w) * 0.2f));
                    var lit = (-u * 0.42f) - (w * 0.5f);
                    tone[(j * 15) + i] = lit > 0 ? Vg.Lighten(col, lit * 0.55f) : Vg.Mix(col, Vg.Col(176, 96, 112), -lit * 0.55f);
                }
            }

            v.Sheet(15, 9, pts, tone);
            v.Ellipse(x, y, rx, ry, 0, line, 2.1f);

            // Estrías de crecimiento: finas, siguiendo la curva.
            for (var i = -5; i <= 5; i++)
            {
                var u = i / 5.6f;
                var bx = x + (u * rx * 0.96f);
                v.Curve(x + (u * rx * 0.5f), y - (ry * 0.84f), bx + (u * rx * 0.1f), y, x + (u * rx * 0.66f), y + (ry * 0.74f), Vg.WithAlpha(Vg.Col(206, 122, 108), 0.32f), 1.1f);
                v.Curve(x + (u * rx * 0.5f) + 1.6f, y - (ry * 0.84f), bx + (u * rx * 0.1f) + 1.6f, y, x + (u * rx * 0.66f) + 1.6f, y + (ry * 0.74f), Vg.Col(255, 255, 255, 90), 0.8f);
            }

            // Brillo de nácar.
            v.Soft(x - (rx * 0.42f), y - (ry * 0.4f), rx * 0.34f, ry * 0.26f, Craft.White, 0.75f, 0.2f);
            v.Soft(x + (rx * 0.5f), y + (ry * 0.34f), rx * 0.3f, ry * 0.3f, Vg.Col(196, 170, 255), 0.3f);
        }

        // La punta, con su bandera.
        v.Stroke(41, -239, 43, -246, 46, -254, line, 7, 0.2f);
        v.Stroke(41, -239, 43, -246, 46, -254, cream, 4.4f, 0.2f);
        var wave = MathF.Sin(c.T * 3) * 2;
        v.Line(46, -252, 46, -284, Craft.L, 3);
        v.Line(46, -252, 46, -284, Craft.Oak, 1.5f);
        v.Poly(new Vector2[] { new(46, -284), new(60, -282 + wave), new(74, -284 - wave), new(74, -266 - wave), new(60, -264 + wave), new(46, -266) }, Craft.White, line, 1.4f);
        v.Heart(60, -274 + (wave * 0.5f), 5.6f, Vg.Col(232, 74, 92));

        // Ventanas redondas, con marco de cuerda.
        foreach (var (x, y, r) in new[] { (-58f, -84f, 14f), (-16f, -128f, 11f), (46f, -128f, 10f), (20f, -166f, 8f) })
        {
            v.Circle(x, y, r + 3.6f, Vg.Col(250, 244, 236), line, 1.6f);
            v.Circle(x, y, r, Vg.Mix(Vg.Col(120, 190, 216), Warm, c.Night), line, 1.3f);
            v.Line(x - r, y, x + r, y, Vg.Col(250, 244, 236), 1.8f);
            v.Line(x, y - r, x, y + r, Vg.Col(250, 244, 236), 1.8f);
            v.Arc(x, y, r * 0.7f, r * 0.7f, 3.3f, 4.5f, Vg.Col(255, 255, 255, 190), 1.6f);
            for (var i = 0; i < 12; i++)
            {
                var (sn, cs) = MathF.SinCos(i * MathF.Tau / 12);
                v.Circle(x + (cs * (r + 2.4f)), y + (sn * (r + 2.4f)), 0.9f, Vg.Col(214, 160, 140));
            }

            Shine(v, x, y, r * 1.1f, Warm);
        }

        // La boca: un labio rosa que se abre, y la puerta dentro.
        ReadOnlySpan<Vector2> lip = Craft.Soft(new(-46, 5), new(-54, -30), new(-44, -72), new(-14, -101), new(28, -106), new(62, -84), new(76, -44), new(66, 5));
        v.Fan(new Vector2(6, -40), lip, Vg.Col(255, 206, 196), line, 2.2f);
        v.Fan(new Vector2(6, -38), Craft.Soft(new(-39, 4), new(-45, -30), new(-37, -66), new(-11, -91), new(25, -95), new(53, -76), new(65, -42), new(57, 4)), Vg.Col(246, 144, 150), Vg.Col(206, 100, 112), 1.3f);
        v.Fan(new Vector2(4, -36), Craft.Soft(new(-33, 3), new(-37, -30), new(-30, -60), new(-8, -81), new(20, -85), new(43, -68), new(52, -38), new(46, 3)), Vg.Col(204, 92, 112));
        v.Curve(-50, -30, -42, -76, -12, -98, Vg.Col(255, 246, 240), 3.2f);
        v.Curve(-6, -100, 24, -106, 52, -86, Vg.Col(255, 246, 240, 200), 2.4f);
        for (var i = 0; i < 8; i++)
        {
            // Pliegues del labio.
            var a = -2.9f + (i * 0.36f);
            var (sn, cs) = MathF.SinCos(a);
            v.Curve(8 + (cs * 44), -42 + (sn * 48), 9 + (cs * 51), -42 + (sn * 54), 10 + (cs * 58), -42 + (sn * 58), Vg.Col(232, 130, 134, 150), 1.4f);
        }

        BigDoor(c, v, 4, Vg.Col(112, 190, 196), Vg.Col(252, 244, 232), 48, 74);
        v.Star(4, -30, 7, Vg.Col(255, 214, 130), 0.3f);

        // El letrero: un corazón con su cruz.
        var sign = HangingSign(c, v, 66, -96, 1, Vg.Col(250, 238, 222));
        sign.Heart(0, 0, 10.6f, Vg.Col(232, 74, 92));
        Craft.Round(sign, -1.8f, -6.4f, 1.8f, 4.6f, 0.6f, Craft.White);
        Craft.Round(sign, -5.4f, -2.8f, 5.4f, 0.8f, 0.6f, Craft.White);

        // Corales, estrellas y conchas al pie.
        Coral(v.At(new Vector2(-82, 6)), Vg.Col(240, 104, 116), 1, c.T);
        Coral(v.At(new Vector2(92, 7), 0, 0.8f), Vg.Col(250, 176, 86), 2, c.T);
        Coral(v.At(new Vector2(-62, 9), 0, 0.62f), Vg.Col(160, 130, 226), 3, c.T);
        Trinket(v.At(new Vector2(-34, 15), 0.3f), 6, 0, Vg.Col(255, 220, 206));
        Trinket(v.At(new Vector2(46, 14), -0.2f), 5.4f, 1, Vg.Col(255, 158, 104));
        Trinket(v.At(new Vector2(66, 12)), 5, 2, Vg.Col(196, 226, 240));
        if (snow)
        {
            foreach (var (x, y, rx, _) in Whorls)
                v.Ellipse(x - (rx * 0.1f), y - (Whorls.First(w => w.Y == y).Ry * 0.86f), rx * 0.52f, 5, Vg.Col(250, 253, 255, 235));
        }
    }

    /// <summary>Un coral ramificado.</summary>
    internal static void Coral(Vg v, uint col, int seed, float t)
    {
        v.Ellipse(1, 1, 16, 3.4f, Vg.Col(96, 66, 44, 70));
        void Branch(Vector2 from, float a, float len, float w, int depth)
        {
            var (sn, cs) = MathF.SinCos(a + (MathF.Sin((t * 0.8f) + seed + depth) * 0.02f));
            var to = from + new Vector2(cs * len, sn * len);
            v.Line(from.X, from.Y, to.X, to.Y, Vg.Darken(col, 0.45f), w + 2.2f);
            if (depth > 0)
            {
                Branch(to, a - 0.42f - (Rnd(depth, seed) * 0.2f), len * 0.74f, w * 0.76f, depth - 1);
                Branch(to, a + 0.4f + (Rnd(depth, seed + 5) * 0.2f), len * 0.7f, w * 0.76f, depth - 1);
            }
            else
            {
                v.Circle(to.X, to.Y, (w * 0.7f) + 1, Vg.Darken(col, 0.45f));
                v.Circle(to.X, to.Y, w * 0.76f, Vg.Lighten(col, 0.36f));
            }

            v.Line(from.X, from.Y, to.X, to.Y, Vg.Lighten(col, 0.1f * (3 - depth)), w);
            v.Line(from.X - (w * 0.2f), from.Y, to.X - (w * 0.2f), to.Y, Vg.WithAlpha(Craft.White, 0.4f), w * 0.24f);
        }

        Branch(new Vector2(-3, 0), -1.9f, 14, 5.4f, 3);
        Branch(new Vector2(4, 0), -1.2f, 12, 5, 3);
    }

    // ---------------- La cabaña ----------------

    private static void CabinFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        var half = b.Half - 14;
        var wall = Vg.Col(120, 164, 190);
        var trim = Vg.Col(252, 246, 234);

        // La chimenea de hojalata, torcida.
        Smoke(v, 66, -212, c.T, 1.3f);
        v.Line(58, -150, 62, -192, Craft.L, 15);
        v.Line(58, -150, 62, -192, Steel, 11);
        v.Line(55.4f, -150, 59.4f, -192, Vg.Lighten(Steel, 0.5f), 2.4f);
        foreach (var y in new[] { -164f, -178f })
            v.Line(53 - ((y + 164) * 0.1f), y, 67 - ((y + 164) * 0.1f), y - 1, Vg.Darken(Steel, 0.4f), 1.6f);
        v.Fan(new Vector2(63, -203), Craft.Soft(new(49, -198), new(63, -212), new(77, -200), new(63, -196)), Vg.Darken(Steel, 0.1f), Craft.L, 1.6f);

        Wall(v, half, 104, wall, trim, 1);

        // El tejado es una barca vieja puesta boca abajo.
        const int cols = 21, rows = 8;
        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> tone = stackalloc uint[cols * rows];
        var hull = Vg.Col(206, 88, 78);
        static Vector2 On(float a, float k)
        {
            var u = (a * 2) - 1;
            var ridge = -184 + (MathF.Pow(MathF.Abs(u), 2.6f) * 58);
            var eave = -96 - (MathF.Pow(MathF.Abs(u), 3) * 7);
            var bow = 122 + (MathF.Sin(k * MathF.PI) * 4) - ((1 - k) * 22);
            return new Vector2(u * bow, ridge + ((eave - ridge) * MathF.Pow(k, 0.86f)));
        }

        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (a, k) = (i / (cols - 1f), j / (rows - 1f));
                pts[(j * cols) + i] = On(a, k);
                var col = k > 0.74f ? Vg.Col(252, 240, 220) : hull;
                var lit = 0.3f - (k * 0.42f) - ((a - 0.4f) * 0.3f);
                tone[(j * cols) + i] = lit > 0 ? Vg.Lighten(col, lit) : Vg.Darken(col, -lit);
            }
        }

        v.Sheet(cols, rows, pts, tone);
        for (var j = 1; j < 7; j++)
        {
            for (var i = 0; i < 28; i++)
            {
                var (p, q) = (On(i / 28f, j / 7f), On((i + 1) / 28f, j / 7f));
                v.Line(p.X, p.Y, q.X, q.Y, Vg.Darken(hull, j > 5 ? 0.3f : 0.5f), 1.4f);
                v.Line(p.X, p.Y + 1.4f, q.X, q.Y + 1.4f, Vg.WithAlpha(Vg.Lighten(hull, 0.5f), 0.4f), 0.9f);
            }

            for (var i = 0; i < 11; i++)
            {
                var p = On(0.05f + (i * 0.09f), (j / 7f) - 0.06f);
                v.Circle(p.X, p.Y, 1.1f, Vg.Darken(hull, 0.5f));
            }
        }

        // Lapas y algas que se quedaron pegadas, y un parche.
        for (var i = 0; i < 13; i++)
        {
            var p = On(0.08f + (((i * 0.618f) % 1) * 0.84f), 0.12f + (Rnd(i, 93) * 0.5f));
            v.Circle(p.X, p.Y, 2.4f + (Rnd(i, 94) * 1.6f), Vg.Col(232, 224, 212), Vg.Col(140, 120, 116), 0.9f);
            v.Circle(p.X, p.Y, 1, Vg.Col(120, 100, 100));
        }

        var patch = v.At(On(0.3f, 0.42f), -0.12f);
        Craft.Wood(patch, -15, -9, 15, 9, Craft.Oak, 1.4f, false, 1.4f);
        foreach (var (x, y) in new[] { (-12f, -6f), (12f, -6f), (-12f, 6f), (12f, 6f) })
            patch.Circle(x, y, 1.2f, Vg.Col(90, 70, 70));
        Span<Vector2> edge = stackalloc Vector2[44];
        for (var i = 0; i < 22; i++)
        {
            edge[i] = On(i / 21f, 0);
            edge[43 - i] = On(i / 21f, 1);
        }

        v.Outline(edge, Craft.L, 2.3f);

        // La quilla, arriba del todo.
        for (var i = 1; i < 21; i++)
        {
            var (p, q) = (On(i / 22f, 0), On((i + 1) / 22f, 0));
            v.Line(p.X, p.Y - 2, q.X, q.Y - 2, Craft.L, 8);
            v.Line(p.X, p.Y - 2, q.X, q.Y - 2, Craft.Walnut, 5);
            v.Line(p.X, p.Y - 3.4f, q.X, q.Y - 3.4f, Vg.Lighten(Craft.Walnut, 0.3f), 1.2f);
        }

        if (snow)
        {
            for (var i = 2; i < 20; i++)
            {
                var p = On(i / 21f, 0.05f);
                v.Ellipse(p.X, p.Y - 1, 8.6f, 6 + (Rnd(i, 95) * 3), Vg.Col(250, 253, 255));
            }
        }

        // La veleta: un pez de cobre.
        var vane = v.At(new Vector2(-8, -190));
        vane.Line(0, 4, 0, -34, Craft.L, 3.4f);
        vane.Line(0, 4, 0, -34, Steel, 1.8f);
        vane.Line(-11, -13, 11, -13, Craft.L, 3);
        vane.Line(-11, -13, 11, -13, Steel, 1.5f);
        var fish = vane.At(new Vector2(0, -36), MathF.Sin(c.T * 0.8f) * 0.1f);
        var copper = Vg.Col(110, 186, 164);
        fish.Fan(new Vector2(-17, 0), Craft.Soft(new(-12, 0), new(-25, -9), new(-21, 0), new(-25, 9)), copper, Craft.L, 1.4f);
        fish.Fan(Vector2.Zero, Craft.Soft(new(-13, 0), new(-3, -8), new(9, -6), new(17, 0), new(9, 6), new(-3, 8)), copper, Craft.L, 1.6f);
        fish.Circle(9, -1.4f, 1.6f, Craft.L);
        fish.Curve(-7, -4, 1, -6.4f, 9, -4, Vg.Lighten(copper, 0.6f), 1.4f);

        // Puerta y ojos de buey.
        BigDoor(c, v, 0, Vg.Col(196, 118, 74), trim, 50, 78);
        foreach (var x in new[] { -62f, 62f })
        {
            v.Circle(x, -58, 20, Craft.Gold, Craft.L, 1.9f);
            v.Circle(x, -58, 14.4f, Vg.Mix(Vg.Col(112, 176, 206), Warm, c.Night), Vg.Darken(Craft.Gold, 0.5f), 1.6f);
            for (var i = 0; i < 8; i++)
            {
                var (sn, cs) = MathF.SinCos(i * MathF.Tau / 8);
                v.Circle(x + (cs * 17.2f), -58 + (sn * 17.2f), 1.3f, Vg.Darken(Craft.Gold, 0.45f));
            }

            v.Arc(x, -58, 10, 10, 3.4f, 4.5f, Craft.White, 2.2f);
            Shine(v, x, -58, 15, Warm);
        }

        // Una red colgada de la pared, con sus corchos.
        Net(v, -90, -40, -34, -4, c.T);

        // El salvavidas y dos remos cruzados.
        var o = v.At(new Vector2(62, -22), 0.1f);
        foreach (var s in new[] { -1, 1 })
        {
            var r = v.At(new Vector2(100, -40), s * 0.34f);
            r.Line(0, 42, 0, -34, Craft.L, 5);
            r.Line(0, 42, 0, -34, Craft.Oak, 3);
            r.Fan(new Vector2(0, -44), Craft.Soft(new(-5, -32), new(-6.4f, -48), new(0, -57), new(6.4f, -48), new(5, -32)), s < 0 ? Vg.Col(224, 82, 84) : Vg.Col(76, 150, 206), Craft.L, 1.5f);
        }

        Lifebuoy(o, 14);

        // El farol de la puerta y el letrero con un ancla.
        var sign = HangingSign(c, v, half - 4, -92, 1, Vg.Col(196, 140, 92));
        BoatPainter.Anchor(sign.At(new Vector2(0, 1.6f), 0, 0.86f));
        Barrel(new Ctx(c, c.P(b.X - half - 14, b.Y + 6), 1.25f), 0, 0);
        PlantPot(v, -half + 26, 9, 0.9f, Vg.Col(84, 132, 176), Vg.Col(104, 170, 100), Vg.Col(255, 206, 100));
    }

    internal static void Lifebuoy(Vg v, float r)
    {
        v.Circle(0, 0, r, Craft.White, Craft.L, 1.8f);
        for (var i = 0; i < 4; i++)
            v.Arc(0, 0, r * 0.76f, r * 0.76f, (i * MathF.PI / 2) + 0.36f, (i * MathF.PI / 2) + 1.2f, Vg.Col(230, 76, 78), r * 0.44f);
        v.Circle(0, 0, r * 0.5f, Vg.Col(70, 96, 120), Craft.L, 1.5f);
        for (var i = 0; i < 4; i++)
        {
            var (sn, cs) = MathF.SinCos(i * MathF.PI / 2);
            v.Circle(cs * r * 0.78f, sn * r * 0.78f, r * 0.14f, Cord, Craft.L, 0.8f);
        }

        v.Arc(0, 0, r * 0.84f, r * 0.84f, 3.4f, 4.5f, Craft.White, r * 0.1f);
    }

    /// <summary>Una red colgando entre dos puntos, con corchos arriba.</summary>
    private static void Net(Vg v, float x0, float x1, float top, float bottom, float t)
    {
        var rope = Vg.Col(206, 178, 126);
        float X(float a, float b) => x0 + ((x1 - x0) * a) + (MathF.Sin(b * MathF.PI) * (a - 0.5f) * -9) + (MathF.Sin((t * 0.9f) + (b * 3)) * b * 1.4f);
        float Y(float a, float b) => top + (MathF.Sin(a * MathF.PI) * 9) + ((bottom - top) * b * (1 - (0.24f * MathF.Abs(MathF.Sin((a * 7) + 0.6f)))));
        for (var i = 0; i <= 9; i++)
        {
            for (var j = 0; j < 6; j++)
            {
                var (a, b) = (i / 9f, j / 6f);
                foreach (var s in new[] { -1, 1 })
                {
                    var a2 = a + (s / 9f);
                    if (a2 is < 0 or > 1)
                        continue;
                    v.Line(X(a, b), Y(a, b), X(a2, b + 0.1667f), Y(a2, b + 0.1667f), Vg.Darken(rope, 0.28f), 1.1f);
                }
            }
        }

        for (var i = 0; i < 12; i++)
            v.Line(X(i / 12f, 0), Y(i / 12f, 0), X((i + 1) / 12f, 0), Y((i + 1) / 12f, 0), rope, 2.6f);
        for (var i = 0; i < 5; i++)
        {
            var (x, y) = (X(0.1f + (i * 0.2f), 0), Y(0.1f + (i * 0.2f), 0));
            v.Circle(x, y, 4, i % 2 == 0 ? Vg.Col(232, 92, 84) : Vg.Col(250, 206, 110), Craft.L, 1.2f);
            v.Ellipse(x - 1.2f, y - 1.4f, 1.2f, 0.8f, Craft.White);
        }
    }

    // ---------------- El faro ----------------

    public static void HarborLight(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        var white = Vg.Col(252, 246, 236);
        var red = Vg.Col(222, 78, 80);
        v.Ellipse(8, 4, 78, 15, Vg.Col(96, 66, 44, 74));

        // El haz, solo cuando oscurece.
        if (c.Night > 0.15f)
        {
            var a = t * 0.55f;
            foreach (var k in new[] { 0f, MathF.PI })
            {
                var (sn, cs) = MathF.SinCos(a + k);
                var wide = 26 + (MathF.Abs(cs) * 24);
                var far = cs * 420;
                var col = Vg.Col(255, 240, 180, (int)(100 * c.Night * (0.4f + (0.6f * MathF.Abs(cs)))));
                v.Veil(new Vector2(0, -250), new Vector2(far, -250 - wide + (sn * 26)), new Vector2(far, -250 + wide + (sn * 26)), new Vector2(0, -238), col, Vg.WithAlpha(col, 0), Vg.WithAlpha(col, 0), col);
            }
        }

        // Rocas de la base.
        for (var i = 0; i < 8; i++)
        {
            var x = -62 + (i * 17.6f);
            var r = 14 + (Rnd(i, 121) * 8);
            var stone = Vg.Mix(Vg.Col(156, 150, 160), Vg.Col(196, 180, 166), Rnd(i, 122));
            v.Fan(new Vector2(x, -4), Craft.Soft(new(x - r, 4), new(x - (r * 0.8f), -9), new(x - (r * 0.1f), -14 - (Rnd(i, 123) * 7)), new(x + (r * 0.8f), -8), new(x + r, 4)), stone, Ink(stone), 1.7f);
            v.Curve(x - (r * 0.6f), -7, x - (r * 0.2f), -12, x + (r * 0.3f), -11, Vg.Lighten(stone, 0.5f), 1.6f);
        }

        // La torre: franjas en espiral sobre un cilindro que se estrecha.
        const int cols = 13, rows = 27;
        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> tone = stackalloc uint[cols * rows];
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (u, k) = ((i / 6f) - 1, j / (rows - 1f));
                var half = 43 - (k * 17) + (MathF.Pow(1 - k, 6) * 6);
                pts[(j * cols) + i] = new Vector2(u * half, -4 - (k * 212) + ((1 - (u * u)) * (5 - (k * 7))));
                var lit = (-u * 0.34f) + 0.04f;
                tone[(j * cols) + i] = lit > 0 ? Vg.Lighten(white, lit) : Vg.Mix(white, Vg.Col(120, 104, 140), -lit * 1.5f);
            }
        }

        v.Sheet(cols, rows, pts, tone);
        Vector2 On(float u, float k)
        {
            var half = 43 - (k * 17) + (MathF.Pow(1 - k, 6) * 6);
            return new Vector2(u * half, -4 - (k * 212) + ((1 - (u * u)) * (5 - (k * 7))));
        }

        Span<Vector2> band = stackalloc Vector2[2 * cols];
        Span<uint> dye = stackalloc uint[2 * cols];
        for (var s = 0; s < 3; s++)
        {
            for (var i = 0; i < cols; i++)
            {
                var u = (i / 6f) - 1;
                var k0 = 0.13f + (s * 0.31f) + (u * 0.05f);
                band[i] = On(u, k0 + 0.15f);
                band[cols + i] = On(u, k0);
                var lit = (-u * 0.34f) + 0.06f;
                dye[i] = dye[cols + i] = lit > 0 ? Vg.Lighten(red, lit) : Vg.Darken(red, -lit * 1.3f);
            }

            v.Sheet(cols, 2, band, dye);
        }

        for (var j = 1; j < 17; j++)
        {
            // Hiladas de piedra, apenas marcadas.
            for (var i = 0; i < 10; i++)
            {
                var (p, q) = (On(-1 + (i * 0.2f), j / 17f), On(-0.8f + (i * 0.2f), j / 17f));
                v.Line(p.X, p.Y, q.X, q.Y, Vg.Col(110, 80, 96, 46), 1);
            }
        }

        foreach (var s in new[] { -1, 1 })
        {
            for (var j = 0; j < 12; j++)
            {
                var (p, q) = (On(s, j / 12f), On(s, (j + 1) / 12f));
                v.Line(p.X, p.Y, q.X, q.Y, Craft.L, 2.2f);
            }
        }

        // Puerta y ventanitas.
        Doorway(c, v, 0, 2, 30, 48, Vg.Col(78, 138, 178), white);
        foreach (var (x, y) in new[] { (9f, -94f), (-8f, -142f), (6f, -184f) })
        {
            Craft.Round(v, x - 7, y - 11, x + 7, y + 9, 5, white, Craft.L, 1.5f);
            Craft.Round(v, x - 4.6f, y - 8.4f, x + 4.6f, y + 6.4f, 3.6f, Vg.Mix(Vg.Col(116, 168, 196), Warm, c.Night), Craft.L, 1);
            v.Line(x, y - 8, x, y + 6, white, 1.4f);
            Shine(v, x, y, 7, Warm);
        }

        // La galería, la linterna y la cúpula.
        Craft.Round(v, -37, -224, 37, -212, 3, Vg.Col(108, 112, 134), Craft.L, 1.9f);
        v.Line(-34, -221.6f, 34, -221.6f, Vg.Col(180, 186, 206), 1.6f);
        for (var i = 0; i <= 8; i++)
            v.Line(-34 + (i * 8.5f), -224, -34 + (i * 8.5f), -240, Vg.Col(92, 96, 118), 2);
        Craft.Round(v, -20, -262, 20, -224, 2, Vg.Mix(Vg.Col(190, 226, 238), Vg.Col(255, 236, 150), 0.4f + (0.6f * c.Night)), Craft.L, 1.8f);
        var blink = 0.7f + (0.3f * MathF.Sin(t * 2.4f));
        v.Soft(0, -243, 22, 20, Vg.Col(255, 244, 180), blink, 0.3f);
        v.Circle(0, -243, 7.6f, Vg.Col(255, 250, 220), Craft.Gold, 1.6f);
        foreach (var x in new[] { -10f, 10f })
            v.Line(x, -262, x, -224, Craft.L, 1.8f);
        v.Line(-36, -240, 36, -240, Craft.L, 3.4f);
        v.Line(-36, -240, 36, -240, Vg.Col(150, 156, 178), 1.7f);
        v.Fan(new Vector2(0, -270), Craft.Soft(new(-26, -261), new(-18, -276), new(0, -290), new(18, -276), new(26, -261)), red, Ink(red), 2);
        v.Curve(-17, -268, -11, -279, -1, -284, Vg.Lighten(red, 0.6f), 2.6f);
        MogPainter.DrawPom(v, PomShape.Round, Craft.Gold, new Vector2(0, -297), 7, Craft.L, t);
        Shine(v, 0, -243, 30, Vg.Col(255, 236, 160));
        SealLights(dl);
    }

    // ---------------- El muelle ----------------

    private static void HarborDock(Ctx c)
    {
        var v = c.Vg;
        var (x0, x1) = (TownMap.Dock.X, TownMap.Dock.Y);

        // El paseo de tablas al borde de la playa.
        for (var i = 0; i < 22; i++)
        {
            var x = 4820 + (i * 14f);
            Craft.Wood(v, x, 690 + (Rnd(i, 131) * 3), x + 13.2f, 744 - (Rnd(i, 132) * 4), Vg.Mix(Craft.Oak, Vg.Col(190, 170, 148), Rnd(i, 133) * 0.8f), 1.2f, true, 1.1f);
            v.Circle(x + 6.6f, 697, 1.1f, Vg.Col(96, 74, 70));
            v.Circle(x + 6.6f, 736, 1.1f, Vg.Col(96, 74, 70));
        }

        for (var y = 760f; y < TownMap.PierEnd; y += 46)
        {
            foreach (var x in new[] { x0 + 3, x1 - 3 })
            {
                Craft.Wood(v, x - 5, y, x + 5, y + 36, Craft.Walnut, 1.6f, true, 1.4f);
                v.Ellipse(x, y + 37 + MathF.Sin(c.T + y), 9, 2.6f, Vg.Col(255, 255, 255, 120));
            }
        }

        var n = 0;
        for (var y = TownMap.SeaY - 8; y < TownMap.PierEnd; y += 13, n++)
        {
            Craft.Wood(v, x0 - 3 + (Rnd(n, 134) * 4), y, x1 + 3 - (Rnd(n, 135) * 4), y + 12.2f, Vg.Mix(Craft.Oak, Vg.Col(190, 170, 148), Rnd(n, 136) * 0.8f), 1.2f, false, 1.1f);
            foreach (var x in new[] { x0 + 6, x1 - 6 })
                v.Circle(x, y + 6, 1.1f, Vg.Col(96, 74, 70));
        }

        // Pilotes con cabo, un farol y la escalerilla.
        foreach (var (x, y) in new[] { (x0 + 3, 790f), (x0 + 3, TownMap.PierEnd - 4), (x1 - 3, TownMap.PierEnd - 4) })
        {
            Craft.Wood(v, x - 6, y - 34, x + 6, y + 8, Craft.Walnut, 2, true, 1.5f);
            v.Ellipse(x, y - 34, 6, 2.6f, Vg.Lighten(Craft.Walnut, 0.24f), Craft.L, 1.1f);
            for (var i = 0; i < 3; i++)
                v.Curve(x - 6, y - 22 + (i * 3.4f), x, y - 18.6f + (i * 3.4f), x + 6, y - 22 + (i * 3.4f), i == 1 ? Vg.Darken(Cord, 0.16f) : Cord, 3);
        }

        v.Curve(x0 + 3, 772, x0 - 6, 850, x0 + 3, TownMap.PierEnd - 22, Vg.Darken(Cord, 0.4f), 3.4f);
        v.Curve(x0 + 3, 772, x0 - 6, 850, x0 + 3, TownMap.PierEnd - 22, Cord, 2);
        var lamp = Stand(c, x1 - 3, TownMap.PierEnd - 36);
        lamp.Line(0, 0, 0, -44, Craft.L, 5);
        lamp.Line(0, 0, 0, -44, Steel, 3);
        Craft.Round(lamp, -7, -62, 7, -44, 2.4f, Vg.Mix(Vg.Col(226, 238, 240), Warm, 0.4f + (0.6f * c.Night)), Craft.L, 1.6f);
        Craft.Round(lamp, -9, -66, 9, -61, 2, Steel, Craft.L, 1.4f);
        Shine(lamp, 0, -53, 18, Warm);
    }

    /// <summary>Una boya que cabecea junto al muelle del pueblo.</summary>
    private static void Buoy(Ctx c, float x, float y)
    {
        var bob = MathF.Sin(c.T * 1.4f) * 2.6f;
        var v = c.Vg.At(new Vector2(x, y + bob), MathF.Sin(c.T * 1.1f) * 0.12f);
        v.Ellipse(0, 6, 28, 6, Vg.Col(255, 255, 255, 130));
        var red = Vg.Col(226, 84, 82);
        v.Fan(new Vector2(0, 0), Craft.Soft(new(-20, -5), new(20, -5), new(16, 8), new(-16, 8)), red, Craft.L, 1.8f);
        v.Poly(new Vector2[] { new(-14, -6), new(14, -6), new(6, -38), new(-6, -38) }, red, Craft.L, 1.8f);
        v.Poly(new Vector2[] { new(-10.6f, -17), new(10.6f, -17), new(8.4f, -27), new(-8.4f, -27) }, Craft.White);
        v.Line(-9, -9, -4.6f, -35, Vg.Lighten(red, 0.5f), 2);
        v.Line(0, -38, 0, -46, Craft.L, 4);
        v.Circle(0, -50, 5.4f, Vg.Mix(Vg.Col(255, 226, 130), Vg.Col(255, 250, 210), 0.5f + (0.5f * MathF.Sin(c.T * 3))), Craft.L, 1.4f);
        Shine(v, 0, -50, 14, Vg.Col(255, 220, 120));
    }

    /// <summary>La barca en el agua, amarrada al muelle.</summary>
    public static void Moored(ImDrawListPtr dl, TownCam cam, Vector2 at, BoatLook look, float t)
    {
        var c = Ground(dl, cam, t);
        var bob = MathF.Sin(t * 1.2f) * 2.2f;
        var v = c.Vg.At(at + new Vector2(0, bob - 10), MathF.Sin(t * 0.8f) * 0.022f, 1.06f);
        v.Soft(2, 13, 78, 12, Vg.Col(16, 44, 90), 0.55f, 0.2f);
        c.Vg.Curve(TownMap.Dock.Y - 3, TownMap.PierEnd - 22, at.X - 84, at.Y + 6, at.X - 62, at.Y - 32 + bob, Vg.Darken(Cord, 0.4f), 3.2f);
        c.Vg.Curve(TownMap.Dock.Y - 3, TownMap.PierEnd - 22, at.X - 84, at.Y + 6, at.X - 62, at.Y - 32 + bob, Cord, 1.8f);
        BoatPainter.Whole(v, look, 4, t, 0.35f);

        // El agua que tapa la quilla.
        var sea = Vg.Mix(Vg.Col(40, 66, 130), Vg.Col(78, 190, 214), 0.3f + (0.7f * c.Day));
        for (var i = 0; i < 7; i++)
            v.Ellipse(-54 + (i * 18), 12 + (MathF.Sin((t * 1.6f) + i) * 1.4f), 14, 4.4f, Vg.WithAlpha(sea, 0.86f));
        for (var i = 0; i < 9; i++)
            v.Curve(-62 + (i * 15), 7 + MathF.Sin((t * 1.6f) + i), -56 + (i * 15), 3.4f + MathF.Sin((t * 1.6f) + i), -48 + (i * 15), 7 + MathF.Sin((t * 1.6f) + i + 1), Vg.Col(255, 255, 255, 190), 2);
        if (look.Light != "light_none")
            Shine(v, -53, -36, 20, look.Light == "light_storm" ? Vg.Col(150, 214, 255) : Warm);
        SealLights(dl);
    }

    /// <summary>La grada: donde se construye la barca, con el barco por las partes que lleve hechas.</summary>
    public static void Slipway(ImDrawListPtr dl, TownCam cam, Vector2 at, int built, BoatLook look, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        v.Ellipse(2, 4, 88, 14, Vg.Col(96, 66, 44, 74));

        // Virutas y serrín.
        for (var i = 0; i < 16; i++)
        {
            var (x, y) = (-78 + (((i * 0.618f) % 1) * 156), -2 + (Rnd(i, 141) * 13));
            v.Arc(x, y, 3, 2, i, i + 4, i % 2 == 0 ? Vg.Col(236, 196, 140) : Vg.Col(214, 162, 104), 1.4f);
        }

        // Los raíles y los caballetes.
        foreach (var y in new[] { -2f, 8f })
            Craft.Wood(v, -80, y, 80, y + 5, Craft.Walnut, 1.4f, false, 1.4f);
        foreach (var x in new[] { -42f, 0f, 42f })
        {
            v.Line(x - 17, 6, x - 8, -14, Craft.L, 8);
            v.Line(x - 17, 6, x - 8, -14, Craft.Oak, 5);
            v.Line(x + 17, 6, x + 8, -14, Craft.L, 8);
            v.Line(x + 17, 6, x + 8, -14, Craft.Oak, 5);
            Craft.Wood(v, x - 15, -17, x + 15, -10, Vg.Lighten(Craft.Oak, 0.1f), 1.4f, false, 1.5f);
        }

        if (built == 0)
        {
            // Solo está la quilla presentada, con las primeras cuadernas.
            v.Stroke(-52, -22, 0, -13, 58, -34, Craft.L, 8.4f, 0.6f);
            v.Stroke(-52, -22, 0, -13, 58, -34, Craft.Walnut, 5.6f, 0.6f);
            for (var i = 0; i < 6; i++)
            {
                var x = -36 + (i * 15);
                var h = 24 + (i is 0 or 5 ? -7 : 0);
                v.Curve(x, -18, x - 9, -22 - (h * 0.5f), x - 7, -18 - h, Craft.L, 5);
                v.Curve(x, -18, x - 9, -22 - (h * 0.5f), x - 7, -18 - h, Vg.Lighten(Craft.Oak, 0.16f), 3);
            }
        }
        else if (built < SeaCatalog.Parts.Length)
        {
            BoatPainter.Whole(v.At(new Vector2(0, -27)), look, built, t, 0.3f);
        }
        else
        {
            // Ya navega: en la grada quedan los cabos y las latas de pintura.
            foreach (var (x, col) in new[] { (-24f, look.Paint == "paint_coral" ? Vg.Col(240, 122, 112) : Vg.Col(76, 150, 206)), (-2f, Vg.Col(255, 214, 110)) })
            {
                Craft.Round(v, x - 8, -32, x + 8, -17, 1.6f, Steel, Craft.L, 1.5f);
                v.Ellipse(x, -32, 8, 2.8f, col, Craft.L, 1.3f);
                v.Curve(x + 4, -31, x + 6, -26, x + 5, -22, col, 3);
            }

            for (var i = 0; i < 4; i++)
                v.Ellipse(38, -20 - (i * 3.4f), 16 - i, 5, i % 2 == 0 ? Cord : Vg.Darken(Cord, 0.12f), Vg.Darken(Cord, 0.5f), 1.2f);
        }

        // El banco con las herramientas.
        var w = v.At(new Vector2(-88, 10));
        Craft.Wood(w, -14, -20, 14, -14, Craft.Oak, 1.2f, false, 1.4f);
        Craft.Leg(w, -10, -14, 2, 4, Craft.Walnut);
        Craft.Leg(w, 10, -14, 2, 4, Craft.Walnut);
        Hammer(w.At(new Vector2(-2, -24), 1.2f), 0.6f);
        SealLights(dl);
    }

    // ---------------- Alrededor ----------------

    /// <summary>El secadero: pescados al sol y un pulpo de trapo.</summary>
    public static void FishRack(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        v.Ellipse(2, 2, 50, 8, Vg.Col(96, 66, 44, 74));
        foreach (var s in new[] { -1, 1 })
        {
            v.Line(s * 34, 2, s * 44, -76, Craft.L, 6);
            v.Line(s * 34, 2, s * 44, -76, Craft.Walnut, 3.8f);
            v.Line(s * 46, 2, s * 36, -76, Craft.L, 6);
            v.Line(s * 46, 2, s * 36, -76, Craft.Oak, 3.8f);
        }

        Craft.Wood(v, -52, -74, 52, -67, Craft.Oak, 2, false, 1.6f);
        Craft.Wood(v, -46, -40, 46, -35, Craft.Oak, 1.6f, false, 1.4f);
        for (var i = 0; i < 5; i++)
        {
            var g = v.At(new Vector2(-32 + (i * 16), -67), MathF.Sin((t * 1.3f) + i) * 0.07f);
            var col = (i % 3) switch { 0 => Vg.Col(150, 178, 206), 1 => Vg.Col(240, 150, 120), _ => Vg.Col(196, 186, 160) };
            g.Line(0, 0, 0, 6, Cord, 1.6f);
            g.Fan(new Vector2(0, 7), new Vector2[] { new(-6, 3), new(0, 7), new(6, 3), new(3, 11), new(-3, 11) }, Vg.Darken(col, 0.12f), Craft.L, 1.1f);
            g.Fan(new Vector2(0, 19), Craft.Soft(new(-2, 9), new(-6, 17), new(-4.4f, 26), new(0, 30), new(4.4f, 26), new(6, 17), new(2, 9)), col, Craft.L, 1.4f);
            g.Curve(-3.4f, 24, 0, 21, 3.4f, 24, Vg.Darken(col, 0.4f), 1);
            g.Circle(-1.8f, 26, 1, Craft.L);
            g.Curve(-3, 14, -4, 18, -3, 22, Vg.Lighten(col, 0.6f), 1.2f);
        }

        Net(v, -40, 40, -33, -6, t);
        SealLights(dl);
    }

    public static void HarborCrates(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        v.Ellipse(2, 3, 50, 9, Vg.Col(96, 66, 44, 74));
        void Crate(float x, float y, float w, float h, uint col)
        {
            Craft.Wood(v, x - w, y - h, x + w, y, col, 1.4f, false, 1.7f);
            foreach (var k in new[] { -1, 1 })
                Craft.Wood(v, x + (k * (w - 4)) - 3, y - h, x + (k * (w - 4)) + 3, y, Vg.Lighten(col, 0.14f), 1, true, 1.1f);
            v.Line(x - w + 7, y - 2, x + w - 7, y - h + 2, Craft.L, 5);
            v.Line(x - w + 7, y - 2, x + w - 7, y - h + 2, Vg.Lighten(col, 0.14f), 3);
        }

        Crate(-22, 2, 21, 32, Craft.Oak);
        Crate(-16, -30, 17, 25, Vg.Col(206, 156, 104));

        // Una nasa con una langosta curiosa.
        v.Fan(new Vector2(25, -14), Craft.Soft(new(3, 4), new(3, -18), new(25, -36), new(47, -18), new(47, 4)), Vg.Col(120, 84, 62, 120), Craft.L, 2);
        var lob = v.At(new Vector2(25, -9 + (MathF.Sin(t * 1.4f) * 1)));
        var shell = Vg.Col(226, 88, 72);
        lob.Ellipse(0, 0, 8, 7, shell, Craft.L, 1.4f);
        foreach (var s in new[] { -1, 1 })
        {
            lob.Ellipse(s * 11, -5, 4.4f, 3.4f, shell, Craft.L, 1.2f);
            lob.Circle(s * 3, -7, 2.2f, Craft.White, Craft.L, 0.9f);
            lob.Circle(s * 3, -7, 1, Craft.L);
            lob.Curve(s * 2, -8, s * 6, -18, s * 12, -17 + MathF.Sin((t * 3) + s), Craft.L, 1.2f);
        }

        for (var i = 0; i < 6; i++)
            v.Curve(5 + (i * 8), 4, 8 + (i * 7), -20, 25, -36, Cord, 1.6f);
        for (var i = 0; i < 3; i++)
            v.Curve(3, -2 - (i * 9), 25, -5 - (i * 11), 47, -2 - (i * 9), Cord, 1.6f);

        // Una gaviota que vigila desde arriba.
        BoatPainter.Gull(v.At(new Vector2(-16, -55), 0, 0.8f), t, false, false);
        SealLights(dl);
    }

    public static void HarborFire(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);

        // Troncos para sentarse, a los lados.
        foreach (var s in new[] { -1, 1 })
        {
            var g = v.At(new Vector2(s * 62, -4), s * 0.08f);
            g.Ellipse(2, 5, 27, 5, Vg.Col(96, 66, 44, 74));
            Craft.Wood(g, -25, -12, 25, 4, Vg.Col(150, 104, 70), 6, false, 1.7f);
            g.Ellipse(s * -24, -4, 5, 8, Vg.Col(226, 186, 134), Craft.L, 1.4f);
            g.Ellipse(s * -24, -4, 2.6f, 4.4f, 0, Vg.Col(166, 116, 76), 1);
        }

        v.Ellipse(1, 3, 32, 9, Vg.Col(96, 66, 44, 74));
        v.Ellipse(0, 0, 25, 8, Vg.Col(78, 62, 64));
        for (var i = 0; i < 11; i++)
        {
            var (sn, cs) = MathF.SinCos(i * MathF.Tau / 11);
            if (sn > 0.2f)
                continue;
            Stone(cs * 27, sn * 8.4f, i);
        }

        foreach (var (a, k) in new[] { (0.5f, 0), (-0.5f, 1), (0.06f, 2) })
        {
            var g = v.At(new Vector2(0, -3), a);
            Craft.Wood(g, -19, -4, 19, 3, k == 2 ? Vg.Col(120, 78, 56) : Vg.Col(140, 92, 64), 3, false, 1.5f);
        }

        v.Soft(0, -18, 50, 40, Vg.Col(255, 150, 60), 0.4f + (0.06f * MathF.Sin(t * 9)), 0.1f);
        Craft.Flame(v, -8, -4, 15, 30, t, 1);
        Craft.Flame(v, 9, -4, 14, 26, t, 2);
        Craft.Flame(v, 0, -2, 20, 44, t, 3);
        for (var i = 0; i < 7; i++)
        {
            var f = ((t * 0.42f) + (i / 7f)) % 1;
            v.Circle((MathF.Sin((f * 8) + (i * 2)) * 14), -30 - (f * 52), 1.8f * (1 - f), Vg.Col(255, 206, 96, (int)(255 * (1 - f))));
        }

        // Dos pescaditos y una nuez, asándose.
        foreach (var (s, k) in new[] { (-1, 0), (1, 1) })
        {
            v.Line(s * 33, 3, s * 17, -36, Craft.L, 3.4f);
            v.Line(s * 33, 3, s * 17, -36, Craft.Oak, 1.8f);
            var g = v.At(new Vector2(s * 20, -29), s * -0.4f);
            var col = k == 0 ? Vg.Col(236, 164, 96) : Vg.Col(222, 132, 92);
            g.Fan(new Vector2(0, 9), new Vector2[] { new(-5, 14), new(0, 9), new(5, 14) }, Vg.Darken(col, 0.2f), Craft.L, 1);
            g.Fan(Vector2.Zero, Craft.Soft(new(-1, 10), new(-5.4f, 1), new(0, -11), new(5.4f, 1), new(1, 10)), col, Craft.L, 1.4f);
            for (var i = 0; i < 3; i++)
                g.Line(-3.4f, -3 + (i * 4), 3.4f, -5 + (i * 4), Vg.Col(130, 72, 46), 1.1f);
        }

        for (var i = 0; i < 11; i++)
        {
            var (sn, cs) = MathF.SinCos(i * MathF.Tau / 11);
            if (sn > 0.2f)
                Stone(cs * 27, sn * 8.4f, i);
        }

        Shine(v, 0, -16, 46, Vg.Col(255, 160, 80));
        SealLights(dl);

        void Stone(float x, float y, int i)
        {
            var col = Vg.Mix(Vg.Col(150, 144, 154), Vg.Col(190, 178, 170), Rnd(i, 151));
            v.Ellipse(x, y - 2, 7.6f, 5.6f, col, Ink(col), 1.4f);
            v.Ellipse(x - 2, y - 4, 2.6f, 1.3f, Vg.Lighten(col, 0.5f));
        }
    }

    /// <summary>El tablón donde el marinero cuelga lo que necesita.</summary>
    public static void HarborBoard(ImDrawListPtr dl, TownCam cam, Vector2 at, IReadOnlyList<SeaRequest>? asks, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        v.Ellipse(2, 2, 42, 7, Vg.Col(96, 66, 44, 74));
        foreach (var x in new[] { -31f, 31f })
            Craft.Wood(v, x - 4, -80, x + 4, 2, Craft.Walnut, 1.6f, true, 1.5f);
        Craft.Wood(v, -38, -78, 38, -24, Craft.Oak, 2, false, 1.9f);
        Craft.Round(v, -34, -74, 34, -28, 1.4f, Vg.Col(222, 178, 124), Vg.Darken(Craft.Oak, 0.4f), 1.2f);

        // Un tejadillo con cuerda y una concha.
        v.Poly(new Vector2[] { new(-46, -78), new(46, -78), new(38, -94), new(-38, -94) }, Vg.Col(76, 140, 180), Craft.L, 1.9f);
        for (var i = 0; i < 9; i++)
            v.Line(-41 + (i * 10.2f), -78.6f, -34 + (i * 8.5f), -93, Vg.Col(48, 98, 136), 1.2f);
        v.Line(-40, -91.6f, 36, -91.6f, Vg.Col(170, 214, 234), 1.6f);
        Trinket(v.At(new Vector2(0, -94)), 8, 0, Vg.Col(255, 206, 190));

        for (var i = 0; i < 3; i++)
        {
            var g = v.At(new Vector2(-22 + (i * 22), -52), (i - 1) * -0.06f);
            var done = asks == null || i >= asks.Count;
            if (done)
            {
                g.Circle(0, -12, 1.6f, Vg.Col(120, 80, 64));
                continue;
            }

            Craft.Round(g, -9, -15, 9, 15, 0.8f, Vg.Col(255, 250, 232), Vg.Col(150, 110, 84), 1.2f);
            if (SeaCatalog.Get(asks![i].Fish) is { } fish)
                FishPainter.Draw(g.At(new Vector2(0, -2), 0, 0.17f), fish, t, 0);
            g.Line(-5, 8, 5, 8, Vg.Col(170, 140, 120), 1);
            g.Line(-5, 11, 2, 11, Vg.Col(170, 140, 120), 1);
            g.Circle(0, -13, 2.2f, i == 1 ? Vg.Col(76, 150, 206) : Vg.Col(226, 76, 82), Craft.L, 0.8f);
        }

        SealLights(dl);
    }

    /// <summary>El cesto de materiales del día: lleno si aún se puede comprar.</summary>
    public static void HarborBasket(ImDrawListPtr dl, TownCam cam, Vector2 at, bool full, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        MaterialBasket(v, full, t);
        SealLights(dl);
    }

    internal static void MaterialBasket(Vg v, bool full, float t)
    {
        var wicker = Vg.Col(214, 158, 96);
        v.Ellipse(2, 1, 32, 7, Vg.Col(96, 66, 44, 74));
        v.Ellipse(0, -25, 28, 8, Vg.Darken(wicker, 0.45f), Craft.L, 1.8f);
        if (full)
        {
            // Ramas, plumas, piedras y conchas asomando.
            foreach (var (x, a) in new[] { (-14f, -0.4f), (-6f, -0.1f), (10f, 0.36f) })
            {
                var g = v.At(new Vector2(x, -22), a);
                g.Line(0, 0, 0, -30, Craft.L, 5);
                g.Line(0, 0, 0, -30, Vg.Col(156, 106, 70), 3);
                g.Line(0, -16, 7, -24, Vg.Col(156, 106, 70), 2.2f);
                g.Ellipse(7, -26, 3.4f, 2, Vg.Col(120, 184, 96), Craft.L, 0.9f);
            }

            MogPainter.Feather(v, new Vector2(4, -24), new Vector2(17, -58 + MathF.Sin(t * 1.6f)), 6, Vg.Col(130, 190, 240), Craft.L, 1.3f);
            MogPainter.Feather(v, new Vector2(-10, -24), new Vector2(-22, -52), 5, Vg.Col(255, 250, 244), Craft.L, 1.3f);
            var stone = Vg.Col(168, 162, 176);
            v.Fan(new Vector2(-14, -29), Craft.Soft(new(-23, -25), new(-20, -36), new(-10, -37), new(-4, -25)), stone, Craft.L, 1.5f);
            v.Curve(-19, -33, -16, -35, -11, -34.6f, Vg.Lighten(stone, 0.6f), 1.6f);
            Trinket(v.At(new Vector2(13, -30), 0.24f), 9, 0, Vg.Col(255, 196, 186));
            Trinket(v.At(new Vector2(1, -29)), 6, 2, Vg.Col(204, 232, 240));
            var a2 = MathF.Max(0, MathF.Sin(t * 2.2f));
            v.Star(20, -42, 4 * a2, Vg.Col(255, 246, 190), t);
        }

        // El trenzado.
        for (var j = 0; j < 5; j++)
        {
            var y = -21 + (j * 5f);
            var half = 27 - (j * 1.8f);
            var n = 9;
            for (var i = 0; i < n; i++)
            {
                var x = -half + ((i + 0.5f) * half * 2 / n);
                var dip = (1 - MathF.Pow(x / half, 2)) * 5;
                var col = (i + j) % 2 == 0 ? wicker : Vg.Darken(wicker, 0.2f);
                Craft.Round(v, x - (half / n) - 0.6f, y + dip - 3.2f, x + (half / n) + 0.6f, y + dip + 3, 2.2f, Vg.Darken(col, MathF.Max(0, x / half) * 0.18f), Vg.Darken(wicker, 0.5f), 1);
            }
        }

        for (var i = 0; i < 16; i++)
        {
            var (x, x2) = (-28 + (i * 3.5f), -24.5f + (i * 3.5f));
            float Y(float q) => -25 + (MathF.Sqrt(MathF.Max(0, 1 - (q * q / 784))) * 8);
            v.Line(x, Y(x), x2, Y(x2), Craft.L, 6.4f);
        }

        for (var i = 0; i < 16; i++)
        {
            var (x, x2) = (-28 + (i * 3.5f), -24.5f + (i * 3.5f));
            float Y(float q) => -25 + (MathF.Sqrt(MathF.Max(0, 1 - (q * q / 784))) * 8);
            v.Line(x, Y(x), x2, Y(x2), i % 2 == 0 ? Vg.Lighten(wicker, 0.2f) : wicker, 4.2f);
        }

        foreach (var s in new[] { -1, 1 })
            v.Arc(s * 28, -23, 6, 7, s < 0 ? 1.2f : -1.9f, s < 0 ? 5 : 1.9f, Vg.Darken(wicker, 0.2f), 3.4f);
        MogPainter.Ribbon(v, 0, -9, 0.9f, Vg.Col(76, 150, 206), Craft.L, false);
    }

    // ---------------- La cabaña por dentro ----------------

    private static void CabinInside(Ctx c, TownRoom r)
    {
        Shell(c, r.Width, Vg.Col(176, 132, 96), Wallpaper.Planks, 0, Vg.Col(168, 116, 78), 0, Vg.Col(122, 80, 58));
        var v = c.Vg;

        // Ojos de buey por los que se ve el mar.
        foreach (var x in new[] { 500f })
        {
            var g = Stand(c, x, 100);
            g.Circle(0, 0, 36, Craft.Gold, Craft.L, 2.4f);
            var sky = Vg.Mix(Vg.Col(50, 58, 112), Vg.Col(170, 220, 244), c.Day);
            g.Circle(0, 0, 27, sky, Vg.Darken(Craft.Gold, 0.5f), 2);
            for (var i = 0; i < 9; i++)
            {
                var y = 4 + (i * 2.5f);
                var half = MathF.Sqrt(MathF.Max(0, (26 * 26) - (y * y)));
                g.Line(-half, y, half, y, Vg.Mix(Vg.Col(34, 60, 120), Vg.Col(70, 164, 206), c.Day), 3);
            }

            for (var i = 0; i < 4; i++)
                g.Curve(-16 + (i * 9), 9 + (i % 2 * 6), -12 + (i * 9), 6 + (i % 2 * 6) + MathF.Sin((c.T * 1.5f) + i), -8 + (i * 9), 9 + (i % 2 * 6), Vg.Col(255, 255, 255, 180), 1.6f);
            if (c.Night > 0.5f)
                g.Circle(9, -11, 5, Vg.Col(255, 244, 206));
            else
                g.Ellipse(-7 + (MathF.Sin(c.T * 0.2f) * 8), -11, 9, 3.6f, Craft.White);
            for (var i = 0; i < 8; i++)
            {
                var (sn, cs) = MathF.SinCos((i * MathF.Tau / 8) + 0.4f);
                g.Circle(cs * 31.6f, sn * 31.6f, 2.2f, Vg.Darken(Craft.Gold, 0.3f), Craft.L, 0.9f);
            }

            g.Arc(0, 0, 21, 21, 3.4f, 4.6f, Vg.Col(255, 255, 255, 170), 3);
        }

        // Los aparejos: cañas, arpón y carrete sobre un panel.
        var gear = Stand(c, 112, 0);
        foreach (var (y, k) in new[] { (96f, 0), (176f, 1) })
            Craft.Wood(gear, -78, y, 78, y + 9, k == 0 ? Craft.Walnut : Vg.Lighten(Craft.Walnut, 0.08f), 2, false, 1.7f);
        for (var i = 0; i < 4; i++)
        {
            var x = -60 + (i * 30f);
            foreach (var y in new[] { 100f, 180f })
                gear.Arc(x, y, 5, 5, 0, MathF.PI, Craft.Gold, 2.6f);
            if (i == 2)
            {
                // El arpón.
                gear.Line(x, 226, x, 66, Craft.L, 6);
                gear.Line(x, 226, x, 66, Craft.Oak, 3.8f);
                gear.Poly(new Vector2[] { new(x, 34), new(x + 8, 60), new(x + 2.4f, 57), new(x + 2.4f, 70), new(x - 2.4f, 70), new(x - 2.4f, 57), new(x - 8, 60) }, Vg.Col(200, 210, 226), Craft.L, 1.6f);
                gear.Line(x - 1, 42, x - 1, 66, Craft.White, 1.2f);
                for (var j = 0; j < 4; j++)
                    gear.Line(x - 4, 76 + (j * 3), x + 4, 78 + (j * 3), Vg.Col(222, 84, 84), 2);
                gear.Curve(x, 220, x + 16, 200, x + 6, 176, Cord, 2);
                continue;
            }

            var tint = i switch { 0 => Vg.Col(206, 88, 84), 1 => Vg.Col(76, 140, 196), _ => Vg.Col(116, 176, 104) };
            gear.Stroke(x, 228, x + 1, 130, x + 4, 28, Craft.L, 6.4f, 0.3f);
            gear.Stroke(x, 228, x + 1, 130, x + 4, 28, tint, 4.2f, 0.3f);
            gear.Line(x - 0.6f, 216, x, 150, Vg.Lighten(tint, 0.5f), 1);
            Craft.Round(gear, x - 3.6f, 196, x + 3.6f, 226, 1.6f, Vg.Col(222, 176, 124), Craft.L, 1.3f);
            gear.Circle(x + 7, 190, 7, Vg.Col(196, 202, 220), Craft.L, 1.6f);
            gear.Circle(x + 7, 190, 2.6f, Craft.Gold, Craft.L, 0.9f);
            gear.Curve(x + 4, 30, x + 15, 90, x + 8, 160, Vg.Col(255, 255, 255, 160), 0.9f);
        }

        // El banner: tela grande entre dos anclas, con cuerda y conchas.
        Banner(c, 340, 40, Loc.T("sea.banner"));

        // La balda con el barco en su botella y la caracola.
        var s = Shelf(c, 600, 86, 68, Craft.Walnut);
        ShipInBottle(s.At(new Vector2(-24, -17)), c.T);
        Trinket(s.At(new Vector2(26, -12)), 11, 0, Vg.Col(255, 206, 190));
        Lamp(s.At(new Vector2(50, 0)), c.T);
        Shine(s, 50, -14, 26, Warm);

        // Una red en la esquina del techo.
        Net(v, 520, 706, 6, 60, c.T);

        // La mesa del marinero con su carta náutica, el sextante y un tazón.
        var d = Stand(c, 470, 262);
        d.Ellipse(0, 3, 84, 8, Vg.Col(30, 20, 40, 80));
        foreach (var x in new[] { -62f, 62f })
            Craft.Leg(d, x, -38, 2, 9, Craft.Walnut);
        Craft.Wood(d, -76, -46, 76, -36, Craft.Oak, 2, false, 1.9f);
        d.Poly(new Vector2[] { new(-54, -47), new(16, -47), new(24, -41), new(-60, -41) }, Vg.Col(250, 232, 190), Vg.Col(160, 116, 84), 1.4f);
        d.Curve(-48, -44, -30, -48, -8, -43, Vg.Col(76, 140, 190), 1.6f);
        d.Line(8, -46, 14, -42, Vg.Col(222, 72, 72), 1.8f);
        d.Line(14, -46, 8, -42, Vg.Col(222, 72, 72), 1.8f);
        Craft.Cup(d, 46, -46, 1.1f, Vg.Col(76, 140, 190));

        // La litera, con su manta de punto y un arcón debajo.
        var bed = Stand(c, 616, 292);
        bed.Ellipse(0, 4, 92, 9, Vg.Col(30, 20, 40, 84));
        foreach (var x in new[] { -78f, 78f })
            Craft.Wood(bed, x - 5, -132, x + 5, 2, Craft.Walnut, 2, true, 1.7f);
        Craft.Wood(bed, -80, -30, 80, -16, Craft.Oak, 2, false, 1.8f);
        Craft.Pillow(bed, -52, -48, 38, 20, Craft.White, Vg.Col(190, 206, 226));
        Craft.Quilt(bed, -34, 74, -52, -20, Vg.Col(70, 128, 180), Vg.Col(255, 246, 226), 1);
        Craft.Wood(bed, -80, -112, 80, -100, Craft.Oak, 2, false, 1.8f);
        Craft.Quilt(bed, -72, 72, -126, -92, Vg.Col(206, 84, 82), Vg.Col(255, 240, 214), 2);
        for (var i = 0; i < 4; i++)
            bed.Line(70, -96 + (i * 17), 86, -96 + (i * 17), Craft.Walnut, 3.4f);
        Craft.Wood(bed, -34, -14, 30, 4, Vg.Col(150, 100, 66), 2, false, 1.6f);
        Craft.Block(bed, -7, -9, 3, 0, 1.4f, Craft.Gold, 1.2f);

        // La estufa de hierro, con su puchero.
        var stove = Stand(c, 214, 262);
        stove.Ellipse(0, 3, 32, 6, Vg.Col(30, 20, 40, 84));
        var iron = Vg.Col(84, 82, 102);
        stove.Line(14, -66, 14, -270, Craft.L, 13);
        stove.Line(14, -66, 14, -270, iron, 9.4f);
        stove.Line(11.4f, -66, 11.4f, -270, Vg.Lighten(iron, 0.4f), 2);
        Craft.Block(stove, -26, -58, 26, -4, 6, iron, 2);
        Craft.Block(stove, -31, -66, 31, -57, 3, Vg.Lighten(iron, 0.14f), 1.8f);
        Craft.Round(stove, -15, -46, 15, -18, 4, Vg.Col(255, 140, 60), Craft.L, 1.8f);
        Craft.Flame(stove, -5, -18, 12, 22, c.T, 1);
        Craft.Flame(stove, 6, -18, 10, 18, c.T, 2);
        for (var i = 0; i < 4; i++)
            stove.Line(-10 + (i * 6.8f), -46, -10 + (i * 6.8f), -18, iron, 2.4f);
        Craft.Pot(stove, -8, -66, 15, 12, 18, Vg.Col(206, 96, 80));
        Smoke(stove, -8, -88, c.T, 0.6f);
        Shine(stove, 0, -30, 34, Vg.Col(255, 150, 70));

        Carpet(c, 356, 352, 150, 25, Vg.Col(56, 108, 156), Vg.Col(250, 240, 214));
        Barrel(new Ctx(c, c.P(36, 300), 1.2f), 0, 0);
        Lifebuoy(Stand(c, 36, 60), 24);
    }

    /// <summary>Una tela colgada de una barra, con un corazón de cuerda a cada lado y su letrero.</summary>
    private static void Banner(Ctx c, float x, float y, string text)
    {
        var v = Stand(c, x, y);
        var cloth = Vg.Col(40, 84, 140);
        var gold = Craft.Gold;
        const float half = 88;
        v.Line(-half - 12, 0, half + 12, 0, Craft.L, 7);
        v.Line(-half - 12, 0, half + 12, 0, Craft.Oak, 4.6f);
        Craft.Knob(v, -half - 13, 0, 5, gold);
        Craft.Knob(v, half + 13, 0, 5, gold);

        const int cols = 21, rows = 6;
        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> tone = stackalloc uint[cols * rows];
        Vector2 On(float a, float b) => new(-half + (a * half * 2) + (MathF.Sin((c.T * 0.8f) + (b * 2)) * b), 3 + (b * 62) + (MathF.Sin((a * MathF.PI * 4) + (c.T * 0.7f)) * b * 1.6f));
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < cols; i++)
            {
                var (a, b) = (i / (cols - 1f), j / (rows - 1f));
                pts[(j * cols) + i] = On(a, b);
                var k = (MathF.Sin((a * MathF.PI * 8) + 0.6f) * 0.08f) + 0.06f - (b * 0.1f);
                tone[(j * cols) + i] = k > 0 ? Vg.Lighten(cloth, k) : Vg.Darken(cloth, -k);
            }
        }

        // El remate de picos va detrás.
        for (var i = 0; i < 9; i++)
        {
            var (p, q) = (On(i / 9f, 1), On((i + 1) / 9f, 1));
            v.Tri(p.X, p.Y - 1, q.X, q.Y - 1, (p.X + q.X) / 2, p.Y + 13, i % 2 == 0 ? cloth : Vg.Lighten(cloth, 0.16f), Vg.Darken(cloth, 0.5f), 1.4f);
            v.Circle((p.X + q.X) / 2, p.Y + 14, 2.4f, gold, Craft.L, 0.9f);
        }

        v.Sheet(cols, rows, pts, tone);
        Span<Vector2> edge = stackalloc Vector2[42];
        for (var i = 0; i < 21; i++)
        {
            edge[i] = On(i / 20f, 0);
            edge[41 - i] = On(i / 20f, 1);
        }

        v.Outline(edge, Vg.Darken(cloth, 0.6f), 1.8f);
        for (var i = 0; i < 20; i++)
        {
            foreach (var b in new[] { 0.1f, 0.9f })
            {
                var (p, q) = (On((i + 0.2f) / 20f, b), On((i + 0.9f) / 20f, b));
                v.Line(p.X, p.Y, q.X, q.Y, gold, 1.6f);
            }
        }

        // Las letras, bordadas en hilo claro.
        var px = v.Scale;
        var size = 21f;
        var wide = ImGui.CalcTextSize(text).X / ImGui.GetFontSize() * size;
        if (wide > (half * 2) - 26)
        {
            size *= ((half * 2) - 26) / wide;
            wide = (half * 2) - 26;
        }

        var ty = 34 - (size * 0.56f);
        foreach (var (dx, dy) in new[] { (-0.9f, 0f), (0.9f, 0f), (0f, -0.9f), (0f, 1.3f) })
            v.Text((-wide / 2) + dx, ty + dy, text, Vg.Col(22, 46, 84), size);
        v.Text(-wide / 2, ty, text, Vg.Col(255, 246, 222), size);

        // Olas bordadas por debajo y un corazón a cada lado, arriba.
        for (var i = 0; i < 10; i++)
            v.Curve(-50 + (i * 10), 51, -45 + (i * 10), 46.4f, -40 + (i * 10), 51, Vg.Col(130, 200, 230), 1.7f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Heart(s * 66, 51, 5.4f, Vg.Col(240, 92, 112));
            v.Ellipse((s * 66) - 1.8f, 49.4f, 1.3f, 0.8f, Vg.Col(255, 214, 222));
        }

        BoatPainter.Anchor(v.At(new Vector2(0, 18.4f), 0, 0.42f));
    }

    private static void ShipInBottle(Vg v, float t)
    {
        Craft.Wood(v, -26, 11, 26, 16, Craft.Oak, 1.4f, false, 1.2f);
        v.Ellipse(0, 0, 27, 12.4f, Vg.Col(206, 236, 244, 150), Vg.Col(80, 124, 150), 1.7f);
        for (var i = 0; i < 5; i++)
            v.Line(-21 + (i * 1.6f), 5 + (i * 1.3f), 21 - (i * 1.6f), 5 + (i * 1.3f), Vg.Col(76, 152, 200), 1.8f);
        BoatPainter.Whole(v.At(new Vector2(-1, 4), 0, 0.118f), BoatLook.Plain, 4, t, 0.8f);
        Craft.Round(v, 25, -4, 34, 4, 1.4f, Vg.Col(206, 236, 244, 190), Vg.Col(80, 124, 150), 1.4f);
        Craft.Round(v, 33, -4.6f, 39, 4.6f, 1.2f, Craft.Oak, Craft.L, 1.2f);
        v.Curve(-20, -4, -10, -10, 6, -9.4f, Vg.Col(255, 255, 255, 220), 2);
    }

    private static void Lamp(Vg v, float t)
    {
        Craft.Round(v, -8, -4, 8, -1, 1, Steel, Craft.L, 1.3f);
        Craft.Round(v, -6.4f, -22, 6.4f, -4, 3, Vg.Col(255, 236, 170), Craft.L, 1.4f);
        Craft.Flame(v, 0, -5, 6, 12, t, 4);
        Craft.Round(v, -7.4f, -26, 7.4f, -21, 1.4f, Steel, Craft.L, 1.3f);
        v.Arc(0, -27, 5, 6, MathF.PI, MathF.Tau, Steel, 1.8f);
    }

    // ---------------- La caracola por dentro ----------------

    private static void ConchInside(Ctx c, TownRoom r)
    {
        Shell(c, r.Width, Vg.Col(255, 214, 200), Wallpaper.Plain, 0, Vg.Col(250, 226, 200), 1, Vg.Col(244, 170, 156));
        var v = c.Vg;

        // Las vueltas de nácar de la pared, que se cierran hacia un lado.
        for (var k = 0; k < 7; k++)
        {
            var rad = 330 - (k * 44f);
            var x = 330 + (k * 16f);
            for (var i = 0; i < 26; i++)
            {
                var (a0, a1) = (MathF.PI + (i * MathF.PI / 26), MathF.PI + ((i + 1) * MathF.PI / 26));
                var (p, q) = (new Vector2(x + (MathF.Cos(a0) * rad), 236 + (MathF.Sin(a0) * rad * 0.8f)), new Vector2(x + (MathF.Cos(a1) * rad), 236 + (MathF.Sin(a1) * rad * 0.8f)));
                if (p.Y < WallTop - 20 && q.Y < WallTop - 20)
                    continue;
                v.Line(p.X, p.Y, q.X, q.Y, Vg.WithAlpha(k % 2 == 0 ? Vg.Col(246, 150, 146) : Vg.Col(255, 246, 240), 0.5f), 13 - k);
                v.Line(p.X, p.Y + 7, q.X, q.Y + 7, Vg.WithAlpha(Vg.Col(206, 170, 240), 0.22f), 6);
            }
        }

        for (var i = 0; i < 18; i++)
        {
            var a = MathF.Max(0, MathF.Sin((c.T * 0.9f) + (i * 1.9f)));
            v.Star(((i * 0.618f) % 1) * r.Width, 20 + (Rnd(i, 161) * 170), 3 * a, Vg.Col(255, 255, 255, (int)(200 * a)), i);
        }

        // La cama de los pacientes: una almeja abierta.
        var bed = Stand(c, 112, 286);
        bed.Ellipse(0, 5, 92, 11, Vg.Col(120, 60, 70, 80));
        var pearl = Vg.Col(196, 178, 232);
        bed.Fan(new Vector2(0, -46), Craft.Soft(new(-74, -22), new(-84, -62), new(-56, -102), new(0, -116), new(56, -102), new(84, -62), new(74, -22)), pearl, Craft.L, 2.3f);
        for (var i = -4; i <= 4; i++)
        {
            bed.Curve(i * 7, -26, i * 15, -66, i * 17, -106 + (MathF.Abs(i) * 5.4f), Vg.Darken(pearl, 0.22f), 2.6f);
            bed.Curve((i * 7) + 3, -28, (i * 15) + 4, -66, (i * 17) + 4, -102 + (MathF.Abs(i) * 5.4f), Vg.Col(255, 255, 255, 130), 1.6f);
        }

        Craft.Pillow(bed, -44, -36, 44, 24, Craft.White, Vg.Col(246, 170, 180));
        Craft.Quilt(bed, -24, 74, -42, -14, Vg.Col(130, 206, 204), Vg.Col(255, 250, 240), 1);
        bed.Fan(new Vector2(0, -6), Craft.Soft(new(-86, -20), new(0, -10), new(86, -20), new(68, 4), new(0, 10), new(-68, 4)), Vg.Lighten(pearl, 0.16f), Craft.L, 2.2f);
        for (var i = -4; i <= 4; i++)
            bed.Line(i * 17, -13 + (MathF.Abs(i) * -1.4f), i * 13, 5, Vg.Darken(pearl, 0.16f), 1.8f);

        // Los estantes de tarros y vendas.
        foreach (var (y, k) in new[] { (74f, 0), (124f, 1), (174f, 2) })
        {
            var s = Shelf(c, 560, y, 64, Vg.Col(246, 190, 170));
            switch (k)
            {
                case 0:
                    Jar(s, -48, Vg.Col(130, 206, 160), 24);
                    Jar(s, -28, Vg.Col(246, 150, 170), 20);
                    Trinket(s.At(new Vector2(4, -11)), 10, 0, Vg.Col(255, 226, 180));
                    Jar(s, 32, Vg.Col(130, 176, 240), 25);
                    Jar(s, 52, Vg.Col(250, 206, 100), 19);
                    break;
                case 1:
                    for (var i = 0; i < 3; i++)
                    {
                        // Rollos de venda.
                        s.Ellipse(-46 + (i * 20), -8, 8.6f, 8, Craft.White, Vg.Col(170, 150, 166), 1.4f);
                        s.Ellipse(-46 + (i * 20), -8, 4.6f, 4.2f, 0, Vg.Col(200, 184, 196), 1.1f);
                        s.Circle(-46 + (i * 20), -8, 1.4f, Vg.Col(170, 150, 166));
                    }

                    Craft.Block(s, 16, -22, 54, -1, 3, Craft.White, 1.6f);
                    s.Heart(35, -12, 7, Vg.Col(232, 74, 92));
                    s.Arc(35, -22, 8, 5, MathF.PI, MathF.Tau, Craft.L, 2.4f);
                    break;
                default:
                    foreach (var (x, col) in new[] { (-46f, Vg.Col(240, 110, 120)), (-26f, Vg.Col(120, 190, 230)), (-6f, Vg.Col(180, 150, 236)) })
                    {
                        // Frascos de poción.
                        s.Fan(new Vector2(x, -9), Craft.Soft(new(x - 8, -3), new(x - 7, -13), new(x - 2.6f, -17), new(x + 2.6f, -17), new(x + 7, -13), new(x + 8, -3), new(x, -0.6f)), col, Craft.L, 1.4f);
                        Craft.Round(s, x - 3, -23, x + 3, -16, 1, Vg.Col(226, 240, 246), Craft.L, 1.1f);
                        Craft.Round(s, x - 3.6f, -26, x + 3.6f, -22, 1, Craft.Oak, Craft.L, 1);
                        s.Ellipse(x - 3, -10, 1.6f, 3, Vg.Col(255, 255, 255, 190));
                    }

                    PlantPot(s, 34, -1, 0.72f, Vg.Col(255, 250, 244), Vg.Col(104, 176, 120), Vg.Col(255, 150, 170));
                    break;
            }
        }

        // El cartel de los ojos y el biombo.
        Picture(c, 330, 88, 84, 74, Vg.Col(250, 236, 222), Craft.White, g =>
        {
            g.Heart(0, -18, 11, Vg.Col(232, 74, 92));
            for (var i = 0; i < 4; i++)
                MogPainter.DrawPom(g, PomShape.Round, Vg.Col(232, 84, 96), new Vector2(-24 + (i * 16), 4), 5.4f - (i * 0.9f), Craft.L, 0);
            for (var i = 0; i < 6; i++)
                g.Circle(-22 + (i * 9), 20, 2.6f - (i * 0.3f), Vg.Col(112, 78, 100));
        });
        Coral(Stand(c, 236, 262, 1.5f), Vg.Col(246, 130, 130), 4, c.T);
        Coral(Stand(c, 432, 262, 1.3f), Vg.Col(180, 150, 236), 2, c.T);
        foreach (var x in new[] { 214f, 446f })
            PearlLamp(c, x, x > 300 ? 46 : 38);
        Carpet(c, 330, 362, 150, 24, Vg.Col(130, 206, 204), Craft.White);
    }

    /// <summary>Una perla luminosa dentro de su concha, colgada del techo.</summary>
    private static void PearlLamp(Ctx c, float x, float drop)
    {
        var v = Stand(c, x, 0).At(Vector2.Zero, MathF.Sin((c.T * 0.7f) + x) * 0.03f);
        v.Line(0, 0, 0, drop, Cord, 2.4f);
        var shell = Vg.Col(255, 206, 196);
        v.Fan(new Vector2(0, drop + 9), Craft.Soft(new(-19, drop + 17), new(-15, drop + 3), new(0, drop - 3), new(15, drop + 3), new(19, drop + 17), new(0, drop + 12)), shell, Craft.L, 1.7f);
        for (var i = -2; i <= 2; i++)
            v.Line(i * 3, drop, i * 7.4f, drop + 13, Vg.Darken(shell, 0.2f), 1.4f);
        v.Soft(0, drop + 22, 34, 34, Vg.Col(255, 246, 220), 0.7f, 0.1f);
        v.Circle(0, drop + 21, 9, Vg.Col(255, 252, 244), Vg.Col(206, 170, 190), 1.5f);
        v.Ellipse(-3, drop + 18, 3, 2, Craft.White);
        Shine(v, 0, drop + 21, 26, Vg.Col(255, 236, 206));
    }

    /// <summary>El mostrador de la enfermera, por delante de ella.</summary>
    private static void ConchCounter(Ctx c, float x, float y)
    {
        var v = Counter(c, x, y, 78, Vg.Col(246, 176, 164), Vg.Col(255, 246, 236));
        Trinket(v.At(new Vector2(0, -22)), 13, 0, Vg.Col(255, 226, 214));
        Craft.Block(v, -66, -62, -34, -46, 2.4f, Craft.White, 1.6f);
        v.Heart(-50, -54, 5.4f, Vg.Col(232, 74, 92));
        Bell(v, 56, -46);
        Craft.Cup(v, 32, -46, 0.9f, Vg.Col(130, 206, 204));
        v.Line(29, -54, 26, -66, Vg.Col(240, 246, 250), 2.4f);
        v.Line(26.6f, -64, 26, -66, Vg.Col(232, 74, 92), 3);
    }
}
