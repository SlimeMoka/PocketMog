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
    private void DrawKitchen()
    {
        var book = Garden.Cookbook.ToArray();
        var known = book.Count(Garden.KnowsRecipe);
        if (!Fold("kitchen", Loc.T("cook.tab"), FontAwesomeIcon.Fire, Loc.T("cook.count", known, book.Length, Garden.Data.Cooked)))
            return;

        using var grid = Cards("##kitchen", 330);
        if (!grid.Open)
            return;
        var go = Loc.T("cook.go");
        var can = Garden.CanWork(CookingCatalog.CookEnergy);

        // Primero lo que se puede cocinar ya, luego el resto y al final las secretas.
        foreach (var r in book.OrderBy(r => !Garden.KnowsRecipe(r)).ThenBy(r => Garden.KnowsRecipe(r) && Garden.Portions(r) < 1))
        {
            using var pid = ImRaii.PushId(r.Id);
            var knows = Garden.KnowsRecipe(r);
            var portions = knows ? Garden.Portions(r) : 0;
            using var card = grid.Next();
            card.Body(
                44 * S,
                SideWidth(go),
                () =>
                {
                    var icon = 44 * S;
                    var ip = IconBox(new Vector2(icon), !knows);
                    var dl = ImGui.GetWindowDrawList();
                    if (knows)
                        ItemPainter.Food(new Vg(dl, ip + new Vector2(icon / 2), icon / 34f), r.Dish, Time);
                    else
                        dl.AddText(ip + new Vector2((icon - ImGui.CalcTextSize("?").X) / 2, (icon - ImGui.GetTextLineHeight()) / 2), Vg.Col(170, 170, 180), "?");
                },
                () =>
                {
                    if (knows)
                    {
                        RecipeInfo(r);
                        return;
                    }

                    ImGui.TextColored(Dim, Loc.T("cook.secret"));
                    ImGui.TextColored(Dim, Loc.T("cook.secret_hint"));
                },
                !knows ? null : () =>
                {
                    if (SideButton(go, portions >= 1 && can == GardenResult.Ok, true))
                    {
                        var got = Garden.Cook(r.Id, out var res);
                        ShowGarden(res, Loc.T(got > 1 ? "cook.done_two" : "cook.done", Loc.T("item." + r.Dish)));
                    }

                    if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                        WrapTip(portions < 1 ? Loc.T("cook.missing") : can != GardenResult.Ok ? Loc.T("gres." + can, Sim.Pet.Name, 0) : Loc.T("cook.tip", portions, Sim.PantryCount(r.Dish)));
                });
        }
    }

    /// <summary>Nombre de un ingrediente: una cosecha, un pez del lago o «pescado para cocinar».</summary>
    private static string IngredientName(string item) => item == LakeCatalog.AnyCook ? Loc.T("fish.any") : LakeCatalog.OfItem(item) is { } f ? Loc.T(f.NameKey) : Loc.T("crop." + item);

    /// <summary>Nombre del plato, lo que da, su estación y los ingredientes (verde si hay bastantes en la cesta, rojo si faltan).</summary>
    private void RecipeInfo(RecipeDef r)
    {
        var cooked = Garden.Data.RecipesCooked?.Contains(r.Id) ?? false;
        ImGui.TextColored(cooked ? Gold : new Vector4(0.95f, 0.95f, 0.97f, 1), Loc.T("item." + r.Dish));
        if (Catalog.Get(r.Dish) is { } dish)
            ImGui.TextColored(new Vector4(0.6f, 0.75f, 1f, 1), FoodStats(dish));
        if (r.Season is { } season)
            ImGui.TextColored(season == Seasons.Now ? new Vector4(0.6f, 0.9f, 0.6f, 1) : Dim, Loc.T(season == Seasons.Now ? "season.recipe_on" : "season.recipe_off", Loc.T(Seasons.Key(season))));
        DotLine(0, r.Needs.Select(n =>
        {
            var have = Garden.NeedCount(n.Crop);
            return new DotPart(Loc.T("cook.need", n.Count, IngredientName(n.Crop), have), have >= n.Count ? Good : Bad);
        }).ToArray());
        if (r.HasFish)
            ImGui.TextColored(Dim, Loc.T(r.Sea ? "cook.fish_sea" : "cook.fish_from"));
    }
}
