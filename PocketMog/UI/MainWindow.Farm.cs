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

/// <summary>La granja: la escena de la izquierda y, a la derecha, el campo, los animales, el tractor y el almacén.</summary>
public sealed partial class MainWindow
{
    /// <summary>Pestaña de la granja dentro del menú Pueblo.</summary>
    private const int FarmSub = 5;

    private FarmView? farmView;
    private int farmMode;
    private int farmRename = -1;
    private string farmName = string.Empty;

    private FarmView FarmScene => farmView ??= new FarmView(plugin);

    private FarmSim Farm => Sim.Farm;

    /// <summary>Se está viendo la granja a la izquierda, en vez de la casa.</summary>
    private bool FarmOnScreen => tab == TownTab && townSub == FarmSub && Farm.Open && Town.CanWalk;

    private void DrawFarmScene(Vector2 size)
    {
        FarmScene.Big = Config.TownBig;
        FarmScene.Draw(size);
        if (FarmScene.BigClicked)
        {
            Config.TownBig = !Config.TownBig;
            Config.Save();
        }

        while (FarmScene.Events.Count > 0)
        {
            var e = FarmScene.Events.Dequeue();
            if (e.Kind == "gate")
                townSub = VillageSub;
            else if (e.Kind == "board")
                farmMode = FunMode;
            else
                farmMode = e.Id switch { "barn" => 1, "garage" => 2, "silo" or "market" or "mill" => 3, _ => 0 };
        }

        while (Farm.News.Count > 0)
            TellFarm(Farm.News.Dequeue());
    }

    private void TellFarm(FarmNews n)
    {
        var text = n.Key switch
        {
            "level" => Loc.T("farm.news.level", n.Amount),
            "skin" => Loc.T("farm.news.skin", Loc.T("farm.skin." + n.What)),
            "task" => Loc.T("farm.news.task", n.Amount),
            "tasks" => Loc.T("farm.news.tasks", Loc.T("farm.piece." + n.What)),
            _ => Loc.T("farm.news." + n.Key, Sim.Pet.Name),
        };
        FarmScene.Toast(text, Vg.Col(255, 214, 110), n.Key switch { "level" => FontAwesomeIcon.LevelUpAlt, "skin" => FontAwesomeIcon.PaintBrush, "starts" => FontAwesomeIcon.Tractor, "task" => FontAwesomeIcon.ClipboardCheck, "tasks" => FontAwesomeIcon.Gift, _ => FontAwesomeIcon.Star });
        Service.Sounds.Play(SoundCue.Celebrate);
    }

    private static readonly (FontAwesomeIcon Icon, string Key, uint Color)[] FarmModes =
    {
        (FontAwesomeIcon.Seedling, "field", Vg.Col(150, 200, 90)),
        (FontAwesomeIcon.Paw, "beasts", Vg.Col(240, 160, 120)),
        (FontAwesomeIcon.Tractor, "tractor", Vg.Col(230, 100, 90)),
        (FontAwesomeIcon.BoxOpen, "store", Vg.Col(230, 190, 90)),
        (FontAwesomeIcon.Star, "fun", Vg.Col(180, 150, 240)),
    };

    private const int FunMode = 4;

    private void DrawFarmPanel()
    {
        if (!Farm.Open)
        {
            FarmClosed();
            return;
        }

        if (!Town.CanWalk)
        {
            ImGui.TextWrapped(Loc.T(Sim.IsEgg ? "town.no_egg" : Sim.Away ? "town.no_away" : "town.no_asleep", Sim.Pet.Name));
            if (!Sim.IsEgg && !Sim.Away && IconButton(FontAwesomeIcon.Sun, Loc.T("act.wake")))
                Show(Sim.ToggleSleep());
            ImGui.Spacing();
        }

        FarmLevel();
        var badges = new[] { Farm.RipeTiles > 0 ? 1 : 0, Farm.ReadyBeasts + (Farm.Hungry ? 1 : 0), FarmCatalog.Parts.Count(Farm.CanFix), 0, Farm.Tasks.Count(t => !Farm.TaskDone(t)) };
        farmMode = TileTabs("farmtabs", FarmModes.Select((m, i) => new TileTab(m.Icon, Loc.T("farm.tab." + m.Key), m.Color, badges[i], Loc.T("farm.tab." + m.Key + ".d"))).ToArray(), farmMode);
        if (Classic)
            UiKit.Line();
        switch (farmMode)
        {
            case 0:
                FieldPanel();
                break;
            case 1:
                BeastPanel();
                break;
            case 2:
                TractorPanel();
                break;
            case FunMode:
                FunPanel();
                break;
            default:
                StorePanel();
                break;
        }
    }

    /// <summary>Lo que falta para abrirla: el huerto al máximo.</summary>
    /// <summary>Paisaje de detrás del tractor en las fichas.</summary>
    private void Countryside(ImDrawListPtr dl, Vector2 pos, Vector2 size)
    {
        const float zoom = 0.8f;
        var land = new Vg(dl, pos, zoom * S);
        var (wide, tall) = (size.X / (zoom * S), size.Y / (zoom * S));
        Games.FarmStage.Far(land, wide, tall * 0.56f, Time);
        Games.FarmStage.Meadow(land, wide, tall * 0.56f, tall + 4, Time, 9);
    }

    private void FarmClosed()
    {
        Section(Loc.T("farm.name"), FontAwesomeIcon.Tractor);
        ImGui.TextWrapped(Loc.T("farm.closed", FarmSim.GardenLevel));
        ImGui.Spacing();
        var size = new Vector2(ImGui.GetContentRegionAvail().X, 130 * S);
        var pos = IconBox(size);
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos, pos + size, true);
        Countryside(dl, pos, size);
        RanchPainter.Tractor(new Vg(dl, pos + new Vector2(size.X * 0.5f, size.Y - (22 * S)), 0.98f * S), new TractorLook("old", 0, 0, 0, 0, 0, 0), FarmTool.None, 0, Time, false);
        if (size.X > 330 * S)
        {
            RanchPainter.Beast(new Vg(dl, pos + new Vector2(size.X * 0.15f, size.Y - (20 * S)), 1.1f * S), "karakul", new BeastPose(0, false, false, false, true, 0), Time, 1);
            RanchPainter.Beast(new Vg(dl, pos + new Vector2(size.X * 0.87f, size.Y - (20 * S)), 1.1f * S), "dodo", new BeastPose(0, false, false, false, false, 0), Time, 2);
        }

        dl.PopClipRect();
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("farm.closed_now", Garden.Level, FarmSim.GardenLevel));
        var goal = GardenCatalog.LevelRange(FarmSim.GardenLevel).From;
        Bars.Progress(Math.Clamp(Garden.Data.Xp / (float)goal, 0, 1), new Vector2(ImGui.GetContentRegionAvail().X, 16 * S), Vg.Col(130, 200, 90), Loc.T("bar.xp", Garden.Data.Xp, goal));
        ImGui.Spacing();
        if (ActionButton(FontAwesomeIcon.Seedling, Loc.T("farm.go_garden"), true))
            OpenGarden(GrowSub);
    }

    private void FarmLevel()
    {
        var (from, to) = FarmCatalog.LevelRange(Farm.Level);
        ImGui.TextColored(Gold, Loc.T("farm.level", Farm.Level));
        var full = from == to;
        Bars.Progress(full ? 1 : (Farm.Data.Xp - from) / (float)(to - from), new Vector2(ImGui.GetContentRegionAvail().X, 15 * S), Vg.Col(230, 170, 80), full ? Loc.T("farm.level_max") : Loc.T("bar.xp", Farm.Data.Xp - from, to - from));
        if (ImGui.IsItemHovered())
            WrapTip(Loc.T("farm.level_tip"));
        ImGui.Spacing();
    }

    private void ArtBox(float size, Action<Vg> art, float scale = 46, bool dim = false)
    {
        var pos = IconBox(new Vector2(size), dim);
        var dl = ImGui.GetWindowDrawList();
        art(new Vg(dl, pos + new Vector2(size / 2), size / scale));
        if (dim)
            dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(20, 20, 30, 130), 6 * S);
    }

    // ---------------- El campo ----------------

    private void FieldPanel()
    {
        var field = Farm.Data.Field;
        Section(Loc.T("farm.field_now"), FontAwesomeIcon.Seedling, Loc.T("farm.tiles", field.Count));
        var parts = new List<DotPart>();
        void Part(string key, FarmTool tool, Vector4 col)
        {
            var n = Farm.Left(tool);
            if (n > 0)
                parts.Add(new DotPart(Loc.T(key, n), col));
        }

        Part("farm.left_harvest", FarmTool.Harvest, Good);
        Part("farm.left_water", FarmTool.Water, new Vector4(0.6f, 0.82f, 1, 1));
        Part("farm.left_sow", FarmTool.Sow, Gold);
        Part("farm.left_plow", FarmTool.Plow, Dim);
        var growing = field.Where(t => t.Ground == FarmGround.Sown && !FarmSim.Ripe(t)).ToList();
        if (parts.Count > 0)
            DotLine(0, parts.ToArray());
        if (growing.Count > 0)
        {
            var next = growing.Min(t => (FarmCatalog.Crop(t.Crop)!.Hours - t.Grown) / (t.Wet ? 1 : FarmCatalog.DryGrowth));
            ImGui.TextColored(Dim, Loc.T("farm.next_ripe", FarmView.Hours(next)));
        }

        ImGui.TextColored(Dim, Loc.T(Farm.Drives ? "farm.field_how_tractor" : "farm.field_how"));
        if (Farm.NextRow is { } row)
        {
            var buy = Loc.T("farm.row_buy");
            using var grid = Cards("##row", 250, 1);
            if (grid.Open)
            {
                var ok = Farm.Level >= row.Level;
                using var card = grid.Next();
                card.Body(
                    40 * S,
                    SideWidth(buy, "9999"),
                    () => ArtBox(40 * S, v =>
                    {
                        for (var i = 0; i < 3; i++)
                            Craft.Round(v, -17, -14 + (i * 10), 17, -6 + (i * 10), 2, i == 2 ? Vg.Col(150, 200, 110) : Vg.Col(158, 112, 80), Craft.L, 1.3f);
                    }),
                    () =>
                    {
                        ImGui.TextColored(Gold, Loc.T("farm.row_t"));
                        ImGui.TextColored(Dim, Loc.T("farm.row_d", FarmCatalog.Columns));
                        if (!ok)
                            ImGui.TextColored(Bad, Loc.T("farm.needs_level", row.Level));
                    },
                    () =>
                    {
                        SidePrice(NutIcon, row.Nuts.ToString(), Sim.Profile.Nuts >= row.Nuts ? Gold : Bad);
                        if (SideButton(buy, ok && Sim.Profile.Nuts >= row.Nuts, true) && Farm.BuyRow())
                            Service.Sounds.Play(SoundCue.Buy);
                    });
            }
        }

        Section(Loc.T("farm.seeds"), FontAwesomeIcon.Leaf);
        ImGui.TextColored(Dim, Loc.T("farm.seeds_d"));
        var pick = Loc.T("farm.sow_this");
        using var cards = Cards("##crops", 250);
        if (!cards.Open)
            return;
        foreach (var c in FarmCatalog.Crops)
        {
            using var id = ImRaii.PushId(c.Id);
            var open = Farm.Level >= c.Level;
            var chosen = Farm.Data.Seed == c.Id;
            using var card = cards.Next(chosen);
            card.Body(
                44 * S,
                SideWidth(pick),
                () => ArtBox(44 * S, v => RanchPainter.CropIcon(v, c.Id, Time), 50, !open),
                () =>
                {
                    ImGui.TextColored(open ? Gold : Dim, Loc.T(c.NameKey));
                    if (!open)
                        ImGui.TextColored(Bad, Loc.T("farm.needs_level", c.Level));
                    DotLine(0, new DotPart(FarmView.Hours(c.Hours), Dim), new DotPart(Loc.T("farm.seed_cost", c.Seed), Dim), new DotPart(Loc.T("farm.sells", c.Price), Gold), new DotPart(Loc.T("farm.feeds", c.Feed), Good));
                },
                () =>
                {
                    if (chosen && FarmScene.Tool == FarmTool.Sow)
                        SideDone();
                    else if (SideButton(pick, open && Town.CanWalk, true))
                    {
                        Farm.Data.Seed = c.Id;
                        if (FarmScene.Tool != FarmTool.Sow)
                            FarmScene.Pick(FarmTool.Sow);
                    }
                });
        }
    }

    // ---------------- Diversión ----------------

    /// <summary>Encargos del día, juegos propios y lo que queda por tocar hoy.</summary>
    private void FunPanel()
    {
        var tasks = Farm.Tasks;
        var go = Loc.T("farm.today.go");
        Section(Loc.T("farm.tasks"), FontAwesomeIcon.ClipboardList, $"{tasks.Count(Farm.TaskDone)}/{tasks.Length}");
        ImGui.TextColored(Dim, tasks.All(Farm.TaskDone) ? Loc.T("farm.tasks_all") : Loc.T("farm.tasks_d", FarmSim.TaskNuts));
        using (var grid = Cards("##farmtasks", 250))
        {
            if (grid.Open)
            {
                foreach (var task in tasks)
                {
                    using var id = ImRaii.PushId(task.Id);
                    var done = Farm.TaskDone(task);
                    var game = Array.IndexOf(FarmSim.GameIds, task.Id);
                    var place = task.Id switch { "drive" or "tiles" => "tractor", "apples" => "tree", "forage" => "forage", "skip" => "pond", "dog" => "dog", _ => "barn" };
                    using var card = grid.Next(done);
                    card.Body(
                        48 * S,
                        SideWidth(go),
                        () => ArtBox(48 * S, v => ScenePainter.TaskIcon(v, task.Id, Time), 54),
                        () =>
                        {
                            ImGui.TextColored(done ? Good : Gold, Loc.T(task.NameKey));
                            Bars.Progress(Farm.Progress(task) / (float)task.Goal, new Vector2(ImGui.GetContentRegionAvail().X, 14 * S), done ? Vg.Col(120, 196, 100) : Vg.Col(230, 170, 80), $"{Farm.Progress(task)}/{task.Goal}");
                        },
                        () =>
                        {
                            if (done)
                                SideDone();
                            else if (game >= 0)
                            {
                                if (SideButton(go, Sim.CanPlayMinigame && games.Active == MinigameKind.None, true))
                                    games.Start(Minigames.Farm[game]);
                            }
                            else if (SideButton(go, Town.CanWalk, true))
                            {
                                // Ya va en el tractor: no hay que bajarse.
                                if (place != "tractor" || !FarmScene.Driving)
                                    FarmScene.WalkTo(place);
                            }
                        });
                }
            }
        }

        Section(Loc.T("farm.games"), FontAwesomeIcon.Gamepad);
        ImGui.TextColored(Dim, Loc.T("farm.games_d"));
        if (!Sim.CanPlayMinigame)
            ImGui.TextColored(Bad, Loc.T(Sim.Away ? "res.Away" : "game.tired", Sim.Pet.Name));
        GamesToday();
        ImGui.Spacing();
        GameCards(Minigames.Farm, 262, 3);

        Section(Loc.T("farm.today"), FontAwesomeIcon.Sun);
        ImGui.TextColored(Dim, Loc.T("farm.today_d") + " " + Loc.T("farm.apples_have", Farm.Data.Apples));
        var beasts = Farm.Data.Animals;
        var today = new (string Key, string Icon, string Place, int Left, int All)[]
        {
            ("trees", "trees", "tree", Farm.TreesLeft, FarmMap.Trees.Length),
            ("forage", "forage", "forage", FarmSim.ForagePerDay - Farm.Data.Foraged.Count, FarmSim.ForagePerDay),
            ("pet", "pet", "barn", beasts.Count(a => !Farm.PettedToday(a)), beasts.Count),
            ("brush", "brush", "barn", beasts.Count(a => !Farm.BrushedToday(a)), beasts.Count),
            ("dog", "dog", "dog", Farm.Data.DogDone ? 0 : 1, 1),
            ("hay", "hay", "hay", Farm.Data.HayDone ? 0 : 1, 1),
            ("mill", "mill", "mill", Farm.Data.MillDone ? 0 : 1, 1),
            ("skip", "skip", "pond", Farm.Data.SkipDone ? 0 : 1, 1),
        };
        using var cards = Cards("##farmtoday", 235);
        if (!cards.Open)
            return;
        foreach (var x in today.Where(x => x.All > 0))
        {
            using var id = ImRaii.PushId(x.Key);
            using var card = cards.Next();
            card.Body(
                40 * S,
                SideWidth(go),
                () => ArtBox(40 * S, v => ScenePainter.TaskIcon(v, x.Icon, Time), 54),
                () =>
                {
                    ImGui.TextColored(x.Left > 0 ? Gold : Dim, Loc.T("farm.today." + x.Key));
                    ImGui.TextColored(x.Left > 0 ? Dim : Good, $"{x.All - x.Left}/{x.All}");
                },
                () =>
                {
                    if (x.Left <= 0)
                        SideDone();
                    else if (SideButton(go, Town.CanWalk))
                        FarmScene.WalkTo(x.Place);
                });
        }
    }

    // ---------------- Los animales ----------------

    private void BeastPanel()
    {
        Section(Loc.T("farm.trough"), FontAwesomeIcon.Utensils);
        var room = Farm.TroughRoom;
        Bars.Progress(Farm.Data.Trough / room, new Vector2(ImGui.GetContentRegionAvail().X, 16 * S), Farm.Hungry ? Vg.Col(220, 90, 80) : Vg.Col(222, 178, 88), $"{MathF.Ceiling(Farm.Data.Trough)}/{room}");
        ImGui.TextColored(Farm.Hungry ? Bad : Dim, Farm.TroughHours is not { } h ? Loc.T("farm.trough_idle") : h < 0.1f ? Loc.T("farm.hungry") : Loc.T("farm.trough_for", FarmView.Hours(h)));
        ImGui.TextUnformatted(Loc.T("farm.feed_have", Farm.Data.Feed));
        var missing = (int)MathF.Ceiling(room - Farm.Data.Trough);
        using (ImRaii.Disabled(Farm.Data.Feed == 0 || missing <= 0 || !Town.CanWalk))
        {
            if (ActionButton(FontAwesomeIcon.Utensils, Loc.T("farm.fill"), missing > 0))
                FarmScene.Fill();
        }

        var bag = missing > 0 ? missing : 10;
        var buyFeed = Loc.T("farm.buy_feed", bag, bag * FarmCatalog.FeedPrice);
        ImGui.SameLine();
        WrapIfNeeded(ImGui.CalcTextSize(buyFeed).X + (44 * S));
        using (ImRaii.Disabled(Sim.Profile.Nuts < bag * FarmCatalog.FeedPrice))
        {
            if (IconButton(FontAwesomeIcon.ShoppingBasket, buyFeed) && Farm.BuyFeed(bag))
                Service.Sounds.Play(SoundCue.Buy);
        }

        Section(Loc.T("farm.mine"), FontAwesomeIcon.Paw, $"{Farm.Data.Animals.Count}/{Farm.BeastRoom}");
        if (Farm.Data.Animals.Count == 0)
            ImGui.TextColored(Dim, Loc.T("farm.no_beasts"));
        else
            MyBeasts();
        BarnCard();

        if (!Fold("farm.buy", Loc.T("farm.beast_shop"), FontAwesomeIcon.Store))
            return;
        var full = Farm.Data.Animals.Count >= Farm.BeastRoom;
        if (full)
            ImGui.TextColored(Bad, Loc.T("farm.barn_full"));
        var adopt = Loc.T("farm.adopt");
        using var grid = Cards("##beastshop", 260);
        if (!grid.Open)
            return;
        foreach (var b in FarmCatalog.Beasts)
        {
            using var id = ImRaii.PushId(b.Id);
            var open = Farm.Level >= b.Level;
            using var card = grid.Next();
            card.Body(
                56 * S,
                SideWidth(adopt, "9999"),
                () => BeastBox(b.Id, 56 * S, false, open),
                () =>
                {
                    ImGui.TextColored(open ? Gold : Dim, Loc.T(b.NameKey));
                    if (!open)
                        ImGui.TextColored(Bad, Loc.T("farm.needs_level", b.Level));
                    ImGui.TextColored(Dim, Loc.T("farm.a." + b.Id + ".d"));
                    ImGui.TextColored(Good, Loc.T("farm.gives", Upper(Loc.T(b.ProductKey)), FarmView.Hours(b.Hours), b.Value));
                },
                () =>
                {
                    SidePrice(NutIcon, b.Price.ToString(), Sim.Profile.Nuts >= b.Price ? Gold : Bad);
                    if (SideButton(adopt, open && !full && Sim.Profile.Nuts >= b.Price, true) && Farm.BuyBeast(b.Id, BeastName()) is { } a)
                    {
                        FarmScene.Toast(Loc.T("farm.welcome", a.Name), Vg.Col(255, 170, 190), FontAwesomeIcon.Heart);
                        Service.Sounds.PlayFarm(a.Kind);
                    }
                });
        }
    }

    /// <summary>Un nombre que no tenga ya otro animal.</summary>
    private string BeastName()
    {
        var names = Loc.T("farm.names").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var free = names.Where(n => Farm.Data.Animals.All(a => a.Name != n)).ToArray();
        return (free.Length > 0 ? free : names)[townRng.Next(free.Length > 0 ? free.Length : names.Length)];
    }

    private void BeastBox(string kind, float size, bool ready, bool open = true)
    {
        var pos = IconBox(new Vector2(size), !open);
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos + new Vector2(2 * S), pos + new Vector2(size - (2 * S)), true);
        var k = size / MathF.Max(RanchPainter.BeastHeight(kind) + 20, (RanchPainter.BeastHalf(kind) * 2) + 22);
        RanchPainter.Beast(new Vg(dl, pos + new Vector2(size / 2, size - (7 * S)), k), kind, new BeastPose(0, false, false, false, ready, 0), Time, kind.Length);
        dl.PopClipRect();
        if (!open)
            dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(20, 20, 30, 130), 6 * S);
    }

    private void MyBeasts()
    {
        var name = Loc.T("farm.rename");
        var ok = Loc.T("farm.rename_ok");
        using var grid = Cards("##beasts", 250);
        if (!grid.Open)
            return;
        foreach (var a in Farm.Data.Animals)
        {
            using var id = ImRaii.PushId(a.Id);
            using var card = grid.Next(a.Ready);
            card.Body(
                52 * S,
                SideWidth(name, ok),
                () => BeastBox(a.Kind, 52 * S, a.Ready),
                () =>
                {
                    if (farmRename == a.Id)
                    {
                        ImGui.SetNextItemWidth(Math.Max(60 * S, ImGui.GetContentRegionAvail().X - (6 * S)));
                        ImGui.InputText("##name", ref farmName, 18);
                    }
                    else
                    {
                        ImGui.TextColored(Gold, a.Name);
                    }

                    ImGui.TextColored(Dim, Loc.T("farm.a." + a.Kind));
                    ImGui.TextColored(a.Ready ? Good : Farm.Hungry ? Bad : Dim, FarmScene.Mood(a));
                    Bars.Progress(a.Love / 100, new Vector2(Math.Max(40 * S, ImGui.GetContentRegionAvail().X - (6 * S)), 8 * S), Vg.Col(240, 110, 140), Loc.T("bar.love", (int)a.Love));
                    if (ImGui.IsItemHovered())
                        WrapTip(Loc.T("farm.love_tip", (int)a.Love));
                },
                () =>
                {
                    if (!SideButton(farmRename == a.Id ? ok : name, farmRename != a.Id || farmName.Trim().Length > 0))
                        return;
                    if (farmRename == a.Id)
                    {
                        a.Name = farmName.Trim();
                        farmRename = -1;
                        Sim.Touch();
                    }
                    else
                    {
                        (farmRename, farmName) = (a.Id, a.Name);
                    }
                });
        }
    }

    private void BarnCard()
    {
        if (Farm.NextBarn is not { } b)
            return;
        var grow = Loc.T("farm.barn_grow");
        using var grid = Cards("##barn", 250, 1);
        if (!grid.Open)
            return;
        var ok = Farm.Level >= b.Level;
        using var card = grid.Next();
        card.Body(
            40 * S,
            SideWidth(grow, "9999"),
            () => ArtBox(40 * S, BarnGlyph),
            () =>
            {
                ImGui.TextColored(Gold, Loc.T("farm.barn_t"));
                ImGui.TextColored(Dim, Loc.T("farm.barn_d", b.Beasts, b.Trough));
                if (!ok)
                    ImGui.TextColored(Bad, Loc.T("farm.needs_level", b.Level));
            },
            () =>
            {
                SidePrice(NutIcon, b.Nuts.ToString(), Sim.Profile.Nuts >= b.Nuts ? Gold : Bad);
                if (SideButton(grow, ok && Sim.Profile.Nuts >= b.Nuts, true) && Farm.BuyBarn())
                    Service.Sounds.Play(SoundCue.Buy);
            });
    }

    private static void BarnGlyph(Vg v)
    {
        var red = Vg.Col(214, 86, 78);
        v.Poly(new Vector2[] { new(-16, 16), new(-16, -3), new(-10, -12), new(0, -17), new(10, -12), new(16, -3), new(16, 16) }, red, Craft.L, 1.7f);
        v.Rect(-7, 1, 7, 16, Vg.Darken(red, 0.24f), Craft.White, 1.8f);
        v.Line(-7, 1, 7, 16, Craft.White, 1.8f);
        v.Line(7, 1, -7, 16, Craft.White, 1.8f);
        v.Circle(0, -7, 3, Craft.White, Craft.L, 1);
    }

    // ---------------- El tractor ----------------

    private void PieceRow()
    {
        var used = 0f;
        foreach (var p in FarmCatalog.Pieces)
        {
            var id = p.Id;
            Chip(v => RanchPainter.Piece(v, id, Time), $"{Farm.Data.Pieces.GetValueOrDefault(id)}", Loc.T(p.NameKey) + "\n" + Loc.T(id is "piston" or "core" ? "farm.piece_boss" : "farm.piece_guard"), ref used);
        }

        ImGui.Spacing();
    }

    private void TractorPanel()
    {
        var size = new Vector2(ImGui.GetContentRegionAvail().X, 128 * S);
        var pos = IconBox(size);
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos + new Vector2(2 * S), pos + size - new Vector2(2 * S), true);
        Countryside(dl, pos, size);
        var tool = Farm.Part("trailer") > 0 ? FarmTool.Harvest : FarmTool.None;
        RanchPainter.Tractor(new Vg(dl, pos + new Vector2((size.X / 2) + (tool == FarmTool.None ? 0 : 26 * S), size.Y - (16 * S)), 1.02f * S), TractorLook.Of(Farm), tool, 0, Time, false, 0.8f, "corn");
        dl.PopClipRect();
        ImGui.TextColored(Gold, Loc.T(Farm.Data.Skin == "old" ? Farm.Data.Tractor.Values.Sum() switch { 0 => "farm.state0", < 7 => "farm.state1", < 18 => "farm.state2", _ => "farm.state3" } : "farm.skin." + Farm.Data.Skin, Sim.Pet.Name));
        ImGui.TextColored(Dim, Loc.T(Farm.Drives ? "farm.tractor_how" : "farm.tractor_fix"));
        if (!Farm.Drives)
        {
            ImGui.TextWrapped(Loc.T("farm.start_d"));
            using (ImRaii.Disabled(!Town.CanWalk))
            {
                if (ActionButton(FontAwesomeIcon.Key, Loc.T("farm.start_now"), true))
                    FarmScene.WalkTo("tractor");
            }
        }

        Section(Loc.T("farm.pieces"), FontAwesomeIcon.Cogs);
        PieceRow();
        ImGui.TextColored(Dim, Loc.T("farm.pieces_d", TownText.Name("mogferro")));
        using (ImRaii.Disabled(!Town.CanWalk))
        if (IconButton(FontAwesomeIcon.Hammer, Loc.T("farm.go_forge")))
        {
            townSub = VillageSub;
            forgeMode = PiecesMode;
            GoTo("forge");
        }

        Section(Loc.T("farm.parts"), FontAwesomeIcon.Wrench, $"{(int)(Farm.Shape * 100)} %");
        var (repair, better) = (Loc.T("farm.repair"), Loc.T("farm.improve"));
        using (var grid = Cards("##parts", 280))
        {
            if (grid.Open)
            {
                foreach (var part in FarmCatalog.Parts)
                    PartCard(grid, part, repair, better);
            }
        }

        if (Fold("farm.skins", Loc.T("farm.skins"), FontAwesomeIcon.PaintBrush, $"{Farm.Data.Skins.Count}/{FarmCatalog.Skins.Length}"))
            TractorSkins();
    }

    private void PartCard(CardGrid grid, string part, string repair, string better)
    {
        using var id = ImRaii.PushId(part);
        var level = Farm.Part(part);
        var job = FarmCatalog.Job(part, level);
        var can = Farm.CanFix(part);
        using var card = grid.Next(can);
        card.Body(
            44 * S,
            SideWidth(repair, better, "9999"),
            () => ArtBox(44 * S, v => PartGlyph(v, part, level)),
            () =>
            {
                ImGui.TextColored(Gold, Loc.T("farm.part." + part));
                PartStars(level);
                ImGui.TextColored(level == 0 ? Bad : Dim, Loc.T($"farm.part.{part}.{level}"));
                if (job == null)
                    return;
                ImGui.TextColored(Good, Loc.T("farm.then", Loc.T($"farm.part.{part}.{level + 1}")));
                DotLine(0, job.Needs.Select(n =>
                {
                    var have = Farm.Data.Pieces.GetValueOrDefault(n.Piece);
                    return new DotPart($"{Loc.T("farm.piece." + n.Piece)} {have}/{n.Count}", have >= n.Count ? Good : Bad);
                }).ToArray());
            },
            () =>
            {
                if (job == null)
                {
                    SideDone();
                    return;
                }

                SidePrice(NutIcon, job.Nuts.ToString(), Sim.Profile.Nuts >= job.Nuts ? Gold : Bad);
                if (SideButton(level == 0 ? repair : better, can, true) && Farm.Fix(part))
                {
                    FarmScene.Toast(Loc.T(level == 0 ? "farm.fixed" : "farm.improved", Loc.T("farm.part." + part)), Vg.Col(150, 220, 250), FontAwesomeIcon.Wrench);
                    Service.Sounds.Play(SoundCue.Buy);
                }
            });
    }

    private void PartStars(int level)
    {
        var size = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size * FarmCatalog.MaxPart, size));
        for (var i = 0; i < FarmCatalog.MaxPart; i++)
            RanchPainter.Piece(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2((i + 0.5f) * size, size / 2), size / 46), "gear", 0);
        if (level < FarmCatalog.MaxPart)
            ImGui.GetWindowDrawList().AddRectFilled(pos + new Vector2(level * size, 0), pos + new Vector2(size * FarmCatalog.MaxPart, size), Classic ? Vg.Col(40, 44, 40, 170) : Vg.Col(60, 40, 32, 170), 3 * S);
    }

    private void PartGlyph(Vg v, string part, int level)
    {
        switch (part)
        {
            case "engine":
                RanchPainter.Piece(v.At(new Vector2(-6, 4), 0, 0.72f), "piston", Time);
                RanchPainter.Piece(v.At(new Vector2(8, -5), 0, 0.6f), "gear", level > 0 ? Time * 2 : 0);
                break;
            case "wheels":
                RanchPainter.Piece(v, "tire", Time);
                break;
            case "plow":
                RanchPainter.ToolIcon(v, FarmTool.Plow, "wheat", Time);
                break;
            case "tank":
                RanchPainter.ToolIcon(v, FarmTool.Water, "wheat", Time);
                break;
            case "trailer":
                RanchPainter.ToolIcon(v, FarmTool.Harvest, "wheat", Time);
                break;
            default:
                RanchPainter.Tractor(v.At(new Vector2(0, 16), 0, 0.31f), TractorLook.Of(Farm, "old"), FarmTool.None, 0, Time, false);
                break;
        }
    }

    private void TractorSkins()
    {
        var (use, buy) = (Loc.T("farm.skin_use"), Loc.T("shop.buy"));
        using var grid = Cards("##skins", 260);
        if (!grid.Open)
            return;
        foreach (var s in FarmCatalog.Skins)
        {
            using var id = ImRaii.PushId(s.Id);
            var has = Farm.Data.Skins.Contains(s.Id);
            var on = Farm.Data.Skin == s.Id;
            using var card = grid.Next(on);
            card.Body(
                70 * S,
                SideWidth(use, buy, "9999"),
                () => ArtBox(70 * S, v => RanchPainter.Tractor(v.At(new Vector2(-3, 24), 0, 0.5f), has ? TractorLook.Of(Farm, s.Id) : TractorLook.New(s.Id), FarmTool.None, 0, Time, false), 76),
                () =>
                {
                    ImGui.TextColored(Gold, Loc.T(s.NameKey));
                    ImGui.TextColored(Dim, Loc.T(s.AboutKey));
                    if (has || s.Win == null)
                        return;
                    var (cur, goal) = s.Win(Sim);
                    ImGui.TextColored(BonusColor, Loc.T(s.WinKey, goal) + $" ({Math.Min(cur, goal)}/{goal})");
                },
                () =>
                {
                    if (on)
                    {
                        SideDone();
                    }
                    else if (has)
                    {
                        if (SideButton(use, true, true))
                            Farm.UseSkin(s.Id);
                    }
                    else if (s.Stamps > 0 || s.Nuts > 0)
                    {
                        var can = s.Stamps > 0 ? Sim.Profile.Stamps >= s.Stamps : Sim.Profile.Nuts >= s.Nuts;
                        SidePrice(s.Stamps > 0 ? StampIcon : NutIcon, (s.Stamps > 0 ? s.Stamps : s.Nuts).ToString(), can ? Gold : Bad);
                        if (SideButton(buy, can, true) && Farm.BuySkin(s.Id))
                            Service.Sounds.Play(SoundCue.Celebrate);
                    }
                });
        }
    }

    // ---------------- El almacén ----------------

    private void StorePanel()
    {
        Section(Loc.T("farm.silo_t"), FontAwesomeIcon.Leaf, Farm.Data.Silo.Values.Sum().ToString());
        ImGui.TextColored(Dim, Loc.T("farm.silo_d"));
        ImGui.TextUnformatted(Loc.T("farm.feed_have", Farm.Data.Feed));
        var (sell, grind) = (Loc.T("farm.sell_all"), Loc.T("farm.grind"));
        if (Farm.Data.Silo.Count == 0)
            ImGui.TextColored(Dim, Loc.T("farm.silo_empty"));
        else
        {
            using var grid = Cards("##silo", 250);
            if (grid.Open)
            {
                foreach (var c in FarmCatalog.Crops.Where(c => Farm.Data.Silo.ContainsKey(c.Id)))
                {
                    var n = Farm.Data.Silo[c.Id];
                    using var id = ImRaii.PushId(c.Id);
                    using var card = grid.Next();
                    card.Body(
                        44 * S,
                        SideWidth(sell, grind),
                        () => ArtBox(44 * S, v => RanchPainter.CropIcon(v, c.Id, Time), 50),
                        () =>
                        {
                            ImGui.TextColored(Gold, $"{Loc.T(c.NameKey)} ×{n}");
                            ImGui.TextColored(Dim, Loc.T("farm.worth", c.Price * n));
                            ImGui.TextColored(Dim, Loc.T("farm.grinds", c.Feed * Math.Min(n, 10), Math.Min(n, 10)));
                        },
                        () =>
                        {
                            if (SideButton(sell, true, true))
                                Sold(Farm.SellCrop(c.Id, n));
                            if (SideButton(grind) && Farm.Grind(c.Id, Math.Min(n, 10)) > 0)
                                Service.Sounds.Play(SoundCue.Clean);
                        });
                }
            }
        }

        Section(Loc.T("farm.goods_t"), FontAwesomeIcon.Heart, Farm.Data.Goods.Values.Sum().ToString());
        ImGui.TextColored(Dim, Loc.T("farm.goods_d"));
        if (Farm.Data.Goods.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("farm.goods_empty"));
            return;
        }

        using var goods = Cards("##goods", 250);
        if (!goods.Open)
            return;
        foreach (var (key, n) in Farm.Data.Goods.OrderByDescending(x => FarmSim.GoodPrice(x.Key)).ToArray())
        {
            var (product, quality) = FarmCatalog.ParseProduct(key);
            using var id = ImRaii.PushId(key);
            using var card = goods.Next(quality == CropQuality.Gold);
            card.Body(
                44 * S,
                SideWidth(sell),
                () => ArtBox(44 * S, v => RanchPainter.Product(v, product, Time), 50),
                () =>
                {
                    ImGui.TextColored(quality switch { CropQuality.Gold => Gold, CropQuality.Silver => new Vector4(0.85f, 0.9f, 1, 1), _ => ImGui.GetStyle().Colors[(int)ImGuiCol.Text] }, $"{Upper(Loc.T("farm.p." + product))}{QualityText(quality)} ×{n}");
                    ImGui.TextColored(Dim, Loc.T("farm.worth", FarmSim.GoodPrice(key) * n));
                },
                () =>
                {
                    if (SideButton(sell, true, true))
                        Sold(Farm.SellGood(key, n));
                });
        }
    }

    private static string Upper(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    private static string QualityText(CropQuality q) => q switch { CropQuality.Gold => " (" + Loc.T("farm.q2") + ")", CropQuality.Silver => " (" + Loc.T("farm.q1") + ")", _ => string.Empty };

    private void Sold(int nuts)
    {
        if (nuts <= 0)
            return;
        FarmScene.Toast(Loc.T("farm.sold", nuts), Vg.Col(255, 214, 110), FontAwesomeIcon.Coins);
        Service.Sounds.Play(SoundCue.Coin);
    }

    // ---------------- Las piezas, en la fragua ----------------

    /// <summary>Apartado de la fragua en el que se forjan las piezas del tractor.</summary>
    private const int PiecesMode = 4;

    private void ForgePieces()
    {
        if (!Farm.Open)
        {
            ImGui.TextColored(Bad, Loc.T("farm.pieces_closed", FarmSim.GardenLevel));
            return;
        }

        var make = Loc.T("town.do.parts");
        using var grid = Cards("##pieces", 250);
        if (!grid.Open)
            return;
        foreach (var p in FarmCatalog.Pieces)
        {
            using var id = ImRaii.PushId(p.Id);
            using var card = grid.Next();
            card.Body(
                48 * S,
                SideWidth(make, "9999"),
                () => ArtBox(48 * S, v => RanchPainter.Piece(v, p.Id, Time)),
                () =>
                {
                    ImGui.TextColored(Gold, Loc.T(p.NameKey));
                    ImGui.TextColored(Dim, Loc.T("farm.piece." + p.Id + ".d"));
                    ImGui.TextUnformatted(Loc.T("farm.piece_have", Farm.Data.Pieces.GetValueOrDefault(p.Id)));
                },
                () =>
                {
                    var cost = Farm.PieceCost(p);
                    ForgePrice(cost);
                    if (SideButton(make, Town.Affords(cost), true) && Farm.ForgePiece(p.Id))
                        Forged(null, Loc.T("town.did.parts", Loc.T(p.NameKey)));
                });
        }
    }
}
