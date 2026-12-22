using System.Collections.Generic;
using System.Linq;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.Achievements;

/// <summary>
/// Nueces de oro y sellos kupo que dan algunos logros. Los objetos (ropa, muebles, títulos...) van en el catálogo, con su «Achievement».
/// Cada logro se paga una sola vez, también a quien ya lo tenía.
/// </summary>
public static class AchievementRewards
{
    public static readonly IReadOnlyDictionary<string, (int Nuts, int Stamps)> Coins = new Dictionary<string, (int, int)>
    {
        // Cuidados.
        ["feed_10"] = (30, 0),
        ["play_10"] = (30, 0),
        ["clean_5"] = (30, 0),
        ["ascend_1"] = (200, 5),
        ["ascend_5"] = (600, 20),

        // Contenidos del juego y diarias.
        ["dungeon_10"] = (60, 0),
        ["trial_50"] = (300, 0),
        ["extreme_1"] = (120, 3),
        ["savage_10"] = (400, 10),
        ["deep_10"] = (150, 0),
        ["guildhest_5"] = (40, 0),
        ["levelup_1"] = (60, 0),
        ["dailyquest_50"] = (150, 5),
        ["doubles_30"] = (200, 0),
        ["daily_tasks_50"] = (0, 5),
        ["daily_tasks_100"] = (0, 10),
        ["daily_tasks_250"] = (0, 15),
        ["daily_tasks_500"] = (500, 25),
        ["daily_all_30"] = (0, 15),
        ["special_10"] = (200, 0),

        // Minijuegos.
        ["tennis_win_5"] = (100, 0),
        ["hangman_win_5"] = (100, 0),
        ["bot_win_10"] = (100, 0),

        // Huerto, cocina y pueblo.
        ["season_first"] = (40, 0),
        ["cook_10"] = (40, 0),
        ["recipes_all"] = (400, 10),
        ["orders_10"] = (0, 3),
        ["farm_level_15"] = (150, 0),
        ["garden_full"] = (200, 0),
        ["garden_compost_100"] = (200, 0),
        ["garden_decor_new"] = (500, 10),
        ["garden_butler"] = (0, 15),
        ["garden_butler_100"] = (300, 0),
        ["orchard_plant_1"] = (40, 0),
        ["orchard_fruits_200"] = (0, 8),
        ["orchard_all"] = (600, 15),
        ["lake_10"] = (50, 0),
        ["lake_species_all"] = (800, 25),
        ["woods_10"] = (50, 0),
        ["woods_species_all"] = (800, 25),

        // Aventura.
        ["adv_first"] = (50, 0),
        ["adv_trips_100"] = (400, 10),
        ["adv_wins_100"] = (150, 0),
        ["adv_level_10"] = (50, 0),
        ["adv_level_30"] = (300, 8),
        ["adv_level_50"] = (700, 20),
        ["adv_roles_10"] = (400, 10),
        ["adv_places_10"] = (150, 0),
        ["adv_places_all"] = (600, 15),
        ["adv_starfall"] = (500, 15),
        ["adv_treasures_50"] = (200, 0),
        ["adv_furniture_all"] = (300, 8),
        ["bestiary_10"] = (150, 3),
        ["tower_10"] = (150, 3),

        // Colección.
        ["furniture_all"] = (500, 15),
        ["backgrounds_all"] = (600, 15),
        ["maps_25"] = (120, 0),
        ["map_complete_1"] = (0, 5),
    };

    /// <summary>Todo lo que da un logro, con sus nombres: objetos, nueces y sellos.</summary>
    public static List<string> Names(string achievement, string petName)
    {
        var list = Catalog.RewardsOf(achievement).Select(r => r.Kind == ItemKind.Title ? Loc.T(r.NameKey, petName) : Loc.T(r.NameKey)).ToList();
        if (TackleCatalog.RodOf(achievement) is { } rod)
            list.Add(Loc.T(rod.NameKey));
        if (NetCatalog.Of(achievement) is { } net)
            list.Add(Loc.T(net.NameKey));
        if (!Coins.TryGetValue(achievement, out var c))
            return list;
        if (c.Nuts > 0)
            list.Add(Loc.T("achv.nuts", c.Nuts));
        if (c.Stamps > 0)
            list.Add(Loc.T("achv.stamps", c.Stamps));
        return list;
    }
}
