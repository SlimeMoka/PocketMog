using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Los dibujos de la pestaña Diarias: uno por tarea y uno por tipo de contenido. Caben en un cuadro de -16 a 16.</summary>
public static class DailyPainter
{
    private static readonly Dictionary<string, (float K, Vector2 Mid)> Fits = new();
    private static readonly uint L = Craft.L;
    private static readonly uint Stone = Vg.Col(166, 168, 184);

    public static void Task(Vg v, string id, float t) => Fitted(v, id, t);

    public static void Duty(Vg v, DutyKind kind, float t) => Fitted(v, "duty." + kind, t);

    /// <summary>Dibuja y encaja en el cuadro, mida lo que mida (la primera vez se mide y se recuerda).</summary>
    private static unsafe void Fitted(Vg v, string id, float t)
    {
        const float box = 30;
        if (Fits.TryGetValue(id, out var fit))
        {
            Picture(v.At(-fit.Mid * fit.K, 0, fit.K), id, t);
            return;
        }

        using var whole = Vg.Whole();
        var dl = v.Dl;
        var from = dl.VtxBuffer.Size;
        Picture(v, id, t);
        var p = (ImDrawVert*)dl.VtxBuffer.Data;
        var (min, max) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            if ((p[i].Col >> 24) < 60 || !float.IsFinite(p[i].Pos.X + p[i].Pos.Y))
                continue;
            min = Vector2.Min(min, p[i].Pos);
            max = Vector2.Max(max, p[i].Pos);
        }

        if (max.X <= min.X || max.Y <= min.Y)
            return;
        var size = (max - min) / v.Scale;
        var mid = (((min + max) / 2) - v.Origin) / v.Scale;
        var k = box / Math.Max(size.X, size.Y);
        Fits[id] = (k, mid);
        for (var i = from; i < dl.VtxBuffer.Size; i++)
            p[i].Pos = v.Origin + ((p[i].Pos - v.Origin - (mid * v.Scale)) * k);
    }

    private static void Picture(Vg v, string id, float t)
    {
        switch (id)
        {
            case "feed":
                ItemPainter.Food(v, "food_pomcake", t);
                break;
            case "play":
                ItemPainter.Toy(v, "toy_ball", t);
                break;
            case "clean":
                ItemPainter.Toy(v, "toy_duck", t);
                break;
            case "pet":
                Heart(v, t);
                break;
            case "minigame":
                Gamepad(v, t);
                break;
            case "duty" or "dungeon" or "duty.Dungeon" or "duty.Other":
                Gate(v, Stone, Vg.Col(255, 190, 90), false, t);
                break;
            case "duty.DeepDungeon":
                Gate(v, Vg.Col(140, 118, 176), Vg.Col(120, 230, 220), true, t);
                break;
            case "trial" or "duty.Trial":
                Primal(v, Vg.Col(255, 142, 64), false, t);
                break;
            case "duty.TrialExtreme":
                Primal(v, Vg.Col(226, 60, 74), true, t);
                break;
            case "raid" or "duty.Raid":
                Crossed(v, Vg.Col(90, 140, 220));
                break;
            case "duty.Savage":
                Skull(v, t);
                break;
            case "duty.Ultimate":
                foreach (var s in stackalloc[] { -1f, 1f })
                {
                    for (var i = 0; i < 4; i++)
                        MogPainter.Feather(v, new Vector2(s * 7, 5), new Vector2(s * (23 - (i * 1.4f)), -11 + (i * 7)), 3.2f, i % 2 == 0 ? Craft.White : Vg.Col(226, 232, 250), L, 1.2f, Vg.Col(196, 206, 236));
                }

                TreasurePainter.Draw(v, "tr_crown", t);
                break;
            case "duty.Guildhest":
                TreasurePainter.Draw(v, "tr_knightcrest", t);
                break;
            case "water":
                GardenPainter.WateringCan(v, 0.1f);
                break;
            case "harvest":
                GardenPainter.Produce(v.At(new Vector2(-5, -9), -0.2f, 0.62f), "carrot", t);
                GardenPainter.Produce(v.At(new Vector2(6, -9), 0.2f, 0.62f), "tomato", t);
                GardenPainter.Basket(v);
                break;
            case "plant":
                GardenPainter.SeedPacket(v, GardenCatalog.Crops[0].Id, t);
                break;
            case "playtime":
                TreasurePainter.Draw(v, "tr_sandglass", t);
                break;
            case "dailyquest":
                Quest(v, t);
                break;
            case "frontline":
                Flags(v, t);
                break;
            case "fish":
                FishPainter.Draw(v, LakeCatalog.Fish[4], t);
                break;
            case "hunt":
                TacklePainter.NetIcon(v, NetCatalog.All[^1].Id, t);
                break;
            case "adv_trip":
                TreasurePainter.Draw(v, "tr_treasuremap", t);
                break;
            case "adv_wins":
                AdventureGear.Icon(v, new GearItem { Base = "sword", Slot = GearSlot.Weapon, Role = Role.Tank, Rarity = Rarity.Common }, t);
                break;
            case "adv_answer":
                Question(v, t);
                break;
            default:
                v.Star(0, 0, 13, L);
                v.Star(0, 0, 11, Craft.Gold);
                break;
        }
    }

    /// <summary>El premio de terminarlas todas: un cofre que se abre cuando ya están hechas.</summary>
    public static void Chest(Vg v, bool open, float t)
    {
        var wood = Vg.Col(196, 116, 66);
        if (open)
        {
            v.Fan(new Vector2(0, -9), new Vector2[] { new(-13, -4), new(-11, -14), new(0, -16.4f), new(11, -14), new(13, -4) }, Vg.Darken(wood, 0.34f), L, 1.5f);
            v.Curve(-10, -6, 0, -12, 10, -6, Craft.Gold, 1.6f);
            v.Ellipse(0, -2.4f, 11, 4, Vg.Col(255, 222, 110), L, 1);
            for (var i = 0; i < 5; i++)
                ItemPainter.GoldNut(v.At(new Vector2(-8 + (i * 4), -4.4f + (i % 2 * 1.6f)), (i - 2) * 0.2f, 0.34f), t);
        }
        else
        {
            v.Fan(new Vector2(0, -4), Craft.Soft(new(-13.6f, 0), new(-13, -8), new(-7, -12), new(0, -12.8f), new(7, -12), new(13, -8), new(13.6f, 0)), wood, L, 1.5f);
            v.Curve(-10.6f, -7, -5, -10.6f, 3, -10.8f, Vg.Lighten(wood, 0.4f), 1.5f);
        }

        Craft.Wood(v, -13, -1, 13, 12, wood);
        foreach (var x in stackalloc[] { -9.4f, 9.4f })
        {
            v.Rect(x - 1.7f, open ? -1 : -10.6f, x + 1.7f, 12, Craft.Gold, L, 0.9f);
            v.Circle(x, 9.6f, 0.8f, Vg.Darken(Craft.Gold, 0.4f));
        }

        v.Rect(-13.6f, -2, 13.6f, 1, Craft.Gold, L, 1.1f);
        Craft.Round(v, -3.4f, -3, 3.4f, 5, 1.6f, Vg.Lighten(Craft.Gold, 0.2f), L, 1.2f);
        v.Heart(0, 1, 1.9f, Vg.Col(222, 62, 92));
        if (open)
            v.Star(9, -13, 3 + MathF.Sin(t * 3), Craft.White, 0.3f);
    }

    /// <summary>Marca verde de «hecho».</summary>
    public static void Check(Vg v)
    {
        v.Circle(0, 0, 6.6f, Vg.Col(76, 168, 84), L, 1.5f);
        v.Circle(-0.6f, -0.8f, 5, Vg.Col(112, 206, 112));
        v.Outline(new Vector2[] { new(-3, 0.2f), new(-0.9f, 2.6f), new(3.2f, -2.4f) }, L, 3.6f, false);
        v.Outline(new Vector2[] { new(-3, 0.2f), new(-0.9f, 2.6f), new(3.2f, -2.4f) }, Craft.White, 2, false);
    }

    private static void Heart(Vg v, float t)
    {
        var k = 1 + (MathF.Sin(t * 3) * 0.03f);
        var h = v.At(new Vector2(0, -3), 0, k);
        h.Heart(0, 0, 13.6f, L);
        h.Heart(0, 0, 12, Vg.Col(214, 62, 106));
        h.Heart(-0.6f, -0.8f, 10.4f, Vg.Col(248, 110, 148));
        h.At(new Vector2(-5.4f, -4.6f), -0.6f).Ellipse(0, 0, 2.7f, 1.6f, Craft.White);

        // La manita que acaricia.
        var fur = Vg.Col(255, 246, 232);
        v.Ellipse(6, 9, 7.4f, 5.6f, fur, L, 1.5f);
        foreach (var (x, y) in stackalloc[] { (0.6f, 5.6f), (4.4f, 3.4f), (8.6f, 3.6f) })
            v.Circle(x, y, 2.7f, fur, L, 1.3f);
        v.Ellipse(6, 8.6f, 5.6f, 4, fur);
        v.Ellipse(6, 10, 2.6f, 2, Vg.Col(250, 164, 178));
    }

    private static void Gamepad(Vg v, float t)
    {
        var col = Vg.Col(140, 116, 214);
        MogPainter.Solid(v, Vector2.Zero, Craft.Soft(new(-9, -7), new(0, -6), new(9, -7), new(14.6f, -1), new(15, 8), new(10.6f, 9.6f), new(6, 4.6f), new(-6, 4.6f), new(-10.6f, 9.6f), new(-15, 8), new(-14.6f, -1)), col, Vg.Darken(col, 0.22f), L, 1.6f, 0.88f);
        v.Curve(-11, -3, -8, -5.6f, -3, -5, Vg.Lighten(col, 0.6f), 1.4f);
        foreach (var (w, h) in stackalloc[] { (3.8f, 1.4f), (1.4f, 3.8f) })
            v.Rect(-7.6f - w, -0.4f - h, -7.6f + w, -0.4f + h, L);
        v.Rect(-10.4f, -1.2f, -4.8f, 0.4f, Craft.White);
        v.Rect(-8.4f, -3.2f, -6.8f, 2.4f, Craft.White);
        var on = (int)(t * 2) % 4;
        for (var i = 0; i < 4; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.PI / 2);
            var b = i switch { 0 => Vg.Col(240, 96, 110), 1 => Vg.Col(110, 210, 130), 2 => Vg.Col(98, 176, 246), _ => Vg.Col(252, 206, 92) };
            v.Circle(7.6f + (c * 3.1f), -0.4f + (s * 3.1f), 1.9f, i == on ? Vg.Lighten(b, 0.5f) : b, L, 0.9f);
        }

        v.Circle(0, -8.6f, 2.8f, Vg.Col(226, 74, 92), L, 1.2f);
        v.Circle(-0.8f, -9.4f, 0.9f, Craft.White);
    }

    /// <summary>Puerta de mazmorra entre dos torres; profunda, con escaleras que bajan.</summary>
    private static void Gate(Vg v, uint stone, uint light, bool deep, float t)
    {
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            Craft.Block(v, (s * 11) - 4, -10, (s * 11) + 4, 14, 1, Vg.Darken(stone, 0.08f));
            for (var i = -1; i <= 1; i++)
                v.Rect((s * 11) + (i * 3.2f) - 1.2f, -14, (s * 11) + (i * 3.2f) + 1.2f, -10, stone, L, 1);
            Craft.Flame(v, s * 11, -2, 2.6f, 6 + MathF.Sin((t * 6) + s), t, s);
            v.Rect((s * 11) - 2, -2.2f, (s * 11) + 2, -0.6f, Vg.Col(96, 70, 60), L, 0.8f);
        }

        Craft.Block(v, -8, -8, 8, 14, 1, stone);
        v.Line(-7, -4, -3, -4, Vg.Darken(stone, 0.3f), 0.9f);
        v.Line(3, -5.4f, 7, -5.4f, Vg.Darken(stone, 0.3f), 0.9f);
        v.Fan(new Vector2(0, 6), new Vector2[] { new(-6, 14), new(-6, 2), new(-4, -2), new(0, -3.8f), new(4, -2), new(6, 2), new(6, 14) }, Vg.Col(48, 34, 56), L, 1.4f);
        if (deep)
        {
            for (var i = 0; i < 4; i++)
                v.Rect(-5 + (i * 1), 11 - (i * 3), 5 - (i * 1), 13.4f - (i * 3), Vg.Darken(stone, 0.05f + (i * 0.14f)), L, 0.8f);
            v.Circle(0, 0, 2 + (MathF.Sin(t * 2) * 0.4f), light);
        }
        else
        {
            for (var i = -1; i <= 1; i++)
                v.Line(i * 3, i == 0 ? -3 : -1.6f, i * 3, 13.4f, Vg.Col(196, 160, 110), 1.4f);
            v.Line(-5.4f, 4, 5.4f, 4, Vg.Col(196, 160, 110), 1.4f);
            v.Line(-5.4f, 9, 5.4f, 9, Vg.Col(196, 160, 110), 1.4f);
        }

        MogPainter.Solid(v, new Vector2(0, -8), new Vector2[] { new(-3, -11), new(3, -11), new(3, -7), new(0, -4.4f), new(-3, -7) }, light, Vg.Darken(light, 0.24f), L, 1.1f);
    }

    /// <summary>Un primal: cara de fuego con ojos que brillan; el extremo, con cuernos y colmillos.</summary>
    private static void Primal(Vg v, uint col, bool extreme, float t)
    {
        Craft.Flame(v, 0, 8, 13, 25, t);
        if (extreme)
        {
            foreach (var s in stackalloc[] { -1f, 1f })
                MogPainter.Horn(v, new Vector2(s * 4, -4), new Vector2(s * 15, -5), new Vector2(s * 13, -16), new Vector2(s * 9.4f, -7), new Vector2(s * 9, 1), Vg.Col(94, 74, 92), L, 1.5f);
        }

        MogPainter.Solid(v, new Vector2(0, 4), Craft.Soft(new(-10, 0), new(-6, -5), new(0, -3.4f), new(6, -5), new(10, 0), new(8, 9), new(0, 13.6f), new(-8, 9)), col, Vg.Darken(col, 0.24f), L, 1.6f, 0.88f);
        v.Curve(-7.4f, 0, -5, -2.8f, -1.6f, -2, Vg.Lighten(col, 0.6f), 1.4f);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Poly(new Vector2[] { new(s * 1.6f, 4), new(s * 7, 1), new(s * 6.4f, 5), new(s * 3.4f, 6) }, Vg.Col(255, 246, 170), L, 1.2f);
            v.Circle(s * 4.4f, 4, 1, L);
        }

        v.Poly(new Vector2[] { new(-4.4f, 8.4f), new(4.4f, 8.4f), new(2.4f, 11.4f), new(-2.4f, 11.4f) }, Vg.Col(84, 30, 40), L, 1);
        foreach (var x in stackalloc[] { -3f, 3f })
            v.Tri(x - 1, 8.4f, x + 1, 8.4f, x, extreme ? 11.6f : 10.4f, Craft.White);
    }

    private static void Crossed(Vg v, uint col)
    {
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            var w = v.At(new Vector2(0, 1), s * 0.78f);
            w.Poly(new Vector2[] { new(-1.9f, 7), new(-1.9f, -14), new(0, -18), new(1.9f, -14), new(1.9f, 7) }, Vg.Col(222, 230, 242), L, 1.4f);
            w.Rect(0, -14, 1.3f, 7, Vg.Col(176, 188, 210));
            Craft.Round(w, -4.6f, 6.6f, 4.6f, 9, 1, Craft.Gold, L, 1.2f);
            w.Rect(-1.3f, 9, 1.3f, 14, Vg.Col(126, 80, 56), L, 1.1f);
            w.Circle(0, 15, 1.9f, Craft.Gold, L, 1.1f);
        }

        MogPainter.Solid(v, Vector2.Zero, Craft.Soft(new(-8, -7), new(0, -9), new(8, -7), new(8, 1), new(0, 11), new(-8, 1)), col, Vg.Darken(col, 0.22f), L, 1.6f, 0.86f);
        v.Star(0, -0.4f, 5, Craft.Gold);
        v.Curve(-5.6f, 0, -6, -4, -4, -5.6f, Vg.Lighten(col, 0.6f), 1.3f);
    }

    private static void Skull(Vg v, float t)
    {
        var bone = Vg.Col(246, 238, 222);
        foreach (var s in stackalloc[] { -1f, 1f })
            MogPainter.Horn(v, new Vector2(s * 5, -7), new Vector2(s * 18, -7), new Vector2(s * 15, -18), new Vector2(s * 10.4f, -9), new Vector2(s * 9.4f, -1), Vg.Col(180, 62, 78), L, 1.5f);
        Craft.Round(v, -5.4f, 5, 5.4f, 13, 2, Vg.Darken(bone, 0.1f), L, 1.5f);
        MogPainter.Solid(v, new Vector2(0, -2), Craft.Soft(new(-11, -2), new(-8, -10), new(0, -12.6f), new(8, -10), new(11, -2), new(7.4f, 6), new(0, 7.6f), new(-7.4f, 6)), bone, Vg.Darken(bone, 0.16f), L, 1.6f, 0.88f);
        foreach (var x in stackalloc[] { -2.6f, 0f, 2.6f })
            v.Line(x, 7.6f, x, 12.4f, L, 1.1f);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Ellipse(s * 4.4f, -1.4f, 3.2f, 3.6f, Vg.Col(62, 34, 52), L, 1);
            v.Circle(s * 4.4f, -1, 1.3f + (MathF.Sin(t * 3) * 0.3f), Vg.Col(255, 92, 92));
        }

        v.Tri(-1.4f, 4.4f, 1.4f, 4.4f, 0, 2, L);
    }

    /// <summary>Pergamino de misión con su lacre y una exclamación.</summary>
    private static void Quest(Vg v, float t)
    {
        Craft.Round(v, -10, -13, 10, 13, 2, Vg.Col(255, 240, 206), L, 1.5f);
        foreach (var y in stackalloc[] { -13f, 13f })
        {
            Craft.Round(v, -12, y - 2.4f, 12, y + 2.4f, 2.2f, Vg.Col(232, 206, 158), L, 1.4f);
            v.Line(-9, y - 1, 8, y - 1, Vg.Col(255, 246, 222), 1);
        }

        var b = MathF.Sin(t * 3) * 0.6f;
        v.Poly(new Vector2[] { new(-2.6f, -8 + b), new(2.6f, -8 + b), new(1.5f, 1.6f + b), new(-1.5f, 1.6f + b) }, Vg.Col(66, 146, 226), L, 1.4f);
        v.Circle(0, 5.4f + b, 2.1f, Vg.Col(66, 146, 226), L, 1.4f);
        v.Line(-1.1f, -6.6f + b, -0.6f, -0.6f + b, Vg.Col(180, 220, 255), 1.1f);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Line(s * 5, -5, s * 7.6f, -5, Vg.Col(200, 170, 130), 1.1f);
            v.Line(s * 5, 0, s * 7.6f, 0, Vg.Col(200, 170, 130), 1.1f);
            v.Line(s * 5, 5, s * 7.6f, 5, Vg.Col(200, 170, 130), 1.1f);
        }
    }

    /// <summary>Tres estandartes, uno por bando.</summary>
    private static void Flags(Vg v, float t)
    {
        foreach (var (x, y, col, turn) in stackalloc[] { (-6f, 1f, Vg.Col(222, 76, 82), -0.26f), (6f, 1f, Vg.Col(88, 140, 226), 0.26f), (0f, -2f, Vg.Col(250, 200, 80), 0f) })
        {
            var f = v.At(new Vector2(x, y + 12), turn);
            f.Line(0, 2, 0, -26, L, 3);
            f.Line(0, 2, 0, -26, Craft.Oak, 1.5f);
            var w = MathF.Sin((t * 2.4f) + x) * 0.8f;
            f.Fan(new Vector2(0, -16), new Vector2[] { new(-5.4f, -24), new(5.4f, -24), new(5.4f + w, -9), new(w, -12), new(-5.4f + w, -9) }, col, L, 1.4f);
            f.Line(-4, -22.4f, 4, -22.4f, Vg.Lighten(col, 0.5f), 1.2f);
            f.Star(0, -17, 2.8f, Craft.White);
            f.Circle(0, -26.6f, 1.7f, Craft.Gold, L, 1);
        }
    }

    private static void Question(Vg v, float t)
    {
        var b = MathF.Sin(t * 2.4f) * 0.7f;
        v.Tri(-6, 7 + b, 1, 9 + b, -9, 15 + b, Craft.White, L, 1.6f);
        MogPainter.Solid(v, new Vector2(0, -1 + b), Craft.Soft(new(-13, -2 + b), new(-9, -11 + b), new(0, -13 + b), new(9, -11 + b), new(13, -2 + b), new(9, 8 + b), new(0, 10 + b), new(-9, 8 + b)), Craft.White, Vg.Col(222, 226, 246), L, 1.6f, 0.9f);
        foreach (var (w, col) in stackalloc[] { (5.4f, L), (3.1f, Vg.Col(236, 120, 60)) })
        {
            v.Curve(-3.8f, -5 + b, -3.4f, -9.6f + b, 0.4f, -9 + b, col, w);
            v.Curve(0.4f, -9 + b, 5.4f, -8 + b, 3, -4 + b, col, w);
            v.Curve(3, -4 + b, 0.2f, -2.4f + b, 0.2f, 0.6f + b, col, w);
            v.Circle(0.2f, 5 + b, w * 0.62f, col);
        }
    }
}
