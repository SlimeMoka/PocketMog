using System;
using System.Numerics;
using PocketMog.UI.Games;

namespace PocketMog.UI;

/// <summary>La torre vista desde fuera, con una franja por cada tramo: las que ya ha superado tienen las ventanas encendidas.</summary>
internal static partial class TowerScenes
{
    /// <summary>Color de cada tramo, de abajo arriba.</summary>
    public static readonly uint[] Bands =
    {
        C(134, 170, 118), C(166, 108, 92), C(204, 152, 88), C(120, 190, 158), C(92, 138, 186), C(194, 96, 74), C(166, 212, 240), C(140, 94, 160), C(244, 226, 214), C(104, 90, 176),
    };

    /// <summary>Tejadillo de tejas, recortado como un lazo.</summary>
    private static void Eave(Vg v, float x, float y, float half, uint col, uint line)
    {
        v.Fan(new Vector2(x, y), new Vector2[] { new(x - half + 6, y - 7), new(x + half - 6, y - 7), new(x + half + 6, y + 3), new(x - half - 6, y + 3) }, col, line, 1.4f);
        var n = Math.Max(4, (int)(half / 5));
        for (var i = 0; i < n; i++)
        {
            var a = x - half - 5 + ((i + 0.5f) * ((half * 2) + 10) / n);
            v.Circle(a, y + 3, ((half * 2) + 10) / n * 0.52f, i % 2 == 0 ? Vg.Lighten(col, 0.12f) : Vg.Darken(col, 0.1f), line, 1);
        }

        v.Rect(x - half - 4, y - 2, x + half + 4, y + 3, col);
        v.Line(x - half + 4, y - 5.4f, x + half - 4, y - 5.4f, Vg.WithAlpha(Vg.Lighten(col, 0.6f), 0.7f), 1.3f);
    }

    /// <param name="cleared">Tramos superados (0 a 10).</param>
    /// <param name="hour">Hora de Eorzea, para el cielo.</param>
    public static void Outside(Vg v, float w, float t, int cleared, float hour)
    {
        var (day, _) = ScenePainter.LightAt(hour);
        var night = 1 - day;
        var line = C(58, 42, 58);
        GameArt.Grad(v, -Out, -Out, w + Out, 236, Vg.Mix(C(98, 168, 236), C(24, 26, 66), night), Vg.Mix(C(222, 240, 246), C(96, 84, 142), night));
        for (var i = 0; i < 40 && night > 0.1f; i++)
            v.Circle(Rnd(i, 1) * w, Rnd(i, 2) * 170, 0.9f + Rnd(i, 3), C(255, 255, 255, (int)(220 * night * (0.5f + (0.5f * MathF.Sin((t * 1.6f) + i))))));
        var sun = new Vector2(w * 0.2f, 60);
        Glow(v, sun.X, sun.Y, 90, Vg.Mix(C(255, 246, 196), C(206, 214, 255), night), 1.8f);
        v.Circle(sun.X, sun.Y, 19, Vg.Mix(C(255, 240, 170), C(250, 246, 226), night));
        if (night > 0.5f)
        {
            v.Circle(sun.X - 5, sun.Y - 4, 3.4f, C(224, 218, 200));
            v.Circle(sun.X + 6, sun.Y + 5, 2.4f, C(224, 218, 200));
        }

        var cloud = Vg.Mix(C(255, 255, 255), C(130, 126, 178), night);
        for (var i = 0; i < 5; i++)
            GameArt.Cloud(v, (((i * w * 0.24f) + (t * (3 + i))) % (w + 160)) - 80, 40 + (i * 37 % 110), 0.8f + (i % 3 * 0.2f), cloud, Vg.Darken(cloud, 0.12f), 0);

        // Colinas y bosque.
        var far = Vg.Mix(C(150, 196, 170), C(64, 72, 112), night);
        GameArt.Ground(v, w, x => 196 - (MathF.Sin((x * 0.013f) + 1) * 20), H + Out, far);
        for (var i = 0; i < (int)(w / 17) + 2; i++)
        {
            var x = i * 17f;
            var y = 214 - (MathF.Sin((x * 0.017f) + 2.4f) * 10);
            var h = 22 + (Rnd(i, 8) * 16);
            var c = Vg.Mix(i % 2 == 0 ? C(96, 158, 122) : C(114, 174, 128), C(44, 56, 92), night);
            v.Tri(x - 10, y, x + 10, y, x, y - h, c);
            v.Tri(x - 8, y - (h * 0.4f), x + 8, y - (h * 0.4f), x, y - (h * 1.2f), Vg.Lighten(c, 0.07f));
        }

        var grass = Vg.Mix(C(142, 200, 112), C(62, 92, 104), night);
        GameArt.Ground(v, w, x => 232 - (MathF.Exp(-MathF.Pow((x - (w * 0.64f)) / 130, 2)) * 16), H + Out, grass, Vg.Darken(grass, 0.35f), 1.8f);
        GameArt.Grad(v, -Out, 270, w + Out, H + Out, Vg.WithAlpha(Vg.Darken(grass, 0.3f), 0), Vg.WithAlpha(Vg.Darken(grass, 0.3f), 0.8f));

        // Camino.
        var cx = w * 0.64f;
        var path = Vg.Mix(C(226, 204, 164), C(118, 106, 128), night);
        v.Fan(new Vector2(cx - 60, 270), new Vector2[] { new(cx - 15, 226), new(cx + 15, 226), new(cx + 6, 250), new(cx - 50, 280), new(cx - 120, 330 + Out), new(cx - 260, 330 + Out), new(cx - 130, 286), new(cx - 40, 254) }, path, Vg.Darken(path, 0.3f), 1.5f);
        for (var i = 0; i < 9; i++)
        {
            var k = i / 8f;
            v.Ellipse(cx - 8 - (k * k * 170) + ((Rnd(i, 4) - 0.5f) * 18), 236 + (k * 84), 5 + (k * 9), 2 + (k * 3), Vg.Darken(path, 0.12f));
        }

        // La torre: diez franjas, algo torcidas, cada una con su color y su ventana.
        var lean = 0f;
        const float bh = 17.2f;
        for (var i = 0; i < 10; i++)
        {
            var y = 226 - (i * bh);
            var half = 43 - (i * 2.5f);
            var x = cx + lean;
            lean += MathF.Sin(i * 1.4f) * 1.6f;
            var col = Vg.Mix(Bands[i], C(46, 40, 86), night * 0.42f);
            GameArt.Side(v, x - half, y - bh, x, y, Vg.Lighten(col, 0.1f), col);
            GameArt.Side(v, x, y - bh, x + half, y, col, Vg.Darken(col, 0.3f));
            for (var r = 0; r < 2; r++)
            {
                for (var j = 0; j < 5; j++)
                {
                    if (Rnd(j + (r * 5), i + 20) < 0.45f)
                        Craft.Round(v, x - half + 4 + (j * half * 0.4f), y - 6 - (r * 6), x - half + 12 + (j * half * 0.4f), y - 2 - (r * 6), 1.2f, Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.55f));
                }
            }

            v.Line(x - half, y, x - half, y - bh, line, 1.8f);
            v.Line(x + half, y, x + half, y - bh, line, 1.8f);

            // Ventanas: encendidas si el tramo está superado.
            var lit = i < cleared;
            for (var s = -1; s <= 1; s += 2)
            {
                var wx = x + (s * half * 0.44f);
                if (i == 0)
                    continue;
                if (lit)
                    Glow(v, wx, y - 7, 18, C(255, 216, 120), 1.6f);
                Arch(v, wx, y - 1.4f, 5, 10.6f, lit ? C(255, 226, 130) : Vg.Mix(C(70, 66, 96), C(30, 28, 56), night), line, 1.4f);
                v.Line(wx, y - 1.4f, wx, y - 11, line, 1);
            }

            Eave(v, x, y - bh + 3, half, Vg.Darken(i % 2 == 0 ? C(178, 78, 96) : C(96, 84, 158), night * 0.3f), line);

            // Detalle propio de cada tramo.
            switch (i)
            {
                case 0 or 3:
                    Vine(v, x + half - 4, y - bh + 6, 20, C(98, 164, 92), t, i);
                    Vine(v, x - half + 3, y - bh + 6, 17, C(98, 164, 92), t, i + 2);
                    break;
                case 2:
                    v.Circle(x, y - 7.4f, 6.8f, C(255, 246, 222), line, 1.4f);
                    v.Line(x, y - 7.4f, x + (MathF.Sin(t * 0.4f) * 4.6f), y - 7.4f - (MathF.Cos(t * 0.4f) * 4.6f), line, 1.4f);
                    break;
                case 4:
                    for (var j = 0; j < 3; j++)
                        v.Line(x + half + 1 + (j * 1.6f), y - 14, x + half + 3 + (j * 1.6f), y + 24 + (MathF.Sin((t * 6) + j) * 5), C(160, 220, 246, 190), 1.6f);
                    break;
                case 5:
                    for (var j = 0; j < 3; j++)
                    {
                        var k = ((t * 0.3f) + (j / 3f)) % 1;
                        v.Circle(x - half - 6 - (k * 16), y - 12 - (k * 22), 3 + (k * 7), C(120, 110, 126, (int)(150 * (1 - k))));
                    }

                    break;
                case 6:
                    for (var j = 0; j < 7; j++)
                        v.Tri(x - half + (j * half / 3.4f), y - bh + 7, x - half + 5 + (j * half / 3.4f), y - bh + 7, x - half + 2.5f + (j * half / 3.4f), y - bh + 13 + (j % 3 * 2), C(232, 248, 255), line, 0.8f);
                    break;
                case 8:
                    v.Circle(x - half - 3, y - 3, 7, cloud);
                    v.Circle(x - half + 6, y - 1, 6, cloud);
                    v.Circle(x + half + 2, y - 5, 8, cloud);
                    break;
            }
        }

        // Tejado con el pompón y banderines.
        var top = 226 - (10 * bh);
        var tx = cx + lean;
        v.Fan(new Vector2(tx, top - 8), new Vector2[] { new(tx - 27, top + 3), new(tx - 12, top - 12), new(tx, top - 26), new(tx + 12, top - 12), new(tx + 27, top + 3) }, Vg.Mix(C(196, 74, 98), C(110, 48, 96), night), line, 1.9f);
        v.Line(tx - 18, top - 2, tx - 3, top - 20, C(255, 190, 190, 150), 2);
        var sway = MathF.Sin(t * 1.5f) * 3;
        v.Curve(tx, top - 25, tx + 1, top - 29, tx + sway, top - 32, line, 2.6f);
        if (cleared >= 10)
            Glow(v, tx + sway, top - 36, 34, C(255, 220, 140), 2);
        v.Circle(tx + sway, top - 36, 7.6f, C(246, 96, 116), line, 1.7f);
        v.Circle(tx + sway - 2.4f, top - 38.6f, 2.2f, C(255, 220, 220));

        // Puerta con escalones y antorchas.
        StoneArch(v, cx, 228, 11, 24, 5, Vg.Mix(C(196, 190, 176), C(90, 84, 122), night), line);
        Arch(v, cx, 228, 11, 24, C(122, 76, 58), line, 1.6f);
        v.Line(cx, 228, cx, 204, line, 1.4f);
        v.Circle(cx - 3, 217, 1.6f, C(250, 206, 96));
        v.Circle(cx + 3, 217, 1.6f, C(250, 206, 96));
        for (var i = 0; i < 3; i++)
            Craft.Block(v, cx - 17 - (i * 5), 228 + (i * 5), cx + 17 + (i * 5), 233 + (i * 5), 2, Vg.Mix(C(206, 200, 188), C(100, 94, 130), night), 1.3f);
        foreach (var s in new[] { -1, 1 })
        {
            Torch(v.At(new Vector2(cx + (s * 27), 220), 0, 0.7f), 0, 0, t, s + 2);
            for (var i = 0; i < 4; i++)
                GameArt.Flower(v, cx + (s * (52 + (i * 11))), 236 + (i % 2 * 6), 11, i % 2 == 0 ? C(255, 188, 210) : C(255, 236, 150), t);
        }

        for (var i = 0; i < 12; i++)
            GameArt.Tuft(v, Rnd(i, 14) * w, 262 + (Rnd(i, 15) * 60), 9, Vg.Darken(grass, 0.16f), t);

        // Letrero de madera.
        var sign = v.At(new Vector2(w * 0.4f, 262), 0.03f);
        sign.Line(0, 0, 0, -38, line, 5.4f);
        sign.Line(0, 0, 0, -38, C(146, 98, 68), 3);
        Craft.Wood(sign, -21, -44, 21, -22, C(196, 142, 92), 2, false, 1.6f);
        sign.Star(-10, -33, 5, C(250, 206, 96));
        sign.Line(-2, -33, 9, -33, line, 2);
        sign.Poly(new Vector2[] { new(8, -38), new(16, -33), new(8, -28) }, line);
        Motes(v, w, t, 12, night > 0.5f ? C(255, 240, 150, 230) : C(255, 255, 255, 200), 150, 310, 6);
    }
}
