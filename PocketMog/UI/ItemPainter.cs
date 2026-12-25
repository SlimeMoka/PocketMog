using System;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

public static partial class ItemPainter
{
    private static readonly uint L = MogPainter.Line;

    public static void Icon(Vg vg, string id, float time)
    {
        var found = Pet.FindCatalog.Parse(id);
        if (id.StartsWith("furn_", StringComparison.Ordinal) || found?.Kind == Pet.FindKind.Furniture)
        {
            FurnitureIcon(vg, id, time);
            return;
        }

        if (id.StartsWith("gdec_", StringComparison.Ordinal) || found?.Kind == Pet.FindKind.GardenDecor)
        {
            GardenPainter.DecorIcon(vg.Dl, vg.P(-16, -16), vg.P(16, 16), id, time);
            return;
        }

        if (id.StartsWith("bg_", StringComparison.Ordinal))
        {
            var rect = (vg.P(-16, -16), vg.P(16, 16));
            ScenePainter.Thumbnail(vg.Dl, rect.Item1, rect.Item2, id, time);
            return;
        }

        if (id.StartsWith("toy_", StringComparison.Ordinal) || found?.Kind == Pet.FindKind.Toy)
            Toy(vg, id, time);
        else
            Food(vg, id, time);
    }

    private static readonly System.Collections.Generic.Dictionary<string, (float K, Vector2 Mid)> Fits = new();

    private static unsafe void FurnitureIcon(Vg vg, string id, float time)
    {
        const float box = 29;
        if (Pet.Catalog.Get(id)?.Slot == Pet.Slot.Rug)
            vg.Stretch *= new Vector2(1, 1.75f);
        if (Fits.TryGetValue(id, out var fit))
        {
            Furniture(vg.At(-fit.Mid * fit.K, 0, fit.K), id, time, icon: true);
            return;
        }

        using var whole = Vg.Whole();
        var dl = vg.Dl;
        var from = dl.VtxBuffer.Size;
        Furniture(vg, id, time, icon: true);
        var p = (Dalamud.Bindings.ImGui.ImDrawVert*)dl.VtxBuffer.Data;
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
        var size = (max - min) / vg.Scale;
        var k = box / Math.Max(size.X, size.Y);
        Fits[id] = (k, ((min + max) / 2 - vg.Origin) / vg.Scale / vg.Stretch);
        for (var i = from; i < dl.VtxBuffer.Size; i++)
            p[i].Pos = vg.Origin + ((p[i].Pos - ((min + max) / 2)) * k);
    }

    public static void Furniture(Vg v, string id, float time, bool icon = false)
    {
        if (Pet.FindCatalog.Parse(id) is { } found)
            FoundFurniture(v, found, time);
        else
            _ = Village(v, id, time) || Smithy(v, id, time) || Bed(v, id, time, icon) || Seat(v, id, time, icon) || Cabinet(v, id, time, icon) || Showcase(v, id, time, icon) || Trinket(v, id, time, icon) || OnWall(v, id, time, icon) || OnFloor(v, id, time) || Hanging(v, id, time, icon);
    }
}
