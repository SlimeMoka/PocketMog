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
    private float nextBlink = 2;
    private float spawnTimer;
    private float wanderTarget;

    public float Time { get; private set; }

    public Anim Current { get; private set; } = Anim.Idle;

    /// <summary>Comida o juguete que se dibuja durante la acción.</summary>
    public string? Item { get; private set; }

    /// <summary>Posición horizontal en la habitación (-1 a 1).</summary>
    public float X { get; private set; }

    public bool Walking { get; private set; }

    public bool AllowWander { get; set; } = true;

    /// <summary>Otro (el huerto) lo mueve: anda y mira hacia este lado (-1 o 1). 0 = quieto.</summary>
    public float ExternalWalk { get; set; }

    /// <summary>Está ocupado con otra cosa (trabajando en el huerto): no hace sus rutinas.</summary>
    public bool Hold { get; set; }

    public MogPose Pose;

    private float T => Time - actionStart;

    private float Progress => actionLength <= 0 ? 1 : Math.Clamp(T / actionLength, 0, 1);

    public void Play(Anim anim, float length, string? item = null)
    {
        Current = anim;
        actionStart = Time;
        actionLength = length;
        Item = item;
        Walking = false;
    }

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
        }

        if (pet.Stage != Stage.Egg && !pet.Sleeping && Current == Anim.Idle)
            ChooseIdle(dt, pet, afk);
        else
            Walking = false;

        Pose = Compute(pet, afk);

        // Partículas continuas.
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            spawnTimer = 0.5f;
            if (pet.Sleeping && Current == Anim.Idle)
                particles.Add(new Particle(ParticleKind.Z, new Vector2(14, -60), new Vector2(10, -16), 2.4f));
            else if (Current is Anim.Dance or Anim.Celebrate)
                particles.Add(new Particle(ParticleKind.Note, new Vector2(rng.Next(-30, 30), -70), new Vector2(rng.Next(-8, 8), -22), 1.5f));
            else if (Current == Anim.Clean)
                Burst(ParticleKind.Bubble, 3);
            else if (Current == Anim.Comfort && T > 1.8f)
                Burst(ParticleKind.Heart, 1);
            else if (Current == Anim.Cry)
            {
                particles.Add(new Particle(ParticleKind.Bubble, new Vector2(-12, -62), new Vector2(-14, 30), 0.8f));
                particles.Add(new Particle(ParticleKind.Bubble, new Vector2(12, -62), new Vector2(14, 30), 0.8f));
            }
            else if (Current == Anim.Laugh)
                particles.Add(new Particle(ParticleKind.Text, new Vector2(rng.Next(10, 30), -80), new Vector2(6, -20), 1f) { Text = PocketMog.Localization.Loc.T("emote.laugh_text") });
            else if (Current == Anim.Surprised && T < 0.6f)
                particles.Add(new Particle(ParticleKind.Text, new Vector2(20, -95), new Vector2(0, -12), 0.9f) { Text = "!" });
            else if (pet.Stage != Stage.Egg && pet.Happiness < 25 && !pet.Sleeping && rng.Next(4) == 0)
                particles.Add(new Particle(ParticleKind.Gloom, new Vector2(rng.Next(-12, 12), -90), new Vector2(0, -4), 2f));
        }
    }

    private void ChooseIdle(float dt, PetData pet, bool afk)
    {
        // Pasear por la habitación.
        if (AllowWander && !pet.Sick)
        {
            var diff = wanderTarget - X;
            if (MathF.Abs(diff) > 0.02f)
            {
                Walking = true;
                X += MathF.Sign(diff) * MathF.Min(MathF.Abs(diff), 0.13f * dt);
            }
            else
            {
                Walking = false;
            }
        }
        else
        {
            Walking = ExternalWalk != 0;
        }

        nextIdle -= dt;
        if (nextIdle > 0 || Hold)
            return;
        nextIdle = 4 + (float)(rng.NextDouble() * 5);

        if (AllowWander && rng.Next(3) == 0)
        {
            wanderTarget = ((float)rng.NextDouble() * 1.3f) - 0.65f;
            return;
        }

        if (afk || pet.Energy < 25)
        {
            Play(Anim.Yawn, 1.8f);
            return;
        }

        if (pet.Sick || pet.Happiness < 25)
            return;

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
            Anim.Hop => 0.8f,
            Anim.Dance => 3f,
            Anim.Flutter => 2f,
            Anim.Clean => 1.6f,
            _ => 2.2f,
        };
        Play(pick, length);
    }

    private MogPose Compute(PetData pet, bool afk)
    {
        var t = Time;
        var p = MogPose.Neutral;
        p.Bob = MathF.Sin(t * 2) * 1.5f;
        p.Squash = MathF.Sin(t * 2) * 0.03f;
        p.Wing = MathF.Sin(t * 3) * 0.15f;
        p.Sway = MathF.Sin(t * 1.6f) * 0.25f;
        p.Eyes = Eyes.Open;
        p.Mouth = Mouth.Smile;

        nextBlink -= 1f / 60;
        var blinking = (t % 3.7f) < 0.13f;

        if (pet.Stage == Stage.Egg)
        {
            p.Tilt = MathF.Sin(t * 1.5f) * 0.08f;
            if (Current is Anim.Pet or Anim.Hatch)
                p.Tilt = MathF.Sin(T * 18) * 0.2f * (1 - Progress);
            p.Wing = MathF.Sin(t * 6) * 0.3f;
            return p;
        }

        if (Walking)
        {
            p.Bob = -MathF.Abs(MathF.Sin(t * 8)) * 3;
            p.Tilt = MathF.Sin(t * 8) * 0.06f;
            p.Wing = MathF.Sin(t * 10) * 0.25f;
            p.LookX = AllowWander ? MathF.Sign(wanderTarget - X) : MathF.Sign(ExternalWalk);
        }

        // Estados que duran.
        if (pet.Sleeping && Current == Anim.Idle)
        {
            p.Eyes = Eyes.Closed;
            p.Mouth = Mouth.None;
            p.Squash = MathF.Sin(t * 1.2f) * 0.06f;
            p.Bob = 0;
            p.Wing = -0.4f;
            p.Sway = 0.6f;
            p.Tilt = 0.12f;
            p.Blush = 0.9f;
            return p;
        }

        if (Current == Anim.Idle)
        {
            if (pet.Sick)
            {
                p.Eyes = Eyes.Half;
                p.Mouth = Mouth.Frown;
                p.Bob = MathF.Sin(t) * 1;
                p.Sway = 0.5f;
                p.Wing = -0.3f;
            }
            else if (pet.Happiness < 25)
            {
                p.Eyes = Eyes.Sad;
                p.Mouth = Mouth.Frown;
                p.Sway = 0.7f + (MathF.Sin(t) * 0.1f);
                p.Wing = -0.3f;
            }
            else if (pet.Hunger < 30)
            {
                // Se agarra la tripa, que ruge cada pocos segundos.
                p.Eyes = Eyes.Sad;
                p.Mouth = Mouth.Open;
                p.ArmL = p.ArmR = -3;
                var phase = t % 3.2f;
                if (phase < 0.8f)
                    p.Squash = MathF.Sin(phase * 30) * 0.03f;
            }
            else if (afk || pet.Energy < 20)
            {
                // Cabezadas: se le cae la cabeza y se despierta de golpe.
                p.Eyes = Eyes.Half;
                p.Mouth = Mouth.Flat;
                var nod = t % 4f;
                p.Tilt = nod < 2.5f ? nod / 2.5f * 0.18f : Math.Max(0, 0.18f * (1 - ((nod - 2.5f) / 0.2f)));
                p.Sway = 0.4f;
                p.Wing = -0.25f;
            }
            else if (pet.Hygiene < 35)
            {
                p.Mouth = Mouth.Frown;
                p.Sway = MathF.Sin(t * 5) * 0.15f;
            }

            if (blinking && p.Eyes == Eyes.Open)
                p.Eyes = Eyes.Closed;
            return p;
        }

        var k = T;
        var prog = Progress;
        switch (Current)
        {
            case Anim.Eat:
                p.Mouth = Mouth.Chew;
                p.Chew = MathF.Abs(MathF.Sin(k * 9));
                p.Eyes = k > 0.6f ? Eyes.Happy : Eyes.Open;
                p.ArmL = p.ArmR = 7;
                p.Bob = MathF.Sin(k * 9) * 0.8f;
                break;
            case Anim.Play:
                p.Jump = MathF.Abs(MathF.Sin(k * 6)) * 12;
                p.Eyes = Eyes.Happy;
                p.Mouth = Mouth.Open;
                p.ArmL = p.ArmR = 10;
                p.Wing = MathF.Sin(k * 18) * 0.6f;
                p.Sway = MathF.Sin(k * 6) * 0.5f;
                break;
            case Anim.Clean:
                p.Eyes = Eyes.Closed;
                p.Mouth = Mouth.Smile;
                p.Squash = MathF.Sin(k * 14) * 0.06f;
                p.Tilt = MathF.Sin(k * 7) * 0.08f;
                p.Blush = 1.2f;
                break;
            case Anim.Pet:
                p.Eyes = Eyes.Happy;
                p.Blush = 1.6f;
                p.Tilt = MathF.Sin(k * 5) * 0.12f;
                p.Squash = 0.05f;
                break;
            case Anim.Shy:
                p.Eyes = k % 1.2f < 0.6f ? Eyes.Closed : Eyes.Open;
                p.Blush = 1.6f;
                p.ArmL = p.ArmR = 9;
                p.LookX = -0.8f;
                p.Mouth = Mouth.Flat;
                break;
            case Anim.Celebrate:
                p.Jump = MathF.Abs(MathF.Sin(k * 7)) * 16;
                p.Eyes = Eyes.Happy;
                p.Mouth = Mouth.Open;
                p.ArmL = p.ArmR = 12;
                p.Wing = MathF.Sin(k * 22) * 0.7f;
                break;
            case Anim.Comfort:
                p.Eyes = k < 1.8f ? Eyes.Sad : Eyes.Happy;
                p.Mouth = k < 1.8f ? Mouth.Frown : Mouth.Smile;
                p.ArmR = k < 1.8f ? 0 : 8 + (MathF.Sin(k * 10) * 3);
                p.Blush = 1.2f;
                break;
            case Anim.Refuse:
            case Anim.Cranky:
                p.Tilt = MathF.Sin(k * 20) * 0.15f * (1 - prog);
                p.Mouth = Current == Anim.Cranky ? Mouth.Frown : Mouth.Flat;
                p.Eyes = Eyes.Half;
                break;
            case Anim.Hatch:
                p.Eyes = k < 0.8f ? Eyes.Closed : Eyes.Wide;
                p.Mouth = Mouth.Open;
                p.Jump = prog < 0.5f ? prog * 20 : (1 - prog) * 20;
                p.Wing = MathF.Sin(k * 20) * 0.6f;
                break;
            case Anim.Evolve:
                p.Eyes = k < 2 ? Eyes.Closed : Eyes.Wide;
                p.Jump = MathF.Sin(prog * MathF.PI) * 22;
                p.Squash = MathF.Sin(k * 16) * 0.08f * (1 - prog);
                p.Wing = MathF.Sin(k * 20) * 0.6f;
                p.ArmL = p.ArmR = 8;
                break;
            case Anim.Cured:
                p.Eyes = k < 1 ? Eyes.Dizzy : Eyes.Happy;
                p.Mouth = k < 1 ? Mouth.Frown : Mouth.Smile;
                p.Tilt = k < 1 ? MathF.Sin(k * 15) * 0.1f : 0;
                break;
            case Anim.TummyAche:
                p.Eyes = Eyes.Dizzy;
                p.Mouth = Mouth.Frown;
                p.Tilt = MathF.Sin(k * 6) * 0.1f;
                p.ArmL = p.ArmR = -2;
                break;
            case Anim.Yawn:
                p.Eyes = Eyes.Closed;
                p.Mouth = prog > 0.15f && prog < 0.8f ? Mouth.Open : Mouth.Flat;
                p.ArmL = p.ArmR = MathF.Sin(prog * MathF.PI) * 8;
                p.Squash = -MathF.Sin(prog * MathF.PI) * 0.06f;
                break;
            case Anim.Hop:
                p.Jump = MathF.Sin(prog * MathF.PI) * 14;
                p.Squash = prog < 0.15f ? 0.08f : 0;
                p.Eyes = Eyes.Happy;
                break;
            case Anim.LookAround:
                p.LookX = MathF.Sin(k * 2.2f);
                p.Mouth = pet.Personality == Personality.Glutton ? Mouth.Open : Mouth.Smile;
                p.Eyes = blinking ? Eyes.Closed : Eyes.Open;
                break;
            case Anim.Flutter:
                p.Jump = 8 + (MathF.Sin(k * 4) * 3);
                p.Wing = MathF.Sin(k * 24) * 0.7f;
                p.Eyes = Eyes.Happy;
                break;
            case Anim.Wave:
                p.ArmR = 12 + (MathF.Sin(k * 14) * 4);
                p.Tilt = MathF.Sin(k * 7) * 0.05f;
                p.Eyes = Eyes.Happy;
                p.Mouth = Mouth.Open;
                break;
            case Anim.Sit:
                p.Squash = 0.12f * Math.Min(1, k * 4);
                p.Bob = 4 * Math.Min(1, k * 4);
                p.ArmL = p.ArmR = -2;
                p.Eyes = blinking ? Eyes.Closed : Eyes.Open;
                p.Wing = -0.2f;
                break;
            case Anim.Cry:
                p.Eyes = Eyes.Sad;
                p.Mouth = Mouth.Open;
                p.Tilt = MathF.Sin(k * 12) * 0.04f;
                p.ArmL = p.ArmR = 7;
                p.Wing = -0.3f;
                break;
            case Anim.Laugh:
                p.Eyes = Eyes.Happy;
                p.Mouth = Mouth.Open;
                p.Squash = MathF.Abs(MathF.Sin(k * 14)) * 0.06f;
                p.Tilt = -0.12f + (MathF.Sin(k * 14) * 0.04f);
                p.ArmL = p.ArmR = 3;
                break;
            case Anim.Surprised:
                p.Eyes = Eyes.Wide;
                p.Mouth = Mouth.Open;
                p.Jump = k < 0.3f ? MathF.Sin(k / 0.3f * MathF.PI) * 10 : 0;
                p.ArmL = p.ArmR = 10;
                p.Wing = MathF.Sin(k * 26) * 0.6f;
                break;
            case Anim.Dance:
                p.Tilt = MathF.Sin(k * 6) * 0.15f;
                p.Bob = -MathF.Abs(MathF.Sin(k * 6)) * 4;
                p.ArmL = MathF.Max(0, MathF.Sin(k * 6)) * 10;
                p.ArmR = MathF.Max(0, -MathF.Sin(k * 6)) * 10;
                p.Eyes = Eyes.Happy;
                p.Mouth = Mouth.Open;
                break;
        }

        return p;
    }

    // ---------------- Efectos ----------------

    /// <summary>Lo que lleva en las manos y las partículas. <paramref name="vg"/> con origen en los pies del moogle.</summary>
    public void DrawEffects(Vg vg, PetData pet)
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
            var f = vg;
            f.Origin = vg.P(18 * size, -(height * 0.42f) + lift);
            f.Scale *= 0.75f * (1 - (Progress * 0.75f));
            ItemPainter.Food(f, Item, Time);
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
            var k = T;
            var f = vg;
            var bounce = MathF.Abs(MathF.Sin(k * 6 + 1.5f));
            var pos = Item switch
            {
                "toy_kite" => new Vector2(44 + (MathF.Sin(k * 2) * 8), -height - 30 + (MathF.Sin(k * 3) * 6)),
                "toy_ball" => new Vector2(40 + (MathF.Sin(k * 3) * 10), -12 - (bounce * 30)),
                "toy_bubbles" => new Vector2(30, -height * 0.4f),
                _ => new Vector2(36, -14 - (bounce * 6)),
            };
            f.Origin = vg.P(pos.X * size, pos.Y);
            f.Scale *= 0.8f;
            if (Item == "toy_top")
                f.Rotation = MathF.Sin(k * 30) * 0.15f;
            ItemPainter.Toy(f, Item, Time);
            if (Item is "toy_drum" or "toy_plush")
                Burst(ParticleKind.Note, 0);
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
