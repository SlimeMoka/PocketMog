using System;

namespace PocketMog.Pet;

public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

public static class Seasons
{
    public const float InSeasonGrowth = 1.2f;

    public static Season Of(DateTime local) => local.Month switch
    {
        3 or 4 or 5 => Season.Spring,
        6 or 7 or 8 => Season.Summer,
        9 or 10 or 11 => Season.Autumn,
        _ => Season.Winter,
    };

    public static Season Now => Of(DateTime.Now);

    public static bool InSeason(CropDef crop) => crop.Season is not { } s || s == Now;

    public static string Key(Season s) => "season." + s.ToString().ToLowerInvariant();
}
