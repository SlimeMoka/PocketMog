using System.Collections.Generic;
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

/// <summary>La pestaña Aventura: salir de viaje, ver cómo va, la ficha del moogle y su bolsa.</summary>
public sealed partial class MainWindow
{
    private const int AdventureTab = 4;

    private static readonly Vector4 RareColor = new(0.45f, 0.7f, 1f, 1f);
    private static readonly Vector4 EpicColor = new(0.8f, 0.55f, 1f, 1f);

    private int advSub;
    private string advPlace = "meadow";
    private int advHours = 1;

    /// <summary>Pieza de la Bolsa sobre la que está el ratón: el moogle de la vista previa se la prueba.</summary>
    private GearItem? gearTry;
    private GearItem? gearTryNext;

    /// <summary>Se ha pulsado «Hacerle volver» y falta confirmarlo.</summary>
    private bool recallAsk;

    private AdventureSim Adv => Sim.Adventure;

    private static Vector4 RarityColor(Rarity r) => r switch { Rarity.Epic => EpicColor, Rarity.Rare => RareColor, _ => new Vector4(0.92f, 0.92f, 0.92f, 1) };

    private static Vector4 GearColor(GearItem g) => g.Kupo != null ? KupoColor : RarityColor(g.Rarity);

    private static FontAwesomeIcon RoleIcon(Role r) => r switch
    {
        Role.Tank => FontAwesomeIcon.ShieldAlt,
        Role.Healer => FontAwesomeIcon.HandHoldingHeart,
        Role.Melee => FontAwesomeIcon.FistRaised,
        Role.Ranged => FontAwesomeIcon.Crosshairs,
        _ => FontAwesomeIcon.HatWizard,
    };

    private void DrawAdventure()
    {
        Adv.EnsureStarter();
        DrawMessage();
        if (Adv.HasNews && Adv.Data.Last is { } last)
            AdventureResultBox(last);

        var sub = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.Compass, Loc.T(Adv.Away ? "adv.sub_trip" : "adv.sub_go")),
            (FontAwesomeIcon.IdCard, Loc.T("adv.sub_sheet")),
            (FontAwesomeIcon.ProjectDiagram, Loc.T("adv.sub_skills")),
            (FontAwesomeIcon.Briefcase, Loc.T("adv.sub_bag")),
            (FontAwesomeIcon.Paw, Loc.T(Adv.AnyBestiaryToClaim ? "adv.sub_bestiary_new" : "adv.sub_bestiary")),
            (FontAwesomeIcon.Dungeon, Loc.T(Adv.Data.Tower != null ? "tower.sub_on" : "tower.sub")),
            (FontAwesomeIcon.History, Loc.T("adv.sub_history")),
        };
        advSub = PillTabs("advtabs", sub, advSub);
        ImGui.Spacing();
        switch (advSub)
        {
            case 0:
                if (Adv.Away)
                    AdventureProgress();
                else
                    AdventureDeparture();
                break;
            case 1:
                AdventureSheet();
                break;
            case 2:
                AdventureSkills();
                break;
            case 3:
                AdventureBag();
                break;
            case 4:
                AdventureBestiary();
                break;
            case 5:
                AdventureTower();
                break;
            default:
                AdventureHistory();
                break;
        }
    }

    /// <summary>Aviso en Cuidar mientras está de aventura: dónde está, cuánto le falta y un botón para ir a verlo.</summary>
    private void AwayBanner()
    {
        if (Adv.Data.Active is not { } a)
            return;
        var left = Math.Max(0, (a.EndUtc - Sim.Now).TotalHours);
        var wrapIn1W = ImGui.GetContentRegionAvail().X - (2 * ImGui.GetStyle().WindowPadding.X);
        using (ImRaii.PushColor(ImGuiCol.ChildBg, new Vector4(0.16f, 0.2f, 0.32f, 0.9f)))
        using (var box = ImRaii.Child("##awaybanner", Vector2.Zero, true, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar))
        {
            using var wrapIn1 = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + wrapIn1W);
            if (!box)
                return;
            ImGui.TextColored(Gold, Loc.T("adv.away_at", Sim.Pet.Name, Loc.T("adv.place." + a.Place), Loc.T("adv.role." + a.Role)));
            ImGui.TextColored(Dim, Loc.T("adv.banner", GardenView.GardenTime(left)));
            if (Adv.OpenQuestion != null)
                ImGui.TextColored(new Vector4(1f, 0.85f, 0.35f, 1), Loc.T("adv.banner_ask", Sim.Pet.Name));
            if (IconButton(FontAwesomeIcon.Compass, Loc.T("adv.banner_go")))
            {
                tab = AdventureTab;
                advSub = 0;
            }
        }

        ImGui.Spacing();
    }

    // ---------------- Vuelta ----------------

    private void AdventureResultBox(AdventureResult r)
    {
        var wrapIn2W = ImGui.GetContentRegionAvail().X - (2 * ImGui.GetStyle().WindowPadding.X);
        using (ImRaii.PushColor(ImGuiCol.ChildBg, new Vector4(0.2f, 0.17f, 0.26f, 0.9f)))
        using (var box = ImRaii.Child("##advresult", new Vector2(0, 0), true, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar))
        {
            using var wrapIn2 = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + wrapIn2W);
            if (box)
            {
                var col = r.Outcome switch { AdvOutcome.Success => Good, AdvOutcome.Partial => Gold, AdvOutcome.Recalled => new Vector4(1f, 0.7f, 0.4f, 1), _ => Bad };
                ImGui.TextColored(col, Loc.T("adv.back_" + r.Outcome.ToString().ToLowerInvariant(), Sim.Pet.Name, Loc.T("adv.place." + r.Place)));
                ImGui.TextUnformatted(Loc.T("adv.back_stats", r.Wins, r.Losses, r.Xp, Loc.T("adv.role." + r.Role)));
                if (r.Love >= 0.5f)
                    ImGui.TextColored(new Vector4(1f, 0.6f, 0.75f, 1), Loc.T("adv.back_love", Sim.Pet.Name, (int)MathF.Round(r.Love)));
                if (r.Injured > 0)
                    ImGui.TextColored(new Vector4(1f, 0.55f, 0.45f, 1), Loc.T("adv.back_injured", Sim.Pet.Name, Loc.T("adv.injury." + Adv.Data.Injury)));
                if (r.LevelsGained > 0)
                    ImGui.TextColored(Gold, Loc.T("adv.back_level", Loc.T("adv.role." + r.Role), Adv.Level(r.Role)));
                ResultLoot(r, true);

                ImGui.TextColored(Dim, Loc.T("adv.back_tired"));
                if (ImGui.Button(Loc.T("adv.back_ok")))
                    Adv.MarkSeen();
                if (r.Loot.Count > 0 || r.Treasures.Count > 0 || r.Seeds.Count > 0 || r.Furniture != null)
                {
                    ImGui.SameLine();
                    if (IconButton(FontAwesomeIcon.Briefcase, Loc.T("adv.back_bag")))
                    {
                        Adv.MarkSeen();
                        advSub = 3;
                    }
                }
            }
        }

        ImGui.Spacing();
    }

    /// <summary>Lo que trajo: objeto del Paissa, equipo (y lo que no cupo), mueble o árbol, semillas y tesoros.</summary>
    private void ResultLoot(AdventureResult r, bool justBack)
    {
        if (r.Loot.Count == 0 && r.Treasures.Count == 0 && r.Seeds.Count == 0 && r.Furniture == null && r.Paissa == null && r.GearLeft == 0)
            ImGui.TextColored(Dim, Loc.T(justBack ? "adv.back_empty" : "adv.hist_empty_loot"));
        if (r.Paissa != null)
        {
            // Uno de los cinco objetos del mayordomo Paissa: se celebra aparte.
            ImGui.TextColored(Gold, $"* {Loc.T("pp." + r.Paissa)} ({Loc.T("adv.paissa_word")})");
            if (justBack && !Garden.Data.Butler)
                ImGui.TextColored(Dim, Loc.T("adv.paissa_count", Adv.Data.PaissaParts.Count, AdventureCatalog.PaissaParts.Length));
        }

        foreach (var g in r.Loot)
            ImGui.TextColored(GearColor(g), "· " + GearName(g));
        if (r.GearLeft > 0)
            ImGui.TextColored(Bad, Loc.T("adv.gear_left", r.GearLeft));
        if (r.Furniture != null)
            ImGui.TextColored(EpicColor, $"· {Loc.T("item." + r.Furniture)} ({Loc.T(r.Furniture.StartsWith("tree_", StringComparison.Ordinal) ? "adv.tree_word" : "adv.furn_word")})");
        foreach (var sd in r.Seeds)
            ImGui.TextColored(EpicColor, $"· {Loc.T("crop." + sd)} ({Loc.T("adv.seed_word")})");
        foreach (var grp in r.Treasures.GroupBy(x => x))
        {
            if (AdventureCatalog.Treasure(grp.Key) is { } t)
                ImGui.TextColored(RarityColor(t.Rarity), $"· {Loc.T("adv.tr." + t.Id)}" + (grp.Count() > 1 ? $" x{grp.Count()}" : string.Empty));
        }
    }

    // ---------------- Historial ----------------

    /// <summary>Las últimas aventuras (como mucho 5): dónde, con qué rol, cómo fue, cuándo volvió, qué consiguió y qué trajo.</summary>
    private void AdventureHistory()
    {
        // Las partidas de antes del historial tienen al menos la última aventura.
        var list = Adv.Data.History is { Count: > 0 } h ? h : Adv.Data.Last is { } last ? new List<AdventureResult> { last } : new List<AdventureResult>();
        using var wrap = ImRaii.TextWrapPos(0);
        if (list.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("adv.hist_none"));
            return;
        }

        ImGui.TextColored(Dim, Loc.T("adv.hist_intro", AdventureCatalog.HistorySize));
        ImGui.Spacing();
        for (var i = 0; i < list.Count; i++)
        {
            var r = list[i];
            using var id = ImRaii.PushId(i);
            if (i > 0)
            {
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            var col = r.Outcome switch { AdvOutcome.Success => Good, AdvOutcome.Partial => Gold, AdvOutcome.Recalled => new Vector4(1f, 0.7f, 0.4f, 1), _ => Bad };
            ImGui.TextColored(Gold, $"{i + 1}. {Loc.T("adv.place." + r.Place)}");
            ImGui.TextColored(col, Loc.T("adv.hist_" + r.Outcome.ToString().ToLowerInvariant()) + " · " + Loc.T("adv.role." + r.Role));
            var when = r.BackUtc is { } back ? back.ToLocalTime().ToString("dd/MM HH:mm", System.Globalization.CultureInfo.InvariantCulture) : null;
            ImGui.TextColored(Dim, when != null ? Loc.T("adv.hist_when", when, GardenView.GardenTime(r.Hours)) : Loc.T("adv.hist_long", GardenView.GardenTime(r.Hours)));
            ImGui.TextUnformatted(Loc.T("adv.back_stats", r.Wins, r.Losses, r.Xp, Loc.T("adv.role." + r.Role)));
            if (r.LevelsGained > 0)
                ImGui.TextColored(Gold, Loc.T("adv.hist_levels", Loc.T("adv.role." + r.Role), r.LevelsGained));
            if (r.Love >= 0.5f)
                ImGui.TextColored(new Vector4(1f, 0.6f, 0.75f, 1), Loc.T("adv.hist_love", (int)MathF.Round(r.Love)));
            if (r.Injured > 0)
                ImGui.TextColored(new Vector4(1f, 0.55f, 0.45f, 1), Loc.T("adv.hist_injured", Sim.Pet.Name));
            ResultLoot(r, false);
        }
    }

    // ---------------- Salida ----------------

    private void AdventureDeparture()
    {
        var why = Adv.CantGo();
        Section(Loc.T("adv.where"), FontAwesomeIcon.MapMarkedAlt);
        var level = Adv.Level();

        // 26 sitios: van en una lista con barra, ordenados por nivel. Al abrirla se ve el elegido.
        var wrapIn3W = ImGui.GetContentRegionAvail().X - (2 * ImGui.GetStyle().WindowPadding.X) - ImGui.GetStyle().ScrollbarSize;
        using (var list = ImRaii.Child("##advplaces", new Vector2(0, ImGui.GetFrameHeightWithSpacing() * 7.5f), true))
        {
            using var wrapIn3 = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + wrapIn3W);
            if (list)
            {
                foreach (var place in AdventureCatalog.Places.OrderBy(p => p.Level))
                {
                    var ratio = Adv.Ratio(place);
                    var hint = ratio >= 1.25f ? ("adv.easy", Good) : ratio >= 0.95f ? ("adv.fair", Gold) : ratio >= 0.75f ? ("adv.hard", new Vector4(1f, 0.7f, 0.4f, 1)) : ("adv.deadly", Bad);
                    if (ImGui.RadioButton($"{Loc.T("adv.place." + place.Id)}##pl{place.Id}", advPlace == place.Id))
                        advPlace = place.Id;
                    if (advPlace == place.Id && ImGui.IsWindowAppearing())
                        ImGui.SetScrollHereY(0.3f);
                    InlineText(Dim, Loc.T("adv.rec_level", place.Level));
                    InlineText(hint.Item2, Loc.T(hint.Item1));
                    if (ImGui.IsItemHovered())
                        UiKit.WrapTip(Loc.T("adv.win_tip", (int)(Adv.WinChance(place) * 100)));
                }
            }
        }

        if (AdventureCatalog.Place(advPlace) is { } chosen)
        {
            ImGui.Spacing();
            ImGui.TextWrapped(Loc.T("adv.desc." + chosen.Id));
            ImGui.TextColored(Dim, Loc.T("adv.creatures", string.Join(", ", chosen.Enemies.Select(e => Loc.T("adv.enemy." + e)))));
            var treasures = AdventureCatalog.Treasures.Where(t => t.Place == chosen.Id).ToList();
            ImGui.TextColored(Dim, Loc.T("adv.loot_here"));
            foreach (var t in treasures)
            {
                InlineText(RarityColor(t.Rarity), Loc.T("adv.tr." + t.Id));
            }

            if (level > chosen.Level + 10)
                ImGui.TextColored(Gold, Loc.T("adv.too_easy"));
        }

        ImGui.Spacing();
        Section(Loc.T("adv.how_long"), FontAwesomeIcon.Hourglass);
        for (var i = 0; i < AdventureCatalog.Durations.Length; i++)
        {
            if (i > 0)
                ImGui.SameLine();
            if (ImGui.RadioButton($"{GardenView.GardenTime(AdventureCatalog.Durations[i])}##dur{i}", advHours == i))
                advHours = i;
        }

        ImGui.TextColored(Dim, Loc.T("adv.cost_hint"));
        ImGui.Spacing();
        using (ImRaii.Disabled(why != null))
        {
            if (IconButton(FontAwesomeIcon.Walking, Loc.T("adv.go", Loc.T("adv.role." + Adv.Data.Role))))
            {
                if (Adv.Start(advPlace, AdventureCatalog.Durations[advHours]))
                {
                    plugin.Service.Speech.Say("adv_leave", Sim.Pet, plugin.Service.Now);
                    plugin.Service.Sounds.Play(Game.SoundCue.Play);
                }
            }
        }

        if (why != null)
            ImGui.TextColored(Bad, Loc.T(why, Sim.Pet.Name, (int)AdventureCatalog.MinNeed));
    }

    // ---------------- En viaje ----------------

    private void AdventureProgress()
    {
        if (Adv.Data.Active is not { } a)
            return;
        var total = Math.Max(0.01, (a.EndUtc - a.StartUtc).TotalHours);
        var left = Math.Max(0, (a.EndUtc - Sim.Now).TotalHours);
        ImGui.TextColored(Gold, Loc.T("adv.away_at", Sim.Pet.Name, Loc.T("adv.place." + a.Place), Loc.T("adv.role." + a.Role)));
        Bars.Progress((float)(1 - (left / total)), new Vector2(ImGui.GetContentRegionAvail().X, 14 * S), Vg.Col(120, 170, 240), Loc.T("adv.left", GardenView.GardenTime(left)));
        ImGui.TextColored(Dim, Loc.T("adv.away_hint"));
        QuestionBox();
        RecallButton();

        ImGui.Spacing();
        Section(Loc.T("adv.log"), FontAwesomeIcon.Scroll);
        var events = Adv.SoFar.Reverse().ToList();
        if (events.Count == 0)
            ImGui.TextColored(Dim, Loc.T("adv.log_empty"));
        foreach (var e in events)
        {
            var when = GardenView.GardenTime(e.At);
            var (text, col) = e.Kind switch
            {
                AdvEventKind.Win => (Loc.T("adv.ev_win", Loc.T("adv.enemy." + e.Enemy)), Good),
                AdvEventKind.Lose => (Loc.T("adv.ev_lose", Loc.T("adv.enemy." + e.Enemy)), Bad),
                AdvEventKind.Find => (Loc.T("adv.ev_find"), Gold),
                AdvEventKind.Rest => (Loc.T("adv.ev_rest"), Dim),
                AdvEventKind.Retreat => (Loc.T("adv.ev_retreat"), Bad),
                AdvEventKind.Choice => ChoiceLine(e),
                _ => (Loc.T("adv.ev_walk"), Dim),
            };
            ImGui.TextColored(Dim, when);
            InlineText(col, text);
            if (e.Rescued)
            {
                InlineText(Gold, Loc.T("adv.ev_rescued"));
            }
            else if (e.Healed)
            {
                InlineText(Good, Loc.T("adv.ev_healed"));
            }

            if (e.Loot is { } g)
            {
                InlineText(GearColor(g), "» " + GearName(g));
            }
            else if (e.Treasure is { } tid && AdventureCatalog.Treasure(tid) is { } t)
            {
                InlineText(RarityColor(t.Rarity), "» " + Loc.T("adv.tr." + t.Id));
            }
            else if (e.Paissa is { } ppid)
            {
                InlineText(Gold, "» " + Loc.T("pp." + ppid) + " (" + Loc.T("adv.paissa_word") + ")");
            }
            else if (e.Furniture is { } fid)
            {
                InlineText(EpicColor, "» " + Loc.T("item." + fid) + " (" + Loc.T(fid.StartsWith("tree_", StringComparison.Ordinal) ? "adv.tree_word" : "adv.furn_word") + ")");
            }
            else if (e.Seed is { } sid)
            {
                InlineText(EpicColor, "» " + Loc.T("crop." + sid) + " (" + Loc.T("adv.seed_word") + ")");
            }
        }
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
        ImGui.Spacing();
        var wrapIn4W = ImGui.GetContentRegionAvail().X - (2 * ImGui.GetStyle().WindowPadding.X);
        using (ImRaii.PushColor(ImGuiCol.ChildBg, new Vector4(0.34f, 0.27f, 0.1f, 0.92f)))
        using (var box = ImRaii.Child("##advquestion", Vector2.Zero, true, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar))
        {
            using var wrapIn4 = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + wrapIn4W);
            if (!box)
                return;
            ImGui.TextColored(Gold, Loc.T("adv.q_title", Sim.Pet.Name));
            ImGui.TextWrapped(Loc.T("adv.q." + q.Id));
            ImGui.Spacing();
            var width = ImGui.GetContentRegionAvail().X;
            using (ImRaii.Disabled(!armed))
            {
                for (var i = 0; i < def.Options.Length; i++)
                {
                    if (ImGui.Button($"{Loc.T($"adv.q.{q.Id}.{i}")}##qopt{i}", new Vector2(width, 0)) && armed)
                        Service.AnswerQuestion(i);
                }
            }

            ImGui.TextColored(Dim, Loc.T("adv.q_left", Sim.Pet.Name, GardenView.GardenTime(Adv.QuestionLeft(q))));
        }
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

    /// <summary>En la Bolsa: semillas raras de aventura, para venderlas (son caras) o plantarlas en el huerto.</summary>
    private void RareSeedsSection()
    {
        var rare = GardenCatalog.Crops.Where(c => c.Rare && Adv.SeedCount(c.Id) > 0).ToList();
        ImGui.Spacing();
        Section(Loc.T("adv.seeds"), FontAwesomeIcon.Seedling);
        if (rare.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("adv.no_seeds"));
            return;
        }

        ImGui.TextColored(Dim, Loc.T("adv.seeds_hint"));
        foreach (var c in rare)
        {
            ImGui.TextColored(EpicColor, $"{Loc.T(c.NameKey)} x{Adv.SeedCount(c.Id)}");
            if (ImGui.IsItemHovered() && c.Buff is { } b)
                UiKit.WrapTip(Loc.T("adv.seed_tip", EffectText(b, AdventureSim.CropBuffValue(b, CropQuality.Normal)), (int)AdventureSim.CropBuffHours, (int)c.GrowHours));
            ImGui.SameLine();
            if (SmallButton($"{Loc.T("adv.sell_one", c.SeedPrice)}##seed{c.Id}"))
                SoldMessage(Adv.SellSeed(c.Id));
        }
    }
    /// <summary>Hacerle volver antes de tiempo, con aviso de lo que cuesta.</summary>
    private void RecallButton()
    {
        ImGui.Spacing();
        if (!recallAsk)
        {
            if (IconButton(FontAwesomeIcon.Home, Loc.T("adv.recall")))
                recallAsk = true;
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("adv.recall_tip"));
            return;
        }

        var wrapIn5W = ImGui.GetContentRegionAvail().X - (2 * ImGui.GetStyle().WindowPadding.X);
        using (ImRaii.PushColor(ImGuiCol.ChildBg, new Vector4(0.3f, 0.16f, 0.12f, 0.85f)))
        using (var box = ImRaii.Child("##recallask", Vector2.Zero, true, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar))
        {
            using var wrapIn5 = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + wrapIn5W);
            if (!box)
                return;
            ImGui.TextColored(new Vector4(1f, 0.75f, 0.45f, 1), Loc.T("adv.recall_title", Sim.Pet.Name));
            ImGui.TextWrapped(Loc.T("adv.recall_warn", (int)AdventureCatalog.RecallTired, (int)AdventureCatalog.RecallSad));
            using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.6f, 0.3f, 0.2f, 1)))
            {
                if (ImGui.Button(Loc.T("adv.recall_yes")))
                {
                    recallAsk = false;
                    Adv.Recall();
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("adv.recall_no")))
                recallAsk = false;
        }
    }

    // ---------------- Ficha ----------------

    private void AdventureSheet()
    {
        Section(Loc.T("adv.roles"), FontAwesomeIcon.UserShield);
        RoleCards();
        if (Adv.Away)
            ImGui.TextColored(Dim, Loc.T("adv.role_locked"));

        if (Adv.FormBonus(Adv.Data.Role) > 0)
            ImGui.TextColored(BonusColor, Loc.T("adv.form_bonus", (int)(Adv.FormBonus(Adv.Data.Role) * 100), Loc.T("form." + Sim.Pet.Form)));
        else
            ImGui.TextColored(Dim, Loc.T("adv.form_hint"));

        ImGui.Spacing();
        Section(Loc.T("adv.stats"), FontAwesomeIcon.ChartBar);
        var s = Adv.Stats();
        ImGui.TextUnformatted(Loc.T("adv.stats_line", s.Atk, s.Mag, s.Def, s.Hp, s.Luck));
        ImGui.TextColored(Gold, Loc.T("adv.power", (int)s.Power));
        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("adv.power_tip"));

        // Especialización del rol actual y lo que le da.
        if (SkillCatalog.Spec(Adv.Spec(Adv.Data.Role)) is { } sp)
        {
            ImGui.TextColored(new Vector4(0.75f, 0.63f, 1f, 1), Loc.T("adv.spec_line", Loc.T("adv.spec." + sp.Id)));
            InlineText(Dim, string.Join(" · ", sp.Passive.Select(p => EffectText(p.Item1, p.Item2))));
        }
        else if (Adv.Level() >= SkillCatalog.SpecLevel)
        {
            ImGui.TextColored(new Vector4(0.5f, 0.82f, 0.5f, 1), Loc.T("adv.spec_none"));
        }

        // Comida de aventura que sigue haciendo efecto.
        foreach (var b in Adv.ActiveBuffs)
        {
            ImGui.TextColored(new Vector4(1f, 0.75f, 0.45f, 1), Loc.T("adv.buff_line", BuffSource(b.Source), EffectText(b.Effect, b.Value), GardenView.GardenTime(Math.Max(0, (b.UntilUtc - Sim.Now).TotalHours))));
        }

        ImGui.Spacing();
        Section(Loc.T("adv.gear"), FontAwesomeIcon.Tshirt);
        GearPreview();
        // Las ranuras van al lado del moogle si caben; si la ventana es estrecha, debajo.
        if (ImGui.GetContentRegionAvail().X - ImGui.GetItemRectSize().X > 260 * S)
            ImGui.SameLine();
        ImGui.BeginGroup();
        var col0 = ImGui.GetCursorPosX();
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            ImGui.TextColored(Dim, Loc.T("adv.slot." + slot));
            ImGui.SameLine(col0 + (80 * S));
            if (Adv.Equipped(slot) is { } g)
            {
                ImGui.TextColored(GearColor(g), GearName(g));
                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(GearTip(g));
                ImGui.SameLine();
                using (ImRaii.Disabled(Adv.Away))
                {
                    if (SmallButton($"{Loc.T("adv.unequip")}##un{slot}"))
                        Adv.Unequip(slot);
                }

                // El aviso de rol, en su propia línea bajo el nombre.
                if (g.Role != null && g.Role != Adv.Data.Role)
                {
                    ImGui.SetCursorPosX(col0 + (80 * S));
                    ImGui.TextColored(Bad, Loc.T("adv.wrong_role"));
                }
            }
            else
            {
                ImGui.TextColored(Dim, Loc.T("adv.empty_slot"));
            }
        }

        ImGui.Spacing();
        ImGui.PushTextWrapPos(0);
        ImGui.TextColored(Dim, Loc.T("adv.gear_hint"));
        ImGui.PopTextWrapPos();
        ImGui.EndGroup();
        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("adv.record", Adv.Data.Count, Adv.Data.Successes));
    }

    private static uint RoleColor(Role r) => r switch
    {
        Role.Tank => Vg.Col(110, 160, 240),
        Role.Healer => Vg.Col(120, 220, 150),
        Role.Melee => Vg.Col(240, 120, 110),
        Role.Ranged => Vg.Col(240, 190, 90),
        _ => Vg.Col(190, 140, 250),
    };

    /// <summary>Las cinco tarjetas de rol: icono, nombre, nivel y experiencia. La elegida va resaltada; pulsar una la elige.</summary>
    private void RoleCards()
    {
        var roles = Enum.GetValues<Role>();
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 6 * S;
        var perRow = avail >= 5 * 96 * S ? 5 : 3;
        var w = (avail - (gap * (perRow - 1))) / perRow;
        var h = 108 * S;
        var dl = ImGui.GetWindowDrawList();
        var font = ImGui.GetFont();
        var fs = ImGui.GetFontSize();
        var round = 8 * S;

        for (var i = 0; i < roles.Length; i++)
        {
            var role = roles[i];
            if (i % perRow != 0)
                ImGui.SameLine(0, gap);
            var pos = ImGui.GetCursorScreenPos();
            var clicked = ImGui.InvisibleButton($"##rolecard{role}", new Vector2(w, h));
            var hovered = ImGui.IsItemHovered();
            var selected = Adv.Data.Role == role;
            var col = RoleColor(role);
            var max = pos + new Vector2(w, h);

            // Fondo y borde.
            var bg = selected ? Vg.WithAlpha(col, 0.22f) : hovered && !Adv.Away ? Vg.Col(255, 255, 255, 26) : Vg.Col(255, 255, 255, 12);
            dl.AddRectFilled(pos, max, bg, round);
            dl.AddRect(pos, max, selected ? col : Vg.Col(255, 255, 255, 30), round, ImDrawFlags.None, selected ? 2 * S : 1);

            // Icono.
            string glyph;
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                glyph = RoleIcon(role).ToIconString();
                var gs = ImGui.CalcTextSize(glyph) * 1.3f;
                dl.AddText(UiBuilder.IconFont, ImGui.GetFontSize() * 1.3f, new Vector2(pos.X + ((w - gs.X) / 2), pos.Y + (8 * S)), col, glyph);
            }

            // Nombre (más pequeño si no cabe).
            var name = Loc.T("adv.role." + role);
            var nfs = fs;
            var ns = ImGui.CalcTextSize(name);
            if (ns.X > w - (10 * S))
            {
                nfs = fs * (w - (10 * S)) / ns.X;
                ns *= nfs / fs;
            }

            var y = pos.Y + (36 * S);
            dl.AddText(font, nfs, new Vector2(pos.X + ((w - ns.X) / 2), y + ((fs - ns.Y) / 2)), selected ? Vg.Col(255, 255, 255) : Vg.Col(225, 225, 230), name);

            // Nivel y barra de experiencia.
            var lv = Adv.Level(role);
            var xp = Adv.Data.Xp.GetValueOrDefault(role);
            var from = AdventureCatalog.XpFor(lv);
            var to = AdventureCatalog.XpFor(lv + 1);
            var frac = lv >= AdventureCatalog.MaxLevel ? 1 : Math.Clamp((float)(xp - from) / Math.Max(1, to - from), 0, 1);
            var level = Loc.T("adv.level", lv);
            var lfs = fs * 0.9f;
            var ls = ImGui.CalcTextSize(level) * 0.9f;
            dl.AddText(font, lfs, new Vector2(pos.X + ((w - ls.X) / 2), y + fs + (3 * S)), Vg.Col(246, 210, 110), level);

            // Especialización (o aviso de que ya puede elegir una).
            var spec = Adv.Spec(role);
            var specText = spec != null ? Loc.T("adv.spec." + spec) : lv >= SkillCatalog.SpecLevel ? Loc.T("adv.spec_pick") : null;
            if (specText != null)
            {
                var sfs = fs * 0.85f;
                var ss = ImGui.CalcTextSize(specText) * 0.85f;
                if (ss.X > w - (8 * S))
                {
                    sfs *= (w - (8 * S)) / ss.X;
                    ss *= (w - (8 * S)) / ss.X;
                }

                dl.AddText(font, sfs, new Vector2(pos.X + ((w - ss.X) / 2), y + (fs * 2) + (6 * S)), spec != null ? Vg.Col(190, 160, 255) : Vg.Col(130, 210, 130), specText);
            }
            var bar0 = new Vector2(pos.X + (10 * S), max.Y - (12 * S));
            var bar1 = new Vector2(max.X - (10 * S), max.Y - (7 * S));
            dl.AddRectFilled(bar0, bar1, Vg.Col(20, 18, 25, 220), 3 * S);
            if (frac > 0)
                dl.AddRectFilled(bar0, new Vector2(bar0.X + ((bar1.X - bar0.X) * frac), bar1.Y), col, 3 * S);

            if (hovered)
            {
                UiKit.WrapTip($"{name} · {level}{(spec != null ? " · " + Loc.T("adv.spec." + spec) : string.Empty)}\n{Loc.T("adv.role_tip." + role)}\n{(lv >= AdventureCatalog.MaxLevel ? Loc.T("adv.xp_max") : Loc.T("adv.xp_tip", xp - from, to - from))}");
                if (!Adv.Away)
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            if (clicked && !Adv.Away)
                Adv.SetRole(role);
        }
    }

    /// <summary>El moogle con el equipo puesto, en un recuadro (así ves cómo le queda antes de salir).</summary>
    private void GearPreview(GearItem? tryOn = null)
    {
        var size = new Vector2(110 * S, 150 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        var max = pos + size;
        var col = RoleColor(Adv.Data.Role);
        dl.AddRectFilled(pos, max, Vg.WithAlpha(col, 0.12f), 8 * S);
        dl.AddRect(pos, max, Vg.WithAlpha(col, 0.6f), 8 * S);
        dl.PushClipRect(pos, max, true);
        var t = Time;
        var pose = MogPose.Neutral;
        pose.LookX = 1;
        pose.Bob = MathF.Sin(t * 2) * 1.5f;
        pose.Wing = MathF.Sin(t * 3) * 0.2f;
        var feet = new Vector2(pos.X + (size.X / 2), max.Y - (12 * S));
        var scale = 1.05f * S * (Sim.Pet.Stage == Stage.Adult ? 1f : 1.1f);
        new Vg(dl, feet, scale).Ellipse(0, 0, 30, 5, Vg.Col(0, 0, 0, 50));
        // Con una pieza «en prueba», se ve puesta en lugar de la que lleva (un arma enseña el arma de su rol).
        var look = AdventureView.Dressed(Sim, plugin.Service.Look());
        var role = Adv.Data.Role;
        if (tryOn != null)
        {
            look = tryOn.Slot switch
            {
                GearSlot.Head => look with { AdvHead = (tryOn.Base, tryOn.Rarity) },
                GearSlot.Body => look with { AdvBody = (tryOn.Base, tryOn.Rarity) },
                _ => look,
            };
            if (tryOn.Role is { } r)
                role = r;
        }

        MogPainter.Draw(new Vg(dl, feet, scale), look, pose, t);
        var weapon = tryOn is { Slot: GearSlot.Weapon } ? tryOn : AdventureView.WeaponOf(Adv, role);
        AdventureView.HeldItem(new Vg(dl, feet, scale), role, Adv.Spec(role), pose, look, weapon?.Base, weapon?.Rarity ?? Rarity.Common, t);
        dl.PopClipRect();

        var label = tryOn != null ? Loc.T("adv.trying") : Loc.T("adv.wearing");
        var ls = ImGui.CalcTextSize(label) * 0.85f;
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.85f, new Vector2(pos.X + ((size.X - ls.X) / 2), pos.Y + (4 * S)), tryOn != null ? Vg.Col(246, 210, 110) : Vg.Col(200, 200, 210), label);
    }

    // ---------------- Bolsa ----------------

    private void AdventureBag()
    {
        var data = Adv.Data;
        Section(Loc.T("adv.treasures"), FontAwesomeIcon.Gem);
        if (data.Treasures.Count == 0)
            ImGui.TextColored(Dim, Loc.T("adv.no_treasures"));
        foreach (var t in AdventureCatalog.Treasures)
        {
            var n = Adv.TreasureCount(t.Id);
            if (n <= 0)
                continue;
            ImGui.TextColored(RarityColor(t.Rarity), $"{Loc.T("adv.tr." + t.Id)} x{n}");
            if (ImGui.IsItemHovered())
                UiKit.WrapTip($"{Loc.T("adv.rarity." + t.Rarity)} · {Loc.T("adv.place." + t.Place)}\n{Loc.T("adv.price_each", t.Price)}");
            ImGui.SameLine();
            if (t.Eat is { } eat)
            {
                var (eh, ej, el, ev, ehours) = AdventureSim.EatValues(t);
                if (SmallButton($"{Loc.T("adv.eat")}##eat{t.Id}"))
                {
                    if (Adv.EatTreasure(t.Id) is { } why)
                    {
                        message = Loc.T(why, Sim.Pet.Name);
                    }
                    else
                    {
                        message = Loc.T("adv.eat_ok", Sim.Pet.Name, Loc.T("adv.tr." + t.Id));
                        Service.Speech.Say("adv_eat", Sim.Pet, Service.Now);
                        Service.Sounds.Play(Game.SoundCue.Coin);
                    }
                }

                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(Loc.T("adv.eat_tip", (int)eh, (int)ej, (int)el, (int)ehours, EffectText(eat, ev)));
                ImGui.SameLine();
            }

            if (SmallButton($"{Loc.T("adv.sell_one", t.Price)}##s1{t.Id}"))
                SoldMessage(Adv.SellTreasure(t.Id, 1));
            if (n > 1)
            {
                ImGui.SameLine();
                if (SmallButton($"{Loc.T("adv.sell_all", n, t.Price * n)}##sa{t.Id}"))
                    SoldMessage(Adv.SellTreasure(t.Id, n));
            }
        }

        RareSeedsSection();

        ImGui.Spacing();
        Section(Loc.T("adv.bag", data.Bag.Count, AdventureCatalog.BagSize), FontAwesomeIcon.Briefcase);
        if (data.Bag.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("adv.bag_empty"));
            return;
        }

        // A la izquierda, el moogle con su equipo (o probándose la pieza señalada); a la derecha, la lista, que se desplaza sola.
        gearTry = gearTryNext;
        gearTryNext = null;
        GearPreview(gearTry);
        ImGui.SameLine();
        var listH = Math.Max(150 * S, ImGui.GetContentRegionAvail().Y);
        using var list = ImRaii.Child("##baglist", new Vector2(0, listH), false);
        using var wrapIn6 = ImRaii.TextWrapPos(0);
        if (!list)
            return;
        ImGui.TextColored(Dim, Loc.T("adv.try_hint"));
        string? sell = null;
        foreach (var g in data.Bag.OrderBy(g => g.Slot).ThenByDescending(g => g.Rarity).ThenByDescending(g => g.Level))
        {
            var worn = data.Equipped.TryGetValue(g.Slot, out var eq) && eq == g.Id;
            ImGui.TextColored(GearColor(g), (worn ? "* " : "  ") + GearName(g));
            if (ImGui.IsItemHovered())
            {
                UiKit.WrapTip(GearTip(g));
                gearTryNext = g;
            }
            ImGui.SameLine();
            var canWear = !Adv.Away && !worn && (g.Role == null || g.Role == data.Role);
            using (ImRaii.Disabled(!canWear))
            {
                if (SmallButton($"{Loc.T("adv.equip")}##eq{g.Id}"))
                    Adv.Equip(g.Id);
            }

            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                gearTryNext = g;

            if (g.Role != null && g.Role != data.Role && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                UiKit.WrapTip(Loc.T("adv.only_role", Loc.T("adv.role." + g.Role)));
            ImGui.SameLine();
            using (ImRaii.Disabled(Adv.Away))
            {
                if (SmallButton($"{Loc.T("adv.sell_gear", AdventureCatalog.GearPrice(g))}##sg{g.Id}"))
                    sell = g.Id;
            }
        }

        if (sell != null)
            SoldMessage(Adv.SellGear(sell));
    }

    private void SoldMessage(int nuts)
    {
        if (nuts <= 0)
            return;
        message = Loc.T("adv.sold", nuts);
        messageUntil = DateTime.UtcNow.AddSeconds(4);
        plugin.Service.Sounds.Play(Game.SoundCue.Buy);
    }

    private static string GearName(GearItem g) => $"{BaseName(g)} +{g.Level}";

    /// <summary>Nombre de la pieza: las del Bazar Kupo tienen el suyo.</summary>
    private static string BaseName(GearItem g) => g.Kupo != null ? Loc.T("kgear." + g.Kupo) : Loc.T("gear." + g.Base);

    private static string GearTip(GearItem g)
    {
        var tip = $"{BaseName(g)} · {(g.Kupo != null ? Loc.T("kgear.tag") : Loc.T("adv.rarity." + g.Rarity))} · {Loc.T("adv.level", g.Level)}\n{Loc.T("adv.slot." + g.Slot)}";
        if (g.Role is { } r)
            tip += " · " + Loc.T("adv.only_role", Loc.T("adv.role." + r));
        tip += "\n" + Loc.T("adv.stats_line", g.Atk, g.Mag, g.Def, g.Hp, g.Luck);
        if (BazaarGearCatalog.Get(g.Kupo) is { } kd)
        {
            tip += "\n" + Loc.T("kgear.perk");
            foreach (var (effect, value) in kd.Perks)
                tip += "\n  · " + EffectText(effect, value);
            tip += "\n" + Loc.T("kgear.grows");
        }

        return tip;
    }
}
