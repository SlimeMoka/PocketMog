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

/// <summary>La pantalla del puerto: zarpar, construir y mejorar la barca, sus adornos, lo que pide el marinero y el álbum de alta mar.</summary>
public sealed partial class MainWindow
{
    private const int SailPart = 0, BoatPartSub = 1, DecorPart = 2, SailorPart = 3, SeaAlbumPart = 4;

    private int harborSub;
    private string boatSlot = "paint";
    private string albumSea = SeaCatalog.Coast;

    private void OpenHarbor(int part)
    {
        tab = TownTab;
        townSub = HarborSub;
        harborSub = part;
    }

    private void DrawHarborPanel()
    {
        if (!Town.CanWalk)
        {
            ImGui.TextWrapped(Loc.T(Sim.IsEgg ? "town.no_egg" : Sim.Away ? "town.no_away" : "town.no_asleep", Sim.Pet.Name));
            if (!Sim.IsEgg && !Sim.Away && IconButton(FontAwesomeIcon.Sun, Loc.T("act.wake")))
                Show(Sim.ToggleSleep());
            ImGui.Spacing();
        }

        if (giftFor is { } nb)
        {
            GiftPicker(nb);
            return;
        }

        PocketRow();

        // Hasta que la barca esté entera solo hay barca que construir y el marinero.
        var parts = Sea.Ready ? new[] { SailPart, BoatPartSub, DecorPart, SailorPart, SeaAlbumPart } : new[] { BoatPartSub, SailorPart };
        if (!parts.Contains(harborSub))
            harborSub = BoatPartSub;
        var tabs = parts.Select(p => p switch
        {
            SailPart => new TileTab(FontAwesomeIcon.Anchor, Loc.T("sea.tab.sail"), Vg.Col(86, 170, 226)),
            BoatPartSub => new TileTab(FontAwesomeIcon.Ship, Loc.T("sea.tab.boat"), Vg.Col(214, 150, 92), Sea.NextPart is { } next && Sea.HasAll(next.Needs) ? 1 : 0),
            DecorPart => new TileTab(FontAwesomeIcon.PaintRoller, Loc.T("sea.tab.decor"), Vg.Col(230, 130, 175)),
            SailorPart => new TileTab(FontAwesomeIcon.ClipboardList, Loc.T("sea.tab.sailor"), Vg.Col(225, 185, 80), Sea.Waiting),
            _ => new TileTab(FontAwesomeIcon.BookOpen, Loc.T("sea.tab.album"), Vg.Col(120, 200, 170)),
        }).ToArray();
        harborSub = parts[SmallPills("harbortabs", tabs, Math.Max(0, Array.IndexOf(parts, harborSub)))];
        ImGui.Spacing();
        switch (harborSub)
        {
            case SailPart: SailPanel(); break;
            case BoatPartSub: BoatPanel(); break;
            case DecorPart: BoatDecorPanel(); break;
            case SailorPart: SailorPanel(); break;
            default: SeaAlbum(); break;
        }
    }

    // ---------------- Zarpar ----------------

    private void SailPanel()
    {
        var can = Sea.CanSail();
        ImGui.TextColored(Dim, Loc.T("sea.sail_about", SeaCatalog.TripEnergy));
        if (can != SeaResult.Ok)
        {
            ImGui.TextColored(Bad, Loc.T("sea.res." + can, Sim.Pet.Name));
            if (can == SeaResult.Hurt && Town.CanWalk && IconButton(FontAwesomeIcon.BriefcaseMedical, Loc.T("sea.to_nurse")))
                GoToNeighbor(SeaCatalog.Nurse);
        }

        ImGui.Spacing();
        var go = Loc.T("sea.go");
        using (var grid = Cards("##seazones", 290))
        {
            if (grid.Open)
            {
                foreach (var z in SeaCatalog.Zones)
                {
                    using var pid = ImRaii.PushId(z.Id);
                    var open = z.Sails <= Sea.Level("sails");
                    using var card = grid.Next(open && can == SeaResult.Ok);
                    var thumb = new Vector2(92, 74) * S;
                    card.Body(
                        thumb.X,
                        SideWidth(go),
                        () => SeaThumb(z, thumb, open),
                        () =>
                        {
                            ImGui.TextColored(open ? Gold : Dim, Loc.T(z.NameKey));
                            ImGui.TextColored(Dim, Loc.T(z.NameKey + ".d"));
                            if (!open)
                                ImGui.TextColored(Bad, Loc.T("sea.zone_sails", z.Sails));
                            else
                                ImGui.TextColored(Good, Loc.T("sea.zone_album", SeaCatalog.Fish.Count(f => f.Zone == z.Id && Sea.RecordOf(f.Id) != null), SeaCatalog.Fish.Count(f => f.Zone == z.Id)));
                        },
                        () =>
                        {
                            if (SideButton(go, open && can == SeaResult.Ok && voyage == null, true))
                                SetSail(z.Id);
                        });
                }
            }
        }

        foreach (var z in SeaCatalog.Zones.Where(z => z.Sails <= Sea.Level("sails")))
        {
            if (!Fold("sea." + z.Id, Loc.T("sea.who", Loc.T(z.NameKey)), FontAwesomeIcon.Fish))
                continue;
            SeaStrip("sea.with_rod", SeaCatalog.Rod(z.Id));
            SeaStrip("sea.with_spear", SeaCatalog.Small(z.Id));
            SeaStrip("sea.with_big", SeaCatalog.Big(z.Id));
        }

        if (Fold("sea.tips", Loc.T("sea.tips_t"), FontAwesomeIcon.QuestionCircle))
            ImGui.TextWrapped(Loc.T("sea.tips"));
    }

    private void SeaThumb(SeaZoneDef z, Vector2 size, bool open)
    {
        var pos = IconBox(size);
        var dl = ImGui.GetWindowDrawList();
        if (!ImGui.IsItemVisible())
            return;
        dl.PushClipRect(pos, pos + size, true);
        ScenePainter.SeaBack(dl, pos, pos + size, z.Id, Time, ScenePainter.Hour, 0, 1);
        BoatPainter.Whole(new Vg(dl, pos + new Vector2(size.X * 0.4f, size.Y * 0.44f), size.Y / 330), Sea.Look, SeaCatalog.Parts.Length, Time);
        if (!open)
        {
            dl.AddRectFilled(pos, pos + size, Vg.Col(16, 20, 38, 150));
            CenteredIcon(dl, FontAwesomeIcon.Lock, pos + (size / 2), 20 * S, Vg.Col(235, 238, 250), 1.2f);
        }

        dl.PopClipRect();
    }

    /// <summary>Una fila de especies: en sombra las que faltan y apagadas las que ahora no salen.</summary>
    private void SeaStrip(string key, IEnumerable<FishDef> fish)
    {
        ImGui.TextColored(Dim, Loc.T(key));
        IconStrip(fish, 44 * S, (f, pos, size) =>
        {
            var known = Sea.RecordOf(f.Id) != null;
            var now = LakeCatalog.Bites(f, Lake.Now);
            FishPainter.Draw(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2), size / 58f), f, Time, now ? 1 : 0.3f, !known);
            return (now, (known ? Loc.T(f.NameKey) : "???") + "\n" + FishWhen(f) + "\n" + Loc.T(now ? "sea.out_now" : "sea.out_no"));
        });
    }

    // ---------------- La barca ----------------

    /// <summary>La barca tal como va, en su trocito de mar.</summary>
    private void BoatPicture(BoatLook look, int built)
    {
        var size = new Vector2(ImGui.GetContentRegionAvail().X, 158 * S);
        var pos = IconBox(size);
        if (!ImGui.IsItemVisible())
            return;
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos, pos + size, true);

        // La escena es más alta que el cuadro: se ve de la línea del agua para arriba.
        var tall = 330 * S;
        var top = pos - new Vector2(0, 26 * S);
        ScenePainter.SeaBack(dl, top, new Vector2(pos.X + size.X, top.Y + tall), SeaCatalog.Coast, Time, ScenePainter.Hour, 0, 1);
        var water = top.Y + (SeaTrip.Water * S);
        BoatPainter.Whole(new Vg(dl, new Vector2(pos.X + (size.X / 2), water + (MathF.Sin(Time * 1.25f) * 1.5f * S)), 0.76f * S) { Rotation = MathF.Sin(Time * 1.05f) * 0.02f }, look, built, Time);
        dl.PopClipRect();
        ImGui.Spacing();
    }

    private void Needs(IEnumerable<(string Item, int Count)> needs) => DotLine(0, needs.Select(n =>
    {
        var have = Town.Data.Pocket.GetValueOrDefault(n.Item);
        return new DotPart(Loc.T("cook.need", n.Count, Loc.T("town.pks." + n.Item), have), have >= n.Count ? Good : Bad);
    }).ToArray());

    private void BoatPanel()
    {
        BoatPicture(Sea.Look, Sea.Data.Built);
        if (!Sea.Ready)
        {
            Section(Loc.T("sea.build_t"), FontAwesomeIcon.Hammer, $"{Sea.Data.Built}/{SeaCatalog.Parts.Length}");
            ImGui.TextColored(Dim, Loc.T("sea.build_about"));
            PartCards();
            return;
        }

        Section(Loc.T("sea.up_t"), FontAwesomeIcon.LevelUpAlt);
        ImGui.TextColored(Dim, Loc.T("sea.up_about"));
        UpgradeCards();
    }

    private void PartCards()
    {
        var build = Loc.T("town.build");
        using var grid = Cards("##boatparts", 260);
        if (!grid.Open)
            return;
        for (var i = 0; i < SeaCatalog.Parts.Length; i++)
        {
            var part = SeaCatalog.Parts[i];
            using var pid = ImRaii.PushId(part.Id);
            var (done, now) = (i < Sea.Data.Built, i == Sea.Data.Built);
            var can = now && Sea.HasAll(part.Needs);
            using var card = grid.Next(can);
            var index = i;
            card.Body(
                50 * S,
                SideWidth(build),
                () =>
                {
                    var pos = IconBox(new Vector2(50 * S), !done && !now);
                    var dl = ImGui.GetWindowDrawList();
                    dl.PushClipRect(pos, pos + new Vector2(50 * S), true);
                    BoatPainter.Whole(new Vg(dl, pos + new Vector2(25 * S, 40 * S), 0.24f * S), BoatLook.Plain, index + 1, Time);
                    dl.PopClipRect();
                },
                () =>
                {
                    ImGui.TextColored(done ? Good : now ? Gold : Dim, Loc.T(part.NameKey));
                    ImGui.TextColored(Dim, Loc.T(part.NameKey + ".d"));
                    if (!done)
                        Needs(part.Needs);
                },
                () =>
                {
                    if (done)
                        SideDone();
                    else if (SideButton(build, can, true))
                        BuildBoat();
                });
        }
    }

    private void BuildBoat()
    {
        var part = Sea.NextPart;
        var got = Sea.BuildNext();
        if (got != SeaResult.Ok || part == null)
        {
            SeaTell(got);
            return;
        }

        Service.Sounds.PlayFarm("sea_hammer", false, 1, true);
        message = Loc.T(Sea.Ready ? "sea.built_all" : "sea.built", Loc.T(part.NameKey));
        messageUntil = DateTime.UtcNow.AddSeconds(6);
        if (TownOnScreen)
            Village.Toast(message, Vg.Col(255, 206, 110), FontAwesomeIcon.Hammer);
        if (Sea.Ready)
            Service.Sounds.Play(SoundCue.Celebrate);
    }

    /// <summary>Lo que hace una mejora en ese nivel.</summary>
    private static string UpgradeText(string id, int level) => id switch
    {
        "sails" => Loc.T("sea.up.sails." + level),
        "hull" => Loc.T("sea.up.hull.now", SeaCatalog.Guard(level)),
        "hold" => Loc.T("sea.up.hold.now", SeaCatalog.Room(level)),
        "harpoon" => Loc.T("sea.up.harpoon.now", SeaCatalog.Damage(level), SeaCatalog.Reload(level).ToString("0.##")),
        "lantern" => Loc.T("sea.up.lantern.now", (int)MathF.Round((SeaCatalog.Rare(level) - 1) * 100)),
        _ => Loc.T("sea.up.anchor.now", (int)MathF.Round((1 - SeaCatalog.Sway(level)) * 100)),
    };

    private void UpgradeCards()
    {
        var up = Loc.T("sea.upgrade");
        using var grid = Cards("##boatups", 280);
        if (!grid.Open)
            return;
        foreach (var u in SeaCatalog.Upgrades)
        {
            using var pid = ImRaii.PushId(u.Id);
            var level = Sea.Level(u.Id);
            var top = level >= SeaCatalog.MaxUpgrade;
            var can = Sea.CanUpgrade(u);
            var cost = SeaCatalog.UpgradeCost(Math.Min(level + 1, SeaCatalog.MaxUpgrade));
            using var card = grid.Next(can == SeaResult.Ok);
            card.Body(
                52 * S,
                SideWidth(up, "9999"),
                () =>
                {
                    var pos = IconBox(new Vector2(52 * S));
                    var dl = ImGui.GetWindowDrawList();
                    dl.PushClipRect(pos, pos + new Vector2(52 * S), true);
                    BoatPainter.Upgrade(new Vg(dl, pos + new Vector2(26 * S), 52 * S / 58), u.Id, Math.Max(1, level), Time);
                    dl.PopClipRect();
                },
                () =>
                {
                    ImGui.TextColored(top ? Good : Gold, Loc.T(u.NameKey));
                    InlineText(Dim, Loc.T("sea.level", level, SeaCatalog.MaxUpgrade));
                    ImGui.TextColored(Dim, Loc.T(u.NameKey + ".d"));
                    ImGui.TextUnformatted(UpgradeText(u.Id, level));
                    if (top)
                        return;
                    ImGui.TextColored(new Vector4(0.6f, 0.86f, 1f, 1), Loc.T("sea.next_level", UpgradeText(u.Id, level + 1)));
                    Needs(Sea.UpgradeNeeds(u, level + 1));
                    if (cost.Hearts > Town.Hearts(SeaCatalog.Sailor))
                        ImGui.TextColored(Bad, Loc.T("sea.need_hearts", cost.Hearts));
                },
                () =>
                {
                    if (top)
                    {
                        SideDone();
                        return;
                    }

                    SidePrice(NutIcon, cost.Nuts.ToString(), Sim.Profile.Nuts >= cost.Nuts ? Gold : Bad);
                    if (SideButton(up, can == SeaResult.Ok, true) && Sea.Upgrade(u) == SeaResult.Ok)
                    {
                        Service.Sounds.PlayFarm("sea_hammer", false, 1, true);
                        message = Loc.T("sea.upgraded", Loc.T(u.NameKey), level + 1);
                        messageUntil = DateTime.UtcNow.AddSeconds(5);
                    }
                });
        }
    }

    // ---------------- Adornos ----------------

    private void BoatDecorPanel()
    {
        BoatPicture(Sea.Look, SeaCatalog.Parts.Length);
        ImGui.TextColored(Dim, Loc.T("sea.decor_about"));
        var tabs = SeaCatalog.Slots.Select(x => new TileTab(
            x switch
            {
                "paint" => FontAwesomeIcon.PaintBrush,
                "sail" => FontAwesomeIcon.Wind,
                "figure" => FontAwesomeIcon.ChessKnight,
                "flag" => FontAwesomeIcon.Flag,
                "light" => FontAwesomeIcon.Lightbulb,
                _ => FontAwesomeIcon.Box,
            },
            Loc.T("sea.slot." + x),
            Vg.Col(120, 180, 226))).ToArray();
        boatSlot = SeaCatalog.Slots[SmallPills("boatslots", tabs, Math.Max(0, Array.IndexOf(SeaCatalog.Slots, boatSlot)))];
        ImGui.Spacing();
        var (wear, worn, buy) = (Loc.T("sea.wear"), Loc.T("sea.worn"), Loc.T("shop.buy"));
        using var grid = Cards("##boatdecor", 230);
        if (!grid.Open)
            return;
        foreach (var d in SeaCatalog.Decor.Where(d => d.Slot == boatSlot))
        {
            using var pid = ImRaii.PushId(d.Id);
            var (own, on) = (Sea.Owns(d), Sea.Worn(d.Slot).Id == d.Id);
            using var card = grid.Next(on);
            var box = 74 * S;
            card.Body(
                box,
                SideWidth(wear, worn, buy),
                () =>
                {
                    var pos = IconBox(new Vector2(box));
                    if (!ImGui.IsItemVisible())
                        return;
                    var dl = ImGui.GetWindowDrawList();
                    dl.PushClipRect(pos, pos + new Vector2(box), true);
                    var (sky, low) = (Vg.Col(158, 212, 242), Vg.Col(224, 244, 250));
                    dl.AddRectFilledMultiColor(pos, pos + new Vector2(box), sky, sky, low, low);
                    BoatPainter.Whole(new Vg(dl, pos + new Vector2(box * 0.5f, box * 0.8f), box / 178), Sea.Look.With(d), SeaCatalog.Parts.Length, Time);
                    dl.PopClipRect();
                },
                () =>
                {
                    ImGui.TextColored(own ? Gold : Dim, Loc.T(d.NameKey));
                    if (d.Achievement is { } a && !own)
                        ImGui.TextColored(Dim, Loc.T("item.from_achv", Loc.T("achv." + a)) + "\n" + Loc.T("item.achv_how", Loc.T("achv." + a + ".desc")));
                },
                () =>
                {
                    if (own)
                    {
                        if (SideButton(on ? worn : wear, !on))
                        {
                            Sea.Wear(d);
                            Service.Sounds.Play(SoundCue.Click);
                        }

                        return;
                    }

                    if (d.Price <= 0)
                        return;
                    SidePrice(NutIcon, d.Price.ToString(), Sim.Profile.Nuts >= d.Price ? Gold : Bad);
                    if (SideButton(buy, Sim.Profile.Nuts >= d.Price, true) && Sea.BuyDecor(d) == SeaResult.Ok)
                        Service.Sounds.Play(SoundCue.Buy);
                });
        }
    }

    // ---------------- El marinero ----------------

    private void SailorPanel()
    {
        using (var card = UiKit.Card("##sailor"))
        {
            var talk = Loc.T("town.talk_to", OrderCatalog.Sailor.Name);
            card.Body(
                PortraitSize.X * S,
                SideWidth(talk),
                () => NeighborPortrait(OrderCatalog.Sailor, Sea.Waiting > 0, 40),
                () =>
                {
                    ImGui.TextColored(Gold, OrderCatalog.Sailor.Name);
                    ImGui.TextColored(Dim, Loc.T("town.job_" + SeaCatalog.Sailor));
                    HeartRow(SeaCatalog.Sailor);
                    ImGui.TextColored(Dim, Loc.T(Town.Hearts(SeaCatalog.Sailor) >= SeaCatalog.CabinHearts ? "sea.cabin_open" : "sea.cabin_shut", SeaCatalog.CabinHearts));
                },
                () =>
                {
                    if (SideButton(talk, Town.CanWalk))
                        GoToNeighbor(SeaCatalog.Sailor);
                });
        }

        BasketCard();
        if (!Sea.Ready)
        {
            ImGui.TextColored(Dim, Loc.T("sea.requests_later"));
            return;
        }

        Section(Loc.T("sea.requests_t"), FontAwesomeIcon.ClipboardList);
        ImGui.TextColored(Dim, Loc.T("sea.requests_about"));
        RequestCards();
        Section(Loc.T("sea.hold_t"), FontAwesomeIcon.Fish, $"{Sea.Bag.Sum(b => b.Count)}");
        var worth = Sea.SpareValue;
        ImGui.TextColored(Dim, Loc.T(Sea.Bag.Any() ? "sea.hold_about" : "sea.hold_empty"));
        if (worth <= 0)
            return;
        if (ActionButton(FontAwesomeIcon.Coins, Loc.T("sea.sell_spare", worth), true))
        {
            message = Loc.T("lake.sold", Sea.SellSpare());
            messageUntil = DateTime.UtcNow.AddSeconds(4);
            Service.Sounds.Play(SoundCue.Coin);
        }

        if (ImGui.IsItemHovered())
            WrapTip(Loc.T("sea.sell_spare_tip"));
    }

    private void BasketCard()
    {
        using var card = UiKit.Card("##basket", Sea.BasketReady && Sim.Profile.Stamps >= SeaCatalog.BasketStamps);
        var buy = Loc.T("shop.buy");
        card.Body(
            58 * S,
            SideWidth(buy),
            () =>
            {
                var pos = IconBox(new Vector2(58 * S), !Sea.BasketReady);
                ScenePainter.MaterialBasket(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(29 * S, 50 * S), 58 * S / 62), Sea.BasketReady, Time);
            },
            () =>
            {
                ImGui.TextColored(Gold, Loc.T("sea.basket_t"));
                ImGui.TextColored(Dim, Loc.T("sea.basket_about", SeaCatalog.BasketMin, SeaCatalog.BasketMax));
                if (!Sea.BasketReady)
                    ImGui.TextColored(Good, Loc.T("sea.basket_done"));
            },
            () =>
            {
                SidePrice(StampIcon, SeaCatalog.BasketStamps.ToString(), Sim.Profile.Stamps >= SeaCatalog.BasketStamps ? StampColor : Bad);
                if (SideButton(buy, Sea.BasketReady && Sim.Profile.Stamps >= SeaCatalog.BasketStamps, true))
                    BuyBasket();
            });
    }

    /// <summary>Compra el cesto del día y dice lo que traía. Devuelve el texto, o nulo si no se ha podido.</summary>
    private string? BuyBasket()
    {
        if (Sea.BuyBasket() is not { } got)
        {
            SeaTell(Sea.BasketReady ? SeaResult.NoStamps : SeaResult.Done);
            return null;
        }

        var text = Loc.T("sea.basket_got", string.Join(", ", got.Select(g => Loc.T("town.count." + g.Item, g.Count))));
        message = text;
        messageUntil = DateTime.UtcNow.AddSeconds(6);
        if (TownOnScreen)
            Village.Toast(text, Vg.Col(255, 206, 140), FontAwesomeIcon.ShoppingBasket);
        Service.Sounds.Play(SoundCue.Buy);
        return text;
    }

    private void RequestCards()
    {
        var give = Loc.T("sea.deliver");
        using var grid = Cards("##searequests", 280);
        if (!grid.Open)
            return;
        var list = Sea.Requests;
        for (var i = 0; i < list.Count; i++)
        {
            var r = list[i];
            if (SeaCatalog.Get(r.Fish) is not { } f)
                continue;
            using var pid = ImRaii.PushId(i);
            var can = Sea.CanDeliver(r);
            using var card = grid.Next(can);
            card.Body(
                58 * S,
                SideWidth(give),
                () => FishIcon(f, null, 58 * S),
                () =>
                {
                    ImGui.TextColored(r.Done ? Good : Gold, Loc.T("sea.want", r.Count, Loc.T(f.NameKey)));
                    if (r.Done)
                        return;
                    if (r.Min > FishQuality.Bronze)
                        ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(FishPainter.QualityColor(r.Min)), Loc.T("sea.min_quality", Loc.T("fish.q." + r.Min.ToString().ToLowerInvariant())));
                    ImGui.TextColored(can ? Good : Bad, Loc.T("sea.have", Sea.HaveFor(r), r.Count));
                    ImGui.TextColored(Dim, Loc.T("sea.where", Loc.T(SeaCatalog.Zone(f.Zone).NameKey), Loc.T(WayKey(f)), FishWhen(f)));
                    ImGui.TextColored(new Vector4(1f, 0.86f, 0.5f, 1), Loc.T("sea.pays", PayText(r)));
                },
                () =>
                {
                    if (r.Done)
                        SideDone();
                    else if (SideButton(give, can, true))
                        DeliverSea(r);
                });
        }
    }

    private static string PayText(SeaRequest r)
    {
        var pay = new List<string> { Loc.T(r.Nuts == 1 ? "town.pay.nut" : "town.pay.nuts", r.Nuts) };
        if (r.Stamps > 0)
            pay.Add(Loc.T(r.Stamps == 1 ? "town.pay.stamp" : "town.pay.stamps", r.Stamps));
        if (r.Amount > 0)
            pay.Add(Loc.T("town.count." + r.Material, r.Amount));
        return string.Join(", ", pay);
    }

    /// <summary>Con qué se saca: caña, arpón o arpón y paciencia.</summary>
    private static string WayKey(FishDef f) => f.Hp <= 0 ? "sea.way_rod" : f.Hp == 1 ? "sea.way_spear" : "sea.way_big";

    private bool DeliverSea(SeaRequest r)
    {
        if (!Sea.Deliver(r))
            return false;
        var text = Loc.T("sea.delivered", PayText(r));
        message = text;
        messageUntil = DateTime.UtcNow.AddSeconds(5);
        if (TownOnScreen)
            Village.Toast(text, Vg.Col(255, 220, 120), FontAwesomeIcon.ClipboardCheck);
        Service.Sounds.Play(SoundCue.Coin);
        return true;
    }

    // ---------------- Álbum ----------------

    private void SeaAlbum()
    {
        ZonePicker(
            "##seaalbum",
            SeaCatalog.Zones.Select(z => (z.Id, $"{Loc.T(z.NameKey)}  {SeaCatalog.Fish.Count(f => f.Zone == z.Id && Sea.RecordOf(f.Id) != null)}/{SeaCatalog.Fish.Count(f => f.Zone == z.Id)}")).ToArray(),
            albumSea,
            true,
            z => albumSea = z);
        var d = Sea.Data;
        DotLine(
            0,
            new DotPart(Loc.T("lake.total_species", Sea.Species, SeaCatalog.Fish.Length), Gold),
            new DotPart(Loc.T("lake.total_caught", d.Caught, FishingView.Weight((float)d.Kilos)), Dim),
            new DotPart(Loc.T("sea.total_trips", d.Trips), Dim),
            new DotPart(Loc.T("sea.total_pirates", d.PiratesBeaten), Dim));
        ImGui.TextColored(Dim, Loc.T("sea.album_about"));
        ImGui.Spacing();
        using var grid = Cards("##seafish", 262);
        if (!grid.Open)
            return;
        foreach (var f in SeaCatalog.Fish.Where(f => f.Zone == albumSea))
        {
            using var pid = ImRaii.PushId(f.Id);
            var r = Sea.RecordOf(f.Id);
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
                    ImGui.TextColored(RarityColor(f.Rarity), Loc.T("fish.r." + f.Rarity.ToString().ToLowerInvariant()) + " · " + Loc.T(WayKey(f)));
                    if (r != null)
                        ImGui.TextUnformatted(Loc.T("lake.record", FishingView.Size(r.BestCm), FishingView.Weight(r.BestKg), r.Count));
                    ImGui.TextColored(LakeCatalog.Bites(f, Lake.Now) ? Good : Dim, FishWhen(f));
                    if (r != null)
                        ImGui.TextColored(Dim, Loc.T(f.NameKey + ".d"));
                },
                null);
        }
    }
}
