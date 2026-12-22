using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Qué mostrar de una lista: todo, solo lo desbloqueado o solo lo que falta.</summary>
public enum ListShow
{
    All,
    Unlocked,
    Locked,
}

/// <summary>
/// Barra de filtro para listas largas (tienda, logros, adornos): tres botones Todo / Desbloqueados / Por desbloquear
/// con su cuenta, y un buscador con lupa que ignora mayúsculas y tildes.
/// </summary>
public sealed class ListFilter
{
    private string search = string.Empty;
    private string folded = string.Empty;

    public ListShow Show { get; private set; } = ListShow.All;

    /// <summary>Hay texto en el buscador.</summary>
    public bool Searching => folded.Length > 0;

    /// <summary>Cuenta de lo que se ha dibujado en este fotograma (para el «no hay nada»).</summary>
    public int Shown { get; private set; }

    /// <summary>Dibuja la barra. <paramref name="unlocked"/> y <paramref name="total"/> son para las cuentas de los botones.</summary>
    public void Draw(string id, int unlocked, int total, string? hint = null)
    {
        using var pid = ImRaii.PushId(id);
        Shown = 0;

        // Botones tipo píldora.
        var labels = new[]
        {
            (ListShow.All, FontAwesomeIcon.ThList, Loc.T("filter.all"), total),
            (ListShow.Unlocked, FontAwesomeIcon.LockOpen, Loc.T("filter.unlocked"), unlocked),
            (ListShow.Locked, FontAwesomeIcon.Lock, Loc.T("filter.locked"), total - unlocked),
        };
        foreach (var (show, icon, label, count) in labels)
        {
            var on = Show == show;
            using (ImRaii.PushColor(ImGuiCol.Button, on ? new Vector4(0.85f, 0.66f, 0.25f, 0.9f) : new Vector4(1, 1, 1, 0.07f)))
            using (ImRaii.PushColor(ImGuiCol.ButtonHovered, on ? new Vector4(0.92f, 0.72f, 0.3f, 1) : new Vector4(1, 1, 1, 0.14f)))
            using (ImRaii.PushColor(ImGuiCol.Text, on ? new Vector4(0.15f, 0.1f, 0.05f, 1) : new Vector4(0.9f, 0.9f, 0.9f, 1)))
            using (ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, 12 * S))
            {
                string iconText;
                using (ImRaii.PushFont(UiBuilder.IconFont))
                    iconText = icon.ToIconString();
                var text = $"{label} ({count})";
                var iconW = 0f;
                using (ImRaii.PushFont(UiBuilder.IconFont))
                    iconW = ImGui.CalcTextSize(iconText).X;
                var size = new Vector2(iconW + ImGui.CalcTextSize(text).X + (22 * S), ImGui.GetFrameHeight());
                UiKit.WrapIfNeeded(size.X);
                var pos = ImGui.GetCursorScreenPos();
                if (UiKit.Button("##" + show, size))
                    Show = show;
                var dl = ImGui.GetWindowDrawList();
                var col = ImGui.GetColorU32(ImGuiCol.Text);
                var y = pos.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2);
                using (ImRaii.PushFont(UiBuilder.IconFont))
                    dl.AddText(new Vector2(pos.X + (8 * S), y), col, iconText);
                dl.AddText(new Vector2(pos.X + (14 * S) + iconW, y), col, text);
            }

            ImGui.SameLine(0, 4 * S);
        }

        // Buscador con lupa.
        ImGui.SameLine(0, 10 * S);
        var avail = ImGui.GetContentRegionAvail().X;
        if (avail < 170 * S)
        {
            ImGui.NewLine();
            avail = ImGui.GetContentRegionAvail().X;
        }

        var width = Math.Clamp(avail - (search.Length > 0 ? 34 * S : 0), 120 * S, 260 * S);
        var boxPos = ImGui.GetCursorScreenPos();
        var pad = ImGui.GetStyle().FramePadding;
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(pad.X + (24 * S), pad.Y)))
        using (ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, 12 * S))
        {
            ImGui.SetNextItemWidth(width);
            if (ImGui.InputTextWithHint("##search", hint ?? Loc.T("filter.search"), ref search, 60))
                folded = Fold(search);
        }

        var dl2 = ImGui.GetWindowDrawList();
        using (ImRaii.PushFont(UiBuilder.IconFont))
            dl2.AddText(boxPos + new Vector2(8 * S, pad.Y), ImGui.GetColorU32(ImGuiCol.TextDisabled), FontAwesomeIcon.Search.ToIconString());

        if (search.Length > 0)
        {
            ImGui.SameLine(0, 4 * S);
            if (IconOnly(FontAwesomeIcon.Times, "clear", Loc.T("filter.clear")))
            {
                search = string.Empty;
                folded = string.Empty;
            }
        }
    }

    /// <summary>¿Se muestra esta fila? <paramref name="texts"/>: nombre y lo que se pueda buscar (descripción, tipo...).</summary>
    public bool Matches(bool unlocked, params string?[] texts)
    {
        if (Show == ListShow.Unlocked && !unlocked)
            return false;
        if (Show == ListShow.Locked && unlocked)
            return false;
        if (folded.Length > 0)
        {
            var found = false;
            foreach (var t in texts)
            {
                if (t != null && Fold(t).Contains(folded, StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                return false;
        }

        Shown++;
        return true;
    }

    /// <summary>Mensaje si el filtro lo ha dejado todo fuera.</summary>
    public void DrawEmpty()
    {
        if (Shown > 0)
            return;
        ImGui.Spacing();
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Dim, FontAwesomeIcon.SearchMinus.ToIconString());
        ImGui.SameLine();
        ImGui.TextColored(Dim, Loc.T(Searching ? "filter.none_search" : "filter.none"));
    }

    /// <summary>Minúsculas y sin tildes, para que «cafe» encuentre «Café».</summary>
    private static string Fold(string s)
    {
        var d = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        return sb.ToString();
    }
}
