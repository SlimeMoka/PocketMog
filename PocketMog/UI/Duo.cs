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

/// <summary>Cómo se mueve un moogle visitante: pasea, se acerca para hablar y da saltitos.</summary>
public sealed class BuddyMog
{
    private readonly Random rng = new();
    private float target;
    private float nextMove = 2;
    private float hop;

    public float X { get; private set; }

    public float Face { get; set; } = 1;

    public bool Walking { get; private set; }

    public BuddyMog(float x)
    {
        X = x;
        target = x;
    }

    public void GoTo(float x) => target = Math.Clamp(x, -1, 1);

    public void Hop() => hop = 0.6f;

    public void Update(float dt, bool free)
    {
        nextMove -= dt;
        if (free && nextMove <= 0)
        {
            nextMove = 4 + ((float)rng.NextDouble() * 6);
            target = ((float)rng.NextDouble() * 1.8f) - 0.9f;
        }

        var d = target - X;
        Walking = MathF.Abs(d) > 0.02f;
        if (Walking)
        {
            X += MathF.Sign(d) * MathF.Min(MathF.Abs(d), dt * 0.3f);
            Face = MathF.Sign(d);
        }

        hop = MathF.Max(0, hop - dt);
    }

    public MogPose Pose(float t, bool talking)
    {
        var p = MogPose.Neutral;
        p.Wing = MathF.Sin(t * 2) * 0.15f;
        p.Bob = MathF.Sin(t * 2.2f) * 1.2f;
        if (Walking)
        {
            p.Bob = -MathF.Abs(MathF.Sin(t * 8)) * 3;
            p.Tilt = MathF.Sin(t * 8) * 0.06f;
            p.Wing = MathF.Sin(t * 10) * 0.25f;
        }

        if (hop > 0)
        {
            p.Jump = MathF.Sin((0.6f - hop) / 0.6f * MathF.PI) * 18;
            p.Wing = MathF.Sin(t * 22) * 0.6f;
        }

        p.LookX = Face;
        if ((t % 4.1f) < 0.13f)
            p.Eyes = Eyes.Closed;
        if (talking)
        {
            p.Mouth = (t * 7 % 1) < 0.5f ? Mouth.Open : Mouth.Smile;
            p.ArmR = MathF.Sin(t * 5) * 0.4f;
        }

        return p;
    }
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
            mog = new BuddyMog(mogs.Count % 2 == 0 ? 0.75f : -0.75f);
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

    public void Update(float dt, float myX)
    {
        // La escena se puede dibujar en dos ventanas a la vez: solo se avanza una vez por fotograma.
        if (ImGui.GetFrameCount() == lastFrame)
            return;
        lastFrame = ImGui.GetFrameCount();
        var visitors = Visitors.ToList();
        MyLine = null;
        MyLookAt = null;
        if (visitors.Count == 0 || plugin.Service.Sim.Pet.Sleeping)
        {
            lineA = null;
            return;
        }

        foreach (var peer in visitors)
        {
            var mog = MogOf(peer);
            var busy = talkingWith == peer.Address && lineA != null;
            if (busy)
            {
                // Se acerca a tu moogle y le mira.
                var side = mog.X >= myX ? 1 : -1;
                mog.GoTo(myX + (side * 0.42f));
                if (!mog.Walking)
                    mog.Face = -side;
            }

            mog.Update(dt, !busy);
        }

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
                MyLookAt = MogOf(peer).X;
            }

            if (lineTime is > 4.2f and < 4.3f && rng.Next(3) == 0)
                MogOf(peer).Hop();
            return;
        }

        nextChat -= dt;
        if (nextChat > 0)
            return;
        nextChat = 25 + ((float)rng.NextDouble() * 35);
        var who = visitors[rng.Next(visitors.Count)];
        if (who.Profile != null)
            StartChat(who, who.Profile);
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

            var mine = sim.Profile.Placed.Values.Where(id => !FindCatalog.IsFind(id)).ToList();
            if (mine.Count > 0)
                Add("duo_myitem", false, Name(mine[rng.Next(mine.Count)]), 3);
            if (them.Furniture.Count > 0)
                Add("duo_theiritem", true, Name(them.Furniture[rng.Next(them.Furniture.Count)]), 2);
            Add("duo_theirhome", true, Name(them.Background));

            // Ropa: cada uno alaba la del otro.
            var myLook = plugin.Service.Look();
            if (them.Look.Hat != "hat_none")
                Add("duo_hat", true, Name(them.Look.Hat), 2);
            if (myLook.Hat != "hat_none")
                Add("duo_hat", false, Name(myLook.Hat), 2);
            if (them.Look.Outfit != "outfit_none")
                Add("duo_outfit", true, Name(them.Look.Outfit));
            if (myLook.Outfit != "outfit_none")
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

    private static string Name(string id) => Catalog.Get(id) is { } def ? Loc.T(def.NameKey) : id;

    /// <summary>Las parejas de frases de una categoría (sin caer en las frases sueltas del moogle).</summary>
    public static IReadOnlyList<string> DuoLines(string category)
    {
        if (Loc.Data(Loc.Current).Phrases.TryGetValue(category, out var list) && list.Length > 0)
            return list;
        return Loc.Data(Language.English).Phrases.TryGetValue(category, out list) ? list : Array.Empty<string>();
    }

    /// <summary>Dibuja a los visitantes en la habitación, con sus bocadillos.</summary>
    public void DrawVisitors(ImDrawListPtr dl, Vector2 min, Vector2 max, float floorY, float scale, float t)
    {
        var width = max.X - min.X;
        foreach (var peer in Visitors)
        {
            if (peer.Profile is not { } profile)
                continue;
            var mog = MogOf(peer);
            var x = min.X + (width / 2) + (mog.X * width * 0.32f);
            var line = LineOf(peer);
            MogPainter.Draw(new Vg(dl, new Vector2(x, floorY), scale * 0.95f), profile.Look, mog.Pose(t + (x * 0.01f), line != null), t);

            // Nombre pequeño debajo.
            var label = profile.MogName;
            var ls = ImGui.CalcTextSize(label);
            dl.AddText(new Vector2(x - (ls.X / 2), floorY + 2), Vg.Col(255, 250, 235, 200), label);

            if (line != null)
            {
                var head = new Vector2(x, floorY - ((MogPainter.HeightOf(profile.Look.Stage) + 26) * scale));
                RoomView.SpeechBubble(dl, Vector2.Max(head, min + new Vector2(0, 30)), line, min, max, 1f);
            }
        }
    }
}
