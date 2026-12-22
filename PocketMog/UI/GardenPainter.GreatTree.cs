using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Cómo está el árbol viejo de «Sacude el árbol».</summary>
public enum TreeMood
{
    Asleep,
    Awake,

    /// <summary>Le hacen cosquillas.</summary>
    Laughing,
}

/// <summary>Dibujos de «Sacude el árbol»: el árbol viejo con su cara, el cajón, el panal, las abejas y la fruta que cae.</summary>
public static partial class GardenPainter
{
    private static Vector2 Bent(float x, float h, float sway) => new(x + TreeShake.Bend(h, sway), -h + (MathF.Abs(sway) * h * 0.0004f));

    private static float TrunkHalf(float h) => 18 + (30 * MathF.Exp(-h / 8)) + (9 * MathF.Pow(h / 158, 5));

    private static uint LeafOf(Season season, int i) => season switch
    {
        Season.Spring => (i % 3) switch { 0 => Vg.Col(152, 214, 112), 1 => Vg.Col(130, 200, 102), _ => Vg.Col(142, 208, 122) },
        Season.Summer => (i % 3) switch { 0 => Vg.Col(112, 188, 92), 1 => Vg.Col(94, 172, 88), _ => Vg.Col(124, 196, 96) },
        Season.Autumn => (i % 3) switch { 0 => Vg.Col(240, 168, 78), 1 => Vg.Col(228, 124, 78), _ => Vg.Col(246, 200, 96) },
        _ => (i % 3) switch { 0 => Vg.Col(150, 196, 172), 1 => Vg.Col(128, 180, 160), _ => Vg.Col(170, 210, 190) },
    };

    /// <summary>
    /// El árbol viejo, con el pie en el origen. <paramref name="half"/> es la media anchura de la copa y <paramref name="sway"/>, lo que se dobla.
    /// </summary>
    public static void GreatTree(Vg v, float half, float sway, TreeMood mood, float laugh, Season season, float bird, float t)
    {
        var bark = Vg.Col(176, 122, 82);
        var dark = Vg.Darken(bark, 0.24f);
        Craft.Shadow(v, 0, 3, 74, 9);

        // Copa de atrás.
        for (var i = 0; i < 7; i++)
        {
            var x = -half + 26 + (i * (half - 26) / 3);
            var p = Bent(x, 184 - (MathF.Abs(x) * 0.07f) + (MathF.Sin(i * 1.7f) * 7), sway * 0.9f);
            ScenePainter.Foliage(v, p.X, p.Y, 38, Vg.Darken(LeafOf(season, i), 0.2f), i + 20, t, L);
        }

        // Raíces, ramas y tronco.
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            Limb(v, s * 22, -8, s * 38, -6, s * 58, 4, 8, dark);
            Limb(v, s * 12, -5, s * 22, 0, s * 30, 8, 7, bark);
            var (a, c, e) = (Bent(s * 14, 138, sway), Bent(s * half * 0.26f, 168, sway), Bent(s * half * 0.66f, 178, sway));
            Limb(v, a.X, a.Y, c.X, c.Y, e.X, e.Y, 13, bark);
            (a, c, e) = (Bent(s * 6, 146, sway), Bent(s * half * 0.12f, 180, sway), Bent(s * half * 0.3f, 206, sway));
            Limb(v, a.X, a.Y, c.X, c.Y, e.X, e.Y, 11, bark);
        }

        Trunk(v, sway, bark, dark);
        TreeFace(v, sway, mood, laugh, t);

        // Ramita baja con un pajarito, que sale volando con el primer empujón.
        var twig = Bent(58, 132, sway);
        var root = Bent(17, 118, sway);
        Limb(v, root.X, root.Y, root.X + 20, root.Y - 3, twig.X, twig.Y, 5, bark);
        Sprig(v, twig.X, twig.Y, 9, -0.5f, LeafOf(season, 1));
        if (bird < 3)
            Bird(v, bird <= 0 ? twig + new Vector2(-7, -6) : twig + new Vector2(-7 + (bird * 150), -6 - (bird * 95) + (MathF.Sin(bird * 7) * 7)), bird > 0, t);

        // Copa de arriba y de delante: cada mata se mueve un poco a su aire.
        for (var i = 0; i < 5; i++)
        {
            var x = (i - 2) * half * 0.33f;
            var p = Bent(x, 232 - (MathF.Abs(i - 2) * 11), sway * 1.08f);
            ScenePainter.Foliage(v, p.X, p.Y, 36, LeafOf(season, i + 1), i + 40, t, L);
            if (season == Season.Winter)
                SnowCap(v, p.X, p.Y - 27, 23);
        }

        for (var i = 0; i < 8; i++)
        {
            var x = -half + 20 + (i * (half - 20) * 2 / 7);
            var p = Bent(x, 183 + (MathF.Cos(i * 2.1f) * 9) - (MathF.Abs(x) * 0.06f), sway * (0.92f + (i % 3 * 0.08f)));
            ScenePainter.Foliage(v, p.X, p.Y, 31, LeafOf(season, i), i + 3, t, L);
            if (season == Season.Winter && i % 2 == 0)
                SnowCap(v, p.X, p.Y - 23, 18);
        }

        if (season == Season.Spring)
        {
            for (var i = 0; i < 16; i++)
            {
                var p = Bent((((i * 0.618f) % 1) - 0.5f) * half * 1.8f, 168 + ((i * 29) % 66), sway);
                MogPainter.Blossom(v, p.X, p.Y, i % 2 == 0 ? 4 : 3.2f, i % 3 == 0 ? Craft.White : Vg.Col(255, 206, 222), Craft.Gold, L, i);
            }
        }

        // Al pie: setas, hierba y florecitas.
        Shroom(v, 50, 6, 9, 8, Vg.Col(236, 96, 92), 0, true);
        Shroom(v, 61, 8, 6, 5, Vg.Col(236, 96, 92), 0, false);
        var tuft = season == Season.Winter ? Vg.Col(190, 216, 196) : GrassLight;
        foreach (var (x, y, k, n) in stackalloc[] { (-62f, 6f, 1.3f, 1), (-48f, 9f, 1f, 3), (-20f, 9f, 0.9f, 4), (24f, 10f, 1.1f, 5), (72f, 9f, 1f, 7) })
            Tuft(v, x, y, k, t, n, n % 2 == 1 ? tuft : 0);
        MogPainter.Blossom(v, -56, 2, 3.6f, Vg.Col(255, 206, 222), Craft.Gold, L);
        MogPainter.Blossom(v, 34, 6, 3, Craft.White, Craft.Gold, L, 2);
    }

    private static void Trunk(Vg v, float sway, uint bark, uint dark)
    {
        const int n = 20;
        Span<Vector2> left = stackalloc Vector2[n + 1];
        Span<Vector2> right = stackalloc Vector2[n + 1];
        for (var i = 0; i <= n; i++)
        {
            var h = i * 158f / n;
            var w = TrunkHalf(h);
            (left[i], right[i]) = (Bent(-w, h, sway) + new Vector2(0, h < 1 ? 3 : 0), Bent(w, h, sway) + new Vector2(0, h < 1 ? 3 : 0));
        }

        Span<Vector2> q = stackalloc Vector2[4];
        for (var pass = 0; pass < 4; pass++)
        {
            for (var i = 0; i < n; i++)
            {
                // Corteza, sombra a la derecha en dos tonos y luz a la izquierda.
                var (from, to, col) = pass switch { 0 => (0f, 1f, bark), 1 => (0.6f, 1f, Vg.Mix(bark, dark, 0.55f)), 2 => (0.82f, 1f, dark), _ => (0.05f, 0.17f, Vg.Lighten(bark, 0.2f)) };
                var up = new Vector2(0, -0.7f);
                q[0] = Vector2.Lerp(left[i], right[i], from);
                q[1] = Vector2.Lerp(left[i], right[i], to);
                q[2] = Vector2.Lerp(left[i + 1], right[i + 1], to) + up;
                q[3] = Vector2.Lerp(left[i + 1], right[i + 1], from) + up;
                v.Poly(q, col);
            }
        }

        v.Outline(left, L, 2.4f, false);
        v.Outline(right, L, 2.4f, false);

        // Vetas que siguen la curva, un nudo y musgo.
        foreach (var (x, h0, h1) in stackalloc[] { (-0.62f, 12f, 52f), (-0.3f, 6f, 38f), (0.1f, 16f, 60f), (0.44f, 8f, 46f), (-0.7f, 66f, 84f), (0.66f, 62f, 88f), (-0.5f, 128f, 150f), (0.3f, 126f, 152f), (0.7f, 100f, 128f) })
        {
            var (a, b, c) = (Bent(x * TrunkHalf(h0), h0, sway), Bent((x * TrunkHalf((h0 + h1) / 2)) + 1.6f, (h0 + h1) / 2, sway), Bent(x * TrunkHalf(h1), h1, sway));
            v.Curve(a.X, a.Y, b.X, b.Y, c.X, c.Y, Vg.WithAlpha(Vg.Darken(bark, 0.42f), 0.75f), 1.3f);
        }

        var knot = Bent(8, 40, sway);
        v.Ellipse(knot.X, knot.Y, 5, 7, dark, Vg.Darken(bark, 0.45f), 1.2f);
        v.Ellipse(knot.X, knot.Y, 2.2f, 3.6f, Vg.Darken(bark, 0.5f));
        for (var i = 0; i < 6; i++)
            v.Ellipse(-38 + (i * 6.4f), 1 - (i * 1.5f) + (i % 2 * 2), 5.4f, 3.4f, i % 2 == 0 ? Vg.Col(124, 176, 84) : Vg.Col(148, 198, 100));
    }

    /// <summary>Cara de abuelo en la corteza: cejas y bigote de musgo.</summary>
    private static void TreeFace(Vg v, float sway, TreeMood mood, float laugh, float t)
    {
        var f = v.At(Bent(-1, 103, sway), sway * 0.006f);
        var jolt = mood == TreeMood.Laughing ? MathF.Abs(MathF.Sin(t * 13)) * 1.6f * laugh : 0;
        f = f.At(new Vector2(0, -jolt));
        var moss = Vg.Col(128, 178, 88);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            var x = s * 8.2f;
            switch (mood)
            {
                case TreeMood.Asleep:
                    f.Arc(x, -1, 3.6f, 2.6f, 0.2f, 2.94f, L, 1.7f);
                    break;
                case TreeMood.Awake:
                    var blink = t % 3.3f < 0.13f;
                    f.Ellipse(x, 0, 3.3f, blink ? 0.7f : 4.1f, L);
                    if (!blink)
                    {
                        f.Circle(x - 1.1f, -1.5f, 1.3f, Craft.White);
                        f.Circle(x + 1, 1.5f, 0.6f, Craft.White);
                    }

                    break;
                default:
                    f.Line(x - 3.6f, 1.6f, x, -2.4f, L, 1.9f);
                    f.Line(x, -2.4f, x + 3.6f, 1.6f, L, 1.9f);
                    break;
            }

            // Mejillas y cejas de musgo.
            f.Ellipse(s * 12.6f, 6.4f, 3, 2, Vg.Col(255, 140, 120, mood == TreeMood.Laughing ? 190 : 120));
            var brow = mood == TreeMood.Laughing ? -9.6f : mood == TreeMood.Awake ? -8.4f : -6.6f;
            for (var i = 0; i < 3; i++)
                f.Ellipse(x + (s * ((i * 2.9f) - 2.6f)), brow + (i * i * 0.5f), 2.5f, 1.9f, i == 1 ? Vg.Lighten(moss, 0.16f) : moss, L, 0.8f);
        }

        // Boca, bigote y nariz de nudo.
        if (mood == TreeMood.Laughing)
        {
            f.Ellipse(0, 14, 5.6f, 5 + jolt, Vg.Col(120, 48, 48), L, 1.4f);
            f.Ellipse(0, 16.6f + (jolt * 0.6f), 3.4f, 2.2f, Vg.Col(246, 136, 136));
        }
        else if (mood == TreeMood.Asleep)
        {
            f.Ellipse(0, 14, 2, 2 + (MathF.Sin(t * 2) * 0.8f), Vg.Col(96, 48, 44), L, 1);
        }
        else
        {
            f.Arc(0, 11, 5, 4.4f, 0.4f, 2.74f, L, 1.7f);
        }

        foreach (var s in stackalloc[] { -1f, 1f })
        {
            var tip = mood == TreeMood.Laughing ? 5.4f : 9;
            MogPainter.Solid(f, new Vector2(s * 5.4f, 8.4f), Craft.Soft(new(0, 6.4f), new(s * 5, 5.6f), new(s * 11.6f, tip), new(s * 6.4f, 11.2f), new(0, 9.4f)), Vg.Lighten(moss, 0.1f), Vg.Darken(moss, 0.12f), L, 1.1f);
        }

        f.Ellipse(0, 5.4f, 3.6f, 3, Vg.Col(206, 148, 102), L, 1.2f);
        f.Ellipse(-1, 4.6f, 1.2f, 0.8f, Vg.Col(255, 226, 190, 200));
        if (mood != TreeMood.Asleep)
            return;
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.4f) + (i / 3f)) % 1;
            f.Text(17 + (k * 14), -14 - (k * 24), "z", Vg.Col(255, 255, 255, (int)(230 * MathF.Sin(k * MathF.PI))), 11 + (k * 7));
        }
    }

    private static void SnowCap(Vg v, float x, float y, float r)
    {
        v.Ellipse(x, y + 1, r, 6.4f, Vg.Col(206, 224, 240));
        v.Ellipse(x - 1, y - 0.6f, r * 0.94f, 5.6f, Craft.White);
        foreach (var k in stackalloc[] { -0.6f, 0.1f, 0.62f })
            v.Circle(x + (k * r), y + 4, 3.6f, Craft.White);
    }

    private static void Bird(Vg v, Vector2 at, bool flying, float t)
    {
        var b = v.At(at + new Vector2(0, flying ? 0 : MathF.Max(0, MathF.Sin(t * 2.4f)) * -1.2f), flying ? -0.3f : 0);
        var blue = Vg.Col(112, 182, 238);
        b.Poly(new Vector2[] { new(-5, 0), new(-12, -1.6f), new(-11, 2.4f) }, Vg.Darken(blue, 0.16f), L, 1);
        b.Ellipse(0, 0, 6.4f, 5.6f, blue, L, 1.3f);
        b.Ellipse(1.4f, 1.8f, 4, 3.2f, Vg.Col(255, 244, 226));
        b.Poly(new Vector2[] { new(5.6f, -2.4f), new(10, -0.8f), new(5.6f, 0.8f) }, Vg.Col(255, 186, 80), L, 0.9f);
        b.Circle(2.8f, -2, 1.1f, L);
        b.Circle(2.5f, -2.4f, 0.4f, Craft.White);
        if (flying)
        {
            var flap = MathF.Sin(t * 34) * 8;
            b.Poly(new Vector2[] { new(-3, -1), new(2, -1), new(-3, -4 - flap) }, Vg.Lighten(blue, 0.2f), L, 1);
            return;
        }

        b.Ellipse(-1.6f, 0.4f, 3.4f, 2.4f, Vg.Darken(blue, 0.14f), L, 0.8f);
        b.Line(-1, 5.4f, -1, 7.6f, L, 1);
        b.Line(1.6f, 5.4f, 1.6f, 7.6f, L, 1);
    }

    /// <summary>Pasa a oro todo lo dibujado desde ese vértice (la línea sigue oscura).</summary>
    private static unsafe void Gild(ImDrawListPtr dl, int from)
    {
        var p = (ImDrawVert*)dl.VtxBuffer.Data;
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            var c = p[i].Col;
            var g = (((c & 0xFF) * 0.35f) + (((c >> 8) & 0xFF) * 0.45f) + (((c >> 16) & 0xFF) * 0.2f)) / 255;
            var gold = g < 0.3f ? Vg.Mix(Vg.Col(84, 50, 24), Vg.Col(206, 136, 36), g / 0.3f) : g < 0.65f ? Vg.Mix(Vg.Col(206, 136, 36), Vg.Col(255, 206, 74), (g - 0.3f) / 0.35f) : Vg.Mix(Vg.Col(255, 206, 74), Vg.Col(255, 252, 218), (g - 0.65f) / 0.35f);
            p[i].Col = (gold & 0x00FFFFFF) | (c & 0xFF000000);
        }
    }

    /// <summary>Una fruta del juego, de unas 12 unidades de radio, con su halo si es de oro o su hoja si baja despacio.</summary>
    public static void TreeFruitArt(Vg v, TreeFruitKind kind, string crop, bool floaty, float t)
    {
        switch (kind)
        {
            case TreeFruitKind.Rotten:
                RottenFruit(v.At(Vector2.Zero, 0, 0.92f), t);
                return;
            case TreeFruitKind.Hive:
                Hive(v, t);
                return;
            case TreeFruitKind.Golden:
                for (var i = 0; i < 8; i++)
                {
                    var a = (i * MathF.Tau / 8) + (t * 0.8f);
                    v.Tri(0, 0, MathF.Cos(a) * 19, MathF.Sin(a) * 19, MathF.Cos(a + 0.34f) * 19, MathF.Sin(a + 0.34f) * 19, Vg.Col(255, 232, 130, 90));
                }

                v.Circle(0, 0, 13, Vg.Col(255, 236, 150, 90));
                var from = v.Dl.VtxBuffer.Size;
                Produce(v.At(Vector2.Zero, 0, 0.66f), crop, t);
                Gild(v.Dl, from);
                v.Star(9, -9, 3.4f + (MathF.Sin(t * 6) * 1.2f), Craft.White, t);
                v.Star(-10, 5, 2.4f + (MathF.Cos(t * 5) * 1), Vg.Col(255, 250, 200), -t);
                return;
        }

        if (floaty)
        {
            // Una hoja grande que hace de paracaídas.
            v.Line(-9, -19, -1, -9, L, 1.1f);
            v.Line(9, -19, 1, -9, L, 1.1f);
            var leaf = Vg.Col(134, 200, 92);
            MogPainter.Solid(v, new Vector2(0, -22), Craft.Soft(new(-17, -17), new(-9, -26), new(0, -29), new(9, -26), new(17, -17), new(7, -20), new(0, -21), new(-7, -20)), leaf, Vg.Darken(leaf, 0.2f), L, 1.3f);
            v.Curve(-13, -19.4f, 0, -28, 13, -19.4f, Vg.Lighten(leaf, 0.45f), 1);
        }

        Produce(v.At(Vector2.Zero, 0, 0.6f), crop, t);
    }

    /// <summary>Panal con sus abejas dando vueltas.</summary>
    private static void Hive(Vg v, float t)
    {
        var honey = Vg.Col(246, 190, 84);
        v.Curve(0, -13, 1, -16, 0, -19, L, 3.2f);
        MogPainter.Solid(v, Vector2.Zero, Craft.Soft(new(0, -14), new(7, -11.6f), new(11.6f, -3), new(11, 5), new(6, 11.4f), new(0, 13), new(-6, 11.4f), new(-11, 5), new(-11.6f, -3), new(-7, -11.6f)), honey, Vg.Darken(honey, 0.2f), L, 1.5f);
        foreach (var (y, w) in stackalloc[] { (-7f, 8.6f), (-1.4f, 11f), (4.4f, 10.2f) })
            v.Curve(-w, y, 0, y + 3.4f, w, y, Vg.Darken(honey, 0.34f), 1.5f);
        v.Ellipse(1, 4.6f, 3.6f, 3.2f, Vg.Col(84, 48, 32), L, 1);
        v.Ellipse(-5, -7.6f, 2.8f, 1.6f, Vg.Col(255, 244, 196, 220));
        for (var i = 0; i < 2; i++)
        {
            var a = (t * 4.4f) + (i * MathF.PI);
            HoneyBee(v.At(new Vector2(MathF.Cos(a) * 16, MathF.Sin(a * 1.4f) * 9)), MathF.Sin(a) > 0 ? -1 : 1, t + i);
        }
    }

    public static void HoneyBee(Vg v, float dir, float t)
    {
        var flap = MathF.Abs(MathF.Sin(t * 40)) * 1.6f;
        v.Ellipse(-1.4f, -3.6f, 1.6f, 2.4f + flap, Vg.Col(232, 246, 255, 225), L, 0.7f);
        v.Ellipse(1.4f, -3.6f, 1.6f, 2.4f + flap, Vg.Col(232, 246, 255, 225), L, 0.7f);
        v.Ellipse(0, 0, 4.4f, 3.2f, Vg.Col(255, 212, 76), L, 1);
        v.Line(-0.4f, -2.6f, -0.4f, 2.6f, L, 1.2f);
        v.Line(-dir * 2.4f, -2, -dir * 2.4f, 2, L, 1.2f);
        v.Circle(dir * 2.6f, -0.6f, 0.7f, L);
    }

    /// <summary>Enjambre enfadado en el suelo, con el panal roto.</summary>
    public static void Swarm(Vg v, float left, float t)
    {
        var a = Math.Clamp(left * 2, 0, 1);
        v.Ellipse(0, 2, 17, 4.6f, Vg.Col(246, 190, 84, (int)(230 * a)), Vg.Col(150, 96, 40, (int)(230 * a)), 1.2f);
        v.Ellipse(-5, 0, 5, 3.6f, Vg.Col(226, 160, 60, (int)(255 * a)), Vg.Col(120, 76, 36, (int)(255 * a)), 1);
        v.Ellipse(6, 1, 4, 2.8f, Vg.Col(255, 214, 120, (int)(255 * a)), Vg.Col(120, 76, 36, (int)(255 * a)), 1);
        for (var i = 0; i < 6; i++)
        {
            var g = (t * (3 + (i * 0.5f))) + i;
            HoneyBee(v.At(new Vector2(MathF.Cos(g) * (12 + (i * 3.4f)), -20 - (i * 5) + (MathF.Sin(g * 1.6f) * 9))), MathF.Sin(g) > 0 ? -1 : 1, t + i);
        }
    }

    /// <summary>El cajón de la fruta, con el pie en el origen. Se va llenando con lo que se ha cogido.</summary>
    public static void FruitCrate(Vg v, IReadOnlyList<string> crops, float bump, float t)
    {
        Craft.Shadow(v, 0, 2, 34, 6);
        v.Stretch *= new Vector2(1 + (bump * 0.08f), 1 - (bump * 0.1f));
        var oak = Vg.Col(214, 156, 98);
        Craft.Round(v, -25, -31, 25, -6, 2, Vg.Col(98, 62, 42), L, 1.5f);

        // Montón de fruta: cinco, cuatro y tres.
        var shown = Math.Min(12, crops.Count);
        for (var i = 0; i < shown; i++)
        {
            var (row, col, n) = i < 5 ? (0, i, 5) : i < 9 ? (1, i - 5, 4) : (2, i - 9, 3);
            Produce(v.At(new Vector2((col - ((n - 1) / 2f)) * 9.4f, -29 - (row * 7.4f)), ((i * 37) % 7 * 0.1f) - 0.3f, 0.42f), crops[crops.Count - shown + i], t);
        }

        for (var i = 0; i < 3; i++)
            Craft.Wood(v, -28, -27 + (i * 9.4f), 28, -18.6f + (i * 9.4f), i % 2 == 0 ? oak : Vg.Lighten(oak, 0.1f));
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            Craft.Wood(v, (s * 23) - 4, -30, (s * 23) + 4, 2, Vg.Darken(oak, 0.14f), 1.2f, true);
            foreach (var y in stackalloc[] { -23f, -13f, -4f })
                v.Circle(s * 23, y, 1.1f, Vg.Col(120, 100, 96), L, 0.6f);
        }

        // Un pompón pintado.
        v.Circle(0, -12.6f, 7.4f, Vg.Col(255, 244, 220), L, 1.1f);
        v.Curve(-1, -8.4f, -1, -12, 1, -14, Vg.Col(120, 72, 52), 1.3f);
        v.Circle(1.2f, -15, 2.7f, Vg.Col(232, 72, 84), L, 0.8f);
    }
}
