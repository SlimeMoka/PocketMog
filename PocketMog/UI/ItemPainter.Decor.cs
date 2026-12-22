using System;
using System.Numerics;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Muebles pequeños, plantas, cuadros, alfombras y colgantes.</summary>
public static partial class ItemPainter
{
    private static readonly uint Green = Vg.Col(116, 190, 108);

    /// <summary>Cabecita de moogle para carteles, móviles y placas; origen en el centro de la cara.</summary>
    internal static void MogFace(Vg v, float k, uint pom, bool happy = false)
    {
        var f = v.At(Vector2.Zero, 0, k);
        foreach (var s in new[] { -1, 1 })
        {
            MogPainter.Horn(f, new Vector2(s * 9, -5), new Vector2(s * 12, -14), new Vector2(s * 9.6f, -16), new Vector2(s * 4, -12), new Vector2(s * 3, -9), Linen, L, 1.3f);
            f.Tri(s * 8, -8, s * 9, -13, s * 5.6f, -9.6f, Vg.Col(250, 176, 190));
        }

        f.Curve(0, -9, 1, -13, 0, -15.6f, L, 1.3f);
        f.Circle(0, -18, 3.6f, Vg.Darken(pom, 0.14f), L, 1.2f);
        f.Circle(-0.6f, -18.6f, 2.4f, pom);
        f.Circle(-1.4f, -19.4f, 0.9f, Vg.Lighten(pom, 0.7f));
        f.Ellipse(0, 0, 11.6f, 10, Vg.Darken(Linen, 0.1f), L, 1.4f);
        f.Ellipse(-0.5f, -0.7f, 10.4f, 8.6f, Linen);
        foreach (var s in new[] { -1, 1 })
        {
            if (happy)
                f.Arc(s * 4.6f, 0.4f, 2, 2, MathF.PI + 0.2f, MathF.Tau - 0.2f, L, 1.3f);
            else
            {
                f.Ellipse(s * 4.6f, -0.6f, 1.5f, 2, L);
                f.Circle((s * 4.6f) - 0.4f, -1.4f, 0.6f, White);
            }

            f.Ellipse(s * 7.6f, 3, 1.9f, 1.2f, Vg.Col(255, 170, 184, 210));
        }

        f.Ellipse(0, 2.4f, 2.4f, 1.8f, Vg.Col(236, 98, 116), L, 0.9f);
        f.Arc(-1.2f, 4.6f, 1.2f, 1, 0.2f, 2.9f, L, 0.9f);
        f.Arc(1.2f, 4.6f, 1.2f, 1, 0.2f, 2.9f, L, 0.9f);
    }

    /// <summary>Tallo con hojas y una flor en la punta.</summary>
    private static void Stem(Vg v, Vector2 a, Vector2 b, float bend, uint petal, float r)
    {
        var c = ((a + b) / 2) + new Vector2(bend, 0);
        v.Curve(a.X, a.Y, c.X, c.Y, b.X, b.Y, Vg.Col(64, 110, 66), 2.8f);
        v.Curve(a.X, a.Y, c.X, c.Y, b.X, b.Y, Green, 1.4f);
        var m = MogPainter.Quad(a, c, b, 0.45f);
        MogPainter.Feather(v, m, m + new Vector2(bend > 0 ? 6 : -6, -4), 2, Green, L, 0.9f);
        MogPainter.Blossom(v, b.X, b.Y, r, petal, Gold, L);
    }

    private static bool Trinket(Vg v, string id, float time, bool icon)
    {
        switch (id)
        {
            case "furn_toybox":
            {
                Shadow(v, 0, 0, 36);
                // Lo que asoma: pelota, estrella, cohete y un moguri de trapo.
                var ball = v.At(new Vector2(-17, -47));
                ball.Circle(0, 0, 8.4f, Vg.Col(240, 96, 92), L, 1.4f);
                ball.Curve(-6, -5, 0, 0, -5, 6, White, 2.4f);
                ball.Curve(6, -5, 1, 0, 5, 6, Vg.Col(110, 180, 236), 2.4f);
                ball.Circle(-3, -4.4f, 1.6f, Vg.Col(255, 255, 255, 200));
                var bob = icon ? 0 : MathF.Sin(time * 2) * 1;
                MogFace(v.At(new Vector2(0, -48 + bob), 0.08f), 0.84f, Vg.Col(240, 92, 112));
                var star = v.At(new Vector2(18, -49), MathF.Sin(time) * 0.1f);
                star.Star(0, 0, 10.4f, L);
                star.Star(0, 0, 8.6f, Vg.Col(255, 218, 96));
                star.Circle(-2, -0.4f, 0.9f, L);
                star.Circle(2, -0.4f, 0.9f, L);
                Wood(v, -31, -38, 31, -1, Vg.Col(240, 178, 96), 2.4f);
                Wood(v, -34, -43, 34, -35, Vg.Col(222, 138, 82), 2);
                // Bloques de colores pintados.
                foreach (var (x, c, k) in new[] { (-20f, Vg.Col(112, 184, 232), 0), (0f, Vg.Col(240, 110, 120), 1), (20f, Vg.Col(128, 200, 130), 2) })
                {
                    Block(v, x - 7, -27, x + 7, -12, 2, c, 1.3f);
                    if (k == 0)
                        v.Circle(x, -19.6f, 3.4f, White);
                    else if (k == 1)
                        v.Heart(x, -19.6f, 4, White);
                    else
                        v.Star(x, -19.4f, 4.4f, White);
                }

                foreach (var x in new[] { -27f, 27f })
                {
                    Knob(v, x, -39, 1.7f);
                    Knob(v, x, -4.6f, 1.7f);
                }

                break;
            }

            case "furn_bathtub":
            {
                Shadow(v, 0, 0, 44);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 24, -8, s * 34, -7, s * 31, -0.6f, L, 5.4f);
                    v.Curve(s * 24, -8, s * 34, -7, s * 31, -1, Gold, 3.4f);
                }

                // Grifo de latón por detrás.
                v.Line(31, -28, 31, -44, L, 5);
                v.Curve(31, -44, 31, -50, 22, -47, L, 5);
                v.Line(31, -28, 31, -44, Gold, 3);
                v.Curve(31, -44, 31, -50, 22, -47, Gold, 3);
                Knob(v, 36, -40, 2.4f, Vg.Col(240, 110, 110));
                var tub = Vg.Col(250, 252, 255);
                MogPainter.Solid(v, new Vector2(0, -16), Soft(new(-41, -28), new(-39, -14), new(-30, -5), new(0, -3), new(30, -5), new(39, -14), new(41, -28), new(0, -26)), tub, Vg.Col(200, 212, 230), L, 1.7f, 0.92f, -0.7f, -0.6f);
                v.Curve(-32, -12, 0, -6.4f, 32, -12, Vg.Col(150, 200, 232), 1.6f);
                foreach (var x in new[] { -20f, 0f, 20f })
                    MogPainter.Blossom(v, x, -14 + (MathF.Abs(x) * -0.06f), 3, Vg.Col(255, 186, 206), Gold, Vg.WithAlpha(L, 0.4f));
                v.Ellipse(0, -28, 43, 7, Vg.Col(232, 240, 248), L, 1.6f);
                v.Ellipse(0, -28, 37, 5, Vg.Col(136, 206, 240), Vg.Col(98, 160, 206), 1);
                // Espuma y patito.
                Cloud(v, stackalloc Vector3[] { new(-29, -30, 5), new(-21, -33, 7), new(-11, -32, 6), new(-15, -38, 4.6f), new(-3, -30, 4) }, White, Vg.Col(218, 234, 250), Vg.Col(150, 176, 210));
                var bob = icon ? 0 : MathF.Sin(time * 2) * 1.1f;
                var duck = v.At(new Vector2(12, -32 + bob), MathF.Sin(time * 1.6f) * 0.06f);
                var y = Vg.Col(255, 220, 96);
                MogPainter.Solid(duck, new Vector2(0, 0), Soft(new(-8, -2), new(-9, -5), new(-3, -3), new(5, -3), new(8, 1), new(5, 5), new(-5, 5), new(-8, 2)), y, Vg.Darken(y, 0.18f), L, 1.2f, 0.86f, -0.3f, -0.4f);
                duck.Circle(5, -6.4f, 4.4f, y, L, 1.2f);
                duck.Tri(8.6f, -7, 8.6f, -4, 13, -5.4f, Vg.Col(248, 144, 70), L, 0.9f);
                duck.Circle(6, -7.4f, 0.9f, L);
                duck.Arc(-1, 0, 3, 2, 0.2f, 2.8f, Vg.Darken(y, 0.34f), 0.9f);
                if (!icon)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var f = ((time * 0.3f) + (i * 0.25f)) % 1;
                        v.Circle(-22 + (i * 12) + (MathF.Sin((time * 2) + i) * 3), -36 - (f * 28), 2 + (i % 2), Vg.Col(255, 255, 255, 50), Vg.Col(255, 255, 255, (int)(230 * (1 - f))), 0.9f);
                    }
                }

                break;
            }

            case "furn_plant":
            {
                Shadow(v, 0, 0, 18, 3);
                var sway = MathF.Sin(time * 1.3f) * 1.6f;
                foreach (var (a, len, k) in new[] { (-1.15f, 27f, 0.24f), (1.15f, 27f, 0.24f), (-0.75f, 36f, 0.12f), (0.78f, 35f, 0.1f), (-0.36f, 43f, 0f), (0.4f, 42f, 0f), (0.02f, 48f, 0.1f) })
                {
                    var (sin, cos) = MathF.SinCos(a);
                    MogPainter.Leaf(v.At(new Vector2(0, -25)), new Vector2((sin * len) + (sway * len / 40), -cos * len), 6.4f, k > 0.2f ? Vg.Darken(Green, 0.12f) : Vg.Lighten(Green, k), L);
                }

                Pot(v, 0, 0, 14, 10, 24, Vg.Col(226, 134, 98), Vg.Col(255, 234, 206));
                break;
            }

            case "furn_cactus":
            {
                Shadow(v, 0, 0, 16, 3);
                var skin = Vg.Col(116, 188, 116);
                void Limb(float x0, float y0, float x1, float y1, float w)
                {
                    v.Line(x0, y0, x1, y1, L, w + 3);
                    v.Circle(x1, y1, (w + 3) / 2, L);
                    v.Line(x0, y0, x1, y1, skin, w);
                    v.Circle(x1, y1, w / 2, skin);
                }

                v.Circle(-15, -34, 4.6f, L);
                v.Circle(15, -41, 4.6f, L);
                Limb(-4, -34, -15, -34, 6);
                Limb(-15, -34, -15, -46, 6);
                Limb(4, -41, 15, -41, 6);
                Limb(15, -41, 15, -55, 6);
                MogPainter.Solid(v, new Vector2(0, -38), Soft(new(-8, -14), new(-9, -36), new(-8, -54), new(0, -61), new(8, -54), new(9, -36), new(8, -14), new(0, -13)), skin, Vg.Darken(skin, 0.2f), L, 1.5f, 0.92f, -0.5f, -0.4f);
                foreach (var x in new[] { -4.4f, 0f, 4.4f })
                    v.Curve(x, -56 + MathF.Abs(x * 0.5f), x * 1.3f, -38, x, -20, Vg.Darken(skin, 0.24f), 1);
                for (var i = 0; i < 9; i++)
                {
                    var (x, y) = (-6 + (i * 7 % 13), -52 + (i * 3.8f));
                    v.Line(x - 1.2f, y - 1, x, y, White, 0.8f);
                    v.Line(x + 1.2f, y - 1, x, y, White, 0.8f);
                }

                v.Circle(-3.4f, -44, 1.1f, L);
                v.Circle(3.4f, -44, 1.1f, L);
                v.Arc(0, -42.4f, 1.8f, 1.6f, 0.2f, 2.9f, L, 1);
                v.Ellipse(-5.6f, -41.6f, 1.6f, 1, Vg.Col(255, 170, 170, 200));
                v.Ellipse(5.6f, -41.6f, 1.6f, 1, Vg.Col(255, 170, 170, 200));
                MogPainter.Blossom(v, 0, -62, 5, Vg.Col(255, 138, 180), Gold, L);
                MogPainter.Blossom(v, 15, -59, 3.2f, Vg.Col(255, 186, 206), Gold, L);
                Pot(v, 0, 0, 12.4f, 9, 18, Vg.Col(110, 172, 200), White);
                break;
            }

            case "furn_lamp":
            {
                if (!icon)
                {
                    v.Circle(0, -78, 36, Vg.Col(255, 236, 170, 26));
                    v.Circle(0, -78, 26, Vg.Col(255, 240, 180, 34));
                    ScenePainter.AddLight(v.P(0, -82), 9 * v.Scale, Vg.Col(255, 225, 150));
                }

                Shadow(v, 0, 1, 18, 3);
                Block(v, -13, -4, 13, 1, 2, Walnut, 1.4f);
                Block(v, -8, -8, 8, -3, 2, Vg.Lighten(Walnut, 0.1f), 1.2f);
                Wood(v, -2.6f, -70, 2.6f, -7, Walnut, 1.2f, true, 1.3f);
                foreach (var y in new[] { -58f, -36f, -14f })
                    Knob(v, 0, y, 4.2f);
                var shade = Vg.Col(255, 230, 158);
                MogPainter.Solid(v, new Vector2(0, -82), Soft(new(-9.6f, -97), new(9.6f, -97), new(15, -84), new(23, -70), new(0, -67.6f), new(-23, -70), new(-15, -84)), shade, Vg.Col(244, 196, 120), L, 1.6f, 0.9f, -0.3f, 0.2f);
                foreach (var k in new[] { -0.6f, 0f, 0.6f })
                    v.Curve(k * 10, -96, k * 14, -84, k * 25, -70, Vg.Col(226, 166, 96), 1);
                v.Curve(-21.4f, -72.4f, 0, -69.8f, 21.4f, -72.4f, Vg.Col(236, 112, 112), 1.8f);
                v.Curve(-9.4f, -94.6f, 0, -93.6f, 9.4f, -94.6f, Vg.Col(236, 112, 112), 1.6f);
                for (var i = -3; i <= 3; i++)
                {
                    v.Line(i * 6.4f, -69.6f + (Math.Abs(i) * -0.3f), i * 6.4f, -65.4f, Gold, 1.1f);
                    v.Circle(i * 6.4f, -64.6f, 1.3f, Gold, L, 0.7f);
                }

                Knob(v, 0, -99.6f, 2.6f);
                break;
            }

            case "furn_globe":
            {
                Shadow(v, 0, 0, 17, 3);
                Block(v, -13, -4.4f, 13, 0, 2, Walnut, 1.3f);
                Leg(v, 0, -17, -4, 5, Walnut);
                var sea = Vg.Col(108, 178, 234);
                v.Circle(0, -38, 18.6f, Vg.Darken(sea, 0.22f), L, 1.6f);
                v.Circle(-0.8f, -39, 16.8f, sea);
                // Tierras que dan la vuelta (solo la mitad visible).
                foreach (var (lon, lat, rx, ry) in new[] { (0f, -0.35f, 7f, 5f), (0.5f, 0.3f, 5.4f, 6f), (2.2f, -0.1f, 7.4f, 6f), (2.9f, 0.5f, 4f, 3f), (4.1f, -0.4f, 6f, 4f), (4.7f, 0.25f, 5.4f, 5.4f) })
                {
                    var a = lon + (time * 0.5f);
                    var depth = MathF.Cos(a);
                    if (depth <= 0.12f)
                        continue;
                    var x = MathF.Sin(a) * 15 * MathF.Cos(lat);
                    v.Ellipse(x, -38 + (MathF.Sin(lat) * 16), rx * depth * 0.8f, ry * 0.8f, Vg.Col(96, 158, 96), 0);
                    v.Ellipse(x - 0.5f, -38.6f + (MathF.Sin(lat) * 16), rx * depth * 0.62f, ry * 0.6f, Vg.Col(150, 208, 124));
                }

                v.Ellipse(0, -38, 18, 5, 0, Vg.Col(255, 255, 255, 80), 0.8f);
                v.Curve(-11, -48, -7, -54, 0, -54.6f, Vg.Col(255, 255, 255, 220), 2);
                v.Arc(0, -38, 22, 22, MathF.PI * 0.42f, MathF.PI * 1.42f, L, 4.2f);
                v.Arc(0, -38, 22, 22, MathF.PI * 0.42f, MathF.PI * 1.42f, Gold, 2.4f);
                Knob(v, 5.6f, -59.4f, 2.4f);
                Knob(v, 5.4f, -16.8f, 2.4f);
                break;
            }

            case "furn_crystal":
            {
                Shadow(v, 0, 0, 21, 3.4f);
                var bob = icon ? 0 : MathF.Sin(time * 1.5f) * 3;
                var glow = 0.6f + (0.4f * MathF.Sin(time * 2));
                v.Circle(0, -47 + bob, 26, Vg.Col(130, 214, 255, (int)(26 + (18 * glow))));
                v.Circle(0, -47 + bob, 18, Vg.Col(170, 230, 255, (int)(34 + (20 * glow))));
                var stone = Vg.Col(178, 172, 200);
                Block(v, -17, -5, 17, 0, 1.4f, Vg.Darken(stone, 0.1f), 1.4f);
                Block(v, -12.6f, -11, 12.6f, -4.6f, 1.4f, stone, 1.3f);
                foreach (var s in new[] { -1, 1 })
                    v.Curve(s * 11, -10, s * 15, -19, s * 8, -20, Gold, 2.2f);
                v.Ellipse(0, -11, 8, 1.8f, Vg.Col(150, 226, 255, (int)(180 * glow)));
                var c = v.At(new Vector2(0, -47 + bob));
                var ice = Vg.Col(120, 208, 250);
                c.Poly(new Vector2[] { new(0, -25), new(12, -9), new(12, 7), new(0, 25), new(-12, 7), new(-12, -9) }, ice, Vg.Col(52, 92, 160), 1.8f);
                c.Poly(new Vector2[] { new(0, -24), new(-4, -7), new(-4, 9), new(0, 24), new(-11.4f, 6.8f), new(-11.4f, -8.8f) }, Vg.Lighten(ice, 0.34f));
                c.Poly(new Vector2[] { new(0, -24), new(11.4f, -8.8f), new(-4, -7) }, Vg.Lighten(ice, 0.62f));
                c.Poly(new Vector2[] { new(11.4f, -8), new(11.4f, 6.8f), new(0, 24), new(-4, 9) }, Vg.Darken(ice, 0.14f));
                c.Line(-4, -7, -4, 9, Vg.Col(255, 255, 255, 190), 1);
                c.Line(-8.6f, -7, -8.6f, 5, Vg.Col(255, 255, 255, 220), 1.6f);
                for (var i = 0; i < 3; i++)
                {
                    var (sin, cos) = MathF.SinCos((time * 1.1f) + (i * MathF.Tau / 3));
                    var chip = c.At(new Vector2(cos * 20, (sin * 5) + 2), 0.2f);
                    chip.Poly(new Vector2[] { new(0, -4), new(2, 0), new(0, 4), new(-2, 0) }, Vg.Lighten(ice, sin > 0 ? 0.5f : 0.1f), Vg.Col(52, 92, 160), 0.9f);
                }

                c.Star(6, -15, 2 + (2 * glow), White, time * 0.4f);
                if (!icon)
                    ScenePainter.AddLight(v.P(0, -46 + bob), 8 * v.Scale, Vg.Col(140, 210, 255));
                break;
            }

            case "furn_primal":
            {
                // Tótem de primal: guardián tallado con cuernos, alas de fuego y ojos que arden.
                Shadow(v, 0, 0, 24);
                var stone = Vg.Col(160, 152, 180);
                Block(v, -19, -7, 19, 0, 1.4f, Vg.Darken(stone, 0.12f), 1.5f);
                Block(v, -14, -14, 14, -6.6f, 1.4f, stone, 1.4f);
                var ember = Vg.Col(196, 82, 62);
                var glow = 0.6f + (0.4f * MathF.Sin(time * 2));
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                        MogPainter.Feather(v, new Vector2(s * 7, -40 + (i * 5)), new Vector2(s * (24 - (i * 4)), -56 + (i * 13)), 4, Vg.Mix(Vg.Col(250, 150, 70), Vg.Col(255, 214, 110), i * 0.4f), L, 1.2f, Vg.Col(196, 82, 62));
                    v.Curve(s * 6, -20, s * 13, -20, s * 11, -14, L, 6);
                    v.Curve(s * 6, -20, s * 13, -20, s * 11, -14.4f, ember, 4);
                }

                MogPainter.Solid(v, new Vector2(0, -32), Soft(new(-11, -15), new(-12, -30), new(-9, -46), new(0, -50), new(9, -46), new(12, -30), new(11, -15), new(0, -14)), ember, Vg.Darken(ember, 0.24f), L, 1.6f, 0.9f, -0.5f, -0.4f);
                for (var i = 0; i < 3; i++)
                    v.Curve(-6, -24 - (i * 6), 0, -21 - (i * 6), 6, -24 - (i * 6), Vg.Col(255, 204, 110), 1.7f);
                foreach (var s in new[] { -1, 1 })
                    MogPainter.Horn(v, new Vector2(s * 4, -65), new Vector2(s * 12, -68), new Vector2(s * 15, -82), new Vector2(s * 16, -66), new Vector2(s * 7.4f, -59), Vg.Col(250, 222, 160), L, 1.4f);
                MogPainter.Solid(v, new Vector2(0, -58), Soft(new(-9, -56), new(-7, -66), new(0, -69), new(7, -66), new(9, -56), new(5, -49), new(0, -46.6f), new(-5, -49)), Vg.Lighten(ember, 0.08f), Vg.Darken(ember, 0.2f), L, 1.5f, 0.88f, -0.4f, -0.4f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Circle(s * 3.8f, -58, 4, Vg.Col(255, 196, 90, (int)(90 * glow)));
                    v.Tri(s * 1.4f, -57, s * 6.6f, -60.4f, s * 5.4f, -55.6f, Vg.Mix(Vg.Col(250, 170, 60), Vg.Col(255, 246, 180), glow), L, 0.9f);
                    v.Tri(s * 1, -51, s * 3.4f, -51.6f, s * 2, -48, White, L, 0.7f);
                }

                Gem(v, 0, -65, 3, Vg.Col(120, 210, 250));
                if (!icon)
                {
                    foreach (var s in new[] { -1, 1 })
                        Flame(v, s * 16, -7, 2.6f, 9, time, s);
                    ScenePainter.AddLight(v.P(0, -60), 5 * v.Scale, Vg.Col(255, 150, 70));
                }

                break;
            }

            case "furn_firefly_jar":
            {
                Shadow(v, 0, 0, 25);
                v.Circle(0, -30, 34, Vg.Col(255, 240, 130, 22 + (int)(12 * MathF.Sin(time * 1.6f))));
                v.Arc(0, -61, 13, 13, MathF.PI, MathF.Tau, L, 3.4f);
                v.Arc(0, -61, 13, 13, MathF.PI, MathF.Tau, Gold, 1.7f);
                var jar = Soft(new(-12, -55), new(-20, -46), new(-21, -24), new(-20, -5), new(0, -1), new(20, -5), new(21, -24), new(20, -46), new(12, -55), new(0, -56));
                v.Fan(new Vector2(0, -28), jar, Vg.Col(206, 236, 226, 110), L, 1.7f);
                // Musgo, setas y helechos por dentro.
                MogPainter.Solid(v, new Vector2(0, -6), Soft(new(-18.4f, -6), new(-12, -11), new(0, -9), new(12, -12), new(18.4f, -6), new(0, -2.4f)), Vg.Col(128, 186, 98), Vg.Col(86, 142, 78), Vg.Col(66, 110, 66), 1.1f, 0.88f, 0, -0.4f);
                foreach (var (x, h, b) in new[] { (-12f, 17f, -4f), (-7f, 22f, -2f), (13f, 18f, 4f), (4f, 14f, 2f) })
                    MogPainter.Feather(v, new Vector2(x, -9), new Vector2(x + b + (MathF.Sin(time + x) * 1.6f), -9 - h), 2, Vg.Col(130, 196, 100), Vg.Col(66, 110, 66), 0.9f, Vg.Col(86, 142, 78));
                v.Rect(6.6f, -14, 9.4f, -8, Linen, L, 0.9f);
                MogPainter.Horn(v, new Vector2(2.4f, -13), new Vector2(3, -20), new Vector2(8, -20), new Vector2(13, -20), new Vector2(13.6f, -13), Vg.Col(236, 98, 96), L, 1);
                v.Circle(6, -16, 1, White);
                v.Circle(10, -15.4f, 0.8f, White);
                Glass(v, -17, -50, 6, -8, 0.36f);
                Wood(v, -14.6f, -63, 14.6f, -54, Oak, 2, false, 1.4f);
                MogPainter.Ribbon(v, 0, -53, 0.72f, Vg.Col(240, 122, 138), L);
                for (var i = 0; i < 7; i++)
                {
                    var fx = MathF.Sin((time * (0.5f + (i * 0.09f))) + (i * 2.1f)) * (i > 4 ? 29 : 13);
                    var fy = -31 + (MathF.Cos((time * (0.42f + (i * 0.07f))) + (i * 1.3f)) * 16);
                    var lit = 0.35f + (0.65f * MathF.Abs(MathF.Sin((time * 1.8f) + i)));
                    v.Circle(fx, fy, 6, Vg.Col(255, 244, 130, (int)(60 * lit)));
                    v.Circle(fx, fy, 3.4f, Vg.Col(255, 248, 150, (int)(110 * lit)));
                    v.Ellipse(fx - 1.4f, fy - 1.6f, 1.6f, 0.9f, Vg.Col(255, 255, 255, 170));
                    v.Ellipse(fx + 1.4f, fy - 1.6f, 1.6f, 0.9f, Vg.Col(255, 255, 255, 170));
                    v.Circle(fx, fy, 1.6f, Vg.Mix(Vg.Col(150, 140, 70), Vg.Col(255, 252, 190), lit));
                }

                break;
            }

            case "furn_teatable":
            {
                Shadow(v, 0, 0, 27);
                foreach (var s in new[] { -1, 1 })
                    Leg(v, s * 16, -25, 0, 5, Walnut, s * 3);
                MogPainter.Solid(v, new Vector2(0, -24), Soft(new(-27, -28), new(-24, -20), new(-16, -16), new(-9, -19), new(0, -15), new(9, -19), new(16, -16), new(24, -20), new(27, -28), new(0, -30)), Linen, Vg.Col(226, 212, 204), L, 1.4f, 0.93f, 0, -0.6f);
                foreach (var x in new[] { -16f, 0f, 16f })
                    v.Heart(x, -21, 1.8f, Vg.Col(240, 140, 160));
                v.Ellipse(0, -28, 28, 6, White, L, 1.5f);
                v.Ellipse(0, -28, 23.4f, 4.4f, 0, Vg.Col(240, 172, 184), 1.1f);
                // Tetera, taza y galletas.
                var china = Vg.Col(150, 200, 226);
                v.Arc(-18.4f, -37, 4, 4.6f, 1.2f, 5, L, 3.2f);
                v.Arc(-18.4f, -37, 4, 4.6f, 1.2f, 5, china, 1.6f);
                MogPainter.Horn(v, new Vector2(-4, -34), new Vector2(1, -36), new Vector2(3.4f, -43), new Vector2(2, -34), new Vector2(-4, -31), china, L, 1.2f);
                MogPainter.Solid(v, new Vector2(-10, -36), Soft(new(-18, -35), new(-15, -42), new(-10, -43), new(-5, -42), new(-2, -35), new(-5, -30), new(-10, -29), new(-15, -30)), china, Vg.Darken(china, 0.18f), L, 1.3f, 0.88f, -0.4f, -0.4f);
                MogPainter.Blossom(v, -10, -36, 2.8f, White, Gold, Vg.WithAlpha(L, 0.5f));
                v.Ellipse(-10, -43, 4, 1.4f, Vg.Lighten(china, 0.3f), L, 1);
                Knob(v, -10, -45.4f, 1.5f, Vg.Col(240, 122, 138));
                v.Ellipse(11, -28.6f, 6.4f, 1.8f, White, L, 1);
                v.Arc(15.6f, -32, 2, 1.8f, 0, MathF.Tau, L, 1.2f);
                MogPainter.Solid(v, new Vector2(11, -32), Soft(new(6.4f, -35), new(15.6f, -35), new(14, -30), new(11, -29), new(8, -30)), White, Vg.Col(218, 214, 226), L, 1.1f, 0.88f, -0.2f, -0.2f);
                v.Ellipse(11, -35, 4.6f, 1.3f, Vg.Col(196, 122, 70), L, 0.9f);
                v.Ellipse(20.6f, -27, 4.4f, 1.6f, White, L, 0.9f);
                v.Circle(19.4f, -28.6f, 1.7f, Vg.Col(222, 166, 98), L, 0.8f);
                v.Circle(22, -28.4f, 1.7f, Vg.Col(222, 166, 98), L, 0.8f);
                if (!icon)
                {
                    Steam(v, 4, -44, time);
                    Steam(v, 10, -37, time + 0.4f);
                }

                break;
            }

            case "furn_stampbook":
            {
                Shadow(v, 0, 0, 20, 3);
                Leg(v, 0, -14, -28, 5, Walnut);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(0, -26, s * 13, -1, L, 5);
                    v.Line(0, -26, s * 13, -1, Oak, 3);
                }

                v.Line(-8, -11, 8, -11, L, 3.6f);
                v.Line(-8, -11, 8, -11, Walnut, 2);
                var cover = Vg.Col(206, 88, 122);
                v.Poly(new Vector2[] { new(-31, -26), new(0, -30), new(0, -61), new(-31, -57) }, cover, L, 1.5f);
                v.Poly(new Vector2[] { new(31, -26), new(0, -30), new(0, -61), new(31, -57) }, cover, L, 1.5f);
                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 2; i >= 0; i--)
                    {
                        v.Fan(new Vector2(s * 14, -44), new Vector2[] { new(0, -31), new(s * 10, -34), new(s * (28 + (i * 0.7f)), -29.4f + (i * 0.8f)), new(s * (28 + (i * 0.7f)), -55), new(s * 12, -61), new(0, -58) }, i == 0 ? Linen : Vg.Darken(Linen, 0.12f), Vg.WithAlpha(L, i == 0 ? 1 : 0.5f), 1);
                    }
                }

                v.Line(0, -58, 0, -31, Vg.Col(200, 180, 170), 1.6f);
                void Seal(float x, float y, uint col, float turn, int kind)
                {
                    var s = v.At(new Vector2(x, y), turn);
                    Round(s, -5, -5.6f, 5, 5.6f, 1, White, Vg.Darken(col, 0.4f), 0.9f);
                    Round(s, -3.8f, -4.4f, 3.8f, 4.4f, 0.6f, col);
                    if (kind == 0)
                        MogFace(s.At(new Vector2(0, 1.4f)), 0.26f, Vg.Col(240, 84, 104));
                    else if (kind == 1)
                        s.Star(0, 0, 3, White);
                    else if (kind == 2)
                        s.Heart(0, 0, 2.6f, White);
                    else
                        MogPainter.Blossom(s, 0, 0, 3, White, Gold, Vg.WithAlpha(L, 0.4f));
                }

                Seal(-20, -47, Vg.Col(250, 186, 206), -0.08f, 0);
                Seal(-8, -50, Vg.Col(140, 200, 240), 0.06f, 1);
                Seal(-9, -38.6f, Vg.Col(170, 216, 150), -0.04f, 3);
                Seal(9, -49.6f, Vg.Col(250, 206, 110), 0.05f, 1);
                Seal(21, -46, Vg.Col(196, 160, 232), 0.12f, 2);
                foreach (var (x, y) in new[] { (-20f, -35f), (10f, -38f), (20f, -34f) })
                    v.Circle(x, y, 3.4f, 0, Vg.Col(214, 200, 186), 0.9f);
                v.Poly(new Vector2[] { new(2, -58), new(5, -59), new(5, -24), new(3.5f, -27), new(2, -24) }, Vg.Col(240, 92, 104), L, 0.9f);
                break;
            }

            case "furn_easel":
            {
                Shadow(v, 0, 0, 22, 3);
                v.Line(0, -70, 0, -2, L, 4);
                v.Line(0, -70, 0, -2.6f, Vg.Darken(Walnut, 0.1f), 2.4f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Line(s * 3, -72, s * 16, -0.6f, L, 5);
                    v.Line(s * 3, -72, s * 16, -1, Oak, 3);
                }

                Knob(v, 0, -73, 2.6f);
                // Lienzo con un paisaje a medio pintar.
                Block(v, -22, -63, 22, -25, 1, Linen, 1.5f, false);
                v.Rect(-19.6f, -60.6f, 19.6f, -28, Vg.Col(176, 222, 246));
                v.Circle(-9, -51, 5, Vg.Col(255, 212, 110));
                v.Circle(-9, -51, 7, Vg.Col(255, 212, 110, 90));
                Cloud(v.At(new Vector2(9, -53)), stackalloc Vector3[] { new(-4, 0, 2.6f), new(0, -1.6f, 3.4f), new(4.4f, 0, 2.6f) }, White, Vg.Col(226, 236, 250), Vg.Col(255, 255, 255, 0));
                v.Fan(new Vector2(-6, -32), Soft(new(-19.6f, -28), new(-19.6f, -36), new(-10, -42), new(0, -37), new(8, -34), new(8, -28)), Vg.Col(150, 206, 126));
                v.Poly(new Vector2[] { new(-2, -28), new(6, -38), new(15, -36), new(15, -31), new(9, -28) }, Vg.Col(108, 176, 112));
                v.Curve(12, -31, 15, -33, 18, -30, Vg.Col(240, 122, 138), 2.4f);
                v.Rect(-3, -36, 3, -31, Vg.Col(240, 122, 112), L, 0.7f);
                v.Tri(-4.4f, -36, 4.4f, -36, 0, -40, Vg.Col(150, 96, 70), L, 0.7f);
                Wood(v, -24, -25.6f, 24, -21, Walnut, 1.2f, false, 1.3f);
                // Pincel, botes y paleta.
                foreach (var (x, c) in new[] { (-16f, Vg.Col(240, 98, 98)), (-9f, Vg.Col(250, 208, 96)), (-2f, Vg.Col(104, 174, 232)) })
                {
                    Block(v, x - 2.6f, -30, x + 2.6f, -25, 0.8f, White, 0.9f, false);
                    v.Ellipse(x, -30, 2.6f, 1.1f, c, L, 0.8f);
                }

                var p = v.At(new Vector2(13, -12), -0.3f);
                MogPainter.Solid(p, Vector2.Zero, Soft(new(-9, 0), new(-6, -6), new(3, -6.6f), new(10, -2), new(8, 5), new(2, 3), new(-2, 6.4f), new(-7, 5)), Vg.Lighten(Oak, 0.3f), Oak, L, 1.3f, 0.9f, -0.2f, -0.3f);
                foreach (var (x, y, c) in new[] { (-5f, -1f, Vg.Col(240, 98, 98)), (-1f, -3.6f, Vg.Col(250, 208, 96)), (3.6f, -3.4f, Vg.Col(120, 196, 120)), (6f, 0.6f, Vg.Col(104, 174, 232)) })
                    p.Circle(x, y, 1.6f, c);
                p.Line(-3, 3, 10, -10, L, 2.6f);
                p.Line(-3, 3, 10, -10, Gold, 1.3f);
                break;
            }

            case "furn_plush":
            {
                // Peluche moguri gigante, con costuras y un parche.
                Shadow(v, 0, 0, 24);
                var wing = Vg.Col(190, 160, 236);
                foreach (var s in new[] { -1, 1 })
                {
                    MogPainter.Horn(v, new Vector2(s * 10, -20), new Vector2(s * 20, -34), new Vector2(s * 29, -27), new Vector2(s * 26, -16), new Vector2(s * 10, -14), wing, L, 1.4f);
                    v.Curve(s * 14, -20, s * 20, -26, s * 25, -25, Vg.Darken(wing, 0.24f), 1);
                    v.Ellipse(s * 10, -3, 7.6f, 5, Vg.Darken(Linen, 0.08f), L, 1.4f);
                    v.Ellipse(s * 11, -3, 4, 2.8f, Vg.Col(255, 190, 204));
                }

                MogPainter.Solid(v, new Vector2(0, -13), Soft(new(-15, -10), new(-13, -22), new(0, -26), new(13, -22), new(15, -10), new(9, -1), new(-9, -1)), Linen, Vg.Darken(Linen, 0.12f), L, 1.5f, 0.92f, -0.5f, -0.5f);
                Stitch(v, new Vector2(0, -23), new Vector2(0, -3), Vg.Col(206, 180, 168));
                Round(v, 4, -14, 11, -7, 1, Vg.Col(140, 200, 236), L, 1);
                Stitch(v, new Vector2(5, -10.4f), new Vector2(10, -10.4f), White, 2);
                foreach (var s in new[] { -1, 1 })
                    v.Ellipse(s * 15, -17, 4, 6.4f, Linen, L, 1.4f);
                MogFace(v.At(new Vector2(0, -37)), 1.42f, Vg.Col(240, 92, 112));
                MogPainter.Ribbon(v, 0, -23, 0.9f, Vg.Col(240, 122, 138), L);
                break;
            }

            case "furn_musicbox":
            {
                Shadow(v, 0, 0, 30);
                var rose = Vg.Col(226, 142, 174);
                // Tapa abierta con espejo.
                MogPainter.Solid(v, new Vector2(0, -38), Soft(new(-24, -24), new(-23, -44), new(-14, -54), new(0, -57), new(14, -54), new(23, -44), new(24, -24), new(0, -23)), rose, Vg.Darken(rose, 0.2f), L, 1.5f, 0.94f, -0.2f, -0.3f);
                v.Fan(new Vector2(0, -38), Soft(new(-18, -25), new(-17, -42), new(-10, -49), new(0, -51), new(10, -49), new(17, -42), new(18, -25), new(0, -24)), Vg.Col(206, 228, 246), Gold, 1.6f);
                v.Line(-11, -34, -2, -46, Vg.Col(255, 255, 255, 220), 2.4f);
                Block(v, -27, -24, 27, -1, 3, rose, 1.6f);
                Block(v, -28, -26, 28, -21, 1.6f, Gold, 1.2f);
                foreach (var x in new[] { -23f, 23f })
                    Knob(v, x, -1.6f, 2.8f);
                foreach (var x in new[] { -16f, 16f })
                    MogPainter.Blossom(v, x, -11, 4, White, Gold, Vg.WithAlpha(L, 0.6f));
                v.Heart(0, -11, 4.6f, Gold);
                v.Curve(-24, -5, 0, -2, 24, -5, Vg.Lighten(rose, 0.4f), 1.2f);
                // Bailarina moguri que da vueltas.
                var spin = time * 1.5f;
                v.Ellipse(0, -26, 9, 2.2f, Vg.Lighten(Gold, 0.2f), L, 1);
                v.Line(0, -27, 0, -31, L, 1.4f);
                v.Poly(new Vector2[] { new(-7, -31), new(-2, -36), new(2, -36), new(7, -31), new(3, -29.6f), new(0, -31), new(-3, -29.6f) }, Vg.Col(255, 206, 224), L, 1);
                foreach (var s in new[] { -1, 1 })
                    v.Curve(s * 2, -35, s * (3 + (4 * MathF.Abs(MathF.Cos(spin)))), -40, 0, -45, L, 1.5f);
                var face = v.At(new Vector2(0, -39));
                face.Stretch = new Vector2(MathF.Max(0.35f, MathF.Abs(MathF.Cos(spin))), 1);
                MogFace(face, 0.44f, Vg.Col(240, 84, 104), true);
                v.Line(27, -12, 34, -12, L, 3);
                v.Line(34, -12, 34, -12 + (MathF.Sin(spin) * 6), L, 2.6f);
                Knob(v, 34, -12 + (MathF.Sin(spin) * 6), 2.2f);
                if (!icon)
                    Notes(v, 8, -56, time, 14);
                break;
            }

            case "furn_pomfountain":
            {
                Shadow(v, 0, 1, 33, 4);
                var marble = Vg.Col(236, 236, 246);
                var water = Vg.Col(146, 212, 246);
                MogPainter.Solid(v, new Vector2(0, -4), Soft(new(-31, -9), new(-27, -1), new(-14, 3), new(14, 3), new(27, -1), new(31, -9), new(0, -9)), marble, Vg.Col(196, 200, 222), L, 1.5f, 0.92f, -0.4f, -0.4f);
                v.Ellipse(0, -9, 32, 6.4f, marble, L, 1.5f);
                v.Ellipse(0, -9, 27, 4.4f, water, Vg.Col(98, 160, 206), 1);
                for (var i = 0; i < 2; i++)
                {
                    var f = ((time * 0.6f) + (i * 0.5f)) % 1;
                    v.Ellipse(0, -9, 6 + (f * 18), 1 + (f * 3), 0, Vg.Col(255, 255, 255, (int)(200 * (1 - f))), 1);
                }

                Leg(v, 0, -37, -8, 11, marble);
                MogPainter.Solid(v, new Vector2(0, -39), Soft(new(-18, -43), new(-12, -36), new(0, -34), new(12, -36), new(18, -43), new(0, -44)), marble, Vg.Col(196, 200, 222), L, 1.4f, 0.9f, -0.3f, -0.3f);
                v.Ellipse(0, -43, 18.6f, 4, marble, L, 1.4f);
                v.Ellipse(0, -43, 14.6f, 2.6f, water, Vg.Col(98, 160, 206), 0.9f);
                // Cortinas de agua a los lados.
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 15, -42, s * 22, -36, s * 21, -10, Vg.Col(170, 226, 252, 190), 3.4f);
                    v.Curve(s * 15, -42, s * 22, -36, s * 21, -10, Vg.Col(255, 255, 255, 150), 1.1f);
                    v.Ellipse(s * 21, -9, 4, 1.4f, Vg.Col(255, 255, 255, 190));
                }

                var bob = icon ? 0 : MathF.Sin(time * 3) * 2;
                for (var i = 0; i < 3; i++)
                    v.Curve((i - 1) * 4, -43, (i - 1) * 7, -50, (i - 1) * 5, -53 + bob, Vg.Col(190, 234, 255, 200), 1.8f);
                MogPainter.DrawPom(v, Pet.PomShape.Round, Vg.Col(242, 92, 118), new Vector2(0, -59 + bob), 8, L, time);
                for (var i = 0; i < 8; i++)
                {
                    var f = ((time * 0.8f) + (i * 0.125f)) % 1;
                    var side = i % 2 == 0 ? -1 : 1;
                    v.Circle(side * (6 + (f * 14)), -54 + (f * f * 48) - (f * 16), 1.4f, Vg.Col(206, 240, 255, (int)(240 * (1 - f))), Vg.Col(110, 176, 220, (int)(160 * (1 - f))), 0.6f);
                }

                if (!icon)
                    ScenePainter.AddLight(v.P(0, -58), 4 * v.Scale, Vg.Col(255, 140, 170));
                break;
            }

            case "furn_adv_flowerpot":
            {
                Shadow(v, 0, 0, 20, 3);
                var sway = MathF.Sin(time * 1.5f) * 1.5f;
                foreach (var (a, len) in new[] { (-1f, 17f), (1f, 17f), (-0.5f, 20f), (0.5f, 20f) })
                    MogPainter.Feather(v, new Vector2(0, -24), new Vector2(MathF.Sin(a) * len, -24 - (MathF.Cos(a) * len)), 2.6f, Vg.Darken(Green, 0.1f), L, 1, Vg.Darken(Green, 0.34f));
                Stem(v, new Vector2(-7, -26), new Vector2(-16 + sway, -44), -3, Vg.Col(252, 138, 164), 6);
                Stem(v, new Vector2(7, -26), new Vector2(16 + sway, -43), 3, White, 6);
                Stem(v, new Vector2(-3, -26), new Vector2(-6 + sway, -57), -2, Vg.Col(255, 220, 110), 6.4f);
                Stem(v, new Vector2(3, -26), new Vector2(7 + sway, -55), 2, Vg.Col(176, 156, 246), 6.4f);
                Pot(v, 0, 0, 15, 11, 24, Vg.Col(206, 132, 90));
                v.Ellipse(-4, -8, 5, 2.4f, Vg.Col(128, 176, 96, 210));
                v.Circle(0, -7, 2, Vg.Col(150, 196, 110, 210));
                v.Line(6, -19, 3, -13, Vg.Darken(Vg.Col(206, 132, 90), 0.4f), 1);
                v.Line(3, -13, 5, -9, Vg.Darken(Vg.Col(206, 132, 90), 0.4f), 1);
                if (!icon)
                {
                    var b = v.At(new Vector2(4 + (MathF.Sin(time * 0.8f) * 17), -62 + (MathF.Sin(time * 1.7f) * 5)));
                    var flap = 0.3f + (0.7f * MathF.Abs(MathF.Sin(time * 9)));
                    foreach (var s in new[] { -1, 1 })
                    {
                        b.Ellipse(s * 2.6f * flap, -1.4f, 2.6f * flap, 2.6f, Vg.Col(140, 204, 250), L, 0.8f);
                        b.Ellipse(s * 2 * flap, 1.8f, 1.9f * flap, 1.8f, Vg.Col(190, 228, 255), L, 0.8f);
                    }

                    b.Line(0, -2.4f, 0, 2.6f, L, 1.2f);
                }

                break;
            }

            case "furn_adv_shell":
            {
                Shadow(v, 0, 0, 34, 4);
                foreach (var (x, w) in new[] { (-26f, 9f), (24f, 11f), (0f, 16f) })
                    v.Ellipse(x, -1, w, 2.6f, Vg.Col(244, 222, 172), Vg.Col(196, 164, 110), 1);
                var pink = Vg.Col(255, 206, 204);
                Span<Vector2> fan = stackalloc Vector2[30];
                fan[0] = new Vector2(-9, -3);
                fan[29] = new Vector2(9, -3);
                for (var i = 0; i < 28; i++)
                {
                    var a = MathF.PI + 0.12f + (i / 27f * (MathF.PI - 0.24f));
                    var r = 38 + (MathF.Abs(MathF.Sin(i / 27f * 7 * MathF.PI)) * 4);
                    fan[i + 1] = new Vector2(MathF.Cos(a) * r * 0.84f, -4 + (MathF.Sin(a) * r));
                }

                MogPainter.Solid(v, new Vector2(0, -14), fan, pink, Vg.Col(232, 156, 164), L, 1.6f, 0.94f, -0.3f, -0.3f);
                for (var i = 1; i < 7; i++)
                {
                    var a = MathF.PI + 0.12f + (i / 7f * (MathF.PI - 0.24f));
                    v.Line(MathF.Cos(a) * 9, -6 + (MathF.Sin(a) * 6), MathF.Cos(a) * 31, -4 + (MathF.Sin(a) * 37), Vg.Col(222, 142, 154), 1.3f);
                }

                foreach (var r in new[] { 18f, 28f })
                    v.Arc(0, -4, r * 0.84f, r, MathF.PI + 0.2f, MathF.Tau - 0.2f, Vg.Col(255, 240, 236, 190), 1.3f);
                MogPainter.Solid(v, new Vector2(0, -3), Soft(new(-15, -6), new(-8, -9), new(0, -8), new(8, -9), new(15, -6), new(8, 1), new(-8, 1)), Vg.Lighten(pink, 0.3f), pink, L, 1.3f, 0.86f, 0, -0.3f);
                var shine = 0.5f + (0.5f * MathF.Sin(time * 2));
                v.Circle(0, -10, 8.4f, Vg.Col(255, 255, 255, (int)(50 * shine) + 20));
                v.Circle(0, -10, 5.6f, Vg.Col(226, 222, 240), L, 1.2f);
                v.Circle(-0.6f, -10.8f, 4.2f, Vg.Col(250, 248, 255));
                v.Circle(-2, -12, 1.4f, White);
                v.Star(3, -14, 1.4f + (2.4f * shine), White, time * 0.4f);
                var star = v.At(new Vector2(28, -5), 0.3f);
                star.Star(0, 0, 7, L);
                star.Star(0, 0, 5.4f, Vg.Col(250, 160, 100));
                star.Circle(0, 0, 0.9f, Vg.Col(255, 220, 170));
                break;
            }

            case "furn_adv_geode":
            {
                Shadow(v, 0, 0, 27);
                var rock = Vg.Col(150, 134, 156);
                var glow = 0.6f + (0.4f * MathF.Sin(time * 2));
                v.Circle(0, -20, 28, Vg.Col(190, 150, 255, (int)(34 * glow)));
                MogPainter.Solid(v, new Vector2(0, -18), Soft(new(-25, -14), new(-23, -27), new(-12, -37), new(3, -39), new(18, -33), new(26, -20), new(23, -6), new(11, 0), new(-11, 0), new(-22, -4)), rock, Vg.Darken(rock, 0.26f), L, 1.7f, 0.93f, -0.5f, -0.6f);
                foreach (var (x, y) in new[] { (-20f, -24f), (-15f, -5f), (17f, -5f), (21f, -22f), (-6f, -36f) })
                    v.Ellipse(x, y, 2.4f, 1.3f, Vg.Darken(rock, 0.22f));
                var hole = Soft(new(-17, -15), new(-15, -26), new(-3, -32), new(11, -29), new(18, -18), new(14, -7), new(1, -4), new(-12, -7));
                v.Fan(new Vector2(0, -18), hole, Vg.Col(240, 226, 240), L, 1.3f);
                v.Fan(new Vector2(0, -18), Array.ConvertAll(hole, p => new Vector2(0, -18) + ((p - new Vector2(0, -18)) * 0.86f)), Vg.Col(108, 66, 160));
                v.Fan(new Vector2(0, -18), Array.ConvertAll(hole, p => new Vector2(0, -18) + ((p - new Vector2(0, -18)) * 0.6f)), Vg.Col(72, 42, 118));
                for (var i = 0; i < 9; i++)
                {
                    var a = (i / 9f * MathF.Tau) + 0.2f;
                    var (sin, cos) = MathF.SinCos(a);
                    var root = new Vector2(cos * 14, -18 + (sin * 11));
                    var tip = new Vector2(cos * (3 + (i % 3 * 2)), -18 + (sin * (2 + (i % 3))));
                    var n = Vector2.Normalize(new Vector2(-(tip - root).Y, (tip - root).X)) * 2.6f;
                    var col = Vg.Mix(Vg.Col(172, 124, 240), Vg.Col(244, 220, 255), ((i % 3) * 0.3f) + (glow * 0.2f));
                    var neck = Vector2.Lerp(root, tip, 0.6f);
                    v.Poly(new Vector2[] { root - n, neck - n, tip, neck + n, root + n }, col, Vg.Col(66, 36, 108), 1);
                    v.Line((root - (n * 0.3f)).X, (root - (n * 0.3f)).Y, (neck - (n * 0.3f)).X, (neck - (n * 0.3f)).Y, Vg.Col(255, 255, 255, 170), 0.9f);
                }

                v.Star(-5, -23, 2 + (2.6f * glow), White, time * 0.3f);
                v.Star(8, -14, 4.6f - (3 * glow), White, time * 0.3f);
                if (!icon)
                    ScenePainter.AddLight(v.P(0, -16), 6 * v.Scale * glow, Vg.Col(190, 150, 255));
                break;
            }

            case "furn_adv_statue":
            {
                // Moguri antiguo de piedra, con musgo, grietas y runas que laten.
                Shadow(v, 0, 0, 27);
                var stone = Vg.Col(206, 202, 190);
                var dark = Vg.Col(158, 154, 146);
                Block(v, -23, -8, 23, 0, 1.4f, dark, 1.5f);
                Block(v, -18, -15, 18, -7, 1.4f, stone, 1.4f);
                var pulse = 0.5f + (0.5f * MathF.Sin(time * 1.6f));
                foreach (var (x, k) in new[] { (-10f, 0), (0f, 1), (10f, 2) })
                {
                    var rune = Vg.Mix(dark, Vg.Col(120, 214, 236), pulse);
                    v.Line(x - 2, -13, x - 2, -9, rune, 1.2f);
                    v.Line(x - 2, k == 1 ? -11 : -13, x + 2, k == 2 ? -13 : -10, rune, 1.2f);
                }

                foreach (var s in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                        MogPainter.Feather(v, new Vector2(s * 8, -30), new Vector2(s * (28 - (i * 5)), -42 + (i * 9)), 4, Vg.Mix(dark, stone, i * 0.4f), L, 1.2f, Vg.Darken(dark, 0.3f));
                    v.Ellipse(s * 8, -16, 6, 3.6f, dark, L, 1.3f);
                }

                MogPainter.Solid(v, new Vector2(0, -28), Soft(new(-13, -20), new(-12, -34), new(0, -40), new(12, -34), new(13, -20), new(0, -14.6f)), stone, dark, L, 1.5f, 0.9f, -0.5f, -0.4f);
                // Manos juntas sujetando un cristal.
                foreach (var s in new[] { -1, 1 })
                    v.Ellipse(s * 6, -28, 5, 3.6f, stone, L, 1.2f);
                Gem(v, 0, -29, 3.6f, Vg.Mix(Vg.Col(110, 170, 200), Vg.Col(170, 240, 255), pulse));
                foreach (var s in new[] { -1, 1 })
                    MogPainter.Horn(v, new Vector2(s * 14, -62), new Vector2(s * 19, -74), new Vector2(s * 15, -78), new Vector2(s * 7, -72), new Vector2(s * 5, -68), stone, L, 1.4f);
                v.Curve(0, -69, 2, -74, 0, -78, L, 3);
                v.Curve(0, -69, 2, -74, 0, -78, dark, 1.4f);
                v.Circle(0, -81, 5, dark, L, 1.4f);
                v.Circle(-0.8f, -81.8f, 3.4f, stone);
                MogPainter.Solid(v, new Vector2(0, -55), Soft(new(-18, -54), new(-14, -65), new(0, -69), new(14, -65), new(18, -54), new(12, -44), new(0, -41), new(-12, -44)), stone, dark, L, 1.6f, 0.91f, -0.5f, -0.6f);
                foreach (var s in new[] { -1, 1 })
                    v.Arc(s * 7, -55, 2.8f, 2, 0.2f, MathF.PI - 0.2f, L, 1.5f);
                v.Ellipse(0, -51.4f, 3, 2.2f, dark, L, 1.1f);
                v.Line(8, -66, 5, -61, Vg.Darken(dark, 0.4f), 1.1f);
                v.Line(5, -61, 8, -58.6f, Vg.Darken(dark, 0.4f), 1.1f);
                var moss = Vg.Col(130, 178, 98);
                foreach (var (x, y, rx) in new[] { (-11f, -65f, 5f), (-15f, -61f, 3f), (15f, -7.6f, 5f), (10f, -7f, 3f), (-9f, -37f, 4f), (-19f, 0f, 5f) })
                    v.Ellipse(x, y, rx, 2, moss, Vg.Col(84, 126, 72), 0.9f);
                MogPainter.Blossom(v, 16, -10, 2.4f, White, Gold, L);
                break;
            }

            default:
                return false;
        }

        return true;
    }

    private static bool OnWall(Vg v, string id, float time, bool icon)
    {
        switch (id)
        {
            case "furn_window":
            {
                // El cielo de la ventana sigue la hora: día azul, atardecer naranja y noche con luna y estrellas.
                var (day, dusk) = ScenePainter.LightAt(ScenePainter.Hour);
                var night = 1 - day;
                var sky = Vg.Mix(Vg.Mix(Vg.Col(28, 34, 82), Vg.Col(132, 198, 246), day), Vg.Col(246, 146, 110), dusk * 0.75f);
                var low = Vg.Mix(Vg.Mix(Vg.Col(62, 66, 130), Vg.Col(214, 238, 252), day), Vg.Col(255, 212, 150), dusk * 0.8f);
                Round(v, -36, -68, 36, 1, 1.6f, sky, L, 1.6f);
                for (var i = 0; i < 8; i++)
                    v.Rect(-34, -66 + (i * 8.2f), 34, -57.6f + (i * 8.2f), Vg.Mix(sky, low, i / 7f));
                if (night > 0.35f)
                {
                    var a = Math.Clamp((night - 0.35f) * 1.6f, 0, 1);
                    for (var i = 0; i < 9; i++)
                    {
                        var tw = 0.5f + (0.5f * MathF.Sin((time * 2) + (i * 1.7f)));
                        v.Star(-29 + (i * 9.3f % 57), -61 + (i * 13 % 34), 1.2f + (tw * 0.8f), Vg.Col(255, 250, 220, (int)(a * (130 + (120 * tw)))));
                    }

                    v.Circle(17, -51, 11, Vg.Col(250, 245, 215, (int)(a * 40)));
                    v.Circle(17, -51, 7.6f, Vg.Col(252, 246, 218, (int)(a * 255)));
                    v.Circle(14.6f, -52.4f, 1.4f, Vg.Col(226, 216, 180, (int)(a * 255)));
                    v.Circle(19, -48.6f, 1.8f, Vg.Col(226, 216, 180, (int)(a * 255)));
                }
                else
                {
                    var (sx, sy, sc) = dusk > 0.3f ? (-14f, -17f, Vg.Col(255, 164, 92)) : (19f, -52f, Vg.Col(255, 232, 130));
                    v.Circle(sx, sy, 12, Vg.WithAlpha(sc, 0.26f));
                    v.Circle(sx, sy, 7.6f, sc);
                    v.Circle(sx - 1.4f, sy - 1.6f, 4.6f, Vg.Lighten(sc, 0.4f));
                }

                // Nubes que cruzan, sin salirse del marco.
                var cw = Vg.Mix(Vg.Col(104, 110, 162), White, Math.Clamp(day + (dusk * 0.3f), 0, 1));
                var cx = -26 + (((time * 3) + 20) % 52);
                var edge = Math.Clamp(MathF.Min(cx + 26, 26 - cx) / 6, 0, 1);
                Cloud(v.At(new Vector2(cx, -45)), stackalloc Vector3[] { new(-5, 0, 3), new(0, -2.4f, 4), new(5, 0, 3) }, Vg.WithAlpha(cw, 0.95f * edge), Vg.WithAlpha(Vg.Darken(cw, 0.1f), 0.9f * edge), 0);
                // Colinas y arbolitos.
                var hill = Vg.Mix(Vg.Col(38, 54, 82), Vg.Col(140, 200, 118), Math.Clamp(day, 0, 1));
                v.Fan(new Vector2(-14, -2), Soft(new(-34, 0), new(-34, -12), new(-20, -18), new(-2, -10), new(8, -1)), Vg.Darken(hill, 0.12f));
                v.Fan(new Vector2(16, -2), Soft(new(34, 0), new(34, -14), new(20, -14), new(4, -7), new(-12, -1)), hill);
                foreach (var (x, y, r) in new[] { (-23f, -18f, 4f), (22f, -17f, 4.6f), (28f, -16f, 3.4f) })
                {
                    v.Line(x, y + 6, x, y, Vg.Darken(Walnut, 0.4f * (1 - day)), 1.4f);
                    v.Circle(x, y - 1, r, Vg.Darken(hill, 0.26f));
                    v.Circle(x - 0.8f, y - 2, r * 0.6f, Vg.Darken(hill, 0.1f));
                }

                Glass(v, -34, -66, 34, -1, 0.14f);
                // Marco, cruceta, cortinillas y alféizar con tiestos.
                foreach (var (x0, y0, x1, y1) in new[] { (-1.9f, -67f, 1.9f, 0f), (-35f, -35.6f, 35f, -32f) })
                    Block(v, x0, y0, x1, y1, 0.6f, Oak, 1.2f, false);
                foreach (var x in new[] { -38f, 33.4f })
                    Wood(v, x, -68, x + 4.6f, 1, Oak, 1.2f, true, 1.3f);
                foreach (var s in new[] { -1, 1 })
                {
                    var c = Vg.Col(250, 176, 170);
                    MogPainter.Solid(v, new Vector2(s * 29, -52), Soft(new(s * 35, -69), new(s * 12, -69), new(s * 20, -58), new(s * 31, -45), new(s * 33, -33), new(s * 36, -33)), c, Vg.Darken(c, 0.16f), L, 1.2f, 0.9f, -0.2f, -0.3f);
                    v.Curve(s * 20, -68, s * 26, -58, s * 33, -46, Vg.Darken(c, 0.24f), 0.9f);
                    v.Curve(s * 28, -68, s * 32, -58, s * 35, -48, Vg.Darken(c, 0.24f), 0.9f);
                    v.Line(s * 37, -44, s * 29.6f, -43.6f, Gold, 2);
                }

                Wood(v, -41, -73, 41, -67, Walnut, 1.8f);
                Wood(v, -42, 0, 42, 6, Walnut, 1.8f);
                Pot(v, -21, 0, 5, 3.6f, 8, Vg.Col(226, 134, 98));
                Stem(v, new Vector2(-22, -8), new Vector2(-25, -18), -2, Vg.Col(255, 150, 170), 3.6f);
                Stem(v, new Vector2(-20, -8), new Vector2(-17, -20), 2, Vg.Col(255, 226, 120), 3.6f);
                break;
            }

            case "furn_starwindow":
            {
                Vector2[] Ring(float rx, float ry)
                {
                    var o = new Vector2[28];
                    for (var i = 0; i < 28; i++)
                        o[i] = new Vector2(MathF.Cos(i * MathF.Tau / 28) * rx, -36 + (MathF.Sin(i * MathF.Tau / 28) * ry));
                    return o;
                }

                v.Fan(new Vector2(0, -36), Ring(34, 39), Vg.Darken(Gold, 0.1f), L, 1.7f);
                v.Fan(new Vector2(-0.4f, -36.6f), Ring(32, 37), Gold);
                v.Fan(new Vector2(0, -36), Ring(28.6f, 33.6f), Vg.Col(34, 32, 84), L, 1.3f);
                v.Ellipse(0, -28, 26, 22, Vg.Col(72, 56, 136, 150));
                v.Ellipse(-4, -22, 20, 12, Vg.Col(136, 86, 176, 110));
                // Vía láctea y constelación.
                for (var i = 0; i < 9; i++)
                    v.Circle(-20 + (i * 5), -18 - (i * 4.4f) + (MathF.Sin(i * 2) * 3), 5, Vg.Col(190, 170, 250, 34));
                var con = new Vector2[] { new(-17, -48), new(-9, -55), new(-2, -48), new(-7, -39), new(-16, -34) };
                for (var i = 0; i < con.Length - 1; i++)
                    v.Line(con[i].X, con[i].Y, con[i + 1].X, con[i + 1].Y, Vg.Col(200, 210, 255, 110), 0.8f);
                for (var i = 0; i < 16; i++)
                {
                    var tw = 0.5f + (0.5f * MathF.Sin((time * 2) + (i * 1.3f)));
                    var p = i < 5 ? con[i] : new Vector2(-20 + (i * 37 % 41), -58 + (i * 23 % 46));
                    v.Star(p.X, p.Y, (i < 5 ? 2 : 1.1f) + tw, Vg.Col(255, 246, 200, (int)(130 + (120 * tw))), time * 0.3f);
                }

                v.Circle(14, -52, 11, Vg.Col(250, 244, 210, 40));
                v.Circle(14, -52, 7.4f, Vg.Col(252, 244, 206));
                v.Circle(17.6f, -54, 6.4f, Vg.Col(38, 34, 88));
                var fall = (time * 0.35f) % 1;
                if (!icon && fall < 0.3f)
                {
                    var k = fall / 0.3f;
                    v.Line(16 - (k * 26), -40 + (k * 18), 23 - (k * 26), -45 + (k * 18), Vg.Col(255, 255, 230, (int)(255 * MathF.Sin(k * MathF.PI))), 1.6f);
                }

                foreach (var (a, b, c, d) in new[] { (0f, -69.4f, 0f, -2.6f), (-28f, -36f, 28f, -36f) })
                {
                    v.Line(a, b, c, d, L, 4);
                    v.Line(a, b, c, d, Gold, 2.2f);
                }

                v.Circle(0, -36, 5, Gold, L, 1.2f);
                v.Star(0, -36, 3.6f, Vg.Lighten(Gold, 0.6f));
                for (var i = 0; i < 8; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 8) + 0.39f);
                    v.Circle(cos * 31, -36 + (sin * 36), 1.3f, Vg.Lighten(Gold, 0.6f), Vg.Darken(Gold, 0.4f), 0.7f);
                }

                Block(v, -36, 0, 36, 5.6f, 2, Gold, 1.4f);
                if (!icon)
                    ScenePainter.AddLight(v.P(12, -52), 4 * v.Scale, Vg.Col(240, 240, 200));
                break;
            }

            case "furn_painting":
            {
                Frame(v, -34, -54, 34, 2, 6, Gold, Vg.Col(168, 216, 244));
                v.Rect(-27.4f, -30, 27.4f, -4.6f, Vg.Col(214, 238, 248));
                v.Circle(14, -39, 7.6f, Vg.Col(255, 226, 120, 90));
                v.Circle(14, -39, 5, Vg.Col(255, 226, 120));
                Cloud(v.At(new Vector2(-13, -40)), stackalloc Vector3[] { new(-5, 0, 3), new(0, -2, 4), new(5, 0, 3) }, White, Vg.Col(224, 236, 250), 0);
                v.Poly(new Vector2[] { new(-27.4f, -20), new(-16, -34), new(-4, -18), new(-27.4f, -14) }, Vg.Col(140, 156, 200));
                v.Poly(new Vector2[] { new(-19.4f, -30), new(-16, -34), new(-12.6f, -29.6f), new(-15, -28), new(-17, -29.6f) }, White);
                v.Poly(new Vector2[] { new(-10, -16), new(4, -30), new(20, -15) }, Vg.Col(164, 178, 216));
                v.Poly(new Vector2[] { new(0.6f, -26.6f), new(4, -30), new(8, -26), new(5, -24.6f) }, White);
                v.Fan(new Vector2(-10, -7), Soft(new(-27.4f, -4.6f), new(-27.4f, -14), new(-14, -18), new(2, -12), new(14, -4.6f)), Vg.Col(120, 186, 112));
                v.Fan(new Vector2(14, -6), Soft(new(27.4f, -4.6f), new(27.4f, -16), new(12, -13), new(-2, -4.6f)), Vg.Col(154, 208, 122));
                v.Curve(2, -4.6f, 8, -9, 2, -12, Vg.Col(240, 220, 170), 2.4f);
                v.Rect(-15, -15, -8, -9.4f, Vg.Col(252, 236, 212), L, 0.8f);
                v.Tri(-17, -15, -6, -15, -11.5f, -20, Vg.Col(228, 104, 92), L, 0.8f);
                foreach (var (x, y) in new[] { (18f, -13f), (23f, -12f) })
                {
                    v.Line(x, y + 3, x, y, Walnut, 1.2f);
                    v.Circle(x, y - 2, 3, Vg.Col(82, 148, 92), L, 0.8f);
                }

                foreach (var (x, y) in new[] { (-31f, -51f), (31f, -51f), (31f, -1f), (-31f, -1f) })
                    Knob(v, x, y, 2.6f);
                break;
            }

            case "furn_clock":
            {
                // Reloj de cuco: la hora es la de verdad y el péndulo oscila.
                var swing = icon ? 0.2f : MathF.Sin(time * 3.1f) * 0.34f;
                var p = v.At(new Vector2(0, -6), -swing);
                p.Line(0, 0, 0, 15, L, 2.8f);
                p.Line(0, 0, 0, 15, Gold, 1.4f);
                Knob(p, 0, 17, 4);
                v.Circle(0, -24, 23, Vg.Darken(Walnut, 0.16f), L, 1.7f);
                v.Circle(-0.5f, -24.6f, 21.4f, Oak);
                for (var i = 0; i < 12; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 12) + 0.26f);
                    v.Circle(s * 19.6f, -24 - (c * 19.6f), 1.2f, Vg.Darken(Walnut, 0.1f));
                }

                v.Circle(0, -24, 17.4f, Linen, L, 1.3f);
                for (var i = 0; i < 12; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
                    if (i % 3 == 0)
                        v.Circle(s * 13.6f, -24 - (c * 13.6f), 1.7f, Vg.Col(232, 104, 112));
                    else
                        v.Line(s * 13, -24 - (c * 13), s * 15, -24 - (c * 15), L, 1.1f);
                }

                v.Heart(0, -17.6f, 1.8f, Vg.Col(250, 180, 190));
                var now = Game.GameClock.RealNow;
                var ha = ((now.Hour % 12) + (now.Minute / 60f)) / 12f * MathF.Tau;
                var ma = now.Minute / 60f * MathF.Tau;
                foreach (var (a, len, w) in new[] { (ha, 8.4f, 2.6f), (ma, 12.6f, 1.7f) })
                {
                    v.Line(0, -24, MathF.Sin(a) * len, -24 - (MathF.Cos(a) * len), L, w);
                    v.Circle(MathF.Sin(a) * len * 0.7f, -24 - (MathF.Cos(a) * len * 0.7f), w * 0.85f, L);
                }

                Knob(v, 0, -24, 2.2f);
                foreach (var s in new[] { -1, 1 })
                    MogPainter.Leaf(v.At(new Vector2(s * 3, -47), 0, 0.7f), new Vector2(s * 15, 2), 5, Vg.Col(140, 192, 112), L);
                MogPainter.Blossom(v, 0, -47, 4.6f, Vg.Col(252, 150, 168), Gold, L);
                break;
            }

            case "furn_shelf":
            {
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 32, 11, s * 33, 1, s * 22, 0, L, 5);
                    v.Curve(s * 32, 10.6f, s * 33, 1, s * 22, 0, Walnut, 3);
                }

                Wood(v, -43, -6, 43, 1, Oak, 2);
                Cup(v, -24, -6, 0.98f, Vg.Col(222, 150, 96));
                Cup(v, 0, -6, 1.24f, Gold);
                Cup(v, 24, -6, 0.98f, Vg.Col(210, 220, 234));
                MogPainter.Ribbon(v, 0, -9, 0.5f, Vg.Col(236, 92, 104), L);
                var tw = MathF.Max(0, MathF.Sin(time * 2));
                v.Star(7, -34, 4.4f * tw, White, time * 0.3f);
                break;
            }

            case "furn_mirror":
            {
                MogPainter.Solid(v, new Vector2(0, -31), Soft(new(0, -64), new(15, -57), new(24, -44), new(26, -30), new(22, -14), new(12, -3), new(0, 1), new(-12, -3), new(-22, -14), new(-26, -30), new(-24, -44), new(-15, -57)), Gold, Vg.Darken(Gold, 0.24f), L, 1.7f, 0.95f, -0.3f, -0.4f);
                v.Ellipse(0, -30, 19, 26, Vg.Col(178, 212, 236), L, 1.4f);
                v.Ellipse(-1, -31, 17, 23.6f, Vg.Col(212, 234, 248));
                v.Ellipse(-3, -36, 12, 15, Vg.Col(234, 246, 254));
                var g = icon ? 0 : MathF.Max(0, 1 - MathF.Abs((((time * 0.35f) % 1) * 5) - 1));
                v.Poly(new Vector2[] { new(-12, -40), new(3, -52), new(7, -50), new(-13, -34) }, Vg.Col(255, 255, 255, 170 + (int)(80 * g)));
                v.Poly(new Vector2[] { new(-13, -29), new(9, -47), new(11, -45), new(-12, -26) }, Vg.Col(255, 255, 255, 120 + (int)(80 * g)));
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 4, -61, s * 14, -61, s * 15, -53, Vg.Lighten(Gold, 0.5f), 1.3f);
                    v.Curve(s * 4, -1, s * 14, -2, s * 17, -10, Vg.Darken(Gold, 0.34f), 1.3f);
                    MogPainter.Blossom(v, s * 21.6f, -31, 3, Vg.Col(255, 186, 200), Gold, L);
                }

                Gem(v, 0, -60, 4.4f, Vg.Col(238, 96, 124));
                v.Star(9, -41, 1.4f + (3 * g), White, time * 0.3f);
                break;
            }

            case "furn_map":
            {
                var paper = Vg.Col(246, 226, 180);
                var ink = Vg.Col(140, 98, 64);
                MogPainter.Solid(v, new Vector2(0, -23), new Vector2[] { new(-37, -48), new(-20, -46), new(0, -48.6f), new(20, -46), new(37, -48), new(36, -34), new(38, -20), new(36, 1), new(18, -1), new(0, 1.6f), new(-18, -1), new(-37, 1), new(-36, -18), new(-38, -32) }, paper, Vg.Darken(paper, 0.18f), L, 1.5f, 0.95f, -0.3f, -0.3f);
                foreach (var x in new[] { -12f, 12f })
                    v.Line(x, -46, x, -0.4f, Vg.Col(206, 180, 130), 1);
                foreach (var y in new[] { -38f, -9f })
                    v.Curve(-33, y, 0, y + 2, 33, y, Vg.Col(150, 196, 214, 150), 1.2f);
                v.Fan(new Vector2(-15, -26), Soft(new(-30, -26), new(-24, -36), new(-13, -38), new(-5, -30), new(-7, -20), new(-16, -14), new(-27, -17)), Vg.Col(160, 204, 126), ink, 1.1f);
                v.Fan(new Vector2(15, -16), Soft(new(4, -16), new(9, -23), new(20, -22), new(28, -14), new(20, -7), new(8, -8)), Vg.Col(232, 200, 126), ink, 1.1f);
                v.Fan(new Vector2(19, -36), Soft(new(10, -36), new(16, -42), new(27, -40), new(28, -33), new(18, -30)), Vg.Col(216, 230, 244), ink, 1.1f);
                foreach (var (x, y) in new[] { (-20f, -29f), (-15f, -31f) })
                {
                    v.Line(x, y + 4, x, y, ink, 1.1f);
                    v.Tri(x - 2.6f, y + 1.4f, x + 2.6f, y + 1.4f, x, y - 4.6f, Vg.Col(96, 158, 96), ink, 0.8f);
                }

                v.Tri(16, -33, 24, -33, 20, -40, Vg.Col(170, 180, 206), ink, 0.9f);
                v.Tri(18.4f, -37, 21.6f, -37, 20, -40, White);
                v.Rect(9, -18, 13, -13, Linen, ink, 0.8f);
                v.Tri(8, -18, 14, -18, 11, -21, Vg.Col(232, 104, 92), ink, 0.8f);
                var red = Vg.Col(222, 70, 72);
                for (var i = 0; i < 9; i++)
                {
                    var q = MogPainter.Quad(new Vector2(-20, -20), new Vector2(0, -2), new Vector2(18, -13), i / 9f);
                    if (i % 2 == 0)
                        v.Circle(q.X, q.Y, 1.1f, red);
                    else
                        v.Line(q.X - 1.2f, q.Y, q.X + 1.2f, q.Y, red, 1.4f);
                }

                v.Line(18, -16, 24, -10, red, 2.2f);
                v.Line(24, -16, 18, -10, red, 2.2f);
                // Rosa de los vientos.
                var rose = v.At(new Vector2(-28, -8), icon ? 0 : MathF.Sin(time * 0.7f) * 0.1f);
                rose.Circle(0, 0, 5, Linen, ink, 0.9f);
                rose.Tri(-1.3f, 0, 1.3f, 0, 0, -6, red);
                rose.Tri(-1.3f, 0, 1.3f, 0, 0, 6, ink);
                foreach (var (x, y, c) in new[] { (-33f, -45f, red), (33f, -45f, Vg.Col(92, 160, 220)) })
                    Knob(v, x, y, 2.4f, c);
                break;
            }

            case "furn_poster":
            {
                var pt = v.At(Vector2.Zero, 0.01f);
                Block(pt, -25, -62, 25, 1, 1, Linen, 1.4f, false);
                pt.Rect(-21.6f, -58, 21.6f, -14, Vg.Col(255, 206, 222));
                for (var i = 0; i < 12; i++)
                {
                    var a = (i * MathF.Tau / 12) + (icon ? 0 : time * 0.12f);
                    if (i % 2 == 0)
                        pt.Tri(0, -36, MathF.Cos(a - 0.2f) * 21, -36 + (MathF.Sin(a - 0.2f) * 21), MathF.Cos(a + 0.2f) * 21, -36 + (MathF.Sin(a + 0.2f) * 21), Vg.Col(255, 226, 236));
                }

                MogFace(pt.At(new Vector2(0, -32)), 1.24f, Vg.Col(240, 84, 104), true);
                foreach (var (x, y, r) in new[] { (-17f, -52f, 3f), (17f, -50f, 2.6f), (17f, -20f, 3f) })
                    pt.Star(x, y, r, Vg.Col(255, 224, 110), 0.2f);
                pt.Heart(-17, -20, 2.8f, Vg.Col(240, 104, 140));
                pt.Text(-15.6f, -12.4f, "KUPO!", Vg.Col(206, 62, 108), 10.4f);
                foreach (var x in new[] { -19f, 19f })
                {
                    var tape = v.At(new Vector2(x, -61), x < 0 ? -0.6f : 0.6f);
                    tape.Rect(-6, -2.2f, 6, 2.2f, Vg.Col(170, 214, 244, 210), Vg.Col(120, 160, 196, 160), 0.7f);
                }

                break;
            }

            case "furn_plantshelf":
            {
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 32, 11, s * 33, 1, s * 22, 0, L, 5);
                    v.Curve(s * 32, 10.6f, s * 33, 1, s * 22, 0, Walnut, 3);
                }

                Wood(v, -43, -6, 43, 1, Oak, 2);
                var sway = MathF.Sin(time * 1.2f) * 1.2f;
                // Suculenta, hiedra colgante y tulipanes.
                foreach (var a in new[] { -1.2f, 1.2f, -0.7f, 0.7f, -0.25f, 0.3f })
                    MogPainter.Feather(v, new Vector2(-26, -18), new Vector2(-26 + (MathF.Sin(a) * 12), -18 - (MathF.Cos(a) * 14)), 3.2f, Vg.Mix(Vg.Col(130, 200, 170), Vg.Col(240, 170, 180), MathF.Abs(a) * 0.3f), L, 1.1f);
                Pot(v, -26, -6, 8, 6, 13, Vg.Col(238, 170, 112), White);
                Pot(v, 0, -6, 8, 6, 13, Vg.Col(128, 186, 214), White);
                foreach (var (x0, x1, y1) in new[] { (-4f, -10f, 14f), (4f, 9f, 19f), (0f, -1f, 9f) })
                {
                    v.Curve(x0, -19, x1 * 1.5f, -20, x1 + sway, y1, Vg.Col(70, 124, 74), 1.5f);
                    for (var i = 1; i <= 5; i++)
                    {
                        var q = MogPainter.Quad(new Vector2(x0, -19), new Vector2(x1 * 1.5f, -20), new Vector2(x1 + sway, y1), i / 5f);
                        var d = i % 2 == 0 ? 1 : -1;
                        MogPainter.Feather(v, q, q + new Vector2(d * 5, 3.4f), 2.4f, i % 2 == 0 ? Green : Vg.Lighten(Green, 0.2f), L, 0.9f);
                    }
                }

                MogPainter.Fuzz(v, 0, -21, 7, 3, 9, 2.4f, 0.3f, Green, L, 1.1f);
                foreach (var (x, y, c) in new[] { (19f, -31f, Vg.Col(248, 120, 130)), (26f, -36f, Vg.Col(255, 214, 110)), (33f, -30f, Vg.Col(196, 150, 236)) })
                {
                    var tip = new Vector2(x + sway, y);
                    v.Curve(26, -19, x, -24, tip.X, tip.Y, Vg.Col(70, 124, 74), 1.7f);
                    MogPainter.Feather(v, new Vector2(26, -19), new Vector2(26 + ((x - 26) * 1.6f), -26), 1.8f, Green, L, 0.9f);
                    MogPainter.Solid(v, tip + new Vector2(0, -2), Soft(tip + new Vector2(-3.6f, -6), tip + new Vector2(-1.6f, -4.6f), tip + new Vector2(0, -7), tip + new Vector2(1.6f, -4.6f), tip + new Vector2(3.6f, -6), tip + new Vector2(3, 0), tip + new Vector2(0, 1.6f), tip + new Vector2(-3, 0)), c, Vg.Darken(c, 0.2f), L, 1, 0.84f, -0.2f, 0);
                }

                Pot(v, 26, -6, 8, 6, 13, Vg.Col(236, 146, 166), White);
                break;
            }

            case "furn_trophy":
            {
                // Pez disecado de broma: guiña un ojo y mueve la cola.
                MogPainter.Solid(v, new Vector2(0, -26), Soft(new(-31, -26), new(-26, -44), new(0, -51), new(26, -44), new(31, -26), new(26, -7), new(0, -1), new(-26, -7)), Walnut, Vg.Darken(Walnut, 0.22f), L, 1.7f, 0.93f, -0.4f, -0.5f);
                v.Ellipse(0, -27, 25, 18.6f, Oak, Vg.Darken(Walnut, 0.4f), 1.2f);
                var blue = Vg.Col(126, 184, 232);
                var flap = icon ? 0 : MathF.Sin(time * 3) * 2;
                foreach (var d in new[] { -1, 1 })
                    MogPainter.Feather(v, new Vector2(14, -29), new Vector2(31, -29 + (d * 10) + flap), 4.4f, Vg.Col(250, 170, 100), L, 1.3f, Vg.Col(206, 120, 70));
                MogPainter.Horn(v, new Vector2(-8, -39), new Vector2(-2, -51), new Vector2(9, -48), new Vector2(9, -42), new Vector2(9, -38), Vg.Col(250, 170, 100), L, 1.3f);
                MogPainter.Solid(v, new Vector2(-2, -28), Soft(new(-23, -27), new(-18, -37), new(-5, -42), new(10, -38), new(18, -29), new(10, -19), new(-5, -15), new(-18, -19)), blue, Vg.Darken(blue, 0.2f), L, 1.6f, 0.9f, -0.4f, -0.7f);
                v.Ellipse(-5, -20.6f, 11, 4, Vg.Lighten(blue, 0.55f));
                for (var c = 0; c < 3; c++)
                {
                    for (var r = 0; r < 3; r++)
                        v.Arc(-1 + (c * 5) + ((r % 2) * 2.4f), -33.6f + (r * 4.4f), 2.4f, 2.4f, 0.1f, MathF.PI - 0.1f, Vg.Darken(blue, 0.3f), 0.9f);
                }

                v.Circle(-13, -31, 4, White, L, 1.2f);
                v.Circle(-13.8f, -31, 2, L);
                v.Circle(-14.4f, -31.8f, 0.7f, White);
                v.Ellipse(-22.4f, -26, 1.8f, 2.6f, Vg.Col(240, 122, 130), L, 1.1f);
                v.Ellipse(-10, -24.6f, 2.4f, 1.4f, Vg.Col(255, 170, 180, 200));
                MogPainter.Feather(v, new Vector2(-4, -25), new Vector2(5, -19 + (flap * 0.6f)), 2.6f, Vg.Col(250, 170, 100), L, 1.1f);
                Round(v, -14, -7, 14, 0, 1.4f, Gold, L, 1.2f);
                v.Line(-9, -4.4f, 9, -4.4f, Vg.Darken(Gold, 0.4f), 1);
                v.Line(-6, -2.2f, 6, -2.2f, Vg.Darken(Gold, 0.4f), 0.9f);
                break;
            }

            case "furn_roulette":
            {
                var spin = icon ? 0 : time * 0.5f;
                v.Circle(0, -30, 28.4f, Vg.Darken(Walnut, 0.16f), L, 1.7f);
                v.Circle(-0.5f, -30.6f, 26.8f, Walnut);
                v.Circle(0, -30, 23, L);
                var cols = new[] { Vg.Col(238, 92, 100), Linen, Vg.Col(104, 180, 230), Linen, Vg.Col(250, 204, 96), Linen, Vg.Col(130, 200, 130), Linen };
                for (var i = 0; i < 8; i++)
                {
                    var a0 = spin + (i * MathF.Tau / 8);
                    var pts = new Vector2[7];
                    pts[0] = new Vector2(0, -30);
                    for (var k = 0; k < 6; k++)
                        pts[k + 1] = new Vector2(MathF.Cos(a0 + (k * MathF.Tau / 40)) * 22, -30 + (MathF.Sin(a0 + (k * MathF.Tau / 40)) * 22));
                    v.Poly(pts, cols[i], L, 0.9f);
                    var m = a0 + (MathF.Tau / 16);
                    var at = new Vector2(MathF.Cos(m) * 15, -30 + (MathF.Sin(m) * 15));
                    if (i % 2 == 0)
                        v.Star(at.X, at.Y, 3.4f, White, m);
                    else
                        v.Heart(at.X, at.Y, 2.4f, Vg.Col(240, 122, 150));
                }

                for (var i = 0; i < 12; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
                    var on = icon || ((int)(time * 4) + i) % 3 == 0;
                    v.Circle(c * 25, -30 + (s * 25), 1.7f, on ? Vg.Col(255, 246, 180) : Vg.Col(214, 160, 80), L, 0.7f);
                }

                Knob(v, 0, -30, 5.4f);
                v.Star(0, -30, 3, Vg.Lighten(Gold, 0.6f), spin);
                MogPainter.Solid(v, new Vector2(0, -58), Soft(new(-5.4f, -62), new(5.4f, -62), new(4, -55), new(0, -48.6f), new(-4, -55)), Vg.Col(240, 92, 104), Vg.Col(190, 56, 76), L, 1.3f, 0.84f, -0.3f, -0.3f);
                break;
            }

            case "furn_banner":
            {
                var wave = icon ? 0 : MathF.Sin(time * 1.6f) * 2;
                var navy = Vg.Col(82, 94, 184);
                Pennant(v, 19, -65, -14, 9, navy, Gold, wave);
                var e = v.At(new Vector2(wave * 0.5f, -36));
                foreach (var s in new[] { -1, 1 })
                {
                    e.Curve(s * 9, 9, s * 15, 0, s * 9, -10, Gold, 1.4f);
                    foreach (var y in new[] { -6f, 0f, 6f })
                        MogPainter.Feather(e, new Vector2(s * 12, y + 2), new Vector2(s * 14.6f, y - 3), 1.5f, Gold, 0);
                }

                e.Star(0, 0, 10, L);
                e.Star(0, 0, 8.4f, Gold);
                e.Star(-0.4f, -0.4f, 5, Vg.Lighten(Gold, 0.5f));
                Rod(v, 23, -66, Walnut);
                break;
            }

            case "furn_adv_banner":
            {
                var wave = icon ? 0 : MathF.Sin(time * 1.6f) * 2;
                Pennant(v, 21, -58, -10, -7, Vg.Col(88, 138, 214), Vg.Col(250, 222, 130), wave);
                var e = v.At(new Vector2(wave * 0.5f, -32));
                e.Circle(0, 0, 14, Vg.Col(176, 216, 246), Vg.Col(250, 222, 130), 1.7f);
                e.Circle(6, -6, 3, Vg.Col(255, 236, 150));
                e.Poly(new Vector2[] { new(-12, 7), new(-5, -4), new(1, 7) }, Vg.Col(150, 166, 206), L, 1);
                e.Poly(new Vector2[] { new(-7, 9), new(2, -10), new(11.4f, 7.6f), new(4, 12) }, Vg.Col(198, 210, 234), L, 1.1f);
                e.Poly(new Vector2[] { new(-1.6f, -2.6f), new(2, -10), new(5.6f, -3), new(3, -4.4f), new(1.6f, -1.6f) }, White, L, 0.9f);
                Rod(v, 25, -58.6f, Walnut);
                for (var i = 0; i < 4; i++)
                {
                    var f = ((time * 0.25f) + (i * 0.27f)) % 1;
                    v.Circle(-13 + (i * 9) + (MathF.Sin((time * 1.4f) + i) * 2), -52 + (f * 38), 1.1f, Vg.Col(255, 255, 255, (int)(220 * MathF.Sin(f * MathF.PI))));
                }

                break;
            }

            case "furn_calendar":
            {
                v.Line(-11, -55, 0, -63, L, 1.6f);
                v.Line(11, -55, 0, -63, L, 1.6f);
                Knob(v, 0, -63, 2.2f, Vg.Col(240, 92, 112));
                Block(v, -23, -52, 24, 2, 1.4f, Vg.Darken(Linen, 0.1f), 1.3f, false);
                Block(v, -24, -54, 23, 0, 1.4f, Linen, 1.4f, false);
                Block(v, -24, -54, 23, -40, 1.4f, Vg.Col(238, 98, 110), 1.4f);
                foreach (var x in new[] { -15f, -5f, 5f, 15f })
                {
                    v.Circle(x, -50, 1.6f, L);
                    v.Line(x, -50, x, -57, L, 2.6f);
                    v.Line(x, -50.6f, x, -56.6f, Vg.Col(220, 226, 238), 1.3f);
                }

                MogFace(v.At(new Vector2(0, -44.4f)), 0.3f, Vg.Col(255, 220, 110));
                v.Heart(-15, -44, 1.8f, White);
                v.Heart(14, -44, 1.8f, White);
                for (var r = 0; r < 4; r++)
                {
                    for (var c = 0; c < 5; c++)
                    {
                        var i = (r * 5) + c;
                        var (x, y) = (-17.4f + (c * 8.4f), -33.6f + (r * 9.2f));
                        Round(v, x - 3.4f, y - 3.6f, x + 3.4f, y + 3.6f, 1, i < 11 ? Vg.Col(214, 240, 210) : Vg.Col(240, 232, 222), Vg.Col(208, 194, 180), 0.7f);
                        if (i < 11)
                        {
                            v.Line(x - 1.8f, y, x - 0.4f, y + 1.6f, Vg.Col(82, 160, 92), 1.3f);
                            v.Line(x - 0.4f, y + 1.6f, x + 2, y - 1.8f, Vg.Col(82, 160, 92), 1.3f);
                        }
                        else if (i == 11)
                        {
                            v.Circle(x, y, 4 + (MathF.Sin(time * 3) * 0.4f), 0, Vg.Col(240, 92, 112), 1.3f);
                        }
                        else if (i == 16)
                        {
                            v.Star(x, y, 2.6f, Gold);
                        }
                    }
                }

                v.Tri(23, -8, 23, 0, 14, 0, Vg.Col(216, 200, 186), L, 1);
                break;
            }

            default:
                return false;
        }

        return true;
    }

    private static bool OnFloor(Vg v, string id, float time)
    {
        switch (id)
        {
            case "furn_rug_red":
            {
                var gold = Vg.Col(255, 220, 136);
                var red = Vg.Col(214, 80, 82);
                Rug(v, 70, 13, red, gold);
                for (var i = 0; i < 16; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 16);
                    v.Ellipse(c * 51, s * 8.6f, 2.6f, 1.1f, gold);
                }

                v.Poly(new Vector2[] { new(-30, 0), new(0, -6.6f), new(30, 0), new(0, 6.6f) }, Vg.Col(150, 42, 62), gold, 1.2f);
                v.Poly(new Vector2[] { new(-18, 0), new(0, -4), new(18, 0), new(0, 4) }, Vg.Col(240, 140, 104), gold, 0.9f);
                v.Ellipse(0, 0, 5, 1.7f, gold);
                break;
            }

            case "furn_rug_blue":
            {
                var pale = Vg.Col(236, 244, 255);
                Rug(v, 70, 13, Vg.Col(94, 142, 220), pale);
                for (var i = 0; i < 14; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 14);
                    v.Arc(c * 50, s * 8.4f, 4.4f, 1.8f, 0, MathF.PI, Vg.Col(176, 210, 250), 1.2f);
                }

                foreach (var (x, k) in new[] { (-24f, 1f), (0f, 1.3f), (24f, 1f) })
                {
                    for (var i = 0; i < 6; i++)
                    {
                        var (s, c) = MathF.SinCos(i * MathF.Tau / 6);
                        v.Line(x, 0, x + (c * 8 * k), s * 3.4f * k, pale, 1.3f);
                        v.Ellipse(x + (c * 8 * k), s * 3.4f * k, 1.3f, 0.7f, pale);
                    }

                    v.Ellipse(x, 0, 2.4f * k, 1.1f * k, Vg.Col(255, 230, 150));
                }

                break;
            }

            case "furn_rug_round":
            {
                var cream = Vg.Col(252, 244, 218);
                var mint = Vg.Col(136, 200, 158);
                Rug(v, 54, 14, mint, cream, false);
                for (var i = 0; i < 28; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 28);
                    v.Ellipse(c * 54, s * 14, 3.4f, 1.9f, cream, L, 1);
                }

                v.Ellipse(0, 0, 35, 8.4f, Vg.Lighten(mint, 0.3f), cream, 1.4f);
                for (var i = 0; i < 8; i++)
                {
                    var (s, c) = MathF.SinCos((i * MathF.Tau / 8) + 0.2f);
                    v.Ellipse(c * 24, s * 5.6f, 5, 1.8f, Vg.Col(98, 168, 124));
                }

                for (var i = 0; i < 6; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 6);
                    v.Ellipse(c * 9, s * 2.6f, 5.4f, 2, Vg.Col(255, 186, 200));
                }

                v.Ellipse(0, 0, 5, 1.9f, Gold);
                break;
            }

            case "furn_rug_star":
            {
                Rug(v, 66, 13, Vg.Col(78, 66, 140), Vg.Col(206, 180, 250));
                v.Ellipse(-14, -1, 28, 5, Vg.Col(126, 92, 190, 110));
                v.Ellipse(18, 2, 24, 4, Vg.Col(196, 110, 190, 80));
                var moon = v.At(new Vector2(-1, 0));
                moon.Stretch = new Vector2(1, 0.42f);
                moon.Circle(0, 0, 14, Vg.Col(255, 238, 170));
                moon.Circle(6, -4, 12, Vg.Col(84, 70, 148));
                for (var i = 0; i < 11; i++)
                {
                    var tw = 0.6f + (0.4f * MathF.Sin((time * 1.6f) + (i * 1.9f)));
                    var x = -52 + (i * 10.6f);
                    if (MathF.Abs(x) < 12)
                        continue;
                    var st = v.At(new Vector2(x, ((i * 5 % 9) - 4) * 1.1f));
                    st.Stretch = new Vector2(1, 0.5f);
                    st.Star(0, 0, 5 * tw, Vg.Col(255, 232, 130), i);
                }

                break;
            }

            case "furn_rug_pom":
            {
                var pom = Vg.Col(240, 92, 112);
                for (var i = 0; i < 18; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 18);
                    if (s <= 0)
                        PomDot(c * 64, s * 14);
                }

                MogPainter.Fuzz(v, 0, 0, 60, 11.6f, 44, 3, 0.1f, Vg.Col(255, 250, 244), L, 1.4f);
                v.Ellipse(0, -0.6f, 57, 10, Vg.Col(255, 253, 250));
                v.Ellipse(0, -0.4f, 46, 7.8f, Vg.Col(255, 212, 224), Vg.Col(248, 170, 190), 1.2f);
                for (var i = 0; i < 10; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 10);
                    var h = v.At(new Vector2(c * 36, s * 5.6f));
                    h.Stretch = new Vector2(1, 0.55f);
                    h.Heart(0, 0, 3.4f, White);
                }

                for (var i = 0; i < 18; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 18);
                    if (s > 0)
                        PomDot(c * 64, s * 14);
                }

                v.Ellipse(0, 0.6f, 13, 4.6f, Vg.Darken(pom, 0.2f), L, 1.3f);
                v.Ellipse(-0.4f, -0.4f, 11.6f, 3.6f, pom);
                v.Ellipse(-4, -1.6f, 3.4f, 1, Vg.Lighten(pom, 0.6f));
                break;

                void PomDot(float x, float y)
                {
                    v.Circle(x, y, 4, Vg.Darken(pom, 0.16f), L, 1.1f);
                    v.Circle(x - 0.5f, y - 0.6f, 2.9f, pom);
                    v.Circle(x - 1.3f, y - 1.4f, 1, Vg.Lighten(pom, 0.6f));
                }
            }

            default:
                return false;
        }

        return true;
    }

    private static bool Hanging(Vg v, string id, float time, bool icon)
    {
        switch (id)
        {
            case "furn_chandelier":
            {
                for (var i = 0; i < 6; i++)
                    v.Ellipse(0, 2 + (i * 4), i % 2 == 0 ? 1.4f : 2.2f, 2.8f, 0, i % 2 == 0 ? L : Vg.Darken(Gold, 0.3f), 1.3f);
                foreach (var s in new[] { -1, 1 })
                {
                    foreach (var x in new[] { 28f, 15f })
                    {
                        v.Curve(s * 2, 24, s * x * 0.6f, 48, s * x, 34, L, 4);
                        v.Curve(s * 2, 24, s * x * 0.6f, 48, s * x, 34, Gold, 2.2f);
                    }

                    // Cadenas de cuentas de cristal.
                    for (var i = 0; i <= 8; i++)
                    {
                        var q = MogPainter.Quad(new Vector2(s * 3, 22), new Vector2(s * 12, 34), new Vector2(s * 28, 32), i / 8f);
                        v.Circle(q.X, q.Y + 1, 1.1f, Vg.Col(226, 244, 255, 230), Vg.Col(130, 170, 206), 0.5f);
                    }
                }

                MogPainter.Solid(v, new Vector2(0, 34), Soft(new(-4, 22), new(4, 22), new(3, 28), new(7, 36), new(4, 42), new(0, 45), new(-4, 42), new(-7, 36), new(-3, 28)), Gold, Vg.Darken(Gold, 0.24f), L, 1.4f, 0.86f, -0.3f, -0.3f);
                for (var i = -2; i <= 2; i++)
                {
                    var x = i * 14f;
                    var y = i == 0 ? 24 : 34f;
                    v.Ellipse(x, y, 5, 1.8f, Gold, L, 1.1f);
                    var f = Candle(v, x, y - 0.6f, 2, 8, time, i * 1.7f);
                    if (!icon)
                        ScenePainter.AddLight(v.P(f), 3.5f * v.Scale, Vg.Col(255, 210, 130));
                }

                foreach (var (x, y, r) in new[] { (-28f, 40f, 3.4f), (-14f, 42f, 3.4f), (14f, 42f, 3.4f), (28f, 40f, 3.4f), (0f, 51f, 5f) })
                {
                    var tw = 0.5f + (0.5f * MathF.Sin((time * 2) + x));
                    v.Line(x, y - r - 3, x, y - r, L, 0.8f);
                    v.Poly(new Vector2[] { new(x, y - r), new(x + (r * 0.7f), y), new(x, y + (r * 1.4f)), new(x - (r * 0.7f), y) }, Vg.Col(190, 230, 255), Vg.Col(86, 130, 180), 1);
                    v.Poly(new Vector2[] { new(x, y - r + 0.6f), new(x, y + (r * 1.2f)), new(x - (r * 0.6f), y) }, Vg.Col(240, 250, 255));
                    v.Star(x, y, r * 0.7f * tw, White, time * 0.3f);
                }

                break;
            }

            case "furn_garland":
            {
                float Hang(float x) => 11 + (MathF.Abs(MathF.Sin((x + 128) / 256 * 4 * MathF.PI)) * 9);
                for (var i = 0; i < 40; i++)
                {
                    var (a, b) = (-128 + (i * 6.4f), -121.6f + (i * 6.4f));
                    v.Line(a, Hang(a), b, Hang(b), L, 2.4f);
                    v.Line(a, Hang(a), b, Hang(b), Vg.Col(240, 224, 190), 1.1f);
                }

                foreach (var x in new[] { -128f, -64f, 0f, 64f, 128f })
                    MogPainter.Ribbon(v, x, 11, 0.62f, Vg.Col(240, 122, 138), L);
                for (var i = 0; i < 12; i++)
                {
                    var x = -112 + (i * 16f) + (i / 3 * 16f);
                    var y = Hang(x);
                    var sway = icon ? 0 : MathF.Sin((time * 1.8f) + (i * 0.7f)) * 0.12f;
                    var f = v.At(new Vector2(x, y), sway);
                    var col = Vg.Hsv(i * 0.13f % 1, 0.46f, 0.98f);
                    MogPainter.Solid(f, new Vector2(0, 5), new Vector2[] { new(-7, 0), new(7, 0), new(0, 16) }, col, Vg.Darken(col, 0.18f), L, 1.2f, 0.86f, -0.2f, -0.2f);
                    if (i % 3 == 0)
                        f.Heart(0, 5, 2.4f, White);
                    else if (i % 3 == 1)
                        f.Star(0, 5, 2.8f, White);
                    else
                    {
                        f.Circle(-2, 3.4f, 1.1f, White);
                        f.Circle(2, 3.4f, 1.1f, White);
                        f.Circle(0, 7.6f, 1.1f, White);
                    }
                }

                break;
            }

            case "furn_mobile":
            {
                var spin = time * 0.8f;
                v.Line(0, 0, 0, 17, L, 1.4f);
                Knob(v, 0, 17, 3);
                // Tres brazos que giran: los de detrás se dibujan antes.
                var items = new (float A, int K)[] { (spin, 0), (spin + (MathF.Tau / 4), 1), (spin + (MathF.Tau / 2), 2), (spin + (MathF.Tau * 0.75f), 3) };
                Array.Sort(items, (a, b) => MathF.Sin(a.A).CompareTo(MathF.Sin(b.A)));
                foreach (var (a, k) in items)
                {
                    var (sin, cos) = MathF.SinCos(a);
                    var (x, y) = (cos * 28, 21 + (sin * 3));
                    v.Curve(0, 17, x * 0.5f, 14, x, y, L, 3);
                    v.Curve(0, 17, x * 0.5f, 14, x, y, Oak, 1.5f);
                    var len = 12 + (k * 3.4f);
                    v.Line(x, y, x, y + len, Vg.Col(120, 100, 90), 0.9f);
                    var p = v.At(new Vector2(x, y + len + 5), MathF.Sin((time * 1.6f) + k) * 0.12f, 1 + (sin * 0.08f));
                    switch (k)
                    {
                        case 0:
                            p.Star(0, 1, 8, L);
                            p.Star(0, 1, 6.6f, Vg.Col(255, 222, 110));
                            p.Circle(-1.6f, 0.6f, 0.7f, L);
                            p.Circle(1.6f, 0.6f, 0.7f, L);
                            break;
                        case 1:
                            MogFace(p.At(new Vector2(0, 4)), 0.62f, Vg.Col(240, 92, 112), true);
                            break;
                        case 2:
                            p.Circle(0, 1, 6.6f, Vg.Col(250, 238, 196), L, 1.2f);
                            p.Circle(2.6f, -0.4f, 5.2f, Vg.Col(222, 206, 186));
                            p.Arc(2.6f, -0.4f, 5.2f, 5.2f, 1.6f, 4.8f, L, 1.1f);
                            break;
                        default:
                            Cloud(p, stackalloc Vector3[] { new(-5, 2, 4), new(0, 0, 5), new(5.4f, 2, 4) }, White, Vg.Col(216, 228, 250), L);
                            break;
                    }
                }

                break;
            }

            case "furn_paperlanterns":
            {
                for (var i = -2; i <= 2; i++)
                {
                    var x = i * 34f;
                    var len = 16 + (Math.Abs(i) * 6);
                    var p = v.At(new Vector2(x, 0), icon ? 0 : MathF.Sin((time * 1.3f) + i) * 0.07f);
                    var col = (Math.Abs(i) % 3) switch { 0 => Vg.Col(250, 120, 100), 1 => Vg.Col(255, 208, 110), _ => Vg.Col(150, 206, 190) };
                    p.Line(0, 0, 0, len, L, 1.3f);
                    p.Circle(0, len + 11, 18, Vg.WithAlpha(col, 0.14f));
                    p.Ellipse(0, len + 11, 11, 10.6f, Vg.Darken(col, 0.16f), L, 1.4f);
                    p.Ellipse(-0.5f, len + 10.4f, 9.6f, 9, col);
                    p.Ellipse(0, len + 12, 5.6f, 5.6f, Vg.Lighten(col, 0.5f));
                    foreach (var k in new[] { -0.62f, -0.22f, 0.22f, 0.62f })
                    {
                        var hw = 10.6f * MathF.Sqrt(1 - (k * k));
                        p.Curve(-hw, len + 11 + (k * 10), 0, len + 13 + (k * 10), hw, len + 11 + (k * 10), Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.7f), 0.9f);
                    }

                    if (i % 2 == 0)
                        MogPainter.Blossom(p, 0, len + 11, 3.6f, White, col, Vg.WithAlpha(L, 0.4f));
                    else
                        p.Star(0, len + 11, 3.8f, White);
                    Block(p, -5, len - 1.4f, 5, len + 2, 0.8f, Walnut, 1, false);
                    Block(p, -5, len + 20, 5, len + 23, 0.8f, Walnut, 1, false);
                    p.Line(0, len + 23, 0, len + 27, Gold, 1.3f);
                    foreach (var d in new[] { -1.4f, 0f, 1.4f })
                        p.Line(0, len + 27, d, len + 33, Vg.Col(236, 92, 104), 1.1f);
                    if (!icon)
                        ScenePainter.AddLight(p.P(0, len + 11), 4 * v.Scale, Vg.Lighten(col, 0.3f));
                }

                break;
            }

            case "furn_aurora":
            {
                // Velo de aurora: cintas onduladas que cambian de color, con estrellitas.
                for (var i = 0; i < 10; i++)
                {
                    var x = -44 + (i * 9.8f);
                    var len = 34 + (MathF.Sin((time * 0.7f) + i) * 6) + ((i % 3) * 4);
                    var col = Vg.Hsv((0.42f + (i * 0.045f) + (MathF.Sin(time * 0.3f) * 0.04f)) % 1, 0.46f, 1);
                    for (var k = 0; k < 6; k++)
                    {
                        float X(float q) => x + (MathF.Sin((time * 1.2f) + (i * 0.8f) + (q * 3)) * 4 * q);
                        var (a, b) = (k / 6f, (k + 1) / 6f);
                        v.Poly(new Vector2[] { new(X(a) - 4, 2 + (a * len)), new(X(a) + 5, 2 + (a * len)), new(X(b) + 5, 2 + (b * len)), new(X(b) - 4, 2 + (b * len)) }, Vg.WithAlpha(col, 0.72f * (1 - (a * 0.8f))));
                        v.Line(X(a), 2 + (a * len), X(b), 2 + (b * len), Vg.Col(255, 255, 255, (int)(110 * (1 - a))), 1.1f);
                    }

                    if (!icon && i % 2 == 0)
                        ScenePainter.AddLight(v.P(x, len * 0.6f), 3 * v.Scale, col);
                }

                for (var i = 0; i < 7; i++)
                {
                    var tw = 0.5f + (0.5f * MathF.Sin((time * 2.2f) + (i * 1.7f)));
                    v.Star(-40 + (i * 13.4f), 14 + (i * 11 % 30), 1 + (2.4f * tw), Vg.Col(255, 255, 236, (int)(255 * tw)), time * 0.3f);
                }

                Rod(v, 48, 1, Gold);
                foreach (var x in new[] { -30f, 0f, 30f })
                {
                    var st = v.At(new Vector2(x, 2));
                    st.Star(0, 0, 5.4f, L);
                    st.Star(0, 0, 4, Vg.Lighten(Gold, 0.4f));
                }

                break;
            }

            case "furn_adv_lantern":
            {
                var p = v.At(Vector2.Zero, icon ? 0 : MathF.Sin(time * 1.1f) * 0.06f);
                p.Line(0, 0, 0, 10, L, 1.6f);
                p.Circle(0, 32, 24, Vg.Col(226, 255, 150, 30));
                // Rama con hojas de la que cuelga.
                p.Arc(0, 12, 4, 4, MathF.PI, MathF.Tau, L, 2.4f);
                Round(p, -11, 21, 11, 46, 3, Vg.Col(255, 246, 190, 120), L, 1.4f);
                foreach (var x in new[] { -11f, 0f, 11f })
                {
                    p.Line(x, 21, x, 46, L, 3);
                    p.Line(x, 21, x, 46, Oak, 1.5f);
                }

                for (var i = 0; i < 5; i++)
                {
                    var t = (time * 1.7f) + (i * 1.9f);
                    var (fx, fy) = (MathF.Sin(t) * 7, 34 + (MathF.Cos(t * 1.3f) * 8));
                    var lit = 0.4f + (0.6f * MathF.Abs(MathF.Sin(t * 1.4f)));
                    p.Circle(fx, fy, 4, Vg.Col(226, 255, 130, (int)(90 * lit)));
                    p.Circle(fx, fy, 1.6f, Vg.Col(248, 255, 190, (int)(255 * lit)));
                }

                Glass(p, -10, 22, -1, 45, 0.3f);
                MogPainter.Solid(p, new Vector2(0, 17), Soft(new(-15, 22), new(-9, 16), new(0, 11), new(9, 16), new(15, 22), new(0, 21)), Walnut, Vg.Darken(Walnut, 0.22f), L, 1.4f, 0.88f, -0.2f, -0.3f);
                Block(p, -13, 45, 13, 50, 1.6f, Walnut, 1.3f);
                foreach (var s in new[] { -1, 1 })
                {
                    MogPainter.Leaf(p.At(new Vector2(0, 13), 0, 0.62f), new Vector2(s * 15, -5), 5.4f, Green, L);
                    p.Curve(s * 12, 23, s * 16, 32, s * 13, 42, Vg.Col(84, 142, 82), 1.3f);
                    foreach (var y in new[] { 29f, 36f })
                        MogPainter.Feather(p, new Vector2(s * 14, y), new Vector2(s * 18.4f, y + 3), 1.8f, Green, L, 0.8f);
                }

                p.Line(0, 50, 0, 54, L, 1.2f);
                Knob(p, 0, 55.6f, 2);
                if (!icon)
                    ScenePainter.AddLight(p.P(0, 33), 6 * v.Scale, Vg.Col(220, 255, 140));
                break;
            }

            default:
                return false;
        }

        return true;
    }

    /// <summary>Juguete encontrado en un mapa: un cristal, un peluche de estrella o un orbe, del color del mapa.</summary>
    private static void FoundToy(Vg v, Pet.FindInfo f, float time)
    {
        var col = Vg.Hsv(f.Hue, 0.55f, 0.97f);
        var glow = 0.5f + (0.5f * MathF.Sin(time * 2.5f));
        switch (f.Variant)
        {
            case 0:
            {
                v.Circle(0, 0, 16, Vg.WithAlpha(col, 0.14f + (0.12f * glow)));
                foreach (var (x, y, a, k) in new[] { (-6f, 7f, -0.42f, 0.62f), (6f, 7f, 0.42f, 0.62f), (0f, 3f, 0f, 1f) })
                {
                    var c = v.At(new Vector2(x, y), a, k);
                    c.Poly(new Vector2[] { new(0, -17), new(6, -9), new(6, 6), new(3, 10), new(-3, 10), new(-6, 6), new(-6, -9) }, col, L, 1.5f / k);
                    c.Poly(new Vector2[] { new(0, -16), new(-1.6f, -8), new(-1.6f, 9.4f), new(-3, 9.4f), new(-5.4f, 5.6f), new(-5.4f, -8.8f) }, Vg.Lighten(col, 0.4f));
                    c.Tri(0, -16, 5.4f, -8.8f, -1.6f, -8, Vg.Lighten(col, 0.65f));
                    c.Line(-3.6f, -7, -3.6f, 4, Vg.Col(255, 255, 255, 220), 1.2f);
                }

                v.Star(7, -10, 2.4f + (1.8f * glow), White, time * 0.4f);
                break;
            }

            case 1:
            {
                var s = v.At(new Vector2(0, 1), MathF.Sin(time) * 0.1f);
                var pts = new Vector2[10];
                for (var i = 0; i < 10; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 10) - 1.5708f);
                    pts[i] = new Vector2(cos, sin) * (i % 2 == 0 ? 16 : 9);
                }

                MogPainter.Solid(s, Vector2.Zero, Soft(pts), col, Vg.Darken(col, 0.18f), L, 1.5f, 0.88f, -0.4f, -0.5f);
                Stitch(s, new Vector2(-6, 7), new Vector2(6, 7), Vg.Darken(col, 0.36f), 2.4f);
                foreach (var d in new[] { -1, 1 })
                {
                    s.Ellipse(d * 3.8f, -1, 1.5f, 2.1f, L);
                    s.Circle((d * 3.8f) - 0.5f, -1.8f, 0.6f, White);
                    s.Ellipse(d * 6.4f, 2, 1.8f, 1.1f, Vg.Col(255, 150, 170, 200));
                }

                s.Arc(0, 1.6f, 1.8f, 1.6f, 0.2f, 2.9f, L, 1.2f);
                s.Curve(-3, -8.6f, -1.4f, -11.6f, 0, -12.6f, Vg.Lighten(col, 0.7f), 1.4f);
                break;
            }

            default:
            {
                foreach (var d in new[] { -1, 1 })
                    v.Curve(d * 4, 10, d * 12, 8, d * 8.6f, 2, Gold, 2.4f);
                Block(v, -9, 10, 9, 15, 2, Walnut, 1.3f);
                v.Circle(0, -1.6f, 14, Vg.WithAlpha(col, 0.16f + (0.1f * glow)));
                v.Circle(0, -1.6f, 11.4f, Vg.Darken(col, 0.24f), L, 1.5f);
                v.Circle(-0.5f, -2.2f, 10, col);
                for (var i = 0; i < 3; i++)
                {
                    var a = time + (i * 2.1f);
                    v.Curve(MathF.Cos(a) * 7, -2 + (MathF.Sin(a) * 6), 0, -2 + (MathF.Sin(a * 1.4f) * 6), MathF.Cos(a + 2) * 7, -2 + (MathF.Sin(a + 2) * 6), Vg.WithAlpha(Vg.Lighten(col, 0.6f), 0.7f), 1.8f);
                }

                v.Ellipse(-4.4f, -6.6f, 3.2f, 2.2f, Vg.Col(255, 255, 255, 210));
                v.Star(3, 0, 1.6f + (2 * glow), White, time * 0.4f);
                break;
            }
        }
    }

    /// <summary>Mueble encontrado en un mapa: un estandarte, un cuadro del lugar o una alfombra, del color del mapa.</summary>
    private static void FoundFurniture(Vg v, Pet.FindInfo f, float time)
    {
        var col = Vg.Hsv(f.Hue, 0.55f, 0.88f);
        var pale = Vg.Lighten(col, 0.5f);
        switch (f.Variant)
        {
            case 0:
            {
                var wave = MathF.Sin(time * 1.3f) * 1.6f;
                Pennant(v, 21, -84, -14, -10, col, Vg.Col(250, 226, 140), wave);
                var e = v.At(new Vector2(wave * 0.5f, -50));
                e.Circle(0, 0, 14, Vg.Darken(col, 0.16f), Vg.Col(250, 226, 140), 1.8f);
                e.Star(0, 0, 10.6f, L);
                e.Star(0, 0, 9, Vg.Col(255, 232, 140));
                e.Star(-0.4f, -0.4f, 5.4f, Vg.Col(255, 246, 206));
                for (var i = -1; i <= 1; i++)
                    v.Poly(new Vector2[] { new((i * 10) + wave, -31), new((i * 10) + 3 + wave, -27), new((i * 10) + wave, -23), new((i * 10) - 3 + wave, -27) }, pale, L, 0.8f);
                Rod(v, 26, -84.6f, Walnut);
                break;
            }

            case 1:
            {
                Frame(v, -37, -59, 37, 2, 6, Vg.Mix(Gold, col, 0.2f), Vg.Mix(White, col, 0.26f));
                v.Circle(15, -42, 9, Vg.Col(255, 240, 170, 110));
                v.Circle(15, -42, 5.6f, Vg.Col(255, 240, 170));
                Cloud(v.At(new Vector2(-14, -44)), stackalloc Vector3[] { new(-5, 0, 3), new(0, -2, 4), new(5, 0, 3) }, White, Vg.Mix(White, col, 0.12f), 0);
                v.Poly(new Vector2[] { new(-30.4f, -20), new(-14, -38), new(2, -18), new(-30.4f, -12) }, Vg.Mix(col, Vg.Col(120, 130, 180), 0.6f));
                v.Poly(new Vector2[] { new(-8, -14), new(12, -32), new(30.4f, -16), new(30.4f, -10) }, Vg.Mix(col, Vg.Col(150, 160, 200), 0.5f));
                v.Fan(new Vector2(-10, -8), Soft(new(-30.4f, -4.6f), new(-30.4f, -15), new(-12, -20), new(4, -12), new(16, -4.6f)), Vg.Darken(col, 0.14f));
                v.Fan(new Vector2(16, -7), Soft(new(30.4f, -4.6f), new(30.4f, -18), new(14, -14), new(-2, -4.6f)), Vg.Lighten(col, 0.14f));
                foreach (var (x, y) in new[] { (-22f, -17f), (-16f, -19f), (22f, -15f) })
                {
                    v.Line(x, y + 4, x, y, Walnut, 1.4f);
                    v.Tri(x - 3.6f, y + 1.6f, x + 3.6f, y + 1.6f, x, y - 6, Vg.Darken(col, 0.34f), L, 0.8f);
                }

                v.Curve(2, -4.6f, 9, -9, 3, -13, pale, 2.4f);
                v.Heart(24, -9, 2.4f, Vg.Col(240, 92, 112));
                foreach (var (x, y) in new[] { (-34f, -56f), (34f, -56f), (34f, -1f), (-34f, -1f) })
                    Knob(v, x, y, 2.6f);
                break;
            }

            default:
                Rug(v, 64, 15, col, pale);
                for (var i = 0; i < 12; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
                    v.Poly(new Vector2[] { new((c * 45) - 4, s * 9.4f), new(c * 45, (s * 9.4f) - 2), new((c * 45) + 4, s * 9.4f), new(c * 45, (s * 9.4f) + 2) }, pale);
                }

                v.Ellipse(0, 0, 31, 7.4f, Vg.Darken(col, 0.18f), pale, 1.4f);
                var st = v.At(Vector2.Zero);
                st.Stretch = new Vector2(1, 0.5f);
                st.Star(0, 0, 13, Vg.Col(255, 240, 170));
                st.Star(0, 0, 7, Vg.Col(255, 252, 226));
                break;
        }
    }
}
