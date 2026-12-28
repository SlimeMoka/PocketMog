using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public static class RestCatalog
{
    public const string Spring = "spring";

    public const float SpringEnergy = 35;
    public const float SpringHygiene = 25;
    public const float SpringJoy = 6;

    public const float SpringSeconds = 35;

    public const int HammockHours = 4;
    public const int HammockMin = 10;
    public const int HammockMax = 20;
    public const float HammockJoy = 5;

    public const int MassageMinutes = 15;
    public const int MassageNuts = 20;
    public const int MassageEnergy = 10;
    public const float MassageJoy = 4;

    public const int PicnicEnergy = 15;
    public const float PicnicJoy = 5;
    public const int CloudJoy = 5;

    public const int FireEnergy = 15;
    public const int FireBranches = 3;
    public const int FireJoyMin = 4;
    public const int FireJoyMax = 12;

    public const float Dusk = 18.5f;
    public const float Dawn = 5.5f;

    public static bool IsNight(float hour) => hour is >= Dusk or < Dawn;

    public static int FireJoy(float score) => FireJoyMin + (int)MathF.Round((FireJoyMax - FireJoyMin) * Math.Clamp(score, 0, 1));

    public static bool ForPicnic(ItemDef food) => food is { Kind: ItemKind.Food, Medicine: false, Boost: false };

    public const float Cuddle = 0.2f;

    public const float Rested = 98;

    public static int NapEnergy(float score) => HammockMin + (int)MathF.Round((HammockMax - HammockMin) * Math.Clamp(score, 0, 1));
}

public enum RestResult
{
    Ok,
    Closed,
    Busy,
    Wait,
    Rested,
    NoNuts,

    NoFood,

    NoBranches,

    Daylight,
}

public sealed partial class TownSim
{
    public float SoakLeft
    {
        get
        {
            EnsureDay();
            return Math.Max(0, RestCatalog.SpringEnergy - Data.Soaked);
        }
    }

    public RestResult CanSoak() => !Has(RestCatalog.Spring) ? RestResult.Closed : CanWalk ? RestResult.Ok : RestResult.Busy;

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

    public bool Bathed(string neighbor) => Shared("bath", neighbor);

    public bool Shared(string where, string neighbor)
    {
        EnsureDay();
        if (!Data.DoneToday.Add(where + "_" + neighbor))
            return false;
        AddBond(neighbor, TownCatalog.ChatBond);
        sim.Touch();
        return true;
    }

    private double WaitFrom(DateTime? at, double hours) => at is { } a && a <= sim.Now ? Limit.Clamp(hours - (sim.Now - a).TotalHours, 0, hours) : 0;

    public double HammockWait => WaitFrom(Data.NapAt, RestCatalog.HammockHours);

    public RestResult CanNap() => !Has("bridge") ? RestResult.Closed
        : !CanWalk ? RestResult.Busy
        : HammockWait > 0 ? RestResult.Wait
        : sim.Pet.Energy >= RestCatalog.Rested ? RestResult.Rested
        : RestResult.Ok;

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

    public bool PicnicDone => DoneOnce("picnic");

    public bool FireDone => DoneOnce("fire");

    private bool DoneOnce(string what)
    {
        EnsureDay();
        return DidToday(what);
    }

    public IEnumerable<ItemDef> PicnicFoods => Catalog.PantryFoods.Where(f => RestCatalog.ForPicnic(f) && sim.PantryCount(f.Id) > 0);

    public RestResult CanPicnic() => !CanWalk ? RestResult.Busy
        : PicnicDone ? RestResult.Wait
        : sim.Pet.Energy >= RestCatalog.Rested ? RestResult.Rested
        : !PicnicFoods.Any() ? RestResult.NoFood
        : RestResult.Ok;

    public int Picnic(string food)
    {
        if (CanPicnic() != RestResult.Ok || !PicnicFoods.Any(f => f.Id == food))
            return 0;
        var before = sim.Pet.Energy;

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

    public int Gazed()
    {
        EnsureDay();
        if (!Data.DoneToday.Add("clouds"))
            return 0;
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + RestCatalog.CloudJoy);
        sim.Touch();
        return RestCatalog.CloudJoy;
    }

    public int Branches => Data.Pocket.GetValueOrDefault("branch");

    public RestResult CanCamp(float hour) => !Has("bridge") ? RestResult.Closed
        : !CanWalk ? RestResult.Busy
        : FireDone ? RestResult.Wait
        : !RestCatalog.IsNight(hour) ? RestResult.Daylight
        : sim.Pet.Energy >= RestCatalog.Rested ? RestResult.Rested
        : Branches < RestCatalog.FireBranches ? RestResult.NoBranches
        : RestResult.Ok;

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
