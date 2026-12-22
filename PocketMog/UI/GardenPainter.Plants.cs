using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Las plantas del huerto. Cada cultivo tiene su forma y crece por fases: semilla, brote, planta joven,
/// planta en flor y planta con la cosecha. Se mustian sin agua, se manchan si enferman y se secan si mueren.
/// </summary>
public static partial class GardenPainter
{
    /// <summary>Lo que necesita saber cada dibujo: colores, fase (2 joven, 3 en flor, 4 madura), balanceo y lo mustia que está.</summary>
    private readonly record struct Grow(string Id, uint Leaf, uint Fruit, int Stage, float Sway, float Droop, float T)
    {
        public uint Light => Vg.Lighten(Leaf, 0.16f);
        public uint Dark => Vg.Darken(Leaf, 0.2f);
        public bool Bloom => Stage == 3;
        public bool Ripe => Stage == 4;
    }

    /// <summary>Altura aproximada de la planta (para colocar encima su aviso).</summary>
    public static float HeightOf(CropDef crop, int stage)
    {
        if (stage <= 1)
            return 10;
        var h = crop.Id switch
        {
            "sun_corn" => 50f,
            "cloud_melon" => 48f,
            "crystal_bloom" => 36f,
            "cieldalaes_pineapple" => 38f,
            "allagan_melon" or "summer_zucchini" => 24f,
            "honey_strawberry" => 18f,
            "noscean_lettuce" => 16f,
            "sylkis_bud" => 30f,
            "harvest_pumpkin" or "gold_pumpkin" => 24f,
            _ => crop.Shape switch
            {
                CropShape.Tree => 53f,
                CropShape.Vine => 46f,
                CropShape.Bush => 34f,
                CropShape.Leafy => 23f,
                CropShape.Mandrake => 27f,
                _ => 28f,
            },
        };
        return h * SizeAt(stage);
    }

    private static float SizeAt(int stage) => stage == 2 ? 0.66f : stage == 3 ? 0.9f : 1;

    /// <summary>La planta, con el origen en el centro de su parcela.</summary>
    public static void Plant(Vg v, CropDef crop, PlotData p, int stage, float t)
    {
        var (fruit, leaf) = ColorsOf(crop.Id);
        leaf = Fresh(leaf);
        if (p.Dead)
        {
            Dead(v, crop, stage);
            return;
        }

        var wilt = Math.Clamp(((75 - p.Health) / 75f) + (p.Water <= 0 ? 0.25f : 0), 0, 0.85f);
        leaf = Vg.Mix(leaf, Vg.Col(196, 174, 88), wilt);
        if (p.Sick)
            leaf = Vg.Mix(leaf, Vg.Col(160, 146, 92), 0.4f);
        var sway = MathF.Sin((t * 1.6f) + (v.Origin.X * 0.05f)) * (1.2f - wilt);
        var g = new Grow(crop.Id, leaf, fruit, stage, sway, wilt * 0.5f, t);
        if (stage == 0)
        {
            Seeded(v, crop, g);
            return;
        }

        var w = v.At(Vector2.Zero, (sway * 0.012f) + (wilt * 0.16f));
        w.Stretch *= new Vector2(1, 1 - (wilt * 0.2f));
        if (stage == 1)
        {
            Sprout(w, crop, g);
            return;
        }

        w.Scale *= SizeAt(stage);
        Shape(w, g);
        var high = HeightOf(crop, 4);
        if (p.Sick)
            Spots(w, high, t);
        if (g.Ripe && !p.Sick)
        {
            Glint(v, 13, -high * 0.9f, 1.4f + (Twinkle(t, v.Origin.X) * 2.4f), Vg.Col(255, 248, 190));
            Glint(v, -12, -high * 0.5f, 1 + (Twinkle(t, v.Origin.X + 2) * 2), Vg.Col(255, 248, 190));
        }
    }

    /// <summary>Verde más vivo (los azulados se quedan como están).</summary>
    private static uint Fresh(uint leaf) => ((leaf >> 16) & 255) < ((leaf >> 8) & 255) - 28 ? Vg.Mix(leaf, Vg.Col(142, 226, 88), 0.34f) : Vg.Lighten(leaf, 0.12f);

    private static void Shape(Vg v, Grow g)
    {
        switch (g.Id)
        {
            case "coerthas_carrot" or "krakka_root" or "frost_turnip" or "sakura_radish" or "winter_beet":
                RootPlant(v, g);
                break;
            case "popoto":
                PopotoPlant(v, g);
                break;
            case "noscean_lettuce":
                LettucePlant(v, g);
                break;
            case "midland_cabbage" or "snow_cabbage":
                CabbagePlant(v, g);
                break;
            case "sylkis_bud":
                SylkisPlant(v, g);
                break;
            case "crystal_bloom":
                CrystalPlant(v, g);
                break;
            case "ruby_tomato" or "wizard_eggplant" or "dragon_pepper":
                StakePlant(v, g);
                break;
            case "kukuru_bean":
                BeanPlant(v, g);
                break;
            case "royal_grape":
                GrapePlant(v, g);
                break;
            case "spring_peas":
                PeaPlant(v, g);
                break;
            case "summer_zucchini":
                ZucchiniPlant(v, g);
                break;
            case "allagan_melon" or "harvest_pumpkin" or "gold_pumpkin":
                CreepingPlant(v, g);
                break;
            case "cloud_melon":
                CloudPlant(v, g);
                break;
            case "honey_strawberry":
                StrawberryPlant(v, g);
                break;
            case "sun_corn":
                CornPlant(v, g);
                break;
            case "mandrake":
                MandrakePlant(v, g);
                break;
            case "chestnut_shroom" or "star_shroom":
                ShroomPlant(v, g);
                break;
            case "thavnairian_onion" or "garlean_garlic":
                BulbPlant(v, g);
                break;
            case "cieldalaes_pineapple":
                PineapplePlant(v, g);
                break;
            case "sun_lemon" or "mirror_apple" or "la_noscean_orange" or "starlight_cherry":
                TreePlant(v, g);
                break;
            default:
                BushPlant(v, g);
                break;
        }
    }

    // ---------------- Piezas ----------------

    /// <summary>Montoncito de tierra al pie de la planta.</summary>
    private static void Mound(Vg v, float x, float y, float w)
    {
        var dirt = Vg.Col(134, 92, 66);
        v.Ellipse(x, y, w, w * 0.28f, Vg.Darken(dirt, 0.24f), Vg.Col(78, 50, 42), 1);
        v.Ellipse(x - (w * 0.06f), y - (w * 0.05f), w * 0.84f, w * 0.18f, dirt);
        for (var i = 0; i < 5; i++)
            v.Circle(x + ((Rnd(i, 501) - 0.5f) * w * 1.4f), y + ((Rnd(i, 502) - 0.5f) * w * 0.24f), 0.7f, i % 2 == 0 ? Vg.Lighten(dirt, 0.28f) : Vg.Darken(dirt, 0.34f));
    }

    private static void Vine(Vg v, float x0, float y0, float cx, float cy, float x1, float y1, uint col, float w = 1.6f)
    {
        v.Curve(x0, y0, cx, cy, x1, y1, L, w + 1.2f);
        v.Curve(x0, y0, cx, cy, x1, y1, col, w);
    }

    /// <summary>Hoja con nervio que cuelga más cuanto más mustia está.</summary>
    private static void Blade(Vg v, float x, float y, float len, float angle, float fat, uint col, float droop)
    {
        var down = MathF.Cos(angle) >= 0 ? droop : -droop;
        var (s, c) = MathF.SinCos(angle + (down * 1.2f));
        MogPainter.Feather(v, new Vector2(x, y), new Vector2(x + (c * len), y + (s * len)), fat, col, L, 0.9f, Vg.Darken(col, 0.22f));
    }

    /// <summary>Hoja larga que se arquea (maíz, ajo, piña).</summary>
    private static void Arch(Vg v, float x, float y, float dx, float up, float fall, float w, uint col)
    {
        // Cinta que se afina hacia la punta, por tramos (así no se deforma al doblarse).
        const int n = 8;
        var a = new Vector2(x, y);
        var tip = new Vector2(x + dx, y - up + fall);
        var c = new Vector2(x + (dx * 0.36f), y - (up * 1.3f));
        Span<Vector2> mid = stackalloc Vector2[n + 1];
        Span<Vector2> side = stackalloc Vector2[n + 1];
        for (var i = 0; i <= n; i++)
        {
            var k = i / (float)n;
            mid[i] = MogPainter.Quad(a, c, tip, k);
            var d = ((1 - k) * (c - a)) + (k * (tip - c));
            var len = MathF.Max(0.01f, d.Length());
            side[i] = new Vector2(-d.Y, d.X) / len * w * (0.75f + (1.1f * k)) * MathF.Sqrt(1 - (k * k));
        }

        Span<Vector2> rim = stackalloc Vector2[(n * 2) + 1];
        for (var i = 0; i <= n; i++)
        {
            rim[i] = mid[i] + side[i];
            if (i < n)
                rim[(n * 2) - i] = mid[i] - side[i];
        }

        v.Outline(rim, L, 2.1f, true);
        for (var i = 0; i < n; i++)
            v.Poly([mid[i] + side[i], mid[i + 1] + side[i + 1], mid[i + 1] - side[i + 1], mid[i] - side[i]], col);
        v.Outline(mid[..n], Vg.Darken(col, 0.2f), 0.7f, false);
    }

    /// <summary>Un fruto de su cosecha, colgado de la planta.</summary>
    private static void Hang(Vg v, Grow g, float x, float y, float k, float turn = 0)
        => Produce(v.At(new Vector2(x + (g.Sway * 0.3f), y), turn + (MathF.Sin((g.T * 1.7f) + x) * 0.07f), k), g.Id, g.T);

    private static void Stake(Vg v, float x, float h, float lean = 0)
    {
        Beam(v, x, 2, x + lean, -h, 2, Vg.Col(206, 156, 104));
        v.Line(x + lean - 1.4f, -h + 0.4f, x + lean + 1.4f, -h, Vg.Col(240, 204, 156), 1);
    }

    private static void Spots(Vg v, float high, float t)
    {
        for (var i = 0; i < 6; i++)
        {
            var (x, y) = ((Rnd(i, 511) - 0.5f) * 20, -high * (0.18f + (Rnd(i, 512) * 0.6f)));
            var r = 1.4f + (Rnd(i, 513) * 1.2f);
            v.Ellipse(x, y, r * 1.2f, r * 0.8f, Vg.Col(120, 84, 96, 170));
            v.Ellipse(x + 0.2f, y + 0.1f, r * 0.7f, r * 0.46f, Vg.Col(92, 58, 78, 190));
        }

        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.35f) + (i / 3f)) % 1;
            v.Circle(-9 + (i * 9) + (MathF.Sin((t * 2) + i) * 2), -high * (0.7f + (k * 0.5f)), 1.6f * (1 - k), Vg.Col(178, 210, 108, (int)(220 * (1 - k))), Vg.Col(110, 130, 70, (int)(200 * (1 - k))), 0.6f);
        }
    }

    // ---------------- Semilla y brote ----------------

    private static void Seeded(Vg v, CropDef crop, Grow g)
    {
        Mound(v, 0, 0, 10);
        var seed = Vg.Mix(g.Fruit, Vg.Col(236, 212, 160), 0.6f);
        foreach (var (x, y) in new[] { (-3.6f, -0.6f), (0.4f, 0.6f), (3.8f, -0.8f) })
        {
            v.Ellipse(x, y, 1.5f, 1.1f, seed, L, 0.8f);
            v.Circle(x - 0.5f, y - 0.4f, 0.4f, Craft.White);
        }

        // Cartelito de madera con el dibujo de lo que hay plantado.
        v.Line(14, 3, 14, -7, L, 2.6f);
        v.Line(14, 3, 14, -7, Vg.Col(196, 142, 92), 1.4f);
        Craft.Round(v, 8.6f, -15.6f, 19.4f, -5.6f, 1.4f, Vg.Col(255, 242, 214), L, 1.1f);
        Produce(v.At(new Vector2(14, -10.8f), 0, 0.24f), crop.Id, g.T);
    }

    private static void Sprout(Vg v, CropDef crop, Grow g)
    {
        Mound(v, 0, 0.6f, 9);
        var k = g.Sway * 0.05f;
        switch (crop.Id)
        {
            case "chestnut_shroom" or "star_shroom":
                Shroom(v, -4.4f, 0, 2.4f, 2.6f, g.Fruit, 0, false);
                Shroom(v, 4.6f, 0.4f, 2, 2.2f, g.Fruit, 0, false);
                Shroom(v, 0, 0.6f, 4, 3.6f, g.Fruit, 0, false);
                return;
            case "crystal_bloom":
                Shard(v, -2, 0, 7, -0.5f, g.Fruit);
                Shard(v, 2.2f, 0, 6, 0.5f, Vg.Col(170, 180, 255));
                Shard(v, 0, 0.4f, 10, k, Vg.Lighten(g.Fruit, 0.2f));
                return;
            case "sun_corn" or "thavnairian_onion" or "garlean_garlic" or "cieldalaes_pineapple":
                for (var i = -1; i <= 1; i++)
                    Arch(v, i * 1.2f, 0, (i * 6) + g.Sway, 10 - (MathF.Abs(i) * 3), MathF.Abs(i) * 2, 1.1f, i == 0 ? g.Light : g.Leaf);
                return;
        }

        if (crop.Shape == CropShape.Tree)
        {
            Vine(v, 0, 0.4f, 0.4f, -5, g.Sway * 0.4f, -11, Vg.Col(166, 116, 76), 1.4f);
            Blade(v, 0.1f, -6, 6, -0.5f, 2, g.Leaf, g.Droop);
            Blade(v, 0.1f, -7.4f, 6, -2.7f, 2, g.Leaf, g.Droop);
            Blade(v, g.Sway * 0.4f, -10.6f, 6.6f, -1.4f + k, 2, g.Light, g.Droop);
            return;
        }

        // Dos hojitas redondas y otras dos nuevas en medio.
        Vine(v, 0, 0.4f, -0.6f, -3, g.Sway * 0.3f, -6.4f, g.Light, 1.4f);
        foreach (var s in new[] { -1, 1 })
        {
            Blade(v, g.Sway * 0.3f, -6, 8, (s > 0 ? -0.34f : -2.8f) + k, 3, g.Leaf, g.Droop);
            Blade(v, g.Sway * 0.3f, -6.6f, 5.6f, (-MathF.PI / 2) + (s * 0.42f) + k, 1.6f, g.Light, g.Droop);
        }
    }

    // ---------------- Raíces ----------------

    private static void RootPlant(Vg v, Grow g)
    {
        var up = g.Ripe ? 7.4f : g.Bloom ? 3.2f : 0;
        var top = -up;
        if (g.Id == "coerthas_carrot")
        {
            for (var i = 0; i < 7; i++)
            {
                var a = -MathF.PI * (0.14f + (i * 0.12f)) + (g.Sway * 0.03f);
                Frond(v, (i - 3) * 0.6f, top + 1, 21 - (MathF.Abs(i - 3) * 1.4f), a + ((i < 3 ? 1 : i > 3 ? -1 : 0) * g.Droop * 0.5f), i % 2 == 0 ? g.Leaf : g.Light, 5);
            }
        }
        else
        {
            var stalk = g.Id switch { "krakka_root" => Vg.Col(240, 156, 206), "winter_beet" => Vg.Col(226, 74, 110), "sakura_radish" => Vg.Col(255, 206, 220), _ => Vg.Col(214, 240, 230) };
            foreach (var i in new[] { 0, 4, 1, 3, 2 })
            {
                var k = i - 2;
                var a = (-MathF.PI / 2) + (k * (0.42f + (g.Droop * 0.3f))) + (g.Sway * 0.03f);
                var (s, c) = MathF.SinCos(a);
                var len = 21 - (MathF.Abs(k) * 1.7f);
                Vine(v, k * 0.8f, top + 1, (k * 0.8f) + (c * len * 0.2f), top - 3, c * len * 0.55f, top + (s * len * 0.55f), stalk, 1.5f);
                MogPainter.Feather(v, new Vector2(c * len * 0.36f, top + (s * len * 0.36f)), new Vector2(c * len * 1.08f, top + (s * len * 1.08f)), g.Id == "krakka_root" ? 2.7f : 3.8f, i % 2 == 0 ? g.Light : g.Leaf, L, 1, Vg.Mix(stalk, g.Dark, 0.3f));
            }
        }

        if (g.Bloom && g.Id == "sakura_radish" || g.Ripe && g.Id == "sakura_radish")
        {
            foreach (var (x, y) in new[] { (-9f, -17f), (7.6f, -20f), (0f, -25f), (12f, -11f) })
                MogPainter.Blossom(v, x + (g.Sway * 0.5f), y, 2.6f, Vg.Col(255, 206, 224), Vg.Col(240, 110, 150), L);
        }

        // La raíz asoma cada vez más.
        if (up > 0)
        {
            var w = g.Ripe ? 7.6f : 4.6f;
            Skin(v, g.Fruit, 1.3f, new(-w, 2), new(-w * 0.94f, top * 0.5f), new(-w * 0.5f, top), new(0, top - 0.8f), new(w * 0.5f, top), new(w * 0.94f, top * 0.5f), new(w, 2), new(0, 3));
            if (g.Id == "frost_turnip")
                Skin(v, Vg.Col(190, 158, 232), 0.01f, new(-w * 0.8f, top * 0.4f), new(-w * 0.44f, top * 0.92f), new(0, top), new(w * 0.44f, top * 0.92f), new(w * 0.8f, top * 0.4f), new(w * 0.2f, top * 0.24f), new(-w * 0.3f, top * 0.5f));
            else
            {
                v.Curve(-w * 0.7f, top * 0.36f, -w * 0.3f, top * 0.1f, 0, top * 0.2f, Vg.Darken(g.Fruit, 0.28f), 0.8f);
                v.Curve(w * 0.2f, top * 0.6f, w * 0.5f, top * 0.4f, w * 0.8f, top * 0.5f, Vg.Darken(g.Fruit, 0.28f), 0.8f);
            }

            Gloss(v, -w * 0.5f, top * 0.62f, w * 0.16f, up * 0.16f);
        }

        Mound(v, 0, 1.8f, 11);
        if (g.Id is "frost_turnip" or "winter_beet" && g.Stage >= 3)
        {
            Frost(v, 12, -14, 2.4f, Vg.Col(214, 236, 255));
            Frost(v, -11, -9, 2, Vg.Col(214, 236, 255));
        }
    }

    private static void PopotoPlant(Vg v, Grow g)
    {
        foreach (var (a, len) in new[] { (-0.5f, 15f), (-2.64f, 15f), (-1f, 19f), (-2.14f, 19f), (-1.57f, 21f) })
        {
            var turn = a + (g.Sway * 0.03f) + ((MathF.Cos(a) >= 0 ? 1 : -1) * g.Droop * 0.5f);
            var (s, c) = MathF.SinCos(turn);
            Vine(v, 0, 0, c * len * 0.4f, s * len * 0.5f, c * len * 0.8f, s * len * 0.8f, g.Leaf, 1.6f);
            foreach (var (k, side) in new[] { (0.42f, 1), (0.5f, -1), (0.72f, 1), (0.76f, -1) })
                Blade(v, c * len * k, s * len * k, 7, turn + (side * 0.95f), 2.7f, side > 0 ? g.Leaf : g.Light, 0);
            Blade(v, c * len * 0.74f, s * len * 0.74f, 8.4f, turn, 3, g.Light, 0);
        }

        if (g.Stage >= 3)
        {
            foreach (var (x, y) in new[] { (-5f, -22.4f), (4.4f, -24f), (11f, -17f), (-12f, -16f) })
            {
                Vine(v, x * 0.5f, -10, x * 0.6f, y + 2, x + (g.Sway * 0.6f), y, g.Light, 1.1f);
                MogPainter.Blossom(v, x + (g.Sway * 0.6f), y, 2.6f, x < 0 ? Vg.Col(255, 250, 255) : Vg.Col(222, 200, 255), Vg.Col(255, 206, 80), L);
            }
        }

        Mound(v, 0, 1.4f, 14);
        if (!g.Ripe)
            return;
        foreach (var (x, y, r, turn) in new[] { (-10f, 0f, 0.36f, -0.2f), (10.4f, 0.4f, 0.34f, 0.4f), (0f, 1.6f, 0.44f, 0f) })
            Produce(v.At(new Vector2(x, y), turn, r), g.Id, g.T);
    }

    // ---------------- Hoja ----------------

    private static void LettucePlant(Vg v, Grow g)
    {
        // Roseta vista un poco desde arriba, cada vez con más vueltas de hojas rizadas.
        var rings = g.Stage;
        v.Ellipse(0, 1.4f, 17, 4, Vg.Col(50, 30, 30, 70));
        for (var r = 0; r < rings; r++)
        {
            var k = 1 - (r / (rings + 0.6f));
            var col = Vg.Mix(g.Leaf, Vg.Col(230, 248, 160), r / (float)rings * 0.95f);
            var y = -4 - (r * 2.6f);
            MogPainter.Fuzz(v, g.Sway * 0.1f * r, y, 16 * k, 8.4f * k, 13 - r, 2.6f * k, r * 0.5f, col, Vg.Mix(L, col, 0.1f), 1.1f);
            for (var i = 0; i < 8; i++)
            {
                var (s, c) = MathF.SinCos((i * MathF.Tau / 8) + (r * 0.4f));
                v.Line(c * 7 * k, y + (s * 3.6f * k), c * 14.6f * k, y + (s * 7.4f * k), Vg.Lighten(col, 0.45f), 0.9f);
            }
        }

        if (!g.Ripe)
            return;
        foreach (var (x, y) in new[] { (-9f, -7f), (8f, -3f), (4f, -13f) })
        {
            v.Circle(x, y, 1.1f, Vg.Col(206, 238, 255), Vg.Col(130, 190, 220), 0.5f);
            v.Circle(x - 0.3f, y - 0.4f, 0.4f, Craft.White);
        }
    }

    private static void CabbagePlant(Vg v, Grow g)
    {
        var snow = g.Id == "snow_cabbage";
        v.Ellipse(0, 1.4f, 17, 4, Vg.Col(50, 30, 30, 70));
        foreach (var (a, len) in new[] { (-0.24f, 19f), (-2.9f, 19f), (-0.8f, 18f), (-2.34f, 18f), (-1.3f, 17f), (-1.84f, 17f) })
        {
            var (s, c) = MathF.SinCos(a + ((MathF.Cos(a) >= 0 ? 1 : -1) * g.Droop * 0.6f));
            MogPainter.Feather(v, new Vector2(0, -1), new Vector2(c * len, -1 + (s * len)), 6, MathF.Abs(a + 1.57f) > 1 ? g.Leaf : g.Light, L, 1.1f, Vg.Lighten(g.Leaf, 0.44f));
        }

        if (g.Stage >= 3)
        {
            var k = g.Ripe ? 0.86f : 0.52f;
            Produce(v.At(new Vector2(0, g.Ripe ? -11.4f : -8.4f), 0, k), g.Id, g.T);
        }
        else
        {
            Blade(v, 0, -3, 11, -1.9f, 4, g.Light, 0);
            Blade(v, 0, -3, 12, -1.3f, 4, Vg.Lighten(g.Light, 0.14f), 0);
        }

        foreach (var s in new[] { -1, 1 })
            MogPainter.Feather(v, new Vector2(s * 3, 1), new Vector2(s * 15, -4 + (g.Droop * 6)), 4.6f, Vg.Lighten(g.Leaf, s < 0 ? 0.24f : 0.12f), L, 1.1f, Vg.Lighten(g.Leaf, 0.5f));
        if (!snow)
            return;
        foreach (var (x, y) in new[] { (-14f, -6f), (12f, -10f) })
            Frost(v, x, y, 2.2f, Craft.White);
        v.Ellipse(-9, 2, 6, 1.4f, Vg.Col(240, 248, 255));
        v.Ellipse(8, 2.4f, 5, 1.2f, Vg.Col(240, 248, 255));
    }

    private static void SylkisPlant(Vg v, Grow g)
    {
        foreach (var (a, len) in new[] { (-0.3f, 17f), (-2.84f, 17f), (-0.75f, 20f), (-2.39f, 20f) })
            Blade(v, 0, 0, len, a + (g.Sway * 0.02f), 3.8f, g.Leaf, g.Droop);
        Mound(v, 0, 1.6f, 9);
        if (g.Stage == 2)
        {
            Blade(v, 0, 0, 21, -1.35f + (g.Sway * 0.02f), 4, g.Light, g.Droop);
            Blade(v, 0, 0, 21, -1.8f + (g.Sway * 0.02f), 4, Vg.Lighten(g.Light, 0.1f), g.Droop);
            return;
        }

        if (g.Bloom)
        {
            // Cogollo todavía verde y cerrado.
            Skin(v, Vg.Lighten(g.Leaf, 0.4f), 1.2f, new(0, -25), new(4.6f, -18), new(5, -10), new(0, -4), new(-5, -10), new(-4.6f, -18));
            v.Curve(0.6f, -24, 2.6f, -14, 0, -5, g.Dark, 0.9f);
            foreach (var s in new[] { -1, 1 })
                Blade(v, 0, -1, 17, (-MathF.PI / 2) + (s * 0.42f), 3.8f, s < 0 ? g.Light : g.Leaf, g.Droop);
            return;
        }

        Produce(v.At(new Vector2(g.Sway * 0.2f, -13.6f), g.Sway * 0.02f, 1.02f), g.Id, g.T);
    }

    private static void CrystalPlant(Vg v, Grow g)
    {
        var glow = 0.5f + (0.5f * MathF.Sin(g.T * 2));
        v.Circle(0, -12, 18, Vg.WithAlpha(g.Fruit, 0.08f + (0.1f * glow)));
        Shard(v, -6, 0.6f, 11, -0.6f, Vg.Col(176, 180, 255));
        Shard(v, 6, 0.6f, 12, 0.56f, g.Fruit);
        Shard(v, -2.6f, 0.4f, 15, -0.24f, Vg.Lighten(g.Fruit, 0.14f));
        if (g.Stage >= 3)
        {
            Vine(v, 0, 0, g.Sway, -10, g.Sway * 0.6f, g.Ripe ? -22 : -18, g.Light, 1.8f);
            Blade(v, 0.4f, -8, 9, -0.5f, 2.4f, Vg.Mix(g.Leaf, g.Fruit, 0.4f), g.Droop);
            Blade(v, 0.4f, -10, 9, -2.6f, 2.4f, Vg.Mix(g.Leaf, g.Fruit, 0.4f), g.Droop);
        }

        Shard(v, 3, 1, 10, 0.2f, Vg.Col(196, 190, 255));
        Mound(v, 0, 2, 10);
        if (g.Bloom)
        {
            foreach (var k in new[] { -0.44f, 0.44f, 0f })
                Shard(v, g.Sway * 0.6f, -17, 13, k, k == 0 ? Vg.Lighten(g.Fruit, 0.24f) : g.Fruit);
        }
        else if (g.Ripe)
            Hang(v, g, 0, -23.4f, 0.86f);
    }

    // ---------------- Trepadoras ----------------

    /// <summary>Tomatera, berenjena y guindilla: mata atada a una caña.</summary>
    private static void StakePlant(Vg v, Grow g)
    {
        var egg = g.Id == "wizard_eggplant";
        var dragon = g.Id == "dragon_pepper";
        var stem = dragon ? Vg.Col(176, 78, 66) : egg ? Vg.Col(132, 108, 160) : g.Leaf;
        Stake(v, -1, 45);
        Vine(v, 1, 1, 4 + g.Sway, -12, 0, -22, stem, 2);
        Vine(v, 0, -22, -4 + g.Sway, -32, 0.6f, -41, stem, 1.7f);
        foreach (var (y, s) in new[] { (-10f, 1), (-15f, -1), (-23f, 1), (-29f, -1), (-36f, 1), (-38f, -1) })
        {
            var len = 13 - (MathF.Abs(y + 22) * 0.12f);
            var a = (s > 0 ? -0.32f : -2.82f) + (g.Sway * 0.02f);
            if (egg)
                Blade(v, 0, y, len + 2, a, 4.6f, s > 0 ? g.Leaf : g.Light, g.Droop);
            else if (dragon)
            {
                Blade(v, 0, y, len, a, 2.4f, s > 0 ? g.Leaf : g.Light, g.Droop);
                Blade(v, 0, y - 1, len * 0.7f, a + (s * -0.6f), 2, g.Light, g.Droop);
            }
            else
                Frond(v, 0, y, len, a + (s * g.Droop), s > 0 ? g.Leaf : g.Light, 3);
        }

        Blade(v, 0.6f, -40, 8, -1.2f, 2.4f, g.Light, g.Droop);
        Blade(v, 0.6f, -40, 8, -2f, 2.4f, g.Leaf, g.Droop);
        foreach (var y in new[] { -14f, -31f })
        {
            v.Line(-2.4f, y, 2.4f, y - 1, L, 2.2f);
            v.Line(-2.2f, y, 2.2f, y - 1, Vg.Col(240, 214, 150), 1.1f);
        }

        Mound(v, 0, 1.8f, 11);
        ReadOnlySpan<(float X, float Y)> at = [(8.4f, -14), (-8.6f, -20), (8.6f, -28), (-7.6f, -34), (2f, -9)];
        for (var i = 0; i < at.Length; i++)
        {
            var (x, y) = at[i];
            if (g.Ripe)
            {
                if (egg && i > 3)
                    continue;
                Hang(v, g, x, y, egg ? 0.46f : dragon ? 0.44f : 0.42f);
            }
            else if (g.Bloom)
            {
                if (i % 2 == 0)
                    MogPainter.Blossom(v, x + (g.Sway * 0.4f), y, 2.8f, egg ? Vg.Col(206, 168, 255) : dragon ? Vg.Col(255, 190, 120) : Vg.Col(255, 226, 96), egg ? Craft.Gold : Vg.Col(240, 150, 60), L);
                else if (dragon)
                {
                    Skin(v, Vg.Col(150, 200, 96), 1, new(x - 1.8f, y - 3), new(x + 1.8f, y - 3), new(x + 2.6f, y + 1), new(x + 1.4f, y + 6), new(x - 0.6f, y + 2));
                    v.Line(x, y - 3, x - 0.6f, y - 5.4f, L, 1.5f);
                }
                else
                    Berry(v, x + (g.Sway * 0.4f), y, egg ? 2.6f : 3, egg ? Vg.Col(190, 158, 222) : Vg.Col(160, 206, 96));
            }
        }
    }

    private static void BeanPlant(Vg v, Grow g)
    {
        // Tres cañas en tipi, con la judía trepando.
        Stake(v, -12, 43, 11);
        Stake(v, 12, 43, -11);
        Stake(v, 0, 45);
        foreach (var s in new[] { -1, 1 })
        {
            Vine(v, s * 12, 1, s * (4 + g.Sway), -8, s * 10, -14, g.Leaf, 1.6f);
            Vine(v, s * 10, -14, s * 13, -22, s * 5, -26, g.Leaf, 1.5f);
            Vine(v, s * 5, -26, s * 1, -34, s * 4, -38, g.Leaf, 1.4f);
        }

        v.Line(-3, -39, 3, -39, L, 3);
        v.Line(-2.8f, -39, 2.8f, -39, Vg.Col(240, 214, 150), 1.6f);
        foreach (var (x, y, a, r) in new[] { (-10f, -8f, 0.4f, 5.4f), (10f, -9f, -0.4f, 5.4f), (-8f, -20f, -0.3f, 5.2f), (9f, -21f, 0.4f, 5.2f), (-3f, -30f, 0.2f, 4.8f), (4.4f, -33f, -0.3f, 4.6f), (0f, -42f, 0f, 4f) })
        {
            var h = v.At(new Vector2(x + (g.Sway * 0.4f), y + (g.Droop * 4)), a);
            h.Heart(0, 0, r + 1, L);
            h.Heart(0, 0, r, x < 0 ? g.Leaf : g.Light);
            h.Line(0, -r * 0.3f, 0, r * 0.66f, g.Dark, 0.8f);
        }

        Mound(v, -12, 1.6f, 6);
        Mound(v, 12, 1.6f, 6);
        ReadOnlySpan<(float X, float Y)> at = [(-14f, -13), (13.4f, -14), (-2f, -20), (3.4f, -24), (-8f, -27), (9f, -30)];
        foreach (var (x, y) in at)
        {
            if (g.Bloom)
                MogPainter.Blossom(v, x, y, 2.4f, Vg.Col(255, 178, 160), Craft.Gold, L);
            else if (g.Ripe)
            {
                var pod = v.At(new Vector2(x + (g.Sway * 0.5f), y), MathF.Sin((g.T * 1.7f) + x) * 0.1f);
                pod.Line(0, -3, 0, 0, L, 1.6f);
                Skin(pod, Vg.Col(176, 196, 104), 1, new(-1, -1), new(1.6f, 0), new(2.8f, 5), new(1.2f, 11.4f), new(-1.4f, 10), new(-2, 4));
                foreach (var b in new[] { 2.4f, 5.4f, 8.4f })
                    pod.Ellipse(0.3f, b, 1.3f, 1.2f, Vg.Lighten(g.Fruit, 0.1f), Vg.Darken(g.Fruit, 0.35f), 0.6f);
            }
        }
    }

    private static void GrapePlant(Vg v, Grow g)
    {
        var wood = Vg.Col(186, 134, 90);
        foreach (var s in new[] { -1, 1 })
            Post(v, s * 17, -36, 2, 2.6f, wood);
        foreach (var y in new[] { -18f, -31f })
        {
            v.Line(-17, y, 17, y, L, 1.8f);
            v.Line(-17, y, 17, y, Vg.Col(206, 200, 206), 0.8f);
        }

        var trunk = Vg.Col(150, 108, 76);
        Vine(v, 0, 1, -3, -10, 0.6f, -18, trunk, 3);
        Vine(v, 0.6f, -18, 1, -26, 0, -31, trunk, 2);
        foreach (var s in new[] { -1, 1 })
        {
            Vine(v, 0, -18, s * 8, -21, s * 15, -18, trunk, 1.5f);
            Vine(v, 0, -31, s * 8, -34, s * 15, -31, trunk, 1.5f);
        }

        foreach (var (x, y, a) in new[] { (-14f, -34f, 0.2f), (-6.4f, -35f, -0.2f), (1.4f, -36f, 0.1f), (9f, -35f, -0.1f), (15.4f, -33f, 0.3f), (-12f, -21f, -0.2f), (-4f, -21.6f, 0.2f), (6f, -21.6f, -0.2f), (13.6f, -21f, 0.2f) })
            VineLeaf(v, x + (g.Sway * 0.3f), y + (g.Droop * 3), 4.8f, (int)(x + 40) % 2 == 0 ? g.Leaf : g.Light, a);
        v.Curve(16, -20, 21, -22, 20, -17, g.Dark, 0.9f);
        v.Curve(-16, -33, -21, -36, -20, -31, g.Dark, 0.9f);
        Mound(v, 0, 1.8f, 10);
        if (g.Stage < 3)
            return;
        ReadOnlySpan<(float X, float Y)> at = [(-10.4f, -25), (0f, -26), (10.4f, -25), (-5.4f, -11.6f), (6f, -11.6f)];
        foreach (var (x, y) in at)
        {
            if (g.Ripe)
            {
                Hang(v, g, x, y, 0.44f);
                continue;
            }

            for (var i = 0; i < 5; i++)
                Berry(v, x + ((i % 3) - 1) * 1.9f + (i / 3 * 0.9f), y - 3 + (i / 3 * 2.4f), 1.4f, Vg.Col(176, 216, 122));
        }
    }

    private static void PeaPlant(Vg v, Grow g)
    {
        // Enrejado de cañas con zarcillos.
        foreach (var x in new[] { -13f, 0f, 13f })
            Stake(v, x, x == 0 ? 42 : 38);
        foreach (var y in new[] { -12f, -24f, -35f })
        {
            v.Line(-14, y, 14, y, L, 1.8f);
            v.Line(-14, y, 14, y, Vg.Col(240, 218, 164), 0.9f);
        }

        foreach (var x in new[] { -8f, 1f, 9f })
        {
            Vine(v, x, 1, x + 5 + g.Sway, -10, x, -18, g.Leaf, 1.4f);
            Vine(v, x, -18, x - 5 + g.Sway, -26, x + 1, -36, g.Leaf, 1.3f);
            foreach (var (y, s) in new[] { (-7f, 1), (-13f, -1), (-20f, 1), (-27f, -1), (-34f, 1) })
            {
                Blade(v, x, y, 6.4f, s > 0 ? -0.4f : -2.74f, 2.5f, s > 0 ? g.Leaf : g.Light, g.Droop);
                Blade(v, x, y - 0.6f, 5.6f, s > 0 ? -1f : -2.1f, 2.1f, g.Light, g.Droop);
            }

            v.Curve(x + 1, -36, x + 6, -42, x + 1.6f, -41, g.Dark, 0.9f);
        }

        Mound(v, 0, 1.8f, 15);
        ReadOnlySpan<(float X, float Y)> at = [(-12f, -17), (-3f, -11), (6f, -19), (13f, -12), (-6f, -29), (11f, -30)];
        for (var i = 0; i < at.Length; i++)
        {
            var (x, y) = at[i];
            if (g.Bloom || (g.Ripe && i == 4))
                MogPainter.Blossom(v, x + (g.Sway * 0.4f), y, 2.5f, Craft.White, Vg.Col(206, 160, 255), L);
            else if (g.Ripe)
                Hang(v, g, x, y, 0.36f, 1.2f);
        }
    }

    private static void ZucchiniPlant(Vg v, Grow g)
    {
        foreach (var (x, y, a, r) in new[] { (-13f, -13f, -0.5f, 6.8f), (13f, -14f, 0.5f, 6.8f), (-6.4f, -20f, -0.2f, 6.8f), (7f, -21f, 0.2f, 6.8f), (0f, -14f, 0f, 6.4f) })
        {
            var (px, py) = (x + (g.Sway * 0.5f), y + (g.Droop * 9));
            Vine(v, 0, 0, x * 0.3f, y * 0.8f, px, py + 2, g.Light, 1.8f);
            VineLeaf(v, px, py, r, x < 0 ? g.Leaf : g.Light, a);
            v.Circle(px - 1.6f, py - 2, 0.7f, Vg.Lighten(g.Leaf, 0.5f));
            v.Circle(px + 2, py - 1, 0.6f, Vg.Lighten(g.Leaf, 0.5f));
        }

        Mound(v, 0, 1.8f, 12);
        if (g.Stage < 3)
            return;
        foreach (var (x, y, turn) in new[] { (-5f, -5f, -0.6f), (6.4f, -6f, 0.6f), (0f, -23f, 0f) })
            Tulip(v.At(new Vector2(x, y), turn), 0, 0, 1.6f, Vg.Col(255, 208, 80));
        if (!g.Ripe)
            return;
        Hang(v, g, -9.4f, 0.6f, 0.54f, 0.2f);
        Produce(v.At(new Vector2(9, 1), 0.7f, 0.56f), g.Id, g.T);
    }

    /// <summary>Calabazas y melón alagano: mata rastrera con el fruto en el suelo.</summary>
    private static void CreepingPlant(Vg v, Grow g)
    {
        var allag = g.Id == "allagan_melon";
        Mound(v, 0, 1.8f, 13);
        Vine(v, -2, 0, -12, -9, -18, 0, g.Leaf, 1.8f);
        Vine(v, 2, 0, 12, -10, 18, -1, g.Leaf, 1.8f);
        foreach (var (x, y, a, r) in new[] { (-9f, -11f, -0.4f, 6.4f), (9f, -12f, 0.4f, 6.4f), (0f, -16f, 0f, 6.6f), (-17f, -4f, -0.8f, 4.6f), (17f, -5f, 0.8f, 4.6f) })
        {
            v.Line(x * 0.5f, 0, x, y + (g.Droop * 7), L, 2.4f);
            v.Line(x * 0.5f, 0, x, y + (g.Droop * 7), g.Light, 1.3f);
            VineLeaf(v, x + (g.Sway * 0.4f), y + (g.Droop * 7), r, x <= 0 ? g.Leaf : g.Light, a);
        }

        v.Curve(-18, 0, -23, -4, -20, -8, g.Dark, 1);
        v.Curve(18, -1, 23, -5, 20, -9, g.Dark, 1);
        if (g.Stage < 3)
            return;
        if (g.Bloom)
        {
            var green = allag ? Vg.Col(126, 190, 176) : Vg.Col(150, 194, 100);
            if (allag)
            {
                Berry(v, 0, -3, 5.4f, green);
                v.Outline(new Vector2[] { new(-5, -3), new(-1.6f, -3), new(0.6f, -0.6f), new(4.8f, -0.6f) }, Vg.Lighten(g.Fruit, 0.5f), 0.9f, false);
            }
            else
                Pumpkin(v, 0, -2.4f, 5.4f, green, g.Leaf);
            foreach (var (x, y) in new[] { (-10f, -4f), (11f, -5f) })
                Tulip(v.At(new Vector2(x, y), x * 0.04f), 0, 0, 1.6f, allag ? Vg.Col(150, 236, 232) : Vg.Col(255, 178, 74));
            return;
        }

        Produce(v.At(new Vector2(0, -8.6f), 0, 0.92f), g.Id, g.T);
        VineLeaf(v, -13, -1.4f, 4.8f, g.Light, -0.6f);
        Tulip(v.At(new Vector2(13.4f, -1), 0.5f), 0, 0, 1.4f, allag ? Vg.Col(150, 236, 232) : Vg.Col(255, 190, 84));
    }

    private static void CloudPlant(Vg v, Grow g)
    {
        Vine(v, 0, 1, 6 + g.Sway, -7, 0, -13, g.Leaf, 2);
        Vine(v, 0, -13, -6, -20, 0.6f, g.Ripe ? -26 : -24, g.Leaf, 1.7f);
        foreach (var (x, y, s) in new[] { (2.4f, -6f, 1), (-1f, -11f, -1), (-2.4f, -17f, -1), (0f, -21f, 1) })
        {
            Blade(v, x, y, 9, s > 0 ? -0.4f : -2.74f, 3.2f, s > 0 ? g.Leaf : g.Light, g.Droop);
            v.Circle(x + (s * 9), y - 5, 1.6f, Craft.White, Vg.Col(170, 200, 226), 0.6f);
        }

        Mound(v, 0, 1.8f, 10);
        var float0 = MathF.Sin(g.T * 1.4f);
        if (g.Bloom)
        {
            foreach (var (x, y) in new[] { (-9f, -26f), (8f, -30f), (0f, -36f) })
            {
                v.Curve(0, -24, x * 0.6f, -24, x, y + 3 + float0, g.Dark, 1);
                Craft.Cloud(v, new Vector3[] { new(x - 2.4f, y + float0, 2.6f), new(x + 2.4f, y + float0, 2.6f), new(x, y - 1.6f + float0, 3) }, Craft.White, Vg.Col(206, 224, 246), L);
            }
        }
        else if (g.Ripe)
        {
            // Los melones flotan como globos, atados a la mata.
            foreach (var (x, y, k, seed) in new[] { (-11.6f, -28f, 0.5f, 1f), (12f, -31f, 0.52f, 2f), (0f, -39f, 0.62f, 0f) })
            {
                var up = MathF.Sin((g.T * 1.4f) + seed) * 1.4f;
                v.Curve(0, -24, x * 0.3f, y + 9, x + (g.Sway * 0.4f), y + 5 + up, g.Dark, 1);
                Produce(v.At(new Vector2(x + (g.Sway * 0.4f), y + up), g.Sway * 0.03f, k), g.Id, g.T + seed);
            }
        }
    }

    // ---------------- Matas ----------------

    private static void BushPlant(Vg v, Grow g)
    {
        var kupo = g.Id == "kupo_bush";
        var moon = g.Id == "moon_berry";
        var bark = moon ? Vg.Col(120, 110, 156) : Vg.Col(164, 114, 76);
        var pulse = 0.5f + (0.5f * MathF.Sin(g.T * 2));
        if (moon)
            v.Circle(0, -17, 22, Vg.Col(180, 200, 255, (int)(26 + (24 * pulse))));
        Vine(v, 0, 2, 0, -4, 0, -9, bark, 3.4f);
        Vine(v, 0, -2, -5, -6, -7, -11, bark, 2);
        Vine(v, 0, -2, 5, -6, 7, -11, bark, 2);
        if (kupo && g.Stage >= 2)
        {
            // Orejitas de hojas y pompón: es un arbusto muy moogle.
            foreach (var s in new[] { -1, 1 })
                MogPainter.Feather(v, new Vector2(s * 5, -24), new Vector2(s * 12, -35), 3.6f, g.Leaf, L, 1.1f, g.Dark);
            v.Curve(0, -28, g.Sway * 0.4f, -33, g.Sway, -36, L, 1.4f);
            Pom(v, g.Sway, -38, 3.4f, Vg.Col(240, 88, 104));
        }

        var y0 = g.Droop * 4;
        ScenePainter.Foliage(v, -8, -12 + y0, 9.4f, Vg.Darken(g.Leaf, 0.06f), 1, g.T, L);
        ScenePainter.Foliage(v, 8, -12.6f + y0, 9.4f, g.Leaf, 2, g.T, L);
        ScenePainter.Foliage(v, 0, -20 + y0, 11, g.Light, 3, g.T, L);
        for (var i = 0; i < 9; i++)
        {
            var (s, c) = MathF.SinCos(i * 2.4f);
            Sprig(v, (c * 11) + (g.Sway * 0.3f), -16 + y0 + (s * 8.6f), 4.6f, i * 2.4f, i % 2 == 0 ? Vg.Lighten(g.Light, 0.16f) : g.Dark);
        }

        Mound(v, 0, 2, 9);
        ReadOnlySpan<(float X, float Y)> at = [(-10.6f, -10), (9.4f, -8.4f), (-0.6f, -24), (-3f, -11.4f), (11f, -18), (-9f, -20), (3.6f, -16)];
        for (var i = 0; i < at.Length; i++)
        {
            var (x, y) = (at[i].X + (g.Sway * 0.3f), at[i].Y + y0);
            if (g.Bloom)
            {
                if (moon)
                {
                    v.Circle(x, y, 2.6f, Vg.Col(255, 246, 196), L, 0.8f);
                    v.Circle(x + 1.3f, y - 0.6f, 2, g.Leaf);
                }
                else
                    MogPainter.Blossom(v, x, y, 2.5f, kupo ? Vg.Col(255, 244, 226) : Vg.Col(240, 190, 255), kupo ? Vg.Col(240, 110, 130) : Craft.Gold, L);
            }
            else if (g.Ripe)
            {
                if (kupo)
                    Nut(v, x, y, 2.8f);
                else if (moon)
                {
                    if (i < 5)
                        Hang(v, g, x, y, 0.38f);
                }
                else if (i < 5)
                    Hang(v, g, x, y, 0.38f);
            }
        }

        if (g.Stage < 3 || kupo)
            return;
        // Lucecitas de hada o motas de luna.
        for (var i = 0; i < 3; i++)
        {
            var a = (g.T * (0.8f + (i * 0.2f))) + (i * 2.1f);
            v.Circle(MathF.Cos(a) * 19, -18 + (MathF.Sin(a * 1.4f) * 12), 2.6f, moon ? Vg.Col(200, 214, 255, 80) : Vg.Col(255, 206, 255, 90));
            v.Circle(MathF.Cos(a) * 19, -18 + (MathF.Sin(a * 1.4f) * 12), 1.1f, Craft.White);
        }
    }

    private static void StrawberryPlant(Vg v, Grow g)
    {
        Mound(v, 0, 1.4f, 14);
        // Hojas de tres en tres sobre su tallito.
        foreach (var (x, y) in new[] { (-13f, -6f), (13f, -7f), (-6f, -12f), (7f, -13f), (0f, -8f) })
        {
            var (px, py) = (x + (g.Sway * 0.4f), y + (g.Droop * 5));
            Vine(v, 0, 0, x * 0.4f, y * 0.7f, px, py, g.Light, 1.3f);
            foreach (var a in new[] { -0.5f, -2.64f, -1.57f })
                Blade(v, px, py, 6.6f, a, 2.9f, a < -2 ? g.Leaf : a > -1 ? Vg.Darken(g.Leaf, 0.05f) : g.Light, 0);
        }

        if (g.Stage < 3)
            return;
        ReadOnlySpan<(float X, float Y)> at = [(-15f, 0), (-6.6f, -2.4f), (4f, -1), (14f, -0.4f), (0.4f, -16)];
        for (var i = 0; i < at.Length; i++)
        {
            var (x, y) = at[i];
            v.Curve(0, -4, x * 0.6f, y - 9, x, y - 3, g.Leaf, 1.2f);
            if (g.Bloom || i == 4)
                MogPainter.Blossom(v, x, y - 2, 2.9f, Craft.White, Vg.Col(255, 214, 90), L);
            else
                Hang(v, g, x, y, 0.42f);
        }
    }

    private static void CornPlant(Vg v, Grow g)
    {
        foreach (var (x, h, seed) in new[] { (-10f, 38f, 1), (10f, 39f, 2), (0f, 46f, 3) })
        {
            var sw = g.Sway * (0.6f + (seed * 0.16f));
            Vine(v, x, 1.6f, x - (sw * 0.2f), -h * 0.5f, x + sw, -h * 0.86f, Vg.Mix(g.Light, Vg.Col(230, 226, 140), 0.3f), 2.4f);
            foreach (var (y, s, len) in new[] { (0.16f, 1, 11f), (0.3f, -1, 12f), (0.48f, 1, 11f), (0.62f, -1, 10f), (0.76f, 1, 8f) })
                Arch(v, x + (sw * y), -h * y, s * len, 8, 5 + (g.Droop * 9), 1.4f, s > 0 ? g.Leaf : g.Light);
            if (g.Stage < 3)
                continue;

            // Penacho.
            for (var i = -2; i <= 2; i++)
                MogPainter.Feather(v, new Vector2(x + sw, -h * 0.84f), new Vector2(x + sw + (i * 2.6f), (-h * 0.84f) - 8 + MathF.Abs(i * 1.2f)), 0.9f, Vg.Col(240, 206, 120), Vg.Col(160, 116, 62), 0.7f);
            foreach (var (y, s) in new[] { (0.36f, seed % 2 == 0 ? 1 : -1), (0.56f, seed % 2 == 0 ? -1 : 1) })
            {
                var e = v.At(new Vector2(x + (s * 3), -h * y), s * 0.42f);
                if (g.Ripe)
                {
                    Produce(v.At(new Vector2(x + (s * 3.6f), (-h * y) - 1), s * 0.42f, 0.44f), g.Id, g.T);
                    continue;
                }

                MogPainter.Horn(e, new Vector2(-1.8f, 3), new Vector2(-2.8f, -2), new Vector2(0, -6), new Vector2(2.8f, -2), new Vector2(1.8f, 3), g.Light, L, 1);
                for (var i = -1; i <= 1; i++)
                    e.Line(0, -5.4f, i * 1.6f, -8.4f, Vg.Col(226, 150, 96), 0.8f);
            }
        }

        Mound(v, 0, 2.2f, 15);
    }

    // ---------------- Mandrágora y setas ----------------

    private static void MandrakePlant(Vg v, Grow g)
    {
        var bob = g.Ripe ? MathF.Sin(g.T * 3) * 0.9f : 0;
        var top = g.Ripe ? -12 + bob : g.Bloom ? -5.4f : 0;
        foreach (var i in new[] { 0, 5, 1, 4, 2, 3 })
        {
            var a = -MathF.PI * (0.14f + (i * 0.144f)) + (g.Sway * 0.05f);
            Blade(v, 0, top + 1, 17 - (MathF.Abs(i - 2.5f) * 1.2f), a, 3.2f, i % 2 == 0 ? g.Leaf : g.Light, g.Droop);
        }

        if (g.Stage >= 3)
            MogPainter.Blossom(v, 0, top - 2.4f, 3, Vg.Col(200, 172, 255), Craft.Gold, L);
        if (g.Bloom)
        {
            // Asoma la cabecita: ya tiene los ojos abiertos.
            Skin(v, g.Fruit, 1.3f, new(-8, 2), new(-7, -3), new(0, -5.8f), new(7, -3), new(8, 2), new(0, 3));
            foreach (var s in new[] { -1, 1 })
            {
                if ((g.T % 4) < 0.16f)
                    v.Arc(s * 3, -1.4f, 1.3f, 1, 0.2f, 2.9f, L, 1);
                else
                {
                    v.Ellipse(s * 3, -1.6f, 1.2f, 1.5f, L);
                    v.Circle((s * 3) - 0.4f, -2.2f, 0.5f, Craft.White);
                }
            }
        }
        else if (g.Ripe)
        {
            foreach (var s in new[] { -1, 1 })
            {
                var wave = MathF.Sin((g.T * 5) + s) * 2;
                Vine(v, s * 7.4f, -4 + bob, s * 12, -5 + bob, s * 14, -10 + wave, g.Fruit, 2.6f);
                v.Circle(s * 14, -10.4f + wave, 1.7f, g.Fruit, L, 1);
            }

            Skin(v, g.Fruit, 1.4f, new(-9, 2), new(-9, -5 + bob), new(-5, -11 + bob), new(0, -12.6f + bob), new(5, -11 + bob), new(9, -5 + bob), new(9, 2), new(0, 3));
            Face(v, 0, -5 + bob, 1.05f, (g.T % 4) < 0.16f);
        }

        Mound(v, 0, 2.2f, 12);
    }

    private static void ShroomPlant(Vg v, Grow g)
    {
        var star = g.Id == "star_shroom";
        var k = g.Stage == 2 ? 0.7f : 1;
        if (star)
        {
            var glow = 0.5f + (0.5f * MathF.Sin(g.T * 2));
            v.Circle(0, -14, 22, Vg.Col(255, 240, 150, (int)(26 + (30 * glow))));
            Mound(v, 0, 1.6f, 15);
        }
        else
        {
            // Tronco con musgo.
            var log = Vg.Col(150, 104, 74);
            Craft.Round(v, -17, -5, 15, 3, 3, log, L, 1.3f);
            for (var i = 0; i < 4; i++)
                v.Curve(-15 + (i * 7), -2 + (i % 2 * 2), -12 + (i * 7), -3 + (i % 2 * 2.4f), -9 + (i * 7), -1.6f + (i % 2 * 2), Vg.Darken(log, 0.3f), 0.8f);
            v.Ellipse(15, -1, 2.6f, 4, Vg.Col(232, 196, 146), L, 1.2f);
            v.Ellipse(15, -1, 1.3f, 2.2f, 0, Vg.Col(190, 146, 100), 0.8f);
            foreach (var x in new[] { -13f, -4f, 7f })
                v.Ellipse(x, -5, 3.6f, 1.5f, Vg.Col(126, 184, 94), Vg.Col(74, 122, 68), 0.7f);
        }

        var y = star ? 1 : -4.4f;
        Shroom(v, -10, y, 7 * k, 6.4f * k, Vg.Lighten(g.Fruit, 0.12f), star ? 1 : 0, false);
        Shroom(v, 10, y, 5.6f * k, 5.6f * k, Vg.Darken(g.Fruit, 0.06f), star ? 1 : 0, false);
        if (g.Stage >= 3)
            Shroom(v, 0.6f, y + 0.6f, g.Ripe ? 12 : 9, g.Ripe ? 11 : 8, g.Fruit, star ? 1 : 0, g.Ripe);
        Tuft(v, -15, 3, 0.55f, g.T, 1);
        Tuft(v, 14, 3.6f, 0.5f, g.T, 4, GrassLight);
        if (!g.Ripe)
            return;
        for (var i = 0; i < 4; i++)
        {
            var up = ((g.T * 0.3f) + (i * 0.25f)) % 1;
            v.Circle(-10 + (i * 7) + (MathF.Sin((g.T * 2) + i) * 2), -14 - (up * 14), 0.9f, Vg.WithAlpha(star ? Vg.Col(255, 240, 160) : Vg.Col(236, 214, 180), 1 - up));
        }
    }

    // ---------------- Bulbos ----------------

    private static void BulbPlant(Vg v, Grow g)
    {
        var onion = g.Id == "thavnairian_onion";
        var up = g.Ripe ? 10 : g.Bloom ? 4 : 0;
        foreach (var i in new[] { 0, 4, 1, 3, 2 })
        {
            var k = i - 2;
            Arch(v, k * 1.1f, -up + 1, (k * 5.4f) + g.Sway, 24 - (MathF.Abs(k) * 2.4f), (MathF.Abs(k) * 3.2f) + (g.Droop * 14), onion ? 1.7f : 1.3f, i % 2 == 0 ? g.Light : g.Leaf);
        }

        if (g.Stage >= 3)
        {
            // Flor de bola.
            Vine(v, 0, -up, 1 + g.Sway, -up - 14, g.Sway * 1.4f, -up - (g.Ripe ? 20 : 25), g.Light, 1.4f);
            var (fx, fy) = (g.Sway * 1.4f, -up - (g.Ripe ? 22f : 27f));
            var petal = onion ? Vg.Col(222, 150, 230) : Vg.Col(255, 240, 250);
            v.Circle(fx, fy, 4.4f, Vg.Darken(petal, 0.24f), L, 1);
            for (var i = 0; i < 13; i++)
            {
                var (s, c) = MathF.SinCos(i * 2.4f);
                var r = 4.2f * MathF.Sqrt((i + 0.5f) / 13);
                v.Star(fx + (c * r), fy + (s * r), 1.7f, i % 2 == 0 ? petal : Vg.Lighten(petal, 0.4f), i);
            }
        }

        if (up > 0)
        {
            if (g.Ripe)
                Produce(v.At(new Vector2(0, -7), 0, 0.84f), g.Id, g.T);
            else
            {
                Skin(v, g.Fruit, 1.2f, new(-6, 2), new(-5, -2), new(-1.6f, -5), new(1.6f, -5), new(5, -2), new(6, 2), new(0, 3));
                v.Curve(-1, -4.6f, -3, -1, -2, 2, Vg.Darken(g.Fruit, 0.2f), 0.9f);
                v.Curve(1, -4.6f, 3, -1, 2, 2, Vg.Darken(g.Fruit, 0.2f), 0.9f);
            }
        }

        Mound(v, 0, 2.4f, 12);
    }

    private static void PineapplePlant(Vg v, Grow g)
    {
        foreach (var i in new[] { 0, 6, 1, 5, 2, 4, 3 })
        {
            var k = i - 3;
            Arch(v, k * 1.2f, 0, k * 6.4f, 17 - (MathF.Abs(k) * 1.6f), (MathF.Abs(k) * 2.4f) + (g.Droop * 9), 2, i % 2 == 0 ? g.Light : g.Leaf);
        }

        if (g.Bloom)
        {
            // Primero sale una piña chiquitita rosa con florecillas.
            Vine(v, 0, -4, 0, -10, 0, -14, g.Light, 2.4f);
            Skin(v, Vg.Col(244, 128, 130), 1.2f, new(-3.6f, -13), new(-4, -18), new(0, -23), new(4, -18), new(3.6f, -13), new(0, -11.6f));
            foreach (var (x, y) in new[] { (-2f, -15f), (2f, -16f), (0f, -19f), (-2.4f, -18.6f), (2f, -13f) })
                v.Circle(x, y, 0.9f, Vg.Col(190, 160, 255), L, 0.5f);
            for (var i = -1; i <= 1; i++)
                Blade(v, 0, -22, 6, (-MathF.PI / 2) + (i * 0.5f), 1.3f, g.Light, 0);
        }
        else if (g.Ripe)
        {
            Vine(v, 0, -2, 0, -6, 0, -10, g.Light, 3);
            Produce(v.At(new Vector2(g.Sway * 0.2f, -21), g.Sway * 0.02f, 0.94f), g.Id, g.T);
        }

        foreach (var s in new[] { -1, 1 })
            Arch(v, s * 1.6f, 1, s * 11, 9, 5 + (g.Droop * 6), 2, s < 0 ? g.Light : g.Leaf);
        Mound(v, 0, 2.2f, 9);
    }

    // ---------------- Arbolitos ----------------

    private static void TreePlant(Vg v, Grow g)
    {
        var cherry = g.Id == "starlight_cherry";
        var bark = cherry ? Vg.Col(154, 100, 96) : Vg.Col(172, 118, 78);
        if (g.Stage == 2)
        {
            // Arbolito joven atado a su tutor.
            Stake(v, 6, 30);
            Vine(v, 0, 1, -1, -14, g.Sway * 0.5f, -28, bark, 2.8f);
            v.Curve(0, -18, 3, -17, 6, -19, Vg.Col(240, 214, 150), 1.6f);
            ScenePainter.Foliage(v, -7, -28 + (g.Droop * 4), 8.6f, g.Leaf, 1, g.T, L);
            ScenePainter.Foliage(v, 7, -30 + (g.Droop * 4), 8.6f, g.Leaf, 2, g.T, L);
            ScenePainter.Foliage(v, 0, -38 + (g.Droop * 4), 10, g.Light, 3, g.T, L);
            Mound(v, 0, 1.8f, 10);
            return;
        }

        Vine(v, -1, -14, -6, -20, -10, -26, bark, 2.4f);
        Vine(v, 1, -14, 6, -20, 10, -26, bark, 2.4f);
        ScenePainter.Bole(v, 24, 3, bark);
        var y0 = g.Droop * 4;
        var crown = cherry && g.Bloom ? Vg.Mix(g.Leaf, Vg.Col(255, 186, 214), 0.86f) : g.Leaf;
        ScenePainter.Foliage(v, -10, -29 + y0, 11, Vg.Darken(crown, 0.04f), 1, g.T, L);
        ScenePainter.Foliage(v, 10, -30 + y0, 11, crown, 2, g.T, L);
        ScenePainter.Foliage(v, 0, -39 + y0, 13, Vg.Lighten(crown, 0.12f), 3, g.T, L);
        Mound(v, 0, 2.4f, 10);
        ReadOnlySpan<(float X, float Y)> at = [(-13f, -26), (12f, -24), (-1.4f, -42), (-3f, -29), (13f, -35), (-11f, -37), (4.6f, -33)];
        for (var i = 0; i < at.Length; i++)
        {
            var (x, y) = (at[i].X + (g.Sway * 0.4f), at[i].Y + y0);
            if (g.Bloom)
            {
                var petal = g.Id switch { "starlight_cherry" => Vg.Col(255, 226, 238), "mirror_apple" => Vg.Col(255, 214, 224), _ => Craft.White };
                MogPainter.Blossom(v, x, y, 2.7f, petal, Craft.Gold, L);
                MogPainter.Blossom(v, x + 5, y - 5, 2, petal, Craft.Gold, L);
            }
            else if (i < 6)
                Hang(v, g, x, y, 0.38f);
        }
    }

    // ---------------- Planta seca ----------------

    private static void Dead(Vg v, CropDef crop, int stage)
    {
        var g = new Grow(crop.Id, Vg.Col(172, 142, 98), Vg.Col(150, 122, 92), 2, 0, 0.5f, 0);
        var w = v.At(new Vector2(-2, 0), 0.3f);
        w.Stretch *= new Vector2(1, 0.72f);
        if (stage <= 1)
            Sprout(w, crop, g);
        else
        {
            w.Scale *= stage == 2 ? 0.62f : 0.8f;
            Shape(w, g);
        }

        // Hojas caídas y una telaraña de tristeza.
        foreach (var (x, y, a) in new[] { (-14f, 2f, 0.4f), (12f, 3f, 2.6f), (5f, 5f, 0.2f) })
            Sprig(v, x, y, 5, a, Vg.Col(180, 132, 84));
    }

    // ---------------- Avisos ----------------

    /// <summary>Un aviso encima de la planta: sed, enferma, muerta, con bichos o lista para cosechar.</summary>
    public static void Status(Vg v, string kind, float t)
    {
        var y = MathF.Sin(t * 3) * 1.5f;
        var rim = kind switch { "water" => Vg.Col(96, 170, 236), "sick" => Vg.Col(170, 112, 190), "dead" => Vg.Col(150, 134, 126), "pests" => Vg.Col(140, 190, 84), _ => Vg.Col(246, 190, 70) };
        v.Tri(-3.4f, y + 7, 3.4f, y + 7, 0, y + 13, L);
        v.Circle(0, y, 9.2f, rim, L, 1.3f);
        v.Tri(-2.2f, y + 7.4f, 2.2f, y + 7.4f, 0, y + 11.2f, rim);
        v.Circle(0, y, 7.6f, Vg.Col(255, 253, 246));
        v.Arc(0, y, 8.4f, 8.4f, 3.5f, 4.7f, Vg.Lighten(rim, 0.6f), 1);
        switch (kind)
        {
            case "water":
                MogPainter.Horn(v, new Vector2(-0.4f, y + 5.4f), new Vector2(-6.4f, y + 4), new Vector2(0, y - 6), new Vector2(6.4f, y + 4), new Vector2(0.4f, y + 5.4f), Vg.Col(96, 178, 244), L, 1.1f);
                v.Curve(-2, y + 1.6f, -2, y + 3.6f, -0.4f, y + 4, Craft.White, 1);
                break;
            case "sick":
            {
                // Hojita con tirita.
                MogPainter.Feather(v, new Vector2(-4.6f, y + 4), new Vector2(4.8f, y - 4.4f), 3.8f, Vg.Col(190, 190, 110), L, 1.1f, Vg.Col(140, 136, 80));
                var b = v.At(new Vector2(0.4f, y + 0.2f), 0.7f);
                Craft.Round(b, -4, -1.5f, 4, 1.5f, 1.3f, Vg.Col(250, 200, 160), L, 0.9f);
                b.Rect(-1.2f, -1.2f, 1.2f, 1.2f, Vg.Col(255, 230, 206));
                v.Circle(3.4f, y + 3.6f, 1.1f, Vg.Col(170, 104, 180));
                break;
            }

            case "dead":
                // Florecita mustia.
                v.Curve(-1, y + 5.4f, -2.6f, y - 3.4f, 1.4f, y - 2.8f, L, 2.4f);
                v.Curve(-1, y + 5.4f, -2.6f, y - 3.4f, 1.4f, y - 2.8f, Vg.Col(170, 142, 96), 1.2f);
                Sprig(v, -1.6f, y + 2.6f, 4.6f, 0.7f, Vg.Col(186, 154, 104));
                MogPainter.Blossom(v, 2.6f, y - 0.8f, 2.3f, Vg.Col(196, 176, 166), Vg.Col(140, 112, 92), L, 0.4f);
                break;
            case "pests":
                Bug(At(v, 0, y + 0.6f, 0.72f), 0, t, 0, 1);
                break;
            default:
                FatStar(v, 0, y, 6, Craft.Gold, MathF.Sin(t * 1.4f) * 0.2f);
                break;
        }
    }
}
