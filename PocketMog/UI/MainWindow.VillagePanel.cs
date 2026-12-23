using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>La pantalla de la derecha mientras se pasea: qué hay por hacer, el mapa, y lo de cada casa y cada negocio.</summary>
public sealed partial class MainWindow
{
    private static readonly Vector4 HeartColor = new(1f, 0.58f, 0.72f, 1);

    private void DrawVillagePanel()
    {
        if (!Town.CanWalk)
        {
            ImGui.TextWrapped(Loc.T(Sim.IsEgg ? "town.no_egg" : Sim.Away ? "town.no_away" : "town.no_asleep", Sim.Pet.Name));
            if (!Sim.IsEgg && !Sim.Away && IconButton(FontAwesomeIcon.Sun, Loc.T("act.wake")))
                Show(Sim.ToggleSleep());
            ImGui.Spacing();
            DrawPlaces();
            return;
        }

        Town.EnsureDay();
        PocketRow();
        if (giftFor is { } nb)
        {
            GiftPicker(nb);
            return;
        }

        atlasOpen &= atlasAt == Village.Inside;
        if (atlasOpen)
        {
            AtlasPanel();
            return;
        }

        if (Village.Inside is not { } room)
        {
            StreetPanel();
            return;
        }

        if (TownRooms.WingOf(room) is { } wing)
        {
            RoomButtons("town.back");
            WingPanel(wing);
            return;
        }

        RoomButtons(room == "bazaar" ? "town.bz.leave" : "town.exit");
        switch (room)
        {
            case "bazaar": BazaarPanel(); break;
            case "kitchen": KitchenPanel(); break;
            case "post": PostPanel(); break;
            case "theatre": TheatrePanel(); break;
            case "hall": HallPanel(); break;
            case "forge": ForgePanel(); break;
            case "museum": MuseumPanel(); break;
            case TreeRoom: ClubPanel(); break;
            case "cabin": CabinPanel(); break;
            case "conch": ConchPanel(); break;
            default: HousePanel(TownView.HostOf(room)!); break;
        }
    }

    // ---------------- Piezas comunes ----------------

    /// <summary>Un dibujo pequeño con su cantidad al lado; al señalarlo dice qué es.</summary>
    private void Chip(Action<Vg> art, string text, string tip, ref float used)
    {
        var size = 24 * S;
        var gap = 9 * S;
        var width = size + (4 * S) + ImGui.CalcTextSize(text).X;
        if (used > 0 && used + width + gap <= ImGui.GetContentRegionAvail().X)
        {
            ImGui.SameLine(0, gap);
            used += width + gap;
        }
        else
        {
            used = width;
        }

        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, size));
        var dl = ImGui.GetWindowDrawList();
        Slot(dl, pos, pos + new Vector2(size), false, 6);
        art(new Vg(dl, pos + new Vector2(size / 2), size / 40));
        dl.AddText(pos + new Vector2(size + (4 * S), (size - ImGui.GetTextLineHeight()) / 2), ImGui.GetColorU32(ImGuiCol.Text), text);
        if (ImGui.IsItemHovered())
            WrapTip(tip);
    }

    /// <summary>«3 ramas», «1 pluma»: la cantidad con su nombre, para que se entienda sin señalarlo.</summary>
    private static string PocketText(int n, string id) => $"{n} {(n == 1 ? Loc.T("town.pk." + id).ToLowerInvariant() : Loc.T("town.pks." + id))}";

    /// <summary>Lo que lleva encima del pueblo: ramas, piedras, flores, plumas, conchas y esquirlas de la fragua.</summary>
    private void PocketRow()
    {
        var used = 0f;
        foreach (var kind in TownCatalog.Pickups)
        {
            var id = kind;
            Chip(v => ScenePainter.Pickup(v.At(new Vector2(0, 14), 0, 1.35f), id, 0), PocketText(Town.Data.Pocket.GetValueOrDefault(id), id), Loc.T("town.pk." + id) + "\n" + Loc.T("town.pocket_tip"), ref used);
        }

        Chip(Shard, $"{Town.Data.Shards} {Loc.T(Town.Data.Shards == 1 ? "town.shard_one" : "town.shard_many")}", Loc.T("town.shards") + "\n" + Loc.T("town.shards_tip"), ref used);
        ImGui.Spacing();
    }

    /// <summary>Esquirla de la fragua.</summary>
    private static void Shard(Vg v)
    {
        var col = Vg.Col(120, 206, 240);
        var line = Vg.Col(44, 74, 110);
        v.Poly(new Vector2[] { new(-3, -15), new(9, -6), new(6, 13), new(-7, 12), new(-11, -3) }, col, line, 1.8f);
        v.Poly(new Vector2[] { new(-3, -15), new(1, -2), new(-11, -3) }, Vg.Lighten(col, 0.5f), line, 1.1f);
        v.Poly(new Vector2[] { new(1, -2), new(9, -6), new(6, 13) }, Vg.Darken(col, 0.18f), line, 1.1f);
        v.Star(9, -13, 4, Vg.Col(255, 255, 255));
    }

    private void RoomButtons(string key)
    {
        if (IconButton(FontAwesomeIcon.DoorOpen, Loc.T(key)))
            Village.Leave();
        if (Village.Inside is { } room)
        {
            // El dueño, aunque no esté (se le llama y viene), y las visitas que haya.
            var people = Village.Guests.ToList();
            if (TownView.HostOf(room) is { } host)
                people.Insert(0, host);
            var used = ImGui.GetItemRectSize().X;
            foreach (var who in people)
            {
                var text = Loc.T(Village.Present(who) ? "town.talk_to" : "town.call", TownText.Name(who));
                var wide = ImGui.CalcTextSize(text).X + (44 * S);
                if (used + wide < ImGui.GetContentRegionAvail().X)
                    ImGui.SameLine();
                else
                    used = 0;
                used += wide;
                if (IconButton(Village.Present(who) ? FontAwesomeIcon.CommentDots : FontAwesomeIcon.Bell, text) && !Village.Talk.Open)
                    TalkTo(who);
            }
        }

        ImGui.Spacing();
    }

    /// <summary>Carita de un vecino en un cuadro.</summary>
    private void NeighborHead(string id, float size, bool happy = true)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        HeadAt(ImGui.GetWindowDrawList(), pos, size, id, happy);
    }

    private void HeadAt(ImDrawListPtr dl, Vector2 pos, float size, string id, bool happy)
    {
        var nb = TownView.Neighbor(id);
        var max = pos + new Vector2(size);
        var round = 8 * S * (Classic ? 0.5f : 1);
        dl.AddRectFilled(pos, max, NeighborPainter.Colors(id).Wall, round);
        dl.PushClipRect(pos + new Vector2(1.5f * S), max - new Vector2(1.5f * S), true);
        if (id == SeaCatalog.Nurse)
        {
            PaissaPainter.Nurse(new Vg(dl, new Vector2(pos.X + (size / 2), max.Y + (size * 0.36f)), size / 44), false, Time, false);
        }
        else
        {
            var pose = MogPose.Neutral;
            pose.Eyes = happy ? Eyes.Happy : Eyes.Open;
            pose.Mouth = Mouth.Smile;
            MogPainter.Draw(new Vg(dl, new Vector2(pos.X + (size / 2), max.Y + (size * 0.42f)), size / 58), TownView.LookOf(nb), pose, Time);
        }

        dl.PopClipRect();
        dl.AddRect(pos, max, TownView.ColorOf(id), round, ImDrawFlags.None, 2 * S);
    }

    /// <summary>Corazones con un vecino y, al señalarlos, cuánto falta para el siguiente.</summary>
    private void HeartRow(string nb)
    {
        // Los diez en una fila si caben; si no, en dos de cinco.
        var line = ImGui.GetTextLineHeight();
        var wide = ImGui.GetContentRegionAvail().X;
        var cols = wide >= line * 0.8f * TownCatalog.MaxHearts ? TownCatalog.MaxHearts : TownCatalog.MaxHearts / 2;
        var size = MathF.Min(line, wide / cols);
        var rows = TownCatalog.MaxHearts / cols;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size * cols, size * rows));
        var hearts = Town.Hearts(nb);
        for (var i = 0; i < rows; i++)
        {
            // En una fila ya llena no late ninguno: late el último que se ha ganado.
            var full = hearts - (i * cols);
            NeedPainter.Hearts(ImGui.GetWindowDrawList(), pos + new Vector2(0, i * size), size, full, cols, Time);
        }

        if (ImGui.IsItemHovered())
            WrapTip(hearts >= TownCatalog.MaxHearts ? Loc.T("town.hearts_full", TownText.Name(nb)) : Loc.T("town.hearts_tip", hearts, TownCatalog.MaxHearts, (int)(Town.ToNextHeart(nb) * 100)));
    }

    private void GoTo(string building)
    {
        Village.Talk.Close();
        Village.WalkTo(building);
    }

    private void GoToNeighbor(string nb)
    {
        // Si está en la misma habitación, se habla con él sin salir a buscarlo.
        if (Village.Present(nb) && !Village.Dozing(nb))
        {
            TalkTo(nb);
            return;
        }

        Village.Talk.Close();
        Village.WalkToNeighbor(nb);
    }

    // ---------------- La calle ----------------

    private void StreetPanel()
    {
        // Con un caso entre manos, el cuaderno va primero.
        var solving = Town.Data.Case is { Active: true };
        if (solving)
            CaseSection();
        Section(Loc.T("town.todo"), FontAwesomeIcon.Tasks);
        TodoCards();
        if (!solving)
            CaseSection();
        Section(Loc.T("town.map"), FontAwesomeIcon.Map);
        TownMapBox();
        OutdoorSection();
        DrawPlaces();
    }

    /// <summary>Quién tiene algo que pedir y lo que está a medias, con un botón para ir hasta allí.</summary>
    private void TodoCards()
    {
        var list = new List<(string Who, string Title, string Text, bool Done, Action? Go)>();
        foreach (var nb in OrderCatalog.Neighbors)
        {
            var e = Town.ErrandOf(nb.Id);
            if (e is { State: ErrandState.Active or ErrandState.Ready })
                list.Add((nb.Id, Loc.T("town.errand_of", nb.Name), ErrandGoal(e), e.State == ErrandState.Ready, ErrandGo(e)));
            foreach (var tale in TownSim.TalesOf(nb.Id).Where(id => Town.StoryOf(id).Active))
                list.Add((nb.Id, TaleName(tale), StepCount(tale) + StoryGoalText(tale), Town.StoryDone(tale), StoryGo(tale)));
            if (e is { State: ErrandState.Offered })
                list.Add((nb.Id, nb.Name, Loc.T("town.wants_help"), false, null));
            foreach (var tale in TownSim.TalesOf(nb.Id).Where(Town.StoryReady))
                list.Add((nb.Id, nb.Name, TaleCatalog.Duo(tale) == null ? Loc.T("town.wants_tell", TaleName(tale), Town.StoryOf(tale).Chapter) : Loc.T("town.wants_duo", TaleName(tale)), false, null));
        }

        foreach (var p in Town.Data.Parcels)
            list.Add((p, Loc.T("town.parcel_for", TownText.Name(p)), Loc.T("town.parcel_go"), false, null));
        if (Town.Data.ContractOn)
        {
            var (what, need) = Town.Contract;
            list.Add(("mogtaro", Loc.T("town.contract_t"), Town.ContractReady ? Loc.T("town.goal.back", TownText.Name("mogtaro")) : Loc.T("town.contract." + what, need) + $" ({Town.ContractGot}/{need})", Town.ContractReady, null));
        }

        if (list.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("town.todo_none"));
            return;
        }

        var go = Loc.T("town.go_there");
        using var grid = Cards("##todo", 250);
        if (!grid.Open)
            return;
        // Una tarjeta por vecino, con todo lo suyo junto; primero, lo que ya se puede entregar.
        foreach (var group in list.GroupBy(x => x.Who).OrderByDescending(g => g.Any(x => x.Done)))
        {
            var who = group.Key;
            var done = group.Any(x => x.Done);
            using var id = ImRaii.PushId(who);
            using var card = grid.Next(done);
            card.Body(
                38 * S,
                SideWidth(go),
                () => NeighborHead(who, 38 * S, done),
                () =>
                {
                    var last = string.Empty;
                    foreach (var (_, title, text, ready, _) in group)
                    {
                        if (title != last)
                            ImGui.TextColored(Gold, title);
                        last = title;
                        ImGui.TextColored(ready ? Good : Dim, text);
                    }
                },
                () =>
                {
                    if (!SideButton(go, true, done))
                        return;

                    // Si con el vecino no hay nada que hablar aún, directo a lo que falta.
                    if (!done && group.All(x => x.Go != null))
                        group.First().Go!();
                    else
                        GoToNeighbor(who);
                });
        }
    }

    /// <summary>«Paso 2 de 3: », si el capítulo tiene varios.</summary>
    private string StepCount(string tale)
    {
        var n = TaleCatalog.Chapter(tale, Town.StoryOf(tale).Chapter).Steps.Length;
        return n < 2 ? string.Empty : Loc.T("town.step", Town.StoryOf(tale).Step + 1, n) + " ";
    }

    /// <summary>Adónde lleva el botón de un recado o de una historia (nulo: con quien lo ha pedido).</summary>
    private Action? ErrandGo(ErrandData e) => e.State != ErrandState.Active ? null : e.Kind switch
    {
        ErrandKind.Parcel or ErrandKind.Gossip or ErrandKind.Hot or ErrandKind.Swap when e.To.Count > 0 => () => GoToNeighbor(e.To[0]),
        ErrandKind.Repair => () => GoToThing("fix", e.Neighbor),
        ErrandKind.Trail => () => GoToThing("errand", e.Neighbor),
        _ => null,
    };

    private Action? StoryGo(string tale) => Town.StoryDone(tale) ? null : Town.StepOf(tale) switch
    {
        { Goal: StoryGoal.Talk, Who: { } who } => () => GoToNeighbor(who),
        { Goal: StoryGoal.Look } => () => GoToThing("look", tale),
        _ => null,
    };

    /// <summary>Plano pequeño del pueblo: pulsar en un sitio lleva al moogle hasta allí.</summary>
    private float MapWide => Sea.Open ? TownMap.Width : TownMap.Shore;

    private void TownMapBox()
    {
        var w = ImGui.GetContentRegionAvail().X;
        var k = w / MapWide;
        var h = Math.Max(TownMap.Height * k, 92 * S);
        var ky = h / TownMap.Height;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##townmap", new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var clicked = ImGui.IsItemClicked();
        var mouse = ImGui.GetMousePos();
        var dl = ImGui.GetWindowDrawList();
        var works = Town.Data.Works;
        Vector2 P(float x, float y) => pos + new Vector2(x * k, y * ky);
        dl.PushClipRect(pos, pos + new Vector2(w, h), true);
        TownMapGround(dl, P, k, ky);

        TownBuilding? over = null;
        var best = 15 * S;
        var places = TownMap.Buildings.Where(b => b.Kind != TownKind.Port || Sea.Open).ToList();
        foreach (var b in places)
        {
            var c = P(b.X, b.Y - 40);
            var d = Vector2.Distance(mouse, c);
            if (hovered && d < best)
                (over, best) = (b, d);
        }

        foreach (var b in places)
        {
            TownMapHouse(dl, b, P(b.X, b.Y - 40), Math.Clamp(k / (0.12f * S), 0.72f, 1.35f) * S * (over == b ? 1.25f : 1), over == b);
        }

        // Los vecinos que andan por la calle y tu moogle.
        foreach (var nb in Sea.Open ? OrderCatalog.Neighbors.Append(OrderCatalog.Sailor) : OrderCatalog.Neighbors)
        {
            var mark = Town.Mark(nb.Id) != null;
            if (Village.SpotOf(nb.Id) is { } at)
            {
                dl.AddCircleFilled(P(at.X, at.Y), 3.6f * S, mark ? Vg.Col(255, 206, 80) : Vg.Col(255, 255, 255), 12);
                dl.AddCircle(P(at.X, at.Y), 3.6f * S, TownView.ColorOf(nb.Id), 12, 1.8f * S);
            }
        }

        var me = P(Village.Street.X, Village.Street.Y);
        var hop = MathF.Abs(MathF.Sin(Time * 3)) * 3 * S;
        dl.AddTriangleFilled(me + new Vector2(-4 * S, (-7 * S) - hop), me + new Vector2(4 * S, (-7 * S) - hop), me - new Vector2(0, hop), Vg.Col(226, 60, 70));
        dl.AddCircleFilled(me - new Vector2(0, (10 * S) + hop), 5 * S, Vg.Col(226, 60, 70), 16);
        dl.AddCircleFilled(me - new Vector2(0, (10 * S) + hop), 2 * S, Vg.Col(255, 255, 255), 12);
        dl.PopClipRect();
        PictureFrame(dl, pos, pos + new Vector2(w, h));
        if (over is { } o)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            WrapTip(TownText.Room(o.Id) + "\n" + Loc.T("town.map_go"));
            if (clicked)
                GoTo(o.Id);
        }

        ImGui.Spacing();
    }

    /// <summary>El terreno del plano: la colina, el pueblo con sus calles, el río, la playa y los árboles, con nieve en invierno.</summary>
    private void TownMapGround(ImDrawListPtr dl, Func<float, float, Vector2> p, float k, float ky)
    {
        var works = Town.Data.Works;
        var winter = Seasons.Now == Season.Winter;
        var grass = Seasons.Now switch { Season.Winter => Vg.Col(226, 234, 240), Season.Autumn => Vg.Col(190, 186, 112), Season.Summer => Vg.Col(150, 198, 112), _ => Vg.Col(158, 206, 128) };
        var road = winter ? Vg.Col(204, 200, 204) : Vg.Col(232, 214, 180);
        var edge = Vg.Darken(road, 0.24f);
        var ink = Vg.Col(84, 62, 58);

        // Lo que aún no se ha abierto se ve apagado.
        uint Shut(uint col, string work) => works.Contains(work) ? col : Vg.Mix(col, Vg.Col(112, 112, 124), 0.6f);
        void Box(float x0, float y0, float x1, float y1, uint col, float round = 0) => dl.AddRectFilled(p(x0, y0), p(x1, y1), col, round);

        Box(0, 0, MapWide, 1000, grass);
        for (var i = 0; i < 26; i++)
        {
            var at = p(860 + ((i * 947) % 2420), 90 + ((i * 389) % 880));
            Oval(dl, at, new Vector2(150 * k, 34 * ky), Vg.WithAlpha(Vg.Lighten(grass, 0.3f), 0.35f));
        }

        Box(0, 0, TownMap.CliffX, 1000, Shut(Vg.Lighten(grass, 0.16f), "stairs"));
        Box(TownMap.CliffX, 0, TownMap.CliffX + TownMap.CliffW, 1000, Vg.Col(150, 130, 118));
        dl.AddLine(p(TownMap.CliffX, 0), p(TownMap.CliffX, 1000), winter ? Vg.Col(250, 252, 255) : Vg.Col(120, 160, 92), 2 * S);
        for (var y = 40f; y < 1000; y += 90)
            dl.AddLine(p(TownMap.CliffX + 6, y), p(TownMap.CliffX + TownMap.CliffW - 6, y + 24), Vg.Col(112, 96, 90), S);

        // La playa y el mar.
        const float bank = TownMap.RiverX + TownMap.RiverW;
        Box(bank, 0, MapWide, 1000, Shut(Vg.Col(246, 226, 178), "bridge"));
        var sea = Shut(Vg.Col(92, 178, 218), "bridge");
        Box(bank, TownMap.SeaY, MapWide, 1000, sea);
        for (var i = 0; i < (MapWide - bank - 60) / 90; i++)
        {
            var x = bank + 40 + (i * 90);
            dl.AddLine(p(x, TownMap.SeaY + (MathF.Sin((Time * 1.4f) + i) * 8)), p(x + 90, TownMap.SeaY + (MathF.Sin((Time * 1.4f) + i + 1) * 8)), Vg.Col(255, 255, 255, 210), 1.8f * S);
            var y = TownMap.SeaY + 70 + ((i * 83) % 160);
            dl.AddLine(p(x + 10, y), p(x + 52, y), Vg.Lighten(sea, 0.4f), S);
        }

        Box(TownMap.Pier.X, TownMap.SeaY - 30, TownMap.Pier.Y, TownMap.PierEnd, Shut(Vg.Col(176, 124, 80), "bridge"));
        if (Sea.Open)
        {
            // El muelle del puerto, el faro y la barca amarrada.
            Box(TownMap.Dock.X, TownMap.SeaY - 30, TownMap.Dock.Y, TownMap.PierEnd, Vg.Col(176, 124, 80));
            for (var y = TownMap.SeaY - 10; y < TownMap.PierEnd; y += 40)
                dl.AddLine(p(TownMap.Dock.X, y), p(TownMap.Dock.Y, y), Vg.Col(128, 84, 54), S);
            var lamp = p(TownMap.Lighthouse.X, TownMap.Lighthouse.Y - 60);
            for (var i = 0; i < 4; i++)
                dl.AddRectFilled(lamp + (new Vector2(-3.4f + (i * 0.3f), 8 - (i * 5)) * S), lamp + (new Vector2(3.4f - (i * 0.3f), 13 - (i * 5)) * S), i % 2 == 0 ? Vg.Col(226, 78, 74) : Vg.Col(255, 250, 240));
            dl.AddCircleFilled(lamp - new Vector2(0, 9 * S), 3 * S, Vg.Col(255, 226, 120), 14);
            dl.AddCircle(lamp - new Vector2(0, 9 * S), 3 * S, ink, 14, 1.2f * S);
            if (Sea.Ready)
                BoatPainter.Whole(new Vg(dl, p(TownMap.Boat.X, TownMap.Boat.Y), 0.16f * S), Sea.Look, SeaCatalog.Parts.Length, Time);
        }

        // El río, con sus reflejos bajando.
        var river = Vg.Col(108, 188, 226);
        Box(TownMap.RiverX, 0, bank, 1000, river);
        dl.AddLine(p(TownMap.RiverX, 0), p(TownMap.RiverX, 1000), Vg.Col(76, 140, 176), 1.4f * S);
        dl.AddLine(p(bank, 0), p(bank, 1000), Vg.Col(76, 140, 176), 1.4f * S);
        for (var i = 0; i < 7; i++)
        {
            var y = ((i * 150) + (Time * 30)) % 1040;
            dl.AddLine(p(TownMap.RiverX + 28 + ((i * 41) % 60), y - 34), p(TownMap.RiverX + 28 + ((i * 41) % 60), y), Vg.Col(220, 244, 255, 220), 1.3f * S);
        }

        // Las calles, con su borde, y la plaza.
        foreach (var grow in new[] { 9f, 0f })
        {
            var col = grow > 0 ? edge : road;
            foreach (var (x0, x1, y0, y1) in TownMap.Roads)
                Box(x0 - grow, y0 - grow, x1 + grow, y1 + (grow * 1.6f), col, 3 * S);
            for (var i = 0; i + 1 < TownMap.Yard.Length; i++)
                dl.AddLine(p(TownMap.Yard[i].X, TownMap.Yard[i].Y), p(TownMap.Yard[i + 1].X, TownMap.Yard[i + 1].Y), col, (26 + (grow * 2)) * k);
            Oval(dl, p(TownMap.Plaza.X, TownMap.Plaza.Y), new Vector2((200 + grow) * k, (150 + grow) * ky), col);
        }

        Oval(dl, p(TownMap.Plaza.X, TownMap.Plaza.Y), new Vector2(140 * k, 104 * ky), 0, Vg.WithAlpha(edge, 0.7f));
        if (works.Contains("stairs"))
        {
            Box(TownMap.CliffX - 30, TownMap.Stairs.X, TownMap.CliffX + 70, TownMap.Stairs.Y, Vg.Col(214, 204, 194));
            for (var x = TownMap.CliffX - 20; x < TownMap.CliffX + 70; x += 22)
                dl.AddLine(p(x, TownMap.Stairs.X), p(x, TownMap.Stairs.Y), Vg.Col(140, 126, 120), S);
        }

        if (works.Contains("bridge"))
        {
            Box(TownMap.RiverX - 26, TownMap.Bridge.X, bank + 26, TownMap.Bridge.Y, Vg.Col(186, 132, 84), 2 * S);
            for (var x = TownMap.RiverX - 16; x < bank + 26; x += 24)
                dl.AddLine(p(x, TownMap.Bridge.X), p(x, TownMap.Bridge.Y), Vg.Col(128, 84, 54), S);
        }

        if (works.Contains("fountain"))
        {
            dl.AddCircleFilled(p(TownMap.Plaza.X, TownMap.Plaza.Y), 4.4f * S, Vg.Col(236, 232, 228), 18);
            dl.AddCircleFilled(p(TownMap.Plaza.X, TownMap.Plaza.Y), 3 * S, river, 18);
        }

        // Los árboles, con su sombra.
        foreach (var t in TownMap.Props)
        {
            if (t.Size < 60)
                continue;
            var r = Math.Clamp(t.Size * k * 0.36f, 2.6f * S, 9 * S);
            var at = p(t.X, t.Y - 30);
            var leaf = t.Kind switch
            {
                "sakura" => winter ? Vg.Col(214, 206, 214) : Vg.Col(246, 176, 200),
                "fir" => Vg.Col(76, 134, 98),
                "palm" => Vg.Col(112, 178, 92),
                _ => Seasons.Now switch { Season.Winter => Vg.Col(200, 206, 214), Season.Autumn => Vg.Col(226, 142, 70), _ => Vg.Col(104, 168, 88) },
            };
            if ((t.X < TownMap.CliffX && !works.Contains("stairs")) || (t.X > bank && !works.Contains("bridge")))
                leaf = Vg.Mix(leaf, Vg.Col(112, 112, 124), 0.55f);
            Oval(dl, at + new Vector2(r * 0.2f, r * 0.9f), new Vector2(r, r * 0.4f), Vg.Col(40, 40, 50, 60));
            if (t.Kind == "fir")
            {
                dl.AddTriangleFilled(at + new Vector2(-r, r), at + new Vector2(r, r), at - new Vector2(0, r * 1.5f), leaf);
                dl.AddTriangle(at + new Vector2(-r, r), at + new Vector2(r, r), at - new Vector2(0, r * 1.5f), Vg.WithAlpha(ink, 0.7f), S);
                if (winter)
                    dl.AddTriangleFilled(at + new Vector2(-r * 0.4f, -r * 0.5f), at + new Vector2(r * 0.4f, -r * 0.5f), at - new Vector2(0, r * 1.5f), Vg.Col(252, 254, 255));
                continue;
            }

            dl.AddCircleFilled(at, r, leaf, 16);
            dl.AddCircle(at, r, Vg.WithAlpha(ink, 0.7f), 16, S);
            dl.AddCircleFilled(at - new Vector2(r * 0.3f, r * 0.35f), r * 0.42f, winter ? Vg.Col(252, 254, 255) : Vg.Lighten(leaf, 0.3f), 12);
        }
    }

    private static void Oval(ImDrawListPtr dl, Vector2 at, Vector2 r, uint fill, uint line = 0) => new Vg(dl, at, 1).Ellipse(0, 0, r.X, r.Y, fill, line, 1.2f * S);

    /// <summary>Una casita del plano: tejado del color de quien vive en ella y, si es un sitio al que ir, su dibujo delante.</summary>
    private static void TownMapHouse(ImDrawListPtr dl, TownBuilding b, Vector2 c, float s, bool over)
    {
        var col = b.Owner != null ? TownView.ColorOf(b.Owner) : Vg.Col(92, 150, 92);
        var ink = over ? Vg.Col(255, 255, 255) : Vg.Col(70, 46, 46);
        Oval(dl, c + (new Vector2(0, 8) * s), new Vector2(10, 3) * s, Vg.Col(40, 30, 40, 70));
        if (b.Kind == TownKind.Stall)
        {
            // Un puesto: dos palos, el mostrador y el toldo a rayas.
            foreach (var x in new[] { -7.4f, 7.4f })
                dl.AddLine(c + (new Vector2(x, -4) * s), c + (new Vector2(x, 8) * s), Vg.Col(124, 82, 54), 1.8f * s);
            dl.AddRectFilled(c + (new Vector2(-8, 2) * s), c + (new Vector2(8, 8) * s), Vg.Col(196, 136, 84), 1.2f * s);
            dl.AddRect(c + (new Vector2(-8, 2) * s), c + (new Vector2(8, 8) * s), ink, 1.2f * s, ImDrawFlags.None, 1.2f * S);
            for (var i = 0; i < 5; i++)
            {
                var (x0, x1) = (-10.5f + (i * 4.2f), -6.3f + (i * 4.2f));
                dl.AddQuadFilled(c + (new Vector2(x0 * 0.78f, -10) * s), c + (new Vector2(x1 * 0.78f, -10) * s), c + (new Vector2(x1, -3.4f) * s), c + (new Vector2(x0, -3.4f) * s), i % 2 == 0 ? col : Vg.Col(255, 248, 232));
            }

            dl.AddQuad(c + (new Vector2(-8.2f, -10) * s), c + (new Vector2(8.2f, -10) * s), c + (new Vector2(10.5f, -3.4f) * s), c + (new Vector2(-10.5f, -3.4f) * s), ink, 1.3f * S);
            return;
        }

        if (b.Kind == TownKind.Gate && b.Id != "home")
        {
            // Los sitios que llevan a otra pantalla son un letrero redondo.
            dl.AddLine(c + (new Vector2(0, 4) * s), c + (new Vector2(0, 9) * s), Vg.Col(124, 82, 54), 2.4f * s);
            dl.AddCircleFilled(c, 7.6f * s, col, 22);
            dl.AddCircle(c, 7.6f * s, ink, 22, 1.5f * S);
            CenteredIcon(dl, PlaceIcon(b), c, 8.6f * s, Vg.Col(255, 252, 240));
            return;
        }

        var shop = b.Kind is TownKind.Shop or TownKind.Port;
        var wide = shop ? 9 : 6.4f;
        var (a, z) = (c + (new Vector2(-wide, -1) * s), c + (new Vector2(wide, 8) * s));
        dl.AddRectFilled(a, z, Vg.Col(255, 246, 226), 1.5f * s);
        dl.AddRect(a, z, ink, 1.5f * s, ImDrawFlags.None, 1.3f * S);
        var (l, r, top) = (c + (new Vector2(-wide - 2.4f, 0) * s), c + (new Vector2(wide + 2.4f, 0) * s), c - (new Vector2(0, shop ? 10 : 9) * s));
        dl.AddTriangleFilled(l, r, top, col);
        dl.AddTriangle(l, r, top, ink, 1.4f * S);
        if (shop)
        {
            CenteredIcon(dl, PlaceIcon(b), c + (new Vector2(0, 3.6f) * s), 7.4f * s, Vg.Darken(col, 0.45f));
            return;
        }

        dl.AddRectFilled(c + (new Vector2(-1.7f, 3) * s), c + (new Vector2(1.7f, 8) * s), Vg.Darken(col, 0.4f), 1.2f * s);
        if (b.Id == "home")
            CenteredIcon(dl, FontAwesomeIcon.Heart, c - (new Vector2(0, 3.4f) * s), 5 * s, Vg.Col(255, 246, 246));
    }

    private static FontAwesomeIcon PlaceIcon(TownBuilding b) => b.Id switch
    {
        "forge" => FontAwesomeIcon.Hammer,
        "kitchen" => FontAwesomeIcon.Utensils,
        "hall" => FontAwesomeIcon.Crown,
        "museum" => FontAwesomeIcon.Landmark,
        "theatre" => FontAwesomeIcon.Music,
        "post" => FontAwesomeIcon.Envelope,
        "bazaar" => FontAwesomeIcon.Store,
        "garden" => FontAwesomeIcon.Seedling,
        "woods" => FontAwesomeIcon.Tree,
        "lake" => FontAwesomeIcon.Fish,
        "farm" => FontAwesomeIcon.Tractor,
        "conch" => FontAwesomeIcon.BriefcaseMedical,
        "cabin" => FontAwesomeIcon.Anchor,
        _ => FontAwesomeIcon.Home,
    };

    /// <summary>Todos los sitios, con lo que se hace en cada uno: los negocios, las casas y las salidas del pueblo.</summary>
    private void DrawPlaces()
    {
        if (Fold("town.shops", Loc.T("town.shops"), FontAwesomeIcon.Store))
            PlaceCards("##shops", TownMap.Buildings.Where(b => b.Kind is TownKind.Shop or TownKind.Stall));
        if (Sea.Open && Fold("town.port", Loc.T("sea.name"), FontAwesomeIcon.Anchor))
            PlaceCards("##port", TownMap.Buildings.Where(b => b.Kind == TownKind.Port));
        if (Fold("town.ways", Loc.T("town.ways"), FontAwesomeIcon.SignInAlt))
            PlaceCards("##ways", TownMap.Buildings.Where(b => b.Kind == TownKind.Gate));
        if (Fold("town.houses", Loc.T("town.houses"), FontAwesomeIcon.Home))
            NeighborCards();
    }

    private void PlaceCards(string cards, IEnumerable<TownBuilding> list)
    {
        var walk = Town.CanWalk;
        var go = Loc.T("town.go_there");
        using var grid = Cards(cards, 250);
        if (!grid.Open)
            return;
        foreach (var b in list)
        {
            using var id = ImRaii.PushId(b.Id);
            using var card = grid.Next();
            card.Body(
                38 * S,
                SideWidth(go),
                () =>
                {
                    var size = 38 * S;
                    var pos = IconBox(new Vector2(size));
                    CenteredIcon(ImGui.GetWindowDrawList(), PlaceIcon(b), pos + new Vector2(size / 2), size * 0.55f, Vg.Lighten(b.Owner != null ? TownView.ColorOf(b.Owner) : Vg.Col(130, 190, 110), 0.25f));
                },
                () =>
                {
                    ImGui.TextColored(Gold, TownText.Room(b.Id));
                    ImGui.TextColored(Dim, Loc.T("town.about." + b.Id));
                },
                () =>
                {
                    if (SideButton(go, walk))
                        GoTo(b.Id);
                });
        }
    }

    private void NeighborCards()
    {
        var walk = Town.CanWalk;
        var go = Loc.T("town.go_there");
        using var grid = Cards("##townfolk", 250);
        if (!grid.Open)
            return;
        foreach (var nb in OrderCatalog.Neighbors)
        {
            using var id = ImRaii.PushId(nb.Id);
            using var card = grid.Next();
            card.Body(
                38 * S,
                SideWidth(go),
                () => NeighborHead(nb.Id, 38 * S),
                () =>
                {
                    ImGui.TextColored(Gold, nb.Name);
                    HeartRow(nb.Id);
                    ImGui.TextColored(Dim, Loc.T("town.where", Village.WhereIs(nb.Id)));
                },
                () =>
                {
                    if (SideButton(go, walk))
                        GoToNeighbor(nb.Id);
                });
        }
    }

    // ---------------- Las casas ----------------

    private void HousePanel(string nb)
    {
        var def = TownView.Neighbor(nb);
        using (var grid = Cards("##house", 250, 1))
        {
            if (grid.Open)
            {
                using var card = grid.Next();
                card.Body(
                    PortraitSize.X * S,
                    0,
                    () => NeighborPortrait(def, true, 0),
                    () =>
                    {
                        ImGui.TextColored(Gold, def.Name);
                        HeartRow(nb);
                        ImGui.TextUnformatted(Loc.T("town.who." + nb));
                        ImGui.TextColored(HeartColor, Loc.T("town.likes." + nb));
                    });
            }
        }

        var story = Town.StoryOf(nb);
        ImGui.TextColored(Gold, Loc.T("town.tale." + nb));
        InlineText(Dim, Town.StoryOver(nb) ? Loc.T("town.tale_over") : Loc.T("town.tale_at", story.Chapter, TownCatalog.Chapters));
        if (story.Active)
            ImGui.TextColored(Town.StoryDone(nb) ? Good : Dim, StepCount(nb) + StoryGoalText(nb));
        else if (!Town.StoryOver(nb))
            ImGui.TextColored(Dim, Town.StoryReady(nb) ? Loc.T("town.tale_ready", def.Name) : Loc.T("town.tale_hearts", TownCatalog.HeartsFor(story.Chapter)));
        foreach (var duo in TaleCatalog.Duos.Where(d => d.Owner == nb || d.Other == nb))
        {
            ImGui.TextColored(Gold, TaleName(duo.Id));
            InlineText(Dim, Loc.T("town.duo_with", TownText.Name(duo.Owner == nb ? duo.Other : duo.Owner)));
            var on = Town.StoryOf(duo.Id).Active;
            if (Town.StoryOver(duo.Id))
                ImGui.TextColored(Good, Loc.T("town.tale_over"));
            else if (on)
                ImGui.TextColored(Town.StoryDone(duo.Id) ? Good : Dim, StepCount(duo.Id) + StoryGoalText(duo.Id));
            else
                ImGui.TextColored(Town.StoryReady(duo.Id) ? Good : Dim, Town.StoryReady(duo.Id) ? Loc.T("town.tale_ready", TownText.Name(duo.Owner)) : Loc.T("town.duo_need", TaleCatalog.DuoHearts, TownText.Name(duo.Owner), TownText.Name(duo.Other)));
        }

        ImGui.Spacing();

        if (nb == "mogtaro")
        {
            Section(Loc.T("town.contract_t"), FontAwesomeIcon.Scroll);
            var (what, need) = Town.Contract;
            ImGui.TextColored(Dim, Loc.T("town.contract_about", TownCatalog.ContractNuts, TownCatalog.ContractShards));
            if (Town.Data.ContractOn)
                Bars.Progress(Town.ContractGot / (float)need, new Vector2(120 * S, 10 * S), Vg.Col(120, 190, 110), Loc.T("town.contract." + what, need));
            else
                ImGui.TextColored(Town.ContractFree ? Good : Dim, Loc.T(Town.ContractFree ? "town.contract_free" : "town.contract_tomorrow"));
            if ((Town.ContractFree || Town.ContractReady) && IconButton(FontAwesomeIcon.Scroll, Loc.T(Town.ContractReady ? "town.contract_claim" : "town.opt.contract")) && !Village.Talk.Open)
            {
                Village.Talk.Begin(nb);
                AskContract(nb);
            }
        }
        else if (nb == "kupalo")
        {
            Section(Loc.T("town.quiz_t"), FontAwesomeIcon.Question);
            ImGui.TextColored(Dim, Loc.T("town.quiz_about", TownCatalog.QuizPerDay));
            ImGui.TextUnformatted(Loc.T("town.quiz_count", Town.Data.QuizStep, TownCatalog.QuizPerDay, Town.Data.QuizHits));
            if (Town.QuizOpen && IconButton(FontAwesomeIcon.Question, Loc.T("town.opt.quiz")) && !Village.Talk.Open)
            {
                Village.Talk.Begin(nb);
                AskQuiz(nb, true);
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("town.house_tip"));
    }

    // ---------------- Regalos ----------------

    private void GiftPicker(string nb)
    {
        Section(Loc.T("town.gift_for", TownText.Name(nb)), FontAwesomeIcon.Gift);
        ImGui.TextColored(HeartColor, Loc.T("town.likes." + nb));
        ImGui.TextColored(Dim, Loc.T("town.gift_how"));
        var all = Town.GiftOptions();
        if (all.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("town.gift_nothing"));
            return;
        }

        foreach (var (key, kinds, icon) in new[]
        {
            ("town.gift.food", new[] { "dish", "sweet", "food" }, FontAwesomeIcon.Utensils),
            ("town.gift.crop", new[] { "crop" }, FontAwesomeIcon.Carrot),
            ("town.gift.pocket", new[] { "pocket", "flower" }, FontAwesomeIcon.Leaf),
            ("town.gift.fish", new[] { "fish" }, FontAwesomeIcon.Fish),
            ("town.gift.bug", new[] { "bug" }, FontAwesomeIcon.Bug),
            ("town.gift.treasure", new[] { "treasure" }, FontAwesomeIcon.Gem),
        })
        {
            var some = all.Where(g => kinds.Contains(g.Kind)).ToList();
            if (some.Count == 0)
                continue;
            Section(Loc.T(key), icon);
            GiftGrid(nb, some);
        }
    }

    private void GiftGrid(string nb, List<GiftOption> list)
    {
        var size = 46 * S;
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var cols = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + gap) / (size + gap)));
        for (var i = 0; i < list.Count; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine();
            var g = list[i];
            using var id = ImRaii.PushId(g.Kind + g.Key);
            var pos = ImGui.GetCursorScreenPos();
            var clicked = ImGui.InvisibleButton("##gift", new Vector2(size));
            var hovered = ImGui.IsItemHovered();
            var dl = ImGui.GetWindowDrawList();
            Slot(dl, pos, pos + new Vector2(size), hovered);
            var v = new Vg(dl, pos + new Vector2(size / 2), size / 46);
            var (name, star) = GiftArt(v, g);
            if (star is { } q)
                v.Star(15, -15, 5, q, Time);
            var n = $"x{g.Count}";
            var ts = ImGui.CalcTextSize(n);
            var at = pos + new Vector2(size - ts.X - (3 * S), size - ts.Y - S);
            dl.AddText(at + Vector2.One, Vg.Col(20, 14, 20), n);
            dl.AddText(at, Vg.Col(255, 246, 220), n);
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                WrapTip(name + "\n" + Loc.T("town.gift_click", TownText.Name(nb)));
            }

            if (clicked)
            {
                GiveGift(nb, g);
                return;
            }
        }
    }

    /// <summary>Dibuja un regalo y dice cómo se llama y el color de su calidad.</summary>
    private (string Name, uint? Star) GiftArt(Vg v, GiftOption g)
    {
        switch (g.Kind)
        {
            case "crop":
            {
                var (crop, q) = GardenCatalog.ParseKey(g.Key);
                GardenPainter.Produce(v, crop, Time);
                return q == CropQuality.Normal ? (Loc.T("crop." + crop), null) : ($"{Loc.T("crop." + crop)} ({Loc.T("garden.q" + (int)q)})", GardenPainter.QualityColor(q));
            }

            case "fish":
            {
                var (id, q) = LakeCatalog.ParseKey(g.Key);
                var f = LakeCatalog.Get(id)!;
                FishPainter.Draw(v.At(Vector2.Zero, 0, 0.84f), f, Time);
                return ($"{Loc.T(f.NameKey)} ({Loc.T("fish.q." + q.ToString().ToLowerInvariant())})", FishPainter.QualityColor(q));
            }

            case "bug":
            {
                var (id, q) = LakeCatalog.ParseKey(g.Key);
                var b = WoodsCatalog.Get(id)!;
                BugPainter.Draw(v.At(Vector2.Zero, 0, 0.84f), b, Time, 0.4f);
                return ($"{Loc.T(b.NameKey)} ({Loc.T("fish.q." + q.ToString().ToLowerInvariant())})", FishPainter.QualityColor(q));
            }

            case "treasure":
                TreasurePainter.Draw(v, g.Key, Time);
                return (Loc.T("adv.tr." + g.Key), null);
            case "pocket" or "flower":
                ScenePainter.Pickup(v.At(new Vector2(0, 14), 0, 1.4f), g.Key, 0);
                return (Loc.T("town.pk." + g.Key), null);
            default:
                ItemPainter.Icon(v, g.Key, Time);
                return (Loc.T("item." + g.Key), null);
        }
    }
}
