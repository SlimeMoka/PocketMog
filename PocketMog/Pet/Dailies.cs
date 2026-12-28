using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

public enum DutyKind
{
    Other,
    Guildhest,
    Dungeon,
    Trial,
    TrialExtreme,
    Raid,
    Savage,
    Ultimate,
    DeepDungeon,
}

public sealed record DailyTaskDef(string Id, Func<SaveData, double> Counter, int Goal, int Nuts, int Stamps = 1, bool Rare = false, bool Retired = false)
{
    public Func<SaveData, bool>? Needs { get; init; }
}

public sealed class DailyData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public string? Day { get; set; }

    public List<string> Tasks { get; set; } = new();

    public Dictionary<string, double> Baseline { get; set; } = new();

    public HashSet<string> Claimed { get; set; } = new();

    public bool BonusClaimed { get; set; }

    public HashSet<DutyKind> DutiesToday { get; set; } = new();

    public HashSet<uint> QuestsToday { get; set; } = new();

    public string? QuestDay { get; set; }

    public HashSet<byte> RoulettesToday { get; set; } = new();

    public string? RouletteDay { get; set; }

    public int GamesToday { get; set; }

    public string? GamesDay { get; set; }
}

public static class DailyCatalog
{
    public const int PerDay = 4;

    public const double RareChance = 0.3;

    public static readonly HashSet<string> ContentTasks = new() { "dungeon", "trial", "raid" };

    public static readonly HashSet<string> AdventureTasks = new() { "adv_trip", "adv_wins", "adv_answer" };

    private static bool CanAdventure(SaveData d) => d.Pet.Created && d.Pet.Stage is not (Stage.Egg or Stage.Baby);

    public const int BonusNuts = 60;

    public const int BonusStamps = 2;

    public const int QuestNuts = 3;

    public const int RouletteNuts = 25;

    public static readonly DailyTaskDef[] Tasks =
    {
        new("feed", d => d.Profile.TotalFeeds, 3, 25),
        new("play", d => d.Profile.TotalPlays, 2, 25),
        new("clean", d => d.Profile.TotalCleans, 1, 20),
        new("pet", d => d.Profile.TotalPets, 5, 20),
        new("minigame", d => d.Profile.MinigamesPlayed, 2, 30),
        new("duty", d => d.Profile.TotalDuties, 1, 40, 2, Retired: true),
        new("dungeon", d => d.Profile.TotalDungeons, 1, 35, 2),
        new("trial", d => d.Profile.TotalTrials, 1, 40, 2),
        new("raid", d => d.Profile.TotalNormalRaids, 1, 45, 2),
        new("water", d => d.Profile.Garden.Watered, 3, 25),
        new("harvest", d => d.Profile.Garden.HandHarvested, 2, 30),
        new("plant", d => d.Profile.Garden.Planted, 2, 20),
        new("playtime", d => d.Profile.TotalHours * 60, 30, 30),
        new("dailyquest", d => d.Profile.TotalDailyQuests, 1, 30),
        new("frontline", d => d.Profile.TotalFrontlines, 1, 45, 2, Rare: true),
        new("fish", d => d.Profile.Lake?.Caught ?? 0, 2, 30),
        new("hunt", d => d.Profile.Woods?.Caught ?? 0, 2, 30),
        new("adv_trip", d => d.Profile.Adventure.Count, 1, 30) { Needs = CanAdventure },
        new("adv_wins", d => d.Profile.Adventure.WinsTotal, 6, 30) { Needs = CanAdventure },
        new("adv_answer", d => d.Profile.Adventure.Answered, 2, 25) { Needs = CanAdventure },
    };

    public static DailyTaskDef? Get(string id) => Tasks.FirstOrDefault(t => t.Id == id);

    public static int DutyNuts(DutyKind kind) => kind switch
    {
        DutyKind.Guildhest => 5,
        DutyKind.Dungeon => 10,
        DutyKind.Trial => 12,
        DutyKind.TrialExtreme => 25,
        DutyKind.Raid => 18,
        DutyKind.Savage => 35,
        DutyKind.Ultimate => 70,
        DutyKind.DeepDungeon => 12,
        _ => 6,
    };

    public static string GameDay(DateTime utc) => utc.AddHours(-15).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public static TimeSpan UntilReset(DateTime utc)
    {
        var next = utc.Date.AddHours(15);
        if (next <= utc)
            next = next.AddDays(1);
        return next - utc;
    }
}

public sealed class DailySim
{
    private readonly PetSim sim;

    public DailySim(PetSim sim) => this.sim = sim;

    public DailyData Data => sim.Profile.Daily;

    public void EnsureToday(DateTime utc)
    {
        var day = DailyCatalog.GameDay(utc);
        if (Data.Day == day && Data.Tasks.Count > 0)
            return;
        Data.Day = day;
        Data.Claimed.Clear();
        Data.BonusClaimed = false;
        Data.DutiesToday.Clear();
        var rng = new Random(day.GetHashCode() ^ sim.Pet.Name.Length);
        var pool = DailyCatalog.Tasks.Where(t => !t.Retired && (t.Needs?.Invoke(sim.Data) ?? true) && (!t.Rare || rng.NextDouble() < DailyCatalog.RareChance)).ToList();
        var picked = new List<string>();
        foreach (var t in pool.OrderBy(_ => rng.Next()))
        {
            if (picked.Count >= DailyCatalog.PerDay)
                break;
            if (DailyCatalog.ContentTasks.Contains(t.Id) && picked.Any(DailyCatalog.ContentTasks.Contains))
                continue;
            if (DailyCatalog.AdventureTasks.Contains(t.Id) && picked.Any(DailyCatalog.AdventureTasks.Contains))
                continue;
            picked.Add(t.Id);
        }

        Data.Tasks = picked;
        Data.Baseline = DailyCatalog.Tasks.ToDictionary(t => t.Id, t => t.Counter(sim.Data));
        sim.Touch();
    }

    public double Progress(DailyTaskDef task) =>
        Limit.Clamp(task.Counter(sim.Data) - (Data.Baseline.TryGetValue(task.Id, out var b) ? b : 0), 0, task.Goal);

    public bool Done(DailyTaskDef task) => Progress(task) >= task.Goal;

    public bool CanClaim(DailyTaskDef task) => Done(task) && !Data.Claimed.Contains(task.Id);

    public bool AnyToClaim => Data.Tasks.Select(DailyCatalog.Get).OfType<DailyTaskDef>().Any(CanClaim);

    public bool AllClaimed => Data.Tasks.Count > 0 && Data.Tasks.All(Data.Claimed.Contains);

    public bool Claim(string id)
    {
        if (DailyCatalog.Get(id) is not { } task || !Data.Tasks.Contains(id) || !CanClaim(task))
            return false;
        Data.Claimed.Add(id);
        sim.Profile.Stamps += task.Stamps;
        sim.Profile.StampsEarned += task.Stamps;
        sim.Profile.TotalDailyTasks++;
        sim.AddNuts(task.Nuts);
        if (AllClaimed && !Data.BonusClaimed)
        {
            Data.BonusClaimed = true;
            sim.Profile.Stamps += DailyCatalog.BonusStamps;
            sim.Profile.StampsEarned += DailyCatalog.BonusStamps;
            sim.Profile.TotalDailyAll++;
            var yesterday = DateTime.ParseExact(Data.Day!, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            sim.Profile.DailyStreak = sim.Profile.LastAllDay == yesterday ? sim.Profile.DailyStreak + 1 : 1;
            sim.Profile.DailyBestStreak = Math.Max(sim.Profile.DailyBestStreak, sim.Profile.DailyStreak);
            sim.Profile.LastAllDay = Data.Day;
            if (DateTime.UtcNow.AddHours(-15).TimeOfDay < TimeSpan.FromHours(2))
                sim.Profile.Flags.Add("daily_early");
            sim.AddNuts(DailyCatalog.BonusNuts);
        }

        sim.Touch();
        return true;
    }

    public (int Nuts, bool FirstToday) DutyCompleted(DutyKind kind, DateTime utc)
    {
        EnsureToday(utc);
        var first = Data.DutiesToday.Add(kind);
        if (first)
            sim.Profile.DutyDoubles++;
        bool Any(params DutyKind[] k) => k.Any(Data.DutiesToday.Contains);
        if (Any(DutyKind.Dungeon) && Any(DutyKind.Trial, DutyKind.TrialExtreme) && Any(DutyKind.Raid, DutyKind.Savage, DutyKind.Ultimate))
            sim.Profile.Flags.Add("triple_double");
        var nuts = DailyCatalog.DutyNuts(kind) * (first ? 2 : 1);
        var key = kind.ToString();
        sim.Profile.DutyKinds[key] = (sim.Profile.DutyKinds.TryGetValue(key, out var n) ? n : 0) + 1;
        return (nuts, first);
    }

    public int DailyQuestsDone(IEnumerable<uint> completed, DateTime utc)
    {
        var day = DailyCatalog.GameDay(utc);
        if (Data.QuestDay != day)
        {
            Data.QuestDay = day;
            Data.QuestsToday = new HashSet<uint>(completed);
            sim.Touch();
            return 0;
        }

        var count = 0;
        foreach (var id in completed)
        {
            if (Data.QuestsToday.Add(id))
                count++;
        }

        if (count > 0)
        {
            sim.Profile.TotalDailyQuests += count;
            sim.AddNuts(count * DailyCatalog.QuestNuts);
        }

        return count;
    }
    public List<byte> RoulettesDone(IEnumerable<byte> completed, DateTime utc)
    {
        var day = DailyCatalog.GameDay(utc);
        var fresh = new List<byte>();
        if (Data.RouletteDay != day)
        {
            Data.RouletteDay = day;
            Data.RoulettesToday = new HashSet<byte>(completed);
            sim.Touch();
            return fresh;
        }

        foreach (var id in completed)
        {
            if (Data.RoulettesToday.Add(id))
                fresh.Add(id);
        }

        if (fresh.Count > 0)
        {
            sim.Profile.TotalRoulettes += fresh.Count;
            if (Data.RoulettesToday.Count >= 5)
                sim.Profile.Flags.Add("roulette_5day");
            sim.AddNuts(fresh.Count * DailyCatalog.RouletteNuts);
        }

        return fresh;
    }
}
