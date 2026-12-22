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
/// Pueblo > Encargos: tres vecinos al día piden cosechas o platos. Pagan más que venderlo, dan sellos,
/// alguno enseña una receta secreta y, con 5 encargos, el vecino te da un título.
/// </summary>
public sealed partial class MainWindow
{
    private string OrdersTabLabel()
    {
        var ready = Garden.OrdersReady;
        return ready > 0 ? Loc.T("order.tab_ready", ready) : Loc.T("order.tab");
    }

    private void DrawOrders()
    {
        var orders = Garden.TodayOrders;
        DotLine(
            0,
            new DotPart(Loc.T("order.reset", Hours((float)DailyCatalog.UntilReset(DateTime.UtcNow).TotalHours)), Dim),
            new DotPart(Loc.T("order.count", Garden.Data.OrdersDone), Gold));
        ImGui.Spacing();
        if (orders.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("order.none"));
            return;
        }

        var deliver = Loc.T("order.deliver");
        using var grid = Cards("##orders", 420, 2);
        if (!grid.Open)
            return;
        for (var i = 0; i < orders.Count; i++)
        {
            var o = orders[i];
            if (OrderCatalog.Neighbor(o.Neighbor) is not { } nb)
                continue;
            using var pid = ImRaii.PushId(i);
            var index = i;
            var can = !o.Done && Garden.CanDeliver(o);
            using var card = grid.Next(can);
            card.Body(
                PortraitSize.X * S,
                SideWidth(deliver),
                () => NeighborPortrait(nb, o.Done, index),
                () => OrderInfo(o, nb),
                () =>
                {
                    if (o.Done)
                    {
                        SideDone();
                        return;
                    }

                    if (SideButton(deliver, can, true))
                    {
                        var recipe = o.Recipe;
                        ShowGarden(Garden.Deliver(index), recipe != null ? Loc.T("order.done_recipe", nb.Name, Loc.T("item.dish_" + recipe)) : Loc.T(o.Stamps == 1 ? "order.done_1" : "order.done", nb.Name, o.Nuts, o.Stamps));
                    }

                    if (!can && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                        WrapTip(Loc.T("order.missing"));
                });
        }
    }

    /// <summary>Quién lo pide, qué dice, lo que quiere (verde si ya lo tienes, rojo si falta) y lo que paga.</summary>
    private void OrderInfo(OrderData o, NeighborDef nb)
    {
        var friend = Garden.Friendship(nb.Id);
        ImGui.TextColored(Gold, nb.Name);
        InlineText(new Vector4(1f, 0.6f, 0.75f, 1), friend >= OrderCatalog.BestFriend ? Loc.T("order.best_friend") : Loc.T("order.friend", friend, OrderCatalog.BestFriend));
        ImGui.TextUnformatted(o.Done ? Loc.T("order.thanks_" + nb.Id) : Loc.T(o.Recipe != null ? "order.ask_recipe" : "order.ask_" + nb.Id));
        if (!o.Done)
        {
            DotLine(0, o.Wants.Select(w =>
            {
                var have = Garden.HaveFor(w);
                var name = w.IsDish ? Loc.T("item." + w.Item) : IngredientName(w.Item);
                var q = !w.IsDish && w.MinQuality > CropQuality.Normal ? " (" + Loc.T("order.min_q", w.IsFish ? Loc.T("fish.q." + ((FishQuality)w.MinQuality).ToString().ToLowerInvariant()) : Loc.T("garden.q" + (int)w.MinQuality)) + ")" : string.Empty;
                return new DotPart(Loc.T("order.want", w.Count, name + q, have), have >= w.Count ? Good : Bad);
            }).ToArray());
        }

        var reward = Loc.T(o.Stamps == 1 ? "order.reward_1" : "order.reward", o.Nuts, o.Stamps);
        if (o.Recipe != null)
            reward += " · " + Loc.T("order.reward_recipe", Loc.T("item.dish_" + o.Recipe));
        ImGui.TextColored(o.Done ? Dim : new Vector4(0.6f, 0.75f, 1f, 1), reward);
    }
}
