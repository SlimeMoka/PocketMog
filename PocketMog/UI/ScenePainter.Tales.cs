using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los dibujos de las historias, los casos y los recados nuevos: huellas, pistas, cosas rotas, escondites y rompecabezas.</summary>
public static partial class ScenePainter
{
    /// <summary>Una huella vista desde arriba, mirando hacia arriba: almohadilla y tres dedos.</summary>
    public static void Paw(Vg v, float r, uint col)
    {
        v.Fan(new Vector2(0, r * 0.3f), Craft.Soft(new(-r * 0.72f, r * 0.5f), new(-r * 0.4f, -r * 0.12f), new(0, -r * 0.26f), new(r * 0.4f, -r * 0.12f), new(r * 0.72f, r * 0.5f), new(0, r * 0.86f)), col);
        foreach (var (x, y) in new[] { (-0.72f, -0.36f), (0f, -0.76f), (0.72f, -0.36f) })
            v.Ellipse(x * r, y * r, r * 0.27f, r * 0.36f, col);
    }

    /// <summary>El rastro que va de un punto a otro, pisada a pisada.</summary>
    public static void Track(ImDrawListPtr dl, TownCam cam, Vector2 from, Vector2 to, float t)
    {
        var d = to - from;
        var len = d.Length();
        if (len < 1)
            return;
        var turn = MathF.Atan2(d.Y, d.X) + (MathF.PI / 2);
        var side = new Vector2(-d.Y, d.X) / len;
        var n = (int)(len / 21);
        for (var i = 1; i < n; i++)
        {
            var at = from + (d * i / n) + (side * (i % 2 == 0 ? 5 : -5));
            if (!cam.Sees(at.X, at.Y, 12, 12))
                continue;

            // Una luz las recorre, para que se vea hacia dónde van.
            var wave = MathF.Max(0, MathF.Sin((t * 3) - (i * 0.5f)));
            var v = new Vg(dl, cam.ToScreen(at), cam.Scale).At(Vector2.Zero, turn);
            Paw(v.At(new Vector2(0.6f, 1), 0), 6.4f, Vg.Col(255, 255, 255, 70));
            Paw(v, 6.4f, Vg.Mix(Vg.Col(108, 74, 62, 190), Vg.Col(255, 196, 92, 240), wave * 0.8f));
        }
    }

    /// <summary>Una lupa con su brillo.</summary>
    public static void Lens(Vg v, float t)
    {
        var turn = MathF.Sin(t * 1.8f) * 0.1f;
        var g = v.At(Vector2.Zero, turn);
        g.Line(5, 6, 13, 15, Craft.L, 7);
        g.Line(5, 6, 13, 15, Craft.Walnut, 4.4f);
        g.Line(5.4f, 5.4f, 12, 13, Vg.Lighten(Craft.Walnut, 0.4f), 1.2f);
        g.Circle(-2, -3, 11, Craft.Gold, Craft.L, 1.7f);
        g.Circle(-2, -3, 8.2f, Vg.Col(176, 226, 246), Craft.L, 1.2f);
        g.Arc(-2, -3, 5.6f, 5.6f, 3.3f, 4.6f, Craft.White, 2);
        g.Circle(2, 1, 1.3f, Vg.Col(255, 255, 255, 200));
    }

    /// <summary>Algo que mirar: una lupa que flota sobre un corro de destellos (apagada si no es la hora).</summary>
    public static void LookMark(Vg v, float t, bool open)
    {
        var k = 0.5f + (0.5f * MathF.Sin(t * 2.6f));
        var glow = open ? Vg.Col(255, 226, 130) : Vg.Col(150, 170, 230);
        v.Ellipse(0, 0, 17 + (k * 4), 6 + (k * 1.4f), Vg.WithAlpha(glow, 0.28f), Vg.WithAlpha(glow, 0.75f), 1.5f);
        v.Ellipse(0, 0, 9, 3, Vg.WithAlpha(glow, 0.5f));
        for (var i = 0; i < 4; i++)
        {
            var f = ((t * 0.5f) + (i / 4f)) % 1;
            v.Star(-13 + (i * 8.6f), -4 - (f * 26), 3.4f * MathF.Sin(f * MathF.PI), Vg.WithAlpha(glow, 0.9f), t + i);
        }

        var up = v.At(new Vector2(0, -34 - (k * 4)), 0, 1.05f);
        Lens(up, t);
        if (open)
            return;

        // De noche: una lunita al lado.
        up.Circle(15, -13, 6.4f, Vg.Col(255, 232, 160), Craft.L, 1.2f);
        up.Circle(18, -15, 5.2f, Vg.Col(86, 92, 150));
    }

    /// <summary>Lo que hay en el suelo en una pista: huellas grandes o pequeñas, migas o papeles.</summary>
    public static void ClueOnGround(Vg v, string says, float t, bool open)
    {
        switch (says)
        {
            case "big" or "small":
                var r = says == "big" ? 9.4f : 5.6f;
                for (var i = 0; i < 4; i++)
                    Paw(v.At(new Vector2(-27 + (i * 18), i % 2 == 0 ? 3 : -4), 1.35f), r, Vg.Col(104, 70, 60, 210));
                break;
            case "crumbs":
                for (var i = 0; i < 9; i++)
                {
                    var (x, y) = (-26 + (i * 6.6f), MathF.Sin(i * 2.3f) * 5);
                    v.Ellipse(x, y, 2.4f + (i % 3), 1.8f + (i % 2), Vg.Col(222, 168, 98), Craft.L, 0.9f);
                    v.Circle(x - 0.8f, y - 0.8f, 0.7f, Vg.Col(255, 226, 168));
                }

                break;
            default:
                foreach (var (x, y, a) in new[] { (-20f, 2f, -0.3f), (-3f, -4f, 0.25f), (16f, 3f, 0.7f) })
                    Scrap(v.At(new Vector2(x, y), a), 1);
                break;
        }

        LookMark(v.At(new Vector2(0, -2)), t, open);
    }

    private static void Scrap(Vg v, float k)
    {
        v.Poly(new Vector2[] { new(-7 * k, -5 * k), new(4 * k, -6 * k), new(7 * k, -2 * k), new(5 * k, 5 * k), new(-1 * k, 3.4f * k), new(-6 * k, 5 * k) }, Vg.Col(253, 246, 226), Craft.L, 1.1f);
        v.Line(-4 * k, -2.4f * k, 3 * k, -3 * k, Vg.Col(110, 120, 176), 1);
        v.Line(-4 * k, 0.4f * k, 2 * k, 0, Vg.Col(110, 120, 176), 1);
    }

    /// <summary>El dibujo de una costumbre, para el cuaderno: tamaño de huella, hora y rastro. Mide unos 34 de lado.</summary>
    public static void Trait(Vg v, string kind, string says)
    {
        if (kind == "rumor")
        {
            v.Ellipse(0, -2, 14, 10, Craft.White, Craft.L, 1.6f);
            v.Tri(-6, 6, 1, 7, -8, 14, Craft.White, Craft.L, 1.4f);
            v.Tri(-5, 5, 1, 6, -6, 11, Craft.White);
            foreach (var x in new[] { -5.6f, 0f, 5.6f })
                v.Circle(x, -2, 1.7f, Vg.Col(110, 96, 150));
            return;
        }

        switch (says)
        {
            case "big" or "small":
                v.Circle(0, 0, 15, Vg.Col(250, 226, 178), Craft.L, 1.5f);
                Paw(v.At(new Vector2(0, 1)), says == "big" ? 11.4f : 6, Vg.Col(140, 86, 62));
                break;
            case "early":
                v.Circle(0, 0, 15, Vg.Col(150, 212, 244), Craft.L, 1.5f);
                for (var i = 0; i < 8; i++)
                {
                    var (s, c) = MathF.SinCos(i * MathF.Tau / 8);
                    v.Line(c * 8.4f, s * 8.4f, c * 12, s * 12, Vg.Col(255, 186, 62), 2.6f);
                }

                v.Circle(0, 0, 7, Vg.Col(255, 220, 96), Vg.Col(214, 130, 44), 1.2f);
                v.Ellipse(-2, -2.6f, 2.6f, 1.8f, Vg.Col(255, 250, 214));
                break;
            case "late":
                v.Circle(0, 0, 15, Vg.Col(70, 74, 138), Craft.L, 1.5f);
                v.Circle(-1, 1, 8.4f, Vg.Col(255, 232, 156), Craft.L, 1);
                v.Circle(3.4f, -1.4f, 7.4f, Vg.Col(70, 74, 138));
                v.Star(7, -6, 3.2f, Craft.White);
                v.Star(4, 6, 2.2f, Vg.Col(255, 236, 170));
                break;
            case "crumbs":
                v.Circle(0, 0, 15, Vg.Col(196, 228, 178), Craft.L, 1.5f);
                v.Circle(-1, 0, 9.4f, Vg.Col(222, 164, 94), Craft.L, 1.3f);
                v.Circle(8, -6, 5, Vg.Col(196, 228, 178));
                foreach (var (x, y) in new[] { (-5f, -3f), (0f, 3f), (-5f, 4.6f), (1f, -4f) })
                    v.Circle(x, y, 1.6f, Vg.Col(104, 62, 50));
                v.Circle(9, 7, 1.7f, Vg.Col(222, 164, 94), Craft.L, 0.8f);
                break;
            default:
                v.Circle(0, 0, 15, Vg.Col(222, 206, 240), Craft.L, 1.5f);
                Scrap(v.At(new Vector2(0, 0), -0.14f), 1.5f);
                break;
        }
    }

    /// <summary>Algo roto del pueblo («branch»: una valla; «stone»: un farolillo de piedra), o ya arreglado.</summary>
    public static void Broken(Vg v, string item, bool fixedNow, float t)
    {
        Craft.Shadow(v, 0, 1, 34, 6);
        if (item == "branch")
        {
            for (var i = 0; i < 4; i++)
            {
                var hurt = !fixedNow && i is 1 or 2 && !fixedNow;
                var post = v.At(new Vector2(-27 + (i * 18), 0), hurt ? (i == 1 ? -0.36f : 0.5f) : 0);
                var h = hurt && i == 2 ? 19 : 34;
                post.Fan(new Vector2(0, -h / 2f), new Vector2[] { new(-5, 0), new(-5, -h + 5), new(0, -h - 1), new(5, -h + 5), new(5, 0) }, i % 2 == 0 ? Craft.Oak : Vg.Lighten(Craft.Oak, 0.14f), Craft.L, 1.6f);
                post.Line(-2, -3, -2, -h + 6, Vg.Darken(Craft.Oak, 0.2f), 1);
                post.Line(2.4f, -5, 2.4f, -h + 9, Vg.Lighten(Craft.Oak, 0.4f), 1);
                if (hurt && i == 2)
                    post.Poly(new Vector2[] { new(-5, -h + 5), new(-2, -h - 3), new(0, -h + 3), new(3, -h - 2), new(5, -h + 5) }, Vg.Lighten(Craft.Oak, 0.42f), Craft.L, 1.2f);
            }

            foreach (var y in new[] { -11f, -25f })
            {
                if (fixedNow)
                {
                    Craft.Wood(v, -34, y - 2.6f, 34, y + 2.6f, Craft.Walnut, 1.4f, false, 1.4f);
                    for (var i = 0; i < 4; i++)
                        Craft.Knob(v, -27 + (i * 18), y, 1.5f, Vg.Col(206, 212, 226));
                    continue;
                }

                Craft.Wood(v, -34, y - 2.6f, -16, y + 2.6f, Craft.Walnut, 1.4f, false, 1.4f);
                Craft.Wood(v.At(new Vector2(25, y), y < -20 ? 0.5f : -0.1f), -7, -2.6f, 11, 2.6f, Craft.Walnut, 1.4f, false, 1.4f);
            }

            if (!fixedNow)
            {
                Craft.Wood(v.At(new Vector2(2, -3), 0.14f), -13, -2.4f, 13, 2.4f, Craft.Walnut, 1.4f, false, 1.3f);
                foreach (var (x, y) in new[] { (-12f, 3f), (14f, 4f), (20f, 1f) })
                    v.Line(x, y, x + 5, y - 2, Vg.Lighten(Craft.Oak, 0.3f), 1.8f);
            }
        }
        else
        {
            var stone = Vg.Col(184, 180, 188);
            Craft.Block(v, -15, -8, 15, 1, 2, stone, 1.6f);
            if (fixedNow)
            {
                Craft.Block(v, -5.4f, -24, 5.4f, -8, 1.6f, Vg.Darken(stone, 0.06f), 1.5f);
                Craft.Block(v, -12, -29, 12, -24, 1.6f, stone, 1.5f);
                v.Soft(0, -36, 30, 28, Vg.Col(255, 206, 110), 0.4f);
                Craft.Block(v, -9, -43, 9, -29, 1.6f, Vg.Lighten(stone, 0.08f), 1.5f);
                Craft.Round(v, -5.4f, -41, 5.4f, -30.6f, 1.6f, Vg.Col(92, 56, 50), Craft.L, 1.1f);
                Craft.Flame(v, 0, -31, 4.6f, 9, t);
                v.Fan(new Vector2(0, -47), Craft.Soft(new(-17, -42), new(-8, -50), new(0, -53), new(8, -50), new(17, -42), new(0, -44)), Vg.Darken(stone, 0.12f), Craft.L, 1.6f);
                Craft.Knob(v, 0, -54, 2.6f, stone);
            }
            else
            {
                Craft.Block(v, -5.4f, -17, 5.4f, -8, 1.6f, Vg.Darken(stone, 0.06f), 1.5f);
                v.Poly(new Vector2[] { new(-5.4f, -16), new(-3, -20), new(0, -16), new(2, -19.6f), new(5.4f, -16) }, Vg.Lighten(stone, 0.2f), Craft.L, 1.2f);
                var box = v.At(new Vector2(24, -6), 1.2f);
                Craft.Block(box, -9, -7, 9, 7, 1.6f, Vg.Lighten(stone, 0.08f), 1.5f);
                Craft.Round(box, -5.4f, -5, 5.4f, 5, 1.6f, Vg.Col(70, 52, 60), Craft.L, 1.1f);
                var roof = v.At(new Vector2(-25, -2), -0.5f);
                roof.Fan(new Vector2(0, -4), Craft.Soft(new(-15, 1), new(-8, -6), new(0, -9), new(8, -6), new(15, 1), new(0, -1)), Vg.Darken(stone, 0.12f), Craft.L, 1.6f);
                foreach (var (x, y, r) in new[] { (9f, 3f, 3f), (14f, 5f, 2f), (-10f, 5f, 2.4f) })
                    v.Circle(x, y, r, stone, Craft.L, 1);
            }
        }

        if (fixedNow)
            return;

        // Un martillo flotando: aquí hay faena.
        var k = MathF.Sin(t * 5);
        var tool = v.At(new Vector2(2, -60), -0.3f + (MathF.Max(0, k) * 0.7f), 0.9f);
        tool.Line(0, 9, 0, -9, Craft.L, 5);
        tool.Line(0, 9, 0, -9, Craft.Oak, 3);
        Craft.Block(tool, -9, -16, 9, -8, 1.8f, Vg.Col(190, 198, 218), 1.5f);
    }

    private static readonly (string Fur, string Pom, string Wings)[] KidLooks = { ("fur_cream", "pom_red", "wing_orange"), ("fur_cocoa", "pom_green", "wing_teal"), ("fur_gray", "pom_orange", "wing_bat") };

    /// <summary>Un pequeño que juega al escondite: se asoma, se ríe por lo bajo y se vuelve a meter.</summary>
    public static void Kid(Vg v, int index, float t, float side, bool near)
    {
        var (fur, pom, wings) = KidLooks[index % KidLooks.Length];
        var peek = MathF.Max(0, MathF.Sin((t * 0.9f) + (index * 2.1f)));
        var at = v.At(new Vector2(side * (7 + (peek * 9)), near ? -MathF.Abs(MathF.Sin(t * 9)) * 3 : 0), side * 0.1f * peek);
        var pose = MogPose.Neutral;
        pose.Eyes = near ? Eyes.Happy : Eyes.Open;
        pose.Mouth = near ? Mouth.Open : Mouth.Smile;
        pose.LookX = side;
        MogPainter.Draw(at, new MogLook(Stage.Baby, Form.Classic, fur, pom, wings, string.Empty, string.Empty), pose, t + (index * 3));
        if (!near)
            return;
        for (var i = 0; i < 2; i++)
        {
            var f = ((t * 0.7f) + (i * 0.5f)) % 1;
            var s = 4.4f * MathF.Sin(f * MathF.PI);
            v.Heart(side * (24 + (i * 7)), -34 - (f * 20), s, Vg.Col(255, 140, 170));
        }
    }

    /// <summary>Lo que se lleva caliente, con su vapor y, alrededor, el calor que le queda.</summary>
    public static void HotPot(Vg v, float heat, float t)
    {
        var col = Vg.Mix(Vg.Col(120, 190, 240), Vg.Col(255, 122, 76), heat);
        v.Circle(0, 0, 19, Vg.Col(44, 30, 40, 200), Craft.L, 1.4f);
        if (heat > 0.01f)
            v.Arc(0, 0, 16.4f, 16.4f, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * heat), col, 4);
        var red = Vg.Col(222, 92, 78);
        v.Line(-13, 1, 13, 1, Craft.L, 4.6f);
        v.Line(-13, 1, 13, 1, Craft.Walnut, 2.6f);
        v.Fan(new Vector2(0, 3), Craft.Soft(new(-9.4f, -2), new(0, -2.6f), new(9.4f, -2), new(8, 8), new(0, 10), new(-8, 8)), red, Craft.L, 1.4f);
        v.Curve(-6.6f, 1, -6.6f, 5, -4.6f, 7.4f, Vg.Lighten(red, 0.4f), 1.5f);
        v.Ellipse(0, -2.4f, 10, 3, Vg.Lighten(red, 0.16f), Craft.L, 1.3f);
        Craft.Knob(v, 0, -6, 2, Craft.Gold);
        for (var i = 0; i < 3 && heat > 0.02f; i++)
        {
            var f = ((t * 0.6f) + (i / 3f)) % 1;
            v.Curve(-5 + (i * 5), -8 - (f * 10), -8 + (i * 5), -12 - (f * 10), -5 + (i * 5), -16 - (f * 10), Vg.Col(255, 255, 255, (int)(210 * heat * MathF.Sin(f * MathF.PI))), 1.8f);
        }

        if (heat <= 0.02f)
        {
            v.Star(9, -9, 4, Vg.Col(200, 236, 255), t);
            v.Star(-10, -7, 3, Vg.Col(200, 236, 255), -t);
        }
    }

    /// <summary>Lo que se busca en las historias entre vecinos: banderines de la carrera y versos del himno.</summary>
    private static bool TalePickup(Vg v, string kind, float t)
    {
        switch (kind)
        {
            case "flag":
            {
                var wave = MathF.Sin(t * 3) * 1.6f;
                v.Line(-6, 0, -6, -30, Craft.L, 4);
                v.Line(-6, 0, -6, -30, Craft.Oak, 2.2f);
                v.Fan(new Vector2(3, -23), new Vector2[] { new(-5, -30), new(4, -29 + wave), new(14, -30 - wave), new(9, -23 - wave), new(14, -16 - wave), new(4, -17 + wave), new(-5, -16) }, Vg.Col(240, 96, 88), Craft.L, 1.4f);
                v.Star(2, -23, 4, Vg.Col(255, 236, 150), 0.2f);
                Craft.Knob(v, -6, -31, 2.4f, Craft.Gold);
                return true;
            }

            case "verse":
            {
                var p = v.At(new Vector2(0, -10), 0.1f);
                p.Fan(Vector2.Zero, new Vector2[] { new(-11, -8), new(11, -8), new(11, 8), new(-11, 8) }, Vg.Col(253, 244, 216), Craft.L, 1.4f);
                foreach (var y in new[] { -9f, 9f })
                {
                    Craft.Round(p, -13, y - 2.6f, 13, y + 2.6f, 2.4f, Vg.Col(238, 216, 170), Craft.L, 1.3f);
                    Craft.Knob(p, -13.6f, y, 2, Craft.Gold);
                    Craft.Knob(p, 13.6f, y, 2, Craft.Gold);
                }

                for (var i = 0; i < 3; i++)
                    p.Line(-7, -3.4f + (i * 3.4f), 5 - (i * 2), -3.4f + (i * 3.4f), Vg.Col(140, 96, 150), 1.2f);
                p.Heart(7, 3, 2, Vg.Col(232, 92, 110));
                return true;
            }

            default:
                return false;
        }
    }

    // ---------------- Rompecabezas ----------------

    /// <summary>El dibujo entero de un rompecabezas, de 240 por 150, con el origen en su esquina.</summary>
    public static void PuzzleArt(Vg v, string kind, float t)
    {
        if (kind == "fossil")
            FossilArt(v);
        else
            MapArt(v);
    }

    /// <summary>El mapa de Mogallanes: el mar, la roca con nariz, el árbol que saluda, la cuesta, las bestias y la cruz.</summary>
    private static void MapArt(Vg v)
    {
        var paper = Vg.Col(246, 226, 176);
        var ink = Vg.Col(126, 80, 58);
        v.Rect(0, 0, 240, 150, paper);
        foreach (var (x, y, r) in new[] { (30f, 120f, 26f), (150f, 30f, 34f), (210f, 110f, 30f) })
            v.Ellipse(x, y, r * 1.4f, r, Vg.Col(226, 194, 132, 90));
        v.Fan(new Vector2(28, 26), Craft.Soft(new(0, 0), new(70, 0), new(62, 20), new(44, 30), new(40, 52), new(18, 58), new(0, 66)), Vg.Col(150, 206, 220), ink, 1.6f);
        for (var i = 0; i < 4; i++)
            v.Curve(8 + ((i % 2) * 18), 14 + (i * 11), 14 + ((i % 2) * 18), 9 + (i * 11), 21 + ((i % 2) * 18), 14 + (i * 11), Craft.White, 1.8f);
        v.Fan(new Vector2(46, 14), Craft.Soft(new(36, 13), new(56, 13), new(52, 20), new(40, 20)), Craft.Oak, ink, 1.3f);
        v.Line(46, 13, 46, 2, ink, 1.6f);
        v.Tri(47, 3, 47, 11, 55, 10, Craft.White, ink, 1.1f);

        // Montes y la Cuesta Mala.
        foreach (var (x, y, k) in new[] { (104f, 44f, 1f), (124f, 46f, 1.3f), (146f, 44f, 0.9f) })
        {
            v.Poly(new Vector2[] { new(x - (15 * k), y), new(x, y - (26 * k)), new(x + (15 * k), y) }, Vg.Col(190, 168, 140), ink, 1.6f);
            v.Poly(new Vector2[] { new(x - (6 * k), y - (15 * k)), new(x, y - (26 * k)), new(x + (6 * k), y - (15 * k)), new(x + (1 * k), y - (12 * k)), new(x - (2 * k), y - (16 * k)) }, Craft.White, ink, 1);
        }

        // La Roca Narizota.
        v.Fan(new Vector2(196, 34), Craft.Soft(new(174, 50), new(176, 28), new(194, 16), new(214, 26), new(220, 50), new(196, 54)), Vg.Col(178, 172, 180), ink, 1.7f);
        v.Fan(new Vector2(199, 38), Craft.Soft(new(196, 30), new(208, 38), new(202, 46), new(192, 43)), Vg.Col(206, 198, 204), ink, 1.4f);
        v.Circle(188, 32, 1.8f, ink);
        v.Circle(205, 30, 1.8f, ink);
        v.Curve(188, 48, 197, 52, 206, 48, ink, 1.4f);

        // El Árbol que Saluda.
        v.Line(52, 118, 52, 92, ink, 7);
        v.Line(52, 118, 52, 92, Craft.Walnut, 4.4f);
        v.Curve(54, 104, 70, 102, 76, 88, ink, 5);
        v.Curve(54, 104, 70, 102, 76, 88, Craft.Walnut, 3);
        foreach (var (x, y) in new[] { (72f, 84f), (77f, 82f), (81f, 86f) })
            v.Circle(x, y, 3.4f, Vg.Col(140, 190, 110), ink, 1);
        foreach (var (x, y, r) in new[] { (42f, 86f, 12f), (62f, 84f, 12f), (52f, 76f, 14f) })
            v.Circle(x, y, r, Vg.Col(140, 190, 110), ink, 1.5f);
        v.Circle(48, 80, 1.7f, ink);
        v.Circle(57, 80, 1.7f, ink);
        v.Curve(48, 86, 52.5f, 90, 57, 86, ink, 1.4f);

        // Las bestias: una con cuernos y una muy tachada, que tiene cresta.
        v.Ellipse(118, 84, 14, 11, Vg.Col(206, 130, 110), ink, 1.6f);
        v.Tri(107, 77, 105, 66, 113, 74, Craft.Linen, ink, 1.2f);
        v.Tri(129, 77, 131, 66, 123, 74, Craft.Linen, ink, 1.2f);
        v.Circle(113, 82, 1.7f, ink);
        v.Circle(123, 82, 1.7f, ink);
        v.Poly(new Vector2[] { new(112, 88), new(115, 92), new(118, 88), new(121, 92), new(124, 88) }, Craft.White, ink, 1);
        v.Ellipse(166, 92, 13, 10, Craft.White, ink, 1.5f);
        v.Tri(177, 89, 186, 92, 177, 95, Vg.Col(248, 186, 82), ink, 1.1f);
        foreach (var x in new[] { 160f, 165f, 170f })
            v.Circle(x, 81, 3, Vg.Col(226, 80, 76), ink, 1);
        v.Circle(170, 90, 1.6f, ink);
        for (var i = 0; i < 4; i++)
            v.Line(150 + (i * 7), 76 + (i % 2 * 4), 170 + (i * 6), 104 - (i % 2 * 5), Vg.Col(92, 56, 60), 2);

        // El camino a pasitos, hasta la cruz.
        var way = new Vector2[] { new(20, 138), new(40, 130), new(70, 130), new(92, 118), new(100, 102), new(134, 104), new(146, 122), new(176, 126), new(204, 116) };
        for (var i = 0; i + 1 < way.Length; i++)
        {
            for (var k = 0; k < 3; k++)
            {
                var a = Vector2.Lerp(way[i], way[i + 1], k / 3f);
                var b = Vector2.Lerp(way[i], way[i + 1], (k + 0.55f) / 3f);
                v.Line(a.X, a.Y, b.X, b.Y, Vg.Col(206, 84, 72), 2.4f);
            }
        }

        foreach (var (a, b) in new[] { (new Vector2(204, 108), new Vector2(220, 124)), (new Vector2(220, 108), new Vector2(204, 124)) })
        {
            v.Line(a.X, a.Y, b.X, b.Y, ink, 6);
            v.Line(a.X, a.Y, b.X, b.Y, Vg.Col(226, 60, 60), 3.8f);
        }

        // La M enorme, con su rosa de los vientos.
        foreach (var w in new[] { 5.4f, 3f })
        {
            var col = w > 4 ? ink : Vg.Col(178, 92, 160);
            v.Line(112, 142, 112, 126, col, w);
            v.Line(112, 126, 119, 136, col, w);
            v.Line(119, 136, 126, 126, col, w);
            v.Line(126, 126, 126, 142, col, w);
        }

        v.Star(224, 70, 11, Craft.Gold, 0);
        v.Circle(224, 70, 3, Craft.White, ink, 1);
        v.Rect(3, 3, 237, 147, 0, Vg.WithAlpha(ink, 0.6f), 1.6f);
    }

    /// <summary>El fósil: una patita cerrada con un guijarro dentro, entre capas de roca, helechos y una caracola.</summary>
    private static void FossilArt(Vg v)
    {
        var rock = Vg.Col(196, 170, 138);
        v.Rect(0, 0, 240, 150, rock);
        for (var i = 0; i < 6; i++)
        {
            var y = 12 + (i * 25);
            v.Curve(0, y, 120, y + (i % 2 == 0 ? 14 : -12), 240, y + 3, Vg.Darken(rock, 0.1f), 5);
            v.Curve(0, y + 5, 120, y + (i % 2 == 0 ? 18 : -8), 240, y + 8, Vg.Lighten(rock, 0.2f), 1.8f);
        }

        for (var i = 0; i < 34; i++)
            v.Circle((i * 71) % 238, (i * 43) % 148, 1 + (i % 3), Vg.Darken(rock, 0.18f));

        // El hueco de la pieza y la pata.
        var bone = Vg.Col(246, 232, 204);
        var ink = Vg.Col(112, 82, 66);
        v.Ellipse(122, 78, 72, 52, Vg.Darken(rock, 0.2f));
        v.Ellipse(123, 80, 69, 49, Vg.Darken(rock, 0.1f));
        v.Fan(new Vector2(78, 98), Craft.Soft(new(52, 104), new(64, 84), new(94, 76), new(108, 92), new(96, 112), new(66, 122)), bone, ink, 2);
        foreach (var (x, y) in new[] { (66f, 98f), (76f, 94f), (86f, 91f) })
            v.Curve(x, y, x + 5, y + 7, x + 4, y + 14, Vg.Darken(bone, 0.24f), 1.5f);
        v.Fan(new Vector2(132, 78), Craft.Soft(new(96, 84), new(104, 54), new(134, 42), new(164, 56), new(170, 84), new(150, 108), new(114, 108)), bone, ink, 2.2f);

        // Lo que agarra: un guijarro.
        v.Ellipse(140, 74, 18, 15, Vg.Col(140, 138, 150), ink, 1.8f);
        v.Ellipse(134, 68, 7, 4.4f, Vg.Col(186, 184, 194));
        foreach (var (x, y, a) in new[] { (116f, 60f, 0.5f), (134f, 52f, 0.1f), (153f, 58f, -0.4f), (163f, 72f, -0.9f) })
        {
            var toe = v.At(new Vector2(x, y), a);
            Craft.Round(toe, -7.4f, -9, 7.4f, 15, 7, bone, ink, 1.9f);
            toe.Curve(-4, 1, 0, 3, 4, 1, Vg.Darken(bone, 0.26f), 1.4f);
            toe.Line(-3, -4, -3, 6, Vg.Lighten(bone, 0.6f), 1.8f);
        }

        // Un helecho y una caracola de aquel tiempo.
        v.Curve(22, 142, 26, 108, 42, 84, ink, 2);
        for (var i = 0; i < 6; i++)
        {
            var p = Vector2.Lerp(new Vector2(23, 134), new Vector2(40, 88), i / 5f);
            foreach (var s in new[] { -1, 1 })
                v.Curve(p.X, p.Y, p.X + (s * 7), p.Y - 6, p.X + (s * (13 - i)), p.Y - 3, ink, 1.8f);
        }

        v.Circle(206, 116, 21, Vg.Lighten(rock, 0.3f), ink, 2);
        for (var i = 0; i < 22; i++)
        {
            var (a0, a1) = (i * 0.52f, (i + 1) * 0.52f);
            var (r0, r1) = (19 - (i * 0.82f), 19 - ((i + 1) * 0.82f));
            v.Line(206 + (MathF.Cos(a0) * r0), 116 + (MathF.Sin(a0) * r0), 206 + (MathF.Cos(a1) * r1), 116 + (MathF.Sin(a1) * r1), ink, 1.9f);
        }

        foreach (var (x, y) in new[] { (200f, 28f), (212f, 34f), (34f, 28f) })
            v.Star(x, y, 6, Vg.Lighten(rock, 0.36f), 0.3f);
        v.Curve(0, 40, 26, 46, 48, 38, Vg.Darken(rock, 0.34f), 1.8f);
        v.Curve(176, 0, 184, 14, 178, 26, Vg.Darken(rock, 0.34f), 1.8f);
    }
}
