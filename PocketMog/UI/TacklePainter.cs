using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las cañas y los cebos del Lago Moguri: en la mano del moogle y como icono.</summary>
internal static partial class TacklePainter
{
    /// <summary>Colores de una caña: vara, anillas, empuñadura, carrete e hilo de adorno.</summary>
    private readonly record struct Look(uint Pole, uint Band, uint Grip, uint Reel, uint Knob);

    private static Look Of(string id) => id switch
    {
        "bamboo" => new(Vg.Col(168, 200, 96), Vg.Col(110, 146, 60), Vg.Col(196, 150, 96), Vg.Col(226, 178, 88), Vg.Col(250, 240, 210)),
        "oak" => new(Vg.Col(176, 116, 68), Vg.Col(228, 184, 96), Vg.Col(110, 66, 44), Vg.Col(150, 164, 182), Vg.Col(238, 220, 180)),
        "coral" => new(Vg.Col(250, 142, 130), Vg.Col(255, 226, 206), Vg.Col(72, 172, 184), Vg.Col(255, 236, 214), Vg.Col(96, 206, 216)),
        "captain" => new(Vg.Col(62, 88, 146), Vg.Col(240, 198, 92), Vg.Col(196, 62, 66), Vg.Col(240, 198, 92), Vg.Col(255, 250, 236)),
        "pompom" => new(Vg.Col(250, 240, 226), Vg.Col(232, 86, 92), Vg.Col(150, 96, 200), Vg.Col(246, 200, 86), Vg.Col(232, 72, 80)),
        "star" => new(Vg.Col(92, 82, 178), Vg.Col(255, 226, 124), Vg.Col(48, 44, 104), Vg.Col(255, 226, 124), Vg.Col(190, 240, 255)),
        _ => new(Vg.Col(206, 168, 104), Vg.Col(164, 118, 66), Vg.Col(150, 104, 66), Vg.Col(206, 92, 84), Vg.Col(250, 240, 220)),
    };

    /// <summary>
    /// La caña desde la mano hasta la punta. <paramref name="along"/>: hacia dónde sale de la mano; <paramref name="turn"/>: giro del carrete.
    /// </summary>
    public static void Rod(Vg v, string id, Vector2 hand, Vector2 along, Vector2 tip, float turn, float t)
    {
        var c = Of(id);
        var line = Vg.Col(66, 44, 44);
        var length = Vector2.Distance(hand, tip);
        var mid = hand + (along * length * 0.55f);
        Vector2 At(float k) => ((1 - k) * (1 - k) * hand) + (2 * (1 - k) * k * mid) + (k * k * tip);
        void Span(float from, float to, uint col, float wide)
        {
            var before = At(from);
            for (var i = 1; i <= 5; i++)
            {
                var p = At(from + ((to - from) * i / 5));
                v.Line(before.X, before.Y, p.X, p.Y, col, wide);
                before = p;
            }
        }

        // Vara: se va afinando hacia la punta.
        for (var pass = 0; pass < 3; pass++)
        {
            for (var i = 0; i < 4; i++)
            {
                var wide = 3.6f - (i * 0.62f);
                Span(i / 4f, (i + 1) / 4f, pass == 0 ? line : pass == 1 ? c.Pole : Vg.WithAlpha(Vg.Lighten(c.Pole, 0.5f), 0.75f), pass == 0 ? wide + 1.8f : pass == 1 ? wide : wide * 0.3f);
            }
        }

        // Nudos o anillas, y los aros por donde pasa el hilo.
        for (var i = 1; i <= 4; i++)
        {
            var p = At(i / 4.6f);
            var d = Vector2.Normalize(At((i / 4.6f) + 0.03f) - p);
            var n = new Vector2(-d.Y, d.X);
            var w = 3.4f - (i * 0.42f);
            v.Line(p.X - (n.X * w), p.Y - (n.Y * w), p.X + (n.X * w), p.Y + (n.Y * w), line, 3.6f);
            v.Line(p.X - (n.X * (w - 0.5f)), p.Y - (n.Y * (w - 0.5f)), p.X + (n.X * (w - 0.5f)), p.Y + (n.Y * (w - 0.5f)), c.Band, 2);
            if (id is not ("reed" or "bamboo"))
                v.Ellipse(p.X + (n.X * (w + 1.4f)), p.Y + (n.Y * (w + 1.4f)), 1.7f, 1.7f, 0, c.Band, 1);
        }

        // Empuñadura con vueltas de cuerda.
        var low = hand - (along * 13);
        var high = hand + (along * 11);
        v.Line(low.X, low.Y, high.X, high.Y, line, 7);
        v.Line(low.X, low.Y, high.X, high.Y, c.Grip, 5);
        for (var i = 0; i < 6; i++)
        {
            var p = Vector2.Lerp(low, high, (i + 0.5f) / 6);
            var n = new Vector2(-along.Y, along.X) * 2.3f;
            v.Line(p.X - n.X - (along.X * 0.9f), p.Y - n.Y - (along.Y * 0.9f), p.X + n.X + (along.X * 0.9f), p.Y + n.Y + (along.Y * 0.9f), Vg.WithAlpha(Vg.Lighten(c.Grip, 0.4f), 0.7f), 0.9f);
        }

        v.Circle(low.X, low.Y, 3.8f, c.Band, line, 1);

        // Carrete, por debajo de la vara.
        var under = new Vector2(-along.Y, along.X) * (along.X >= 0 ? 1 : -1);
        var reel = hand + (along * 15) + (under * 6);
        v.Line(reel.X, reel.Y, reel.X - (under.X * 5), reel.Y - (under.Y * 5), line, 2.4f);
        v.Circle(reel.X, reel.Y, 5.6f, Vg.Darken(c.Reel, 0.2f), line, 1.1f);
        v.Circle(reel.X - 0.5f, reel.Y - 0.6f, 4.3f, c.Reel);
        for (var i = 0; i < 4; i++)
        {
            var a = turn + (i * MathF.PI / 2);
            v.Circle(reel.X + (MathF.Cos(a) * 2.6f), reel.Y + (MathF.Sin(a) * 2.6f), 0.8f, Vg.Darken(c.Reel, 0.4f));
        }

        var knob = reel + (new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * 7.6f);
        v.Line(reel.X, reel.Y, knob.X, knob.Y, line, 1.9f);
        v.Circle(knob.X, knob.Y, 2.1f, c.Knob, line, 0.9f);

        Charm(v, id, At, low, line, c, t);
    }

    /// <summary>Lo que hace especial a cada caña.</summary>
    private static void Charm(Vg v, string id, Func<float, Vector2> at, Vector2 end, uint line, Look c, float t)
    {
        switch (id)
        {
            case "bamboo":
            {
                var p = at(0.62f);
                var sway = MathF.Sin(t * 2) * 0.8f;
                foreach (var (dx, dy) in new[] { (7f, -6f), (9f, 0f) })
                {
                    v.Curve(p.X, p.Y, p.X + (dx * 0.5f), p.Y + dy - 2, p.X + dx + sway, p.Y + dy, line, 3.6f);
                    v.Curve(p.X, p.Y, p.X + (dx * 0.5f), p.Y + dy - 2, p.X + dx + sway, p.Y + dy, Vg.Col(140, 196, 92), 2.2f);
                }

                break;
            }

            case "oak":
            {
                // Bellota colgando.
                var p = end + new Vector2(0, 5 + MathF.Sin(t * 2));
                v.Line(end.X, end.Y, p.X, p.Y, line, 1);
                v.Ellipse(p.X, p.Y + 4, 2.8f, 3.6f, Vg.Col(206, 142, 78), line, 0.9f);
                v.Ellipse(p.X, p.Y + 1.4f, 3.4f, 2, Vg.Col(128, 82, 52), line, 0.9f);
                break;
            }

            case "coral":
                foreach (var (k, dx, dy) in new[] { (0.36f, -6f, -5f), (0.52f, 6f, -5f), (0.7f, -5f, -4f) })
                {
                    var p = at(k);
                    v.Line(p.X, p.Y, p.X + dx, p.Y + dy, line, 3.8f);
                    v.Circle(p.X + dx, p.Y + dy, 2.1f, c.Pole, line, 0.9f);
                    v.Line(p.X, p.Y, p.X + dx, p.Y + dy, c.Pole, 2.3f);
                }

                v.Circle(end.X, end.Y, 3.2f, Vg.Col(255, 252, 250), line, 0.9f);
                v.Circle(end.X - 1, end.Y - 1, 1, Vg.Col(200, 230, 255));
                break;
            case "captain":
            {
                // Banderín a rayas y timón en el extremo.
                var p = at(0.74f);
                var wave = MathF.Sin(t * 4) * 1.4f;
                v.Tri(p.X, p.Y - 1, p.X + 1, p.Y + 9, p.X + 13, p.Y + 5 + wave, Vg.Col(250, 246, 236), line, 1);
                v.Tri(p.X + 1, p.Y + 3, p.X + 1, p.Y + 6, p.X + 11, p.Y + 5 + wave, Vg.Col(214, 66, 70));
                for (var i = 0; i < 6; i++)
                {
                    var a = i * MathF.Tau / 6;
                    v.Line(end.X, end.Y, end.X + (MathF.Cos(a) * 5.6f), end.Y + (MathF.Sin(a) * 5.6f), line, 1.8f);
                }

                v.Ellipse(end.X, end.Y, 3.8f, 3.8f, 0, c.Band, 1.8f);
                break;
            }

            case "pompom":
            {
                // Su propia antena con pompón, y alitas en la empuñadura.
                var p = at(0.9f);
                var bob = MathF.Sin(t * 3) * 1.2f;
                v.Curve(p.X, p.Y, p.X - 5, p.Y - 5, p.X - 5 + bob, p.Y - 10, line, 1.5f);
                v.Circle(p.X - 5 + bob, p.Y - 12, 4.6f, Vg.Darken(c.Knob, 0.16f), line, 1.1f);
                v.Circle(p.X - 5.6f + bob, p.Y - 12.7f, 3.4f, c.Knob);
                v.Circle(p.X - 6.7f + bob, p.Y - 14, 1.2f, Vg.Col(255, 220, 220, 220));
                foreach (var s in new[] { -1f, 1f })
                {
                    v.Ellipse(end.X + (s * 5), end.Y - 1 + (MathF.Sin(t * 5) * 0.8f), 4, 2.5f, Vg.Col(196, 150, 236), line, 0.9f);
                    v.Ellipse(end.X + (s * 4), end.Y + 2, 2.8f, 1.8f, Vg.Col(222, 186, 248), line, 0.8f);
                }

                break;
            }

            case "star":
            {
                // Constelación a lo largo de la vara y una estrella en la punta.
                for (var i = 0; i < 5; i++)
                {
                    var p = at(0.2f + (i * 0.15f));
                    v.Star(p.X, p.Y, 1.4f + (1.2f * MathF.Abs(MathF.Sin((t * 2.4f) + (i * 1.1f)))), Vg.Col(255, 250, 200), t + i);
                }

                var q = at(1);
                v.Circle(q.X, q.Y, 9, Vg.Col(255, 236, 140, 46 + (int)(24 * MathF.Sin(t * 2))));
                v.Star(q.X, q.Y, 6.4f, line, t * 0.5f);
                v.Star(q.X, q.Y, 5, Vg.Col(255, 230, 120), t * 0.5f);
                v.Circle(end.X, end.Y, 3.6f, Vg.Col(180, 236, 255), line, 0.9f);
                break;
            }
        }
    }

    /// <summary>Mano cerrada por encima del mango: con esto se ve que lo sujeta.</summary>
    public static void Fist(Vg v, MogLook look, Vector2 at, float r, float t)
    {
        var (fur, shade) = MogPainter.FurColors(look.Fur, t);
        var line = look.Fur == "fur_shadow" ? Vg.Col(40, 32, 48) : MogPainter.Line;
        v.Ellipse(at.X, at.Y, r, r * 0.94f, shade, line, 1.3f);
        v.Ellipse(at.X - (r * 0.1f), at.Y - (r * 0.12f), r * 0.82f, r * 0.76f, fur);
        for (var i = -1; i <= 1; i++)
            v.Line(at.X + (r * 0.34f), at.Y + (i * r * 0.42f), at.X + (r * 0.8f), at.Y + (i * r * 0.4f), Vg.WithAlpha(line, 0.75f), 0.9f);
    }

    /// <summary>Icono de una caña, dentro de ±26 unidades.</summary>
    public static void RodIcon(Vg v, string id, float t)
    {
        var hand = new Vector2(-12, 12);
        var tip = new Vector2(16, -16);
        Rod(v, id, hand, Vector2.Normalize(tip - hand), tip, 0.7f, t);
    }

    // ---------------- Redes ----------------

    /// <summary>Colores de una red: palo, empuñadura, aro, malla.</summary>
    private static (uint Pole, uint Grip, uint Ring, uint Mesh) NetLook(string id) => id switch
    {
        "bamboo" => (Vg.Col(168, 200, 96), Vg.Col(196, 150, 96), Vg.Col(196, 216, 120), Vg.Col(246, 255, 236)),
        "silk" => (Vg.Col(206, 176, 214), Vg.Col(140, 96, 160), Vg.Col(236, 216, 244), Vg.Col(250, 236, 255)),
        "flower" => (Vg.Col(126, 186, 110), Vg.Col(240, 140, 170), Vg.Col(250, 178, 196), Vg.Col(255, 240, 246)),
        "ranger" => (Vg.Col(128, 84, 56), Vg.Col(74, 128, 84), Vg.Col(92, 152, 98), Vg.Col(236, 248, 220)),
        "pompom" => (Vg.Col(250, 240, 226), Vg.Col(150, 96, 200), Vg.Col(246, 200, 86), Vg.Col(255, 246, 226)),
        "moon" => (Vg.Col(74, 74, 150), Vg.Col(48, 44, 104), Vg.Col(255, 236, 160), Vg.Col(200, 226, 255)),
        _ => (Vg.Col(206, 154, 96), Vg.Col(200, 80, 76), Vg.Col(240, 196, 96), Vg.Col(250, 252, 255)),
    };

    /// <summary>El palo de la red, del extremo de abajo al aro.</summary>
    public static void Pole(Vg v, string id, Vector2 a, Vector2 b, float t)
    {
        var c = NetLook(id);
        var line = Vg.Col(66, 44, 44);
        var d = b - a;
        if (d.LengthSquared() < 1)
            return;
        var along = Vector2.Normalize(d);
        var n = new Vector2(-along.Y, along.X);
        v.Line(a.X, a.Y, b.X, b.Y, line, 5.4f);
        v.Line(a.X, a.Y, b.X, b.Y, c.Pole, 3.4f);
        v.Line(a.X - (n.X * 0.8f), a.Y - (n.Y * 0.8f), b.X - (n.X * 0.8f), b.Y - (n.Y * 0.8f), Vg.WithAlpha(Vg.Lighten(c.Pole, 0.5f), 0.7f), 1);
        var g = a + (along * MathF.Min(d.Length() * 0.42f, 20));
        v.Line(a.X, a.Y, g.X, g.Y, line, 6.8f);
        v.Line(a.X, a.Y, g.X, g.Y, c.Grip, 4.8f);
        for (var i = 0; i < 5; i++)
        {
            var p = Vector2.Lerp(a, g, (i + 0.5f) / 5);
            v.Line(p.X - (n.X * 2.2f) - along.X, p.Y - (n.Y * 2.2f) - along.Y, p.X + (n.X * 2.2f) + along.X, p.Y + (n.Y * 2.2f) + along.Y, Vg.WithAlpha(Vg.Lighten(c.Grip, 0.45f), 0.7f), 0.8f);
        }

        v.Circle(a.X, a.Y, 3.2f, c.Ring, line, 1);
        if (id == "bamboo")
        {
            for (var i = 1; i < 3; i++)
            {
                var p = Vector2.Lerp(g, b, i / 3f);
                v.Line(p.X - (n.X * 2.4f), p.Y - (n.Y * 2.4f), p.X + (n.X * 2.4f), p.Y + (n.Y * 2.4f), Vg.Col(110, 146, 60), 1.6f);
            }
        }
        else if (id == "flower")
        {
            var p = Vector2.Lerp(g, b, 0.5f);
            v.Ellipse(p.X + (n.X * 4), p.Y + (n.Y * 4), 3.4f, 2, Vg.Col(150, 208, 122), line, 0.8f);
        }
        else if (id == "pompom")
        {
            // Lazo rojo.
            var p = Vector2.Lerp(g, b, 0.3f);
            v.Tri(p.X, p.Y, p.X - 5, p.Y - 3, p.X - 5, p.Y + 3, Vg.Col(232, 86, 92), line, 0.8f);
            v.Tri(p.X, p.Y, p.X + 5, p.Y - 3, p.X + 5, p.Y + 3, Vg.Col(232, 86, 92), line, 0.8f);
        }
    }

    /// <summary>Aro con su bolsa de malla. <paramref name="bag"/>: hacia dónde cuelga la bolsa.</summary>
    public static void Hoop(Vg v, string id, Vector2 at, float rot, Vector2 r, Vector2 bag, float t)
    {
        var c = NetLook(id);
        var e = v;
        e.Origin = v.P(at);
        e.Rotation = rot;
        var (sin, cos) = MathF.SinCos(-rot);
        var tail = new Vector2((bag.X * cos) - (bag.Y * sin), (bag.X * sin) + (bag.Y * cos));
        var side = Vector2.Normalize(new Vector2(-tail.Y, tail.X));
        var mesh = Vg.WithAlpha(c.Mesh, 0.36f);
        var thread = Vg.WithAlpha(c.Mesh, 0.72f);
        Span<Vector2> pts = stackalloc Vector2[11];
        for (var i = 0; i < 11; i++)
        {
            var a = i / 10f * MathF.PI;
            var edge = side * MathF.Cos(a);
            var deep = tail * MathF.Pow(MathF.Max(0, MathF.Sin(a)), 0.8f);
            pts[i] = new Vector2(edge.X * r.X, edge.Y * r.Y) + deep;
        }

        e.Fan(tail * 0.4f, pts, mesh, Vg.Col(120, 110, 120, 150), 1);
        for (var i = 1; i < 5; i++)
        {
            var k = (i / 5f * 2) - 1;
            var p = new Vector2(side.X * r.X, side.Y * r.Y) * k;
            var q = (p * 0.25f) + (tail * (1 - (0.35f * k * k)));
            e.Line(p.X, p.Y, q.X, q.Y, thread, 0.8f);
        }

        for (var i = 1; i < 4; i++)
        {
            var k = i / 4f;
            var wide = 1 - (k * k * 0.75f);
            var p = (new Vector2(side.X * r.X, side.Y * r.Y) * wide) + (tail * k * 0.86f);
            var q = (new Vector2(-side.X * r.X, -side.Y * r.Y) * wide) + (tail * k * 0.86f);
            var m = ((p + q) / 2) + (tail * 0.14f);
            e.Curve(p.X, p.Y, m.X, m.Y, q.X, q.Y, thread, 0.8f);
        }

        if (id == "moon")
        {
            // Estrellitas enredadas en la malla.
            for (var i = 0; i < 4; i++)
            {
                var p = (tail * (0.25f + (i * 0.17f))) + (side * (i % 2 == 0 ? 5 : -5));
                e.Star(p.X, p.Y, 1 + (1.4f * MathF.Abs(MathF.Sin((t * 2.2f) + i))), Vg.Col(255, 250, 210), t + i);
            }
        }

        var line = Vg.Col(66, 44, 44);
        e.Ellipse(0, 0, r.X, r.Y, 0, line, 4.8f);
        e.Ellipse(0, 0, r.X, r.Y, 0, c.Ring, 2.8f);
        e.Arc(0, 0, r.X, r.Y, MathF.PI * 1.05f, MathF.PI * 1.5f, Vg.WithAlpha(Vg.Lighten(c.Ring, 0.6f), 0.8f), 1);
        Vector2 On(float a) => new(MathF.Cos(a) * r.X, MathF.Sin(a) * r.Y);
        switch (id)
        {
            case "silk":
                for (var i = 0; i < 6; i++)
                {
                    var p = On(i * MathF.Tau / 6);
                    e.Circle(p.X, p.Y, 1.9f, Vg.Col(255, 252, 255), line, 0.7f);
                }

                break;
            case "flower":
                foreach (var (a, big) in new[] { (-2.3f, 1f), (-0.8f, 0.8f) })
                {
                    var p = On(a);
                    for (var i = 0; i < 5; i++)
                        e.Circle(p.X + (MathF.Cos(i * MathF.Tau / 5) * 3 * big), p.Y + (MathF.Sin(i * MathF.Tau / 5) * 3 * big), 2.3f * big, Vg.Col(255, 246, 250), line, 0.7f);
                    e.Circle(p.X, p.Y, 1.8f * big, Vg.Col(250, 206, 90));
                }

                break;
            case "ranger":
                foreach (var a in new[] { -2.5f, -1.9f, -1.2f, -0.6f })
                {
                    var p = On(a);
                    var q = On(a) * 1.28f;
                    e.Line(p.X, p.Y, q.X, q.Y, line, 4);
                    e.Line(p.X, p.Y, q.X, q.Y, Vg.Col(140, 196, 104), 2.6f);
                }

                break;
            case "pompom":
            {
                var p = On(-MathF.PI / 2) - new Vector2(0, 3);
                e.Circle(p.X, p.Y, 4.8f, Vg.Col(196, 52, 62), line, 1);
                e.Circle(p.X - 0.6f, p.Y - 0.7f, 3.6f, Vg.Col(240, 78, 86));
                e.Circle(p.X - 1.7f, p.Y - 1.9f, 1.2f, Vg.Col(255, 220, 220, 220));
                foreach (var s in new[] { -1f, 1f })
                    e.Ellipse((s * r.X) + (s * 3), -2 + MathF.Sin(t * 5), 4, 2.4f, Vg.Col(206, 164, 240), line, 0.8f);
                break;
            }

            case "moon":
            {
                var p = On(-MathF.PI / 2) - new Vector2(0, 4);
                e.Circle(p.X, p.Y, 8, Vg.Col(255, 240, 170, 50));
                e.Circle(p.X, p.Y, 5, Vg.Col(255, 240, 170), line, 1);
                e.Circle(p.X + 2, p.Y - 1.2f, 3.6f, Vg.Col(92, 92, 176));
                break;
            }
        }
    }

    /// <summary>Icono de una red, dentro de ±28 unidades.</summary>
    public static void NetIcon(Vg v, string id, float t)
    {
        Pole(v, id, new Vector2(-19, 21), new Vector2(0, -1), t);
        Hoop(v, id, new Vector2(8, -9), 0.75f, new Vector2(11, 13), new Vector2(3, 21), t);
    }
}
