using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Bestiario: las criaturas que tu moogle ha vencido en sus aventuras.</summary>
public sealed partial class AdventureData
{
    /// <summary>Victorias contra cada criatura.</summary>
    public Dictionary<string, int> Bestiary { get; set; } = new();

    /// <summary>Criaturas con las que se ha cruzado (aunque perdiera).</summary>
    public HashSet<string> BestiarySeen { get; set; } = new();

    /// <summary>Premios del bestiario ya recogidos: cuántos niveles de cada criatura.</summary>
    public Dictionary<string, int> BestiaryClaimed { get; set; } = new();
}

public static class BestiaryCatalog
{
    /// <summary>Victorias que hacen falta para cada nivel de una criatura (bronce, plata y oro).</summary>
    public static readonly int[] Tiers = { 10, 50, 200 };

    /// <summary>Lo que da cada nivel: nueces y sellos kupo.</summary>
    public static readonly (int Nuts, int Stamps)[] Rewards = { (60, 1), (180, 3), (450, 8) };

    /// <summary>Todas las criaturas, en el orden en que aparecen (por el nivel del primer sitio donde viven).</summary>
    public static readonly string[] Creatures = AdventureCatalog.Places
        .OrderBy(p => p.Level)
        .SelectMany(p => p.Enemies)
        .Distinct()
        .ToArray();

    /// <summary>Los sitios donde vive una criatura, del más fácil al más difícil.</summary>
    public static IEnumerable<PlaceDef> PlacesOf(string creature) =>
        AdventureCatalog.Places.Where(p => p.Enemies.Contains(creature)).OrderBy(p => p.Level);
}

public sealed partial class AdventureSim
{
    /// <summary>Al volver: apunta las criaturas vencidas y las vistas (los combates que de verdad pasaron).</summary>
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

    /// <summary>Niveles ya recogidos de una criatura.</summary>
    public int BestiaryClaimedTier(string creature) => Data.BestiaryClaimed?.GetValueOrDefault(creature) ?? 0;

    /// <summary>Niveles alcanzados (por victorias) de una criatura.</summary>
    public int BestiaryTier(string creature) => BestiaryCatalog.Tiers.Count(n => Defeated(creature) >= n);

    public bool CanClaimBestiary(string creature) => BestiaryClaimedTier(creature) < BestiaryTier(creature);

    /// <summary>Premios del bestiario sin recoger: uno por nivel alcanzado de cada criatura.</summary>
    public int BestiaryPrizes => BestiaryCatalog.Creatures.Sum(c => Math.Max(0, BestiaryTier(c) - BestiaryClaimedTier(c)));

    /// <summary>Hay algún premio del bestiario sin recoger.</summary>
    public bool AnyBestiaryToClaim => BestiaryCatalog.Creatures.Any(CanClaimBestiary);

    /// <summary>Criaturas con el nivel de oro (las 200 victorias).</summary>
    public int BestiaryGold => BestiaryCatalog.Creatures.Count(c => BestiaryTier(c) >= BestiaryCatalog.Tiers.Length);

    /// <summary>Criaturas con al menos el nivel de plata.</summary>
    public int BestiarySilver => BestiaryCatalog.Creatures.Count(c => BestiaryTier(c) >= 2);

    /// <summary>Criaturas con al menos el nivel de bronce.</summary>
    public int BestiaryBronze => BestiaryCatalog.Creatures.Count(c => BestiaryTier(c) >= 1);

    /// <summary>Recoge el siguiente premio de una criatura. Devuelve lo que ha dado (0, 0 si no había).</summary>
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
