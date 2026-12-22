using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los árboles frutales (10, con sus fases) y el árbol grande de «Sacude el árbol».</summary>
public static partial class GardenPainter
{
    /// <summary>Colores de cada árbol: tronco y copa.</summary>
    private static (uint Bark, uint Leaf) TreeColors(string id) => id switch
    {
        "tree_lemon" => (Vg.Col(182, 128, 82), Vg.Col(134, 200, 92)),
        "tree_apple" => (Vg.Col(164, 110, 74), Vg.Col(104, 180, 92)),
        "tree_orange" => (Vg.Col(172, 116, 74), Vg.Col(86, 166, 90)),
        "tree_plum" => (Vg.Col(146, 104, 84), Vg.Col(124, 172, 96)),
        "tree_cherry" => (Vg.Col(154, 100, 96), Vg.Col(255, 190, 216)),
        "tree_cloud" => (Vg.Col(214, 208, 210), Vg.Col(248, 251, 255)),
        "tree_dragon" => (Vg.Col(140, 78, 68), Vg.Col(238, 108, 66)),
        "tree_moon" => (Vg.Col(122, 112, 158), Vg.Col(96, 108, 196)),
        "tree_shroom" => (Vg.Col(250, 240, 222), Vg.Col(158, 112, 214)),
        "tree_crystal" => (Vg.Col(170, 178, 204), Vg.Col(154, 230, 250)),
        _ => (Vg.Col(172, 118, 78), Vg.Col(104, 180, 92)),
    };

    /// <summary>Hueco de árbol vacío: el hoyo ya cavado, la pala y un cartelito.</summary>
    public static void OrchardEmpty(Vg v, float t)
    {
        var dirt = Vg.Col(142, 98, 70);
        Craft.Shadow(v, 0, 1, 27, 6);
        v.Ellipse(0, 0, 26, 7, Vg.Darken(dirt, 0.24f), Vg.Col(78, 50, 42), 1.2f);
        v.Ellipse(-1, -1.2f, 23, 5.2f, dirt);
        v.Ellipse(-2, -0.4f, 12, 3, Vg.Col(84, 54, 46), Vg.Col(66, 42, 38), 0.9f);
        for (var i = 0; i < 14; i++)
        {
            var (s, c) = MathF.SinCos(i * 2.4f);
            v.Circle(c * 19, -0.6f + (s * 4.6f), 0.8f + (Rnd(i, 601) * 0.7f), i % 2 == 0 ? Vg.Lighten(dirt, 0.26f) : Vg.Darken(dirt, 0.34f));
        }

        ScenePainter.Orb(v, -20, 2.4f, 3.4f, 2.4f, Rock, 1);
        ScenePainter.Orb(v, -15.6f, 4, 2.2f, 1.6f, Rock, 0.9f);
        Shovel(v.At(new Vector2(-8, -14), 0.16f, 0.94f), 0.16f);
        Beam(v, 14, 2, 14, -22, 2.4f, Vg.Col(190, 138, 92));
        Craft.Wood(v, 3.6f, -32, 24.4f, -19, Vg.Col(236, 200, 148), 1.4f, false, 1.2f);
        v.Circle(6, -30, 0.6f, L);
        v.Circle(22, -30, 0.6f, L);
        var sway = MathF.Sin(t * 2) * 0.05f;
        Vine(v, 14, -20.4f, 14, -23, 14, -25, Vg.Col(150, 108, 70), 1.2f);
        Sprig(v, 14, -24.6f, 5.4f, -0.6f + sway, Vg.Col(124, 192, 100));
        Sprig(v, 14, -24.6f, 5.4f, -2.54f + sway, Vg.Col(150, 212, 118));
        Tuft(v, 24, 2.6f, 0.7f, t, 2);
        Tuft(v, -25, 2, 0.7f, t, 5, GrassLight);
    }

    /// <summary>
    /// Árbol frutal con la base en el origen. <paramref name="growth"/>: de 0 (recién plantado) a 1 (crecido).
    /// <paramref name="fruit"/>: frutas que se ven colgando (las tandas listas).
    /// </summary>
    public static void FruitTree(Vg v, string id, float growth, int fruit, float t)
    {
        var def = GardenCatalog.Tree(id);
        var (bark, leaf) = TreeColors(id);
        var sway = MathF.Sin(t * 1.3f) * 1.2f;
        if (growth < 0.3f)
        {
            Sapling(v, id, growth / 0.3f, bark, leaf, t);
            return;
        }

        var grown = Math.Clamp((growth - 0.3f) / 0.7f, 0, 1);
        var w = v;
        w.Scale *= 0.45f + (0.55f * grown);
        Craft.Shadow(w, 0, 1, 27, 6);
        switch (id)
        {
            case "tree_shroom":
                ShroomTree(w, bark, leaf, sway, grown, t);
                break;
            case "tree_crystal":
                CrystalTree(w, bark, leaf, grown, t);
                break;
            case "tree_cloud":
                CloudTree(w, bark, sway, grown, t);
                break;
            default:
                LeafyTree(w, id, bark, leaf, sway, grown, t);
                break;
        }

        // Pie del árbol: hierba, piedrecitas y flores.
        Tuft(w, -15, 3, 1, t, 1);
        Tuft(w, 15, 3.4f, 0.9f, t, 4, GrassLight);
        Tuft(w, -4, 4.4f, 0.7f, t, 6, GrassLight);
        if (grown > 0.4f)
        {
            MogPainter.Blossom(w, 21, 0.4f, 2.7f, Vg.Lighten(leaf, 0.5f), Craft.Gold, L);
            MogPainter.Blossom(w, -21, 1.6f, 2.4f, Craft.White, Craft.Gold, L);
        }

        // Frutas colgando cuando hay tandas listas.
        if (def == null || growth < 1 || fruit <= 0)
            return;
        ReadOnlySpan<Vector2> spots = stackalloc Vector2[] { new(-22, -70), new(18, -72), new(-4, -94), new(26, -90), new(-27, -90), new(2, -66) };
        var n = Math.Min(spots.Length, fruit * 2);
        for (var i = 0; i < n; i++)
        {
            var p = spots[i];
            Produce(w.At(new Vector2(p.X + (sway * 0.6f), p.Y + (MathF.Sin((t * 2) + i) * 0.8f)), MathF.Sin((t * 1.4f) + i) * 0.08f, 0.52f), def.Fruit, t);
        }
    }

    /// <summary>Arbolito recién plantado: una ramita atada a su tutor que va echando hojas.</summary>
    private static void Sapling(Vg v, string id, float k, uint bark, uint leaf, float t)
    {
        var sway = MathF.Sin(t * 2) * 0.6f;
        var h = 12 + (k * 20);
        Craft.Shadow(v, 0, 1, 14, 3.4f);
        Mound(v, 0, 1, 14);
        if (k > 0.25f)
        {
            Beam(v, 7, 2, 7, -h * 0.94f, 2, Vg.Col(214, 166, 112));
            v.Curve(0, -h * 0.6f, 3.4f, (-h * 0.6f) + 1.6f, 7, -h * 0.62f, L, 2.6f);
            v.Curve(0, -h * 0.6f, 3.4f, (-h * 0.6f) + 1.6f, 7, -h * 0.62f, Vg.Col(236, 98, 92), 1.4f);
        }

        if (id == "tree_shroom")
        {
            Shroom(v, 0, 1, h * 0.62f, 6 + (k * 6), leaf, 1, true);
            Shroom(v, -8, 2, 4, 3.4f, Vg.Lighten(leaf, 0.2f), 0, false);
            return;
        }

        if (id == "tree_crystal")
        {
            Shard(v, -4, 1, h * 0.5f, -0.4f, Vg.Col(178, 184, 255));
            Shard(v, 4, 1, h * 0.44f, 0.44f, leaf);
            Shard(v, 0, 1, h, 0, Vg.Lighten(leaf, 0.16f));
            Glint(v, 5, -h, 1 + (Twinkle(t, 0) * 2), Craft.White);
            return;
        }

        Vine(v, 0, 1, -1.4f, -h * 0.5f, sway, -h, bark, 1.8f + (k * 0.8f));
        var n = 3 + (int)(k * 5);
        for (var i = 0; i < n; i++)
        {
            var f = 1 - (i / (n + 1f));
            var s = i % 2 == 0 ? 1 : -1;
            if (id == "tree_cloud")
            {
                var (x, y) = (s * (4 + (f * 2)), (-h * f) - 1);
                Craft.Cloud(v, new Vector3[] { new(x - 1.6f, y, 2), new(x + 1.6f, y, 2), new(x, y - 1.2f, 2.4f) }, leaf, Vg.Col(206, 224, 246), L);
                continue;
            }

            Sprig(v, sway * f, -h * f, 8 + (k * 3), (s > 0 ? -0.5f : -2.64f) + (sway * 0.04f), i % 3 == 0 ? Vg.Lighten(leaf, 0.18f) : leaf);
        }

        Sprig(v, sway, -h + 1, 8 + (k * 3), -1.57f + (sway * 0.05f), Vg.Lighten(leaf, 0.14f));
    }

    private static void Limb(Vg v, float x0, float y0, float cx, float cy, float x1, float y1, float w, uint bark)
    {
        v.Curve(x0, y0, cx, cy, x1, y1, L, w + 2.4f);
        v.Curve(x0, y0, cx, cy, x1, y1, bark, w);
        v.Curve(x0 - (w * 0.2f), y0, cx - (w * 0.2f), cy, x1 - (w * 0.2f), y1, Vg.Lighten(bark, 0.24f), w * 0.24f);
    }

    /// <summary>Los de copa de hojas: limonero, manzano, naranjo, ciruelo, cerezo, árbol dragón y árbol lunar.</summary>
    private static void LeafyTree(Vg v, string id, uint bark, uint leaf, float sway, float grown, float t)
    {
        Limb(v, -3, -44, -8, -58, -20, -70, 5, bark);
        Limb(v, 3, -46, 8, -58, 20, -70, 5, bark);
        Limb(v, 0, -48, 1, -60, 0, -80, 5, bark);
        ScenePainter.Bole(v, 56, 7, bark);
        if (id == "tree_dragon")
        {
            // Escamas en el tronco.
            for (var i = 0; i < 8; i++)
                v.Curve(-4 + (i % 2 * 5), -12 - (i * 4.4f), -2 + (i % 2 * 5), -9 - (i * 4.4f), 0.6f + (i % 2 * 5), -12 - (i * 4.4f), Vg.Darken(bark, 0.34f), 1.1f);
        }

        // Copa de atrás hacia delante, más clara arriba.
        var s = sway * 0.4f;
        ScenePainter.Foliage(v, -23 + s, -72, 19, Vg.Darken(leaf, 0.1f), 1, t, L);
        ScenePainter.Foliage(v, 23 + s, -74, 19, Vg.Darken(leaf, 0.06f), 2, t, L);
        ScenePainter.Foliage(v, 0 + s, -72, 18, Vg.Darken(leaf, 0.08f), 5, t, L);
        ScenePainter.Foliage(v, -14 + sway, -90, 20, leaf, 3, t, L);
        ScenePainter.Foliage(v, 15 + sway, -91, 20, leaf, 4, t, L);
        ScenePainter.Foliage(v, 0 + sway, -101, 19, Vg.Lighten(leaf, 0.12f), 6, t, L);
        ReadOnlySpan<Vector2> at = [new(-30, -78), new(-18, -98), new(-6, -80), new(8, -108), new(20, -84), new(31, -80), new(4, -92), new(-12, -66), new(27, -98), new(12, -68), new(-26, -90)];
        switch (id)
        {
            case "tree_dragon":
                // Llamitas en las puntas y brasas que suben.
                foreach (var (x, y, h) in new[] { (-24f, -88f, 12f), (0f, -115f, 15f), (25f, -90f, 12f), (-12f, -104f, 10f), (14f, -106f, 10f) })
                    Craft.Flame(v, x + sway, y, 4, h + (MathF.Sin((t * 8) + x) * 1.6f), t, x);
                foreach (var side in new[] { -1, 1 })
                    MogPainter.Horn(v, new Vector2((side * 9) + sway, -112), new Vector2((side * 16) + sway, -118), new Vector2((side * 20) + sway, -129), new Vector2((side * 10) + sway, -124), new Vector2((side * 4) + sway, -115), Vg.Col(255, 226, 176), L, 1.4f);
                for (var i = 0; i < 6; i++)
                {
                    var k = ((t * 0.3f) + (i / 6f)) % 1;
                    v.Circle(-26 + (i * 10) + (MathF.Sin((t * 2) + i) * 3), -84 - (k * 42), 1.5f * (1 - k), Vg.Col(255, 190, 90, (int)(255 * (1 - k))));
                }

                break;
            case "tree_moon":
                foreach (var p in at)
                    v.Star(p.X + sway, p.Y, 1.8f + (Twinkle(t, p.X) * 1.2f), Vg.Col(255, 248, 200), p.X);
                // Media luna colgada de una rama.
                var m = v.At(new Vector2(37 + sway, -72), MathF.Sin(t * 1.2f) * 0.1f);
                m.Line(0, -10, 0, -2, L, 1.2f);
                m.Circle(0, 5, 9, Vg.Col(255, 246, 190, 60));
                Crescent(m, 0, 5, 7, Vg.Col(255, 238, 160));
                break;
            case "tree_cherry":
                for (var i = 0; i < at.Length; i++)
                    MogPainter.Blossom(v, at[i].X + sway, at[i].Y, i % 2 == 0 ? 3.6f : 2.8f, i % 3 == 0 ? Craft.White : Vg.Col(255, 222, 236), Vg.Col(240, 120, 160), L, i);
                for (var i = 0; i < 6; i++)
                {
                    var k = ((t * 0.16f) + (i / 6f)) % 1;
                    var p = v.At(new Vector2(-28 + (i * 11) + (MathF.Sin((t * 1.4f) + i) * 6), -70 + (k * 70)), (t * 1.6f) + i);
                    p.Ellipse(0, 0, 2.2f, 1.3f, Vg.Col(255, 206, 226, (int)(255 * MathF.Min(1, (1 - k) * 3))));
                }

                break;
            default:
                if (grown is > 0.5f and < 1)
                {
                    // En flor justo antes de dar la primera fruta.
                    var petal = id switch { "tree_apple" => Vg.Col(255, 216, 226), "tree_plum" => Vg.Col(240, 206, 255), _ => Craft.White };
                    for (var i = 0; i < at.Length; i++)
                        MogPainter.Blossom(v, at[i].X + sway, at[i].Y, i % 2 == 0 ? 3.6f : 2.8f, petal, Craft.Gold, L, i);
                }

                if (id == "tree_apple" && grown >= 1)
                {
                    // Nido con un pajarito en la rama.
                    v.Ellipse(-33 + s, -62, 7, 3.4f, Vg.Col(190, 140, 90), L, 1.2f);
                    v.Circle(-33 + s, -67.4f, 3.8f, Vg.Col(120, 184, 236), L, 1.1f);
                    v.Tri(-37 + s, -68, -37 + s, -66, -40 + s, -66.8f, Vg.Col(255, 186, 80), L, 0.8f);
                    v.Circle(-34.4f + s, -68.2f, 0.8f, L);
                    v.Ellipse(-33 + s, -61.4f, 7.4f, 3, Vg.Col(212, 164, 110), L, 1.2f);
                    for (var i = -2; i <= 2; i++)
                        v.Line(-33 + s + (i * 2.6f), -62.8f, -34 + s + (i * 2.6f), -60, Vg.Col(150, 104, 66), 0.8f);
                }
                else if (id == "tree_plum")
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var a = (t * (0.7f + (i * 0.16f))) + (i * 1.6f);
                        var (x, y) = (MathF.Cos(a) * 40, -84 + (MathF.Sin(a * 1.3f) * 22));
                        v.Circle(x, y, 4, Vg.Col(255, 206, 255, 90));
                        v.Circle(x, y, 1.7f, Craft.White);
                    }
                }

                break;
        }
    }

    /// <summary>Media luna abierta hacia la derecha.</summary>
    internal static void Crescent(Vg v, float x, float y, float r, uint col)
    {
        Span<Vector2> p = stackalloc Vector2[24];
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos(0.9f + (i * (MathF.Tau - 1.8f) / 11));
            p[i] = new Vector2(x + (c * r), y + (s * r));
            var (s2, c2) = MathF.SinCos(-1.45f - (i * (MathF.Tau - 2.9f) / 11));
            p[12 + i] = new Vector2(x + (r * 0.5f) + (c2 * r * 0.78f), y + (s2 * r * 0.78f));
        }

        v.Fan(new Vector2(x - (r * 0.62f), y), p, col, L, MathF.Max(0.9f, r * 0.18f));
        v.Arc(x, y, r * 0.8f, r * 0.8f, 2.6f, 4.2f, Vg.Lighten(col, 0.7f), r * 0.12f);
    }

    private static void CloudTree(Vg v, uint bark, float sway, float grown, float t)
    {
        Limb(v, -3, -44, -8, -58, -20, -68, 5, bark);
        Limb(v, 3, -46, 8, -58, 20, -68, 5, bark);
        ScenePainter.Bole(v, 58, 7, bark);
        var up = MathF.Sin(t * 1.1f) * 1.4f;
        Craft.Cloud(v, new Vector3[] { new(-26 + sway, -72 + up, 14), new(26 + sway, -73 + up, 14), new(-15 + sway, -90 + up, 17), new(16 + sway, -91 + up, 17), new(0 + sway, -101 + up, 17), new(0 + sway, -76 + up, 19), new(-34 + sway, -67 + up, 8), new(35 + sway, -68 + up, 8) }, Craft.White, Vg.Col(208, 224, 246), L);
        foreach (var (x, y, r) in new[] { (-14f, -96f, 7f), (12f, -98f, 6f), (-24f, -76f, 5f), (22f, -80f, 5f) })
            v.Arc(x + sway, y + up, r, r * 0.8f, 3.4f, 5.4f, Vg.Col(196, 216, 242), 1.4f);

        // Arcoíris pequeño que sale de la copa, y carita dormida.
        for (var i = 0; i < 5; i++)
            v.Arc(27 + sway, -86 + up, 21 - (i * 1.8f), 21 - (i * 1.8f), 4.2f, 5.9f, Vg.Hsv(i * 0.17f, 0.36f, 1), 2);
        foreach (var s in new[] { -1, 1 })
        {
            v.Arc((s * 6) + sway, -84 + up, 2.6f, 2, 0.2f, 2.9f, L, 1.4f);
            v.Ellipse((s * 11) + sway, -80 + up, 3, 1.7f, Vg.Col(255, 190, 206));
        }

        v.Arc(sway, -81 + up, 1.8f, 1.4f, 0.2f, 2.9f, L, 1.3f);
        if (grown < 0.6f)
            return;
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.4f) + (i * 0.25f)) % 1;
            v.Ellipse(-22 + (i * 14), -56 + (k * 48), 1, 2.2f, Vg.Col(140, 200, 250, (int)(230 * MathF.Min(1, (1 - k) * 3))));
        }
    }

    private static void ShroomTree(Vg v, uint stem, uint cap, float sway, float grown, float t)
    {
        var glow = 0.5f + (0.5f * MathF.Sin(t * 2));
        v.Circle(sway, -72, 50, Vg.Col(214, 180, 255, (int)(18 + (18 * glow))));
        Skin(v, stem, 1.8f, new(-14, 2), new(-9, -20), new(-7, -44), new(-8, -62), new(8, -62), new(7, -44), new(9, -20), new(14, 2), new(0, 4));
        v.Curve(-6, -6, -4, -26, -5, -40, Vg.Darken(stem, 0.14f), 1.2f);
        v.Curve(5, -8, 3, -30, 4.4f, -44, Vg.Darken(stem, 0.14f), 1.2f);

        // Puertecita y ventana: aquí podría vivir alguien.
        Door(v, 0, 1, 9, 15, Vg.Col(206, 142, 96));
        v.Circle(0, -29, 4, Vg.Col(255, 230, 140), L, 1.3f);
        v.Line(0, -33, 0, -25, L, 1);
        v.Line(-4, -29, 4, -29, L, 1);

        // Volante bajo el sombrero, laminillas y sombrero de estrellas.
        MogPainter.Horn(v, new Vector2(-9, -52), new Vector2(-15, -47), new Vector2(0, -42), new Vector2(15, -47), new Vector2(9, -52), Vg.Lighten(stem, 0.4f), L, 1.2f);
        v.Ellipse(sway, -60, 42, 9, Vg.Lighten(cap, 0.66f), L, 1.6f);
        for (var i = -9; i <= 9; i++)
            v.Line(sway + (i * 1.2f), -63, sway + (i * 4.2f), -60 + (7 * MathF.Sqrt(MathF.Max(0, 1 - (i * i / 92f)))), Vg.Lighten(cap, 0.36f), 0.9f);
        Span<Vector2> top = stackalloc Vector2[23];
        for (var i = 0; i < 23; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI + (i * MathF.PI / 22));
            top[i] = new Vector2(sway + (c * 42), -60 + (s * 40));
        }

        MogPainter.Solid(v, new Vector2(sway, -76), top, cap, Vg.Darken(cap, 0.22f), L, 1.8f, 0.92f, -1.4f, -0.6f);
        foreach (var (x, y, r) in new[] { (-24f, -72f, 5.4f), (-6f, -88f, 6.4f), (16f, -78f, 5.6f), (30f, -67f, 3.6f), (4f, -68f, 3.6f), (-14f, -64f, 2.8f) })
            v.Star(x + sway, y, r + (Twinkle(t, x) * 0.6f), Vg.Col(255, 244, 180), x);
        v.Curve(-34 + sway, -70, -30 + sway, -86, -14 + sway, -94, Vg.Lighten(cap, 0.6f), 2.4f);
        if (grown > 0.4f)
        {
            Shroom(v, -19, 3, 8, 7, Vg.Lighten(cap, 0.2f), 0, false);
            Shroom(v, 20, 3.4f, 6, 5.6f, Vg.Col(255, 170, 196), 0, false);
        }

        for (var i = 0; i < 6; i++)
        {
            var k = ((t * 0.2f) + (i / 6f)) % 1;
            v.Circle(-32 + (i * 13) + (MathF.Sin((t * 1.6f) + i) * 4), -52 + (k * 40), 1.3f, Vg.Col(255, 244, 190, (int)(255 * MathF.Sin(k * MathF.PI))));
        }
    }

    private static void CrystalTree(Vg v, uint bark, uint leaf, float grown, float t)
    {
        var glow = 0.5f + (0.5f * MathF.Sin(t * 2));
        v.Circle(0, -82, 44, Vg.WithAlpha(leaf, 0.08f + (0.1f * glow)));
        Limb(v, -3, -40, -8, -52, -20, -62, 5, bark);
        Limb(v, 3, -42, 8, -52, 20, -62, 5, bark);
        ScenePainter.Bole(v, 56, 7, bark);
        v.Outline(new Vector2[] { new(-2, -8), new(1, -18), new(-2, -28), new(2, -40) }, Vg.Lighten(leaf, 0.3f), 1.4f, false);
        var lilac = Vg.Col(188, 180, 255);
        foreach (var (x, y, h, a, c) in new[]
        {
            (-20f, -60f, 34f, -1.1f, lilac), (20f, -60f, 34f, 1.1f, leaf), (-16f, -62f, 42f, -0.72f, leaf), (16f, -62f, 42f, 0.72f, lilac),
            (-9f, -60f, 50f, -0.38f, Vg.Lighten(leaf, 0.12f)), (9f, -60f, 50f, 0.38f, Vg.Lighten(leaf, 0.12f)), (0f, -58f, 60f, 0f, leaf),
            (-13f, -56f, 24f, -0.9f, Vg.Lighten(lilac, 0.2f)), (13f, -56f, 24f, 0.9f, Vg.Lighten(leaf, 0.26f)), (-5f, -54f, 28f, -0.24f, Vg.Lighten(lilac, 0.16f)), (6f, -54f, 26f, 0.28f, Vg.Lighten(leaf, 0.3f)),
        })
            Shard(v, x, y, h, a, c);
        if (grown > 0.4f)
        {
            Shard(v, -18, 2, 11, -0.4f, lilac);
            Shard(v, 19, 2, 13, 0.36f, leaf);
            Shard(v, -13, 2.6f, 7, 0.2f, Vg.Lighten(leaf, 0.2f));
        }

        foreach (var (x, y, s) in new[] { (-30f, -92f, 0f), (10f, -112f, 1.4f), (34f, -84f, 2.8f), (-8f, -78f, 4f), (18f, -70f, 5f) })
            Glint(v, x, y, 1.4f + (Twinkle(t, s) * 3.4f), Craft.White);
    }

    /// <summary>Icono de un árbol frutal (crecido y con fruta) en un recuadro.</summary>
    public static void TreeIcon(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float t)
    {
        var size = max - min;
        dl.PushClipRect(min, max, true);
        IconGround(new Vg(dl, new Vector2(min.X + (size.X / 2), max.Y - (size.Y * 0.1f)), size.Y / 80f));
        FruitTree(new Vg(dl, new Vector2(min.X + (size.X / 2), max.Y - (size.Y * 0.08f)), size.Y / 138f), id, 1, 2, t);
        dl.PopClipRect();
        dl.AddRect(min, max, Vg.Col(0, 0, 0, 120), 3, ImDrawFlags.None, 1);
    }

    // ---------------- Sacude el árbol ----------------

    /// <summary>Fruta podrida con gusanito (no hay que cogerla).</summary>
    public static void RottenFruit(Vg v, float t)
    {
        var col = Vg.Col(168, 140, 86);
        foreach (var i in new[] { -1, 0, 1 })
        {
            var k = ((t * 0.7f) + (i * 0.33f) + 1) % 1;
            v.Curve(i * 6, -9 - (k * 6), (i * 6) + 2, -11 - (k * 6), (i * 6) - 1, -14 - (k * 6), Vg.Col(164, 190, 96, (int)(200 * MathF.Sin(k * MathF.PI))), 1.4f);
        }

        Skin(v, col, 1.4f, new(0, -5), new(5, -7), new(10.6f, -3), new(10, 4), new(5, 10.6f), new(-1, 9.6f), new(-7, 10.6f), new(-11, 3), new(-10, -3.6f), new(-5, -7));
        foreach (var (x, y, r) in new[] { (-4f, 4.6f, 3.2f), (4.6f, 6f, 1.8f), (-6.4f, -2f, 1.6f) })
        {
            v.Ellipse(x, y, r, r * 0.86f, Vg.Darken(col, 0.34f), Vg.Darken(col, 0.5f), 0.7f);
            v.Circle(x - (r * 0.3f), y - (r * 0.3f), r * 0.3f, Vg.Col(190, 206, 120));
        }

        v.Curve(0, -5, -0.4f, -8, 1.6f, -10, L, 2.4f);
        v.Curve(0, -5, -0.4f, -8, 1.6f, -10, Vg.Col(130, 94, 62), 1.2f);
        Sprig(v, 0.4f, -8, 6.4f, 0.4f, Vg.Col(176, 144, 80));

        // Agujero con el gusanito saludando.
        var wig = MathF.Sin(t * 6) * 1.5f;
        var pink = Vg.Col(248, 164, 172);
        v.Ellipse(4, 0, 2.8f, 2.2f, Vg.Darken(col, 0.56f), L, 0.8f);
        v.Curve(4, 0, 7 + wig, -5, 10.6f + (wig * 0.4f), -5.4f, L, 4.6f);
        v.Curve(4, 0, 7 + wig, -5, 10.6f + (wig * 0.4f), -5.4f, pink, 3);
        v.Circle(10.8f + (wig * 0.4f), -5.8f, 2.5f, pink, L, 1);
        v.Circle(10.2f + (wig * 0.4f), -6.4f, 0.5f, L);
        v.Circle(12 + (wig * 0.4f), -6.2f, 0.5f, L);
        v.Arc(11 + (wig * 0.4f), -5.2f, 0.8f, 0.6f, 0.2f, 2.9f, L, 0.7f);
    }
}
