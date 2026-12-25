using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public static class BonusRules
{
    public const int MaxItems = 3;

    public static float Loss(int activeCount) => activeCount switch { >= 3 => 1f / 3f, 2 => 0.1f, _ => 0f };

    private static float Strength(ItemDef d)
        => d.HappySave + d.HungerSave + d.HygieneSave + d.HealthBoost + d.LoveBoost + d.GrowBoost + d.WaterSave + d.SickSave + d.SellBoost + d.QualityBoost + d.YieldBoost + d.PestSave;

    public static List<ItemDef> Active(IEnumerable<string> placed)
        => placed.Select(Catalog.Get).OfType<ItemDef>().Where(d => d.HasBonus).OrderByDescending(Strength).Take(MaxItems).ToList();

    public static float Factor(int activeCount) => 1 - Loss(activeCount);

    public static float Sum(IEnumerable<string> placed, Func<ItemDef, float> pick)
    {
        var active = Active(placed);
        return active.Sum(pick) * Factor(active.Count);
    }

    public static bool WouldExceed<TSlot>(IReadOnlyDictionary<TSlot, string> placed, TSlot slot, ItemDef item)
        where TSlot : notnull
    {
        if (!item.HasBonus)
            return false;
        var others = placed.Where(kv => !EqualityComparer<TSlot>.Default.Equals(kv.Key, slot)).Count(kv => Catalog.Get(kv.Value) is { HasBonus: true });
        return others >= MaxItems;
    }
}
