using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El moogle tumbado boca abajo, con la barbilla sobre las manos: para que le den un masaje.</summary>
public static partial class MogPainter
{
    /// <summary>De dónde a dónde llega el cuerpo tumbado y lo que levanta del suelo, en las medidas de su etapa.</summary>
    private static (float From, float To, float Tall) ProneOf(Geo g) => (-26, 26 + (g.BodyRy * 2), g.BodyRx * 1.56f);

    private static Vector2 ProneTop(Geo g, float k, float swell)
    {
        var (x0, x1, tall) = ProneOf(g);
        var round = MathF.Pow(MathF.Max(0, 4 * k * (1 - k)), 0.36f);
        var hips = 0.94f - (0.1f * MathF.Exp(-MathF.Pow((k - 0.5f) / 0.12f, 2))) + (0.1f * MathF.Exp(-MathF.Pow((k - 0.74f) / 0.13f, 2)));
        return new Vector2(x0 + ((x1 - x0) * k), -tall * round * hips * (1 + swell));
    }

    /// <summary>Un punto de la espalda a escala 1: <paramref name="k"/> va de 0, bajo la cabeza, a 1, en los pies.</summary>
    public static Vector2 ProneBack(MogLook look, float k)
    {
        var g = ShapeFor(GeoFor(look.Stage == Stage.Egg ? Stage.Child : look.Stage), look.Body);
        return ProneTop(g, k, 0) * g.Size;
    }

    /// <summary>
    /// Tumbado boca abajo con la cabeza a la izquierda. <paramref name="push"/> es lo que le hunden la espalda (0 a 1) y <paramref name="at"/>, por dónde.
    /// El origen es el suelo, debajo del pecho.
    /// </summary>
    public static void DrawProne(Vg vg, MogLook look, MogPose pose, float time, float push, float at, uint stripe)
    {
        vg.Rich = false;
        var g = ShapeFor(GeoFor(look.Stage == Stage.Egg ? Stage.Child : look.Stage), look.Body);
        var (fur, shade) = FurColors(look.Fur, time);
        var line = look.Fur == "fur_shadow" ? Vg.Col(40, 32, 48) : Line;
        var soft = Vg.Mix(fur, shade, 0.75f);
        vg.Scale *= g.Size;
        var fine = vg.Scale > 0.62f;
        var (x0, x1, tall) = ProneOf(g);
        var swell = MathF.Sin(time * 1.3f) * 0.025f;
        Vector2 Top(float k)
        {
            var p = ProneTop(g, k, swell);
            var dent = push * tall * 0.24f * MathF.Exp(-MathF.Pow((k - at) / 0.13f, 2));
            var bulge = push * tall * 0.07f * MathF.Exp(-MathF.Pow((MathF.Abs(k - at) - 0.26f) / 0.1f, 2));
            return p + new Vector2(0, dent - bulge);
        }

        vg.Soft((x0 + x1) / 2, 1, (x1 - x0) * 0.62f, 6.4f, Vg.Col(52, 30, 56), 0.5f, 0.15f);

        // Las alas, abiertas y relajadas.
        var wing = g.WingScale * Math.Clamp(look.WingSize, 0.5f, 1.3f) * 0.72f;
        var root = Top(0.34f) + new Vector2(0, 5);
        DrawWing(vg, look.Wings, -1, root - new Vector2(9, 0), wing, pose.Wing, line, time);

        // Los pies, estirados, con las almohadillas hacia fuera.
        var pad = Vg.Mix(EarIn, fur, 0.25f);
        for (var i = 0; i < 2; i++)
        {
            var kick = MathF.Max(0, MathF.Sin((time * 1.6f) + (i * 2.4f))) * 0.16f;
            var f = vg.At(new Vector2(x1 + (i == 0 ? 1 : -3), i == 0 ? -10.5f : -4.8f), 1.15f - kick - (push * 0.25f));
            f.Ellipse(0, 0, 7.4f, 8, soft, line, 1.7f);
            f.Ellipse(-0.4f, -0.5f, 6.3f, 6.8f, fur);
            f.Ellipse(0, 1.8f, 3.4f, 2.8f, pad);
            for (var j = -1; j <= 1; j++)
                f.Ellipse(j * 2.9f, -3 - (j == 0 ? 1.2f : 0), 1.4f, 1.6f, pad);
        }

        // La espalda.
        const int n = 26;
        Span<Vector2> pts = stackalloc Vector2[n + 9];
        for (var i = 0; i <= n; i++)
            pts[i] = Top(i / (float)n);
        for (var i = 0; i < 8; i++)
        {
            var k = (i + 0.5f) / 8;
            pts[n + 1 + i] = new Vector2(x1 + ((x0 - x1) * k), 1.6f * MathF.Sin(k * MathF.PI));
        }

        Solid(vg, new Vector2((x0 + x1) / 2, -tall * 0.4f), pts, fur, shade, line, 2, 0.93f, -0.6f, -1.1f);
        if (look.Fur == "fur_galaxy")
        {
            for (var i = 0; i < 9; i++)
                vg.Star(x0 + 30 + (i * 13 % 34), -5 - (i * 7 % 17), 1 + MathF.Abs(MathF.Sin((time * 2) + i)), Vg.Col(255, 255, 255, 210), i);
        }

        // El lomo, más claro, y unos mechones.
        var pale = Pale(fur);
        for (var i = 0; i < 9; i++)
        {
            var (a, b) = (Top(0.42f + (i * 0.034f)), Top(0.42f + ((i + 1) * 0.034f)));
            vg.Line(a.X, a.Y + 3.4f, b.X, b.Y + 3.4f, Vg.WithAlpha(pale, 0.65f), 2.2f);
        }

        if (fine)
        {
            var tuft = Vg.WithAlpha(Vg.Mix(shade, line, 0.3f), 0.8f);
            foreach (var (k, y) in new[] { (0.5f, 13f), (0.58f, 18f), (0.64f, 11f) })
            {
                var p = Top(k) + new Vector2(0, y);
                vg.Curve(p.X - 2.6f, p.Y - 0.6f, p.X - 0.6f, p.Y + 2.4f, p.X + 0.4f, p.Y - 0.2f, tuft, 1.1f);
                vg.Curve(p.X + 0.4f, p.Y - 0.2f, p.X + 2.2f, p.Y + 2.2f, p.X + 3.4f, p.Y - 0.8f, tuft, 1.1f);
            }
        }

        // El ala de este lado, caída sobre el costado.
        DrawWing(vg, look.Wings, 1, Top(0.3f) + new Vector2(0, 9), wing * 0.62f, 0.92f + (pose.Wing * 0.4f), line, time);

        // La toalla sobre las caderas, con su cenefa.
        const int m = 10;
        Span<Vector2> cloth = stackalloc Vector2[(m * 2) + 2];
        for (var i = 0; i <= m; i++)
        {
            var k = i / (float)m;
            cloth[i] = Top(0.68f + (k * 0.26f)) - new Vector2(0, 1.6f);
            cloth[(m * 2) + 1 - i] = new Vector2(x0 + ((x1 - x0) * (0.665f + (k * 0.29f))), -1.6f + (MathF.Sin(k * MathF.PI * 5) * 1.1f));
        }

        Solid(vg, new Vector2(x0 + ((x1 - x0) * 0.81f), -tall * 0.45f), cloth, Craft.White, Vg.Col(214, 224, 238), line, 1.6f, 0.94f, -0.5f, -0.5f);
        foreach (var (low, thick) in new[] { (0.72f, 2.6f), (0.86f, 1.3f) })
        {
            for (var i = 0; i < m; i++)
            {
                var (a, b) = (Vector2.Lerp(cloth[i], cloth[(m * 2) + 1 - i], low), Vector2.Lerp(cloth[i + 1], cloth[(m * 2) - i], low));
                var (p, q) = (Vector2.Lerp(a, b, i == 0 ? 0.35f : 0), Vector2.Lerp(a, b, i == m - 1 ? 0.65f : 1));
                vg.Line(p.X, p.Y, q.X, q.Y, stripe, thick);
            }
        }

        foreach (var k in new[] { 0.3f, 0.66f })
        {
            var (a, b) = (Top(0.68f + (k * 0.26f)), new Vector2(x0 + ((x1 - x0) * (0.665f + (k * 0.29f))), -tall * 0.4f));
            vg.Curve(a.X, a.Y + 4, a.X + 1.8f, (a.Y + b.Y) / 2, b.X, b.Y, Vg.Col(176, 190, 214, 190), 1.2f);
        }

        // La cabeza, de cara, con la barbilla en las manos.
        var rest = new Vector2(-36 + pose.HeadX, 3.4f - g.HeadRy - 4 + pose.HeadY + (push * 1.6f));
        var hv = vg.At(rest, pose.HeadTilt);
        hv.Stretch = new Vector2(1 + (push * 0.03f), 1 - (push * 0.04f));
        hv.Origin = hv.P(new Vector2(0, -g.HeadY));
        var fluffy = look.Body == BodyType.Fluffy;
        foreach (var side in new[] { -1, 1 })
            DrawEar(hv, look.Ears, side, g, fur, soft, line);
        DrawHead(hv, g, fluffy, fur, soft, line, fine);
        if (look.Fur == "fur_galaxy")
            FurStars(hv, g, true, time);
        if (look.Ears == EarType.Floppy)
        {
            foreach (var side in new[] { -1, 1 })
                DrawEar(hv, look.Ears, side, g, fur, soft, line, front: true);
        }

        DrawAntenna(hv, look, g, pose, line, time);
        DrawFace(hv.At(new Vector2(0, pose.LookY * 4.4f)), look, g, pose, line, fur, soft, time, fine);
        if (look.Injury > 0)
            DrawBandages(hv, look.Injury, g, g.HeadY, line);

        // Los brazos, cruzados debajo.
        foreach (var side in new[] { -1, 1 })
        {
            var hand = new Vector2(-36 + (side * 6.4f), -1.6f);
            DrawArm(vg, new ArmShape(new Vector2(-36 + (side * g.HeadRx * 0.78f), -4.4f), hand, hand, new Vector2(-36 + (side * 19), 1.4f), false), side, default, fur, soft, line, fine);
        }
    }
}
