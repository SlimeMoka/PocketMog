using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Versiones de cada pieza de equipo (cada una es una pieza propia con su nombre). La rareza tiñe el color principal.</summary>
public static partial class AdventureGear
{
    private static readonly uint None = Vg.Col(0, 0, 0, 0);
    private static readonly uint Gold = Vg.Col(246, 200, 70);
    private static readonly uint Steel = Vg.Col(190, 198, 212);
    private static readonly uint Wood = Vg.Col(150, 105, 65);
    private static readonly uint White = Vg.Col(250, 248, 240);

    /// <summary>Tiñe el color principal: azulado si es rara, morado si es épica.</summary>
    private static uint Tone(uint col, Rarity r) => r switch
    {
        Rarity.Epic => Vg.Mix(col, Vg.Col(170, 100, 240), 0.45f),
        Rarity.Rare => Vg.Mix(col, Vg.Col(70, 130, 230), 0.4f),
        _ => col,
    };

    private static void Leaf(Vg vg, Vector2 c, float ang, float len, float w, uint col, uint line)
    {
        var d = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * len;
        var n = new Vector2(-d.Y, d.X) / len * w;
        vg.Poly(new[] { c - (d * 0.5f), c + n, c + (d * 0.5f), c - n }, col, line, 0.9f);
    }

    private static void Flower(Vg vg, float x, float y, float r, uint petal)
    {
        for (var i = 0; i < 5; i++)
        {
            var a = i * MathF.Tau / 5;
            vg.Circle(x + (MathF.Cos(a) * r), y + (MathF.Sin(a) * r), r * 0.75f, petal, Vg.Darken(petal, 0.3f), 0.8f);
        }

        vg.Circle(x, y, r * 0.6f, Vg.Col(250, 210, 80));
    }

    /// <summary>Capucha hueca (deja ver la cara), rellena por tramos.</summary>
    private static void HoodRing(Vg vg, float hy, float rx, float ry, uint cloth, uint line)
    {
        const int n = 18;
        var outer = new Vector2[n];
        var inner = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var k = (float)i / (n - 1);
            var ao = (MathF.PI - 0.25f) + (k * (MathF.PI + 0.5f));
            var ai = (MathF.PI - 0.35f) + (k * (MathF.PI + 0.7f));
            outer[i] = new Vector2(MathF.Cos(ao) * rx * 1.1f, hy + 4 + (MathF.Sin(ao) * ry * 1.1f));
            inner[i] = new Vector2(MathF.Cos(ai) * rx * 0.86f, hy + 5 + (MathF.Sin(ai) * ry * 0.72f));
        }

        for (var i = 0; i < n - 1; i++)
            vg.Poly(new[] { outer[i], outer[i + 1], inner[i + 1], inner[i] }, cloth, cloth, 0.8f);
        vg.Outline(outer, line, 1.8f, false);
        vg.Outline(inner, Vg.Darken(cloth, 0.3f), 2.2f, false);
        vg.Line(outer[0].X, outer[0].Y, inner[0].X, inner[0].Y, line, 1.8f);
        vg.Line(outer[n - 1].X, outer[n - 1].Y, inner[n - 1].X, inner[n - 1].Y, line, 1.8f);
    }

    private static void HelmBase(Vg vg, float hy, float rx, float ry, uint steel, uint line, out float band)
    {
        vg.Poly(Dome(hy, rx, ry, 0.32f, 1.07f), steel, line, 1.8f);
        band = hy - (ry * 0.33f);
        vg.Rect(-rx * 0.98f, band - 4, rx * 0.98f, band + 1, Vg.Darken(steel, 0.2f), line, 1.2f);
    }

    // ---------------- Cascos ----------------

    private static bool HeadMore(Vg vg, string id, Rarity rarity, float hy, float rx, float ry, uint line, float time)
    {
        uint T(uint c) => Tone(c, rarity);
        var top = hy - ry;
        switch (id)
        {
            case "cap_wide":
            {
                // Sombrero de ala ancha con cinta.
                var felt = T(Vg.Col(150, 105, 70));
                var brim = hy - (ry * 0.42f);
                vg.Poly(Dome(hy - 3, rx * 0.72f, ry * 0.95f, 0.3f, 1f), felt, line, 1.6f);
                vg.Rect(-rx * 0.66f, brim - 7, rx * 0.66f, brim - 1, Vg.Col(170, 50, 50), line, 1.1f);
                vg.Ellipse(0, brim, rx * 1.35f, 5.5f, Vg.Darken(felt, 0.1f), line, 1.5f);
                return true;
            }

            case "cap_beret":
            {
                // Boina ladeada con un broche.
                var col = T(Vg.Col(130, 55, 70));
                vg.Line(-3, top - 2, -1, top - 8, Vg.Darken(col, 0.2f), 3);
                vg.Ellipse(-4, top + 6, rx * 0.98f, 9.5f, col, line, 1.6f);
                vg.Arc(-4, top + 6, rx * 0.98f, 9.5f, 0.2f, MathF.PI - 0.2f, Vg.Darken(col, 0.3f), 2.4f);
                vg.Circle(rx * 0.45f, top + 7, 2.4f, Gold, line, 1);
                return true;
            }

            case "cap_bandana":
            {
                // Pañuelo de aventurero atado a un lado, con lunares.
                var col = T(Vg.Col(200, 70, 60));
                vg.Arc(0, hy + 10, rx * 1.0f, ry * 0.86f, MathF.PI + 0.35f, MathF.Tau - 0.35f, line, 9);
                vg.Arc(0, hy + 10, rx * 1.0f, ry * 0.86f, MathF.PI + 0.35f, MathF.Tau - 0.35f, col, 7);
                for (var i = 0; i < 5; i++)
                {
                    var a = MathF.PI + 0.6f + (i * (MathF.PI - 1.2f) / 4);
                    vg.Circle(MathF.Cos(a) * rx, hy + 10 + (MathF.Sin(a) * ry * 0.86f), 1.2f, White);
                }

                var kx = rx * 0.92f;
                var ky = hy - (ry * 0.38f);
                vg.Tri(kx, ky, kx + 10, ky - 4, kx + 8, ky + 4, col, line, 1.1f);
                vg.Tri(kx, ky, kx + 9, ky + 8, kx + 3, ky + 10, col, line, 1.1f);
                vg.Circle(kx, ky, 2.6f, Vg.Darken(col, 0.15f), line, 1);
                return true;
            }

            case "helm_horned":
            {
                // Yelmo con cuernos.
                foreach (var s in new[] { -1f, 1f })
                {
                    vg.Tri(s * rx * 0.6f, hy - (ry * 0.66f), s * rx * 0.92f, hy - (ry * 0.42f), s * rx * 1.32f, hy - (ry * 1.18f), Vg.Col(240, 230, 200), line, 1.3f);
                    vg.Line(s * rx * 0.85f, hy - (ry * 0.62f), s * rx * 0.98f, hy - (ry * 0.75f), Vg.Col(200, 185, 150), 1.2f);
                }

                HelmBase(vg, hy, rx, ry, T(Steel), line, out var band);
                vg.Rect(-2.5f, band, 2.5f, band + 9, Steel, line, 1.1f);
                for (var i = -2; i <= 2; i++)
                    vg.Circle(i * rx * 0.38f, band - 1.5f, 1.4f, Vg.Col(240, 240, 250));
                return true;
            }

            case "helm_winged":
            {
                // Yelmo alado con gema.
                foreach (var s in new[] { -1f, 1f })
                {
                    var b = new Vector2(s * rx * 0.85f, hy - (ry * 0.5f));
                    vg.Tri(b.X, b.Y, b.X + (s * rx * 0.62f), b.Y - (ry * 0.62f), b.X + (s * rx * 0.2f), b.Y - (ry * 0.1f), White, line, 1.1f);
                    vg.Tri(b.X, b.Y, b.X + (s * rx * 0.58f), b.Y - (ry * 0.3f), b.X + (s * rx * 0.2f), b.Y + (ry * 0.05f), White, line, 1.1f);
                    vg.Tri(b.X, b.Y, b.X + (s * rx * 0.45f), b.Y + (ry * 0.02f), b.X + (s * rx * 0.12f), b.Y + (ry * 0.15f), White, line, 1.1f);
                }

                HelmBase(vg, hy, rx, ry, T(Steel), line, out var band);
                vg.Poly(new Vector2[] { new(0, band - 7), new(4.5f, band - 1.5f), new(0, band + 4), new(-4.5f, band - 1.5f) }, Vg.Col(80, 160, 250), line, 1.1f);
                return true;
            }

            case "helm_plumed":
            {
                // Yelmo con penacho de plumas.
                Feather(vg, new Vector2(-2, top + 3), new Vector2(-12, top - 16), Vg.Col(220, 70, 70), line);
                Feather(vg, new Vector2(2, top + 3), new Vector2(12, top - 16), Vg.Col(220, 70, 70), line);
                Feather(vg, new Vector2(0, top + 3), new Vector2(0, top - 21), White, line);
                HelmBase(vg, hy, rx, ry, T(Vg.Col(200, 205, 220)), line, out var band);
                vg.Curve(-rx * 0.6f, band - 2, 0, band + 8, rx * 0.6f, band - 2, Gold, 2.2f);
                return true;
            }

            case "hood_cat":
            {
                // Capucha con orejitas de gato.
                var cloth = T(Vg.Col(90, 90, 110));
                foreach (var s in new[] { -1f, 1f })
                {
                    vg.Tri(s * rx * 0.25f, hy - (ry * 0.98f), s * rx * 0.85f, hy - (ry * 0.72f), s * rx * 0.68f, hy - (ry * 1.42f), cloth, line, 1.3f);
                    vg.Tri(s * rx * 0.42f, hy - (ry * 0.98f), s * rx * 0.72f, hy - (ry * 0.86f), s * rx * 0.64f, hy - (ry * 1.25f), Vg.Col(240, 170, 180));
                }

                HoodRing(vg, hy, rx, ry, cloth, line);
                return true;
            }

            case "hood_scarf":
            {
                // Capucha de viaje con bufanda.
                var cloth = T(Vg.Col(120, 95, 70));
                HoodRing(vg, hy, rx, ry, cloth, line);
                var scarf = Vg.Col(200, 70, 60);
                vg.Ellipse(0, hy + (ry * 0.95f), rx * 0.78f, 5.5f, scarf, line, 1.4f);
                vg.Rect(rx * 0.3f, hy + (ry * 0.95f), rx * 0.52f, hy + ry + 13, scarf, line, 1.2f);
                for (var i = 0; i < 3; i++)
                    vg.Line(-rx * 0.6f + (i * rx * 0.6f), hy + (ry * 0.95f) - 4, -rx * 0.5f + (i * rx * 0.6f), hy + (ry * 0.95f) + 4, Vg.Col(240, 220, 200), 1.2f);
                return true;
            }

            case "hood_wizard":
            {
                // Capucha de mago con la punta caída y una borla.
                var cloth = T(Vg.Col(70, 80, 150));
                vg.Tri(-rx * 0.5f, top + 6, rx * 0.5f, top + 6, rx * 0.75f, top - 18, cloth, line, 1.4f);
                vg.Tri(rx * 0.58f, top - 12, rx * 0.86f, top - 22, rx * 1.3f, top - 6, cloth, line, 1.3f);
                vg.Circle(rx * 1.3f, top - 5, 3.2f, Gold, line, 1);
                HoodRing(vg, hy, rx, ry, cloth, line);
                vg.Star(-rx * 0.6f, hy - (ry * 0.55f), 2.8f, Vg.Col(255, 230, 120));
                vg.Star(rx * 0.3f, hy - (ry * 0.85f), 2.2f, Vg.Col(255, 230, 120));
                return true;
            }

            case "circlet_laurel":
            {
                // Corona de laurel.
                var y = hy - (ry * 0.55f);
                vg.Arc(0, y + 10, rx * 0.88f, 12, MathF.PI + 0.25f, MathF.Tau - 0.25f, T(Vg.Col(90, 120, 60)), 2);
                for (var i = 0; i < 9; i++)
                {
                    var a = MathF.PI + 0.35f + (i * (MathF.PI - 0.7f) / 8);
                    var c = new Vector2(MathF.Cos(a) * rx * 0.88f, y + 10 + (MathF.Sin(a) * 12));
                    Leaf(vg, c, a + (MathF.PI / 2) + (i < 4 ? -0.6f : 0.6f), 8, 2.6f, T(Vg.Col(110, 170, 80)), line);
                }

                return true;
            }

            case "circlet_tiara":
            {
                // Tiara con tres picos y gemas.
                var y = hy - (ry * 0.55f);
                vg.Arc(0, y + 10, rx * 0.86f, 12, MathF.PI + 0.25f, MathF.Tau - 0.25f, Vg.Darken(Gold, 0.3f), 4.2f);
                vg.Arc(0, y + 10, rx * 0.86f, 12, MathF.PI + 0.25f, MathF.Tau - 0.25f, Gold, 2.6f);
                foreach (var (dx, h, gem) in new[] { (-10f, 7f, Vg.Col(120, 210, 150)), (0f, 11f, Vg.Col(230, 80, 110)), (10f, 7f, Vg.Col(120, 210, 150)) })
                {
                    var by = y - 1 + (MathF.Abs(dx) * 0.12f);
                    vg.Tri(dx - 4, by + 1, dx + 4, by + 1, dx, by - h, Gold, line, 1);
                    vg.Circle(dx, by - (h * 0.35f), 2, gem, line, 0.8f);
                }

                return true;
            }

            case "circlet_flowers":
            {
                // Corona de flores.
                var y = hy - (ry * 0.55f);
                vg.Arc(0, y + 10, rx * 0.88f, 12, MathF.PI + 0.25f, MathF.Tau - 0.25f, T(Vg.Col(90, 140, 70)), 2.2f);
                uint[] cols = { Vg.Col(250, 170, 200), White, Vg.Col(200, 170, 250), Vg.Col(250, 170, 200), White };
                for (var j = 0; j < cols.Length; j++)
                    cols[j] = T(cols[j]);
                for (var i = 0; i < 5; i++)
                {
                    var a = MathF.PI + 0.45f + (i * (MathF.PI - 0.9f) / 4);
                    var c = new Vector2(MathF.Cos(a) * rx * 0.88f, y + 10 + (MathF.Sin(a) * 12));
                    Leaf(vg, c + new Vector2(4, 2), a + 1.2f, 6, 2, T(Vg.Col(110, 170, 80)), line);
                    Flower(vg, c.X, c.Y, 2.6f, cols[i]);
                }

                return true;
            }
        }

        return false;
    }

    // ---------------- Armaduras ----------------

    private static bool BodyMore(Vg vg, string id, Rarity rarity, float y, float rx, float ry, float by, float bry, uint line, float time)
    {
        uint T(uint c) => Tone(c, rarity);
        void Cover(uint col, float from)
        {
            var pts = new Vector2[18];
            for (var i = 0; i < pts.Length; i++)
            {
                var a = ((from - 0.5f) * MathF.PI) + (i * (MathF.PI * (2 - (2 * from))) / (pts.Length - 1));
                pts[i] = new Vector2(MathF.Cos(a) * rx * 1.03f, by + (MathF.Sin(a) * bry * 1.03f));
            }

            vg.Poly(pts, col, line, 1.6f);
        }

        void Belt(float at, uint col, uint buckle)
        {
            vg.Line(-rx * 0.92f, y + (ry * at), rx * 0.92f, y + (ry * at), col, 3.2f);
            vg.Rect(-3, y + (ry * at) - 3, 3, y + (ry * at) + 3, buckle, line, 1);
        }

        switch (id)
        {
            case "tunic_cape":
            {
                // Túnica con capa corta.
                var cape = T(Vg.Col(180, 50, 60));
                foreach (var s in new[] { -1f, 1f })
                    vg.Poly(new Vector2[] { new(s * rx * 0.55f, y - (ry * 0.8f)), new(s * rx * 1.3f, y + (ry * 0.1f)), new(s * rx * 1.2f, y + (ry * 1.05f)), new(s * rx * 0.8f, y + (ry * 0.95f)) }, cape, line, 1.4f);
                Cover(T(Vg.Col(110, 150, 90)), 0.2f);
                Belt(0.3f, Vg.Col(110, 75, 50), Gold);
                vg.Circle(0, y - (ry * 0.6f), 2.6f, Gold, line, 1);
                return true;
            }

            case "tunic_sash":
            {
                // Túnica con fajín cruzado y bajo de ondas.
                var cloth = T(Vg.Col(90, 140, 170));
                Cover(cloth, 0.2f);
                vg.Poly(new Vector2[] { new(-rx * 0.85f, y - (ry * 0.45f)), new(-rx * 0.6f, y - (ry * 0.7f)), new(rx * 0.85f, y + (ry * 0.35f)), new(rx * 0.6f, y + (ry * 0.6f)) }, Gold, line, 1.2f);
                for (var i = -2; i <= 2; i++)
                    vg.Arc(i * rx * 0.32f, y + (ry * 0.82f), rx * 0.16f, 3, 0, MathF.PI, Vg.Lighten(cloth, 0.5f), 1.4f);
                return true;
            }

            case "tunic_quilted":
            {
                // Peto acolchado con costuras en rombos.
                var cloth = T(Vg.Col(200, 170, 120));
                Cover(cloth, 0.2f);
                var seam = Vg.Darken(cloth, 0.3f);
                for (var i = -2; i <= 2; i++)
                {
                    vg.Line((i * rx * 0.3f) - (rx * 0.25f), y - (ry * 0.3f), (i * rx * 0.3f) + (rx * 0.25f), y + (ry * 0.7f), seam, 1);
                    vg.Line((i * rx * 0.3f) + (rx * 0.25f), y - (ry * 0.3f), (i * rx * 0.3f) - (rx * 0.25f), y + (ry * 0.7f), seam, 1);
                }

                Belt(0.3f, Vg.Col(90, 60, 40), Vg.Col(200, 200, 210));
                return true;
            }

            case "plate_pauldron":
            {
                // Placas con hombreras grandes.
                var steel = T(Vg.Col(185, 194, 210));
                Cover(steel, 0.12f);
                for (var i = 0; i < 3; i++)
                    vg.Arc(0, y - (ry * 0.1f) + (i * 6), rx * 0.75f, 5, 0.2f, MathF.PI - 0.2f, Vg.Darken(steel, 0.25f), 1.4f);
                foreach (var s in new[] { -1f, 1f })
                {
                    vg.Ellipse(s * rx * 1.0f, y - (ry * 0.35f), 11, 8.5f, steel, line, 1.5f);
                    vg.Arc(s * rx * 1.0f, y - (ry * 0.35f), 8, 5.5f, MathF.PI + 0.3f, MathF.Tau - 0.3f, Vg.Darken(steel, 0.3f), 1.4f);
                    vg.Circle(s * rx * 1.0f, y - (ry * 0.35f) + 3, 1.6f, Gold);
                }

                Belt(0.55f, Vg.Col(140, 100, 60), Gold);
                return true;
            }

            case "plate_gold":
            {
                // Coraza dorada con un cristal en el pecho.
                var gold = T(Vg.Col(232, 190, 90));
                Cover(gold, 0.12f);
                vg.Arc(0, y + (ry * 0.1f), rx * 0.7f, ry * 0.55f, 0.3f, MathF.PI - 0.3f, Vg.Darken(gold, 0.3f), 1.6f);
                vg.Poly(new Vector2[] { new(0, y - 4), new(5, y + 3), new(0, y + 10), new(-5, y + 3) }, Vg.Col(90, 170, 250), line, 1.2f);
                vg.Circle(-1.4f, y + 1, 1.2f, Vg.Col(255, 255, 255, 220));
                Belt(0.65f, Vg.Col(120, 60, 40), White);
                return true;
            }

            case "plate_chain":
            {
                // Cota de malla con sobrevesta.
                var chain = T(Vg.Col(170, 175, 185));
                Cover(chain, 0.12f);
                for (var r = 0; r < 4; r++)
                {
                    for (var c = -4; c <= 4; c++)
                        vg.Circle((c * rx * 0.22f) + (r % 2 * rx * 0.11f), y - (ry * 0.2f) + (r * ry * 0.3f), 1.1f, Vg.Darken(chain, 0.3f));
                }

                vg.Poly(new Vector2[] { new(-rx * 0.38f, y - (ry * 0.7f)), new(rx * 0.38f, y - (ry * 0.7f)), new(rx * 0.32f, y + (ry * 1.05f)), new(-rx * 0.32f, y + (ry * 1.05f)) }, Vg.Col(60, 90, 160), line, 1.3f);
                vg.Line(-rx * 0.33f, y + (ry * 0.95f), rx * 0.33f, y + (ry * 0.95f), Gold, 1.6f);
                vg.Star(0, y + (ry * 0.2f), 4, Gold);
                return true;
            }

            case "leather_straps":
            {
                // Cuero con correas cruzadas y bolsitas.
                var hide = T(Vg.Col(150, 100, 65));
                Cover(hide, 0.18f);
                var strap = Vg.Col(80, 50, 35);
                vg.Line(-rx * 0.8f, y - (ry * 0.6f), rx * 0.7f, y + (ry * 0.4f), strap, 3);
                vg.Line(rx * 0.8f, y - (ry * 0.6f), -rx * 0.7f, y + (ry * 0.4f), strap, 3);
                vg.Circle(0, y - (ry * 0.08f), 2.4f, Vg.Col(200, 200, 210), line, 1);
                vg.Line(-rx * 0.9f, y + (ry * 0.5f), rx * 0.9f, y + (ry * 0.5f), strap, 3.2f);
                foreach (var px in new[] { -rx * 0.55f, rx * 0.25f })
                    vg.Rect(px, y + (ry * 0.5f), px + 7, y + (ry * 0.5f) + 7, Vg.Col(170, 120, 75), line, 1);
                return true;
            }

            case "leather_fur":
            {
                // Chaqueta de cuero con cuello de pelo.
                var hide = T(Vg.Col(110, 75, 55));
                Cover(hide, 0.15f);
                vg.Line(0, y - (ry * 0.6f), 0, y + ry, Vg.Darken(hide, 0.3f), 1.4f);
                for (var i = 0; i < 3; i++)
                    vg.Circle(2.5f, y - (ry * 0.2f) + (i * 6), 1.3f, Gold);
                for (var i = 0; i < 7; i++)
                {
                    var a = MathF.PI + 0.5f + (i * (MathF.PI - 1f) / 6);
                    vg.Circle(MathF.Cos(a) * rx * 0.85f, y - (ry * 0.15f) + (MathF.Sin(a) * ry * 0.6f), 4, Vg.Col(240, 230, 210), Vg.Col(200, 185, 160), 1);
                }

                return true;
            }

            case "leather_hunter":
            {
                // Arnés de cazador con carcaj a la espalda.
                vg.Poly(new Vector2[] { new(rx * 0.55f, y - (ry * 1.35f)), new(rx * 0.95f, y - (ry * 1.2f)), new(rx * 0.75f, y + (ry * 0.4f)), new(rx * 0.35f, y + (ry * 0.25f)) }, Vg.Col(130, 80, 50), line, 1.3f);
                foreach (var dx in new[] { 0.55f, 0.72f, 0.88f })
                    vg.Tri(rx * dx, y - (ry * 1.3f), (rx * dx) - 2.5f, y - (ry * 1.3f) - 7, (rx * dx) + 2.5f, y - (ry * 1.3f) - 7, Vg.Col(230, 80, 70), line, 0.9f);
                var hide = T(Vg.Col(160, 120, 80));
                Cover(hide, 0.2f);
                vg.Line(-rx * 0.8f, y - (ry * 0.5f), rx * 0.8f, y + (ry * 0.6f), Vg.Col(80, 50, 35), 3);
                vg.Line(-rx * 0.9f, y + (ry * 0.4f), rx * 0.9f, y + (ry * 0.4f), Vg.Col(80, 50, 35), 3);
                Leaf(vg, new Vector2(-rx * 0.45f, y + (ry * 0.15f)), 0.6f, 9, 3, Vg.Col(110, 170, 80), line);
                return true;
            }

            case "robe_rope":
            case "robe_night":
            case "robe_mantle":
            {
                var cloth = T(id switch { "robe_rope" => Vg.Col(150, 60, 70), "robe_night" => Vg.Col(40, 50, 110), _ => Vg.Col(90, 70, 140) });
                Cover(cloth, 0.1f);
                vg.Poly(new Vector2[] { new(-rx * 0.95f, y + 2), new(rx * 0.95f, y + 2), new(rx * 1.08f, -2), new(-rx * 1.08f, -2) }, cloth, line, 1.4f);
                if (id == "robe_rope")
                {
                    // Toga con cinturón de cuerda y borlas.
                    var rope = Vg.Col(230, 200, 130);
                    vg.Line(-rx * 0.9f, y + (ry * 0.25f), rx * 0.9f, y + (ry * 0.25f), rope, 2.6f);
                    vg.Line(rx * 0.2f, y + (ry * 0.25f), rx * 0.15f, y + (ry * 0.95f), rope, 1.6f);
                    vg.Line(rx * 0.35f, y + (ry * 0.25f), rx * 0.4f, y + (ry * 0.85f), rope, 1.6f);
                    vg.Circle(rx * 0.15f, y + (ry * 0.95f) + 2, 2.4f, rope, line, 0.9f);
                    vg.Circle(rx * 0.4f, y + (ry * 0.85f) + 2, 2.4f, rope, line, 0.9f);
                    vg.Line(-rx * 1.05f, -3, rx * 1.05f, -3, Vg.Col(240, 220, 160), 2.4f);
                }
                else if (id == "robe_night")
                {
                    // Toga de noche con lunas y estrellas en el bajo.
                    vg.Rect(-rx * 1.06f, -9, rx * 1.06f, -2, Vg.Col(70, 80, 160), line, 1.1f);
                    for (var i = -2; i <= 2; i++)
                    {
                        if (i % 2 == 0)
                            vg.Star(i * rx * 0.42f, -5.5f, 2.6f, Vg.Col(255, 230, 120));
                        else
                        {
                            vg.Circle(i * rx * 0.42f, -5.5f, 2.6f, Vg.Col(255, 230, 120));
                            vg.Circle((i * rx * 0.42f) + 1.4f, -6.3f, 2.2f, Vg.Col(70, 80, 160));
                        }
                    }

                    vg.Star(-rx * 0.4f, y + 2, 2.2f, Vg.Col(255, 240, 150));
                    vg.Star(rx * 0.45f, y + 6, 1.8f, Vg.Col(255, 240, 150));
                }
                else
                {
                    // Toga con hombreras de mago y abotonada.
                    foreach (var s in new[] { -1f, 1f })
                    {
                        vg.Ellipse(s * rx * 0.85f, y - (ry * 0.45f), 9, 6.5f, Vg.Col(120, 90, 170), line, 1.4f);
                        vg.Arc(s * rx * 0.85f, y - (ry * 0.45f), 9, 6.5f, 0.1f, MathF.PI - 0.1f, Gold, 1.6f);
                    }

                    vg.Line(0, y - (ry * 0.3f), 0, -3, Gold, 1.6f);
                    for (var i = 0; i < 4; i++)
                        vg.Circle(0, y + (i * 5), 1.4f, Gold);
                    vg.Line(-rx * 1.05f, -3, rx * 1.05f, -3, Gold, 2.4f);
                }

                return true;
            }
        }

        return false;
    }

    // ---------------- Armas ----------------

    public static bool Weapon(Vg v, string id, Rarity rarity, float x, float y, uint line, float time, (Vector2 L, Vector2 R, float Rad) hands)
    {
        switch (id)
        {
            case "sword_kite":
            {
                // Espada ancha y escudo de cometa.
                v.Line(x, y, x + 6, y - 22, line, 5.6f);
                v.Line(x, y, x + 6, y - 22, Vg.Col(215, 220, 230), 4.2f);
                v.Line(x + 1.5f, y - 4, x + 6, y - 20, Vg.Col(250, 250, 255), 1);
                v.Line(x - 4, y - 1, x + 5, y + 2, Gold, 2.6f);
                v.Circle(x - 1, y + 4, 2, Gold);
                var sh = new Vector2[] { new(-18, y - 10), new(-10, y - 7), new(-11, y + 5), new(-18, y + 16), new(-25, y + 5), new(-26, y - 7) };
                v.Poly(sh, Vg.Col(200, 60, 60), line, 1.4f);
                v.Line(-18, y - 9, -18, y + 14, White, 2.6f);
                v.Line(-25, y - 2, -11, y - 2, White, 2.6f);
                return true;
            }

            case "sword_round":
            {
                // Espada de guarda dorada y escudo redondo de madera.
                v.Line(x, y, x + 6, y - 22, Vg.Col(210, 215, 225), 3);
                v.Curve(x - 5, y - 3, x + 1, y + 3, x + 6, y - 1, Gold, 2.4f);
                v.Line(x, y, x - 1.5f, y + 6, Vg.Col(90, 60, 40), 2.4f);
                v.Circle(-18, y + 2, 11.5f, Vg.Col(160, 110, 65), line, 1.4f);
                v.Circle(-18, y + 2, 8.5f, None, Vg.Darken(Vg.Col(160, 110, 65), 0.3f), 1.2f);
                for (var i = 0; i < 6; i++)
                {
                    var a = i * MathF.Tau / 6;
                    v.Circle(-18 + (MathF.Cos(a) * 10), y + 2 + (MathF.Sin(a) * 10), 1, Vg.Col(220, 220, 230));
                }

                v.Circle(-18, y + 2, 3.4f, Vg.Col(200, 205, 215), line, 1);
                return true;
            }

            case "sword_moogle":
            {
                // Espada brillante y escudo de moogle con pompón.
                v.Line(x, y, x + 6, y - 22, Vg.Col(170, 220, 255, 90), 6);
                v.Line(x, y, x + 6, y - 22, Vg.Col(235, 245, 255), 3);
                v.Line(x - 3, y - 2, x + 5, y + 1, Vg.Col(120, 80, 160), 2.4f);
                v.Ellipse(-18, y + 3, 10, 12, White, line, 1.4f);
                v.Line(-18, y - 9, -18, y - 15, line, 1.2f);
                v.Circle(-18, y - 16, 3.2f, Vg.Col(220, 60, 70), line, 1);
                v.Tri(-26, y + 1, -33, y - 4, -29, y + 6, Vg.Col(160, 120, 200), line, 1);
                v.Tri(-10, y + 1, -3, y - 4, -7, y + 6, Vg.Col(160, 120, 200), line, 1);
                v.Circle(-18, y + 5, 2.2f, Vg.Col(222, 84, 78));
                return true;
            }

            case "staff_flower":
            {
                // Bastón florido.
                v.Line(x, y + 10, x + 4, y - 24, Wood, 2.6f);
                Leaf(v, new Vector2(x + 1, y - 22), 2.4f, 8, 2.6f, Vg.Col(110, 170, 80), line);
                Leaf(v, new Vector2(x + 8, y - 24), 0.5f, 8, 2.6f, Vg.Col(110, 170, 80), line);
                Flower(v, x + 4, y - 28, 3.2f, Vg.Col(250, 170, 200));
                return true;
            }

            case "staff_ring":
            {
                // Bastón con aro y gema flotando dentro.
                v.Line(x, y + 10, x + 4, y - 20, Vg.Col(240, 235, 225), 2.6f);
                v.Circle(x + 4.5f, y - 27, 7, None, Gold, 2.2f);
                v.Poly(new Vector2[] { new(x + 4.5f, y - 32), new(x + 8, y - 27), new(x + 4.5f, y - 22), new(x + 1, y - 27) }, Vg.Col(140, 255, 190), line, 1);
                v.Curve(x + 1, y - 20, x - 4, y - 14, x - 2, y - 8, Vg.Col(120, 180, 240), 1.6f);
                return true;
            }

            case "staff_moon":
            {
                // Bastón de luna con campanita.
                v.Line(x, y + 10, x + 4, y - 22, Vg.Col(230, 225, 215), 2.6f);
                v.Arc(x + 4, y - 28, 6, 6, 0.9f, MathF.Tau - 0.9f, Gold, 3.4f);
                v.Line(x + 4, y - 22, x + 9, y - 18, Vg.Col(200, 170, 80), 1);
                v.Tri(x + 6.5f, y - 14, x + 11.5f, y - 14, x + 9, y - 19, Gold, line, 0.9f);
                v.Star(x + 7, y - 28, 2.2f, Vg.Col(255, 240, 150));
                return true;
            }

            case "axe_double":
            {
                // Hacha de doble filo.
                v.Line(x, y + 6, x + 6, y - 22, Vg.Col(140, 100, 60), 2.6f);
                var c = new Vector2(x + 5.5f, y - 18);
                v.Poly(new Vector2[] { c + new Vector2(1, -4), c + new Vector2(9, -9), c + new Vector2(10, 5), c + new Vector2(1, 3) }, Vg.Col(200, 205, 215), line, 1.2f);
                v.Poly(new Vector2[] { c + new Vector2(-1, -4), c + new Vector2(-9, -8), c + new Vector2(-9, 6), c + new Vector2(-1, 3) }, Vg.Col(200, 205, 215), line, 1.2f);
                v.Circle(c.X, c.Y, 2.2f, Gold, line, 1);
                return true;
            }

            case "axe_wood":
            {
                // Hacha de leñador con mango vendado.
                v.Line(x - 1, y + 8, x + 6, y - 22, Vg.Col(160, 115, 70), 2.8f);
                for (var i = 0; i < 3; i++)
                    v.Line(x - 2 + (i * 0.7f), y + 4 - (i * 3), x + 1 + (i * 0.7f), y + 5 - (i * 3), Vg.Col(200, 60, 60), 1.6f);
                v.Poly(new Vector2[] { new(x + 5, y - 23), new(x + 15, y - 25), new(x + 16, y - 14), new(x + 6, y - 15) }, Vg.Col(190, 195, 205), line, 1.2f);
                v.Line(x + 15, y - 24, x + 16, y - 15, Vg.Col(245, 245, 250), 1.3f);
                return true;
            }

            case "axe_bearded":
            {
                // Hacha barbada con hoja curva.
                v.Line(x, y + 6, x + 6, y - 22, Vg.Col(90, 65, 50), 2.6f);
                var c = new Vector2(x + 9, y - 17);
                v.Fan(c, new Vector2[] { new(x + 4.5f, y - 22), new(x + 11, y - 27), new(x + 15, y - 19), new(x + 13, y - 9), new(x + 9, y - 7), new(x + 7, y - 14) }, Vg.Col(205, 210, 220), line, 1.2f);
                v.Arc(c.X, c.Y, 6, 9, -1.1f, 1.2f, Vg.Col(245, 245, 250), 1.2f);
                return true;
            }

            case "bow_recurve":
            {
                // Arco recurvo con flecha preparada.
                v.Curve(x + 3, y - 24, x + 16, y - 6, x + 3, y + 12, Vg.Col(140, 90, 50), 2.8f);
                v.Curve(x + 3, y - 24, x + 1, y - 27, x + 4, y - 29, Vg.Col(140, 90, 50), 2);
                v.Curve(x + 3, y + 12, x + 1, y + 15, x + 4, y + 17, Vg.Col(140, 90, 50), 2);
                v.Line(x + 3, y - 24, x + 2, y - 6, Vg.Col(230, 230, 230), 1);
                v.Line(x + 2, y - 6, x + 3, y + 12, Vg.Col(230, 230, 230), 1);
                v.Line(x - 4, y - 6, x + 16, y - 6, Vg.Col(150, 110, 70), 1.6f);
                v.Tri(x + 16, y - 8.5f, x + 16, y - 3.5f, x + 21, y - 6, Vg.Col(200, 205, 215), line, 0.9f);
                v.Tri(x - 4, y - 6, x - 7, y - 9, x - 1, y - 6, Vg.Col(230, 80, 70));
                v.Tri(x - 4, y - 6, x - 7, y - 3, x - 1, y - 6, Vg.Col(230, 80, 70));
                return true;
            }

            case "bow_long":
            {
                // Arco largo con plumas colgando.
                v.Arc(x + 2, y - 6, 9, 22, -1.45f, 1.45f, Vg.Col(120, 80, 45), 2.8f);
                v.Line(x + 3, y - 28, x + 3, y + 16, Vg.Col(230, 230, 230), 1);
                v.Rect(x + 9, y - 9, x + 12, y - 3, Vg.Col(200, 60, 60), line, 0.8f);
                Feather(v, new Vector2(x + 10.5f, y - 3), new Vector2(x + 7, y + 8), White, line);
                Feather(v, new Vector2(x + 10.5f, y - 3), new Vector2(x + 13, y + 9), Vg.Col(120, 180, 240), line);
                return true;
            }

            case "bow_leaf":
            {
                // Arco de madera viva, con hojas y una flor.
                v.Arc(x + 2, y - 6, 8, 18, -1.4f, 1.4f, Vg.Col(110, 140, 70), 2.8f);
                v.Line(x + 3, y - 23, x + 3, y + 11, Vg.Col(230, 230, 230), 1);
                foreach (var (a, s) in new[] { (-1.1f, 1f), (-0.5f, -1f), (0.5f, 1f), (1.1f, -1f) })
                    Leaf(v, new Vector2(x + 2 + (MathF.Cos(a) * 8) + 2, y - 6 + (MathF.Sin(a) * 18)), a + (s * 0.9f), 7, 2.2f, Vg.Col(120, 190, 90), line);
                Flower(v, x + 10, y - 6, 2.4f, White);
                return true;
            }

            case "rod_crystal":
            {
                // Vara con un cristal flotando encima.
                v.Line(x, y + 8, x + 4, y - 18, Vg.Col(70, 55, 90), 2.4f);
                v.Tri(x + 1, y - 18, x + 7, y - 18, x + 4, y - 21, Gold, line, 0.9f);
                v.Ellipse(x + 4.5f, y - 29, 7, 9, Vg.Col(120, 200, 255, 60));
                v.Poly(new Vector2[] { new(x + 4.5f, y - 37), new(x + 9, y - 29), new(x + 4.5f, y - 22), new(x, y - 29) }, Vg.Col(120, 200, 255), line, 1.1f);
                v.Line(x + 4.5f, y - 36, x + 4.5f, y - 23, Vg.Col(220, 245, 255), 1);
                for (var i = 0; i < 3; i++)
                {
                    var a = (time * 2) + (i * MathF.Tau / 3);
                    v.Circle(x + 4.5f + (MathF.Cos(a) * 10), y - 29 + (MathF.Sin(a) * 4), 1.2f, Vg.Col(200, 240, 255));
                }

                return true;
            }

            case "rod_twisted":
            {
                // Vara retorcida con un orbe de fuego.
                v.Curve(x, y + 8, x + 5, y - 2, x + 1, y - 9, Vg.Col(120, 80, 50), 2.6f);
                v.Curve(x + 1, y - 9, x - 2, y - 15, x + 4, y - 20, Vg.Col(120, 80, 50), 2.6f);
                v.Circle(x + 4.5f, y - 25, 7.5f, Vg.Col(255, 140, 60, 60));
                v.Circle(x + 4.5f, y - 25, 5, Vg.Col(240, 110, 60), line, 1.1f);
                v.Circle(x + 3, y - 26.5f, 1.6f, Vg.Col(255, 230, 180));
                v.Curve(x + 4, y - 20, x - 1, y - 23, x + 1, y - 29, Vg.Col(120, 80, 50), 1.6f);
                v.Curve(x + 4, y - 20, x + 10, y - 23, x + 8, y - 29, Vg.Col(120, 80, 50), 1.6f);
                return true;
            }

            case "rod_moon":
            {
                // Vara de luna creciente con estrella.
                v.Line(x, y + 8, x + 4, y - 20, Vg.Col(230, 225, 240), 2.4f);
                v.Arc(x + 4, y - 27, 7, 7, -0.7f, MathF.PI + 0.7f, Vg.Col(200, 160, 255), 3.4f);
                v.Star(x + 4, y - 29, 4, Vg.Col(255, 230, 120), time);
                v.Circle(x + 4, y - 20, 1.8f, Gold);
                return true;
            }

            case "daggers_kunai":
            case "daggers_curved":
            case "daggers_crystal":
                foreach (var (hand, side) in new[] { (hands.L, -1f), (hands.R, 1f) })
                {
                    var gx = hand.X + side;
                    var gy = hand.Y - 3;
                    if (id == "daggers_kunai")
                    {
                        // Kunai: hoja de punta de lanza, mango vendado y anilla.
                        v.Line(hand.X, hand.Y + 4, gx, gy, Vg.Col(170, 50, 50), 3);
                        v.Circle(hand.X - (side * 0.5f), hand.Y + 6.5f, 2.2f, None, Vg.Col(120, 125, 140), 1.4f);
                        v.Poly(new Vector2[] { new(gx, gy + 1), new(gx - 2.8f + (side * 1.2f), gy - 6), new(gx + (side * 5), gy - 16), new(gx + 2.8f + (side * 2.2f), gy - 5) }, Vg.Col(140, 145, 160), line, 1.1f);
                        v.Line(gx + (side * 0.8f), gy - 2, gx + (side * 4), gy - 13, Vg.Col(200, 205, 215), 1);
                    }
                    else if (id == "daggers_curved")
                    {
                        // Dagas curvas, como garras.
                        v.Line(hand.X, hand.Y + 4, gx, gy, Vg.Col(60, 50, 70), 3);
                        v.Curve(gx, gy, gx + (side * 10), gy - 5, gx + (side * 5), gy - 16, line, 4.6f);
                        v.Curve(gx, gy, gx + (side * 10), gy - 5, gx + (side * 5), gy - 16, Vg.Col(210, 215, 225), 3);
                        v.Curve(gx + (side * 1.5f), gy - 1, gx + (side * 8.5f), gy - 5.5f, gx + (side * 5), gy - 14, Vg.Col(250, 250, 255), 0.9f);
                        v.Circle(gx, gy, 1.8f, Gold, line, 0.8f);
                    }
                    else
                    {
                        // Dagas de cristal que brillan.
                        v.Ellipse(gx + (side * 3), gy - 8, 6, 10, Vg.Col(120, 200, 255, 50));
                        v.Line(hand.X, hand.Y + 4, gx, gy, Vg.Col(200, 205, 220), 3);
                        v.Poly(new Vector2[] { new(gx - 2, gy), new(gx + 2, gy), new(gx + (side * 6), gy - 16) }, Vg.Col(130, 210, 255), line, 1.1f);
                        v.Line(gx, gy - 1, gx + (side * 4.5f), gy - 13, Vg.Col(230, 250, 255), 1);
                        v.Line(gx - 4, gy - 0.5f, gx + 4, gy + 0.5f, Vg.Col(200, 205, 220), 2);
                    }
                }

                return true;

            case "wraps_iron":
            case "wraps_tiger":
            case "wraps_spirit":
                foreach (var (hand, side) in new[] { (hands.L, -1f), (hands.R, 1f) })
                {
                    var r = hands.Rad;
                    if (id == "wraps_iron")
                    {
                        // Vendas con nudilleras de hierro.
                        v.Ellipse(hand.X, hand.Y + (r * 0.3f), r * 1.02f, r * 1.05f, Vg.Col(235, 225, 205), line, 1.2f);
                        v.Line(hand.X - (r * 0.95f), hand.Y + (r * 0.75f), hand.X + (r * 0.95f), hand.Y + (r * 1.0f), Vg.Col(150, 130, 110), 1.2f);
                        v.Ellipse(hand.X, hand.Y - (r * 0.25f), r * 1.1f, r * 0.5f, Vg.Col(175, 180, 192), line, 1.2f);
                        for (var i = -1; i <= 1; i++)
                            v.Circle(hand.X + (i * r * 0.55f), hand.Y - (r * 0.3f), 1.1f, Vg.Col(240, 240, 250));
                    }
                    else if (id == "wraps_tiger")
                    {
                        // Vendas de tigre con borla.
                        v.Ellipse(hand.X, hand.Y + (r * 0.3f), r * 1.02f, r * 1.05f, Vg.Col(240, 150, 50), line, 1.2f);
                        for (var i = -1; i <= 1; i++)
                            v.Line(hand.X + (i * r * 0.5f) - 1, hand.Y - (r * 0.5f), hand.X + (i * r * 0.5f) + 1, hand.Y + (r * 0.2f), Vg.Col(50, 35, 30), 1.4f);
                        v.Curve(hand.X + (side * r * 0.8f), hand.Y + (r * 0.9f), hand.X + (side * (r + 3)), hand.Y + r + 2, hand.X + (side * (r + 2)), hand.Y + r + 6, Vg.Col(200, 50, 50), 1.4f);
                        v.Circle(hand.X + (side * (r + 2)), hand.Y + r + 7, 2, Vg.Col(200, 50, 50), line, 0.8f);
                    }
                    else
                    {
                        // Puños de espíritu: llamitas azules alrededor.
                        v.Circle(hand.X, hand.Y, r * 1.7f, Vg.Col(110, 190, 255, 45));
                        for (var i = 0; i < 3; i++)
                        {
                            var fx = hand.X + ((i - 1) * r * 0.6f);
                            var k = MathF.Sin((time * 6) + i) * 1.5f;
                            v.Tri(fx - 2.5f, hand.Y - (r * 0.3f), fx + 2.5f, hand.Y - (r * 0.3f), fx, hand.Y - (r * 1.4f) - 3 - k, Vg.Col(140, 210, 255, 200));
                        }

                        v.Ellipse(hand.X, hand.Y + (r * 0.3f), r * 1.02f, r * 1.05f, Vg.Col(225, 240, 255), line, 1.2f);
                        v.Line(hand.X - (r * 0.95f), hand.Y, hand.X + (r * 0.95f), hand.Y + (r * 0.35f), Vg.Col(90, 160, 240), 1.3f);
                        v.Line(hand.X - (r * 0.95f), hand.Y + (r * 0.7f), hand.X + (r * 0.95f), hand.Y + (r * 1.0f), Vg.Col(90, 160, 240), 1.3f);
                    }
                }

                return true;

            // ---------- Guerrero: hachas grandes ----------
            case "greataxe_double":
            {
                // Hacha grande de doble hoja.
                v.Line(x - 2, y + 12, x + 8, y - 28, Vg.Col(110, 75, 45), 3.4f);
                var c = new Vector2(x + 7, y - 22);
                v.Poly(new Vector2[] { c + new Vector2(1, -5), c + new Vector2(13, -12), c + new Vector2(14, 7), c + new Vector2(1, 4) }, Vg.Col(200, 205, 215), line, 1.3f);
                v.Poly(new Vector2[] { c + new Vector2(-1, -5), c + new Vector2(-11, -11), c + new Vector2(-11, 7), c + new Vector2(-1, 4) }, Vg.Col(200, 205, 215), line, 1.3f);
                v.Line(c.X + 13, c.Y - 11, c.X + 14, c.Y + 6, Vg.Col(245, 245, 250), 1.2f);
                v.Circle(c.X, c.Y, 2.6f, Gold, line, 1);
                return true;
            }

            case "greataxe_crescent":
            {
                // Hacha grande con hoja de media luna.
                v.Line(x - 2, y + 12, x + 8, y - 28, Vg.Col(60, 50, 60), 3.4f);
                const int n = 12;
                var outer = new Vector2[n];
                var inner = new Vector2[n];
                for (var i = 0; i < n; i++)
                {
                    var a = -1.35f + (i * 2.7f / (n - 1));
                    outer[i] = new Vector2(x + 7 + (MathF.Cos(a) * 13), y - 20 + (MathF.Sin(a) * 13));
                    inner[i] = new Vector2(x + 4 + (MathF.Cos(a) * 9), y - 20 + (MathF.Sin(a) * 8));
                }

                for (var i = 0; i < n - 1; i++)
                    v.Poly(new[] { outer[i], outer[i + 1], inner[i + 1], inner[i] }, Vg.Col(205, 210, 222), Vg.Col(205, 210, 222), 0.8f);
                v.Outline(outer, line, 1.3f, false);
                v.Outline(inner, line, 1.3f, false);
                v.Arc(x + 7, y - 20, 11.5f, 11.5f, -1.1f, 1.1f, Vg.Col(250, 250, 255), 1.1f);
                return true;
            }

            case "greataxe_rune":
            {
                // Hacha grande de hoja oscura con runas que brillan.
                v.Ellipse(x + 13, y - 21, 11, 12, Vg.Col(100, 180, 255, 45));
                v.Line(x - 2, y + 12, x + 8, y - 28, Vg.Col(40, 35, 45), 3.4f);
                v.Poly(new Vector2[] { new(x + 5, y - 23), new(x + 19, y - 32), new(x + 21, y - 13), new(x + 9, y - 12) }, Vg.Col(70, 70, 90), line, 1.3f);
                v.Line(x + 12, y - 25, x + 14, y - 18, Vg.Col(120, 200, 255), 1.4f);
                v.Line(x + 14, y - 18, x + 17, y - 22, Vg.Col(120, 200, 255), 1.4f);
                v.Line(x + 16, y - 15, x + 18, y - 26, Vg.Col(120, 200, 255), 1.2f);
                v.Line(x + 19, y - 30, x + 20, y - 15, Vg.Col(170, 220, 255), 1.2f);
                return true;
            }

            // ---------- Astrólogo: globos y cartas ----------
            case "globe_cards":
            {
                // Tres cartas que flotan.
                void Card(float cx, float cy, float ang, uint mark)
                {
                    var (c, s) = (MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 P(float px, float py) => new(cx + (px * c) - (py * s), cy + (px * s) + (py * c));
                    v.Poly(new[] { P(-4, -6), P(4, -6), P(4, 6), P(-4, 6) }, White, line, 1.1f);
                    v.Poly(new[] { P(-3, -5), P(3, -5), P(3, 5), P(-3, 5) }, Vg.Col(0, 0, 0, 0), Gold, 0.8f);
                    v.Star(cx, cy, 2.4f, mark, ang);
                }

                Card(x + 1, y - 22, -0.3f, Vg.Col(240, 120, 90));
                Card(x + 10, y - 18, 0.15f, Vg.Col(90, 150, 240));
                Card(x + 16, y - 9, 0.5f, Vg.Col(240, 200, 80));
                return true;
            }

            case "globe_planet":
            {
                // Planeta con anillo y dos lunas.
                v.Line(x + 4, y - 8, x + 4, y + 6, Vg.Col(190, 150, 70), 2.2f);
                v.Arc(x + 4, y - 15, 13, 4, MathF.PI, MathF.Tau, Vg.Col(230, 210, 160), 1.8f);
                v.Circle(x + 4, y - 15, 7.5f, Vg.Col(230, 140, 80), line, 1.3f);
                v.Arc(x + 4, y - 15, 5, 2.2f, 0.3f, MathF.PI - 0.3f, Vg.Col(200, 110, 60), 1.2f);
                v.Arc(x + 4, y - 15, 13, 4, 0, MathF.PI, Vg.Col(230, 210, 160), 1.8f);
                v.Circle(x - 7, y - 24, 2, Vg.Col(220, 220, 235), line, 0.8f);
                v.Circle(x + 15, y - 26, 1.5f, Vg.Col(200, 230, 255), line, 0.8f);
                return true;
            }

            case "globe_sun":
            {
                // Sol dorado con rayos, sobre un mango corto.
                v.Line(x + 4, y - 8, x + 4, y + 6, Vg.Col(190, 150, 70), 2.2f);
                for (var i = 0; i < 8; i++)
                {
                    var a = (i * MathF.Tau / 8) + (time * 0.5f);
                    var (c, s) = (MathF.Cos(a), MathF.Sin(a));
                    v.Tri(x + 4 + (c * 6) - (s * 2.2f), y - 16 + (s * 6) + (c * 2.2f), x + 4 + (c * 6) + (s * 2.2f), y - 16 + (s * 6) - (c * 2.2f), x + 4 + (c * 12), y - 16 + (s * 12), Vg.Col(255, 200, 80));
                }

                v.Circle(x + 4, y - 16, 7, Vg.Col(255, 220, 110), line, 1.3f);
                v.Circle(x + 2, y - 18, 2, Vg.Col(255, 250, 220));
                return true;
            }

            // ---------- Maquinista: armas de fuego ----------
            case "gun_rifle":
            {
                // Rifle largo con mira.
                v.Poly(new Vector2[] { new(x - 10, y - 6), new(x - 2, y - 7), new(x - 2, y + 1), new(x - 10, y + 3) }, Vg.Col(120, 80, 50), line, 1.1f);
                v.Rect(x - 2, y - 7, x + 26, y - 4, Vg.Col(110, 115, 125), line, 1.1f);
                v.Rect(x + 3, y - 11, x + 12, y - 8, Vg.Col(60, 60, 70), line, 1);
                v.Circle(x + 12, y - 9.5f, 1.3f, Vg.Col(150, 220, 255));
                v.Rect(x - 1, y - 4, x + 3, y + 5, Vg.Col(120, 80, 50), line, 1);
                return true;
            }

            case "gun_blaster":
            {
                // Pistola redonda que brilla.
                v.Rect(x + 11, y - 7.5f, x + 20, y - 3.5f, Vg.Col(120, 125, 135), line, 1.1f);
                v.Ellipse(x + 6, y - 5.5f, 8, 5.5f, Vg.Col(70, 170, 170), line, 1.2f);
                v.Circle(x + 6, y - 5.5f, 2.6f, Vg.Col(170, 255, 240), line, 0.8f);
                v.Circle(x + 21, y - 5.5f, 2.4f, Vg.Col(170, 255, 240, 160));
                v.Rect(x - 1, y - 2, x + 4, y + 6, Vg.Col(60, 60, 70), line, 1.1f);
                return true;
            }

            case "gun_cannon":
            {
                // Cañón de mano con aros de latón y humito.
                v.Rect(x - 3, y - 11, x + 17, y - 1, Vg.Col(60, 60, 70), line, 1.2f);
                v.Rect(x + 2, y - 11.5f, x + 4.5f, y - 0.5f, Vg.Col(200, 160, 70), line, 0.8f);
                v.Rect(x + 10, y - 11.5f, x + 12.5f, y - 0.5f, Vg.Col(200, 160, 70), line, 0.8f);
                v.Ellipse(x + 17, y - 6, 2.5f, 6, Vg.Col(40, 40, 45), line, 1.1f);
                v.Circle(x + 23, y - 9, 3, Vg.Col(220, 220, 220, 120));
                v.Circle(x + 27, y - 13, 2.2f, Vg.Col(220, 220, 220, 90));
                v.Rect(x - 1, y - 1, x + 4, y + 6, Vg.Col(120, 80, 50), line, 1);
                return true;
            }

            // ---------- Mago negro: varas elementales ----------
            case "flamerod_ice":
            {
                // Vara de hielo con un cristal y esquirlas.
                v.Ellipse(x + 4, y - 27, 8, 10, Vg.Col(150, 220, 255, 55));
                v.Line(x, y + 8, x + 4, y - 20, Vg.Col(170, 200, 230), 2.6f);
                v.Poly(new Vector2[] { new(x + 4, y - 36), new(x + 8, y - 27), new(x + 4, y - 19), new(x, y - 27) }, Vg.Col(170, 230, 255), line, 1.1f);
                v.Tri(x - 1, y - 22, x - 6, y - 27, x - 1, y - 26, Vg.Col(200, 240, 255), line, 0.8f);
                v.Tri(x + 9, y - 22, x + 14, y - 28, x + 9, y - 26, Vg.Col(200, 240, 255), line, 0.8f);
                v.Line(x + 4, y - 34, x + 4, y - 21, Vg.Col(240, 252, 255), 1);
                return true;
            }

            case "flamerod_thunder":
            {
                // Vara con un rayo en la punta.
                v.Ellipse(x + 5, y - 28, 8, 10, Vg.Col(255, 240, 120, 55));
                v.Line(x, y + 8, x + 4, y - 20, Vg.Col(60, 45, 70), 2.6f);
                v.Tri(x + 6, y - 38, x + 1, y - 27, x + 6, y - 28, Vg.Col(255, 225, 80), line, 1);
                v.Tri(x + 3, y - 29, x + 9, y - 29, x + 3, y - 19, Vg.Col(255, 225, 80), line, 1);
                return true;
            }

            case "flamerod_dark":
            {
                // Vara de llama morada con un núcleo oscuro.
                v.Line(x, y + 8, x + 4, y - 22, Vg.Col(30, 25, 35), 2.6f);
                v.Ellipse(x + 4, y - 28, 6, 9, Vg.Col(170, 90, 230, 200));
                v.Ellipse(x + 4, y - 26, 3.5f, 5, Vg.Col(230, 180, 255));
                v.Circle(x + 4, y - 25, 1.6f, Vg.Col(40, 20, 60));
                v.Circle(x + 9, y - 34, 1.2f, Vg.Col(200, 140, 255));
                v.Circle(x - 1, y - 32, 1, Vg.Col(200, 140, 255));
                return true;
            }

            // ---------- Invocador: libros ----------
            case "tome_red":
            {
                // Libro rojo con esquinas doradas y páginas sueltas.
                v.Poly(new Vector2[] { new(x + 10, y - 27), new(x + 16, y - 26), new(x + 15, y - 20), new(x + 9, y - 21) }, Vg.Col(250, 245, 230, 200), line, 0.8f);
                v.Rect(x - 4, y - 12, x + 10, y + 2, Vg.Col(170, 50, 55), line, 1.3f);
                foreach (var (cx, cy) in new[] { (x - 4, y - 12), (x + 10, y - 12), (x - 4, y + 2), (x + 10, y + 2) })
                    v.Circle(cx, cy, 1.6f, Gold);
                v.Poly(new Vector2[] { new(x + 3, y - 9), new(x + 6, y - 5), new(x + 3, y - 1), new(x, y - 5) }, Vg.Col(255, 120, 140), line, 0.9f);
                return true;
            }

            case "tome_scroll":
            {
                // Pergamino desenrollado con letras que brillan.
                v.Rect(x - 4, y - 22, x + 12, y - 2, Vg.Col(245, 230, 190), line, 1.2f);
                v.Ellipse(x + 4, y - 22, 9.5f, 2.5f, Vg.Col(150, 100, 60), line, 1);
                v.Ellipse(x + 4, y - 2, 9.5f, 2.5f, Vg.Col(150, 100, 60), line, 1);
                for (var i = 0; i < 4; i++)
                    v.Line(x - 1, y - 18 + (i * 4), x + 9 - ((i % 2) * 3), y - 18 + (i * 4), Vg.Col(90, 160, 120), 1.2f);
                return true;
            }

            case "tome_star":
            {
                // Libro de noche con una estrella y gemas que giran.
                v.Rect(x - 4, y - 12, x + 10, y + 2, Vg.Col(40, 50, 100), line, 1.3f);
                v.Line(x + 3, y - 12, x + 3, y + 2, Vg.Col(200, 200, 255), 1);
                v.Star(x + 3, y - 5, 3.6f, Vg.Col(255, 230, 120));
                uint[] gems = { Vg.Col(255, 120, 140), Vg.Col(120, 230, 200), Vg.Col(130, 170, 255) };
                for (var i = 0; i < 3; i++)
                {
                    var a = (time * 1.4f) + (i * MathF.Tau / 3);
                    var gx = x + 3 + (MathF.Cos(a) * 11);
                    var gy = y - 21 + (MathF.Sin(a) * 4);
                    v.Poly(new Vector2[] { new(gx, gy - 3), new(gx + 2.4f, gy), new(gx, gy + 3), new(gx - 2.4f, gy) }, gems[i], line, 0.8f);
                }

                return true;
            }
        }

        return false;
    }
}
