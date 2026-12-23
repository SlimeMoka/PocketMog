using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Lo que se toca por la granja: el perrito, los árboles, la paja, el estanque, el molino, el espantapájaros, la campana y lo que crece suelto.</summary>
public sealed partial class FarmView
{
    // ---------------- El perrito ----------------

    private enum DogMood
    {
        Follow,
        Watch,
        Chase,
        Bring,
    }

    private Vector2 dogAt = FarmMap.Kennel + new Vector2(8, 34);
    private float dogFace = 1;
    private float dogStep;
    private float dogRun;
    private float dogJoy = -9;
    private DogMood dogMood;
    private Vector2 stickFrom;
    private Vector2 stickTo;
    private float stickAt = -9;

    private bool DogAsleep => Night && dogMood == DogMood.Follow && t - dogJoy > 5;

    private static Vector2 DogBed => FarmMap.Kennel + new Vector2(-2, 24);

    /// <summary>Lanza el palo. La granja es grande: vuela hacia donde mira el moogle, o hacia el otro lado si no hay sitio.</summary>
    private void Throw()
    {
        dogJoy = t;
        Say("dog");
        var to = at;
        foreach (var dir in new[] { face, -face })
        {
            to = at + new Vector2(dir * (190 + (rng.NextSingle() * 60)), (rng.NextSingle() - 0.4f) * 60);
            face = dir;
            if (FarmMap.Free(to))
                break;
        }

        stickFrom = at - new Vector2(0, 40);
        stickTo = FarmMap.Nearest(to, FarmMap.Free);
        stickAt = t;
        swing = t;
        dogMood = DogMood.Watch;
    }

    private void MoveDog(float dt)
    {
        var to = dogAt;
        var speed = 0f;
        var me = Inside ? FarmMap.BarnDoor + new Vector2(40, 46) : Me;
        switch (dogMood)
        {
            case DogMood.Watch:
                dogFace = stickTo.X > dogAt.X ? 1 : -1;
                if (t - stickAt > 0.35f)
                    dogMood = DogMood.Chase;
                break;
            case DogMood.Chase:
                (to, speed) = (stickTo, 270);
                if (Vector2.Distance(dogAt, stickTo) < 8 && t - stickAt > 0.8f)
                    dogMood = DogMood.Bring;
                break;
            case DogMood.Bring:
                (to, speed) = (me + new Vector2(dogAt.X < me.X ? -36 : 36, 6), 210);
                if (Vector2.Distance(dogAt, to) < 10)
                    Brought();
                break;
            case DogMood.Follow when goal is { Kind: "dog" }:
                // Lo espera sentado y le mira.
                dogFace = at.X > dogAt.X ? 1 : -1;
                break;
            default:
                if (Night && !Driving && Vector2.Distance(me, dogAt) > 60 && t - dogJoy > 5)
                {
                    (to, speed) = (DogBed, 90);
                    break;
                }

                var gap = Driving ? 150 : 74;
                var far = Vector2.Distance(me, dogAt);
                if (!Night && (far > gap + 46 || (dogRun > 0.1f && far > gap)))
                    (to, speed) = (me + new Vector2(dogAt.X < me.X ? -gap + 8 : gap - 8, 8), Math.Clamp((far - gap) * 2.4f, 60, 285));
                break;
        }

        var d = to - dogAt;
        var len = d.Length();
        var go = MathF.Min(len, speed * dt);
        var moved = false;
        if (go > 0.01f && len > 3)
        {
            var p = dogAt + (d / len * go);

            // Rodea el estanque.
            if (!FarmMap.Open(p) && FarmMap.Open(dogAt))
            {
                var side = new Vector2(d.X, 0) + new Vector2(0, dogAt.Y < FarmMap.Pond.Y ? -60 : 60);
                p = dogAt + (Vector2.Normalize(side) * go);
                if (!FarmMap.Open(p))
                    p = dogAt + new Vector2(0, dogAt.Y < FarmMap.Pond.Y ? -go : go);
            }

            dogAt = p;
            dogStep += go * 0.15f;
            moved = true;
            if (MathF.Abs(d.X) > 4)
                dogFace = MathF.Sign(d.X);
        }

        dogRun += ((moved ? Math.Clamp(speed / 200, 0.35f, 1) : 0) - dogRun) * Math.Clamp(dt * 9, 0, 1);
    }

    private void Brought()
    {
        dogMood = DogMood.Follow;
        dogJoy = t;
        dogFace = dogAt.X < at.X ? 1 : -1;
        var gift = Farm.Fetched();
        Say("dog_happy");
        switch (gift)
        {
            case null:
                Fly(dogAt, v => v.Heart(0, 0, 15, Vg.Col(240, 96, 120)), string.Empty);
                break;
            case "nuts":
                Fly(dogAt, v => GardenPainter.Nut(v, 0, 0, 13), "+2");
                Toast(Loc.T("farm.dog_nuts"), Vg.Col(255, 220, 130), FontAwesomeIcon.Bone);
                break;
            case "apple":
                Fly(dogAt, v => RanchPainter.Apple(v, false), "+1");
                Toast(Loc.T("farm.dog_apple"), Vg.Col(255, 170, 150), FontAwesomeIcon.Bone);
                break;
            default:
                Fly(dogAt, v => RanchPainter.Piece(v, gift, t), "+1");
                Toast(Loc.T("farm.dog_piece", Loc.T("farm.piece." + gift)), Vg.Col(190, 210, 255), FontAwesomeIcon.Bone);
                break;
        }
    }

    private void DrawDog(ImDrawListPtr dl, TownCam cam)
    {
        var v = new Vg(dl, cam.ToScreen(dogAt), cam.Scale * 0.94f);
        v.Stretch *= new Vector2(dogFace, 1);
        ScenePainter.Dog(v, dogStep, dogRun, DogAsleep && dogRun < 0.1f, Math.Clamp(2 - (t - dogJoy), 0, 1), dogMood == DogMood.Bring, t);
    }

    private void DrawStick(ImDrawListPtr dl, TownCam cam)
    {
        if (dogMood is not (DogMood.Watch or DogMood.Chase))
            return;
        var k = Math.Clamp((t - stickAt) / 0.8f, 0, 1);
        var p = Vector2.Lerp(stickFrom, stickTo, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 90);
        ScenePainter.Stick(new Vg(dl, cam.ToScreen(p), cam.Scale).At(Vector2.Zero, k < 1 ? k * 14 : 0.2f));
    }

    // ---------------- Árboles ----------------

    private readonly Dictionary<int, float> shaken = new();

    private readonly record struct Falling(Vector2 From, float Ground, float Start, bool Green);

    private readonly List<Falling> falling = new();

    private void ShakeTree(int tree)
    {
        var p = FarmMap.Props[tree];
        shaken[tree] = t;
        swing = t;
        plugin.Service.Sounds.Play(SoundCue.Click);
        if (Farm.Shake(tree) is not { } got)
        {
            Toast(Loc.T("farm.tree_empty"), Vg.Col(180, 220, 140), FontAwesomeIcon.Leaf);
            return;
        }

        for (var i = 0; i < got.Apples; i++)
            falling.Add(new Falling(new Vector2(p.X + ((i == 0 ? 0.2f : -0.2f) * p.Size), p.Y - (p.Size * 0.6f)), p.Y + 16, t + 0.15f + (i * 0.2f), i == 1));
        var (n, nuts) = got;
        var under = new Vector2(p.X, p.Y + 10);
        Fly(under, v => RanchPainter.Apple(v, false), "+" + n, 1.1f);
        if (nuts > 0)
            Fly(under + new Vector2(34, 0), v => GardenPainter.Nut(v, 0, 0, 12), "+" + nuts, 1.3f);
        plugin.Service.Sounds.Play(SoundCue.Coin);
    }

    /// <summary>La cámara de un árbol que se está sacudiendo: tiembla él solo.</summary>
    private TownCam Shaky(TownCam cam, int tree)
    {
        if (!shaken.TryGetValue(tree, out var since) || t - since > 0.9f)
            return cam;
        var k = t - since;
        return cam with { At = cam.At + new Vector2(MathF.Sin(k * 42) * 4 * (1 - (k / 0.9f)), 0) };
    }

    private void DrawFalling(ImDrawListPtr dl, TownCam cam)
    {
        falling.RemoveAll(f => t - f.Start > 1.1f);
        foreach (var f in falling)
        {
            var k = t - f.Start;
            if (k < 0)
                continue;
            var y = k < 0.45f ? f.From.Y + ((f.Ground - f.From.Y) * k * k / 0.2025f) : f.Ground - (MathF.Abs(MathF.Sin((k - 0.45f) * 7)) * 16 * (1.1f - k));
            RanchPainter.Apple(new Vg(dl, cam.ToScreen(new Vector2(f.From.X, y)), cam.Scale * 0.42f).At(Vector2.Zero, k * 3), f.Green);
        }
    }

    // ---------------- Saltar a la paja ----------------

    private float hopAt = -9;
    private string hopWhere = string.Empty;
    private Vector2 hopOver;
    private int hopCount;
    private bool hopLeft;
    private const float HopTime = 2.1f;

    private bool Jumping => t - hopAt < HopTime;

    private static readonly Vector2 HayTop = new(1262, 424);

    private void JumpHay(string where)
    {
        hopAt = t;
        hopWhere = where;
        hopOver = where == "barn" ? BarnMap.Hay + new Vector2(-4, -44) : HayTop + new Vector2(0, -34);
        hopCount = 0;
        hopLeft = false;
        plugin.Service.Sounds.Play(SoundCue.Play);
    }

    /// <summary>Lo hundida que está la paja con el moogle encima.</summary>
    private float HaySquash(string where)
    {
        var k = t - hopAt;
        return where != hopWhere || k is < 0.4f or > 1.75f ? 0 : MathF.Pow(1 - MathF.Abs(MathF.Sin((k - 0.4f) * MathF.PI / 0.45f)), 2);
    }

    /// <summary>Cuánto se aparta el moogle de su sitio mientras salta, y la voltereta.</summary>
    private (Vector2 Off, float Turn) HopOffset()
    {
        var k = t - hopAt;
        if (k >= HopTime || k < 0)
            return (Vector2.Zero, 0);
        var away = hopOver - at;
        if (k < 0.4f)
        {
            var f = k / 0.4f;
            return ((away * f) - new Vector2(0, MathF.Sin(f * MathF.PI) * 46), 0);
        }

        if (k > 1.75f)
        {
            if (!hopLeft)
            {
                hopLeft = true;
                plugin.Service.Sounds.PlayFarm("hay_out", now: true);
            }

            var f = (HopTime - k) / 0.35f;
            return ((away * f) - new Vector2(0, MathF.Sin(f * MathF.PI) * 34), 0);
        }

        var hop = (k - 0.4f) / 0.45f;
        var n = (int)hop;
        if (n >= hopCount)
        {
            hopCount = n + 1;
            for (var i = 0; i < 9; i++)
                straws.Add((hopOver + new Vector2(0, 8), new Vector2((rng.NextSingle() - 0.5f) * 170, -60 - (rng.NextSingle() * 90)), t));

            // Cruje la paja, más hondo la primera vez.
            plugin.Service.Sounds.PlayFarm(n == 0 ? "hay_in" : "hay", now: true);
            if (n == 1 && Farm.JumpHay() is > 0 and var nuts)
            {
                Fly(hopOver, v => GardenPainter.Nut(v, 0, 0, 13), "+" + nuts);
                Toast(Loc.T("farm.hay_nuts"), Vg.Col(255, 220, 130), FontAwesomeIcon.Star);
                Later(0.28f, () => plugin.Service.Sounds.Play(SoundCue.Coin));
            }
        }

        var part = hop - n;
        return (away - new Vector2(0, MathF.Sin(part * MathF.PI) * 52), n == 1 ? part * MathF.Tau * face : 0);
    }

    private readonly List<(Vector2 From, Vector2 Vel, float Start)> straws = new();

    private void DrawStraws(ImDrawListPtr dl, TownCam cam)
    {
        straws.RemoveAll(s => t - s.Start > 0.9f);
        foreach (var (from, vel, start) in straws)
        {
            var k = t - start;
            var p = from + (vel * k) + new Vector2(0, 150 * k * k);
            new Vg(dl, cam.ToScreen(p), cam.Scale).At(Vector2.Zero, vel.X + (k * 6)).Line(-6, 0, 6, 0, Vg.Col(250, 214, 124, (int)(255 * (1 - (k / 0.9f)))), 2);
        }
    }

    // ---------------- Hacer botar piedras en el estanque ----------------

    private float? aimAt;
    private float skipAt = -9;
    private int hops;
    private bool skipped = true;

    private static Vector2 Shore => FarmMap.Pond - new Vector2(FarmMap.PondRx + 16, -8);

    /// <summary>Por dónde va la aguja, de -1 a 1 (0: el tiro perfecto).</summary>
    private float Needle => aimAt is { } a ? MathF.Sin((t - a) * 3.6f) : 0;

    private void Toss()
    {
        var miss = MathF.Abs(Needle);
        aimAt = null;
        hops = miss < 0.08f ? 7 : miss < 0.2f ? 5 : miss < 0.38f ? 4 : miss < 0.58f ? 3 : miss < 0.8f ? 2 : 1;
        skipAt = t;
        skipped = false;
        swing = t;
        plugin.Service.Sounds.Play(SoundCue.Play);
    }

    private const float HopBeat = 0.24f;

    private void MoveStone()
    {
        if (aimAt != null && (Vector2.Distance(at, Shore) > 30 || Inside || Driving))
            aimAt = null;
        if (skipped)
            return;
        var k = (t - skipAt) / HopBeat;
        if (k < hops + 1)
            return;
        skipped = true;
        var (record, nuts) = Farm.Skip(hops);
        var end = new Vector2(Shore.X + 14 + (166f * hops / 7), FarmMap.Pond.Y);
        Fly(end, v => v.Star(0, 0, 15, Vg.Col(170, 220, 255), t), Loc.T("farm.hops", hops));
        if (nuts > 0)
            Fly(end + new Vector2(0, 26), v => GardenPainter.Nut(v, 0, 0, 12), "+" + nuts);
        if (record && hops > 1)
        {
            Toast(Loc.T("farm.hops_best", hops), Vg.Col(255, 220, 130), FontAwesomeIcon.Trophy);
            plugin.Service.Sounds.Play(SoundCue.Win);
        }
        else
        {
            plugin.Service.Sounds.Play(hops >= 5 ? SoundCue.Celebrate : SoundCue.Clean);
        }
    }

    private void DrawStone(ImDrawListPtr dl, TownCam cam)
    {
        var k = (t - skipAt) / HopBeat;
        if (k >= 0 && k < hops + 5)
        {
            var step = 166f / 7;
            for (var i = 1; i <= hops; i++)
            {
                var f = (k - i) / 4;
                if (f is < 0 or > 1)
                    continue;
                var ring = new Vg(dl, cam.ToScreen(new Vector2(Shore.X + 14 + (i * step), FarmMap.Pond.Y)), cam.Scale);
                ring.Ellipse(0, 0, 3 + (f * 20), 1.2f + (f * 7), 0, Vg.Col(255, 255, 255, (int)(230 * (1 - f))), 1.8f);
                if (f < 0.3f)
                {
                    foreach (var s in new[] { -1, 0, 1 })
                        ring.Circle(s * f * 22, (-f * 40) - 2, 1.8f, Vg.Col(220, 244, 255));
                }
            }

            if (k < hops)
            {
                var part = k % 1;
                var x = k < 1 ? at.X + ((Shore.X + 14 + step - at.X) * k) : Shore.X + 14 + (k * step);
                var y = k < 1 ? FarmMap.Pond.Y - (34 * (1 - k)) : FarmMap.Pond.Y - (MathF.Sin(part * MathF.PI) * 22 * (1 - (k / (hops + 2))));
                new Vg(dl, cam.ToScreen(new Vector2(x, y)), cam.Scale).At(Vector2.Zero, k * 2).Ellipse(0, 0, 5.4f, 3.4f, Vg.Col(170, 166, 184), Craft.L, 1.4f);
            }
        }

        if (aimAt == null)
            return;

        // Medidor: cuanto más cerca del centro, más botes.
        var v = new Vg(dl, cam.ToScreen(at - new Vector2(0, 104)), Math.Clamp(cam.Scale, 0.8f, 1.6f));
        Craft.Round(v, -56, -10, 56, 10, 9, Vg.Col(60, 40, 64), Vg.Col(255, 214, 110), 2);
        foreach (var (w, col) in new[] { (50f, Vg.Col(226, 96, 90)), (39f, Vg.Col(240, 164, 84)), (25f, Vg.Col(250, 220, 110)), (11f, Vg.Col(120, 206, 120)) })
            Craft.Round(v, -w, -5.4f, w, 5.4f, 4, col);
        v.Star(0, 0, 4.6f, Craft.White, -MathF.PI / 2);
        var x1 = Needle * 50;
        v.Tri(x1 - 6, -17, x1 + 6, -17, x1, -5, Craft.White, Craft.L, 1.6f);
        v.Line(x1, -6, x1, 7, Craft.L, 3.4f);
        v.Line(x1, -6, x1, 6, Craft.White, 1.6f);
    }

    // ---------------- Molino, espantapájaros, campana y hallazgos ----------------

    private float millSpin;
    private float millPush;
    private float hatAt = -9;
    private float bellAt = -99;

    private void SpinMill()
    {
        millPush = 2.6f;
        if (!Farm.SpinMill())
            return;
        Fly(new Vector2(304, 270), v => RanchPainter.FeedSack(v, t), "+" + FarmSim.MillFeed);
        Toast(Loc.T("farm.mill_feed", FarmSim.MillFeed), Vg.Col(250, 220, 140), FontAwesomeIcon.Fan);
        plugin.Service.Sounds.Play(SoundCue.Coin);
    }

    private void RingBell()
    {
        bellAt = t;
        for (var i = 0; i < 3; i++)
        {
            var note = 5 - (i * 2);
            Later(i * 0.17f, () => plugin.Service.Sounds.PlayNote(note));
        }

        // Contestan un par de ellos.
        foreach (var (c, i) in critters.OrderBy(_ => rng.Next()).Take(2).Select((c, i) => (c, i)))
            Say(c.Data.Kind, 0.75f + (i * 1.1f));
        if (Housed)
        {
            Toast(Loc.T(critters.Count == 0 ? "farm.bell_none" : "farm.bell_in"), Vg.Col(250, 220, 140), FontAwesomeIcon.Bell);
            return;
        }

        if (critters.Count == 0)
        {
            Toast(Loc.T("farm.bell_none"), Vg.Col(250, 220, 140), FontAwesomeIcon.Bell);
            return;
        }

        // Todos al comedero, en fila.
        var i1 = 0;
        foreach (var c in critters.Where(c => !c.In))
        {
            var side = i1 % 2 == 0 ? -1 : 1;
            c.To = FarmMap.Trough + new Vector2(side * (30 + (i1 / 2 * 44)), i1 % 4 < 2 ? 26 : 48);
            c.Hurry = true;
            c.Called = t;
            c.Eating = false;
            i1++;
        }
    }

    private void TurnHat()
    {
        hatAt = t;
        Farm.NextHat();
        plugin.Service.Sounds.Play(SoundCue.Clean);
        Fly(FarmMap.Scarecrow - new Vector2(0, 60), v => v.Star(0, 0, 16, Vg.Col(255, 226, 120), t), string.Empty);
    }

    private void Gather(int id)
    {
        var f = Farm.Forage[id];
        if (Farm.PickUp(id) is not { } got)
            return;
        swing = t;
        Fly(f.At, v => ScenePainter.Forage(v.At(new Vector2(0, 14)), f.Kind, t), string.Empty);
        Fly(f.At + new Vector2(30, 0), v =>
        {
            switch (got.Gift)
            {
                case "apple":
                    RanchPainter.Apple(v, false);
                    break;
                case "feed":
                    RanchPainter.FeedSack(v, t);
                    break;
                default:
                    GardenPainter.Nut(v, 0, 0, 13);
                    break;
            }
        }, "+" + got.Amount, 0.35f);
        plugin.Service.Sounds.Play(SoundCue.Coin);
    }

    /// <summary>Lo que se toca fuera, aparte de los edificios y los animales.</summary>
    private IEnumerable<Thing> FunThings()
    {
        yield return new Thing("dog", string.Empty, dogAt, 24, 46, FarmMap.Nearest(dogAt + new Vector2(at.X < dogAt.X ? -38 : 38, 4), FarmMap.Free));
        yield return new Thing("board", string.Empty, FarmMap.Board, 40, 92, FarmMap.Board + new Vector2(0, 30));
        yield return new Thing("bell", string.Empty, FarmMap.Bell, 24, 84, FarmMap.Bell + new Vector2(-8, 22));
        yield return new Thing("hay", "farm", HayTop + new Vector2(0, 6), 54, 56, FarmMap.Nearest(HayTop + new Vector2(-66, 12), FarmMap.Free));
        yield return new Thing("pond", string.Empty, FarmMap.Pond + new Vector2(0, FarmMap.PondRy), FarmMap.PondRx, FarmMap.PondRy * 2, FarmMap.Nearest(Shore, FarmMap.Free));
        yield return new Thing("scare", string.Empty, FarmMap.Scarecrow, 34, 128, FarmMap.Scarecrow + new Vector2(-34, 16));
        foreach (var (id, kind, p) in Farm.Forage)
        {
            if (!Farm.Data.Foraged.Contains(id))
                yield return new Thing("forage", kind, p, 17, 32, FarmMap.Nearest(p + new Vector2(at.X < p.X ? -22 : 22, 3), FarmMap.Free), id);
        }

        foreach (var i in FarmMap.Trees)
        {
            var p = FarmMap.Props[i];
            yield return new Thing("tree", string.Empty, new Vector2(p.X, p.Y), p.Size * 0.36f, p.Size, FarmMap.Nearest(new Vector2(p.X + (at.X < p.X ? -24 : 24), p.Y + 12), FarmMap.Free), i);
        }
    }

    /// <summary>Llega a algo de lo de aquí. Devuelve si lo era.</summary>
    private bool UseFun(Thing g)
    {
        switch (g.Kind)
        {
            case "dog":
                if (dogMood == DogMood.Follow)
                    Throw();
                return true;
            case "board":
                Events.Enqueue(new TownEvent("board", string.Empty));
                return true;
            case "bell":
                RingBell();
                return true;
            case "hay":
                JumpHay(g.Id);
                return true;
            case "pond":
                face = 1;
                aimAt = t;
                return true;
            case "scare":
                TurnHat();
                return true;
            case "forage":
                Gather((int)g.Data!);
                return true;
            case "tree":
                ShakeTree((int)g.Data!);
                return true;
            case "barrel":
                Toast(Loc.T("farm.apples_have", Farm.Data.Apples), Vg.Col(255, 170, 150), FontAwesomeIcon.AppleAlt);
                return true;
            case "music":
                music = !music;
                plugin.Service.Sounds.PlayNote(music ? 4 : 0);
                return true;
            case "stall":
                Events.Enqueue(new TownEvent("place", "barn"));
                Toast(Loc.T("farm.stall_free"), Vg.Col(250, 220, 140), FontAwesomeIcon.Paw);
                return true;
            case "exit":
                LeaveBarn();
                return true;
            default:
                return false;
        }
    }

    private string? FunLabel(Thing g) => g.Kind switch
    {
        "dog" => Loc.T(dogMood == DogMood.Follow ? "farm.dog" : "farm.dog_busy"),
        "board" => Loc.T("farm.board", Farm.Data.TasksToday.Count),
        "bell" => Loc.T("farm.bell"),
        "hay" => Loc.T("farm.hay"),
        "pond" => aimAt != null ? Loc.T("farm.pond_now") : Farm.Data.SkipBest > 0 ? Loc.T("farm.pond_best", Farm.Data.SkipBest) : Loc.T("farm.pond"),
        "scare" => Loc.T("farm.scare"),
        "forage" => Loc.T("farm.forage." + g.Id),
        "tree" => Loc.T(Farm.Shaken((int)g.Data!) ? "farm.tree_done" : "farm.tree"),
        "barrel" => Loc.T("farm.apples_have", Farm.Data.Apples),
        "music" => Loc.T(music ? "farm.music_off" : "farm.music_on"),
        "stall" => Loc.T("farm.stall"),
        "exit" => Loc.T("farm.barn_out"),
        _ => null,
    };

    private FontAwesomeIcon? FunIcon(Thing g) => g.Kind switch
    {
        "dog" => FontAwesomeIcon.Dog,
        "board" => FontAwesomeIcon.ClipboardList,
        "bell" => FontAwesomeIcon.Bell,
        "hay" => FontAwesomeIcon.AngleDoubleUp,
        "pond" => FontAwesomeIcon.Water,
        "scare" => FontAwesomeIcon.HatWizard,
        "forage" => FontAwesomeIcon.HandPaper,
        "tree" => Farm.Shaken((int)g.Data!) ? FontAwesomeIcon.Tree : FontAwesomeIcon.AppleAlt,
        "barrel" => FontAwesomeIcon.AppleAlt,
        "music" => FontAwesomeIcon.Music,
        "stall" => FontAwesomeIcon.Paw,
        "exit" => FontAwesomeIcon.SignOutAlt,
        _ => null,
    };

    // ---------------- Arrancar el tractor ----------------

    private float crankAt = -9;

    /// <summary>Un tirón a la manivela del viejo tractor: tose, tose y arranca.</summary>
    private void CrankUp()
    {
        if (t - crankAt < 0.7f)
            return;
        crankAt = t;
        swing = t;
        var starts = Farm.Crank();
        for (var i = 0; i < (starts ? 9 : 5); i++)
            puffs.Add((tractor + new Vector2(tractorFace * (26 + (i % 3 * 6)), -96), new Vector2((rng.NextSingle() - 0.5f) * 40, -26 - (rng.NextSingle() * 30)), t + (i * 0.06f)));
        if (!starts)
        {
            Say("tractor_cough");
            Toast(Loc.T("farm.crank" + Math.Clamp(Farm.Data.Cranks, 1, 2)), Vg.Col(240, 190, 120), FontAwesomeIcon.Cog);
            return;
        }

        Mount();
    }

    private readonly List<(Vector2 From, Vector2 Vel, float Start)> puffs = new();

    private void DrawPuffs(ImDrawListPtr dl, TownCam cam)
    {
        puffs.RemoveAll(p => t - p.Start > 1.3f);
        foreach (var (from, vel, start) in puffs)
        {
            var k = (t - start) / 1.3f;
            if (k < 0)
                continue;
            var v = new Vg(dl, cam.ToScreen(from + (vel * k * 1.3f)), cam.Scale);
            v.Circle(0, 0, 7 + (k * 13), Vg.Col(96, 88, 104, (int)(210 * (1 - k))));
            v.Circle(-2, -2, 4 + (k * 9), Vg.Col(170, 162, 176, (int)(200 * (1 - k))));
        }
    }
}
