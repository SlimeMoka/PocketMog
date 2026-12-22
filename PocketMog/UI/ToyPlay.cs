using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// El moogle jugando: cada juguete va en sus manos (o en el suelo, a su lado) y se mueve con el gesto que le toca,
/// que está escrito en <see cref="EmoteMoves"/> con el nombre del juguete.
/// </summary>
public static class ToyPlay
{
    private static readonly uint L = MogPainter.Line;

    /// <summary>El gesto de jugar con ese juguete.</summary>
    public static EmoteScript? Move(string? toy)
        => toy != null && toy.StartsWith("toy_", StringComparison.Ordinal) ? EmoteMoves.Find("@" + toy) ?? EmoteMoves.Find("@play")
            : FindCatalog.Parse(toy ?? string.Empty) != null ? EmoteMoves.Find("@treasure") : EmoteMoves.Find("@play");

    /// <summary>Dibuja el juguete por delante del moogle. <paramref name="vg"/> tiene el origen en sus pies; <paramref name="t"/>, los segundos que lleva jugando.</summary>
    public static void Draw(Vg vg, MogLook look, MogPose pose, string toy, float t, float time, float size)
    {
        var (left, right, r) = MogPainter.HandsAt(look, pose);
        var mid = (left + right) / 2;
        var k = MathF.Max(0.7f, size);
        void Fists(bool l = true, bool rr = true)
        {
            if (l)
                TacklePainter.Fist(vg, look, left, r, time);
            if (rr)
                TacklePainter.Fist(vg, look, right, r, time);
        }

        switch (toy)
        {
            case "toy_ball":
            {
                // Sube y baja al compás de las manos (una vuelta cada 0,7 s).
                var f = (t / 0.7f) % 1;
                var up = 4 * f * (1 - f) * 38;
                ItemPainter.Ball(vg.At(mid + new Vector2(0, (-15 - up) * k), 0, k), 12.4f, t * 5);
                break;
            }

            case "toy_top":
            {
                var a = t * 1.6f;
                var at = new Vector2(38 + (MathF.Cos(a) * 9), -15.6f + (MathF.Sin(a) * 2)) * size;
                ItemPainter.Toy(vg.At(at, 0, size), toy, time);
                break;
            }

            case "toy_yarn":
            {
                // Rueda de una pata a la otra dejando hebra.
                var x = MathF.Sin(t * 4.5f) * 15 * size;
                var c = vg.At(new Vector2(x, -9 * size), 0, 0.72f * k);
                c.Curve(-x / k, 12, 24, 16, 34, 8, L, 3);
                c.Curve(-x / k, 12, 24, 16, 34, 8, Vg.Col(206, 130, 232), 1.6f);
                Wool(c.At(Vector2.Zero, t * 0.2f + (x / (12 * k))));
                break;
            }

            case "toy_bubbles":
            {
                // Con una mano sopla por el aro y en la otra lleva el bote.
                var wand = vg.At(right, 0.16f, k);
                ItemPainter.BubbleWand(wand);
                Jar(vg.At(left + new Vector2(0, 3 * k), -0.1f, 0.8f * k));
                Fists();
                var ring = wand.At(new Vector2(0, -14));
                for (var i = 0; i < 9; i++)
                {
                    var f = ((t * 0.55f) + (i / 9f)) % 1;
                    if (t < f / 0.55f)
                        continue;
                    var drift = 6 + (f * (26 + (i % 3 * 12)));
                    ItemPainter.Bubble(ring, drift + (MathF.Sin((time * 2) + i) * 2), -(f * f * (30 + (i % 4 * 10))) + (MathF.Sin((time * 3) + (i * 2)) * 2), (2.2f + (i % 4)) * MathF.Min(1, f * 5), 1 - MathF.Pow(f, 4));
                }

                break;
            }

            case "toy_plush":
                ItemPainter.Toy(vg.At(mid + new Vector2(0, -3 * k), pose.Tilt * 1.4f, 0.96f * k), toy, time);
                Fists();
                break;

            case "toy_drum":
            {
                var drum = vg.At(new Vector2(pose.X * size, -14 * size), 0, 0.96f * size);
                Drum(drum);
                foreach (var hand in new[] { left, right })
                {
                    var s = hand.X < mid.X ? -1 : 1;
                    var tip = hand + new Vector2(-s * 10, 7) * size;
                    ItemPainter.Drumstick(vg.At(Vector2.Zero), hand, tip);
                }

                Fists();
                Craft.Notes(vg, 30 * size, -46 * size, time, 14);
                break;
            }

            case "toy_kite":
            {
                var at = new Vector2(44 + (MathF.Sin(t * 1.7f) * 9), -112 + (MathF.Sin(t * 2.9f) * 5)) * size;
                var knee = ((right + at) / 2) + new Vector2(10 * size, 16 * size);
                vg.Curve(right.X, right.Y, knee.X, knee.Y, at.X, at.Y, Vg.WithAlpha(L, 0.8f), 1.1f);
                ItemPainter.Kite(vg.At(at, 0.34f + (MathF.Cos(t * 1.7f) * 0.2f), 1.1f * k), time);
                Fists(false);
                break;
            }

            case "toy_balloon":
            {
                var at = right + (new Vector2(6 + (MathF.Sin(t * 2) * 3), -44) * k);
                vg.Curve(right.X, right.Y + (6 * k), right.X + (4 * k), (right.Y + at.Y) / 2, at.X, at.Y + (10 * k), L, 1.2f);
                ItemPainter.MogBalloon(vg.At(at, MathF.Sin(t * 2) * 0.1f, 1.1f * k));
                Fists(false);
                break;
            }

            case "toy_wand":
                ItemPainter.PomWand(vg.At(right, ((right.X / MathF.Max(1, size)) - 26) * 0.05f, k), 25, time);
                Fists(false);
                break;

            case "toy_rocket":
            {
                // Va en la mano, apuntando hacia donde la mueve.
                var turn = 0.5f + (MathF.Cos(t * MathF.Tau * 0.7f) * 0.6f);
                ItemPainter.Rocket(vg.At(right + new Vector2(0, -2 * k), turn, 0.86f * k), time);
                Fists(false);
                break;
            }

            case "toy_duck":
            {
                // Lo aprieta y hace «cuac».
                var press = MathF.Max(0, MathF.Sin(t * MathF.Tau / 0.8f));
                var duck = vg.At(mid + new Vector2(0, -4 * k), pose.Tilt, 0.94f * k);
                duck.Stretch *= new Vector2(1 - (press * 0.12f), 1 + (press * 0.1f));
                ItemPainter.Duck(duck, 0);
                Fists();
                if (press > 0.5f)
                {
                    foreach (var a in new[] { -0.5f, 0f, 0.5f })
                    {
                        var (s, c) = MathF.SinCos(a);
                        duck.Line(19 + (c * 2), -8 + (s * 5), 19 + (c * 6), -8 + (s * 9), Vg.Col(255, 170, 60), 1.8f);
                    }
                }

                break;
            }

            default:
                // Un tesoro encontrado: lo levanta y lo admira.
                ItemPainter.Toy(vg.At(mid + new Vector2(0, -11 * k), MathF.Sin(t * 2) * 0.08f, 0.92f * k), toy, time);
                Fists();
                break;
        }
    }

    /// <summary>El ovillo sin agujas, girado para que ruede.</summary>
    private static void Wool(Vg v)
    {
        var wool = Vg.Col(206, 130, 232);
        v.Circle(0, 0, 12, Vg.Darken(wool, 0.18f), L, 1.8f);
        v.Circle(0, 0, 10.4f, wool);
        for (var i = 0; i < 4; i++)
        {
            var c = i % 2 == 0 ? Vg.Lighten(wool, 0.45f) : Vg.Darken(wool, 0.3f);
            v.Curve(-9.4f + (i * 2.6f), 5.4f - (i * 0.4f), -8 + (i * 3), -7, 1.6f + (i * 2.4f), -9.4f + (i * 0.9f), c, 1.3f);
            v.Curve(-3.4f + (i * 2.6f), 10.4f - (i * 0.7f), 2 + (i * 1.4f), 3.4f, 10.6f - (i * 0.1f), 1.4f - (i * 2.2f), c, 1.3f);
        }
    }

    private static void Jar(Vg v)
    {
        Craft.Block(v, -6, -7, 6, 7, 2.4f, Vg.Col(112, 206, 190), 1.6f);
        Craft.Block(v, -5, -10, 5, -6.4f, 1, Vg.Col(255, 206, 90), 1.4f);
        v.Circle(0, 0.6f, 3, Craft.White, L, 0.9f);
        v.Circle(0, 0.6f, 1.6f, Vg.Col(170, 226, 250), Vg.Col(92, 160, 210), 0.7f);
    }

    private static void Drum(Vg v) => ItemPainter.Drum(v);
}
