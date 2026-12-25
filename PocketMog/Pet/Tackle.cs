using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public sealed record RodDef(string Id, float Zone, float Line, float Reel)
{
    public int Price { get; init; }

    public int StampPrice { get; init; }

    public string? Achievement { get; init; }

    public bool Found { get; init; }

    public bool Saves { get; init; }

    public bool Senses { get; init; }

    public float Gold { get; init; } = 0.4f;

    public bool Special => Saves || Senses || Gold > 0.4f;

    public string NameKey => "rod." + Id;

    public string DescKey => "rod." + Id + ".d";

    public string PerkKey => "rod." + Id + ".p";
}

public sealed record BaitDef(string Id, float Wait, float Size, float Rare)
{
    public int Price { get; init; }

    public int FromLevel { get; init; }

    public bool Found => FromLevel > 0;

    public string NameKey => "bait." + Id;

    public string DescKey => "bait." + Id + ".d";
}

public static class TackleCatalog
{
    public const int RodPlaceLevel = 30, RodSureTrips = 30;

    public static readonly RodDef[] Rods =
    {
        new("reed", 0, 0, 0),
        new("bamboo", 0.08f, 0.05f, 0.05f) { Price = 250 },
        new("oak", 0.12f, 0.2f, 0.1f) { Price = 700 },
        new("coral", 0.18f, 0.15f, 0.15f) { Price = 1500 },
        new("captain", 0.16f, 0.25f, 0.15f) { Achievement = "lake_100", Senses = true },
        new("pompom", 0.22f, 0.25f, 0.18f) { StampPrice = 40, Saves = true },
        new("star", 0.32f, 0.4f, 0.28f) { Found = true, Gold = 0.62f },
    };

    public static readonly BaitDef[] Baits =
    {
        new("worm", 0.6f, 0.04f, 1) { Price = 4 },
        new("dough", 0.85f, 0.14f, 1.15f) { Price = 8 },
        new("shrimp", 0.75f, 0.08f, 1.5f) { Price = 14 },
        new("glowfly", 0.75f, 0.12f, 2) { Price = 22 },
        new("amber", 0.6f, 0.22f, 2.6f) { FromLevel = 1 },
        new("feather", 0.5f, 0.28f, 3.6f) { FromLevel = 20 },
        new("comet", 0.4f, 0.4f, 5.5f) { FromLevel = 35 },
    };

    public static RodDef Reed => Rods[0];

    public static RodDef? Rod(string? id) => Rods.FirstOrDefault(r => r.Id == id);

    public static BaitDef? Bait(string? id) => Baits.FirstOrDefault(b => b.Id == id);

    public static RodDef? RodOf(string achievement) => Rods.FirstOrDefault(r => r.Achievement == achievement);
}

public sealed record FishingGear(RodDef Rod)
{
    public static readonly FishingGear Plain = new(TackleCatalog.Reed);

    public Func<BaitDef?>? UseBait { get; init; }

    public Func<BaitDef, FishDef?>? Lure { get; init; }
}

public sealed partial class LakeSim
{
    public bool HasRod(RodDef r) => r == TackleCatalog.Reed
        || (r.Achievement != null && sim.Profile.Achievements.ContainsKey(r.Achievement))
        || Data.Rods?.Contains(r.Id) == true;

    public RodDef Rod => TackleCatalog.Rod(Data.Rod) is { } r && HasRod(r) ? r : TackleCatalog.Reed;

    public int RodCount => TackleCatalog.Rods.Count(HasRod);

    public void UseRod(RodDef r)
    {
        if (!HasRod(r))
            return;
        Data.Rod = r.Id;
        sim.Touch();
    }

    public ActionResult BuyRod(RodDef r)
    {
        if (HasRod(r) || (r.Price <= 0 && r.StampPrice <= 0))
            return ActionResult.Locked;
        if (sim.Profile.Nuts < r.Price)
            return ActionResult.NoNuts;
        if (sim.Profile.Stamps < r.StampPrice)
            return ActionResult.NoStamps;
        sim.Profile.Nuts -= r.Price;
        sim.Profile.Stamps -= r.StampPrice;
        sim.Profile.StampsSpent += r.StampPrice;
        (Data.Rods ??= new()).Add(r.Id);
        Data.Rod = r.Id;
        sim.Touch();
        return ActionResult.Ok;
    }

    public int BaitCount(BaitDef b) => Data.Baits?.GetValueOrDefault(b.Id) ?? 0;

    public BaitDef? Bait => TackleCatalog.Bait(Data.Bait) is { } b && BaitCount(b) > 0 ? b : null;

    public void UseBait(BaitDef? b)
    {
        if (b != null && BaitCount(b) <= 0)
            return;
        Data.Bait = b?.Id;
        sim.Touch();
    }

    public void AddBait(string id, int units)
    {
        Data.Baits ??= new();
        Data.Baits[id] = Math.Max(0, Data.Baits.GetValueOrDefault(id) + units);
    }

    public ActionResult BuyBait(BaitDef b, int units)
    {
        if (b.Price <= 0 || units <= 0)
            return ActionResult.Locked;
        if (sim.Profile.Nuts < b.Price * units)
            return ActionResult.NoNuts;
        sim.Profile.Nuts -= b.Price * units;
        AddBait(b.Id, units);

        if (Bait == null)
            Data.Bait = b.Id;
        sim.Touch();
        return ActionResult.Ok;
    }

    public BaitDef? SpendBait()
    {
        if (Bait is not { } b)
            return null;
        AddBait(b.Id, -1);
        sim.Touch();
        return b;
    }

    public FishingGear Gear(string zone) => new(Rod) { UseBait = SpendBait, Lure = b => Lure(zone, b) };

    public float RollSize(float skill, BaitDef? bait) => Math.Clamp(RollSize(skill + ((bait?.Size ?? 0) * 0.6f)) + ((bait?.Size ?? 0) * 0.35f), 0, 1);

    private FishDef? Lure(string zone, BaitDef bait) => bait.Rare <= 1 ? null : Pick(zone, bait.Rare);

    public (Dictionary<string, int> Baits, string? Rod) FindTackle(int placeLevel, double hours, bool won, Random dice)
    {
        var found = new Dictionary<string, int>();
        var rolls = Math.Clamp((int)Math.Round(hours / 1.5), 1, 5);
        for (var i = 0; i < rolls; i++)
        {
            if (dice.NextDouble() > (won ? 0.75 : 0.45))
                continue;
            var pool = TackleCatalog.Baits.Where(b => b.Found && b.FromLevel <= placeLevel).ToArray();

            var at = pool.Length - 1;
            while (at > 0 && dice.NextDouble() < 0.75)
                at--;
            found[pool[at].Id] = found.GetValueOrDefault(pool[at].Id) + 1;
        }

        foreach (var (id, units) in found)
            AddBait(id, units);

        string? rod = null;
        var star = TackleCatalog.Rods.First(r => r.Found);
        if (won && hours >= 1 && placeLevel >= TackleCatalog.RodPlaceLevel && !HasRod(star))
        {
            Data.RodTrips++;
            if (Data.RodTrips >= TackleCatalog.RodSureTrips || dice.NextDouble() < 0.01 + (0.004 * Data.RodTrips))
            {
                (Data.Rods ??= new()).Add(star.Id);
                rod = star.Id;
            }
        }

        return (found, rod);
    }
}

public sealed record NetDef(string Id, float Size, float Speed, float Quiet)
{
    public int Price { get; init; }

    public int StampPrice { get; init; }

    public string? Achievement { get; init; }

    public bool Found { get; init; }

    public float Rest { get; init; }

    public bool Pulls { get; init; }

    public bool Holds { get; init; }

    public bool Special => Pulls || Holds || Rest > 0;

    public string NameKey => "net." + Id;

    public string DescKey => "net." + Id + ".d";

    public string PerkKey => "net." + Id + ".p";
}

public static class NetCatalog
{
    public static readonly NetDef[] All =
    {
        new("basic", 0, 0, 0),
        new("bamboo", 0.06f, 0.08f, 0.05f) { Price = 250 },
        new("silk", 0.08f, 0.1f, 0.2f) { Price = 700 },
        new("flower", 0.16f, 0.12f, 0.15f) { Price = 1500 },
        new("ranger", 0.12f, 0.18f, 0.18f) { Achievement = "woods_100", Rest = 0.4f },
        new("pompom", 0.18f, 0.18f, 0.2f) { StampPrice = 40, Pulls = true },
        new("moon", 0.3f, 0.28f, 0.35f) { Found = true, Holds = true },
    };

    public static NetDef Basic => All[0];

    public static NetDef? Get(string? id) => All.FirstOrDefault(n => n.Id == id);

    public static NetDef? Of(string achievement) => All.FirstOrDefault(n => n.Achievement == achievement);
}

public sealed partial class WoodsSim
{
    public bool HasNet(NetDef n) => n == NetCatalog.Basic
        || (n.Achievement != null && sim.Profile.Achievements.ContainsKey(n.Achievement))
        || Data.Nets?.Contains(n.Id) == true;

    public NetDef Net => NetCatalog.Get(Data.Net) is { } n && HasNet(n) ? n : NetCatalog.Basic;

    public int NetCount => NetCatalog.All.Count(HasNet);

    public void UseNet(NetDef n)
    {
        if (!HasNet(n))
            return;
        Data.Net = n.Id;
        sim.Touch();
    }

    public ActionResult BuyNet(NetDef n)
    {
        if (HasNet(n) || (n.Price <= 0 && n.StampPrice <= 0))
            return ActionResult.Locked;
        if (sim.Profile.Nuts < n.Price)
            return ActionResult.NoNuts;
        if (sim.Profile.Stamps < n.StampPrice)
            return ActionResult.NoStamps;
        sim.Profile.Nuts -= n.Price;
        sim.Profile.Stamps -= n.StampPrice;
        sim.Profile.StampsSpent += n.StampPrice;
        (Data.Nets ??= new()).Add(n.Id);
        Data.Net = n.Id;
        sim.Touch();
        return ActionResult.Ok;
    }

    public string? FindNet(int placeLevel, double hours, bool won, Random dice)
    {
        var moon = NetCatalog.All.First(n => n.Found);
        if (!won || hours < 1 || placeLevel < TackleCatalog.RodPlaceLevel || HasNet(moon))
            return null;
        Data.NetTrips++;
        if (Data.NetTrips < TackleCatalog.RodSureTrips && dice.NextDouble() >= 0.01 + (0.004 * Data.NetTrips))
            return null;
        (Data.Nets ??= new()).Add(moon.Id);
        return moon.Id;
    }
}
