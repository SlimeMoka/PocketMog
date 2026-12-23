using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>Los recados del día, los paquetes de correos y las historias de los vecinos.</summary>
public sealed partial class TownSim
{
    // ---------------- Recados ----------------

    private static ErrandData MakeErrand(string neighbor, ErrandKind kind, Random r)
    {
        var others = OrderCatalog.Neighbors.Select(n => n.Id).Where(id => id != neighbor).OrderBy(_ => r.Next()).ToList();
        var e = new ErrandData { Neighbor = neighbor, Kind = kind };
        switch (kind)
        {
            case ErrandKind.Parcel:
                e.To.Add(others[0]);
                break;
            case ErrandKind.Gossip:
                e.To.AddRange(others.Take(2));
                e.Need = 2;
                break;
            case ErrandKind.Lost:
                e.Item = r.Next(4).ToString(System.Globalization.CultureInfo.InvariantCulture);
                break;
            case ErrandKind.Gather:
                e.Item = new[] { "mushroom", "acorn", "daisy", "leaf" }[r.Next(4)];
                e.Need = 4 + r.Next(3);
                break;
            case ErrandKind.Chick or ErrandKind.Hide:
                e.Need = 3;
                break;
            case ErrandKind.Trail:
                e.Item = r.Next(4).ToString(System.Globalization.CultureInfo.InvariantCulture);
                e.Need = TrailSteps;
                break;
            case ErrandKind.Repair:
                (e.Item, e.Need) = r.Next(2) == 0 ? ("branch", 3) : ("stone", 3);
                break;
            case ErrandKind.Hot:
                e.To.Add(others[0]);
                break;
            case ErrandKind.Swap:
                e.To.Add(others[0]);
                (e.Item, e.Need) = (new[] { "branch", "stone", "flower", "feather" }[r.Next(4)], 2 + r.Next(2));
                break;
        }

        return e;
    }

    public ErrandData? ErrandOf(string neighbor) => Data.Errands.FirstOrDefault(e => e.Neighbor == neighbor && e.State != ErrandState.Done);

    public IEnumerable<ErrandData> ActiveErrands => Data.Errands.Where(e => e.State is ErrandState.Active or ErrandState.Ready);

    public void AcceptErrand(ErrandData e)
    {
        if (e.State != ErrandState.Offered)
            return;
        e.State = ErrandState.Active;
        e.Got = 0;
        e.Spots = e.Kind switch
        {
            ErrandKind.Lost or ErrandKind.Chick => Scatter(1, rng),
            ErrandKind.Gather => Scatter(e.Need, rng),
            ErrandKind.Repair => Scatter(1, rng),
            ErrandKind.Trail => Trail(rng),
            ErrandKind.Hide => HidingPlaces(rng),
            _ => new List<TownPoint>(),
        };
        e.Need = e.Kind is ErrandKind.Trail or ErrandKind.Hide ? e.Spots.Count : e.Need;
        e.Until = e.Kind == ErrandKind.Hot ? Clock + HotSeconds : 0;
        sim.Touch();
    }

    /// <summary>Huellas que hay hasta el final del rastro y segundos que tarda en enfriarse un plato.</summary>
    private const int TrailSteps = 6;
    public const int HotSeconds = 100;

    private long Clock => new DateTimeOffset(sim.Now).ToUnixTimeSeconds();

    /// <summary>Lo que le queda de calor a lo que lleva, de 0 a 1.</summary>
    public float Heat(ErrandData e) => Math.Clamp((e.Until - Clock) / (float)HotSeconds, 0, 1);

    /// <summary>Un rastro: cada huella está a la vista de la anterior y nunca vuelve sobre sus pasos.</summary>
    private List<TownPoint> Trail(Random r)
    {
        // Si se mete en un rincón, se prueba otro comienzo.
        var best = Tracks(r);
        for (var i = 0; i < 20 && best.Count < TrailSteps; i++)
        {
            var other = Tracks(r);
            best = other.Count > best.Count ? other : best;
        }

        return best;
    }

    private List<TownPoint> Tracks(Random r)
    {
        var works = Data.Works;
        var at = TownMap.RandomSpot(r, works, Taken(), apart: 150);
        var way = r.NextDouble() * Math.Tau;
        var list = new List<TownPoint> { new() { X = at.X, Y = at.Y } };
        for (var tries = 0; list.Count < TrailSteps && tries < 400; tries++)
        {
            var turn = way + ((r.NextDouble() - 0.5) * (tries % 40 < 20 ? 1.6 : 5));
            var far = 150 + (r.NextSingle() * 90);
            var next = at + new Vector2(MathF.Cos((float)turn) * far, MathF.Sin((float)turn) * far * 0.75f);
            if (!TownMap.Free(next.X, next.Y, works, 24) || TownMap.Hidden(next.X, next.Y) || !TownMap.Straight(at, next, works) || list.Any(p => Vector2.Distance(p.At, next) < 120))
                continue;
            (at, way) = (next, turn);
            list.Add(new TownPoint { X = at.X, Y = at.Y });
        }

        return list;
    }

    /// <summary>Detrás de árboles y arbustos del pueblo, repartidos.</summary>
    private static List<TownPoint> HidingPlaces(Random r)
    {
        var list = new List<TownPoint>();
        foreach (var p in TownMap.Props.Where(p => p.Kind is "oak" or "sakura" or "bush" or "fir" && TownMap.ZoneAt(p.X) == "town" && p.Y > TownMap.Top + 40).OrderBy(_ => r.Next()))
        {
            var spot = new Vector2(p.X + (p.Size * (p.Kind == "bush" ? 0.1f : 0.13f) * (r.Next(2) == 0 ? 1 : -1)), p.Y - 3);
            if (list.Any(o => Vector2.Distance(o.At, spot) < 420) || Vector2.Distance(TownMap.Nearest(spot, Array.Empty<string>()), spot) > HideReach - 14)
                continue;
            list.Add(new TownPoint { X = spot.X, Y = spot.Y });
            if (list.Count == 3)
                break;
        }

        return list;
    }

    /// <summary>A esta distancia pilla a quien está escondido.</summary>
    public const float HideReach = 64;

    /// <summary>Arregla lo que está roto, si lleva lo que hace falta.</summary>
    public bool Fix(ErrandData e)
    {
        if (e.State != ErrandState.Active || e.Kind != ErrandKind.Repair || !Take(e.Item, e.Need))
            return false;
        e.Got = e.Need;
        e.Spots.ForEach(s => s.Done = true);
        e.State = ErrandState.Ready;
        Data.Fixed++;
        sim.Touch();
        return true;
    }

    /// <summary>Saca cosas del bolsillo, si hay bastantes.</summary>
    private bool Take(string item, int count)
    {
        var left = Data.Pocket.GetValueOrDefault(item) - count;
        if (left < 0)
            return false;
        if (left == 0)
            Data.Pocket.Remove(item);
        else
            Data.Pocket[item] = left;
        return true;
    }

    /// <summary>Recoge una de las cosas de un recado.</summary>
    public void PickErrand(ErrandData e, TownPoint spot)
    {
        if (e.State != ErrandState.Active || spot.Done)
            return;
        spot.Done = true;
        Advance(e);
    }

    /// <summary>Casi alcanza al pollito: a la tercera se deja coger.</summary>
    public bool CatchChick(ErrandData e)
    {
        if (e.State != ErrandState.Active)
            return false;
        Advance(e);
        return e.State == ErrandState.Ready;
    }

    private void Advance(ErrandData e)
    {
        if (++e.Got >= e.Need)
            e.State = ErrandState.Ready;
        sim.Touch();
    }

    /// <summary>Lo que trae para este vecino de parte de otros. Se entrega aquí mismo y dice de quién venía y qué era.</summary>
    public List<(string From, string What)> Deliver(string neighbor)
    {
        EnsureDay();
        var d = Data;
        var list = new List<(string, string)>();
        foreach (var e in d.Errands.Where(e => e.State == ErrandState.Active && e.To.Contains(neighbor)).ToList())
        {
            if (e.Kind == ErrandKind.Swap)
            {
                if (!Take(e.Item, e.Need))
                {
                    list.Add((e.Neighbor, "pide"));
                    continue;
                }

                e.To.Remove(neighbor);
                e.State = ErrandState.Ready;
                list.Add((e.Neighbor, "cambia"));
                sim.Touch();
                continue;
            }

            e.To.Remove(neighbor);
            e.Cold = e.Kind == ErrandKind.Hot && Heat(e) <= 0;
            list.Add((e.Neighbor, e.Kind switch { ErrandKind.Parcel => "recibe", ErrandKind.Hot => e.Cold ? "frio" : "caliente", _ => "invita" }));
            Advance(e);
        }

        if (d.Parcels.Remove(neighbor))
        {
            d.ParcelsDone++;
            d.ParcelsToday++;
            list.Add(("pomkin", "recibe"));
            Pay(15, 0);
            Tell(new TownNews("parcel", neighbor, 15));
            AddBond(neighbor, 4);
            AddBond("pomkin", 4);
        }

        foreach (var (who, story) in d.Stories)
        {
            if (!story.Active || TaleCatalog.Owner(who) == neighbor || StepOf(who) is not { Goal: StoryGoal.Meet } c || story.Met.Contains(neighbor) || story.Met.Count >= c.Need)
                continue;
            story.Met.Add(neighbor);
            list.Add((TaleCatalog.Owner(who), "invita"));
            sim.Touch();
        }

        return list;
    }

    /// <summary>Cierra un recado hecho y lo paga.</summary>
    public void FinishErrand(ErrandData e)
    {
        if (e.State != ErrandState.Ready)
            return;
        e.State = ErrandState.Done;
        Data.ErrandsDone++;
        var nuts = e.Kind switch { ErrandKind.Parcel => 25, ErrandKind.Lost => 35, ErrandKind.Gather => 40, ErrandKind.Gossip => 35, ErrandKind.Chick => 40, ErrandKind.Repair or ErrandKind.Swap => 50, ErrandKind.Hot => e.Cold ? 25 : 45, _ => 45 };
        Pay(nuts, 1);
        Tell(new TownNews("errand", e.Neighbor, nuts, 1));
        AddBond(e.Neighbor, TownCatalog.ErrandBond);
    }

    // ---------------- Correos ----------------

    public int ParcelsLeft => Math.Max(0, TownCatalog.ParcelsPerDay - Data.ParcelsToday - Data.Parcels.Count);

    /// <summary>Coge los paquetes que queden por repartir hoy, para vecinos distintos.</summary>
    public int TakeParcels()
    {
        EnsureDay();
        var d = Data;
        var n = ParcelsLeft;
        foreach (var id in OrderCatalog.Neighbors.Select(x => x.Id).Where(x => x != "pomkin" && !d.Parcels.Contains(x)).OrderBy(_ => rng.Next()).Take(n).ToList())
            d.Parcels.Add(id);
        sim.Touch();
        return n;
    }

    // ---------------- Historias ----------------

    /// <summary>Las historias que cuenta un vecino: la suya y la que comparte con otro.</summary>
    public static IEnumerable<string> TalesOf(string neighbor)
    {
        yield return neighbor;
        foreach (var d in TaleCatalog.Duos.Where(d => d.Owner == neighbor))
            yield return d.Id;
    }

    public TownStory StoryOf(string tale)
    {
        if (!Data.Stories.TryGetValue(tale, out var s))
            Data.Stories[tale] = s = new TownStory { Format = 1 };
        if (s.Format == 0)
        {
            // De cuando cada capítulo era un solo encargo: sigue por ese mismo, con lo que ya llevara hecho.
            s.Format = 1;
            s.Step = s.Active ? TaleCatalog.Chapter(tale, s.Chapter).Legacy : 0;
        }

        return s;
    }

    /// <summary>El paso por el que va una historia.</summary>
    public StepDef StepOf(string tale)
    {
        var s = StoryOf(tale);
        var steps = TaleCatalog.Chapter(tale, s.Chapter).Steps;
        return steps[Math.Clamp(s.Step, 0, steps.Length - 1)];
    }

    public bool StoryOver(string tale) => StoryOf(tale).Chapter > TaleCatalog.ChaptersOf(tale);

    /// <summary>Le toca contar un capítulo nuevo.</summary>
    public bool StoryReady(string tale)
    {
        var s = StoryOf(tale);
        if (s.Active || StoryOver(tale))
            return false;
        return TaleCatalog.Duo(tale) is { } d ? DuoOpen(d) : Hearts(tale) >= TownCatalog.HeartsFor(s.Chapter);
    }

    /// <summary>Hay confianza con los dos para que cuenten lo suyo.</summary>
    public bool DuoOpen(DuoDef d) => Hearts(d.Owner) >= TaleCatalog.DuoHearts && Hearts(d.Other) >= TaleCatalog.DuoHearts;

    public void AcceptStory(string tale)
    {
        if (!StoryReady(tale))
            return;
        var s = StoryOf(tale);
        s.Active = true;
        s.Step = 0;
        StartStep(tale);
    }

    private void StartStep(string tale)
    {
        var s = StoryOf(tale);
        var step = StepOf(tale);
        s.Met.Clear();
        s.From = step.Goal == StoryGoal.Count ? Counter(step.What) : 0;
        s.Spots = step.Goal switch
        {
            StoryGoal.Find => Scatter(step.Need, rng),
            StoryGoal.Look => new List<TownPoint> { PlaceSpot(step.What, 1) },
            _ => new List<TownPoint>(),
        };
        sim.Touch();
    }

    public void PickStory(string tale, TownPoint spot)
    {
        if (spot.Done)
            return;
        spot.Done = true;
        sim.Touch();
    }

    /// <summary>La historia en la que hay que ir a hablar con ese vecino (nulo: ninguna).</summary>
    public string? TaleFor(string neighbor)
        => Data.Stories.Where(x => x.Value.Active).Select(x => x.Key).FirstOrDefault(id => StepOf(id) is { Goal: StoryGoal.Talk } step && step.Who == neighbor && !StoryOf(id).Met.Contains(neighbor));

    public void Heard(string tale, string neighbor)
    {
        if (!StoryOf(tale).Met.Contains(neighbor))
            StoryOf(tale).Met.Add(neighbor);
        sim.Touch();
    }

    /// <summary>Lo que lleva y lo que hace falta del paso en marcha.</summary>
    public (int Got, int Need) StoryProgress(string tale)
    {
        if (StoryOver(tale))
            return (1, 1);
        var s = StoryOf(tale);
        var c = StepOf(tale);
        var got = c.Goal switch
        {
            StoryGoal.Find or StoryGoal.Look => s.Spots.Count(p => p.Done),
            StoryGoal.Meet or StoryGoal.Talk => s.Met.Count,
            StoryGoal.Give => Data.Pocket.GetValueOrDefault(c.What),
            StoryGoal.Order or StoryGoal.Riddle => 0,
            _ => Spent(c.What) ? c.Need : (int)Math.Clamp(Counter(c.What) - s.From, 0, c.Need),
        };
        return (Math.Min(got, c.Need), c.Need);
    }

    /// <summary>El paso está listo para seguir hablando con quien la cuenta (los rompecabezas y las preguntas se hacen con él).</summary>
    public bool StoryDone(string tale)
    {
        if (!StoryOver(tale) && StepOf(tale).Goal is StoryGoal.Order or StoryGoal.Riddle)
            return true;
        var (got, need) = StoryProgress(tale);
        return got >= need;
    }

    public bool LastStep(string tale) => StoryOf(tale).Step >= TaleCatalog.Chapter(tale, StoryOf(tale).Chapter).Steps.Length - 1;

    /// <summary>Pasa al paso siguiente. Falso si ya era el último: falta acabar el capítulo.</summary>
    public bool StoryNext(string tale)
    {
        var s = StoryOf(tale);
        if (!s.Active || !StoryDone(tale) || LastStep(tale))
            return false;
        Hand(tale);
        s.Step++;
        StartStep(tale);
        return true;
    }

    /// <summary>Entrega lo que pedía el paso, si pedía algo.</summary>
    private void Hand(string tale)
    {
        if (StepOf(tale) is { Goal: StoryGoal.Give } step)
            Take(step.What, step.Need);
    }

    /// <summary>Acaba el capítulo, lo paga y se queda con lo que ha decidido. Devuelve cuál era.</summary>
    public int FinishStory(string tale, int pick = 0)
    {
        var s = StoryOf(tale);
        if (!s.Active || !LastStep(tale) || !StoryDone(tale))
            return 0;
        var chapter = s.Chapter;
        var def = TaleCatalog.Chapter(tale, chapter);
        Hand(tale);
        s.Active = false;
        s.Picks[chapter] = pick;
        s.Chapter++;
        s.Step = 0;
        s.Spots.Clear();
        s.Met.Clear();
        if (TaleCatalog.Duo(tale) is { } duo)
        {
            Pay(TaleCatalog.DuoNuts, TaleCatalog.DuoStamps);
            Tell(new TownNews("duo", duo.Owner, TaleCatalog.DuoNuts, TaleCatalog.DuoStamps, 0, tale));
            AddBond(duo.Owner, TownCatalog.StoryBond);
            AddBond(duo.Other, TownCatalog.StoryBond);
        }
        else
        {
            var (nuts, stamps) = TownCatalog.StoryPay(chapter);
            Pay(nuts, stamps);
            Tell(new TownNews(chapter == TownCatalog.Chapters ? "story_end" : "story", tale, nuts, stamps, chapter));
            AddBond(tale, TownCatalog.StoryBond);
        }

        Reward(def.Picks[Math.Clamp(pick, 0, def.Picks.Length - 1)]);
        return chapter;
    }

    /// <summary>Lo que trae una decisión.</summary>
    private void Reward(string what)
    {
        var cut = what.IndexOf(':');
        var (kind, value) = (what[..cut], what[(cut + 1)..]);
        if (kind == "bond")
        {
            Tell(new TownNews("pick_bond", value));
            AddBond(value, 12);
            return;
        }

        var n = int.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        if (kind == "nuts")
        {
            Pay(n, 0);
            Tell(new TownNews("pick", null, n));
            return;
        }

        if (kind == "shards")
            Data.Shards += n;
        else
            Data.Pocket[kind] = Data.Pocket.GetValueOrDefault(kind) + n;
        Tell(new TownNews("pick", null, 0, 0, n, kind));
    }

    /// <summary>Contadores de la partida que miran las historias y los contratos.</summary>
    public long Counter(string what)
    {
        var p = sim.Profile;
        return what switch
        {
            "harvest" => p.Garden.Harvested,
            "cook" => p.Garden.Cooked,
            "orders" => p.Garden.OrdersDone,
            "wins" => p.Adventure.WinsTotal,
            "trips" => p.Adventure.Successes,
            "adventures" => p.Adventure.Count,
            "treasures" => p.Adventure.TreasuresFound,
            "bugs" => sim.Woods.Data.Caught,
            "games" => p.MinigamesPlayed,
            "quiz" => Data.QuizRight,
            "concerts" => Data.Concerts,
            "parcels" => Data.ParcelsDone,
            "donate" => Data.Donated.Count,
            "sets" => Data.Sets.Count,
            "works" => Data.Works.Count,
            "temper" => Data.Tempered,
            "fuse" => Data.Fused,
            _ => 0,
        };
    }

    /// <summary>Ya no puede subir más (todo donado, todas las obras hechas...): el capítulo se da por cumplido.</summary>
    private bool Spent(string what) => what switch
    {
        "works" => Data.Works.Count >= TownCatalog.Works.Length,
        "donate" => Data.Donated.Count >= MuseumCatalog.Total,
        "sets" => Data.Sets.Count >= MuseumCatalog.Sets.Length,
        _ => false,
    };

    // ---------------- El contrato de Mogtaro ----------------

    public (string What, int Need) Contract
    {
        get
        {
            var day = Data.ContractOn ? Data.ContractDay! : DailyCatalog.GameDay(sim.Now);
            var n = int.Parse(day.Replace("-", string.Empty), System.Globalization.CultureInfo.InvariantCulture);
            return TownCatalog.Contracts[(int)((n * 2654435761L >> 7) % TownCatalog.Contracts.Length)];
        }
    }

    public bool ContractFree => !Data.ContractOn && Data.ContractDay != DailyCatalog.GameDay(sim.Now);

    public int ContractGot => Data.ContractOn ? (int)Math.Clamp(Counter(Contract.What) - Data.ContractFrom, 0, Contract.Need) : 0;

    public bool ContractReady => Data.ContractOn && ContractGot >= Contract.Need;

    public void TakeContract()
    {
        if (!ContractFree)
            return;
        var d = Data;
        d.ContractDay = DailyCatalog.GameDay(sim.Now);
        d.ContractOn = true;
        d.ContractFrom = Counter(Contract.What);
        sim.Touch();
    }

    public void FinishContract()
    {
        if (!ContractReady)
            return;
        var d = Data;
        d.ContractOn = false;

        // El de hoy ya está hecho, aunque se cogiera otro día.
        d.ContractDay = DailyCatalog.GameDay(sim.Now);
        d.Contracts++;
        d.Shards += TownCatalog.ContractShards;
        Pay(TownCatalog.ContractNuts, 1);
        Tell(new TownNews("contract", "mogtaro", TownCatalog.ContractNuts, 1, TownCatalog.ContractShards));
        AddBond("mogtaro", 10);
    }
}
