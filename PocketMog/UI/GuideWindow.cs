using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Guía para quien va perdido (icono de información de la cabecera o /pmog guia):
/// un apartado plegable por tema, con lo que sube y baja cada necesidad, cómo crece y las camas y sofás.
/// </summary>
public sealed partial class GuideWindow : Window
{
    /// <summary>Apartados en orden: icono y clave (guide.{clave}.title / guide.{clave}.body).</summary>
    private static readonly (FontAwesomeIcon Icon, string Key)[] Sections =
    {
        (FontAwesomeIcon.Star, "start"),
        (FontAwesomeIcon.Palette, "style"),
        (FontAwesomeIcon.Heartbeat, "needs"),
        (FontAwesomeIcon.Utensils, "food"),
        (FontAwesomeIcon.Moon, "rest"),
        (FontAwesomeIcon.Bolt, "tired"),
        (FontAwesomeIcon.Home, "home"),
        (FontAwesomeIcon.Gift, "bonus"),
        (FontAwesomeIcon.Smile, "happy"),
        (FontAwesomeIcon.Bath, "clean"),
        (FontAwesomeIcon.Seedling, "grow"),
        (FontAwesomeIcon.Dragon, "forms"),
        (FontAwesomeIcon.Coins, "nuts"),
        (FontAwesomeIcon.Leaf, "garden"),
        (FontAwesomeIcon.Spa, "meadow"),
        (FontAwesomeIcon.Feather, "butler"),
        (FontAwesomeIcon.Fire, "cooking"),
        (FontAwesomeIcon.City, "town"),
        (FontAwesomeIcon.BookOpen, "towntales"),
        (FontAwesomeIcon.Store, "townshops"),
        (FontAwesomeIcon.UmbrellaBeach, "beach"),
        (FontAwesomeIcon.Anchor, "harbor"),
        (FontAwesomeIcon.Ship, "sea"),
        (FontAwesomeIcon.Mountain, "hill"),
        (FontAwesomeIcon.Tree, "treehouse"),
        (FontAwesomeIcon.Star, "sky"),
        (FontAwesomeIcon.Tractor, "farm"),
        (FontAwesomeIcon.ClipboardList, "orders"),
        (FontAwesomeIcon.Fish, "lake"),
        (FontAwesomeIcon.Tree, "woods"),
        (FontAwesomeIcon.Snowflake, "seasons"),
        (FontAwesomeIcon.Compass, "adventure"),
        (FontAwesomeIcon.ProjectDiagram, "advskills"),
        (FontAwesomeIcon.Paw, "bestiary"),
        (FontAwesomeIcon.Dungeon, "tower"),
        (FontAwesomeIcon.Gamepad, "games"),
        (FontAwesomeIcon.Map, "finds"),
        (FontAwesomeIcon.UserFriends, "party"),
        (FontAwesomeIcon.Terminal, "commands"),
    };

    /// <summary>Apartados de sitios que hay que abrir jugando: hasta entonces no salen.</summary>
    public static readonly string[] Locked = { "beach", "harbor", "sea", "hill", "treehouse", "sky", "farm", "meadow" };

    /// <summary>Si ese apartado ya se puede leer: el sitio del que habla está abierto.</summary>
    public static bool Unlocked(string key, PetSim sim) => key switch
    {
        "beach" or "harbor" => sim.Town.Has("bridge"),
        "sea" => sim.Sea.Open && sim.Sea.Ready,
        "hill" or "treehouse" or "sky" => sim.Town.Has("stairs"),
        "farm" => sim.Farm.Open,
        "meadow" => sim.Garden.Level >= HiveCatalog.Level(0),
        _ => true,
    };

    private readonly Plugin plugin;
    private readonly HashSet<string> fresh = new();
    private string? openOnce;

    public GuideWindow(Plugin plugin)
        : base("Pocket Mog###PocketMogGuide")
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(420, 360), MaximumSize = new Vector2(1100, 1400) };
        Size = new Vector2(560, 620);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    private PetSim Sim => plugin.Service.Sim;

    /// <summary>Lo que se ha abierto jugando y aún no se ha leído.</summary>
    public List<string> News => Locked.Where(k => !plugin.Config.GuideKnown.Contains(k) && Unlocked(k, Sim)).ToList();

    /// <summary>Abre la guía; si se da un apartado, lo despliega.</summary>
    public void Show(string? section = null)
    {
        openOnce = section ?? (plugin.Config.GuideSeen ? null : "start");
        IsOpen = true;
        BringToFront();
    }

    public override void OnOpen()
    {
        if (!plugin.Config.GuideSeen)
        {
            plugin.Config.GuideSeen = true;
            plugin.Config.Save();
        }
    }

    public override void OnClose() => fresh.Clear();

    public override bool DrawConditions() => Plugin.InGame;

    public override void PreDraw()
    {
        WindowName = $"Pocket Mog · {Loc.T("guide.window")}###PocketMogGuide";
        UiKit.PushTheme();
    }

    public override void PostDraw() => UiKit.PopTheme();

    public override void Draw()
    {
        UiKit.WindowBack();
        var news = News;
        if (news.Count > 0)
        {
            fresh.UnionWith(news);
            plugin.Config.GuideKnown.AddRange(news);
            plugin.Config.Save();
        }

        using var wrapAll = ImRaii.TextWrapPos(0);
        ImGui.TextColored(Gold, Loc.T("guide.intro_title"));
        ImGui.TextColored(Dim, Loc.T("guide.intro"));
        ImGui.Spacing();

        if (IconButton(FontAwesomeIcon.AngleDoubleDown, Loc.T("guide.open_all")))
            openOnce = "*";
        ImGui.SameLine();
        if (IconButton(FontAwesomeIcon.AngleDoubleUp, Loc.T("guide.close_all")))
            openOnce = "-";
        UiKit.Line();

        using var child = ImRaii.Child("##guide", Vector2.Zero, false);
        using var wrapIn1 = ImRaii.TextWrapPos(0);
        if (!child)
            return;

        var jumped = false;
        foreach (var (icon, key) in Sections)
        {
            if (!Unlocked(key, Sim))
                continue;
            var isNew = news.Contains(key);
            var title = Loc.T($"guide.{key}.title");
            var open = UiKit.PlateHeader(key, fresh.Contains(key) ? title + " · " + Loc.T("guide.new") : title, icon, false, openOnce == "*" || openOnce == key || isNew ? true : openOnce == "-" ? false : null);
            if (!jumped && (isNew || (news.Count == 0 && openOnce == key)))
            {
                jumped = true;
                ImGui.SetScrollHereY(0.04f);
            }

            if (!open)
                continue;

            using (ImRaii.PushIndent(8 * S))
            {
                Body(Loc.T($"guide.{key}.body"));
                if (key == "rest")
                    RestTable();
                if (key == "tired")
                    TiredTables();
                if (key == "bonus")
                    BonusTable();
                if (key == "grow")
                    GrowNow();
                if (key == "forms")
                    FormsTables();
                if (key == "butler")
                    ButlerTable();
            }

            ImGui.Spacing();
        }

        openOnce = null;
    }

    /// <summary>Texto de un apartado: cada línea es un párrafo; las que empiezan por «- » son viñetas y por «# » subtítulos.</summary>
    private static void Body(string text)
    {
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Length == 0)
            {
                ImGui.Spacing();
            }
            else if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                ImGui.Spacing();
                ImGui.TextColored(Gold, line[2..]);
            }
            else if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                ImGui.Bullet();
                ImGui.SameLine();
                ImGui.TextWrapped(line[2..]);
            }
            else
            {
                ImGui.TextWrapped(line);
            }
        }
    }


    /// <summary>
    /// Los cinco objetos del mayordomo Paissa: dónde sale cada uno y con qué probabilidad, a la vista y sin sorpresas.
    /// Sale de AdventureCatalog.PaissaParts, así que si cambian los números la tabla cambia sola.
    /// </summary>
    private void ButlerTable()
    {
        var parts = AdventureCatalog.PaissaParts;
        var hired = Sim.Garden.Data.Butler;
        var have = Sim.Adventure.Data.PaissaParts;
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("guide.butler_table", parts.Length));
        using (var table = ImRaii.Table("##butler", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp))
        {
            if (table)
            {
                ImGui.TableSetupColumn(Loc.T("guide.col_part"), ImGuiTableColumnFlags.WidthStretch, 1.4f);
                ImGui.TableSetupColumn(Loc.T("guide.col_where"), ImGuiTableColumnFlags.WidthStretch, 2.2f);
                ImGui.TableSetupColumn(Loc.T("guide.col_chance"), ImGuiTableColumnFlags.WidthStretch, 0.8f);
                ImGui.TableHeadersRow();
                foreach (var (id, places, chance) in parts)
                {
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    var mine = hired || have.Contains(id);
                    var name = Loc.T("pp." + id);
                    if (mine)
                        ImGui.TextColored(Good, name);
                    else
                        ImGui.TextWrapped(name);
                    if (ImGui.IsItemHovered())
                        UiKit.WrapTip(Loc.T("pp." + id + ".desc") + "\n" + (mine ? Loc.T("butler.have") : Loc.T("guide.butler_missing")));
                    ImGui.TableNextColumn();
                    // Los sitios empiezan con artículo («el Arrecife...»): en la celda va con mayúscula.
                    var where = string.Join(", ", places.Select(p => Loc.T("butler.place", Loc.T("adv.place." + p), AdventureCatalog.Place(p)?.Level ?? 0)));
                    ImGui.TextWrapped(where.Length > 0 ? char.ToUpperInvariant(where[0]) + where[1..] : where);
                    ImGui.TableNextColumn();
                    ImGui.TextWrapped(Loc.T("guide.butler_chance", Loc.N($"{chance * 100:0.#}")));
                }
            }
        }

        ImGui.TextColored(Dim, hired ? Loc.T("guide.butler_hired") : Loc.T("guide.butler_have", hired ? parts.Length : have.Count, parts.Length));
    }

    /// <summary>Premio de un sitio que aún no se ha abierto: no se nombra para no destripar la sorpresa.</summary>
    private bool StillHidden(ItemDef item) => item.Achievement is { } a && ((a.StartsWith("farm_", StringComparison.Ordinal) && !Unlocked("farm", Sim)) || (a.StartsWith("sand_", StringComparison.Ordinal) && !Unlocked("beach", Sim)) || (a.StartsWith("sky_", StringComparison.Ordinal) && !Unlocked("sky", Sim)));

    /// <summary>Muebles y adornos del huerto con bonos pequeños, y lo que suman ahora los que tienes puestos.</summary>
    private void BonusTable()
    {
        var garden = Sim.Garden;
        var items = Catalog.Furniture.Concat(Catalog.GardenDecor).Where(i => i.HasBonus && (Sim.Has(i.Id) || !StillHidden(i))).ToList();
        var placed = Sim.Profile.Placed.Values.Concat(garden.PlacedDecor).ToHashSet();
        foreach (var (kind, key) in new[] { (ItemKind.Furniture, "guide.bonus_home"), (ItemKind.GardenDecor, "guide.bonus_garden") })
        {
            ImGui.Spacing();
            ImGui.TextColored(Gold, Loc.T(key));
            using var table = ImRaii.Table("##bonus" + kind, 2, ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp);
            if (!table)
                continue;
            ImGui.TableSetupColumn(Loc.T("guide.col_item"), ImGuiTableColumnFlags.WidthStretch, 1.3f);
            ImGui.TableSetupColumn(Loc.T("guide.col_bonus"), ImGuiTableColumnFlags.WidthStretch, 2f);
            ImGui.TableHeadersRow();
            foreach (var item in items.Where(i => i.Kind == kind).OrderBy(i => i.Price))
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                var mine = placed.Contains(item.Id);
                var owned = Sim.Has(item.Id);
                var name = Loc.T("item." + item.Id);
                if (mine)
                    ImGui.TextColored(Good, name);
                else if (owned)
                    ImGui.TextUnformatted(name);
                else
                    ImGui.TextColored(Dim, name);
                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(mine ? Loc.T("guide.placed_any") : owned ? Loc.T("guide.owned_any") : Loc.T("guide.not_owned"));
                ImGui.TableNextColumn();
                ImGui.TextWrapped(BonusText(item));
            }
        }

        var now = new List<string>();
        void Add(float v, string k)
        {
            if (v > 0)
                now.Add(Loc.T(k, $"{v * 100:0}"));
        }

        Add(Sim.FurnitureBonus(d => d.HappySave), "bonus.happy");
        Add(Sim.FurnitureBonus(d => d.HungerSave), "bonus.hunger");
        Add(Sim.FurnitureBonus(d => d.HygieneSave), "bonus.hygiene");
        Add(Sim.FurnitureBonus(d => d.HealthBoost), "bonus.health");
        Add(Sim.FurnitureBonus(d => d.LoveBoost), "bonus.love");
        Add(garden.DecorBonus(d => d.GrowBoost), "bonus.grow");
        Add(garden.DecorBonus(d => d.WaterSave), "bonus.water");
        Add(garden.DecorBonus(d => d.SickSave), "bonus.sick");
        Add(garden.DecorBonus(d => d.SellBoost), "bonus.sell");
        Add(garden.DecorBonus(d => d.QualityBoost), "bonus.quality");
        Add(garden.DecorBonus(d => d.YieldBoost), "bonus.yield");
        Add(garden.DecorBonus(d => d.PestSave), "bonus.pests");
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("guide.bonus_now"));
        if (now.Count == 0)
            ImGui.TextColored(Dim, Loc.T("guide.bonus_none"));
        foreach (var line in now)
        {
            ImGui.Bullet();
            ImGui.SameLine();
            ImGui.TextColored(BonusColor, line);
        }
    }
    /// <summary>Camas y sofás del catálogo con lo que dan, y cuáles tienes puestos.</summary>
    private void RestTable()
    {
        var items = Catalog.Furniture.Where(i => i.SleepBonus > 0 || i.AwakeSave > 0).OrderBy(i => i.Price).ToList();
        if (items.Count == 0)
            return;

        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("guide.rest_table"));
        var placed = Sim.Profile.Placed.Values.ToHashSet();
        using (var table = ImRaii.Table("##rest", 4, ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp))
        {
            if (table)
                RestRows(placed, items);
        }

        ImGui.TextColored(Dim, Loc.T("guide.rest_now", $"{Sim.SleepMultiplier * 30:0}", $"{(1 - Sim.AwakeMultiplier) * 100:0}"));
    }

    private void RestRows(System.Collections.Generic.HashSet<string> placed, System.Collections.Generic.List<ItemDef> items)
    {
        ImGui.TableSetupColumn(Loc.T("guide.col_item"), ImGuiTableColumnFlags.WidthStretch, 2.2f);
        ImGui.TableSetupColumn(Loc.T("guide.col_sleep"), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn(Loc.T("guide.col_awake"), ImGuiTableColumnFlags.WidthStretch, 1.2f);
        ImGui.TableSetupColumn(Loc.T("guide.col_price"), ImGuiTableColumnFlags.WidthStretch, 0.8f);
        ImGui.TableHeadersRow();
        foreach (var item in items)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            var mine = placed.Contains(item.Id);
            var owned = Sim.Has(item.Id);
            var name = Loc.T("item." + item.Id);
            if (mine)
                ImGui.TextColored(Good, name);
            else if (owned)
                ImGui.TextUnformatted(name);
            else
                ImGui.TextColored(Dim, name);
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(mine ? Loc.T("guide.placed") : owned ? Loc.T("guide.owned") : Loc.T("guide.not_owned"));
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(item.SleepBonus > 0 ? $"+{item.SleepBonus * 100:0}%" : "-");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(item.AwakeSave > 0 ? $"-{item.AwakeSave * 100:0}%" : "-");
            ImGui.TableNextColumn();
            ImGui.TextColored(Gold, item.Price > 0 ? item.Price.ToString() : "-");
        }

    }

    /// <summary>Cómo va el moogle ahora: edad, calidad media de los cuidados y cariño.</summary>
    private void GrowNow()
    {
        var p = Sim.Pet;
        if (!p.Created)
            return;
        ImGui.Spacing();
        var next = (int)p.Stage < PetSim.StageHours.Length ? PetSim.StageHours[(int)p.Stage] - p.AgeHours : 0;
        ImGui.TextColored(Gold, Loc.T("guide.grow_now"));
        ImGui.Bullet();
        ImGui.SameLine();
        ImGui.TextWrapped(Loc.T("guide.grow_stage", Loc.T("stage." + p.Stage), next > 0 ? HoursText(next) : "-"));
        ImGui.Bullet();
        ImGui.SameLine();
        ImGui.TextWrapped(Loc.T("guide.grow_quality", $"{p.Quality:0}", $"{p.Affection:0}"));
    }

    private static string HoursText(double hours)
        => hours >= 1 ? $"{(int)hours} h {(int)((hours % 1) * 60):00} min" : $"{Math.Max(1, (int)Math.Ceiling(hours * 60))} min";
}
