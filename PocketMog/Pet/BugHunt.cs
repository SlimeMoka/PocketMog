using System;
using System.Collections.Generic;
using System.Numerics;

namespace PocketMog.Pet;

public enum HuntPhase
{
    /// <summary>Se mueven las hojas: algo va a salir.</summary>
    Rustle,

    /// <summary>A por él.</summary>
    Chase,
    Caught,
    Lost,
}

/// <summary>Cosas que pasan, para los sonidos y las chispas.</summary>
public enum HuntCue
{
    Rustle,
    Appear,
    Swing,
    Miss,
    Scare,
    Tired,

    /// <summary>Estaba dentro, pero se ha escurrido (los legendarios, la primera vez).</summary>
    Slip,
    Catch,
    Perfect,
    Escape,

    /// <summary>El pompón de la red atrae al que se iba a librar por poco.</summary>
    Pull,
}

/// <summary>
/// La caza con red, sin dibujo. La red sigue al ratón y el moogle corre detrás; al pulsar, da un redazo donde está el aro.
/// Si uno se acerca corriendo el bicho se asusta y huye, y huir lo cansa: cansado se para un momento, que es la ocasión.
/// Cada bicho se mueve según su carácter. Cazarlo pronto, en el centro del aro y sin fallar hace que salga más grande.
/// Medidas en unidades de la escena (alto = 330).
/// </summary>
public sealed class BugHunt
{
    /// <summary>Radio del aro de la red de siempre.</summary>
    public const float NetRadius = 25;

    /// <summary>Por dónde pueden andar la red y los bichos.</summary>
    public const float Top = 84, Floor = 252, Bottom = 300, Side = 34;

    private const float RustleTime = 1.3f;
    private const float WindUp = 0.15f, Strike = 0.15f, Recover = 0.62f;

    private readonly Random rng;
    private readonly Func<BugDef> pick;
    private Vector2 goal;
    private Vector2 dash;
    private float fleeing;
    private float pause;
    private float beat;
    private float hop;
    private float hopSpan;
    private Vector2 hopFrom;
    private Vector2 hopTo;
    private float spin;
    private Vector2 lastNet;
    private bool resolved;
    private float hidden;

    public BugHunt(Random rng, Func<BugDef> pick, NetDef? tool = null)
    {
        Tool = tool ?? NetCatalog.Basic;
        this.rng = rng;
        this.pick = pick;
        Width = 500;
        Net = lastNet = new Vector2(150, 220);
        Begin();
    }

    /// <summary>La red que lleva; se puede cambiar entre un bicho y otro.</summary>
    public NetDef Tool { get; set; }

    /// <summary>Radio del aro de esta red.</summary>
    public float Radius => NetRadius * (1 + Tool.Size);

    /// <summary>El pompón de la red ya ha atraído a este bicho.</summary>
    public bool Pulled { get; private set; }

    public HuntPhase Phase { get; private set; }

    /// <summary>Segundos en la fase actual.</summary>
    public float Clock { get; private set; }

    public float Width { get; private set; }

    public BugDef Bug { get; private set; } = null!;

    /// <summary>Centro del bicho. <see cref="Lift"/> es lo que está por encima de su sombra.</summary>
    public Vector2 Pos { get; private set; }

    public float Lift { get; private set; }

    /// <summary>Donde se le ve, con el salto incluido.</summary>
    public Vector2 At => Pos - new Vector2(0, Lift);

    public Vector2 Vel { get; private set; }

    public bool Right { get; private set; } = true;

    /// <summary>Centro del aro de la red.</summary>
    public Vector2 Net { get; private set; }

    public Vector2 NetVel { get; private set; }

    /// <summary>El moogle mira a la derecha (la red queda siempre delante de él).</summary>
    public bool Facing { get; private set; } = true;

    /// <summary>Segundos desde que empezó el redazo; negativo si no hay ninguno.</summary>
    public float Swing { get; private set; } = -1;

    /// <summary>Recorrido del redazo (0-1) para dibujarlo; 0 en reposo.</summary>
    public float SwingArc => Swing < 0 ? 0 : Swing < WindUp ? -0.4f * (Swing / WindUp) : Swing < WindUp + Strike ? -0.4f + (1.4f * ((Swing - WindUp) / Strike)) : 1 - ((Swing - WindUp - Strike) / (Recover - WindUp - Strike));

    /// <summary>Lo asustado que está (0-1): en 1, huye.</summary>
    public float Fear { get; private set; }

    /// <summary>Lo que le queda de fuelle (1-0). En 0 se para a descansar.</summary>
    public float Breath { get; private set; } = 1;

    public bool Tired => pause > 0;

    public bool Fleeing => fleeing > 0;

    /// <summary>A punto de salir disparado: tiembla.</summary>
    public bool Trembling { get; private set; }

    /// <summary>Lo que se ve (1 del todo, 0 invisible): los que se esfuman.</summary>
    public float Seen { get; private set; } = 1;

    /// <summary>Segundos que quedan antes de que se vaya, y los que había.</summary>
    public float Left { get; private set; }

    public float Total { get; private set; }

    public int Misses { get; private set; }

    /// <summary>Veces que se ha escurrido ya de la red.</summary>
    public int Slips { get; private set; }

    /// <summary>Redazos buenos que hacen falta: los raros se escurren una vez y los legendarios, dos.</summary>
    public int Needed => Math.Max(1, (Bug.Rarity switch { FishRarity.Legend => 3, FishRarity.Rare => 2, _ => 1 }) - (Tool.Holds ? 1 : 0));

    /// <summary>Cazado justo en el centro del aro.</summary>
    public bool Perfect { get; private set; }

    /// <summary>Lo bien que se ha cazado (0-1).</summary>
    public float Skill { get; private set; }

    public Queue<HuntCue> Cues { get; } = new();

    /// <summary>Velocidad según lo raro que es.</summary>
    private float Pace => Bug.Rarity switch { FishRarity.Common => 1.12f, FishRarity.Uncommon => 1.28f, FishRarity.Rare => 1.45f, _ => 1.6f };

    /// <summary>Lo atento que está a la red.</summary>
    private float Wary => (1 - Tool.Quiet) * Bug.Rarity switch { FishRarity.Common => 0.58f, FishRarity.Uncommon => 0.76f, FishRarity.Rare => 0.95f, _ => 1.1f };

    /// <summary>Lo que ocupa en la escena: los grandes, más (y son más fáciles de acertar).</summary>
    public float Scale => 0.78f + (0.42f * Math.Clamp(MathF.Log10(Bug.MaxCm) / 1.5f, 0, 1));

    private float High => Bug.Ground ? Floor : Top + 12;

    private float Low => Bug.Ground ? Bottom - 6 : Floor + 18;

    /// <summary>Busca otro bicho.</summary>
    public void Again() => Begin();

    private void Begin()
    {
        Bug = pick();
        Phase = HuntPhase.Rustle;
        Clock = 0;
        Total = Left = Bug.Rarity switch { FishRarity.Common => 11, FishRarity.Uncommon => 12, FishRarity.Rare => 15, _ => 19 };
        Misses = 0;
        Pulled = false;
        Slips = 0;
        Perfect = false;
        Skill = 0;
        Fear = 0;
        Breath = 1;
        Seen = 1;
        Lift = 0;
        pause = fleeing = hidden = beat = 0;
        Trembling = false;
        Swing = -1;
        Vel = Vector2.Zero;
        spin = R(0, MathF.Tau);

        // Sale lejos de la red.
        for (var i = 0; i < 12; i++)
        {
            Pos = goal = Place();
            if (Vector2.Distance(Pos, Net) > 150)
                break;
        }

        hopFrom = hopTo = Pos;
        hop = hopSpan = 0;
        Cues.Enqueue(HuntCue.Rustle);
    }

    private float R(float a, float b) => a + ((float)rng.NextDouble() * (b - a));

    private Vector2 Place() => new(R(Side + 16, Math.Max(Side + 40, Width - Side - 16)), R(High, Low));

    private Vector2 Keep(Vector2 p) => new(Math.Clamp(p.X, Side, Math.Max(Side + 10, Width - Side)), Math.Clamp(p.Y, High, Low));

    /// <summary>
    /// Avanza. <paramref name="aim"/>: dónde está el ratón, en unidades de la escena; null si está fuera (la red se queda quieta).
    /// </summary>
    public void Update(float dt, Vector2? aim, bool pressed, float width)
    {
        Width = Math.Max(220, width);
        Clock += dt;
        MoveNet(dt, aim);
        switch (Phase)
        {
            case HuntPhase.Rustle:
                Pos = Keep(Pos);
                if (Clock >= RustleTime)
                {
                    Phase = HuntPhase.Chase;
                    Clock = 0;
                    Cues.Enqueue(HuntCue.Appear);

                    // Si le esperan con la red encima, sale disparado.
                    if (Vector2.Distance(Net, Pos) < 150)
                    {
                        Flee(1);
                        Breath = 1;
                    }
                }

                break;
            case HuntPhase.Chase:
                Left -= dt;
                Think(dt);
                Sweep(dt, pressed);
                if (Phase == HuntPhase.Chase && Left <= 0 && Swing < 0)
                {
                    Phase = HuntPhase.Lost;
                    Clock = 0;
                    Seen = 1;
                    Cues.Enqueue(HuntCue.Escape);
                }

                break;
            case HuntPhase.Lost:
                // Se va volando o corriendo por el lado que tiene más cerca.
                Right = Pos.X > Width / 2;
                Pos += new Vector2(Right ? 170 : -170, Bug.Ground ? 0 : -70) * dt;
                break;
        }

        if (Phase != HuntPhase.Chase && Swing >= 0)
        {
            Swing += dt;
            if (Swing >= Recover)
                Swing = -1;
        }
    }

    // ---------------- La red ----------------

    private void MoveNet(float dt, Vector2? aim)
    {
        var to = aim is { } a ? new Vector2(Math.Clamp(a.X, Side - 8, Width - Side + 8), Math.Clamp(a.Y, Top - 10, Bottom)) : Net;
        var speed = Phase == HuntPhase.Caught ? 0 : Swing >= 0 ? 70 : 236 * (1 + Tool.Speed);
        var d = to - Net;
        var len = d.Length();
        var step = Math.Min(len, Math.Min(speed, len * 9) * dt);
        if (len > 0.01f)
            Net += d / len * step;
        NetVel = dt > 0 ? (Net - lastNet) / dt : Vector2.Zero;
        lastNet = Net;

        // Se gira hacia donde va; cerca de los bordes, hacia dentro para que quepa el moogle.
        if (Net.X < 74)
            Facing = false;
        else if (Net.X > Width - 74)
            Facing = true;
        else if (MathF.Abs(NetVel.X) > 34 && Swing < 0)
            Facing = NetVel.X > 0;
    }

    private void Sweep(float dt, bool pressed)
    {
        if (Swing < 0)
        {
            if (!pressed)
                return;
            Swing = 0;
            resolved = false;
            Cues.Enqueue(HuntCue.Swing);

            // Si lo ve venir, lo esquiva: cuanto más asustado y más raro, más fácil. Cansado o distraído, no.
            if (pause <= 0 && fleeing <= 0 && Seen > 0.4f && Vector2.Distance(Net, At) < 105 && rng.NextDouble() < Wary * (0.55f + Fear))
                Flee(0.75f);
            return;
        }

        Swing += dt;
        if (!resolved && Swing >= WindUp)
        {
            var off = Vector2.Distance(Net, At);
            var reach = Radius - 2 + (4 * Scale);
            if (Tool.Pulls && !Pulled && Seen > 0.25f && off > reach && off <= reach + 11)
            {
                // ¡Kupó! El pompón tira de él hacia dentro.
                Pulled = true;
                (Pos, off) = (Net + new Vector2(0, Lift), reach);
                Cues.Enqueue(HuntCue.Pull);
            }

            if (Seen > 0.25f && off <= reach)
            {
                resolved = true;
                if (Slips + 1 < Needed)
                {
                    // Se escurre, pero pierde fuelle y regala unos segundos.
                    Slips++;
                    pause = 0;
                    Left = Math.Min(Total, Left + 4);
                    Flee(1.4f);
                    Breath = Math.Clamp(Breath, 0.25f, 0.6f);
                    Cues.Enqueue(HuntCue.Slip);
                    return;
                }

                Perfect = off < Radius * 0.46f && !Pulled;
                var centre = 1 - Math.Clamp((off - 5) / reach, 0, 1);
                Skill = Math.Clamp((0.4f * Math.Clamp(Left / Total * 1.25f, 0, 1)) + (0.35f * centre) + (0.25f * (1 - Math.Min(1, Misses / 4f))), 0, 1);
                Phase = HuntPhase.Caught;
                Clock = 0;
                Seen = 1;
                Trembling = false;
                Cues.Enqueue(Perfect ? HuntCue.Perfect : HuntCue.Catch);
                return;
            }

            if (Swing >= WindUp + Strike)
            {
                resolved = true;
                Misses++;
                Cues.Enqueue(HuntCue.Miss);
                if (off < 130)
                {
                    Fear = Math.Min(1, Fear + 0.6f);
                    if (pause > 0)
                        pause = Math.Min(pause, 0.15f);
                }
            }
        }

        if (Swing >= Recover)
            Swing = -1;
    }

    // ---------------- El bicho ----------------

    private void Think(float dt)
    {
        // Miedo: sube con la red cerca y deprisa; despacito casi no se entera.
        var gap = Vector2.Distance(Net, At);
        var rush = Math.Clamp((NetVel.Length() - 60) / 130, 0, 1);
        if (gap < 128 && pause <= 0 && fleeing <= 0 && Seen > 0.4f)
            Fear += dt * ((0.9f * Wary) + (6 * rush)) * (1.35f - (gap / 128)) * Pace;
        else
            Fear -= dt * 0.22f;
        Fear = Math.Clamp(Fear, 0, 1);

        if (pause > 0)
        {
            // Sin aliento.
            pause -= dt;
            Fear = 0;
            Vel *= MathF.Max(0, 1 - (6 * dt));
            Trembling = false;
            Lift = Math.Max(0, Lift - (60 * dt));
            if (pause <= 0)
                Breath = 1;
            Finish(dt);
            return;
        }

        if (fleeing > 0)
        {
            // Si le pisan los talones, cambia de rumbo.
            fleeing -= dt;
            if (fleeing < 0.45f && gap < 62 && Bug.Mood != BugMood.Hop && Breath > 0.1f)
                Flee(0.8f);
            Breath -= dt * Bug.Rarity switch { FishRarity.Common => 0.4f, FishRarity.Uncommon => 0.32f, FishRarity.Rare => 0.25f, _ => 0.21f };
        }
        else if (Fear >= 1)
        {
            Flee(1);
        }

        if (Breath <= 0 && Lift < 2)
        {
            pause = (1 + Tool.Rest) * Bug.Rarity switch { FishRarity.Common => 1.45f, FishRarity.Uncommon => 1.25f, FishRarity.Rare => 1.1f, _ => 1f };
            fleeing = 0;
            Seen = 1;
            hidden = 0;
            hop = hopSpan = 0;
            hopFrom = hopTo = Pos;
            Cues.Enqueue(HuntCue.Tired);
            return;
        }

        beat -= dt;
        switch (Bug.Mood)
        {
            case BugMood.Hop:
                Hopping(dt);
                return;
            case BugMood.Dart:
                Darting(dt);
                break;
            case BugMood.Spiral:
                Spiraling(dt);
                break;
            case BugMood.Blink:
                Blinking(dt);
                break;
            case BugMood.Crawl:
                Crawling(dt);
                break;
            default:
                Fluttering(dt);
                break;
        }

        Finish(dt);
    }

    /// <summary>Mueve al bicho con su velocidad y lo hace rebotar en los bordes.</summary>
    private void Finish(float dt)
    {
        var next = Pos + (Vel * dt);
        var kept = Keep(next);
        if (kept.X != next.X)
            Vel = new Vector2(-Vel.X * 0.6f, Vel.Y);
        if (kept.Y != next.Y)
            Vel = new Vector2(Vel.X, -Vel.Y * 0.6f);
        Pos = kept;
        if (MathF.Abs(Vel.X) > 9)
            Right = Vel.X > 0;
    }

    /// <summary>Huye de la red, pero hacia donde haya sitio.</summary>
    private void Flee(float force)
    {
        fleeing = R(0.8f, 1.1f) * force;
        Fear = Wary * 0.6f;
        Breath -= 0.08f;
        Trembling = false;
        var away = Pos - Net;
        if (away.LengthSquared() < 1)
            away = new Vector2(R(-1, 1), R(-0.6f, 0.6f));
        away = Vector2.Normalize(away);
        if ((Pos.X < Side + 60 && away.X < 0) || (Pos.X > Width - Side - 60 && away.X > 0))
            away = new Vector2(-away.X * 1.2f, away.Y + (away.Y >= 0 ? 0.7f : -0.7f));
        if ((Pos.Y < High + 24 && away.Y < 0) || (Pos.Y > Low - 24 && away.Y > 0))
            away.Y = -away.Y;
        dash = Vector2.Normalize(away);
        goal = Keep(Pos + (dash * 210));
        if (Bug.Mood == BugMood.Hop)
            Leap(goal, 1.7f);
        if (Bug.Mood == BugMood.Blink)
            hidden = 0.7f;
        Cues.Enqueue(HuntCue.Scare);
    }

    private void Steer(float dt, Vector2 to, float speed, float grip)
    {
        var d = to - Pos;
        var len = d.Length();
        var want = len < 1 ? Vector2.Zero : d / len * speed * Math.Min(1, len / 16);
        Vel += (want - Vel) * Math.Min(1, grip * dt);
    }

    private void Fluttering(float dt)
    {
        if (beat <= 0 || Vector2.Distance(Pos, goal) < 14)
        {
            goal = Place();
            beat = R(1.4f, 2.8f);
        }

        var speed = (fleeing > 0 ? 262 : 64) * Pace;
        Steer(dt, goal, speed, fleeing > 0 ? 7 : 2.4f);
        Vel += new Vector2(MathF.Cos(Clock * 3.1f) * 26, MathF.Sin(Clock * 6.3f) * 105) * dt * (Bug.Ground ? 0 : 1.7f);
    }

    private void Darting(float dt)
    {
        if (fleeing > 0)
        {
            Trembling = false;
            Steer(dt, goal, 275 * Pace, 10);
            beat = 0.7f;
            return;
        }

        if (beat <= 0)
        {
            if (Vector2.Distance(Pos, goal) < 12 || Trembling)
            {
                goal = Place();
                Trembling = false;
                beat = 0.75f;
            }
            else
            {
                // Se clava en el aire: el momento bueno.
                goal = Pos;
                beat = R(1, 1.7f) / Pace;
            }
        }

        var still = Vector2.Distance(Pos, goal) < 12;
        Trembling = still && beat < 0.35f;
        Steer(dt, goal, 225 * Pace, still ? 10 : 6);
    }

    private void Spiraling(float dt)
    {
        spin += dt * (fleeing > 0 ? 5.4f : 2.7f) * Pace;
        if (beat <= 0)
        {
            goal = Place();
            beat = R(2.4f, 4);
        }

        var ring = new Vector2(MathF.Cos(spin) * 46, MathF.Sin(spin) * 27);
        Steer(dt, Keep(goal) + ring, (fleeing > 0 ? 268 : 112) * Pace, fleeing > 0 ? 8 : 5);
    }

    private void Blinking(float dt)
    {
        if (hidden > 0)
        {
            // Mientras no se ve, se cambia de sitio.
            hidden -= dt;
            Seen = Math.Max(0, Seen - (6 * dt));
            Steer(dt, goal, 260 * Pace, 9);
            if (hidden <= 0)
                beat = R(1.7f, 2.7f) / Pace;
            return;
        }

        Seen = Math.Min(1, Seen + (4 * dt));
        Trembling = beat < 0.35f && fleeing <= 0;
        if (beat <= 0)
        {
            hidden = R(0.6f, 0.9f);
            goal = Place();
            Trembling = false;
            return;
        }

        Steer(dt, Pos + new Vector2(MathF.Cos(Clock * 1.3f) * 30, MathF.Sin(Clock * 1.9f) * 20), 34 * Pace, 3);
    }

    private void Crawling(float dt)
    {
        if (fleeing > 0)
        {
            Steer(dt, goal, 248 * Pace, 10);
            beat = 0.4f;
            return;
        }

        if (beat <= 0)
        {
            // Anda un poco, se para, mira y sigue.
            goal = rng.NextDouble() < 0.36 ? Pos : Place();
            beat = goal == Pos ? R(0.6f, 1.2f) : R(1.3f, 2.6f);
        }

        Steer(dt, goal, 42 * Pace, 4);
    }

    // ---------------- Saltos ----------------

    private void Leap(Vector2 to, float force)
    {
        hopFrom = Pos;
        var d = to - Pos;
        var len = Math.Min(d.Length(), 92 * force);
        hopTo = Keep(Pos + (len < 1 ? Vector2.Zero : Vector2.Normalize(d) * len));
        hopSpan = (0.42f + (len / 420)) / MathF.Sqrt(Pace);
        hop = 0.0001f;
        Right = hopTo.X >= hopFrom.X;
    }

    private void Hopping(float dt)
    {
        if (hop > 0)
        {
            hop += dt / hopSpan;
            var k = Math.Min(1, hop);
            Pos = Vector2.Lerp(hopFrom, hopTo, k);
            Lift = MathF.Sin(k * MathF.PI) * (30 + (Vector2.Distance(hopFrom, hopTo) * 0.34f));
            Vel = (hopTo - hopFrom) / hopSpan;
            Trembling = false;
            if (hop >= 1)
            {
                hop = 0;
                Lift = 0;
                Vel = Vector2.Zero;
                beat = fleeing > 0 ? 0.1f : R(0.7f, 1.6f) / Pace;
            }

            return;
        }

        Trembling = beat < 0.28f;
        if (beat <= 0)
            Leap(fleeing > 0 ? goal : Place(), fleeing > 0 ? 1.7f : 1);
    }
}
