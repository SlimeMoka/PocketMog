using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Las salas del Museo Moguri.</summary>
public enum MuseumWing
{
    Fish,
    Bugs,
    Treasures,
    Crops,
}

/// <summary>Una pieza que se puede donar: su sala y su id en el catálogo que toque.</summary>
public readonly record struct Exhibit(MuseumWing Wing, string Id)
{
    /// <summary>Cómo se guarda en la partida.</summary>
    public string Key => Wing switch { MuseumWing.Fish => "fish:", MuseumWing.Bugs => "bug:", MuseumWing.Treasures => "tr:", _ => "crop:" } + Id;

    public string NameKey => Wing switch { MuseumWing.Fish => "fish.", MuseumWing.Bugs => "bug.", MuseumWing.Treasures => "adv.tr.", _ => "crop." } + Id;
}

/// <summary>Una colección del museo: al completarla se cobra una vez.</summary>
public sealed record MuseumSet(string Id, MuseumWing Wing, string? NameKey, Exhibit[] Pieces)
{
    public int Nuts => 40 + (Pieces.Length * (Wing is MuseumWing.Treasures ? 9 : 5));

    public int Stamps => 3;
}

public static class MuseumCatalog
{
    /// <summary>Vitrinas en cada colección de tesoros: van por orden de aventura, de cuatro en cuatro sitios.</summary>
    private const int PlacesPerSet = 4;

    public static readonly MuseumSet[] Sets = Make().ToArray();

    public static readonly int Total = Sets.Sum(s => s.Pieces.Length);

    private static readonly HashSet<string> All = Sets.SelectMany(s => s.Pieces).Select(p => p.Key).ToHashSet();

    /// <summary>Piezas donadas que celebra Relikupo con un regalo (son logros).</summary>
    public static readonly int[] Milestones = { 10, 30, 60, 100, 160, 230, 300 };

    private static IEnumerable<MuseumSet> Make()
    {
        foreach (var z in LakeCatalog.Zones)
            yield return new MuseumSet("fish_" + z.Id, MuseumWing.Fish, z.NameKey, LakeCatalog.InZone(z.Id).Select(f => new Exhibit(MuseumWing.Fish, f.Id)).ToArray());
        foreach (var z in WoodsCatalog.Zones)
            yield return new MuseumSet("bug_" + z.Id, MuseumWing.Bugs, z.NameKey, WoodsCatalog.Bugs.Where(b => b.Zone == z.Id).Select(b => new Exhibit(MuseumWing.Bugs, b.Id)).ToArray());

        var places = AdventureCatalog.Places.OrderBy(p => p.Level).Select(p => p.Id).Where(id => AdventureCatalog.Treasures.Any(t => t.Place == id)).ToList();
        for (var i = 0; i * PlacesPerSet < places.Count; i++)
        {
            var some = places.Skip(i * PlacesPerSet).Take(PlacesPerSet).ToList();
            yield return new MuseumSet("tr_" + i, MuseumWing.Treasures, null, some.SelectMany(p => AdventureCatalog.Treasures.Where(t => t.Place == p)).Select(t => new Exhibit(MuseumWing.Treasures, t.Id)).ToArray());
        }

        var crops = GardenCatalog.Crops.Where(c => !c.GivesNuts).ToList();
        foreach (var (id, some) in new[]
        {
            ("crop_early", crops.Where(c => !c.Rare && c.Season == null && c.Level <= 4)),
            ("crop_late", crops.Where(c => !c.Rare && c.Season == null && c.Level > 4)),
            ("crop_season", crops.Where(c => c.Season != null)),
            ("crop_rare", crops.Where(c => c.Rare)),
        })
            yield return new MuseumSet(id, MuseumWing.Crops, null, some.Select(c => new Exhibit(MuseumWing.Crops, c.Id)).ToArray());
    }

    public static MuseumSet? Set(string id) => Sets.FirstOrDefault(s => s.Id == id);

    public static IEnumerable<MuseumSet> InWing(MuseumWing wing) => Sets.Where(s => s.Wing == wing);

    public static bool Has(string key) => All.Contains(key);
}

public sealed partial class TownSim
{
    public bool Donated(Exhibit e) => Data.Donated.Contains(e.Key);

    /// <summary>Tiene la placa de honor: el ejemplar donado era de platino.</summary>
    public bool Honored(Exhibit e) => Data.Honor.Contains(e.Key);

    public int DonatedIn(MuseumSet s) => s.Pieces.Count(Donated);

    public int DonatedIn(MuseumWing wing) => MuseumCatalog.InWing(wing).Sum(DonatedIn);

    /// <summary>
    /// De dónde saldría el ejemplar para donar (nulo si no hay). Si hay uno de platino, ese: los guarda para el museo; si no, el peor.
    /// </summary>
    private (Dictionary<string, int> From, string Key, bool Platinum)? Source(Exhibit e)
    {
        switch (e.Wing)
        {
            case MuseumWing.Fish:
            case MuseumWing.Bugs:
            {
                var from = e.Wing == MuseumWing.Fish ? sim.Lake.Data.Bag : sim.Woods.Data.Box;
                foreach (var q in new[] { FishQuality.Platinum, FishQuality.Bronze, FishQuality.Silver, FishQuality.Gold })
                {
                    var key = LakeCatalog.BagKey(e.Id, q);
                    if (from.GetValueOrDefault(key) > 0)
                        return (from, key, q == FishQuality.Platinum);
                }

                return null;
            }

            case MuseumWing.Treasures:
                return sim.Adventure.Data.Treasures.GetValueOrDefault(e.Id) > 0 ? (sim.Adventure.Data.Treasures, e.Id, false) : null;
            default:
            {
                var basket = sim.Garden.Data.Basket;
                var key = basket.Where(b => b.Value > 0 && GardenCatalog.ParseKey(b.Key).Crop == e.Id).OrderBy(b => (int)GardenCatalog.ParseKey(b.Key).Quality).Select(b => b.Key).FirstOrDefault();
                return key == null ? null : (basket, key, false);
            }
        }
    }

    /// <summary>Se puede donar ahora: hay un ejemplar y falta en el museo (o falta su placa y hay uno de platino).</summary>
    public bool CanDonate(Exhibit e) => Source(e) is { } s && (!Donated(e) || (s.Platinum && !Honored(e)));

    /// <summary>Todo lo que se puede donar ahora mismo.</summary>
    public List<Exhibit> Donations() => MuseumCatalog.Sets.SelectMany(s => s.Pieces).Where(CanDonate).ToList();

    public int DonationCount(MuseumWing? wing = null) => MuseumCatalog.Sets.Where(s => wing == null || s.Wing == wing).SelectMany(s => s.Pieces).Count(CanDonate);

    /// <summary>Dona un ejemplar al museo.</summary>
    public bool Donate(Exhibit e)
    {
        if (!CanDonate(e) || Source(e) is not { } s)
            return false;
        if (--s.From[s.Key] <= 0)
            s.From.Remove(s.Key);
        var before = Data.Donated.Count;
        var isNew = Data.Donated.Add(e.Key);
        if (s.Platinum)
            Data.Honor.Add(e.Key);
        if (isNew)
        {
            if (MuseumCatalog.Milestones.Contains(Data.Donated.Count) && Data.Donated.Count > before)
                Tell(new TownNews("museum_gift", "relikupo", Amount: Data.Donated.Count));
            foreach (var set in MuseumCatalog.Sets.Where(x => x.Pieces.Contains(e) && !Data.Sets.Contains(x.Id) && x.Pieces.All(Donated)))
            {
                Data.Sets.Add(set.Id);
                Pay(set.Nuts, set.Stamps);
                Tell(new TownNews("set", "relikupo", set.Nuts, set.Stamps, 0, set.Id));
            }

            AddCraftBond("relikupo", 2);
        }

        sim.Touch();
        return true;
    }
}
