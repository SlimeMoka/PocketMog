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

/// <summary>Parte Árboles de Huerto > Cultivar: los huecos de árbol frutal (de dos a seis, según el nivel del huerto) y los diez árboles.</summary>
public sealed partial class MainWindow
{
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
        var used = Garden.Orchard.Count(o => o.Tree != null);
        if (Fold("trees", Loc.T("orchard.tab"), FontAwesomeIcon.Tree, Loc.T("garden.note_plots", used, Garden.OpenTrees)))
        {
            using (var grid = Cards("##orchard", 262))
            {
                if (grid.Open)
                {
                    for (var slot = 0; slot < Garden.OpenTrees; slot++)
                    {
                        using var id = ImRaii.PushId("orch" + slot);
                        TreeCard(grid, slot);
                    }
                }
            }

            if (Garden.OpenTrees < GardenCatalog.OrchardSlots)
            {
                var next = Enumerable.Range(Garden.OpenTrees, GardenCatalog.OrchardSlots - Garden.OpenTrees).Select(i => Loc.T("orchard.next_slot", i + 1, GardenCatalog.LevelForTree(i)));
                ImGui.TextColored(Dim, Loc.T("orchard.next_slots", string.Join(", ", next)));
            }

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
        }
    }

    /// <summary>Un hueco de árbol: libre (elegir cuál plantar), creciendo o dando fruta.</summary>
    private void TreeCard(CardGrid grid, int slot)
    {
        var tree = Garden.Orchard[slot];
        var def = GardenCatalog.Tree(tree.Tree);
        using var card = grid.Next(tree.Ready > 0);
        var label = Loc.T(def == null ? "garden.plant" : "garden.options");
        card.Body(
            56 * S,
            SideWidth(label, Loc.T("garden.pick_fruit")),
            () =>
            {
                var size = new Vector2(56, 56) * S;
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(size);
                var dl = ImGui.GetWindowDrawList();
                dl.PushClipRect(pos, pos + size, true);
                GardenPainter.IconGround(dl, pos, pos + size);

                // Los recién plantados se ven de cerca; los crecidos, enteros.
                var grown = tree.Tree == null ? 0 : Garden.TreeProgress(slot);
                var v = new Vg(dl, new Vector2(pos.X + (size.X / 2), pos.Y + (size.Y * 0.92f)), size.Y / (grown < 0.3f ? 54f : 138f));
                if (tree.Tree == null)
                {
                    v.Origin = new Vector2(pos.X + (size.X / 2), pos.Y + (size.Y * 0.84f));
                    v.Scale = size.Y / 60f;
                    GardenPainter.OrchardEmpty(v, Time);
                }
                else
                {
                    GardenPainter.FruitTree(v, tree.Tree, grown, tree.Ready, Time);
                }

                // El borde va fuera del recorte a propósito: si en la columna solo hay cosas recortadas, la tabla
                // junta los dibujos y pierde el recorte (el paisaje se metía por debajo del texto).
                dl.PopClipRect();
                dl.AddRect(pos, pos + size, Vg.Col(0, 0, 0, 120), 3, ImDrawFlags.None, 1);
            },
            () =>
            {
                if (def == null)
                {
                    ImGui.TextUnformatted(Loc.T("orchard.slot", slot + 1));
                    ImGui.TextColored(Dim, Loc.T(FreeTrees().Any() ? "orchard.empty" : "orchard.none_free"));
                    return;
                }

                ImGui.TextUnformatted(Loc.T("item." + def.Id));
                if (!Garden.TreeGrown(slot))
                {
                    var p = Garden.TreeProgress(slot);
                    Bars.Progress(p, new Vector2(ImGui.GetContentRegionAvail().X, 7 * S), Vg.Col(110, 190, 90));
                    ImGui.TextColored(Dim, Loc.T("orchard.growing", $"{p * 100:0}", GardenView.GardenTime(Garden.TreeLeft(slot))));
                    return;
                }

                ImGui.TextColored(tree.Ready > 0 ? Good : Dim, Loc.T("orchard.ready", tree.Ready, def.Cap));
                ImGui.TextColored(Dim, tree.Ready < def.Cap ? Loc.T("orchard.next", GardenView.GardenTime(Garden.TreeLeft(slot))) : Loc.T("orchard.full"));
            },
            () =>
            {
                if (tree.Ready > 0 && SideButton(Loc.T("garden.pick_fruit"), gold: true))
                    CollectTree(slot);
                if (SideButton(label, def != null || FreeTrees().Any(), def == null))
                    ImGui.OpenPopup("##treemenu");
                using var pop = ImRaii.Popup("##treemenu");
                if (pop)
                    TreeMenu(slot, def != null);
            });
    }

    /// <summary>Árboles tuyos que no están plantados.</summary>
    private IEnumerable<TreeDef> FreeTrees() => GardenCatalog.Trees.Where(d => Garden.HasTree(d.Id) && !Garden.TreeInUse(d.Id));

    /// <summary>Menú de un hueco: elegir árbol si está libre, o arrancar el que hay (con confirmación).</summary>
    private void TreeMenu(int slot, bool planted)
    {
        if (!planted)
        {
            ImGui.TextColored(Gold, Loc.T("orchard.choose"));
            UiKit.Line();
            foreach (var d in FreeTrees().ToList())
            {
                if (ImGui.MenuItem(Loc.T("item." + d.Id)) && Garden.PlantTree(slot, d.Id))
                {
                    message = Loc.T("orchard.planted", Loc.T("item." + d.Id), GardenView.GardenTime(d.GrowHours));
                    messageUntil = DateTime.UtcNow.AddSeconds(5);
                }
            }

            return;
        }

        if (Garden.Orchard[slot].Ready > 0 && ImGui.MenuItem(Loc.T("orchard.collect")))
            CollectTree(slot);
        using (var uproot = ImRaii.Menu(Loc.T("orchard.uproot")))
        {
            if (uproot)
            {
                using (ImRaii.TextWrapPos(300 * S))
                    ImGui.TextColored(Dim, Loc.T("orchard.uproot_tip"));
                if (ImGui.MenuItem(Loc.T("orchard.uproot_yes")))
                    Garden.UprootTree(slot);
            }
        }
    }

    /// <summary>Los diez árboles: qué da cada uno y cómo se consigue.</summary>
    private void DrawTreeCatalog()
    {
        using var grid = Cards("##trees", 330);
        if (!grid.Open)
            return;
        var buy = Loc.T("shop.buy");
        foreach (var def in GardenCatalog.Trees)
        {
            if (Catalog.Get(def.Id) is not { } item)
                continue;
            using var id = ImRaii.PushId(def.Id);
            var mine = Garden.HasTree(def.Id);
            using var card = grid.Next();
            card.Body(
                56 * S,
                SideWidth(buy),
                () =>
                {
                    var size = new Vector2(56, 56) * S;
                    var pos = ImGui.GetCursorScreenPos();
                    ImGui.Dummy(size);
                    var dl = ImGui.GetWindowDrawList();
                    GardenPainter.TreeIcon(dl, pos, pos + size, def.Id, Time);
                    if (!mine)
                        dl.AddRectFilled(pos, pos + size, Vg.Col(20, 20, 30, 110), 3);
                },
                () =>
                {
                    ImGui.TextUnformatted(Loc.T("item." + def.Id));
                    var amount = def.Fruits > 1 ? $"{def.Fruits} " : string.Empty;
                    ImGui.TextColored(BonusColor, Loc.T("orchard.gives", amount + Loc.T("crop." + def.Fruit), GardenView.GardenTime(def.FruitHours), def.Cap));
                    ImGui.TextColored(Dim, Loc.T("orchard.grows", GardenView.GardenTime(def.GrowHours), $"{def.SeedChance * 100:0}"));
                    if (mine)
                        ImGui.TextColored(Good, Loc.T(Garden.TreeInUse(def.Id) ? "orchard.planted_here" : "orchard.owned"));
                    if (item.Achievement != null)
                        ImGui.TextColored(Dim, Loc.T("shop.locked", AchievementName(item.Achievement)));
                    else if (!mine && item.AdvPlace != null)
                        ImGui.TextColored(Gold, Loc.T("orchard.adv_only", Loc.T("adv.place." + item.AdvPlace)));
                },
                mine || item.Achievement != null || item.AdvPlace != null ? null : () =>
                {
                    SidePrice(NutIcon, item.Price.ToString(), Sim.Profile.Nuts >= item.Price ? Gold : Bad);
                    if (SideButton(buy))
                        Show(Sim.Buy(def.Id), Loc.T("orchard.bought", Loc.T("item." + def.Id)));
                });
        }
    }
}
