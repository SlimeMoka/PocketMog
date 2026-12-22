using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Un moogle que está de visita: pasea por la casa como el tuyo, hace gestos y juega.</summary>
public sealed class BuddyMog
{
    private static readonly PetData Fine = new() { Happiness = 90, Energy = 90, Hunger = 90, Hygiene = 90 };

    private readonly Random rng = new();
    private EmoteScript? script;
    private float clock;
    private float started;
    private float nextIdle = 5;
    private MogPose now = MogPose.Neutral;
    private MogPose from = MogPose.Neutral;
    private float fromAt = -1;

    public RoomWalker Walker { get; } = new();

    public BuddyMog(float x) => Walker.Place(x, 36 + (20 * (float)rng.NextDouble()));

    public bool Doing => script != null;

    /// <summary>Cuánto se le nota el gesto o la charla: abre la boca al hablar.</summary>
    public bool Talking { get; set; }

    public void Do(string emote)
    {
        if (EmoteMoves.Find(emote) is not { } move)
            return;
        Blend();
        script = move;
        started = clock;
    }

    public void Stop()
    {
        if (script == null)
            return;
        Blend();
        script = null;
    }

    private void Blend() => (from, fromAt) = (now, clock);

    public void Update(float dt, Personality who)
    {
        clock += dt;
        if (script is { Loops: false } s && clock - started >= s.Length)
            Stop();
        if (script == null)
        {
            Fine.Personality = who;
            Walker.Update(dt, RoomWalker.Zeal(Fine));
        }

        nextIdle -= dt;
        if (nextIdle <= 0 && script == null && !Walker.Guided && Walker.Resting)
        {
            nextIdle = 6 + (float)(rng.NextDouble() * 7);
            var some = Walker.TakeCurious() ? new[] { "think", "lookout", "examineself" }
                : who switch
                {
                    Personality.Sleepy => new[] { "@yawn", "stretch", "@scratch" },
                    Personality.Glutton => new[] { "@belly", "think", "@look" },
                    Personality.Playful => new[] { "@hop", "backflip", "twirl", "@kick" },
                    Personality.Shy => new[] { "@fidget", "@groom", "@look" },
                    Personality.Tidy => new[] { "@groom", "examineself", "@look" },
                    _ => new[] { "@sing", "@hop", "@look", "stretch" },
                };
            Do(some[rng.Next(some.Length)]);
        }

        now = Compute();
        var ease = Math.Clamp((clock - fromAt) / 0.2f, 0, 1);
        if (ease < 1)
            now = MogPose.Mix(from, now, ease * ease * (3 - (2 * ease)));
    }

    public MogPose Pose => now;

    private MogPose Compute()
    {
        if (script != null)
        {
            var s = script.At(clock - started);
            if (Walker.Guided)
                s.LookX = Walker.Face;
            return s;
        }

        if (Walker.Walking)
            return MogAnimator.Stride(Walker, clock, Fine);
        var p = MogAnimator.Gaze(MogAnimator.Standing(clock, Fine, false), Walker.Face);
        if (Talking)
        {
            p.Mouth = (clock * 7 % 1) < 0.5f ? Mouth.Open : Mouth.Smile;
            p.HandR = new Vector2(24 + (MathF.Sin(clock * 5) * 3), -40 + (MathF.Cos(clock * 5) * 4));
            p.ReachR = 1;
        }

        return p;
    }
}
