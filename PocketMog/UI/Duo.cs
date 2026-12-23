using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El otro moogle de una partida o de una visita: el de un compañero de party o un bot inventado.</summary>
public sealed class Buddy
{
    private static readonly string[] BotOwners = { "Kupolina", "Mogtaro", "Pompón", "Nutsy", "Kuponzo", "Moglin", "Plumilla", "Kupello" };

    public required PeerProfile Profile { get; init; }

    /// <summary>El jugador (null si es un bot).</summary>
    public Peer? Peer { get; init; }

    public bool IsBot => Peer == null;

    public string MogName => Profile.MogName;

    /// <summary>Un bot con nombre, cara y ropa al azar (de todo el catálogo, no solo lo tuyo).</summary>
    public static Buddy Bot(Random rng)
    {
        string Pick(SkinPart part, string none, int noneChance)
        {
            var all = Catalog.SkinsFor(part).Select(s => s.Id).Where(id => id != none).ToList();
            return all.Count == 0 || rng.Next(100) < noneChance ? none : all[rng.Next(all.Count)];
        }

        T Any<T>()
            where T : struct, Enum
        {
            var v = Enum.GetValues<T>();
            return v[rng.Next(v.Length)];
        }

        var forms = new[] { Form.Classic, Form.Chef, Form.Playful, Form.Scholar, Form.Adventurer, Form.Grumpy, Form.Royal, Form.Courier, Form.Bard, Form.Dreamer, Form.Mage, Form.Gardener, Form.Sweetheart };
        var body = Any<BodyType>();
        var look = new MogLook(Stage.Adult, forms[rng.Next(forms.Length)], Pick(SkinPart.Fur, "fur_white", 25), Pick(SkinPart.Pom, "pom_red", 20), Pick(SkinPart.Wings, "wing_purple", 25), Pick(SkinPart.Hat, "hat_none", 20), Pick(SkinPart.Accessory, "acc_none", 40))
        {
            Body = body,
            Ears = Any<EarType>(),
            PomShape = Any<PomShape>(),
            Outfit = Pick(SkinPart.Outfit, "outfit_none", 30),
            WingSize = 0.8f + ((float)rng.NextDouble() * 0.5f),
            Face = FaceData.Random(rng),
        };
        return new Buddy
        {
            Profile = new PeerProfile
            {
                MogName = MogNames.Random(rng),
                Look = look,
                Personality = Any<Personality>(),
            },
        };
    }

    /// <summary>Nombre para los marcadores: «Mogli (Fulano)» o «Mogli (bot)».</summary>
    public string Label => IsBot ? $"{MogName} ({Loc.T("duo.bot")})" : $"{MogName} ({Peer!.Name.Split(' ')[0]})";
}

/// <summary>
/// Los moogles de los compañeros enlazados visitan tu casa y charlan con el tuyo.
/// Las frases van por parejas (uno dice y el otro responde) y dependen de los muebles, el fondo, la ropa,
/// la personalidad y la hora. Cada jugador ve su propia charla.
/// </summary>
public sealed class DuoChat
{
    private readonly Plugin plugin;
    private readonly Random rng = new();
    private readonly Dictionary<string, BuddyMog> mogs = new();
    private readonly HashSet<string> greeted = new();
    private float nextChat = 6;
    private float lineTime;
    private string? lineA;
    private string? lineB;
    private bool mineFirst;
    private string? talkingWith;
    private int lastFrame = -1;
    private readonly DuoPlay play = new();
    private MogAnimator? mineAnim;
    private DuoPlay.Kind? lastPlay;

    public DuoChat(Plugin plugin) => this.plugin = plugin;

    /// <summary>Lo que dice ahora tu moogle en la charla (null = nada).</summary>
    public string? MyLine { get; private set; }

    /// <summary>A quién le habla tu moogle (para mirarle).</summary>
    public float? MyLookAt { get; private set; }

    public IEnumerable<Peer> Visitors => plugin.Link.Linked.Take(3);

    public BuddyMog MogOf(Peer peer)
    {
        if (!mogs.TryGetValue(peer.Address, out var mog))
        {
            mog = new BuddyMog(mogs.Count % 2 == 0 ? 150 : -150);
            mogs[peer.Address] = mog;
        }

        return mog;
    }

    /// <summary>Lo que dice ese visitante ahora (null = nada).</summary>
    public string? LineOf(Peer peer)
    {
        if (talkingWith != peer.Address || lineA == null)
            return null;
        if (lineTime < 4.2f)
            return mineFirst ? null : lineA;
        return lineTime < 8.6f && mineFirst ? lineB : null;
    }

    private DuoPlay.Player Mine(MogAnimator anim)
    {
        // Si en mitad del juego le mandas otra cosa, lo deja y te hace caso.
        var plays = anim.Plays;
        return new DuoPlay.Player
        {
            Walker = anim.Walker,
            Do = e =>
            {
                anim.PlayEmote(e);
                plays = anim.Plays;
            },
            Stop = anim.StopEmote,
            Interrupted = () => anim.Plays != plays || !anim.AllowWander || plugin.Service.Sim.Pet.Sleeping || plugin.Service.Sim.Pet.Sick,
        };
    }

    private static DuoPlay.Player Theirs(BuddyMog mog) => new() { Walker = mog.Walker, Do = mog.Do, Stop = mog.Stop };

    public void Update(float dt, MogAnimator anim)
    {
        // La escena se puede dibujar en dos ventanas a la vez: solo se avanza una vez por fotograma.
        if (ImGui.GetFrameCount() == lastFrame)
            return;
        lastFrame = ImGui.GetFrameCount();
        mineAnim = anim;
        var visitors = Visitors.Where(v => v.Profile != null).ToList();
        MyLine = null;
        MyLookAt = null;
        RoomFloor.Walkers.Clear();
        RoomFloor.Walkers.Add(anim.Walker);
        RoomFloor.Walkers.AddRange(visitors.Select(v => MogOf(v).Walker));
        foreach (var peer in visitors)
        {
            var mog = MogOf(peer);
            mog.Talking = LineOf(peer) != null;
            mog.Update(dt, peer.Profile!.Personality);
        }

        if (visitors.Count == 0 || plugin.Service.Sim.Pet.Sleeping)
        {
            play.Cancel();
            lineA = null;
            return;
        }

        play.Update(dt);

        if (lineA != null)
        {
            lineTime += dt;
            var peer = visitors.FirstOrDefault(v => v.Address == talkingWith);
            if (peer == null || lineTime > 9)
            {
                lineA = null;
                talkingWith = null;
                return;
            }

            var first = lineTime < 4.2f;
            var mineNow = first == mineFirst && lineTime < 8.6f;
            if (mineNow)
            {
                MyLine = first ? lineA : lineB;
                MyLookAt = MogOf(peer).Walker.X;
            }

            if (lineTime is > 4.2f and < 4.3f && rng.Next(3) == 0)
                MogOf(peer).Do("@hop");
            return;
        }

        if (play.Active)
            return;
        nextChat -= dt;
        if (nextChat > 0)
            return;
        nextChat = 14 + ((float)rng.NextDouble() * 18);
        var who = visitors[rng.Next(visitors.Count)];
        var free = anim.Current == Anim.Idle && !anim.Hold && !plugin.Service.Sim.Pet.Sick && plugin.Service.Sim.Pet.Stage != Stage.Egg;

        // La primera vez se saludan; luego, unas veces charlan y otras juegan a algo.
        if (!greeted.Contains(who.Address) || rng.Next(100) < 40)
        {
            if (free)
                play.Start(DuoPlay.Kind.Hello, Mine(anim), Theirs(MogOf(who)));
            StartChat(who, who.Profile!);
            return;
        }

        DuoPlay.Kind kind;
        do
            kind = (DuoPlay.Kind)rng.Next(1, 6);
        while (kind == lastPlay);
        lastPlay = kind;

        // Si hay dos visitas, a veces juegan entre ellas.
        var other = visitors.FirstOrDefault(v => v != who);
        if (other != null && (!free || rng.Next(3) == 0))
            play.Start(kind, Theirs(MogOf(who)), Theirs(MogOf(other)));
        else if (free)
            play.Start(kind, Mine(anim), Theirs(MogOf(who)));
    }

    private void StartChat(Peer peer, PeerProfile them)
    {
        var sim = plugin.Service.Sim;
        var me = sim.Pet.Name;
        var options = new List<(string Category, bool MineFirst, string X)>();
        void Add(string cat, bool mine, string x = "", int weight = 1)
        {
            for (var i = 0; i < weight; i++)
                options.Add((cat, mine, x));
        }

        if (greeted.Add(peer.Address))
        {
            Add("duo_hello", false, weight: 50);
        }
        else
        {
            Add("duo_generic", rng.Next(2) == 0, weight: 4);

            // Tu casa: lo comenta el que viene de visita.
            var bg = sim.Profile.Background;
            var bgName = Name(bg);
            if (bg == "bg_marble")
                Add("duo_marble", false, bgName, 2);
            else if (!ScenePainter.IsIndoor(bg))
                Add("duo_home_out", false, bgName, 2);
            else if ((Catalog.Get(bg)?.Price ?? 0) >= 1200)
                Add("duo_home_lux", false, bgName, 2);
            else
                Add("duo_home_cozy", false, bgName, 2);

            var mine = sim.Profile.Placed.Values.Where(id => !FindCatalog.IsFind(id) && Fits(id)).ToList();
            if (mine.Count > 0)
                Add("duo_myitem", false, Name(mine[rng.Next(mine.Count)]), 3);
            var theirs = them.Furniture.Where(Fits).ToList();
            if (theirs.Count > 0)
                Add("duo_theiritem", true, Name(theirs[rng.Next(theirs.Count)]), 2);
            Add("duo_theirhome", true, Name(them.Background));

            // Ropa: cada uno alaba la del otro.
            var myLook = plugin.Service.Look();
            if (them.Look.Hat != "hat_none" && Fits(them.Look.Hat))
                Add("duo_hat", true, Name(them.Look.Hat), 2);
            if (myLook.Hat != "hat_none" && Fits(myLook.Hat))
                Add("duo_hat", false, Name(myLook.Hat), 2);
            if (them.Look.Outfit != "outfit_none" && Fits(them.Look.Outfit))
                Add("duo_outfit", true, Name(them.Look.Outfit));
            if (myLook.Outfit != "outfit_none" && Fits(myLook.Outfit))
                Add("duo_outfit", false, Name(myLook.Outfit));

            // Personalidad del que empieza.
            Add("duo_p_" + sim.Pet.Personality, true, weight: 2);
            Add("duo_p_" + them.Personality, false, weight: 2);

            var hour = DateTime.Now.Hour;
            if (hour >= 22 || hour < 6)
                Add("duo_night", rng.Next(2) == 0, weight: 2);
            else if (hour < 11)
                Add("duo_morning", rng.Next(2) == 0, weight: 2);
            if (sim.Profile.Garden.Plots.Any(p => !p.Empty))
                Add("duo_garden", false, weight: 2);
        }

        var (category, mineFirstNow, x) = options[rng.Next(options.Count)];
        var lines = DuoLines(category);
        if (lines.Count == 0)
            return;
        var pair = lines[rng.Next(lines.Count)].Split('|');
        var a = mineFirstNow ? me : them.MogName;
        var b = mineFirstNow ? them.MogName : me;
        string Fill(string s) => s.Replace("{a}", a).Replace("{b}", b).Replace("{x}", x);
        lineA = Fill(pair[0]);
        lineB = pair.Length > 1 ? Fill(pair[1]) : null;
        mineFirst = mineFirstNow;
        talkingWith = peer.Address;
        lineTime = 0;
    }

    /// <summary>Las frases en español hablan en masculino singular («¡Qué X tan bonito!»): lo que se llama en femenino o en plural no se nombra.</summary>
    private static bool Fits(string id)
    {
        if (Loc.Current != Language.Spanish)
            return true;
        var word = Name(id).Split(' ')[0];
        return word is "Pijama" or "Mapa" or "Cactus" || !(word.EndsWith('a') || word.EndsWith('s') || word is "Fuente" or "Foto");
    }

    private static string Name(string id) => Catalog.Get(id) is { } def ? Loc.T(def.NameKey) : id;

    /// <summary>Las parejas de frases de una categoría (sin caer en las frases sueltas del moogle).</summary>
    public static IReadOnlyList<string> DuoLines(string category)
    {
        if (Loc.Data(Loc.Current).Phrases.TryGetValue(category, out var list) && list.Length > 0)
            return list;
        return Loc.Data(Language.English).Phrases.TryGetValue(category, out list) ? list : Array.Empty<string>();
    }

    /// <summary>Los visitantes, para dibujarlos por orden de cercanía. <paramref name="floor"/>: el centro del rodapié, en pantalla.</summary>
    public void AddActors(List<(float Y, Action Draw)> actors, ImDrawListPtr dl, Vector2 floor, float unit, float scale, float t)
    {
        foreach (var peer in Visitors)
        {
            if (peer.Profile is not { } profile)
                continue;
            var mog = MogOf(peer);
            var at = floor + (new Vector2(mog.Walker.X, mog.Walker.Y) * unit);
            actors.Add((at.Y, () => MogPainter.Draw(new Vg(dl, at, scale * 0.95f), profile.Look, mog.Pose, t)));
        }
    }

    /// <summary>Lo que va por delante de todos: la pelota con la que juegan y los nombres.</summary>
    public void DrawOver(ImDrawListPtr dl, Vector2 floor, float unit, float scale, float t)
    {
        play.Draw(dl, floor, unit, t);
        foreach (var peer in Visitors)
        {
            if (peer.Profile is not { } profile)
                continue;
            var mog = MogOf(peer);
            var at = floor + (new Vector2(mog.Walker.X, mog.Walker.Y) * unit);
            var label = profile.MogName;
            var ls = ImGui.CalcTextSize(label);
            dl.AddText(at + new Vector2(1 - (ls.X / 2), 3), Vg.Col(40, 26, 20, 190), label);
            dl.AddText(at + new Vector2(-ls.X / 2, 2), Vg.Col(255, 250, 235, 235), label);
        }
    }

    /// <summary>Sus bocadillos, sin salirse de la ventana.</summary>
    public void DrawLines(ImDrawListPtr dl, Vector2 floor, float unit, float scale, Vector2 min, Vector2 max, SceneZoom? zoom)
    {
        foreach (var peer in Visitors)
        {
            if (peer.Profile is not { } profile || LineOf(peer) is not { } line)
                continue;
            var mog = MogOf(peer);
            var head = floor + (new Vector2(mog.Walker.X, mog.Walker.Y) * unit) - new Vector2(0, (MogPainter.HeightOf(profile.Look.Stage) + 26) * scale);
            RoomView.SpeechBubble(dl, Vector2.Max(zoom?.ToScreen(head) ?? head, min + new Vector2(0, 30)), line, min, max, 1f);
        }
    }
}
