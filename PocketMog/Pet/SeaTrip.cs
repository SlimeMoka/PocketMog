using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.UI;

namespace PocketMog.Pet;

public enum TripPhase
{
    /// <summary>La barca sale del puerto.</summary>
    Leaving,

    /// <summary>En alta mar: caña o arpón.</summary>
    Sea,

    /// <summary>Hay un barco pirata delante: defenderse o rendirse.</summary>
    Parley,
    Battle,

    /// <summary>De vuelta (o a la deriva).</summary>
    Returning,

    /// <summary>Ha acabado: se enseña el resumen.</summary>
    Over,
}

public enum TripEnd
{
    Home,

    /// <summary>La barca no aguantó más golpes.</summary>
    Wrecked,

    /// <summary>Los piratas se lo han llevado todo por las malas.</summary>
    Robbed,
}

public enum SeaCue
{
    Throw,
    Hit,
    BigHit,
    Weak,
    Miss,
    Catch,
    BigCatch,
    Warn,
    Bump,
    Block,
    Storm,
    Calm,
    Thunder,
    Wave,
    Braced,
    BigComes,
    PiratesCome,
    Cannon,
    Deflect,
    GullOut,
    GullSteals,
    Coin,
    Win,
    Lose,
    Full,

    /// <summary>La pelea con los piratas: devolución perfecta, bomba que estalla, algo que cae al agua, garfio que muerde, tajo a la cuerda, cuerda cortada, pirata al agua.</summary>
    Perfect,
    Boom,
    Plop,
    Bite,
    Chop,
    Snap,
    Overboard,

    /// <summary>El duelo: amago, espadas que chocan, demasiado pronto, capitán mareado.</summary>
    Swish,
    Clash,
    Early,
    Dizzy,

    /// <summary>Empieza otro acto, cañón de nueces listo y disparado, tabla nueva en el casco.</summary>
    Act,
    Ready,
    NutShot,
    Repair,
}

public enum BeastMood
{
    Swim,

    /// <summary>Va a embestir: avisa antes.</summary>
    Aim,
    Charge,
    Stunned,
    Leave,

    /// <summary>Clavada en el arpón, camino de la barca.</summary>
    Hooked,
}

/// <summary>Una criatura que nada alrededor de la barca y se puede arponear.</summary>
public sealed class SeaBeast
{
    public required FishDef Fish { get; init; }

    public Vector2 At;
    public Vector2 Speed;
    public float Home;
    public float Beat;
    public bool Right;
    public int Life;
    public int Top;

    /// <summary>De 0 a 1 dentro de su especie.</summary>
    public float Size;

    /// <summary>Medio largo y medio alto en la escena.</summary>
    public float Long;
    public float Tall;
    public BeastMood Mood;
    public float Clock;
    public float Age;

    /// <summary>Cuándo vuelve a embestir.</summary>
    public float Next;
    public float Flash;

    public bool Big => Fish.Hp > 1;

    /// <summary>El punto débil, que brilla: cuenta doble.</summary>
    public Vector2 Weak => At + Fish.Shape switch
    {
        // El pulpo y el cangrejo miran de frente.
        FishShape.Octopus => new Vector2(0, -Tall * 0.44f),
        FishShape.Crab => new Vector2(0, -Tall * 0.3f),
        _ => new Vector2((Right ? 1 : -1) * Long * 0.52f, -Tall * 0.12f),
    };
}

/// <summary>Una bala de cañón, un saco de nueces que se les cae o una gaviota pirata.</summary>
public sealed class Raider
{
    public required string Kind { get; init; }

    public Vector2 From;
    public Vector2 To;
    public Vector2 At;

    /// <summary>De 0 (sale) a 1 (llega).</summary>
    public float K;
    public float Time;
    public float Arc;

    /// <summary>Ya se le ha dado: vuelve al barco, o huye.</summary>
    public bool Back;

    /// <summary>La gaviota lleva un pez.</summary>
    public FishCatch? Loot;
    public float Spin;

    /// <summary>Lo que duele al volver, y a qué cabo va el garfio.</summary>
    public int Power = 1;
    public int Side;
}

/// <summary>
/// Un viaje a alta mar, sin dibujo. Se ve de lado: arriba el cielo y la barca, abajo el agua con lo que nada en ella. Las medidas son las de
/// la escena, de 330 de alto; el ancho depende de la ventana.
/// </summary>
public sealed partial class SeaTrip
{
    public const float Tall = 330;
    public const float Water = 142;
    private const float LeaveTime = 2.6f;
    private const float BackTime = 2.4f;

    /// <summary>Lo que se tarda en avisar de una ola y lo que dura agarrado.</summary>
    public const float WaveWarn = 1.7f;
    public const float BraceTime = 1.1f;

    private readonly Random rng;
    private readonly SeaSim sea;
    private readonly PetSim sim;
    private float bigIn;
    private float smallIn;
    private int bigs;
    private float waveIn = 6;
    private float thunderIn = 3;
    private float pirateIn;
    private float joltIn = 1.5f;
    private float shotIn;
    private float gullIn;

    public SeaTrip(Random rng, SeaSim sea, PetSim sim, string zone)
    {
        this.rng = rng;
        this.sea = sea;
        this.sim = sim;
        Zone = SeaCatalog.Zone(zone);
        MaxHull = Hull = SeaCatalog.Guard(sea.Level("hull"));
        Room = SeaCatalog.Room(sea.Level("hold"));
        bigIn = 22 + (Next() * 16);
        smallIn = 4;
        var deep = Array.IndexOf(SeaCatalog.Zones, Zone);

        // Una tormenta puede pillar en alta mar: más fácil cuanto más lejos, y más todavía si en el juego ya llueve.
        var chance = 0.3f + (deep * 0.08f) + (sim.Lake.Sky is FishSky.Rain or FishSky.Storm ? 0.3f : 0);
        StormIn = Next() < chance ? 20 + (Next() * 36) : float.MaxValue;
        pirateIn = Next() < 0.38f + (deep * 0.06f) ? 38 + (Next() * 40) : float.MaxValue;
        for (var i = 0; i < 2; i++)
            AddSmall(true);
    }

    private float Next() => (float)rng.NextDouble();

    public SeaZoneDef Zone { get; }

    public TripPhase Phase { get; private set; }

    public TripEnd End { get; private set; }

    /// <summary>Segundos en la fase y desde que se zarpó.</summary>
    public float Clock { get; private set; }

    public float Time { get; private set; }

    /// <summary>Ancho de la escena; lo pone quien dibuja.</summary>
    public float Width { get; set; } = 460;

    public Queue<SeaCue> Cues { get; } = new();

    // ---------------- La barca ----------------

    public int Hull { get; private set; }

    public int MaxHull { get; }

    public int Room { get; }

    public List<FishCatch> Hold { get; } = new();

    public bool Full => Hold.Count >= Room;

    /// <summary>Malherido al volver.</summary>
    public bool Hurt { get; private set; }

    /// <summary>Lo que se ha perdido por el camino.</summary>
    public int LostFish { get; private set; }

    public Dictionary<string, int> Booty { get; } = new();

    public int BootyNuts { get; private set; }

    public int BootyStamps { get; private set; }

    /// <summary>Temblor de un golpe (de 1 a 0).</summary>
    public float Shake { get; private set; }

    public Vector2 Boat => new(Math.Clamp(Width * 0.32f, 104, 190), Water + Bob);

    private float Swell => (0.45f + (Storm * 1.75f)) * SeaCatalog.Sway(sea.Level("anchor"));

    public float Bob => ((MathF.Sin(Time * 1.25f) * 3.4f) + (MathF.Sin(Time * 0.7f) * 1.6f)) * Swell;

    public float Tilt => ((MathF.Sin((Time * 1.05f) + 0.8f) * 0.05f) + (MathF.Sin(Time * 2.3f) * 0.02f)) * Swell + (Shake * MathF.Sin(Time * 38) * 0.07f);

    /// <summary>De dónde sale el arpón.</summary>
    public Vector2 Muzzle => Boat + Vector2.Transform(new Vector2(30, -40), Matrix3x2.CreateRotation(Tilt));

    // ---------------- El tiempo ----------------

    /// <summary>De 0 (calma) a 1 (tormenta).</summary>
    public float Storm { get; private set; }

    public bool Stormy { get; private set; }

    /// <summary>Le ha pillado una tormenta en este viaje.</summary>
    public bool StormSeen { get; private set; }

    public float StormLeft { get; private set; }

    private float StormIn { get; set; }

    /// <summary>Se acerca la tormenta: quedan estos segundos (nulo: no se ve venir).</summary>
    public float? StormSoon => !Stormy && StormIn < 9 ? StormIn : null;

    /// <summary>Relámpago (de 1 a 0).</summary>
    public float Flash { get; private set; }

    /// <summary>Una ola grande que llega: segundos que faltan (0: no hay).</summary>
    public float WaveIn { get; private set; }

    /// <summary>La ola que acaba de pasar (de 1 a 0).</summary>
    public float WaveHit { get; private set; }

    /// <summary>Segundos que quedan agarrado a la barca.</summary>
    public float Brace { get; private set; }

    public bool CanBrace => (Phase == TripPhase.Sea || (Phase == TripPhase.Battle && Act != RaidAct.Rout)) && Brace <= 0;

    public LakeNow Now => new(sim.Lake.Hour, Stormy ? FishSky.Storm : FishSky.Clear, Seasons.Now);

    // ---------------- La caña y el arpón ----------------

    public bool Spear { get; private set; }

    public Fishing? Rod { get; private set; }

    /// <summary>Segundos que faltan para tener listo el arpón.</summary>
    public float Reload { get; private set; }

    public float ReloadTime => SeaCatalog.Reload(sea.Level("harpoon"));

    /// <summary>El arpón en el aire o en el agua (nulo: en la mano).</summary>
    public Vector2? Bolt { get; private set; }

    public Vector2 BoltSpeed { get; private set; }

    /// <summary>El arpón vuelve recogiendo la cuerda, con o sin pieza.</summary>
    public bool BoltBack { get; private set; }

    public List<SeaBeast> Beasts { get; } = new();

    public SeaBeast? Giant => Beasts.FirstOrDefault(b => b.Big);

    /// <summary>Lo último que se ha subido a la barca, para su ficha.</summary>
    public FishCatch? Last { get; private set; }

    public float LastAt { get; private set; } = -99;

    /// <summary>Le faltan fuerzas para seguir pescando.</summary>
    public bool Weary => sim.Pet.Energy < LakeCatalog.MinEnergy;

    /// <summary>Cambia de caña a arpón. No se puede con un pez enganchado.</summary>
    public bool Swap(bool spear)
    {
        if (Phase != TripPhase.Sea || Rod?.Phase is FishingPhase.Fight or FishingPhase.Bite or FishingPhase.Flying || Bolt != null)
            return false;
        Spear = spear;
        if (spear)
            Rod = null;
        return true;
    }

    private Fishing NewRod()
    {
        landed = false;
        var gear = sim.Lake.Gear(Zone.Id);
        return new Fishing(rng, () => PickFish(SeaCatalog.Rod(Zone.Id), SeaCatalog.RodRare), Stormy ? GameDifficulty.Hard : GameDifficulty.Normal, gear with { Lure = b => b.Rare <= 1 ? null : PickFish(SeaCatalog.Rod(Zone.Id), SeaCatalog.RodRare * b.Rare) });
    }

    /// <summary>Sortea una especie de las que salen ahora.</summary>
    private FishDef PickFish(IEnumerable<FishDef> from, float bait = 1)
    {
        var all = from.ToList();
        var pool = all.Where(f => LakeCatalog.Bites(f, Now)).ToList();
        if (pool.Count == 0)
            pool = all.Where(f => f.Sky != FishSky.Storm).ToList();
        var rare = SeaCatalog.Rare(sea.Level("lantern")) * bait;
        float W(FishDef f) => LakeCatalog.Weight(f) * (sea.RecordOf(f.Id) == null ? 1.35f : 1) * (f.Rarity >= FishRarity.Rare ? rare : 1) * (Stormy && f.Sky == FishSky.Storm ? 1.7f : 1);
        var roll = Next() * pool.Sum(W);
        foreach (var f in pool)
        {
            roll -= W(f);
            if (roll <= 0)
                return f;
        }

        return pool[^1];
    }

    // ---------------- Los piratas ----------------

    /// <summary>Por dónde anda el barco pirata (de 0, fuera, a 1, delante).</summary>
    public float ShipNear { get; private set; }

    public Vector2 Ship => new(Width + 90 - (ShipNear * 168), Water + (MathF.Sin(Time * 1.1f) * 3 * (1 + Storm)));

    public int Morale { get; private set; }

    public int MaxMorale { get; private set; }

    public float ShipFlash { get; private set; }

    public List<Raider> Raiders { get; } = new();

    /// <summary>Se ha dado todo (para el resumen).</summary>
    public bool Surrendered { get; private set; }

    public bool Beaten { get; private set; }

    // ---------------- El paso del tiempo ----------------

    /// <summary>
    /// Un fotograma. <paramref name="mouse"/>: dónde está el ratón en la escena; <paramref name="held"/> y <paramref name="pressed"/>: su botón;
    /// <paramref name="brace"/>: se acaba de pulsar agarrarse.
    /// </summary>
    public void Update(float dt, Vector2 mouse, bool held, bool pressed, bool brace)
    {
        Time += dt;
        Clock += dt;
        Shake = MathF.Max(0, Shake - (dt * 1.9f));
        Flash = MathF.Max(0, Flash - (dt * 2.4f));
        WaveHit = MathF.Max(0, WaveHit - (dt * 1.1f));
        ShipFlash = MathF.Max(0, ShipFlash - (dt * 4));
        Brace = MathF.Max(0, Brace - dt);
        Storm = Math.Clamp(Storm + ((Stormy || StormSoon < 3 ? 0.34f : -0.3f) * dt), 0, 1);
        switch (Phase)
        {
            case TripPhase.Leaving:
                if (Clock >= LeaveTime)
                    Go(TripPhase.Sea);
                break;
            case TripPhase.Sea:
                Weather(dt, brace);
                if (Phase != TripPhase.Sea)
                    break;
                Tools(dt, mouse, held, pressed);
                Swimmers(dt);
                Pirates(dt);
                ShipAway(dt);
                break;
            case TripPhase.Parley:
                ShipNear = Math.Min(1, ShipNear + (dt * 0.55f));
                break;
            case TripPhase.Battle:
                Fight(dt, mouse, pressed, brace);
                break;
            case TripPhase.Returning:
                ShipNear = Math.Max(0, ShipNear - (dt * 0.6f));
                if (Clock >= BackTime)
                {
                    Go(TripPhase.Over);
                    sea.Return(this);
                    Cues.Enqueue(Hurt ? SeaCue.Lose : SeaCue.Win);
                }

                break;
        }

        if (Phase != TripPhase.Sea)
            Drift(dt);
    }

    private void Go(TripPhase phase)
    {
        Phase = phase;
        Clock = 0;
    }

    /// <summary>Se da la vuelta y se vuelve a puerto.</summary>
    public void GoHome()
    {
        if (Phase is TripPhase.Leaving or TripPhase.Sea)
            Finish(TripEnd.Home);
    }

    /// <summary>Se agarra a la borda (el botón de la ventana).</summary>
    public void HoldOn()
    {
        if (CanBrace)
            Brace = BraceTime;
    }

    /// <summary>Se deja el viaje como esté: vuelve a casa con lo que lleve y se guarda todo.</summary>
    public void Abandon()
    {
        if (Phase == TripPhase.Over)
            return;
        if (Phase != TripPhase.Returning)
            Finish(TripEnd.Home);
        Go(TripPhase.Over);
        sea.Return(this);
    }

    private void Finish(TripEnd end)
    {
        End = end;
        Rod = null;
        Bolt = null;
        Hurt = end != TripEnd.Home;
        sea.Store(Hold);
        Go(TripPhase.Returning);
    }

    private void Drift(float dt)
    {
        foreach (var b in Beasts)
        {
            b.Beat += dt;
            b.At += new Vector2((b.Right ? 26 : -26) * dt, 0);
        }
    }

    // ---------------- Tormenta y olas ----------------

    private void Weather(float dt, bool brace)
    {
        if (!Stormy)
        {
            StormIn -= dt;
            if (StormIn <= 0)
            {
                Stormy = StormSeen = true;
                StormLeft = (62 + (Next() * 28)) * (sea.Level("sails") >= 3 ? 0.65f : 1);
                waveIn = 7;
                Cues.Enqueue(SeaCue.Storm);
                foreach (var b in Beasts.Where(b => !b.Big && Next() < 0.6f))
                    b.Mood = BeastMood.Leave;
                bigIn = Math.Min(bigIn, 12);
                if (Rod is { Phase: FishingPhase.Ready })
                    Rod = null;
            }
        }
        else
        {
            StormLeft -= dt;
            thunderIn -= dt;
            if (thunderIn <= 0)
            {
                thunderIn = 4 + (Next() * 7);
                Flash = 1;
                Cues.Enqueue(SeaCue.Thunder);
            }

            if (StormLeft <= 0)
            {
                Stormy = false;
                StormIn = Next() < 0.3f ? 70 + (Next() * 60) : float.MaxValue;
                WaveIn = 0;
                Cues.Enqueue(SeaCue.Calm);
                if (Rod is { Phase: FishingPhase.Ready })
                    Rod = null;
            }

            // Con el pez enganchado, el mar también tira.
            joltIn -= dt;
            if (joltIn <= 0)
            {
                joltIn = 1.2f + (Next() * 1.6f);
                Rod?.Jolt((Next() < 0.5f ? -1 : 1) * (0.35f + (Next() * 0.3f)) * SeaCatalog.Sway(sea.Level("anchor")));
            }

            if (WaveIn <= 0)
            {
                waveIn -= dt;
                if (waveIn <= 0 && StormLeft > 3)
                {
                    WaveIn = WaveWarn;
                    Cues.Enqueue(SeaCue.Wave);
                }
            }
        }

        if (brace && CanBrace)
            Brace = BraceTime;
        if (WaveIn <= 0)
            return;
        WaveIn -= dt;
        if (WaveIn > 0)
            return;
        WaveIn = 0;
        WaveHit = 1;
        waveIn = 9 + (Next() * 8);
        if (Brace > 0)
        {
            Shake = MathF.Max(Shake, 0.45f);
            Cues.Enqueue(SeaCue.Braced);
        }
        else
        {
            Bump();
        }
    }

    /// <summary>Un golpe en el casco.</summary>
    private void Bump()
    {
        Hull--;
        Shake = 1;
        Cues.Enqueue(SeaCue.Bump);
        if (Hull > 0)
            return;

        // La mitad de lo pescado se va por la borda.
        var lost = (Hold.Count + 1) / 2;
        for (var i = 0; i < lost; i++)
            Hold.RemoveAt(rng.Next(Hold.Count));
        LostFish += lost;
        sea.Data.Wrecks++;
        Finish(TripEnd.Wrecked);
    }

    // ---------------- Pescar ----------------

    private void Tools(float dt, Vector2 mouse, bool held, bool pressed)
    {
        Reload = MathF.Max(0, Reload - dt);
        if (Spear)
        {
            if (pressed && Bolt == null && Reload <= 0 && Brace <= 0 && !Full && !Weary)
                Throw(mouse);
            MoveBolt(dt);
            return;
        }

        if (Full || Weary)
        {
            if (Rod is null or { Phase: FishingPhase.Ready or FishingPhase.Power or FishingPhase.Lost })
            {
                Rod = null;
                return;
            }
        }

        Rod ??= NewRod();
        var grip = Brace > 0;
        Rod.Update(dt, held && !grip, pressed && !grip);
        if (Rod.Phase == FishingPhase.Landed && !landed)
        {
            landed = true;
            Land(Rod.Fish!, sim.Lake.RollSize(Rod.Skill, Rod.Bait));
        }
        else if (Rod.Phase == FishingPhase.Lost && !landed)
        {
            landed = true;
            sea.Tire(SeaCatalog.MissEnergy, 0);
        }

        if (landed && Rod.Clock > (Rod.Phase == FishingPhase.Lost ? 1.1f : 1.7f))
        {
            landed = false;
            Rod = null;
        }
    }

    private bool landed;

    private void Land(FishDef fish, float size)
    {
        Last = sea.Note(fish, size, Stormy);
        LastAt = Time;
        Hold.Add(Last);
        Cues.Enqueue(fish.Hp > 1 ? SeaCue.BigCatch : SeaCue.Catch);
        if (Full)
            Cues.Enqueue(SeaCue.Full);
    }

    private const float BoltPace = 390;

    private void Throw(Vector2 mouse)
    {
        var from = Muzzle;
        var go = mouse - from;
        if (go.LengthSquared() < 100)
            return;
        go = Vector2.Normalize(go);
        Bolt = from;
        BoltSpeed = go * BoltPace;
        BoltBack = false;
        Cues.Enqueue(SeaCue.Throw);
    }

    private SeaBeast? hooked;

    private void MoveBolt(float dt)
    {
        if (Bolt is not { } p)
            return;
        if (BoltBack)
        {
            var go = Muzzle - p;
            var pace = (hooked == null ? 520 : hooked.Big ? 150 : 250) * dt;
            if (go.Length() <= pace + 4)
            {
                Bolt = null;
                Reload = ReloadTime;
                if (hooked is { } h)
                {
                    Beasts.Remove(h);
                    hooked = null;
                    Land(h.Fish, h.Size);
                    if (h.Big)
                        bigIn = 38 + (Next() * 26);
                }

                return;
            }

            p += Vector2.Normalize(go) * pace;
            Bolt = p;
            if (hooked != null)
            {
                hooked.At = p + new Vector2(0, hooked.Tall * 0.3f);
                hooked.Beat += dt * 2;
            }

            return;
        }

        // Bajo el agua va algo más despacio; siempre cae un poco.
        var wet = p.Y > Water;
        BoltSpeed += new Vector2(0, (wet ? 34 : 60) * dt);
        p += BoltSpeed * dt * (wet ? 0.86f : 1);
        Bolt = p;
        var big = Giant;
        if (big != null && big.Mood != BeastMood.Hooked && Vector2.Distance(p, big.Weak) < 10 + (big.Tall * 0.16f))
        {
            Strike(big, true);
            return;
        }

        foreach (var b in Beasts)
        {
            if (b.Mood == BeastMood.Hooked)
                continue;
            var d = (p - b.At) / new Vector2(b.Long * 0.92f + 4, b.Tall * 0.8f + 5);
            if (d.LengthSquared() > 1)
                continue;
            if (b.Big)
            {
                Strike(b, false);
                return;
            }

            // Cuanto más al centro, mejor pieza.
            b.Life = 0;
            b.Mood = BeastMood.Hooked;
            b.Size = sim.Lake.RollSize(Math.Clamp(1.1f - d.Length(), 0, 1) * SeaCatalog.HarpoonCare);
            hooked = b;
            BoltBack = true;
            Cues.Enqueue(SeaCue.Hit);
            return;
        }

        if (p.X < -20 || p.X > Width + 20 || p.Y > Tall - 8 || p.Y < -30)
        {
            BoltBack = true;
            Cues.Enqueue(SeaCue.Miss);
        }
    }

    private void Strike(SeaBeast b, bool weak)
    {
        BoltBack = true;
        var hit = SeaCatalog.Damage(sea.Level("harpoon")) * (weak ? 2 : 1);
        b.Life = Math.Max(0, b.Life - hit);
        b.Flash = 1;
        Cues.Enqueue(weak ? SeaCue.Weak : SeaCue.BigHit);
        if (b.Mood is BeastMood.Aim or BeastMood.Charge)
        {
            // Se le corta la embestida.
            b.Mood = BeastMood.Stunned;
            b.Clock = 0;
            Cues.Enqueue(SeaCue.Block);
        }

        if (b.Life > 0)
            return;
        b.Mood = BeastMood.Hooked;
        b.Size = sim.Lake.RollSize(0.35f + (0.65f * Hull / MaxHull));
        hooked = b;
    }

    // ---------------- Lo que nada ----------------

    private static float LongOf(FishDef f, float size) => (f.Hp > 1 ? 50 : 17) + (MathF.Log10(MathF.Max(10, f.MinCm + ((f.MaxCm - f.MinCm) * size))) * (f.Hp > 1 ? 11 : 6));

    private static float Slim(FishDef f) => f.Shape switch
    {
        FishShape.Eel => 0.34f,
        FishShape.Slim or FishShape.Sword => 0.36f,
        FishShape.Dragon => 0.52f,
        FishShape.Shark or FishShape.Shrimp => 0.46f,
        FishShape.Manta => 0.5f,
        FishShape.Octopus or FishShape.Tall => 0.86f,
        _ => 0.62f,
    };

    private void Add(FishDef f, bool anywhere)
    {
        var size = Next();
        var half = LongOf(f, size);
        var right = Next() < 0.5f;
        var y = f.Hp > 1 ? 214 + (Next() * 50) : 186 + (Next() * 108);
        Beasts.Add(new SeaBeast
        {
            Fish = f,
            At = new Vector2(anywhere ? Boat.X + 60 + (Next() * (Width - Boat.X - 80)) : right ? -half - 10 : Width + half + 10, y),
            Home = y,
            Right = right,
            Size = size,
            Long = half,
            Tall = half * Slim(f),
            Life = f.Hp,
            Top = f.Hp,
            Beat = Next() * 9,
            Next = 5 + (Next() * 3),
        });
    }

    private void AddSmall(bool anywhere) => Add(PickFish(SeaCatalog.Small(Zone.Id)), anywhere);

    private void Swimmers(float dt)
    {
        smallIn -= dt;
        if (smallIn <= 0 && Beasts.Count(b => !b.Big) < 3)
        {
            smallIn = 6.5f + (Next() * 5);
            AddSmall(false);
        }

        // Como mucho dos grandes por viaje, y solo con el arpón a mano o mientras se pesca, nunca con piratas a la vista.
        bigIn -= dt;
        if (bigIn <= 0 && Giant == null && bigs < 2 && ShipNear <= 0 && !Full && pirateIn > 9)
        {
            bigs++;
            Add(PickFish(SeaCatalog.Big(Zone.Id)), false);
            Cues.Enqueue(SeaCue.BigComes);
        }

        for (var i = Beasts.Count - 1; i >= 0; i--)
        {
            var b = Beasts[i];
            b.Beat += dt;
            b.Age += dt;
            b.Clock += dt;
            b.Flash = MathF.Max(0, b.Flash - (dt * 3));
            Swim(b, dt);
            if (Phase != TripPhase.Sea)
                return;
            if (b.Mood == BeastMood.Leave && (b.At.X < -b.Long - 16 || b.At.X > Width + b.Long + 16))
            {
                Beasts.RemoveAt(i);
                if (b.Big)
                    bigIn = 34 + (Next() * 24);
            }
        }
    }

    private void Swim(SeaBeast b, float dt)
    {
        var wild = 1 + (Storm * 0.45f);
        switch (b.Mood)
        {
            case BeastMood.Swim:
            {
                var pace = (b.Big ? 40 : b.Fish.Mood switch { FishMood.Nervous => 74, FishMood.Calm => 36, _ => 52 }) * wild;
                b.At.X += (b.Right ? 1 : -1) * pace * dt * (0.75f + (0.4f * MathF.Sin(b.Beat * 1.7f)));
                var y = b.Home + (MathF.Sin(b.Beat * (b.Big ? 0.8f : 1.3f)) * (b.Big ? 16 : 20) * wild);
                b.At.Y += (Math.Clamp(y, Water + b.Tall + 8, Tall - 16) - b.At.Y) * MathF.Min(1, dt * 2);
                var edge = b.Big ? b.Long * 0.7f : -b.Long - 16;
                if ((b.Right && b.At.X > Width - edge) || (!b.Right && b.At.X < edge))
                {
                    b.Right = !b.Right;
                    b.Home = b.Big ? 208 + (Next() * 66) : 186 + (Next() * 108);
                    if (!b.Big && b.Age > 20)
                    {
                        b.Mood = BeastMood.Leave;
                        b.Right = !b.Right;
                    }
                }

                if (!b.Big)
                    break;

                // Quien solo pesca con caña no le molesta, salvo que haya tormenta o ya le haya dado.
                if (Spear || Stormy || b.Life < b.Top)
                    b.Next -= dt * wild;
                if (b.Age > 75)
                {
                    b.Mood = BeastMood.Leave;
                }
                else if (b.Next <= 0)
                {
                    b.Mood = BeastMood.Aim;
                    b.Clock = 0;
                    Cues.Enqueue(SeaCue.Warn);
                }

                break;
            }

            case BeastMood.Aim:
            {
                // Se planta, mira a la barca y coge carrerilla.
                b.Right = Boat.X > b.At.X;
                b.At.X -= (b.Right ? 1 : -1) * 16 * dt;
                b.At.Y += (MathF.Max(b.At.Y, Water + b.Tall + 30) - b.At.Y) * MathF.Min(1, dt * 3);
                if (b.Clock > 1.5f)
                {
                    b.Mood = BeastMood.Charge;
                    b.Clock = 0;
                }

                break;
            }

            case BeastMood.Charge:
            {
                var go = Boat + new Vector2(0, 12) - b.At;
                b.At += Vector2.Normalize(go) * MathF.Min(go.Length(), (150 + (b.Clock * 190)) * wild * dt);
                if (go.Length() < 26 + (b.Long * 0.6f))
                {
                    b.Mood = BeastMood.Swim;
                    b.Right = b.At.X > Boat.X;
                    b.Home = 230 + (Next() * 40);
                    b.Next = (6.5f + (Next() * 3)) / (1 + (0.25f * (1 - (b.Life / (float)b.Top))));
                    if (Brace > 0)
                    {
                        Shake = MathF.Max(Shake, 0.5f);
                        Cues.Enqueue(SeaCue.Braced);
                    }
                    else
                    {
                        Bump();
                    }
                }

                break;
            }

            case BeastMood.Stunned:
                b.At.Y += 9 * dt;
                if (b.Clock > 1.6f)
                {
                    b.Mood = BeastMood.Swim;
                    b.Home = 210 + (Next() * 60);
                    b.Next = 6 + (Next() * 3);
                }

                break;
            case BeastMood.Leave:
                b.At.X += (b.Right ? 1 : -1) * 90 * dt;
                break;
        }
    }

    // ---------------- Los piratas ----------------

    private void Pirates(float dt)
    {
        pirateIn -= dt;

        // Solo se acercan si hay algo que robar, y nunca en mitad de una pelea.
        if (pirateIn > 0 || Hold.Count < 2 || Giant != null || Bolt != null || Rod?.Phase is FishingPhase.Fight or FishingPhase.Bite or FishingPhase.Landed || WaveIn > 0)
            return;
        pirateIn = float.MaxValue;
        Rod = null;
        Go(TripPhase.Parley);
        Cues.Enqueue(SeaCue.PiratesCome);
    }

    /// <summary>Se les da todo lo pescado y se van tan contentos.</summary>
    public void Surrender()
    {
        if (Phase != TripPhase.Parley)
            return;
        LostFish += Hold.Count;
        Hold.Clear();
        sea.Store(Hold);
        sea.Data.Surrendered++;
        Surrendered = true;
        Go(TripPhase.Sea);
        Leave();
    }

    public bool ShipLeaving { get; private set; }

    private void Leave()
    {
        ShipLeaving = true;
        Raiders.RemoveAll(r => r.Loot == null);
    }

    public void Defend()
    {
        if (Phase != TripPhase.Parley || Clock < 1)
            return;
        StartRaid();
        Go(TripPhase.Battle);
    }

    /// <summary>El barco pirata que se aleja, ya de vuelta a la pesca.</summary>
    private void ShipAway(float dt)
    {
        if (!ShipLeaving)
            return;
        ShipNear = Math.Max(0, ShipNear - (dt * 0.45f));
        ShipLeaving = ShipNear > 0;
    }
}
