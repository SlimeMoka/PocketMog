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

/// <summary>La pestaña Diarias: tareas sencillas que se renuevan cada día y la tienda especial de sellos kupo.</summary>
public sealed partial class MainWindow
{
    private int dailySub;

    private void DrawDailies()
    {
        DrawItemPreview();
        var dailies = Sim.Dailies;
        dailies.EnsureToday(DateTime.UtcNow);

        // En una ventana baja, los sellos y el reinicio van dentro de la lista para dejarle sitio.
        var low = ImGui.GetContentRegionAvail().Y < 480 * S;
        if (!low)
            DailyStatus();

        var (prizes, pending) = Pending(DailyTab);
        var tasksLabel = Loc.T("daily.tab_tasks");
        var sub = new[]
        {
            prizes > 0
                ? PendingTab(FontAwesomeIcon.ListUl, tasksLabel, 0, prizes, WithHint("daily", 0, pending))
                : new TileTab(FontAwesomeIcon.ListUl, tasksLabel, TileColor(0), Tip: Hint("daily", 0)),
            new TileTab(FontAwesomeIcon.Stamp, Loc.T("daily.tab_shop"), TileColor(1), Tip: Hint("daily", 1)),
        };
        dailySub = TileTabs("dailytabs", sub, dailySub);
        UiKit.Line();

        using var child = ImRaii.Child("##dailylist", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        if (low)
        {
            DailyStatus();
            ImGui.Spacing();
        }

        if (dailySub == 0)
            DrawDailyTasks(dailies);
        else
            DrawStampShop();
    }

    /// <summary>Sellos kupo y cuánto falta para el reinicio.</summary>
    private void DailyStatus()
    {
        var left = DailyCatalog.UntilReset(DateTime.UtcNow);
        var chips = new ChipRow();
        chips.Add(FontAwesomeIcon.Stamp, Vg.Col(255, 158, 190), Loc.T("daily.stamps", Sim.Profile.Stamps), StampColor);
        chips.Add(FontAwesomeIcon.HourglassHalf, Vg.Col(240, 200, 90), Loc.T("daily.reset_in", ResetText(left)), Gold);
        chips.Add(FontAwesomeIcon.Clock, Vg.Col(200, 190, 175), Loc.T("daily.reset_at", (DateTime.UtcNow + left).ToLocalTime().ToString("HH:mm")));
        Bars.Progress(1 - (float)(left.TotalHours / 24), new Vector2(ImGui.GetContentRegionAvail().X, 8 * S), Vg.Col(240, 200, 90), Loc.T("bar.day", (int)((1 - (left.TotalHours / 24)) * 100)));
    }

    private static readonly Vector4 StampColor = new(1f, 0.62f, 0.75f, 1);

    /// <summary>Icono del sello kupo (un sello de lacre con la carita de un moogle).</summary>
    private void StampIcon()
    {
        var h = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        ItemPainter.KupoStamp(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(h / 2), h / 28f), Time);
        ImGui.Dummy(new Vector2(h, h));
    }

    /// <summary>Las tareas de hoy, el premio por hacerlas todas y las nueces de cada contenido, todo en tarjetas.</summary>
    private void DrawDailyTasks(DailySim dailies)
    {
        var tasks = dailies.Data.Tasks.Select(DailyCatalog.Get).OfType<DailyTaskDef>().ToList();
        var ready = tasks.Count(t => dailies.Done(t));
        if (Fold("daily.tasks", Loc.T("daily.today"), FontAwesomeIcon.CheckSquare, Loc.T("daily.count", ready, tasks.Count)))
        {
            using (var grid = Cards("##dailytasks", 285))
            {
                if (grid.Open)
                {
                    foreach (var task in tasks)
                        TaskCard(grid, dailies, task);
                }
            }

            DailyBonusCard(dailies, ready, tasks.Count);
        }

        if (!Fold("daily.duties", Loc.T("daily.duty_title"), FontAwesomeIcon.Dungeon))
            return;
        using var duties = Cards("##duties", 230);
        if (!duties.Open)
            return;
        foreach (var kind in DutyKinds)
            DutyCard(duties, kind, dailies.Data.DutiesToday.Contains(kind));
    }

    private static readonly DutyKind[] DutyKinds = { DutyKind.Guildhest, DutyKind.Dungeon, DutyKind.DeepDungeon, DutyKind.Trial, DutyKind.TrialExtreme, DutyKind.Raid, DutyKind.Savage, DutyKind.Ultimate };

    /// <summary>Una tarea: su dibujo, cuánto lleva, qué da y el botón de recoger.</summary>
    private void TaskCard(CardGrid grid, DailySim dailies, DailyTaskDef task)
    {
        using var pid = ImRaii.PushId(task.Id);
        var progress = dailies.Progress(task);
        var claimed = dailies.Data.Claimed.Contains(task.Id);
        var done = dailies.Done(task);
        var claim = Loc.T("daily.claim");
        using var card = grid.Next(done && !claimed);
        card.Body(
            52 * S,
            SideWidth(claim),
            () => DailyIcon(52 * S, claimed, v => DailyPainter.Task(v, task.Id, Time)),
            () =>
            {
                ImGui.TextColored(claimed ? Dim : new Vector4(1f, 0.96f, 0.88f, 1), Loc.T("daily.task." + task.Id, task.Goal));
                Bars.Progress((float)(progress / task.Goal), new Vector2(ImGui.GetContentRegionAvail().X, 14 * S), done ? Vg.Col(120, 200, 120) : Vg.Col(240, 150, 190), $"{Math.Floor(progress)}/{task.Goal}");
                PrizeLine(task.Nuts, task.Stamps);
                if (claimed)
                {
                    ImGui.SameLine(0, 12 * S);
                    ImGui.TextColored(Good, Loc.T("daily.claimed"));
                }
            },
            claimed || !done ? null : () =>
            {
                if (SideButton(claim, gold: true) && dailies.Claim(task.Id))
                    Service.Sounds.Play(Game.SoundCue.Coin);
            });
    }

    /// <summary>El premio extra por hacerlas todas, con su cofre: se abre al conseguirlo.</summary>
    private void DailyBonusCard(DailySim dailies, int ready, int total)
    {
        var got = dailies.Data.BonusClaimed;
        using var grid = Cards("##dailybonus", 4000);
        if (!grid.Open)
            return;
        using var card = grid.Next(got);
        card.Body(
            60 * S,
            0,
            () => DailyIcon(60 * S, got, v => DailyPainter.Chest(v, got, Time)),
            () =>
            {
                ImGui.TextColored(Gold, Loc.T("daily.bonus_title"));
                ImGui.TextColored(got ? Good : Dim, Loc.T(got ? "daily.bonus_done" : "daily.bonus", DailyCatalog.BonusNuts, DailyCatalog.BonusStamps));
                Bars.Progress(got ? 1 : ready / (float)Math.Max(1, total), new Vector2(ImGui.GetContentRegionAvail().X, 14 * S), Vg.Col(240, 200, 90), $"{(got ? total : ready)}/{total}");
                PrizeLine(DailyCatalog.BonusNuts, DailyCatalog.BonusStamps);
            });
    }

    /// <summary>Un tipo de contenido: lo que paga cada vez y si queda el doble de hoy.</summary>
    private void DutyCard(CardGrid grid, DutyKind kind, bool used)
    {
        var nuts = DailyCatalog.DutyNuts(kind);
        using var card = grid.Next();
        card.Body(
            44 * S,
            0,
            () => DailyIcon(44 * S, used, v => DailyPainter.Duty(v, kind, Time)),
            () =>
            {
                ImGui.TextUnformatted(Loc.T("duty." + kind));
                PrizeLine(nuts, 0);
                ImGui.TextColored(used ? Dim : Good, Loc.T(used ? "daily.double_used" : "daily.double_ready", nuts * 2));
            });
    }

    /// <summary>Recuadro con un dibujo; con la marca verde en la esquina si ya está hecho.</summary>
    private static void DailyIcon(float size, bool done, Action<Vg> draw)
    {
        var pos = ItemFrame(size, done ? Good : null, false);
        var dl = ImGui.GetWindowDrawList();
        draw(new Vg(dl, pos + new Vector2(size / 2), size / 40));
        if (done)
            DailyPainter.Check(new Vg(dl, pos + new Vector2(size - (6 * S)), S));
    }

    /// <summary>Lo que se gana: nueces y, si los hay, sellos.</summary>
    private void PrizeLine(int nuts, int stamps)
    {
        NutIcon();
        ImGui.SameLine(0, 4 * S);
        ImGui.TextColored(Gold, nuts.ToString());
        if (stamps == 0)
            return;
        ImGui.SameLine(0, 12 * S);
        StampIcon();
        ImGui.SameLine(0, 4 * S);
        ImGui.TextColored(StampColor, stamps.ToString());
    }

    private int bazaarKind;

    /// <summary>El Bazar Kupo: objetos especiales que solo se compran con sellos kupo.</summary>
    private void DrawStampShop()
    {
        var kinds = new[] { ItemKind.Furniture, ItemKind.GardenDecor, ItemKind.Food, ItemKind.Toy };
        var pills = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.Couch, Loc.T("bazaar.home")),
            (FontAwesomeIcon.Seedling, Loc.T("bazaar.garden")),
            (FontAwesomeIcon.Utensils, Loc.T("bazaar.food")),
            (FontAwesomeIcon.BowlingBall, Loc.T("bazaar.toys")),
            (FontAwesomeIcon.ShieldAlt, Loc.T("bazaar.adventure")),
            (FontAwesomeIcon.Fish, Loc.T("bazaar.tackle")),
            (FontAwesomeIcon.Feather, Loc.T("bazaar.paissa")),
        };
        bazaarKind = PillTabs("bazaartabs", pills, bazaarKind, tips: Hints("bazaar", pills.Length));
        if (bazaarKind == kinds.Length)
        {
            DrawKupoGearShop();
            return;
        }

        if (bazaarKind == kinds.Length + 1)
        {
            DrawKupoTackle();
            return;
        }

        if (bazaarKind == BazaarPaissa)
        {
            DrawPaissaShop();
            return;
        }

        var kind = kinds[Math.Clamp(bazaarKind, 0, kinds.Length - 1)];
        var items = Catalog.ById.Values.Where(i => i.Special && i.Kind == kind).OrderBy(i => i.StampPrice).ToList();

        var look = Service.Look();
        var (buy, buy5, see, tryIt) = (Loc.T("shop.buy"), Loc.T("shop.buy5"), Loc.T("bgprev.view"), Loc.T("garden.try"));
        var side = SideWidth(buy, buy5, see, kind == ItemKind.GardenDecor ? tryIt : see);
        if (items.Count == 0 || ItemGroups.Of(items[0]) == null)
        {
            Grid("##bazaar" + kind, items);
            return;
        }

        // Los muebles, en un apartado plegable por tipo, como en la Tienda.
        foreach (var group in ItemGroups.Order)
        {
            var list = items.Where(i => ItemGroups.Of(i) == group).ToList();
            if (list.Count > 0 && Fold("bazaar." + group, Loc.T("group." + group), GroupIcon(group), Loc.T("group.have", list.Count(i => Sim.Has(i.Id)), list.Count)))
                Grid("##bazaar" + group, list);
        }

        void Grid(string name, List<ItemDef> list)
        {
            using var grid = Cards(name, 330);
            if (!grid.Open)
                return;
            foreach (var item in list)
                Card(grid, item);
        }

        void Card(CardGrid grid, ItemDef item)
        {
            using var id = ImRaii.PushId("bz" + item.Id);
            var owned = item.Kind != ItemKind.Food && Sim.Has(item.Id);
            using var card = grid.Next();
            card.Body(
                48 * S,
                side,
                () => PreviewIconButton(item, 48 * S, look),
                () =>
                {
                    ImGui.TextUnformatted(Loc.T(item.NameKey));
                    ImGui.TextColored(Dim, Loc.T("bazaar.desc." + item.Id));
                    if (item.ShowsBonus)
                        ImGui.TextColored(BonusColor, BonusText(item));
                    if (item.Kind == ItemKind.Food)
                    {
                        ImGui.TextColored(Dim, FoodStats(item));
                        ImGui.TextColored(Dim, Loc.T("shop.pantry", Sim.PantryCount(item.Id)));
                    }
                    else if (item.Kind == ItemKind.Toy)
                    {
                        ImGui.TextColored(Dim, Loc.T("bazaar.toy_stats", item.Happy, item.Energy));
                    }

                    if (owned)
                        ImGui.TextColored(Good, Loc.T("shop.owned"));
                },
                () =>
                {
                    if (!owned)
                    {
                        SidePrice(StampIcon, item.StampPrice.ToString(), Sim.Profile.Stamps >= item.StampPrice ? StampColor : Bad);
                        if (SideButton(buy))
                            Show(Sim.BuySpecial(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
                        if (item.Kind == ItemKind.Food && SideButton(buy5))
                            Show(Sim.BuySpecial(item.Id, 5), Loc.T("shop.bought", Loc.T(item.NameKey)));
                    }

                    if (CanPreview(item))
                    {
                        if (SideButton(see))
                            PreviewItem(item.Id);
                    }
                    else if (item.Kind == ItemKind.GardenDecor && !owned && SideButton(tryIt))
                    {
                        gardenTry = item.Id;
                        OpenGarden(DecorSub);
                    }
                });
        }
    }

    /// <summary>Precio en sellos: icono y número (rojo si no te llega).</summary>
    private void StampPrice(int price)
    {
        StampIcon();
        ImGui.SameLine();
        ImGui.TextColored(Sim.Profile.Stamps >= price ? StampColor : Bad, price.ToString());
    }
}
