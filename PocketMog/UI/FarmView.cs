using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// La granja por la que se pasea: animales sueltos por el prado, el campo que se trabaja casilla a casilla (a pie o con el tractor) y
/// los edificios. Se anda como en el pueblo; con una faena elegida en la barra, se trabaja por donde se pasa.
/// </summary>
public sealed partial class FarmView
{
    private const float Body = 0.8f;
    private const float Speed = 150;
    private const float TractorSize = 1.36f;

    private readonly Plugin plugin;
    private readonly Random rng = new();

    public FarmView(Plugin plugin) => this.plugin = plugin;

    /// <summary>Lo que atiende la ventana: volver al pueblo o abrir un apartado del menú.</summary>
    public Queue<TownEvent> Events { get; } = new();

    public bool Big { get; set; }

    public bool BigClicked { get; private set; }

    public bool Hovered => hoveredFrame >= ImGui.GetFrameCount() - 1;

    public bool Driving { get; private set; }

    public FarmTool Tool { get; private set; }

    private PetSim Sim => plugin.Service.Sim;

    private FarmSim Farm => Sim.Farm;

    private float t;
    private float last;
    private int hoveredFrame = -10;
    private readonly ToastList toasts = new();

    // El moogle y el tractor.
    private Vector2 at;
    private bool placed;
    private float face = 1;
    private readonly Gait gait = new();
    private readonly StepDust dust = new();
    private readonly Stride stride = new();
    private float moving;
    private Vector2? target;
    private Thing? goal;
    private bool steering;
    private float pressedAt = -9;
    private float stuck;
    private Vector2? marker;
    private float markerAt;
    private float swing = -9;
    private Vector2 tractor;
    private float tractorFace = 1;
    private float roll;
    private float load;
    private string? loadCrop;

    private readonly ChaseCam cam0 = new();
    private Vector2 flow;
    private float span = 500;
    private float wanted = 500;

    private float warned = -9;
    private readonly Dictionary<string, int> reaped = new();
    private float reapedAt;

    private readonly record struct Thing(string Kind, string Id, Vector2 At, float Half, float Height, Vector2 Stand, object? Data = null);

    private sealed class Critter
    {
        public required FarmAnimal Data { get; init; }

        public Vector2 At;
        public Vector2 To;
        public float Wait;
        public float Face = 1;
        public float Step;
        public bool Moving;
        public bool Eating;
        public float Joy = -9;

        /// <summary>Está dentro del granero.</summary>
        public bool In;

        /// <summary>Va al trote (a casa, al prado o al comedero).</summary>
        public bool Hurry;

        /// <summary>Cuándo lo llamó la campana.</summary>
        public float Called = -99;
    }

    private readonly List<Critter> critters = new();

    private sealed class Crow
    {
        public Vector2 At;
        public float Since;

        /// <summary>Cuándo echó a volar (nulo: sigue picoteando).</summary>
        public float? Off;
        public float Dir;
    }

    private readonly List<Crow> crows = new();
    private float nextCrow = 6;

    private readonly record struct Pop(Vector2 At, Action<Vg> Art, float Start, string Text);

    private readonly List<Pop> pops = new();

    public void Toast(string text, uint color, FontAwesomeIcon icon) => toasts.Add(text, color, icon, t);

    /// <summary>Va andando hasta un sitio (desde los botones del menú).</summary>
    public void WalkTo(string place)
    {
        if (Inside)
        {
            LeaveBarn();
            errand = place;
            return;
        }

        // Todo lo demás se hace a pie: primero se baja del tractor.
        if (Driving && place != "tractor")
            Mount();
        if (place is "board" or "dog" or "pond" or "hay")
        {
            goal = FunThings().First(g => g.Kind == place);
        }
        else if (place is "tree" or "forage")
        {
            // A lo que quede más cerca.
            goal = FunThings().Where(g => g.Kind == place && (place == "forage" || !Farm.Shaken((int)g.Data!))).OrderBy(g => Vector2.Distance(g.At, at)).Select(g => (Thing?)g).FirstOrDefault();
        }
        else if (place == "tractor")
        {
            goal = TractorThing();
        }
        else if (FarmMap.Place(place) is { } p)
        {
            goal = PlaceThing(p);
        }

        if (goal is { } g)
            target = g.Stand;
    }

    /// <summary>Recado que queda para cuando salga del granero.</summary>
    private string? errand;

    /// <summary>Elige faena; la misma otra vez la suelta.</summary>
    public void Pick(FarmTool tool)
    {
        if (Inside)
            LeaveBarn();
        Tool = Tool == tool ? FarmTool.None : tool;
        load = 0;
        if (Driving && Tool != FarmTool.None && Farm.Width(Tool) == 0)
        {
            Warn(Loc.T("farm.no_part", Loc.T("farm.part." + FarmSim.PartFor(Tool))));
            Tool = FarmTool.None;
        }
    }

    private void Warn(string text)
    {
        if (t - warned < 2)
            return;
        warned = t;
        Toast(text, Vg.Col(240, 140, 110), FontAwesomeIcon.ExclamationCircle);
    }

    // ---------------- Animales ----------------

    private void MoveCritters(float dt)
    {
        var list = Farm.Data.Animals;
        critters.RemoveAll(c => !list.Contains(c.Data));
        foreach (var a in list)
        {
            if (critters.Any(c => c.Data == a))
                continue;
            var inside = Inside || Housed;
            var p = inside ? BarnMap.Stall(critters.Count) : Spot();
            critters.Add(new Critter { In = inside, Data = a, At = p, To = p, Wait = rng.NextSingle() * 5, Face = rng.Next(2) == 0 ? 1 : -1 });
        }

        foreach (var c in critters)
        {
            c.Moving = false;
            if (c.In)
            {
                if (Inside || Housed || fade > 0)
                    MoveInside(c, dt);
                else
                    Release(c, rng.NextSingle() * 5);
                continue;
            }

            if (Inside)
                continue;
            if (Housed)
            {
                // Anochece o llueve: todos a casa.
                c.To = FarmMap.BarnDoor + new Vector2(0, 4);
                c.Hurry = true;
                c.Eating = false;
                if (Vector2.Distance(c.At, c.To) < 6)
                {
                    c.In = true;
                    c.At = c.To = BarnMap.Stall(critters.IndexOf(c));
                    c.Hurry = false;
                    continue;
                }
            }
            else if (c.Hurry && c.Wait > 0)
            {
                c.Wait -= dt;
                continue;
            }

            var near = Vector2.Distance(c.At, at);
            if (goal is { Kind: "beast" } g && g.Data == c && near < 200 && !Housed)
            {
                // Le espera y le mira.
                if (MathF.Abs(at.X - c.At.X) > 4)
                    c.Face = MathF.Sign(at.X - c.At.X);
                c.Wait = 1.5f;
                c.Eating = false;
                continue;
            }

            var d = c.To - c.At;
            var len = d.Length();
            if (len > 2)
            {
                var go = MathF.Min(len, (c.Hurry ? 84 : 26) * dt);
                var p = c.At + (d / len * go);
                if (c.Hurry && p.Y > FarmMap.Top && !FarmMap.Open(p))
                    p = c.At + new Vector2(0, c.To.Y < c.At.Y ? -go : go);
                if (!c.Hurry && !FarmMap.Pasture(p) && FarmMap.Pasture(c.At))
                {
                    c.To = c.At;
                    continue;
                }

                c.At = p;
                c.Step += go * (c.Hurry ? 0.2f : 0.34f);
                c.Moving = true;
                if (MathF.Abs(d.X) > 3)
                    c.Face = MathF.Sign(d.X);
                continue;
            }

            if (c.Hurry)
            {
                // Ha llegado; si era por la campana, se pone a comer.
                c.Hurry = false;
                c.Eating = t - c.Called < 20;
                c.Wait = c.Eating ? 7 + (rng.NextSingle() * 4) : 1;
                if (c.Eating)
                {
                    c.Joy = t;
                    c.Face = c.At.X < FarmMap.Trough.X ? 1 : -1;
                }
            }

            c.Wait -= dt;
            if (c.Wait > 0)
                continue;
            c.Eating = !c.Eating && rng.Next(2) == 0;
            c.Wait = 2 + (rng.NextSingle() * 6);
            if (!c.Eating)
            {
                var to = c.At + new Vector2((rng.NextSingle() - 0.5f) * 260, (rng.NextSingle() - 0.5f) * 120);
                c.To = FarmMap.Pasture(to) && critters.All(o => o == c || Vector2.Distance(o.At, to) > 46) ? to : c.At;
            }
        }
    }

    private Vector2 Spot()
    {
        for (var i = 0; i < 60; i++)
        {
            var p = new Vector2(FarmMap.MeadowLeft + (rng.NextSingle() * (FarmMap.MeadowRight - FarmMap.MeadowLeft)), FarmMap.MeadowTop + (rng.NextSingle() * (FarmMap.MeadowBottom - FarmMap.MeadowTop)));
            if (FarmMap.Pasture(p) && critters.All(o => Vector2.Distance(o.At, p) > 62))
                return p;
        }

        return new Vector2(600, 480);
    }

    /// <summary>Lo atiende: primero recoge lo suyo, luego lo acaricia y luego lo cepilla.</summary>
    private void Tend(Critter c)
    {
        var a = c.Data;
        c.Joy = t;
        Say(a.Kind);
        if (Farm.Collect(a) is { } got)
        {
            var tint = got.Quality switch { CropQuality.Gold => " (" + Loc.T("farm.q2") + ")", CropQuality.Silver => " (" + Loc.T("farm.q1") + ")", _ => string.Empty };
            Fly(c.At, v => RanchPainter.Product(v, got.Product, t), Loc.T("farm.p." + got.Product) + tint);
        }
        else if (Farm.Pet(a))
        {
            Fly(c.At, v => v.Heart(0, 0, 15, Vg.Col(240, 96, 120)), string.Empty);
        }
        else if (Farm.Brush(a))
        {
            Fly(c.At, Brush, string.Empty);
        }
        else
        {
            Toast(Loc.T("farm.pampered", a.Name), Vg.Col(255, 150, 180), FontAwesomeIcon.Heart);
        }
    }

    private static void Brush(Vg v)
    {
        var b = v.At(Vector2.Zero, -0.5f);
        Craft.Round(b, -18, -8, 18, 2, 4, Craft.Oak, Craft.L, 1.7f);
        for (var i = 0; i < 8; i++)
            b.Line(-15 + (i * 4.3f), 2, -15 + (i * 4.3f), 11, Vg.Col(246, 224, 184), 2.4f);
        b.Heart(0, -3, 3.6f, Vg.Col(240, 96, 120));
    }

    private void MoveCrows(float dt)
    {
        crows.RemoveAll(c => c.Off is { } off && t - off > 2.4f);
        nextCrow -= dt;
        var ripe = Farm.Data.CrowsToday + crows.Count(c => c.Off == null) < FarmCatalog.CrowsPaid && ScenePainter.Hour is > 6 and < 20;
        if (nextCrow <= 0)
        {
            nextCrow = 14 + (rng.NextSingle() * 22);
            var spots = new List<(int Col, int Row)>();
            for (var i = 0; ripe && i < Farm.Data.Field.Count; i++)
            {
                if (FarmSim.Ripe(Farm.Data.Field[i]))
                    spots.Add((i % FarmCatalog.Columns, i / FarmCatalog.Columns));
            }

            if (spots.Count > 0 && crows.Count < 3)
            {
                var (col, row) = spots[rng.Next(spots.Count)];
                var p = FarmMap.Center(col, row) + new Vector2((rng.NextSingle() - 0.5f) * 40, 16);
                if (Vector2.Distance(p, at) > 130)
                    crows.Add(new Crow { At = p, Since = t, Dir = rng.Next(2) == 0 ? 1 : -1 });
            }
        }

        foreach (var c in crows)
        {
            if (c.Off == null && Vector2.Distance(c.At, Driving ? tractor : at) < 74)
                Scare(c);
        }
    }

    private void Scare(Crow c)
    {
        if (c.Off != null)
            return;
        c.Off = t;
        c.Dir = c.At.X < at.X ? -1 : 1;
        if (Farm.Shoo())
        {
            Fly(c.At, v => GardenPainter.Nut(v, 0, 0, 12), "+1");
            plugin.Service.Sounds.Play(SoundCue.Coin);
        }
    }

    private void Fly(Vector2 p, Action<Vg> art, string text, float wait = 0)
    {
        if (pops.Count > 24)
            pops.RemoveAt(0);
        pops.Add(new Pop(p, art, t + wait, text));
    }

    // ---------------- Andar y conducir ----------------

    private bool CanStand(Vector2 p) => Inside ? BarnMap.Free(p, Stalls) : Driving ? FarmMap.FreeForTractor(p) : FarmMap.Free(p);

    private Vector2 Me => Driving ? tractor : at;

    private float Pace => Inside ? 172 : !Driving ? Speed + (95 * stride.Run) : Farm.DriveSpeed * (InField(tractor) ? Farm.FieldGrip : 1) * (Tool == FarmTool.None ? 1 : 0.86f);

    private bool InField(Vector2 p) => p.X > FarmMap.FieldX - 30 && p.X < FarmMap.FieldRight + 30 && p.Y > FarmMap.FieldY && p.Y < FarmMap.FieldY + (Farm.Rows * FarmMap.TileH);

    /// <summary>Un paso con ese impulso (de 0 a 1); si algo estorba, se desliza por el borde.</summary>
    private bool Step(Vector2 drive, float dt)
    {
        var force = drive.Length();
        if (force < 0.01f)
            return true;
        var dir = drive / force;
        var go = Pace * force * dt;
        foreach (var turn in new[] { 0f, 0.25f, -0.25f, 0.5f, -0.5f, 0.8f, -0.8f, 1.1f, -1.1f, 1.45f, -1.45f })
        {
            var (sn, cs) = MathF.SinCos(turn);
            var d = new Vector2((dir.X * cs) - (dir.Y * sn), (dir.X * sn) + (dir.Y * cs));
            var p = Me + (d * go * MathF.Max(0.4f, cs));
            if (!CanStand(p))
                continue;
            if (Driving)
            {
                tractor = p;
                if (MathF.Abs(d.X) > 0.25f)
                    tractorFace = MathF.Sign(d.X);
                roll += go * (MathF.Abs(d.X) > 0.25f ? 1 : 0.7f) / (23 * TractorSize);
                at = tractor;
            }
            else
            {
                at = p;
                if (MathF.Abs(d.X) > 0.25f)
                    face = MathF.Sign(d.X);
            }

            moving = 0.12f;
            Work();
            return true;
        }

        return false;
    }

    private readonly List<Vector2> way = new();
    private Vector2 wayTo;

    /// <summary>El sitio pisable más cercano a ese punto.</summary>
    private Vector2 Reachable(Vector2 p) => Inside ? BarnMap.Nearest(p, Stalls) : FarmMap.Nearest(p, Driving ? FarmMap.FreeForTractor : FarmMap.Free);

    /// <summary>El punto siguiente del camino: rodea el estanque, el prado (en tractor) y la paja, y ataja en cuanto ve el tramo que sigue.</summary>
    private Vector2 Next(Vector2 to)
    {
        if (way.Count == 0 || Vector2.Distance(wayTo, to) > 5)
        {
            wayTo = to;
            way.Clear();
            way.AddRange(PathFinder.Find(Me, to, CanStand));
            if (way.Count == 0)
                way.Add(to);
        }

        while (way.Count > 1 && (Vector2.Distance(Me, way[0]) < 5 || PathFinder.Straight(Me, way[1], CanStand)))
            way.RemoveAt(0);
        return way[0];
    }

    private void MovePlayer(float dt, Vector2 mouse, Vector2 keys, bool held)
    {
        moving -= dt;
        if (steering && held && keys == Vector2.Zero)
        {
            // Mantener pulsado es ir marcando el sitio: al soltar, llega hasta ahí.
            if (Vector2.Distance(mouse, Me) < (Driving ? 26 : 12))
            {
                target = null;
            }
            else
            {
                target = Reachable(mouse);
                (marker, markerAt) = (target, t - 0.3f);
            }
        }

        // El tractor pesa más: arranca y gira más despacio.
        var grip = Driving ? 9f : 18;
        if (keys != Vector2.Zero)
        {
            target = null;
            goal = null;
            steering = false;
            marker = null;
            Barrier(Me + (keys * 26));
            Step(stride.Push(keys, 1, dt, grip, !Driving && stride.Going > 0.8f), dt);
        }
        else if (target is { } to)
        {
            // Si va hacia un animal que se mueve, corrige el final.
            if (goal is { Kind: "beast", Data: Critter c })
                to = BeastStand(c);
            var next = Next(to);
            var last = way.Count <= 1;
            var d = next - Me;
            var len = d.Length();
            var left = last ? len : len + Vector2.Distance(next, to);
            if (last && len <= MathF.Max(2, Pace * dt * 0.8f))
            {
                target = null;
                way.Clear();
                stride.Stop();
                if (CanStand(to))
                    (at, tractor) = (to, Driving ? to : tractor);
                Arrive();
            }
            else
            {
                var before = Me;
                var push = stride.Push(d, last && !steering ? Math.Clamp(len / (Driving ? 46 : 24), 0.45f, 1) : 1, dt, len < 45 ? 30 : grip, !Driving && !Inside && (left > 160 || (stride.Run > 0 && left > 70)));
                Step(push, dt);
                stuck = Vector2.Distance(before, Me) < Pace * dt * push.Length() * 0.2f ? stuck + dt : 0;
                if (stuck > 0.25f)
                    way.Clear();
                if (stuck > 0.9f)
                {
                    target = null;
                    if (left < 60)
                        Arrive();
                    goal = null;
                }
            }
        }

        else
        {
            Step(stride.Push(Vector2.Zero, 0, dt), dt);
        }

        var data = Farm.Data;
        var spot = Inside ? FarmMap.BarnDoor + new Vector2(0, 40) : at;
        (data.X, data.Y, data.TractorX, data.TractorY) = (spot.X, spot.Y, tractor.X, tractor.Y);
    }

    private void Arrive()
    {
        marker = null;
        if (goal is not { } g)
        {
            Work();
            return;
        }

        goal = null;
        if (MathF.Abs(g.At.X - at.X) > 6)
            face = MathF.Sign(g.At.X - at.X);
        if (UseFun(g))
            return;
        switch (g.Kind)
        {
            case "beast" when Inside:
                if (((Critter)g.Data!).Data.Ready)
                    Tend((Critter)g.Data);
                StartCare((Critter)g.Data);
                break;
            case "beast":
                Tend((Critter)g.Data!);
                break;
            case "place" when g.Id == "barn":
                EnterBarn();
                break;
            case "tractor":
                Mount();
                break;
            case "trough":
                Fill();
                break;
            default:
                if (g.Id == "mill")
                    SpinMill();
                Events.Enqueue(new TownEvent(g.Kind, g.Id));
                break;
        }
    }

    /// <summary>Echa pienso; si no queda, lleva a por él.</summary>
    public void Fill()
    {
        var n = Farm.FillTrough();
        if (n > 0)
        {
            Fly(Inside ? BarnMap.Trough(Stalls) : FarmMap.Trough, v => RanchPainter.FeedSack(v, t), "+" + n);
            plugin.Service.Sounds.Play(SoundCue.Eat);
        }
        else
        {
            Toast(Loc.T(Farm.Data.Feed == 0 ? "farm.no_feed" : "farm.trough_full"), Vg.Col(250, 210, 120), FontAwesomeIcon.Utensils);
            if (Farm.Data.Feed == 0)
                Events.Enqueue(new TownEvent("place", "mill"));
        }
    }

    /// <summary>Se sube al tractor (si arranca) o se baja.</summary>
    public void Mount()
    {
        if (Driving)
        {
            Driving = false;
            Say("tractor_off");
            at = FarmMap.Nearest(tractor + new Vector2(-tractorFace * 10, 34), FarmMap.Free);
            face = tractorFace;
            target = null;
            return;
        }

        if (!Farm.Drives)
        {
            CrankUp();
            return;
        }

        Driving = true;
        target = null;
        tractor = FarmMap.Nearest(tractor, FarmMap.FreeForTractor);
        at = tractor;
        if (Tool != FarmTool.None && Farm.Width(Tool) == 0)
            Tool = FarmTool.None;

        // Con tierra por arar, baja el arado: basta con pasar por encima.
        if (Tool == FarmTool.None && Farm.Left(FarmTool.Plow) > 0 && Farm.Width(FarmTool.Plow) > 0)
        {
            Tool = FarmTool.Plow;
            Toast(Loc.T("farm.plow_go"), Vg.Col(255, 220, 130), FontAwesomeIcon.Tractor);
        }

        Say("tractor_start");
    }

    /// <summary>Trabaja lo que tiene debajo: su casilla a pie, o las que coge el apero del tractor.</summary>
    private void Work()
    {
        if (Tool == FarmTool.None || Inside)
            return;
        var p = Driving ? tractor - new Vector2(tractorFace * 88 * TractorSize, 0) : at;
        var (col, row) = FarmMap.TileAt(p);
        foreach (var r in WorkRows(row, p.Y))
        {
            if (Farm.Tile(col, r) is not { } tile || !Farm.Needs(tile, Tool))
                continue;
            if (!Farm.Rested)
            {
                Warn(Loc.T("farm.tired", Sim.Pet.Name));
                return;
            }

            if (Tool == FarmTool.Sow && FarmCatalog.Crop(Farm.Data.Seed) is { } seed && Sim.Profile.Nuts < seed.Seed)
            {
                Warn(Loc.T("farm.no_nuts"));
                return;
            }

            var crop = tile.Crop;
            var made = Farm.Work(col, r, Tool, Farm.Data.Seed, Driving);
            if (made == 0)
                continue;
            swing = t;
            var c = FarmMap.Center(col, r);
            if (Tool == FarmTool.Harvest && crop != null)
            {
                Fly(c, v => RanchPainter.CropIcon(v, crop, t), made > 1 ? "x" + made : string.Empty);
                reapedAt = t;
                reaped[crop] = reaped.GetValueOrDefault(crop) + made;
                loadCrop = crop;
                load = MathF.Min(1, load + 0.04f);
                plugin.Service.Sounds.Play(SoundCue.Coin);
            }
        }
    }

    private void TellReaped()
    {
        if (reaped.Count > 0)
            Toast(Loc.T("farm.reaped", string.Join(", ", reaped.OrderByDescending(r => r.Value).Select(r => Loc.T("farm.c." + r.Key) + " ×" + r.Value))), CropTint(reaped.MaxBy(r => r.Value).Key), FontAwesomeIcon.Tractor);
        reaped.Clear();
    }

    private static uint CropTint(string crop) => RanchPainter.CropColor(crop);

    /// <summary>Surcos que trabaja a la vez, según el nivel del apero.</summary>
    private IEnumerable<int> WorkRows(int row, float y)
    {
        yield return row;
        if (!Driving)
            yield break;
        var width = Farm.Width(Tool);
        var low = (((y - FarmMap.FieldY) / FarmMap.TileH) % 1) >= 0.5f;
        if (width >= 3 || (width == 2 && !low))
            yield return row - 1;
        if (width >= 3 || (width == 2 && low))
            yield return row + 1;
    }

    // ---------------- Lo que se puede usar ----------------

    private Vector2 BeastStand(Critter c)
    {
        var side = at.X < c.At.X ? -1 : 1;
        var p = c.At + new Vector2(side * (RanchPainter.BeastHalf(c.Data.Kind) + 24), 5);
        return Inside ? BarnMap.Nearest(p, Stalls) : p;
    }

    private Thing BeastThing(Critter c) => new("beast", c.Data.Kind, c.At, RanchPainter.BeastHalf(c.Data.Kind) + 4, RanchPainter.BeastHeight(c.Data.Kind) + 4, BeastStand(c), c);

    private static Thing PlaceThing(FarmPlace p) => new(p.Id == "gate" ? "gate" : "place", p.Id, new Vector2(p.X, p.Y), p.Half, p.Height, p.Stand);

    private Thing TractorThing() => new("tractor", string.Empty, tractor, 74, 104, FarmMap.Nearest(tractor + new Vector2(0, 26), FarmMap.Free));

    private Vector2 RowSpot => new(FarmMap.FieldX - 34, FarmMap.FieldY + (Farm.Rows * FarmMap.TileH) + 34);

    private IEnumerable<Thing> Things()
    {
        if (Inside)
        {
            foreach (var g in BarnThings())
                yield return g;
            yield break;
        }

        if (!Driving)
        {
            foreach (var c in critters)
            {
                if (!c.In)
                    yield return BeastThing(c);
            }

            foreach (var g in FunThings())
                yield return g;
            yield return new Thing("trough", string.Empty, FarmMap.Trough, 56, 40, FarmMap.Trough + new Vector2(0, 30));
            foreach (var p in FarmMap.Places)
                yield return PlaceThing(p);
            if (Farm.NextRow != null)
                yield return new Thing("place", "field", RowSpot, 24, 50, RowSpot + new Vector2(0, 20));
        }

        yield return TractorThing();
    }

    private string Label(Thing g) => FunLabel(g) ?? g.Kind switch
    {
        "place" when g.Id == "barn" => Indoors > 0 ? Loc.T(Indoors == 1 ? "farm.barn_one" : "farm.barn_many", Indoors) : Loc.T("farm.barn_in"),
        "beast" => ((Critter)g.Data!).Data.Name + ": " + Mood(((Critter)g.Data!).Data),
        "trough" => Loc.T("farm.trough") + ": " + (Farm.TroughHours is { } h ? h < 0.1f ? Loc.T("farm.trough_empty") : Loc.T("farm.trough_for", Hours(h)) : Loc.T("farm.trough_idle")),
        "tractor" => Loc.T(Driving ? "farm.get_off" : Farm.Drives ? "farm.get_on" : "farm.crank"),
        "gate" => Loc.T("farm.to_town"),
        _ => Loc.T("farm.place." + g.Id),
    };

    /// <summary>Cómo está un animal, en pocas palabras.</summary>
    public string Mood(FarmAnimal a)
    {
        if (a.Ready)
            return Loc.T("farm.mood_ready", Loc.T("farm.p." + FarmCatalog.Beast(a.Kind)!.Product));
        if (Farm.Hungry)
            return Loc.T("farm.mood_hungry");
        if (!Farm.PettedToday(a))
            return Loc.T("farm.mood_pet");
        return !Farm.BrushedToday(a) ? Loc.T("farm.mood_brush") : Loc.T("farm.mood_ok", Hours(FarmCatalog.Beast(a.Kind)!.Hours - a.Made));
    }

    public static string Hours(float h)
    {
        var min = Math.Max(1, (int)MathF.Ceiling(h * 60));
        return min < 60 ? Loc.T("farm.min", min) : min % 60 == 0 || min > 600 ? Loc.T("farm.hours", min / 60) : Loc.T("farm.hours_min", min / 60, min % 60);
    }

    /// <summary>Lo que hay en una casilla, para su letrero.</summary>
    private string TileLabel(FarmTile tile)
    {
        if (tile.Ground == FarmGround.Rest)
            return Loc.T("farm.tile_rest");
        if (tile.Ground == FarmGround.Plowed || FarmCatalog.Crop(tile.Crop) is not { } c)
            return Loc.T("farm.tile_plowed");
        var name = Loc.T(c.NameKey) + ": ";
        if (FarmSim.Ripe(tile))
            return name + Loc.T("farm.tile_ripe");
        var left = Hours((c.Hours - tile.Grown) / (tile.Wet ? 1 : FarmCatalog.DryGrowth));
        return name + Loc.T(tile.Wet ? "farm.tile_grows" : "farm.tile_dry", left);
    }

    // ---------------- Dibujar ----------------

    public void Draw(Vector2 size)
    {
        var service = plugin.Service;
        t = (float)service.Now;
        var dt = Math.Clamp(t - last, 0, 0.1f);
        last = t;
        var data = Farm.Data;
        if (!placed)
        {
            placed = true;
            at = FarmMap.Nearest(new Vector2(data.X, data.Y), FarmMap.Free);
            tractor = FarmMap.Nearest(new Vector2(data.TractorX, data.TractorY), FarmMap.FreeForTractor);
        }

        if (errand is { } todo && fade <= 0 && !Inside)
        {
            errand = null;
            WalkTo(todo);
        }

        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##farm", size);
        var hovered = ImGui.IsItemHovered();
        var pressed = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var held = ImGui.IsItemActive();
        var focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput;
        if (hovered)
        {
            hoveredFrame = ImGui.GetFrameCount();
            if (ImGui.GetIO().MouseWheel is not 0 and var wheel)
                wanted = Math.Clamp(wanted * (wheel > 0 ? 1 / 1.14f : 1.14f), 320, 860);
        }

        var mousePos = ImGui.GetMousePos();
        var big = WorldHud.BigRect(min, size, Big);
        var overBig = hovered && WorldHud.Inside(mousePos, big);
        BigClicked = overBig && pressed;
        var buttons = BarButtons(min, size);
        barTop = buttons[0].Min.Y - (8 * ImGuiHelpers.GlobalScale);
        var overBar = hovered ? buttons.FindIndex(b => WorldHud.Inside(mousePos, (b.Min, b.Max))) : -1;
        var onHud = overBig || overBar >= 0 || fade > 0;
        hoveredNow = hovered;
        if (pressed && overBar >= 0 && fade <= 0)
            buttons[overBar].Click();
        if (onHud)
            pressed = false;

        careZoom = Math.Clamp(careZoom + (dt * (care != null ? 2.2f : -2.8f)), 0, 1);
        millPush = MathF.Max(0, millPush - dt);
        millSpin += dt * 5 * MathF.Min(1, millPush);
        var cam = Camera(min, size, dt);
        var world = cam.ToTown(mousePos);
        MoveCritters(dt);
        if (!Inside)
            MoveCrows(dt);
        MoveDog(dt);
        MoveStone();
        Voices(dt, cam);
        Care(dt, world, pressed && !onHud, held && !onHud);
        if (pressed && aimAt is { } since && t - since > 0.15f)
        {
            Toss();
            pressed = false;
        }

        var busy = care != null || Jumping || aimAt != null || fade > 0;
        if (busy)
            pressed = false;
        var things = Things().ToList();
        Thing? over = hovered && !onHud && !busy ? Under(things, world) : null;
        var tile = hovered && !onHud && !Inside && !busy && over == null ? FarmMap.TileAt(world) : (-1, -1);
        var hot = Farm.Tile(tile.Item1, tile.Item2);
        if (pressed)
        {
            pressedAt = t;
            stuck = 0;
            var crow = crows.FirstOrDefault(c => c.Off == null && MathF.Abs(c.At.X - world.X) < 20 && world.Y < c.At.Y + 10 && world.Y > c.At.Y - 34);
            if (crow != null)
            {
                Scare(crow);
                target = null;
            }
            else if (over is { } o)
            {
                goal = o;
                target = o.Stand;
                way.Clear();
                if (Driving || Vector2.Distance(o.Stand, at) < 6)
                {
                    target = null;
                    Arrive();
                }
            }
            else
            {
                goal = null;
                Barrier(world);
                target = Reachable(world);
                (marker, markerAt) = (target, t);
            }
        }
        else if (held && !onHud && !busy && goal == null && t - pressedAt > 0.16f)
        {
            steering = true;
        }

        if (!held || busy)
            steering = false;
        var closest = busy ? null : Closest(things);
        if (focused && aimAt is { } aimed && t - aimed > 0.15f && ImGui.IsKeyPressed(ImGuiKey.Space, false))
            Toss();
        else if (focused && care != null && ImGui.IsKeyPressed(ImGuiKey.Space, false))
            EndCare();

        if (focused && ImGui.IsKeyPressed(ImGuiKey.Space, false) && closest is { } near)
        {
            goal = near;
            target = null;
            Arrive();
        }

        var (was, from) = (at, Me);
        var keys = focused ? Keys() : Vector2.Zero;
        if (aimAt != null && keys != Vector2.Zero)
            (aimAt, busy) = (null, false);
        if (!busy)
            MovePlayer(dt, world, keys, held);
        flow = dt <= 0 || Vector2.DistanceSquared(from, Me) > 1600 ? Vector2.Zero : (Me - from) / dt;
        gait.Size = MogPainter.SizeOf(Sim.Pet.Stage);
        gait.Update(dt, Driving ? Vector2.Zero : TownView.Pace(was, at, dt));
        if (gait.Landed && gait.Run > 0.5f)
            dust.Add(at, t);
        if (reaped.Count > 0 && t - reapedAt > 1.6f)
            TellReaped();
        if (Tool != FarmTool.None && Farm.Left(Tool) == 0 && t - swing is > 0 and < 0.5f)
        {
            // Ya no queda faena de esa: suelta la herramienta.
            Toast(Loc.T("farm.done." + Tool.ToString().ToLowerInvariant()), Vg.Col(150, 220, 130), FontAwesomeIcon.CheckCircle);
            service.Sounds.Play(SoundCue.Celebrate);
            Tool = FarmTool.None;
            load = 0;
            swing = -9;
        }

        cam = Camera(min, size, 0);
        dl.PushClipRect(min, min + size, true);
        using var crop = Vg.Crop(dl);
        if (Inside)
            BarnScene(dl, cam);
        else
            Scene(dl, cam, service.Raining, hot != null ? tile : null);
        DrawStraws(dl, cam);
        DrawPops(dl, cam);
        if (busy)
        {
            if (aimAt != null)
                WorldHud.Tag(dl, min, size, new Vector2(min.X + (size.X / 2), barTop), Loc.T("farm.pond_now"), FontAwesomeIcon.Water, false);
        }
        else if (over is { } h)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            Tag(dl, cam, min, size, h, true);
        }
        else if (hot != null && !Driving)
        {
            WorldHud.Tag(dl, min, size, cam.ToScreen(FarmMap.Center(tile.Item1, tile.Item2) - new Vector2(0, 56)), TileLabel(hot), FontAwesomeIcon.Seedling, false);
        }
        else if (closest is { } c && moving <= 0 && !Driving)
        {
            Tag(dl, cam, min, size, c, false);
        }

        if (Inside)
            DrawCare(dl, cam, min, size, mousePos, onHud, held);
        WorldHud.Place(dl, min, big.Min.X, Loc.T(Inside ? "farm.barn_name" : "farm.name"), Inside ? FontAwesomeIcon.Home : FontAwesomeIcon.Tractor);
        WorldHud.DrawBig(dl, big, Big, overBig, Loc.T(Big ? "town.small_tip" : "town.big_tip"));
        DrawBar(dl, min, size, buttons, overBar);
        Fade(dl, min, size, cam, dt);
        toasts.Draw(dl, min, size, t);
        dl.PopClipRect();
    }

    private bool hoveredNow;

    internal static Vector2 Keys()
    {
        var k = Vector2.Zero;
        void Key(ImGuiKey key, VirtualKey game, Vector2 dir)
        {
            if (!ImGui.IsKeyDown(key))
                return;
            k += dir;
            Plugin.Quiet(game);
        }

        Key(ImGuiKey.LeftArrow, VirtualKey.LEFT, new Vector2(-1, 0));
        Key(ImGuiKey.RightArrow, VirtualKey.RIGHT, new Vector2(1, 0));
        Key(ImGuiKey.UpArrow, VirtualKey.UP, new Vector2(0, -1));
        Key(ImGuiKey.DownArrow, VirtualKey.DOWN, new Vector2(0, 1));
        return k;
    }

    private TownCam Camera(Vector2 min, Vector2 size, float dt)
    {
        if (Inside)
            return BarnCam(min, size, dt);
        span += ((Driving ? wanted * 1.16f : wanted) - span) * Math.Clamp(dt * 4, 0, 1);
        var k = size.Y / span;
        if (size.X / k > FarmMap.Width)
            k = size.X / FarmMap.Width;
        if (size.Y / k > FarmMap.Height - ScenePainter.VillageTop)
            k = size.Y / (FarmMap.Height - ScenePainter.VillageTop);
        var view = size / k;
        var c = Me + new Vector2(0, -20);
        var a = cam0.Follow(c, flow, dt) - (view / 2);
        a.X = Math.Clamp(a.X, 0, FarmMap.Width - view.X);
        a.Y = Math.Clamp(a.Y, ScenePainter.VillageTop, FarmMap.Height - view.Y);
        return new TownCam(min, size, a, k);
    }

    private static Thing? Under(List<Thing> things, Vector2 p)
    {
        Thing? best = null;
        var least = float.MaxValue;
        foreach (var g in things)
        {
            if (MathF.Abs(p.X - g.At.X) > g.Half || p.Y > g.At.Y + 10 || p.Y < g.At.Y - g.Height || g.Half * g.Height >= least)
                continue;
            (best, least) = (g, g.Half * g.Height);
        }

        return best;
    }

    private Thing? Closest(List<Thing> things)
    {
        Thing? best = null;
        var least = 62f;
        foreach (var g in things)
        {
            var d = g.Kind == "tractor" && Driving ? 0 : Vector2.Distance(g.Stand, at);

            // Lo de paso solo sale cuando no hay otra cosa más a mano, y el perrito cuando ya está quieto.
            if (g.Kind is "tree" or "hay" or "pond" or "stall")
                d += 26;
            if ((g.Kind == "tree" && Farm.Shaken((int)g.Data!)) || (g.Kind == "dog" && (dogRun > 0.1f || dogMood != DogMood.Follow)))
                continue;
            if (d < least)
                (best, least) = (g, d);
        }

        return best;
    }

    private void Scene(ImDrawListPtr dl, TownCam cam, bool raining, (int Col, int Row)? hot)
    {
        ScenePainter.Farm(dl, cam, Farm, t, raining);
        if (Tool != FarmTool.None)
        {
            if (Driving)
            {
                var p = tractor - new Vector2(tractorFace * 88 * TractorSize, 0);
                var (col, row) = FarmMap.TileAt(p);
                foreach (var r in WorkRows(row, p.Y))
                {
                    if (Farm.Tile(col, r) is { } x)
                        ScenePainter.FieldMark(dl, cam, col, r, Farm.Needs(x, Tool), t);
                }
            }
            else if (hot is { } h && Farm.Tile(h.Col, h.Row) is { } x)
            {
                ScenePainter.FieldMark(dl, cam, h.Col, h.Row, Farm.Needs(x, Tool), t);
            }
        }

        DrawMarker(dl, cam);

        var list = new List<(float Y, Action Draw)>();
        void Add(float x, float y, float half, float height, Action draw)
        {
            if (cam.Sees(x, y, half, height))
                list.Add((y, draw));
        }

        foreach (var p in FarmMap.Places)
            Add(p.X, p.Y, p.Half + 60, p.Height + 70, () => ScenePainter.FarmBuilding(dl, cam, p, Farm, p.Id == "mill" ? t + millSpin : t));
        for (var i = 0; i < FarmMap.Props.Length; i++)
        {
            var (p, n) = (FarmMap.Props[i], i);
            var half = p.Kind == "hay" ? 34 : p.Size;
            var squash = p.Kind == "hay" && p.X < 1300 ? HaySquash("farm") : 0;
            Add(p.X, p.Y, half, half * 1.7f, () =>
            {
                var own = Shaky(cam, n);
                ScenePainter.FarmProp(dl, own, p, t, squash);
                if (p.Kind is "oak" or "sakura" && !Farm.Shaken(n))
                    ScenePainter.TreeApples(dl, own, p, t);
            });
        }

        Add(FarmMap.Kennel.X, FarmMap.Kennel.Y, 62, 80, () => ScenePainter.Kennel(dl, cam, FarmMap.Kennel, t));
        Add(FarmMap.Board.X, FarmMap.Board.Y, 56, 110, () => ScenePainter.FarmBoard(dl, cam, Farm, t));
        Add(FarmMap.Bell.X, FarmMap.Bell.Y, 40, 96, () => ScenePainter.DinnerBell(dl, cam, FarmMap.Bell, t - bellAt, t));
        foreach (var (id, kind, p) in Farm.Forage)
        {
            if (!Farm.Data.Foraged.Contains(id))
                Add(p.X, p.Y, 20, 40, () => ScenePainter.Forage(new Vg(dl, cam.ToScreen(p), cam.Scale), kind, t + id));
        }

        Add(dogAt.X, dogAt.Y, 40, 60, () => DrawDog(dl, cam));

        // Valla del prado, a tramos para no dibujar lo que no se ve.
        for (var x = FarmMap.MeadowLeft; x < FarmMap.MeadowRight - 10; x += 165)
        {
            var (x0, x1) = (x, MathF.Min(x + 165, FarmMap.MeadowRight));
            Add((x0 + x1) / 2, FarmMap.MeadowBottom, 90, 40, () => ScenePainter.FarmFence(dl, cam, x0, x1, FarmMap.MeadowBottom, t));
        }

        for (var i = 0; i < 6; i++)
        {
            var y = FarmMap.MeadowBottom - 1 - (i * 40);
            var next = i == 5 ? 0 : 40;
            Add(FarmMap.MeadowRight, y, 12, 84, () => ScenePainter.FarmPost(dl, cam, FarmMap.MeadowRight, y, next, t));
        }

        // Las barreras del tractor, a trozos para que se pueda andar por delante y por detrás.
        var bump = Math.Clamp(1 - ((t - bumpAt) / 0.6f), 0, 1);
        foreach (var (a, b) in FarmMap.Barriers)
        {
            const int parts = 3;
            for (var i = 0; i < parts; i++)
            {
                var (p, q, n) = (Vector2.Lerp(a, b, i / (float)parts), Vector2.Lerp(a, b, (i + 1) / (float)parts), i);
                Add(q.X, MathF.Max(p.Y, q.Y), 40, 70, () => ScenePainter.Barrier(dl, cam, p, q, n == 0, n == parts - 1, bump, t));
            }
        }

        foreach (var (p, way) in FarmMap.Signs)
            Add(p.X, p.Y, 34, 116, () => ScenePainter.NoTractorSign(dl, cam, p, way, bump, t));

        Add(FarmMap.Trough.X, FarmMap.Trough.Y, 66, 50, () => ScenePainter.Trough(dl, cam, FarmMap.Trough, Farm.Data.Trough / Farm.TroughRoom, t));
        Add(FarmMap.Scarecrow.X, FarmMap.Scarecrow.Y, 56, 140, () => ScenePainter.Scarecrow(dl, cam, Farm.Data.ScareHat, t - hatAt < 0.7f ? (t - hatAt) / 0.7f : 0, t));
        if (Farm.NextRow != null)
            Add(RowSpot.X, RowSpot.Y, 30, 56, () => ScenePainter.RowSign(dl, cam, RowSpot, t));
        for (var row = 0; row < Farm.Rows; row++)
        {
            for (var col = 0; col < FarmCatalog.Columns; col++)
            {
                if (Farm.Tile(col, row) is not { Ground: FarmGround.Sown } tile || FarmCatalog.Crop(tile.Crop) is not { } crop)
                    continue;
                var c = FarmMap.Center(col, row);
                var seed = (row * 31) + col;
                Add(c.X, c.Y + 20, 50, 70, () => RanchPainter.FieldCrop(new Vg(dl, cam.ToScreen(c + new Vector2(0, 20)), cam.Scale), crop.Id, Math.Clamp(tile.Grown / crop.Hours, 0, 1), t, seed));
            }
        }

        foreach (var c in critters)
        {
            if (!c.In)
                Add(c.At.X, c.At.Y, 60, 100, () => DrawCritter(dl, cam, c));
        }

        foreach (var c in crows)
            DrawCrow(dl, cam, c, Add);
        list.Add((tractor.Y + 0.1f, () => DrawTractor(dl, cam)));
        if (!Driving)
            list.Add(((Jumping ? HayTop.Y + 12 : at.Y) + 0.2f, () => DrawMoogle(dl, cam)));
        foreach (var (_, draw) in list.OrderBy(x => x.Y))
            draw();
        DrawStick(dl, cam);
        DrawFalling(dl, cam);
        DrawPuffs(dl, cam);
        ScenePainter.VillageLight(dl, cam, t, raining, raining && Seasons.Now == Season.Winter);
        DrawStone(dl, cam);
        Bubbles(dl, cam);
    }

    private void DrawMarker(ImDrawListPtr dl, TownCam cam)
    {
        if (marker is not { } m)
            return;
        var k = MathF.Min(1, (t - markerAt) * 2.4f);
        new Vg(dl, cam.ToScreen(m), cam.Scale).Ellipse(0, 0, 5 + (k * 13), 2.4f + (k * 6), 0, Vg.Col(255, 255, 255, (int)(230 * (1 - (k * 0.6f)))), 2.2f);
        if (target == null)
            marker = null;
    }

    /// <summary>Encima de cada animal: lo que tiene listo, o que quiere mimos. Si están en el granero, el aviso va sobre el tejado.</summary>
    private void Bubbles(ImDrawListPtr dl, TownCam cam)
    {
        if (!Inside && critters.FirstOrDefault(c => c.In && c.Data.Ready) is { } first && cam.Sees(604, 130, 30, 60))
            Bubble(dl, cam.ToScreen(new Vector2(604, 104 + (MathF.Sin(t * 3) * 3))), cam.Scale, v => RanchPainter.Product(v, FarmCatalog.Beast(first.Data.Kind)!.Product, t));
        foreach (var c in critters)
        {
            if (c.In != Inside)
                continue;
            if (!cam.Sees(c.At.X, c.At.Y, 30, 110) || t - c.Joy < 1.6f)
                continue;
            var up = RanchPainter.BeastHeight(c.Data.Kind) + 22 + (MathF.Sin((t * 3) + c.Data.Id) * 3);
            if (c.Data.Ready)
                Bubble(dl, cam.ToScreen(c.At - new Vector2(0, up)), cam.Scale, v => RanchPainter.Product(v, FarmCatalog.Beast(c.Data.Kind)!.Product, t));
            else if (Farm.Hungry)
                Bubble(dl, cam.ToScreen(c.At - new Vector2(0, up)), cam.Scale, v => RanchPainter.FeedSack(v.At(Vector2.Zero, 0, 0.8f), t));
            else if (!Farm.PettedToday(c.Data) && !Asleep(c))
                Bubble(dl, cam.ToScreen(c.At - new Vector2(0, up)), cam.Scale * 0.8f, v => v.Heart(0, 0, 14, Vg.Col(240, 96, 120)));
        }
    }

    /// <summary>Un globito blanco con un dibujo.</summary>
    private static void Bubble(ImDrawListPtr dl, Vector2 p, float scale, Action<Vg> art)
    {
        var v = new Vg(dl, p, Math.Clamp(scale, 0.55f, 1.5f));
        var line = Vg.Col(120, 84, 92);
        v.Tri(-5, 12, 5, 12, 0, 20, Vg.Col(255, 252, 244), line, 1.4f);
        v.Circle(0, 0, 15, Vg.Col(255, 252, 244), line, 1.6f);
        v.Tri(-4, 12, 4, 12, 0, 18, Vg.Col(255, 252, 244));
        art(v.At(Vector2.Zero, 0, 0.52f));
    }

    private void DrawCritter(ImDrawListPtr dl, TownCam cam, Critter c)
    {
        var v = new Vg(dl, cam.ToScreen(c.At), cam.Scale);
        v.Stretch *= new Vector2(c.Face, 1);
        var joy = Math.Clamp(1.2f - (t - c.Joy), 0, 1);
        var asleep = Asleep(c);
        if (c.In && music && !asleep && !c.Moving && care != c)
            joy = MathF.Max(joy, 0.36f);
        var mine = care == c;
        RanchPainter.Beast(v, c.Data.Kind, new BeastPose(c.Step, c.Moving, mine ? t - bite < 1.5f : c.Eating && !c.Moving, asleep, c.Data.Ready, joy, mine && purr > 0), t, c.Data.Id);
        if (mine)
            DrawCareOn(v, c);
    }

    private void DrawCrow(ImDrawListPtr dl, TownCam cam, Crow c, Action<float, float, float, float, Action> add)
    {
        var p = c.At;
        var fly = c.Off != null;
        if (c.Off is { } off)
        {
            var k = t - off;
            p += new Vector2(c.Dir * k * 190, -k * (60 + (k * 90)));
        }
        else if (t - c.Since < 1)
        {
            var k = 1 - (t - c.Since);
            p += new Vector2(-c.Dir * k * 120, -k * k * 170);
            fly = true;
        }

        var q = p;
        add(p.X, MathF.Max(p.Y, c.At.Y) + 6, 30, 260, () => ScenePainter.Crow(new Vg(dl, cam.ToScreen(q), cam.Scale * 0.9f), t + c.Since, fly, c.Dir));
    }

    private MogLook Look()
    {
        var look = plugin.Service.Look();
        return look.Stage == Stage.Egg ? look with { Stage = Stage.Baby } : look;
    }

    private void DrawTractor(ImDrawListPtr dl, TownCam cam)
    {
        var go = Driving && moving > 0;
        var look = TractorLook.Of(Farm);
        var kind = Driving ? Tool : FarmTool.None;
        var jolt = t - crankAt < 0.7f ? MathF.Sin(t * 46) * 3 * (1 - ((t - crankAt) / 0.7f)) : 0;
        var v = new Vg(dl, cam.ToScreen(tractor + new Vector2(jolt, 0)), cam.Scale * TractorSize);
        v.Stretch *= new Vector2(tractorFace, 1);
        var night = ScenePainter.Hour is < 6.5f or > 19;
        var width = Driving ? Farm.Width(Tool) : 0;
        if (width > 1)
        {
            // El apero coge más surcos: brazos con más rejas (o aspersores) a los lados.
            var p = tractor - new Vector2(tractorFace * 88 * TractorSize, 0);
            var row = FarmMap.TileAt(p).Row;
            foreach (var r in WorkRows(row, p.Y).Where(r => r < row))
                RanchPainter.Arm(v.At(new Vector2(-88, (r - row) * FarmMap.TileH / TractorSize)), look, kind, roll, t, go, (row - r) * FarmMap.TileH / TractorSize);
        }

        RanchPainter.Tractor(v, look, kind, roll, t, go, load, loadCrop, Driving ? d => MogPainter.Draw(d.At(Vector2.Zero, 0, Body / TractorSize), Look(), DriverPose(), t) : null, Driving && night);
        if (width > 1)
        {
            var p = tractor - new Vector2(tractorFace * 88 * TractorSize, 0);
            var row = FarmMap.TileAt(p).Row;
            foreach (var r in WorkRows(row, p.Y).Where(r => r > row))
                RanchPainter.Arm(v.At(new Vector2(-88, (r - row) * FarmMap.TileH / TractorSize)), look, kind, roll, t, go, (row - r) * FarmMap.TileH / TractorSize);
        }
    }

    private MogPose DriverPose()
    {
        var pose = MogAnimator.Gaze(MogAnimator.Standing(t, Sim.Pet, false), 0.8f);
        if (moving > 0)
        {
            pose.Bob = MathF.Abs(MathF.Sin(roll * 3)) * 1.6f;
            pose.Mouth = Mouth.Open;
            pose.Eyes = MogAnimator.Blinking(t) ? Eyes.Closed : Eyes.Open;
        }

        return pose;
    }

    private void DrawMoogle(ImDrawListPtr dl, TownCam cam)
    {
        var pose = gait.Pose(MogAnimator.Gaze(MogAnimator.Standing(t, Sim.Pet, false), face * 0.8f), Sim.Pet);
        dust.Draw(dl, cam, t);

        // Salta la valla del prado al cruzarla.
        var hop = 0f;
        var (off, flip) = HopOffset();
        if (!Inside && at.X > FarmMap.MeadowLeft - 16 && at.X < FarmMap.MeadowRight + 16)
            hop = MathF.Max(hop, 1 - (MathF.Abs(at.Y - FarmMap.MeadowBottom) / 26));
        if (!Inside && at.Y > FarmMap.MeadowBottom - 214 && at.Y < FarmMap.MeadowBottom + 10)
            hop = MathF.Max(hop, 1 - (MathF.Abs(at.X - FarmMap.MeadowRight) / 34));
        hop = MathF.Sin(MathF.Max(0, hop) * MathF.PI / 2) * 40;
        var v = new Vg(dl, cam.ToScreen(at), cam.Scale * Body);
        if (Jumping)
        {
            pose.Eyes = Eyes.Happy;
            pose.Mouth = Mouth.Open;
            pose.Wing = MathF.Sin(t * 26) * 0.6f;
        }
        else
        {
            v.Ellipse(0, 1, 23 - (hop * 0.15f), 6, Vg.Col(20, 20, 40, 70));
        }

        if (care != null && purr > 0)
            pose.Eyes = Eyes.Happy;

        // La voltereta gira alrededor de la barriga.
        var (sn, cs) = MathF.SinCos(flip);
        var belly = new Vector2(0, -30);
        var m = v.At((off / Body) + new Vector2(0, -hop / Body) + belly - new Vector2(-belly.Y * sn, belly.Y * cs), flip);
        var look = Look();
        MogPainter.Draw(m, look, pose, t);
        if (Tool == FarmTool.None)
            return;
        var hands = MogPainter.HandsAt(look, pose);
        var hand = face > 0 ? hands.Right : hands.Left;
        var k = t - swing;
        var turn = k < 0.35f ? MathF.Sin(k / 0.35f * MathF.PI) * 1.1f : 0;
        var tool = m.At(hand);
        tool.Stretch *= new Vector2(face, 1);
        RanchPainter.Tool(tool.At(Vector2.Zero, 0.15f + turn), Tool, Farm.Data.Seed, k < 0.6f, t);
        m.Circle(hand.X, hand.Y, hands.R, MogPainter.FurColors(look.Fur, t).Fur, MogPainter.Line, 1.6f);
    }

    private void DrawPops(ImDrawListPtr dl, TownCam cam)
    {
        pops.RemoveAll(p => t - p.Start > 1.4f || p.Start - t > 5);
        foreach (var p in pops)
        {
            var k = (t - p.Start) / 1.4f;
            if (k < 0)
                continue;
            var up = 1 - MathF.Pow(1 - MathF.Min(1, k * 1.6f), 3);
            var q = cam.ToScreen(p.At - new Vector2(0, 46 + (up * 52)));
            p.Art(new Vg(dl, q, cam.Scale * (0.6f + (0.25f * up)) * (k > 0.75f ? (1 - k) * 4 : 1)));
            if (p.Text.Length == 0)
                continue;
            var h = ImGui.GetTextLineHeight();
            var a = q + new Vector2((18 * cam.Scale) + 3, -h / 2);
            var fade = MathF.Min(1, (1 - k) * 3);
            dl.AddText(a + Vector2.One, Vg.Col(30, 20, 40, (int)(255 * fade)), p.Text);
            dl.AddText(a, Vg.Col(255, 246, 200, (int)(255 * fade)), p.Text);
        }
    }

    private void Tag(ImDrawListPtr dl, TownCam cam, Vector2 min, Vector2 size, Thing g, bool hovered)
    {
        var icon = FunIcon(g) ?? g.Kind switch
        {
            "beast" => FontAwesomeIcon.Heart,
            "trough" => FontAwesomeIcon.Utensils,
            "tractor" => Farm.Drives ? FontAwesomeIcon.Tractor : FontAwesomeIcon.Wrench,
            "gate" => FontAwesomeIcon.SignInAlt,
            _ => g.Id switch { "garage" => FontAwesomeIcon.Wrench, "market" => FontAwesomeIcon.Coins, "field" => FontAwesomeIcon.ExpandArrowsAlt, "silo" => FontAwesomeIcon.BoxOpen, "mill" => FontAwesomeIcon.Utensils, _ => FontAwesomeIcon.DoorOpen },
        };
        WorldHud.Tag(dl, min, size, cam.ToScreen(g.At - new Vector2(0, MathF.Min(g.Height, 118) + (g.Kind == "beast" ? 40 : 8))), Label(g), icon, hovered, Driving ? null : (cam.ToScreen(at - (new Vector2(26, 82) * Body)), cam.ToScreen(at + (new Vector2(26, 6) * Body))), barTop);
    }

    // ---------------- La barra de faenas ----------------

    private readonly record struct BarButton(Vector2 Min, Vector2 Max, string Id, Action Click);

    private static readonly FarmTool[] Tools = { FarmTool.Plow, FarmTool.Sow, FarmTool.Water, FarmTool.Harvest };

    /// <summary>Botones de la barra: las cuatro faenas y el tractor; con la siembra elegida, encima, las semillas.</summary>
    private List<BarButton> BarButtons(Vector2 min, Vector2 size)
    {
        var s = ImGuiHelpers.GlobalScale;
        var list = new List<BarButton>();
        var gap = 5 * s;
        var side = MathF.Min(Math.Clamp(size.Y * 0.17f, 29 * s, 44 * s), (size.X - (20 * s) - (gap * 4)) / 5);
        var total = care != null ? 4 : Inside ? 1 : 5;
        var x = min.X + ((size.X - (side * total) - (gap * (total - 1))) / 2);
        var y = min.Y + size.Y - side - (9 * s);
        void Put(string id, Action click)
        {
            list.Add(new BarButton(new Vector2(x, y), new Vector2(x + side, y + side), id, click));
            x += side + gap;
        }

        if (care != null)
        {
            foreach (var tool in Enum.GetValues<CareTool>())
                Put("care:" + tool, () => careTool = tool);
            Put("care:done", EndCare);
            return list;
        }

        if (Inside)
        {
            // En la esquina, para no pisar el felpudo.
            x = min.X + size.X - side - (9 * s);
            Put("barn:out", LeaveBarn);
            return list;
        }

        foreach (var tool in Tools)
            Put(tool.ToString(), () => Pick(tool));
        Put("tractor", () =>
        {
            if (Driving || Vector2.Distance(at, tractor) < 90)
                Mount();
            else
                WalkTo("tractor");
        });
        if (Tool != FarmTool.Sow)
            return list;
        var crops = FarmCatalog.Crops.Where(c => c.Level <= Farm.Level).ToList();

        // Las semillas, en una fila si caben: así no tapan el campo.
        gap = 3 * s;
        var small = Math.Clamp(((size.X - (16 * s)) / crops.Count) - gap, 22 * s, MathF.Min(34 * s, MathF.Max(side, 30 * s)));
        var per = Math.Max(1, (int)(((size.X - (16 * s)) / (small + gap)) + 0.01f));
        var rows = (crops.Count + per - 1) / per;
        for (var i = 0; i < crops.Count; i++)
        {
            var crop = crops[i];
            var (col, row) = (i % per, i / per);
            var count = Math.Min(per, crops.Count - (row * per));
            var px = min.X + ((size.X - (count * (small + gap)) + gap) / 2) + (col * (small + gap));
            var py = y - (24 * s) - ImGui.GetTextLineHeight() - ((rows - row) * (small + gap));

            // Con poca altura van arriba, para que no tapen al moogle.
            if (size.Y < 250 * s)
                py = min.Y + ImGui.GetTextLineHeight() + (19 * s) + (row * (small + gap));
            list.Add(new BarButton(new Vector2(px, py), new Vector2(px + small, py + small), "seed:" + crop.Id, () => Farm.Data.Seed = crop.Id));
        }

        return list;
    }

    /// <summary>Un número en la esquina de un botón de la barra.</summary>
    private static void Count(ImDrawListPtr dl, BarButton b, int n, uint col)
    {
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        var text = n.ToString();
        var w = MathF.Max(line, ImGui.CalcTextSize(text).X + (6 * s));
        var a = new Vector2(b.Max.X - w + (4 * s), b.Min.Y - (5 * s));
        dl.AddRectFilled(a, a + new Vector2(w, line), col, line / 2);
        dl.AddText(a + new Vector2((w - ImGui.CalcTextSize(text).X) / 2, 0), Vg.Col(255, 255, 255), text);
    }

    private void ExtraIcon(Vg v, string id)
    {
        switch (id)
        {
            case "care:Hand":
                Paw(v.At(new Vector2(0, 2), -0.1f, 1.05f));
                break;
            case "care:Brush":
                Brush(v.At(Vector2.Zero, 0, 0.94f));
                break;
            case "care:Apple":
                RanchPainter.Apple(v.At(new Vector2(0, 1), 0, 1.05f), false);
                break;
            default:
                ScenePainter.DoorIcon(v);
                break;
        }
    }

    /// <summary>Por dónde empieza la barra de faenas: los letreros no bajan de ahí.</summary>
    private float barTop;

    private void DrawBar(ImDrawListPtr dl, Vector2 min, Vector2 size, List<BarButton> buttons, int over)
    {
        var s = ImGuiHelpers.GlobalScale;
        var line = ImGui.GetTextLineHeight();
        for (var i = 0; i < buttons.Count; i++)
        {
            var b = buttons[i];
            var side = b.Max.X - b.Min.X;
            var seed = b.Id.StartsWith("seed:", StringComparison.Ordinal) ? b.Id[5..] : null;
            var tool = seed == null && Enum.TryParse<FarmTool>(b.Id, out var parsed) ? parsed : FarmTool.None;
            var extra = b.Id.Contains(':') && seed == null;
            var on = extra ? b.Id == "care:" + careTool : seed != null ? Farm.Data.Seed == seed : b.Id == "tractor" ? Driving : Tool == tool;
            var hot = over == i;
            UiKit.Plate(dl, b.Min, b.Max, on ? UiKit.ChosenColor : UiKit.BeamColor, (uint)(41 + i), on || hot ? Vg.Col(255, 226, 120) : Vg.Col(255, 210, 80, 170), on || hot ? 2.4f : 1.4f, 9, 0.6f);
            var v = new Vg(dl, (b.Min + b.Max) / 2, side / 50);
            if (extra)
                ExtraIcon(v, b.Id);
            else if (seed != null)
                RanchPainter.CropIcon(v, seed, t);
            else if (b.Id == "tractor")
                RanchPainter.Tractor(v.At(new Vector2(0, 17), 0, 0.33f), TractorLook.Of(Farm), FarmTool.None, Driving ? roll : 0, t, false);
            else
                RanchPainter.ToolIcon(v, tool, Farm.Data.Seed, t);

            if (b.Id == "care:Apple")
                Count(dl, b, Farm.Data.Apples, Vg.Col(96, 160, 84));

            // Casillas que esperan esa faena.
            if (tool != FarmTool.None && Farm.Left(tool) is > 0 and var left)
                Count(dl, b, left, Vg.Col(214, 78, 84));

            if (!hot)
                continue;
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (extra)
                UiKit.WrapTip(Loc.T(b.Id switch { "care:Hand" => "farm.care_hand_t", "care:Brush" => "farm.care_brush_t", "care:Apple" => "farm.care_apple_t", "care:done" => "farm.care_done", _ => "farm.barn_out" }));
            else if (seed != null && FarmCatalog.Crop(seed) is { } c)
                UiKit.WrapTip(Loc.T(c.NameKey) + "\n" + Loc.T("farm.crop_tip", c.Seed, Hours(c.Hours), c.Price, c.Feed));
            else if (b.Id == "tractor")
                UiKit.WrapTip(Loc.T(Driving ? "farm.get_off" : Farm.Drives ? "farm.get_on" : "farm.crank_tip"));
            else
                UiKit.WrapTip(Loc.T("farm.tool." + b.Id.ToLowerInvariant()) + "\n" + Loc.T("farm.tool." + b.Id.ToLowerInvariant() + ".d"));
        }

        // Qué se está haciendo, encima de la barra.
        if (Tool == FarmTool.None)
            return;
        var say = Loc.T("farm.tool." + Tool.ToString().ToLowerInvariant());
        if (Tool == FarmTool.Sow && FarmCatalog.Crop(Farm.Data.Seed) is { } now)
            say += " " + Loc.T(now.NameKey).ToLowerInvariant();
        say = UiKit.WrapToWidth(say, size.X - (40 * s))[0];
        var ts = ImGui.CalcTextSize(say);
        var p = new Vector2(min.X + ((size.X - ts.X) / 2), buttons[0].Min.Y - line - (13 * s));
        dl.AddRectFilled(p - new Vector2(9, 3) * s, p + ts + (new Vector2(9, 3) * s), Vg.Col(40, 32, 56, 215), 8 * s);
        dl.AddText(p, Vg.Col(255, 246, 220), say);
    }
}
