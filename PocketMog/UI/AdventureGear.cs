using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Cómo se ven las piezas de equipo de aventura sobre el moogle. Cada tipo tiene su dibujo; la rareza se nota en los
/// detalles: las raras con adornos azules y las épicas en morado y con brillo.
/// Coordenadas del moogle a su escala (las da <see cref="MogPainter"/>), así siguen sus saltos y balanceos.
/// </summary>
public static partial class AdventureGear
{
    private static uint Trim(Rarity r, uint common) => r switch
    {
        Rarity.Epic => Vg.Col(190, 120, 255),
        Rarity.Rare => Vg.Col(90, 160, 240),
        _ => common,
    };

    /// <summary>Brillo de las piezas épicas: unas chispitas que giran alrededor.</summary>
    private static void Sparkle(Vg vg, Rarity r, float cx, float cy, float rx, float ry, float time)
    {
        if (r != Rarity.Epic)
            return;
        for (var i = 0; i < 3; i++)
        {
            var a = (time * 1.6f) + (i * MathF.Tau / 3);
            var k = 0.5f + (0.5f * MathF.Sin((time * 4) + i));
            vg.Star(cx + (MathF.Cos(a) * rx), cy + (MathF.Sin(a) * ry), 2.2f + k, Vg.Col(235, 210, 255, (int)(120 + (120 * k))), time + i);
        }
    }

    /// <summary>Contorno de la parte de arriba de la cabeza (de un lado a otro pasando por arriba), algo más grande que ella.</summary>
    private static Vector2[] Dome(float hy, float rx, float ry, float cut, float grow, int n = 16)
    {
        var pts = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var a = MathF.PI + cut + (i * (MathF.PI - (2 * cut)) / (n - 1));
            pts[i] = new Vector2(MathF.Cos(a) * rx * grow, hy + (MathF.Sin(a) * ry * grow));
        }

        return pts;
    }

    /// <summary>Una pluma: forma de hoja de la base a la punta, con su nervio en medio.</summary>
    private static void Feather(Vg vg, Vector2 from, Vector2 to, uint col, uint line)
    {
        var d = to - from;
        var n = Vector2.Normalize(new Vector2(-d.Y, d.X)) * (d.Length() * 0.22f);
        var mid = from + (d * 0.45f);
        vg.Poly(new[] { from, mid + n, to, mid - n }, col, line, 1.1f);
        vg.Line(from.X, from.Y, to.X - (d.X * 0.1f), to.Y - (d.Y * 0.1f), Vg.Darken(col, 0.35f), 1.1f);
        var a = from + (d * 0.3f);
        var b = from + (d * 0.65f);
        vg.Line(a.X, a.Y, a.X + (n.X * 0.7f) + (d.X * 0.1f), a.Y + (n.Y * 0.7f) + (d.Y * 0.1f), Vg.Darken(col, 0.25f), 0.9f);
        vg.Line(b.X, b.Y, b.X - (n.X * 0.6f) + (d.X * 0.1f), b.Y - (n.Y * 0.6f) + (d.Y * 0.1f), Vg.Darken(col, 0.25f), 0.9f);
    }

    public static void Head(Vg vg, string id, Rarity rarity, float hy, float rx, float ry, uint line, float time)
    {
        if (HeadMore(vg, id, rarity, hy, rx, ry, line, time))
        {
            Sparkle(vg, rarity, 0, hy - (ry * 0.6f), rx * 0.95f, ry * 0.45f, time);
            return;
        }

        var top = hy - ry;
        switch (id)
        {
            case "helm":
            {
                // Yelmo de metal con cresta y protector de nariz.
                var steel = rarity == Rarity.Epic ? Vg.Col(200, 185, 235) : Vg.Col(190, 198, 212);
                vg.Poly(Dome(hy, rx, ry, 0.32f, 1.07f), steel, line, 1.8f);
                var band = hy - (ry * 0.33f);
                vg.Rect(-rx * 0.98f, band - 4, rx * 0.98f, band + 1, Trim(rarity, Vg.Col(150, 158, 175)), line, 1.2f);
                vg.Rect(-2.5f, band, 2.5f, band + 9, steel, line, 1.1f);
                vg.Curve(-rx * 0.5f, top + 6, 0, top - 10, rx * 0.5f, top + 6, Trim(rarity, Vg.Col(200, 60, 60)), 4);
                for (var i = -1; i <= 1; i += 2)
                    vg.Circle(i * rx * 0.6f, band - 1.5f, 1.4f, Vg.Col(240, 240, 250));
                Sparkle(vg, rarity, 0, top + 4, rx * 0.9f, ry * 0.35f, time);
                break;
            }

            case "hood":
            {
                // Capucha de tela que cae por los lados y deja la cara al aire (se rellena por tramos, porque es hueca).
                var cloth = rarity switch { Rarity.Epic => Vg.Col(110, 70, 150), Rarity.Rare => Vg.Col(60, 90, 140), _ => Vg.Col(90, 120, 80) };
                vg.Tri(-4, top - 2, 6, top - 12, 6, top + 2, cloth, line, 1.2f);
                HoodRing(vg, hy, rx, ry, cloth, line);
                if (rarity != Rarity.Common)
                    vg.Arc(0, hy + 5, rx * 0.9f, ry * 0.77f, MathF.PI + 0.2f, MathF.Tau - 0.2f, Trim(rarity, cloth), 1.6f);
                Sparkle(vg, rarity, 0, hy - 4, rx * 1.05f, ry * 0.8f, time);
                break;
            }

            case "circlet":
            {
                // Diadema fina con una gema en la frente.
                var gold = Vg.Col(246, 200, 70);
                var y = hy - (ry * 0.55f);
                vg.Arc(0, y + 10, rx * 0.86f, 12, MathF.PI + 0.25f, MathF.Tau - 0.25f, Vg.Darken(gold, 0.3f), 4.2f);
                vg.Arc(0, y + 10, rx * 0.86f, 12, MathF.PI + 0.25f, MathF.Tau - 0.25f, gold, 2.6f);
                var gem = rarity switch { Rarity.Epic => Vg.Col(200, 120, 255), Rarity.Rare => Vg.Col(80, 160, 250), _ => Vg.Col(120, 210, 150) };
                vg.Poly(new Vector2[] { new(0, y - 6), new(4.5f, y - 1), new(0, y + 4), new(-4.5f, y - 1) }, gem, line, 1.1f);
                vg.Circle(-1.2f, y - 2.5f, 1.1f, Vg.Col(255, 255, 255, 200));
                Sparkle(vg, rarity, 0, y - 1, 10, 7, time);
                break;
            }

            default:
            {
                // Gorrito de viaje con visera y pluma.
                var felt = rarity switch { Rarity.Epic => Vg.Col(120, 80, 170), Rarity.Rare => Vg.Col(70, 110, 170), _ => Vg.Col(160, 110, 70) };
                vg.Poly(Dome(hy, rx * 0.92f, ry, 0.5f, 1.04f), felt, line, 1.6f);
                var brim = hy - (ry * 0.45f);
                vg.Ellipse(0, brim, rx * 0.98f, 4, Vg.Darken(felt, 0.2f), line, 1.4f);
                vg.Line(-rx * 0.8f, brim - 3, rx * 0.8f, brim - 3, Trim(rarity, Vg.Col(230, 200, 120)), 2.2f);
                Feather(vg, new Vector2(rx * 0.5f, brim - 3), new Vector2(rx * 0.98f, top + 2), Trim(rarity, Vg.Col(220, 80, 70)), line);
                Sparkle(vg, rarity, 0, top + 2, rx * 0.8f, ry * 0.3f, time);
                break;
            }
        }
    }

    /// <summary>Pieza de cuerpo. La forma cubre el cuerpo entero (y, ry), pero los adornos van en la parte que se ve por
    /// debajo de la barbilla (<paramref name="chin"/>), porque la cabeza tapa la de arriba.</summary>
    public static void Body(Vg vg, string id, Rarity rarity, float y, float rx, float ry, uint line, float time, float chin = float.MinValue)
    {
        var (by, bry) = (y, ry);
        var shown = Math.Max(y - ry, chin);
        y = (shown + by + bry) / 2;
        ry = (by + bry - shown) / 2;
        if (BodyMore(vg, id, rarity, y, rx, ry, by, bry, line, time))
        {
            Sparkle(vg, rarity, 0, y, rx * 1.2f, ry * 0.9f, time + 1);
            return;
        }

        // Parte del cuerpo desde el cuello hacia abajo, en el color de la pieza.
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

        switch (id)
        {
            case "plate":
            {
                // Armadura de placas: peto con láminas, hombreras y remaches.
                var steel = rarity == Rarity.Epic ? Vg.Col(200, 185, 235) : Vg.Col(185, 194, 210);
                Cover(steel, 0.12f);
                for (var i = 0; i < 3; i++)
                    vg.Arc(0, y - (ry * 0.2f) + (i * 6), rx * 0.75f, 5, 0.2f, MathF.PI - 0.2f, Vg.Darken(steel, 0.25f), 1.4f);
                foreach (var side in new[] { -1, 1 })
                    vg.Ellipse(side * rx * 0.85f, y - (ry * 0.55f), 8, 6, Trim(rarity, steel), line, 1.4f);
                vg.Line(-rx * 0.85f, y + (ry * 0.45f), rx * 0.85f, y + (ry * 0.45f), Trim(rarity, Vg.Col(140, 100, 60)), 3);
                vg.Circle(0, y + (ry * 0.45f), 2.2f, Vg.Col(246, 200, 70), line, 1);
                break;
            }

            case "leather":
            {
                // Chaleco de cuero abierto, con cinturón y bolsillo.
                var hide = rarity switch { Rarity.Epic => Vg.Col(130, 90, 160), Rarity.Rare => Vg.Col(80, 105, 150), _ => Vg.Col(150, 100, 65) };
                Cover(hide, 0.18f);
                vg.Tri(-4, y - ry * 0.85f, 4, y - ry * 0.85f, 0, y + 2, Vg.Col(248, 243, 234), line, 1.2f);
                vg.Line(-rx * 0.9f, y + (ry * 0.35f), rx * 0.9f, y + (ry * 0.35f), Vg.Col(70, 45, 30), 3.2f);
                vg.Rect(-3, y + (ry * 0.35f) - 3, 3, y + (ry * 0.35f) + 3, Trim(rarity, Vg.Col(220, 190, 110)), line, 1);
                vg.Rect(rx * 0.25f, y - 2, rx * 0.6f, y + 5, Vg.Darken(hide, 0.2f), line, 1);
                break;
            }

            case "robe":
            {
                // Toga de mago larga hasta los pies, con estrellas.
                var cloth = rarity switch { Rarity.Epic => Vg.Col(120, 60, 170), Rarity.Rare => Vg.Col(50, 80, 160), _ => Vg.Col(90, 70, 140) };
                Cover(cloth, 0.1f);
                vg.Poly(new Vector2[] { new(-rx * 0.95f, y + 2), new(rx * 0.95f, y + 2), new(rx * 1.05f, -2), new(-rx * 1.05f, -2) }, cloth, line, 1.4f);
                vg.Line(-rx * 1.03f, -3, rx * 1.03f, -3, Trim(rarity, Vg.Col(246, 200, 70)), 2.4f);
                for (var i = 0; i < 3; i++)
                    vg.Star((-rx * 0.5f) + (i * rx * 0.5f), y + ((i % 2) * 8) - 2, 2.4f, Vg.Col(255, 240, 150), time * 0.5f);
                break;
            }

            default:
            {
                // Túnica sencilla de viaje con cinturón.
                var cloth = rarity switch { Rarity.Epic => Vg.Col(150, 100, 200), Rarity.Rare => Vg.Col(90, 140, 200), _ => Vg.Col(110, 150, 90) };
                Cover(cloth, 0.2f);
                vg.Line(-rx * 0.9f, y + (ry * 0.3f), rx * 0.9f, y + (ry * 0.3f), Vg.Col(110, 75, 50), 3);
                vg.Rect(-3, y + (ry * 0.3f) - 3, 3, y + (ry * 0.3f) + 3, Trim(rarity, Vg.Col(220, 190, 110)), line, 1);
                vg.Line(0, y - ry * 0.75f, 0, y + (ry * 0.1f), Vg.Darken(cloth, 0.25f), 1.4f);
                break;
            }
        }

        Sparkle(vg, rarity, 0, y, rx * 1.2f, ry * 0.9f, time + 1);
    }
}
