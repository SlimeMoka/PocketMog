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

public enum RestKind
{
    /// <summary>El baño en las termas de la colina, en buena compañía.</summary>
    Spring,

    /// <summary>La siesta en la hamaca: se mece al compás de las olas.</summary>
    Hammock,

    /// <summary>El masaje de Nacarina, que busca los nudos con las manos.</summary>
    Massage,

    /// <summary>El pícnic en el prado del huerto: se come despacio y se buscan formas en las nubes.</summary>
    Picnic,

    /// <summary>La hoguera de la playa: se tuestan nubes de azúcar y los vecinos cuentan historias.</summary>
    Campfire,
}

/// <summary>
/// Un rato de descanso visto de cerca, en el sitio de la escena del pueblo o del huerto. Todo se mide con la escena a 330 de alto. Aquí va lo que se ve y lo que se
/// toca; los números están en <see cref="RestCatalog"/>.
/// </summary>
public sealed partial class RestView
{
    public const float Tall = 330;

    // ---------------- La hamaca ----------------
    public const int Waves = 8;
    private const float Beat = 3.3f;
    private const float FirstWave = 3.4f;
    private const float Perfect = 0.15f;
    private const float Good = 0.34f;
    private const float CrabWalk = 4.6f;
    private const float DreamTime = 7;
    private static readonly int[] CrabWaves = { 2, 5 };

    // ---------------- El masaje ----------------
    public const int Knots = 6;
    private const float KnotTime = 2.6f;
    private const float KnotStart = 2.6f;

    private const string Capy = "capybara";

    private readonly Plugin plugin;
    private readonly Random rng = new();
    private readonly PetData calm = new() { Happiness = 90 };
    private float t;
    private float w = 440;

    /// <summary>Una frase y quién la dice (nulo: el moogle de casa).</summary>
    private readonly record struct Said(string? Who, string Text)
    {
        public bool Mine => Who == null;
    }

    // Quién habla y lo que falta por decir.
    private readonly Queue<Said> lines = new();
    private readonly Queue<string> recent = new();
    private Said? line;
    private float lineAt;
    private float lineFor;
    private float quietSince;

    // Las termas.
    private readonly string? guest;
    private readonly int story;
    private int told;
    private bool greeted;
    private float soakFor;
    private float duckX;
    private float duckTo;
    private float quackAt = -9;
    private float tickleAt = -9;
    private bool fullTold;
    private readonly List<(Vector2 At, float Since)> splashes = new();

    // La hamaca.
    private readonly float[] marks = new float[Waves];
    private readonly bool[] done = new bool[Waves];
    private float swing = 0.25f;
    private float swingPhase;
    private float judgedAt = -9;
    private int judged;
    private int crab = -1;
    private float crabAt = -99;
    private float crabX;
    private bool crabLeft;
    private float crabScared = -9;
    private float pinchAt = -9;
    private float dreamAt = -1;
    private int dream;
    private bool woke;
    private int waveHeard = -1;

    // El masaje.
    private int knot = -1;
    private float knotAt;
    private float hopAt = -9;
    private Vector2 handFrom;
    private Vector2 handTo;
    private float pressAt = -9;
    private float pressSpot = 0.5f;
    private int aimed = -1;
    private int pressed;
    private float endAt = -1;

    public RestView(Plugin plugin, RestKind kind, string? guest = null, string[]? party = null)
    {
        this.plugin = plugin;
        Kind = kind;
        this.guest = kind == RestKind.Massage ? SeaCatalog.Nurse : kind == RestKind.Spring ? guest ?? Capy : kind == RestKind.Picnic ? guest : null;
        this.party = party ?? Array.Empty<string>();
        story = kind switch { RestKind.Picnic => Town.Data.Picnics, RestKind.Campfire => Town.Data.Fires, _ => Town.Data.Soaks };
        dream = rng.Next(Dreams);
        if (kind == RestKind.Massage)
            handFrom = handTo = Rest;
        if (kind == RestKind.Campfire)
            campHour = CampHour(plugin.Config) is var hour && RestCatalog.IsNight(hour) ? hour : campHour;
    }

    /// <summary>Con quién coincide: con quien tenga las termas en su rutina ahora, a veces con otro que esté libre y, si no, con la capibara.</summary>
    public static string? GuestFor(TownSim town, float hour, Random rng)
    {
        var plan = TownRoutine.Plan(TownRoutine.TurnNow, hour, town.Data.Works);
        if (plan.FirstOrDefault(p => p.Value.Spot == RestCatalog.Spring).Key is { } there)
            return there;
        var free = plan.Where(p => p.Value.Kind is not ("sleep" or "work")).Select(p => p.Key).ToList();
        return free.Count > 0 && rng.NextDouble() < 0.6 ? free[rng.Next(free.Count)] : null;
    }

    /// <summary>La hora que cuenta para encender la hoguera: con el pueblo siempre de día manda la hora de Eorzea, para que también tenga sus noches.</summary>
    public static float CampHour(Configuration config) => config.DayCycle == DayCycle.AlwaysDay ? (float)GameClock.EorzeaHour : ScenePainter.Hour;

    public RestKind Kind { get; }

    /// <summary>Energía que ha recuperado en este rato.</summary>
    public float Gained { get; private set; }

    /// <summary>La siesta ha terminado y se enseña lo que ha descansado.</summary>
    public bool Finished { get; private set; }

    /// <summary>Ha acabado solo: se puede volver al pueblo.</summary>
    public bool Over { get; private set; }

    public bool Dreaming => dreamAt >= 0 && !Finished;

    public float Clock => t;

    /// <summary>Hasta dónde llega el cartel de arriba a la izquierda, en las medidas de la escena: las conchas se ponen después.</summary>
    public float TagEnd { get; set; }

    public string? Guest => guest;

    /// <summary>Ola por la que va (de 1 a 8) y lo bien que lo lleva, de 0 a 1.</summary>
    public int Wave => Math.Min(Waves, done.Count(d => d) + 1);

    public float Score => Math.Clamp(marks.Sum() / Waves, 0, 1);

    public bool Talking => line != null || lines.Count > 0;

    private TownSim Town => plugin.Service.Sim.Town;

    private Sounds Sounds => plugin.Service.Sounds;

    private string Me => plugin.Service.Sim.Pet.Name;

    private Vector2 MyBath => new(w * 0.36f, 272);

    private Vector2 GuestBath => new(w * 0.665f, 246);

    // ---------------- Lo que se dicen ----------------

    private string Fill(string text) => text.Replace("{m}", Me, StringComparison.Ordinal).Replace("{name}", Me, StringComparison.Ordinal);

    private string? Phrase(string category)
    {
        var all = Loc.Phrases(category);
        if (all.Count == 0)
            return null;
        var fresh = all.Where(p => !recent.Contains(p)).ToList();
        var pick = fresh.Count > 0 ? fresh[rng.Next(fresh.Count)] : all[rng.Next(all.Count)];
        recent.Enqueue(pick);
        while (recent.Count > 24)
            recent.Dequeue();
        return pick;
    }

    private void Say(bool mine, string? text, string? who = null)
    {
        if (text != null)
            lines.Enqueue(new Said(mine ? null : who ?? guest ?? string.Empty, Fill(text)));
    }

    /// <summary>Lo dice ya, aunque hubiera algo a medias.</summary>
    private void Blurt(bool mine, string? text)
    {
        if (text == null)
            return;
        lines.Clear();
        line = null;
        Say(mine, text);
    }

    /// <summary>«M:hola|N:hola|M:adiós»: una conversación corta en una sola frase.</summary>
    private void Exchange(string? packed)
    {
        foreach (var part in (packed ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries))
            Say(part.StartsWith("M:", StringComparison.Ordinal), part.Length > 2 && part[1] == ':' ? part[2..] : part);
    }

    /// <summary>Sigue la conversación o empieza otra. Con cada vecino hay tres charlas de agua, y luego frases sueltas.</summary>
    public void Chat()
    {
        if (Kind is not (RestKind.Spring or RestKind.Picnic or RestKind.Campfire))
            return;
        if (Talking)
        {
            Skip();
            return;
        }

        if (Kind == RestKind.Picnic)
        {
            PicnicChat();
            return;
        }

        if (Kind == RestKind.Campfire)
        {
            NextStory();
            return;
        }

        if (guest is not { } who || who == Capy)
        {
            Exchange(Phrase("rest_capy_talk"));
            return;
        }

        var book = TownTalk.Book(who);
        if (told < 3 && book.Story.TryGetValue("termas " + (((story + told) % 3) + 1), out var scene))
        {
            told++;
            foreach (var l in scene)
                Say(l.Who == 'M', l.Text);
            if (told == 1)
                Town.Bathed(who);
            return;
        }

        var loose = book.Of("termas");
        if (loose.Count > 0)
            Say(false, TownTalk.Pick(who, "termas"));
        else
            Say(true, Phrase("rest_spa"));
    }

    private void Skip()
    {
        line = null;
        Speak();
    }

    private void Speak()
    {
        if (line != null || lines.Count == 0)
            return;
        var next = lines.Dequeue();
        line = next;
        lineAt = t;
        lineFor = Math.Clamp(1.7f + (next.Text.Length * 0.052f), 2.2f, 7.5f);
        if (next.Mine)
            Sounds.Play(SoundCue.Speak);
        else if (next.Who is { Length: > 0 } who && who != Capy)
            Sounds.PlayNeighbor(who, next.Text);
        else
            Sounds.PlayFarm("pet_boar", true);
    }

    private bool Speaking(bool mine) => line is { } l && l.Mine == mine && t - lineAt < lineFor * 0.7f;

    /// <summary>Qué piensa en el agua: a veces de la hora, del tiempo que hace o de la estación.</summary>
    private string? Musing()
    {
        var kinds = new List<string> { "rest_spa", "rest_spa", "rest_spa_" + Seasons.Now.ToString().ToLowerInvariant() };
        if (ScenePainter.Hour is < 6 or >= 20)
            kinds.Add("rest_spa_night");
        if (plugin.Service.Raining)
            kinds.Add(Seasons.Now == Season.Winter ? "rest_spa_snow" : "rest_spa_rain");
        if (guest == Capy)
            kinds.Add("rest_capy");
        return Phrase(kinds[rng.Next(kinds.Count)]);
    }

    // ---------------- Lo que pasa ----------------

    /// <summary><paramref name="mouse"/>, en las medidas de la escena. <paramref name="click"/>: pulsa ahí; <paramref name="key"/>: la barra espaciadora.</summary>
    private void Update(float dt, Vector2 mouse, bool click, bool key)
    {
        t += dt;
        if (line != null && t - lineAt > lineFor)
        {
            line = null;
            quietSince = t;
        }

        Speak();
        switch (Kind)
        {
            case RestKind.Spring: UpdateSpring(dt, mouse, click); break;
            case RestKind.Hammock: UpdateHammock(dt, mouse, click, key); break;
            case RestKind.Picnic: UpdatePicnic(dt, mouse, click); break;
            case RestKind.Campfire: UpdateCamp(dt, mouse, click, key); break;
            default: UpdateMassage(mouse, click, key); break;
        }
    }

    private void UpdateSpring(float dt, Vector2 mouse, bool click)
    {
        // El agua descansa a sorbitos: así no se guarda la partida en cada fotograma.
        soakFor += dt;
        if (soakFor >= 0.5f)
        {
            Gained += Town.Soak(soakFor);
            soakFor = 0;
        }

        if (!greeted && t > 1.6f)
        {
            greeted = true;
            Say(true, Phrase("rest_spa_in"));
            Chat2();
        }

        if (!fullTold && t > 4 && !Talking && Gained > 0 && (Town.SoakLeft <= 0 || plugin.Service.Sim.Pet.Energy >= 99.9f))
        {
            fullTold = true;
            Say(true, Phrase("rest_spa_full"));
        }

        if (!Talking && greeted && t - quietSince > 9)
        {
            quietSince = t;
            if (guest != null && guest != Capy && rng.Next(2) == 0 && TownTalk.Book(guest).Of("termas").Count > 0)
                Say(false, TownTalk.Pick(guest, "termas"));
            else
                Say(true, Musing());
        }

        // El patito va a su aire.
        if (duckTo <= 0)
            (duckX, duckTo) = (w * 0.58f, w * 0.7f);
        if (MathF.Abs(duckTo - duckX) < 2)
            duckTo = w * (0.5f + ((float)rng.NextDouble() * 0.32f));
        duckX += Math.Clamp(duckTo - duckX, -1, 1) * dt * 5;
        splashes.RemoveAll(s => t - s.Since > 1);
        if (!click)
            return;
        if (Vector2.Distance(mouse, new Vector2(duckX, 296)) < 26)
        {
            quackAt = t;
            Sounds.PlayFarm("sea_duck", false, 1, true);
        }
        else if (OnMe(mouse))
        {
            tickleAt = t;
            splashes.Add((MyBath + new Vector2(0, 4), t));
            Sounds.PlayFarm("sea_drip", false, 1, true);
        }
        else if (OnGuest(mouse))
        {
            Chat();
        }
        else if (mouse.Y > ScenePainter.SpaBack + 6 && MathF.Abs(mouse.X - (w / 2)) < ScenePainter.SpaHalf(w, mouse.Y) - 8)
        {
            splashes.Add((mouse, t));
            Sounds.PlayFarm("sea_drip");
        }
    }

    /// <summary>La primera charla, sin saltarse el saludo.</summary>
    private void Chat2()
    {
        if (guest is { } who && who != Capy && TownTalk.Book(who).Story.TryGetValue("termas " + ((story % 3) + 1), out var scene))
        {
            told = 1;
            foreach (var l in scene)
                Say(l.Who == 'M', l.Text);
            Town.Bathed(who);
        }
        else
        {
            Exchange(Phrase("rest_capy_talk"));
        }
    }

    private bool OnMe(Vector2 m) => MathF.Abs(m.X - MyBath.X) < 42 && m.Y < MyBath.Y + 10 && m.Y > MyBath.Y - 104;

    private bool OnGuest(Vector2 m) => MathF.Abs(m.X - GuestBath.X) < 42 && m.Y < GuestBath.Y + 10 && m.Y > GuestBath.Y - 92;

    private static float WavePeak(int i) => FirstWave + (i * Beat);

    /// <summary>Hasta dónde llega el agua: sube, toca las conchas y se va.</summary>
    private float Reach()
    {
        if (dreamAt >= 0)
            return 0.3f + (0.2f * MathF.Sin(t * 0.9f));
        var best = 0.08f + (0.04f * MathF.Sin(t * 1.3f));
        for (var i = 0; i < Waves; i++)
        {
            var d = t - WavePeak(i);
            if (d is > -1.7f and < 1.6f)
                best = MathF.Max(best, d < 0 ? MathF.Pow(MathF.Cos(d / 1.7f * MathF.PI / 2), 1.6f) : MathF.Pow(MathF.Cos(d / 1.6f * MathF.PI / 2), 1.3f));
        }

        return best;
    }

    private void Judge(int i, int how)
    {
        done[i] = true;
        marks[i] = how switch { 2 => 1, 1 => 0.6f, _ => 0 };
        (judged, judgedAt) = (how, t);
        if (how > 0)
        {
            swing = Math.Min(1, swing + (how == 2 ? 0.17f : 0.1f));
            Sounds.PlayFarm("sea_creak", false, how == 2 ? 1 : 0.7f, true);
            if (how == 2)
                Sounds.PlayNote(2 + (i % 5));
        }
        else
        {
            swing = Math.Max(0.12f, swing - 0.2f);
        }

        if (i is 1 or 3 or 6 && !Talking)
            Say(true, Phrase(how > 0 ? "rest_nap_good" : "rest_nap_miss"));
    }

    private void UpdateHammock(float dt, Vector2 mouse, bool click, bool key)
    {
        swingPhase += dt * MathF.Tau / Beat;
        if (Finished)
            return;
        if (dreamAt >= 0)
        {
            if (t - dreamAt > DreamTime || ((click || key) && t - dreamAt > 2.2f))
                WakeUp();
            return;
        }

        if (!greeted && t > 0.5f)
        {
            greeted = true;
            Say(true, Phrase("rest_nap_start"));
        }

        // Las olas que se han ido sin mecer.
        for (var i = 0; i < Waves; i++)
        {
            if (!done[i] && t - WavePeak(i) > Good)
                Judge(i, 0);
            if (waveHeard < i && WavePeak(i) - t < 0.9f)
            {
                waveHeard = i;
                Sounds.PlayFarm("sea_wave", true);
            }
        }

        // El cangrejo, que se acerca por la arena mientras tanto.
        foreach (var c in CrabWaves)
        {
            if (crab < c && t > WavePeak(c) - (Beat * 0.45f))
            {
                crab = c;
                crabAt = t;
                crabScared = -9;
                crabLeft = rng.Next(2) == 0;
            }
        }

        var walking = crabAt > 0 && crabScared < 0 && t - crabAt < CrabWalk;
        var k = Math.Clamp((t - crabAt) / CrabWalk, 0, 1);
        if (crabScared < 0)
            crabX = crabLeft ? -20 + (((w * 0.42f) + 20) * k) : w + 20 - (((w * 0.42f) + 20) * k);
        else
            crabX += (crabLeft ? -1 : 1) * dt * 190;
        if (crabAt > 0 && crabScared < 0 && pinchAt < crabAt && t - crabAt >= CrabWalk)
        {
            // Pellizco: se pierde lo ganado en una ola.
            pinchAt = t;
            crabScared = t;
            swing = Math.Max(0.12f, swing - 0.3f);
            for (var i = Waves - 1; i >= 0; i--)
            {
                if (marks[i] <= 0)
                    continue;
                marks[i] = 0;
                break;
            }

            Blurt(true, Phrase("rest_nap_crab"));
            Sounds.Play(SoundCue.Sad);
        }

        if (click && walking && Vector2.Distance(mouse, new Vector2(crabX, 302)) < 30)
        {
            crabScared = t;
            Sounds.PlayFarm("sea_snap", false, 0.6f, true);
            if (!Talking)
                Say(true, Phrase("rest_nap_shoo"));
            return;
        }

        if (click || key)
        {
            for (var i = 0; i < Waves; i++)
            {
                var off = MathF.Abs(t - WavePeak(i));
                if (done[i] || off > 0.8f)
                    continue;
                Judge(i, off <= Perfect ? 2 : off <= Good ? 1 : 0);
                break;
            }
        }

        if (done[Waves - 1] && t > WavePeak(Waves - 1) + 1.5f)
        {
            dreamAt = t;
            lines.Clear();
            line = null;
            Sounds.Play(SoundCue.Sleep);
        }
    }

    /// <summary>Se despierta y se ve lo que ha descansado.</summary>
    public void WakeUp()
    {
        if (woke)
            return;
        woke = true;
        Finished = true;
        Gained = Town.Nap(Score);
        Say(true, Phrase(Score >= 0.7f ? "rest_nap_end_good" : "rest_nap_end"));
        Sounds.Play(SoundCue.Wake);
    }

    // El masaje, en las medidas de la caracola por dentro.
    private static readonly Vector2 Bed = new(101, 272);

    /// <summary>Lo grandes que son los dos: lo mismo que al pasear por la caracola.</summary>
    private const float MogScale = 0.8f;
    private const float NurseScale = 1.22f;

    /// <summary>Por dónde tiene los nudos: de 0, en la nuca, a 1, en los pies.</summary>
    private static readonly float[] KnotSpots = { 0.42f, 0.56f, 0.68f, 0.48f, 0.62f, 0.4f };

    private Vector2 Back(float k) => Bed + (MogPainter.ProneBack(plugin.Service.Look(), k) * MogScale);

    private Vector2 KnotAt(int i) => Back(KnotSpots[i]) + new Vector2(0, 5);

    /// <summary>Donde espera con las manos, sin tocar.</summary>
    private Vector2 Rest => Back(0.56f) - new Vector2(0, 5);

    private static float RoomScale(Vector2 size) => MathF.Max(size.Y / 156, size.X / 330);

    private static Vector2 RoomFrom(Vector2 size)
    {
        var s = RoomScale(size);
        return new Vector2(Math.Max(0, 122 - (size.X / s / 2)), Math.Max(0, 312 - (size.Y / s)));
    }

    /// <summary>Lleva las manos a otro sitio.</summary>
    private void Reach(Vector2 to)
    {
        handFrom = Hands();
        handTo = to;
        hopAt = t;
    }

    private const float HopTime = 0.34f;

    private Vector2 Hands()
    {
        var k = Math.Clamp((t - hopAt) / HopTime, 0, 1);
        k = k * k * (3 - (2 * k));
        return Vector2.Lerp(handFrom, handTo, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 5);
    }

    private void Press()
    {
        pressed++;
        Reach(KnotAt(knot));
        hopAt = t - (HopTime * 0.6f);
        pressSpot = KnotSpots[knot];
        pressAt = t + (HopTime * 0.4f);
        Sounds.PlayFarm("sea_press", false, 1, true);
        if (knot is 1 or 3 && !Talking)
            Say(true, Phrase("rest_massage_me"));
        else if (knot is 2 or 4 && !Talking)
            Say(false, Phrase("rest_massage_knot"));
        knot++;
        knotAt = t + 0.5f;
        if (knot < Knots)
            return;
        endAt = t;
        lines.Clear();
        Say(false, Phrase("rest_massage_end"));
        Say(true, Phrase("rest_massage_bye"));
    }

    private void UpdateMassage(Vector2 mouse, bool click, bool key)
    {
        if (!greeted && t > 0.3f)
        {
            greeted = true;
            Gained = RestCatalog.MassageEnergy;
            Say(false, Phrase("rest_massage_start"));
        }

        if (knot < 0 && t > KnotStart)
            (knot, knotAt) = (0, t);
        if (knot is >= 0 and < Knots && t >= knotAt)
        {
            // Las manos ya van hacia el siguiente, sin apretar todavía.
            if (aimed != knot)
            {
                aimed = knot;
                Reach(KnotAt(knot) - new Vector2(0, 11));
            }

            var on = click && Vector2.Distance(mouse, KnotAt(knot)) < 17;
            if (on || key || t - knotAt > KnotTime)
                Press();
        }

        if (endAt >= 0 && !Finished && t - endAt > 1.2f)
        {
            Finished = true;
            Sounds.PlayFarm("sea_heal", false, 0.8f, true);
        }

        if (Finished && !Talking && t - endAt > 3)
            Over = true;
    }

    // ---------------- El dibujo ----------------

    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, Vector2 screenMouse, bool click, bool key)
    {
        var s = size.Y / Tall;
        w = size.X / s;
        if (Kind == RestKind.Massage)
        {
            var scale = RoomScale(size);
            var cam = new TownCam(min, size, RoomFrom(size), scale);
            Update(dt, cam.ToTown(screenMouse), click, key);
            DrawMassage(dl, cam);
            return;
        }

        var mouse = (screenMouse - min) / s;
        Update(dt, mouse, click, key);
        switch (Kind)
        {
            case RestKind.Spring: DrawSpring(dl, min, size, s, mouse); break;
            case RestKind.Picnic: DrawPicnic(dl, min, size, s, mouse); break;
            case RestKind.Campfire: DrawCamp(dl, min, size, s, mouse); break;
            default: DrawHammock(dl, min, size, s, mouse); break;
        }
    }

    private static float BubbleScale(float s) => Math.Clamp(s, 0.95f, 1.15f) * ImGuiHelpers.GlobalScale;

    /// <summary>El moogle sin ropa ni sombrero, que se va a mojar.</summary>
    private static MogLook Bare(MogLook look) => look with { Hat = "hat_none", Accessory = "acc_none", Outfit = "outfit_none", PlainForm = true, Busy = true, AdvHead = null, AdvBody = null };

    private void DrawSpring(ImDrawListPtr dl, Vector2 min, Vector2 size, float s, Vector2 mouse)
    {
        var max = min + size;
        var raining = plugin.Service.Raining;
        ScenePainter.SpaScene(dl, min, max, t, raining);
        var v = new Vg(dl, min, s);

        // Al fondo, quien ya estaba dentro.
        var g = GuestBath;
        var gBob = MathF.Sin((t * 1.2f) + 1) * 1.4f;
        if (guest == Capy)
        {
            ScenePainter.Capybara(v.At(g + new Vector2(0, gBob - 2), 0, 1.16f), t, Math.Clamp(1 - ((t - lineAt) / 0.6f), 0, 1) * (line is { Mine: false } ? 1 : 0));
        }
        else if (guest is { } who)
        {
            var look = Bare(TownView.LookOf(TownView.Neighbor(who)));
            Bather(v, look, g, 1.0f, gBob, t + 2.4f, Speaking(false), line is { Mine: true }, -0.7f, TownView.ColorOf(who), 0);
        }

        ScenePainter.SpaCover(dl, min, max, t, g.Y);
        ScenePainter.SpaRipples(v, g.X + (guest == Capy ? 8 : 0), g.Y, guest == Capy ? 50 : 33, t, 0.4f);
        for (var i = 0; i < 7; i++)
        {
            var (x, y) = (w * (0.16f + (i * 0.115f) + (0.02f * MathF.Sin((t * 0.13f) + (i * 2)))), 222 + (i * 37 % 76) + (MathF.Sin((t * 0.21f) + i) * 3));
            if (MathF.Abs(x - (w / 2)) < ScenePainter.SpaHalf(w, y) - 26 && y < 262)
                ScenePainter.SpaDrift(v.At(new Vector2(x, y), 0, 0.86f), Seasons.Now, i, t);
        }

        ScenePainter.SpaTray(v.At(new Vector2(w * 0.505f, 262), 0, 0.92f), t);

        // El tuyo, en primer plano.
        var me = MyBath;
        var tickle = Math.Clamp(1 - ((t - tickleAt) / 0.7f), 0, 1);
        var bob = (MathF.Sin(t * 1.2f) * 1.6f) + (MathF.Sin(t * 26) * 1.6f * tickle);
        Bather(v, Bare(plugin.Service.Look()), me, 1.16f, bob, t, Speaking(true), line is { Mine: false }, 0.6f, Vg.Col(236, 96, 104), tickle);
        ScenePainter.SpaCover(dl, min, max, t, me.Y);
        ScenePainter.SpaRipples(v, me.X, me.Y, 38, t, 0);
        for (var i = 0; i < 4; i++)
            ScenePainter.SpaDrift(v.At(new Vector2(w * (0.2f + (i * 0.2f)) + (MathF.Sin((t * 0.17f) + i) * 9), 304 + (i % 2 * 10)), 0, 1.1f), Seasons.Now, i + 9, t);
        var duck = v.At(new Vector2(duckX, 296), 0, 1.16f);
        if (duckTo > duckX)
            duck.Stretch = new Vector2(1, 1);
        else
            duck.Stretch = new Vector2(-1, 1);
        ScenePainter.RubberDuck(duck, t, Math.Clamp(1 - ((t - quackAt) / 0.5f), 0, 1));
        foreach (var (at, since) in splashes)
            Splash(v, at, t - since);
        ScenePainter.SpaFront(dl, min, max, t, raining);
        if (t - quackAt < 0.9f)
            v.Text(duckX - 14, 252 - ((t - quackAt) * 14), Loc.T("rest.quack"), Vg.Col(255, 240, 170), 13);

        var myHead = me - new Vector2(0, HeadRoom(plugin.Service.Look().Stage, 1.16f));
        var itsHead = g - new Vector2(0, guest == Capy ? 66 : HeadRoom(Stage.Adult, 1.0f));
        Bubble(dl, min, max, s, myHead, itsHead);
        if (OnGuest(mouse) || OnMe(mouse) || Vector2.Distance(mouse, new Vector2(duckX, 296)) < 26)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
    }

    /// <summary>Cuánto asoma del agua, con la toalla en la cabeza.</summary>
    private static float HeadRoom(Stage stage, float scale) => ((MogPainter.HeightOf(stage) * 0.64f) + 24) * scale;

    private void Bubble(ImDrawListPtr dl, Vector2 min, Vector2 max, float s, Vector2 mine, Vector2 other)
    {
        if (line is not { } l)
            return;
        var at = min + ((l.Mine ? mine : other) * s);
        RoomView.SpeechBubble(dl, Vector2.Max(at, min + new Vector2(0, 46 * ImGuiHelpers.GlobalScale)), l.Text, min, max, BubbleScale(s));
    }

    private void Bather(Vg v, MogLook look, Vector2 at, float scale, float bob, float clock, bool talk, bool listen, float side, uint stripe, float laugh)
    {
        var p = MogPose.Neutral;
        var breath = MathF.Sin(clock * 1.2f);
        var peek = (clock % 8.5f) is > 5 and < 7.4f;
        p.Eyes = laugh > 0 ? Eyes.Tight : talk || listen ? (peek ? Eyes.Half : Eyes.Happy) : peek ? Eyes.Half : Eyes.Closed;
        p.Mouth = laugh > 0 ? Mouth.Grin : talk ? (MathF.Sin(clock * 17) > 0 ? Mouth.Open : Mouth.Smile) : breath > 0.6f ? Mouth.Ooh : Mouth.Smile;
        p.Blush = 1;
        p.Squash = breath * 0.022f;
        p.Tilt = MathF.Sin(clock * 0.7f) * 0.025f;
        p.LookX = talk || listen ? side : 0;
        p.HeadTilt = (talk || listen ? 0 : side * -0.06f) + (MathF.Sin(clock * 0.6f) * 0.03f);
        p.Wing = -0.3f + (breath * 0.1f);
        p.Free = true;
        var tall = MogPainter.HeightOf(look.Stage);
        var feet = at + new Vector2(0, (tall * 0.36f * scale) + bob);
        var body = v.At(feet, 0, scale);
        MogPainter.Draw(body, look, p, clock);

        // La toalla doblada, entre el pompón y la frente.
        var (y, rx, ry) = MogPainter.HeadOf(look);
        ScenePainter.SpaTowel(body.At(new Vector2(rx * 0.02f, y - (ry * 0.93f) + p.HeadY), p.HeadTilt + p.Tilt, rx / 38), stripe);
    }

    private static void Splash(Vg v, Vector2 at, float k)
    {
        for (var i = 0; i < 2; i++)
        {
            var q = k - (i * 0.18f);
            if (q > 0)
                v.Ellipse(at.X, at.Y, 6 + (q * 40), 2 + (q * 11), 0, Vg.Col(255, 255, 255, (int)(230 * (1 - Math.Min(1, q)))), 1.8f);
        }

        for (var i = 0; i < 9; i++)
        {
            var a = -0.3f - (i * 0.32f);
            var far = 16 + (i * 7 % 13);
            var x = at.X + (MathF.Cos(a) * far * k * 2);
            var y = at.Y - (MathF.Sin(Math.Min(1, k * 1.3f) * MathF.PI) * (14 + (i * 5 % 11)));
            if (k < 0.76f)
                v.Circle(x, y, 2.4f - (k * 1.6f), Vg.Col(236, 252, 252, 235));
        }
    }

    // ---------------- La hamaca ----------------

    private void DrawHammock(ImDrawListPtr dl, Vector2 min, Vector2 size, float s, Vector2 mouse)
    {
        var max = min + size;
        var raining = plugin.Service.Raining;
        var reach = Reach();
        var near = 0f;
        for (var i = 0; i < Waves; i++)
        {
            if (!done[i] && dreamAt < 0)
                near = MathF.Max(near, 1 - (MathF.Abs(t - WavePeak(i)) / 0.55f));
        }

        var wet = 0.12f;
        for (var i = 0; i < Waves; i++)
        {
            var d = t - WavePeak(i);
            if (d is > 0 and < 3)
                wet = MathF.Max(wet, 1 - (d / 6));
        }

        ScenePainter.NapScene(dl, min, max, t, raining, reach, MathF.Max(wet, reach), MathF.Max(0, near));
        var v = new Vg(dl, min, s);
        var side = ScenePainter.NapSide(w);
        var half = side * 0.965f;
        const float hang = 178;
        var pivot = new Vector2(w / 2, hang);
        var pinch = Math.Clamp(1 - ((t - pinchAt) / 0.9f), 0, 1);
        var rock = MathF.Sin(swingPhase) * swing * (dreamAt >= 0 ? 0.45f : 1);
        var net = v.At(pivot + new Vector2(rock * 11, 0), rock * 0.085f).At(new Vector2(0, (half * 0.36f) - (MathF.Abs(rock) * 4)));
        ScenePainter.HammockNet(net, half, 26, t, true);

        // Una almohada y el moogle, tumbado de lado y cada vez más dormido.
        Craft.Pillow(net, -half * 0.52f, -9, 40, 22, Craft.White, Vg.Col(140, 206, 220));
        var look = plugin.Service.Look() with { Busy = true };
        var p = MogPose.Neutral;
        var breath = MathF.Sin(t * 1.2f);
        var sleepy = Math.Clamp(done.Count(d => d) / (float)Waves, 0, 1);
        p.Eyes = Finished ? Eyes.Open : pinch > 0 ? Eyes.Wide : dreamAt >= 0 || sleepy > 0.6f ? Eyes.Closed : sleepy > 0.25f ? Eyes.Half : Eyes.Happy;
        p.Mouth = Finished ? Mouth.Smile : pinch > 0 ? Mouth.Shout : line is { Mine: true } && Speaking(true) ? (MathF.Sin(t * 17) > 0 ? Mouth.Open : Mouth.Smile) : dreamAt >= 0 && breath > 0.4f ? Mouth.Ooh : Mouth.Smile;
        p.Blush = 0.8f;
        p.Squash = breath * 0.03f;
        p.HandL = new Vector2(-9, -15);
        p.HandR = new Vector2(9, -15);
        p.ReachL = p.ReachR = pinch > 0 ? 0 : 1;
        p.ArmL = p.ArmR = pinch;
        p.Wing = -0.4f;
        p.Free = true;
        var tall = MogPainter.HeightOf(look.Stage);
        var big = Math.Min(1.12f, half * 1.06f / Math.Max(60, tall));
        var lie = net.At(new Vector2(tall * big * 0.47f, -8 - (pinch * 26)), (-MathF.PI / 2) + 0.24f, big);
        MogPainter.Draw(lie, look, p, t);
        ScenePainter.HammockNet(net, half, 26, t, false);

        if (dreamAt >= 0 && !Finished)
            Zeds(net.At(new Vector2(-half * 0.42f, -44)), t);

        // El cangrejo, por delante.
        var show = crabAt > 0 && (crabScared < 0 || t - crabScared < 1.6f);
        if (show && dreamAt < 0)
        {
            var c = v.At(new Vector2(crabX, 306), 0, 1.15f);
            if (crabScared < 0)
                c.Soft(0, -8, 30, 22, Vg.Col(255, 120, 90), 0.3f + (0.2f * MathF.Sin(t * 8)), 0.1f);
            ScenePainter.NapCrab(c, t, crabScared > 0);
        }

        ScenePainter.NapFront(dl, min, max, t, raining);
        if (dreamAt < 0)
            WaveMarks(v);
        if (dreamAt >= 0 && !Finished)
            DrawDream(dl, min, max, v);

        var head = pivot + new Vector2(-half * 0.46f, half * 0.36f - 66);
        Bubble(dl, min, max, s, head, head);
        if (t - judgedAt < 0.9f && dreamAt < 0)
        {
            var k = t - judgedAt;
            var text = Loc.T(judged == 2 ? "rest.nap_perfect" : judged == 1 ? "rest.nap_good" : "rest.nap_miss");
            var col = judged == 2 ? Vg.Col(255, 230, 120) : judged == 1 ? Vg.Col(190, 244, 190) : Vg.Col(226, 220, 236);
            var px = ImGui.GetFontSize() * 1.35f;
            var wide = ImGui.CalcTextSize(text).X * 1.35f;
            UiKit.WriteOutlined(dl, text, px, min + new Vector2((size.X - wide) / 2, (ScenePainter.NapMark - 26 - (k * 18)) * s), Vg.WithAlpha(col, Math.Min(1, (0.9f - k) * 4)), Vg.WithAlpha(Vg.Col(44, 34, 62), Math.Min(1, (0.9f - k) * 4)), 1.7f * ImGuiHelpers.GlobalScale);
        }

        if (show && crabScared < 0 && dreamAt < 0 && Vector2.Distance(mouse, new Vector2(crabX, 302)) < 30)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
    }

    /// <summary>Una conchita por ola, arriba: dorada si ha salido perfecta, de color si ha salido bien y gris si se ha escapado.</summary>
    private void WaveMarks(Vg v)
    {
        const float gap = 21;
        var x0 = MathF.Max((w / 2) - ((Waves - 1) * gap / 2), TagEnd + 16);
        for (var i = 0; i < Waves; i++)
        {
            var next = !done[i] && (i == 0 || done[i - 1]);
            var col = !done[i] ? Vg.Col(255, 255, 255, 110) : marks[i] >= 1 ? Vg.Col(255, 214, 90) : marks[i] > 0 ? Vg.Col(255, 176, 160) : Vg.Col(150, 150, 172);
            var p = new Vector2(x0 + (i * gap), 22);
            v.Circle(p.X, p.Y, 9.4f, Vg.Col(20, 28, 54, 170), next ? Vg.Col(255, 246, 200) : 0, 1.6f);
            ScenePainter.ShellIcon(v.At(p + new Vector2(0, 0.6f), 0, next ? 1.1f + (0.1f * MathF.Sin(t * 5)) : 1), 5.6f, col);
        }
    }

    private static void Zeds(Vg v, float t)
    {
        for (var i = 0; i < 3; i++)
        {
            var k = ((t * 0.32f) + (i / 3f)) % 1;
            v.Text(-4 + (MathF.Sin((k * 5) + i) * 8) - (k * 16), -(k * 46), "Z", Vg.Col(255, 255, 255, (int)(230 * MathF.Sin(k * MathF.PI))), 10 + (k * 9));
        }
    }

    // ---------------- Los sueños ----------------

    /// <summary>Los sueños que hay: cada uno, con su frase en «rest_dreams» en este mismo orden.</summary>
    public const int Dreams = 16;

    private void DrawDream(ImDrawListPtr dl, Vector2 min, Vector2 max, Vg v)
    {
        var k = t - dreamAt;
        var show = Math.Clamp(Math.Min(k * 1.6f, (DreamTime - k) * 2.4f), 0, 1);
        dl.AddRectFilled(min, max, Vg.Col(22, 20, 66, (int)(118 * show)));
        if (show <= 0.02f)
            return;

        // Las bolitas que suben de la cabeza y la nube.
        var c = new Vector2(w * 0.56f, 92);
        var from = new Vector2((w / 2) - (ScenePainter.NapSide(w) * 0.42f), 196);
        for (var i = 0; i < 3; i++)
        {
            var q = Vector2.Lerp(from, c + new Vector2(-84, 34), 0.12f + (i * 0.33f));
            v.Circle(q.X, q.Y + (MathF.Sin((t * 2) + i) * 1.6f), 3.4f + (i * 2.6f), Vg.Col(255, 252, 244), Vg.Col(120, 104, 170), 1.6f);
        }

        var pop = 0.82f + (0.18f * show);
        var cloud = v.At(c, 0, pop);
        var edge = Vg.Col(120, 104, 170);
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < 14; i++)
            {
                var (sn, cs) = MathF.SinCos(i * MathF.Tau / 14);
                var r = 25 + (i % 3 * 3) + MathF.Sin((t * 1.3f) + i);
                cloud.Ellipse(cs * 100, sn * 54, r + (pass == 0 ? 2.2f : 0), (r * 0.86f) + (pass == 0 ? 2.2f : 0), pass == 0 ? edge : Vg.Col(255, 252, 244));
            }
        }

        cloud.Ellipse(0, 0, 108, 62, Vg.Col(255, 252, 244));
        cloud.Ellipse(0, 6, 92, 48, Vg.Col(226, 232, 255, 190));
        for (var i = 0; i < 7; i++)
            cloud.Star(-92 + (i * 31), -44 + (i * 29 % 80), 2.4f + MathF.Sin((t * 2.4f) + i), Vg.Col(255, 214, 120), i);
        Dream(cloud.At(new Vector2(0, 8)), dream);

        var words = Loc.Phrases("rest_dreams");
        if (dream < words.Count)
        {
            var text = Fill(words[dream]);
            var fs = ImGui.GetFontSize();
            var wrap = Math.Min((max.X - min.X) - (24 * ImGuiHelpers.GlobalScale), 380 * ImGuiHelpers.GlobalScale);
            var box = ImGui.CalcTextSize(text, false, wrap);
            var at = new Vector2(min.X + (((max.X - min.X) - box.X) / 2), max.Y - box.Y - (14 * ImGuiHelpers.GlobalScale));
            var pad = new Vector2(11, 6) * ImGuiHelpers.GlobalScale;
            dl.AddRectFilled(at - pad, at + box + pad, Vg.Col(255, 252, 244, (int)(244 * show)), 10 * ImGuiHelpers.GlobalScale);
            dl.AddRect(at - pad, at + box + pad, Vg.WithAlpha(edge, show), 10 * ImGuiHelpers.GlobalScale, ImDrawFlags.None, 1.8f * ImGuiHelpers.GlobalScale);
            dl.AddText(ImGui.GetFont(), fs, at, Vg.Col(74, 58, 110, (int)(255 * show)), text, wrap);
        }
    }

    /// <summary>Lo que se ve dentro de la nube, en unos 170 x 90.</summary>
    private void Dream(Vg v, int which)
    {
        var look = plugin.Service.Look() with { Busy = true };
        var small = 38f / MathF.Max(60, MogPainter.HeightOf(look.Stage));
        var hop = MathF.Abs(MathF.Sin(t * 3)) * 4;
        void Mog(float x, float y, Eyes eyes = Eyes.Happy, float turn = 0, float k = 1)
        {
            var p = MogPose.Neutral;
            p.Eyes = eyes;
            p.Mouth = Mouth.Smile;
            p.ArmL = p.ArmR = 0.8f;
            p.Free = true;
            p.Wing = MathF.Sin(t * 9) * 0.4f;
            MogPainter.Draw(v.At(new Vector2(x, y), turn, small * k), look, p, t);
        }

        switch (which)
        {
            case 0:
                // El pompón, convertido en globo.
                v.Curve(0, -14, 3, -2, 0, 6, Craft.L, 1.6f);
                MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 78, 96), new Vector2(0, -30 + (MathF.Sin(t * 1.6f) * 3)), 22, Craft.L, t);
                Mog(MathF.Sin(t * 1.2f) * 5, 44 + (MathF.Sin(t * 1.6f) * 3), turn: MathF.Sin(t * 1.2f) * 0.14f);
                break;
            case 1:
                // Capitán del pato gigante.
                Mog(-6, -10 + (MathF.Sin(t * 1.7f) * 2), k: 0.8f);
                ScenePainter.RubberDuck(v.At(new Vector2(0, 32), 0, 2.1f), t, 0);
                break;
            case 2:
                // La capibara, alcaldesa.
                ScenePainter.Capybara(v.At(new Vector2(-8, 28), 0, 1.15f), t, 0);
                v.Line(-34, 16, 24, 40, Craft.L, 8);
                v.Line(-34, 16, 24, 40, Vg.Col(236, 78, 96), 5.4f);
                v.Star(-2, 28, 6, Craft.Gold, 0.3f);
                break;
            case 3:
                // El coro de Paissas.
                for (var i = -1; i <= 1; i++)
                    PaissaPainter.Draw(v.At(new Vector2(i * 44, 40 - (i == 0 ? 6 : 0)), 0, 0.86f), PaissaPainter.Pose.Sing, t + i, i > 0);
                foreach (var (x, y) in new[] { (-62f, -30f), (-20f, -40f), (24f, -36f), (64f, -28f) })
                {
                    v.Circle(x, y + (MathF.Sin((t * 2) + x) * 3), 3.4f, edgeInk);
                    v.Line(x + 3, y + (MathF.Sin((t * 2) + x) * 3), x + 3, y - 13 + (MathF.Sin((t * 2) + x) * 3), edgeInk, 1.8f);
                }

                break;
            case 4:
                // La montaña de nueces.
                for (var i = 0; i < 10; i++)
                {
                    var row = i < 4 ? 0 : i < 7 ? 1 : i < 9 ? 2 : 3;
                    var col = row switch { 0 => i, 1 => i - 4, 2 => i - 7, _ => 0 };
                    ItemPainter.Food(v.At(new Vector2(((col - ((3 - row) / 2f)) * 25) - 2, 32 - (row * 18)), 0, 0.8f), "kupo_nut", t);
                }

                Mog(0, -23 - hop, Eyes.Star, k: 0.72f);
                break;
            case 5:
                // Una hamaca colgada de la luna.
                v.Fan(new Vector2(-26, 0), Craft.Soft(new(12, -44), new(-24, -36), new(-38, 0), new(-22, 34), new(16, 42), new(-6, 24), new(-14, 0), new(-6, -24)), Vg.Col(255, 226, 130), Craft.L, 1.8f);
                Mog(14, 32, Eyes.Closed, -1.15f, 0.86f);
                ScenePainter.HammockNet(v.At(new Vector2(20, 30)), 44, 9, t, false);
                break;
            case 6:
                // El cangrejo, de camarero.
                ScenePainter.NapCrab(v.At(new Vector2(0, 36), 0, 1.9f), t, false);
                v.Ellipse(-32, 2, 17, 4, Vg.Col(222, 228, 240), Craft.L, 1.4f);
                ItemPainter.Food(v.At(new Vector2(-32, -9), 0, 0.62f), "kupo_nut", t);
                MogPainter.Ribbon(v, 0, 34, 0.8f, Vg.Col(44, 40, 60), Craft.L, false);
                break;
            case 7:
                // Nadar con las estrellas.
                for (var i = 0; i < 12; i++)
                    v.Star(-78 + (i * 14.4f), -30 + (i * 31 % 72), 3 + (i % 3 * 1.4f) + MathF.Sin((t * 3) + i), i % 2 == 0 ? Vg.Col(255, 220, 110) : Vg.Col(160, 190, 255), i);
                Mog(26, 16 + (MathF.Sin(t * 2) * 4), turn: -1.2f);
                break;
            case 8:
                // Un pez que da los buenos días.
                if (LakeCatalog.Get(SeaCatalog.Fish[^1].Id) is { } big)
                    FishPainter.Draw(v.At(new Vector2(4, 0), MathF.Sin(t) * 0.05f, 2.3f), big, t);
                break;
            case 9:
                // Dormir en una flor.
                MogPainter.Blossom(v, 0, 16, 44, Vg.Col(255, 178, 204), Craft.Gold, Vg.Col(196, 96, 140), MathF.Sin(t * 0.5f) * 0.05f);
                Mog(0, 36, Eyes.Closed);
                break;
            case 10:
                // Otro moogle igual, soñando con otro moogle igual.
                foreach (var (x, k) in new[] { (-44f, 1.15f), (6f, 0.82f), (42f, 0.56f), (66f, 0.36f) })
                    Mog(x, 42, Eyes.Closed, k: k);
                break;
            case 11:
                // Bailar con el Paissa.
                Mog(-22, 42 - hop, turn: MathF.Sin(t * 3) * 0.12f, k: 1.1f);
                PaissaPainter.Draw(v.At(new Vector2(24, 42), 0, 0.84f), PaissaPainter.Pose.Love, t, true, skin: plugin.Service.Sim.Garden.Data.ButlerSkin);
                v.Heart(2, -28 + (MathF.Sin(t * 2.6f) * 3), 8, Vg.Col(236, 84, 110));
                break;
            case 12:
                // Unas termas de chocolate.
                v.Ellipse(0, 26, 66, 20, Vg.Col(150, 140, 146), Craft.L, 1.8f);
                v.Ellipse(0, 24, 56, 15, Vg.Col(120, 72, 50));
                v.Ellipse(-10, 19, 32, 5, Vg.Col(168, 108, 76));
                Mog(0, 40, Eyes.Star, k: 1.1f);
                v.Ellipse(0, 33, 40, 8, Vg.Col(120, 72, 50, 240));
                break;
            case 13:
                // Volar en un barco de papel, por encima del pueblo.
                for (var i = 0; i < 5; i++)
                {
                    var (x, y) = (-60 + (i * 30f), 43 - (i % 2 * 3f));
                    v.Rect(x - 6, y - 6, x + 6, y + 3, Vg.Col(255, 246, 226), Craft.L, 1);
                    v.Fan(new Vector2(x, y - 9), new Vector2[] { new(x - 9, y - 6), new(x, y - 14), new(x + 9, y - 6) }, i % 2 == 0 ? Vg.Col(224, 104, 92) : Vg.Col(104, 146, 206), Craft.L, 1.1f);
                    v.Rect(x - 1.6f, y - 3, x + 1.6f, y + 3, Vg.Col(150, 104, 72));
                }

                {
                    var boat = v.At(new Vector2(0, -6 + (MathF.Sin(t * 1.7f) * 3)), MathF.Sin(t * 1.3f) * 0.06f);
                    var white = Vg.Col(250, 251, 255);
                    var shade = Vg.Col(206, 216, 238);
                    for (var s = -1; s <= 1; s += 2)
                    {
                        // Las alas, de plumas largas, batiendo despacio.
                        var wing = boat.At(new Vector2(s * 30, 12), s * (-0.15f - (MathF.Sin(t * 5) * 0.28f)));
                        MogPainter.Solid(wing, new Vector2(s * 16, -8), Craft.Soft(new Vector2(0, 4), new(s * 8, -12), new(s * 26, -22), new(s * 42, -20), new(s * 36, -12), new(s * 34, -7), new(s * 27, -3), new(s * 23, 2), new(s * 14, 4)), white, shade, Craft.L, 1.5f);
                        wing.Curve(s * 6, 0, s * 18, -10, s * 36, -17, shade, 1.4f);
                        wing.Curve(s * 7, 2, s * 18, -4, s * 30, -9, shade, 1.3f);
                    }

                    // La vela de detrás, quien navega y el casco doblado por delante.
                    boat.Fan(new Vector2(0, 2), new Vector2[] { new(-22, 14), new(0, -20), new(22, 14) }, shade, Craft.L, 1.6f);
                    boat.Line(0, -20, 0, 14, Vg.Col(176, 188, 216), 1.2f);
                    var p = MogPose.Neutral;
                    p.Eyes = Eyes.Star;
                    p.Mouth = Mouth.Smile;
                    p.ArmL = p.ArmR = 0.9f;
                    p.Free = true;
                    MogPainter.Draw(boat.At(new Vector2(0, 22), 0, small * 0.92f), look, p, t);
                    boat.Fan(new Vector2(0, 20), new Vector2[] { new(-44, 6), new(-16, 13), new(16, 13), new(44, 6), new(27, 32), new(-27, 32) }, white, Craft.L, 1.7f);
                    boat.Fan(new Vector2(-22, 20), new Vector2[] { new(-43, 7), new(-16, 13.6f), new(0, 31), new(-26, 31) }, shade);
                    boat.Line(-16, 13, 0, 31, Vg.Col(176, 188, 216), 1.2f);
                    boat.Line(16, 13, 0, 31, Vg.Col(176, 188, 216), 1.2f);
                    boat.Heart(24, 18, 3.4f, Vg.Col(236, 84, 110));
                }

                foreach (var (x, y) in new[] { (-70f, 24f), (72f, 20f), (-6f, 34f) })
                {
                    v.Soft(x, y, 20, 7, Craft.White, 0.95f);
                    v.Ellipse(x - 5, y, 11, 5, Craft.White);
                    v.Ellipse(x + 6, y + 1, 12, 4.4f, Craft.White);
                }

                break;
            case 14:
                // El tomate más grande del mundo.
                v.Circle(4, 10, 36, Vg.Col(230, 74, 62), Craft.L, 2);
                v.Ellipse(-10, -6, 10, 7, Vg.Col(255, 160, 140));
                for (var i = 0; i < 5; i++)
                    MogPainter.Leaf(v.At(new Vector2(4, -23), (i * 1.25f) - 2.5f), new Vector2(0, -15), 4, Vg.Col(98, 164, 84), Craft.L);
                Mog(-52, 44, Eyes.Star, k: 0.86f);
                break;
            default:
                // La Mar, que dibuja un corazón en la arena y no lo borra.
                {
                    var lap = MathF.Sin(t * 0.9f) * 4;
                    v.Ellipse(0, 14, 84, 32, Vg.Col(244, 222, 174));
                    v.Ellipse(0, 25, 66, 17, Vg.Col(250, 232, 190));
                    Span<Vector2> sea = stackalloc Vector2[24];
                    for (var i = 0; i < 12; i++)
                    {
                        var a = MathF.PI + (i / 11f * MathF.PI);
                        sea[i] = new Vector2(MathF.Cos(a) * 82, -8 + (MathF.Sin(a) * 34));
                        var x = 82 - (i / 11f * 164);
                        sea[12 + i] = new Vector2(x, -5 + lap + (MathF.Sin((x * 0.09f) + (t * 0.6f)) * 3));
                    }

                    v.Fan(new Vector2(0, -14), sea, Vg.Col(84, 176, 216));
                    v.Ellipse(0, -30, 60, 8, Vg.Col(132, 206, 232));
                    for (var r = 0; r < 3; r++)
                    {
                        for (var x = -56f + (r * 9); x < 54; x += 30)
                            v.Curve(x + (MathF.Sin(t + r) * 3), -28 + (r * 8), x + 7, -31 + (r * 8), x + 14 + (MathF.Sin(t + r) * 3), -28 + (r * 8), Vg.Col(226, 246, 252), 1.5f);
                    }

                    // La espuma, que llega y rodea el dibujo sin tocarlo.
                    for (var i = 0; i < 28; i++)
                    {
                        var x = -80 + (i * 5.9f);
                        v.Circle(x, -4 + lap + (MathF.Sin((x * 0.09f) + (t * 0.6f)) * 3), 2.6f + (i % 3 * 0.7f), Craft.White);
                    }

                    // El corazón, dibujado con el dedo: surco oscuro y borde de arena levantada.
                    foreach (var (dx, dy, col, thick) in new[] { (1f, 1.4f, Vg.Col(255, 246, 216), 4.6f), (0f, 0f, Vg.Col(196, 152, 104), 3.4f) })
                    {
                        for (var s = -1; s <= 1; s += 2)
                        {
                            v.Curve(dx, 16 + dy, (s * 5) + dx, 6 + dy, (s * 13) + dx, 8 + dy, col, thick);
                            v.Curve((s * 13) + dx, 8 + dy, (s * 27) + dx, 13 + dy, (s * 15) + dx, 26 + dy, col, thick);
                            v.Curve((s * 15) + dx, 26 + dy, (s * 8) + dx, 33 + dy, dx, 38 + dy, col, thick);
                        }
                    }

                    var beat = 1 + (MathF.Max(0, MathF.Sin(t * 3)) * 0.12f);
                    v.Heart(0, 23, 8 * beat, Vg.Col(236, 84, 110));
                    ScenePainter.ShellIcon(v.At(new Vector2(-46, 24), -0.3f), 6, Vg.Col(255, 196, 190));
                    ScenePainter.ShellIcon(v.At(new Vector2(50, 20), 0.4f), 5, Vg.Col(206, 190, 240));
                    v.Star(38, 33, 5.4f, Vg.Col(244, 140, 96), 0.4f);
                    v.Star(-30, 35, 2.4f, Vg.Col(255, 255, 255, 200), t);
                }

                break;
        }
    }

    private static readonly uint edgeInk = Vg.Col(92, 76, 146);

    // ---------------- El masaje ----------------

    private void DrawMassage(ImDrawListPtr dl, TownCam cam)
    {
        using (Vg.Crop(dl))
            ScenePainter.TownInterior(dl, cam, TownRooms.Get("conch"), Town, t, false);
        var v = new Vg(dl, cam.ToScreen(Vector2.Zero), cam.Scale);
        var since = t - pressAt;
        var push = since is < 0 or > 0.62f ? 0 : MathF.Sin(MathF.Pow(since / 0.62f, 0.55f) * MathF.PI);
        var hands = Hands() + new Vector2(0, push * 4.4f);

        // Nacarina, de pie detrás de la cama, inclinada sobre la espalda.
        var stand = new Vector2(Back(0.56f).X + ((hands.X - Back(0.56f).X) * 0.55f), Bed.Y - 14);
        var nurse = v.At(stand, 0, NurseScale);
        if (Finished)
            PaissaPainter.Nurse(nurse, true, t, true);
        else
            PaissaPainter.NursePress(nurse, Speaking(false), t, hands.X < stand.X, push);

        // Tu moogle, tumbado boca abajo y hecho un flan.
        var look = Bare(plugin.Service.Look());
        var p = MogPose.Neutral;
        var breath = MathF.Sin(t * 1.3f);
        p.Eyes = push > 0.3f ? Eyes.Tight : Finished ? Eyes.Happy : Eyes.Closed;
        p.Mouth = push > 0.3f ? Mouth.Grin : Speaking(true) ? (MathF.Sin(t * 17) > 0 ? Mouth.Open : Mouth.Smile) : breath > 0.4f ? Mouth.Ooh : Mouth.Smile;
        p.Blush = 1;
        p.HeadTilt = -0.05f + (breath * 0.02f);
        p.Sway = (MathF.Sin(t * 1.1f) * 0.08f) + (push * 0.3f);
        p.Wing = (breath * 0.05f) - (push * 0.3f);
        p.Free = true;
        MogPainter.DrawProne(v.At(Bed, 0, MogScale), look, p, t, push, pressSpot, Vg.Col(240, 126, 136));
        if (!Finished)
            PaissaPainter.NurseHands(nurse, (hands - stand) / NurseScale, push);

        // El nudo que toca, latiendo, y lo que queda para que lo busque ella sola.
        if (endAt < 0 && knot is >= 0 and < Knots && t >= knotAt)
        {
            var at = KnotAt(knot);
            var beat = 0.5f + (0.5f * MathF.Sin(t * 7));
            var red = Vg.Col(222, 92, 84);
            v.Soft(at.X, at.Y, 12 + (beat * 3), 12 + (beat * 3), Vg.Col(255, 206, 90), 0.7f, 0.1f);
            v.Circle(at.X, at.Y, 5 + beat, Vg.Col(255, 244, 200), red, 1.5f);
            foreach (var s in new[] { -1, 1 })
                v.Arc(at.X + (s * 1.1f), at.Y, 2, 2, 0, MathF.Tau, red, 1.1f);
            var left = Math.Clamp(1 - ((t - knotAt) / KnotTime), 0, 1);
            v.Arc(at.X, at.Y, 8.4f, 8.4f, 0, MathF.Tau, Vg.Col(120, 60, 70, 120), 2.2f);
            v.Arc(at.X, at.Y, 8.4f, 8.4f, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * left), Craft.White, 2);
        }

        if (since is >= 0 and < 0.5f)
        {
            var k = since / 0.5f;
            var at = Back(pressSpot);
            for (var i = 0; i < 7; i++)
            {
                var a = -MathF.PI * (0.06f + (i * 0.147f));
                v.Star(at.X + (MathF.Cos(a) * (13 + (k * 17))), at.Y + 2 + (MathF.Sin(a) * (8 + (k * 17))), 3.6f * (1 - k), i % 2 == 0 ? Vg.Col(255, 226, 120) : Vg.Col(255, 172, 186), a);
            }
        }

        // Al acabar, corazoncitos y burbujas.
        if (Finished)
        {
            for (var i = 0; i < 9; i++)
            {
                var k = ((t * 0.42f) + (i * 0.111f)) % 1;
                var x = Bed.X - 58 + (i * 15) + (MathF.Sin((k * 6) + i) * 5);
                if (i % 3 == 0)
                    v.Heart(x, Bed.Y - 60 - (k * 56), 5 * MathF.Sin(k * MathF.PI), Vg.Col(240, 100, 130));
                else
                    v.Circle(x, Bed.Y - 56 - (k * 60), 4 * MathF.Sin(k * MathF.PI), Vg.Col(226, 246, 255, 120), Vg.Col(255, 255, 255, 220), 1.1f);
            }
        }

        var (_, _, tall) = MogPainter.HeadOf(look);
        var mine = cam.ToScreen(Bed + new Vector2((-36 * MogScale * MogPainter.SizeOf(look.Stage)) - 22, -((tall * 2) + 16) * MogScale));
        var hers = cam.ToScreen(stand - new Vector2(0, 62 * NurseScale));
        if (line is { } l)
            RoomView.SpeechBubble(dl, Vector2.Max(l.Mine ? mine : hers, cam.Min + new Vector2(0, 52 * ImGuiHelpers.GlobalScale)), l.Text, cam.Min, cam.Max, BubbleScale(cam.Scale / 1.6f));
    }
}
