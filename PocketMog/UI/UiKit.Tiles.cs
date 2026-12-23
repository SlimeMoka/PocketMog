using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace PocketMog.UI;

/// <summary>Una ficha de <see cref="UiKit.TileTabs"/>: icono, nombre, color de su grupo, globo con número (0 = sin globo) y texto al pasar el ratón. <see cref="Old"/>: nombre en el estilo clásico, si es otro. <see cref="Split"/>: empieza grupo (una rayita la separa de la anterior).</summary>
public readonly record struct TileTab(FontAwesomeIcon Icon, string Label, uint Accent, int Badge = 0, string? Tip = null, bool Glow = false, string? Old = null, bool Split = false);

public static partial class UiKit
{
    /// <summary>Colores de las fichas cuando la barra no los elige: uno por pestaña, en este orden.</summary>
    private static readonly uint[] TilePalette =
    {
        Vg.Col(110, 190, 90), Vg.Col(115, 160, 240), Vg.Col(230, 130, 175), Vg.Col(90, 200, 190),
        Vg.Col(240, 145, 60), Vg.Col(225, 185, 80), Vg.Col(170, 130, 235), Vg.Col(235, 110, 100),
    };

    /// <summary>Color de siempre de la ficha número <paramref name="i"/>.</summary>
    public static uint TileColor(int i) => TilePalette[i % TilePalette.Length];

    /// <summary>Con menos filas no se puede, pero sí repartirlas: así no queda una fila llena y otra con una sola pestaña.</summary>
    public static List<(int From, int To)> BalancedRows(IReadOnlyList<float> widths, float gap, float inner, IReadOnlyList<TileTab>? groups = null)
    {
        List<(int From, int To)> Fill(float limit)
        {
            var rows = new List<(int From, int To)>();
            var from = 0;
            var used = 0f;
            for (var i = 0; i < widths.Count; i++)
            {
                var need = widths[i] + (i > from ? gap : 0);
                if (i > from && used + need > limit)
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

            rows.Add((from, widths.Count));
            return rows;
        }

        var best = Fill(inner);
        if (best.Count == 1)
            return best;

        // Si saliendo las mismas filas se puede cortar entre grupos, mejor: cada grupo queda junto.
        if (groups != null)
        {
            var byGroup = new List<(int From, int To)>();
            var from = 0;
            var used = -gap;
            var fitsAll = true;
            for (var i = 0; i < widths.Count;)
            {
                var end = i + 1;
                while (end < widths.Count && !groups[end].Split)
                    end++;
                var need = 0f;
                for (var j = i; j < end; j++)
                    need += widths[j] + gap;
                fitsAll &= need - gap <= inner;
                if (i > from && used + need > inner)
                {
                    byGroup.Add((from, i));
                    from = i;
                    used = -gap;
                }

                used += need;
                i = end;
            }

            byGroup.Add((from, widths.Count));
            if (fitsAll && byGroup.Count > 1 && byGroup.Count <= best.Count)
                return byGroup;
        }

        // El ancho más pequeño con el que siguen saliendo las mismas filas es el reparto más igualado.
        float low = 0, high = inner;
        for (var k = 0; k < 14; k++)
        {
            var mid = (low + high) / 2;
            var rows = Fill(mid);
            var fits = rows.Count == best.Count;
            foreach (var w in widths)
                fits &= w <= mid || mid >= inner;
            if (fits)
            {
                best = rows;
                high = mid;
            }
            else
            {
                low = mid;
            }
        }

        return best;
    }

    /// <summary>
    /// Barra de pestañas del plugin: fichas sobre panel de madera, cada pestaña con su color.
    /// </summary>
    /// <param name="glow">Pestaña que brilla para llamar la atención (por ejemplo, premios sin recoger); -1 ninguna.</param>
    /// <param name="tips">Explicación de cada pestaña al pasar el ratón.</param>
    /// <param name="sub">Pestañas de dentro de un menú: más bajas, con el nombre al lado del icono.</param>
    public static int PillTabs(string id, IReadOnlyList<(FontAwesomeIcon Icon, string Label)> tabs, int selected, int glow = -1, IReadOnlyList<string>? tips = null, bool sub = true)
    {
        var tiles = new TileTab[tabs.Count];
        for (var i = 0; i < tabs.Count; i++)
            tiles[i] = new TileTab(tabs[i].Icon, tabs[i].Label, TilePalette[i % TilePalette.Length], Tip: tips?[i], Glow: i == glow);
        return TileTabs(id, tiles, selected, sub);
    }

    /// <summary>
    /// Pestañas en fichas sobre un panel de madera: el icono en un círculo del color de su grupo y el nombre debajo.
    /// Las fichas se reparten a lo ancho. Si no caben en una fila, se igualan las filas y, si así ocupan menos, el nombre pasa
    /// al lado del icono (nunca se quita). Devuelve el índice elegido.
    /// </summary>
    public static int TileTabs(string id, IReadOnlyList<TileTab> tabs, int selected, bool sub = true)
    {
        if (Classic)
            return SmallPills(id, tabs, selected, true);

        var dl = ImGui.GetWindowDrawList();
        var pad = 7 * S;
        var gap = 8 * S;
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
        var rows = BalancedRows(widths, gap, inner, tabs);

        // Dentro de un menú, o en una ventana estrecha si así la barra ocupa menos alto: fichas bajas con el nombre al lado del icono.
        var beside = false;
        if (sub || rows.Count > 1)
        {
            var smallCircle = 10 * S;
            var smallH = Math.Max(smallCircle * 2, line) + (8 * S);
            var smallWidths = new float[tabs.Count];
            for (var i = 0; i < tabs.Count; i++)
                smallWidths[i] = ImGui.CalcTextSize(tabs[i].Label).X + (smallCircle * 2) + ((tabs[i].Badge > 0 ? 29 : 19) * S);
            var smallRows = BalancedRows(smallWidths, gap, inner, tabs);
            if (sub || smallRows.Count * (smallH + gap) < rows.Count * (h + gap))
            {
                beside = true;
                circle = smallCircle;
                h = smallH;
                widths = smallWidths;
                rows = smallRows;
            }
        }

        // Panel de madera con tablones.
        var arrow = 6 * S;
        var size = new Vector2(avail, (pad * 2) + (rows.Count * h) + ((rows.Count - 1) * gap));
        var veilFrom = dl.VtxBuffer.Size;
        Plate(dl, start, start + size, PanelColor, LabelSeed(id), 0, 1.6f, 10, 0.8f);
        Veil(dl, veilFrom, PanelVeil);
        for (var y = start.Y + pad + h; y < start.Y + size.Y - pad; y += h + gap)
        {
            dl.AddLine(new Vector2(start.X + (6 * S), y + (gap / 2)), new Vector2(start.X + size.X - (6 * S), y + (gap / 2)), Vg.Col(18, 10, 6, 150), 1.8f * S);
            dl.AddLine(new Vector2(start.X + (6 * S), y + (gap / 2) + (1.5f * S)), new Vector2(start.X + size.X - (6 * S), y + (gap / 2) + (1.5f * S)), RimLight, S);
        }

        var t = (float)ImGui.GetTime();
        for (var r = 0; r < rows.Count; r++)
        {
            var (a, b) = rows[r];
            var sum = 0f;
            for (var i = a; i < b; i++)
                sum += widths[i];
            // Se estiran para llenar la fila, sin pasarse: en ventanas muy anchas quedan centradas.
            var spare = Math.Max(0, inner - sum - ((b - a - 1) * gap));
            var extra = Math.Min(spare / (b - a), 110 * S);
            var x = start.X + pad + ((spare - (extra * (b - a))) / 2);
            var y = start.Y + pad + (r * (h + gap));
            for (var i = a; i < b; i++)
            {
                var tab = tabs[i];
                var w = widths[i] + extra;
                var pos = new Vector2(x, y);
                if (tab.Split && i > a)
                    dl.AddLine(new Vector2(x - (gap / 2), y + (5 * S)), new Vector2(x - (gap / 2), y + h - (5 * S)), Vg.Col(235, 200, 140, 130), 1.6f * S);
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
                    Plate(dl, p0, p1, ChosenColor, (uint)i + 5, ChosenEdge, 2, 8, 0.28f);
                    var mid = p0.X + (w / 2);
                    dl.AddTriangleFilled(new Vector2(mid - arrow, p1.Y - 1), new Vector2(mid + arrow, p1.Y - 1), new Vector2(mid, p1.Y + arrow - 1), ChosenEdge);
                }
                else
                {
                    Plate(dl, p0, p1, hovered ? Vg.Col(140, 97, 60) : BeamColor, (uint)i + 5, hovered ? tab.Accent : 0, hovered ? 1.6f : 1.2f, 8, 0.8f);
                }

                // Círculo del icono, del color de su grupo.
                var ls = ImGui.CalcTextSize(tab.Label);
                var c = beside
                    ? new Vector2(p0.X + ((w - ls.X - (circle * 2) - (5 * S)) / 2) + circle, p0.Y + (h / 2))
                    : new Vector2(p0.X + (w / 2), p0.Y + (6 * S) + circle);
                IconMedal(dl, tab.Icon, c, circle, tab.Accent, on, hovered);

                var labelAt = beside ? new Vector2(c.X + circle + (5 * S), c.Y - (ls.Y / 2)) : new Vector2(p0.X + ((w - ls.X) / 2), c.Y + circle + (5 * S));
                dl.AddText(labelAt, on ? ChosenText : Vg.Col(244, 232, 212), tab.Label);

                // Globo rojo con el número (late un poco para que se vea).
                if (tab.Glow && tab.Badge == 0)
                {
                    var dot = new Vector2(c.X + circle - (1 * S), c.Y - circle + (3 * S));
                    var dr = (4 + MathF.Sin(t * 5)) * S;
                    Bubble(dl, dot, dr);
                }

                if (tab.Badge > 0)
                {
                    var txt = tab.Badge > 99 ? "99+" : tab.Badge.ToString();
                    var ts = ImGui.CalcTextSize(txt) * 0.85f;
                    var br = Math.Max(8 * S, (ts.X / 2) + (4 * S)) + (MathF.Sin(t * 4) * 0.6f * S);
                    // Con el nombre al lado, el globo va en la esquina de la ficha: no tapa ni el icono ni el nombre.
                    var bc = beside ? new Vector2(p1.X - (br * 0.6f), p0.Y + (4 * S)) : new Vector2(c.X + circle - (1 * S), c.Y - circle + (3 * S));
                    Bubble(dl, bc, br);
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

    /// <summary>
    /// Título de la pantalla con una línea que dice para qué sirve. Si acaba de pasar algo (<paramref name="message"/>), la línea lo cuenta
    /// en el mismo sitio, sin mover lo de debajo. En ventanas estrechas la línea baja debajo del título.
    /// </summary>
    /// <param name="help">Botón de la derecha que enseña o guarda las explicaciones de esta pantalla (nulo = sin botón).</param>
    /// <returns>Si se ha pulsado el botón de ayuda.</returns>
    public static bool PageTitle(FontAwesomeIcon icon, uint accent, string title, string hint, string? message, string? help = null, bool helpOpen = false)
    {
        var dl = ImGui.GetWindowDrawList();
        var line = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        var full = Math.Max(80 * S, ImGui.GetContentRegionAvail().X);
        var clicked = false;
        var avail = full;
        if (help != null)
        {
            string glyph;
            float glyphW;
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                glyph = FontAwesomeIcon.QuestionCircle.ToIconString();
                glyphW = ImGui.CalcTextSize(glyph).X;
            }

            var bw = glyphW + ImGui.CalcTextSize(help).X + (ImGui.GetStyle().FramePadding.X * 2) + (6 * S);
            ImGui.SetCursorScreenPos(pos + new Vector2(full - bw, 0));
            clicked = ActionButton(FontAwesomeIcon.QuestionCircle, help + "##pagehelp", helpOpen);
            ImGui.SetCursorScreenPos(pos);
            avail = Math.Max(80 * S, full - bw - (10 * S));
        }

        var r = (line / 2) + (3 * S);
        var c = pos + new Vector2(r, r);
        var titleX = (r * 2) + (7 * S);
        var titleW = ImGui.CalcTextSize(title).X;
        var top = r - (line / 2);
        var x = titleX + titleW + (12 * S);
        var y = top;
        if (avail - x < ImGui.CalcTextSize(hint).X)
        {
            // Debajo del título y del botón de ayuda: así tiene todo el ancho.
            x = titleX;
            y = help != null ? Math.Max(top + line + (3 * S), ImGui.GetFrameHeight() + (2 * S)) : top + line + (3 * S);
            avail = full;
        }

        var wrap = Math.Max(60 * S, avail - x);
        var textH = Math.Max(ImGui.CalcTextSize(hint, false, wrap).Y, message != null ? ImGui.CalcTextSize(message, false, wrap).Y : 0);
        ImGui.Dummy(new Vector2(full, Math.Max(Math.Max(r * 2, y + textH), help != null ? ImGui.GetFrameHeight() : 0)));
        IconMedal(dl, icon, c, r, accent, true, false);

        dl.AddText(pos + new Vector2(titleX, top), ImGui.ColorConvertFloat4ToU32(Gold), title);
        var col = message != null ? new Vector4(1f, 0.85f, 0.55f, 1) : Dim;
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), pos + new Vector2(x, y), ImGui.ColorConvertFloat4ToU32(col), message ?? hint, wrap);
        return clicked;
    }
}

