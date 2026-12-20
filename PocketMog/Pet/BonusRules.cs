using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>
/// Reglas de los bonos pequeños de muebles y adornos del huerto (no de camas ni sofás):
/// como mucho tres objetos con bono en la casa y tres en el huerto; con dos o tres, cada uno da algo menos.
/// </summary>
public static class BonusRules
{
    /// <summary>Objetos con bono que se pueden tener puestos a la vez (en la casa, y aparte en el huerto).</summary>
    public const int MaxItems = 3;

    /// <summary>Cuánto pierde el bono de cada objeto: con dos, un 10 %; con tres, un tercio.</summary>
    public static float Loss(int activeCount) => activeCount switch { >= 3 => 1f / 3f, 2 => 0.1f, _ => 0f };

    /// <summary>Cuánto da un objeto en total, para quedarse con los mejores si hubiera más de la cuenta.</summary>
    private static float Strength(ItemDef d)
        => d.HappySave + d.HungerSave + d.HygieneSave + d.HealthBoost + d.LoveBoost + d.GrowBoost + d.WaterSave + d.SickSave + d.SellBoost + d.QualityBoost + d.YieldBoost + d.PestSave;

    /// <summary>Los objetos con bono que cuentan de los puestos: como mucho tres, los que más dan.</summary>
    public static List<ItemDef> Active(IEnumerable<string> placed)
        => placed.Select(Catalog.Get).OfType<ItemDef>().Where(d => d.HasBonus).OrderByDescending(Strength).Take(MaxItems).ToList();

    /// <summary>Por cuánto se multiplica el bono de cada objeto según cuántos haya puestos.</summary>
    public static float Factor(int activeCount) => 1 - Loss(activeCount);

    /// <summary>Lo que suma un tipo de bono con los objetos puestos.</summary>
    public static float Sum(IEnumerable<string> placed, Func<ItemDef, float> pick)
    {
        var active = Active(placed);
        return active.Sum(pick) * Factor(active.Count);
    }

    /// <summary>Si poner este objeto en ese hueco pasaría del máximo de objetos con bono (lo que haya en el mismo hueco se quita).</summary>
    public static bool WouldExceed<TSlot>(IReadOnlyDictionary<TSlot, string> placed, TSlot slot, ItemDef item)
        where TSlot : notnull
    {
        if (!item.HasBonus)
            return false;
        var others = placed.Where(kv => !EqualityComparer<TSlot>.Default.Equals(kv.Key, slot)).Count(kv => Catalog.Get(kv.Value) is { HasBonus: true });
        return others >= MaxItems;
    }
}
