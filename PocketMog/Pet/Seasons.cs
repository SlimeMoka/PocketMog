using System;

namespace PocketMog.Pet;

/// <summary>Estaciones del año (por la fecha de tu PC): primavera de marzo a mayo, verano de junio a agosto, etc.</summary>
public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

public static class Seasons
{
    /// <summary>Cuánto más deprisa crece un cultivo de temporada en su estación.</summary>
    public const float InSeasonGrowth = 1.2f;

    public static Season Of(DateTime local) => local.Month switch
    {
        3 or 4 or 5 => Season.Spring,
        6 or 7 or 8 => Season.Summer,
        9 or 10 or 11 => Season.Autumn,
        _ => Season.Winter,
    };

    /// <summary>La estación de ahora (hora local del PC).</summary>
    public static Season Now => Of(DateTime.Now);

    /// <summary>Se puede comprar ahora (no es de temporada, o es su temporada).</summary>
    public static bool InSeason(CropDef crop) => crop.Season is not { } s || s == Now;

    public static string Key(Season s) => "season." + s.ToString().ToLowerInvariant();
}
