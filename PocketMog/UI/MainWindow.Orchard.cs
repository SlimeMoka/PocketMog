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

/// <summary>Pestaña Árboles del huerto: los dos huecos de árbol frutal y los diez árboles.</summary>
public sealed partial class MainWindow
{
    private const int OrchardSub = 5;

    /// <summary>Hueco que se va a arrancar (hay que pulsar dos veces) y hasta cuándo vale.</summary>
    private int uprootSlot = -1;
    private DateTime uprootUntil;

    /// <summary>La pestaña dice cuánta fruta hay lista, si hay.</summary>
    private string OrchardTabLabel()
    {
        var ready = Garden.Orchard.Sum(o => o.Ready);
        return ready > 0 ? Loc.T("orchard.tab_ready", ready) : Loc.T("orchard.tab");
    }

    private void CollectTree(int slot)
    {
        var (fruit, seeds) = Garden.CollectTree(slot);
        if (fruit.Count == 0)
            return;
        var names = fruit.GroupBy(f => (f.Crop, f.Quality)).Select(g =>
            $"{Loc.T("crop." + g.Key.Crop)}{(g.Key.Quality == CropQuality.Normal ? string.Empty : $" ({Loc.T("garden.q" + (int)g.Key.Quality)})")} x{g.Sum(x => x.Amount)}");
        message = Loc.T("orchard.collected", string.Join(", ", names)) + (seeds > 0 ? " " + Loc.T("orchard.collected_seeds", seeds, Loc.T("crop." + fruit[0].Crop)) : string.Empty);
        messageUntil = DateTime.UtcNow.AddSeconds(5);
    }

    private void DrawOrchard()
    {
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("orchard.hint"));

        // Mover los huecos de árbol por la escena, como los muebles (también mueve los adornos).
        if (IconButton(gardenArranging ? FontAwesomeIcon.Check : FontAwesomeIcon.ArrowsAlt, Loc.T(gardenArranging ? "decor.done" : "orchard.move")))
            gardenArranging = !gardenArranging;
        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("orchard.move_tip"));
        if (Enumerable.Range(0, GardenCatalog.OrchardSlots).Any(i => Garden.Data.Moved.ContainsKey("orchard" + i)))
        {
            ImGui.SameLine();
            if (IconButton(FontAwesomeIcon.Undo, Loc.T("orchard.move_reset")))
            {
                for (var i = 0; i < GardenCatalog.OrchardSlots; i++)
                    Garden.Data.Moved.Remove("orchard" + i);
                Sim.Touch();
            }
        }

        if (gardenArranging)
            ImGui.TextColored(Gold, Loc.T("orchard.move_hint"));

        // Los dos huecos.
        for (var slot = 0; slot < GardenCatalog.OrchardSlots; slot++)
        {
            using var id = ImRaii.PushId("orch" + slot);
            var tree = Garden.Orchard[slot];
            Section(Loc.T("orchard.slot", slot + 1), FontAwesomeIcon.Tree);
            var size = new Vector2(64, 64) * S;
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilledMultiColor(pos, pos + size, Vg.Col(170, 215, 245), Vg.Col(170, 215, 245), Vg.Col(120, 180, 100), Vg.Col(120, 180, 100));
            dl.PushClipRect(pos, pos + size, true);
            var v = new Vg(dl, new Vector2(pos.X + (size.X / 2), pos.Y + (size.Y * 0.92f)), size.Y / 130f);
            if (tree.Tree == null)
            {
                v.Scale = size.Y / 50f;
                GardenPainter.OrchardEmpty(v, Time);
            }
            else
            {
                GardenPainter.FruitTree(v, tree.Tree, Garden.TreeProgress(slot), tree.Ready, Time);
            }

            dl.PopClipRect();
            ImGui.SameLine();
            ImGui.BeginGroup();
            if (GardenCatalog.Tree(tree.Tree) is not { } def)
            {
                ImGui.TextColored(Dim, Loc.T("orchard.empty"));
                var free = GardenCatalog.Trees.Where(d => Garden.HasTree(d.Id) && !Garden.TreeInUse(d.Id)).ToList();
                if (free.Count == 0)
                {
                    ImGui.TextColored(Dim, Loc.T("orchard.none_free"));
                }
                else
                {
                    ImGui.TextUnformatted(Loc.T("orchard.choose"));
                    foreach (var d in free)
                    {
                        WrapIfNeeded(ImGui.CalcTextSize(Loc.T("item." + d.Id)).X + (20 * S));
                        if (SmallButton(Loc.T("item." + d.Id)))
                        {
                            if (Garden.PlantTree(slot, d.Id))
                            {
                                message = Loc.T("orchard.planted", Loc.T("item." + d.Id), GardenView.GardenTime(d.GrowHours));
                                messageUntil = DateTime.UtcNow.AddSeconds(5);
                            }
                        }

                        ImGui.SameLine();
                    }

                    ImGui.NewLine();
                }
            }
            else
            {
                ImGui.TextUnformatted(Loc.T("item." + def.Id));
                if (!Garden.TreeGrown(slot))
                {
                    var p = Garden.TreeProgress(slot);
                    ImGui.ProgressBar(p, new Vector2(200 * S, 8 * S), string.Empty);
                    ImGui.TextColored(Dim, Loc.T("orchard.growing", $"{p * 100:0}", GardenView.GardenTime(Garden.TreeLeft(slot))));
                }
                else
                {
                    ImGui.TextColored(tree.Ready > 0 ? Good : Dim, Loc.T("orchard.ready", tree.Ready, def.Cap));
                    ImGui.SameLine();
                    ImGui.TextColored(Dim, tree.Ready < def.Cap ? Loc.T("orchard.next", GardenView.GardenTime(Garden.TreeLeft(slot))) : Loc.T("orchard.full"));
                    using (ImRaii.Disabled(tree.Ready == 0))
                    {
                        if (SmallButton(Loc.T("orchard.collect")))
                            CollectTree(slot);
                    }

                    ImGui.SameLine();
                }

                // Arrancar: hay que pulsar dos veces (el árbol vuelve a empezar de cero si se replanta).
                var confirming = uprootSlot == slot && DateTime.UtcNow < uprootUntil;
                if (SmallButton(Loc.T(confirming ? "orchard.uproot_sure" : "orchard.uproot")))
                {
                    if (confirming)
                    {
                        Garden.UprootTree(slot);
                        uprootSlot = -1;
                    }
                    else
                    {
                        uprootSlot = slot;
                        uprootUntil = DateTime.UtcNow.AddSeconds(4);
                    }
                }

                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(Loc.T("orchard.uproot_tip"));
            }

            ImGui.EndGroup();
        }

        // Los diez árboles.
        Section(Loc.T("orchard.all"), FontAwesomeIcon.Leaf);
        foreach (var def in GardenCatalog.Trees)
        {
            if (Catalog.Get(def.Id) is not { } item)
                continue;
            using var id = ImRaii.PushId(def.Id);
            var size = new Vector2(64, 64) * S;
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            var owned = Garden.HasTree(def.Id);
            var dl = ImGui.GetWindowDrawList();
            GardenPainter.TreeIcon(dl, pos, pos + size, def.Id, Time);
            if (!owned)
                dl.AddRectFilled(pos, pos + size, Vg.Col(20, 20, 30, 110), 3);
            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextUnformatted(Loc.T("item." + def.Id));
            var amount = def.Fruits > 1 ? $"{def.Fruits} " : string.Empty;
            ImGui.TextColored(BonusColor, Loc.T("orchard.gives", amount + Loc.T("crop." + def.Fruit), GardenView.GardenTime(def.FruitHours), def.Cap));
            ImGui.TextColored(Dim, Loc.T("orchard.grows", GardenView.GardenTime(def.GrowHours), $"{def.SeedChance * 100:0}"));
            if (owned)
            {
                ImGui.TextColored(Good, Loc.T(Garden.TreeInUse(def.Id) ? "orchard.planted_here" : "orchard.owned"));
            }
            else if (item.Achievement != null)
            {
                ImGui.TextColored(Dim, Loc.T("shop.locked", AchievementName(item.Achievement)));
            }
            else if (item.AdvPlace != null)
            {
                ImGui.TextColored(Gold, Loc.T("orchard.adv_only", Loc.T("adv.place." + item.AdvPlace)));
            }
            else
            {
                NutIcon();
                ImGui.SameLine();
                ImGui.TextColored(Sim.Profile.Nuts >= item.Price ? Gold : Bad, item.Price.ToString());
                ImGui.SameLine();
                if (SmallButton(Loc.T("shop.buy")))
                    Show(Sim.Buy(def.Id), Loc.T("orchard.bought", Loc.T("item." + def.Id)));
            }

            ImGui.EndGroup();
        }
    }
}
