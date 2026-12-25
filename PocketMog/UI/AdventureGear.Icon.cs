using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;
using M = PocketMog.UI.MogPainter;

namespace PocketMog.UI;

public static partial class AdventureGear
{
    private static readonly Dictionary<string, (float K, Vector2 Mid)> Fits = new();

    private static bool bare;

    public static unsafe void Icon(Vg v, GearItem g, float t)
    {
        const float box = 31;
        var key = g.Base + g.Role + g.Rarity;
        if (Fits.TryGetValue(key, out var fit))
        {
            Piece(v.At(-fit.Mid * fit.K, 0, fit.K), g, t);
            return;
        }

        using var whole = Vg.Whole();
        var dl = v.Dl;
        var from = dl.VtxBuffer.Size;
        Piece(v, g, t);
        var p = (ImDrawVert*)dl.VtxBuffer.Data;
        var (min, max) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            if ((p[i].Col >> 24) < 90 || !float.IsFinite(p[i].Pos.X + p[i].Pos.Y))
                continue;
            min = Vector2.Min(min, p[i].Pos);
            max = Vector2.Max(max, p[i].Pos);
        }

        if (max.X <= min.X || max.Y <= min.Y)
            return;
        var size = (max - min) / v.Scale;
        var mid = (((min + max) / 2) - v.Origin) / v.Scale;
        var k = box / Math.Max(size.X, size.Y);
        Fits[key] = (k, mid);
        for (var i = from; i < dl.VtxBuffer.Size; i++)
            p[i].Pos = v.Origin + ((p[i].Pos - v.Origin - (mid * v.Scale)) * k);
    }

    private static void Piece(Vg v, GearItem g, float t)
    {
        switch (g.Slot)
        {
            case GearSlot.Head:
                Head(v, g.Base, g.Rarity, 0, 31, 27, M.Line, t);
                break;
            case GearSlot.Body:
                Body(v, g.Base, g.Rarity, 0, 20, 19, M.Line, t);
                break;
            default:
                bare = true;
                Weapon(v, g.Role ?? Role.Tank, null, MogPose.Neutral, MogLook.Default, g.Base, g.Rarity, t);
                bare = false;
                break;
        }
    }

    private static void Hold(Vg v, MogLook look, Vector2 at, float r, float t)
    {
        if (!bare)
            TacklePainter.Fist(v, look, at, r, t);
    }
}
