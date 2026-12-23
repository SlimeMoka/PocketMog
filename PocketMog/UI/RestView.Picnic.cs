using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El pícnic del prado: se elige la comida, se come a bocaditos, se charla con quien venga, se espantan hormigas y se buscan formas en las nubes.</summary>
public sealed partial class RestView
{
    /// <summary>Bocados que tiene el plato y cielos que hay que encontrar.</summary>
    public const int Bites = 6;
    public const int SkyGoal = 5;

    private const float BiteEvery = 6.5f;
    private const float ChewTime = 1.7f;
    private const float AntWalk = 7;

    /// <summary>Lo grandes que son al lado del árbol y del mantel: lo mismo que por el pueblo.</summary>
    private const float SitScale = 0.88f;

    /// <summary>Algo en el cielo: una nube con forma, o una estrella fugaz si es de noche.</summary>
    private sealed class SkyThing
    {
        public string Id = string.Empty;
        public Vector2 At;
        public float K = 1;
        public float Speed;
        public float Born;
        public float FoundAt = -1;
    }

    private readonly List<SkyThing> sky = new();
    private readonly Queue<string> shapes = new();
    private float nextStar = 5;
    private string? food;
    private float servedAt = -1;
    private int eaten;
    private float biteAt = -99;
    private float myBite = -99;
    private float itsBite = -99;
    private float antAt = -99;
    private float antFled = -1;
    private bool antStole;
    private int antWaves;
    private bool picnicFull;

    /// <summary>Lo que se ha puesto en el mantel (nulo: aún se está eligiendo).</summary>
    public string? Food => food;

    /// <summary>Segundos desde que está puesta la mesa.</summary>
    public float Served => servedAt < 0 ? 0 : t - servedAt;

    /// <summary>Ya no queda nada en el plato.</summary>
    public bool Emptied => eaten >= Bites;

    /// <summary>Formas o estrellas que ha encontrado en este pícnic.</summary>
    public int SkyFound { get; private set; }

    /// <summary>De noche no se ven las nubes: se buscan estrellas fugaces.</summary>
    public static bool StarryNow => ScenePainter.LightAt(ScenePainter.Hour).Item1 < 0.2f;

    private Vector2 MySeat => new((w / 2) - 94, 286);

    private Vector2 ItsSeat => new((w / 2) + 94, 284);

    private Vector2 Plate => new(w / 2, 284);

    /// <summary>Con quién se come: alguien que esté libre ahora. A veces no viene nadie, y también está bien.</summary>
    public static string? PicnicGuest(TownSim town, float hour, Random rng)
    {
        var plan = TownRoutine.Plan(TownRoutine.TurnNow, hour, town.Data.Works);
        var free = plan.Where(p => p.Value.Kind != "sleep").Select(p => p.Key).Where(k => OrderCatalog.Neighbor(k) != null).ToList();
        return free.Count > 0 && rng.NextDouble() < 0.85 ? free[rng.Next(free.Count)] : null;
    }

    /// <summary>Pone en el mantel lo que ha elegido: aquí es donde se come y se descansa. Devuelve si ha podido.</summary>
    public bool Serve(string id)
    {
        if (Kind != RestKind.Picnic || food != null)
            return false;
        var got = Town.Picnic(id);
        if (got <= 0)
            return false;
        food = id;
        Gained = got;
        servedAt = biteAt = t;
        lines.Clear();
        line = null;
        Say(true, Phrase(id == plugin.Service.Sim.Pet.FavoriteFood ? "rest_picnic_favorite" : "rest_picnic_food"));
        PicnicStory();
        return true;
    }

    /// <summary>Con cada vecino hay dos charlas de mantel, y luego frases sueltas.</summary>
    private bool PicnicStory()
    {
        if (guest is not { } who || told >= 2 || !TownTalk.Book(who).Story.TryGetValue("picnic " + (((story + told) % 2) + 1), out var scene))
            return false;
        told++;
        foreach (var l in scene)
            Say(l.Who == 'M', l.Text);
        if (told == 1)
            Town.Shared("picnic", who);
        return true;
    }

    private void PicnicChat()
    {
        if (food == null || PicnicStory())
            return;
        if (guest is { } who && TownTalk.Book(who).Of("picnic").Count > 0)
            Say(false, TownTalk.Pick(who, "picnic"));
        else
            Say(true, PicnicThought());
    }

    private string? PicnicThought()
    {
        var kinds = new List<string> { "rest_picnic", "rest_picnic", "rest_picnic_" + Seasons.Now.ToString().ToLowerInvariant() };
        if (StarryNow)
            kinds.Add("rest_picnic_night");
        if (plugin.Service.Raining)
            kinds.Add("rest_picnic_rain");
        if (guest == null)
            kinds.Add("rest_picnic_alone");
        return Phrase(kinds[rng.Next(kinds.Count)]);
    }

    private void Bite()
    {
        eaten++;
        biteAt = t;
        if (guest != null && eaten % 2 == 0)
            itsBite = t;
        else
            myBite = t;
        Sounds.PlayFarm("camp_munch", false, 1, true);
        if (eaten == Bites && !picnicFull)
        {
            picnicFull = true;
            Say(true, Phrase("rest_picnic_full"));
        }
    }

    private void UpdatePicnic(float dt, Vector2 mouse, bool click)
    {
        UpdateSky(dt);
        if (!greeted && t > 0.5f)
        {
            greeted = true;
            Say(true, Phrase("rest_picnic_in"));
        }

        if (food == null)
            return;

        // Se come solo, despacito; si se pulsa el plato, ya mismo.
        if (eaten < Bites && t - biteAt > BiteEvery)
            Bite();
        UpdateAnts();
        if (!Talking && t - servedAt > 5 && t - quietSince > 9)
        {
            quietSince = t;
            if (guest != null && rng.Next(2) == 0)
                PicnicChat();
            else
                Say(true, PicnicThought());
        }

        if (!click)
            return;
        if (AntsHere && antFled < 0 && Vector2.Distance(mouse, AntHead + new Vector2(-14, 0)) < 34)
        {
            antFled = t;
            Sounds.PlayFarm("sea_snap", false, 0.5f, true);
            if (!Talking)
                Say(true, Phrase("rest_picnic_shoo"));
        }
        else if (SkyAt(mouse) is { } s)
        {
            Spot(s);
        }
        else if (eaten < Bites && MathF.Abs(mouse.X - Plate.X) < 42 && MathF.Abs(mouse.Y - Plate.Y + 8) < 24)
        {
            if (t - biteAt > 0.8f)
                Bite();
        }
        else if (OnSeat(mouse, MySeat))
        {
            tickleAt = t;
            Sounds.Play(SoundCue.Pet);
        }
        else if (guest != null && OnSeat(mouse, ItsSeat))
        {
            Chat();
        }
    }

    private static bool OnSeat(Vector2 m, Vector2 seat) => MathF.Abs(m.X - seat.X) < 40 && m.Y < seat.Y + 8 && m.Y > seat.Y - 104;

    // ---------------- El cielo ----------------

    private void UpdateSky(float dt)
    {
        if (StarryNow)
        {
            sky.RemoveAll(s => s.Id != "star" || t - s.Born > 2.6f);
            if (t < nextStar)
                return;
            nextStar = t + 3.4f + ((float)rng.NextDouble() * 3.6f);
            sky.Add(new SkyThing { Id = "star", Born = t, At = new Vector2(w * (0.42f + ((float)rng.NextDouble() * 0.42f)), 34 + ((float)rng.NextDouble() * 34)), Speed = 78 + ((float)rng.NextDouble() * 34) });
            return;
        }

        sky.RemoveAll(s => s.Id == "star" || s.At.X < -80);
        foreach (var s in sky)
            s.At.X -= s.Speed * dt;
        while (sky.Count < 3 || sky.Max(s => s.At.X) < w - 40)
        {
            if (shapes.Count == 0)
            {
                foreach (var id in ScenePainter.CloudShapes.OrderBy(_ => rng.Next()))
                    shapes.Enqueue(id);
            }

            var first = sky.Count == 0;
            var x = first ? w * 0.3f : sky.Max(s => s.At.X) + 128 + ((float)rng.NextDouble() * 44);
            sky.Add(new SkyThing { Id = shapes.Dequeue(), Born = t, At = new Vector2(x, 72 + ((float)rng.NextDouble() * 22)), K = 0.8f + ((float)rng.NextDouble() * 0.24f), Speed = 7.5f });
        }
    }

    private Vector2 SkySpot(SkyThing s) => s.Id == "star" ? s.At + (new Vector2(-1, 0.48f) * s.Speed * (t - s.Born)) : s.At + new Vector2(0, MathF.Sin((t * 0.6f) + s.Born) * 2.4f);

    private SkyThing? SkyAt(Vector2 mouse) => mouse.Y > 128 ? null : sky.Where(s => s.FoundAt < 0 && Vector2.Distance(mouse, SkySpot(s)) < (s.Id == "star" ? 40 : 44 * s.K)).OrderBy(s => Vector2.Distance(mouse, SkySpot(s))).FirstOrDefault();

    /// <summary>Ha visto una forma en una nube, o ha pedido un deseo.</summary>
    private void Spot(SkyThing s)
    {
        s.FoundAt = t;
        SkyFound++;
        Sounds.PlayNote(2 + (SkyFound % 6));
        Blurt(true, Phrase(s.Id == "star" ? "rest_star_wish" : "rest_cloud_" + s.Id));
        if (SkyFound == SkyGoal && Town.Gazed() > 0)
        {
            Say(true, Phrase(s.Id == "star" ? "rest_star_all" : "rest_cloud_all"));
            Sounds.Play(SoundCue.Celebrate);
        }
    }

    // ---------------- Las hormigas ----------------

    private bool AntsHere => antAt > 0 && t - antAt < AntWalk + 7 && (antFled < 0 || t - antFled < 2.4f);

    /// <summary>Dónde va la primera de la fila: viene por la derecha del mantel, llega al plato y vuelve con su miga.</summary>
    private Vector2 AntHead
    {
        get
        {
            var from = new Vector2((w / 2) + 172, 322);
            var to = Plate + new Vector2(34, 7);
            var go = Math.Clamp((t - antAt) / AntWalk, 0, 1);
            if (antFled >= 0)
                return Vector2.Lerp(from, to, Math.Clamp((antFled - antAt) / AntWalk, 0, 1)) + new Vector2((t - antFled) * 110, (t - antFled) * 34);
            return go < 1 ? Vector2.Lerp(from, to, go) : Vector2.Lerp(to, from + new Vector2(60, 12), Math.Clamp((t - antAt - AntWalk) / 7, 0, 1));
        }
    }

    private void UpdateAnts()
    {
        if (eaten >= 2 && eaten < Bites && antWaves < 2 && !AntsHere && t - antAt > 16)
        {
            antWaves++;
            antAt = t;
            antFled = -1;
            antStole = false;
        }

        if (antAt > 0 && antFled < 0 && !antStole && t - antAt >= AntWalk && AntsHere)
        {
            // Han llegado: se llevan una miga, y tan contentas.
            antStole = true;
            if (eaten < Bites - 1)
                eaten++;
            if (!Talking)
                Say(true, Phrase("rest_picnic_ants"));
        }
    }

    // ---------------- El dibujo ----------------

    /// <summary>Sentado en el suelo, atento a quien habla. <paramref name="side"/>: hacia dónde mira.</summary>
    private static MogPose Seated(float clock, bool talk, bool listen, float side, float laugh)
    {
        var p = MogPose.Neutral;
        var breath = MathF.Sin(clock * 1.5f);
        p.Free = true;
        p.Sit = 1;
        p.Dip = 1.5f;
        p.Blush = 0.9f;
        p.Squash = breath * 0.02f;
        p.Wing = -0.2f + (breath * 0.12f);
        p.Sway = MathF.Sin(clock * 0.9f) * 0.2f;
        p.LookX = talk || listen ? side : MathF.Sin(clock * 0.37f) * 0.7f;
        p.HeadTilt = (listen ? side * 0.06f : 0) + (MathF.Sin(clock * 0.7f) * 0.025f);
        p.Eyes = laugh > 0 ? Eyes.Tight : clock % 5.3f > 5.1f ? Eyes.Closed : (clock % 13) > 10 ? Eyes.Happy : Eyes.Open;
        p.Mouth = laugh > 0 ? Mouth.Grin : talk ? (MathF.Sin(clock * 17) > 0 ? Mouth.Open : Mouth.Smile) : Mouth.Smile;
        p.HandL = new Vector2(-9, -15);
        p.HandR = new Vector2(9, -15);
        p.ReachL = p.ReachR = 1;
        if (talk)
        {
            // Las manos también hablan.
            p.HandR = new Vector2(17 + (MathF.Sin(clock * 5) * 3), -25 + (MathF.Cos(clock * 4.1f) * 5));
            p.HandL = new Vector2(-15 + (MathF.Sin(clock * 3.3f) * 2), -20 + (MathF.Sin(clock * 4.6f) * 4));
        }

        return p;
    }

    /// <summary>Un bocado: se lo acerca, muerde y mastica. <paramref name="k"/>: de 0 a 1.</summary>
    private static MogPose Biting(MogPose p, float k, float clock)
    {
        var near = k < 0.25f ? k / 0.25f : Math.Max(0, 1 - ((k - 0.4f) / 0.25f));
        near = near * near * (3 - (2 * near));
        p.HandR = Vector2.Lerp(new Vector2(16, -24), new Vector2(8, -30), near);
        p.HandL = new Vector2(-10, -20);
        p.HeadY = near * 2;
        p.Eyes = k < 0.28f ? Eyes.Open : Eyes.Happy;
        p.Mouth = k < 0.28f ? Mouth.Shout : Mouth.Chew;
        p.Chew = MathF.Abs(MathF.Sin(clock * 12));
        p.Blush = 1.2f;
        return p;
    }

    private void Diner(Vg v, MogLook look, Vector2 seat, float clock, bool talk, bool listen, float side, float bite, float laugh, uint cushion)
    {
        ScenePainter.PicnicCushion(v.At(seat + new Vector2(0, 1), 0, 0.96f), cushion);
        var p = Seated(clock, talk, listen, side, laugh);
        var k = (t - bite) / ChewTime;
        var chewing = k is >= 0 and < 1;
        if (chewing)
            p = Biting(p, k, clock);
        var body = v.At(seat, 0, SitScale);
        var dressed = look with { Busy = true };
        MogPainter.Draw(body, dressed, p, clock);
        if (chewing && food != null && k < 0.5f)
            ItemPainter.Icon(body.At(MogPainter.HandsAt(dressed, p).Right + new Vector2(0, -3), 0, k < 0.3f ? 0.42f : 0.28f), food, t);
    }

    private static readonly Vector2[] PieceSpots = { new(-7, -7), new(8, -7), new(-20, -4), new(21, -4), new(-8, 1), new(9, 1) };

    private void DrawPicnic(ImDrawListPtr dl, Vector2 min, Vector2 size, float s, Vector2 mouse)
    {
        var max = min + size;
        var raining = plugin.Service.Raining;
        var v = new Vg(dl, min, s);
        var garden = plugin.Service.Sim.Garden.Data;
        ScenePainter.PicnicSky(dl, min, max, t, raining);
        foreach (var c in sky)
        {
            var at = SkySpot(c);
            var found = c.FoundAt < 0 ? 0 : Math.Clamp((t - c.FoundAt) * 3, 0, 1);
            if (c.Id == "star")
                ScenePainter.ShootingStar(v.At(at), (t - c.Born) / 2.6f, c.FoundAt >= 0);
            else
                ScenePainter.ShapeCloud(v.At(at, 0, c.K), c.Id, t, found, raining);
        }

        garden.Decor.TryGetValue(GardenSlot.Fence, out var fence);
        ScenePainter.PicnicMeadow(dl, min, max, t, raining, fence);

        // El mantel se extiende al llegar.
        var open = Math.Clamp(t / 0.8f, 0, 1);
        open = 1 - ((1 - open) * (1 - open) * (1 - open));
        var mid = w / 2;
        if (raining)
            ScenePainter.PicnicParasol(v.At(new Vector2(mid, 240)), true, t);
        ScenePainter.PicnicBlanket(v, mid, open, t);
        var ready = Math.Clamp((t - 0.6f) * 2.4f, 0, 1);
        ScenePainter.PicnicBasket(v.At(new Vector2(mid - 24, 256 - ((1 - ready) * 60)), 0, 0.96f), t);
        if (ScenePainter.LightAt(ScenePainter.Hour).Item1 < 0.5f)
            ScenePainter.PicnicLantern(v.At(new Vector2(mid + 5, 254 - ((1 - ready) * 60)), 0, 0.92f), t);
        ScenePainter.PicnicJug(v.At(new Vector2(mid + 32, 258 - ((1 - ready) * 60)), 0, 0.9f), t);

        // Los dos comensales; si está solo, el otro cojín lo ocupa un pajarito.
        var mine = Speaking(true);
        Diner(v, plugin.Service.Look(), MySeat, t, mine, line is { Mine: false }, 0.8f, myBite, Math.Clamp(1 - ((t - tickleAt) / 0.7f), 0, 1), Vg.Col(120, 184, 220));
        if (guest is { } who)
        {
            var arrive = Math.Clamp((t - 0.4f) / 0.7f, 0, 1);
            Diner(v, TownView.LookOf(TownView.Neighbor(who)), ItsSeat - new Vector2(-(1 - arrive) * 130, MathF.Abs(MathF.Sin(arrive * MathF.PI * 2)) * 10), t + 2.7f, Speaking(false), line is { Mine: true }, -0.8f, itsBite, 0, TownView.ColorOf(who));
        }
        else
        {
            ScenePainter.PicnicCushion(v.At(ItsSeat, 0, 0.96f), Vg.Col(250, 206, 120));
            Birds(v.At(ItsSeat + new Vector2(0, -3)));
        }

        // El plato y lo que queda en él.
        var dish = v.At(Plate - new Vector2(0, (1 - ready) * 60));
        ScenePainter.PicnicPlate(dish);
        if (food != null)
        {
            var drop = Math.Clamp((t - servedAt) / 0.4f, 0, 1);
            for (var i = 0; i < Bites - eaten; i++)
                ItemPainter.Icon(dish.At(PieceSpots[i] - new Vector2(0, 7 + ((1 - drop) * 50)), 0, 0.5f), food, t);
            for (var i = 0; i < Math.Min(eaten, 5); i++)
                dish.Circle(-16 + (i * 8), (i * 5 % 7) - 2, 1.1f, Vg.Col(222, 170, 104));
        }

        if (AntsHere)
        {
            var head = AntHead;
            var back = antStole || antFled >= 0;
            var dir = back ? new Vector2(1, 0.26f) : new Vector2(-1, -0.26f);
            for (var i = 0; i < 5; i++)
            {
                var a = v.At(head - (dir * i * 13) + new Vector2(0, MathF.Sin((t * 6) + i)), 0, 1.15f);
                if (!back)
                    a.Stretch = new Vector2(-1, 1);
                ScenePainter.PicnicAnt(a, t + i, antStole && i % 2 == 0, antFled >= 0);
            }
        }

        if (raining)
            ScenePainter.PicnicParasol(v.At(new Vector2(mid, 240)), false, t);
        ScenePainter.PicnicFront(dl, min, max, t, raining);

        // Lo que se acaba de encontrar en el cielo.
        foreach (var c in sky.Where(c => c.FoundAt >= 0 && t - c.FoundAt < 1.1f))
        {
            var k = (t - c.FoundAt) / 1.1f;
            for (var i = 0; i < 9; i++)
            {
                var (sn, cs) = MathF.SinCos(i * MathF.Tau / 9);
                var at = SkySpot(c) + (new Vector2(cs, sn * 0.8f) * (20 + (k * 34)));
                v.Star(at.X, at.Y, 4.6f * (1 - k), Vg.Col(255, 222, 120), k * 4);
            }
        }

        var tall = MogPainter.HeightOf(plugin.Service.Look().Stage) * SitScale;
        Bubble(dl, min, max, s, MySeat - new Vector2(0, tall + 12), ItsSeat - new Vector2(0, (MogPainter.HeightOf(Stage.Adult) * SitScale) + 12));
        if (food == null)
            return;
        if (SkyAt(mouse) != null || (AntsHere && antFled < 0 && Vector2.Distance(mouse, AntHead + new Vector2(-14, 0)) < 34) || OnSeat(mouse, MySeat) || (guest != null && OnSeat(mouse, ItsSeat)) || (eaten < Bites && MathF.Abs(mouse.X - Plate.X) < 42 && MathF.Abs(mouse.Y - Plate.Y + 8) < 24))
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
    }

    /// <summary>Dos pajaritos que aprovechan el cojín libre.</summary>
    private void Birds(Vg v)
    {
        for (var i = 0; i < 2; i++)
        {
            var hop = MathF.Max(0, MathF.Sin((t * 2.6f) + (i * 2.4f)) - 0.6f) * 12;
            var peck = MathF.Max(0, MathF.Sin((t * 3.1f) + (i * 1.3f))) * 0.4f;
            var b = v.At(new Vector2(-11 + (i * 23), -hop), (i == 0 ? -1 : 1) * peck, 1.5f);
            if (i == 0)
                b.Stretch = new Vector2(-1, 1);
            var col = i == 0 ? Vg.Col(246, 176, 92) : Vg.Col(120, 176, 226);
            b.Line(-1.4f, 0, -1.4f, -3, Craft.L, 1);
            b.Line(1.6f, 0, 1.6f, -3, Craft.L, 1);
            b.Fan(new Vector2(0, -7), Craft.Soft(new(-1, -2), new(5, -4), new(11, -9), new(4, -10), new(0, -15), new(-6, -13), new(-6, -6)), col, Craft.L, 1.3f);
            b.Ellipse(-1, -5.4f, 3.4f, 2.6f, Vg.Lighten(col, 0.6f));
            b.Fan(new Vector2(3, -8), Craft.Soft(new(0, -9), new(6, -9.4f), new(7, -7), new(1, -6)), Vg.Darken(col, 0.14f), Craft.L, 0.9f);
            b.Circle(-3.2f, -11, 1, Craft.L);
            b.Tri(-6, -11, -6, -8.8f, -9.4f, -9.6f, Vg.Col(246, 150, 60), Craft.L, 0.8f);
        }
    }
}
