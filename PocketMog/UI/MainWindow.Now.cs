using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>El cuadro «Ahora mismo» (lo pendiente, con un botón para ir) y las explicaciones del botón Ayuda.</summary>
public sealed partial class MainWindow
{
    /// <summary>Cuántas cosas se ven en «Ahora mismo» sin pulsar «Ver más».</summary>
    private const int NowShown = 4;

    private bool nowAll;

    /// <summary>Pantalla que se está viendo, para saber si es la primera vez que se abre.</summary>
    private string helpPage = string.Empty;

    private bool helpOpen;

    /// <summary>Se ha abierto sola (la primera vez): enseña lo más importante y el resto se pide con un botón.</summary>
    private bool helpShort;

    /// <summary>«Ahora mismo» ya se ve entero en la columna del moogle: en Cuidar no se repite.</summary>
    private bool nowAtLeft;

    /// <summary>Algo pendiente: qué es, el botón y a dónde lleva. <paramref name="Gold"/>: lo más importante.</summary>
    private readonly record struct NowItem(FontAwesomeIcon Icon, uint Color, string Text, string Button, Action Go, bool Gold = false);

    /// <summary>Lo pendiente, de más a menos importante.</summary>
    private List<NowItem> NowItems()
    {
        var list = new List<NowItem>();
        void Trip()
        {
            tab = AdventureTab;
            advSub = 0;
        }

        // Aventura.
        var adventure = TabColor(AdventureTab);
        if (Adv.HasNews && Adv.Data.Last is { } last)
            list.Add(new(FontAwesomeIcon.Compass, adventure, Loc.T("now.back", Sim.Pet.Name, Loc.T("adv.place." + last.Place)), Loc.T("now.back_go"), Trip, true));
        if (Adv.Data.Active is { } a)
        {
            if (Adv.OpenQuestion != null)
                list.Add(new(FontAwesomeIcon.QuestionCircle, adventure, Loc.T("now.question", Sim.Pet.Name), Loc.T("now.question_go"), Trip, true));
            var left = Math.Max(0, (a.EndUtc - Sim.Now).TotalHours);
            list.Add(new(FontAwesomeIcon.Compass, adventure, Loc.T("adv.away_at", Sim.Pet.Name, Loc.T("adv.place." + a.Place), Loc.T("adv.role." + a.Role)) + "\n" + Loc.T("adv.banner", GardenView.GardenTime(left)), Loc.T("adv.banner_go"), Trip));
        }

        // Huerto.
        var garden = TabColor(GardenTab);
        var plots = Enumerable.Range(0, Garden.OpenPlots).Select(i => Garden.Data.Plots[i]).ToList();
        var ripe = Enumerable.Range(0, Garden.OpenPlots).Count(Garden.IsRipe);
        if (ripe > 0)
            list.Add(new(FontAwesomeIcon.Seedling, garden, Loc.T(ripe == 1 ? "now.ripe_1" : "garden.tile_ripe", ripe), Loc.T("now.garden_go"), () => OpenGarden(GrowSub), true));
        var trees = Garden.Orchard.Sum(o => o.Ready);
        if (trees > 0)
            list.Add(new(FontAwesomeIcon.Tree, garden, Loc.T(trees == 1 ? "now.trees_1" : "hint.pending_trees", trees), Loc.T("now.trees_go"), () => OpenGarden(GrowSub, "trees"), true));
        var honey = Garden.HoneyReady;
        if (honey > 0)
            list.Add(new(FontAwesomeIcon.Archway, garden, Loc.T(honey == 1 ? "now.honey_1" : "now.honey", honey), Loc.T("now.honey_go"), () => OpenGarden(GrowSub, "hives"), true));

        // Premios sin recoger y encargos que ya se pueden entregar.
        var orders = Garden.OrdersReady;
        if (orders > 0)
        {
            list.Add(new(FontAwesomeIcon.ClipboardList, TabColor(TownTab), Loc.T(orders == 1 ? "now.orders_1" : "now.orders", orders), Loc.T("now.orders_go"), () =>
            {
                tab = TownTab;
                townSub = 0;
            }, true));
        }

        if (Town.Waiting is > 0 and var waiting)
        {
            list.Add(new(FontAwesomeIcon.City, TabColor(TownTab), Loc.T(waiting == 1 ? "now.town_1" : "now.town", waiting), Loc.T("now.town_go"), () =>
            {
                tab = TownTab;
                townSub = VillageSub;
            }, true));
        }

        if (Sea.Waiting is > 0 and var sailor)
            list.Add(new(FontAwesomeIcon.Anchor, TabColor(TownTab), Loc.T(sailor == 1 ? "sea.waiting_1" : "sea.waiting", sailor), Loc.T("now.sea_go"), () => OpenHarbor(SailorPart), true));
        if (Farm.Waiting > 0)
        {
            list.Add(new(FontAwesomeIcon.Tractor, TabColor(TownTab), FarmWaiting().Replace("\n", " "), Loc.T("now.farm_go"), () =>
            {
                tab = TownTab;
                townSub = FarmSub;
            }, true));
        }

        // Un sitio recién abierto: su explicación acaba de aparecer en la guía.
        var learn = plugin.GuideWindow.News;
        if (learn.Count > 0)
        {
            var names = string.Join(", ", learn.Select(k => Loc.T($"guide.{k}.title")));
            list.Add(new(FontAwesomeIcon.BookOpen, Vg.Col(240, 200, 90), Loc.T("now.guide", names), Loc.T("now.guide_go"), () => plugin.GuideWindow.Show(learn[0]), true));
        }

        void Tasks()
        {
            tab = DailyTab;
            dailySub = 0;
        }

        var tasks = Sim.Dailies.Data.Tasks.Count(id => !Sim.Dailies.Data.Claimed.Contains(id));
        if (Sim.Dailies.AnyToClaim)
            list.Add(new(FontAwesomeIcon.CalendarCheck, TabColor(DailyTab), Loc.T("hint.pending_daily"), Loc.T("now.daily_claim"), Tasks, true));
        if (Adv.AnyBestiaryToClaim)
        {
            list.Add(new(FontAwesomeIcon.Paw, adventure, PrizesText(Adv.BestiaryPrizes), Loc.T(Adv.BestiaryPrizes == 1 ? "now.bestiary_go" : "now.bestiary_go_n"), () =>
            {
                tab = AdventureTab;
                advSub = 4;
            }, true));
        }

        // Plantas que necesitan algo.
        var care = new List<string>();
        void Need(int n, string key)
        {
            if (n > 0)
                care.Add(Loc.T(key, n));
        }

        Need(plots.Count(p => !p.Empty && !p.Dead && p.Water < 0.3f), "now.dry");
        Need(plots.Count(p => !p.Dead && p.Sick), "now.sick");
        Need(plots.Count(p => !p.Dead && p.Pests > 0), "now.pests");
        Need(plots.Count(p => p.Dead), "now.dead");
        if (care.Count > 0)
            list.Add(new(FontAwesomeIcon.Leaf, garden, Loc.T("now.plants", string.Join(", ", care)), Loc.T("now.garden_go"), () => OpenGarden(GrowSub)));

        // Lo que no corre prisa.
        var points = GardenSkills.PointsFree(Garden.Data);
        if (points > 0)
            list.Add(new(FontAwesomeIcon.ProjectDiagram, Vg.Col(115, 160, 240), Loc.T(points == 1 ? "now.points_1" : "now.points", points), Loc.T(points == 1 ? "now.points_go_1" : "now.points_go"), () => OpenGarden(UpgradesSub, "skills")));
        var role = Adv.Points(Adv.Data.Role);
        if (role > 0 && !Adv.Away)
        {
            list.Add(new(FontAwesomeIcon.UserGraduate, adventure, Loc.T(role == 1 ? "now.role_1" : "now.role", role, Loc.T("adv.role." + Adv.Data.Role)), Loc.T(role == 1 ? "now.points_go_1" : "now.points_go"), () =>
            {
                tab = AdventureTab;
                advSub = 2;
            }));
        }

        if (tasks > 0 && !Sim.Dailies.AnyToClaim)
            list.Add(new(FontAwesomeIcon.CalendarCheck, TabColor(DailyTab), Loc.T(tasks == 1 ? "now.daily_1" : "now.daily", tasks), Loc.T("now.daily_go"), Tasks));
        return list;
    }

    /// <summary>Arriba del todo en Cuidar: lo que hay pendiente en todo el plugin y un botón para ir a cada cosa.</summary>
    private void NowBox()
    {
        var items = NowItems();
        using (var card = Card("##now", items.Any(i => i.Gold)))
        {
            if (!card.Visible)
                return;
            ImGui.TextColored(Gold, Loc.T("now.title"));
            if (items.Count == 0)
            {
                using var wrap = Dalamud.Interface.Utility.Raii.ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
                ImGui.TextColored(Dim, Loc.T("now.none", Sim.Pet.Name));
            }

            var shown = nowAll || items.Count <= NowShown + 1 ? items.Count : NowShown;
            for (var i = 0; i < shown; i++)
            {
                var item = items[i];
                if (ActionRow(item.Icon, item.Color, item.Text, item.Button + "##now" + i, item.Gold, card.Inner))
                    item.Go();
            }

            if (items.Count > NowShown + 1 && UiKit.SmallButton(nowAll ? Loc.T("now.less") : Loc.T("now.more", items.Count - NowShown)))
                nowAll = !nowAll;
        }

        ImGui.Spacing();
    }

    /// <summary>
    /// El mismo cuadro en el hueco que queda debajo de las barras, desde cualquier pantalla. Si no cabe entero, enseña lo primero y un botón
    /// lleva a Cuidar, donde está completo.
    /// </summary>
    private void NowLeft(float width)
    {
        if (games.Active != MinigameKind.None || towerFight != null)
            return;
        ImGui.Spacing();
        var room = ImGui.GetContentRegionAvail().Y - (4 * S);
        var pad = 9 * S;
        var gap = ImGui.GetStyle().ItemSpacing.Y;
        var line = ImGui.GetTextLineHeight();
        var inner = width - (pad * 2);
        var items = NowItems();
        var used = (pad * 2) + line;
        var fits = 0;
        var more = ImGui.GetFrameHeight() + gap;
        for (var i = 0; i < items.Count; i++)
        {
            var next = used + gap + ActionRowHeight(items[i].Text, items[i].Button, inner);
            if (next + (i < items.Count - 1 ? more : 0) > room)
                break;
            used = next;
            fits++;
        }

        if (items.Count == 0)
        {
            used += gap + ImGui.CalcTextSize(Loc.T("now.none", Sim.Pet.Name), false, inner).Y;
            if (used > room)
                return;
        }
        else if (fits == 0 || (fits < items.Count && tab == CareTab))
        {
            return;
        }

        nowAtLeft = fits == items.Count;
        using var card = Card("##nowleft", items.Any(i => i.Gold));
        if (!card.Visible)
            return;
        ImGui.TextColored(Gold, Loc.T("now.title"));
        if (items.Count == 0)
        {
            using var wrap = Dalamud.Interface.Utility.Raii.ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
            ImGui.TextColored(Dim, Loc.T("now.none", Sim.Pet.Name));
        }

        for (var i = 0; i < fits; i++)
        {
            if (ActionRow(items[i].Icon, items[i].Color, items[i].Text, items[i].Button + "##nowleft" + i, items[i].Gold, card.Inner))
                items[i].Go();
        }

        if (fits < items.Count && UiKit.SmallButton(Loc.T("now.more", items.Count - fits) + "##nowleft"))
            (tab, nowAll) = (CareTab, true);
    }

    // ---------------- Ayuda ----------------

    /// <summary>
    /// Las explicaciones de la pantalla abierta, enteras. Salen solas la primera vez que se entra en cada una; después se
    /// guardan en el botón Ayuda.
    /// </summary>
    private List<string> HelpTexts()
    {
        var (sub, _) = SubPage();
        var list = new List<string>();
        void Add(string key, params object[] args) => list.Add(Loc.T(key, args));
        void Titled(string title, string text) => list.Add(title + HelpTitle + text);
        switch (tab)
        {
            case CareTab:
                Add("care.tip");
                break;
            case ShopTab:
                Add("help.shop");
                break;
            case HomeTab:
                Add("home.tip");
                Add("home.extra_tip");
                Add("home.bg_tip");
                Add("rest.tip");
                Add("bonus.count_tip", BonusRules.MaxItems);
                break;
            case WardrobeTab:
                Add(sub == 0 ? "help.titles" : sub == 7 ? "fantasia.desc" : "help.wardrobe");
                if (sub == 3)
                    Add("fantasia.desc");
                break;
            case GamesTab:
                Add("game.intro");
                Add("game.diff_note");
                if (sub == RivalSub)
                    Add("games.players_off");
                break;
            case AdventureTab when sub == 0:
                Add("adv.cost_hint");
                Add("adv.away_hint");
                break;
            case AdventureTab when sub == 1:
                Add("adv.form_hint");
                Add("adv.gear_hint");
                break;
            case AdventureTab when sub == 2:
                Add("adv.skills_hint");
                break;
            case AdventureTab when sub == 3:
                Add("adv.gear_hint");
                Titled(Loc.T("adv.seeds"), Loc.T("adv.seeds_hint"));
                break;
            case AdventureTab when sub == 4:
                Add("adv.best_intro", BestiaryCatalog.Tiers[0], BestiaryCatalog.Tiers[1], BestiaryCatalog.Tiers[2]);
                break;
            case AdventureTab when sub == 5:
                Add("tower.intro", TowerCatalog.RunsPerDay, (int)TowerCatalog.FloorEnergy);
                break;
            case AdventureTab:
                Add("adv.hist_intro", AdventureCatalog.HistorySize);
                break;
            case GardenTab when sub == GrowSub:
                Add("garden.hint");
                Titled(Loc.T("orchard.tab"), Loc.T("orchard.hint"));
                Titled(Loc.T("hive.tab"), Loc.T("hive.hint"));
                Titled(Loc.T("pest.title"), Loc.T("pest.tip", (int)Garden.PestGameSeconds));
                Titled(Loc.T("tree.title"), Loc.T("tree.tip", (int)GardenSim.TreeCooldownHours));
                break;
            case GardenTab when sub == ShopSub:
                Titled(Loc.T("garden.tab_seeds"), Loc.T("garden.seeds_hint"));
                Titled(Loc.T("garden.shop_ferts"), Loc.T("garden.ferts_hint"));
                break;
            case GardenTab when sub == BasketSub:
                Titled(Loc.T("garden.tab_basket"), Loc.T("garden.basket_hint"));
                Titled(Loc.T("cook.tab"), Loc.T("cook.intro", (int)CookingCatalog.CookEnergy));
                break;
            case GardenTab when sub == DecorSub:
                Add("garden.decor_hint");
                Add("garden.arrange_tip");
                Add("garden.boost_tip", BonusRules.MaxItems);
                break;
            case GardenTab:
                Titled(Loc.T("skills.tab"), Loc.T("skills.intro"));
                Add("skills.xp_tip");
                Titled(Loc.T("butler.tab"), Loc.T("butler.intro"));
                break;
            case TownTab when sub == 0:
                Add("order.intro", OrderCatalog.BestFriend);
                Add("order.missing_where");
                break;
            case TownTab when sub == 1:
                Add("town.neighbors_intro", OrderCatalog.Neighbors.Length, OrderCatalog.PerDay);
                Add("order.intro", OrderCatalog.BestFriend);
                break;
            case TownTab when sub == VillageSub:
                Titled(Loc.T("help.town.walk_t"), Loc.T("help.town.walk"));
                Titled(Loc.T("help.town.marks_t"), Loc.T("help.town.marks"));
                Titled(Loc.T("help.town.cases_t"), Loc.T("help.town.cases"));
                Titled(Loc.T("help.town.grow_t"), Loc.T("help.town.grow"));
                if (Town.Has("bridge"))
                    Titled(Loc.T("guide.beach.title"), Loc.T("help.town.beach"));
                if (Town.Has("stairs"))
                    Titled(Loc.T("guide.hill.title"), Loc.T("help.town.hill"));
                break;
            case TownTab when sub == HarborSub:
                Titled(Loc.T("help.sea.boat_t"), Loc.T("help.sea.boat"));
                Titled(Loc.T("help.sea.fish_t"), Loc.T("help.sea.fish"));
                Titled(Loc.T("help.sea.storm_t"), Loc.T("help.sea.storm"));
                Titled(Loc.T("help.sea.sailor_t"), Loc.T("help.sea.sailor"));
                break;
            case TownTab when sub == FarmSub && !Sim.Farm.Open:
                Add("farm.closed", FarmSim.GardenLevel);
                break;
            case TownTab when sub == FarmSub:
                Titled(Loc.T("help.farm.field_t"), Loc.T("help.farm.field"));
                Titled(Loc.T("help.farm.barn_t"), Loc.T("help.farm.barn"));
                Titled(Loc.T("help.farm.fun_t"), Loc.T("help.farm.fun"));
                Titled(Loc.T("help.farm.beasts_t"), Loc.T("help.farm.beasts"));
                Titled(Loc.T("help.farm.tractor_t"), Loc.T("help.farm.tractor"));
                break;
            case TownTab when sub == LakePlaceSub:
                Titled(Loc.T("lake.help_how_t"), Loc.T("lake.help_how"));
                Titled(Loc.T("lake.help_zones_t"), Loc.T("lake.help_zones", LakeCatalog.OpenPerDay, LakeCatalog.Zones.Length));
                Titled(Loc.T("lake.help_quality_t"), Loc.T("lake.help_quality"));
                break;
            case TownTab when sub == WoodsPlaceSub:
                Titled(Loc.T("woods.help_how_t"), Loc.T("woods.help_how"));
                Titled(Loc.T("woods.help_zones_t"), Loc.T("woods.help_zones", WoodsCatalog.OpenPerDay, WoodsCatalog.Zones.Length));
                Titled(Loc.T("lake.help_quality_t"), Loc.T("woods.help_quality"));
                break;
            case DailyTab when sub == 0:
                Add("daily.intro", Sim.Pet.Name);
                Titled(Loc.T("daily.duty_title"), Loc.T("daily.duty_intro", DailyCatalog.QuestNuts));
                break;
            case DailyTab:
                Add("daily.shop_intro");
                Titled(Loc.T("bazaar.adventure"), Loc.T("kgear.intro"));
                break;
            case CollectionTab:
                if (sub == 0)
                    Add("find.intro", Sim.Pet.Name);
                else
                    Add(sub == 1 ? "help.album" : "help.achievements");
                break;
        }

        return list;
    }

    /// <summary>Cambia de pantalla de ayuda: la primera vez sale abierta; al irse de ella ya no vuelve a salir sola.</summary>
    private void TrackHelp()
    {
        var page = TabName(tab) + "." + SubPage().Index;
        if (page == helpPage)
            return;
        if (helpPage.Length > 0 && Config.HelpSeen.Add(helpPage))
            Config.Save();
        helpPage = page;
        helpOpen = helpShort = !Config.HelpSeen.Contains(page);
    }

    /// <summary>Abre o guarda las explicaciones de esta pantalla (y ya no salen solas).</summary>
    private void ToggleHelp()
    {
        helpOpen = !helpOpen;
        helpShort = false;
        if (Config.HelpSeen.Add(helpPage))
            Config.Save();
    }
}
