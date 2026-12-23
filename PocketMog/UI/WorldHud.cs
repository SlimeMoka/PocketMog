using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using PocketMog.Localization;

namespace PocketMog.UI;

/// <summary>Lo que va por encima de los sitios por los que se pasea (el pueblo y la granja): letreros, avisos y el botón de verlo en grande.</summary>
public static class WorldHud
{
    /// <summary>Letrerito con icono encima de algo. <paramref name="p"/>: centro de su borde de abajo, en pantalla. <paramref name="body"/>: lo que ocupa el moogle; <paramref name="floor"/>: hasta dónde puede bajar.</summary>
    public static void Tag(ImDrawListPtr dl, Vector2 min, Vector2 size, Vector2 p, string text, FontAwesomeIcon icon, bool hovered, (Vector2 Min, Vector2 Max)? body = null, float? floor = null)
    {
        if (text.Length == 0)
            return;
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var wide = MathF.Min(size.X - (20 * s), 230 * s);
        var lines = UiKit.WrapToWidth(text, wide - line - (24 * s));
        var box = new Vector2(lines.Max(l => ImGui.CalcTextSize(l).X) + line + (22 * s), (lines.Count * line) + (8 * s));
        p -= new Vector2(box.X / 2, box.Y);
        p.X = Math.Clamp(p.X, min.X + (6 * s), MathF.Max(min.X + (6 * s), min.X + size.X - box.X - (6 * s)));
        p.Y = Math.Clamp(p.Y, min.Y + (6 * s), min.Y + size.Y - box.Y - (6 * s));

        // Arriba están el nombre del sitio y el botón de agrandar: si los pisa, va justo debajo.
        var row = min.Y + (10 * s) + line + (8 * s);
        if (top.At == min && p.Y < row && (p.X < top.Left || p.X + box.X > top.Right))
            p.Y = row;

        // Nunca encima del moogle: pasa por encima de su cabeza; si no hay sitio, a sus pies y, si tampoco, a un lado.
        if (body is { } b && p.X < b.Max.X && p.X + box.X > b.Min.X && p.Y < b.Max.Y && p.Y + box.Y > b.Min.Y)
        {
            var over = b.Min.Y - box.Y - (3 * s);
            var limit = top.At == min && (p.X < top.Left || p.X + box.X > top.Right) ? row : min.Y + (6 * s);
            if (over >= limit)
                p.Y = over;
            else if (b.Max.Y + box.Y + (6 * s) <= (floor ?? min.Y + size.Y))
                p.Y = b.Max.Y + (3 * s);
            else if (b.Max.X + box.X + (9 * s) <= min.X + size.X)
                p.X = b.Max.X + (3 * s);
            else if (b.Min.X - box.X - (9 * s) >= min.X)
                p.X = b.Min.X - box.X - (3 * s);
        }

        dl.AddRectFilled(p, p + box, hovered ? Vg.Col(60, 40, 64, 240) : Vg.Col(40, 32, 56, 200), 9 * s);
        dl.AddRect(p, p + box, hovered ? Vg.Col(255, 214, 110) : Vg.Col(255, 246, 224, 150), 9 * s, ImDrawFlags.None, 1.6f * s);
        UiKit.RichIcon(dl, icon, p + new Vector2((8 * s) + (line / 2), box.Y / 2), line * 0.9f, Vg.Col(255, 214, 110));
        for (var i = 0; i < lines.Count; i++)
            dl.AddText(p + new Vector2(line + (14 * s), (4 * s) + (i * line)), Vg.Col(255, 250, 240), lines[i]);
    }

    /// <summary>Lo que ocupan arriba el nombre del sitio (hasta dónde) y el botón (desde dónde).</summary>
    private static (Vector2 At, float Left, float Right) top;

    /// <summary>Nombre del sitio, arriba a la izquierda.</summary>
    public static void Place(ImDrawListPtr dl, Vector2 min, float right, string name, FontAwesomeIcon icon)
    {
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var room = right - min.X - (18 * s) - line - (22 * s);
        if (ImGui.CalcTextSize(name).X > room)
            name = UiKit.WrapToWidth(name, MathF.Max(40 * s, room))[0];
        var box = new Vector2(ImGui.CalcTextSize(name).X + line + (22 * s), line + (8 * s));
        var a = min + new Vector2(7, 6) * s;
        top = (min, a.X + box.X, right);
        UiKit.Plate(dl, a, a + box, UiKit.BeamColor, 43, Vg.Col(255, 210, 80, 210), 1.5f, 7, 0.6f);
        UiKit.RichIcon(dl, icon, a + new Vector2((8 * s) + (line / 2), box.Y / 2), line * 0.9f, Vg.Col(255, 210, 90));
        dl.AddText(a + new Vector2(line + (14 * s), 4 * s), Vg.Col(255, 250, 236), name);
    }

    /// <summary>Botón de salir al pueblo, arriba a la derecha de la casa y del huerto. <paramref name="below"/>: lo que baja para no pisar otro botón.</summary>
    public static (Vector2 Min, Vector2 Max) TownRect(Vector2 min, Vector2 size, float below = 0)
    {
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var w = ImGui.CalcTextSize(Loc.T("town.go")).X + line + (22 * s);
        var a = new Vector2(min.X + size.X - w - (7 * s), min.Y + (6 * s) + below);
        return (a, a + new Vector2(w, line + (8 * s)));
    }

    /// <summary><paramref name="why"/>: por qué no puede salir ahora (nulo: puede).</summary>
    public static void DrawTown(ImDrawListPtr dl, (Vector2 Min, Vector2 Max) r, bool over, string? why)
    {
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var lit = over && why == null;
        UiKit.Plate(dl, r.Min, r.Max, lit ? UiKit.ChosenColor : UiKit.BeamColor, 47, lit ? UiKit.ChosenEdge : Vg.Col(255, 210, 80, why == null ? 210 : 90), 1.5f, 7, 0.6f);
        var col = lit ? UiKit.ChosenText : Vg.Col(255, 236, 190, why == null ? 255 : 130);
        UiKit.RichIcon(dl, FontAwesomeIcon.DoorOpen, new Vector2(r.Min.X + (8 * s) + (line / 2), (r.Min.Y + r.Max.Y) / 2), line * 0.9f, col);
        dl.AddText(new Vector2(r.Min.X + line + (14 * s), r.Min.Y + (4 * s)), col, Loc.T("town.go"));
        if (!over)
            return;
        if (why == null)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        UiKit.WrapTip(why ?? Loc.T("town.go_tip"));
    }

    private static string BigLabel(bool big) => Loc.T(big ? "garden.small" : "garden.big");

    /// <summary>Sitio del botón de verlo en grande, arriba a la derecha.</summary>
    public static (Vector2 Min, Vector2 Max) BigRect(Vector2 min, Vector2 size, bool big)
    {
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var full = ImGui.CalcTextSize(BigLabel(big)).X + line + (22 * s);
        var w = size.X > (170 * s) + full ? full : line + (14 * s);
        var a = new Vector2(min.X + size.X - w - (7 * s), min.Y + (6 * s));
        return (a, a + new Vector2(w, line + (8 * s)));
    }

    public static void DrawBig(ImDrawListPtr dl, (Vector2 Min, Vector2 Max) r, bool big, bool over, string tip, bool can = true)
    {
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var lit = over && can;
        UiKit.Plate(dl, r.Min, r.Max, lit ? UiKit.ChosenColor : UiKit.BeamColor, 41, lit ? UiKit.ChosenEdge : Vg.Col(255, 210, 80, can ? 210 : 90), 1.5f, 7, 0.6f);
        var col = lit ? UiKit.ChosenText : Vg.Col(255, 236, 190, can ? 255 : 130);
        UiKit.RichIcon(dl, big ? FontAwesomeIcon.CompressArrowsAlt : FontAwesomeIcon.ExpandArrowsAlt, new Vector2(r.Min.X + (7 * s) + (line / 2), (r.Min.Y + r.Max.Y) / 2), line * 0.9f, col);
        if (r.Max.X - r.Min.X > line + (15 * s))
            dl.AddText(new Vector2(r.Min.X + line + (13 * s), r.Min.Y + (4 * s)), col, BigLabel(big));
        if (!over)
            return;
        if (can)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        UiKit.WrapTip(tip);
    }

    public static bool Inside(Vector2 p, (Vector2 Min, Vector2 Max) r) => p.X >= r.Min.X && p.Y >= r.Min.Y && p.X <= r.Max.X && p.Y <= r.Max.Y;
}

/// <summary>Avisos que bajan por arriba de la escena: premios, corazones, piezas...</summary>
public sealed class ToastList
{
    private readonly List<(string Text, uint Color, FontAwesomeIcon Icon, float Start)> list = new();

    public void Add(string text, uint color, FontAwesomeIcon icon, float t)
    {
        if (list.Count > 0 && list[^1].Text == text && t - list[^1].Start < 1)
            return;
        list.Add((text, color, icon, t));
    }

    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, float t)
    {
        list.RemoveAll(x => t - x.Start > 5.5f || t < x.Start);
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var y = min.Y + line + (22 * s);
        foreach (var (text, color, icon, start) in list.Take(4))
        {
            var k = t - start;
            var a = Math.Clamp(MathF.Min(k * 5, (5.5f - k) * 2), 0, 1);
            var lines = UiKit.WrapToWidth(text, MathF.Min(size.X - (30 * s), 360 * s) - line - (24 * s));
            var box = new Vector2(lines.Max(l => ImGui.CalcTextSize(l).X) + line + (26 * s), (lines.Count * line) + (10 * s));
            var p = new Vector2(min.X + ((size.X - box.X) / 2), y - ((1 - a) * 12 * s));
            dl.AddRectFilled(p, p + box, Vg.Col(46, 34, 60, (int)(235 * a)), 10 * s);
            dl.AddRect(p, p + box, Vg.WithAlpha(color, a), 10 * s, ImDrawFlags.None, 2 * s);
            UiKit.RichIcon(dl, icon, p + new Vector2((10 * s) + (line / 2), box.Y / 2), line, Vg.WithAlpha(color, a));
            for (var i = 0; i < lines.Count; i++)
                dl.AddText(p + new Vector2(line + (17 * s), (5 * s) + (i * line)), Vg.Col(255, 250, 240, (int)(255 * a)), lines[i]);
            y += box.Y + (5 * s);
        }
    }
}
