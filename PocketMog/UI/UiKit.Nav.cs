using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace PocketMog.UI;

public static partial class UiKit
{
    /// <summary>Ancho que necesita el menú vertical para que quepan el nombre más largo y su globo de aviso.</summary>
    public static float NavWidth(IReadOnlyList<TileTab> tabs)
    {
        var text = 0f;
        foreach (var tab in tabs)
            text = Math.Max(text, ImGui.CalcTextSize(tab.Label).X);
        return text + (78 * S);
    }

    /// <summary>
    /// Menú vertical: un botón por fila (icono del color de su grupo, nombre y globo con lo pendiente), siempre en el mismo sitio.
    /// Una rayita separa los grupos. En ventanas bajas las filas se aprietan y, si ni así caben, se desplaza. Devuelve el elegido.
    /// </summary>
    public static int NavColumn(string id, IReadOnlyList<TileTab> tabs, int selected, float width)
    {
        var line = ImGui.GetTextLineHeight();
        var pad = 7 * S;
        var high = Math.Max(60 * S, ImGui.GetContentRegionAvail().Y);
        var splits = 0;
        foreach (var tab in tabs)
            splits += tab.Split ? 1 : 0;

        // Alto de cada fila: el cómodo si cabe; si no, el justo.
        var gap = 4 * S;
        var split = 13 * S;
        var row = 34 * S;
        var free = high - (pad * 2) - (splits * split) - ((tabs.Count - 1) * gap);
        if (row * tabs.Count > free)
        {
            gap = 2 * S;
            split = 7 * S;
            free = high - (pad * 2) - (splits * split) - ((tabs.Count - 1) * gap);
            row = Math.Clamp(free / tabs.Count, line + (5 * S), 34 * S);
        }

        using var child = ImRaii.Child("##" + id, new Vector2(width, 0), false, ImGuiWindowFlags.NoScrollbar);
        if (!child)
            return selected;

        var dl = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var total = (pad * 2) + (row * tabs.Count) + (gap * (tabs.Count - 1)) + (split * splits);
        var size = new Vector2(width, Math.Max(high, total));
        var veilFrom = dl.VtxBuffer.Size;
        Plate(dl, start, start + size - new Vector2(0, 2 * S), PanelColor, 17, 0, 1.6f, 10, 0.55f, true);
        if (!Classic)
        {
            // Tablones de arriba abajo.
            var boards = Math.Clamp((int)(width / (46 * S)), 2, 5);
            for (var i = 1; i < boards; i++)
            {
                var bx = start.X + (width * i / boards);
                dl.AddLine(new Vector2(bx, start.Y + (4 * S)), new Vector2(bx, start.Y + size.Y - (6 * S)), Vg.Col(18, 10, 6, 130), 1.6f * S);
                dl.AddLine(new Vector2(bx + (1.4f * S), start.Y + (4 * S)), new Vector2(bx + (1.4f * S), start.Y + size.Y - (6 * S)), Vg.Col(255, 200, 130, 22), S);
            }
        }

        Veil(dl, veilFrom, PanelVeil);

        // En el hueco de debajo, si lo hay, un moogle tallado.
        var spare = size.Y - total;
        if (spare > 84 * S)
        {
            var art = Math.Min(Math.Min(width * 0.6f, spare * 0.62f), 92 * S);
            Carving(dl, new Vector2(start.X + (width / 2), start.Y + size.Y - Math.Min(spare / 2, 84 * S)), art);
            if (!Classic)
            {
                Ivy(dl, start + new Vector2(2 * S, size.Y - (4 * S)), 1);
                Ivy(dl, start + size - new Vector2(2 * S, 4 * S), -1);
            }
            else
            {
                MossCorner(dl, start + new Vector2(0, size.Y - (2 * S)), 1, 5, 1.1f);
                MossCorner(dl, start + size - new Vector2(0, 2 * S), -1, 9, 0.8f);
            }
        }

        var t = (float)ImGui.GetTime();
        var w = width - (pad * 2);
        var y = start.Y + pad;
        for (var i = 0; i < tabs.Count; i++)
        {
            var tab = tabs[i];
            if (tab.Split)
            {
                var ly = y - (gap / 2) + (split / 2);
                Groove(dl, start.X + pad + (4 * S), start.X + width - pad - (4 * S), ly);
                y += split;
            }

            var p0 = new Vector2(start.X + pad, y);
            var p1 = p0 + new Vector2(w, row);
            ImGui.SetCursorScreenPos(p0);
            var clicked = ImGui.InvisibleButton($"##{id}{i}", new Vector2(w, row));
            var hovered = ImGui.IsItemHovered();
            var on = selected == i;
            if (on)
                Plate(dl, p0, p1, ChosenColor, (uint)i + 3, ChosenEdge, 1.8f, 8, 0.28f);
            else if (hovered)
                Plate(dl, p0, p1, BeamColor, (uint)i + 3, Vg.WithAlpha(tab.Accent, 0.9f), 1.4f, 8, 0.7f);

            // Icono, en un medallón del color de su grupo.
            var circle = Math.Min(11 * S, (row / 2) - (2 * S));
            var c = new Vector2(p0.X + (8 * S) + (11 * S), p0.Y + (row / 2));
            IconMedal(dl, tab.Icon, c, circle, tab.Accent, on, hovered);

            dl.AddText(new Vector2(c.X + (18 * S), p0.Y + ((row - line) / 2)), on ? ChosenText : Classic ? Vg.Col(236, 238, 244) : Vg.Col(244, 232, 212), tab.Label);

            // Aviso a la derecha: globo con el número, o un punto que late si solo es un aviso.
            var bc = new Vector2(p1.X - (13 * S), c.Y);
            if (tab.Badge > 0)
            {
                CountBadge(dl, bc, tab.Badge, Math.Min(1f, row / (22 * S)));
            }
            else if (tab.Glow)
            {
                var dr = (4 + MathF.Sin(t * 5)) * S;
                dl.AddCircleFilled(bc, dr + (1.5f * S), Vg.Col(60, 20, 20, 220));
                dl.AddCircleFilled(bc, dr, Vg.Col(255, 90, 80));
            }

            if (hovered && tab.Tip != null)
                WrapTip(tab.Tip);
            if (clicked)
                selected = i;
            y += row + gap;
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(size);
        return selected;
    }

    /// <summary>Globo rojo con un número.</summary>
    public static void CountBadge(ImDrawListPtr dl, Vector2 center, int count, float scale = 1f)
    {
        var txt = count > 99 ? "99+" : count.ToString();
        var font = 0.85f * scale;
        var ts = ImGui.CalcTextSize(txt) * font;
        var r = Math.Max(8 * S * scale, (ts.X / 2) + (4 * S * scale));
        dl.AddCircleFilled(center, r + (1.5f * S), Vg.Col(60, 20, 20));
        dl.AddCircleFilled(center, r, Vg.Col(230, 70, 60));
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * font, center - (ts / 2), Vg.Col(255, 255, 255), txt);
    }
}
