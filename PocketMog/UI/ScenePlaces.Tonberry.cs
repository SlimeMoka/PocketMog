using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// La guarida del tomberi: pared de piedra con hornacinas y velas, farolillos, suelo de tablas, un póster con un corazón
/// y el nombre «Neki», y un tomberi chiquito que pasea por el fondo con su farol (y de vez en cuando dice algo).
/// </summary>
public static partial class ScenePainter
{
    public const string TonberryBg = "bg_tonberry";

    /// <summary>Lo que tarda el tomberi en ir y volver (con sus paradas), en segundos.</summary>
    private const float TonberryCycle = 76;

    /// <summary>Dónde está el tomberi (en unidades de escena), hacia dónde mira y si está andando.</summary>
    private static (float X, float Dir, bool Walking) TonberryState(float t, float w)
    {
        var a = w * 0.16f;
        // Sin llegar al mueble de la esquina de delante.
        var b = MathF.Max(a + 40, MathF.Min(w * 0.58f, (w * 0.84f) - 75));
        var k = ((t % TonberryCycle) + TonberryCycle) % TonberryCycle;
        // 0-26 s va a la derecha, 26-38 se para y mira, 38-64 vuelve, 64-76 se para otra vez.
        if (k < 26)
            return (a + ((b - a) * Smooth(k / 26)), 1, true);
        if (k < 38)
            return (b, k < 32 ? 1 : -1, false);
        if (k < 64)
            return (b - ((b - a) * Smooth((k - 38) / 26)), -1, true);
        return (a, k < 70 ? -1 : 1, false);
    }

    private static float Smooth(float x) => x * x * (3 - (2 * x));

    /// <summary>Dónde tiene la cabeza el tomberi, en coordenadas de pantalla (para su bocadillo).</summary>
    public static Vector2 TonberryHead(Vector2 min, Vector2 max, float t)
    {
        var s = (max.Y - min.Y) / H;
        var w = (max.X - min.X) / s;
        var (x, _, _) = TonberryState(t, w);
        return min + (new Vector2(x, TonberryFeet - (48 * TonberryScale)) * s);
    }

    /// <summary>Centro del cuerpo del tomberi y su radio, en pantalla (para pulsarlo).</summary>
    public static (Vector2 Center, float Radius) TonberryBody(Vector2 min, Vector2 max, float t)
    {
        var s = (max.Y - min.Y) / H;
        var w = (max.X - min.X) / s;
        var (x, _, _) = TonberryState(t, w);
        return (min + (new Vector2(x, TonberryFeet - (28 * TonberryScale)) * s), 26 * TonberryScale * s);
    }

    private const float TonberryScale = 0.8f;

    /// <summary>
    /// Por dónde anda: abajo del todo, en la parte delantera de la habitación, por delante de todos los muebles
    /// (el de más adelante se apoya en F + 76) y por debajo de los pies del moogle (F + 40), para no taparlo.
    /// </summary>
    private const float TonberryFeet = H - 5;

    /// <summary>Si hay muebles, el tomberi se dibuja entre ellos según su profundidad (lo pone <see cref="Background"/> y lo usa <see cref="Furniture"/>).</summary>
    private static (Vector2 Min, Vector2 Max, float T)? tonberryPending;

    /// <summary>Dibuja al tomberi andando (con su farol), ya en su sitio de la escena.</summary>
    private static void DrawTonberryWalker(ImDrawListPtr dl, Vector2 min, Vector2 max, float t)
    {
        var c = new Ctx(dl, min, max, t, Hour);
        var (tx, dir, walking) = TonberryState(t, c.W);
        Tonberry(c, tx, TonberryFeet, dir, walking);
    }

    /// <summary>Altura en pantalla de los pies del tomberi (para ordenarlo con los muebles).</summary>
    private static float TonberryFeetY(Vector2 min, Vector2 max) => min.Y + ((max.Y - min.Y) * (TonberryFeet / H));

    private static void DrawTonberryDen(Ctx c)
    {
        var v = c.Vg;
        var w = c.W;

        // Pared de bloques de piedra, con algo de musgo.
        c.Grad(0, F, Vg.Col(62, 66, 74), Vg.Col(48, 50, 58));
        var row = 0;
        for (var y = 0f; y < F; y += 22, row++)
        {
            v.Line(0, y, w, y, Vg.Col(34, 36, 42), 1.6f);
            for (var x = (row % 2) * 24f; x < w; x += 48)
            {
                v.Line(x, y, x, Math.Min(F, y + 22), Vg.Col(34, 36, 42), 1.6f);
                if (((int)x + row * 7) % 5 == 0)
                    v.Rect(x + 3, y + 3, x + 45, Math.Min(F - 1, y + 19), Vg.Col(255, 255, 255, 8));
            }
        }

        for (var i = 0; i < 7; i++)
        {
            var mx = (i * 97 % (int)w) + 10;
            var my = 30 + (i * 53 % (int)(F - 60));
            v.Ellipse(mx, my, 8 + (i % 3 * 3), 3, Vg.Col(90, 130, 80, 120));
        }

        // Dos hornacinas con velas.
        foreach (var hx in new[] { w * 0.09f, w * 0.44f })
        {
            v.Ellipse(hx, 70, 16, 16, Vg.Col(30, 30, 36));
            v.Rect(hx - 16, 70, hx + 16, 100, Vg.Col(30, 30, 36));
            v.Rect(hx - 19, 100, hx + 19, 105, Vg.Col(90, 92, 100), Vg.Col(40, 40, 46), 1);
            for (var k = -1; k <= 1; k += 2)
            {
                var cx = hx + (k * 6);
                var h = k < 0 ? 16 : 11;
                v.Rect(cx - 3, 100 - h, cx + 3, 100, Vg.Col(240, 232, 210), Vg.Col(170, 160, 140), 0.8f);
                var flick = MathF.Sin((c.T * 8) + hx + k) * 0.8f;
                v.Ellipse(cx, 100 - h - 4, 2.2f, 3.6f + flick, Vg.Col(255, 200, 90));
                v.Ellipse(cx, 100 - h - 3.5f, 1, 2, Vg.Col(255, 250, 220));
                c.Light(cx, 100 - h - 4, 4, Vg.Col(255, 180, 80));
            }
        }

        // Farolillos colgando del techo.
        foreach (var lx in new[] { w * 0.27f, w * 0.88f })
        {
            var sway = MathF.Sin((c.T * 1.3f) + lx) * 2;
            v.Line(lx, 0, lx + sway, 34, Vg.Col(30, 28, 26), 1.4f);
            v.Rect(lx + sway - 8, 34, lx + sway + 8, 52, Vg.Col(255, 196, 100, 235), Vg.Col(60, 45, 30), 1.6f);
            v.Rect(lx + sway - 10, 31, lx + sway + 10, 35, Vg.Col(60, 45, 30));
            v.Rect(lx + sway - 6, 52, lx + sway + 6, 55, Vg.Col(60, 45, 30));
            v.Ellipse(lx + sway, 44, 3, 5, Vg.Col(255, 240, 190));
            c.Light(lx + sway, 44, 9, Vg.Col(255, 180, 90));
        }

        // El póster: papel claro con chinchetas, un corazón grande y «Neki».
        NekiPoster(c, w * 0.7f, 52);

        // Suelo de tablas oscuras y una alfombrilla redonda.
        Planks(c, Vg.Col(96, 70, 50), Vg.Col(70, 50, 36), 28);
        v.Ellipse(w * 0.5f, F + 40, 70, 14, Vg.Col(120, 50, 60), Vg.Col(80, 30, 40), 1.5f);
        v.Ellipse(w * 0.5f, F + 40, 56, 10, 0, Vg.Col(200, 150, 90, 160), 1.2f);

        // El tomberi lo dibuja Background (sin muebles) o Furniture (entre ellos, por profundidad).
    }

    /// <summary>
    /// Con la luz apagada (el moogle duerme) la habitación se oscurece: la lucecita del farol del tomberi se vuelve a pintar
    /// encima, igual que de noche, para que siga brillando en la oscuridad.
    /// </summary>
    public static void LanternsInTheDark(ImDrawListPtr dl, float time)
    {
        var col = Vg.Col(255, 190, 100);
        foreach (var (lamp, _, s) in Lanterns)
        {
            var r = 7 * s;
            var flick = 0.9f + (0.1f * MathF.Sin((time * 7) + lamp.X));
            dl.AddCircleFilled(lamp, r * 3f, Vg.WithAlpha(col, 0.12f * flick), 20);
            dl.AddCircleFilled(lamp, r * 1.8f, Vg.WithAlpha(col, 0.25f * flick), 16);
            dl.AddCircleFilled(lamp, r, col, 12);
        }
    }

    private static void NekiPoster(Ctx c, float cx, float top)
    {
        var v = c.Vg;
        var pw = 64f;
        var ph = 82f;
        var x0 = cx - (pw / 2);
        v.Rect(x0 + 2, top + 3, x0 + pw + 2, top + ph + 3, Vg.Col(0, 0, 0, 70));
        v.Rect(x0, top, x0 + pw, top + ph, Vg.Col(250, 238, 222), Vg.Col(190, 160, 130), 1.4f);
        v.Rect(x0 + 4, top + 4, x0 + pw - 4, top + ph - 4, 0, Vg.Col(235, 150, 170), 1.2f);

        // Corazón que late un poco, con brillo.
        var beat = 1 + (MathF.Max(0, MathF.Sin(c.T * 3)) * 0.06f);
        v.Heart(cx, top + 32, 19 * beat, Vg.Col(225, 60, 90));
        v.Heart(cx - 5, top + 26, 5 * beat, Vg.Col(255, 170, 190));

        // «Neki» centrado debajo.
        var size = 17f;
        var tw = ImGui.CalcTextSize("Neki").X * (size / ImGui.GetFontSize());
        v.Text(cx - (tw / 2) + 0.8f, top + 56.8f, "Neki", Vg.Col(120, 30, 50, 120), size);
        v.Text(cx - (tw / 2), top + 56, "Neki", Vg.Col(200, 40, 75), size);

        // Chinchetas.
        foreach (var px in new[] { x0 + 6, x0 + pw - 6 })
        {
            v.Circle(px, top + 5, 2.6f, Vg.Col(230, 70, 80), Vg.Col(120, 30, 40), 0.8f);
            v.Circle(px - 0.8f, top + 4.2f, 0.8f, Vg.Col(255, 210, 210));
        }
    }

    /// <summary>
    /// Un tomberi chiquito: túnica marrón con capucha, carita verde con ojos amarillos que parpadean,
    /// patitas y colita verdes y su farol encendido. <paramref name="dir"/>: 1 mira a la derecha, -1 a la izquierda.
    /// </summary>
    private static void Tonberry(Ctx c, float x, float floor, float dir, bool walking)
    {
        var v = c.Vg;
        v.Origin = c.P(x, floor);
        v.Scale = c.S * TonberryScale;
        var t = c.T;
        var step = walking ? MathF.Sin(t * 7) : 0;
        var bob = walking ? MathF.Abs(MathF.Sin(t * 7)) * 1.4f : MathF.Sin(t * 1.5f) * 0.4f;
        var line = Vg.Col(60, 40, 28);
        var robe = Vg.Col(150, 108, 70);
        var robeDark = Vg.Col(120, 84, 54);
        var skin = Vg.Col(120, 178, 104);
        var skinDark = Vg.Col(84, 136, 76);
        float X(float px) => px * dir;

        v.Ellipse(0, 0, 15, 3, Vg.Col(0, 0, 0, 70));

        // Colita detrás.
        v.Curve(X(-10), -6, X(-20), -6 - bob, X(-22), -12 - bob, skin, 4);
        v.Circle(X(-22), -12 - bob, 2, skin);

        // Patitas (se alternan al andar).
        v.Ellipse(X(-5) + (step * 1.5f), -1.5f, 5, 2.6f, skin, skinDark, 1);
        v.Ellipse(X(5) - (step * 1.5f), -1.5f, 5, 2.6f, skin, skinDark, 1);

        // Túnica.
        var y0 = -bob;
        v.Poly(new Vector2[] { new(-14, -3 + y0), new(14, -3 + y0), new(10, -28 + y0), new(-10, -28 + y0) }, robe, line, 1.3f);
        v.Line(X(3), -26 + y0, X(4), -4 + y0, robeDark, 1.2f);
        v.Rect(-13, -12 + y0, 13, -9 + y0, robeDark);

        // Capucha y cara.
        v.Ellipse(0, -36 + y0, 15, 14, robe, line, 1.3f);
        v.Tri(X(-6), -48 + y0, X(4), -48 + y0, X(-9), -56 + y0, robe, line, 1.1f);
        v.Ellipse(X(3), -34 + y0, 10.5f, 9.5f, skin, skinDark, 1);
        v.Ellipse(X(3), -29 + y0, 7, 3, Vg.Col(255, 255, 255, 25));

        // Ojos grandes y amarillos (parpadean de vez en cuando).
        var blink = (t % 4.3f) < 0.14f;
        foreach (var ex in new[] { -1.5f, 7.5f })
        {
            if (blink)
            {
                v.Line(X(ex) - 2.6f, -35 + y0, X(ex) + 2.6f, -35 + y0, Vg.Col(60, 70, 40), 1.4f);
            }
            else
            {
                v.Circle(X(ex), -35 + y0, 3.1f, Vg.Col(255, 222, 80), Vg.Col(150, 110, 30), 0.8f);
                v.Circle(X(ex + 0.8f), -35 + y0, 1.3f, Vg.Col(50, 40, 30));
                v.Circle(X(ex + 0.2f), -36.2f + y0, 0.7f, Vg.Col(255, 255, 255));
            }
        }

        v.Circle(X(3), -30.5f + y0, 0.9f, skinDark);

        // Bracito y farol delante, que se balancea.
        var hand = new Vector2(X(12), -16 + y0);
        v.Circle(hand.X, hand.Y, 2.8f, skin, skinDark, 0.8f);
        var swing = MathF.Sin(t * (walking ? 7 : 1.6f)) * (walking ? 3 : 1);
        var lamp = hand + new Vector2(X(3) + swing, 9);
        v.Line(hand.X, hand.Y + 1, lamp.X, lamp.Y - 5, Vg.Col(70, 60, 50), 1.2f);
        v.Rect(lamp.X - 4.5f, lamp.Y - 5, lamp.X + 4.5f, lamp.Y + 5, Vg.Col(255, 205, 110, 235), Vg.Col(70, 55, 40), 1.2f);
        v.Rect(lamp.X - 5.5f, lamp.Y - 6.5f, lamp.X + 5.5f, lamp.Y - 4.5f, Vg.Col(70, 55, 40));
        var flick = MathF.Sin(t * 11) * 0.5f;
        v.Ellipse(lamp.X, lamp.Y + 0.5f, 1.6f, 2.6f + flick, Vg.Col(255, 245, 200));
        Lights.Add((v.P(lamp.X, lamp.Y), 7 * v.Scale, Vg.Col(255, 190, 100)));
        Lanterns.Add((v.P(lamp.X, lamp.Y), v.P(lamp.X, 0), v.Scale));
    }
}
