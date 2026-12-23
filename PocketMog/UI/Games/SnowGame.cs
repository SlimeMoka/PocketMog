using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Batalla de nieve por turnos: se apunta con el ratón (cuanto más lejos, más fuerte), el viento empuja, los muros se rompen y la nieve se
/// hunde. Las reglas están en <see cref="SnowMatch"/>.
/// </summary>
internal sealed class SnowGame : VersusGame
{
    private const float K = 0.62f;

    private readonly SnowMatch match;
    private readonly List<Snowball> balls = new();
    private readonly List<Vector2>[] trails = { new(), new(), new() };
    private readonly List<Vector2> last = new();
    private readonly List<SnowEvent> news = new();
    private readonly float[] swing = { 9, 9 };
    private readonly float[] splat = new float[2];
    private readonly float[] sip = new float[2];
    private readonly float[] step = new float[2];
    private readonly float[] walking = new float[2];
    private readonly float[] shown = { 100, 100 };
    private SnowAmmo ammo = SnowAmmo.Ball;
    private SnowMove plan;
    private Phase phase = Phase.Aim;
    private float wait = 1.4f;
    private float think = 1.6f;
    private bool planned;
    private float left;
    private float botAngle = 45;
    private int hits;
    private int throws;

    public SnowGame(GameHost host)
        : base(host)
    {
        match = new SnowMatch(host.Rng.Next(), host.By(0.4f, 0.8f, 1f));
        Banner(match.Turn == Me ? T("cards.you_start") : T("cards.rival_starts", Rival.MogName), Vg.Col(255, 226, 130), 1.4f, 120);
    }

    private enum Phase
    {
        Aim,
        Fly,

        /// <summary>Se ve lo que ha pasado antes de cambiar de turno.</summary>
        Rest,
    }

    /// <summary>Lo que hay en juego, para las pruebas.</summary>
    public (bool MyTurn, SnowMatch Match) Look => (phase == Phase.Aim && match.Turn == Me && wait <= 0, match);

    public override string Hint => phase != Phase.Aim || wait > 0 ? string.Empty
        : match.Turn == Foe ? T("hang2.rival_turn", Rival.MogName)
        : ammo is SnowAmmo.Cocoa or SnowAmmo.Wall ? T("snow.hint_use")
        : T("snow.hint");

    /// <summary>El campo mide siempre 480; en escenas más anchas queda centrado.</summary>
    private float Left0 => (W - SnowMatch.Wide) / 2;

    // ---------------- Partida ----------------

    public override void Update(float dt, in GameInput input)
    {
        Common(dt);
        Mouse = input.Mouse;
        if (wait > 0)
        {
            wait -= dt;
            if (wait <= 0 && phase == Phase.Rest)
                Next();
            return;
        }

        if (phase == Phase.Fly)
        {
            Flying(dt);
            return;
        }

        if (match.Turn == Foe)
        {
            BotTurn(dt);
            return;
        }

        MyTurn(dt, input);
    }

    private void Common(float dt)
    {
        Tick(dt);
        for (var i = 0; i < 2; i++)
        {
            swing[i] += dt;
            splat[i] = Math.Max(0, splat[i] - dt);
            sip[i] = Math.Max(0, sip[i] - dt);
            walking[i] = Math.Max(0, walking[i] - (dt * 5));
            shown[i] += Math.Clamp(match.Sides[i].Hp - shown[i], -60 * dt, 60 * dt);
        }
    }

    private void MyTurn(float dt, in GameInput input)
    {
        // Andar: mientras se mantenga pulsado.
        for (var d = -1; d <= 1; d += 2)
        {
            if (!input.Held || !In(Mouse, WalkAt(d), new Vector2(13, 13)))
                continue;
            Stroll(Me, d * 46 * dt);
            return;
        }

        if (input.RightClick)
            ammo = SnowAmmo.Ball;
        if (!input.Click)
            return;
        for (var i = 0; i < 6; i++)
        {
            if (!In(Mouse, AmmoAt(i), new Vector2(15, 14)))
                continue;
            var a = (SnowAmmo)i;
            if (match.Can(a))
            {
                ammo = a;
                H.Sound(SoundCue.Click);
            }

            return;
        }

        if (Mouse.Y < AmmoAt(0).Y + 15 || In(Mouse, (WalkAt(-1) + WalkAt(1)) / 2, new Vector2(32, 15)))
            return;
        var (angle, power) = Aim();
        Fire(new SnowMove(ammo, match.Sides[Me].X, angle, power));
    }

    /// <summary>Ángulo y fuerza según dónde esté el ratón respecto a la mano.</summary>
    private (float Angle, float Power) Aim()
    {
        var d = Mouse - new Vector2(Left0, 0) - match.HandOf(Me);
        var angle = Math.Clamp(MathF.Atan2(-d.Y, Math.Max(0.01f, d.X)) * 180 / MathF.PI, -20, 88);
        return (angle, Math.Clamp((d.Length() - 20) / 170, 0.02f, 1));
    }

    private void Stroll(int side, float dx)
    {
        var went = match.Move(dx);
        if (MathF.Abs(went) < 0.01f)
            return;
        step[side] += went;
        walking[side] = 1;
    }

    private void BotTurn(float dt)
    {
        if (!planned)
        {
            planned = true;
            var from = match.Sides[Foe].X;
            plan = SnowBrain.Think(match, H.Level, H.Rng);
            step[Foe] += match.Sides[Foe].X - from;
            if (MathF.Abs(match.Sides[Foe].X - from) > 2)
                walking[Foe] = 1.6f;
        }

        think -= dt;
        botAngle += (plan.Angle - botAngle) * Math.Min(1, dt * 3);
        if (think <= 0)
            Fire(plan);
    }

    private void Fire(SnowMove m)
    {
        if (!match.Can(m.Ammo))
            return;
        var side = match.Turn;
        news.Clear();
        match.Spend(m.Ammo, news);
        ammo = SnowAmmo.Ball;
        if (m.Ammo is SnowAmmo.Cocoa or SnowAmmo.Wall)
        {
            Tell(news);
            if (m.Ammo == SnowAmmo.Cocoa)
                sip[side] = 1.6f;
            (phase, wait) = (Phase.Rest, 1.5f);
            return;
        }

        swing[side] = 0;
        balls.Clear();
        balls.AddRange(match.Throw(m));
        foreach (var t in trails)
            t.Clear();
        phase = Phase.Fly;
        left = 0;
        if (side == Me)
            throws++;
        H.Sound(SoundCue.Play);
    }

    private void Flying(float dt)
    {
        left += dt;
        while (left > 0 && balls.Count > 0)
        {
            left -= SnowMatch.Tick;
            for (var i = balls.Count - 1; i >= 0; i--)
            {
                var b = balls[i];
                var hit = match.Fly(ref b);
                balls[i] = b;
                if (hit == SnowHit.None)
                    continue;
                news.Clear();
                var at = b.Pos;
                var stays = match.Strike(ref b, hit, news);
                balls[i] = b;
                Tell(news);
                if (stays)
                    continue;
                if (hit != SnowHit.Gone)
                    Splash(at, b.Kind);
                balls.RemoveAt(i);
            }
        }

        for (var i = 0; i < balls.Count; i++)
        {
            var t = trails[Math.Min(i, 2)];
            t.Add(balls[i].Pos);
            if (balls[i].Kind == SnowAmmo.Big && t.Count % 3 == 0)
                Fx.Add(BitShape.Smoke, Screen(balls[i].Pos), new Vector2(0, 8), 0.5f, Vg.Col(236, 244, 255), 4, 0);
        }

        if (balls.Count > 0)
            return;
        if (match.Turn == Me)
        {
            last.Clear();
            last.AddRange(trails[0]);
        }

        phase = Phase.Rest;
        wait = 1.1f;
    }

    private Vector2 Screen(Vector2 p) => p + new Vector2(Left0, 0);

    private void Splash(Vector2 at, SnowAmmo kind)
    {
        var big = kind == SnowAmmo.Big;
        at = Screen(at);
        Fx.Burst(BitShape.Drop, at, big ? 26 : 13, big ? 190 : 130, kind == SnowAmmo.Icicle ? Vg.Col(170, 220, 255) : Vg.Col(244, 250, 255), big ? 5 : 3.6f, 260, 0.8f);
        Fx.Burst(BitShape.Smoke, at, big ? 9 : 5, 44, Vg.Col(230, 240, 255), big ? 9 : 6, -8, 0.6f);
        Fx.Ring(at, big ? 44 : 24, Vg.Col(255, 255, 255), 0.35f);
        if (big)
            Fx.Shake(0.25f, 5);
        H.Sound(big ? SoundCue.Coin : SoundCue.Click);
    }

    /// <summary>Cuenta en la escena lo que ha pasado.</summary>
    private void Tell(List<SnowEvent> list)
    {
        foreach (var e in list)
        {
            var at = Screen(e.At);
            switch (e.Kind)
            {
                case SnowNews.Hurt or SnowNews.Face:
                    var by = 1 - e.Side;
                    if (e.Kind == SnowNews.Face)
                    {
                        splat[e.Side] = 1.9f;
                        Fx.Say(at - new Vector2(0, 34), T("snow.face"), Vg.Col(255, 226, 120), 1.3f, 1.3f);
                        if (by == Me && match.Sides[Me].Faces >= 3)
                            Flag("snow_face");
                    }

                    Fx.Say(at - new Vector2(0, 14), "-" + e.Amount, Vg.Col(255, 168, 150), 1.35f, 1.2f);
                    if (e.Amount < 10)
                        break;
                    Mood(e.Side, false, 1.3f);
                    Mood(by, true, 1.3f);
                    Fx.Shake(0.18f, 4);
                    if (by == Me)
                        hits++;
                    H.Sound(by == Me ? SoundCue.Celebrate : SoundCue.Sad);
                    break;
                case SnowNews.Break:
                    Fx.Burst(BitShape.Drop, at, 10 + (e.Amount * 4), 120, Vg.Col(214, 232, 250), 5, 280, 0.8f);
                    break;
                case SnowNews.Gift:
                    Fx.Burst(BitShape.Confetti, at, 18, 150, Vg.Col(255, 220, 110), 3.4f, 120, 1);
                    Fx.Say(at, T("snow.gift", T("snow.ammo" + e.Amount)), e.Side == Me ? Vg.Col(196, 246, 170) : Vg.Col(255, 206, 170), 1.1f, 1.7f);
                    H.Sound(SoundCue.Buy);
                    break;
                case SnowNews.Heal:
                    Fx.Say(at - new Vector2(0, 16), "+" + e.Amount, Vg.Col(180, 246, 160), 1.35f, 1.3f);
                    Fx.Burst(BitShape.Heart, at, 7, 60, Vg.Col(250, 120, 140), 5, -30, 1);
                    H.Sound(SoundCue.Eat);
                    break;
                case SnowNews.Build:
                    Fx.Burst(BitShape.Smoke, at, 12, 60, Vg.Col(240, 246, 255), 8, -8, 0.7f);
                    H.Sound(SoundCue.Clean);
                    break;
            }
        }
    }

    private void Next()
    {
        if (!match.Over)
        {
            var storm = match.Blizzard;
            var cold = match.EndTurn();
            if (!storm && match.Blizzard)
                Banner(T("snow.storm"), Vg.Col(190, 224, 255), 1.8f, 120);
            if (cold > 0)
            {
                foreach (var s in match.Sides)
                    Fx.Say(Screen(new Vector2(s.X, match.Ground(s.X) - 74)), "-" + cold, Vg.Col(170, 214, 255), 1.1f);
            }
        }

        if (match.Over)
        {
            var (mine, his) = (match.Sides[Me].Hp, match.Sides[Foe].Hp);
            Finish(mine, his, 36, T("snow.score", mine, his));
            Outcome!.Facts.Add(T("snow.facts", hits, throws, match.Sides[Me].Faces));
            if (mine >= 75)
                Flag("snow_clean");
            return;
        }

        phase = Phase.Aim;
        wait = 0.25f;
        planned = false;
        botAngle = 45;
        think = H.Dice(1.3f, 2.1f);
    }

    public override void After(float dt) => Common(dt);

    public override void Hud(List<HudPart> parts)
    {
        foreach (var side in new[] { Me, Foe })
        {
            var look = Looks(side);
            parts.Add(new HudPart(v => TennisGame.Head(v, look), match.Sides[side].Hp.ToString(), match.Turn == side ? Vg.Col(255, 232, 150) : 0, Wide: 2.1f));
        }

        var wind = match.Wind;
        parts.Add(new HudPart(v => Breeze(v, wind), T("snow.wind", (int)MathF.Round(MathF.Abs(wind) * 10)), Wide: 2));
    }

    /// <summary>Manga de viento: más estirada cuanto más sopla, hacia donde sopla.</summary>
    private static void Breeze(Vg v, float wind)
    {
        var d = wind < 0 ? -1 : 1;
        var k = 0.35f + (MathF.Abs(wind) * 0.65f);
        var x = -d * 12f;
        v.Line(x, -11, x, 12, Vg.Col(240, 226, 206), 2.4f);
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (x + (d * i * 6.4f * k), x + (d * (i + 1) * 6.4f * k));
            var (ha, hb) = (6 - i, 5f - i);
            var fall = (1 - MathF.Abs(wind)) * 3.4f;
            v.Poly(new Vector2[] { new(a, -5 - ha + 5 + (i * fall)), new(b, -5 - hb + 5 + ((i + 1) * fall)), new(b, -5 + hb + 5 + ((i + 1) * fall) - 3), new(a, -5 + ha + 5 + (i * fall) - 3) }, i % 2 == 0 ? Vg.Col(236, 92, 88) : Vg.Col(255, 246, 236), MogPainter.Line, 1);
        }
    }

    // ---------------- Medidas ----------------

    private Vector2 AmmoAt(int i) => new((W / 2) + ((i - 2.5f) * 33), H.Top + 18);

    private Vector2 WalkAt(int dir) => new(Left0 + match.Sides[Me].X + (dir * 17), Math.Min(H.Low - 13, match.Ground(match.Sides[Me].X) + 22));

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Valley(v, t);
        var f = v.At(new Vector2(Left0, 0));
        Gift(f, t);
        Snow(f, t);
        for (var s = 0; s < 2; s++)
        {
            Wall(f, s);
            Fighter(f, s, t);
        }

        for (var i = 0; i < balls.Count; i++)
        {
            var trail = trails[Math.Min(i, 2)];
            for (var k = Math.Max(0, trail.Count - 12); k < trail.Count; k++)
                f.Circle(trail[k].X, trail[k].Y, 4 * (1 - ((trail.Count - k) / 13f)), Vg.Col(255, 255, 255, 90));
            Missile(f.At(balls[i].Pos), balls[i].Kind, MathF.Atan2(balls[i].Vel.Y, balls[i].Vel.X), t);
        }

        if (phase == Phase.Aim && match.Turn == Me && wait <= 0 && Outcome == null)
            Aiming(v, f, t);
        Flakes(v, t);
    }

    public override void DrawFront(Vg v, float t)
    {
        if (Outcome == null)
            AmmoBar(v, t);
        DrawBanner(v);
        Rules(v, "duo.Snow.desc");
    }

    private void Aiming(Vg v, Vg f, float t)
    {
        // El tiro anterior, muy tenue, para corregir.
        for (var i = 0; i < last.Count; i += 5)
            f.Circle(last[i].X, last[i].Y, 1.3f, Vg.Col(255, 255, 255, 70));
        foreach (var d in stackalloc[] { -1, 1 })
        {
            var at = WalkAt(d);
            var tired = match.Sides[Me].Walked >= SnowMatch.Walk - 0.1f;
            var hot = !tired && In(Mouse, at, new Vector2(13, 13));
            v.Circle(at.X, at.Y + 1, 11, Vg.Col(60, 70, 110), MogPainter.Line, 1.5f);
            v.Circle(at.X, at.Y, 10, tired ? Vg.Col(130, 138, 160) : hot ? Vg.Col(255, 236, 160) : Vg.Col(236, 214, 150));
            v.Tri(at.X + (d * 5), at.Y, at.X - (d * 3), at.Y - 5, at.X - (d * 3), at.Y + 5, tired ? Vg.Col(96, 102, 122) : Vg.Col(94, 56, 60));
            if (!hot)
                continue;
            ImGui.SetTooltip(T("snow.walk_tip"));
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        if (ammo is SnowAmmo.Cocoa or SnowAmmo.Wall || Mouse.Y < AmmoAt(0).Y + 15)
            return;
        var (angle, power) = Aim();
        var ball = match.Throw(new SnowMove(ammo, 0, angle, power))[ammo == SnowAmmo.Triple ? 1 : 0];
        var seen = H.By(1.3f, 0.75f, 0.42f);
        var hue = Vg.Mix(Vg.Col(170, 240, 150), Vg.Col(255, 120, 90), power);
        var n = 0;
        for (var time = 0f; time < seen; time += SnowMatch.Tick)
        {
            var hit = match.Fly(ref ball);
            if (hit is not (SnowHit.None or SnowHit.Gift))
                break;
            if (++n % 8 != 0)
                continue;
            var k = 1 - (time / seen);
            f.Circle(ball.Pos.X, ball.Pos.Y, 1.6f + (1.8f * k), Vg.WithAlpha(hue, 0.35f + (0.65f * k)), Vg.Col(40, 40, 80, (int)(170 * k)), 1);
        }

        // Fuerza, al lado del moogle.
        var x = match.Sides[Me].X - 31;
        var y = match.Ground(match.Sides[Me].X);
        Craft.Round(f, x - 4, y - 58, x + 4, y - 6, 3, Vg.Col(34, 32, 60, 220), MogPainter.Line, 1.4f);
        f.Rect(x - 2.4f, y - 8 - (48 * power), x + 2.4f, y - 8, hue);
    }

    private void AmmoBar(Vg v, float t)
    {
        var mine = phase == Phase.Aim && match.Turn == Me && wait <= 0;
        var (a, b) = (AmmoAt(0), AmmoAt(5));
        Craft.Round(v, a.X - 20, a.Y - 16, b.X + 20, b.Y + 17, 9, Vg.Col(40, 44, 84, 205), Vg.Col(196, 220, 246, 190), 1.4f);
        for (var i = 0; i < 6; i++)
        {
            var at = AmmoAt(i);
            var kind = (SnowAmmo)i;
            var n = match.Sides[Me].Ammo[i];
            var on = mine && ammo == kind;
            var hot = In(Mouse, at, new Vector2(15, 14));
            Craft.Round(v, at.X - 14, at.Y - 13, at.X + 14, at.Y + 14, 6, on ? Vg.Col(255, 216, 110) : n > 0 ? Vg.Col(150, 178, 222) : Vg.Col(92, 100, 128), MogPainter.Line, 1.5f);
            Craft.Round(v, at.X - 12.4f, at.Y - 11.6f, at.X + 12.4f, at.Y + 11.6f, 5, n > 0 ? hot && mine ? Vg.Col(255, 255, 255) : Vg.Col(226, 238, 252) : Vg.Col(120, 128, 154));
            var m = v.At(at + new Vector2(-1, -1), 0, n > 0 ? 1 : 0.86f);
            if (n > 0 || kind != SnowAmmo.Ball)
                Missile(m, kind, kind == SnowAmmo.Icicle ? -0.6f : 0, t, true);
            if (kind != SnowAmmo.Ball)
                Digit(v, n.ToString(), at.X + 9, at.Y + 8.4f, 11.5f, n > 0 ? Vg.Col(255, 250, 230) : Vg.Col(190, 190, 204), Vg.Col(44, 40, 76));
            if (!hot)
                continue;
            ImGui.SetTooltip(T("snow.ammo" + i) + "\n" + T("snow.tip" + i));
            if (mine && n > 0)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
    }

    /// <summary>Lo que se tira (o se usa), con el centro en el origen. <paramref name="icon"/>: en el cuadradito de elegir.</summary>
    internal static void Missile(Vg v, SnowAmmo kind, float turn, float t, bool icon = false)
    {
        var (white, shade, ink) = (Vg.Col(252, 254, 255), Vg.Col(186, 210, 240), Vg.Col(84, 104, 156));
        void Ball(float x, float y, float r)
        {
            v.Circle(x, y, r, shade, ink, 1.3f);
            v.Circle(x - (r * 0.14f), y - (r * 0.18f), r * 0.78f, white);
            v.Curve(x - (r * 0.3f), y + (r * 0.5f), x + (r * 0.2f), y + (r * 0.66f), x + (r * 0.6f), y + (r * 0.2f), Vg.Col(150, 184, 226), 1);
        }

        switch (kind)
        {
            case SnowAmmo.Big:
                Ball(0, 0, 9);
                break;
            case SnowAmmo.Triple when icon:
                Ball(-4.4f, 3, 4.4f);
                Ball(4.6f, 3, 4.4f);
                Ball(0, -4.2f, 4.4f);
                break;
            case SnowAmmo.Triple:
                Ball(0, 0, 4.2f);
                break;
            case SnowAmmo.Icicle:
                var m = v.At(Vector2.Zero, turn);
                m.Fan(new Vector2(-2, 0), new Vector2[] { new(11, 0), new(-3, -4.6f), new(-10, -3), new(-8, 0), new(-10, 3), new(-3, 4.6f) }, Vg.Col(150, 210, 250), Vg.Col(60, 100, 164), 1.4f);
                m.Line(-6, -1.4f, 6, -0.6f, Vg.Col(240, 252, 255), 1.6f);
                break;
            case SnowAmmo.Cocoa:
                Mug(v);
                for (var i = -1; i <= 1; i += 2)
                    v.Curve(i * 2.6f, -6, (i * 2.6f) + (MathF.Sin((t * 3) + i) * 3), -9, i * 2.6f, -12, Vg.Col(255, 255, 255, 190), 1.4f);
                break;
            case SnowAmmo.Wall:
                for (var i = 0; i < 5; i++)
                    Brick(v, i < 3 ? (i - 1) * 7 : (i - 3.5f) * 7, i < 3 ? 6 : 0, 7, 6);
                Brick(v, 0, -6, 7, 6);
                break;
            default:
                Ball(0, 0, icon ? 6.4f : 5);
                break;
        }
    }

    /// <summary>Montoncito de bolas; con <paramref name="crown"/>, con un copo encima.</summary>
    internal static void Pile(Vg v, bool crown)
    {
        foreach (var (x, y) in stackalloc[] { (-7f, 7f), (7f, 7f), (0f, -4f) })
            Missile(v.At(new Vector2(x, y), 0, crown ? 1.05f : 1.3f), SnowAmmo.Ball, 0, 0, true);
        if (!crown)
            return;
        for (var i = 0; i < 3; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.PI / 3);
            v.Line(-c * 7, -11 - (s * 7), c * 7, -11 + (s * 7), Vg.Col(70, 120, 190), 3.4f);
            v.Line(-c * 6, -11 - (s * 6), c * 6, -11 + (s * 6), Vg.Col(200, 236, 255), 1.7f);
        }
    }

    /// <summary>Cara de muñeco de nieve.</summary>
    internal static void Face(Vg v)
    {
        v.Circle(0, 1, 13, Vg.Col(196, 214, 240), MogPainter.Line, 1.6f);
        v.Circle(-0.8f, 0, 11, Vg.Col(252, 254, 255));
        v.Circle(-4.6f, -3, 1.7f, MogPainter.Line);
        v.Circle(4.6f, -3, 1.7f, MogPainter.Line);
        v.Tri(-1, -1, -1, 3, 9, 2, Vg.Col(246, 146, 70), Vg.Col(150, 76, 40), 1.1f);
        v.Curve(-5, 5.4f, 0, 9, 5, 5.8f, MogPainter.Line, 1.6f);
    }

    /// <summary>Taza de chocolate con nubes de azúcar.</summary>
    private static void Mug(Vg v)
    {
        var red = Vg.Col(226, 92, 88);
        v.Arc(7.4f, 1.6f, 4, 4.2f, -1.7f, 1.7f, MogPainter.Line, 4);
        v.Arc(7.4f, 1.6f, 4, 4.2f, -1.7f, 1.7f, red, 1.9f);
        v.Fan(new Vector2(0, 2), Craft.Soft(new(-8, -4.6f), new(8, -4.6f), new(7.6f, 4), new(5, 8.6f), new(-5, 8.6f), new(-7.6f, 4)), Vg.Darken(red, 0.16f), MogPainter.Line, 1.5f);
        v.Fan(new Vector2(-1, 2), Craft.Soft(new(-7, -3), new(5, -3), new(4.6f, 4), new(2.6f, 7), new(-4.6f, 7), new(-6.4f, 4)), red);
        v.Heart(-0.6f, 2.4f, 3.2f, Vg.Col(255, 240, 228));
        v.Ellipse(0, -4.6f, 8, 2.8f, Vg.Col(255, 246, 236), MogPainter.Line, 1.4f);
        v.Ellipse(0, -4.4f, 6.4f, 1.9f, Vg.Col(122, 74, 54));
        Craft.Round(v, -4, -7, -0.6f, -3.8f, 1, Vg.Col(255, 252, 250), Vg.Col(190, 150, 150), 0.8f);
        Craft.Round(v, 0.8f, -6.4f, 4, -3.4f, 1, Vg.Col(255, 226, 232), Vg.Col(190, 150, 150), 0.8f);
    }

    internal static void Brick(Vg v, float x, float y, float w, float h)
    {
        Craft.Round(v, x - (w / 2), y - (h / 2), x + (w / 2), y + (h / 2), 1.8f, Vg.Col(176, 204, 238), Vg.Col(94, 118, 172), 1.2f);
        Craft.Round(v, x - (w / 2) + 0.7f, y - (h / 2) + 0.7f, x + (w / 2) - 1.4f, y + (h / 2) - 1.6f, 1.4f, Vg.Col(238, 246, 255));
    }

    private void Wall(Vg v, int side)
    {
        for (var i = 1; i >= 0; i--)
        {
            var c = match.Column(side, i);
            var n = match.Sides[side].Wall[i];
            if (n > 0)
                v.Ellipse(c.X, c.Y, 10, 2.6f, Vg.Col(70, 90, 150, 70));
            for (var k = 0; k < n; k++)
                Brick(v, c.X, c.Y - ((k + 0.5f) * SnowMatch.BlockH), SnowMatch.BlockW, SnowMatch.BlockH);
            if (n == 0 || i != 0)
                continue;

            // Banderín del color de cada bando.
            var y = c.Y - (n * SnowMatch.BlockH);
            var wave = MathF.Sin(Clock * 5) * 1.6f;
            var d = match.Wind < 0 ? -1 : 1;
            v.Line(c.X, y, c.X, y - 19, Vg.Col(120, 80, 64), 2);
            v.Tri(c.X, y - 19, c.X, y - 10, c.X + (d * 12), y - 14.5f + wave, SideColor(side), MogPainter.Line, 1.2f);
        }
    }

    private void Fighter(Vg v, int side, float t)
    {
        var s = match.Sides[side];
        var y = match.Ground(s.X) + 1;
        var turn = match.Turn == side && phase == Phase.Aim && Outcome == null;
        var p = Pose(side, false, t);
        var busy = p.ReachR > 0;
        var hit = Math.Clamp(swing[side] / 0.28f, 0, 1);
        var throwing = swing[side] < 0.45f;
        var walk = Math.Min(1, walking[side]);
        if (walk > 0)
        {
            var a = step[side] * 0.24f;
            p.Bob = -MathF.Abs(MathF.Sin(a)) * 3 * walk;
            p.FootL = new Vector2(MathF.Sin(a) * 6 * walk, -Math.Max(0, MathF.Cos(a)) * 5 * walk);
            p.FootR = new Vector2(-MathF.Sin(a) * 6 * walk, -Math.Max(0, -MathF.Cos(a)) * 5 * walk);
        }

        // La bola va en la mano de delante; al tirar, el brazo da la vuelta por arriba.
        var held = turn && !throwing;
        if (throwing)
        {
            var e = 1 - ((1 - hit) * (1 - hit));
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-24, -30);
            p.HandR = new Vector2(-6 + (e * 38), -82 + (e * 38));
            p.Tilt = (side == Me ? 1 : -1) * 0.13f * MathF.Sin(hit * MathF.PI);
            p.Mouth = Mouth.Shout;
        }
        else if (held)
        {
            var angle = side == Me ? Aim().Angle : botAngle;
            var (sin, cos) = MathF.SinCos(angle * MathF.PI / 180);
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-25, -34);
            p.HandR = new Vector2(8 + (cos * 23), -46 - (sin * 32));
            p.LookY = -sin * 0.7f;
        }
        else if (sip[side] > 0 && !busy)
        {
            (p.ReachL, p.ReachR, p.Free) = (1, 1, true);
            p.HandL = new Vector2(-9, -44);
            p.HandR = new Vector2(10, -44);
            p.Eyes = Eyes.Happy;
        }

        if (splat[side] > 0 && Outcome == null)
            p = GameArt.Dizzy(t);
        p.LookX = 0.7f;
        v.Ellipse(s.X, y, 17, 3.4f, Vg.Col(70, 90, 150, 90));
        var look = Looks(side);
        var m = GameArt.Mog(v, s.X, y, K, look with { Busy = true }, p, t, flip: side == Foe, shadow: false);
        if (held || (sip[side] > 0 && splat[side] <= 0 && !busy && !throwing))
        {
            var hands = MogPainter.HandsAt(look, p);
            var show = sip[side] > 0 ? SnowAmmo.Cocoa : side == Me ? ammo : plan.Ammo;
            Missile(m.At(sip[side] > 0 ? (hands.Left + hands.Right) / 2 : hands.Right + new Vector2(2, -6), 0, 1.4f), show, -0.6f, t);
            TacklePainter.Fist(m, look, hands.Right, hands.R, t);
        }

        if (splat[side] > 0)
        {
            // Nieve por toda la cara.
            var a = Math.Min(1, splat[side] * 2);
            foreach (var (x, yy, r) in stackalloc[] { (0f, -72f, 15f), (-12f, -66f, 9f), (12f, -64f, 10f), (4f, -82f, 9f), (-6f, -58f, 7f) })
                m.Circle(x, yy, r, Vg.Col(244, 250, 255, (int)(245 * a)), Vg.Col(170, 196, 232, (int)(200 * a)), 1.4f);
        }

        // Vida encima de la cabeza.
        var top = Math.Max(H.Top + 42, y - 88);
        var hp = shown[side] / 100;
        Craft.Round(v, s.X - 25, top, s.X + 25, top + 8, 3.4f, Vg.Col(36, 28, 52, 225), MogPainter.Line, 1.4f);
        if (hp > 0.02f)
            Craft.Round(v, s.X - 23.4f, top + 1.6f, s.X - 23.4f + (46.8f * hp), top + 6.4f, 2.4f, hp > 0.5f ? Vg.Col(126, 206, 110) : hp > 0.25f ? Vg.Col(244, 196, 84) : Vg.Col(236, 92, 84));
        if (turn && wait <= 0)
            TurnArrow(v, s.X, top - 14, t);
    }

    private void Gift(Vg v, float t)
    {
        if (match.Gift is not { } g)
            return;
        var at = g + new Vector2(0, MathF.Sin(t * 1.6f) * 2);
        GameArt.Balloon(v.At(at + new Vector2(0, -25), 0, 0.9f), Vg.Col(250, 150, 170), t, 10);
        ItemPainter.GiftBox(v.At(at + new Vector2(0, 2), MathF.Sin(t * 1.6f) * 0.06f, 0.78f), Vg.Col(108, 164, 232), Vg.Col(255, 220, 110));
    }

    /// <summary>La nieve del campo, que se hunde donde caen las bolas, con sus capas de hielo y de tierra.</summary>
    private void Snow(Vg v, float t)
    {
        var n = (int)((W + (GameArt.Spare * 2)) / SnowMatch.Step) + 2;
        var x0 = -Left0 - GameArt.Spare;
        var flags = v.Dl.Flags;
        v.Dl.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
        for (var i = 0; i < n; i++)
        {
            var (xa, xb) = (x0 + (i * SnowMatch.Step), x0 + ((i + 1) * SnowMatch.Step));
            var (ya, yb) = (match.Ground(xa), match.Ground(xb));
            v.Dl.AddQuadFilled(v.P(xa, ya), v.P(xb, yb), v.P(xb, 344), v.P(xa, 344), Vg.Col(172, 200, 236));
            v.Dl.AddQuadFilled(v.P(xa, ya), v.P(xb, yb), v.P(xb, yb + 9), v.P(xa, ya + 9), Vg.Col(248, 252, 255));
            v.Dl.AddQuadFilled(v.P(xa, ya + 9), v.P(xb, yb + 9), v.P(xb, yb + 17), v.P(xa, ya + 17), Vg.Col(214, 230, 250));
            var (da, db) = (284 + (MathF.Sin(xa * 0.05f) * 4), 284 + (MathF.Sin(xb * 0.05f) * 4));
            v.Dl.AddQuadFilled(v.P(xa, Math.Max(da, ya + 6)), v.P(xb, Math.Max(db, yb + 6)), v.P(xb, 344), v.P(xa, 344), Vg.Col(140, 170, 218));
            v.Dl.AddQuadFilled(v.P(xa, Math.Max(da + 22, ya + 8)), v.P(xb, Math.Max(db + 22, yb + 8)), v.P(xb, 344), v.P(xa, 344), Vg.Col(112, 110, 146));
        }

        v.Dl.Flags = flags;
        for (var i = 0; i < n; i++)
        {
            var (xa, xb) = (x0 + (i * SnowMatch.Step), x0 + ((i + 1) * SnowMatch.Step));
            if (285 > match.Ground(xa) + 8)
                v.Line(xa, 284 + (MathF.Sin(xa * 0.05f) * 4), xb, 284 + (MathF.Sin(xb * 0.05f) * 4), Vg.Col(140, 170, 218), 1.6f);
            v.Line(xa, 306 + (MathF.Sin(xa * 0.05f) * 4), xb, 306 + (MathF.Sin(xb * 0.05f) * 4), Vg.Col(112, 110, 146), 1.6f);
            v.Line(xa, match.Ground(xa), xb + 0.3f, match.Ground(xb), Vg.Col(104, 130, 186), 1.8f);
        }

        // Destellos y grietas de hielo.
        for (var i = 0; i < 26; i++)
        {
            var x = x0 + ((i * 73.7f) % (W + 24));
            var y = match.Ground(x) + 6 + (i * 17 % 42);
            var k = MathF.Sin((t * 2.4f) + (i * 1.7f));
            if (k > 0.2f && y < 330)
                v.Star(x, y, 2.2f * k, Vg.Col(255, 255, 255, 220));
        }
    }

    private void Flakes(Vg v, float t)
    {
        var n = match.Blizzard ? 90 : 34;
        var fast = match.Blizzard ? 2.2f : 1;
        for (var i = 0; i < n; i++)
        {
            var far = 0.5f + (i * 37 % 50 / 100f);
            var y = ((t * 34 * far * fast) + (i * 61.3f)) % 350 - 10;
            var x = ((i * 97.1f) + (t * match.Wind * 60 * far * fast) + (MathF.Sin((t * 1.3f) + i) * 8)) % (W + 30);
            v.Circle((x < 0 ? x + W + 30 : x) - 15, y, 1.9f * far, Vg.Col(255, 255, 255, (int)(210 * far)));
        }

        if (match.Blizzard)
            v.Rect(-GameArt.Spare, -GameArt.Spare, W + GameArt.Spare, 344, Vg.Col(190, 214, 246, 34));
    }

    /// <summary>Valle nevado al atardecer: aurora, luna, montañas, el pueblo con las luces encendidas, guirnaldas y abetos.</summary>
    private void Valley(Vg v, float t)
    {
        var w = W;
        var sp = GameArt.Spare;
        GameArt.Grad(v, -sp, -sp, w + sp, 130, Vg.Col(64, 66, 134), Vg.Col(142, 118, 186));
        GameArt.Grad(v, -sp, 130, w + sp, 262, Vg.Col(142, 118, 186), Vg.Col(255, 196, 176));
        for (var i = 0; i < 30; i++)
            v.Star((i * 83.3f) % w, 8 + (i * 47 % 110), 1 + (0.8f * MathF.Sin((t * 1.7f) + i)), Vg.Col(255, 250, 224, 210));

        // Aurora: cortinas de luz que ondean.
        for (var k = 0; k < 2; k++)
        {
            for (var i = 0; i < 84; i++)
            {
                var (xa, xb) = (w * i / 84, w * (i + 1) / 84);
                float Y(float x) => 48 + (k * 22) + (MathF.Sin((x * 0.013f) + (t * 0.3f) + (k * 2)) * 15);
                var a = 0.5f + (0.5f * MathF.Sin((i * 0.17f) + (t * 0.7f) + k));
                var col = k == 0 ? Vg.Col(120, 246, 190, (int)(64 * a)) : Vg.Col(196, 150, 255, (int)(54 * a));
                var none = Vg.WithAlpha(col, 0);
                v.Dl.AddRectFilledMultiColor(v.P(xa, Y(xa) - 26), v.P(xb, Y(xa) + 8), none, none, col, col);
                v.Dl.AddRectFilledMultiColor(v.P(xa, Y(xa) + 8), v.P(xb, Y(xa) + 20), col, col, none, none);
            }
        }

        v.Circle(w * 0.84f, 74, 31, Vg.Col(255, 246, 214, 40));
        v.Circle(w * 0.84f, 74, 19, Vg.Col(255, 248, 224));
        v.Circle((w * 0.84f) - 6, 70, 3.6f, Vg.Col(236, 222, 200));
        v.Circle((w * 0.84f) + 5, 79, 2.6f, Vg.Col(236, 222, 200));

        // Montañas con las cumbres blancas.
        for (var i = 0; i < 6; i++)
        {
            var (x, h, half) = (w * ((i * 0.2f) - 0.02f), 74f + (i * 29 % 46), 84f);
            var rock = i % 2 == 0 ? Vg.Col(128, 128, 186) : Vg.Col(146, 142, 198);
            v.Tri(x - half, 240, x + half, 240, x, 232 - h, rock, Vg.Darken(rock, 0.2f), 1.4f);
            v.Tri(x, 232 - h, x + half, 240, x + 10, 240, Vg.Darken(rock, 0.12f));
            v.Fan(new Vector2(x, 244 - h), new Vector2[] { new(x, 232 - h), new(x + (half * 0.32f), 232 - h + (h * 0.33f)), new(x + (half * 0.14f), 230 - h + (h * 0.28f)), new(x, 234 - h + (h * 0.4f)), new(x - (half * 0.13f), 230 - h + (h * 0.28f)), new(x - (half * 0.32f), 232 - h + (h * 0.33f)) }, Vg.Col(246, 248, 255));
        }

        GameArt.Ground(v, w, x => 224 + (MathF.Sin((x * 0.017f) + 1) * 9), 344, Vg.Col(206, 214, 244), Vg.Col(164, 176, 222), 1.4f);

        // Casitas con chimenea y ventanas encendidas.
        for (var i = 0; i < 5; i++)
        {
            var x = (w * (0.12f + (i * 0.19f))) + (i % 2 * 14);
            var y = 228 + (i * 5 % 8);
            var wall = Vg.Hsv(0.03f + (i * 0.09f), 0.34f, 0.8f);
            v.Rect(x - 15, y - 22, x + 15, y, wall, Vg.Darken(wall, 0.5f), 1.3f);
            v.Rect(x + 6, y - 44, x + 12, y - 30, Vg.Col(150, 110, 116), Vg.Col(86, 62, 84), 1.2f);
            for (var k = 0; k < 3; k++)
            {
                var up = ((t * 0.35f) + (k * 0.33f) + (i * 0.2f)) % 1;
                v.Circle(x + 9 + (match.Wind * up * 26), y - 48 - (up * 24), 3 + (up * 5), Vg.Col(255, 255, 255, (int)(70 * (1 - up))));
            }

            v.Tri(x - 21, y - 20, x + 21, y - 20, x, y - 43, Vg.Col(246, 250, 255), Vg.Col(140, 156, 206), 1.4f);
            v.Curve(x - 19, y - 20, x - 9, y - 16, x, y - 20, Vg.Col(255, 255, 255), 3);
            v.Curve(x, y - 20, x + 10, y - 16, x + 19, y - 20, Vg.Col(255, 255, 255), 3);
            var glow = 0.8f + (0.2f * MathF.Sin((t * 2) + (i * 2)));
            v.Circle(x - 6, y - 11, 12, Vg.Col(255, 220, 130, (int)(46 * glow)));
            v.Rect(x - 10, y - 15, x - 2, y - 7, Vg.Col(255, 226, 130), Vg.Darken(wall, 0.55f), 1.2f);
            v.Line(x - 6, y - 15, x - 6, y - 7, Vg.Darken(wall, 0.55f), 1);
            v.Rect(x + 3, y - 13, x + 10, y, Vg.Darken(wall, 0.42f), Vg.Darken(wall, 0.6f), 1.1f);
        }

        GameArt.Garland(v, new Vector2(w * 0.12f, 186), new Vector2(w * 0.5f, 188), 16, t, true, 18);
        GameArt.Garland(v, new Vector2(w * 0.5f, 188), new Vector2(w * 0.9f, 186), 16, t, true, 18);
        for (var i = 0; i < 9; i++)
            Fir(v, (w * i / 8.3f) + (i % 2 * 9), 246 + (i * 7 % 11), 34 + (i * 13 % 18), t);
    }

    internal static void Fir(Vg v, float x, float y, float h, float t)
    {
        var sway = MathF.Sin((t * 1.1f) + x) * 0.6f;
        v.Rect(x - 2.4f, y - 6, x + 2.4f, y + 3, Vg.Col(112, 80, 84));
        for (var i = 0; i < 3; i++)
        {
            var (yy, r) = (y - 4 - (i * h * 0.27f), h * (0.34f - (i * 0.075f)));
            var col = Vg.Mix(Vg.Col(70, 108, 128), Vg.Col(104, 144, 150), i * 0.4f);
            v.Tri(x - r, yy, x + r, yy, x + (sway * (i + 1)), yy - (h * 0.42f), col, Vg.Col(48, 72, 104), 1.2f);
            v.Tri(x - (r * 0.46f), yy - (h * 0.21f), x + (r * 0.46f), yy - (h * 0.21f), x + (sway * (i + 1)), yy - (h * 0.42f), Vg.Col(244, 249, 255));
            v.Curve(x - r, yy, x - (r * 0.4f), yy + 2, x + (r * 0.1f), yy - 0.6f, Vg.Col(240, 247, 255), 2.2f);
        }
    }
}
