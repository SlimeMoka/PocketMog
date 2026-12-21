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
/// Huerto > Encargos: tres vecinos al día piden cosechas o platos. Pagan más que venderlo, dan sellos,
/// alguno enseña una receta secreta y, con 5 encargos, el vecino te da un título.
/// </summary>
public sealed partial class MainWindow
{
    private const int OrdersSub = 8;

    private string OrdersTabLabel()
    {
        var ready = Garden.OrdersReady;
        return ready > 0 ? Loc.T("order.tab_ready", ready) : Loc.T("order.tab");
    }

    private void DrawOrders()
    {
        var orders = Garden.TodayOrders;
        ImGui.TextColored(Dim, Loc.T("order.intro", OrderCatalog.BestFriend));
        ImGui.TextColored(Dim, Loc.T("order.reset", Hours((float)DailyCatalog.UntilReset(DateTime.UtcNow).TotalHours)));
        ImGui.TextColored(Gold, Loc.T("order.count", Garden.Data.OrdersDone));
        ImGui.Spacing();
        if (orders.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("order.none"));
            return;
        }

        var t = (float)Service.Now;
        var dl = ImGui.GetWindowDrawList();
        var portrait = new Vector2(70 * S, 78 * S);
        for (var i = 0; i < orders.Count; i++)
        {
            var o = orders[i];
            if (OrderCatalog.Neighbor(o.Neighbor) is not { } nb)
                continue;
            using var pid = ImRaii.PushId(i);
            if (i > 0)
            {
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            // Retrato del vecino (contento si ya le has entregado).
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(portrait);
            dl.AddRectFilled(pos, pos + portrait, Vg.Col(235, 225, 250, 40), 8 * S);
            var look = new MogLook(Stage.Adult, nb.Form, nb.Fur, nb.Pom, nb.Wings, "hat_none", "acc_none") { Body = BodyType.Round };
            var pose = MogPose.Neutral;
            pose.Bob = MathF.Sin((t * 2) + i) * 1.5f;
            pose.Eyes = o.Done ? Eyes.Happy : Eyes.Open;
            pose.Mouth = o.Done ? Mouth.Open : Mouth.Smile;
            dl.PushClipRect(pos, pos + portrait, true);
            MogPainter.Draw(new Vg(dl, pos + new Vector2(portrait.X / 2, portrait.Y - (4 * S)), 0.82f * S), look, pose, t);
            dl.PopClipRect();

            if (ImGui.GetContentRegionAvail().X > 280 * S)
                ImGui.SameLine();
            ImGui.BeginGroup();
            using (ImRaii.TextWrapPos(0))
            {
                var friend = Garden.Friendship(nb.Id);
                ImGui.TextColored(Gold, nb.Name);
                ImGui.SameLine();
                ImGui.TextColored(new Vector4(1f, 0.6f, 0.75f, 1), friend >= OrderCatalog.BestFriend ? Loc.T("order.best_friend") : Loc.T("order.friend", friend, OrderCatalog.BestFriend));
                ImGui.TextUnformatted(o.Done ? Loc.T("order.thanks_" + nb.Id) : Loc.T(o.Recipe != null ? "order.ask_recipe" : "order.ask_" + nb.Id));

                if (!o.Done)
                {
                    foreach (var w in o.Wants)
                    {
                        var have = Garden.HaveFor(w);
                        var name = w.IsDish ? Loc.T("item." + w.Item) : Loc.T("crop." + w.Item);
                        var q = !w.IsDish && w.MinQuality > CropQuality.Normal ? " (" + Loc.T("order.min_q", Loc.T("garden.q" + (int)w.MinQuality)) + ")" : string.Empty;
                        ImGui.TextColored(have >= w.Count ? Good : Bad, Loc.T("order.want", w.Count, name + q, have));
                    }
                }

                var reward = Loc.T("order.reward", o.Nuts, o.Stamps);
                if (o.Recipe != null)
                    reward += " · " + Loc.T("order.reward_recipe", Loc.T("item.dish_" + o.Recipe));
                ImGui.TextColored(o.Done ? Dim : new Vector4(0.6f, 0.75f, 1f, 1), reward);

                if (!o.Done)
                {
                    var can = Garden.CanDeliver(o);
                    using (ImRaii.Disabled(!can))
                    {
                        if (IconButton(FontAwesomeIcon.HandHolding, Loc.T("order.deliver")))
                        {
                            var recipe = o.Recipe;
                            ShowGarden(Garden.Deliver(i), recipe != null ? Loc.T("order.done_recipe", nb.Name, Loc.T("item.dish_" + recipe)) : Loc.T("order.done", nb.Name, o.Nuts, o.Stamps));
                        }
                    }

                    if (!can && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                        WrapTip(Loc.T("order.missing"));
                }
            }

            ImGui.EndGroup();
        }
    }
}
