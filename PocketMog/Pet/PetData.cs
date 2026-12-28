using System;
using System.Collections.Generic;

namespace PocketMog.Pet;

public enum Stage
{
    Egg,
    Baby,
    Child,
    Teen,
    Adult,
}

public enum Form
{
    None,
    TeenGood,
    TeenGrumpy,
    Classic,
    Chef,
    Playful,
    Scholar,
    Adventurer,
    Grumpy,
    Royal,
    Courier,
    Bard,
    Dreamer,
    Mage,

    Gardener,

    Sweetheart,
}

public enum BodyType
{
    Round,
    Chubby,
    Slim,
    Fluffy,

    Eorzean,
}

public enum EarType
{
    Pointy,
    Round,
    Floppy,
    Long,
    Tiny,
}

public enum PomShape
{
    Round,
    Star,
    Heart,
    Double,
}

public enum Personality
{
    Sleepy,
    Glutton,
    Playful,
    Shy,
    Tidy,
    Cheerful,
}

public sealed class PetData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public string Name { get; set; } = "Mog";

    public bool Created { get; set; }

    public BodyType Body { get; set; } = BodyType.Round;

    public EarType Ears { get; set; } = EarType.Pointy;

    public PomShape PomShape { get; set; } = PomShape.Round;

    public float WingSize { get; set; } = 1f;

    public FaceData Face { get; set; } = new();

    public Game.VoiceType Voice { get; set; } = Game.VoiceType.Classic;

    public Personality Personality { get; set; } = Personality.Cheerful;

    public Stage Stage { get; set; } = Stage.Egg;

    public Form Form { get; set; } = Form.None;

    public double AgeHours { get; set; }

    public DateTime BornUtc { get; set; } = DateTime.UtcNow;

    public float Hunger { get; set; } = 80;

    public float Happiness { get; set; } = 80;

    public float Energy { get; set; } = 80;

    public float Hygiene { get; set; } = 90;

    public float Health { get; set; } = 100;

    public float Affection { get; set; } = 20;

    public int Poops { get; set; }

    public bool Sleeping { get; set; }

    public bool Sick { get; set; }

    public double NextPoopHours { get; set; } = 1.2;

    public double QualitySum { get; set; }

    public int QualitySamples { get; set; }

    public string FavoriteFood { get; set; } = "cake";

    public bool FavoriteKnown { get; set; }

    public int FeedCount { get; set; }

    public HashSet<string> FoodsEaten { get; set; } = new();

    public int PlayCount { get; set; }

    public int MinigamesPlayed { get; set; }

    public int CleanCount { get; set; }

    public int SleepCount { get; set; }

    public int Duties { get; set; }

    public int LevelUps { get; set; }

    public int MusicCount { get; set; }

    public int DaysWith { get; set; }

    public string? LastDay { get; set; }

    public int HardGames { get; set; }

    public int GardenWork { get; set; }

    public int Cuddles { get; set; }

    public bool Ascended { get; set; }

    public DateTime LastSweetUtc { get; set; } = DateTime.MinValue;

    public DateTime BoostReadyUtc { get; set; } = DateTime.MinValue;

    public int SweetStreak { get; set; }

    public DateTime LastPetUtc { get; set; } = DateTime.MinValue;

    public double Quality => QualitySamples == 0 ? 75 : QualitySum / QualitySamples;
}

public sealed class ProfileData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public int Nuts { get; set; } = 100;

    public long NutsEarned { get; set; }

    public double NutProgress { get; set; }

    public Dictionary<string, int> Pantry { get; set; } = new() { ["kupo_nut"] = 5, ["apple"] = 3, ["milk"] = 2 };

    public HashSet<string> Owned { get; set; } = new();

    public HashSet<uint> VisitedMaps { get; set; } = new();

    public int FindsTotal { get; set; }

    public int FantasiaPotions { get; set; }

    public int FantasiasUsed { get; set; }

    public GardenData Garden { get; set; } = new();

    public LakeData Lake { get; set; } = new();

    public SeaData Sea { get; set; } = new();

    public WoodsData Woods { get; set; } = new();

    public TownData Town { get; set; } = new();

    public FarmData Farm { get; set; } = new();

    public AdventureData Adventure { get; set; } = new();

    public Dictionary<Slot, string> Placed { get; set; } = new() { [Slot.WallLeft] = "furn_window", [Slot.Rug] = "furn_rug_red" };

    public Dictionary<string, FurniturePos> Moved { get; set; } = new();

    public string Background { get; set; } = "bg_house";

    public string Title { get; set; } = "title_none";

    public Dictionary<SkinPart, string> Skin { get; set; } = new();

    public bool PlainForm { get; set; }

    public Dictionary<string, DateTime> Achievements { get; set; } = new();

    public HashSet<string> Flags { get; set; } = new();

    public int Generation { get; set; } = 1;

    public HashSet<Form> FormsRaised { get; set; } = new();

    public HashSet<Form> FormsAscended { get; set; } = new();

    public int TotalFeeds { get; set; }

    public HashSet<string> FoodsEver { get; set; } = new();

    public int TotalPlays { get; set; }

    public int TotalCleans { get; set; }

    public int TotalPets { get; set; }

    public int TotalSleeps { get; set; }

    public int TotalDuties { get; set; }

    public int TotalFrontlines { get; set; }

    public int TotalDungeons { get; set; }

    public int TotalTrials { get; set; }

    public int TotalNormalRaids { get; set; }

    public Dictionary<string, int> DutyKinds { get; set; } = new();

    public int TotalDailyQuests { get; set; }

    public int TotalDailyTasks { get; set; }

    public int TotalDailyAll { get; set; }

    public int DailyStreak { get; set; }

    public int DailyBestStreak { get; set; }

    public string? LastAllDay { get; set; }

    public int DutyDoubles { get; set; }

    public int TotalRoulettes { get; set; }

    public int Stamps { get; set; }

    public int StampsEarned { get; set; }

    public HashSet<string>? PaidAchievements { get; set; }

    public int StampsSpent { get; set; }

    public int BoostDrinks { get; set; }

    public int DuoGames { get; set; }

    public int DuoWins { get; set; }

    public int TennisWins { get; set; }

    public int HangmanWins { get; set; }

    public int CardWins { get; set; }

    public int SnowWins { get; set; }

    public int FleetWins { get; set; }

    public int BotWins { get; set; }

    public HashSet<string> RedeemedCodes { get; set; } = new();

    public DailyData Daily { get; set; } = new();

    public int TotalLevelUps { get; set; }

    public int TotalDeaths { get; set; }

    public int TotalCures { get; set; }

    public int CatchBest { get; set; }

    public int CupsWins { get; set; }

    public int CupsBestStreak { get; set; }

    public Dictionary<string, int> GameBest { get; set; } = new();

    public int HardGamesPlayed { get; set; }

    public int MinigamesPlayed { get; set; }

    public HashSet<string> DaysSeen { get; set; } = new();

    public double TotalHours { get; set; }
}

public sealed class SaveData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public int Version { get; set; } = 1;

    public PetData Pet { get; set; } = new();

    public ProfileData Profile { get; set; } = new();

    public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

    public bool ResetOnPurpose { get; set; }
}

public sealed class FurniturePos
{
    public float X { get; set; }

    public float Y { get; set; }
}
