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

/// <summary>Aventura: elegir sitio y salir, el viaje en marcha, la vuelta y el historial.</summary>
public sealed partial class MainWindow
{
    private static readonly Vector4 Rosy = new(1f, 0.6f, 0.75f, 1);
    private static readonly Vector4 Hurt = new(1f, 0.55f, 0.45f, 1);
    private static readonly Vector4 Orange = new(1f, 0.7f, 0.4f, 1);
    private static readonly Vector4 BaitColor = new(0.6f, 0.82f, 1f, 1);

    /// <summary>Al elegir sitio en la lista, la página sube para enseñarlo.</summary>
    private bool tripJump;

    private static Vector4 OutcomeColor(AdvOutcome o) => o switch { AdvOutcome.Success => Good, AdvOutcome.Partial => Gold, AdvOutcome.Recalled => Orange, _ => Bad };

    // ---------------- Salida ----------------

    private void AdventureDeparture()
    {
        if (tripJump)
        {
            tripJump = false;
            ImGui.SetScrollHereY(0);
        }

        var places = AdventureCatalog.Places.OrderBy(p => p.Level).ToArray();
        var chosen = AdventureCatalog.Place(advPlace) ?? places[0];
        advPlace = chosen.Id;
        Section(Loc.T("adv.where"), FontAwesomeIcon.MapMarkedAlt);
        PlacePostcard(places, chosen);
        ImGui.Spacing();
        ImGui.TextWrapped(Loc.T("adv.desc." + chosen.Id));
        if (Adv.Level() > chosen.Level + 10)
            ImGui.TextColored(Gold, Loc.T("adv.too_easy"));
        PlaceFinds(chosen);

        ImGui.Spacing();
        Section(Loc.T("adv.how_long"), FontAwesomeIcon.Hourglass);
        DurationTiles();
        ImGui.Spacing();
        var why = Adv.CantGo();
        var tip = why == null ? null : Loc.T(why, Sim.Pet.Name, (int)AdventureCatalog.MinNeed);
        if (GameButton("tripgo", FontAwesomeIcon.Walking, Loc.T("adv.go", Loc.T("adv.role." + Adv.Data.Role)), AgainColor, new Vector2(ImGui.GetContentRegionAvail().X, GameButtonHeight * 1.12f), why == null, why == null, tip)
            && Adv.Start(advPlace, AdventureCatalog.Durations[advHours]))
        {
            recallAsk = false;
            plugin.Service.Speech.Say("adv_leave", Sim.Pet, plugin.Service.Now);
            plugin.Service.Sounds.Play(Game.SoundCue.Play);
        }

        if (tip != null)
            ImGui.TextColored(Bad, tip);

        ImGui.Spacing();
        if (!Fold("adv.places", Loc.T("trip.places"), FontAwesomeIcon.Map, places.Length.ToString()))
            return;
        ImGui.TextColored(Dim, Loc.T("trip.places_tip"));
        ImGui.Spacing();
        PlaceTiles(places);
    }

    private (string Text, Vector4 Color) Danger(PlaceDef place)
    {
        var ratio = Adv.Ratio(place);
        return ratio >= 1.25f ? (Loc.T("adv.easy"), Good) : ratio >= 0.95f ? (Loc.T("adv.fair"), Gold) : ratio >= 0.75f ? (Loc.T("adv.hard"), Orange) : (Loc.T("adv.deadly"), Bad);
    }

    /// <summary>El sitio elegido, en grande: su paisaje, sus criaturas paseando y flechas para pasar al anterior o al siguiente.</summary>
    private void PlacePostcard(PlaceDef[] places, PlaceDef chosen)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = Math.Clamp(w * 0.36f, 140 * S, 230 * S);
        var pos = ImGui.GetCursorScreenPos();
        var max = pos + new Vector2(w, h);
        ImGui.Dummy(new Vector2(w, h));
        var after = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        if (ImGui.IsRectVisible(pos, max))
        {
            dl.PushClipRect(pos, max, true);
            using var crop = Vg.Crop(dl);
            AdventurePainter.Place(dl, pos, max, chosen.Id, Time, Time * 9, ScenePainter.Hour);

            // Sus criaturas, en fila sobre el camino.
            var n = chosen.Enemies.Length;
            var room = w - (76 * S);
            var cell = Math.Min(room / n, h * 0.62f);
            for (var i = 0; i < n; i++)
            {
                var c = pos.X + (w / 2) + ((i - ((n - 1) / 2f)) * (room / n));
                AdventurePainter.EnemyIn(dl, new Vector2(c - (cell / 2), max.Y - (h * 0.13f) - (h * 0.56f)), new Vector2(cell, h * 0.56f), chosen.Enemies[i], Time + (i * 0.7f), h / 165);
            }

            dl.PopClipRect();
        }

        PictureFrame(dl, pos, max);

        // Letrero con el nombre y chapa de peligro.
        var fs = ImGui.GetFontSize();
        var name = Capital(Loc.T("adv.place." + chosen.Id));
        var level = Loc.T("adv.rec_level", chosen.Level);
        var big = fs * 1.25f;
        var tag = Math.Max(Measure(name, big).X, ImGui.CalcTextSize(level).X) + (22 * S);
        var a = pos + new Vector2(9 * S);
        var b = a + new Vector2(tag, big + fs + (13 * S));
        Plate(dl, a, b, Classic ? Vg.Col(62, 66, 76) : Vg.Col(112, 70, 42), 7, 0, 1.4f, 7);
        WriteOutlined(dl, name, big, a + new Vector2(11 * S, 4 * S), Vg.Col(255, 228, 150), Vg.Col(40, 22, 16, 220), 1.2f * S);
        dl.AddText(a + new Vector2(11 * S, (6 * S) + big), Vg.Col(255, 246, 230), level);

        var (danger, col) = Danger(chosen);
        var chance = Loc.T("adv.win_tip", (int)(Adv.WinChance(chosen) * 100));
        var ds = Measure(danger, fs * 1.05f);
        var da = new Vector2(max.X - ds.X - (28 * S), pos.Y + (9 * S));
        var db = new Vector2(max.X - (9 * S), da.Y + fs + (11 * S));
        dl.AddRectFilled(da, db, Vg.Col(26, 18, 22, 225), 8 * S);
        dl.AddRect(da, db, ImGui.ColorConvertFloat4ToU32(col), 8 * S, ImDrawFlags.None, 1.7f * S);
        Write(dl, danger, fs * 1.05f, da + new Vector2(9.5f * S, 5 * S), ImGui.ColorConvertFloat4ToU32(col));

        // Flechas para pasar de sitio.
        var at = Array.IndexOf(places, chosen);
        foreach (var side in stackalloc[] { -1, 1 })
        {
            var r = 16 * S;
            var c = new Vector2(side < 0 ? pos.X + r + (9 * S) : max.X - r - (9 * S), pos.Y + (h * 0.56f));
            ImGui.SetCursorScreenPos(c - new Vector2(r));
            if (ImGui.InvisibleButton("##postcard" + side, new Vector2(r * 2)))
                advPlace = places[(at + side + places.Length) % places.Length].Id;
            var over = ImGui.IsItemHovered();
            if (over)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                WrapTip(Capital(Loc.T("adv.place." + places[(at + side + places.Length) % places.Length].Id)));
            }

            dl.AddCircleFilled(c + new Vector2(0, 2 * S), r, Vg.Col(0, 0, 0, 90), 28);
            dl.AddCircleFilled(c, r, Classic ? Vg.Col(206, 214, 228) : Vg.Col(240, 190, 100), 28);
            dl.AddCircleFilled(c, r - (2.4f * S), Classic ? Vg.Col(74, 80, 92) : over ? Vg.Col(152, 98, 58) : Vg.Col(116, 72, 42), 28);
            CenteredIcon(dl, side < 0 ? FontAwesomeIcon.ChevronLeft : FontAwesomeIcon.ChevronRight, c, r, Vg.Col(255, 248, 230), 1.2f);
        }

        ImGui.SetCursorScreenPos(after);
        ImGui.TextColored(col, chance);
    }

    /// <summary>Criaturas y tesoros del sitio, cada uno con su dibujo y su nombre.</summary>
    private void PlaceFinds(PlaceDef place)
    {
        var chips = new List<LootChip>();
        foreach (var e in place.Enemies)
            chips.Add(new((dl, p, s) => AdventurePainter.EnemyIn(dl, p, new Vector2(s), e, Time, s / 50), SkillText.Foe(e), new Vector4(1f, 0.94f, 0.86f, 1)));
        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("trip.creatures"));
        LootRow(chips);
        chips.Clear();
        foreach (var t in AdventureCatalog.Treasures.Where(t => t.Place == place.Id))
            chips.Add(TreasureChip(t, 1));
        ImGui.TextColored(Dim, Loc.T("adv.loot_here"));
        LootRow(chips);
    }

    /// <summary>Los tiempos de viaje, cada uno con su reloj.</summary>
    private void DurationTiles()
    {
        var n = AdventureCatalog.Durations.Length;
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 6 * S;
        var w = (avail - (gap * (n - 1))) / n;
        var h = 62 * S;
        var dl = ImGui.GetWindowDrawList();
        var fs = ImGui.GetFontSize();
        for (var i = 0; i < n; i++)
        {
            if (i > 0)
                ImGui.SameLine(0, gap);
            var pos = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton("##dur" + i, new Vector2(w, h)))
                advHours = i;
            var over = ImGui.IsItemHovered();
            if (over)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            var on = advHours == i;
            var col = Vg.Col(120, 176, 240);
            Plate(dl, pos, pos + new Vector2(w, h), Vg.Mix(PanelColor, col, on ? 0.34f : over ? 0.18f : 0.04f), (uint)i + 81, on ? Vg.Col(250, 212, 118) : Vg.WithAlpha(col, over ? 0.8f : 0.35f), on ? 2.2f : 1.3f, 8, 0.8f);

            // Reloj: el trozo pintado es lo que dura (de las 8 horas más largas).
            var c = pos + new Vector2(w / 2, 22 * S);
            var r = 14.5f * S;
            var part = Math.Clamp((float)(AdventureCatalog.Durations[i] / AdventureCatalog.Durations[^1]), 0.06f, 1);
            dl.AddCircleFilled(c, r + (1.6f * S), MogPainter.Line, 28);
            dl.AddCircleFilled(c, r, on ? Vg.Col(248, 206, 104) : Vg.Col(186, 150, 110), 28);
            dl.AddCircleFilled(c, r - (2.6f * S), Vg.Col(252, 246, 230), 28);
            var slices = Math.Max(2, (int)(part * 24));
            for (var k = 0; k < slices; k++)
            {
                var (s0, c0) = MathF.SinCos((-MathF.PI / 2) + (part * MathF.Tau * k / slices));
                var (s1, c1) = MathF.SinCos((-MathF.PI / 2) + (part * MathF.Tau * (k + 1) / slices));
                dl.AddTriangleFilled(c, c + (new Vector2(c0, s0) * (r - (3 * S))), c + (new Vector2(c1, s1) * (r - (3 * S))), on ? Vg.Col(96, 160, 236) : Vg.Col(148, 184, 220));
            }

            var end = (-MathF.PI / 2) + (part * MathF.Tau);
            dl.AddLine(c, c - new Vector2(0, r - (5 * S)), MogPainter.Line, 1.7f * S);
            dl.AddLine(c, c + (new Vector2(MathF.Cos(end), MathF.Sin(end)) * (r - (6 * S))), MogPainter.Line, 1.7f * S);
            dl.AddCircleFilled(c, 1.8f * S, MogPainter.Line, 10);

            var text = GardenView.GardenTime(AdventureCatalog.Durations[i]);
            var px = Math.Min(fs, fs * (w - (8 * S)) / Math.Max(1, ImGui.CalcTextSize(text).X));
            var tw = Measure(text, px).X;
            Write(dl, text, px, pos + new Vector2((w - tw) / 2, h - fs - (4 * S)), on ? Vg.Col(255, 240, 200) : Vg.Col(222, 210, 194));
        }
    }

    /// <summary>Todos los sitios con su paisaje, su nivel y lo difíciles que son. Al pulsar uno, sube para verlo en grande.</summary>
    private void PlaceTiles(PlaceDef[] places)
    {
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 7 * S;
        var cols = Math.Clamp((int)((avail + gap) / (128 * S)), 2, 6);
        var w = MathF.Floor((avail - (gap * (cols - 1))) / cols);
        var fs = ImGui.GetFontSize();
        var art = w * 0.56f;
        var h = art + (fs * 2) + (13 * S);
        var dl = ImGui.GetWindowDrawList();
        for (var i = 0; i < places.Length; i++)
        {
            var place = places[i];
            if (i % cols != 0)
                ImGui.SameLine(0, gap);
            var pos = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton("##place" + place.Id, new Vector2(w, h)))
            {
                advPlace = place.Id;
                tripJump = true;
            }

            var max = pos + new Vector2(w, h);
            if (!ImGui.IsItemVisible())
                continue;
            var over = ImGui.IsItemHovered();
            var on = advPlace == place.Id;
            var (danger, col) = Danger(place);
            var name = Capital(Loc.T("adv.place." + place.Id));
            Plate(dl, pos, max, over ? Vg.Lighten(BoardColor, 0.12f) : BoardColor, (uint)i + 101, on ? Vg.Col(250, 212, 118) : Vg.Col(255, 240, 210, over ? 120 : 45), on ? 2.4f : 1.2f, 8);
            var (a, b) = (pos + new Vector2(5 * S), new Vector2(max.X - (5 * S), pos.Y + art + (3 * S)));
            SceneThumbs.Draw(dl, a, b, place.Id, (p, q) => AdventurePainter.Place(dl, p, q, place.Id, over ? Time : 2, 0, 13), over);
            dl.AddRect(a, b, MogPainter.Line, 3 * S, ImDrawFlags.None, 1.6f * S);

            // Nivel en una chapita.
            var lv = Loc.T("sktree.level", place.Level);
            var ls = ImGui.CalcTextSize(lv) * 0.85f;
            var la = a + new Vector2(3 * S);
            dl.AddRectFilled(la, la + ls + new Vector2(9 * S, 3 * S), Vg.Col(30, 20, 26, 215), 5 * S);
            dl.AddText(ImGui.GetFont(), fs * 0.85f, la + new Vector2(4.5f * S, 1.5f * S), Vg.Col(255, 226, 146), lv);
            var px = Math.Max(fs * 0.74f, Math.Min(fs, fs * (w - (10 * S)) / Math.Max(1, ImGui.CalcTextSize(name).X)));
            dl.PushClipRect(pos, max, true);
            Write(dl, name, px, new Vector2(pos.X + Math.Max(5 * S, (w - Measure(name, px).X) / 2), b.Y + (3 * S)), on ? Vg.Col(255, 226, 146) : Vg.Col(255, 246, 232));
            dl.PopClipRect();
            Write(dl, danger, fs * 0.92f, new Vector2(pos.X + ((w - Measure(danger, fs * 0.92f).X) / 2), b.Y + (4 * S) + fs), ImGui.ColorConvertFloat4ToU32(col));
            if (!over)
                continue;
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            WrapTip($"{name}\n{Loc.T("adv.desc." + place.Id)}\n\n{Loc.T("adv.creatures", string.Join(", ", place.Enemies.Select(SkillText.Foe)))}\n{Loc.T("adv.win_tip", (int)(Adv.WinChance(place) * 100))}");
        }
    }

    // ---------------- Lo que trae: dibujo y nombre ----------------

    /// <summary>Algo encontrado: su dibujo (esquina y lado), su nombre y su color.</summary>
    private readonly record struct LootChip(Action<ImDrawListPtr, Vector2, float> Draw, string Text, Vector4 Color, string? Tip = null, bool Star = false);

    /// <summary>Dibujos hechos en unidades de 40×40, centrados en su cuadro.</summary>
    private static Action<ImDrawListPtr, Vector2, float> Art(Action<Vg> draw) => (dl, p, s) => draw(new Vg(dl, p + new Vector2(s / 2), s / 42));

    private LootChip TreasureChip(TreasureDef t, int n) =>
        new(Art(v => TreasurePainter.Draw(v, t.Id, Time)), Loc.T("adv.tr." + t.Id) + (n > 1 ? $" x{n}" : string.Empty), RarityColor(t.Rarity), Loc.T("adv.rarity." + t.Rarity) + " · " + Loc.T("adv.price_each", t.Price));

    private LootChip GearChip(GearItem g) => new(Art(v => AdventureGear.Icon(v, g, Time)), GearName(g), GearColor(g), GearTip(g));

    private LootChip BaitChip(string bait, int n) => new(Art(v => TacklePainter.Bait(v, bait, Time)), $"{Loc.T("bait." + bait)} x{n} ({Loc.T("adv.bait_word")})", BaitColor);

    private LootChip SeedChip(string seed) => new(Art(v => GardenPainter.SeedPacket(v, seed, Time)), $"{Loc.T("crop." + seed)} ({Loc.T("adv.seed_word")})", EpicColor);

    private LootChip FurnitureChip(string id) => new(Art(v => ItemPainter.Icon(v, id, Time)), $"{Loc.T("item." + id)} ({Loc.T(id.StartsWith("tree_", StringComparison.Ordinal) ? "adv.tree_word" : "adv.furn_word")})", EpicColor, Star: true);

    private LootChip PaissaChip(string id) => new(Art(v => PaissaPainter.PartIcon(v, id, Time)), $"{Loc.T("pp." + id)} ({Loc.T("adv.paissa_word")})", Gold, Star: true);

    /// <summary>Etiquetas con dibujo que saltan de línea solas.</summary>
    private static void LootRow(IReadOnlyList<LootChip> chips, float width = 0)
    {
        var avail = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var gap = 5 * S;
        var icon = 30 * S;
        var h = icon + (6 * S);
        var line = ImGui.GetTextLineHeight();
        var x = 0f;
        var dl = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var at = start;
        foreach (var chip in chips)
        {
            var text = ImGui.CalcTextSize(chip.Text).X;
            var w = Math.Min(avail, icon + text + (17 * S));
            if (x > 0 && x + w > avail)
            {
                x = 0;
                at = new Vector2(start.X, at.Y + h + gap);
            }

            var pos = new Vector2(start.X + x, at.Y);
            var max = pos + new Vector2(w, h);
            Plate(dl, pos, max, PanelColor, LabelSeed(chip.Text), ImGui.ColorConvertFloat4ToU32(chip.Color with { W = chip.Star ? 1 : 0.55f }), chip.Star ? 1.8f : 1.2f, 7, 0.7f);
            var ip = pos + new Vector2(3 * S);
            Slot(dl, ip, ip + new Vector2(icon), false, 5);
            dl.PushClipRect(ip, ip + new Vector2(icon), true);
            chip.Draw(dl, ip, icon);
            dl.PopClipRect();
            var room = w - icon - (12 * S);
            var px = ImGui.GetFontSize() * Math.Clamp(room / Math.Max(1, text), 0.7f, 1);
            dl.AddText(ImGui.GetFont(), px, pos + new Vector2(icon + (8 * S), (h - (line * px / ImGui.GetFontSize())) / 2), ImGui.ColorConvertFloat4ToU32(chip.Color), chip.Text);
            if (chip.Tip != null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(pos, max))
                WrapTip(chip.Text + "\n" + chip.Tip);
            x += w + gap;
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(avail, chips.Count == 0 ? 0 : at.Y + h - start.Y));
    }

    /// <summary>Lo que trajo: objeto del Paissa, equipo (y lo que no cupo), mueble o árbol, semillas, cañas, cebos y tesoros.</summary>
    private void ResultLoot(AdventureResult r, bool justBack)
    {
        var chips = new List<LootChip>();
        if (r.Paissa != null)
            chips.Add(PaissaChip(r.Paissa));
        chips.AddRange(r.Loot.Select(GearChip));
        if (r.Furniture != null)
            chips.Add(FurnitureChip(r.Furniture));
        chips.AddRange(r.Seeds.Select(SeedChip));
        if (r.Rod != null)
            chips.Add(new(Art(v => TacklePainter.RodIcon(v, r.Rod, Time)), $"{Loc.T("rod." + r.Rod)} ({Loc.T("adv.rod_word")})", Gold, Star: true));
        if (r.Net != null)
            chips.Add(new(Art(v => TacklePainter.NetIcon(v, r.Net, Time)), $"{Loc.T("net." + r.Net)} ({Loc.T("adv.net_word")})", Gold, Star: true));
        foreach (var (bait, units) in r.Baits ?? new())
            chips.Add(BaitChip(bait, units));
        foreach (var grp in r.Treasures.GroupBy(x => x))
        {
            if (AdventureCatalog.Treasure(grp.Key) is { } t)
                chips.Add(TreasureChip(t, grp.Count()));
        }

        if (chips.Count > 0)
            LootRow(chips);
        else if (r.GearLeft == 0)
            ImGui.TextColored(Dim, Loc.T(justBack ? "adv.back_empty" : "adv.hist_empty_loot"));
        if (r.Paissa != null && justBack && !Garden.Data.Butler)
            ImGui.TextColored(Dim, Loc.T("adv.paissa_count", Adv.Data.PaissaParts.Count, AdventureCatalog.PaissaParts.Length));
        if (r.GearLeft > 0)
            ImGui.TextColored(Bad, Loc.T("adv.gear_left", r.GearLeft));
    }

    // ---------------- Vuelta ----------------

    /// <summary>Miniatura de un sitio con su marco.</summary>
    private void PlaceThumb(string place, Vector2 size)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        if (!ImGui.IsItemVisible())
            return;
        var dl = ImGui.GetWindowDrawList();
        var pad = new Vector2(2 * S);
        SceneThumbs.Draw(dl, pos + pad, pos + size - pad, place, (a, b) => AdventurePainter.Place(dl, a, b, place, 2, 0, 13));
        PictureFrame(dl, pos, pos + size);
    }

    private void AdventureResultBox(AdventureResult r)
    {
        using (var card = Card("advresult", true))
        {
            if (card.Visible)
            {
                using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
                card.Body(104 * S, 0, () => PlaceThumb(r.Place, new Vector2(100, 70) * S), () =>
                {
                    ImGui.TextColored(OutcomeColor(r.Outcome), Loc.T("adv.back_" + r.Outcome.ToString().ToLowerInvariant(), Sim.Pet.Name, Loc.T("adv.place." + r.Place)));
                    ImGui.TextWrapped(Loc.T("adv.back_stats", r.Wins, r.Losses, r.Xp, Loc.T("adv.role." + r.Role)));
                    if (r.LevelsGained > 0)
                        ImGui.TextColored(Gold, Loc.T("adv.back_level", Loc.T("adv.role." + r.Role), Adv.Level(r.Role)));
                    if (r.Love >= 0.5f)
                        ImGui.TextColored(Rosy, Loc.T("adv.back_love", Sim.Pet.Name, (int)MathF.Round(r.Love)));
                    if (r.Injured > 0)
                        ImGui.TextColored(Hurt, Loc.T("adv.back_injured", Sim.Pet.Name, Loc.T("adv.injury." + Adv.Data.Injury)));
                    ImGui.TextColored(Dim, Loc.T("adv.back_tired"));
                }, alone: false);
                ImGui.Spacing();
                ResultLoot(r, true);
                ImGui.Spacing();
                var bag = r.Loot.Count > 0 || r.Treasures.Count > 0 || r.Seeds.Count > 0 || r.Furniture != null;
                var gap = 8 * S;
                var w = Math.Min((card.Inner - gap) / 2, 230 * S);
                if (GameButton("advok", FontAwesomeIcon.Check, Loc.T("adv.back_ok"), AgainColor, new Vector2(w, GameButtonHeight), true))
                    Adv.MarkSeen();
                if (bag)
                {
                    ImGui.SameLine(0, gap);
                    if (GameButton("advbag", FontAwesomeIcon.Briefcase, Loc.T("adv.back_bag"), BoardColor, new Vector2(w, GameButtonHeight)))
                    {
                        Adv.MarkSeen();
                        advSub = 3;
                    }
                }
            }
        }

        ImGui.Spacing();
    }

    // ---------------- Historial ----------------

    /// <summary>Las últimas aventuras (como mucho 5): dónde, con qué rol, cómo fue, cuándo volvió, qué consiguió y qué trajo.</summary>
    private void AdventureHistory()
    {
        // Las partidas de antes del historial tienen al menos la última aventura.
        var list = Adv.Data.History is { Count: > 0 } h ? h : Adv.Data.Last is { } last ? new List<AdventureResult> { last } : new List<AdventureResult>();
        if (list.Count == 0)
        {
            using var wrap = ImRaii.TextWrapPos(0);
            ImGui.TextColored(Dim, Loc.T("adv.hist_none"));
            return;
        }

        for (var i = 0; i < list.Count; i++)
        {
            var r = list[i];
            using var id = ImRaii.PushId(i);
            using (var card = Card("trip" + i))
            {
                if (card.Visible)
                {
                    using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
                    card.Body(104 * S, 0, () => PlaceThumb(r.Place, new Vector2(100, 70) * S), () =>
                    {
                        ImGui.TextColored(Gold, $"{i + 1}. {Capital(Loc.T("adv.place." + r.Place))}");
                        DotLine(0, new DotPart(Loc.T("adv.hist_" + r.Outcome.ToString().ToLowerInvariant()), OutcomeColor(r.Outcome)), new DotPart(Loc.T("adv.role." + r.Role), ImGui.ColorConvertU32ToFloat4(RoleColor(r.Role))));
                        var when = r.BackUtc is { } back ? back.ToLocalTime().ToString("dd/MM HH:mm", System.Globalization.CultureInfo.InvariantCulture) : null;
                        ImGui.TextColored(Dim, when != null ? Loc.T("adv.hist_when", when, GardenView.GardenTime(r.Hours)) : Loc.T("adv.hist_long", GardenView.GardenTime(r.Hours)));
                        ImGui.TextWrapped(Loc.T("adv.back_stats", r.Wins, r.Losses, r.Xp, Loc.T("adv.role." + r.Role)));
                        if (r.LevelsGained > 0)
                            ImGui.TextColored(Gold, Loc.T("adv.hist_levels", Loc.T("adv.role." + r.Role), r.LevelsGained));
                        if (r.Love >= 0.5f)
                            ImGui.TextColored(Rosy, Loc.T("adv.hist_love", (int)MathF.Round(r.Love)));
                        if (r.Injured > 0)
                            ImGui.TextColored(Hurt, Loc.T("adv.hist_injured", Sim.Pet.Name));
                    }, alone: false);
                    ImGui.Spacing();
                    ResultLoot(r, false);
                }
            }

            ImGui.Spacing();
        }
    }

    // ---------------- En viaje ----------------

    private void AdventureProgress()
    {
        if (Adv.Data.Active is not { } a)
            return;
        var total = Math.Max(0.01, (a.EndUtc - a.StartUtc).TotalHours);
        var left = Math.Max(0, (a.EndUtc - Sim.Now).TotalHours);
        using (var card = Card("advtrip", true))
        {
            card.Body(104 * S, 0, () => PlaceThumb(a.Place, new Vector2(100, 70) * S), () =>
            {
                ImGui.TextColored(Gold, Loc.T("adv.away_at", Sim.Pet.Name, Loc.T("adv.place." + a.Place), Loc.T("adv.role." + a.Role)));
                ImGui.Spacing();
                var w = ImGui.GetContentRegionAvail().X;
                var h = 20 * S;
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(w, h));
                var dl = ImGui.GetWindowDrawList();
                NeedPainter.Tube(dl, pos, pos + new Vector2(w, h), Vg.Col(110, 164, 240), (float)(1 - (left / total)), 0, Time, 33);
                var text = Loc.T("adv.left", GardenView.GardenTime(left));
                var ts = ImGui.CalcTextSize(text);
                WriteOutlined(dl, text, ImGui.GetFontSize(), pos + ((new Vector2(w, h) - ts) / 2), Vg.Col(255, 255, 255), Vg.Col(18, 24, 44, 220), 1.2f * S);
            });
        }

        ImGui.Spacing();
        QuestionBox();
        RecallButton();

        ImGui.Spacing();
        Section(Loc.T("adv.log"), FontAwesomeIcon.Scroll);
        var events = Adv.SoFar.Reverse().ToList();
        if (events.Count == 0)
            ImGui.TextColored(Dim, Loc.T("adv.log_empty"));
        foreach (var e in events)
            LogRow(e);
    }

    /// <summary>Una línea del diario del viaje: su dibujo, la hora, lo que pasó y, si encontró algo, qué.</summary>
    private void LogRow(AdvEvent e)
    {
        var (text, col, icon) = e.Kind switch
        {
            AdvEventKind.Win when e.Small => (Loc.T("adv.ev_small_win", Loc.T("adv.enemy." + e.Enemy)), Dim, FontAwesomeIcon.Paw),
            AdvEventKind.Find when e.Small => (Loc.T("adv.ev_small_find", Loc.T("bait." + (e.Bait ?? "worm"))), Gold, FontAwesomeIcon.Box),
            AdvEventKind.Win => (Loc.T("adv.ev_win", Loc.T("adv.enemy." + e.Enemy)), Good, FontAwesomeIcon.Paw),
            AdvEventKind.Lose => (Loc.T("adv.ev_lose", Loc.T("adv.enemy." + e.Enemy)), Bad, FontAwesomeIcon.Paw),
            AdvEventKind.Find => (Loc.T("adv.ev_find"), Gold, FontAwesomeIcon.BoxOpen),
            AdvEventKind.Rest => (Loc.T("adv.ev_rest"), Dim, FontAwesomeIcon.Fire),
            AdvEventKind.Retreat => (Loc.T("adv.ev_retreat"), Bad, FontAwesomeIcon.Home),
            AdvEventKind.Choice => (ChoiceLine(e).Text, ChoiceLine(e).Col, FontAwesomeIcon.Question),
            _ => (Loc.T("adv.ev_walk"), Dim, FontAwesomeIcon.ShoePrints),
        };
        LootChip? found = e.Loot is { } g ? GearChip(g)
            : e.Treasure is { } tid && AdventureCatalog.Treasure(tid) is { } t ? TreasureChip(t, 1)
            : e.Paissa is { } part ? PaissaChip(part)
            : e.Furniture is { } furniture ? FurnitureChip(furniture)
            : e.Seed is { } seed ? SeedChip(seed)
            : null;

        var avail = ImGui.GetContentRegionAvail().X;
        var size = 36 * S;
        var pad = 5 * S;
        var pos = ImGui.GetCursorScreenPos();
        var room = avail - size - (pad * 4);
        var extra = e.Rescued ? Loc.T("adv.ev_rescued") : e.Healed ? Loc.T("adv.ev_healed") : null;
        var full = extra == null ? text : text + " " + extra;
        var ts = ImGui.CalcTextSize(full, false, room);
        var line = ImGui.GetTextLineHeight();
        var body = line + ts.Y + (found == null ? 0 : 41 * S);
        var h = Math.Max(size, body) + (pad * 2);
        ImGui.Dummy(new Vector2(avail, h));
        if (!ImGui.IsItemVisible())
            return;
        var dl = ImGui.GetWindowDrawList();
        var tint = ImGui.ColorConvertFloat4ToU32(col);
        Plate(dl, pos, pos + new Vector2(avail, h), PanelColor, LabelSeed(text), Vg.WithAlpha(tint, 0.4f), 1.2f, 7, 0.7f);
        var ip = pos + new Vector2(pad, (h - size) / 2);
        Slot(dl, ip, ip + new Vector2(size), false, 6);
        dl.PushClipRect(ip, ip + new Vector2(size), true);
        if (e.Enemy != null)
            AdventurePainter.EnemyIn(dl, ip, new Vector2(size), e.Enemy, Time, size / 50);
        else if (e.Small && e.Bait != null)
            TacklePainter.Bait(new Vg(dl, ip + new Vector2(size / 2), size / 42), e.Bait, Time);
        else
            CenteredIcon(dl, icon, ip + new Vector2(size / 2), size * 0.56f, tint);
        dl.PopClipRect();
        var x = pos.X + size + (pad * 3);
        var y = pos.Y + ((h - body) / 2);
        dl.AddText(new Vector2(x, y), ImGui.ColorConvertFloat4ToU32(Dim), GardenView.GardenTime(e.At));
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), new Vector2(x, y + line), extra != null ? ImGui.ColorConvertFloat4ToU32(e.Rescued ? Gold : Good) : tint, full, room);
        if (found is not { } chip)
            return;
        var next = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(new Vector2(x, y + line + ts.Y + (4 * S)));
        LootRow(new[] { chip }, room);
        ImGui.SetCursorScreenPos(next);
    }

    /// <summary>Abre la pestaña Aventura en el viaje (donde salen las opciones de la pregunta).</summary>
    public void ShowAdventureTrip()
    {
        tab = AdventureTab;
        advSub = 0;
    }

    /// <summary>Último fotograma en que se vio la pregunta, y desde cuándo está a la vista sin cortes.</summary>
    private int questionFrame = -10;
    private long questionSince;

    /// <summary>
    /// Las opciones no se pueden pulsar hasta un momento después de que la pregunta aparezca:
    /// así un clic que iba a otra cosa (el doble clic que abre la ventana, cambiar de pestaña...)
    /// no responde sin querer.
    /// </summary>
    private const int QuestionArmMs = 800;

    /// <summary>La pregunta que te está haciendo, con un botón por opción. Si no respondes a tiempo, decide él.</summary>
    private void QuestionBox()
    {
        if (Adv.OpenQuestion is not { } q || QuestionCatalog.Get(q.Id) is not { } def)
            return;
        var frame = ImGui.GetFrameCount();
        if (frame - questionFrame > 1)
            questionSince = Environment.TickCount64;
        questionFrame = frame;
        var armed = Environment.TickCount64 - questionSince >= QuestionArmMs;
        using (var card = Card("advquestion", true))
        {
            if (card.Visible)
            {
                using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
                ImGui.TextColored(Gold, Loc.T("adv.q_title", Sim.Pet.Name));
                ImGui.TextWrapped(Loc.T("adv.q." + q.Id));
                ImGui.Spacing();
                for (var i = 0; i < def.Options.Length; i++)
                {
                    if (GameButton("qopt" + i, FontAwesomeIcon.HandPointRight, Loc.T($"adv.q.{q.Id}.{i}"), BoardColor, new Vector2(card.Inner, GameButtonHeight), false, armed))
                        Service.AnswerQuestion(i);
                    ImGui.Spacing();
                }

                ImGui.TextColored(Dim, Loc.T("adv.q_left", Sim.Pet.Name, GardenView.GardenTime(Adv.QuestionLeft(q))));
            }
        }

        ImGui.Spacing();
    }

    /// <summary>Texto del registro para una pregunta ya respondida.</summary>
    private (string Text, Vector4 Col) ChoiceLine(AdvEvent e)
    {
        var option = Loc.T($"adv.q.{e.Question}.{e.Option}");
        var who = Loc.T(e.Auto ? "adv.q_auto" : "adv.q_you", Sim.Pet.Name, option);
        var result = Loc.T("adv.q_res." + (e.Result ?? "calm"), e.Xp);
        var col = e.Result switch { "good" or "found" => Gold, "bad" => Bad, "healed" or "rest" => Good, _ => Dim };
        return ($"{who} {result}", col);
    }

    /// <summary>Nombre de lo que dio un efecto: un tesoro o una cosecha rara («crop:id»).</summary>
    private static string BuffSource(string source) =>
        source.StartsWith("crop:", StringComparison.Ordinal) ? Loc.T("crop." + source[5..]) : Loc.T("adv.tr." + source);

    /// <summary>Hacerle volver antes de tiempo, con aviso de lo que cuesta.</summary>
    private void RecallButton()
    {
        if (!recallAsk)
        {
            if (GameButton("recall", FontAwesomeIcon.Home, Loc.T("adv.recall"), ExitColor, new Vector2(Math.Min(ImGui.GetContentRegionAvail().X, 260 * S), GameButtonHeight), false, true, Loc.T("adv.recall_tip")))
                recallAsk = true;
            return;
        }

        using var card = Card("recallask", true);
        if (!card.Visible)
            return;
        using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
        ImGui.TextColored(Orange, Loc.T("adv.recall_title", Sim.Pet.Name));
        ImGui.TextWrapped(Loc.T("adv.recall_warn", (int)AdventureCatalog.RecallTired, (int)AdventureCatalog.RecallSad));
        ImGui.Spacing();
        var gap = 8 * S;
        var w = Math.Min((card.Inner - gap) / 2, 230 * S);
        if (GameButton("recallyes", FontAwesomeIcon.Home, Loc.T("adv.recall_yes"), ExitColor, new Vector2(w, GameButtonHeight)))
        {
            recallAsk = false;
            Adv.Recall();
        }

        ImGui.SameLine(0, gap);
        if (GameButton("recallno", FontAwesomeIcon.Hiking, Loc.T("adv.recall_no"), AgainColor, new Vector2(w, GameButtonHeight)))
            recallAsk = false;
    }
}
