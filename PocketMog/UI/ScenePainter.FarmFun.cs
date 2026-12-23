using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Lo que se toca en la granja: el perrito y su caseta, el tablón de encargos, la campana, lo que crece suelto y los sombreros del espantapájaros.</summary>
public static partial class ScenePainter
{
    // ---------------- El perrito ----------------

    /// <summary>
    /// El perro pastor de la granja, mirando a la derecha y con el origen entre las patas. <paramref name="step"/>: por dónde va el paso;
    /// <paramref name="run"/>: de 0 (parado) a 1 (a la carrera); <paramref name="joy"/>: lo contento que está.
    /// </summary>
    public static void Dog(Vg v, float step, float run, bool asleep, float joy, bool stick, float t)
    {
        var l = Craft.L;
        var white = Vg.Col(255, 250, 240);
        var brown = Vg.Col(196, 122, 74);
        var dark = Vg.Darken(brown, 0.16f);
        v.Ellipse(0, 1, 24, 4.4f, Vg.Col(30, 24, 40, 70));
        if (asleep)
        {
            // Hecho un ovillo, con la cola por delante del hocico.
            var breath = MathF.Sin(t * 1.6f) * 0.7f;
            v.Fan(new Vector2(-1, -9), Craft.Soft(new(-23, -4), new(-19, -17 - breath), new(-4, -22 - breath), new(12, -18), new(21, -7), new(14, 1), new(-15, 1)), white, l, 1.8f);
            v.Fan(new Vector2(-8, -14), Craft.Soft(new(-19, -10), new(-14, -19 - breath), new(-3, -21 - breath), new(2, -14), new(-7, -8)), brown);
            var s = v.At(new Vector2(11, -8), 0.2f);
            s.Ellipse(0, 0, 11.4f, 9, white, l, 1.7f);
            s.Fan(new Vector2(-4, -3), Craft.Soft(new(-9, 2), new(-9, -6), new(0, -8.4f), new(1, -1), new(-3, 4)), brown);
            s.Arc(-3, 0, 2.6f, 2, 0.2f, MathF.PI - 0.2f, l, 1.5f);
            s.Ellipse(9.6f, 0.4f, 2.6f, 2.1f, l);
            s.At(new Vector2(-6, -6), 0.5f).Ellipse(0, 3, 4, 7, dark, l, 1.5f);
            v.Curve(-20, -3, -6, 6, 10, 0, l, 9);
            v.Curve(-20, -3, -6, 6, 9, 0, brown, 6);
            v.Circle(10, 0, 3, white);
            return;
        }

        var bob = (-MathF.Abs(MathF.Sin(step)) * 5 * run) - (MathF.Abs(MathF.Sin(t * 9)) * 5 * joy);
        var b = v.At(new Vector2(0, bob), run * MathF.Sin(step * 2) * 0.05f);

        // Patas de atrás y de delante.
        foreach (var (x, ph, back) in new[] { (-13f, 0.4f, true), (9f, 3.5f, true), (-9f, 0f, false), (13f, MathF.PI, false) })
        {
            var k = v.At(new Vector2(x, -12 + bob), MathF.Sin(step + ph) * 0.85f * run);
            var col = back ? Vg.Darken(white, 0.12f) : white;
            k.Line(0, 0, 0, 9 - (bob * (1 - run)), l, 7.4f);
            k.Line(0, 0, 0, 9 - (bob * (1 - run)), col, 4.6f);
            k.Ellipse(1.6f, 10 - (bob * (1 - run)), 4.4f, 2.8f, col, l, 1.3f);
        }

        // Cola que no para.
        var wag = MathF.Sin(t * (6 + (joy * 12))) * (0.24f + (0.3f * joy));
        var tail = b.At(new Vector2(-18, -20), -0.3f + wag);
        tail.Curve(0, 0, -11, -3, -11, -17, l, 9.4f);
        tail.Curve(0, 0, -11, -3, -11, -17, brown, 6.4f);
        tail.Circle(-11, -17, 4.4f, white, l, 1.4f);
        tail.Curve(-3, -1, -10, -4, -11, -13, brown, 5);

        // Cuerpo con su manta de color.
        b.Fan(new Vector2(-2, -18), Craft.Soft(new(-21, -20), new(-15, -28), new(4, -27), new(17, -28), new(19, -14), new(8, -8), new(-14, -9)), white, l, 1.8f);
        b.Fan(new Vector2(-5, -22), Craft.Soft(new(-19, -20), new(-14, -26.6f), new(6, -26), new(7, -19), new(-6, -14), new(-16, -15)), brown);
        b.Curve(-14, -25, -4, -27, 5, -25.4f, Vg.Col(255, 255, 255, 110), 1.8f);

        // Pañuelo rojo con pompón.
        b.Poly(new Vector2[] { new(8, -29), new(21, -27), new(19, -20), new(14, -11), new(9, -20) }, Vg.Col(226, 78, 84), l, 1.6f);
        b.Circle(14, -20, 1.4f, white);
        b.Circle(17, -23, 1.1f, white);
        RanchPainter.Pom(b.At(new Vector2(14.4f, -10)), 3.8f, Vg.Col(255, 220, 110), t);

        // Cabeza, con una mancha en un ojo y orejas que botan.
        var h = b.At(new Vector2(17, -36), (MathF.Sin((t * 1.3f) + 1) * 0.06f) - (joy * 0.1f));
        var flap = (MathF.Sin(step * 2) * 0.35f * run) + (MathF.Sin(t * 9) * 0.25f * joy);
        h.At(new Vector2(-8, -7), 0.75f + flap).Ellipse(-1, 6, 5, 9.6f, dark, l, 1.7f);
        h.Circle(0, 0, 12.6f, white, l, 1.8f);
        h.Fan(new Vector2(5, -5), Craft.Soft(new(-1, -11), new(9, -9), new(12, -1), new(6, 3), new(0, -1)), brown);
        h.Ellipse(9.4f, 4.4f, 7.6f, 5.6f, white, l, 1.6f);
        h.Rect(1, 0.6f, 8, 8, white);
        h.Ellipse(14, 1.4f, 3.4f, 2.6f, l);
        h.Circle(13.2f, 0.6f, 0.9f, white);
        if (joy > 0.35f)
        {
            h.Arc(-1, -2, 2.8f, 2.8f, MathF.PI + 0.2f, MathF.Tau - 0.2f, l, 1.7f);
            h.Arc(7, -3, 2.6f, 2.6f, MathF.PI + 0.2f, MathF.Tau - 0.2f, l, 1.7f);
        }
        else if (t % 4.1f < 0.13f)
        {
            h.Line(-3.4f, -2, 1.4f, -2, l, 1.6f);
            h.Line(5, -3, 9.4f, -3, l, 1.6f);
        }
        else
        {
            foreach (var (x, y) in new[] { (-1f, -2f), (7.2f, -3f) })
            {
                h.Ellipse(x, y, 2.3f, 2.9f, l);
                h.Circle(x + 0.6f, y - 1.1f, 0.9f, white);
            }
        }

        h.Ellipse(-3.6f, 4.4f, 3, 1.8f, Vg.Col(255, 150, 150, 150));
        if (stick)
        {
            var w = h.At(new Vector2(11, 8), -0.14f);
            w.Line(-13, 0, 13, 0, l, 5.4f);
            w.Line(-13, 0, 13, 0, Vg.Col(176, 120, 78), 3);
            w.Line(6, 0, 10, -6, l, 4);
            w.Line(6, 0, 10, -6, Vg.Col(176, 120, 78), 2);
        }
        else
        {
            h.Curve(6, 7, 9.6f, 9.6f, 13, 5.6f, l, 1.4f);
            if (joy > 0.2f || run > 0.4f)
                h.Fan(new Vector2(9, 11), Craft.Soft(new(6.6f, 8.4f), new(11.6f, 8.2f), new(11.4f, 13), new(9, 15), new(6.8f, 13)), Vg.Col(250, 130, 146), l, 1.2f);
        }

        h.At(new Vector2(-2, -10), 0.35f + (flap * 1.2f)).Ellipse(-1, 6, 5.2f, 10, brown, l, 1.7f);
    }

    /// <summary>Un palo que vuela.</summary>
    public static void Stick(Vg v)
    {
        v.Line(-13, 0, 13, 0, Craft.L, 5.4f);
        v.Line(-13, 0, 13, 0, Vg.Col(176, 120, 78), 3);
        v.Line(4, 0, 9, -7, Craft.L, 4);
        v.Line(4, 0, 9, -7, Vg.Col(176, 120, 78), 2);
    }

    public static void Kennel(ImDrawListPtr dl, TownCam cam, Vector2 at, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, at.X, at.Y);
        var snow = Seasonal().Snow;
        Craft.Shadow(v, 3, 2, 42, 7);
        var wall = Vg.Col(246, 214, 160);
        v.Poly(new Vector2[] { new(-30, 0), new(-30, -30), new(0, -54), new(30, -30), new(30, 0) }, wall, Craft.L, 1.9f);
        for (var i = 0; i < 4; i++)
            v.Line(-29, -7 - (i * 8), 29, -7 - (i * 8), Vg.Darken(wall, 0.2f), 1.2f);
        v.Fan(new Vector2(0, -14), Craft.Soft(new(-15, 0), new(-15, -18), new(-9, -30), new(9, -30), new(15, -18), new(15, 0)), Vg.Col(92, 56, 58), Craft.L, 1.8f);
        v.Ellipse(0, -1.4f, 15, 4, Vg.Col(232, 96, 104), Craft.L, 1.4f);
        v.Ellipse(0, -3, 11, 2.6f, Vg.Col(250, 150, 150));

        // Tejado azul de tablillas.
        var roof = Vg.Col(90, 144, 206);
        foreach (var s in new[] { -1, 1 })
        {
            v.Poly(new Vector2[] { new(0, -66), new(s * 40, -33), new(s * 36, -24), new(0, -54) }, s < 0 ? roof : Vg.Darken(roof, 0.12f), Craft.L, 1.8f);
            for (var i = 1; i < 4; i++)
                v.Line(s * i * 9.6f, -65 + (i * 8), s * i * 8.8f, -53.4f + (i * 7.2f), Vg.Darken(roof, 0.34f), 1.3f);
            if (snow)
                v.Poly(new Vector2[] { new(0, -70), new(s * 40, -37), new(s * 38, -31), new(s * 20, -47), new(0, -62) }, Vg.Col(248, 252, 255), Vg.Col(176, 196, 220), 1.1f);
        }

        // Hueso en el frontón, cartel y cuenco.
        foreach (var s in new[] { -1, 1 })
        {
            v.Circle(s * 6, -43.4f, 2.8f, Craft.White, Craft.L, 1.1f);
            v.Circle(s * 6, -39.4f, 2.8f, Craft.White, Craft.L, 1.1f);
        }

        v.Line(-6, -41.4f, 6, -41.4f, Craft.L, 5);
        v.Line(-6, -41.4f, 6, -41.4f, Craft.White, 3);
        var bowl = v.At(new Vector2(43, 4));
        bowl.Poly(new Vector2[] { new(-10, -7), new(10, -7), new(13, 1), new(-13, 1) }, Vg.Col(232, 96, 104), Craft.L, 1.6f);
        bowl.Ellipse(0, -7, 10, 3, Vg.Col(170, 110, 76), Craft.L, 1.4f);
        for (var i = 0; i < 4; i++)
            bowl.Circle(-5 + (i * 3.4f), -8 - (i % 2), 1.8f, Vg.Col(206, 144, 96));
        bowl.Heart(0, -2.4f, 2.4f, Craft.White);
    }

    // ---------------- Tablón y campana ----------------

    /// <summary>El tablón de encargos: una hoja por encargo, con su marca cuando está hecho.</summary>
    public static void FarmBoard(ImDrawListPtr dl, TownCam cam, FarmSim farm, float t)
    {
        var c = Ground(dl, cam, t);
        var v = Stand(c, FarmMap.Board.X, FarmMap.Board.Y);
        Craft.Shadow(v, 3, 2, 40, 6);
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Wood(v, (s * 31) - 4, -74, (s * 31) + 4, 2, Craft.Walnut, 2, true, 1.7f);
            GameTuft(v, s * 33, 3, t);
        }

        Craft.Wood(v, -38, -70, 38, -18, Craft.Oak, 4, false, 1.9f);
        v.Rect(-32, -64, 32, -24, Vg.Col(222, 178, 128), Vg.Darken(Craft.Oak, 0.4f), 1.4f);
        var tasks = farm.Tasks;
        for (var i = 0; i < 3; i++)
        {
            var note = v.At(new Vector2(-21 + (i * 21), -57), (MathF.Sin((i * 2.3f) + 1) * 0.07f) + (MathF.Sin((t * 1.6f) + i) * 0.02f));
            note.Rect(-8.6f, -2, 8.6f, 25, i switch { 0 => Vg.Col(255, 250, 226), 1 => Vg.Col(255, 226, 224), _ => Vg.Col(222, 240, 255) }, Craft.L, 1.3f);
            note.Circle(0, 0, 2.3f, Vg.Col(232, 78, 84), Craft.L, 0.9f);
            if (farm.TaskDone(tasks[i]))
            {
                note.Line(-5, 13, -1.4f, 17.6f, Vg.Col(84, 176, 96), 3.2f);
                note.Line(-1.4f, 17.6f, 5.6f, 7.4f, Vg.Col(84, 176, 96), 3.2f);
                continue;
            }

            TaskIcon(note.At(new Vector2(0, 11), 0, 0.36f), tasks[i].Id, t);
            note.Line(-5, 21, 5, 21, Vg.Col(170, 140, 130), 1.3f);
        }

        // Tejadillo con pompón.
        var roof = Vg.Col(214, 92, 84);
        v.Poly(new Vector2[] { new(-46, -68), new(-34, -86), new(34, -86), new(46, -68) }, roof, Craft.L, 1.9f);
        for (var i = 0; i < 7; i++)
            v.Line(-30 + (i * 10), -85, -39 + (i * 13), -69, Vg.Darken(roof, 0.28f), 1.3f);
        v.Line(-33, -83.6f, 33, -83.6f, Vg.Col(255, 255, 255, 110), 1.6f);
        if (Seasonal().Snow)
            v.Fan(new Vector2(0, -85), Craft.Soft(new(-38, -80), new(-32, -90), new(0, -92), new(32, -90), new(38, -80), new(10, -81), new(-14, -79)), Vg.Col(248, 252, 255), Vg.Col(176, 196, 220), 1.1f);
        PomTop(c, v, 0, -86, Vg.Col(255, 214, 104), 5.4f);
    }

    private static void GameTuft(Vg v, float x, float y, float t)
    {
        var col = Seasonal().Snow ? Vg.Col(216, 230, 240) : Vg.Col(116, 176, 92);
        for (var i = 0; i < 4; i++)
        {
            var a = -0.6f + (i * 0.4f) + (MathF.Sin((t * 1.8f) + x + i) * 0.06f);
            MogPainter.Leaf(v.At(new Vector2(x, y), a), new Vector2(0, -9 - (i % 2 * 3)), 3, col, Vg.Darken(col, 0.45f));
        }
    }

    /// <summary>Dibujito de cada encargo (unas 46 unidades).</summary>
    public static void TaskIcon(Vg v, string id, float t)
    {
        switch (id)
        {
            case "tiles":
                RanchPainter.ToolIcon(v.At(Vector2.Zero, 0, 0.95f), FarmTool.Plow, "wheat", t);
                break;
            case "drive":
                RanchPainter.Tractor(v.At(new Vector2(0, 17), 0, 0.34f), TractorLook.New("old"), FarmTool.None, 0, t, false);
                break;
            case "treat":
                RanchPainter.Apple(v.At(new Vector2(0, 2)), true);
                break;
            case "apples" or "trees":
                // Un manzano cargado.
                v.Ellipse(0, 20, 17, 3, Vg.Col(30, 24, 40, 70));
                v.Fan(new Vector2(0, 12), Craft.Soft(new(-4, 0), new(4, 0), new(4, 14), new(9, 20), new(-9, 20), new(-4, 14)), Vg.Col(150, 102, 76), Craft.L, 1.7f);
                v.Curve(-1, 6, -2, 12, -1, 17, Vg.Col(104, 68, 56), 1.3f);
                Foliage(v, -8, -2, 13, Vg.Col(108, 180, 98), 3, t);
                Foliage(v, 9, -3, 13, Vg.Col(96, 168, 92), 5, t);
                Foliage(v, 0, -11, 14, Vg.Col(124, 194, 106), 7, t);
                foreach (var (x, y) in new[] { (-10f, -1f), (0f, -13f), (10f, -4f), (1f, 1f) })
                {
                    v.Circle(x, y, 4, Vg.Col(228, 74, 78), Craft.L, 1.4f);
                    v.Ellipse(x - 1.2f, y - 1.4f, 1.2f, 0.9f, Vg.Col(255, 255, 255, 210));
                }

                break;
            case "hay":
                Games.FarmStage.Bale(v.At(new Vector2(-3, 20), 0, 1.12f), 2);
                break;
            case "mill":
                Games.FarmStage.Windmill(v.At(new Vector2(0, 21), 0, 0.66f), t);
                break;
            case "brush":
                var br = v.At(new Vector2(0, 1), -0.5f);
                for (var i = 0; i < 10; i++)
                    br.Line(-15 + (i * 3.3f), 2, -16 + (i * 3.5f), 13, i % 2 == 0 ? Vg.Col(255, 236, 196) : Vg.Col(228, 196, 150), 2.4f);
                br.Outline(new Vector2[] { new(-17, 3), new(-18.4f, 14), new(18, 14), new(17, 3) }, Craft.L, 1.6f, false);
                Craft.Wood(br, -19, -7, 19, 4, Craft.Oak, 5);
                br.Curve(-13, -6, 0, -17, 13, -6, Craft.L, 6);
                br.Curve(-13, -6, 0, -17, 13, -6, Vg.Col(226, 92, 96), 3.4f);
                v.Star(15, -14, 4.4f + MathF.Sin(t * 4), Vg.Col(255, 244, 180), t);
                break;
            case "pet" or "care":
                v.Heart(0, 0, 19, Craft.L);
                v.Heart(0, 0, 16.6f, Vg.Col(244, 96, 118));
                v.Ellipse(-6, -5, 4, 3, Vg.Col(255, 255, 255, 170));
                v.Curve(4, 11, 11, 5, 14, -2, Vg.Col(196, 58, 88), 2);
                if (id == "pet")
                {
                    // La patita del moogle.
                    v.Ellipse(0, 4, 5.4f, 4.4f, Vg.Col(255, 240, 228), Craft.L, 1.3f);
                    for (var i = 0; i < 3; i++)
                        v.Ellipse(-5 + (i * 5), -3.4f - (i == 1 ? 2 : 0), 2.3f, 2.8f, Vg.Col(255, 240, 228), Craft.L, 1.2f);
                }
                else
                {
                    v.Star(11, -10, 5 + MathF.Sin(t * 4), Vg.Col(255, 246, 190), t);
                    v.Star(-3, 2, 6.4f, Vg.Col(255, 236, 160), 0.2f);
                }

                break;
            case "dog":
                Dog(v.At(new Vector2(0, 19), 0, 0.7f), 0, 0, false, 0, true, t);
                break;
            case "skip":
                // La piedra bota y deja ondas.
                v.Ellipse(0, 11, 22, 8, Vg.Col(104, 178, 226), Craft.L, 1.7f);
                v.Ellipse(-1, 10, 18, 5.6f, Vg.Col(140, 206, 240));
                var hop = MathF.Abs(MathF.Sin(t * 2.6f));
                foreach (var r in new[] { 6f, 12f })
                    v.Ellipse(3, 11, r + (2 * (1 - hop)), (r * 0.36f) + (1 - hop), 0, Vg.Col(255, 255, 255, 210), 1.4f);
                v.Curve(-21, 3, -15, -14, -6, -5, Vg.Col(255, 255, 255, 220), 2.2f);
                v.Line(-9, -9, -5.4f, -4.4f, Vg.Col(255, 255, 255, 220), 2.2f);
                v.Line(-11, -4, -5.4f, -4.4f, Vg.Col(255, 255, 255, 220), 2.2f);
                var stone = v.At(new Vector2(4, -1 - (hop * 8)), 0.12f);
                stone.Fan(Vector2.Zero, Craft.Soft(new(-12, 1), new(-8, -5), new(2, -7), new(11, -3), new(11, 3), new(0, 6)), Vg.Col(172, 168, 188), Craft.L, 1.8f);
                stone.Curve(-7, -2, -2, -5, 5, -4, Vg.Col(255, 255, 255, 220), 1.8f);
                stone.Curve(-4, 4, 3, 5, 9, 1, Vg.Col(128, 122, 146), 1.6f);
                foreach (var s in new[] { -1, 1 })
                    v.Ellipse(4 + (s * 10), 5 - (hop * 3), 1.5f, 2.2f, Vg.Col(196, 232, 250), Craft.L, 0.9f);
                break;
            case "herd":
                RanchPainter.Beast(v.At(new Vector2(0, 19), 0, 0.72f), "karakul", new BeastPose(0, false, false, false, false, 0), t, 0);
                break;
            case "truffle":
                RanchPainter.Product(v.At(new Vector2(0, 0), 0, 1.15f), "truffle", t);
                break;
            case "race":
                // La bandera a cuadros, al viento.
                v.Ellipse(-12, 21, 7, 2, Vg.Col(30, 24, 40, 70));
                v.Line(-12, -20, -12, 21, Craft.L, 5);
                v.Line(-12, -20, -12, 21, Craft.Oak, 2.8f);
                v.Circle(-12, -21, 3.2f, Craft.Gold, Craft.L, 1.4f);
                Vector2 Cloth(int i, int k) => new(-10 + (i * 7.4f), -18 + (k * 7) + (MathF.Sin((t * 4) - (i * 0.9f)) * 0.5f * i));
                for (var i = 0; i < 4; i++)
                {
                    for (var k = 0; k < 3; k++)
                        v.Poly(new[] { Cloth(i, k), Cloth(i + 1, k), Cloth(i + 1, k + 1), Cloth(i, k + 1) }, (i + k) % 2 == 0 ? Vg.Col(74, 62, 80) : Vg.Col(255, 252, 246));
                }

                v.Outline(new[] { Cloth(0, 0), Cloth(1, 0), Cloth(2, 0), Cloth(3, 0), Cloth(4, 0), Cloth(4, 3), Cloth(3, 3), Cloth(2, 3), Cloth(1, 3), Cloth(0, 3) }, Craft.L, 1.8f);
                break;
            case "forage":
                Forage(v.At(new Vector2(0, 15), 0, 1.15f), "flower", t);
                break;
        }
    }

    /// <summary>Campana de la comida. <paramref name="since"/>: segundos desde que se tocó.</summary>
    public static void DinnerBell(ImDrawListPtr dl, TownCam cam, Vector2 at, float since, float t)
    {
        var v = Stand(Ground(dl, cam, t), at.X, at.Y);
        Craft.Shadow(v, 2, 1, 22, 5);
        Craft.Wood(v, -19, -82, -11, 2, Craft.Walnut, 2, true, 1.7f);
        v.Line(-13, -56, 6, -74, Craft.L, 6);
        v.Line(-13, -56, 6, -74, Craft.Walnut, 3.4f);
        Craft.Wood(v, -25, -84, 22, -75, Craft.Oak, 2, false, 1.7f);
        GameTuft(v, -20, 3, t);
        var k = MathF.Exp(-since * 1.3f);
        var bell = v.At(new Vector2(9, -75), (MathF.Sin(since * 13) * 0.62f * k) + (MathF.Sin(t * 1.2f) * 0.03f));
        bell.Arc(0, 3, 3.4f, 4, MathF.PI, MathF.Tau, Craft.L, 2);
        bell.Line(0, 26, MathF.Sin((since * 13) + 1) * 5 * k, 33, Craft.L, 3);
        bell.Circle(MathF.Sin((since * 13) + 1) * 5 * k, 34, 4, Vg.Col(196, 128, 56), Craft.L, 1.4f);
        bell.Fan(new Vector2(0, 18), Craft.Soft(new(-6, 5), new(6, 5), new(9, 17), new(15, 28), new(0, 30), new(-15, 28), new(-9, 17)), Craft.Gold, Craft.L, 1.9f);
        bell.Curve(-6, 9, -7, 18, -10, 25, Vg.Col(255, 255, 255, 190), 2.4f);
        bell.Curve(-12, 24, 0, 27, 12, 24, Vg.Col(196, 128, 56), 2);
        bell.Curve(0, 34, 5, 44, -2, 52, Vg.Col(232, 96, 104), 2.4f);
        RanchPainter.Pom(bell.At(new Vector2(-2, 55)), 4, Vg.Col(232, 96, 104), t);
        if (since < 1.6f)
        {
            for (var i = 0; i < 3; i++)
            {
                var f = (since + (i * 0.18f)) % 0.6f / 0.6f;
                foreach (var s in new[] { -1, 1 })
                    v.Arc(9, -58, 18 + (f * 26), 18 + (f * 26), s > 0 ? -0.5f : MathF.PI - 0.5f, s > 0 ? 0.5f : MathF.PI + 0.5f, Vg.Col(255, 236, 150, (int)(230 * (1 - f) * MathF.Min(1, 1.6f - since))), 2.6f);
            }
        }
    }

    // ---------------- Lo que crece suelto ----------------

    /// <summary>Lo que se recoge paseando: flor silvestre, seta, fresas, una pluma o una caracola.</summary>
    public static void Forage(Vg v, string kind, float t)
    {
        v.Ellipse(0, 0, 11, 2.8f, Vg.Col(30, 24, 40, 60));
        var leaf = Vg.Col(112, 180, 92);
        switch (kind)
        {
            case "flower":
                foreach (var (x, h, col) in new[] { (-7f, 17f, Vg.Col(250, 150, 190)), (6f, 19f, Vg.Col(255, 214, 104)), (0f, 27f, Vg.Col(170, 160, 250)) })
                {
                    var sway = MathF.Sin((t * 1.6f) + x) * 1.4f;
                    v.Curve(x * 0.4f, 0, x * 0.6f, -h * 0.5f, x + sway, -h, Vg.Darken(leaf, 0.3f), 2.4f);
                    MogPainter.Leaf(v.At(new Vector2(x * 0.5f, -3), x < 0 ? -0.7f : 0.7f), new Vector2(0, -10), 4, leaf, Craft.L);
                    MogPainter.Blossom(v, x + sway, -h, 6.2f, col, Vg.Col(255, 240, 170), Craft.L);
                }

                break;
            case "mushroom":
                foreach (var (x, s) in new[] { (7f, 0.7f), (-3f, 1f) })
                {
                    var m = v.At(new Vector2(x, 0), x * 0.02f, s);
                    m.Fan(new Vector2(0, -7), Craft.Soft(new(-5, 0), new(-3.6f, -12), new(3.6f, -12), new(5, 0), new(0, 1.6f)), Vg.Col(255, 244, 224), Craft.L, 1.6f);
                    m.Fan(new Vector2(0, -15), Craft.Soft(new(-13, -10), new(-10, -20), new(0, -25), new(10, -20), new(13, -10), new(0, -8)), Vg.Col(222, 146, 84), Craft.L, 1.7f);
                    m.Curve(-8, -18, -2, -22, 5, -21, Vg.Col(255, 255, 255, 170), 2);
                    m.Ellipse(-4, -14, 2, 1.5f, Vg.Col(250, 206, 150));
                    m.Ellipse(5, -14, 2.4f, 1.7f, Vg.Col(250, 206, 150));
                }

                break;
            case "berry":
                for (var i = 0; i < 5; i++)
                    MogPainter.Leaf(v.At(new Vector2(0, -3), -1.2f + (i * 0.6f)), new Vector2(0, -15 - (i % 2 * 3)), 6, i % 2 == 0 ? leaf : Vg.Lighten(leaf, 0.16f), Craft.L);
                foreach (var (x, y) in new[] { (-9f, -6f), (1f, -9f), (9f, -5f) })
                {
                    v.Fan(new Vector2(x, y), Craft.Soft(new(x - 5, y - 3), new(x, y - 5), new(x + 5, y - 3), new(x + 3, y + 4), new(x, y + 7), new(x - 3, y + 4)), Vg.Col(236, 66, 80), Craft.L, 1.4f);
                    v.Circle(x - 1.6f, y, 0.7f, Vg.Col(255, 226, 150));
                    v.Circle(x + 1.8f, y + 1.6f, 0.7f, Vg.Col(255, 226, 150));
                    v.Line(x - 3, y - 4.4f, x + 3, y - 4.4f, Vg.Darken(leaf, 0.2f), 2);
                }

                break;
            case "feather":
            {
                var f = v.At(new Vector2(0, -2), 0.7f + (MathF.Sin(t * 1.4f) * 0.05f));
                f.Fan(new Vector2(0, -15), Craft.Soft(new(0, -31), new(7, -22), new(6, -9), new(0, -3), new(-6, -9), new(-7, -22)), Vg.Col(126, 170, 226), Craft.L, 1.6f);
                f.Fan(new Vector2(0, -22), Craft.Soft(new(0, -31), new(6.4f, -22), new(0, -17), new(-6.4f, -22)), Vg.Col(196, 224, 250));
                f.Line(0, -27, 0, 3, Craft.L, 1.8f);
                break;
            }

            default:
            {
                var s = v.At(new Vector2(0, -8), -0.16f);
                s.Fan(new Vector2(0, 5), Craft.Soft(new(-13, -3), new(-8, -12), new(0, -15), new(8, -12), new(13, -3), new(5, 8), new(-5, 8)), Vg.Col(255, 196, 200), Craft.L, 1.7f);
                foreach (var x in new[] { -8f, -4, 0, 4, 8 })
                    s.Line(x * 0.36f, 6, x, -10 + (MathF.Abs(x) * 0.5f), Vg.Col(226, 132, 150), 1.3f);
                s.Curve(-8, -7, -4, -11, 1, -12, Vg.Col(255, 255, 255, 190), 1.8f);
                break;
            }
        }

        // Un brillo para que se vea de lejos.
        var g = (t * 0.6f) % 1;
        if (g < 0.5f)
            v.Star(9, -22, 5 * MathF.Sin(g * MathF.Tau), Vg.Col(255, 250, 210), t);
    }

    // ---------------- Sombreros del espantapájaros ----------------

    /// <summary>Lo que lleva en la cabeza el espantapájaros: paja, copa, corona de flores, calabaza, cubo o gorro de mago.</summary>
    private static void ScareHat(Vg b, int hat, float t)
    {
        var l = Craft.L;
        switch (hat)
        {
            case 1:
                Craft.Round(b, -12, -120, 12, -93, 2, Vg.Col(66, 58, 84), l, 1.8f);
                b.Rect(-12, -102, 12, -96, Vg.Col(214, 92, 98));
                b.Ellipse(0, -93, 23, 4.6f, Vg.Col(66, 58, 84), l, 1.7f);
                b.Line(-8, -117, -8, -104, Vg.Col(255, 255, 255, 110), 2);
                b.Circle(9.4f, -89, 5.4f, 0, Craft.Gold, 1.8f);
                b.Circle(5.6f, -83.4f, 5.8f, 0, Craft.Gold, 1.8f);
                break;
            case 2:
                for (var i = 0; i < 7; i++)
                {
                    var a = MathF.PI + ((i + 0.5f) * MathF.PI / 7);
                    var (x, y) = (MathF.Cos(a) * 18, -84 + (MathF.Sin(a) * 14));
                    MogPainter.Leaf(b.At(new Vector2(x, y), a + 1.2f), new Vector2(0, -9), 4, Vg.Col(112, 180, 92), l);
                    MogPainter.Blossom(b, x, y, 6.4f, Vg.Hsv(0.85f + (i * 0.11f), 0.38f, 1), Vg.Col(255, 236, 150), l);
                }

                break;
            case 3:
                for (var i = 0; i < 5; i++)
                    b.Ellipse(-14 + (i * 7), -99, 9, 13 - (MathF.Abs(i - 2) * 1.4f), i % 2 == 0 ? Vg.Col(246, 146, 62) : Vg.Col(252, 168, 84), Vg.Col(150, 74, 40), 1.3f);
                Craft.Round(b, -3, -120, 4, -110, 2, Vg.Col(112, 160, 84), l, 1.5f);
                MogPainter.Leaf(b.At(new Vector2(3, -113), MathF.Sin(t * 1.8f) * 0.1f), new Vector2(14, -4), 5, Vg.Col(128, 180, 92), l);
                break;
            case 4:
                b.Arc(0, -92, 18, 13, 0.2f, MathF.PI - 0.2f, Vg.Col(130, 128, 146), 2);
                b.Poly(new Vector2[] { new(-19, -91), new(19, -91), new(14, -119), new(-14, -119) }, Vg.Col(206, 212, 226), l, 1.8f);
                b.Ellipse(0, -119, 14, 3, Vg.Col(170, 176, 196), l, 1.5f);
                b.Line(-17, -99, 17, -99, Vg.Col(150, 158, 180), 1.8f);
                b.Line(-10, -114, -12, -97, Vg.Col(255, 255, 255, 190), 2.4f);
                break;
            case 5:
                b.Fan(new Vector2(0, -106), Craft.Soft(new(-17, -92), new(-8, -112), new(4, -132), new(17, -139), new(12, -120), new(17, -92), new(0, -88)), Vg.Col(110, 92, 196), l, 1.8f);
                b.Ellipse(0, -92, 26, 5.4f, Vg.Col(92, 76, 176), l, 1.7f);
                b.Star(-4, -103, 5, Vg.Col(255, 226, 120), t * 0.4f);
                b.Star(7, -116, 3.4f, Vg.Col(255, 226, 120), 1);
                RanchPainter.Pom(b.At(new Vector2(18, -139 + MathF.Sin(t * 2))), 6, Vg.Col(255, 214, 104), t);
                break;
            default:
            {
                var straw = Vg.Col(232, 188, 96);
                b.Ellipse(0, -93, 27, 6, straw, l, 1.7f);
                b.Fan(new Vector2(0, -100), Craft.Soft(new(-14, -93), new(-11, -108), new(0, -112), new(11, -108), new(14, -93), new(0, -90)), straw, l, 1.7f);
                b.Curve(-14, -95, 0, -91, 14, -95, Vg.Col(214, 92, 84), 3.4f);
                b.Curve(4, -110, 8, -122, 14, -124, l, 2.6f);
                RanchPainter.Pom(b.At(new Vector2(15, -128 + MathF.Sin(t * 2))), 7, Vg.Col(240, 76, 82), t);
                break;
            }
        }
    }

    /// <summary>Manzanas que asoman en la copa de un árbol que aún no se ha sacudido hoy.</summary>
    public static void TreeApples(ImDrawListPtr dl, TownCam cam, TownProp tree, float t)
    {
        var v = Stand(Ground(dl, cam, t), tree.X, tree.Y, tree.Size / 130);
        foreach (var (x, y, g) in new[] { (-27f, -76f, false), (3f, -98f, true), (25f, -70f, false), (-4f, -64f, false) })
            RanchPainter.Apple(v.At(new Vector2(x + (MathF.Sin((t * 1.3f) + x) * 0.8f), y), MathF.Sin((t * 1.3f) + y) * 0.08f, 0.36f), g);
    }
}
