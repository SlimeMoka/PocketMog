using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>La pestaña Huerto: parcelas, semillas, cesta para vender y adornos.</summary>
public sealed partial class MainWindow
{
    private const int GardenTab = 3;
    private static readonly GardenSlot[] DecorSlots = { GardenSlot.Compost, GardenSlot.Fence, GardenSlot.Path, GardenSlot.Left, GardenSlot.Right, GardenSlot.Scarecrow, GardenSlot.Corner, GardenSlot.Pots, GardenSlot.Lights };

    /// <summary>Modo «mover adornos» del huerto (solo en la pestaña Adornos).</summary>
    private bool gardenArranging;

    private GardenView? gardenView;
    private int gardenSub;
    private string? seedChoice;

    /// <summary>Adorno que se está probando en la escena (sin comprarlo ni ponerlo).</summary>
    private string? gardenTry;

    private GardenSim Garden => Sim.Garden;

    private GardenView GardenScene => gardenView ??= new GardenView(plugin);

    /// <summary>La escena del huerto en la columna izquierda. Pulsar una parcela hace lo que toca.</summary>
    private void DrawGardenScene(Vector2 size)
    {
        if (tab != GardenTab || gardenSub != 3)
            gardenTry = null;

        // Mover adornos y árboles: desde Decorar o desde Árboles; al salir de esas pestañas se apaga.
        if (tab != GardenTab || (gardenSub != 3 && gardenSub != OrchardSub))
            gardenArranging = false;

        GardenScene.Arranging = gardenArranging;
        var clicked = GardenScene.Draw(size, gardenArranging ? null : gardenTry);
        if (GardenScene.CompostClicked)
        {
            CollectCompost();
        }
        else if (GardenScene.TreeClicked is >= 0 and var treeSlot)
        {
            // Árbol con fruta: se recoge; si no, se abre la pestaña Árboles.
            if (Garden.Orchard[treeSlot].Ready > 0)
                CollectTree(treeSlot);
            else
                gardenSub = OrchardSub;
        }
        else if (clicked >= 0)
            SmartPlot(clicked);
        else if (GardenScene.RightClicked >= 0 && GardenScene.RightClicked < Garden.OpenPlots)
        {
            plotMenu = GardenScene.RightClicked;
            ImGui.OpenPopup("##plotmenu");
        }

        PlotMenuPopup(plotMenu);
    }


    /// <summary>Parcela del menú del clic derecho en la escena del huerto.</summary>
    private int plotMenu = -1;

    /// <summary>
    /// Menú del clic derecho de una parcela (en la escena o en la lista): regar, abonar, cosechar si está madura, curar si está enferma
    /// y arrancar (con confirmación). Vacía: plantar. Seca: quitarla.
    /// </summary>
    private void PlotMenuPopup(int index)
    {
        using var pop = ImRaii.Popup("##plotmenu");
        if (!pop || index < 0 || index >= Garden.OpenPlots)
            return;

        var p = Garden.Data.Plots[index];
        var crop = GardenCatalog.Get(p.Crop);
        ImGui.TextColored(Gold, $"{index + 1}. {(crop == null ? Loc.T("garden.plot_empty") : Loc.T(crop.NameKey))}");
        ImGui.Separator();
        bool Item(string label, float energy, bool enabled = true)
            => ImGui.MenuItem(energy > 0 ? $"{label}  ({Loc.T("garden.menu_energy", energy)})" : label, string.Empty, false, enabled);

        if (p.Empty || crop == null)
        {
            if (Item(Loc.T("garden.plant"), Garden.PlantEnergy))
                SmartPlot(index);
            return;
        }

        if (p.Dead)
        {
            if (Item(Loc.T("garden.clear"), Garden.ClearEnergy))
                ShowGarden(Garden.Clear(index), Loc.T("garden.ok_clear"));
            return;
        }

        var ripe = GardenSim.IsRipe(p, crop);
        if (ripe && Item(Loc.T("garden.harvest"), Garden.HarvestEnergy))
            ShowGarden(Garden.Harvest(index), Loc.T("garden.ok_harvest"));
        if (Item(Loc.T("garden.water_btn"), Garden.WaterEnergy, GardenSim.CanWater(p) && !Garden.Raining))
            ShowGarden(Garden.Water(index), Loc.T("garden.ok_water"));
        var fertLabel = p.Fertilized ? Loc.T("garden.menu_fertilized") : Loc.T("garden.fertilize", Garden.Data.Fertilizer);
        if (Item(fertLabel, p.Fertilized ? 0 : Garden.FertilizeEnergy, !p.Fertilized && !ripe && Garden.Data.Fertilizer > 0))
            ShowGarden(Garden.Fertilize(index), Loc.T("garden.ok_fertilize"));
        if (p.Sick && Item(Loc.T("garden.cure", Garden.Data.Remedy), Garden.CureEnergy, Garden.Data.Remedy > 0))
            ShowGarden(Garden.Cure(index), Loc.T("garden.ok_cure"));
        if (p.Pests > 0 && Item(Loc.T("pest.start_short"), GardenSim.PestGameCost, !GardenScene.GameActive))
            StartPestGame();

        ImGui.Separator();
        using var uproot = ImRaii.Menu(Loc.T("garden.uproot"));
        if (!uproot)
            return;
        if (ImGui.MenuItem(Loc.T("garden.menu_uproot_yes", Loc.T(crop.NameKey))))
            ShowGarden(Garden.Clear(index), Loc.T("garden.ok_clear"));
    }
    /// <summary>Lo lógico en cada parcela: plantar, regar, cosechar, curar o quitar la planta muerta.</summary>
    private void SmartPlot(int index)
    {
        if (index >= Garden.OpenPlots)
        {
            ShowGarden(GardenResult.Locked, null, GardenCatalog.LevelForPlot(index));
            return;
        }

        var p = Garden.Data.Plots[index];
        if (p.Empty)
        {
            var seed = SeedToPlant();
            if (seed == null)
            {
                ShowGarden(GardenResult.NoSeeds);
                gardenSub = 1;
                tab = GardenTab;
                return;
            }

            ShowGarden(Garden.Plant(index, seed), Loc.T("garden.ok_plant", Loc.T("crop." + seed)));
        }
        else if (p.Dead)
        {
            ShowGarden(Garden.Clear(index), Loc.T("garden.ok_clear"));
        }
        else if (p.Sick)
        {
            ShowGarden(Garden.Cure(index), Loc.T("garden.ok_cure"));
        }
        else if (Garden.IsRipe(index))
        {
            ShowGarden(Garden.Harvest(index), Loc.T("garden.ok_harvest"));
        }
        else if (p.Pests > 0)
        {
            StartPestGame();
        }
        else if (GardenSim.CanWater(p))
        {
            ShowGarden(Garden.Water(index), Loc.T("garden.ok_water"));
        }
        else
        {
            ShowGarden(GardenResult.Nothing);
        }
    }

    /// <summary>La semilla elegida, o la primera que haya si esa se ha acabado.</summary>
    private string? SeedToPlant()
    {
        var seeds = Garden.Data.Seeds;
        if (seedChoice != null && seeds.TryGetValue(seedChoice, out var n) && n > 0)
            return seedChoice;
        seedChoice = GardenCatalog.Crops.Select(c => c.Id).FirstOrDefault(id => seeds.TryGetValue(id, out var m) && m > 0);
        return seedChoice;
    }

    private void ShowGarden(GardenResult result, string? okText = null, int arg = 0)
    {
        if (result == GardenResult.Ok)
        {
            if (okText != null)
            {
                message = okText;
                messageUntil = DateTime.UtcNow.AddSeconds(3);
            }

            return;
        }

        message = Loc.T("gres." + result, Sim.Pet.Name, arg);
        messageUntil = DateTime.UtcNow.AddSeconds(4);
    }

    // ---------------- Pestaña ----------------

    private void DrawGarden()
    {
        DrawMessage();
        var level = Garden.Level;
        var (from, to) = GardenCatalog.LevelRange(level);
        var frac = to > from ? (Garden.Data.Xp - from) / (float)(to - from) : 1;
        var label = to > from ? Loc.T("garden.xp", level, Garden.Data.Xp - from, to - from) : Loc.T("garden.xp_max", level);
        Bars.Progress(frac, new Vector2(Math.Min(260 * S, ImGui.GetContentRegionAvail().X * 0.5f), 12 * S), Vg.Col(110, 190, 90), label);
        ImGui.TextColored(Dim, Loc.T("garden.summary", Garden.OpenPlots, GardenCatalog.MaxPlots, Garden.Data.Fertilizer, Garden.Data.Remedy)
            + (Service.Raining ? "  ·  " + Loc.T("garden.raining") : string.Empty));
        var energy = (int)Sim.Pet.Energy;
        ImGui.TextColored(energy < 15 ? Bad : Dim, Loc.T("garden.energy_now", Sim.Pet.Name, energy));
        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("garden.costs_tip", Garden.PlantEnergy, Garden.WaterEnergy, Garden.HarvestEnergy, Garden.CureEnergy, Garden.ClearEnergy, Garden.FertilizeEnergy));
        ImGui.TextColored(new Vector4(0.6f, 0.9f, 0.6f, 1), Loc.T("season.now", Loc.T(Seasons.Key(Seasons.Now))));
        var weather = GameWeather.NameOf(Service.Weather);
        if (weather.Length > 0)
            ImGui.TextColored(Service.Raining ? new Vector4(0.65f, 0.82f, 1, 1) : Dim, Loc.T(Service.Raining ? "garden.weather_rain" : "garden.weather", weather));

        // Fichas del huerto, por grupos de color: cultivo (verde), casa (rosa, azul y turquesa), cocina (naranja) y vecinos (dorado).
        var grow = Vg.Col(110, 190, 90);
        var ripeNow = Enumerable.Range(0, Garden.OpenPlots).Count(Garden.IsRipe);
        var freePoints = GardenSkills.PointsFree(Garden.Data);
        var treesReady = Garden.Orchard.Sum(o => o.Ready);
        var ordersReady = Garden.OrdersReady;
        var tiles = new TileTab[]
        {
            new(FontAwesomeIcon.Seedling, Loc.T("garden.tab_plots"), grow, ripeNow, ripeNow > 0 ? Loc.T("garden.tile_ripe", ripeNow) : null),
            new(FontAwesomeIcon.ShoppingBasket, Loc.T("garden.tab_seeds"), grow),
            new(FontAwesomeIcon.BoxOpen, Loc.T("garden.tab_basket"), grow),
            new(FontAwesomeIcon.PaintBrush, Loc.T("garden.tab_decor"), Vg.Col(230, 130, 175)),
            new(FontAwesomeIcon.ProjectDiagram, Loc.T("skills.tab"), Vg.Col(115, 160, 240), freePoints, freePoints > 0 ? SkillsTabLabel() : null, Old: SkillsTabLabel()),
            new(FontAwesomeIcon.Tree, Loc.T("orchard.tab"), grow, treesReady, treesReady > 0 ? OrchardTabLabel() : null, Old: OrchardTabLabel()),
            new(FontAwesomeIcon.Feather, ButlerTabLabel(), Vg.Col(90, 200, 190)),
            new(FontAwesomeIcon.Fire, Loc.T("cook.tab"), Vg.Col(240, 145, 60)),
            new(FontAwesomeIcon.ClipboardList, Loc.T("order.tab"), Vg.Col(225, 185, 80), ordersReady, ordersReady > 0 ? OrdersTabLabel() : null, Old: OrdersTabLabel()),
            new(FontAwesomeIcon.Home, Loc.T("town.tab"), Vg.Col(170, 130, 235)),
        };
        gardenSub = TileTabs("gardentabs", tiles, gardenSub);
        ImGui.Separator();

        using var child = ImRaii.Child("##gardenlist", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        switch (gardenSub)
        {
            case 0:
                DrawPlots();
                break;
            case 1:
                DrawSeeds();
                break;
            case 2:
                DrawBasket();
                break;
            case 3:
                DrawDecor();
                break;
            case OrchardSub:
                DrawOrchard();
                break;
            case ButlerSub:
                DrawButler();
                break;
            case KitchenSub:
                DrawKitchen();
                break;
            case OrdersSub:
                DrawOrders();
                break;
            case TownSub:
                DrawTown();
                break;
            default:
                DrawSkills();
                break;
        }
    }

    /// <summary>Mensaje de «Regar todo» / «Cosechar todo»: si se ha quedado sin energía a medias, lo dice.</summary>
    private void AllDone(int done, int wanted, float cost, string okText)
    {
        if (done == 0)
            ShowGarden(Garden.CanWork(cost));
        else if (done < wanted && Garden.CanWork(cost) == GardenResult.Tired)
        {
            message = Loc.T("garden.tired_partial", Sim.Pet.Name, done, wanted);
            messageUntil = DateTime.UtcNow.AddSeconds(5);
        }
        else
            ShowGarden(GardenResult.Ok, okText);
    }

    /// <summary>Coge el martillo: empieza «Aplasta bichos» en la escena.</summary>
    private void StartPestGame()
    {
        if (GardenScene.GameActive)
            return;
        var r = Garden.StartPestGame();
        if (r == GardenResult.Nothing)
        {
            message = Loc.T("pest.none");
            messageUntil = DateTime.UtcNow.AddSeconds(3);
            return;
        }

        ShowGarden(r, Loc.T("pest.go"));
        if (r == GardenResult.Ok)
            GardenScene.StartPestGame();
    }

    /// <summary>Empieza «Sacude el árbol».</summary>
    private void StartTreeGame()
    {
        if (GardenScene.GameActive)
            return;
        var r = Garden.StartTreeGame(DateTime.UtcNow);
        if (r == GardenResult.Cooldown)
        {
            message = Loc.T("tree.wait", GardenView.GardenTime(Garden.TreeWait(DateTime.UtcNow).TotalHours));
            messageUntil = DateTime.UtcNow.AddSeconds(4);
            return;
        }

        ShowGarden(r, Loc.T("tree.go"));
        if (r == GardenResult.Ok)
            GardenScene.StartTreeGame();
    }

    private void CollectCompost()
    {
        var n = Garden.CollectCompost();
        message = n > 0 ? Loc.T("garden.compost_got", n, Garden.Data.Fertilizer) : Garden.CompostBin != null ? Loc.T("garden.compost_none", GardenView.GardenTime(Garden.CompostLeft)) : Loc.T("garden.compost_nobin");
        messageUntil = DateTime.UtcNow.AddSeconds(4);
    }

    /// <summary>Minijuegos del huerto y abonera, encima de la lista de parcelas.</summary>
    private void DrawGardenExtras()
    {
        var pests = Garden.PestPlots;
        var playing = GardenScene.GameActive;
        using (ImRaii.Disabled(pests == 0 || playing))
        {
            if (IconButton(FontAwesomeIcon.Hammer, pests > 0 ? Loc.T("pest.start", pests, GardenSim.PestGameCost) : Loc.T("pest.start_none")))
                StartPestGame();
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            UiKit.WrapTip(Loc.T("pest.tip", (int)Garden.PestGameSeconds));
        ImGui.SameLine();
        var wait = Garden.TreeWait(DateTime.UtcNow);
        using (ImRaii.Disabled(wait > TimeSpan.Zero || playing))
        {
            var label = wait > TimeSpan.Zero ? Loc.T("tree.start_wait", GardenView.GardenTime(wait.TotalHours)) : Loc.T("tree.start", GardenSim.TreeGameCost);
            if (IconButton(FontAwesomeIcon.Tree, label))
                StartTreeGame();
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            UiKit.WrapTip(Loc.T("tree.tip", (int)GardenSim.TreeCooldownHours));

        if (Garden.CompostBin is { } bin)
        {
            ImGui.SameLine();
            var ready = Garden.Data.CompostReady;
            using (ImRaii.Disabled(ready == 0))
            {
                var label = ready > 0 ? Loc.T("garden.compost_collect", ready) : Loc.T("garden.compost_next_short", GardenView.GardenTime(Garden.CompostLeft));
                if (IconButton(FontAwesomeIcon.Recycle, label))
                    CollectCompost();
            }

            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                UiKit.WrapTip(Loc.T("garden.compost_tip", GardenView.GardenTime(bin.Hours), bin.Cap));
        }
    }

    private void DrawPlots()
    {
        var open = Garden.OpenPlots;
        var plots = Garden.Data.Plots;
        var thirsty = Enumerable.Range(0, open).Count(i => GardenSim.CanWater(plots[i]));
        var ripe = Enumerable.Range(0, open).Count(Garden.IsRipe);
        DrawGardenExtras();

        using (ImRaii.Disabled(thirsty == 0))
        {
            if (IconButton(FontAwesomeIcon.Tint, Loc.T("garden.water_all", thirsty, thirsty * Garden.WaterEnergy)))
                AllDone(Garden.WaterAll(), thirsty, Garden.WaterEnergy, Loc.T("garden.ok_water"));
        }

        ImGui.SameLine();
        using (ImRaii.Disabled(ripe == 0))
        {
            if (IconButton(FontAwesomeIcon.HandHoldingHeart, Loc.T("garden.harvest_all", ripe, ripe * Garden.HarvestEnergy)))
                AllDone(Garden.HarvestAll(), ripe, Garden.HarvestEnergy, Loc.T("garden.ok_harvest"));
        }

        // Semilla con la que se planta al pulsar una parcela vacía.
        var seed = SeedToPlant();
        ImGui.TextColored(Dim, Loc.T("garden.seed_pick"));
        ImGui.SameLine();
        ImGui.SetNextItemWidth(220 * S);
        var preview = seed == null ? Loc.T("garden.no_seeds") : $"{Loc.T("crop." + seed)} ×{Garden.Data.Seeds[seed]}";
        using (var combo = ImRaii.Combo("##seedpick", preview))
        {
            if (combo)
            {
                foreach (var crop in GardenCatalog.Crops)
                {
                    if (!Garden.Data.Seeds.TryGetValue(crop.Id, out var n) || n <= 0)
                        continue;
                    if (ImGui.Selectable($"{Loc.T(crop.NameKey)} ×{n}", crop.Id == seed))
                        seedChoice = crop.Id;
                }
            }
        }

        ImGui.TextColored(Dim, Loc.T("garden.hint"));
        ImGui.Spacing();

        for (var i = 0; i < GardenCatalog.MaxPlots; i++)
        {
            using var id = ImRaii.PushId(i);
            if (i >= open)
            {
                ImGui.TextColored(Dim, Loc.T("garden.plot_n", i + 1) + "  ·  " + Loc.T("garden.plot_locked", GardenCatalog.LevelForPlot(i)));
                continue;
            }

            DrawPlotRow(i, plots[i]);
        }
    }

    private void DrawPlotRow(int i, PlotData p)
    {
        var crop = GardenCatalog.Get(p.Crop);
        var size = 40 * S;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        if (ImGui.IsItemHovered())
            GardenView.PlotTooltip(Garden, i);
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            ImGui.OpenPopup("##plotmenu");
        PlotMenuPopup(i);
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(255, 255, 255, 18), 6 * S);
        if (crop != null)
        {
            var v = new Vg(dl, pos + new Vector2(size / 2), size / 40f);
            if (p.Dead)
                GardenPainter.Status(v, "dead", Time);
            else
                GardenPainter.Produce(v, crop.Id, Time);
        }

        ImGui.SameLine();
        ImGui.BeginGroup();
        var name = crop == null ? Loc.T("garden.plot_empty") : Loc.T(crop.NameKey);
        ImGui.TextUnformatted($"{i + 1}. {name}");
        if (crop == null)
        {
            ImGui.SameLine();
            if (SmallButton(Loc.T("garden.plant")))
                SmartPlot(i);
            ImGui.EndGroup();
            ImGui.Spacing();
            return;
        }

        if (p.Dead)
        {
            ImGui.SameLine();
            ImGui.TextColored(Bad, Loc.T("garden.dead"));
            ImGui.SameLine();
            if (SmallButton(Loc.T("garden.clear")))
                ShowGarden(Garden.Clear(i), Loc.T("garden.ok_clear"));
            ImGui.EndGroup();
            ImGui.Spacing();
            return;
        }

        var ripe = GardenSim.IsRipe(p, crop);
        var need = GardenSim.NeedHours(p, crop);
        var w = Math.Min(150 * S, ImGui.GetContentRegionAvail().X * 0.4f);
        Bars.Progress(ripe ? 1 : p.Growth / need, new Vector2(w, 8 * S), ripe ? Vg.Col(240, 200, 70) : Vg.Col(110, 190, 90), ripe ? Loc.T("garden.ripe") : GardenView.GardenTime(need - p.Growth));
        Bars.Progress(p.Water, new Vector2(w, 8 * S), Vg.Col(80, 160, 235), Loc.T("garden.water", (int)(p.Water * 100)));
        if (p.Sick)
        {
            ImGui.TextColored(Bad, Loc.T("garden.sick"));
            ImGui.SameLine();
        }

        if (p.Pests > 0)
        {
            ImGui.TextColored(Bad, Loc.T("garden.pests_short", p.Pests));
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("garden.pests_hint"));
            ImGui.SameLine();
        }

        if (p.Health < 100)
        {
            ImGui.TextColored(p.Health < 40 ? Bad : Dim, Loc.T("garden.health", (int)p.Health));
            ImGui.SameLine();
        }

        if (p.ButlerSaved)
        {
            ImGui.TextColored(new Vector4(0.6f, 0.8f, 1f, 1f), Loc.T("butler.saved_short"));
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("butler.saved_tip"));
            ImGui.SameLine();
        }

        if (p.Fertilized)
        {
            ImGui.TextColored(Good, Loc.T("garden.fertilized_short"));
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("garden.fertilized"));
            ImGui.SameLine();
        }

        if (ripe && SmallButton(Loc.T("garden.harvest")))
            ShowGarden(Garden.Harvest(i), Loc.T("garden.ok_harvest"));
        if (ripe)
            ImGui.SameLine();
        if (GardenSim.CanWater(p) && SmallButton(Loc.T("garden.water_btn")))
            ShowGarden(Garden.Water(i), Loc.T("garden.ok_water"));
        if (GardenSim.CanWater(p))
            ImGui.SameLine();
        if (p.Sick && SmallButton(Loc.T("garden.cure", Garden.Data.Remedy)))
            ShowGarden(Garden.Cure(i), Loc.T("garden.ok_cure"));
        if (p.Sick)
            ImGui.SameLine();
        if (!p.Fertilized && !ripe && SmallButton(Loc.T("garden.fertilize", Garden.Data.Fertilizer)))
            ShowGarden(Garden.Fertilize(i), Loc.T("garden.ok_fertilize"));
        if (!p.Fertilized && !ripe)
            ImGui.SameLine();
        if (SmallButton(Loc.T("garden.uproot")))
            ImGui.OpenPopup("##uproot");
        using (var pop = ImRaii.Popup("##uproot"))
        {
            if (pop)
            {
                ImGui.TextUnformatted(Loc.T("garden.uproot_ask", Loc.T(crop.NameKey)));
                if (ImGui.Button(Loc.T("garden.uproot")))
                {
                    ShowGarden(Garden.Clear(i), Loc.T("garden.ok_clear"));
                    ImGui.CloseCurrentPopup();
                }
            }
        }

        ImGui.EndGroup();
        ImGui.Spacing();
    }

    private void DrawSeeds()
    {
        ImGui.TextColored(Dim, Loc.T("garden.seeds_hint"));
        SupplyRow("fertilizer", GardenCatalog.FertilizerPrice, Garden.Data.Fertilizer, n => Garden.BuyFertilizer(n), Vg.Col(120, 95, 70));
        SupplyRow("remedy", GardenCatalog.RemedyPrice, Garden.Data.Remedy, n => Garden.BuyRemedy(n), 0);
        ImGui.Separator();

        var level = Garden.Level;
        foreach (var crop in GardenCatalog.Crops.Where(c => !c.Rare))
        {
            using var id = ImRaii.PushId(crop.Id);
            var locked = crop.Level > level;
            var size = 44 * S;
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(size));
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(255, 255, 255, 18), 6 * S);
            GardenPainter.SeedPacket(new Vg(dl, pos + new Vector2(size / 2), size / 34f), crop.Id, Time);
            if (locked)
                dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(20, 20, 30, 150), 6 * S);

            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextUnformatted(Loc.T(crop.NameKey));
            var have = Garden.Data.Seeds.TryGetValue(crop.Id, out var n) ? n : 0;
            if (have > 0)
            {
                ImGui.SameLine();
                ImGui.TextColored(Good, Loc.T("garden.have", have));
            }

            ImGui.TextColored(Dim, CropInfo(crop));
            var outOfSeason = !Seasons.InSeason(crop);
            if (crop.Season is { } season)
                ImGui.TextColored(outOfSeason ? Dim : new Vector4(0.6f, 0.9f, 0.6f, 1), Loc.T(outOfSeason ? "season.seed_off" : "season.seed_on", Loc.T(Seasons.Key(season))));
            if (locked)
            {
                ImGui.TextColored(Bad, Loc.T("garden.need_level", crop.Level));
            }
            else if (!outOfSeason)
            {
                NutIcon();
                ImGui.SameLine();
                ImGui.TextColored(Sim.Profile.Nuts >= Garden.SeedPrice(crop) ? Gold : Bad, Garden.SeedPrice(crop).ToString());
                ImGui.SameLine();
                if (SmallButton(Loc.T("shop.buy")))
                    ShowGarden(Garden.BuySeeds(crop.Id, 1), Loc.T("garden.ok_seeds", Loc.T(crop.NameKey)));
                ImGui.SameLine();
                if (SmallButton(Loc.T("shop.buy5")))
                    ShowGarden(Garden.BuySeeds(crop.Id, 5), Loc.T("garden.ok_seeds", Loc.T(crop.NameKey)));
            }

            ImGui.EndGroup();
            ImGui.Spacing();
        }
    }

    private string CropInfo(CropDef crop)
    {
        var parts = new System.Collections.Generic.List<string>
        {
            Loc.T("garden.info_grow", GardenView.GardenTime(crop.GrowHours / Garden.GrowthBonus)),
            crop.GivesNuts ? Loc.T("garden.info_nuts") : Loc.T("garden.info_sell", Garden.Price(GardenCatalog.BasketKey(crop.Id, CropQuality.Normal))),
        };
        if (crop.Regrow > 1)
            parts.Add(Loc.T("garden.info_regrow", crop.Regrow, GardenView.GardenTime(crop.RegrowHours)));
        if (crop.Light != CropLight.Any)
            parts.Add(Loc.T("garden.info_" + crop.Light.ToString().ToLowerInvariant()));
        if (crop.Fragile >= 1.2f)
            parts.Add(Loc.T("garden.info_fragile"));
        else if (crop.Fragile <= 0.7f)
            parts.Add(Loc.T("garden.info_hardy"));
        return string.Join(" · ", parts);
    }

    private void SupplyRow(string key, int price, int have, Func<int, GardenResult> buy, uint sackColor)
    {
        using var id = ImRaii.PushId(key);
        var size = 36 * S;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        var v = new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2, size * 0.55f), size / 30f);
        if (sackColor == 0)
            GardenPainter.Bottle(v);
        else
            GardenPainter.Sack(v, sackColor);
        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextUnformatted($"{Loc.T("garden." + key)}  ×{have}");
        ImGui.TextColored(Dim, Loc.T("garden." + key + "_desc"));
        // Precio y botones debajo de la descripción, para que nunca se salgan por la derecha.
        NutIcon();
        ImGui.SameLine();
        ImGui.TextColored(Sim.Profile.Nuts >= price ? Gold : Bad, price.ToString());
        ImGui.SameLine();
        if (SmallButton(Loc.T("shop.buy")))
            ShowGarden(buy(1), Loc.T("shop.bought", Loc.T("garden." + key)));
        ImGui.SameLine();
        if (SmallButton(Loc.T("shop.buy5")))
            ShowGarden(buy(5), Loc.T("shop.bought", Loc.T("garden." + key)));
        ImGui.EndGroup();
    }

    private void DrawBasket()
    {
        var basket = Garden.Data.Basket;
        if (basket.Count == 0)
        {
            ImGui.TextWrapped(Loc.T("garden.basket_empty"));
            return;
        }

        var total = Garden.BasketValue;
        if (IconButton(FontAwesomeIcon.Coins, Loc.T("garden.sell_all", total)))
        {
            var got = Garden.SellAll();
            ShowGarden(GardenResult.Ok, Loc.T("garden.ok_sold", got));
        }

        ImGui.TextColored(Dim, Loc.T("garden.basket_hint"));
        ImGui.Spacing();
        foreach (var key in basket.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
        {
            using var id = ImRaii.PushId(key);
            var (crop, quality) = GardenCatalog.ParseKey(key);
            var count = basket[key];
            var size = 40 * S;
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(size));
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(255, 255, 255, 18), 6 * S);
            GardenPainter.Produce(new Vg(dl, pos + new Vector2(size / 2), size / 40f), crop, Time);
            if (quality != CropQuality.Normal)
                new Vg(dl, pos + new Vector2(size - (8 * S), 8 * S), S).Star(0, 0, 5, GardenPainter.QualityColor(quality), Time);

            ImGui.SameLine();
            ImGui.BeginGroup();
            var qText = quality == CropQuality.Normal ? string.Empty : $" ({Loc.T("garden.q" + (int)quality)})";
            ImGui.TextUnformatted($"{Loc.T("crop." + crop)}{qText}  ×{count}");
            var price = Garden.Price(key);
            NutIcon();
            ImGui.SameLine();
            ImGui.TextColored(Gold, Loc.T("garden.each", price));
            ImGui.SameLine();
            if (SmallButton(Loc.T("garden.sell1")))
                ShowGarden(GardenResult.Ok, Loc.T("garden.ok_sold", Garden.Sell(key, 1)));
            // Con una sola unidad sobra el segundo botón (y con la misma etiqueta, ImGui lo trataba como el mismo y no respondía).
            if (count > 1)
            {
                ImGui.SameLine();
                if (SmallButton(Loc.T("garden.sell_n", count) + "##selln"))
                    ShowGarden(GardenResult.Ok, Loc.T("garden.ok_sold", Garden.Sell(key, count)));
            }
            if (GardenCatalog.Get(crop) is { SellPrice: > 0 } eatable)
            {
                ImGui.SameLine();
                if (SmallButton(Loc.T("garden.eat")))
                    Show(Sim.EatCrop(key), Loc.T("garden.ok_eat", Sim.Pet.Name, Loc.T("crop." + crop)));
                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(CropMealTip(eatable, quality));
            }

            ImGui.EndGroup();
            ImGui.Spacing();
        }
    }


    /// <summary>Lo que quita de hambre y da de alegría y salud una cosecha.</summary>
    private static string CropMealTip(CropDef crop, CropQuality quality)
    {
        var (hunger, happy, health) = PetSim.CropFood(crop, quality);
        var tip = Loc.T("garden.eat_tip", hunger, happy, health);
        if (crop.Buff is { } buff)
            tip += "\n" + Loc.T("adv.crop_buff", EffectText(buff, AdventureSim.CropBuffValue(buff, quality)), (int)AdventureSim.CropBuffHours);
        return tip;
    }

    /// <summary>En «Cuidar»: lo que hay en la cesta del huerto, para dárselo de comer.</summary>
    private void DrawCropMeals(float size)
    {
        var keys = Garden.Data.Basket.Where(kv => kv.Value > 0 && GardenCatalog.Get(GardenCatalog.ParseKey(kv.Key).Crop) is { SellPrice: > 0 })
            .Select(kv => kv.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
        if (keys.Count == 0)
            return;

        ImGui.TextColored(Dim, Loc.T("care.from_garden"));
        var flow = new Flow(size);
        foreach (var key in keys)
        {
            var (cropId, quality) = GardenCatalog.ParseKey(key);
            var crop = GardenCatalog.Get(cropId)!;
            flow.Next();
            var pos = ImGui.GetCursorScreenPos();
            var clicked = ImGui.InvisibleButton("##meal" + key, new Vector2(size));
            var hovered = ImGui.IsItemHovered();
            var dl = ImGui.GetWindowDrawList();
            var round = 6 * S;
            dl.AddRectFilled(pos, pos + new Vector2(size), hovered ? Vg.Col(255, 255, 255, 40) : Vg.Col(255, 255, 255, 18), round);
            GardenPainter.Produce(new Vg(dl, pos + new Vector2(size / 2), size / 40f), cropId, Time);
            if (quality != CropQuality.Normal)
                new Vg(dl, pos + new Vector2(size - (8 * S), 8 * S), S).Star(0, 0, 5, GardenPainter.QualityColor(quality), Time);
            Badge(pos, size, $"x{Garden.BasketCount(key)}");
            if (hovered)
            {
                var qText = quality == CropQuality.Normal ? string.Empty : $" ({Loc.T("garden.q" + (int)quality)})";
                UiKit.WrapTip($"{Loc.T(crop.NameKey)}{qText} x{Garden.BasketCount(key)}\n{CropMealTip(crop, quality)}");
            }

            if (clicked)
                Show(Sim.EatCrop(key));
        }
    }
    /// <summary>Lo que hace un adorno: sus bonos, o el abono que da si es una abonera.</summary>
    private static string DecorEffect(ItemDef item)
    {
        if (GardenCatalog.Compost(item.Id) is { } c)
            return Loc.T("garden.compost_effect", GardenView.GardenTime(c.Hours), c.Cap);
        return item.HasBonus ? BonusText(item) : Loc.T("bonus.decor_only");
    }

    /// <summary>Cuántos bonos de adornos hay activos (de tres) y cuánto baja cada uno.</summary>
    private void GardenBonusCount()
    {
        var active = BonusRules.Active(Garden.Data.Decor.Values.Where(Garden.IsBoosted));
        var text = Loc.T("garden.boost_count", active.Count, BonusRules.MaxItems);
        if (active.Count >= 2)
            text += " · " + Loc.T("bonus.pair", $"{BonusRules.Loss(active.Count) * 100:0}");
        ImGui.TextColored(BonusColor, text);
        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("garden.boost_tip", BonusRules.MaxItems));

        // El total que dan ahora los bonos activos, ya con la rebaja y el máximo aplicados.
        var lines = new System.Collections.Generic.List<string>();
        void Add(System.Func<ItemDef, float> pick, string key)
        {
            var v = Garden.DecorBonus(pick);
            if (v > 0.0005f)
                lines.Add("- " + Loc.T(key, $"{v * 100:0.#}"));
        }

        Add(d => d.GrowBoost, "bonus.grow");
        Add(d => d.WaterSave, "bonus.water");
        Add(d => d.SickSave, "bonus.sick");
        Add(d => d.SellBoost, "bonus.sell");
        Add(d => d.QualityBoost, "bonus.quality");
        Add(d => d.YieldBoost, "bonus.yield");
        Add(d => d.PestSave, "bonus.pests");
        if (lines.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("garden.boost_total_none"));
            return;
        }

        ImGui.TextUnformatted(Loc.T("garden.boost_total"));
        foreach (var line in lines)
            ImGui.TextColored(Good, line);
    }

    /// <summary>Activa o quita el bono de un adorno puesto, y avisa si ya hay tres.</summary>
    private void ToggleGardenBoost(string id)
    {
        if (Garden.ToggleBoost(id))
            return;
        message = Loc.T("garden.boost_full", BonusRules.MaxItems);
        messageUntil = DateTime.UtcNow.AddSeconds(5);
    }

    private void DrawDecor()
    {
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("garden.decor_hint"));
        GardenBonusCount();

        // Mover adornos por la escena, como los muebles de la casa.
        if (IconButton(gardenArranging ? FontAwesomeIcon.Check : FontAwesomeIcon.ArrowsAlt, Loc.T(gardenArranging ? "decor.done" : "garden.arrange")))
        {
            gardenArranging = !gardenArranging;
            gardenTry = null;
        }

        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("garden.arrange_tip"));
        if (Garden.Data.Moved.Count > 0)
        {
            ImGui.SameLine();
            if (IconButton(FontAwesomeIcon.Undo, Loc.T("decor.reset")))
            {
                Garden.Data.Moved.Clear();
                Sim.Touch();
            }
        }

        if (gardenArranging)
            ImGui.TextColored(Gold, Loc.T("garden.arrange_hint"));
        var decor = Garden.Data.Decor;
        var found = Sim.Profile.Owned.Where(FindCatalog.IsFind).Select(Catalog.Get).OfType<ItemDef>().Where(i => i.Kind == ItemKind.GardenDecor).ToList();
        if (gardenTry != null)
        {
            ImGui.TextColored(Gold, Loc.T("garden.preview_banner", Loc.T("item." + gardenTry)));
            ImGui.SameLine();
            if (SmallButton(Loc.T("garden.preview_stop")))
                gardenTry = null;
        }

        var allDecor = Catalog.GardenDecor.Concat(found).ToList();
        decorFilter.Draw("decorfilter", allDecor.Count(d => Sim.Has(d.Id)), allDecor.Count);
        foreach (var slot in DecorSlots)
        {
            var slotName = Loc.T("garden.slot_" + slot.ToString().ToLowerInvariant());
            var items = Catalog.GardenDecor.Where(d => d.GardenSlot == slot).Concat(found.Where(f => f.GardenSlot == slot))
                .Where(d => decorFilter.Matches(Sim.Has(d.Id), Loc.T("item." + d.Id), slotName)).ToList();
            if (items.Count == 0)
                continue;
            Section(slotName);
            foreach (var item in items)
            {
                using var id = ImRaii.PushId(item.Id);
                var size = new Vector2(64, 44) * S;
                var pos = ImGui.GetCursorScreenPos();
                var owned = Sim.Has(item.Id);
                var inUse = decor.TryGetValue(slot, out var cur) && cur == item.Id;
                var trying = gardenTry == item.Id;

                // Pulsar el dibujo: si es tuyo lo pones o lo quitas; si no, lo pruebas en la escena.
                if (ImGui.InvisibleButton("##decor", size))
                {
                    if (owned)
                    {
                        PlaceResult(Garden.ToggleDecor(item.Id), true);
                        gardenTry = null;
                    }
                    else
                    {
                        gardenTry = trying ? null : item.Id;
                    }
                }

                if (ImGui.IsItemHovered())
                    UiKit.WrapTip($"{Loc.T("item." + item.Id)}\n{DecorEffect(item)}\n\n{Loc.T(owned ? (inUse ? "garden.tip_remove" : "garden.tip_place") : "garden.tip_try")}");
                var dl = ImGui.GetWindowDrawList();
                GardenPainter.DecorIcon(dl, pos, pos + size, item.Id, Time);
                var boosted = inUse && Garden.IsBoosted(item.Id);
                if (inUse)
                    dl.AddRect(pos, pos + size, Vg.Col(255, 210, 80), 3, ImDrawFlags.None, 2.5f * S);
                if (boosted)
                {
                    // Estrellita en la esquina: este adorno da su bono.
                    var star = new Vg(dl, pos + new Vector2(size.X - (8 * S), 8 * S), S);
                    star.Star(0, 0, 6, Vg.Col(255, 215, 90), 0);
                }
                else if (trying)
                    dl.AddRect(pos, pos + size, Vg.Col(150, 210, 255), 3, ImDrawFlags.None, 2.5f * S);
                else if (!owned)
                    dl.AddRectFilled(pos, pos + size, Vg.Col(20, 20, 30, 110), 3);

                ImGui.SameLine();
                ImGui.BeginGroup();
                ImGui.TextUnformatted(Loc.T("item." + item.Id));
                if (inUse && item.HasBonus && !boosted)
                    ImGui.TextColored(Dim, DecorEffect(item) + " " + Loc.T("garden.boost_idle"));
                else if (item.HasBonus || GardenCatalog.Compost(item.Id) != null)
                    ImGui.TextColored(BonusColor, DecorEffect(item));
                else if (item.Kind == ItemKind.GardenDecor)
                    ImGui.TextColored(Dim, Loc.T("bonus.decor_only"));
                if (item.Found)
                    ImGui.TextColored(Gold, Loc.T("find.only"));
                if (owned)
                {
                    if (inUse)
                    {
                        ImGui.TextColored(Good, Loc.T("garden.in_use"));
                        ImGui.SameLine();
                        if (SmallButton(Loc.T("garden.remove")))
                            PlaceResult(Garden.ToggleDecor(item.Id), true);
                        if (item.HasBonus)
                        {
                            ImGui.SameLine();
                            if (SmallButton(Loc.T(boosted ? "garden.boost_off" : "garden.boost_on")))
                                ToggleGardenBoost(item.Id);
                            if (ImGui.IsItemHovered())
                                UiKit.WrapTip(Loc.T("garden.boost_tip", BonusRules.MaxItems));
                        }
                    }
                    else if (SmallButton(Loc.T("garden.place")))
                    {
                        PlaceResult(Garden.ToggleDecor(item.Id), true);
                        gardenTry = null;
                    }
                }
                else
                {
                    if (item.Achievement != null)
                    {
                        ImGui.TextColored(Dim, Loc.T("shop.locked", AchievementName(item.Achievement)));
                    }
                    else if (item.Special)
                    {
                        StampPrice(item.StampPrice);
                        ImGui.SameLine();
                        if (SmallButton(Loc.T("shop.buy")))
                        {
                            var r = Sim.BuySpecial(item.Id);
                            Show(r, Loc.T("shop.bought", Loc.T("item." + item.Id)));
                            if (r == ActionResult.Ok)
                            {
                                PlaceResult(Garden.ToggleDecor(item.Id), true);
                                gardenTry = null;
                            }
                        }

                        ImGui.SameLine();
                    }
                    else
                    {
                        NutIcon();
                        ImGui.SameLine();
                        ImGui.TextColored(Sim.Profile.Nuts >= item.Price ? Gold : Bad, item.Price.ToString());
                        ImGui.SameLine();
                        if (SmallButton(Loc.T("shop.buy")))
                        {
                            var r = Sim.Buy(item.Id);
                            Show(r, Loc.T("shop.bought", Loc.T("item." + item.Id)));
                            if (r == ActionResult.Ok)
                            {
                                PlaceResult(Garden.ToggleDecor(item.Id), true);
                                gardenTry = null;
                            }
                        }

                        ImGui.SameLine();
                    }

                    if (SmallButton(Loc.T(trying ? "garden.untry" : "garden.try")))
                        gardenTry = trying ? null : item.Id;
                }

                ImGui.EndGroup();
            }
        }

        decorFilter.DrawEmpty();
    }
}
