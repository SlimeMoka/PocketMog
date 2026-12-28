using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum SkillBranch
{
    Green,

    Trade,

    Stamina,

    Guard,
}

public sealed record SkillDef(string Id, SkillBranch Branch, int Tier, int Cost)
{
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

public static class GardenSkills
{
    public const int MaxLevel = 30;
    public const int Tiers = 6;

    public const int ResetPrice = 390;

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

    public static double XpFor(int level)
    {
        var n = Limit.Clamp(level, 1, MaxLevel) - 1;
        return (25.0 * n) + (5.0 * n * n);
    }

    public static int LevelFor(double xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= XpFor(level + 1))
            level++;
        return level;
    }

    public static int PointsEarned(GardenData d) => LevelFor(d.FarmXp) - 1;

    public static int PointsSpent(GardenData d) => d.Skills.Select(Get).OfType<SkillDef>().Sum(s => s.Cost);

    public static int PointsFree(GardenData d) => Math.Max(0, PointsEarned(d) - PointsSpent(d));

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
