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

/// <summary>Lo que se hace en cada negocio del pueblo: cocina, correos, teatro, ayuntamiento, fragua y museo.</summary>
public sealed partial class MainWindow
{
    private static readonly Vector4 ForgeColor = new(1f, 0.72f, 0.42f, 1);

    private int forgeMode;
    private string? forgePiece;
    private string? forgeSure;

    /// <summary>Colección del museo a la que hay que bajar (se ha pulsado en su vitrina).</summary>
    private string? museumJump;

    // ---------------- La Marmita Feliz ----------------

    private void KitchenPanel()
    {
        Section(Loc.T("town.plate_t"), FontAwesomeIcon.Utensils);
        ImGui.TextColored(Dim, Loc.T("town.plate_about"));
        var dish = Town.PlateOfDay.Dish;
        var (eaten, guessed) = (Town.DidToday("plate"), Town.DidToday("guess"));
        var eat = Loc.T("town.plate_eat", TownSim.PlateNuts);
        var ask = Loc.T("town.plate_ask");
        using (var grid = Cards("##plate", 250, 1))
        {
            if (grid.Open)
            {
                using var card = grid.Next(!eaten);
                card.Body(
                    54 * S,
                    SideWidth(eat, ask),
                    () => Bars.ItemIcon(dish, 54 * S, Time),
                    () =>
                    {
                        ImGui.TextColored(Gold, Loc.T("item." + dish));
                        ImGui.TextColored(Dim, Loc.T("town.plate_gives"));
                        if (eaten)
                            ImGui.TextColored(Good, Loc.T(guessed ? "town.plate_done" : "town.plate_quiz"));
                    },
                    () =>
                    {
                        if (eaten && guessed)
                            SideDone();
                        else if (SideButton(eaten ? ask : eat, !Village.Talk.Open, true))
                        {
                            Village.Talk.Begin("pukla");
                            AskPlate("pukla");
                        }
                    });
            }
        }

        ImGui.TextColored(Dim, Loc.T("town.plates_count", Town.Data.Plates));
    }

    // ---------------- Oficina de Correos ----------------

    private void PostPanel()
    {
        Section(Loc.T("town.parcels_t"), FontAwesomeIcon.Box, $"{Town.Data.ParcelsToday}/{TownCatalog.ParcelsPerDay}");
        ImGui.TextColored(Dim, Loc.T("town.parcels_about"));
        var carried = Town.Data.Parcels;
        if (carried.Count == 0)
        {
            if (Town.ParcelsLeft > 0)
            {
                if (ActionButton(FontAwesomeIcon.Box, Loc.T("town.parcels_take", Town.ParcelsLeft), true))
                    GrabParcels();
            }
            else
            {
                ImGui.TextColored(Good, Loc.T("town.parcels_done"));
            }
        }
        else
        {
            var go = Loc.T("town.go_there");
            using var grid = Cards("##parcels", 220);
            if (grid.Open)
            {
                foreach (var p in carried.ToArray())
                {
                    using var id = ImRaii.PushId(p);
                    using var card = grid.Next(true);
                    card.Body(
                        38 * S,
                        SideWidth(go),
                        () => NeighborHead(p, 38 * S),
                        () =>
                        {
                            ImGui.TextColored(Gold, Loc.T("town.parcel_for", TownText.Name(p)));
                            ImGui.TextColored(Dim, Loc.T("town.where", Village.WhereIs(p)));
                        },
                        () =>
                        {
                            if (SideButton(go, true, true))
                                GoToNeighbor(p);
                        });
                }
            }
        }

        ImGui.TextColored(Dim, Loc.T("town.parcels_total", Town.Data.ParcelsDone));
    }

    // ---------------- Teatro del Pompón ----------------

    private void TheatrePanel()
    {
        Section(Loc.T("town.concert_t"), FontAwesomeIcon.Music);
        ImGui.TextColored(Dim, Loc.T("town.concert_about"));
        ImGui.TextColored(Town.DidToday("concert") ? Dim : Good, Loc.T(Town.DidToday("concert") ? "town.concert_paid" : "town.concert_pays"));
        ImGui.TextUnformatted(Loc.T("town.concert_best", Town.Data.ConcertBest, Town.Data.Concerts));
        var play = Loc.T("town.concert_play");
        using var grid = Cards("##songs", 230);
        if (!grid.Open)
            return;
        for (var i = 0; i < ConcertSongs.All.Length; i++)
        {
            var song = ConcertSongs.All[i];
            var level = i + 1;
            var open = SongOpen(song);
            using var id = ImRaii.PushId(song.Id);
            using var card = grid.Next();
            card.Body(
                38 * S,
                SideWidth(play),
                () =>
                {
                    var size = 38 * S;
                    var pos = IconBox(new Vector2(size), !open);
                    CenteredIcon(ImGui.GetWindowDrawList(), open ? FontAwesomeIcon.Music : FontAwesomeIcon.Lock, pos + new Vector2(size / 2), size * 0.5f, open ? Vg.Hsv(0.92f - (i * 0.14f), 0.45f, 1) : Vg.Col(200, 190, 200, 130));
                },
                () =>
                {
                    ImGui.TextColored(open ? Gold : Dim, Loc.T(song.NameKey));
                    ImGui.TextColored(Dim, open ? Loc.T("town.song_level", level, ConcertSongs.All.Length) : Loc.T("town.song_hearts", song.Hearts, TownText.Name("momimo")));
                },
                () =>
                {
                    if (SideButton(play, open && !Village.Talk.Open, true))
                        StartConcert(song.Id);
                });
        }
    }

    // ---------------- Ayuntamiento ----------------

    private void HallPanel()
    {
        Section(Loc.T("town.works_t"), FontAwesomeIcon.Hammer, $"{Town.Data.Works.Count}/{TownCatalog.Works.Length}");
        ImGui.TextColored(Dim, Loc.T("town.works_about"));
        var build = Loc.T("town.build");
        using var grid = Cards("##works", 280);
        if (!grid.Open)
            return;
        foreach (var w in TownCatalog.Works.OrderBy(x => Town.Has(x.Id)))
        {
            using var id = ImRaii.PushId(w.Id);
            var (has, open, can) = (Town.Has(w.Id), Town.WorkUnlocked(w), Town.CanBuild(w));
            using var card = grid.Next(can);
            card.Body(
                48 * S,
                SideWidth(build, "9999"),
                () =>
                {
                    var size = 48 * S;
                    var pos = IconBox(new Vector2(size), !open);
                    ScenePainter.WorkGlyph(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2), size / 58), w.Id);
                },
                () =>
                {
                    ImGui.TextColored(has ? Good : Gold, Loc.T("town.w." + w.Id));
                    ImGui.TextColored(Dim, Loc.T("town.wd." + w.Id));
                    if (has)
                        return;
                    if (!open)
                    {
                        ImGui.TextColored(Bad, Loc.T("town.work_after", Loc.T("town.w." + w.After)));
                        return;
                    }

                    DotLine(0, w.Needs.Select(n =>
                    {
                        var have = Town.Data.Pocket.GetValueOrDefault(n.Item);
                        return new DotPart(Loc.T("cook.need", n.Count, Loc.T("town.pks." + n.Item), have), have >= n.Count ? Good : Bad);
                    }).ToArray());
                },
                () =>
                {
                    if (has)
                    {
                        SideDone();
                        return;
                    }

                    SidePrice(NutIcon, w.Nuts.ToString(), Sim.Profile.Nuts >= w.Nuts ? Gold : Bad);
                    if (SideButton(build, can, true) && Town.Build(w.Id))
                        Service.Sounds.Play(SoundCue.Buy);
                });
        }
    }

    // ---------------- La Fragua ----------------

    private static string LookName(string key)
        => ForgeCatalog.ParseLook(key) is { } l ? Loc.T("gear." + l.Base.Id) + " (" + Loc.T("adv.rarity." + l.Rarity) + ")" : Loc.T("item." + key);

    /// <summary>Lo que se le ha hecho a una pieza en la fragua (nulo si nada).</summary>
    private static string? ForgeNote(GearItem g)
    {
        var parts = new List<string>();
        if (g.Temper > 0)
            parts.Add(Loc.T("town.tempered", g.Temper));
        if (g.Look != null)
            parts.Add(Loc.T("town.looks_like", LookName(g.Look)));
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    private static readonly (FontAwesomeIcon Icon, string Key, uint Color)[] ForgeModes =
    {
        (FontAwesomeIcon.Hammer, "temper", Vg.Col(240, 140, 80)),
        (FontAwesomeIcon.LevelUpAlt, "level", Vg.Col(120, 200, 110)),
        (FontAwesomeIcon.Magic, "look", Vg.Col(190, 140, 240)),
        (FontAwesomeIcon.Fire, "melt", Vg.Col(230, 90, 90)),
        (FontAwesomeIcon.Cogs, "parts", Vg.Col(110, 180, 220)),
        (FontAwesomeIcon.Store, "stock", Vg.Col(236, 190, 90)),
    };

    private void ForgePanel()
    {
        forgeMode = TileTabs("forgetabs", ForgeModes.Select(m => new TileTab(m.Icon, Loc.T("town.f." + m.Key), m.Color, 0, Loc.T("town.fd." + m.Key))).ToArray(), forgeMode);
        if (Classic)
            UiKit.Line();
        ImGui.TextColored(Dim, Loc.T("town.fd." + ForgeModes[forgeMode].Key));
        if (Town.ForgeDiscount > 0)
            ImGui.TextColored(HeartColor, Loc.T("town.forge_discount", (int)MathF.Round(Town.ForgeDiscount * 100), TownText.Name("mogferro")));
        if (!Town.ForgeOpen)
        {
            ImGui.TextColored(Bad, Loc.T("town.forge_busy"));
            return;
        }

        if (forgeMode == StockMode)
        {
            SmithPanel();
            return;
        }

        if (forgeMode == PiecesMode)
        {
            ForgePieces();
            return;
        }

        if (forgeMode == 0 && Town.Data.Whetstones > 0)
            ImGui.TextColored(BonusColor, Loc.T("town.smith.whet_left", Town.Data.Whetstones));
        var bag = Adv.Data.Bag;
        if (bag.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("town.forge_empty"));
            return;
        }

        if (forgeMode == 2 && bag.FirstOrDefault(g => g.Id == forgePiece) is { } chosen)
        {
            ForgeLooks(chosen);
            return;
        }

        var worn = Adv.Data.Equipped;
        foreach (var (slot, icon, _) in GearGroups.Select(x => (x.Slot, x.Icon, 0)))
        {
            var list = bag.Where(g => g.Slot == slot && (forgeMode != 3 || Town.CanMelt(g)) && (forgeMode != 1 || (g.Kupo == null && g.Level < Town.ForgeLevel(g))))
                .OrderByDescending(g => worn.ContainsValue(g.Id)).ThenByDescending(g => g.Rarity).ThenByDescending(g => g.Level).ToList();
            if (list.Count == 0 || !Fold("forge." + slot, Loc.T("adv.slot." + slot), icon, list.Count.ToString()))
                continue;
            using var grid = Cards("##forge" + slot + forgeMode, 290);
            if (!grid.Open)
                continue;
            foreach (var g in list)
                ForgeCard(grid, g, worn.ContainsValue(g.Id));
        }

        if (forgeMode == 1 && !bag.Any(g => g.Kupo == null && g.Level < Town.ForgeLevel(g)))
            ImGui.TextColored(Good, Loc.T("town.forge_uptodate"));
        else if (forgeMode == 3 && !bag.Any(Town.CanMelt))
            ImGui.TextColored(Dim, Loc.T("town.forge_nomelt"));
    }

    private void ShardIcon()
    {
        var h = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        Shard(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(h / 2), h / 32));
        ImGui.Dummy(new Vector2(h));
    }

    /// <summary>Precio de un trabajo: nueces y esquirlas.</summary>
    private void ForgePrice(ForgeCost c)
    {
        if (c.Nuts > 0)
            SidePrice(NutIcon, c.Nuts.ToString(), Sim.Profile.Nuts >= c.Nuts ? Gold : Bad);
        if (c.Shards > 0)
            SidePrice(ShardIcon, c.Shards.ToString(), Town.Data.Shards >= c.Shards ? Gold : Bad);
    }

    private void ForgeCard(CardGrid grid, GearItem g, bool worn)
    {
        using var id = ImRaii.PushId("f" + g.Id);
        var labels = ForgeModes.Take(PiecesMode).Select(m => Loc.T("town.do." + m.Key)).Append(Loc.T("town.do.learn")).Append(Loc.T("town.do.sure")).ToArray();
        using var card = grid.Next(worn);
        card.Body(
            54 * S,
            SideWidth(labels),
            () =>
            {
                GearIcon(g, g.Slot, 54 * S);
                if (ImGui.IsItemHovered())
                    GearTooltip(g);
            },
            () =>
            {
                ImGui.TextColored(GearColor(g), BaseName(g));
                RarityChip(g.Rarity, g.Kupo != null);
                ImGui.TextUnformatted(Loc.T("adv.level", g.Level));
                StatsLine(g);
                if (ForgeNote(g) is { } note)
                    ImGui.TextColored(ForgeColor, note);
                if (worn)
                    ImGui.TextColored(Good, Loc.T("bag.worn"));
                switch (forgeMode)
                {
                    case 0:
                        TemperStars(g.Temper);
                        break;
                    case 1:
                        ImGui.TextColored(BonusColor, Loc.T("town.level_to", g.Level, Town.ForgeLevel(g)));
                        break;
                    case 3:
                        ImGui.TextColored(BonusColor, Loc.T("town.melt_gives", ForgeCatalog.Melt(g)));
                        if (!Town.CanLearn(g))
                            ImGui.TextColored(Dim, Loc.T("town.look_known"));
                        break;
                }
            },
            () =>
            {
                switch (forgeMode)
                {
                    case 0 when g.Temper >= ForgeCatalog.MaxTemper:
                        SideDone();
                        break;
                    case 0:
                    {
                        var cost = Town.TemperCost(g);
                        ForgePrice(cost);
                        if (SideButton(labels[0], Town.Affords(cost), true) && Town.Temper(g.Id))
                            Forged(g, Loc.T("town.did.temper", BaseName(g), g.Temper));
                        break;
                    }

                    case 1:
                    {
                        var cost = Town.LevelCost(g);
                        ForgePrice(cost);
                        if (SideButton(labels[1], Town.Affords(cost), true) && Town.RaiseLevel(g.Id))
                            Forged(g, Loc.T("town.did.level", BaseName(g), g.Level));
                        break;
                    }

                    case 2:
                        if (SideButton(labels[2], true, true))
                            forgePiece = g.Id;
                        break;
                    default:
                        // Se pierde la pieza: hay que pulsar dos veces.
                        if (SideButton(forgeSure == "m" + g.Id ? labels[5] + "##m" : labels[3], true, forgeSure == "m" + g.Id))
                        {
                            if (forgeSure != "m" + g.Id)
                            {
                                forgeSure = "m" + g.Id;
                            }
                            else
                            {
                                var name = BaseName(g);
                                forgeSure = null;
                                var n = Town.Melt(g.Id);
                                if (n > 0)
                                    Forged(null, Loc.T("town.did.melt", name, n));
                            }
                        }

                        if (Town.CanLearn(g) && SideButton(forgeSure == "l" + g.Id ? labels[5] + "##l" : labels[4], true, forgeSure == "l" + g.Id))
                        {
                            if (forgeSure != "l" + g.Id)
                            {
                                forgeSure = "l" + g.Id;
                            }
                            else
                            {
                                var name = BaseName(g);
                                forgeSure = null;
                                if (Town.Learn(g.Id))
                                    Forged(null, Loc.T("town.did.learn", name));
                            }
                        }

                        break;
                }
            });
    }

    /// <summary>Las cinco estrellas del temple.</summary>
    private void TemperStars(int temper)
    {
        var size = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size * ForgeCatalog.MaxTemper, size));
        for (var i = 0; i < ForgeCatalog.MaxTemper; i++)
            new Vg(ImGui.GetWindowDrawList(), pos + new Vector2((i + 0.5f) * size, size / 2), size / 20).Star(0, 0, 8.4f, i < temper ? Vg.Col(255, 178, 84) : Vg.Col(255, 255, 255, 46));
        if (ImGui.IsItemHovered())
            WrapTip(Loc.T("town.temper_tip", temper, ForgeCatalog.MaxTemper, (int)MathF.Round(ForgeCatalog.PerTemper * 100)));
    }

    private void Forged(GearItem? g, string text)
    {
        Village.Toast(text, Vg.Col(255, 178, 84), FontAwesomeIcon.Hammer);
        Service.Sounds.Play(g == null ? SoundCue.Coin : SoundCue.Celebrate);
    }

    /// <summary>Elegir el aspecto de una pieza: los aprendidos y la ropa del armario, viendo cómo le queda.</summary>
    private void ForgeLooks(GearItem g)
    {
        if (IconButton(FontAwesomeIcon.Undo, Loc.T("town.look_other")))
        {
            forgePiece = null;
            return;
        }

        var looks = Town.LooksFor(g);
        var cost = Town.LookCost;
        var trying = g;
        var size = 46 * S;
        var preview = ImGui.GetCursorScreenPos();
        ImGui.BeginGroup();
        ImGui.Dummy(new Vector2(110 * S, 150 * S));
        ImGui.EndGroup();
        ImGui.SameLine(0, 10 * S);
        ImGui.BeginGroup();
        ImGui.TextColored(GearColor(g), GearName(g));
        StatsLine(g);
        if (ForgeNote(g) is { } note)
            ImGui.TextColored(ForgeColor, note);
        ImGui.TextColored(Dim, Loc.T("town.look_how"));
        ImGui.TextColored(Sim.Profile.Nuts >= cost.Nuts ? Gold : Bad, Loc.T("town.look_cost", cost.Nuts));
        if (g.Look != null && IconButton(FontAwesomeIcon.Undo, Loc.T("town.look_own")) && Town.SetLook(g.Id, null))
            Forged(null, Loc.T("town.did.own", BaseName(g)));
        ImGui.EndGroup();
        ImGui.Spacing();
        if (looks.Count == 0)
            ImGui.TextColored(Dim, Loc.T(g.Slot is GearSlot.Head or GearSlot.Body ? "town.look_none" : "town.look_none_other"));

        var gap = ImGui.GetStyle().ItemSpacing.X;
        var cols = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + gap) / (size + gap)));
        var fused = false;
        for (var i = 0; i < looks.Count; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine();
            var key = looks[i];
            using var id = ImRaii.PushId(key);
            bool clicked;
            var on = g.Look == key;
            var seen = new GearItem { Id = g.Id, Base = g.Base, Rarity = g.Rarity, Slot = g.Slot, Role = g.Role, Level = g.Level, Look = key };
            if (ForgeCatalog.ParseLook(key) != null)
            {
                var pos = ImGui.GetCursorScreenPos();
                clicked = ImGui.InvisibleButton("##look", new Vector2(size));
                var hovered = ImGui.IsItemHovered();
                ImGui.SetCursorScreenPos(pos);
                var dl = ImGui.GetWindowDrawList();
                Slot(dl, pos, pos + new Vector2(size), hovered);
                AdventureGear.Icon(new Vg(dl, pos + new Vector2(size / 2), size / 40), AdventureView.Seen(seen), Time);
                dl.AddRect(pos, pos + new Vector2(size), on ? Vg.Col(255, 210, 80) : ImGui.ColorConvertFloat4ToU32(RarityColor(ForgeCatalog.ParseLook(key)!.Value.Rarity)), 6 * S, ImDrawFlags.None, (on ? 2.5f : 1.4f) * S);
                ImGui.SetCursorScreenPos(pos);
                ImGui.Dummy(new Vector2(size));
                if (hovered)
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }
            else
            {
                clicked = Bars.ItemIcon(key, size, Time, buttonId: "##look", look: Service.Look(), selected: on);
            }

            if (ImGui.IsItemHovered())
            {
                trying = seen;
                WrapTip(LookName(key) + "\n" + (on ? Loc.T("town.look_on") : Loc.T("town.look_click", cost.Nuts)));
            }

            if (clicked && !on)
            {
                fused = Town.SetLook(g.Id, key);
                Village.Toast(fused ? Loc.T("town.did.look", BaseName(g), LookName(key)) : Loc.T("town.poor"), fused ? Vg.Col(190, 140, 240) : Vg.Col(240, 110, 100), FontAwesomeIcon.Magic);
                Service.Sounds.Play(fused ? SoundCue.Celebrate : SoundCue.Click);
            }
        }

        // Cómo le queda lo que se señala, en su sitio de arriba.
        var end = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(preview);
        GearPreview(trying);
        ImGui.SetCursorScreenPos(end);
        ImGui.Dummy(Vector2.Zero);
        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("town.look_learn"));
    }

    // ---------------- Museo Moguri ----------------

    private static readonly (MuseumWing Wing, FontAwesomeIcon Icon)[] Wings =
    {
        (MuseumWing.Fish, FontAwesomeIcon.Fish),
        (MuseumWing.Bugs, FontAwesomeIcon.Bug),
        (MuseumWing.Treasures, FontAwesomeIcon.Gem),
        (MuseumWing.Crops, FontAwesomeIcon.Carrot),
    };

    private void MuseumPanel()
    {
        var total = Town.Data.Donated.Count;
        ImGui.TextColored(Dim, Loc.T("town.museum_about"));
        Bars.Progress(total / (float)MuseumCatalog.Total, new Vector2(150 * S, 11 * S), Vg.Col(110, 180, 230), Loc.T("town.museum_total", total, MuseumCatalog.Total));
        var next = MuseumCatalog.Milestones.FirstOrDefault(m => m > total);
        ImGui.TextColored(next > 0 ? Gold : Good, next > 0 ? Loc.T("town.museum_next", next, next - total) : Loc.T("town.museum_all"));

        DonationList(null);

        Section(Loc.T("town.wings"), FontAwesomeIcon.Landmark);
        var go = Loc.T("town.go_there");
        using var grid = Cards("##wings", 230);
        if (!grid.Open)
            return;
        foreach (var (wing, icon) in Wings)
        {
            using var id = ImRaii.PushId((int)wing);
            var sets = MuseumCatalog.InWing(wing).ToList();
            var (got, all) = (Town.DonatedIn(wing), sets.Sum(s => s.Pieces.Length));
            using var card = grid.Next();
            card.Body(
                44 * S,
                SideWidth(go),
                () =>
                {
                    var size = 44 * S;
                    var pos = IconBox(new Vector2(size));
                    CenteredIcon(ImGui.GetWindowDrawList(), icon, pos + new Vector2(size / 2), size * 0.52f, Vg.Lighten(ScenePainter.WingColor(wing), 0.35f), 1.5f);
                },
                () =>
                {
                    ImGui.TextColored(Gold, Loc.T("town.wing." + wing));
                    Bars.Progress(got / (float)all, new Vector2(90 * S, 9 * S), Vg.Lighten(ScenePainter.WingColor(wing), 0.2f), $"{got}/{all}");
                    ImGui.TextColored(Dim, Loc.T("town.sets_done", sets.Count(s => Town.Data.Sets.Contains(s.Id)), sets.Count));
                },
                () =>
                {
                    if (!SideButton(go))
                        return;
                    Village.Talk.Close();
                    Village.Enter(TownRooms.WingRoom(wing));
                });
        }
    }

    /// <summary>Lo que se puede donar ahora mismo (de una sala o de todas).</summary>
    private void DonationList(MuseumWing? wing)
    {
        var list = Town.Donations().Where(e => wing == null || e.Wing == wing).ToList();
        Section(Loc.T("town.donate_t"), FontAwesomeIcon.HandHoldingHeart, list.Count > 0 ? list.Count.ToString() : null);
        if (list.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("town.donate_none"));
            return;
        }

        ImGui.TextColored(Dim, Loc.T("town.donate_how"));
        if (list.Count > 1 && ActionButton(FontAwesomeIcon.HandHoldingHeart, Loc.T("town.donate_all", list.Count), true))
        {
            foreach (var e in list)
                Town.Donate(e);
            Service.Sounds.Play(SoundCue.Coin);
            return;
        }

        var size = 46 * S;
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var cols = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + gap) / (size + gap)));
        for (var i = 0; i < list.Count; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine();
            var e = list[i];
            if (!ExhibitIcon(e, size, false, Loc.T(Town.Donated(e) ? "town.donate_honor" : "town.donate_click")))
                continue;
            if (Town.Donate(e))
            {
                Village.Toast(Loc.T("town.donated", Loc.T(e.NameKey)), Vg.Col(140, 210, 250), FontAwesomeIcon.Landmark);
                Service.Sounds.Play(SoundCue.Coin);
            }

            return;
        }
    }

    /// <summary>Se sabe cómo es: los peces y los bichos que no se han pescado o cazado nunca salen en sombra.</summary>
    private bool Known(Exhibit e) => Town.Donated(e) || e.Wing switch
    {
        MuseumWing.Fish => Lake.Data.Album.ContainsKey(e.Id),
        MuseumWing.Bugs => Woods.Data.Album.ContainsKey(e.Id),
        _ => true,
    };

    /// <summary>Una pieza del museo en su cuadro; las que faltan, apagadas. Devuelve si se ha pulsado.</summary>
    private bool ExhibitIcon(Exhibit e, float size, bool dim, string note)
    {
        using var id = ImRaii.PushId(e.Key);
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##piece", new Vector2(size));
        var hovered = ImGui.IsItemHovered();
        if (!ImGui.IsItemVisible())
            return clicked;
        var dl = ImGui.GetWindowDrawList();
        var max = pos + new Vector2(size);
        var known = Known(e);
        Slot(dl, pos, max, hovered);
        dl.PushClipRect(pos, max, true);
        var v = new Vg(dl, pos + new Vector2(size / 2), size / 46);
        switch (e.Wing)
        {
            case MuseumWing.Fish:
                FishPainter.Draw(v.At(Vector2.Zero, 0, 0.8f), LakeCatalog.Get(e.Id)!, Time, dim ? 0 : 1, !known);
                break;
            case MuseumWing.Bugs:
                BugPainter.Draw(v.At(Vector2.Zero, 0, 0.8f), WoodsCatalog.Get(e.Id)!, Time, dim ? 0 : 0.4f, !known);
                break;
            case MuseumWing.Treasures:
                TreasurePainter.Draw(v, e.Id, Time);
                break;
            default:
                GardenPainter.Produce(v, e.Id, Time);
                break;
        }

        dl.PopClipRect();
        if (dim)
            dl.AddRectFilled(pos, max, Vg.Col(24, 20, 32, 150), 6 * S);
        if (Town.Honored(e))
            v.Star(16, -16, 5.4f, Vg.Col(210, 240, 255), Time);
        if (hovered)
            WrapTip((known ? Loc.T(e.NameKey) : "???") + (note.Length > 0 ? "\n" + note : string.Empty));
        return clicked;
    }

    private void WingPanel(MuseumWing wing)
    {
        DonationList(wing);
        ImGui.TextColored(Dim, Loc.T("town.wing_from." + wing));
        foreach (var set in MuseumCatalog.InWing(wing))
        {
            var (got, all) = (Town.DonatedIn(set), set.Pieces.Length);
            var fold = "set." + set.Id;
            if (museumJump == set.Id)
            {
                Config.Folded.Remove(fold);
                ImGui.SetScrollHereY(0);
                museumJump = null;
            }

            if (!Fold(fold, TownText.Set(set), got == all ? FontAwesomeIcon.CheckCircle : Wings.First(w => w.Wing == wing).Icon, $"{got}/{all}"))
                continue;
            ImGui.TextColored(got == all ? Good : Dim, Loc.T(got == all ? "town.set_done" : "town.set_prize", set.Nuts, set.Stamps));
            var size = 40 * S;
            var gap = ImGui.GetStyle().ItemSpacing.X;
            var cols = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + gap) / (size + gap)));
            for (var i = 0; i < all; i++)
            {
                if (i % cols != 0)
                    ImGui.SameLine();
                var e = set.Pieces[i];
                var has = Town.Donated(e);
                ExhibitIcon(e, size, !has, Loc.T(Town.Honored(e) ? "town.piece_honor" : has ? "town.piece_has" : "town.piece_missing"));
            }
        }
    }
}
