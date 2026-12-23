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

/// <summary>
/// El menú Huerto y su primera pantalla, Cultivar: lo que se puede hacer ahora, las parcelas y los árboles.
/// </summary>
public sealed partial class MainWindow
{
    // Los cinco submenús del huerto.
    private const int GrowSub = 0;
    private const int ShopSub = 1;
    private const int BasketSub = 2;
    private const int DecorSub = 3;
    private const int UpgradesSub = 4;

    /// <summary>Parte de la pantalla a la que hay que bajar al abrirla (por ejemplo, «seeds» si no quedan semillas).</summary>
    private string? gardenJump;

    /// <summary>Grupo de la tienda del huerto (semillas, abonos, remedios o árboles).</summary>
    private int gardenGroup;

    /// <summary>Abre el huerto por una de sus pantallas y, si se dice, baja hasta esa parte.</summary>
    private void OpenGarden(int sub, string? part = null)
    {
        tab = GardenTab;
        gardenSub = sub;
        gardenJump = part;
        if (part != null)
            Config.Folded.Remove(part);
    }

    /// <summary>Parte de la pantalla que se pliega. Sale abierta; si el jugador la cierra, se guarda y sigue cerrada otro día.</summary>
    private bool Fold(string id, string text, FontAwesomeIcon icon, string? note = null)
    {
        if (gardenJump == id)
        {
            ImGui.SetScrollHereY(0);
            gardenJump = null;
        }

        var open = !Config.Folded.Contains(id);
        var was = open;
        FoldSection(id, text, icon, note, ref open);
        if (open != was)
        {
            if (open)
                Config.Folded.Remove(id);
            else
                Config.Folded.Add(id);
            Config.Save();
        }

        return open;
    }

    private void DrawGarden()
    {
        var ripe = Enumerable.Range(0, Garden.OpenPlots).Count(Garden.IsRipe);
        var trees = Garden.Orchard.Sum(o => o.Ready);
        var points = GardenSkills.PointsFree(Garden.Data);
        var honey = Garden.HoneyReady;
        var ready = string.Join("\n", new[] { ripe > 0 ? Loc.T(ripe == 1 ? "now.ripe_1" : "garden.tile_ripe", ripe) : null, trees > 0 ? Loc.T(trees == 1 ? "now.trees_1" : "hint.pending_trees", trees) : null, honey > 0 ? Loc.T(honey == 1 ? "now.honey_1" : "now.honey", honey) : null }.OfType<string>());
        var grow = Loc.T("garden.tab_grow");
        var upgrades = Loc.T("garden.tab_upgrades");
        var tiles = new TileTab[]
        {
            new(FontAwesomeIcon.Seedling, grow, Vg.Col(110, 190, 90), ripe + trees + honey, WithHint("garden", GrowSub, ready.Length > 0 ? ready : null), Old: ripe + trees + honey > 0 ? $"{grow} ({ripe + trees + honey})" : null),
            new(FontAwesomeIcon.Store, Loc.T("garden.tab_shop"), Vg.Col(235, 185, 80), Tip: Hint("garden", ShopSub)),
            new(FontAwesomeIcon.ShoppingBasket, Loc.T("garden.tab_food"), Vg.Col(240, 145, 60), Tip: Hint("garden", BasketSub)),
            new(FontAwesomeIcon.PaintBrush, Loc.T("garden.tab_decor"), Vg.Col(230, 130, 175), Tip: Hint("garden", DecorSub)),
            new(FontAwesomeIcon.ProjectDiagram, upgrades, Vg.Col(115, 160, 240), points, WithHint("garden", UpgradesSub, points > 0 ? SkillsTabLabel() : null), Old: points > 0 ? $"{upgrades} ({points})" : null),
        };
        gardenSub = TileTabs("gardentabs", tiles, Math.Clamp(gardenSub, 0, tiles.Length - 1));
        if (Classic)
            UiKit.Line();

        // Cada pantalla con su propio desplazamiento: al cambiar se empieza por arriba.
        using var child = ImRaii.Child("##gardenlist" + gardenSub, Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        GardenStatus();
        ImGui.Spacing();
        switch (gardenSub)
        {
            case GrowSub:
                DrawGrow();
                break;
            case ShopSub:
                DrawGardenShop();
                break;
            case BasketSub:
                DrawBasket();
                DrawKitchen();
                break;
            case DecorSub:
                DrawDecor();
                break;
            default:
                if (Fold("skills", Loc.T("skills.tab"), FontAwesomeIcon.ProjectDiagram))
                    DrawSkills();
                if (Fold("butler", Loc.T("butler.tab"), FontAwesomeIcon.Feather, Loc.T(Garden.Data.Butler ? "butler.title_have" : "butler.title")))
                    DrawButler();
                break;
        }
    }

    /// <summary>Nivel del huerto, abono, remedio, energía, estación y tiempo, en una línea. Con el ratón encima, cada dato se explica.</summary>
    private void GardenStatus()
    {
        var level = Garden.Level;
        var (from, to) = GardenCatalog.LevelRange(level);
        var summary = Loc.T("garden.summary", Garden.OpenPlots, GardenCatalog.MaxPlots, Garden.FertilizerTotal, Garden.Data.Remedy);
        var energy = (int)Sim.Pet.Energy;
        var weather = GameWeather.NameOf(Service.Weather);
        var season = Loc.T(Seasons.Key(Seasons.Now));
        season = char.ToUpper(season[0]) + season[1..];
        DotLine(
            0,
            new DotPart(to > from ? Loc.T("garden.line_level", level, Garden.Data.Xp - from, to - from) : Loc.T("garden.xp_max", level), Dim, (to > from ? Loc.T("garden.xp", level, Garden.Data.Xp - from, to - from) : Loc.T("garden.xp_max", level)) + "\n" + summary),
            new DotPart($"{Loc.T("garden.fertilizer")} ×{Garden.FertilizerTotal}", Dim, string.Join("\n", FertilizerCatalog.All.Select(f => $"{Loc.T(f.NameKey)} ×{Garden.FertilizerCount(f)}")) + "\n\n" + Loc.T("garden.fert_where")),
            new DotPart($"{Loc.T("garden.line_remedy")} ×{Garden.Data.Remedy}", Dim, Loc.T("garden.remedy_desc")),
            new DotPart(Loc.T("garden.line_energy", energy), energy < 15 ? Bad : Dim, Loc.T("garden.energy_now", Sim.Pet.Name, energy) + "\n\n" + Loc.T("garden.costs_tip", Garden.PlantEnergy, Garden.WaterEnergy, Garden.HarvestEnergy, Garden.CureEnergy, Garden.ClearEnergy, Garden.FertilizeEnergy)),
            new DotPart(season, new Vector4(0.6f, 0.85f, 0.6f, 1), Loc.T("season.now", Loc.T(Seasons.Key(Seasons.Now)))),
            new DotPart(Service.Raining ? Loc.T("garden.raining") : weather, Service.Raining ? new Vector4(0.65f, 0.82f, 1, 1) : Dim, weather.Length > 0 ? Loc.T(Service.Raining ? "garden.weather_rain" : "garden.weather", weather) : null));
    }

    private void DrawGrow()
    {
        GardenActions();

        // Parcelas.
        var open = Garden.OpenPlots;
        var note = Loc.T("garden.note_plots", open, GardenCatalog.MaxPlots) + (open < GardenCatalog.MaxPlots ? "  ·  " + Loc.T("garden.note_next", open + 1, GardenCatalog.LevelForPlot(open)) : string.Empty);
        if (Fold("plots", Loc.T("garden.tab_plots"), FontAwesomeIcon.Seedling, note))
        {
            using (var grid = Cards("##plots", 262))
            {
                if (grid.Open)
                {
                    for (var i = 0; i < open; i++)
                    {
                        using var id = ImRaii.PushId(i);
                        PlotCard(grid, i, Garden.Data.Plots[i]);
                    }
                }
            }

            if (open + 1 < GardenCatalog.MaxPlots)
            {
                var next = Enumerable.Range(open, GardenCatalog.MaxPlots - open).Select(i => Loc.T("garden.next_plot", i + 1, GardenCatalog.LevelForPlot(i)));
                ImGui.TextColored(Dim, Loc.T("garden.next_plots", string.Join(", ", next)));
            }
        }

        DrawOrchard();
        DrawHives();
    }

    /// <summary>
    /// Lo que se puede hacer ahora, en botones (en dorado lo que más conviene). Lo que no, en una línea gris con el motivo.
    /// </summary>
    private void GardenActions()
    {
        var plots = Garden.Data.Plots;
        var open = Garden.OpenPlots;
        var ripe = Enumerable.Range(0, open).Count(Garden.IsRipe);
        var thirsty = Enumerable.Range(0, open).Count(i => GardenSim.CanWater(plots[i]));
        var pests = Garden.PestPlots;
        var wait = Garden.TreeWait(DateTime.UtcNow);
        var playing = GardenScene.GameActive;
        var not = new List<string>();
        var why = new List<string>();
        var first = true;

        bool Do(FontAwesomeIcon icon, string label, string? tip = null, bool gold = true, bool list = false)
        {
            if (!first)
                ImGui.SameLine();
            first = false;
            var clicked = ActionButton(icon, label, gold, list);
            if (tip != null && ImGui.IsItemHovered())
                WrapTip(tip);
            return clicked;
        }

        if (ripe > 0)
        {
            if (Do(FontAwesomeIcon.HandHoldingHeart, Loc.T("garden.harvest_all", ripe, ripe * Garden.HarvestEnergy)))
                AllDone(Garden.HarvestAll(), ripe, Garden.HarvestEnergy, Loc.T("garden.ok_harvest"));
        }
        else
        {
            not.Add(Loc.T("garden.no_harvest"));
        }

        if (thirsty > 0)
        {
            if (Do(FontAwesomeIcon.Tint, Loc.T("garden.water_all", thirsty, thirsty * Garden.WaterEnergy)))
                AllDone(Garden.WaterAll(), thirsty, Garden.WaterEnergy, Loc.T("garden.ok_water"));
        }
        else
        {
            not.Add(Loc.T("garden.no_water"));
        }

        var pestTip = Loc.T("pest.tip", (int)Garden.PestGameSeconds);
        if (pests > 0 && !playing)
        {
            if (Do(FontAwesomeIcon.Hammer, Loc.T("pest.start", pests, GardenSim.PestGameCost), pestTip))
                StartPestGame();
        }
        else
        {
            not.Add(Loc.T(pests > 0 ? "garden.no_pests_playing" : "garden.no_pests"));
            why.Add((pests > 0 ? Loc.T("pest.start", pests, GardenSim.PestGameCost) : Loc.T("pest.start_none")) + "\n" + pestTip);
        }

        // El árbol siempre está a la vista: si se está recuperando, en gris y con lo que falta.
        var treeWait = wait > TimeSpan.Zero;
        using (ImRaii.Disabled(treeWait || playing))
        {
            if (Do(FontAwesomeIcon.Tree, (treeWait ? Loc.T("tree.start_wait", GardenView.GardenTime(wait.TotalHours)) : Loc.T("tree.start", GardenSim.TreeGameCost)) + "##tree", null, !treeWait && !playing))
                StartTreeGame();
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            WrapTip((treeWait ? Loc.T("tree.wait", GardenView.GardenTime(wait.TotalHours)) + "\n\n" : string.Empty) + Loc.T("tree.tip", (int)GardenSim.TreeCooldownHours));

        if (Town.PicnicDone)
        {
            not.Add(Loc.T("rest.picnic_not"));
            why.Add(GardenView.PicnicTip(Town));
        }
        else if (!playing && Do(FontAwesomeIcon.Utensils, Loc.T("rest.picnic_do", RestCatalog.PicnicEnergy), GardenView.PicnicTip(Town), Town.CanPicnic() == RestResult.Ok))
        {
            GoPicnic();
        }

        if (Garden.CompostBin is { } bin)
        {
            var ready = Garden.Data.CompostReady;
            var tip = Loc.T("garden.compost_tip", GardenView.GardenTime(bin.Hours), bin.Cap);
            if (ready > 0)
            {
                if (Do(FontAwesomeIcon.Recycle, Loc.T("garden.compost_collect", ready), tip))
                    CollectCompost();
            }
            else
            {
                not.Add(Loc.T("garden.no_compost", GardenView.GardenTime(Garden.CompostLeft)));
                why.Add(Loc.T("garden.compost_next_short", GardenView.GardenTime(Garden.CompostLeft)) + "\n" + tip);
            }
        }

        // Semilla con la que se planta al pulsar una parcela vacía.
        var seed = SeedToPlant();
        if (seed == null)
        {
            if (Do(FontAwesomeIcon.ShoppingBasket, Loc.T("garden.buy_seeds"), Loc.T("garden.no_seeds"), Enumerable.Range(0, open).Any(i => plots[i].Empty)))
                OpenGarden(ShopSub, "seeds");
        }
        else
        {
            if (Do(FontAwesomeIcon.Seedling, $"{Loc.T("garden.seed_pick")} {Loc.T("crop." + seed)} ×{Garden.Data.Seeds[seed]}##seedpick", Loc.T("garden.seed_tip"), false, true))
                ImGui.OpenPopup("##seeds");
            using var pop = ImRaii.Popup("##seeds");
            if (pop)
                SeedList(Loc.T("garden.seed_title"), Loc.T("garden.seed_title_tip"), crop => seedChoice = crop.Id);
        }

        if (not.Count > 0)
            NotNow(Loc.T("garden.not_now", string.Join(", ", not)), string.Join("\n\n", why));
    }

    /// <summary>Semillas que tienes, para elegir una: dibujo, cuántas quedan y lo que tardan. Al final, ir a por más.</summary>
    private void SeedList(string title, string tip, Action<CropDef> pick)
    {
        var mine = GardenCatalog.Crops.Where(c => Garden.Data.Seeds.TryGetValue(c.Id, out var n) && n > 0).ToList();
        string Info(CropDef c) => $"{Loc.T("garden.have", Garden.Data.Seeds[c.Id])} · {Loc.T("garden.info_grow", GardenView.GardenTime(c.GrowHours / Garden.GrowthBonus))}";

        ImGui.TextColored(Gold, title);
        ImGui.TextColored(Dim, tip);
        UiKit.Line();
        if (mine.Count > 0)
        {
            var line = ImGui.GetTextLineHeight();
            var row = (line * 2) + (10 * S);
            var art = row - (6 * S);
            var gap = 8 * S;
            var scroll = mine.Count > 7;
            var width = Math.Max(ImGui.CalcTextSize(tip).X, mine.Max(c => Math.Max(ImGui.CalcTextSize(Loc.T(c.NameKey)).X, ImGui.CalcTextSize(Info(c)).X)) + art + (gap * 3));
            if (scroll)
                width += ImGui.GetStyle().ScrollbarSize;

            // Con muchas semillas se desliza la lista, no el título ni el botón de comprar.
            using var space = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(0, 2 * S));
            using var list = ImRaii.Child("##seedlist", new Vector2(width, (row + (2 * S)) * Math.Min(mine.Count, 7.5f)), false);
            if (list)
            {
                var current = SeedToPlant();
                foreach (var crop in mine)
                {
                    using var id = ImRaii.PushId(crop.Id);
                    var pos = ImGui.GetCursorScreenPos();
                    if (ImGui.Selectable("##seed", crop.Id == current, ImGuiSelectableFlags.None, new Vector2(0, row)))
                    {
                        // Si era la última semilla, ya no está en la bolsa: no se sigue dibujando la lista.
                        pick(crop);
                        ImGui.CloseCurrentPopup();
                        break;
                    }

                    if (ImGui.IsItemHovered())
                        WrapTip(CropInfo(crop));
                    var dl = ImGui.GetWindowDrawList();
                    GardenPainter.Produce(new Vg(dl, pos + new Vector2((gap / 2) + (art / 2), row / 2), art / 40f), crop.Id, Time);
                    var text = pos + new Vector2(art + (gap * 1.5f), (row - (line * 2)) / 2);
                    dl.AddText(text, ImGui.GetColorU32(ImGuiCol.Text), Loc.T(crop.NameKey));
                    dl.AddText(text + new Vector2(0, line), ImGui.ColorConvertFloat4ToU32(Dim), Info(crop));
                }
            }
        }

        UiKit.Line();
        if (!ImGui.MenuItem(Loc.T(mine.Count > 0 ? "garden.seed_more" : "garden.buy_seeds")))
            return;
        OpenGarden(ShopSub, "seeds");
    }

    /// <summary>Línea gris con lo que ahora no se puede hacer y por qué.</summary>
    private static void NotNow(string text, string tip)
    {
        var line = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        var x = line + (7 * S);
        CenteredIcon(ImGui.GetWindowDrawList(), FontAwesomeIcon.Clock, pos + new Vector2(line / 2, line / 2), line * 0.85f, Vg.Col(165, 160, 155, 200));
        ImGui.SetCursorScreenPos(pos + new Vector2(x, 0));
        ImGui.TextColored(new Vector4(Dim.X, Dim.Y, Dim.Z, 0.8f), text);
        if (tip.Length > 0 && ImGui.IsItemHovered())
            WrapTip(tip);
    }

    /// <summary>Una parcela: la planta, cuánto le falta, el agua y cómo está. Lo urgente, en un botón; lo demás, en «Opciones».</summary>
    private void PlotCard(CardGrid grid, int i, PlotData p)
    {
        var crop = GardenCatalog.Get(p.Crop);
        var ripe = crop != null && !p.Dead && GardenSim.IsRipe(p, crop);
        var bad = crop != null && (p.Dead || p.Sick || p.Pests > 0);
        using var card = grid.Next(ripe || bad);
        if (!card.Visible)
            return;

        // Dibujo.
        var size = 42 * S;
        var pos = IconBox(new Vector2(size), crop == null);
        if (ImGui.IsItemHovered())
            GardenView.PlotTooltip(Garden, i);
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            ImGui.OpenPopup("##plotmenu");
        if (crop != null)
        {
            var v = new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2), size / 40f);
            if (p.Dead)
                GardenPainter.Status(v, "dead", Time);
            else
                GardenPainter.Produce(v, crop.Id, Time);
        }

        // Nombre, a todo lo ancho.
        var x = pos.X + size + (10 * S);
        var right = pos.X + card.Inner;
        ImGui.SetCursorScreenPos(new Vector2(x, pos.Y));
        ImGui.BeginGroup();
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + (right - x)))
            ImGui.TextColored(crop == null ? Dim : new Vector4(0.95f, 0.94f, 0.92f, 1), $"{i + 1}. {(crop == null ? Loc.T("garden.plot_empty") : Loc.T(crop.NameKey))}");

        // Botones, abajo a la derecha: lo que toca hacer y, si hace falta, el de opciones.
        var row = ImGui.GetCursorScreenPos();
        (string Label, Action Do)? now = null;
        if (crop == null)
            now = (Loc.T("garden.plant"), () => SmartPlot(i));
        else if (p.Dead)
            now = (Loc.T("garden.clear"), () => ShowGarden(Garden.Clear(i), Loc.T("garden.ok_clear")));
        else if (p.Sick)
            now = (Loc.T("garden.cure", Garden.Data.Remedy), () => ShowGarden(Garden.Cure(i), Loc.T("garden.ok_cure")));
        else if (ripe)
            now = (Loc.T("garden.harvest"), () => ShowGarden(Garden.Harvest(i), Loc.T("garden.ok_harvest")));
        else if (p.Pests > 0)
            now = (Loc.T("garden.squash"), StartPestGame);
        else if (GardenSim.CanWater(p) && !Garden.Raining)
            now = (Loc.T("garden.water_btn"), () => ShowGarden(Garden.Water(i), Loc.T("garden.ok_water")));

        var pad = ImGui.GetStyle().FramePadding.X * 2;
        var options = Loc.T("garden.options");
        var seed = crop == null ? SeedToPlant() : null;
        var menu = crop == null ? seed != null : !p.Dead;
        var frame = ImGui.GetFrameHeight();
        var nowW = now is { } n0 ? ImGui.CalcTextSize(n0.Label).X + pad : 0;
        var menuW = !menu ? 0 : now == null ? ImGui.CalcTextSize(options).X + pad : frame;
        var sideW = nowW + menuW + (nowW > 0 && menuW > 0 ? 4 * S : 0);
        var leftW = Math.Max(40 * S, right - x - sideW - (8 * S));

        if (crop != null && !p.Dead)
        {
            var need = GardenSim.NeedHours(p, crop);
            Bars.Progress(ripe ? 1 : p.Growth / need, new Vector2(leftW, 7 * S), ripe ? Vg.Col(240, 200, 70) : Vg.Col(110, 190, 90));
            var health = p.Health < 100;
            DotLine(
                leftW,
                new DotPart(ripe ? Loc.T("garden.ripe") : Loc.T("bar.ripe_in", GardenView.GardenTime(need - p.Growth)), ripe ? Gold : Dim),
                new DotPart(ripe ? string.Empty : Loc.T("garden.water", (int)(p.Water * 100)), p.Water < 0.3f ? Bad : Dim),
                new DotPart(p.Sick ? Loc.T("garden.sick") : string.Empty, Bad),
                new DotPart(p.Pests > 0 ? Loc.T("garden.pests_short", p.Pests) : string.Empty, Bad, Loc.T("garden.pests_hint")),
                new DotPart(health ? Loc.T("garden.health", (int)p.Health) : string.Empty, p.Health < 40 ? Bad : Dim),
                new DotPart(p.ButlerSaved ? Loc.T("butler.saved_short") : string.Empty, new Vector4(0.6f, 0.8f, 1f, 1f), Loc.T("butler.saved_tip")),
                new DotPart(p.Fertilized ? Loc.T("garden.fertilized_short") : string.Empty, Good, FertilizerCatalog.On(p) is { } feed ? Loc.T("garden.fertilized", Loc.T(feed.NameKey)) + "\n" + Loc.T(feed.DescKey) : null));
        }
        else if (p.Dead)
        {
            DotLine(leftW, new DotPart(Loc.T("garden.dead"), Bad));
        }
        else if (crop == null)
        {
            DotLine(leftW, new DotPart(seed == null ? Loc.T("garden.no_seeds") : $"{Loc.T("garden.seed_pick")} {Loc.T("crop." + seed)}", Dim, seed == null ? null : Loc.T("garden.seed_tip")));
        }

        ImGui.SetCursorScreenPos(new Vector2(right - sideW, row.Y + (2 * S)));
        if (now is { } act)
        {
            if (ActionButtonText(act.Label + "##now", new Vector2(nowW, frame), ripe || bad || crop == null))
                act.Do();
            if (menu)
                ImGui.SameLine(0, 4 * S);
        }

        if (menu)
        {
            bool open;
            if (now == null)
            {
                open = UiKit.Button(options, new Vector2(menuW, frame));
            }
            else
            {
                using (ImRaii.PushFont(UiBuilder.IconFont))
                    open = UiKit.Button((crop == null ? FontAwesomeIcon.CaretDown : FontAwesomeIcon.EllipsisH).ToIconString() + "##opt", new Vector2(menuW, frame));
                if (ImGui.IsItemHovered())
                    WrapTip(crop == null ? Loc.T("garden.seed_other") : options);
            }

            if (open)
                ImGui.OpenPopup("##plotmenu");
        }

        ImGui.EndGroup();
        PlotMenuPopup(i);
    }
}
