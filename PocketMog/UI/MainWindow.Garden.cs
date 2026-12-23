using System;
using System.Collections.Generic;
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

/// <summary>El huerto: la escena, los trabajos en cada parcela, semillas, cesta para vender y adornos.</summary>
public sealed partial class MainWindow
{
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
    private void DrawGardenScene(Vector2 size, float dt)
    {
        // El pícnic ocupa el sitio de la escena mientras dura.
        if (rest != null)
        {
            Service.MarkBusy();
            gardenTry = null;
            gardenArranging = false;
            DrawRest(size, dt);
            return;
        }

        if (tab != GardenTab || gardenSub != DecorSub)
            gardenTry = null;

        // Mover adornos y árboles: desde Decorar o desde Cultivar; al salir de esas pestañas se apaga.
        if (tab != GardenTab || (gardenSub != DecorSub && gardenSub != GrowSub))
            gardenArranging = false;

        GardenScene.Arranging = gardenArranging;
        GardenScene.Big = Config.GardenBig;
        GardenScene.ShowTown = !Sim.IsEgg && !gardenArranging;
        GardenScene.TownBlocked = TownBlocked;
        var clicked = GardenScene.Draw(size, gardenArranging ? null : gardenTry);
        if (GardenScene.BigClicked)
        {
            Config.GardenBig = !Config.GardenBig;
            Config.Save();
        }

        if (GardenScene.TownClicked)
            GoToTown("garden");

        if (GardenScene.CompostClicked)
        {
            CollectCompost();
        }
        else if (GardenScene.PicnicClicked)
        {
            GoPicnic();
        }
        else if (GardenScene.TreeClicked is >= 0 and var treeSlot)
        {
            // Árbol con fruta: se recoge; si no, se abre esa parte de Cultivar.
            if (Garden.Orchard[treeSlot].Ready > 0)
                CollectTree(treeSlot);
            else
                OpenGarden(GrowSub, "trees");
        }
        else if (GardenScene.HiveClicked is >= 0 and var hiveSlot)
        {
            if (Garden.Hives[hiveSlot].Ready > 0)
                CollectHoney(hiveSlot);
            else
                OpenGarden(GrowSub, "hives");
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
    /// y arrancar (con confirmación). Vacía: elegir qué plantar. Seca: quitarla.
    /// </summary>
    private void PlotMenuPopup(int index)
    {
        using var pop = ImRaii.Popup("##plotmenu");
        if (!pop || index < 0 || index >= Garden.OpenPlots)
            return;

        var p = Garden.Data.Plots[index];
        var crop = GardenCatalog.Get(p.Crop);
        if (p.Empty || crop == null)
        {
            SeedList(Loc.T("garden.seed_plot", index + 1), Loc.T("garden.seed_plot_tip", Garden.PlantEnergy), c =>
            {
                seedChoice = c.Id;
                ShowGarden(Garden.Plant(index, c.Id), Loc.T("garden.ok_plant", Loc.T(c.NameKey)));
            });
            return;
        }

        ImGui.TextColored(Gold, $"{index + 1}. {Loc.T(crop.NameKey)}");
        UiKit.Line();
        bool Item(string label, float energy, bool enabled = true)
            => ImGui.MenuItem(energy > 0 ? $"{label}  ({Loc.T("garden.menu_energy", energy)})" : label, string.Empty, false, enabled);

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
        FertilizeMenu(index, p, ripe);
        if (p.Sick && Item(Loc.T("garden.cure", Garden.Data.Remedy), Garden.CureEnergy, Garden.Data.Remedy > 0))
            ShowGarden(Garden.Cure(index), Loc.T("garden.ok_cure"));
        if (p.Pests > 0 && Item(Loc.T("pest.start_short"), GardenSim.PestGameCost, !GardenScene.GameActive))
            StartPestGame();

        UiKit.Line();
        using var uproot = ImRaii.Menu(Loc.T("garden.uproot"));
        if (!uproot)
            return;
        if (ImGui.MenuItem(Loc.T("garden.menu_uproot_yes", Loc.T(crop.NameKey))))
            ShowGarden(Garden.Clear(index), Loc.T("garden.ok_clear"));
    }
    /// <summary>«Abonar»: los abonos que hay, con lo que hace cada uno y los sacos que quedan.</summary>
    private void FertilizeMenu(int index, PlotData p, bool ripe)
    {
        if (p.Fertilized || ripe)
        {
            ImGui.MenuItem(p.Fertilized ? Loc.T("garden.menu_fertilized") : Loc.T("garden.fertilize", Garden.FertilizerTotal), string.Empty, false, false);
            return;
        }

        using var menu = ImRaii.Menu(Loc.T("garden.fertilize", Garden.FertilizerTotal));
        if (!menu)
            return;
        ImGui.TextColored(Dim, Loc.T("garden.menu_energy", Garden.FertilizeEnergy));
        foreach (var f in FertilizerCatalog.All)
        {
            var have = Garden.FertilizerCount(f);
            if (ImGui.MenuItem($"{Loc.T(f.NameKey)} ×{have}", string.Empty, false, have > 0))
                ShowGarden(Garden.Fertilize(index, f), Loc.T("garden.ok_fertilize"));
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                WrapTip(Loc.T(f.DescKey));
        }

        UiKit.Line();
        if (ImGui.MenuItem(Loc.T("garden.buy_fert")))
            OpenGarden(ShopSub, "ferts");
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
                OpenGarden(ShopSub, "seeds");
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

    /// <summary>Huerto > Tienda: todo lo que se compra para el huerto. Un botón por grupo y, debajo, solo lo de ese grupo.</summary>
    private void DrawGardenShop()
    {
        var owned = GardenCatalog.Trees.Count(d => Garden.HasTree(d.Id));
        var groups = new[]
        {
            (Id: "seeds", Icon: FontAwesomeIcon.Seedling, Text: Loc.T("garden.tab_seeds"), Note: Garden.Data.Seeds.Values.Sum().ToString(), Color: Vg.Col(110, 190, 90), Hint: Loc.T("garden.seeds_hint")),
            (Id: "ferts", Icon: FontAwesomeIcon.Recycle, Text: Loc.T("garden.shop_ferts"), Note: Garden.FertilizerTotal.ToString(), Color: Vg.Col(215, 150, 90), Hint: Loc.T("garden.ferts_hint")),
            (Id: "remedies", Icon: FontAwesomeIcon.Medkit, Text: Loc.T("garden.shop_remedies"), Note: Garden.Data.Remedy.ToString(), Color: Vg.Col(235, 110, 110), Hint: Loc.T("garden.remedy_hint")),
            (Id: "trees", Icon: FontAwesomeIcon.Tree, Text: Loc.T("orchard.tab"), Note: $"{owned}/{GardenCatalog.Trees.Length}", Color: Vg.Col(120, 200, 150), Hint: Loc.T("garden.trees_hint")),
        };
        if (gardenJump != null && Array.FindIndex(groups, g => g.Id == gardenJump) is >= 0 and var jump)
            gardenGroup = jump;
        gardenJump = null;

        gardenGroup = SmallPills("gshop", groups.Select(g => new TileTab(g.Icon, $"{g.Text} ({g.Note})", g.Color, 0, Loc.T("garden.shop_have", g.Note))).ToArray(), Math.Clamp(gardenGroup, 0, groups.Length - 1));
        ImGui.Spacing();
        ImGui.TextColored(Dim, groups[gardenGroup].Hint);
        ImGui.Spacing();
        switch (groups[gardenGroup].Id)
        {
            case "seeds":
                DrawSeeds();
                break;
            case "trees":
                DrawTreeCatalog();
                break;
            default:
                using (var grid = Cards("##supplies" + gardenGroup, 330))
                {
                    if (!grid.Open)
                        break;
                    if (groups[gardenGroup].Id == "remedies")
                    {
                        SupplyCard(grid, "garden.remedy", GardenCatalog.RemedyPrice, Garden.Data.Remedy, n => Garden.BuyRemedy(n), 0);
                        break;
                    }

                    foreach (var f in FertilizerCatalog.All)
                        SupplyCard(grid, f.NameKey, f.Price, Garden.FertilizerCount(f), n => Garden.BuyFertilizer(f, n), GardenPainter.FertilizerColor(f), FertilizerTags(f));
                }

                break;
        }
    }

    /// <summary>Lo que hace un abono, en datos cortos: «+25 % de velocidad · Calidad: buena».</summary>
    private DotPart[] FertilizerTags(FertilizerDef f)
    {
        var speed = f.Speed + (Garden.Has("g_compost") ? 0.25f : 0);
        return new[]
        {
            new DotPart(Loc.T("fert.tag_speed", MathF.Round(speed * 100)), BonusColor),
            new DotPart(Loc.T(f.Quality >= 0.3f ? "fert.tag_q3" : f.Quality >= 0.2f ? "fert.tag_q2" : "fert.tag_q1"), BonusColor),
            new DotPart(f.Thirst < 1 ? Loc.T("fert.tag_dew") : f.Risk < 1 ? Loc.T("fert.tag_guard") : f.Bounty > 0 ? Loc.T("fert.tag_bounty", MathF.Round(f.Bounty * 100)) : string.Empty, Good),
        };
    }

    private void DrawSeeds()
    {
        using var grid = Cards("##seeds", 330);
        if (!grid.Open)
            return;
        var level = Garden.Level;
        var (buy, buy5) = (Loc.T("shop.buy"), Loc.T("shop.buy5"));
        var side = SideWidth(buy, buy5);
        // Primero las que se pueden comprar; luego las de otra estación y las que piden más nivel.
        foreach (var crop in GardenCatalog.Crops.Where(c => !c.Rare).OrderBy(c => c.Level > level ? 2 : Seasons.InSeason(c) ? 0 : 1))
        {
            using var id = ImRaii.PushId(crop.Id);
            var locked = crop.Level > level;
            var off = !Seasons.InSeason(crop);
            using var card = grid.Next();
            card.Body(
                44 * S,
                side,
                () =>
                {
                    var size = 44 * S;
                    var pos = IconBox(new Vector2(size));
                    var dl = ImGui.GetWindowDrawList();
                    GardenPainter.SeedPacket(new Vg(dl, pos + new Vector2(size / 2), size / 34f), crop.Id, Time);
                    if (locked)
                        dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(20, 20, 30, 150), 6 * S);
                },
                () =>
                {
                    ImGui.TextUnformatted(Loc.T(crop.NameKey));
                    var have = Garden.Data.Seeds.TryGetValue(crop.Id, out var n) ? n : 0;
                    if (have > 0)
                        InlineText(Good, Loc.T("garden.have", have));
                    ImGui.TextColored(Dim, CropInfo(crop));
                    if (crop.Season is { } season)
                        ImGui.TextColored(off ? Dim : new Vector4(0.6f, 0.9f, 0.6f, 1), Loc.T(off ? "season.seed_off" : "season.seed_on", Loc.T(Seasons.Key(season))));
                    if (locked)
                        ImGui.TextColored(Bad, Loc.T("garden.need_level", crop.Level));
                },
                locked || off ? null : () =>
                {
                    var price = Garden.SeedPrice(crop);
                    SidePrice(NutIcon, price.ToString(), Sim.Profile.Nuts >= price ? Gold : Bad);
                    if (SideButton(buy))
                        ShowGarden(Garden.BuySeeds(crop.Id, 1), Loc.T("garden.ok_seeds", Loc.T(crop.NameKey)));
                    if (SideButton(buy5))
                        ShowGarden(Garden.BuySeeds(crop.Id, 5), Loc.T("garden.ok_seeds", Loc.T(crop.NameKey)));
                });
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

    private void SupplyCard(CardGrid grid, string key, int price, int have, Func<int, GardenResult> buy, uint sackColor, DotPart[]? tags = null)
    {
        using var id = ImRaii.PushId(key);
        var (one, five) = (Loc.T("shop.buy"), Loc.T("shop.buy5"));
        using var card = grid.Next();
        card.Body(
            44 * S,
            SideWidth(one, five),
            () =>
            {
                var size = 44 * S;
                var pos = IconBox(new Vector2(size));
                var v = new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2, size * 0.55f), size / 34f);
                if (sackColor == 0)
                    GardenPainter.Bottle(v);
                else
                    GardenPainter.Sack(v, sackColor);
            },
            () =>
            {
                ImGui.TextUnformatted(Loc.T(key));
                InlineText(have > 0 ? Good : Dim, Loc.T("garden.have", have));
                if (tags != null)
                    DotLine(0, tags);
                ImGui.TextColored(Dim, Loc.T(key + (tags != null ? ".desc" : "_desc")));
            },
            () =>
            {
                SidePrice(NutIcon, price.ToString(), Sim.Profile.Nuts >= price ? Gold : Bad);
                if (SideButton(one))
                    ShowGarden(buy(1), Loc.T("shop.bought", Loc.T(key)));
                if (SideButton(five))
                    ShowGarden(buy(5), Loc.T("shop.bought", Loc.T(key)));
            });
    }

    private void DrawBasket()
    {
        var basket = Garden.Data.Basket;
        var total = Garden.BasketValue;
        if (!Fold("basket", Loc.T("garden.tab_basket"), FontAwesomeIcon.ShoppingBasket, basket.Count > 0 ? Loc.T("garden.note_basket", basket.Values.Sum(), total) : null))
            return;
        if (basket.Count == 0)
        {
            ImGui.TextWrapped(Loc.T("garden.basket_empty"));
            return;
        }

        if (ActionButton(FontAwesomeIcon.Coins, Loc.T("garden.sell_all", total)))
        {
            var got = Garden.SellAll();
            ShowGarden(GardenResult.Ok, Loc.T("garden.ok_sold", got));
        }

        using var grid = Cards("##basket", 262);
        if (!grid.Open)
            return;
        foreach (var key in basket.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
        {
            using var id = ImRaii.PushId(key);
            if (!basket.TryGetValue(key, out var count))
                continue;
            var (crop, quality) = GardenCatalog.ParseKey(key);
            var sellAll = Loc.T("garden.sell_n", count);
            var food = GardenCatalog.Get(crop) is { SellPrice: > 0 } eatable ? eatable : null;
            using var card = grid.Next();
            card.Body(
                42 * S,
                SideWidth(Loc.T("garden.sell1"), sellAll, Loc.T("garden.eat")),
                () =>
                {
                    var size = 42 * S;
                    var pos = IconBox(new Vector2(size));
                    var dl = ImGui.GetWindowDrawList();
                    GardenPainter.Produce(new Vg(dl, pos + new Vector2(size / 2), size / 40f), crop, Time);
                    if (quality != CropQuality.Normal)
                        new Vg(dl, pos + new Vector2(size - (8 * S), 8 * S), S).Star(0, 0, 5, GardenPainter.QualityColor(quality), Time);
                },
                () =>
                {
                    var qText = quality == CropQuality.Normal ? string.Empty : $" ({Loc.T("garden.q" + (int)quality)})";
                    ImGui.TextUnformatted($"{Loc.T("crop." + crop)}{qText}  ×{count}");
                    NutIcon();
                    ImGui.SameLine();
                    ImGui.TextColored(Gold, Loc.T("garden.each", Garden.Price(key)));
                },
                () =>
                {
                    if (SideButton(Loc.T("garden.sell1")))
                        ShowGarden(GardenResult.Ok, Loc.T("garden.ok_sold", Garden.Sell(key, 1)));
                    // Con una sola unidad sobra el segundo botón (y con la misma etiqueta, ImGui lo trataba como el mismo y no respondía).
                    if (count > 1 && SideButton(sellAll + "##selln"))
                        ShowGarden(GardenResult.Ok, Loc.T("garden.ok_sold", Garden.Sell(key, count)));
                    if (food == null)
                        return;
                    if (SideButton(Loc.T("garden.eat")))
                        Show(Sim.EatCrop(key), Loc.T("garden.ok_eat", Sim.Pet.Name, Loc.T("crop." + crop)));
                    if (ImGui.IsItemHovered())
                        WrapTip(CropMealTip(food, quality));
                });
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
            Slot(dl, pos, pos + new Vector2(size), hovered);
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
        var active = BonusRules.Active(Garden.PlacedDecor.Where(Garden.IsBoosted));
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
                lines.Add("- " + Loc.T(key, Loc.N($"{v * 100:0.#}")));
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
        using (var card = Card("gardenbonus"))
        {
            if (card.Visible)
            {
                using var wrapBonus = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
                GardenBonusCount();
            }
        }

        ImGui.Spacing();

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
                Garden.ResetPlaces();
            }
        }

        if (gardenArranging)
            ImGui.TextColored(Gold, Loc.T("garden.arrange_hint"));
        var found = Sim.Profile.Owned.Where(FindCatalog.IsFind).Select(Catalog.Get).OfType<ItemDef>().Where(i => i.Kind == ItemKind.GardenDecor).ToList();
        if (gardenTry != null)
        {
            ImGui.TextColored(Gold, Loc.T("garden.preview_banner", Loc.T("item." + gardenTry)));
            ImGui.SameLine();
            if (IconButton(FontAwesomeIcon.Times, Loc.T("garden.preview_stop")))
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
            if (!Fold("decor." + slot, slotName, DecorSlotIcon(slot), Loc.T("group.have", items.Count(d => Sim.Has(d.Id)), items.Count)))
                continue;
            using (var grid = Cards("##decor" + slot, 285, 2))
            {
                if (grid.Open)
                {
                    foreach (var item in items)
                        DecorCard(grid, item, Garden.IsPlaced(item.Id));
                }
            }

            ImGui.Spacing();
        }

        decorFilter.DrawEmpty();
    }

    private static FontAwesomeIcon DecorSlotIcon(GardenSlot slot) => slot switch
    {
        GardenSlot.Compost => FontAwesomeIcon.Recycle,
        GardenSlot.Fence => FontAwesomeIcon.GripLines,
        GardenSlot.Path => FontAwesomeIcon.Road,
        GardenSlot.Left => FontAwesomeIcon.ArrowAltCircleLeft,
        GardenSlot.Right => FontAwesomeIcon.ArrowAltCircleRight,
        GardenSlot.Scarecrow => FontAwesomeIcon.ShieldAlt,
        GardenSlot.Pots => FontAwesomeIcon.Seedling,
        GardenSlot.Lights => FontAwesomeIcon.Lightbulb,
        _ => FontAwesomeIcon.Leaf,
    };

    /// <summary>Un adorno: dibujo (al pulsarlo se pone, se quita o se prueba), lo que da y sus botones.</summary>
    private void DecorCard(CardGrid grid, ItemDef item, bool inUse)
    {
        var owned = Sim.Has(item.Id);
        var trying = gardenTry == item.Id;
        var boosted = inUse && Garden.IsBoosted(item.Id);
        var buyable = !owned && item.Achievement == null;
        var labels = new List<string>();
        if (inUse && item.HasBonus)
            labels.Add(Loc.T(boosted ? "garden.boost_off" : "garden.boost_on"));
        labels.Add(Loc.T(owned ? (inUse ? "adv.unequip" : "adv.equip") : trying ? "garden.untry" : "garden.try"));
        if (buyable)
            labels.Add(Loc.T("shop.buy"));

        void Toggle()
        {
            var before = Garden.Data.Extra?.Count ?? 0;
            var ok = Garden.ToggleDecor(item.Id);
            gardenTry = null;
            if (!ok || Garden.Data.Extra?.Count > before)
            {
                // Los de más van a los prados: la vista va a enseñar dónde ha quedado.
                message = ok ? Loc.T("garden.extra_placed") : Loc.T("garden.extra_full", GardenSim.MaxExtra);
                messageUntil = DateTime.UtcNow.AddSeconds(5);
            }

            if (ok && Garden.Data.Moved.TryGetValue(item.Id, out var spot) && Garden.IsPlaced(item.Id))
                GardenScene.ShowSpot(spot.X);
        }

        using var id = ImRaii.PushId(item.Id);
        using var card = grid.Next(inUse || trying);
        if (!card.Visible)
            return;
        card.Body(72 * S, SideWidth(labels.ToArray()), () =>
        {
            var size = new Vector2(70, 50) * S;
            var pos = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton("##decor", size))
            {
                if (owned)
                    Toggle();
                else
                    gardenTry = trying ? null : item.Id;
            }

            if (ImGui.IsItemHovered())
                UiKit.WrapTip($"{Loc.T("item." + item.Id)}\n{DecorEffect(item)}{(AchievementOrigin(item) is { } origin ? "\n" + origin : string.Empty)}\n\n{Loc.T(owned ? (inUse ? "garden.tip_remove" : "garden.tip_place") : "garden.tip_try")}");
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(pos - new Vector2(2.4f * S), pos + size + new Vector2(2.4f * S), Vg.Col(36, 20, 22), 5 * S);
            GardenPainter.DecorIcon(dl, pos, pos + size, item.Id, Time);
            if (!owned && !trying)
                dl.AddRectFilled(pos, pos + size, Vg.Col(20, 20, 30, 80), 3 * S);
            dl.AddRect(pos - new Vector2(S), pos + size + new Vector2(S), inUse ? Vg.Col(255, 210, 80) : trying ? Vg.Col(150, 210, 255) : Vg.Col(196, 148, 96), 4 * S, ImDrawFlags.None, (inUse || trying ? 2.4f : 1.5f) * S);
            if (boosted)
                new Vg(dl, pos + new Vector2(size.X - (8 * S), 8 * S), S).Star(0, 0, 6, Vg.Col(255, 215, 90), 0);
        }, () =>
        {
            ImGui.TextColored(inUse ? Gold : new Vector4(1f, 0.95f, 0.86f, 1), Loc.T("item." + item.Id));
            if (inUse && item.HasBonus && !boosted)
                ImGui.TextColored(Dim, DecorEffect(item) + " " + Loc.T("garden.boost_idle"));
            else if (item.HasBonus || GardenCatalog.Compost(item.Id) != null)
                ImGui.TextColored(BonusColor, DecorEffect(item));
            else if (item.Kind == ItemKind.GardenDecor)
                ImGui.TextColored(Dim, Loc.T("bonus.decor_only"));
            if (item.Found)
                ImGui.TextColored(Gold, Loc.T("find.only"));
            if (inUse)
                ImGui.TextColored(Good, Loc.T("garden.in_use"));
            else if (!owned && item.Achievement != null)
                ImGui.TextColored(Dim, Loc.T("shop.locked", AchievementName(item.Achievement)));
        }, () =>
        {
            if (buyable)
            {
                if (item.Special)
                    SidePrice(StampIcon, item.StampPrice.ToString(), Sim.Profile.Stamps >= item.StampPrice ? StampColor : Bad);
                else
                    SidePrice(NutIcon, item.Price.ToString(), Sim.Profile.Nuts >= item.Price ? Gold : Bad);
                if (SideButton(Loc.T("shop.buy")))
                {
                    var r = item.Special ? Sim.BuySpecial(item.Id) : Sim.Buy(item.Id);
                    Show(r, Loc.T("shop.bought", Loc.T("item." + item.Id)));
                    if (r == ActionResult.Ok)
                        Toggle();
                }
            }

            if (owned)
            {
                if (SideButton(Loc.T(inUse ? "adv.unequip" : "adv.equip")))
                    Toggle();
                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(Loc.T(inUse ? "garden.remove" : "garden.place"));
                if (!inUse || !item.HasBonus)
                    return;
                if (SideButton(Loc.T(boosted ? "garden.boost_off" : "garden.boost_on")))
                    ToggleGardenBoost(item.Id);
                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(Loc.T("garden.boost_tip", BonusRules.MaxItems));
            }
            else if (SideButton(Loc.T(trying ? "garden.untry" : "garden.try")))
            {
                gardenTry = trying ? null : item.Id;
            }
        });
    }
}
