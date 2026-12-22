using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Accesorios: lo que va a la espalda, lo que cuelga del cuerpo, lo del cuello, lo que se lleva en la mano y las vendas.</summary>
public static partial class MogPainter
{
    private static string AccessoryOf(MogLook look) => look.Accessory != "acc_none" ? look.Accessory : look.GearForm switch
    {
        Form.Courier => "acc_satchel",
        Form.Bard => "acc_lute",
        Form.Adventurer => "acc_sword",
        _ => "acc_none",
    };

    /// <summary>Capas y mochilas: detrás del cuerpo.</summary>
    private static void DrawBack(Vg vg, MogLook look, Geo g, uint line, float time)
    {
        if (look.GearForm == Form.Royal)
            Cape(vg, g, Vg.Col(196, 46, 68), line, time, true);
        var acc = AccessoryOf(look);
        if (acc == "acc_cape")
            Cape(vg, g, Vg.Col(206, 54, 68), line, time, false);
        if (acc != "acc_backpack")
            return;
        var col = Vg.Col(98, 152, 120);
        var w = g.BodyRx + 8;
        var (y0, y1) = (g.BodyY - (g.BodyRy * 0.7f), g.BodyY + (g.BodyRy * 0.72f));

        // Saco de dormir enrollado, saco y bolsillos a los lados.
        Solid(vg, new Vector2(0, (y0 + y1) / 2), new Vector2[] { new(-w + 3, y0), new(w - 3, y0), new(w, y0 + 4), new(w, y1 - 4), new(w - 4, y1), new(-w + 4, y1), new(-w, y1 - 4), new(-w, y0 + 4) }, col, Vg.Darken(col, 0.2f), line, 1.6f, 0.95f);
        foreach (var s in new[] { -1, 1 })
        {
            var x = s * (w - 1);
            vg.Ellipse(x, y1 - 5.6f, 4.6f, 5.6f, Vg.Darken(col, 0.12f), line, 1.3f);
            vg.Ellipse(x - 0.4f, y1 - 6.4f, 3.2f, 3.8f, Vg.Lighten(col, 0.08f));
            vg.Ellipse(x, y1 + 1.6f, 4.4f, 3.6f, Vg.Col(212, 122, 78), line, 1.3f);
            vg.Arc(x, y1 + 1.6f, 2.4f, 1.9f, 0, 4.6f, Vg.Col(140, 74, 46), 1);
        }
    }

    private static void Cape(Vg vg, Geo g, uint col, uint line, float time, bool ermine)
    {
        const int n = 15;
        var w = g.BodyRx + (ermine ? 15 : 13);
        var y0 = g.BodyY - (g.BodyRy * 0.7f);
        Span<Vector2> pts = stackalloc Vector2[n + 2];
        Span<Vector2> hem = stackalloc Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var u = 1 - (2f * i / (n - 1));
            hem[i] = pts[i + 1] = new Vector2((u * w) + (MathF.Sin(time * 1.6f) * 1.6f), -4 + (MathF.Cos((u * 9) + (time * 1.6f)) * 1.3f));
        }

        pts[0] = new Vector2(g.BodyRx * 0.8f, y0);
        pts[n + 1] = new Vector2(-g.BodyRx * 0.8f, y0);
        Solid(vg, new Vector2(0, (y0 - 4) / 2), pts, col, Vg.Darken(col, 0.24f), line, 1.7f, 0.95f, -0.6f, -0.6f);
        foreach (var s in new[] { -1, 1 })
        {
            vg.Curve(s * g.BodyRx * 0.86f, y0 + 3, s * (g.BodyRx + 5), (y0 - 4) / 2, s * (w - 4), -7, Vg.Darken(col, 0.34f), 1.3f);
            vg.Curve(s * g.BodyRx * 0.8f, y0 + 8, s * (g.BodyRx + 1), (y0 - 4) / 2, s * (w - 9), -7, Vg.Lighten(col, 0.2f), 1.1f);
        }

        if (!ermine)
        {
            for (var i = 0; i < n; i++)
                hem[i].Y -= 2.6f;
            vg.Outline(hem, Gold, 1.6f, false);
            return;
        }

        foreach (var p in hem)
            Fuzz(vg, p.X, p.Y, 3, 2.8f, 8, 1.1f, p.X, Snow, line, 0.8f);
        foreach (var p in hem)
            vg.Circle(p.X, p.Y - 0.3f, 2.9f, Snow);
        for (var i = 0; i < n; i += 2)
            vg.Ellipse(hem[i].X, hem[i].Y, 0.7f, 1.4f, line);
    }

    /// <summary>Correas y bolsas que van sobre la ropa.</summary>
    private static void DrawStraps(Vg vg, MogLook look, Geo g, uint line, float time)
    {
        var acc = AccessoryOf(look);
        if (acc is not ("acc_satchel" or "acc_backpack"))
            return;
        var c = new Cloth(vg, TorsoOf(g), g.HeadY + g.HeadRy - 3, line, time);
        var k = c.K;
        if (acc == "acc_backpack")
        {
            var col = Vg.Col(76, 122, 96);
            foreach (var s in new[] { -1, 1 })
            {
                c.Drop(s * 0.56f, -0.1f, 0.78f, line, 5.4f);
                c.Drop(s * 0.56f, -0.1f, 0.78f, col, 3.8f);
                c.StitchDown(s * 0.56f, 0, 0.76f, Vg.Col(206, 232, 190), 6);
                c.Button(s * 0.55f, 0.36f, 1.9f, Gold);
            }

            return;
        }

        // Bandolera de cartero con el sobre asomando.
        var (a, m, b) = (c.P(-0.7f, -0.02f), c.P(0.02f, 0.4f), c.P(0.62f, 0.6f));
        vg.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, line, 4.4f * k);
        vg.Curve(a.X, a.Y, m.X, m.Y, b.X, b.Y, Vg.Col(150, 98, 58), 2.8f * k);
        var o = vg.At(c.P(0.66f, 0.76f), 0.06f + (MathF.Sin(time * 2) * 0.03f), k);
        o.Poly(new Vector2[] { new(-3, -9), new(6, -10), new(6.6f, -3), new(-2.4f, -3) }, Snow, line, 0.9f);
        o.Line(-2.6f, -8.6f, 2, -5.6f, line, 0.7f);
        o.Line(5.6f, -9.4f, 2, -5.6f, line, 0.7f);
        var bag = Vg.Col(182, 124, 74);
        Solid(o, new Vector2(0, 0), new Vector2[] { new(-8, -5), new(8, -5), new(8.6f, 4), new(6.6f, 6.6f), new(-6.6f, 6.6f), new(-8.6f, 4) }, bag, Vg.Darken(bag, 0.2f), line, 1.4f, 0.9f);
        Solid(o, new Vector2(0, -3), new Vector2[] { new(-8.6f, -5.6f), new(8.6f, -5.6f), new(8, 0), new(3, 2.4f), new(-3, 2.4f), new(-8, 0) }, Vg.Lighten(bag, 0.08f), Vg.Darken(bag, 0.14f), line, 1.2f, 0.9f);
        o.Heart(0, 1.4f, 3, line);
        o.Heart(0, 1.3f, 2.2f, Vg.Col(232, 74, 88));
    }

    /// <summary>Lo que lleva en la mano de ese lado. Sigue la mano en todas las posturas.</summary>
    private static void DrawHeld(Vg vg, MogLook look, Geo g, int side, Vector2 at, uint line, float time)
    {
        if (look.Busy)
            return;
        var acc = AccessoryOf(look);
        var hand = at + new Vector2(0, 2);
        var swing = MathF.Sin(time * 2) * 0.05f;
        if (side > 0)
        {
            switch (acc)
            {
                case "acc_sword":
                {
                    var v = vg.At(hand, 0.62f);
                    v.Line(0, 6, 0, -5, line, 4.6f);
                    v.Line(0, 5.6f, 0, -5, Vg.Col(150, 94, 52), 3);
                    for (var i = 0; i < 3; i++)
                        v.Line(-1.4f, 3 - (i * 3), 1.4f, 1.8f - (i * 3), Vg.Col(96, 56, 30), 0.9f);
                    v.Circle(0, 7, 2.3f, Gold, line, 1);
                    v.Poly(new Vector2[] { new(-3.6f, -6), new(-3.4f, -34), new(0, -41), new(3.4f, -34), new(3.6f, -6) }, Vg.Col(172, 182, 202), line, 1.4f);
                    v.Poly(new Vector2[] { new(-2.6f, -7), new(-2.4f, -33.6f), new(0, -38.6f), new(0, -7) }, Vg.Col(238, 244, 252));
                    v.Line(0, -8, 0, -32, Vg.Col(140, 152, 178), 1.1f);
                    var glint = (time * 0.5f) % 1;
                    v.Star(-1, -10 - (glint * 26), 2.6f * MathF.Sin(glint * MathF.PI), White, time);
                    Horn(v, new Vector2(0, -4), new Vector2(-6, -3), new Vector2(-8.4f, -8), new Vector2(-4, -8), new Vector2(0, -8), Gold, line, 1);
                    Horn(v, new Vector2(0, -4), new Vector2(6, -3), new Vector2(8.4f, -8), new Vector2(4, -8), new Vector2(0, -8), Gold, line, 1);
                    v.Circle(0, -6, 2.4f, Vg.Col(84, 156, 236), line, 0.9f);
                    v.Circle(-0.6f, -6.6f, 0.8f, White);
                    break;
                }

                case "acc_umbrella":
                {
                    // El paraguas sube hasta quedar siempre por encima de la cabeza.
                    var up = Math.Max(30, hand.Y - (g.HeadY - g.HeadRy - 9));
                    var v = vg.At(hand, 0.03f + (swing * 0.5f));
                    v.Line(0, 6, 0, -up, line, 3.2f);
                    v.Line(0, 6, 0, -up, Vg.Col(170, 122, 82), 1.7f);
                    v.Arc(-3, 6, 3, 3.4f, 0, MathF.PI, line, 3.2f);
                    v.Arc(-3, 6, 3, 3.4f, 0.1f, MathF.PI, Vg.Col(170, 122, 82), 1.7f);
                    var o = v.At(new Vector2(0, -up));
                    for (var i = 0; i < 4; i++)
                        Horn(o, new Vector2(-24 + (i * 12), 2), new Vector2(-14 + (i * 8), -14), new Vector2(0, -13), new Vector2(-6 + (i * 8), -14), new Vector2(-12 + (i * 12), 2), i % 2 == 0 ? Vg.Col(124, 188, 248) : Vg.Col(236, 246, 255));
                    var rim = new Vector2[21];
                    for (var i = 0; i < 9; i++)
                    {
                        var (sin, cos) = MathF.SinCos(MathF.PI + (i * MathF.PI / 8));
                        rim[i] = new Vector2(cos * 24, 2 + (sin * 15));
                    }

                    for (var i = 0; i < 12; i++)
                        rim[9 + i] = new Vector2(24 - ((i + 1) * 48f / 13), 2 - (3 * MathF.Abs(MathF.Sin((i + 1) * MathF.PI * 4 / 13))));
                    o.Outline(rim, line, 1.6f);
                    foreach (var x in new[] { -12f, 0f, 12f })
                        o.Curve(x, 2, x * 0.66f, -10, 0, -13, line, 0.9f);
                    o.Curve(-18, -3, -14, -9, -7, -11, White, 1.4f);
                    o.Line(0, -13, 0, -17, line, 2.2f);
                    break;
                }

                case "acc_basket":
                {
                    var v = vg.At(hand + new Vector2(2, 4), swing);
                    v.Arc(0, 6, 8.6f, 10, MathF.PI, MathF.Tau, line, 3.8f);
                    v.Arc(0, 6, 8.6f, 10, MathF.PI, MathF.Tau, Vg.Col(176, 118, 64), 2.2f);
                    v.Line(-6, 5, -9, -4, line, 5.6f);
                    v.Line(-6, 5, -9, -4, Vg.Col(236, 178, 102), 4);
                    foreach (var y in new[] { 3f, 0f, -2.6f })
                        v.Line(-8.6f + (y * 0.3f), y + 0.6f, -6 + (y * 0.3f), y - 1, Vg.Col(186, 122, 60), 0.9f);
                    v.Circle(1, 3.4f, 4.2f, Vg.Col(196, 52, 48), line, 1);
                    v.Circle(0.6f, 2.8f, 3.2f, Vg.Col(236, 86, 74));
                    v.Circle(-0.4f, 1.6f, 0.9f, Vg.Col(255, 220, 210));
                    for (var i = -1; i <= 1; i++)
                        Feather(v, new Vector2(7, 5), new Vector2(7 + (i * 3.4f), -4.6f + MathF.Abs(i)), 2, i == 0 ? Vg.Col(130, 200, 104) : Vg.Col(98, 168, 86), line, 0.8f);
                    var col = Vg.Col(212, 158, 92);
                    Solid(v, new Vector2(0, 11), new Vector2[] { new(-11, 5), new(11, 5), new(9, 15), new(6, 16.6f), new(-6, 16.6f), new(-9, 15) }, col, Vg.Darken(col, 0.2f), line, 1.4f, 0.92f);
                    for (var r = 0; r < 3; r++)
                    {
                        for (var i = -3; i <= 3; i++)
                            v.Line((i * 3) - 1 + (r % 2 * 1.5f), 8.2f + (r * 2.8f), (i * 3) + 1 + (r % 2 * 1.5f), 8.2f + (r * 2.8f), Vg.Col(150, 100, 50), 1.1f);
                    }

                    v.Line(-11.4f, 5.4f, 11.4f, 5.4f, line, 3.6f);
                    v.Line(-11, 5.4f, 11, 5.4f, Vg.Col(232, 182, 116), 2);
                    break;
                }
            }

            return;
        }

        switch (acc)
        {
            case "acc_plush":
                Plush(vg, hand + new Vector2(-7, 3), line, time);
                break;
            case "acc_lute":
            {
                var v = vg.At(hand + new Vector2(-6, 2), -0.3f + swing);
                var wood = Vg.Col(214, 152, 82);
                v.Line(0, -6, 0, -24, line, 4.6f);
                v.Line(0, -6, 0, -24, Vg.Col(130, 82, 46), 3);
                v.Poly(new Vector2[] { new(-2.6f, -23), new(2.6f, -23), new(4, -30), new(-1, -31) }, Vg.Col(130, 82, 46), line, 1.1f);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Circle(s * 3.8f, -25, 1, Gold, line, 0.6f);
                    v.Circle(s * 4.2f, -28, 1, Gold, line, 0.6f);
                }

                Horn(v, new Vector2(-1.6f, -8), new Vector2(-13, 2), new Vector2(0, 10), new Vector2(13, 2), new Vector2(1.6f, -8), Vg.Darken(wood, 0.22f), line, 1.5f);
                v.Ellipse(0, 2.4f, 8.4f, 8, Vg.Darken(wood, 0.22f), line, 1.5f);
                v.Ellipse(-0.5f, 1.6f, 6.9f, 6.6f, wood);
                v.Circle(0, 0, 2.8f, Vg.Col(84, 50, 30), Vg.Col(250, 214, 130), 1);
                v.Line(-3, 6, 3, 6, Vg.Col(84, 50, 30), 1.6f);
                foreach (var x in new[] { -1.2f, 0f, 1.2f })
                    v.Line(x, 6, x * 0.8f, -23, Vg.Col(250, 242, 220), 0.5f);
                break;
            }

            case "acc_wateringcan":
            {
                var can = vg.At(hand + new Vector2(-4, 6), swing, 0.72f);
                can.Stretch = new Vector2(-can.Stretch.X, can.Stretch.Y);
                WateringCan(can, line);
                break;
            }
        }
    }

    /// <summary>Regadera de metal azul, con el pico hacia la izquierda y el origen en el centro del cuerpo.</summary>
    internal static void WateringCan(Vg v, uint line)
    {
        var col = Vg.Col(116, 176, 210);
        v.Arc(4, -5, 8, 8, MathF.PI * 1.02f, MathF.Tau * 0.98f, line, 3.8f);
        v.Arc(4, -5, 8, 8, MathF.PI * 1.02f, MathF.Tau * 0.98f, Vg.Col(222, 168, 88), 2);
        v.Line(-7, 2, -18, -8, line, 5);
        v.Line(-7, 2, -18, -8, Vg.Darken(col, 0.1f), 3.2f);
        v.Poly(new Vector2[] { new(-20.6f, -6), new(-15.4f, -11), new(-17.6f, -13.6f), new(-23, -8.6f) }, Vg.Lighten(col, 0.16f), line, 1.2f);
        foreach (var k in new[] { 0.25f, 0.5f, 0.75f })
        {
            var p = Vector2.Lerp(new Vector2(-22, -8), new Vector2(-17.4f, -12.4f), k);
            v.Circle(p.X, p.Y, 0.5f, line);
        }

        Solid(v, new Vector2(1, 0), new Vector2[] { new(-7.4f, -6), new(9.4f, -6), new(10.6f, 6), new(8, 8), new(1, 8.8f), new(-6, 8), new(-8.6f, 6) }, col, Vg.Darken(col, 0.22f), line, 1.5f, 0.9f);
        v.Ellipse(1, -6, 8.4f, 2.2f, Vg.Darken(col, 0.36f), line, 1.1f);
        v.Ellipse(1, -5.8f, 6.6f, 1.2f, Vg.Col(150, 214, 250));
        v.Curve(-5.4f, -2, -6.2f, 2, -5.6f, 5, Vg.WithAlpha(White, 0.7f), 1.6f);
        v.Curve(-8, 2.4f, 1, 5, 10.2f, 2.4f, Vg.Darken(col, 0.3f), 1);
        Blossom(v, 3.4f, 0.6f, 3, Vg.Col(255, 250, 244), Vg.Col(255, 210, 90), Vg.WithAlpha(line, 0.6f));
    }

    /// <summary>Lo que va al cuello, a la altura de la barbilla y por delante de la cabeza.</summary>
    private static void DrawNeck(Vg vg, MogLook look, Geo g, uint line, float time)
    {
        var ny = g.HeadY + g.HeadRy - 3;
        var w = Math.Max(TorsoOf(g).Half(TorsoOf(g).V(ny)), g.BodyRx * 0.72f);
        var k = Math.Clamp(g.BodyRx / 21f, 0.72f, 1.15f);
        var acc = AccessoryOf(look);
        uint scarf = acc switch
        {
            "acc_scarf" => Vg.Col(228, 70, 70),
            "acc_leafscarf" => Vg.Col(92, 170, 98),
            _ => look.GearForm switch { Form.Scholar => Vg.Col(80, 122, 204), Form.Chef => Vg.Col(232, 82, 70), Form.Adventurer => Vg.Col(98, 150, 78), _ => 0u },
        };

        // Collar que rodea el cuello con un poco de caída.
        void Collar(uint col, float h)
        {
            Span<Vector2> pts = stackalloc Vector2[18];
            for (var i = 0; i < 9; i++)
            {
                var u = -1 + (i / 4f);
                pts[i] = new Vector2(u * w, ny - (h / 2) + (3.4f * (1 - (u * u))));
                pts[17 - i] = new Vector2(u * w * 0.96f, ny + (h / 2) + (3.4f * (1 - (u * u))));
            }

            Solid(vg, new Vector2(0, ny + 2), pts, col, Vg.Darken(col, 0.2f), line, 1.3f, 0.93f, 0, -0.4f);
        }

        if (scarf != 0)
        {
            var leaf = acc == "acc_leafscarf";
            var side = leaf ? -1 : 1;
            var sway = MathF.Sin(time * 1.8f) * 1.2f;
            var x = side * w * 0.42f;
            var dark = Vg.Darken(scarf, 0.2f);
            Solid(vg, new Vector2(x + (side * 2), ny + 9), new Vector2[] { new(x - (3.6f * k), ny + 2), new(x + (3.6f * k), ny + 2), new(x + (side * 3) + (4 * k) + sway, ny + (16 * k)), new(x + (side * 3) - (4 * k) + sway, ny + (16.6f * k)) }, dark, Vg.Darken(scarf, 0.34f), line, 1.3f, 0.86f);
            foreach (var r in new[] { 0.5f, 0.72f })
                vg.Line(x - (3 * k) + (side * 3 * r) + (sway * r), ny + 2 + (14 * k * r), x + (3 * k) + (side * 3 * r) + (sway * r), ny + 2 + (13.6f * k * r), Vg.Lighten(scarf, 0.55f), 1.5f * k);
            for (var i = -1; i <= 1; i++)
                vg.Line(x + (side * 3) + (i * 2.4f * k) + sway, ny + (16.4f * k), x + (side * 3) + (i * 2.8f * k) + (sway * 1.3f), ny + (20 * k), line, 1.5f * k);

            Collar(scarf, 8.4f * k);
            for (var i = -3; i <= 3; i++)
            {
                var u = i / 4f;
                var y = ny + (3.4f * (1 - (u * u)));
                if (leaf)
                    Feather(vg, new Vector2((u * w) - 2, y + 1), new Vector2((u * w) + 3, y - 2), 1.6f, Vg.Col(186, 230, 130), Vg.Darken(scarf, 0.3f), 0.7f);
                else
                    vg.Curve((u * w) - 1, y - (2.6f * k), (u * w) + 1.4f, y, (u * w) - 0.6f, y + (2.8f * k), dark, 1.1f);
            }

            vg.Ellipse(x, ny + 2.6f, 4 * k, 4.4f * k, Vg.Lighten(scarf, 0.06f), line, 1.2f);
            vg.Curve(x - (1.6f * k), ny + 0.4f, x - (0.4f * k), ny + 2.4f, x - (1.4f * k), ny + 4.6f, dark, 1);
        }

        switch (acc)
        {
            case "acc_bowtie":
                Ribbon(vg, 0, ny + 2.4f, 0.95f * k, Vg.Col(76, 104, 196), line, false);
                foreach (var (x, y) in new[] { (-6f, -1f), (-4.6f, 3f), (6f, -1f), (4.6f, 3f) })
                    vg.Circle(x * k, ny + 2.4f + (y * k), 0.8f * k, Snow);
                break;
            case "acc_bell":
                Collar(Vg.Col(218, 62, 74), 4.4f * k);
                Jingle(vg.At(new Vector2(0, ny + (6.6f * k)), MathF.Sin(time * 4) * 0.2f), 0, 1, 4.6f * k, line);
                break;
            case "acc_pearls":
                for (var i = -5; i <= 5; i++)
                {
                    var u = i / 5.4f;
                    var y = ny + 0.6f + (4.6f * (1 - (u * u)));
                    var r = (2.4f - (MathF.Abs(u) * 0.7f)) * k;
                    vg.Circle(u * w, y, r, Vg.Col(222, 212, 216), line, 0.9f);
                    vg.Circle((u * w) - 0.3f, y - 0.4f, r * 0.72f, Vg.Col(254, 250, 246));
                    vg.Circle((u * w) - (r * 0.34f), y - (r * 0.44f), r * 0.26f, White);
                }

                break;
            case "acc_crystal":
            {
                Chain(vg, w, ny, k);
                var pulse = 0.5f + (0.5f * MathF.Sin(time * 2.5f));
                var y = ny + (4.6f * k);
                vg.Circle(0, y + (5 * k), 9 * k, Vg.Col(130, 210, 255, (int)(30 + (40 * pulse))));
                vg.Poly(new Vector2[] { new(0, y), new(3.8f * k, y + (4 * k)), new(2.6f * k, y + (8 * k)), new(0, y + (11.6f * k)), new(-2.6f * k, y + (8 * k)), new(-3.8f * k, y + (4 * k)) }, Vg.Col(96, 180, 244), line, 1.2f);
                vg.Poly(new Vector2[] { new(0, y + (0.8f * k)), new(-3 * k, y + (4 * k)), new(-2 * k, y + (7.6f * k)), new(0, y + (10.4f * k)) }, Vg.Col(186, 232, 255));
                vg.Line(-3 * k, y + (4 * k), 3.2f * k, y + (4 * k), Vg.Col(230, 248, 255), 0.8f);
                vg.Star(1.8f * k, y + (2 * k), 2.6f * pulse * k, White, time);
                break;
            }

            case "acc_bandana":
            {
                var col = Vg.Col(240, 126, 60);
                Horn(vg, new Vector2(-w * 0.62f, ny + 1), new Vector2(-w * 0.3f, ny + (8 * k)), new Vector2(0, ny + (15 * k)), new Vector2(w * 0.3f, ny + (8 * k)), new Vector2(w * 0.62f, ny + 1), Vg.Darken(col, 0.16f), line, 1.3f);
                Horn(vg, new Vector2(-w * 0.54f, ny + 1), new Vector2(-w * 0.27f, ny + (7 * k)), new Vector2(-0.4f, ny + (12.8f * k)), new Vector2(w * 0.2f, ny + (7 * k)), new Vector2(w * 0.44f, ny + 1), col);
                foreach (var (x, y) in new[] { (-4f, 6f), (3.6f, 6.4f), (0f, 9.6f) })
                {
                    vg.Circle(x * k, ny + (y * k), 1.5f * k, Vg.Col(255, 244, 224));
                    vg.Circle(x * k, ny + (y * k), 0.6f * k, col);
                }

                Collar(Vg.Lighten(col, 0.08f), 4.8f * k);
                break;
            }

            case "acc_medal":
            {
                var y = ny + (12 * k);
                vg.Poly(new Vector2[] { new(-7.4f * k, ny), new(-3.4f * k, ny + 1), new(1.4f * k, y - (3 * k)), new(-2 * k, y - (2 * k)) }, Vg.Col(76, 110, 216), line, 0.9f);
                vg.Poly(new Vector2[] { new(7.4f * k, ny), new(3.4f * k, ny + 1), new(-1.4f * k, y - (3 * k)), new(2 * k, y - (2 * k)) }, Vg.Col(220, 66, 74), line, 0.9f);
                vg.Circle(0, y, 5.8f * k, GoldDark, line, 1.2f);
                vg.Circle(-0.3f, y - 0.4f, 4.7f * k, Gold);
                vg.Ellipse(0, y, 3.7f * k, 3.7f * k, 0, Vg.Darken(Gold, 0.24f), 0.8f);
                vg.Star(0, y, 3 * k, Vg.Col(255, 250, 214), MathF.Sin(time) * 0.2f);
                break;
            }

            case "acc_dice":
            {
                Chain(vg, w, ny, k);
                var v = vg.At(new Vector2(0, ny + (11 * k)), MathF.Sin(time * 1.5f) * 0.25f, k);
                v.Poly(new Vector2[] { new(-5, -4), new(0, -6.6f), new(5, -4), new(5, 3.6f), new(0, 6.6f), new(-5, 3.6f) }, Vg.Col(214, 214, 226), line, 1.2f);
                v.Poly(new Vector2[] { new(-4.4f, -3.8f), new(0, -6), new(4.4f, -3.8f), new(0, -1.6f) }, White);
                v.Poly(new Vector2[] { new(-4.6f, -3), new(-0.4f, -0.8f), new(-0.4f, 5.6f), new(-4.6f, 3.2f) }, Vg.Col(248, 248, 252));
                v.Ellipse(0, -3.8f, 1.3f, 0.8f, Vg.Col(226, 60, 74));
                foreach (var (x, y) in new[] { (-3.6f, -0.8f), (-1.4f, 3f), (-2.5f, 1.1f), (1.6f, 3.2f), (3.6f, -1f) })
                    v.Circle(x, y, 0.8f, Vg.Col(60, 60, 90));
                break;
            }

            case "acc_cape":
                Collar(Vg.Col(206, 54, 68), 5 * k);
                vg.Circle(0, ny + 4, 4.6f * k, GoldDark, line, 1.2f);
                vg.Circle(-0.3f, ny + 3.6f, 3.6f * k, Gold);
                vg.Star(0, ny + 4, 2.7f * k, Vg.Col(255, 250, 214));
                break;
            case "acc_flower":
            {
                var o = new Vector2(-g.HeadRx * 0.64f, g.HeadY - (g.HeadRy * 0.66f));
                Feather(vg, o, o + new Vector2(-9, 4), 2.6f, Vg.Col(120, 190, 96), line, 0.9f, Vg.Col(74, 140, 66));
                Feather(vg, o, o + new Vector2(6, 7), 2.4f, Vg.Col(120, 190, 96), line, 0.9f, Vg.Col(74, 140, 66));
                Blossom(vg, o.X, o.Y, 7, Vg.Col(255, 252, 250), Vg.Col(255, 210, 80), line, MathF.Sin(time) * 0.08f);
                break;
            }

            case "acc_ribbon":
                Ribbon(vg, -g.HeadRx * 0.7f, g.HeadY - (g.HeadRy * 0.78f), 1.05f, Vg.Col(244, 118, 168), line);
                break;
        }
    }

    private static void Chain(Vg vg, float w, float ny, float k)
    {
        for (var i = -5; i <= 5; i++)
        {
            var u = i / 5.4f;
            vg.Circle(u * w * 0.8f, ny + (4.8f * k * (1 - (u * u))), 1.1f * k, i % 2 == 0 ? Gold : GoldDark);
        }
    }

    /// <summary>Cascos de música: van sobre la cabeza, por encima del sombrero.</summary>
    private static void DrawHeadphones(Vg vg, Geo g, uint line)
    {
        var dark = Vg.Col(78, 76, 104);
        var pink = Vg.Col(246, 124, 156);
        vg.Arc(0, g.HeadY - 2, g.HeadRx + 1, g.HeadRy + 1, MathF.PI + 0.2f, MathF.Tau - 0.2f, line, 6.4f);
        vg.Arc(0, g.HeadY - 2, g.HeadRx + 1, g.HeadRy + 1, MathF.PI + 0.2f, MathF.Tau - 0.2f, dark, 4.2f);
        vg.Arc(0, g.HeadY - 2.7f, g.HeadRx + 1, g.HeadRy + 1, MathF.PI + 0.6f, MathF.PI + 1.3f, Vg.Lighten(dark, 0.4f), 1.2f);
        foreach (var side in new[] { -1, 1 })
        {
            var x = side * g.HeadRx;
            vg.Ellipse(x - (side * 2.4f), g.HeadY - 1, 4, 8.6f, Vg.Col(58, 54, 76), line, 1.3f);
            vg.Ellipse(x + (side * 1.4f), g.HeadY - 1, 5, 8, Vg.Darken(pink, 0.2f), line, 1.5f);
            vg.Ellipse(x + (side * 1.2f) - 0.4f, g.HeadY - 1.6f, 3.9f, 6.6f, pink);
            vg.Heart(x + (side * 1.4f), g.HeadY - 1.2f, 2.5f, Snow);
            vg.Ellipse(x + (side * 1.4f) - 1.4f, g.HeadY - 6, 1.1f, 1, Vg.WithAlpha(White, 0.8f));
        }
    }

    /// <summary>Aura de la segunda evolución: dos halos dorados suaves y destellos que suben y se apagan.</summary>
    private static void AscendedAura(Vg vg, Geo g, float time)
    {
        var s = vg;
        s.Scale *= g.Size;
        var pulse = 0.5f + (MathF.Sin(time * 1.6f) * 0.5f);
        var cy = (g.HeadY + g.BodyY) * 0.5f;

        // Rayos de luz que giran despacio.
        for (var i = 0; i < 10; i++)
        {
            var a = (time * 0.12f) + (i * MathF.Tau / 10);
            var (r0, r1) = (g.HeadRx * 0.6f, g.HeadRx + 20 + (i % 2 * 6));
            Vector2 At(float ang, float r) => new(MathF.Cos(ang) * r, cy + (MathF.Sin(ang) * r * 1.3f));
            s.Poly(new[] { At(a, r0), At(a - 0.09f, r1), At(a + 0.09f, r1) }, Vg.Col(255, 232, 150, (int)(26 + (pulse * 18))));
        }

        s.Ellipse(0, cy, g.HeadRx + 18, (g.HeadRy * 2) + 18, Vg.Col(255, 220, 120, (int)(24 + (pulse * 20))));
        s.Ellipse(0, cy, g.HeadRx + 12, (g.HeadRy * 2) + 12, Vg.Col(255, 230, 145, (int)(24 + (pulse * 20))));
        s.Ellipse(0, cy, g.HeadRx + 6, (g.HeadRy * 2) + 5, Vg.Col(255, 240, 180, (int)(30 + (pulse * 24))));
        for (var i = 0; i < 6; i++)
        {
            var k = ((time * 0.35f) + (i / 6f)) % 1;
            var x = MathF.Sin((i * 2.1f) + (time * 0.5f)) * (g.HeadRx + 11);
            var y = cy + 22 - (k * 74);
            s.Star(x, y, (3 * (1 - k)) + 0.6f, Vg.Col(255, 244, 180, (int)(230 * (1 - k))), time + i);
        }
    }

    /// <summary>Un moogle de peluche en miniatura, con su costura y su pompón (accesorio de la forma clásica).</summary>
    private static void Plush(Vg vg, Vector2 c, uint line, float time)
    {
        var v = vg.At(c, MathF.Sin(time * 2) * 0.06f);
        var cloth = Vg.Col(252, 243, 226);
        var shade = Vg.Col(222, 204, 176);
        var stitch = Vg.Col(190, 146, 104);
        foreach (var side in new[] { -1, 1 })
        {
            Horn(v, new Vector2(side * 3, 0), new Vector2(side * 6, -7), new Vector2(side * 11.4f, -6), new Vector2(side * 10, 2), new Vector2(side * 4, 4), Vg.Col(160, 112, 212), line, 1);
            v.Ellipse(side * 3.2f, 10, 3.1f, 2.3f, shade, line, 1);
            v.Ellipse((side * 3.2f) - 0.2f, 9.6f, 2.3f, 1.5f, cloth);
        }

        v.Ellipse(0, 4, 5.6f, 6.2f, shade, line, 1.1f);
        v.Ellipse(-0.3f, 3.5f, 4.7f, 5.2f, cloth);
        foreach (var side in new[] { -1, 1 })
        {
            v.Ellipse(side * 5.4f, 3.4f, 2, 2.9f, cloth, line, 0.9f);
            Horn(v, new Vector2(side * 2, -9), new Vector2(side * 3.4f, -14), new Vector2(side * 7, -15), new Vector2(side * 8.6f, -10), new Vector2(side * 7, -6), cloth, line, 1);
            Horn(v, new Vector2(side * 3.6f, -9), new Vector2(side * 4.4f, -12), new Vector2(side * 6.6f, -13), new Vector2(side * 7.4f, -10), new Vector2(side * 6.4f, -7.4f), EarIn);
        }

        v.Line(0, -10, 0, -15, line, 1.4f);
        Fuzz(v, 0, -17, 2.8f, 2.8f, 9, 0.8f, 0, Vg.Col(200, 50, 46), line, 0.9f);
        v.Circle(-0.5f, -17.5f, 1.9f, Vg.Col(238, 86, 76));
        v.Ellipse(0, -5, 8, 6.4f, shade, line, 1.1f);
        v.Ellipse(-0.3f, -5.5f, 7, 5.4f, cloth);

        // Un ojo de botón y otro cosido, nariz y costuras.
        v.Circle(-3, -5.6f, 1.6f, Vg.Col(70, 60, 80), line, 0.6f);
        v.Circle(-3.4f, -5.6f, 0.3f, White);
        v.Circle(-2.6f, -5.6f, 0.3f, White);
        v.Line(1.8f, -6.8f, 4.2f, -4.4f, line, 1);
        v.Line(4.2f, -6.8f, 1.8f, -4.4f, line, 1);
        v.Ellipse(0, -3, 1.6f, 1.3f, Vg.Col(232, 98, 106), line, 0.7f);
        for (var i = 0; i < 3; i++)
            v.Line(-1.4f, 2 + (i * 2.1f), 1.4f, 2.3f + (i * 2.1f), stitch, 0.8f);
        v.Line(0, 0.8f, 0, 7.6f, stitch, 0.7f);
    }

    /// <summary>Heridas de aventura: una tirita (leve), dos en cruz (moderada) y una venda en la cabeza (grave).</summary>
    private static void DrawBandages(Vg vg, int level, Geo g, float hy, uint line)
    {
        // Un rasguño al lado de la tirita.
        var x = g.HeadRx * 0.6f;
        Plaster(vg, x, hy + (g.HeadRy * 0.34f), -0.2f, line);
        if (level >= 2)
        {
            Plaster(vg, -g.HeadRx * 0.46f, hy - (g.HeadRy * 0.38f), 0.8f, line);
            Plaster(vg, -g.HeadRx * 0.46f, hy - (g.HeadRy * 0.38f), -0.75f, line);
            foreach (var i in new[] { 0, 1, 2 })
                vg.Line((-g.HeadRx * 0.72f) + (i * 2.4f), hy + (g.HeadRy * 0.3f), (-g.HeadRx * 0.72f) + 2 + (i * 2.4f), hy + (g.HeadRy * 0.46f), Vg.Col(216, 110, 110, 200), 1.1f);
        }

        if (level < 3)
            return;

        // Venda alrededor de la frente, con el nudo a un lado.
        var cloth = Vg.Col(252, 250, 244);
        var kx = g.HeadRx * 0.78f;
        var y = hy - (g.HeadRy * 0.56f);
        vg.Poly(new Vector2[] { new(kx, y), new(kx + 10, y - 7), new(kx + 11, y - 2), new(kx + 3, y + 2) }, cloth, line, 1.1f);
        vg.Poly(new Vector2[] { new(kx, y + 1), new(kx + 10, y + 6), new(kx + 6, y + 9), new(kx - 1, y + 4) }, Vg.Col(228, 222, 210), line, 1.1f);
        Span<Vector2> pts = stackalloc Vector2[18];
        for (var i = 0; i < 9; i++)
        {
            var u = -1 + (i / 4f);
            pts[i] = new Vector2(u * g.HeadRx * 0.7f, y - 3.6f - (3 * (1 - (u * u))));
            pts[17 - i] = new Vector2(u * g.HeadRx * 0.86f, y + 3.6f - (2.4f * (1 - (u * u))));
        }

        Solid(vg, new Vector2(0, y - 2.6f), pts, cloth, Vg.Col(226, 220, 208), line, 1.2f, 0.95f, 0, -0.4f);
        foreach (var u in new[] { -0.5f, -0.05f, 0.4f })
            vg.Line(u * g.HeadRx, y + 1, (u + 0.16f) * g.HeadRx, y - 5.4f, Vg.Col(206, 198, 184), 0.9f);
        vg.Circle(kx, y + 0.6f, 2.7f, cloth, line, 1.1f);
        vg.Ellipse(-g.HeadRx * 0.22f, y - 2.6f, 2.8f, 1.8f, Vg.Col(236, 150, 146, 190));
    }
}
