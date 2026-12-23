using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Parte Colmenas de Huerto > Cultivar: las tres colmenas, su miel y lo que las hace trabajar más.</summary>
public sealed partial class MainWindow
{
    private void CollectHoney(int slot)
    {
        var got = Garden.CollectHoney(slot);
        if (got.Count == 0)
            return;
        var names = got.OrderBy(g => g.Key).Select(g => $"{Loc.T("crop.honey")}{(g.Key == CropQuality.Normal ? string.Empty : $" ({Loc.T("garden.q" + (int)g.Key)})")} x{g.Value}");
        message = Loc.T("hive.collected", string.Join(", ", names));
        messageUntil = DateTime.UtcNow.AddSeconds(5);
    }

    private void DrawHives()
    {
        if (!Fold("hives", Loc.T("hive.tab"), FontAwesomeIcon.Archway, Loc.T("garden.note_plots", Garden.Hives.Count, HiveCatalog.Max)))
            return;
        using (var grid = Cards("##hives", 262, HiveCatalog.Max))
        {
            if (grid.Open)
            {
                for (var i = 0; i < HiveCatalog.Max; i++)
                {
                    using var id = ImRaii.PushId("hive" + i);
                    HiveCard(grid, i);
                }
            }
        }

        ImGui.TextColored(Dim, Garden.GrownTrees > 0 ? Loc.T("hive.speed", Garden.GrownTrees, $"{(Garden.BeeSpeed - 1) * 100:0}") : Loc.T("hive.speed_none", $"{HiveCatalog.PerTree * 100:0}"));
    }

    /// <summary>Una colmena: tarros listos y lo que falta, o lo que cuesta si aún no es tuya.</summary>
    private void HiveCard(CardGrid grid, int i)
    {
        var mine = i < Garden.Hives.Count;
        var next = i == Garden.Hives.Count;
        var level = HiveCatalog.Level(i);
        var open = Garden.Level >= level;
        var ready = mine ? Garden.Hives[i].Ready : 0;
        using var card = grid.Next(ready > 0);
        card.Body(
            56 * S,
            SideWidth(Loc.T("hive.collect"), Loc.T("shop.buy")),
            () =>
            {
                var size = new Vector2(56, 56) * S;
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(size);
                var dl = ImGui.GetWindowDrawList();
                dl.PushClipRect(pos, pos + size, true);
                GardenPainter.IconGround(dl, pos, pos + size);
                var v = new Vg(dl, new Vector2(pos.X + (size.X * 0.48f), pos.Y + (size.Y * 0.93f)), size.Y / 72f);
                GardenPainter.Hive(v, i, ready, Time);
                if (mine)
                    GardenPainter.HiveBees(v, i, Time, true);
                dl.PopClipRect();
                if (!mine)
                    dl.AddRectFilled(pos, pos + size, Vg.Col(20, 20, 30, 110), 3);
                dl.AddRect(pos, pos + size, Vg.Col(0, 0, 0, 120), 3, ImDrawFlags.None, 1);
            },
            () =>
            {
                ImGui.TextUnformatted(Loc.T("hive.kind" + i));
                if (!mine)
                {
                    ImGui.TextColored(open ? Dim : Bad, open ? Loc.T(next ? "hive.buyable" : "hive.first") : Loc.T("hive.needs_level", level));
                    return;
                }

                ImGui.TextColored(ready > 0 ? Good : Dim, Loc.T("hive.ready", ready, HiveCatalog.Cap));
                if (ready >= HiveCatalog.Cap)
                {
                    ImGui.TextColored(Bad, Loc.T("hive.full"));
                    return;
                }

                var left = Garden.HoneyLeft(i);
                Bars.Progress(1 - (left * Garden.BeeSpeed / HiveCatalog.Hours), new Vector2(ImGui.GetContentRegionAvail().X, 7 * S), Vg.Col(255, 184, 56));
                ImGui.TextColored(Dim, Loc.T("hive.next", GardenView.GardenTime(left)));
            },
            mine
                ? () =>
                {
                    if (SideButton(Loc.T("hive.collect"), ready > 0, ready > 0))
                        CollectHoney(i);
                }
                : () =>
                {
                    var price = HiveCatalog.Price(i);
                    SidePrice(NutIcon, price.ToString(), Sim.Profile.Nuts >= price ? Gold : Bad);
                    if (SideButton(Loc.T("shop.buy"), open && next, open && next && Sim.Profile.Nuts >= price))
                        ShowGarden(Garden.BuyHive(), Loc.T("hive.bought"));
                });
    }
}
