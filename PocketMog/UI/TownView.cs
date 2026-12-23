using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Algo que ha hecho el jugador en el pueblo y que atiende la ventana: hablar con alguien, entrar en un sitio, usar algo...</summary>
public readonly record struct TownEvent(string Kind, string Id);

/// <summary>
/// El pueblo en el que se pasea: cámara que sigue al moogle, vecinos que van y vienen, cosas del suelo, puertas y el interior de casas y
/// negocios. Se anda pulsando en el suelo (o dejando pulsado) y con las flechas; pulsar en algo lleva al moogle hasta allí y lo usa.
/// </summary>
public sealed partial class TownView
{
    private const float Body = 0.8f;
    private const float Speed = 160;
    private const float Rush = 255;
    private const float Stroll = 48;

    /// <summary>Lo que corre un vecino que va a algún sitio.</summary>
    private const float Errand = 74;

    private readonly Plugin plugin;
    private readonly Random rng = new();
    private readonly PetData calm = new() { Happiness = 80 };

    public TownView(Plugin plugin) => this.plugin = plugin;

    public TownDialogue Talk { get; } = new();

    public Queue<TownEvent> Events { get; } = new();

    /// <summary>Habitación en la que está (nulo: en la calle).</summary>
    public string? Inside { get; private set; }

    /// <summary>Se ve en grande (lo guarda la ventana, que es la que cambia de tamaño).</summary>
    public bool Big { get; set; }

    public bool BigClicked { get; private set; }

    /// <summary>El ratón está sobre la escena: la rueda acerca o aleja y no mueve la ventana.</summary>
    public bool Hovered => hoveredFrame >= ImGui.GetFrameCount() - 1;

    /// <summary>Se está hablando o cambiando de sitio: el clic no es para andar.</summary>
    private bool Busy => Talk.Open || fade > 0;

    private PetSim Sim => plugin.Service.Sim;

    private TownSim Town => Sim.Town;

    private float last;
    private float t;
    private int hoveredFrame = -10;

    // El moogle.
    private Vector2 at;
    private Vector2 street;
    private bool placed;
    private float face = 1;
    private readonly Gait gait = new();
    private readonly StepDust dust = new();
    private readonly Stride stride = new();
    private float moving;
    private readonly List<Vector2> path = new();
    private Thing? goal;
    private bool steering;
    private float steered = -9;
    private Vector2 heading;
    private float pressedAt = -9;
    private float stuck;
    private float least;
    private int tries;
    private float chase;
    private Vector2? marker;
    private float markerAt;

    // La cámara.
    private readonly ChaseCam cam0 = new();
    private Vector2 flow;
    private float span = 470;
    private float wanted = 470;

    // El paso de un sitio a otro.
    private float fade;
    private Action? pending;

    private float bell = -9;

    /// <summary>Cuándo se ha tocado la campanilla de un local para que venga su dueño.</summary>
    private float called = -9;

    /// <summary>Una cosa con la que se puede hacer algo, en el sitio en el que se está.</summary>
    private readonly record struct Thing(string Kind, string Id, Vector2 At, float Half, float Height, Vector2 Stand, int Index = 0, object? Data = null)
    {
        public bool Same(Thing o) => Kind == o.Kind && Id == o.Id && Index == o.Index;
    }

    private sealed class Walker
    {
        public required NeighborDef Def { get; init; }

        public required MogLook Look { get; init; }

        public Vector2 At;
        public Vector2 Was;
        public float Face;
        public Gait Gait { get; } = new();
        public float Wait;

        /// <summary>Lo que lleva parado mirándote y lo que lleva sin avanzar.</summary>
        public float Stare;
        public float Stuck;

        /// <summary>Se ha apartado de su camino para rodear a alguien.</summary>
        public bool Strayed;
        public float Least = float.MaxValue;
        public bool Moving;
        public readonly List<Vector2> Path = new();

        /// <summary>Lo que va diciendo por la calle.</summary>
        public string? Line;
        public float LineAt = -99;

        /// <summary>Edificio en el que está metido (nulo: en la calle) y su sitio dentro.</summary>
        public string? In;
        public Vector2 RoomAt;

        /// <summary>Lo que le toca hacer ahora y cuándo se pondrá con lo siguiente (cada uno sale a su tiempo).</summary>
        public TownStay Stay;
        public float Due = -1;

        /// <summary>Va andando a meterse en un edificio, o hacia el sitio que le toca.</summary>
        public string? Entering;
        public bool Bound;

        /// <summary>Le han llamado: se queda en la habitación hasta que tu moogle se vaya.</summary>
        public bool Called;

        /// <summary>Por dónde anda, en la calle o en la habitación.</summary>
        public Vector2 Here => In == null ? At : RoomAt;
    }

    private readonly List<Walker> walkers = new();

    /// <summary>El puesto del bazar, y quien lo atiende: no se mueve de detrás del mostrador.</summary>
    private const string Stall = "bazaar";
    private readonly Walker keeper = new() { Def = OrderCatalog.Vendor, Look = LookOf(OrderCatalog.Vendor), In = Stall, Face = 1, Stay = new TownStay("work", Stall), RoomAt = TownRooms.Get(Stall).Host };

    /// <summary>Un vecino, o quien atiende el bazar.</summary>
    private Walker? Person(string id) => id == keeper.Def.Id ? keeper : id == sailor.Def.Id ? sailor : id == nurse.Def.Id ? nurse : walkers.FirstOrDefault(w => w.Def.Id == id);

    private sealed class Chick
    {
        public Vector2 At;
        public Vector2 To;
        public float Scare = -9;
        public float Face = 1;
        public ErrandData? Errand;
    }

    private readonly Dictionary<ErrandData, Chick> chicks = new();

    private readonly record struct Pop(Vector2 At, string Kind, float Start, string Text);

    private readonly List<Pop> pops = new();

    private readonly ToastList toasts = new();

    public static MogLook LookOf(NeighborDef nb) => new(Stage.Adult, nb.Form, nb.Fur, nb.Pom, nb.Wings, nb.Hat, nb.Accessory) { Body = BodyType.Round, Outfit = nb.Outfit };

    /// <summary>Color de cada vecino: la placa de su nombre y sus botones.</summary>
    public static uint ColorOf(string neighbor) => neighbor switch
    {
        "pukla" => Vg.Col(226, 122, 74),
        "mogtaro" => Vg.Col(110, 156, 80),
        "kupalo" => Vg.Col(84, 122, 190),
        "momimo" => Vg.Col(214, 100, 160),
        "pomkin" => Vg.Col(58, 154, 154),
        "moppo" => Vg.Col(160, 96, 190),
        "mogferro" => Vg.Col(178, 86, 66),
        "relikupo" => Vg.Col(150, 116, 72),
        TownMap.Stallkeeper => Vg.Col(206, 62, 78),
        SeaCatalog.Sailor => Vg.Col(44, 96, 150),
        SeaCatalog.Nurse => Vg.Col(226, 104, 122),
        _ => Vg.Col(196, 140, 60),
    };

    public static NeighborDef Neighbor(string id) => id == TownMap.Stallkeeper ? OrderCatalog.Vendor : id == SeaCatalog.Sailor ? OrderCatalog.Sailor : id == SeaCatalog.Nurse ? OrderCatalog.Nurse : OrderCatalog.Neighbors.First(n => n.Id == id);

    /// <summary>Un aviso arriba de la escena: premios, corazones...</summary>
    public void Toast(string text, uint color, FontAwesomeIcon icon) => toasts.Add(text, color, icon, t);

    // ---------------- Entrar y salir ----------------

    /// <summary>Entra en un edificio (o en una sala del museo) con un fundido.</summary>
    public void Enter(string room)
    {
        if (fade > 0 || !TownRooms.Exists(room))
            return;
        Go(() =>
        {
            if (Inside == null)
                street = at;
            Put(room);
        });
    }

    private void Put(string room)
    {
        var from = Inside;
        Inside = room;
        if (room == "cabin")
            sailor.In = room;
        var r = TownRooms.Get(room);
        at = r.Entry;

        // Al volver de una sala del museo, se sale por su puerta.
        if (from != null && r.Spots.FirstOrDefault(s => TownRooms.Exists("museum_" + s.Id.Replace("wing_", string.Empty)) && from == "museum_" + s.Id.Replace("wing_", string.Empty)) is { } door)
            at = r.Nearest(new Vector2(door.X, door.Y + 16));
        cam0.Reset();
        if (room == Stall)
        {
            // Los que estaban mirando el puesto siguen ahí cuando se ve de cerca.
            foreach (var w in walkers.Where(w => w.In == null && w.Stay.Spot == Stall && Vector2.Distance(w.At, TownMap.Building(Stall)!.Door) < 190).Take(3))
            {
                w.Path.Clear();
                w.Bound = false;
                Settle(w, Stall, false);
            }
        }

        Town.Visit(room);
        if (from == null)
            Events.Enqueue(new TownEvent("arrive", room));
    }

    /// <summary>Sale a la calle, o de una sala del museo al vestíbulo.</summary>
    public void Leave()
    {
        if (Inside == null || fade > 0)
            return;
        Talk.Close();
        if (TownRooms.Get(Inside).Back is { } back)
        {
            Go(() => Put(back));
            return;
        }

        Go(() =>
        {
            Events.Enqueue(new TownEvent("left", Inside!));
            Inside = null;
            at = TownMap.Nearest(street, Town.Data.Works);
            cam0.Reset();
        });
    }

    /// <summary>Sale de su casa o de su huerto: aparece delante de la puerta.</summary>
    public void StepOut(string from)
    {
        if (TownMap.Building(from) is not { } b || Busy)
            return;
        Outside(() =>
        {
            path.Clear();
            stride.Stop();
            goal = null;
            marker = null;
            at = TownMap.Nearest(b.Door + new Vector2(0, 10), Town.Data.Works);
            placed = true;
            cam0.Reset();
        });
    }

    /// <summary>Lleva al moogle hasta la puerta de un sitio (desde el mapa del menú).</summary>
    public void WalkTo(string building)
    {
        if (TownMap.Building(building) is not { } b || Busy)
            return;
        Outside(() => Head(BuildingThing(b)));
    }

    /// <summary>Lo mismo, hasta un vecino que esté por la calle o hasta donde se haya metido.</summary>
    public void WalkToNeighbor(string id)
    {
        if (Busy)
            return;
        if (id == SeaCatalog.Nurse)
        {
            WalkTo("conch");
            return;
        }

        if (id == SeaCatalog.Sailor)
        {
            if (HarborOpen && Inside != "cabin")
                Outside(() => Head(NeighborThing(sailor)));
            return;
        }

        if (walkers.Count == 0)
            PlanWalkers(0);
        if (walkers.FirstOrDefault(w => w.Def.Id == id) is not { } w)
            return;
        if (w.In != null)
        {
            WalkTo(w.In);
            return;
        }

        Outside(() => Head(NeighborThing(w)));
    }

    /// <summary>Lo mismo, hasta algo de la calle: un sitio que mirar, una pista, algo roto...</summary>
    public void WalkToThing(string kind, string id)
    {
        if (Busy)
            return;
        Outside(() =>
        {
            if (Things().Where(g => g.Kind == kind && g.Id == id).Cast<Thing?>().FirstOrDefault() is { } g)
                Head(g);
        });
    }

    /// <summary>Lo que hace andando desde donde está; si queda lejísimos, aparece ya cerca y anda solo el final.</summary>
    private const float FarAway = 1150;

    private void Head(Thing to)
    {
        goal = to;
        Route(to.Stand);
        if (Left() <= FarAway)
            return;

        // Desde el final del camino hacia atrás, hasta quedar a unos pasos.
        var rest = 280f;
        var spot = path[^1];
        for (var i = path.Count - 2; i >= 0 && rest > 0; i--)
        {
            var leg = Vector2.Distance(spot, path[i]);
            spot = leg <= rest ? path[i] : Vector2.Lerp(spot, path[i], rest / leg);
            rest -= leg;
        }

        if (path.Count == 1)
            spot = Vector2.Lerp(path[0], at, MathF.Min(1, rest / MathF.Max(1, Vector2.Distance(at, path[0]))));
        void There()
        {
            at = TownMap.Nearest(spot, Town.Data.Works);
            cam0.Reset();
            goal = to;
            Route(to.Stand);
        }

        // Si ya se está cambiando de sitio, aprovecha el mismo fundido.
        if (fade > 0)
            There();
        else
            Go(There);
    }

    /// <summary>Lo que le queda de camino.</summary>
    private float Left()
    {
        var (sum, from) = (0f, at);
        foreach (var p in path)
        {
            sum += Vector2.Distance(from, p);
            from = p;
        }

        return sum;
    }

    /// <summary>Hace algo en la calle: si está dentro de un sitio, sale antes.</summary>
    private void Outside(Action start)
    {
        if (Inside == null)
        {
            start();
            return;
        }

        Go(() =>
        {
            Events.Enqueue(new TownEvent("left", Inside!));
            Inside = null;
            at = TownMap.Nearest(street, Town.Data.Works);
            cam0.Reset();
            start();
        });
    }

    /// <summary>Lo que está haciendo un vecino, con palabras. Si aún no se ha salido al pueblo, lo que le toca por su rutina.</summary>
    public string WhereIs(string id)
    {
        if (id == keeper.Def.Id)
            return Loc.T("town.st.in", TownText.Place(id, Stall));
        if (id == nurse.Def.Id)
            return Loc.T("sea.st.conch");
        if (id == sailor.Def.Id)
            return Loc.T("sea.st." + SailorSpot);
        if (walkers.FirstOrDefault(w => w.Def.Id == id) is not { } w || Stale)
            return TownText.Stay(id, TownRoutine.Plan(TownRoutine.TurnNow, ScenePainter.Hour, Town.Data.Works)[id]);
        if (w.In != null && w.In != w.Stay.Building)
            return Loc.T("town.st.in", TownText.Place(id, w.In));
        if (w.In == null && (w.Entering != null || w.Bound))
            return Loc.T("town.st.to", w.Entering != null ? TownText.Place(id, w.Entering) : TownText.Place(id, w.Stay.Spot));
        return TownText.Stay(id, w.Called && w.Stay.Kind == "sleep" ? w.Stay with { Kind = "home" } : w.Stay);
    }

    /// <summary>El dueño del sitio está ahora en él.</summary>
    public bool Present(string id) => Inside != null && Person(id)?.In == Inside;

    public bool Dozing(string id) => walkers.FirstOrDefault(w => w.Def.Id == id) is { Called: false, In: not null, Stay.Kind: "sleep" };

    /// <summary>Los que están de visita en la habitación en la que está tu moogle.</summary>
    public IEnumerable<string> Guests => Inside == null ? Array.Empty<string>() : walkers.Where(w => w.In == Inside && w.Def.Id != HostOf(Inside)).Select(w => w.Def.Id);

    public Vector2? SpotOf(string id) => id == sailor.Def.Id ? HarborOpen && sailor.In == null ? sailor.At : null : walkers.FirstOrDefault(w => w.Def.Id == id) is { In: null } w ? w.At : null;

    public Vector2 Street => Inside == null ? at : street;

    private void Go(Action change)
    {
        path.Clear();
        goal = null;
        steering = false;
        marker = null;
        pending = change;
        fade = 0.0001f;
    }

    public void RingBell() => bell = t;

    /// <summary>El dueño del sitio saluda al entrar, en un bocadillo.</summary>
    public void Welcome(string host, string text)
    {
        if (Person(host) is { } w && !Dozing(host))
        {
            (w.Line, w.LineAt) = (text, t + 0.5f);
            welcome = (host, text, t + 0.5f);
        }
    }

    private (string Who, string Text, float At)? welcome;

    /// <summary>El saludo de quien atiende se oye a la vez que sale su globo (si no se ha puesto a charlar antes).</summary>
    private void Greet()
    {
        if (welcome is not { } w || t < w.At || plugin.Service.Sounds.Busy)
            return;
        welcome = null;
        if (!Talk.Open && t - w.At < 1.5f)
            plugin.Service.Sounds.PlayNeighbor(w.Who, w.Text, 1.8f);
    }

    // ---------------- Vecinos ----------------

    private long seen;
    private float gossip;
    private int said = -1;

    /// <summary>Hace rato que no se mira el pueblo: los vecinos han seguido con su día.</summary>
    private bool Stale => DateTimeOffset.UtcNow.ToUnixTimeSeconds() - seen > 12;

    private void MoveWalkers(float dt)
    {
        foreach (var w in walkers)
            w.Was = w.Here;
        PlanWalkers(dt);
        foreach (var w in walkers)
            w.Gait.Update(dt, Pace(w.Was, w.Here, dt));
        MoveHarbor(dt);
        Hawk();
        Gossip();
    }

    /// <summary>A qué velocidad ha ido, en las medidas del moogle (si ha aparecido en otro sitio, no cuenta).</summary>
    internal static Vector2 Pace(Vector2 from, Vector2 to, float dt)
        => dt <= 0 || Vector2.DistanceSquared(from, to) > 1600 ? Vector2.Zero : (to - from) / (dt * Body);

    private float hawk = 4;
    private int cried = -1;

    /// <summary>Quien atiende el puesto mira a tu moogle y, si anda cerca, le ofrece el género a voces.</summary>
    private void Hawk()
    {
        var there = Inside == null ? TownMap.Building(Stall)!.Door : keeper.RoomAt;
        var near = Inside == null || Inside == Stall ? Vector2.Distance(there, at) : 9999;
        if (MathF.Abs(at.X - there.X) > 5 && near < 400)
            keeper.Face = MathF.Sign(at.X - there.X);
        if (near > 330 || Talk.Open || fade > 0 || t < hawk || t - keeper.LineAt < 9)
            return;
        var k = rng.Next(TownText.Cries);
        cried = k == cried ? (k + 1) % TownText.Cries : k;
        (keeper.Line, keeper.LineAt) = (Loc.T("town.bz.cry." + cried), t);
        hawk = t + (Inside == null ? 11 : 22) + (rng.NextSingle() * 8);
    }

    private void PlanWalkers(float dt)
    {
        var works = Town.Data.Works;
        var plan = TownRoutine.Plan(TownRoutine.TurnNow, ScenePainter.Hour, works);
        if (walkers.Count == 0)
        {
            foreach (var nb in OrderCatalog.Neighbors)
                walkers.Add(new Walker { Def = nb, Look = LookOf(nb), Face = rng.Next(2) == 0 ? 1 : -1, Stay = new TownStay(string.Empty) });
            seen = 0;
        }

        if (Stale)
        {
            // Mientras no se miraba, cada uno ha seguido con lo suyo: ya están donde les toca, y alguno va de camino.
            foreach (var w in walkers.Where(w => w.In == null || w.In != Inside))
            {
                w.In = null;
                w.Called = false;
                w.At = TownMap.RandomSpot(rng, works, walkers.Where(o => o.In == null).Select(o => o.At).ToList(), "town", 200);
                Begin(w, plan[w.Def.Id]);
                if (rng.Next(4) == 0)
                    continue;
                if (w.Entering != null)
                    Settle(w, w.Entering, false);
                else if (w.Bound && w.Path.Count > 0)
                    (w.At, w.Bound) = (w.Path[^1], false);
                w.Path.Clear();
                w.Wait = 1 + (rng.NextSingle() * 6);
            }
        }

        seen = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var planned = false;
        for (var i = 0; i < walkers.Count; i++)
        {
            var w = walkers[i];
            var near = Inside == null ? Vector2.Distance(w.At, at) : 9999;
            var talking = Talk.With == w.Def.Id;

            // Al dejar de ver el puesto de cerca, los que miraban siguen en la calle, donde estaban.
            if (w.In == Stall && Inside != Stall)
                (w.In, w.Called) = (null, false);
            var with = w.In != null && w.In == Inside;

            // Si se le habla en su local y no está, viene; y si dormía, se despierta.
            if (talking && Inside != null && !w.Called && (!with || w.Stay.Kind == "sleep"))
            {
                w.Called = true;
                if (!with)
                {
                    w.Path.Clear();
                    (w.Entering, w.Bound) = (null, false);
                    if (HostOf(Inside) == w.Def.Id)
                        called = t;
                    Settle(w, Inside, true);
                }
            }

            if (w.Called && Inside == null)
            {
                w.Called = false;
                if (w.Stay.Building != w.In)
                    Begin(w, w.Stay);
            }

            // Le toca otra cosa: lo deja todo a su tiempo, y nunca se esfuma delante de tu moogle.
            var next = plan[w.Def.Id];
            if (next == w.Stay)
                w.Due = -1;
            else if (w.Due < 0 || w.Due > t + 60)
                w.Due = t + (rng.NextSingle() * 40);
            else if (t >= w.Due && !talking && !with && !planned)
            {
                planned = true;
                w.Due = -1;
                Begin(w, next);
            }

            w.Moving = false;
            if (with)
                MoveInside(w, dt);
            w.Moving = false;
            if (w.In != null)
                continue;
            w.Stare = near < 74 ? w.Stare + dt : near > 120 ? 0 : w.Stare;
            if (talking || (near < 74 && w.Stare < 5 && w.Entering == null) || (goal is { Kind: "talk" } g && g.Id == w.Def.Id && near < 210))
            {
                // Se para y te mira.
                if (MathF.Abs(at.X - w.At.X) > 4)
                    w.Face = MathF.Sign(at.X - w.At.X);
                w.Wait = MathF.Max(w.Wait, 1.6f);
                Chatter(w, near, talking);
                continue;
            }

            Chatter(w, near, false);
            if (w.Path.Count > 0)
            {
                var d = w.Path[0] - w.At;
                var len = d.Length();
                var go = (w.Entering != null || w.Bound ? Errand : Stroll) * dt;
                if (len <= go)
                {
                    w.At = w.Path[0];
                    w.Path.RemoveAt(0);
                    (w.Stuck, w.Least) = (0, float.MaxValue);
                    if (w.Path.Count == 0)
                    {
                        // En un sitio se queda más rato; paseando, enseguida sigue.
                        w.Wait = w.Stay.Kind == "stroll" ? 1.5f + (rng.NextSingle() * 5) : 6 + (rng.NextSingle() * 12);
                        w.Bound = false;
                        if (w.Entering is { } door)
                            Settle(w, door, Inside == door);
                        else if (Inside == Stall && w.Stay.Spot == Stall)
                            Settle(w, Stall, true);
                        else
                            FaceSomeone(w);
                    }
                }
                else
                {
                    var way = Around(w, d / len);
                    if (way != d / len)
                    {
                        w.Strayed = true;
                    }
                    else if (w.Strayed && !planned)
                    {
                        // Ya ha rodeado a quien tenía delante: si desde aquí no hay línea recta, busca el camino de nuevo.
                        (w.Strayed, planned) = (false, true);
                        if (!TownMap.Straight(w.At, w.Path[0], works))
                        {
                            var end = w.Path[^1];
                            w.Path.Clear();
                            w.Path.AddRange(TownMap.Path(w.At, end, works));
                            (w.Stuck, w.Least) = (0, float.MaxValue);
                            continue;
                        }
                    }

                    w.At += way * go;
                    w.Moving = true;
                    if (MathF.Abs(way.X) > 0.25f)
                        w.Face = MathF.Sign(way.X);

                    // Si no se acerca, busca otro camino; y si tampoco, lo deja.
                    var left = Vector2.Distance(w.Path[0], w.At);
                    if (left < w.Least - 1)
                    {
                        (w.Least, w.Stuck) = (left, 0);
                    }
                    else if ((w.Stuck += dt) > 1.4f)
                    {
                        var end = w.Path[^1];
                        w.Path.Clear();
                        w.Path.AddRange(TownMap.Path(w.At, w.Entering != null || w.Bound ? end : Somewhere(w), works));
                        (w.Stuck, w.Least) = (0, float.MaxValue);
                    }
                }

                continue;
            }

            w.Wait -= dt;
            if (w.Wait <= 0 && !planned)
            {
                planned = true;
                w.Path.AddRange(TownMap.Path(w.At, Somewhere(w), works));
                w.Wait = 3;
            }
        }
    }

    /// <summary>Hacia dónde da el paso: si tiene a alguien delante, lo rodea.</summary>
    private Vector2 Around(Walker w, Vector2 dir)
    {
        const float Room = 52;
        var aside = Vector2.Zero;
        void Dodge(Vector2 other)
        {
            // De alto cuentan menos, que se ve un poco desde arriba.
            var d = (other - w.At) * new Vector2(1, 1.7f);
            var len = d.Length();
            if (len is > Room or < 0.1f || Vector2.Dot(d, dir) < 0)
                return;
            var side = new Vector2(-dir.Y, dir.X);
            var turn = Vector2.Dot(d, side) > 0 ? -1 : 1;
            aside += side * turn * (1.5f * (1 - (len / Room)));
        }

        foreach (var o in walkers)
        {
            if (o != w && o.In == null)
                Dodge(o.At);
        }

        if (Inside == null)
            Dodge(at);
        if (aside == Vector2.Zero)
            return dir;
        var works = Town.Data.Works;
        foreach (var k in new[] { 1f, 0.5f, -0.8f })
        {
            var way = Vector2.Normalize(dir + (aside * k));
            var p = w.At + (way * 6);
            if (TownMap.Free(p.X, p.Y, works, 12))
                return way;
        }

        return dir;
    }

    /// <summary>Se pone con lo que le toca: sale de donde esté y echa a andar.</summary>
    private void Begin(Walker w, TownStay stay)
    {
        var works = Town.Data.Works;
        w.Stay = stay;
        w.Path.Clear();
        (w.Entering, w.Bound, w.Wait, w.Stuck, w.Least) = (null, false, 0.4f, 0, float.MaxValue);
        if (stay.Building != null && stay.Building == w.In)
            return;
        if (w.In != null)
            w.At = TownMap.Nearest(TownMap.Building(w.In)!.Door, works);
        w.In = null;
        if (stay.Building is { } b)
        {
            w.Entering = b;
            w.Path.AddRange(TownMap.Path(w.At, TownMap.Building(b)!.Door, works));
        }
        else if (stay.Spot != null)
        {
            w.Bound = true;
            w.Path.AddRange(TownMap.Path(w.At, Somewhere(w), works));
        }
    }

    /// <summary>Entra en un edificio. <paramref name="walk"/>: tu moogle está dentro y le ve llegar.</summary>
    private void Settle(Walker w, string room, bool walk)
    {
        w.In = room;
        w.Entering = null;
        var r = TownRooms.Get(room);
        var spot = PlaceIn(w, r);
        w.RoomAt = !walk ? spot : HostOf(room) == w.Def.Id ? spot + new Vector2(spot.X > r.Width / 2 ? 96 : -96, 0) : r.Entry;
    }

    /// <summary>Su sitio en la habitación: el del dueño, o uno de los de las visitas.</summary>
    private Vector2 PlaceIn(Walker w, TownRoom r)
    {
        if (HostOf(r.Id) == w.Def.Id)
            return r.Host;
        var turn = 0;
        foreach (var o in walkers)
        {
            if (o == w)
                break;
            if (o.In == r.Id && HostOf(r.Id) != o.Def.Id)
                turn++;
        }

        return r.Guests[turn % r.Guests.Length];
    }

    private void MoveInside(Walker w, float dt)
    {
        var room = TownRooms.Get(Inside!);
        var spot = PlaceIn(w, room);
        var d = spot - w.RoomAt;
        var len = d.Length();
        if (len > 1)
        {
            w.RoomAt += d / len * MathF.Min(len, Errand * dt);
            if (MathF.Abs(d.X) > 2)
                w.Face = MathF.Sign(d.X);
            return;
        }

        // Quieto: mira a tu moogle si está cerca; si no, las visitas miran al dueño.
        var look = Vector2.Distance(at, w.RoomAt) < 170 || HostOf(room.Id) == w.Def.Id ? at.X : room.Host.X;
        if (MathF.Abs(look - w.RoomAt.X) > 5)
            w.Face = MathF.Sign(look - w.RoomAt.X);
    }

    /// <summary>Si tiene a alguien parado al lado, se vuelve hacia él.</summary>
    private void FaceSomeone(Walker w)
    {
        if (walkers.Where(o => o != w && o.In == null && Vector2.Distance(o.At, w.At) < 130).MinBy(o => Vector2.Distance(o.At, w.At)) is { } other && MathF.Abs(other.At.X - w.At.X) > 4)
            w.Face = MathF.Sign(other.At.X - w.At.X);
    }

    /// <summary>De vez en cuando, dos vecinos que están juntos cerca de tu moogle charlan entre ellos.</summary>
    private void Gossip()
    {
        if (Talk.Open || fade > 0 || t < gossip)
            return;
        gossip = t + 4;
        var here = walkers.Where(w => w.In == Inside && !w.Moving && w.Path.Count == 0 && !Dozing(w.Def.Id) && Vector2.Distance(w.Here, at) < 420 && t - w.LineAt > 8).ToList();
        foreach (var a in here)
        {
            if (here.FirstOrDefault(o => o != a && Vector2.Distance(o.Here, a.Here) < (Inside != null ? 420 : 130)) is not { } b)
                continue;
            var k = rng.Next(TownText.Duos);
            if (k == said)
                k = (k + 1) % TownText.Duos;
            said = k;
            if (Inside == null && MathF.Abs(a.At.X - b.At.X) > 4)
                (a.Face, b.Face) = (MathF.Sign(b.At.X - a.At.X), MathF.Sign(a.At.X - b.At.X));
            (a.Line, a.LineAt) = (Loc.T($"town.duo.{k}a"), t);
            (b.Line, b.LineAt) = (Loc.T($"town.duo.{k}b"), t + 3.4f);
            (a.Wait, b.Wait) = (MathF.Max(a.Wait, 8), MathF.Max(b.Wait, 8));
            gossip = t + 18 + (rng.NextSingle() * 16);
            return;
        }
    }

    /// <summary>A dónde va: alrededor de su sitio o, si está de paseo, a la otra punta de la calle.</summary>
    private Vector2 Somewhere(Walker w)
    {
        var works = Town.Data.Works;
        var (spot, reach) = w.Stay.Spot is { } s ? (TownRoutine.At(s, w.Stay.Pick), TownRoutine.Reach(s)) : (w.At, new Vector2(320, 160));
        for (var i = 0; i < 40; i++)
        {
            if (w.Stay.Spot == null && i % 3 != 2)
            {
                // De paseo: por delante de los negocios, de las casas o de la plaza.
                var b = TownMap.Buildings[rng.Next(TownMap.Buildings.Length)];
                (spot, reach) = rng.Next(5) == 0 ? (TownMap.Plaza, new Vector2(210, 100)) : (b.Door + new Vector2(0, b.Door.Y < b.Y ? -20 : 26), new Vector2(110, 26));
            }

            var p = spot + new Vector2(((rng.NextSingle() * 2) - 1) * reach.X, ((rng.NextSingle() * 2) - 1) * reach.Y);
            var open = w.Stay.Spot != null || (p.X > TownMap.CliffX + 60 && p.X < TownMap.RiverX - 40);
            if (open && TownMap.Free(p.X, p.Y, works, i < 25 ? 18 : 13) && (i > 25 || !TownMap.Hidden(p.X, p.Y))
                && walkers.All(o => o == w || o.In != null || Vector2.Distance(o.At, p) > (i < 25 ? 60 : 40)))
                return p;
        }

        return w.Stay.Spot == null ? w.At : TownMap.Nearest(spot, works);
    }

    /// <summary>Al pasar cerca, algún vecino suelta una frase.</summary>
    private void Chatter(Walker w, float near, bool talking)
    {
        if (talking || Talk.Open || near > 150)
        {
            // Al acabar de hablar no suelta otra enseguida.
            if (talking)
                w.LineAt = t - 10;
            return;
        }

        if (t - w.LineAt < 26 || walkers.Any(o => o != w && t - o.LineAt < 5))
            return;
        w.LineAt = t;
        w.Line = TownTalk.Pick(w.Def.Id, "calle").Replace("{m}", Sim.Pet.Name);
    }

    // ---------------- El moogle ----------------

    private void Route(Vector2 to)
    {
        path.Clear();
        steering = false;
        (stuck, least) = (0, float.MaxValue);
        if (Inside != null)
        {
            path.AddRange(TownRooms.Get(Inside).Path(at, to));
            return;
        }

        path.AddRange(TownMap.Path(at, to, Town.Data.Works));
    }

    private bool CanStand(Vector2 p) => Inside == null
        ? TownMap.Free(p.X, p.Y, Town.Data.Works, 11)
        : TownRooms.Get(Inside).Free(p);

    private float Swift => Inside != null ? 172 : Speed + ((Rush - Speed) * stride.Run * stride.Run * (3 - (2 * stride.Run)));

    /// <summary>Un paso con ese impulso (de 0 a 1); si algo estorba, se desliza por el borde.</summary>
    private bool Step(Vector2 drive, float dt)
    {
        var force = drive.Length();
        if (force < 0.01f)
            return true;
        var dir = drive / force;
        var go = Swift * force * dt;
        foreach (var turn in Turns)
        {
            var (sn, cs) = MathF.SinCos(turn);
            var d = new Vector2((dir.X * cs) - (dir.Y * sn), (dir.X * sn) + (dir.Y * cs));
            var p = at + (d * go * MathF.Max(0.3f, cs));
            if (!CanStand(p))
                continue;
            at = p;
            moving = 0.12f;
            if (MathF.Abs(d.X) > 0.3f)
                face = MathF.Sign(d.X);
            return true;
        }

        return false;
    }

    private static readonly float[] Turns = { 0, 0.25f, -0.25f, 0.5f, -0.5f, 0.8f, -0.8f, 1.1f, -1.1f, 1.4f, -1.4f };

    /// <summary>Sigue el camino: recorta las esquinas en cuanto ve el tramo siguiente, corre si queda lejos y frena al llegar.</summary>
    private void Follow(float dt)
    {
        // Si va hacia un vecino que se mueve, corrige el camino.
        chase += dt;
        if (chase > 0.5f && Inside == null && goal is { Kind: "talk" } g && walkers.FirstOrDefault(w => w.Def.Id == g.Id) is { In: null } who)
        {
            chase = 0;
            var now = NeighborThing(who);
            if (Vector2.Distance(now.Stand, path[^1]) > 24)
            {
                goal = now;
                Route(now.Stand);
                if (path.Count == 0)
                {
                    Arrive();
                    return;
                }
            }
        }

        while (path.Count > 1 && (Vector2.Distance(at, path[0]) < 4 || (Vector2.Distance(at, path[0]) < 150 && Clear(at, path[1]))))
        {
            path.RemoveAt(0);
            (stuck, least) = (0, float.MaxValue);
        }

        var d = path[0] - at;
        var len = d.Length();
        var last = path.Count == 1;
        if (len <= MathF.Max(2, Swift * dt * (last ? 0.6f : 1)))
        {
            at = path[0];
            path.RemoveAt(0);
            (stuck, least, tries) = (0, float.MaxValue, 0);
            if (path.Count > 0)
                return;
            stride.Stop();
            Arrive();
            return;
        }

        stuck = len < least - 0.4f ? 0 : stuck + dt;
        least = MathF.Min(least, len);
        var push = stride.Push(d, last && !steering ? Math.Clamp(len / 24, 0.45f, 1) : 1, dt, len < 40 ? 30 : 19, Inside == null && (Left() > 160 || (stride.Run > 0 && Left() > 70)));
        if (stuck < 0.4f)
        {
            Step(push, dt);
            return;
        }

        // Atascado en una esquina: busca otro camino y, si ni así, va en línea recta hasta el siguiente punto.
        if (++tries < 3)
        {
            var to = path[^1];
            Route(to);
            return;
        }

        if (tries > 600)
        {
            path.Clear();
            goal = null;
            tries = 0;
            return;
        }

        at += d / len * MathF.Min(len, Speed * dt);
        moving = 0.12f;
        if (MathF.Abs(d.X) > 3)
            face = MathF.Sign(d.X);
    }

    /// <summary>Se ve el sitio desde ahí: se puede ir recto.</summary>
    private bool Clear(Vector2 a, Vector2 b) => Inside == null ? TownMap.Straight(a, b, Town.Data.Works) : TownRooms.Get(Inside).Straight(a, b);

    /// <summary>Al hablar en una sala se pone al lado del dueño: así no lo tapa el cuadro de la conversación.</summary>
    private void StandBeside(float dt)
    {
        var room = TownRooms.Get(Inside!);
        var to = Beside(room);
        if (Vector2.Distance(to, at) > 1 && room.Path(at, to) is { Count: > 0 } way)
            to = way[0];
        var d = to - at;
        var len = d.Length();
        if (len < 1)
        {
            face = MathF.Sign(room.Host.X - to.X);
            return;
        }

        at += d / len * MathF.Min(len, Speed * dt);
        face = MathF.Sign(d.X);
        moving = 0.12f;
    }

    private void MovePlayer(float dt, Vector2 mouse, Vector2 keys, bool held)
    {
        moving -= dt;
        if (steering && held && !Busy && keys == Vector2.Zero && t - steered > 0.09f)
        {
            // Mantener pulsado es ir marcando el sitio: el camino se rehace hacia el ratón, rodeando lo que haya, y al soltar llega hasta ahí.
            steered = t;
            if (Vector2.Distance(mouse, at) < 12)
            {
                path.Clear();
            }
            else if (path.Count == 0 || Vector2.Distance(mouse, heading) > 5)
            {
                heading = mouse;
                Route(mouse);
                steering = true;
                marker = path.Count > 0 ? path[^1] : null;
                markerAt = t - 0.3f;
            }
        }

        if (Busy)
        {
            path.Clear();
            steering = false;
            stride.Stop();
            if (Inside != null && fade <= 0 && Talk.With != null)
                StandBeside(dt);
            return;
        }

        if (keys != Vector2.Zero)
        {
            path.Clear();
            goal = null;
            steering = false;
            marker = null;
            Step(stride.Push(keys, 1, dt, 17, Inside == null && stride.Going > 0.8f), dt);
        }
        else if (path.Count > 0)
        {
            Follow(dt);
        }
        else
        {
            Step(stride.Push(Vector2.Zero, 0, dt), dt);
        }

        if (Inside == null)
        {
            // Lo del suelo se recoge al pasar por encima.
            Gather();
            var data = Town.Data;
            (data.X, data.Y) = (at.X, at.Y);
        }
        else if (at.Y > 380 && TownRooms.Get(Inside) is { Back: null } r && MathF.Abs(at.X - (r.Width / 2)) < 34 && moving > 0 && keys.Y > 0)
        {
            Leave();
        }
    }

    private void Arrive()
    {
        marker = null;
        if (goal is not { } g)
            return;
        goal = null;
        Use(g);
    }

    private void Use(Thing g)
    {
        if (MathF.Abs(g.At.X - at.X) > 6)
            face = MathF.Sign(g.At.X - at.X);
        switch (g.Kind)
        {
            case "door":
            {
                var b = TownMap.Building(g.Id)!;
                if (b.Kind == TownKind.Gate)
                    Events.Enqueue(new TownEvent("gate", b.Id));
                else if (b.Id == "cabin" && Town.Hearts(SeaCatalog.Sailor) < SeaCatalog.CabinHearts)
                    Events.Enqueue(new TownEvent("shut", b.Id));
                else
                    Enter(b.Id);
                break;
            }

            case "exit":
                Leave();
                break;
            case "talk" when Inside == null && walkers.FirstOrDefault(w => w.Def.Id == g.Id) is { } w && (w.In != null || Vector2.Distance(w.At, at) > 130):
                // Se ha ido mientras llegaba: a por él.
                if (w.In == null)
                {
                    goal = NeighborThing(w);
                    Route(goal.Value.Stand);
                }

                break;
            case "spot" when g.Id.StartsWith("wing_", StringComparison.Ordinal):
                Enter("museum_" + g.Id[5..]);
                break;
            case "pick" or "errand" or "story":
                Gather();
                break;
            case "chick":
                break;
            case "tree":
                Enter("treehouse");
                break;
            case "dig" or "fluff":
                UseOutdoors(g);
                break;
            case "kid" when g.Data is ErrandData e:
                Found(e, g.Index);
                break;
            default:
                Events.Enqueue(new TownEvent(g.Kind, g.Id));
                break;
        }
    }

    private void Gather()
    {
        var data = Town.Data;
        for (var i = 0; i < data.Pickups.Count; i++)
        {
            var p = data.Pickups[i];
            if (p.Taken || Vector2.Distance(p.At, at) > 26)
                continue;
            if (Town.Pick(i) is { } kind)
            {
                Add(p.At, kind, "+1");
                plugin.Service.Sounds.PlayNote(rng.Next(3, 7));
            }
        }

        foreach (var e in data.Errands.Where(OnGround).ToList())
        {
            foreach (var s in Showing(e).Where(s => Vector2.Distance(s.At, at) < 28).ToList())
            {
                var kind = Looks(e, s);
                Town.PickErrand(e, s);
                Add(s.At, kind, e.Need > 1 ? $"{e.Got}/{e.Need}" : string.Empty);
                Events.Enqueue(new TownEvent("found", e.Neighbor));
            }
        }

        foreach (var (who, story) in data.Stories.Where(x => x.Value.Active).ToList())
        {
            if (Town.StepOf(who).Goal != StoryGoal.Find)
                continue;
            foreach (var s in story.Spots.Where(s => !s.Done && Vector2.Distance(s.At, at) < 28).ToList())
            {
                Town.PickStory(who, s);
                var (got, need) = Town.StoryProgress(who);
                Add(s.At, Town.StepOf(who).What, $"{got}/{need}");
                Events.Enqueue(new TownEvent("piece", who));
            }
        }

        void Add(Vector2 where, string kind, string text) => pops.Add(new Pop(where, kind, t, text));
    }

    /// <summary>Recados cuyas cosas están por el suelo.</summary>
    private static bool OnGround(ErrandData e) => e is { State: ErrandState.Active, Kind: ErrandKind.Lost or ErrandKind.Gather or ErrandKind.Trail };

    /// <summary>Lo que se ve ahora de un recado: de un rastro, solo la huella siguiente.</summary>
    private static IEnumerable<TownPoint> Showing(ErrandData e) => e.Kind == ErrandKind.Trail ? e.Spots.Where(s => !s.Done).Take(1) : e.Spots.Where(s => !s.Done);

    private static string Looks(ErrandData e, TownPoint s) => e.Kind switch
    {
        ErrandKind.Lost => "lost",
        ErrandKind.Trail => s == e.Spots[^1] ? "lost" : "paw",
        _ => e.Item,
    };

    /// <summary>Ha pillado a uno de los pequeños que se esconden.</summary>
    private void Found(ErrandData e, int index)
    {
        if (e.State != ErrandState.Active || index >= e.Spots.Count || e.Spots[index].Done)
            return;
        Town.PickErrand(e, e.Spots[index]);
        pops.Add(new Pop(e.Spots[index].At, "heart", t, $"{e.Got}/{e.Need}"));
        plugin.Service.Sounds.PlayNote(rng.Next(4, 8));
        Events.Enqueue(new TownEvent("found", e.Neighbor));
    }

    // ---------------- El pollito ----------------

    private void MoveChicks(float dt)
    {
        var active = Town.Data.Errands.Where(e => e.Kind == ErrandKind.Chick && e.State == ErrandState.Active).ToList();
        foreach (var gone in chicks.Keys.Where(e => !active.Contains(e)).ToList())
            chicks.Remove(gone);
        foreach (var e in active)
        {
            if (!chicks.TryGetValue(e, out var c))
            {
                var spot = e.Spots.Count > 0 ? e.Spots[0].At : TownMap.RandomSpot(rng, Town.Data.Works, Array.Empty<Vector2>());
                chicks[e] = c = new Chick { At = spot, To = spot, Errand = e };
            }

            var d = Vector2.Distance(c.At, at);
            var run = t - c.Scare < 1.1f;
            if (Inside == null && d < 27 && !run)
            {
                // ¡Casi! A la tercera se deja coger.
                if (Town.CatchChick(e))
                {
                    pops.Add(new Pop(c.At, "heart", t, string.Empty));
                    Events.Enqueue(new TownEvent("found", e.Neighbor));
                    continue;
                }

                c.Scare = t;
                pops.Add(new Pop(c.At, "surprise", t, $"{e.Got}/{e.Need}"));
                plugin.Service.Sounds.PlayPaissa(rng.Next(3));
                c.To = TownMap.RandomSpot(rng, Town.Data.Works, new[] { at }, "town", 420);
                if (Vector2.Distance(c.To, c.At) > 620)
                    c.To = TownMap.Nearest(c.At + (Vector2.Normalize(c.To - c.At) * 520), Town.Data.Works);
                if (e.Spots.Count > 0)
                    (e.Spots[0].X, e.Spots[0].Y) = (c.To.X, c.To.Y);
            }

            var go = c.To - c.At;
            var len = go.Length();
            var speed = run || len > 120 ? 330 : 40;
            if (len > 3)
            {
                c.At += go / len * MathF.Min(len, speed * dt);
                if (MathF.Abs(go.X) > 2)
                    c.Face = MathF.Sign(go.X);
            }
            else if (rng.NextDouble() < dt * 0.4)
            {
                // Picotea por la zona.
                var p = c.At + new Vector2((rng.NextSingle() - 0.5f) * 90, (rng.NextSingle() - 0.5f) * 50);
                if (TownMap.Free(p.X, p.Y, Town.Data.Works))
                    c.To = p;
            }
        }
    }

    // ---------------- Lo que se puede usar ----------------

    private static Thing BuildingThing(TownBuilding b)
    {
        var small = b.Kind == TownKind.Gate && b.Id != "home";
        return new Thing("door", b.Id, new Vector2(b.X, b.Y), b.Half - (small ? 4 : 12), b.Height * (small || b.Kind == TownKind.Stall ? 0.95f : 0.62f), b.Door);
    }

    private Thing NeighborThing(Walker w)
    {
        var side = at.X < w.At.X ? -1 : 1;
        var stand = w.At + new Vector2(side * 46, 6);
        if (!CanStand(stand))
            stand = w.At + new Vector2(-side * 46, 6);
        return new Thing("talk", w.Def.Id, w.At, 24, 88, stand);
    }

    /// <summary>Al lado del dueño, para hablar con él sin taparlo.</summary>
    private static Vector2 Beside(TownRoom room)
    {
        var (side, y) = room.Id switch
        {
            "theatre" or "forge" => (-86f, 300f),
            "kitchen" or "post" or "hall" or "museum" => (-126f, 298f),
            Stall => (-140f, 300f),
            "conch" => (-122f, 298f),
            _ => (82f, 316f),
        };
        return room.Nearest(new Vector2(room.Host.X + side, y));
    }

    private IEnumerable<Thing> Things()
    {
        if (Inside != null)
        {
            var r = TownRooms.Get(Inside);
            if (HostOf(Inside) is { } host)
            {
                yield return Present(host) ? new Thing("talk", host, r.Host, 26, 92, Beside(r)) : new Thing("talk", host, r.Host, 34, ScenePainter.CallBellHeight, Beside(r));
            }

            foreach (var g in walkers.Where(w => w.In == Inside && w.Def.Id != HostOf(Inside)))
                yield return new Thing("talk", g.Def.Id, g.RoomAt, 24, 90, r.Nearest(g.RoomAt + new Vector2(at.X < g.RoomAt.X ? -46 : 46, 4)));

            foreach (var s in r.Spots)
                yield return new Thing("spot", s.Id, new Vector2(s.X, s.Base), s.Half, s.Height, new Vector2(s.X, s.Y));
            yield return r.Back == null
                ? new Thing("exit", string.Empty, new Vector2(r.Width / 2, 399), 46, 26, new Vector2(r.Width / 2, 382))
                : new Thing("exit", string.Empty, new Vector2(46, 300), 40, 140, new Vector2(56, 318));
            yield break;
        }

        foreach (var w in walkers.Where(w => w.In == null))
            yield return NeighborThing(w);
        var d = Town.Data;
        for (var i = 0; i < d.Pickups.Count; i++)
        {
            if (!d.Pickups[i].Taken)
                yield return new Thing("pick", d.Pickups[i].Kind, d.Pickups[i].At, 17, 26, d.Pickups[i].At, i);
        }

        foreach (var e in d.Errands.Where(OnGround))
        {
            foreach (var s in Showing(e))
                yield return new Thing("errand", e.Neighbor, s.At, 17, 28, s.At, e.Spots.IndexOf(s), e);
        }

        foreach (var e in d.Errands.Where(e => e.State == ErrandState.Active))
        {
            if (e.Kind == ErrandKind.Repair && e.Spots.Count > 0)
                yield return new Thing("fix", e.Neighbor, e.Spots[0].At, 34, 46, TownMap.Nearest(e.Spots[0].At + new Vector2(0, 22), d.Works), 0, e);
            for (var i = 0; e.Kind == ErrandKind.Hide && i < e.Spots.Count; i++)
            {
                if (!e.Spots[i].Done)
                    yield return new Thing("kid", e.Neighbor, e.Spots[i].At, 22, 40, TownMap.Nearest(e.Spots[i].At, d.Works), i, e);
            }
        }

        foreach (var (who, story) in d.Stories.Where(x => x.Value.Active))
        {
            var step = Town.StepOf(who);
            for (var i = 0; i < story.Spots.Count; i++)
            {
                if (!story.Spots[i].Done)
                    yield return new Thing(step.Goal == StoryGoal.Look ? "look" : "story", who, story.Spots[i].At, step.Goal == StoryGoal.Look ? 24 : 17, step.Goal == StoryGoal.Look ? 62 : 28, story.Spots[i].At, i, step.What);
            }
        }

        for (var i = 0; d.Case is { Active: true } c && i < c.Clues.Count; i++)
        {
            if (c.Clues[i] is { Spot: { } spot, Found: false })
                yield return new Thing("clue", i.ToString(System.Globalization.CultureInfo.InvariantCulture), spot.At, 28, 62, spot.At, i, c.Clues[i]);
        }

        foreach (var c in chicks.Values)
            yield return new Thing("chick", c.Errand!.Neighbor, c.At, 18, 34, c.At);
        var works = d.Works;
        if (works.Contains("fountain"))
            yield return new Thing("wish", "fountain", TownMap.WorkSpots["fountain"].At(), 74, 100, new Vector2(TownMap.Plaza.X, TownMap.Plaza.Y + 60));
        if (works.Contains("stage"))
            yield return new Thing("stagehere", "stage", TownMap.WorkSpots["stage"].At(), 80, 140, TownMap.WorkSpots["stage"].At() + new Vector2(0, 62));
        if (works.Contains("clock"))
            yield return new Thing("clock", "clock", TownMap.WorkSpots["clock"].At(), 28, 150, TownMap.WorkSpots["clock"].At() + new Vector2(0, 30));
        if (works.Contains("statue"))
            yield return new Thing("statue", "statue", TownMap.WorkSpots["statue"].At(), 34, 140, TownMap.WorkSpots["statue"].At() + new Vector2(0, 30));
        if (works.Contains("stairs"))
        {
            yield return new Thing("stars", "telescope", TownMap.Telescope, 28, 80, TownMap.Telescope + new Vector2(-26, 22));
            yield return new Thing("bell", "bell", TownMap.Bell, 36, 90, TownMap.Bell + new Vector2(0, 30));
        }
        else
        {
            yield return new Thing("sign", "stairs", new Vector2(TownMap.CliffX + TownMap.CliffW + 44, 540), 27, 50, new Vector2(TownMap.CliffX + TownMap.CliffW + 44, 560));
        }

        if (!works.Contains("bridge"))
            yield return new Thing("sign", "bridge", new Vector2(TownMap.RiverX - 34, 506), 27, 50, new Vector2(TownMap.RiverX - 34, 526));
        else if (!Town.DidToday("bottle"))
            yield return new Thing("bottle", "bottle", TownMap.Bottle, 22, 30, TownMap.Bottle + new Vector2(-20, 8));
        foreach (var g in OutdoorThings())
            yield return g;
        foreach (var g in HarborThings())
            yield return g;
        foreach (var b in TownMap.Buildings)
        {
            if (b.Kind != TownKind.Port || works.Contains("bridge"))
                yield return BuildingThing(b);
        }
    }

    /// <summary>De quién es ese sitio (nulo: de nadie, como las salas del museo).</summary>
    public static string? HostOf(string room) => TownMap.Building(room)?.Owner;

    /// <summary>Nombre de algo, para su letrero.</summary>
    private string Label(Thing g)
    {
        switch (g.Kind)
        {
            case "door":
            {
                var b = TownMap.Building(g.Id)!;
                return b.Kind == TownKind.House ? Loc.T("town.house", Neighbor(b.Owner!).Name) : Loc.T(b.NameKey);
            }

            case "talk":
                return Inside != null && !Present(g.Id) ? Loc.T("town.call", Neighbor(g.Id).Name) : Neighbor(g.Id).Name;
            case "pick":
                return Loc.T("town.pk." + g.Id);
            case "errand" when g.Data is ErrandData e:
                return Looks(e, e.Spots[g.Index]) switch { "lost" => TownText.Lost(e), "paw" => Loc.T("town.pk.paw"), _ => Loc.T("town.pk." + e.Item) };
            case "fix" when g.Data is ErrandData broken:
                return Loc.T("town.fix." + broken.Item);
            case "look" or "clue":
                return Loc.T("town.look_here");
            case "story":
                return Loc.T("town.find." + (string)g.Data!);
            case "chick":
                return Loc.T("town.chick");
            case "exit":
                return Loc.T(Inside == Stall ? "town.bz.leave" : Inside != null && TownRooms.Get(Inside).Back != null ? "town.back" : "town.exit");
            case "sign":
                return Loc.T("town.w." + g.Id);
            case "spot":
                return TownText.Spot(Inside!, g.Id);
            default:
                return Loc.T("town.t." + g.Kind);
        }
    }

    // ---------------- Dibujar ----------------

    /// <summary>Dibuja el pueblo y atiende el ratón y las teclas.</summary>
    public void Draw(Vector2 size)
    {
        var service = plugin.Service;
        t = (float)service.Now;
        var dt = Math.Clamp(t - last, 0, 0.1f);
        last = t;
        Town.EnsureDay();
        ScenePainter.Yard = Sim.Garden;
        var data = Town.Data;
        if (!placed)
        {
            placed = true;
            at = TownMap.Nearest(new Vector2(data.X, data.Y), data.Works);
        }

        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##village", size);
        var hovered = ImGui.IsItemHovered();
        var pressed = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var held = ImGui.IsItemActive();
        var focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput;
        if (hovered)
        {
            hoveredFrame = ImGui.GetFrameCount();
            if (ImGui.GetIO().MouseWheel is not 0 and var wheel && Inside == null && !Talk.Open)
                wanted = Math.Clamp(wanted * (wheel > 0 ? 1 / 1.14f : 1.14f), 300, 760);
        }

        var big = WorldHud.BigRect(min, size, Big);
        var mousePos = ImGui.GetMousePos();
        var overBig = hovered && WorldHud.Inside(mousePos, big);
        BigClicked = overBig && pressed;
        if (overBig)
            pressed = false;

        // Primero se mueve todo y luego se mira por la cámara.
        var cam = Camera(min, size, dt);
        var keys = focused && !Busy ? Keys() : Vector2.Zero;
        var world = cam.ToTown(mousePos);
        MoveWalkers(dt);
        MoveChicks(dt);
        var things = Things().ToList();
        Thing? over = null;
        if (hovered && !overBig && !Busy)
            over = Under(things, world);

        if (pressed && !Busy)
        {
            pressedAt = t;
            if (over is { } o)
            {
                goal = o;
                Route(o.Stand);
                if (path.Count > 0 && Vector2.Distance(path[^1], at) < 5)
                {
                    path.Clear();
                    Arrive();
                }
            }
            else
            {
                goal = null;
                Route(world);
                marker = path.Count > 0 ? path[^1] : null;
                markerAt = t;
            }
        }
        else if (held && goal == null && t - pressedAt > 0.16f && !Busy)
        {
            steering = true;
        }

        if (!held)
            steering = false;
        var space = focused && ImGui.IsKeyPressed(ImGuiKey.Space, false);
        if (space && !Busy && Closest(things) is { } near)
        {
            goal = near;
            path.Clear();
            Arrive();
            space = false;
        }

        var was = at;
        MovePlayer(dt, world, keys, held);
        flow = dt <= 0 || Vector2.DistanceSquared(was, at) > 1600 ? Vector2.Zero : (at - was) / dt;
        gait.Size = MogPainter.SizeOf(Sim.Pet.Stage);
        gait.Update(dt, Pace(was, at, dt));
        if (gait.Landed && Inside == null && gait.Run > 0.5f)
            dust.Add(at, t);
        cam = Camera(min, size, 0);

        dl.PushClipRect(min, min + size, true);
        using var crop = Vg.Crop(dl);
        if (Inside == null)
            DrawStreet(dl, cam, service.Raining, over);
        else
            DrawRoom(dl, cam, over);

        Pops(dl, cam);
        if (over is { } h)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            Tag(dl, cam, min, size, h, true);
        }
        else if (!Busy && Closest(things) is { } c && moving <= 0)
        {
            Tag(dl, cam, min, size, c, false);
        }

        PlaceLabel(dl, min, big.Min.X);
        WorldHud.DrawBig(dl, big, Big, overBig, Loc.T(Big ? "town.small_tip" : "town.big_tip"));

        toasts.Draw(dl, min, size, t);
        Talk.Update(dt, service.Sounds);
        Greet();
        if (fade <= 0)
            Talk.Draw(dl, min, size, t, pressed, space);
        Fade(dl, min, size, cam, dt);
        dl.PopClipRect();
    }

    private static Vector2 Keys()
    {
        var k = Vector2.Zero;
        void Key(ImGuiKey key, VirtualKey game, Vector2 dir)
        {
            if (!ImGui.IsKeyDown(key))
                return;
            k += dir;

            // La flecha es para el moogle, no para tu personaje.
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
        if (Inside != null)
        {
            var r = TownRooms.Get(Inside);
            var scale = MathF.Max(size.Y / TownRoom.Height, size.X / r.Width);
            var wide = size.X / scale;
            var goalX = Math.Clamp(at.X - (wide / 2), 0, MathF.Max(0, r.Width - wide));
            var eye = cam0.Follow(new Vector2(goalX, 0), Vector2.Zero, dt);
            return new TownCam(min, size, new Vector2(Math.Clamp(eye.X, 0, MathF.Max(0, r.Width - wide)), TownRoom.Height - (size.Y / scale)), scale);
        }

        // Al hablar se acerca un poco; si la caja tapa el suelo, los dos quedan en la parte de arriba.
        var talking = Talk.Open && Talk.With != null;
        var target = talking ? MathF.Min(wanted, 390) : wanted;
        span += (target - span) * Math.Clamp(dt * 5, 0, 1);
        var k = size.Y / span;
        var view = size / k;
        if (view.X > TownMap.Width)
            view = size / (size.X / TownMap.Width);
        var c = at + new Vector2(0, talking ? 26 : -34);
        if (talking && walkers.FirstOrDefault(w => w.Def.Id == Talk.With) is { In: null } who)
            c.X = (at.X + who.At.X) / 2;
        var a = cam0.Follow(c, talking ? Vector2.Zero : flow, dt) - (view / 2);
        a.X = Math.Clamp(a.X, 0, TownMap.Width - view.X);
        a.Y = Math.Clamp(a.Y, ScenePainter.VillageTop, TownMap.Height - view.Y);
        return new TownCam(min, size, a, k);
    }

    private static Thing? Under(List<Thing> things, Vector2 p)
    {
        // Primero lo pequeño: un vecino o una seta delante de una casa se eligen antes que la casa.
        Thing? best = null;
        var least = float.MaxValue;
        foreach (var g in things)
        {
            if (MathF.Abs(p.X - g.At.X) > g.Half || p.Y > g.At.Y + 14 || p.Y < g.At.Y - g.Height)
                continue;
            var area = g.Half * g.Height;
            if (area >= least)
                continue;
            (best, least) = (g, area);
        }

        return best;
    }

    /// <summary>Lo que tiene al lado (para la barra espaciadora y para enseñar su nombre).</summary>
    private Thing? Closest(List<Thing> things)
    {
        Thing? best = null;
        var least = 66f;
        foreach (var g in things)
        {
            if (g.Kind is "pick" or "errand" or "story" or "chick")
                continue;
            var d = MathF.Min(Vector2.Distance(g.Stand, at), g.Kind == "talk" ? Vector2.Distance(g.At, at) - 8 : 999);
            if (d >= least)
                continue;
            (best, least) = (g, d);
        }

        return best;
    }

    private static bool Night => ScenePainter.Hour is < 6 or >= 20;

    /// <summary>Cuánto deja ver la hoguera quien está en <paramref name="p"/>: 0 si está delante de las llamas.</summary>
    private static float CampClear(Vector2 p)
    {
        var d = p - TownMap.Camp;
        return d.Y < 0 ? 1 : Math.Clamp(Math.Max((MathF.Abs(d.X) - 46) / 14, (d.Y - 96) / 14), 0, 1);
    }

    // ---------------- El concierto del quiosco ----------------

    /// <summary>Quienes tocan en el quiosco, mientras dura el concierto.</summary>
    private Action? players;

    /// <summary>Dónde se ponen a escuchar los vecinos, a los lados de la tarima.</summary>
    private static readonly Vector2[] Listeners = { new(-134, 10), new(134, 8), new(-190, -6), new(190, -6), new(-246, 12), new(246, 10) };

    /// <summary>El pueblo durante un concierto en la plaza: quien toca, en la tarima, y los vecinos que andan por la calle, escuchando.</summary>
    /// <param name="cheer">Cuánto les gusta, de 0 a 1.</param>
    public void DrawConcert(ImDrawListPtr dl, TownCam cam, float now, float cheer, Action play)
    {
        t = now;
        players = play;
        delight = cheer;
        DrawStreet(dl, cam, plugin.Service.Raining, null);
        players = null;
    }

    private float delight;

    private void Listener(ImDrawListPtr dl, TownCam cam, Walker w, Vector2 where, int index)
    {
        var clock = t + (index * 0.83f);
        var v = new Vg(dl, cam.ToScreen(where), cam.Scale * Body);
        var pose = MogAnimator.Gaze(MogAnimator.Standing(clock, calm, false), index % 2 == 0 ? 0.8f : -0.8f);
        pose.Bob = MathF.Abs(MathF.Sin((t * 3.4f) + index)) * (1 + (delight * 5));
        pose.Eyes = delight > 0.4f ? Eyes.Happy : Eyes.Open;
        pose.Mouth = delight > 0.7f ? Mouth.Open : Mouth.Smile;
        NeighborPainter.Hold(ref pose, w.Def.Id, clock, NeighborPainter.Place.Street);
        v.Ellipse(0, 1, 23, 6, Vg.Col(20, 20, 40, 70));
        MogPainter.Draw(v, w.Look, pose, clock);
        NeighborPainter.Front(v, w.Look, pose, w.Def.Id, clock);
        if (delight < 0.3f)
            return;
        var k = ((t * 0.5f) + (index * 0.31f)) % 1;
        v.Heart((MathF.Sin((k * 6) + index) * 5) + 14, -86 - (k * 26), 5.4f * MathF.Sin(k * MathF.PI), Vg.Col(240, 110, 140));
    }

    private void DrawStreet(ImDrawListPtr dl, TownCam cam, bool raining, Thing? over)
    {
        var data = Town.Data;
        var works = data.Works;
        ScenePainter.Village(dl, cam, works, t, raining);
        if (marker is { } m)
        {
            // Dónde va a ir: una onda en el suelo.
            var k = MathF.Min(1, (t - markerAt) * 2.4f);
            var p = cam.ToScreen(m);
            new Vg(dl, p, cam.Scale).Ellipse(0, 0, 5 + (k * 13), 2.4f + (k * 6), 0, Vg.Col(255, 255, 255, (int)(230 * (1 - (k * 0.6f)))), 2.2f);
            if (path.Count == 0)
                marker = null;
        }

        // El rastro que se está siguiendo, desde la primera huella hasta la que toca.
        foreach (var e in data.Errands.Where(e => e is { Kind: ErrandKind.Trail, State: ErrandState.Active }))
        {
            for (var i = 1; i < e.Spots.Count && i <= e.Got; i++)
                ScenePainter.Track(dl, cam, e.Spots[i - 1].At, e.Spots[i].At, t);
        }

        // De atrás hacia delante.
        var list = new List<(float Y, Action Draw)>();
        void Add(float x, float y, float half, float height, Action draw)
        {
            if (cam.Sees(x, y, half, height))
                list.Add((y, draw));
        }

        foreach (var b in TownMap.Buildings)
        {
            Add(b.X, b.Y, b.Half + 60, b.Height + 60, () =>
            {
                ScenePainter.VillageBuilding(dl, cam, b, t);
                if (b.Id != Stall)
                    return;

                // Detrás del mostrador, vendiendo; y por delante, el género y el toldo.
                NeighborAt(dl, cam, keeper, new Vector2(b.X, b.Y - 25), true, false);
                ScenePainter.VillageStall(dl, cam, b, t);
            });
        }

        foreach (var p in TownMap.Props)
            Add(p.X, p.Y, p.Size, p.Size * 1.7f, () => ScenePainter.VillageProp(dl, cam, p, t));
        foreach (var (id, p) in TownMap.WorkSpots)
        {
            if (id == "stage" && players is { } play)
            {
                Add(p.X, p.Y, 110, 170, () =>
                {
                    ScenePainter.BandstandHalf(dl, cam, false, t);
                    play();
                    ScenePainter.BandstandHalf(dl, cam, true, t);
                });
            }
            else if (works.Contains(id))
            {
                Add(p.X, p.Y, 110, 170, () => ScenePainter.VillageWork(dl, cam, id, t));
            }
        }

        if (works.Contains("benches"))
        {
            foreach (var p in TownMap.Benches)
                Add(p.X, p.Y, 40, 50, () => ScenePainter.VillageBench(dl, cam, p, t));
        }

        if (works.Contains("lamps"))
        {
            foreach (var y in new[] { TownMap.LampY0, TownMap.LampY1 })
            {
                for (var i = 0; i < TownMap.LampXs.Length; i++)
                {
                    var x = TownMap.LampXs[i];
                    Add(x, y, 26, 110, () => ScenePainter.VillageLamp(dl, cam, x, y, t));
                    if (!works.Contains("bunting") || i == 0)
                        continue;
                    var before = TownMap.LampXs[i - 1];
                    Add((x + before) / 2, y + 0.5f, (x - before) / 2, 110, () => ScenePainter.VillageBunting(dl, cam, before, x, y - 88, t));
                }
            }
        }

        if (works.Contains("bridge"))
            Add(TownMap.RiverX + (TownMap.RiverW / 2), TownMap.Bridge.Y + 2, 110, 60, () => ScenePainter.VillageBridgeFront(dl, cam, t));
        Add(TownMap.Telescope.X, TownMap.Telescope.Y, 50, 90, () => ScenePainter.VillageTelescope(dl, cam, TownMap.Telescope, t, !Town.DidToday("stars")));
        Add(TownMap.Bell.X, TownMap.Bell.Y, 50, 110, () => ScenePainter.VillageBell(dl, cam, TownMap.Bell, t, MathF.Max(0, 1 - ((t - bell) / 3))));
        DrawOutdoors(dl, cam, Add);
        DrawHarbor(dl, cam, Add);
        if (works.Contains("bridge") && !Town.DidToday("bottle"))
            Add(TownMap.Bottle.X, TownMap.Bottle.Y, 24, 30, () => ScenePainter.VillageBottle(dl, cam, TownMap.Bottle, t));

        for (var i = 0; i < data.Pickups.Count; i++)
        {
            var p = data.Pickups[i];
            if (!p.Taken)
                Add(p.X, p.Y, 20, 30, () => Item(dl, cam, p.At, p.Kind, false));
        }

        foreach (var e in data.Errands.Where(OnGround))
        {
            foreach (var s in Showing(e))
                Add(s.X, s.Y, 20, 30, () => Item(dl, cam, s.At, Looks(e, s), true));
        }

        foreach (var e in data.Errands.Where(e => e.State is ErrandState.Active or ErrandState.Ready && e.Spots.Count > 0))
        {
            if (e.Kind == ErrandKind.Repair)
                Add(e.Spots[0].X, e.Spots[0].Y, 44, 80, () => ScenePainter.Broken(new Vg(dl, cam.ToScreen(e.Spots[0].At), cam.Scale), e.Item, e.State == ErrandState.Ready, t));
            if (e.Kind != ErrandKind.Hide)
                continue;
            for (var i = 0; i < e.Spots.Count; i++)
            {
                var (k, s) = (i, e.Spots[i]);
                if (s.Done)
                    continue;
                var hide = TownMap.Props.MinBy(p => Vector2.DistanceSquared(new Vector2(p.X, p.Y), s.At))!;
                Add(s.X, s.Y, 40, 60, () => ScenePainter.Kid(new Vg(dl, cam.ToScreen(s.At), cam.Scale * 0.66f), k, t, s.X < hide.X ? -1 : 1, Vector2.Distance(s.At, at) < 90));
            }
        }

        foreach (var (who, story) in data.Stories.Where(x => x.Value.Active))
        {
            var step = Town.StepOf(who);
            var open = step.When != "night" || Night;
            foreach (var s in story.Spots.Where(s => !s.Done))
                Add(s.X, s.Y, 30, 70, () =>
                {
                    if (step.Goal == StoryGoal.Look)
                        ScenePainter.LookMark(new Vg(dl, cam.ToScreen(s.At), cam.Scale), t, open);
                    else
                        Item(dl, cam, s.At, step.What, true);
                });
        }

        foreach (var clue in data.Case is { Active: true } mystery ? mystery.Clues.Where(c => c is { Spot: not null, Found: false }) : Enumerable.Empty<CaseClue>())
            Add(clue.Spot!.X, clue.Spot.Y, 34, 70, () => ScenePainter.ClueOnGround(new Vg(dl, cam.ToScreen(clue.Spot.At), cam.Scale), clue.Says, t, !clue.Night || Night));
        foreach (var c in chicks.Values)
            Add(c.At.X, c.At.Y, 30, 40, () => DrawChick(dl, cam, c));
        if (players != null)
        {
            // Los que andan por la calle se acercan a escuchar; quien toca al lado de tu moogle, no.
            var stage = TownMap.WorkSpots["stage"].At();
            var crowd = walkers.Where(w => w.In == null && w.Def.Id != "momimo").OrderBy(w => w.Def.Id, StringComparer.Ordinal).Take(Listeners.Length).ToList();
            for (var i = 0; i < crowd.Count; i++)
            {
                var (n, spot) = (i, TownMap.Nearest(stage + Listeners[i], works));
                Add(spot.X, spot.Y, 40, 110, () => Listener(dl, cam, crowd[n], spot, n));
            }
        }
        else
        {
            foreach (var w in walkers.Where(w => w.In == null))
                Add(w.At.X, w.At.Y, 40, 110, () => DrawWalker(dl, cam, w));
            list.Add((at.Y + 0.2f, () => DrawMoogle(dl, cam)));
        }

        foreach (var (_, draw) in list.OrderBy(x => x.Y))
            draw();

        // Si una casa o un árbol tapan al moogle, se le ve a través.
        if (players != null)
        {
            ScenePainter.VillageLight(dl, cam, t, raining, raining && Seasons.Now == Season.Winter);
            if (Night)
            {
                // De noche, el quiosco se queda encendido.
                var lit = TownMap.WorkSpots["stage"];
                var lamp = new Vg(dl, cam.ToScreen(lit.At()), cam.Scale);
                lamp.Soft(0, -46, 96, 78, Vg.Col(255, 214, 130), 0.3f, 0.15f);
            }

            return;
        }

        if (TownMap.Buildings.Any(b => at.Y < b.Y && at.Y > b.Y - b.Height && MathF.Abs(at.X - b.X) < b.Half + 10)
            || TownMap.WorkSpots.Any(w => w.Key != RestCatalog.Spring && works.Contains(w.Key) && at.Y < w.Value.Y && at.Y > w.Value.Y - 110 && MathF.Abs(at.X - w.Value.X) < 44)
            || TownMap.Props.Any(p => p.Size > 60 && at.Y < p.Y && at.Y > p.Y - (p.Size * 1.2f) && MathF.Abs(at.X - p.X) < p.Size * 0.42f))
            Ghost(dl, () => DrawMoogle(dl, cam));

        ScenePainter.VillageLight(dl, cam, t, raining, raining && Seasons.Now == Season.Winter);
        if (works.Contains("bridge") && cam.Sees(TownMap.Camp.X, TownMap.Camp.Y, 200, 130) && Town.FireDone && RestCatalog.IsNight(RestView.CampHour(plugin.Config)))
            ScenePainter.StreetCampGlow(dl, cam, TownMap.Camp, walkers.Where(w => w.In == null).Select(w => w.At).Append(at).Min(CampClear), t);

        var stall = TownMap.Building(Stall)!;
        if (cam.Sees(stall.X, stall.Y, 130, 150))
            ScenePainter.StallGlow(dl, cam, t, false);
        if (!Talk.Open && keeper.Line != null && t - keeper.LineAt is > 0 and < 4.6f && cam.Sees(stall.X, stall.Y, 30, 90))
            RoomView.SpeechBubble(dl, cam.ToScreen(new Vector2(stall.X, stall.Y - 100)), keeper.Line, cam.Min, cam.Max, Math.Clamp(cam.Scale, 0.8f, 1.1f) * ImGuiHelpers.GlobalScale);

        // Lo que lleva caliente, con lo que le queda.
        if (!Talk.Open && data.Errands.FirstOrDefault(e => e is { Kind: ErrandKind.Hot, State: ErrandState.Active }) is { } hot)
            ScenePainter.HotPot(new Vg(dl, cam.ToScreen(at - new Vector2(0, 108 + (MathF.Sin(t * 2.4f) * 2))), Math.Clamp(cam.Scale, 0.7f, 1.6f)), Town.Heat(hot), t);

        HarborSays(dl, cam);

        // Avisos encima de los vecinos (o de la puerta de donde estén metidos).
        foreach (var w in walkers)
        {
            var door = w.In == null ? null : TownMap.Building(w.In);
            var p = door == null ? w.At - new Vector2(0, 104) : new Vector2(door.X + (30 * walkers.TakeWhile(o => o != w).Count(o => o.In == w.In && Town.Mark(o.Def.Id) != null)), door.Y - 104);
            if (Talk.With != w.Def.Id && Town.Mark(w.Def.Id) is { } mark && cam.Sees(p.X, p.Y, 20, 20))
                Mark(dl, cam.ToScreen(p + new Vector2(0, MathF.Sin((t * 3) + w.At.X) * 3)), cam.Scale, mark);
            else if (w.In == null && !Talk.Open && w.Line != null && t - w.LineAt is > 0 and < 4.2f && cam.Sees(w.At.X, w.At.Y, 30, 90))
                RoomView.SpeechBubble(dl, cam.ToScreen(w.At - new Vector2(0, 88)), w.Line, cam.Min, cam.Max, Math.Clamp(cam.Scale, 0.8f, 1.1f) * ImGuiHelpers.GlobalScale);
        }
    }

    private void DrawRoom(ImDrawListPtr dl, TownCam cam, Thing? over)
    {
        var room = TownRooms.Get(Inside!);
        ScenePainter.TownInterior(dl, cam, room, Town, t, plugin.Service.Raining);
        if (HostOf(room.Id) is { } host)
        {
            var w = Person(host)!;
            var here = w.In == room.Id;
            var rung = t - called;
            if (!here || (rung is >= 0 and < 1.1f && Talk.With == host))
                ScenePainter.TownAway(dl, cam, room.Host, host, w.Look, t, over is { Kind: "talk" } o1 && o1.Id == host, here ? rung : -1);
            if (here)
                NeighborAt(dl, cam, w, w.RoomAt, false, Talk.With == host);
            ScenePainter.TownCounter(dl, cam, room, Town, t);
        }

        // Las visitas y tu moogle, el de más atrás primero.
        var people = walkers.Where(w => w.In == room.Id && w.Def.Id != HostOf(room.Id)).ToList();
        foreach (var w in people.Where(w => w.RoomAt.Y <= at.Y))
            NeighborAt(dl, cam, w, w.RoomAt, false, Talk.With == w.Def.Id);
        DrawMoogle(dl, cam);
        foreach (var w in people.Where(w => w.RoomAt.Y > at.Y))
            NeighborAt(dl, cam, w, w.RoomAt, false, Talk.With == w.Def.Id);
        if (room.Id == Stall)
        {
            // Está en la calle: con su luz y su lluvia.
            ScenePainter.TownInteriorFront(dl, cam, room, t);
            ScenePainter.VillageLight(dl, cam, t, plugin.Service.Raining, plugin.Service.Raining && Seasons.Now == Season.Winter);
            ScenePainter.StallGlow(dl, cam, t, true);
        }

        // Los avisos debajo y lo que se dice por encima de todo.
        foreach (var talk in new[] { false, true })
        {
            if (HostOf(room.Id) is { } owner && Person(owner) is { } o)
                Aloud(dl, cam, o, o.In == room.Id ? o.RoomAt : room.Host - new Vector2(0, ScenePainter.CallBellHeight - 82), talk);
            foreach (var w in people)
                Aloud(dl, cam, w, w.RoomAt, talk);
        }

        if (room.Id != Stall)
            ScenePainter.TownInteriorFront(dl, cam, room, t);
        if (marker is { } m && path.Count > 0)
            new Vg(dl, cam.ToScreen(m), cam.Scale).Ellipse(0, 0, 12, 5, 0, Vg.Col(255, 255, 255, 170), 2);
    }

    /// <summary>Lo que dice alguien de la habitación, o su aviso de que tiene algo que contar.</summary>
    private void Aloud(ImDrawListPtr dl, TownCam cam, Walker w, Vector2 where, bool talk)
    {
        if (Talk.With == w.Def.Id)
            return;
        var says = !Talk.Open && w.In == Inside && w.Line != null && t - w.LineAt is > 0 and < 6;
        if (says != talk)
            return;
        if (says)
            RoomView.SpeechBubble(dl, cam.ToScreen(where - new Vector2(0, 88)), w.Line!, cam.Min, cam.Max, Math.Clamp(cam.Scale, 0.8f, 1.1f) * ImGuiHelpers.GlobalScale);
        else if (Town.Mark(w.Def.Id) is { } mark)
            Mark(dl, cam.ToScreen(where - new Vector2(0, 104 + (MathF.Sin(t * 3) * 3))), cam.Scale, mark);
    }

    private void DrawMoogle(ImDrawListPtr dl, TownCam cam)
    {
        var look = plugin.Service.Look();
        if (look.Stage == Stage.Egg)
            look = look with { Stage = Stage.Baby };
        var pet = Sim.Pet;
        var pose = MogAnimator.Gaze(MogAnimator.Standing(t, pet, false), face * 0.8f);
        if (Talk.Open && Talk.Mine && Talk.Speaking)
            pose.Mouth = MathF.Sin(t * 16) > 0 ? Mouth.Open : Mouth.Smile;
        pose = gait.Pose(pose, pet);
        dust.Draw(dl, cam, t);
        var p = cam.ToScreen(at);
        var v = new Vg(dl, p, cam.Scale * Body);
        v.Ellipse(0, 1, 23, 6, Vg.Col(20, 20, 40, 70));
        MogPainter.Draw(v, look, pose, t);
    }

    private void DrawWalker(ImDrawListPtr dl, TownCam cam, Walker w) => NeighborAt(dl, cam, w, w.At, true, Talk.With == w.Def.Id);

    private void NeighborAt(ImDrawListPtr dl, TownCam cam, Walker w, Vector2 where, bool street, bool talking)
    {
        if (w == nurse)
        {
            DrawNurse(dl, cam, where, talking);
            return;
        }

        var clock = t + (w.Def.Id[1] * 0.7f);
        var v = new Vg(dl, cam.ToScreen(where), cam.Scale * Body);
        if (!street && !talking && Dozing(w.Def.Id))
        {
            v.Ellipse(0, 1, 25, 6, Vg.Col(20, 20, 40, 70));
            MogPainter.Draw(v, w.Look, MogAnimator.Asleep(clock), clock);
            Snore(v, clock);
            return;
        }

        var pose = MogAnimator.Gaze(MogAnimator.Standing(clock, calm, false), w.Face * 0.8f);
        if (talking && Talk.Speaking && !Talk.Mine)
        {
            pose.Mouth = MathF.Sin(t * 17) > 0 ? Mouth.Open : Mouth.Smile;
            pose.HeadY += MathF.Sin(t * 8) * 1.2f;
        }
        else if (talking && !Talk.Speaking)
        {
            pose.Eyes = Eyes.Happy;
        }

        pose = w.Gait.Pose(pose, calm);
        var place = street || Inside != "forge" || w.Def.Id != "mogferro" ? NeighborPainter.Place.Street : NeighborPainter.Place.Forge;
        NeighborPainter.Hold(ref pose, w.Def.Id, clock, place);
        v.Ellipse(0, 1, 23, 6, Vg.Col(20, 20, 40, 70));
        MogPainter.Draw(v, w.Look, pose, clock);
        NeighborPainter.Front(v, w.Look, pose, w.Def.Id, clock, place);
    }

    /// <summary>Las zetas de quien duerme, que suben y se van.</summary>
    private static void Snore(Vg v, float t)
    {
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.36f) + (i / 3f)) % 1;
            var s = 3.4f + (k * 3.6f);
            var (x, y) = (20 + (k * 20) + (MathF.Sin((t * 2) + i) * 2), -78 - (k * 36));
            var a = MathF.Sin(k * MathF.PI);
            foreach (var (col, w) in new[] { (Vg.Col(52, 40, 84, (int)(210 * a)), 4.4f), (Vg.Col(236, 232, 255, (int)(255 * a)), 2.2f) })
            {
                v.Line(x - s, y - s, x + s, y - s, col, w);
                v.Line(x + s, y - s, x - s, y + s, col, w);
                v.Line(x - s, y + s, x + s, y + s, col, w);
            }
        }
    }

    private void DrawChick(ImDrawListPtr dl, TownCam cam, Chick c)
    {
        var run = t - c.Scare < 1.1f || Vector2.Distance(c.At, c.To) > 60;
        var v = new Vg(dl, cam.ToScreen(c.At - new Vector2(0, run ? MathF.Abs(MathF.Sin(t * 16)) * 7 : 0)), cam.Scale * 0.42f);
        PaissaPainter.Draw(v, run ? PaissaPainter.Pose.Walk : PaissaPainter.Pose.Idle, t, c.Face < 0);
    }

    /// <summary>Algo del suelo: con un destello para que se vea, y más grande si es de un encargo.</summary>
    private void Item(ImDrawListPtr dl, TownCam cam, Vector2 p, string kind, bool wantedItem)
    {
        var v = new Vg(dl, cam.ToScreen(p), cam.Scale * (wantedItem ? 1.15f : 0.95f));
        v.Ellipse(0, 0, 13, 4, Vg.Col(20, 20, 40, 60));
        if (wantedItem)
        {
            var k = 0.5f + (0.5f * MathF.Sin((t * 3) + p.X));
            v.Ellipse(0, -9, 19 + (k * 4), 19 + (k * 4), Vg.Col(255, 236, 140, 40 + (int)(40 * k)));
        }

        ScenePainter.Pickup(v, kind, t);
        var s = MathF.Sin((t * 2.4f) + (p.X * 0.1f));
        if (s > 0.3f)
            v.Star(9, -19, 4.4f * (s - 0.3f), Vg.Col(255, 255, 255, 230), t);
    }

    /// <summary>Repite un dibujo medio transparente, por encima de lo que lo tapa.</summary>
    private static unsafe void Ghost(ImDrawListPtr dl, Action draw)
    {
        var from = dl.VtxBuffer.Size;
        draw();
        var buf = dl.VtxBuffer;
        ImDrawVert* v = buf.Data;
        for (var i = from; i < buf.Size; i++)
        {
            var c = v[i].Col;
            v[i].Col = (c & 0x00FFFFFF) | ((uint)((c >> 24) * 0.5f) << 24);
        }
    }

    /// <summary>«!» (quiere algo) o «?» (ya está hecho: a contárselo) en un bocadillo.</summary>
    private static void Mark(ImDrawListPtr dl, Vector2 p, float scale, char mark)
    {
        var v = new Vg(dl, p, Math.Clamp(scale, 0.7f, 1.6f));
        var done = mark == '?';
        var col = done ? Vg.Col(108, 200, 110) : Vg.Col(255, 204, 72);
        v.Tri(-5, 9, 5, 9, 0, 17, col, Vg.Darken(col, 0.45f), 1.4f);
        v.Circle(0, 0, 13, col, Vg.Darken(col, 0.45f), 1.8f);
        v.Tri(-4, 9, 4, 9, 0, 15, col);
        v.Ellipse(-4, -6, 4, 2.4f, Vg.Col(255, 255, 255, 130));
        var ink = Vg.Col(84, 48, 40);
        if (done)
        {
            // Una palomita: hecho.
            v.Line(-6, 0, -1.6f, 5, ink, 3.4f);
            v.Line(-1.6f, 5, 6.4f, -5, ink, 3.4f);
            return;
        }

        v.Poly(new Vector2[] { new(-2.6f, -8), new(2.6f, -8), new(1.5f, 2), new(-1.5f, 2) }, ink);
        v.Circle(0, 5.6f, 2, ink);
    }

    private void Pops(ImDrawListPtr dl, TownCam cam)
    {
        pops.RemoveAll(p => t - p.Start > 1.5f || t < p.Start - 1);
        foreach (var p in pops)
        {
            var k = MathF.Max(0, t - p.Start) / 1.5f;
            var up = 1 - MathF.Pow(1 - MathF.Min(1, k * 1.6f), 3);
            var at2 = cam.ToScreen(p.At - new Vector2(0, 40 + (up * 62)));
            var v = new Vg(dl, at2, cam.Scale * (1 + (0.3f * up)) * (k > 0.8f ? (1 - k) * 5 : 1));
            if (p.Kind == "heart")
                v.Heart(0, -8, 13, Vg.Col(240, 96, 120));
            else if (p.Kind == "surprise")
                v.Star(0, -8, 10, Vg.Col(255, 220, 100), t);
            else if (!OutdoorPop(v, p.Kind, t))
                ScenePainter.Pickup(v, p.Kind, t);
            for (var i = 0; i < 6; i++)
            {
                var a = (i * MathF.Tau / 6) + 0.4f;
                v.Star(MathF.Cos(a) * (12 + (k * 24)), -9 + (MathF.Sin(a) * (12 + (k * 24))), 3 * (1 - k), Vg.Col(255, 240, 160));
            }

            if (p.Text.Length == 0)
                continue;
            var ts = ImGui.CalcTextSize(p.Text);
            var q = at2 + new Vector2((16 * cam.Scale) + 4, -(12 * cam.Scale) - (ts.Y / 2));
            dl.AddText(q + Vector2.One, Vg.Col(30, 20, 40, (int)(255 * (1 - k))), p.Text);
            dl.AddText(q, Vg.Col(255, 246, 200, (int)(255 * MathF.Min(1, (1 - k) * 3))), p.Text);
        }
    }

    // ---------------- Letreros ----------------

    /// <summary>Hay un bocadillo encima de esto: el de su vecino, o el del dueño si estamos dentro.</summary>
    private bool Speaking(Thing g)
    {
        var who = g.Kind == "talk" ? g.Id : Inside != null ? HostOf(Inside) : null;
        if (g.Kind == "door" && g.Id == Stall)
            who = keeper.Def.Id;
        return !Talk.Open && who != null && Person(who) is { Line: not null } w && t - w.LineAt < (Inside != null ? 6 : 4.2f);
    }

    private void Tag(ImDrawListPtr dl, TownCam cam, Vector2 min, Vector2 size, Thing g, bool hovered)
    {
        var icon = g.Kind switch
        {
            "door" => TownMap.Building(g.Id)!.Kind == TownKind.Gate ? FontAwesomeIcon.SignInAlt : FontAwesomeIcon.DoorOpen,
            "exit" => FontAwesomeIcon.DoorOpen,
            "talk" => Inside != null && !Present(g.Id) ? FontAwesomeIcon.Bell : FontAwesomeIcon.CommentDots,
            "pick" or "errand" or "story" or "chick" => FontAwesomeIcon.HandPaper,
            "sign" or "fix" or "cradle" => FontAwesomeIcon.Hammer,
            "boat" => FontAwesomeIcon.Ship,
            "seaboard" => FontAwesomeIcon.ClipboardList,
            "basket" => FontAwesomeIcon.ShoppingBasket,
            "kid" => FontAwesomeIcon.HandPaper,
            _ => g.Id.StartsWith("wing_", StringComparison.Ordinal) ? FontAwesomeIcon.DoorOpen : FontAwesomeIcon.Search,
        };
        var top = MathF.Min(g.Height, g.Kind == "door" ? 116 : g.Height) + 8;
        var p = cam.ToScreen(g.At - new Vector2(0, top));

        // El letrero baja a los pies mientras un vecino habla, para no pisarle el bocadillo, y con lo que cuelga de la pared, para no taparlo.
        if (g.Kind is not ("door" or "exit") && (g.Height == TownRooms.OnWall || Speaking(g)))
            p = cam.ToScreen(new Vector2(g.At.X, 14 + (MathF.Abs(at.X - g.At.X) < 70 ? MathF.Max(at.Y, g.At.Y) : g.At.Y))) + new Vector2(0, ImGui.GetTextLineHeight() + (8 * ImGuiHelpers.GlobalScale));
        if (g.Kind == "exit" && Inside != null && TownRooms.Get(Inside).Back == null)
            p.Y = min.Y + size.Y;
        WorldHud.Tag(dl, min, size, p, Label(g), icon, hovered, (cam.ToScreen(at - (new Vector2(26, 82) * Body)), cam.ToScreen(at + (new Vector2(26, 6) * Body))));
    }

    private void PlaceLabel(ImDrawListPtr dl, Vector2 min, float right)
        => WorldHud.Place(dl, min, right, Inside == null ? Loc.T("town.zone." + TownMap.ZoneAt(at.X)) : TownText.Room(Inside), Inside == null ? FontAwesomeIcon.MapMarkerAlt : Inside == Stall ? FontAwesomeIcon.Store : FontAwesomeIcon.Home);

    /// <summary>Un círculo que se cierra sobre el moogle y se vuelve a abrir en el sitio nuevo.</summary>
    private void Fade(ImDrawListPtr dl, Vector2 min, Vector2 size, TownCam cam, float dt)
    {
        if (fade <= 0)
            return;
        fade += dt * 2.6f;
        if (fade >= 1 && pending != null)
        {
            var change = pending;
            pending = null;
            change();
        }

        if (fade >= 2)
        {
            fade = 0;
            return;
        }

        var c = cam.ToScreen(at - new Vector2(0, 34));
        var full = size.Length();
        var k = fade < 1 ? 1 - fade : pending == null ? fade - 1 : 0;
        var r = full * k * k;
        if (r < 2)
        {
            dl.AddRectFilled(min, min + size, Vg.Col(24, 16, 36));
            return;
        }

        dl.AddCircle(c, r + full, Vg.Col(24, 16, 36), 72, full * 2);
    }
}
