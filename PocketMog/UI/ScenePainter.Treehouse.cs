using System;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El Club del Gran Árbol por dentro: el hueco del tronco, con sus baldas de tesoros, la ardilla Avellana y la escala que sube a la copa.</summary>
public static partial class ScenePainter
{
    /// <summary>Dónde va cada tesoro (el centro), en el orden de <see cref="TownSim.Treasures"/>.</summary>
    public static readonly Vector2[] ClubSpots =
    {
        new(78, 92), new(154, 92), new(230, 92), new(78, 186), new(154, 186), new(230, 186), new(500, 92), new(576, 92), new(500, 186), new(576, 186),
    };

    private static void TreehouseInside(Ctx c, TownRoom r, TownSim town)
    {
        var v = c.Vg;
        var w = r.Width;
        var wood = Vg.Col(206, 156, 108);
        var dark = Vg.Darken(wood, 0.3f);
        Shell(c, w, wood, Wallpaper.Plain, 0, Vg.Col(176, 124, 82), 0, Vg.Col(120, 82, 58));

        // Las vetas del tronco, de arriba abajo, y los nudos.
        for (var i = 0; i < 26; i++)
        {
            var x = (i * w / 25) + (Rnd(i, 71) * 14) - 7;
            var bend = (Rnd(i, 72) - 0.5f) * 40;
            v.Curve(x, WallTop, x + bend, 90, x + (bend * 0.3f), FloorLine - 8, Vg.WithAlpha(dark, 0.32f + (Rnd(i, 73) * 0.3f)), 1.4f + (Rnd(i, 74) * 1.8f));
            if (i % 3 == 0)
                v.Curve(x + 5, WallTop, x + 5 + bend, 90, x + 5 + (bend * 0.3f), FloorLine - 8, Vg.Col(255, 226, 178, 90), 2);
        }

        foreach (var (x, y, k) in new[] { (292f, 34f, 1f), (446f, 150f, 0.8f), (30f, 140f, 0.7f), (726f, 60f, 0.9f), (620f, 214f, 0.6f) })
        {
            var n = Stand(c, x, y, k);
            for (var i = 3; i >= 1; i--)
                n.Ellipse(0, 0, i * 5, i * 6.4f, i % 2 == 1 ? Vg.Darken(wood, 0.2f) : Vg.Darken(wood, 0.08f), Vg.WithAlpha(dark, 0.7f), 1.2f);
        }

        // Los bordes del hueco, redondeados, con musgo y setas.
        foreach (var s in new[] { 0, 1 })
        {
            var e = v.At(new Vector2(s == 0 ? 0 : w, 0));
            if (s == 1)
                e.Stretch *= new Vector2(-1, 1);
            e.Fan(new Vector2(-6, 90), Craft.Soft(new(-14, -60), new(34, -50), new(12, 40), new(6, 110), new(10, 180), new(36, 236), new(-14, 240)), Vg.Darken(wood, 0.34f), Craft.L, 2);
            e.Curve(24, -30, 4, 60, 4, 150, Vg.Col(230, 184, 134, 130), 2.4f);
            foreach (var (y, k) in new[] { (206f, 1f), (150f, 0.7f) })
            {
                for (var i = 0; i < 4; i++)
                    e.Ellipse((14 - (i * 5)) * k, y + (i % 2 * 4), 8 * k, 5 * k, i % 2 == 0 ? Vg.Col(122, 178, 92) : Vg.Col(98, 154, 80));
                foreach (var i in new[] { 0, 1 })
                {
                    var m = e.At(new Vector2(12 - (i * 9), y - 2), 0, k * (1 - (i * 0.24f)));
                    Craft.Round(m, -2.4f, -9, 2.4f, 1, 1.6f, Craft.Linen, Craft.L, 1.2f);
                    m.Fan(new Vector2(0, -10), Craft.Soft(new(-8, -8), new(-5, -15), new(0, -17), new(5, -15), new(8, -8)), i == 0 ? Vg.Col(232, 96, 90) : Vg.Col(240, 170, 90), Craft.L, 1.4f);
                    m.Circle(-2.4f, -12.6f, 1.3f, Craft.White);
                    m.Circle(2.8f, -11.4f, 1, Craft.White);
                }
            }
        }

        // La ventana redonda: la copa por fuera, con su cielo.
        RoundWindow(c, 364, 92, 50);

        // Las baldas, cada una con su letrerito.
        foreach (var (x0, x1) in new[] { (34f, 272f), (456f, 620f) })
        {
            foreach (var y in new[] { 116f, 210f })
            {
                foreach (var x in new[] { x0 + 14, x1 - 14 })
                {
                    v.Line(x, y + 4, x, y + 20, Craft.L, 5.4f);
                    v.Line(x, y + 4, x, y + 20, Craft.Walnut, 3);
                    v.Curve(x, y + 20, x + (x < (x0 + x1) / 2 ? 14 : -14), y + 16, x + (x < (x0 + x1) / 2 ? 16 : -16), y + 6, Craft.Walnut, 3);
                }

                Craft.Wood(v, x0, y, x1, y + 8, Craft.Oak, 2, false, 1.8f);
                v.Ellipse((x0 + x1) / 2, y + 12, (x1 - x0) / 2, 4, Vg.Col(60, 34, 24, 50));
            }
        }

        for (var i = 0; i < ClubSpots.Length; i++)
        {
            var id = TownSim.Treasures[i].Id;
            var at = Stand(c, ClubSpots[i].X, ClubSpots[i].Y - 7, 1.42f);
            if (town.InClub(id))
                ClubPainter.Treasure(at, id, c.T + i);
            else
                ClubPainter.Missing(at, c.T, i);
        }

        // La escala de cuerda que sube por el agujero del techo.
        var hole = Stand(c, 686, 8);
        hole.Ellipse(0, -14, 48, 17, Vg.Col(76, 48, 40), Craft.L, 2.4f);
        hole.Ellipse(0, -17, 41, 12, Vg.Mix(Vg.Col(60, 74, 128), Vg.Col(176, 224, 244), c.Day));
        for (var i = 0; i < 7; i++)
            MogPainter.Leaf(hole.At(new Vector2(-40 + (i * 13.4f), -21 - (MathF.Sin(i * 1.7f) * 4)), 2.6f + (i * 0.4f)), new Vector2(0, -13), 5, i % 2 == 0 ? Vg.Col(120, 184, 98) : Vg.Col(94, 158, 84), Vg.Col(56, 104, 58));
        v.Beam(686, -4, 66, 700, 250, 128, Vg.Col(255, 246, 196, (int)(20 + (56 * c.Day))));
        var sway = MathF.Sin(c.T * 0.8f) * 3;
        foreach (var x in new[] { -19f, 19f })
        {
            v.Curve(686 + x, -8, 686 + x + sway, 130, 686 + x + (sway * 0.4f), 252, Craft.L, 5);
            v.Curve(686 + x, -8, 686 + x + sway, 130, 686 + x + (sway * 0.4f), 252, Vg.Col(232, 202, 150), 3);
        }

        for (var i = 0; i < 9; i++)
        {
            var y = 12 + (i * 27);
            var dx = sway * MathF.Sin(y / 252f * MathF.PI) * 0.6f;
            Craft.Wood(v, 663 + dx, y, 709 + dx, y + 7, i % 2 == 0 ? Craft.Oak : Vg.Lighten(Craft.Oak, 0.12f), 2, false, 1.6f);
        }

        var sign = Stand(c, 686, 268).At(Vector2.Zero, 0.03f);
        Craft.Wood(sign, 34, -44, 40, 6, Craft.Walnut, 1.2f, true, 1.5f);
        Craft.Wood(sign, 18, -62, 58, -38, Craft.Oak, 3, false, 1.7f);
        sign.Tri(38, -59, 30, -48, 46, -48, Vg.Col(255, 226, 120), Craft.L, 1.4f);
        sign.Rect(35.4f, -49, 40.6f, -42, Vg.Col(255, 226, 120), Craft.L, 1.2f);
        sign.Rect(36.2f, -50, 39.8f, -44, Vg.Col(255, 226, 120));

        // Alfombra de hojas, cojines y la guirnalda.
        Carpet(c, 330, 344, 176, 27, Vg.Col(120, 164, 92), Vg.Col(238, 214, 140));
        for (var i = 0; i < 6; i++)
            MogPainter.Leaf(Stand(c, 210 + (i * 48), 344 + (i % 2 * 8)).At(Vector2.Zero, i * 1.1f), new Vector2(0, -13), 5, Vg.Col(154, 196, 116), Vg.Col(92, 140, 76));
        Craft.Pillow(Stand(c, 160, 288).At(Vector2.Zero, -0.06f), 0, 0, 48, 24, Vg.Col(240, 150, 120), Craft.Gold);
        Craft.Pillow(Stand(c, 494, 290).At(Vector2.Zero, 0.07f), 0, 0, 46, 23, Vg.Col(120, 160, 214), Craft.Linen);
        var last = new Vector2(30, 6);
        for (var i = 1; i <= 5; i++)
        {
            var next = new Vector2(30 + (i * 124), 6 + (i % 2 * 5));
            v.Curve(last.X, last.Y, (last.X + next.X) / 2, 34, next.X, next.Y, Craft.L, 1.8f);
            for (var k = 1; k < 5; k++)
            {
                var p = MogPainter.Quad(last, new Vector2((last.X + next.X) / 2, 34), next, k / 5f);
                var glow = 0.6f + (0.4f * MathF.Sin((c.T * 2.4f) + (i * 3) + k));
                var col = Vg.Hsv(0.02f + (((i * 4) + k) * 0.13f), 0.5f, 1);
                v.Ellipse(p.X, p.Y + 6, 4, 5.6f, Vg.Mix(Vg.Darken(col, 0.25f), Vg.Lighten(col, 0.4f), glow), Craft.L, 1.2f);
                Craft.Round(v, p.X - 2, p.Y - 1.4f, p.X + 2, p.Y + 2, 0.8f, Craft.Walnut);
                c.Light(p.X, p.Y + 6, 5 * glow, col);
            }

            last = next;
        }

        // El tocón de Avellana, con sus bellotas.
        var st = Stand(c, r.Host.X, r.Host.Y + 22);
        Craft.Shadow(st, 0, 2, 50, 7);
        var bark = Vg.Col(140, 96, 66);
        st.Fan(new Vector2(0, -8), Craft.Soft(new(-46, 3), new(-37, -10), new(-35, -24), new(35, -24), new(37, -10), new(46, 3), new(0, 6)), bark, Craft.L, 2.1f);
        for (var i = 0; i < 6; i++)
            st.Curve(-28 + (i * 11), -20, -29 + (i * 11.4f), -10, -33 + (i * 13), 1, Vg.Darken(bark, 0.26f), 1.6f);
        st.Ellipse(0, -24, 35, 8.4f, Vg.Col(232, 190, 138), Craft.L, 1.9f);
        st.Ellipse(0, -24, 24, 5.6f, 0, Vg.Col(190, 142, 96), 1.4f);
        st.Ellipse(0, -24, 12, 2.8f, 0, Vg.Col(190, 142, 96), 1.3f);
        ClubPainter.Squirrel(st.At(new Vector2(-2, -22)), c.T, TreehouseTalk);
        foreach (var (x, y) in new[] { (-54f, 6f), (50f, 8f), (62f, 4f) })
            Acorn(c, r.Host.X + x, r.Host.Y + 22 + y, 1.3f);
    }

    /// <summary>Avellana está hablando: mueve la boca.</summary>
    public static bool TreehouseTalk { get; set; }

    /// <summary>Ventana de ojo de buey con la copa del árbol, los pájaros y el cielo de la hora que es.</summary>
    private static void RoundWindow(Ctx c, float x, float y, float r)
    {
        var v = Stand(c, x, y);
        v.Circle(0, 2, r + 9, Vg.Col(60, 34, 24, 90));
        v.Circle(0, 0, r + 8, Craft.Walnut, Craft.L, 2.4f);
        v.Circle(0, 0, r + 4, Craft.Oak);
        var sky = Vg.Mix(Vg.Col(44, 54, 110), Vg.Col(158, 214, 244), c.Day);
        v.Circle(0, 0, r, sky, Craft.L, 2);
        if (c.Day < 0.5f)
        {
            for (var i = 0; i < 9; i++)
            {
                var a = i * 2.4f;
                v.Star(MathF.Cos(a) * r * (0.2f + (i * 0.07f)), (MathF.Sin(a) * r * (0.2f + (i * 0.07f))) - 8, 1.6f + MathF.Abs(MathF.Sin(c.T + i)), Vg.Col(255, 246, 200));
            }
        }
        else
        {
            v.Ellipse(-14, -16, 14, 5, Craft.White);
            v.Ellipse(-6, -20, 9, 5, Craft.White);
            v.Ellipse(20, -6, 11, 4, Vg.Col(255, 255, 255, 220));
        }

        // Las ramas de fuera, dentro del cristal.
        var leaf = Vg.Mix(Vg.Col(44, 84, 74), Vg.Col(122, 184, 98), 0.25f + (c.Day * 0.75f));
        for (var i = 0; i < 9; i++)
        {
            var a = 0.35f + (i * 0.3f);
            var (s, k) = MathF.SinCos(a);
            var sw = MathF.Sin((c.T * 1.2f) + i) * 1.6f;
            v.Circle((k * r * 0.7f) + sw, s * r * 0.7f, r * 0.27f, i % 2 == 0 ? leaf : Vg.Darken(leaf, 0.1f));
        }

        for (var i = 0; i < 7; i++)
        {
            var a = 0.5f + (i * 0.36f);
            var (s, k) = MathF.SinCos(a);
            v.Curve((k * r * 0.62f) - 5, (s * r * 0.6f) - 2, k * r * 0.62f, (s * r * 0.6f) - 7, (k * r * 0.62f) + 5, (s * r * 0.6f) - 2, Vg.Lighten(leaf, 0.28f), 1.7f);
        }

        // Un pajarito que se asoma.
        var hop = MathF.Abs(MathF.Sin(c.T * 1.3f)) * 2;
        var b = v.At(new Vector2(-14, 12 - hop));
        b.Ellipse(0, 0, 9, 8, Vg.Col(104, 168, 224), Craft.L, 1.6f);
        b.Ellipse(1, 3, 5.6f, 4.6f, Vg.Col(255, 240, 214));
        b.Tri(-8, -1, -16, -4, -14, 3, Vg.Col(80, 136, 200), Craft.L, 1.3f);
        b.Circle(4, -2.4f, 1.4f, Craft.L);
        b.Tri(8, -1.6f, 13, 0.4f, 8, 2, Craft.Gold, Craft.L, 1);
        v.Line(-r, 0, r, 0, Craft.L, 5);
        v.Line(0, -r, 0, r, Craft.L, 5);
        v.Line(-r, 0, r, 0, Craft.Oak, 2.8f);
        v.Line(0, -r, 0, r, Craft.Oak, 2.8f);
        v.Arc(0, 0, r - 6, r - 6, 3.5f, 4.5f, Vg.Col(255, 255, 255, 150), 3);
        Craft.Wood(v, -r - 6, r + 1, r + 6, r + 10, Craft.Walnut, 2, false, 1.7f);
        for (var i = 0; i < 6; i++)
            MogPainter.Blossom(v, -36 + (i * 14.4f), r - 2 - (i % 2 * 3), 5.4f, i % 3 == 0 ? Vg.Col(255, 150, 176) : i % 3 == 1 ? Vg.Col(255, 226, 120) : Vg.Col(196, 170, 240), Craft.White, Craft.L);
        c.Light(x, y, 20, Vg.Col(255, 220, 140));
    }
}
