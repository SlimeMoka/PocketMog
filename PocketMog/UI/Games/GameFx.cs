using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI.Games;

internal enum BitShape
{
    Star,
    Drop,
    Leaf,
    Feather,
    Confetti,
    Ring,
    Smoke,
    Heart,
}

/// <summary>Los efectos de los minijuegos: chispas, hojas, ondas, confeti, palabras que suben y temblor de la escena. Todo en unidades de la escena (alto = 330).</summary>
internal sealed class GameFx
{
    private const int Most = 170;

    private readonly Random rng;
    private readonly List<Bit> bits = new();
    private readonly List<Word> words = new();
    private float shake;
    private float shakeForce;

    public GameFx(Random rng) => this.rng = rng;

    private record struct Bit(BitShape Shape, Vector2 Pos, Vector2 Vel, float Life, float Total, uint Col, float Size, float Seed, float Fall);

    private record struct Word(Vector2 At, string Text, uint Col, float Life, float Total, float Size);

    /// <summary>Cuánto se mueve la escena ahora mismo.</summary>
    public Vector2 Offset => shake <= 0 ? Vector2.Zero : new Vector2(MathF.Sin(shake * 71), MathF.Cos(shake * 53)) * shakeForce * Math.Min(1, shake * 4);

    public void Clear()
    {
        bits.Clear();
        words.Clear();
        shake = 0;
    }

    public void Shake(float time, float force = 5) => (shake, shakeForce) = (Math.Max(shake, time), force);

    public float Dice(float a, float b) => a + ((float)rng.NextDouble() * (b - a));

    /// <summary>Chispas o trocitos que saltan hacia todas partes.</summary>
    public void Burst(BitShape shape, Vector2 at, int n, float force, uint col, float size = 3, float fall = 220, float life = 0.8f)
    {
        for (var i = 0; i < n && bits.Count < Most; i++)
        {
            var (s, c) = MathF.SinCos(Dice(0, MathF.Tau));
            var vel = new Vector2(c * force, (s * force) - (force * 0.45f)) * Dice(0.35f, 1);
            var l = life * Dice(0.6f, 1.2f);
            var tint = shape == BitShape.Confetti ? Vg.Hsv(Dice(0, 1), 0.6f, 0.98f) : i % 3 == 0 ? Vg.Lighten(col, 0.45f) : col;
            bits.Add(new Bit(shape, at, vel, l, l, tint, size * Dice(0.7f, 1.3f), Dice(0, 6), fall));
        }
    }

    public void Ring(Vector2 at, float size, uint col, float life = 0.45f) => bits.Add(new Bit(BitShape.Ring, at, Vector2.Zero, life, life, col, size, 0, 0));

    /// <summary>Algo suelto con su velocidad (una hoja que cae, una pluma...).</summary>
    public void Add(BitShape shape, Vector2 at, Vector2 vel, float life, uint col, float size, float fall)
    {
        if (bits.Count < Most)
            bits.Add(new Bit(shape, at, vel, life, life, col, size, Dice(0, 6), fall));
    }

    /// <summary>Lluvia de confeti desde arriba.</summary>
    public void Party(float width, int n = 60)
    {
        for (var i = 0; i < n && bits.Count < Most; i++)
        {
            var life = Dice(1.8f, 3.2f);
            bits.Add(new Bit(BitShape.Confetti, new Vector2(Dice(0, width), Dice(-90, -4)), new Vector2(Dice(-30, 30), Dice(50, 120)), life, life, Vg.Hsv(Dice(0, 1), 0.6f, 0.98f), Dice(2.4f, 4.2f), Dice(0, 6), 30));
        }
    }

    public void Say(Vector2 at, string text, uint col, float size = 1.15f, float life = 1)
    {
        // Las palabras seguidas en el mismo sitio se separan, para que no se pisen.
        foreach (var w in words)
        {
            if (Vector2.Distance(w.At, at) < 15 && w.Life > w.Total - 0.25f)
                at.Y -= 16;
        }

        // Y las de antes que aún se lean dejan sitio subiendo.
        var floor = at.Y;
        var tall = size;
        for (var i = words.Count - 1; i >= 0; i--)
        {
            var w = words[i];
            var need = 9.5f * (tall + w.Size);
            if (w.Life < 0.2f || Math.Abs(w.At.X - at.X) > 34 || w.At.Y > floor || floor - w.At.Y >= need)
                continue;
            w.At = new Vector2(w.At.X, floor - need);
            words[i] = w;
            (floor, tall) = (w.At.Y, w.Size);
        }

        words.Add(new Word(at, text, col, life, life, size));
    }

    public void Update(float dt)
    {
        shake = Math.Max(0, shake - dt);
        for (var i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            b.Life -= dt;
            if (b.Life <= 0 || b.Pos.Y > 350)
            {
                bits.RemoveAt(i);
                continue;
            }

            b.Pos += b.Vel * dt;
            if (b.Shape is BitShape.Leaf or BitShape.Feather or BitShape.Confetti)
                b.Vel = new Vector2((b.Vel.X * MathF.Exp(-dt * 1.5f)) + (MathF.Cos((b.Life * 4) + b.Seed) * 58 * dt), Math.Min(b.Shape == BitShape.Feather ? 34 : 88, b.Vel.Y + (b.Fall * dt)));
            else if (b.Shape == BitShape.Smoke)
                b.Vel *= MathF.Exp(-dt * 2.4f);
            else if (b.Shape != BitShape.Ring)
                b.Vel += new Vector2(0, b.Fall * dt);
            bits[i] = b;
        }

        for (var i = words.Count - 1; i >= 0; i--)
        {
            var w = words[i];
            w.Life -= dt;
            w.At -= new Vector2(0, dt * 24);
            if (w.Life <= 0)
                words.RemoveAt(i);
            else
                words[i] = w;
        }
    }

    public void Draw(Vg v)
    {
        foreach (var b in bits)
        {
            var k = b.Life / b.Total;
            var col = Vg.WithAlpha(b.Col, Math.Min(1, k * 2.4f));
            switch (b.Shape)
            {
                case BitShape.Star:
                    v.Star(b.Pos.X, b.Pos.Y, b.Size * (0.5f + (0.7f * k)), col, (b.Life * 5) + b.Seed);
                    break;
                case BitShape.Drop:
                    v.Circle(b.Pos.X, b.Pos.Y, b.Size * 0.7f, col);
                    break;
                case BitShape.Leaf:
                {
                    var e = v.At(b.Pos, (b.Life * 2.4f) + b.Seed);
                    e.Ellipse(0, 0, b.Size, b.Size * 0.5f, col, Vg.WithAlpha(Vg.Darken(b.Col, 0.4f), Math.Min(0.8f, k * 2)), 0.6f);
                    e.Line(-b.Size * 0.8f, 0, b.Size * 0.8f, 0, Vg.WithAlpha(Vg.Darken(b.Col, 0.3f), Math.Min(0.8f, k * 2)), 0.6f);
                    break;
                }

                case BitShape.Feather:
                {
                    var e = v.At(b.Pos, MathF.Sin((b.Life * 3) + b.Seed) * 0.8f);
                    e.Ellipse(0, 0, b.Size * 1.5f, b.Size * 0.5f, col, Vg.WithAlpha(Vg.Col(120, 110, 150), Math.Min(0.7f, k * 2)), 0.7f);
                    e.Line(-b.Size * 1.9f, 0, b.Size, 0, Vg.WithAlpha(Vg.Col(150, 140, 180), Math.Min(0.8f, k * 2)), 0.7f);
                    break;
                }

                case BitShape.Confetti:
                {
                    // Cada papelito gira sobre sí mismo: se ve más fino y más ancho.
                    var flip = MathF.Abs(MathF.Cos((b.Life * 7) + b.Seed));
                    v.At(b.Pos, (b.Life * 3) + b.Seed).Rect(-b.Size, -b.Size * 0.55f * flip, b.Size, b.Size * 0.55f * flip, col);
                    break;
                }

                case BitShape.Heart:
                    v.Heart(b.Pos.X, b.Pos.Y, b.Size * (0.6f + (0.5f * k)), col);
                    break;
                case BitShape.Smoke:
                    v.Circle(b.Pos.X, b.Pos.Y, b.Size * (1.6f - (0.8f * k)), Vg.WithAlpha(b.Col, k * 0.7f));
                    break;
                default:
                    var r = b.Size * (1.25f - (0.85f * k));
                    v.Arc(b.Pos.X, b.Pos.Y, r, r * 0.7f, 0, MathF.Tau, Vg.WithAlpha(b.Col, k), 1 + (2.4f * k));
                    break;
            }
        }
    }

    /// <summary>Letrero grande y quieto en mitad de la escena (el punto de quién ha sido, por ejemplo).</summary>
    public static void DrawBanner(Vg v, Vector2 at, string text, uint col)
    {
        var px = Math.Max(ImGui.GetFontSize() * 1.35f, 22 * v.Scale);
        UiKit.WriteOutlined(v.Dl, text, px, v.P(at) - (UiKit.Measure(text, px) / 2), col, Vg.Col(44, 26, 34, 235), Math.Max(1.4f, px * 0.07f));
    }

    /// <summary>Las palabras, por encima de todo. La letra crece con la escena pero nunca queda más pequeña que la normal.</summary>
    public void DrawWords(Vg v, Vector2 min, Vector2 max)
    {
        foreach (var w in words)
        {
            var age = w.Total - w.Life;
            var pop = age < 0.14f ? 0.6f + (age / 0.14f * 0.55f) : 1.15f - (Math.Min(1, (age - 0.14f) * 8) * 0.15f);
            var px = ImGui.GetFontSize() * GameHud.Zoom * w.Size * pop;
            var ts = UiKit.Measure(w.Text, px);
            var p = v.P(w.At) - (ts / 2);
            p.X = Math.Clamp(p.X, min.X + 4, Math.Max(min.X + 4, max.X - ts.X - 4));
            var a = Math.Min(1, w.Life * 3);
            UiKit.WriteOutlined(v.Dl, w.Text, px, p, Vg.WithAlpha(w.Col, a), Vg.Col(44, 26, 34, (int)(225 * a)), Math.Max(1, px * 0.075f));
        }
    }
}
