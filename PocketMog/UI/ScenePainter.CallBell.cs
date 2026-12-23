using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El templete de la campanilla: lo que espera en el sitio del dueño cuando ha salido.</summary>
public static partial class ScenePainter
{
    /// <summary>Alto del templete, con su pompón.</summary>
    public const float CallBellHeight = 134;

    /// <summary>
    /// El dueño no está: un templete tallado con orejitas y pompón (del color del dueño), la campanilla dorada para llamarle
    /// y, debajo, su retrato con un reloj que dice que vuelve pronto.
    /// </summary>
    /// <param name="hover">Se está señalando: la campanilla se mece y brilla.</param>
    /// <param name="rung">Segundos desde que se ha tocado; negativo si no se ha tocado.</param>
    public static void TownAway(ImDrawListPtr dl, TownCam cam, Vector2 at, string id, MogLook look, float t, bool hover, float rung = -1)
    {
        // Después de sonar se recoge, para dejar sitio a quien llega.
        var size = rung < 0.75f ? 1 : 1 - ((rung - 0.75f) / 0.3f);
        if (size <= 0.02f)
            return;
        var v = new Vg(dl, cam.ToScreen(at), cam.Scale * size);
        var wood = Vg.Col(176, 112, 70);
        var dark = Vg.Darken(wood, 0.24f);
        var pom = MogPainter.PomColor(look.Pom, t);

        Craft.Shadow(v, 0, 1, 40, 7);

        // La peana, de dos escalones con filo dorado.
        Craft.Wood(v, -35, -8, 35, 1, dark, 2.6f, false, 1.7f);
        Craft.Wood(v, -30, -15, 30, -8, wood, 2.2f, false, 1.6f);
        v.Line(-32, -6.4f, 32, -6.4f, Craft.Gold, 1.3f);

        // El hueco de dentro, una telita en penumbra para que destaque lo dorado.
        var cloth = Vg.Mix(NeighborPainter.Colors(id).Wall, Vg.Col(66, 44, 84), 0.62f);
        v.Fan(new Vector2(0, -60), new Vector2[] { new(-22, -15), new(-22, -92), new(-16, -102), new(-6, -107), new(6, -107), new(16, -102), new(22, -92), new(22, -15) }, cloth, Craft.L, 1.5f);
        for (var i = 0; i < 5; i++)
        {
            var x = -17 + (i * 8.5f);
            v.Curve(x, -96, x + 1.6f, -60, x, -16, Vg.WithAlpha(i % 2 == 0 ? Vg.Lighten(cloth, 0.2f) : Vg.Darken(cloth, 0.35f), 0.55f), 2.6f);
        }

        for (var i = 0; i < 6; i++)
            v.Star(-16 + (Rnd(i, 311) * 32), -102 + (Rnd(i, 312) * 40), 1.3f + (Rnd(i, 313) * 1.2f), Vg.WithAlpha(Craft.Gold, 0.45f + (0.4f * MathF.Sin((t * 1.8f) + (i * 1.7f)))));

        // Las columnas torneadas.
        foreach (var s in new[] { -1, 1 })
        {
            var x = s * 26f;
            Craft.Wood(v, x - 4, -90, x + 4, -15, wood, 1.6f, true, 1.6f);
            v.Line(x - 2.2f, -80, x - 2.2f, -27, Vg.WithAlpha(Vg.Lighten(wood, 0.5f), 0.7f), 1.2f);
            foreach (var (y, w) in new[] { (-20f, 6.4f), (-52f, 5.2f), (-84f, 6.4f) })
            {
                Craft.Round(v, x - w, y - 2.6f, x + w, y + 2.6f, 2, Craft.Gold, Craft.L, 1.2f);
                v.Line(x - w + 2, y - 1, x + 1, y - 1, Vg.Lighten(Craft.Gold, 0.7f), 1);
            }
        }

        CallCrest(v, wood, look, pom, t);
        CallPortrait(v, id, look, wood, t);

        // La campanilla: se mece sola de vez en cuando; al señalarla, más, y al tocarla, a lo grande.
        var lazy = MathF.Max(0, MathF.Sin(t * 0.9f) - 0.8f) * 5;
        var swing = rung >= 0 ? MathF.Sin(rung * 26) * 0.55f * MathF.Max(0.15f, 1 - rung)
            : hover ? MathF.Sin(t * 9) * 0.24f
            : MathF.Sin(t * 13) * 0.12f * lazy;
        var shine = rung >= 0 ? 1 : hover ? 0.75f : 0.3f + (0.12f * MathF.Sin(t * 1.7f));
        v.Soft(0, -80, 27, 25, Vg.Col(255, 226, 130), shine * 0.6f, 0.1f);
        CallBell(v.At(new Vector2(0, -100), swing), pom, swing);

        // Las ondas del sonido y sus destellos.
        if (rung >= 0 || hover)
        {
            var k = rung >= 0 ? rung * 1.5f % 1 : t * 1.1f % 1;
            foreach (var s in new[] { -1, 1 })
            {
                for (var i = 0; i < 2; i++)
                {
                    var r = 35 + (i * 8) + (k * 7);
                    var mid = s < 0 ? MathF.PI : 0;
                    v.Arc(0, -78, r, r, mid - 0.34f, mid + 0.34f, Vg.Col(255, 232, 150, (int)(230 * (1 - k))), 2.4f);
                }
            }
        }

        var wink = MathF.Max(0, MathF.Sin((t * 1.9f) + 0.6f));
        v.Star(11, -88, 4.6f * wink, Vg.Col(255, 255, 255, 240), t * 0.7f);
        v.Star(-12, -72, 3 * MathF.Max(0, MathF.Sin((t * 1.9f) + 3)), Vg.Col(255, 252, 214, 230), -t * 0.5f);
    }

    /// <summary>El remate: un arco con orejas de moogle, alitas doradas, un corazón engastado y el pompón.</summary>
    private static void CallCrest(Vg v, uint wood, MogLook look, uint pom, float t)
    {
        var line = Craft.L;

        // Las alitas, a los lados.
        foreach (var s in new[] { -1, 1 })
        {
            var flap = MathF.Sin((t * 1.6f) + s) * 0.8f;
            v.Fan(new Vector2(s * 35, -98), Craft.Soft(new(s * 27, -92), new(s * 30, -104), new(s * 44, -112 + flap), new(s * 42, -103 + flap), new(s * 46, -101 + flap), new(s * 40, -95), new(s * 41, -91), new(s * 32, -88)), Craft.Gold, line, 1.5f);
            v.Curve(s * 31, -96, s * 36, -103, s * 41, -106 + flap, Vg.Darken(Craft.Gold, 0.3f), 1.1f);
            v.Curve(s * 32, -93, s * 37, -97, s * 41, -99 + flap, Vg.Darken(Craft.Gold, 0.3f), 1.1f);
        }

        // Las orejas, detrás del arco.
        foreach (var s in new[] { -1, 1 })
        {
            v.Fan(new Vector2(s * 17, -112), Craft.Soft(new(s * 8, -110), new(s * 12, -119), new(s * 21, -128), new(s * 25, -117), new(s * 26, -104)), Vg.Lighten(wood, 0.1f), line, 1.6f);
            v.Fan(new Vector2(s * 18.4f, -114), Craft.Soft(new(s * 14, -111), new(s * 16, -118), new(s * 20.4f, -122), new(s * 22, -115), new(s * 22, -108)), Vg.Col(246, 176, 172));
        }

        // El muelle y el pompón.
        var tip = new Vector2(MathF.Sin(t * 1.5f) * 1.6f, -126);
        v.Curve(0, -114, -2, -120, tip.X, tip.Y, line, 3.4f);
        v.Curve(0, -114, -2, -120, tip.X, tip.Y, Craft.Gold, 1.7f);
        MogPainter.Fuzz(v, tip.X, tip.Y - 2, 5, 5, 9, 1.8f, 0.3f + (MathF.Sin(t) * 0.05f), pom, line, 1.3f);
        v.Ellipse(tip.X - 1.8f, tip.Y - 4.2f, 2, 1.4f, Vg.WithAlpha(Vg.Lighten(pom, 0.7f), 0.85f));

        // El arco tallado: por fuera sube en curva y por dentro deja hueco a la campanilla.
        var outer = new Vector2[13];
        var inner = new Vector2[13];
        for (var i = 0; i < 13; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.PI * (1 + (i / 12f)));
            outer[i] = new Vector2(cos * 33, -90 + (sin * 25));
            inner[i] = new Vector2(cos * 22, -88 + (sin * 15));
        }

        for (var i = 0; i < 12; i++)
            v.Poly(new[] { outer[i], outer[i + 1], inner[i + 1], inner[i] }, Vg.Lighten(wood, 0.05f + (0.12f * MathF.Sin(i / 12f * MathF.PI))));
        var rim = new Vector2[26];
        for (var i = 0; i < 13; i++)
            (rim[i], rim[25 - i]) = (outer[i], inner[i]);
        v.Outline(rim, line, 1.7f);
        for (var i = 1; i < 12; i++)
        {
            var (a, b) = (Vector2.Lerp(outer[i - 1], inner[i - 1], 0.24f), Vector2.Lerp(outer[i], inner[i], 0.24f));
            v.Line(a.X, a.Y, b.X, b.Y, Craft.Gold, 1.5f);
            (a, b) = (Vector2.Lerp(outer[i - 1], inner[i - 1], 0.78f), Vector2.Lerp(outer[i], inner[i], 0.78f));
            v.Line(a.X, a.Y, b.X, b.Y, Vg.Darken(wood, 0.3f), 1);
        }

        foreach (var s in new[] { -1, 1 })
        {
            Craft.Knob(v, s * 29.6f, -91, 3.4f);
            Craft.Knob(v, s * 17.4f, -107.6f, 1.7f);
        }

        // El corazón, engastado en su chapa.
        v.Circle(0, -110, 7, Craft.Gold, line, 1.5f);
        v.Circle(0, -110, 5.2f, Vg.Darken(Craft.Gold, 0.24f));
        v.Heart(0, -110.4f, 3.9f, Vg.Col(214, 58, 84));
        v.Ellipse(-1.6f, -112, 1.3f, 0.9f, Vg.Col(255, 214, 220));
    }

    /// <summary>La campanilla, colgada del origen, con su lazo y el cordón para tirar.</summary>
    private static void CallBell(Vg v, uint pom, float swing)
    {
        var (gold, line) = (Craft.Gold, Craft.L);
        var deep = Vg.Darken(gold, 0.3f);
        v.Circle(0, 0, 3, 0, line, 2.8f);
        v.Circle(0, 0, 3, 0, gold, 1.3f);

        // El cordón y la borla, que van con retraso.
        var lag = -swing * 9;
        v.Curve(0, 28, lag * 0.4f, 33, lag, 37, line, 3.2f);
        v.Curve(0, 28, lag * 0.4f, 33, lag, 37, Vg.Lighten(pom, 0.2f), 1.7f);

        // El badajo asoma por debajo.
        v.Circle(-swing * 7, 31, 3.6f, deep, line, 1.3f);
        v.Circle((-swing * 7) - 1, 30, 1.1f, Vg.Lighten(gold, 0.6f));

        var body = Craft.Soft(new(-4, 3.4f), new(4, 3.4f), new(9.4f, 8), new(11.4f, 17), new(14, 24), new(17.6f, 28), new(-17.6f, 28), new(-14, 24), new(-11.4f, 17), new(-9.4f, 8));
        v.Fan(new Vector2(0, 17), body, gold, line, 1.8f);

        // Sombra a la derecha, brillo a la izquierda y las cenefas.
        v.Fan(new Vector2(9, 18), Craft.Soft(new(5.4f, 5.4f), new(8.6f, 9), new(10.4f, 17), new(12.8f, 24), new(7.4f, 25), new(7.6f, 15)), Vg.WithAlpha(Vg.Col(196, 116, 44), 0.5f));
        v.Curve(-6, 7.4f, -8, 14, -10, 23, Vg.Lighten(gold, 0.8f), 2.8f);
        v.Curve(-2.6f, 6.4f, -3.6f, 9, -4, 12, Vg.WithAlpha(Craft.White, 0.75f), 1.4f);
        v.Curve(-9.6f, 10, 0, 13, 9.6f, 10, Vg.WithAlpha(deep, 0.9f), 1.2f);
        v.Curve(-12.6f, 22, 0, 25.6f, 12.6f, 22, Vg.WithAlpha(deep, 0.9f), 1.4f);
        v.Curve(-12.6f, 23.2f, 0, 26.8f, 12.6f, 23.2f, Vg.WithAlpha(Vg.Lighten(gold, 0.7f), 0.8f), 0.9f);

        // Un pomponcito grabado.
        v.Heart(0, 17.6f, 3.6f, deep);
        v.Heart(-0.5f, 17, 2.9f, Vg.Lighten(gold, 0.3f));

        // La boca, con su borde grueso.
        Craft.Round(v, -18.6f, 26, 18.6f, 30, 2, Vg.Darken(gold, 0.08f), line, 1.5f);
        v.Line(-15.6f, 27.2f, 4, 27.2f, Vg.Lighten(gold, 0.75f), 1.1f);

        // El lazo.
        var silk = Vg.Darken(pom, 0.04f);
        foreach (var s in new[] { -1, 1 })
        {
            v.Fan(new Vector2(s * 4, 8), Craft.Soft(new(s * 0.6f, 4), new(s * 6, 9), new(s * 7.4f, 14), new(s * 3.4f, 12.4f)), Vg.Darken(silk, 0.16f), line, 1.1f);
            v.Fan(new Vector2(s * 6, 2.6f), Craft.Soft(new(s * 0.8f, 3), new(s * 6, -2.4f), new(s * 11, 0), new(s * 10.4f, 6), new(s * 5.4f, 6.4f)), silk, line, 1.3f);
            v.Curve(s * 2.4f, 3, s * 5, 2.4f, s * 7.4f, 1.8f, Vg.Darken(silk, 0.34f), 1.1f);
        }

        Craft.Round(v, -2.6f, 0.4f, 2.6f, 5.6f, 2, Vg.Lighten(silk, 0.12f), line, 1.2f);

        var end = new Vector2(lag, 38);
        v.Fan(end + new Vector2(0, 3), new Vector2[] { end + new Vector2(-1.8f, 0), end + new Vector2(1.8f, 0), end + new Vector2(3.4f, 7), end + new Vector2(0, 8), end + new Vector2(-3.4f, 7) }, pom, line, 1.1f);
        v.Line(end.X - 1.9f, end.Y + 1.7f, end.X + 1.9f, end.Y + 1.7f, gold, 1.3f);
    }

    /// <summary>El retrato del dueño en su marco, con un relojito que dice que vuelve pronto.</summary>
    private static void CallPortrait(Vg v, string id, MogLook look, uint wood, float t)
    {
        const float x0 = -18, x1 = 18, y0 = -53, y1 = -19;
        var wall = NeighborPainter.Colors(id).Wall;
        Craft.Round(v, x0 - 3.4f, y0 - 3.4f, x1 + 3.4f, y1 + 3.4f, 4, Vg.Darken(Craft.Gold, 0.06f), Craft.L, 1.6f);
        Craft.Round(v, x0, y0, x1, y1, 1.6f, Vg.Lighten(wall, 0.14f), Craft.L, 1.2f);
        v.Soft(0, (y0 + y1) / 2, 16, 15, Vg.Lighten(wall, 0.5f), 0.7f);

        var (a, b) = (v.P(x0 + 0.6f, y0 + 0.6f), v.P(x1 - 0.6f, y1 - 0.6f));
        v.Dl.PushClipRect(a, b, true);
        var pose = MogPose.Neutral;
        pose.Eyes = Eyes.Happy;
        pose.Mouth = Mouth.Smile;
        MogPainter.Draw(v.At(new Vector2(0, y1 + 14), MathF.Sin(t * 0.9f) * 0.03f, 0.52f), look, pose, t);
        v.Dl.PopClipRect();

        v.Outline(new Vector2[] { new(x0 - 1.8f, y0 - 1.8f), new(x1 + 1.8f, y0 - 1.8f), new(x1 + 1.8f, y1 + 1.8f), new(x0 - 1.8f, y1 + 1.8f) }, Vg.WithAlpha(Vg.Lighten(Craft.Gold, 0.7f), 0.9f), 0.9f);
        foreach (var x in new[] { x0 - 1.6f, x1 + 1.6f })
            Craft.Knob(v, x, y0 - 1.6f, 2);

        // El reloj, en la columna, con las agujas en marcha.
        var c = new Vector2(-26, -58);
        v.Circle(c.X, c.Y, 8, Craft.Gold, Craft.L, 1.4f);
        v.Circle(c.X, c.Y, 6.2f, Craft.Linen, Vg.Darken(wood, 0.2f), 0.9f);
        for (var i = 0; i < 4; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.PI / 2);
            v.Circle(c.X + (cos * 4.9f), c.Y + (sin * 4.9f), 0.6f, Vg.Darken(wood, 0.4f));
        }

        var (ms, mc) = MathF.SinCos((t * 0.7f) - 1.57f);
        var (hs, hc) = MathF.SinCos((t * 0.058f) - 0.6f);
        v.Line(c.X, c.Y, c.X + (hc * 2.9f), c.Y + (hs * 2.9f), Craft.L, 1.5f);
        v.Line(c.X, c.Y, c.X + (mc * 4.2f), c.Y + (ms * 4.2f), Vg.Col(214, 74, 84), 1.2f);
        v.Circle(c.X, c.Y, 1, Craft.L);
    }
}
