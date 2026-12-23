using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>La playa, la colina y el Club del Gran Árbol: lo que pasa al usar sus cosas y lo que se ve a la derecha.</summary>
public sealed partial class MainWindow
{
    private const int EchoCalls = 4;

    private static readonly uint NutmegColor = Vg.Col(196, 112, 62);
    private static readonly uint EchoColor = Vg.Col(116, 150, 190);

    /// <summary>El atlas del cielo está abierto en la pantalla de la derecha.</summary>
    private bool atlasOpen;

    /// <summary>Dónde se abrió el atlas: al irse a otro sitio se guarda solo.</summary>
    private string? atlasAt;

    private void OpenAtlas()
    {
        atlasOpen = true;
        atlasAt = Village.Inside;
    }

    private int nutmegSaid;

    /// <summary>Algo de la playa, la colina o el árbol. Devuelve si era de aquí.</summary>
    private bool OutdoorHappened(TownEvent e)
    {
        switch (e.Kind)
        {
            case "castle":
                CastleSign();
                return true;
            case "surf":
                GameSign("club.sign.surf", MinigameKind.Surf);
                return true;
            case "kites":
                GameSign("club.sign.kites", MinigameKind.Kites);
                return true;
            case "echo":
                Echo();
                return true;
            case "spring":
                SpringSign();
                return true;
            case "hammock":
                HammockSign();
                return true;
            case "camp":
                CampSign();
                return true;
            case "stars":
                SkySign();
                return true;
            case "arrive" when e.Id == TreeRoom:
                Nutmeg(Loc.T(Town.Data.Club.Count == 0 && Town.Data.OutGames == 0 ? "club.hello0" : "club.hello" + (1 + townRng.Next(3)), Sim.Pet.Name));
                return true;
            case "spot" when Village.Inside == TreeRoom:
                TreeSpot(e.Id);
                return true;
            default:
                return false;
        }
    }

    public const string TreeRoom = "treehouse";

    // ---------------- Los carteles ----------------

    private void CastleSign()
    {
        var d = Town.Data;
        if (d.Castle >= TownSim.CastleTop)
        {
            Thought(Loc.T("club.castle_done"));
            return;
        }

        var have = d.Pocket.GetValueOrDefault("shell");
        Note(Loc.T("club.castle", d.Castle, TownSim.CastleTop, TownSim.CastleShells, have));
        if (have < TownSim.CastleShells)
            return;
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Hammer, Loc.T("club.castle_do", TownSim.CastleShells), () =>
            {
                if (!Town.BuildCastle())
                    return;
                Village.CastleGrew();
                Village.Talk.Say(Sim.Pet.Name, MoogleColor, Loc.T("club.castle." + Town.Data.Castle), true);
            }),
            new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }),
        });
    }

    /// <summary>Un cartel que lleva a un juego: primero cuenta de qué va y luego se elige la dificultad.</summary>
    private void GameSign(string text, MinigameKind kind, params TalkOption[] before)
    {
        Note(Loc.T(text));
        var tired = !Sim.CanPlayMinigame;
        var list = before.ToList();
        if (!tired)
            list.AddRange(LevelOptions(kind));
        else
            Village.Talk.Say(Sim.Pet.Name, MoogleColor, Loc.T(Sim.Away ? "res.Away" : "game.tired", Sim.Pet.Name), true);
        list.Add(new TalkOption(FontAwesomeIcon.Times, Loc.T("town.no"), () => { }));
        Village.Talk.Choices(list);
    }

    private TalkOption[] LevelOptions(MinigameKind kind) => Enum.GetValues<GameDifficulty>().Select(d =>
    {
        var level = d;
        return new TalkOption(FontAwesomeIcon.Play, Loc.T("club.play", LevelName(d)), () =>
        {
            Village.Talk.Close();
            games.Start(kind, level);
        });
    }).ToArray();

    private void Echo()
    {
        Village.BlowHorn();
        var (text, first) = Town.Shout();
        Service.Sounds.Play(SoundCue.Play);
        Village.Talk.Begin(null);
        Village.Talk.Say(Sim.Pet.Name, MoogleColor, Loc.T("club.call." + townRng.Next(EchoCalls), Sim.Pet.Name), true);
        Village.Talk.Say(Loc.T("club.echo"), EchoColor, Loc.T("club.echo." + text, Sim.Pet.Name), voice: Game.NeighborVoice.EchoId);
        if (first && Town.Data.Echoes < 5 && !Town.InClub("horn"))
            Village.Talk.Say(string.Empty, BoardColor, Loc.T("club.echo_left", 5 - Town.Data.Echoes));
    }

    private void SkySign()
    {
        var look = new TalkOption(FontAwesomeIcon.Eye, Loc.T("sky.look"), () => Thought(Town.LookAtStars() is { } star ? Loc.T("town.star." + star) : Loc.T("town.star_done")));
        var find = new TalkOption(FontAwesomeIcon.Star, Loc.T("sky.find"), () => GameSign("club.sign.stars", MinigameKind.Stars));
        var atlas = new TalkOption(FontAwesomeIcon.Book, Loc.T("sky.atlas", Town.Data.Sky.Count, SkyCatalog.All.Length), OpenAtlas);
        ReadSign("sky.sign", look, find, atlas);
    }

    // ---------------- El árbol por dentro ----------------

    private void Nutmeg(string text)
    {
        Village.Talk.Begin(null);
        Village.Talk.Say(Loc.T("club.nutmeg"), NutmegColor, text, voice: Game.NeighborVoice.Squirrel);
    }

    private void TreeSpot(string id)
    {
        switch (id)
        {
            case "climb":
                GameSign("club.sign.climb", MinigameKind.Climb);
                break;
            case "shelf" or "shelf2":
                Thought(Loc.T(Town.ClubCount == TownSim.Treasures.Length ? "club.shelf_all" : Town.ClubCount == 0 ? "club.shelf_none" : "club.shelf_some", Town.ClubCount, TownSim.Treasures.Length));
                break;
            default:
                // Una pista del tesoro que está más cerca y, entre medias, cosas suyas.
                if (Town.ClubNext is { } next && nutmegSaid++ % 2 == 0)
                    Nutmeg(Loc.T("club.hint", Loc.T(next.NameKey), Loc.T(next.HowKey, next.Goal)));
                else
                    Nutmeg(Loc.T(Town.ClubNext == null ? "club.chat_all" : "club.chat." + townRng.Next(6), Sim.Pet.Name));
                break;
        }
    }

    private void ClubPanel()
    {
        var all = TownSim.Treasures.Length;
        ImGui.TextColored(Gold, Loc.T("club.name"));
        ImGui.TextColored(Dim, Loc.T("club.about"));
        Bars.Progress(Town.ClubCount / (float)all, new Vector2(ImGui.GetContentRegionAvail().X, 14 * S), Vg.Col(230, 170, 80), Loc.T("club.count", Town.ClubCount, all));

        Section(Loc.T("club.up"), FontAwesomeIcon.ArrowUp);
        if (!Sim.CanPlayMinigame)
            ImGui.TextColored(Bad, Loc.T(Sim.Away ? "res.Away" : "game.tired", Sim.Pet.Name));
        GameCards(new[] { MinigameKind.Climb }, 262, 1);

        Section(Loc.T("club.treasures"), FontAwesomeIcon.Gem);
        using var grid = Cards("##club", 250, 3);
        if (!grid.Open)
            return;
        foreach (var c in TownSim.Treasures)
        {
            var got = Town.InClub(c.Id);
            using var card = grid.Next(got);
            card.Body(54 * S, 0, () => ArtBox(54 * S, v => ClubArt(v, c.Id, got), 52), () =>
            {
                ImGui.TextColored(got ? Good : Gold, got ? Loc.T(c.NameKey) : Loc.T("club.hidden"));
                ImGui.TextWrapped(Loc.T(c.HowKey, c.Goal));
                if (!got)
                    Bars.Progress(Town.ClubProgress(c) / (float)c.Goal, new Vector2(ImGui.GetContentRegionAvail().X, 10 * S), Vg.Col(120, 190, 220), $"{Town.ClubProgress(c)}/{c.Goal}");
            });
        }
    }

    private void ClubArt(Vg v, string id, bool got)
    {
        if (got)
            ClubPainter.Treasure(v, id, Time);
        else
            ClubPainter.Missing(v, Time, 0);
    }

    // ---------------- El atlas ----------------

    private void AtlasPanel()
    {
        if (IconButton(FontAwesomeIcon.ArrowLeft, Loc.T("sky.back")))
        {
            atlasOpen = false;
            return;
        }

        var found = Town.Data.Sky;
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("sky.title"));
        ImGui.TextColored(Dim, Loc.T("sky.about"));
        Bars.Progress(found.Count / (float)SkyCatalog.All.Length, new Vector2(ImGui.GetContentRegionAvail().X, 14 * S), Vg.Col(120, 140, 230), Loc.T("sky.count", found.Count, SkyCatalog.All.Length));
        ImGui.Spacing();
        using var grid = Cards("##atlas", 190, 4);
        if (!grid.Open)
            return;
        foreach (var f in SkyCatalog.All)
        {
            var got = found.Contains(f.Id);
            using var card = grid.Next(got);
            if (!card.Visible)
                continue;
            var size = new Vector2(card.Inner, card.Inner * 0.62f);
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            SkyCard(ImGui.GetWindowDrawList(), pos, size, f, got);
            using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
            ImGui.TextColored(got ? Gold : Dim, got ? Loc.T(f.NameKey) : Loc.T("sky.unknown"));
            if (got)
                ImGui.TextUnformatted(Loc.T(f.LoreKey));
        }
    }

    /// <summary>Un trozo de cielo con su constelación, o solo sus estrellas sueltas si aún no se ha encontrado.</summary>
    private void SkyCard(ImDrawListPtr dl, Vector2 pos, Vector2 size, SkyFigure f, bool got)
    {
        var max = pos + size;
        dl.PushClipRect(pos, max, true);
        dl.AddRectFilledMultiColor(pos, max, Vg.Col(26, 32, 76), Vg.Col(34, 36, 88), Vg.Col(86, 72, 138), Vg.Col(70, 64, 130));
        var v = new Vg(dl, pos + (size / 2), size.Y / 104);
        var seed = Array.IndexOf(SkyCatalog.All, f) * 40;
        for (var i = 0; i < 26; i++)
            v.Circle((ScenePainter.Rnd(seed + i, 81) - 0.5f) * 170, (ScenePainter.Rnd(seed + i, 82) - 0.5f) * 104, 0.5f + (ScenePainter.Rnd(i, 83) * 0.8f), Vg.Col(214, 222, 255, 90 + (int)(80 * MathF.Abs(MathF.Sin(Time + i)))));
        if (got)
            ClubPainter.Figure(v, f, 1, Vg.Col(255, 236, 160), Time);
        else
            v.Text(-6, -14, "?", Vg.Col(190, 200, 250, 210), 28);
        dl.PopClipRect();
        PictureFrame(dl, pos, max);
    }

    // ---------------- En la calle ----------------

    /// <summary>Lo que queda hoy en la playa y en la colina, y sus juegos. Solo sale lo que ya se ha abierto.</summary>
    private void OutdoorSection()
    {
        var beach = Town.Has("bridge");
        var hill = Town.Has("stairs");
        if (!beach && !hill)
            return;
        Section(Loc.T(beach && hill ? "club.section" : beach ? "town.zone.beach" : "town.zone.hill"), FontAwesomeIcon.UmbrellaBeach);
        var d = Town.Data;
        var rows = new List<(string Id, Action<Vg> Art, string Text, float Part, string Count, Vector2 Go)>();
        if (beach)
        {
            rows.Add(("dig", v => ScenePainter.Pickup(v.At(new Vector2(0, 14), 0, 1.5f), "shell", 0), Loc.T("club.do.dig"), d.Digs.Count(p => p.Done) / (float)TownSim.DigsPerDay, $"{d.Digs.Count(p => p.Done)}/{TownSim.DigsPerDay}", d.Digs.FirstOrDefault(p => !p.Done)?.At ?? TownMap.Castle));
            rows.Add(("castle", v => ClubPainter.Treasure(v, "flag", Time), Loc.T("club.do.castle"), d.Castle / (float)TownSim.CastleTop, $"{d.Castle}/{TownSim.CastleTop}", TownMap.Castle));
            rows.Add(("hammock", v => RestArt(v, "hammock", Time), Loc.T("rest.do.hammock", RestCatalog.HammockMin, RestCatalog.HammockMax), 1 - (float)(Town.HammockWait / RestCatalog.HammockHours), Town.HammockWait > 0 ? GardenView.GardenTime(Town.HammockWait) : Loc.T("rest.ready"), TownMap.Hammock));
            rows.Add(("camp", v => RestArt(v, "camp", Time), Loc.T("rest.do.camp", RestCatalog.FireEnergy, RestCatalog.FireBranches), Town.FireDone ? 1 : 0, Town.FireDone ? "1/1" : "0/1", TownMap.Camp));
        }

        if (hill)
        {
            rows.Add(("fluff", v => ClubPainter.Treasure(v, "fluff", Time), Loc.T("club.do.fluff"), d.Fluffs.Count(p => p.Done) / (float)TownSim.FluffsPerDay, $"{d.Fluffs.Count(p => p.Done)}/{TownSim.FluffsPerDay}", d.Fluffs.FirstOrDefault(p => !p.Done)?.At ?? TownMap.Kites));
            rows.Add(("echo", v => ClubPainter.Treasure(v, "horn", Time), Loc.T("club.do.echo"), Town.DidToday("echo") ? 1 : 0, Town.DidToday("echo") ? "1/1" : "0/1", TownMap.Echo));
            rows.Add(("sky", v => ClubPainter.Treasure(v, "globe", Time), Loc.T("club.do.sky"), d.Sky.Count / (float)SkyCatalog.All.Length, $"{d.Sky.Count}/{SkyCatalog.All.Length}", TownMap.Telescope));
            rows.Add(("tree", v => ClubPainter.Treasure(v, "acorn", Time), Loc.T("club.do.tree"), Town.ClubCount / (float)TownSim.Treasures.Length, $"{Town.ClubCount}/{TownSim.Treasures.Length}", TownMap.TreeDoor));
        }

        if (Town.Has(RestCatalog.Spring))
            rows.Add(("spring", v => RestArt(v, "spring", Time), Loc.T("rest.do.spring", (int)RestCatalog.SpringEnergy), 1 - (Town.SoakLeft / RestCatalog.SpringEnergy), $"{(int)MathF.Round(RestCatalog.SpringEnergy - Town.SoakLeft)}/{(int)RestCatalog.SpringEnergy}", TownMap.WorkSpots[RestCatalog.Spring].At()));

        var go = Loc.T("town.go_there");
        using (var grid = Cards("##outdoors", 250, 3))
        {
            foreach (var row in rows)
            {
                if (!grid.Open)
                    break;
                using var id = ImRaii.PushId(row.Id);
                using var card = grid.Next();
                card.Body(46 * S, SideWidth(go), () => ArtBox(46 * S, row.Art, 52), () =>
                {
                    ImGui.TextColored(Gold, row.Text);
                    Bars.Progress(row.Part, new Vector2(ImGui.GetContentRegionAvail().X, 10 * S), row.Part >= 1 ? Vg.Col(120, 196, 100) : Vg.Col(120, 190, 220), row.Count);
                }, () =>
                {
                    if (row.Part >= 1 && row.Id is "dig" or "fluff" or "echo")
                        SideDone();
                    else if (SideButton(go))
                        GoToPlace(row.Id, row.Go);
                });
            }
        }

        if (hill && IconButton(FontAwesomeIcon.Book, Loc.T("sky.atlas", d.Sky.Count, SkyCatalog.All.Length)))
            OpenAtlas();
        ImGui.Spacing();
        GameCards(OutdoorOpen, 262, 3);
    }

    /// <summary>Los juegos de fuera que ya se pueden jugar.</summary>
    private MinigameKind[] OutdoorOpen => Minigames.Outdoor.Where(k => Town.OutdoorOpen(k.ToString().ToLowerInvariant())).ToArray();

    private void GoToPlace(string id, Vector2 at)
    {
        Village.Talk.Close();
        Village.WalkToSpot(id, at);
    }
}
