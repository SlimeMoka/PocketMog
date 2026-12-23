using System;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;
using static PocketMog.UI.Craft;

namespace PocketMog.UI;

/// <summary>Los muebles que se ganan en el pueblo: el regalo de cada vecino, sus fotos firmadas y las piezas del museo.</summary>
public static partial class ItemPainter
{
    private static bool Village(Vg v, string id, float t)
    {
        if (id.StartsWith("furn_photo_", StringComparison.Ordinal))
        {
            Photo(v, id["furn_photo_".Length..], t);
            return true;
        }

        if (id.StartsWith("furn_duo_", StringComparison.Ordinal))
        {
            DuoPhoto(v, id["furn_".Length..], t);
            return true;
        }

        switch (id)
        {
            case "furn_case_board":
                CaseBoard(v, t);
                return true;

            case "furn_town_pot":
            {
                // La olla de la abuela Puklina, sobre su fuego.
                Shadow(v, 0, 0, 36);
                for (var i = 0; i < 4; i++)
                    Leg(v.At(new Vector2(-15 + (i * 10), -2), i % 2 == 0 ? 1.35f : -1.35f), 0, -13, 13, 6, Walnut);
                for (var i = 0; i < 4; i++)
                    Flame(v, -14 + (i * 9.4f), -6, 6, 17 + ((i % 2) * 5), t, i * 1.7f);
                foreach (var x in new[] { -30f, 30f })
                    v.Line(x, 0, x * 0.86f, -78, Vg.Col(84, 76, 92), 4.4f);
                v.Line(-28, -76, 28, -76, Vg.Col(84, 76, 92), 5);
                v.Line(0, -76, 0, -60, Vg.Col(84, 76, 92), 2.4f);
                v.Arc(0, -48, 19, 15, MathF.PI, MathF.Tau, L, 4);
                v.Arc(0, -48, 19, 15, MathF.PI, MathF.Tau, Vg.Col(150, 146, 166), 2);
                var iron = Vg.Col(82, 94, 122);
                v.Ellipse(0, -31, 27, 19, iron, L, 2);
                v.Ellipse(-10, -33, 6, 9, Vg.Lighten(iron, 0.24f));
                v.Ellipse(0, -46, 24, 6, Vg.Lighten(iron, 0.16f), L, 1.7f);
                v.Ellipse(0, -46, 20, 4.2f, Vg.Col(244, 164, 74), L, 1.1f);
                foreach (var (x, c) in new[] { (-11f, Vg.Col(255, 116, 88)), (-2f, Vg.Col(150, 206, 104)), (8f, Vg.Col(255, 226, 130)), (14f, Vg.Col(255, 116, 88)) })
                    v.Ellipse(x, -46.4f + MathF.Sin((t * 2) + x), 2.8f, 1.7f, c, L, 0.8f);
                v.Heart(0, -29, 7 + 1.4f, L);
                v.Heart(0, -29, 7, Vg.Col(240, 110, 100));
                for (var i = 0; i < 3; i++)
                {
                    var k = ((t * 0.35f) + (i / 3f)) % 1;
                    v.Circle(-8 + (i * 8) + (MathF.Sin((k * 7) + i) * 3), -52 - (k * 30), 3 + (k * 5), Vg.Col(255, 255, 255, (int)(110 * (1 - k))));
                }

                return true;
            }

            case "furn_town_tent":
            {
                // La tienda de campaña de Mogtaro, con su farol y su bandera (torcida).
                Shadow(v, 0, 0, 48, 5);
                var cloth = Vg.Col(230, 156, 84);
                v.Poly(new Vector2[] { new(-44, 0), new(-3, -70), new(0, -70), new(12, 0) }, cloth, L, 1.9f);
                v.Poly(new Vector2[] { new(0, -70), new(44, 0), new(12, 0) }, Vg.Darken(cloth, 0.16f), L, 1.9f);
                v.Poly(new Vector2[] { new(-30, 0), new(-4, -52), new(6, 0) }, Vg.Col(66, 46, 58), L, 1.5f);
                v.Poly(new Vector2[] { new(-30, 0), new(-4, -52), new(-20, -20), new(-23, 0) }, Vg.Lighten(cloth, 0.3f), L, 1.3f);
                foreach (var (x, y) in new[] { (22f, -28f), (28f, -13f) })
                {
                    v.At(new Vector2(x, y), 0.3f).Rect(-5, -4, 5, 4, Vg.Col(150, 186, 150), L, 1.1f);
                    Stitch(v, new Vector2(x - 5, y - 6), new Vector2(x + 5, y - 3), Craft.White);
                }

                v.Line(-1, -70, -1, -88, Walnut, 2.4f);
                var wave = MathF.Sin(t * 3) * 2;
                v.Poly(new Vector2[] { new(0, -88), new(18, -84 + wave), new(0, -77) }, Vg.Col(206, 80, 74), L, 1.2f);
                Pillow(v, -12, -4, 20, 7, Vg.Col(120, 160, 210));
                v.Circle(31, -10, 11, Vg.Col(255, 220, 130, 46));
                Block(v, 26, -15, 36, -2, 2, Vg.Col(255, 226, 130), 1.3f);
                Block(v, 25, -18, 37, -14, 1.4f, Vg.Col(110, 90, 84), 1.2f);
                Block(v, 25, -3, 37, 0, 1.4f, Vg.Col(110, 90, 84), 1.2f);
                Flame(v, 31, -3.4f, 3, 8 + MathF.Sin(t * 9), t);
                return true;
            }

            case "furn_town_lectern":
            {
                // El atril de Kupalo: su teoría del pompón, con dibujos.
                Shadow(v, 0, 0, 24);
                Block(v, -17, -7, 17, 0, 2, Walnut);
                Block(v, -5, -46, 5, -6, 1.6f, Oak);
                v.Poly(new Vector2[] { new(-32, -46), new(32, -46), new(27, -74), new(-27, -74) }, Oak, L, 1.8f);
                Block(v, -34, -48, 34, -43, 1.6f, Walnut);
                v.Fan(new Vector2(-13, -60), Soft(new(-1, -49), new(-26, -50), new(-23, -72), new(-1, -69)), Linen, L, 1.3f);
                v.Fan(new Vector2(13, -60), Soft(new(1, -49), new(26, -50), new(23, -72), new(1, -69)), Linen, L, 1.3f);
                v.Circle(-13, -64, 4, Vg.Col(240, 110, 130), L, 1);
                v.Line(-13, -60, -13, -54, L, 1);
                v.Line(-20, -58, -20, -66, Vg.Col(96, 130, 206), 1.2f);
                v.Tri(-22, -65, -18, -65, -20, -69, Vg.Col(96, 130, 206));
                for (var i = 0; i < 5; i++)
                    v.Line(6, -66 + (i * 3.4f), 21 - ((i % 3) * 3), -66 + (i * 3.4f), Vg.Col(130, 120, 140), 1);
                v.Heart(20, -53, 2.6f, Vg.Col(240, 110, 130));
                var pen = v.At(new Vector2(24, -74 + (MathF.Sin(t * 2) * 1.5f)), 0.4f);
                MogPainter.Leaf(pen, new Vector2(4, -20), 5, Vg.Col(150, 190, 250), L);
                var hop = MathF.Abs(MathF.Sin(t * 1.6f)) * 5;
                v.Circle(-20, -84 - hop, 5.4f, Vg.Col(100, 144, 236), L, 1.3f);
                v.Circle(-21.6f, -86 - hop, 1.7f, Vg.Col(255, 255, 255, 190));
                return true;
            }

            case "furn_town_harp":
            {
                // El arpa de Momimo: las cuerdas vibran solas.
                Shadow(v, 0, 0, 30);
                Block(v, -24, -8, 26, 0, 3, Vg.Darken(Gold, 0.1f));
                v.Curve(20, -8, 30, -56, 14, -92, L, 9);
                v.Curve(20, -8, 30, -56, 14, -92, Gold, 6);
                v.Curve(-20, -8, -14, -50, 14, -92, L, 10);
                v.Curve(-20, -8, -14, -50, 14, -92, Vg.Lighten(Gold, 0.2f), 7);
                v.Curve(-24, -74, -4, -72, 14, -92, L, 9);
                v.Curve(-24, -74, -4, -72, 14, -92, Gold, 6);
                v.Line(-22, -74, -20, -8, L, 7.4f);
                v.Line(-22, -74, -20, -8, Gold, 5);
                for (var i = 0; i < 7; i++)
                {
                    var x = -15 + (i * 5);
                    var ring = MathF.Sin((t * 22) + (i * 2)) * MathF.Max(0, MathF.Sin((t * 1.4f) - (i * 0.4f))) * 1.3f;
                    var top = -71 - (i > 3 ? (i - 3) * 5 : 0);
                    v.Curve(x, top, x + ring, (top - 10) / 2, x, -9, i % 3 == 0 ? Vg.Col(244, 130, 160) : Vg.Col(255, 255, 255, 230), 1.1f);
                }

                v.Heart(14, -97, 6.4f + 1.4f, L);
                v.Heart(14, -97, 6.4f, Vg.Col(244, 120, 160));
                v.Circle(-22, -76, 5, Vg.Lighten(Gold, 0.3f), L, 1.3f);
                Notes(v, 0, -92, t, 13);
                return true;
            }

            case "furn_town_mailbox":
            {
                // El buzón de Pomkin, con la carta azul asomando.
                Shadow(v, 0, 0, 22);
                Leg(v, 0, -40, 0, 9, Oak);
                for (var i = 0; i < 4; i++)
                    MogPainter.Leaf(v.At(new Vector2(-9 + (i * 6), -1)), new Vector2((i * 5) - 8, -12), 5, Vg.Col(110, 176, 96), L);
                var tin = Vg.Col(84, 176, 172);
                Round(v, -28, -74, 28, -38, 15, tin, L, 1.9f);
                Round(v, -23, -71, 0, -63, 5, Vg.Lighten(tin, 0.3f));
                v.Ellipse(-1, -51, 21, 3.6f, Vg.Col(38, 58, 74), L, 1.3f);
                var peek = MathF.Sin(t * 1.6f) * 1.5f;
                var card = v.At(new Vector2(-3, -56 - peek), -0.12f);
                card.Rect(-13, -9, 13, 6, Vg.Col(126, 172, 246), L, 1.3f);
                card.Line(-13, -9, 0, -1, L, 1);
                card.Line(13, -9, 0, -1, L, 1);
                card.Heart(0, 0, 3.4f + 1.4f, L);
                card.Heart(0, 0, 3.4f, Vg.Col(240, 90, 110));
                Round(v, -21, -51, 19, -42, 2, tin);
                v.Line(-21, -50.6f, 19, -50.6f, L, 1.3f);
                v.Line(29, -44, 29, -70, L, 3.6f);
                v.Line(29, -44, 29, -70, Vg.Col(226, 80, 80), 2);
                v.Poly(new Vector2[] { new(29, -78), new(42, -73), new(29, -67) }, Vg.Col(236, 92, 84), L, 1.3f);
                var bird = v.At(new Vector2(-13, -78), MathF.Sin(t * 2.4f) * 0.08f);
                bird.Ellipse(0, -3, 7, 5.6f, Vg.Col(255, 214, 110), L, 1.3f);
                bird.Circle(5, -8, 4, Vg.Col(255, 214, 110), L, 1.3f);
                bird.Tri(8.4f, -9, 8.4f, -6.6f, 12, -7.6f, Vg.Col(240, 140, 70), L, 0.8f);
                bird.Circle(6, -9, 0.9f, L);
                return true;
            }

            case "furn_town_throne":
            {
                // El trono de Moppo: solo se lo presta a quien lo ha votado.
                Shadow(v, 0, 0, 38, 4.4f);
                var velvet = Vg.Col(152, 92, 190);
                foreach (var x in new[] { -28f, 28f })
                    Leg(v, x, -18, 0, 8, Gold);
                Round(v, -30, -92, 30, -20, 12, Gold, L, 1.9f);
                Round(v, -25, -87, 25, -30, 9, velvet, L, 1.4f);
                Tufted(v, -22, -84, 22, -38, 3, 3, velvet, Vg.Lighten(Gold, 0.2f));
                Pillow(v, 0, -31, 25, 11, Vg.Lighten(velvet, 0.12f), Gold);
                foreach (var s in new[] { -1f, 1f })
                {
                    Block(v, s > 0 ? 24 : -36, -46, s > 0 ? 36 : -24, -16, 4, Gold);
                    v.Circle(s * 30, -48, 7, Vg.Lighten(Gold, 0.2f), L, 1.5f);
                    v.Circle(s * 30, -48, 3, velvet, L, 1);
                }

                Block(v, -34, -23, 34, -15, 2.4f, Vg.Darken(Gold, 0.08f));
                var crown = v.At(new Vector2(0, -92));
                crown.Poly(new Vector2[] { new(-17, 2), new(-20, -14), new(-9, -5), new(0, -19), new(9, -5), new(20, -14), new(17, 2) }, Vg.Lighten(Gold, 0.15f), L, 1.7f);
                foreach (var (x, y, c) in new[] { (-20f, -15f, Vg.Col(240, 100, 120)), (0f, -20f, Vg.Col(120, 190, 250)), (20f, -15f, Vg.Col(130, 214, 130)) })
                    crown.Circle(x, y, 3.2f, c, L, 1.1f);
                var tw = MathF.Max(0, MathF.Sin(t * 2.2f));
                v.Star(12, -104, 5 * tw, Craft.White, t);
                return true;
            }

            case "furn_farm_tractor":
            {
                // Maqueta del tractor sobre una peana con su placa.
                Shadow(v, 0, 0, 40);
                Block(v, -38, -14, 38, 0, 3, Walnut, 1.8f);
                Block(v, -34, -20, 34, -13, 3, Vg.Lighten(Walnut, 0.2f), 1.6f);
                Block(v, -10, -11, 10, -4, 1.4f, Gold, 1.1f);
                v.Ellipse(0, -20, 31, 4, Vg.Col(130, 184, 100), L, 1.2f);
                for (var i = 0; i < 6; i++)
                    v.Line(-26 + (i * 10), -20, -27 + (i * 10), -25, Vg.Col(96, 156, 80), 1.3f);
                RanchPainter.Tractor(v.At(new Vector2(-2, -21), 0, 0.56f), new TractorLook("old", 3, 3, 0, 0, 0, 3), FarmTool.None, t * 0.7f, t, false);
                return true;
            }

            case "furn_farm_rug":
            {
                // Alfombra de lana de karakul, con forma de nube.
                var wool = Vg.Col(250, 244, 230);
                for (var pass = 0; pass < 2; pass++)
                {
                    var grow = pass == 0 ? 2f : 0;
                    var col = pass == 0 ? L : Vg.Darken(wool, 0.08f);
                    for (var i = 0; i < 18; i++)
                    {
                        var a = i * MathF.Tau / 18;
                        v.Ellipse(MathF.Cos(a) * 56, MathF.Sin(a) * 9.6f, 11 + grow, 4.6f + (grow * 0.7f), col);
                    }

                    v.Ellipse(0, 0, 58 + grow, 11 + grow, col);
                }

                v.Ellipse(0, -0.6f, 57, 10.6f, wool);
                for (var i = 0; i < 24; i++)
                {
                    var a = i * 2.4f;
                    var d = MathF.Sqrt((i + 0.5f) / 24);
                    v.Arc(MathF.Cos(a) * 52 * d, MathF.Sin(a) * 9 * d, 4, 1.7f, 0.4f, 4.6f, Vg.Col(214, 200, 178), 1.1f);
                }

                var heart = v.At(Vector2.Zero);
                heart.Stretch = new Vector2(1.5f, 0.5f);
                heart.Heart(0, 0, 9, Vg.Col(244, 170, 186));
                return true;
            }

            case "furn_farm_churn":
            {
                // Lechera antigua, abollada y llena de flores del prado.
                Shadow(v, 0, 0, 24);
                foreach (var (x, y, c) in new[] { (-15f, -92f, Vg.Col(255, 206, 90)), (15f, -90f, Vg.Col(250, 140, 170)), (-6f, -102f, Vg.Col(170, 140, 240)), (7f, -105f, Vg.Col(255, 206, 90)), (0f, -89f, Craft.White) })
                {
                    var sway = MathF.Sin((t * 1.3f) + x) * 1.4f;
                    v.Curve(x * 0.2f, -58, x * 0.4f, -76, x + sway, y, L, 3.2f);
                    v.Curve(x * 0.2f, -58, x * 0.4f, -76, x + sway, y, Vg.Col(110, 176, 96), 1.7f);
                    for (var i = 0; i < 6; i++)
                        v.Circle(x + sway + (MathF.Cos(i * MathF.Tau / 6) * 5.4f), y + (MathF.Sin(i * MathF.Tau / 6) * 5.4f), 3.9f, c, L, 1);
                    v.Circle(x + sway, y, 3.4f, Vg.Col(226, 150, 60), L, 1);
                }

                var tin = Vg.Col(188, 200, 214);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(s * 11, -58, s * 26, -56, s * 21, -40, L, 5);
                    v.Curve(s * 11, -58, s * 26, -56, s * 21, -40, Vg.Darken(tin, 0.12f), 2.6f);
                }

                v.Poly(new Vector2[] { new(-22, 0), new(-23, -38), new(-12, -52), new(-12, -60), new(12, -60), new(12, -52), new(23, -38), new(22, 0) }, tin, L, 1.9f);
                v.Poly(new Vector2[] { new(9, -2), new(10, -38), new(5, -50), new(11, -50), new(21, -38), new(20, -2) }, Vg.Darken(tin, 0.14f));
                v.Line(-16, -8, -16, -34, Vg.Col(255, 255, 255, 170), 3);
                v.Ellipse(0, -60, 14, 3.6f, Vg.Lighten(tin, 0.3f), L, 1.5f);
                foreach (var y in new[] { -10f, -38f })
                    v.Line(-22, y, 22, y, Vg.Darken(tin, 0.28f), 1.8f);
                Block(v, -13, -31, 13, -17, 2, Linen, 1.2f);
                v.Heart(0, -24, 4.6f, Vg.Col(240, 110, 130));
                return true;
            }

            case "furn_farm_vane":
            {
                // Veleta con la silueta de un dodo, en su repisa: gira con el viento.
                Block(v, -24, 20, 24, 27, 2, Oak, 1.6f);
                foreach (var x in new[] { -15f, 15f })
                    v.Poly(new Vector2[] { new(x - 4, 27), new(x + 4, 27), new(x, 36) }, Walnut, L, 1.3f);
                var iron = Vg.Col(92, 84, 104);
                v.Ellipse(0, 18, 9, 4, iron, L, 1.4f);
                v.Line(0, 18, 0, -24, L, 5);
                v.Line(0, 18, 0, -24, iron, 2.8f);
                v.Line(-22, 4, 22, 4, L, 4.4f);
                v.Line(-22, 4, 22, 4, iron, 2.2f);
                foreach (var (x, c) in new[] { (-23f, Vg.Col(240, 110, 110)), (23f, Vg.Col(110, 170, 240)) })
                    v.Circle(x, 4, 4, c, L, 1.2f);
                var spin = MathF.Cos((MathF.Sin(t * 0.5f) * 1.3f) + (MathF.Sin(t * 2.1f) * 0.12f));
                spin = MathF.Abs(spin) < 0.12f ? 0.12f : spin;
                var top = v.At(new Vector2(0, -20));
                top.Stretch = new Vector2(spin, 1);
                top.Line(-26, 0, 22, 0, L, 5);
                top.Line(-26, 0, 22, 0, Gold, 2.8f);
                top.Tri(20, -7, 20, 7, 33, 0, Gold, L, 1.4f);
                top.Poly(new Vector2[] { new(-32, -7), new(-22, -5), new(-22, 5), new(-32, 7), new(-28, 0) }, Gold, L, 1.4f);
                RanchPainter.Beast(top.At(new Vector2(0, -1), 0, 0.56f), "dodo", new BeastPose(0, false, false, false, false, 0), t, 3);
                return true;
            }

            case "furn_club_castle":
            {
                // El castillo de arena de la playa, en su cajón con arena, conchas y el cubo.
                Shadow(v, 0, 0, 48);
                foreach (var x in new[] { -38f, 38f })
                    Craft.Wood(v, x - 5, -6, x + 5, 1, Walnut, 1.6f, true, 1.5f);
                var sand = Vg.Col(240, 206, 142);
                v.Fan(new Vector2(0, -20), Craft.Soft(new(-46, -14), new(-40, -23), new(-18, -27), new(8, -28), new(34, -25), new(46, -14)), sand, L, 1.7f);
                for (var i = 0; i < 16; i++)
                    v.Circle(-38 + (ScenePainter.Rnd(i, 81) * 76), -22 + (ScenePainter.Rnd(i, 82) * 5), 1, Vg.Darken(sand, 0.16f));
                ScenePainter.CastleBody(v.At(new Vector2(0, -22), 0, 0.68f), TownSim.CastleTop, 1, t);
                Craft.Wood(v, -50, -18, 50, -4, Oak, 2.4f, false, 1.9f);
                foreach (var x in new[] { -44f, 44f })
                    v.Circle(x, -11, 1.8f, Gold, L, 0.9f);
                for (var i = -1; i <= 1; i++)
                    v.Heart(i * 20, -11, 3.6f, i == 0 ? Vg.Col(240, 110, 130) : Vg.Col(255, 226, 170));
                return true;
            }

            case "furn_club_globe":
            {
                // El globo celeste: gira despacio en su aro dorado, con las constelaciones encendidas.
                Shadow(v, 0, 0, 26);
                foreach (var s in new[] { -1, 1 })
                {
                    v.Curve(0, -34, s * 8, -14, s * 21, -1, L, 7);
                    v.Curve(0, -34, s * 8, -14, s * 21, -1, Walnut, 4.4f);
                    v.Ellipse(s * 21, -1.4f, 4.4f, 2.6f, Gold, L, 1.2f);
                }

                v.Line(0, -46, 0, -2, L, 8);
                v.Line(0, -46, 0, -2, Vg.Lighten(Walnut, 0.1f), 5);
                v.Ellipse(0, -1.6f, 4.8f, 2.8f, Gold, L, 1.2f);
                Craft.Knob(v, 0, -30, 4, Gold);
                const float cy = -76, r = 27;
                v.Soft(0, cy, 46, 46, Vg.Col(160, 176, 255), 0.4f + (MathF.Sin(t * 1.4f) * 0.08f), 0.3f);
                v.Arc(0, cy, r + 5, r + 5, -0.5f, MathF.PI + 0.5f, L, 6);
                v.Arc(0, cy, r + 5, r + 5, -0.5f, MathF.PI + 0.5f, Gold, 3.6f);
                v.Circle(0, cy, r, Vg.Col(50, 60, 128), L, 2);
                v.Ellipse(-6, cy - 7, 18, 16, Vg.Col(92, 104, 190, 130));
                v.Ellipse(7, cy + 9, 15, 11, Vg.Col(120, 80, 170, 90));

                // Las estrellas de tres constelaciones pasan por delante según gira.
                for (var k = 0; k < 3; k++)
                {
                    Vector2? last = null;
                    for (var i = 0; i < 5; i++)
                    {
                        var (sin, cos) = MathF.SinCos((k * 2.1f) + (i * 0.26f) + (t * 0.35f));
                        var y = ((ScenePainter.Rnd((k * 7) + i, 91) - 0.5f) * 30) + ((k - 1) * 4);
                        if (cos < 0.12f)
                        {
                            last = null;
                            continue;
                        }

                        var p = new Vector2(sin * MathF.Sqrt(MathF.Max(0, ((r - 3) * (r - 3)) - (y * y))), cy + y);
                        if (last is { } q)
                            v.Line(q.X, q.Y, p.X, p.Y, Vg.Col(255, 236, 170, 150), 1);
                        v.Star(p.X, p.Y, 2 + (cos * 1.6f), Vg.Col(255, 240, 170), k + i);
                        last = p;
                    }
                }

                v.Ellipse(0, cy, r, 7, 0, Vg.Col(255, 224, 140, 210), 1.6f);
                v.Curve(-19, cy - 13, -11, cy - 23, 2, cy - 23.4f, Vg.Col(255, 255, 255, 190), 2.6f);
                Craft.Knob(v, 0, cy - r - 6, 3.6f, Gold);
                var moon = t * 0.6f;
                v.Circle(MathF.Cos(moon) * 38, cy + (MathF.Sin(moon) * 9), 3.6f, Vg.Col(255, 246, 214), L, 1.2f);
                return true;
            }

            case "furn_town_anvil":
            {
                // El yunque pequeño de Mogferro y el martillo de su abuela.
                Shadow(v, 0, 0, 32);
                v.Poly(new Vector2[] { new(-22, 0), new(-19, -24), new(19, -24), new(22, 0) }, Walnut, L, 1.8f);
                v.Ellipse(0, -24, 19, 4.6f, Vg.Lighten(Walnut, 0.26f), L, 1.4f);
                v.Ellipse(0, -24, 12, 2.7f, 0, Vg.Darken(Walnut, 0.1f), 1);
                Block(v, -21, -12, 21, -8, 1, Vg.Col(120, 120, 140), 1.2f);
                ScenePainter.Anvil(v, 0, -25, 1.35f);
                var lift = MathF.Pow(MathF.Max(0, MathF.Sin(t * 2.2f)), 2);
                var ham = v.At(new Vector2(27, -58 - (lift * 6)), 0.5f + (lift * 0.4f));
                ScenePainter.Hammer(ham, 1.3f);
                if (lift < 0.06f)
                {
                    for (var i = 0; i < 5; i++)
                        v.Star(4 + (MathF.Cos(i * 1.3f) * 12), -64 - MathF.Abs(MathF.Sin(i * 1.3f) * 9), 2.6f, Vg.Col(255, 206, 100), i);
                }

                return true;
            }

            case "furn_town_paw":
            {
                // La vitrina del centro: la patita del primer coleccionista y su piedra.
                Shadow(v, 0, 0, 28);
                Block(v, -24, -34, 24, 0, 3, Vg.Col(86, 128, 128));
                Block(v, -28, -39, 28, -32, 2, Gold);
                Block(v, -27, -5, 27, 0, 2, Gold);
                Round(v, -13, -25, 13, -13, 2, Linen, L, 1.2f);
                Pillow(v, 0, -43, 20, 8, Vg.Col(180, 70, 90), Gold);
                var bone = Vg.Col(240, 228, 202);
                v.Ellipse(0, -57, 9, 8, bone, L, 1.4f);
                for (var i = 0; i < 4; i++)
                    v.Ellipse(-7.4f + (i * 4.9f), -64 + (MathF.Abs(i - 1.5f) * 1.3f), 2.9f, 4.4f, bone, L, 1.2f);
                v.Ellipse(0, -55, 4.4f, 3.7f, Vg.Col(136, 160, 186), L, 1.1f);
                v.Star(1.6f, -57, 2.6f + MathF.Sin(t * 2.6f), Craft.White, t);
                Dome(v, 24, -39, 46);
                return true;
            }

            case "furn_museum_tank":
            {
                // Acuario redondo con medusas.
                Shadow(v, 0, 0, 34, 4.6f);
                Block(v, -27, -16, 27, 0, 4, Walnut);
                Block(v, -31, -20, 31, -13, 2.4f, Gold);
                v.Circle(0, -54, 38, Vg.Col(60, 126, 196), L, 2);
                v.Ellipse(0, -46, 34, 28, Vg.Col(72, 156, 220, 150));
                v.Fan(new Vector2(0, -26), Soft(new(-26, -28), new(-10, -33), new(10, -31), new(26, -28), new(12, -18), new(-12, -18)), Vg.Col(244, 220, 160));
                for (var i = 0; i < 3; i++)
                {
                    var sway = MathF.Sin((t * 1.4f) + i) * 3;
                    v.Curve(-18 + (i * 17), -26, -20 + (i * 17) + sway, -38, -17 + (i * 17) + (sway * 1.5f), -46, i == 1 ? Vg.Col(244, 122, 130) : Vg.Col(110, 200, 130), 3.4f);
                }

                for (var i = 0; i < 3; i++)
                {
                    var beat = MathF.Sin((t * 2.4f) + (i * 2));
                    var j = v.At(new Vector2(-17 + (i * 17), -62 + (i == 1 ? -10 : 4) + (MathF.Sin((t * 0.9f) + (i * 2)) * 5)), MathF.Sin(t + i) * 0.15f, i == 1 ? 1.1f : 0.85f);
                    var c = new[] { Vg.Col(255, 176, 216), Vg.Col(206, 180, 255), Vg.Col(176, 240, 236) }[i];
                    for (var k = 0; k < 4; k++)
                        j.Curve(-6 + (k * 4), 0, -7 + (k * 4) + (beat * 2), 8, -6 + (k * 4) - beat, 15, Vg.WithAlpha(c, 0.85f), 1.6f);
                    j.Fan(new Vector2(0, -4), Soft(new(-9 - beat, 1), new(-8, -8), new(0, -12 + beat), new(8, -8), new(9 + beat, 1), new(0, 3)), c, L, 1.1f);
                    j.Circle(-3, -4, 0.9f, L);
                    j.Circle(3, -4, 0.9f, L);
                }

                for (var i = 0; i < 4; i++)
                {
                    var k = ((t * 0.3f) + (i * 0.27f)) % 1;
                    v.Circle(20 - (i * 4), -32 - (k * 48), 1.7f, 0, Vg.Col(230, 250, 255, 200), 0.9f);
                }

                v.Arc(0, -54, 31, 31, 3.5f, 4.4f, Vg.Col(255, 255, 255, 170), 3.4f);
                v.Ellipse(0, -90, 15, 3.4f, Vg.Col(150, 214, 240), L, 1.4f);
                return true;
            }

            case "furn_museum_dragon":
            {
                // Dragoncito prehistórico (esqueleto, y muy contento).
                Shadow(v, 0, 0, 44);
                Block(v, -44, -10, 44, 0, 3, Walnut);
                Round(v, -14, -8, 14, -2, 1.4f, Gold, L, 1);
                v.Line(0, -10, 0, -36, L, 3.4f);
                v.Line(0, -10, 0, -36, Vg.Darken(Gold, 0.1f), 1.8f);
                ScenePainter.BabyDragon(v.At(new Vector2(-4, -40), 0, 0.92f));
                return true;
            }

            case "furn_museum_urn":
            {
                // Ánfora antigua: la historia del primer pompón, en tres viñetas.
                Shadow(v, 0, 0, 24);
                Block(v, -18, -8, 18, 0, 2, Vg.Col(206, 200, 214));
                var clay = Vg.Col(214, 124, 78);
                var dark = Vg.Col(74, 44, 56);
                foreach (var s in new[] { -1f, 1f })
                {
                    v.Curve(s * 10, -78, s * 32, -74, s * 21, -52, L, 6);
                    v.Curve(s * 10, -78, s * 32, -74, s * 21, -52, clay, 3.4f);
                }

                v.Fan(new Vector2(0, -44), Soft(new(-9, -9), new(-24, -36), new(-24, -54), new(-10, -72), new(-10, -84), new(10, -84), new(10, -72), new(24, -54), new(24, -36), new(9, -9)), clay, L, 2);
                v.Ellipse(-13, -48, 4, 13, Vg.Lighten(clay, 0.25f));
                v.Ellipse(0, -85, 13, 3.6f, Vg.Lighten(clay, 0.15f), L, 1.6f);
                foreach (var y in new[] { -62f, -34f })
                    v.Curve(-24, y, 0, y + 5, 24, y, dark, 2.4f);
                for (var i = 0; i < 7; i++)
                    v.Tri(-21 + (i * 6.2f), -29, -17 + (i * 6.2f), -29, -19 + (i * 6.2f), -24, dark);
                foreach (var x in new[] { -12f, 1f, 14f })
                {
                    v.Ellipse(x, -42, 4, 5, dark);
                    v.Circle(x, -49, 3.6f, dark);
                    v.Line(x, -52, x + 2, -56, dark, 1);
                    v.Circle(x + 2, -57 - (x > 0 ? 1 : 0), 1.9f, Vg.Col(244, 206, 120));
                }

                v.Line(8, -80, 12, -72, dark, 1);
                v.Line(12, -72, 9, -66, dark, 1);
                return true;
            }

            case "furn_museum_statue":
            {
                // Estatua de oro del museo.
                Shadow(v, 0, 0, 34, 4.4f);
                Block(v, -30, -9, 30, 0, 2, Vg.Col(226, 222, 236));
                Block(v, -24, -28, 24, -9, 2, Vg.Col(240, 238, 246));
                Round(v, -14, -23, 14, -14, 1.6f, Gold, L, 1.2f);
                ScenePainter.GoldMog(v.At(new Vector2(0, -28), 0, 0.82f), t);
                foreach (var s in new[] { -1f, 1f })
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var a = v.At(new Vector2(s * (30 - (i * 1.4f)), -34 - (i * 11)), s * (0.25f + (i * 0.06f)));
                        MogPainter.Leaf(a, new Vector2(s * 9, -9), 5, Vg.Col(150, 196, 110), L);
                    }
                }

                return true;
            }
        }

        return false;
    }

    /// <summary>Campana de cristal con su pomo.</summary>
    private static void Dome(Vg v, float r, float y, float h)
    {
        var glass = Soft(new(-r, y), new(-r, y - (h * 0.6f)), new(-r * 0.6f, y - (h * 0.95f)), new(0, y - h), new(r * 0.6f, y - (h * 0.95f)), new(r, y - (h * 0.6f)), new(r, y));
        v.Fan(new Vector2(0, y - (h * 0.5f)), glass, Vg.Col(200, 236, 255, 50), Vg.Col(120, 160, 190), 1.5f);
        v.Curve(-r * 0.7f, y - 6, -r * 0.8f, y - (h * 0.6f), -r * 0.4f, y - (h * 0.84f), Vg.Col(255, 255, 255, 180), 2.4f);
        v.Circle(0, y - h - 2.4f, 3, Gold, L, 1.2f);
    }

    /// <summary>Foto enmarcada de un vecino, con su firma: la da quien ya no te puede querer más.</summary>
    private static void Photo(Vg v, string neighbor, float t)
    {
        if (OrderCatalog.Neighbors.FirstOrDefault(n => n.Id == neighbor) is not { } nb)
            return;
        var (wall, floor) = (NeighborPainter.Colors(nb.Id).Wall, NeighborPainter.Colors(nb.Id).Floor);
        var col = TownView.ColorOf(nb.Id);
        Frame(v, -27, -66, 27, 0, 5.4f, Vg.Lighten(Walnut, 0.1f), wall);
        v.Rect(-21.6f, -28, 21.6f, -14, floor);
        var a = v.P(-21.6f, -60.6f);
        var b = v.P(21.6f, -14);
        v.Dl.PushClipRect(Vector2.Min(a, b), Vector2.Max(a, b), true);
        var pose = MogPose.Neutral;
        pose.Eyes = Eyes.Happy;
        pose.Mouth = Mouth.Open;
        NeighborPainter.Hold(ref pose, nb.Id, t);
        var look = new MogLook(Stage.Adult, nb.Form, nb.Fur, nb.Pom, nb.Wings, nb.Hat, nb.Accessory) { Body = BodyType.Round, Outfit = nb.Outfit };
        var m = v.At(new Vector2(0, -12), 0, 0.43f);
        MogPainter.Draw(m, look, pose, t);
        NeighborPainter.Front(m, look, pose, nb.Id, t);
        v.Dl.PopClipRect();
        v.Rect(-21.6f, -14, 21.6f, -5.4f, Linen, L, 1);
        v.Curve(-15, -9, -10, -13, -6, -8, col, 1.2f);
        v.Curve(-6, -8, -1, -12, 4, -8.6f, col, 1.2f);
        v.Heart(12, -9.4f, 3.2f, Vg.Col(240, 100, 130));
        foreach (var x in new[] { -23f, 23f })
            Knob(v, x, -62, 2, Gold);
    }
}
