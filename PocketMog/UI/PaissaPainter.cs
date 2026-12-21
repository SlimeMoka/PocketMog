using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// El mayordomo Paissa del huerto: un pájaro con forma de huevo, marrón por detrás y blanco por delante,
/// con capucha marrón acabada en punta, cara blanca de ojos grandes, «uves» en el pecho,
/// bracitos grises con manitas y patas finas. Lleva pajarita de mayordomo.
/// El origen es el suelo entre sus patas; mide unos 58 de alto a escala 1.
/// </summary>
public static class PaissaPainter
{
    public enum Pose
    {
        Idle,
        Sing,
        Walk,
        Harvest,
    }

    private static readonly uint Brown = Vg.Col(176, 104, 58);
    private static readonly uint BrownDark = Vg.Col(120, 66, 34);
    private static readonly uint BrownLight = Vg.Col(205, 140, 85);
    private static readonly uint Fluff = Vg.Col(240, 234, 222);
    private static readonly uint FluffShade = Vg.Col(205, 196, 182);
    private static readonly uint Face = Vg.Col(250, 248, 244);
    private static readonly uint Gray = Vg.Col(72, 72, 82);
    private static readonly uint GrayDark = Vg.Col(40, 40, 48);
    private static readonly uint Ink = Vg.Col(45, 35, 40);

    /// <summary>Dibuja el Paissa. <paramref name="flip"/> lo pone mirando a la izquierda.</summary>
    public static void Draw(Vg v, Pose pose, float t, bool flip = false, int basket = 0)
    {
        var f = flip ? -1f : 1f;
        var walk = pose == Pose.Walk;
        var sing = pose == Pose.Sing;

        // Al andar se balancea de lado a lado (como un pato); al cantar se mece.
        var sway = walk ? MathF.Sin(t * 8) * 1.6f : sing ? MathF.Sin(t * 3) * 1.2f : 0;
        var bob = walk ? MathF.Abs(MathF.Cos(t * 8)) * 1.5f : MathF.Sin(t * 2) * 0.5f;
        var o = new Vector2(sway, -bob);

        // Sombra.
        v.Ellipse(0, 1, 15, 3.2f, Vg.Col(0, 0, 0, 45));

        // Patas finas con garras: al andar se levanta una y luego la otra.
        var step = walk ? MathF.Sin(t * 8) * 2.5f : 0;
        Leg(v, -5.5f, -MathF.Max(0, step));
        Leg(v, 5.5f, -MathF.Max(0, -step));

        // Cuerpo: huevo marrón (la espalda y los lados) con la tripa blanca y peluda delante.
        var cy = -26 + o.Y;
        v.Poly(Egg(new Vector2(o.X, cy), 21.5f, 25), Brown, BrownDark, 1.4f);
        v.Poly(Egg(new Vector2(o.X, cy + 3.5f), 19, 21.5f), Fluff);
        v.Ellipse(o.X, cy + 19, 15, 4, FluffShade);
        v.Poly(Egg(new Vector2(o.X, cy + 2.5f), 17.5f, 20), Fluff);

        // Las «uves» marrones del pecho, en dos filas.
        for (var row = 0; row < 2; row++)
        {
            var ry = cy + 4 + (row * 4.5f);
            var n = row == 0 ? 6 : 5;
            for (var i = 0; i < n; i++)
            {
                var x = o.X + ((i - ((n - 1) / 2f)) * 4.6f);
                v.Line(x - 1.5f, ry, x, ry + 2.2f, BrownLight, 1.1f);
                v.Line(x, ry + 2.2f, x + 1.5f, ry, BrownLight, 1.1f);
            }
        }

        // Capucha: la parte de arriba marrón, con su punta de pelo arriba (se mueve un poco).
        var hy = cy - 10;
        var top = cy - 25;
        var tuft = MathF.Sin(t * (sing ? 6 : 2)) * (sing ? 1.2f : 0.5f);
        v.Poly(new Vector2[] { new(o.X - 4.5f, top + 2.5f), new(o.X + tuft + 0.5f, top - 6), new(o.X + 4.5f, top + 2.5f) }, Brown, BrownDark, 1.1f);
        v.Line(o.X + (tuft * 0.5f), top - 3.5f, o.X + 1.5f, top + 1.5f, BrownDark, 0.8f);

        // Cara blanca en forma de corazón.
        Mask(v, new Vector2(o.X, hy + 1));

        // Ojos grandes y redondos que miran hacia donde va.
        var look = f * 0.7f;
        Eye(v, o.X - 6, hy + 0.5f, look, sing, t);
        Eye(v, o.X + 6, hy + 0.5f, look, sing, t);

        // Pico rosa pequeñito (abierto al cantar).
        var open = sing ? 0.6f + (MathF.Abs(MathF.Sin(t * 6)) * 1.4f) : 0;
        v.Tri(o.X - 1.3f, hy + 4.5f, o.X + 1.3f, hy + 4.5f, o.X, hy + 6.3f, Vg.Col(235, 150, 150), Vg.Col(180, 100, 100), 0.8f);
        if (open > 0.2f)
            v.Ellipse(o.X, hy + 6.8f + (open / 2), 1.3f, open / 2, Vg.Col(150, 60, 70));

        // Pajarita de mayordomo bajo la cara.
        var ty = hy + 10;
        v.Tri(o.X, ty, o.X - 5, ty - 2.6f, o.X - 5, ty + 2.6f, Vg.Col(70, 55, 110), Ink, 0.9f);
        v.Tri(o.X, ty, o.X + 5, ty - 2.6f, o.X + 5, ty + 2.6f, Vg.Col(70, 55, 110), Ink, 0.9f);
        v.Circle(o.X, ty, 1.5f, Vg.Col(110, 90, 160), Ink, 0.9f);

        // Bracitos grises con manitas delante; con la cesta, la sujetan.
        var harvest = pose == Pose.Harvest;
        var wave = sing ? MathF.Sin(t * 5) * 1.5f : walk ? MathF.Sin(t * 8) * 1 : 0;
        Arm(v, o, -1, cy, harvest ? 0 : wave, harvest);
        Arm(v, o, 1, cy, harvest ? 0 : -wave, harvest);

        if (harvest)
            Basket(v, o.X, cy + 13, basket, t);

        // Notas musicales al cantar (dibujadas: la fuente del juego no tiene el símbolo).
        if (sing)
        {
            for (var i = 0; i < 2; i++)
            {
                var k = ((t * 0.6f) + (i * 0.5f)) % 1f;
                var nx = (f * (14 + (k * 10))) + (i * f * 6);
                var ny = hy - 12 - (k * 22);
                Note(v, nx, ny, Vg.WithAlpha(Vg.Col(120, 90, 200), 1 - k));
            }
        }
    }

    /// <summary>Huevo: más estrecho arriba y más ancho abajo.</summary>
    private static Vector2[] Egg(Vector2 c, float rx, float ry)
    {
        var pts = new Vector2[28];
        for (var i = 0; i < pts.Length; i++)
        {
            var a = i * MathF.Tau / pts.Length;
            var s = MathF.Sin(a);
            pts[i] = c + new Vector2(MathF.Cos(a) * rx * (0.86f + (0.16f * s)), s * ry);
        }

        return pts;
    }

    /// <summary>La máscara blanca de la cara: dos lóbulos arriba y una punta suave abajo.</summary>
    private static void Mask(Vg v, Vector2 c)
    {
        v.Ellipse(c.X - 6, c.Y - 1, 8, 7.2f, Face);
        v.Ellipse(c.X + 6, c.Y - 1, 8, 7.2f, Face);
        v.Tri(c.X - 12, c.Y + 1.5f, c.X + 12, c.Y + 1.5f, c.X, c.Y + 9, Face);
        v.Arc(c.X - 6, c.Y - 1, 8, 7.2f, MathF.PI * 0.95f, MathF.PI * 1.9f, Vg.Col(200, 190, 180), 0.8f);
        v.Arc(c.X + 6, c.Y - 1, 8, 7.2f, MathF.PI * 1.1f, MathF.PI * 2.05f, Vg.Col(200, 190, 180), 0.8f);
    }

    private static void Eye(Vg v, float x, float y, float look, bool happy, float t)
    {
        // Sombra gris alrededor y el ojo grande: aro claro, iris ámbar y pupila.
        v.Circle(x, y, 4.9f, Vg.Col(215, 205, 195));
        if (happy)
        {
            v.Arc(x, y + 0.8f, 3.4f, 2.4f, MathF.PI * 1.1f, MathF.PI * 1.9f, Ink, 1.4f);
            return;
        }

        var blink = (t % 4.7f) < 0.12f;
        if (blink)
        {
            v.Line(x - 3.6f, y, x + 3.6f, y, Ink, 1.3f);
            return;
        }

        v.Circle(x, y, 4.1f, Vg.Col(232, 214, 176), Vg.Col(150, 120, 90), 0.7f);
        v.Circle(x + look, y, 3.1f, Vg.Col(196, 140, 70));
        v.Circle(x + look, y, 1.9f, Vg.Col(30, 22, 20));
        v.Circle(x + look - 1, y - 1.1f, 0.8f, Vg.Col(255, 255, 255, 230));
    }

    /// <summary>Bracito gris doblado hacia delante con su manita de dedos gordos.</summary>
    private static void Arm(Vg v, Vector2 o, float side, float cy, float wave, bool holding)
    {
        var shoulder = new Vector2(o.X + (side * 15.5f), cy - 2);
        var elbow = new Vector2(o.X + (side * 18), cy + 4 + wave);
        var hand = holding ? new Vector2(o.X + (side * 10), cy + 10) : new Vector2(o.X + (side * 10), cy + 3 + wave);
        v.Line(shoulder.X, shoulder.Y, elbow.X, elbow.Y, Gray, 3.4f);
        v.Line(elbow.X, elbow.Y, hand.X, hand.Y, Gray, 3);
        v.Ellipse(hand.X, hand.Y, 2.6f, 2.2f, GrayDark);
        for (var i = 0; i < 3; i++)
            v.Line(hand.X - 1.6f + (i * 1.6f), hand.Y + 0.8f, hand.X - 1.8f + (i * 1.8f), hand.Y + 2.8f, GrayDark, 1.1f);
    }

    /// <summary>Pata fina con tres garras.</summary>
    private static void Leg(Vg v, float x, float lift)
    {
        v.Line(x, -4 + lift, x, -0.8f + lift, GrayDark, 1.6f);
        v.Line(x, -0.8f + lift, x - 2.5f, 0.2f + lift, GrayDark, 1.2f);
        v.Line(x, -0.8f + lift, x + 2.5f, 0.2f + lift, GrayDark, 1.2f);
        v.Line(x, -0.8f + lift, x, 0.6f + lift, GrayDark, 1.2f);
    }

    /// <summary>Icono de uno de los cinco objetos para reclutarlo (centrado en el origen, unos 30 de ancho).</summary>
    public static void PartIcon(Vg v, string id, float t)
    {
        switch (id)
        {
            case "bu_shoes":
                // Zapatillas de paseo: dos zapatillas rojas con cordones.
                for (var s = -1; s <= 1; s += 2)
                {
                    var ox = s * 6f;
                    var oy = s * -2f;
                    v.Ellipse(ox + 1, oy + 3, 8, 4.5f, Vg.Col(220, 70, 70), Ink, 1.2f);
                    v.Rect(ox - 6, oy + 5, ox + 9, oy + 7.5f, Vg.Col(250, 248, 240), Ink, 1f);
                    v.Line(ox - 2, oy, ox + 2, oy + 1, Vg.Col(255, 255, 255), 1.2f);
                }

                break;
            case "bu_lens":
                // Lupa de jardinero con un bichito al lado.
                v.Line(4, 4, 11, 11, Vg.Col(120, 80, 45), 3f);
                v.Circle(-2, -2, 8, Vg.Col(190, 225, 245, 160), Vg.Col(90, 95, 110), 2f);
                v.Ellipse(-5, -5, 2.5f, 1.5f, Vg.Col(255, 255, 255, 200));
                v.Circle(-1, 0, 2.2f, Vg.Col(90, 160, 70));
                break;
            case "bu_can":
                GardenPainter.WateringCan(new Vg(v.Dl, v.P(4, 2), v.Scale * 0.85f), -0.2f + (MathF.Sin(t * 2) * 0.05f));
                break;
            case "pp_whistle":
                // Silbato plateado con cordón.
                v.Curve(-10, -4, -14, 8, -4, 10, Vg.Col(200, 60, 60), 1.6f);
                v.Ellipse(2, 2, 8, 6, Vg.Col(205, 210, 225), Vg.Col(110, 115, 135), 1.3f);
                v.Rect(-8, -3, 0, 3, Vg.Col(205, 210, 225), Vg.Col(110, 115, 135), 1.3f);
                v.Circle(3, 1, 2.2f, Vg.Col(60, 60, 75));
                v.Ellipse(0, -1, 2.5f, 1.2f, Vg.Col(255, 255, 255, 160));
                break;
            case "pp_bowtie":
                // Pajarita de seda con brillo.
                v.Tri(0, 0, -11, -6, -11, 6, Vg.Col(110, 80, 170), Ink, 1.2f);
                v.Tri(0, 0, 11, -6, 11, 6, Vg.Col(110, 80, 170), Ink, 1.2f);
                v.Circle(0, 0, 3, Vg.Col(150, 120, 210), Ink, 1.2f);
                v.Line(-8, -2, -4, -1, Vg.Col(255, 255, 255, 120), 1);
                break;
            case "pp_nest":
                // Nido de paja con un huevo moteado.
                v.Ellipse(0, -2, 6, 7, Vg.Col(250, 245, 230), Vg.Col(170, 160, 140), 1.1f);
                v.Circle(-2, -4, 1, Vg.Col(160, 140, 110));
                v.Circle(2, 0, 1.2f, Vg.Col(160, 140, 110));
                v.Ellipse(0, 4, 12, 5, Vg.Col(190, 145, 80), Vg.Col(130, 90, 45), 1.3f);
                for (var i = -2; i <= 2; i++)
                    v.Line((i * 4) - 2, 2, (i * 4) + 2, 6, Vg.Col(130, 90, 45), 1);
                break;
            case "pp_feather":
                // Pluma dorada que brilla.
                var glow = 0.5f + (MathF.Sin(t * 3) * 0.5f);
                v.Poly(RotEllipse(new Vector2(0, -1), 12, 4.5f, -0.9f), Vg.Col(255, 210, 70), Vg.Col(200, 140, 30), 1.2f);
                v.Line(-8, 10, 7, -10, Vg.Col(200, 140, 30), 1.2f);
                v.Star(8, -9, 2.5f, Vg.WithAlpha(Vg.Col(255, 250, 200), glow));
                break;
            default:
                // Partitura con notas.
                v.Rect(-10, -11, 10, 11, Vg.Col(250, 244, 225), Vg.Col(150, 130, 100), 1.2f);
                for (var i = 0; i < 4; i++)
                    v.Line(-7, -6 + (i * 4), 7, -6 + (i * 4), Vg.Col(160, 150, 140), 0.8f);
                Note(v, -3, 2, Vg.Col(90, 70, 160));
                Note(v, 3, -2, Vg.Col(90, 70, 160));
                break;
        }
    }


    private static void Basket(Vg v, float x, float y, int fruits, float t)
    {
        var col = Vg.Col(190, 135, 70);
        var dark = Vg.Col(130, 85, 40);
        v.Arc(x, y - 4, 9, 9, MathF.PI, MathF.Tau, dark, 2);
        for (var i = 0; i < Math.Min(fruits, 4); i++)
        {
            uint[] fc = { Vg.Col(230, 70, 70), Vg.Col(250, 170, 60), Vg.Col(120, 190, 80), Vg.Col(170, 90, 200) };
            v.Circle(x - 6 + (i * 4), y - 2 - (i % 2 * 1.5f), 3.2f, fc[i], Vg.Darken(fc[i], 0.3f), 1);
        }

        v.Poly(new Vector2[] { new(x - 11, y - 2), new(x + 11, y - 2), new(x + 8, y + 7), new(x - 8, y + 7) }, col, dark, 1.3f);
        v.Line(x - 9.5f, y + 1, x + 9.5f, y + 1, dark, 1);
        v.Line(x - 9, y + 4, x + 9, y + 4, dark, 1);
    }

    private static void Note(Vg v, float x, float y, uint col)
    {
        v.Ellipse(x, y, 2.6f, 2, col);
        v.Line(x + 2.3f, y, x + 2.3f, y - 8, col, 1.4f);
        v.Curve(x + 2.3f, y - 8, x + 6, y - 6, x + 5, y - 3, col, 1.4f);
    }

    /// <summary>
    /// Nota musical dibujada, para usarla donde antes había un texto «♪» o «♫» (la fuente del juego no los tiene).
    /// (<paramref name="x"/>, <paramref name="y"/>) es la esquina de arriba a la izquierda, como la de un texto de <paramref name="size"/>.
    /// </summary>
    internal static void NoteAt(Vg v, float x, float y, uint col, float size, bool twin = false)
    {
        var k = size / 16f;
        var hx = x + (4 * k);
        var hy = y + (13 * k);
        var top = y + (2 * k);
        if (twin)
        {
            var hx2 = hx + (8 * k);
            v.Ellipse(hx, hy, 3 * k, 2.3f * k, col);
            v.Ellipse(hx2, hy - (2 * k), 3 * k, 2.3f * k, col);
            v.Line(hx + (2.7f * k), hy, hx + (2.7f * k), top + (2 * k), col, 1.5f * k);
            v.Line(hx2 + (2.7f * k), hy - (2 * k), hx2 + (2.7f * k), top, col, 1.5f * k);
            v.Line(hx + (2.7f * k), top + (2 * k), hx2 + (2.7f * k), top, col, 2.4f * k);
            return;
        }

        v.Ellipse(hx, hy, 3 * k, 2.3f * k, col);
        v.Line(hx + (2.7f * k), hy, hx + (2.7f * k), top, col, 1.5f * k);
        v.Curve(hx + (2.7f * k), top, hx + (7 * k), top + (2.5f * k), hx + (6 * k), top + (6 * k), col, 1.5f * k);
    }

    private static Vector2[] RotEllipse(Vector2 c, float rx, float ry, float rot)
    {
        var pts = new Vector2[16];
        var cs = MathF.Cos(rot);
        var sn = MathF.Sin(rot);
        for (var i = 0; i < pts.Length; i++)
        {
            var a = i * MathF.Tau / pts.Length;
            var px = MathF.Cos(a) * rx;
            var py = MathF.Sin(a) * ry;
            pts[i] = c + new Vector2((px * cs) - (py * sn), (px * sn) + (py * cs));
        }

        return pts;
    }
}
