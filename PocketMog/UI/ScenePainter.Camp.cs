using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>La hoguera de la playa: la de la calle, con sus troncos, y la escena de noche con el fuego, las nubes de azúcar y las estrellas.</summary>
public static partial class ScenePainter
{
    private const float CampSea = 128;
    private const float CampShore = 184;

    /// <summary>El cielo, el mar de noche y la arena.</summary>
    public static void CampScene(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining, float glow)
    {
        Lights.Clear();
        Lanterns.Clear();
        wideHouse = false;
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        var grey = raining ? 0.5f : 0;
        Sky(c, Vg.Mix(Vg.Col(86, 120, 200), Vg.Col(96, 108, 150), grey), Vg.Mix(Vg.Col(240, 190, 170), Vg.Col(160, 168, 192), grey), CampSea + 2, grey);

        // La Vía Láctea y, si llueve, nubes bajas.
        if (raining)
        {
            Clouds(c, 26, Vg.Col(120, 128, 160, 220));
        }
        else
        {
            for (var i = 0; i < 16; i++)
            {
                var k = i / 15f;
                v.Soft(c.W * (0.08f + (k * 0.8f)), 100 - (k * 84) + (MathF.Sin(i * 1.7f) * 6), 46, 17, i % 2 == 0 ? Vg.Col(150, 150, 230) : Vg.Col(206, 160, 214), 0.13f * c.Night);
            }
        }

        Isles(c, CampSea + 1, Vg.Col(84, 120, 130));
        Sea(c, CampSea, CampShore + 6, Vg.Col(56, 120, 176));

        // El faro del puerto, a lo lejos, con su haz que barre el mar.
        var f = Stand(c, c.W * 0.93f, CampSea + 5, 0.9f);
        f.Fan(new Vector2(0, 0), Craft.Soft(new(-22, 4), new(-13, -5), new(4, -8), new(18, -3), new(24, 4)), Vg.Col(74, 84, 104));
        f.Poly(new Vector2[] { new(-4.4f, -5), new(4.4f, -5), new(3, -31), new(-3, -31) }, Vg.Col(240, 236, 236), Craft.L, 1.1f);
        foreach (var y in new[] { -12f, -21f })
            f.Rect(-4, y, 4, y + 4.6f, Vg.Col(214, 84, 84));
        Craft.Round(f, -3.4f, -38, 3.4f, -31, 1, Vg.Col(255, 236, 160), Craft.L, 1);
        f.Tri(-4.6f, -38, 4.6f, -38, 0, -43, Vg.Col(196, 74, 80), Craft.L, 1);
        var turn = MathF.Sin(t * 0.5f);
        var beam = Vg.Col(255, 244, 190, (int)(120 * (0.35f + (0.65f * c.Night))));
        f.Veil(new Vector2(0, -36), new Vector2(0, -33), new Vector2(-170 * turn, -20), new Vector2(-170 * turn, -56), beam, beam, beam & 0x00FFFFFF, beam & 0x00FFFFFF);
        AddLight(f.P(0, -34.6f), 5 * f.Scale, Vg.Col(255, 240, 170));

        // La barca, fondeada, con su farolito.
        var boat = v.At(new Vector2(c.W * 0.2f, 152 + (MathF.Sin(t * 0.9f) * 1.3f)), MathF.Sin(t * 0.7f) * 0.03f);
        boat.Ellipse(0, 7, 30, 3, Vg.Col(10, 20, 50, 90));
        boat.Fan(new Vector2(0, 0), Craft.Soft(new(-27, -5), new(27, -7), new(19, 7), new(-19, 7)), Vg.Col(150, 92, 70), Craft.L, 1.5f);
        boat.Line(-24, -1, 23, -2, Vg.Col(238, 204, 148), 1.8f);
        boat.Line(0, -5, 0, -34, Craft.L, 3);
        boat.Line(0, -5, 0, -34, Vg.Col(190, 138, 96), 1.6f);
        boat.Fan(new Vector2(6, -20), Craft.Soft(new(1.6f, -33), new(18, -14), new(1.6f, -9)), Vg.Col(226, 222, 236), Craft.L, 1.2f);
        AddLight(boat.P(-22, -9), 4.4f * c.S, Warm);
        boat.Circle(-22, -9, 2.4f, Vg.Col(255, 226, 140), Craft.L, 0.9f);

        // La arena, con la franja mojada, las huellas y las ondas del viento.
        Strip(c, x => CampShore + (MathF.Sin((x * 0.02f) + 1) * 4), H, Sand, Vg.Lighten(Sand, 0.4f), 1.2f);
        for (var x = -6f; x < c.W + 8; x += 8)
            v.Circle(x, CampShore + (MathF.Sin((x * 0.02f) + 1) * 4) + (MathF.Sin((t * 0.8f) + (x * 0.05f)) * 2), 3.4f + MathF.Sin((x * 0.8f) + (t * 1.6f)), Craft.White);
        c.Grad(230, H, Vg.WithAlpha(Sand, 0), Vg.WithAlpha(Vg.Darken(Sand, 0.24f), 0.9f));
        for (var i = 0; i < 60; i++)
            v.Circle(Rnd(i, 431) * c.W, CampShore + 14 + (Rnd(i, 432) * 130), 0.8f + (Rnd(i, 433) * 0.8f), i % 3 == 0 ? Vg.Col(255, 246, 214) : Vg.Darken(Sand, 0.24f));
        for (var i = 0; i < 10; i++)
        {
            var (x, y) = (Rnd(i, 434) * c.W, 206 + (Rnd(i, 435) * 118));
            v.Curve(x - 18, y, x, y - 3.4f, x + 18, y, Vg.WithAlpha(Vg.Darken(Sand, 0.24f), 0.5f), 1.4f);
        }

        // Palmeras a los lados, con farolillos de papel.
        GreatPalm(c, c.W * 0.05f, 224, 158, 1);
        GreatPalm(c, c.W * 0.965f, 232, 150, -1);
        var (a, b) = (new Vector2(c.W * 0.1f, 92), new Vector2(c.W * 0.92f, 102));
        var low = new Vector2(c.W / 2, 146);
        v.Curve(a.X, a.Y, low.X, low.Y, b.X, b.Y, Vg.Col(84, 64, 70), 1.4f);
        for (var i = 1; i < 8; i++)
        {
            var k = i / 8f;
            var p = (((1 - k) * (1 - k)) * a) + ((2 * k * (1 - k)) * low) + ((k * k) * b);
            var g = v.At(p, MathF.Sin((t * 1.2f) + i) * 0.13f);
            var col = (i % 3) switch { 0 => Vg.Col(255, 178, 110), 1 => Vg.Col(255, 128, 126), _ => Vg.Col(255, 220, 130) };
            g.Line(0, 0, 0, 3, Vg.Col(84, 64, 70), 1);
            Craft.Round(g, -6, 3, 6, 14, 5, Vg.Lighten(col, 0.16f), Craft.L, 1.2f);
            foreach (var x in new[] { -2.8f, 0, 2.8f })
                g.Line(x, 4, x, 13, Vg.WithAlpha(Vg.Darken(col, 0.3f), 0.6f), 0.8f);
            Craft.Round(g, -3.2f, 1.8f, 3.2f, 3.8f, 0.8f, Vg.Col(120, 76, 66));
            Craft.Round(g, -3.2f, 13.4f, 3.2f, 15.2f, 0.8f, Vg.Col(120, 76, 66));
            AddLight(g.P(0, 8.6f), 7 * c.S, col);
        }

        // Conchas y una estrella de mar.
        Starfish(c, c.W * 0.16f, 312, Vg.Col(246, 134, 104));
        Trinket(v.At(new Vector2(c.W * 0.86f, 316), 0.3f), 6, 0, Vg.Col(255, 204, 196));
        Trinket(v.At(new Vector2(c.W * 0.4f, 320), -0.4f), 5, 1, Vg.Col(255, 170, 120));
        SealLights(dl);
        Lighting(dl, min, max, "camp", t);

        // La lumbre, que ilumina la arena de alrededor.
        if (glow > 0.01f)
        {
            var beat = glow * (0.94f + (0.06f * MathF.Sin(t * 9)) + (0.03f * MathF.Sin(t * 23)));
            v.Soft(c.W / 2, 272, 250, 92, Vg.Col(255, 168, 84), 0.62f * beat);
            v.Soft(c.W / 2, 276, 120, 44, Vg.Col(255, 226, 150), 0.6f * beat);
            v.Soft(c.W / 2, 214, 190, 120, Vg.Col(255, 140, 70), 0.24f * beat);
        }
    }

    /// <summary>Un tronco para sentarse.</summary>
    internal static void CampLog(Vg v, float half)
    {
        v.Ellipse(3, 6, half + 6, 6, Vg.Col(70, 44, 40, 90));
        Craft.Wood(v, -half, -11, half, 5, Vg.Col(156, 108, 74), 6, false, 1.7f);
        v.Ellipse(-half + 1, -3, 5.4f, 8, Vg.Col(232, 192, 140), Craft.L, 1.5f);
        v.Ellipse(-half + 1, -3, 3.4f, 5.4f, 0, Vg.Col(176, 122, 80), 1);
        v.Ellipse(-half + 1, -3, 1.4f, 2.4f, 0, Vg.Col(176, 122, 80), 1);
        v.Ellipse(half * 0.4f, -9.4f, 9, 2.2f, Vg.Col(122, 160, 92));
    }

    private static readonly (float X, float Y, float R)[] PitStones =
    {
        (-31, -2, 9), (-23, -8, 7.6f), (-9, -11, 7), (7, -11, 7.4f), (21, -9, 7.4f), (31, -3, 8.6f), (29, 5, 9.4f), (16, 10, 10), (0, 12, 10.4f), (-16, 10, 9.8f), (-28, 5, 9.6f),
    };

    private static void PitStone(Vg v, int i)
    {
        var (x, y, r) = PitStones[i];
        var col = Vg.Mix(Vg.Col(146, 140, 152), Vg.Col(194, 182, 176), Rnd(i, 441));
        Orb(v, x, y, r, r * 0.7f, col, 1.5f);
        v.Curve(x - (r * 0.5f), y - (r * 0.3f), x - (r * 0.1f), y - (r * 0.62f), x + (r * 0.4f), y - (r * 0.44f), Vg.Col(255, 255, 255, 130), 1.6f);
    }

    /// <summary>El círculo de piedras con la leña. <paramref name="logs"/>: ramas echadas; <paramref name="fire"/>: lo viva que está la llama (0: apagada).</summary>
    internal static void CampPit(Vg v, float logs, float fire, float t)
    {
        v.Ellipse(1, 7, 45, 13, Vg.Col(70, 44, 40, 90));
        v.Ellipse(0, 0, 31, 10, Vg.Col(72, 58, 64));
        v.Ellipse(0, 1, 24, 7, Vg.Col(98, 82, 86));
        for (var i = 0; i < 6; i++)
            PitStone(v, i);
        if (fire > 0.01f)
        {
            // Las brasas.
            for (var i = 0; i < 9; i++)
                v.Ellipse(-17 + (i * 4.3f), 2 - (i % 3 * 2.2f), 3.4f, 2.2f, Vg.Mix(Vg.Col(150, 54, 44), Vg.Col(255, 178, 76), 0.5f + (0.5f * MathF.Sin((t * 3) + (i * 1.9f)))));
        }

        for (var i = 0; i < (int)MathF.Ceiling(logs); i++)
        {
            var (x, turn) = i switch { 0 => (-7f, 0.5f), 1 => (8f, -0.52f), 2 => (0f, 0.05f), _ => (0f, 1.2f) };
            CampBranch(v.At(new Vector2(x, -2 - (i * 1.6f)), turn), i);
        }

        if (fire > 0.01f)
        {
            v.Soft(0, -26 * fire, 66 * fire, 60 * fire, Vg.Col(255, 150, 60), 0.5f + (0.06f * MathF.Sin(t * 9)), 0.1f);
            Craft.Flame(v, -13, 0, 13 * fire, 38 * fire, t, 1);
            Craft.Flame(v, 14, 0, 12 * fire, 34 * fire, t, 2.2f);
            Craft.Flame(v, -5, 1, 17 * fire, 58 * fire, t, 3.1f);
            Craft.Flame(v, 6, 2, 17 * fire, 66 * fire, t, 4.4f);
            Craft.Flame(v, 0, 3, 19 * fire, 48 * fire, t, 5.7f);
            for (var i = 0; i < 14; i++)
            {
                var k = ((t * (0.3f + (Rnd(i, 442) * 0.16f))) + Rnd(i, 443)) % 1;
                v.Circle((MathF.Sin((k * 7) + (i * 2)) * (8 + (k * 26))) + ((Rnd(i, 444) - 0.5f) * 16), -30 - (k * 128 * fire), 2.1f * (1 - (k * 0.7f)), Vg.Mix(Vg.Col(255, 236, 150, (int)(255 * (1 - k))), Vg.Col(255, 120, 60, (int)(255 * (1 - k))), k));
            }
        }

        for (var i = 6; i < PitStones.Length; i++)
            PitStone(v, i);
    }

    /// <summary>Una rama para echar al fuego.</summary>
    internal static void CampBranch(Vg v, int seed)
    {
        var col = seed % 2 == 0 ? Vg.Col(148, 98, 66) : Vg.Col(124, 80, 60);
        v.Curve(2, -1, 6, -8, 13, -10, Craft.L, 4.4f);
        v.Curve(2, -1, 6, -8, 13, -10, col, 2.6f);
        Craft.Wood(v, -25, -4, 25, 4, col, 3.4f, false, 1.6f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Ellipse(s * 24, 0, 2.8f, 4, Vg.Col(232, 190, 138), Craft.L, 1.2f);
            v.Ellipse(s * 24, 0, 1.2f, 1.8f, 0, Vg.Col(176, 122, 80), 0.8f);
        }
    }

    /// <summary>De blanca a dorada, marrón y negra.</summary>
    internal static uint MarshColor(float toast) => toast < 0.5f ? Vg.Mix(Vg.Col(255, 252, 248), Vg.Col(255, 234, 196), toast * 2)
        : toast < 0.84f ? Vg.Mix(Vg.Col(255, 234, 196), Vg.Col(238, 172, 88), (toast - 0.5f) / 0.34f)
        : toast < 1.15f ? Vg.Mix(Vg.Col(238, 172, 88), Vg.Col(132, 76, 46), (toast - 0.84f) / 0.31f)
        : Vg.Col(58, 44, 50);

    /// <summary>El palo con su nube de azúcar, desde la mano hasta <paramref name="tip"/>. <paramref name="melt"/>: lo que se ha derretido.</summary>
    internal static void MarshStick(Vg v, Vector2 hand, Vector2 tip, float toast, float t, bool eaten = false, float scale = 1)
    {
        var dir = Vector2.Normalize(tip - hand);
        var tail = hand - (dir * 13 * scale);
        v.Line(tail.X, tail.Y, tip.X, tip.Y, Craft.L, 4 * scale);
        v.Line(tail.X, tail.Y, tip.X, tip.Y, Vg.Col(186, 132, 88), 2.2f * scale);
        v.Line(tail.X, tail.Y - (0.6f * scale), tip.X, tip.Y - (0.6f * scale), Vg.Col(232, 188, 136, 200), 0.8f * scale);
        if (eaten)
            return;
        var m = v.At(tip - (dir * 7 * scale), MathF.Atan2(dir.Y, dir.X), scale);
        Marshmallow(m, toast, t);
    }

    /// <summary>La nube de azúcar, tumbada a lo largo del palo.</summary>
    internal static void Marshmallow(Vg v, float toast, float t)
    {
        var col = MarshColor(toast);
        var fat = 1 + (0.12f * Math.Clamp(toast, 0, 1));
        var sag = Math.Clamp(toast - 0.55f, 0, 0.6f) * 5;
        v.Fan(Vector2.Zero, Craft.Soft(new(-10, -7.4f * fat), new(0, -8.4f * fat), new(10, -7.4f * fat), new(11.4f, 0), new(10, 7.4f * fat), new(2, (8.4f * fat) + sag), new(-10, 7.4f * fat), new(-11.4f, 0)), col, toast >= 1.15f ? Vg.Col(24, 18, 24) : Craft.L, 1.7f);
        v.Ellipse(10, 0, 2.6f, 6.6f * fat, Vg.Lighten(col, 0.24f), Vg.WithAlpha(Craft.L, 0.55f), 1);
        v.Curve(-7, -5 * fat, -1, -6.6f * fat, 6, -5.4f * fat, Vg.WithAlpha(Craft.White, toast >= 1.15f ? 0.25f : 0.85f), 2);
        if (toast is > 0.55f and < 1.15f)
        {
            // Las manchas tostadas.
            foreach (var (x, y, r) in new[] { (-5f, 2f, 3f), (2f, 4f, 3.4f), (4f, -1f, 2.2f), (-2f, -2f, 1.8f) })
                v.Ellipse(x, y, r, r * 0.7f, Vg.WithAlpha(Vg.Darken(col, 0.3f), Math.Clamp((toast - 0.55f) * 2.4f, 0, 0.7f)));
        }

        if (toast >= 1.15f)
        {
            for (var i = 0; i < 4; i++)
                v.Circle(-6 + (i * 4), (i % 2 * 5) - 2, 1.2f, Vg.Mix(Vg.Col(120, 40, 34), Vg.Col(255, 150, 70), 0.5f + (0.5f * MathF.Sin((t * 6) + i))));
        }
    }

    /// <summary>Lo de delante y la lluvia fina, si la hay.</summary>
    public static void CampFront(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, bool raining, float glow)
    {
        var c = new Ctx(dl, min, max, t, Hour);
        var v = c.Vg;
        foreach (var (x, y) in new[] { (12f, 336f), (44f, 341f), (c.W - 14, 336f), (c.W - 52, 341f) })
        {
            for (var i = -4; i <= 4; i++)
            {
                var sway = MathF.Sin((t * 1.4f) + x + (i * 0.4f)) * 3;
                v.Curve(x + (i * 2.4f), y, x + (i * 4), y - 20, x + (i * 7.4f) + sway, y - 36 + (MathF.Abs(i) * 3), i % 2 == 0 ? Vg.Col(52, 84, 84) : Vg.Col(72, 108, 96), 2.8f);
            }
        }

        if (raining)
        {
            for (var i = 0; i < 60; i++)
            {
                var x = ((i * 61) + (Rnd(i, 351) * 20)) % c.W;
                var y = (((t * (330 + (i % 5 * 40))) + (i * 53)) % (H + 30)) - 20;
                v.Line(x, y, x - 2, y + 9, Vg.Col(206, 220, 246, 90), 1);
            }
        }

        // Los bordes se quedan en penumbra: lo que se ve bien es lo que está junto al fuego.
        var dim = Vg.Col(12, 12, 44, (int)(110 * Math.Clamp(glow + 0.25f, 0, 1) * c.Night));
        var none = dim & 0x00FFFFFF;
        dl.AddRectFilledMultiColor(min, new Vector2(min.X + (c.W * 0.2f * c.S), max.Y), dim, none, none, dim);
        dl.AddRectFilledMultiColor(new Vector2(max.X - (c.W * 0.2f * c.S), min.Y), max, none, dim, dim, none);
        dl.AddRectFilledMultiColor(new Vector2(min.X, max.Y - (34 * c.S)), max, none, none, dim, dim);
    }

    /// <summary>La hoguera en la calle, entre la hamaca y el embarcadero. <paramref name="lit"/>: de 0 a 1, si ya se ha encendido hoy y es de noche.</summary>
    public static void StreetCamp(ImDrawListPtr dl, TownCam cam, Vector2 at, float lit, bool ready, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        foreach (var s in new[] { -1, 1 })
            CampLog(v.At(new Vector2(s * 62, -5), s * 0.1f), 22);
        var pit = v.At(Vector2.Zero, 0, 0.8f);
        CampPit(pit, 3, lit * 0.62f, t);
        if (lit <= 0.01f)
        {
            // Las nubes de azúcar, esperando en su bote.
            var j = v.At(new Vector2(39, -13), 0, 0.72f);
            Craft.Round(j, -9, -20, 9, 0, 3, Vg.Col(226, 244, 250, 215), Craft.L, 1.6f);
            foreach (var (x, y, a) in new[] { (-3f, -4f, 0.2f), (4f, -8f, -0.5f), (-2f, -13f, 0.7f) })
                Craft.Round(j.At(new Vector2(x, y), a), -4, -3, 4, 3, 2, x > 0 ? Vg.Col(255, 208, 220) : Craft.White, Vg.Col(190, 160, 170), 0.9f);
            Craft.Block(j, -8, -24, 8, -19, 1.4f, Vg.Col(236, 108, 104), 1.4f);
            j.Line(-6, -16, -6, -5, Craft.White, 1.4f);
            if (ready)
            {
                for (var i = 0; i < 4; i++)
                {
                    var k = ((t * 0.45f) + (i * 0.25f)) % 1;
                    v.Star(-14 + (i * 9), -12 - (k * 34), 3.4f * MathF.Sin(k * MathF.PI), Vg.Col(255, 220, 120), t + i);
                }
            }
        }

        SealLights(dl);
    }

    /// <summary>
    /// La lumbre de la hoguera de la playa, después de la noche: calienta la arena de alrededor.
    /// <paramref name="clear"/>: 0 si alguien está delante de las llamas (se ven detrás, sin repintarlas encima), 1 si no hay nadie.
    /// </summary>
    public static void StreetCampGlow(ImDrawListPtr dl, TownCam cam, Vector2 at, float clear, float t)
    {
        var c = Ground(dl, cam, t);
        if (c.Night < 0.05f)
            return;
        var v = Stand(c, at.X, at.Y);
        var beat = c.Night * (0.94f + (0.06f * MathF.Sin(t * 9)) + (0.03f * MathF.Sin(t * 23)));
        v.Soft(0, 4, 190, 84, Vg.Col(255, 160, 80), 0.46f * beat);
        v.Soft(0, 2, 92, 42, Vg.Col(255, 216, 140), 0.5f * beat);
        if (clear <= 0.01f)
            return;
        var fire = 0.5f * clear;
        var pit = v.At(Vector2.Zero, 0, 0.8f);
        pit.Soft(0, -26 * fire, 66 * fire, 60 * fire, Vg.Col(255, 150, 60), 0.6f * clear, 0.1f);
        Craft.Flame(pit, -13, 0, 13 * fire, 38 * fire, t, 1);
        Craft.Flame(pit, 14, 0, 12 * fire, 34 * fire, t, 2.2f);
        Craft.Flame(pit, -5, 1, 17 * fire, 58 * fire, t, 3.1f);
        Craft.Flame(pit, 6, 2, 17 * fire, 66 * fire, t, 4.4f);
        Craft.Flame(pit, 0, 3, 19 * fire, 48 * fire, t, 5.7f);
        for (var i = 0; i < 9; i++)
        {
            var k = ((t * (0.3f + (Rnd(i, 442) * 0.16f))) + Rnd(i, 443)) % 1;
            pit.Circle((MathF.Sin((k * 7) + (i * 2)) * (6 + (k * 20))) + ((Rnd(i, 444) - 0.5f) * 14), -24 - (k * 74), 2 * (1 - (k * 0.7f)), Vg.Col(255, 196, 110, (int)(255 * (1 - k) * clear)));
        }

        for (var i = 6; i < PitStones.Length; i++)
            PitStone(pit, i);
    }
}
