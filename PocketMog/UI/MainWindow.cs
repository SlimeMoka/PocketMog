using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PocketMog.Achievements;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Modo ampliado: la habitación a la izquierda y, a la derecha, cuidados, tienda, casa, armario,
/// minijuegos, colección de hallazgos y logros. Los ajustes van en su propia ventana (engranaje).
/// </summary>
public sealed partial class MainWindow : Window, IDisposable
{
    private static readonly (FontAwesomeIcon Icon, string Key)[] Tabs =
    {
        (FontAwesomeIcon.Heart, "tab.care"),
        (FontAwesomeIcon.Store, "tab.shop"),
        (FontAwesomeIcon.Couch, "tab.home"),
        (FontAwesomeIcon.Seedling, "tab.garden"),
        (FontAwesomeIcon.Compass, "tab.adventure"),
        (FontAwesomeIcon.Tshirt, "tab.wardrobe"),
        (FontAwesomeIcon.Gamepad, "tab.games"),
        (FontAwesomeIcon.Gem, "tab.collection"),
        (FontAwesomeIcon.CalendarCheck, "tab.daily"),
        (FontAwesomeIcon.Trophy, "tab.achievements"),
    };

    private static readonly Form[] AlbumForms =
    {
        Form.Classic, Form.Chef, Form.Playful, Form.Scholar, Form.Adventurer, Form.Grumpy, Form.Royal, Form.Courier, Form.Bard, Form.Dreamer, Form.Mage, Form.Gardener, Form.Sweetheart,
    };

    private readonly Plugin plugin;
    private readonly Minigames games;
    private readonly Random rng = new();
    private DateTime lastFrame = DateTime.UtcNow;
    private string? message;
    private DateTime messageUntil;
    private int tab;

    private readonly ListFilter shopFilter = new();
    private readonly ListFilter achvFilter = new();
    private readonly ListFilter decorFilter = new();

    /// <summary>Zoom de la habitación en la ventana grande.</summary>
    private readonly SceneZoom roomZoom = new();
    private ItemKind shopKind = ItemKind.Food;
    private int wardrobeView = 1;

    public MainWindow(Plugin plugin)
        : base("Pocket Mog##PocketMogMain")
    {
        this.plugin = plugin;
        games = new Minigames(plugin);
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(820, 600), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
        Size = new Vector2(940, 660);
        SizeCondition = ImGuiCond.FirstUseEver;
        ResetDraft();
    }

    private PetService Service => plugin.Service;

    public override void PreDraw()
    {
        // Con la letra muy grande (escala de Dalamud), el tamaño mínimo no puede ser mayor que la pantalla.
        var fit = ImGui.GetIO().DisplaySize * 0.9f / Math.Max(0.5f, Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale);
        UiKit.Classic = Config.ClassicHud;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = Vector2.Min(new Vector2(820, 600), fit), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
        UiKit.PushTheme();
    }

    public override void PostDraw() => UiKit.PopTheme();

    private PetSim Sim => Service.Sim;

    private Configuration Config => plugin.Config;

    private float Time => (float)Service.Now;

    public void Dispose()
    {
        gardenView?.Dispose();
    }

    public void StopGames() => games.Stop();

    public override void OnClose()
    {
        games.Stop();
        Service.Save();
    }

    /// <summary>Solo con el personaje dentro del juego: en el menú o la selección de personaje no sale.</summary>
    public override bool DrawConditions() => Plugin.InGame;

    public override void Draw()
    {
        var now = DateTime.UtcNow;
        var dt = (float)Math.Clamp((now - lastFrame).TotalSeconds, 0, 0.1);
        lastFrame = now;

        if (!Sim.Pet.Created || fantasia)
        {
            DrawCreate();
            return;
        }

        DrawHeader();
        ImGui.Separator();

        // La escena se encoge con la ventana para que el panel de la derecha tenga sitio.
        var leftWidth = Math.Clamp(ImGui.GetContentRegionAvail().X * 0.46f, 300 * S, 440 * S);
        // Con el ratón sobre la escena, la rueda hace zoom y no mueve la columna.
        var wheelZoom = roomZoom.Hovered || (tab == GardenTab && gardenView?.Zoom.Hovered == true);
        using (var left = ImRaii.Child("##left", new Vector2(leftWidth, 0), false, ImGuiWindowFlags.NoScrollbar | (wheelZoom ? ImGuiWindowFlags.NoScrollWithMouse : ImGuiWindowFlags.None)))
        {
            if (left)
            {
                using var wrapLeft = ImRaii.TextWrapPos(0);
                DrawLeft(leftWidth, dt);
            }
        }

        ImGui.SameLine(0, 12 * S);
        using (var right = ImRaii.Child("##right", Vector2.Zero, false))
        {
            if (right)
            {
                using var wrapRight = ImRaii.TextWrapPos(0);
                ImGui.SetScrollX(0);
                DrawTabs();
            }
        }
    }

    // ---------------- Cabecera y escena ----------------

    private void DrawHeader()
    {
        var p = Sim.Pet;
        var style = ImGui.GetStyle();
        var sp = style.ItemSpacing.X;
        var avail = ImGui.GetContentRegionAvail().X;

        // Lo de la izquierda: nombre (grande) y fase · forma · personalidad · edad.
        var form = p.Stage is Stage.Adult or Stage.Teen ? " · " + (p.Ascended && p.Stage == Stage.Adult ? Loc.T("form.ascended", Loc.T("form." + p.Form)) : Loc.T("form." + p.Form)) : string.Empty;
        var info = $"{Loc.T("stage." + p.Stage)}{form} · {Loc.T("pers." + p.Personality)} · {Loc.T("ui.age", FormatAge(p.AgeHours))}";
        ImGui.SetWindowFontScale(1.3f);
        var nameW = ImGui.CalcTextSize(Service.DisplayName).X;
        ImGui.SetWindowFontScale(1f);
        var leftW = nameW + sp + ImGui.CalcTextSize(info).X;

        // Lo de la derecha, medido de verdad: relojes, nueces, sellos y los tres botones.
        var line = ImGui.GetTextLineHeight();
        var clocks = $"{Loc.T("ui.et")} {GameClock.Format(GameClock.EorzeaHour)}   {Loc.T("ui.lt")} {GameClock.RealNow:HH:mm}";
        var nutsText = $"{Sim.Profile.Nuts}";
        var stampsText = $"{Sim.Profile.Stamps}";
        float IconW(FontAwesomeIcon icon)
        {
            using (ImRaii.PushFont(UiBuilder.IconFont))
                return ImGui.CalcTextSize(icon.ToIconString()).X;
        }

        // Guía, novedades, party, reducir, idioma y ajustes (y el botón verde de actualizar si hay versión nueva).
        var update = plugin.Updates.Available != null;
        var buttons = IconW(FontAwesomeIcon.InfoCircle) + IconW(FontAwesomeIcon.Newspaper) + IconW(FontAwesomeIcon.UserFriends) + IconW(FontAwesomeIcon.CompressAlt) + IconW(FontAwesomeIcon.Cog) + ImGui.CalcTextSize("EN").X + (style.FramePadding.X * 12) + (12 * S) + (sp * 5) + (ImGui.GetFrameHeight() * 1.9f) + sp
            + (update ? IconW(FontAwesomeIcon.Download) + (style.FramePadding.X * 2) + sp : 0);
        var money = line + sp + ImGui.CalcTextSize(nutsText).X + (10 * S) + line + sp + ImGui.CalcTextSize(stampsText).X;
        var clockW = IconW(FontAwesomeIcon.Sun) + sp + ImGui.CalcTextSize(clocks).X + (16 * S);
        var showClocks = Config.ShowClocks;
        var right = money + buttons + (showClocks ? clockW : 0);

        // Si no cabe todo en una línea: primero los relojes pasan a ser solo el icono (con la hora en el tooltip);
        // si aún no cabe, la parte de la derecha baja a su propia línea.
        var compactClocks = showClocks && leftW + right + (20 * S) > avail;
        if (compactClocks)
            right -= ImGui.CalcTextSize(clocks).X + sp;
        var ownLine = leftW + right + (20 * S) > avail;

        ImGui.SetWindowFontScale(1.3f);
        ImGui.TextColored(Gold, Service.DisplayName);
        ImGui.SetWindowFontScale(1f);
        ImGui.SameLine();
        using (ImRaii.TextWrapPos(ownLine ? 0 : ImGui.GetCursorPosX() + Math.Max(60 * S, avail - right - nameW - (24 * S))))
            ImGui.TextColored(Dim, info);
            AscendTip(p);

        if (ownLine)
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, avail - right));
        else
            ImGui.SameLine(Math.Max(ImGui.GetCursorPosX(), ImGui.GetWindowContentRegionMax().X - right));

        if (showClocks)
        {
            var (day, _) = ScenePainter.LightAt(ScenePainter.Hour);
            using (ImRaii.PushFont(UiBuilder.IconFont))
                ImGui.TextColored(day > 0.5f ? Gold : new Vector4(0.7f, 0.75f, 1f, 1), (day > 0.5f ? FontAwesomeIcon.Sun : FontAwesomeIcon.Moon).ToIconString());
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(compactClocks ? clocks + "\n" + Loc.T("ui.clocks_tip") : Loc.T("ui.clocks_tip"));
            if (!compactClocks)
            {
                ImGui.SameLine();
                ImGui.TextColored(Dim, clocks);
                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(Loc.T("ui.clocks_tip"));
            }

            ImGui.SameLine(0, 16 * S);
        }

        NutIcon();
        ImGui.SameLine();
        ImGui.TextColored(Gold, nutsText);
        if (ImGui.IsItemHovered())
        {
            var left = TimeSpan.FromSeconds(Math.Max(0, PetSim.NutSeconds - Sim.Profile.NutProgress));
            UiKit.WrapTip(Loc.T("ui.nuts") + "\n" + Loc.T("ui.next_nut", $"{(int)left.TotalMinutes}:{left.Seconds:00}"));
        }

        // Sellos kupo, la moneda del Bazar Kupo.
        ImGui.SameLine(0, 10 * S);
        StampIcon();
        ImGui.SameLine();
        ImGui.TextColored(StampColor, stampsText);
        if (ImGui.IsItemHovered())
        {
            var reset = DailyCatalog.UntilReset(DateTime.UtcNow);
            UiKit.WrapTip(Loc.T("ui.stamps_tip") + "\n" + Loc.T("daily.reset_in", ResetText(reset)));
        }

        ImGui.SameLine(0, 12 * S);
        GuideButton();
        ImGui.SameLine();
        NewsButton();
        ImGui.SameLine();
        PartyButton();
        ImGui.SameLine();
        if (IconOnly(FontAwesomeIcon.CompressAlt, "mini", Loc.T("ui.reduce")))
            plugin.ShowMini();
        ImGui.SameLine();
        // Estilo de la interfaz: madera (nuevo) o clásico; cada jugador elige el suyo.
        if (UiKit.StyleSwitch(Loc.T(Config.ClassicHud ? "ui.hud_classic" : "ui.hud_wood")))
        {
            Config.ClassicHud = !Config.ClassicHud;
            UiKit.Classic = Config.ClassicHud;
            Config.StyleHintSeen = true;
            Config.Save();
        }

        if (!Config.StyleHintSeen)
            StyleHint(ImGui.GetItemRectMin(), ImGui.GetItemRectMax());

        ImGui.SameLine();
        // Cambio de idioma de un clic, sin entrar en los ajustes.
        var other = Loc.Current == Language.Spanish ? Language.English : Language.Spanish;
        if (ImGui.Button(Loc.Current == Language.Spanish ? "ES##lang" : "EN##lang"))
        {
            Loc.Current = other;
            Config.Language = other;
            Config.Save();
        }

        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("ui.lang_tip"));
        ImGui.SameLine();
        if (IconOnly(FontAwesomeIcon.Cog, "settings", Loc.T("tab.settings")))
            plugin.OpenSettings();
    }



    /// <summary>Periódico: abre las novedades. Parpadea en dorado si hay una versión nueva instalada sin leer o una actualización disponible.</summary>
    private void NewsButton()
    {
        // Versión nueva publicada: un botón aparte que abre el instalador de Dalamud listo para actualizar.
        if (plugin.Updates.Available is { } v)
        {
            var glow = 0.6f + (0.4f * MathF.Sin(Time * 5));
            using (ImRaii.PushColor(ImGuiCol.Text, new Vector4(0.5f, 0.95f, 0.5f, 1)))
            using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.15f, 0.45f, 0.2f, glow)))
            {
                if (IconOnly(FontAwesomeIcon.Download, "update", Loc.T("news.update_ready", v.ToString()) + "\n" + Loc.T("news.update_tip")))
                    Plugin.PluginInterface.OpenPluginInstallerTo(PluginInstallerOpenKind.UpdateablePlugins, "Pocket Mog");
            }

            ImGui.SameLine();
        }

        var fresh = plugin.NewsWindow.Unread;
        var pulse = fresh ? 0.6f + (0.4f * MathF.Sin(Time * 5)) : 0;
        var tip = Loc.T(fresh ? "news.button_new" : "news.button");
        using (ImRaii.PushColor(ImGuiCol.Text, new Vector4(1f, 0.85f, 0.3f, 1), fresh))
        using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.55f, 0.42f, 0.1f, pulse), fresh))
        {
            if (IconOnly(FontAwesomeIcon.Newspaper, "news", tip))
                plugin.NewsWindow.Show();
        }
    }
    /// <summary>Icono de información: abre la guía. Parpadea en dorado hasta que se abre por primera vez.</summary>
    private void GuideButton()
    {
        var fresh = !Config.GuideSeen;
        var pulse = fresh ? 0.6f + (0.4f * MathF.Sin(Time * 5)) : 0;
        using (ImRaii.PushColor(ImGuiCol.Text, new Vector4(1f, 0.85f, 0.3f, 1), fresh))
        using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.55f, 0.42f, 0.1f, pulse), fresh))
        {
            if (IconOnly(FontAwesomeIcon.InfoCircle, "guide", Loc.T(fresh ? "guide.button_new" : "guide.button")))
                plugin.GuideWindow.Show();
        }
    }
    private void DrawLeft(float width, float dt)
    {
        var sceneSize = new Vector2(width, 330 * S);
        if (games.Active != MinigameKind.None)
        {
            if (games.Result == null)
                Service.MarkBusy();
            games.Draw(sceneSize, dt);
            if (IconButton(FontAwesomeIcon.DoorOpen, Loc.T("game.exit")))
                games.Stop();
            if (games.Result != null)
            {
                ImGui.SameLine();
                if (Sim.CanPlayMinigame && IconButton(FontAwesomeIcon.Redo, Loc.T("game.again")))
                    games.Start(games.Active, games.Difficulty);
            }
        }
        else if (Duo.Active != DuoKind.None)
        {
            DrawDuoScene(sceneSize, dt);
        }
        else if (tab == GardenTab)
        {
            DrawGardenScene(sceneSize);
        }
        else
        {
            // En el modo decorar no hay zoom ni caricias: los clics son para mover muebles.
            if (tab != HomeTab)
                decorating = false;
            var sceneMin = ImGui.GetCursorScreenPos();
            var petted = RoomView.Draw(plugin, sceneSize, true, 1.5f * S, "##room", decorating ? null : roomZoom);
            if (decorating)
                DecorOverlay(sceneMin, sceneSize);
            else if (petted)
                Show(Sim.Caress());
        }

        ImGui.Spacing();
        var p = Sim.Pet;
        if (p.Stage == Stage.Egg)
        {
            ImGui.TextWrapped(Loc.T("ui.egg_hint", p.Name));
            Bars.Progress((float)(p.AgeHours / PetSim.StageHours[0]), new Vector2(width, 14 * S), Vg.Col(240, 200, 90), Loc.T("ui.hatching"));
            return;
        }

        var values = new[] { p.Hunger, p.Happiness, p.Energy, p.Hygiene, p.Health };
        for (var i = 0; i < values.Length; i++)
            Bars.Need(i, values[i], Loc.T(Bars.NeedKeys[i]), width);

        // Cariño en corazones.
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            for (var i = 0; i < 5; i++)
            {
                var full = p.Affection >= ((i + 1) * 20) - 10;
                ImGui.TextColored(full ? new Vector4(0.95f, 0.4f, 0.55f, 1) : new Vector4(0.4f, 0.35f, 0.4f, 1), FontAwesomeIcon.Heart.ToIconString());
                ImGui.SameLine();
            }
        }

        ImGui.TextColored(Dim, Loc.T("ui.affection"));

        // Heridas de aventura.
        if (Sim.Adventure.Data.Injury > 0)
        {
            var inj = Sim.Adventure.Data;
            ImGui.TextColored(new Vector4(1f, 0.55f, 0.45f, 1), Loc.T("adv.injury_line", Loc.T("adv.injury." + inj.Injury)));
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("adv.injury_tip", Sim.Pet.Name, (int)inj.InjuryCare, (int)AdventureSim.CarePerLevel));
        }

        // Etapa siguiente.
        var next = (int)p.Stage;
        if (next < PetSim.StageHours.Length)
        {
            var from = next == 0 ? 0 : PetSim.StageHours[next - 1];
            var frac = (float)((p.AgeHours - from) / (PetSim.StageHours[next] - from));
            Bars.Progress(frac, new Vector2(width, 12 * S), Vg.Col(160, 120, 220), Loc.T("ui.next_stage", Loc.T("stage." + (Stage)(next + 1))));
        }
    }

    // ---------------- Pestañas ----------------

    private void DrawTabs()
    {
        var labels = new (FontAwesomeIcon, string)[Tabs.Length];
        for (var i = 0; i < Tabs.Length; i++)
            labels[i] = (Tabs[i].Icon, Loc.T(Tabs[i].Key));
        // Diarias brilla y parpadea si hay premios por recoger.
        var dailyTab = Array.FindIndex(Tabs, x => x.Key == "tab.daily");
        tab = PillTabs("maintabs", labels, tab, Sim.Dailies.AnyToClaim ? dailyTab : -1);
        // Al salir del huerto se apagan «probar adorno» y «mover adornos» (si no, siguen puestos al volver).
        if (tab != GardenTab)
        {
            gardenTry = null;
            gardenArranging = false;
        }

        ImGui.Separator();
        ImGui.Spacing();

        using var child = ImRaii.Child("##tabbody", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        switch (tab)
        {
            case 0:
                DrawCare();
                break;
            case 1:
                DrawShop();
                break;
            case 2:
                DrawHome();
                break;
            case GardenTab:
                DrawGarden();
                break;
            case AdventureTab:
                DrawAdventure();
                break;
            case 5:
                DrawWardrobe();
                break;
            case 6:
                DrawGames();
                break;
            case 7:
                DrawCollection();
                break;
            case 8:
                DrawDailies();
                break;
            default:
                DrawAchievements();
                break;
        }
    }

    /// <summary>Objetos encontrados en mapas de un tipo.</summary>
    private IEnumerable<ItemDef> Finds(ItemKind kind, SkinPart part = SkinPart.None)
        => Sim.Profile.Owned.Where(FindCatalog.IsFind).OrderBy(id => id, StringComparer.Ordinal).Select(Catalog.Get).OfType<ItemDef>().Where(i => i.Kind == kind && (part == SkinPart.None || i.Part == part));

    private void DrawCare()
    {
        var icon = 46 * S;
        DrawMessage();
        AwayBanner();

        Section(Loc.T("act.feed"), FontAwesomeIcon.Utensils);
        var foods = Catalog.PantryFoods.Where(f => Sim.PantryCount(f.Id) > 0).ToList();
        if (foods.Count == 0 && Garden.Data.Basket.Count == 0)
            ImGui.TextColored(Dim, Loc.T("act.no_food"));
        IconGrid(foods.Select(f => f.Id), icon, id => Show(Sim.Feed(id)), id => FoodTip(id), id => $"x{Sim.PantryCount(id)}");
        DrawCropMeals(icon);
        var fav = Sim.Pet.FavoriteKnown ? Loc.T("item." + Sim.Pet.FavoriteFood) : "???";
        ImGui.TextColored(Dim, Loc.T("care.favorite", fav));

        Section(Loc.T("act.play"), FontAwesomeIcon.BowlingBall);
        IconGrid(Catalog.Toys.Where(t => Sim.Has(t.Id)).Concat(Finds(ItemKind.Toy)).Select(t => t.Id), icon, id => Show(Sim.Play(id)), id => Loc.T("item." + id), id => FindCatalog.IsFind(id) ? "star" : null);

        Section(Loc.T("care.other"), FontAwesomeIcon.HandHoldingHeart);
        if (IconButton(FontAwesomeIcon.Bath, Loc.T("act.clean")))
            Show(Sim.Clean());
        ImGui.SameLine();
        if (IconButton(FontAwesomeIcon.HandHoldingHeart, Loc.T("act.pet")))
            Show(Sim.Caress());
        ImGui.SameLine();
        if (IconButton(Sim.Pet.Sleeping ? FontAwesomeIcon.Sun : FontAwesomeIcon.Moon, Sim.Pet.Sleeping ? Loc.T("act.wake") : Loc.T("act.sleep")))
            Show(Sim.ToggleSleep());
        ImGui.SameLine();
        if (IconButton(FontAwesomeIcon.Pills, Loc.T("act.medicine") + $" x{Sim.PantryCount("medicine")}"))
            Show(Sim.PantryCount("medicine") > 0 ? Sim.Feed("medicine") : ActionResult.NoItem);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextColored(Dim, Loc.T("care.tip"));
    }

    private void DrawShop()
    {
        DrawMessage();
        var kinds = new[] { ItemKind.Food, ItemKind.Toy, ItemKind.Furniture, ItemKind.Background, ItemKind.Skin };
        var sub = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.AppleAlt, Loc.T("shop.food")),
            (FontAwesomeIcon.BowlingBall, Loc.T("shop.toys")),
            (FontAwesomeIcon.Chair, Loc.T("shop.furniture")),
            (FontAwesomeIcon.Image, Loc.T("shop.backgrounds")),
            (FontAwesomeIcon.Tshirt, Loc.T("shop.skins")),
        };
        shopKind = kinds[PillTabs("shoptabs", sub, Array.IndexOf(kinds, shopKind))];
        ImGui.Separator();
        DrawItemPreview();

        ItemDef[] ItemsOf(ItemKind kind) => kind switch
        {
            ItemKind.Food => Catalog.Foods.Where(i => !i.Special).ToArray(),
            ItemKind.Toy => Catalog.Toys.Where(i => !i.Special).ToArray(),
            ItemKind.Furniture => Catalog.Furniture.Where(i => !i.Special).ToArray(),
            ItemKind.Background => Catalog.Backgrounds,
            _ => Catalog.Skins.Where(s => !s.Starter && !s.Id.EndsWith("_none", StringComparison.Ordinal)).ToArray(),
        };

        // Con texto en el buscador se busca en toda la tienda, no solo en la pestaña.
        var items = shopFilter.Searching ? kinds.SelectMany(ItemsOf).ToArray() : ItemsOf(shopKind);
        bool Unlocked(ItemDef i) => i.Kind == ItemKind.Food ? Sim.PantryCount(i.Id) > 0 : Sim.Has(i.Id);
        shopFilter.Draw("shopfilter", items.Count(Unlocked), items.Length);

        using var child = ImRaii.Child("##shoplist", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        if (shopKind == ItemKind.Food && !shopFilter.Searching && shopFilter.Show == ListShow.All)
            FantasiaShopRow();
        var look = Service.Look();
        foreach (var item in items)
        {
            if (!shopFilter.Matches(Unlocked(item), Loc.T(item.NameKey), ShopCategory(item.Kind)))
                continue;
            using var id = ImRaii.PushId(item.Id);
            if (item.Kind == ItemKind.Background)
            {
                BgThumbButton(item.Id, new Vector2(72, 48) * S);
            }
            else
            {
                PreviewIconButton(item, 48 * S, look);
            }

            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextUnformatted(Loc.T(item.NameKey));
            if (shopFilter.Searching)
            {
                ImGui.SameLine();
                ImGui.TextColored(Dim, "· " + ShopCategory(item.Kind));
            }

            if (CanPreview(item))
            {
                ImGui.SameLine();
                if (SmallButton(Loc.T("bgprev.view")))
                    PreviewItem(item.Id);
            }

            if (item.Kind == ItemKind.Food)
                ImGui.TextColored(Dim, FoodStats(item));
            if (item.ShowsBonus)
                ImGui.TextColored(BonusColor, BonusText(item));
            if (item.Achievement != null)
            {
                var got = Sim.Has(item.Id);
                ImGui.TextColored(got ? Good : Dim, got ? Loc.T("shop.owned") : Loc.T("shop.locked", AchievementName(item.Achievement)));
            }
            else if (item.CodeOnly)
            {
                var got = Sim.Has(item.Id);
                ImGui.TextColored(got ? Good : Collector, got ? Loc.T("shop.owned") : Loc.T(item.Secret ? "shop.secret" : "shop.collector"));
            }
            else if (item.AdvPlace != null)
            {
                var got = Sim.Has(item.Id);
                ImGui.TextColored(got ? Good : Dim, got ? Loc.T("shop.owned") : Loc.T("adv.furn_only", Loc.T("adv.place." + item.AdvPlace)));
            }
            else if (item.Kind != ItemKind.Food && Sim.Has(item.Id))
            {
                ImGui.TextColored(Good, Loc.T("shop.owned"));
            }
            else
            {
                NutIcon();
                ImGui.SameLine();
                ImGui.TextColored(Sim.Profile.Nuts >= item.Price ? Gold : Bad, item.Price.ToString());
                ImGui.SameLine();
                if (SmallButton(Loc.T("shop.buy")))
                    Show(Sim.Buy(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
                if (item.Kind == ItemKind.Food)
                {
                    ImGui.SameLine();
                    if (SmallButton(Loc.T("shop.buy5")))
                        Show(Sim.Buy(item.Id, 5), Loc.T("shop.bought", Loc.T(item.NameKey)));
                    ImGui.SameLine();
                    ImGui.TextColored(Dim, Loc.T("shop.pantry", Sim.PantryCount(item.Id)));
                }
            }

            ImGui.EndGroup();
            ImGui.Spacing();
        }

        shopFilter.DrawEmpty();
    }

    private static string ShopCategory(ItemKind kind) => Loc.T(kind switch
    {
        ItemKind.Food => "shop.food",
        ItemKind.Toy => "shop.toys",
        ItemKind.Furniture => "shop.furniture",
        ItemKind.Background => "shop.backgrounds",
        _ => "shop.skins",
    });

    private static string FoodStats(ItemDef f)
    {
        if (f.Medicine)
            return Loc.T("shop.medicine_desc");
        var parts = new List<string>();
        void Add(float v, string key)
        {
            if (v != 0)
                parts.Add($"{Loc.T(key)} {(v > 0 ? "+" : string.Empty)}{v}");
        }

        Add(f.Hunger, "need.hunger");
        Add(f.Happy, "need.happy");
        Add(f.Energy, "need.energy");
        Add(f.Health, "need.health");
        Add(f.Hygiene, "need.hygiene");
        var text = string.Join(" · ", parts);
        if (f.Boost)
            text += " · " + Loc.T("shop.boost", Hours(f.CooldownHours));
        if (f.Homemade)
            text += " · " + Loc.T("shop.homemade");
        return f.Sweet ? text + " · " + Loc.T("shop.sweet") : text;
    }

    private void DrawHome()
    {
        DrawMessage();
        // Lo que ayudan los muebles a descansar (camas, sofás, cojines).
        var sleepBonus = (int)MathF.Round((Sim.SleepMultiplier - 1) * 100);
        var awakeSave = (int)MathF.Round((1 - Sim.AwakeMultiplier) * 100);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(new Vector4(0.6f, 0.7f, 1f, 1), FontAwesomeIcon.Bed.ToIconString());
        ImGui.SameLine();
        ImGui.TextColored(new Vector4(0.6f, 0.7f, 1f, 1), sleepBonus > 0 || awakeSave > 0 ? Loc.T("rest.summary", sleepBonus, awakeSave) : Loc.T("rest.none"));
        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("rest.tip"));
        BonusCount(Sim.Profile.Placed.Values);
        DecorControls();

        Section(Loc.T("home.background"), FontAwesomeIcon.Image);
        var size = new Vector2(96, 64) * S;
        var flow = new Flow(size.X);
        foreach (var bg in Catalog.Backgrounds.Where(b => Sim.Has(b.Id)))
        {
            using var id = ImRaii.PushId(bg.Id);
            flow.Next();
            var pos = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton("##bg", size))
                Sim.SetBackground(bg.Id);
            var dl = ImGui.GetWindowDrawList();
            ScenePainter.Thumbnail(dl, pos, pos + size, bg.Id, Time);
            if (Sim.Profile.Background == bg.Id)
                dl.AddRect(pos - new Vector2(2), pos + size + new Vector2(2), Vg.Col(255, 210, 80), 4, ImDrawFlags.None, 2.5f);
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T(bg.NameKey));
        }

        ImGui.TextColored(Dim, Loc.T("home.bg_tip"));

        Section(Loc.T("home.furniture"), FontAwesomeIcon.Couch);
        ImGui.TextColored(Dim, Loc.T("home.tip"));
        var owned = Catalog.Furniture.Where(f => Sim.Has(f.Id)).Concat(Finds(ItemKind.Furniture)).ToList();
        if (owned.Count == 0)
            ImGui.TextColored(Dim, Loc.T("home.empty"));
        foreach (var slot in owned.Select(f => f.Slot).Distinct().OrderBy(s => s))
        {
            ImGui.TextColored(Dim, Loc.T("slot." + slot));
            IconGrid(
                owned.Where(f => f.Slot == slot).Select(f => f.Id),
                48 * S,
                id => PlaceResult(Sim.TogglePlace(id), false),
                id => FindCatalog.IsFind(id) ? Loc.T("item." + id) + "\n" + Loc.T("find.furn_desc") : Loc.T("item." + id) + "\n" + Loc.T("furn." + id) + (Catalog.Get(id) is { ShowsBonus: true } b ? "\n" + BonusText(b) : string.Empty),
                id => Sim.HasPlaced(id) ? "check" : FindCatalog.IsFind(id) ? "star" : null);
        }
    }

    private void DrawWardrobe()
    {
        // 0 = títulos, 1-6 = partes, 7 = cara.
        var parts = new[] { SkinPart.None, SkinPart.Fur, SkinPart.Pom, SkinPart.Wings, SkinPart.Hat, SkinPart.Accessory, SkinPart.Outfit };
        var sub = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.Crown, Loc.T("wardrobe.titles")),
            (FontAwesomeIcon.Paw, Loc.T("part.Fur")),
            (FontAwesomeIcon.Circle, Loc.T("part.Pom")),
            (FontAwesomeIcon.Feather, Loc.T("part.Wings")),
            (FontAwesomeIcon.HatWizard, Loc.T("part.Hat")),
            (FontAwesomeIcon.Glasses, Loc.T("part.Accessory")),
            (FontAwesomeIcon.Tshirt, Loc.T("part.Outfit")),
            (FontAwesomeIcon.Smile, Loc.T("part.Face")),
        };
        wardrobeView = PillTabs("wardtabs", sub, wardrobeView);
        ImGui.Separator();
        DrawItemPreview();
        using var child = ImRaii.Child("##wardrobe", Vector2.Zero, false);
        if (!child)
            return;
        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);

        if (wardrobeView == 0)
        {
            foreach (var title in Catalog.Titles)
            {
                var has = Sim.Has(title.Id);
                var label = title.Id == "title_none" ? Loc.T("wardrobe.no_title") : Loc.T(title.NameKey, Sim.Pet.Name);
                if (!has)
                {
                    using (ImRaii.PushColor(ImGuiCol.Text, Dim))
                    {
                        if (ImGui.Selectable($"{label}##" + title.Id, false))
                            PreviewItem(title.Id);
                    }

                    if (ImGui.IsItemHovered())
                        UiKit.WrapTip(Loc.T("prev.tip_locked"));
                    // Cómo se consigue, debajo y partido en líneas (un Selectable no parte el texto).
                    ImGui.Indent(12 * S);
                    ImGui.TextColored(new Vector4(Dim.X, Dim.Y, Dim.Z, 0.8f), Loc.T("shop.locked", AchievementName(title.Achievement!)));
                    ImGui.Unindent(12 * S);
                    continue;
                }

                if (ImGui.Selectable(label + "##" + title.Id, Sim.TitleId == title.Id))
                    Sim.Wear(title.Id);
            }

            return;
        }

        if (wardrobeView == 7)
        {
            FantasiaBox("fantasia.face_locked");
            var faceLook = Service.Look();
            if (faceLook.Stage == Stage.Egg)
                faceLook = faceLook with { Stage = Stage.Child };
            MogTile("##facenow", faceLook, 120 * S, false, Time, MogZoom.Face);
            return;
        }

        var part = parts[wardrobeView];
        if (part == SkinPart.Wings)
        {
            FantasiaBox("fantasia.wings_locked");

            ImGui.Spacing();
        }

        var look = Service.Look();
        var size = 64 * S;
        var flow = new Flow(size);
        foreach (var skin in Catalog.SkinsFor(part).Concat(Finds(ItemKind.Skin, part)))
        {
            using var id = ImRaii.PushId(skin.Id);
            flow.Next();
            var has = Sim.Has(skin.Id);
            var pos = ImGui.GetCursorScreenPos();
            if (Bars.ItemIcon(skin.Id, size, Time, dim: !has, buttonId: "##skin", look: look, selected: Sim.SkinOf(part) == skin.Id))
            {
                if (has)
                    Sim.Wear(skin.Id);
                else if (CanPreview(skin))
                    PreviewItem(skin.Id);
            }

            if (ImGui.IsItemClicked(ImGuiMouseButton.Right) && CanPreview(skin))
                PreviewItem(skin.Id);
            if (skin.Found)
                FoundStar(pos + new Vector2(4 * S, 3 * S));
            if (ImGui.IsItemHovered())
            {
                var tip = Loc.T(skin.NameKey);
                if (skin.Found)
                    tip += "\n" + Loc.T("find.only");
                else if (!has)
                    tip += "\n" + (skin.Achievement != null ? Loc.T("shop.locked", AchievementName(skin.Achievement)) : Loc.T("wardrobe.in_shop", skin.Price));
                if (CanPreview(skin))
                    tip += "\n" + Loc.T(has ? "prev.tip_owned" : "prev.tip_locked");
                UiKit.WrapTip(tip);
            }
        }
    }

    // ---------------- Minijuegos ----------------

    private void DrawGames()
    {
        if (scrollGamesTop)
        {
            ImGui.SetScrollY(0);
            scrollGamesTop = false;
        }

        ImGui.TextWrapped(Loc.T("game.intro"));
        if (Sim.Away)
            ImGui.TextColored(Bad, Loc.T("res.Away", Sim.Pet.Name));
        else if (!Sim.CanPlayMinigame)
            ImGui.TextColored(Bad, Loc.T("game.tired", Sim.Pet.Name));
        DrawDuoSection();
        GameCard(MinigameKind.Catch, FontAwesomeIcon.Bullseye, "game.catch");
        GameCard(MinigameKind.Cups, FontAwesomeIcon.Mitten, "game.cups");
        GameCard(MinigameKind.Simon, FontAwesomeIcon.Music, "game.simon");
        GameCard(MinigameKind.Flight, FontAwesomeIcon.Feather, "game.flight");
        GameCard(MinigameKind.Fish, FontAwesomeIcon.Fish, "game.fish");
        GameCard(MinigameKind.Memory, FontAwesomeIcon.Clone, "game.memory");
        GameCard(MinigameKind.Whack, FontAwesomeIcon.HandPointer, "game.whack");
        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("game.diff_note"));
    }

    private void GameCard(MinigameKind kind, FontAwesomeIcon icon, string key)
    {
        Section(Loc.T(key), icon);
        ImGui.TextWrapped(Loc.T(key + ".desc"));
        var bests = new List<string>();
        foreach (var d in Enum.GetValues<GameDifficulty>())
        {
            Sim.Profile.GameBest.TryGetValue(Minigames.Key(kind, d), out var best);
            bests.Add($"{Loc.T("diff." + d.ToString().ToLowerInvariant())} {best}");
        }

        ImGui.TextColored(Dim, Loc.T("game.records") + "  " + string.Join("  ·  ", bests));
        using var disabled = ImRaii.Disabled(!Sim.CanPlayMinigame || games.Active != MinigameKind.None || (Duo.Active != DuoKind.None && Duo.Result == null));
        foreach (var d in Enum.GetValues<GameDifficulty>())
        {
            var col = d switch
            {
                GameDifficulty.Easy => new Vector4(0.25f, 0.5f, 0.3f, 1),
                GameDifficulty.Hard => new Vector4(0.6f, 0.2f, 0.2f, 1),
                _ => new Vector4(0.55f, 0.42f, 0.15f, 1),
            };
            using var c = ImRaii.PushColor(ImGuiCol.Button, col);
            if (ImGui.Button(Loc.T("diff." + d.ToString().ToLowerInvariant()) + "##" + key + d, new Vector2(90 * S, 0)))
            {
                games.Start(kind, d);
                Service.Sounds.Play(SoundCue.Click);
            }

            ImGui.SameLine();
        }

        ImGui.NewLine();
    }

    // ---------------- Colección de hallazgos ----------------

    private void DrawCollection()
    {
        var visited = Sim.Profile.VisitedMaps;
        var found = Sim.Profile.Owned.Count(FindCatalog.IsFind);
        ImGui.TextWrapped(Loc.T("find.intro", Sim.Pet.Name));
        ImGui.TextColored(Gold, Loc.T("find.summary", found, visited.Count * FindCatalog.PerMap, Sim.CompletedMaps, visited.Count));
        if (Service.CurrentMap != 0)
            ImGui.TextColored(Dim, Loc.T("find.here", FindCatalog.MapName(Service.CurrentMap), FindCatalog.PerMap - Sim.Missing(Service.CurrentMap), FindCatalog.PerMap));
        ImGui.Separator();

        using var child = ImRaii.Child("##collection", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        if (visited.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("find.none"));
            return;
        }

        var look = Service.Look();
        var size = 40 * S;
        var maps = visited.Select(m => (Map: m, Name: FindCatalog.MapName(m))).OrderByDescending(m => m.Map == Service.CurrentMap).ThenBy(m => m.Name, StringComparer.CurrentCulture);
        foreach (var (map, name) in maps)
        {
            using var id = ImRaii.PushId((int)map);
            var have = FindCatalog.PerMap - Sim.Missing(map);
            ImGui.TextColored(map == Service.CurrentMap ? Gold : have == FindCatalog.PerMap ? Good : ImGui.GetStyle().Colors[(int)ImGuiCol.Text], $"{name}  ({have}/{FindCatalog.PerMap})");
            for (var i = 0; i < FindCatalog.PerMap; i++)
            {
                if (i > 0)
                    ImGui.SameLine();
                var itemId = FindCatalog.Id(map, i);
                if (Sim.Has(itemId))
                {
                    Bars.ItemIcon(itemId, size, Time, buttonId: "##f" + i, look: look);
                    if (ImGui.IsItemHovered())
                        UiKit.WrapTip(Loc.T("item." + itemId));
                }
                else
                {
                    var pos = ImGui.GetCursorScreenPos();
                    ImGui.Dummy(new Vector2(size));
                    var dl = ImGui.GetWindowDrawList();
                    dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(255, 255, 255, 12), 6 * S);
                    dl.AddRect(pos, pos + new Vector2(size), Vg.Col(255, 255, 255, 35), 6 * S, ImDrawFlags.None, 1);
                    var q = ImGui.CalcTextSize("?");
                    dl.AddText(pos + ((new Vector2(size) - q) / 2), Vg.Col(255, 255, 255, 90), "?");
                    if (ImGui.IsItemHovered())
                        UiKit.WrapTip(Loc.T("find.missing_" + ((FindKind)i).ToString().ToLowerInvariant()));
                }
            }

            ImGui.Spacing();
        }
    }

    // ---------------- Logros ----------------

    private void DrawAchievements()
    {
        var total = AchievementList.All.Length;
        ImGui.TextColored(Gold, Loc.T("achv.summary", Service.Achievements.UnlockedCount, total));
        Bars.Progress(Service.Achievements.UnlockedCount / (float)total, new Vector2(ImGui.GetContentRegionAvail().X, 10 * S), Vg.Col(240, 200, 80));

        DrawItemPreview();
        Section(Loc.T("achv.album"), FontAwesomeIcon.BookOpen);
        DrawAlbum();
        ImGui.Separator();
        achvFilter.Draw("achvfilter", Service.Achievements.UnlockedCount, total, Loc.T("filter.search_achv"));

        using var child = ImRaii.Child("##achvlist", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        var medal = 36 * S;
        var textWidth = Math.Max(120 * S, ImGui.GetContentRegionAvail().X - medal - ImGui.GetStyle().ItemSpacing.X);
        foreach (var a in AchievementList.All)
        {
            using var id = ImRaii.PushId(a.Id);
            var unlocked = Service.Achievements.IsUnlocked(a.Id);
            var secret = a.Hidden && !unlocked;
            if (!achvFilter.Matches(unlocked, secret ? Loc.T("achv.hidden") : Loc.T(a.NameKey), secret ? null : Loc.T(a.DescKey), secret ? null : string.Join(" ", Catalog.RewardsOf(a.Id).Select(r => Loc.T(r.NameKey, Sim.Pet.Name)))))
                continue;
            AchievementToast.Medal(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos() + new Vector2(medal / 2), (medal / 2) - (1 * S), a, !unlocked);
            ImGui.Dummy(new Vector2(medal));
            ImGui.SameLine();
            ImGui.BeginGroup();
            using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + textWidth);
            ImGui.TextColored(unlocked ? AchievementToast.TierColor(a.Tier) : Dim, secret ? Loc.T("achv.hidden") : Loc.T(a.NameKey));
            using (ImRaii.PushColor(ImGuiCol.Text, Dim))
                ImGui.TextWrapped(secret ? Loc.T("achv.hidden_desc") : Loc.T(a.DescKey));
            if (!secret)
            {
                var (cur, goal) = a.Progress(Sim.Data);
                if (goal > 1 && !unlocked)
                    Bars.Progress(cur / (float)goal, new Vector2(Math.Min(200 * S, textWidth * 0.6f), 8 * S), Vg.Col(120, 170, 240), $"{cur}/{goal}");
                var rewards = Catalog.RewardsOf(a.Id).Select(r => r.Kind == ItemKind.Title ? Loc.T(r.NameKey, Sim.Pet.Name) : Loc.T(r.NameKey)).ToList();
                if (rewards.Count > 0)
                {
                    using (ImRaii.PushColor(ImGuiCol.Text, unlocked ? Good : new Vector4(0.85f, 0.75f, 0.5f, 1)))
                        ImGui.TextWrapped(Loc.T("achv.reward", string.Join(", ", rewards)));
                    var see = Catalog.RewardsOf(a.Id).FirstOrDefault(CanPreview);
                    if (see != null && SmallButton(Loc.T("prev.reward")))
                        PreviewItem(see.Id);
                }
            }

            ImGui.EndGroup();
            ImGui.Spacing();
        }

        achvFilter.DrawEmpty();
    }

    private void DrawAlbum()
    {
        var size = new Vector2(56, 70) * S;
        var flow = new Flow(size.X);
        foreach (var form in AlbumForms)
        {
            flow.Next();
            var got = Sim.Profile.FormsRaised.Contains(form);
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(pos, pos + size, Vg.Col(255, 255, 255, 15), 6);
            if (got)
            {
                var pose = MogPose.Neutral;
                pose.Eyes = Eyes.Happy;
                pose.Sway = MathF.Sin(Time + (int)form) * 0.2f;
                dl.PushClipRect(pos, pos + size, true);
                MogPainter.Draw(new Vg(dl, pos + new Vector2(size.X / 2, size.Y - (6 * S)), 0.42f * S), MogLook.Default with { Form = form, Ascended = Sim.Profile.FormsAscended?.Contains(form) ?? false }, pose, Time);
                dl.PopClipRect();
            }
            else
            {
                var q = ImGui.CalcTextSize("?");
                dl.AddText(pos + ((size - q) / 2), Vg.Col(255, 255, 255, 90), "?");
            }

            if (ImGui.IsItemHovered())
                UiKit.WrapTip(got ? (Sim.Profile.FormsAscended?.Contains(form) ?? false) ? Loc.T("form.ascended", Loc.T("form." + form)) : Loc.T("form." + form) : Loc.T("achv.album_unknown"));
        }
    }

    // ---------------- Ayudantes ----------------

    private void IconGrid(IEnumerable<string> ids, float size, Action<string> onClick, Func<string, string> tooltip, Func<string, string?>? badge)
    {
        var flow = new Flow(size);
        var any = false;
        foreach (var id in ids)
        {
            any = true;
            flow.Next();
            var pos = ImGui.GetCursorScreenPos();
            if (Bars.ItemIcon(id, size, Time, buttonId: "##grid" + id))
                onClick(id);
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(tooltip(id));
            if (badge?.Invoke(id) is { } b)
                Badge(pos, size, b);
        }

        if (!any)
            ImGui.Dummy(Vector2.Zero);
    }



    /// <summary>Aviso de que el aspecto está fijo, con el botón para usar una Poción de fantasía.</summary>
    private void FantasiaBox(string whatKey)
    {
        ImGui.TextColored(Dim, Loc.T(whatKey));
        var potions = Sim.Profile.FantasiaPotions;
        if (potions > 0)
        {
            using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.45f, 0.3f, 0.6f, 1)))
            {
                if (IconButton(FontAwesomeIcon.Flask, Loc.T("fantasia.use", potions)))
                    StartFantasia();
            }
        }
        else
        {
            ImGui.TextColored(new Vector4(0.75f, 0.6f, 0.95f, 1), Loc.T("fantasia.need", SimFantasiaPrice));
            if (IconButton(FontAwesomeIcon.Eye, Loc.T("fantasia.try")))
                StartFantasia();
        }

        ImGui.Spacing();
    }

    private static int SimFantasiaPrice => PetSim.FantasiaPrice;

    /// <summary>Fila de la Poción de fantasía en la tienda (arriba de la comida).</summary>
    private void FantasiaShopRow()
    {
        var pos = ImGui.GetCursorScreenPos();
        var size = 48 * S;
        ImGui.Dummy(new Vector2(size));
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(255, 255, 255, 18), 6 * S);
        var v = new Vg(dl, pos + new Vector2(size / 2, size * 0.58f), size / 40f);
        var glass = Vg.Col(200, 170, 255, 200);
        v.Circle(0, 4, 11, glass, MogPainter.Line, 1.4f);
        v.Ellipse(0, 7, 9, 6, Vg.Hsv(0.78f + (MathF.Sin(Time) * 0.05f), 0.6f, 0.95f, 230));
        v.Rect(-3.5f, -13, 3.5f, -5, glass, MogPainter.Line, 1.2f);
        v.Rect(-4.5f, -16, 4.5f, -12, Vg.Col(160, 110, 70), MogPainter.Line, 1.2f);
        v.Star(6, -2, 2.5f + MathF.Sin(Time * 4), Vg.Col(255, 255, 255, 220), Time);
        v.Circle(-4, 2, 2, Vg.Col(255, 255, 255, 150));
        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextColored(new Vector4(0.8f, 0.65f, 1f, 1), Loc.T("fantasia.name"));
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + Math.Max(150 * S, ImGui.GetContentRegionAvail().X)))
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("fantasia.desc"));
        NutIcon();
        ImGui.SameLine();
        ImGui.TextColored(Sim.Profile.Nuts >= PetSim.FantasiaPrice ? Gold : Bad, PetSim.FantasiaPrice.ToString());
        ImGui.SameLine();
        if (SmallButton(Loc.T("shop.buy") + "##fantasia"))
            Show(Sim.BuyFantasia(), Loc.T("shop.bought", Loc.T("fantasia.name")));
        ImGui.SameLine();
        ImGui.TextColored(Dim, Loc.T("fantasia.have", Sim.Profile.FantasiaPotions));
        if (Sim.Profile.FantasiaPotions > 0)
        {
            ImGui.SameLine();
            if (SmallButton(Loc.T("fantasia.use_short")))
                StartFantasia();
        }

        ImGui.EndGroup();
        ImGui.Separator();
    }
    /// <summary>Marca en la esquina de un icono: "check" (puesto), "star" (hallazgo) o un texto corto ("x3").</summary>
    private static void Badge(Vector2 pos, float size, string b)
    {
        var dl = ImGui.GetWindowDrawList();
        var icon = b switch
        {
            "check" => FontAwesomeIcon.Check,
            "star" => FontAwesomeIcon.Star,
            _ => (FontAwesomeIcon?)null,
        };
        using var font = icon != null ? ImRaii.PushFont(UiBuilder.IconFont) : null;
        var text = icon?.ToIconString() ?? b;
        var ts = ImGui.CalcTextSize(text);
        var at = pos + new Vector2(size - ts.X - 4, size - ts.Y - 2);
        dl.AddRectFilled(at - new Vector2(2, 0), at + ts + new Vector2(2, 0), Vg.Col(0, 0, 0, 140), 4);
        dl.AddText(at, icon == FontAwesomeIcon.Star ? Vg.Col(255, 225, 110) : icon == FontAwesomeIcon.Check ? Vg.Col(140, 230, 140) : Vg.Col(255, 240, 200), text);
    }

    /// <summary>Estrellita dorada de «hallazgo» en la esquina de un cuadro.</summary>
    private static void FoundStar(Vector2 at)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        ImGui.GetWindowDrawList().AddText(at, Vg.Col(255, 225, 110), FontAwesomeIcon.Star.ToIconString());
    }
    private static string AchievementName(string id)
        => AchievementList.ById.TryGetValue(id, out var a) && a.Hidden ? Loc.T("achv.hidden") : Loc.T("achv." + id);

    private static string FormatAge(double hours)
        => hours < 1 ? $"{Math.Floor(hours * 60)} min" : hours < 48 ? $"{hours:0.#} h" : $"{hours / 24:0.#} d";



    /// <summary>Cuántos objetos con bono hay puestos (de dos) y lo que da cada uno ahora.</summary>
    private void BonusCount(System.Collections.Generic.IEnumerable<string> placed)
    {
        var active = BonusRules.Active(placed);
        var text = Loc.T("bonus.count", active.Count, BonusRules.MaxItems);
        if (active.Count >= 2)
            text += " · " + Loc.T("bonus.pair", $"{BonusRules.Loss(active.Count) * 100:0}");
        ImGui.TextColored(BonusColor, text);
        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("bonus.count_tip", BonusRules.MaxItems));
    }
    /// <summary>Si no se ha podido poner un objeto porque ya hay dos con bono, lo explica.</summary>
    private void PlaceResult(bool ok, bool garden)
    {
        if (ok)
            return;
        message = Loc.T(garden ? "bonus.limit_garden" : "bonus.limit_home", BonusRules.MaxItems);
        messageUntil = DateTime.UtcNow.AddSeconds(5);
    }
    private void Show(ActionResult result, string? okText = null)
    {
        if (result == ActionResult.Ok && okText == null)
            return;
        message = result == ActionResult.Ok ? okText
            : result == ActionResult.BoostCooldown ? Loc.T("res.BoostCooldown", Sim.Pet.Name, WaitText(Sim.BoostCooldownLeft))
            : Loc.T("res." + result, Sim.Pet.Name);
        messageUntil = DateTime.UtcNow.AddSeconds(4);
    }

    /// <summary>Nombre y cantidad de una comida; en las bebidas de energía, también cuánto falta para poder tomarla.</summary>
    private string FoodTip(string id)
    {
        var tip = $"{Loc.T("item." + id)} x{Sim.PantryCount(id)}";
        var left = Sim.BoostCooldownLeft;
        if (Catalog.Get(id) is { Boost: true })
            tip += "\n" + (left > TimeSpan.Zero ? Loc.T("food.boost_wait", WaitText(left)) : Loc.T("food.boost_ready"));
        return tip;
    }

    private static string WaitText(TimeSpan left) => $"{(int)left.TotalHours}:{left.Minutes:00}";

    /// <summary>«5 h 12 min 08 s» (o «12 min 08 s» si falta menos de una hora).</summary>
    private static string ResetText(TimeSpan left) => left.TotalHours >= 1 ? $"{(int)left.TotalHours} h {left.Minutes:00} min {left.Seconds:00} s" : $"{left.Minutes} min {left.Seconds:00} s";

    /// <summary>«30 min», «1,5 h», «24 h».</summary>
    private static string Hours(float h)
    {
        if (h < 1)
            return $"{(int)MathF.Round(h * 60)} min";
        var culture = Loc.Current == Language.Spanish ? new System.Globalization.CultureInfo("es-ES") : System.Globalization.CultureInfo.InvariantCulture;
        return h.ToString("0.#", culture) + " h";
    }

    private void DrawMessage()
    {
        if (message != null && DateTime.UtcNow < messageUntil)
            ImGui.TextColored(new Vector4(1f, 0.85f, 0.55f, 1), message);
        else
            ImGui.TextColored(Dim, " ");
    }
}
