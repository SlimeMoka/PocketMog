using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// Lo que acompaña a los gestos del moogle (ver <see cref="EmoteMoves"/>): lo que lleva en las manos, los dibujitos sobre la cabeza
/// (exclamación, gota, bombilla...) y los efectos alrededor (corazones, polvo, llamas, confeti...).
/// </summary>
internal static class EmoteArt
{
    private static readonly uint White = Vg.Col(255, 255, 255);
    private static readonly uint Gold = Vg.Col(250, 204, 92);
    private static readonly uint Ink = Vg.Col(78, 58, 46);

    /// <summary>Color de una luz, un pincel o un aura por su letra.</summary>
    private static uint Tint(string name)
    {
        var at = name.IndexOf(':');
        return at < 0 ? Gold : name[at + 1] switch
        {
            'r' => Vg.Col(240, 74, 78),
            'b' => Vg.Col(72, 150, 246),
            'y' => Vg.Col(255, 210, 62),
            'g' => Vg.Col(98, 206, 112),
            'v' => Vg.Col(160, 104, 236),
            'p' => Vg.Col(250, 120, 180),
            'o' => Vg.Col(255, 148, 56),
            'i' => Vg.Col(84, 92, 214),
            'k' => Vg.Col(58, 50, 66),
            _ => Vg.Col(250, 250, 255),
        };
    }

    private static string Kind(string name) => name.IndexOf(':') is var i and >= 0 ? name[..i] : name;

    private static float Rnd(int i, int s = 0)
    {
        var x = MathF.Sin((i * 127.1f) + (s * 311.7f)) * 43758.547f;
        return x - MathF.Floor(x);
    }

    /// <summary>Sube, se queda y se va: 0 a 1 a 0.</summary>
    private static float Fade(float t, float len) => t < 0 || t > len ? 0 : Math.Min(1, Math.Min(t * 8, (len - t) * 3));

    // ---------------- En las manos ----------------

    /// <summary>Lo que va por detrás de la manita (la agarra). <paramref name="hand"/>: el centro de la mano.</summary>
    public static void Prop(Vg vg, string name, Vector2 hand, int side, in MogPose pose, float time, uint line)
    {
        var h = hand + new Vector2(0, 1);
        var v = vg.At(h);
        switch (Kind(name))
        {
            case "point":
            {
                // El dedo apunta hacia fuera, siguiendo el brazo; delante de la cara, hacia arriba.
                var out_ = MathF.Abs(hand.X) > 24 ? new Vector2(side, hand.Y < -56 ? -0.8f : -0.1f) : new Vector2(0, -1);
                out_ = Vector2.Normalize(out_) * 9;
                v.Line(0, 0, out_.X, out_.Y, line, 6);
                v.Circle(out_.X, out_.Y, 3, line);
                v.Line(0, 0, out_.X, out_.Y, Vg.Col(255, 250, 244), 3.4f);
                v.Circle(out_.X, out_.Y, 1.7f, Vg.Col(255, 250, 244));
                break;
            }

            case "stick":
            {
                // Barra de luz de animador: brilla y deja estela.
                var col = Tint(name);
                var s = v.At(Vector2.Zero, (hand.X * 0.014f) + (MathF.Sin(time * 9) * 0.05f));
                s.Line(0, -6, 0, -27, Vg.WithAlpha(col, 0.22f), 15);
                s.Line(0, -6, 0, -26, Vg.WithAlpha(col, 0.3f), 9.6f);
                s.Line(0, 7, 0, -4, line, 5.4f);
                s.Line(0, 6, 0, -4, Vg.Col(70, 66, 92), 3.4f);
                s.Line(0, -5, 0, -26, Vg.Darken(col, 0.3f), 6.6f);
                s.Circle(0, -26, 3.3f, Vg.Darken(col, 0.3f));
                s.Line(0, -5, 0, -26, col, 4.6f);
                s.Circle(0, -26, 2.3f, col);
                s.Line(-0.8f, -7, -0.8f, -25, Vg.Lighten(col, 0.7f), 1.7f);
                break;
            }

            case "baton":
                v.Line(0, 3, side * -3, -20, line, 3.4f);
                v.Line(0, 3, side * -3, -20, Vg.Col(255, 250, 238), 1.7f);
                v.Circle(0, 4, 2.5f, Vg.Col(170, 70, 64), line, 1);
                break;
            case "wand":
            {
                v.Line(0, 5, side * 3, -15, line, 4.6f);
                v.Line(0, 5, side * 3, -15, Vg.Col(60, 52, 74), 2.8f);
                v.Line(side * 2.4f, -11, side * 3, -15, White, 2.8f);
                v.Star(side * 3.2f, -17, 3.4f + MathF.Sin(time * 8), Vg.Col(255, 240, 150), time);
                break;
            }

            case "quill":
            {
                var tip = new Vector2(3, 7);
                v.Line(tip.X, tip.Y, -5, -12, line, 2);
                MogPainter.Feather(v, new Vector2(0, 0), new Vector2(-9, -21), 4.6f, Vg.Col(120, 170, 232), line, 1.1f, Vg.Col(66, 104, 164));
                break;
            }

            case "broom":
            {
                var b = v.At(new Vector2(0, Math.Min(0, -39 - hand.Y)), 0.24f + (hand.X * 0.018f));
                b.Line(0, -20, 0, 26, line, 4.4f);
                b.Line(0, -20, 0, 26, Vg.Col(190, 132, 80), 2.7f);
                MogPainter.Solid(b, new Vector2(0, 33), new Vector2[] { new(-4, 24), new(4, 24), new(10, 40), new(5, 42), new(0, 41), new(-5, 42), new(-10, 40) }, Vg.Col(240, 204, 112), Vg.Col(200, 152, 66), line, 1.3f, 0.92f);
                for (var i = -2; i <= 2; i++)
                    b.Line(i * 1.3f, 27, i * 3.4f, 40, Vg.Col(182, 130, 52), 0.9f);
                b.Line(-4.6f, 26, 4.6f, 26, Vg.Col(214, 78, 74), 2.4f);
                break;
            }

            case "blade":
            {
                var b = v.At(Vector2.Zero, hand.X < -24 ? -1.1f : -0.2f);
                b.Line(0, 7, 0, -3, line, 5);
                b.Line(0, 6.4f, 0, -3, Vg.Col(76, 52, 98), 3.4f);
                b.Poly(new Vector2[] { new(-2.2f, -5), new(-2, -34), new(1.6f, -40), new(2.2f, -5) }, Vg.Col(226, 234, 248), line, 1.2f);
                b.Line(1, -6, 1, -35, Vg.Col(164, 178, 208), 1);
                b.Rect(-5, -5.6f, 5, -3, Gold, line, 1);
                b.Star(-0.4f, -14 - (18 * (0.5f + (0.5f * MathF.Sin(time * 3)))), 2.6f, White, time);
                break;
            }

            case "brush":
            {
                var col = Tint(name);
                var b = v.At(Vector2.Zero, side * -0.4f);
                b.Line(0, 8, 0, -9, line, 4);
                b.Line(0, 8, 0, -9, Vg.Col(210, 152, 92), 2.4f);
                b.Rect(-3, -13, 3, -8, Vg.Col(200, 206, 220), line, 1);
                MogPainter.Horn(b, new Vector2(-3.6f, -13), new Vector2(-6, -18), new Vector2(1, -26), new Vector2(6, -18), new Vector2(3.6f, -13), col, line, 1.2f);
                b.Ellipse(-1, -17, 1, 2.4f, Vg.WithAlpha(White, 0.6f));
                break;
            }

            case "uchiwa":
            {
                var f = v.At(Vector2.Zero, (side * 0.25f) + (MathF.Sin(time * 8) * 0.14f));
                f.Line(0, 6, 0, -8, line, 3.8f);
                f.Line(0, 6, 0, -8, Vg.Col(224, 178, 108), 2.2f);
                f.Ellipse(0, -18, 11.6f, 10.6f, Vg.Col(214, 60, 66), line, 1.4f);
                f.Ellipse(-0.4f, -18.4f, 10, 9, Vg.Col(248, 246, 240));
                f.Circle(0, -18, 5, Vg.Col(228, 74, 74));
                for (var i = -3; i <= 3; i++)
                    f.Line(0, -9, i * 3, -26, Vg.Col(200, 170, 140, 90), 0.7f);
                break;
            }

            case "fan":
            {
                // Abanico abierto.
                var f = v.At(Vector2.Zero, side * 0.35f);
                Span<Vector2> pts = stackalloc Vector2[13];
                pts[0] = new Vector2(0, 3);
                for (var i = 0; i < 12; i++)
                {
                    var a = -MathF.PI + 0.35f + (i * (MathF.PI - 0.7f) / 11);
                    pts[i + 1] = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 19;
                }

                f.Fan(new Vector2(0, -5), pts, Vg.Col(244, 150, 184), line, 1.4f);
                for (var i = 0; i < 6; i++)
                    f.Line(0, 3, pts[1 + (i * 2)].X, pts[1 + (i * 2)].Y, i % 2 == 0 ? Vg.Col(255, 214, 226) : Vg.Col(206, 96, 140), 1.1f);
                f.Outline(pts[1..], Gold, 2, false);
                MogPainter.Blossom(f, -5, -11, 3, White, Gold, Vg.WithAlpha(line, 0.5f));
                MogPainter.Blossom(f, 6, -12, 2.4f, White, Gold, Vg.WithAlpha(line, 0.5f));
                break;
            }

            case "gift":
                Craft.Block(v, -14, -9, 2, 6, 1.6f, Vg.Col(246, 124, 150), 1.3f, false);
                v.Rect(-7.4f, -9, -4.4f, 6, Vg.Col(255, 230, 130), line, 0.8f);
                MogPainter.Ribbon(v, -6, -10, 0.5f, Vg.Col(255, 222, 110), line, false);
                break;
            case "books":
                for (var i = 0; i < 4; i++)
                {
                    uint[] cols = { Vg.Col(206, 82, 76), Vg.Col(86, 142, 206), Vg.Col(120, 178, 98), Vg.Col(222, 172, 78) };
                    var y = 2 - (i * 6);
                    var x = -11 + (MathF.Sin((i * 2.1f) + 1) * 1.6f) + (MathF.Sin((time * 3) + (i * 0.4f)) * i * 0.4f);
                    v.Rect(x - 12, y - 6, x + 12, y, cols[i], line, 1.3f);
                    v.Rect(x + 6, y - 5, x + 12, y - 1, Vg.Col(255, 250, 232), line, 0.7f);
                    v.Line(x - 9, y - 5, x - 9, y - 1, Vg.Lighten(cols[i], 0.5f), 1.2f);
                }

                break;
            case "can":
                GardenPainter.WateringCan(v.At(new Vector2(-3, 7.4f), 0, 0.86f), -0.42f + (MathF.Sin(time * 3) * 0.05f));
                break;
            case "pan":
                v.Line(0, 1, -13, 3, line, 5);
                v.Line(0, 1, -13, 3, Vg.Col(120, 82, 60), 3.2f);
                v.Ellipse(-22, 4, 12, 4.6f, Vg.Col(58, 56, 68), line, 1.4f);
                v.Ellipse(-22, 3, 10, 3.2f, Vg.Col(88, 86, 102));
                if (pose.Fx != "eggflip" || pose.FxTime > 0.62f)
                    FriedEgg(v.At(new Vector2(-22, 2.4f)));
                break;
            case "sign":
                v.Line(0, 10, 0, -10, line, 4);
                v.Line(0, 10, 0, -10, Vg.Col(200, 146, 92), 2.4f);
                Craft.Block(v, -14, -34, 14, -10, 2, Vg.Col(255, 250, 236), 1.5f, false);
                ItemPainter.MogFace(v.At(new Vector2(0, -21)), 0.42f, Vg.Col(232, 74, 70), true);
                break;
            case "ear":
            {
                // Orejas de conejo: con las manos sobre la cabeza.
                var e = v.At(Vector2.Zero, side * (0.12f + (MathF.Sin(time * 10) * 0.12f)));
                MogPainter.Horn(e, new Vector2(-5.4f, 2), new Vector2(-9, -16), new Vector2(side * 2, -28), new Vector2(9, -16), new Vector2(5.4f, 2), Vg.Col(255, 252, 248), line, 1.5f);
                MogPainter.Horn(e, new Vector2(-2.6f, -2), new Vector2(-5, -14), new Vector2(side * 1.4f, -23), new Vector2(5, -14), new Vector2(2.6f, -2), Vg.Col(250, 178, 192));
                break;
            }
        }
    }

    /// <summary>Lo que va por delante de la manita.</summary>
    public static void PropFront(Vg vg, string name, Vector2 hand, int side, in MogPose pose, float time, uint line)
    {
        var v = vg.At(hand + new Vector2(0, 1));
        var paw = Vg.Col(255, 250, 244);
        var bite = pose.Chew > 0 ? 1 : 0;
        switch (Kind(name))
        {
            case "thumb":
                v.Line(0, -3, 0, -9.6f, line, 6.4f);
                v.Circle(0, -9.6f, 3.2f, line);
                v.Line(0, -2, 0, -9.6f, paw, 3.8f);
                v.Circle(0, -9.6f, 1.9f, paw);
                break;
            case "quotes":
                foreach (var x in new[] { -2.8f, 2.8f })
                {
                    v.Line(x * 0.6f, -3, x, -9.4f, line, 4.4f);
                    v.Circle(x, -9.4f, 2.2f, line);
                    v.Line(x * 0.6f, -3, x, -9.4f, paw, 2.4f);
                    v.Circle(x, -9.4f, 1.2f, paw);
                }

                break;
            case "claw":
                for (var i = -1; i <= 1; i++)
                    MogPainter.Horn(v, new Vector2((i * 3.6f) - 1.5f, 3), new Vector2((i * 3.6f) - 1.4f, 7), new Vector2(i * 3.6f, 9.4f), new Vector2((i * 3.6f) + 1.4f, 7), new Vector2((i * 3.6f) + 1.5f, 3), White, line, 1);
                break;
            case "onigiri":
            {
                var f = v.At(new Vector2(-1, -6));
                MogPainter.Solid(f, new Vector2(0, 0), Craft.Soft(new Vector2(0, -9), new(8, 4), new(5, 7), new(-5, 7), new(-8, 4)), Vg.Col(255, 254, 248), Vg.Col(222, 216, 208), line, 1.3f, 0.9f);
                f.Rect(-3.6f, 1, 3.6f, 7.4f, Vg.Col(52, 72, 60), line, 0.9f);
                f.Circle(0, -3.4f, 1.5f, Vg.Col(230, 92, 92));
                break;
            }

            case "apple":
            {
                var f = v.At(new Vector2(-1, -6));
                f.Circle(0, 0, 7.2f, Vg.Col(196, 46, 52), line, 1.3f);
                f.Circle(-0.7f, -0.7f, 5.8f, Vg.Col(236, 78, 74));
                f.Ellipse(-2.8f, -2.8f, 1.6f, 1.2f, Vg.WithAlpha(White, 0.8f));
                f.Curve(0, -6, 0.4f, -9, 2, -10, line, 1.6f);
                MogPainter.Feather(f, new Vector2(1, -8), new Vector2(7, -11), 2, Vg.Col(120, 190, 90), line, 0.8f);
                if (bite == 1)
                {
                    f.Circle(5.4f, 0.4f, 3.4f, Vg.Col(255, 246, 214));
                    f.Circle(4.4f, -2.6f, 2, Vg.Col(255, 246, 214));
                }

                break;
            }

            case "choco":
            {
                var f = v.At(new Vector2(-1, -7), 0.12f);
                f.Rect(-6, -8 + (bite * 3), 6, 5, Vg.Col(112, 66, 44), line, 1.3f);
                for (var i = 0; i < 2; i++)
                {
                    for (var j = 0; j < 2; j++)
                        f.Rect(-5 + (i * 5.4f), -6.6f + (j * 5.4f) + (bite * (1 - j) * 3), -0.6f + (i * 5.4f), -2 + (j * 5.4f), Vg.Col(146, 92, 62));
                }

                f.Rect(-6.6f, 2, 6.6f, 8, Vg.Col(236, 92, 116), line, 1.1f);
                f.Heart(0, 5, 2, White);
                break;
            }

            case "egg":
            {
                var f = v.At(new Vector2(-1, -6));
                MogPainter.Solid(f, new Vector2(0, 0), Craft.Soft(new Vector2(0, -9), new(5.6f, -3), new(6, 3), new(0, 7), new(-6, 3), new(-5.6f, -3)), Vg.Col(255, 250, 240), Vg.Col(226, 214, 200), line, 1.3f, 0.9f);
                if (bite == 1)
                {
                    f.Ellipse(0, -5.4f, 4.6f, 3, Vg.Col(255, 254, 250), line, 0.9f);
                    f.Circle(0, -5.2f, 2, Vg.Col(255, 196, 70));
                }

                break;
            }

            case "cookie":
            {
                // Galleta de calabaza.
                var f = v.At(new Vector2(-1, -6));
                foreach (var x in new[] { -4.4f, 4.4f, 0f })
                    f.Ellipse(x, 0, 4.4f, 6.4f, Vg.Col(246, 158, 66), line, 1.2f);
                f.Ellipse(0, 0, 4, 5.8f, Vg.Col(255, 178, 88));
                f.Line(0, -6, 1.4f, -9, Vg.Col(98, 150, 74), 2.4f);
                f.Tri(-4.6f, -0.6f, -1.8f, -0.6f, -3.2f, -3, Ink);
                f.Tri(4.6f, -0.6f, 1.8f, -0.6f, 3.2f, -3, Ink);
                f.Curve(-4, 1.8f, 0, 5, 4, 1.8f, Ink, 1.3f);
                break;
            }

            case "pizza":
            {
                var f = v.At(new Vector2(2, -4), 0.5f);
                f.Tri(-7, -9, 7, -9, 0, 9, Vg.Col(255, 214, 98), line, 1.3f);
                f.Line(-7.4f, -9.4f, 7.4f, -9.4f, line, 5.4f);
                f.Line(-7, -9.4f, 7, -9.4f, Vg.Col(222, 158, 88), 3.4f);
                f.Circle(-2, -4, 2, Vg.Col(214, 68, 60));
                f.Circle(2.6f, -2.6f, 1.7f, Vg.Col(214, 68, 60));
                f.Circle(0, 2, 1.5f, Vg.Col(214, 68, 60));
                f.Curve(-1, 6, -1.6f, 9 + (bite * 3), 0, 11 + (bite * 4), Vg.Col(255, 226, 130), 1.8f);
                break;
            }

            case "chicken":
            {
                var f = v.At(Vector2.Zero, 0.5f);
                f.Line(0, 4, 0, -5, line, 4.6f);
                f.Line(0, 4, 0, -5, Vg.Col(255, 250, 236), 3);
                f.Circle(-1.6f, 5, 2, Vg.Col(255, 250, 236), line, 1);
                f.Circle(1.6f, 5, 2, Vg.Col(255, 250, 236), line, 1);
                MogPainter.Solid(f, new Vector2(0, -12), Craft.Soft(new Vector2(-2.4f, -4), new(-7.4f, -11), new(-4.6f, -19), new(4.6f, -19), new(7.4f, -11), new(2.4f, -4)), Vg.Col(222, 140, 66), Vg.Col(168, 92, 42), line, 1.3f, 0.88f);
                f.Curve(-4, -13, -3, -17, 0, -17.4f, Vg.Col(255, 210, 150), 1.6f);
                break;
            }

            case "taco":
            {
                var f = v.At(new Vector2(4, -5), -0.15f);
                f.Ellipse(0, -2.6f, 9.4f, 6, Vg.Col(120, 186, 88), line, 1.2f);
                for (var i = -2; i <= 2; i++)
                    f.Circle(i * 3.4f, -6.6f + MathF.Abs(i), 2.2f, i % 2 == 0 ? Vg.Col(226, 84, 70) : Vg.Col(255, 222, 110), line, 0.7f);
                Span<Vector2> pts = stackalloc Vector2[10];
                for (var i = 0; i < 10; i++)
                {
                    var a = MathF.PI + (i * MathF.PI / 9);
                    pts[i] = new Vector2(MathF.Cos(a) * 10, 5 + (MathF.Sin(a) * 10));
                }

                f.Poly(pts, Vg.Col(246, 206, 112), line, 1.3f);
                foreach (var (x, y) in new[] { (-5f, 1f), (0f, -2f), (4.6f, 1.4f), (1f, 2.6f) })
                    f.Circle(x, y, 0.8f, Vg.Col(206, 150, 66));
                break;
            }

            case "toast":
                Toast(v.At(new Vector2(-1, -7), 0.1f), line);
                break;
            case "teacup":
            {
                var f = v.At(new Vector2(3, -5), pose.Mouth == Mouth.Ooh ? 0.5f : 0);
                f.Arc(-6.4f, 0, 3, 2.8f, 0, MathF.Tau, line, 3);
                f.Arc(-6.4f, 0, 3, 2.8f, 0, MathF.Tau, White, 1.4f);
                MogPainter.Horn(f, new Vector2(-6, -4), new Vector2(-5.6f, 5), new Vector2(0, 5), new Vector2(5.6f, 5), new Vector2(6, -4), White, line, 1.2f);
                f.Ellipse(0, -4, 6, 1.7f, Vg.Col(196, 118, 62), line, 0.9f);
                MogPainter.Blossom(f, 0, 0.6f, 1.9f, Vg.Col(248, 140, 168), Gold, 0);
                Steam(v.At(new Vector2(3, -12)), time);
                break;
            }

            case "saucer":
                v.Ellipse(-3, -4, 8.4f, 2.4f, White, line, 1.1f);
                v.Ellipse(-3, -4.4f, 5, 1.2f, Vg.Col(248, 200, 212));
                break;
            case "chawan":
            {
                var f = v.At(new Vector2(6, -3), pose.Mouth == Mouth.Ooh ? -0.14f : 0);
                MogPainter.Horn(f, new Vector2(-7.4f, -6), new Vector2(-7, 5.4f), new Vector2(0, 5.4f), new Vector2(7, 5.4f), new Vector2(7.4f, -6), Vg.Col(92, 142, 134), line, 1.3f);
                f.Curve(-6.6f, -2.4f, 0, 0.4f, 6.6f, -2.4f, Vg.Col(196, 226, 210), 1.2f);
                f.Ellipse(0, -6, 7.4f, 2, Vg.Col(154, 192, 88), line, 1);
                Steam(f.At(new Vector2(0, -8)), time);
                break;
            }

            case "cup":
            {
                // Vaso de cada ciudad: hojas de Gridania, soles de Ul'dah y olas de Limsa.
                var kind = name[^1];
                var col = kind switch { 'g' => Vg.Col(112, 178, 98), 'u' => Vg.Col(226, 160, 70), _ => Vg.Col(206, 72, 70) };
                var f = v.At(new Vector2(3, -5), pose.LookY < -0.5f ? 1.1f : pose.Mouth == Mouth.Ooh ? 0.55f : 0);
                f.Poly(new Vector2[] { new(-5.6f, -9), new(5.6f, -9), new(4.4f, 6), new(-4.4f, 6) }, col, line, 1.3f);
                f.Poly(new Vector2[] { new(-5, -4), new(5, -4), new(4.6f, 2), new(-4.6f, 2) }, Vg.Col(255, 250, 238));
                f.Line(1, -9, 3.4f, -16, line, 2.6f);
                f.Line(1, -9, 3.4f, -16, White, 1.3f);
                f.Ellipse(0, -9, 6, 1.6f, Vg.Lighten(col, 0.4f), line, 1);
                if (kind == 'g')
                    MogPainter.Feather(f, new Vector2(-2.4f, 1), new Vector2(2.6f, -3.6f), 2, Vg.Col(98, 168, 86), 0);
                else if (kind == 'u')
                    f.Star(0, -1, 2.6f, Vg.Col(232, 146, 44), 0.3f);
                else
                    f.Curve(-3.4f, 0, 0, -4.4f, 3.4f, 0, Vg.Col(70, 130, 200), 1.6f);
                break;
            }

            case "glass":
            {
                var f = v.At(new Vector2(0, -7), pose.Mouth == Mouth.Ooh ? 0.6f : MathF.Sin(time * 3) * 0.05f);
                f.Line(0, 2, 0, 9, line, 2.4f);
                f.Line(0, 2, 0, 9, Vg.Col(226, 240, 250), 1.2f);
                f.Ellipse(0, 9.6f, 4.4f, 1.4f, Vg.Col(226, 240, 250), line, 1);
                f.Poly(new Vector2[] { new(-4.6f, -10), new(4.6f, -10), new(3.8f, 1), new(0, 3), new(-3.8f, 1) }, Vg.Col(232, 244, 252, 210), line, 1.2f);
                f.Poly(new Vector2[] { new(-4, -5), new(4, -5), new(3.4f, 0.6f), new(0, 2.2f), new(-3.4f, 0.6f) }, Vg.Col(255, 210, 92));
                for (var i = 0; i < 3; i++)
                    f.Circle(-2 + (i * 2), 0 - (((time * 5) + (i * 1.7f)) % 5), 0.7f, White);
                break;
            }

            case "book":
                Book(v.At(new Vector2(-8, -6)), Vg.Col(182, 72, 80), line, false);
                break;
            case "openbook":
                Book(v.At(new Vector2(-9, -3)), Vg.Col(76, 126, 188), line, true);
                break;
            case "notebook":
                Craft.Block(v, -17, -9, 1, 5, 1.4f, Vg.Col(255, 250, 234), 1.2f, false);
                for (var i = 0; i < 4; i++)
                    v.Line(-14.6f, -6 + (i * 2.6f), (i == 3 ? -7 : -1.6f), -6 + (i * 2.6f), Vg.Col(120, 140, 190), 0.9f);
                for (var i = 0; i < 5; i++)
                    v.Circle(-15 + (i * 3.6f), -9.4f, 1, Vg.Col(150, 152, 170), line, 0.6f);
                break;
            case "tome":
            {
                var f = v.At(new Vector2(4, -6), 0.08f);
                Craft.Block(f, -6.4f, -10, 6.4f, 8, 2, Vg.Col(74, 74, 104), 1.4f, false);
                f.Rect(-4.6f, -8, 4.6f, 5, Vg.Col(150, 224, 250));
                f.Rect(-4.6f, -8, 4.6f, -4.6f, Vg.Col(220, 248, 255));
                for (var i = 0; i < 3; i++)
                    f.Line(-3.4f, -3 + (i * 2.6f), i == 1 ? 1 : 3.2f, -3 + (i * 2.6f), Vg.Col(70, 140, 190), 1);
                f.Circle(0, 6.6f, 0.9f, Vg.Col(190, 230, 250));
                break;
            }

            case "pearl":
            {
                var pulse = (time * 1.4f) % 1;
                v.Circle(4, -4, 3 + (pulse * 7), 0, Vg.WithAlpha(Vg.Col(120, 200, 250), 1 - pulse), 1.4f);
                v.Circle(4, -4, 3.4f, Vg.Col(214, 236, 252), line, 1.1f);
                v.Circle(3, -5, 1.2f, White);
                break;
            }

            case "camera":
            {
                var f = v.At(new Vector2(-9, -4));
                Craft.Block(f, -12, -7, 12, 8, 2, Vg.Col(72, 70, 92), 1.4f, false);
                f.Rect(-12, -3, 12, 1, Vg.Col(204, 120, 80));
                f.Rect(-9, -10.4f, -3, -7, Vg.Col(72, 70, 92), line, 1);
                f.Circle(1, 1, 5.8f, Vg.Col(196, 202, 218), line, 1.2f);
                f.Circle(1, 1, 4, Vg.Col(54, 74, 118), line, 0.9f);
                f.Circle(-0.4f, -0.6f, 1.4f, Vg.Col(190, 224, 255));
                f.Circle(8.6f, -4.6f, 1.3f, Vg.Col(240, 82, 78));
                break;
            }

            case "frame":
                // Los dedos en escuadra, para encuadrar la foto.
                foreach (var d in new[] { new Vector2(-side * 9, 0), new Vector2(0, (hand.Y < -58 ? 1 : -1) * 9f) })
                {
                    v.Line(0, 0, d.X, d.Y, line, 5.4f);
                    v.Circle(d.X, d.Y, 2.7f, line);
                    v.Line(0, 0, d.X, d.Y, paw, 3);
                    v.Circle(d.X, d.Y, 1.5f, paw);
                }

                break;
            case "shaker":
            {
                var f = v.At(new Vector2(4, 0), 0.4f);
                Craft.Round(f, -5, -8, 5, 8, 2.4f, Vg.Col(196, 204, 222), line, 1.3f);
                f.Rect(-5.4f, -4, 5.4f, -2, Vg.Col(150, 158, 184));
                Craft.Round(f, -3.2f, -13, 3.2f, -8, 1.6f, Vg.Col(222, 228, 240), line, 1.1f);
                f.Line(-2.6f, -1, -2.6f, 6, White, 1.6f);
                break;
            }

            case "bouquet":
            {
                var f = v.At(new Vector2(6, -2));
                MogPainter.Horn(f, new Vector2(-9, -8), new Vector2(-4, 2), new Vector2(0, 11), new Vector2(4, 2), new Vector2(9, -8), Vg.Col(255, 246, 236), line, 1.3f);
                foreach (var (x, y, c) in new[] { (-6f, -9f, 0), (6f, -9f, 1), (0f, -13f, 2), (-3f, -6f, 3), (3.6f, -6f, 0) })
                {
                    uint[] cols = { Vg.Col(248, 128, 158), Vg.Col(255, 206, 90), Vg.Col(236, 82, 92), Vg.Col(180, 140, 232) };
                    MogPainter.Blossom(f, x, y, 4.2f, cols[c], Vg.Col(255, 244, 190), line, x);
                }

                MogPainter.Ribbon(f, 0, 2.4f, 0.5f, Vg.Col(108, 172, 226), line);
                break;
            }

            case "pipe":
                v.Line(4, -2, -6, 4, line, 3.4f);
                v.Line(4, -2, -6, 4, Vg.Col(120, 196, 226), 1.9f);
                v.Circle(-8, 4, 3.6f, 0, line, 2.4f);
                v.Circle(-8, 4, 3.6f, Vg.Col(210, 240, 255, 130), Vg.Col(120, 196, 226), 1.2f);
                break;
            case "petalbasket":
                GardenPainter.Basket(v.At(new Vector2(-7, 2), 0, 0.8f));
                foreach (var (x, y) in new[] { (-12f, -4f), (-7f, -6f), (-2f, -4f) })
                    MogPainter.Blossom(v, x, y, 2.8f, Vg.Col(250, 158, 186), Gold, line, x);
                break;
            case "tophat":
            {
                var f = v.At(new Vector2(-10, 1));
                f.Rect(-7.6f, -4, 7.6f, 10, Vg.Col(58, 52, 74), line, 1.4f);
                f.Rect(-7.6f, -2, 7.6f, 1.6f, Vg.Col(206, 72, 84));
                f.Ellipse(0, -4, 12, 3, Vg.Col(76, 68, 96), line, 1.3f);
                f.Ellipse(0, -4.2f, 7.4f, 1.6f, Vg.Col(26, 22, 36));
                break;
            }

            case "snowball":
                v.Circle(0, -6, 6.4f, Vg.Col(196, 216, 240), line, 1.2f);
                v.Circle(-0.6f, -6.6f, 5.2f, Vg.Col(248, 252, 255));
                break;
            case "map":
            {
                var f = v.At(new Vector2(-12, -3));
                for (var i = 0; i < 3; i++)
                {
                    var x = -12 + (i * 8);
                    var d = i % 2 == 0 ? 1.4f : -1.4f;
                    f.Poly(new Vector2[] { new(x, -9 + d), new(x + 8, -9 - d), new(x + 8, 7 - d), new(x, 7 + d) }, i % 2 == 0 ? Vg.Col(250, 234, 192) : Vg.Col(236, 214, 164), line, 1.1f);
                }

                f.Curve(-8, 3, -2, -7, 8, -3, Vg.Col(206, 82, 74), 1.3f);
                f.Star(8, -3.4f, 2.8f, Vg.Col(220, 70, 66));
                f.Ellipse(-6, -4, 2.6f, 1.6f, Vg.Col(130, 190, 130));
                break;
            }
        }
    }

    private static void Book(Vg f, uint cover, uint line, bool wide)
    {
        var w = wide ? 13 : 10.5f;
        f.Poly(new Vector2[] { new(-w, -9), new(0, -6), new(w, -9), new(w, 7), new(0, 10), new(-w, 7) }, cover, line, 1.4f);
        if (wide)
        {
            // Por dentro, con sus renglones.
            f.Poly(new Vector2[] { new(-w + 1.6f, -8.4f), new(0, -5.6f), new(0, 7.6f), new(-w + 1.6f, 5) }, Vg.Col(255, 250, 236), line, 0.8f);
            f.Poly(new Vector2[] { new(w - 1.6f, -8.4f), new(0, -5.6f), new(0, 7.6f), new(w - 1.6f, 5) }, Vg.Col(255, 246, 226), line, 0.8f);
            for (var i = 0; i < 3; i++)
            {
                f.Line(-w + 3.6f, -5 + (i * 3), -2, -3.2f + (i * 3), Vg.Col(150, 160, 190), 0.8f);
                f.Line(w - 3.6f, -5 + (i * 3), 2, -3.2f + (i * 3), Vg.Col(150, 160, 190), 0.8f);
            }

            return;
        }

        f.Line(0, -6, 0, 10, line, 1.2f);
        f.Line(-w + 2, -6.4f, -w + 2, 5, Vg.Lighten(cover, 0.35f), 1);
        f.Star(w / 2, 0.4f, 3, Gold, 0.2f);
        f.Line(-w + 1, 7.8f, 0, 10.8f, Vg.Col(255, 250, 236), 1.6f);
        f.Line(w - 1, 7.8f, 0, 10.8f, Vg.Col(255, 250, 236), 1.6f);
    }

    private static void Toast(Vg f, uint line)
    {
        MogPainter.Solid(f, new Vector2(0, 0), Craft.Soft(new Vector2(-6, -7), new(6, -7), new(8, -4), new(6, -1), new(6, 7), new(-6, 7), new(-6, -1), new(-8, -4)), Vg.Col(255, 226, 160), Vg.Col(206, 138, 70), line, 1.4f, 0.8f, 0, 0);
        f.Rect(-2.4f, -2.4f, 2.4f, 1.8f, Vg.Col(255, 244, 150), Vg.Col(232, 190, 90), 0.8f);
    }

    private static void FriedEgg(Vg f)
    {
        MogPainter.Fuzz(f, 0, 0, 6.4f, 2, 9, 1, 0, White, Vg.Col(190, 180, 176), 0.8f);
        f.Ellipse(0, -0.8f, 2.8f, 1.7f, Vg.Col(255, 190, 60), Vg.Col(206, 130, 40), 0.7f);
        f.Ellipse(-0.8f, -1.4f, 0.8f, 0.5f, White);
    }

    private static void Steam(Vg v, float time)
    {
        for (var i = 0; i < 2; i++)
        {
            var k = ((time * 0.6f) + (i * 0.5f)) % 1;
            var x = -2 + (i * 4) + (MathF.Sin((k * 6) + i) * 1.4f);
            v.Curve(x, -k * 9, x + 2, (-k * 9) - 3, x, (-k * 9) - 6, Vg.WithAlpha(White, MathF.Sin(k * MathF.PI) * 0.85f), 1.8f);
        }
    }

    // ---------------- Sobre la cabeza ----------------

    /// <summary>Dibujito de cómico junto a la cabeza.</summary>
    public static void Mark(Vg hv, string name, float hy, float rx, float ry, float t, float time)
    {
        // Sale de golpe, un poco más grande, y se queda.
        var k = Math.Min(1, t / 0.16f);
        var pop = k * (1 + (0.35f * MathF.Sin(k * MathF.PI)));
        var side = hv.At(new Vector2(rx + 6, hy - ry + 2), 0.12f, pop);
        switch (name)
        {
            case "bang":
                for (var i = 0; i < 2; i++)
                {
                    var b = side.At(new Vector2(-1 + (i * 7), -4 + (i * 2)), 0.1f + (i * 0.22f), 1 - (i * 0.18f));
                    MogPainter.Horn(b, new Vector2(-3, -12), new Vector2(-3, -4), new Vector2(0, 2), new Vector2(3, -4), new Vector2(3, -12), Vg.Col(244, 82, 72), Ink, 1.5f);
                    b.Circle(0, 6, 2.6f, Vg.Col(244, 82, 72), Ink, 1.4f);
                }

                break;
            case "question":
            {
                var b = side.At(new Vector2(2, -3), MathF.Sin(time * 3) * 0.12f);
                foreach (var (w, c) in new[] { (6.6f, Ink), (3.6f, Vg.Col(96, 160, 232)) })
                {
                    b.Arc(0, -8, 5, 5, MathF.PI * 1.02f, MathF.PI * 2.35f, c, w);
                    b.Curve(2.6f, -3.8f, 0, -2, 0, 1.6f, c, w);
                }

                b.Circle(0, 7, 2.6f, Vg.Col(96, 160, 232), Ink, 1.4f);
                break;
            }

            case "anger":
            case "vein":
            {
                // La vena de enfado de los tebeos.
                var b = side.At(new Vector2(-8, 4), 0.2f, 1 + (0.14f * MathF.Sin(time * 10)));
                foreach (var (w, c) in new[] { (5.2f, Ink), (2.9f, Vg.Col(236, 70, 66)) })
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var q = b.At(Vector2.Zero, i * MathF.PI / 2);
                        q.Curve(2, 8, 2.4f, 2.4f, 8, 2, c, w);
                    }
                }

                break;
            }

            case "sweat":
            {
                var slide = (time * 0.7f) % 1;
                var b = hv.At(new Vector2(rx * 0.86f, hy - (ry * 0.6f) + (slide * 7)), -0.1f, pop * (1 - (slide * 0.2f)));
                MogPainter.Horn(b, new Vector2(-3.4f, 3), new Vector2(-3.4f, -2), new Vector2(0, -9), new Vector2(3.4f, -2), new Vector2(3.4f, 3), Vg.Col(120, 192, 252), Ink, 1.3f);
                b.Ellipse(0, 3, 3.5f, 3.2f, Vg.Col(120, 192, 252));
                b.Arc(0, 3, 3.6f, 3.4f, 0, MathF.PI, Ink, 1.3f);
                b.Circle(-1.2f, 1.6f, 1.1f, White);
                break;
            }

            case "bulb":
            {
                var b = hv.At(new Vector2(rx * 0.5f, hy - ry - 24), 0.1f, pop * 1.2f);
                for (var i = 0; i < 8; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.PI / 4) + (time * 0.6f));
                    b.Line(c * 11, (s * 11) - 3, c * 15, (s * 15) - 3, Vg.Col(255, 214, 90), 2);
                }

                b.Circle(0, -3, 7.6f, Vg.Col(255, 226, 96), Ink, 1.4f);
                b.Circle(-2.2f, -5.4f, 2, White);
                b.Rect(-3.2f, 3.6f, 3.2f, 8.4f, Vg.Col(170, 172, 190), Ink, 1.2f);
                b.Line(-3, 6, 3, 6, Ink, 0.9f);
                break;
            }

            case "dots":
                // Pensando: puntos que van saliendo.
                for (var i = 0; i < 3; i++)
                {
                    var show = Math.Clamp((((t * 1.5f) % 2.2f) * 2) - i, 0, 1);
                    if (show > 0)
                        side.Circle(-4 + (i * 8), -2 - (MathF.Sin(show * MathF.PI) * 2.4f), 2.9f * show, White, Ink, 1.3f);
                }

                break;
            case "gloom":
            {
                // Nube gris y rayas de bajón.
                for (var i = 0; i < 5; i++)
                    hv.Line(-rx + 8 + (i * 5), hy - ry + 1 - (i * 1.6f), -rx + 8 + (i * 5), hy - ry + 12 - (i * 1.4f) + (MathF.Sin((time * 2) + i) * 1.4f), Vg.Col(74, 78, 140, (int)(200 * k)), 1.7f);
                var b = hv.At(new Vector2(rx * 0.7f, hy - ry - 14 + (MathF.Sin(time * 1.6f) * 1.6f)), 0, pop);
                b.Circle(-7, 1, 5.4f, Vg.Col(112, 114, 140), Ink, 1.3f);
                b.Circle(7, 1, 5, Vg.Col(112, 114, 140), Ink, 1.3f);
                b.Circle(0, -2, 7, Vg.Col(112, 114, 140), Ink, 1.3f);
                b.Ellipse(0, 1.4f, 10.4f, 3.8f, Vg.Col(128, 130, 156));
                for (var i = 0; i < 3; i++)
                {
                    var d = ((time * 1.3f) + (i * 0.33f)) % 1;
                    b.Line(-6 + (i * 6), 7 + (d * 9), -7 + (i * 6), 10 + (d * 9), Vg.Col(110, 160, 230, (int)(255 * (1 - d))), 1.6f);
                }

                break;
            }

            case "stars":
                for (var i = 0; i < 4; i++)
                {
                    var (s, c) = MathF.SinCos((time * 4) + (i * MathF.PI / 2));
                    hv.Star(c * rx * 0.8f, hy - ry - 5 + (s * 5), (i % 2 == 0 ? 6 : 4.6f) * k, Ink, time * 2);
                    hv.Star(c * rx * 0.8f, hy - ry - 5 + (s * 5), (i % 2 == 0 ? 4.6f : 3.4f) * k, Vg.Col(255, 220, 90), time * 2);
                }

                break;
            case "bolt":
                foreach (var s in new[] { -1, 1 })
                {
                    var b = hv.At(new Vector2(s * (rx + 6), hy - ry - 2), s * 0.35f, pop);
                    b.Fan(new Vector2(0, 0), new Vector2[] { new(-3, -13), new(4, -13), new(1, -3), new(6, -3), new(-3, 12), new(-1, 1), new(-6, 1) }, Vg.Col(255, 226, 90), Ink, 1.4f);
                }

                break;
            case "spark":
            case "glint":
            {
                var s = Fade(t, 0.9f);
                if (s <= 0)
                    break;
                var at = name == "glint" ? new Vector2(11, hy - 4) : new Vector2(rx + 5, hy - ry + 4);
                hv.Star(at.X, at.Y, 11 * s, Vg.WithAlpha(Gold, 0.9f), t * 2);
                hv.Star(at.X, at.Y, 6.4f * s, White, t * 2);
                if (name == "spark")
                    hv.Star(at.X + 9, at.Y - 9, 5 * s, Vg.Col(255, 236, 150), -t * 2);
                break;
            }

            case "zzz":
                for (var i = 0; i < 3; i++)
                {
                    var d = ((t * 0.5f) + (i * 0.33f)) % 1;
                    var a = MathF.Sin(d * MathF.PI);
                    var b = hv.At(new Vector2(rx * 0.7f + (d * 16) + (MathF.Sin((d * 7) + i) * 3), hy - ry - (d * 24)), 0.1f, 0.5f + (d * 0.7f));
                    b.Rotation = 0.1f;
                    foreach (var (w, c) in new[] { (5.4f, Ink), (2.8f, Vg.Col(150, 190, 250)) })
                        b.Outline(new Vector2[] { new(-5, -5), new(5, -5), new(-5, 5), new(5, 5) }, Vg.WithAlpha(c, a), w, false);
                }

                break;
        }
    }

    // ---------------- Alrededor ----------------

    /// <summary>Lo que va detrás del moogle: auras, llamas, destellos de fondo.</summary>
    public static void Behind(Vg v, in MogPose pose, float time)
    {
        var name = pose.Fx!;
        var t = pose.FxTime;
        var col = Tint(name);
        var mid = -44 - pose.Jump;
        switch (Kind(name))
        {
            case "burst":
            {
                // Rayos que se abren de golpe.
                var a = Fade(t, 1);
                for (var i = 0; i < 14; i++)
                {
                    var ang = i * MathF.Tau / 14;
                    var (s, c) = MathF.SinCos(ang + 0.1f);
                    var (r0, r1) = (30 + (t * 60), 46 + (Math.Min(1, t * 5) * (i % 2 == 0 ? 34 : 22)));
                    if (r1 <= r0)
                        continue;
                    var n = new Vector2(-s, c) * 3.4f;
                    v.Tri((c * r0) + n.X, mid + (s * r0) + n.Y, (c * r0) - n.X, mid + (s * r0) - n.Y, c * r1, mid + (s * r1), Vg.WithAlpha(col, a * 0.9f));
                }

                break;
            }

            case "aura":
                Aura(v, col, time, Math.Min(1, t * 4), pose.Jump);
                break;
            case "embers":
            case "lotus":
            {
                var big = Kind(name) == "lotus" ? Fade(t, 1.2f) : 0;
                if (big > 0)
                {
                    // Flor de fuego.
                    for (var layer = 0; layer < 2; layer++)
                    {
                        for (var i = 0; i < 8; i++)
                        {
                            var ang = (i * MathF.Tau / 8) + (t * 1.4f) + (layer * 0.39f);
                            var (s, c) = MathF.SinCos(ang);
                            var r = (62 - (layer * 18)) * big;
                            MogPainter.Feather(v, new Vector2(c * 8, mid + (s * 8)), new Vector2(c * r, mid + (s * r)), 15 - (layer * 3), Vg.WithAlpha(layer == 0 ? Vg.Col(232, 70, 48) : Vg.Col(255, 178, 66), 0.85f), 0);
                        }
                    }
                }

                for (var i = 0; i < 10; i++)
                {
                    var k = ((time * (0.7f + (Rnd(i) * 0.5f))) + Rnd(i, 1)) % 1;
                    v.Circle(((Rnd(i, 2) - 0.5f) * 90) + (MathF.Sin((k * 6) + i) * 5), -k * 96, 2.6f * (1 - k) + 0.6f, Vg.WithAlpha(Vg.Mix(Vg.Col(255, 220, 90), Vg.Col(236, 72, 50), k), 1 - k));
                }

                break;
            }

            case "charge":
                // Energía que se recoge hacia dentro.
                for (var i = 0; i < 16; i++)
                {
                    var k = 1 - (((time * 1.1f) + Rnd(i)) % 1);
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 16) + (k * 1.6f));
                    v.Circle(c * k * 78, mid + (s * k * 78), 1 + (k * 2.6f), Vg.WithAlpha(i % 2 == 0 ? Vg.Col(130, 214, 255) : Vg.Col(255, 226, 120), 1 - k));
                }

                v.Circle(0, mid, 52, Vg.WithAlpha(Vg.Col(170, 226, 255), 0.12f * Math.Min(1, t * 3)));
                v.Circle(0, mid, 40, Vg.WithAlpha(Vg.Col(200, 236, 255), 0.14f * Math.Min(1, t * 3)));
                break;
            case "flare":
            case "ultima":
            {
                // La gran explosión: cúpula, aros y rayos.
                var a = Fade(t, 1.4f);
                var hot = name == "flare";
                var (c0, c1) = hot ? (Vg.Col(96, 150, 255), Vg.Col(214, 238, 255)) : (Vg.Col(190, 90, 250), Vg.Col(255, 226, 255));
                var r = 20 + (74 * (1 - MathF.Pow(1 - Math.Min(1, t * 1.8f), 3)));
                v.Circle(0, mid, r + 12, Vg.WithAlpha(c0, 0.2f * a));
                v.Circle(0, mid, r, Vg.WithAlpha(c0, 0.45f * a), Vg.WithAlpha(c1, a), 3);
                v.Circle(0, mid, r * 0.7f, Vg.WithAlpha(c1, 0.5f * a));
                for (var i = 0; i < 12; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 12) + (t * 0.8f));
                    v.Line(c * r * 0.8f, mid + (s * r * 0.8f), c * (r + 16 + (Rnd(i) * 14)), mid + (s * (r + 16 + (Rnd(i) * 14))), Vg.WithAlpha(c1, a), 2.6f);
                }

                v.Ellipse(0, mid, r + 22, 12, 0, Vg.WithAlpha(c1, a * 0.9f), 2.4f);
                break;
            }

            case "beam":
            {
                var a = Math.Min(1, t * 2);
                v.Poly(new Vector2[] { new(-64, -290), new(2, -290), new(-14, -84), new(-42, -84) }, Vg.WithAlpha(Vg.Col(255, 246, 190), 0.4f * a));
                v.Circle(-28, -90, 24, Vg.WithAlpha(Vg.Col(255, 246, 190), 0.3f * a));
                v.Circle(-28, -90, 15, Vg.WithAlpha(Vg.Col(255, 252, 226), 0.6f * a));
                for (var i = 0; i < 8; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.PI / 4) + (time * 0.5f));
                    v.Line(-28 + (c * 18), -90 + (s * 18), -28 + (c * 27), -90 + (s * 27), Vg.WithAlpha(Vg.Col(255, 232, 140), a), 2);
                }

                break;
            }

            case "light":
            {
                // Luz suave que baja del cielo.
                var a = Math.Min(1, t * 1.6f);
                v.Poly(new Vector2[] { new(-20, -290), new(20, -290), new(46, 2), new(-46, 2) }, Vg.WithAlpha(Vg.Col(255, 244, 190), 0.22f * a));
                v.Poly(new Vector2[] { new(-12, -290), new(12, -290), new(27, 2), new(-27, 2) }, Vg.WithAlpha(Vg.Col(255, 250, 216), 0.26f * a));
                for (var i = 0; i < 9; i++)
                {
                    var k = ((time * 0.3f) + Rnd(i)) % 1;
                    v.Circle((Rnd(i, 1) - 0.5f) * 70, -k * 110, 1.7f, Vg.WithAlpha(Vg.Col(255, 240, 170), MathF.Sin(k * MathF.PI) * a));
                }

                break;
            }

            case "disk":
            {
                var a = Math.Min(1, t * 4);
                var d = v.At(new Vector2(-46, -84 - pose.Jump), time * 2.4f, a);
                d.Circle(0, 0, 21, Vg.WithAlpha(Gold, 0.2f));
                d.Circle(0, 0, 16, 0, Ink, 6);
                d.Circle(0, 0, 16, 0, Gold, 3.8f);
                for (var i = 0; i < 6; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 6);
                    d.Tri((c * 17) - (s * 3), (s * 17) + (c * 3), (c * 17) + (s * 3), (s * 17) - (c * 3), c * 24, s * 24, Gold, Ink, 1);
                }

                break;
            }

            case "wind":
                for (var i = 0; i < 7; i++)
                {
                    var k = ((time * (1.5f + Rnd(i))) + Rnd(i, 3)) % 1;
                    var y = -14 - (i * 13);
                    var x = -80 + (k * 160);
                    v.Curve(x - 20, y, x, y - 4, x + 20, y + 1, Vg.WithAlpha(White, MathF.Sin(k * MathF.PI) * 0.85f), 2.2f);
                }

                break;
        }
    }

    private static void Aura(Vg v, uint col, float time, float a, float jump)
    {
        // Resplandor ovalado y lenguas de llama que nacen en corro alrededor de los pies.
        v.Ellipse(0, -48 - jump, 62, 52, Vg.WithAlpha(col, 0.12f * a));
        v.Ellipse(0, -46 - jump, 52, 47, Vg.WithAlpha(col, 0.14f * a));
        for (var layer = 0; layer < 2; layer++)
        {
            var c = layer == 0 ? Vg.WithAlpha(col, 0.62f * a) : Vg.WithAlpha(Vg.Lighten(col, 0.65f), 0.7f * a);
            for (var i = 0; i < 11; i++)
            {
                var u = -1 + (i / 5f);
                var x = u * (40 - (layer * 4));
                var foot = 4 - (u * u * 9) - jump;
                var up = (84 + (44 * (1 - (u * u)))) * (0.78f + (0.24f * MathF.Sin((time * 11) + (i * 2.3f)))) * (1 - (layer * 0.34f));
                MogPainter.Feather(v, new Vector2(x, foot), new Vector2((x * 1.75f) + (MathF.Sin((time * 7) + i) * 5), foot - up), 13 - (layer * 6), c, 0);
            }
        }

        // Chispas que suben.
        for (var i = 0; i < 8; i++)
        {
            var k = ((time * 1.3f) + Rnd(i)) % 1;
            v.Circle((Rnd(i, 1) - 0.5f) * 104, -jump - (k * 110), 2.4f * (1 - k), Vg.WithAlpha(Vg.Lighten(col, 0.7f), a));
        }
    }

    /// <summary>Lo que va por delante. <paramref name="left"/> y <paramref name="right"/>: dónde han quedado las manos.</summary>
    public static void Front(Vg v, Vg hv, in MogPose pose, float hy, Vector2 left, Vector2 right, float time)
    {
        var name = pose.Fx!;
        var t = pose.FxTime;
        var col = Tint(name);
        var hands = pose.ReachR > 0.5f && MathF.Abs(right.X - left.X) < 24 ? (left + right) / 2 : left;
        switch (Kind(name))
        {
            case "clap":
            case "clink":
            case "punch":
            {
                // Rayitas del golpe.
                var k = t / 0.3f;
                if (k >= 1)
                    break;
                for (var i = 0; i < 7; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 7) + 0.3f);
                    var (r0, r1) = (7 + (k * 9), 12 + (k * 13));
                    v.Line(hands.X + (c * r0), hands.Y + (s * r0), hands.X + (c * r1), hands.Y + (s * r1), Vg.WithAlpha(Ink, 1 - k), 4);
                    v.Line(hands.X + (c * r0), hands.Y + (s * r0), hands.X + (c * r1), hands.Y + (s * r1), Vg.WithAlpha(Vg.Col(255, 224, 110), 1 - k), 2.2f);
                }

                break;
            }

            case "spark":
            {
                var a = Fade(t, 0.5f);
                v.Star(left.X, left.Y - 9, 12 * a, Gold, t * 5);
                v.Star(left.X, left.Y - 9, 6.6f * a, White, t * 5);
                break;
            }

            case "thump":
            case "dust":
            case "dustL":
            {
                // Polvo a ras de suelo.
                var big = name == "thump" ? 0.6f : 1;
                var k = t / 0.5f;
                if (k >= 1)
                    break;
                for (var i = 0; i < 8; i++)
                {
                    var s = name == "dustL" ? -1 : i % 2 == 0 ? -1 : 1;
                    var x = s * (12 + (k * (18 + (i * 3))) + (name == "dustL" ? 14 : 0));
                    v.Circle(x, -2 - (k * (3 + (Rnd(i) * 9))), (3 + (Rnd(i, 1) * 3)) * big * (0.6f + (k * 0.6f)), Vg.WithAlpha(Vg.Col(232, 220, 204), 0.9f * (1 - k)), Vg.WithAlpha(Vg.Col(150, 130, 116), 0.7f * (1 - k)), 1);
                }

                break;
            }

            case "confetti":
            {
                uint[] cols = { Vg.Col(244, 90, 100), Vg.Col(255, 208, 74), Vg.Col(94, 190, 240), Vg.Col(130, 208, 112), Vg.Col(196, 126, 240) };
                for (var i = 0; i < 20; i++)
                {
                    var k = t * (0.7f + (Rnd(i) * 0.4f));
                    if (k > 1.5f)
                        continue;
                    var x = (Rnd(i, 1) - 0.5f) * 130 * Math.Min(1, k * 3);
                    var y = -96 - (MathF.Sin(Math.Min(1, k * 2.4f) * MathF.PI / 2) * (20 + (Rnd(i, 2) * 26))) + (k * k * 62);
                    var d = v.At(new Vector2(x + (MathF.Sin((k * 9) + i) * 4), y), (k * 8) + i);
                    d.Stretch.Y *= MathF.Cos((k * 14) + i);
                    d.Rect(-2.6f, -1.8f, 2.6f, 1.8f, Vg.WithAlpha(cols[i % 5], Math.Min(1, (1.5f - k) * 3)));
                }

                break;
            }

            case "sparkle":
                for (var i = 0; i < 8; i++)
                {
                    var k = ((time * 0.8f) + Rnd(i)) % 1;
                    var a = MathF.Sin(k * MathF.PI);
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 8) + (Rnd(i, 1) * 0.6f));
                    v.Star(c * (44 + (Rnd(i, 2) * 12)), -50 - pose.Jump + (s * 48), 5.6f * a, i % 2 == 0 ? Vg.Col(255, 226, 110) : Vg.Col(255, 255, 240), time + i);
                }

                break;
            case "tears":
                foreach (var s in new[] { -1, 1 })
                {
                    // Dos chorros y gotas que saltan.
                    hv.Curve(s * 14, hy + 5, s * 22, hy + 9, s * 24, hy + 22, Vg.Col(120, 190, 250, 220), 3.6f);
                    hv.Curve(s * 14, hy + 5, s * 22, hy + 9, s * 24, hy + 22, Vg.Col(214, 238, 255, 230), 1.4f);
                    for (var i = 0; i < 2; i++)
                    {
                        var k = ((time * 1.5f) + (i * 0.5f) + (s * 0.13f)) % 1;
                        hv.Circle(s * (20 + (k * 20)), hy + 2 - (MathF.Sin(k * MathF.PI) * 10) + (k * 18), 2.5f, Vg.WithAlpha(Vg.Col(130, 198, 252), 1 - (k * 0.6f)), Vg.WithAlpha(Vg.Col(70, 130, 200), 1 - (k * 0.6f)), 0.9f);
                    }
                }

                break;
            case "cold":
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 2; i++)
                    {
                        var x = s * (42 + (i * 7));
                        v.Curve(x, -34 + (i * 8), x + (s * 5), -44 + (i * 8), x, -52 + (i * 8), Vg.Col(110, 180, 240, 220), 2);
                        v.Curve(x, -52 + (i * 8), x - (s * 5), -60 + (i * 8), x, -68 + (i * 8), Vg.Col(110, 180, 240, 220), 2);
                    }
                }

                Breath(hv, hy, time, 0.8f);
                break;
            case "breath":
                Breath(hv, hy, time, 1);
                break;
            case "steam":
                foreach (var s in new[] { -1, 1 })
                {
                    var k = (time * 1.7f) % 1;
                    hv.Circle(s * (32 + (k * 16)), hy - 8 - (k * 6), 4 + (k * 5), Vg.WithAlpha(White, 0.9f * (1 - k)), Vg.WithAlpha(Vg.Col(170, 170, 186), 0.7f * (1 - k)), 1.1f);
                }

                break;
            case "bolt":
            {
                var a = Fade(t, 0.7f);
                foreach (var (x, r) in new[] { (-46f, -0.4f), (46f, 0.4f), (0f, 0f) })
                    v.At(new Vector2(x, x == 0 ? -128 - pose.Jump : -92 - pose.Jump), r, a * 1.3f).Fan(Vector2.Zero, new Vector2[] { new(-3, -15), new(5, -15), new(1, -4), new(7, -4), new(-3, 14), new(-1, 1), new(-7, 1) }, Vg.Col(255, 226, 80), Ink, 1.5f);
                break;
            }

            case "bigheart":
            {
                // El corazón que forma con los brazos: por delante de todo, para que se vea entero.
                var grow = Math.Min(1, t * 3.2f);
                var pop = grow < 1 ? 1.15f * MathF.Sin(grow * 1.8f) : 1 + (0.07f * MathF.Sin(time * 5));
                var h = v.At(new Vector2(0, -101 - pose.Jump), MathF.Sin(time * 2.4f) * 0.06f, pop);
                h.Heart(0, 0, 27, Vg.Col(255, 150, 190, 70));
                h.Heart(0, 0, 21.4f, Ink);
                h.Heart(0, 0, 19, Vg.Col(222, 58, 108));
                h.Heart(-0.8f, -1, 16.6f, Vg.Col(250, 104, 146));
                h.Heart(-2, -2.4f, 11, Vg.Col(255, 142, 174));
                h.At(new Vector2(-8.6f, -7.6f), -0.6f).Ellipse(0, 0, 4, 2.4f, White);
                h.Circle(-11.6f, -1.6f, 1.3f, White);

                // Corazoncitos que salen de los lados.
                for (var i = 0; i < 6; i++)
                {
                    var k = ((time * 0.6f) + (i / 6f)) % 1;
                    var s = i % 2 == 0 ? 1 : -1;
                    var (x, y, r) = (s * (22 + (k * 24)), -98 - pose.Jump - (k * 34) + (Rnd(i) * 22), (3.4f + (Rnd(i, 2) * 2.4f)) * Math.Min(1, k * 6));
                    var a = Math.Min(1, (1 - k) * 2.4f);
                    v.Heart(x, y, r * 1.3f, Vg.WithAlpha(Vg.Col(176, 44, 88), a));
                    v.Heart(x, y - 0.2f, r, Vg.WithAlpha(Vg.Col(250, 108, 146), a));
                }

                break;
            }

            case "hearts":
            case "kiss":
                for (var i = 0; i < (name == "kiss" ? 3 : 6); i++)
                {
                    var k = name == "kiss" ? (t * 0.9f) - (i * 0.12f) : ((time * 0.55f) + Rnd(i)) % 1;
                    if (k is <= 0 or >= 1)
                        continue;
                    var p = name == "kiss" ? left + new Vector2(-k * 34, (-k * 16) + (MathF.Sin((k * 8) + i) * 4)) : new Vector2((Rnd(i, 1) - 0.5f) * 96, -56 - (k * 60) - pose.Jump);
                    var r = (name == "kiss" ? 7 - (i * 1.4f) : 4 + (Rnd(i, 2) * 3)) * Math.Min(1, k * 5);
                    var a = Math.Min(1, (1 - k) * 2.6f);
                    v.Heart(p.X, p.Y, r * 1.28f, Vg.WithAlpha(Vg.Col(176, 44, 88), a));
                    v.Heart(p.X, p.Y - 0.2f, r, Vg.WithAlpha(Vg.Col(250, 108, 146), a));
                    v.Circle(p.X - (r * 0.4f), p.Y - (r * 0.4f), r * 0.2f, Vg.WithAlpha(White, a));
                }

                break;
            case "notes":
                for (var i = 0; i < 4; i++)
                {
                    var k = ((time * 0.45f) + (i * 0.25f)) % 1;
                    var s = i % 2 == 0 ? 1 : -1;
                    uint[] cols = { Vg.Col(130, 92, 206), Vg.Col(232, 104, 146), Vg.Col(66, 148, 204), Vg.Col(240, 160, 60) };
                    PaissaPainter.NoteAt(v, (s * (30 + (k * 18))) - 6 + (MathF.Sin((k * 9) + i) * 4), -76 - (k * 40), Vg.WithAlpha(cols[i], Math.Min(1, Math.Min(k * 6, (1 - k) * 3))), 17, i == 1);
                }

                break;
            case "petals":
                for (var i = 0; i < 18; i++)
                {
                    var k = (t * (0.5f + (Rnd(i) * 0.3f))) % 1.3f;
                    var x = ((Rnd(i, 1) - 0.5f) * 140 * Math.Min(1, 0.3f + (k * 2))) + (MathF.Sin((k * 8) + i) * 6);
                    var y = -104 + (k * 96) - (MathF.Sin(Math.Min(1, k * 3) * MathF.PI) * 16);
                    var d = v.At(new Vector2(x, y), (k * 5) + i);
                    MogPainter.Feather(d, new Vector2(-3, 0), new Vector2(3.4f, 0), 2.5f, Vg.WithAlpha(i % 3 == 0 ? Vg.Col(255, 244, 236) : Vg.Col(250, 160, 190), Math.Min(1, (1.3f - k) * 3)), Vg.WithAlpha(Vg.Col(200, 96, 130), 0.6f * Math.Min(1, (1.3f - k) * 3)), 0.8f);
                }

                break;
            case "ghost":
                for (var i = 0; i < 2; i++)
                {
                    var s = i == 0 ? -1 : 1;
                    var g = v.At(new Vector2(s * (54 + (MathF.Sin((time * 1.6f) + i) * 4)), -72 + (MathF.Sin((time * 2.2f) + (i * 2)) * 6)), s * 0.12f);
                    MogPainter.Solid(g, new Vector2(0, 0), new Vector2[] { new(-9, 10), new(-9, -4), new(-5, -11), new(0, -13), new(5, -11), new(9, -4), new(9, 10), new(6, 7), new(3, 11), new(0, 7), new(-3, 11), new(-6, 7) }, Vg.Col(246, 246, 255, 225), Vg.Col(196, 198, 230, 225), Ink, 1.2f, 0.92f);
                    g.Ellipse(-3, -3, 1.6f, 2.4f, Ink);
                    g.Ellipse(3, -3, 1.6f, 2.4f, Ink);
                    g.Ellipse(0, 2.4f, 2, 2.6f, Ink);
                }

                break;
            case "needles":
                for (var i = 0; i < 16; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 16);
                    var r = 40 + (t * 90);
                    v.Line(c * r, -44 + (s * r), c * (r + 9), -44 + (s * (r + 9)), Vg.WithAlpha(Vg.Col(70, 150, 80), 1 - (t * 1.6f)), 2);
                }

                break;
            case "wall":
            {
                // El cristal invisible.
                var a = 0.6f + (0.2f * MathF.Sin(time * 2));
                v.Rect(-34, -84, 34, -8, Vg.WithAlpha(Vg.Col(196, 230, 255), 0.16f * a), Vg.WithAlpha(White, 0.75f * a), 1.6f);
                v.Line(-28, -56, -12, -78, Vg.WithAlpha(White, 0.7f * a), 2.4f);
                v.Line(-27, -44, -4, -77, Vg.WithAlpha(White, 0.45f * a), 1.5f);
                foreach (var p in new[] { left, right })
                    v.Circle(p.X, p.Y, 8.4f, 0, Vg.WithAlpha(White, 0.8f), 1.2f);
                break;
            }

            case "scan":
            {
                var k = t / 0.35f;
                if (k < 1)
                {
                    v.Line(-46, -100 + (k * 100), 46, -100 + (k * 100), Vg.WithAlpha(Vg.Col(110, 240, 240), 1 - (k * 0.5f)), 3);
                    v.Rect(-46, -100 + (k * 100), 46, -92 + (k * 100), Vg.WithAlpha(Vg.Col(110, 240, 240), 0.25f));
                }

                break;
            }

            case "crumbs":
                for (var i = 0; i < 6; i++)
                {
                    var k = t * 2.2f;
                    if (k < 1)
                        hv.Circle((Rnd(i) - 0.5f) * 34 * (0.4f + k), hy + 18 + (k * 22) - (MathF.Sin(k * MathF.PI) * 7), 1.6f, Vg.WithAlpha(Vg.Col(222, 160, 84), 1 - k), Vg.WithAlpha(Ink, 0.5f * (1 - k)), 0.6f);
                }

                break;
            case "keys":
            {
                // Teclado de luz.
                var p = v.At(new Vector2(0, -22 - pose.Jump));
                p.Poly(new Vector2[] { new(-22, -5), new(22, -5), new(27, 7), new(-27, 7) }, Vg.Col(120, 226, 250, 110), Vg.Col(190, 246, 255, 230), 1.3f);
                for (var r = 0; r < 3; r++)
                {
                    for (var i = 0; i < 9; i++)
                    {
                        var on = ((int)(time * 9) + (r * 4)) % 9 == i;
                        p.Rect(-20 - r + (i * (4.6f + (r * 0.3f))), -3.4f + (r * 3.4f), -16.8f - r + (i * (4.6f + (r * 0.3f))), -1 + (r * 3.4f), on ? White : Vg.Col(150, 236, 255, 190));
                    }
                }

                v.Rect(-24, -112 - pose.Jump, 24, -92 - pose.Jump, Vg.Col(120, 226, 250, 70), Vg.Col(190, 246, 255, 220), 1.2f);
                for (var i = 0; i < 3; i++)
                    v.Line(-20, -108 + (i * 5) - pose.Jump, -20 + (((t * 40) + (i * 13)) % 40), -108 + (i * 5) - pose.Jump, Vg.Col(214, 250, 255), 1.5f);
                break;
            }

            case "flash":
            {
                var a = Math.Max(0, 1 - (t * 3.4f));
                v.Circle(0, -52, 64, Vg.WithAlpha(White, a * 0.45f));
                v.Circle(0, -52, 34, Vg.WithAlpha(White, a * 0.7f));
                v.Star(0, -48, 44 * a, Vg.WithAlpha(White, a), 0.3f);
                break;
            }

            case "water":
            {
                var rose = left + new Vector2(-19, 6);
                for (var i = 0; i < 12; i++)
                {
                    var k = ((time * 1.5f) + (i / 12f)) % 1;
                    var x = rose.X - (k * 12) + ((i % 3) * 2.4f);
                    v.Line(x, rose.Y + (k * k * 26), x - 1.4f, rose.Y + (k * k * 26) + 4, Vg.WithAlpha(Vg.Col(110, 186, 250), 1 - (k * 0.4f)), 1.8f);
                }

                break;
            }

            case "bubbles":
                for (var i = 0; i < 9; i++)
                {
                    var k = (t * (0.4f + (Rnd(i) * 0.2f))) - (i * 0.05f);
                    if (k is <= 0 or >= 1)
                        continue;
                    var p = new Vector2(-20 - (k * (20 + (Rnd(i, 1) * 44))) + (MathF.Sin((k * 9) + i) * 4), -40 - (k * (30 + (Rnd(i, 2) * 50))));
                    var r = (2.4f + (Rnd(i, 3) * 4.6f)) * Math.Min(1, k * 6);
                    v.Circle(p.X, p.Y, r, Vg.WithAlpha(Vg.Hsv(0.5f + (Rnd(i) * 0.4f), 0.2f, 1), 0.35f), Vg.WithAlpha(Vg.Hsv(0.5f + (Rnd(i) * 0.4f), 0.45f, 0.95f), 0.95f), 1.3f);
                    v.Circle(p.X - (r * 0.36f), p.Y - (r * 0.36f), r * 0.26f, White);
                }

                break;
            case "sizzle":
                for (var i = 0; i < 4; i++)
                {
                    var k = ((time * 1.8f) + (i * 0.25f)) % 1;
                    v.Circle(left.X - 28 + (i * 4), left.Y - 2 - (k * 14), 1.8f + (k * 2), Vg.WithAlpha(White, 0.8f * (1 - k)));
                }

                break;
            case "eggflip":
            {
                var k = t / 0.62f;
                if (k < 1)
                    FriedEgg(v.At(left + new Vector2(-22, -2 - (MathF.Sin(k * MathF.PI) * 42)), k * MathF.Tau));
                break;
            }

            case "doves":
                for (var i = 0; i < 3; i++)
                {
                    var k = (t * 0.7f) - (i * 0.1f);
                    if (k is <= 0 or >= 1.1f)
                        continue;
                    var d = v.At(new Vector2(6 + ((i - 1) * k * 54), -34 - (k * 92)), (i - 1) * 0.25f, Math.Min(1, 1.2f - k));
                    var flap = MathF.Sin((t * 26) + i) * 8;
                    MogPainter.Feather(d, new Vector2(0, 0), new Vector2(-13, -4 - flap), 5, Vg.Col(240, 244, 255), Ink, 1.1f);
                    MogPainter.Feather(d, new Vector2(0, 0), new Vector2(13, -4 - flap), 5, White, Ink, 1.1f);
                    d.Ellipse(0, 1, 5, 6.4f, White, Ink, 1.2f);
                    d.Circle(0, -6, 3.6f, White, Ink, 1.1f);
                    d.Circle(-1.2f, -6.4f, 0.7f, Ink);
                    d.Tri(-1, -5, 1, -5, 0, -3, Vg.Col(250, 170, 80));
                }

                break;
            case "coin":
            {
                var k = t / 0.7f;
                if (k < 1)
                {
                    var c = v.At(left + new Vector2(0, -8 - (MathF.Sin(k * MathF.PI) * 38)));
                    c.Stretch.X *= MathF.Max(0.12f, MathF.Abs(MathF.Cos(t * 22)));
                    c.Circle(0, 0, 5.4f, Vg.Col(214, 150, 40), Ink, 1.3f);
                    c.Circle(-0.4f, -0.4f, 4, Vg.Col(255, 216, 96));
                    c.Star(0, 0, 2.4f, Vg.Col(222, 156, 44));
                }
                else
                {
                    v.Star(left.X, left.Y - 9, 9 * Fade(t - 0.7f, 0.4f), Vg.Col(255, 240, 170), t * 4);
                }

                break;
            }

            case "throw":
            {
                var k = t / 0.5f;
                if (k < 1)
                {
                    var p = left + new Vector2(-k * 74, -14 - (MathF.Sin(k * MathF.PI) * 20) + (k * 14));
                    v.Circle(p.X, p.Y, 6.4f, Vg.Col(196, 216, 240), Ink, 1.2f);
                    v.Circle(p.X - 0.6f, p.Y - 0.6f, 5.2f, Vg.Col(248, 252, 255));
                    for (var i = 1; i < 4; i++)
                        v.Circle(p.X + (i * 8), p.Y + (i * 1.4f), 2.4f - (i * 0.5f), Vg.Col(236, 246, 255, 200));
                }

                break;
            }

            case "paint":
            {
                // Brochazo en el aire que chorrea.
                var a = Math.Min(1, (1.6f - t) * 2);
                if (a <= 0)
                    break;
                var k = Math.Min(1, t * 7);
                var from = new Vector2(-46, -84);
                var to = Vector2.Lerp(from, new Vector2(34, -30), k);
                v.Curve(from.X, from.Y, -4, -78, to.X, to.Y, Vg.WithAlpha(Vg.Darken(col, 0.3f), a), 15);
                v.Curve(from.X, from.Y, -4, -78, to.X, to.Y, Vg.WithAlpha(col, a), 12);
                v.Curve(from.X + 4, from.Y - 1, -4, -80, to.X - 6, to.Y - 5, Vg.WithAlpha(Vg.Lighten(col, 0.5f), a * 0.8f), 2.4f);
                for (var i = 0; i < 7; i++)
                {
                    var u = i / 6f;
                    var p = MogPainter.Quad(from, new Vector2(-4, -78), new Vector2(34, -30), u);
                    if (u > k)
                        continue;
                    var drip = Math.Min(1, t) * (6 + (Rnd(i) * 18));
                    v.Line(p.X, p.Y, p.X, p.Y + 5 + drip, Vg.WithAlpha(col, a), 3);
                    v.Circle(p.X, p.Y + 5 + drip, 2.2f, Vg.WithAlpha(col, a));
                    v.Circle(p.X + ((Rnd(i, 1) - 0.5f) * 40), p.Y + ((Rnd(i, 2) - 0.5f) * 40), 2 + (Rnd(i, 3) * 2), Vg.WithAlpha(col, a));
                }

                break;
            }

            case "splash":
                for (var i = 0; i < 16; i++)
                {
                    var k = t * 1.4f;
                    if (k > 1)
                        break;
                    var u = -1 + (i / 7.5f);
                    var up = 40 + (Rnd(i) * 44);
                    var p = new Vector2(u * (22 + (k * 50)), -6 - (4 * up * k * (1 - k)));
                    MogPainter.Horn(v, new Vector2(p.X - 2.8f, p.Y + 2), new Vector2(p.X - 2.6f, p.Y - 2), new Vector2(p.X - (u * 2), p.Y - 7), new Vector2(p.X + 2.6f, p.Y - 2), new Vector2(p.X + 2.8f, p.Y + 2), Vg.WithAlpha(Vg.Col(118, 192, 250), 1 - (k * 0.5f)), Vg.WithAlpha(Vg.Col(60, 124, 196), 1 - (k * 0.5f)), 1);
                }

                break;
            case "slash":
            {
                var k = t / 0.55f;
                if (k < 1)
                {
                    v.Curve(-86, -20, 0, -76, 86, -44, Vg.WithAlpha(Vg.Col(150, 190, 255), 1 - k), 9 * (1 - k));
                    v.Curve(-86, -20, 0, -76, 86, -44, Vg.WithAlpha(White, 1 - (k * k)), 4 * (1 - k) + 0.6f);
                    v.Star(20, -58, 20 * (1 - k), Vg.WithAlpha(White, 1 - k), t * 6);
                }

                break;
            }

            case "ice":
                for (var i = 0; i < 12; i++)
                {
                    var k = ((time * 0.5f) + Rnd(i)) % 1;
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 12) + (time * 0.9f));
                    var r = 34 + (k * 34);
                    var f = v.At(new Vector2(c * r, -48 - pose.Jump + (s * r * 0.8f)), time + i, MathF.Sin(k * MathF.PI));
                    for (var j = 0; j < 3; j++)
                    {
                        var (sj, cj) = MathF.SinCos(j * MathF.PI / 3);
                        f.Line(-cj * 5, -sj * 5, cj * 5, sj * 5, Vg.Col(70, 140, 210), 2.6f);
                        f.Line(-cj * 5, -sj * 5, cj * 5, sj * 5, Vg.Col(226, 246, 255), 1.4f);
                    }
                }

                for (var i = -2; i <= 2; i++)
                {
                    var up = Math.Min(1, t * 1.6f) * (18 - (MathF.Abs(i) * 3));
                    MogPainter.Horn(v, new Vector2((i * 15) - 5, 2), new Vector2((i * 15) - 4, -up * 0.5f), new Vector2((i * 16) + i, -up), new Vector2((i * 15) + 4, -up * 0.5f), new Vector2((i * 15) + 5, 2), Vg.Col(176, 226, 252, 225), Vg.Col(80, 150, 210), 1.2f);
                }

                break;
            case "orbs":
                for (var i = 0; i < 3; i++)
                {
                    uint[] cols = { Vg.Col(244, 96, 84), Vg.Col(96, 164, 250), Vg.Col(186, 110, 246) };
                    var (s, c) = MathF.SinCos((time * 1.5f) + (i * MathF.Tau / 3));
                    var p = new Vector2(c * 56, -64 - pose.Jump + (s * 22));
                    v.Circle(p.X, p.Y, 13, Vg.WithAlpha(cols[i], 0.25f));
                    v.Circle(p.X, p.Y, 8, cols[i], Ink, 1.3f);
                    v.Circle(p.X - 2.4f, p.Y - 2.6f, 2.4f, Vg.WithAlpha(White, 0.85f));
                }

                break;
            case "pumpkin":
            {
                var a = Math.Min(1, t * 5);
                var p = v.At(new Vector2(-62, -36 - (MathF.Abs(MathF.Sin(t * 5)) * 9)), MathF.Sin(t * 5) * 0.1f, a);
                foreach (var x in new[] { -8f, 8f, 0f })
                    p.Ellipse(x, 0, 8, 11, Vg.Col(236, 134, 46), Ink, 1.4f);
                p.Ellipse(0, 0, 7, 10, Vg.Col(255, 162, 66));
                p.Line(0, -11, 2, -16, Vg.Col(92, 146, 70), 3.6f);
                p.Tri(-8, -2, -2.4f, -2, -5.4f, -7, Vg.Col(90, 40, 30));
                p.Tri(8, -2, 2.4f, -2, 5.4f, -7, Vg.Col(90, 40, 30));
                p.Curve(-8, 3, 0, 9, 8, 3, Vg.Col(90, 40, 30), 2.4f);
                break;
            }
        }
    }

    private static void Breath(Vg hv, float hy, float time, float size)
    {
        for (var i = 0; i < 2; i++)
        {
            var k = ((time * 0.7f) + (i * 0.5f)) % 1;
            hv.Circle(-8 - (k * 20), hy + 19 + (k * 3), (3 + (k * 5)) * size, Vg.WithAlpha(White, 0.75f * (1 - k)));
        }
    }

    /// <summary>La tostada que lleva en la boca cuando sale corriendo.</summary>
    public static void MouthToast(Vg hv, float hy, uint line) => Toast(hv.At(new Vector2(-4, hy + 21), 0.35f, 0.9f), line);
}
