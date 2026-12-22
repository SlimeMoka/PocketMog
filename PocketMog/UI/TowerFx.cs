using System;
using System.Numerics;
using PocketMog.Pet;
using PocketMog.UI.Games;

namespace PocketMog.UI;

/// <summary>Los efectos de cada habilidad en la escena de la torre. <c>k</c> va de 0 a 1; a partir de 0,8 está llegando al blanco.</summary>
internal static class TowerFx
{
    private static uint C(int r, int g, int b, int a = 255) => Vg.Col(r, g, b, a);

    private static readonly uint White = C(255, 255, 255);

    private static float Step(float k, float a, float b) => Math.Clamp((k - a) / (b - a), 0, 1);

    private static float Bell(float k) => MathF.Sin(Math.Clamp(k, 0, 1) * MathF.PI);

    /// <summary>Lo que se acerca para dar el golpe (si no, lo lanza desde su sitio).</summary>
    public static bool Close(SkillArt a) => a is SkillArt.Slash or SkillArt.Flurry or SkillArt.Smash or SkillArt.Bash or SkillArt.Fists or SkillArt.Shadow or SkillArt.Coin or SkillArt.Drill;

    /// <summary><paramref name="to"/>: el centro de cada blanco (vacío si es para sí mismo). Los pies de quien lo hace están en <paramref name="from"/>.</summary>
    public static void Cast(Vg v, SkillArt art, uint col, Vector2 from, ReadOnlySpan<Vector2> to, float k, float t, bool limit)
    {
        var me = from - new Vector2(0, 46);
        if (to.Length == 0)
        {
            Aura(v, art, col, from, k, t);
            return;
        }

        var mid = Vector2.Zero;
        foreach (var p in to)
            mid += p / to.Length;
        var big = limit ? 1.6f : 1;
        var dir = mid.X >= me.X ? 1 : -1;
        switch (art)
        {
            case SkillArt.Slash:
            case SkillArt.Clover:
            case SkillArt.Coin:
                foreach (var p in to)
                {
                    var n = Step(k, 0.5f, 1);
                    if (n > 0)
                        AbilityPainter.Cut(v.At(p, -0.3f), Vg.WithAlpha(Vg.Lighten(col, 0.3f), 1.2f - n), 34 * big, n);
                    if (art == SkillArt.Clover && k < 0.6f)
                        AbilityPainter.Clover(v.At(me - new Vector2(0, 54 + (Bell(k / 0.6f) * 12)), k * 5, 0.9f), t);
                    if (art == SkillArt.Coin && n > 0)
                    {
                        for (var i = 0; i < 3; i++)
                            AbilityPainter.Coin(v.At(Vector2.Lerp(p, me, Math.Clamp((n * 1.3f) - (i * 0.14f), 0, 1)) - new Vector2(0, Bell(n) * (30 + (i * 9))), 0, 0.5f), t + i);
                    }
                }

                break;

            case SkillArt.Flurry:
                foreach (var p in to)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var n = Step(k, 0.3f + (i * 0.14f), 0.62f + (i * 0.14f));
                        if (n is > 0 and < 1)
                            AbilityPainter.Cut(v.At(p + new Vector2((i % 2 * 12) - 6, (i * 7) - 12), (i * 1.5f) - 0.6f), Vg.WithAlpha(i % 2 == 0 ? Vg.Lighten(col, 0.4f) : col, 1.2f - n), (24 + (i * 3)) * big, n);
                    }
                }

                break;

            case SkillArt.Smash:
                foreach (var p in to)
                {
                    var n = Step(k, 0.2f, 0.85f);
                    var a = n < 0.6f ? -0.9f - (n * 0.6f) : -1.3f + ((n - 0.6f) / 0.4f * 2.6f);
                    var h = v.At(p + new Vector2(-dir * 40, 22), a * dir, 1.5f * big);
                    h.Line(0, 0, 0, -36, MogPainter.Line, 7);
                    h.Line(0, 0, 0, -36, C(166, 108, 78), 4.4f);
                    Craft.Block(h, -14, -50, 14, -32, 4, limit ? C(250, 206, 96) : C(152, 158, 186), 1.8f);
                    h.Line(-10, -46, 10, -46, White, 2);
                    if (k > 0.85f)
                        Quake(v, p + new Vector2(0, 34), Step(k, 0.85f, 1), col, big);
                }

                break;

            case SkillArt.Bash:
                foreach (var p in to)
                {
                    var n = Step(k, 0.3f, 1);
                    AbilityPainter.Shield(v.At(Vector2.Lerp(me + new Vector2(dir * 26, 0), p, n * n), dir * 0.15f, 1.3f), C(108, 164, 240));
                    Streaks(v, Vector2.Lerp(me, p, n * n), dir, 1 - n);
                }

                break;

            case SkillArt.Fists:
                foreach (var p in to)
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var n = Step(k, 0.2f + (i * 0.13f), 0.48f + (i * 0.13f));
                        if (n is <= 0 or >= 1)
                            continue;
                        var q = p + new Vector2((-dir * 54 * (1 - n)) - (dir * 6), ((i % 3) - 1) * 18);
                        Streaks(v, q, dir, 0.8f);
                        AbilityPainter.Fist(v.At(q, dir * 1.3f, 0.9f * big), i % 2 == 0 ? C(236, 120, 92) : C(250, 170, 90));
                    }
                }

                break;

            case SkillArt.Arrow:
                foreach (var p in to)
                {
                    var n = Step(k, 0.35f, 1);
                    if (n <= 0)
                        continue;
                    var a = me + new Vector2(dir * 24, 0);
                    var q = Vector2.Lerp(a, p, n) - new Vector2(0, Bell(n) * 16);
                    Streaks(v, q, dir, 0.9f);
                    AbilityPainter.Arrow(v.At(q, MathF.Atan2(p.Y - a.Y - (MathF.Cos(n * MathF.PI) * 34), p.X - a.X), 1.15f), col);
                }

                break;

            case SkillArt.Volley:
                if (k < 0.45f)
                {
                    for (var i = 0; i < 4; i++)
                        AbilityPainter.Arrow(v.At(me + new Vector2(dir * (10 + (i * 9)), -(k * 700) + (i * 12)), -1.4f * dir + (dir < 0 ? MathF.PI : 0), 0.9f), col);
                }

                foreach (var p in to)
                {
                    for (var i = 0; i < (limit ? 9 : 5); i++)
                    {
                        var n = Step(k, 0.42f + (i % 5 * 0.07f), 0.7f + (i % 5 * 0.07f));
                        if (n is > 0 and < 1)
                            AbilityPainter.Arrow(v.At(p + new Vector2(((i % 5) - 2) * 15 - (dir * 60 * (1 - n)), 30 - (220 * (1 - n))), dir > 0 ? 1.3f : 1.84f, 0.95f), i % 2 == 0 ? col : Vg.Lighten(col, 0.3f));
                    }
                }

                break;

            case SkillArt.Bullet:
                foreach (var p in to)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var n = Step(k, 0.25f + (i * 0.14f), 0.55f + (i * 0.14f));
                        if (n is <= 0 or >= 1)
                            continue;
                        var a = me + new Vector2(dir * 30, 4);
                        var g = v.At(Vector2.Lerp(a, p + new Vector2(0, ((i % 3) - 1) * 12), n), dir > 0 ? 0 : MathF.PI, 0.95f);
                        AbilityPainter.Bullet(g, C(255, 220, 110));
                        if (n < 0.3f)
                            v.Star(a.X, a.Y, 13 * (1 - n), C(255, 236, 150), i);
                    }
                }

                break;

            case SkillArt.Drill:
                foreach (var p in to)
                {
                    var n = Step(k, 0.15f, 0.55f);
                    var q = Vector2.Lerp(me + new Vector2(dir * 24, 0), p - new Vector2(dir * 26, 0), n);
                    if (k > 0.55f)
                    {
                        q += new Vector2(MathF.Sin(t * 70) * 2, MathF.Cos(t * 60) * 2);
                        for (var i = 0; i < 6; i++)
                            v.Line(p.X, p.Y, p.X - (dir * (14 + (Hash(i, t) * 22))), p.Y + ((Hash(i + 9, t) - 0.5f) * 56), C(255, 220, 120), 2);
                    }

                    AbilityPainter.Drill(v.At(q, dir > 0 ? 0 : MathF.PI, 1.8f), t * 3);
                }

                break;

            case SkillArt.Fire:
                foreach (var p in to)
                {
                    var n = Step(k, 0.25f, 0.8f);
                    if (n < 1)
                    {
                        var q = Vector2.Lerp(me + new Vector2(dir * 26, -6), p, n) - new Vector2(0, Bell(n) * 22);
                        TowerScenes.Glow(v, q.X, q.Y, 34, C(255, 170, 80), 2);
                        for (var i = 4; i >= 0; i--)
                            v.Circle(q.X - (dir * i * 7), q.Y + (MathF.Sin((t * 18) + i) * 2), (12 - (i * 2)) * big, Vg.WithAlpha(i > 2 ? C(240, 90, 50) : i > 0 ? C(252, 150, 60) : C(255, 236, 150), 1 - (i * 0.16f)));
                    }
                    else
                    {
                        Pillar(v, p + new Vector2(0, 34), Step(k, 0.8f, 1), t, big);
                    }
                }

                break;

            case SkillArt.Flare:
            {
                var c = mid - new Vector2(0, 34);
                var n = Step(k, 0, 0.72f);
                if (n < 1)
                {
                    for (var i = 0; i < 18; i++)
                    {
                        var m = (n + (i / 18f)) % 1;
                        var (s, co) = MathF.SinCos((i * 2.4f) + (t * 2));
                        v.Circle(c.X + (co * 120 * (1 - m)), c.Y + (s * 80 * (1 - m)), 2 + (m * 3), Vg.WithAlpha(i % 2 == 0 ? col : C(255, 240, 170), m));
                    }

                    TowerScenes.Glow(v, c.X, c.Y, 30 + (n * 60), col, 2.2f);
                    v.Circle(c.X, c.Y, (6 + (n * 20)) * big, C(255, 246, 214), Vg.Lighten(col, 0.2f), 3);
                }
                else
                {
                    Blast(v, mid, Step(k, 0.72f, 1), col, 120 * big, t);
                }

                break;
            }

            case SkillArt.Ice:
                foreach (var p in to)
                {
                    var n = Step(k, 0.35f, 0.8f);
                    if (k < 0.5f)
                    {
                        var q = Vector2.Lerp(me + new Vector2(dir * 24, -4), p, Step(k, 0.15f, 0.5f));
                        TowerScenes.Glow(v, q.X, q.Y, 30, col, 2);
                        AbilityPainter.Crystal(v.At(q, t * 9), 5, 11, col);
                    }

                    for (var i = 0; i < 5 && n > 0; i++)
                    {
                        var g = Math.Clamp((n * 1.6f) - (i * 0.12f), 0, 1);
                        var hh = (26 + (Hash(i, 3) * 26)) * g * big;
                        if (g > 0)
                            AbilityPainter.Crystal(v.At(p + new Vector2(((i - 2) * 14), 36 - (hh * 0.8f)), (i - 2) * 0.2f), 9 * g, hh, i % 2 == 0 ? col : Vg.Lighten(col, 0.25f));
                    }
                }

                break;

            case SkillArt.Bolt:
                foreach (var p in to)
                {
                    if (k < 0.5f)
                    {
                        v.Ellipse(p.X, p.Y + 36, 34 * Step(k, 0, 0.4f), 9 * Step(k, 0, 0.4f), Vg.WithAlpha(col, 0.35f), Vg.Lighten(col, 0.4f), 2);
                        continue;
                    }

                    if (((int)(k * 26) % 3) == 1 && k < 0.92f)
                        continue;
                    for (var i = 0; i < (limit ? 3 : 1); i++)
                        Lightning(v, new Vector2(p.X + ((i - (limit ? 1 : 0)) * 26) + 14, -40), p + new Vector2((i - (limit ? 1 : 0)) * 14, 34), col, (int)(k * 22) + (i * 7), limit ? 1.5f : 1);
                    TowerScenes.Glow(v, p.X, p.Y + 16, 60 * big, Vg.Lighten(col, 0.3f), 2);
                }

                break;

            case SkillArt.Wind:
                foreach (var p in to)
                {
                    var n = Step(k, 0.1f, 0.75f);
                    var q = Vector2.Lerp(me + new Vector2(dir * 30, 20), p + new Vector2(0, 8), n);
                    AbilityPainter.Swirl(v.At(q, MathF.Sin(t * 6) * 0.1f, (1 + (n * 1.1f)) * big), col, t, 20);
                    for (var i = 0; i < 5; i++)
                    {
                        var a = (t * 8) + (i * 1.3f);
                        v.Line(q.X + (MathF.Cos(a) * 34 * big), q.Y + 14 - (i * 14), q.X + (MathF.Cos(a) * 34 * big) + 8, q.Y + 11 - (i * 14), Vg.Lighten(col, 0.4f), 2);
                    }
                }

                break;

            case SkillArt.Stone:
                foreach (var p in to)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var n = Step(k, 0.15f + (i * 0.16f), 0.6f + (i * 0.16f));
                        if (n is > 0 and < 1)
                            AbilityPainter.Rock(v.At(p + new Vector2((i - 1) * 22, 10 - (230 * (1 - (n * n)))), (n * 3) + i, (1 + (i % 2 * 0.3f)) * big), C(190, 170, 148), col);
                    }

                    if (k > 0.82f)
                        Quake(v, p + new Vector2(0, 34), Step(k, 0.82f, 1), C(214, 190, 150), big);
                }

                break;

            case SkillArt.Star:
                foreach (var p in to)
                {
                    for (var i = 0; i < (limit ? 8 : 4); i++)
                    {
                        var n = Step(k, 0.15f + (i * (limit ? 0.07f : 0.14f)), 0.5f + (i * (limit ? 0.07f : 0.14f)));
                        if (n is <= 0 or >= 1)
                            continue;
                        var q = p + new Vector2((-dir * 110 * (1 - n)) + (((i % 4) - 1.5f) * 18), 20 - (210 * (1 - n)));
                        for (var j = 1; j < 6; j++)
                            v.Circle(q.X - (dir * j * 5), q.Y - (j * 9), 5 - (j * 0.8f), Vg.WithAlpha(col, 0.6f - (j * 0.1f)));
                        AbilityPainter.Star(v.At(q, n * 6), 9 * big, col);
                    }
                }

                break;

            case SkillArt.Comet:
            {
                var n = Step(k, 0.15f, 0.8f);
                var all = to.Length > 1 || limit;
                if (n < 1)
                {
                    var q = mid + new Vector2(150 * (1 - n), 10 - (260 * (1 - n)));
                    TowerScenes.Glow(v, q.X, q.Y, 80, col, 2);
                    AbilityPainter.Comet(v.At(q, 0, (all ? 3.4f : 2.5f) * (limit ? 1.3f : 1)), col, t);
                    v.Ellipse(mid.X, mid.Y + 36, 60 * n * big, 12 * n * big, C(20, 10, 30, 110));
                }
                else
                {
                    Blast(v, mid + new Vector2(0, 10), Step(k, 0.8f, 1), col, 110 * big, t);
                }

                break;
            }

            case SkillArt.Drain:
                foreach (var p in to)
                {
                    if (k < 0.5f)
                        AbilityPainter.Cut(v.At(p, 0.2f), Vg.WithAlpha(C(230, 70, 100), 1.2f - (k * 2)), 30, k * 2);
                    for (var i = 0; i < 9; i++)
                    {
                        var n = Step(k, 0.35f + (i * 0.04f), 0.68f + (i * 0.04f));
                        if (n is <= 0 or >= 1)
                            continue;
                        var q = Vector2.Lerp(p, me, n) + new Vector2(0, MathF.Sin((n * 5) + i) * 20);
                        v.Heart(q.X, q.Y, 5, i % 2 == 0 ? C(246, 90, 120) : Vg.Lighten(col, 0.3f));
                    }
                }

                break;

            case SkillArt.Smoke:
                foreach (var p in to)
                {
                    if (k < 0.35f)
                    {
                        v.Circle(Vector2.Lerp(me, p, k / 0.35f).X, Vector2.Lerp(me, p, k / 0.35f).Y - (Bell(k / 0.35f) * 40), 7, C(70, 60, 90), MogPainter.Line, 1.6f);
                        continue;
                    }

                    var n = Step(k, 0.35f, 0.75f);
                    for (var i = 0; i < 7; i++)
                    {
                        var (s, c) = MathF.SinCos((i * 0.9f) + (t * 0.8f));
                        v.Circle(p.X + (c * 34 * n), p.Y + 8 + (s * 24 * n), (12 + (Hash(i, 5) * 12)) * n * big, Vg.WithAlpha(i % 2 == 0 ? C(176, 164, 200) : C(134, 122, 164), 0.72f));
                    }
                }

                break;

            case SkillArt.Shadow:
                foreach (var p in to)
                {
                    TowerScenes.Glow(v, p.X, p.Y, 62 * Bell(k) * big, C(70, 30, 120), 2.6f);
                    for (var i = 0; i < 3; i++)
                    {
                        var n = Step(k, 0.3f + (i * 0.2f), 0.6f + (i * 0.2f));
                        if (n is <= 0 or >= 1)
                            continue;
                        var s = i % 2 == 0 ? 1 : -1;
                        v.Line(p.X - (s * 56), p.Y - 40 + (i * 12), p.X - (s * 56) + (s * 112 * n), p.Y - 40 + (i * 12) + (76 * n), C(40, 20, 70), 9 * (1 - n) + 2);
                        v.Line(p.X - (s * 56), p.Y - 40 + (i * 12), p.X - (s * 56) + (s * 112 * n), p.Y - 40 + (i * 12) + (76 * n), C(206, 160, 255), 4 * (1 - n) + 1);
                    }
                }

                break;

            case SkillArt.Song:
                for (var i = 0; i < 9; i++)
                {
                    var n = Step(k, i * 0.05f, 0.55f + (i * 0.05f));
                    if (n is <= 0 or >= 1)
                        continue;
                    var q = Vector2.Lerp(me, to[i % to.Length], n) + new Vector2(0, MathF.Sin((n * 9) + i) * 22);
                    AbilityPainter.Glyph(v.At(q, 0, 0.75f * big), SkillArt.Song, col, t + i);
                }

                foreach (var p in to)
                    v.Circle(p.X, p.Y, 60 * Step(k, 0.6f, 1), 0, Vg.WithAlpha(col, 1 - Step(k, 0.6f, 1)), 5);
                break;

            case SkillArt.Beast:
                foreach (var p in to)
                {
                    for (var i = -1; i <= 1; i++)
                    {
                        var n = Step(k, 0.45f + ((i + 1) * 0.08f), 0.75f + ((i + 1) * 0.08f));
                        if (n <= 0)
                            continue;
                        var a = new Vector2(p.X + (i * 18) + 18, p.Y - 40);
                        var b = a + (new Vector2(-34, 82) * n);
                        v.Line(a.X, a.Y, b.X, b.Y, Vg.WithAlpha(MogPainter.Line, 1.3f - n), 11 * big);
                        v.Line(a.X, a.Y, b.X, b.Y, Vg.WithAlpha(C(255, 190, 170), 1.3f - n), 6.5f * big);
                        v.Line(a.X, a.Y, b.X, b.Y, Vg.WithAlpha(White, 1.3f - n), 2.6f * big);
                    }
                }

                break;

            case SkillArt.Phoenix:
            {
                var n = Step(k, 0, 0.9f);
                var q = Vector2.Lerp(me - new Vector2(dir * 40, 30), mid - new Vector2(0, 30), n) - new Vector2(0, Bell(n) * 60);
                TowerScenes.Glow(v, q.X, q.Y, 110, C(255, 160, 70), 2);
                AbilityPainter.Phoenix(v.At(q, dir * 0.2f, 3 * (0.6f + (0.4f * n))), t * 2);
                for (var i = 0; i < 8; i++)
                    v.Circle(q.X - (dir * (20 + (i * 12))), q.Y + (MathF.Sin((t * 9) + i) * 14), 5 - (i * 0.5f), C(255, 200, 90, 200 - (i * 22)));
                foreach (var p in to)
                {
                    if (k > 0.8f)
                        Pillar(v, p + new Vector2(0, 34), Step(k, 0.8f, 1), t, 1);
                }

                break;
            }

            case SkillArt.Dragon:
            {
                var n = Step(k, 0, 0.35f);
                var head = new Vector2(me.X - (dir * 10) - (dir * 90 * (1 - n)), me.Y - 62);
                var tone = col == AbilityPainter.Of(Element.Fire) ? C(214, 76, 66) : C(104, 110, 214);
                TowerScenes.Glow(v, head.X, head.Y, 90, col, 1.6f * n);
                var g = v.At(head, 0, 3.2f * big / (limit ? 1.25f : 1));
                if (dir < 0)
                    g.Stretch *= new Vector2(-1, 1);
                if (k > 0.45f)
                {
                    var b = Step(k, 0.45f, 0.6f);
                    var mouth = g.P(17, 5);
                    var o = (mouth - v.P(0, 0)) / v.Scale;
                    foreach (var p in to)
                    {
                        var e = Vector2.Lerp(o, p, b);
                        foreach (var (w, c) in new[] { (26f, Vg.WithAlpha(col, 0.5f)), (16f, Vg.Lighten(col, 0.25f)), (7f, White) })
                            v.Line(o.X, o.Y, e.X, e.Y, c, (w + (MathF.Sin(t * 40) * 2)) * (1.2f - Step(k, 0.85f, 1)));
                        if (b >= 1)
                            TowerScenes.Glow(v, p.X, p.Y, 64, Vg.Lighten(col, 0.3f), 2.4f);
                    }
                }

                AbilityPainter.Dragon(g, tone, t, k > 0.4f ? 1.2f : 0.3f);
                break;
            }

            case SkillArt.Barrier:
                foreach (var p in to)
                {
                    var n = Step(k, 0.3f, 1);
                    var q = Vector2.Lerp(me + new Vector2(dir * 30, 0), p, n);
                    for (var i = -1; i <= 1; i++)
                        AbilityPainter.Hex(v.At(q + new Vector2(-dir * MathF.Abs(i) * 8, i * 30 * big)), 17 * big, col, 0.6f);
                    AbilityPainter.Hex(v.At(q), 20 * big, C(220, 246, 255), 0.8f);
                }

                break;

            default:
                // Luz del cielo sobre cada blanco.
                foreach (var p in to)
                    Beam(v, p + new Vector2(0, 36), k, col, big, t);
                break;
        }
    }

    /// <summary>Lo que se hace a sí mismo: curarse, cubrirse, animarse...</summary>
    private static void Aura(Vg v, SkillArt art, uint col, Vector2 from, float k, float t)
    {
        var c = from - new Vector2(0, 46);
        var a = Bell(k);
        switch (art)
        {
            case SkillArt.Heal:
            case SkillArt.Regen:
                TowerScenes.Glow(v, c.X, c.Y, 74, C(150, 255, 170), 1.6f * a);
                for (var i = 0; i < 10; i++)
                {
                    var up = ((k * 1.2f) + (i * 0.1f)) % 1;
                    var q = new Vector2(c.X + (MathF.Sin((i * 2.1f) + (up * 3)) * 36), from.Y - (up * 104));
                    if (art == SkillArt.Regen)
                    {
                        var l = v.At(q, (t * 2) + i);
                        l.Ellipse(0, 0, 7, 3.6f, Vg.WithAlpha(C(150, 226, 120), a), Vg.WithAlpha(C(60, 120, 60), a), 1);
                    }
                    else if (i % 2 == 0)
                    {
                        v.Heart(q.X, q.Y, 6, Vg.WithAlpha(C(255, 150, 176), a));
                    }
                    else
                    {
                        v.Line(q.X - 5, q.Y, q.X + 5, q.Y, Vg.WithAlpha(C(226, 255, 230), a), 3.4f);
                        v.Line(q.X, q.Y - 5, q.X, q.Y + 5, Vg.WithAlpha(C(226, 255, 230), a), 3.4f);
                    }
                }

                break;

            case SkillArt.Guard:
                AbilityPainter.Shield(v.At(c + new Vector2(30, 6), 0, 2.1f * (0.7f + (0.3f * MathF.Min(1, k * 4)))), C(108, 164, 240));
                v.Circle(c.X + 30, c.Y + 6, 30 + (k * 30), 0, Vg.WithAlpha(C(180, 220, 255), 1 - k), 4);
                break;

            case SkillArt.Barrier:
                TowerScenes.Glow(v, c.X, c.Y, 80, col, a);
                for (var i = 0; i < 9; i++)
                {
                    var (s, co) = MathF.SinCos((i * MathF.Tau / 9) + (t * 0.6f));
                    var r = 1 + ((1 - Step(k, 0, 0.5f)) * 1.4f);
                    AbilityPainter.Hex(v.At(c + new Vector2(co * 44 * r, s * 52 * r)), 13, col, 0.6f * a);
                }

                break;

            case SkillArt.Rage:
                TowerScenes.Glow(v, c.X, c.Y, 84, C(255, 110, 60), 2 * a);
                for (var i = -3; i <= 3; i++)
                    Craft.Flame(v, c.X + (i * 14), from.Y + 4 - (MathF.Abs(i) * 2), 11 * a, (70 - (MathF.Abs(i) * 14)) * a, t, i);
                break;

            case SkillArt.Focus:
                for (var i = 0; i < 4; i++)
                {
                    var n = ((k * 1.4f) + (i * 0.25f)) % 1;
                    v.Circle(c.X, c.Y, 74 * (1 - n), 0, Vg.WithAlpha(Vg.Lighten(col, 0.3f), n * a), 3.4f);
                }

                TowerScenes.Glow(v, c.X, c.Y, 60, col, 1.6f * a);
                break;

            case SkillArt.Grit:
                TowerScenes.Glow(v, c.X, c.Y, 80, C(255, 90, 90), 1.4f * a);
                AbilityPainter.Glyph(v.At(c - new Vector2(0, 62), 0, 1.4f + (0.3f * MathF.Abs(MathF.Sin(k * 9)))), art, col, t);
                break;

            case SkillArt.Song:
                for (var i = 0; i < 6; i++)
                {
                    var (s, co) = MathF.SinCos((i * MathF.Tau / 6) + (k * 5));
                    AbilityPainter.Glyph(v.At(c + new Vector2(co * 48, (s * 22) - 10), 0, 0.7f * MathF.Min(1, a * 2)), art, col, t + i);
                }

                break;

            case SkillArt.Card:
                for (var i = 0; i < 6; i++)
                {
                    var (s, co) = MathF.SinCos((i * MathF.Tau / 6) + (k * 7));
                    var e = v.At(c + new Vector2(co * 50, (s * 20) - 12), co * 0.3f, 1.1f * MathF.Min(1, a * 2));
                    e.Stretch *= new Vector2(MathF.Max(0.15f, MathF.Abs(co)), 1);
                    AbilityPainter.Card(e, i % 2 == 0 ? C(92, 74, 160) : C(214, 98, 130), i);
                }

                break;

            case SkillArt.Clover:
                AbilityPainter.Clover(v.At(c - new Vector2(0, 58), k * 6, 1.7f * MathF.Min(1, a * 2)), t);
                TowerScenes.Glow(v, c.X, c.Y - 58, 40, C(170, 255, 150), 2 * a);
                break;

            case SkillArt.Blink:
                for (var i = 0; i < 4; i++)
                    v.Ellipse(from.X, from.Y - (i * 22 * k), 40 * (1 - (k * 0.5f)), 10, 0, Vg.WithAlpha(C(160, 226, 255), a), 3);
                break;

            case SkillArt.Turret:
                AbilityPainter.Turret(v.At(from + new Vector2(46, -20 - (160 * MathF.Pow(1 - Step(k, 0, 0.5f), 2))), 0, 1.4f), t);
                break;

            case SkillArt.Beast:
                TowerScenes.Glow(v, from.X + 48, from.Y - 26, 60, C(140, 200, 255), 2 * a);
                AbilityPainter.Beast(v.At(from + new Vector2(48, -24 - (Bell(Step(k, 0.4f, 1)) * 24)), 0, 1.5f * Step(k, 0.1f, 0.45f)), C(110, 176, 240), t);
                break;

            default:
                Beam(v, from, k, col, 1, t);
                break;
        }
    }

    /// <summary>Lo que se ve justo al dar el golpe.</summary>
    public static void Hit(Vg v, Vector2 at, uint col, float k, bool crit, bool magic)
    {
        var a = 1 - Math.Clamp(k, 0, 1);
        var r = (crit ? 1.5f : 1) * (magic ? 1.1f : 1);
        v.Circle(at.X, at.Y, (10 + (k * 34)) * r, 0, Vg.WithAlpha(col, a), 2 + (a * 4));
        for (var i = 0; i < 9; i++)
        {
            var (s, c) = MathF.SinCos((i * MathF.Tau / 9) + 0.3f);
            var d = (12 + (k * 28)) * r;
            v.Line(at.X + (c * d), at.Y + (s * d), at.X + (c * (d + (13 * a * r))), at.Y + (s * (d + (13 * a * r))), Vg.WithAlpha(Vg.Lighten(col, 0.5f), a), 3);
        }

        v.Star(at.X, at.Y, 20 * a * r, Vg.WithAlpha(White, a), k * 2);
        if (crit)
            v.Star(at.X, at.Y, 32 * a, Vg.WithAlpha(C(255, 226, 110), a * 0.7f), -k);
    }

    private static void Streaks(Vg v, Vector2 p, float dir, float alpha)
    {
        for (var i = 0; i < 4; i++)
            v.Line(p.X - (dir * (20 + (i * 6))), p.Y - 9 + (i * 6), p.X - (dir * (44 + (i % 2 * 14))), p.Y - 9 + (i * 6), Vg.WithAlpha(White, alpha * 0.6f), 2);
    }

    private static void Quake(Vg v, Vector2 p, float k, uint col, float big)
    {
        for (var i = 0; i < 7; i++)
        {
            var s = (i - 3) / 3f;
            v.Tri(p.X + (s * 40 * big) - 6, p.Y, p.X + (s * 40 * big) + 6, p.Y, p.X + (s * (52 + (k * 20)) * big), p.Y - ((30 - (MathF.Abs(s) * 14)) * Bell((k * 0.7f) + 0.2f) * big), C(170, 140, 120), MogPainter.Line, 1.6f);
        }

        v.Ellipse(p.X, p.Y, 70 * k * big, 14 * k * big, 0, Vg.WithAlpha(Vg.Lighten(col, 0.4f), 1 - k), 4);
    }

    private static void Pillar(Vg v, Vector2 p, float k, float t, float big)
    {
        var a = Bell((k * 0.75f) + 0.2f);
        TowerScenes.Glow(v, p.X, p.Y - 40, 80 * big, C(255, 150, 60), 2.2f * a);
        for (var i = -2; i <= 2; i++)
            Craft.Flame(v, p.X + (i * 14 * big), p.Y + 2 - (MathF.Abs(i) * 2), 14 * a * big, (92 - (MathF.Abs(i) * 24)) * a * big, t, i * 1.7f);
    }

    private static void Blast(Vg v, Vector2 p, float k, uint col, float r, float t)
    {
        var e = 1 - MathF.Pow(1 - k, 3);
        var a = 1 - (k * k);
        TowerScenes.Glow(v, p.X, p.Y, r * 1.6f * e, col, 2.8f * a);
        for (var i = 0; i < 14; i++)
            v.At(p, (i * MathF.Tau / 14) + (t * 0.5f)).Tri(-9, -r * 0.4f * e, 9, -r * 0.4f * e, 0, -r * (i % 2 == 0 ? 1.15f : 0.8f) * e, Vg.WithAlpha(i % 2 == 0 ? col : C(255, 226, 130), a));
        v.Circle(p.X, p.Y, r * 0.62f * e, Vg.WithAlpha(C(255, 190, 90), a));
        v.Circle(p.X, p.Y, r * 0.44f * e, Vg.WithAlpha(C(255, 244, 200), a));
        v.Ellipse(p.X, p.Y + 26, r * 1.4f * e, r * 0.3f * e, 0, Vg.WithAlpha(White, a * 0.8f), 4);
    }

    private static void Beam(Vg v, Vector2 p, float k, uint col, float big, float t)
    {
        var a = Bell(k);
        var w = 34 * big * MathF.Min(1, a * 1.4f);
        GameArt.Side(v, p.X - w, -40, p.X, p.Y, Vg.WithAlpha(col, 0), Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.75f * a));
        GameArt.Side(v, p.X, -40, p.X + w, p.Y, Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.75f * a), Vg.WithAlpha(col, 0));
        v.Ellipse(p.X, p.Y, w * 1.4f, w * 0.34f, Vg.WithAlpha(Vg.Lighten(col, 0.4f), 0.5f * a), Vg.WithAlpha(White, a), 2);
        for (var i = 0; i < 7; i++)
        {
            var up = ((t * 0.9f) + (i / 7f)) % 1;
            AbilityPainter.Star(v.At(new Vector2(p.X + (MathF.Sin(i * 2.3f) * w), p.Y - (up * 120)), t + i), 4.4f * a * Bell(up), Vg.Lighten(col, 0.3f));
        }
    }

    private static void Lightning(Vg v, Vector2 a, Vector2 b, uint col, int seed, float big)
    {
        const int n = 8;
        Span<Vector2> p = stackalloc Vector2[n + 1];
        for (var i = 0; i <= n; i++)
            p[i] = Vector2.Lerp(a, b, i / (float)n) + new Vector2(i is 0 or n ? 0 : (Hash(i, seed) - 0.5f) * 44, 0);
        v.Outline(p, Vg.Darken(col, 0.35f), 11 * big, false);
        v.Outline(p, col, 7.4f * big, false);
        v.Outline(p, C(255, 254, 236), 3 * big, false);
        for (var i = 2; i < n - 1; i += 2)
        {
            var s = Hash(i, seed + 3) > 0.5f ? 1 : -1;
            v.Outline(new[] { p[i], p[i] + new Vector2(s * 16, 10), p[i] + new Vector2(s * 20, 28) }, Vg.Lighten(col, 0.3f), 2.6f * big, false);
        }
    }

    private static float Hash(float i, float salt)
    {
        var x = MathF.Sin((i * 127.1f) + (MathF.Floor(salt * 30) * 311.7f)) * 43758.547f;
        return x - MathF.Floor(x);
    }
}
