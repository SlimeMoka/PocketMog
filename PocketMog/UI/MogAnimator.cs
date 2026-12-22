using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

public enum Anim
{
    Idle,
    Eat,
    Play,
    Clean,
    Pet,
    Celebrate,
    Comfort,
    Refuse,
    Hatch,
    Evolve,
    Cured,
    TummyAche,
    Yawn,
    Hop,
    LookAround,
    Flutter,
    Dance,
    Cranky,
    Shy,
    Wave,
    Sit,
    Cry,
    Laugh,
    Surprised,

    /// <summary>Imita un emote del juego (ver <see cref="EmoteMoves"/>).</summary>
    Emote,
}

/// <summary>
/// Decide qué hace el moogle en cada momento: acciones (comer, jugar...), estados (dormido,
/// enfermo, triste) y, si no hace nada, pequeñas rutinas según su personalidad. También
/// lleva las partículas (corazones, zetas, notas, burbujas...).
/// </summary>
public sealed class MogAnimator
{
    private readonly Random rng = new();
    private readonly List<Particle> particles = new();
    private float actionStart;
    private float actionLength;
    private float nextIdle = 3;
    private float spawnTimer;

    public float Time { get; private set; }

    public Anim Current { get; private set; } = Anim.Idle;

    /// <summary>Comida o juguete que se dibuja durante la acción.</summary>
    public string? Item { get; private set; }

    /// <summary>Por dónde anda en la casa.</summary>
    public RoomWalker Walker { get; } = new();

    /// <summary>Cuántas cosas ha empezado a hacer (para saber si le han interrumpido).</summary>
    public int Plays { get; private set; }

    public bool Walking { get; private set; }

    public bool AllowWander { get; set; } = true;

    /// <summary>Otro (el huerto) lo mueve: anda y mira hacia este lado (-1 o 1). 0 = quieto.</summary>
    public float ExternalWalk { get; set; }

    /// <summary>Está ocupado con otra cosa (trabajando en el huerto): no hace sus rutinas.</summary>
    public bool Hold { get; set; }

    public MogPose Pose;

    /// <summary>El gesto que está haciendo, si es uno de los escritos.</summary>
    private EmoteScript? script;

    /// <summary>La postura desde la que pasa, sin saltos, a la nueva.</summary>
    private MogPose from;
    private float fromAt = -9;

    /// <summary>Repite el emote mientras tu personaje lo siga haciendo.</summary>
    public bool Looping => Current == Anim.Emote && script is { Loops: true };

    private float T => Time - actionStart;

    private float Progress => actionLength <= 0 ? 1 : Math.Clamp(T / actionLength, 0, 1);

    public void Play(Anim anim, float length, string? item = null)
    {
        Plays++;
        Current = anim;
        actionStart = Time;
        actionLength = length;
        Item = item;
        Walking = false;
        script = anim == Anim.Play ? ToyPlay.Move(item) : Script(anim);
        Blend();
    }

    /// <summary>Hace un emote del juego. Los que se repiten siguen hasta <see cref="StopEmote"/>.</summary>
    public bool PlayEmote(string name)
    {
        if (EmoteMoves.Find(name) is not { } move)
            return false;
        Play(Anim.Emote, move.Loops ? 600 : move.Length);
        script = move;
        return true;
    }

    /// <summary>Tu personaje ha parado: el moogle también.</summary>
    public void StopEmote()
    {
        if (Current != Anim.Emote)
            return;
        Current = Anim.Idle;
        script = null;
        Blend();
    }

    private void Blend()
    {
        from = Pose;
        fromAt = Time;
    }

    private static EmoteScript? Script(Anim anim) => anim switch
    {
        Anim.Clean => EmoteMoves.Find("@clean"),
        Anim.Pet => EmoteMoves.Find("@pet"),
        Anim.Celebrate => EmoteMoves.Find("@celebrate"),
        Anim.Comfort => EmoteMoves.Find("@comfort"),
        Anim.Refuse => EmoteMoves.Find("@refuse"),
        Anim.Hatch => EmoteMoves.Find("@hatch"),
        Anim.Evolve => EmoteMoves.Find("@evolve"),
        Anim.Cured => EmoteMoves.Find("@cured"),
        Anim.TummyAche => EmoteMoves.Find("@tummy"),
        Anim.Yawn => EmoteMoves.Find("@yawn"),
        Anim.Hop => EmoteMoves.Find("@hop"),
        Anim.LookAround => EmoteMoves.Find("@look"),
        Anim.Flutter => EmoteMoves.Find("@flutter"),
        Anim.Dance => EmoteMoves.Find("dance"),
        Anim.Cranky => EmoteMoves.Find("@cranky"),
        Anim.Shy => EmoteMoves.Find("blush"),
        Anim.Wave => EmoteMoves.Find("wave"),
        Anim.Sit => EmoteMoves.Find("groundsit"),
        Anim.Cry => EmoteMoves.Find("cry"),
        Anim.Laugh => EmoteMoves.Find("laugh"),
        Anim.Surprised => EmoteMoves.Find("surprised"),
        _ => null,
    };

    /// <summary>Traduce lo que pasa en la simulación a una animación.</summary>
    public void OnEvent(PetEvent e)
    {
        switch (e.Kind)
        {
            case PetEventKind.Ate:
                Play(Anim.Eat, 2.4f, e.Item);
                break;
            case PetEventKind.Favorite:
                Burst(ParticleKind.Heart, 6);
                break;
            case PetEventKind.Full:
                Play(Anim.Refuse, 1.3f, e.Item);
                break;
            case PetEventKind.TummyAche:
                Play(Anim.TummyAche, 2.5f);
                break;
            case PetEventKind.Played:
                Play(Anim.Play, 3f, e.Item);
                break;
            case PetEventKind.Refused:
                Play(Anim.Refuse, 1.3f);
                break;
            case PetEventKind.Cleaned:
                Play(Anim.Clean, 2.5f);
                break;
            case PetEventKind.Petted:
                Play(Anim.Pet, 1.6f);
                Burst(ParticleKind.Heart, 3);
                break;
            case PetEventKind.Cranky:
                Play(Anim.Cranky, 1.6f);
                break;
            case PetEventKind.Cured:
                Play(Anim.Cured, 2f);
                break;
            case PetEventKind.Hatched:
            case PetEventKind.NewEgg:
                Play(Anim.Hatch, 2f);
                Burst(ParticleKind.Sparkle, 12);
                break;
            case PetEventKind.Grew:
            case PetEventKind.Evolved:
                Play(Anim.Evolve, 3f);
                Burst(ParticleKind.Sparkle, 16);
                break;
            case PetEventKind.Celebrate:
                Play(Anim.Celebrate, 3f);
                Burst(ParticleKind.Sparkle, 10);
                break;
            case PetEventKind.Comfort:
                Play(Anim.Comfort, 3.5f);
                break;
            case PetEventKind.NutsEarned:
                particles.Add(new Particle(ParticleKind.Text, new Vector2(0, -80), new Vector2(0, -18), 1.6f) { Text = $"+{e.Amount}" });
                break;
            case PetEventKind.Bought:
                Play(Anim.Hop, 0.7f);
                break;
        }
    }

    /// <summary>Avanza la animación. <paramref name="afk"/>: el jugador está ausente.</summary>
    public void Update(float dt, PetData pet, bool afk)
    {
        Time += dt;
        UpdateParticles(dt);

        if (Current != Anim.Idle && T >= actionLength)
        {
            Current = Anim.Idle;
            Item = null;
            script = null;
            Blend();
        }

        if (Current == Anim.Emote && pet.Sleeping)
            StopEmote();

        if (pet.Stage != Stage.Egg && !pet.Sleeping && Current == Anim.Idle)
            ChooseIdle(dt, pet, afk);
        else
            Walking = false;

        Pose = Compute(pet, afk);
        var ease = Math.Clamp((Time - fromAt) / 0.2f, 0, 1);
        if (ease < 1)
            Pose = MogPose.Mix(from, Pose, ease * ease * (3 - (2 * ease)));

        // Partículas continuas.
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            spawnTimer = 0.5f;
            if (pet.Sleeping && Current == Anim.Idle)
                particles.Add(new Particle(ParticleKind.Z, new Vector2(14, -60), new Vector2(10, -16), 2.4f));
            else if (Current == Anim.Dance)
                particles.Add(new Particle(ParticleKind.Note, new Vector2(rng.Next(-30, 30), -70), new Vector2(rng.Next(-8, 8), -22), 1.5f));
            else if (Current == Anim.Clean)
                Burst(ParticleKind.Bubble, 3);
            else if (Current == Anim.Comfort && T > 1.8f)
                Burst(ParticleKind.Heart, 1);
            else if (pet.Stage != Stage.Egg && pet.Happiness < 25 && !pet.Sleeping && rng.Next(4) == 0)
                particles.Add(new Particle(ParticleKind.Gloom, new Vector2(rng.Next(-12, 12), -90), new Vector2(0, -4), 2f));
        }
    }

    private void ChooseIdle(float dt, PetData pet, bool afk)
    {
        // Pasear por la habitación.
        if (AllowWander && !pet.Sick)
        {
            Walker.Update(dt, RoomWalker.Zeal(pet));
            Walking = Walker.Walking;
        }
        else
        {
            Walking = !AllowWander && ExternalWalk != 0;
        }

        nextIdle -= dt;
        if (nextIdle > 0 || Hold || (AllowWander && (Walker.Guided || !Walker.Resting)))
            return;
        nextIdle = 4 + (float)(rng.NextDouble() * 5);

        // Se ha parado delante de un mueble: lo mira con calma.
        if (AllowWander && Walker.TakeCurious() && !afk && !pet.Sick && pet.Happiness >= 25 && pet.Energy >= 25)
        {
            PlayEmote(new[] { "think", "examineself", "lookout", "@hop" }[rng.Next(4)]);
            return;
        }

        if (afk || pet.Energy < 25)
        {
            Play(Anim.Yawn, 1.8f);
            return;
        }

        if (pet.Sick || pet.Happiness < 25)
            return;

        // La mitad de las veces, un gesto propio de su personalidad.
        if (rng.Next(2) == 0)
        {
            var habits = pet.Personality switch
            {
                Personality.Sleepy => new[] { "doze", "stretch", "@scratch", "@groom" },
                Personality.Glutton => new[] { "@belly", "think", "@belly", "@scratch" },
                Personality.Playful => new[] { "backflip", "twirl", "@kick", "@sing", "jumpforjoy3" },
                Personality.Shy => new[] { "@fidget", "@groom", "@kick", "think" },
                Personality.Tidy => new[] { "@groom", "examineself", "stretch", "limberup" },
                _ => new[] { "@sing", "@scratch", "stretch", "lookout", "pose" },
            };
            if (PlayEmote(habits[rng.Next(habits.Length)]))
                return;
        }

        // Rutinas según su personalidad: cada una tiene sus favoritas.
        var options = pet.Personality switch
        {
            Personality.Sleepy => new[] { Anim.Yawn, Anim.Yawn, Anim.LookAround, Anim.Hop },
            Personality.Glutton => new[] { Anim.LookAround, Anim.LookAround, Anim.Hop, Anim.Yawn },
            Personality.Playful => new[] { Anim.Hop, Anim.Flutter, Anim.Dance, Anim.Hop },
            Personality.Shy => new[] { Anim.Shy, Anim.LookAround, Anim.Shy, Anim.Hop },
            Personality.Tidy => new[] { Anim.Flutter, Anim.LookAround, Anim.Hop, Anim.Clean },
            _ => new[] { Anim.Dance, Anim.Hop, Anim.Flutter, Anim.LookAround },
        };
        var pick = options[rng.Next(options.Length)];
        var length = pick switch
        {
            Anim.Dance => 3.4f,
            Anim.Clean => 1.9f,
            _ => Script(pick)?.Length ?? 2.2f,
        };
        Play(pick, length);
    }

    private MogPose Compute(PetData pet, bool afk)
    {
        var t = Time;
        if (pet.Stage == Stage.Egg)
        {
            var egg = MogPose.Neutral;
            egg.Bob = MathF.Sin(t * 2) * 1.5f;
            egg.Squash = MathF.Sin(t * 2) * 0.03f;
            egg.Tilt = Current is Anim.Pet or Anim.Hatch ? MathF.Sin(T * 18) * 0.2f * (1 - Progress) : MathF.Sin(t * 1.5f) * 0.08f;
            egg.Wing = MathF.Sin(t * 6) * 0.3f;
            return egg;
        }

        if (Current == Anim.Eat)
            return Eating(pet);
        if (Current != Anim.Idle && script != null)
        {
            var p = script.At(T);
            if (p.Eyes == Eyes.Open && Blinking(t))
                p.Eyes = Eyes.Closed;

            // Con otro moogle, se vuelve hacia él.
            if (AllowWander && Walker.Guided)
                p.LookX = Walker.Face;
            return p;
        }

        if (pet.Sleeping)
            return Asleep(t);
        if (Walking)
            return AllowWander ? Stride(Walker, t, pet) : Walk(t, MathF.Sign(ExternalWalk), pet);
        var still = Standing(t, pet, afk);
        return AllowWander ? Gaze(still, Walker.Face) : still;
    }

    /// <summary>Un parpadeo cada pocos segundos, y a veces dos seguidos.</summary>
    private static bool Blinking(float t)
    {
        var k = t % 3.7f;
        return k < 0.12f || ((int)(t / 3.7f) % 3 == 1 && k is > 0.26f and < 0.37f);
    }

    /// <summary>De pie y sin hacer nada: respira, cambia el peso de pie, ladea la cabeza y mira alrededor. Se le nota lo que le pasa.</summary>
    internal static MogPose Standing(float t, PetData pet, bool afk)
    {
        var p = MogPose.Neutral;
        var breath = MathF.Sin(t * 2);
        var weight = MathF.Sin(t * 0.55f);
        p.Eyes = Eyes.Open;
        p.Mouth = Mouth.Smile;
        p.Squash = breath * 0.025f;
        p.HeadY = breath * 0.7f;
        p.Tilt = weight * 0.022f;
        p.HeadTilt = MathF.Sin((t * 0.55f) - 0.7f) * 0.045f;
        p.ArmL = p.ArmR = 0.6f + (breath * 0.8f);
        p.Wing = (MathF.Sin(t * 3) * 0.13f) + (t % 7 < 0.9f ? MathF.Sin(t * 26) * 0.35f : 0);
        p.Sway = MathF.Sin(t * 1.6f) * 0.25f;

        // De vez en cuando echa una mirada a un lado.
        var look = t % 9;
        if (look is > 5 and < 7)
        {
            var side = (int)(t / 9) % 2 == 0 ? 1 : -1;
            var k = Math.Min(1, Math.Min(look - 5, 7 - look) * 5);
            p.LookX = side * k;
            p.HeadTilt += side * k * 0.04f;
        }

        if (pet.Sick)
        {
            p.Eyes = Eyes.Half;
            p.Mouth = Mouth.Wavy;
            p.Brow = -0.8f;
            p.Dip = 2;
            p.HeadY = 3 + (MathF.Sin(t) * 1.2f);
            p.HeadTilt = MathF.Sin(t * 0.9f) * 0.09f;
            p.Tilt = MathF.Sin(t * 0.9f) * 0.05f;
            p.Sway = 0.5f;
            p.Wing = -0.3f;
            p.Blush = 1.5f;
        }
        else if (pet.Happiness < 25)
        {
            p.Eyes = Eyes.Sad;
            p.Mouth = Mouth.Frown;
            p.Brow = -0.6f;
            p.HeadY = 4 + (breath * 0.6f);
            p.LookY = 0.6f;
            p.Sway = 0.7f + (MathF.Sin(t) * 0.1f);
            p.Wing = -0.3f;

            // Da pataditas al suelo.
            if (t % 6 < 1.6f)
                p.FootR = new Vector2(MathF.Sin(t * 8) * 2, -1);
        }
        else if (pet.Hunger < 30)
        {
            // Se agarra la tripa, que ruge cada pocos segundos.
            p.Eyes = Eyes.Sad;
            p.Mouth = Mouth.Open;
            p.HandL = new Vector2(-7, -19);
            p.HandR = new Vector2(7, -19);
            p.ReachL = p.ReachR = 1;
            p.HeadY = 2;
            var phase = t % 3.2f;
            if (phase < 0.8f)
            {
                p.Squash = MathF.Sin(phase * 30) * 0.03f;
                p.LookY = 0.8f;
                p.HeadY = 4;
            }
        }
        else if (afk || pet.Energy < 20)
        {
            // Cabezadas: se le cae la cabeza y se despierta de golpe.
            var nod = t % 4f;
            var k = nod < 2.6f ? nod / 2.6f : Math.Max(0, 1 - ((nod - 2.6f) / 0.16f));
            p.Eyes = nod is > 2.6f and < 3.1f ? Eyes.Wide : k > 0.6f ? Eyes.Closed : Eyes.Half;
            p.Mouth = Mouth.Flat;
            p.HeadY = k * k * 9;
            p.LookY = k * 0.9f;
            p.HeadTilt = k * 0.13f;
            p.Tilt = k * 0.05f;
            p.Sway = 0.4f;
            p.Wing = -0.25f;
        }
        else if (pet.Hygiene < 35)
        {
            // Le pica: se rasca.
            p.Mouth = Mouth.Wavy;
            p.Sway = MathF.Sin(t * 5) * 0.15f;
            if (t % 5 < 2)
            {
                p.HandL = new Vector2(-16 + (MathF.Sin(t * 22) * 2), -22 + (MathF.Cos(t * 22) * 2));
                p.ReachL = 1;
                p.Tilt = 0.05f;
                p.Eyes = Eyes.Tight;
            }
        }

        if (p.Eyes == Eyes.Open && Blinking(t))
            p.Eyes = Eyes.Closed;
        return p;
    }

    /// <summary>Anda por la casa: el paso va con lo que avanza y, si tiene prisa, da saltitos.</summary>
    internal static MogPose Stride(RoomWalker w, float t, PetData pet)
    {
        var p = Walk(w.Step / 0.9f, w.Face, pet, 0.9f);
        p.Eyes = Blinking(t) ? Eyes.Closed : Eyes.Open;
        p.Jump *= 1 + (w.Rush * 2.4f);
        p.Tilt += w.Face * w.Rush * 0.09f;
        p.FootL *= 1 + (w.Rush * 0.5f);
        p.FootR *= 1 + (w.Rush * 0.5f);
        p.Wing *= 1 + (w.Rush * 1.6f);
        if (w.Rush > 0.4f && pet.Happiness >= 25)
            p.Mouth = Mouth.Open;
        return p;
    }

    /// <summary>De pie mirando hacia un lado: mueve los ojos y ladea un poco la cabeza.</summary>
    internal static MogPose Gaze(MogPose p, float face)
    {
        if (MathF.Abs(face) < 0.02f)
            return p;
        p.LookX = (p.LookX * (1 - MathF.Abs(face))) + (face * 0.9f);
        p.HeadTilt += face * 0.035f;
        return p;
    }

    /// <summary>Anda: levanta un pie y luego el otro, y balancea los brazos al contrario.</summary>
    private static MogPose Walk(float t, float side, PetData pet, float beat = 9)
    {
        var p = MogPose.Neutral;
        var s = MathF.Sin(t * beat);
        p.Eyes = Blinking(t) ? Eyes.Closed : Eyes.Open;
        p.Mouth = pet.Happiness < 25 ? Mouth.Frown : Mouth.Smile;
        p.Spin = side * 0.045f;
        p.Jump = MathF.Abs(s) * 2.2f;
        p.Squash = (0.5f - MathF.Abs(s)) * 0.035f;
        p.Tilt = (side * 0.04f) + (s * 0.045f);
        p.HeadTilt = -s * 0.03f;
        p.HeadX = side * 1.4f;
        p.LookX = side;
        p.FootL = new Vector2(side * s * 4, -MathF.Max(0, MathF.Cos(t * beat)) * 5);
        p.FootR = new Vector2(-side * s * 4, -MathF.Max(0, -MathF.Cos(t * beat)) * 5);
        p.HandL = new Vector2(-21 - (side * s * 3.4f), -24 - (MathF.Abs(s) * 2));
        p.HandR = new Vector2(21 + (side * s * 3.4f), -24 - (MathF.Abs(s) * 2));
        p.ReachL = p.ReachR = 1;
        p.Wing = MathF.Sin(t * beat) * 0.2f;
        p.Sway = (-side * 0.25f) + (MathF.Sin((t * beat) - 1) * 0.2f);
        return p;
    }

    /// <summary>Dormido: sentadito, con la cabeza ladeada, respirando hondo.</summary>
    private static MogPose Asleep(float t)
    {
        var p = MogPose.Neutral;
        var breath = MathF.Sin(t * 1.2f);
        p.Eyes = Eyes.Closed;
        p.Mouth = breath > 0.5f ? Mouth.Ooh : Mouth.None;
        p.Sit = 1;
        p.Dip = 1.5f;
        p.Squash = breath * 0.045f;
        p.HeadTilt = 0.13f + (breath * 0.02f);
        p.HeadX = 2;
        p.HeadY = 5 + (breath * 1.2f);
        p.HandL = new Vector2(-9, -15);
        p.HandR = new Vector2(9, -15);
        p.ReachL = p.ReachR = 1;
        p.Wing = -0.4f;
        p.Sway = 0.6f + (breath * 0.08f);
        p.Blush = 0.9f;
        return p;
    }

    /// <summary>Come en tres bocados: se la acerca, muerde y mastica con gusto. <see cref="Eaten"/> dice cuánto queda.</summary>
    private MogPose Eating(PetData pet)
    {
        var p = MogPose.Neutral;
        var bite = Progress * 3.4f;
        var k = bite % 1;
        p.Free = true;
        p.Blush = 1;
        p.Sway = MathF.Sin(T * 4) * 0.3f;
        p.Wing = MathF.Sin(T * 5) * 0.2f;
        if (bite >= 3)
        {
            // Se acabó: se relame.
            p.Eyes = Eyes.Happy;
            p.Mouth = Mouth.Tongue;
            p.Blush = 1.5f;
            p.HandR = new Vector2(8, -19);
            p.ReachR = Math.Max(0, 1 - (k * 2.5f));
            return p;
        }

        var near = k < 0.3f ? k / 0.3f : Math.Max(0, 1 - ((k - 0.36f) / 0.2f));
        near = near * near * (3 - (2 * near));
        p.HandR = Vector2.Lerp(new Vector2(17, -28), new Vector2(9, -29), near);
        p.HandL = new Vector2(-12, -25);
        p.ReachL = p.ReachR = 1;
        p.LookX = 0.7f * (1 - near);
        p.LookY = 0.3f;
        p.HeadY = near * 2.4f;
        p.HeadTilt = near * 0.07f;
        if (k < 0.34f)
        {
            p.Eyes = Eyes.Open;
            p.Mouth = Mouth.Shout;
        }
        else
        {
            p.Eyes = bite < 1 && pet.Personality != Personality.Glutton ? Eyes.Open : Eyes.Happy;
            p.Mouth = Mouth.Chew;
            p.Chew = MathF.Abs(MathF.Sin(T * 12));
            p.HeadY += MathF.Sin(T * 24) * 0.6f;
        }

        return p;
    }

    /// <summary>Lo que queda de la comida (de 1 a 0), bocado a bocado.</summary>
    private float Eaten
    {
        get
        {
            var bite = Progress * 3.4f;
            return bite < 0.34f ? 1 : bite < 1.34f ? 0.82f : bite < 2.34f ? 0.6f : 0;
        }
    }

    // ---------------- Efectos ----------------

    /// <summary>Tiene algo en las manos (comida o un juguete): los accesorios de mano se guardan mientras tanto.</summary>
    public bool HandsFull => Current is Anim.Eat or Anim.Play && Item != null;

    /// <summary>Lo que lleva en las manos y las partículas. <paramref name="vg"/> con origen en los pies del moogle.</summary>
    public void DrawEffects(Vg vg, PetData pet, MogLook? look = null)
    {
        var height = MogPainter.HeightOf(pet.Stage);
        var size = pet.Stage switch
        {
            Stage.Baby => 0.62f,
            Stage.Child => 0.76f,
            Stage.Teen => 0.88f,
            _ => 1f,
        };
        var lift = (Pose.Bob - Pose.Jump) * size;

        if (Current == Anim.Eat && Item != null)
        {
            // La comida, en la mano: con cada bocado queda menos.
            var hand = look is { } l ? MogPainter.HandsAt(l, Pose) : (Left: Vector2.Zero, Right: new Vector2(24 * size, -(height * 0.42f) + lift), R: 6 * size);
            var left = Eaten;
            if (left > 0)
            {
                ItemPainter.Food(vg.At(hand.Right + new Vector2(-3 * size, -10 * size * left), -0.12f, 0.75f * left * MathF.Max(0.8f, size)), Item, Time);
                if (look is { } mog)
                    TacklePainter.Fist(vg, mog, hand.Right, hand.R, Time);
            }
        }
        else if (Current == Anim.Refuse && Item != null)
        {
            var f = vg;
            f.Origin = vg.P(34 * size, -(height * 0.3f));
            f.Scale *= 0.7f;
            ItemPainter.Food(f, Item, Time);
        }
        else if (Current == Anim.Play && Item != null)
        {
            if (look is { } player)
                ToyPlay.Draw(vg, player, Pose, Item, T, Time, size);
            else
                ItemPainter.Toy(vg.At(new Vector2(36 * size, -14), 0, 0.8f), Item, Time);
        }

        if (Current == Anim.Evolve)
        {
            var r = 30 + (Progress * 50);
            for (var i = 0; i < 10; i++)
            {
                var a = (i * MathF.Tau / 10) + (Time * 2);
                vg.Star(MathF.Cos(a) * r, (-height * 0.5f) + (MathF.Sin(a) * r * 0.6f), 4, Vg.Col(255, 240, 150, (int)(255 * (1 - Progress))), Time);
            }
        }

        if (pet.Stage != Stage.Egg && !pet.Sleeping)
            DrawNeeds(vg, pet, height, size, lift);

        foreach (var pt in particles)
        {
            var a = Math.Clamp(1 - (pt.Age / pt.Life), 0, 1);
            var x = pt.Pos.X * size;
            var y = pt.Pos.Y * size;
            switch (pt.Kind)
            {
                case ParticleKind.Heart:
                    vg.Heart(x, y, 5, Vg.Col(235, 90, 130, (int)(255 * a)));
                    break;
                case ParticleKind.Z:
                    vg.Text(x, y, "z", Vg.Col(90, 120, 200, (int)(255 * a)), 14 + (pt.Age * 4));
                    break;
                case ParticleKind.Note:
                    PaissaPainter.NoteAt(vg, x, y, Vg.Col(130, 90, 180, (int)(255 * a)), 16);
                    break;
                case ParticleKind.Sparkle:
                    vg.Star(x, y, 4 * a + 1, Vg.Col(255, 230, 120, (int)(255 * a)), pt.Age * 4);
                    break;
                case ParticleKind.Bubble:
                    vg.Circle(x, y, 3 + (pt.Age * 2), Vg.Col(200, 235, 255, (int)(90 * a)), Vg.Col(150, 210, 255, (int)(220 * a)), 1);
                    break;
                case ParticleKind.Gloom:
                    vg.Ellipse(x, y, 9, 5, Vg.Col(120, 120, 140, (int)(150 * a)));
                    vg.Line(x - 4, y + 5, x - 5, y + 10, Vg.Col(120, 140, 200, (int)(200 * a)), 1.2f);
                    vg.Line(x + 3, y + 5, x + 2, y + 11, Vg.Col(120, 140, 200, (int)(200 * a)), 1.2f);
                    break;
                case ParticleKind.Text:
                    vg.Text(x - 10, y, pt.Text ?? string.Empty, Vg.Col(170, 110, 30, (int)(255 * a)), 16);
                    break;
            }
        }
    }


    /// <summary>
    /// Lo que necesita se ve sin que lo diga: moscas y olor si está sucio, tripa que ruge si tiene hambre,
    /// gotas de sudor y mareo si está malito, y cabezadas con «z» si se cae de sueño.
    /// </summary>
    private void DrawNeeds(Vg vg, PetData pet, float height, float size, float lift)
    {
        var t = Time;
        var headY = (-height * 0.72f) + lift;
        var bellyY = (-height * 0.28f) + lift;

        // Sucio: moscas que dan vueltas, rayitas de olor y manchitas.
        if (pet.Hygiene < 35)
        {
            var dirt = Math.Clamp((35 - pet.Hygiene) / 35f, 0.3f, 1f);
            var stink = Vg.Col(140, 170, 90, (int)(170 * dirt));
            for (var s = -1; s <= 1; s += 2)
            {
                var x0 = s * 30 * size;
                var wob = MathF.Sin((t * 3) + s) * 3;
                vg.Curve(x0, bellyY, x0 + wob + (s * 4), bellyY - 12, x0 - wob, bellyY - 24, stink, 1.6f);
            }

            var flies = pet.Hygiene < 15 ? 3 : 2;
            for (var i = 0; i < flies; i++)
            {
                var a = (t * (2.2f + (i * 0.7f))) + (i * 2.1f);
                var fx = MathF.Cos(a) * 30 * size;
                var fy = headY - (20 * size) + (MathF.Sin(a * 1.7f) * 10 * size);
                vg.Circle(fx, fy, 1.8f, Vg.Col(40, 40, 45));
                var flap = MathF.Abs(MathF.Sin(t * 40)) * 2;
                vg.Ellipse(fx - 1.5f, fy - 1.5f - flap, 1.6f, 1, Vg.Col(220, 230, 255, 170));
                vg.Ellipse(fx + 1.5f, fy - 1.5f - flap, 1.6f, 1, Vg.Col(220, 230, 255, 170));
            }

            var spot = Vg.Col(140, 110, 80, (int)(110 * dirt));
            vg.Ellipse(-9 * size, bellyY + (2 * size), 3.5f, 2.2f, spot);
            vg.Ellipse(8 * size, bellyY - (6 * size), 2.6f, 1.8f, spot);
            vg.Ellipse(-14 * size, headY + (8 * size), 2.4f, 1.6f, spot);
        }

        // Hambre: la tripa ruge cada pocos segundos.
        if (pet.Hunger < 30)
        {
            var phase = t % 3.2f;
            if (phase < 0.8f)
            {
                var a = (int)(220 * MathF.Sin(phase / 0.8f * MathF.PI));
                var col = Vg.Col(230, 150, 60, a);
                for (var s = -1; s <= 1; s += 2)
                {
                    var x = s * 26 * size;
                    vg.Arc(x, bellyY, 5, 6, s < 0 ? MathF.PI * 0.6f : -MathF.PI * 0.4f, s < 0 ? MathF.PI * 1.4f : MathF.PI * 0.4f, col, 1.6f);
                    vg.Arc(x + (s * 4), bellyY, 8, 9, s < 0 ? MathF.PI * 0.6f : -MathF.PI * 0.4f, s < 0 ? MathF.PI * 1.4f : MathF.PI * 0.4f, col, 1.4f);
                }
            }
        }

        // Malito: gotitas de sudor y un remolino de mareo sobre la cabeza.
        if (pet.Sick)
        {
            var drop = (t * 0.8f) % 1f;
            vg.Ellipse(20 * size, headY - (4 * size) + (drop * 14), 2.2f, 3.2f, Vg.Col(130, 190, 250, (int)(230 * (1 - drop))));
            var top = headY - (34 * size);
            for (var i = 0; i < 3; i++)
            {
                var a = (t * 3) + (i * MathF.Tau / 3);
                vg.Star(MathF.Cos(a) * 14 * size, top + (MathF.Sin(a) * 4 * size), 3, Vg.Col(200, 230, 120), a);
            }
        }

        // Muerto de sueño (despierto): da cabezadas y se le escapa alguna «z».
        if (pet.Energy < 20 && Current == Anim.Idle && (t % 5f) < 0.05f)
            particles.Add(new Particle(ParticleKind.Z, new Vector2(16, -height * 0.85f), new Vector2(8, -14), 1.8f));
    }
    private void Burst(ParticleKind kind, int count)
    {
        if (count == 0)
        {
            if (rng.Next(20) == 0)
                particles.Add(new Particle(kind, new Vector2(rng.Next(-20, 40), -70), new Vector2(rng.Next(-6, 6), -20), 1.4f));
            return;
        }

        for (var i = 0; i < count; i++)
        {
            var pos = new Vector2(rng.Next(-30, 30), rng.Next(-80, -20));
            var vel = new Vector2(rng.Next(-20, 20), rng.Next(-35, -10));
            particles.Add(new Particle(kind, pos, vel, 1.2f + (float)rng.NextDouble()));
        }
    }

    private void UpdateParticles(float dt)
    {
        for (var i = particles.Count - 1; i >= 0; i--)
        {
            var p = particles[i];
            p.Age += dt;
            p.Pos += p.Vel * dt;
            if (p.Kind == ParticleKind.Z)
                p.Pos.X += MathF.Sin(p.Age * 3) * 0.3f;
            if (p.Age >= p.Life)
                particles.RemoveAt(i);
            else
                particles[i] = p;
        }

        if (particles.Count > 120)
            particles.RemoveRange(0, particles.Count - 120);
    }

    private enum ParticleKind
    {
        Heart,
        Z,
        Note,
        Sparkle,
        Bubble,
        Gloom,
        Text,
    }

    private struct Particle
    {
        public ParticleKind Kind;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float Age;
        public string? Text;

        public Particle(ParticleKind kind, Vector2 pos, Vector2 vel, float life)
        {
            Kind = kind;
            Pos = pos;
            Vel = vel;
            Life = life;
            Age = 0;
            Text = null;
        }
    }
}
