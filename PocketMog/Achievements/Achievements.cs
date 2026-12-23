using System;
using System.Collections.Generic;
using System.Linq;
using PocketMog.Pet;

namespace PocketMog.Achievements;

public enum Tier
{
    Bronze,
    Silver,
    Gold,
    Platinum,
}

/// <summary>Icono del logro (la interfaz lo convierte en un símbolo).</summary>
public enum Badge
{
    Egg,
    Food,
    Play,
    Clean,
    Heart,
    Moon,
    Shop,
    Star,
    Sword,
    Coin,
    Calendar,
    Medal,
    Crown,
    Game,
    Leaf,
    Skull,
    Medicine,
    Fish,
    Bug,
}

/// <summary>
/// Un logro. Nombre y descripción: "achv.{Id}" y "achv.{Id}.desc".
/// <see cref="Progress"/> da (actual, meta); se consigue al llegar a la meta.
/// </summary>
public sealed record AchievementDef(string Id, Tier Tier, Badge Badge, Func<SaveData, (long Current, long Goal)> Progress)
{
    public bool Hidden { get; init; }

    public string NameKey => "achv." + Id;

    public string DescKey => "achv." + Id + ".desc";
}

public static class AchievementList
{
    private static readonly Form[] AdultForms = { Form.Classic, Form.Chef, Form.Playful, Form.Scholar, Form.Adventurer, Form.Grumpy, Form.Royal, Form.Courier, Form.Bard, Form.Dreamer, Form.Mage, Form.Gardener, Form.Sweetheart };

    /// <summary>Especies de alta mar que ya ha sacado.</summary>
    private static int SeaSpecies(SaveData d) => d.Profile.Sea.Album.Count(a => a.Value is { Count: > 0 } && SeaCatalog.Is(a.Key));

    /// <summary>Las 9 semillas nuevas del huerto.</summary>
    private static readonly string[] ExoticCrops = { "garlean_garlic", "honey_strawberry", "frost_turnip", "sylkis_bud", "la_noscean_orange", "royal_grape", "cieldalaes_pineapple", "allagan_melon", "starlight_cherry" };

    /// <summary>Los 15 adornos nuevos del huerto.</summary>
    private static readonly string[] NewDecor = { "gdec_gnome", "gdec_sundial", "gdec_nophica", "gdec_pots_herbs", "gdec_pots_flowers", "gdec_bug_hotel", "gdec_ladybug_house", "gdec_greenhouse", "gdec_owl_post", "gdec_compost", "gdec_wormery", "gdec_compost_mog", "gdec_mushroom_lamps", "gdec_fence_bamboo", "gdec_path_wood" };

    public static readonly AchievementDef[] All =
    {
        // Crecer.
        Flag("hatch", Tier.Bronze, Badge.Egg, "hatched"),
        Flag("child", Tier.Bronze, Badge.Egg, "stage_Child"),
        Flag("teen", Tier.Silver, Badge.Star, "stage_Teen"),
        Flag("adult", Tier.Gold, Badge.Crown, "stage_Adult"),
        Count("generation_2", Tier.Silver, Badge.Egg, d => d.Profile.Generation, 2),

        // Evoluciones.
        FormA("form_classic", Tier.Silver, Badge.Star, Form.Classic),
        FormA("form_chef", Tier.Gold, Badge.Food, Form.Chef),
        FormA("form_playful", Tier.Gold, Badge.Play, Form.Playful),
        FormA("form_scholar", Tier.Gold, Badge.Moon, Form.Scholar),
        FormA("form_adventurer", Tier.Gold, Badge.Sword, Form.Adventurer),
        FormA("form_grumpy", Tier.Silver, Badge.Skull, Form.Grumpy) with { Hidden = true },
        FormA("form_royal", Tier.Platinum, Badge.Crown, Form.Royal) with { Hidden = true },
        FormA("form_courier", Tier.Gold, Badge.Calendar, Form.Courier),
        FormA("form_bard", Tier.Gold, Badge.Star, Form.Bard),
        FormA("form_dreamer", Tier.Gold, Badge.Moon, Form.Dreamer),
        FormA("form_mage", Tier.Gold, Badge.Medal, Form.Mage),
        FormA("form_gardener", Tier.Gold, Badge.Leaf, Form.Gardener),
        FormA("form_sweetheart", Tier.Gold, Badge.Heart, Form.Sweetheart),
        Count("ascend_1", Tier.Gold, Badge.Star, d => d.Profile.FormsAscended?.Count ?? 0, 1),
        Count("ascend_5", Tier.Platinum, Badge.Crown, d => d.Profile.FormsAscended?.Count ?? 0, 5),
        Count("forms_all", Tier.Platinum, Badge.Crown, d => AdultForms.Count(d.Profile.FormsRaised.Contains), AdultForms.Length),

        // Comida.
        Count("feed_10", Tier.Bronze, Badge.Food, d => d.Profile.TotalFeeds, 10),
        Count("feed_100", Tier.Silver, Badge.Food, d => d.Profile.TotalFeeds, 100),
        Count("feed_500", Tier.Gold, Badge.Food, d => d.Profile.TotalFeeds, 500),
        Count("foods_8", Tier.Silver, Badge.Food, d => d.Profile.FoodsEver.Count(f => f != "medicine"), 8),
        Count("foods_all", Tier.Gold, Badge.Food, d => d.Profile.FoodsEver.Count(f => f != "medicine"), Catalog.Foods.Count(f => !f.Medicine)),
        Flag("favorite", Tier.Silver, Badge.Heart, "favorite"),
        Flag("midnight_snack", Tier.Bronze, Badge.Moon, "midnight_snack") with { Hidden = true },
        Flag("tummy_ache", Tier.Bronze, Badge.Medicine, "tummy_ache") with { Hidden = true },

        // Cuidados.
        Count("play_10", Tier.Bronze, Badge.Play, d => d.Profile.TotalPlays, 10),
        Count("play_50", Tier.Silver, Badge.Play, d => d.Profile.TotalPlays, 50),
        Count("play_100", Tier.Gold, Badge.Play, d => d.Profile.TotalPlays, 100),
        Count("clean_5", Tier.Bronze, Badge.Clean, d => d.Profile.TotalCleans, 5),
        Count("clean_25", Tier.Silver, Badge.Clean, d => d.Profile.TotalCleans, 25),
        Count("pet_25", Tier.Bronze, Badge.Heart, d => d.Profile.TotalPets, 25),
        Count("pet_100", Tier.Silver, Badge.Heart, d => d.Profile.TotalPets, 100),
        Count("sleep_25", Tier.Silver, Badge.Moon, d => d.Profile.TotalSleeps, 25),
        Count("cure", Tier.Silver, Badge.Medicine, d => d.Profile.TotalCures, 1),
        Count("affection_max", Tier.Gold, Badge.Heart, d => (long)d.Pet.Affection, 100),
        Flag("perfect", Tier.Gold, Badge.Star, "perfect"),
        Flag("cranky", Tier.Bronze, Badge.Moon, "cranky") with { Hidden = true },
        Flag("poop_3", Tier.Bronze, Badge.Clean, "poop_3") with { Hidden = true },
        Flag("night_owl", Tier.Silver, Badge.Moon, "night_owl") with { Hidden = true },

        // Aventuras en el juego.
        Count("duty_1", Tier.Bronze, Badge.Sword, d => d.Profile.TotalDuties, 1),
        Count("duty_10", Tier.Silver, Badge.Sword, d => d.Profile.TotalDuties, 10),
        Count("duty_25", Tier.Gold, Badge.Sword, d => d.Profile.TotalDuties, 25),
        Count("duty_100", Tier.Gold, Badge.Sword, d => d.Profile.TotalDuties, 100),
        Count("duty_500", Tier.Gold, Badge.Crown, d => d.Profile.TotalDuties, 500),
        Count("dungeon_1", Tier.Bronze, Badge.Sword, d => Duty(d, "Dungeon"), 1),
        Count("dungeon_10", Tier.Bronze, Badge.Sword, d => Duty(d, "Dungeon"), 10),
        Count("dungeon_50", Tier.Silver, Badge.Sword, d => Duty(d, "Dungeon"), 50),
        Count("dungeon_100", Tier.Gold, Badge.Sword, d => Duty(d, "Dungeon"), 100),
        Count("trial_1", Tier.Bronze, Badge.Sword, d => Duty(d, "Trial") + Duty(d, "TrialExtreme"), 1),
        Count("trial_10", Tier.Silver, Badge.Sword, d => Duty(d, "Trial") + Duty(d, "TrialExtreme"), 10),
        Count("trial_50", Tier.Gold, Badge.Sword, d => Duty(d, "Trial") + Duty(d, "TrialExtreme"), 50),
        Count("extreme_1", Tier.Silver, Badge.Crown, d => Duty(d, "TrialExtreme"), 1),
        Count("extreme_10", Tier.Gold, Badge.Crown, d => Duty(d, "TrialExtreme"), 10),
        Count("raid_1", Tier.Bronze, Badge.Sword, d => Duty(d, "Raid") + Duty(d, "Savage") + Duty(d, "Ultimate"), 1),
        Count("raid_10", Tier.Silver, Badge.Sword, d => Duty(d, "Raid") + Duty(d, "Savage") + Duty(d, "Ultimate"), 10),
        Count("raid_50", Tier.Gold, Badge.Sword, d => Duty(d, "Raid") + Duty(d, "Savage") + Duty(d, "Ultimate"), 50),
        Count("savage_1", Tier.Gold, Badge.Crown, d => Duty(d, "Savage"), 1),
        Count("savage_10", Tier.Gold, Badge.Crown, d => Duty(d, "Savage"), 10),
        Count("deep_10", Tier.Silver, Badge.Sword, d => Duty(d, "DeepDungeon"), 10),
        Count("guildhest_5", Tier.Bronze, Badge.Sword, d => Duty(d, "Guildhest"), 5) with { Hidden = true },
        Count("roulette_1", Tier.Bronze, Badge.Calendar, d => d.Profile.TotalRoulettes, 1),
        Count("roulette_10", Tier.Silver, Badge.Calendar, d => d.Profile.TotalRoulettes, 10),
        Count("roulette_50", Tier.Gold, Badge.Calendar, d => d.Profile.TotalRoulettes, 50),
        Count("roulette_200", Tier.Gold, Badge.Crown, d => d.Profile.TotalRoulettes, 200),
        Flag("roulette_5day", Tier.Gold, Badge.Star, "roulette_5day") with { Hidden = true },
        Count("ultimate_1", Tier.Gold, Badge.Crown, d => Duty(d, "Ultimate"), 1) with { Hidden = true },
        Count("dailyquest_50", Tier.Silver, Badge.Calendar, d => d.Profile.TotalDailyQuests, 50),
        Count("daily_tasks_20", Tier.Bronze, Badge.Calendar, d => d.Profile.TotalDailyTasks, 20),
        Count("daily_all_7", Tier.Gold, Badge.Calendar, d => d.Profile.TotalDailyAll, 7),
        Count("daily_tasks_1", Tier.Bronze, Badge.Calendar, d => d.Profile.TotalDailyTasks, 1),
        Count("daily_tasks_50", Tier.Silver, Badge.Calendar, d => d.Profile.TotalDailyTasks, 50),
        Count("daily_tasks_100", Tier.Gold, Badge.Calendar, d => d.Profile.TotalDailyTasks, 100),
        Count("daily_tasks_250", Tier.Gold, Badge.Crown, d => d.Profile.TotalDailyTasks, 250),
        Count("daily_all_1", Tier.Bronze, Badge.Calendar, d => d.Profile.TotalDailyAll, 1),
        Count("daily_all_30", Tier.Gold, Badge.Crown, d => d.Profile.TotalDailyAll, 30),
        Count("daily_streak_3", Tier.Bronze, Badge.Calendar, d => d.Profile.DailyBestStreak, 3),
        Count("daily_streak_7", Tier.Silver, Badge.Calendar, d => d.Profile.DailyBestStreak, 7),
        Count("daily_streak_30", Tier.Gold, Badge.Crown, d => d.Profile.DailyBestStreak, 30) with { Hidden = true },
        Count("stamps_25", Tier.Bronze, Badge.Coin, d => d.Profile.StampsEarned, 25),
        Count("stamps_100", Tier.Silver, Badge.Coin, d => d.Profile.StampsEarned, 100),
        Count("stamps_500", Tier.Gold, Badge.Coin, d => d.Profile.StampsEarned, 500),
        Flag("special_1", Tier.Bronze, Badge.Shop, "special_bought"),
        Count("special_10", Tier.Silver, Badge.Shop, d => SpecialOwned(d), 10),
        Count("special_all", Tier.Gold, Badge.Shop, d => SpecialOwned(d), Catalog.ById.Values.Count(i => i.Special && i.Kind is not (ItemKind.Food or ItemKind.PaissaSkin))),
        Count("stamps_spent_100", Tier.Silver, Badge.Coin, d => d.Profile.StampsSpent, 100),
        Count("boost_10", Tier.Bronze, Badge.Food, d => d.Profile.BoostDrinks, 10),
        Flag("boost_rescue", Tier.Silver, Badge.Food, "boost_rescue") with { Hidden = true },
        Flag("duo_link", Tier.Bronze, Badge.Heart, "duo_link"),
        Count("duo_game_1", Tier.Bronze, Badge.Game, d => d.Profile.DuoGames, 1),
        Count("duo_win_10", Tier.Gold, Badge.Crown, d => d.Profile.DuoWins, 10),
        Count("tennis_win_5", Tier.Silver, Badge.Play, d => d.Profile.TennisWins, 5),
        Count("hangman_win_5", Tier.Silver, Badge.Star, d => d.Profile.HangmanWins, 5),
        Count("bot_win_10", Tier.Silver, Badge.Medal, d => d.Profile.BotWins, 10),
        Count("cards_win_5", Tier.Silver, Badge.Play, d => d.Profile.CardWins, 5),
        Count("snow_win_5", Tier.Silver, Badge.Play, d => d.Profile.SnowWins, 5),
        Count("fleet_win_5", Tier.Silver, Badge.Play, d => d.Profile.FleetWins, 5),
        Count("rivals_all", Tier.Gold, Badge.Crown, d => new[] { "tennis", "hangman", "cards", "snow", "fleet" }.Count(g => d.Profile.GameBest.GetValueOrDefault(g + "_hard") > 0), 5),
        Flag("cards_combo", Tier.Bronze, Badge.Star, "cards_combo") with { Hidden = true },
        Flag("cards_sweep", Tier.Silver, Badge.Star, "cards_sweep") with { Hidden = true },
        Flag("snow_face", Tier.Bronze, Badge.Star, "snow_face") with { Hidden = true },
        Flag("snow_clean", Tier.Silver, Badge.Star, "snow_clean") with { Hidden = true },
        Flag("fleet_salvo", Tier.Bronze, Badge.Star, "fleet_salvo") with { Hidden = true },
        Flag("fleet_intact", Tier.Silver, Badge.Star, "fleet_intact") with { Hidden = true },
        Flag("hangman_solve", Tier.Bronze, Badge.Star, "hangman_solve") with { Hidden = true },
        Flag("tennis_ace", Tier.Silver, Badge.Play, "tennis_ace") with { Hidden = true },
        Count("dailyquest_10", Tier.Bronze, Badge.Calendar, d => d.Profile.TotalDailyQuests, 10),
        Count("dailyquest_100", Tier.Gold, Badge.Calendar, d => d.Profile.TotalDailyQuests, 100),
        Count("doubles_1", Tier.Bronze, Badge.Sword, d => d.Profile.DutyDoubles, 1),
        Count("doubles_30", Tier.Silver, Badge.Sword, d => d.Profile.DutyDoubles, 30),
        Flag("triple_double", Tier.Gold, Badge.Sword, "triple_double") with { Hidden = true },
        Flag("daily_early", Tier.Silver, Badge.Moon, "daily_early") with { Hidden = true },
        Count("levelup_1", Tier.Bronze, Badge.Star, d => d.Profile.TotalLevelUps, 1),
        Count("levelup_5", Tier.Silver, Badge.Star, d => d.Profile.TotalLevelUps, 5),
        Count("deaths_10", Tier.Bronze, Badge.Skull, d => d.Profile.TotalDeaths, 10) with { Hidden = true },

        // Minijuegos.
        Count("minigame_1", Tier.Bronze, Badge.Game, d => d.Profile.MinigamesPlayed, 1),
        Count("catch_20", Tier.Silver, Badge.Game, d => d.Profile.CatchBest, 20),
        Count("catch_50", Tier.Gold, Badge.Game, d => d.Profile.CatchBest, 50),
        Count("cups_10", Tier.Silver, Badge.Game, d => d.Profile.CupsWins, 10),
        Count("minigame_master", Tier.Gold, Badge.Game, d => (d.Profile.CatchBest >= 35 ? 1 : 0) + (d.Profile.CupsBestStreak >= 5 ? 1 : 0), 2),
        Count("simon_8", Tier.Silver, Badge.Game, d => Best(d, "simon"), 8),
        Count("flight_15", Tier.Silver, Badge.Game, d => Best(d, "flight"), 15),
        Count("catch_hard_30", Tier.Gold, Badge.Game, d => d.Profile.GameBest.GetValueOrDefault("catch_hard"), 30),
        Count("cups_hard", Tier.Gold, Badge.Game, d => d.Profile.GameBest.GetValueOrDefault("cups_hard"), 5),
        Count("games_hard_10", Tier.Platinum, Badge.Medal, d => d.Profile.HardGamesPlayed, 10),
        Count("fish_20", Tier.Silver, Badge.Game, d => d.Profile.Lake?.Caught ?? 0, 20),
        Count("cake_20", Tier.Silver, Badge.Game, d => Best(d, "cake"), 20),
        Count("memory_hard", Tier.Gold, Badge.Game, d => d.Profile.GameBest.GetValueOrDefault("memory_hard") >= 100 ? 1 : 0, 1),
        Count("whack_40", Tier.Gold, Badge.Game, d => Best(d, "whack"), 40),
        Count("simon_win", Tier.Gold, Badge.Game, d => d.Profile.GameBest.GetValueOrDefault("simon_normal") >= 12 || d.Profile.GameBest.GetValueOrDefault("simon_hard") >= 15 ? 1 : 0, 1),
        Count("games_all", Tier.Platinum, Badge.Medal, d => new[] { "catch", "cups", "simon", "flight", "cake", "memory", "whack" }.Count(g => Best(d, g) > 0), 7),

        // Huerto.
        Count("garden_plant_1", Tier.Bronze, Badge.Leaf, d => d.Profile.Garden.Planted, 1),
        Count("garden_plant_50", Tier.Silver, Badge.Leaf, d => d.Profile.Garden.Planted, 50),
        Count("garden_harvest_10", Tier.Bronze, Badge.Leaf, d => d.Profile.Garden.Harvested, 10),
        Count("garden_harvest_100", Tier.Silver, Badge.Leaf, d => d.Profile.Garden.Harvested, 100),
        Count("garden_harvest_500", Tier.Gold, Badge.Leaf, d => d.Profile.Garden.Harvested, 500),
        Count("cook_10", Tier.Bronze, Badge.Food, d => d.Profile.Garden.Cooked, 10),
        Count("cook_100", Tier.Silver, Badge.Food, d => d.Profile.Garden.Cooked, 100),
        Count("recipes_all", Tier.Gold, Badge.Food, d => d.Profile.Garden.RecipesCooked?.Count ?? 0, CookingCatalog.Recipes.Length),
        Count("orders_10", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.OrdersDone, 10),
        Count("orders_50", Tier.Silver, Badge.Heart, d => d.Profile.Garden.OrdersDone, 50),
        Count("friend_pukla", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("pukla") ?? 0, OrderCatalog.BestFriend),
        Count("friend_mogtaro", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("mogtaro") ?? 0, OrderCatalog.BestFriend),
        Count("friend_kupalo", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("kupalo") ?? 0, OrderCatalog.BestFriend),
        Count("friend_momimo", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("momimo") ?? 0, OrderCatalog.BestFriend),
        Count("friend_pomkin", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("pomkin") ?? 0, OrderCatalog.BestFriend),
        Count("friend_moppo", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("moppo") ?? 0, OrderCatalog.BestFriend),
        Count("friend_mogferro", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("mogferro") ?? 0, OrderCatalog.BestFriend),
        Count("friend_relikupo", Tier.Bronze, Badge.Heart, d => d.Profile.Garden.Friendship?.GetValueOrDefault("relikupo") ?? 0, OrderCatalog.BestFriend),
        Count("garden_crops_all", Tier.Platinum, Badge.Crown, d => d.Profile.Garden.CropsHarvested.Count(id => GardenCatalog.Get(id) is { Rare: false, Season: null }), GardenCatalog.Crops.Count(c => !c.Rare && c.Season == null)),
        Count("season_first", Tier.Bronze, Badge.Leaf, d => d.Profile.Garden.SeasonsHarvested?.Count ?? 0, 1),
        Count("season_all", Tier.Gold, Badge.Leaf, d => d.Profile.Garden.SeasonsHarvested?.Count ?? 0, 4),
        Count("garden_gold_10", Tier.Gold, Badge.Star, d => d.Profile.Garden.GoldHarvests, 10),
        Count("garden_level_5", Tier.Silver, Badge.Medal, d => GardenCatalog.LevelFor(d.Profile.Garden.Xp), 5),
        Count("garden_level_10", Tier.Platinum, Badge.Medal, d => GardenCatalog.LevelFor(d.Profile.Garden.Xp), 10),
        Count("farm_level_5", Tier.Bronze, Badge.Leaf, d => GardenSkills.LevelFor(d.Profile.Garden.FarmXp), 5),
        Count("farm_level_15", Tier.Silver, Badge.Leaf, d => GardenSkills.LevelFor(d.Profile.Garden.FarmXp), 15),
        Count("farm_level_25", Tier.Platinum, Badge.Leaf, d => GardenSkills.LevelFor(d.Profile.Garden.FarmXp), GardenSkills.MaxLevel),

        // Lago Moguri.
        Count("lake_10", Tier.Bronze, Badge.Fish, d => d.Profile.Lake?.Caught ?? 0, 10),
        Count("lake_100", Tier.Silver, Badge.Fish, d => d.Profile.Lake?.Caught ?? 0, 100),
        Count("lake_species_36", Tier.Silver, Badge.Fish, d => d.Profile.Lake?.Album?.Count ?? 0, 36),
        Count("lake_species_all", Tier.Platinum, Badge.Crown, d => d.Profile.Lake?.Album?.Count ?? 0, LakeCatalog.Fish.Length),
        Count("lake_zones", Tier.Silver, Badge.Fish, d => d.Profile.Lake?.Zones?.Count ?? 0, LakeCatalog.Zones.Length),
        Count("lake_platinum", Tier.Gold, Badge.Star, d => d.Profile.Lake?.Platinum ?? 0, 1),
        Count("woods_10", Tier.Bronze, Badge.Bug, d => d.Profile.Woods?.Caught ?? 0, 10),
        Count("woods_100", Tier.Silver, Badge.Bug, d => d.Profile.Woods?.Caught ?? 0, 100),
        Count("woods_species_40", Tier.Silver, Badge.Bug, d => d.Profile.Woods?.Album?.Count ?? 0, 40),
        Count("woods_species_all", Tier.Platinum, Badge.Crown, d => d.Profile.Woods?.Album?.Count ?? 0, WoodsCatalog.Bugs.Length),
        Count("woods_zones", Tier.Silver, Badge.Bug, d => d.Profile.Woods?.Zones?.Count ?? 0, WoodsCatalog.Zones.Length),
        Count("woods_platinum", Tier.Gold, Badge.Star, d => d.Profile.Woods?.Platinum ?? 0, 1),

        // Aventura.
        Count("adv_first", Tier.Bronze, Badge.Sword, d => d.Profile.Adventure.Count, 1),
        Count("adv_trips_25", Tier.Silver, Badge.Sword, d => d.Profile.Adventure.Count, 25),
        Count("adv_trips_100", Tier.Gold, Badge.Sword, d => d.Profile.Adventure.Count, 100),
        Count("adv_wins_100", Tier.Silver, Badge.Sword, d => d.Profile.Adventure.WinsTotal, 100),
        Count("adv_wins_1000", Tier.Gold, Badge.Sword, d => d.Profile.Adventure.WinsTotal, 1000),
        Count("bestiary_10", Tier.Silver, Badge.Sword, d => BestiaryCatalog.Creatures.Count(c => (d.Profile.Adventure.Bestiary?.GetValueOrDefault(c) ?? 0) >= BestiaryCatalog.Tiers[0]), 10),
        Count("bestiary_gold", Tier.Gold, Badge.Crown, d => BestiaryCatalog.Creatures.Count(c => (d.Profile.Adventure.Bestiary?.GetValueOrDefault(c) ?? 0) >= BestiaryCatalog.Tiers[^1]), 15),
        Count("tower_10", Tier.Silver, Badge.Sword, d => d.Profile.Adventure.TowerBest, 10),
        Count("tower_30", Tier.Gold, Badge.Crown, d => d.Profile.Adventure.TowerBest, 30),
        Count("tower_50", Tier.Gold, Badge.Sword, d => d.Profile.Adventure.TowerBest, 50),
        Count("tower_100", Tier.Platinum, Badge.Crown, d => d.Profile.Adventure.TowerBest, 100),
        Count("adv_level_10", Tier.Bronze, Badge.Medal, d => AdvTopLevel(d), 10),
        Count("adv_level_30", Tier.Gold, Badge.Medal, d => AdvTopLevel(d), 30),
        Count("adv_level_50", Tier.Platinum, Badge.Medal, d => AdvTopLevel(d), AdventureCatalog.MaxLevel),
        Count("adv_roles_10", Tier.Gold, Badge.Crown, d => Enum.GetValues<Role>().Count(r => AdventureCatalog.LevelFor(d.Profile.Adventure.Xp.GetValueOrDefault(r)) >= 10), Enum.GetValues<Role>().Length),
        Count("adv_spec", Tier.Bronze, Badge.Star, d => d.Profile.Adventure.Specs.Count, 1),
        Count("adv_places_10", Tier.Silver, Badge.Star, d => d.Profile.Adventure.PlacesDone.Count, 10),
        Count("adv_places_all", Tier.Platinum, Badge.Star, d => d.Profile.Adventure.PlacesDone.Count(p => AdventureCatalog.Place(p) != null), AdventureCatalog.Places.Length),
        Count("adv_starfall", Tier.Platinum, Badge.Star, d => d.Profile.Adventure.PlacesDone.Contains("starfall") ? 1 : 0, 1),
        Count("adv_treasures_50", Tier.Silver, Badge.Coin, d => d.Profile.Adventure.TreasuresFound, 50),
        Count("adv_treasures_all", Tier.Platinum, Badge.Coin, d => d.Profile.Adventure.TreasuresSeen.Count(t => AdventureCatalog.Treasure(t) != null), AdventureCatalog.Treasures.Length),
        Count("adv_furniture_all", Tier.Gold, Badge.Shop, d => Catalog.Furniture.Count(f => f.AdvPlace != null && d.Profile.Owned.Contains(f.Id)), Catalog.Furniture.Count(f => f.AdvPlace != null)),
        Flag("skill_capstone", Tier.Gold, Badge.Star, "skill_capstone"),
        Count("skill_reset", Tier.Bronze, Badge.Coin, d => d.Profile.Garden.SkillResets, 1) with { Hidden = true },
        Count("garden_nuts_1000", Tier.Gold, Badge.Coin, d => d.Profile.Garden.Earned, 1000),
        Count("garden_water_100", Tier.Silver, Badge.Clean, d => d.Profile.Garden.Watered, 100),
        Count("garden_rain", Tier.Bronze, Badge.Moon, d => d.Profile.Garden.RainWaterings, 1),
        Count("garden_cure_10", Tier.Silver, Badge.Medicine, d => d.Profile.Garden.Cured, 10),
        Count("garden_full", Tier.Gold, Badge.Leaf, d => d.Profile.Garden.AllPlotsGrowing ? 1 : 0, 1),
        Count("garden_decor_5", Tier.Silver, Badge.Shop, d => d.Profile.Garden.Decor.Count, 5),
        Count("garden_dead_1", Tier.Bronze, Badge.Skull, d => d.Profile.Garden.Died, 1) with { Hidden = true },
        Count("garden_mandrake", Tier.Gold, Badge.Star, d => d.Profile.Garden.CropsHarvested.Contains("mandrake") ? 1 : 0, 1) with { Hidden = true },
        Count("garden_level_12", Tier.Platinum, Badge.Medal, d => GardenCatalog.LevelFor(d.Profile.Garden.Xp), 12),
        Count("garden_squash_100", Tier.Silver, Badge.Play, d => d.Profile.Garden.Squashed, 100),
        Count("garden_pests_clean", Tier.Bronze, Badge.Leaf, d => d.Profile.Garden.PestsCleared, 1),
        Count("garden_compost_25", Tier.Silver, Badge.Leaf, d => d.Profile.Garden.CompostCollected, 25),
        Count("garden_tree_10", Tier.Silver, Badge.Play, d => d.Profile.Garden.TreeGames, 10),

        // Árboles frutales.
        Count("orchard_plant_1", Tier.Bronze, Badge.Leaf, d => d.Profile.Garden.TreesPlanted.Count, 1),
        Count("orchard_harvest_10", Tier.Silver, Badge.Leaf, d => d.Profile.Garden.OrchardHarvests, 10),
        Count("orchard_harvest_50", Tier.Gold, Badge.Leaf, d => d.Profile.Garden.OrchardHarvests, 50),
        Count("orchard_fruits_200", Tier.Gold, Badge.Star, d => d.Profile.Garden.OrchardFruits, 200),
        Count("orchard_seeds_20", Tier.Silver, Badge.Leaf, d => d.Profile.Garden.OrchardSeeds, 20),
        Count("orchard_kinds_5", Tier.Gold, Badge.Crown, d => d.Profile.Garden.TreesPlanted.Count, 5),
        Count("orchard_all", Tier.Platinum, Badge.Crown, d => Catalog.GardenTrees.Count(x => d.Profile.Owned.Contains(x.Id)), Catalog.GardenTrees.Length),

        // Minijuegos del huerto.
        Count("garden_squash_500", Tier.Gold, Badge.Play, d => d.Profile.Garden.Squashed, 500),
        Count("garden_pest_games_25", Tier.Silver, Badge.Play, d => d.Profile.Garden.PestGames, 25),
        Count("garden_tree_golden_25", Tier.Silver, Badge.Star, d => d.Profile.Garden.TreeGolden, 25),
        Count("garden_tree_caught_300", Tier.Gold, Badge.Play, d => d.Profile.Garden.TreeCaught, 300),

        // Abono, semillas, adornos y bonos nuevos.
        Count("garden_compost_100", Tier.Gold, Badge.Leaf, d => d.Profile.Garden.CompostCollected, 100),
        Count("garden_compost_bins", Tier.Silver, Badge.Shop, d => new[] { "gdec_compost", "gdec_wormery", "gdec_compost_mog" }.Count(d.Profile.Owned.Contains), 3),
        Count("garden_exotic", Tier.Gold, Badge.Leaf, d => ExoticCrops.Count(d.Profile.Garden.CropsHarvested.Contains), 9),
        Count("garden_decor_new", Tier.Platinum, Badge.Crown, d => NewDecor.Count(d.Profile.Owned.Contains), 15),
        Count("garden_decor_full", Tier.Gold, Badge.Shop, d => d.Profile.Garden.Decor.Count, 9),
        Count("garden_moved", Tier.Bronze, Badge.Shop, d => d.Profile.Garden.Moved.Count, 1),
        Count("garden_boost_3", Tier.Bronze, Badge.Star, d => d.Profile.Garden.Boosted?.Count(d.Profile.Garden.Decor.ContainsValue) ?? 0, 3),
        Count("garden_guardian", Tier.Gold, Badge.Crown, d => d.Profile.Garden.Skills.Contains("p_guardian") ? 1 : 0, 1),

        // El pueblo: historias, cariño, museo, negocios y fragua.
        Count("story_pukla", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("pukla")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("story_mogtaro", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("mogtaro")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("story_kupalo", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("kupalo")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("story_momimo", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("momimo")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("story_pomkin", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("pomkin")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("story_moppo", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("moppo")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("story_mogferro", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("mogferro")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("story_relikupo", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("relikupo")?.Chapter > TownCatalog.Chapters ? 1 : 0, 1),
        Count("duo_oven", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("duo_oven")?.Chapter > 1 ? 1 : 0, 1),
        Count("duo_race", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("duo_race")?.Chapter > 1 ? 1 : 0, 1),
        Count("duo_drawer", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("duo_drawer")?.Chapter > 1 ? 1 : 0, 1),
        Count("duo_anthem", Tier.Gold, Badge.Heart, d => d.Profile.Town.Stories.GetValueOrDefault("duo_anthem")?.Chapter > 1 ? 1 : 0, 1),
        Count("case_1", Tier.Bronze, Badge.Star, d => d.Profile.Town.Cases, 1),
        Count("case_6", Tier.Silver, Badge.Star, d => d.Profile.Town.Cases, 6),
        Count("case_15", Tier.Gold, Badge.Star, d => d.Profile.Town.Cases, 15),
        Count("town_fixed_10", Tier.Silver, Badge.Medal, d => d.Profile.Town.Fixed, 10),
        Count("heart_pukla", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("pukla")), TownCatalog.MaxHearts),
        Count("heart_mogtaro", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("mogtaro")), TownCatalog.MaxHearts),
        Count("heart_kupalo", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("kupalo")), TownCatalog.MaxHearts),
        Count("heart_momimo", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("momimo")), TownCatalog.MaxHearts),
        Count("heart_pomkin", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("pomkin")), TownCatalog.MaxHearts),
        Count("heart_moppo", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("moppo")), TownCatalog.MaxHearts),
        Count("heart_mogferro", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("mogferro")), TownCatalog.MaxHearts),
        Count("heart_relikupo", Tier.Gold, Badge.Heart, d => TownCatalog.HeartsOf(d.Profile.Town.Bond.GetValueOrDefault("relikupo")), TownCatalog.MaxHearts),
        Count("museum_10", Tier.Bronze, Badge.Star, d => d.Profile.Town.Donated.Count, 10),
        Count("museum_30", Tier.Bronze, Badge.Star, d => d.Profile.Town.Donated.Count, 30),
        Count("museum_60", Tier.Silver, Badge.Star, d => d.Profile.Town.Donated.Count, 60),
        Count("museum_100", Tier.Silver, Badge.Star, d => d.Profile.Town.Donated.Count, 100),
        Count("museum_160", Tier.Gold, Badge.Star, d => d.Profile.Town.Donated.Count, 160),
        Count("museum_230", Tier.Gold, Badge.Star, d => d.Profile.Town.Donated.Count, 230),
        Count("museum_300", Tier.Platinum, Badge.Crown, d => d.Profile.Town.Donated.Count, 300),
        Count("museum_all", Tier.Platinum, Badge.Crown, d => d.Profile.Town.Donated.Count, MuseumCatalog.Total),
        Count("museum_sets_5", Tier.Silver, Badge.Medal, d => d.Profile.Town.Sets.Count, 5),
        Count("museum_sets_20", Tier.Gold, Badge.Medal, d => d.Profile.Town.Sets.Count, 20),
        Count("town_visit_all", Tier.Bronze, Badge.Calendar, d => TownMap.Buildings.Count(b => b.Kind is TownKind.Shop or TownKind.House && d.Profile.Town.Visited.Contains(b.Id)), TownMap.Buildings.Count(b => b.Kind is TownKind.Shop or TownKind.House)),
        Count("town_work_1", Tier.Bronze, Badge.Medal, d => d.Profile.Town.Works.Count, 1),
        Count("town_work_all", Tier.Platinum, Badge.Crown, d => d.Profile.Town.Works.Count, TownCatalog.Works.Length),
        Count("town_talk_50", Tier.Bronze, Badge.Heart, d => d.Profile.Town.Talks, 50),
        Count("town_gift_30", Tier.Silver, Badge.Heart, d => d.Profile.Town.Gifts, 30),
        Count("town_errand_10", Tier.Bronze, Badge.Calendar, d => d.Profile.Town.ErrandsDone, 10),
        Count("town_errand_60", Tier.Gold, Badge.Calendar, d => d.Profile.Town.ErrandsDone, 60),
        Count("town_parcel_30", Tier.Silver, Badge.Calendar, d => d.Profile.Town.ParcelsDone, 30),
        Count("town_quiz_30", Tier.Silver, Badge.Star, d => d.Profile.Town.QuizRight, 30),
        Count("town_contract_10", Tier.Silver, Badge.Sword, d => d.Profile.Town.Contracts, 10),
        Count("town_plate_15", Tier.Silver, Badge.Food, d => d.Profile.Town.Plates, 15),
        Count("town_concert_10", Tier.Silver, Badge.Play, d => d.Profile.Town.Concerts, 10),
        Count("town_concert_best", Tier.Gold, Badge.Play, d => d.Profile.Town.ConcertBest, 95),
        Count("town_bottle_10", Tier.Silver, Badge.Fish, d => d.Profile.Town.Bottles, 10),
        Count("town_star_10", Tier.Silver, Badge.Moon, d => d.Profile.Town.Stars, 10),
        Count("forge_temper", Tier.Bronze, Badge.Sword, d => d.Profile.Town.Tempered, 1),
        Count("forge_temper_25", Tier.Gold, Badge.Sword, d => d.Profile.Town.Tempered, 25),
        Count("forge_look", Tier.Bronze, Badge.Sword, d => d.Profile.Town.Fused, 1),
        Count("forge_looks_20", Tier.Silver, Badge.Sword, d => d.Profile.Town.Looks.Count, 20),

        // La granja.
        Count("farm_open", Tier.Silver, Badge.Medal, d => d.Profile.Farm.Open ? 1 : 0, 1),
        Count("farm_tiles_100", Tier.Bronze, Badge.Food, d => d.Profile.Farm.TilesHarvested, 100),
        Count("farm_tiles_1000", Tier.Gold, Badge.Food, d => d.Profile.Farm.TilesHarvested, 1000),
        Count("farm_crops_all", Tier.Gold, Badge.Food, d => FarmCatalog.Crops.Count(c => d.Profile.Farm.Harvested.ContainsKey(c.Id)), FarmCatalog.Crops.Length),
        Count("farm_starts", Tier.Bronze, Badge.Medal, d => new[] { "engine", "wheels" }.Count(p => d.Profile.Farm.Tractor.GetValueOrDefault(p) > 0), 2),
        Count("farm_tractor_max", Tier.Platinum, Badge.Crown, d => d.Profile.Farm.Tractor.Values.Sum(), FarmCatalog.Parts.Length * FarmCatalog.MaxPart),
        Count("farm_skins_5", Tier.Gold, Badge.Star, d => d.Profile.Farm.Skins.Count, 5),
        Count("farm_pieces_25", Tier.Silver, Badge.Sword, d => d.Profile.Farm.PiecesForged + d.Profile.Farm.PiecesFound, 25),
        Count("farm_beasts_all", Tier.Gold, Badge.Heart, d => d.Profile.Farm.Animals.Select(a => a.Kind).Distinct().Count(), FarmCatalog.Beasts.Length),
        Count("farm_love", Tier.Silver, Badge.Heart, d => (int)d.Profile.Farm.Animals.Select(a => a.Love).DefaultIfEmpty(0).Max(), 100),
        Count("farm_goods_100", Tier.Silver, Badge.Heart, d => d.Profile.Farm.Collected.Values.Sum(), 100),
        Count("farm_crows_30", Tier.Silver, Badge.Star, d => d.Profile.Farm.CrowsTotal, 30),
        Count("farm_level_10", Tier.Platinum, Badge.Crown, d => FarmCatalog.LevelFor(d.Profile.Farm.Xp), FarmCatalog.MaxLevel),
        Count("farm_earned", Tier.Gold, Badge.Medal, d => d.Profile.Farm.Earned, 15000),
        Count("farm_tasks_30", Tier.Silver, Badge.Medal, d => d.Profile.Farm.TasksDone, 30),
        Count("farm_cares_25", Tier.Silver, Badge.Heart, d => d.Profile.Farm.Cares, 25),
        Count("farm_forage_100", Tier.Silver, Badge.Leaf, d => d.Profile.Farm.ForageTotal, 100),
        Count("farm_apples_100", Tier.Silver, Badge.Food, d => d.Profile.Farm.ApplesTotal, 100),
        Count("farm_skip_7", Tier.Gold, Badge.Star, d => d.Profile.Farm.SkipBest, 7),
        Count("farm_fetch_50", Tier.Silver, Badge.Heart, d => d.Profile.Farm.Fetches, 50),
        Count("farm_hay_50", Tier.Bronze, Badge.Star, d => d.Profile.Farm.HayJumps, 50),
        Count("farm_games_30", Tier.Gold, Badge.Medal, d => d.Profile.Farm.GamesPlayed, 30),

        // La playa, la colina y el club del Gran Árbol.
        Count("sand_dig_25", Tier.Bronze, Badge.Star, d => d.Profile.Town.DugTotal, 25),
        Count("sand_castle", Tier.Silver, Badge.Crown, d => d.Profile.Town.Castle, TownSim.CastleTop),
        Count("hill_fluff_30", Tier.Silver, Badge.Leaf, d => d.Profile.Town.FluffTotal, 30),
        Count("hill_echo_10", Tier.Bronze, Badge.Star, d => d.Profile.Town.Echoes, 10),
        Count("sky_all", Tier.Gold, Badge.Star, d => d.Profile.Town.Sky.Count, SkyCatalog.All.Length),
        Count("out_stars_12", Tier.Gold, Badge.Medal, d => d.Profile.Town.OutStars.Values.Sum(), 12),
        Count("club_5", Tier.Silver, Badge.Leaf, d => d.Profile.Town.Club.Count, 5),
        Count("club_all", Tier.Platinum, Badge.Crown, d => d.Profile.Town.Club.Count, TownSim.Treasures.Length),

        // El puerto y alta mar.
        Count("sea_boat", Tier.Silver, Badge.Star, d => d.Profile.Sea.Built, SeaCatalog.Parts.Length),
        Count("sea_trip_10", Tier.Bronze, Badge.Star, d => d.Profile.Sea.Trips, 10),
        Count("sea_caught_100", Tier.Silver, Badge.Fish, d => d.Profile.Sea.Caught, 100),
        Count("sea_album_20", Tier.Silver, Badge.Fish, d => SeaSpecies(d), 20),
        Count("sea_album_all", Tier.Platinum, Badge.Crown, d => SeaSpecies(d), SeaCatalog.Fish.Length),
        Count("sea_big_1", Tier.Bronze, Badge.Sword, d => d.Profile.Sea.Bigs, 1),
        Count("sea_big_10", Tier.Gold, Badge.Sword, d => d.Profile.Sea.Bigs, 10),
        Count("sea_legends", Tier.Platinum, Badge.Crown, d => SeaCatalog.Fish.Count(f => f.Rarity == FishRarity.Legend && d.Profile.Sea.Album.GetValueOrDefault(f.Id) is { Count: > 0 }), SeaCatalog.Fish.Count(f => f.Rarity == FishRarity.Legend)),
        Count("sea_storm_15", Tier.Gold, Badge.Star, d => d.Profile.Sea.InStorm, 15),
        Count("sea_pirates_1", Tier.Bronze, Badge.Skull, d => d.Profile.Sea.PiratesBeaten, 1),
        Count("sea_pirates_5", Tier.Gold, Badge.Skull, d => d.Profile.Sea.PiratesBeaten, 5),
        Count("sea_request_20", Tier.Silver, Badge.Medal, d => d.Profile.Sea.RequestsDone, 20),
        Count("sea_heal_5", Tier.Bronze, Badge.Medicine, d => d.Profile.Sea.Heals, 5),

        // Mayordomo Paissa.
        Count("paissa_part_1", Tier.Bronze, Badge.Star, d => d.Profile.Garden.Butler ? 5 : d.Profile.Adventure.PaissaParts.Count, 1),
        Count("garden_butler", Tier.Platinum, Badge.Crown, d => d.Profile.Garden.Butler ? 1 : 0, 1),
        Count("garden_butler_100", Tier.Gold, Badge.Leaf, d => d.Profile.Garden.ButlerHarvests, 100),

        // Aventura y diarias.
        Flag("adv_zoom", Tier.Bronze, Badge.Sword, "adv_zoom"),
        Count("daily_tasks_500", Tier.Platinum, Badge.Crown, d => d.Profile.TotalDailyTasks, 500),

        // Nueces, tienda y casa.
        Flag("first_buy", Tier.Bronze, Badge.Shop, "bought"),
        Flag("mimic", Tier.Bronze, Badge.Play, "mimic"),
        Flag("mimic_dance", Tier.Silver, Badge.Play, "mimic_dance"),
        Count("nuts_1000", Tier.Silver, Badge.Coin, d => d.Profile.NutsEarned, 1000),
        Count("nuts_5000", Tier.Gold, Badge.Coin, d => d.Profile.NutsEarned, 5000),
        Count("rich", Tier.Gold, Badge.Coin, d => d.Profile.Nuts, 3000),
        Count("furniture_all", Tier.Gold, Badge.Shop, d => Catalog.Furniture.Count(f => f.AdvPlace == null && !f.Town && d.Profile.Owned.Contains(f.Id)), Catalog.Furniture.Count(f => f.AdvPlace == null && !f.Town)),
        Count("backgrounds_10", Tier.Silver, Badge.Leaf, d => Catalog.Backgrounds.Count(b => !b.Secret && d.Profile.Owned.Contains(b.Id)), 10),
        Count("find_1", Tier.Bronze, Badge.Star, d => d.Profile.FindsTotal, 1),
        Count("find_10", Tier.Silver, Badge.Star, d => d.Profile.FindsTotal, 10),
        Count("find_50", Tier.Gold, Badge.Star, d => d.Profile.FindsTotal, 50),
        Count("map_complete_1", Tier.Silver, Badge.Leaf, CompletedMaps, 1),
        Count("map_complete_5", Tier.Gold, Badge.Crown, CompletedMaps, 5),
        Count("maps_25", Tier.Silver, Badge.Calendar, d => d.Profile.VisitedMaps.Count, 25),
        Count("maps_100", Tier.Gold, Badge.Calendar, d => d.Profile.VisitedMaps.Count, 100),
        // Los fondos de coleccionista (solo con un código) no cuentan: si no, nadie más podría conseguirlo.
        Count("backgrounds_all", Tier.Gold, Badge.Leaf, d => Catalog.Backgrounds.Count(b => !b.CodeOnly && d.Profile.Owned.Contains(b.Id)), Catalog.Backgrounds.Count(b => !b.CodeOnly)),

        // Constancia.
        Count("days_3", Tier.Bronze, Badge.Calendar, d => d.Profile.DaysSeen.Count, 3),
        Count("days_7", Tier.Silver, Badge.Calendar, d => d.Profile.DaysSeen.Count, 7),
        Count("days_30", Tier.Platinum, Badge.Calendar, d => d.Profile.DaysSeen.Count, 30),
        Count("achv_10", Tier.Silver, Badge.Medal, d => d.Profile.Achievements.Count, 10),
    };

    public static readonly IReadOnlyDictionary<string, AchievementDef> ById = All.ToDictionary(a => a.Id);

    /// <summary>Mejor marca de un minijuego en cualquier dificultad.</summary>
    private static long Best(SaveData d, string game)
        => d.Profile.GameBest.Where(kv => kv.Key.StartsWith(game + "_", StringComparison.Ordinal)).Select(kv => (long)kv.Value).DefaultIfEmpty(0).Max();


    /// <summary>El nivel más alto entre sus roles de aventura.</summary>
    private static long AdvTopLevel(SaveData d)
        => d.Profile.Adventure.Xp.Values.Select(AdventureCatalog.LevelFor).DefaultIfEmpty(1).Max();
    private static long CompletedMaps(SaveData d)
        => d.Profile.VisitedMaps.Count(m => Enumerable.Range(0, FindCatalog.PerMap).All(i => d.Profile.Owned.Contains(FindCatalog.Id(m, i))));

    private static AchievementDef Flag(string id, Tier tier, Badge badge, string flag)
        => new(id, tier, badge, d => (d.Profile.Flags.Contains(flag) ? 1 : 0, 1));

    /// <summary>Objetos del Bazar Kupo que tienes (sin contar comidas).</summary>
    private static long SpecialOwned(SaveData d) => Catalog.ById.Values.Count(i => i.Special && i.Kind is not (ItemKind.Food or ItemKind.PaissaSkin) && d.Profile.Owned.Contains(i.Id));

    private static long Duty(SaveData d, string kind) => d.Profile.DutyKinds.TryGetValue(kind, out var n) ? n : 0;

    private static AchievementDef Count(string id, Tier tier, Badge badge, Func<SaveData, long> value, long goal)
        => new(id, tier, badge, d => (Math.Min(value(d), goal), goal));

    private static AchievementDef FormA(string id, Tier tier, Badge badge, Form form)
        => new(id, tier, badge, d => (d.Profile.FormsRaised.Contains(form) ? 1 : 0, 1));
}

/// <summary>Revisa los logros contra los datos y da los nuevos (con sus premios).</summary>
public sealed class AchievementEngine
{
    private readonly PetSim sim;

    public AchievementEngine(PetSim sim) => this.sim = sim;

    public event Action<AchievementDef>? Unlocked;

    public bool IsUnlocked(string id) => sim.Profile.Achievements.ContainsKey(id);

    public int UnlockedCount => sim.Profile.Achievements.Count;

    /// <summary>Busca logros nuevos. Repite por si conseguir uno completa otro (como «10 logros»).</summary>
    /// <summary>Ya se han repasado los premios de los logros que se tenían (por si un logro viejo da ahora un premio nuevo).</summary>
    private bool rewardsChecked;

    /// <summary>Al cargar otro moogle se vuelven a repasar los premios de sus logros.</summary>
    public void Reload() => rewardsChecked = false;

    public void Check()
    {
        if (!rewardsChecked)
        {
            rewardsChecked = true;
            foreach (var id in sim.Profile.Achievements.Keys.ToList())
                sim.GrantRewards(id);
        }

        bool any;
        do
        {
            any = false;
            foreach (var a in AchievementList.All)
            {
                if (IsUnlocked(a.Id))
                    continue;
                var (cur, goal) = a.Progress(sim.Data);
                if (cur < goal)
                    continue;
                sim.Profile.Achievements[a.Id] = DateTime.UtcNow;
                sim.GrantRewards(a.Id);
                any = true;
                Unlocked?.Invoke(a);
            }
        }
        while (any);
    }

    public void Reset()
    {
        sim.Profile.Achievements.Clear();
    }
}
