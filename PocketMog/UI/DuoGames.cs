using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using Dalamud.Interface.Utility.Raii;

namespace PocketMog.UI;

public enum DuoKind
{
    None,
    Tennis,
    Hangman,
}

/// <summary>
/// Juegos para dos: contra un compañero de party enlazado (por mensajes privados) o contra un bot.
/// <list type="bullet">
/// <item>Tenis por golpes: en tu turno una barra va y viene; golpea en la zona verde. Cuanto mejor el golpe,
/// más rápida y estrecha le llega la barra al otro. Partido a 2 juegos, con 15-30-40, iguales y ventaja.</item>
/// <item>Ahorcado por turnos: la misma palabra para los dos. Cada letra acertada suma un punto por aparición y repites;
/// si fallas, pasa el turno y se dibuja una parte. Puedes intentar resolver (+3) o perder dos partes si fallas.
/// Si el dibujo se completa, pierde quien hizo el último fallo.</item>
/// </list>
/// Los dos clientes aplican los mismos movimientos en el mismo orden, así que ven lo mismo.
/// </summary>
public sealed class DuoGames : IDisposable
{
    private const int MaxMistakes = 7;
    private const float Flight = 1.1f;

    private readonly Plugin plugin;
    private readonly Random rng = new();

    // Ahorcado.
    private string word = string.Empty;
    private readonly HashSet<char> guessed = new();
    private int mistakes;
    private int myScore;
    private int rivalScore;
    private bool myTurn;
    private bool lastMistakeMine;
    private string solveBuffer = string.Empty;

    // Tenis.
    private TennisPhase phase;
    private float phaseTime;
    private float barPos;
    private float barDir = 1;
    private float incoming;
    private int rallyHits;
    private bool ballToMe;
    private bool serverIsMe;
    private int myPoints;
    private int rivalPoints;
    private int myGames;
    private int rivalGames;
    private float mySwing;
    private float rivalSwing;
    private string? pointText;

    // Dificultad que crece con el peloteo: dónde está la zona verde y si se mueve.
    private float zoneCenter = 0.5f;
    private float zoneVel;

    // Comunes.
    private float botTimer = -1;
    private float hitQuality;
    private readonly BuddyMog meMog = new(-0.8f);
    private readonly BuddyMog rivalMog = new(0.8f);
    private float time;

    public DuoGames(Plugin plugin)
    {
        this.plugin = plugin;
        plugin.Link.GameMessage += OnMessage;
    }

    private enum TennisPhase
    {
        MyServe,
        RivalServe,
        Flight,
        MyReceive,
        RivalReceive,
        PointOver,
    }

    public DuoKind Active { get; private set; }

    public Buddy? Rival { get; private set; }

    public string? Result { get; private set; }

    /// <summary>Retos que te han hecho y esperan respuesta.</summary>
    public List<(Peer Peer, DuoKind Kind)> Invites { get; } = new();

    /// <summary>El reto que has mandado tú y espera respuesta.</summary>
    public (Peer Peer, DuoKind Kind)? Outgoing { get; private set; }

    /// <summary>Idioma del plugin de cada jugador con el que hemos cruzado un reto.</summary>
    private readonly Dictionary<string, Language> peerLang = new();

    /// <summary>Idioma de las palabras del ahorcado en la partida actual.</summary>
    public Language WordLanguage { get; private set; } = Language.Spanish;

    /// <summary>Los dos jugadores tienen el plugin en idiomas distintos: las palabras van en inglés.</summary>
    public bool MixedLanguage { get; private set; }

    /// <summary>Ese jugador tiene el plugin en otro idioma que tú.</summary>
    public bool MixedWith(Peer peer) => peerLang.TryGetValue(peer.Address, out var lang) && lang != Loc.Current;

    private static int MyLang => (int)Loc.Current;

    private void RememberLang(Peer peer, string[] f, int index)
    {
        if (f.Length > index && int.TryParse(f[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && Enum.IsDefined(typeof(Language), v))
            peerLang[peer.Address] = (Language)v;
    }

    private PetSim Sim => plugin.Service.Sim;

    private MogLink Link => plugin.Link;

    public void Dispose() => plugin.Link.GameMessage -= OnMessage;

    // ---------------- Retos ----------------

    public void Invite(Peer peer, DuoKind kind)
    {
        Outgoing = (peer, kind);
        Link.SendGame(peer, "GI", (int)kind, MyLang);
        MogLink.Notice(Loc.T("duo.invite_sent", peer.Name, Loc.T("duo." + kind)));
    }

    public void CancelInvite()
    {
        if (Outgoing is { } o)
            Link.SendGame(o.Peer, "GC");
        Outgoing = null;
    }

    public void Accept((Peer Peer, DuoKind Kind) invite)
    {
        Invites.Remove(invite);
        Link.SendGame(invite.Peer, "GA", (int)invite.Kind, MyLang);
        MogLink.Notice(Loc.T("duo.accepted_wait"));
    }

    public void Decline((Peer Peer, DuoKind Kind) invite)
    {
        Invites.Remove(invite);
        Link.SendGame(invite.Peer, "GD");
    }

    public void StartBot(DuoKind kind)
    {
        Rival = Buddy.Bot(rng);
        var first = rng.Next(2) == 0;
        Begin(kind, kind == DuoKind.Hangman ? PickWord(Loc.Current) : string.Empty, first, Loc.Current, false);
    }

    /// <summary>Salir. Contra un jugador, si la partida no había terminado, la pierdes.</summary>
    public void Quit()
    {
        if (Active != DuoKind.None && Result == null && Rival?.Peer is { } peer)
        {
            Link.SendGame(peer, "GQ");
            Finish(false, false);
        }

        Active = DuoKind.None;
        Rival = null;
        Result = null;
    }

    private void OnMessage(Peer peer, string type, string[] f)
    {
        int I(int i) => f.Length > i && int.TryParse(f[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
        var fromRival = Rival?.Peer == peer && Active != DuoKind.None && Result == null;
        switch (type)
        {
            case "GI":
                var kind = (DuoKind)I(0);
                if (kind is not (DuoKind.Tennis or DuoKind.Hangman))
                    return;
                if (Active != DuoKind.None && Result == null)
                {
                    Link.SendGame(peer, "GB");
                    return;
                }

                RememberLang(peer, f, 1);
                Invites.RemoveAll(i => i.Peer == peer);
                Invites.Add((peer, kind));
                MogLink.Notice(Loc.T("duo.invite_got", peer.Name, Loc.T("duo." + kind)));
                if (kind == DuoKind.Hangman && MixedWith(peer))
                    MogLink.Notice(Loc.T("hang.lang_invite", peer.Name));
                plugin.Service.Sounds.Play(SoundCue.Click);
                break;
            case "GC":
                Invites.RemoveAll(i => i.Peer == peer);
                break;
            case "GA":
                if (Outgoing is not { } o || o.Peer != peer || (int)o.Kind != I(0) || (Active != DuoKind.None && Result == null))
                    return;
                Outgoing = null;
                Rival = BuddyOf(peer);
                var hostFirst = rng.Next(2) == 0;
                RememberLang(peer, f, 1);
                var rivalLang = peerLang.TryGetValue(peer.Address, out var rl) ? rl : Language.English;
                var mixed = rivalLang != Loc.Current;
                var wordLang = mixed ? Language.English : Loc.Current;
                var w = o.Kind == DuoKind.Hangman ? PickWord(wordLang) : "-";
                Link.SendGame(peer, "GS", (int)o.Kind, hostFirst ? 1 : 0, w, (int)wordLang, mixed ? 1 : 0);
                Begin(o.Kind, w, hostFirst, wordLang, mixed);
                break;
            case "GD":
            case "GB":
                if (Outgoing?.Peer == peer)
                {
                    Outgoing = null;
                    MogLink.Notice(Loc.T(type == "GD" ? "duo.declined" : "duo.busy", peer.Name));
                }

                break;
            case "GS":
                var k = (DuoKind)I(0);
                if (k is not (DuoKind.Tennis or DuoKind.Hangman))
                    return;
                Rival = BuddyOf(peer);
                var gsLang = f.Length > 3 && Enum.IsDefined(typeof(Language), I(3)) ? (Language)I(3) : Language.English;
                Begin(k, f.Length > 2 ? Clean(f[2]) : string.Empty, I(1) == 0, gsLang, I(4) == 1 || gsLang != Loc.Current);
                plugin.MainWindow.IsOpen = true;
                break;
            case "GQ":
                if (fromRival)
                {
                    Finish(true, false);
                    Result = Loc.T("duo.rival_left", Rival!.MogName) + "\n" + Result;
                }

                break;
            case "HL":
                if (fromRival && Active == DuoKind.Hangman && !myTurn && f.Length > 0 && f[0].Length > 0)
                    Guess(false, f[0][0]);
                break;
            case "HW":
                if (fromRival && Active == DuoKind.Hangman && !myTurn && f.Length > 0)
                    Solve(false, f[0]);
                break;
            case "TH":
                if (fromRival && Active == DuoKind.Tennis && phase is TennisPhase.RivalServe or TennisPhase.RivalReceive or TennisPhase.Flight)
                    RivalHit(I(0) / 100f);
                break;
            case "TM":
                if (fromRival && Active == DuoKind.Tennis)
                    PointTo(true);
                break;
        }
    }

    private static Buddy BuddyOf(Peer peer) => new() { Peer = peer, Profile = peer.Profile ?? new PeerProfile { MogName = peer.Name.Split(' ')[0] } };

    private void Begin(DuoKind kind, string hangWord, bool meFirst, Language wordLang, bool mixed)
    {
        Active = kind;
        WordLanguage = wordLang;
        MixedLanguage = kind == DuoKind.Hangman && mixed;
        if (MixedLanguage)
            MogLink.Notice(Loc.T("hang.lang_mixed"));
        Result = null;
        time = 0;
        botTimer = -1;
        Invites.Clear();
        if (kind == DuoKind.Hangman)
        {
            word = hangWord;
            guessed.Clear();
            mistakes = 0;
            myScore = 0;
            rivalScore = 0;
            myTurn = meFirst;
            solveBuffer = string.Empty;
            if (!myTurn && Rival!.IsBot)
                botTimer = 1.5f;
        }
        else
        {
            myPoints = rivalPoints = myGames = rivalGames = 0;
            serverIsMe = meFirst;
            StartPoint();
        }

        plugin.Service.Sounds.Play(SoundCue.Play);
    }

    private void Finish(bool won, bool draw)
    {
        var vsPlayer = Rival?.Peer != null;
        var profile = Sim.Profile;
        if (vsPlayer)
            profile.DuoGames++;
        if (won)
        {
            if (vsPlayer)
                profile.DuoWins++;
            else
                profile.BotWins++;
            if (Active == DuoKind.Tennis)
                profile.TennisWins++;
            else
                profile.HangmanWins++;
        }

        var reward = won ? (vsPlayer ? 30 : 15) : draw ? 12 : 6;
        Sim.OnMinigame(reward, won ? 12 : 5);
        Result = Loc.T(won ? "duo.won" : draw ? "duo.draw" : "duo.lost", Rival?.MogName ?? "Mog", reward);
        plugin.Service.Sounds.Play(won ? SoundCue.Win : draw ? SoundCue.Celebrate : SoundCue.Lose);
        if (won)
            meMog.Hop();
        else
            rivalMog.Hop();
    }

    // ---------------- Ahorcado ----------------

    private string PickWord(Language lang)
    {
        var list = Loc.Data(lang).Phrases.TryGetValue("hangman_words", out var l) && l.Length > 0 ? l : DuoChat.DuoLines("hangman_words");
        var words = list.Select(Clean).Where(w => w.Length is >= 4 and <= 14).ToList();
        return words.Count == 0 ? "KUPO" : words[rng.Next(words.Count)];
    }

    /// <summary>Mayúsculas sin tildes ni espacios (solo A-Z).</summary>
    private static string Clean(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.Normalize(NormalizationForm.FormD).ToUpperInvariant())
        {
            if (ch is >= 'A' and <= 'Z')
                sb.Append(ch);
        }

        return sb.ToString();
    }

    private bool Hidden(char c) => !guessed.Contains(c);

    private bool WordDone => word.All(c => !Hidden(c));

    private void Guess(bool mine, char letter)
    {
        letter = char.ToUpperInvariant(letter);
        if (letter is < 'A' or > 'Z' || guessed.Contains(letter) || Result != null)
            return;
        if (mine && Rival?.Peer is { } peer)
            Link.SendGame(peer, "HL", letter);
        guessed.Add(letter);
        var hits = word.Count(c => c == letter);
        if (hits > 0)
        {
            if (mine)
                myScore += hits;
            else
                rivalScore += hits;
            (mine ? meMog : rivalMog).Hop();
            plugin.Service.Sounds.Play(SoundCue.Coin);
            if (WordDone)
                EndHangman();
            else if (!mine && Rival!.IsBot)
                botTimer = 1.4f;
        }
        else
        {
            Mistake(mine, 1);
        }
    }

    private void Solve(bool mine, string guess)
    {
        if (Result != null)
            return;
        var clean = Clean(guess);
        if (clean.Length == 0)
            return;
        if (mine && Rival?.Peer is { } peer)
            Link.SendGame(peer, "HW", clean);
        if (clean == word)
        {
            var bonus = 3 + word.Distinct().Count(Hidden);
            foreach (var c in word)
                guessed.Add(c);
            if (mine)
            {
                myScore += bonus;
                Sim.Profile.Flags.Add("hangman_solve");
            }
            else
            {
                rivalScore += bonus;
            }

            EndHangman();
        }
        else
        {
            Mistake(mine, 2);
        }
    }

    private void Mistake(bool mine, int parts)
    {
        mistakes = Math.Min(MaxMistakes, mistakes + parts);
        lastMistakeMine = mine;
        plugin.Service.Sounds.Play(SoundCue.Sad);
        if (mistakes >= MaxMistakes)
        {
            EndHangman();
            return;
        }

        myTurn = !mine;
        if (!myTurn && Rival!.IsBot)
            botTimer = 1.6f;
    }

    private void EndHangman()
    {
        if (mistakes >= MaxMistakes && !WordDone)
        {
            Finish(!lastMistakeMine, false);
            Result = Loc.T("hang.complete", word) + "\n" + Result;
            return;
        }

        Finish(myScore > rivalScore, myScore == rivalScore);
    }

    private void BotHangman()
    {
        var order = WordLanguage == Language.Spanish ? "EAOSRNIDLCTUMPBGVYQHFZJXKW" : "ETAOINSHRDLCUMWFGYPBVKJXQZ";
        var left = order.Where(c => !guessed.Contains(c)).ToList();
        if (left.Count == 0)
            return;
        var pick = rng.Next(100) < 65 ? left[0] : left[rng.Next(Math.Min(8, left.Count))];
        Guess(false, pick);
    }

    // ---------------- Tenis ----------------

    private void StartPoint()
    {
        rallyHits = 0;
        pointText = null;
        phase = serverIsMe ? TennisPhase.MyServe : TennisPhase.RivalServe;
        phaseTime = 0;
        incoming = 0.1f;
        barPos = 0;
        barDir = 1;
        zoneCenter = 0.5f;
        zoneVel = 0;
        if (!serverIsMe && Rival!.IsBot)
            botTimer = 1.2f;
    }

    private static float PowerOf(float quality, bool serve) => serve ? 0.15f + (0.5f * quality) : 0.2f + (0.75f * quality);

    /// <summary>Cuánto ha durado el peloteo, de 0 a 1 (llega al máximo a los 20 golpes). Lo calculan igual los dos jugadores.</summary>
    private float Rally => Math.Min(1f, rallyHits / 20f);

    /// <summary>La marca va más rápida cuanto más fuerte viene la pelota y cuanto más largo es el peloteo (hasta el doble).</summary>
    private float BarSpeed => (0.6f + (1.5f * incoming)) * (1 + (1.1f * Rally));

    /// <summary>La zona verde se encoge con la fuerza de la pelota y con el peloteo (hasta la mitad).</summary>
    private float ZoneHalf => Math.Max(0.06f, (0.3f - (0.19f * incoming)) * (1 - (0.5f * Rally)));

    /// <summary>La pelota vuela más rápido con el peloteo (hasta un 40 % menos de tiempo).</summary>
    private float FlightTime => Flight * (1 - (0.4f * Rally));

    /// <summary>Tiempo para devolverla: de 4 s al principio a 1,5 s en peloteos largos. Ya no se puede esperar a que pase la marca.</summary>
    private float ReceiveLimit => Math.Max(1.5f, 4f - (2.5f * Rally));

    /// <summary>Coloca la zona verde para este golpe: al centro al principio, luego en cualquier sitio y, desde el golpe 8, moviéndose.</summary>
    private void PlaceZone()
    {
        zoneCenter = 0.5f;
        zoneVel = 0;
        if (rallyHits < 4)
            return;
        var spread = (0.5f - ZoneHalf - 0.03f) * Math.Min(1f, (rallyHits - 3) / 6f);
        zoneCenter = 0.5f + (((float)rng.NextDouble() * 2) - 1) * spread;
        if (rallyHits >= 8)
            zoneVel = (rng.Next(2) == 0 ? -1 : 1) * (0.15f + (0.35f * Rally));
    }

    /// <summary>Le has dado al botón de golpear.</summary>
    private void MyHit()
    {
        var serve = phase == TennisPhase.MyServe;
        var off = MathF.Abs(barPos - (serve ? 0.5f : zoneCenter));
        if (!serve && off > ZoneHalf)
        {
            MyMiss();
            return;
        }

        var q = serve ? Math.Clamp(1 - (off / 0.5f), 0, 1) : Math.Clamp(1 - (off / ZoneHalf), 0, 1);
        hitQuality = q;
        mySwing = 0.35f;
        if (Rival?.Peer is { } peer)
            Link.SendGame(peer, "TH", (int)(q * 100));
        Launch(false, PowerOf(q, serve));
        plugin.Service.Sounds.Play(SoundCue.Click);
    }

    private void MyMiss()
    {
        if (Rival?.Peer is { } peer)
            Link.SendGame(peer, "TM");
        mySwing = 0.35f;
        PointTo(false);
    }

    private void RivalHit(float q)
    {
        var serve = rallyHits == 0;
        rivalSwing = 0.35f;
        Launch(true, PowerOf(Math.Clamp(q, 0, 1), serve));
    }

    private void Launch(bool toMe, float power)
    {
        rallyHits++;
        incoming = power;
        ballToMe = toMe;
        phase = TennisPhase.Flight;
        phaseTime = 0;
    }

    private void PointTo(bool me)
    {
        if (phase == TennisPhase.PointOver || Result != null)
            return;
        if (me && serverIsMe && rallyHits == 1)
            Sim.Profile.Flags.Add("tennis_ace");
        if (me)
            myPoints++;
        else
            rivalPoints++;
        (me ? meMog : rivalMog).Hop();
        plugin.Service.Sounds.Play(me ? SoundCue.Coin : SoundCue.Sad);
        pointText = Loc.T(me ? "tennis.point_me" : "tennis.point_rival", Rival?.MogName ?? "Mog");

        // ¿Juego?
        if (Math.Max(myPoints, rivalPoints) >= 4 && Math.Abs(myPoints - rivalPoints) >= 2)
        {
            if (myPoints > rivalPoints)
                myGames++;
            else
                rivalGames++;
            pointText = Loc.T(myPoints > rivalPoints ? "tennis.game_me" : "tennis.game_rival", Rival?.MogName ?? "Mog");
            myPoints = rivalPoints = 0;
            serverIsMe = !serverIsMe;
            if (myGames >= 2 || rivalGames >= 2)
            {
                Finish(myGames > rivalGames, false);
                return;
            }
        }

        phase = TennisPhase.PointOver;
        phaseTime = 0;
    }

    private void UpdateTennis(float dt, bool hit)
    {
        phaseTime += dt;
        mySwing = MathF.Max(0, mySwing - dt);
        rivalSwing = MathF.Max(0, rivalSwing - dt);
        switch (phase)
        {
            case TennisPhase.MyServe:
            case TennisPhase.MyReceive:
                barPos += barDir * BarSpeed * dt;
                if (barPos > 1)
                {
                    barPos = 2 - barPos;
                    barDir = -1;
                }
                else if (barPos < 0)
                {
                    barPos = -barPos;
                    barDir = 1;
                }

                if (phase == TennisPhase.MyReceive && zoneVel != 0)
                {
                    zoneCenter += zoneVel * dt;
                    var lo = ZoneHalf + 0.02f;
                    if (zoneCenter < lo || zoneCenter > 1 - lo)
                    {
                        zoneCenter = Math.Clamp(zoneCenter, lo, 1 - lo);
                        zoneVel = -zoneVel;
                    }
                }

                if (hit)
                    MyHit();
                else if (phase == TennisPhase.MyReceive && phaseTime > ReceiveLimit)
                    MyMiss();
                break;
            case TennisPhase.Flight:
                if (phaseTime >= FlightTime)
                {
                    phaseTime = 0;
                    barPos = 0;
                    barDir = 1;
                    phase = ballToMe ? TennisPhase.MyReceive : TennisPhase.RivalReceive;
                    if (ballToMe)
                        PlaceZone();
                    if (!ballToMe && Rival!.IsBot)
                        botTimer = 0.4f + ((float)rng.NextDouble() * 0.6f);
                }

                break;
            case TennisPhase.PointOver:
                if (phaseTime > 1.8f)
                    StartPoint();
                break;
        }
    }

    private void BotTennis()
    {
        if (phase == TennisPhase.RivalServe)
        {
            RivalHit(0.3f + ((float)rng.NextDouble() * 0.6f));
            return;
        }

        if (phase != TennisPhase.RivalReceive)
            return;
        // El bot también falla más cuanto más largo es el peloteo.
        if (rng.NextDouble() < Math.Max(0.15, 0.93 - (0.6 * incoming) - (0.35 * Rally)))
            RivalHit(0.25f + ((float)rng.NextDouble() * 0.7f));
        else
            PointTo(true);
    }

    private static string TennisScore(int a, int b)
    {
        if (a >= 3 && b >= 3)
            return a == b ? Loc.T("tennis.deuce") : a > b ? Loc.T("tennis.adv") : "40";
        return a switch { 0 => "0", 1 => "15", 2 => "30", _ => "40" };
    }

    // ---------------- Dibujo ----------------

    /// <summary>La escena del juego (en el sitio de la habitación).</summary>
    public void Draw(Vector2 size, float dt)
    {
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        ImGui.InvisibleButton("##duoscene", size);
        var clicked = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var hit = Result == null && clicked;
        time += dt;

        if (Result == null && botTimer >= 0)
        {
            botTimer -= dt;
            if (botTimer < 0)
            {
                if (Active == DuoKind.Hangman && !myTurn)
                    BotHangman();
                else if (Active == DuoKind.Tennis)
                    BotTennis();
            }
        }

        meMog.Update(dt, false);
        rivalMog.Update(dt, false);
        if (Active == DuoKind.Tennis && Result == null)
            UpdateTennis(dt, hit);

        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(min, max, true);
        if (Active == DuoKind.Tennis)
            DrawTennis(dl, min, size);
        else
            DrawHangman(dl, min, size);
        if (Result != null)
            Banner(dl, min, size, Result, size.Y * 0.42f);
        dl.PopClipRect();
    }

    private MogLook MyLook()
    {
        var look = plugin.Service.Look();
        return look.Stage == Stage.Egg ? look with { Stage = Stage.Baby } : look;
    }

    private void DrawPlayers(ImDrawListPtr dl, Vector2 min, Vector2 size, float floorY, float scale, float xMe, float xRival, bool meActive, bool rivalActive)
    {
        var me = new Vector2(min.X + (size.X * xMe), floorY);
        var rival = new Vector2(min.X + (size.X * xRival), floorY);
        meMog.Face = 1;
        rivalMog.Face = -1;
        MogPainter.Draw(new Vg(dl, me, scale), MyLook(), meMog.Pose(time, false), time);
        if (Rival != null)
            MogPainter.Draw(new Vg(dl, rival, scale), Rival.Profile.Look, rivalMog.Pose(time + 1.3f, false), time);

        // Nombres y flecha del turno.
        void Tag(Vector2 feet, string name, bool active, Stage stage)
        {
            var top = feet.Y - ((MogPainter.HeightOf(stage) + 20) * scale);
            var ts = ImGui.CalcTextSize(name);
            var p = new Vector2(Math.Clamp(feet.X - (ts.X / 2), min.X + 4, min.X + size.X - ts.X - 4), top - ts.Y - 4);
            dl.AddRectFilled(p - new Vector2(5, 2), p + ts + new Vector2(5, 2), Vg.Col(255, 250, 235, active ? 245 : 170), 6);
            dl.AddText(p, active ? Vg.Col(60, 45, 35) : Vg.Col(120, 110, 100), name);
            if (active && Result == null)
            {
                var a = new Vector2(feet.X, p.Y - 8 + (MathF.Sin(time * 5) * 3));
                dl.AddTriangleFilled(a + new Vector2(-7, -9), a + new Vector2(7, -9), a, Vg.Col(240, 190, 60));
            }
        }

        Tag(me, plugin.Service.Sim.Pet.Name, meActive, MyLook().Stage);
        if (Rival != null)
            Tag(rival, Rival.Label, rivalActive, Rival.Profile.Look.Stage);
    }

    private void DrawTennis(ImDrawListPtr dl, Vector2 min, Vector2 size)
    {
        var s = size.Y / 330f;
        var max = min + size;
        var ground = min.Y + (size.Y * 0.74f);

        // Cielo, gradas y pista.
        dl.AddRectFilledMultiColor(min, new Vector2(max.X, ground), Vg.Col(150, 205, 245), Vg.Col(150, 205, 245), Vg.Col(215, 238, 250), Vg.Col(215, 238, 250));
        for (var i = 0; i < 14; i++)
        {
            var x = min.X + ((i + 0.5f) * size.X / 14);
            dl.AddCircleFilled(new Vector2(x, ground - (22 * s) + (MathF.Sin(time * 2 + i) * 1.5f)), 7 * s, Vg.Hsv(i * 0.13f % 1, 0.35f, 1));
        }

        dl.AddRectFilled(new Vector2(min.X, ground - (12 * s)), new Vector2(max.X, ground), Vg.Col(120, 90, 70));
        dl.AddRectFilled(new Vector2(min.X, ground), max, Vg.Col(95, 160, 90));
        dl.AddRectFilled(new Vector2(min.X + (size.X * 0.05f), ground + (4 * s)), new Vector2(max.X - (size.X * 0.05f), ground + (8 * s)), Vg.Col(245, 245, 240));

        // Red.
        var netX = min.X + (size.X / 2);
        dl.AddRectFilled(new Vector2(netX - (2 * s), ground - (54 * s)), new Vector2(netX + (2 * s), ground + (6 * s)), Vg.Col(80, 80, 90));
        for (var y = 0; y < 6; y++)
            dl.AddLine(new Vector2(netX - (6 * s), ground - (50 * s) + (y * 9 * s)), new Vector2(netX + (6 * s), ground - (50 * s) + (y * 9 * s)), Vg.Col(230, 230, 235, 200), 1);
        dl.AddRectFilled(new Vector2(netX - (7 * s), ground - (56 * s)), new Vector2(netX + (7 * s), ground - (50 * s)), Vg.Col(250, 250, 250));

        var xMe = 0.16f;
        var xRival = 0.84f;
        var scale = 1.05f * s;
        var meActive = phase is TennisPhase.MyServe or TennisPhase.MyReceive;
        var rivalActive = phase is TennisPhase.RivalServe or TennisPhase.RivalReceive;
        DrawPlayers(dl, min, size, ground + (2 * s), scale, xMe, xRival, meActive, rivalActive);
        Racket(dl, new Vector2(min.X + (size.X * xMe) + (26 * s), ground - (42 * s)), s, mySwing, 1);
        Racket(dl, new Vector2(min.X + (size.X * xRival) - (26 * s), ground - (42 * s)), s, rivalSwing, -1);

        // Pelota.
        Vector2 ball;
        var meHand = new Vector2(min.X + (size.X * xMe) + (34 * s), ground - (52 * s));
        var rivalHand = new Vector2(min.X + (size.X * xRival) - (34 * s), ground - (52 * s));
        if (phase == TennisPhase.Flight)
        {
            var k = Math.Clamp(phaseTime / FlightTime, 0, 1);
            var from = ballToMe ? rivalHand : meHand;
            var to = ballToMe ? meHand : rivalHand;
            ball = Vector2.Lerp(from, to, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * (70 - (incoming * 40)) * s);
        }
        else if (phase is TennisPhase.MyServe or TennisPhase.MyReceive)
        {
            ball = meHand - new Vector2(0, MathF.Abs(MathF.Sin(time * 4)) * 10 * s);
        }
        else if (phase is TennisPhase.RivalServe or TennisPhase.RivalReceive)
        {
            ball = rivalHand - new Vector2(0, MathF.Abs(MathF.Sin(time * 4)) * 10 * s);
        }
        else
        {
            ball = new Vector2(netX, ground - (4 * s));
        }

        new Vg(dl, new Vector2(ball.X, ground + (2 * s)), 1).Ellipse(0, 0, 6 * s, 2 * s, Vg.Col(40, 70, 40, 90));
        dl.AddCircleFilled(ball, 6 * s, Vg.Col(225, 240, 80));
        dl.AddBezierQuadratic(ball + new Vector2(-5 * s, -2 * s), ball + new Vector2(0, 2 * s), ball + new Vector2(5 * s, -2 * s), Vg.Col(250, 250, 240), 1.2f);

        // Marcador.
        var name = plugin.Service.Sim.Pet.Name;
        var score = $"{name}  {myGames} · {TennisScore(myPoints, rivalPoints)}     {Loc.T("tennis.games")}     {TennisScore(rivalPoints, myPoints)} · {rivalGames}  {Rival?.MogName}";
        var ss = ImGui.CalcTextSize(score);
        var sp = new Vector2(min.X + ((size.X - ss.X) / 2), min.Y + 8);
        dl.AddRectFilled(sp - new Vector2(10, 4), sp + ss + new Vector2(10, 4), Vg.Col(30, 50, 40, 220), 8);
        dl.AddText(sp, Vg.Col(255, 255, 240), score);
        if (serverIsMe || phase is TennisPhase.RivalServe)
        {
            var dot = serverIsMe ? sp - new Vector2(18, -ss.Y / 2) : sp + new Vector2(ss.X + 18, ss.Y / 2);
            dl.AddCircleFilled(dot, 4, Vg.Col(225, 240, 80));
        }

        if (pointText != null && phase == TennisPhase.PointOver)
            Banner(dl, min, size, pointText, size.Y * 0.32f);

        // Golpes seguidos: cuanto más largo el peloteo, más difícil.
        if (rallyHits >= 2 && phase != TennisPhase.PointOver && Result == null)
        {
            var rt = Loc.T(rallyHits >= 8 ? "tennis.rally_hot" : "tennis.rally", rallyHits);
            var rs = ImGui.CalcTextSize(rt);
            var rp = new Vector2(min.X + ((size.X - rs.X) / 2), min.Y + 8 + rs.Y + 12);
            dl.AddText(rp, rallyHits >= 8 ? Vg.Col(200, 60, 40) : Vg.Col(40, 60, 40), rt);
        }

        // Barra del golpe.
        if (meActive && Result == null)
        {
            var bw = Math.Min(size.X * 0.7f, 360 * s);
            var b0 = new Vector2(min.X + ((size.X - bw) / 2), max.Y - (30 * s));
            var b1 = b0 + new Vector2(bw, 14 * s);
            var serve = phase == TennisPhase.MyServe;
            dl.AddRectFilled(b0, b1, Vg.Col(200, 80, 70), 7);
            var zone = serve ? 0.5f : ZoneHalf;
            var zc = serve ? 0.5f : zoneCenter;
            dl.AddRectFilled(new Vector2(b0.X + (bw * (zc - zone)), b0.Y), new Vector2(b0.X + (bw * (zc + zone)), b1.Y), Vg.Col(110, 200, 100), 7);
            var gold = Math.Min(0.03f, zone * 0.35f);
            dl.AddRectFilled(new Vector2(b0.X + (bw * (zc - gold)), b0.Y), new Vector2(b0.X + (bw * (zc + gold)), b1.Y), Vg.Col(250, 220, 90));

            // Tiempo que queda para devolverla (se acaba = punto perdido).
            if (!serve)
            {
                var left = Math.Clamp(1 - (phaseTime / ReceiveLimit), 0, 1);
                var t0 = new Vector2(b0.X, b1.Y + (4 * s));
                dl.AddRectFilled(t0, t0 + new Vector2(bw, 4 * s), Vg.Col(40, 60, 40, 140), 2);
                dl.AddRectFilled(t0, t0 + new Vector2(bw * left, 4 * s), left > 0.3f ? Vg.Col(240, 240, 220) : Vg.Col(240, 110, 90), 2);
            }
            dl.AddRect(b0, b1, Vg.Col(60, 45, 35), 7, ImDrawFlags.None, 2);
            var mx = b0.X + (bw * barPos);
            dl.AddTriangleFilled(new Vector2(mx - (7 * s), b0.Y - (10 * s)), new Vector2(mx + (7 * s), b0.Y - (10 * s)), new Vector2(mx, b0.Y + (2 * s)), Vg.Col(255, 255, 255));
            dl.AddLine(new Vector2(mx, b0.Y), new Vector2(mx, b1.Y), Vg.Col(255, 255, 255), 3);
            // La pista, partida en líneas centradas encima de la barra.
            var hint = UiKit.WrapToWidth(Loc.T(serve ? "tennis.serve_hint" : "tennis.hit_hint"), size.X - (24 * s));
            var lh = ImGui.GetTextLineHeight();
            var hy = b0.Y - (hint.Count * lh) - (14 * s);
            foreach (var line in hint)
            {
                dl.AddText(new Vector2(min.X + ((size.X - ImGui.CalcTextSize(line).X) / 2), hy), Vg.Col(30, 50, 30), line);
                hy += lh;
            }
        }
        else if (rivalActive && Result == null && Rival?.Peer != null)
        {
            var wait = Loc.T("duo.waiting_rival", Rival.MogName);
            var ws = ImGui.CalcTextSize(wait);
            dl.AddText(new Vector2(min.X + ((size.X - ws.X) / 2), max.Y - (28 * s)), Vg.Col(240, 250, 240), wait);
        }
    }

    private void Racket(ImDrawListPtr dl, Vector2 at, float s, float swing, float side)
    {
        // Cada uno apunta hacia la red (side 1 = el de la izquierda, -1 = el de la derecha); al golpear, la raqueta se echa atrás y vuelve.
        var angle = 0.6f - (swing > 0 ? MathF.Sin((0.35f - swing) / 0.35f * MathF.PI) * 1.8f : 0);
        var dir = new Vector2(MathF.Sin(angle) * side, -MathF.Cos(angle));
        var head = at + (dir * 20 * s);
        dl.AddLine(at, at + (dir * 10 * s), Vg.Col(120, 70, 40), 3 * s);
        dl.AddCircleFilled(head, 9 * s, Vg.Col(250, 250, 245, 120));
        dl.AddCircle(head, 9 * s, Vg.Col(200, 60, 60), 20, 2.5f * s);
    }

    private void DrawHangman(ImDrawListPtr dl, Vector2 min, Vector2 size)
    {
        var s = size.Y / 330f;
        var max = min + size;
        dl.AddRectFilledMultiColor(min, max, Vg.Col(250, 240, 215), Vg.Col(250, 240, 215), Vg.Col(235, 220, 190), Vg.Col(235, 220, 190));
        var floor = min.Y + (size.Y * 0.78f);
        dl.AddRectFilled(new Vector2(min.X, floor), max, Vg.Col(200, 175, 135));

        // Horca con un muñeco moguero (cabeza, pompón, cuerpo, alas y pies).
        var gx = min.X + (size.X * 0.5f) - (40 * s);
        var gy = min.Y + (40 * s);
        var wood = Vg.Col(130, 90, 55);
        var line = 4 * s;
        dl.AddLine(new Vector2(gx - (40 * s), gy + (150 * s)), new Vector2(gx + (40 * s), gy + (150 * s)), wood, line);
        dl.AddLine(new Vector2(gx, gy + (150 * s)), new Vector2(gx, gy), wood, line);
        dl.AddLine(new Vector2(gx, gy), new Vector2(gx + (80 * s), gy), wood, line);
        dl.AddLine(new Vector2(gx, gy + (22 * s)), new Vector2(gx + (22 * s), gy), wood, line);
        var hx = gx + (80 * s);
        var ink = Vg.Col(70, 50, 40);
        if (mistakes >= 1)
            dl.AddLine(new Vector2(hx, gy), new Vector2(hx, gy + (24 * s)), Vg.Col(150, 120, 80), 2 * s);
        if (mistakes >= 2)
        {
            dl.AddCircleFilled(new Vector2(hx, gy + (40 * s)), 16 * s, Vg.Col(255, 252, 245));
            dl.AddCircle(new Vector2(hx, gy + (40 * s)), 16 * s, ink, 24, 2 * s);
        }

        if (mistakes >= 3)
        {
            dl.AddLine(new Vector2(hx + (6 * s), gy + (25 * s)), new Vector2(hx + (14 * s), gy + (12 * s)), ink, 1.5f * s);
            dl.AddCircleFilled(new Vector2(hx + (15 * s), gy + (10 * s)), 5 * s, Vg.Col(230, 70, 80));
        }

        if (mistakes >= 4)
        {
            new Vg(dl, new Vector2(hx, gy + (76 * s)), 1).Ellipse(0, 0, 15 * s, 20 * s, Vg.Col(255, 252, 245), ink, 2 * s);
        }

        if (mistakes >= 5)
            dl.AddTriangleFilled(new Vector2(hx - (14 * s), gy + (66 * s)), new Vector2(hx - (32 * s), gy + (54 * s)), new Vector2(hx - (26 * s), gy + (76 * s)), Vg.Col(170, 120, 200));
        if (mistakes >= 6)
            dl.AddTriangleFilled(new Vector2(hx + (14 * s), gy + (66 * s)), new Vector2(hx + (32 * s), gy + (54 * s)), new Vector2(hx + (26 * s), gy + (76 * s)), Vg.Col(170, 120, 200));
        if (mistakes >= 7)
        {
            dl.AddLine(new Vector2(hx - (6 * s), gy + (94 * s)), new Vector2(hx - (10 * s), gy + (108 * s)), ink, 3 * s);
            dl.AddLine(new Vector2(hx + (6 * s), gy + (94 * s)), new Vector2(hx + (10 * s), gy + (108 * s)), ink, 3 * s);
            dl.AddText(new Vector2(hx - (8 * s), gy + (32 * s)), ink, "x x");
        }

        // Fallos y letras falladas, centrados debajo de la horca (nunca encima del dibujo).
        var usedLetters = string.Join(" ", guessed.Where(c => !word.Contains(c)).OrderBy(c => c));
        var fails = Loc.T("hang.mistakes", mistakes, MaxMistakes) + (usedLetters.Length > 0 ? "   ·   " + Loc.T("hang.used") + " " + usedLetters : string.Empty);
        var failWrap = size.X * 0.56f;
        var failSize = ImGui.CalcTextSize(fails, false, failWrap);
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), new Vector2(min.X + ((size.X - failSize.X) / 2), gy + (158 * s)), Vg.Col(150, 70, 60), fails, failWrap);

        // Los jugadores primero, para que la palabra quede siempre por encima.
        DrawPlayers(dl, min, size, floor, 0.85f * s, 0.13f, 0.87f, myTurn, !myTurn);

        // La palabra, en la franja del suelo y a todo lo ancho: la letra se encoge si la palabra es larga.
        var font = ImGui.GetFont();
        var bandTop = floor + (10 * s);
        var bandH = max.Y - bandTop - (6 * s);
        var slot = Math.Min(34 * s, (size.X - (24 * s)) / Math.Max(1, word.Length));
        var widest = ImGui.CalcTextSize("W").X;
        var k = Math.Clamp(Math.Min((slot * 0.8f) / widest, (bandH * 0.75f) / ImGui.GetFontSize()), 0.7f, 1.6f);
        var fs = ImGui.GetFontSize() * k;
        var wx = min.X + ((size.X - (slot * word.Length)) / 2);
        var wy = bandTop + ((bandH - fs - (4 * s)) / 2);
        dl.AddRectFilled(new Vector2(wx - (8 * s), bandTop - (2 * s)), new Vector2(wx + (slot * word.Length) + (8 * s), bandTop + bandH), Vg.Col(255, 250, 235, 215), 8 * s);
        for (var i = 0; i < word.Length; i++)
        {
            var x = wx + (i * slot);
            dl.AddLine(new Vector2(x + 3, wy + fs), new Vector2(x + slot - 3, wy + fs), ink, 2 * s);
            var show = !Hidden(word[i]) || Result != null;
            if (show)
            {
                var ch = word[i].ToString();
                var cs = ImGui.CalcTextSize(ch) * k;
                dl.AddText(font, fs, new Vector2(x + ((slot - cs.X) / 2), wy), Hidden(word[i]) ? Vg.Col(200, 80, 70) : ink, ch);
            }
        }

        // Puntos.
        var pts = $"{plugin.Service.Sim.Pet.Name}: {myScore}   ·   {Rival?.MogName}: {rivalScore}";
        var ps = ImGui.CalcTextSize(pts);
        var pp = new Vector2(min.X + ((size.X - ps.X) / 2), min.Y + 8);
        dl.AddRectFilled(pp - new Vector2(10, 4), pp + ps + new Vector2(10, 4), Vg.Col(255, 250, 235, 230), 8);
        dl.AddText(pp, Vg.Col(60, 45, 35), pts);
    }

    /// <summary>Lo que va debajo de la escena: teclado del ahorcado y botones.</summary>
    public void DrawControls()
    {
        if (Active != DuoKind.Hangman || Result != null)
        {
            if (Active == DuoKind.Tennis && Result == null)
                ImGui.TextWrapped(Loc.T("tennis.rules"));
            return;
        }

        if (MixedLanguage)
            ImGui.TextColored(new Vector4(1f, 0.82f, 0.35f, 1), Loc.T("hang.lang_mixed"));

        if (!myTurn)
        {
            ImGui.TextWrapped(Loc.T("duo.waiting_rival", Rival?.MogName ?? "Mog"));
            return;
        }

        ImGui.TextWrapped(Loc.T("hang.your_turn"));
        var bw = ImGui.GetFrameHeight() * 1.15f;
        for (var c = 'A'; c <= 'Z'; c++)
        {
            if (c != 'A')
                UiKit.WrapIfNeeded(bw);
            using (ImRaii.Disabled(guessed.Contains(c)))
            {
                if (ImGui.Button(c + "##hl", new Vector2(bw, 0)))
                    Guess(true, c);
            }

            if (c != 'Z')
                ImGui.SameLine();
        }

        ImGui.NewLine();
        ImGui.SetNextItemWidth(Math.Min(200 * ImGuiHelpersScale, ImGui.GetContentRegionAvail().X * 0.6f));
        var enter = ImGui.InputTextWithHint("##solve", Loc.T("hang.solve_hint"), ref solveBuffer, 20, ImGuiInputTextFlags.EnterReturnsTrue);
        ImGui.SameLine();
        if ((ImGui.Button(Loc.T("hang.solve")) || enter) && Clean(solveBuffer).Length > 0)
        {
            Solve(true, solveBuffer);
            solveBuffer = string.Empty;
        }

        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("hang.solve_tip"));
    }

    private static float ImGuiHelpersScale => Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;

    private static void Banner(ImDrawListPtr dl, Vector2 min, Vector2 size, string text, float y)
    {
        var wrap = size.X - 40;
        var ts = ImGui.CalcTextSize(text, false, wrap);
        var c = min + new Vector2(size.X / 2, y);
        var pad = new Vector2(14, 10);
        dl.AddRectFilled(c - (ts / 2) - pad, c + (ts / 2) + pad, Vg.Col(255, 250, 235, 240), 10);
        dl.AddRect(c - (ts / 2) - pad, c + (ts / 2) + pad, Vg.Col(120, 95, 70), 10, ImDrawFlags.None, 2);
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), c - (ts / 2), Vg.Col(60, 45, 35), text, wrap);
    }
}
