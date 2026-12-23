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
    /// <summary>Reclutar gasta muchas nueces: hay que pulsar dos veces.</summary>
    private DateTime recruitUntil;

    /// <summary>Las mejoras también son caras: hay que pulsar dos veces.</summary>
    private DateTime upgradeUntil;

    private void DrawButler()
    {
        var g = Garden.Data;
        var parts = Sim.Adventure.Data.PaissaParts;

        var t = (float)Service.Now;
        using (var card = Card("butler", true))
        {
            // En una columna estrecha (huerto en grande), el retrato encoge para dejarle sitio al texto.
            var k = ImGui.GetContentRegionAvail().X < 330 * S ? 0.52f : 1;
            card.Body(126 * S * k, 0, () => ButlerPortrait(t, S * k), () =>
            {
                ImGui.TextColored(Gold, Loc.T(g.Butler ? "butler.title_have" : "butler.title"));
                if (!g.Butler)
                {
                    ImGui.TextWrapped(Loc.T("butler.intro"));
                    return;
                }

                ImGui.TextWrapped(Loc.T("butler.working"));
                var status = Garden.ButlerTarget < 0 ? "butler.status_sing" : Garden.ButlerWatering ? "butler.status_water" : Garden.ButlerCleaning ? "butler.status_pests" : "butler.status_going";
                ImGui.TextColored(Garden.ButlerTarget >= 0 ? Good : Dim, Loc.T(status));
                ImGui.TextColored(Dim, Loc.T("butler.count", g.ButlerHarvests));
                if (g.ButlerWaterings > 0)
                    ImGui.TextColored(Dim, Loc.T("butler.saved_count", g.ButlerWaterings));
                if (g.ButlerCleanings > 0)
                    ImGui.TextColored(Dim, Loc.T("butler.clean_count", g.ButlerCleanings));
                if (g.ButlerAway > 0)
                    ImGui.TextColored(Dim, Loc.T("butler.away", g.ButlerAway));
                if (g.ButlerWaterAway > 0)
                    ImGui.TextColored(Dim, Loc.T("butler.away_water", g.ButlerWaterAway));
            });
        }

        ImGui.Spacing();
        if (g.Butler)
        {
            ButlerUpgradesPanel(t);
            ImGui.Spacing();
            PaissaWardrobe();
            return;
        }

        // Los cinco objetos: cuáles tiene y dónde salen.
        Section(Loc.T("butler.parts", parts.Count, AdventureCatalog.PaissaParts.Length), FontAwesomeIcon.Feather);
        using (var grid = Cards("##butlerparts", 285, 2))
        {
            if (grid.Open)
            {
                foreach (var (id, places, chance) in AdventureCatalog.PaissaParts)
                {
                    var have = parts.Contains(id);
                    using var card = grid.Next(have);
                    card.Body(48 * S, 0, () => ButlerIcon(id, have, t), () =>
                    {
                        ImGui.TextColored(have ? Good : NameColor, Loc.T("pp." + id));
                        var where = string.Join(", ", places.Select(p => Loc.T("butler.place", Loc.T("adv.place." + p), AdventureCatalog.Place(p)?.Level ?? 0)));
                        ImGui.TextColored(Dim, have ? Loc.T("butler.have") : Loc.T("butler.where", where, (int)Math.Round(chance * 100)));
                        ImGui.TextColored(new Vector4(0.6f, 0.84f, 1f, 1), Loc.T("pp." + id + ".desc"));
                    });
                }
            }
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
            if (ActionButton(FontAwesomeIcon.Feather, Loc.T(sure ? "butler.sure" : "butler.recruit"), ready))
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

    /// <summary>Las tres mejoras del Paissa: qué hace cada una, cuáles tiene y lo que cuesta la siguiente.</summary>
    private void ButlerUpgradesPanel(float t)
    {
        var level = Garden.Data.ButlerLevel;
        Section(Loc.T("butler.up_title", level, GardenSim.ButlerUpgrades.Length), FontAwesomeIcon.ArrowCircleUp);
        using var grid = Cards("##butlerups", 4000, 1);
        if (!grid.Open)
            return;
        for (var i = 0; i < GardenSim.ButlerUpgrades.Length; i++)
        {
            var (id, nuts, rarity, count) = GardenSim.ButlerUpgrades[i];
            using var pid = ImRaii.PushId(id);
            var have = level > i;
            var next = level == i;
            using var card = grid.Next(next);
            card.Body(48 * S, 0, () => ButlerIcon("bu_" + id, true, t), () =>
            {
                ImGui.TextColored(have ? Good : next ? NameColor : Dim, Loc.T("butler.up." + id));
                ImGui.TextColored(Dim, Loc.T("butler.up." + id + ".desc"));
                if (next)
                {
                    var treasures = Garden.TreasuresFor(rarity);
                    ImGui.TextColored(treasures >= count ? Good : Bad, Loc.T("butler.up_t_" + rarity.ToString().ToLowerInvariant(), count, treasures));
                    ImGui.TextUnformatted(Loc.T("butler.price"));
                    ImGui.SameLine();
                    NutIcon();
                    ImGui.SameLine();
                    ImGui.TextColored(Sim.Profile.Nuts >= nuts ? Gold : Bad, nuts.ToString());
                    var ready = Garden.CanUpgradeButler;
                    var sure = DateTime.UtcNow < upgradeUntil;
                    using (ImRaii.Disabled(!ready))
                    {
                        if (IconButton(FontAwesomeIcon.ArrowCircleUp, Loc.T(sure ? "butler.sure" : "butler.up_buy")))
                        {
                            if (sure)
                            {
                                upgradeUntil = DateTime.MinValue;
                                ShowGarden(Garden.UpgradeButler(), Loc.T("butler.up_done", Loc.T("butler.up." + id)));
                            }
                            else
                            {
                                upgradeUntil = DateTime.UtcNow.AddSeconds(5);
                            }
                        }
                    }

                    if (!ready && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                        WrapTip(Loc.T(treasures < count ? "butler.up_need_treasures" : "butler.need_nuts"));
                }
                else if (!have)
                {
                    ImGui.TextColored(Dim, Loc.T("butler.up_locked"));
                }
            }, !have ? null : SideDone);
        }
    }

    /// <summary>El Paissa en su rincón del huerto, con marco.</summary>
    private void ButlerPortrait(float t, float S)
    {
        var box = new Vector2(120 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(box);
        var dl = ImGui.GetWindowDrawList();
        var end = pos + box;
        dl.AddRectFilled(pos - new Vector2(2.4f * S), end + new Vector2(2.4f * S), Vg.Col(36, 20, 22), 5 * S);
        var (sky, low) = (Vg.Col(150, 206, 240), Vg.Col(232, 244, 222));
        dl.AddRectFilledMultiColor(pos, end - new Vector2(0, 24 * S), sky, sky, low, low);
        var (grass, dark) = (Vg.Col(146, 204, 106), Vg.Col(104, 164, 86));
        dl.AddRectFilledMultiColor(new Vector2(pos.X, end.Y - (26 * S)), end, grass, grass, dark, dark);
        dl.PushClipRect(pos, end, true);
        var v = new Vg(dl, new Vector2(pos.X + (box.X / 2), end.Y - (26 * S)), S);
        for (var i = 0; i < 9; i++)
        {
            var x = -56 + (i * 14);
            v.Line(x, 1, x - 2, -5, Vg.Col(104, 164, 86), 1.6f);
            v.Line(x, 1, x + 2, -6, Vg.Col(128, 188, 98), 1.6f);
        }

        foreach (var (x, y) in new[] { (-46f, 12f), (44f, 8f), (-30f, 20f), (38f, 20f) })
        {
            for (var i = 0; i < 5; i++)
            {
                var (s, c) = MathF.SinCos(i * MathF.Tau / 5);
                v.Circle(x + (c * 2.4f), y + (s * 2.4f), 1.6f, Vg.Col(255, 246, 250));
            }

            v.Circle(x, y, 1.5f, Vg.Col(255, 210, 90));
        }

        var pose = !Garden.Data.Butler ? PaissaPainter.Pose.Idle : Garden.ButlerTarget >= 0 ? PaissaPainter.Pose.Walk : PaissaPainter.Pose.Sing;
        PaissaPainter.Draw(new Vg(dl, new Vector2(pos.X + (box.X / 2), end.Y - (13 * S)), 1.6f * S), pose, t, false, 0, null, 0, Garden.Data.ButlerSkin);
        dl.PopClipRect();
        dl.AddRect(pos - new Vector2(S), end + new Vector2(S), Vg.Col(236, 192, 104), 4 * S, ImDrawFlags.None, 2 * S);
    }

    /// <summary>Icono de un objeto del mayordomo; sin encontrar, solo la interrogación.</summary>
    private static void ButlerIcon(string id, bool have, float t)
    {
        var size = 46 * S;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        var dl = ImGui.GetWindowDrawList();
        Slot(dl, pos, pos + new Vector2(size), have);
        if (have)
            PaissaPainter.PartIcon(new Vg(dl, pos + new Vector2(size / 2), size / 34f), id, t);
        else
            Unknown(dl, pos + new Vector2(size / 2), size * 0.5f);
    }

}
