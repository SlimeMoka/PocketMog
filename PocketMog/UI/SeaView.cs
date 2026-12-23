using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Dibuja un viaje a alta mar (<see cref="SeaTrip"/>): el mar por encima y por debajo, la barca con el moogle, la caña o el arpón, lo que nada,
/// las olas, los piratas, los marcadores y el resumen de la vuelta.
/// </summary>
public sealed partial class SeaView
{
    /// <summary>Tamaño de la barca y del moogle que va dentro.</summary>
    private const float BoatScale = 0.96f;
    private const float MogScale = 0.52f;

    private readonly List<Drop> drops = new();
    private readonly List<Note> notes = new();
    private readonly Random rng = new();
    private float cheer;
    private float kick;
    private Vector2 aim = new(1, 0.4f);

    private record struct Drop(Vector2 Pos, Vector2 Vel, float Life, uint Col, float Size);

    private record struct Note(string Text, Vector2 At, float Life, uint Col);

    public void Reset()
    {
        drops.Clear();
        notes.Clear();
        cheer = kick = 0;
    }

    private static Vector2 Spot(SeaTrip trip, float at) => new(trip.Boat.X + 96 + (at * (trip.Width - trip.Boat.X - 172)), SeaTrip.Water + 3 + ScenePainter.Swell(trip.Boat.X + 96, trip.Time, trip.Storm));

    // ---------------- Todo ----------------

    /// <summary>La escena entera. <paramref name="mouse"/>: dónde está el ratón, en unidades de la escena.</summary>
    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, SeaTrip trip, BoatLook boat, MogLook look, string rod, int harpoon, float hour, Vector2 mouse, Sounds sounds, float dt)
    {
        var max = min + size;
        var s = size.Y / SeaTrip.Tall;
        var t = trip.Time;
        var v = new Vg(dl, min, s);
        var leave = trip.Phase == TripPhase.Leaving ? Math.Clamp(trip.Clock / 2.6f, 0, 1) : 1;
        var back = trip.Phase == TripPhase.Returning ? Math.Clamp(trip.Clock / 2.4f, 0, 1) : trip.Phase == TripPhase.Over ? 1 : 0;
        ScenePainter.SeaBack(dl, min, max, trip.Zone.Id, t, hour, trip.Storm, leave * (1 - back));
        Listen(trip, sounds);
        kick = Math.Max(0, kick - (dt * 4));
        cheer = Math.Max(0, cheer - dt);

        // Lo que nada: primero lo pequeño.
        foreach (var b in trip.Beasts.OrderBy(b => b.Big))
            Beast(v, trip, b, t);
        if (trip.Rod is { } game)
            RodFish(v, trip, game, t);
        if (trip.ShipNear > 0)
            Pirates(v, trip, t);

        // La barca con su marinero.
        var x = trip.Boat.X;
        if (trip.Phase == TripPhase.Leaving)
            x = -120 + ((trip.Boat.X + 120) * (1 - MathF.Pow(1 - leave, 2.2f)));
        else if (back > 0)
            x = trip.Boat.X - ((trip.Boat.X + 170) * back * back);
        var bv = v.At(new Vector2(x, trip.Boat.Y), trip.Tilt, BoatScale);
        if (back > 0 && trip.End == TripEnd.Home)
            bv.Stretch = new Vector2(-1, 1);
        if (trip.Phase is TripPhase.Sea or TripPhase.Battle && (mouse - trip.Muzzle).LengthSquared() > 100)
            aim = Vector2.Normalize(mouse - trip.Muzzle);
        Wake(v, x, trip, t, back > 0 || leave < 1);
        BoatPainter.Back(bv, boat, SeaCatalog.Parts.Length, t, 1 + trip.Storm);
        if (trip.Phase == TripPhase.Battle)
            BoatPainter.NutCannon(bv.At(new Vector2(-47, -17)), trip.Charge, trip.Charged, kick, t);
        var hand = Crew(bv, trip, look, rod, harpoon, t, out var tip);
        BoatPainter.Front(bv, boat, SeaCatalog.Parts.Length, t);
        if (trip.Hull < trip.MaxHull)
            Cracks(bv, trip, t);
        var turn = Matrix3x2.CreateRotation(trip.Tilt);
        var tipAt = new Vector2(x, trip.Boat.Y) + (Vector2.Transform(tip, turn) * BoatScale);
        var handAt = new Vector2(x, trip.Boat.Y) + (Vector2.Transform(hand, turn) * BoatScale);
        if (trip.Rod is { } g)
            Line(v, trip, g, tipAt, t);
        if (trip.Spear && trip.Phase == TripPhase.Sea)
            Spear(v, trip, handAt, harpoon, t);
        if (trip.Brace > 0)
            Shield(v, trip, x, t);
        Wave(v, trip, t);
        if (trip.Phase == TripPhase.Battle)
            RaidScene(v, trip, mouse, t);
        foreach (var r in trip.Raiders)
            Raid(v, r, mouse, t);
        Drops(v, dt);
        ScenePainter.SeaFront(dl, min, max, trip.Zone.Id, t, hour, trip.Storm, trip.Flash);
        Marks(v, trip, t);
        if (trip.Phase == TripPhase.Battle)
            RaidMarks(v, trip, mouse, t);

        // Marcadores.
        if (trip.Rod?.Phase == FishingPhase.Fight)
            FishingView.Gauge(v, trip.Rod, trip.Width, t, Math.Min(trip.Boat.X + 70, trip.Width - 240));
        Notes(v, dt);
    }

    // ---------------- Lo que pasa ----------------

    private void Listen(SeaTrip trip, Sounds sounds)
    {
        void Sea(string id, float level = 1) => sounds.PlayFarm("sea_" + id, false, level, true);
        void Say(string key, Vector2 at, uint col) => notes.Add(new Note(Loc.T(key), at, 1.5f, col));
        var warm = Vg.Col(255, 236, 150);
        var red = Vg.Col(255, 140, 120);
        while (trip.Cues.TryDequeue(out var cue))
        {
            var bolt = trip.Bolt ?? trip.Boat;
            switch (cue)
            {
                case SeaCue.Throw:
                    kick = 1;
                    Sea("throw");
                    break;
                case SeaCue.Hit:
                    Burst(bolt, 14, 90);
                    Sea("hit");
                    break;
                case SeaCue.BigHit:
                    Burst(trip.Phase == TripPhase.Battle ? trip.CueAt : bolt, 18, 110, trip.Phase == TripPhase.Battle ? Vg.Col(255, 226, 130) : 0);
                    Sea("big");
                    break;
                case SeaCue.Weak:
                    Burst(bolt, 26, 150, Vg.Col(255, 232, 130));
                    Say("sea.weak", bolt - new Vector2(0, 16), warm);
                    Sea("weak");
                    break;
                case SeaCue.Miss:
                    break;
                case SeaCue.Catch:
                case SeaCue.BigCatch:
                    Burst(trip.Boat + new Vector2(20, 0), cue == SeaCue.Catch ? 16 : 34, 130);
                    cheer = cue == SeaCue.Catch ? 1.6f : 3;
                    sounds.Play(cue == SeaCue.Catch ? SoundCue.Coin : SoundCue.Celebrate);
                    break;
                case SeaCue.Warn:
                    sounds.Play(SoundCue.Speak);
                    break;
                case SeaCue.Bump:
                    Burst(trip.Boat + new Vector2(24, 4), 30, 160);
                    Say("sea.bump", trip.Boat - new Vector2(0, 66), red);
                    Sea("bump");
                    break;
                case SeaCue.Braced:
                    Burst(trip.Boat + new Vector2(30, 0), 24, 150);
                    Say("sea.braced", trip.Boat - new Vector2(0, 66), Vg.Col(170, 240, 190));
                    Sea("splash");
                    break;
                case SeaCue.Block:
                    Say("sea.stopped", (trip.Giant?.At ?? trip.Boat) - new Vector2(0, 34), Vg.Col(170, 226, 255));
                    break;
                case SeaCue.Storm:
                case SeaCue.Thunder:
                    Sea("thunder", cue == SeaCue.Storm ? 1 : 0.7f);
                    break;
                case SeaCue.Calm:
                    sounds.Play(SoundCue.Win);
                    break;
                case SeaCue.Wave:
                    Sea("wave");
                    break;
                case SeaCue.BigComes:
                    Sea("beast");
                    break;
                case SeaCue.PiratesCome:
                    Sea("bell");
                    break;
                case SeaCue.Cannon:
                    Sea("cannon", 0.8f);
                    break;
                case SeaCue.Deflect:
                    Sea("deflect");
                    break;
                case SeaCue.GullOut:
                    Sea("gull");
                    break;
                case SeaCue.GullSteals:
                    Say("sea.stolen", trip.Boat - new Vector2(0, 80), red);
                    Sea("gull");
                    break;
                case SeaCue.Coin:
                    sounds.Play(SoundCue.Coin);
                    break;
                case SeaCue.Win:
                    cheer = 3;
                    sounds.Play(SoundCue.Win);
                    break;
                case SeaCue.Lose:
                    sounds.Play(SoundCue.Lose);
                    break;
                case SeaCue.Perfect:
                    Burst(trip.CueAt, 22, 140, warm);
                    Say("sea.perfect", trip.CueAt - new Vector2(0, 20), warm);
                    Sea("weak");
                    break;
                case SeaCue.Boom:
                    Burst(trip.CueAt, 34, 190, Vg.Col(255, 150, 70));
                    Say("sea.not_bomb", trip.CueAt - new Vector2(0, 22), red);
                    Sea("cannon");
                    break;
                case SeaCue.Plop:
                    Burst(trip.CueAt, 12, 100);
                    Sea("splash", 0.7f);
                    break;
                case SeaCue.Overboard:
                    Burst(trip.CueAt, 26, 160);
                    Sea("splash");
                    break;
                case SeaCue.Bite:
                    Sea("chop");
                    break;
                case SeaCue.Chop:
                    Burst(trip.CueAt, 6, 70, Vg.Col(232, 206, 150));
                    Sea("chop", 0.8f);
                    break;
                case SeaCue.Snap:
                    Burst(trip.CueAt, 14, 110, Vg.Col(232, 206, 150));
                    Sea("snap");
                    break;
                case SeaCue.Swish:
                    Sea("throw", 0.5f);
                    break;
                case SeaCue.Clash:
                    Burst(trip.CueAt, 12, 120, warm);
                    Sea("clash");
                    break;
                case SeaCue.Early:
                    Say("sea.early", trip.CueAt - new Vector2(0, 18), Vg.Col(200, 214, 236));
                    sounds.Play(SoundCue.Click);
                    break;
                case SeaCue.Dizzy:
                    Say("sea.dizzy", trip.CueAt - new Vector2(0, 62), warm);
                    Sea("clash");
                    break;
                case SeaCue.Act:
                    Sea("bell");
                    break;
                case SeaCue.Ready:
                    Say("sea.nuts_ready", trip.NutCannon - new Vector2(0, 30), warm);
                    sounds.Play(SoundCue.Win);
                    break;
                case SeaCue.NutShot:
                    kick = 1;
                    Burst(trip.NutCannon + new Vector2(16, -10), 20, 150, Vg.Col(255, 240, 190));
                    Say("sea.nuts_fire", trip.NutCannon - new Vector2(0, 34), warm);
                    Sea("cannon");
                    break;
                case SeaCue.Repair:
                    Say("sea.repair", trip.Boat - new Vector2(0, 70), Vg.Col(170, 240, 190));
                    Sea("hammer");
                    break;
                case SeaCue.Full:
                    Say("sea.full", trip.Boat - new Vector2(0, 90), warm);
                    break;
            }
        }

        if (trip.Rod is not { } rod)
            return;
        while (rod.Cues.TryDequeue(out var cue))
        {
            var at = Spot(trip, rod.Phase == FishingPhase.Fight ? FishingView.FightAt(rod) : rod.Power);
            switch (cue)
            {
                case FishingCue.Cast:
                    Sea("throw", 0.6f);
                    break;
                case FishingCue.Plop:
                case FishingCue.Jump:
                    Burst(at, 10, 90);
                    Sea("splash", 0.8f);
                    break;
                case FishingCue.Nibble:
                    Burst(at, 3, 30);
                    sounds.Play(SoundCue.Click);
                    break;
                case FishingCue.Bite:
                    Burst(at, 12, 90);
                    sounds.Play(SoundCue.Speak);
                    break;
                case FishingCue.Hook:
                case FishingCue.Perfect:
                    Burst(at, cue == FishingCue.Hook ? 10 : 20, 110);
                    sounds.Play(cue == FishingCue.Hook ? SoundCue.Coin : SoundCue.Win);
                    break;
                case FishingCue.Save:
                    Burst(at, 26, 150);
                    sounds.Play(SoundCue.Celebrate);
                    break;
                case FishingCue.Snap:
                case FishingCue.Escape:
                    Burst(at, 10, 80);
                    sounds.Play(SoundCue.Lose);
                    break;
            }
        }
    }

    private void Burst(Vector2 at, int n, float force, uint col = 0)
    {
        for (var i = 0; i < n && drops.Count < 140; i++)
        {
            var a = -MathF.PI * (0.12f + ((float)rng.NextDouble() * 0.76f));
            var f = force * (0.45f + ((float)rng.NextDouble() * 0.75f));
            drops.Add(new Drop(at, new Vector2(MathF.Cos(a) * f * 0.7f, MathF.Sin(a) * f), 0.5f + ((float)rng.NextDouble() * 0.5f), col == 0 ? Vg.Col(236, 250, 255) : col, 1 + ((float)rng.NextDouble() * 1.4f)));
        }
    }

    private void Drops(Vg v, float dt)
    {
        for (var i = drops.Count - 1; i >= 0; i--)
        {
            var d = drops[i];
            d.Pos += d.Vel * dt;
            d.Vel += new Vector2(0, 270 * dt);
            d.Life -= dt;
            if (d.Life <= 0)
            {
                drops.RemoveAt(i);
                continue;
            }

            drops[i] = d;
            var r = d.Size * (0.8f + d.Life);
            v.Circle(d.Pos.X, d.Pos.Y, r, Vg.WithAlpha(d.Col, Math.Min(1, d.Life * 2.4f) * 0.9f));
            v.Circle(d.Pos.X - (r * 0.3f), d.Pos.Y - (r * 0.3f), r * 0.34f, Vg.Col(255, 255, 255, (int)(Math.Min(1, d.Life * 2.4f) * 230)));
        }
    }

    private void Notes(Vg v, float dt)
    {
        for (var i = notes.Count - 1; i >= 0; i--)
        {
            var n = notes[i];
            n.Life -= dt;
            n.At -= new Vector2(0, 16 * dt);
            if (n.Life <= 0)
            {
                notes.RemoveAt(i);
                continue;
            }

            notes[i] = n;
            var a = Math.Min(1, n.Life * 2.2f);
            var px = ImGui.GetFontSize() * (1.1f + (0.2f * Math.Clamp((n.Life - 1.3f) * 5, 0, 1)));
            var text = UiKit.Measure(n.Text, px);
            var at = v.P(n.At) - (text / 2);
            at.X = Math.Clamp(at.X, v.Origin.X + 6, Math.Max(v.Origin.X + 6, v.Origin.X + (v.Scale * SeaTrip.Tall * 4) - text.X));
            UiKit.WriteOutlined(v.Dl, n.Text, px, at, Vg.WithAlpha(n.Col, a), Vg.Col(24, 20, 44, (int)(230 * a)), 1.6f * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale);
        }
    }

    // ---------------- Lo que nada ----------------

    private static void Beast(Vg v, SeaTrip trip, SeaBeast b, float t)
    {
        var e = v.At(b.At, b.Mood switch
        {
            BeastMood.Hooked => MathF.Sin(t * 9) * 0.28f,
            BeastMood.Stunned => MathF.Sin(b.Clock * 5) * 0.2f,
            BeastMood.Charge => (b.Right ? -1 : 1) * 0.42f,
            _ => MathF.Sin(b.Beat * 1.1f) * 0.05f,
        }, b.Long / 25);
        if (b.Mood == BeastMood.Aim)
        {
            // Tiembla de rabia y se rodea de rojo.
            var k = 0.5f + (0.5f * MathF.Sin(t * 16));
            v.Soft(b.At.X, b.At.Y, b.Long * 1.5f, b.Tall * 1.8f, Vg.Col(255, 70, 60), 0.3f + (0.25f * k));
            e.Origin += new Vector2(MathF.Sin(t * 43), MathF.Cos(t * 37)) * v.Scale * 1.6f;
        }
        else if (b.Mood == BeastMood.Charge)
        {
            for (var i = 0; i < 5; i++)
                v.Curve(b.At.X - ((b.Right ? 1 : -1) * (b.Long + 6)), b.At.Y - 14 + (i * 9), b.At.X - ((b.Right ? 1 : -1) * (b.Long + 24)), b.At.Y - 8 + (i * 9), b.At.X - ((b.Right ? 1 : -1) * (b.Long + 40 + (i * 37 % 20))), b.At.Y - 4 + (i * 9), Vg.Col(255, 255, 255, 150), 1.8f);
        }

        e.Stretch = new Vector2(b.Right ? 1 : -1, 1);
        FishPainter.Draw(e, b.Fish, t + b.Beat, b.Mood is BeastMood.Charge or BeastMood.Hooked ? 2.4f : 1);
        if (b.Flash > 0)
        {
            v.Soft(b.At.X, b.At.Y, b.Long * 1.1f, b.Tall * 1.3f, Vg.Col(255, 255, 255), 0.7f * b.Flash);
            for (var i = 0; i < 6; i++)
            {
                var (sn, cs) = MathF.SinCos((i * 1.047f) + 0.3f);
                var (r0, r1) = (b.Tall * (0.9f + ((1 - b.Flash) * 0.7f)), b.Tall * (1.2f + ((1 - b.Flash) * 0.9f)));
                v.Line(b.At.X + (cs * r0), b.At.Y + (sn * r0), b.At.X + (cs * r1), b.At.Y + (sn * r1), Vg.Col(255, 240, 160, (int)(255 * b.Flash)), 2.4f);
            }
        }
    }

    /// <summary>Lo que se lee por encima del agua oscura: puntos débiles, avisos, estrellitas y vida.</summary>
    private static void Marks(Vg v, SeaTrip trip, float t)
    {
        foreach (var b in trip.Beasts)
        {
            if (!b.Big || b.Mood == BeastMood.Hooked)
                continue;
            if (trip.Spear && b.Mood != BeastMood.Leave)
            {
                // El punto débil: una diana dorada que late.
                var (p, k) = (b.Weak, 0.5f + (0.5f * MathF.Sin(t * 6)));
                v.Soft(p.X, p.Y, 17, 17, Vg.Col(255, 220, 90), 0.35f + (0.3f * k));
                v.Circle(p.X, p.Y, 9 + (k * 2.4f), 0, Vg.Col(120, 60, 20, 200), 3.2f);
                v.Circle(p.X, p.Y, 9 + (k * 2.4f), 0, Vg.Col(255, 228, 110), 1.8f);
                for (var i = 0; i < 4; i++)
                {
                    var (sn, cs) = MathF.SinCos((i * MathF.PI / 2) + (t * 0.9f));
                    v.Line(p.X + (cs * (7 + k)), p.Y + (sn * (7 + k)), p.X + (cs * (13 + (k * 2))), p.Y + (sn * (13 + (k * 2))), Vg.Col(255, 240, 170), 2);
                }
            }

            var top = b.At.Y - b.Tall - 17;
            if (b.Mood == BeastMood.Aim)
            {
                var pop = 1 + (0.14f * MathF.Sin(t * 15));
                v.Circle(b.At.X, top - 10, 13 * pop, Vg.Col(255, 78, 70), Vg.Col(255, 255, 255), 2.4f);
                v.Fan(new Vector2(b.At.X, top - 14), new Vector2[] { new(b.At.X - 2.6f, top - 18), new(b.At.X + 2.6f, top - 18), new(b.At.X + 1.6f, top - 8), new(b.At.X - 1.6f, top - 8) }, Vg.Col(255, 255, 255));
                v.Circle(b.At.X, top - 4.4f, 2, Vg.Col(255, 255, 255));
                v.Arc(b.At.X, top - 10, 17, 17, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * Math.Clamp(1 - (b.Clock / 1.5f), 0, 1)), Vg.Col(255, 226, 110), 3);
            }
            else if (b.Mood == BeastMood.Stunned)
            {
                for (var i = 0; i < 4; i++)
                {
                    var (sn, cs) = MathF.SinCos((t * 4) + (i * MathF.PI / 2));
                    v.Star(b.At.X + (cs * 21), top - 4 + (sn * 6), 4.4f, Vg.Col(255, 230, 110), t * 2);
                }
            }
        }
    }

    private static void RodFish(Vg v, SeaTrip trip, Fishing game, float t)
    {
        foreach (var f in game.Shadows)
        {
            if (f == game.Target && game.Phase is FishingPhase.Bite or FishingPhase.Fight or FishingPhase.Landed)
                continue;
            var p = Spot(trip, f.At) + new Vector2(0, 30 + (f.Lane * 10) + (MathF.Sin(t + f.Beat) * 2.6f));
            if (f == game.Target && game.Phase == FishingPhase.Waiting)
                p.Y -= 12 * Math.Clamp(game.Clock * 0.7f, 0, 1);
            v.Soft(p.X, p.Y, 24 * f.Size, 11 * f.Size, Vg.Col(10, 30, 70), 0.2f * f.Seen);
            FishingView.Shade(v, p, f.Size * 0.94f, f.Right, f.Seen * 1.2f, t + f.Beat, 1);
            if (f.Fish.Rarity >= FishRarity.Rare && (f.Fish.Rarity == FishRarity.Legend || game.Gear.Rod.Senses))
            {
                var k = MathF.Max(0, MathF.Sin((t * 2.2f) + f.Beat));
                v.Star(p.X, p.Y - 5, 2 + (3 * k), f.Fish.Rarity == FishRarity.Legend ? Vg.Col(255, 236, 150, (int)(230 * k)) : Vg.Col(170, 226, 255, (int)(200 * k)), t);
            }
        }
    }

    // ---------------- La barca y su tripulación ----------------

    private static void Wake(Vg v, float x, SeaTrip trip, float t, bool moving)
    {
        // El reflejo del casco y la estela.
        v.Soft(x, SeaTrip.Water + 26, 82, 15, Vg.Col(10, 32, 66), 0.34f);
        if (!moving)
            return;
        for (var i = 0; i < 9; i++)
        {
            var k = ((t * 1.3f) + (i * 0.11f)) % 1;
            v.Ellipse(x - 74 - (k * 90), SeaTrip.Water + 3 + (i % 3 * 3), 7 + (k * 12), 2.4f - k, Vg.Col(255, 255, 255, (int)(200 * (1 - k))));
        }

        for (var i = 0; i < 6; i++)
        {
            var k = ((t * 2) + (i * 0.17f)) % 1;
            v.Circle(x + 84 + (k * 16), SeaTrip.Water - (MathF.Sin(k * MathF.PI) * 13), 2.6f * (1 - k), Vg.Col(255, 255, 255, 230));
        }
    }

    /// <summary>El moogle en su sitio con lo que lleve en la mano. Devuelve la mano y la punta de la caña, en medidas de la barca.</summary>
    private Vector2 Crew(Vg bv, SeaTrip trip, MogLook look, string rod, int harpoon, float t, out Vector2 tip)
    {
        look = look with { Busy = true };
        if (look.Stage == Stage.Egg)
            look = look with { Stage = Stage.Baby };
        var pose = MogPose.Neutral;
        pose.Bob = MathF.Sin(t * 2.2f) * 1.1f;
        pose.LookX = 0.8f;
        pose.ArmR = 20;
        pose.Eyes = t % 4.3f < 0.14f ? Eyes.Closed : Eyes.Open;
        var (bend, lift) = (0f, 0f);
        var game = trip.Rod;
        var reeling = false;
        if (trip.Brace > 0)
        {
            pose.Dip = 9;
            pose.Eyes = Eyes.Closed;
            pose.Mouth = Mouth.Flat;
            pose.Sway = MathF.Sin(t * 24) * 0.5f;
        }
        else if (trip.Shake > 0.4f)
        {
            pose.Eyes = Eyes.Wide;
            pose.Mouth = Mouth.Frown;
            pose.Tilt = MathF.Sin(t * 26) * 0.16f;
        }
        else if (cheer > 0)
        {
            pose.Eyes = Eyes.Happy;
            pose.Mouth = Mouth.Open;
            pose.Jump = MathF.Abs(MathF.Sin(t * 7)) * 9;
        }
        else if (trip.Phase is TripPhase.Parley or TripPhase.Battle || trip.Giant is { Mood: BeastMood.Aim or BeastMood.Charge })
        {
            pose.Eyes = Eyes.Wide;
            pose.Mouth = trip.Phase == TripPhase.Battle ? Mouth.Flat : Mouth.Open;
        }
        else if (trip.Phase == TripPhase.Returning && trip.Hurt)
        {
            pose.Eyes = Eyes.Sad;
            pose.Mouth = Mouth.Frown;
        }
        else if (trip.Storm > 0.6f)
        {
            pose.Mouth = Mouth.Flat;
        }

        if (game != null)
        {
            switch (game.Phase)
            {
                case FishingPhase.Power:
                    lift = -game.Power * 0.9f;
                    pose.Tilt = -game.Power * 0.09f;
                    pose.ArmR = 20 + (game.Power * 16);
                    break;
                case FishingPhase.Flying:
                    lift = Math.Max(0, 0.45f - (game.Clock * 1.2f));
                    pose.Tilt = 0.08f;
                    pose.Mouth = Mouth.Open;
                    break;
                case FishingPhase.Bite:
                    pose.Eyes = Eyes.Wide;
                    pose.Mouth = Mouth.Open;
                    pose.Jump = MathF.Abs(MathF.Sin(t * 11)) * 5;
                    bend = 0.35f;
                    break;
                case FishingPhase.Fight:
                    reeling = game.Reeling;
                    pose.Tilt = reeling ? -0.11f : 0.03f;
                    pose.Eyes = game.Danger > 0.3f ? Eyes.Wide : game.InGold ? Eyes.Happy : Eyes.Open;
                    pose.Mouth = game.Danger > 0.3f ? Mouth.Frown : reeling ? Mouth.Flat : Mouth.Smile;
                    pose.ArmR = reeling ? 28 + (MathF.Sin(t * 13) * 5) : 20;
                    bend = 0.25f + (game.Tension * 0.75f);
                    break;
                case FishingPhase.Lost:
                    pose.Eyes = Eyes.Sad;
                    pose.Mouth = Mouth.Frown;
                    break;
            }
        }
        else if (trip.Spear && trip.Phase == TripPhase.Sea && trip.Brace <= 0)
        {
            // Echa el brazo atrás para apuntar y lo suelta al lanzar.
            pose.ArmR = trip.Bolt == null ? 30 - (trip.Reload * 8) : 12;
            pose.Tilt = trip.Bolt == null ? -0.06f : 0.1f * kick;
            pose.LookX = Math.Clamp(aim.X * 1.2f, -1, 1);
        }

        MogPainter.Draw(bv.At(BoatPainter.Seat, 0, MogScale), look, pose, t);
        var hands = MogPainter.HandsAt(look, pose);
        var hand = BoatPainter.Seat + (hands.Right * MogScale);
        var (sin, cos) = MathF.SinCos(-0.72f + (lift * 0.7f));
        tip = hand + (new Vector2(cos, sin) * 58) + new Vector2(bend * 9, bend * 21);
        if (trip.Phase == TripPhase.Battle)
        {
            // Contra los piratas, el remo.
            Oar(bv.At(hand, MathF.Atan2(aim.Y, aim.X) - trip.Tilt + (MathF.Sin(t * 3) * 0.06f) + (trip.Swing > 0 ? (MathF.Sin(trip.Swing * MathF.PI * 1.5f) * -0.95f) : 0)));
            TacklePainter.Fist(bv, look, hand, hands.R * MogScale * 0.95f, t);
        }
        else if (trip.Spear)
        {
            if (trip.Bolt == null)
            {
                var along = MathF.Atan2(aim.Y, aim.X) - trip.Tilt;
                var pull = new Vector2(MathF.Cos(along), MathF.Sin(along)) * -(5 + (trip.Reload * 5));
                Harpoon(bv.At(hand + pull, along), harpoon, t);
            }

            TacklePainter.Fist(bv, look, hand, hands.R * MogScale * 0.95f, t);
        }
        else if (trip.Phase is TripPhase.Sea or TripPhase.Leaving && trip.Brace <= 0)
        {
            TacklePainter.Rod(bv, rod, hand, new Vector2(cos, sin), tip, reeling ? t * 16 : 0.6f, t);
            TacklePainter.Fist(bv, look, hand, hands.R * MogScale * 0.95f, t);
        }

        return hand;
    }

    private static void Oar(Vg v)
    {
        var wood = Vg.Col(214, 164, 104);
        var line = Vg.Col(84, 52, 40);
        v.Line(-16, 0, 30, 0, line, 5.4f);
        v.Line(-16, 0, 30, 0, wood, 3.4f);
        v.Line(-15, -0.9f, 29, -0.9f, Vg.Lighten(wood, 0.4f), 1);
        v.Fan(new Vector2(39, 0), Craft.Soft(new(27, -2), new(34, -6), new(48, -5.4f), new(52, 0), new(48, 5.4f), new(34, 6), new(27, 2)), Vg.Darken(wood, 0.08f), line, 1.6f);
        v.Line(31, 0, 49, 0, Vg.Darken(wood, 0.3f), 1.1f);
        v.Curve(35, -3.6f, 42, -4.2f, 48, -3, Vg.Lighten(wood, 0.5f), 1.1f);
        foreach (var x in new[] { 24f, 27f })
            v.Line(x, -2.8f, x, 2.8f, Vg.Col(222, 78, 78), 1.8f);
    }

    /// <summary>El arpón, con la punta hacia la derecha; el origen, por donde se agarra. Cada mejora le cambia la punta.</summary>
    internal static void Harpoon(Vg v, int level, float t)
    {
        var line = Vg.Col(66, 46, 48);
        var wood = level >= 3 ? Vg.Col(120, 84, 160) : Vg.Col(196, 142, 90);
        var steel = level switch { 0 => Vg.Col(186, 196, 212), 1 => Vg.Col(206, 218, 234), 2 => Vg.Col(250, 206, 104), _ => Vg.Col(150, 226, 250) };
        v.Line(-24, 0, 24, 0, line, 5);
        v.Line(-24, 0, 24, 0, wood, 3);
        v.Line(-23, -0.8f, 23, -0.8f, Vg.Lighten(wood, 0.45f), 0.9f);
        for (var i = 0; i < 4; i++)
            v.Line(-6 + (i * 3.4f), -2.2f, -4.4f + (i * 3.4f), 2.2f, Vg.Col(240, 226, 196), 1.4f);
        v.Circle(-25, 0, 3, 0, line, 2.8f);
        v.Circle(-25, 0, 3, 0, Vg.Darken(steel, 0.15f), 1.4f);

        // Punta con dos lengüetas.
        if (level >= 3)
            v.Soft(32, 0, 15, 12, steel, 0.45f + (0.15f * MathF.Sin(t * 5)));
        v.Poly(new Vector2[] { new(22, -2.6f), new(28, -2.2f), new(24.6f, -7.6f), new(33, -4), new(43, 0), new(33, 4), new(24.6f, 7.6f), new(28, 2.2f), new(22, 2.6f) }, steel, line, 1.5f);
        v.Poly(new Vector2[] { new(28, -1.6f), new(26.4f, -5.8f), new(33, -3), new(41, -0.2f), new(28, -0.2f) }, Vg.Lighten(steel, 0.6f));
        v.Line(23, 0, 38, 0, Vg.Darken(steel, 0.3f), 0.9f);
    }

    private static void Cracks(Vg v, SeaTrip trip, float t)
    {
        // Parches y grietas según lo tocada que esté.
        var hurt = 1 - (trip.Hull / (float)trip.MaxHull);
        var spots = new[] { new Vector2(-34, 2), new(30, 3), new(-4, 5), new(54, -4) };
        for (var i = 0; i < Math.Min(spots.Length, trip.MaxHull - trip.Hull); i++)
        {
            var p = spots[i];
            var dark = Vg.Col(44, 26, 34);
            v.Line(p.X - 7, p.Y - 5, p.X - 1, p.Y, dark, 2.2f);
            v.Line(p.X - 1, p.Y, p.X - 3, p.Y + 4, dark, 1.8f);
            v.Line(p.X - 1, p.Y, p.X + 6, p.Y + 2, dark, 1.8f);
            v.Line(p.X + 6, p.Y + 2, p.X + 9, p.Y - 2, dark, 1.4f);
        }

        if (hurt < 0.6f)
            return;
        for (var i = 0; i < 4; i++)
        {
            var k = ((t * 0.9f) + (i * 0.25f)) % 1;
            v.Soft(-20 + (MathF.Sin((k * 5) + i) * 5), -24 - (k * 36), 6 + (k * 8), 6 + (k * 7), Vg.Col(120, 120, 134), 0.4f * (1 - k));
        }
    }

    private static void Shield(Vg v, SeaTrip trip, float x, float t)
    {
        var k = Math.Clamp(trip.Brace / SeaTrip.BraceTime, 0, 1);
        for (var i = 0; i < 2; i++)
            v.Arc(x, trip.Boat.Y - 14, 92 + (i * 6), 62 + (i * 5), -2.8f, -0.34f, Vg.Col(170, 240, 220, (int)((150 - (i * 60)) * k)), 3 - i);
        for (var i = 0; i < 6; i++)
        {
            var a = -2.7f + (i * 0.46f);
            v.Star(x + (MathF.Cos(a) * 92), trip.Boat.Y - 14 + (MathF.Sin(a) * 62), 2.6f + MathF.Sin((t * 9) + i), Vg.Col(255, 255, 255, (int)(220 * k)), t);
        }
    }

    private static void Wave(Vg v, SeaTrip trip, float t)
    {
        if (trip.WaveIn > 0)
        {
            var k = 1 - (trip.WaveIn / SeaTrip.WaveWarn);
            var x = trip.Width + 150 - (k * (trip.Width + 90 - trip.Boat.X));
            ScenePainter.GreatWave(v.At(new Vector2(x, SeaTrip.Water + 12)), 40 + (k * 62), t);
        }
        else if (trip.WaveHit > 0)
        {
            var k = 1 - trip.WaveHit;
            ScenePainter.GreatWave(v.At(new Vector2(trip.Boat.X + 60 - (k * (trip.Boat.X + 190)), SeaTrip.Water + 12)), 102 * (1 - (k * 0.45f)), t);
        }
    }

    // ---------------- El arpón ----------------

    private void Spear(Vg v, SeaTrip trip, Vector2 hand, int level, float t)
    {
        if (trip.Bolt is { } p)
        {
            // La cuerda, floja al ir y tirante al volver.
            var mid = ((hand + p) / 2) + new Vector2(0, trip.BoltBack ? 3 : 15);
            v.Curve(hand.X, hand.Y, mid.X, mid.Y, p.X, p.Y, Vg.Col(84, 58, 46), 2.6f);
            v.Curve(hand.X, hand.Y, mid.X, mid.Y, p.X, p.Y, Vg.Col(246, 224, 176), 1.4f);
            var go = trip.BoltBack ? p - hand : trip.BoltSpeed;
            Harpoon(v.At(p - (Vector2.Normalize(go) * 30), MathF.Atan2(go.Y, go.X), 0.9f), level, t);
            if (p.Y > SeaTrip.Water)
            {
                for (var i = 0; i < 5; i++)
                    v.Circle(p.X - (Vector2.Normalize(go).X * i * 8) + (MathF.Sin((t * 9) + i) * 3), p.Y - (Vector2.Normalize(go).Y * i * 8) - 3, 1.2f + (i * 0.4f), Vg.Col(255, 255, 255, 60), Vg.Col(255, 255, 255, 190), 0.7f);
            }

            return;
        }

        if (trip.Brace > 0 || trip.Full || trip.Weary)
            return;

        // Por dónde va a ir, a puntitos (cae un poco).
        var ready = trip.Reload <= 0;
        var at = trip.Muzzle;
        var pace = aim * 390;
        var col = ready ? Vg.Col(255, 244, 190) : Vg.Col(200, 206, 220);
        for (var i = 0; i < 46; i++)
        {
            const float step = 1 / 60f;
            var wet = at.Y > SeaTrip.Water;
            pace += new Vector2(0, (wet ? 34 : 60) * step);
            at += pace * step * (wet ? 0.86f : 1);
            if (i > 7 && i % 3 == 0)
                v.Circle(at.X, at.Y, 1.9f - (i * 0.018f), Vg.WithAlpha(col, 0.85f - (i * 0.012f)));
        }

        v.Circle(at.X, at.Y, 7, 0, Vg.WithAlpha(col, 0.9f), 1.8f);
        v.Line(at.X - 11, at.Y, at.X - 4, at.Y, col, 1.5f);
        v.Line(at.X + 4, at.Y, at.X + 11, at.Y, col, 1.5f);
        v.Line(at.X, at.Y - 11, at.X, at.Y - 4, col, 1.5f);
        v.Line(at.X, at.Y + 4, at.X, at.Y + 11, col, 1.5f);
        if (!ready)
            v.Arc(at.X, at.Y, 14, 14, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * (1 - (trip.Reload / trip.ReloadTime))), Vg.Col(255, 210, 110), 2.4f);
    }

    // ---------------- El hilo de la caña ----------------

    private static void Line(Vg v, SeaTrip trip, Fishing game, Vector2 tip, float t)
    {
        var line = Vg.Col(245, 248, 255, 225);
        switch (game.Phase)
        {
            case FishingPhase.Power:
            {
                var p = Spot(trip, game.Power);
                var near = game.Shadows.Min(f => MathF.Abs(f.At - game.Power)) < 0.07f;
                var col = near ? Vg.Col(255, 220, 90) : Vg.Col(255, 255, 255);
                for (var i = 1; i < 12; i++)
                {
                    var q = Vector2.Lerp(tip, p, i / 12f) - new Vector2(0, MathF.Sin(i / 12f * MathF.PI) * (22 + (game.Power * 34)));
                    v.Circle(q.X, q.Y, 1.7f, Vg.WithAlpha(col, 0.8f));
                }

                v.Ellipse(p.X, p.Y, 14 + MathF.Sin(t * 9), 4.6f, 0, col, 2);
                v.Ellipse(p.X, p.Y, 6, 2, Vg.WithAlpha(col, 0.8f));
                break;
            }

            case FishingPhase.Flying:
            {
                var k = Math.Clamp(game.Clock / 0.65f, 0, 1);
                var p = Vector2.Lerp(tip, Spot(trip, game.Power), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * (22 + (game.Power * 34)));
                v.Curve(tip.X, tip.Y, (tip.X + p.X) / 2, Math.Min(tip.Y, p.Y) - 6, p.X, p.Y, line, 1.1f);
                FishingView.Bobber(v, p, 1, t * 9);
                break;
            }

            case FishingPhase.Waiting:
            case FishingPhase.Bite:
            {
                var bite = game.Phase == FishingPhase.Bite;
                var p = Spot(trip, game.Power);
                var dip = bite ? 6 + (MathF.Sin(t * 22) * 4) : (MathF.Sin(t * 3) * 1.4f) + (game.Nibble * MathF.Sin(t * 26) * 4);
                var ring = (t * (bite ? 1.8f : 0.6f)) % 1;
                v.Ellipse(p.X, p.Y + 1, 5 + (ring * (bite ? 26 : 14)), 1.4f + (ring * (bite ? 5 : 3)), 0, Vg.Col(255, 255, 255, (int)(200 * (1 - ring))), 1.4f);
                v.Curve(tip.X, tip.Y, (tip.X + p.X) / 2, Math.Max(tip.Y, p.Y) - (bite ? 24 : 6), p.X, p.Y + dip - 7, line, 1.1f);
                FishingView.Bobber(v, p + new Vector2(0, dip), 1, MathF.Sin(t * 2) * 0.12f);
                if (!bite)
                    break;
                FishingView.Shade(v, p + new Vector2(0, 22), game.Target!.Size, true, 1.2f, t, 2);
                var pop = 1 + (MathF.Sin(t * 16) * 0.12f);
                var q = p - new Vector2(0, 42);
                v.Circle(q.X, q.Y, 15 * pop, Vg.Col(255, 92, 82), Vg.Col(255, 255, 255), 2.4f);
                v.Rect(q.X - 2.6f, q.Y - (9 * pop), q.X + 2.6f, q.Y + 2, Vg.Col(255, 255, 255));
                v.Circle(q.X, q.Y + 7, 2.7f, Vg.Col(255, 255, 255));
                v.Arc(q.X, q.Y, 19.5f, 19.5f, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * Math.Clamp(1 - (game.Clock / game.BiteWindow), 0, 1)), Vg.Col(255, 230, 110), 3);
                break;
            }

            case FishingPhase.Fight:
            {
                var fish = game.Target!;
                var p = Spot(trip, FishingView.FightAt(game)) + new Vector2(MathF.Sin(t * 2.6f) * 9, 0);
                var deep = p + new Vector2(0, 26 + (MathF.Sin(t * 1.7f) * 8));
                if (game.Leap > 0)
                {
                    var up = MathF.Sin(game.Leap * MathF.PI);
                    var q = p - new Vector2(0, up * 50);
                    v.Ellipse(p.X, p.Y + 2, 16 * (1.2f - (up * 0.5f)), 3, 0, Vg.Col(255, 255, 255, 190), 1.6f);
                    v.Line(tip.X, tip.Y, q.X, q.Y, line, 1.2f);
                    FishPainter.Draw(v.At(q, -1.1f + (game.Leap * 2.2f), fish.Size * 0.8f), fish.Fish, t, 2);
                    break;
                }

                // Aquí abajo sí se le ve bien.
                var e = v.At(deep, (MathF.Sin(t * 3.1f) * 0.3f) - 0.3f, fish.Size * 0.8f);
                e.Stretch = new Vector2(MathF.Cos(t * 2.6f) > 0 ? 1 : -1, 1);
                FishPainter.Draw(e, fish.Fish, t, 2.4f);
                for (var i = 0; i < 3; i++)
                {
                    var ring = ((t * 1.7f) + (i * 0.33f)) % 1;
                    v.Ellipse(p.X, p.Y + 1, 4 + (ring * 20), 1.2f + (ring * 4), 0, Vg.Col(255, 255, 255, (int)(200 * (1 - ring))), 1.4f);
                }

                var shake = game.Danger * MathF.Sin(t * 60) * 2.4f;
                var hot = Vg.Mix(line, Vg.Col(255, 90, 70), game.Danger);
                v.Curve(tip.X, tip.Y, ((tip.X + deep.X) / 2) + shake, ((tip.Y + deep.Y) / 2) + ((1 - game.Tension) * 26) + shake, deep.X, deep.Y - 3, hot, 1.2f + game.Danger);
                break;
            }

            case FishingPhase.Landed when game.Clock < 0.7f:
            {
                var k = game.Clock / 0.7f;
                var p = Vector2.Lerp(Spot(trip, 0), trip.Boat + new Vector2(-6, -16), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 62);
                v.Line(tip.X, tip.Y, p.X, p.Y, line, 1.1f);
                FishPainter.Draw(v.At(p, -1.2f + (k * 2.4f), game.Target!.Size * 0.9f), game.Fish!, t, 2);
                break;
            }

            case FishingPhase.Lost when game.Loss == FishingLoss.Snapped:
                v.Curve(tip.X, tip.Y, tip.X + 9, tip.Y + 12, tip.X + 5 + (MathF.Sin(t * 4) * 5), tip.Y + 26, line, 1.1f);
                break;
            default:
            {
                var sway = MathF.Sin(t * 2) * 3;
                v.Line(tip.X, tip.Y, tip.X + sway, tip.Y + 18, line, 1.1f);
                FishingView.Bobber(v, new Vector2(tip.X + sway, tip.Y + 24), 0.8f, sway * 0.03f);
                break;
            }
        }
    }

    // ---------------- Los piratas ----------------

    private static void Pirates(Vg v, SeaTrip trip, float t)
    {
        var p = trip.Ship;
        v.Soft(p.X, SeaTrip.Water + 26, 92, 16, Vg.Col(10, 32, 66), 0.34f);
        var e = v.At(p, (MathF.Sin(t * 1.3f) * 0.025f * (1 + trip.Storm)) + (trip.ShipFlash * MathF.Sin(t * 40) * 0.03f));
        if (trip.ShipLeaving)
            e.Stretch = new Vector2(-1, 1);
        BoatPainter.PirateShip(e, t, trip.MaxMorale > 0 ? 1 - (trip.Morale / (float)trip.MaxMorale) : 0, trip.ShipFlash, trip.Phase != TripPhase.Battle || trip.Act < RaidAct.Duel, trip.Phase == TripPhase.Battle ? trip.GunFlash : null, trip.Volley > 0 ? Math.Clamp((SeaTrip.VolleyWarn - trip.Volley) * 2, 0, 1) : 0);
        if (trip.Phase == TripPhase.Battle && trip.Stun > 0)
            Stars(v, p + new Vector2(0, -96), 40, t);
    }

    private static void Raid(Vg v, Raider r, Vector2 mouse, float t)
    {
        if (RaidExtra(v, r, mouse, t))
            return;
        var mine = !r.Back || r.Loot != null;
        var near = mine && Vector2.Distance(r.At, mouse) < 29;
        if (mine)
            v.Circle(r.At.X, r.At.Y, near ? 21 : 18 + (MathF.Sin(t * 6) * 1.4f), Vg.Col(255, 255, 255, near ? 60 : 22), near ? Vg.Col(255, 226, 110) : Vg.Col(255, 255, 255, 120), near ? 2.6f : 1.4f);
        if (r is { Kind: "ball", Back: false })
            BallRing(v, r, t);
        switch (r.Kind)
        {
            case "ball":
                // La estela, la bala y la mecha.
                for (var i = 1; i < 6; i++)
                {
                    var k = Math.Max(0, r.K - (i * 0.035f));
                    var q = Vector2.Lerp(r.From, r.To, k) - new Vector2(0, MathF.Sin(MathF.Min(1, k) * MathF.PI) * r.Arc);
                    v.Soft(q.X, q.Y, 7 - i, 7 - i, r.Back ? Vg.Col(255, 236, 160) : Vg.Col(214, 218, 230), 0.5f - (i * 0.08f));
                }

                GardenPainter.Berry(v, r.At.X, r.At.Y, 9.4f, Vg.Col(66, 70, 92));
                var (sn, cs) = MathF.SinCos(r.Spin);
                v.Line(r.At.X + (cs * 8), r.At.Y + (sn * 8), r.At.X + (cs * 13), r.At.Y + (sn * 13), Vg.Col(226, 200, 150), 2);
                v.Star(r.At.X + (cs * 14), r.At.Y + (sn * 14), 4.4f + MathF.Sin(t * 30), Vg.Col(255, 190, 70), t * 9);
                v.Circle(r.At.X + (cs * 14), r.At.Y + (sn * 14), 1.6f, Vg.Col(255, 250, 210));
                break;
            case "nuts":
            {
                var e = v.At(r.At, MathF.Sin(r.Spin) * 0.3f);
                var sack = Vg.Col(222, 184, 126);
                e.Fan(new Vector2(0, 2), Craft.Soft(new(-9, 9), new(-11, 1), new(-5, -7), new(5, -7), new(11, 1), new(9, 9), new(0, 11)), sack, Craft.L, 1.6f);
                e.Soft(-3, 1, 5, 7, Vg.Lighten(sack, 0.5f), 0.8f);
                e.Fan(new Vector2(0, -10), Craft.Soft(new(-4, -7), new(-7, -13), new(0, -11), new(7, -13), new(4, -7)), Vg.Darken(sack, 0.08f), Craft.L, 1.4f);
                e.Line(-5, -7, 5, -7, Vg.Col(222, 78, 78), 2.4f);
                ItemPainter.Icon(e.At(new Vector2(0, 3), 0, 0.3f), "nut", t);
                break;
            }

            default:
            {
                var e = v.At(r.At, 0, 1.05f);
                if (!r.Back)
                    e.Stretch = new Vector2(-1, 1);
                BoatPainter.Gull(e, t, true, true);
                if (r.Loot != null)
                    FishPainter.Draw(v.At(r.At + new Vector2(4, 13), 0.4f + (MathF.Sin(t * 9) * 0.2f), 0.5f), r.Loot.Fish, t, 2);
                break;
            }
        }
    }
}
