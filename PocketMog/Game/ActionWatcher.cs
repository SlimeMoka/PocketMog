using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;

namespace PocketMog.Game;

/// <summary>Lo que está haciendo tu personaje, para que el moogle lo comente.</summary>
public enum Activity
{
    None,
    Fishing,
    Mining,
    Botany,
    Crafting,
    Cooking,
    Combat,
    Mounted,
    Flying,
    Swimming,
    Diving,
    Performing,
    Retainer,
    Saucer,
}

/// <summary>
/// Mira qué hace tu personaje (pescar, recolectar, fabricar, cocinar, luchar, montar, volar, nadar,
/// bucear, tocar música, hablar con tus empleados, jugar en el Gold Saucer) y, con una probabilidad
/// pequeña, hace que el moogle lo comente. Hay un tiempo mínimo entre comentarios para no cansar.
/// </summary>
public sealed class ActionWatcher
{
    private const uint Miner = 16;
    private const uint Botanist = 17;
    private const uint Fisher = 18;
    private const uint Culinarian = 15;

    /// <summary>Segundos mínimos entre dos comentarios de acciones.</summary>
    private const double Cooldown = 600;

    /// <summary>Si la acción dura, cada cuánto vuelve a tener una oportunidad de comentarla.</summary>
    private const double Repeat = 240;

    private readonly Random rng = new();
    private Activity last;
    private double since;
    private double nextAllowed;

    public Activity Current => last;

    public static string Category(Activity a) => "a_" + a.ToString().ToLowerInvariant();

    /// <summary>Devuelve la categoría de frases a decir ahora, o null.</summary>
    public string? Update(double now, ICondition c, uint job, float chance)
    {
        var act = Detect(c, job);
        var start = false;
        if (act != last)
        {
            last = act;
            since = now;
            start = act != Activity.None;
        }
        else if (act != Activity.None && now - since > Repeat)
        {
            since = now;
            start = true;
            chance *= 0.6f;
        }

        if (!start || now < nextAllowed || rng.NextDouble() >= chance)
            return null;
        nextAllowed = now + Cooldown;
        return Category(act);
    }

    public static Activity Detect(ICondition c, uint job)
    {
        if (c[ConditionFlag.Fishing] || (job == Fisher && c[ConditionFlag.Gathering]))
            return Activity.Fishing;
        if (c[ConditionFlag.Gathering] || c[ConditionFlag.ExecutingGatheringAction])
            return job == Botanist ? Activity.Botany : Activity.Mining;
        if (c[ConditionFlag.Crafting] || c[ConditionFlag.ExecutingCraftingAction])
            return job == Culinarian ? Activity.Cooking : Activity.Crafting;
        if (c[ConditionFlag.Performing])
            return Activity.Performing;
        if (c[ConditionFlag.InCombat])
            return Activity.Combat;
        if (c[ConditionFlag.Diving])
            return Activity.Diving;
        if (c[ConditionFlag.Swimming])
            return Activity.Swimming;
        if (c[ConditionFlag.InFlight])
            return Activity.Flying;
        if (c[ConditionFlag.Mounted] || c[ConditionFlag.RidingPillion])
            return Activity.Mounted;
        if (c[ConditionFlag.OccupiedSummoningBell])
            return Activity.Retainer;
        if (c[ConditionFlag.PlayingMiniGame])
            return Activity.Saucer;
        return Activity.None;
    }
}
