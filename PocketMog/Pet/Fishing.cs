using System;
using System.Collections.Generic;
using PocketMog.UI;

namespace PocketMog.Pet;

public enum FishingPhase
{
    /// <summary>Caña preparada: se ven las sombras y se espera a que mantenga pulsado.</summary>
    Ready,

    /// <summary>La fuerza sube y baja mientras se mantiene pulsado; al soltar, se lanza.</summary>
    Power,
    Flying,

    /// <summary>El corcho flota. Puede haber picotazos de mentira.</summary>
    Waiting,

    /// <summary>Ha picado de verdad: hay que pulsar ya.</summary>
    Bite,

    /// <summary>Tira y afloja: mantener recoge y tensa; soltar afloja.</summary>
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

/// <summary>Cosas que pasan, para los sonidos y las salpicaduras.</summary>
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

    /// <summary>El pompón de la caña salva el hilo.</summary>
    Save,
}

/// <summary>
/// La pesca, sin dibujo: lanzar midiendo la fuerza, esperar al picotazo de verdad y cansar al pez con el hilo en la zona verde
/// (la dorada recoge más y hace que la pieza salga más grande). Cada pez pelea según su carácter.
/// </summary>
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

    /// <summary>Lo que lleva; se puede cambiar entre un lanzamiento y otro.</summary>
    public FishingGear Gear { get; set; }

    /// <summary>El cebo de este lanzamiento.</summary>
    public BaitDef? Bait { get; private set; }

    /// <summary>El pompón ya ha salvado el hilo con este pez.</summary>
    public bool Saved { get; private set; }

    /// <summary>Segundos desde que lo salvó (para el aviso).</summary>
    public float SavedFor { get; private set; } = 99;

    public FishingPhase Phase { get; private set; }

    /// <summary>Segundos que lleva en la fase.</summary>
    public float Clock { get; private set; }

    public List<FishShadow> Shadows { get; } = new();

    /// <summary>Lo que ha pasado desde la última vez que se miró.</summary>
    public Queue<FishingCue> Cues { get; } = new();

    /// <summary>Fuerza del lanzamiento (0-1): lo lejos que cae.</summary>
    public float Power { get; private set; }

    /// <summary>El pez que se ha acercado al corcho.</summary>
    public FishShadow? Target { get; private set; }

    public FishDef? Fish => Target?.Fish;

    /// <summary>Le ha caído cerca: viene enseguida.</summary>
    public bool GoodCast { get; private set; }

    public bool Perfect { get; private set; }

    /// <summary>Picotazo de mentira en marcha (0-1, para mover el corcho).</summary>
    public float Nibble { get; private set; }

    /// <summary>Tensión del hilo (0 flojo - 1 a punto de partirse).</summary>
    public float Tension { get; private set; }

    /// <summary>Centro y medio ancho de la zona verde; la dorada es la parte del medio (más o menos ancha según la caña).</summary>
    public float Zone { get; private set; }

    public float Half { get; private set; }

    /// <summary>Lo que lleva recogido (1 = en la orilla).</summary>
    public float Progress { get; private set; }

    public bool InZone => MathF.Abs(Tension - Zone) <= Half;

    public bool InGold => MathF.Abs(Tension - Zone) <= Half * Gear.Rod.Gold;

    /// <summary>Peligro: el hilo a punto de partirse (0-1) y el pez a punto de soltarse (0-1).</summary>
    public float Danger => Math.Clamp(strain / StrainLimit, 0, 1);

    public float Loose => Math.Clamp(slack / SlackLimit, 0, 1);

    /// <summary>Salto fuera del agua en marcha (0-1; 0 = no salta).</summary>
    public float Leap { get; private set; }

    public bool Reeling { get; private set; }

    public FishingLoss Loss { get; private set; }

    /// <summary>Lo bien que se ha pescado (0-1): enganche a tiempo y rato en la zona dorada.</summary>
    public float Skill => Math.Clamp((Perfect ? 0.25f : 0) + (fightTime <= 0 ? 0 : goldTime / fightTime * 1.05f), 0, 1);

    /// <summary>Segundos que se tiene para enganchar.</summary>
    public float BiteWindow => (Difficulty switch { GameDifficulty.Easy => 1.7f, GameDifficulty.Hard => 0.85f, _ => 1.2f }) * (Fish?.Mood == FishMood.Nervous ? 0.85f : 1);

    private float Ease => Difficulty switch { GameDifficulty.Easy => 1.35f, GameDifficulty.Hard => 0.84f, _ => 1f };

    private float StrainLimit => 1.1f * Ease * (1 + Gear.Rod.Line);

    private float SlackLimit => 1.8f * Ease * (1 + Gear.Rod.Line);

    /// <summary>Un fotograma. <paramref name="held"/>: el botón está pulsado; <paramref name="pressed"/>: se acaba de pulsar.</summary>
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

    /// <summary>Después de una captura o de que se escape: a preparar otro lanzamiento.</summary>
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

    /// <summary>Un tirón que no es del pez: el vaivén de la barca con tormenta.</summary>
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

        // Los raros nadan más lejos, donde cuesta más acertar.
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

        // El cebo puede atraer a uno más raro que el que andaba por allí.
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
        // Se acerca nadando hasta el corcho.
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

        // El hilo: al recoger se tensa y al soltar se afloja. El tirón del pez se va apagando solo.
        var pull = mood == FishMood.Strong ? 0.1f : 0;
        Tension += ((held ? 0.62f + pull : -0.58f) + kick) * dt;
        kick *= MathF.Exp(-dt * 3.2f);

        // La zona se mueve según el carácter del pez.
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

        // Tirones, saltos y zambullidas de vez en cuando.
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

        // Se va cansando: la zona se ensancha poco a poco.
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
            // ¡Kupó! El pompón vuelve a poner el hilo en su sitio.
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

/// <summary>Un pez que nada bajo el agua. Las distancias van de 0 (la orilla) a 1 (lo más lejos que se llega).</summary>
public sealed class FishShadow
{
    public FishShadow(FishDef fish) => Fish = fish;

    public FishDef Fish { get; }

    public float Home { get; set; }

    public float At { get; set; }

    /// <summary>Un poco más arriba o abajo que los demás (-1 a 1).</summary>
    public float Lane { get; set; }

    public float Beat { get; set; }

    public float Size { get; set; }

    public bool Right { get; set; }

    /// <summary>Aparece poco a poco.</summary>
    public float Seen { get; set; }
}
