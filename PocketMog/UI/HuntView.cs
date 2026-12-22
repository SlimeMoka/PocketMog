using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Dibuja la caza encima de un bosque: el moogle corriendo (o volando) con su red, el bicho, las chispas, la barra de tiempo
/// y la ficha de lo que se caza. Las reglas están en <see cref="BugHunt"/>.
/// </summary>
public sealed class HuntView
{
    private const float MogScale = 0.66f;

    private readonly List<Bit> bits = new();
    private readonly Random rng = new();
    private float cheer;
    private Vector2 rest = new(110, 288);

    /// <summary>Una hojita o chispa que salta.</summary>
    private record struct Bit(Vector2 Pos, Vector2 Vel, float Life, uint Col, bool Star);

    public BugCatch? Caught { get; set; }

    /// <summary>Línea de abajo de la ficha.</summary>
    public string? CardFoot { get; set; }

    public void Reset()
    {
        bits.Clear();
        Caught = null;
        CardFoot = null;
        cheer = 0;
    }

    /// <summary>Pasa un punto de la pantalla a unidades de la escena.</summary>
    public static Vector2 ToScene(Vector2 screen, Vector2 min, Vector2 size) => (screen - min) / (size.Y / 330f);

    public static float WidthOf(Vector2 size) => size.X / (size.Y / 330f);

    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, string zone, LakeNow now, BugHunt? game, MogLook look, MogPose idle, Sounds sounds, float t, float dt)
    {
        var max = min + size;
        var s = size.Y / 330f;
        var w = size.X / s;
        var v = new Vg(dl, min, s);
        ScenePainter.Woods(dl, min, max, zone, t, now);
        if (game == null)
        {
            Idle(v, look, idle, w, t);
        }
        else
        {
            Listen(game, sounds);
            var feet = FeetOf(game);
            var ground = GroundOf(feet);

            // El que está más atrás se pinta antes.
            var behind = game.Pos.Y < ground - 6;
            if (behind)
                Bug(v, game, t);
            Hunter(v, game, look, feet, ground, t);
            if (!behind)
                Bug(v, game, t);
            Net(v, game, look, feet, t);
        }

        Bits(v, dt);
        ScenePainter.WoodsFront(dl, min, max, zone, t, now);
        if (game is { Phase: HuntPhase.Rustle or HuntPhase.Chase })
            Marks(v, game, w, t);
        cheer = Math.Max(0, cheer - dt);
    }

    /// <summary>La red que se ve cuando no está cazando.</summary>
    public NetDef NetShown { get; set; } = NetCatalog.Basic;

    /// <summary>Consejo de cada momento.</summary>
    public static string Hint(BugHunt game) => game.Phase switch
    {
        HuntPhase.Rustle => Loc.T("hunt.rustle"),
        HuntPhase.Chase => game.Tired ? Loc.T("hunt.tired")
            : game.Slips > 0 && game.Fleeing ? Loc.T("hunt.slip")
            : game.Fleeing ? Loc.T("hunt.flee")
            : game.Clock < 3.4f ? Loc.T("hunt.mood." + game.Bug.Mood.ToString().ToLowerInvariant())
            : Loc.T("hunt.chase"),
        HuntPhase.Caught => game.Pulled ? Loc.T("hunt.pulled") : string.Empty,
        HuntPhase.Lost => Loc.T("hunt.lost"),
        _ => string.Empty,
    };

    // ---------------- Lo que pasa ----------------

    private void Listen(BugHunt game, Sounds sounds)
    {
        while (game.Cues.TryDequeue(out var cue))
        {
            var leaf = Vg.Col(130, 186, 84);
            var gold = Vg.Col(255, 228, 120);
            switch (cue)
            {
                case HuntCue.Rustle:
                    Burst(game.Pos, 6, 60, leaf, false);
                    sounds.Play(SoundCue.Click);
                    break;
                case HuntCue.Appear:
                    Burst(game.Pos, 14, 110, leaf, false);
                    sounds.Play(SoundCue.Speak);
                    break;
                case HuntCue.Swing:
                    sounds.Play(SoundCue.Play);
                    break;
                case HuntCue.Miss:
                    Burst(game.Net + new Vector2(0, 12), 6, 60, Vg.Col(255, 255, 255, 200), false);
                    break;
                case HuntCue.Scare:
                    Burst(game.At, 5, 70, Vg.Col(255, 255, 255, 220), false);
                    break;
                case HuntCue.Tired:
                    sounds.Play(SoundCue.Clean);
                    break;
                case HuntCue.Slip:
                    Burst(game.At, 14, 120, gold, true);
                    sounds.Play(SoundCue.Coin);
                    break;
                case HuntCue.Catch:
                case HuntCue.Perfect:
                    Burst(game.At, cue == HuntCue.Perfect ? 26 : 16, 140, gold, true);
                    cheer = 2.4f;
                    sounds.Play(cue == HuntCue.Perfect ? SoundCue.Celebrate : SoundCue.Win);
                    break;
                case HuntCue.Pull:
                    Burst(game.Net, 18, 130, Vg.Col(240, 84, 100), true);
                    break;
                case HuntCue.Escape:
                    Burst(game.At, 10, 90, leaf, false);
                    sounds.Play(SoundCue.Lose);
                    break;
            }
        }
    }

    private void Burst(Vector2 at, int n, float force, uint col, bool star)
    {
        for (var i = 0; i < n && bits.Count < 90; i++)
        {
            var a = (float)rng.NextDouble() * MathF.Tau;
            var f = force * (0.4f + ((float)rng.NextDouble() * 0.8f));
            bits.Add(new Bit(at, new Vector2(MathF.Cos(a) * f, (MathF.Sin(a) * f) - (force * 0.5f)), 0.5f + ((float)rng.NextDouble() * 0.5f), i % 3 == 0 ? Vg.Lighten(col, 0.35f) : col, star));
        }
    }

    private void Bits(Vg v, float dt)
    {
        for (var i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            b.Pos += b.Vel * dt;
            b.Vel += new Vector2(0, 230 * dt);
            b.Life -= dt;
            if (b.Life <= 0)
            {
                bits.RemoveAt(i);
                continue;
            }

            bits[i] = b;
            var col = Vg.WithAlpha(b.Col, Math.Min(1, b.Life * 2.4f));
            if (b.Star)
            {
                v.Star(b.Pos.X, b.Pos.Y, 1.6f + (b.Life * 3.4f), col, b.Life * 5);
                continue;
            }

            var e = v;
            e.Origin = v.P(b.Pos);
            e.Rotation = b.Life * 9;
            e.Ellipse(0, 0, 3.4f, 1.7f, col);
        }
    }

    // ---------------- El moogle ----------------

    /// <summary>El moogle va detrás del aro, por el lado contrario al que mira. Si la red sube mucho, vuela.</summary>
    private static Vector2 FeetOf(BugHunt game) => new(game.Net.X - (game.Facing ? 46 : -46), Math.Min(314, game.Net.Y + 34));

    /// <summary>A qué altura del suelo le cae la sombra.</summary>
    private static float GroundOf(Vector2 feet) => Math.Max(feet.Y, 250 + ((feet.Y - 118) * 0.16f));

    private void Idle(Vg v, MogLook look, MogPose pose, float w, float t)
    {
        look = look with { Busy = true };
        rest = new Vector2(Math.Min(118, w * 0.27f), 290);
        var m = v;
        m.Origin = v.P(rest);
        m.Scale = v.Scale * 0.78f;
        MogPainter.Draw(m, look, pose, t);

        // Con la red al hombro.
        var hands = MogPainter.HandsAt(look, pose);
        var hand = rest + (hands.Right * 0.78f);
        var along = Vector2.Normalize(new Vector2(1, -0.86f));
        var end = hand + (along * 58);
        TacklePainter.Pole(v, NetShown.Id, hand - (along * 15), end, t);
        TacklePainter.Hoop(v, NetShown.Id, end + (along * 14), 0.8f, new Vector2(15, 17) * (1 + NetShown.Size), new Vector2(MathF.Sin(t * 1.7f) * 3, 24), t);
        TacklePainter.Fist(v, look, hand, hands.R * 0.86f, t);
    }

    private void Hunter(Vg v, BugHunt game, MogLook look, Vector2 feet, float ground, float t)
    {
        look = look with { Busy = true };
        var air = ground - feet.Y;
        var speed = game.NetVel.Length();
        var run = Math.Clamp(speed / 160, 0, 1);
        var dir = game.Facing ? 1 : -1;
        var pose = MogPose.Neutral;
        pose.Bob = air > 6 ? MathF.Sin(t * 5) * 1.6f : -MathF.Abs(MathF.Sin(t * 13)) * 5 * run;
        pose.Wing = air > 6 ? MathF.Sin(t * 26) * 0.8f : MathF.Sin(t * 9) * 0.25f;
        pose.Tilt = dir * ((0.12f * run) + (game.Swing >= 0 ? 0.13f * game.SwingArc : 0));
        pose.LookX = dir * 0.9f;
        pose.Mouth = game.Swing >= 0 ? Mouth.Open : Mouth.Smile;
        var arm = game.Swing >= 0 ? 7 - (game.SwingArc * 7) : 3 + (MathF.Sin(t * 4) * 1.2f);
        (pose.ArmL, pose.ArmR) = dir > 0 ? (2 + (run * 4 * MathF.Sin(t * 13)), arm) : (arm, 2 + (run * 4 * MathF.Sin(t * 13)));
        switch (game.Phase)
        {
            case HuntPhase.Rustle:
                pose.Eyes = Eyes.Wide;
                pose.LookX = Math.Clamp((game.Pos.X - feet.X) / 90, -1, 1);
                break;
            case HuntPhase.Caught:
                pose.Eyes = Eyes.Happy;
                pose.Mouth = Mouth.Open;
                pose.Jump = cheer > 0 ? MathF.Abs(MathF.Sin(t * 8)) * 9 : 0;
                break;
            case HuntPhase.Lost:
                pose.Eyes = Eyes.Sad;
                pose.Mouth = Mouth.Frown;
                break;
        }

        if (air > 3)
        {
            // Volando: la sombra, en el suelo.
            var k = 1 - Math.Clamp(air / 260, 0, 0.6f);
            v.Ellipse(feet.X, ground, 19 * k, 4 * k, Vg.Col(30, 26, 30, (int)(80 * k)));
        }

        var m = v;
        m.Origin = v.P(feet);
        m.Scale = v.Scale * MogScale;
        MogPainter.Draw(m, look, pose, t);
        var hands = MogPainter.HandsAt(look, pose);

        var at = dir > 0 ? hands.Right : hands.Left;
        lastHand = feet + (at * MogScale);
        handSize = hands.R * MogScale * 1.1f;
    }

    private Vector2 lastHand;
    private float handSize = 4;

    // ---------------- La red ----------------

    private void Net(Vg v, BugHunt game, MogLook look, Vector2 feet, float t)
    {
        var dir = game.Facing ? 1 : -1;
        var hand = lastHand;
        var reach = game.Net - hand;
        var len = Math.Max(20, reach.Length());
        var hit = MathF.Atan2(reach.Y, reach.X);
        var r = game.Radius;
        var tool = game.Tool.Id;

        // Dónde va a caer el redazo.
        if (game.Phase is HuntPhase.Chase or HuntPhase.Rustle)
        {
            var on = Vector2.Distance(game.Net, game.At) <= r + 2 && game.Seen > 0.25f && game.Phase == HuntPhase.Chase;
            var col = on ? Vg.Col(255, 222, 92) : Vg.Col(255, 255, 255, 215);
            for (var i = 0; i < 12; i++)
            {
                var a = (i * MathF.Tau / 12) + (t * 0.7f);
                v.Arc(game.Net.X, game.Net.Y, r, r, a, a + 0.3f, Vg.Col(30, 30, 50, 120), 3.8f);
                v.Arc(game.Net.X, game.Net.Y, r, r, a, a + 0.3f, col, 2.2f);
            }

            v.Circle(game.Net.X, game.Net.Y, on ? 2.6f : 1.8f, col);
        }

        if (game.Phase == HuntPhase.Caught)
        {
            // El bicho, dentro de la bolsa.
            var jig = MathF.Sin(t * 22) * 2.2f * Math.Max(0, 1 - (game.Clock * 0.7f));
            var at = game.Net + new Vector2(jig, 0);
            TacklePainter.Pole(v, tool, hand - ((at - hand) * 0.16f), at - (Vector2.Normalize(at - hand) * r * 0.7f), t);
            var e = v;
            e.Origin = v.P(at + new Vector2(0, 11));
            e.Scale = v.Scale * game.Scale * 0.62f;
            e.Rotation = jig * 0.06f;
            BugPainter.Draw(e, game.Bug, t, 2);
            TacklePainter.Hoop(v, tool, at, 0, new Vector2(r * 0.86f, r * 0.42f), new Vector2(jig * 0.6f, 36), t);
            TacklePainter.Fist(v, look, hand, handSize, t);
            return;
        }

        // En reposo va algo levantada, por delante de la cara; al pulsar, coge impulso y cae justo en el círculo.
        var arc = game.SwingArc;
        var angle = hit - (dir * (arc < 0 ? 0.36f - (arc * 2.2f) : 0.36f * (1 - arc)));
        var (sin, cos) = MathF.SinCos(angle);
        var tip = hand + (new Vector2(cos, sin) * len);
        if (game.Swing >= 0 && arc > 0.15f)
        {
            // Estela del golpe.
            for (var i = 0; i < 5; i++)
            {
                var back = angle - (dir * (0.16f + (i * 0.15f)) * Math.Min(1, arc));
                var (bs, bc) = MathF.SinCos(back);
                var (cs, cc) = MathF.SinCos(back - (dir * 0.16f));
                v.Line(hand.X + (bc * len), hand.Y + (bs * len), hand.X + (cc * len), hand.Y + (cs * len), Vg.Col(255, 255, 255, 150 - (i * 28)), 9 - (i * 1.3f));
            }
        }

        var along = new Vector2(cos, sin);
        TacklePainter.Pole(v, tool, hand - (along * 9), tip - (along * r * 0.72f), t);
        var push = game.Swing >= 0 ? new Vector2(sin, -cos) * dir * 24 : new Vector2(Math.Clamp(-game.NetVel.X * 0.06f, -10, 10) + (MathF.Sin(t * 2.2f) * 2), 25);
        TacklePainter.Hoop(v, tool, tip, angle, new Vector2(r * 0.78f, r * (game.Swing >= 0 ? 0.9f : 0.66f)), push, t);
        TacklePainter.Fist(v, look, hand, handSize, t);
    }

    // ---------------- El bicho ----------------

    private static void Bug(Vg v, BugHunt game, float t)
    {
        if (game.Phase == HuntPhase.Caught)
            return;
        var bug = game.Bug;
        if (game.Phase == HuntPhase.Rustle)
        {
            Bush(v, game.Pos + new Vector2(0, bug.Ground ? 0 : 14), game.Clock, t);
            return;
        }

        var size = game.Scale * game.Seen;
        if (game.Phase == HuntPhase.Lost)
            size *= Math.Clamp(1.4f - game.Clock, 0, 1);
        if (size < 0.05f)
            return;
        var at = game.At;
        var floor = bug.Ground ? game.Pos.Y + (13 * game.Scale) : Math.Max(game.Pos.Y + 24, 262 + ((game.Pos.Y - BugHunt.Top) * 0.14f));
        var k = Math.Clamp(1 - ((floor - at.Y) / 300), 0.35f, 1) * size;
        v.Ellipse(at.X, floor, 16 * k, 3.6f * k, Vg.Col(30, 26, 30, (int)(85 * k)));

        // Los de fuego frío, las estrellas... a los legendarios les brilla algo.
        if (bug.Rarity == FishRarity.Legend)
        {
            for (var i = 0; i < 4; i++)
            {
                var a = (t * 1.3f) + (i * MathF.Tau / 4);
                v.Star(at.X + (MathF.Cos(a) * 28), at.Y + (MathF.Sin(a) * 19), 2 + MathF.Abs(MathF.Sin((t * 3) + i) * 2), Vg.Col(255, 236, 150, 220), a);
            }
        }

        if (game.Fleeing)
        {
            // Rayitas de velocidad.
            var back = game.Vel.LengthSquared() > 1 ? Vector2.Normalize(game.Vel) : new Vector2(1, 0);
            for (var i = -1; i <= 1; i++)
            {
                var side = new Vector2(-back.Y, back.X) * i * 8;
                var a = at - (back * 19) + side;
                var b = a - (back * (14 + (4 * MathF.Sin((t * 20) + i))));
                v.Line(a.X, a.Y, b.X, b.Y, Vg.Col(255, 255, 255, 190), 1.8f);
            }
        }

        var front = bug.Shape is BugShape.Butterfly or BugShape.Moth;
        var shake = game.Trembling ? MathF.Sin(t * 55) * 1.5f : 0;
        var hover = bug.Ground || game.Tired ? 0 : MathF.Sin(t * 5) * 1.8f;
        var e = v;
        e.Origin = v.P(at + new Vector2(shake, hover));
        e.Scale = v.Scale * size;
        e.Stretch = new Vector2(front || game.Right ? 1 : -1, 1);
        e.Rotation = front ? Math.Clamp(game.Vel.X * 0.0035f, -0.6f, 0.6f) : Math.Clamp(game.Vel.Y * 0.0014f, -0.35f, 0.35f) * (game.Right ? 1 : -1);
        if (game.Lift > 2 && !front)
            e.Rotation = (game.Right ? 1 : -1) * -0.22f;
        BugPainter.Draw(e, bug, t, game.Tired ? 0.3f : game.Fleeing ? 2.4f : game.Vel.Length() > 12 ? 1.4f : 0.6f);

        var top = at.Y - (20 * size) - 8;
        if (game.Tired)
        {
            // Sin aliento: gotas de sudor y estrellitas.
            for (var i = 0; i < 3; i++)
            {
                var a = (t * 4) + (i * MathF.Tau / 3);
                v.Star(at.X + (MathF.Cos(a) * 14), top + (MathF.Sin(a) * 4), 3.4f, Vg.Col(255, 226, 110), a);
            }

            var drop = (t * 1.4f) % 1;
            v.Circle(at.X + 17, at.Y - 9 + (drop * 13), 2.4f, Vg.Col(150, 214, 250, (int)(230 * (1 - drop))));
            v.Tri(at.X + 15, at.Y - 10 + (drop * 13), at.X + 19, at.Y - 10 + (drop * 13), at.X + 17, at.Y - 15 + (drop * 13), Vg.Col(150, 214, 250, (int)(230 * (1 - drop))));
        }
        else if (game.Fleeing || game.Fear > 0.72f)
        {
            var pop = 1 + (MathF.Sin(t * 16) * 0.12f);
            v.Circle(at.X, top - 6, 8.4f * pop, Vg.Col(240, 92, 80), Vg.Col(255, 255, 255), 1.6f);
            v.Rect(at.X - 1.5f, top - 11, at.X + 1.5f, top - 4.6f, Vg.Col(255, 255, 255));
            v.Circle(at.X, top - 2, 1.6f, Vg.Col(255, 255, 255));
        }

        if (game.Breath < 0.98f && !game.Tired && game.Phase == HuntPhase.Chase)
        {
            // Fuelle que le queda: cuando se vacía, se para.
            var y = at.Y + (20 * size) + 7;
            v.Rect(at.X - 15, y - 2.6f, at.X + 15, y + 2.6f, Vg.Col(24, 28, 46, 200), Vg.Col(255, 246, 224, 200), 1);
            v.Rect(at.X - 13.6f, y - 1.4f, at.X - 13.6f + (27.2f * Math.Clamp(game.Breath, 0, 1)), y + 1.4f, Vg.Mix(Vg.Col(250, 120, 80), Vg.Col(130, 220, 130), game.Breath));
        }
    }

    /// <summary>Matojo que se agita antes de que salga el bicho.</summary>
    private static void Bush(Vg v, Vector2 at, float clock, float t)
    {
        var grow = Math.Clamp(clock * 5, 0, 1);
        var shake = MathF.Sin(t * 34) * 2.6f * (0.35f + (0.65f * MathF.Abs(MathF.Sin(clock * 5))));
        var e = v;
        e.Origin = v.P(at + new Vector2(0, 12));
        e.Scale = v.Scale * grow;
        e.Ellipse(0, 2, 28, 5, Vg.Col(30, 40, 30, 80));
        var line = Vg.Col(54, 84, 50);
        for (var pass = 0; pass < 2; pass++)
        {
            foreach (var (x, y, r) in new[] { (-16f, -8f, 11f), (16f, -8f, 11f), (-7f, -17f, 11f), (8f, -18f, 11.5f), (0f, -8f, 13f) })
                e.Circle(x + (shake * -y / 14), y, pass == 0 ? r + 1.4f : r, pass == 0 ? line : Vg.Col(112, 172, 84));
        }

        foreach (var (x, y) in new[] { (-14f, -13f), (-3f, -22f), (11f, -23f), (17f, -12f), (1f, -11f) })
            e.Ellipse(x + (shake * -y / 14), y, 4.6f, 2.8f, Vg.Col(164, 212, 116));
        for (var i = 0; i < 3; i++)
        {
            var a = -0.9f + (i * 0.9f) - (MathF.PI / 2);
            e.Line(MathF.Cos(a) * 30, -12 + (MathF.Sin(a) * 26), MathF.Cos(a) * (36 + MathF.Abs(shake)), -12 + (MathF.Sin(a) * (32 + MathF.Abs(shake))), Vg.Col(255, 255, 255, 220), 2);
        }
    }

    // ---------------- Marcadores ----------------

    /// <summary>Arriba: el tiempo que queda y, en los raros, cuántos redazos hacen falta.</summary>
    private static void Marks(Vg v, BugHunt game, float w, float t)
    {
        var pips = game.Needed > 1 ? game.Needed : 0;
        var (x0, x1) = (w * 0.5f - 96, (w * 0.5f) + 96);
        const float y = 20;
        v.Rect(x0 - 7, y - 10, x1 + 7 + (pips * 17), y + 10, Vg.Col(24, 28, 46, 195), Vg.Col(255, 246, 224), 1.6f);
        v.Rect(x0 + 16, y - 4, x1, y + 4, Vg.Col(52, 60, 86));
        var k = game.Phase == HuntPhase.Rustle ? 1 : Math.Clamp(game.Left / game.Total, 0, 1);
        var hurry = k < 0.3f && MathF.Sin(t * 12) > 0;
        v.Rect(x0 + 16, y - 4, x0 + 16 + ((x1 - x0 - 16) * k), y + 4, hurry ? Vg.Col(255, 150, 120) : Vg.Mix(Vg.Col(236, 86, 70), Vg.Col(128, 216, 132), Math.Min(1, k * 1.6f)));

        // Reloj.
        v.Circle(x0 + 4, y, 7, Vg.Col(255, 250, 236), Vg.Col(120, 84, 60), 1.4f);
        var a = -MathF.PI / 2 + ((1 - k) * MathF.Tau);
        v.Line(x0 + 4, y, x0 + 4 + (MathF.Cos(a) * 5), y + (MathF.Sin(a) * 5), Vg.Col(120, 84, 60), 1.6f);
        v.Line(x0 + 4, y, x0 + 4, y - 3.4f, Vg.Col(120, 84, 60), 1.4f);
        for (var i = 0; i < pips; i++)
        {
            var px = x1 + 14 + (i * 17);
            var done = i < game.Slips;
            v.Ellipse(px, y - 2, 5.4f, 3.6f, 0, done ? Vg.Col(255, 218, 96) : Vg.Col(150, 156, 180), 1.8f);
            v.Tri(px - 5, y - 1, px + 5, y - 1, px, y + 7, done ? Vg.Col(255, 236, 170, 210) : Vg.Col(150, 156, 180, 120));
        }
    }

    /// <summary>Ficha de lo cazado.</summary>
    public void Card(ImDrawListPtr dl, Vector2 min, Vector2 size, float t, float shown)
    {
        if (Caught is not { } c)
            return;
        CatchCard.Draw(dl, min, size, t, shown, Loc.T(c.Bug.NameKey), $"{Size(c.Cm)} · {Weight(c.Grams)}", c.Quality, c.Bug.Rarity, c.New, c.Record, CardFoot, v => BugPainter.Draw(v, c.Bug, t));
    }

    /// <summary>«3,24 cm» o «23,4 cm».</summary>
    public static string Size(float cm) => cm < 10 ? Loc.N($"{cm:0.00} cm") : Loc.N($"{cm:0.0} cm");

    /// <summary>«0,82 g» o «12,4 g».</summary>
    public static string Weight(float grams) => grams < 10 ? Loc.N($"{grams:0.00} g") : Loc.N($"{grams:0.0} g");
}
