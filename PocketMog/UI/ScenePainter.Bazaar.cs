using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El Bazar Kupo: el puesto de la calle y el mismo puesto visto de cerca, con todo su género.</summary>
public static partial class ScenePainter
{
    private static readonly uint StallRed = Vg.Col(206, 62, 78);
    private static readonly uint StallViolet = Vg.Col(104, 76, 150);
    private static readonly uint StallWood = Vg.Col(172, 112, 72);

    /// <summary>Suelo de la trasera del puesto, de cerca (quien vende se sube a una tarima detrás del mostrador).</summary>
    private const float StallLine = 262;

    // ---------------- Piezas ----------------

    /// <summary>
    /// Toldo a rayas: la tela cae de la viga (<paramref name="top"/>) al borde (<paramref name="low"/>), con ondas que mueve el aire, ribete
    /// dorado y borlas. <paramref name="inset"/>: lo que se estrecha arriba por cada lado.
    /// </summary>
    private static void Canopy(Vg v, float half, float top, float low, float inset, int stripes, uint cloth, float t, bool snow, float k = 1)
    {
        var line = Ink(cloth);
        var (d, e) = (half * 2 / stripes, (half - inset) * 2 / stripes);
        var h = low - top;

        // Las ondas del borde, por debajo de la tela.
        for (var i = 0; i < stripes; i++)
        {
            var x = -half + (i * d);
            var col = Vg.Darken(i % 2 == 0 ? cloth : Craft.Linen, 0.12f);
            var air = MathF.Sin((t * 1.5f) + (i * 0.7f)) * 0.9f * k;
            v.Fan(new Vector2(x + (d / 2), low + k), Craft.Soft(new(x + 0.3f, low - k), new(x + d - 0.3f, low - k), new(x + d - 0.5f + air, low + (5 * k)), new(x + (d * 0.72f) + air, low + (9.6f * k)), new(x + (d / 2) + air, low + (11 * k)), new(x + (d * 0.28f) + air, low + (9.6f * k)), new(x + 0.5f + air, low + (5 * k))), col, line, 1.1f * k);
        }

        for (var i = 0; i < stripes; i++)
        {
            var (x0, x1) = (-half + (i * d), -half + ((i + 1) * d));
            var (k0, k1) = (-half + inset + (i * e), -half + inset + ((i + 1) * e));
            var col = i % 2 == 0 ? cloth : Craft.Linen;
            v.Poly(new Vector2[] { new(k0, top), new(k1, top), new(x1, low), new(x0, low) }, col, line, 0.9f * k);

            // Cada paño se hunde un poco: más claro donde le da el sol y más oscuro en la costura.
            v.Poly(new Vector2[] { new(k0 + (e * 0.72f), top + k), new(k1 - 0.4f, top + k), new(x1 - 0.4f, low - k), new(x0 + (d * 0.72f), low - k) }, Vg.WithAlpha(Vg.Darken(col, 0.34f), 0.3f));
            v.Line(k0 + (e * 0.3f), top + (h * 0.14f), x0 + (d * 0.3f), low - (h * 0.2f), Vg.WithAlpha(Craft.White, i % 2 == 0 ? 0.34f : 0.8f), 1.7f * k);
        }

        v.Poly(new Vector2[] { new(-half + inset, top), new(half - inset, top), new(half - (inset * 0.62f), top + (h * 0.36f)), new(-half + (inset * 0.62f), top + (h * 0.36f)) }, Vg.WithAlpha(Vg.Darken(cloth, 0.5f), 0.16f));

        // Ribete y borlas.
        v.Line(-half - k, low, half + k, low, Ink(Craft.Gold), 3.6f * k);
        v.Line(-half - k, low, half + k, low, Craft.Gold, 2 * k);
        for (var i = 0; i <= stripes; i++)
        {
            var x = -half + (i * d);
            var air = MathF.Sin((t * 1.5f) + (i * 0.7f)) * 1.1f * k;
            v.Line(x, low, x + air, low + (6 * k), Ink(Craft.Gold), 2.4f * k);
            v.Line(x, low, x + air, low + (6 * k), Craft.Gold, 1.3f * k);
            v.Circle(x + air, low + (7 * k), 1.7f * k, Craft.Gold, Ink(Craft.Gold), 0.8f * k);
        }

        Craft.Wood(v, -half + inset - (4 * k), top - (4 * k), half - inset + (4 * k), top + (2 * k), StallWood, 1.6f, false, 1.4f * k);
        foreach (var s in new[] { -1, 1 })
            Craft.Knob(v, s * (half - inset + (5 * k)), top - k, 3 * k);
        if (!snow)
            return;

        // Nieve encima, con sus carámbanos.
        var w = half - (inset * 0.7f);
        for (var i = 0; i <= 14; i++)
        {
            var u = (i / 7f) - 1;
            v.Ellipse(u * w, top + (h * 0.06f) + (MathF.Abs(u) * h * 0.08f), 11 * k, (4.6f + (Rnd(i, 71) * 2.6f)) * k, Vg.Col(248, 252, 255));
        }

        v.Curve(-w, top + (h * 0.24f), 0, top + (h * 0.3f), w, top + (h * 0.24f), Vg.Col(196, 214, 236, 170), 1.6f * k);
        for (var i = 0; i < 9; i++)
        {
            var x = -half + ((i + 0.5f) * half * 2 / 9);
            v.Tri(x - (1.4f * k), low + (8 * k), x + (1.4f * k), low + (8 * k), x, low + ((14 + (i % 3 * 3)) * k), Vg.Col(226, 242, 255, 225));
        }
    }

    /// <summary>La moneda grande del Bazar Kupo, con su corazón y un brillo que la cruza.</summary>
    private static void StallCoin(Vg v, float r, float t)
    {
        v.Circle(0, 0, r, Craft.Gold, Ink(Craft.Gold), r * 0.13f);
        for (var i = 0; i < 16; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 16);
            v.Line(c * r * 0.83f, s * r * 0.83f, c * r * 0.95f, s * r * 0.95f, Vg.Darken(Craft.Gold, 0.3f), r * 0.07f);
        }

        v.Circle(0, 0, r * 0.76f, Vg.Lighten(Craft.Gold, 0.3f), Vg.Darken(Craft.Gold, 0.28f), r * 0.07f);
        v.Heart(0, -r * 0.16f, r * 0.46f, Vg.Darken(StallRed, 0.2f));
        v.Heart(-r * 0.03f, -r * 0.2f, r * 0.4f, Vg.Lighten(StallRed, 0.1f));
        v.Ellipse(-r * 0.18f, -r * 0.3f, r * 0.1f, r * 0.07f, Vg.Col(255, 255, 255, 220));
        v.Arc(0, 0, r * 0.6f, r * 0.6f, 3.5f, 4.5f, Vg.Col(255, 255, 255, 220), r * 0.09f);
        var g = MathF.Max(0, MathF.Sin(t * 1.3f) - 0.6f) * 2.5f;
        if (g > 0)
            v.Star(r * 0.62f, -r * 0.62f, r * 0.42f * g, Vg.Col(255, 255, 255, 240), t * 0.5f);
    }

    /// <summary>Un objeto de la tienda apoyado en (x, y), de <paramref name="size"/> unidades de alto.</summary>
    private static void Ware(Vg v, float x, float y, string id, float size, float t)
    {
        // Lo del huerto se dibuja suelto, sin el recuadro de cielo de su icono.
        if (id == "gdec_fence_pom")
            GardenPainter.Fence(v.At(new Vector2(x, y), 0, size / 40), id, -20, 20, 0, t, glow: false);
        else if (id.StartsWith("gdec_", StringComparison.Ordinal))
            GardenPainter.Object(v.At(new Vector2(x, y), 0, size / (id == "gdec_balloon" ? 112 : 72)), id, t, glow: false);
        else
            ItemPainter.Icon(v.At(new Vector2(x, y - (size / 2)), 0, size / 32), id, t);
    }

    /// <summary>Etiqueta de precio: cartoncito con su cordel y un sello dibujado.</summary>
    private static void PriceTag(Vg v, float x, float y, float k, float turn = 0.06f)
    {
        var p = v.At(new Vector2(x, y), turn, k);
        p.Poly(new Vector2[] { new(-7, -3.6f), new(5, -3.6f), new(8.4f, 0), new(5, 3.6f), new(-7, 3.6f) }, Craft.Linen, Craft.L, 1.1f);
        p.Circle(5, 0, 1, Craft.L);
        p.Heart(-4, -0.6f, 1.9f, StallRed);
        p.Line(-1, -1, 3, -1, Vg.Col(150, 120, 120), 0.9f);
        p.Line(-1, 1.2f, 2, 1.2f, Vg.Col(150, 120, 120), 0.9f);
    }

    /// <summary>Montón de fruta del país (manzanas, naranjas y uvas).</summary>
    private static void FruitHeap(Vg v, float half)
    {
        Span<uint> cols = [Vg.Col(232, 82, 74), Vg.Col(250, 168, 70), Vg.Col(172, 206, 92), Vg.Col(246, 212, 92)];
        var r = half * 0.3f;
        for (var row = 0; row < 3; row++)
        {
            var n = 4 - row;
            for (var i = 0; i < n; i++)
            {
                var (x, y) = ((i - ((n - 1) / 2f)) * r * 1.72f, (-row * r * 1.3f) - (r * 0.7f));
                Orb(v, x, y, r, r * 0.95f, cols[((i * 3) + (row * 2)) % 4], r * 0.2f);
                v.Curve(x, y - (r * 0.86f), x + (r * 0.1f), y - (r * 1.2f), x + (r * 0.4f), y - (r * 1.3f), Vg.Col(110, 78, 58), r * 0.18f);
                v.Ellipse(x + (r * 0.5f), y - (r * 1.12f), r * 0.32f, r * 0.15f, Vg.Col(112, 176, 92));
            }
        }
    }

    /// <summary>Alfombras enrolladas, de pie en un cesto.</summary>
    private static void RolledRugs(Vg v, float k)
    {
        var b = v.At(Vector2.Zero, 0, k);
        Craft.Shadow(b, 0, 0, 19, 4);
        foreach (var (x, h, lean, col, trim) in new[]
        {
            (-9f, 56f, -0.1f, Vg.Col(84, 142, 190), Craft.Linen), (8f, 62f, 0.12f, StallRed, Craft.Gold), (0f, 50f, 0.01f, Vg.Col(120, 170, 108), Vg.Col(252, 232, 170)),
        })
        {
            var r = b.At(new Vector2(x, -4), lean);
            Craft.Round(r, -6, -h, 6, 0, 3, col, Ink(col), 1.5f);
            r.Rect(1.6f, -h + 3, 5.2f, 0, Vg.WithAlpha(Vg.Darken(col, 0.4f), 0.4f));
            foreach (var y in new[] { 0.2f, 0.36f, 0.52f })
                r.Line(-5.4f, -h * (1 - y), 5.4f, -h * (1 - y), trim, 1.8f);
            r.Ellipse(0, -h, 6, 2.8f, Vg.Lighten(col, 0.24f), Ink(col), 1.2f);
            r.Arc(0, -h, 3.6f, 1.6f, 0.4f, 5.4f, Ink(col), 1);
        }

        var straw = Vg.Col(222, 176, 112);
        b.Poly(new Vector2[] { new(-18, -20), new(18, -20), new(14, 1), new(-14, 1) }, straw, Ink(straw), 1.6f);
        for (var j = 0; j < 3; j++)
        {
            for (var i = 0; i < 7; i++)
                b.Curve(-15.6f + (i * 4.6f) + (j * 0.5f), -16 + (j * 5.6f), -13.6f + (i * 4.4f), -18.4f + (j * 5.6f), -11.6f + (i * 4.3f), -16 + (j * 5.6f), Vg.Darken(straw, 0.28f), 1.1f);
        }

        Craft.Round(b, -19.4f, -23, 19.4f, -18, 2, Vg.Lighten(straw, 0.16f), Ink(straw), 1.4f);
    }

    /// <summary>Farolillos de feria colgados de un cordón, de lado a lado.</summary>
    private static void LanternString(Ctx c, float x0, float x1, float y, float sag, int n)
    {
        var v = c.Vg;
        var mid = (x0 + x1) / 2;
        v.Curve(x0, y, mid, y + (sag * 2), x1, y, Vg.Col(96, 70, 72), 1.8f);
        Span<uint> cols = [Vg.Col(255, 186, 92), Vg.Col(246, 128, 120), Vg.Col(140, 204, 214), Vg.Col(246, 214, 116), Vg.Col(196, 160, 236)];
        for (var i = 0; i < n; i++)
        {
            var u = (i + 0.5f) / n;
            var p = Vector2.Lerp(Vector2.Lerp(new(x0, y), new(mid, y + (sag * 2)), u), Vector2.Lerp(new(mid, y + (sag * 2)), new(x1, y), u), u);
            Lantern(c, p.X, p.Y + 14, cols[i % 5]);
        }
    }

    /// <summary>Pie de madera con un tablero inclinado y su adorno: el soporte de casi todo el género.</summary>
    private static void Plinth(Vg v, float half, float h, uint cloth)
    {
        Craft.Shadow(v, 0, 1, half + 9, 7);
        Craft.Wood(v, -half, -h, half, 0, StallWood, 2, false, 1.7f);
        Craft.Round(v, -half - 4, -h - 5, half + 4, -h + 1, 2.4f, Vg.Lighten(StallWood, 0.18f), Ink(StallWood), 1.5f);
        var n = Math.Max(3, (int)(half / 9));
        for (var i = 0; i < n; i++)
        {
            var (x, w) = (-half + ((i + 0.5f) * half * 2 / n), half / n);
            v.Fan(new Vector2(x, -h + 2), Craft.Soft(new(x - w, -h), new(x + w, -h), new(x + (w * 0.8f), -h + (h * 0.34f)), new(x, -h + (h * 0.52f)), new(x - (w * 0.8f), -h + (h * 0.34f))), i % 2 == 0 ? cloth : Craft.Linen, Ink(cloth), 1);
        }

        v.Line(-half - 2, -h + 0.6f, half + 2, -h + 0.6f, Craft.Gold, 1.5f);
    }

    // ---------------- En la calle ----------------

    /// <summary>Lo de detrás de quien vende: la trasera de tela, las baldas y lo que rodea el puesto.</summary>
    private static void BazaarFront(Ctx c, TownBuilding b, bool snow)
    {
        var v = Stand(c, b.X, b.Y);
        v.Ellipse(3, 3, 112, 12, Vg.Col(30, 26, 44, 70));

        // La alfombra que asoma por debajo.
        v.Poly(new Vector2[] { new(-94, -34), new(94, -34), new(103, 5), new(-103, 5) }, Vg.Darken(StallViolet, 0.1f), Ink(StallViolet), 1.5f);
        v.Outline(new Vector2[] { new(-89, -30), new(89, -30), new(96, 2), new(-96, 2) }, Craft.Gold, 1.5f);

        // Trasera de tela, con pliegues, y las baldas llenas.
        var dark = Vg.Darken(StallViolet, 0.34f);
        Craft.Round(v, -70, -118, 70, -16, 2, dark, Ink(dark), 1.4f);
        for (var i = 0; i < 9; i++)
        {
            var x = -64 + (i * 16);
            v.Curve(x, -116, x + 3, -70, x - 1, -18, Vg.WithAlpha(Vg.Lighten(dark, 0.3f), 0.5f), 2.6f);
            v.Curve(x + 7, -116, x + 9, -70, x + 6, -18, Vg.WithAlpha(Vg.Darken(dark, 0.5f), 0.6f), 2.2f);
        }

        foreach (var s in new[] { -1, 1 })
        {
            Craft.Wood(v, s < 0 ? -69 : 31, -74, s < 0 ? -31 : 69, -70, Vg.Lighten(StallWood, 0.1f), 1, false, 1.1f);
            v.Rect(s < 0 ? -67 : 33, -70, s < 0 ? -33 : 67, -67, Vg.Col(20, 10, 30, 90));
        }

        Ware(v, -57, -74, "furn_musicbox", 21, c.T);
        Ware(v, -40, -74, "food_starcandy", 16, c.T);
        Ware(v, 41, -74, "food_moonmilk", 17, c.T);
        Ware(v, 58, -74, "gdec_starlights", 22, c.T);

        // Los postes.
        foreach (var s in new[] { -1, 1 })
        {
            Craft.Wood(v, (s * 74) - 3.4f, -132, (s * 74) + 3.4f, 0, StallWood, 1.2f, true, 1.4f);
            for (var i = 0; i < 6; i++)
                v.Line((s * 74) - 3, -96 + (i * 11), (s * 74) + 3, -101 + (i * 11), Craft.Gold, 1.6f);
        }

        RolledRugs(v.At(new Vector2(-93, 1)), 0.82f);
    }

    /// <summary>Lo de delante de quien vende: el mostrador con el género, el toldo, los farolillos y la moneda.</summary>
    public static void VillageStall(ImDrawListPtr dl, TownCam cam, TownBuilding b, float t)
    {
        var c = Ground(dl, cam, t);
        var snow = Seasons.Now == Season.Winter;
        var v = Stand(c, b.X, b.Y);
        StallTable(v, 80, 35, t, 1);

        // Encima, a los dos lados para que se vea a quien vende.
        FruitHeap(v.At(new Vector2(-60, -38)), 11);
        Ware(v, -36, -38, "food_pomcake", 19, t);
        Ware(v, 36, -38, "toy_wand", 20, t);
        Ware(v, 59, -38, "toy_rocket", 26, t);
        PriceTag(v, -36, -33, 0.72f);
        PriceTag(v, 47, -33, 0.72f, -0.08f);

        // Cajas de fruta y un globo atado al puesto.
        Crate(c, b.X + 95, b.Y + 4, 23);
        FruitHeap(v.At(new Vector2(95, -18)), 10);
        var sway = MathF.Sin(t * 1.1f) * 3;
        v.Curve(77, -62, 84 + sway, -84, 92 + sway, -100, Vg.Col(120, 92, 96), 1.1f);
        Ware(v, 94 + sway, -96, "toy_balloon", 30, t);

        Canopy(v, 88, -146, -112, 14, 11, StallRed, t, snow);
        foreach (var s in new[] { -1, 1 })
            Lantern(c, b.X + (s * 52), b.Y - 88, s < 0 ? Vg.Col(255, 196, 104) : Vg.Col(255, 170, 120));

        // La moneda del bazar, en lo alto, con sus cintas.
        foreach (var s in new[] { -1, 1 })
            v.Poly(new Vector2[] { new(s * 5, -156), new(s * 27, -161 + (MathF.Sin((t * 2) + s) * 1.6f)), new(s * 22, -153), new(s * 27, -146 + (MathF.Sin((t * 2) + s) * 1.6f)), new(s * 5, -148) }, StallViolet, Ink(StallViolet), 1.2f);
        StallCoin(v.At(new Vector2(0, -153), MathF.Sin(t) * 0.05f), 13.4f, t);
        SealLights(dl);
    }

    /// <summary>De noche, la luz cálida de los farolillos sobre el puesto: suave, sin tapar a quien vende. Va después de la luz de la hora.</summary>
    public static void StallGlow(ImDrawListPtr dl, TownCam cam, float t, bool close)
    {
        var c = Ground(dl, cam, t);
        if (c.Night < 0.02f)
            return;
        var k = c.Night * (0.94f + (0.06f * MathF.Sin(t * 2.3f)));
        var v = c.Vg;
        if (!close)
        {
            var b = TownMap.Building("bazaar")!;
            v.Soft(b.X, b.Y - 62, 104, 66, Warm, 0.36f * k);
            v.Soft(b.X, b.Y + 8, 120, 30, Warm, 0.16f * k);
            return;
        }

        v.Soft(470, 176, 172, 112, Warm, 0.38f * k);
        v.Soft(470, 312, 210, 54, Warm, 0.2f * k);
        foreach (var x in new[] { 100f, 252, 682, 830 })
            v.Soft(x, 196, 92, 94, Warm, 0.24f * k);
    }

    /// <summary>Mostrador de tablas con un paño bordado que cuelga.</summary>
    private static void StallTable(Vg v, float half, float h, float t, float k)
    {
        var line = Ink(StallWood);
        v.Ellipse(0, k, half + (6 * k), 4.4f * k, Vg.Col(30, 20, 40, 80));
        var n = Math.Max(5, (int)(half * 2 / (15 * k)));
        for (var i = 0; i < n; i++)
            Craft.Wood(v, -half + (i * half * 2 / n), -h, -half + ((i + 1) * half * 2 / n) - (0.6f * k), 0, Vg.Darken(StallWood, Rnd(i, 5) * 0.16f), 1, true, 1.1f * k);
        Craft.Round(v, -half, -6 * k, half, 0, 1, Vg.Darken(StallWood, 0.2f), line, 1.1f * k);

        // El paño, a ondas, con su cenefa.
        var m = Math.Max(5, (int)(half * 2 / (22 * k))) | 1;
        var d = half * 2 / m;
        for (var i = 0; i < m; i++)
        {
            var x = -half + ((i + 0.5f) * d);
            var col = i % 2 == 0 ? StallRed : StallViolet;
            var drop = -h + ((i % 2 == 0 ? 19 : 14) * k) + (MathF.Sin((t * 1.2f) + i) * 0.4f * k);
            v.Poly(new Vector2[] { new(x - (d / 2) - 0.4f, -h), new(x + (d / 2) + 0.4f, -h), new(x, drop + (4 * k)) }, col, Ink(col), 1.2f * k);
            v.Line(x - (d * 0.36f), -h + (2.4f * k), x, drop, Craft.Gold, 1.1f * k);
            v.Line(x + (d * 0.36f), -h + (2.4f * k), x, drop, Craft.Gold, 1.1f * k);
            v.Star(x, -h + (6 * k), 2.6f * k, Vg.Col(255, 236, 170));
            v.Circle(x, drop + (6 * k), 1.8f * k, Craft.Gold, Ink(Craft.Gold), 0.8f * k);
        }

        Craft.Round(v, -half - (5 * k), -h - (4.4f * k), half + (5 * k), -h + (2 * k), 2 * k, Vg.Lighten(StallWood, 0.2f), line, 1.5f * k);
        v.Line(-half, -h - (2.4f * k), half, -h - (2.4f * k), Vg.WithAlpha(Craft.White, 0.5f), 1.3f * k);
    }

    // ---------------- De cerca ----------------

    /// <summary>La plazoleta del mercado: al fondo, la calle de los negocios de verdad; delante, el puesto y todo lo que vende.</summary>
    private static void BazaarSquare(ImDrawListPtr dl, TownCam cam, TownRoom r, TownSim town, float t, bool raining)
    {
        // El fondo es el propio pueblo, visto desde aquí y algo más lejos: se mueve más despacio que el puesto.
        const float far = 0.6f;
        var stall = TownMap.Building(r.Id)!;
        var view = cam.Size.X / cam.Scale;
        var left = stall.X - (view / far / 2) + ((cam.At.X - ((r.Width - view) / 2)) * 0.55f / far);
        var back = new TownCam(cam.Min, cam.Size, new Vector2(left, 250 - ((188 - cam.At.Y) / far)), cam.Scale * far);
        dl.PushClipRect(cam.Min, new Vector2(cam.Max.X, cam.ToScreen(new Vector2(0, 262)).Y), true);
        Village(dl, back, town.Data.Works, t, raining);
        foreach (var p in TownMap.Props.Where(p => p.Y < 250 && back.Sees(p.X, p.Y, p.Size, p.Size * 1.7f)))
            VillageProp(dl, back, p, t);
        foreach (var b in TownMap.Buildings.Where(b => b.Y <= 250 && back.Sees(b.X, b.Y, b.Half + 40, b.Height + 40)))
            VillageBuilding(dl, back, b, t);
        if (town.Data.Works.Contains("lamps"))
        {
            foreach (var x in TownMap.LampXs.Where(x => back.Sees(x, TownMap.LampY0, 26, 110)))
                VillageLamp(dl, back, x, TownMap.LampY0, t);
        }

        dl.PopClipRect();

        // Un poco de aire por medio, para que destaque lo de delante.
        var c = Ground(dl, cam, t);
        var haze = raining ? Vg.Col(196, 204, 216) : Vg.Col(232, 240, 250);
        dl.AddRectFilledMultiColor(cam.Min, new Vector2(cam.Max.X, cam.ToScreen(new Vector2(0, 238)).Y), Vg.WithAlpha(haze, 0.16f), Vg.WithAlpha(haze, 0.16f), Vg.WithAlpha(haze, 0.42f), Vg.WithAlpha(haze, 0.42f));

        MarketGround(c, r.Width);
        var snow = Seasons.Now == Season.Winter;
        Hedge(c, r.Width, snow);

        // Banderines y farolillos de poste a poste.
        foreach (var x in new[] { 20f, 178f, 762f, 920f })
            FairPole(c, x, 246, 196);
        LanternString(c, 20, 178, 56, 12, 4);
        LanternString(c, 762, 920, 56, 12, 4);
        Bunting(c, 178, 352, 58, 9);
        Bunting(c, 588, 762, 58, 9);

        HomeWares(c, 100, 262);
        GardenWares(c, 252, 262);
        GearWares(c, 682, 262);
        TackleWares(c, 784, 262);
        PaissaWares(c, 874, 262);
        StallBack(c, r.Host.X, StallLine);
        SealLights(dl);
    }

    /// <summary>Suelo de losas en perspectiva, con el bordillo al fondo y la alfombra de la entrada.</summary>
    private static void MarketGround(Ctx c, float w)
    {
        var v = c.Vg;
        var look = Seasonal();
        var earth = look.Snow ? Vg.Col(216, 206, 200) : Vg.Col(222, 200, 164);
        v.Rect(-10, FloorLine, w + 10, 420, earth);
        var stone = look.Snow ? Vg.Col(196, 198, 210) : Vg.Col(206, 190, 172);
        float Slant(float x, float y) => (w / 2) + ((x - (w / 2)) * (1 + ((y - FloorLine) / 520)));
        var y0 = FloorLine + 3;
        for (var j = 0; j < 9; j++)
        {
            var h = 12 + (j * 2.5f);
            var wide = 38f + (j * 1.2f);
            for (var i = -1; i * wide < w + 60; i++)
            {
                var seed = (i * 29) + (j * 97);
                var x = Slant(((i + (j % 2 * 0.5f)) * wide) + (Rnd(seed, 1) * 3), y0 + (h / 2));
                var half = (wide * 0.46f * (1 + ((y0 - FloorLine) / 520))) - (Rnd(seed, 2) * 2);
                if (Rnd(seed, 3) > 0.95f)
                    continue;
                Slab(v, x, y0 + (h / 2), half, (h / 2) - 1.4f, Vg.Mix(stone, Rnd(seed, 6) > 0.5f ? Vg.Lighten(stone, 0.3f) : Vg.Darken(stone, 0.13f), Rnd(seed, 7)));
                if (look.Snow && Rnd(seed, 8) > 0.72f)
                    v.Ellipse(x + (half * 0.3f), y0 + (h * 0.3f), half * 0.5f, h * 0.17f, Vg.Col(250, 253, 255, 230));
                else if (!look.Snow && Rnd(seed, 8) > 0.86f)
                {
                    for (var g = -1; g <= 1; g++)
                        v.Tri(x + half + (g * 2.4f) - 1.6f, y0 + h, x + half + (g * 2.4f) + 1.6f, y0 + h, x + half + (g * 4), y0 + h - 7 + MathF.Abs(g * 2), g == 0 ? Vg.Darken(look.Grass, 0.1f) : Vg.Darken(look.Grass, 0.24f));
                }
            }

            y0 += h;
        }

        c.Dl.AddRectFilledMultiColor(c.P(-10, FloorLine), c.P(w + 10, FloorLine + 26), Vg.Col(60, 40, 50, 70), Vg.Col(60, 40, 50, 70), Vg.Col(60, 40, 50, 0), Vg.Col(60, 40, 50, 0));

        // La alfombra por la que se llega, y la flecha de volver a la calle.
        var red = Vg.Darken(StallRed, 0.06f);
        v.Poly(new Vector2[] { new((w / 2) - 58, 300), new((w / 2) + 58, 300), new((w / 2) + 74, 412), new((w / 2) - 74, 412) }, red, Ink(red), 1.8f);
        v.Outline(new Vector2[] { new((w / 2) - 51, 304), new((w / 2) + 51, 304), new((w / 2) + 66, 410), new((w / 2) - 66, 410) }, Craft.Gold, 2.2f);
        for (var i = 0; i < 4; i++)
        {
            var (x, y, k) = (w / 2, 318 + (i * 20f), 1 + (i * 0.07f));
            v.Poly(new Vector2[] { new(x - (15 * k), y), new(x, y - (6 * k)), new(x + (15 * k), y), new(x, y + (6 * k)) }, i % 2 == 0 ? Craft.Gold : StallViolet, Vg.Darken(red, 0.3f), 1);
            foreach (var s in new[] { -1, 1 })
                v.Poly(new Vector2[] { new(x + (s * 34 * k) - 5, y), new(x + (s * 34 * k), y - 3), new(x + (s * 34 * k) + 5, y), new(x + (s * 34 * k), y + 3) }, Vg.Lighten(red, 0.34f));
        }

        v.Tri((w / 2) - 11, 389, (w / 2) + 11, 389, w / 2, 399, Vg.Col(255, 240, 200), Ink(Craft.Gold), 1.2f);
    }

    /// <summary>Seto recortado que separa la plazoleta de la calle, con flores o con nieve.</summary>
    private static void Hedge(Ctx c, float w, bool snow)
    {
        var v = c.Vg;
        var leaf = snow ? Vg.Col(120, 160, 140) : Vg.Mix(Vg.Darken(Seasonal().Leaf, 0.2f), Vg.Col(98, 158, 92), 0.72f);
        for (var i = 0; i * 19 < w + 20; i++)
        {
            var x = i * 19f;
            var r = 13 + (Rnd(i, 41) * 3);
            v.Ellipse(x, FloorLine - 2, r, r * 0.94f, Vg.Mix(leaf, Vg.Darken(leaf, 0.2f), Rnd(i, 42)), Ink(leaf), 1.3f);
            v.Ellipse(x - 3, FloorLine - 7, r * 0.5f, r * 0.34f, Vg.WithAlpha(Vg.Lighten(leaf, 0.3f), 0.8f));
            if (snow)
                v.Ellipse(x, FloorLine - 11, r * 0.8f, 3.6f, Vg.Col(248, 252, 255));
            else if (i % 2 == 0)
                Flower(v, x + 4, FloorLine - 5, 2.1f, (i % 6) switch { 0 => Vg.Col(255, 172, 200), 2 => Vg.Col(255, 238, 150), _ => Craft.White });
        }

        v.Rect(-10, FloorLine + 1, w + 10, FloorLine + 7, Vg.Col(204, 198, 194), Ink(Vg.Col(204, 198, 194)), 1.2f);
    }

    private static void Flower(Vg v, float x, float y, float r, uint col)
    {
        for (var p = 0; p < 5; p++)
            v.Circle(x + (MathF.Cos(p * MathF.Tau / 5) * r), y + (MathF.Sin(p * MathF.Tau / 5) * r), r * 0.8f, col);
        v.Circle(x, y, r * 0.6f, Vg.Col(250, 200, 80));
    }

    /// <summary>Poste de feria a rayas, con su bola dorada.</summary>
    private static void FairPole(Ctx c, float x, float y, float h)
    {
        var v = Stand(c, x, y);
        Craft.Shadow(v, 0, 1, 13, 4);
        Craft.Round(v, -3.6f, -h, 3.6f, 0, 1.6f, Craft.Linen, Ink(StallRed), 1.5f);
        for (var i = 0; (i + 1) * 17 < h; i++)
            v.Poly(new Vector2[] { new(-3, -(i * 17) - 3), new(3, -(i * 17) - 9), new(3, -(i * 17) - 17), new(-3, -(i * 17) - 11) }, StallRed);
        v.Rect(1.4f, -h + 1, 3, -1, Vg.Col(40, 20, 40, 50));
        Craft.Round(v, -9, -6, 9, 2, 2, StallWood, Ink(StallWood), 1.4f);
        Craft.Knob(v, 0, -h - 4, 5);
    }

    /// <summary>Tarima con muebles: el trono, la caja de música, la ventana estrellada y las alfombras.</summary>
    private static void HomeWares(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        Plinth(v, 62, 15, StallViolet);

        // La ventana estrellada cuelga de un bastidor.
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, -34 + (s * 25) - 2, -128, -34 + (s * 25) + 2, -20, StallWood, 1, true, 1.2f);
        Craft.Wood(v, -65, -132, -3, -126, StallWood, 1.4f, false, 1.3f);
        Ware(v, -34, -72, "furn_starwindow", 54, c.T);
        Ware(v, 26, -19, "furn_mogthrone", 82, c.T);
        Ware(v, -38, -19, "furn_musicbox", 40, c.T);
        PriceTag(v, 26, -9, 1.1f);
        PriceTag(v, -38, -9, 1.1f, -0.06f);
    }

    /// <summary>Lo del huerto: la fuente, el árbol de nueces, las farolas de estrella y el globo.</summary>
    private static void GardenWares(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        Plinth(v, 58, 13, Vg.Col(98, 158, 106));
        Ware(v, -33, -17, "gdec_nuttree", 74, c.T);
        Ware(v, 12, -17, "gdec_fountain", 50, c.T);
        Ware(v, 45, -17, "gdec_starlights", 56, c.T);
        var sway = MathF.Sin(c.T * 0.9f) * 3;
        v.Curve(18, -64, 20 + sway, -78, 14 + sway, -92, Vg.Col(120, 92, 96), 1.2f);
        Ware(v, 14 + sway, -86, "gdec_balloon", 48, c.T);
        PriceTag(v, -33, -8, 1.1f, -0.06f);
        PriceTag(v, 14, -8, 1.1f);
    }

    private static readonly Dictionary<string, GearItem> gearWares = new();

    private static void Gear(Vg v, float x, float y, string id, float size, float t)
    {
        if (!gearWares.TryGetValue(id, out var g))
        {
            var b = BazaarGearCatalog.Get(id)!.Base;
            gearWares[id] = g = new GearItem { Base = b.Id, Slot = b.Slot, Role = b.Role, Rarity = Rarity.Rare, Kupo = id };
        }

        AdventureGear.Icon(v.At(new Vector2(x, y - (size / 2)), 0, size / 32), g, t);
    }

    /// <summary>Panoplia: el escudo de tela con las armas colgadas y la armadura en su percha.</summary>
    private static void GearWares(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        Craft.Shadow(v, 0, 1, 60, 7);
        foreach (var s in new[] { -1, 1 })
            Craft.Wood(v, (s * 49) - 3, -134, (s * 49) + 3, 0, StallWood, 1.2f, true, 1.4f);
        Craft.Wood(v, -56, -138, 56, -131, StallWood, 1.6f, false, 1.5f);
        var cloth = Vg.Col(72, 104, 158);
        Craft.Round(v, -46, -130, 46, -24, 2, cloth, Ink(cloth), 1.5f);
        for (var i = 0; i < 7; i++)
            v.Curve(-39 + (i * 13), -129, -37 + (i * 13), -86, -40 + (i * 13), -41, Vg.WithAlpha(Vg.Darken(cloth, 0.34f), 0.5f), 2);
        v.Line(-43, -44, 43, -44, Craft.Gold, 2);
        Gear(v, -24, -86, "kg_mogblade", 42, c.T);
        Gear(v, 22, -86, "kg_lumberaxe", 42, c.T);
        Gear(v, -24, -44, "kg_leafbow", 40, c.T);
        Gear(v, 22, -44, "kg_moonstaff", 40, c.T);
        Craft.Wood(v, -52, -22, 52, 0, StallWood, 2, false, 1.6f);
        Craft.Round(v, -56, -27, 56, -20, 2.4f, Vg.Lighten(StallWood, 0.18f), Ink(StallWood), 1.5f);
        Gear(v, -31, -26, "kg_starhelm", 34, c.T);
        Gear(v, 2, -26, "kg_pomplate", 38, c.T);
        Gear(v, 34, -26, "kg_pomcrown", 32, c.T);
        PriceTag(v, 0, -10, 1.1f);
    }

    /// <summary>La caña y la red del pompón, en un barril, con el cebo y el sedal.</summary>
    private static void TackleWares(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        Craft.Shadow(v, 0, 1, 40, 6);
        TacklePainter.RodIcon(v.At(new Vector2(-14, -70), -0.86f, 1.6f), "pompom", c.T);
        TacklePainter.NetIcon(v.At(new Vector2(12, -82), -0.6f, 1.6f), "pompom", c.T);
        Barrel(new Ctx(c, c.P(x, y), 1.2f), 0, 0);
        v.Heart(0, -25, 8, Vg.Darken(StallRed, 0.2f));
        v.Heart(-0.6f, -25.6f, 6.6f, StallRed);
        PriceTag(v, 24, -30, 1.1f, 0.3f);
    }

    /// <summary>Un Paissa de escaparate, con uno de sus trajes, en su pedestal redondo.</summary>
    private static void PaissaWares(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        Craft.Shadow(v, 0, 1, 40, 7);
        v.Ellipse(0, -3, 36, 8, Vg.Darken(StallViolet, 0.2f), Ink(StallViolet), 1.6f);
        v.Rect(-36, -13, 36, -3, Vg.Darken(StallViolet, 0.06f));
        v.Line(-36, -13, -36, -3, Ink(StallViolet), 1.6f);
        v.Line(36, -13, 36, -3, Ink(StallViolet), 1.6f);
        v.Ellipse(0, -13, 36, 8, Vg.Lighten(StallViolet, 0.2f), Ink(StallViolet), 1.6f);
        v.Ellipse(0, -13, 30, 6, 0, Craft.Gold, 1.6f);

        // Cambia de traje cada rato, con un destello.
        var skins = new[] { "paissa_pirate", "paissa_night", "paissa_tonberry" };
        var u = c.T / 9;
        PaissaPainter.Draw(v.At(new Vector2(0, -13), 0, 0.86f), PaissaPainter.Pose.Idle, c.T, true, skin: skins[(int)u % skins.Length]);
        var k = (u % 1) * 9;
        if (k < 0.7f)
        {
            for (var i = 0; i < 9; i++)
            {
                var (s, co) = MathF.SinCos(i * MathF.Tau / 9);
                v.Star(co * (18 + (k * 40)), -46 + (s * (18 + (k * 40))), 7 * (1 - (k / 0.7f)), Vg.Col(255, 244, 180), k);
            }
        }

        PriceTag(v, 0, -3, 1.1f);
    }

    /// <summary>La trasera del puesto, con las baldas llenas a los lados de quien vende.</summary>
    private static void StallBack(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        var dark = Vg.Darken(StallViolet, 0.32f);
        v.Ellipse(0, 4, 132, 9, Vg.Col(30, 26, 44, 70));
        Craft.Round(v, -112, -172, 112, 6, 2, dark, Ink(dark), 1.8f);
        for (var i = 0; i < 12; i++)
        {
            var px = -104 + (i * 18.6f);
            v.Curve(px, -170, px + 4, -90, px - 1, 4, Vg.WithAlpha(Vg.Lighten(dark, 0.3f), 0.45f), 3.4f);
            v.Curve(px + 8, -170, px + 11, -90, px + 7, 4, Vg.WithAlpha(Vg.Darken(dark, 0.5f), 0.55f), 2.8f);
        }

        // Estrellitas bordadas en la tela, detrás de la cabeza.
        for (var i = 0; i < 9; i++)
            v.Star(-32 + (Rnd(i, 81) * 64), -156 + (Rnd(i, 82) * 60), 1.8f + (Rnd(i, 83) * 1.8f), Vg.WithAlpha(Craft.Gold, 0.55f + (0.35f * MathF.Sin((c.T * 1.6f) + i))));

        string[][] rows =
        {
            new[] { "toy_balloon", "furn_pomfountain" }, new[] { "food_starcandy", "toy_wand" },
            new[] { "furn_rug_pom", "gdec_fence_pom" }, new[] { "food_moonmilk", "food_goldnut" },
        };
        for (var j = 0; j < 2; j++)
        {
            var yy = -98 + (j * 48f);
            foreach (var s in new[] { -1, 1 })
            {
                var (x0, x1) = s < 0 ? (-109f, -42f) : (42f, 109f);
                Craft.Wood(v, x0, yy, x1, yy + 5.4f, Vg.Lighten(StallWood, 0.12f), 1.2f, false, 1.4f);
                v.Rect(x0 + 2, yy + 5.4f, x1 - 2, yy + 9, Vg.Col(20, 10, 30, 90));
                var row = rows[(j * 2) + (s < 0 ? 0 : 1)];
                for (var i = 0; i < 2; i++)
                    Ware(v, x0 + 18 + (i * 32), yy, row[i], 34, c.T);
            }
        }

        foreach (var s in new[] { -1, 1 })
        {
            Craft.Wood(v, (s * 117) - 5, -192, (s * 117) + 5, 30, StallWood, 1.6f, true, 1.8f);
            for (var i = 0; i < 9; i++)
                v.Line((s * 117) - 4.6f, -140 + (i * 16), (s * 117) + 4.6f, -147 + (i * 16), Craft.Gold, 2.3f);
        }

        Canopy(v, 142, -224, -170, 24, 13, StallRed, c.T, Seasons.Now == Season.Winter, 1.5f);
        foreach (var s in new[] { -1, 1 })
            Lantern(new Ctx(c, c.P(x + (s * 84), y - 142), 1.35f), 0, 0, s < 0 ? Vg.Col(255, 196, 104) : Vg.Col(255, 170, 120));

        foreach (var s in new[] { -1, 1 })
            v.Poly(new Vector2[] { new(s * 8, -236), new(s * 42, -243 + (MathF.Sin((c.T * 2) + s) * 2)), new(s * 34, -230), new(s * 42, -219 + (MathF.Sin((c.T * 2) + s) * 2)), new(s * 8, -223) }, StallViolet, Ink(StallViolet), 1.6f);
        StallCoin(v.At(new Vector2(0, -230), MathF.Sin(c.T) * 0.05f), 20, c.T);
    }

    /// <summary>El mostrador visto de cerca: comida a un lado, juguetes al otro, y en medio la caja de los sellos.</summary>
    private static void BazaarCounter(Ctx c, float x, float y)
    {
        var v = Stand(c, x, y);
        StallTable(v, 108, 46, c.T, 1.3f);
        Ware(v, -92, -50, "food_pomcake", 34, c.T);
        Ware(v, -64, -50, "food_goldnut", 24, c.T);
        Ware(v, -42, -50, "food_starcandy", 22, c.T);
        Ware(v, 42, -50, "toy_wand", 28, c.T);
        Ware(v, 66, -50, "toy_balloon", 32, c.T);
        Ware(v, 92, -50, "toy_rocket", 40, c.T);
        PriceTag(v, -78, -45, 1);
        PriceTag(v, 78, -45, 1, -0.08f);

        // La hucha de los sellos.
        Craft.Block(v, -17, -62, 11, -50, 2, Vg.Col(120, 78, 62), 1.5f);
        Craft.Round(v, -17, -64, 11, -59, 2, Craft.Gold, Ink(Craft.Gold), 1.2f);
        v.Heart(-3, -56, 3.4f, StallRed);
        StallCoin(v.At(new Vector2(19, -54.5f), 0.2f), 5.2f, c.T + 2);
    }
}
