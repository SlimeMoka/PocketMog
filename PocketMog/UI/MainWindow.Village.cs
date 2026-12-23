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

/// <summary>El pueblo en el que se pasea: la escena de la izquierda y lo que pasa al hablar, entrar o usar algo.</summary>
public sealed partial class MainWindow
{
    /// <summary>Pestaña de «El pueblo» dentro del menú Pueblo.</summary>
    private const int VillageSub = 4;

    /// <summary>Pestaña del puerto: solo existe con el puente de la playa hecho.</summary>
    private const int HarborSub = 6;

    private readonly Random townRng = new();
    private TownView? townView;
    private TownConcert? concert;

    /// <summary>Vecino al que se le está eligiendo un regalo (la pantalla de la derecha enseña lo que hay).</summary>
    private string? giftFor;

    private TownView Village => townView ??= new TownView(plugin);

    private TownSim Town => Sim.Town;

    /// <summary>Se está viendo el pueblo a la izquierda, en vez de la casa. De aventura, dormido o en el huevo, no.</summary>
    private bool TownOnScreen => tab == TownTab && (townSub == VillageSub || (townSub == HarborSub && Sea.Open)) && Town.CanWalk;

    private void DrawVillageScene(Vector2 size, float dt)
    {
        if (voyage != null)
        {
            Service.MarkBusy();
            DrawVoyage(size, dt);
            return;
        }

        if (rest != null)
        {
            Service.MarkBusy();
            DrawRest(size, dt);
            return;
        }

        if (concert != null)
        {
            Service.MarkBusy();
            concert.Draw(size);
            if (concert.Over || concert.Quit)
                EndConcert();
            return;
        }

        if (puzzle != null)
        {
            Service.MarkBusy();
            puzzle.Draw(size);
            if (puzzle.Over)
                EndPuzzle();
            return;
        }

        Village.Big = Config.TownBig;
        Village.Draw(size);
        if (Village.BigClicked)
        {
            Config.TownBig = !Config.TownBig;
            Config.Save();
        }

        while (Village.Events.Count > 0)
            TownHappened(Village.Events.Dequeue());
        while (Town.News.Count > 0)
            Tell(Town.News.Dequeue());
        if (giftFor != null && Village.Talk.With != giftFor)
            giftFor = null;
    }

    // ---------------- Salir al pueblo ----------------

    /// <summary>Por qué no puede salir ahora al pueblo (nulo: puede).</summary>
    private string? TownBlocked => Sim.Away ? Loc.T("town.go_away") : Sim.Pet.Sleeping ? Loc.T("town.go_asleep") : null;

    /// <summary>De su casa o de su huerto, a la calle.</summary>
    private void GoToTown(string from)
    {
        tab = TownTab;
        townSub = VillageSub;
        Village.StepOut(from);
        Service.Sounds.Play(SoundCue.Click);
    }

    /// <summary>El botón de salir al pueblo, en la casa. Devuelve si el ratón está encima.</summary>
    private bool TownExit(Vector2 min, Vector2 size, bool hovered, float below)
    {
        var r = WorldHud.TownRect(min, size, below);
        var over = hovered && WorldHud.Inside(ImGui.GetMousePos(), r);
        WorldHud.DrawTown(ImGui.GetWindowDrawList(), r, over, TownBlocked);
        if (over && TownBlocked == null && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            GoToTown("home");
        return over;
    }

    // ---------------- Avisos ----------------

    private void Tell(TownNews n)
    {
        var who = n.Who == null ? string.Empty : TownText.Name(n.Who);
        var what = n.Key switch
        {
            "work" => Loc.T("town.w." + n.Item),
            "set" when MuseumCatalog.Set(n.Item ?? string.Empty) is { } s => TownText.Set(s),
            "heart_gift" => Loc.T("item." + n.Item),
            "duo" => TaleName(n.Item!),
            "club" => Loc.T("club.t." + n.Item),
            "sky" => Loc.T("sky." + n.Item),
            "pick" when n.Item == "shards" => Loc.T("town.shards"),
            "pick" when n.Item != null => Loc.T("town.count." + n.Item, n.Amount),
            _ => n.Item ?? string.Empty,
        };
        var text = Loc.T(n is { Key: "pick", Nuts: 0 } ? n.Item == "shards" ? "town.news.pick_shards" : "town.news.pick_item" : "town.news." + n.Key, who, n.Amount, what);
        var pay = new List<string>();
        if (n.Nuts > 0)
            pay.Add(Loc.T(n.Nuts == 1 ? "town.pay.nut" : "town.pay.nuts", n.Nuts));
        if (n.Stamps > 0)
            pay.Add(Loc.T(n.Stamps == 1 ? "town.pay.stamp" : "town.pay.stamps", n.Stamps));
        if (pay.Count > 0)
            text += " " + string.Join(", ", pay) + ".";
        var (color, icon) = n.Key switch
        {
            "heart" or "heart_max" or "heart_gift" => (Vg.Col(255, 130, 160), FontAwesomeIcon.Heart),
            "work" => (Vg.Col(255, 200, 100), FontAwesomeIcon.Hammer),
            "story" or "story_end" or "duo" => (StoryColor, FontAwesomeIcon.BookOpen),
            "pick" or "pick_bond" => (Vg.Col(255, 190, 150), FontAwesomeIcon.CodeBranch),
            "case" => (CaseColor, FontAwesomeIcon.Search),
            "club" => (Vg.Col(240, 180, 100), FontAwesomeIcon.Tree),
            "sky" => (Vg.Col(170, 180, 255), FontAwesomeIcon.Star),
            "fluff" => (Vg.Col(190, 230, 160), FontAwesomeIcon.Leaf),
            "museum_gift" or "set" => (Vg.Col(140, 210, 250), FontAwesomeIcon.Landmark),
            _ => (Vg.Col(255, 220, 120), FontAwesomeIcon.Gift),
        };
        Village.Toast(text, color, icon);
        Service.Sounds.Play(n.Key is "heart" or "heart_max" or "work" or "story_end" or "duo" or "case" or "set" or "museum_gift" or "club" ? SoundCue.Celebrate : SoundCue.Coin);
    }

    // ---------------- Lo que pasa en el pueblo ----------------

    private void TownHappened(TownEvent e)
    {
        if (OutdoorHappened(e) || HarborHappened(e))
            return;
        switch (e.Kind)
        {
            case "arrive":
                if (TownView.HostOf(e.Id) == TownMap.Stallkeeper)
                    Village.Welcome(TownMap.Stallkeeper, VendorHello);
                else if (TownView.HostOf(e.Id) is { } away && (!Village.Present(away) || Village.Dozing(away)))
                    Village.Toast(Loc.T(Village.Present(away) ? "town.dozing" : "town.away", TownText.Name(away), Village.WhereIs(away)), Vg.Col(255, 214, 110), Village.Present(away) ? FontAwesomeIcon.Moon : FontAwesomeIcon.Bell);
                else if (TownView.HostOf(e.Id) is { } host)
                    Village.Welcome(host, Fill(TownTalk.Pick(host, TownMap.Building(e.Id)!.Kind == TownKind.House || host == SeaCatalog.Sailor ? "casa" : "actividad")));
                break;
            case "left":
                giftFor = null;
                break;
            case "gate":
                TownGate(e.Id);
                break;
            case "talk":
                TalkTo(e.Id);
                break;
            case "spot":
                TownSpot(e.Id);
                break;
            case "found" when Town.ErrandOf(e.Id) is { State: ErrandState.Ready }:
                Village.Toast(Loc.T("town.found_all", TownText.Name(e.Id)), Vg.Col(140, 220, 130), FontAwesomeIcon.CheckCircle);
                Service.Sounds.Play(SoundCue.Celebrate);
                break;
            case "piece" when Town.StoryDone(e.Id):
                Village.Toast(Loc.T("town.found_all", TownText.Name(TaleCatalog.Owner(e.Id))), StoryColor, FontAwesomeIcon.BookOpen);
                Service.Sounds.Play(SoundCue.Celebrate);
                break;
            case "look":
                LookAtPlace(e.Id);
                break;
            case "clue" when int.TryParse(e.Id, out var clue):
                SeeClue(clue);
                break;
            case "fix":
                FixThing(e.Id);
                break;
            case "wish":
                TownWish();
                break;
            case "stagehere":
                ReadSign("town.sign.stage", new TalkOption(FontAwesomeIcon.Music, Loc.T("town.stage_play"), () => StartConcert(ConcertSongs.All[townRng.Next(2)].Id, true)));
                break;
            case "clock":
                Note(Loc.T("town.sign.clock", GameClock.Format(GameClock.EorzeaHour), GameClock.RealNow.ToString("HH:mm")));
                break;
            case "statue":
                Note(Loc.T("town.sign.statue", Sim.Pet.Name));
                break;
            case "bell":
                Village.RingBell();
                Service.Sounds.PlayNote(5);
                break;
            case "bottle":
                if (Town.OpenBottle() is { } bottle)
                    Note(Loc.T("town.bottle." + bottle, Sim.Pet.Name));
                break;
            case "sign":
                Note(Loc.T("town.sign." + e.Id));
                break;
        }
    }

    private static readonly uint BoardColor = Vg.Col(158, 112, 72);

    /// <summary>Un cartel, un papel... algo que se lee y no lo dice nadie.</summary>
    private void Note(string text)
    {
        Village.Talk.Begin(null);
        Village.Talk.Say(string.Empty, BoardColor, text);
    }

    private void ReadSign(string key, params TalkOption[] options)
    {
        Note(Loc.T(key));
        Village.Talk.Choices(options.Append(new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { })));
    }

    private uint MoogleColor => Vg.Col(196, 140, 60);

    /// <summary>Algo que piensa o dice tu moogle.</summary>
    private void Thought(string text)
    {
        Village.Talk.Begin(null);
        Village.Talk.Say(Sim.Pet.Name, MoogleColor, text, true);
    }

    private void TownGate(string id)
    {
        switch (id)
        {
            case "home":
                tab = HomeTab;
                break;
            case "garden":
                OpenGarden(GrowSub);
                break;
            case "lake":
                townSub = LakePlaceSub;
                break;
            case "woods":
                townSub = WoodsPlaceSub;
                break;
            case "farm":
                if (Farm.Open)
                    townSub = FarmSub;
                else
                    Note(Loc.T("farm.gate_closed", FarmSim.GardenLevel, Garden.Level));
                break;
        }
    }

    /// <summary>Algo de una habitación: los muebles de las casas, los mostradores, las estanterías y las vitrinas.</summary>
    private void TownSpot(string id)
    {
        var room = Village.Inside;
        if (room == null)
            return;
        if (id.StartsWith("set:", StringComparison.Ordinal))
        {
            museumJump = id[4..];
            return;
        }

        if (TownView.HostOf(room) is not { } host)
            return;
        if (host == TownMap.Stallkeeper)
        {
            LookAtWares(id);
            return;
        }

        if (room == "forge" && id == "stock")
        {
            LookAtSmithShelf();
            return;
        }

        if (OfHarbor(host) && id != "serve")
            Thought(Loc.T($"sea.see.{id}"));
        else if (id.StartsWith("obj", StringComparison.Ordinal))
            Thought(Fill(TownTalk.Pick(host, "objeto" + id[3..])));
        else if (id == "shelf")
            Thought(Loc.T($"town.see.{room}.{townRng.Next(2)}"));
        else if (room == "theatre")
            Songs();
        else
            TalkTo(host);
    }

    private void TownWish()
    {
        if (Town.DidToday("wish"))
        {
            Thought(Loc.T("town.wish_done"));
            return;
        }

        ReadSign("town.sign.fountain", new TalkOption(FontAwesomeIcon.Star, Loc.T("town.wish_do"), () =>
        {
            if (Town.Wish())
            {
                Village.Talk.Say(Sim.Pet.Name, MoogleColor, Loc.T("town.wish." + townRng.Next(6)), true);
                Service.Sounds.Play(SoundCue.Coin);
            }
            else
            {
                Village.Talk.Say(Sim.Pet.Name, MoogleColor, Loc.T("town.wish_poor"), true);
            }
        }));
    }

    // ---------------- Conversaciones ----------------

    private string Fill(string text, string? v = null, string? w = null, string? o = null, string? c = null)
        => text.Replace("{m}", Sim.Pet.Name).Replace("{v}", v ?? string.Empty).Replace("{w}", w ?? string.Empty).Replace("{o}", Start(text, "{o}") ? Upper(o ?? string.Empty) : o ?? string.Empty).Replace("{c}", c ?? string.Empty);

    /// <summary>Lo que se cambia va al empezar una frase, así que lleva mayúscula.</summary>
    private static bool Start(string text, string mark)
    {
        var before = text[..Math.Max(0, text.IndexOf(mark, StringComparison.Ordinal))].TrimEnd(' ', '¡', '¿');
        return before.Length == 0 || before[^1] is '.' or '!' or '?';
    }

    private void Speak(string nb, string text, bool mine = false)
    {
        if (mine)
            Village.Talk.Say(Sim.Pet.Name, MoogleColor, text, true);
        else
            Village.Talk.Say(TownText.Name(nb), TownView.ColorOf(nb), text);
    }

    private void Speak(string nb, IEnumerable<TalkLine> lines)
    {
        foreach (var l in lines)
            Speak(l.By ?? nb, Fill(l.Text), l.Who == 'M');
    }

    /// <summary>Empieza a hablar con un vecino: saludo, lo que se le trae, lo que ya está hecho y qué se le puede decir.</summary>
    private void TalkTo(string nb)
    {
        giftFor = null;
        if (nb == TownMap.Stallkeeper)
        {
            TalkToVendor();
            return;
        }

        if (OfHarbor(nb))
        {
            TalkAtHarbor(nb);
            return;
        }

        Village.Talk.Begin(nb);
        var seen = Town.Data.TalksToday.GetValueOrDefault(nb);
        Town.Greet(nb);
        var brought = Town.Deliver(nb);

        // Los rompecabezas y las preguntas esperan a que se elija hacerlos: si no, no habría forma de charlar de otra cosa.
        var turn = TownSim.TalesOf(nb).FirstOrDefault(id => Town.StoryOf(id).Active && Town.StoryDone(id) && Town.StepOf(id).Goal is not (StoryGoal.Order or StoryGoal.Riddle));
        if (Town.ErrandOf(nb) is { State: ErrandState.Ready } done)
        {
            Speak(nb, Fill(TownTalk.Pick(nb, "recado_gracias")));
            Town.FinishErrand(done);
        }
        else if (turn == null && Town.TaleFor(nb) == null)
        {
            Speak(nb, Fill(Greeting(nb, seen)));
        }

        foreach (var (from, what) in brought)
            Handed(nb, from, what);

        // Lo que sabe de la historia de otro, o la suya, que sigue.
        if (Town.TaleFor(nb) is { } tale)
        {
            TellTale(tale, nb);
            return;
        }

        if (turn != null)
        {
            if (Village.Talk.Open)
                Village.Talk.Then(() => StoryTurn(turn));
            else
                StoryTurn(turn);
            return;
        }

        Village.Talk.Choices(TalkOptions(nb));
    }

    /// <summary>Se le da a un vecino lo que se le traía de parte de otro.</summary>
    private void Handed(string nb, string from, string what)
    {
        var name = TownText.Name(from);
        var e = Town.ActiveErrands.FirstOrDefault(x => x.Neighbor == from);
        switch (what)
        {
            case "caliente" or "frio":
                Speak(nb, Loc.T("town.bring_hot", name), true);
                Speak(nb, Loc.T((what == "frio" ? "town.hot_cold." : "town.hot_ok.") + townRng.Next(3), name));
                break;
            case "cambia" when e != null:
                Speak(nb, Loc.T("town.bring_swap", name, ErrandCount(e)), true);
                Speak(nb, Loc.T("town.swap_ok." + townRng.Next(3), name));
                break;
            case "pide" when e != null:
                Speak(nb, Loc.T("town.ask_swap", name), true);
                Speak(nb, Loc.T("town.swap_need." + townRng.Next(3), ErrandCount(e), Town.Data.Pocket.GetValueOrDefault(e.Item)));
                break;
            default:
                Speak(nb, Loc.T(what == "recibe" ? "town.bring_parcel" : "town.bring_word", name), true);
                Speak(nb, Fill(TownTalk.Pick(nb, what), name));
                break;
        }
    }

    private string Greeting(string nb, int seen)
    {
        if (seen >= 8)
            return TownTalk.Pick(nb, "repetida");

        // Con la historia acabada, a veces se acuerda de algo que decidisteis.
        if (!OfHarbor(nb) && Town.StoryOver(nb) && townRng.Next(6) == 0)
        {
            var chapter = 1 + townRng.Next(TownCatalog.Chapters);
            if (Town.StoryOf(nb).Picks.TryGetValue(chapter, out var pick) && Echo(nb, chapter, pick) is { } echo)
                return echo;
        }

        var hour = ScenePainter.Hour;
        var sections = new List<string> { "hola", "hola", hour is >= 6 and < 12 ? "hola_manana" : hour is >= 12 and < 20 ? "hola_tarde" : "hola_noche" };
        if (Town.Hearts(nb) >= TownCatalog.FriendHearts)
            sections.AddRange(new[] { "hola_amigo", "hola_amigo" });
        if (Service.Raining && Village.Inside == null)
            sections.Add("lluvia");
        if (Village.Inside?.StartsWith("house_", StringComparison.Ordinal) == true)
            sections.Add("casa");
        sections.Add(Seasons.Now switch { Season.Spring => "primavera", Season.Summer => "verano", Season.Autumn => "otono", _ => "invierno" });
        return TownTalk.Pick(nb, sections.ToArray());
    }

    /// <summary>Vuelve a preguntar qué más, después de algo.</summary>
    private void TalkMenu(string nb)
    {
        Speak(nb, Loc.T("town.more." + townRng.Next(6), Sim.Pet.Name));
        Village.Talk.Choices(TalkOptions(nb));
    }

    private List<TalkOption> TalkOptions(string nb)
    {
        if (OfHarbor(nb))
            return HarborOptions(nb);
        var list = new List<TalkOption>();
        void Add(FontAwesomeIcon icon, string text, Action act) => list.Add(new TalkOption(icon, text, act));
        Add(FontAwesomeIcon.Comments, Loc.T("town.opt.chat"), () => Chat(nb));
        if (Village.Inside is { } room && TownView.HostOf(room) == nb)
            HostOptions(nb, room, Add);
        if (Garden.TodayOrders.Select((o, i) => (Order: o, Index: i)).FirstOrDefault(x => x.Order.Neighbor == nb && !x.Order.Done) is { Order: not null } order && Garden.CanDeliver(order.Order))
            Add(FontAwesomeIcon.ClipboardCheck, Loc.T("town.opt.order"), () => HandOrder(nb, order.Index));
        if (Town.ErrandOf(nb) is { } e)
            Add(e.State == ErrandState.Offered ? FontAwesomeIcon.Exclamation : FontAwesomeIcon.Tasks, Loc.T(e.State == ErrandState.Offered ? "town.opt.errand" : "town.opt.errand_on"), () => AskErrand(nb, e));
        foreach (var tale in TownSim.TalesOf(nb))
        {
            if (Town.StoryReady(tale))
                Add(TaleCatalog.Duo(tale) == null ? FontAwesomeIcon.BookOpen : FontAwesomeIcon.UserFriends, TaleCatalog.Duo(tale) == null ? Loc.T("town.opt.story", TaleName(tale), Town.StoryOf(tale).Chapter) : TaleName(tale), () => BeginStory(tale));
            else if (Town.StoryOf(tale).Active)
                Add(FontAwesomeIcon.BookOpen, StoryLine(tale), () => WaitStory(tale));
        }

        if (Town.CaseVictim == nb)
            Add(FontAwesomeIcon.Search, CaseName(Town.Data.Case!), Town.Data.Case!.Active ? () => TalkCase(nb) : () => BeginCase(nb));
        if (Town.WitnessOf(nb) is { } clue)
            Add(FontAwesomeIcon.Search, Loc.T("case.opt_ask", CaseName(Town.Data.Case!)), () => AskWitness(nb, clue));
        if (!Town.Gifted(nb))
            Add(FontAwesomeIcon.Gift, Loc.T("town.opt.gift"), () => AskGift(nb));
        Add(FontAwesomeIcon.DoorOpen, Loc.T("town.opt.bye"), () => Speak(nb, Fill(TownTalk.Pick(nb, "adios"))));
        return list;
    }

    /// <summary>Una charla: a veces un chisme, casi siempre una escenita con sus respuestas.</summary>
    private void Chat(string nb)
    {
        var talked = Town.Data.TalksToday.GetValueOrDefault(nb);
        if (talked > 0 && talked % 4 == 3)
        {
            Speak(nb, Fill(TownTalk.Pick(nb, talked >= 11 ? "repetida" : "cotilleo")));
            Town.Chatted(nb, null);
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        var night = ScenePainter.Hour is < 6 or >= 20;
        if (TownTalk.Scene(nb, Town.Data.Heard, Town.Hearts(nb), night, Service.Raining, Seasons.Now, Town.Data.Works) is not { } scene)
        {
            TalkMenu(nb);
            return;
        }

        Speak(nb, scene.Lines);
        Town.Chatted(nb, scene.Id);
        if (scene.Choices.Length == 0)
        {
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        Village.Talk.Choices(scene.Choices.Select(c => new TalkOption(FontAwesomeIcon.CommentDots, Fill(c.Text), () =>
        {
            Speak(nb, c.Reply);
            Village.Talk.Then(() => TalkMenu(nb));
        })));
    }

    private void HandOrder(string nb, int index)
    {
        var o = Garden.TodayOrders[index];
        if (Garden.Deliver(index) != GardenResult.Ok)
        {
            TalkMenu(nb);
            return;
        }

        Speak(nb, Loc.T("town.order_here"), true);
        Speak(nb, Loc.T("order.thanks_" + nb));
        Village.Toast(Loc.T(o.Stamps == 1 ? "order.reward_1" : "order.reward", o.Nuts, o.Stamps), Vg.Col(255, 220, 120), FontAwesomeIcon.ClipboardCheck);
        Town.AddBond(nb, 10);
        Village.Talk.Then(() => TalkMenu(nb));
    }

    // ---------------- Recados ----------------

    private string ErrandCount(ErrandData e) => Loc.T("town.count." + e.Item, e.Need);

    private void AskErrand(string nb, ErrandData e)
    {
        if (e.State != ErrandState.Offered)
        {
            Speak(nb, Fill(TownTalk.Pick(nb, "recado_espera")));
            Speak(nb, ErrandGoal(e), true);
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        var (section, v, w, o, c) = e.Kind switch
        {
            ErrandKind.Parcel => ("recado_paquete", TownText.Name(e.To[0]), null, null, null),
            ErrandKind.Gossip => ("recado_charlar", TownText.Name(e.To[0]), TownText.Name(e.To[^1]), null, null),
            ErrandKind.Lost => ("recado_perdido", null, null, TownText.Lost(e), null),
            ErrandKind.Gather => ("recado_recoger", null, null, null, ErrandCount(e)),
            ErrandKind.Trail => ("recado_rastro", null, null, TownText.Lost(e), null),
            ErrandKind.Repair => ("recado_reparar", null, null, null, ErrandCount(e)),
            ErrandKind.Hide => ("recado_esconder", null, null, null, null),
            ErrandKind.Hot => ("recado_caliente", TownText.Name(e.To[0]), null, null, null),
            ErrandKind.Swap => ("recado_trueque", TownText.Name(e.To[0]), null, null, ErrandCount(e)),
            _ => ("recado_pollito", (string?)null, (string?)null, (string?)null, (string?)null),
        };
        Speak(nb, Fill(TownTalk.Pick(nb, section), v, w, o, c));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Check, Loc.T("town.accept"), () =>
            {
                Town.AcceptErrand(e);
                Speak(nb, Loc.T("town.go." + townRng.Next(4), Sim.Pet.Name));
                Village.Toast(ErrandGoal(e), Vg.Col(255, 214, 110), FontAwesomeIcon.Tasks);
                Village.Talk.Then(() => TalkMenu(nb));
            }),
            new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => TalkMenu(nb)),
        });
    }

    /// <summary>Lo que hay que hacer en un recado, en una frase.</summary>
    private string ErrandGoal(ErrandData e) => e.State == ErrandState.Ready
        ? Loc.T("town.goal.back", TownText.Name(e.Neighbor))
        : e.Kind switch
        {
            ErrandKind.Parcel => Loc.T("town.goal.parcel", string.Join(", ", e.To.Select(TownText.Name))),
            ErrandKind.Gossip => Loc.T("town.goal.gossip", string.Join(", ", e.To.Select(TownText.Name))),
            ErrandKind.Lost => Loc.T("town.goal.lost", TownText.Lost(e)),
            ErrandKind.Gather => Loc.T("town.goal.gather", ErrandCount(e), e.Got, e.Need),
            ErrandKind.Trail => Loc.T("town.goal.trail", TownText.Lost(e), e.Got, e.Need),
            ErrandKind.Repair => Loc.T("town.goal.repair." + e.Item, ErrandCount(e), Math.Min(e.Need, Town.Data.Pocket.GetValueOrDefault(e.Item)), e.Need),
            ErrandKind.Hide => Loc.T("town.goal.hide", e.Got, e.Need),
            ErrandKind.Hot => Loc.T(Town.Heat(e) > 0 ? "town.goal.hot" : "town.goal.cold", string.Join(", ", e.To.Select(TownText.Name))),
            ErrandKind.Swap => Loc.T("town.goal.swap", string.Join(", ", e.To.Select(TownText.Name)), ErrandCount(e), Math.Min(e.Need, Town.Data.Pocket.GetValueOrDefault(e.Item)), e.Need),
            _ => Loc.T("town.goal.chick", e.Got, e.Need),
        };

    // ---------------- Regalos ----------------

    private void AskGift(string nb)
    {
        giftFor = nb;
        Speak(nb, Loc.T(Town.GiftOptions().Count == 0 ? "town.gift_none" : "town.gift_ask"));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Undo, Loc.T("town.later"), () =>
            {
                giftFor = null;
                TalkMenu(nb);
            }),
        });
    }

    private void GiveGift(string nb, GiftOption gift)
    {
        giftFor = null;
        if (Town.Give(nb, gift) is not { } taste)
            return;
        Village.Talk.Begin(nb);
        Speak(nb, Fill(TownTalk.Pick(nb, taste switch { GiftTaste.Love => "regalo_encanta", GiftTaste.Like => "regalo_gusta", _ => "regalo_normal" })));
        Village.Talk.Then(() => TalkMenu(nb));
        if (taste == GiftTaste.Love)
            Service.Sounds.Play(SoundCue.Celebrate);
        Village.Toast(Loc.T("town.gift_" + taste, TownText.Name(nb)), Vg.Col(255, 130, 160), FontAwesomeIcon.Heart);
    }

    // ---------------- Lo de cada negocio, hablando ----------------

    private void HostOptions(string nb, string room, Action<FontAwesomeIcon, string, Action> add)
    {
        switch (room)
        {
            case "kitchen":
                add(FontAwesomeIcon.Utensils, Loc.T("town.opt.plate"), () => AskPlate(nb));
                break;
            case "post":
                add(FontAwesomeIcon.Box, Loc.T("town.opt.parcels"), () => AskParcels(nb));
                break;
            case "theatre":
                add(FontAwesomeIcon.Music, Loc.T("town.opt.concert"), Songs);
                break;
            case "hall" or "forge" or "museum":
                add(room switch { "hall" => FontAwesomeIcon.Hammer, "forge" => FontAwesomeIcon.FistRaised, _ => FontAwesomeIcon.Landmark }, Loc.T("town.opt." + room), () =>
                {
                    Speak(nb, Fill(TownTalk.Pick(nb, "actividad")));
                    Speak(nb, Loc.T("town.see_right." + room));
                });
                if (room == "forge")
                    add(FontAwesomeIcon.Store, Loc.T("town.opt.stock"), () =>
                    {
                        forgeMode = StockMode;
                        Speak(nb, Loc.T("town.smith.show." + townRng.Next(SmithShows)));
                        Village.Talk.Then(() => TalkMenu(nb));
                    });
                break;
            case "house_mogtaro":
                add(FontAwesomeIcon.Scroll, Loc.T("town.opt.contract"), () => AskContract(nb));
                break;
            case "house_kupalo":
                add(FontAwesomeIcon.Question, Loc.T("town.opt.quiz"), () => AskQuiz(nb, true));
                break;
        }
    }

    private void AskPlate(string nb)
    {
        var dish = Loc.T("item." + Town.PlateOfDay.Dish);
        if (Town.DidToday("plate"))
        {
            if (!Town.DidToday("guess"))
            {
                AskGuess(nb);
                return;
            }

            Speak(nb, Fill(TownTalk.Pick(nb, "actividad_hecha")));
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        Speak(nb, Loc.T("town.plate", dish, TownSim.PlateNuts));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Utensils, Loc.T("town.plate_eat", TownSim.PlateNuts), () =>
            {
                if (!Town.EatPlate())
                {
                    Speak(nb, Loc.T("town.plate_poor"));
                    Village.Talk.Then(() => TalkMenu(nb));
                    return;
                }

                Service.Sounds.Play(SoundCue.Celebrate);
                Speak(nb, Loc.T("town.plate_yum." + townRng.Next(4)), true);
                AskGuess(nb);
            }),
            new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => TalkMenu(nb)),
        });
    }

    private void AskGuess(string nb)
    {
        var (options, right) = Town.PlateGuess;
        Speak(nb, Loc.T("town.plate_guess", Loc.T("item." + Town.PlateOfDay.Dish)));
        Village.Talk.Choices(options.Select((o, i) => new TalkOption(FontAwesomeIcon.Carrot, IngredientName(o), () =>
        {
            var ok = Town.Guess(i) == true;
            Speak(nb, Loc.T(ok ? "town.plate_right" : "town.plate_wrong", IngredientName(options[right])));
            Village.Talk.Then(() => TalkMenu(nb));
        })));
    }

    private void AskParcels(string nb)
    {
        if (Town.Data.Parcels.Count > 0)
        {
            Speak(nb, Loc.T("town.parcels_on", string.Join(", ", Town.Data.Parcels.Select(TownText.Name))));
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        if (Town.ParcelsLeft == 0)
        {
            Speak(nb, Fill(TownTalk.Pick(nb, "actividad_hecha")));
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        Speak(nb, Fill(TownTalk.Pick(nb, "actividad")));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Box, Loc.T("town.parcels_take", Town.ParcelsLeft), () =>
            {
                GrabParcels();
                Speak(nb, Loc.T("town.parcels_on", string.Join(", ", Town.Data.Parcels.Select(TownText.Name))));
                Village.Talk.Then(() => TalkMenu(nb));
            }),
            new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => TalkMenu(nb)),
        });
    }

    private void GrabParcels()
    {
        if (Town.TakeParcels() > 0)
            Service.Sounds.Play(SoundCue.Click);
    }

    private void AskContract(string nb)
    {
        if (Town.ContractReady)
        {
            Town.FinishContract();
            Speak(nb, Loc.T("town.contract_done", Sim.Pet.Name));
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        var (what, need) = Town.Contract;
        if (Town.Data.ContractOn)
        {
            Speak(nb, Loc.T("town.contract_on", Loc.T("town.contract." + what, need), Town.ContractGot, need));
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        if (!Town.ContractFree)
        {
            Speak(nb, Fill(TownTalk.Pick(nb, "actividad_hecha")));
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        Speak(nb, Fill(TownTalk.Pick(nb, "actividad")));
        Speak(nb, Loc.T("town.contract_ask", Loc.T("town.contract." + what, need), TownCatalog.ContractNuts, TownCatalog.ContractShards));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Check, Loc.T("town.contract_sign"), () =>
            {
                Town.TakeContract();
                Speak(nb, Loc.T("town.go." + townRng.Next(4), Sim.Pet.Name));
                Village.Talk.Then(() => TalkMenu(nb));
            }),
            new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => TalkMenu(nb)),
        });
    }

    private void AskQuiz(string nb, bool first)
    {
        if (!Town.QuizOpen)
        {
            if (first)
                Speak(nb, Fill(TownTalk.Pick(nb, "actividad_hecha")));
            else
                Speak(nb, Loc.T("town.quiz_end." + Town.Data.QuizHits, Sim.Pet.Name));
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        var q = Town.Question;
        if (first)
            Speak(nb, Fill(TownTalk.Pick(nb, "actividad")));
        string Option(string key) => key.StartsWith("neighbor.", StringComparison.Ordinal) ? TownText.Name(key["neighbor.".Length..]) : Loc.T(key);
        Speak(nb, Loc.T("town.quiz_n", Town.Data.QuizStep + 1, TownCatalog.QuizPerDay) + " " + Loc.T(q.Key, Loc.T(q.SubjectKey)));
        Village.Talk.Choices(q.OptionKeys.Select((o, i) => new TalkOption(FontAwesomeIcon.Question, Option(o), () =>
        {
            var ok = Town.Answer(i);
            Service.Sounds.Play(ok ? SoundCue.Coin : SoundCue.Click);
            Speak(nb, ok ? Loc.T("town.quiz_right." + townRng.Next(4)) : Loc.T("town.quiz_wrong." + townRng.Next(4), Option(q.OptionKeys[q.Right])));
            Village.Talk.Then(() => AskQuiz(nb, false));
        })));
    }

    // ---------------- Conciertos ----------------

    private bool SongOpen(SongDef s) => Town.Hearts("momimo") >= s.Hearts;

    private void Songs()
    {
        const string nb = "momimo";
        if (Village.Talk.With != nb)
            Village.Talk.Begin(nb);
        Speak(nb, Fill(TownTalk.Pick(nb, Town.DidToday("concert") ? "actividad_hecha" : "actividad")));
        Village.Talk.Choices(ConcertSongs.All.Where(SongOpen).Select(s => new TalkOption(FontAwesomeIcon.Music, Loc.T(s.NameKey), () => StartConcert(s.Id)))
            .Append(new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => { })));
    }

    private void StartConcert(string song, bool plaza = false)
    {
        Village.Talk.Close();
        concert = new TownConcert(plugin, ConcertSongs.Get(song), plaza ? Village : null);
    }

    private void EndConcert()
    {
        var c = concert!;
        concert = null;
        if (c.Quit)
            return;
        Town.Concert(c.Score);
        const string nb = "momimo";
        Village.Talk.Begin(nb);
        Speak(nb, Loc.T("town.concert.end" + (c.Score >= 90 ? 3 : c.Score >= 65 ? 2 : c.Score >= 35 ? 1 : 0), Sim.Pet.Name));
        Speak(nb, Loc.T("town.concert.result", c.Score, c.Best, Town.Data.ConcertBest));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Redo, Loc.T("town.concert.again"), () => StartConcert(c.Song.Id, c.Outdoors)),
            new TalkOption(FontAwesomeIcon.Check, Loc.T("town.concert.enough"), () => Speak(nb, Fill(TownTalk.Pick(nb, "adios")))),
        });
        Service.Sounds.Play(SoundCue.Celebrate);
    }
}
