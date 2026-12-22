using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Ficha de una captura (pez o bicho): el dibujo en grande, nombre, medidas, medalla y lo que toca hacer. Va encima de todo y centrada.</summary>
internal static class CatchCard
{
    public static void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, float t, float shown, string title, string facts, FishQuality q, FishRarity rarity, bool isNew, bool isRecord, string? note, Action<Vg> art)
    {
        var gs = Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
        var lineH = ImGui.GetTextLineHeight();
        var width = Math.Min(size.X - (20 * gs), 330 * gs);
        var name = UiKit.WrapToWidth(title, width - (24 * gs));
        var quality = Loc.T("fish.q." + q.ToString().ToLowerInvariant()) + " · " + Loc.T("fish.r." + rarity.ToString().ToLowerInvariant());
        var foot = note == null ? new List<string>() : UiKit.WrapToWidth(note, width - (24 * gs));
        var tag = isNew ? Loc.T("fishing.new") : isRecord ? Loc.T("fishing.record") : null;
        var tall = Math.Clamp(size.Y - ((name.Count + 2 + foot.Count) * lineH) - (52 * gs), 44 * gs, 92 * gs);
        var height = tall + ((name.Count + 2 + foot.Count) * lineH) + (26 * gs);

        // Entra con un saltito.
        var pop = Math.Clamp(shown * 5, 0, 1);
        var at = new Vector2(min.X + ((size.X - width) / 2), min.Y + ((size.Y - height) / 2) + ((1 - pop) * 30 * gs));
        var end = at + new Vector2(width, height);
        var col = FishPainter.QualityColor(q);
        dl.AddRectFilled(min, min + size, Vg.Col(10, 16, 36, (int)(110 * pop)));
        dl.AddRectFilled(at + new Vector2(0, 4 * gs), end + new Vector2(0, 5 * gs), Vg.Col(0, 0, 0, 80), 14 * gs);
        dl.AddRectFilled(at, end, Vg.Col(255, 250, 236), 14 * gs);
        dl.AddRect(at, end, Vg.Darken(col, 0.25f), 14 * gs, ImDrawFlags.None, 3 * gs);

        // Rayos y pez.
        var mid = new Vector2(at.X + (width / 2), at.Y + (8 * gs) + (tall / 2));
        dl.PushClipRect(at + new Vector2(3 * gs), new Vector2(end.X - (3 * gs), at.Y + (8 * gs) + tall), true);
        var ray = new Vg(dl, mid, gs);
        for (var i = 0; i < 12; i++)
        {
            var a = (i * MathF.Tau / 12) + (t * 0.35f);
            var (s0, c0) = MathF.SinCos(a);
            var (s1, c1) = MathF.SinCos(a + 0.26f);
            ray.Tri(0, 0, c0 * 190, s0 * 190, c1 * 190, s1 * 190, Vg.WithAlpha(col, 0.28f));
        }

        dl.PopClipRect();
        var big = tall / 50f;
        var fv = new Vg(dl, mid, big) { Rotation = MathF.Sin(t * 1.6f) * 0.08f };
        art(fv);
        FishPainter.Medal(new Vg(dl, new Vector2(end.X - (24 * gs), at.Y + (22 * gs)), 1.35f * gs), q, t);

        if (tag != null)
        {
            var ts = ImGui.CalcTextSize(tag);
            var corner = at + new Vector2(10 * gs, 10 * gs);
            dl.AddRectFilled(corner, corner + ts + new Vector2(14 * gs, 6 * gs), isNew ? Vg.Col(226, 84, 96) : Vg.Col(72, 142, 214), 9 * gs);
            dl.AddText(corner + new Vector2(7 * gs, 3 * gs), Vg.Col(255, 255, 255), tag);
        }

        var y = at.Y + tall + (12 * gs);
        void Line(string text, uint ink)
        {
            dl.AddText(new Vector2(at.X + ((width - ImGui.CalcTextSize(text).X) / 2), y), ink, text);
            y += lineH;
        }

        foreach (var l in name)
            Line(l, Vg.Col(74, 50, 38));
        Line(facts, Vg.Col(96, 74, 60));
        Line(quality, Vg.Darken(col, 0.5f));
        y += 3 * gs;
        foreach (var l in foot)
            Line(l, Vg.Col(120, 98, 82));
    }

}
