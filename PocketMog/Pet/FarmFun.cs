using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public readonly record struct FarmTask(string Id, int Goal)
{
    public string NameKey => "farm.task." + Id;
}

public sealed partial class FarmSim
{
    public const int CrankPulls = 3;

    public bool Crank()
    {
        if (Drives)
            return true;
        Data.Cranks++;
        if (Data.Cranks < CrankPulls)
        {
            sim.Touch();
            return false;
        }

        foreach (var part in new[] { "engine", "wheels", "plow" })
            Data.Tractor[part] = Math.Max(1, Part(part));
        Learn(10);
        News.Enqueue(new FarmNews("starts"));
        CheckSkins();
        sim.Touch();
        return true;
    }

    public int StockForTractor()
    {
        var jobs = FarmCatalog.Parts.SelectMany(p => Enumerable.Range(Part(p), FarmCatalog.MaxPart - Part(p)).Select(l => FarmCatalog.Job(p, l)!)).ToList();
        foreach (var need in jobs.SelectMany(j => j.Needs).GroupBy(n => n.Piece))
            Data.Pieces[need.Key] = Math.Max(Data.Pieces.GetValueOrDefault(need.Key), need.Sum(n => n.Count));
        Data.Apples = Math.Max(Data.Apples, 10);
        return Math.Max(0, jobs.Sum(j => j.Nuts) - sim.Profile.Nuts);
    }

    private void NewDay()
    {
        var d = Data;
        d.Shaken.Clear();
        d.Foraged.Clear();
        d.Did.Clear();
        d.TasksToday.Clear();
        d.TaskSwap = null;
        d.MillDone = d.HayDone = d.DogDone = d.SkipDone = false;
    }

    public static readonly string[] GameIds = { "herd", "truffle", "race" };

    public FarmTask[] Tasks
    {
        get
        {
            var seed = 17;
            foreach (var ch in Data.Day ?? string.Empty)
                seed = unchecked((seed * 31) + ch);
            seed &= 0x7FFFFFFF;
            var land = (Data.TaskSwap ?? LandTasks[seed % LandTasks.Length]) switch
            {
                "tiles" => new FarmTask("tiles", LandGoal("tiles", 14)),
                "drive" => new FarmTask("drive", LandGoal("drive", 10)),
                "apples" => new FarmTask("apples", 3),
                "forage" => new FarmTask("forage", 4),
                _ => new FarmTask("skip", 3),
            };
            var beasts = Data.TaskBeasts == 0 || Data.Animals.Count == 0
                ? new FarmTask("dog", 1)
                : (seed / 5 % 4) switch
                {
                    0 => new FarmTask("pet", Math.Min(3, Data.TaskBeasts)),
                    1 => new FarmTask("treat", Math.Min(2, Data.TaskBeasts)),
                    2 => new FarmTask("care", 1),
                    _ => new FarmTask("dog", 1),
                };
            return new[] { land, beasts, new FarmTask(GameIds[seed / 23 % GameIds.Length], 1) };
        }
    }

    private static readonly string[] LandTasks = { "tiles", "drive", "apples", "forage", "skip" };

    private const int LeastTiles = 5;

    private int LandGoal(string id, int full) => Data.TasksToday.Contains(id) ? full : Limit.Clamp(Data.Did.GetValueOrDefault(id) + TilesToDo(id == "drive"), 1, full);

    private int TilesToDo(bool driving)
    {
        int Can(FarmTool tool) => !driving || Width(tool) > 0 ? 1 : 0;
        var (water, sow, plow, reap) = (Can(FarmTool.Water), Can(FarmTool.Sow), Can(FarmTool.Plow), Can(FarmTool.Harvest));
        return Data.Field.Sum(t => t.Ground switch
        {
            FarmGround.Rest => plow + sow + water,
            FarmGround.Plowed => sow + water,
            _ => Ripe(t) ? reap + plow + sow + water : t.Wet ? 0 : water,
        });
    }

    private void CheckLand()
    {
        var land = Tasks[0];
        if (land.Id is not ("tiles" or "drive") || TaskDone(land))
            return;
        if (Data.Did.GetValueOrDefault(land.Id) > 0)
        {
            Settle(land.Id);
            return;
        }

        if (TilesToDo(land.Id == "drive") >= LeastTiles)
            return;
        Data.TaskSwap = TreesLeft >= 3 && Data.Did.GetValueOrDefault("apples") == 0 ? "apples" : "skip";
        Settle(Data.TaskSwap);
        sim.Touch();
    }

    public int Progress(FarmTask task) => TaskDone(task) ? task.Goal : Math.Min(task.Goal, Data.Did.GetValueOrDefault(task.Id));

    public bool TaskDone(FarmTask task) => Data.TasksToday.Contains(task.Id);

    public const int TaskNuts = 8, TaskXp = 8, TaskApples = 1;

    private void Did(string what, int n = 1)
    {
        var d = Data;
        d.Did[what] = d.Did.GetValueOrDefault(what) + n;
        Settle(what);
    }

    private void Reached(string what, int best)
    {
        Data.Did[what] = Math.Max(best, Data.Did.GetValueOrDefault(what));
        Settle(what);
    }

    private void Settle(string what)
    {
        var d = Data;
        foreach (var task in Tasks)
        {
            if (task.Id != what || TaskDone(task) || d.Did.GetValueOrDefault(what) < task.Goal)
                continue;
            d.TasksToday.Add(task.Id);
            d.TasksDone++;
            d.Apples += TaskApples;
            sim.AddNuts(TaskNuts, quiet: true);
            News.Enqueue(new FarmNews("task", task.Id, TaskNuts));
            Learn(TaskXp);
            if (d.TasksToday.Count == 3)
            {
                var piece = FarmCatalog.Pieces[rng.Next(4)].Id;
                d.Pieces[piece] = d.Pieces.GetValueOrDefault(piece) + 1;
                d.PiecesFound++;
                News.Enqueue(new FarmNews("tasks", piece));
            }

            sim.Touch();
        }
    }

    public void Played(string game)
    {
        if (!Data.Open || !GameIds.Contains(game))
            return;
        Data.GamesPlayed++;
        Did(game);
        sim.Touch();
    }

    public bool TreatedToday(FarmAnimal a) => a.Treated == Data.Day;

    public bool Treat(FarmAnimal a)
    {
        if (Data.Apples <= 0)
            return false;
        Data.Apples--;
        if (!TreatedToday(a))
        {
            a.Treated = Data.Day;
            a.Love = Math.Min(100, a.Love + 3);
            Did("treat");
        }

        sim.Touch();
        return true;
    }

    private void Cared(FarmAnimal a)
    {
        if (!PettedToday(a) || !BrushedToday(a))
            return;
        Data.Cares++;
        Did("care");
    }

    public bool Shaken(int tree) => Data.Shaken.Contains(tree);

    public (int Apples, int Nuts)? Shake(int tree)
    {
        if (!Data.Shaken.Add(tree))
            return null;
        var apples = rng.NextDouble() < 0.25 ? 2 : 1;
        var nuts = rng.NextDouble() < 0.2 ? 1 : 0;
        Data.Apples += apples;
        Data.ApplesTotal += apples;
        if (nuts > 0)
            sim.AddNuts(nuts, quiet: true);
        Did("apples", apples);
        sim.Touch();
        return (apples, nuts);
    }

    public const int ForagePerDay = 6;

    public (int Id, string Kind, System.Numerics.Vector2 At)[] Forage
    {
        get
        {
            var day = Data.Day ?? string.Empty;
            if (forage != null && forageDay == day)
                return forage;
            var seed = 7;
            foreach (var ch in day)
                seed = unchecked((seed * 33) + ch);
            var dice = new Random(seed);
            var spots = Enumerable.Range(0, FarmMap.ForageSpots.Length).OrderBy(_ => dice.Next()).Take(ForagePerDay).ToArray();
            var kinds = new[] { "flower", "mushroom", "berry", "feather" };
            forageDay = day;
            return forage = spots.Select((s, i) => (i, s < 2 ? "shell" : kinds[dice.Next(kinds.Length)], FarmMap.ForageSpots[s])).ToArray();
        }
    }

    private (int Id, string Kind, System.Numerics.Vector2 At)[]? forage;
    private string? forageDay;

    public (string Gift, int Amount)? PickUp(int id)
    {
        if (id < 0 || id >= Forage.Length || !Data.Foraged.Add(id))
            return null;
        Data.ForageTotal++;
        (string, int) got;
        switch (Forage[id].Kind)
        {
            case "berry":
                Data.Apples++;
                Data.ApplesTotal++;
                got = ("apple", 1);
                break;
            case "feather":
                Data.Feed += 2;
                got = ("feed", 2);
                break;
            case "flower":
                sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 2);
                sim.AddNuts(1, quiet: true);
                got = ("nuts", 1);
                break;
            default:
                sim.AddNuts(2, quiet: true);
                got = ("nuts", 2);
                break;
        }

        Learn(2);
        Did("forage");
        sim.Touch();
        return got;
    }

    public const int MillFeed = 3;

    public bool SpinMill()
    {
        if (Data.MillDone)
            return false;
        Data.MillDone = true;
        Data.Feed += MillFeed;
        sim.Touch();
        return true;
    }

    public int JumpHay()
    {
        Data.HayJumps++;
        if (!Data.HayDone)
        {
            Data.HayDone = true;
            var n = 1 + rng.Next(2);
            sim.AddNuts(n, quiet: true);
            sim.Touch();
            return n;
        }

        return 0;
    }

    public (bool Record, int Nuts) Skip(int hops)
    {
        var record = hops > Data.SkipBest;
        Data.SkipBest = Math.Max(Data.SkipBest, hops);
        Reached("skip", hops);
        var nuts = 0;
        if (hops >= 3 && !Data.SkipDone)
        {
            Data.SkipDone = true;
            sim.AddNuts(nuts = 1, quiet: true);
        }

        sim.Touch();
        return (record, nuts);
    }

    public string? Fetched()
    {
        Data.Fetches++;
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 0.5f);
        Did("dog");
        string? found = null;
        if (!Data.DogDone)
        {
            Data.DogDone = true;
            var roll = rng.NextDouble();
            if (roll < 0.15)
            {
                found = FarmCatalog.Pieces[rng.Next(4)].Id;
                Data.Pieces[found] = Data.Pieces.GetValueOrDefault(found) + 1;
                Data.PiecesFound++;
            }
            else if (roll < 0.5)
            {
                found = "apple";
                Data.Apples++;
            }
            else
            {
                found = "nuts";
                sim.AddNuts(2, quiet: true);
            }
        }

        sim.Touch();
        return found;
    }

    public const int Hats = 6;

    public void NextHat()
    {
        Data.ScareHat = (Data.ScareHat + 1) % Hats;
        sim.Touch();
    }

    public int TreesLeft => FarmMap.Trees.Count(t => !Data.Shaken.Contains(t));
}
