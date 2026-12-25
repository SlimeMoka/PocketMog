using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public sealed partial class AdventureData
{
    public Dictionary<string, int> Bestiary { get; set; } = new();

    public HashSet<string> BestiarySeen { get; set; } = new();

    public Dictionary<string, int> BestiaryClaimed { get; set; } = new();
}

public static class BestiaryCatalog
{
    public static readonly int[] Tiers = { 10, 50, 200 };

    public static readonly (int Nuts, int Stamps)[] Rewards = { (60, 1), (180, 3), (450, 8) };

    public static readonly string[] Creatures = AdventureCatalog.Places
        .OrderBy(p => p.Level)
        .SelectMany(p => p.Enemies)
        .Distinct()
        .ToArray();

    public static IEnumerable<PlaceDef> PlacesOf(string creature) =>
        AdventureCatalog.Places.Where(p => p.Enemies.Contains(creature)).OrderBy(p => p.Level);
}

public sealed partial class AdventureSim
{
    private void CountBestiary(ActiveAdventure a)
    {
        Data.Bestiary ??= new();
        Data.BestiarySeen ??= new();
        foreach (var e in a.Events)
        {
            if (e.Enemy == null || e.Kind is not (AdvEventKind.Win or AdvEventKind.Lose))
                continue;
            Data.BestiarySeen.Add(e.Enemy);
            if (e.Kind == AdvEventKind.Win && !e.Small)
                Data.Bestiary[e.Enemy] = Data.Bestiary.GetValueOrDefault(e.Enemy) + 1;
        }
    }

    public int Defeated(string creature) => Data.Bestiary?.GetValueOrDefault(creature) ?? 0;

    public bool Seen(string creature) => Defeated(creature) > 0 || (Data.BestiarySeen?.Contains(creature) ?? false);

    public int BestiaryClaimedTier(string creature) => Data.BestiaryClaimed?.GetValueOrDefault(creature) ?? 0;

    public int BestiaryTier(string creature) => BestiaryCatalog.Tiers.Count(n => Defeated(creature) >= n);

    public bool CanClaimBestiary(string creature) => BestiaryClaimedTier(creature) < BestiaryTier(creature);

    public int BestiaryPrizes => BestiaryCatalog.Creatures.Sum(c => Math.Max(0, BestiaryTier(c) - BestiaryClaimedTier(c)));

    public bool AnyBestiaryToClaim => BestiaryCatalog.Creatures.Any(CanClaimBestiary);

    public int BestiaryGold => BestiaryCatalog.Creatures.Count(c => BestiaryTier(c) >= BestiaryCatalog.Tiers.Length);

    public int BestiarySilver => BestiaryCatalog.Creatures.Count(c => BestiaryTier(c) >= 2);

    public int BestiaryBronze => BestiaryCatalog.Creatures.Count(c => BestiaryTier(c) >= 1);

    public (int Nuts, int Stamps) ClaimBestiary(string creature)
    {
        if (!CanClaimBestiary(creature))
            return (0, 0);
        var tier = BestiaryClaimedTier(creature);
        var reward = BestiaryCatalog.Rewards[tier];
        Data.BestiaryClaimed ??= new();
        Data.BestiaryClaimed[creature] = tier + 1;
        sim.AddNuts(reward.Nuts, quiet: true);
        sim.AddStamps(reward.Stamps);
        sim.Touch();
        return reward;
    }
}
