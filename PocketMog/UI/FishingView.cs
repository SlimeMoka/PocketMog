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
/// Dibuja la pesca encima de una zona del lago: el moogle con su caña, las sombras de los peces, el hilo, la barra de tensión,
/// las salpicaduras y la ficha de lo que se pesca. La usan el Lago Moguri y la pesca de la pestaña Juegos.
/// </summary>
public sealed class FishingView
{
    private readonly List<Drop> drops = new();
    private readonly Random rng = new();
    private float cheer;

    /// <summary>Una gota de agua que salta.</summary>
    private record struct Drop(Vector2 Pos, Vector2 Vel, float Life);

    /// <summary>Lo pescado, para enseñar su ficha.</summary>
    public FishCatch? Caught { get; set; }

    /// <summary>Línea de abajo de la ficha (qué hacer ahora o los puntos que da).</summary>
    public string? CardFoot { get; set; }

    public void Reset()
    {
        drops.Clear();
        Caught = null;
        CardFoot = null;
        cheer = 0;
    }

    /// <summary>Dónde cae el corcho en la escena según lo lejos que se lance (en unidades de la escena).</summary>
    private static Vector2 Spot(float at, float lane, float w)
        => new(ScenePainter.LakePierEnd + 34 + (at * (w - ScenePainter.LakePierEnd - 98)), 262 - (at * 92) + (lane * 13));

    /// <summary>La caña que se ve cuando no está pescando.</summary>
    public RodDef RodShown { get; set; } = TackleCatalog.Reed;

    /// <summary>Todo: zona, sombras, moogle, hilo y carteles. <paramref name="game"/> null: solo el paisaje con el moogle en la orilla.</summary>
    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, string zone, LakeNow now, Fishing? game, MogLook look, MogPose idle, Sounds sounds, float t, float dt)
    {
        var max = min + size;
        var s = size.Y / 330f;
        var w = size.X / s;
        var v = new Vg(dl, min, s);
        ScenePainter.Lake(dl, min, max, zone, t, now);

        if (game != null)
        {
            Listen(game, sounds, w);
            foreach (var shadow in game.Shadows)
            {
                // El que pelea se dibuja aparte.
                if (shadow != game.Target || game.Phase is FishingPhase.Ready or FishingPhase.Power or FishingPhase.Flying or FishingPhase.Waiting)
                    Shadow(v, shadow, w, t, game.Gear.Rod.Senses);
            }

            if (game.Phase == FishingPhase.Power)
                Aim(v, game, w, t);
        }

        var tip = Angler(dl, min, s, game, look, idle, t);
        if (game != null)
            Tackle(v, game, tip, w, t);
        Drops(v, dt);
        ScenePainter.LakeFront(dl, min, max, zone, t, now);

        if (game?.Phase == FishingPhase.Fight)
            Gauge(v, game, w, t);
        cheer = Math.Max(0, cheer - dt);
    }

    /// <summary>Consejo de cada momento, para que se sepa qué hay que hacer.</summary>
    public static string Hint(Fishing game) => game.Phase switch
    {
        FishingPhase.Ready => Loc.T("fishing.ready"),
        FishingPhase.Power => Loc.T("fishing.power"),
        FishingPhase.Flying => Loc.T("fishing.fly"),
        FishingPhase.Waiting => Loc.T(game.GoodCast && game.Clock < 1.2f ? "fishing.good_cast" : "fishing.wait"),
        FishingPhase.Bite => Loc.T("fishing.bite"),
        FishingPhase.Fight => Loc.T(game.SavedFor < 1.8f ? "fishing.saved" : game.Clock < 1.1f && game.Perfect ? "fishing.perfect" : game.Danger > 0.25f ? "fishing.tight" : game.Loose > 0.25f ? "fishing.loose" : game.InGold ? "fishing.gold" : "fishing.fight"),
        FishingPhase.Lost => Loc.T("fishing.lost." + game.Loss.ToString().ToLowerInvariant()),
        _ => string.Empty,
    };

    // ---------------- Lo que pasa ----------------

    private void Listen(Fishing game, Sounds sounds, float w)
    {
        while (game.Cues.TryDequeue(out var cue))
        {
            var at = Spot(game.Phase == FishingPhase.Fight ? FightAt(game) : game.Power, 0, w);
            switch (cue)
            {
                case FishingCue.Cast:
                    sounds.Play(SoundCue.Play);
                    break;
                case FishingCue.Plop:
                    Burst(at, 8, 70);
                    sounds.Play(SoundCue.Clean);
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
                    Burst(at, 10, 90);
                    sounds.Play(SoundCue.Coin);
                    break;
                case FishingCue.Perfect:
                    Burst(at, 18, 120);
                    sounds.Play(SoundCue.Win);
                    break;
                case FishingCue.Jump:
                    Burst(at, 12, 110);
                    sounds.Play(SoundCue.Clean);
                    break;
                case FishingCue.Save:
                    Burst(at, 26, 150);
                    sounds.Play(SoundCue.Celebrate);
                    break;
                case FishingCue.Land:
                    Burst(Spot(0, 0, w), 22, 130);
                    cheer = 2.4f;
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

    private void Burst(Vector2 at, int n, float force)
    {
        for (var i = 0; i < n && drops.Count < 80; i++)
        {
            var a = -MathF.PI * (0.15f + ((float)rng.NextDouble() * 0.7f));
            var f = force * (0.5f + ((float)rng.NextDouble() * 0.7f));
            drops.Add(new Drop(at, new Vector2(MathF.Cos(a) * f * 0.6f, MathF.Sin(a) * f), 0.5f + ((float)rng.NextDouble() * 0.4f)));
        }
    }

    private void Drops(Vg v, float dt)
    {
        for (var i = drops.Count - 1; i >= 0; i--)
        {
            var d = drops[i];
            d.Pos += d.Vel * dt;
            d.Vel += new Vector2(0, 260 * dt);
            d.Life -= dt;
            if (d.Life <= 0)
            {
                drops.RemoveAt(i);
                continue;
            }

            drops[i] = d;
            v.Circle(d.Pos.X, d.Pos.Y, 1 + (d.Life * 2), Vg.Col(235, 248, 255, (int)(Math.Min(1, d.Life * 2.4f) * 230)));
        }
    }

    // ---------------- Bajo el agua ----------------

    private static void Shadow(Vg v, FishShadow f, float w, float t, bool senses)
    {
        var p = Spot(f.At, f.Lane, w);
        Shade(v, p, f.Size * (1.1f - (f.At * 0.35f)), f.Right, f.Seen, t + f.Beat, 1);
        // A los legendarios les brilla algo.
        if (f.Fish.Rarity == FishRarity.Legend)
        {
            var k = MathF.Max(0, MathF.Sin((t * 2.2f) + f.Beat));
            v.Star(p.X, p.Y - 4, 2 + (3 * k), Vg.Col(255, 236, 150, (int)(220 * k)), t);
        }
        else if (senses && f.Fish.Rarity == FishRarity.Rare)
        {
            // Con la caña del capitán también se notan los raros.
            var k = 0.5f + (0.5f * MathF.Sin((t * 2.6f) + f.Beat));
            v.Star(p.X, p.Y - 4, 2 + (2.4f * k), Vg.Col(170, 226, 255, 90 + (int)(150 * k)), t);
        }
    }

    internal static void Shade(Vg v, Vector2 p, float size, bool right, float seen, float t, float swim)
    {
        var col = Vg.Col(8, 22, 52, (int)(110 * seen));
        var dir = right ? 1 : -1;
        var wag = MathF.Sin(t * 5 * swim) * 2.4f * size;
        v.Ellipse(p.X, p.Y, 14 * size, 4.6f * size, col);
        v.Ellipse(p.X + (dir * 3 * size), p.Y, 9 * size, 5.4f * size, col);
        v.Tri(p.X - (dir * 11 * size), p.Y, p.X - (dir * 20 * size), p.Y - (4.4f * size) + wag, p.X - (dir * 20 * size), p.Y + (4.4f * size) + wag, col);
    }

    /// <summary>Diana en el agua donde va a caer el corcho.</summary>
    private static void Aim(Vg v, Fishing game, float w, float t)
    {
        var p = Spot(game.Power, 0, w);
        var r = 15 - (game.Power * 5) + (MathF.Sin(t * 9) * 1.2f);
        var near = game.Shadows.Min(x => MathF.Abs(x.At - game.Power)) < 0.07f;
        var col = near ? Vg.Col(255, 220, 90) : Vg.Col(255, 255, 255);
        v.Ellipse(p.X, p.Y, r, r * 0.4f, 0, col, 2);
        v.Ellipse(p.X, p.Y, r * 0.45f, r * 0.18f, Vg.WithAlpha(col, 0.7f));

        // Recorrido del lanzamiento, a puntitos.
        var from = new Vector2(ScenePainter.LakePierEnd + 6, 176);
        for (var i = 1; i < 12; i++)
        {
            var k = i / 12f;
            var q = Vector2.Lerp(from, p, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * (30 + (game.Power * 46)));
            v.Circle(q.X, q.Y, 1.7f, Vg.WithAlpha(col, 0.75f));
        }
    }

    // ---------------- Moogle, caña e hilo ----------------

    private Vector2 Angler(ImDrawListPtr dl, Vector2 min, float s, Fishing? game, MogLook look, MogPose idle, float t)
    {
        var foot = new Vector2(66, ScenePainter.LakePier - 3);
        var pose = game == null ? idle : MogPose.Neutral;
        var bend = 0f;
        var lift = 0f;
        if (game != null)
        {
            pose.Bob = MathF.Sin(t * 2.2f) * 1.1f;
            pose.LookX = 0.8f;
            pose.ArmR = 20;
            switch (game.Phase)
            {
                case FishingPhase.Power:
                    lift = -game.Power * 0.9f;
                    pose.Tilt = -game.Power * 0.09f;
                    pose.ArmR = 20 + (game.Power * 16);
                    pose.Mouth = Mouth.Flat;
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
                    pose.Tilt = game.Reeling ? -0.11f : 0.03f;
                    pose.Sway = MathF.Sin(t * 14) * (0.4f + (game.Danger * 2));
                    pose.Eyes = game.Danger > 0.3f ? Eyes.Wide : game.InGold ? Eyes.Happy : Eyes.Open;
                    pose.Mouth = game.Danger > 0.3f ? Mouth.Frown : game.Reeling ? Mouth.Flat : Mouth.Smile;
                    pose.ArmR = game.Reeling ? 28 + (MathF.Sin(t * 13) * 5) : 20;
                    bend = 0.25f + (game.Tension * 0.75f);
                    break;
                case FishingPhase.Landed:
                    pose.Eyes = Eyes.Happy;
                    pose.Mouth = Mouth.Open;
                    pose.Jump = cheer > 0 ? MathF.Abs(MathF.Sin(t * 7)) * 9 : 0;
                    break;
                case FishingPhase.Lost:
                    pose.Eyes = Eyes.Sad;
                    pose.Mouth = Mouth.Frown;
                    break;
            }
        }

        look = look with { Busy = true };
        var feet = min + (foot * s);
        MogPainter.Draw(new Vg(dl, feet, s * 0.78f), look, pose, t);

        // La caña sale de la mano y se dobla con la tensión.
        var v = new Vg(dl, min, s);
        var hands = MogPainter.HandsAt(look, pose);
        var hand = foot + (hands.Right * 0.78f);
        var angle = -0.72f + (lift * 0.7f);
        var (sin, cos) = MathF.SinCos(angle);
        var along = new Vector2(cos, sin);
        var tip = hand + (along * 88) + new Vector2(bend * 12, bend * 30);
        TacklePainter.Rod(v, (game?.Gear.Rod ?? RodShown).Id, hand, along, tip, game is { Phase: FishingPhase.Fight, Reeling: true } ? t * 16 : 0.6f, t);
        TacklePainter.Fist(v, look, hand, hands.R * 0.9f, t);
        return tip;
    }

    internal static float FightAt(Fishing game) => Math.Max(0, game.Power * (1 - game.Progress));

    private static void Tackle(Vg v, Fishing game, Vector2 tip, float w, float t)
    {
        var line = Vg.Col(245, 248, 255, 215);
        switch (game.Phase)
        {
            case FishingPhase.Flying:
            {
                var k = Math.Clamp(game.Clock / 0.65f, 0, 1);
                var p = Vector2.Lerp(tip, Spot(game.Power, 0, w), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * (30 + (game.Power * 46)));
                v.Curve(tip.X, tip.Y, (tip.X + p.X) / 2, Math.Min(tip.Y, p.Y) - 6, p.X, p.Y, line, 1.1f);
                Bobber(v, p, 1, t * 9);
                break;
            }

            case FishingPhase.Waiting:
            case FishingPhase.Bite:
            {
                var bite = game.Phase == FishingPhase.Bite;
                var p = Spot(game.Power, 0, w);
                var dip = bite ? 6 + (MathF.Sin(t * 22) * 4) : (MathF.Sin(t * 3) * 1.4f) + (game.Nibble * MathF.Sin(t * 26) * 4);
                var ring = (t * (bite ? 1.8f : 0.6f)) % 1;
                v.Ellipse(p.X, p.Y + 2, 5 + (ring * (bite ? 26 : 14)), 2 + (ring * (bite ? 9 : 5)), 0, Vg.Col(255, 255, 255, (int)(190 * (1 - ring))), 1.4f);
                v.Curve(tip.X, tip.Y, (tip.X + p.X) / 2, Math.Max(tip.Y, p.Y) - (bite ? 26 : 6), p.X, p.Y + dip - 7, line, 1.1f);
                Bobber(v, p + new Vector2(0, dip), 1, MathF.Sin(t * 2) * 0.12f);
                if (bite)
                {
                    var pop = 1 + (MathF.Sin(t * 16) * 0.12f);
                    var q = p - new Vector2(0, 42);
                    v.Circle(q.X, q.Y, 15 * pop, Vg.Col(255, 92, 82), Vg.Col(255, 255, 255), 2.4f);
                    v.Rect(q.X - 2.6f, q.Y - (9 * pop), q.X + 2.6f, q.Y + 2, Vg.Col(255, 255, 255));
                    v.Circle(q.X, q.Y + 7, 2.7f, Vg.Col(255, 255, 255));

                    // Cuánto queda para enganchar.
                    v.Arc(q.X, q.Y, 19.5f, 19.5f, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * Math.Clamp(1 - (game.Clock / game.BiteWindow), 0, 1)), Vg.Col(255, 230, 110), 3);
                }

                break;
            }

            case FishingPhase.Fight:
            {
                var fish = game.Target!;
                var at = FightAt(game);
                var p = Spot(at, MathF.Sin(t * 1.7f) * 0.7f, w) + new Vector2(MathF.Sin(t * 2.6f) * 9, 0);
                if (game.Leap > 0)
                {
                    // Salto: se ve de verdad qué pez es.
                    var up = MathF.Sin(game.Leap * MathF.PI);
                    var q = p - new Vector2(0, up * 58);
                    var e = v;
                    e.Origin = v.P(q);
                    e.Scale = v.Scale * fish.Size * 0.9f;
                    e.Rotation = -1.1f + (game.Leap * 2.2f);
                    v.Ellipse(p.X, p.Y + 3, 16 * (1.2f - (up * 0.5f)), 4, 0, Vg.Col(255, 255, 255, 170), 1.6f);
                    v.Line(tip.X, tip.Y, q.X, q.Y, line, 1.2f);
                    FishPainter.Draw(e, fish.Fish, t, 2);
                    break;
                }

                Shade(v, p + new Vector2(0, 6), fish.Size * 1.1f, MathF.Cos(t * 2.6f) > 0, 1, t, 2.4f);
                for (var i = 0; i < 3; i++)
                {
                    var ring = ((t * 1.7f) + (i * 0.33f)) % 1;
                    v.Ellipse(p.X, p.Y + 1, 4 + (ring * 20), 1.6f + (ring * 7), 0, Vg.Col(255, 255, 255, (int)(200 * (1 - ring))), 1.4f);
                }

                // El hilo tiembla y enrojece cuando está a punto de partirse.
                var shake = game.Danger * MathF.Sin(t * 60) * 2.4f;
                var sag = (1 - game.Tension) * 26;
                var hot = Vg.Mix(line, Vg.Col(255, 90, 70), game.Danger);
                v.Curve(tip.X, tip.Y, ((tip.X + p.X) / 2) + shake, ((tip.Y + p.Y) / 2) + sag + shake, p.X, p.Y, hot, 1.2f + game.Danger);
                break;
            }

            case FishingPhase.Landed when game.Clock < 0.7f:
            {
                var k = game.Clock / 0.7f;
                var p = Vector2.Lerp(Spot(0, 0, w), new Vector2(ScenePainter.LakePierEnd - 34, 170), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 74);
                var e = v;
                e.Origin = v.P(p);
                e.Scale = v.Scale * game.Target!.Size;
                e.Rotation = -1.2f + (k * 2.4f);
                v.Line(tip.X, tip.Y, p.X, p.Y, line, 1.1f);
                FishPainter.Draw(e, game.Fish!, t, 2);
                break;
            }

            case FishingPhase.Lost when game.Loss == FishingLoss.Snapped:
                v.Curve(tip.X, tip.Y, tip.X + 9, tip.Y + 12, tip.X + 5 + (MathF.Sin(t * 4) * 5), tip.Y + 26, line, 1.1f);
                break;
            default:
            {
                // Hilo recogido, con el corcho colgando de la punta.
                var sway = MathF.Sin(t * 2) * 3;
                v.Line(tip.X, tip.Y, tip.X + sway, tip.Y + 22, line, 1.1f);
                Bobber(v, new Vector2(tip.X + sway, tip.Y + 28), 0.9f, sway * 0.03f);
                break;
            }
        }
    }

    internal static void Bobber(Vg v, Vector2 p, float size, float rot)
    {
        var e = v;
        e.Origin = v.P(p);
        e.Scale = v.Scale * size;
        e.Rotation = rot;
        // Un pompón de corcho.
        e.Line(0, -9, 0, -4, Vg.Col(90, 60, 50), 1.6f);
        e.Circle(0, 0, 5.6f, Vg.Col(255, 252, 245), Vg.Col(90, 50, 50), 1);
        e.Fan(new Vector2(0, -1), new Vector2[] { new(-5.4f, 0), new(-4.6f, -3.2f), new(-2.4f, -5), new(0, -5.6f), new(2.4f, -5), new(4.6f, -3.2f), new(5.4f, 0) }, Vg.Col(232, 72, 82));
        e.Circle(-1.8f, -2.8f, 1.1f, Vg.Col(255, 200, 205));
    }

    // ---------------- Marcadores ----------------

    /// <summary>La barra de tensión (a la derecha) y lo que falta para sacarlo (arriba).</summary>
    internal static void Gauge(Vg v, Fishing game, float w, float t, float x0 = ScenePainter.LakePierEnd + 8)
    {
        const float top = 64, bottom = 268;
        var x = w - 36;
        float Y(float k) => bottom - (k * (bottom - top));
        v.Rect(x - 16, top - 12, x + 16, bottom + 12, Vg.Col(24, 28, 46, 190), Vg.Col(255, 246, 224), 2);
        v.Rect(x - 9, top, x + 9, bottom, Vg.Col(52, 60, 86));
        v.Rect(x - 9, Y(1), x + 9, Y(0.94f), Vg.Col(232, 82, 72));
        v.Rect(x - 9, Y(0.06f), x + 9, Y(0), Vg.Col(96, 150, 220));
        var (lo, hi) = (Math.Max(0, game.Zone - game.Half), Math.Min(1, game.Zone + game.Half));
        v.Rect(x - 9, Y(hi), x + 9, Y(lo), game.InZone ? Vg.Col(116, 224, 128) : Vg.Col(84, 176, 102));
        v.Rect(x - 9, Y(game.Zone + (game.Half * game.Gear.Rod.Gold)), x + 9, Y(game.Zone - (game.Half * game.Gear.Rod.Gold)), game.InGold ? Vg.Col(255, 226, 104) : Vg.Col(236, 186, 66));

        // Marcador: un pomponcito que sube al recoger.
        var y = Y(game.Tension);
        v.Line(x - 14, y, x + 14, y, Vg.Col(255, 255, 255), 3);
        v.Circle(x, y, 7.4f, Vg.Col(240, 74, 86), Vg.Col(255, 255, 255), 2);
        v.Circle(x - 2.2f, y - 2.4f, 1.8f, Vg.Col(255, 200, 206));
        if (game.InGold)
            v.Star(x + 12, y - 7, 3 + MathF.Sin(t * 9), Vg.Col(255, 240, 150), t * 2);

        UiKit.BarName(v, new Vector2(w - 6, top - 14), 1, 1, Loc.T("bar.tension"));

        // Lo que queda para la orilla: el pez va hacia el moogle.
        var x1 = w - 72;
        v.Rect(x0 - 6, 72, x1 + 6, 92, Vg.Col(24, 28, 46, 190), Vg.Col(255, 246, 224), 1.6f);
        v.Rect(x0, 78, x1, 86, Vg.Col(52, 60, 86));
        var fx = x0 + ((x1 - x0) * (1 - game.Progress));
        v.Rect(fx, 78, x1, 86, Vg.Col(120, 210, 245));
        var e = v;
        e.Origin = v.P(fx, 82);
        e.Scale = v.Scale * 0.62f;
        e.Stretch = new Vector2(-1, 1);
        FishPainter.Draw(e, game.Fish!, t, 1.6f, true);
        UiKit.BarName(v, new Vector2(x0 - 4, 94), 0, 0, Loc.T("bar.shore", (int)(game.Progress * 100)));
    }

    /// <summary>
    /// Ficha de la captura: el pez en grande, su nombre, medida, peso, medalla y lo que vale. Va encima de todo y centrada.
    /// </summary>
    public void Card(ImDrawListPtr dl, Vector2 min, Vector2 size, float t, float shown)
    {
        if (Caught is not { } c)
            return;
        CatchCard.Draw(dl, min, size, t, shown, Loc.T(c.Fish.NameKey), $"{Size(c.Cm)} · {Weight(c.Kg)}", c.Quality, c.Fish.Rarity, c.New, c.Record, CardFoot, v => FishPainter.Draw(v, c.Fish, t));
    }

    /// <summary>«23,4 cm» o «1,2 m».</summary>
    public static string Size(float cm) => cm >= 100 ? Loc.N($"{cm / 100:0.00} m") : Loc.N($"{cm:0.0} cm");

    /// <summary>«340 g» o «2,15 kg».</summary>
    public static string Weight(float kg) => kg < 1 ? $"{Math.Max(1, MathF.Round(kg * 1000)):0} g" : $"{kg:0.00} kg";
}
