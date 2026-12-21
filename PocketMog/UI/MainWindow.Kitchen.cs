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
/// Huerto > Cocina: las recetas que sabes, lo que piden de la cesta y el botón para cocinar.
/// Los platos van a la despensa y se le dan de comer como cualquier comida.
/// </summary>
public sealed partial class MainWindow
{
    private const int KitchenSub = 7;

    private void DrawKitchen()
    {
        ImGui.TextColored(Dim, Loc.T("cook.intro", (int)CookingCatalog.CookEnergy));
        var known = CookingCatalog.Recipes.Count(Garden.KnowsRecipe);
        ImGui.TextColored(Gold, Loc.T("cook.count", known, CookingCatalog.Recipes.Length, Garden.Data.Cooked));
        ImGui.Spacing();

        var t = (float)Service.Now;
        var icon = 40 * S;
        var dl = ImGui.GetWindowDrawList();
        foreach (var r in CookingCatalog.Recipes.OrderBy(r => !Garden.KnowsRecipe(r)))
        {
            using var pid = ImRaii.PushId(r.Id);
            var knows = Garden.KnowsRecipe(r);
            var ip = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(icon));
            dl.AddRectFilled(ip, ip + new Vector2(icon), Vg.Col(255, 255, 255, knows ? 18 : 8), 6 * S);
            if (knows)
                ItemPainter.Food(new Vg(dl, ip + new Vector2(icon / 2), icon / 34f), r.Dish, t);
            else
                dl.AddText(ip + new Vector2((icon - ImGui.CalcTextSize("?").X) / 2, (icon - ImGui.GetTextLineHeight()) / 2), Vg.Col(170, 170, 180), "?");

            ImGui.SameLine();
            ImGui.BeginGroup();
            if (!knows)
            {
                ImGui.TextColored(Dim, Loc.T("cook.secret"));
                ImGui.TextColored(Dim, Loc.T("cook.secret_hint"));
                ImGui.EndGroup();
                ImGui.Spacing();
                continue;
            }

            var cooked = Garden.Data.RecipesCooked?.Contains(r.Id) ?? false;
            ImGui.TextColored(cooked ? Gold : new Vector4(0.95f, 0.95f, 0.97f, 1), Loc.T("item." + r.Dish));
            if (Catalog.Get(r.Dish) is { } dish)
                ImGui.TextColored(new Vector4(0.6f, 0.75f, 1f, 1), FoodStats(dish));
            if (r.Season is { } season)
                ImGui.TextColored(season == Seasons.Now ? new Vector4(0.6f, 0.9f, 0.6f, 1) : Dim, Loc.T(season == Seasons.Now ? "season.recipe_on" : "season.recipe_off", Loc.T(Seasons.Key(season))));

            // Ingredientes: verde si hay bastantes en la cesta, rojo si faltan.
            var first = true;
            foreach (var (crop, count) in r.Needs)
            {
                var have = Garden.CropCount(crop);
                var text = Loc.T("cook.need", count, Loc.T("crop." + crop), have);
                if (!first && ImGui.GetContentRegionAvail().X > ImGui.CalcTextSize(text).X + (20 * S))
                    ImGui.SameLine(0, 14 * S);
                ImGui.TextColored(have >= count ? Good : Bad, text);
                first = false;
            }

            var portions = Garden.Portions(r);
            var can = Garden.CanWork(CookingCatalog.CookEnergy);
            using (ImRaii.Disabled(portions < 1 || can != GardenResult.Ok))
            {
                if (IconButton(FontAwesomeIcon.Fire, Loc.T("cook.go")))
                {
                    var got = Garden.Cook(r.Id, out var res);
                    ShowGarden(res, Loc.T(got > 1 ? "cook.done_two" : "cook.done", Loc.T("item." + r.Dish)));
                }
            }

            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                WrapTip(portions < 1 ? Loc.T("cook.missing") : can != GardenResult.Ok ? Loc.T("gres." + can, Sim.Pet.Name, 0) : Loc.T("cook.tip", portions, Sim.PantryCount(r.Dish)));

            ImGui.EndGroup();
            ImGui.Spacing();
        }
    }
}
