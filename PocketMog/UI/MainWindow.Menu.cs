using System;
using System.Linq;
using Dalamud.Interface;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Lo que enseña el menú de la izquierda y el título de cada pantalla. Los menús van por grupos, cada grupo de un color: tu moogle, jugar,
/// el campo y lo que consigues. Cada uno avisa de lo que tienes pendiente y explica para qué sirve.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Color del grupo de cada menú.</summary>
    private static uint TabColor(int id) => id switch
    {
        CareTab or WardrobeTab or HomeTab or ShopTab => Vg.Col(235, 135, 175),
        GamesTab or AdventureTab => Vg.Col(240, 150, 70),
        GardenTab or TownTab => Vg.Col(110, 190, 90),
        _ => Vg.Col(130, 165, 240),
    };

    /// <summary>Nombre del menú en los textos «hint.*».</summary>
    private static string TabName(int id) => id switch
    {
        CareTab => "care",
        ShopTab => "shop",
        HomeTab => "home",
        GardenTab => "garden",
        AdventureTab => "adventure",
        WardrobeTab => "wardrobe",
        GamesTab => "games",
        CollectionTab => "collection",
        DailyTab => "daily",
        _ => "town",
    };

    private static string Hint(string menu, int sub) => Loc.T($"hint.{menu}.{sub}");

    private static string[] Hints(string menu, int count) => Enumerable.Range(0, count).Select(i => Hint(menu, i)).ToArray();

    /// <summary>Explicación de la pestaña y, debajo, lo que tiene pendiente.</summary>
    private static string WithHint(string menu, int sub, string? pending) => pending == null ? Hint(menu, sub) : Hint(menu, sub) + "\n\n" + pending;

    /// <summary>Pestaña con algo esperando: brilla en dorado y lleva el globo rojo con cuántas cosas son.</summary>
    private static TileTab PendingTab(FontAwesomeIcon icon, string label, int index, int count, string tip) => new(icon, label, TileColor(index), count, tip, true, $"{label} ({count})");

    /// <summary>Frase de los premios del bestiario que faltan por recoger.</summary>
    private static string PrizesText(int count) => count == 1 ? Loc.T("hint.pending_bestiary") : Loc.T("hint.pending_bestiary_n", count);

    /// <summary>Lo que hay pendiente en un menú: cuántas cosas y el texto que lo dice (nulo = nada).</summary>
    private (int Count, string? Text) Pending(int id)
    {
        switch (id)
        {
            case GardenTab:
            {
                var ripe = Enumerable.Range(0, Garden.OpenPlots).Count(Garden.IsRipe);
                var trees = Garden.Orchard.Sum(o => o.Ready);
                var points = GardenSkills.PointsFree(Garden.Data);
                var text = string.Join("\n", new[] { ripe > 0 ? Loc.T(ripe == 1 ? "now.ripe_1" : "garden.tile_ripe", ripe) : null, trees > 0 ? Loc.T(trees == 1 ? "now.trees_1" : "hint.pending_trees", trees) : null, points > 0 ? Loc.T(points == 1 ? "now.points_1" : "now.points", points) : null }.OfType<string>());
                return (ripe + trees + points, text.Length > 0 ? text : null);
            }

            case TownTab:
            {
                var ready = Garden.OrdersReady;
                var waiting = Town.Waiting;
                var text = string.Join("\n", new[] { Farm.Waiting > 0 ? FarmWaiting() : null, ready > 0 ? OrdersTabLabel() : null, waiting > 0 ? Loc.T(waiting == 1 ? "hint.pending_town_1" : "hint.pending_town", waiting) : null }.OfType<string>());
                return (ready + waiting + Farm.Waiting, text.Length > 0 ? text : null);
            }

            case DailyTab:
            {
                var done = Sim.Dailies.Data.Tasks.Select(DailyCatalog.Get).OfType<DailyTaskDef>().Count(Sim.Dailies.CanClaim);
                return (done, done > 0 ? Loc.T("hint.pending_daily") : null);
            }


            case AdventureTab:
            {
                var prizes = Adv.BestiaryPrizes;
                var news = new[] { Adv.OpenQuestion != null ? Loc.T("hint.pending_question", Sim.Pet.Name) : null, Adv.HasNews ? Loc.T("hint.pending_back", Sim.Pet.Name) : null, prizes > 0 ? PrizesText(prizes) : null }.OfType<string>().ToList();
                return (news.Count + Math.Max(0, prizes - 1), news.Count > 0 ? string.Join("\n", news) : null);
            }

            default:
                return (0, null);
        }
    }

    private TileTab[] MainTiles()
    {
        var tiles = new TileTab[Tabs.Length];
        for (var i = 0; i < Tabs.Length; i++)
        {
            var (id, icon, key) = Tabs[i];
            var label = Loc.T(key);
            var (count, pending) = Pending(id);
            var tip = Loc.T("hint." + TabName(id)) + (pending != null ? "\n\n" + pending : string.Empty);
            tiles[i] = new TileTab(icon, label, TabColor(id), count, tip, pending != null && count == 0, count > 0 ? $"{label} ({count})" : null, i > 0 && TabColor(id) != TabColor(Tabs[i - 1].Id));
        }

        return tiles;
    }

    /// <summary>Pestaña abierta dentro del menú: número y nombre (nulo si el menú no tiene pestañas).</summary>
    private (int Index, string? Label) SubPage()
    {
        switch (tab)
        {
            case ShopTab:
                return shopKind switch
                {
                    ItemKind.Food => (0, Loc.T("shop.food")),
                    ItemKind.Toy => (1, Loc.T("shop.toys")),
                    ItemKind.Furniture => (2, Loc.T("shop.furniture")),
                    ItemKind.Background => (3, Loc.T("shop.backgrounds")),
                    _ => (4, Loc.T("shop.skins")),
                };
            case GardenTab:
                return (gardenSub, Loc.T(gardenSub switch { GrowSub => "garden.tab_grow", ShopSub => "garden.tab_shop", BasketSub => "garden.tab_food", DecorSub => "garden.tab_decor", _ => "garden.tab_upgrades" }));
            case GamesTab:
                return (gamesSub, Loc.T(gamesSub == SoloSub ? "games.tab_solo" : "games.tab_rivals"));
            case AdventureTab:
                return (advSub, advSub switch
                {
                    0 => Loc.T(Adv.Away ? "adv.sub_trip" : "adv.sub_go"),
                    1 => Loc.T("adv.sub_sheet"),
                    2 => Loc.T("adv.sub_skills"),
                    3 => Loc.T("adv.sub_bag"),
                    4 => Loc.T("adv.sub_bestiary"),
                    5 => Loc.T("tower.sub"),
                    _ => Loc.T("adv.sub_history"),
                });
            case WardrobeTab:
            {
                var parts = new[] { "wardrobe.titles", "part.Fur", "part.Pom", "part.Wings", "part.Hat", "part.Accessory", "part.Outfit", "part.Face" };
                var i = Math.Clamp(wardrobeView, 0, parts.Length - 1);
                return (i, Loc.T(parts[i]));
            }

            case CollectionTab:
                return (collectionSub, Loc.T(collectionSub switch { 0 => "collection.finds", 1 => "collection.album", _ => "tab.achievements" }));
            case DailyTab:
                return (dailySub, Loc.T(dailySub == 0 ? "daily.tab_tasks" : "daily.tab_shop"));
            case TownTab:
                return (townSub, Loc.T(townSub switch { 0 => "order.tab", 1 => "town.neighbors", LakePlaceSub => "lake.name", WoodsPlaceSub => "woods.name", FarmSub => "farm.name", HarborSub => "sea.name", _ => "town.place" }));
            default:
                return (0, null);
        }
    }

    /// <summary>Dónde estás («Huerto » Semillas») y para qué sirve; o el aviso de lo último que has hecho.</summary>
    private void PageHeader()
    {
        var (id, icon, key) = Tabs[Math.Max(0, Array.FindIndex(Tabs, x => x.Id == tab))];
        var (index, sub) = SubPage();
        var title = Loc.T(key) + (sub != null ? " » " + sub : string.Empty);
        var hint = sub != null ? Hint(TabName(id), index) : Loc.T("hint." + TabName(id));
        TrackHelp();
        // Los textos de varios párrafos, uno a uno: así lo primero que se lee es corto.
        var texts = HelpTexts().SelectMany(t => t.Split("\n\n", StringSplitOptions.RemoveEmptyEntries)).ToList();
        if (PageTitle(icon, TabColor(id), title, hint, message != null && DateTime.UtcNow < messageUntil ? message : null, texts.Count > 0 ? Loc.T("help.button") : null, helpOpen))
            ToggleHelp();
        if (!helpOpen || texts.Count == 0)
            return;
        switch (HelpBox(helpPage, texts, Loc.T("adv.back_ok"), helpShort && texts.Count > 1 ? Loc.T("help.more", texts.Count - 1) : null))
        {
            case HelpClick.Close:
                ToggleHelp();
                break;
            case HelpClick.More:
                helpShort = false;
                break;
        }
    }
}
