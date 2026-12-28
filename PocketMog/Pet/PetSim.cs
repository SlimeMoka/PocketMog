using System;
using System.Linq;

namespace PocketMog.Pet;

public enum PetEventKind
{
    Ate,
    Favorite,
    Full,
    TummyAche,
    Played,
    Cleaned,
    Petted,
    FellAsleep,
    WokeUp,
    Cranky,
    Pooped,
    GotSick,
    Cured,
    Hatched,
    Grew,
    Evolved,
    Celebrate,
    Comfort,
    NutsEarned,
    Refused,
    Bought,
    NewEgg,
    Found,
}

public readonly record struct PetEvent(PetEventKind Kind, string? Item = null, int Amount = 0);

public enum ActionResult
{
    Ok,
    Egg,
    Asleep,
    NoItem,
    Full,
    Tired,
    NotSick,
    NoNuts,
    Owned,
    Locked,
    Cooldown,
    NoStamps,
    Special,
    BoostCooldown,

    Away,
}

public sealed class PetSim
{
    public static readonly double[] StageHours = { 5.0 / 60, 1.5, 5, 12 };

    public const float OfflineFactor = 0.25f;

    public const float OfflineFloor = 30;

    public static readonly TimeSpan OfflineGap = TimeSpan.FromMinutes(2);

    public const double NutSeconds = 180;
    private static readonly TimeSpan PetCooldown = TimeSpan.FromSeconds(20);

    private readonly Random rng;
    private double tickAccumulator;
    private double sampleAccumulator;

    public PetSim(SaveData data, Random? rng = null)
    {
        Data = data;
        this.rng = rng ?? new Random();
        Garden = new GardenSim(this, this.rng);
        Dailies = new DailySim(this);
        Adventure = new AdventureSim(this, this.rng);
        Lake = new LakeSim(this, this.rng);
        Woods = new WoodsSim(this, this.rng);
        Town = new TownSim(this, this.rng);
        Farm = new FarmSim(this, this.rng);
        Sea = new SeaSim(this, this.rng);
        foreach (var id in Catalog.StarterItems)
            Profile.Owned.Add(id);
        FixPlacedSlots();
    }


    private void FixPlacedSlots()
    {
        foreach (var (slot, id) in Profile.Placed.ToList())
        {
            if (Catalog.Get(id) is not { Kind: ItemKind.Furniture } f || FurnitureSpots.Fits(f, slot))
                continue;
            Profile.Placed.Remove(slot);
            Profile.Placed.TryAdd(f.Slot, id);
        }
    }
    public event Action<PetEvent>? Event;

    public event Action? Changed;

    public SaveData Data { get; private set; }

    public GardenSim Garden { get; }

    public AdventureSim Adventure { get; }

    public LakeSim Lake { get; }

    public SeaSim Sea { get; }

    public WoodsSim Woods { get; }

    public TownSim Town { get; }

    public FarmSim Farm { get; }

    public bool Away => Adventure.Away;

    public DateTime Now => Clock();

    public DailySim Dailies { get; }

    public PetData Pet => Data.Pet;

    public ProfileData Profile => Data.Profile;

    public bool IsEgg => Pet.Stage == Stage.Egg;

    public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    public bool Has(string id) => Profile.Owned.Contains(id);

    public int PantryCount(string id) => Profile.Pantry.TryGetValue(id, out var n) ? n : 0;

    public string SkinOf(SkinPart part) => Profile.Skin.TryGetValue(part, out var id) && Has(id) ? id : Catalog.DefaultSkin(part);

    public bool HasPlaced(string furnitureId) => Profile.Placed.ContainsValue(furnitureId);

    public float BedMultiplier => 1f + FurnitureSpots.BestPerSpot(Profile.Placed.Values, d => d.SleepBonus).Sum();

    public float SleepMultiplier => BedMultiplier + (Cuddles ? RestCatalog.Cuddle : 0);

    public bool Cuddles => Garden.Data.Butler;

    public float AwakeMultiplier => FurnitureSpots.BestPerSpot(Profile.Placed.Values, d => d.AwakeSave).Aggregate(1f, (m, save) => m * (1 - save));

    public const float BonusCap = 0.15f;

    public float FurnitureBonus(Func<ItemDef, float> pick)
        => Math.Min(BonusCap, BonusRules.Sum(Profile.Placed.Values, pick));

    public void Tick(bool loggedIn)
    {
        var now = Clock();
        var gap = now - Data.LastUpdateUtc;
        if (gap <= TimeSpan.Zero)
        {
            Data.LastUpdateUtc = now;
            return;
        }

        if (gap > OfflineGap)
        {
            Data.LastUpdateUtc = now;
            Offline(gap);
            return;
        }

        tickAccumulator += gap.TotalSeconds;
        Data.LastUpdateUtc = now;
        if (tickAccumulator < 1)
            return;
        var seconds = tickAccumulator;
        tickAccumulator = 0;
        Online(seconds, loggedIn);
    }

    public void Online(double seconds, bool loggedIn)
    {
        var hours = seconds / 3600;
        Profile.TotalHours += hours;
        var today = Clock().ToLocalTime().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Profile.DaysSeen.Add(today);
        if (Pet.Created && Pet.LastDay != today)
        {
            if (Pet.LastDay != null)
                Pet.DaysWith++;
            Pet.LastDay = today;
        }

        if (loggedIn)
        {
            Profile.NutProgress += seconds;
            while (Profile.NutProgress >= NutSeconds)
            {
                Profile.NutProgress -= NutSeconds;
                AddNuts(1, quiet: true);
            }
        }

        if (!Pet.Created)
            return;

        Pet.AgeHours += hours;
        if (IsEgg)
        {
            CheckGrowth();
            return;
        }

        if (Away)
        {
            Adventure.CheckReturn();
            CheckGrowth();
            Changed?.Invoke();
            return;
        }

        Decay(hours, 1f);
        Poop(hours);
        UpdateHealth(hours);
        Adventure.HealOverTime(hours);

        sampleAccumulator += seconds;
        if (sampleAccumulator >= 60)
        {
            sampleAccumulator -= 60;
            Pet.QualitySum += (Pet.Hunger + Pet.Happiness + Pet.Energy + Pet.Hygiene + Pet.Health) / 5;
            Pet.QualitySamples++;
            if (!Pet.Sleeping && Clock().ToLocalTime().Hour == 3)
                Profile.Flags.Add("night_owl");
            if (MinNeed < 15)
                Pet.Affection = Math.Max(0, Pet.Affection - 0.05f);
        }

        if (Pet.Hunger >= 99 && Pet.Happiness >= 99 && Pet.Energy >= 99 && Pet.Hygiene >= 99 && Pet.Health >= 99)
            Profile.Flags.Add("perfect");

        CheckGrowth();
        Changed?.Invoke();
    }

    public void Offline(TimeSpan gap)
    {
        var hours = Math.Min(gap.TotalHours, 72);
        if (IsEgg || !Pet.Created)
            return;
        if (Away)
        {
            Adventure.CheckReturn();
            Changed?.Invoke();
            return;
        }

        var h = OfflineFactor * (float)hours;
        Pet.Hunger = Lower(Pet.Hunger, 12 * h);
        Pet.Happiness = Lower(Pet.Happiness, 8 * h);
        Pet.Hygiene = Lower(Pet.Hygiene, 5 * h);
        Pet.Energy = Math.Min(100, Pet.Energy + (20 * SleepMultiplier * (float)hours));
        if (Pet.Energy >= 100 && Pet.Sleeping)
            Pet.Sleeping = false;
        if (hours > 1 && Pet.Poops < 1)
            Pet.Poops = 1;
        Adventure.HealOverTime(hours);
        Changed?.Invoke();
    }

    private static float Lower(float value, float amount)
        => value <= OfflineFloor ? value : Math.Max(OfflineFloor, value - amount);

    public float MinNeed => Math.Min(Math.Min(Pet.Hunger, Pet.Happiness), Math.Min(Pet.Energy, Pet.Hygiene));

    private float StageHunger => Pet.Stage switch
    {
        Stage.Baby => 1.3f,
        Stage.Child => 1.15f,
        Stage.Adult => 0.9f,
        _ => 1f,
    } * (Pet.Personality == Personality.Glutton ? 1.3f : 1f);

    private float PersonalityFactor(string need) => (Pet.Personality, need) switch
    {
        (Personality.Sleepy, "energy") => 1.3f,
        (Personality.Playful, "happy") => 1.25f,
        (Personality.Cheerful, "happy") => 0.8f,
        (Personality.Tidy, "hygiene") => 0.7f,
        _ => 1f,
    };

    private const float Delight = 1.2f;

    internal float MealJoy(float happy) => happy > 0 && Pet.Personality == Personality.Glutton ? happy * Delight : happy;

    internal float PlayJoy(float happy) => happy > 0 && Pet.Personality == Personality.Playful ? happy * Delight : happy;

    internal void Love(float amount)
    {
        if (Pet.Personality == Personality.Shy)
            amount *= 0.7f;
        amount *= 1 + FurnitureBonus(d => d.LoveBoost);
        Pet.Affection = Math.Min(100, Pet.Affection + amount);
    }

    private void Decay(double hours, float factor)
    {
        var h = (float)hours * factor;
        if (Pet.Sleeping)
        {
            Pet.Hunger = Clamp(Pet.Hunger - (5 * h));
            Pet.Hygiene = Clamp(Pet.Hygiene - (2 * h));
            var regen = 30f * SleepMultiplier;
            Pet.Energy = Clamp(Pet.Energy + (regen * h));
            if (Pet.Energy >= 100)
            {
                Pet.Sleeping = false;
                Emit(PetEventKind.WokeUp);
            }

            return;
        }

        var happyDecay = 9f;
        happyDecay *= 1 - FurnitureBonus(d => d.HappySave);
        if (Pet.Sick)
            happyDecay *= 1.5f;
        var hygieneDecay = 5f + (4f * Pet.Poops);
        hygieneDecay *= 1 - FurnitureBonus(d => d.HygieneSave);

        if (Pet.Personality == Personality.Tidy)
            happyDecay += 3 * Pet.Poops;

        Pet.Hunger = Clamp(Pet.Hunger - (14 * StageHunger * (1 - FurnitureBonus(d => d.HungerSave)) * h));
        Pet.Happiness = Clamp(Pet.Happiness - (happyDecay * PersonalityFactor("happy") * h));
        Pet.Energy = Clamp(Pet.Energy - (7 * PersonalityFactor("energy") * AwakeMultiplier * h));
        Pet.Hygiene = Clamp(Pet.Hygiene - (hygieneDecay * PersonalityFactor("hygiene") * h));

        if (Pet.Energy <= 0)
        {
            Pet.Sleeping = true;
            Pet.SleepCount++;
            Profile.TotalSleeps++;
            Emit(PetEventKind.FellAsleep);
        }
    }

    private void Poop(double hours)
    {
        if (Pet.Sleeping)
            return;
        Pet.NextPoopHours -= hours;
        if (Pet.NextPoopHours > 0)
            return;
        Pet.NextPoopHours = 0.8 + (rng.NextDouble() * 0.9);
        if (Pet.Poops >= 3)
            return;
        Pet.Poops++;
        if (Pet.Poops >= 3)
            Profile.Flags.Add("poop_3");
        Pet.Hygiene = Clamp(Pet.Hygiene - 10);
        Emit(PetEventKind.Pooped);
    }

    private void UpdateHealth(double hours)
    {
        var h = (float)hours;
        var low = 0;
        if (Pet.Hunger < 20)
            low++;
        if (Pet.Hygiene < 20)
            low++;
        if (Pet.Energy < 10)
            low++;
        if (Pet.Happiness < 15)
            low++;
        var loss = (5f * low) + (Pet.Poops >= 2 ? 4f : 0f);
        if (loss > 0)
        {
            Pet.Health = Clamp(Pet.Health - (loss * h));
        }
        else if (Pet.Hunger >= 50 && Pet.Hygiene >= 50 && Pet.Energy >= 30 && Pet.Happiness >= 40)
        {
            var regen = 3f;
            regen *= 1 + FurnitureBonus(d => d.HealthBoost);
            Pet.Health = Math.Min(Pet.Sick ? 60 : 100, Pet.Health + (regen * h));
        }

        if (!Pet.Sick && Pet.Health < 30)
        {
            Pet.Sick = true;
            Emit(PetEventKind.GotSick);
        }
    }

    public const int AscendDays = 10;

    public const float AscendLove = 95;

    public const double AscendQuality = 80;

    public bool CanAscend => Pet.Stage == Stage.Adult && !Pet.Ascended && Pet.Form is not (Form.None or Form.TeenGood or Form.TeenGrumpy)
        && Pet.DaysWith >= AscendDays && Pet.Affection >= AscendLove && Pet.Quality >= AscendQuality;

    private void CheckGrowth()
    {
        if (CanAscend)
        {
            Pet.Ascended = true;
            Profile.FormsAscended ??= new();
            Profile.FormsAscended.Add(Pet.Form);
            Profile.Flags.Add("ascended");
            Emit(PetEventKind.Evolved);
            Changed?.Invoke();
            return;
        }

        var next = (int)Pet.Stage;
        if (next >= StageHours.Length || Pet.AgeHours < StageHours[next])
            return;

        Pet.Stage = (Stage)(next + 1);
        Profile.Flags.Add("stage_" + Pet.Stage);
        switch (Pet.Stage)
        {
            case Stage.Baby:
                var favorites = Catalog.Foods.Where(f => !f.Medicine && !f.Special).ToArray();
                Pet.FavoriteFood = favorites[rng.Next(favorites.Length)].Id;
                Profile.Flags.Add("hatched");
                Emit(PetEventKind.Hatched);
                break;
            case Stage.Teen:
                Pet.Form = Pet.Quality >= 55 ? Form.TeenGood : Form.TeenGrumpy;
                Profile.Flags.Add("form_" + Pet.Form);
                Emit(PetEventKind.Evolved);
                break;
            case Stage.Adult:
                Pet.Form = ChooseAdultForm();
                Profile.FormsRaised.Add(Pet.Form);
                Emit(PetEventKind.Evolved);
                break;
            default:
                Emit(PetEventKind.Grew);
                break;
        }

        Changed?.Invoke();
    }

    public Form ChooseAdultForm()
    {
        var q = Pet.Quality;
        if (q < 50)
            return Form.Grumpy;
        if (q >= 88 && Pet.Affection >= 85)
            return Form.Royal;

        var scores = new (Form Form, double Score)[]
        {
            (Form.Chef, (Pet.FoodsEaten.Count * 3) + (Pet.FeedCount * 0.3)),
            (Form.Playful, (Pet.PlayCount * 1.2) + (Pet.MinigamesPlayed * 2)),
            (Form.Scholar, (Pet.SleepCount * 2) + (Pet.CleanCount * 1.5) + (HasPlaced("furn_bookshelf") ? 6 : 0)),
            (Form.Adventurer, (Pet.Duties * 4) + (Pet.LevelUps * 3)),
            (Form.Bard, (Pet.MusicCount * 3) + (HasPlaced("furn_orchestrion") ? 8 : 0)),
            (Form.Dreamer, (Pet.SleepCount * 1.6) + (Pet.Personality == Personality.Sleepy ? 10 : 0) + (BedMultiplier > 1 ? 4 : 0)),
            (Form.Courier, Pet.DaysWith * 6),
            (Form.Mage, (Pet.HardGames * 4) + (Pet.MinigamesPlayed * 0.5)),
            (Form.Gardener, Pet.GardenWork * 0.6),
            (Form.Sweetheart, (Pet.Cuddles * 0.9) + (Pet.Affection >= 80 ? 6 : 0)),
        };
        var best = scores.OrderByDescending(s => s.Score).First();
        return best.Score < 15 ? Form.Classic : best.Form;
    }

    public void NewEgg()
    {
        if (Adventure.Away)
            return;
        if (Pet.Stage == Stage.Adult)
            Profile.FormsRaised.Add(Pet.Form);
        Profile.Generation++;
        Data.Pet = new PetData { BornUtc = Clock() };
        Data.ResetOnPurpose = true;
        Emit(PetEventKind.NewEgg);
        Changed?.Invoke();
    }

    public void Create(string name, BodyType body, EarType ears, PomShape pomShape, string fur, string pom, string wings, float wingSize = 1f, Game.VoiceType voice = Game.VoiceType.Classic, FaceData? face = null)
    {
        Pet.Face = face?.Clone() ?? new FaceData();
        Pet.WingSize = Math.Clamp(wingSize, 0.6f, 1.6f);
        Pet.Voice = voice;
        name = name.Trim();
        Pet.Name = string.IsNullOrEmpty(name) ? MogNames.Random(rng) : name.Length > 20 ? name[..20] : name;
        Pet.Body = body;
        Pet.Ears = ears;
        Pet.PomShape = pomShape;
        Pet.Personality = (Personality)rng.Next(Enum.GetValues<Personality>().Length);
        Pet.BornUtc = Clock();
        Pet.Created = true;
        Data.ResetOnPurpose = false;
        Wear(fur);
        Wear(pom);
        Wear(wings);
        Changed?.Invoke();
    }


    public const int FantasiaPrice = 1950;

    public ActionResult BuyFantasia()
    {
        if (Profile.Nuts < FantasiaPrice)
            return ActionResult.NoNuts;
        Profile.Nuts -= FantasiaPrice;
        Profile.FantasiaPotions++;
        Profile.Flags.Add("bought");
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public bool ApplyFantasia(string name, BodyType body, EarType ears, PomShape pomShape, string fur, string pom, string wings, float wingSize, FaceData face)
    {
        if (Profile.FantasiaPotions <= 0 || !Pet.Created)
            return false;
        Profile.FantasiaPotions--;
        Profile.FantasiasUsed++;
        name = name.Trim();
        if (name.Length > 0)
            Pet.Name = name.Length > 20 ? name[..20] : name;
        Pet.Body = body;
        Pet.Ears = ears;
        Pet.PomShape = pomShape;
        Pet.WingSize = Math.Clamp(wingSize, 0.6f, 1.6f);
        Pet.Face = face.Clone();
        Wear(fur);
        Wear(pom);
        Wear(wings);
        Changed?.Invoke();
        return true;
    }
    public void Load(SaveData data)
    {
        Data = data;
        SaveRepair.FromAchievements(Profile);
        foreach (var id in Catalog.StarterItems)
            Profile.Owned.Add(id);
        FixPlacedSlots();
        RedeemCodes.GrantItems(this);
        tickAccumulator = sampleAccumulator = 0;
        Garden.ResetButlerWalk();
        Town.Reloaded();
        Changed?.Invoke();
    }

    public void FullReset()
    {
        Data = new SaveData { LastUpdateUtc = Clock(), ResetOnPurpose = true };
        foreach (var id in Catalog.StarterItems)
            Profile.Owned.Add(id);
        tickAccumulator = sampleAccumulator = 0;
        Garden.ResetButlerWalk();
        Town.Reloaded();
        Emit(PetEventKind.NewEgg);
        Changed?.Invoke();
    }

    public TimeSpan BoostCooldownLeft => Pet.BoostReadyUtc > Clock() ? Pet.BoostReadyUtc - Clock() : TimeSpan.Zero;

    public static (float Hunger, float Happy, float Health) CropFood(CropDef crop, CropQuality quality)
    {
        var q = quality switch { CropQuality.Gold => 1.6f, CropQuality.Silver => 1.25f, _ => 1f };
        return (MathF.Round((12 + (crop.Level * 2)) * q), MathF.Round((2 + crop.Level) * q), MathF.Round((2 + (crop.Level / 2f)) * q));
    }

    public ActionResult EatCrop(string key)
    {
        if (Away)
            return ActionResult.Away;
        var (cropId, quality) = GardenCatalog.ParseKey(key);
        if (GardenCatalog.Get(cropId) is not { } crop || crop.SellPrice <= 0)
            return ActionResult.NoItem;
        if (IsEgg)
            return ActionResult.Egg;
        if (Pet.Sleeping)
            return ActionResult.Asleep;
        if (Garden.BasketCount(key) <= 0)
            return ActionResult.NoItem;
        var item = "crop:" + cropId;
        if (Pet.Hunger >= 97)
        {
            Emit(PetEventKind.Full, item);
            return ActionResult.Full;
        }

        Garden.TakeFromBasket(key);
        var (hunger, happy, health) = CropFood(crop, quality);
        Pet.Hunger = Clamp(Pet.Hunger + hunger);
        Pet.Happiness = Clamp(Pet.Happiness + MealJoy(happy));
        Pet.Health = Math.Min(Pet.Sick ? 60 : 100, Clamp(Pet.Health + health));
        Adventure.CareInjury(health);
        if (crop.Buff is { } cropBuff)
            Adventure.AddBuff(cropBuff, AdventureSim.CropBuffValue(cropBuff, quality), AdventureSim.CropBuffHours, "crop:" + crop.Id);
        Love(1);
        Pet.FeedCount++;
        Profile.TotalFeeds++;
        Pet.NextPoopHours = Math.Max(0.05, Pet.NextPoopHours - (hunger / 200.0));
        Emit(PetEventKind.Ate, item);
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public ActionResult Feed(string foodId)
    {
        if (Away)
            return ActionResult.Away;
        if (Catalog.Get(foodId) is not { Kind: ItemKind.Food } food)
            return ActionResult.NoItem;
        if (IsEgg)
            return ActionResult.Egg;
        if (Pet.Sleeping)
            return ActionResult.Asleep;
        if (PantryCount(foodId) <= 0)
            return ActionResult.NoItem;
        if (food.Medicine)
            return Cure();
        if (food.Boost && Clock() < Pet.BoostReadyUtc)
            return ActionResult.BoostCooldown;
        if (Pet.Hunger >= 97 && !food.Boost)
        {
            Emit(PetEventKind.Full, foodId);
            return ActionResult.Full;
        }

        TakeFromPantry(foodId);
        Pet.Hunger = Clamp(Pet.Hunger + food.Hunger);
        if (food.Boost)
        {
            Pet.BoostReadyUtc = Clock().AddHours(food.CooldownHours);
            Profile.BoostDrinks++;
            if (Pet.Energy < 10)
                Profile.Flags.Add("boost_rescue");
        }

        Pet.Happiness = Clamp(Pet.Happiness + MealJoy(food.Happy));
        Pet.Health = Math.Min(Pet.Sick ? 60 : 100, Clamp(Pet.Health + food.Health));
        Adventure.CareInjury(food.Health);
        Pet.Energy = Clamp(Pet.Energy + food.Energy);
        Pet.Hygiene = Clamp(Pet.Hygiene + food.Hygiene);
        Love(food.Homemade ? 3 : 1);
        Pet.FeedCount++;
        Pet.FoodsEaten.Add(foodId);
        Profile.TotalFeeds++;
        Profile.FoodsEver.Add(foodId);
        Pet.NextPoopHours = Math.Max(0.05, Pet.NextPoopHours - (food.Hunger / 200.0));

        var hour = Clock().ToLocalTime().Hour;
        if (hour < 4)
            Profile.Flags.Add("midnight_snack");

        Emit(PetEventKind.Ate, foodId);

        if (food.Sweet)
        {
            var now = Clock();
            Pet.SweetStreak = now - Pet.LastSweetUtc < TimeSpan.FromHours(1) ? Pet.SweetStreak + 1 : 1;
            Pet.LastSweetUtc = now;
            if (Pet.SweetStreak >= 3)
            {
                Pet.Health = Clamp(Pet.Health - 8);
                Pet.SweetStreak = 0;
                Profile.Flags.Add("tummy_ache");
                Emit(PetEventKind.TummyAche, foodId);
            }
        }

        if (foodId == Pet.FavoriteFood)
        {
            Pet.Happiness = Clamp(Pet.Happiness + MealJoy(10));
            Love(3);
            Pet.FavoriteKnown = true;
            Profile.Flags.Add("favorite");
            Emit(PetEventKind.Favorite, foodId);
        }

        Changed?.Invoke();
        return ActionResult.Ok;
    }

    private ActionResult Cure()
    {
        if (!Pet.Sick && Pet.Health >= 90)
            return ActionResult.NotSick;
        TakeFromPantry("medicine");
        var wasSick = Pet.Sick;
        Pet.Sick = false;
        Pet.Health = Clamp(Pet.Health + 25);
        Pet.Happiness = Clamp(Pet.Happiness - 5);
        if (wasSick)
            Profile.TotalCures++;
        Emit(PetEventKind.Cured, "medicine");
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public ActionResult Play(string toyId)
    {
        if (Away)
            return ActionResult.Away;
        if (Catalog.Get(toyId) is not { Kind: ItemKind.Toy } toy || !Has(toyId))
            return ActionResult.NoItem;
        if (IsEgg)
            return ActionResult.Egg;
        if (Pet.Sleeping)
            return ActionResult.Asleep;
        if (Pet.Energy < 10)
        {
            Emit(PetEventKind.Refused, toyId);
            return ActionResult.Tired;
        }

        var happy = toy.Happy * (HasPlaced("furn_toybox") ? 1.2f : 1f);
        Pet.Happiness = Clamp(Pet.Happiness + PlayJoy(happy));
        Pet.Energy = Clamp(Pet.Energy - toy.Energy);
        Pet.Hunger = Clamp(Pet.Hunger - 3);
        Love(3);
        Pet.PlayCount++;
        if (toyId == "toy_drum" || HasPlaced("furn_orchestrion"))
            Pet.MusicCount++;
        Profile.TotalPlays++;
        Emit(PetEventKind.Played, toyId);
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public ActionResult Clean()
    {
        if (Away)
            return ActionResult.Away;
        if (IsEgg)
            return ActionResult.Egg;
        if (Pet.Sleeping)
            return ActionResult.Asleep;
        Pet.Poops = 0;
        Pet.Hygiene = 100;
        if (HasPlaced("furn_bathtub"))
            Pet.Happiness = Clamp(Pet.Happiness + 8);
        Love(1);
        Pet.CleanCount++;
        Profile.TotalCleans++;
        Emit(PetEventKind.Cleaned);
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public float CaressWait
    {
        get
        {
            var past = Clock() - Pet.LastPetUtc;
            return past < TimeSpan.Zero ? 0 : (float)Math.Clamp(1 - (past / PetCooldown), 0, 1);
        }
    }

    public int CaressSeconds => (int)Math.Ceiling(CaressWait * PetCooldown.TotalSeconds);

    public ActionResult Caress()
    {
        if (Away)
            return ActionResult.Away;
        var now = Clock();
        if (CaressWait > 0)
            return ActionResult.Cooldown;
        Pet.LastPetUtc = now;
        Profile.TotalPets++;
        Pet.Cuddles++;
        if (IsEgg)
        {
            Pet.AgeHours += 20.0 / 3600;
            CheckGrowth();
        }
        else if (!Pet.Sleeping)
        {
            Pet.Happiness = Clamp(Pet.Happiness + (Pet.Personality == Personality.Shy ? 5 : 3));
            Love(2);
        }

        Emit(PetEventKind.Petted);
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public ActionResult ToggleSleep()
    {
        if (Away)
            return ActionResult.Away;
        if (IsEgg)
            return ActionResult.Egg;
        if (Pet.Sleeping)
        {
            Pet.Sleeping = false;
            if (Pet.Energy < 30)
            {
                Pet.Happiness = Clamp(Pet.Happiness - 5);
                Profile.Flags.Add("cranky");
                Emit(PetEventKind.Cranky);
            }
            else
            {
                Emit(PetEventKind.WokeUp);
            }
        }
        else
        {
            Pet.Sleeping = true;
            Pet.SleepCount++;
            Profile.TotalSleeps++;
            Emit(PetEventKind.FellAsleep);
        }

        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public void AddStamps(int amount)
    {
        Profile.Stamps += amount;
        Profile.StampsEarned += amount;
    }

    public void AddNuts(int amount, bool quiet = false)
    {
        if (amount <= 0)
            return;
        Profile.Nuts += amount;
        Profile.NutsEarned += amount;
        if (!quiet)
            Emit(PetEventKind.NutsEarned, null, amount);
        Changed?.Invoke();
    }

    public (int Nuts, bool FirstToday) OnDutyCompleted(DutyKind kind = DutyKind.Other)
    {
        Pet.Duties++;
        Profile.TotalDuties++;
        switch (kind)
        {
            case DutyKind.Dungeon:
                Profile.TotalDungeons++;
                break;
            case DutyKind.Trial or DutyKind.TrialExtreme:
                Profile.TotalTrials++;
                break;
            case DutyKind.Raid:
                Profile.TotalNormalRaids++;
                break;
        }

        if (!IsEgg && !Pet.Sleeping)
            Pet.Happiness = Clamp(Pet.Happiness + 6);
        var reward = Dailies.DutyCompleted(kind, Clock());
        AddNuts(reward.Nuts);
        Emit(PetEventKind.Celebrate);
        return reward;
    }


    public void OnFrontlineCompleted()
    {
        Profile.TotalFrontlines++;
        if (!IsEgg && !Pet.Sleeping)
            Pet.Happiness = Clamp(Pet.Happiness + 6);
        Emit(PetEventKind.Celebrate);
        Changed?.Invoke();
    }
    public void OnLevelUp()
    {
        Pet.LevelUps++;
        Profile.TotalLevelUps++;
        if (!IsEgg && !Pet.Sleeping)
            Pet.Happiness = Clamp(Pet.Happiness + 4);
        AddNuts(15);
        Emit(PetEventKind.Celebrate);
    }

    public void OnPlayerDeath()
    {
        Profile.TotalDeaths++;
        Emit(PetEventKind.Comfort);
        Changed?.Invoke();
    }

    public void Visit(uint map)
    {
        if (map != 0 && Profile.VisitedMaps.Add(map))
            Changed?.Invoke();
    }

    public string? Find(uint currentMap, Random rng)
    {
        if (IsEgg || Pet.Sleeping)
            return null;
        Visit(currentMap);
        uint map = 0;
        if (currentMap != 0 && Missing(currentMap) > 0 && rng.NextDouble() < 0.7)
            map = currentMap;
        else
        {
            var options = Profile.VisitedMaps.Where(m => Missing(m) > 0).ToArray();
            if (options.Length > 0)
                map = options[rng.Next(options.Length)];
        }

        if (map == 0)
            return null;
        var free = Enumerable.Range(0, FindCatalog.PerMap).Select(i => FindCatalog.Id(map, i)).Where(id => !Profile.Owned.Contains(id)).ToArray();
        if (free.Length == 0)
            return null;
        var found = free[rng.Next(free.Length)];
        Profile.Owned.Add(found);
        Profile.FindsTotal++;
        Emit(PetEventKind.Found, found);
        Changed?.Invoke();
        return found;
    }

    public int Missing(uint map)
    {
        var n = 0;
        for (var i = 0; i < FindCatalog.PerMap; i++)
        {
            if (!Profile.Owned.Contains(FindCatalog.Id(map, i)))
                n++;
        }

        return n;
    }

    public int CompletedMaps => Profile.VisitedMaps.Count(m => Missing(m) == 0);
    public const int FullPayGames = 10;

    public int GamesToday => Profile.Daily.GamesDay == DailyCatalog.GameDay(Clock()) ? Profile.Daily.GamesToday : 0;

    public float MinigamePayRate => GamesToday < FullPayGames ? 1f : GamesToday < FullPayGames * 2 ? 0.5f : 0.25f;

    public void OnMinigame(int reward, float happy, bool hard = false)
    {
        var day = DailyCatalog.GameDay(Clock());
        Profile.Daily.GamesToday = Profile.Daily.GamesDay == day ? Profile.Daily.GamesToday + 1 : 1;
        Profile.Daily.GamesDay = day;
        Pet.MinigamesPlayed++;
        if (hard)
        {
            Pet.HardGames++;
            Profile.HardGamesPlayed++;
        }
        Profile.MinigamesPlayed++;
        if (!IsEgg)
        {
            Pet.Happiness = Clamp(Pet.Happiness + PlayJoy(happy));
            Pet.Energy = Clamp(Pet.Energy - GameEnergy);
            Pet.Hunger = Clamp(Pet.Hunger - GameHunger);
        }

        AddNuts(reward);
    }

    public const int GameEnergy = 6, GameHunger = 4, GameMinEnergy = 15;

    public bool CanPlayMinigame => !IsEgg && !Away && !Pet.Sleeping && Pet.Energy >= GameMinEnergy;

    public ActionResult Buy(string id, int units = 1)
    {
        if (Catalog.Get(id) is not { } item)
            return ActionResult.NoItem;
        if (item.Achievement != null || item.CodeOnly || item.AdvPlace != null || item.Smith)
            return ActionResult.Locked;
        if (item.Special)
            return ActionResult.Special;
        if (item.Kind != ItemKind.Food && Has(id))
            return ActionResult.Owned;
        if (item.Kind != ItemKind.Food)
            units = 1;
        var cost = item.Price * units;
        if (Profile.Nuts < cost)
            return ActionResult.NoNuts;

        Profile.Nuts -= cost;
        Profile.Flags.Add("bought");
        if (item.Kind == ItemKind.Food)
            Profile.Pantry[id] = PantryCount(id) + units;
        else
            Profile.Owned.Add(id);
        Emit(PetEventKind.Bought, id, units);
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public ActionResult BuySpecial(string id, int units = 1)
    {
        if (Catalog.Get(id) is not { Special: true } item)
            return ActionResult.NoItem;
        if (item.Kind != ItemKind.Food && Has(id))
            return ActionResult.Owned;
        if (item.Kind != ItemKind.Food)
            units = 1;
        var cost = item.StampPrice * units;
        if (Profile.Stamps < cost)
            return ActionResult.NoStamps;

        Profile.Stamps -= cost;
        Profile.StampsSpent += cost;
        Profile.Flags.Add("special_bought");
        if (item.Kind == ItemKind.Food)
            Profile.Pantry[id] = PantryCount(id) + units;
        else
            Profile.Owned.Add(id);
        Emit(PetEventKind.Bought, id, units);
        Changed?.Invoke();
        return ActionResult.Ok;
    }

    public bool TogglePlace(string id)
    {
        if (Catalog.Get(id) is not { Kind: ItemKind.Furniture } f || !Has(id))
            return true;
        if (HasPlaced(id))
        {
            foreach (var slot in Profile.Placed.Where(kv => kv.Value == id).Select(kv => kv.Key).ToList())
                Profile.Placed.Remove(slot);
        }
        else
        {
            var slot = FurnitureSpots.Choose(Profile.Placed, f);
            if (BonusRules.WouldExceed(Profile.Placed, slot, f))
                return false;
            Profile.Placed[slot] = id;
        }

        Changed?.Invoke();
        return true;
    }

    public void SetBackground(string id)
    {
        if (Catalog.Get(id) is { Kind: ItemKind.Background } && Has(id))
        {
            Profile.Background = id;
            Changed?.Invoke();
        }
    }

    public void Touch() => Changed?.Invoke();

    public void Wear(string id)
    {
        if (Catalog.Get(id) is { Kind: ItemKind.Skin } s && Has(id))
        {
            Profile.Skin[s.Part] = id;
            Changed?.Invoke();
        }
        else if (Catalog.Get(id) is { Kind: ItemKind.Title } && Has(id))
        {
            Profile.Title = id;
            Changed?.Invoke();
        }
    }

    public string TitleId => Has(Profile.Title) ? Profile.Title : "title_none";

    public void GrantRewards(string achievementId)
    {
        foreach (var item in Catalog.RewardsOf(achievementId))
            Profile.Owned.Add(item.Id);
        if (!Achievements.AchievementRewards.Coins.TryGetValue(achievementId, out var coins) || !(Profile.PaidAchievements ??= new()).Add(achievementId))
            return;
        Profile.Nuts += coins.Nuts;
        Profile.NutsEarned += coins.Nuts;
        AddStamps(coins.Stamps);
        Touch();
    }

    internal void TakeFromPantry(string id)
    {
        var n = PantryCount(id) - 1;
        if (n <= 0)
            Profile.Pantry.Remove(id);
        else
            Profile.Pantry[id] = n;
    }

    private void Emit(PetEventKind kind, string? item = null, int amount = 0) => Event?.Invoke(new PetEvent(kind, item, amount));

    private static float Clamp(float v) => Math.Clamp(v, 0, 100);
}
