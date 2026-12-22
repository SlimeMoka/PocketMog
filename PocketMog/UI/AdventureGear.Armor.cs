using System;
using System.Numerics;
using PocketMog.Pet;
using M = PocketMog.UI.MogPainter;

namespace PocketMog.UI;

/// <summary>Armaduras, togas y túnicas de aventura, hechas sobre el contorno del cuerpo.</summary>
public static partial class AdventureGear
{
    private static uint ArmorColor(string id, Rarity r) => id switch
    {
        "plate" or "plate_pauldron" => Tone(Steel, r),
        "plate_gold" => Vg.Col(248, 204, 100),
        "plate_chain" => Tone(Vg.Col(168, 176, 194), r),
        "leather" => Tone(Vg.Col(166, 112, 72), r),
        "leather_straps" => Tone(Vg.Col(128, 98, 78), r),
        "leather_fur" => Tone(Vg.Col(152, 96, 66), r),
        "leather_hunter" => Tone(Vg.Col(116, 122, 72), r),
        "robe" => Tone(Vg.Col(104, 82, 158), r),
        "robe_rope" => Tone(Vg.Col(150, 112, 92), r),
        "robe_night" => Tone(Vg.Col(58, 64, 128), r),
        "robe_mantle" => Tone(Vg.Col(70, 92, 146), r),
        "tunic_cape" => Tone(Vg.Col(96, 152, 128), r),
        "tunic_sash" => Tone(Vg.Col(128, 136, 206), r),
        "tunic_quilted" => Tone(Vg.Col(214, 186, 134), r),
        _ => Tone(Vg.Col(120, 164, 96), r),
    };

    internal static MogPainter.Sleeve SleeveOf(string id, Rarity rarity)
    {
        var col = ArmorColor(id, rarity);
        var trim = Trim(rarity, Gold);
        return id switch
        {
            "plate" or "plate_gold" => new(col, trim, false),
            "plate_pauldron" => new(Vg.Darken(col, 0.24f), trim),
            "plate_chain" => new(Vg.Darken(col, 0.12f), Vg.Col(220, 226, 238), false),
            "leather" => new(Snow, Vg.Darken(col, 0.2f), false),
            "leather_straps" => new(Vg.Lighten(col, 0.12f), Vg.Darken(col, 0.3f), false),
            "leather_hunter" => new(Vg.Col(236, 222, 190), Vg.Col(150, 102, 62), false),
            "leather_fur" => new(col, Snow),
            "tunic_quilted" => new(Vg.Col(150, 94, 74), Vg.Darken(col, 0.16f), false),
            _ => new(col, trim),
        };
    }

    /// <summary>Hombrera, por encima del brazo (que la taparía si fuera con el resto de la armadura).</summary>
    internal static void Shoulder(Vg vg, string id, Rarity rarity, int side, Vector2 at, float k, uint line)
    {
        var metal = ArmorColor(id, rarity);
        var edge = Trim(rarity, Gold);
        float size;
        switch (id)
        {
            case "plate": size = 0.84f; break;
            case "plate_gold": (size, edge) = (0.92f, Vg.Lighten(metal, 0.55f)); break;
            case "plate_pauldron": size = 1.16f; break;
            case "robe_mantle": (size, metal) = (0.76f, Vg.Lighten(metal, 0.3f)); break;
            default: return;
        }

        var o = vg.At(at + new Vector2(side * 2.6f * k, 1.4f * k), side * 0.42f, k * size);
        o.Ellipse(side * 1.6f, 4.4f, 7, 4.4f, Vg.Darken(metal, 0.24f), line, 1.3f);
        if (id == "plate_pauldron")
        {
            foreach (var x in new[] { -4f, 0f, 4f })
                M.Horn(o, new Vector2(x - 1.6f + (side * 1), -4), new Vector2(x - 0.8f + (side * 1.4f), -7), new Vector2(x + (side * 2.6f), -10), new Vector2(x + 1.4f + (side * 1.4f), -7), new Vector2(x + 1.8f + (side * 1), -4), edge, line, 1);
        }

        o.Ellipse(side * 0.8f, 0.4f, 8, 6, Vg.Darken(metal, 0.2f), line, 1.5f);
        o.Ellipse((side * 0.8f) - 0.5f, -0.2f, 6.7f, 4.7f, metal);
        o.Arc(side * 0.8f, 0.2f, 7.4f, 5.4f, 0.25f, MathF.PI - 0.25f, edge, 1.7f);
        o.Ellipse((side * 0.8f) - 2.6f, -2, 2.4f, 1.3f, Vg.WithAlpha(Shine, 0.75f));
        o.Circle(side * 0.8f, 1, 1.4f, edge, line, 0.8f);
    }

    /// <summary>Pieza de cuerpo: (y, rx, ry) es el tronco y <paramref name="chin"/> la altura de la barbilla.</summary>
    public static void Body(Vg vg, string id, Rarity rarity, float y, float rx, float ry, uint line, float time, float chin = float.MinValue)
    {
        var t = new MogPainter.Torso(y, rx, ry);
        var c = new Cloth(vg, t, chin == float.MinValue ? y - ry : chin, line, time);
        var k = c.K;
        var col = ArmorColor(id, rarity);
        var trim = Trim(rarity, Gold);
        var hide = Vg.Col(120, 80, 52);

        // Peto de placas con su brillo, las láminas de la barriga y remaches.
        void Plates(uint metal, uint edge)
        {
            c.Body(Vg.Darken(metal, 0.4f));
            for (var i = 2; i >= 0; i--)
                c.Band(0.56f + (i * 0.13f), 0.74f + (i * 0.13f), Vg.Darken(metal, 0.05f * i), 1, 1.2f);
            c.Piece(metal, line, 1.5f, new(-0.96f, -0.06f), new(0.96f, -0.06f), new(0.98f, 0.4f), new(0.5f, 0.6f), new(0, 0.66f), new(-0.5f, 0.6f), new(-0.98f, 0.4f));
            c.Drop(0, 0.08f, 0.58f, Vg.Darken(metal, 0.26f), 1.2f);
            c.Drop(-0.62f, 0.12f, 0.4f, Vg.WithAlpha(Shine, 0.85f), 2.6f);
            c.Drop(-0.48f, 0.12f, 0.26f, Vg.WithAlpha(Shine, 0.6f), 1.4f);
            c.Stripe(0.1f, edge, 1.9f, -0.86f, 0.86f);
            foreach (var u in new[] { -0.82f, 0.82f })
                c.Button(u, 0.34f, 1, Vg.Lighten(metal, 0.4f));
        }

        switch (id)
        {
            case "plate":
                Plates(col, trim);
                c.Belt(0.6f, hide, Gold, 0.12f);
                break;

            case "plate_pauldron":
                Plates(col, trim);
                c.Belt(0.6f, hide, Gold, 0.12f);
                c.Star(0, 0.36f, 4, line);
                c.Star(0, 0.36f, 3.1f, trim);
                break;

            case "plate_gold":
            {
                Plates(col, Vg.Lighten(col, 0.5f));
                foreach (var s in new[] { -1, 1 })
                {
                    // Filigranas grabadas a los lados del cristal.
                    var p = c.P(s * 0.46f, 0.36f);
                    vg.Arc(p.X, p.Y, 3 * k, 2.8f * k, s > 0 ? 2.4f : 3.6f, s > 0 ? 7.4f : 8.6f, Vg.Darken(col, 0.34f), 1.1f * k);
                    vg.Arc(p.X + (s * 3.4f * k), p.Y - (1.6f * k), 1.6f * k, 1.6f * k, 0, 4.6f, Vg.Darken(col, 0.34f), 1 * k);
                }

                var o = c.P(0, 0.34f);
                var glow = 0.5f + (0.5f * MathF.Sin(time * 2.4f));
                var gem = Trim(rarity, Vg.Col(96, 190, 250));
                vg.Circle(o.X, o.Y, 9 * k, Vg.WithAlpha(gem, 0.1f + (0.14f * glow)));
                vg.Circle(o.X, o.Y, 5.4f * k, Vg.Darken(col, 0.24f), line, 1.2f);
                Gem(vg, o.X, o.Y, 4 * k, gem, line);
                c.Belt(0.6f, Vg.Col(170, 52, 62), Vg.Col(255, 240, 190), 0.11f);
                break;
            }

            case "plate_chain":
            {
                // Cota de malla con sobrevesta y una estrella bordada.
                c.Body(Vg.Darken(col, 0.3f), 0.96f);
                for (var r = 0; r < 9; r++)
                {
                    for (var i = -5; i <= 5; i++)
                    {
                        var u = (i + (r % 2 * 0.5f)) * 0.18f;
                        if (MathF.Abs(u) > 0.94f)
                            continue;
                        var p = c.P(u, 0.04f + (r * 0.105f));
                        vg.Arc(p.X, p.Y, 1.9f * k, 1.7f * k, 0.1f, 3.04f, r % 2 == 0 ? Vg.Lighten(col, 0.36f) : col, 1 * k);
                    }
                }

                var cloth = Trim(rarity, Vg.Col(70, 104, 190));
                c.Piece(cloth, line, 1.3f, new(-0.46f, -0.08f), new(0.46f, -0.08f), new(0.5f, 0.6f), new(0.42f, 1), new(-0.42f, 1), new(-0.5f, 0.6f));
                c.Drop(-0.4f, 0, 0.94f, Gold, 1.2f);
                c.Drop(0.4f, 0, 0.94f, Gold, 1.2f);
                c.Star(0, 0.34f, 6.2f, line);
                c.Star(0, 0.34f, 5.1f, Gold);
                c.Star(-0.02f, 0.33f, 2.8f, Vg.Col(255, 244, 190));
                c.Belt(0.6f, hide, Vg.Col(220, 226, 238), 0.12f);
                break;
            }

            case "leather":
                // Chaleco de cuero abierto sobre la camisa.
                c.Body(Snow);
                c.Drop(0, 0.04f, 0.56f, Vg.Col(206, 204, 214), 1);
                foreach (var s in new[] { -1, 1 })
                {
                    c.Piece(col, line, 1.4f, new(s * 0.3f, -0.08f), new(s * 1, -0.08f), new(s * 1.03f, 0.92f), new(s * 0.14f, 0.96f), new(s * 0.1f, 0.5f));
                    c.StitchDown(s * 0.34f, 0.06f, 0.46f, Vg.Lighten(col, 0.46f), 5);
                    c.Piece(Vg.Lighten(col, 0.12f), line, 1.1f, new(s * 0.26f, -0.08f), new(s * 0.62f, -0.06f), new(s * 0.52f, 0.2f), new(s * 0.2f, 0.4f));
                }

                c.Pocket(0.58f, 0.32f, 7, 5.6f, Vg.Darken(col, 0.06f));
                c.Belt(0.6f, Vg.Darken(col, 0.42f), trim);
                c.Pocket(-0.6f, 0.68f, 7, 6, Vg.Darken(col, 0.16f));
                break;

            case "leather_straps":
            {
                c.Body(col, 0.97f);
                c.Folds(col);
                foreach (var s in new[] { -1, 1 })
                {
                    var (a, m, b) = (c.P(s * 0.74f, -0.02f), c.P(s * 0.06f, 0.34f), c.P(s * -0.66f, 0.62f));
                    vg.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, line, 5 * k);
                    vg.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, Vg.Darken(col, 0.38f), 3.4f * k);
                    vg.Curve(a.X, a.Y - (0.6f * k), m.X, m.Y - (0.6f * k), b.X, b.Y - (0.6f * k), Vg.Darken(col, 0.2f), 1 * k);
                }

                c.Button(0, 0.33f, 3.4f, trim);
                c.Belt(0.6f, Vg.Darken(col, 0.42f), trim);
                c.Pocket(-0.56f, 0.64f, 9, 7.4f, Vg.Lighten(col, 0.14f));
                c.Pocket(0.56f, 0.64f, 9, 7.4f, Vg.Lighten(col, 0.14f));
                break;
            }

            case "leather_fur":
            {
                c.Body(col, 0.96f);
                c.Folds(col);
                var low = c.P(0, 0.9f);
                M.Fuzz(vg, 0, low.Y, c.Half(0.86f) * 0.98f, 2.6f * k, 18, 1.8f * k, 0.3f, Vg.Col(232, 224, 208), line, 1.2f);
                M.Fuzz(vg, -0.4f, low.Y - (0.6f * k), c.Half(0.86f) * 0.92f, 1.8f * k, 16, 1.2f * k, 0.6f, Vg.Col(250, 243, 226));
                c.Drop(0.08f, 0.1f, 0.86f, Vg.Darken(col, 0.36f), 1.2f);
                foreach (var s in new[] { 0.32f, 0.5f, 0.68f })
                {
                    var p = c.P(0.08f, s);
                    vg.Line(p.X - (3.4f * k), p.Y, p.X + (3.4f * k), p.Y, Vg.Darken(col, 0.46f), 1.2f * k);
                    vg.Ellipse(p.X, p.Y, 1.3f * k, 2 * k, Vg.Col(240, 226, 196), line, 0.9f);
                }

                foreach (var s in new[] { -1, 1 })
                    c.Pocket(s * 0.58f, 0.58f, 7.4f, 6, col);
                c.Ruff(Vg.Col(246, 238, 220), 1.5f);
                Sparkle(vg, rarity, 0, c.P(0, 0.4f).Y, rx, ry * 0.5f, time);
                break;
            }

            case "leather_hunter":
            {
                c.Body(Vg.Col(236, 222, 190));
                c.Piece(col, line, 1.4f, new(-0.98f, 0.06f), new(-0.4f, 0.12f), new(0.4f, 0.12f), new(0.98f, 0.06f), new(1.02f, 0.95f), new(-1.02f, 0.95f));
                for (var i = -2; i <= 2; i++)
                    M.Feather(vg, c.P(i * 0.34f, 0.78f), c.P(i * 0.36f, 1.02f), 3.2f * k, i % 2 == 0 ? Vg.Lighten(col, 0.08f) : Vg.Darken(col, 0.08f), line, 1, Vg.Darken(col, 0.3f));
                var (a, m, b) = (c.P(-0.78f, 0), c.P(0, 0.34f), c.P(0.72f, 0.62f));
                vg.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, line, 5 * k);
                vg.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, Vg.Col(150, 102, 62), 3.4f * k);
                foreach (var q in new[] { 0.24f, 0.4f, 0.56f })
                {
                    // Flechas sujetas en la bandolera.
                    var p = M.Quad(a, m, b, q);
                    vg.Line(p.X - (1.4f * k), p.Y + (3 * k), p.X + (1.4f * k), p.Y - (3 * k), Vg.Col(226, 190, 130), 1.6f * k);
                    vg.Tri(p.X + (0.6f * k), p.Y - (2.4f * k), p.X + (3 * k), p.Y - (3 * k), p.X + (2 * k), p.Y - (6 * k), Vg.Col(206, 212, 224), line, 0.7f);
                }

                c.Belt(0.6f, hide, trim);
                var g = c.P(-0.5f, 0.36f);
                M.Feather(vg, g + new Vector2(-3 * k, 2 * k), g + new Vector2(5 * k, -3 * k), 2.6f * k, Vg.Col(134, 196, 100), line, 0.9f, Vg.Col(76, 140, 70));
                break;
            }

            case "robe":
            {
                c.Body(col);
                var hem = c.Skirt(0.44f, 1.18f, 3.6f, col, 4);
                c.Hem(hem, trim, 2.2f, 2);
                c.Piece(Vg.Lighten(col, 0.16f), trim, 1.1f, new(-0.2f, 0.06f), new(0.2f, 0.06f), new(0.28f, 1), new(-0.28f, 1));
                foreach (var (u, s, r) in new[] { (-0.6f, 0.74f, 3f), (0.6f, 0.7f, 2.6f), (0f, 0.76f, 2.8f), (-0.52f, 0.3f, 2f), (0.52f, 0.3f, 2f) })
                    c.Star(u, s, r * (0.85f + (0.15f * MathF.Sin((time * 3) + (u * 6)))), Vg.Col(255, 240, 150), time * 0.5f);
                c.Belt(0.43f, Vg.Darken(col, 0.34f), trim, 0.11f);
                foreach (var s in new[] { -1, 1 })
                    c.Piece(Vg.Lighten(col, 0.16f), line, 1.1f, new(0, 0.05f), new(s * 0.72f, -0.08f), new(s * 0.7f, 0.12f), new(s * 0.12f, 0.26f));
                break;
            }

            case "robe_rope":
            {
                c.Body(col);
                var hem = c.Skirt(0.44f, 1.16f, 3.6f, col, 4);
                c.Hem(hem, Vg.Lighten(col, 0.4f), 1.4f);
                c.Folds(col);
                c.Piece(Vg.Lighten(col, 0.42f), line, 1, new(-0.3f, -0.08f), new(0.3f, -0.08f), new(0, 0.3f));
                var rope = Vg.Col(240, 218, 156);
                foreach (var s in new[] { 0.46f, 0.52f })
                {
                    c.Stripe(s, line, 3.8f);
                    c.Stripe(s, rope, 2.4f);
                }

                for (var i = -8; i <= 8; i++)
                {
                    var p = c.P(i * 0.11f, 0.49f);
                    vg.Line(p.X - (0.8f * k), p.Y - (1.6f * k), p.X + (0.8f * k), p.Y + (1.6f * k), Vg.Darken(rope, 0.3f), 0.9f * k);
                }

                foreach (var (dx, len) in new[] { (-1f, 13f), (3f, 10f) })
                {
                    var o = c.P(0.22f, 0.5f);
                    var sway = MathF.Sin((time * 2) + dx) * 1;
                    vg.Curve(o.X, o.Y, o.X + (dx * k), o.Y + (len * 0.5f * k), o.X + (dx * 1.4f * k) + sway, o.Y + (len * k), line, 2.8f * k);
                    vg.Curve(o.X, o.Y, o.X + (dx * k), o.Y + (len * 0.5f * k), o.X + (dx * 1.4f * k) + sway, o.Y + (len * k), rope, 1.6f * k);
                    vg.Poly(new Vector2[] { new(o.X + (dx * 1.4f * k) + sway - (1.2f * k), o.Y + (len * k)), new(o.X + (dx * 1.4f * k) + sway + (1.2f * k), o.Y + (len * k)), new(o.X + (dx * 1.4f * k) + sway + (2.2f * k), o.Y + ((len + 5) * k)), new(o.X + (dx * 1.4f * k) + sway - (2.2f * k), o.Y + ((len + 5) * k)) }, trim, line, 0.9f);
                }

                var q = c.P(0.22f, 0.49f);
                vg.Ellipse(q.X, q.Y, 2.8f * k, 3 * k, rope, line, 1.1f);
                break;
            }

            case "robe_night":
            {
                c.Body(col);
                var hem = c.Skirt(0.42f, 1.2f, 3.2f, col, 4);
                c.Hem(hem, Vg.Lighten(col, 0.34f), 5.4f, 3.4f);
                c.Hem(hem, trim, 1.1f, 0.8f);
                c.Hem(hem, trim, 1.1f, 6.4f);
                for (var i = 1; i < hem.Length - 1; i += 2)
                {
                    // Lunas y estrellas en el bajo.
                    var p = new Vector2(hem[i].X * 0.94f, hem[i].Y - (3.6f * k));
                    if (i % 4 == 1)
                    {
                        vg.Star(p.X, p.Y, 2.4f * k, Vg.Col(255, 240, 150), i);
                        continue;
                    }

                    vg.Circle(p.X, p.Y, 1.9f * k, Vg.Col(255, 244, 190));
                    vg.Circle(p.X + (0.9f * k), p.Y - (0.5f * k), 1.5f * k, Vg.Lighten(col, 0.34f));
                }

                foreach (var (u, s, r) in new[] { (-0.56f, 0.58f, 1.8f), (0.5f, 0.6f, 2.2f), (-0.2f, 0.66f, 1.3f), (0.2f, 0.28f, 1.4f), (-0.5f, 0.26f, 1.7f) })
                    c.Star(u, s, r * (0.8f + (0.3f * MathF.Sin((time * 3) + (u * 9)))), Vg.Col(255, 246, 190), time * 0.4f);
                c.Belt(0.42f, Vg.Darken(col, 0.4f), 0, 0.09f);
                var o = c.P(0, 0.46f);
                vg.Circle(o.X, o.Y, 4 * k, Vg.Col(255, 240, 160), line, 1.1f);
                vg.Circle(o.X + (1.4f * k), o.Y - (0.7f * k), 3 * k, Vg.Darken(col, 0.4f));
                break;
            }

            case "robe_mantle":
            {
                c.Body(col);
                var hem = c.Skirt(0.44f, 1.16f, 3.6f, col, 4);
                c.Hem(hem, trim, 2);
                c.Drop(0, 0.2f, 1.06f, Vg.Darken(col, 0.36f), 1.2f);
                foreach (var s in new[] { 0.36f, 0.62f, 0.8f })
                    c.Button(0, s, 1.6f, trim);
                c.Belt(0.45f, Vg.Darken(col, 0.4f), trim, 0.1f);

                // Esclavina corta con flecos y hombreras.
                var cape = Vg.Lighten(col, 0.18f);
                foreach (var s in new[] { -1, 1 })
                {
                    c.Piece(cape, line, 1.4f, new(s * 0.03f, -0.08f), new(s * 1.02f, -0.14f), new(s * 1.12f, 0.26f), new(s * 0.56f, 0.32f), new(s * 0.08f, 0.22f));
                    var (a, b, d) = (c.P(s * 1.06f, 0.2f), c.P(s * 0.6f, 0.26f), c.P(s * 0.12f, 0.17f));
                    vg.Curve(a.X, a.Y, b.X, b.Y, d.X, d.Y, trim, 1.5f * k);
                }

                c.Gem(0, 0.12f, 2.4f, Trim(rarity, Vg.Col(240, 96, 110)), Gold);
                break;
            }

            case "tunic_cape":
            {
                var cape = Trim(rarity, Vg.Col(196, 76, 70));
                foreach (var s in new[] { -1, 1 })
                {
                    var sway = MathF.Sin((time * 1.6f) + s) * 1.2f;
                    var (a, b) = (c.P(s * 0.9f, 0.1f), c.P(s * 0.8f, 0.86f));
                    M.Solid(vg, new Vector2(s * (t.Rx + (4 * k)), (a.Y + b.Y) / 2), new Vector2[] { a, new((s * (t.Rx + (8 * k))) + sway, a.Y + (8 * k)), new((s * (t.Rx + (12 * k))) + sway, -6 * k), new((s * (t.Rx + (5 * k))) + sway, -4 * k), b }, cape, Vg.Darken(cape, 0.22f), line, 1.4f, 0.9f);
                }

                c.Body(col, 0.8f);
                var hem = c.Skirt(0.58f, 1.06f, 6.4f, col, 4);
                c.Hem(hem, trim, 1.4f);
                c.Drop(0, 0.2f, 0.56f, Vg.Darken(col, 0.3f), 1.1f);
                c.Belt(0.56f, hide, trim);
                c.Band(-0.05f, 0.14f, cape, 1.8f, 1.3f);
                c.Button(0, 0.13f, 3.2f, trim);
                break;
            }

            case "tunic_sash":
            {
                c.Body(col, 0.8f);
                var hem = c.Skirt(0.54f, 1.08f, 6, col, 6);
                c.Hem(hem, Vg.Lighten(col, 0.5f), 1.8f);
                c.Piece(Snow, line, 1, new(-0.28f, -0.08f), new(0.28f, -0.08f), new(0, 0.24f));
                var sash = Trim(rarity, Vg.Col(244, 178, 84));
                c.Piece(sash, line, 1.3f, new(-0.86f, 0.02f), new(-0.5f, -0.04f), new(0.8f, 0.52f), new(0.7f, 0.68f));
                foreach (var u in new[] { -0.34f, 0.06f, 0.42f })
                    M.Blossom(vg, c.P(u, 0.33f + (u * 0.42f)).X, c.P(u, 0.33f + (u * 0.42f)).Y, 2.1f * k, Snow, Vg.Col(250, 140, 120), Vg.WithAlpha(line, 0.6f), u);
                c.Knot(0.68f, 0.6f, sash, 11);
                break;
            }

            case "tunic_quilted":
            {
                c.Body(col, 0.97f);
                var seam = Vg.Darken(col, 0.3f);
                for (var i = -7; i <= 7; i++)
                {
                    foreach (var d in new[] { -1, 1 })
                    {
                        // Costuras en rombos, recortadas al cuerpo.
                        for (var j = 0; j < 8; j++)
                        {
                            var (u0, u1) = ((i * 0.26f) + (d * (j - 4) * 0.13f), (i * 0.26f) + (d * (j - 3) * 0.13f));
                            if (MathF.Abs(u0) > 0.93f || MathF.Abs(u1) > 0.93f)
                                continue;
                            var (a, b) = (c.P(u0, 0.08f + (j * 0.105f)), c.P(u1, 0.08f + ((j + 1) * 0.105f)));
                            vg.Line(a.X, a.Y, b.X, b.Y, seam, 0.9f * k);
                        }
                    }
                }

                for (var r = 0; r < 4; r++)
                {
                    for (var i = -3; i <= 3; i++)
                    {
                        var u = i * 0.26f;
                        var p = c.P(u, 0.08f + (r * 0.21f));
                        vg.Circle(p.X, p.Y, 1 * k, trim, seam, 0.6f);
                    }
                }

                c.Band(0.88f, 0.99f, Vg.Col(150, 94, 74), 1.2f);
                c.Band(-0.05f, 0.1f, Vg.Col(150, 94, 74), 1.6f);
                c.Belt(0.58f, hide, trim);
                break;
            }

            default:
            {
                // Túnica sencilla de viaje con cordones en el cuello.
                c.Body(col, 0.8f);
                var hem = c.Skirt(0.56f, 1.06f, 6.6f, col, 4);
                c.Hem(hem, trim, 1.4f, 2.4f);
                c.Folds(col);
                c.Piece(Snow, line, 1.1f, new(-0.22f, -0.08f), new(0.22f, -0.08f), new(0, 0.36f));
                for (var i = 0; i < 2; i++)
                {
                    var (a, b) = (c.P(-0.13f, 0.08f + (i * 0.1f)), c.P(0.11f, 0.13f + (i * 0.1f)));
                    var (d, e) = (c.P(0.13f, 0.08f + (i * 0.1f)), c.P(-0.11f, 0.13f + (i * 0.1f)));
                    vg.Line(a.X, a.Y, b.X, b.Y, hide, 1.1f * k);
                    vg.Line(d.X, d.Y, e.X, e.Y, hide, 1.1f * k);
                }

                c.Belt(0.54f, hide, trim);
                c.Pocket(0.56f, 0.62f, 7.4f, 6.4f, Vg.Lighten(hide, 0.14f));
                break;
            }
        }

        Sparkle(vg, rarity, 0, c.P(0, 0.5f).Y, rx * 1.2f, ry * 0.8f, time + 1);
    }
}
