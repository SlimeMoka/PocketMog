using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Las cuatro ramas del árbol de habilidades del huerto.</summary>
public enum SkillBranch
{
    /// <summary>Mano verde: que las plantas crezcan mejor.</summary>
    Green,

    /// <summary>Comercio: sacar más nueces.</summary>
    Trade,

    /// <summary>Incansable: gastar menos energía.</summary>
    Stamina,

    /// <summary>Guardián: plagas, minijuegos del huerto y abonera.</summary>
    Guard,
}

/// <summary>Una habilidad: su rama, su piso (1-6, hay que tener el de abajo) y lo que cuesta en puntos.</summary>
public sealed record SkillDef(string Id, SkillBranch Branch, int Tier, int Cost)
{
    /// <summary>La última de cada rama. Solo se puede tener una de las tres.</summary>
    public bool Capstone => Tier == GardenSkills.Tiers;

    public string NameKey => "skill." + Id;

    public string DescKey => "skill." + Id + ".desc";
}

public enum SkillResult
{
    Ok,
    Owned,
    NoPoints,
    NeedPrevious,
    OtherCapstone,
    NoNuts,
    Nothing,
}

/// <summary>
/// El nivel de granjero del moogle (sube trabajando en el huerto, aparte del nivel del huerto) y su árbol de habilidades.
/// Cada nivel da un punto. No llegan para todo: hay que elegir una forma de jugar, y solo una habilidad final.
/// </summary>
public static class GardenSkills
{
    public const int MaxLevel = 30;
    public const int Tiers = 6;

    /// <summary>Nueces que cuesta olvidar todas las habilidades y recuperar los puntos.</summary>
    public const int ResetPrice = 390;

    // Experiencia de granjero por trabajo.
    public const double XpPlant = 3;
    public const double XpWater = 1;
    public const double XpHarvest = 4;
    public const double XpCure = 3;
    public const double XpFertilize = 1;
    public const double XpClear = 1;

    private static readonly int[] TierCost = { 1, 1, 2, 2, 3, 3 };

    public static readonly SkillDef[] All = Build();

    private static readonly Dictionary<string, SkillDef> ById = All.ToDictionary(s => s.Id);

    private static SkillDef[] Build()
    {
        var ids = new (SkillBranch Branch, string[] Ids)[]
        {
            (SkillBranch.Green, new[] { "g_roots", "g_soil", "g_healthy", "g_sunmoon", "g_compost", "g_nophica" }),
            (SkillBranch.Trade, new[] { "m_haggle", "m_seeds", "m_eye", "m_abundant", "m_brand", "m_king" }),
            (SkillBranch.Stamina, new[] { "e_hands", "e_can", "e_light", "e_learn", "e_happy", "e_breath" }),
            (SkillBranch.Guard, new[] { "p_hammer", "p_ladybug", "p_worms", "p_calm", "p_hunter", "p_guardian" }),
        };
        return ids.SelectMany(b => b.Ids.Select((id, i) => new SkillDef(id, b.Branch, i + 1, TierCost[i]))).ToArray();
    }

    public static SkillDef? Get(string id) => ById.TryGetValue(id, out var s) ? s : null;

    public static IEnumerable<SkillDef> Branch(SkillBranch branch) => All.Where(s => s.Branch == branch).OrderBy(s => s.Tier);

    /// <summary>Experiencia total que hace falta para llegar a <paramref name="level"/>.</summary>
    public static double XpFor(int level)
    {
        var n = Math.Clamp(level, 1, MaxLevel) - 1;
        return (25.0 * n) + (5.0 * n * n);
    }

    public static int LevelFor(double xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= XpFor(level + 1))
            level++;
        return level;
    }

    /// <summary>Puntos ganados: uno por nivel a partir del 2.</summary>
    public static int PointsEarned(GardenData d) => LevelFor(d.FarmXp) - 1;

    public static int PointsSpent(GardenData d) => d.Skills.Select(Get).OfType<SkillDef>().Sum(s => s.Cost);

    public static int PointsFree(GardenData d) => Math.Max(0, PointsEarned(d) - PointsSpent(d));

    /// <summary>Puntos que harían falta para tenerlo todo (más de los que se pueden ganar).</summary>
    public static int TotalCost => All.Sum(s => s.Cost);

    public static SkillResult Check(GardenData d, string id)
    {
        if (Get(id) is not { } skill)
            return SkillResult.Nothing;
        if (d.Skills.Contains(id))
            return SkillResult.Owned;
        if (skill.Tier > 1 && !Branch(skill.Branch).Any(s => s.Tier == skill.Tier - 1 && d.Skills.Contains(s.Id)))
            return SkillResult.NeedPrevious;
        if (skill.Capstone && d.Skills.Select(Get).Any(s => s is { Capstone: true }))
            return SkillResult.OtherCapstone;
        if (PointsFree(d) < skill.Cost)
            return SkillResult.NoPoints;
        return SkillResult.Ok;
    }
}
