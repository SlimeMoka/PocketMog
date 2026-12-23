using System;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.GardenPainter;

namespace PocketMog.UI;

/// <summary>El rincón de cada vecino en su retrato (la cocina, la biblioteca, la fragua...) y lo que lleva en la mano.</summary>
public static class NeighborPainter
{
    /// <summary>Medidas del retrato: medio ancho y alto por encima del suelo.</summary>
    private const float Half = 56f;
    private const float Top = -137f;
    private const float Low = 7f;

    private static readonly uint Leather = Vg.Col(156, 100, 62);
    private static readonly uint Steel = Vg.Col(176, 184, 204);

    /// <summary>Colores de la pared y del suelo de su rincón.</summary>
    public static (uint Wall, uint Floor) Colors(string id) => id switch
    {
        "pukla" => (Vg.Col(250, 226, 186), Vg.Col(214, 142, 104)),
        "mogtaro" => (Vg.Col(164, 214, 240), Vg.Col(140, 196, 112)),
        "kupalo" => (Vg.Col(134, 116, 152), Vg.Col(152, 104, 82)),
        "momimo" => (Vg.Col(108, 76, 138), Vg.Col(196, 140, 96)),
        "pomkin" => (Vg.Col(186, 226, 214), Vg.Col(206, 182, 146)),
        "moppo" => (Vg.Col(246, 232, 214), Vg.Col(184, 72, 92)),
        "mogferro" => (Vg.Col(96, 76, 84), Vg.Col(120, 102, 104)),
        "relikupo" => (Vg.Col(108, 132, 142), Vg.Col(172, 124, 92)),
        SeaCatalog.Sailor => (Vg.Col(150, 210, 236), Vg.Col(190, 142, 98)),
        SeaCatalog.Nurse => (Vg.Col(255, 218, 206), Vg.Col(246, 226, 204)),
        _ => (Vg.Col(206, 196, 226), Vg.Col(176, 156, 196)),
    };

    /// <summary>Lo que va detrás del vecino. El origen es el suelo, en el centro del retrato (unas 110 x 140 unidades).</summary>
    public static void Behind(Vg v, string id, float t)
    {
        var floor = Colors(id).Floor;

        // Suelo, con su rodapié y la sombra del vecino.
        v.Rect(-Half, -16, Half, Low - 5, floor);
        v.Rect(-Half + 5, -16, Half - 5, Low, floor);
        v.Line(-Half, -16, Half, -16, Vg.Darken(floor, 0.36f), 1.6f);
        v.Line(-Half, -14.4f, Half, -14.4f, Vg.WithAlpha(Vg.Lighten(floor, 0.4f), 0.7f), 1.2f);
        switch (id)
        {
            case "pukla": Kitchen(v, t); break;
            case "mogtaro": Camp(v, t); break;
            case "kupalo": Library(v, t); break;
            case "momimo": Stage(v, t); break;
            case "pomkin": PostOffice(v, t); break;
            case "moppo": Palace(v, t); break;
            case "mogferro": Forge(v, t); break;
            case "relikupo": Museum(v, t); break;
            case SeaCatalog.Sailor: Quay(v, t); break;
            case SeaCatalog.Nurse: Infirmary(v, t); break;
        }

        v.Ellipse(0, 1, 27, 4, Vg.WithAlpha(Vg.Darken(floor, 0.6f), 0.4f));
    }

    // ---------------- Rincones ----------------

    /// <summary>El muelle, con el mar detrás y la barca a lo lejos.</summary>
    private static void Quay(Vg v, float t)
    {
        for (var i = 0; i < 3; i++)
            v.Ellipse(-34 + (i * 32) + (MathF.Sin((t * 0.2f) + i) * 5), -112 + (i % 2 * 13), 15, 4.6f, Vg.Col(255, 255, 255, 220));
        for (var i = 0; i < 7; i++)
        {
            var y = -62 + (i * 6.8f);
            v.Rect(-Half, y, Half, y + 7.4f, Vg.Mix(Vg.Col(112, 200, 222), Vg.Col(50, 132, 184), i / 6f));
        }

        for (var i = 0; i < 11; i++)
        {
            var (x, y) = (-Half + (((i * 0.618f) % 1) * Half * 2), -56 + (i * 3.6f));
            v.Curve(x - 6, y, x, y - 2.4f + MathF.Sin(t + i), x + 6, y, Vg.Col(255, 255, 255, 170), 1.3f);
        }

        BoatPainter.Whole(v.At(new Vector2(-35, -57 + MathF.Sin(t * 1.2f)), MathF.Sin(t) * 0.03f, 0.27f), BoatLook.Plain, 4, t, 0.9f);
        foreach (var x in new[] { -47f, 46f })
        {
            Craft.Wood(v, x - 4.4f, -48, x + 4.4f, -13, Craft.Walnut, 1.6f, true, 1.3f);
            v.Ellipse(x, -48, 4.4f, 1.8f, Vg.Lighten(Craft.Walnut, 0.24f), Craft.L, 1);
        }

        v.Curve(-47, -40, 0, -27, 46, -40, Craft.L, 3.6f);
        v.Curve(-47, -40, 0, -27, 46, -40, Vg.Col(236, 214, 170), 2.2f);
        BoatPainter.Gull(v.At(new Vector2(44, -49), 0, 0.5f), t, false, false);
    }

    /// <summary>La consulta: nácar, un estante de frascos y una perla encendida.</summary>
    private static void Infirmary(Vg v, float t)
    {
        for (var k = 0; k < 5; k++)
            v.Arc(k * 6, -20, 92 - (k * 17), 104 - (k * 19), MathF.PI, MathF.Tau, Vg.WithAlpha(k % 2 == 0 ? Vg.Col(246, 160, 156) : Craft.White, 0.7f), 7);
        Craft.Wood(v, -52, -84, -16, -80, Vg.Col(246, 190, 170), 1, false, 1.1f);
        foreach (var (x, col) in new[] { (-46f, Vg.Col(240, 110, 120)), (-34f, Vg.Col(120, 190, 230)), (-22f, Vg.Col(150, 214, 150)) })
        {
            v.Fan(new Vector2(x, -88), Craft.Soft(new(x - 5, -85), new(x - 4, -92), new(x - 1.6f, -95), new(x + 1.6f, -95), new(x + 4, -92), new(x + 5, -85)), col, Craft.L, 1.1f);
            Craft.Round(v, x - 2, -99, x + 2, -94, 0.8f, Craft.Oak, Craft.L, 0.9f);
            v.Ellipse(x - 1.8f, -89, 1, 2, Vg.Col(255, 255, 255, 200));
        }

        ScenePainter.Coral(v.At(new Vector2(44, -14), 0, 0.9f), Vg.Col(246, 130, 130), 2, t);
        v.Line(38, -124, 38, -108, Vg.Col(232, 208, 160), 1.6f);
        v.Soft(38, -102, 20, 20, Vg.Col(255, 246, 214), 0.8f, 0.1f);
        v.Circle(38, -102, 6, Vg.Col(255, 252, 244), Vg.Col(206, 170, 190), 1.1f);
        for (var i = 0; i < 5; i++)
            v.Star(-40 + (((i * 0.618f) % 1) * 80), -118 + (i * 9), 2.2f * MathF.Max(0, MathF.Sin((t * 1.4f) + (i * 2))), Craft.White, i);
    }

    /// <summary>Chaquetón de marinero: cuello ancho, doble botonadura de latón y camiseta a rayas.</summary>
    internal static void PeaCoat(Vg v)
    {
        var navy = Vg.Col(48, 78, 126);
        var dark = Vg.Darken(navy, 0.45f);

        // La camiseta que asoma.
        Skin(v, Vg.Col(252, 250, 244), 1.1f, new(-8, -35), new(8, -35), new(8, -22), new(0, -8), new(-8, -22));
        for (var i = 0; i < 5; i++)
            v.Curve(-7.4f + (i * 0.9f), -31 + (i * 4.2f), 0, -29 + (i * 4.2f), 7.4f - (i * 0.9f), -31 + (i * 4.2f), Vg.Col(70, 130, 190), 1.7f);
        foreach (var s in new[] { -1, 1 })
        {
            Skin(v, navy, 1.5f, new(s * 8, -36), new(s * 14.6f, -32), new(s * 18, -22), new(s * 17.4f, -8), new(s * 14.6f, -2.4f), new(s * 1.4f, -0.6f), new(s * 1.4f, -12), new(s * 5, -24));
            Skin(v, Vg.Lighten(navy, 0.14f), 1.3f, new(s * 6, -37), new(s * 14, -33.4f), new(s * 15.4f, -26), new(s * 10, -21.4f), new(s * 4.4f, -17), new(s * 7, -27));
            v.Curve(s * 13, -31, s * 13.6f, -26, s * 7, -21, Vg.Col(255, 246, 226), 1);
            for (var i = 0; i < 3; i++)
            {
                v.Circle(s * 5.6f, -14 + (i * 4.6f), 1.5f, Craft.Gold, dark, 0.8f);
                v.Circle((s * 5.6f) - 0.4f, -14.4f + (i * 4.6f), 0.5f, Craft.White);
            }

            Craft.Round(v, (s * 12.4f) - 2.6f, -11.4f, (s * 12.4f) + 2.6f, -9.4f, 0.8f, Vg.Darken(navy, 0.2f), dark, 0.8f);
        }

        // Pañuelo rojo al cuello.
        Skin(v, Vg.Col(222, 72, 76), 1.2f, new(-6.4f, -36), new(6.4f, -36), new(3.4f, -30), new(0, -28), new(-3.4f, -30));
        Skin(v, Vg.Col(222, 72, 76), 1, new(-1.4f, -30), new(1.4f, -30), new(4, -23.4f), new(0, -25), new(-4, -23.4f));
    }

    /// <summary>El retrato de la enfermera, que no es un moogle. El origen es el suelo.</summary>
    public static void Nurse(Vg v, float t, bool talk = false)
    {
        Behind(v, SeaCatalog.Nurse, t);
        PaissaPainter.Nurse(v.At(Vector2.Zero, 0, 1.5f), talk, t, false);
    }

    private static void Kitchen(Vg v, float t)
    {
        // Azulejos, cazos colgados y un puchero humeante.
        for (var y = -62; y < -20; y += 11)
        {
            for (var x = -55; x < 55; x += 11)
            {
                if ((x + y) % 2 == 0)
                    v.Rect(x, y, x + 10.4f, y + 10.4f, Vg.Col(255, 246, 226, 170));
            }
        }

        Craft.Round(v, -50, -124, 50, -120, 1.6f, Craft.Gold, Craft.L, 1.2f);
        Pan(v, -42, -120, 10, Vg.Col(214, 132, 92), t, 0);
        Pan(v, 42, -120, 11, Vg.Col(112, 118, 138), t, 1);
        Pan(v, 24, -120, 7, Vg.Col(214, 132, 92), t, 2);
        v.Line(-23, -120, -23, -103, Craft.L, 3.4f);
        v.Line(-23, -120, -23, -103, Steel, 1.8f);
        v.Ellipse(-23, -100, 4.4f, 5.4f, Steel, Craft.L, 1.2f);

        // Fogón.
        Craft.Block(v, -54, -34, -28, 0, 2, Vg.Col(206, 96, 82), 1.5f);
        Craft.Round(v, -50, -24, -32, -6, 2, Vg.Col(70, 52, 60), Craft.L, 1.2f);
        Craft.Flame(v, -41, -7, 6, 12, t, 1);
        Craft.Round(v, -55, -37, -27, -32, 1.4f, Steel, Craft.L, 1.2f);
        var pot = Vg.Col(120, 164, 198);
        Skin(v, pot, 1.4f, new(-52, -48), new(-30, -48), new(-31, -40), new(-34, -36), new(-48, -36), new(-51, -40));
        v.Ellipse(-41, -48, 11.6f, 2.6f, Vg.Lighten(pot, 0.3f), Craft.L, 1.2f);
        v.Ellipse(-41, -48, 8.6f, 1.6f, Vg.Col(240, 150, 80));
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.3f) + (i * 0.25f)) % 1;
            v.Circle(-41 + (MathF.Sin((k * 6) + i) * 4), -52 - (k * 34), 3 + (k * 5), Vg.Col(255, 255, 255, (int)(150 * MathF.Sin(k * MathF.PI))));
        }

        // Tarros en el otro lado.
        Craft.Wood(v, 28, -30, 55, -25, Craft.Oak);
        Jar(v, 35, -30, 6, 13, Vg.Col(240, 196, 110));
        Jar(v, 48, -30, 6, 16, Vg.Col(230, 104, 96));
        Craft.Wood(v, 30, -25, 54, 0, Vg.Darken(Craft.Oak, 0.1f));
        v.Line(42, -23, 42, -2, Craft.L, 1.1f);
        Craft.Knob(v, 39, -13, 1.4f);
        Craft.Knob(v, 45, -13, 1.4f);
    }

    private static void Pan(Vg v, float x, float y, float r, uint col, float t, int seed)
    {
        var p = v.At(new Vector2(x, y), MathF.Sin((t * 0.9f) + seed) * 0.05f);
        p.Line(0, 0, 0, 14, Craft.L, 4);
        p.Line(0, 0, 0, 14, Vg.Darken(col, 0.2f), 2.2f);
        p.Circle(0, 14 + r, r, col, Craft.L, 1.4f);
        p.Circle(0, 14 + r, r * 0.74f, Vg.Darken(col, 0.18f));
        p.Arc(0, 14 + r, r * 0.86f, r * 0.86f, 3.5f, 4.6f, Vg.Lighten(col, 0.6f), 1.6f);
    }

    private static void Jar(Vg v, float x, float y, float r, float h, uint col)
    {
        Craft.Round(v, x - r, y - h, x + r, y, 2, Vg.Col(232, 244, 250), Craft.L, 1.2f);
        Craft.Round(v, x - r + 1.2f, y - (h * 0.72f), x + r - 1.2f, y - 1.2f, 1.2f, col);
        Craft.Round(v, x - r - 0.6f, y - h - 3, x + r + 0.6f, y - h + 1, 1, Vg.Col(196, 116, 84), Craft.L, 1.1f);
        v.Line(x - (r * 0.5f), y - (h * 0.8f), x - (r * 0.5f), y - (h * 0.3f), Vg.Col(255, 255, 255, 190), 1.4f);
    }

    private static void Camp(Vg v, float t)
    {
        // Montañas, un pino, la tienda de campaña y un cartel.
        v.Fan(new Vector2(-30, -50), new Vector2[] { new(-56, -16), new(-56, -62), new(-38, -92), new(-22, -66), new(-6, -80), new(22, -44), new(40, -16) }, Vg.Col(140, 168, 200));
        v.Tri(-46.6f, -78, -38, -92, -28.4f, -76, Vg.Col(250, 252, 255));
        v.Fan(new Vector2(40, -40), new Vector2[] { new(0, -16), new(34, -70), new(44, -62), new(56, -78), new(56, -16) }, Vg.Col(120, 152, 184));
        v.Ellipse(-30, -118, 15, 5, Vg.Col(255, 255, 255, 220));
        v.Ellipse(-22, -122, 9, 6, Vg.Col(255, 255, 255, 220));
        v.Ellipse(34, -106, 13, 4, Vg.Col(255, 255, 255, 200));
        for (var i = 0; i < 4; i++)
        {
            var y = -14 - (i * 16f);
            var w = 16 - (i * 3.2f);
            v.Tri(-44 - w, y, -44 + w, y, -44, y - 24, Vg.Lighten(Vg.Col(74, 140, 100), i * 0.05f), Vg.Col(44, 88, 70), 1.2f);
        }

        // Cartel de caminos.
        Craft.Wood(v, 41, -72, 46, 0, Craft.Oak, 1, true);
        foreach (var (y, d) in new[] { (-66f, 1), (-50f, -1) })
        {
            v.Poly(d > 0 ? new Vector2[] { new(34, y - 5), new(49, y - 5), new(55, y), new(49, y + 5), new(34, y + 5) } : new Vector2[] { new(54, y - 5), new(39, y - 5), new(33, y), new(39, y + 5), new(54, y + 5) }, Vg.Lighten(Craft.Oak, 0.18f), Craft.L, 1.2f);
            v.Line(39, y - 1, 49, y - 1, Vg.Darken(Craft.Oak, 0.3f), 1.1f);
        }

        // Hoguera.
        v.Line(-49, 0, -31, -4, Craft.L, 6);
        v.Line(-49, 0, -31, -4, Craft.Oak, 3.8f);
        v.Line(-49, -4, -31, 0, Craft.L, 6);
        v.Line(-49, -4, -31, 0, Vg.Darken(Craft.Oak, 0.12f), 3.8f);
        Craft.Flame(v, -40, -3, 9, 20, t, 3);
        for (var i = 0; i < 4; i++)
            v.Ellipse(-50 + (i * 7), 2, 4, 2.6f, Vg.Col(170, 172, 180), Craft.L, 1);
    }

    private static void Library(Vg v, float t)
    {
        // Estanterías llenas y un globo.
        Span<uint> covers = [Vg.Col(206, 88, 92), Vg.Col(98, 144, 204), Vg.Col(232, 184, 98), Vg.Col(118, 176, 124), Vg.Col(172, 124, 204), Vg.Col(238, 224, 200)];
        Craft.Wood(v, -55, -132, 55, -127, Vg.Col(140, 92, 70));
        for (var row = 0; row < 4; row++)
        {
            var y = -104 + (row * 26f);
            v.Rect(-54, y - 23, 54, y, Vg.Col(92, 62, 62));
            var x = -52f;
            for (var i = 0; x < 50; i++)
            {
                var n = (row * 17) + i;
                var w = 4.6f + (n * 7 % 4);
                var h = 14 + (n * 5 % 7);
                if (n % 9 == 7)
                {
                    x += w;
                    continue;
                }

                var col = covers[(n * 5 + row) % 6];
                Craft.Round(v, x, y - h, x + w, y, 0.8f, col, Vg.Darken(col, 0.5f), 0.9f);
                v.Line(x + 1, y - h + 3, x + w - 1, y - h + 3, Vg.WithAlpha(Craft.Gold, 0.9f), 1.1f);
                x += w + 0.6f;
            }

            Craft.Wood(v, -55, y, 55, y + 3.4f, Vg.Col(140, 92, 70));
        }

        // Motas de polvo mágico y una vela.
        for (var i = 0; i < 5; i++)
            v.Star(-46 + (i * 23), -80 - (MathF.Sin((t * 0.8f) + (i * 2)) * 22), 2.4f * Twinkle(t, i), Vg.Col(255, 244, 190, 220), i);
        Craft.Wood(v, -54, -24, -30, -20, Craft.Oak);
        v.Line(-50, -20, -50, 1, Craft.L, 3.4f);
        v.Line(-34, -20, -34, 1, Craft.L, 3.4f);
        for (var i = 0; i < 3; i++)
            Craft.Round(v, -52 + i, -28 - (i * 4), -36 + i, -24 - (i * 4), 0.8f, covers[i], Craft.L, 1);
        Craft.Candle(v, -35, -24, 2.4f, 12, t, 2);
    }

    private static void Stage(Vg v, float t)
    {
        // Escenario con cortinas, foco y notas.
        v.Poly(new Vector2[] { new(-7, Top + 2), new(7, Top + 2), new(40, -14), new(-40, -14) }, Vg.Col(255, 240, 190, 60 + (int)(14 * MathF.Sin(t * 1.4f))));
        for (var y = 0; y < 3; y++)
            v.Line(-Half, -11 + (y * 5), Half, -11 + (y * 5), Vg.Col(140, 92, 66, 170), 1);
        var red = Vg.Col(206, 66, 92);
        foreach (var s in new[] { -1, 1 })
        {
            for (var i = 0; i < 4; i++)
            {
                var x = s * (54 - (i * 6f));
                var end = s * (55 - (i * 3.6f));
                v.Poly(new Vector2[] { new(x - 3.4f, -124), new(x + 3.4f, -124), new(end + 2.6f, -14), new(end - 2.6f, -14) }, i % 2 == 0 ? red : Vg.Darken(red, 0.2f), Vg.Darken(red, 0.45f), 0.9f);
            }

            v.Ellipse(s * 48, -58, 10, 2.6f, Craft.Gold, Craft.L, 1.1f);
        }

        for (var i = 0; i < 7; i++)
            v.Ellipse(-48 + (i * 16), -124, 9, 9 + (i % 2 * 2), i % 2 == 0 ? red : Vg.Darken(red, 0.12f), Vg.Darken(red, 0.45f), 1.1f);
        Craft.Round(v, -54, -134, 54, -126, 2, Craft.Gold, Craft.L, 1.3f);
        Craft.Notes(v, 34, -96, t, 7);
        Craft.Notes(v, -36, -84, t + 1.4f, 6);
        for (var i = 0; i < 4; i++)
        {
            v.Ellipse(-42 + (i * 28), 3, 5, 4, Vg.Col(255, 232, 160), Craft.L, 1.1f);
            v.Ellipse(-42 + (i * 28), 5, 6.4f, 3, Vg.Col(120, 84, 96), Craft.L, 1.1f);
        }
    }

    private static void PostOffice(Vg v, float t)
    {
        // Casillero de cartas, un buzón y paquetes.
        Craft.Block(v, -53, -126, 53, -76, 1.6f, Craft.Oak, 1.5f);
        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 6; x++)
            {
                var (px, py) = (-50 + (x * 17f), -122 + (y * 22.4f));
                Craft.Round(v, px, py, px + 15, py + 19, 0.8f, Vg.Darken(Craft.Oak, 0.5f), Craft.L, 0.9f);
                if ((x + (y * 2)) % 3 == 2)
                    continue;
                Envelope(v, px + 7.5f, py + 13, 5.6f, (x + y) % 2 == 0 ? Vg.Col(255, 250, 238) : Vg.Col(250, 226, 200), ((x * 3) + y) % 3 - 1);
            }
        }

        // Buzón rojo con pompón.
        var red = Vg.Col(222, 76, 80);
        Craft.Round(v, -44, -20, -36, 1, 1, Vg.Col(120, 108, 126), Craft.L, 1.2f);
        Skin(v, red, 1.5f, new(-54, -20), new(-54, -42), new(-50, -51), new(-40, -54), new(-30, -51), new(-26, -42), new(-26, -20));
        Craft.Round(v, -48, -42, -32, -38, 1, Vg.Col(80, 40, 50), Craft.L, 1.1f);
        Envelope(v, -40, -30, 6, Vg.Col(255, 246, 228), 0);
        v.Line(-40, -54, -40, -59, Craft.L, 1.4f);
        v.Circle(-40, -61, 3.4f, Craft.Gold, Craft.L, 1.1f);

        // Paquetes.
        Parcel(v, 42, 1, 13, 17, Vg.Col(222, 176, 124), red);
        Parcel(v, 45, -16, 9, 12, Vg.Col(236, 200, 150), Vg.Col(98, 148, 204));

        // Una carta que vuela sola.
        var k = (t * 0.16f) % 1;
        var fly = v.At(new Vector2(60 - (k * 120), -66 + (MathF.Sin(k * 12) * 5)), MathF.Sin(t * 3) * 0.2f);
        foreach (var s in new[] { -1, 1 })
            fly.At(new Vector2(s * 6, -2), s * MathF.Sin(t * 14) * 0.6f).Ellipse(s * 5, -1, 5.4f, 2.6f, Vg.Col(255, 255, 255), Craft.L, 0.9f);
        Envelope(fly, 0, 0, 6, Vg.Col(255, 240, 214), 0);
    }

    private static void Envelope(Vg v, float x, float y, float r, uint col, int turn)
    {
        var e = v.At(new Vector2(x, y), turn * 0.14f);
        Craft.Round(e, -r, -r * 0.7f, r, r * 0.7f, 0.6f, col, Craft.L, 0.9f);
        e.Line(-r, -r * 0.66f, 0, r * 0.14f, Vg.Darken(col, 0.4f), 0.9f);
        e.Line(r, -r * 0.66f, 0, r * 0.14f, Vg.Darken(col, 0.4f), 0.9f);
        e.Circle(0, r * 0.14f, r * 0.24f, Vg.Col(222, 76, 80));
    }

    private static void Parcel(Vg v, float x, float y, float half, float h, uint col, uint ribbon)
    {
        Craft.Block(v, x - half, y - h, x + half, y, 1.2f, col, 1.4f);
        v.Rect(x - 2, y - h, x + 2, y, ribbon);
        v.Rect(x - half + 0.8f, y - (h * 0.6f), x + half - 0.8f, y - (h * 0.6f) + 3, ribbon);
        MogPainter.Ribbon(v, x, y - h - 1, 0.42f, ribbon, Craft.L, false);
    }

    private static void Palace(Vg v, float t)
    {
        // Columnas, cortinajes, blasón y alfombra.
        v.Rect(-22, -14, 22, Low, Vg.Col(206, 88, 106));
        v.Line(-22, -14, -26, Low, Craft.Gold, 2);
        v.Line(22, -14, 26, Low, Craft.Gold, 2);
        var marble = Vg.Col(252, 250, 248);
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Round(v, (s * 43) - 7, -116, (s * 43) + 7, -14, 1, marble, Craft.L, 1.4f);
            for (var i = -1; i <= 1; i++)
                v.Line((s * 43) + (i * 4), -112, (s * 43) + (i * 4), -18, Vg.Col(206, 200, 214), 1.3f);
            Craft.Round(v, (s * 43) - 10, -124, (s * 43) + 10, -115, 2, Craft.Gold, Craft.L, 1.3f);
            Craft.Round(v, (s * 43) - 10, -21, (s * 43) + 10, -13, 2, Craft.Gold, Craft.L, 1.3f);
        }

        var blue = Vg.Col(98, 112, 196);
        for (var i = 0; i < 5; i++)
        {
            v.Ellipse(-40 + (i * 20), -129, 12, 11, i % 2 == 0 ? blue : Vg.Lighten(blue, 0.12f), Craft.L, 1.2f);
            v.Arc(-40 + (i * 20), -129, 10, 9, 0.4f, 2.7f, Craft.Gold, 1.6f);
        }

        for (var i = 0; i < 5; i++)
        {
            var tw = Twinkle(t, i * 1.7f);
            v.Star(-30 + (i * 15), -100 + (i % 2 * 12), 2 + (tw * 3), Vg.Col(255, 226, 140, (int)(230 * tw)), 0);
        }
    }

    private static void Forge(Vg v, float t)
    {
        // Muro de piedra, fragua encendida, herramientas y chispas.
        for (var y = 0; y < 8; y++)
        {
            for (var x = -4; x < 4; x++)
            {
                var px = (x * 17f) + (y % 2 * 8.5f);
                var tone = Vg.Mix(Vg.Col(124, 102, 108), Vg.Col(102, 82, 92), (((x * 5) + (y * 3) + 40) % 5) / 4f);
                v.Rect(MathF.Max(-Half + 1, px + 0.6f), -134 + (y * 15), MathF.Min(Half - 1, px + 16.2f), -120.4f + (y * 15), tone);
            }
        }

        var glow = 0.75f + (0.25f * MathF.Sin(t * 3));
        v.Ellipse(-34, -44, 34, 46, Vg.Col(255, 140, 50, (int)(60 * glow)));
        Skin(v, Vg.Col(146, 124, 126), 1.5f, new(-55, 0), new(-55, -58), new(-46, -76), new(-36, -80), new(-24, -74), new(-16, -58), new(-16, 0));
        Skin(v, Vg.Col(60, 36, 44), 1.4f, new(-49, -10), new(-49, -44), new(-43, -56), new(-35, -59), new(-27, -55), new(-22, -44), new(-22, -10));
        v.Ellipse(-36, -16, 13, 6, Vg.Col(226, 84, 50));
        for (var i = 0; i < 5; i++)
            v.Circle(-46 + (i * 5), -14 - (i % 2 * 2), 3.6f, i % 2 == 0 ? Vg.Col(120, 60, 60) : Vg.Mix(Vg.Col(240, 110, 60), Vg.Col(255, 200, 90), glow));
        Craft.Flame(v, -36, -16, 18, 36, t, 0);
        Craft.Flame(v, -44, -14, 8, 18, t, 2);
        for (var i = 0; i < 7; i++)
        {
            var k = ((t * 0.5f) + (i * 0.143f)) % 1f;
            v.Circle(-34 + (MathF.Sin((i * 2.3f) + (t * 1.5f)) * 16), -40 - (k * 84), 1.9f * (1 - k), Vg.Col(255, 215, 110, (int)(240 * (1 - k))));
        }

        // Percha con unas tenazas, una espada y una herradura.
        Craft.Wood(v, 14, -122, 53, -117, Craft.Oak);
        foreach (var s in new[] { -1, 1 })
        {
            v.Curve(22 + (s * 1), -118, 22 + (s * 5), -106, 22 + (s * -1), -96, Craft.L, 3);
            v.Curve(22 + (s * 1), -118, 22 + (s * 5), -106, 22 + (s * -1), -96, Steel, 1.5f);
        }

        v.Poly(new Vector2[] { new(32.6f, -108), new(37.4f, -108), new(37.4f, -78), new(35, -73), new(32.6f, -78) }, Steel, Craft.L, 1.2f);
        v.Line(35, -106, 35, -80, Vg.Lighten(Steel, 0.6f), 1.1f);
        Craft.Round(v, 29, -110.6f, 41, -107, 1, Craft.Gold, Craft.L, 1.1f);
        v.Line(35, -118, 35, -111, Leather, 2.8f);
        v.Arc(47.4f, -104, 5, 6.4f, 2.4f, 7, Craft.L, 4.6f);
        v.Arc(47.4f, -104, 5, 6.4f, 2.4f, 7, Steel, 2.6f);
    }

    private static void Museum(Vg v, float t)
    {
        // Cortinaje, un cuadro, un jarrón antiguo y una vitrina con un fósil.
        var red = Vg.Col(176, 62, 82);
        for (var i = 0; i < 6; i++)
            v.Ellipse(-46 + (i * 18.4f), -130, 10.6f, 11 + (i % 2 * 2), i % 2 == 0 ? red : Vg.Darken(red, 0.13f), Vg.Darken(red, 0.5f), 1.1f);
        Craft.Round(v, -54, -136, 54, -131, 1.6f, Craft.Gold, Craft.L, 1.2f);

        // Cuadro del mar.
        Craft.Round(v, -52, -114, -26, -84, 1.4f, Craft.Gold, Craft.L, 1.4f);
        v.Rect(-48.6f, -110.6f, -29.4f, -87.4f, Vg.Col(168, 216, 240));
        v.Rect(-48.6f, -97, -29.4f, -87.4f, Vg.Col(74, 146, 196));
        v.Circle(-35, -105, 2.8f, Vg.Col(255, 232, 140));
        v.Tri(-44, -96, -37, -96, -41, -105, Vg.Col(255, 255, 255));
        v.Poly(new Vector2[] { new(-46, -96), new(-35, -96), new(-37, -92), new(-44, -92) }, Vg.Col(170, 104, 70));

        // Jarrón en su pedestal.
        var marble = Vg.Col(244, 240, 234);
        Craft.Block(v, -53, -26, -29, 0, 1, marble, 1.4f);
        Craft.Round(v, -55, -31, -27, -25, 1.2f, Vg.Lighten(marble, 0.3f), Craft.L, 1.3f);
        Craft.Round(v, -48, -20, -34, -14, 0.8f, Craft.Gold, Craft.L, 1);
        var vase = Vg.Col(84, 144, 196);
        foreach (var s in new[] { -1, 1 })
            v.Arc(-41 + (s * 8.4f), -53, 4.4f, 6, s > 0 ? -1.7f : 1.4f, s > 0 ? 1.7f : 4.9f, Craft.L, 2.6f);
        Skin(v, vase, 1.4f, new(-46, -32), new(-51, -42), new(-51, -51), new(-46, -58), new(-45, -64), new(-37, -64), new(-36, -58), new(-31, -51), new(-31, -42), new(-36, -32));
        v.Ellipse(-41, -64, 6.6f, 2.2f, Vg.Darken(vase, 0.3f), Craft.L, 1.2f);
        v.Curve(-50.4f, -50, -41, -47.6f, -31.6f, -50, Craft.Gold, 2.2f);
        v.Curve(-50, -40, -41, -37.6f, -32, -40, Craft.Gold, 2.2f);
        for (var i = 0; i < 4; i++)
            v.Tri(-49 + (i * 4.6f), -47, -45.4f + (i * 4.6f), -47, -47.2f + (i * 4.6f), -42.6f, Vg.Col(250, 240, 214));

        // Fósil de caracola en la pared.
        Craft.Round(v, 28, -112, 53, -86, 1.4f, Craft.Walnut, Craft.L, 1.4f);
        Craft.Round(v, 31, -109, 50, -89, 1, Vg.Col(226, 206, 172));
        for (var i = 0; i < 3; i++)
            v.Arc(40.5f, -99, 8 - (i * 2.6f), 7.6f - (i * 2.6f), i * 1.4f, (i * 1.4f) + 5.2f, Vg.Col(150, 116, 92), 1.9f - (i * 0.3f));
        v.Star(47, -106, 4 * Twinkle(t, 1), Vg.Col(255, 255, 255, 230), 0.3f);
    }

    // ---------------- Lo que llevan ----------------

    /// <summary>Dónde se le ve: en su retrato (con un yunque pequeño), por la calle o en su fragua (con el yunque de verdad).</summary>
    public enum Place
    {
        Portrait,
        Street,
        Forge,
    }

    /// <summary>Dónde da el martillo en el yunque de la fragua, en sus medidas.</summary>
    private static readonly Vector2 ForgeHit = new(52, -52);

    /// <summary>Cómo coloca las manos para sujetar lo suyo.</summary>
    public static void Hold(ref MogPose pose, string id, float t, Place place = Place.Portrait)
    {
        if (place == Place.Street && (id is "mogferro" or "pomkin" or "relikupo"))
        {
            // Por la calle lo llevan más bajo, para no taparse la cara al andar.
            pose.HandR = id switch { "mogferro" => new Vector2(23, -31), "pomkin" => new Vector2(26, -29), _ => new Vector2(26, -28) };
            pose.ReachR = 1;
            return;
        }

        switch (id)
        {
            case TownMap.Stallkeeper:
            {
                // Enseña el género con una mano, y con la otra saluda de vez en cuando.
                pose.HandR = new Vector2(30, -45 + (MathF.Sin(t * 2.2f) * 2.4f));
                pose.ReachR = 1;
                var wave = t % 7;
                if (wave < 1.8f)
                {
                    var k = MathF.Sin(wave / 1.8f * MathF.PI);
                    pose.HandL = Vector2.Lerp(new Vector2(-22, -28), new Vector2(-29 + (MathF.Sin(t * 13) * 3), -52), MathF.Min(1, k * 2));
                    pose.ReachL = MathF.Min(1, k * 2);
                }

                break;
            }

            case "mogferro":
            {
                // Un martillazo de vez en cuando.
                var k = (t * 0.55f) % 1;
                var up = k < 0.5f ? MathF.Sin(k * 2 * MathF.PI) : 0;
                pose.HandR = place == Place.Forge ? new Vector2(27, -36 - (up * 18)) : new Vector2(25, -30 - (up * 12));
                pose.ReachR = 1;
                break;
            }

            case "relikupo":
                pose.HandR = new Vector2(25, -36 + (MathF.Sin(t * 1.6f) * 1.5f));
                pose.ReachR = 1;
                break;

            case "pukla":
                pose.HandR = new Vector2(25 + (MathF.Sin(t * 2.4f) * 2), -32 + (MathF.Cos(t * 2.4f) * 1.4f));
                pose.ReachR = 1;
                break;

            case "kupalo":
                pose.HandL = new Vector2(-10, -23);
                pose.HandR = new Vector2(10, -23);
                pose.ReachL = pose.ReachR = 1;
                break;

            case "pomkin":
                pose.HandR = new Vector2(24, -42 + (MathF.Sin(t * 5) * 2));
                pose.ReachR = 1;
                break;
        }
    }

    private static void HammerAt(Vg h)
    {
        h.Line(0, 9, 0, -17, Craft.L, 5);
        h.Line(0, 9, 0, -17, Craft.Oak, 3);
        Craft.Block(h, -9, -25, 9, -14, 1.6f, Steel, 1.5f);
        Craft.Round(h, -10.6f, -26, -7, -13, 1, Vg.Darken(Steel, 0.14f), Craft.L, 1.2f);
        Craft.Round(h, 7, -26, 10.6f, -13, 1, Vg.Darken(Steel, 0.14f), Craft.L, 1.2f);
    }

    /// <summary>Mandil de cuero con peto, bolsillo y remaches: es ropa, así que va con el cuerpo y por debajo de los brazos.</summary>
    internal static void Apron(Vg v)
    {
        var dark = Vg.Darken(Leather, 0.45f);
        v.Line(-9, -33, -13, -37, dark, 2.6f);
        v.Line(9, -33, 13, -37, dark, 2.6f);
        Skin(v, Leather, 1.4f, new(-9.4f, -34), new(9.4f, -34), new(11.4f, -25), new(16, -21), new(15.4f, -9), new(8, -6.4f), new(-8, -6.4f), new(-15.4f, -9), new(-16, -21), new(-11.4f, -25));
        Craft.Round(v, -7, -19, 7, -10, 1.4f, Vg.Darken(Leather, 0.14f), dark, 1.1f);
        v.Line(-7, -16.6f, 7, -16.6f, Vg.Lighten(Leather, 0.35f), 1);
        foreach (var s in new[] { -1, 1 })
        {
            v.Circle(s * 8, -32, 1.4f, Craft.Gold, dark, 0.7f);
            v.Line(s * 14, -20, s * 13.6f, -10, Vg.WithAlpha(Vg.Lighten(Leather, 0.4f), 0.8f), 1);
        }
    }

    /// <summary>Chaleco abierto de feriante, con ribete dorado, fajín y su borla.</summary>
    internal static void Vest(Vg v)
    {
        var col = Vg.Col(94, 68, 140);
        var dark = Vg.Darken(col, 0.45f);
        foreach (var s in new[] { -1, 1 })
        {
            Skin(v, col, 1.4f, new(s * 8, -35), new(s * 14, -31), new(s * 17, -22), new(s * 16.4f, -9), new(s * 7, -7), new(s * 5, -18), new(s * 4.4f, -28));
            v.Curve(s * 7.6f, -34, s * 3.4f, -24, s * 7, -8, Vg.Darken(Craft.Gold, 0.4f), 2.4f);
            v.Curve(s * 7.6f, -34, s * 3.4f, -24, s * 7, -8, Craft.Gold, 1.3f);
            v.Star(s * 11.4f, -23, 2.3f, Vg.Col(255, 232, 150), 0.2f);
            v.Circle(s * 11.6f, -15.4f, 1, Vg.Col(255, 232, 150));
        }

        var sash = Vg.Col(206, 62, 78);
        Skin(v, sash, 1.3f, new(-16.6f, -12), new(0, -9.4f), new(16.6f, -12), new(16, -6.4f), new(0, -3.6f), new(-16, -6.4f));
        v.Curve(-15, -9, 0, -6, 15, -9, Vg.WithAlpha(dark, 0.6f), 0.9f);
        Skin(v, sash, 1.2f, new(-9, -7), new(-5.4f, -6.4f), new(-6, 2), new(-10.6f, 1.4f));
        v.Line(-10.4f, 1.6f, -6, 2, Craft.Gold, 1.6f);
        v.Circle(-7.4f, -7.4f, 2.5f, Craft.Gold, dark, 0.9f);
    }

    /// <summary>Lo que va enseñando quien atiende el bazar, por turnos.</summary>
    private static readonly string[] Shown = { "food_starcandy", "toy_wand", "food_pomcake", "toy_rocket", "food_goldnut" };

    /// <summary>Lo que lleva en la mano, por delante.</summary>
    public static void Front(Vg v, MogLook look, MogPose pose, string id, float t, Place place = Place.Portrait)
    {
        var (left, right, r) = MogPainter.HandsAt(look, pose);
        switch (id)
        {
            case TownMap.Stallkeeper:
            {
                // Lo que vende, en alto; cada pocos segundos saca otra cosa, con un destello.
                var turn = t / 6;
                var u = turn % 1 * 6;
                var pop = u < 0.35f ? 0.3f + (u / 0.35f * 0.9f) : u < 0.5f ? 1.2f - ((u - 0.35f) / 0.15f * 0.2f) : 1;
                var e = v.At(right + new Vector2(1, -12), MathF.Sin(t * 2.2f) * 0.1f, 0.72f * pop);
                ItemPainter.Icon(e, Shown[(int)turn % Shown.Length], t);
                if (u < 0.6f)
                {
                    for (var i = 0; i < 6; i++)
                    {
                        var (s, c) = MathF.SinCos(i * MathF.Tau / 6);
                        v.Star(right.X + (c * (9 + (u * 22))), right.Y - 12 + (s * (9 + (u * 22))), 3.4f * (1 - (u / 0.6f)), Vg.Col(255, 240, 170), u * 2);
                    }
                }

                TacklePainter.Fist(v, look, right, r, t);
                break;
            }

            case "pukla":
            {
                // Cuchara de palo con un poco de salsa.
                var e = v.At(right, 0.3f + (MathF.Sin(t * 2.4f) * 0.1f));
                e.Line(0, 9, 0, -20, Craft.L, 4.4f);
                e.Line(0, 9, 0, -20, Craft.Oak, 2.6f);
                e.Ellipse(0, -25, 5.6f, 7.4f, Craft.Oak, Craft.L, 1.3f);
                e.Ellipse(0, -25.6f, 3.8f, 5.2f, Vg.Col(232, 112, 76));
                e.Ellipse(-1.2f, -28, 1.2f, 1.7f, Vg.Col(255, 220, 190));
                TacklePainter.Fist(v, look, right, r, t);
                break;
            }

            case "kupalo":
            {
                // Libro abierto, que hojea con las dos manos.
                var mid = (left + right) / 2;
                var e = v.At(mid + new Vector2(0, -2));
                var cover = Vg.Col(172, 84, 96);
                foreach (var s in new[] { -1, 1 })
                {
                    e.Poly(new Vector2[] { new(0, 9), new(0, -7), new(s * 17, -10), new(s * 17, 6) }, cover, Craft.L, 1.4f);
                    e.Poly(new Vector2[] { new(0, 6.6f), new(0, -8), new(s * 15, -10.6f), new(s * 15, 4) }, Vg.Col(255, 250, 236), Vg.Col(190, 166, 140), 1);
                    for (var i = 0; i < 3; i++)
                        e.Line(s * 3, -4 + (i * 3.4f), s * 12.4f, -5.8f + (i * 3.4f), Vg.Col(170, 150, 140), 1);
                }

                var turn = (t * 0.35f) % 1;
                if (turn < 0.3f)
                {
                    var k = MathF.Cos(turn / 0.3f * MathF.PI);
                    e.Poly(new Vector2[] { new(0, 6.6f), new(0, -8), new(k * 14, -11 - ((1 - MathF.Abs(k)) * 6)), new(k * 14, 4 - ((1 - MathF.Abs(k)) * 6)) }, Vg.Col(255, 254, 246), Vg.Col(190, 166, 140), 1);
                }

                TacklePainter.Fist(v, look, left, r, t);
                TacklePainter.Fist(v, look, right, r, t);
                break;
            }

            case "pomkin":
                Envelope(v.At(right + new Vector2(2, -9), 0.16f), 0, 0, 9.4f, Vg.Col(255, 250, 238), 0);
                TacklePainter.Fist(v, look, right, r, t);
                break;

            case "mogferro":
            {
                if (place == Place.Street)
                {
                    // De paseo, el martillo al hombro.
                    var s = v.At(right, 0.5f + pose.Tilt);
                    HammerAt(s);
                    TacklePainter.Fist(v, look, right, r, t);
                    break;
                }

                // Yunque con una espada al rojo encima.
                var iron = Vg.Col(116, 122, 142);
                if (place == Place.Portrait)
                {
                Craft.Wood(v, 27, -10, 53, 3, Craft.Oak);
                v.Ellipse(40, -10, 13, 2.6f, Vg.Lighten(Craft.Oak, 0.24f), Craft.L, 1.2f);
                Skin(v, iron, 1.5f, new(25, -26), new(31, -30), new(55, -30), new(55, -25), new(47, -22), new(46, -15), new(51, -11), new(29, -11), new(34, -15), new(33, -22));
                v.Line(32, -28.4f, 53, -28.4f, Vg.Lighten(iron, 0.55f), 1.4f);
                }

                var k = (t * 0.55f) % 1;
                var hot = Vg.Mix(Vg.Col(240, 95, 40), Vg.Col(255, 214, 110), 0.5f + (0.5f * MathF.Sin(t * 4)));
                if (place == Place.Portrait)
                    v.Poly(new Vector2[] { new(28, -34), new(50, -34), new(55, -32), new(50, -30), new(28, -30) }, hot, Vg.Darken(hot, 0.45f), 1.1f);
                if (k is > 0.5f and < 0.72f)
                {
                    var f = (k - 0.5f) / 0.22f;
                    var o = place == Place.Forge ? ForgeHit : new Vector2(38, -34);
                    for (var i = 0; i < 7; i++)
                    {
                        var a = -0.3f - (i * 0.42f);
                        v.Line(o.X + (MathF.Cos(a) * (4 + (f * 12))), o.Y + (MathF.Sin(a) * (4 + (f * 12))), o.X + (MathF.Cos(a) * (8 + (f * 15))), o.Y + (MathF.Sin(a) * (8 + (f * 15))), Vg.Col(255, 226, 120, (int)(255 * (1 - f))), 1.5f);
                    }
                }

                // Martillo.
                var up = k < 0.5f ? MathF.Sin(k * 2 * MathF.PI) : 0;
                HammerAt(v.At(right, (place == Place.Forge ? 1.25f : 0.86f) - (up * 0.9f)));
                TacklePainter.Fist(v, look, right, r, t);
                break;
            }

            case "relikupo":
            {
                // Lupa de latón.
                var e = v.At(right, 0.5f);
                e.Line(0, 9, 0, -8, Craft.L, 5);
                e.Line(0, 9, 0, -8, Craft.Walnut, 3);
                Craft.Knob(e, 0, 10, 2.4f);
                e.Circle(0, -18, 10.4f, Vg.Col(206, 236, 250, 120), Craft.L, 4.4f);
                e.Circle(0, -18, 10.4f, 0, Craft.Gold, 2.4f);
                e.Arc(0, -18, 6.8f, 6.8f, 3.1f, 4.4f, Vg.Col(255, 255, 255, 230), 1.8f);
                e.Star(5, -25, 3.6f * Twinkle(t, 0), Vg.Col(255, 255, 255, 230), 0.2f);
                TacklePainter.Fist(v, look, right, r, t);
                break;
            }
        }
    }
}
