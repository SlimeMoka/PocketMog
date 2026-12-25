using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public sealed record FertilizerDef(string Id, int Price, float Speed, float Quality, uint Sack)
{
    public float Thirst { get; init; } = 1;

    public float Risk { get; init; } = 1;

    public float Bounty { get; init; }

    public string NameKey => "fert." + Id;

    public string DescKey => "fert." + Id + ".desc";
}

public static class FertilizerCatalog
{
    public static readonly FertilizerDef[] All =
    {
        new("basic", GardenCatalog.FertilizerPrice, 0.25f, 0.2f, 0x785F46),
        new("dew", 30, 0.15f, 0.2f, 0x5B9BD0) { Thirst = 0.5f },
        new("guard", 40, 0.15f, 0.2f, 0x5F9E58) { Risk = 0.15f },
        new("turbo", 55, 0.6f, 0.1f, 0xD9803C),
        new("golden", 80, 0.25f, 0.4f, 0xDDB040) { Bounty = 0.35f },
    };

    public static FertilizerDef Basic => All[0];

    public static FertilizerDef? Get(string? id) => All.FirstOrDefault(f => f.Id == id);

    public static FertilizerDef? On(PlotData p) => p is { Fertilized: true, Empty: false } ? Get(p.Feed) ?? Basic : null;
}

public sealed partial class GardenSim
{
    public int FertilizerCount(FertilizerDef f) => f == FertilizerCatalog.Basic ? Data.Fertilizer : Data.Feeds?.GetValueOrDefault(f.Id) ?? 0;

    public int FertilizerTotal => FertilizerCatalog.All.Sum(FertilizerCount);

    private void AddFertilizer(FertilizerDef f, int units)
    {
        if (f == FertilizerCatalog.Basic)
        {
            Data.Fertilizer += units;
            return;
        }

        Data.Feeds ??= new();
        Data.Feeds[f.Id] = Math.Max(0, Data.Feeds.GetValueOrDefault(f.Id) + units);
    }

    public GardenResult BuyFertilizer(FertilizerDef f, int units)
    {
        var cost = f.Price * units;
        if (sim.Profile.Nuts < cost)
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= cost;
        AddFertilizer(f, units);
        sim.Touch();
        return GardenResult.Ok;
    }
}
