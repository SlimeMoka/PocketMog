using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace PocketMog.UI;

/// <summary>Una ficha de <see cref="UiKit.TileTabs"/>: icono, nombre, color de su grupo, globo con número (0 = sin globo) y texto al pasar el ratón. <see cref="Old"/>: nombre en el estilo clásico, si es otro.</summary>
public readonly record struct TileTab(FontAwesomeIcon Icon, string Label, uint Accent, int Badge = 0, string? Tip = null, bool Glow = false, string? Old = null);

public static partial class UiKit
{
    /// <summary>Colores de las fichas cuando la barra no los elige: uno por pestaña, en este orden.</summary>
    private static readonly uint[] TilePalette =
    {
        Vg.Col(110, 190, 90), Vg.Col(115, 160, 240), Vg.Col(230, 130, 175), Vg.Col(90, 200, 190),
        Vg.Col(240, 145, 60), Vg.Col(225, 185, 80), Vg.Col(170, 130, 235), Vg.Col(235, 110, 100),
    };

    /// <summary>
    /// Barra de pestañas del plugin: fichas sobre panel de madera, cada pestaña con su color.
    /// </summary>
    /// <param name="glow">Pestaña que brilla para llamar la atención (por ejemplo, premios sin recoger); -1 ninguna.</param>
    public static int PillTabs(string id, IReadOnlyList<(FontAwesomeIcon Icon, string Label)> tabs, int selected, int glow = -1)
    {
        if (Classic)
            return SmallPills(id, tabs, selected, glow);
        var tiles = new TileTab[tabs.Count];
        for (var i = 0; i < tabs.Count; i++)
            tiles[i] = new TileTab(tabs[i].Icon, tabs[i].Label, TilePalette[i % TilePalette.Length], Glow: i == glow);
        return TileTabs(id, tiles, selected);
    }

    /// <summary>
    /// Pestañas en fichas sobre un panel de madera: el icono en un círculo del color de su grupo y el nombre debajo.
    /// Las fichas se reparten a lo ancho y bajan de fila si no caben. Devuelve el índice elegido.
    /// </summary>
    public static int TileTabs(string id, IReadOnlyList<TileTab> tabs, int selected)
    {
        if (Classic)
        {
            var pills = new (FontAwesomeIcon, string)[tabs.Count];
            var glow = -1;
            for (var i = 0; i < tabs.Count; i++)
            {
                pills[i] = (tabs[i].Icon, tabs[i].Old ?? tabs[i].Label);
                if (tabs[i].Glow)
                    glow = i;
            }

            return SmallPills(id, pills, selected, glow);
        }

        var dl = ImGui.GetWindowDrawList();
        var pad = 7 * S;
        var gap = 6 * S;
        var circle = 14 * S;
        var line = ImGui.GetTextLineHeight();
        var h = (6 * S) + (circle * 2) + (5 * S) + line + (7 * S);
        var start = ImGui.GetCursorScreenPos();
        var avail = Math.Max(120 * S, ImGui.GetContentRegionAvail().X);
        var inner = avail - (pad * 2);

        // Anchos mínimos y filas.
        var widths = new float[tabs.Count];
        for (var i = 0; i < tabs.Count; i++)
            widths[i] = Math.Max(ImGui.CalcTextSize(tabs[i].Label).X, circle * 2) + (16 * S);
        var rows = new List<(int From, int To)>();
        var from = 0;
        var used = 0f;
        for (var i = 0; i < tabs.Count; i++)
        {
            var need = widths[i] + (i > from ? gap : 0);
            if (i > from && used + need > inner)
            {
                rows.Add((from, i));
                from = i;
                used = widths[i];
            }
            else
            {
                used += need;
            }
        }

        rows.Add((from, tabs.Count));

        // Panel de madera con tablones.
        var arrow = 6 * S;
        var size = new Vector2(avail, (pad * 2) + (rows.Count * h) + ((rows.Count - 1) * gap));
        dl.AddRectFilled(start, start + size, Vg.Col(62, 45, 32, 235), 10 * S);
        for (var y = start.Y + pad + h; y < start.Y + size.Y - pad; y += h + gap)
            dl.AddLine(new Vector2(start.X + (10 * S), y + (gap / 2)), new Vector2(start.X + size.X - (10 * S), y + (gap / 2)), Vg.Col(0, 0, 0, 60), 1.5f * S);
        dl.AddRect(start, start + size, Vg.Col(120, 90, 60, 200), 10 * S, ImDrawFlags.None, 1.5f * S);
        dl.AddLine(start + new Vector2(10 * S, 1.5f * S), start + new Vector2(size.X - (10 * S), 1.5f * S), Vg.Col(255, 225, 170, 45), 1.5f * S);

        var t = (float)ImGui.GetTime();
        for (var r = 0; r < rows.Count; r++)
        {
            var (a, b) = rows[r];
            var sum = 0f;
            for (var i = a; i < b; i++)
                sum += widths[i];
            var extra = Math.Max(0, (inner - sum - ((b - a - 1) * gap)) / (b - a));
            var x = start.X + pad;
            var y = start.Y + pad + (r * (h + gap));
            for (var i = a; i < b; i++)
            {
                var tab = tabs[i];
                var w = widths[i] + extra;
                var pos = new Vector2(x, y);
                ImGui.SetCursorScreenPos(pos);
                var clicked = ImGui.InvisibleButton($"##{id}{i}", new Vector2(w, h));
                var hovered = ImGui.IsItemHovered();
                var on = selected == i;
                var lift = hovered && !on ? -1.5f * S : 0;
                var p0 = pos + new Vector2(0, lift);
                var p1 = p0 + new Vector2(w, h);

                // Brillo dorado que late (premios sin recoger), con la ficha elegida o no.
                if (tab.Glow)
                {
                    var pulse = 0.5f + (0.5f * MathF.Sin(t * 5));
                    for (var k = 3; k >= 1; k--)
                    {
                        var e = new Vector2(k * 2 * S);
                        dl.AddRect(p0 - e, p1 + e, Vg.Col(255, 200, 70, (int)((40 + (80 * pulse)) / k)), (8 * S) + e.X, ImDrawFlags.None, 2 * S);
                    }
                }

                if (on)
                {
                    dl.AddRectFilled(p0, p1, Vg.Col(250, 236, 205), 8 * S);
                    dl.AddRect(p0, p1, Vg.Col(235, 180, 70), 8 * S, ImDrawFlags.None, 2 * S);
                    var mid = p0.X + (w / 2);
                    dl.AddTriangleFilled(new Vector2(mid - arrow, p1.Y - 1), new Vector2(mid + arrow, p1.Y - 1), new Vector2(mid, p1.Y + arrow - 1), Vg.Col(235, 180, 70));
                }
                else
                {
                    dl.AddRectFilled(p0, p1, hovered ? Vg.Col(255, 255, 255, 30) : Vg.Col(255, 255, 255, 10), 8 * S);
                    if (hovered)
                        dl.AddRect(p0, p1, Vg.WithAlpha(tab.Accent, 0.7f), 8 * S, ImDrawFlags.None, 1.5f * S);
                }

                // Círculo del icono, del color de su grupo.
                var c = new Vector2(p0.X + (w / 2), p0.Y + (6 * S) + circle);
                if (on)
                {
                    dl.AddCircleFilled(c, circle, tab.Accent);
                    dl.AddCircle(c, circle, Vg.Darken(tab.Accent, 0.25f), 24, 1.5f * S);
                }
                else
                {
                    dl.AddCircleFilled(c, circle, Vg.WithAlpha(tab.Accent, hovered ? 0.45f : 0.28f));
                    dl.AddCircle(c, circle, Vg.WithAlpha(tab.Accent, 0.8f), 24, 1.2f * S);
                }

                CenteredIcon(dl, tab.Icon, c, circle * 1.25f, on ? Vg.Col(255, 255, 255) : Vg.Lighten(tab.Accent, 0.35f));

                var ls = ImGui.CalcTextSize(tab.Label);
                dl.AddText(new Vector2(p0.X + ((w - ls.X) / 2), c.Y + circle + (5 * S)), on ? Vg.Col(70, 45, 25) : Vg.Col(235, 228, 215), tab.Label);

                // Globo rojo con el número (late un poco para que se vea).
                if (tab.Glow && tab.Badge == 0)
                {
                    var dot = new Vector2(c.X + circle - (1 * S), c.Y - circle + (3 * S));
                    var dr = (4 + MathF.Sin(t * 5)) * S;
                    dl.AddCircleFilled(dot, dr + (1.5f * S), Vg.Col(60, 20, 20, 220));
                    dl.AddCircleFilled(dot, dr, Vg.Col(255, 90, 80));
                }

                if (tab.Badge > 0)
                {
                    var txt = tab.Badge > 99 ? "99+" : tab.Badge.ToString();
                    var ts = ImGui.CalcTextSize(txt) * 0.85f;
                    var br = Math.Max(8 * S, (ts.X / 2) + (4 * S)) + (MathF.Sin(t * 4) * 0.6f * S);
                    var bc = new Vector2(c.X + circle - (1 * S), c.Y - circle + (3 * S));
                    dl.AddCircleFilled(bc, br + (1.5f * S), Vg.Col(60, 20, 20));
                    dl.AddCircleFilled(bc, br, Vg.Col(230, 70, 60));
                    dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.85f, bc - (ts / 2), Vg.Col(255, 255, 255), txt);
                }

                if (hovered && tab.Tip != null)
                    WrapTip(tab.Tip);
                if (clicked)
                    selected = i;
                x += w + gap;
            }
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(size + new Vector2(0, arrow + (2 * S)));
        return selected;
    }
}
