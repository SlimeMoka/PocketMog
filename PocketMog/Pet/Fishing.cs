using System;
using System.Collections.Generic;
using PocketMog.UI;

namespace PocketMog.Pet;

public enum FishingPhase
{
    Ready,

    Power,
    Flying,

    Waiting,

    Bite,

    Fight,
    Landed,
    Lost,
}

public enum FishingLoss
{
    Early,
    Late,
    Snapped,
    Slack,
}

public enum FishingCue
{
    Cast,
    Plop,
    Nibble,
    Bite,
    Hook,
    Perfect,
    Jump,
    Land,
    Snap,
    Escape,

    Save,
}

public sealed class Fishing
{
    public const int ShadowCount = 4;

    private const float FlyTime = 0.65f;

    private readonly Random rng;
    private readonly Func<FishDef> pick;
    private float drift;
    private float kick;
    private float kickIn;
    private float fightTime;
    private float goldTime;
    private float slack;
    private float strain;
    private int nibbles;
    private float nibbleIn;
    private bool powerUp = true;

    public Fishing(Random rng, Func<FishDef> pick, GameDifficulty difficulty, FishingGear? gear = null)
    {
        Gear = gear ?? FishingGear.Plain;
        this.rng = rng;
        this.pick = pick;
        Difficulty = difficulty;
        for (var i = 0; i < ShadowCount; i++)
            Shadows.Add(NewShadow(i));
    }

    public GameDifficulty Difficulty { get; }

    public FishingGear Gear { get; set; }

    public BaitDef? Bait { get; private set; }

    public bool Saved { get; private set; }

    public float SavedFor { get; private set; } = 99;

    public FishingPhase Phase { get; private set; }

    public float Clock { get; private set; }

    public List<FishShadow> Shadows { get; } = new();

    public Queue<FishingCue> Cues { get; } = new();

    public float Power { get; private set; }

    public FishShadow? Target { get; private set; }

    public FishDef? Fish => Target?.Fish;

    public bool GoodCast { get; private set; }

    public bool Perfect { get; private set; }

    public float Nibble { get; private set; }

    public float Tension { get; private set; }

    public float Zone { get; private set; }

    public float Half { get; private set; }

    public float Progress { get; private set; }

    public bool InZone => MathF.Abs(Tension - Zone) <= Half;

    public bool InGold => MathF.Abs(Tension - Zone) <= Half * Gear.Rod.Gold;

    public float Danger => Math.Clamp(strain / StrainLimit, 0, 1);

    public float Loose => Math.Clamp(slack / SlackLimit, 0, 1);

    public float Leap { get; private set; }

    public bool Reeling { get; private set; }

    public FishingLoss Loss { get; private set; }

    public float Skill => Math.Clamp((Perfect ? 0.25f : 0) + (fightTime <= 0 ? 0 : goldTime / fightTime * 1.05f), 0, 1);

    public float BiteWindow => (Difficulty switch { GameDifficulty.Easy => 1.7f, GameDifficulty.Hard => 0.85f, _ => 1.2f }) * (Fish?.Mood == FishMood.Nervous ? 0.85f : 1);

    private float Ease => Difficulty switch { GameDifficulty.Easy => 1.35f, GameDifficulty.Hard => 0.84f, _ => 1f };

    private float StrainLimit => 1.1f * Ease * (1 + Gear.Rod.Line);

    private float SlackLimit => 1.8f * Ease * (1 + Gear.Rod.Line);

    public void Update(float dt, bool held, bool pressed)
    {
        Clock += dt;
        Nibble = Math.Max(0, Nibble - (dt * 3));
        MoveShadows(dt);
        switch (Phase)
        {
            case FishingPhase.Ready:
                if (pressed)
                {
                    Go(FishingPhase.Power);
                    Power = 0;
                    powerUp = true;
                }

                break;
            case FishingPhase.Power:
                Power += (powerUp ? 1 : -1) * dt * (Difficulty == GameDifficulty.Hard ? 1.15f : 0.85f);
                if (Power >= 1)
                    (Power, powerUp) = (1, false);
                else if (Power <= 0)
                    (Power, powerUp) = (0, true);
                if (!held)
                {
                    Go(FishingPhase.Flying);
                    Bait = Gear.UseBait?.Invoke();
                    Cues.Enqueue(FishingCue.Cast);
                }

                break;
            case FishingPhase.Flying:
                if (Clock >= FlyTime)
                    Splash();
                break;
            case FishingPhase.Waiting:
                Wait(dt, pressed);
                break;
            case FishingPhase.Bite:
                if (pressed)
                {
                    Perfect = Clock <= BiteWindow * 0.4f;
                    StartFight();
                }
                else if (Clock > BiteWindow)
                {
                    Lose(FishingLoss.Late);
                }

                break;
            case FishingPhase.Fight:
                Fight(dt, held);
                break;
        }
    }

    public void Again()
    {
        if (Target != null)
        {
            var i = Shadows.IndexOf(Target);
            if (i >= 0)
                Shadows[i] = NewShadow(i);
        }

        Target = null;
        Perfect = GoodCast = Saved = false;
        SavedFor = 99;
        Bait = null;
        Progress = 0;
        Leap = 0;
        Go(FishingPhase.Ready);
    }

    public void Jolt(float force)
    {
        if (Phase == FishingPhase.Fight)
            kick += force;
    }

    private void Go(FishingPhase phase)
    {
        Phase = phase;
        Clock = 0;
    }

    private FishShadow NewShadow(int lane)
    {
        var fish = pick();

        var home = Math.Clamp(0.16f + (lane * 0.17f) + ((int)fish.Rarity * 0.07f) + ((float)rng.NextDouble() * 0.12f), 0.12f, 0.92f);
        return new FishShadow(fish)
        {
            Home = home,
            At = home,
            Lane = ((lane * 0.61f) % 1 * 2) - 1,
            Beat = (float)rng.NextDouble() * 6,
            Size = SizeOf(fish),
        };
    }

    private static float SizeOf(FishDef fish) => Math.Clamp(0.4f + (MathF.Log10(Math.Max(8, fish.MaxCm)) * 0.42f), 0.8f, 1.5f);

    private void MoveShadows(float dt)
    {
        foreach (var s in Shadows)
        {
            s.Beat += dt;
            s.Seen = Math.Min(1, s.Seen + dt);
            if (s == Target && Phase is not FishingPhase.Ready)
                continue;
            var to = Math.Clamp(s.Home + (MathF.Sin(s.Beat * 0.45f) * 0.09f), 0.05f, 0.98f);
            s.Right = MathF.Cos(s.Beat * 0.45f) >= 0;
            s.At = to;
        }
    }

    private void Splash()
    {
        Go(FishingPhase.Waiting);
        Cues.Enqueue(FishingCue.Plop);
        Target = null;
        foreach (var s in Shadows)
        {
            if (Target == null || MathF.Abs(s.At - Power) < MathF.Abs(Target.At - Power))
                Target = s;
        }

        if (Bait is { } bait && Gear.Lure?.Invoke(bait) is { } better && better.Rarity > Target!.Fish.Rarity)
        {
            var i = Shadows.IndexOf(Target);
            Shadows[i] = Target = new FishShadow(better) { Home = Target.Home, At = Target.At, Lane = Target.Lane, Beat = Target.Beat, Size = SizeOf(better), Right = Target.Right, Seen = Target.Seen };
        }

        var near = MathF.Abs(Target!.At - Power);
        GoodCast = near <= 0.07f * Ease;
        nibbles = rng.Next(0, Difficulty == GameDifficulty.Easy ? 2 : 3);
        nibbleIn = GoodCast ? 0.7f + ((float)rng.NextDouble() * 0.7f) : 1.4f + (near * 4) + ((float)rng.NextDouble() * 1.6f);
        nibbleIn *= Bait?.Wait ?? 1;
    }

    private void Wait(float dt, bool pressed)
    {
        var t = Target!;
        t.Right = Power >= t.At;
        t.At += (Power - t.At) * Math.Min(1, dt * 2.6f);
        if (pressed && Clock > 0.25f && Difficulty != GameDifficulty.Easy)
        {
            Lose(FishingLoss.Early);
            return;
        }

        nibbleIn -= dt;
        if (nibbleIn > 0)
            return;
        if (nibbles-- > 0)
        {
            Nibble = 1;
            nibbleIn = 0.7f + ((float)rng.NextDouble() * 0.9f);
            Cues.Enqueue(FishingCue.Nibble);
            return;
        }

        Go(FishingPhase.Bite);
        Cues.Enqueue(FishingCue.Bite);
    }

    private void StartFight()
    {
        Go(FishingPhase.Fight);
        Cues.Enqueue(Perfect ? FishingCue.Perfect : FishingCue.Hook);
        Tension = 0.35f;
        Zone = 0.5f;
        Progress = Perfect ? 0.3f : 0.2f;
        drift = (float)rng.NextDouble() * 6;
        kick = 0;
        kickIn = 1.6f + (float)rng.NextDouble();
        fightTime = goldTime = slack = strain = 0;
        Half = BaseHalf;
    }

    private float BaseHalf => Ease * (1 + Gear.Rod.Zone) * (Fish!.Rarity switch { FishRarity.Common => 0.155f, FishRarity.Uncommon => 0.13f, FishRarity.Rare => 0.108f, _ => 0.092f });

    private void Fight(float dt, bool held)
    {
        Reeling = held;
        fightTime += dt;
        SavedFor += dt;
        drift += dt;
        var mood = Fish!.Mood;
        var wild = 0.9f + ((int)Fish.Rarity * 0.27f);

        var pull = mood == FishMood.Strong ? 0.1f : 0;
        Tension += ((held ? 0.62f + pull : -0.58f) + kick) * dt;
        kick *= MathF.Exp(-dt * 3.2f);

        var sway = mood switch
        {
            FishMood.Calm => MathF.Sin(drift * 0.8f) * 0.12f,
            FishMood.Nervous => (MathF.Sin(drift * 2.1f) * 0.1f) + (MathF.Sin(drift * 3.7f) * 0.06f),
            FishMood.Strong => 0.1f + (MathF.Sin(drift * 0.9f) * 0.12f),
            FishMood.Diver => MathF.Sin(drift * 1.1f) * 0.2f,
            _ => MathF.Sin(drift * 1.2f) * 0.14f,
        };
        var goal = Math.Clamp(0.5f + (sway * wild), 0.2f, 0.8f);
        Zone += (goal - Zone) * Math.Min(1, dt * 3);

        kickIn -= dt;
        if (kickIn <= 0)
        {
            kickIn = (mood == FishMood.Nervous ? 1.5f : 2.4f) + ((float)rng.NextDouble() * 1.6f);
            kick = mood switch
            {
                FishMood.Calm => 0.35f,
                FishMood.Nervous => rng.Next(2) == 0 ? 0.75f : -0.75f,
                FishMood.Strong => 1.15f,
                FishMood.Diver => 1f,
                _ => -1.15f,
            } * wild;
            if (mood == FishMood.Jumper || (Fish.Rarity == FishRarity.Legend && rng.Next(2) == 0))
            {
                Leap = 0.001f;
                Cues.Enqueue(FishingCue.Jump);
            }
        }

        if (Leap > 0)
        {
            Leap += dt / 0.8f;
            if (Leap >= 1)
                Leap = 0;
        }

        Half = Math.Min(BaseHalf * 1.5f, BaseHalf * (1 + (fightTime * 0.02f)));
        Tension = Math.Clamp(Tension, 0, 1);

        var full = Fish.Rarity switch { FishRarity.Common => 5.5f, FishRarity.Uncommon => 7.5f, FishRarity.Rare => 9.5f, _ => 12f };
        if (InGold)
            goldTime += dt;
        Progress += dt / full * (InGold ? 1.35f * (1 + Gear.Rod.Reel) : InZone ? 1 + Gear.Rod.Reel : -1);

        strain = Tension > 0.94f ? strain + dt : Math.Max(0, strain - (dt * 0.8f));
        slack = Tension < 0.06f ? slack + dt : Math.Max(0, slack - (dt * 0.8f));
        var lost = strain >= StrainLimit || slack >= SlackLimit || Progress <= 0;
        if (lost && Gear.Rod.Saves && !Saved)
        {
            Saved = true;
            SavedFor = 0;
            Tension = Zone;
            strain = slack = kick = 0;
            kickIn = Math.Max(kickIn, 1.4f);
            Progress = Math.Max(Progress, 0.22f);
            Cues.Enqueue(FishingCue.Save);
        }
        else if (strain >= StrainLimit)
        {
            Lose(FishingLoss.Snapped);
        }
        else if (slack >= SlackLimit || Progress <= 0)
        {
            Lose(FishingLoss.Slack);
        }
        else if (Progress >= 1)
        {
            Progress = 1;
            Go(FishingPhase.Landed);
            Cues.Enqueue(FishingCue.Land);
        }
    }

    private void Lose(FishingLoss why)
    {
        Loss = why;
        Go(FishingPhase.Lost);
        Cues.Enqueue(why == FishingLoss.Snapped ? FishingCue.Snap : FishingCue.Escape);
    }
}

public sealed class FishShadow
{
    public FishShadow(FishDef fish) => Fish = fish;

    public FishDef Fish { get; }

    public float Home { get; set; }

    public float At { get; set; }

    public float Lane { get; set; }

    public float Beat { get; set; }

    public float Size { get; set; }

    public bool Right { get; set; }

    public float Seen { get; set; }
}
