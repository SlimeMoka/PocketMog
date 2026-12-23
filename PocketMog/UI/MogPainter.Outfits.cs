using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>Los trajes del moogle.</summary>
public static partial class MogPainter
{
    private static readonly uint Snow = Vg.Col(252, 251, 247);
    private static readonly uint Leather = Vg.Col(140, 92, 56);
    private static readonly uint Brass = Vg.Col(246, 206, 96);

    /// <summary>Flor de cinco pétalos.</summary>
    internal static void Blossom(Vg v, float x, float y, float r, uint petal, uint heart, uint line, float rot = 0)
    {
        if (v.Rich && Vg.Fine && r * v.Scale > 9)
        {
            var edge = Vg.Mix(line, Vg.Darken(petal, 0.6f), 0.55f);
            var core = Vg.Mix(Vg.Darken(petal, 0.26f), Vg.Darken(heart, 0.2f), 0.4f);
            v.Soft(x + (r * 0.14f), y + (r * 0.3f), r * 1.3f, r * 1.2f, Vg.Col(50, 26, 56), 0.24f, 0.3f);
            for (var i = 0; i < 5; i++)
            {
                var p = v.At(new Vector2(x, y), rot + (i * MathF.Tau / 5));
                Span<Vector2> q = stackalloc Vector2[13];
                for (var j = 0; j < 13; j++)
                {
                    var k = j / 12f;
                    var w = MathF.Sin(MathF.Pow(k, 1) * MathF.PI);
                    var a = (k - 0.5f) * 1.34f;
                    var len = r * (0.34f + (0.74f * MathF.Pow(w, 0.55f)) - (MathF.Abs(k - 0.5f) < 0.05f ? 0.09f : 0));
                    q[j] = new Vector2(MathF.Sin(a) * len, -MathF.Cos(a) * len);
                }

                p.Fan(new Vector2(0, -r * 0.62f), q, petal, edge, MathF.Max(0.5f, r * 0.13f));
                p.Soft(0, -r * 0.36f, r * 0.26f, r * 0.34f, core, 0.6f);
                p.Soft(-r * 0.12f, -r * 0.82f, r * 0.26f, r * 0.17f, Vg.Lighten(petal, 0.8f), 0.7f);
                foreach (var s in stackalloc[] { -0.14f, 0f, 0.14f })
                    p.Stroke(s * r * 0.5f, -r * 0.3f, s * r, -r * 0.5f, s * r * 1.2f, -r * (0.78f - MathF.Abs(s)), Vg.WithAlpha(core, 0.6f), r * 0.05f, 0.1f);
            }

            v.Circle(x, y, r * 0.3f, heart, Vg.Mix(line, Vg.Darken(heart, 0.5f), 0.6f), MathF.Max(0.4f, r * 0.1f));
            for (var i = 0; i < 7; i++)
            {
                var (s, c) = MathF.SinCos(rot + (i * 2.4f));
                v.Circle(x + (c * r * 0.16f), y + (s * r * 0.16f), r * 0.055f, i % 2 == 0 ? Vg.Lighten(heart, 0.6f) : Vg.Darken(heart, 0.24f));
            }

            return;
        }

        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < 5; i++)
            {
                var (sin, cos) = MathF.SinCos(rot + (i * MathF.Tau / 5) - 1.57f);
                if (pass == 0)
                    v.Circle(x + (cos * r * 0.62f), y + (sin * r * 0.62f), r * 0.56f, line);
                else
                    v.Circle(x + (cos * r * 0.6f), y + (sin * r * 0.6f), r * 0.44f, petal);
            }
        }

        v.Circle(x, y, r * 0.34f, Vg.Darken(heart, 0.12f));
        v.Circle(x - (r * 0.06f), y - (r * 0.08f), r * 0.23f, heart);
    }

    /// <summary>La manga que le toca por la ropa que lleva.</summary>
    private static Sleeve SleeveOf(MogLook look)
    {
        if (look.AdvBody is { } gear)
            return AdventureGear.SleeveOf(gear.Base, gear.Rarity);
        return look.Outfit switch
        {
            "outfit_sweater" => new(Vg.Col(92, 154, 216), Vg.Col(66, 120, 184)),
            "outfit_pajamas" => new(Vg.Col(176, 206, 252), Snow),
            "outfit_raincoat" => new(Vg.Col(252, 214, 68), Vg.Col(240, 188, 40)),
            "outfit_mage" => new(Vg.Col(102, 70, 168), Brass),
            "outfit_knight" => new(Vg.Col(200, 206, 222), Vg.Col(150, 156, 176), false),
            "outfit_tuxedo" => new(Vg.Col(52, 50, 64), Snow),
            "outfit_hoodie" => new(Vg.Col(244, 148, 168), Vg.Col(222, 116, 142)),
            "outfit_sailor" => new(Snow, Vg.Col(56, 88, 170), false),
            "outfit_dress" => new(Vg.Col(182, 134, 230), Vg.Col(246, 230, 255), false),
            "outfit_kimono" => new(Vg.Col(208, 66, 88), Vg.Col(252, 244, 236)),
            "outfit_courier" => new(Vg.Col(208, 58, 56), Brass),
            "outfit_bard" => new(Vg.Col(250, 240, 214), Vg.Col(86, 156, 84)),
            "outfit_blackrobe" => new(Vg.Col(52, 52, 88), Brass),
            "outfit_chef" => new(Snow, Vg.Col(232, 232, 238)),
            "outfit_witch" => new(Vg.Col(84, 50, 118), Vg.Col(244, 156, 58)),
            "outfit_gardener" => new(Vg.Col(246, 234, 208), Vg.Col(222, 200, 160), false),
            "outfit_coat" => new(Vg.Col(158, 102, 66), Snow),
            "outfit_samurai" => new(Vg.Col(66, 88, 152), Vg.Col(44, 60, 112)),
            "outfit_pirate" => new(Vg.Col(52, 46, 58), Brass),
            "outfit_chocobo" => new(Vg.Col(254, 220, 92), Vg.Col(246, 190, 56)),
            "outfit_ninja" => new(Vg.Col(62, 62, 76), Vg.Col(150, 44, 56)),
            "outfit_royal" => new(Vg.Col(190, 38, 60), Snow),
            "outfit_angler" => new(Vg.Col(150, 196, 220), Vg.Col(118, 166, 194), false),
            "outfit_raider" => new(Vg.Col(56, 44, 74), Brass, false),
            "outfit_explorer" => new(Vg.Col(180, 146, 96), Vg.Col(148, 116, 72), false),
            "outfit_starrobe" => new(Vg.Col(38, 50, 108), Vg.Col(255, 236, 150)),
            _ => default,
        };
    }

    /// <summary>Ropa: sigue el contorno del cuerpo desde los hombros, así que encaja con cualquier etapa y tipo de cuerpo.</summary>
    private static void DrawOutfit(Vg vg, string outfit, Geo g, uint line, float time)
    {
        if (outfit == "outfit_none")
            return;
        var c = new Cloth(vg, TorsoOf(g), g.HeadY + g.HeadRy - 3, line, time);
        var k = c.K;

        // Cuello cruzado de kimono: dos tiras, la izquierda por encima.
        void Cross(uint col, uint trim, float low)
        {
            c.Piece(col, line, 1, new(0.62f, -0.1f), new(0.34f, -0.1f), new(-0.3f, low), new(-0.08f, low + 0.08f));
            c.Piece(col, line, 1, new(-0.62f, -0.1f), new(-0.34f, -0.1f), new(0.3f, low), new(0.08f, low + 0.08f));
            var (a, b) = (c.P(-0.44f, 0), c.P(0.18f, low));
            vg.Line(a.X, a.Y, b.X, b.Y, trim, 0.9f * k);
        }

        switch (outfit)
        {
            case "npc_apron":
                NeighborPainter.Apron(vg.At(new Vector2(0, g.BodyY + 23)));
                break;
            case "npc_sailor":
                NeighborPainter.PeaCoat(vg.At(new Vector2(0, g.BodyY + 23)));
                break;
            case "npc_vest":
                NeighborPainter.Vest(vg.At(new Vector2(0, g.BodyY + 23)));
                break;
            case "outfit_sweater":
            {
                // Jersey de lana con rayas, canalé y un copo de punto.
                var col = Vg.Col(92, 154, 216);
                c.Body(col, 0.93f);
                foreach (var s in new[] { 0.24f, 0.72f })
                {
                    c.Stripe(s, Snow, 3.2f);
                    c.Stripe(s, Vg.Col(232, 86, 92), 1.1f);
                }

                var knit = Vg.WithAlpha(Vg.Darken(col, 0.26f), 0.8f);
                for (var r = 0; r < 2; r++)
                {
                    for (var i = -4; i <= 4; i++)
                    {
                        var p = c.P((i + (r * 0.5f)) * 0.17f, r == 0 ? 0.38f : 0.6f);
                        vg.Line(p.X - (1.2f * k), p.Y - (1.1f * k), p.X, p.Y, knit, 0.9f * k);
                        vg.Line(p.X + (1.2f * k), p.Y - (1.1f * k), p.X, p.Y, knit, 0.9f * k);
                    }
                }

                var o = c.P(0, 0.49f);
                for (var i = 0; i < 3; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.PI / 3);
                    vg.Line(o.X - (cos * 4 * k), o.Y - (sin * 4 * k), o.X + (cos * 4 * k), o.Y + (sin * 4 * k), Snow, 1.5f * k);
                }

                vg.Circle(o.X, o.Y, 1.5f * k, Snow);
                c.Band(0.84f, 0.97f, Vg.Darken(col, 0.14f), 1.2f);
                for (var i = -5; i <= 5; i++)
                    c.Drop(i * 0.16f, 0.86f, 0.94f, Vg.Darken(col, 0.32f), 0.9f);
                c.Band(-0.02f, 0.12f, Vg.Darken(col, 0.1f), 1.6f);
                for (var i = -5; i <= 5; i++)
                    c.Drop(i * 0.17f, 0.01f, 0.1f, Vg.Darken(col, 0.32f), 0.9f);
                break;
            }

            case "outfit_overalls":
            {
                // Peto vaquero con sus pespuntes, tirantes y bolsillo.
                var col = Vg.Col(84, 118, 182);
                var thread = Vg.Col(250, 206, 120);
                foreach (var side in new[] { -1, 1 })
                    c.Piece(col, line, 1.2f, new(side * 0.66f, -0.15f), new(side * 0.44f, -0.15f), new(side * 0.34f, 0.3f), new(side * 0.54f, 0.3f));
                c.Band(0.46f, 1, col, 0.9f, 1.6f);
                c.Piece(Vg.Lighten(col, 0.05f), line, 1.3f, new(-0.52f, 0.2f), new(0.52f, 0.2f), new(0.62f, 0.6f), new(-0.62f, 0.6f));
                c.Stitch(0.245f, thread, -0.46f, 0.46f, 7);
                c.Stitch(0.56f, thread, -0.94f, 0.94f, 14);
                c.Drop(0, 0.64f, 0.96f, Vg.Darken(col, 0.3f), 1.2f);
                c.StitchDown(0.07f, 0.64f, 0.94f, thread, 5);
                c.Pocket(0, 0.31f, 11, 7.6f, Vg.Darken(col, 0.05f), false);
                var h = c.P(0, 0.42f);
                vg.Heart(h.X, h.Y + (0.6f * k), 1.9f * k, Vg.Col(240, 110, 120));
                foreach (var side in new[] { -1, 1 })
                {
                    c.Button(side * 0.44f, 0.27f, 2.3f, Brass);
                    var p = c.P(side * 0.78f, 0.62f);
                    vg.Curve(p.X, p.Y, p.X - (side * 1 * k), p.Y + (4 * k), p.X - (side * 5 * k), p.Y + (4.4f * k), thread, 0.8f * k);
                }

                break;
            }

            case "outfit_pajamas":
            {
                var col = Vg.Col(176, 206, 252);
                var pipe = Vg.Col(112, 146, 214);
                c.Body(col);
                c.Folds(col);
                foreach (var (u, s, r) in new[] { (-0.6f, 0.34f, 2.4f), (0.56f, 0.3f, 2f), (-0.34f, 0.66f, 2f), (0.42f, 0.68f, 2.5f), (0.72f, 0.54f, 1.6f), (-0.72f, 0.7f, 1.6f) })
                    c.Star(u, s, r, Vg.Col(255, 238, 140), 0.3f + u);
                foreach (var (u, s) in new[] { (-0.34f, 0.42f), (0.3f, 0.5f) })
                {
                    var p = c.P(u, s);
                    vg.Circle(p.X, p.Y, 2.2f * k, Snow);
                    vg.Circle(p.X + (1 * k), p.Y - (0.6f * k), 1.8f * k, col);
                }

                c.Drop(0, 0.1f, 0.96f, pipe, 1.1f);
                foreach (var s in new[] { 0.3f, 0.5f, 0.7f })
                    c.Button(0.07f, s, 1.5f, Snow);
                foreach (var side in new[] { -1, 1 })
                    c.Piece(Snow, line, 1.1f, new(side * 0.02f, 0.02f), new(side * 0.6f, -0.06f), new(side * 0.56f, 0.14f), new(side * 0.2f, 0.24f));
                c.Stripe(0.9f, pipe, 1.1f);
                break;
            }

            case "outfit_raincoat":
            {
                // Chubasquero brillante con las gotas resbalando.
                var col = Vg.Col(252, 214, 68);
                c.Body(col);
                var hem = c.Skirt(0.4f, 1.12f, 4.6f, col, 3);
                c.Hem(hem, Vg.Darken(col, 0.18f), 1);
                foreach (var (u, s0, s1) in new[] { (-0.62f, 0.2f, 0.74f), (-0.5f, 0.26f, 0.5f) })
                    c.Drop(u, s0, s1, Vg.WithAlpha(White, 0.65f), 1.8f);
                c.Drop(0, 0.1f, 1, Vg.Darken(col, 0.34f), 1.2f);
                foreach (var s in new[] { 0.3f, 0.52f, 0.74f })
                {
                    var p = c.P(0, s);
                    vg.Line(p.X - (4 * k), p.Y, p.X + (4 * k), p.Y, Vg.Darken(col, 0.4f), 1.1f * k);
                    foreach (var side in new[] { -1, 1 })
                        vg.Ellipse(p.X + (side * 3.4f * k), p.Y, 1.1f * k, 1.9f * k, Vg.Col(150, 92, 50), line, 0.8f);
                }

                foreach (var side in new[] { -1, 1 })
                    c.Pocket(side * 0.52f, 0.62f, 7.6f, 5.6f, col);
                for (var i = 0; i < 4; i++)
                {
                    var f = ((time * 0.22f) + (i * 0.27f)) % 1;
                    var p = c.P(-0.7f + (i * 0.44f), 0.2f + (f * 0.7f));
                    vg.Ellipse(p.X, p.Y, 1 * k, 1.5f * k, Vg.Col(150, 206, 250, (int)(230 * (1 - f))));
                }

                c.Band(-0.05f, 0.13f, Vg.Darken(col, 0.06f), 2.6f, 1.3f);
                break;
            }

            case "outfit_mage":
            {
                var col = Vg.Col(102, 70, 168);
                c.Body(col);
                var hem = c.Skirt(0.44f, 1.16f, 3.6f, col, 4);
                c.Hem(hem, Brass, 2, 2.4f);
                c.Hem(hem, Vg.Col(255, 240, 190), 0.8f, 5);
                c.Piece(Vg.Col(146, 110, 214), Brass, 1.2f, new(-0.2f, 0.1f), new(0.2f, 0.1f), new(0.26f, 0.98f), new(-0.26f, 0.98f));
                c.Belt(0.42f, Vg.Col(70, 44, 122), 0, 0.12f);
                c.Gem(0, 0.48f, 2.6f, Vg.Col(120, 230, 240), Brass);
                foreach (var (u, s, r) in new[] { (-0.6f, 0.7f, 2.8f), (0.62f, 0.78f, 2.4f), (0.52f, 0.28f, 1.9f), (-0.5f, 0.26f, 1.9f) })
                    c.Star(u, s, r * (0.85f + (0.15f * MathF.Sin((time * 3) + (u * 5)))), Brass, time * 0.4f);
                foreach (var side in new[] { -1, 1 })
                    c.Piece(Vg.Col(146, 110, 214), line, 1.1f, new(0, 0.05f), new(side * 0.72f, -0.08f), new(side * 0.7f, 0.12f), new(side * 0.12f, 0.27f));
                c.Gem(0, 0.17f, 1.8f, Vg.Col(250, 120, 160), Brass);
                break;
            }

            case "outfit_knight":
            {
                var steel = Vg.Col(200, 206, 222);
                var dark = Vg.Col(128, 134, 156);
                c.Body(Vg.Col(120, 126, 146));
                for (var r = 0; r < 3; r++)
                {
                    for (var i = -5; i <= 5; i++)
                    {
                        var p = c.P((i + (r % 2 * 0.5f)) * 0.17f, 0.05f + (r * 0.06f));
                        vg.Arc(p.X, p.Y, 1.6f * k, 1.4f * k, 0.2f, 2.9f, Vg.Col(196, 202, 218), 0.8f * k);
                    }
                }

                c.Piece(steel, line, 1.4f, new(-0.9f, 0.12f), new(-0.3f, 0.2f), new(0.3f, 0.2f), new(0.9f, 0.12f), new(0.96f, 0.6f), new(-0.96f, 0.6f));
                c.Drop(-0.64f, 0.24f, 0.54f, Vg.Col(250, 252, 255), 2.4f);
                c.Stripe(0.27f, dark, 0.9f, -0.86f, 0.86f);
                foreach (var u in new[] { -0.8f, -0.44f, 0.44f, 0.8f })
                    c.Button(u, 0.23f, 0.9f, Vg.Col(240, 226, 170));
                for (var i = -2; i <= 2; i++)
                    c.Piece(i % 2 == 0 ? steel : Vg.Darken(steel, 0.08f), line, 1.1f, new((i * 0.38f) - 0.19f, 0.66f), new((i * 0.38f) + 0.19f, 0.66f), new((i * 0.36f) + 0.15f, 0.93f), new(i * 0.36f, 0.99f), new((i * 0.36f) - 0.15f, 0.93f));
                c.Belt(0.58f, Leather, Brass, 0.12f);

                // Escudo con el pompón en el pecho.
                var o = c.P(0, 0.39f);
                Horn(vg, o + new Vector2(-6 * k, -5.6f * k), o + new Vector2(-6 * k, 3 * k), o + new Vector2(0, 7 * k), o + new Vector2(6 * k, 3 * k), o + new Vector2(6 * k, -5.6f * k), Vg.Col(58, 92, 178), line, 1.2f);
                Horn(vg, o + new Vector2(-4.4f * k, -4.4f * k), o + new Vector2(-4.6f * k, 2 * k), o + new Vector2(0, 5 * k), o + new Vector2(0, 2 * k), o + new Vector2(0, -4.4f * k), Vg.Col(98, 136, 220));
                vg.Line(o.X, o.Y - (0.6f * k), o.X, o.Y + (3.4f * k), Brass, 1.2f * k);
                vg.Circle(o.X, o.Y - (1.6f * k), 2 * k, Vg.Col(236, 76, 70), Brass, 0.9f);
                break;
            }

            case "outfit_tuxedo":
            {
                var col = Vg.Col(52, 50, 64);
                c.Body(col);
                c.Piece(Snow, 0, 1, new(-0.42f, -0.1f), new(0.42f, -0.1f), new(0.05f, 0.74f), new(-0.05f, 0.74f));
                foreach (var side in new[] { -1, 1 })
                {
                    for (var i = 0; i < 2; i++)
                        c.Drop(side * (0.09f + (i * 0.09f)), 0.1f, 0.42f - (i * 0.14f), Vg.Col(212, 212, 224), 0.8f);

                    // Solapas de raso.
                    c.Piece(Vg.Col(84, 80, 102), line, 1.1f, new(side * 0.44f, -0.1f), new(side * 0.8f, 0.04f), new(side * 0.62f, 0.26f), new(side * 0.7f, 0.32f), new(side * 0.05f, 0.72f));
                    c.Drop(side * 0.6f, 0.62f, 0.72f, Vg.Col(96, 92, 116), 3);
                }

                foreach (var s in new[] { 0.36f, 0.5f })
                    c.Button(0, s, 0.95f, Vg.Col(60, 56, 72));
                c.Button(0, 0.8f, 1.6f, Vg.Col(110, 106, 130));
                c.Drop(0, 0.72f, 1, Vg.Col(24, 22, 32), 1.1f);
                var h = c.P(0.66f, 0.42f);
                vg.Poly(new Vector2[] { new(h.X - (2.6f * k), h.Y), new(h.X - (1.6f * k), h.Y - (3.4f * k)), new(h.X, h.Y - (1.8f * k)), new(h.X + (1.2f * k), h.Y - (3.6f * k)), new(h.X + (2.4f * k), h.Y) }, Vg.Col(232, 70, 80), line, 0.8f);
                var o = c.P(0, 0.15f);
                Ribbon(vg, o.X, o.Y, 0.62f * k, Vg.Col(218, 52, 64), line, false);
                break;
            }

            case "outfit_hoodie":
            {
                var col = Vg.Col(244, 148, 168);
                c.Body(col, 0.94f);
                c.Folds(col);
                c.Piece(Vg.Darken(col, 0.06f), line, 1.2f, new(-0.32f, 0.54f), new(0.32f, 0.54f), new(0.56f, 0.82f), new(-0.56f, 0.82f));
                c.Stitch(0.58f, Vg.Col(255, 220, 228), -0.28f, 0.28f, 5);
                var h = c.P(0, 0.4f);
                vg.Heart(h.X, h.Y, 3.4f * k, Snow);
                vg.Heart(h.X, h.Y, 2.2f * k, Vg.Col(236, 84, 118));
                c.Band(0.85f, 0.98f, Vg.Darken(col, 0.12f), 1.2f);
                for (var i = -5; i <= 5; i++)
                    c.Drop(i * 0.15f, 0.87f, 0.95f, Vg.Darken(col, 0.32f), 0.9f);

                // Capucha echada hacia atrás y cordones.
                c.Band(-0.08f, 0.15f, Vg.Lighten(col, 0.08f), 3.2f, 1.4f);
                c.Stripe(0.02f, Vg.Darken(col, 0.24f), 1.6f, -0.8f, 0.8f);
                foreach (var side in new[] { -1, 1 })
                {
                    var (a, b) = (c.P(side * 0.2f, 0.12f), c.P(side * 0.24f, 0.36f));
                    var sway = MathF.Sin((time * 2) + side) * 0.6f;
                    vg.Line(a.X, a.Y, b.X + sway, b.Y, line, 2.2f * k);
                    vg.Line(a.X, a.Y, b.X + sway, b.Y, Snow, 1.2f * k);
                    vg.Ellipse(b.X + sway, b.Y + (0.6f * k), 1.1f * k, 1.7f * k, Brass, line, 0.7f);
                }

                break;
            }

            case "outfit_sailor":
            {
                var navy = Vg.Col(56, 88, 170);
                c.Body(Snow, 0.62f);
                c.Folds(Vg.Col(200, 200, 214));
                var hem = c.Skirt(0.56f, 1.1f, 6.4f, navy, 7);
                c.Hem(hem, Snow, 1.1f, 2.4f);
                c.Band(0.52f, 0.62f, Vg.Darken(navy, 0.1f), 1.3f);
                foreach (var side in new[] { -1, 1 })
                {
                    c.Piece(navy, line, 1.2f, new(0, 0.32f), new(side * 0.3f, -0.05f), new(side * 0.9f, -0.05f), new(side * 0.86f, 0.24f), new(side * 0.4f, 0.3f));
                    var (a, b, d) = (c.P(side * 0.78f, 0.08f), c.P(side * 0.74f, 0.19f), c.P(side * 0.12f, 0.27f));
                    vg.Line(a.X, a.Y, b.X, b.Y, Snow, 0.9f * k);
                    vg.Line(b.X, b.Y, d.X, d.Y, Snow, 0.9f * k);
                }

                var o = c.P(0, 0.32f);
                Ribbon(vg, o.X, o.Y, 0.7f * k, Vg.Col(228, 58, 70), line);
                var m = c.P(0.56f, 0.44f);
                vg.Line(m.X, m.Y - (2 * k), m.X, m.Y + (2 * k), navy, 1 * k);
                vg.Arc(m.X, m.Y, 2 * k, 2.1f * k, 0.3f, 2.84f, navy, 1 * k);
                vg.Circle(m.X, m.Y - (2.5f * k), 0.8f * k, navy);
                break;
            }

            case "outfit_dress":
            {
                var col = Vg.Col(182, 134, 230);
                var lace = Vg.Col(248, 234, 255);
                c.Body(col, 0.6f);
                var under = c.Skirt(0.42f, 1.24f, 2.8f, lace, 8);
                _ = under;
                var hem = c.Skirt(0.4f, 1.18f, 6, col, 6);
                foreach (var p in hem)
                {
                    vg.Circle(p.X * 0.97f, p.Y - (0.6f * k), 1.7f * k, lace);
                    vg.Circle(p.X * 0.97f, p.Y - (0.6f * k), 0.6f * k, col);
                }

                foreach (var (u, s) in new[] { (-0.62f, 0.7f), (0.66f, 0.66f), (-0.24f, 0.8f), (0.3f, 0.82f) })
                    c.Flower(u, s, 2.4f, Vg.Col(255, 212, 236), Brass, u);
                c.Band(0.37f, 0.48f, Vg.Col(140, 92, 198), 1.4f);
                c.Piece(lace, 0, 1, new(-0.24f, 0), new(0.24f, 0), new(0.16f, 0.37f), new(-0.16f, 0.37f));
                foreach (var s in new[] { 0.18f, 0.28f })
                    c.Button(0, s, 1, Vg.Col(255, 190, 224));
                for (var i = -4; i <= 4; i++)
                {
                    var p = c.P(i * 0.19f, 0.05f);
                    vg.Circle(p.X, p.Y, 2.1f * k, lace, Vg.WithAlpha(line, 0.45f), 0.7f);
                }

                var o = c.P(0.4f, 0.44f);
                Ribbon(vg, o.X, o.Y, 0.62f * k, Vg.Col(255, 150, 196), line);
                break;
            }

            case "outfit_kimono":
            {
                var col = Vg.Col(208, 66, 88);
                c.Body(col);
                var hem = c.Skirt(0.5f, 1.02f, 3.6f, col, 2);
                c.Hem(hem, Vg.Col(252, 244, 236), 1.4f);
                c.Drop(0.2f, 0.64f, 1.05f, Vg.Darken(col, 0.34f), 1.1f);
                foreach (var (u, s, r) in new[] { (-0.58f, 0.8f, 3.4f), (0.62f, 0.86f, 3f), (-0.14f, 0.92f, 2.2f), (0.66f, 0.26f, 2.6f), (-0.66f, 0.3f, 2.2f) })
                    c.Flower(u, s, r, Vg.Col(255, 206, 220), Brass, u * 3);
                Cross(Vg.Col(252, 244, 236), Vg.Col(232, 178, 190), 0.42f);
                c.Band(0.42f, 0.66f, Vg.Col(250, 206, 92), 1.6f, 1.3f);
                c.Stripe(0.47f, Vg.Col(222, 160, 50), 0.9f);
                c.Stripe(0.62f, Vg.Col(222, 160, 50), 0.9f);
                foreach (var u in new[] { -0.6f, -0.32f, 0.32f, 0.6f })
                    c.Flower(u, 0.545f, 1.5f, Vg.Col(240, 130, 90), Vg.Col(255, 244, 200));
                c.Stripe(0.545f, Vg.Col(70, 150, 150), 1.6f);
                c.Knot(0, 0.55f, Vg.Col(70, 150, 150), 6);
                break;
            }

            case "outfit_courier":
            {
                // Uniforme de cartero, con el sobre alado en el pecho.
                var col = Vg.Col(208, 58, 56);
                c.Body(col);
                c.Folds(col);
                c.Drop(0, 0.1f, 1, Vg.Darken(col, 0.34f), 1.2f);
                c.Stripe(0.92f, Brass, 1.6f);
                foreach (var s in new[] { 0.34f, 0.5f, 0.82f })
                    c.Button(-0.12f, s, 1.6f, Brass);
                foreach (var side in new[] { -1, 1 })
                    c.Piece(Vg.Col(54, 60, 110), line, 1.1f, new(0, 0.08f), new(side * 0.66f, -0.08f), new(side * 0.62f, 0.12f), new(side * 0.18f, 0.24f));
                c.Belt(0.62f, Leather, Brass);
                var o = c.P(0.5f, 0.4f);
                foreach (var side in new[] { -1, 1 })
                    Feather(vg, o, o + new Vector2(side * 6.4f * k, -2.6f * k), 2 * k, Snow, line, 0.7f);
                vg.Rect(o.X - (3.2f * k), o.Y - (2 * k), o.X + (3.2f * k), o.Y + (2.4f * k), Vg.Col(255, 246, 222), line, 0.9f);
                vg.Line(o.X - (3 * k), o.Y - (1.8f * k), o.X, o.Y + (0.6f * k), line, 0.7f);
                vg.Line(o.X + (3 * k), o.Y - (1.8f * k), o.X, o.Y + (0.6f * k), line, 0.7f);
                vg.Heart(o.X, o.Y + (0.4f * k), 1.1f * k, Vg.Col(232, 70, 90));
                break;
            }

            case "outfit_bard":
            {
                var col = Vg.Col(86, 156, 84);
                c.Body(Vg.Col(250, 240, 214));
                var hem = c.Skirt(0.52f, 1.1f, 6.8f, col, 5, true);
                c.Hem(hem, Brass, 1.2f, 3.4f);
                foreach (var side in new[] { -1, 1 })
                    c.Piece(col, line, 1.3f, new(side * 0.2f, -0.05f), new(side * 0.98f, -0.05f), new(side * 0.98f, 0.62f), new(side * 0.08f, 0.62f));
                for (var i = 0; i < 3; i++)
                {
                    var (a, b) = (c.P(-0.17f, 0.16f + (i * 0.12f)), c.P(0.15f, 0.24f + (i * 0.12f)));
                    var (d, e) = (c.P(0.17f, 0.16f + (i * 0.12f)), c.P(-0.15f, 0.24f + (i * 0.12f)));
                    vg.Line(a.X, a.Y, b.X, b.Y, Leather, 1.1f * k);
                    vg.Line(d.X, d.Y, e.X, e.Y, Leather, 1.1f * k);
                }

                c.Belt(0.54f, Leather, Brass);

                // Nota bordada en hilo dorado.
                var o = c.P(0.56f, 0.34f);
                vg.Ellipse(o.X - (1.4f * k), o.Y + (2 * k), 1.6f * k, 1.2f * k, Brass);
                vg.Line(o.X, o.Y + (2 * k), o.X, o.Y - (3 * k), Brass, 1 * k);
                vg.Curve(o.X, o.Y - (3 * k), o.X + (2.6f * k), o.Y - (2 * k), o.X + (2 * k), o.Y + (0.6f * k), Brass, 1 * k);
                foreach (var (u, turn) in new[] { (-0.7f, 0.5f), (-0.52f, -0.4f) })
                {
                    var p = c.P(u, 0.3f);
                    Leaf(vg.At(p, turn, k * 0.24f), new Vector2(0, -20), 6, Vg.Col(170, 220, 120), line);
                }

                break;
            }

            case "outfit_blackrobe":
            {
                var col = Vg.Col(52, 52, 88);
                c.Body(col);
                var hem = c.Skirt(0.42f, 1.2f, 3.2f, col, 4);

                // Triángulos dorados en el bajo.
                for (var i = 1; i < hem.Length - 1; i += 2)
                {
                    var p = hem[i] * new Vector2(0.94f, 1);
                    vg.Tri(p.X - (2.4f * k), p.Y - (1.6f * k), p.X + (2.4f * k), p.Y - (1.6f * k), p.X, p.Y - (6.4f * k), Brass);
                }

                c.Hem(hem, Brass, 1.3f, 1.4f);
                c.Piece(Vg.Col(84, 84, 134), Brass, 1.1f, new(-0.34f, -0.05f), new(0.34f, -0.05f), new(0, 0.42f));
                c.Drop(0, 0.5f, 0.86f, Vg.Col(24, 24, 48), 1.2f);
                c.Belt(0.42f, Leather, Brass, 0.12f);
                foreach (var side in new[] { -1, 1 })
                    c.Piece(Vg.Lighten(col, 0.1f), line, 1.3f, new(side * 0.12f, 0.12f), new(side * 0.4f, -0.12f), new(side * 1, -0.12f), new(side * 0.86f, 0.18f));
                c.Gem(0, 0.16f, 2, Vg.Col(250, 170, 60), Brass);
                break;
            }

            case "outfit_chef":
            {
                c.Body(Snow);
                c.Folds(Vg.Col(190, 192, 206));
                c.Drop(0.3f, 0.16f, 0.56f, Vg.Col(198, 200, 214), 1);
                foreach (var side in new[] { -1, 1 })
                {
                    foreach (var s in new[] { 0.26f, 0.4f })
                        c.Button(side * 0.2f, s, 1.5f, Vg.Col(90, 96, 122));
                }

                c.Piece(Vg.Col(240, 240, 246), line, 1.2f, new(-0.78f, 0.56f), new(0.78f, 0.56f), new(0.7f, 0.96f), new(-0.7f, 0.96f));
                c.Stripe(0.9f, Vg.Col(222, 70, 72), 1.4f, -0.68f, 0.68f);
                c.Band(0.52f, 0.6f, Vg.Col(222, 70, 72), 1.4f, 1.1f);
                c.Pocket(-0.3f, 0.66f, 9, 6, Snow, false);
                var o = c.P(-0.3f, 0.66f);
                vg.Line(o.X, o.Y + (1 * k), o.X + (1.4f * k), o.Y - (4 * k), Vg.Col(170, 112, 64), 1.7f * k);
                vg.Ellipse(o.X + (1.8f * k), o.Y - (5 * k), 1.6f * k, 2.2f * k, Vg.Col(208, 150, 92), line, 0.8f);

                // Pañuelo rojo al cuello.
                c.Band(-0.05f, 0.11f, Vg.Col(222, 70, 72), 1.8f, 1.2f);
                c.Knot(0, 0.12f, Vg.Col(222, 70, 72), 5);
                break;
            }

            case "outfit_witch":
            {
                var col = Vg.Col(84, 50, 118);
                c.Body(col);
                var hem = c.Skirt(0.46f, 1.2f, 4, col, 5, true);
                c.Hem(hem, Vg.Col(140, 96, 186), 1, 4);
                c.Piece(Vg.Col(124, 170, 84), line, 0.9f, new(0.4f, 0.72f), new(0.66f, 0.7f), new(0.68f, 0.9f), new(0.42f, 0.92f));
                c.StitchDown(0.36f, 0.72f, 0.92f, Vg.Col(250, 236, 200), 3);
                c.StitchDown(0.72f, 0.7f, 0.9f, Vg.Col(250, 236, 200), 3);

                // Telaraña bordada.
                var o = c.P(-0.5f, 0.74f);
                var web = Vg.Col(200, 170, 226, 210);
                for (var i = 0; i < 4; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.PI / 4);
                    vg.Line(o.X - (cos * 4.4f * k), o.Y - (sin * 4.4f * k), o.X + (cos * 4.4f * k), o.Y + (sin * 4.4f * k), web, 0.6f * k);
                }

                foreach (var r in new[] { 1.8f, 3.4f })
                    vg.Ellipse(o.X, o.Y, r * k, r * k, 0, web, 0.6f * k);
                for (var i = -4; i <= 4; i++)
                    c.Piece(i % 2 == 0 ? Vg.Col(244, 156, 58) : Vg.Col(60, 34, 84), 0, 1, new((i * 0.22f) - 0.11f, 0.44f), new((i * 0.22f) + 0.11f, 0.44f), new((i * 0.22f) + 0.11f, 0.56f), new((i * 0.22f) - 0.11f, 0.56f));
                c.Stripe(0.44f, line, 1);
                c.Stripe(0.56f, line, 1);
                var b = c.P(0, 0.5f);
                vg.Rect(b.X - (3.4f * k), b.Y - (3 * k), b.X + (3.4f * k), b.Y + (3 * k), Brass, line, 1);
                vg.Rect(b.X - (1.7f * k), b.Y - (1.4f * k), b.X + (1.7f * k), b.Y + (1.4f * k), Vg.Col(60, 34, 84));
                foreach (var side in new[] { -1, 1 })
                    c.Piece(Vg.Col(116, 74, 160), line, 1.1f, new(0, 0.06f), new(side * 0.8f, -0.1f), new(side * 0.88f, 0.2f), new(side * 0.5f, 0.12f), new(side * 0.32f, 0.3f));
                c.Gem(0, 0.14f, 1.8f, Vg.Col(140, 230, 120), Brass);
                break;
            }

            case "outfit_gardener":
            {
                // Camisa de cuadros con mandil verde y la palita en el bolsillo.
                c.Body(Vg.Col(246, 234, 208));
                foreach (var u in new[] { -0.8f, -0.5f, 0.5f, 0.8f })
                    c.Drop(u, 0, 0.94f, Vg.Col(232, 150, 110, 150), 1.6f);
                foreach (var s in new[] { 0.18f, 0.4f, 0.62f, 0.82f })
                    c.Stripe(s, Vg.Col(232, 150, 110, 150), 1.6f);
                var col = Vg.Col(98, 160, 92);
                foreach (var side in new[] { -1, 1 })
                    c.Drop(side * 0.42f, -0.1f, 0.26f, Vg.Darken(col, 0.14f), 2.8f);
                c.Piece(col, line, 1.4f, new(-0.48f, 0.2f), new(0.48f, 0.2f), new(0.54f, 0.5f), new(0.74f, 0.56f), new(0.66f, 0.97f), new(-0.66f, 0.97f), new(-0.74f, 0.56f), new(-0.54f, 0.5f));
                c.Stitch(0.25f, Vg.Col(214, 240, 170), -0.42f, 0.42f, 6);
                c.Stitch(0.92f, Vg.Col(214, 240, 170), -0.6f, 0.6f, 9);
                var t = c.P(0.14f, 0.56f);
                vg.Line(t.X, t.Y + (1 * k), t.X + (1.6f * k), t.Y - (6 * k), line, 2.8f * k);
                vg.Line(t.X, t.Y + (1 * k), t.X + (1.6f * k), t.Y - (6 * k), Vg.Col(214, 90, 70), 1.6f * k);
                Leaf(vg.At(c.P(-0.18f, 0.58f), -0.3f, k * 0.3f), new Vector2(0, -22), 7, Vg.Col(170, 220, 110), line);
                c.Pocket(0, 0.56f, 15, 8.4f, Vg.Darken(col, 0.06f), false);
                foreach (var (u, s, r) in new[] { (-0.44f, 0.8f, 1.2f), (0.42f, 0.86f, 1f), (0.5f, 0.76f, 0.7f) })
                {
                    var p = c.P(u, s);
                    vg.Circle(p.X, p.Y, r * k, Vg.Col(122, 90, 58, 190));
                }

                foreach (var side in new[] { -1, 1 })
                    c.Piece(Vg.Col(252, 244, 224), line, 1, new(side * 0.03f, 0.04f), new(side * 0.52f, -0.06f), new(side * 0.36f, 0.16f));
                break;
            }

            case "outfit_coat":
            {
                var col = Vg.Col(158, 102, 66);
                c.Body(col);
                var hem = c.Skirt(0.46f, 1.12f, 5, col, 3);
                foreach (var p in hem)
                    Fuzz(vg, p.X * 0.98f, p.Y - (0.8f * k), 2 * k, 1.8f * k, 7, 0.9f * k, p.X, Snow);
                c.Hem(hem, Vg.WithAlpha(line, 0.5f), 0.8f, 3.4f);
                for (var s = 0.16f; s < 1.02f; s += 0.13f)
                {
                    var p = c.P(-0.06f, s);
                    Fuzz(vg, p.X, p.Y, 2.4f * k, 2.1f * k, 7, 1 * k, s * 9, Snow);
                }

                foreach (var s in new[] { 0.34f, 0.54f, 0.74f })
                {
                    var p = c.P(0.16f, s);
                    vg.Line(p.X - (4 * k), p.Y, p.X + (3 * k), p.Y, Vg.Col(96, 58, 34), 1.1f * k);
                    vg.Ellipse(p.X, p.Y, 1.3f * k, 2.2f * k, Vg.Col(226, 196, 150), line, 0.9f);
                }

                foreach (var side in new[] { -1, 1 })
                {
                    c.Pocket(side * 0.6f, 0.62f, 7.4f, 6, col);
                    c.StitchDown(side * 0.8f, 0.24f, 0.56f, Vg.Col(222, 172, 124), 5);
                }

                c.Ruff(Snow, 1.2f);
                break;
            }

            case "outfit_samurai":
            {
                var col = Vg.Col(66, 88, 152);
                c.Body(col);
                var hem = c.Skirt(0.52f, 1.14f, 4, Vg.Col(52, 58, 88), 6);
                c.Hem(hem, Vg.Col(190, 200, 230), 0.9f);

                // Placas atadas con cordón rojo.
                foreach (var side in new[] { -1, 1 })
                {
                    for (var r = 0; r < 3; r++)
                    {
                        c.Piece(Vg.Col(50, 52, 70), line, 1, new(side * 0.46f, 0.14f + (r * 0.12f)), new(side * 0.94f, 0.1f + (r * 0.12f)), new(side * 0.94f, 0.24f + (r * 0.12f)), new(side * 0.42f, 0.28f + (r * 0.12f)));
                        foreach (var u in new[] { 0.58f, 0.72f, 0.86f })
                            c.Drop(side * u, 0.15f + (r * 0.12f), 0.22f + (r * 0.12f), Vg.Col(232, 84, 76), 1.3f);
                    }
                }

                Cross(Vg.Col(246, 246, 250), Vg.Col(196, 200, 220), 0.4f);
                c.Band(0.46f, 0.64f, Vg.Col(200, 56, 56), 1.6f, 1.2f);
                c.Stripe(0.55f, Vg.Col(150, 32, 42), 0.9f);
                var o = c.P(0, 0.55f);
                vg.Circle(o.X, o.Y, 3.6f * k, Brass, line, 1);
                for (var i = 0; i < 3; i++)
                {
                    var (sin, cos) = MathF.SinCos((i * MathF.Tau / 3) - 1.57f);
                    vg.Circle(o.X + (cos * 1.5f * k), o.Y + (sin * 1.5f * k), 1.05f * k, Vg.Col(130, 84, 30));
                }

                c.Knot(0.56f, 0.56f, Vg.Col(200, 56, 56), 10);
                break;
            }

            case "outfit_pirate":
            {
                c.Body(Snow);
                var coat = Vg.Col(52, 46, 58);
                for (var i = 0; i < 4; i++)
                {
                    // Chorreras de la camisa.
                    var p = c.P(0, 0.12f + (i * 0.1f));
                    vg.Curve(p.X - (3.6f * k), p.Y, p.X, p.Y + (3 * k), p.X + (3.6f * k), p.Y, Vg.Col(196, 196, 212), 1.2f * k);
                }

                c.Band(0.8f, 1, Vg.Col(96, 74, 60), 0.9f, 1.3f);
                foreach (var side in new[] { -1, 1 })
                {
                    c.Piece(coat, line, 1.4f, new(side * 0.36f, -0.1f), new(side * 1, -0.1f), new(side * 1.02f, 0.5f), new(side * 1.04f, 0.98f), new(side * 0.6f, 1), new(side * 0.44f, 0.46f));
                    var (a, b, d) = (c.P(side * 0.4f, 0), c.P(side * 0.49f, 0.46f), c.P(side * 0.64f, 0.95f));
                    vg.Curve(a.X, a.Y, b.X, b.Y, d.X, d.Y, Brass, 1.5f * k);
                    foreach (var s in new[] { 0.24f, 0.38f })
                        c.Button(side * 0.6f, s, 1.2f, Brass);
                }

                c.Band(0.52f, 0.7f, Vg.Col(212, 50, 60), 1.6f, 1.2f);
                c.Stripe(0.58f, Vg.Col(160, 28, 42), 0.9f);
                c.Stripe(0.645f, Vg.Col(160, 28, 42), 0.9f);
                c.Knot(0.52f, 0.62f, Vg.Col(212, 50, 60), 10);
                var o = c.P(-0.1f, 0.61f);
                vg.Circle(o.X, o.Y - (0.4f * k), 2.6f * k, Snow, line, 0.9f);
                vg.Rect(o.X - (1.4f * k), o.Y + (1.4f * k), o.X + (1.4f * k), o.Y + (3 * k), Snow, line, 0.7f);
                foreach (var side in new[] { -1, 1 })
                    vg.Circle(o.X + (side * 1 * k), o.Y - (0.4f * k), 0.7f * k, line);
                break;
            }

            case "outfit_chocobo":
            {
                // Disfraz de plumas, en filas.
                var col = Vg.Col(254, 220, 92);
                c.Body(col);
                for (var r = 4; r >= 0; r--)
                {
                    var s = 0.02f + (r * 0.19f);
                    for (var i = -3; i <= 3; i++)
                    {
                        var u = (i + (r % 2 * 0.5f)) * 0.27f;
                        if (MathF.Abs(u) > 0.95f)
                            continue;
                        var (a, b) = (c.P(u, s), c.P(u * 1.03f, s + 0.23f));
                        var pale = MathF.Abs(u) < 0.42f && r > 0;
                        Feather(vg, a, b, 3.6f * k, pale ? Vg.Col(255, 242, 188) : r % 2 == 0 ? col : Vg.Col(250, 206, 74), Vg.WithAlpha(Vg.Col(190, 130, 30), 0.8f), 0.8f);
                    }
                }

                c.Band(-0.08f, 0.08f, Vg.Col(94, 150, 90), 1.6f, 1.1f);
                var o = c.P(0, 0.1f);
                vg.Circle(o.X, o.Y, 2.8f * k, Brass, line, 1);
                vg.Line(o.X, o.Y + (0.4f * k), o.X, o.Y + (2 * k), line, 0.8f * k);
                break;
            }

            case "outfit_ninja":
            {
                var col = Vg.Col(62, 62, 76);
                c.Body(col);
                c.Piece(Vg.Col(38, 38, 48), 0, 1, new(-0.4f, -0.1f), new(0.4f, -0.1f), new(0, 0.34f));
                for (var i = -2; i <= 2; i++)
                {
                    var (a, b, d) = (c.P(i * 0.13f, -0.02f), c.P((i * 0.13f) + 0.12f, 0.12f), c.P((i * 0.13f) - 0.12f, 0.12f));
                    vg.Line(a.X, a.Y, b.X, b.Y, Vg.Col(120, 122, 140), 0.7f * k);
                    vg.Line(a.X, a.Y, d.X, d.Y, Vg.Col(120, 122, 140), 0.7f * k);
                }

                Cross(Vg.Col(92, 92, 112), Vg.Col(150, 152, 172), 0.44f);
                c.Folds(col);
                c.Band(0.48f, 0.64f, Vg.Col(160, 46, 58), 1.5f, 1.2f);
                c.Stripe(0.56f, Vg.Col(108, 24, 38), 0.9f);
                c.Knot(-0.5f, 0.56f, Vg.Col(160, 46, 58), 12);
                c.Pocket(0.5f, 0.68f, 7.4f, 7, Vg.Col(94, 72, 56));
                var o = c.P(0.5f, 0.36f);
                var spin = vg.At(o, time * 0.6f, k);
                for (var i = 0; i < 4; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.PI / 2);
                    spin.Tri(cos * 4.2f, sin * 4.2f, (-sin * 1.5f) + (cos * 0.4f), (cos * 1.5f) + (sin * 0.4f), (sin * 1.5f) + (cos * 0.4f), (-cos * 1.5f) + (sin * 0.4f), Vg.Col(206, 212, 226), line, 0.7f);
                }

                spin.Circle(0, 0, 0.9f, line);
                break;
            }

            case "outfit_royal":
            {
                var col = Vg.Col(190, 38, 60);
                c.Body(col);
                var hem = c.Skirt(0.42f, 1.24f, 3.6f, col, 4);
                foreach (var p in hem)
                    Fuzz(vg, p.X * 0.98f, p.Y - (0.8f * k), 2.5f * k, 2.2f * k, 7, 1 * k, p.X, Snow);
                for (var i = 1; i < hem.Length; i += 3)
                    vg.Ellipse(hem[i].X * 0.98f, hem[i].Y - (0.6f * k), 0.7f * k, 1.2f * k, line);
                c.Piece(Vg.Col(250, 240, 214), Brass, 1.3f, new(-0.24f, 0.04f), new(0.24f, 0.04f), new(0.3f, 0.92f), new(-0.3f, 0.92f));
                foreach (var side in new[] { -1, 1 })
                {
                    for (var i = 0; i < 3; i++)
                    {
                        // Volutas bordadas.
                        var p = c.P(side * 0.56f, 0.34f + (i * 0.2f));
                        vg.Arc(p.X, p.Y, 2.2f * k, 2 * k, 0, 4.4f, Brass, 1 * k);
                    }
                }

                c.Belt(0.52f, Vg.Col(130, 20, 42), Brass, 0.1f);
                c.Ruff(Snow, 1.35f);
                for (var i = -3; i <= 3; i++)
                {
                    var p = c.P(i * 0.24f, 0.03f);
                    vg.Ellipse(p.X, p.Y - (0.6f * k) + (i % 2 * 0.8f), 0.7f * k, 1.2f * k, line);
                }

                foreach (var side in new[] { -1, 1 })
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var p = Quad(c.P(side * 0.62f, 0.12f), c.P(side * 0.34f, 0.38f), c.P(0, 0.34f), i / 5f);
                        vg.Circle(p.X, p.Y, 1.1f * k, Brass, line, 0.6f);
                    }
                }

                c.Gem(0, 0.35f, 2.6f, Vg.Col(90, 170, 250), Brass);
                break;
            }

            case "outfit_angler":
            {
                // Chaleco lleno de bolsillos, con moscas prendidas.
                c.Body(Vg.Col(150, 196, 220));
                for (var i = 0; i < 5; i++)
                    c.Stripe(0.1f + (i * 0.19f), Vg.Col(236, 246, 250), 2.6f, -0.4f, 0.4f);
                var col = Vg.Col(224, 206, 148);
                foreach (var side in new[] { -1, 1 })
                {
                    c.Piece(col, line, 1.4f, new(side * 0.24f, -0.08f), new(side * 1, -0.08f), new(side * 1.02f, 0.88f), new(side * 0.16f, 0.94f));
                    c.StitchDown(side * 0.26f, 0.08f, 0.88f, Vg.Col(250, 238, 196), 8);
                    c.Pocket(side * 0.58f, 0.24f, 7.4f, 5.4f, Vg.Darken(col, 0.06f));
                    c.Pocket(side * 0.58f, 0.56f, 8.6f, 7, Vg.Darken(col, 0.1f));
                }

                foreach (var (u, s, a) in new[] { (-0.72f, 0.18f, Vg.Col(240, 100, 76)), (-0.44f, 0.17f, Vg.Col(250, 200, 70)) })
                {
                    var p = c.P(u, s);
                    Feather(vg, p, p + new Vector2(3.4f * k, -4.4f * k), 1.5f * k, a, line, 0.7f);
                    vg.Arc(p.X, p.Y + (0.8f * k), 1.3f * k, 1.6f * k, 0, 3.4f, Vg.Col(226, 230, 238), 0.8f * k);
                }

                var o = c.P(0.56f, 0.19f);
                vg.Ellipse(o.X, o.Y, 2.8f * k, 1.6f * k, Vg.Col(110, 170, 226), line, 0.8f);
                vg.Tri(o.X + (2.2f * k), o.Y, o.X + (4.4f * k), o.Y - (1.6f * k), o.X + (4.4f * k), o.Y + (1.6f * k), Vg.Col(110, 170, 226), line, 0.8f);
                vg.Circle(o.X - (1.3f * k), o.Y - (0.3f * k), 0.45f * k, line);
                break;
            }

            case "outfit_fruit":
            {
                // Peto de la huerta, con frutas estampadas y cuello de hojas.
                var col = Vg.Col(255, 230, 150);
                c.Body(col);
                var hem = c.Skirt(0.56f, 1.08f, 6, col, 4);
                c.Hem(hem, Vg.Col(110, 180, 90), 1.6f);
                foreach (var (u, s, kind) in new[] { (-0.58f, 0.36f, 0), (0.54f, 0.38f, 1), (0f, 0.52f, 2), (-0.44f, 0.76f, 1), (0.42f, 0.78f, 0), (0f, 0.88f, 3) })
                {
                    var p = c.P(u, s);
                    var r = 3 * k;
                    var fruit = kind switch { 0 => Vg.Col(232, 74, 68), 1 => Vg.Col(250, 152, 52), 2 => Vg.Col(154, 104, 208), _ => Vg.Col(240, 90, 120) };
                    if (kind == 2)
                    {
                        foreach (var (dx, dy) in new[] { (-0.6f, -0.4f), (0.6f, -0.4f), (0f, 0.5f) })
                            vg.Circle(p.X + (dx * r), p.Y + (dy * r), r * 0.62f, fruit, line, 0.7f);
                    }
                    else
                    {
                        vg.Circle(p.X, p.Y, r, Vg.Darken(fruit, 0.18f), line, 0.8f);
                        vg.Circle(p.X - (r * 0.12f), p.Y - (r * 0.12f), r * 0.78f, fruit);
                    }

                    vg.Circle(p.X - (r * 0.36f), p.Y - (r * 0.4f), r * 0.22f, Vg.WithAlpha(White, 0.85f));
                    Feather(vg, p + new Vector2(0, -r * 0.8f), p + new Vector2(r * 1.1f, -r * 1.5f), r * 0.4f, Vg.Col(110, 180, 90), line, 0.6f);
                }

                for (var i = -3; i <= 3; i++)
                {
                    var p = c.P(i * 0.27f, -0.02f);
                    Feather(vg, p, p + new Vector2(i * 0.8f * k, 7.4f * k), 2.8f * k, i % 2 == 0 ? Vg.Col(124, 192, 98) : Vg.Col(96, 166, 84), line, 0.9f, Vg.Col(66, 128, 62));
                }

                break;
            }

            case "outfit_raider":
            {
                var col = Vg.Col(56, 44, 74);
                var red = Vg.Col(158, 32, 54);
                c.Body(col);
                foreach (var side in new[] { -1, 1 })
                {
                    var sway = MathF.Sin((time * 1.6f) + side) * 0.8f;
                    var (a, b) = (c.P(side * 0.5f, 0.5f), c.P(side * 1, 0.42f));
                    vg.Poly(new Vector2[] { a, b, new((side * (T(c) + 5)) + sway, -4 * k), new((side * T(c) * 0.5f) + sway, -2.4f * k) }, side < 0 ? red : Vg.Darken(red, 0.14f), line, 1.3f);
                }

                c.Piece(Vg.Col(88, 72, 112), line, 1.2f, new(-0.72f, 0.16f), new(0.72f, 0.16f), new(0.5f, 0.52f), new(-0.5f, 0.52f));
                c.Drop(-0.4f, 0.24f, 0.46f, Vg.Col(150, 130, 180), 1.6f);
                c.Piece(red, Brass, 1.2f, new(-0.26f, 0.58f), new(0.26f, 0.58f), new(0.2f, 0.94f), new(0, 1), new(-0.2f, 0.94f));
                c.Star(0, 0.76f, 3.2f, Brass);
                c.Belt(0.5f, Vg.Col(94, 60, 44), Brass, 0.11f);
                c.Band(-0.05f, 0.14f, Brass, 1.8f, 1.2f);
                foreach (var u in new[] { -0.7f, -0.4f, 0.4f, 0.7f })
                    c.Button(u, 0.05f, 0.9f, Vg.Col(255, 240, 190));
                c.Gem(0, 0.14f, 3.2f, Vg.Col(232, 50, 74), Brass);
                break;
            }

            case "outfit_explorer":
            {
                var col = Vg.Col(180, 146, 96);
                c.Body(col);
                c.Folds(col);
                c.Drop(0, 0.16f, 0.58f, Vg.Darken(col, 0.3f), 1.1f);
                foreach (var s in new[] { 0.32f, 0.46f })
                    c.Button(0, s, 1.2f, Vg.Col(240, 222, 180));
                c.Pocket(-0.52f, 0.3f, 8, 6, Vg.Lighten(col, 0.06f));
                c.Pocket(0.52f, 0.3f, 8, 6, Vg.Lighten(col, 0.06f));
                foreach (var side in new[] { -1, 1 })
                    c.Piece(Vg.Lighten(col, 0.16f), line, 1.1f, new(side * 0.03f, 0.05f), new(side * 0.66f, -0.08f), new(side * 0.6f, 0.12f), new(side * 0.22f, 0.24f));
                var (a, b) = (c.P(-0.74f, 0.04f), c.P(0.62f, 0.62f));
                vg.Line(a.X, a.Y, b.X, b.Y, line, 3.8f * k);
                vg.Line(a.X, a.Y, b.X, b.Y, Leather, 2.4f * k);
                c.Belt(0.6f, Vg.Col(108, 76, 48), Brass);
                c.Pocket(0.62f, 0.62f, 9, 8, Leather);

                // Brújula colgada del cinturón.
                var o = c.P(-0.46f, 0.82f);
                vg.Circle(o.X, o.Y, 3.4f * k, Brass, line, 1);
                vg.Circle(o.X, o.Y, 2.4f * k, Snow);
                var (sin, cos) = MathF.SinCos(MathF.Sin(time * 1.3f) * 0.6f);
                vg.Line(o.X, o.Y, o.X + (sin * 2 * k), o.Y - (cos * 2 * k), Vg.Col(230, 60, 60), 1.1f * k);
                vg.Line(o.X, o.Y, o.X - (sin * 2 * k), o.Y + (cos * 2 * k), Vg.Col(70, 90, 140), 1.1f * k);
                break;
            }

            case "outfit_starrobe":
            {
                var col = Vg.Col(38, 50, 108);
                c.Body(col);
                var hem = c.Skirt(0.44f, 1.2f, 3.4f, col, 4);
                c.Hem(hem, Vg.Col(120, 150, 240), 2.6f, 2);
                c.Hem(hem, Vg.Col(255, 236, 150), 0.9f, 4.2f);

                // Constelación unida con hilo de luz.
                ReadOnlySpan<Vector2> sky = new Vector2[] { new(-0.64f, 0.3f), new(-0.4f, 0.44f), new(-0.52f, 0.68f), new(-0.16f, 0.8f), new(0.2f, 0.66f), new(0.54f, 0.8f), new(0.6f, 0.5f), new(0.4f, 0.32f) };
                for (var i = 0; i < sky.Length; i++)
                {
                    var p = c.P(sky[i].X, sky[i].Y);
                    if (i + 1 < sky.Length)
                    {
                        var q = c.P(sky[i + 1].X, sky[i + 1].Y);
                        vg.Line(p.X, p.Y, q.X, q.Y, Vg.Col(170, 196, 255, 120), 0.7f * k);
                    }

                    vg.Star(p.X, p.Y, (2 + (0.7f * MathF.Sin((time * 3) + i))) * k, Vg.Col(255, 240, 160), time * 0.4f);
                }

                foreach (var side in new[] { -1, 1 })
                    c.Piece(Vg.Col(74, 92, 170), line, 1.1f, new(0, 0.08f), new(side * 0.78f, -0.1f), new(side * 0.8f, 0.14f), new(side * 0.16f, 0.26f));
                var o = c.P(0, 0.2f);
                vg.Circle(o.X, o.Y, 3.6f * k, Vg.Col(255, 236, 150), line, 1);
                vg.Circle(o.X + (1.3f * k), o.Y - (0.6f * k), 2.7f * k, Vg.Col(74, 92, 170));
                break;
            }
        }

        static float T(Cloth c) => c.T.Rx;
    }
}
