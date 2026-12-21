using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Localization;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

public sealed partial class MainWindow
{
    private float styleHintHeight;

    /// <summary>
    /// La primera vez: un aro dorado que late alrededor del interruptor de estilo y un cartel debajo que explica
    /// que se puede cambiar entre el estilo Rústico y el Simple. Se quita con «Entendido» o usando el interruptor.
    /// </summary>
    private void StyleHint(Vector2 min, Vector2 max)
    {
        var pulse = 0.55f + (0.45f * MathF.Sin((float)ImGui.GetTime() * 4));
        var dl = ImGui.GetForegroundDrawList();
        var pad = new Vector2(4 * S);
        dl.AddRect(min - pad, max + pad, Vg.Col(255, 215, 100, (int)(255 * pulse)), 10 * S, ImDrawFlags.None, 2.5f * S);

        // El cartel va debajo del interruptor, sin salirse de la pantalla (si no cabe debajo, encima).
        var display = ImGui.GetIO().DisplaySize;
        var width = Math.Min(280 * S, display.X);
        var x = Math.Clamp(max.X - width, 0, Math.Max(0, display.X - width));
        var below = max.Y + (10 * S);
        var tall = styleHintHeight > 0 ? styleHintHeight : 160 * S;
        var fitsBelow = below + tall < display.Y;
        ImGui.SetNextWindowPos(fitsBelow ? new Vector2(x, below) : new Vector2(x, min.Y - (10 * S)), ImGuiCond.Always, new Vector2(0, fitsBelow ? 0 : 1));
        ImGui.SetNextWindowSize(new Vector2(width, 0), ImGuiCond.Always);
        var gold = new Vector4(1f, 0.85f, 0.4f, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10 * S, 8 * S));
        ImGui.PushStyleColor(ImGuiCol.Border, gold);
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking;
        if (ImGui.Begin("##pmogstylehint", flags))
        {
            // Flechita hacia el interruptor.
            var wp = ImGui.GetWindowPos();
            var mid = Math.Clamp((min.X + max.X) / 2, wp.X + (12 * S), wp.X + width - (12 * S));
            if (fitsBelow)
                ImGui.GetForegroundDrawList().AddTriangleFilled(new Vector2(mid - (7 * S), wp.Y), new Vector2(mid + (7 * S), wp.Y), new Vector2(mid, wp.Y - (8 * S)), Vg.Col(255, 215, 100));

            ImGui.PushTextWrapPos(width - (10 * S));
            ImGui.PushFont(UiBuilder.IconFont);
            ImGui.TextColored(gold, FontAwesomeIcon.Palette.ToIconString());
            ImGui.PopFont();
            ImGui.SameLine();
            ImGui.TextColored(gold, Loc.T("ui.hud_hint_title"));
            ImGui.TextWrapped(Loc.T("ui.hud_hint"));
            ImGui.TextDisabled(Loc.T("ui.hud_hint_guide"));
            ImGui.PopTextWrapPos();
            if (ImGui.Button(Loc.T("mini.move_ok")))
            {
                Config.StyleHintSeen = true;
                Config.Save();
            }

            styleHintHeight = ImGui.GetWindowHeight();
        }

        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
    }
}
