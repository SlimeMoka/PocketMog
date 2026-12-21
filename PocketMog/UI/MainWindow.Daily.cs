using System;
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
        DrawMessage();
        DrawItemPreview();
        var dailies = Sim.Dailies;
        dailies.EnsureToday(DateTime.UtcNow);

        // Sellos kupo y reinicio.
        StampIcon();
        ImGui.SameLine();
        ImGui.TextColored(StampColor, Loc.T("daily.stamps", Sim.Profile.Stamps));
        var left = DailyCatalog.UntilReset(DateTime.UtcNow);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Gold, FontAwesomeIcon.HourglassHalf.ToIconString());
        ImGui.SameLine();
        ImGui.TextColored(Gold, Loc.T("daily.reset_in", ResetText(left)));
        ImGui.TextColored(Dim, Loc.T("daily.reset_at", (DateTime.UtcNow + left).ToLocalTime().ToString("HH:mm")));
        Bars.Progress(1 - (float)(left.TotalHours / 24), new Vector2(ImGui.GetContentRegionAvail().X, 6 * S), Vg.Col(240, 200, 90), Loc.T("daily.reset_in", ResetText(left)));

        var sub = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.ListUl, Loc.T("daily.tab_tasks")),
            (FontAwesomeIcon.Stamp, Loc.T("daily.tab_shop")),
        };
        dailySub = PillTabs("dailytabs", sub, dailySub);
        ImGui.Separator();

        using var child = ImRaii.Child("##dailylist", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        if (dailySub == 0)
            DrawDailyTasks(dailies);
        else
            DrawStampShop();
    }

    private static readonly Vector4 StampColor = new(1f, 0.62f, 0.75f, 1);

    /// <summary>Icono del sello kupo (un pompón rojo en un sello).</summary>
    private void StampIcon()
    {
        var h = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        var c = pos + new Vector2(h / 2, h / 2);
        dl.AddCircleFilled(c, h * 0.48f, Vg.Col(245, 150, 180));
        dl.AddCircle(c, h * 0.48f, Vg.Col(170, 70, 110), 0, 1.2f * S);
        dl.AddCircleFilled(c, h * 0.2f, Vg.Col(230, 50, 70));
        ImGui.Dummy(new Vector2(h, h));
    }

    private void DrawDailyTasks(DailySim dailies)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("daily.intro", Sim.Pet.Name));
        ImGui.Spacing();

        foreach (var id in dailies.Data.Tasks)
        {
            if (DailyCatalog.Get(id) is not { } task)
                continue;
            using var pid = ImRaii.PushId(id);
            var progress = dailies.Progress(task);
            var claimed = dailies.Data.Claimed.Contains(id);
            var done = dailies.Done(task);

            using (ImRaii.PushFont(UiBuilder.IconFont))
                ImGui.TextColored(claimed ? Good : done ? Gold : Dim, (claimed ? FontAwesomeIcon.CheckCircle : done ? FontAwesomeIcon.Star : FontAwesomeIcon.Circle).ToIconString());
            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextUnformatted(Loc.T("daily.task." + id, task.Goal));
            Bars.Progress((float)(progress / task.Goal), new Vector2(200 * S, 10 * S), claimed ? Vg.Col(120, 200, 120) : Vg.Col(240, 150, 190), $"{Math.Floor(progress)}/{task.Goal}");
            ImGui.SameLine();
            NutIcon();
            ImGui.SameLine();
            ImGui.TextColored(Gold, task.Nuts.ToString());
            ImGui.SameLine();
            StampIcon();
            ImGui.SameLine();
            ImGui.TextColored(StampColor, task.Stamps.ToString());
            if (claimed)
            {
                ImGui.SameLine();
                ImGui.TextColored(Good, Loc.T("daily.claimed"));
            }
            else if (done)
            {
                ImGui.SameLine();
                if (SmallButton(Loc.T("daily.claim")) && dailies.Claim(id))
                    Service.Sounds.Play(Game.SoundCue.Coin);
            }

            ImGui.EndGroup();
            ImGui.Spacing();
        }

        ImGui.Separator();
        ImGui.TextColored(dailies.Data.BonusClaimed ? Good : Dim, Loc.T(dailies.Data.BonusClaimed ? "daily.bonus_done" : "daily.bonus", DailyCatalog.BonusNuts, DailyCatalog.BonusStamps));

        Section(Loc.T("daily.duty_title"), FontAwesomeIcon.Dungeon);
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("daily.duty_intro", DailyCatalog.QuestNuts));
        var kinds = new[] { DutyKind.Guildhest, DutyKind.Dungeon, DutyKind.DeepDungeon, DutyKind.Trial, DutyKind.TrialExtreme, DutyKind.Raid, DutyKind.Savage, DutyKind.Ultimate };
        // La columna de las nueces empieza tras el nombre más largo (en cualquier idioma).
        var nameCol = ImGui.GetCursorPosX() + kinds.Max(k => ImGui.CalcTextSize("  " + Loc.T("duty." + k)).X) + (12 * S);
        foreach (var kind in kinds)
        {
            var today = dailies.Data.DutiesToday.Contains(kind);
            ImGui.TextUnformatted("  " + Loc.T("duty." + kind));
            ImGui.SameLine(nameCol);
            NutIcon();
            ImGui.SameLine();
            ImGui.TextColored(Gold, DailyCatalog.DutyNuts(kind).ToString());
            ImGui.SameLine();
            var status = Loc.T(today ? "daily.double_used" : "daily.double_ready", DailyCatalog.DutyNuts(kind) * 2);
            // Si no cabe al lado, va debajo, alineado con la columna de las nueces.
            if (ImGui.GetContentRegionAvail().X < ImGui.CalcTextSize(status).X)
            {
                ImGui.NewLine();
                ImGui.SetCursorPosX(nameCol);
            }

            ImGui.TextColored(today ? Dim : Good, status);
        }
    }

    private int bazaarKind;

    /// <summary>El Bazar Kupo: objetos especiales que solo se compran con sellos kupo.</summary>
    private void DrawStampShop()
    {
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("daily.shop_intro"));
        ImGui.Spacing();

        var kinds = new[] { ItemKind.Furniture, ItemKind.GardenDecor, ItemKind.Food, ItemKind.Toy };
        var pills = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.Couch, Loc.T("bazaar.home")),
            (FontAwesomeIcon.Seedling, Loc.T("bazaar.garden")),
            (FontAwesomeIcon.Utensils, Loc.T("bazaar.food")),
            (FontAwesomeIcon.BowlingBall, Loc.T("bazaar.toys")),
            (FontAwesomeIcon.ShieldAlt, Loc.T("bazaar.adventure")),
        };
        bazaarKind = PillTabs("bazaartabs", pills, bazaarKind);
        if (bazaarKind == kinds.Length)
        {
            DrawKupoGearShop();
            return;
        }

        var kind = kinds[Math.Clamp(bazaarKind, 0, kinds.Length - 1)];
        var items = Catalog.ById.Values.Where(i => i.Special && i.Kind == kind).OrderBy(i => i.StampPrice).ToList();

        var look = Service.Look();
        foreach (var item in items)
        {
            using var id = ImRaii.PushId("bz" + item.Id);
            var owned = item.Kind != ItemKind.Food && Sim.Has(item.Id);
            PreviewIconButton(item, 48 * S, look);
            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextUnformatted(Loc.T(item.NameKey));
            if (CanPreview(item))
            {
                ImGui.SameLine();
                if (SmallButton(Loc.T("bgprev.view")))
                    PreviewItem(item.Id);
            }
            else if (item.Kind == ItemKind.GardenDecor && !owned)
            {
                ImGui.SameLine();
                if (SmallButton(Loc.T("garden.try")))
                {
                    gardenTry = item.Id;
                    gardenSub = 3;
                    tab = GardenTab;
                }
            }

            ImGui.TextColored(Dim, Loc.T("bazaar.desc." + item.Id));
            if (item.ShowsBonus)
                ImGui.TextColored(BonusColor, BonusText(item));
            if (item.Kind == ItemKind.Food)
                ImGui.TextColored(Dim, FoodStats(item));
            else if (item.Kind == ItemKind.Toy)
                ImGui.TextColored(Dim, Loc.T("bazaar.toy_stats", item.Happy, item.Energy));

            if (owned)
            {
                ImGui.TextColored(Good, Loc.T("shop.owned"));
            }
            else
            {
                StampPrice(item.StampPrice);
                ImGui.SameLine();
                if (SmallButton(Loc.T("shop.buy")))
                    Show(Sim.BuySpecial(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
                if (item.Kind == ItemKind.Food)
                {
                    ImGui.SameLine();
                    if (SmallButton(Loc.T("shop.buy5")))
                        Show(Sim.BuySpecial(item.Id, 5), Loc.T("shop.bought", Loc.T(item.NameKey)));
                    ImGui.SameLine();
                    ImGui.TextColored(Dim, Loc.T("shop.pantry", Sim.PantryCount(item.Id)));
                }
            }

            ImGui.EndGroup();
            ImGui.Spacing();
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
