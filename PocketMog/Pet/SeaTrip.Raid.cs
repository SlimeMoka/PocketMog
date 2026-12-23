using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>La defensa contra los piratas va por actos, y cada uno se juega de una manera.</summary>
public enum RaidAct
{
    /// <summary>Tiran con los cañones: se devuelve con el remo.</summary>
    Cannons,

    /// <summary>Lanzan garfios y se cuelan por las cuerdas: se cortan, y de las andanadas hay que cubrirse.</summary>
    Boarding,

    /// <summary>El capitán en persona, a espada.</summary>
    Duel,

    /// <summary>Se acabó: el capitán vuela por los aires.</summary>
    Rout,
}

public enum DuelMood
{
    Coming,
    Wait,

    /// <summary>Levanta el sable hacia un sitio: hay que pararlo allí cuando se cierra el aro.</summary>
    Wind,
    Dizzy,
}

/// <summary>Un garfio clavado en la barca, con su cuerda y el pirata que baja por ella.</summary>
public sealed class Grapple
{
    public int Side { get; init; }

    /// <summary>Tajos que le quedan a la cuerda.</summary>
    public int Cuts = SeaTrip.RopeCuts;

    /// <summary>Por dónde va el pirata (de 0, en su barco, a 1, a bordo); negativo: aún no ha salido.</summary>
    public float Mate = -0.25f;
    public float Shake;
}

public sealed partial class SeaTrip
{
    public const int RopeCuts = 3;

    /// <summary>A partir de aquí del vuelo, la bala se devuelve perfecta.</summary>
    public const float PerfectAt = 0.68f;

    /// <summary>Lo que se deja leer el cartel de cada acto.</summary>
    public const float ActPause = 2.8f;
    public const float VolleyWarn = 1.9f;
    private const float VolleyFly = 0.55f;
    private const float RoutTime = 2.6f;

    /// <summary>Segundos antes del golpe en los que vale parar el sable, y los que cuentan como parada perfecta.</summary>
    public const float ParryFrom = 0.62f;
    public const float ParryBest = 0.27f;

    private float gunGap;
    private float hookIn;
    private float volleyIn;
    private float nutsIn;
    private float lag;
    private float bonk;
    private float wait;
    private bool feint;
    private int shots;
    private int gulls;
    private int parries;
    private int bonks;

    private int Deep => Array.IndexOf(SeaCatalog.Zones, Zone);

    public RaidAct Act { get; private set; }

    public float ActClock { get; private set; }

    /// <summary>Aciertos seguidos.</summary>
    public int Combo { get; private set; }

    /// <summary>El cañón de nueces, de 0 a 1 (listo).</summary>
    public float Charge { get; private set; }

    public bool Charged => Charge >= 1 && nutsIn <= 0 && Phase == TripPhase.Battle && Act != RaidAct.Rout && ActClock > ActPause * 0.7f;

    /// <summary>Segundos que quedan atontados por las nueces.</summary>
    public float Stun { get; private set; }

    /// <summary>El remo en movimiento (de 1 a 0) y el fogonazo de cada cañón.</summary>
    public float Swing { get; private set; }

    public float[] GunFlash { get; } = new float[3];

    /// <summary>Se prepara una andanada: segundos que faltan (0: no hay).</summary>
    public float Volley { get; private set; }

    public List<Grapple> Hooks { get; } = new();

    /// <summary>Dónde ha pasado lo último que suena.</summary>
    public Vector2 CueAt { get; private set; }

    /// <summary>Ni un rasguño ni una pieza robada en toda la pelea.</summary>
    public bool Flawless { get; private set; }

    // ---------------- Sitios ----------------

    private Vector2 OnBoat(float x, float y) => Boat + Vector2.Transform(new Vector2(x, y), Matrix3x2.CreateRotation(Tilt));

    private static readonly float[] Guns = { -45, -23, -1 };

    /// <summary>La cuerda baja va a la proa; la alta, al palo.</summary>
    private Vector2 RopeStart(int side) => Ship + (side == 0 ? new Vector2(-52, -40) : new Vector2(-16, -112));

    public Vector2 RopeEnd(int side) => side == 0 ? OnBoat(60, -27) : OnBoat(-12, -88);

    public Vector2 RopeAt(int side, float k) => Vector2.Lerp(RopeStart(side), RopeEnd(side), k) + new Vector2(0, MathF.Sin(k * MathF.PI) * 11);

    public Vector2 MateAt(Grapple g) => RopeAt(g.Side, Math.Clamp(g.Mate, 0, 1)) + new Vector2(0, 19);

    public Vector2 NutCannon => OnBoat(-47, -25);

    /// <summary>El barril desde el que pelea el capitán y dónde está él.</summary>
    public Vector2 Barrel => new(Boat.X + 121, Water + 2 + (MathF.Sin((Time * 1.5f) + 1) * 2.6f));

    public Vector2 Captain
    {
        get
        {
            var deck = Ship + new Vector2(4, -26);
            var feet = Barrel - new Vector2(0, 19);
            if (Act != RaidAct.Duel || Duel != DuelMood.Coming)
                return feet;
            var k = Math.Clamp((ActClock - 0.35f) / 1.1f, 0, 1);
            return Vector2.Lerp(deck, feet, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 58);
        }
    }

    /// <summary>Los tres sitios donde se para el sable: arriba, en medio y abajo.</summary>
    public Vector2 GuardAt(int i) => new(Boat.X + 82, Water - 88 + (i * 32));

    // ---------------- El duelo ----------------

    public DuelMood Duel { get; private set; }

    public int Guard { get; private set; }

    /// <summary>Segundos que faltan para el golpe, y los que tenía al levantar el sable.</summary>
    public float WindLeft { get; private set; }

    public float WindTime => 1.4f - (Deep * 0.08f);

    public float DizzyLeft { get; private set; }

    /// <summary>El capitán acaba de recibir (de 1 a 0) o de lanzar un tajo.</summary>
    public float CaptainFlash { get; private set; }

    public float Lunge { get; private set; }

    private int ParriesNeeded => Deep >= 2 ? 3 : 2;

    // ---------------- La pelea ----------------

    private int Floor => Act switch { RaidAct.Cannons => MaxMorale * 2 / 3, RaidAct.Boarding => MaxMorale / 3, _ => 0 };

    private void StartRaid()
    {
        MaxMorale = Morale = 3 * (6 + Deep);
        Act = RaidAct.Cannons;
        ActClock = Charge = Stun = Volley = nutsIn = lag = 0;
        Combo = shots = gulls = 0;
        shotIn = 0.4f;
        gullIn = 6;
        Flawless = true;
        Raiders.Clear();
        Hooks.Clear();
        Go(TripPhase.Battle);
        Cues.Enqueue(SeaCue.Act);
    }

    private void Ring(SeaCue cue, Vector2 at)
    {
        CueAt = at;
        Cues.Enqueue(cue);
    }

    /// <summary>Les baja el ánimo, sin saltarse ningún acto.</summary>
    private void Beat(int n, float flash = 1)
    {
        Morale = Math.Max(Floor, Morale - n);
        ShipFlash = flash;
    }

    private void Good(float charge)
    {
        Combo++;
        var was = Charge;
        Charge = Math.Min(1, Charge + charge + (Combo >= 5 ? 0.04f : 0));
        if (was < 1 && Charge >= 1)
            Cues.Enqueue(SeaCue.Ready);
    }

    private void Ouch()
    {
        Hull--;
        Shake = 1;
        Combo = 0;
        Flawless = false;
    }

    private void Fight(float dt, Vector2 mouse, bool pressed, bool brace)
    {
        ShipNear = Math.Min(1, ShipNear + dt);
        ActClock += dt;
        lag = Math.Max(0, lag - dt);
        bonk = Math.Max(0, bonk - dt);
        Swing = Math.Max(0, Swing - (dt * 3.6f));
        CaptainFlash = Math.Max(0, CaptainFlash - (dt * 3.4f));
        Lunge = Math.Max(0, Lunge - (dt * 2.8f));
        for (var i = 0; i < GunFlash.Length; i++)
            GunFlash[i] = Math.Max(0, GunFlash[i] - (dt * 2.6f));
        if (Act != RaidAct.Rout)
        {
            if (brace)
                HoldOn();
            if (pressed && Brace <= 0 && lag <= 0)
                Hit(mouse);
            if (Stun > 0)
                Stun -= dt;
            else if (ActClock > ActPause)
                Attack(dt);
        }

        MoveNuts(dt);
        MoveRaiders(dt);
        MoveRopes(dt);
        if (Act == RaidAct.Duel)
            Cross(dt);
        if (Act == RaidAct.Rout)
        {
            if (ActClock >= RoutTime)
                Win();
        }
        else if (Hull <= 0)
        {
            LostFish += Hold.Count + Raiders.Count(r => r.Loot != null);
            Hold.Clear();
            Raiders.Clear();
            Hooks.Clear();
            Finish(TripEnd.Robbed);
        }
        else if (Morale <= Floor)
        {
            NextAct();
        }
    }

    private void NextAct()
    {
        Volley = 0;
        Stun = 0;
        Raiders.RemoveAll(r => !r.Back && r.Kind != "nuts");
        foreach (var g in Hooks.ToList())
            Drop(g);
        if (Act == RaidAct.Duel)
        {
            // Lo que llevaba alguna gaviota en el pico cae a la bodega.
            foreach (var r in Raiders.Where(r => r.Loot != null))
                Hold.Add(r.Loot!);
            Raiders.Clear();
            Ring(SeaCue.BigHit, Captain);
        }

        Act++;
        ActClock = 0;
        if (Act == RaidAct.Rout)
            return;
        Cues.Enqueue(SeaCue.Act);
        Raiders.Add(new Raider { Kind = Hull < MaxHull ? "plank" : "nuts", From = Ship + new Vector2(-40, -60), To = Boat + new Vector2(34, -4), At = Ship + new Vector2(-40, -60), Time = 3.4f, Arc = 74 });
        shotIn = 0.6f;
        hookIn = 0.1f;
        volleyIn = 3.2f;
        gullIn = Act == RaidAct.Boarding ? 9 : 7;
        if (Act != RaidAct.Duel)
            return;
        Duel = DuelMood.Coming;
        Guard = 1;
        parries = bonks = 0;
    }

    // ---------------- Lo que hacen ellos ----------------

    private void Attack(float dt)
    {
        // Cuanto más dura el acto, algo más seguido tiran.
        var rush = 1 + Math.Min(0.3f, ActClock / 90) + (Storm * 0.12f);
        shotIn -= dt * rush;
        gullIn -= dt * rush;
        switch (Act)
        {
            case RaidAct.Cannons:
                gunGap -= dt;
                if (shotIn <= 0)
                {
                    shotIn = 1.8f + (Next() * 0.9f);
                    var roll = Next();
                    shots++;
                    Shoot(roll < 0.12f ? "nuts" : shots > 2 && roll < 0.3f ? "bomb" : "ball");
                    gunGap = Deep > 0 && shots > 3 && roll > 0.78f ? 0.5f : 0;
                }
                else if (gunGap is > 0 and < 0.06f)
                {
                    // Dos balas seguidas.
                    gunGap = 0;
                    shotIn += 0.5f;
                    Shoot("ball");
                }

                if (gullIn <= 0)
                    SendGull();
                break;
            case RaidAct.Boarding:
                if (Volley > 0)
                {
                    Barrage(dt);
                    break;
                }

                hookIn -= dt * rush;
                volleyIn -= dt * rush;
                if (hookIn <= 0 && Hooks.Count + Raiders.Count(r => r.Kind == "hook" && !r.Back) < (Deep > 0 ? 2 : 1))
                {
                    hookIn = 3.6f + Next();
                    var side = Hooks.Any(g => g.Side == 0) || Raiders.Any(r => r is { Kind: "hook", Side: 0 }) ? 1 : Hooks.Any(g => g.Side == 1) || Raiders.Any(r => r is { Kind: "hook", Side: 1 }) ? 0 : rng.Next(2);
                    Raiders.Add(new Raider { Kind = "hook", Side = side, From = RopeStart(side), At = RopeStart(side), To = RopeEnd(side), Time = 1.7f, Arc = side == 0 ? 34 : 10 });
                    Ring(SeaCue.Swish, RopeStart(side));
                }
                else if (volleyIn <= 0)
                {
                    volleyIn = 9.5f + (Next() * 3);
                    Volley = VolleyWarn;
                    Cues.Enqueue(SeaCue.Warn);
                }
                else if (shotIn <= 0)
                {
                    shotIn = 3.6f + (Next() * 1.4f);
                    Shoot(Next() < 0.2f ? "nuts" : "ball");
                }

                break;
            case RaidAct.Duel:
                if (shotIn <= 0 && Duel == DuelMood.Dizzy)
                {
                    shotIn = 9;
                    Shoot("nuts");
                }

                break;
        }
    }

    private void Shoot(string kind)
    {
        var gun = rng.Next(3);
        GunFlash[gun] = 1;
        var to = kind == "bomb" ? new Vector2(Boat.X + 92 + (Next() * 16), Water + 8) : Boat + new Vector2((Next() * 60) - 24, -10 - (Next() * 16));
        var from = Ship + new Vector2(Guns[gun], -10);
        Raiders.Add(new Raider { Kind = kind, From = from, At = from, To = to, Time = kind switch { "nuts" => 2.7f, "bomb" => 2.3f, _ => 1.95f }, Arc = 82 + (Next() * 46) });
        Ring(SeaCue.Cannon, from);
    }

    private void SendGull()
    {
        gullIn = 5.4f + (Next() * 2.6f);
        if (Hold.Count == 0)
            return;
        var from = Ship + new Vector2(-10, -96);
        Raiders.Add(new Raider { Kind = "gull", From = from, At = from, To = Boat + new Vector2(-24, -26), Time = 2.6f, Arc = 26 + (Next() * 30) });
    }

    /// <summary>La andanada: avisa, disparan los tres cañones a la vez y solo vale estar a cubierto.</summary>
    private void Barrage(float dt)
    {
        var was = Volley;
        Volley = Math.Max(0, Volley - dt);
        if (was > VolleyFly && Volley <= VolleyFly)
        {
            for (var i = 0; i < 6; i++)
            {
                var from = Ship + new Vector2(Guns[i % 3], -10);
                GunFlash[i % 3] = 1;
                Raiders.Add(new Raider { Kind = "shell", From = from, At = from, To = Boat + new Vector2(-52 + (i * 21), -14 - (i % 2 * 12)), Time = VolleyFly * (0.94f + (i * 0.02f)), Arc = 26 + (i % 3 * 12) });
            }

            Ring(SeaCue.Cannon, Ship);
        }

        if (Volley > 0)
            return;
        if (Brace > 0)
        {
            Shake = 0.5f;
            Good(0.18f);
            Cues.Enqueue(SeaCue.Braced);
        }
        else
        {
            Ouch();
            Cues.Enqueue(SeaCue.Bump);
        }
    }

    private void MoveRaiders(float dt)
    {
        for (var i = Raiders.Count - 1; i >= 0; i--)
        {
            var r = Raiders[i];
            r.K += dt / (r.Back ? r.Kind switch { "gull" => 1.36f, "fall" => r.Time, _ => 0.75f } : r.Time);
            r.Spin += dt * 8;
            if (r is { Kind: "hook", Back: false })
                r.To = RopeEnd(r.Side);
            r.At = Vector2.Lerp(r.From, r.To, r.K) - new Vector2(0, MathF.Sin(MathF.Min(1, r.K) * MathF.PI) * r.Arc);
            if (r.K < 1)
                continue;
            Raiders.RemoveAt(i);
            if (r.Back)
            {
                if (r.Loot != null)
                {
                    // Solo cuenta como perdido si escapa con él.
                    LostFish++;
                    Flawless = false;
                }
                else if (r.Kind == "fall")
                    Ring(SeaCue.Overboard, r.At);
                else if (r.Kind is "ball" or "hook")
                {
                    Beat(r.Power);
                    Ring(SeaCue.BigHit, r.At);
                }

                continue;
            }

            switch (r.Kind)
            {
                case "ball":
                    Ouch();
                    Cues.Enqueue(SeaCue.Bump);
                    break;
                case "bomb":
                case "plank":
                    Ring(SeaCue.Plop, r.At);
                    break;
                case "hook":
                    Hooks.Add(new Grapple { Side = r.Side, Shake = 1 });
                    Ring(SeaCue.Bite, r.At);
                    break;
                case "gull":
                    Steal(r.At);
                    break;
            }
        }
    }

    /// <summary>Agarra un pez y sale volando: aún se le puede quitar.</summary>
    private void Steal(Vector2 at)
    {
        if (Hold.Count == 0)
            return;
        var k = rng.Next(Hold.Count);
        var loot = Hold[k];
        Hold.RemoveAt(k);
        Combo = 0;
        Raiders.Add(new Raider { Kind = "gull", From = at, To = Ship + new Vector2(-10, -110), At = at, Back = true, Loot = loot, Arc = 34 });
        Cues.Enqueue(SeaCue.GullSteals);
    }

    private void MoveRopes(float dt)
    {
        for (var i = Hooks.Count - 1; i >= 0; i--)
        {
            var g = Hooks[i];
            g.Shake = Math.Max(0, g.Shake - (dt * 3));
            if (Stun <= 0)
                g.Mate += dt / (4.9f - (Deep * 0.25f));
            if (g.Mate < 1)
                continue;

            // Ha subido a bordo: se lleva un pez, o rompe una tabla si no queda ninguno.
            Hooks.RemoveAt(i);
            if (Hold.Count > 0)
            {
                Steal(MateAt(g));
            }
            else
            {
                Ouch();
                Cues.Enqueue(SeaCue.Bump);
            }
        }
    }

    // ---------------- Lo que hace tu moogle ----------------

    /// <summary>Un golpe de remo donde apunta el ratón.</summary>
    private void Hit(Vector2 mouse)
    {
        if (Charged && Vector2.Distance(mouse, NutCannon) < 22)
        {
            FireNuts();
            return;
        }

        Swing = 1;
        if (Act == RaidAct.Duel && Fence(mouse))
            return;
        var hit = Raiders.Where(r => r.Kind is not ("shell" or "fall") && (!r.Back || r.Loot != null)).OrderBy(r => Vector2.Distance(r.At, mouse)).FirstOrDefault(r => Vector2.Distance(r.At, mouse) < (r.Kind is "ball" or "bomb" ? 26 : 30));
        var rope = Hooks.Where(g => Vector2.Distance(RopeAt(g.Side, 0.9f), mouse) < 26).OrderBy(g => Vector2.Distance(RopeAt(g.Side, 0.9f), mouse)).FirstOrDefault();
        var mate = Hooks.FirstOrDefault(g => g.Mate >= 0 && Vector2.Distance(MateAt(g), mouse) < 25);
        if (mate != null && (hit == null || Vector2.Distance(MateAt(mate), mouse) <= Vector2.Distance(hit.At, mouse)) && (rope == null || Vector2.Distance(MateAt(mate), mouse) <= Vector2.Distance(RopeAt(rope.Side, 0.9f), mouse)))
        {
            Fall(MateAt(mate));
            mate.Mate = -0.45f;
            Beat(1, 0.5f);
            Good(0.12f);
            return;
        }

        if (hit != null)
        {
            Swat(hit);
            return;
        }

        if (rope == null)
            return;
        rope.Cuts--;
        rope.Shake = 1;
        Ring(SeaCue.Chop, RopeAt(rope.Side, 0.9f));
        if (rope.Cuts > 0)
            return;
        Beat(rope.Mate >= 0 ? 2 : 1, 0.5f);
        Good(0.16f);
        Drop(rope);
    }

    /// <summary>La cuerda se parte; quien fuera por ella, al agua.</summary>
    private void Drop(Grapple g)
    {
        if (g.Mate >= 0)
            Fall(MateAt(g));
        Hooks.Remove(g);
        Ring(SeaCue.Snap, RopeEnd(g.Side));
    }

    private void Fall(Vector2 at)
    {
        Raiders.Add(new Raider { Kind = "fall", From = at, At = at, To = new Vector2(at.X + 22, Water + 6), Back = true, Time = 0.85f, Arc = 24 });
        Ring(SeaCue.GullOut, at);
    }

    private void Swat(Raider r)
    {
        switch (r.Kind)
        {
            case "nuts":
                BootyNuts += 3;
                Raiders.Remove(r);
                Ring(SeaCue.Coin, r.At);
                return;
            case "plank":
                Raiders.Remove(r);
                Hull = Math.Min(MaxHull, Hull + 1);
                Ring(SeaCue.Repair, r.At);
                return;
            case "bomb":
                // Esas no se tocan.
                Raiders.Remove(r);
                Ouch();
                Ring(SeaCue.Boom, r.At);
                return;
            case "gull":
                if (r.Loot != null)
                {
                    // Suelta el pez, que cae otra vez en la bodega.
                    Hold.Add(r.Loot);
                    r.Loot = null;
                }

                r.Back = true;
                r.From = r.At;
                r.To = Ship + new Vector2(30, -130);
                r.K = 0;
                gulls++;
                if (gulls % 2 == 0)
                    Beat(1, 0.6f);
                Good(0.1f);
                Ring(SeaCue.GullOut, r.At);
                return;
            default:
                var best = r.Kind == "ball" && r.K >= PerfectAt;
                r.Back = true;
                r.From = r.At;
                r.To = Ship + new Vector2(-14, -22);
                r.K = 0;
                r.Arc = 24;
                r.Power = best ? 2 : 1;
                Good(best ? 0.2f : 0.12f);
                Ring(best ? SeaCue.Perfect : SeaCue.Deflect, r.At);
                return;
        }
    }

    /// <summary>Dispara el cañón de nueces: barre lo que venga por el aire y los deja atontados.</summary>
    public void FireNuts()
    {
        if (!Charged)
            return;
        Charge = 0;
        nutsIn = 0.75f;
        Cues.Enqueue(SeaCue.NutShot);
        for (var i = 0; i < 7; i++)
            Raiders.Add(new Raider { Kind = "kupo", From = NutCannon, At = NutCannon, To = Act == RaidAct.Duel ? Captain + new Vector2((i * 5) - 15, -22 - (i % 3 * 7)) : Ship + new Vector2(-58 + (i * 17), -14 - (i % 3 * 24)), Time = 0.7f + (i * 0.05f), Arc = 60 + (i % 4 * 12) });
    }

    private void MoveNuts(float dt)
    {
        if (nutsIn <= 0)
            return;
        nutsIn -= dt;
        if (nutsIn > 0 || Act == RaidAct.Rout)
            return;
        Raiders.RemoveAll(r => !r.Back && r.Kind is "ball" or "bomb" or "shell" or "hook");
        Volley = 0;
        foreach (var g in Hooks.Where(g => g.Mate >= 0))
        {
            Fall(MateAt(g));
            g.Mate = -0.45f;
        }

        Stun = 2.4f;
        if (Act == RaidAct.Duel && Duel != DuelMood.Coming)
        {
            CaptainFlash = 1;
            Reel();
            Beat(2);
        }
        else
        {
            Beat(3);
        }

        Ring(SeaCue.BigHit, Act == RaidAct.Duel ? Captain - new Vector2(0, 24) : Ship + new Vector2(-14, -40));
    }

    // ---------------- A espada ----------------

    /// <summary>Un fotograma del duelo.</summary>
    private void Cross(float dt)
    {
        switch (Duel)
        {
            case DuelMood.Coming:
                if (ActClock > ActPause)
                    Rest(0.7f);
                break;
            case DuelMood.Wait:
                wait -= dt;
                if (wait > 0)
                    break;
                Duel = DuelMood.Wind;
                Guard = (Guard + 1 + rng.Next(2)) % 3;
                WindLeft = WindTime;
                feint = Deep > 0 && Next() < 0.3f;
                Ring(SeaCue.Swish, Captain);
                break;
            case DuelMood.Wind:
                WindLeft -= dt;
                if (feint && WindLeft < WindTime * 0.55f)
                {
                    // Un amago: cambia de sitio, pero deja tiempo para verlo.
                    feint = false;
                    Guard = (Guard + 1 + rng.Next(2)) % 3;
                    WindLeft = MathF.Max(WindLeft, 0.95f);
                    Ring(SeaCue.Swish, Captain);
                }

                if (WindLeft > 0)
                    break;
                Lunge = 1;
                if (Brace > 0)
                {
                    // Agacharse también vale, pero no cuenta como parada.
                    Cues.Enqueue(SeaCue.Braced);
                }
                else
                {
                    Ouch();
                    Cues.Enqueue(SeaCue.Bump);
                }

                Rest(1);
                break;
            case DuelMood.Dizzy:
                DizzyLeft -= dt;
                if (DizzyLeft <= 0)
                    Rest(0.7f);
                break;
        }
    }

    private void Rest(float time)
    {
        Duel = DuelMood.Wait;
        wait = time + (Next() * 0.35f);
    }

    private void Reel()
    {
        Duel = DuelMood.Dizzy;
        DizzyLeft = 2.6f;
        parries = bonks = 0;
        Ring(SeaCue.Dizzy, Captain);
    }

    /// <summary>Un golpe de tu moogle en el duelo. Falso si no iba con el capitán.</summary>
    private bool Fence(Vector2 mouse)
    {
        if (Duel == DuelMood.Dizzy && Vector2.Distance(mouse, Captain - new Vector2(0, 24)) < 38)
        {
            if (bonk > 0)
                return true;
            bonk = 0.26f;
            bonks++;
            CaptainFlash = 1;
            Beat(1, 0.3f);
            Good(0.06f);
            Ring(SeaCue.BigHit, Captain - new Vector2(0, 30));
            if (bonks >= 3 && Morale > 0)
                Rest(0.9f);
            return true;
        }

        if (Duel != DuelMood.Wind)
            return false;
        var spot = Enumerable.Range(0, 3).OrderBy(i => Vector2.Distance(GuardAt(i), mouse)).First();
        if (Vector2.Distance(GuardAt(spot), mouse) > 25)
            return false;
        if (spot != Guard || WindLeft > ParryFrom)
        {
            lag = 0.35f;
            Ring(SeaCue.Early, GuardAt(spot));
            return true;
        }

        var best = WindLeft <= ParryBest;
        Lunge = 1;
        parries++;
        Good(best ? 0.2f : 0.12f);
        if (best)
            Beat(1, 0.3f);
        Ring(best ? SeaCue.Perfect : SeaCue.Clash, GuardAt(spot));
        if (parries >= ParriesNeeded)
            Reel();
        else
            Rest(0.75f);
        return true;
    }

    /// <summary>Por dónde va volando el capitán al final (de 0 a 1), y dónde cae su sombrero.</summary>
    public float RoutK => Act == RaidAct.Rout ? Math.Clamp(ActClock / 1.35f, 0, 1) : 0;

    public Vector2 RoutAt => Vector2.Lerp(Barrel - new Vector2(0, 19), new Vector2(Ship.X - 30, Water + 6), RoutK) - new Vector2(0, MathF.Sin(RoutK * MathF.PI) * 104);

    private void Win()
    {
        Raiders.Clear();
        Hooks.Clear();
        Beaten = true;
        sea.Data.PiratesBeaten++;
        sea.Store(Hold);
        BootyNuts += 22 + rng.Next(14) + (Deep * 10) + (Flawless ? 10 : 0);
        BootyStamps++;
        foreach (var kind in new[] { "branch", "stone", "feather", "shell" }.OrderBy(_ => rng.Next()).Take(2))
            Booty[kind] = Booty.GetValueOrDefault(kind) + 2;
        Cues.Enqueue(SeaCue.Win);
        Go(TripPhase.Sea);
        Leave();
    }
}
