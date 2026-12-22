using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Tenis visto de lado contra un bot, a dos juegos. El moogle corre hacia el ratón; el clic golpea y el clic derecho hace una dejada.
/// Cuanto más centrada llega la pelota, mejor sale el golpe; tres golpes perfectos cargan el «golpe kupo».
/// </summary>
internal sealed class TennisGame : SoloGame
{
    private const float Ground = 270, Gravity = 430, NetTop = 38, Ball = 5, Reach = 38, K = 0.66f;

    private readonly Side me = new();
    private readonly Side bot = new();
    private readonly List<Vector2> trail = new();
    private Vector2 ball;
    private Vector2 speed;
    private float turn;
    private Phase phase = Phase.Serve;
    private bool mineServe = true;
    private bool toMe;
    private int bounces;
    private int rally;
    private float wait;
    private float clock;
    private float botThink;
    private float botGoal;
    private bool botMiss;
    private float quality;
    private int charge;
    private bool super;
    private float mouse = 100;
    private string banner = string.Empty;
    private uint bannerCol;
    private int perfects;
    private int longest;
    private int faults;
    private float cheerMe;
    private float cheerBot;

    public TennisGame(GameHost host)
        : base(host)
    {
        Rival = Buddy.Bot(host.Rng);
        me.X = 80;
        bot.X = host.Width - 80;
        Ready();
    }

    private enum Phase
    {
        /// <summary>El que saca tiene la pelota en la mano.</summary>
        Serve,

        /// <summary>La pelota está en el aire, lista para sacar.</summary>
        Toss,
        Play,
        Point,
    }

    private sealed class Side
    {
        public float X;
        public float Vel;
        public float Swing = 9;
        public bool Overhead;
        public float Armed;
        public bool Drop;
        public int Points;
        public int Games;
        public float Step;
    }

    public Buddy Rival { get; }

    public override bool CountsDown => true;

    public override string Hint => phase switch
    {
        Phase.Serve => mineServe ? T("tennis2.serve") : T("tennis2.rival_serve", Rival.MogName),
        Phase.Toss when mineServe => T("tennis2.toss"),
        _ => super ? T("tennis2.super") : T("tennis2.hint"),
    };

    private float Net => W / 2;

    private float RunMe => 250 * Math.Clamp(W / 440, 1, 1.4f);

    private float RunBot => H.By(135f, 156f, 176f) * Math.Clamp(W / 440, 0.85f, 1.3f);

    /// <summary>Dónde está la pelota y si viene hacia el jugador, para las pruebas.</summary>
    public (Vector2 Ball, Vector2 Speed, bool ToMe, bool Serving, bool Tossed, int Bounces, float MyX) Look => (ball, speed, toMe, phase == Phase.Serve && mineServe, phase == Phase.Toss && mineServe, bounces, me.X);

    // ---------------- Reglas ----------------

    private void Ready()
    {
        phase = Phase.Serve;
        wait = mineServe ? 0 : 1.2f;
        bounces = 0;
        rally = 0;
        super = false;
        trail.Clear();
        botGoal = W - (mineServe ? 46 : 44);
        ball = Hand(mineServe);
    }

    private Vector2 Hand(bool mine) => new((mine ? me.X : bot.X) + (mine ? 15 : -15), Ground - 30);

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        if (input.Inside)
            mouse = input.Mouse.X;
        cheerMe = Math.Max(0, cheerMe - dt);
        cheerBot = Math.Max(0, cheerBot - dt);
        me.Swing += dt;
        bot.Swing += dt;
        me.Armed = Math.Max(0, me.Armed - dt);

        // El que saca se queda en el fondo hasta golpear.
        var serving = phase is Phase.Serve or Phase.Toss;
        Run(me, serving && mineServe ? 46 : Math.Clamp(mouse, 20, Net - 24), RunMe, dt);
        Run(bot, botGoal, RunBot, dt);

        switch (phase)
        {
            case Phase.Serve:
                ball = Hand(mineServe);
                wait -= dt;
                if (mineServe ? (input.Click || input.Space) && MathF.Abs(me.X - 46) < 6 : wait <= 0 && MathF.Abs(bot.X - botGoal) < 4)
                {
                    phase = Phase.Toss;
                    speed = new Vector2(mineServe ? 12 : -12, -262);
                    H.Sound(SoundCue.Click);
                }

                return;
            case Phase.Toss:
                Toss(dt, input);
                return;
            case Phase.Point:
                wait -= dt;
                Fly(dt, false);
                if (wait <= 0)
                    NextPoint();
                return;
        }

        if (input.Click || input.Space || input.RightClick)
        {
            // Se puede pulsar un pelín antes de que llegue.
            me.Armed = 0.2f;
            me.Drop = input.RightClick;
            if (me.Swing > 0.3f && !toMe)
                me.Swing = 0;
        }

        Fly(dt, true);
        if (phase != Phase.Play)
            return;
        if (toMe && me.Armed > 0 && InReach(me.X))
            HitMine();
        else if (!toMe)
            BotPlays(dt);
    }

    private static void Run(Side s, float to, float max, float dt)
    {
        var want = Math.Clamp((to - s.X) * 9, -max, max);
        s.Vel += Math.Clamp(want - s.Vel, -max * 9 * dt, max * 9 * dt);
        s.X += s.Vel * dt;
        s.Step += s.Vel * dt;
    }

    private bool InReach(float x) => MathF.Abs(ball.X - x) < Reach && ball.Y > Ground - 100 && ball.Y < Ground + 2;

    private void Toss(float dt, in GameInput input)
    {
        speed.Y += Gravity * dt;
        ball += speed * dt;
        turn += dt * 5;
        var hit = mineServe ? (input.Click || input.Space) && speed.Y > -170 : speed.Y > H.By(60f, 30f, 10f);
        if (hit)
        {
            // Arriba del todo es donde mejor se pega.
            quality = Math.Clamp(1 - (MathF.Abs(speed.Y) / 190), 0.05f, 1);
            if (!mineServe)
                quality = H.Dice(H.By(0.2f, 0.4f, 0.6f), 1);
            var s = mineServe ? me : bot;
            s.Swing = 0;
            s.Overhead = true;
            phase = Phase.Play;
            rally = 1;
            Strike(!mineServe, mineServe ? W - H.Dice(70, 150) : H.Dice(70, 150), 1.16f - (0.34f * quality));
            if (mineServe && quality > 0.82f)
                Perfect();
            return;
        }

        if (ball.Y < Ground - 26 || speed.Y < 0)
            return;

        // Se le ha caído: una segunda oportunidad.
        if (mineServe && faults++ == 0)
        {
            Fx.Say(ball + new Vector2(0, -40), T("tennis2.fault"), Vg.Col(255, 190, 150));
            H.Sound(SoundCue.Sad);
            phase = Phase.Serve;
            return;
        }

        Score(!mineServe);
    }

    /// <summary>Lanza la pelota para que bote en <paramref name="x"/>, con la altura justa para pasar la red.</summary>
    private void Strike(bool mine, float x, float time)
    {
        toMe = mine;
        bounces = 0;
        var floor = Ground - Ball;
        for (var i = 0; i < 24; i++)
        {
            speed = new Vector2((x - ball.X) / time, ((floor - ball.Y) - (0.5f * Gravity * time * time)) / time);
            var at = (Net - ball.X) / speed.X;
            var over = at <= 0 ? 0 : ball.Y + (speed.Y * at) + (0.5f * Gravity * at * at);
            if (at <= 0 || over < Ground - NetTop - 10)
                break;
            time += 0.05f;
        }

        trail.Clear();
        Fx.Ring(ball, 14 + (16 * quality), super ? Vg.Col(255, 214, 90) : Vg.Col(255, 255, 230), 0.3f);
        H.Sound(SoundCue.Click);
        if (!mine)
        {
            // El bot tarda un poco en reaccionar y a veces calcula mal.
            botThink = H.By(0.42f, 0.28f, 0.16f) + H.Dice(0, 0.1f);
            var hard = (quality * 0.2f) + (super ? 0.35f : 0) + (Math.Min(rally, 20) * 0.006f);
            botMiss = H.Chance(H.By(0.27f, 0.21f, 0.17f) + (hard * H.By(0.8f, 0.5f, 0.32f)));
        }
        else
        {
            botGoal = W - H.Dice(80, 110);
        }
    }

    private void HitMine()
    {
        var off = MathF.Abs(ball.X - (me.X + 12)) / Reach;
        var high = ball.Y < Ground - 66;
        quality = Math.Clamp(1.12f - off - ((0.2f - me.Armed) * 1.2f), 0.05f, 1);
        me.Armed = 0;
        me.Swing = 0;
        me.Overhead = high;
        rally++;
        longest = Math.Max(longest, rally);
        if (quality < 0.16f && H.Chance(0.4))
        {
            // Le da con el marco: se queda en la red.
            Fx.Say(ball + new Vector2(0, -24), T("tennis2.frame"), Vg.Col(255, 170, 150));
            speed = new Vector2((Net - ball.X) * 1.6f, -110);
            toMe = false;
            bounces = 0;
            botMiss = true;
            return;
        }

        if (super && !me.Drop)
        {
            quality = 1;
            Fx.Say(ball + new Vector2(0, -36), T("tennis2.kupo"), Vg.Col(255, 220, 100), 1.4f);
            Fx.Burst(BitShape.Star, ball, 14, 180, Vg.Col(255, 220, 100), 4, 120, 0.8f);
            Fx.Shake(0.2f, 4);
            Strike(false, W - H.Dice(26, 60), 0.55f);
            super = false;
            H.Sound(SoundCue.Celebrate);
            return;
        }

        if (me.Drop)
            Strike(false, Net + H.Dice(26, 46) + ((1 - quality) * 44), 0.95f);
        else if (high)
            Strike(false, W - H.Dice(30, 110), 0.72f - (0.18f * quality));
        else
            Strike(false, W - H.Dice(26, 60) - ((1 - quality) * 110), 1.16f - (0.36f * quality));
        if (quality > 0.8f)
            Perfect();
    }

    private void Perfect()
    {
        perfects++;
        Fx.Say(ball + new Vector2(0, -30), T("tennis2.perfect"), Vg.Col(255, 232, 140), 1.1f, 0.8f);
        H.Note(Math.Min(7, charge + 3));
        if (super || ++charge < 3)
            return;
        charge = 0;
        super = true;
        Fx.Ring(new Vector2(me.X, Ground - 40), 50, Vg.Col(255, 214, 90), 0.7f);
    }

    private void BotPlays(float dt)
    {
        botThink -= dt;
        if (botThink > 0)
            return;

        // Va a donde caerá la pelota después de botar.
        var land = Landing();
        botGoal = Math.Clamp(land, Net + 24, W - 18);
        var ready = ball.X > Net + 18 && InReach(bot.X) && (bounces == 1 ? speed.Y > -40 || ball.X > bot.X : ball.Y < Ground - 60 && quality < 0.4f && H.Hard);
        if (!ready)
            return;
        if (botMiss)
        {
            if (bot.Swing > 1)
            {
                bot.Swing = 0;
                bot.Overhead = false;
            }

            return;
        }

        bot.Swing = 0;
        bot.Overhead = ball.Y < Ground - 66;
        rally++;
        longest = Math.Max(longest, rally);
        quality = H.Dice(0.3f, 1);
        var drop = H.Chance(H.By(0.04, 0.12, 0.2));
        if (drop)
            Strike(true, Net - H.Dice(34, 58), 1.02f);
        else
            Strike(true, H.Dice(26, Net * 0.62f), (H.By(1.34f, 1.22f, 1.12f) - (0.12f * quality)) * Math.Clamp(W / 440, 1, 1.25f));
    }

    private float Landing()
    {
        if (bounces >= 1)
            return ball.X + (speed.X * Math.Max(0, -speed.Y / Gravity));
        var h = Ground - Ball - ball.Y;
        var t = (-speed.Y + MathF.Sqrt(Math.Max(0, (speed.Y * speed.Y) + (2 * Gravity * h)))) / Gravity;
        return ball.X + (speed.X * t) + (speed.X * 0.72f * 0.34f);
    }

    private void Fly(float dt, bool live)
    {
        var before = ball.X;
        speed.Y += Gravity * dt;
        ball += speed * dt;
        turn += speed.X * dt * 0.05f;
        trail.Add(ball);
        if (trail.Count > 14)
            trail.RemoveAt(0);

        // La red.
        if ((before - Net) * (ball.X - Net) <= 0 && ball.Y > Ground - NetTop && before != ball.X)
        {
            speed = new Vector2(-speed.X * 0.14f, speed.Y * 0.3f);
            ball.X = Net + (before < Net ? -Ball : Ball);
            if (live)
                Score(toMe);
            return;
        }

        if (ball.Y < Ground - Ball)
        {
            // Se ha ido muy lejos sin que nadie llegue.
            if (live && (ball.X < -40 || ball.X > W + 40))
                Score(!toMe);
            return;
        }

        ball.Y = Ground - Ball;
        speed = new Vector2(speed.X * 0.72f, -MathF.Abs(speed.Y) * 0.7f);
        Fx.Burst(BitShape.Smoke, ball + new Vector2(0, 4), 3, 26, Vg.Col(240, 214, 180), 3, -10, 0.4f);
        if (!live)
            return;
        bounces++;
        if (bounces >= 2)
            Score(!toMe);
        else if (ball.X < -4 || ball.X > W + 4)
            Score(toMe);
    }

    private void Score(bool mine)
    {
        var win = mine ? me : bot;
        if (mine && mineServe && rally <= 1 && phase == Phase.Play)
        {
            if (!Flags.Contains("tennis_ace"))
                Flags.Add("tennis_ace");
            Say(T("tennis2.ace"), Vg.Col(255, 226, 120));
        }
        else
        {
            Say(T(mine ? "tennis2.point_you" : "tennis2.point_rival", Rival.MogName), mine ? Vg.Col(196, 246, 170) : Vg.Col(255, 186, 170));
        }

        phase = Phase.Point;
        wait = 1.5f;
        if (mine)
            cheerMe = 1.5f;
        else
            cheerBot = 1.5f;
        win.Points++;
        H.Sound(mine ? SoundCue.Coin : SoundCue.Sad);
        if (win.Points < 4)
            return;
        win.Games++;
        me.Points = bot.Points = 0;
        mineServe = !mineServe;
        Say(T(mine ? "tennis2.game_you" : "tennis2.game_rival", Rival.MogName), mine ? Vg.Col(255, 226, 120) : Vg.Col(255, 186, 170));
        if (win.Games < 2)
            return;
        Outcome = new GameOutcome(mine ? 1 : 0, mine ? 48 : 18, mine ? 12 : 5, T(mine ? "versus.won" : "versus.lost", Rival.MogName), T("tennis2.score", me.Games, bot.Games)) { Won = mine };
        Outcome.Facts.Add(T("tennis2.facts", perfects, longest));
        if (mine)
            Fx.Party(W);
    }

    private void Say(string text, uint col) => (banner, bannerCol) = (text, col);

    private void NextPoint()
    {
        faults = 0;
        banner = string.Empty;
        Ready();
    }

    public override void After(float dt)
    {
        clock += dt;
        me.Swing += dt;
        bot.Swing += dt;
        me.Vel = bot.Vel = 0;
        Fly(dt, false);
    }

    private static string Call(int points) => points switch { 0 => "0", 1 => "15", 2 => "30", _ => "40" };

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => Head(v, H.Look), $"{me.Games}  ·  {Call(me.Points)}", mineServe ? Vg.Col(255, 232, 150) : 0, Wide: 2.1f));
        parts.Add(new HudPart(v => Head(v, Rival.Profile.Look), $"{bot.Games}  ·  {Call(bot.Points)}", !mineServe ? Vg.Col(255, 232, 150) : 0, Wide: 2.1f));
        var (c, on) = (charge, super);
        parts.Add(new HudPart(v =>
        {
            for (var i = 0; i < 3; i++)
                GardenPainter.FatStar(v, -9 + (i * 9), 0, on ? 5.6f + MathF.Sin((clock * 8) + i) : 4.6f, on || i < c ? Vg.Col(255, 216, 90) : Vg.Col(104, 90, 96));
        }, string.Empty));
    }

    internal static void Head(Vg v, MogLook look)
    {
        var p = MogPose.Neutral;
        MogPainter.Draw(v.At(new Vector2(0, 26), 0, 0.42f), look with { Hat = "hat_none", Busy = true }, p, 0);
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Court(v, t);
        Player(v, me, H.Look, false, t);
        Player(v, bot, Rival.Profile.Look, true, t);
        NetPost(v);

        // Estela y pelota.
        for (var i = 0; i < trail.Count; i++)
        {
            var a = (i + 1f) / trail.Count;
            v.Circle(trail[i].X, trail[i].Y, 4.4f * a, Vg.Col(255, 255, 220, (int)(70 * a)));
        }

        v.Ellipse(ball.X, Ground + 3, 6 * Math.Clamp(1 - ((Ground - ball.Y) / 260), 0.3f, 1), 1.8f, Vg.Col(60, 24, 14, 90));
        GameProps.TennisBall(v.At(ball), turn);

        // Donde va a botar, para saber a dónde correr.
        if (phase == Phase.Play && toMe && bounces == 0 && speed.X != 0)
        {
            var h = Ground - Ball - ball.Y;
            var at = ball.X + (speed.X * ((-speed.Y + MathF.Sqrt(Math.Max(0, (speed.Y * speed.Y) + (2 * Gravity * h)))) / Gravity));
            var k = 1 + (MathF.Sin(t * 10) * 0.12f);
            v.Arc(at, Ground + 3, 13 * k, 4 * k, 0, MathF.Tau, Vg.Col(255, 246, 170, 210), 2);
        }
    }

    public override void DrawFront(Vg v, float t)
    {
        if (banner.Length == 0 || Outcome != null)
            return;
        GameFx.DrawBanner(v, new Vector2(W / 2, 104), banner, bannerCol);
    }

    private void Player(Vg v, Side s, MogLook look, bool right, float t)
    {
        var dir = right ? -1 : 1;
        var over = Outcome != null;
        var won = over && Outcome!.Won != right;
        var glad = right ? cheerBot : cheerMe;
        MogPose p;
        if (over || glad > 0)
        {
            p = won || (!over && glad > 0) ? GameArt.Cheer(t, dir) : GameArt.Glum(t);
        }
        else
        {
            p = MogPose.Neutral;
            var run = Math.Clamp(MathF.Abs(s.Vel) / 90, 0, 1);
            var step = s.Step * 0.16f;
            p.LookX = Math.Clamp((ball.X - s.X) / 90, -1, 1);
            p.LookY = Math.Clamp((ball.Y - (Ground - 40)) / 90, -1, 0.6f);
            p.Tilt = Math.Clamp(s.Vel / 250, -1, 1) * 0.12f;
            p.Bob = run > 0.2f ? -MathF.Abs(MathF.Sin(step)) * 4 : MathF.Sin(t * 6) * 0.8f;
            p.FootL = new Vector2(MathF.Sin(step) * 6 * run, -Math.Max(0, MathF.Cos(step)) * 6 * run);
            p.FootR = new Vector2(-MathF.Sin(step) * 6 * run, -Math.Max(0, -MathF.Cos(step)) * 6 * run);
            p.Wing = MathF.Sin(t * 9) * 0.25f;
            p.Eyes = Eyes.Open;
            p.Mouth = s.Swing < 0.25f ? Mouth.Shout : Mouth.Smile;
        }

        // La raqueta va en la mano que da a la red.
        var hit = Math.Clamp(s.Swing / 0.24f, 0, 1);
        var active = s.Swing < 0.42f && !over;
        var tossing = phase == Phase.Toss && (mineServe != right);
        var hand = new Vector2(27, -36);
        var angle = 0.55f;
        if (active)
        {
            var e = 1 - ((1 - hit) * (1 - hit));
            angle = s.Overhead ? -1.3f + (e * 3.1f) : 2.5f - (e * 2.9f);
            hand = s.Overhead ? new Vector2(18 + (e * 15), -84 + (e * 40)) : new Vector2(20 + (MathF.Sin(e * MathF.PI) * 14), -26 - (e * 28));
        }
        else if (tossing)
        {
            (hand, angle) = (new Vector2(20, -78), -1.1f);
        }

        // Dibujado mirando a la derecha y, para el rival, como en un espejo.
        (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
        p.HandR = hand;
        p.HandL = tossing ? new Vector2(-6, -88) : new Vector2(-25, -34);
        if (right)
        {
            p.LookX = -p.LookX;
            p.Tilt = -p.Tilt;
        }

        var at = new Vector2(s.X, Ground + 5);
        var m = GameArt.Mog(v, at.X, at.Y, K, look with { Busy = true }, p, t, flip: right);
        var hands = MogPainter.HandsAt(look, p);
        var r = m.At(hands.Right, angle, 1.12f);
        var col = right ? Vg.Col(94, 150, 232) : Vg.Col(232, 88, 92);
        if (!right && super)
        {
            var glow = 0.5f + (0.5f * MathF.Sin(t * 9));
            r.Circle(0, -21, 17 + (glow * 4), Vg.Col(255, 220, 90, (int)(70 + (60 * glow))));
            col = Vg.Col(255, 200, 70);
        }

        if (active && hit < 0.9f)
        {
            var c = m.At(new Vector2(6, -46));
            c.Arc(0, 0, 40, 38, s.Overhead ? -1.5f : -0.6f, s.Overhead ? 0.4f : 1.1f, Vg.Col(255, 255, 255, (int)(150 * (1 - hit))), 5);
        }

        Racket(r, col);
        TacklePainter.Fist(m, look, hands.Right, hands.R, t);
    }

    /// <summary>Raqueta con el mango en la mano (origen) y las cuerdas hacia arriba.</summary>
    internal static void Racket(Vg v, uint col)
    {
        var line = MogPainter.Line;
        v.Line(0, 6, 0, -9, line, 5.4f);
        v.Line(0, 5.4f, 0, -9, Vg.Col(150, 98, 62), 3.2f);
        for (var y = 4.6f; y > -4; y -= 2.4f)
            v.Line(-1.6f, y, 1.6f, y - 1, Vg.Col(250, 240, 222), 1);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Line(0, -7, s * 5, -13, line, 3.8f);
            v.Line(0, -7, s * 5, -13, col, 2);
        }

        v.Ellipse(0, -22, 10, 12, Vg.Col(255, 255, 255, 110));
        for (var i = -3; i <= 3; i++)
        {
            var h = MathF.Sqrt(1 - (i * i / 12.6f));
            v.Line(i * 2.8f, -22 - (h * 11), i * 2.8f, -22 + (h * 11), Vg.Col(250, 250, 244, 235), 0.8f);
            v.Line(-h * 9, -22 + (i * 3.2f), h * 9, -22 + (i * 3.2f), Vg.Col(250, 250, 244, 235), 0.8f);
        }

        v.Arc(0, -22, 10, 12, 0, MathF.Tau, line, 4.6f);
        v.Arc(0, -22, 10, 12, 0, MathF.Tau, col, 2.7f);
        v.Arc(0, -22, 10.2f, 12.2f, 3.5f, 4.5f, Vg.Lighten(col, 0.6f), 1);
    }

    private void NetPost(Vg v)
    {
        var x = Net;
        v.Ellipse(x, Ground + 12, 9, 2.6f, Vg.Col(80, 30, 20, 80));
        Craft.Wood(v, x - 3.4f, Ground - NetTop - 5, x + 3.4f, Ground + 12, Vg.Col(240, 232, 220), 1.4f, true, 1.5f);
        v.Rect(x - 5, Ground - NetTop - 1, x + 5, Ground - NetTop + 5, Vg.Col(255, 255, 255), MogPainter.Line, 1.4f);
        v.Circle(x, Ground - NetTop - 7, 4, Vg.Col(232, 84, 96), MogPainter.Line, 1.4f);
        v.Circle(x - 1.2f, Ground - NetTop - 8.2f, 1.2f, Vg.Col(255, 220, 220));
        for (var y = Ground - NetTop + 10; y < Ground + 8; y += 6)
            v.Line(x - 3, y, x + 3, y, Vg.Col(170, 158, 150), 1);
    }

    /// <summary>Estadio al sol: gradas con moogles, marcador, árboles, vallas y pista de tierra batida.</summary>
    private void Court(Vg v, float t)
    {
        var w = W;
        var sp = GameArt.Spare;
        GameArt.Grad(v, -sp, -sp, w + sp, 130, Vg.Col(108, 186, 238), Vg.Col(206, 236, 248));
        v.Circle(w * 0.86f, 56, 34, Vg.Col(255, 250, 200, 70));
        v.Circle(w * 0.86f, 56, 20, Vg.Col(255, 246, 190));
        for (var i = 0; i < 4; i++)
            GameArt.Cloud(v, ((i * 190f) + (t * 4)) % (w + 140) - 70, 52 + (i % 2 * 20), 0.6f + (i % 3 * 0.12f), Vg.Col(255, 255, 255), Vg.Col(212, 230, 244), 0);
        v.Rect(-sp, 120, w + sp, 160, Vg.Col(76, 138, 88));
        for (var i = 0; i < (w / 40) + 2; i++)
        {
            var (x, r) = (i * 40f, 17 + (i * 13 % 9));
            v.Circle(x, 122, r + 1.6f, Vg.Col(54, 108, 74));
            v.Circle(x, 122, r, Vg.Col(92, 160, 98));
            v.Circle(x - 4, 117, r * 0.6f, Vg.Col(124, 186, 110));
        }

        // Gradas: dos filas de público que salta con los puntos.
        var party = cheerMe > 0 || cheerBot > 0 || Outcome != null;
        for (var row = 0; row < 2; row++)
        {
            var y = 158 + (row * 28);
            v.Rect(-sp, y - 2, w + sp, y + 28, row == 0 ? Vg.Col(196, 206, 226) : Vg.Col(222, 230, 242));
            v.Line(-sp, y - 2, w + sp, y - 2, Vg.Col(130, 140, 170), 1.6f);
            for (var i = 0; i < (w / 34) + 1; i++)
            {
                var x = (i * 34) + (row * 17) + 6;
                var seed = (i * 7) + (row * 3);
                var p = party ? GameArt.Cheer(t, seed * 1.3f) : GameArt.Idle(t, seed);
                p.LookX = Math.Clamp((ball.X - x) / 70, -1, 1);
                if (party)
                    p.Jump *= 0.7f;
                GameArt.Mog(v, x, y + 24, 0.33f, GameArt.Friend(200 + (seed % 23)), p, t, shadow: false);
            }
        }

        // Valla con anuncios.
        v.Rect(-sp, 210, w + sp, 240, Vg.Col(62, 122, 104), Vg.Col(34, 70, 66), 1.8f);
        v.Line(-sp, 213, w + sp, 213, Vg.Col(120, 184, 156), 1.4f);
        for (var i = 0; i < (w / 92) + 1; i++)
        {
            var x = (i * 92f) + 46;
            var col = Vg.Hsv((i * 0.21f) + 0.02f, 0.4f, 0.98f);
            Craft.Round(v, x - 32, 217, x + 32, 235, 4, col, Vg.Darken(col, 0.5f), 1.2f);
            if (i % 2 == 0)
                MogPainter.DrawPom(v, PomShape.Round, Vg.Col(232, 78, 92), new Vector2(x, 226), 6, MogPainter.Line, 0);
            else
                ItemPainter.Food(v.At(new Vector2(x, 227), 0, 0.42f), "kupo_nut", 0);
            foreach (var s in stackalloc[] { -1, 1 })
                v.Star(x + (s * 20), 226, 4, Vg.Col(255, 255, 255, 220));
        }

        // Tierra batida con sus líneas.
        GameArt.Grad(v, -sp, 240, w + sp, 342, Vg.Col(226, 138, 92), Vg.Col(192, 98, 66));
        v.Rect(-sp, 240, w + sp, 243, Vg.Col(150, 76, 58));
        for (var i = 0; i < 46; i++)
            v.Ellipse(ScenePainter.Rnd(i, 2) * w, 250 + (ScenePainter.Rnd(i, 5) * 80), 5 + (ScenePainter.Rnd(i) * 7), 1, Vg.Col(255, 206, 160, 60));
        var chalk = Vg.Col(255, 250, 240);
        v.Line(14, 254, w - 14, 254, chalk, 2.4f);
        v.Line(2, 300, w - 2, 300, chalk, 3);
        v.Line(14, 254, 2, 300, chalk, 2.6f);
        v.Line(w - 14, 254, w - 2, 300, chalk, 2.6f);
        foreach (var s in stackalloc[] { -1, 1 })
            v.Line(Net + (s * w * 0.24f), 254, Net + (s * w * 0.255f), 300, chalk, 2.2f);
        v.Line(Net, 254, Net, 300, Vg.Col(255, 250, 240, 120), 2);
    }
}
