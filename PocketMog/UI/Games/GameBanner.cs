using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>El dibujo de cada minijuego en su tarjeta: una escena pequeña y animada con tu moogle. Alto = 100 unidades; el ancho cambia.</summary>
internal static class GameBanner
{
    public static void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, MinigameKind kind, MogLook look, bool lit, float t)
    {
        dl.PushClipRect(min, min + size, true);
        var v = new Vg(dl, min, size.Y / 100f);
        var w = size.X / size.Y * 100;
        look = look with { Busy = true };
        switch (kind)
        {
            case MinigameKind.Catch: Catch(v, w, look, lit, t); break;
            case MinigameKind.Cups: Cups(v, w, look, lit, t); break;
            case MinigameKind.Simon: Simon(v, w, look, lit, t); break;
            case MinigameKind.Flight: Flight(v, w, look, lit, t); break;
            case MinigameKind.Cake: Cake(v, w, look, lit, t); break;
            case MinigameKind.Memory: Memory(v, w, look, lit, t); break;
            case MinigameKind.Whack: Whack(v, w, look, lit, t); break;
            case MinigameKind.Herd: HerdGame.Banner(v, w, look, lit, t); break;
            case MinigameKind.Truffle: TruffleGame.Banner(v, w, look, lit, t); break;
            case MinigameKind.Race: RaceGame.Banner(v, w, look, lit, t); break;
            case MinigameKind.Surf: SurfGame.Banner(v, w, look, lit, t); break;
            case MinigameKind.Kites: KitesGame.Banner(v, w, look, lit, t); break;
            case MinigameKind.Climb: ClimbGame.Banner(v, w, look, lit, t); break;
            case MinigameKind.Stars: StarsGame.Banner(v, w, look, lit, t); break;
            case MinigameKind.Tennis: Tennis(v, w, look, lit, t); break;
            case MinigameKind.Hangman: Hangman(v, w, look, lit, t); break;
            case MinigameKind.Cards: Triad(v, w, look, lit, t); break;
            case MinigameKind.Snow: Snowfight(v, w, look, lit, t); break;
            case MinigameKind.Fleet: Airships(v, w, look, lit, t); break;
        }

        dl.PopClipRect();
        UiKit.PictureFrame(dl, min, min + size);
    }

    private static MogPose Pose(bool lit, float t, float seed = 0) => lit ? GameArt.Cheer(t, seed) : GameArt.Idle(t, seed);

    private static void Catch(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 80, Vg.Col(250, 196, 140), Vg.Col(255, 236, 190));
        for (var i = 0; i < 3; i++)
            ScenePainter.DistantTree(v, w * (0.24f + (i * 0.32f)), 82, 26, 19, Vg.Col(236, 172, 104), i);
        GameArt.Ground(v, w, x => 80 + (MathF.Sin(x * 0.05f) * 1.6f), 112, Vg.Col(196, 176, 92), Vg.Col(130, 112, 60), 1.4f);

        // Nogal a un lado.
        var bark = Vg.Col(146, 98, 70);
        v.Fan(new Vector2(18, 60), new Vector2[] { new(10, 20), new(26, 20), new(25, 72), new(34, 88), new(2, 88), new(11, 72) }, bark, Vg.Darken(bark, 0.5f), 1.6f);
        foreach (var (x, y, r) in new[] { (0f, 18f, 21f), (24f, 6f, 24f), (46f, 16f, 18f) })
            ScenePainter.Foliage(v, x, y, r * 1.16f, Vg.Col(232, 146, 62), (int)x, t);
        for (var i = 0; i < 4; i++)
        {
            var y = ((t * (lit ? 44 : 26)) + (i * 34)) % 118 - 10;
            var x = (w * (0.34f + (i * 0.17f))) + (MathF.Sin(i * 5) * 8);
            var m = v.At(new Vector2(x, y), t + i, 0.5f);
            if (i == 1)
                GardenPainter.FatStar(m, 0, 0, 20 + MathF.Sin(t * 6), Vg.Col(255, 240, 150, 150));
            ItemPainter.Food(m, "kupo_nut", t);
        }

        var at = (w * 0.6f) + (MathF.Sin(t * 1.3f) * w * 0.14f);
        var p = MogPose.Neutral;
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-20, -23);
        p.HandR = new Vector2(20, -23);
        p.LookY = -0.7f;
        p.Mouth = Mouth.Open;
        p.Bob = -MathF.Abs(MathF.Sin(t * 8)) * 3;
        var b = GameArt.Mog(v, at, 92, 0.66f, look, p, t).At(new Vector2(0, -21 + p.Bob));

        // Cesta en las manos.
        b.Ellipse(0, -7, 23, 6, Vg.Col(96, 58, 40), MogPainter.Line, 1.6f);
        ItemPainter.Food(b.At(new Vector2(-8, -9), 0.3f, 0.5f), "kupo_nut", t);
        ItemPainter.Food(b.At(new Vector2(8, -9), -0.4f, 0.5f), "kupo_nut", t);
        b.Fan(new Vector2(0, 2), new Vector2[] { new(-23, -7), new(-12, -2.4f), new(0, -1), new(12, -2.4f), new(23, -7), new(17, 12), new(0, 15), new(-17, 12) }, Vg.Col(206, 148, 88), MogPainter.Line, 1.7f);
        for (var i = 0; i < 2; i++)
            b.Curve(-20 + (i * 1.6f), 2 + (i * 5), 0, 7 + (i * 5.4f), 20 - (i * 1.6f), 2 + (i * 5), Vg.Col(150, 98, 58), 1.3f);
        for (var i = -2; i <= 2; i++)
            b.Line(i * 8, -2, i * 6.6f, 12, Vg.Col(150, 98, 58), 1.1f);
    }

    private static void Cups(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 100, Vg.Col(94, 54, 110), Vg.Col(170, 84, 126));
        for (var i = 0; i < 9; i++)
        {
            var x = i * w / 8;
            v.Tri(w / 2, -30, x, 74, x + (w / 16), 74, Vg.Col(255, 214, 160, 34));
        }

        GameArt.Garland(v, new Vector2(0, 5), new Vector2(w, 5), 12, t, true, 15);
        GameArt.Mog(v, w / 2, 84, 0.62f, look, Pose(lit, t), t, shadow: false);
        Craft.Wood(v, -4, 70, w + 4, 104, Vg.Col(178, 112, 74), 2, false, 1.6f);
        v.Rect(0, 70, w, 76, Vg.Col(206, 66, 88));
        v.Line(0, 76, w, 76, Craft.Gold, 1.6f);
        var step = Math.Min(62, w * 0.27f);
        var turn = t * (lit ? 3.4f : 1.7f);
        for (var i = 0; i < 3; i++)
        {
            // Dos vasos se cruzan mientras el tercero espera.
            var x = (i - 1f) * step;
            var y = 0f;
            if (i != 2)
            {
                x = (-step / 2) + (MathF.Cos(turn + (i * MathF.PI)) * step / 2);
                y = MathF.Sin(turn + (i * MathF.PI)) * 5;
            }

            GameProps.Cup(v.At(new Vector2((w / 2) + x, 82 + y), 0, 0.62f), false, t + i);
        }

        MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 84, 96), new Vector2((w / 2) + (step * 1.5f), 86), 7, MogPainter.Line, t);
    }

    private static void Simon(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 100, Vg.Col(44, 46, 98), Vg.Col(112, 82, 150));
        for (var i = 0; i < 12; i++)
            v.Star((i * 37f) % w, 6 + (i * 23 % 46), 1.6f + MathF.Sin((t * 2) + i), Vg.Col(255, 244, 200, 190), t);
        foreach (var s in stackalloc[] { -1, 1 })
            GameArt.Beam(v, new Vector2((w / 2) + (s * w * 0.4f), -6), new Vector2((w / 2) + (MathF.Sin(t + s) * 22), 90), 30, Vg.Col(255, 236, 170), 0.07f);
        v.Ellipse(w / 2, 104, w * 0.56f, 24, Vg.Col(150, 96, 90), Vg.Col(80, 48, 66), 1.8f);
        v.Ellipse(w / 2, 103, w * 0.5f, 19, Vg.Col(196, 136, 106));
        var p = GameArt.Idle(t);
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        var beat = MathF.Sin(t * 5);
        p.HandR = new Vector2(27, -62 + (beat * 12));
        p.HandL = new Vector2(-25, -50 - (beat * 9));
        p.Eyes = Eyes.Happy;
        p.Mouth = lit ? Mouth.Open : Mouth.Smile;
        p.Tilt = beat * 0.04f;
        var m = GameArt.Mog(v, w / 2, 94, 0.68f, look, p, t);
        var hands = MogPainter.HandsAt(look, p);
        var baton = m.At(hands.Right, 0.6f + (beat * 0.3f));
        baton.Line(0, 3, 0, -25, MogPainter.Line, 4);
        baton.Line(0, 2, 0, -25, Vg.Col(255, 248, 230), 2);
        TacklePainter.Fist(m, look, hands.Right, hands.R, t);

        // Cuatro pompones que se encienden por turnos.
        uint[] cols = { Vg.Col(236, 84, 96), Vg.Col(92, 160, 236), Vg.Col(250, 204, 84), Vg.Col(112, 200, 116) };
        var on = (int)(t * 2.5f) % 4;
        for (var i = 0; i < 4; i++)
        {
            var x = (w / 2) + ((i < 2 ? -1 : 1) * w * (i % 3 == 0 ? 0.39f : 0.24f));
            var y = i % 3 == 0 ? 62f : 76f;
            var up = i == on ? MathF.Abs(MathF.Sin(t * 2.5f * MathF.PI)) : 0;
            v.Circle(x, y - (up * 5), 16 + (up * 8), Vg.WithAlpha(cols[i], 0.3f * up));
            v.Rect(x - 1.6f, y, x + 1.6f, y + 24, Vg.Col(120, 80, 84), MogPainter.Line, 1);
            MogPainter.DrawPom(v, PomShape.Round, Vg.Lighten(cols[i], up * 0.4f), new Vector2(x, y - (up * 5)), 11 + (up * 2), MogPainter.Line, t);
            if (up > 0.4f)
                Note(v, x + 12, y - 20 - (up * 6), cols[i]);
        }
    }

    private static void Note(Vg v, float x, float y, uint col)
    {
        v.Line(x + 3, y, x + 3, y - 11, Vg.Col(255, 250, 236), 1.8f);
        v.Curve(x + 3, y - 11, x + 8, y - 9, x + 7, y - 4, Vg.Col(255, 250, 236), 1.8f);
        v.At(new Vector2(x, y), -0.3f).Ellipse(0, 0, 3.8f, 2.8f, Vg.Lighten(col, 0.4f), Vg.Col(255, 250, 236), 1);
    }

    private static void Flight(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 100, Vg.Col(98, 176, 240), Vg.Col(222, 242, 252));
        ScenePainter.SunDisc(v, w * 0.86f, 20, 12, Vg.Col(255, 226, 130), 1, t);
        for (var i = 0; i < 4; i++)
        {
            var x = w + 50 - (((t * (lit ? 34 : 18)) + (i * (w + 100) / 4)) % (w + 100));
            GameArt.Cloud(v, x, i % 2 == 0 ? 12 : 88, 0.95f, Vg.Col(255, 255, 255), Vg.Col(200, 224, 246), Vg.Col(120, 156, 200));
        }

        for (var i = 0; i < 3; i++)
        {
            var x = w + 20 - (((t * 26) + (i * w / 3)) % (w + 40));
            GardenPainter.FatStar(v, x, 50 + (MathF.Sin((t * 2) + i) * 9), 6, Vg.Col(255, 220, 90));
        }

        var p = MogPose.Neutral;
        p.Wing = MathF.Sin(t * 16) * 0.8f;
        p.Tilt = 0.12f + (MathF.Sin(t * 2) * 0.08f);
        p.LookX = 0.8f;
        p.Eyes = lit ? Eyes.Happy : Eyes.Open;
        p.Mouth = Mouth.Open;
        p.FootL = new Vector2(-5, 3);
        p.FootR = new Vector2(-5, 3);
        GameArt.Mog(v, w * 0.38f, 82 + (MathF.Sin(t * 2.4f) * 7), 0.62f, look, p, t, shadow: false);
        for (var i = 0; i < 3; i++)
            v.Line((w * 0.38f) - 46 - (i * 5), 40 + (i * 14), (w * 0.38f) - 30 - (i * 5), 40 + (i * 14), Vg.Col(255, 255, 255, 190), 1.8f);
    }

    private static void Cake(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 86, Vg.Col(255, 208, 214), Vg.Col(255, 240, 222));
        for (var i = 0; i < (w / 22) + 1; i++)
            v.Rect(i * 22, 0, (i * 22) + 9, 84, Vg.Col(255, 250, 246, 120));
        GameArt.Garland(v, new Vector2(0, 4), new Vector2(w, 4), 11, t, false, 15);
        v.Rect(0, 84, w, 104, Vg.Col(176, 214, 206), Vg.Col(96, 140, 140), 1.5f);
        var x = w * 0.62f;
        v.Ellipse(x, 88, 42, 7, Vg.Col(255, 255, 255), Vg.Col(150, 130, 150), 1.6f);
        uint[] cols = { Vg.Col(232, 176, 116), Vg.Col(250, 166, 180), Vg.Col(150, 94, 72), Vg.Col(196, 226, 160) };
        for (var i = 0; i < 4; i++)
        {
            var y = 86 - (i * 14f);
            var half = 33 - (i * 3.4f);
            var sway = MathF.Sin(t * 1.5f) * i * 0.8f;
            Layer(v, x + sway, y, half, cols[i], i);
        }

        // La capa que está a punto de caer.
        var swing = MathF.Sin(t * (lit ? 2.8f : 1.7f)) * 24;
        v.Line(x + swing, -4, x + swing, 9, Vg.Col(150, 112, 120), 1.8f);
        Layer(v, x + swing, 23, 21, Vg.Col(255, 226, 150), 9);
        GameArt.Mog(v, w * 0.22f, 93, 0.64f, look with { Hat = "hat_chef" }, Pose(lit, t), t);
    }

    private static void Layer(Vg v, float x, float y, float half, uint col, int seed)
    {
        var line = Vg.Darken(col, 0.55f);
        Craft.Round(v, x - half, y - 14, x + half, y, 4, Vg.Darken(col, 0.12f), line, 1.6f);
        Craft.Round(v, x - half + 1.4f, y - 12.4f, x + half - 1.4f, y - 4, 3, col);
        v.Line(x - half + 2, y - 5, x + half - 2, y - 5, Vg.Col(255, 250, 240), 2);
        var cream = Vg.Col(255, 252, 244);
        for (var i = -half + 4; i < half - 1; i += 7.4f)
            v.Circle(x + i, y - 13, 3.6f, cream);
        v.Line(x - half + 1, y - 14, x + half - 1, y - 14, cream, 3);
        for (var i = -half + 8; i < half - 5; i += 13)
            v.Circle(x + i, y - 9, 1.5f, Vg.Hsv((seed * 0.23f) + (i * 0.05f) + 1, 0.55f, 0.95f));
    }

    private static void Memory(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 100, Vg.Col(250, 218, 212), Vg.Col(255, 238, 222));
        for (var i = 0; i < 24; i++)
            MogPainter.Blossom(v, (i * 29f) % w, 8 + (i / Math.Max(1, (int)(w / 29)) * 18), 2.2f, Vg.Col(244, 160, 176, 170), Vg.Col(255, 230, 150), Vg.Col(214, 128, 146, 140));
        GameArt.Mog(v, w * 0.17f, 92, 0.6f, look, Pose(lit, t), t, shadow: false);
        GameArt.Mog(v, w * 0.83f, 92, 0.6f, GameArt.Friend(12, "fur_cream", "pom_pink", "hat_chef", "outfit_chef"), Pose(lit, t, 2), t, shadow: false);
        Craft.Round(v, -8, 78, w + 8, 112, 6, Vg.Col(206, 234, 222), Vg.Col(110, 160, 150), 1.6f);
        for (var x = 4f; x < w; x += 11)
            v.Circle(x, 78, 4, Vg.Col(255, 253, 246), Vg.Col(150, 190, 180), 0.9f);
        string[] foods = { "cake", "kupo_nut", "apple" };
        for (var i = 0; i < 3; i++)
        {
            var turn = MathF.Cos(Math.Clamp((((t * 0.6f) + (i * 0.45f)) % 3f) - 1, 0, 1) * MathF.PI);
            var hold = ((t * 0.6f) + (i * 0.45f)) % 6f >= 3;
            var front = hold ? turn > 0 : turn <= 0;
            var m = v.At(new Vector2((w / 2) + ((i - 1) * 35), 52 + (MathF.Abs(i - 1) * 4)), (i - 1) * 0.12f);
            m.Stretch *= new Vector2(Math.Max(0.06f, MathF.Abs(turn)), 1);
            if (!front)
            {
                MemoryGame.Back(m, new Vector2(33, 46));
                continue;
            }

            Craft.Round(m, -16.5f, -23, 16.5f, 23, 4.4f, Vg.Col(255, 253, 246), MogPainter.Line, 1.7f);
            Craft.Round(m, -14, -20.5f, 14, 20.5f, 3, Vg.Col(255, 246, 236), Vg.Col(236, 196, 170), 1.2f);
            ItemPainter.Food(m.At(Vector2.Zero, 0, 0.74f), foods[i], t);
        }
    }

    private static void Whack(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 60, Vg.Col(166, 222, 226), Vg.Col(232, 246, 206));
        for (var i = 0; i < (w / 24) + 1; i++)
            ScenePainter.DistantTree(v, i * 24, 58, 20 + (i * 7 % 8), 17, i % 2 == 0 ? Vg.Col(126, 190, 144) : Vg.Col(104, 172, 126), i);
        GameArt.Grad(v, 0, 44, w, 100, Vg.Col(164, 214, 118), Vg.Col(104, 170, 92));
        for (var i = 0; i < 3; i++)
        {
            var x = w * (0.2f + (i * 0.3f));
            var out1 = Math.Clamp(MathF.Sin((t * (lit ? 2.6f : 1.5f)) + (i * 2.1f)) + 0.5f, 0, 1);
            var y = i == 1 ? 84f : 76f;
            var b = v.At(new Vector2(x, y), 0, 0.72f);
            WhackGame.Bush(b, i, t, 0, true);
            v.Dl.PushClipRect(v.P(x - 50, 0), v.P(x + 50, y - 3), true);
            var rise = b.At(new Vector2(0, 74 - (60 * out1)));
            if (i == 2)
                WhackGame.Bomb(rise.At(new Vector2(0, -34)), t);
            else
                GameArt.Mog(rise, 0, 0, 1, i == 1 ? look : GameArt.Friend(7, "fur_gold", "pom_gold"), Pose(false, t, i), t, shadow: false);
            v.Dl.PopClipRect();
            WhackGame.Bush(b, i, t, 0, false);
        }
    }

    private static void Tennis(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 60, Vg.Col(108, 186, 238), Vg.Col(206, 236, 248));
        GameArt.Cloud(v, w * 0.3f, 18, 0.5f, Vg.Col(255, 255, 255), Vg.Col(212, 230, 244), 0);
        GameArt.Cloud(v, w * 0.76f, 13, 0.42f, Vg.Col(255, 255, 255), Vg.Col(212, 230, 244), 0);
        for (var i = 0; i < (w / 22) + 1; i++)
            ScenePainter.Foliage(v, i * 22, 46, 14 + (i * 5 % 5), i % 2 == 0 ? Vg.Col(92, 160, 98) : Vg.Col(112, 176, 104), i, t);
        v.Rect(0, 48, w, 64, Vg.Col(62, 122, 104), Vg.Col(34, 70, 66), 1.4f);
        GameArt.Grad(v, 0, 64, w, 100, Vg.Col(226, 138, 92), Vg.Col(192, 98, 66));
        v.Line(0, 94, w, 94, Vg.Col(255, 250, 240), 2.4f);
        v.Line(0, 69, w, 69, Vg.Col(255, 250, 240), 1.6f);
        var k = (t * (lit ? 0.9f : 0.6f)) % 2;
        var go = k < 1 ? k : 2 - k;
        var ball = new Vector2(w * (0.27f + (0.46f * go)), 52 - (MathF.Sin(go * MathF.PI) * 32));
        Side(v, w * 0.17f, look, false, k is < 0.16f or > 1.84f, t);
        Side(v, w * 0.83f, GameArt.Friend(31, "fur_sky", "pom_blue"), true, k is > 0.84f and < 1.16f, t);
        v.Rect((w / 2) - 2.4f, 60, (w / 2) + 2.4f, 97, Vg.Col(240, 232, 220), MogPainter.Line, 1.4f);
        v.Circle(w / 2, 58, 3.4f, Vg.Col(232, 84, 96), MogPainter.Line, 1.2f);
        GameProps.TennisBall(v.At(ball), t * 6);
    }

    private static void Side(Vg v, float x, MogLook look, bool right, bool hit, float t)
    {
        var p = GameArt.Idle(t, right ? 2 : 0);
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-25, -34);
        p.HandR = hit ? new Vector2(33, -50) : new Vector2(27, -38);
        p.LookX = 0.8f;
        p.Mouth = hit ? Mouth.Shout : Mouth.Smile;
        var m = GameArt.Mog(v, x, 96, 0.6f, look, p, t, flip: right);
        var hands = MogPainter.HandsAt(look, p);
        TennisGame.Racket(m.At(hands.Right, hit ? 1.1f : 0.4f, 1.15f), right ? Vg.Col(94, 150, 232) : Vg.Col(232, 88, 92));
        TacklePainter.Fist(m, look, hands.Right, hands.R, t);
    }

    private static void Triad(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 60, Vg.Col(92, 52, 84), Vg.Col(160, 92, 100));
        for (var i = 0; i < (w / 13) + 1; i++)
            v.Star(i * 13, 8 + (i % 3 * 13), 1.8f, Vg.Col(255, 214, 150, 70));
        GameArt.Garland(v, new Vector2(0, 3), new Vector2(w, 3), 9, t, true, 15);
        GameArt.Mog(v, w * 0.15f, 92, 0.62f, look, Pose(lit, t), t, shadow: false);
        GameArt.Mog(v, w * 0.85f, 92, 0.62f, GameArt.Friend(43, "fur_lavender", "pom_green"), Pose(lit, t, 2), t, shadow: false);
        v.Rect(-2, 76, w + 2, 104, Vg.Col(52, 112, 92), MogPainter.Line, 1.6f);
        v.Line(0, 79, w, 79, Craft.Gold, 1.4f);

        // Tres cartas; la del centro se da la vuelta de un bando a otro.
        string[] who = { "wolf", "drake", "jelly" };
        for (var i = 0; i < 3; i++)
        {
            var card = CardDeck.All.First(c => c.Id == who[i]);
            var m = v.At(new Vector2((w / 2) + ((i - 1) * 45), 53 + (i == 1 ? -3 : 1)), (i - 1) * 0.1f, 0.72f);
            var side = i == 0 ? 0 : 1;
            if (i == 1)
            {
                var a = (t * (lit ? 1.1f : 0.55f)) % 2;
                var turn = Math.Clamp((a % 1) * 4, 0, 1);
                m.Stretch *= new Vector2(Math.Max(0.06f, MathF.Abs(MathF.Cos(turn * MathF.PI))), 1);
                side = (a < 1) == (turn < 0.5f) ? 1 : 0;
            }

            CardsGame.Card(m, card, side, 0, t + i);
        }
    }

    private static void Snowfight(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 90, Vg.Col(74, 76, 146), Vg.Col(246, 184, 180));
        for (var i = 0; i < 12; i++)
            v.Star((i * 41f) % w, 5 + (i * 17 % 34), 1.4f + (0.8f * MathF.Sin((t * 2) + i)), Vg.Col(255, 250, 224, 210));
        for (var i = 0; i < 5; i++)
        {
            var x = w * (0.04f + (i * 0.23f));
            v.Tri(x - 34, 84, x + 34, 84, x, 34 + (i * 7 % 13), Vg.Col(138, 134, 192), Vg.Col(112, 110, 170), 1.1f);
            v.Tri(x - 10, 49 + (i * 7 % 13), x + 10, 49 + (i * 7 % 13), x, 34 + (i * 7 % 13), Vg.Col(248, 250, 255));
        }

        for (var i = 0; i < 6; i++)
            SnowGame.Fir(v, w * (0.32f + (i * 0.075f)), 82 + (i % 2 * 3), 22 + (i * 5 % 9), t);
        GameArt.Ground(v, w, x => 84 - (9 * MathF.Exp(-MathF.Pow((x - (w / 2)) / 34, 2))) + (MathF.Sin(x * 0.07f) * 1.2f), 112, Vg.Col(246, 251, 255), Vg.Col(116, 140, 194), 1.6f);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            for (var k = 0; k < 3; k++)
                SnowGame.Brick(v, (w / 2) + (s * w * 0.2f), 80 - (k * 8), 10, 8);
        }

        // La bola va y viene.
        var a = (t * (lit ? 0.8f : 0.5f)) % 2;
        var go = a < 1 ? a : 2 - a;
        var from = w * 0.19f;
        var to = w * 0.81f;
        SnowGame.Missile(v.At(new Vector2(from + ((to - from) * go), 40 - (MathF.Sin(go * MathF.PI) * 30))), SnowAmmo.Ball, 0, t);
        foreach (var right in stackalloc[] { false, true })
        {
            var throws = right ? a is > 1 and < 1.3f : a < 0.3f;
            var p = GameArt.Idle(t, right ? 2 : 0);
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-25, -34);
            p.HandR = throws ? new Vector2(32, -52) : new Vector2(18, -74);
            p.LookX = 0.8f;
            p.Mouth = throws ? Mouth.Shout : Mouth.Smile;
            GameArt.Mog(v, w * (right ? 0.87f : 0.13f), 93, 0.62f, right ? GameArt.Friend(12, "fur_peach", "pom_blue") : look, p, t, flip: right);
        }

        for (var i = 0; i < 16; i++)
            v.Circle((i * 37.7f) + (MathF.Sin(t + i) * 5), ((t * 14) + (i * 23)) % 108 - 4, 1.2f, Vg.Col(255, 255, 255, 210));
    }

    private static void Airships(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 100, Vg.Col(100, 116, 204), Vg.Col(255, 196, 176));
        ScenePainter.SunDisc(v, w * 0.5f, 72, 16, Vg.Col(255, 218, 150), 1, t);
        for (var k = 0; k < 2; k++)
        {
            for (var i = 0; i < (w / 19) + 3; i++)
                v.Circle((i * 19) - 19 + ((t * (3 + (k * 3))) % 19), 88 + (k * 10), 13 + (i * 5 % 5), k == 0 ? Vg.Col(240, 204, 222) : Vg.Col(255, 246, 244));
        }

        var bob = MathF.Sin(t * 1.4f) * 2;
        FleetGame.Ship(v.At(new Vector2(w * 0.4f, 30 + bob), -0.06f, 0.9f), 4, 0, false, t);
        FleetGame.Ship(v.At(new Vector2(w * 0.62f, 62 - bob), MathF.PI + 0.08f, 0.8f), 3, 0, false, t);
        for (var i = 0; i < 5; i++)
            FleetGame.Fog(v.At(new Vector2((w * 0.68f) + (i * 15) + (lit ? MathF.Sin(t * 2) * 5 : 0), 27 + (i % 2 * 8)), 0, 1.1f), i, t);
        var fly = (t * (lit ? 0.9f : 0.5f)) % 1;
        var ball = Vector2.Lerp(new Vector2(w * 0.17f, 56), new Vector2(w * 0.76f, 27), fly) - new Vector2(0, MathF.Sin(fly * MathF.PI) * 22);
        MogPainter.DrawPom(v, PomShape.Round, Vg.Col(232, 92, 92), ball, 4.6f, MogPainter.Line, t * 6);
        GameArt.Mog(v, w * 0.12f, 98, 0.62f, look, Pose(lit, t), t, shadow: false);
        GameArt.Mog(v, w * 0.89f, 98, 0.62f, GameArt.Friend(37, "fur_gray", "pom_yellow"), Pose(lit, t, 2), t, shadow: false);
    }

    private static void Hangman(Vg v, float w, MogLook look, bool lit, float t)
    {
        GameArt.Grad(v, 0, 0, w, 100, Vg.Col(250, 230, 190), Vg.Col(255, 242, 214));
        GameArt.Garland(v, new Vector2(0, 3), new Vector2(w, 3), 9, t, false, 15);
        GameArt.Planks(v, w, 82, 106, 2, Vg.Col(206, 150, 106));
        var half = Math.Min(62, w * 0.29f);
        Craft.Wood(v, (w / 2) - half - 4, 11, (w / 2) + half + 4, 73, Vg.Col(180, 118, 78), 2, false, 1.6f);
        v.Rect((w / 2) - half, 15, (w / 2) + half, 69, Vg.Col(52, 96, 84), Vg.Col(30, 58, 56), 1.6f);
        GameProps.Doll(v.At(new Vector2((w / 2) - (half * 0.36f), 21), 0, 0.27f), 1 + ((int)(t * 0.8f) % 7), t);
        const string word = "KUPO";
        var shown = (int)(t * 1.1f) % 7;
        for (var i = 0; i < 4; i++)
        {
            var x = (w / 2) + ((i - 1.5f) * 19);
            var open = i < shown;
            var face = open ? Vg.Col(255, 250, 236) : Vg.Col(196, 142, 100);
            var y = 82f - (open && i == shown - 1 ? MathF.Abs(MathF.Sin(t * 1.1f * MathF.PI)) * 4 : 0);
            Craft.Round(v, x - 8.6f, y - 9, x + 8.6f, y + 10, 3, Vg.Darken(face, 0.24f), MogPainter.Line, 1.5f);
            Craft.Round(v, x - 7.6f, y - 8, x + 7.6f, y + 7.6f, 2.4f, face);
            if (!open)
                continue;
            var s = word[i].ToString();
            UiKit.Write(v.Dl, s, 14 * v.Scale, v.P(x, y) - (UiKit.Measure(s, 14 * v.Scale) / 2), Vg.Col(84, 52, 56));
        }

        GameArt.Mog(v, w * 0.13f, 96, 0.58f, look, Pose(lit, t), t);
        GameArt.Mog(v, w * 0.87f, 96, 0.58f, GameArt.Friend(24, "fur_mint", "pom_orange"), Pose(lit, t, 2), t);
    }
}
