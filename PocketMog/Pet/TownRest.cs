using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>
/// Los números de los descansos: las termas de la colina, la hamaca de la playa, el masaje de Nacarina, el pícnic del huerto, la hoguera y dormir con el Paissa.
/// </summary>
public static class RestCatalog
{
    /// <summary>La obra que abre las termas.</summary>
    public const string Spring = "spring";

    /// <summary>Lo que da un baño entero, que es uno al día: se va sumando mientras está en el agua y, si sale antes, puede volver a por lo que falta.</summary>
    public const float SpringEnergy = 35;
    public const float SpringHygiene = 25;
    public const float SpringJoy = 6;

    /// <summary>Segundos que tarda en darlo todo.</summary>
    public const float SpringSeconds = 35;

    /// <summary>La hamaca: horas entre siestas y energía, según lo bien que se meza.</summary>
    public const int HammockHours = 4;
    public const int HammockMin = 10;
    public const int HammockMax = 20;
    public const float HammockJoy = 5;

    /// <summary>El masaje: minutos entre uno y otro, precio, energía y alegría.</summary>
    public const int MassageMinutes = 15;
    public const int MassageNuts = 20;
    public const int MassageEnergy = 10;
    public const float MassageJoy = 4;

    /// <summary>El pícnic del huerto, uno al día: energía y alegría, además de lo que alimente la comida que se elija.</summary>
    public const int PicnicEnergy = 15;
    public const float PicnicJoy = 5;
    public const int CloudJoy = 5;

    /// <summary>La hoguera de la playa, una al día y solo de noche: energía, ramas y alegría según lo bien que se tuesten las nubes.</summary>
    public const int FireEnergy = 15;
    public const int FireBranches = 3;
    public const int FireJoyMin = 4;
    public const int FireJoyMax = 12;

    /// <summary>Entre estas horas ya ha oscurecido y se puede encender la hoguera.</summary>
    public const float Dusk = 18.5f;
    public const float Dawn = 5.5f;

    public static bool IsNight(float hour) => hour is >= Dusk or < Dawn;

    public static int FireJoy(float score) => FireJoyMin + (int)MathF.Round((FireJoyMax - FireJoyMin) * Math.Clamp(score, 0, 1));

    /// <summary>Lo que se puede llevar a un pícnic: comida de la despensa que no sea medicina ni bebida de energía, que ya tienen su propia espera.</summary>
    public static bool ForPicnic(ItemDef food) => food is { Kind: ItemKind.Food, Medicine: false, Boost: false };

    /// <summary>Lo que duerme de más cuando el Paissa duerme con él.</summary>
    public const float Cuddle = 0.2f;

    /// <summary>A partir de aquí no tiene nada que descansar.</summary>
    public const float Rested = 98;

    /// <summary>La energía de una siesta en la hamaca. <paramref name="score"/>: de 0 a 1.</summary>
    public static int NapEnergy(float score) => HammockMin + (int)MathF.Round((HammockMax - HammockMin) * Math.Clamp(score, 0, 1));
}

/// <summary>Por qué se puede o no se puede descansar.</summary>
public enum RestResult
{
    Ok,
    Closed,
    Busy,
    Wait,
    Rested,
    NoNuts,

    /// <summary>No hay nada en la despensa para el pícnic.</summary>
    NoFood,

    /// <summary>Faltan ramas para la hoguera.</summary>
    NoBranches,

    /// <summary>Aún es de día.</summary>
    Daylight,
}

/// <summary>Los descansos del pueblo: termas, hamaca, masaje, pícnic y hoguera.</summary>
public sealed partial class TownSim
{
    /// <summary>Energía que aún pueden dar hoy las termas.</summary>
    public float SoakLeft
    {
        get
        {
            EnsureDay();
            return Math.Max(0, RestCatalog.SpringEnergy - Data.Soaked);
        }
    }

    /// <summary>A las termas se puede entrar siempre que se quiera; lo que se acaba es lo que descansan.</summary>
    public RestResult CanSoak() => !Has(RestCatalog.Spring) ? RestResult.Closed : CanWalk ? RestResult.Ok : RestResult.Busy;

    /// <summary>Un rato en el agua. Devuelve la energía que ha recuperado.</summary>
    public float Soak(float seconds)
    {
        if (CanSoak() != RestResult.Ok || seconds <= 0)
            return 0;
        var give = Math.Min(RestCatalog.SpringEnergy / RestCatalog.SpringSeconds * seconds, Math.Min(SoakLeft, 100 - sim.Pet.Energy));
        if (give <= 0)
            return 0;
        var d = Data;
        if (d.Soaked <= 0)
            d.Soaks++;
        d.Soaked += give;
        var part = give / RestCatalog.SpringEnergy;
        sim.Pet.Energy = Math.Min(100, sim.Pet.Energy + give);
        sim.Pet.Hygiene = Math.Min(100, sim.Pet.Hygiene + (RestCatalog.SpringHygiene * part));
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + (RestCatalog.SpringJoy * part));
        sim.Touch();
        return give;
    }

    /// <summary>Ha coincidido en el agua con un vecino: se cogen algo más de cariño, una vez al día con cada uno.</summary>
    public bool Bathed(string neighbor) => Shared("bath", neighbor);

    /// <summary>Un rato de descanso con un vecino. <paramref name="where"/>: «bath», «picnic» o «fire»; cada uno cuenta una vez al día.</summary>
    public bool Shared(string where, string neighbor)
    {
        EnsureDay();
        if (!Data.DoneToday.Add(where + "_" + neighbor))
            return false;
        AddBond(neighbor, TownCatalog.ChatBond);
        sim.Touch();
        return true;
    }

    /// <summary>Horas que faltan. Si alguien ha atrasado el reloj, no se queda esperando para siempre.</summary>
    private double WaitFrom(DateTime? at, double hours) => at is { } a && a <= sim.Now ? Math.Clamp(hours - (sim.Now - a).TotalHours, 0, hours) : 0;

    public double HammockWait => WaitFrom(Data.NapAt, RestCatalog.HammockHours);

    public RestResult CanNap() => !Has("bridge") ? RestResult.Closed
        : !CanWalk ? RestResult.Busy
        : HammockWait > 0 ? RestResult.Wait
        : sim.Pet.Energy >= RestCatalog.Rested ? RestResult.Rested
        : RestResult.Ok;

    /// <summary>Se despierta de la siesta en la hamaca. Devuelve la energía que le ha dado (0: no tocaba).</summary>
    public int Nap(float score)
    {
        if (CanNap() != RestResult.Ok)
            return 0;
        var give = RestCatalog.NapEnergy(score);
        sim.Pet.Energy = Math.Min(100, sim.Pet.Energy + give);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + RestCatalog.HammockJoy);
        Data.NapAt = sim.Now;
        Data.Naps++;
        sim.Touch();
        return give;
    }

    public double MassageWait => WaitFrom(Data.MassageAt, RestCatalog.MassageMinutes / 60d);

    public RestResult CanMassage() => !Has("bridge") ? RestResult.Closed
        : !CanWalk ? RestResult.Busy
        : MassageWait > 0 ? RestResult.Wait
        : sim.Pet.Energy >= RestCatalog.Rested ? RestResult.Rested
        : sim.Profile.Nuts < RestCatalog.MassageNuts ? RestResult.NoNuts
        : RestResult.Ok;

    /// <summary>El masaje: se paga y descansa de una vez; lo que se ve después es solo para disfrutarlo.</summary>
    public RestResult Massage()
    {
        var can = CanMassage();
        if (can != RestResult.Ok)
            return can;
        sim.Profile.Nuts -= RestCatalog.MassageNuts;
        sim.Pet.Energy = Math.Min(100, sim.Pet.Energy + RestCatalog.MassageEnergy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + RestCatalog.MassageJoy);
        Data.MassageAt = sim.Now;
        Data.Massages++;
        sim.Touch();
        return RestResult.Ok;
    }

    // ---------------- El pícnic ----------------

    /// <summary>Ya ha hecho hoy su pícnic, o su hoguera.</summary>
    public bool PicnicDone => DoneOnce("picnic");

    public bool FireDone => DoneOnce("fire");

    private bool DoneOnce(string what)
    {
        // Al huerto se puede ir sin haber pisado el pueblo desde que cambió el día.
        EnsureDay();
        return DidToday(what);
    }

    /// <summary>Lo que hay en la despensa para llevarse al prado.</summary>
    public IEnumerable<ItemDef> PicnicFoods => Catalog.PantryFoods.Where(f => RestCatalog.ForPicnic(f) && sim.PantryCount(f.Id) > 0);

    public RestResult CanPicnic() => !CanWalk ? RestResult.Busy
        : PicnicDone ? RestResult.Wait
        : sim.Pet.Energy >= RestCatalog.Rested ? RestResult.Rested
        : !PicnicFoods.Any() ? RestResult.NoFood
        : RestResult.Ok;

    /// <summary>Se come en el prado lo que ha elegido. Devuelve la energía que ha recuperado (0: no se podía).</summary>
    public int Picnic(string food)
    {
        if (CanPicnic() != RestResult.Ok || !PicnicFoods.Any(f => f.Id == food))
            return 0;
        var before = sim.Pet.Energy;

        // En un pícnic siempre queda un hueco, aunque venga ya comido.
        sim.Pet.Hunger = Math.Min(sim.Pet.Hunger, 96);
        if (sim.Feed(food) != ActionResult.Ok)
            return 0;
        sim.Pet.Energy = Math.Min(100, sim.Pet.Energy + RestCatalog.PicnicEnergy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + RestCatalog.PicnicJoy);
        Data.DoneToday.Add("picnic");
        Data.Picnics++;
        sim.Touch();
        return (int)MathF.Round(sim.Pet.Energy - before);
    }

    /// <summary>Ha encontrado todas las formas del cielo: un puntito más de alegría, una vez al día.</summary>
    public int Gazed()
    {
        EnsureDay();
        if (!Data.DoneToday.Add("clouds"))
            return 0;
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + RestCatalog.CloudJoy);
        sim.Touch();
        return RestCatalog.CloudJoy;
    }

    // ---------------- La hoguera ----------------

    public int Branches => Data.Pocket.GetValueOrDefault("branch");

    /// <summary><paramref name="hour"/>: la hora que se ve en el pueblo.</summary>
    public RestResult CanCamp(float hour) => !Has("bridge") ? RestResult.Closed
        : !CanWalk ? RestResult.Busy
        : FireDone ? RestResult.Wait
        : !RestCatalog.IsNight(hour) ? RestResult.Daylight
        : sim.Pet.Energy >= RestCatalog.Rested ? RestResult.Rested
        : Branches < RestCatalog.FireBranches ? RestResult.NoBranches
        : RestResult.Ok;

    /// <summary>Enciende la hoguera: gasta las ramas y descansa de una vez; las nubes y las historias vienen después.</summary>
    public RestResult Camp(float hour)
    {
        var can = CanCamp(hour);
        if (can != RestResult.Ok)
            return can;
        var left = Branches - RestCatalog.FireBranches;
        if (left > 0)
            Data.Pocket["branch"] = left;
        else
            Data.Pocket.Remove("branch");
        sim.Pet.Energy = Math.Min(100, sim.Pet.Energy + RestCatalog.FireEnergy);
        Data.DoneToday.Add("fire");
        Data.Fires++;
        sim.Touch();
        return RestResult.Ok;
    }

    /// <summary>Se han acabado las nubes de azúcar. Devuelve la alegría que han dado (0: ya se habían contado).</summary>
    public int Toasted(float score)
    {
        if (!FireDone || !Data.DoneToday.Add("toast"))
            return 0;
        var joy = RestCatalog.FireJoy(score);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + joy);
        sim.Touch();
        return joy;
    }
}
