using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// La guarida del tomberi: pared de piedra con hornacinas y velas, farolillos, suelo de tablas, un póster con un corazón
/// y el nombre «Neki», y un tomberi chiquito que pasea por el fondo con su farol (y de vez en cuando dice algo).
/// </summary>
public static partial class ScenePainter
{
    public const string TonberryBg = "bg_tonberry";

    /// <summary>Lo que tarda el tomberi en cruzar la habitación de siempre, en segundos.</summary>
    private const float TonberryWalk = 26;

    /// <summary>Dónde está el tomberi (en unidades de escena), hacia dónde mira y si está andando.</summary>
    private static (float X, float Dir, bool Walking) TonberryState(float t, float w)
    {
        // Sin llegar al mueble de la esquina de delante; con muebles, por el hueco libre (ver FreePath).
        var (a, b) = tonberryPath ?? (w * 0.16f, MathF.Max((w * 0.16f) + 40, MathF.Min(w * 0.58f, (w * 0.84f) - 75)));
        // Va, se para 12 s y mira, vuelve y se para otra vez. En un paseo más largo tarda más, para no ir corriendo.
        var walk = MathF.Max(TonberryWalk, (b - a) / 9.5f);
        var cycle = (walk + 12) * 2;
        var k = ((t % cycle) + cycle) % cycle;
        if (k < walk)
            return (a + ((b - a) * Smooth(k / walk)), 1, true);
        k -= walk;
        if (k < 12)
            return (b, k < 6 ? 1 : -1, false);
        k -= 12;
        if (k < walk)
            return (b - ((b - a) * Smooth(k / walk)), -1, true);
        k -= walk;
        return (a, k < 6 ? -1 : 1, false);
    }

    /// <summary>Por dónde puede pasear con los muebles que hay (de qué x a qué x, en unidades). Null: el paseo de siempre.</summary>
    private static (float A, float B)? tonberryPath;

    /// <summary>
    /// El hueco libre más ancho de la parte de delante, para que el tomberi no se cruce con ningún mueble: cuentan los que
    /// llegan a la altura por la que anda (la alfombra no, que es plana y la pisa).
    /// </summary>
    private static (float A, float B) FreePath(Vector2 min, Vector2 max, List<(Slot Slot, string Id, Vector2 At, bool Moved)> layout)
    {
        const float body = 26;
        var s = (max.Y - min.Y) / H;
        var w = (max.X - min.X) / s;
        var top = TonberryFeet - (58 * TonberryScale);
        var busy = new List<(float From, float To)>();
        foreach (var (slot, _, at, _) in layout)
        {
            if (FurnitureSpots.Base(slot) == Slot.Rug)
                continue;
            var (low, high) = Bounds(slot);
            var pos = (at - min) / s;
            if (pos.Y + high.Y > top)
                busy.Add((pos.X + low.X - body, pos.X + high.X + body));
        }

        // Los huecos entre muebles, de izquierda a derecha.
        var best = (A: body, B: body);
        var from = body;
        foreach (var (left, right) in busy.OrderBy(b => b.From))
        {
            if (left - from > best.B - best.A)
                best = (from, left);
            from = MathF.Max(from, right);
        }

        if (w - body - from > best.B - best.A)
            best = (from, w - body);
        return best;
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
        SealLights(dl);
        for (var i = 0; i < Lanterns.Count; i++)
            Lanterns[i] = Lanterns[i] with { From = dl.IdxBuffer.Size };
    }

    /// <summary>Altura en pantalla de los pies del tomberi (para ordenarlo con los muebles).</summary>
    private static float TonberryFeetY(Vector2 min, Vector2 max) => min.Y + ((max.Y - min.Y) * (TonberryFeet / H));

    private static void DrawTonberryDen(Ctx c)
    {
        var v = c.Vg;
        var w = c.W;

        // Pared de sillares, cada uno de su tono, con grietas y musgo en las juntas.
        var stone = Vg.Col(92, 98, 112);
        c.Band(0, F, Vg.Col(42, 44, 56));
        var row = 0;
        for (var y = -2f; y < F; y += 23, row++)
        {
            var n = 0;
            for (var x = (row % 2) * -25f; x < w; x += 50, n++)
            {
                var k = Rnd((row * 31) + n, 471);
                var tone = Vg.Mix(Vg.Darken(stone, k * 0.24f), Vg.Col(98, 90, 118), Rnd((row * 31) + n, 472) * 0.4f);
                Craft.Round(v, x + 1, y + 1, x + 49, MathF.Min(F, y + 22), 3, tone);
                v.Line(x + 4, y + 2.6f, x + 45, y + 2.6f, Vg.WithAlpha(Vg.Lighten(tone, 0.4f), 0.7f), 1.3f);
                v.Line(x + 4, y + 20.6f, x + 46, y + 20.6f, Vg.WithAlpha(Vg.Darken(tone, 0.4f), 0.8f), 1.6f);
                if (!Fine(c))
                    continue;
                if (k > 0.72f)
                    v.Outline(new Vector2[] { new(x + 12, y + 3), new(x + 16, y + 9), new(x + 13, y + 13), new(x + 18, y + 19) }, Vg.Col(44, 44, 58, 200), 1.1f, false);
                else if (k < 0.2f)
                {
                    for (var i = 0; i < 6; i++)
                        v.Ellipse(x + 6 + (i * 7), y + 21, 5, 2.2f + (Rnd(i, row) * 1.6f), i % 2 == 0 ? Vg.Col(112, 152, 98, 220) : Vg.Col(90, 132, 88, 220));
                }
            }
        }

        WallShade(c, 0.9f);

        // Hornacinas con velas (y en la casa ancha otra con libros viejos y una calabacita).
        foreach (var hx in new[] { w * 0.09f, w * 0.44f })
        {
            StoneNook(c, hx, 17);
            foreach (var (k, h) in new[] { (-7f, 17f), (6f, 11f) })
            {
                var at = Craft.Candle(v, hx + k, 100, 3.4f, h, c.T, hx + k);
                AddLight(v.P(at), 4 * v.Scale, Vg.Col(255, 180, 80));
            }
        }

        if (c.Wide)
        {
            var hx = w - 58;
            StoneNook(c, hx, 24);
            for (var i = 0; i < 3; i++)
                Craft.Block(v, hx - 19 + (i * 7.4f), 77 - (i % 2 * 4), hx - 12.4f + (i * 7.4f), 100, 1, Vg.Hsv(0.02f + (i * 0.28f), 0.4f, 0.7f), 1.1f);
            for (var i = -1; i <= 1; i++)
                Orb(v, hx + 12 + (i * 4.4f), 92.6f, 6, 7.4f, Vg.Col(240, 150, 70), 1.1f);
            v.Curve(hx + 12, 86, hx + 12, 82, hx + 15, 80, Vg.Col(96, 134, 74), 2.4f);
            foreach (var s in new[] { -1, 1 })
                v.Tri(hx + 12 + (s * 5.4f), 92, hx + 12 + (s * 1.6f), 92, hx + 12 + (s * 3.4f), 88.6f, Vg.Col(255, 230, 130));
            v.Curve(hx + 7, 95, hx + 12, 99, hx + 17, 95, Vg.Col(255, 230, 130), 1.6f);
            c.Light(hx + 12, 93, 3, Vg.Col(255, 200, 90));
        }

        // Farolillos colgando del techo.
        foreach (var lx in new[] { w * 0.27f, w * 0.88f })
            Lantern(c, lx, 42);

        // El póster: papel claro con chinchetas, un corazón grande y «Neki».
        // (En la casa ancha, entre los dos huecos de pared.)
        NekiPoster(c, c.Wide ? 352 : w * 0.7f, 52);

        // Suelo de tablas oscuras y una alfombrilla redonda.
        Skirting(c, Vg.Col(118, 84, 66), 9);
        Planks(c, Vg.Col(132, 96, 72), Vg.Col(82, 58, 46), 29);
        Craft.Rug(Stand(c, w * 0.5f, F + 40), 70, 14, Vg.Col(156, 70, 82), Vg.Col(236, 190, 120));

        // El tomberi lo dibuja Background (sin muebles) o Furniture (entre ellos, por profundidad).
    }

    /// <summary>Hueco en arco en el muro, con dovelas y repisa.</summary>
    private static void StoneNook(Ctx c, float x, float r)
    {
        var v = c.Vg;
        var stone = Vg.Col(134, 138, 152);
        var line = Vg.Col(36, 34, 46);
        v.Ellipse(x, 70, r + 6, r + 6, stone, line, 1.4f);
        v.Rect(x - r - 6, 70, x + r + 6, 101, stone);
        v.Line(x - r - 6, 70, x - r - 6, 101, line, 1.4f);
        v.Line(x + r + 6, 70, x + r + 6, 101, line, 1.4f);
        for (var i = 1; i < 7; i++)
        {
            var (s, k) = MathF.SinCos(MathF.PI + (i * MathF.PI / 7));
            v.Line(x + (k * r), 70 + (s * r), x + (k * (r + 6)), 70 + (s * (r + 6)), line, 1);
        }

        foreach (var s in new[] { -1, 1 })
            v.Line(x + (s * r), 85, x + (s * (r + 6)), 85, line, 1);
        v.Ellipse(x, 70, r, r, Vg.Col(44, 40, 54), line, 1.2f);
        v.Rect(x - r, 70, x + r, 101, Vg.Col(44, 40, 54));
        v.Ellipse(x, 92, r * 0.9f, 15, Vg.Col(255, 180, 90, 46));
        Craft.Block(v, x - r - 9, 100, x + r + 9, 107, 1.6f, Vg.Lighten(stone, 0.1f), 1.4f);
    }

    /// <summary>
    /// Con la luz apagada (el moogle duerme) la habitación se oscurece: la lucecita del farol del tomberi se vuelve a pintar
    /// encima, igual que de noche, para que siga brillando en la oscuridad.
    /// </summary>
    public static void LanternsInTheDark(ImDrawListPtr dl, float time)
    {
        var seen = Visible(dl, Lanterns);
        for (var i = 0; i < Lanterns.Count; i++)
        {
            if (seen[i] > 0)
                PaintLight(dl, Lanterns[i], 1, seen[i], time);
        }
    }

    private static void NekiPoster(Ctx c, float cx, float top)
    {
        var v = c.Vg;
        const float pw = 64;
        const float ph = 82;
        var x0 = cx - (pw / 2);

        // Papel con las puntas dobladas y una cenefa de corazoncitos.
        var paper = Vg.Col(255, 244, 230);
        v.Rect(x0 + 2, top + 4, x0 + pw + 3, top + ph + 4, Vg.Col(0, 0, 0, 80));
        v.Fan(new Vector2(cx, top + 40), new Vector2[] { new(x0, top + 1), new(cx, top), new(x0 + pw, top + 1), new(x0 + pw - 0.6f, top + (ph * 0.5f)), new(x0 + pw, top + ph - 9), new(x0 + pw - 9, top + ph), new(cx, top + ph - 0.8f), new(x0, top + ph), new(x0 + 0.6f, top + (ph * 0.5f)) }, paper, Vg.Col(150, 116, 106), 1.4f);
        v.Tri(x0 + pw, top + ph - 9, x0 + pw - 9, top + ph, x0 + pw - 9, top + ph - 9, Vg.Col(232, 208, 190), Vg.Col(150, 116, 106), 1);
        Craft.Round(v, x0 + 4.4f, top + 4.4f, x0 + pw - 4.4f, top + ph - 5.4f, 3, 0, Vg.Col(240, 158, 176), 1.4f);
        foreach (var (hx, hy) in new[] { (12f, 20f), (53f, 24f), (11f, 48f), (54f, 50f) })
            v.Heart(x0 + hx, top + hy, 2.6f, Vg.Col(250, 190, 204));

        // Corazón que late un poco, con brillo.
        var beat = 1 + (MathF.Max(0, MathF.Sin(c.T * 3)) * 0.06f);
        v.Heart(cx, top + 32, 20.6f * beat, Vg.Col(150, 30, 62));
        v.Heart(cx, top + 32, 19 * beat, Vg.Col(206, 48, 82));
        v.Heart(cx - 1, top + 30.6f, 16 * beat, Vg.Col(236, 76, 106));
        v.Ellipse(cx - 7, top + 24.4f, 4.6f * beat, 3.2f * beat, Vg.Col(255, 196, 208));
        v.Circle(cx - 1.6f, top + 21.6f, 1.3f, Vg.Col(255, 226, 232));

        // «Neki» centrado debajo.
        const float size = 17;
        var tw = ImGui.CalcTextSize("Neki").X * (size / ImGui.GetFontSize());
        v.Text(cx - (tw / 2) + 0.8f, top + 56.8f, "Neki", Vg.Col(120, 30, 50, 120), size);
        v.Text(cx - (tw / 2), top + 56, "Neki", Vg.Col(200, 40, 75), size);

        // Chinchetas.
        foreach (var px in new[] { x0 + 6, x0 + pw - 6 })
            Orb(v, px, top + 5, 3, 3, Vg.Col(236, 84, 92), 1);
    }

    /// <summary>El tomberi en su sitio de la escena, con la luz de su farol. <paramref name="dir"/>: 1 mira a la derecha, -1 a la izquierda.</summary>
    private static void Tonberry(Ctx c, float x, float floor, float dir, bool walking)
    {
        var v = c.Vg;
        v.Origin = c.P(x, floor);
        v.Scale = c.S * TonberryScale;
        var lamp = v.P(TonberryFigure(v, c.T, dir, walking));
        AddLight(lamp, 7 * v.Scale, Vg.Col(255, 190, 100));
        Lanterns.Add(new Glow(lamp, 7 * v.Scale, Vg.Col(255, 190, 100), -1));
    }

    /// <summary>
    /// Un tomberi chiquito, con los pies en el origen: túnica con capucha y remiendos, cara verde y lisa de pez con los ojos amarillos,
    /// cola con aleta, su cuchillo de cocina y el farol encendido. Devuelve dónde queda la llama.
    /// </summary>
    internal static Vector2 TonberryFigure(Vg v, float t, float dir, bool walking)
    {
        var line = Vg.Col(58, 40, 34);
        var robe = Vg.Col(164, 116, 74);
        var robeDark = Vg.Col(122, 82, 54);
        var robeLight = Vg.Col(196, 150, 102);
        var skin = Vg.Col(130, 190, 112);
        var belly = Vg.Col(176, 218, 148);
        var skinDark = Vg.Col(84, 142, 84);
        var brass = Vg.Col(232, 178, 82);
        var f = new Foe(v, t, 1, false, line);

        // Anda a pasitos y se bambolea; parado, respira y de vez en cuando levanta el farol para mirar.
        var step = walking ? MathF.Sin(t * 7) : 0;
        var bob = walking ? MathF.Abs(step) * 1.5f : 0.4f + (MathF.Sin(t * 1.5f) * 0.4f);
        var look = walking ? 0 : MathF.Max(0, MathF.Sin(t * 0.8f) - 0.55f) * 2.2f;
        float X(float px) => px * dir;
        Vector2 V(float px, float py) => new(px * dir, py);

        f.Shadow(17);

        // Cola gordita con aleta, que se mueve al compás.
        var wag = MathF.Sin(t * (walking ? 7 : 2)) * 1.6f;
        MogPainter.Horn(v, V(-17, -7 + (wag * 0.5f)), V(-22, -9 + wag), V(-24.5f, -17 + wag), V(-19, -14 + wag), V(-15.6f, -10), skinDark, line, 1.2f);
        MogPainter.Horn(v, V(-16.4f, -6), V(-21, -5 + wag), V(-25, -7 + wag), V(-21, -10 + wag), V(-16, -9), skinDark, line, 1.2f);
        f.Limb(X(-8), -5, X(-14), -3.4f, X(-17), -8 + (wag * 0.5f), 4.6f, skin);

        // Patitas con sus deditos, que se alternan al andar.
        foreach (var (px, k) in new[] { (-5.4f, 1f), (6f, -1f) })
        {
            var fx = px + (step * k * 2.6f);
            var fy = -2 - (MathF.Max(0, step * k) * 1.8f);
            f.Ball(X(fx), fy, 5.4f, 3, skin, 1.2f);
            foreach (var toe in new[] { 1.4f, 3.6f })
                v.Curve(X(fx + toe), fy + 2.6f, X(fx + toe + 0.6f), fy + 1, X(fx + toe + 0.2f), fy + 0.2f, line, 0.9f);
        }

        // Todo lo de arriba sube y se inclina un poco a cada paso.
        var u = v.At(new Vector2(0, -bob), step * 0.035f);
        var g = new Foe(u, t, 1, false, line);

        // Brazo del farol, por detrás de la túnica.
        var lift = look * 7;
        var hand = new Vector2(15.4f + (look * 0.6f), -17 - lift);
        g.Limb(X(8), -23, X(12), -20 - (lift * 0.4f), X(hand.X), hand.Y, 4.4f, skin);

        // Túnica acampanada, con dobladillo, pliegues y remiendo.
        var sway = walking ? step * 1.1f : MathF.Sin(t * 1.5f) * 0.4f;
        Span<Vector2> hem = stackalloc Vector2[13];
        Span<Vector2> bell = stackalloc Vector2[19];
        for (var i = 0; i < 13; i++)
        {
            var k = (i / 6f) - 1;
            hem[i] = V((k * 15) + sway, -4 + (1.8f * (1 - (k * k))) + (MathF.Cos(k * 4 * MathF.PI) * 0.7f));
            bell[i] = hem[i];
        }

        bell[13] = V(13.4f + (sway * 0.6f), -13);
        bell[14] = V(11, -22);
        bell[15] = V(8, -30);
        bell[16] = V(-8, -30);
        bell[17] = V(-11, -22);
        bell[18] = V(-13.4f + (sway * 0.6f), -13);
        MogPainter.Solid(u, V(0, -15), bell, robe, robeDark, line, 1.6f, 0.92f);
        foreach (var k in new[] { -0.62f, -0.2f, 0.28f, 0.66f })
            u.Curve(X((k * 15) + sway), -4.4f, X(k * 13), -9, X(k * 11), -13.4f, robeDark, 1.1f);
        for (var i = 0; i < 13; i++)
            hem[i] = new Vector2(hem[i].X * 0.95f, hem[i].Y - 1.9f);
        u.Outline(hem, robeLight, 1.6f, false);
        for (var i = 0; i < 12; i += 2)
            u.Line(hem[i].X, hem[i].Y - 1.9f, hem[i + 1].X, hem[i + 1].Y - 1.9f, robeLight, 0.8f);

        // Remiendo cosido y cordón con su nudo.
        var patch = u.At(V(7.4f, -9), 0.16f * dir);
        patch.Rect(-2.8f, -2.6f, 2.8f, 2.6f, Vg.Col(190, 92, 84), line, 1);
        foreach (var k in new[] { -1.4f, 1.4f })
        {
            patch.Line(k, -3.6f, k, -1.6f, Vg.Col(250, 226, 180), 0.8f);
            patch.Line(k, 1.6f, k, 3.6f, Vg.Col(250, 226, 180), 0.8f);
        }

        u.Curve(X(-12), -17, 0, -13.6f, X(12), -17, line, 3.6f);
        u.Curve(X(-12), -17, 0, -13.6f, X(12), -17, Vg.Col(236, 206, 146), 2);
        for (var k = -4; k <= 4; k++)
            u.Line(X(k * 2.6f) - 0.6f, -15.4f - (k * k * 0.1f), X(k * 2.6f) + 0.6f, -14.4f - (k * k * 0.1f), Vg.Col(176, 136, 84), 0.8f);
        foreach (var (dx, len) in new[] { (-1.4f, 5.4f), (1.6f, 4.2f) })
        {
            u.Line(X(1), -15, X(1 + dx) + (sway * 0.5f), -15 + len, line, 2.4f);
            u.Line(X(1), -15, X(1 + dx) + (sway * 0.5f), -15 + len, Vg.Col(236, 206, 146), 1.2f);
        }

        g.Ball(X(1), -15.2f, 2, 1.8f, Vg.Col(244, 216, 156), 1);

        // Capucha: el pico cae hacia atrás y se mece.
        var tip = MathF.Sin(t * (walking ? 7 : 1.7f)) * 1.2f;
        MogPainter.Horn(u, V(3, -49), V(-6, -57), V(-18, -54 + tip), V(-13, -49), V(-14, -39), robeDark, line, 1.5f);
        u.Curve(X(-8), -52.4f, X(-10), -50, X(-9.4f), -47.4f, Vg.Darken(robeDark, 0.3f), 1);
        g.Blob(robe, X(-15), -33, X(-15.4f), -41, X(-9), -49, X(1), -51, X(11), -47.6f, X(16), -39, X(15), -30, X(8), -25.4f, X(-6), -25.4f);
        u.Curve(X(-11), -45.6f, X(-6), -49, X(0), -49.4f, Vg.WithAlpha(robeLight, 0.9f), 1.6f);
        u.Curve(X(-12.6f), -31, X(-10), -35, X(-11.4f), -41, robeDark, 1.1f);

        // Hueco de la capucha y cara, con el morro más claro.
        u.Ellipse(X(3.4f), -36.4f, 12, 11, Vg.Col(74, 50, 42), line, 1.2f);
        u.Ellipse(X(3.8f), -35.6f, 10.8f, 9.8f, Vg.Darken(skin, 0.2f));
        u.Ellipse(X(3.8f) - 0.5f, -36, 10, 8.9f, skin);
        u.Ellipse(X(4.6f), -31.4f, 6.4f, 3.9f, belly);
        u.Ellipse(X(2) - 1.4f, -42, 4.4f, 1.5f, Vg.WithAlpha(Vg.Col(255, 255, 255), 0.35f));
        foreach (var (px, py, r) in new[] { (-3.6f, -40.6f, 0.9f), (-5f, -38.4f, 0.7f), (11.4f, -40.8f, 0.8f), (12.6f, -38.6f, 0.6f) })
            u.Circle(X(px), py, r, skinDark);

        // Ojos amarillos que brillan (parpadean de vez en cuando) y mofletes.
        var blink = (t % 4.3f) < 0.14f;
        foreach (var (ex, r) in new[] { (-0.8f, 3.5f), (9f, 3.2f) })
        {
            if (blink)
            {
                u.Arc(X(ex), -37.4f, 2.6f, 1.6f, 0.2f, MathF.PI - 0.2f, line, 1.4f);
                continue;
            }

            u.Circle(X(ex), -36.8f, r * 1.5f, Vg.Col(255, 226, 96, 50));
            u.Ellipse(X(ex), -36.8f, r, r * 1.1f, Vg.Col(240, 176, 48), line, 1.1f);
            u.Ellipse(X(ex), -37, r * 0.84f, r * 0.92f, Vg.Col(255, 226, 92));
            u.Ellipse(X(ex + 0.8f), -36.6f, r * 0.4f, r * 0.5f, line);
            u.Circle(X(ex) - (r * 0.34f), -38.2f, r * 0.27f, Vg.Col(255, 255, 255));
        }

        foreach (var px in new[] { -3f, 12f })
            u.Ellipse(X(px), -32.4f, 1.9f, 1.1f, Vg.Col(246, 134, 118, 130));
        foreach (var px in new[] { 3.4f, 5.6f })
            u.Ellipse(X(px), -33, 0.5f, 0.7f, skinDark);
        u.Arc(X(4.6f), -31.6f, 2.2f, 1.5f, 0.25f, MathF.PI - 0.25f, line, 1.1f);

        // Cuello de la túnica por debajo de la cara.
        MogPainter.Horn(u, V(-9, -27), V(-4, -23), V(2, -21.4f), V(0, -25), V(1.4f, -27.4f), robeLight, line, 1.1f);
        MogPainter.Horn(u, V(12, -27), V(8, -23), V(2.6f, -21.4f), V(3, -25), V(1.6f, -27.4f), robeLight, line, 1.1f);
        g.Ball(X(2.2f), -24.4f, 1.8f, 1.8f, brass, 1);

        // Manga y, por delante, el cuchillo de cocina en la mano, con un destello de vez en cuando.
        g.Limb(X(-7), -23.4f, X(-11.4f), -21, X(-10.8f), -16.6f + (step * 0.8f), 5.4f, robe);
        var knife = u.At(V(-10.6f, -14.4f + (step * 0.8f)), (-0.62f - (walking ? step * 0.08f : 0)) * dir);
        knife.Rect(-1.5f, -1, 1.5f, 6, Vg.Col(96, 62, 48), line, 1.1f);
        knife.Circle(0, 1.4f, 0.5f, brass);
        knife.Circle(0, 4, 0.5f, brass);
        knife.Poly(new Vector2[] { new(-1.7f * dir, -1), new(2.6f * dir, -1), new(2.8f * dir, -9), new(0.6f * dir, -14.6f), new(-1.7f * dir, -16.6f) }, Vg.Col(196, 206, 222), line, 1.2f);
        knife.Poly(new Vector2[] { new(0.8f * dir, -1.8f), new(1.9f * dir, -1.8f), new(2 * dir, -9), new(0.4f * dir, -13.2f) }, Vg.Col(248, 251, 255));
        knife.Line(-0.7f * dir, -2.4f, -0.7f * dir, -13, Vg.Col(160, 172, 194), 0.8f);
        var shine = (t % 5.2f) / 0.5f;
        if (shine < 1)
            knife.Star(1.2f * dir, -4 - (shine * 9), 2.8f * MathF.Sin(shine * MathF.PI), Vg.Col(255, 255, 255), t * 4);

        g.Ball(X(-10.6f), -13.4f + (step * 0.8f), 3, 2.8f, skin, 1.1f);

        // Mano del farol y el farol, que se balancea.
        g.Limb(X(8.4f), -23.6f, X(11), -22 - (lift * 0.2f), X(12.6f), -19 - (lift * 0.7f), 5.2f, robe);
        g.Ball(X(hand.X), hand.Y, 2.9f, 2.7f, skin, 1.1f);
        var rock = MathF.Sin(t * (walking ? 7 : 1.6f)) * (walking ? 0.24f : 0.09f);
        var l = u.At(V(hand.X, hand.Y + 1), rock);
        var flick = MathF.Sin(t * 11) * 0.5f;
        l.Circle(0, 9, 11 + (flick * 0.6f), Vg.Col(255, 200, 100, 34));
        l.Circle(0, 9, 7.6f + (flick * 0.5f), Vg.Col(255, 212, 120, 60));
        l.Arc(0, 3.4f, 3, 3, MathF.PI, MathF.Tau, line, 2.4f);
        l.Arc(0, 3.4f, 3, 3, MathF.PI, MathF.Tau, brass, 1.1f);
        l.Poly(new Vector2[] { new(-3.6f, 5), new(3.6f, 5), new(4.8f, 12.6f), new(-4.8f, 12.6f) }, Vg.Col(255, 206, 112), line, 1.3f);
        l.Poly(new Vector2[] { new(-3, 5.6f), new(-0.6f, 5.6f), new(-1.4f, 12), new(-4, 12) }, Vg.Col(255, 236, 178));
        l.Ellipse(0, 9.6f, 1.9f, 2.9f + flick, Vg.Col(255, 156, 60));
        l.Ellipse(0, 10.2f, 1.1f, 1.8f + (flick * 0.6f), Vg.Col(255, 250, 214));
        foreach (var k in new[] { -1, 1 })
            l.Line(k * 1.9f, 5.4f, k * 2.4f, 12.4f, Vg.WithAlpha(line, 0.8f), 0.8f);
        l.Poly(new Vector2[] { new(-1.6f, 2.8f), new(1.6f, 2.8f), new(4.8f, 5.6f), new(-4.8f, 5.6f) }, brass, line, 1.2f);
        l.Rect(-5.4f, 12, 5.4f, 14.2f, brass, line, 1.2f);
        l.Line(-4.4f, 12.8f, 2, 12.8f, Vg.Col(255, 232, 170), 0.8f);

        // La llama, en coordenadas del origen (con el bamboleo).
        var (sin, cos) = MathF.SinCos(rock);
        return V(hand.X, hand.Y + 1 - bob) + new Vector2(-sin * 9.4f, cos * 9.4f);
    }
}
