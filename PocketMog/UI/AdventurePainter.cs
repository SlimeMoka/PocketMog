using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Los sitios de aventura (con capas que se desplazan al caminar y luz según la hora)
/// y las criaturas que se encuentra. Todo en unidades de escena: 330 de alto.
/// </summary>
public static partial class AdventurePainter
{
    public const float H = 330f;

    /// <summary>Altura del suelo en la escena de aventura.</summary>
    public const float Ground = 262f;

    /// <summary>Fondo del sitio. <paramref name="scroll"/>: lo que ha andado (las capas cercanas se mueven más).</summary>
    public static void Place(ImDrawListPtr dl, Vector2 min, Vector2 max, string place, float t, float scroll, float hour)
    {
        var def = AdventureCatalog.Place(place);
        ScenePainter.Trip(dl, min, max, place, def?.SceneId ?? place, def?.Underground ?? place == "cave", t, scroll, hour);
    }

    // ---------------- Criaturas ----------------

    /// <summary>Lo que hace cada rol al pelear, entre el moogle (<paramref name="from"/>) y la criatura (<paramref name="to"/>). <paramref name="k"/>: 0-1.</summary>
    public static void RoleEffect(Vg v, Role role, Vector2 from, Vector2 to, float k, float t)
    {
        switch (role)
        {
            case Role.Tank:
            {
                // Un muro de luz con forma de escudo y el golpe al llegar.
                var a = MathF.Sin(k * MathF.PI);
                var c = new Vector2(from.X + 27, from.Y - 28);
                Span<Vector2> wall = stackalloc Vector2[7] { new(-9, -22), new(3, -25), new(12, -18), new(13, 0), new(7, 15), new(-1, 22), new(-7, 10) };
                for (var i = 0; i < 7; i++)
                    wall[i] = c + (wall[i] * (0.8f + (0.25f * a)));
                v.Poly(wall, Vg.Col(120, 180, 255, (int)(90 * a)), Vg.Col(214, 236, 255, (int)(230 * a)), 1.8f);
                v.Line(c.X + 1, c.Y - 18, c.X + 2, c.Y + 14, Vg.Col(255, 255, 255, (int)(170 * a)), 1.4f);
                v.Line(c.X - 6, c.Y - 5, c.X + 11, c.Y - 5, Vg.Col(255, 255, 255, (int)(170 * a)), 1.4f);
                v.Arc(c.X, c.Y, 19 + (k * 12), 28 + (k * 12), -1.1f, 1.1f, Vg.Col(170, 212, 255, (int)(200 * (1 - k))), 2.4f);
                if (k > 0.45f)
                    Impact(v, new Vector2(to.X - 12, to.Y - 28), (k - 0.45f) / 0.55f, Vg.Col(255, 236, 140));
                break;
            }

            case Role.Healer:
            {
                // Motas y crucecitas que lo envuelven, y una esfera de luz que sale hacia la criatura.
                for (var i = 0; i < 8; i++)
                {
                    var up = (k + (i * 0.125f)) % 1;
                    var x = from.X + (MathF.Sin((i * 2.4f) + (up * 5)) * 20);
                    var y = from.Y - 4 - (up * 62);
                    var a = (int)(230 * MathF.Sin(up * MathF.PI));
                    var col = i % 2 == 0 ? Vg.Col(140, 255, 178, a) : Vg.Col(255, 252, 206, a);
                    if (i % 3 == 0)
                    {
                        v.Line(x - 3, y, x + 3, y, col, 2);
                        v.Line(x, y - 3, x, y + 3, col, 2);
                    }
                    else
                    {
                        v.Star(x, y, 3.2f, col, t + i);
                    }
                }

                if (k > 0.35f)
                {
                    var n = (k - 0.35f) / 0.65f;
                    var o = Vector2.Lerp(from + new Vector2(20, -36), to + new Vector2(-4, -28), n) - new Vector2(0, MathF.Sin(n * MathF.PI) * 10);
                    Comet(v, o, new Vector2(1, 0), Vg.Col(190, 255, 206), Vg.Col(255, 255, 236), 5.6f, t);
                    if (n > 0.86f)
                        Impact(v, to + new Vector2(-6, -28), (n - 0.86f) / 0.14f, Vg.Col(200, 255, 214));
                }

                break;
            }

            case Role.Melee:
                if (k > 0.3f)
                {
                    // Tajo en media luna, con su estela y chispas.
                    var n = (k - 0.3f) / 0.7f;
                    var c = new Vector2(to.X - 8, to.Y - 28);
                    var a0 = -2.5f + (n * 1.8f);
                    for (var i = 0; i < 4; i++)
                        v.Arc(c.X, c.Y, 24 - (i * 2.4f), 26 - (i * 2.4f), a0 + (i * 0.1f), a0 + 2 - (i * 0.22f), Vg.WithAlpha(i == 0 ? Vg.Col(255, 255, 255) : Vg.Mix(Vg.Col(255, 246, 200), Vg.Col(255, 170, 110), i / 3f), (1 - n) * (1 - (i * 0.18f))), 4.2f - (i * 0.6f));
                    Impact(v, c, n, Vg.Col(255, 226, 140));
                }

                break;
            case Role.Ranged:
            {
                // Flecha con punta, plumas y estela de aire.
                var p = Vector2.Lerp(from + new Vector2(18, -30), to + new Vector2(-10, -28), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 6);
                var line = MogPainter.Line;
                for (var i = 0; i < 3; i++)
                    v.Line(p.X - 24 - (i * 7), p.Y - 3 + (i * 3), p.X - 15 - (i * 3), p.Y - 3 + (i * 3), Vg.Col(255, 255, 255, 150 - (i * 40)), 1.2f);
                v.Line(p.X - 15, p.Y, p.X + 1, p.Y, line, 3.2f);
                v.Line(p.X - 15, p.Y, p.X + 1, p.Y, Vg.Col(206, 158, 104), 1.6f);
                v.Tri(p.X, p.Y - 4, p.X + 8.4f, p.Y, p.X, p.Y + 4, Vg.Col(214, 224, 240), line, 1.1f);
                foreach (var s in new[] { -1, 1 })
                    v.Poly(new Vector2[] { new(p.X - 10, p.Y), new(p.X - 13, p.Y + (s * 4)), new(p.X - 18, p.Y + (s * 4)), new(p.X - 15, p.Y) }, Vg.Col(236, 98, 92), line, 0.9f);
                if (k > 0.85f)
                    Impact(v, to + new Vector2(-6, -28), (k - 0.85f) / 0.15f, Vg.Col(255, 240, 170));
                break;
            }

            default:
            {
                // Bola mágica con cola y runas girando.
                var q = Vector2.Lerp(from + new Vector2(20, -38), to + new Vector2(-6, -28), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 8);
                Comet(v, q, new Vector2(1, 0), Vg.Col(176, 112, 255), Vg.Col(244, 220, 255), 7, t);
                for (var i = 0; i < 3; i++)
                {
                    var a = (t * 7) + (i * MathF.Tau / 3);
                    v.Star(q.X + (MathF.Cos(a) * 11), q.Y + (MathF.Sin(a) * 6), 2.6f, Vg.Col(255, 226, 150), -a);
                }

                if (k > 0.86f)
                    Impact(v, to + new Vector2(-6, -28), (k - 0.86f) / 0.14f, Vg.Col(214, 160, 255));
                break;
            }
        }
    }

    /// <summary>Destello de un golpe: anillo que crece y rayos. <paramref name="k"/> de 0 (acaba de dar) a 1.</summary>
    private static void Impact(Vg v, Vector2 at, float k, uint col)
    {
        var a = 1 - Math.Clamp(k, 0, 1);
        v.Circle(at.X, at.Y, 5 + (k * 13), 0, Vg.WithAlpha(col, a * 0.8f), 1 + (a * 1.6f));
        for (var i = 0; i < 7; i++)
        {
            var (sin, cos) = MathF.SinCos((i * MathF.Tau / 7) + 0.4f);
            var r = 6 + (k * 14);
            v.Line(at.X + (cos * r), at.Y + (sin * r), at.X + (cos * (r + 6)), at.Y + (sin * (r + 6)), Vg.WithAlpha(Vg.Lighten(col, 0.4f), a), 2);
        }

        v.Star(at.X, at.Y, 7 * a, Vg.WithAlpha(Vg.Col(255, 255, 245), a), k * 2);
    }

    /// <summary>Bola de luz con cola; <paramref name="dir"/> es hacia dónde va.</summary>
    private static void Comet(Vg v, Vector2 at, Vector2 dir, uint col, uint core, float r, float t)
    {
        for (var i = 5; i >= 1; i--)
        {
            var p = at - (dir * i * r * 0.62f) + new Vector2(0, MathF.Sin((t * 14) + i) * i * 0.4f);
            v.Circle(p.X, p.Y, r * (1 - (i * 0.14f)), Vg.WithAlpha(col, 0.42f - (i * 0.06f)));
        }

        v.Circle(at.X, at.Y, r * 1.7f, Vg.WithAlpha(col, 0.28f));
        v.Circle(at.X, at.Y, r, col, Vg.Darken(col, 0.4f), 1.1f);
        v.Circle(at.X - (r * 0.15f), at.Y - (r * 0.2f), r * 0.62f, core);
    }

    /// <summary>Cofre de madera con herrajes dorados; <paramref name="open"/> de 0 (cerrado) a 1. Origen, el suelo en su centro.</summary>
    public static void Chest(Vg v, float open)
    {
        var line = MogPainter.Line;
        var wood = Vg.Col(186, 122, 72);
        var gold = Vg.Col(250, 206, 96);
        v.Ellipse(0, 0, 21, 4, Vg.Col(20, 16, 20, 70));

        // Tapa abombada: al abrir se echa hacia atrás y deja ver el oro de dentro.
        var up = open * 9;
        if (open > 0.05f)
        {
            v.Poly(new Vector2[] { new(-16, -17), new(-14.4f, -19 - (up * 0.7f)), new(14.4f, -19 - (up * 0.7f)), new(16, -17) }, Vg.Col(66, 40, 34), line, 1.3f);
            v.Ellipse(0, -18, 13, 3.6f * open, Vg.Col(255, 214, 96));
            for (var i = 0; i < 6; i++)
                v.Ellipse(-10 + (i * 4), -18.4f - ((i * 5 % 3) * open), 2.6f, 1.7f, Vg.Col(255, 230, 130), Vg.Col(196, 132, 44), 0.8f);
        }

        var lid = 9.4f - (open * 3.4f);
        MogPainter.Solid(v, new Vector2(0, -20 - up), new Vector2[] { new(-17, -16.4f - up), new(-17, -21 - up), new(-14, -17 - up - lid), new(-6, -19 - up - lid), new(6, -19 - up - lid), new(14, -17 - up - lid), new(17, -21 - up), new(17, -16.4f - up) }, Vg.Lighten(wood, 0.08f), Vg.Darken(wood, 0.14f), line, 1.5f, 0.92f, -0.4f, -0.6f);
        foreach (var x in new[] { -11.6f, 11.6f })
        {
            v.Poly(new Vector2[] { new(x - 2, -16.4f - up), new(x - 2, -17.4f - up - lid), new(x + 2, -17.4f - up - lid), new(x + 2, -16.4f - up) }, gold, line, 1);
            v.Circle(x, -20.4f - up, 0.8f, Vg.Col(255, 246, 206));
        }

        v.Line(-9, -21 - up, 9, -21 - up, Vg.Darken(wood, 0.26f), 0.9f);

        // Caja de tablas.
        MogPainter.Solid(v, new Vector2(0, -8), new Vector2[] { new(-16.4f, -16), new(16.4f, -16), new(15.6f, 0), new(-15.6f, 0) }, wood, Vg.Darken(wood, 0.2f), line, 1.5f, 0.94f, -0.3f, -0.5f);
        v.Line(-15, -10.6f, 15, -10.6f, Vg.Darken(wood, 0.34f), 0.9f);
        v.Line(-15, -5.4f, 15, -5.4f, Vg.Darken(wood, 0.34f), 0.9f);
        v.Line(-7, -13.4f, -2, -13.4f, Vg.Lighten(wood, 0.3f), 0.8f);
        v.Line(3, -8, 8, -8, Vg.Lighten(wood, 0.24f), 0.8f);
        foreach (var x in new[] { -11.4f, 11.4f })
        {
            v.Rect(x - 2, -16, x + 2, 0, gold, line, 1);
            v.Circle(x, -12.6f, 0.8f, Vg.Col(255, 246, 206));
            v.Circle(x, -3.2f, 0.8f, Vg.Col(255, 246, 206));
        }

        v.Rect(-16.8f, -17.2f, 16.8f, -14.6f, gold, line, 1);
        v.Rect(-3.8f, -17.6f, 3.8f, -8.6f, Vg.Lighten(gold, 0.2f), line, 1.2f);
        v.Circle(0, -14, 1.4f, line);
        v.Line(0, -14, 0, -10.8f, line, 1.5f);
    }

    /// <summary>Hoguera de troncos con piedras alrededor, llamas vivas y ascuas. Origen, el suelo en su centro.</summary>
    public static void Campfire(Vg v, float t)
    {
        var line = MogPainter.Line;
        var f = 0.92f + (0.08f * MathF.Sin(t * 9)) + (0.04f * MathF.Sin(t * 23));
        v.Circle(0, -12, 34 * f, Vg.Col(255, 176, 84, 34));
        v.Circle(0, -12, 24 * f, Vg.Col(255, 186, 94, 48));
        v.Ellipse(0, 1, 20, 4.4f, Vg.Col(40, 28, 26, 110));
        foreach (var s in new[] { -1, 1 })
        {
            v.Line(s * -12, -8, s * 11, 0, line, 7.4f);
            v.Line(s * -12, -8, s * 11, 0, Vg.Col(150, 98, 64), 5);
            v.Line(s * -10, -8.6f, s * 9, -1.8f, Vg.Col(190, 134, 90), 1.2f);
            v.Ellipse(s * 11.4f, 0, 2.6f, 3, Vg.Col(232, 190, 138), line, 1.1f);
            v.Circle(s * 11.4f, 0, 1.1f, Vg.Col(190, 134, 90));
        }

        // Llamas en tres capas que bailan cada una a su aire.
        void Flame(float x, float w, float h, float seed, uint col)
        {
            var tip = new Vector2(x + (MathF.Sin((t * 6) + seed) * w * 0.34f), -3 - h);
            Span<Vector2> b = stackalloc Vector2[7] { new(x - (w * 0.6f), -2), new(x - w, -5 - (h * 0.18f)), new(x - (w * 0.62f), -5 - (h * 0.52f)), tip, new(x + (w * 0.66f), -5 - (h * 0.46f)), new(x + w, -5 - (h * 0.16f)), new(x + (w * 0.6f), -2) };
            v.Fan(new Vector2(x, -5 - (h * 0.25f)), b, col);
        }

        Flame(-5, 5, 15 * f, 1, Vg.Col(240, 92, 58));
        Flame(5.4f, 5, 17 * f, 3.4f, Vg.Col(240, 92, 58));
        Flame(0, 8, 27 * f, 0, Vg.Col(246, 116, 58));
        Flame(0, 5.6f, 20 * f, 0.8f, Vg.Col(255, 178, 76));
        Flame(0.4f, 3.2f, 12 * f, 2, Vg.Col(255, 240, 168));
        for (var i = 0; i < 6; i++)
        {
            var x = -16 + (i * 6.4f);
            var stone = i % 2 == 0 ? Vg.Col(150, 148, 158) : Vg.Col(172, 168, 174);
            v.Ellipse(x, 1.4f + (MathF.Abs(x) * -0.05f), 3.8f, 2.8f, stone, line, 1);
            v.Ellipse(x - 0.8f, 0.4f + (MathF.Abs(x) * -0.05f), 1.6f, 0.8f, Vg.Lighten(stone, 0.4f));
        }

        for (var i = 0; i < 5; i++)
        {
            var up = ((t * 0.5f) + (i * 0.2f)) % 1;
            v.Circle(MathF.Sin((i * 2.7f) + (up * 4)) * 8, -14 - (up * 34), 1.2f * (1 - up), Vg.Col(255, 206, 110, (int)(255 * (1 - up))));
        }
    }
}
