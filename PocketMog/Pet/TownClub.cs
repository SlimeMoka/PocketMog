using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

public sealed record ClubTreasure(string Id, int Goal)
{
    public string NameKey => "club.t." + Id;

    public string HowKey => "club.h." + Id;
}

public sealed partial class TownSim
{
    public const int DigsPerDay = 4;
    public const int FluffsPerDay = 3;

    public const int CastleTop = 6;
    public const int CastleShells = 3;

    public const int EchoTexts = 12;

    public static readonly string[] OutdoorGames = { "surf", "kites", "climb", "stars" };

    public static readonly ClubTreasure[] Treasures =
    {
        new("jar", 10), new("flag", CastleTop), new("board", 2), new("fluff", 15), new("horn", 5),
        new("kite", 2), new("acorn", 2), new("chart", 4), new("globe", 12), new("cup", 12),
    };

    public int ClubProgress(ClubTreasure c)
    {
        var d = Data;
        return Math.Min(c.Goal, c.Id switch
        {
            "jar" => d.DugTotal,
            "flag" => d.Castle,
            "board" => OutStars("surf"),
            "fluff" => d.FluffTotal,
            "horn" => d.Echoes,
            "kite" => OutStars("kites"),
            "acorn" => OutStars("climb"),
            "chart" or "globe" => d.Sky.Count,
            _ => OutdoorGames.Sum(OutStars),
        });
    }

    public bool InClub(string treasure) => Data.Club.Contains(treasure);

    public int ClubCount => Data.Club.Count;

    public ClubTreasure? ClubNext => Treasures.Where(c => !InClub(c.Id)).OrderByDescending(c => ClubProgress(c) / (float)c.Goal).FirstOrDefault();

    public bool OutdoorOpen(string game) => Has(game == "surf" ? "bridge" : "stairs");

    public int OutStars(string game) => Data.OutStars.GetValueOrDefault(game);

    private void CheckClub()
    {
        foreach (var c in Treasures)
        {
            if (InClub(c.Id) || ClubProgress(c) < c.Goal)
                continue;
            Data.Club.Add(c.Id);
            Pay(15, 1);
            Tell(new TownNews("club", null, 15, 1, 0, c.Id));
            sim.Touch();
        }
    }

    private void EnsureOutdoors()
    {
        var d = Data;
        if (d.OutDay != d.Day)
        {
            d.OutDay = d.Day;
            d.Digs.Clear();
            d.Fluffs.Clear();
        }

        if (d.Digs.Count == 0 && Has("bridge"))
            Sow(d.Digs, "beach", DigsPerDay, 0x5EA);
        if (d.Fluffs.Count == 0 && Has("stairs"))
            Sow(d.Fluffs, "hill", FluffsPerDay, 0xF1);
    }

    private void Sow(List<TownPoint> spots, string zone, int count, int salt)
    {
        var r = DayRandom(salt);
        var taken = Taken();
        for (var i = 0; i < count; i++)
        {
            var at = TownMap.RandomSpot(r, Data.Works, taken, zone, 78);
            taken.Add(at);
            spots.Add(new TownPoint { X = at.X, Y = at.Y });
        }

        sim.Touch();
    }

    public string? Dig(int index)
    {
        EnsureDay();
        var d = Data;
        if (index < 0 || index >= d.Digs.Count || d.Digs[index].Done)
            return null;
        d.Digs[index].Done = true;
        d.DugTotal++;
        var roll = rng.NextDouble();
        var (what, count) = roll < 0.5 ? ("shell", 2) : roll < 0.75 ? ("nuts", 3) : roll < 0.84 ? ("stone", 1) : roll < 0.9 ? ("feather", 1) : roll < 0.97 ? ("chest", 10) : ("stamp", 1);
        switch (what)
        {
            case "nuts" or "chest":
                Pay(count, 0);
                break;
            case "stamp":
                Pay(0, count);
                break;
            default:
                d.Pocket[what] = d.Pocket.GetValueOrDefault(what) + count;
                break;
        }

        CheckClub();
        sim.Touch();
        return what;
    }

    public bool Blow(int index)
    {
        EnsureDay();
        var d = Data;
        if (index < 0 || index >= d.Fluffs.Count || d.Fluffs[index].Done)
            return false;
        d.Fluffs[index].Done = true;
        d.FluffTotal++;
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 2);
        if (d.Fluffs.All(f => f.Done))
        {
            Pay(4, 0);
            Tell(new TownNews("fluff", null, 4));
        }

        CheckClub();
        sim.Touch();
        return true;
    }

    public bool BuildCastle()
    {
        EnsureDay();
        var d = Data;
        if (!Has("bridge") || d.Castle >= CastleTop || d.Pocket.GetValueOrDefault("shell") < CastleShells)
            return false;
        d.Pocket["shell"] -= CastleShells;
        d.Castle++;
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 3);
        CheckClub();
        sim.Touch();
        return true;
    }

    public (int Text, bool First) Shout()
    {
        EnsureDay();
        var first = Data.DoneToday.Add("echo");
        if (first)
        {
            Data.Echoes++;
            sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 3);
            CheckClub();
            sim.Touch();
        }

        return (((Data.Echoes - 1) + (first ? 0 : rng.Next(1, EchoTexts))) % EchoTexts, first);
    }

    public void OutdoorPlayed(string game, int stars)
    {
        if (!OutdoorGames.Contains(game))
            return;
        Data.OutGames++;
        Data.OutStars[game] = Math.Max(OutStars(game), Math.Clamp(stars, 0, 3));
        CheckClub();
        sim.Touch();
    }

    public bool FoundSky(string id)
    {
        if (SkyCatalog.Get(id) == null || !Data.Sky.Add(id))
            return false;
        Pay(5, 0);
        Tell(new TownNews("sky", null, 5, 0, Data.Sky.Count, id));
        CheckClub();
        sim.Touch();
        return true;
    }
}
