using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public sealed class CaseClue
{
    public string Kind { get; set; } = string.Empty;

    public string Says { get; set; } = string.Empty;

    public string? Place { get; set; }

    public TownPoint? Spot { get; set; }

    public bool Night { get; set; }

    public string? Witness { get; set; }

    public bool Found { get; set; }
}

public sealed class TownCase
{
    public int Theme { get; set; }

    public string Culprit { get; set; } = string.Empty;

    public bool Active { get; set; }

    public List<CaseClue> Clues { get; set; } = new();

    public List<string> Accused { get; set; } = new();

    public List<string> Crossed { get; set; } = new();
}

public sealed record CaseTheme(string Victim, string PlaceA, string PlaceB);

public readonly record struct CaseTraits(bool Big, bool Early, bool Crumbs)
{
    public string Say(string kind) => kind switch
    {
        "paw" => Big ? "big" : "small",
        "hour" => Early ? "early" : "late",
        _ => Crumbs ? "crumbs" : "paper",
    };
}

public static class CaseCatalog
{
    public const int HeartsNeeded = 3;

    public const int Rest = 2;

    public static readonly string[] Kinds = { "paw", "trace", "hour" };

    public static readonly CaseTheme[] Themes =
    {
        new("pukla", "kitchen", "house_pukla"),
        new("moppo", "hall", "theatre"),
        new("relikupo", "museum", "house_relikupo"),
        new("pomkin", "post", "house_pomkin"),
        new("kupalo", "house_kupalo", "lake"),
        new("momimo", "theatre", "house_momimo"),
    };

    private static readonly Dictionary<string, CaseTraits> Known = new()
    {
        ["pukla"] = new(false, true, true),
        ["mogtaro"] = new(true, false, true),
        ["kupalo"] = new(false, false, false),
        ["momimo"] = new(false, false, true),
        ["pomkin"] = new(false, true, false),
        ["moppo"] = new(true, false, false),
        ["mogferro"] = new(true, true, true),
        ["relikupo"] = new(true, true, false),
    };

    public static CaseTraits Traits(string neighbor) => Known[neighbor];

    public static (int Nuts, int Stamps) Pay(int wrong) => wrong switch { 0 => (100, 3), 1 => (70, 2), _ => (40, 1) };
}

public sealed partial class TownSim
{
    private static int DayNumber(string day) => (int)(DateTime.ParseExact(day, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) - new DateTime(2026, 1, 1)).TotalDays;

    private void EnsureCase()
    {
        var d = Data;
        d.CaseNext = Math.Min(d.CaseNext, DayNumber(DailyCatalog.GameDay(sim.Now)) + CaseCatalog.Rest);
        if (d.Case != null || DayNumber(DailyCatalog.GameDay(sim.Now)) < d.CaseNext || OrderCatalog.Neighbors.Sum(n => Hearts(n.Id)) < CaseCatalog.HeartsNeeded)
            return;
        d.Case = NewCase(d.Cases % CaseCatalog.Themes.Length, rng);
        sim.Touch();
    }

    private TownCase NewCase(int theme, Random r)
    {
        var def = CaseCatalog.Themes[theme];
        var others = OrderCatalog.Neighbors.Select(n => n.Id).Where(id => id != def.Victim).OrderBy(_ => r.Next()).ToList();
        var culprit = others[0];
        var traits = CaseCatalog.Traits(culprit);

        var kinds = CaseCatalog.Kinds.OrderBy(k => k == "hour" ? 1 : 0).ThenBy(_ => r.Next()).ToArray();
        var rumor = r.Next(3) == 0 ? culprit : others[3 + r.Next(3)];
        return new TownCase
        {
            Theme = theme,
            Culprit = culprit,
            Clues = new List<CaseClue>
            {
                new() { Kind = kinds[0], Says = traits.Say(kinds[0]), Place = def.PlaceA },
                new() { Kind = kinds[1], Says = traits.Say(kinds[1]), Place = def.PlaceB, Night = true },
                new() { Kind = kinds[2], Says = traits.Say(kinds[2]), Witness = others[1] },
                new() { Kind = "rumor", Says = rumor, Witness = others[2] },
            },
        };
    }

    public string? CaseVictim => Data.Case is { } c ? CaseCatalog.Themes[c.Theme].Victim : null;

    public IEnumerable<string> Suspects => OrderCatalog.Neighbors.Select(n => n.Id).Where(id => id != CaseVictim);

    public void AcceptCase()
    {
        if (Data.Case is not { Active: false } c)
            return;
        c.Active = true;
        foreach (var clue in c.Clues.Where(x => x.Place != null))
            clue.Spot = PlaceSpot(clue.Place!, -1);
        sim.Touch();
    }

    public CaseClue? WitnessOf(string neighbor) => Data.Case is { Active: true } c ? c.Clues.FirstOrDefault(x => x.Witness == neighbor && !x.Found) : null;

    public void FindClue(CaseClue clue)
    {
        clue.Found = true;
        sim.Touch();
    }

    public bool CaseReady => Data.Case is { Active: true } c && c.Clues.All(x => x.Found);

    public void Cross(string neighbor)
    {
        if (Data.Case is not { Active: true } c)
            return;
        if (!c.Crossed.Remove(neighbor))
            c.Crossed.Add(neighbor);
        sim.Touch();
    }

    public bool Accuse(string neighbor)
    {
        if (Data.Case is not { Active: true } c)
            return false;
        if (neighbor != c.Culprit)
        {
            if (!c.Accused.Contains(neighbor))
                c.Accused.Add(neighbor);
            if (!c.Crossed.Contains(neighbor))
                c.Crossed.Add(neighbor);
            sim.Touch();
            return false;
        }

        var d = Data;
        var victim = CaseVictim!;
        var (nuts, stamps) = CaseCatalog.Pay(c.Accused.Count);
        d.Case = null;
        d.Cases++;
        d.CaseNext = DayNumber(DailyCatalog.GameDay(sim.Now)) + CaseCatalog.Rest;
        Pay(nuts, stamps);
        Tell(new TownNews("case", victim, nuts, stamps, d.Cases));
        AddBond(victim, 20);
        AddBond(neighbor, 10);
        return true;
    }
}
