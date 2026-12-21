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

/// <summary>
/// Aventura > Torre: se sube piso a piso peleando al momento. Cada piso da nueces y cada 5 un cofre;
/// si cae pierde la mitad, si se retira se lo lleva todo. Hay récord y premios cada semana.
/// </summary>
public sealed partial class MainWindow
{
    private void AdventureTower()
    {
        var run = Adv.Data.Tower;
        using var wrap = ImRaii.TextWrapPos(0);
        ImGui.TextColored(Dim, Loc.T("tower.intro", TowerCatalog.RunsPerDay, (int)TowerCatalog.FloorEnergy));
        ImGui.TextColored(Gold, Loc.T("tower.records", Adv.TowerWeekBest, Adv.Data.TowerBest, Adv.TowerRunsLeft, TowerCatalog.RunsPerDay));
        ImGui.Spacing();

        var t = (float)Service.Now;
        if (run == null)
        {
            if (Adv.TowerLast is { } last)
            {
                ImGui.TextColored(last.Fell ? Bad : Good, Loc.T(last.Fell ? "tower.fell" : "tower.left", Sim.Pet.Name, last.Floor, last.Nuts));
                foreach (var tr in last.Treasures)
                {
                    if (AdventureCatalog.Treasure(tr) is { } def)
                        ImGui.TextColored(RarityColor(def.Rarity), "· " + Loc.T("adv.tr." + tr));
                }

                ImGui.Spacing();
            }

            var why = Adv.TowerCantClimb();
            var left = Adv.TowerRunsLeft;
            using (ImRaii.Disabled(why != null || left <= 0))
            {
                if (IconButton(FontAwesomeIcon.Dungeon, Loc.T("tower.start")))
                    Adv.TowerStart();
            }

            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) && (why != null || left <= 0))
                WrapTip(left <= 0 ? Loc.T("tower.no_runs", Hours((float)DailyCatalog.UntilReset(DateTime.UtcNow).TotalHours)) : Loc.T(why!, Sim.Pet.Name));
        }
        else
        {
            TowerFloorCard(run, t);
        }

        // Premios de la semana.
        Section(Loc.T("tower.weekly", Hours((float)(DateTime.ParseExact(TowerCatalog.WeekOf(DateTime.UtcNow), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).AddDays(7).AddHours(15) - DateTime.UtcNow).TotalHours)), FontAwesomeIcon.Trophy);
        foreach (var (floor, nuts, stamps) in TowerCatalog.Weekly)
        {
            using var pid = ImRaii.PushId(floor);
            var claimed = Adv.Data.TowerWeekClaimed?.Contains(floor) ?? false;
            var reached = Adv.TowerWeekBest >= floor;
            ImGui.TextColored(claimed ? Dim : reached ? Good : new Vector4(0.9f, 0.9f, 0.92f, 1), Loc.T("tower.week_row", floor, nuts, stamps));
            if (claimed)
            {
                ImGui.SameLine();
                ImGui.TextColored(Dim, Loc.T("tower.claimed"));
            }
            else if (reached)
            {
                ImGui.SameLine();
                if (SmallButton(Loc.T("tower.claim")) && Adv.ClaimTowerWeek(floor))
                {
                    message = Loc.T("tower.claim_done", nuts, stamps);
                    messageUntil = DateTime.UtcNow.AddSeconds(4);
                    Service.Sounds.Play(Game.SoundCue.Coin);
                }
            }
        }
    }

    /// <summary>El piso que toca: el enemigo, su nivel, la probabilidad y los botones de pelear y retirarse.</summary>
    private void TowerFloorCard(TowerRun run, float t)
    {
        var floor = run.Floor;
        var place = TowerCatalog.PlaceOf(floor);
        var chance = Adv.TowerChance(floor);
        var dl = ImGui.GetWindowDrawList();
        var box = new Vector2(Math.Min(ImGui.GetContentRegionAvail().X, 320 * S), 110 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(box);
        dl.AddRectFilled(pos, pos + box, Vg.Col(60, 50, 75, 230), 8 * S);
        // Ladrillos de la torre.
        for (var y = 0; y < 5; y++)
        {
            for (var x = 0; x < 8; x++)
            {
                var bx = pos.X + (((x + ((y % 2) * 0.5f)) / 8f) * box.X);
                var by = pos.Y + (y * box.Y / 5f);
                dl.AddRect(new Vector2(bx, by), new Vector2(bx + (box.X / 8f), by + (box.Y / 5f)), Vg.Col(255, 255, 255, 18));
            }
        }

        dl.AddRectFilled(pos + new Vector2(0, box.Y - (14 * S)), pos + box, Vg.Col(90, 75, 100), 8 * S, ImDrawFlags.RoundCornersBottom);
        dl.PushClipRect(pos, pos + box, true);
        AdventurePainter.Enemy(new Vg(dl, pos + new Vector2(box.X * 0.72f, box.Y - (14 * S)), 1.2f * S), place.Enemies[floor % place.Enemies.Length], t);
        dl.PopClipRect();
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 1.4f, pos + new Vector2(12 * S, 10 * S), Vg.Col(255, 220, 120), Loc.T("tower.floor", floor));

        ImGui.TextUnformatted(Loc.T("tower.floor_info", TowerCatalog.LevelOf(floor), Loc.T("adv.place." + place.Id), (int)MathF.Round(chance * 100)));
        if (run.Last == "win" && run.LastEnemy != null)
            ImGui.TextColored(Good, Loc.T("tower.beat", Loc.T("adv.enemy." + run.LastEnemy), floor - 1));
        ImGui.TextColored(Gold, Loc.T("tower.carry", run.Nuts, run.Treasures.Count));
        if (TowerCatalog.Chest(floor))
            ImGui.TextColored(new Vector4(0.6f, 0.75f, 1f, 1), Loc.T("tower.chest_here"));

        var why = Adv.TowerCantClimb();
        using (ImRaii.Disabled(why != null))
        {
            if (IconButton(FontAwesomeIcon.FistRaised, Loc.T("tower.fight", TowerCatalog.NutsFor(floor))))
            {
                var won = Adv.TowerFight();
                Service.Sounds.Play(won ? Game.SoundCue.Coin : Game.SoundCue.Click);
            }
        }

        if (why != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            WrapTip(Loc.T(why, Sim.Pet.Name));
        ImGui.SameLine();
        if (IconButton(FontAwesomeIcon.DoorOpen, Loc.T("tower.leave")))
        {
            Adv.TowerLeave();
            Service.Sounds.Play(Game.SoundCue.Celebrate);
        }

        if (ImGui.IsItemHovered())
            WrapTip(Loc.T("tower.leave_tip", run.Nuts, run.Nuts / 2));
    }
}
