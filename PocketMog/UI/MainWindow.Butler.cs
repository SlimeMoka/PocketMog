using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Pestaña Mayordomo del huerto: los cinco objetos de aventura que hacen falta, el precio y el botón para reclutar
/// al Paissa; y, una vez reclutado, qué está haciendo y cuánto ha recogido.
/// </summary>
public sealed partial class MainWindow
{
    private const int ButlerSub = 6;

    /// <summary>Reclutar gasta 3000 nueces: hay que pulsar dos veces.</summary>
    private DateTime recruitUntil;

    private string ButlerTabLabel() => Loc.T("butler.tab");

    private void DrawButler()
    {
        var g = Garden.Data;
        var parts = Sim.Adventure.Data.PaissaParts;

        // El Paissa a la izquierda y el texto a la derecha (debajo si la ventana es estrecha).
        var box = new Vector2(120 * S, 120 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(box);
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(pos, pos + box, Vg.Col(225, 240, 205, 255), 10 * S);
        dl.AddRectFilled(pos + new Vector2(0, box.Y - (22 * S)), pos + box, Vg.Col(150, 200, 110), 10 * S, ImDrawFlags.RoundCornersBottom);
        var t = (float)Service.Now;
        var pose = !g.Butler ? PaissaPainter.Pose.Idle
            : Garden.ButlerTarget >= 0 ? PaissaPainter.Pose.Walk
            : PaissaPainter.Pose.Sing;
        var v = new Vg(dl, pos + new Vector2(box.X / 2, box.Y - (14 * S)), 1.65f * S);
        PaissaPainter.Draw(v, pose, t, false, 0);

        if (ImGui.GetContentRegionAvail().X > 300 * S)
            ImGui.SameLine();
        ImGui.BeginGroup();
        using (ImRaii.TextWrapPos(0))
        {
            ImGui.TextColored(Gold, Loc.T(g.Butler ? "butler.title_have" : "butler.title"));
            if (g.Butler)
            {
                ImGui.TextWrapped(Loc.T("butler.working"));
                ImGui.TextColored(Garden.ButlerTarget >= 0 ? Good : Dim, Loc.T(Garden.ButlerTarget >= 0 ? "butler.status_going" : "butler.status_sing"));
                ImGui.TextColored(Dim, Loc.T("butler.count", g.ButlerHarvests));
                if (g.ButlerAway > 0)
                    ImGui.TextColored(Dim, Loc.T("butler.away", g.ButlerAway));
            }
            else
            {
                ImGui.TextWrapped(Loc.T("butler.intro"));
            }
        }

        ImGui.EndGroup();
        if (g.Butler)
            return;

        // Los cinco objetos: cuáles tiene y dónde salen.
        Section(Loc.T("butler.parts", parts.Count, AdventureCatalog.PaissaParts.Length), FontAwesomeIcon.Feather);
        var icon = 34 * S;
        foreach (var (id, places, chance) in AdventureCatalog.PaissaParts)
        {
            using var pid = ImRaii.PushId(id);
            var have = parts.Contains(id);
            var ip = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(icon));
            dl.AddRectFilled(ip, ip + new Vector2(icon), have ? Vg.Col(255, 230, 150, 60) : Vg.Col(255, 255, 255, 14), 6 * S);
            var iv = new Vg(dl, ip + new Vector2(icon / 2), icon / 32f);
            if (have)
            {
                PaissaPainter.PartIcon(iv, id, t);
            }
            else
            {
                // Sin encontrar: solo la silueta en gris.
                using (ImRaii.PushColor(ImGuiCol.Text, Dim))
                    dl.AddText(ip + new Vector2((icon - ImGui.CalcTextSize("?").X) / 2, (icon - ImGui.GetTextLineHeight()) / 2), Vg.Col(170, 170, 180), "?");
            }

            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextColored(have ? Good : new Vector4(0.9f, 0.9f, 0.92f, 1), (have ? "* " : string.Empty) + Loc.T("pp." + id));
            var where = string.Join(", ", places.Select(p => Loc.T("butler.place", Loc.T("adv.place." + p), AdventureCatalog.Place(p)?.Level ?? 0)));
            ImGui.TextColored(Dim, have ? Loc.T("butler.have") : Loc.T("butler.where", where, (int)Math.Round(chance * 100)));
            ImGui.EndGroup();
            if (ImGui.IsItemHovered())
                WrapTip(Loc.T("pp." + id + ".desc"));
        }

        ImGui.Spacing();
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("butler.hint"));

        // Precio y botón.
        ImGui.Spacing();
        ImGui.TextUnformatted(Loc.T("butler.price"));
        ImGui.SameLine();
        NutIcon();
        ImGui.SameLine();
        ImGui.TextColored(Sim.Profile.Nuts >= GardenSim.ButlerPrice ? Gold : Bad, GardenSim.ButlerPrice.ToString());
        var ready = Garden.CanRecruitButler;
        var sure = DateTime.UtcNow < recruitUntil;
        using (ImRaii.Disabled(!ready))
        {
            if (IconButton(FontAwesomeIcon.Feather, Loc.T(sure ? "butler.sure" : "butler.recruit")))
            {
                if (sure)
                {
                    recruitUntil = DateTime.MinValue;
                    ShowGarden(Garden.RecruitButler(), Loc.T("butler.done"));
                }
                else
                {
                    recruitUntil = DateTime.UtcNow.AddSeconds(5);
                }
            }
        }

        if (!ready && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            WrapTip(Loc.T(parts.Count < AdventureCatalog.PaissaParts.Length ? "butler.need_parts" : "butler.need_nuts"));
    }
}
