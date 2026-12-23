using System;
using System.Collections.Generic;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// Los aspectos del Paissa: cada uno cambia el plumaje y le añade su ropa. Unos se ganan con logros y otros se compran en el
/// Bazar Kupo del pueblo (<see cref="Pet.Catalog.PaissaSkins"/>).
/// </summary>
public static partial class PaissaPainter
{
    /// <summary>Los colores del plumaje y de la ropa de mayordomo.</summary>
    private sealed record Coat(uint Back, uint Deep, uint Light, uint Belly, uint BellyShade)
    {
        public uint Mask { get; init; } = Vg.Col(255, 253, 248);

        public uint MaskShade { get; init; } = Vg.Col(224, 206, 194);

        /// <summary>El plumón de alrededor de la cara.</summary>
        public uint Rim { get; init; } = Vg.Col(238, 206, 166);

        public uint Arm { get; init; } = Vg.Col(104, 102, 118);

        public uint ArmLight { get; init; } = Vg.Col(148, 146, 164);

        /// <summary>La pajarita (0: no lleva, porque se pone otra cosa al cuello).</summary>
        public uint Bow { get; init; } = Vg.Col(112, 78, 176);

        public uint Dots { get; init; } = Vg.Col(206, 180, 244);

        public uint Beak { get; init; } = Vg.Col(246, 158, 122);

        public uint IrisDeep { get; init; } = Vg.Col(176, 104, 40);

        public uint Iris { get; init; } = Vg.Col(238, 164, 66);

        public uint IrisLight { get; init; } = Vg.Col(255, 212, 118);

        /// <summary>Se le ve el penacho (con sombrero, no).</summary>
        public bool Crest { get; init; } = true;
    }

    private static readonly Coat Plain = new(Vg.Col(182, 112, 66), Vg.Col(142, 82, 46), Vg.Col(214, 150, 96), Vg.Col(252, 246, 234), Vg.Col(222, 206, 188));

    private static readonly Dictionary<string, Coat> Coats = new()
    {
        ["paissa_gala"] = new(Vg.Col(66, 64, 92), Vg.Col(42, 40, 64), Vg.Col(104, 102, 138), Vg.Col(254, 252, 250), Vg.Col(214, 212, 226)) { Rim = Vg.Col(196, 194, 214), Bow = Vg.Col(198, 52, 72), Dots = Vg.Col(255, 206, 206), Crest = false },
        ["paissa_fisher"] = new(Vg.Col(74, 144, 184), Vg.Col(46, 104, 146), Vg.Col(128, 196, 220), Vg.Col(248, 252, 250), Vg.Col(202, 224, 230)) { Rim = Vg.Col(186, 220, 230), Bow = 0, Iris = Vg.Col(92, 186, 196), IrisDeep = Vg.Col(38, 116, 138), IrisLight = Vg.Col(176, 236, 228), Crest = false },
        ["paissa_explorer"] = new(Vg.Col(130, 146, 84), Vg.Col(94, 110, 58), Vg.Col(176, 190, 118), Vg.Col(252, 248, 230), Vg.Col(222, 214, 184)) { Rim = Vg.Col(222, 214, 164), Bow = 0, Iris = Vg.Col(146, 180, 74), IrisDeep = Vg.Col(86, 116, 40), IrisLight = Vg.Col(214, 234, 136), Crest = false },
        ["paissa_knight"] = new(Vg.Col(120, 134, 160), Vg.Col(82, 94, 122), Vg.Col(172, 186, 208), Vg.Col(246, 248, 252), Vg.Col(204, 212, 226)) { Rim = Vg.Col(200, 208, 224), Bow = 0, Arm = Vg.Col(152, 164, 188), ArmLight = Vg.Col(214, 222, 236), Iris = Vg.Col(96, 160, 232), IrisDeep = Vg.Col(44, 92, 168), IrisLight = Vg.Col(180, 220, 255), Crest = false },
        ["paissa_moogle"] = new(Vg.Col(248, 244, 240), Vg.Col(212, 200, 204), Vg.Col(255, 255, 255), Vg.Col(255, 254, 252), Vg.Col(232, 222, 224)) { Rim = Vg.Col(250, 226, 226), Arm = Vg.Col(236, 226, 226), ArmLight = Vg.Col(255, 250, 248), Bow = Vg.Col(222, 66, 86), Dots = Vg.Col(255, 214, 214), Beak = Vg.Col(244, 122, 134), Crest = false },
        ["paissa_gold"] = new(Vg.Col(244, 192, 74), Vg.Col(206, 142, 42), Vg.Col(255, 226, 134), Vg.Col(255, 250, 230), Vg.Col(240, 220, 176)) { Rim = Vg.Col(255, 228, 156), Arm = Vg.Col(178, 126, 60), ArmLight = Vg.Col(226, 180, 104), Bow = 0, Iris = Vg.Col(176, 98, 206), IrisDeep = Vg.Col(108, 52, 148), IrisLight = Vg.Col(232, 182, 246), Crest = false },
        ["paissa_snow"] = new(Vg.Col(206, 226, 244), Vg.Col(152, 182, 214), Vg.Col(240, 248, 255), Vg.Col(255, 255, 255), Vg.Col(214, 228, 242)) { Rim = Vg.Col(226, 238, 250), Arm = Vg.Col(120, 142, 176), ArmLight = Vg.Col(176, 198, 226), Bow = 0, Iris = Vg.Col(112, 190, 240), IrisDeep = Vg.Col(52, 118, 184), IrisLight = Vg.Col(200, 238, 255), Crest = false },
        ["paissa_berry"] = new(Vg.Col(232, 84, 96), Vg.Col(188, 50, 70), Vg.Col(250, 134, 138), Vg.Col(255, 240, 238), Vg.Col(246, 206, 206)) { Rim = Vg.Col(255, 196, 192), Bow = Vg.Col(104, 176, 88), Dots = Vg.Col(222, 246, 200), Crest = false },
        ["paissa_bee"] = new(Vg.Col(248, 196, 66), Vg.Col(206, 144, 36), Vg.Col(255, 226, 124), Vg.Col(255, 250, 230), Vg.Col(242, 222, 176)) { Rim = Vg.Col(255, 230, 160), Arm = Vg.Col(76, 58, 56), ArmLight = Vg.Col(120, 96, 88), Bow = Vg.Col(72, 54, 54), Dots = Vg.Col(255, 216, 100), Crest = false },
        ["paissa_chocobo"] = new(Vg.Col(255, 212, 76), Vg.Col(232, 164, 40), Vg.Col(255, 238, 146), Vg.Col(255, 248, 216), Vg.Col(248, 224, 158)) { Rim = Vg.Col(255, 238, 170), Arm = Vg.Col(214, 140, 60), ArmLight = Vg.Col(248, 190, 106), Bow = 0, Beak = Vg.Col(246, 136, 52), Iris = Vg.Col(84, 150, 214), IrisDeep = Vg.Col(40, 88, 156), IrisLight = Vg.Col(170, 216, 250), Crest = false },
        ["paissa_pirate"] = new(Vg.Col(150, 62, 66), Vg.Col(106, 40, 48), Vg.Col(196, 100, 96), Vg.Col(252, 242, 226), Vg.Col(222, 202, 182)) { Rim = Vg.Col(236, 194, 170), Bow = 0, Crest = false },
        ["paissa_night"] = new(Vg.Col(70, 74, 146), Vg.Col(44, 46, 104), Vg.Col(116, 120, 198), Vg.Col(232, 234, 255), Vg.Col(190, 194, 236)) { Mask = Vg.Col(248, 248, 255), Rim = Vg.Col(176, 180, 232), Bow = Vg.Col(246, 202, 92), Dots = Vg.Col(255, 246, 206), Iris = Vg.Col(246, 206, 96), Crest = false },
        [NurseCoat] = new(Vg.Col(246, 196, 200), Vg.Col(222, 150, 164), Vg.Col(255, 226, 226), Vg.Col(255, 252, 250), Vg.Col(240, 216, 218)) { Mask = Vg.Col(255, 252, 250), MaskShade = Vg.Col(240, 214, 214), Rim = Vg.Col(255, 218, 214), Arm = Vg.Col(226, 158, 170), ArmLight = Vg.Col(250, 200, 206), Bow = 0, Beak = Vg.Col(250, 156, 104), Iris = Vg.Col(96, 184, 196), IrisDeep = Vg.Col(38, 110, 134), IrisLight = Vg.Col(182, 238, 236), Crest = false },
        ["paissa_tonberry"] = new(Vg.Col(140, 184, 118), Vg.Col(98, 142, 84), Vg.Col(184, 218, 156), Vg.Col(232, 246, 214), Vg.Col(196, 220, 176)) { Mask = Vg.Col(222, 242, 200), MaskShade = Vg.Col(178, 206, 158), Rim = Vg.Col(154, 108, 72), Arm = Vg.Col(120, 164, 100), ArmLight = Vg.Col(176, 212, 150), Bow = 0, Iris = Vg.Col(255, 206, 72), IrisDeep = Vg.Col(196, 126, 34), IrisLight = Vg.Col(255, 240, 160), Beak = Vg.Col(232, 176, 96), Crest = false },
    };

    private const string NurseCoat = "nurse";

    /// <summary>Nacarina, la enfermera de la caracola. <paramref name="talk"/>: está hablando.</summary>
    public static void Nurse(Vg v, bool talk, float t, bool flip) => Draw(v, talk ? Pose.Sing : Pose.Idle, t, flip, skin: NurseCoat);

    /// <summary>El que se está dibujando.</summary>
    private static Coat coat = Plain;
    private static string? worn;

    private static uint Brown => coat.Back;

    private static uint BrownDark => coat.Deep;

    private static uint BrownLight => coat.Light;

    private static uint Fluff => coat.Belly;

    private static uint FluffShade => coat.BellyShade;

    private static uint Face => coat.Mask;

    private static uint Gray => coat.Arm;

    private static uint GrayLight => coat.ArmLight;

    private static uint Bow => coat.Bow;

    private static void Dress(string? skin)
    {
        worn = skin != null && Coats.ContainsKey(skin) ? skin : null;
        coat = worn == null ? Plain : Coats[worn];
    }

    // ---------------- Por detrás ----------------

    /// <summary>Alas y capas, detrás del cuerpo. <paramref name="move"/>: lo que se agita (de 0 a 1).</summary>
    private static void SkinBehind(Vg w, float t, float f, float move)
    {
        var flap = MathF.Sin(t * (5 + (move * 9))) * (0.1f + (move * 0.16f));
        switch (worn)
        {
            case "paissa_moogle":
                for (var s = -1; s <= 1; s += 2)
                {
                    var g = w.At(new Vector2(s * 14, -30), s * (-0.2f - flap));
                    var wing = Vg.Col(150, 104, 196);
                    MogPainter.Solid(g, new Vector2(s * 10, -7), Craft.Soft(new Vector2(0, 2), new(s * 7, -10), new(s * 19, -15), new(s * 21, -6), new(s * 16, -3.4f), new(s * 16.4f, 2.4f), new(s * 10, 2.6f), new(s * 6, 6.4f)), wing, Vg.Darken(wing, 0.24f), Ink, 1.4f, 0.9f);
                    g.Curve(s * 2, 0, s * 8, -8, s * 18, -12.6f, Vg.Lighten(wing, 0.34f), 1.2f);
                    g.Curve(s * 3, 1, s * 9, -4, s * 15, -3.4f, Vg.Darken(wing, 0.24f), 1);
                }

                break;
            case "paissa_bee":
                for (var s = -1; s <= 1; s += 2)
                {
                    for (var i = 0; i < 2; i++)
                    {
                        var g = w.At(new Vector2(s * 15, -29 + (i * 5)), s * (-0.35f + (i * 0.75f) + (MathF.Sin(t * 26) * 0.09f)));
                        g.Ellipse(s * 11, 0, 11.6f - (i * 2.4f), 5.6f - i, Vg.Col(226, 244, 255, 210), Vg.Col(116, 148, 182), 1.2f);
                        g.Curve(s * 2, 0, s * 9, -2.4f, s * 18, -0.6f, Vg.Col(150, 184, 214, 190), 0.9f);
                        g.Ellipse(s * 13, -2, 4, 1.4f, Vg.Col(255, 255, 255, 220));
                    }
                }

                break;
            case "paissa_gold":
            {
                var red = Vg.Col(186, 44, 62);
                var sway = MathF.Sin(t * 2.2f) * (1 + (move * 3));
                MogPainter.Solid(w, new Vector2(0, -12), Craft.Soft(new Vector2(-13, -30), new(0, -33), new(13, -30), new(24 - sway, -12), new(27 - sway, 2), new(12 - sway, 0.6f), new(0, 2.6f), new(-12 - sway, 0.6f), new(-27 - sway, 2), new(-24 - sway, -12)), red, Vg.Darken(red, 0.3f), Ink, 1.5f, 0.93f);
                for (var i = -4; i <= 4; i++)
                    w.Ellipse((i * 6.4f) - sway, 0.4f + (i % 2 == 0 ? 1.4f : 0), 3.6f, 2.4f, Craft.White, Vg.Col(196, 176, 176), 0.9f);
                break;
            }

            case "paissa_tonberry":
            {
                var robe = Vg.Col(148, 102, 66);
                for (var i = -3; i <= 3; i++)
                    MogPainter.Horn(w, new Vector2((i * 4.8f) - 3.4f, -6), new Vector2((i * 4.8f) - 3, -1), new Vector2(i * 5, 2.4f - (MathF.Abs(i) * 0.7f)), new Vector2((i * 4.8f) + 3, -1), new Vector2((i * 4.8f) + 3.4f, -6), i % 2 == 0 ? robe : Vg.Darken(robe, 0.14f), Ink, 1.1f);
                break;
            }
        }
    }

    // ---------------- En el cuerpo ----------------

    /// <summary>Lo que va sobre el plumón del cuerpo, debajo de la cabeza y de los brazos.</summary>
    private static void SkinBody(Vg w, float t, float f)
    {
        switch (worn)
        {
            case NurseCoat:
            {
                // Delantal con volante, bolsillo con corazón y un collar de perlas.
                var cloth = Vg.Col(255, 255, 255);
                for (var i = -4; i <= 4; i++)
                    w.Ellipse(i * 3, -3.4f - (MathF.Abs(i) * 0.7f), 2.6f, 2.3f, Vg.Col(226, 240, 244), Ink, 1);
                MogPainter.Solid(w, new Vector2(0, -12), Craft.Soft(new Vector2(-7, -23), new(7, -23), new(11.6f, -14), new(12.6f, -5), new(0, -2), new(-12.6f, -5), new(-11.6f, -14)), cloth, Vg.Col(218, 230, 238), Ink, 1.2f, 0.92f);
                w.Curve(-11.4f, -15, 0, -11.6f, 11.4f, -15, Vg.Col(120, 200, 200), 1.8f);
                Craft.Round(w, -5, -11, 5, -4.6f, 1.6f, Vg.Col(238, 246, 250), Vg.Col(150, 170, 186), 0.9f);
                w.Heart(0, -8, 2.4f, Vg.Col(232, 74, 92));
                for (var i = -4; i <= 4; i++)
                    w.Circle(i * 2.5f, -22 + ((16 - (i * i)) * 0.2f), 1.3f, Vg.Col(255, 250, 244), Vg.Col(176, 140, 156), 0.7f);
                w.Circle(0, -17.4f, 2, Vg.Col(130, 206, 210), Ink, 0.8f);
                break;
            }

            case "paissa_gala":
                // Frac con solapas, pañuelo y botones.
                for (var s = -1; s <= 1; s += 2)
                {
                    MogPainter.Solid(w, new Vector2(s * 12, -14), Craft.Soft(new Vector2(s * 6, -29), new(s * 15, -28), new(s * 19, -16), new(s * 15.4f, -4), new(s * 8, -1.6f), new(s * 7.4f, -11), new(s * 10, -18)), Vg.Col(50, 48, 72), Vg.Col(34, 32, 52), Ink, 1.2f, 0.92f);
                    w.Poly(new Vector2[] { new(s * 5, -27), new(s * 12.6f, -22.6f), new(s * 10.6f, -19.4f), new(s * 12, -17.6f), new(s * 7.4f, -10.4f) }, Vg.Col(76, 74, 106), Ink, 1);
                    w.Circle(s * 10.4f, -8, 0.9f, Gold);
                }

                w.Poly(new Vector2[] { new(12.6f, -14.4f), new(14, -17.4f), new(15, -15.4f), new(16.6f, -17), new(17, -13.8f) }, Craft.White, Ink, 0.8f);
                break;
            case "paissa_fisher":
            {
                // Chaleco de bolsillos con anzuelos de colores.
                var vest = Vg.Col(214, 176, 108);
                for (var s = -1; s <= 1; s += 2)
                {
                    MogPainter.Solid(w, new Vector2(s * 13, -15), Craft.Soft(new Vector2(s * 8, -28), new(s * 16, -27), new(s * 20, -16), new(s * 17, -4.6f), new(s * 9, -3.4f), new(s * 8, -14)), vest, Vg.Darken(vest, 0.2f), Ink, 1.2f, 0.92f);
                    Craft.Round(w, (s * 13) - 3.6f, -13.4f, (s * 13) + 3.6f, -7.4f, 1.2f, Vg.Lighten(vest, 0.2f), Ink, 0.9f);
                    w.Line((s * 13) - 3.4f, -11.4f, (s * 13) + 3.4f, -11.4f, Vg.Darken(vest, 0.35f), 0.9f);
                }

                Fly(w, new Vector2(-13, -19), Vg.Col(232, 86, 92));
                Fly(w, new Vector2(12.6f, -20), Vg.Col(120, 186, 92));
                break;
            }

            case "paissa_explorer":
            {
                // Correa cruzada, zurrón y pañuelo.
                w.Line(-13, -28, 12, -5.4f, Ink, 4.6f);
                w.Line(-13, -28, 12, -5.4f, Vg.Col(170, 112, 66), 3);
                Craft.Stitch(w, new Vector2(-12, -27), new Vector2(11, -6.4f), Vg.Col(240, 206, 150));
                Craft.Block(w, 7.6f, -9, 18, -0.6f, 2, Vg.Col(188, 128, 76), 1.2f);
                Craft.Round(w, 7.2f, -9.6f, 18.4f, -5, 1.8f, Vg.Col(160, 102, 58), Ink, 1);
                w.Circle(12.8f, -5, 1.1f, Gold, Ink, 0.7f);
                Kerchief(w, Vg.Col(226, 112, 70), Vg.Col(255, 214, 140));
                break;
            }

            case "paissa_knight":
            {
                // Peto con el escudo de un pompón.
                var steel = Vg.Col(196, 206, 224);
                MogPainter.Solid(w, new Vector2(0, -15), Craft.Soft(new Vector2(-13, -26), new(0, -28), new(13, -26), new(17, -17), new(14, -7), new(0, -2.6f), new(-14, -7), new(-17, -17)), steel, Vg.Darken(steel, 0.2f), Ink, 1.4f, 0.92f);
                w.Curve(-12, -23, -13.4f, -15, -9.6f, -8.6f, Craft.White, 1.8f);
                foreach (var (x, y) in new[] { (-12f, -24f), (12f, -24f), (-12f, -9f), (12f, -9f) })
                    w.Circle(x, y, 0.9f, Gold, Ink, 0.6f);
                MogPainter.Solid(w, new Vector2(0, -14), Craft.Soft(new Vector2(-6.4f, -20.4f), new(0, -21.4f), new(6.4f, -20.4f), new(6, -12.4f), new(0, -6.8f), new(-6, -12.4f)), Vg.Col(66, 104, 178), Vg.Col(44, 74, 140), Ink, 1.1f, 0.9f);
                w.Circle(0, -15.4f, 2.7f, Vg.Col(228, 66, 80), Ink, 0.9f);
                w.Line(0, -12.6f, 0, -9.6f, Craft.White, 1.1f);
                break;
            }

            case "paissa_gold":
                // Cuello de armiño con broche.
                for (var i = 0; i <= 10; i++)
                {
                    var (sn, cs) = MathF.SinCos(MathF.PI * i / 10);
                    var p = new Vector2(cs * 15.4f, -26 + (sn * 6.4f));
                    w.Circle(p.X, p.Y, 3.5f, Craft.White, Vg.Col(196, 176, 176), 0.9f);
                    if (i % 2 == 1)
                        w.Ellipse(p.X, p.Y + 0.6f, 0.7f, 1.3f, Ink);
                }

                w.Ellipse(0, -18.6f, 3.6f, 4, Gold, Ink, 1.1f);
                w.Ellipse(0, -18.6f, 2.2f, 2.6f, Vg.Col(150, 76, 196));
                w.Circle(-0.7f, -19.6f, 0.7f, Craft.White);
                break;
            case "paissa_snow":
                Flakes(w, t);
                Scarf(w, t, f, Vg.Col(226, 82, 92), Vg.Col(255, 246, 240));
                break;
            case "paissa_berry":
                // Pepitas por la espalda y hojas al cuello.
                foreach (var (x, y) in new[] { (-16.4f, -13f), (16.4f, -13f), (-15.4f, -22f), (15.4f, -22f), (-12.4f, -5f), (12.4f, -5f) })
                    w.Ellipse(x, y, 0.9f, 1.5f, Vg.Col(255, 226, 124), Vg.Col(150, 40, 58), 0.6f);
                for (var i = -3; i <= 3; i++)
                    MogPainter.Feather(w, new Vector2(i * 4, -24), new Vector2(i * 6.2f, -16.6f + (MathF.Abs(i) * 0.9f)), 2.5f, i % 2 == 0 ? Vg.Col(116, 188, 92) : Vg.Col(142, 208, 110), Ink, 1);
                break;
            case "paissa_bee":
            {
                // Rayas a los lados.
                var dark = Vg.Col(76, 56, 54);
                for (var s = -1; s <= 1; s += 2)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        var y = -23.4f + (i * 7.2f);
                        var edge = i switch { 0 => 16.2f, 1 => 17.6f, _ => 16 };
                        w.Curve(s * edge, y, s * (edge - 2), y + 1.6f, s * (edge - 5.4f), y + 1.8f, dark, 3.2f);
                    }
                }

                w.Curve(-9.6f, -6.6f, 0, -2.4f, 9.6f, -6.6f, dark, 2.4f);
                break;
            }

            case "paissa_chocobo":
                Kerchief(w, Vg.Col(74, 146, 206), Vg.Col(255, 240, 190));
                w.Circle(0, -15.4f, 1.8f, Gold, Ink, 0.8f);
                break;
            case "paissa_pirate":
            {
                // Camiseta de rayas, fajín y hebilla.
                for (var i = 0; i < 4; i++)
                {
                    var y = -24.6f + (i * 4.4f);
                    var half = 12.6f + (MathF.Sin((i + 0.6f) / 4 * MathF.PI) * 2.4f);
                    w.Curve(-half, y - 1, 0, y + 2.6f, half, y - 1, Vg.Col(70, 104, 160), 1.9f);
                }

                var sash = Vg.Col(212, 62, 66);
                MogPainter.Solid(w, new Vector2(0, -6), Craft.Soft(new Vector2(-18, -10), new(0, -6.4f), new(18, -10), new(17.4f, -5), new(0, -1.6f), new(-17.4f, -5)), sash, Vg.Darken(sash, 0.24f), Ink, 1.2f, 0.9f);
                Craft.Round(w, -3.6f, -7.4f, 3.6f, -0.8f, 1.2f, Gold, Ink, 1);
                Craft.Round(w, -1.7f, -5.6f, 1.7f, -2.6f, 0.6f, sash, Ink, 0.7f);
                break;
            }

            case "paissa_night":
                for (var i = 0; i < 9; i++)
                {
                    var s = i % 2 == 0 ? -1 : 1;
                    var y = -5 - (i * 2.3f);
                    var p = new Vector2(s * (13.4f + (MathF.Sin(-y / 26 * MathF.PI) * 2.6f)), y);
                    w.Star(p.X, p.Y, 1.5f + (MathF.Sin((t * 3) + (i * 1.9f)) * 0.7f), Vg.Col(255, 236, 150), i);
                }

                break;
            case "paissa_tonberry":
            {
                // El sayal, cerrado con una cuerda, y el farol colgado.
                var robe = Vg.Col(160, 112, 74);
                for (var s = -1; s <= 1; s += 2)
                    MogPainter.Solid(w, new Vector2(s * 13, -14), Craft.Soft(new Vector2(s * 5, -28), new(s * 16, -28), new(s * 21, -15), new(s * 18, -2.6f), new(s * 8.4f, 0), new(s * 6.4f, -12)), robe, Vg.Darken(robe, 0.22f), Ink, 1.3f, 0.92f);
                w.Curve(-18.6f, -9.4f, 0, -5.4f, 18.6f, -9.4f, Ink, 3.4f);
                w.Curve(-18.6f, -9.4f, 0, -5.4f, 18.6f, -9.4f, Vg.Col(236, 210, 150), 1.9f);
                Lantern(w.At(new Vector2(-f * 17.6f, -8), MathF.Sin(t * 2.6f) * 0.12f), t);
                break;
            }
        }
    }

    // ---------------- En la cabeza ----------------

    /// <summary>Sombreros y demás, con el origen en el centro de la cara. <paramref name="sway"/>: lo que se mueven las puntas.</summary>
    private static void SkinHead(Vg h, float t, float sway, bool shut)
    {
        switch (worn)
        {
            case NurseCoat:
            {
                // Cofia con forma de concha, con su corazón.
                var cap = Vg.Col(255, 255, 255);
                MogPainter.Solid(h, new Vector2(0, -17), Craft.Soft(new Vector2(-12, -11), new(-14, -18), new(-8, -24), new(0, -26), new(8, -24), new(14, -18), new(12, -11), new(0, -9.4f)), cap, Vg.Col(214, 226, 238), Ink, 1.4f, 0.92f);
                for (var i = -2; i <= 2; i++)
                    h.Curve(i * 2.4f, -11, i * 4, -17, i * 4.6f, -23.4f + (MathF.Abs(i) * 1.2f), Vg.Col(196, 212, 226), 1);
                h.Curve(-12.4f, -11.6f, 0, -8.6f, 12.4f, -11.6f, Vg.Col(120, 200, 200), 2.6f);
                h.Heart(0, -16.4f, 4.4f, Vg.Col(232, 74, 92));
                h.Rect(-0.7f, -19, 0.7f, -14.6f, Craft.White);
                h.Rect(-2.3f, -17.6f, 2.3f, -16.2f, Craft.White);

                // Una estrella de mar en el lazo.
                h.Star(-12.6f, -9, 4.6f, Ink, 0.2f + (sway * 0.05f));
                h.Star(-12.6f, -9, 3.4f, Vg.Col(255, 168, 110), 0.2f + (sway * 0.05f));
                break;
            }

            case "paissa_gala":
            {
                var hat = Vg.Col(46, 44, 66);
                var g = h.At(new Vector2(2.4f, -14.6f), 0.12f);
                Craft.Round(g, -8, -15, 8, 1, 2, hat, Ink, 1.4f);
                g.Ellipse(0, -14.6f, 7.8f, 2, Vg.Lighten(hat, 0.14f), Ink, 1);
                g.Rect(-8, -4.4f, 8, -0.6f, Vg.Col(198, 52, 72), Ink, 0.9f);
                g.Ellipse(0, 0.6f, 13, 2.8f, hat, Ink, 1.4f);
                g.Line(-5.4f, -12, -5.4f, -6, Vg.Col(120, 118, 150), 1.5f);

                // Monóculo con cadenita.
                h.Arc(6.1f, -0.8f, 6.3f, 6.3f, 0, MathF.Tau, Ink, 2.4f);
                h.Arc(6.1f, -0.8f, 6.3f, 6.3f, 0, MathF.Tau, Gold, 1.4f);
                h.Curve(11.6f, 2, 15 + (sway * 0.4f), 8, 12, 13, Gold, 0.9f);
                break;
            }

            case "paissa_fisher":
            {
                var cloth = Vg.Col(226, 196, 132);
                MogPainter.Solid(h, new Vector2(0, -18), Craft.Soft(new Vector2(-12, -12), new(-11, -20.6f), new(0, -24.6f), new(11, -20.6f), new(12, -12), new(0, -10)), cloth, Vg.Darken(cloth, 0.18f), Ink, 1.4f, 0.92f);
                h.Curve(-12, -13.6f, 0, -10.6f, 12, -13.6f, Vg.Col(92, 138, 96), 3);
                MogPainter.Solid(h, new Vector2(0, -10), Craft.Soft(new Vector2(-11, -13.4f), new(0, -11.6f), new(11, -13.4f), new(19.6f, -7.6f), new(12, -8.4f), new(0, -7.6f), new(-12, -8.4f), new(-19.6f, -7.6f)), Vg.Lighten(cloth, 0.12f), Vg.Darken(cloth, 0.1f), Ink, 1.3f, 0.92f);
                Fly(h, new Vector2(-6.4f, -14.4f), Vg.Col(232, 86, 92));
                Fly(h, new Vector2(5.4f, -14), Vg.Col(94, 162, 226));
                break;
            }

            case "paissa_explorer":
            {
                var hat = Vg.Col(240, 226, 188);
                h.Ellipse(0, -9.6f, 19.4f, 4.2f, Vg.Darken(hat, 0.14f), Ink, 1.4f);
                MogPainter.Solid(h, new Vector2(0, -17), Craft.Soft(new Vector2(-13.4f, -10.4f), new(-11.6f, -19), new(0, -24), new(11.6f, -19), new(13.4f, -10.4f), new(0, -8.4f)), hat, Vg.Darken(hat, 0.13f), Ink, 1.4f, 0.92f);
                h.Curve(-13.4f, -12, 0, -9.4f, 13.4f, -12, Vg.Col(150, 100, 60), 2.8f);
                h.Curve(0, -23.4f, 0.8f, -17, 0, -11.4f, Vg.Darken(hat, 0.2f), 1);
                h.Circle(0, -24, 1.4f, Vg.Darken(hat, 0.2f), Ink, 0.9f);

                // La mariposa que se le ha posado.
                var g = h.At(new Vector2(9, -20.6f), 0.4f);
                var open = 0.55f + (MathF.Abs(MathF.Sin(t * 1.7f)) * 0.45f);
                for (var s = -1; s <= 1; s += 2)
                {
                    g.Ellipse(s * 3 * open, -1.6f, 3 * open, 2.8f, Vg.Col(120, 170, 240), Ink, 0.9f);
                    g.Ellipse(s * 2.4f * open, 2, 2.2f * open, 2, Vg.Col(176, 208, 255), Ink, 0.8f);
                }

                g.Line(0, -3, 0, 3, Ink, 1.3f);
                break;
            }

            case "paissa_knight":
            {
                var steel = Vg.Col(196, 206, 224);
                var red = Vg.Col(222, 60, 74);
                for (var i = 0; i < 4; i++)
                    MogPainter.Feather(h, new Vector2(0, -18), new Vector2(-3 - (i * 4.6f) + sway, -31 + (i * i * 0.9f)), 3.4f, i % 2 == 0 ? red : Vg.Lighten(red, 0.2f), Ink, 1.1f);
                MogPainter.Solid(h, new Vector2(0, -12), Craft.Soft(new Vector2(-18.4f, -3), new(-16.6f, -13), new(-8, -19.4f), new(0, -20.6f), new(8, -19.4f), new(16.6f, -13), new(18.4f, -3), new(14, -7.4f), new(0, -10.4f), new(-14, -7.4f)), steel, Vg.Darken(steel, 0.2f), Ink, 1.5f, 0.92f);
                h.Curve(-13.6f, -10, -10, -16.4f, -2, -18, Craft.White, 1.8f);
                h.Curve(0, -20.4f, 1, -15, 0, -10.6f, Gold, 2.2f);
                h.Curve(-14, -7.6f, 0, -12.8f, 14, -7.6f, Gold, 1.7f);
                foreach (var s in new[] { -1, 1 })
                    h.Circle(s * 15.6f, -5.6f, 2, Gold, Ink, 0.9f);
                break;
            }

            case "paissa_moogle":
            {
                for (var s = -1; s <= 1; s += 2)
                {
                    MogPainter.Horn(h, new Vector2(s * 6, -14.4f), new Vector2(s * 7, -23), new Vector2(s * 14.6f, -25), new Vector2(s * 16, -17), new Vector2(s * 14.4f, -9.6f), Brown, Ink, 1.4f);
                    MogPainter.Horn(h, new Vector2(s * 8.4f, -15), new Vector2(s * 9, -20.6f), new Vector2(s * 13.4f, -21.6f), new Vector2(s * 13.8f, -16.4f), new Vector2(s * 12.8f, -12), Vg.Col(250, 186, 196));
                }

                var p = new Vector2(sway * 2, -34);
                h.Curve(0, -17, -2, -26, p.X, p.Y + 4, Ink, 2.6f);
                h.Curve(0, -17, -2, -26, p.X, p.Y + 4, Vg.Col(196, 156, 156), 1.2f);
                MogPainter.Solid(h, p, Craft.Soft(p + new Vector2(0, -5.4f), p + new Vector2(5.2f, -1.6f), p + new Vector2(3.6f, 4.4f), p + new Vector2(-3.6f, 4.4f), p + new Vector2(-5.2f, -1.6f)), Vg.Col(228, 62, 80), Vg.Col(182, 38, 62), Ink, 1.3f, 0.88f);
                h.Ellipse(p.X - 1.6f, p.Y - 2, 1.5f, 1.1f, Vg.Col(255, 184, 190));
                break;
            }

            case "paissa_gold":
            {
                var g = h.At(new Vector2(0, -14.6f), sway * 0.02f);
                g.Poly(new Vector2[] { new(-10, 1), new(-11.4f, -9), new(-6, -4.4f), new(0, -12), new(6, -4.4f), new(11.4f, -9), new(10, 1) }, Vg.Col(255, 214, 92), Ink, 1.5f);
                Craft.Round(g, -10.6f, -1.6f, 10.6f, 2.4f, 1.6f, Vg.Col(240, 180, 58), Ink, 1.2f);
                foreach (var (x, y, col) in new[] { (-11.4f, -9.6f, Vg.Col(226, 74, 96)), (0f, -12.8f, Vg.Col(110, 176, 242)), (11.4f, -9.6f, Vg.Col(226, 74, 96)) })
                    g.Circle(x, y, 1.9f, col, Ink, 0.9f);
                for (var i = -2; i <= 2; i++)
                    g.Circle(i * 4.4f, 0.4f, 1.1f, i % 2 == 0 ? Vg.Col(150, 76, 196) : Craft.White, Ink, 0.6f);
                g.Star(7, -5.6f, 1.6f + (MathF.Sin(t * 3) * 1.2f), Craft.White, t * 0.6f);
                break;
            }

            case "paissa_snow":
            {
                var wool = Vg.Col(94, 140, 206);
                MogPainter.Solid(h, new Vector2(0, -17), Craft.Soft(new Vector2(-14, -9), new(-12, -19), new(0, -25), new(12, -19), new(14, -9), new(0, -8)), wool, Vg.Darken(wool, 0.2f), Ink, 1.4f, 0.92f);
                for (var i = -2; i <= 2; i++)
                    h.Star(i * 4.8f, -16.4f - (2.4f - (MathF.Abs(i) * 1.2f)), 1.5f, Craft.White, i);
                Craft.Round(h, -15.4f, -12, 15.4f, -6.4f, 2.7f, Craft.White, Ink, 1.3f);
                for (var i = -6; i <= 6; i++)
                    h.Line(i * 2.2f, -11, i * 2.2f, -7.4f, Vg.Col(196, 212, 230), 0.9f);
                MogPainter.Fuzz(h, sway * 0.5f, -26, 4, 3.8f, 12, 1.3f, 0, Craft.White, Ink, 1.1f);
                break;
            }

            case "paissa_berry":
            {
                for (var i = -3; i <= 3; i++)
                    MogPainter.Feather(h, new Vector2(i * 0.8f, -17), new Vector2((i * 6) + (sway * 0.4f), -14 - (4 - (MathF.Abs(i) * 1.7f)) + (MathF.Abs(i) * 1.5f)), 3.2f, i % 2 == 0 ? Vg.Col(116, 188, 92) : Vg.Col(142, 208, 110), Ink, 1.1f);
                h.Curve(0, -18, 1, -23, 4 + sway, -25.4f, Ink, 3.6f);
                h.Curve(0, -18, 1, -23, 4 + sway, -25.4f, Vg.Col(104, 168, 82), 2);
                foreach (var (x, y) in new[] { (-13.4f, -5f), (13.4f, -5f), (-10f, -11f), (10f, -11f), (-15.6f, 1.6f), (15.6f, 1.6f) })
                    h.Ellipse(x, y, 0.8f, 1.3f, Vg.Col(255, 226, 124), Vg.Col(150, 40, 58), 0.6f);
                break;
            }

            case "paissa_bee":
                for (var s = -1; s <= 1; s += 2)
                {
                    var tip = new Vector2((s * 10) + sway, -29);
                    h.Curve(s * 4, -16, s * 4, -25, tip.X, tip.Y, Ink, 2.2f);
                    h.Circle(tip.X, tip.Y, 2.7f, Vg.Col(76, 56, 54), Ink, 1);
                    h.Circle(tip.X - 0.8f, tip.Y - 0.9f, 0.8f, Vg.Col(176, 150, 138));
                }

                h.Curve(-9.6f, -13.6f, 0, -17.6f, 9.6f, -13.6f, Vg.Col(76, 56, 54), 2.6f);
                break;
            case "paissa_chocobo":
                foreach (var (x, y, wide) in new[] { (-9f, -25f, 3.2f), (8f, -26f, 3.2f), (-3.4f, -30f, 3.8f), (4.4f, -32f, 4f) })
                    MogPainter.Feather(h, new Vector2(x * 0.3f, -14.6f), new Vector2(x + sway, y), wide, x > 0 ? BrownLight : Brown, Ink, 1.2f, BrownDark);

                // Un pico más grande, de chocobo.
                h.Curve(-3.4f, 3.4f, 0, 0.6f, 3.4f, 3.4f, Vg.Col(255, 176, 92), 1.6f);
                break;
            case "paissa_pirate":
            {
                var hat = Vg.Col(62, 56, 78);
                MogPainter.Solid(h, new Vector2(0, -16), Craft.Soft(new Vector2(-20.6f, -13), new(-11, -21), new(0, -27), new(11, -21), new(20.6f, -13), new(12, -9.4f), new(0, -12), new(-12, -9.4f)), hat, Vg.Darken(hat, 0.24f), Ink, 1.5f, 0.92f);
                h.Curve(-19, -12.4f, 0, -11.6f, 19, -12.4f, Gold, 1.8f);
                h.Circle(0, -18.4f, 3.2f, Craft.White, Ink, 0.9f);
                foreach (var s in new[] { -1, 1 })
                {
                    h.Tri(s * 1.2f, -21, s * 3.6f, -23, s * 3.2f, -19.6f, Craft.White, Ink, 0.7f);
                    h.Circle(s * 1.1f, -18.4f, 0.7f, Ink);
                }

                h.Circle(0, -24.4f, 1.3f, Vg.Col(228, 62, 80), Ink, 0.7f);

                // Parche.
                h.Curve(-17, -7, -4, -7, 4, 8, Ink, 1.6f);
                h.Ellipse(-6.1f, -0.6f, 6, 5.6f, Vg.Col(54, 48, 66), Ink, 1.2f);
                h.Curve(-9.6f, -2.4f, -7.4f, -4.8f, -4.4f, -4.2f, Vg.Col(118, 110, 140), 1.2f);
                break;
            }

            case "paissa_night":
            {
                var hat = Vg.Col(82, 60, 156);
                MogPainter.Solid(h, new Vector2(1, -20), Craft.Soft(new Vector2(-12.4f, -11), new(-6, -20), new(-1, -31), new(7 + sway, -36), new(11.4f + sway, -31), new(6.4f, -27), new(8, -19), new(12.4f, -11), new(0, -9)), hat, Vg.Darken(hat, 0.24f), Ink, 1.5f, 0.92f);
                h.Ellipse(0, -10.4f, 18.4f, 3.6f, Vg.Lighten(hat, 0.1f), Ink, 1.4f);
                h.Curve(-11.6f, -12.8f, 0, -10.8f, 11.6f, -12.8f, Gold, 2.2f);
                h.Star(10.4f + sway, -31, 2.8f, Gold, t * 0.5f);
                h.Star(-2.6f, -20.6f, 2, Vg.Col(255, 236, 150), 0.3f);
                h.Star(4, -16.6f, 1.4f, Vg.Col(255, 236, 150), 1);
                h.Arc(2.4f, -24.4f, 2.2f, 2.2f, 0.6f, 4.4f, Vg.Col(255, 236, 150), 1.3f);
                break;
            }

            case "paissa_tonberry":
            {
                var robe = Vg.Col(160, 112, 74);
                var g = h.At(new Vector2(0, -1));
                MogPainter.Solid(g, new Vector2(0, -15), Craft.Soft(new Vector2(-19, 3), new(-18, -9), new(-9, -19.4f), new(2 + sway, -25), new(9, -19.4f), new(18, -9), new(19, 3), new(14.6f, -4.6f), new(8, -10.6f), new(0, -9), new(-8, -10.6f), new(-14.6f, -4.6f)), robe, Vg.Darken(robe, 0.22f), Ink, 1.5f, 0.93f);
                g.Curve(-13, -10.4f, -8, -17, 0, -20, Vg.Lighten(robe, 0.24f), 1.6f);
                for (var i = -1; i <= 1; i++)
                    g.Line((i * 6) - 1.2f, -14.6f + MathF.Abs(i), (i * 6) + 1.2f, -14 + MathF.Abs(i), Vg.Col(236, 210, 150), 1);
                break;
            }
        }
    }

    // ---------------- Piezas ----------------

    /// <summary>Un anzuelo con plumas de color.</summary>
    private static void Fly(Vg v, Vector2 p, uint col)
    {
        v.Curve(p.X, p.Y - 1.4f, p.X + 1.8f, p.Y + 2.8f, p.X - 1.2f, p.Y + 2.2f, Vg.Col(150, 158, 176), 1);
        MogPainter.Feather(v, p, p + new Vector2(-2.6f, -3.2f), 1.2f, col, Ink, 0.7f);
        MogPainter.Feather(v, p, p + new Vector2(2.4f, -3), 1.2f, Vg.Lighten(col, 0.35f), Ink, 0.7f);
        v.Circle(p.X, p.Y, 0.8f, Gold);
    }

    /// <summary>Pañuelo de pico anudado al cuello.</summary>
    private static void Kerchief(Vg w, uint col, uint dots)
    {
        MogPainter.Solid(w, new Vector2(0, -20), Craft.Soft(new Vector2(-14.6f, -26), new(0, -23), new(14.6f, -26), new(11, -20.6f), new(0, -12.4f), new(-11, -20.6f)), col, Vg.Darken(col, 0.22f), Ink, 1.3f, 0.92f);
        foreach (var (x, y) in new[] { (-8.4f, -21.6f), (8.4f, -21.6f), (-3f, -18.8f), (3f, -18.8f), (0f, -15.2f) })
            w.Circle(x, y, 0.9f, dots);
    }

    private static void Scarf(Vg w, float t, float f, uint a, uint b)
    {
        var wave = MathF.Sin(t * 2.6f) * 1.2f;
        for (var i = 0; i < 5; i++)
        {
            var (y0, y1) = (-20 + (i * 3.6f), -20 + ((i + 1) * 3.6f));
            var (d0, d1) = (wave * i / 5, wave * (i + 1) / 5);
            w.Poly(new Vector2[] { new((f * 6) - 3.4f + d0, y0), new((f * 6) + 3.4f + d0, y0), new((f * 6) + 3.6f + d1, y1), new((f * 6) - 3.6f + d1, y1) }, i % 2 == 0 ? a : b, Ink, 1);
        }

        for (var i = -1; i <= 1; i++)
            w.Line((f * 6) + (i * 2.2f) + wave, -2, (f * 6) + (i * 2.4f) + wave, 0.8f, a, 1.3f);
        MogPainter.Solid(w, new Vector2(0, -22), Craft.Soft(new Vector2(-16, -26), new(0, -23.4f), new(16, -26), new(15.4f, -20.6f), new(0, -17), new(-15.4f, -20.6f)), a, Vg.Darken(a, 0.2f), Ink, 1.3f, 0.92f);
        for (var i = -1; i <= 1; i++)
            w.Line(i * 8, -23.8f + (MathF.Abs(i) * -1f), i * 7.6f, -19 + (MathF.Abs(i) * -1.2f), b, 2.4f);
    }

    /// <summary>Motitas de copo en el plumaje.</summary>
    private static void Flakes(Vg w, float t)
    {
        foreach (var (x, y) in new[] { (-15.4f, -11f), (15.4f, -11f), (-14.6f, -20f), (14.6f, -20f), (-11f, -5f), (11.6f, -5f) })
        {
            for (var i = 0; i < 3; i++)
            {
                var (s, c) = MathF.SinCos((i * MathF.PI / 3) + (x * 0.1f));
                w.Line(x - (c * 1.7f), y - (s * 1.7f), x + (c * 1.7f), y + (s * 1.7f), Vg.Col(112, 158, 208), 0.7f);
            }
        }

        w.Star(-7, -9 + (MathF.Sin(t) * 0.3f), 1.2f + (MathF.Sin(t * 2.4f) * 0.5f), Vg.Col(150, 196, 240), t * 0.4f);
    }

    /// <summary>El farolito del tomberi.</summary>
    private static void Lantern(Vg v, float t)
    {
        var glow = 0.75f + (MathF.Sin(t * 7) * 0.12f) + (MathF.Sin(t * 11.3f) * 0.08f);
        v.Circle(0, 7, 11, Vg.WithAlpha(Vg.Col(255, 206, 96), 0.13f * glow));
        v.Circle(0, 7, 7, Vg.WithAlpha(Vg.Col(255, 220, 130), 0.2f * glow));
        v.Arc(0, 2.4f, 2.8f, 2.8f, MathF.PI, MathF.Tau, Ink, 1.2f);
        Craft.Round(v, -3.6f, 3.4f, 3.6f, 11.6f, 1.6f, Vg.Mix(Vg.Col(244, 170, 70), Vg.Col(255, 240, 170), glow), Ink, 1.1f);
        v.Ellipse(0, 7.8f, 1.5f, 2.2f, Vg.Col(255, 252, 226));
        Craft.Round(v, -4.2f, 2, 4.2f, 4.2f, 0.9f, Vg.Col(112, 88, 74), Ink, 0.9f);
        Craft.Round(v, -4.2f, 10.8f, 4.2f, 13, 0.9f, Vg.Col(112, 88, 74), Ink, 0.9f);
    }
}
