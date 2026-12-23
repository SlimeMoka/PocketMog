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
        ["cards_win_5"] = (100, 0),
        ["snow_win_5"] = (100, 0),
        ["fleet_win_5"] = (100, 0),
        ["rivals_all"] = (300, 10),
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

        // El pueblo.
        ["museum_all"] = (1000, 30),
        ["museum_sets_5"] = (150, 3),
        ["museum_sets_20"] = (400, 10),
        ["town_visit_all"] = (100, 2),
        ["town_work_1"] = (50, 0),
        ["town_work_all"] = (500, 15),
        ["town_talk_50"] = (80, 0),
        ["town_gift_30"] = (120, 3),
        ["case_15"] = (300, 8),
        ["town_fixed_10"] = (120, 3),
        ["town_errand_10"] = (80, 2),
        ["town_errand_60"] = (300, 8),
        ["town_parcel_30"] = (150, 3),
        ["town_quiz_30"] = (150, 3),
        ["town_contract_10"] = (150, 4),
        ["town_plate_15"] = (100, 2),
        ["town_concert_10"] = (120, 3),
        ["town_concert_best"] = (200, 5),
        ["town_bottle_10"] = (100, 3),
        ["town_star_10"] = (100, 3),
        ["forge_temper"] = (50, 0),
        ["forge_temper_25"] = (300, 8),
        ["forge_look"] = (50, 0),
        ["forge_looks_20"] = (150, 4),
        ["farm_open"] = (150, 3),
        ["farm_tiles_100"] = (100, 2),
        ["farm_tiles_1000"] = (400, 10),
        ["farm_crops_all"] = (250, 6),
        ["farm_starts"] = (100, 2),
        ["farm_skins_5"] = (200, 6),
        ["farm_pieces_25"] = (150, 4),
        ["farm_goods_100"] = (100, 3),
        ["farm_level_10"] = (500, 15),
        ["farm_earned"] = (300, 8),
        ["sand_castle"] = (100, 3),
        ["hill_fluff_30"] = (100, 3),
        ["sky_all"] = (200, 6),
        ["out_stars_12"] = (250, 6),
        ["club_5"] = (150, 4),
        ["club_all"] = (400, 10),
        ["sea_boat"] = (100, 3),
        ["sea_caught_100"] = (150, 4),
        ["sea_album_20"] = (150, 4),
        ["sea_album_all"] = (500, 15),
        ["sea_big_1"] = (60, 2),
        ["sea_big_10"] = (200, 6),
        ["sea_legends"] = (400, 12),
        ["sea_storm_15"] = (150, 5),
        ["sea_pirates_5"] = (150, 5),
        ["sea_request_20"] = (150, 5),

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
        if (SeaCatalog.DecorFrom(achievement) is { } decor)
            list.Add(Loc.T(decor.NameKey));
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
