using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>La cara del moogle: ojos, cejas, mofletes, marcas, nariz y boca.</summary>
public static partial class MogPainter
{
    private static readonly FaceData DefaultFace = new();

    private static readonly uint[] EyeCols = { 0, Vg.Col(110, 70, 40), Vg.Col(60, 110, 200), Vg.Col(60, 150, 80), Vg.Col(130, 70, 180), Vg.Col(190, 50, 60) };
    private static readonly uint[] NoseCols = { Vg.Col(222, 84, 78), Vg.Col(245, 150, 170), Vg.Col(160, 90, 200), Vg.Col(70, 56, 66), Vg.Col(240, 190, 60), Vg.Col(90, 150, 230) };
    private static readonly uint[] BlushCols = { Vg.Col(244, 160, 165, 150), Vg.Col(240, 110, 110, 150), Vg.Col(250, 170, 110, 150), Vg.Col(210, 150, 230, 150), 0 };

    /// <summary>Muestra del color de ojos, nariz o mofletes para la pantalla de creación.</summary>
    public static uint FaceSwatch(int kind, int index) => kind switch
    {
        0 => index == 0 ? Line : EyeCols[index % EyeCols.Length],
        1 => NoseCols[index % NoseCols.Length],
        _ => BlushCols[index % BlushCols.Length] | 0xFF000000,
    };

    /// <summary>Ojo brillante: borde oscuro, iris que se aclara por abajo, pupila y dos brillos.</summary>
    private static void Eye(Vg vg, float x, float y, float rx, float ry, uint col, bool fine)
    {
        if (Vg.Fine && rx * vg.Scale > 2.4f)
        {
            // Iris que se ilumina por abajo, pupila y dos brillos dentro de un borde de tinta.
            var dark = Vg.Mix(Vg.Darken(col, 0.62f), Vg.Col(44, 20, 38), 0.4f);
            var glow = col == Line ? Vg.Col(214, 134, 90) : Vg.Mix(Vg.Lighten(col, 0.42f), Vg.Col(255, 232, 190), 0.16f);
            var flat = vg;
            flat.Flat = true;
            flat.Ellipse(x, y, rx + 0.35f, ry + 0.35f, dark);
            flat.Soft(x, y + (ry * 0.42f), rx * 0.92f, ry * 0.62f, Vg.Mix(col, glow, col == Line ? 0.55f : 0.35f), 1, 0.35f);
            flat.Soft(x, y + (ry * 0.66f), rx * 0.6f, ry * 0.32f, glow, 0.95f, 0.15f);
            flat.Ellipse(x, y - (ry * 0.02f), rx * 0.46f, ry * 0.48f, Vg.Mix(dark, Vg.Col(18, 8, 20), 0.6f));
            flat.Soft(x, y - (ry * 0.62f), rx * 0.86f, ry * 0.42f, Vg.Col(24, 10, 26), 0.75f, 0.2f);
            flat.Ellipse(x - (rx * 0.33f), y - (ry * 0.36f), rx * 0.34f, ry * 0.28f, White);
            if (fine)
                flat.Soft(x + (rx * 0.38f), y + (ry * 0.42f), rx * 0.27f, ry * 0.2f, Vg.Col(255, 244, 226), 1, 0.45f);
            return;
        }

        vg.Ellipse(x, y, rx, ry, Vg.Darken(col, 0.45f));
        vg.Ellipse(x, y + (ry * 0.12f), rx * 0.82f, ry * 0.82f, col);
        vg.Ellipse(x, y + (ry * 0.5f), rx * 0.62f, ry * 0.4f, Vg.Lighten(col, 0.38f));
        vg.Ellipse(x, y - (ry * 0.02f), rx * 0.5f, ry * 0.52f, Vg.Darken(col, 0.62f));
        vg.Ellipse(x - (rx * 0.34f), y - (ry * 0.42f), rx * 0.37f, ry * 0.29f, White);
        if (fine)
            vg.Circle(x + (rx * 0.36f), y + (ry * 0.36f), rx * 0.17f, Vg.WithAlpha(White, 0.85f));
    }

    private static void DrawFace(Vg vg, MogLook look, Geo g, MogPose pose, uint line, uint fur, uint shade, float time, bool fine)
    {
        var face = look.Face ?? DefaultFace;
        var hy = g.HeadY;
        var lx = pose.LookX * 2.5f;
        var style = face.Eyes;
        var eorzean = style == EyeStyle.Eorzean;
        var eyeCol = face.EyeColor == 0 ? line : EyeCols[face.EyeColor % EyeCols.Length];
        var eyeY = hy + (eorzean ? 0 : 1);

        DrawTuft(vg, face.Tuft, g, fur, shade, line);

        // Hocico claro.
        vg.Soft(lx * 0.5f, hy + 13, 16, 10, Pale(fur), 0.95f, 0.2f);

        // Marca alrededor del ojo: va debajo del ojo.
        if (face.Mark == FaceMark.Patch)
            Fuzz(vg, 12 + lx, eyeY, 7.6f, 7.4f, 11, 1.4f, 0.3f, Vg.Darken(fur, 0.25f));

        foreach (var side in new[] { -1, 1 })
        {
            var ex = (side * (eorzean ? 13 : 11)) + lx;
            switch (pose.Wink == side ? Eyes.Happy : pose.Eyes)
            {
                case Eyes.Open:
                case Eyes.Wide:
                    OpenEye(vg, face, side, ex, eyeY, pose.Eyes == Eyes.Wide ? 1.26f : 1f, eyeCol, line, time, fine);
                    break;
                case Eyes.Happy:
                    vg.Stroke(ex - 5, eyeY + 2.6f, ex, eyeY - 7.8f, ex + 5, eyeY + 2.6f, line, 3, 0.25f);
                    break;
                case Eyes.Sad:
                    Eye(vg, ex, eyeY + 1, 3.5f, 4.4f, eyeCol, fine);
                    vg.Ellipse(ex + (side * 1.4f), eyeY + 5, 1.6f, 1.1f, Vg.Col(150, 210, 255, 210));
                    vg.Line(ex - (side * 5), eyeY - 7.5f, ex + (side * 3), eyeY - 5, line, 1.9f);
                    break;
                case Eyes.Dizzy:
                    vg.Line(ex - 3.6f, eyeY - 3.4f, ex + 3.6f, eyeY + 3.4f, line, 2.3f);
                    vg.Line(ex - 3.6f, eyeY + 3.4f, ex + 3.6f, eyeY - 3.4f, line, 2.3f);
                    break;
                case Eyes.Tight:
                    vg.Line(ex + (side * 4), eyeY - 4.4f, ex - (side * 3.4f), eyeY, line, 2.5f);
                    vg.Line(ex - (side * 3.4f), eyeY, ex + (side * 4), eyeY + 4, line, 2.5f);
                    break;
                case Eyes.Star:
                    Eye(vg, ex, eyeY, 5.4f, 6.8f, eyeCol, false);
                    vg.Star(ex, eyeY - 0.4f, 4.6f + (0.7f * MathF.Sin((time * 7) + side)), Vg.Col(255, 226, 110), time * 0.8f);
                    vg.Circle(ex - 1.8f, eyeY - 2.8f, 1.2f, White);
                    break;
                case Eyes.Heart:
                {
                    var beat = 6 + (0.7f * MathF.Sin(time * 8));
                    vg.Heart(ex, eyeY + 0.6f, beat, Vg.Col(170, 40, 84));
                    vg.Heart(ex, eyeY + 0.3f, beat * 0.8f, Vg.Col(246, 92, 134));
                    vg.Ellipse(ex - 2.2f, eyeY - 1.8f, 1.4f, 1, White);
                    break;
                }

                case Eyes.Half:
                    vg.Ellipse(ex, eyeY + 1.6f, 3.6f, 2.8f, eyeCol);
                    vg.Ellipse(ex, eyeY + 2.8f, 2.2f, 1.2f, Vg.Lighten(eyeCol, 0.35f));
                    vg.Rect(ex - 4.6f, eyeY - 2.4f, ex + 4.6f, eyeY + 0.2f, fur);
                    vg.Line(ex - 4.6f, eyeY + 0.2f, ex + 4.6f, eyeY + 0.2f, line, 2);
                    break;
                default:
                    vg.Arc(ex, eyeY - 1.4f, 4.4f, 3.4f, 0.15f, MathF.PI - 0.15f, line, 2.3f);
                    if (fine)
                        vg.Line(ex + (side * 4), eyeY - 0.4f, ex + (side * 6), eyeY + 0.8f, line, 1.2f);
                    break;
            }

            // Cejas: las de gruñón mandan; si no, las elegidas.
            var by = eyeY - (style is EyeStyle.Big or EyeStyle.Sparkly ? 10.5f : 9);
            if (pose.Brow > 0.15f || pose.Brow < -0.15f)
            {
                // Las cejas del gesto: hacia dentro y abajo, enfado; hacia dentro y arriba, pena.
                var b = pose.Brow;
                vg.Curve(ex - (side * 4.8f), by + 0.6f + (b * 3.2f), ex + (side * 0.4f), by - 1.4f + (b * 0.6f), ex + (side * 5), by + 0.4f - (b * 2.4f), line, b > 0 ? 2.8f : 2.1f);
                continue;
            }

            if (look.Form is Form.Grumpy or Form.TeenGrumpy && pose.Eyes != Eyes.Happy)
            {
                Horn(vg, new Vector2(ex - (side * 5.6f), by + 1.8f), new Vector2(ex - (side * 3), by - 2.8f), new Vector2(ex + (side * 5.4f), by - 1.6f), new Vector2(ex + (side * 1), by + 1.8f), new Vector2(ex - (side * 5), by + 3.6f), line);
                continue;
            }

            switch (face.Brows)
            {
                case BrowStyle.Thin:
                    vg.Arc(ex, by + 2, 4.2f, 2.2f, MathF.PI + 0.3f, MathF.Tau - 0.3f, line, 1.3f);
                    break;
                case BrowStyle.Thick:
                    Horn(vg, new Vector2(ex - (side * 4.6f), by - 1.6f), new Vector2(ex, by - 3), new Vector2(ex + (side * 5.4f), by + 0.6f), new Vector2(ex, by + 1), new Vector2(ex - (side * 4.6f), by + 1.5f), line);
                    break;
                case BrowStyle.Worried:
                    vg.Stroke(ex - (side * 5), by - 1, ex, by - 2.2f, ex + (side * 5.4f), by + 2, line, 2.5f, 0.2f);
                    break;
                case BrowStyle.Bold:
                    vg.Ellipse(ex, by, 3.8f, 1.8f, line);
                    break;
                case BrowStyle.Angry:
                    Horn(vg, new Vector2(ex - (side * 5), by + 1), new Vector2(ex - (side * 2), by - 2), new Vector2(ex + (side * 5.4f), by - 2), new Vector2(ex + (side * 1), by + 1), new Vector2(ex - (side * 4.6f), by + 2.8f), line);
                    break;
                case BrowStyle.Dots:
                    vg.Ellipse(ex + (side * 1.5f), by, 2, 1.5f, line);
                    break;
            }
        }

        // Mofletes.
        var blushBase = BlushCols[face.BlushColor % BlushCols.Length];
        if (blushBase != 0)
        {
            var k = Math.Clamp(pose.Blush, 0, 1.6f) / 1.6f;
            foreach (var side in new[] { -1, 1 })
            {
                vg.Soft(side * 19.2f, hy + 9.4f, 9, 6, Vg.Mix(blushBase | 0xFF000000, Vg.Col(255, 96, 112), 0.35f), 0.35f + (0.5f * k), 0.1f);
                if (!fine)
                    continue;
                for (var i = -1; i <= 1; i++)
                    vg.Stroke((side * 19.2f) + (i * 2.5f) + 0.9f, hy + 7.8f, (side * 19.2f) + (i * 2.5f) + 0.1f, hy + 9.2f, (side * 19.2f) + (i * 2.5f) - 0.9f, hy + 11, Vg.WithAlpha(Vg.Mix(blushBase | 0xFF000000, Vg.Col(206, 50, 84), 0.6f), 0.4f + (k * 0.5f)), 1);
            }
        }

        if (look.Form == Form.Playful)
        {
            vg.Star(-21, hy + 8, 4.6f, line);
            vg.Star(-21, hy + 8, 3.6f, Vg.Col(255, 206, 70));
        }

        DrawMark(vg, face.Mark, hy, Vg.Darken(fur, 0.45f), line, time);

        // Gafas.
        if (look.GearForm == Form.Scholar || look.Accessory == "acc_glasses")
        {
            var frame = Vg.Col(64, 52, 74);
            foreach (var side in new[] { -1, 1 })
            {
                var x = (side * 11) + lx;
                vg.Circle(x, eyeY, 7.2f, Vg.WithAlpha(Vg.Col(214, 238, 255), 0.26f), frame, 2.1f);
                vg.Arc(x, eyeY, 7.2f, 7.2f, MathF.PI * 1.1f, MathF.PI * 1.55f, Vg.Lighten(frame, 0.45f), 0.8f);
                vg.Line(x - 4, eyeY + 2.6f, x + 0.6f, eyeY - 4.8f, Vg.WithAlpha(White, 0.5f), 1.6f);
                vg.Line(x - 1.2f, eyeY + 4.4f, x + 3, eyeY - 2.2f, Vg.WithAlpha(White, 0.35f), 0.9f);
                vg.Line(x + (side * 7), eyeY - 1, (side * g.HeadRx * 0.88f), eyeY - 3, frame, 1.7f);
            }

            vg.Curve(-4 + lx, eyeY - 1, lx, eyeY - 3.4f, 4 + lx, eyeY - 1, frame, 2);
        }

        if (look.Accessory == "acc_monocle")
        {
            var x = 11 + lx;
            vg.Curve(x + 6, eyeY + 4, x + 13, hy + 13, x + 5, hy + 24, Vg.Col(150, 112, 40), 1.6f);
            vg.Curve(x + 6, eyeY + 4, x + 13, hy + 13, x + 5, hy + 24, Vg.Col(246, 212, 110), 0.8f);
            vg.Circle(x, eyeY, 7.2f, Vg.WithAlpha(Vg.Col(214, 238, 255), 0.26f), Vg.Col(140, 100, 36), 3);
            vg.Ellipse(x, eyeY, 7.2f, 7.2f, 0, Vg.Col(246, 206, 96), 1.5f);
            vg.Line(x - 4, eyeY + 2.6f, x + 0.6f, eyeY - 4.8f, Vg.WithAlpha(White, 0.55f), 1.6f);
        }

        // Nariz.
        var noseR = look.Body == BodyType.Eorzean ? 1.25f : 1f;
        var nose = NoseCols[face.NoseColor % NoseCols.Length];
        var nx = lx * 0.6f;
        vg.Soft(nx + 0.4f, hy + 8 + (4 * noseR), 6.8f * noseR, 3 * noseR, Vg.Mix(shade, line, 0.25f), 0.5f);
        vg.Ellipse(nx, hy + 8, 6.3f * noseR, 5 * noseR, nose, line, 1.5f);
        vg.Soft(nx - (1.7f * noseR), hy + 8 - (2.1f * noseR), 2.7f * noseR, 1.6f * noseR, White, 0.95f, 0.4f);
        vg.Soft(nx + (2.7f * noseR), hy + 8 + (2.1f * noseR), 1.4f * noseR, 0.8f * noseR, Vg.Lighten(nose, 0.75f), 0.75f);

        DrawMouth(vg, face, pose, hy + 16.5f, line);

        if (look.Sick)
        {
            // Gotita de sudor y termómetro de color.
            var y = hy - 7 + (MathF.Sin(time * 3) * 1.5f);
            Horn(vg, new Vector2(21.4f, y + 2), new Vector2(21.6f, y - 1), new Vector2(24.4f, y - 6), new Vector2(27, y - 1), new Vector2(27.4f, y + 2), Vg.Col(130, 196, 255), line, 1);
            vg.Ellipse(24.4f, y + 2, 3, 2.8f, Vg.Col(130, 196, 255));
            vg.Circle(23.4f, y + 1.2f, 0.9f, White);
        }
    }

    private static void OpenEye(Vg vg, FaceData face, int side, float x, float y, float big, uint col, uint line, float time, bool fine)
    {
        var style = face.Eyes;
        switch (style)
        {
            case EyeStyle.Eorzean:
                vg.Ellipse(x, y, 2.6f * big, 3.5f * big, Vg.Darken(col, 0.3f));
                vg.Ellipse(x, y + 1.2f, 1.7f * big, 1.7f * big, Vg.Lighten(col, 0.22f));
                vg.Circle(x - 0.8f, y - 1.2f, 0.9f, White);
                vg.Arc(x, y - 2.6f, 4.2f, 2.2f, MathF.PI + 0.35f, MathF.Tau - 0.35f, line, 1.5f);
                break;
            case EyeStyle.Big:
            case EyeStyle.Sparkly:
                Eye(vg, x, y, 5 * big, 6.6f * big, col, fine);
                vg.Arc(x, y - 0.6f, 5.2f * big, 6.8f * big, MathF.PI + 0.4f, MathF.Tau - 0.4f, line, 1.5f);
                if (style == EyeStyle.Sparkly)
                {
                    vg.Star(x + 1.5f, y + 2, 2 + (0.6f * MathF.Sin((time * 4) + side)), White, time);
                    vg.Star(x - 1.6f, y - 2.6f, 2.2f, White, -time * 0.5f);
                }

                break;
            case EyeStyle.Small:
                Eye(vg, x, y + 1, 2.7f * big, 3.3f * big, col, false);
                break;
            case EyeStyle.Sleepy:
                vg.Soft(x, y - 1.4f, 6.4f, 5, Vg.Col(120, 84, 120), 0.24f);
                Eye(vg, x, y + 2.1f, 4.4f * big, 4.1f * big, col, fine);
                vg.Stroke(x - 5.4f, y + 0.1f + (side * 0.3f), x, y - 2.6f, x + 5.6f, y + 0.1f - (side * 0.3f), line, 3, 0.4f);
                vg.Stroke(x - 3.8f, y - 3.6f, x, y - 5.6f, x + 3.8f, y - 3.6f, Vg.WithAlpha(line, 0.5f), 1);
                break;
            case EyeStyle.Dot:
                vg.Circle(x, y + 1, 2.9f * big, col);
                vg.Circle(x - 0.9f, y, 0.9f, White);
                break;
            case EyeStyle.Heart:
            {
                var c = Vg.Mix(col, Vg.Col(230, 80, 120), face.EyeColor == 0 ? 0.8f : 0.3f);
                vg.Heart(x, y + 1, 5.4f * big, Vg.Darken(c, 0.45f));
                vg.Heart(x, y + 0.8f, 4.4f * big, c);
                vg.Ellipse(x - 1.9f, y - 1, 1.2f, 0.9f, White);
                break;
            }

            case EyeStyle.Wink when side > 0:
                vg.Curve(x - 4.6f, y + 2, x, y - 5.6f, x + 4.6f, y + 2, line, 2.5f);
                break;
            case EyeStyle.Anime:
                Eye(vg, x, y, 4.6f * big, 7 * big, col, fine);
                vg.Arc(x, y - 0.6f, 5.2f, 7.2f, MathF.PI + 0.35f, MathF.Tau - 0.35f, line, 2);
                vg.Line(x + (side * 4.4f), y - 3.8f, x + (side * 7), y - 5.6f, line, 1.4f);
                break;
            default:
                Eye(vg, x, y, 3.8f * big, 5.3f * big, col, fine);
                if (style != EyeStyle.Lashes)
                    break;
                vg.Arc(x, y - 0.6f, 4.2f, 5.6f, MathF.PI + 0.3f, MathF.Tau - 0.3f, line, 1.4f);
                vg.Curve(x + (side * 3), y - 4, x + (side * 5), y - 4.6f, x + (side * 6.4f), y - 7, line, 1.4f);
                vg.Curve(x + (side * 3.8f), y - 2, x + (side * 6), y - 2.2f, x + (side * 7.4f), y - 4, line, 1.4f);
                break;
        }
    }

    private static void DrawMark(Vg vg, FaceMark mark, float hy, uint col, uint line, float time)
    {
        switch (mark)
        {
            case FaceMark.Freckles:
                foreach (var side in new[] { -1, 1 })
                {
                    foreach (var (x, y) in new[] { (14.4f, 9f), (23.6f, 6.4f), (16.2f, 13f), (24f, 12f), (20.2f, 14f) })
                        vg.Soft(side * x, hy + y, 1.7f, 1.45f, Vg.Mix(col, Vg.Col(150, 92, 74), 0.4f), 0.95f, 0.45f);
                }

                break;
            case FaceMark.Mole:
                vg.Circle(9, hy + 17, 1.4f, col);
                vg.Circle(8.7f, hy + 16.6f, 0.4f, Vg.Lighten(col, 0.5f));
                break;
            case FaceMark.Stripes:
                foreach (var side in new[] { -1, 1 })
                {
                    Horn(vg, new Vector2(side * 27, hy + 2), new Vector2(side * 21, hy + 3), new Vector2(side * 15.5f, hy + 6), new Vector2(side * 21, hy + 6), new Vector2(side * 27, hy + 5), col);
                    Horn(vg, new Vector2(side * 27, hy + 8), new Vector2(side * 21, hy + 8), new Vector2(side * 15.5f, hy + 9.4f), new Vector2(side * 21, hy + 11), new Vector2(side * 26, hy + 11), col);
                }

                break;
            case FaceMark.Star:
                vg.Star(20, hy + 8, 4.4f, line, MathF.Sin(time) * 0.2f);
                vg.Star(20, hy + 8, 3.4f, Vg.Col(255, 214, 84), MathF.Sin(time) * 0.2f);
                break;
            case FaceMark.Heart:
                vg.Heart(20, hy + 8, 4.4f, line);
                vg.Heart(20, hy + 8, 3.4f, Vg.Col(244, 96, 138));
                vg.Circle(18.6f, hy + 6.8f, 0.8f, Vg.Col(255, 220, 232));
                break;
            case FaceMark.Bandage:
                Plaster(vg, 19, hy + 6, 0.12f, line);
                break;
            case FaceMark.Sparkles:
                vg.Star(-21, hy + 6, 3 + (0.7f * MathF.Sin(time * 3)), Vg.Col(255, 226, 110), time);
                vg.Star(21, hy + 2, 2.4f + (0.7f * MathF.Sin((time * 3) + 1)), Vg.Col(255, 226, 110), -time);
                vg.Star(18, hy + 12, 1.9f, Vg.Col(255, 240, 170), time);
                break;
            case FaceMark.Whiskers:
                foreach (var side in new[] { -1, 1 })
                {
                    vg.Curve(side * 9, hy + 9, side * 16, hy + 6.4f, side * 25, hy + 6, col, 1.1f);
                    vg.Curve(side * 9, hy + 11, side * 17, hy + 10.4f, side * 26, hy + 11.4f, col, 1.1f);
                    vg.Curve(side * 9, hy + 13, side * 16, hy + 14.4f, side * 24, hy + 17, col, 1.1f);
                }

                break;
        }
    }

    /// <summary>Tirita con sus puntitos.</summary>
    private static void Plaster(Vg vg, float x, float y, float rot, uint line)
    {
        // El giro se hace a mano: el dibujo ya puede venir girado con el moogle.
        var (sin, cos) = MathF.SinCos(rot);
        Vector2 At(float px, float py) => new(x + (px * cos) - (py * sin), y + (px * sin) + (py * cos));
        vg.Poly(new[] { At(-7, -3.2f), At(7, -3.2f), At(8.4f, -1.6f), At(8.4f, 1.6f), At(7, 3.2f), At(-7, 3.2f), At(-8.4f, 1.6f), At(-8.4f, -1.6f) }, Vg.Col(244, 208, 164), line, 1.1f);
        vg.Poly(new[] { At(-3, -2.8f), At(3, -2.8f), At(3, 2.8f), At(-3, 2.8f) }, Vg.Col(255, 236, 208));
        foreach (var px in new[] { -5.6f, 5.6f, -1.2f, 1.2f })
        {
            var (a, b) = (At(px, -1.1f), At(px, 1.1f));
            vg.Circle(a.X, a.Y, 0.5f, Vg.Col(204, 154, 112));
            vg.Circle(b.X, b.Y, 0.5f, Vg.Col(204, 154, 112));
        }
    }

    private static void DrawMouth(Vg vg, FaceData face, MogPose pose, float my, uint line)
    {
        var tongue = Vg.Col(242, 124, 128);
        var inside = Vg.Col(120, 44, 56);
        void Omega()
        {
            if (Vg.Fine)
            {
                vg.Soft(0, my + 3.4f, 4, 1.6f, Vg.Col(120, 90, 120), 0.2f);
                foreach (var s in new[] { -1, 1 })
                    vg.Stroke(0, my - 1.4f, s * 2.6f, my + 4.4f, s * 6.2f, my - 1.8f, line, 2, 0.3f);
                return;
            }

            vg.Arc(-2.9f, my - 1.4f, 2.9f, 2.9f, 0, MathF.PI, line, 1.7f);
            vg.Arc(2.9f, my - 1.4f, 2.9f, 2.9f, 0, MathF.PI, line, 1.7f);
        }

        void Hole(float w, float h, float y)
        {
            Horn(vg, new Vector2(-w, y), new Vector2(-w * 0.9f, y + h), new Vector2(0, y + h), new Vector2(w * 0.9f, y + h), new Vector2(w, y), inside, line, 1.5f);
            vg.Ellipse(0, y + (h * 0.7f), w * 0.58f, h * 0.24f, tongue);
            vg.Stroke(0, y + (h * 0.56f), 0, y + (h * 0.7f), 0, y + (h * 0.84f), Vg.Darken(tongue, 0.25f), 0.7f);
        }

        switch (pose.Mouth)
        {
            case Mouth.Smile:
                switch (face.Mouth)
                {
                    case MouthStyle.Cat:
                        Omega();
                        vg.Curve(-5.8f, my - 1.4f, -7, my - 2.4f, -7.4f, my - 4, line, 1.5f);
                        vg.Curve(5.8f, my - 1.4f, 7, my - 2.4f, 7.4f, my - 4, line, 1.5f);
                        break;
                    case MouthStyle.Grin:
                        Hole(6.4f, 7, my - 2.6f);
                        vg.Poly(new Vector2[] { new(-5.2f, my - 2), new(5.2f, my - 2), new(4.6f, my - 0.2f), new(-4.6f, my - 0.2f) }, White);
                        break;
                    case MouthStyle.Small:
                        vg.Arc(0, my - 1, 2, 1.7f, 0.1f, MathF.PI - 0.1f, line, 1.7f);
                        break;
                    case MouthStyle.Ooh:
                        vg.Ellipse(0, my, 2.7f, 3.3f, inside, line, 1.4f);
                        vg.Ellipse(0, my + 1.6f, 1.5f, 1.1f, tongue);
                        break;
                    case MouthStyle.Smirk:
                        vg.Curve(-4.6f, my, 1.6f, my + 3, 6, my - 3, line, 1.8f);
                        vg.Curve(5, my - 3.8f, 6.6f, my - 3.4f, 7, my - 2, line, 1.2f);
                        break;
                    case MouthStyle.Teeth:
                        vg.Arc(0, my - 1.6f, 5.6f, 4.2f, 0.05f, MathF.PI - 0.05f, line, 1.7f);
                        vg.Rect(-3.2f, my + 0.6f, 0, my + 4, White, line, 0.9f);
                        vg.Rect(0, my + 0.6f, 3.2f, my + 4, White, line, 0.9f);
                        break;
                    default:
                        if (face.Mouth == MouthStyle.Tongue)
                        {
                            vg.Ellipse(2.6f, my + 2.6f, 2.3f, 2.8f, tongue, line, 1);
                            vg.Line(2.6f, my + 1.6f, 2.6f, my + 3.6f, Vg.Darken(tongue, 0.25f), 0.8f);
                        }

                        Omega();
                        if (face.Mouth == MouthStyle.Fang)
                            vg.Tri(2.6f, my + 1.3f, 5, my + 0.6f, 4, my + 4.8f, White, line, 0.9f);
                        break;
                }

                break;
            case Mouth.Chew:
                vg.Ellipse(0, my, 3.6f, 1 + (pose.Chew * 3.4f), inside, line, 1.3f);
                if (pose.Chew > 0.4f)
                    vg.Ellipse(0, my + (pose.Chew * 1.8f), 2, pose.Chew * 1.2f, tongue);
                break;
            case Mouth.Shout:
                Hole(6.8f, 11.4f, my - 3.6f);
                vg.Poly(new Vector2[] { new(-5.4f, my - 3), new(5.4f, my - 3), new(4.8f, my - 1.2f), new(-4.8f, my - 1.2f) }, White);
                break;
            case Mouth.Grin:
                Hole(6.8f, 6.4f, my - 2.4f);
                vg.Poly(new Vector2[] { new(-5.6f, my - 1.8f), new(5.6f, my - 1.8f), new(4.4f, my + 1.6f), new(0, my + 2.4f), new(-4.4f, my + 1.6f) }, White);
                foreach (var x in new[] { -2.4f, 0, 2.4f })
                    vg.Line(x, my - 1.6f, x, my + 1.8f, Vg.WithAlpha(line, 0.4f), 0.8f);
                break;
            case Mouth.Kiss:
                vg.Heart(0, my + 0.4f, 3.4f, line);
                vg.Heart(0, my + 0.2f, 2.5f, Vg.Col(238, 96, 120));
                break;
            case Mouth.Ooh:
                vg.Ellipse(0, my + 0.6f, 2.6f, 3, inside, line, 1.4f);
                break;
            case Mouth.Wavy:
                vg.Curve(-5, my + 0.6f, -3.6f, my - 1.8f, -1.8f, my + 0.4f, line, 1.8f);
                vg.Curve(-1.8f, my + 0.4f, 0, my + 2.6f, 1.8f, my + 0.4f, line, 1.8f);
                vg.Curve(1.8f, my + 0.4f, 3.6f, my - 1.8f, 5, my + 0.6f, line, 1.8f);
                break;
            case Mouth.Smirk:
                vg.Curve(-4.6f, my + 0.4f, 1.6f, my + 3.2f, 6, my - 3, line, 1.9f);
                vg.Curve(5, my - 3.8f, 6.6f, my - 3.4f, 7, my - 2, line, 1.2f);
                break;
            case Mouth.Tongue:
                vg.Ellipse(1.6f, my + 3, 2.9f, 3.8f, tongue, line, 1.2f);
                vg.Line(1.6f, my + 1.8f, 1.6f, my + 4.4f, Vg.Darken(tongue, 0.25f), 0.9f);
                Omega();
                break;
            case Mouth.Open:
                Hole(5.6f, 8.8f, my - 2.4f);
                if (face.Mouth == MouthStyle.Fang)
                    vg.Tri(2.2f, my - 2, 4.8f, my - 2, 3.7f, my + 1.7f, White, line, 0.7f);
                break;
            case Mouth.Frown:
                vg.Arc(0, my + 3, 4.4f, 3.4f, MathF.PI + 0.3f, MathF.Tau - 0.3f, line, 1.8f);
                break;
            case Mouth.Flat:
                vg.Curve(-3.6f, my, 0, my + 0.6f, 3.6f, my, line, 1.8f);
                break;
        }
    }
}
