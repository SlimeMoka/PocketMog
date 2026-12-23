using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Postura de un animal de la granja.</summary>
public readonly record struct BeastPose(float Step, bool Walking, bool Eating, bool Sleeping, bool Ready, float Joy, bool Happy = false);

/// <summary>Los animales de la granja. Miran a la derecha, con el origen entre las patas.</summary>
public static partial class RanchPainter
{
    /// <summary>Alto de cada animal, para los globos y el cartel del nombre.</summary>
    public static float BeastHeight(string kind) => kind switch { "dodo" => 44, "karakul" => 50, "aurochs" => 60, "boar" => 36, "chocobo" => 76, "alpaca" => 72, _ => 50 };

    public static float BeastHalf(string kind) => kind switch { "dodo" => 20, "karakul" => 29, "aurochs" => 36, "boar" => 26, "chocobo" => 27, "alpaca" => 26, _ => 17 };

    public static void Beast(Vg v, string kind, BeastPose p, float t, int seed)
    {
        var half = BeastHalf(kind);
        v.Ellipse(0, 1, half, half * 0.16f, Vg.Col(30, 24, 40, 70));
        t += seed * 1.37f;
        var bob = p.Walking ? MathF.Abs(MathF.Sin(p.Step)) * -2 : p.Sleeping ? MathF.Sin(t * 1.4f) * 0.4f : MathF.Sin(t * 2) * 0.6f;
        if (p.Joy > 0)
            bob -= MathF.Abs(MathF.Sin(t * 9)) * 7 * p.Joy;
        var b = v.At(new Vector2(0, bob));
        switch (kind)
        {
            case "dodo":
                Dodo(v, b, p, t);
                break;
            case "karakul":
                Karakul(v, b, p, t);
                break;
            case "aurochs":
                Aurochs(v, b, p, t);
                break;
            case "boar":
                Boar(v, b, p, t);
                break;
            case "chocobo":
                Choco(v, b, p, t);
                break;
            case "alpaca":
                Alpaca(v, b, p, t);
                break;
            default:
                Korpokkur(v, b, p, t);
                break;
        }

        if (p.Sleeping)
        {
            for (var i = 0; i < 3; i++)
            {
                var q = ((t * 0.4f) + (i / 3f)) % 1;
                var (x, y, z) = (half * 0.6f + (q * 12), -BeastHeight(kind) - 2 - (q * 18), 2.4f + (q * 2.4f));
                var col = Vg.WithAlpha(Vg.Col(120, 130, 190), 1 - q);
                v.Line(x - z, y - z, x + z, y - z, col, 1.6f);
                v.Line(x + z, y - z, x - z, y + z, col, 1.6f);
                v.Line(x - z, y + z, x + z, y + z, col, 1.6f);
            }
        }
    }

    private static void Leg(Vg v, float x, float top, float w, uint col, uint hoof, BeastPose p, float phase)
    {
        if (p.Sleeping)
            return;
        var swing = p.Walking ? MathF.Sin(p.Step + phase) * 0.45f : 0;
        var k = v.At(new Vector2(x, top), swing);
        Round(k, -w / 2, -3, w / 2, -top, w * 0.3f, col, L, 1.6f);
        Round(k, -w / 2, -top - (w * 0.62f), w / 2, -top, w * 0.2f, hoof, L, 1.3f);
        k.Line(0, -top - (w * 0.3f), 0, -top - 0.6f, L, 1);
        k.Line((-w / 2) + 1.4f, -top - (w * 0.45f), (-w / 2) + 1.4f, -top - 1, Vg.Col(255, 255, 255, 90), 1);
        k.Line((-w / 2) + 1.7f, 1, (-w / 2) + 1.7f, -top - (w * 0.9f), Vg.Lighten(col, 0.26f), 1.1f);
        for (var i = 0; i < 3; i++)
            k.Line((-w * 0.28f) + (i * w * 0.28f), -top - (w * 0.98f), (-w * 0.34f) + (i * w * 0.32f), -top - (w * 0.6f), Vg.Darken(col, 0.3f), 1);
    }

    /// <summary>Mechoncitos que rompen el borde de un cuerpo redondo, entre dos ángulos.</summary>
    private static void Shag(Vg v, float x, float y, float rx, float ry, float a0, float a1, int n, float len, uint col)
    {
        for (var i = 0; i < n; i++)
        {
            var a = a0 + ((a1 - a0) * (i + 0.5f) / n);
            var (s, c) = MathF.SinCos(a);
            var (ox, oy) = (x + (c * rx), y + (s * ry));
            var side = new Vector2(-s, c) * (len * 0.55f);
            var tip = new Vector2(ox + (c * len) - (s * len * 0.5f), oy + (s * len) + (c * len * 0.5f));
            v.Tri(ox - side.X - c, oy - side.Y - s, ox + side.X - c, oy + side.Y - s, tip.X, tip.Y, col, L, 1.1f);
        }
    }

    /// <summary>Pinceladas de pelo o de pluma por dentro del cuerpo.</summary>
    private static void Hairs(Vg v, uint col, float w, ReadOnlySpan<Vector4> at)
    {
        foreach (var q in at)
            v.Curve(q.X, q.Y, q.X + (q.Z * 0.5f) - (q.W * 0.12f), q.Y + (q.W * 0.5f) + (q.Z * 0.12f), q.X + q.Z, q.Y + q.W, col, w);
    }

    /// <summary>Un rizo de lana: la vuelta oscura y, por dentro, el brillo.</summary>
    private static void Curl(Vg v, float x, float y, float r, uint wool)
    {
        v.Arc(x, y, r, r * 0.86f, 0.3f, 4.7f, Vg.Darken(wool, 0.2f), 1.4f);
        v.Arc(x + (r * 0.1f), y, r * 0.48f, r * 0.42f, 0.9f, 5.6f, Vg.Darken(wool, 0.2f), 1.2f);
        v.Arc(x, y, r * 1.26f, r * 1.1f, 3.5f, 4.8f, Vg.Col(255, 255, 255, 170), 1.3f);
    }

    /// <summary>Cascabel dorado.</summary>
    private static void Jingle(Vg v, float x, float y, float r)
    {
        v.Circle(x, y, r, Gold, L, 1.3f);
        v.Line(x - (r * 0.7f), y + (r * 0.15f), x + (r * 0.7f), y + (r * 0.15f), L, 0.9f);
        v.Circle(x, y + (r * 0.5f), r * 0.2f, L);
        v.Circle(x - (r * 0.34f), y - (r * 0.4f), r * 0.24f, Vg.Col(255, 255, 255, 220));
    }

    private static void BeastEye(Vg v, float x, float y, float r, BeastPose p, float t)
    {
        if (p.Sleeping || p.Happy || p.Joy > 0.4f)
        {
            v.Arc(x, y, r, r * 0.8f, p.Sleeping ? 0.2f : MathF.PI + 0.2f, p.Sleeping ? MathF.PI - 0.2f : MathF.Tau - 0.2f, L, 1.5f);
            return;
        }

        if (t % 3.7f < 0.13f)
        {
            v.Line(x - r, y, x + r, y, L, 1.5f);
            return;
        }

        r *= 1.12f;
        v.Ellipse(x, y, r * 0.88f, r, L);
        v.Ellipse(x, y + (r * 0.34f), r * 0.6f, r * 0.46f, Vg.Col(136, 88, 78));
        v.Ellipse(x, y + (r * 0.12f), r * 0.42f, r * 0.46f, Vg.Col(44, 28, 44));
        v.Circle(x + (r * 0.24f), y - (r * 0.38f), r * 0.36f, Craft.White);
        v.Circle(x - (r * 0.3f), y + (r * 0.36f), r * 0.16f, Vg.Col(255, 255, 255, 220));
    }

    private static float Nod(BeastPose p, float t) => p.Sleeping ? 10 : p.Eating ? 11 + (MathF.Sin(t * 7) * 2.4f) : 0;

    private static void Dodo(Vg v, Vg b, BeastPose p, float t)
    {
        var plume = Vg.Col(126, 150, 206);
        var beak = Vg.Col(255, 178, 84);
        foreach (var (x, ph) in new[] { (-4f, 0f), (5f, MathF.PI) })
        {
            if (p.Sleeping)
                break;
            var k = v.At(new Vector2(x, -10), p.Walking ? MathF.Sin(p.Step + ph) * 0.5f : 0);
            k.Line(0, -2, 0, 9, L, 4.4f);
            k.Line(0, -2, 0, 9, beak, 2.4f);
            k.Line(-2, 9.4f, 6, 9.4f, L, 3.6f);
            k.Line(-1, 9.2f, 5, 9.2f, beak, 1.8f);
            foreach (var y in new[] { 1.4f, 4, 6.6f })
                k.Line(-1, y, 1, y, Vg.Darken(beak, 0.34f), 0.8f);
            k.Line(5.4f, 9.6f, 7.6f, 10, L, 1.4f);
            k.Line(2, 9.6f, 3.4f, 11, L, 1.4f);
        }

        if (p.Sleeping)
            b = b.At(new Vector2(0, 8));
        if (p.Ready)
        {
            // El huevo que asoma.
            var e = v.At(new Vector2(-15, -7), -0.2f);
            e.Ellipse(0, 0, 6, 7.6f, Vg.Col(255, 246, 226), L, 1.5f);
            e.Circle(-1.6f, -2, 1.2f, Vg.Col(214, 176, 140));
            e.Circle(2, 2, 1, Vg.Col(214, 176, 140));
        }

        for (var i = 0; i < 3; i++)
            MogPainter.Leaf(b.At(new Vector2(-15, -20), -0.5f + (i * 0.5f) + (MathF.Sin(t * 3) * 0.06f)), new Vector2(-12, -6), 5, i == 1 ? Vg.Col(240, 240, 252) : Vg.Lighten(plume, 0.2f), L);
        b.Ellipse(0, -18, 18, 14, plume, L, 1.8f);
        b.Ellipse(3, -13, 12, 8, Vg.Col(226, 232, 248));

        // Pechera de plumón y lomo de plumas en escamas.
        for (var row = 0; row < 3; row++)
        {
            for (var i = 0; i < 4 - row; i++)
                b.Arc(-2 + (i * 5) + (row * 2.2f), -15.6f + (row * 3.6f), 2.6f, 2.3f, 0.25f, MathF.PI - 0.25f, Vg.Col(166, 180, 218), 1.1f);
        }

        foreach (var (x, y) in new[] { (-11f, -25f), (-5f, -28.4f), (2f, -28.6f), (-14f, -19f), (8f, -24.6f) })
            b.Arc(x, y, 3, 2.6f, 0.3f, MathF.PI - 0.2f, Vg.Darken(plume, 0.24f), 1.2f);
        b.Curve(-9, -29, -1, -32.4f, 7, -29.6f, Vg.Col(255, 255, 255, 120), 1.8f);
        var wing = b.At(new Vector2(-3, -22), p.Joy > 0 ? MathF.Sin(t * 20) * 0.5f : MathF.Sin(t * 2) * 0.05f);
        wing.Fan(new Vector2(-3, 3), Soft(new(6, -2), new(-4, -5), new(-13, 2), new(-9, 5), new(-11, 9), new(-3, 9), new(5, 6)), Vg.Darken(plume, 0.16f), L, 1.5f);
        wing.Curve(-9, 1, -3, -1.4f, 3, -0.4f, Vg.Lighten(plume, 0.3f), 1.3f);
        wing.Curve(-8, 5.4f, -3, 3, 3, 2.6f, Vg.Darken(plume, 0.36f), 1.1f);
        wing.Curve(-7, 8, -2, 6, 3, 5, Vg.Darken(plume, 0.36f), 1.1f);
        var n = Nod(p, t);
        var h = b.At(new Vector2(12, -32 + n), n * 0.03f);
        h.Circle(0, 0, 10, Vg.Lighten(plume, 0.1f), L, 1.7f);
        for (var i = 0; i < 3; i++)
            MogPainter.Leaf(h.At(new Vector2(-1 + (i * 2), -9), -0.5f + (i * 0.4f)), new Vector2(0, -8), 3, Vg.Col(240, 240, 252), L);
        h.Fan(new Vector2(12, 2), Soft(new(6, -4), new(14, -5), new(19, 1), new(17, 8), new(13, 4), new(6, 5)), beak, L, 1.6f);
        h.Curve(7, 1, 12, 2.4f, 16, 2.6f, Vg.Darken(beak, 0.4f), 1.1f);
        h.Curve(8, -2.6f, 12, -3.4f, 15.6f, -0.6f, Vg.Col(255, 246, 210, 210), 1.5f);
        h.Ellipse(10, -0.6f, 1, 0.7f, Vg.Darken(beak, 0.5f));
        h.Fan(new Vector2(15.4f, 4.4f), Soft(new(14, 1.4f), new(18.6f, 1.2f), new(17, 7.6f), new(14.4f, 4.6f)), Vg.Darken(beak, 0.24f));
        Hairs(h, Vg.Darken(plume, 0.16f), 1.1f, stackalloc Vector4[] { new(-7, -3, -1.6f, 3), new(-6, 2, -1.4f, 3), new(-4.6f, 6, 0.4f, 2.6f), new(-1, 7, 1.6f, 2) });
        h.Curve(-5, -6, -1, -8.6f, 4, -7.6f, Vg.Col(255, 255, 255, 130), 1.6f);
        h.Ellipse(0, 4.6f, 3, 1.8f, Vg.Col(255, 150, 160, 150));
        BeastEye(h, 2.6f, -1.4f, 2.5f, p, t);
    }

    private static void Karakul(Vg v, Vg b, BeastPose p, float t)
    {
        var skin = Vg.Col(112, 92, 100);
        var wool = p.Ready ? Vg.Col(255, 250, 238) : Vg.Col(240, 230, 216);
        var k = p.Ready ? 1.14f : 0.92f;
        foreach (var (x, ph) in new[] { (-14f, 0f), (-5f, MathF.PI), (9f, MathF.PI), (17f, 0f) })
            Leg(v, x, -14, 6.4f, skin, Vg.Darken(skin, 0.4f), p, ph);
        if (p.Sleeping)
            b = b.At(new Vector2(0, 11));
        var puffs = new (float X, float Y, float R)[] { (-20, -24, 9), (-14, -35, 10), (-1, -39, 11), (12, -35, 10), (18, -25, 9), (10, -16, 9), (-3, -14, 10), (-14, -16, 9) };
        foreach (var (x, y, r) in puffs)
            b.Circle(x * k, -26 + ((y + 26) * k), r * k, L);
        foreach (var (x, y, r) in puffs)
            b.Circle(x * k, -26 + ((y + 26) * k), (r * k) - 1.8f, wool);
        b.Ellipse(-1, -26, 20 * k, 13 * k, wool);
        foreach (var (x, y, r) in new[] { (-14f, -33f, 3.6f), (-4f, -38f, 3.8f), (7f, -36.6f, 3.6f), (13f, -29f, 3.4f), (-18f, -24f, 3.2f), (-8f, -26.4f, 3.8f), (3f, -28f, 4f), (9f, -19.6f, 3.2f), (-2f, -18f, 3.4f), (-12f, -17f, 3f) })
            Curl(b, x * k, -26 + ((y + 26) * k), r, wool);
        b.Ellipse(-2, -15 * k, 15 * k, 3.4f, Vg.WithAlpha(Vg.Darken(wool, 0.3f), 0.35f));
        b.Circle(-24 * k, -25, 5.4f, wool, L, 1.5f);
        Curl(b, -24 * k, -25, 2.6f, wool);
        var n = Nod(p, t);
        var h = b.At(new Vector2(23, -34 + n), n * 0.025f);
        foreach (var s in new[] { -1, 1 })
        {
            var e = h.At(new Vector2(s * 7, -4), s * (1.1f + (MathF.Sin((t * 2.3f) + s) * 0.08f)));
            e.Ellipse(0, -5, 3, 6.4f, skin, L, 1.4f);
            e.Ellipse(0, -5, 1.4f, 4, Vg.Col(222, 150, 160));
        }

        // Collar con cascabel.
        h.Curve(-6, 9, 0, 13.4f, 8, 10, L, 4.6f);
        h.Curve(-6, 9, 0, 13.4f, 8, 10, Vg.Col(222, 84, 92), 2.6f);
        Jingle(h, 1, 15, 3.2f);

        // Cuernos enroscados.
        h.Ellipse(1, 1, 8.6f, 10.4f, skin, L, 1.7f);
        h.Curve(-4.6f, -4, -5.6f, 2, -3.4f, 7, Vg.Lighten(skin, 0.2f), 1.3f);
        foreach (var s in new[] { -1f, 1f })
        {
            h.Circle(s * 7.4f, -5, 5, Vg.Col(222, 194, 150), L, 1.4f);
            h.Arc(s * 7.4f, -5, 2.4f, 2.4f, 0, 5, Vg.Col(160, 124, 90), 1.3f);
            for (var i = 0; i < 5; i++)
            {
                var (sn, cs) = MathF.SinCos(2.4f + (i * 0.8f));
                h.Line((s * 7.4f) + (cs * 3.3f), -5 + (sn * 3.3f), (s * 7.4f) + (cs * 4.5f), -5 + (sn * 4.5f), Vg.Col(160, 124, 90), 1);
            }
        }

        h.Circle(-3, -9, 5, wool, L, 1.4f);
        h.Circle(4, -9.6f, 5, wool, L, 1.4f);
        h.Ellipse(0.5f, -8, 6, 3.6f, wool);
        Curl(h, -3, -9.4f, 2.4f, wool);
        Curl(h, 4, -10, 2.4f, wool);
        BeastEye(h, -2, 0, 2, p, t);
        BeastEye(h, 5, 0, 2, p, t);
        h.Ellipse(2.2f, 7, 4.4f, 3, Vg.Lighten(skin, 0.24f));
        h.Curve(0.6f, 6, 2.2f, 7.8f, 3.8f, 6, L, 1.2f);
        h.Ellipse(2.2f, 5.2f, 1.6f, 1, Vg.Col(250, 160, 170), L, 0.8f);
        h.Ellipse(-4, 4.6f, 2, 1.2f, Vg.Col(255, 150, 150, 110));
        h.Ellipse(7.6f, 4.6f, 1.6f, 1.2f, Vg.Col(255, 150, 150, 110));
    }

    private static void Aurochs(Vg v, Vg b, BeastPose p, float t)
    {
        var hide = Vg.Col(176, 122, 88);
        var pale = Vg.Col(246, 230, 208);
        foreach (var (x, ph) in new[] { (-20f, 0f), (-10f, MathF.PI), (11f, MathF.PI), (20f, 0f) })
            Leg(v, x, -17, 8.4f, Vg.Darken(hide, 0.1f), Vg.Col(84, 64, 64), p, ph);
        if (p.Sleeping)
            b = b.At(new Vector2(0, 14));
        b.Curve(-30, -36, -40, -30, -36 + (MathF.Sin(t * 2.4f) * 4), -16, L, 3.4f);
        var tuft = b.At(new Vector2(-36 + (MathF.Sin(t * 2.4f) * 4), -17), MathF.Sin(t * 2.4f) * 0.16f);
        foreach (var a in new[] { 0.34f, -0.34f, 0f })
            tuft.At(Vector2.Zero, a).Fan(new Vector2(0, 4), Soft(new(0, -1), new(3, 4), new(0, 10), new(-3, 4)), Vg.Darken(hide, 0.3f), L, 1.2f);
        if (p.Ready)
        {
            b.Ellipse(-7, -13, 9, 6, Vg.Col(255, 190, 196), L, 1.5f);
            foreach (var x in new[] { -11f, -7f, -3f })
                b.Circle(x, -7.4f, 1.7f, Vg.Col(246, 160, 172), L, 1);
        }

        b.Fan(new Vector2(-2, -30), Soft(new(-32, -30), new(-26, -46), new(-6, -46), new(10, -52), new(27, -42), new(29, -24), new(16, -13), new(-20, -13)), hide, L, 1.9f);
        b.Fan(new Vector2(-14, -34), Soft(new(-23, -35), new(-16, -42), new(-6, -39), new(-5, -31), new(-14, -27), new(-21, -29)), pale);
        b.Fan(new Vector2(4, -22), Soft(new(-4, -22), new(2, -28), new(11, -25), new(11, -18), new(3, -16)), pale);
        b.Fan(new Vector2(-24, -20), Soft(new(-29, -22), new(-24, -25), new(-19, -21), new(-23, -16)), pale);
        b.Curve(-20, -15, -4, -12.6f, 15, -15, Vg.WithAlpha(Vg.Darken(hide, 0.4f), 0.5f), 3.4f);
        Hairs(b, Vg.Darken(hide, 0.24f), 1.2f, stackalloc Vector4[] { new(-28, -30, -1, 5), new(-1, -40, -1, 5), new(3, -36, -1, 5), new(-26, -38, -2, 4), new(-13, -21, -1, 4), new(-9, -19, -1, 4), new(9, -34, -0.6f, 5) });
        Hairs(b, Vg.Lighten(hide, 0.2f), 1.2f, stackalloc Vector4[] { new(1, -44, -1, 4), new(6, -46, -1, 4), new(-22, -43, -1.4f, 3) });

        // Melena espesa en el cuello.
        Shag(b, 19, -31, 11, 17, 0.7f, 1.95f, 5, 5, Vg.Darken(hide, 0.14f));
        Hairs(b, Vg.Darken(hide, 0.3f), 1.3f, stackalloc Vector4[] { new(14, -44, -1, 7), new(19, -36, -1, 8), new(13, -32, 0, 7), new(23, -28, -1, 8), new(18, -24, -1, 6) });
        b.Curve(-24, -42, -6, -44, 8, -49, Vg.Col(255, 255, 255, 90), 2.2f);
        var n = Nod(p, t) * 1.3f;
        var h = b.At(new Vector2(31, -40 + n), n * 0.018f);
        foreach (var s in new[] { -1, 1 })
        {
            h.Circle(s * 17, -23, 3.2f, L);
            h.Curve(s * 7, -9, s * 19, -10, s * 17, -23, L, 6.4f);
            h.Circle(s * 17, -23, 1.9f, Vg.Col(196, 160, 124));
            h.Curve(s * 7, -9, s * 19, -10, s * 17, -23, Vg.Col(250, 236, 206), 3.8f);
            foreach (var (x, y) in new[] { (10.6f, -10f), (13.4f, -11.2f), (15.6f, -13.6f) })
                h.Line((s * x) - 0.6f, y - 1.8f, (s * x) + 0.6f, y + 1.8f, Vg.Col(196, 160, 124), 1);
            h.Line(s * 16.4f, -20, s * 16.8f, -16, Vg.Col(255, 255, 255, 200), 1.1f);
            h.At(new Vector2(s * 9, -3), s * (1.2f + (MathF.Sin((t * 2) + s) * 0.1f))).Ellipse(0, -6, 3.6f, 7, hide, L, 1.5f);
            h.At(new Vector2(s * 9, -3), s * (1.2f + (MathF.Sin((t * 2) + s) * 0.1f))).Ellipse(0, -6, 1.8f, 4.4f, Vg.Col(240, 170, 168));
        }

        // Flequillo.
        h.Fan(Vector2.Zero, Soft(new(-10, -6), new(0, -12), new(10, -6), new(9, 8), new(0, 13), new(-9, 8)), hide, L, 1.8f);
        h.Fan(new Vector2(0, -8), new Vector2[] { new(-9, -8), new(0, -13), new(9, -8), new(6, -2), new(3, -5), new(0, 0), new(-3, -5), new(-6, -2) }, Vg.Darken(hide, 0.24f), L, 1.3f);
        Hairs(h, Vg.Darken(hide, 0.46f), 1, stackalloc Vector4[] { new(-5, -9, 0.6f, 4), new(0, -11, 0, 8), new(5, -9, -0.6f, 4), new(-2.4f, -10, 0.4f, 5), new(2.4f, -10, -0.4f, 5) });
        h.Ellipse(-7, 4.6f, 2.4f, 1.5f, Vg.Col(255, 140, 130, 140));
        h.Ellipse(7, 4.6f, 2.4f, 1.5f, Vg.Col(255, 140, 130, 140));
        h.Ellipse(0, 9, 8.6f, 5.8f, Vg.Col(252, 206, 196), L, 1.5f);
        h.Ellipse(-1.6f, 5.8f, 3.6f, 1.1f, Vg.Col(255, 255, 255, 170));
        h.Curve(-3, 12.4f, 0, 13.8f, 3, 12.4f, L, 1.1f);
        h.Ellipse(-3, 8.4f, 1.3f, 1.7f, L);
        h.Ellipse(3, 8.4f, 1.3f, 1.7f, L);
        BeastEye(h, -4.8f, 0.6f, 2.2f, p, t);
        BeastEye(h, 4.8f, 0.6f, 2.2f, p, t);

        // Cencerro.
        h.Curve(-8, 11, 0, 18.4f, 8, 11, L, 4.4f);
        h.Curve(-8, 11, 0, 18.4f, 8, 11, Vg.Col(92, 140, 200), 2.4f);
        Block(h, -4, 15, 4, 22, 2, Gold, 1.4f);
        h.Line(-2, 16.6f, -2, 20, Vg.Col(255, 255, 255, 180), 1);
        h.Circle(0, 22.6f, 1.5f, L);
    }

    private static void Boar(Vg v, Vg b, BeastPose p, float t)
    {
        var hide = Vg.Col(236, 162, 146);
        var stripe = Vg.Col(186, 110, 100);
        foreach (var (x, ph) in new[] { (-13f, 0f), (-5f, MathF.PI), (8f, MathF.PI), (15f, 0f) })
            Leg(v, x, -10, 6, Vg.Darken(hide, 0.12f), Vg.Col(120, 80, 84), p, ph);
        if (p.Sleeping)
            b = b.At(new Vector2(0, 8));
        b.Arc(-25, -21, 4, 4, 0.4f + (MathF.Sin(t * 6) * 0.3f), 5.6f, L, 3.4f);
        b.Arc(-25, -21, 4, 4, 0.4f + (MathF.Sin(t * 6) * 0.3f), 5.6f, hide, 1.5f);
        b.Ellipse(-2, -19, 22, 13.4f, hide, L, 1.8f);
        b.Ellipse(-1, -11.6f, 15, 4, Vg.Lighten(hide, 0.24f));
        foreach (var x in new[] { -16f, -9f, -2f, 5f })
        {
            b.Curve(x, -29, x - 3, -24, x - 1, -18, stripe, 2.8f);
            b.Curve(x + 1.6f, -29, x - 1.2f, -24, x + 0.6f, -20, Vg.Lighten(hide, 0.24f), 1);
        }

        Hairs(b, Vg.Darken(hide, 0.2f), 1.1f, stackalloc Vector4[] { new(-20, -20, -1, 4), new(-13, -15, -1, 3), new(-6, -14, -1, 3), new(2, -14, -1, 3), new(8, -16, -1, 3), new(-19, -25, -1, 3) });
        for (var i = 0; i < 5; i++)
            b.Tri(-12 + (i * 5), -30 - (i % 2), -8 + (i * 5), -31, -11 + (i * 5), -36, stripe, L, 1.1f);
        var n = Nod(p, t) * 0.7f;
        var h = b.At(new Vector2(17, -20 + n), n * 0.03f);
        h.Circle(0, 0, 11, hide, L, 1.8f);
        foreach (var x in new[] { -6f, 4f })
        {
            var e = h.At(new Vector2(x, -8), (x < 0 ? -0.4f : 0.3f) + (MathF.Sin((t * 3) + x) * 0.08f));
            e.Tri(-4.4f, 2, 4.4f, 2, 0, -9, Vg.Darken(hide, 0.14f), L, 1.5f);
            e.Tri(-2.2f, 1, 2.2f, 1, 0, -5.4f, Vg.Col(255, 186, 184));
        }

        h.Ellipse(9, 3, 5.4f, 6, Vg.Lighten(hide, 0.2f), L, 1.6f);
        h.Ellipse(8, 2.4f, 1.1f, 1.8f, L);
        h.Ellipse(11, 2.4f, 1.1f, 1.8f, L);
        h.Ellipse(8, 0, 2.6f, 1.2f, Vg.Col(255, 255, 255, 150));
        Shag(h, 0, 0, 10, 10, 1.9f, 3.4f, 4, 4, Vg.Darken(hide, 0.08f));
        Hairs(h, stripe, 1.3f, stackalloc Vector4[] { new(-2, -10, 0, 4), new(1.4f, -10.4f, 0.4f, 4.4f), new(4.6f, -9.4f, 0.4f, 3) });
        h.Curve(3, 8.6f, 6, 10, 9, 8.6f, L, 1.2f);
        h.Tri(3, 8, 6.6f, 8, 5.4f, 2.6f, Craft.White, L, 1.1f);
        h.Ellipse(-3, 4, 3, 2, Vg.Col(255, 120, 130, 150));
        BeastEye(h, 0.6f, -2, 2.3f, p, t);
        if (p.Ready)
        {
            // Ha encontrado trufa.
            var f = v.At(new Vector2(27, -4));
            f.Ellipse(0, 3, 9, 2.6f, Vg.Col(126, 82, 58), L, 1.1f);
            Product(f.At(Vector2.Zero, 0, 0.42f), "truffle", t);
        }
    }

    private static void Choco(Vg v, Vg b, BeastPose p, float t)
    {
        var y0 = Vg.Col(255, 214, 80);
        var leg = Vg.Col(244, 160, 70);
        foreach (var (x, ph) in new[] { (-6f, 0f), (4f, MathF.PI) })
        {
            if (p.Sleeping)
                break;
            var k = v.At(new Vector2(x, -20), p.Walking ? MathF.Sin(p.Step + ph) * 0.5f : 0);
            k.Line(0, -4, 0, 18, L, 5.6f);
            k.Line(0, -4, 0, 18, leg, 3.2f);
            k.Line(-4, 19, 8, 19, L, 4.4f);
            k.Line(-3, 18.8f, 7, 18.8f, leg, 2.2f);
            foreach (var y in new[] { 1f, 5, 9, 13 })
                k.Line(-1.4f, y, 1.4f, y, Vg.Darken(leg, 0.3f), 0.9f);
            k.Line(-0.8f, 0, -0.8f, 15, Vg.Lighten(leg, 0.36f), 0.8f);
            k.Line(8, 19, 11, 19.6f, L, 1.8f);
            k.Line(3, 19, 5.4f, 21, L, 1.8f);
        }

        if (p.Sleeping)
            b = b.At(new Vector2(0, 17));
        for (var i = 0; i < 4; i++)
            MogPainter.Leaf(b.At(new Vector2(-16, -34), -0.5f + (i * 0.36f) + (MathF.Sin(t * 2.4f) * 0.05f)), new Vector2(-19, -10), 7, i % 2 == 0 ? Vg.Lighten(y0, 0.24f) : y0, L);
        b.Ellipse(-2, -32, 20, 16, y0, L, 1.9f);
        var n = Nod(p, t) * 1.8f;
        var neck = new Vector2(15, -58 + n);
        b.Curve(9, -34, 18, -46, neck.X, neck.Y, L, 15);
        b.Curve(9, -34, 18, -46, neck.X, neck.Y, y0, 11.4f);
        b.Ellipse(8, -34, 9, 10, y0);

        // Plumón del pecho en capas y gola en el cuello.
        for (var row = 0; row < 3; row++)
        {
            for (var i = 0; i < 4 - row; i++)
                b.Arc(1.6f + (i * 4.6f) + (row * 1.4f), -31 + (row * 4.4f), 2.6f, 2.8f, 0.2f, MathF.PI - 0.2f, Vg.Darken(y0, 0.2f), 1.2f);
        }

        Hairs(b, Vg.Darken(y0, 0.18f), 1.3f, stackalloc Vector4[] { new(11, -44, 1.6f, 4), new(15, -47, 1.4f, 4), new(13, -52, 1.6f, 4), new(17, -53, 1.2f, 4), new(-12, -44, -3, 3), new(-6, -47, -3, 2.4f) });
        b.Curve(-10, -45, -2, -49.6f, 5, -47, Vg.Col(255, 255, 255, 150), 2);
        for (var i = 0; i < 4; i++)
            MogPainter.Leaf(b.At(new Vector2(8 + (i * 4), -45.4f + (i * 0.8f)), 0.5f - (i * 0.34f)), new Vector2(0, 9), 4.6f, i % 2 == 0 ? Vg.Lighten(y0, 0.36f) : Vg.Lighten(y0, 0.2f), L);
        var wing = b.At(new Vector2(-1, -39), p.Joy > 0 ? MathF.Sin(t * 18) * 0.4f : MathF.Sin(t * 2) * 0.04f);
        wing.Fan(new Vector2(-6, 6), Soft(new(8, -1), new(-5, -5), new(-20, 0), new(-15, 5), new(-19, 10), new(-10, 11), new(-8, 16), new(3, 13)), Vg.Darken(y0, 0.12f), L, 1.6f);
        wing.Curve(-13, 4, -5, 5, 2, 3, Vg.Darken(y0, 0.32f), 1.2f);
        wing.Curve(-11, 9, -4, 10, 2, 8, Vg.Darken(y0, 0.32f), 1.2f);
        var h = b.At(neck, n * 0.012f);
        for (var i = 0; i < 3; i++)
            MogPainter.Leaf(h.At(new Vector2(-4 + (i * 3), -8), -0.9f + (i * 0.4f) + (MathF.Sin((t * 3) + i) * 0.06f)), new Vector2(-3, -14), 5, i == 1 ? Vg.Lighten(y0, 0.3f) : y0, L);
        h.Circle(0, 0, 10.6f, y0, L, 1.8f);
        h.Fan(new Vector2(12, 3), Soft(new(6, -4), new(15, -4), new(22, 3), new(14, 7), new(6, 7)), leg, L, 1.7f);
        h.Line(8, 2.4f, 19, 3, Vg.Darken(leg, 0.4f), 1.2f);
        h.Curve(9, -2.4f, 13, -3, 18, 0.4f, Vg.Col(255, 240, 190, 220), 1.6f);
        h.Ellipse(11, -0.4f, 1.2f, 0.8f, Vg.Darken(leg, 0.5f));
        h.Curve(-7, -5, -3, -9, 3, -8.4f, Vg.Col(255, 255, 255, 170), 1.7f);
        Hairs(h, Vg.Darken(y0, 0.16f), 1.1f, stackalloc Vector4[] { new(-7.6f, -1, -0.6f, 3), new(-6.4f, 3.4f, 0.6f, 3), new(-3, 7, 1.6f, 2) });
        h.Ellipse(1, 5.4f, 3, 1.9f, Vg.Col(255, 140, 110, 150));
        BeastEye(h, 3, -1.6f, 2.9f, p, t);
        if (p.Ready)
        {
            Product(v.At(new Vector2(-24, -8), 0.5f + (MathF.Sin(t * 1.6f) * 0.08f), 0.5f), "plume", t);
        }
    }

    private static void Alpaca(Vg v, Vg b, BeastPose p, float t)
    {
        var wool = p.Ready ? Vg.Col(255, 236, 214) : Vg.Col(242, 214, 188);
        var skin = Vg.Col(214, 170, 142);
        var k = p.Ready ? 1.1f : 0.92f;
        foreach (var (x, ph) in new[] { (-13f, 0f), (-5f, MathF.PI), (6f, MathF.PI), (13f, 0f) })
            Leg(v, x, -19, 6.4f, Vg.Lighten(skin, 0.2f), Vg.Col(120, 92, 88), p, ph);
        if (p.Sleeping)
            b = b.At(new Vector2(0, 15));
        var body = new (float X, float Y, float R)[] { (-18, -29, 8), (-12, -38, 9), (0, -40, 9), (10, -36, 9), (13, -26, 8), (2, -20, 9), (-10, -20, 9) };
        foreach (var (x, y, r) in body)
            b.Circle(x * k, -29 + ((y + 29) * k), r * k, L);
        foreach (var (x, y, r) in body)
            b.Circle(x * k, -29 + ((y + 29) * k), (r * k) - 1.8f, wool);
        b.Ellipse(-2, -29, 17 * k, 12 * k, wool);
        b.Circle(-22 * k, -33, 4.6f, wool, L, 1.4f);
        foreach (var (x, y, r) in new[] { (-16f, -31f, 3f), (-15f, -22f, 3f), (-6f, -18f, 3.2f), (4f, -18.4f, 3f), (11f, -25f, 3f), (10f, -35f, 3.2f) })
            Curl(b, x * k, -29 + ((y + 29) * k), r, wool);
        b.Ellipse(-1, -14.6f * k, 12 * k, 2.6f, Vg.WithAlpha(Vg.Darken(wool, 0.3f), 0.4f));
        var n = Nod(p, t) * 1.9f;
        var top = new Vector2(18, -60 + n);
        b.Curve(11, -34, 19, -44, top.X, top.Y, L, 16.4f);
        b.Curve(11, -34, 19, -44, top.X, top.Y, wool, 13);
        b.Ellipse(8, -32, 9, 9, wool);
        foreach (var (u, s) in new[] { (0.2f, -1f), (0.4f, 1f), (0.58f, -1f), (0.76f, 1f) })
            Curl(b, (11 * (1 - u) * (1 - u)) + (38 * u * (1 - u)) + (top.X * u * u) + (s * 2.6f), (-34 * (1 - u) * (1 - u)) - (88 * u * (1 - u)) + (top.Y * u * u), 2.5f, wool);

        // Mantita del pueblo.
        b.Poly(new Vector2[] { new(-13, -42), new(3, -44), new(5, -26), new(-13, -25) }, Vg.Col(214, 92, 98), L, 1.5f);
        b.Line(-12.6f, -36, 3.8f, -37.4f, Gold, 2);
        b.Line(-12.8f, -31, 4.4f, -32, Vg.Col(96, 178, 170), 2);
        for (var i = 0; i < 5; i++)
        {
            // Rombos, puntadas y borlas.
            var x = -10.6f + (i * 3.5f);
            b.Poly(new Vector2[] { new(x - 1.4f, -33.8f), new(x, -35.4f), new(x + 1.4f, -33.8f), new(x, -32.4f) }, i % 2 == 0 ? Vg.Col(255, 240, 200) : Vg.Col(120, 200, 190));
            b.Line(x - 0.8f, -40.4f, x + 0.8f, -41, Vg.Col(255, 230, 190), 1.1f);
            b.Line(x, -25.6f, x + (MathF.Sin((t * 2) + i) * 0.4f), -21.6f, L, 2.4f);
            b.Line(x, -25.6f, x + (MathF.Sin((t * 2) + i) * 0.4f), -22, i % 2 == 0 ? Gold : Vg.Col(96, 178, 170), 1.3f);
        }

        // Pompones de colores al cuello.
        for (var i = 0; i < 4; i++)
            b.Circle(9.4f + (i * 3.8f), -44.6f + (MathF.Abs(i - 1.5f) * -1.2f) + (n * 0.2f), 2.5f, Vg.Hsv(0.02f + (i * 0.24f), 0.5f, 0.98f), L, 1.1f);
        var h = b.At(top, n * 0.012f);
        foreach (var x in new[] { -5f, 3f })
            h.At(new Vector2(x, -7), (x * 0.05f) + (MathF.Sin((t * 2.6f) + x) * 0.06f)).Ellipse(0, -7, 3, 7.4f, wool, L, 1.5f);
        foreach (var x in new[] { -5f, 3f })
            h.At(new Vector2(x, -7), (x * 0.05f) + (MathF.Sin((t * 2.6f) + x) * 0.06f)).Ellipse(0, -7, 1.3f, 4.6f, Vg.Col(250, 180, 180));
        h.Circle(0, 0, 9.4f, wool, L, 1.7f);
        h.Circle(-3, -7, 5, Vg.Lighten(wool, 0.3f), L, 1.4f);
        h.Circle(3.6f, -7.4f, 5, Vg.Lighten(wool, 0.3f), L, 1.4f);
        h.Ellipse(0.4f, -5.6f, 6, 3, Vg.Lighten(wool, 0.3f));
        Curl(h, -3, -7.4f, 2.6f, wool);
        Curl(h, 3.8f, -8, 2.6f, wool);
        Curl(h, -5, 2.4f, 1.9f, wool);
        h.Ellipse(7, 3, 6, 4.8f, Vg.Lighten(skin, 0.24f), L, 1.5f);
        h.Ellipse(10, 1.4f, 1.6f, 1.2f, L);
        h.Curve(6, 5, 8.6f, 6, 11, 4.4f, L, 1.2f);
        h.Ellipse(-1, 4.4f, 2.6f, 1.7f, Vg.Col(255, 140, 140, 150));
        BeastEye(h, 2, -0.6f, 2.4f, p, t);
    }

    private static void Korpokkur(Vg v, Vg b, BeastPose p, float t)
    {
        var skin = Vg.Col(234, 240, 200);
        var leaf = Vg.Col(126, 190, 96);
        foreach (var (x, ph) in new[] { (-5f, 0f), (5f, MathF.PI) })
        {
            if (p.Sleeping)
                break;
            var lift = p.Walking ? MathF.Max(0, MathF.Sin(p.Step + ph)) * 3 : 0;
            v.Ellipse(x + 1, -3 - lift, 4.6f, 3.6f, Vg.Darken(skin, 0.14f), L, 1.4f);
        }

        if (p.Sleeping)
            b = b.At(new Vector2(0, 4));
        b.Fan(new Vector2(0, -16), Soft(new(-12, -10), new(-11, -24), new(0, -30), new(11, -24), new(12, -10), new(0, -4)), skin, L, 1.8f);
        b.Ellipse(-4, -20, 3, 4, Vg.Col(255, 255, 255, 120));
        b.Ellipse(1, -7.6f, 7.4f, 2.4f, Vg.WithAlpha(Vg.Darken(skin, 0.3f), 0.4f));
        foreach (var (x, y) in new[] { (-9f, -10f), (-6.4f, -8.2f), (8.6f, -9f), (-1f, -26.6f), (3f, -26f) })
            b.Circle(x, y, 0.8f, Vg.Darken(skin, 0.24f));

        // Faldita de hojas con una flor.
        for (var i = 0; i < 6; i++)
            MogPainter.Leaf(b.At(new Vector2(-9.4f + (i * 3.8f), -10.4f + (MathF.Abs(i - 2.5f) * -0.5f)), 0.36f - (i * 0.14f) + (MathF.Sin((t * 2.2f) + i) * 0.04f)), new Vector2(0, 8.4f), 4.6f, i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.18f), L);
        MogPainter.Blossom(b, -8, -10.6f, 3.4f, Vg.Col(255, 170, 200), Gold, L);
        var wave = p.Joy > 0 ? MathF.Sin(t * 14) * 0.6f : MathF.Sin(t * 2) * 0.1f;
        foreach (var s in new[] { -1, 1 })
            b.At(new Vector2(s * 11, -14), s * (0.8f + (s > 0 ? wave : -wave))).Ellipse(0, 4, 2.7f, 5, skin, L, 1.4f);
        BeastEye(b, -2.6f, -17, 2.2f, p, t);
        BeastEye(b, 5.4f, -17, 2.2f, p, t);
        b.Ellipse(-5.6f, -12.6f, 2.4f, 1.5f, Vg.Col(255, 150, 140, 170));
        b.Ellipse(8, -12.6f, 2, 1.5f, Vg.Col(255, 150, 140, 170));
        b.Circle(1.6f, -12, 1.5f, L);
        if (p.Eating)
            b.Circle(1.6f, -11.6f, 2 + (MathF.Sin(t * 8) * 0.6f), L);

        // La hoja de sombrero.
        var hat = b.At(new Vector2(0, -27), MathF.Sin(t * 1.8f) * 0.06f);
        hat.Curve(0, 0, 1, -6, 0, -11, L, 3);
        hat.Fan(new Vector2(0, -7), Soft(new(-21, -2), new(-15, -12), new(0, -17), new(15, -12), new(21, -2), new(9, -4), new(0, -1), new(-9, -4)), leaf, L, 1.7f);
        foreach (var x in new[] { -14f, -6f, 6f, 14f })
            hat.Line(0, -15, x, -5, Vg.Darken(leaf, 0.26f), 1.2f);
        foreach (var (x, y, dx) in new[] { (-9f, -8.6f, -3.4f), (-4f, -9f, -2.6f), (9f, -8.6f, 3.4f), (4f, -9f, 2.6f) })
            hat.Line(x, y, x + dx, y + 0.6f, Vg.Darken(leaf, 0.2f), 0.9f);
        hat.Curve(-12, -11.4f, -5, -15.6f, 3, -15.4f, Vg.Col(255, 255, 255, 150), 1.7f);
        hat.Circle(11, -8.6f, 1.9f, Vg.Col(214, 240, 255), Vg.Col(120, 170, 200), 0.9f);
        hat.Circle(10.4f, -9.2f, 0.6f, Craft.White);
        hat.Curve(0, -16, 2, -21, 6, -22, L, 2.4f);
        if (p.Ready)
            Product(b.At(new Vector2(17, -17), 0.2f + (wave * 0.3f), 0.44f), "clover", t);
    }

    // ---------------- Lo que dan ----------------

    /// <summary>Lo que da cada animal, centrado y de unos 40 de ancho.</summary>
    public static void Product(Vg v, string id, float t)
    {
        if (!Goods(v, id, t))
            Goods(v, "clover", t);
    }
}
