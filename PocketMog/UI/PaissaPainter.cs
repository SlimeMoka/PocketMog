using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// El mayordomo Paissa del huerto: un pájaro redondo como un búho, con plumón marrón por detrás y blanco por delante,
/// penacho en la cabeza, cara blanca de ojos enormes, plumitas en forma de «uve» en el pecho, bracitos grises
/// con puños de camisa y patas finas. Lleva pajarita de mayordomo.
/// El origen es el suelo entre sus patas; mide unos 58 de alto a escala 1.
/// </summary>
public static partial class PaissaPainter
{
    public enum Pose
    {
        /// <summary>Quieto: respira, mira a los lados, ladea la cabeza y se ahueca las plumas.</summary>
        Idle,

        /// <summary>Canta y dirige su propia música con las manos.</summary>
        Sing,

        /// <summary>Anda como un pato.</summary>
        Walk,

        /// <summary>Lleva la cesta llena, dando saltitos.</summary>
        Harvest,

        /// <summary>Le han acariciado: canta de alegría con los ojos cerrados.</summary>
        Love,

        /// <summary>Riega, con la regadera en la mano.</summary>
        Water,

        /// <summary>Busca bichos con la lupa.</summary>
        Lens,

        /// <summary>Dormido, hecho una bola: respira a la vez que el moogle (ver <see cref="MogAnimator"/>).</summary>
        Sleep,

        /// <summary>Da un masaje, inclinado sobre quien tiene delante. Los brazos van aparte (ver <see cref="NurseHands"/>), para que queden por encima.</summary>
        Press,
    }

    private static readonly uint Gold = Vg.Col(250, 204, 92);
    private static readonly uint Ink = Vg.Col(72, 42, 40);

    /// <summary>
    /// El moogle y el Paissa, dormidos el uno contra el otro y con la misma manta. <paramref name="side"/>: a qué lado del moogle se echa (1, derecha).
    /// El origen son los pies del moogle.
    /// </summary>
    public static void Asleep(Vg v, MogLook look, float t, int side, string? skin)
    {
        var pose = MogAnimator.Asleep(t);
        pose.HeadTilt *= side;
        pose.HeadX *= side;
        var (y, rx, _) = MogPainter.HeadOf(look);
        MogPainter.Draw(v, look, pose, t);

        // Del tamaño que tiene en el huerto; si el moogle es una cría, un poquito más encogido.
        var big = Math.Clamp(-y / 72 * 1.64f, 1.14f, 1.64f);
        var x = side * ((rx * 0.76f) + (16 * big));
        Draw(v.At(new Vector2(x, 1), 0, big), Pose.Sleep, t, side > 0, skin: skin);

        // La mantita que se reparten.
        Blanket(v, side > 0 ? -rx * 0.86f : x - (21 * big), side > 0 ? x + (21 * big) : rx * 0.86f, t);
    }

    /// <summary>Una manta de lana tapando dos barrigas: sube y baja con la respiración, con el embozo vuelto, estrellas bordadas y flecos.</summary>
    private static void Blanket(Vg v, float x0, float x1, float t)
    {
        var up = MathF.Sin(t * 1.2f) * 0.9f;
        var w = x1 - x0;
        var wool = Vg.Col(96, 130, 200);
        var dark = Vg.Darken(wool, 0.24f);
        float At(float k) => x0 + (w * k);

        // El borde de arriba: un bulto por cada uno, con el hueco en medio.
        static float Top(float k, float up) => -5 - (9.6f * MathF.Pow(MathF.Max(0, MathF.Sin(k * MathF.PI)), 0.55f)) - (MathF.Cos((k - 0.27f) * MathF.Tau * 2) * 1.5f) - up;
        for (var i = 0; i <= 26; i++)
        {
            var k = i / 26f;
            var x = At(0.015f + (k * 0.97f));
            v.Line(x, 5, x + (MathF.Sin(i * 2.3f) * 0.8f), 8.4f, Ink, 2.1f);
            v.Line(x, 5, x + (MathF.Sin(i * 2.3f) * 0.8f), 8, Vg.Col(255, 240, 206), 1.1f);
        }

        const int n = 13;
        Span<Vector2> pts = stackalloc Vector2[(n * 2) + 2];
        for (var i = 0; i <= n; i++)
        {
            var k = i / (float)n;
            pts[i] = new Vector2(At(k), Top(k, up));
            pts[(n * 2) + 1 - i] = new Vector2(At(k) + ((k - 0.5f) * 3), 5.4f + (MathF.Sin(k * MathF.PI * 7) * 0.7f));
        }

        MogPainter.Solid(v, new Vector2((x0 + x1) / 2, -3), pts, wool, dark, Ink, 1.6f, 0.94f, -0.2f, -0.8f);

        // Las arrugas caen desde el hueco y desde cada barriga.
        foreach (var (k, lean) in new[] { (0.1f, -2f), (0.24f, 1.4f), (0.5f, 0f), (0.54f, 2.4f), (0.76f, -1.6f), (0.9f, 2f) })
            v.Curve(At(k), Top(k, up) + 3.4f, At(k) + lean, -2, At(k) + (lean * 1.8f), 3.4f, Vg.WithAlpha(dark, 0.75f), 1.3f);
        foreach (var k in new[] { 0.28f, 0.74f })
            v.Curve(At(k - 0.09f), Top(k - 0.09f, up) + 4.6f, At(k), Top(k, up) + 3, At(k + 0.09f), Top(k + 0.09f, up) + 4.6f, Vg.WithAlpha(Vg.Lighten(wool, 0.4f), 0.8f), 1.5f);

        // Estrellas y lunas bordadas.
        for (var i = 0; i < 8; i++)
        {
            var k = 0.08f + (i * 0.12f);
            var y = (i % 2 == 0 ? -4.4f : 0.6f) - (up * 0.5f);
            if (i % 3 == 1)
            {
                v.Circle(At(k), y, 1.9f, Vg.Col(255, 226, 130));
                v.Circle(At(k) + 1, y - 0.6f, 1.6f, wool);
            }
            else
            {
                v.Star(At(k), y, 2.1f, Vg.Col(255, 236, 170), i);
            }
        }

        // El embozo, vuelto hacia fuera, y la cenefa de abajo.
        foreach (var (thick, tone) in new[] { (5.4f, Ink), (3.7f, Vg.Col(224, 206, 192)) })
        {
            for (var i = 0; i < n; i++)
            {
                var (a, b) = (i / (float)n, (i + 1) / (float)n);
                v.Line(At(a), Top(a, up) + 0.9f, At(b), Top(b, up) + 0.9f, tone, thick);
                v.Circle(At(b), Top(b, up) + 0.9f, thick / 2, tone);
            }

            v.Circle(At(0), Top(0, up) + 0.9f, thick / 2, tone);
        }

        for (var i = 0; i < n; i++)
            v.Line(At(i / (float)n), Top(i / (float)n, up) + 0.5f, At((i + 1) / (float)n), Top((i + 1) / (float)n, up) + 0.5f, Vg.Col(255, 249, 236), 2.7f);
        for (var i = 0; i < n; i++)
        {
            var (a, b) = ((i + 0.2f) / n, (i + 0.7f) / n);
            v.Line(At(a), Top(a, up) + 1, At(b), Top(b, up) + 1, Vg.Col(232, 120, 140), 0.9f);
            v.Line(At(a), 3.4f, At(b), 3.4f, Vg.Col(255, 226, 150), 0.9f);
        }
    }

    /// <summary>
    /// Dibuja el Paissa. <paramref name="flip"/> lo pone mirando a la izquierda. <paramref name="can"/> y <paramref name="tilt"/>:
    /// dónde tiene la regadera al regar (en sus medidas) y lo inclinada que está. <paramref name="skin"/>: su aspecto (nulo: el de siempre).
    /// </summary>
    public static void Draw(Vg v, Pose pose, float t, bool flip = false, int basket = 0, Vector2? can = null, float tilt = 0, string? skin = null)
    {
        Dress(skin);
        var f = flip ? -1f : 1f;
        var walk = pose == Pose.Walk;
        var love = pose == Pose.Love;
        var sing = pose == Pose.Sing || love;
        var harvest = pose == Pose.Harvest;
        var asleep = pose == Pose.Sleep;

        // Cuánto se inclina, sube y se estira el cuerpo en cada momento.
        var beat = t * (love ? 7.4f : 4.2f);
        var stride = t * 9;
        var lean = 0f;
        var hop = 0f;
        var squash = MathF.Sin(t * 2.1f) * 0.012f;
        if (walk)
        {
            lean = (MathF.Sin(stride) * 0.09f) + (f * 0.035f);
            hop = MathF.Abs(MathF.Cos(stride)) * 1.8f;
            squash = (MathF.Abs(MathF.Cos(stride)) * 0.04f) - 0.02f;
        }
        else if (sing)
        {
            lean = MathF.Sin(beat / 2) * (love ? 0.1f : 0.065f);
            hop = love ? MathF.Max(0, MathF.Sin(beat)) * 3.4f : MathF.Max(0, MathF.Sin(beat)) * 0.9f;
            squash = MathF.Sin(beat) * (love ? 0.05f : 0.028f);
        }
        else if (harvest)
        {
            hop = MathF.Max(0, MathF.Sin(t * 8)) * 3;
            squash = MathF.Sin(t * 8) * 0.045f;
            lean = MathF.Sin(t * 4) * 0.03f;
        }
        else if (pose == Pose.Water)
        {
            lean = (f * 0.07f) + (MathF.Sin(t * 4) * 0.012f);
        }
        else if (pose == Pose.Lens)
        {
            lean = f * (0.1f + (MathF.Sin(t * 5) * 0.02f));
        }
        else if (asleep)
        {
            // Sentado sobre las patas, ahuecado y recostado hacia quien tiene al lado, respirando a su compás.
            lean = f * 0.15f;
            hop = -5;
            squash = -0.1f + (MathF.Sin(t * 1.2f) * 0.045f);
        }

        else if (pose == Pose.Press)
        {
            // Se echa encima con todo su peso al apretar.
            lean = f * (0.05f + (tilt * 0.05f));
            hop = -tilt * 3;
            squash = tilt * 0.07f;
        }

        // De vez en cuando, quieto, se sacude y se ahueca todo.
        var quiet = pose == Pose.Idle;
        var shake = quiet ? Window(t, 11, 6.2f, 0.9f) : 0;
        lean += MathF.Sin(t * 34) * 0.045f * shake;
        var puff = 1 + (0.05f * shake);

        // Sombra: más pequeña cuanto más arriba está.
        v.Ellipse(0, 1.2f, asleep ? 21 : 16 - hop, asleep ? 4.4f : 3.4f - (hop * 0.2f), Vg.Col(40, 26, 50, 62));

        // Patas: al andar sube una y luego la otra, adelantándola; en los saltitos se recogen.
        var up = MathF.Sin(stride);
        var reach = MathF.Cos(stride) * 3 * f;
        for (var s = -1; s <= 1 && !asleep; s += 2)
        {
            var lift = walk ? MathF.Max(0, s * up) * 4 : MathF.Max(0, hop - 1) * 0.8f;
            Leg(v, s * 6, lift, walk ? reach * -s : 0, hop);
        }

        var w = v.At(new Vector2(0, -3 - hop), lean);
        w.Stretch = new Vector2(puff * (1 - squash), 1 + squash);

        // Cola: abanico de tres plumas, por el lado contrario al que mira.
        var wag = MathF.Sin(t * (walk ? 9 : sing ? beat / t : 2.4f)) * (walk || sing ? 1.8f : 0.7f);
        for (var i = 0; i < 3; i++)
        {
            var root = new Vector2(-f * 13, -8);
            MogPainter.Feather(w, root, new Vector2(-f * (25 + (i % 2 * 2.4f)), -13 + (i * 5) + wag), 3.6f, i == 1 ? Brown : BrownDark, Ink, 1.2f, Vg.Darken(BrownDark, 0.15f));
        }

        SkinBehind(w, t, f, walk || love || harvest ? 1 : sing ? 0.4f : 0);
        Body(w, t, f, sing ? 1 + (MathF.Sin(beat) * 0.05f) : 1);
        SkinBody(w, t, f);

        // La cabeza va suelta del cuerpo: la ladea como un búho y mira a los lados.
        var turn = quiet ? (Window(t, 9, 2.4f, 1.8f) * 0.22f) - (Window(t, 13, 8, 1.6f) * 0.2f)
            : sing ? MathF.Sin((beat / 2) + 0.7f) * 0.1f
            : walk ? -lean * 0.7f
            : harvest ? MathF.Sin((t * 4) + 1) * 0.06f
            : asleep ? f * (0.24f + (MathF.Sin(t * 1.2f) * 0.02f))
            : f * 0.05f;
        var gaze = quiet ? new Vector2(Window(t, 7, 1, 1.6f) - Window(t, 7, 4, 1.6f), -Window(t, 10, 6, 1.4f) * 0.6f)
            : pose is Pose.Water or Pose.Lens ? new Vector2(f, 0.6f)
            : harvest ? new Vector2(0, 0.8f)
            : pose == Pose.Press ? new Vector2(f * 0.3f, 1)
            : new Vector2(f * 0.9f, 0);
        Head(w.At(asleep ? new Vector2(f * 3, -28.5f - (MathF.Sin(t * 1.2f) * 0.8f)) : new Vector2(0, -32), turn), t, pose, gaze, beat);

        // Pajarita y botones.
        if (Bow != 0)
        {
            MogPainter.Ribbon(w, 0, -21.6f, 0.62f, Bow, Ink, false);
            foreach (var s in new[] { -1, 1 })
            {
                w.Circle(s * 4, -22.6f, 0.55f, coat.Dots);
                w.Circle(s * 5.2f, -20.8f, 0.45f, coat.Dots);
            }
        }

        // Brazos.
        switch (pose)
        {
            case Pose.Harvest:
                PaintBasket(w, basket, t);
                Arm(w, -1, new Vector2(-19, -13), new Vector2(-11.4f, -9.4f), 0.5f);
                Arm(w, 1, new Vector2(19, -13), new Vector2(11.4f, -9.4f), -0.5f);
                break;
            case Pose.Water when can is { } at:
            {
                // La regadera se dibuja derecha (no se inclina con el cuerpo) y la mano la coge por el asa.
                var cv = v.At(at, 0, 0.667f);
                GardenPainter.WateringCan(cv, tilt);
                var (sin, cos) = MathF.SinCos(tilt);
                var grip = at + (new Vector2((4 * cos) + (13 * sin), (4 * sin) - (13 * cos)) * 0.667f);
                Arm(v, f, new Vector2((f * 17) + (grip.X * 0.12f), Math.Max(-26, grip.Y) + 4), grip, 0, true);
                Arm(w, -f, new Vector2(-f * 21, -16), new Vector2(-f * 15, -10), f * 0.5f);
                break;
            }

            case Pose.Lens:
            {
                var hand = new Vector2(f * 17, -20 + MathF.Sin(t * 5));
                Loupe(w, new Vector2(f * 10.4f, -34.4f + MathF.Sin(t * 5)), hand, f, t);
                Arm(w, f, new Vector2(f * 22, -15), hand, 0, true);
                Arm(w, -f, new Vector2(-f * 21, -14), new Vector2(-f * 13.6f, -11), f * 0.4f);
                break;
            }

            case Pose.Press:
                break;
            case Pose.Sleep:
                // Un bracito recogido y el otro, por encima de su amigo.
                Arm(w, -f, new Vector2(-f * 18, -14), new Vector2(-f * 8, -10), f * 0.6f);
                Arm(w, f, new Vector2(f * 23, -20), new Vector2(f * 31, -15 + (MathF.Sin(t * 1.2f) * 0.7f)), -f * 0.5f);
                break;
            case Pose.Sing or Pose.Love:
                // Dirige la orquesta: una mano marca el compás y la otra acompaña (acariciado, las dos arriba).
                for (var s = -1; s <= 1; s += 2)
                {
                    var k = MathF.Sin((beat / 2) + (s * (love ? 0.3f : 0.9f)));
                    var high = love || s == f;
                    var hand = high ? new Vector2(s * (24.5f + (k * 1.6f)), -29 - (k * 5)) : new Vector2(s * (12 + (k * 2)), -13 - (k * 2));
                    Arm(w, s, high ? new Vector2(s * 23, -18 - (k * 2)) : new Vector2(s * 20, -14), hand, high ? s * (0.5f + (k * 0.3f)) : -s * 0.4f, false, high);
                }

                break;
            default:
            {
                // Andando los balancea; quieto los junta delante, muy formal, y a ratos saluda.
                var hello = quiet ? Window(t, 17, 11, 2.2f) : 0;
                for (var s = -1; s <= 1; s += 2)
                {
                    if (walk)
                    {
                        var k = MathF.Sin(stride) * s;
                        Arm(w, s, new Vector2(s * 21, -15 + k), new Vector2(s * (22 - (k * 1.4f)), -9 - (k * 3)), s * 0.3f);
                        continue;
                    }

                    var rest = new Vector2(s * 8.4f, -12.4f + (MathF.Sin(t * 2.1f) * 0.4f));
                    if (s == f && hello > 0)
                        Arm(w, s, Vector2.Lerp(new Vector2(s * 20, -13.4f), new Vector2(s * 23.4f, -19), hello), Vector2.Lerp(rest, new Vector2(s * (24 + (MathF.Sin(t * 12) * 2)), -31), hello), s * (0.2f + (MathF.Sin(t * 12) * 0.3f)) * hello, false, hello > 0.5f);
                    else
                        Arm(w, s, new Vector2(s * 20, -13.4f), rest, -s * 0.5f);
                }

                break;
            }
        }

        // Notas musicales (dibujadas: la fuente del juego no tiene el símbolo) y corazones si le han acariciado.
        if (sing)
        {
            var n = love ? 4 : 2;
            for (var i = 0; i < n; i++)
            {
                var k = ((t * 0.42f) + (i / (float)n)) % 1f;
                var side = i % 2 == 0 ? 1 : -1;
                var nx = (side * (17 + (k * 9))) + (MathF.Sin((k * 9) + i) * 2.6f);
                var ny = -44 - (k * 24);
                var a = MathF.Min(1, MathF.Min(k * 6, (1 - k) * 2.4f));
                if (love && i % 2 == 1)
                {
                    v.Heart(nx, ny, 3.4f + MathF.Sin(k * 9), Vg.WithAlpha(Vg.Col(216, 70, 112), a));
                    v.Heart(nx - 0.2f, ny - 0.3f, 2.6f + MathF.Sin(k * 9), Vg.WithAlpha(Vg.Col(255, 128, 160), a));
                    continue;
                }

                uint[] cols = { Vg.Col(128, 92, 206), Vg.Col(232, 104, 146), Vg.Col(66, 148, 204) };
                NoteAt(v, nx - 5 + 0.5f, ny - 8 + 0.7f, Vg.WithAlpha(Vg.Col(60, 36, 80), a * 0.5f), 12, i % 3 == 1);
                NoteAt(v, nx - 5, ny - 8, Vg.WithAlpha(cols[i % 3], a), 12, i % 3 == 1);
            }
        }

        // Al ahuecarse suelta un par de plumitas.
        var fall = ((t % 11) - 6.6f) / 2.6f;
        if (quiet && fall is > 0 and < 1)
        {
            for (var i = 0; i < 2; i++)
            {
                var s = i == 0 ? -1 : 1;
                var p = new Vector2((s * (19 + (fall * 6))) + (MathF.Sin((fall * 9) + i) * 3), -34 + (fall * 32));
                var d = new Vector2(MathF.Cos((fall * 6) + i), 0.5f) * 2.6f;
                MogPainter.Feather(v, p - d, p + d, 1.5f, Vg.WithAlpha(i == 0 ? BrownLight : Fluff, 1 - (fall * fall)), Vg.WithAlpha(Ink, 0.7f * (1 - (fall * fall))), 0.8f);
            }
        }
    }

    /// <summary>Sube y baja suave (de 0 a 1 y a 0) una vez cada <paramref name="every"/> segundos, desde <paramref name="at"/> y durante <paramref name="len"/>.</summary>
    private static float Window(float t, float every, float at, float len)
    {
        var k = ((t % every) - at) / len;
        if (k is <= 0 or >= 1)
            return 0;
        var e = Math.Min(1, Math.Min(k, 1 - k) * 5);
        return e * e * (3 - (2 * e));
    }

    // ---------------- Cuerpo ----------------

    private static void Body(Vg w, float t, float f, float chest)
    {
        // Plumón marrón de la espalda y los lados, con mechones por abajo.
        for (var i = -3; i <= 3; i++)
        {
            var x = i * 5.4f;
            var y = -3.4f - (MathF.Abs(i) * 1.5f);
            MogPainter.Horn(w, new Vector2(x - 3.6f, y - 4), new Vector2(x - 3, y), new Vector2(x + (i * 0.5f), y + 3), new Vector2(x + 3, y), new Vector2(x + 3.6f, y - 4), BrownDark, Ink, 1.2f);
        }

        MogPainter.Solid(w, new Vector2(0, -23), Egg(new Vector2(0, -23), 21.8f, 24.6f), Brown, BrownDark, Ink, 1.6f, 0.93f);

        // Alitas plegadas: tres hileras de plumas a cada lado.
        for (var s = -1; s <= 1; s += 2)
        {
            for (var row = 0; row < 4; row++)
            {
                var y = -29 + (row * 5.2f);
                var x = s * (18.6f + (MathF.Sin((row + 0.6f) / 4 * MathF.PI) * 1.4f));
                MogPainter.Horn(w, new Vector2(x - (s * 4.6f), y - 2.4f), new Vector2(x + (s * 1.6f), y - 1), new Vector2(x + (s * 0.6f), y + 5.4f), new Vector2(x - (s * 4), y + 5), new Vector2(x - (s * 5), y + 1), row % 2 == 0 ? BrownLight : Brown, BrownDark, 1);
            }
        }

        // Tripa blanca y peluda.
        MogPainter.Fuzz(w, 0, -17.6f, 16 * chest, 14.4f, 20, 2, 0.1f, FluffShade, Vg.Darken(FluffShade, 0.18f), 1);
        w.Ellipse(-0.6f, -18.8f, 15.4f * chest, 14, Fluff);
        w.Ellipse(-4, -22, 8, 7, Vg.Col(255, 254, 250));

        // Plumitas del pecho en «uve», en tres hileras.
        for (var row = 0; row < 3; row++)
        {
            var n = 5 - (row / 2);
            var gap = 5.2f - (row * 0.3f);
            for (var i = 0; i < n; i++)
            {
                var x = (i - ((n - 1) / 2f) + (row == 1 ? 0 : 0)) * gap;
                if (row == 1)
                    x = (i - ((n - 1) / 2f) + 0.5f) * gap;
                if (row == 1 && i == n - 1)
                    continue;
                var y = -14.4f + (row * 3.6f) - (x * x * 0.014f);
                w.Curve(x - 1.7f, y - 1.3f, x - 0.9f, y + 1.1f, x, y + 1.3f, BrownLight, 1.3f);
                w.Curve(x, y + 1.3f, x + 0.9f, y + 1.1f, x + 1.7f, y - 1.3f, Brown, 1.3f);
            }
        }
    }

    /// <summary>Huevo: más estrecho arriba y más ancho abajo.</summary>
    private static Vector2[] Egg(Vector2 c, float rx, float ry)
    {
        var pts = new Vector2[36];
        for (var i = 0; i < pts.Length; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / pts.Length);
            pts[i] = c + new Vector2(k * rx * (0.88f + (0.14f * s)), s * ry);
        }

        return pts;
    }

    // ---------------- Cabeza ----------------

    /// <summary>La cabeza, con el origen en el centro de la cara.</summary>
    private static void Head(Vg h, float t, Pose pose, Vector2 gaze, float beat)
    {
        var sing = pose is Pose.Sing or Pose.Love;

        // Penacho: tres plumas que se mueven con retraso.
        var sway = MathF.Sin(t * (sing ? 5.4f : pose == Pose.Walk ? 9 : 2.2f)) * (sing || pose == Pose.Walk ? 2 : 0.8f);
        if (coat.Crest)
        foreach (var (dx, tall, wide) in new[] { (-6.4f, 7f, 2.4f), (6.8f, 6f, 2.2f), (0f, 11f, 3.2f) })
            MogPainter.Horn(h, new Vector2((dx * 0.5f) - wide, -15.4f), new Vector2(dx - wide, -17 - (tall * 0.5f)), new Vector2(dx + sway + 1.6f, -16.4f - tall), new Vector2(dx + wide + 1, -17 - (tall * 0.4f)), new Vector2((dx * 0.5f) + wide, -15.4f), dx == 0 ? BrownLight : Brown, Ink, 1.3f);

        // Capucha marrón con reflejo.
        MogPainter.Solid(h, new Vector2(0, -3), Craft.Soft(new Vector2(0, -17.4f), new(9.4f, -15), new(16, -7.4f), new(18, 1.6f), new(14.6f, 8), new(0, 11), new(-14.6f, 8), new(-18, 1.6f), new(-16, -7.4f), new(-9.4f, -15)), Brown, BrownDark, Ink, 1.5f, 0.93f);
        h.Curve(-12, -9.4f, -8, -14.4f, -1.6f, -15.4f, BrownLight, 2.2f);
        for (var i = -1; i <= 1; i++)
        {
            h.Curve((i * 4.4f) - 1.5f, -13.6f + MathF.Abs(i), i * 4.4f, -11.8f + MathF.Abs(i), (i * 4.4f) + 1.5f, -13.6f + MathF.Abs(i), BrownDark, 1);
        }

        // Disco de la cara: plumón crema alrededor y máscara blanca en forma de corazón.
        MogPainter.Fuzz(h, 0, 0, 14.2f, 9.6f, 22, 1.5f, 0, coat.Rim, BrownDark, 1);
        Mask(h, 0.7f, 0.9f, coat.MaskShade);
        Mask(h, 0, 0, Face);

        // Mofletes.
        var blush = pose is Pose.Love or Pose.Sleep ? 0.75f : 0.42f;
        for (var s = -1; s <= 1; s += 2)
            h.Ellipse(s * 11, 5, 2.8f, 1.7f, Vg.WithAlpha(Vg.Col(255, 140, 150), blush));

        // Ojos.
        var blink = pose == Pose.Sleep || pose != Pose.Love && ((t % 4.3f) < 0.13f || (t % 12.9f) is > 0.24f and < 0.36f);
        for (var s = -1; s <= 1; s += 2)
            Eye(h, s * 6.1f, -0.8f, gaze, pose == Pose.Love || (pose == Pose.Sing && (t % 6) > 3.4f) || pose == Pose.Harvest, blink, pose == Pose.Water);

        // Pico: abierto al cantar, con la lengua.
        var open = Chat ? 0.5f + (MathF.Abs(MathF.Sin(t * 9)) * 2.2f) : sing ? 0.8f + (MathF.Abs(MathF.Sin(beat * 0.75f)) * 2.6f) : pose == Pose.Harvest ? 1.3f : pose == Pose.Sleep ? MathF.Max(0, MathF.Sin(t * 1.2f)) * 1.5f : 0;
        var beak = coat.Beak;
        if (open > 0.2f)
        {
            h.Poly(new Vector2[] { new(-2, 4.4f), new(2, 4.4f), new(1.5f, 5.4f + open), new(0, 6.2f + open), new(-1.5f, 5.4f + open) }, Vg.Col(140, 48, 66), Ink, 0.9f);
            h.Ellipse(0, 5 + open, 1.1f, 0.7f, Vg.Col(246, 124, 136));
        }

        MogPainter.Horn(h, new Vector2(-2.5f, 3), new Vector2(-2.3f, 5), new Vector2(0, 7), new Vector2(2.3f, 5), new Vector2(2.5f, 3), beak, Ink, 1);
        h.Curve(-2.5f, 3, 0, 1.6f, 2.5f, 3, Ink, 1);
        h.Ellipse(0, 3.2f, 2, 0.9f, beak);
        h.Ellipse(-0.8f, 3.4f, 0.7f, 0.5f, Vg.Col(255, 224, 206));
        SkinHead(h, t, sway, blink);
    }

    /// <summary>La máscara blanca: dos lóbulos arriba y una punta suave abajo.</summary>
    private static void Mask(Vg h, float dx, float dy, uint col)
    {
        var p = Craft.Soft(new Vector2(0, -6), new(6.4f, -8.8f), new(12.4f, -5), new(13.2f, 1), new(8.6f, 6.4f), new(0, 9.8f), new(-8.6f, 6.4f), new(-13.2f, 1), new(-12.4f, -5), new(-6.4f, -8.8f));
        for (var i = 0; i < p.Length; i++)
            p[i] += new Vector2(dx, dy);
        h.Fan(new Vector2(dx, dy), p, col);
    }

    private static void Eye(Vg h, float x, float y, Vector2 gaze, bool happy, bool blink, bool focus)
    {
        var s = MathF.Sign(x);

        // Plumón gris alrededor del ojo.
        h.Ellipse(x, y + 0.2f, 5.7f, 5.6f, happy || blink ? Vg.Col(246, 238, 232) : Vg.Col(232, 218, 208));
        if (happy || blink)
        {
            if (happy)
                h.Arc(x, y + 1.4f, 3.7f, 3.4f, MathF.PI * 1.08f, MathF.PI * 1.92f, Ink, 1.9f);
            else
                h.Curve(x - 4, y + 0.4f, x, y + 2.4f, x + 4, y + 0.4f, Ink, 1.6f);
            h.Line(x + (s * 3.8f), y + 0.6f, x + (s * 5.4f), y - 0.4f, Ink, 1.2f);
            return;
        }

        h.Circle(x, y, 4.8f, Vg.Col(255, 250, 236), Ink, 1.3f);
        var p = new Vector2(x, y) + (gaze * new Vector2(1.1f, 0.9f));
        h.Circle(p.X, p.Y, 3.8f, coat.IrisDeep);
        h.Circle(p.X, p.Y + 0.5f, 3.2f, coat.Iris);
        h.Ellipse(p.X, p.Y + 1.7f, 2.2f, 1.4f, coat.IrisLight);
        h.Circle(p.X, p.Y, 2.3f, Vg.Col(38, 22, 28));
        h.Ellipse(p.X - 1.2f, p.Y - 1.4f, 1.35f, 1.5f, Vg.Col(255, 255, 255));
        h.Circle(p.X + 1.4f, p.Y + 1.3f, 0.65f, Vg.Col(255, 255, 255, 220));

        // Párpado marrón con dos pestañas.
        h.Arc(x, y, 4.8f, 4.8f, MathF.PI * 1.1f, MathF.PI * 1.9f, Ink, focus ? 2.6f : 1.9f);
        h.Line(x + (s * 4.2f), y - 2.4f, x + (s * 6), y - 3.8f, Ink, 1.2f);
        h.Line(x + (s * 4.8f), y - 0.8f, x + (s * 6.5f), y - 1.5f, Ink, 1.1f);
    }

    // ---------------- Brazos y patas ----------------

    /// <summary>Bracito gris con puño blanco de botón dorado. <paramref name="grip"/>: cerrado, agarrando algo. <paramref name="open"/>: con los dedos abiertos.</summary>
    private static void Arm(Vg w, float side, Vector2 elbow, Vector2 hand, float turn, bool grip = false, bool open = false)
    {
        var shoulder = new Vector2(side * 16.4f, -23);
        w.Circle(elbow.X, elbow.Y, 2.6f, Ink);
        w.Line(shoulder.X, shoulder.Y, elbow.X, elbow.Y, Ink, 5.4f);
        w.Line(elbow.X, elbow.Y, hand.X, hand.Y, Ink, 5);
        w.Circle(shoulder.X, shoulder.Y, 2.6f, Ink);
        w.Circle(shoulder.X, shoulder.Y, 1.8f, Gray);
        w.Line(shoulder.X, shoulder.Y, elbow.X, elbow.Y, Gray, 3.6f);
        w.Circle(elbow.X, elbow.Y, 1.8f, Gray);
        w.Line(elbow.X, elbow.Y, hand.X, hand.Y, Gray, 3.2f);
        var a = Vector2.Lerp(shoulder, elbow, 0.25f);
        var b = Vector2.Lerp(shoulder, elbow, 0.85f);
        w.Line(a.X - 0.6f, a.Y - 0.5f, b.X - 0.6f, b.Y - 0.5f, GrayLight, 1);

        // Mano: hacia donde apunta el antebrazo.
        var d = hand - elbow;
        var g = w.At(hand, MathF.Atan2(d.Y, d.X) - (MathF.PI / 2) + turn);
        if (grip)
        {
            g.Ellipse(0, 0.6f, 3.4f, 3, Gray, Ink, 1.1f);
            for (var i = -1; i <= 1; i++)
                g.Line(i * 1.7f, 0.6f, i * 1.7f, 2.8f, Ink, 0.8f);
        }
        else
        {
            for (var i = -1; i <= 1; i++)
            {
                var k = i * (open ? 0.62f : 0.34f);
                var tip = new Vector2(MathF.Sin(k), MathF.Cos(k)) * (open ? 5 : 4.2f);
                g.Line(0, 0, tip.X, tip.Y, Ink, 3);
                g.Circle(tip.X, tip.Y, 1.5f, Ink);
                g.Line(0, 0, tip.X, tip.Y, Gray, 1.5f);
                g.Circle(tip.X, tip.Y, 0.9f, GrayLight);
            }

            g.Ellipse(0, 0.6f, 2.8f, 2.5f, Gray, 0);
            g.Ellipse(-0.6f, 0.2f, 1.3f, 1, GrayLight);
        }

        g.Poly(new Vector2[] { new(-3.2f, -3.4f), new(3.2f, -3.4f), new(3.5f, -0.6f), new(-3.5f, -0.6f) }, Vg.Col(255, 254, 250), Ink, 1);
        g.Circle(1.7f, -2, 0.75f, Gold);
    }

    /// <summary>Habla mientras hace otra cosa.</summary>
    private static bool Chat { get; set; }

    /// <summary>Nacarina dando el masaje, sin los brazos. <paramref name="push"/>: lo que aprieta (0 a 1).</summary>
    public static void NursePress(Vg v, bool talk, float t, bool flip, float push)
    {
        Chat = talk;
        Draw(v, Pose.Press, t, flip, tilt: push, skin: NurseCoat);
        Chat = false;
    }

    /// <summary>Sus brazos, hasta donde tiene las manos (en las medidas de <paramref name="v"/>). Se dibujan encima de quien recibe el masaje.</summary>
    public static void NurseHands(Vg v, Vector2 at, float push)
    {
        Dress(NurseCoat);
        foreach (var s in new[] { -1, 1 })
        {
            var hand = at + new Vector2(s * (5.4f + (push * 1.4f)), 0);
            Arm(v.At(new Vector2(0, push * 3)), s, new Vector2((s * (20.6f + (push * 1.6f))) + (at.X * 0.25f), -15 + (push * 1.5f)), hand - new Vector2(0, push * 3), s * 0.35f, false, true);
        }
    }

    /// <summary>Pata fina con rodilla y tres garras.</summary>
    private static void Leg(Vg v, float x, float lift, float ahead, float hop)
    {
        var foot = new Vector2(x + ahead, -0.6f - lift);
        var knee = new Vector2(x + (ahead * 0.4f), -5 - (lift * 0.7f) - (hop * 0.3f));
        var hip = new Vector2(x, -8 - hop);
        v.Line(hip.X, hip.Y, knee.X, knee.Y, Ink, 3.4f);
        v.Line(knee.X, knee.Y, foot.X, foot.Y, Ink, 3.4f);
        for (var i = -1; i <= 1; i++)
        {
            v.Line(foot.X, foot.Y - 0.6f, foot.X + (i * 3.6f), foot.Y + 1.2f - (MathF.Abs(i) * 0.3f), Ink, 3);
            v.Circle(foot.X + (i * 3.6f), foot.Y + 1.2f - (MathF.Abs(i) * 0.3f), 1.4f, Ink);
        }

        v.Line(hip.X, hip.Y, knee.X, knee.Y, Gray, 1.8f);
        v.Line(knee.X, knee.Y, foot.X, foot.Y, Gray, 1.8f);
        v.Circle(knee.X, knee.Y, 1.3f, GrayLight);
        for (var i = -1; i <= 1; i++)
        {
            v.Line(foot.X, foot.Y - 0.6f, foot.X + (i * 3.4f), foot.Y + 1 - (MathF.Abs(i) * 0.3f), Gray, 1.5f);
            v.Circle(foot.X + (i * 3.6f), foot.Y + 1.2f - (MathF.Abs(i) * 0.3f), 0.7f, Fluff);
        }
    }

    // ---------------- Lo que lleva en las manos ----------------

    /// <summary>La cesta con lo recogido, que bota al andar.</summary>
    private static void PaintBasket(Vg w, int fruits, float t)
    {
        uint[] cols = { Vg.Col(236, 82, 78), Vg.Col(252, 176, 66), Vg.Col(132, 196, 88), Vg.Col(176, 104, 206) };
        var jump = MathF.Max(0, MathF.Sin((t * 8) - 0.8f)) * 1.8f;
        for (var i = 0; i < Math.Min(fruits + 1, 4); i++)
        {
            var x = -6.6f + (i * 4.4f);
            var y = -13.6f - (i % 2 * 2) - (jump * (i % 2 == 0 ? 1 : 0.6f));
            w.Circle(x, y, 3.5f, Vg.Darken(cols[i], 0.2f), Ink, 1.1f);
            w.Circle(x - 0.4f, y - 0.5f, 2.7f, cols[i]);
            w.Circle(x - 1.2f, y - 1.4f, 0.8f, Vg.Col(255, 255, 255, 210));
            MogPainter.Feather(w, new Vector2(x, y - 3), new Vector2(x + 2.8f, y - 5), 1.1f, Vg.Col(108, 178, 86), Ink, 0.7f);
        }

        GardenPainter.Basket(w.At(new Vector2(0, -7.4f), 0, 0.94f));
    }

    /// <summary>La lupa delante del ojo, que se ve enorme a través del cristal.</summary>
    private static void Loupe(Vg w, Vector2 at, Vector2 hand, float f, float t)
    {
        w.Line(hand.X, hand.Y + 2, at.X, at.Y, Ink, 4.4f);
        w.Line(hand.X, hand.Y + 2, at.X, at.Y, Vg.Col(188, 128, 76), 2.6f);
        w.Circle(at.X, at.Y, 8.6f, Vg.Col(226, 240, 248), Ink, 1.2f);
        w.Circle(at.X, at.Y, 6.3f, Vg.Col(255, 250, 236), Ink, 1.2f);
        var p = at + new Vector2(f * (1 + MathF.Sin(t * 2.6f)), 0.8f);
        w.Circle(p.X, p.Y, 4.7f, Vg.Col(176, 104, 40));
        w.Circle(p.X, p.Y + 0.6f, 4, Vg.Col(238, 164, 66));
        w.Circle(p.X, p.Y, 2.9f, Vg.Col(38, 22, 28));
        w.Circle(p.X - 1.5f, p.Y - 1.7f, 1.6f, Vg.Col(255, 255, 255));
        w.Arc(at.X, at.Y, 8.2f, 8.2f, 0, MathF.Tau, Ink, 3.2f);
        w.Arc(at.X, at.Y, 8.2f, 8.2f, 0, MathF.Tau, Gold, 1.7f);
        w.Arc(at.X, at.Y, 6.8f, 6.8f, MathF.PI * 1.05f, MathF.PI * 1.45f, Vg.Col(255, 255, 255, 230), 1.6f);
    }

    // ---------------- Iconos ----------------

    /// <summary>Icono de uno de los objetos para reclutarlo o mejorarlo (centrado en el origen, unos 30 de ancho).</summary>
    public static void PartIcon(Vg v, string id, float t)
    {
        switch (id)
        {
            case "bu_shoes":
                // Zapatillas de paseo rojas, con cordones y una alita.
                foreach (var (ox, oy, k) in new[] { (3.4f, -4.4f, 0.86f), (-2.4f, 3.6f, 1f) })
                {
                    var s = v.At(new Vector2(ox, oy), 0, k);
                    MogPainter.Solid(s, new Vector2(0, 0), Craft.Soft(new Vector2(-9, -6), new(-3.4f, -6.4f), new(-1, -2.6f), new(6, -0.6f), new(10, 2.6f), new(9.4f, 5), new(-9, 5), new(-10, 0)), Vg.Col(232, 82, 84), Vg.Col(180, 50, 66), Ink, 1.3f, 0.9f);
                    Craft.Round(s, -10.4f, 4, 10.6f, 7.4f, 1.6f, Vg.Col(255, 252, 244), Ink, 1.1f);
                    s.Line(-8, 5.8f, 8.6f, 5.8f, Vg.Col(222, 210, 200), 0.9f);
                    s.Ellipse(-6.2f, -6, 3.6f, 1.5f, Vg.Col(112, 38, 52), Ink, 1);
                    s.Ellipse(7.6f, 2.4f, 2.2f, 1.6f, Vg.Col(255, 244, 236));
                    for (var i = 0; i < 3; i++)
                        s.Line(-1.4f + (i * 2.2f), -3.4f + (i * 0.7f), 0.2f + (i * 2.2f), 0.4f + (i * 0.4f), Vg.Col(255, 255, 255), 1.3f);
                    MogPainter.Feather(s, new Vector2(-5, 0), new Vector2(-13, -5), 2, Vg.Col(255, 255, 255), Ink, 0.9f);
                    MogPainter.Feather(s, new Vector2(-5, 1.6f), new Vector2(-12.4f, -0.4f), 1.8f, Vg.Col(255, 244, 214), Ink, 0.9f);
                }

                break;
            case "bu_lens":
            {
                // Lupa de jardinero con un bichito dentro.
                v.Line(4, 4, 11.4f, 11.4f, Ink, 6);
                v.Line(4.6f, 4.6f, 11, 11, Vg.Col(176, 116, 68), 3.8f);
                v.Line(5.6f, 5, 9.6f, 9, Vg.Col(222, 168, 112), 1);
                v.Circle(-2.6f, -2.6f, 9.6f, Vg.Col(206, 234, 246), Ink, 1.4f);
                var b = v.At(new Vector2(-2.4f + MathF.Sin(t * 1.6f), -1.6f), 0.4f + (MathF.Sin(t * 1.6f) * 0.2f));
                for (var i = -1; i <= 1; i++)
                    b.Line(i * 2, -3.4f, i * 2.4f, 3.4f, Ink, 0.9f);
                b.Ellipse(0, 0, 4.2f, 2.8f, Vg.Col(122, 190, 86), Ink, 1);
                b.Circle(4, 0, 1.8f, Vg.Col(72, 120, 60), Ink, 0.9f);
                b.Line(-3.6f, 0, 2.4f, 0, Vg.Col(66, 122, 58), 0.8f);
                b.Ellipse(-0.6f, -1.2f, 1.4f, 0.7f, Vg.Col(206, 240, 160));
                v.Arc(-2.6f, -2.6f, 8.8f, 8.8f, 0, MathF.Tau, Gold, 1.9f);
                v.Arc(-2.6f, -2.6f, 6.8f, 6.8f, MathF.PI * 1.05f, MathF.PI * 1.5f, Vg.Col(255, 255, 255, 235), 1.7f);
                break;
            }

            case "bu_can":
                GardenPainter.WateringCan(v.At(new Vector2(4.6f, 3), 0, 0.72f), -0.14f + (MathF.Sin(t * 2) * 0.06f));
                break;
            case "pp_whistle":
            {
                // Silbato de plata con cordón rojo y borla.
                v.Curve(-9, -5, -17, 5, -9, 9, Ink, 3);
                v.Curve(-9, -5, -17, 5, -9, 9, Vg.Col(226, 74, 78), 1.6f);
                v.Poly(new Vector2[] { new(-10.4f, 8), new(-7, 7.6f), new(-5.6f, 13), new(-11, 13.4f) }, Vg.Col(226, 74, 78), Ink, 1);
                v.Line(-10, 10, -6.4f, 9.6f, Gold, 1.2f);
                MogPainter.Solid(v, new Vector2(2, 0), Craft.Soft(new Vector2(-11, -7), new(2, -7.4f), new(10, -4.6f), new(12.4f, 2), new(8.4f, 8.4f), new(1, 8.8f), new(-3.6f, 3), new(-5, -0.6f), new(-11, -0.8f)), Vg.Col(222, 228, 242), Vg.Col(156, 164, 190), Ink, 1.4f, 0.9f);
                v.Poly(new Vector2[] { new(-5, -7.6f), new(-1, -7.6f), new(-2.4f, -2.8f), new(-4.4f, -2.8f) }, Vg.Col(72, 66, 92), Ink, 0.9f);
                v.Circle(4.4f, 1.6f, 3.7f, Vg.Col(190, 198, 220), Vg.Col(112, 116, 146), 1);
                v.Star(4.4f, 1.6f, 2.6f, Gold, t * 0.6f);
                v.Curve(1.6f, -5, 7, -5, 9.6f, -1, Vg.Col(255, 255, 255), 1.6f);
                break;
            }

            case "pp_bowtie":
                MogPainter.Ribbon(v, 0, 0.6f, 1.24f, Bow, Ink, false);
                foreach (var (x, y) in new[] { (-9f, -2f), (-6f, 2.4f), (-10f, 4f), (9f, -2f), (6f, 2.4f), (10f, 4f), (-6.6f, -5.6f), (6.6f, -5.6f) })
                    v.Circle(x, y, 0.9f, Vg.Col(212, 188, 248));
                v.Circle(0, 0.6f, 2.4f, Gold, Ink, 1);
                v.Circle(-0.7f, -0.2f, 0.8f, Vg.Col(255, 248, 214));
                break;
            case "pp_nest":
            {
                // Nido trenzado con un huevo moteado que se menea.
                v.Ellipse(0, 4, 12.6f, 4.6f, Vg.Col(120, 78, 46), Ink, 1.2f);
                var e = v.At(new Vector2(0, 5), MathF.Sin(t * 7) * 0.12f * Window(t, 3, 0.4f, 1.2f));
                MogPainter.Solid(e, new Vector2(0, -8), Craft.Soft(new Vector2(0, -17.6f), new(4.6f, -14), new(6.8f, -7), new(4, -1), new(-4, -1), new(-6.8f, -7), new(-4.6f, -14)), Vg.Col(255, 248, 232), Vg.Col(224, 206, 184), Ink, 1.3f, 0.9f);
                foreach (var (x, y, r) in new[] { (-3f, -11f, 1.3f), (2.6f, -13f, 1f), (3.4f, -7f, 1.5f), (-1f, -6.4f, 0.9f) })
                    e.Circle(x, y, r, BrownLight);
                MogPainter.Solid(v, new Vector2(0, 7), Craft.Soft(new Vector2(-14, 2), new(-6, 5), new(6, 5), new(14, 2), new(12, 9.4f), new(5, 12.6f), new(-5, 12.6f), new(-12, 9.4f)), Vg.Col(214, 164, 96), Vg.Col(160, 108, 60), Ink, 1.3f, 0.9f);
                for (var i = 0; i < 9; i++)
                {
                    var x = -11 + (i * 2.7f);
                    v.Line(x, 5 + (i % 2 * 1.4f), x + (i % 2 == 0 ? 4 : -3), 10.6f - (i % 3), i % 2 == 0 ? Vg.Col(150, 100, 54) : Vg.Col(244, 206, 142), 1);
                }

                v.Line(-13, 3, -16, 0.6f, Vg.Col(160, 108, 60), 1.4f);
                v.Line(13, 4, 16, 2, Vg.Col(160, 108, 60), 1.4f);
                break;
            }

            case "pp_feather":
            {
                // Pluma dorada que brilla.
                var glow = 0.5f + (MathF.Sin(t * 3) * 0.5f);
                v.Circle(0, 0, 13, Vg.WithAlpha(Vg.Col(255, 226, 120), 0.1f + (glow * 0.12f)));
                MogPainter.Feather(v, new Vector2(-6, 8), new Vector2(10, -12), 7.4f, Vg.Col(255, 206, 74), Vg.Col(140, 82, 28), 1.4f);
                MogPainter.Feather(v, new Vector2(-4.6f, 6), new Vector2(8, -9.6f), 4, Vg.Col(255, 232, 142), 0);
                v.Curve(-11, 13, -2, 5, 8, -9.6f, Vg.Col(176, 110, 36), 1.6f);
                foreach (var k in new[] { 0.3f, 0.48f, 0.66f })
                {
                    var p = Vector2.Lerp(new Vector2(-6, 8), new Vector2(10, -12), k);
                    v.Line(p.X, p.Y, p.X - 3.6f, p.Y - 2.8f, Vg.Col(206, 140, 44), 1);
                    v.Line(p.X, p.Y, p.X + 3.4f, p.Y + 0.6f, Vg.Col(206, 140, 44), 1);
                }

                v.Star(9, -9, 2 + (glow * 2), Vg.WithAlpha(Vg.Col(255, 255, 232), 0.4f + (glow * 0.6f)), t);
                v.Star(-8, -4, 1.4f + ((1 - glow) * 1.6f), Vg.WithAlpha(Vg.Col(255, 255, 232), 1 - (glow * 0.7f)), -t);
                break;
            }

            default:
            {
                // Partitura enrollada por los bordes, con sus notas.
                var paper = Vg.Col(255, 248, 226);
                MogPainter.Solid(v, new Vector2(0, 0), new Vector2[] { new(-10.4f, -11), new(9.4f, -12), new(10.6f, 10.6f), new(-9.4f, 11.8f) }, paper, Vg.Col(226, 206, 170), Ink, 1.3f, 0.94f);
                Craft.Round(v, -12, -13.6f, 11.4f, -9.8f, 1.8f, Vg.Col(240, 220, 182), Ink, 1.2f);
                Craft.Round(v, -11.4f, 9.8f, 12, 13.6f, 1.8f, Vg.Col(240, 220, 182), Ink, 1.2f);
                for (var j = 0; j < 2; j++)
                {
                    for (var i = 0; i < 4; i++)
                        v.Line(-8, -7.6f + (j * 9.4f) + (i * 1.9f), 8.2f, -8 + (j * 9.4f) + (i * 1.9f), Vg.Col(186, 164, 138), 0.7f);
                }

                NoteAt(v, -8.6f, -10.4f, Vg.Col(112, 78, 176), 10);
                NoteAt(v, -1.4f, -10.6f, Vg.Col(222, 92, 132), 10, true);
                NoteAt(v, -7, -0.6f, Vg.Col(222, 92, 132), 10, true);
                NoteAt(v, 3, -1.4f, Vg.Col(112, 78, 176), 10);
                break;
            }
        }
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
}
