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
/// Pueblo > Bosques Moguris. A la izquierda, el bosque elegido y la caza con red; a la derecha, cuatro pestañas: los bosques de hoy,
/// las redes, la caja (vender los repetidos) y el álbum con los 120 bichos.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Sitio de los bosques dentro del Pueblo.</summary>
    private const int WoodsPlaceSub = 3;

    private static readonly Vector4 PlatinumText = new(0.75f, 0.9f, 1f, 1);

    private readonly HuntView huntView = new();
    private BugHunt? hunting;
    private string woodZone = string.Empty;
    private int woodsSub;

    private WoodsSim Woods => Sim.Woods;

    private bool InWoods => tab == TownTab && townSub == WoodsPlaceSub;

    /// <summary>Se ve el bosque a la izquierda (si duerme, está de aventura o es un huevo, se ve la casa).</summary>
    private bool WoodsOnScreen => InWoods && !Sim.Away && !Sim.Pet.Sleeping && !Sim.IsEgg;

    /// <summary>Bosque que se está mirando (si aún no ha elegido, el primero de los abiertos).</summary>
    private WoodZoneDef WoodSpot
    {
        get
        {
            if (WoodsCatalog.Zone(woodZone) is not { } z)
            {
                woodZone = Woods.OpenToday[0];
                z = WoodsCatalog.Zone(woodZone)!;
            }

            return z;
        }
    }

    private void StartHunting()
    {
        var can = Woods.CanHunt();
        if (can != ActionResult.Ok)
        {
            Show(can);
            return;
        }

        var zone = WoodSpot.Id;
        huntView.Reset();
        hunting = new BugHunt(fishRng, () => Woods.Pick(zone), Woods.Net);
    }

    private void StopHunting()
    {
        hunting = null;
        huntView.Reset();
    }

    // ---------------- La escena ----------------

    /// <summary>Lado izquierdo: el bosque con el moogle y, si está cazando, el minijuego.</summary>
    private void DrawWoodsScene(Vector2 size, float dt)
    {
        var zone = WoodSpot;
        var open = Woods.IsOpen(zone.Id);

        // Se acaba si se duerme, se cansa, cambia el día... (pero deja terminar con el bicho que ya ha salido).
        if (hunting is { Phase: HuntPhase.Rustle } && (!open || Woods.CanHunt() != ActionResult.Ok))
        {
            if (open)
                Show(Woods.CanHunt());
            else
                Say(Loc.T("woods.closed_now"));
            StopHunting();
        }

        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##woods", size);
        var over = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var space = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput;
        var pressed = ImGui.IsItemClicked(ImGuiMouseButton.Left) || (space && ImGui.IsKeyPressed(ImGuiKey.Space, false));
        if (hunting != null)
        {
            Service.MarkBusy();
            if (hunting.Phase is HuntPhase.Rustle or HuntPhase.Lost)
                hunting.Tool = Woods.Net;
            HuntStep(hunting, dt, over ? HuntView.ToScene(ImGui.GetIO().MousePos, min, size) : null, pressed, HuntView.WidthOf(size));
        }

        var look = Service.Look();
        if (look.Stage == Stage.Egg)
            look = look with { Stage = Stage.Baby };
        var pose = MogPose.Neutral;
        pose.Bob = MathF.Sin(Time * 2) * 1.2f;
        pose.LookX = 0.6f;
        pose.ArmR = 5;
        pose.Eyes = Time % 4.3f < 0.14f ? Eyes.Closed : Eyes.Open;
        dl.PushClipRect(min, min + size, true);
        huntView.NetShown = Woods.Net;
        huntView.Draw(dl, min, size, zone.Id, Woods.Now, hunting, look, pose, Service.Sounds, Time, dt);
        if (hunting != null)
        {
            if (hunting.Phase == HuntPhase.Caught && hunting.Clock > 0.75f)
                huntView.Card(dl, min, size, Time, hunting.Clock - 0.75f);
            else
                SceneHint(dl, min, size, HuntView.Hint(hunting), hunting is { Phase: HuntPhase.Chase, Tired: true }, 12, 36 * size.Y / 330f);
        }
        else
        {
            LakeLabel(dl, min, size, Loc.T(zone.NameKey), open);
        }

        dl.PopClipRect();

        // Botones, debajo de la escena: del mismo alto se esté cazando o no, para que nada se mueva al empezar.
        ImGui.Spacing();
        var tall = ImGui.GetFrameHeight() * 1.25f;
        var button = new Vector2(size.X - tall - (6 * S), tall);
        if (hunting != null)
        {
            if (UiKit.GameButton("woodsstop", FontAwesomeIcon.DoorOpen, Loc.T("woods.stop"), UiKit.ExitColor, button))
                StopHunting();
            WildBigButton("woods", tall);
            ImGui.TextColored(Dim, Loc.T("woods.energy", WoodsCatalog.CatchEnergy, WoodsCatalog.MissEnergy));
            NetBar(size.X);
            return;
        }

        var can = Woods.CanHunt();
        using (ImRaii.Disabled(!open || can != ActionResult.Ok))
        {
            using var gold = ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.62f, 0.46f, 0.12f, 1), open)
                .Push(ImGuiCol.ButtonHovered, new Vector4(0.75f, 0.57f, 0.18f, 1), open)
                .Push(ImGuiCol.ButtonActive, new Vector4(0.85f, 0.66f, 0.25f, 1), open);
            if (IconButton(FontAwesomeIcon.Bug, Loc.T(open ? "woods.go" : "woods.closed"), button))
                StartHunting();
        }

        WildBigButton("woods", tall);

        if (!open)
            ImGui.TextColored(Dim, Loc.T("woods.closed_tip"));
        else if (can != ActionResult.Ok)
            ImGui.TextColored(Bad, Loc.T("res." + can, Sim.Pet.Name));
        else
            ImGui.TextColored(Dim, Loc.T("woods.energy", WoodsCatalog.CatchEnergy, WoodsCatalog.MissEnergy));
        NetBar(size.X);
    }

    private void Say(string text)
    {
        message = text;
        messageUntil = DateTime.UtcNow.AddSeconds(4);
    }

    /// <summary>Avanza la caza y guarda lo que se coja. Tras cada bicho hay que pulsar: así no gasta energía si se deja sola.</summary>
    private void HuntStep(BugHunt game, float dt, Vector2? aim, bool pressed, float width)
    {
        var before = game.Phase;
        if (pressed && ((before == HuntPhase.Caught && game.Clock > 1.3f) || (before == HuntPhase.Lost && game.Clock > 0.7f)))
        {
            huntView.Caught = null;
            game.Again();
            return;
        }

        game.Update(dt, aim, pressed, width);
        if (game.Phase == before)
            return;
        if (game.Phase == HuntPhase.Caught)
        {
            var got = Woods.Land(game.Bug, Woods.RollSize(game.Skill));
            huntView.Caught = got;
            huntView.CardFoot = Loc.T(Woods.RecordOf(got.Bug.Id) is { Count: 1 } ? "hunt.card_museum" : "hunt.card_price", WoodsCatalog.PriceOf(got.Bug, got.Quality)) + " " + Loc.T("fishing.card_next");
        }
        else if (game.Phase == HuntPhase.Lost)
        {
            Woods.Miss();
        }
    }

    // ---------------- El lado derecho ----------------

    private void DrawWoods()
    {
        var tabs = new[]
        {
            new TileTab(FontAwesomeIcon.MapMarkedAlt, Loc.T("woods.tab_zones"), Vg.Col(130, 200, 110), 0, Loc.T("woods.tab_zones_tip")),
            new TileTab(FontAwesomeIcon.Toolbox, Loc.T("woods.tab_nets"), Vg.Col(240, 140, 120), 0, Loc.T("woods.tab_nets_tip")),
            new TileTab(FontAwesomeIcon.BoxOpen, Loc.T("woods.tab_box", Woods.Total), Vg.Col(215, 170, 110), 0, Loc.T("woods.tab_box_tip")),
            new TileTab(FontAwesomeIcon.BookOpen, Loc.T("woods.tab_album", Woods.Species, WoodsCatalog.Bugs.Length), Vg.Col(240, 190, 100), 0, Loc.T("woods.tab_album_tip")),
        };
        woodsSub = SmallPills("woodstabs", tabs, Math.Clamp(woodsSub, 0, tabs.Length - 1));
        ImGui.Spacing();
        switch (woodsSub)
        {
            case 0:
                WoodsZones();
                break;
            case 1:
                WoodsNets();
                break;
            case 2:
                WoodsBox();
                break;
            default:
                WoodsAlbum();
                break;
        }
    }

    private void WoodsZones()
    {
        DotLine(
            0,
            new DotPart(LakeWeatherText(), Gold),
            new DotPart(Loc.T("woods.reset", Hours((float)DailyCatalog.UntilReset(DateTime.UtcNow).TotalHours)), Dim));
        var today = Woods.OpenToday;
        Section(Loc.T("woods.open_today"), FontAwesomeIcon.DoorOpen, $"{today.Length}/{WoodsCatalog.Zones.Length}");
        WoodCards("##woodsopen", WoodsCatalog.Zones.Where(z => today.Contains(z.Id)).Select(z => z.Id), null);

        // Los diez del bosque elegido, de un vistazo.
        var zone = WoodSpot;
        Section(Loc.T("woods.bugs_of", Loc.T(zone.NameKey)), FontAwesomeIcon.Bug, $"{Woods.SpeciesIn(zone.Id)}/{WoodsCatalog.InZone(zone.Id).Count()}");
        BugStrip(zone.Id);

        if (Fold("woods_other", Loc.T("woods.closed_today"), FontAwesomeIcon.Lock, (WoodsCatalog.Zones.Length - today.Length).ToString()))
        {
            var wait = WoodsCatalog.Zones.Where(z => !today.Contains(z.Id)).ToDictionary(z => z.Id, z => DaysToOpen(z.Id, WoodsCatalog.OpenZones));
            WoodCards("##woodsshut", wait.OrderBy(x => x.Value).Select(x => x.Key), wait);
        }
    }

    private void WoodCards(string id, IEnumerable<string> zones, Dictionary<string, int>? wait) => PlaceCards(
        id,
        zones,
        wait,
        WoodSpot.Id,
        hunting == null,
        z => "woods.zone." + z,
        (dl, a, b, z) => ScenePainter.Woods(dl, a, b, z, Time, Woods.Now),
        z =>
        {
            var all = WoodsCatalog.InZone(z).Count();
            var have = Woods.SpeciesIn(z);
            DotLine(
                0,
                new DotPart(Loc.T("woods.zone_album", have, all), have == all ? Good : Dim),
                new DotPart(wait == null ? Loc.T("woods.zone_out", Woods.Around(z).Count(), all) : string.Empty, new Vector4(0.6f, 0.75f, 1f, 1)));
        },
        z => woodZone = z);

    /// <summary>Fila con los bichos de un bosque: en sombra los que faltan y apagados los que ahora no salen.</summary>
    private void BugStrip(string zone)
    {
        IconStrip(WoodsCatalog.InZone(zone), 44 * S, (b, pos, size) =>
        {
            var known = Woods.RecordOf(b.Id) != null;
            var here = WoodsCatalog.Out(b, Woods.Now);
            var dl = ImGui.GetWindowDrawList();
            BugPainter.Draw(new Vg(dl, pos + new Vector2(size / 2), size / 56f), b, Time, here ? 1 : 0.3f, !known);
            return (here, (known ? Loc.T(b.NameKey) : "???") + "\n" + WhenText(b.Time, b.Sky, b.Season) + "\n" + Loc.T(here ? "woods.out_now" : "woods.out_no"));
        });
        ImGui.TextColored(Dim, Loc.T("woods.strip_tip"));
    }

    // ---------------- La caja ----------------

    private void WoodsBox()
    {
        if (Woods.Total == 0)
        {
            ImGui.TextColored(Dim, Loc.T("woods.box_empty"));
            return;
        }

        var spare = Woods.SpareValue;
        using (ImRaii.Disabled(spare <= 0))
        {
            if (ActionButton(FontAwesomeIcon.Coins, Loc.T("woods.sell_spare", spare), spare > 0))
            {
                Say(Loc.T("lake.sold", Woods.SellSpare()));
                Service.Sounds.Play(SoundCue.Coin);
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            WrapTip(Loc.T("woods.sell_spare_tip"));
        ImGui.TextColored(Dim, Loc.T("woods.box_tip"));
        ImGui.Spacing();

        var (one, all) = (Loc.T("lake.sell_one"), Loc.T("lake.sell_all"));
        using var grid = Cards("##bugbox", 300);
        if (!grid.Open)
            return;
        var piles = Woods.Data.Box.Keys.Select(k => (Key: k, Parsed: LakeCatalog.ParseKey(k)))
            .Select(x => (x.Key, Bug: WoodsCatalog.Get(x.Parsed.Fish), x.Parsed.Quality))
            .Where(x => x.Bug != null)
            .OrderByDescending(x => x.Quality).ThenByDescending(x => x.Bug!.Rarity).ThenBy(x => Loc.T(x.Bug!.NameKey))
            .ToList();
        foreach (var (key, bug, quality) in piles)
        {
            using var pid = ImRaii.PushId(key);
            var b = bug!;
            var units = Woods.Data.Box.GetValueOrDefault(key);
            var sell = Woods.Sellable(key);
            using var card = grid.Next(quality == FishQuality.Platinum);
            card.Body(
                54 * S,
                SideWidth(one, all),
                () => BugIcon(b, quality, 54 * S),
                () =>
                {
                    ImGui.TextColored(Gold, Loc.T(b.NameKey));
                    InlineText(new Vector4(1, 1, 1, 1), $"x{units}");
                    ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(FishPainter.QualityColor(quality)), Loc.T("fish.q." + quality.ToString().ToLowerInvariant()));
                    ImGui.TextColored(Dim, Loc.T("lake.each", Woods.Price(key)));
                    if (Woods.Kept(key))
                        ImGui.TextColored(PlatinumText, Loc.T(units > 1 ? "woods.kept_one" : "woods.kept"));
                },
                () =>
                {
                    var n = SideButton(one, sell > 0) ? 1 : 0;
                    if (SideButton(all, sell > 1))
                        n = sell;
                    if (n <= 0)
                        return;
                    Say(Loc.T("lake.sold", Woods.Sell(key, n)));
                    Service.Sounds.Play(SoundCue.Coin);
                });
        }
    }

    private void BugIcon(BugDef b, FishQuality? quality, float size)
    {
        var pos = IconBox(new Vector2(size));
        var dl = ImGui.GetWindowDrawList();
        BugPainter.Draw(new Vg(dl, pos + new Vector2(size / 2), size / 58f), b, Time);
        if (quality is { } q)
            FishPainter.Medal(new Vg(dl, pos + new Vector2(size - (8 * S), size - (13 * S)), 0.8f * S), q, Time);
        if (ImGui.IsItemHovered())
            WrapTip(Loc.T(b.NameKey) + "\n" + Loc.T(b.NameKey + ".d"));
    }

    // ---------------- El álbum ----------------

    private void WoodsAlbum()
    {
        ZonePicker(
            "##woodzone",
            WoodsCatalog.Zones.Select(z => (z.Id, $"{Loc.T(z.NameKey)}  {Woods.SpeciesIn(z.Id)}/{WoodsCatalog.InZone(z.Id).Count()}")).ToArray(),
            WoodSpot.Id,
            hunting == null,
            z => woodZone = z);
        DotLine(
            0,
            new DotPart(Loc.T("lake.total_species", Woods.Species, WoodsCatalog.Bugs.Length), Gold),
            new DotPart(Loc.T("lake.total_platinum", Woods.Data.Album.Values.Count(r => r is { Best: FishQuality.Platinum }), WoodsCatalog.Bugs.Length), PlatinumText),
            new DotPart(Loc.T("woods.total_caught", Woods.Data.Caught), Dim));
        ImGui.Spacing();

        using var grid = Cards("##bugalbum", 262);
        if (!grid.Open)
            return;
        foreach (var b in WoodsCatalog.InZone(WoodSpot.Id))
        {
            using var pid = ImRaii.PushId(b.Id);
            var r = Woods.RecordOf(b.Id);
            using var card = grid.Next(r is { Best: FishQuality.Platinum });
            card.Body(
                72 * S,
                0,
                () =>
                {
                    var size = 72 * S;
                    var pos = IconBox(new Vector2(size), r == null);
                    var dl = ImGui.GetWindowDrawList();
                    BugPainter.Draw(new Vg(dl, pos + new Vector2(size / 2), size / 58f), b, Time, 1, r == null);
                    if (r != null)
                        FishPainter.Medal(new Vg(dl, pos + new Vector2(size - (9 * S), size - (14 * S)), 0.9f * S), r.Best, Time);
                },
                () =>
                {
                    ImGui.TextColored(r != null ? Gold : Dim, r != null ? Loc.T(b.NameKey) : "???");
                    ImGui.TextColored(RarityColor(b.Rarity), Loc.T("fish.r." + b.Rarity.ToString().ToLowerInvariant()));
                    if (r != null)
                        ImGui.TextUnformatted(Loc.T("woods.record", HuntView.Size(r.BestCm), HuntView.Weight(r.BestGrams), r.Count));
                    ImGui.TextColored(WoodsCatalog.Out(b, Woods.Now) ? Good : Dim, WhenText(b.Time, b.Sky, b.Season));
                    if (r != null)
                        ImGui.TextColored(Dim, Loc.T(b.NameKey + ".d"));
                },
                null);
        }
    }
}
