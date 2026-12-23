using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

public static partial class ScenePainter
{
    /// <summary>Altura del horizonte del huerto (unidades).</summary>
    public const float GardenHorizon = 150f;

    /// <summary>
    /// Fondo del huerto: cielo con la hora (gris si llueve), montes, el bosquecillo, la casita con su sendero
    /// y la hierba, que cambian con la estación. <paramref name="side"/>: lo que mide el prado de cada lado, fuera de la vista;
    /// <paramref name="cam"/>: lo que se ha corrido la vista (los montes se mueven menos que la hierba, por la distancia).
    /// </summary>
    public static void GardenSky(ImDrawListPtr dl, Vector2 min, Vector2 max, float time, bool raining, float side = 0, float cam = 0)
    {
        Lights.Clear();
        var c = new Ctx(dl, min, max, time, Hour);
        var core = c.W;
        var hz = GardenHorizon;
        var season = Seasons.Now;
        var snow = season == Season.Winter;
        Sky(c, raining ? Vg.Col(140, 150, 165) : Vg.Col(110, 170, 235), raining ? Vg.Col(185, 190, 200) : Vg.Col(214, 238, 252), hz, raining ? 1 : 0);
        if (raining)
            c.Band(0, hz, Vg.Col(95, 100, 115, 110));
        Clouds(c, 28, raining ? Vg.Col(110, 115, 130, 235) : Vg.Col(255, 255, 255, 225), raining ? 2.5f : 1);
        if (raining)
            Clouds(c, 60, Vg.Col(125, 130, 145, 220), 1.6f);

        // Montes y colinas.
        var hill = season switch { Season.Spring => Vg.Col(148, 202, 128), Season.Summer => Vg.Col(126, 186, 112), Season.Autumn => Vg.Col(206, 174, 104), _ => Vg.Col(204, 222, 226) };
        Hills(Wider(c, side * 0.35f, cam * 0.35f), hz, hill, Vg.Darken(hill, 0.1f), 70);
        c = Wider(c, side, cam);

        // Bosquecillo del fondo: copas de colores según la estación, y algún pino.
        var n = Math.Max(6, (int)(c.W / 46));
        for (var i = 0; i < n; i++)
        {
            var x = (c.W * (i + 0.3f) / n) + (Rnd(i, 301) * 16);
            if (MathF.Abs(x - side - (core * 0.64f)) < 42 || !c.Vg.Sees(x, hz - 20, 60))
                continue;
            var size = 24 + (Rnd(i, 302) * 13);
            if (i % 4 == 2)
            {
                Pine(c, x, hz - 4, size * 1.3f, Vg.Col(76, 140, 104), snow);
                continue;
            }

            var leaf = season switch
            {
                Season.Spring => i % 3 == 0 ? Vg.Col(255, 188, 208) : Vg.Col(136, 200, 106),
                Season.Summer => i % 3 == 0 ? Vg.Col(98, 172, 96) : Vg.Col(84, 156, 92),
                Season.Autumn => (i % 3) switch { 0 => Vg.Col(240, 158, 70), 1 => Vg.Col(226, 108, 74), _ => Vg.Col(244, 200, 92) },
                _ => i % 3 == 0 ? Vg.Col(236, 244, 250) : Vg.Col(196, 216, 220),
            };
            Tree(c, x, hz + 2, size, leaf, Vg.Col(142, 100, 76));
        }

        // La casita, con su valla de setos y la chimenea encendida.
        var hx = side + (core * 0.64f);
        House(c, hx, hz - 1, 42, 25, Vg.Col(250, 234, 206), Vg.Col(222, 108, 90), 18);
        foreach (var s in new[] { -1, 1 })
        {
            Bush(c, hx + (s * 27), hz + 2, 6.4f, snow ? Vg.Col(206, 224, 226) : Vg.Col(112, 178, 96), Vg.Col(255, 178, 200));
            Bush(c, hx + (s * 36), hz + 2.4f, 5, snow ? Vg.Col(220, 234, 236) : Vg.Col(130, 194, 106), Vg.Col(255, 232, 140));
        }

        if (snow)
        {
            c.Vg.Curve(hx - 23, hz - 26, hx - 9, hz - 43, hx, hz - 44, Craft.White, 2.6f);
            c.Vg.Curve(hx + 23, hz - 26, hx + 9, hz - 43, hx, hz - 44, Craft.White, 2.6f);
        }

        // Hierba con flores (o escarcha y nieve en invierno).
        var grass = season switch { Season.Spring => Vg.Col(140, 206, 106), Season.Summer => Vg.Col(124, 190, 98), Season.Autumn => Vg.Col(182, 184, 96), _ => Vg.Col(172, 206, 172) };
        var many = c.W / core;
        Meadow(c, hz - 2, grass, (int)(season switch { Season.Spring => 40, Season.Summer => 28, Season.Autumn => 12, _ => 0 } * many), (int)(34 * many));
        GardenTrail(c, hx, hz);
        if (season == Season.Autumn)
            FallenLeaves(c, hz);
        else if (snow)
            SnowPatches(c, hz);
    }

    /// <summary>El mismo sitio, pero ancho: con <paramref name="side"/> unidades más a cada lado y corrido <paramref name="cam"/>.</summary>
    private static Ctx Wider(Ctx c, float side, float cam) => side <= 0
        ? c
        : new Ctx(c.Dl, new Vector2(c.Min.X - ((side + cam) * c.S), c.Min.Y), new Vector2(c.Max.X + ((side - cam) * c.S), c.Max.Y), c.T, Hour);

    /// <summary>Los dos extremos del prado: árboles grandes y matas que lo cierran, con un farolillo colgado.</summary>
    public static void GardenEnds(ImDrawListPtr dl, Vector2 min, Vector2 max, float time, float side, float cam)
    {
        var c = Wider(new Ctx(dl, min, max, time, Hour), side, cam);
        var season = Seasons.Now;
        var leaf = season switch { Season.Spring => Vg.Col(140, 206, 112), Season.Summer => Vg.Col(88, 164, 92), Season.Autumn => Vg.Col(236, 150, 72), _ => Vg.Col(208, 226, 230) };
        var bloom = season switch { Season.Spring => Vg.Col(255, 180, 206), Season.Summer => Vg.Col(255, 226, 120), Season.Autumn => Vg.Col(226, 92, 74), _ => Vg.Col(255, 255, 255) };
        foreach (var end in new[] { -1, 1 })
        {
            var x = end < 0 ? 0f : c.W;
            if (!c.Vg.Sees(x, 220, 130))
                continue;
            float In(float d) => x - (end * d);
            Tree(c, In(4), 178, 74, leaf, Vg.Col(140, 98, 76));
            Bush(c, In(26), 186, 12, leaf, bloom);
            Bush(c, In(6), 204, 15, Vg.Darken(leaf, 0.08f), bloom);
            Bush(c, In(-2), 272, 16, leaf, bloom);
            Bush(c, In(8), 300, 13, Vg.Lighten(leaf, 0.1f), bloom);
            Bush(c, In(0), 328, 18, Vg.Darken(leaf, 0.06f), bloom);

            // Un farolillo de papel que se mece en la rama.
            var v = Stand(c, In(27), 138);
            var sway = MathF.Sin((time * 1.2f) + end) * 0.12f;
            v = v.At(Vector2.Zero, sway);
            v.Line(0, -10, 0, 4, Vg.Col(110, 80, 70), 1);
            Craft.Round(v, -5.4f, 4, 5.4f, 15, 4.6f, Vg.Mix(Vg.Col(255, 176, 120), Vg.Col(255, 222, 140), c.Night), Craft.L, 1.2f);
            foreach (var k in new[] { -2.4f, 0, 2.4f })
                v.Line(k, 4.6f, k, 14.4f, Vg.Col(226, 120, 86, 160), 0.7f);
            Craft.Round(v, -3.2f, 2.8f, 3.2f, 4.6f, 0.8f, Vg.Col(150, 88, 70), Craft.L, 0.8f);
            Craft.Round(v, -3.2f, 14.4f, 3.2f, 16, 0.8f, Vg.Col(150, 88, 70), Craft.L, 0.8f);
            AddLight(v.P(0, 9.6f), 5 * v.Scale, Vg.Col(255, 206, 130));
        }
    }

    /// <summary>Senderito que baja de la puerta de la casa y se pierde tras la valla.</summary>
    private static void GardenTrail(Ctx c, float x, float hz)
    {
        var dirt = Vg.Col(218, 184, 134);
        c.Vg.Poly(new Vector2[] { new(x - 3.4f, hz - 1), new(x + 3.4f, hz - 1), new(x + 6, hz + 6), new(x - 6, hz + 6) }, dirt);
        c.Vg.Poly(new Vector2[] { new(x - 6, hz + 6), new(x + 6, hz + 6), new(x + 2, hz + 18), new(x - 14, hz + 18) }, dirt);
        for (var i = 0; i < 6; i++)
            Orb(c.Vg, x - 1 - (i % 2 * 3) + (Rnd(i, 311) * 4) - (i * 0.8f), hz + 1.6f + (i * 2.8f), 2 + (i * 0.16f), 1 + (i * 0.1f), Vg.Col(212, 206, 204), 0.7f);
    }

    /// <summary>Hojas secas por la hierba.</summary>
    private static void FallenLeaves(Ctx c, float hz)
    {
        Span<uint> cols = [Vg.Col(240, 148, 66), Vg.Col(222, 96, 70), Vg.Col(248, 206, 96), Vg.Col(186, 114, 74)];
        for (var i = 0; i < (int)(c.W / 14); i++)
        {
            var k = Rnd(i, 322);
            var v = c.Vg.At(new Vector2(Rnd(i, 321) * c.W, hz + 6 + (k * (H - hz - 10))), Rnd(i, 323) * 6, 0.7f + (k * 0.5f));
            MogPainter.Feather(v, new Vector2(-3.4f, 0), new Vector2(3.4f, 0), 2, cols[i % 4], Vg.Darken(cols[i % 4], 0.4f), 0.7f, Vg.Darken(cols[i % 4], 0.3f));
        }
    }

    /// <summary>Manchas de nieve sobre la hierba, con su sombra azulada.</summary>
    private static void SnowPatches(Ctx c, float hz)
    {
        for (var i = 0; i < (int)(c.W / 24); i++)
        {
            var k = Rnd(i, 332);
            var (x, y) = (Rnd(i, 331) * c.W, hz + 5 + (k * (H - hz - 8)));
            var r = (13 + (Rnd(i, 333) * 20)) * (0.7f + (k * 0.5f));
            c.Vg.Ellipse(x, y + 1.4f, r, r * 0.2f, Vg.Col(150, 186, 206, 150));
            c.Vg.Ellipse(x, y, r, r * 0.19f, Vg.Col(246, 251, 255));
            c.Vg.Ellipse(x + (r * 0.5f), y - (r * 0.06f), r * 0.6f, r * 0.15f, Vg.Col(246, 251, 255));
        }

        for (var i = 0; i < (int)(c.W / 28); i++)
        {
            var tw = MathF.Max(0, MathF.Sin((c.T * 1.8f) + (i * 1.9f)));
            c.Vg.Circle(Rnd(i, 341) * c.W, hz + 8 + (Rnd(i, 342) * (H - hz - 12)), 0.9f * tw, Craft.White);
        }
    }
}
