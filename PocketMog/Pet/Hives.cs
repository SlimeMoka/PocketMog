using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public sealed class HiveData
{
    public float Hours { get; set; }

    public int Ready { get; set; }
}

public static class HiveCatalog
{
    public const int Max = 3;

    public const string Honey = "honey";

    public const float Hours = 8;

    public const int Cap = 3;

    public const float PerTree = 0.08f;

    private static readonly int[] Prices = { 350, 900, 1800 };
    private static readonly int[] Levels = { 2, 5, 8 };

    public static int Price(int index) => Prices[Limit.Clamp(index, 0, Max - 1)];

    public static int Level(int index) => Levels[Limit.Clamp(index, 0, Max - 1)];
}

public sealed partial class GardenData
{
    public List<HiveData> Hives { get; set; } = new();

    public int HoneyCollected { get; set; }

    public List<string> Extra { get; set; } = new();
}

public sealed partial class GardenSim
{
    public List<HiveData> Hives => Data.Hives ??= new();

    public float BeeSpeed => 1 + (HiveCatalog.PerTree * GrownTrees);

    public int GrownTrees => Enumerable.Range(0, Orchard.Count).Count(TreeGrown);

    public int HoneyReady => Hives.Sum(h => h.Ready);

    public float HoneyLeft(int index)
        => Hives[index].Ready >= HiveCatalog.Cap ? 0 : Math.Max(0, HiveCatalog.Hours - Hives[index].Hours) / BeeSpeed;

    public GardenResult BuyHive()
    {
        var n = Hives.Count;
        if (n >= HiveCatalog.Max)
            return GardenResult.Nothing;
        if (Level < HiveCatalog.Level(n))
            return GardenResult.Locked;
        if (sim.Profile.Nuts < HiveCatalog.Price(n))
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= HiveCatalog.Price(n);
        Hives.Add(new HiveData());
        FarmXp(3);
        Event?.Invoke(new GardenEvent(GardenEventKind.HiveBought, -1, Amount: n + 1));
        sim.Touch();
        return GardenResult.Ok;
    }

    private void MakeHoney(float hours)
    {
        var made = false;
        foreach (var h in Hives)
        {
            if (h.Ready >= HiveCatalog.Cap)
            {
                h.Hours = 0;
                continue;
            }

            h.Hours += hours * BeeSpeed;
            while (h.Hours >= HiveCatalog.Hours && h.Ready < HiveCatalog.Cap)
            {
                h.Hours -= HiveCatalog.Hours;
                h.Ready++;
                made = true;
            }
        }

        if (!made)
            return;
        Event?.Invoke(new GardenEvent(GardenEventKind.HoneyReady, -1, HiveCatalog.Honey, Amount: HoneyReady));
        sim.Touch();
    }

    public Dictionary<CropQuality, int> CollectHoney(int index)
    {
        var got = new Dictionary<CropQuality, int>();
        if (index < 0 || index >= Hives.Count || Hives[index].Ready <= 0)
            return got;
        var h = Hives[index];
        var boost = (GrownTrees * 0.015) + DecorBonus(d => d.QualityBoost);
        for (var i = 0; i < h.Ready; i++)
        {
            var roll = rng.NextDouble();
            var q = roll < 0.05 + boost ? CropQuality.Gold : roll < 0.2 + (boost * 2) ? CropQuality.Silver : CropQuality.Normal;
            var key = GardenCatalog.BasketKey(HiveCatalog.Honey, q);
            Data.Basket[key] = BasketCount(key) + 1;
            got[q] = got.GetValueOrDefault(q) + 1;
        }

        Data.HoneyCollected += h.Ready;
        FarmXp(h.Ready);
        var all = h.Ready;
        h.Ready = 0;
        Event?.Invoke(new GardenEvent(GardenEventKind.HoneyCollected, -1, HiveCatalog.Honey, got.Keys.Max(), all));
        sim.Touch();
        return got;
    }

    public const float MeadowWidth = 340;

    private static readonly System.Numerics.Vector2[] ExtraSpots =
    {
        new(1.2f, 0.91f), new(1.48f, 0.88f), new(1.76f, 0.92f), new(1.5f, 0.64f), new(1.02f, 0.65f), new(1.93f, 0.85f), new(1.97f, 0.65f), new(1.34f, 0.97f),
        new(-0.08f, 0.93f), new(-0.5f, 0.63f), new(-0.93f, 0.9f), new(-0.97f, 0.65f), new(-0.02f, 0.64f), new(1.62f, 0.98f), new(-0.64f, 0.98f), new(1.06f, 0.99f),
    };

    private void DropExtra(string id)
    {
        var taken = Data.Moved.Where(m => m.Key != id && (IsPlaced(m.Key) || m.Key == "picnic" || m.Key.StartsWith("hive", StringComparison.Ordinal) || m.Key.StartsWith("orchard", StringComparison.Ordinal))).Select(m => m.Value).ToList();
        var spot = ExtraSpots.FirstOrDefault(p => !taken.Any(q => Math.Abs(q.X - p.X) < 0.11f && Math.Abs(q.Y - p.Y) < 0.12f), ExtraSpots[Data.Extra.Count % ExtraSpots.Length]);
        Data.Moved[id] = new FurniturePos { X = spot.X, Y = spot.Y };
    }

    public void ResetPlaces()
    {
        Data.Moved.Clear();
        foreach (var id in Data.Extra ??= new())
            DropExtra(id);
        sim.Touch();
    }

    public int OpenTrees => GardenCatalog.TreesFor(Level);

    public const int MaxExtra = 16;

    public IEnumerable<string> PlacedDecor => Data.Decor.Values.Concat(Data.Extra ??= new());

    public bool IsPlaced(string id) => Data.Decor.ContainsValue(id) || (Data.Extra?.Contains(id) ?? false);

    public static bool Stackable(GardenSlot slot) => slot is GardenSlot.Left or GardenSlot.Right or GardenSlot.Scarecrow or GardenSlot.Corner or GardenSlot.Pots;
}
