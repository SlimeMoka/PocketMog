using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Alta mar, cortada por la mitad: arriba el cielo y el horizonte, abajo el agua con su fondo. Primero <see cref="SeaBack"/>, luego la barca y lo
/// que nada, y al final <see cref="SeaFront"/>, con la ola de delante, la lluvia y la luz de la hora.
/// </summary>
public static unsafe partial class ScenePainter
{
    private const float SeaLine = SeaTrip.Water;
    private const float SeaHorizon = 118;

    /// <summary>Lo que sube o baja la superficie en cada sitio.</summary>
    internal static float Swell(float x, float t, float storm) => ((MathF.Sin((x * 0.026f) + (t * 1.25f)) * 2.6f) + (MathF.Sin((x * 0.061f) - (t * 1.7f)) * 1.3f)) * (0.8f + (storm * 2.1f));

    private static (uint Top, uint Low, uint Shallow, uint Deep) SeaTones(string zone) => zone switch
    {
        SeaCatalog.Reef => (Vg.Col(92, 186, 240), Vg.Col(222, 246, 238), Vg.Col(98, 220, 208), Vg.Col(26, 94, 146)),
        SeaCatalog.Abyss => (Vg.Col(108, 148, 214), Vg.Col(222, 214, 236), Vg.Col(78, 138, 206), Vg.Col(22, 26, 76)),
        _ => (Vg.Col(116, 196, 246), Vg.Col(236, 244, 236), Vg.Col(116, 208, 224), Vg.Col(38, 112, 168)),
    };

    /// <summary>Cielo, lejanía y agua. <paramref name="far"/>: lo que se ha alejado la costa (de 0, en el puerto, a 1).</summary>
    public static void SeaBack(ImDrawListPtr dl, Vector2 min, Vector2 max, string zone, float time, float hour, float storm, float far)
    {
        var before = Hour;
        Hour = hour;
        Lights.Clear();
        Lanterns.Clear();
        var c = new Ctx(dl, min, max, time, hour);
        var v = c.Vg;
        var (top, low, shallow, deep) = SeaTones(zone);
        var grey = storm * 0.85f;
        var (skyTop, skyLow) = (Vg.Mix(top, Vg.Col(62, 68, 92), grey), Vg.Mix(low, Vg.Col(126, 132, 152), grey));
        Sky(c, skyTop, skyLow, SeaHorizon + 2, grey);
        Clouds(c, 18, Vg.Mix(Vg.Col(255, 255, 255, (int)(100 + (120 * c.Day))), Vg.Col(120, 126, 148, 235), storm), 1 + (storm * 3));
        if (storm > 0.02f)
            StormBank(c, storm);

        // La lejanía se va hacia la izquierda al zarpar.
        var shift = -far * 60;
        switch (zone)
        {
            case SeaCatalog.Reef:
                FarReef(c, shift);
                break;
            case SeaCatalog.Abyss:
                FarAbyss(c, shift);
                break;
            default:
                FarCoast(c, shift);
                break;
        }

        // El mar que se aleja, hasta el horizonte.
        var dim = 0.42f + (0.58f * c.Day);
        uint Tone(uint col) => Vg.Mix(Vg.Col(18, 24, 62), Vg.Mix(col, Vg.Col(70, 84, 112), grey * 0.62f), dim);
        c.Grad(SeaHorizon, SeaLine + 8, Tone(Vg.Mix(shallow, deep, 0.45f)), Tone(shallow));
        c.Grad(SeaHorizon, SeaHorizon + 6, Vg.Mix(Vg.Col(255, 255, 255, 120), Vg.Col(255, 196, 150, 170), c.Dusk), Vg.Col(255, 255, 255, 0));
        for (var row = 0; row < 5; row++)
        {
            var k = row / 4f;
            var y = SeaHorizon + 3 + (k * 17);
            var step = 30 + (k * 30);
            for (var x = -step + (((row * 23) + (c.T * (4 + (k * 9)) * (1 + storm))) % step); x < c.W; x += step)
                v.Curve(x, y, x + (step * 0.25f), y - 1 - (k * (1.4f + (storm * 3))), x + (step * 0.5f), y, Vg.Col(255, 255, 255, (int)(70 + (70 * k))), 0.8f + (k * 0.7f));
        }

        // Bajo el agua: el color se hunde en lo hondo.
        Surface(c, storm, 0, Tone(Vg.Lighten(shallow, 0.12f)), Tone(Vg.Mix(shallow, deep, 0.36f)), SeaLine + 54);
        c.Grad(SeaLine + 54, 262, Tone(Vg.Mix(shallow, deep, 0.36f)), Tone(Vg.Mix(shallow, deep, 0.8f)));
        c.Grad(262, H, Tone(Vg.Mix(shallow, deep, 0.8f)), Tone(deep));

        // Rayos de sol (o de luna) que bajan abriéndose.
        for (var i = 0; i < 7; i++)
        {
            var x = ((i + 0.5f) / 7 * (c.W + 60)) - 30 + (MathF.Sin((c.T * 0.22f) + (i * 1.7f)) * 16);
            var w = 9 + (Rnd(i, 71) * 15);
            var a = (0.1f + (0.09f * MathF.Sin((c.T * 0.6f) + (i * 2.3f)))) * (0.45f + (0.55f * c.Day)) * (1 - (storm * 0.75f)) * (zone == SeaCatalog.Abyss ? 0.8f : 1.2f);
            var lit = Vg.WithAlpha(Vg.Lighten(shallow, 0.7f), a);
            var end = 236 + (Rnd(i, 72) * 60);
            v.Veil(new Vector2(x - (w * 0.5f), SeaLine + 6), new Vector2(x + (w * 0.5f), SeaLine + 6), new Vector2(x + (w * 1.5f) - 34, end), new Vector2(x - w - 34, end), lit, lit, lit & 0x00FFFFFF, lit & 0x00FFFFFF);
        }

        SeaBed(c, zone, Tone(Vg.Mix(shallow, deep, 0.62f)), dim * (1 - (storm * 0.2f)));

        // Motas y burbujas que suben.
        for (var i = 0; i < 26; i++)
        {
            var y = H - (((c.T * (7 + (Rnd(i, 81) * 14))) + (i * 41)) % (H - SeaLine - 12));
            var x = (Rnd(i, 82) * c.W) + (MathF.Sin((c.T * 0.9f) + i) * 5);
            var r = 0.8f + (Rnd(i, 83) * 2);
            v.Circle(x, y, r, Vg.Col(255, 255, 255, 34), Vg.Col(255, 255, 255, 110), 0.6f);
            if (r > 1.6f)
                v.Circle(x - (r * 0.35f), y - (r * 0.35f), r * 0.24f, Vg.Col(255, 255, 255, 200));
        }

        SealLights(dl);
        Hour = before;
    }

    /// <summary>La ola de delante, que tapa un poco el casco, la lluvia y la luz de la hora.</summary>
    public static void SeaFront(ImDrawListPtr dl, Vector2 min, Vector2 max, string zone, float time, float hour, float storm, float flash)
    {
        var before = Hour;
        Hour = hour;
        var c = new Ctx(dl, min, max, time, hour);
        var v = c.Vg;
        var (_, _, shallow, deep) = SeaTones(zone);
        var near = Vg.Mix(Vg.Mix(shallow, deep, 0.2f), Vg.Col(76, 92, 122), storm * 0.6f);
        Surface(c, storm, 3, Vg.WithAlpha(Vg.Lighten(near, 0.3f), 0.62f), Vg.WithAlpha(near, 0), SeaLine + 34);

        // Cresta de espuma: una raya que se engorda y se afina.
        const float step = 9;
        for (var x = -step; x < c.W + step; x += step)
        {
            var (y0, y1) = (SeaLine + 3 + Swell(x + 20, c.T, storm), SeaLine + 3 + Swell(x + step + 20, c.T, storm));
            var fat = 1.3f + (0.7f * MathF.Sin((x * 0.09f) + (c.T * 1.3f))) + (storm * 1.6f);
            v.Line(x, y0, x + step, y1, Vg.Col(255, 255, 255, 220), fat);
            v.Line(x, y0 + 3.4f, x + step, y1 + 3.4f, Vg.WithAlpha(Vg.Lighten(near, 0.6f), 0.5f), 1);
            var k = Rnd((int)(x / step) + 9, 91);
            if (k > 0.62f - (storm * 0.3f))
                v.Circle(x + (k * 6), y0 - 0.6f - (MathF.Abs(MathF.Sin((c.T * 2.4f) + (k * 9))) * (1.4f + (storm * 5))), 0.8f + (k * (1 + storm)), Vg.Col(255, 255, 255, 230));
        }

        if (storm > 0.25f)
        {
            // La lluvia cae sesgada, solo hasta el agua, donde salpica.
            var n = (int)(120 * storm);
            dl.PushClipRect(min, new Vector2(max.X, min.Y + ((SeaLine + 6) * c.S)), true);
            for (var i = 0; i < n; i++)
            {
                var y = (((c.T * (380 + (i % 5 * 46))) + (i * 53)) % (SeaLine + 40)) - 20;
                var x = ((((i * 61) - (y * 0.42f)) % (c.W + 40)) + c.W + 40) % (c.W + 40);
                v.Line(x, y, x - 6, y + 15, Vg.Col(214, 228, 248, 90 + (i % 3 * 34)), 0.9f + (i % 3 * 0.25f));
            }

            dl.PopClipRect();
            for (var i = 0; i < 22 * storm; i++)
            {
                var k = (c.T * 2.1f) + (i * 0.37f);
                var f = k - MathF.Floor(k);
                var x = ((i * 71) + (MathF.Floor(k) * 137)) % c.W;
                v.Ellipse(x, SeaLine + 3 + Swell(x + 20, c.T, storm), f * 7, f * 2, 0, Vg.Col(255, 255, 255, (int)(190 * (1 - f))), 0.9f);
            }
        }

        SealLights(dl);
        Lighting(dl, min, max, "lake", time);
        if (storm > 0.02f)
            c.Band(0, H, Vg.Col(28, 34, 62, (int)(46 * storm)));
        if (flash > 0)
            c.Band(0, H, Vg.Col(236, 240, 255, (int)(90 * flash)));
        Hour = before;
    }

    /// <summary>Lámina de agua con el borde de arriba ondulado.</summary>
    private static void Surface(Ctx c, float storm, float drop, uint top, uint low, float bottom)
    {
        const int cols = 44;
        Span<Vector2> pts = stackalloc Vector2[cols * 2];
        Span<uint> tone = stackalloc uint[cols * 2];
        for (var i = 0; i < cols; i++)
        {
            var x = i / (cols - 1f) * c.W;
            pts[i] = new Vector2(x, SeaLine + drop + Swell(x + (drop > 0 ? 20 : 0), c.T, storm));
            pts[i + cols] = new Vector2(x, bottom);
            tone[i] = top;
            tone[i + cols] = low;
        }

        c.Vg.Sheet(cols, 2, pts, tone);
    }

    /// <summary>Nubarrones de tormenta, con relámpagos por dentro.</summary>
    private static void StormBank(Ctx c, float storm)
    {
        var v = c.Vg;
        for (var i = 0; i < 16; i++)
        {
            var x = (Rnd(i, 61) * (c.W + 120)) - 60 + (MathF.Sin((c.T * 0.16f) + i) * 14);
            var y = -26 + (storm * 30) + (Rnd(i, 62) * 24);
            var r = 34 + (Rnd(i, 63) * 30);
            v.Soft(x, y + 6, r * 1.5f, r * 0.74f, Vg.Col(38, 40, 62), 0.75f * storm, 0.45f);
            v.Soft(x - 6, y - 4, r, r * 0.42f, Vg.Col(112, 116, 146), 0.5f * storm, 0.3f);
        }

        // Un rayo de vez en cuando, a lo lejos.
        var k = (c.T * 0.23f) % 1;
        if (k > 0.06f || storm < 0.6f)
            return;
        var at = new Vector2((0.35f + (Rnd((int)(c.T * 0.23f), 64) * 0.6f)) * c.W, 34);
        for (var i = 0; i < 6; i++)
        {
            var to = new Vector2(at.X + ((Rnd(i + (int)(c.T * 0.23f), 65) - 0.5f) * 26), at.Y + 15);
            v.Line(at.X, at.Y, to.X, to.Y, Vg.Col(190, 200, 255, 120), 5);
            v.Line(at.X, at.Y, to.X, to.Y, Vg.Col(255, 255, 240), 1.8f);
            at = to;
        }
    }

    // ---------------- La lejanía ----------------

    private static void FarCoast(Ctx c, float shift)
    {
        // El pueblo en su colina, con el faro en la punta.
        var v = c.Vg;
        var haze = Vg.Mix(Vg.Col(70, 86, 140), Vg.Col(190, 222, 240), c.Day);
        uint Air(uint col) => Vg.Mix(col, haze, 0.42f);
        var x = (c.W * 0.7f) + shift;
        v.Fan(new Vector2(x, SeaHorizon + 6), Craft.Soft(new(x - 130, SeaHorizon + 4), new(x - 96, SeaHorizon - 14), new(x - 46, SeaHorizon - 30), new(x + 10, SeaHorizon - 42), new(x + 66, SeaHorizon - 28), new(x + 120, SeaHorizon - 10), new(x + 160, SeaHorizon + 4)), Air(Vg.Col(120, 186, 124)), Air(Vg.Col(76, 132, 96)), 1.1f);
        v.Soft(x, SeaHorizon - 26, 60, 12, Air(Vg.Col(196, 232, 160)), 0.7f);
        v.Fan(new Vector2(x, SeaHorizon + 3), Craft.Soft(new(x - 134, SeaHorizon + 5), new(x - 60, SeaHorizon - 3), new(x + 40, SeaHorizon - 4), new(x + 164, SeaHorizon + 5)), Air(Vg.Col(250, 230, 180)));
        for (var i = 0; i < 9; i++)
        {
            // Casitas de tejado de colores.
            var hx = x - 78 + (i * 19) + (Rnd(i, 51) * 6);
            var hy = SeaHorizon - 10 - (22 * MathF.Exp(-MathF.Pow((hx - x) / 56, 2))) + (Rnd(i, 52) * 6);
            var roof = Air((i % 4) switch { 0 => Vg.Col(222, 92, 88), 1 => Vg.Col(84, 142, 206), 2 => Vg.Col(244, 178, 84), _ => Vg.Col(150, 116, 200) });
            Craft.Round(v, hx - 5, hy - 6, hx + 5, hy + 2, 0.6f, Air(Vg.Col(255, 246, 228)), Air(Vg.Col(120, 90, 90)), 0.7f);
            v.Tri(hx - 7, hy - 5.4f, hx + 7, hy - 5.4f, hx, hy - 12.4f, roof, Vg.Darken(roof, 0.4f), 0.7f);
            v.Rect(hx - 1.4f, hy - 3.6f, hx + 1.4f, hy - 1, c.Night > 0.4f ? Vg.Col(255, 220, 120) : Air(Vg.Col(120, 160, 190)));
            c.Light(hx, hy - 2, 5, Vg.Col(255, 214, 120));
        }

        Lighthouse(c, x + 146, SeaHorizon + 4, 0.56f);
        Gulls(c);
        Sailboat(c, (c.W * 0.4f) + (shift * 0.5f), SeaHorizon + 6, 0.42f);
    }

    private static void FarReef(Ctx c, float shift)
    {
        // Dos islotes con palmeras y un arco de roca.
        var v = c.Vg;
        var haze = Vg.Mix(Vg.Col(60, 80, 140), Vg.Col(180, 226, 240), c.Day);
        uint Air(uint col) => Vg.Mix(col, haze, 0.3f);
        var x = (c.W * 0.62f) + shift;
        var rock = Air(Vg.Col(176, 158, 150));
        v.Fan(new Vector2(x + 96, SeaHorizon - 24), Craft.Soft(new(x + 58, SeaHorizon + 5), new(x + 62, SeaHorizon - 28), new(x + 82, SeaHorizon - 46), new(x + 112, SeaHorizon - 44), new(x + 134, SeaHorizon - 22), new(x + 140, SeaHorizon + 5), new(x + 118, SeaHorizon + 5), new(x + 114, SeaHorizon - 18), new(x + 98, SeaHorizon - 28), new(x + 84, SeaHorizon - 18), new(x + 80, SeaHorizon + 5)), rock, Vg.Darken(rock, 0.4f), 1.2f);
        v.Soft(x + 86, SeaHorizon - 36, 20, 7, Vg.Lighten(rock, 0.4f), 0.8f);
        v.Clump(x + 98, SeaHorizon - 45, 22, 0.32f, 1, new Vector3(x + 98, SeaHorizon - 45, 22), Air(Vg.Col(190, 230, 140)), Air(Vg.Col(120, 186, 104)), Air(Vg.Col(70, 134, 88)));
        foreach (var (dx, half, palms) in new[] { (-60f, 66f, 3), (196f, 34f, 1) })
        {
            v.Ellipse(x + dx, SeaHorizon + 4, half, 8, Air(Vg.Col(250, 232, 184)), Air(Vg.Col(200, 160, 116)), 0.9f);
            v.Soft(x + dx - (half * 0.2f), SeaHorizon + 1, half * 0.6f, 2.6f, Vg.Col(255, 252, 226), 0.7f);
            for (var i = 0; i < palms; i++)
                GreatPalm(c, x + dx - 28 + (i * 27), SeaHorizon + 1, 44 + (Rnd(i, 53) * 16), i % 2 == 0 ? 1 : -1);
        }

        Gulls(c);
    }

    private static void FarAbyss(Ctx c, float shift)
    {
        // Agujas de roca entre la bruma y, a ratos, la cola de una ballena.
        var v = c.Vg;
        var haze = Vg.Mix(Vg.Col(56, 60, 116), Vg.Col(196, 200, 230), c.Day);
        for (var i = 0; i < 6; i++)
        {
            var x = (c.W * (0.28f + (i * 0.14f))) + shift + (Rnd(i, 54) * 20);
            var h = 26 + (Rnd(i, 55) * 58);
            var w = 9 + (Rnd(i, 56) * 11);
            var rock = Vg.Mix(Vg.Col(92, 88, 132), haze, 0.3f + (Rnd(i, 57) * 0.35f));
            v.Fan(new Vector2(x, SeaHorizon - (h * 0.4f)), new Vector2[] { new(x - w, SeaHorizon + 5), new(x - (w * 0.7f), SeaHorizon - (h * 0.5f)), new(x - (w * 0.3f), SeaHorizon - (h * 0.8f)), new(x + (w * 0.1f), SeaHorizon - h), new(x + (w * 0.4f), SeaHorizon - (h * 0.7f)), new(x + (w * 0.8f), SeaHorizon - (h * 0.36f)), new(x + w, SeaHorizon + 5) }, rock, Vg.Darken(rock, 0.34f), 1.1f);
            v.Poly(new Vector2[] { new(x - (w * 0.7f), SeaHorizon - (h * 0.5f)), new(x - (w * 0.3f), SeaHorizon - (h * 0.8f)), new(x + (w * 0.1f), SeaHorizon - h), new(x - (w * 0.1f), SeaHorizon - (h * 0.4f)), new(x - (w * 0.4f), SeaHorizon + 3) }, Vg.Lighten(rock, 0.2f));
            v.Curve(x - w - 4, SeaHorizon + 5, x, SeaHorizon + 2, x + w + 4, SeaHorizon + 5, Vg.Col(255, 255, 255, 200), 1.3f);
        }

        v.Soft(c.W * 0.55f, SeaHorizon - 2, c.W * 0.6f, 13, haze, 0.75f);
        var k = (c.T % 19) / 5;
        if (k < 1)
        {
            var up = MathF.Sin(k * MathF.PI);
            var x = (c.W * 0.86f) + (shift * 0.4f);
            var e = v.At(new Vector2(x, SeaHorizon + 12 - (up * 17)), 0.1f, 0.9f);
            c.Dl.PushClipRect(c.Min, new Vector2(c.Max.X, c.P(0, SeaHorizon + 8).Y), true);
            var skin = Vg.Mix(Vg.Col(72, 92, 142), haze, 0.2f);
            e.Fan(new Vector2(0, -2), Craft.Soft(new(-3, 14), new(-3, 0), new(-14, -8), new(-19, -15), new(-8, -13), new(0, -7), new(8, -13), new(19, -15), new(14, -8), new(3, 0), new(3, 14)), skin, Vg.Darken(skin, 0.4f), 1.1f);
            c.Dl.PopClipRect();
            v.Ellipse(x, SeaHorizon + 8, 15 * up, 2.4f, 0, Vg.Col(255, 255, 255, 200), 1.2f);
        }
    }

    // ---------------- El fondo ----------------

    private static void SeaBed(Ctx c, string zone, uint water, float dim)
    {
        var v = c.Vg;
        uint Wet(uint col, float k = 0.34f) => Vg.Mix(col, water, k + ((1 - dim) * 0.3f));

        // Lomas lejanas, casi del color del agua.
        var back = Wet(zone == SeaCatalog.Abyss ? Vg.Col(60, 58, 110) : zone == SeaCatalog.Reef ? Vg.Col(150, 130, 170) : Vg.Col(130, 160, 160), 0.7f);
        float Far(float x) => 292 + (MathF.Sin((x * 0.017f) + 1) * 12) + (MathF.Sin(x * 0.043f) * 5);
        float Bed(float x) => 314 + (MathF.Sin((x * 0.021f) + 2.4f) * 5) + (MathF.Sin(x * 0.057f) * 1.6f);
        Strip(c, Far, H + 4, back, Vg.Lighten(back, 0.18f));
        var ground = Wet(zone switch { SeaCatalog.Abyss => Vg.Col(84, 74, 120), SeaCatalog.Reef => Vg.Col(246, 224, 188), _ => Vg.Col(240, 214, 160) }, 0.26f);
        if (zone == SeaCatalog.Abyss)
            Wreck(c, c.W * 0.74f, 306, Wet);
        for (var i = 0; i < (int)(c.W / 46); i++)
        {
            // Algas que se mecen, por detrás del suelo.
            var x = (i * 46) + (Rnd(i, 31) * 34);
            var y = Bed(x) + 4;
            var h = (zone == SeaCatalog.Abyss ? 18 : 28) + (Rnd(i, 32) * 32);
            var leaf = Wet(zone switch { SeaCatalog.Abyss => Vg.Col(96, 180, 196), SeaCatalog.Reef => Vg.Col(222, 116, 150), _ => Vg.Col(104, 182, 110) }, 0.3f);
            for (var j = 0; j < 4; j++)
            {
                var sway = MathF.Sin((c.T * 1.1f) + (i * 1.3f) + (j * 0.7f)) * 7;
                var hj = h * (0.6f + (j % 3 * 0.2f));
                MogPainter.Feather(v, new Vector2(x + (j * 4), y), new Vector2(x + (j * 5) - 4 + sway, y - hj), 3.4f, j % 2 == 0 ? leaf : Vg.Darken(leaf, 0.16f), Vg.Darken(leaf, 0.45f), 0.8f);
            }
        }

        Strip(c, Bed, H + 4, ground, Vg.Lighten(ground, 0.4f), 2);
        for (var i = 0; i < 14; i++)
        {
            var x = Rnd(i, 33) * c.W;
            v.Curve(x - 12, Bed(x) + 6 + (i % 3 * 3), x, Bed(x) + 4 + (i % 3 * 3), x + 12, Bed(x) + 6 + (i % 3 * 3), Vg.WithAlpha(Vg.Darken(ground, 0.24f), 0.6f), 1);
        }

        for (var i = 0; i < (int)(c.W / 78) + 1; i++)
        {
            var x = (i * 78) + 12 + (Rnd(i, 34) * 44);
            var y = Bed(x) + 3;
            switch (zone)
            {
                case SeaCatalog.Reef:
                    if (i % 3 == 2)
                    {
                        // Una anémona.
                        var pink = Wet(Vg.Col(250, 150, 190), 0.16f);
                        for (var j = 0; j < 9; j++)
                        {
                            var a = -2.5f + (j * 0.235f) + (MathF.Sin((c.T * 1.6f) + j) * 0.09f);
                            var tip = new Vector2(x + (MathF.Cos(a) * 14), y - 2 + (MathF.Sin(a) * 16));
                            v.Stroke(x + ((j - 4) * 0.9f), y, (x + tip.X) / 2, tip.Y + 7, tip.X, tip.Y, Vg.Darken(pink, 0.45f), 4.6f, 0.8f);
                            v.Stroke(x + ((j - 4) * 0.9f), y, (x + tip.X) / 2, tip.Y + 7, tip.X, tip.Y, pink, 3.2f, 0.8f);
                            v.Circle(tip.X, tip.Y, 2, Vg.Lighten(pink, 0.5f), Vg.Darken(pink, 0.4f), 0.6f);
                        }
                    }
                    else
                    {
                        Coral(v.At(new Vector2(x, y), 0, 0.72f + (Rnd(i, 35) * 0.4f)), Wet(i % 3 == 0 ? Vg.Col(246, 120, 120) : i % 2 == 0 ? Vg.Col(250, 186, 96) : Vg.Col(176, 134, 230), 0.16f), i, c.T);
                    }

                    break;
                case SeaCatalog.Abyss:
                {
                    // Cristales que alumbran y chimeneas de piedra.
                    var glow = 0.5f + (0.5f * MathF.Sin((c.T * 1.1f) + (i * 1.9f)));
                    if (i % 2 == 0)
                    {
                        v.Soft(x, y - 8, 26, 20, Vg.Col(120, 220, 255), 0.2f + (0.16f * glow));
                        foreach (var (dx, h, lean) in new[] { (-6f, 13f, -0.3f), (5f, 11f, 0.34f), (0f, 20f, 0.03f) })
                            FishPainter.Shard(v, x + dx, y, h, 6, lean, Vg.Mix(Vg.Col(90, 150, 220), Vg.Col(170, 240, 255), glow));
                    }
                    else
                    {
                        var stone = Wet(Vg.Col(104, 92, 136), 0.2f);
                        v.Fan(new Vector2(x, y - 8), Craft.Soft(new(x - 9, y + 3), new(x - 6, y - 12), new(x - 4, y - 21), new(x + 3, y - 22), new(x + 6, y - 9), new(x + 10, y + 3)), stone, Vg.Darken(stone, 0.45f), 1.1f);
                        for (var j = 0; j < 4; j++)
                        {
                            var k = ((c.T * 0.3f) + (j * 0.25f) + (i * 0.4f)) % 1;
                            v.Soft(x + (MathF.Sin((k * 7) + j) * 4), y - 22 - (k * 44), 3 + (k * 8), 3 + (k * 7), Vg.Col(180, 196, 236), 0.4f * (1 - k));
                        }
                    }

                    break;
                }

                default:
                    if (i % 3 == 0)
                        Orb(v, x, y - 1, 12, 8, Wet(Vg.Col(168, 164, 166), 0.2f), 1.1f);
                    else if (i % 3 == 1)
                        Starfish(c, x, y + 4, Wet(Vg.Col(244, 130, 96), 0.12f));
                    else
                        Shell(c, x, y + 3);
                    break;
            }
        }

        if (zone == SeaCatalog.Abyss)
        {
            // Medusas de luz, muy al fondo.
            for (var i = 0; i < 4; i++)
            {
                var x = ((Rnd(i, 36) * c.W) + (c.T * 3)) % (c.W + 40) - 20;
                var y = 214 + (Rnd(i, 37) * 60) + (MathF.Sin((c.T * 0.7f) + i) * 9);
                var p = 1 + (0.14f * MathF.Sin((c.T * 2) + i));
                v.Soft(x, y, 17, 17, Vg.Col(170, 150, 255), 0.3f);
                for (var j = 0; j < 4; j++)
                    v.Curve(x - 4 + (j * 2.7f), y + 1, x - 5 + (j * 3) + (MathF.Sin((c.T * 2) + j) * 2), y + 8, x - 4 + (j * 2.7f), y + 14, Vg.Col(214, 204, 255, 130), 0.9f);
                v.Fan(new Vector2(x, y - 1), Craft.Soft(new(x - (6.6f * p), y + 1.6f), new(x - (5.4f * p), y - 4), new(x, y - 7), new(x + (5.4f * p), y - 4), new(x + (6.6f * p), y + 1.6f), new(x, y + 0.4f)), Vg.Col(206, 196, 255, 190), Vg.Col(240, 236, 255, 220), 0.7f);
            }
        }
    }

    /// <summary>Un galeón hundido, partido por la mitad.</summary>
    private static void Wreck(Ctx c, float x, float y, Func<uint, float, uint> wet)
    {
        var v = c.Vg.At(new Vector2(x, y), -0.16f);
        var wood = wet(Vg.Col(120, 88, 84), 0.42f);
        var line = Vg.Darken(wood, 0.5f);
        v.Line(-14, -20, -26, -86, line, 6);
        v.Line(-14, -20, -26, -86, wood, 3.8f);
        v.Line(-46, -66, -2, -74, line, 4);
        v.Line(-46, -66, -2, -74, wood, 2.4f);
        for (var i = 0; i < 4; i++)
            v.Veil(new Vector2(-42 + (i * 9), -65 - (i * 1.4f)), new Vector2(-34 + (i * 9), -66 - (i * 1.4f)), new Vector2(-35 + (i * 9) + (MathF.Sin(c.T + i) * 3), -44 + (i % 2 * 9)), new Vector2(-41 + (i * 9) + (MathF.Sin(c.T + i) * 3), -40 + (i % 2 * 7)), wet(Vg.Col(190, 186, 200), 0.5f), wet(Vg.Col(190, 186, 200), 0.5f), Vg.WithAlpha(wood, 0.3f), Vg.WithAlpha(wood, 0.3f));
        v.Fan(new Vector2(0, -8), Craft.Soft(new(-62, -26), new(-40, -18), new(0, -14), new(34, -18), new(42, -8), new(36, 2), new(44, 14), new(-36, 14), new(-54, -2)), wood, line, 1.6f);
        for (var i = 0; i < 4; i++)
            v.Curve(-56 + (i * 4), -16 + (i * 7), -10, -7 + (i * 6), 38, -11 + (i * 6), Vg.WithAlpha(line, 0.7f), 1);
        for (var i = 0; i < 4; i++)
        {
            v.Circle(-36 + (i * 18), -4, 3.4f, Vg.Darken(wood, 0.6f), line, 1);
            v.Line(38, -14 + (i * 7), 54 - (i * 3), -17 + (i * 7), line, 2.6f);
        }

        v.Soft(-20, 2, 40, 9, wet(Vg.Col(110, 190, 150), 0.3f), 0.5f);
    }

    /// <summary>La ola grande que llega de la derecha, con su cresta que rompe. El origen, su pie.</summary>
    public static void GreatWave(Vg v, float h, float t)
    {
        var w = 0.62f + (h / 270);
        static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float k)
        {
            var m = 1 - k;
            return (a * m * m * m) + (b * 3 * m * m * k) + (c * 3 * m * k * k) + (d * k * k * k);
        }

        // La cara de delante, hueca, y la espalda; se juntan en el labio que cae.
        var lip = new Vector2(-62 * w, (-h * 0.8f) + (MathF.Sin(t * 5) * 1.5f));
        Vector2 Face(float k) => Bezier(new(-84 * w, 2), new(-2 * w, -h * 0.04f), new(16 * w, -h * 1.02f), lip, k);
        Vector2 Back(float k) => Bezier(new(128 * w, 2), new(66 * w, -h * 0.1f), new(18 * w, -h * 1.52f), lip, k);
        const int cols = 13, rows = 15;
        Span<Vector2> pts = stackalloc Vector2[cols * rows];
        Span<uint> tone = stackalloc uint[cols * rows];
        for (var j = 0; j < rows; j++)
        {
            var b = j / (rows - 1f);
            var (f, g) = (Face(b), Back(b));
            for (var i = 0; i < cols; i++)
            {
                var a = i / (cols - 1f);
                pts[(j * cols) + i] = Vector2.Lerp(f, g, a);

                // Honda y oscura en el hueco; con la luz atravesándola cerca de la cresta.
                var body = Vg.Mix(Vg.Col(26, 78, 138, 244), Vg.Col(62, 160, 204, 244), MathF.Pow(b, 1.3f));
                var hollow = MathF.Exp(-a * a * 9) * MathF.Sin(b * MathF.PI);
                var glow = MathF.Exp(-MathF.Pow((a - 0.55f) / 0.22f, 2)) * b * b;
                tone[(j * cols) + i] = Vg.Mix(Vg.Mix(body, Vg.Col(18, 56, 108, 246), hollow * 0.62f), Vg.Col(158, 236, 232, 244), glow * 0.6f);
            }
        }

        v.Soft(16 * w, -2, 104 * w, 13, Vg.Col(12, 40, 84), 0.4f);
        v.Sheet(cols, rows, pts, tone);

        // Las vetas del agua, que suben por la cara y se vuelcan.
        for (var n = 0; n < 8; n++)
        {
            var a = 0.06f + (n * 0.115f);
            var run = ((t * 0.55f) + (n * 0.37f)) % 1;
            for (var k = 0; k < 16; k++)
            {
                var (b0, b1) = (0.1f + (k * 0.054f), 0.1f + ((k + 1) * 0.054f));
                var lit = MathF.Max(0, MathF.Sin(((b0 - run) * 6.3f) + n));
                if (lit < 0.08f)
                    continue;
                var (p, q) = (Vector2.Lerp(Face(b0), Back(b0), a), Vector2.Lerp(Face(b1), Back(b1), a));
                v.Line(p.X, p.Y, q.X, q.Y, Vg.Col(222, 250, 252, (int)(150 * lit)), 0.8f + (lit * 1.3f));
            }
        }

        // El contorno, como en el resto de los dibujos.
        var ink = Vg.Col(22, 50, 92, 210);
        for (var k = 0; k < 24; k++)
        {
            var (f0, f1, g0, g1) = (Face(k / 24f), Face((k + 1) / 24f), Back(k / 24f), Back((k + 1) / 24f));
            v.Line(f0.X, f0.Y, f1.X, f1.Y, ink, 1.5f);
            v.Line(g0.X, g0.Y, g1.X, g1.Y, ink, 1.5f);
        }

        // La espuma de la cresta: gruesa en el labio y deshilachada por la espalda, con sus dedos colgando.
        for (var pass = 0; pass < 3; pass++)
        {
            for (var i = 0; i < 26; i++)
            {
                var k = i / 25f;
                var b = 1 - (k * 0.56f);
                var p = Back(b);
                var r = ((1 - k) * 6.2f) + 1.6f + (MathF.Sin((t * 6) + (i * 2.3f)) * 0.9f) + (i % 3 * 0.8f);
                r *= 0.72f + (w * 0.34f);
                var (x, y) = (p.X, p.Y + (r * 0.3f));
                if (pass == 0)
                    v.Circle(x, y, r + 1.1f, ink);
                else if (pass == 1)
                    v.Circle(x, y + 0.6f, r, Vg.Col(178, 218, 236));
                else
                    v.Circle(x - (r * 0.12f), y - (r * 0.16f), r * 0.8f, Vg.Col(252, 254, 255));
            }
        }

        for (var i = 0; i < 6; i++)
        {
            var from = Face(0.99f - (i * 0.042f));
            var drop = (9 - i) * (0.8f + (0.3f * MathF.Sin((t * 4) + (i * 1.7f)))) * w;
            v.Stroke(from.X, from.Y, from.X - (3 * w), from.Y + (drop * 0.6f), from.X - (1.5f * w), from.Y + drop, ink, 5.4f - (i * 0.4f), 1.6f);
            v.Stroke(from.X, from.Y, from.X - (3 * w), from.Y + (drop * 0.6f), from.X - (1.5f * w), from.Y + drop - 0.8f, Vg.Col(248, 253, 255), 3.6f - (i * 0.3f), 0.8f);
        }

        // La que levanta al pie y las gotas que saltan.
        for (var i = 0; i < 20; i++)
        {
            var k = i / 19f;
            var x = (-92 + (k * 214)) * w;
            var r = 3.2f + (MathF.Sin((t * 5) + (i * 1.7f)) * 1.1f) + (i % 4 * 0.9f);
            v.Circle(x, 3, r, Vg.Col(186, 222, 238, 235));
            v.Circle(x - 0.5f, 2, r * 0.76f, Vg.Col(252, 254, 255, 240));
        }

        for (var i = 0; i < 16; i++)
        {
            var k = ((t * 1.2f) + (i * 0.0625f * 1.7f)) % 1;
            var out1 = 10 + (i * 7 % 34);
            var p = lip + new Vector2(-k * out1 * w, (-k * 16) + (k * k * h * 0.72f) - (i % 4 * 3));
            v.Circle(p.X, p.Y, 2.3f * (1 - (k * 0.55f)), Vg.Col(246, 253, 255, (int)(235 * (1 - (k * k)))));
        }
    }
}
