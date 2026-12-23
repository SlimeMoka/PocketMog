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

/// <summary>
/// Pueblo > Lago Moguri. A la izquierda, la zona elegida y la pesca; a la derecha, cuatro pestañas: las zonas de hoy,
/// las cañas y los cebos, la nevera (vender lo pescado) y el álbum con los 108 peces.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Sitio del lago dentro del Pueblo.</summary>
    private const int LakePlaceSub = 2;

    private readonly FishingView fishView = new();
    private readonly Random fishRng = new();
    private Fishing? fishing;
    private string lakeZone = string.Empty;
    private int lakeSub;

    private LakeSim Lake => Sim.Lake;

    private bool OnLake => tab == TownTab && townSub == LakePlaceSub;

    /// <summary>Se ve el lago a la izquierda (si duerme, está de aventura o es un huevo, se ve la casa).</summary>
    private bool LakeOnScreen => OnLake && !Sim.Away && !Sim.Pet.Sleeping && !Sim.IsEgg;

    /// <summary>Zona que se está mirando (si aún no ha elegido, la primera de las abiertas).</summary>
    private LakeZoneDef LakeSpot
    {
        get
        {
            if (LakeCatalog.Zone(lakeZone) is not { } z)
            {
                lakeZone = Lake.OpenToday[0];
                z = LakeCatalog.Zone(lakeZone)!;
            }

            return z;
        }
    }

    private void StartFishing()
    {
        var can = Lake.CanFish();
        if (can != ActionResult.Ok)
        {
            Show(can);
            return;
        }

        var zone = LakeSpot.Id;
        fishView.Reset();
        fishing = new Fishing(fishRng, () => Lake.Pick(zone), GameDifficulty.Normal, Lake.Gear(zone));
    }

    private void StopFishing()
    {
        fishing = null;
        fishView.Reset();
    }

    // ---------------- La escena ----------------

    /// <summary>Lado izquierdo: la zona con el moogle y, si está pescando, el minijuego.</summary>
    private void DrawLakeScene(Vector2 size, float dt)
    {
        var zone = LakeSpot;
        var open = Lake.IsOpen(zone.Id);

        // Se acaba si se duerme, se va, se cierra la zona... (pero deja terminar la pieza que tenga enganchada).
        if (fishing is { Phase: FishingPhase.Ready } && (!open || Lake.CanFish() != ActionResult.Ok))
        {
            Show(open ? Lake.CanFish() : ActionResult.Locked, open ? null : Loc.T("lake.closed_now"));
            if (!open)
            {
                message = Loc.T("lake.closed_now");
                messageUntil = DateTime.UtcNow.AddSeconds(4);
            }

            StopFishing();
        }

        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##lake", size);
        var space = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput;
        var pressed = ImGui.IsItemClicked(ImGuiMouseButton.Left) || (space && ImGui.IsKeyPressed(ImGuiKey.Space, false));
        var held = ImGui.IsItemActive() || (space && ImGui.IsKeyDown(ImGuiKey.Space));
        if (fishing != null)
        {
            Service.MarkBusy();
            if (fishing.Phase == FishingPhase.Ready && fishing.Gear.Rod != Lake.Rod)
                fishing.Gear = Lake.Gear(zone.Id);
            FishStep(fishing, dt, held, pressed);
        }

        var look = Service.Look();
        if (look.Stage == Stage.Egg)
            look = look with { Stage = Stage.Baby };
        var pose = MogPose.Neutral;
        pose.Bob = MathF.Sin(Time * 2) * 1.2f;
        pose.LookX = 0.6f;
        pose.Eyes = Time % 4.3f < 0.14f ? Eyes.Closed : Eyes.Open;
        dl.PushClipRect(min, min + size, true);
        fishView.RodShown = Lake.Rod;
        fishView.Draw(dl, min, size, zone.Id, Lake.Now, fishing, look, pose, Service.Sounds, Time, dt);
        if (fishing != null)
        {
            if (fishing.Phase == FishingPhase.Landed && fishing.Clock > 0.75f)
                fishView.Card(dl, min, size, Time, fishing.Clock - 0.75f);
            else
                FishHint(dl, min, size, FishingView.Hint(fishing), fishing.Phase);
        }
        else
        {
            LakeLabel(dl, min, size, Loc.T(zone.NameKey), open);
        }

        dl.PopClipRect();

        // Botones, debajo de la escena.
        ImGui.Spacing();
        var tall = ImGui.GetFrameHeight() * 1.25f;
        var wide = new Vector2(size.X - tall - (6 * S), tall);
        if (fishing != null)
        {
            // Del mismo alto que «¡A pescar!» y con la misma línea debajo, para que nada se mueva al empezar.
            if (UiKit.GameButton("lakestop", FontAwesomeIcon.DoorOpen, Loc.T("lake.stop"), UiKit.ExitColor, wide))
                StopFishing();
            WildBigButton("lake", tall);
            ImGui.TextColored(Dim, Loc.T("lake.energy", LakeCatalog.CatchEnergy, LakeCatalog.MissEnergy));
            TackleBar(size.X);
            return;
        }

        var can = Lake.CanFish();
        using (ImRaii.Disabled(!open || can != ActionResult.Ok))
        {
            using var gold = ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.62f, 0.46f, 0.12f, 1), open)
                .Push(ImGuiCol.ButtonHovered, new Vector4(0.75f, 0.57f, 0.18f, 1), open)
                .Push(ImGuiCol.ButtonActive, new Vector4(0.85f, 0.66f, 0.25f, 1), open);
            if (IconButton(FontAwesomeIcon.Fish, Loc.T(open ? "lake.go" : "lake.closed"), wide))
                StartFishing();
        }

        WildBigButton("lake", tall);

        if (!open)
            ImGui.TextColored(Dim, Loc.T("lake.closed_tip"));
        else if (can != ActionResult.Ok)
            ImGui.TextColored(Bad, Loc.T("res." + can, Sim.Pet.Name));
        else
            ImGui.TextColored(Dim, Loc.T("lake.energy", LakeCatalog.CatchEnergy, LakeCatalog.MissEnergy));
        TackleBar(size.X);
    }

    /// <summary>Agrandar el lago o los bosques, al lado del botón de empezar o terminar.</summary>
    private void WildBigButton(string what, float tall)
    {
        ImGui.SameLine(0, 6 * S);
        if (!BigGameButton(what + "big", Config.WildBig, what, new Vector2(tall), false))
            return;
        Config.WildBig = !Config.WildBig;
        Config.Save();
    }

    /// <summary>Avanza la pesca y guarda lo que se saque.</summary>
    private void FishStep(Fishing game, float dt, bool held, bool pressed)
    {
        var before = game.Phase;
        switch (before)
        {
            case FishingPhase.Landed when game.Clock > 1.3f && pressed:
            case FishingPhase.Lost when game.Clock > 1.9f || (game.Clock > 0.5f && pressed):
                fishView.Caught = null;
                game.Again();
                return;
        }

        game.Update(dt, held, pressed);
        if (game.Phase == before)
            return;
        if (game.Phase == FishingPhase.Landed)
        {
            var got = Lake.Land(game.Fish!, Lake.RollSize(game.Skill, game.Bait));
            fishView.Caught = got;
            fishView.CardFoot = Loc.T(got.Quality == FishQuality.Platinum ? "fishing.card_museum" : "fishing.card_price", LakeCatalog.PriceOf(got.Fish, got.Quality)) + " " + Loc.T("fishing.card_next");
        }
        else if (game.Phase == FishingPhase.Lost)
        {
            Lake.Miss();
        }
    }

    /// <summary>Letrero de lo que toca hacer, abajo del todo.</summary>
    internal static void FishHint(ImDrawListPtr dl, Vector2 min, Vector2 size, string text, FishingPhase phase) =>
        SceneHint(dl, min, size, text, phase == FishingPhase.Bite, phase == FishingPhase.Fight ? 74 : 12);

    private static void SceneHint(ImDrawListPtr dl, Vector2 min, Vector2 size, string text, bool strong, float margin, float? top = null)
    {
        if (text.Length == 0)
            return;
        var width = size.X - (margin * size.Y / 330f);
        var lines = WrapToWidth(text, width - (24 * S));
        var line = ImGui.GetTextLineHeight();
        var ts = new Vector2(lines.Max(l => ImGui.CalcTextSize(l).X), lines.Count * line);
        var box = ts + new Vector2(22, 10) * S;
        var at = min + new Vector2((width - box.X) / 2 + (6 * S), top ?? (size.Y - box.Y - (7 * S)));
        dl.AddRectFilled(at, at + box, strong ? Vg.Col(222, 74, 72, 240) : Vg.Col(20, 26, 48, 205), 9 * S);
        dl.AddRect(at, at + box, strong ? Vg.Col(255, 255, 255) : Vg.Col(255, 246, 224, 170), 9 * S, ImDrawFlags.None, 1.4f * S);
        for (var i = 0; i < lines.Count; i++)
            dl.AddText(at + new Vector2((box.X - ImGui.CalcTextSize(lines[i]).X) / 2, (5 * S) + (i * line)), Vg.Col(255, 255, 255), lines[i]);
    }

    private static void LakeLabel(ImDrawListPtr dl, Vector2 min, Vector2 size, string name, bool open)
    {
        var icon = ImGui.GetTextLineHeight() * 0.9f;
        var text = ImGui.CalcTextSize(name);
        var box = new Vector2(text.X + icon + (20 * S), text.Y + (8 * S));
        var at = min + new Vector2(6 * S);
        dl.AddRectFilled(at, at + box, Vg.Col(20, 26, 48, 190), 8 * S);
        CenteredIcon(dl, open ? FontAwesomeIcon.MapMarkerAlt : FontAwesomeIcon.Lock, at + new Vector2((8 * S) + (icon / 2), box.Y / 2), icon, open ? Vg.Col(255, 210, 90) : Vg.Col(200, 205, 220));
        dl.AddText(at + new Vector2(icon + (13 * S), 4 * S), Vg.Col(255, 255, 255), name);
    }

    // ---------------- El lado derecho ----------------

    private void DrawLake()
    {
        var total = Lake.Total;
        var tabs = new[]
        {
            new TileTab(FontAwesomeIcon.MapMarkedAlt, Loc.T("lake.tab_zones"), Vg.Col(110, 190, 230), 0, Loc.T("lake.tab_zones_tip")),
            new TileTab(FontAwesomeIcon.Toolbox, Loc.T("lake.tab_tackle"), Vg.Col(240, 140, 120), 0, Loc.T("lake.tab_tackle_tip")),
            new TileTab(FontAwesomeIcon.Snowflake, Loc.T("lake.tab_fridge", total), Vg.Col(150, 210, 245), 0, Loc.T("lake.tab_fridge_tip")),
            new TileTab(FontAwesomeIcon.BookOpen, Loc.T("lake.tab_album", Lake.Species, LakeCatalog.Fish.Length), Vg.Col(240, 190, 100), 0, Loc.T("lake.tab_album_tip")),
        };
        lakeSub = SmallPills("laketabs", tabs, Math.Clamp(lakeSub, 0, tabs.Length - 1));
        ImGui.Spacing();
        switch (lakeSub)
        {
            case 0:
                LakeZones();
                break;
            case 1:
                LakeTackle();
                break;
            case 2:
                LakeFridge();
                break;
            default:
                LakeAlbum();
                break;
        }
    }

    /// <summary>«De noche, llueve».</summary>
    private string LakeWeatherText()
    {
        var now = Lake.Now;
        return Loc.T("lake.now", Loc.T(now.Night ? "fish.t.night" : now.Twilight ? "fish.t.twilight" : "fish.t.day"), Loc.T("lake.sky." + now.Sky.ToString().ToLowerInvariant()));
    }

    private void LakeZones()
    {
        DotLine(
            0,
            new DotPart(LakeWeatherText(), Gold),
            new DotPart(Loc.T("lake.reset", Hours((float)DailyCatalog.UntilReset(DateTime.UtcNow).TotalHours)), Dim));
        var today = Lake.OpenToday;
        Section(Loc.T("lake.open_today"), FontAwesomeIcon.DoorOpen, $"{today.Length}/{LakeCatalog.Zones.Length}");
        LakeCards("##lakeopen", LakeCatalog.Zones.Where(z => today.Contains(z.Id)).Select(z => z.Id), null);

        // Los nueve de la zona elegida, de un vistazo.
        var zone = LakeSpot;
        Section(Loc.T("lake.fish_of", Loc.T(zone.NameKey)), FontAwesomeIcon.Fish, $"{Lake.SpeciesIn(zone.Id)}/{LakeCatalog.InZone(zone.Id).Count()}");
        FishStrip(zone.Id);

        if (Fold("lake_other", Loc.T("lake.closed_today"), FontAwesomeIcon.Lock, (LakeCatalog.Zones.Length - today.Length).ToString()))
        {
            var wait = LakeCatalog.Zones.Where(z => !today.Contains(z.Id)).ToDictionary(z => z.Id, z => DaysToOpen(z.Id, LakeCatalog.OpenZones));
            LakeCards("##lakeshut", wait.OrderBy(x => x.Value).Select(x => x.Key), wait);
        }
    }

    private int DaysToOpen(string zone, Func<string, string[]> open)
    {
        for (var i = 1; i < 8; i++)
        {
            if (open(DailyCatalog.GameDay(Sim.Now.AddDays(i))).Contains(zone))
                return i;
        }

        return 7;
    }

    private void LakeCards(string id, IEnumerable<string> zones, Dictionary<string, int>? wait) => PlaceCards(
        id,
        zones,
        wait,
        LakeSpot.Id,
        fishing == null,
        z => "lake.zone." + z,
        (dl, a, b, z) => ScenePainter.Lake(dl, a, b, z, Time, Lake.Now),
        z =>
        {
            var all = LakeCatalog.InZone(z).Count();
            var have = Lake.SpeciesIn(z);
            DotLine(
                0,
                new DotPart(Loc.T("lake.zone_album", have, all), have == all ? Good : Dim),
                new DotPart(wait == null ? Loc.T("lake.zone_bites", Lake.Biting(z).Count(), all) : string.Empty, new Vector4(0.6f, 0.75f, 1f, 1)));
        },
        z => lakeZone = z);

    /// <summary>Tarjetas de zonas (del lago o de los bosques) con su dibujo. <paramref name="wait"/>: días que faltan para que abra cada una.</summary>
    private void PlaceCards(string id, IEnumerable<string> zones, Dictionary<string, int>? wait, string chosenId, bool free, Func<string, string> nameKey, Action<ImDrawListPtr, Vector2, Vector2, string> scene, Action<string> facts, Action<string> pick)
    {
        var (go, here) = (Loc.T("lake.pick"), Loc.T("lake.picked"));
        using var grid = Cards(id, 268);
        if (!grid.Open)
            return;
        foreach (var z in zones)
        {
            using var pid = ImRaii.PushId(z);
            var chosen = z == chosenId;
            using var card = grid.Next(chosen);
            var thumb = new Vector2(76, 57) * S;
            card.Body(
                thumb.X,
                SideWidth(go, here),
                () =>
                {
                    var pos = IconBox(thumb);
                    var dl = ImGui.GetWindowDrawList();
                    dl.PushClipRect(pos, pos + thumb, true);
                    scene(dl, pos, pos + thumb, z);
                    if (wait != null)
                    {
                        dl.AddRectFilled(pos, pos + thumb, Vg.Col(16, 20, 38, 150));
                        CenteredIcon(dl, FontAwesomeIcon.Lock, pos + (thumb / 2), 20 * S, Vg.Col(235, 238, 250), 1.2f);
                    }

                    dl.PopClipRect();
                },
                () =>
                {
                    ImGui.TextColored(wait == null ? Gold : Dim, Loc.T(nameKey(z)));
                    if (wait != null)
                        ImGui.TextColored(Dim, Loc.T(wait[z] == 1 ? "lake.opens_1" : "lake.opens", wait[z]));
                    facts(z);
                },
                () =>
                {
                    if (SideButton(chosen ? here : go, !chosen && free))
                        pick(z);
                });
        }
    }

    /// <summary>Fila de iconos que salta de línea. <paramref name="draw"/> dibuja uno y dice si sale ahora y su aviso.</summary>
    private static void IconStrip<T>(IEnumerable<T> items, float size, Func<T, Vector2, float, (bool Now, string Tip)> draw)
    {
        var gap = 5 * S;
        var right = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        var first = true;
        foreach (var item in items)
        {
            if (!first)
            {
                ImGui.SameLine(0, gap);
                if (ImGui.GetCursorScreenPos().X + size > right)
                    ImGui.NewLine();
            }

            first = false;
            var pos = IconBox(new Vector2(size));
            var dl = ImGui.GetWindowDrawList();
            dl.PushClipRect(pos, pos + new Vector2(size), true);
            var (now, tip) = draw(item, pos, size);
            if (!now)
                dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(24, 24, 34, 130), 6 * S);
            dl.PopClipRect();
            if (now)
                dl.AddRect(pos, pos + new Vector2(size), Vg.Col(130, 215, 140, 170), 6 * S, ImDrawFlags.None, 1.4f * S);
            if (ImGui.IsItemHovered())
                WrapTip(tip);
        }
    }

    /// <summary>Fila con los peces de una zona: en sombra los que faltan y apagados los que ahora no pican.</summary>
    private void FishStrip(string zone)
    {
        IconStrip(LakeCatalog.InZone(zone), 44 * S, (f, pos, size) =>
        {
            var known = Lake.RecordOf(f.Id) != null;
            var bites = LakeCatalog.Bites(f, Lake.Now);
            FishPainter.Draw(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2), size / 58f), f, Time, bites ? 1 : 0.3f, !known);
            return (bites, (known ? Loc.T(f.NameKey) : "???") + "\n" + FishWhen(f) + "\n" + Loc.T(bites ? "lake.bites_now" : "lake.bites_no"));
        });
        ImGui.TextColored(Dim, Loc.T("lake.strip_tip"));
    }

    /// <summary>Cuándo pica: «Solo de noche · con lluvia» o «A cualquier hora».</summary>
    private static string FishWhen(FishDef f) => WhenText(f.Time, f.Sky, f.Season);

    private static string WhenText(FishTime time, FishSky sky, Season? when)
    {
        var parts = new List<string>();
        if (time != FishTime.Any)
            parts.Add(Loc.T("fish.t." + time.ToString().ToLowerInvariant()));
        if (sky != FishSky.Any)
            parts.Add(Loc.T("fish.w." + sky.ToString().ToLowerInvariant()));
        if (when is { } season)
            parts.Add(Loc.T("fish.season", Loc.T(Seasons.Key(season))));
        return parts.Count == 0 ? Loc.T("fish.anytime") : Loc.T("fish.only", string.Join(" · ", parts));
    }

    /// <summary>Para qué sirve: cocina, vecinos o solo para vender (y siempre, el de platino, para el museo).</summary>
    private static string FishUses(FishDef f)
    {
        var parts = new List<string>();
        if (f.Cook)
            parts.Add(Loc.T("fish.use_cook"));
        if (f.Asked)
            parts.Add(Loc.T("fish.use_asked"));
        if (parts.Count == 0)
            parts.Add(Loc.T("fish.use_sell"));
        return string.Join(" · ", parts);
    }

    // ---------------- La nevera ----------------

    private void LakeFridge()
    {
        if (Lake.Total == 0)
        {
            ImGui.TextColored(Dim, Loc.T("lake.fridge_empty"));
            return;
        }

        var spare = Lake.SpareValue;
        using (ImRaii.Disabled(spare <= 0))
        {
            if (ActionButton(FontAwesomeIcon.Coins, Loc.T("lake.sell_spare", spare), spare > 0))
            {
                var got = Lake.SellSpare();
                message = Loc.T("lake.sold", got);
                messageUntil = DateTime.UtcNow.AddSeconds(4);
                Service.Sounds.Play(SoundCue.Coin);
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            WrapTip(Loc.T("lake.sell_spare_tip"));
        ImGui.TextColored(Dim, Loc.T("lake.fridge_tip"));
        ImGui.Spacing();

        var (one, all) = (Loc.T("lake.sell_one"), Loc.T("lake.sell_all"));
        using var grid = Cards("##fridge", 300);
        if (!grid.Open)
            return;
        var piles = Lake.Data.Bag.Keys.Select(k => (Key: k, Parsed: LakeCatalog.ParseKey(k)))
            .Select(x => (x.Key, Fish: LakeCatalog.Get(x.Parsed.Fish), x.Parsed.Quality))
            .Where(x => x.Fish != null)
            .OrderByDescending(x => x.Quality).ThenByDescending(x => x.Fish!.Rarity).ThenBy(x => Loc.T(x.Fish!.NameKey))
            .ToList();
        foreach (var (key, fish, quality) in piles)
        {
            using var pid = ImRaii.PushId(key);
            var f = fish!;
            var units = Lake.Data.Bag.GetValueOrDefault(key);
            var sell = Lake.Sellable(key);
            using var card = grid.Next(quality == FishQuality.Platinum);
            card.Body(
                54 * S,
                SideWidth(one, all),
                () => FishIcon(f, quality, 54 * S),
                () =>
                {
                    ImGui.TextColored(Gold, Loc.T(f.NameKey));
                    InlineText(new Vector4(1, 1, 1, 1), $"x{units}");
                    ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(FishPainter.QualityColor(quality)), Loc.T("fish.q." + quality.ToString().ToLowerInvariant()));
                    ImGui.TextColored(Dim, Loc.T("lake.each", Lake.Price(key)) + (f.Cook || f.Asked ? " · " + FishUses(f) : string.Empty));
                    if (quality == FishQuality.Platinum && !f.Sea)
                        ImGui.TextColored(new Vector4(0.75f, 0.9f, 1f, 1), Loc.T("lake.museum"));
                },
                () =>
                {
                    var n = SideButton(one, sell > 0) ? 1 : 0;
                    if (SideButton(all, sell > 1))
                        n = sell;
                    if (n <= 0)
                        return;
                    message = Loc.T("lake.sold", Lake.Sell(key, n));
                    messageUntil = DateTime.UtcNow.AddSeconds(4);
                    Service.Sounds.Play(SoundCue.Coin);
                });
        }
    }

    private void FishIcon(FishDef f, FishQuality? quality, float size)
    {
        var pos = IconBox(new Vector2(size));
        var dl = ImGui.GetWindowDrawList();
        FishPainter.Draw(new Vg(dl, pos + new Vector2(size / 2), size / 58f), f, Time);
        if (quality is { } q)
            FishPainter.Medal(new Vg(dl, pos + new Vector2(size - (8 * S), size - (13 * S)), 0.8f * S), q, Time);
        if (ImGui.IsItemHovered())
            WrapTip(Loc.T(f.NameKey) + "\n" + Loc.T(f.NameKey + ".d"));
    }

    // ---------------- El álbum ----------------

    private void LakeAlbum()
    {
        var zone = LakeSpot;
        ZonePicker(
            "##lakezone",
            LakeCatalog.Zones.Select(z => (z.Id, $"{Loc.T(z.NameKey)}  {Lake.SpeciesIn(z.Id)}/{LakeCatalog.InZone(z.Id).Count()}")).ToArray(),
            zone.Id,
            fishing == null,
            z => lakeZone = z);

        DotLine(
            0,
            new DotPart(Loc.T("lake.total_species", Lake.Species, LakeCatalog.Fish.Length), Gold),
            new DotPart(Loc.T("lake.total_platinum", Lake.Data.Album.Values.Count(r => r is { Best: FishQuality.Platinum }), LakeCatalog.Fish.Length), new Vector4(0.75f, 0.9f, 1f, 1)),
            new DotPart(Loc.T("lake.total_caught", Lake.Data.Caught, FishingView.Weight((float)Lake.Data.Kilos)), Dim));
        ImGui.Spacing();

        using var grid = Cards("##album", 262);
        if (!grid.Open)
            return;
        foreach (var f in LakeCatalog.InZone(zone.Id))
        {
            using var pid = ImRaii.PushId(f.Id);
            var r = Lake.RecordOf(f.Id);
            using var card = grid.Next(r is { Best: FishQuality.Platinum });
            card.Body(
                72 * S,
                0,
                () =>
                {
                    var size = 72 * S;
                    var pos = IconBox(new Vector2(size), r == null);
                    var dl = ImGui.GetWindowDrawList();
                    FishPainter.Draw(new Vg(dl, pos + new Vector2(size / 2), size / 58f), f, Time, 1, r == null);
                    if (r != null)
                        FishPainter.Medal(new Vg(dl, pos + new Vector2(size - (9 * S), size - (14 * S)), 0.9f * S), r.Best, Time);
                },
                () =>
                {
                    ImGui.TextColored(r != null ? Gold : Dim, r != null ? Loc.T(f.NameKey) : "???");
                    ImGui.TextColored(RarityColor(f.Rarity), Loc.T("fish.r." + f.Rarity.ToString().ToLowerInvariant()));
                    if (r != null)
                        ImGui.TextUnformatted(Loc.T("lake.record", FishingView.Size(r.BestCm), FishingView.Weight(r.BestKg), r.Count));
                    ImGui.TextColored(LakeCatalog.Bites(f, Lake.Now) ? Good : Dim, FishWhen(f));
                    if (r != null)
                        ImGui.TextColored(Dim, Loc.T("lake.uses", FishUses(f)));
                    if (r != null)
                        ImGui.TextColored(Dim, Loc.T(f.NameKey + ".d"));
                },
                null);
        }
    }

    /// <summary>Flechas y lista para pasar de una zona del álbum a otra.</summary>
    private static void ZonePicker(string id, (string Id, string Label)[] zones, string chosen, bool free, Action<string> pick)
    {
        var at = Math.Max(0, Array.FindIndex(zones, z => z.Id == chosen));
        using var off = ImRaii.Disabled(!free);
        if (IconOnly(FontAwesomeIcon.ChevronLeft, id + "prev", Loc.T("lake.prev")))
            pick(zones[(at + zones.Length - 1) % zones.Length].Id);
        ImGui.SameLine();
        var arrow = ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.X + (10 * S);
        ImGui.SetNextItemWidth(Math.Max(90 * S, Math.Min(330 * S, ImGui.GetContentRegionAvail().X - arrow)));
        using (var combo = ImRaii.Combo(id, zones[at].Label))
        {
            if (combo)
            {
                foreach (var z in zones)
                {
                    if (ImGui.Selectable(z.Label, z.Id == chosen))
                        pick(z.Id);
                }
            }
        }

        ImGui.SameLine();
        if (IconOnly(FontAwesomeIcon.ChevronRight, id + "next", Loc.T("lake.next")))
            pick(zones[(at + 1) % zones.Length].Id);
    }

    private static Vector4 RarityColor(FishRarity r) => r switch
    {
        FishRarity.Legend => new Vector4(1f, 0.8f, 0.4f, 1),
        FishRarity.Rare => new Vector4(0.82f, 0.65f, 1f, 1),
        FishRarity.Uncommon => new Vector4(0.55f, 0.82f, 1f, 1),
        _ => new Vector4(0.78f, 0.84f, 0.8f, 1),
    };
}
