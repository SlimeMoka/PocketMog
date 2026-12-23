using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// «Recuperar el cansancio»: una tabla con todo lo que devuelve energía, cuánta y cada cuánto se puede repetir.
/// Los números salen del catálogo y de RestCatalog, así que si cambian allí la tabla cambia sola. Lo que aún no se ha abierto no sale.
/// </summary>
public sealed partial class GuideWindow
{
    private const ImGuiTableFlags TiredFlags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp;

    private void TiredTables()
    {
        var town = Sim.Town;
        ImGui.Spacing();
        if (Sim.Pet.Created)
            ImGui.TextColored(Dim, Loc.T("guide.tired.now", Sim.Pet.Name, $"{Sim.Pet.Energy:0}"));

        // Dormir: por horas y sin espera.
        TiredTitle("guide.tired.sleep");
        using (var table = ImRaii.Table("##tiredsleep", 4, TiredFlags))
        {
            if (table)
            {
                TiredHeader("guide.tired.col_now");
                var free = Loc.T("guide.tired.none");
                TiredRow("moon", Loc.T("guide.tired.asleep"), PerHour(30 * Sim.SleepMultiplier), free, Loc.T("guide.tired.ready"), true);
                TiredRow("moon", Loc.T("guide.tired.offline"), PerHour(20 * Sim.SleepMultiplier), free, Loc.T("guide.tired.ready"), true);
                var beds = Sim.BedMultiplier > 1;
                TiredRow("bed", Loc.T("guide.tired.beds"), $"+{(Sim.BedMultiplier - 1) * 100:0}%", free, Loc.T(beds ? "guide.tired.bed_on" : "guide.tired.bed_off"), beds);
                if (Sim.Cuddles)
                    TiredRow("paissa", Loc.T("guide.tired.paissa"), $"+{RestCatalog.Cuddle * 100:0}%", free, Loc.T("guide.tired.always"), true);
            }
        }

        // Los descansos del pueblo, cada uno con su espera.
        TiredTitle("guide.tired.places");
        using (var table = ImRaii.Table("##tiredtown", 4, TiredFlags))
        {
            if (table)
            {
                TiredHeader("guide.tired.col_now");
                var ready = Loc.T("guide.tired.ready");
                if (town.Has(RestCatalog.Spring))
                {
                    var left = (int)MathF.Ceiling(town.SoakLeft);
                    TiredRow("spring", Loc.T("rest.name_spring"), $"+{RestCatalog.SpringEnergy:0}", Loc.T("guide.tired.daily"), left <= 0 ? Loc.T("guide.tired.tomorrow") : left < RestCatalog.SpringEnergy ? Loc.T("guide.tired.today", left) : ready, left > 0);
                }

                TiredRow("picnic", Loc.T("guide.tired.picnic"), $"+{RestCatalog.PicnicEnergy:0}", Loc.T("guide.tired.daily"), town.PicnicDone ? Loc.T("guide.tired.tomorrow") : ready, !town.PicnicDone);
                if (town.Has("bridge"))
                {
                    TiredRow("camp", Loc.T("guide.tired.camp", RestCatalog.FireBranches), $"+{RestCatalog.FireEnergy:0}", Loc.T("guide.tired.nightly"), town.FireDone ? Loc.T("guide.tired.tomorrow") : RestCatalog.IsNight(RestView.CampHour(plugin.Config)) ? ready : Loc.T("guide.tired.at_night"), !town.FireDone);
                    TiredRow("hammock", Loc.T("rest.name_hammock"), $"+{RestCatalog.HammockMin:0} - {RestCatalog.HammockMax:0}", Cool(RestCatalog.HammockHours), town.HammockWait > 0 ? Loc.T("guide.tired.left", Cool(town.HammockWait)) : ready, town.HammockWait <= 0);
                    TiredRow("massage", $"{Loc.T("rest.massage")} ({Loc.T("guide.tired.nuts", RestCatalog.MassageNuts)})", $"+{RestCatalog.MassageEnergy:0}", Cool(RestCatalog.MassageMinutes / 60d), town.MassageWait > 0 ? Loc.T("guide.tired.left", Cool(town.MassageWait)) : ready, town.MassageWait <= 0);
                }

                var eaten = town.DidToday("plate");
                TiredRow(town.PlateOfDay.Dish, $"{Loc.T("guide.tired.plate")} ({Loc.T("guide.tired.nuts", TownSim.PlateNuts)})", $"+{TownSim.PlateEnergy:0}", Loc.T("guide.tired.daily"), eaten ? Loc.T("guide.tired.tomorrow") : ready, !eaten);
            }
        }

        // Las bebidas comparten la espera: de menos a más.
        var foods = Catalog.PantryFoods.Where(i => i.Energy > 0 && Shown(i)).ToList();
        TiredTitle("guide.tired.drinks");
        var wait = Sim.BoostCooldownLeft;
        ImGui.TextColored(wait > TimeSpan.Zero ? Dim : Good, wait > TimeSpan.Zero ? Loc.T("guide.tired.shared", Cool(wait.TotalHours)) : Loc.T("guide.tired.free"));
        using (var table = ImRaii.Table("##tireddrinks", 4, TiredFlags))
        {
            if (table)
            {
                TiredHeader("guide.tired.col_have");
                foreach (var item in foods.Where(i => i.Boost).OrderBy(i => i.CooldownHours).ThenBy(i => i.Energy))
                    FoodRow(item, Cool(item.CooldownHours));
            }
        }

        TiredTitle("guide.tired.meals");
        ImGui.TextColored(Dim, Loc.T("guide.tired.meals_note"));
        using (var table = ImRaii.Table("##tiredmeals", 4, TiredFlags))
        {
            if (table)
            {
                TiredHeader("guide.tired.col_have");
                foreach (var item in foods.Where(i => !i.Boost).OrderByDescending(i => i.Energy))
                    FoodRow(item, Loc.T("guide.tired.none"));
            }
        }
    }

    /// <summary>Los platos caseros solo salen cuando ya se conoce su receta.</summary>
    private bool Shown(ItemDef item)
        => !item.Homemade || CookingCatalog.Recipes.FirstOrDefault(r => r.Dish == item.Id) is not { } recipe || Sim.Garden.KnowsRecipe(recipe);

    private static void TiredTitle(string key)
    {
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T(key));
    }

    private static void TiredHeader(string last)
    {
        ImGui.TableSetupColumn(Loc.T("guide.tired.col_what"), ImGuiTableColumnFlags.WidthStretch, 2.3f);
        ImGui.TableSetupColumn(Loc.T("guide.tired.col_much"), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn(Loc.T("guide.tired.col_wait"), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn(Loc.T(last), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableHeadersRow();
    }

    private void FoodRow(ItemDef item, string wait)
    {
        var have = Sim.PantryCount(item.Id);
        TiredRow(item.Id, Loc.T("item." + item.Id), $"+{item.Energy:0}", wait, have > 0 ? "x" + have : "-", have > 0);
    }

    /// <summary>Una fila: el dibujo, qué es, cuánto da, cada cuánto se puede y cómo está ahora mismo.</summary>
    private static void TiredRow(string id, string name, string much, string wait, string now, bool ready)
    {
        var side = 34 * S;
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        var top = ImGui.GetCursorPosY();
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side));
        if (ImGui.IsItemVisible())
        {
            var dl = ImGui.GetWindowDrawList();
            var time = (float)ImGui.GetTime();
            UiKit.Slot(dl, pos, pos + new Vector2(side), false);
            dl.PushClipRect(pos + Vector2.One, pos + new Vector2(side) - Vector2.One, true);
            if (Catalog.Get(id) != null)
                ItemPainter.Icon(new Vg(dl, pos + new Vector2(side / 2), side / 40f), id, time);
            else
                MainWindow.RestArt(new Vg(dl, pos + new Vector2(side / 2), side / 58f), id, time);
            dl.PopClipRect();
        }

        ImGui.SameLine();
        TiredCell(top, side, name, Good, false);
        ImGui.TableNextColumn();
        TiredCell(top, side, much, BonusColor, true);
        ImGui.TableNextColumn();
        TiredCell(top, side, wait, Gold, true);
        ImGui.TableNextColumn();
        TiredCell(top, side, now, ready ? Good : Dim, true);
    }

    /// <summary>Texto centrado en altura con el dibujo de su fila; si no cabe, baja de línea.</summary>
    private static void TiredCell(float top, float side, string text, Vector4 color, bool tint)
    {
        var wrap = Math.Max(20, ImGui.GetContentRegionAvail().X);
        var box = ImGui.CalcTextSize(text, false, wrap);
        ImGui.SetCursorPosY(top + Math.Max(0, (side - box.Y) / 2));
        using var width = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + wrap);
        using var tone = ImRaii.PushColor(ImGuiCol.Text, color, tint);
        ImGui.TextUnformatted(text);
    }

    private static string PerHour(float energy) => Loc.T("guide.tired.hour", $"{energy:0}");

    /// <summary>«30 min», «4 h» o «1 h 30 min».</summary>
    private static string Cool(double hours)
    {
        var total = Math.Max(1, (int)Math.Ceiling((hours * 60) - 0.001));
        var (h, m) = (total / 60, total % 60);
        return h == 0 ? $"{m} min" : m == 0 ? $"{h} h" : $"{h} h {m} min";
    }
}
