using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Una colmena del huerto: las horas que llevan las abejas con el tarro de ahora y los tarros listos.</summary>
public sealed class HiveData
{
    public float Hours { get; set; }

    public int Ready { get; set; }
}

/// <summary>Las colmenas: hasta tres, cada una con su precio y el nivel de huerto que pide.</summary>
public static class HiveCatalog
{
    public const int Max = 3;

    /// <summary>La miel, en la cesta como una cosecha más (no se planta ni sale en las listas de semillas).</summary>
    public const string Honey = "honey";

    /// <summary>Horas que tarda una colmena en llenar un tarro, sin árboles cerca.</summary>
    public const float Hours = 8;

    /// <summary>Tarros que guarda cada colmena antes de pararse.</summary>
    public const int Cap = 3;

    /// <summary>Lo que aligera cada árbol crecido: las abejas tienen las flores al lado.</summary>
    public const float PerTree = 0.08f;

    private static readonly int[] Prices = { 350, 900, 1800 };
    private static readonly int[] Levels = { 2, 5, 8 };

    public static int Price(int index) => Prices[Math.Clamp(index, 0, Max - 1)];

    /// <summary>Nivel de huerto que pide la colmena <paramref name="index"/> (desde 0).</summary>
    public static int Level(int index) => Levels[Math.Clamp(index, 0, Max - 1)];
}

public sealed partial class GardenData
{
    /// <summary>Las colmenas compradas.</summary>
    public List<HiveData> Hives { get; set; } = new();

    /// <summary>Tarros de miel recogidos en total.</summary>
    public int HoneyCollected { get; set; }

    /// <summary>
    /// Adornos de más: los que se han puesto cuando su hueco ya estaba ocupado. En <see cref="Decor"/> hay uno por hueco,
    /// como siempre; estos van sueltos por el prado.
    /// </summary>
    public List<string> Extra { get; set; } = new();
}

public sealed partial class GardenSim
{
    // ---------------- Colmenas ----------------

    public List<HiveData> Hives => Data.Hives ??= new();

    /// <summary>Lo deprisa que trabajan las abejas: un 8 % más por cada árbol frutal ya crecido.</summary>
    public float BeeSpeed => 1 + (HiveCatalog.PerTree * GrownTrees);

    /// <summary>Árboles frutales que ya han crecido del todo.</summary>
    public int GrownTrees => Enumerable.Range(0, Orchard.Count).Count(TreeGrown);

    /// <summary>Tarros listos entre todas las colmenas.</summary>
    public int HoneyReady => Hives.Sum(h => h.Ready);

    /// <summary>Horas que faltan para el siguiente tarro de esa colmena (0: está llena).</summary>
    public float HoneyLeft(int index)
        => Hives[index].Ready >= HiveCatalog.Cap ? 0 : Math.Max(0, HiveCatalog.Hours - Hives[index].Hours) / BeeSpeed;

    /// <summary>Compra la siguiente colmena.</summary>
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

    /// <summary>Las abejas trabajan solas, también con el juego cerrado. Con la colmena llena, descansan.</summary>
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

    /// <summary>
    /// Recoge la miel de una colmena (no cansa) y la guarda en la cesta. Con árboles crecidos sale más a menudo de plata o de oro.
    /// Devuelve los tarros de cada calidad.
    /// </summary>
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

    // ---------------- Los prados ----------------

    /// <summary>Lo que mide el prado de cada lado del huerto (unidades de la escena).</summary>
    public const float MeadowWidth = 340;

    /// <summary>Sitios libres donde van cayendo los adornos de más (fracción guardada y alto).</summary>
    private static readonly System.Numerics.Vector2[] ExtraSpots =
    {
        new(1.2f, 0.91f), new(1.48f, 0.88f), new(1.76f, 0.92f), new(1.5f, 0.64f), new(1.02f, 0.65f), new(1.93f, 0.85f), new(1.97f, 0.65f), new(1.34f, 0.97f),
        new(-0.08f, 0.93f), new(-0.5f, 0.63f), new(-0.93f, 0.9f), new(-0.97f, 0.65f), new(-0.02f, 0.64f), new(1.62f, 0.98f), new(-0.64f, 0.98f), new(1.06f, 0.99f),
    };

    /// <summary>Deja un adorno de más en el primer sitio libre de los prados.</summary>
    private void DropExtra(string id)
    {
        var taken = Data.Moved.Where(m => m.Key != id && (IsPlaced(m.Key) || m.Key == "picnic" || m.Key.StartsWith("hive", StringComparison.Ordinal) || m.Key.StartsWith("orchard", StringComparison.Ordinal))).Select(m => m.Value).ToList();
        var spot = ExtraSpots.FirstOrDefault(p => !taken.Any(q => Math.Abs(q.X - p.X) < 0.11f && Math.Abs(q.Y - p.Y) < 0.12f), ExtraSpots[Data.Extra.Count % ExtraSpots.Length]);
        Data.Moved[id] = new FurniturePos { X = spot.X, Y = spot.Y };
    }

    /// <summary>Todo a su sitio de siempre.</summary>
    public void ResetPlaces()
    {
        Data.Moved.Clear();
        foreach (var id in Data.Extra ??= new())
            DropExtra(id);
        sim.Touch();
    }

    // ---------------- Huecos de árbol ----------------

    /// <summary>Huecos de árbol abiertos con el nivel de huerto de ahora.</summary>
    public int OpenTrees => GardenCatalog.TreesFor(Level);

    // ---------------- Adornos de más ----------------

    /// <summary>Adornos sueltos de más que caben en el huerto.</summary>
    public const int MaxExtra = 16;

    /// <summary>Todos los adornos puestos: el de cada hueco y los de más.</summary>
    public IEnumerable<string> PlacedDecor => Data.Decor.Values.Concat(Data.Extra ??= new());

    /// <summary>Si ese adorno está puesto en el huerto.</summary>
    public bool IsPlaced(string id) => Data.Decor.ContainsValue(id) || (Data.Extra?.Contains(id) ?? false);

    /// <summary>De estos se pueden poner varios a la vez (la valla, el camino, las luces y la abonera, de uno en uno).</summary>
    public static bool Stackable(GardenSlot slot) => slot is GardenSlot.Left or GardenSlot.Right or GardenSlot.Scarecrow or GardenSlot.Corner or GardenSlot.Pots;
}
