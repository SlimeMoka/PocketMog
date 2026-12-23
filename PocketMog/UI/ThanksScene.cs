using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Localization;
using PocketMog.Pet;
using PocketMog.UI.Games;

namespace PocketMog.UI;

/// <summary>La fiesta del mensaje de gracias: de noche en la plaza, con tu moogle, los vecinos, los Paissas, la tarta y los fuegos artificiales.</summary>
public static class ThanksScene
{
    /// <summary>Alto de la escena en unidades; el ancho es el que haya.</summary>
    public const float Height = 210;

    private static readonly uint[] Party =
    {
        Vg.Col(255, 112, 122), Vg.Col(255, 214, 104), Vg.Col(126, 214, 156), Vg.Col(116, 192, 250), Vg.Col(212, 156, 250), Vg.Col(255, 158, 206),
    };

    public static void Draw(ImDrawListPtr dl, Vector2 pos, Vector2 size, MogLook mine, float t)
    {
        var max = pos + size;
        dl.PushClipRect(pos, max, true);
        var k = size.Y / Height;

        // El origen es el suelo, en el centro.
        var v = new Vg(dl, new Vector2((pos.X + max.X) / 2, max.Y - (30 * k)), k);
        var half = size.X / 2 / k;
        Sky(v, half, t);
        Fireworks(v, half, t);
        Town(v, half, t);
        Ground(v, half, t);
        Strings(v, half, t);

        // Al fondo, los vecinos hacen la ola.
        var back = new[] { "pukla", "momimo", "mogferro", "pomkin", "kupalo", "relikupo" };
        var spots = new[] { -1f, -0.5f, -0.2f, 0.18f, 0.5f, 1f };
        var wide = MathF.Min(half - 28, 220);
        for (var i = 0; i < back.Length; i++)
        {
            var nb = OrderCatalog.Neighbor(back[i])!;
            Guest(v, spots[i] * wide, -29 + (MathF.Abs(spots[i]) * 14), 0.64f, TownView.LookOf(nb), Wave(t, i * 0.55f), t + (i * 3));
        }

        // Delante, a los lados: la enfermera, el marinero y el Paissa del huerto.
        var near = MathF.Min(half - 40, 142);
        Shadow(v, -near, 3, 26);
        PaissaPainter.Draw(v.At(new Vector2(-near, 3 - (MathF.Abs(MathF.Sin(t * 3.1f)) * 4)), 0, 1.16f), PaissaPainter.Pose.Love, t, skin: null);
        Guest(v, near, 3, 0.86f, TownView.LookOf(OrderCatalog.Sailor), Wave(t, 2.1f), t + 5);

        // Dos crías: una da volteretas y la otra baila girando.
        var kid = MathF.Min(half * 0.21f, 54);
        Guest(v, -kid * 1.76f, 10, 0.8f, MogLook.Default with { Stage = Stage.Child, Pom = "pom_yellow", Fur = "fur_cream" }, Tumble(t, 0), t + 3);
        Guest(v, -kid, 15, 0.8f, MogLook.Default with { Stage = Stage.Child, Pom = "pom_blue", Fur = "fur_pink" }, Tumble(t, 2.6f), t + 7);

        Cake(v.At(new Vector2(MathF.Min(half * 0.29f, 76), 13), 0, 0.88f), t);

        if (mine.Stage == Stage.Egg)
            mine = mine with { Stage = Stage.Baby };
        v.Soft(0, 14, 58, 13, Vg.Col(255, 232, 150), 0.5f);
        Guest(v, 0, 14, 1.12f, mine with { Sick = false, Busy = true }, Hero(t), t);

        Gifts(v, half, t);
        Confetti(v, half, t);
        dl.PopClipRect();
        dl.AddRect(pos, max, Vg.Col(255, 220, 150, 190), 0, ImDrawFlags.None, 1.8f * UiKit.S);
    }

    // ---------------- El fondo ----------------

    private static void Sky(Vg v, float half, float t)
    {
        GameArt.Grad(v, -half, -180, half, -90, Vg.Col(38, 34, 92), Vg.Col(98, 66, 150));
        GameArt.Grad(v, -half, -90, half, -20, Vg.Col(98, 66, 150), Vg.Col(248, 148, 140));
        for (var i = 0; i < 46; i++)
        {
            var x = -half + ((i * 0.6180339f % 1) * half * 2);
            var y = -178 + ((i * 0.7548776f % 1) * 104);
            var on = 0.35f + (0.65f * MathF.Abs(MathF.Sin((t * (0.8f + (i % 4 * 0.3f))) + (i * 1.7f))));
            v.Circle(x, y, 0.5f + (i % 3 * 0.3f), Vg.Col(255, 246, 214, (int)(230 * on)));
        }

        // Luna con su halo.
        var mx = half * 0.8f;
        v.Soft(mx, -146, 34, 34, Vg.Col(255, 240, 190), 0.4f);
        v.Circle(mx, -146, 13, Vg.Col(255, 246, 212));
        v.Circle(mx - 4, -149, 2.8f, Vg.Col(240, 222, 180));
        v.Circle(mx + 4.4f, -143, 3.4f, Vg.Col(240, 222, 180));
        v.Circle(mx + 2, -152, 1.6f, Vg.Col(240, 222, 180));
    }

    /// <summary>Cohetes que suben y estallan: unos en bola, otros en corazón y otros en pompón con estrella.</summary>
    private static void Fireworks(Vg v, float half, float t)
    {
        for (var i = 0; i < 6; i++)
        {
            var clock = (t * 0.42f) + (i * 0.377f);
            var turn = MathF.Floor(clock);
            var f = clock - turn;
            var seed = Hash((turn * 7.13f) + (i * 3.7f));
            var x = (-0.88f + ((i + 0.15f + (seed * 0.7f)) / 6 * 1.76f)) * half;
            var top = -168 + (Hash(seed * 91) * 44);
            var col = Party[(int)(seed * 97) % Party.Length];
            if (f < 0.3f)
            {
                var up = 1 - MathF.Pow(1 - (f / 0.3f), 2);
                var y = float.Lerp(-40, top, up);
                v.Stroke(x, y + 18, x + 1, y + 9, x, y, Vg.WithAlpha(Vg.Col(255, 226, 170), 0.8f), 1.8f);
                v.Circle(x, y, 1.6f, Vg.Col(255, 250, 230));
                continue;
            }

            var b = (f - 0.3f) / 0.7f;
            var open = 1 - MathF.Pow(1 - b, 3);
            var fade = Math.Clamp((1 - b) * 1.6f, 0, 1);
            var drop = b * b * 13;
            v.Soft(x, top, 46 * open, 46 * open, col, 0.34f * fade);
            var kind = (int)(seed * 31) % 3;
            var n = kind == 1 ? 26 : 22;
            for (var j = 0; j < n; j++)
            {
                var (s, c) = MathF.SinCos(j * MathF.Tau / n);
                var dir = kind == 1
                    ? new Vector2(16 * s * s * s, -((13 * c) - (5 * MathF.Cos(2 * j * MathF.Tau / n)) - (2 * MathF.Cos(3 * j * MathF.Tau / n)))) / 13
                    : new Vector2(c, s) * (j % 2 == 0 ? 1 : 0.62f);
                var p = dir * 34 * open;
                var q = dir * 34 * MathF.Max(0, open - 0.24f);
                var spark = j % 2 == 0 ? col : Vg.Lighten(col, 0.45f);
                if (kind != 1)
                    v.Line(x + q.X, top + q.Y + (drop * 0.6f), x + p.X, top + p.Y + drop, Vg.WithAlpha(spark, 0.7f * fade), 1.3f);
                v.Circle(x + p.X, top + p.Y + drop, 1.7f, Vg.WithAlpha(Vg.Lighten(spark, 0.35f), fade * (0.7f + (0.3f * MathF.Sin((t * 22) + j)))));
            }
        }
    }

    /// <summary>Colinas y casitas moguris a contraluz, con las ventanas encendidas.</summary>
    private static void Town(Vg v, float half, float t)
    {
        v.Ellipse(-half * 0.55f, -8, half * 0.72f, 46, Vg.Col(92, 72, 138));
        v.Ellipse(half * 0.6f, -6, half * 0.7f, 40, Vg.Col(84, 66, 130));
        var n = Math.Max(6, (int)(half / 24));
        for (var i = 0; i < n; i++)
        {
            var x = -half + ((i + 0.5f) * half * 2 / n);
            var w = 13 + (Hash(i + 3) * 6);
            var h = 18 + (Hash(i + 11) * 12);
            var y = -31 - (Hash(i + 23) * 9);
            var wall = Vg.Mix(Vg.Col(112, 82, 132), Vg.Col(140, 96, 132), Hash(i + 31));
            var roof = Vg.Mix(Vg.Col(156, 74, 112), Vg.Col(92, 82, 156), Hash(i + 41));
            v.Rect(x - w, y - h, x + w, y + 24, wall);
            v.Tri(x - w - 5, y - h + 1, x + w + 5, y - h + 1, x, y - h - 17, roof, Vg.Darken(roof, 0.3f), 1.2f);
            v.Line(x - w - 3, y - h, x, y - h - 15, Vg.Lighten(roof, 0.25f), 1.1f);

            // El pompón del tejado.
            v.Line(x, y - h - 16, x, y - h - 23, Vg.Darken(roof, 0.3f), 1.2f);
            v.Circle(x, y - h - 25, 3.2f, Party[i % Party.Length], Vg.Darken(roof, 0.4f), 0.9f);
            var lit = Vg.WithAlpha(Vg.Col(255, 222, 132), 0.86f + (0.14f * MathF.Sin((t * 1.7f) + (i * 2))));
            v.Soft(x, y - (h * 0.55f), 15, 13, Vg.Col(255, 206, 110), 0.45f);
            v.Circle(x, y - (h * 0.55f), 4.6f, lit, Vg.Darken(wall, 0.35f), 1.2f);
            v.Line(x - 4.4f, y - (h * 0.55f), x + 4.4f, y - (h * 0.55f), Vg.Darken(wall, 0.35f), 1);
            v.Line(x, y - (h * 0.55f) - 4.4f, x, y - (h * 0.55f) + 4.4f, Vg.Darken(wall, 0.35f), 1);
        }
    }

    private static void Ground(Vg v, float half, float t)
    {
        var grass = Vg.Col(84, 140, 104);
        v.Ellipse(0, 32, half * 1.5f, 64, grass, Vg.Darken(grass, 0.3f), 2);
        v.Rect(-half, 20, half, 40, grass);
        for (var i = 0; i < 40; i++)
        {
            var x = -half + ((i * 0.7548776f % 1) * half * 2);
            var y = -14 + ((i * 0.5698403f % 1) * 42);
            var sway = MathF.Sin((t * 1.4f) + i) * 1.2f;
            foreach (var s in new[] { -1, 0, 1 })
                v.Line(x + (s * 1.4f), y, x + (s * 2.8f) + sway, y - 4.6f, Vg.Lighten(grass, 0.1f + (i % 3 * 0.07f)), 1.1f);
            if (i % 5 == 0)
            {
                v.Circle(x + 5, y - 2, 1.7f, Party[(i / 5) % Party.Length]);
                v.Circle(x + 5, y - 2, 0.7f, Vg.Col(255, 250, 220));
            }
        }

        // La plaza, iluminada por las bombillas.
        v.Ellipse(0, 12, MathF.Min(half - 6, 200), 25, Vg.Col(206, 178, 156), Vg.Col(120, 94, 110), 1.8f);
        v.Ellipse(0, 11, MathF.Min(half - 14, 188), 21, Vg.Col(226, 200, 172));
        for (var i = 0; i < 34; i++)
        {
            var a = i * 2.39996f;
            var q = MathF.Sqrt((i + 0.5f) / 34);
            v.Ellipse(MathF.Cos(a) * q * MathF.Min(half - 26, 174), 11 + (MathF.Sin(a) * q * 17), 7.4f, 2.5f, Vg.Col(212, 184, 160), Vg.Col(188, 158, 142), 0.9f);
        }

        v.Soft(0, 8, MathF.Min(half, 170), 26, Vg.Col(255, 226, 160), 0.35f);
    }

    /// <summary>Bombillas, banderines, globos y la tela con las gracias.</summary>
    private static void Strings(Vg v, float half, float t)
    {
        GameArt.Garland(v, new Vector2(-half, -132), new Vector2(-half * 0.36f, -152), 40, t, true, 14);
        GameArt.Garland(v, new Vector2(half * 0.36f, -152), new Vector2(half, -132), 40, t + 2, true, 14);
        GameArt.Garland(v, new Vector2(-half, -176), new Vector2(0, -182), 26, t, false, 13);
        GameArt.Garland(v, new Vector2(0, -182), new Vector2(half, -176), 26, t + 1, false, 13);
        for (var s = -1; s <= 1; s += 2)
        {
            for (var i = 0; i < 3; i++)
            {
                var at = new Vector2(s * (half - 17 - (i * 15)), -84 - (i == 1 ? 17 : 0) + (MathF.Sin((t * 1.3f) + i + s) * 3));
                GameArt.Balloon(v.At(at, MathF.Sin(t + i) * 0.06f, 0.86f), Party[(i + (s > 0 ? 3 : 0)) % Party.Length], t + i, 30);
            }
        }

        // La tela cuelga de la guirnalda y ondea un poco.
        var text = Loc.T("thanks.banner");
        var px = 17 * v.Scale;
        var ts = ImGui.CalcTextSize(text) * (px / ImGui.GetFontSize());
        var w = (ts.X / v.Scale / 2) + 17;
        var mid = -139 + (MathF.Sin(t * 1.2f) * 1.2f);
        var cloth = Vg.Col(255, 246, 226);
        var edge = Vg.Col(122, 70, 92);
        foreach (var s in new[] { -1, 1 })
        {
            v.Line(s * (w - 4), mid - 12, s * (w + 3), -168, edge, 1.5f);
            var tail = new Vector2(s * (w + 14), mid + 3 + (MathF.Sin((t * 2.2f) + s) * 1.6f));
            v.Poly(new Vector2[] { new(s * (w - 4), mid - 7), new(tail.X, tail.Y - 9), new(tail.X - (s * 6), tail.Y), new(tail.X, tail.Y + 11), new(s * (w - 4), mid + 13) }, Vg.Col(232, 104, 128), edge, 1.4f);
        }

        Craft.Round(v, -w, mid - 13, w, mid + 12, 5, cloth, edge, 1.7f);
        Craft.Round(v, -w + 3, mid - 10, w - 3, mid + 9, 3.4f, Vg.Col(255, 252, 240), Vg.Col(246, 190, 120), 1.2f);
        foreach (var s in new[] { -1, 1 })
            v.Heart(s * (w - 9.4f), mid - 0.4f, 4, Vg.Col(240, 96, 122));
        UiKit.Write(v.Dl, text, px, v.P(0, mid - 0.6f) - (ts / 2), Vg.Col(158, 58, 92));
    }

    // ---------------- La fiesta ----------------

    /// <summary>Tarta de tres pisos en su mesa, con velas encendidas y un pompón arriba.</summary>
    private static void Cake(Vg v, float t)
    {
        v.Ellipse(0, 2, 46, 6, Vg.Col(70, 44, 70, 90));
        var wood = Vg.Col(150, 96, 70);
        foreach (var s in new[] { -1, 1 })
            Craft.Round(v, (s * 30) - 3, -18, (s * 30) + 3, 1, 1.4f, wood, Vg.Darken(wood, 0.5f), 1.2f);
        v.Ellipse(0, -18, 43, 7, Vg.Col(255, 244, 236), Vg.Col(150, 104, 126), 1.5f);
        for (var i = 0; i < 9; i++)
            v.Ellipse(-36 + (i * 9), -13.6f + (MathF.Sin(i * MathF.PI / 8) * 2.4f), 4.8f, 4.4f, i % 2 == 0 ? Vg.Col(255, 176, 194) : Vg.Col(255, 244, 236), Vg.Col(150, 104, 126), 1);
        (uint Cake, uint Cream)[] tiers = { (Vg.Col(240, 188, 128), Vg.Col(255, 250, 240)), (Vg.Col(250, 170, 188), Vg.Col(255, 252, 246)), (Vg.Col(168, 214, 240), Vg.Col(255, 250, 240)) };
        for (var i = 0; i < 3; i++)
        {
            var (cake, cream) = tiers[i];
            var r = 31 - (i * 8f);
            var y = -20 - (i * 16f);
            var line = Vg.Darken(cake, 0.5f);
            v.Ellipse(0, y, r, 4.6f, Vg.Darken(cake, 0.12f), line, 1.4f);
            v.Rect(-r, y - 15, r, y, cake);
            v.Rect(r * 0.5f, y - 15, r, y + 1, Vg.WithAlpha(Vg.Darken(cake, 0.25f), 0.35f));
            v.Line(-r, y - 15, -r, y, line, 1.4f);
            v.Line(r, y - 15, r, y, line, 1.4f);
            v.Ellipse(0, y - 15, r + 1, 4.8f, cream, line, 1.4f);
            var drips = 5 + ((2 - i) * 2);
            for (var j = 0; j < drips; j++)
            {
                var x = (-r + 3) + (j * ((r * 2) - 6) / (drips - 1));
                var len = 4 + (Hash((i * 9) + j) * 4);
                var yy = y - 13 + (MathF.Sqrt(MathF.Max(0, 1 - (x * x / (r * r)))) * 3.4f);
                v.Line(x, yy, x, yy + len, cream, 4.4f);
                v.Circle(x, yy + len, 2.2f, cream);
                if (j % 2 == 1)
                {
                    v.Circle(x, yy - 3.4f, 2.3f, Vg.Col(232, 62, 86), Vg.Col(136, 32, 56), 0.9f);
                    v.Circle(x - 0.7f, yy - 4.2f, 0.7f, Vg.Col(255, 214, 220));
                }
            }
        }

        // Velas a los lados y el pompón en lo más alto.
        foreach (var x in new[] { -24f, 24f, -15.4f, 15.4f })
        {
            var y = MathF.Abs(x) > 20 ? -36.4f : -52.4f;
            var col = x > 0 ? Party[3] : Party[1];
            Craft.Round(v, x - 1.6f, y - 10, x + 1.6f, y, 0.8f, col, Vg.Darken(col, 0.45f), 0.9f);
            v.Soft(x, y - 14, 10, 10, Vg.Col(255, 214, 120), 0.6f);
            Craft.Flame(v, x, y - 10, 2.2f, 6.4f, t, x);
        }

        v.Line(0, -67, 0, -75, Vg.Col(120, 70, 86), 1.6f);
        v.Soft(0, -79, 13, 13, Vg.Col(255, 170, 180), 0.6f);
        v.Circle(0, -79, 5.6f, Vg.Col(244, 82, 104), Vg.Col(130, 34, 58), 1.2f);
        v.Circle(-1.8f, -81, 1.7f, Vg.Col(255, 206, 212));
    }

    private static void Shadow(Vg v, float x, float y, float r) => v.Ellipse(x, y + 1, r, r * 0.2f, Vg.Col(60, 36, 66, 80));

    private static void Guest(Vg v, float x, float y, float size, MogLook look, MogPose pose, float time)
    {
        Shadow(v, x, y, 23 * size * (1 - Math.Clamp(pose.Jump / 60, 0, 0.5f)));
        MogPainter.Draw(v.At(new Vector2(x, y), 0, size), look, pose, time);
    }

    private static MogPose Glad(float t, float seed)
    {
        var p = MogPose.Neutral;
        p.Wing = MathF.Sin((t * 13) + seed) * 0.5f;
        p.Eyes = Eyes.Happy;
        p.Mouth = Mouth.Open;
        p.Blush = 1.2f;
        p.Free = true;
        return p;
    }

    /// <summary>La ola: cada uno salta y sube los brazos un poco después que el de al lado.</summary>
    private static MogPose Wave(float t, float late)
    {
        var p = Glad(t, late);
        var f = MathF.Max(0, MathF.Sin((t * 2.6f) - late));
        p.Jump = f * f * 13;
        p.ArmL = p.ArmR = 5 + (f * 17);
        p.HeadTilt = MathF.Sin((t * 2.6f) + late) * 0.06f;
        return p;
    }

    /// <summary>Tu moogle: salta con los brazos en alto y, de vez en cuando, da una vuelta sobre sí mismo.</summary>
    private static MogPose Hero(float t)
    {
        var p = Glad(t, 0);
        p.Jump = MathF.Abs(MathF.Sin(t * 3.4f)) * 10;
        p.ArmL = 18 + (MathF.Sin(t * 9) * 6);
        p.ArmR = 18 - (MathF.Sin(t * 9) * 6);
        p.HeadTilt = MathF.Sin(t * 3.4f) * 0.07f;
        var f = (t % 5.2f) - 4.3f;
        if (f > 0)
            p.Spin = Ease(f / 0.9f);
        return p;
    }

    /// <summary>Las crías saltan y dan una voltereta en el aire cada pocos segundos.</summary>
    private static MogPose Tumble(float t, float late)
    {
        var p = Glad(t, late);
        p.Jump = MathF.Abs(MathF.Sin((t * 3.9f) + late)) * 8;
        p.ArmL = 17 + (MathF.Sin((t * 10) + late) * 6);
        p.ArmR = 17 - (MathF.Sin((t * 10) + late) * 6);
        var f = ((t + late) % 4.4f) - 3.5f;
        if (f > 0)
        {
            p.Flip = Ease(f / 0.9f) * (late > 0 ? -1 : 1);
            p.Jump = MathF.Sin(f / 0.9f * MathF.PI) * 34;
        }

        return p;
    }

    private static void Gifts(Vg v, float half, float t)
    {
        var x = half - 24;
        var hop = MathF.Abs(MathF.Sin(t * 2)) * 1.4f;
        ItemPainter.GiftBox(v.At(new Vector2(-x, 21 - hop), 0, 1.3f), Vg.Col(120, 184, 246), Vg.Col(255, 226, 120));
        ItemPainter.GiftBox(v.At(new Vector2(-x + 27, 25), 0, 0.92f), Vg.Col(255, 150, 176), Vg.Col(255, 250, 240));
        ItemPainter.GiftBox(v.At(new Vector2(x, 21), 0, 1.25f), Vg.Col(150, 212, 140), Vg.Col(255, 120, 130));
        ItemPainter.GiftBox(v.At(new Vector2(x - 27, 25 - hop), 0, 0.88f), Vg.Col(206, 160, 250), Vg.Col(255, 226, 120));
    }

    private static void Confetti(Vg v, float half, float t)
    {
        for (var i = 0; i < 60; i++)
        {
            var f = ((t * (0.09f + (i % 5 * 0.017f))) + (i * 0.377f)) % 1;
            var x = -half + ((i * 0.6180339f % 1) * half * 2) + (MathF.Sin((t * 1.6f) + i) * 7);
            var c = v.At(new Vector2(x, -186 + (f * 222)), (t * 2.4f) + i, 1);
            c.Stretch = new Vector2(1, MathF.Abs(MathF.Cos((t * 4) + i)) + 0.15f);
            c.Rect(-2.3f, -1.4f, 2.3f, 1.4f, Vg.WithAlpha(Party[i % Party.Length], 0.95f));
        }
    }

    private static float Ease(float f)
    {
        f = Math.Clamp(f, 0, 1);
        return f * f * (3 - (2 * f));
    }

    private static float Hash(float n)
    {
        var x = MathF.Sin((n * 127.1f) + 11.7f) * 43758.547f;
        return x - MathF.Floor(x);
    }
}
