using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>El viaje a alta mar, en el sitio de la escena del pueblo: la travesía, sus marcadores, los piratas, el resumen y los botones de debajo.</summary>
public sealed partial class MainWindow
{
    private readonly SeaView seaView = new();
    private SeaTrip? voyage;

    private SeaSim Sea => Sim.Sea;

    /// <summary>Lo que ocupa la fila de botones de debajo de la escena.</summary>
    private static float VoyageRow => GameButtonHeight + ImGui.GetStyle().ItemSpacing.Y + (6 * S);

    private void SetSail(string zone)
    {
        if (voyage != null)
            return;
        var can = Sea.CanSail();
        if (can != SeaResult.Ok || Sea.Sail(zone) is not { } trip)
        {
            SeaTell(can == SeaResult.Ok ? SeaResult.Closed : can);
            return;
        }

        Village.Talk.Close();
        seaView.Reset();
        voyage = trip;
        Service.Sounds.PlayFarm("sea_bell", false, 1, true);
    }

    /// <summary>Por qué no se puede hacer algo del puerto.</summary>
    private void SeaTell(SeaResult why)
    {
        message = Loc.T("sea.res." + why, Sim.Pet.Name);
        messageUntil = DateTime.UtcNow.AddSeconds(5);
        Service.Sounds.Play(SoundCue.Click);
        if (TownOnScreen)
            Village.Toast(message, Vg.Col(255, 200, 120), FontAwesomeIcon.Anchor);
    }

    private void EndVoyage()
    {
        if (voyage is not { } trip)
            return;
        trip.Abandon();
        voyage = null;
        if (trip.Hurt)
            Village.Toast(Loc.T("sea.go_nurse", Sim.Pet.Name), Vg.Col(255, 160, 170), FontAwesomeIcon.BriefcaseMedical);
        else if (Sea.Waiting > 0)
            Village.Toast(Loc.T("sea.go_sailor"), Vg.Col(150, 214, 250), FontAwesomeIcon.Anchor);
    }

    private float voyageZoom = 1;

    private void DrawVoyage(Vector2 size, float dt)
    {
        var trip = voyage!;
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##voyage", size);
        var space = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput;
        var over = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var pressed = ImGui.IsItemClicked(ImGuiMouseButton.Left) || (space && ImGui.IsKeyPressed(ImGuiKey.Space, false));
        var held = ImGui.IsItemActive() || (space && ImGui.IsKeyDown(ImGuiKey.Space));
        var brace = over && ImGui.IsMouseClicked(ImGuiMouseButton.Right);
        var s = size.Y / SeaTrip.Tall;

        // En la pelea con los piratas la vista se acerca a las dos barcas.
        var close = trip.Phase is TripPhase.Parley or TripPhase.Battle ? Math.Clamp(size.X / s / 450, 1, 1.32f) : 1;
        voyageZoom += (close - voyageZoom) * (1 - MathF.Exp(-dt * 3));
        if (voyageZoom < 1.002f && close <= 1)
            voyageZoom = 1;
        s *= voyageZoom;
        var from = min - new Vector2(0, (voyageZoom - 1) * 14 * s);
        var whole = new Vector2(size.X, size.Y * voyageZoom);
        var mouse = (ImGui.GetMousePos() - from) / s;
        trip.Width = size.X / s;
        trip.Update(dt, mouse, held, pressed, brace);

        dl.PushClipRect(min, min + size, true);
        seaView.Draw(dl, from, whole, trip, Sea.Look, Service.Look(), Lake.Rod.Id, Sea.Level("harpoon"), ScenePainter.Hour, mouse, Service.Sounds, dt);
        switch (trip.Phase)
        {
            case TripPhase.Parley:
                VoyageHud(dl, min, size, trip);
                ParleyCard(dl, min, size, trip);
                break;
            case TripPhase.Over:
                VoyageEnd(dl, min, size, trip);
                break;
            case TripPhase.Leaving or TripPhase.Returning:
                SceneHint(dl, min, size, Loc.T(trip.Phase == TripPhase.Leaving ? "sea.leaving" : trip.End == TripEnd.Home ? "sea.returning" : "sea.adrift", Loc.T(trip.Zone.NameKey)), false, 12);
                break;
            default:
                VoyageHud(dl, min, size, trip);
                VoyageHint(dl, min, size, trip);
                break;
        }

        dl.PopClipRect();
        VoyageButtons(size.X, trip);
    }

    // ---------------- Marcadores ----------------

    /// <summary>Una etiqueta con su icono. Devuelve lo que mide.</summary>
    private static Vector2 SeaTag(ImDrawListPtr dl, Vector2 at, FontAwesomeIcon icon, string text, uint tint, uint ink = 0, bool right = false)
    {
        var h = ImGui.GetTextLineHeight();
        var size = new Vector2(ImGui.CalcTextSize(text).X + h + (17 * S), h + (7 * S));
        if (right)
            at.X -= size.X;
        dl.AddRectFilled(at, at + size, Vg.Col(18, 24, 46, 205), 7 * S);
        dl.AddRect(at, at + size, Vg.WithAlpha(tint, 0.65f), 7 * S, ImDrawFlags.None, 1.3f * S);
        CenteredIcon(dl, icon, at + new Vector2((6 * S) + (h / 2), size.Y / 2), h * 0.86f, tint);
        dl.AddText(at + new Vector2(h + (10 * S), 3.5f * S), ink == 0 ? Vg.Col(255, 252, 240) : ink, text);
        return size;
    }

    private void VoyageHud(ImDrawListPtr dl, Vector2 min, Vector2 size, SeaTrip trip)
    {
        var pad = 6 * S;
        var at = min + new Vector2(pad);
        var red = Vg.Col(255, 130, 116);
        var gold = Vg.Col(255, 214, 110);

        // A la izquierda: dónde está, el casco, la bodega y las fuerzas.
        var row = SeaTag(dl, at, FontAwesomeIcon.Anchor, Loc.T(trip.Zone.NameKey), Vg.Col(150, 216, 250));
        at.Y += row.Y + (3 * S);
        HullTag(dl, at, trip, red);
        at.Y += row.Y + (3 * S);
        var full = trip.Full;
        var hold = SeaTag(dl, at, FontAwesomeIcon.Fish, $"{trip.Hold.Count}/{trip.Room}", full ? gold : Vg.Col(170, 230, 180), full ? gold : 0);
        SeaTag(dl, at + new Vector2(hold.X + (3 * S), 0), FontAwesomeIcon.Bolt, $"{(int)Sim.Pet.Energy}", trip.Weary ? red : gold, trip.Weary ? red : 0);

        // A la derecha: el tiempo.
        var side = min + new Vector2(size.X - pad, pad);
        if (trip.Stormy)
            side.Y += SeaTag(dl, side, FontAwesomeIcon.CloudShowersHeavy, Loc.T("sea.storm", (int)Math.Ceiling(trip.StormLeft)), Vg.Col(180, 190, 255), 0, true).Y + (3 * S);
        else if (trip.StormSoon is { } soon)
            side.Y += SeaTag(dl, side, FontAwesomeIcon.Bolt, Loc.T("sea.storm_soon", (int)Math.Ceiling(soon)), gold, gold, true).Y + (3 * S);

        if (trip.Phase == TripPhase.Battle)
        {
            Vitals(dl, min, size, Loc.T("sea.morale"), trip.Morale / (float)trip.MaxMorale, $"{trip.Morale}/{trip.MaxMorale}", Vg.Col(236, 96, 96), size.Y - (76 * S), 3);
            RaidHud(dl, min, size, trip);
        }
        else if (trip.Giant is { } giant && giant.Mood != BeastMood.Leave)
            Vitals(dl, min, size, Loc.T(giant.Fish.NameKey), giant.Life / (float)giant.Top, $"{giant.Life}/{giant.Top}", Vg.Col(236, 120, 84));

        // Lo último que ha subido a bordo.
        var since = trip.Time - trip.LastAt;
        if (trip.Last is { } got && since < 2.8f && trip.Phase == TripPhase.Sea)
            CatchTag(dl, min, size, got, since);
    }

    /// <summary>El casco, tabla a tabla.</summary>
    private static void HullTag(ImDrawListPtr dl, Vector2 at, SeaTrip trip, uint red)
    {
        var h = ImGui.GetTextLineHeight();
        var step = h * 0.62f;
        var size = new Vector2(h + (17 * S) + (step * trip.MaxHull), h + (7 * S));
        var tint = trip.Hull <= 1 ? red : Vg.Col(236, 190, 130);
        dl.AddRectFilled(at, at + size, Vg.Col(18, 24, 46, 205), 7 * S);
        dl.AddRect(at, at + size, Vg.WithAlpha(tint, 0.65f), 7 * S, ImDrawFlags.None, 1.3f * S);
        CenteredIcon(dl, FontAwesomeIcon.Ship, at + new Vector2((6 * S) + (h / 2), size.Y / 2), h * 0.82f, tint);
        for (var i = 0; i < trip.MaxHull; i++)
        {
            var a = at + new Vector2(h + (11 * S) + (i * step), 5 * S);
            var b = a + new Vector2(step - (3 * S), size.Y - (10 * S));
            var on = i < trip.Hull;
            dl.AddRectFilled(a, b, on ? Vg.Col(206, 146, 92) : Vg.Col(66, 58, 70), 2 * S);
            if (on)
                dl.AddRectFilled(a + new Vector2(S), new Vector2(a.X + ((b.X - a.X) * 0.45f), b.Y - S), Vg.Col(244, 200, 146), S);
            dl.AddRect(a, b, Vg.Col(54, 34, 34), 2 * S, ImDrawFlags.None, S);
        }
    }

    /// <summary>Barra con nombre, arriba y en medio: la vida de una criatura o el ánimo de los piratas.</summary>
    private static void Vitals(ImDrawListPtr dl, Vector2 min, Vector2 size, string name, float k, string count, uint col, float? down = null, int parts = 1)
    {
        var line = ImGui.GetTextLineHeight();
        var wide = Math.Min(size.X * 0.4f, 240 * S);
        var text = ImGui.CalcTextSize(name);
        wide = Math.Max(wide, text.X + ImGui.CalcTextSize(count).X + (30 * S));
        var at = min + (down is { } low ? new Vector2((size.X - wide) / 2, low) : new Vector2(Math.Max((size.X - wide) / 2, 150 * S), 6 * S));
        at.X = Math.Min(at.X, min.X + size.X - wide - (6 * S));
        var end = at + new Vector2(wide, line + (18 * S));
        dl.AddRectFilled(at, end, Vg.Col(18, 24, 46, 215), 7 * S);
        dl.AddRect(at, end, Vg.WithAlpha(col, 0.8f), 7 * S, ImDrawFlags.None, 1.4f * S);
        dl.AddText(at + new Vector2(8 * S, 3 * S), Vg.Col(255, 246, 224), name);
        dl.AddText(new Vector2(end.X - ImGui.CalcTextSize(count).X - (8 * S), at.Y + (3 * S)), Vg.Col(255, 214, 180), count);
        var (a, b) = (new Vector2(at.X + (7 * S), end.Y - (12 * S)), new Vector2(end.X - (7 * S), end.Y - (5 * S)));
        dl.AddRectFilled(a, b, Vg.Col(58, 48, 66), 3 * S);
        if (k > 0)
        {
            var to = new Vector2(a.X + ((b.X - a.X) * Math.Clamp(k, 0, 1)), b.Y);
            dl.AddRectFilled(a, to, col, 3 * S);
            dl.AddRectFilled(a + new Vector2(S), new Vector2(to.X - S, a.Y + (3 * S)), Vg.WithAlpha(Vg.Lighten(col, 0.5f), 0.8f), 2 * S);
        }

        // Una raya por acto.
        for (var i = 1; i < parts; i++)
        {
            var x = a.X + ((b.X - a.X) * i / parts);
            dl.AddRectFilled(new Vector2(x - S, a.Y - (2 * S)), new Vector2(x + S, b.Y + (2 * S)), Vg.Col(255, 236, 190));
        }
    }

    private void CatchTag(ImDrawListPtr dl, Vector2 min, Vector2 size, FishCatch c, float since)
    {
        var line = ImGui.GetTextLineHeight();
        var name = Loc.T(c.Fish.NameKey);
        var facts = $"{FishingView.Size(c.Cm)} · {FishingView.Weight(c.Kg)}";
        var tag = c.New ? Loc.T("fishing.new") : c.Record ? Loc.T("fishing.record") : Loc.T("fish.q." + c.Quality.ToString().ToLowerInvariant());
        var tall = (line * 3) + (14 * S);
        var wide = Math.Max(ImGui.CalcTextSize(name).X, Math.Max(ImGui.CalcTextSize(facts).X, ImGui.CalcTextSize(tag).X)) + tall + (22 * S);
        var slide = Math.Clamp(since * 6, 0, 1) * Math.Clamp((2.8f - since) * 5, 0, 1);
        var at = min + new Vector2((size.X - wide) / 2, (58 * S) - ((1 - slide) * 24 * S));
        var end = at + new Vector2(wide, tall);
        var col = FishPainter.QualityColor(c.Quality);
        uint A(uint x) => Vg.WithAlpha(x, slide);
        dl.AddRectFilled(at + new Vector2(0, 3 * S), end + new Vector2(0, 4 * S), Vg.Col(0, 0, 0, (int)(80 * slide)), 11 * S);
        dl.AddRectFilled(at, end, A(Vg.Col(255, 250, 236)), 11 * S);
        dl.AddRect(at, end, A(Vg.Darken(col, 0.2f)), 11 * S, ImDrawFlags.None, 2.4f * S);
        if (slide > 0.6f)
        {
            FishPainter.Draw(new Vg(dl, at + new Vector2(tall * 0.54f, tall / 2), tall / 62), c.Fish, Time);
            FishPainter.Medal(new Vg(dl, new Vector2(end.X - (13 * S), at.Y + (13 * S)), 0.8f * S), c.Quality, Time);
        }

        var x = at.X + tall + (8 * S);
        dl.AddText(new Vector2(x, at.Y + (6 * S)), A(Vg.Col(74, 50, 38)), name);
        dl.AddText(new Vector2(x, at.Y + (7 * S) + line), A(Vg.Col(96, 74, 60)), facts);
        dl.AddText(new Vector2(x, at.Y + (8 * S) + (line * 2)), A(c.New ? Vg.Col(206, 60, 76) : c.Record ? Vg.Col(52, 116, 190) : Vg.Darken(col, 0.5f)), tag);
    }

    private void VoyageHint(ImDrawListPtr dl, Vector2 min, Vector2 size, SeaTrip trip)
    {
        var strong = false;
        string text;
        if (trip.Phase == TripPhase.Battle)
        {
            // El cartel del acto ya lo explica.
            if (trip.Act == RaidAct.Rout || trip.ActClock < SeaTrip.ActPause)
                return;
            (text, strong) = trip.Volley > 0 ? (Loc.T("sea.hint.volley"), true)
                : trip.Act == RaidAct.Duel ? (Loc.T(trip.Duel == DuelMood.Dizzy ? "sea.hint.dizzy" : "sea.hint.duel"), trip.Duel == DuelMood.Dizzy)
                : trip.Raiders.Any(r => r.Kind == "bomb") ? (Loc.T("sea.hint.bomb"), true)
                : trip.Act == RaidAct.Boarding && trip.Hooks.Count > 0 ? (Loc.T("sea.hint.hook"), false)
                : (Loc.T("sea.hint.battle"), false);
        }
        else if (trip.WaveIn > 0)
            (text, strong) = (Loc.T("sea.hint.wave"), true);
        else if (trip.Giant is { Mood: BeastMood.Aim or BeastMood.Charge })
            (text, strong) = (Loc.T(trip.Spear ? "sea.hint.charge" : "sea.hint.charge_rod"), true);
        else if (trip.Weary)
            text = Loc.T("sea.hint.weary", Sim.Pet.Name);
        else if (trip.Full)
            text = Loc.T("sea.hint.full");
        else if (trip.Spear)
            text = Loc.T(trip.Giant != null ? "sea.hint.giant" : "sea.hint.spear");
        else if (trip.Rod is { } rod)
        {
            FishHint(dl, min, size, FishingView.Hint(rod), rod.Phase);
            return;
        }
        else
            return;
        SceneHint(dl, min, size, text, strong, 12);
    }

    // ---------------- Los piratas ----------------

    private void ParleyCard(ImDrawListPtr dl, Vector2 min, Vector2 size, SeaTrip trip)
    {
        var shown = Math.Clamp((trip.Clock - 0.4f) * 3, 0, 1);
        if (shown <= 0)
            return;
        var line = ImGui.GetTextLineHeight();
        var wide = Math.Min(size.X - (20 * S), 430 * S);
        var face = Math.Min(84 * S, wide * 0.24f);
        var text = WrapToWidth(Loc.T("sea.parley", trip.Hold.Count), wide - face - (34 * S));
        var foot = WrapToWidth(Loc.T("sea.parley_tip"), wide - face - (34 * S));
        var tall = Math.Max(face + (18 * S), ((text.Count + foot.Count + 1) * line) + (24 * S));
        var at = min + new Vector2((size.X - wide) / 2, size.Y - tall - ((8 + ((1 - shown) * 30)) * S));
        var end = at + new Vector2(wide, tall);
        dl.AddRectFilled(at + new Vector2(0, 4 * S), end + new Vector2(0, 5 * S), Vg.Col(0, 0, 0, 90), 13 * S);
        dl.AddRectFilled(at, end, Vg.Col(255, 248, 230), 13 * S);
        dl.AddRect(at, end, Vg.Col(150, 40, 54), 13 * S, ImDrawFlags.None, 3 * S);
        var box = at + new Vector2(10 * S, (tall - face) / 2);
        dl.AddRectFilled(box, box + new Vector2(face), Vg.Col(120, 176, 210), 9 * S);
        dl.PushClipRect(box, box + new Vector2(face), true);
        var hop = MathF.Abs(MathF.Sin(Time * 5)) * 2;
        BoatPainter.Captain(new Vg(dl, box + new Vector2(face * 0.56f, face * 0.98f), face / 56) { Rotation = 0 }.At(new Vector2(0, -hop)), Time, 0);
        dl.PopClipRect();
        dl.AddRect(box, box + new Vector2(face), Vg.Col(74, 48, 44), 9 * S, ImDrawFlags.None, 2.2f * S);
        var y = at.Y + (9 * S);
        var x = box.X + face + (12 * S);
        dl.AddText(new Vector2(x, y), Vg.Col(170, 44, 60), Loc.T("sea.captain"));
        y += line + (3 * S);
        foreach (var l in text)
        {
            dl.AddText(new Vector2(x, y), Vg.Col(70, 48, 40), l);
            y += line;
        }

        y += 4 * S;
        foreach (var l in foot)
        {
            dl.AddText(new Vector2(x, y), Vg.Col(140, 112, 92), l);
            y += line;
        }
    }

    /// <summary>El cartel de cada acto y la racha de aciertos.</summary>
    private void RaidHud(ImDrawListPtr dl, Vector2 min, Vector2 size, SeaTrip trip)
    {
        if (trip.Combo >= 3 && trip.Act != RaidAct.Rout)
        {
            var text = Loc.T("sea.combo", trip.Combo);
            var px = ImGui.GetFontSize() * (1.15f + (trip.Swing * 0.2f));
            WriteOutlined(dl, text, px, min + new Vector2((size.X - Measure(text, px).X) / 2, 8 * S), Vg.Col(255, 230, 120), Vg.Col(60, 30, 40), 1.8f * S);
        }

        var k = trip.ActClock;
        if (trip.Act == RaidAct.Rout || k >= SeaTrip.ActPause)
            return;
        var show = Math.Clamp(Math.Min(k * 5, (SeaTrip.ActPause - k) * 4), 0, 1);
        uint A(uint c) => Vg.WithAlpha(c, show);
        var line = ImGui.GetTextLineHeight();
        var id = trip.Act switch { RaidAct.Cannons => "1", RaidAct.Boarding => "2", _ => "3" };
        var title = Loc.T("sea.act." + id);
        var big = ImGui.GetFontSize() * 1.4f;
        var most = Math.Min(size.X - (24 * S), 400 * S);
        var about = WrapToWidth(Loc.T("sea.act." + id + "_d"), most - (28 * S));
        var wide = Math.Max(Measure(title, big).X, about.Max(l => ImGui.CalcTextSize(l).X)) + (36 * S);
        var tall = (line * 1.5f) + (about.Count * line) + (20 * S);
        var at = min + new Vector2((size.X - wide) / 2, Math.Max(34 * S, (size.Y * 0.4f) - (tall / 2)) - ((1 - show) * 14 * S));
        var end = at + new Vector2(wide, tall);
        dl.AddRectFilled(at + new Vector2(0, 4 * S), end + new Vector2(0, 5 * S), Vg.Col(0, 0, 0, (int)(90 * show)), 12 * S);
        dl.AddRectFilled(at, end, A(Vg.Col(255, 248, 230)), 12 * S);
        dl.AddRect(at, end, A(Vg.Col(176, 48, 62)), 12 * S, ImDrawFlags.None, 3 * S);
        dl.AddRect(at + new Vector2(4 * S), end - new Vector2(4 * S), A(Vg.Col(232, 184, 86)), 9 * S, ImDrawFlags.None, 1.3f * S);
        Write(dl, title, big, new Vector2(at.X + ((wide - Measure(title, big).X) / 2), at.Y + (8 * S)), A(Vg.Col(170, 44, 60)));
        for (var i = 0; i < about.Count; i++)
            dl.AddText(new Vector2(at.X + ((wide - ImGui.CalcTextSize(about[i]).X) / 2), at.Y + (11 * S) + (line * (1.5f + i))), A(Vg.Col(78, 54, 44)), about[i]);
    }

    // ---------------- La vuelta ----------------

    private void VoyageEnd(ImDrawListPtr dl, Vector2 min, Vector2 size, SeaTrip trip)
    {
        var line = ImGui.GetTextLineHeight();
        var wide = Math.Min(size.X - (24 * S), 460 * S);
        var kind = trip.End == TripEnd.Wrecked ? "wrecked" : trip.End == TripEnd.Robbed ? "robbed" : trip.Surrendered && trip.Hold.Count == 0 ? "gave" : trip.Beaten ? "hero" : trip.Hold.Count == 0 ? "empty" : "home";
        var col = trip.Hurt ? Vg.Col(206, 80, 84) : Vg.Col(222, 168, 74);
        var about = WrapToWidth(Loc.T("sea.end." + kind + "_d", Sim.Pet.Name), wide - (28 * S));

        // Lo pescado, junto por especie y calidad.
        var piles = trip.Hold.GroupBy(c => (c.Fish, c.Quality)).OrderByDescending(g => g.Key.Fish.Hp > 1).ThenByDescending(g => g.Key.Fish.Rarity).ThenByDescending(g => g.Key.Quality).ToList();
        var icon = 42 * S;
        var gap = 5 * S;
        var cols = Math.Max(1, (int)((wide - (24 * S) + gap) / (icon + gap)));
        var most = Math.Max(1, (int)((size.Y - ((about.Count + 6) * line) - (60 * S)) / (icon + gap)));
        var rows = Math.Min(most, (piles.Count + cols - 1) / cols);
        var notes = new List<(FontAwesomeIcon Icon, string Text, uint Col)>();
        if (piles.Count > 0)
            notes.Add((FontAwesomeIcon.Fish, Loc.T("sea.end.catch", trip.Hold.Count, trip.Hold.Sum(c => LakeCatalog.PriceOf(c.Fish, c.Quality))), Vg.Col(52, 116, 160)));
        if (trip.BootyNuts > 0 || trip.BootyStamps > 0 || trip.Booty.Count > 0)
        {
            var all = new List<string>();
            if (trip.BootyNuts > 0)
                all.Add(Loc.T(trip.BootyNuts == 1 ? "town.pay.nut" : "town.pay.nuts", trip.BootyNuts));
            if (trip.BootyStamps > 0)
                all.Add(Loc.T(trip.BootyStamps == 1 ? "town.pay.stamp" : "town.pay.stamps", trip.BootyStamps));
            all.AddRange(trip.Booty.Select(b => Loc.T("town.count." + b.Key, b.Value)));
            notes.Add((FontAwesomeIcon.Gift, Loc.T("sea.end.booty", string.Join(", ", all)), Vg.Col(176, 118, 30)));
            if (trip.Beaten && trip.Flawless)
                notes.Add((FontAwesomeIcon.Star, Loc.T("sea.end.flawless"), Vg.Col(176, 118, 30)));
        }

        if (trip.LostFish > 0)
            notes.Add((FontAwesomeIcon.Times, Loc.T(trip.LostFish == 1 ? "sea.end.lost_1" : "sea.end.lost", trip.LostFish), Vg.Col(176, 60, 60)));
        if (trip.Hurt)
            notes.Add((FontAwesomeIcon.Heart, Loc.T("sea.end.hurt", Sim.Pet.Name), Vg.Col(176, 60, 60)));
        var noted = notes.Select(n => (n.Icon, Lines: WrapToWidth(n.Text, wide - (28 * S) - (line * 1.4f)), n.Col)).ToList();
        var tall = (line * 1.35f) + (about.Count * line) + (rows * (icon + gap)) + (noted.Sum(n => n.Lines.Count) * line) + ((34 + (noted.Count * 2)) * S);

        var pop = Math.Clamp(trip.Clock * 4, 0, 1);
        dl.AddRectFilled(min, min + size, Vg.Col(10, 16, 36, (int)(130 * pop)));
        var at = min + new Vector2((size.X - wide) / 2, Math.Max(6 * S, (size.Y - tall) / 2) + ((1 - pop) * 26 * S));
        var end = at + new Vector2(wide, tall);
        dl.AddRectFilled(at + new Vector2(0, 4 * S), end + new Vector2(0, 5 * S), Vg.Col(0, 0, 0, 90), 14 * S);
        dl.AddRectFilled(at, end, Vg.Col(255, 249, 234), 14 * S);
        dl.AddRect(at, end, col, 14 * S, ImDrawFlags.None, 3 * S);
        dl.AddRect(at + new Vector2(4 * S), end - new Vector2(4 * S), Vg.WithAlpha(col, 0.4f), 11 * S, ImDrawFlags.None, 1.2f * S);
        var y = at.Y + (11 * S);
        var title = Loc.T("sea.end." + kind);
        var px = ImGui.GetFontSize() * 1.25f;
        Write(dl, title, px, new Vector2(at.X + ((wide - Measure(title, px).X) / 2), y), Vg.Darken(col, 0.35f));
        y += line * 1.4f;
        foreach (var l in about)
        {
            dl.AddText(new Vector2(at.X + ((wide - ImGui.CalcTextSize(l).X) / 2), y), Vg.Col(98, 74, 60), l);
            y += line;
        }

        y += 7 * S;
        var shown = Math.Min(piles.Count, rows * cols);
        for (var i = 0; i < shown; i++)
        {
            var inRow = Math.Min(cols, shown - (i / cols * cols));
            var p = new Vector2(at.X + ((wide - (inRow * (icon + gap)) + gap) / 2) + (i % cols * (icon + gap)), y + (i / cols * (icon + gap)));
            var (fish, q) = piles[i].Key;
            dl.AddRectFilled(p, p + new Vector2(icon), Vg.Col(196, 226, 236), 7 * S);
            dl.AddRect(p, p + new Vector2(icon), Vg.Darken(FishPainter.QualityColor(q), 0.2f), 7 * S, ImDrawFlags.None, 1.6f * S);
            dl.PushClipRect(p, p + new Vector2(icon), true);
            FishPainter.Draw(new Vg(dl, p + new Vector2(icon / 2), icon / 58), fish, Time);
            dl.PopClipRect();
            var n = piles[i].Count();
            if (n > 1)
                WriteOutlined(dl, $"x{n}", ImGui.GetFontSize() * 0.95f, p + new Vector2(icon - ImGui.CalcTextSize($"x{n}").X - (2 * S), icon - line), Vg.Col(255, 255, 255), Vg.Col(40, 30, 50), 1.4f * S);
        }

        y += (rows * (icon + gap)) + (3 * S);
        foreach (var (i, lines, ink) in noted)
        {
            CenteredIcon(dl, i, new Vector2(at.X + (14 * S) + (line / 2), y + (line / 2)), line * 0.85f, ink);
            foreach (var l in lines)
            {
                dl.AddText(new Vector2(at.X + (18 * S) + line, y), ink, l);
                y += line;
            }

            y += 2 * S;
        }
    }

    // ---------------- Los botones ----------------

    private void VoyageButtons(float width, SeaTrip trip)
    {
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (3 * S));
        var gap = 6 * S;
        var h = GameButtonHeight;
        Vector2 Wide(int n) => new((width - (gap * (n - 1))) / n, h);
        switch (trip.Phase)
        {
            case TripPhase.Over:
                if (GameButton("seaend", FontAwesomeIcon.Anchor, Loc.T("sea.end.ok"), AgainColor, Wide(1), true))
                    EndVoyage();
                return;
            case TripPhase.Parley:
                if (GameButton("seafight", FontAwesomeIcon.ShieldAlt, Loc.T("sea.defend"), AgainColor, Wide(2), true, trip.Clock >= 1, Loc.T("sea.defend_tip")))
                    trip.Defend();
                ImGui.SameLine(0, gap);
                if (GameButton("seagive", FontAwesomeIcon.Flag, Loc.T("sea.surrender"), ExitColor, Wide(2), false, trip.Clock >= 1, Loc.T("sea.surrender_tip", trip.Hold.Count)))
                    trip.Surrender();
                return;
            case TripPhase.Battle:
                // Contra los piratas, los botones son otros.
                var cover = Loc.T("sea.cover");
                var nuts = trip.Charge >= 1 ? Loc.T("sea.nuts") : Loc.T("sea.nuts_at", (int)(trip.Charge * 100));
                GameRow = new[] { cover, nuts };
                if (GameButton("seacover", FontAwesomeIcon.ShieldAlt, cover, Vg.Col(172, 108, 44), Wide(2), trip.Volley > 0, trip.CanBrace, Loc.T("sea.cover_tip")))
                    trip.HoldOn();
                ImGui.SameLine(0, gap);
                if (GameButton("seanuts", FontAwesomeIcon.Bomb, nuts, AgainColor, Wide(2), trip.Charged, trip.Charged, Loc.T("sea.nuts_tip")))
                    trip.FireNuts();
                GameRow = Array.Empty<string>();
                return;
        }

        var at = trip.Phase == TripPhase.Sea;
        var blue = Vg.Col(58, 112, 158);
        var tan = PlainColor;
        GameRow = new[] { Loc.T("sea.rod"), Loc.T("sea.spear"), Loc.T("sea.brace"), Loc.T("sea.home") };
        if (GameButton("searod", FontAwesomeIcon.Fish, Loc.T("sea.rod"), trip.Spear ? tan : blue, Wide(4), false, at, Loc.T("sea.rod_tip")))
            Swap(trip, false);
        ImGui.SameLine(0, gap);
        if (GameButton("seaspear", FontAwesomeIcon.LocationArrow, Loc.T("sea.spear"), trip.Spear ? blue : tan, Wide(4), at && !trip.Spear && trip.Giant != null, at, Loc.T("sea.spear_tip")))
            Swap(trip, true);
        ImGui.SameLine(0, gap);
        if (GameButton("seabrace", FontAwesomeIcon.HandRock, Loc.T("sea.brace"), Vg.Col(172, 108, 44), Wide(4), trip.WaveIn > 0 || trip.Giant is { Mood: BeastMood.Charge }, trip.CanBrace, Loc.T("sea.brace_tip")))
            trip.HoldOn();
        ImGui.SameLine(0, gap);
        if (GameButton("seahome", FontAwesomeIcon.Home, Loc.T("sea.home"), ExitColor, Wide(4), trip.Full || trip.Weary, trip.Phase is TripPhase.Sea or TripPhase.Leaving, Loc.T("sea.home_tip")))
            trip.GoHome();
        GameRow = Array.Empty<string>();
    }

    private void Swap(SeaTrip trip, bool spear)
    {
        if (trip.Spear == spear)
            return;
        Service.Sounds.Play(SoundCue.Click);
        if (!trip.Swap(spear))
            Service.Sounds.Play(SoundCue.Sad);
    }
}
