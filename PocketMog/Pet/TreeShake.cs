using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

public enum ShakePhase
{
    /// <summary>El moogle corre hacia el árbol.</summary>
    Enter,

    /// <summary>Tres empujones al tronco, a tiempo con la marca.</summary>
    Push,

    /// <summary>Cae la fruta: a cogerla con la cesta.</summary>
    Rain,

    /// <summary>Acaba la sacudida: vacía la cesta en el cajón.</summary>
    Unload,
    Done,
}

/// <summary>Cosas que pasan, para los sonidos y las chispas.</summary>
public enum ShakeCue
{
    Weak,
    Good,
    Perfect,
    Loose,
    Catch,
    Golden,
    Full,
    Bounce,
    Splat,
    RottenSplat,
    Rotten,
    HiveBreak,
    Stung,
    Deliver,
    Dash,

    /// <summary>Racha de diez: el árbol, contento, vuelve de oro una fruta.</summary>
    Streak,
    End,
}

public enum TreeFruitKind
{
    Good,
    Golden,
    Rotten,
    Hive,
}

/// <summary>Una fruta del árbol, desde que cuelga hasta que se coge o se cae.</summary>
public sealed class TreeFruit
{
    public int Slot;
    public TreeFruitKind Kind;
    public string Crop = string.Empty;

    /// <summary>0: brotando; 1: madura.</summary>
    public float Grow;

    /// <summary>Segundos que lleva soltándose (-1: bien agarrada).</summary>
    public float Loose = -1;
    public bool Falling;
    public bool Bounced;

    /// <summary>Baja despacio, colgada de una hoja.</summary>
    public bool Floaty;
    public Vector2 Pos;
    public Vector2 Vel;
    public float Turn;
    public float Air;
}

/// <summary>
/// «Sacude el árbol», sin dibujo. Son tres sacudidas. En cada una se dan tres empujones a tiempo: cuanto mejor salgan, más fruta cae.
/// Luego se corre a cogerla con la cesta: la fruta avisa antes de soltarse, bota una vez en la hierba y hay que esquivar las podridas y los panales.
/// En la cesta caben ocho; en el cajón ya no se pierden.
/// Medidas en unidades de la escena (alto = 330), con el tronco en x = 0.
/// </summary>
public sealed class TreeShake
{
    public const int Rounds = 3, Pushes = 3, Capacity = 8, SlotCount = 14;

    public const float Floor = 300, MogStart = -36, CatchHalf = 25, HiveHalf = 38;

    /// <summary>Media anchura de la zona buena y de la perfecta en la barra (que va de -1 a 1).</summary>
    public const float GoodHalf = 0.28f, PerfectHalf = 0.1f;

    public const float LooseTime = 0.65f, DashRest = 1.4f;

    private const float PushPause = 0.55f, PushLimit = 5;

    /// <summary>Dónde cuelgan las frutas: x de -1 a 1 dentro de la copa, y altura.</summary>
    private static readonly Vector2[] Spots =
    {
        new(-0.94f, 132), new(-0.79f, 100), new(-0.64f, 143), new(-0.5f, 112), new(-0.34f, 140), new(-0.2f, 96), new(-0.07f, 124),
        new(0.08f, 98), new(0.21f, 134), new(0.35f, 108), new(0.5f, 144), new(0.65f, 104), new(0.8f, 137), new(0.94f, 112),
    };

    private readonly Random rng;
    private readonly List<TreeFruit> queue = new();
    private readonly List<string> basket = new();
    private readonly List<string> crate = new();
    private readonly List<int> basketGold = new();
    private float spawn;
    private float dash;
    private float vel;
    private int power;

    public TreeShake(Random? rng = null)
    {
        this.rng = rng ?? new Random();
        Fill();
        foreach (var f in Fruits)
            f.Grow = 1;
    }

    /// <summary>Media anchura de la escena; se puede cambiar a mitad de partida.</summary>
    public float Half { get; set; } = 220;

    /// <summary>Altura de la boca de la cesta (depende de lo alto que sea el moogle).</summary>
    public float CatchY { get; set; } = 212;

    public ShakePhase Phase { get; private set; }

    public float Clock { get; private set; }

    /// <summary>Sacudida en curso, de 0 a 2.</summary>
    public int Round { get; private set; }

    public List<TreeFruit> Fruits { get; } = new();

    public Queue<ShakeCue> Cues { get; } = new();

    /// <summary>Dónde ha pasado lo último que se apuntó en <see cref="Cues"/>.</summary>
    public Queue<Vector2> CueAt { get; } = new();

    /// <summary>Panales rotos: sitio y segundos que les quedan a las abejas.</summary>
    public List<(float X, float Left)> Swarms { get; } = new();

    public IReadOnlyList<string> Basket => basket;

    public IReadOnlyList<string> Crate => crate;

    public float X { get; private set; } = -150;

    public float Speed => vel;

    public bool Dashing => dash > DashRest - 0.24f;

    /// <summary>0: recién usado; 1: listo para otro acelerón.</summary>
    public float DashReady => 1 - Math.Clamp(dash / DashRest, 0, 1);

    public float Dizzy { get; private set; }

    public float Stung { get; private set; }

    public int Combo { get; private set; }

    public int BestCombo { get; private set; }

    public int Golden { get; private set; }

    public int RottenHits { get; private set; }

    public int Stings { get; private set; }

    public int PerfectPushes { get; private set; }

    /// <summary>Marca de la barra, de -1 a 1.</summary>
    public float Marker { get; private set; } = -1;

    public int PushDone { get; private set; }

    /// <summary>Segundos desde el último empujón (-1: ninguno todavía en esta sacudida).</summary>
    public float PushAge { get; private set; } = -1;

    /// <summary>Cómo ha salido el último empujón: 1 flojo, 2 bueno, 3 perfecto.</summary>
    public int PushGrade { get; private set; }

    /// <summary>Lo que se dobla la copa hacia un lado, en unidades.</summary>
    public float Sway { get; private set; }

    private float SwayVel { get; set; }

    public bool Finished { get; private set; }

    public int Caught => crate.Count + basket.Count;

    public float CrateX => Half - 30;

    public float CanopyHalf => Math.Min(Half * 0.84f, 226);

    public float Gravity => Round switch { 0 => 150, 1 => 172, _ => 196 };

    private float Every => Round switch { 0 => 0.82f, 1 => 0.7f, _ => 0.6f };

    /// <summary>Frutas que faltan por caer en esta sacudida.</summary>
    public int Coming => queue.Count;

    public Vector2 SpotOf(int slot) => new(Spots[slot].X * CanopyHalf, Spots[slot].Y);

    /// <summary>Lo que se desplaza un punto de la copa cuando el árbol se dobla.</summary>
    public static float Bend(float height, float sway) => sway * MathF.Pow(Math.Clamp(height / 190, 0, 1.4f), 1.7f);

    /// <summary>Acaba ya la partida con lo que se lleve (se ha dormido).</summary>
    public void Stop()
    {
        Unload();
        Finished = true;
    }

    public void Update(float dt, float goal, bool click)
    {
        if (Finished)
            return;
        Clock += dt;
        if (PushAge >= 0)
            PushAge += dt;
        Dizzy = Math.Max(0, Dizzy - dt);
        Stung = Math.Max(0, Stung - dt);
        dash = Math.Max(0, dash - dt);
        SwayVel += ((-70 * Sway) - (3.2f * SwayVel)) * dt;
        Sway = Math.Clamp(Sway + (SwayVel * dt), -26, 26);
        foreach (var f in Fruits)
            f.Grow = Math.Min(1, f.Grow + (dt * 1.1f));
        for (var i = Swarms.Count - 1; i >= 0; i--)
        {
            var s = Swarms[i];
            s.Left -= dt;
            if (s.Left <= 0)
                Swarms.RemoveAt(i);
            else
                Swarms[i] = s;
        }

        switch (Phase)
        {
            case ShakePhase.Enter:
                Walk(MogStart, dt);
                if (Math.Abs(X - MogStart) < 2 && Clock > 0.9f)
                    To(ShakePhase.Push);
                break;
            case ShakePhase.Push:
                Walk(MogStart, dt);
                Push(dt, click);
                break;
            case ShakePhase.Rain:
                if (click && dash <= 0 && Dizzy <= 0 && Math.Abs(goal - X) > 12)
                {
                    dash = DashRest;
                    vel = MathF.Sign(goal - X) * 620;
                    Cue(ShakeCue.Dash, new Vector2(X, Floor));
                }

                Walk(goal, dt);
                Drop(dt);
                if (basket.Count > 0 && Dizzy <= 0 && Math.Abs(X - CrateX) < 30)
                    Unload();
                Fall(dt);
                if (queue.Count == 0 && !Fruits.Any(f => f.Falling || f.Loose >= 0))
                    To(ShakePhase.Unload);
                break;
            case ShakePhase.Unload:
                Walk(basket.Count > 0 ? CrateX : X, dt);
                if (basket.Count > 0 && Math.Abs(X - CrateX) < 30)
                    Unload();
                if (basket.Count == 0 && Clock > 0.7f)
                {
                    if (Round + 1 >= Rounds)
                    {
                        To(ShakePhase.Done);
                        Cue(ShakeCue.End, new Vector2(X, CatchY));
                        break;
                    }

                    Round++;
                    Fill();
                    To(ShakePhase.Enter);
                }

                break;
            case ShakePhase.Done:
                vel *= MathF.Exp(-dt * 10);
                if (Clock > 2.6f)
                    Finished = true;
                break;
        }
    }

    private void To(ShakePhase phase)
    {
        Phase = phase;
        Clock = 0;
        if (phase == ShakePhase.Push)
        {
            PushDone = 0;
            PushAge = -1;
            power = 0;
            Marker = -1;
        }
    }

    private void Cue(ShakeCue cue, Vector2 at)
    {
        Cues.Enqueue(cue);
        CueAt.Enqueue(at);
    }

    /// <summary>Rellena los huecos de la copa: cada sacudida trae algo más que esquivar.</summary>
    private void Fill()
    {
        var free = Enumerable.Range(0, SlotCount).Except(Fruits.Select(f => f.Slot)).OrderBy(_ => rng.Next()).ToList();
        var (rotten, hive, gold) = Round switch { 0 => (2, 0, 1), 1 => (3, 1, 1), _ => (3, 1, 2) };
        rotten -= Fruits.Count(f => f.Kind == TreeFruitKind.Rotten);
        hive -= Fruits.Count(f => f.Kind == TreeFruitKind.Hive);
        foreach (var slot in free)
        {
            var kind = gold-- > 0 ? TreeFruitKind.Golden : hive-- > 0 ? TreeFruitKind.Hive : rotten-- > 0 ? TreeFruitKind.Rotten : TreeFruitKind.Good;
            Fruits.Add(new TreeFruit
            {
                Slot = slot,
                Kind = kind,
                Crop = GardenCatalog.ShakeFruits[rng.Next(GardenCatalog.ShakeFruits.Length)],
                Floaty = kind == TreeFruitKind.Good && rng.NextDouble() < 0.2,
                Pos = SpotOf(slot),
            });
        }
    }

    // ---------------- Empujar ----------------

    private void Push(float dt, bool click)
    {
        // Tras cada empujón, un momento para ver cómo ha salido.
        if (PushAge >= 0 && PushAge < PushPause)
            return;
        if (PushDone >= Pushes)
        {
            Shaken();
            return;
        }

        var wait = PushAge >= 0 ? PushAge - PushPause : Clock;
        var step = wait * (Round switch { 0 => 1.5f, 1 => 1.75f, _ => 2 });
        var lap = step % 4;
        Marker = lap < 2 ? lap - 1 : 3 - lap;
        if ((!click || wait < 0.15f) && wait < PushLimit)
            return;
        var off = click ? Math.Abs(Marker) : 1;
        PushGrade = off <= PerfectHalf ? 3 : off <= GoodHalf ? 2 : 1;
        if (PushGrade == 3)
            PerfectPushes++;
        power += PushGrade;
        PushDone++;
        PushAge = 0;
        SwayVel += PushGrade switch { 3 => 210, 2 => 140, _ => 60 };
        Cue(PushGrade switch { 3 => ShakeCue.Perfect, 2 => ShakeCue.Good, _ => ShakeCue.Weak }, new Vector2(0, 200));
    }

    /// <summary>Según la fuerza, cuánta fruta va a caer y en qué orden (que se pueda llegar de una a la siguiente).</summary>
    private void Shaken()
    {
        var n = (int)MathF.Round(6 + ((Fruits.Count - 6) * (power - Pushes) / (2f * Pushes)));
        var left = Fruits.OrderBy(f => f.Kind == TreeFruitKind.Golden ? 0.35 : rng.NextDouble()).Take(n).ToList();
        queue.Clear();
        var at = X;
        while (left.Count > 0)
        {
            var near = left.Where(f => Math.Abs(SpotOf(f.Slot).X - at) < 170).ToList();
            var next = near.Count > 0 ? near[rng.Next(near.Count)] : left.MinBy(f => Math.Abs(SpotOf(f.Slot).X - at))!;
            left.Remove(next);
            queue.Add(next);
            if (next.Kind is TreeFruitKind.Good or TreeFruitKind.Golden)
                at = SpotOf(next.Slot).X;
        }

        spawn = 0.35f;
        To(ShakePhase.Rain);
    }

    // ---------------- Coger ----------------

    private void Walk(float goal, float dt)
    {
        goal = Math.Clamp(goal, 24 - Half, Half - 24);
        var top = Dizzy > 0 ? 0 : Stung > 0 ? 170f : 310f;
        var want = Math.Clamp((goal - X) * 11, -top, top);
        if (!Dashing)
            vel += (want - vel) * (1 - MathF.Exp(-dt * 16));
        var to = X + (vel * dt);

        // El acelerón frena al llegar al ratón.
        if (Dashing && (goal - X) * (goal - to) <= 0)
        {
            to = goal;
            vel = 0;
            dash = DashRest - 0.24f;
        }

        X = Math.Clamp(to, 24 - Half, Half - 24);
    }

    private void Drop(float dt)
    {
        spawn -= dt;
        if (spawn > 0 || queue.Count == 0)
            return;
        var f = queue[0];
        queue.RemoveAt(0);
        f.Loose = 0;
        SwayVel += rng.Next(2) == 0 ? 26 : -26;
        Cue(ShakeCue.Loose, SpotOf(f.Slot));

        // Las que no hay que coger salen casi a la vez que la siguiente.
        spawn = f.Kind is TreeFruitKind.Rotten or TreeFruitKind.Hive ? Every * 0.55f : Every;
    }

    private void Fall(float dt)
    {
        for (var i = Fruits.Count - 1; i >= 0; i--)
        {
            var f = Fruits[i];
            if (!f.Falling)
            {
                f.Pos = SpotOf(f.Slot);
                if (f.Loose < 0)
                    continue;
                f.Loose += dt;
                if (f.Loose < LooseTime)
                    continue;
                f.Falling = true;
                f.Pos.X += Bend(Floor - f.Pos.Y, Sway);
                f.Vel = new Vector2(0, 8);
            }

            var before = f.Pos.Y;
            f.Air += dt;
            f.Vel.Y += Gravity * dt;
            if (f.Floaty && !f.Bounced)
            {
                f.Vel.Y = Math.Min(f.Vel.Y, 78);
                f.Vel.X = MathF.Cos(f.Air * 3.2f) * 52;
            }

            f.Pos += f.Vel * dt;
            f.Pos.X = Math.Clamp(f.Pos.X, 16 - Half, Half - 16);
            f.Turn += dt * (f.Floaty && !f.Bounced ? 0 : 3 + (f.Vel.X * 0.05f));

            // Entra en la cesta por arriba, con un poco de manga ancha.
            var over = before < CatchY + 12 && f.Pos.Y >= CatchY && f.Vel.Y > 0;
            if (over && Dizzy <= 0 && Math.Abs(f.Pos.X - X) < CatchHalf && Take(f))
            {
                Fruits.RemoveAt(i);
                continue;
            }

            if (f.Pos.Y < Floor || f.Vel.Y <= 0)
                continue;
            if (f.Kind is TreeFruitKind.Good or TreeFruitKind.Golden && !f.Bounced)
            {
                f.Bounced = true;
                f.Pos.Y = Floor;
                f.Vel = new Vector2(rng.Next(-34, 35), -MathF.Sqrt(2 * Gravity * (Floor - CatchY + 20)));
                Cue(ShakeCue.Bounce, f.Pos);
                continue;
            }

            Fruits.RemoveAt(i);
            switch (f.Kind)
            {
                case TreeFruitKind.Rotten:
                    Cue(ShakeCue.RottenSplat, f.Pos);
                    break;
                case TreeFruitKind.Hive:
                    Swarms.Add((f.Pos.X, 2.2f));
                    Cue(ShakeCue.HiveBreak, f.Pos);
                    break;
                default:
                    Combo = 0;
                    Cue(ShakeCue.Splat, f.Pos);
                    break;
            }
        }

        if (Stung <= 0)
        {
            var at = Swarms.FindIndex(s => Math.Abs(s.X - X) < HiveHalf);
            if (at >= 0)
            {
                Swarms.RemoveAt(at);
                Sting();
            }
        }
    }

    /// <summary>Cae en la cesta. Devuelve si la fruta desaparece (si la cesta está llena, rebota).</summary>
    private bool Take(TreeFruit f)
    {
        switch (f.Kind)
        {
            case TreeFruitKind.Rotten:
                RottenHits++;
                Dizzy = 0.95f;
                vel = 0;
                Combo = 0;
                Lose(2);
                Cue(ShakeCue.Rotten, f.Pos);
                return true;
            case TreeFruitKind.Hive:
                Sting();
                return true;
        }

        if (basket.Count >= Capacity)
        {
            f.Vel = new Vector2(f.Pos.X < X ? -70 : 70, -90);
            f.Bounced = true;
            Cue(ShakeCue.Full, f.Pos);
            return false;
        }

        basket.Add(f.Crop);
        if (f.Kind == TreeFruitKind.Golden)
        {
            basketGold.Add(basket.Count - 1);
            Cue(ShakeCue.Golden, f.Pos);
        }
        else
        {
            Cue(ShakeCue.Catch, f.Pos);
        }

        Combo++;
        BestCombo = Math.Max(BestCombo, Combo);
        if (Combo % 10 == 0 && Fruits.FirstOrDefault(o => o.Kind == TreeFruitKind.Good && !o.Falling) is { } gift)
        {
            gift.Kind = TreeFruitKind.Golden;
            gift.Floaty = false;
            Cue(ShakeCue.Streak, SpotOf(gift.Slot));
        }

        return true;
    }

    /// <summary>¿La fruta que va en ese sitio de la cesta es de las doradas?</summary>
    public bool GoldInBasket(int index) => basketGold.Contains(index);

    private void Sting()
    {
        Stings++;
        Stung = 1.9f;
        Combo = 0;
        Lose(3);
        Cue(ShakeCue.Stung, new Vector2(X, CatchY));
    }

    private void Lose(int n)
    {
        for (; n > 0 && basket.Count > 0; n--)
        {
            basket.RemoveAt(basket.Count - 1);
            basketGold.Remove(basket.Count);
        }
    }

    private void Unload()
    {
        if (basket.Count == 0)
            return;
        crate.AddRange(basket);
        Golden += basketGold.Count;
        basket.Clear();
        basketGold.Clear();
        Cue(ShakeCue.Deliver, new Vector2(CrateX, 262));
    }
}
