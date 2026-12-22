using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Game;

namespace PocketMog.UI.Games;

/// <summary>
/// Atrapa nueces: el gran nogal suelta nueces y hay que cogerlas con la cesta. Un clic salta (para los globos con ayudas).
/// Cada nuez llena el medidor de fiesta; al llenarse, llueven nueces doradas y no caen bombas. A ratos sopla el viento y una ardilla tira puñados.
/// </summary>
internal sealed class CatchGame : SoloGame
{
    private const float Floor = 300, MogScale = 0.92f, FeverNeed = 14, FeverTime = 4.5f, JumpTime = 0.62f, JumpHigh = 52;

    private readonly List<Drop> drops = new();
    private float x;
    private float vel;
    private float clock;
    private float spawn = 0.4f;
    private float dizzy;
    private float jump = -1;
    private float hop;
    private float gift = 5;
    private Drop? balloon;
    private float magnet;
    private float shield;
    private float big;
    private float fever;
    private float feverLeft;
    private float wind;
    private float windLeft;
    private float windNext = 9;
    private float squirrelX = -1;
    private float squirrelDir = 1;
    private float squirrelNext = 12;
    private float squirrelThrow;
    private int squirrelNuts;
    private float bonusTime;
    private int score;
    private int combo;
    private int bestCombo;
    private int nuts;
    private int gold;
    private int bombs;
    private float started;
    private bool clearBombs;

    public CatchGame(GameHost host)
        : base(host) => x = host.Width / 2;

    private enum Kind
    {
        Nut,
        Golden,
        Bomb,
        Magnet,
        Shield,
        Big,
        Clock,
    }

    private sealed class Drop
    {
        public Kind Kind;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Turn;
        public float Spin;
        public float Age;
        public bool Bounced;
    }

    public override bool CountsDown => true;

    private float Seconds => (H.Easy ? 45 : 40) + bonusTime;

    private float Speed => H.By(0.8f, 1f, 1.35f);

    private double Bombs => H.By(0.06, 0.12, 0.2);

    private float Reach => H.By(33f, 33f, 28f) * (big > 0 ? 1.5f : 1);

    private bool Fever => feverLeft > 0;

    private float Lift => jump < 0 ? 0 : MathF.Sin(Math.Min(1, jump / JumpTime) * MathF.PI) * JumpHigh;

    /// <summary>Altura de la boca de la cesta.</summary>
    private float Mouth => Floor - 42 - Lift;

    public override float Left => 1 - (clock / Seconds);

    public override string Hint => dizzy > 0 ? T("catch2.hint_dizzy")
        : Fever ? T("catch2.hint_fever")
        : balloon != null ? T("catch2.hint_balloon")
        : windLeft > 0 ? T("catch2.hint_wind")
        : T("catch2.hint");

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        started += dt;
        dizzy = Math.Max(0, dizzy - dt);
        magnet = Math.Max(0, magnet - dt);
        shield = Math.Max(0, shield - dt);
        big = Math.Max(0, big - dt);
        hop = Math.Max(0, hop - dt);
        Move(dt, input);
        Weather(dt);
        Squirrel(dt);
        Rain(dt);
        Gift(dt);
        Fall(dt);
        if (clearBombs)
            NoBombs();
        if (Fever)
        {
            feverLeft -= dt;
            fever = Math.Max(0, feverLeft / FeverTime * FeverNeed);
        }

        if (clock >= Seconds)
            End();
    }

    public override void After(float dt)
    {
        jump = -1;
        vel = 0;
        for (var i = drops.Count - 1; i >= 0; i--)
        {
            drops[i].Pos += drops[i].Vel * dt;
            if (drops[i].Pos.Y > Floor)
                drops.RemoveAt(i);
        }
    }

    private void Move(float dt, in GameInput input)
    {
        var before = x;
        if (dizzy <= 0 && input.Inside)
        {
            var to = Math.Clamp(input.Mouse.X, 24, W - 24);
            x += (to - x) * Math.Min(1, dt * 12);
        }

        x = Math.Clamp(x, 24, W - 24);
        vel += (((x - before) / Math.Max(0.001f, dt)) - vel) * Math.Min(1, dt * 14);
        if (jump >= 0)
        {
            jump += dt;
            if (jump >= JumpTime)
            {
                jump = -1;
                Fx.Burst(BitShape.Smoke, new Vector2(x, Floor), 5, 40, Vg.Col(214, 200, 170), 4, 0, 0.4f);
            }
        }
        else if ((input.Click || input.Space) && dizzy <= 0)
        {
            jump = 0;
            H.Sound(SoundCue.Play);
            Fx.Burst(BitShape.Leaf, new Vector2(x, Floor), 4, 70, Vg.Col(132, 190, 90), 3);
        }
    }

    private void Weather(float dt)
    {
        if (windLeft > 0)
        {
            windLeft -= dt;
            if (H.Chance(dt * 9))
                Fx.Add(BitShape.Leaf, new Vector2(wind > 0 ? -6 : W + 6, H.Dice(40, 260)), new Vector2(wind * 5, H.Dice(-10, 40)), 2.6f, Vg.Col(170, 190, 84), 3.6f, 20);
            return;
        }

        windNext -= dt;
        if (windNext > 0 || Fever)
            return;
        windNext = H.Dice(10, 14);
        windLeft = 4;
        wind = (H.Chance(0.5) ? -1 : 1) * H.By(26f, 40f, 56f);
        Fx.Say(new Vector2(W / 2, 90), T("catch2.wind"), Vg.Col(196, 232, 255));
    }

    private void Squirrel(float dt)
    {
        if (squirrelX < 0)
        {
            squirrelNext -= dt;
            if (squirrelNext > 0)
                return;
            squirrelDir = H.Chance(0.5) ? 1 : -1;
            squirrelX = squirrelDir > 0 ? 0 : 1;
            squirrelNuts = H.By(3, 4, 5);
            squirrelThrow = 0.7f;
            return;
        }

        squirrelX += squirrelDir * dt * 0.24f;
        squirrelThrow -= dt;
        if (squirrelThrow <= 0 && squirrelNuts > 0)
        {
            squirrelThrow = 0.55f;
            squirrelNuts--;
            drops.Add(new Drop { Kind = Kind.Nut, Pos = SquirrelAt() + new Vector2(0, 6), Vel = new Vector2(squirrelDir * H.Dice(30, 90), -70), Spin = H.Dice(-5, 5) });
            H.Sound(SoundCue.Click);
        }

        if (squirrelX is < 0 or > 1)
        {
            squirrelX = -1;
            squirrelNext = H.Dice(11, 16);
        }
    }

    private Vector2 SquirrelAt() => new((W * 0.08f) + (squirrelX * W * 0.84f), Branch(squirrelX) - 5);

    /// <summary>Altura de la rama grande, de 0 (izquierda) a 1 (derecha).</summary>
    private static float Branch(float k) => 78 - (MathF.Sin(k * MathF.PI) * 20) + (MathF.Sin(k * 9) * 3);

    private void Rain(float dt)
    {
        spawn -= dt;
        if (spawn > 0)
            return;
        var hurry = 1 + Math.Min(1, clock / Seconds);
        var mul = Speed;
        spawn = (0.75f / hurry / MathF.Sqrt(mul)) + H.Dice(0, 0.3f);
        if (Fever)
            spawn *= 0.5f;
        var roll = H.Rng.NextDouble();
        var kind = Fever ? (roll < 0.22 ? Kind.Golden : Kind.Nut) : roll < Bombs ? Kind.Bomb : roll < Bombs + 0.1 ? Kind.Golden : Kind.Nut;
        drops.Add(new Drop
        {
            Kind = kind,
            Pos = new Vector2(H.Dice(26, W - 26), 44),
            Vel = new Vector2(0, H.Dice(82, 132) * hurry * mul),
            Spin = H.Dice(-3, 3),
        });
        if (H.Chance(0.4))
            Fx.Add(BitShape.Leaf, new Vector2(drops[^1].Pos.X, 50), new Vector2(H.Dice(-14, 14), 20), 2.4f, Vg.Col(120, 180, 84), 3.4f, 30);
    }

    /// <summary>De vez en cuando cruza un globo con una ayuda colgando: hay que saltar para cogerla.</summary>
    private void Gift(float dt)
    {
        if (balloon == null)
        {
            gift -= dt;
            if (gift > 0)
                return;
            var right = H.Chance(0.5);
            var kinds = new[] { Kind.Magnet, Kind.Shield, Kind.Big, Kind.Clock };
            balloon = new Drop { Kind = kinds[H.Rng.Next(kinds.Length)], Pos = new Vector2(right ? -20 : W + 20, 158), Vel = new Vector2((right ? 1 : -1) * W / 8f, 0) };
            return;
        }

        balloon.Age += dt;
        balloon.Pos = new Vector2(balloon.Pos.X + (balloon.Vel.X * dt), 158 + (MathF.Sin(balloon.Age * 2.2f) * 7));
        var box = balloon.Pos + new Vector2(0, 32);
        if (MathF.Abs(box.X - x) < 32 && MathF.Abs(box.Y - (Mouth - 30)) < 40 && Lift > 12)
        {
            Take(balloon.Kind, box);
            balloon = null;
            gift = H.Dice(7, 10);
        }
        else if (balloon.Pos.X < -30 || balloon.Pos.X > W + 30)
        {
            balloon = null;
            gift = H.Dice(5, 8);
        }
    }

    private void Take(Kind kind, Vector2 at)
    {
        Fx.Burst(BitShape.Confetti, at - new Vector2(0, 30), 16, 120, 0, 3);
        Fx.Ring(at, 30, Vg.Col(255, 240, 170));
        H.Sound(SoundCue.Buy);
        switch (kind)
        {
            case Kind.Magnet:
                magnet = 7;
                break;
            case Kind.Shield:
                shield = 12;
                break;
            case Kind.Big:
                big = 9;
                break;
            default:
                bonusTime += 5;
                break;
        }

        Fx.Say(at - new Vector2(0, 20), T("catch2.get_" + kind.ToString().ToLowerInvariant()), Vg.Col(255, 232, 140), 1.2f, 1.3f);
    }

    private void Fall(float dt)
    {
        for (var i = drops.Count - 1; i >= 0; i--)
        {
            var d = drops[i];
            d.Age += dt;
            d.Turn += d.Spin * dt;
            if (d.Bounced || d.Vel.Y < 0 || d.Vel.X != 0)
                d.Vel.Y = Math.Min(d.Vel.Y + (260 * dt), Math.Max(d.Vel.Y, 170 * Speed));
            var push = windLeft > 0 ? wind * (d.Kind == Kind.Bomb ? 0.6f : 1) : 0;
            if (magnet > 0 && d.Kind is Kind.Nut or Kind.Golden && magnet > 0 && MathF.Abs(d.Pos.X - x) < 130)
                push += Math.Clamp((x - d.Pos.X) * 4, -190, 190);
            var was = d.Pos.Y;
            d.Pos += new Vector2(d.Vel.X + push, d.Vel.Y) * dt;
            if (d.Pos.X < 10 || d.Pos.X > W - 10)
                (d.Pos.X, d.Vel.X) = (Math.Clamp(d.Pos.X, 10, W - 10), -d.Vel.X * 0.5f);

            // Entra por la boca de la cesta, o le da la cesta al subir de un salto.
            var mouth = Mouth;
            if (!d.Bounced && d.Pos.Y >= mouth - 7 && was <= mouth + 20 && MathF.Abs(d.Pos.X - x) < Reach && d.Vel.Y > 0)
            {
                drops.RemoveAt(i);
                Catch(d);
                continue;
            }

            if (d.Pos.Y < Floor - 4)
                continue;
            if (d.Kind == Kind.Bomb)
            {
                Boom(d.Pos);
                drops.RemoveAt(i);
            }
            else if (!d.Bounced)
            {
                d.Bounced = true;
                d.Age = 0;
                d.Pos.Y = Floor - 4;
                d.Vel = new Vector2(H.Dice(-40, 40), -70);
                combo = 0;
                Fx.Burst(BitShape.Leaf, new Vector2(d.Pos.X, Floor), 4, 60, Vg.Col(132, 190, 90), 3);
            }
            else
            {
                drops.RemoveAt(i);
                Fx.Burst(BitShape.Smoke, new Vector2(d.Pos.X, Floor), 3, 26, Vg.Col(226, 210, 176), 4, 0, 0.35f);
            }
        }
    }

    /// <summary>Al empezar la fiesta las bombas que quedan se deshacen (fuera del repaso de la lista, que si no se desordena).</summary>
    private void NoBombs()
    {
        clearBombs = false;
        foreach (var d in drops)
        {
            if (d.Kind == Kind.Bomb)
                Fx.Burst(BitShape.Smoke, d.Pos, 5, 40, Vg.Col(226, 220, 236), 5, -10, 0.6f);
        }

        drops.RemoveAll(o => o.Kind == Kind.Bomb);
    }

    private void Boom(Vector2 at)
    {
        Fx.Burst(BitShape.Smoke, at, 9, 80, Vg.Col(96, 88, 104), 7, 0, 0.6f);
        Fx.Burst(BitShape.Star, at, 6, 110, Vg.Col(255, 180, 80), 4);
    }

    private void Catch(Drop d)
    {
        var at = new Vector2(x, Mouth - 14);
        if (d.Kind == Kind.Bomb)
        {
            if (shield > 0)
            {
                shield = 0;
                Fx.Ring(new Vector2(x, Mouth - 10), 46, Vg.Col(170, 224, 255));
                Fx.Burst(BitShape.Drop, at, 14, 130, Vg.Col(190, 232, 255), 3);
                Fx.Say(at, T("catch2.saved"), Vg.Col(190, 232, 255));
                H.Sound(SoundCue.Clean);
                return;
            }

            bombs++;
            score = Math.Max(0, score - 3);
            combo = 0;
            fever = Fever ? fever : Math.Max(0, fever - 4);
            dizzy = H.Hard ? 1.3f : 1;
            Boom(at);
            Fx.Shake(0.4f);
            Fx.Say(at, "-3", Vg.Col(255, 130, 110), 1.4f);
            H.Sound(SoundCue.Lose);
            return;
        }

        var golden = d.Kind == Kind.Golden;
        hop = 0.18f;
        nuts++;
        combo++;
        bestCombo = Math.Max(bestCombo, combo);
        if (golden)
            gold++;
        score += golden ? 5 : 1;
        Fx.Burst(BitShape.Star, at, golden ? 12 : 4, golden ? 130 : 70, golden ? Vg.Col(255, 214, 84) : Vg.Col(255, 240, 190), golden ? 4 : 2.6f);
        Fx.Say(at, golden ? "+5" : "+1", golden ? Vg.Col(255, 222, 96) : Vg.Col(255, 250, 232), golden ? 1.4f : 1, 0.7f);
        H.Sound(golden ? SoundCue.Coin : SoundCue.Click);
        if (Fever)
            return;
        fever += golden ? 3 : 1;
        if (fever < FeverNeed)
            return;
        fever = FeverNeed;
        feverLeft = FeverTime;
        windLeft = 0;
        clearBombs = true;
        Fx.Say(new Vector2(W / 2, 110), T("catch2.fever"), Vg.Col(255, 220, 90), 1.7f, 1.6f);
        Fx.Party(W, 36);
        H.Sound(SoundCue.Celebrate);
    }

    private void End()
    {
        Outcome = new GameOutcome(score, GameStars.Pay(score, 36, 0.25f), 10 + Math.Min(15, score / 3f), T("game2.time_up"), T("catch2.score", score));
        Outcome.Facts.Add(T("catch2.facts", nuts, gold, bombs));
        if (bestCombo >= 5)
            Outcome.Facts.Add(T("game2.combo", bestCombo));
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => ItemPainter.Food(v.At(Vector2.Zero, 0, 0.92f), "kupo_nut", 0), score.ToString()));
        parts.Add(new HudPart(v => GameArt.Clock(v.At(new Vector2(0, 1), 0, 0.95f), clock), Math.Max(0, (int)MathF.Ceiling(Seconds - clock)).ToString(), Seconds - clock < 6 ? Vg.Col(255, 150, 120) : 0));
        if (combo >= 5)
            parts.Add(new HudPart(v => v.Star(0, 0, 10, Vg.Col(255, 150, 96), clock * 2), "x" + combo, Vg.Col(255, 196, 136)));
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Grove(v, t);
        if (squirrelX >= 0)
            Squirrel(v.At(SquirrelAt(), 0, 0.95f), squirrelDir, t);
        foreach (var d in drops)
        {
            if (d.Pos.Y < Floor - 4)
                v.Ellipse(d.Pos.X, Floor + 2, 9 * (0.4f + (0.6f * d.Pos.Y / Floor)), 2.4f, Vg.Col(40, 50, 30, (int)(80 * d.Pos.Y / Floor)));
        }

        if (balloon != null)
            Balloon(v, balloon, t);
        Mog(v, t);
        foreach (var d in drops)
        {
            var o = v.At(d.Pos, MathF.Sin(d.Turn) * 0.4f, 1.1f);
            if (d.Kind == Kind.Golden)
                GameProps.GoldGlow(o, t);
            if (d.Kind == Kind.Bomb)
                GameProps.Bomb(o, t);
            else
                ItemPainter.Food(o, "kupo_nut", t);
            if (d.Kind == Kind.Golden)
                GameProps.GoldSparks(o, t);
        }

        // Hierba por delante, para que el moogle esté dentro del claro.
        for (var gx = -4f; gx < W + 10; gx += 19)
            GameArt.Tuft(v, gx, 333, 13 + (MathF.Abs(MathF.Sin(gx)) * 7), Vg.Col(74, 138, 72), t);
        if (Fever)
        {
            var k = 0.5f + (0.5f * MathF.Sin(t * 8));
            v.Rect(-20, -20, W + 20, 350, Vg.Col(255, 216, 96, (int)(18 + (16 * k))));
        }

        FeverBar(v, t);
    }

    private void Mog(Vg v, float t)
    {
        var over = Outcome != null;
        var p = dizzy > 0 ? GameArt.Dizzy(t) : MogPose.Neutral;
        var run = Math.Clamp(MathF.Abs(vel) / 160, 0, 1);
        var step = t * 17;
        p.Jump = Lift / MogScale;
        p.Tilt += Math.Clamp(vel / 900, -0.2f, 0.2f);
        p.Bob = -MathF.Abs(MathF.Sin(step)) * 4 * run * (jump < 0 ? 1 : 0);
        p.FootL = new Vector2(MathF.Sin(step) * 7, Math.Min(0, -MathF.Cos(step) * 5)) * run;
        p.FootR = new Vector2(-MathF.Sin(step) * 7, Math.Min(0, MathF.Cos(step) * 5)) * run;
        p.Wing = MathF.Sin(t * (jump >= 0 ? 30 : 13)) * (jump >= 0 ? 0.7f : 0.35f);
        p.Squash = hop > 0 ? 0.07f * (hop / 0.18f) : jump is >= 0 and < 0.1f ? 0.08f : 0;
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandL = new Vector2(-20, -31);
        p.HandR = new Vector2(20, -31);
        if (dizzy <= 0)
        {
            p.LookY = -0.6f;
            p.LookX = Math.Clamp(vel / 200, -1, 1);
            p.Eyes = over || Fever ? Eyes.Star : hop > 0 ? Eyes.Happy : Eyes.Open;
            p.Mouth = PocketMog.UI.Mouth.Open;
        }

        var m = GameArt.Mog(v, x, Floor + 4, MogScale, H.Look, p, t);
        var hands = MogPainter.HandsAt(H.Look, p);
        var mid = (hands.Left + hands.Right) / 2;
        var k = big > 0 ? 2.75f : 2f;
        var basket = m.At(mid + new Vector2(0, 1), p.Tilt, k * (1 + (hop * 0.5f)));
        for (var i = 0; i < Math.Min(7, nuts); i++)
        {
            var (row, col) = i < 4 ? (0, i - 1.5f) : (1, i - 5f);
            ItemPainter.Food(basket.At(new Vector2(col * 4.4f, -5 - (row * 3.6f)), i * 0.7f, 0.3f), "kupo_nut", 0);
        }

        GardenPainter.Basket(basket);
        TacklePainter.Fist(m, H.Look, hands.Left, hands.R, t);
        TacklePainter.Fist(m, H.Look, hands.Right, hands.R, t);
        if (shield > 0)
            GameArt.Bubble(v.At(new Vector2(x, Floor - 40 - Lift)), 54, t, shield < 2 ? 0.5f + (0.5f * MathF.Sin(t * 12)) : 1);
        if (magnet > 0)
        {
            for (var i = 0; i < 3; i++)
            {
                var r = 30 + ((((t * 1.2f) + (i / 3f)) % 1) * 70);
                v.Arc(x, Mouth - 4, r, r * 0.6f, 3.4f, 6, Vg.Col(255, 140, 150, (int)(150 * (1 - ((r - 30) / 70)))), 2);
            }
        }
    }

    private static void Balloon(Vg v, Drop b, float t)
    {
        var o = v.At(b.Pos, MathF.Sin(b.Age * 2) * 0.08f);
        var col = b.Kind switch { Kind.Magnet => Vg.Col(240, 112, 116), Kind.Shield => Vg.Col(112, 176, 236), Kind.Big => Vg.Col(236, 176, 84), _ => Vg.Col(150, 206, 112) };
        GameArt.Balloon(o, col, t, 8);
        var gift = o.At(new Vector2(0, 34));
        gift.Circle(0, 0, 15, Vg.Col(255, 250, 230, 210), Vg.Darken(col, 0.3f), 1.6f);
        var icon = gift.At(Vector2.Zero, 0, 0.8f);
        switch (b.Kind)
        {
            case Kind.Magnet:
                GameArt.Magnet(icon);
                break;
            case Kind.Shield:
                GameArt.Shield(icon);
                break;
            case Kind.Big:
                GardenPainter.Basket(icon);
                break;
            default:
                GameArt.Clock(icon.At(new Vector2(0, 1), 0, 0.9f), t);
                break;
        }
    }

    /// <summary>Medidor de fiesta, a la izquierda: una nuez dorada que se va llenando.</summary>
    private void FeverBar(Vg v, float t)
    {
        const float X = 15, Top = 96, Bottom = 246;
        var k = Math.Clamp(fever / FeverNeed, 0, 1);
        Craft.Round(v, X - 7, Top - 2, X + 7, Bottom + 2, 7, Vg.Col(74, 44, 34, 225), Vg.Col(255, 224, 150, 220), 1.6f);
        var y = Bottom - ((Bottom - Top) * k);
        if (k > 0.03f)
        {
            Craft.Round(v, X - 4.6f, y, X + 4.6f, Bottom, 4.6f, Fever ? Vg.Hsv(t * 0.8f, 0.45f, 1) : Vg.Mix(Vg.Col(240, 150, 60), Vg.Col(255, 222, 92), k));
            v.Line(X - 2, y + 4, X - 2, Bottom - 4, Vg.Col(255, 255, 255, 120), 1.5f);
        }

        var pulse = Fever ? 1 + (0.12f * MathF.Sin(t * 14)) : 1;
        var nut = v.At(new Vector2(X, Top - 8), 0, 0.85f * pulse);
        v.Circle(X, Top - 8, 13, Vg.Col(74, 44, 34, 225), Vg.Col(255, 224, 150, 220), 1.6f);
        ItemPainter.Food(nut, "kupo_nut", t);
    }

    private static void Squirrel(Vg v, float dir, float t)
    {
        v.Stretch *= new Vector2(dir, 1);
        var fur = Vg.Col(198, 116, 70);
        var line = ScenePainter.Ink(fur);
        var run = MathF.Sin(t * 20);
        v.Fan(new Vector2(-15, -14), new Vector2[] { new(-7, -3), new(-13, -4), new(-21, -9), new(-23, -18), new(-17, -26), new(-9, -25), new(-13, -20), new(-14, -14), new(-9, -8) }, fur, line, 1.4f);
        v.Curve(-11, -7, -19, -12, -15, -23, Vg.Lighten(fur, 0.35f), 2);
        v.Line(-4, -2, -6 + (run * 3), 1, line, 3);
        v.Line(5, -2, 7 - (run * 3), 1, line, 3);
        v.Ellipse(0, -5 + run * 0.5f, 9, 5.6f, fur, line, 1.4f);
        v.Ellipse(1.4f, -3.6f, 5.6f, 3, Vg.Col(250, 226, 190));
        v.Tri(5, -15, 7.6f, -20, 10, -14.6f, fur, line, 1.1f);
        v.Circle(9.4f, -10, 6, fur, line, 1.4f);
        v.Ellipse(12, -8.2f, 3, 2.4f, Vg.Col(250, 226, 190));
        v.Circle(10.6f, -11, 1.4f, line);
        v.Circle(11, -11.4f, 0.5f, Vg.Col(255, 255, 255));
        v.Circle(14.8f, -9, 1, line);
        ItemPainter.Food(v.At(new Vector2(12, -2), 0, 0.42f), "kupo_nut", 0);
    }

    /// <summary>El claro del gran nogal: bosque al fondo, tronco enorme, la rama por donde corre la ardilla y la copa cargada de nueces.</summary>
    private void Grove(Vg v, float t)
    {
        var w = W;
        GameArt.Grad(v, -20, -20, w + 20, 190, Vg.Col(118, 196, 236), Vg.Col(222, 244, 226));
        GameArt.Grad(v, -20, 190, w + 20, 260, Vg.Col(222, 244, 226), Vg.Col(236, 240, 190));

        // Rayos de sol, colinas y arboleda lejana.
        for (var i = 0; i < 4; i++)
        {
            var bx = (w * (0.12f + (i * 0.26f))) + (MathF.Sin((t * 0.3f) + i) * 8);
            v.Poly(new Vector2[] { new(bx, 20), new(bx + 30, 20), new(bx + 86, 250), new(bx + 24, 250) }, Vg.Col(255, 252, 200, 26));
        }

        GameArt.Ground(v, w, x0 => 196 + (MathF.Sin(x0 * 0.018f) * 12), 260, Vg.Col(170, 212, 162), Vg.Col(142, 190, 142));
        for (var i = 0; i < (int)(w / 38) + 1; i++)
        {
            var bx = (i * 38) + (MathF.Sin(i * 3.1f) * 9);
            var r = 17 + (MathF.Abs(MathF.Sin(i * 1.7f)) * 9);
            v.Rect(bx - 2.4f, 208, bx + 2.4f, 232, Vg.Col(136, 124, 112));
            v.Circle(bx, 204, r, Vg.Col(130, 184, 136));
            v.Circle(bx - (r * 0.25f), 204 - (r * 0.25f), r * 0.66f, Vg.Col(152, 202, 148));
        }

        GameArt.Ground(v, w, x0 => 238 + (MathF.Sin((x0 * 0.013f) + 2) * 7), 350, Vg.Col(146, 202, 108), Vg.Col(108, 166, 88), 1.8f);

        // Tronco enorme en el centro, con puerta y ventana de una casita.
        var c = w / 2;
        var trunk = v.At(new Vector2(c, 286));
        trunk.Ellipse(0, 0, 118, 12, Vg.Col(60, 92, 50, 90));
        ScenePainter.Bole(trunk, 250, 47, Vg.Col(158, 112, 84));
        for (var i = 0; i < 9; i++)
            trunk.Curve(-34 + (i * 8.6f), -230, -28 + (i * 7.4f), -120, -44 + (i * 11.4f), -14, Vg.Col(112, 74, 60, 130), 1.5f);
        trunk.Fan(new Vector2(0, -26), new Vector2[] { new(-17, 0), new(-17, -30), new(-11, -44), new(0, -49), new(11, -44), new(17, -30), new(17, 0) }, Vg.Col(120, 72, 54), Vg.Col(74, 44, 40), 3);
        trunk.Fan(new Vector2(0, -24), new Vector2[] { new(-13, -1), new(-13, -29), new(-8, -40), new(0, -44), new(8, -40), new(13, -29), new(13, -1) }, Vg.Col(206, 118, 84), Vg.Col(120, 66, 52), 1.6f);
        trunk.Line(-4.5f, -42, -4.5f, -1, Vg.Col(160, 86, 64), 1.2f);
        trunk.Line(4.5f, -42, 4.5f, -1, Vg.Col(160, 86, 64), 1.2f);
        Craft.Knob(trunk, 8.6f, -20, 2);
        trunk.Heart(0, -31, 4.4f, Vg.Col(255, 226, 150));
        trunk.Circle(0, -92, 13, Vg.Col(120, 72, 54), Vg.Col(74, 44, 40), 2.6f);
        trunk.Circle(0, -92, 9.6f, Vg.Col(255, 226, 140));
        trunk.Line(-9.6f, -92, 9.6f, -92, Vg.Col(120, 72, 54), 1.8f);
        trunk.Line(0, -101.6f, 0, -82.4f, Vg.Col(120, 72, 54), 1.8f);
        foreach (var s in stackalloc[] { -1, 1 })
            GameArt.Flower(trunk, s * 27, 0, 15, s < 0 ? Vg.Col(248, 150, 176) : Vg.Col(250, 214, 110), t);
        GardenPainter.Sprig(trunk, -30, -116, 10, -2.4f, Vg.Col(126, 184, 88));

        // Copa de fondo, ramas y nueces que cuelgan.
        for (var i = 0; i <= (int)(w / 52) + 1; i++)
            ScenePainter.Foliage(v, i * 52, 24 + (MathF.Sin(i * 2.2f) * 8), 42, Vg.Col(98, 162, 84), i * 5, t);
        var bark = Vg.Col(150, 104, 80);
        Span<Vector2> limb = stackalloc Vector2[25];
        for (var i = 0; i < limb.Length; i++)
        {
            var k = i / 24f;
            limb[i] = new Vector2((w * 0.02f) + (k * w * 0.96f), Branch((k * 0.96f / 0.84f) - 0.0714f) + 2);
        }

        for (var i = 1; i < limb.Length; i++)
        {
            var fat = 5 + (MathF.Sin(i / 24f * MathF.PI) * 7);
            v.Line(limb[i - 1].X, limb[i - 1].Y, limb[i].X, limb[i].Y, ScenePainter.Ink(bark), fat + 3);
        }

        for (var i = 1; i < limb.Length; i++)
        {
            var fat = 5 + (MathF.Sin(i / 24f * MathF.PI) * 7);
            v.Line(limb[i - 1].X, limb[i - 1].Y, limb[i].X, limb[i].Y, bark, fat);
            v.Line(limb[i - 1].X, limb[i - 1].Y - (fat * 0.25f), limb[i].X, limb[i].Y - (fat * 0.25f), Vg.Lighten(bark, 0.22f), fat * 0.2f);
        }

        for (var i = 0; i < (int)(w / 44); i++)
        {
            var nx = 24 + (i * 44) + (MathF.Sin(i * 5.3f) * 9);
            var ny = 74 + (MathF.Sin(i * 2.9f) * 9);
            var sway = MathF.Sin((t * 1.5f) + i) * 1.6f;
            v.Curve(nx, ny - 22, nx, ny - 14, nx + sway, ny - 6, Vg.Col(96, 128, 62), 1.8f);
            ItemPainter.Food(v.At(new Vector2(nx + sway, ny), sway * 0.05f, 0.72f), "kupo_nut", 0);
        }

        for (var i = 0; i <= (int)(w / 60) + 1; i++)
            ScenePainter.Foliage(v, 18 + (i * 60), -2 + (MathF.Sin(i * 1.4f) * 6), 38, Vg.Col(124, 188, 92), (i * 7) + 2, t);

        // Suelo del claro.
        GameArt.Ground(v, w, x0 => 286 + (MathF.Sin(x0 * 0.03f) * 2.4f), 350, Vg.Col(122, 186, 92), Vg.Col(86, 146, 74), 1.8f);
        for (var i = 0; i < (int)(w / 34); i++)
        {
            var gx = 12 + (i * 34) + (MathF.Sin(i * 7.7f) * 10);
            if (i % 3 == 0)
                GameArt.Flower(v, gx, 292, 9, i % 2 == 0 ? Vg.Col(255, 246, 246) : Vg.Col(250, 180, 200), t);
            else
                GameArt.Tuft(v, gx, 292, 8, Vg.Col(92, 156, 76), t);
        }
    }
}
