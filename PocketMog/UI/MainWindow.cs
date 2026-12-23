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
    private const int CareTab = 0;
    private const int ShopTab = 1;
    private const int HomeTab = 2;
    private const int GardenTab = 3;
    private const int AdventureTab = 4;
    private const int WardrobeTab = 5;
    private const int GamesTab = 6;
    private const int CollectionTab = 7;
    private const int DailyTab = 8;
    private const int TownTab = 9;

    /// <summary>Menús en el orden en que se ven: primero el moogle, luego lo que hacéis fuera y al final lo del día y lo conseguido.</summary>
    private static readonly (int Id, FontAwesomeIcon Icon, string Key)[] Tabs =
    {
        (CareTab, FontAwesomeIcon.Heart, "tab.care"),
        (WardrobeTab, FontAwesomeIcon.Tshirt, "tab.wardrobe"),
        (HomeTab, FontAwesomeIcon.Couch, "tab.home"),
        (ShopTab, FontAwesomeIcon.Store, "tab.shop"),
        (GamesTab, FontAwesomeIcon.Gamepad, "tab.games"),
        (AdventureTab, FontAwesomeIcon.Compass, "tab.adventure"),
        (GardenTab, FontAwesomeIcon.Seedling, "tab.garden"),
        (TownTab, FontAwesomeIcon.Home, "town.tab"),
        (DailyTab, FontAwesomeIcon.CalendarCheck, "tab.daily"),
        (CollectionTab, FontAwesomeIcon.Gem, "tab.collection"),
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
    private readonly SceneZoom roomZoom = new() { CanDrag = true };
    private ItemKind shopKind = ItemKind.Food;
    private int wardrobeView = 1;
    private int collectionSub;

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
        UiKit.Transparency = Config.WindowTransparency;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = Vector2.Min(new Vector2(820, 600), fit), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
        // Con una partida en marcha, un clic perdido tampoco arrastra la ventana.
        Flags = InGame ? Flags | ImGuiWindowFlags.NoMove : Flags & ~ImGuiWindowFlags.NoMove;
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

    public void StopGames()
    {
        games.Stop();
        StopFishing();
        ResetScenes();
    }

    /// <summary>Otra partida (moogle nuevo, copia recuperada u otro personaje): el pueblo y la granja empiezan de cero, sin nada a medias de la anterior.</summary>
    private void ResetScenes()
    {
        townView = null;
        farmView = null;
        concert = null;
        puzzle = null;
        voyage = null;
        rest = null;
        Sim.Sea.Moor();
        giftFor = null;
        atlasOpen = false;
        Sim.Town.News.Clear();
        Sim.Farm.News.Clear();
    }

    public override void OnClose()
    {
        games.Stop();
        Service.Save();
    }

    /// <summary>Solo con el personaje dentro del juego: en el menú o la selección de personaje no sale.</summary>
    public override bool DrawConditions() => Plugin.InGame;

    /// <summary>Proporción más alta que puede tener la escena del lago, los bosques y los juegos del huerto.</summary>
    private const float CoreRatio = 4 / 3f;

    public override void Draw()
    {
        var now = DateTime.UtcNow;
        var dt = (float)Math.Clamp((now - lastFrame).TotalSeconds, 0, 0.1);
        lastFrame = now;

        if (!Sim.Pet.Created || fantasia)
        {
            WindowBack();
            DrawCreate();
            return;
        }

        WindowBack();
        mainRect = (ImGui.GetWindowPos(), ImGui.GetWindowPos() + ImGui.GetWindowSize());
        var headerY = ImGui.GetCursorScreenPos().Y;
        BeamStart("header");
        ImGui.Indent(HeaderPad * S);
        DrawHeader();
        ImGui.Unindent(HeaderPad * S);
        BeamEnd("header", headerY);

        // Tres columnas: el menú, siempre en el mismo sitio; el moogle con sus barras; y la pantalla elegida.
        var all = ImGui.GetContentRegionAvail().X;
        var body = ImGui.GetCursorScreenPos();
        var tiles = MainTiles();
        var navWidth = NavWidth(tiles);
        var tabBefore = tab;
        tab = Tabs[NavColumn("mainnav", tiles, Math.Max(0, Array.FindIndex(Tabs, x => x.Id == tab)), navWidth)].Id;
        ImGui.SameLine(0, 9 * S);

        // La escena se encoge con la ventana para que la pantalla de la derecha tenga sitio. Mientras se juega o se decora en ella, se agranda.
        var free = all - navWidth - (20 * S);
        // La casa es más ancha que alta y los minijuegos tienen su propio tamaño: nunca encogen la escena al empezar.
        // En los juegos del huerto la escena nunca encoge: se queda igual de ancha o crece.
        // En el lago la escena mide lo mismo se esté pescando o no: al darle a «¡A pescar!» no tiene que cambiar nada de sitio.
        if (fishing != null && !OnLake)
            StopFishing();
        if (hunting != null && !InWoods)
            StopHunting();
        if (voyage != null && !TownOnScreen)
            EndVoyage();
        if (rest != null && !RestOnScreen)
            EndRest();
        // Con el juego en grande, la pantalla de la derecha no está: si la partida ha acabado y se elige otra del menú, se cierra el juego.
        if (games.Result != null && Config.GamesBig && tab != tabBefore)
            games.Stop();
        var playing = games.Active != MinigameKind.None;
        var lake = !playing && (LakeOnScreen || WoodsOnScreen || (tab == GardenTab && gardenView is { GameActive: true }));
        var arranging = decorating || gardenArranging;
        var gameWidth = Math.Min(Math.Clamp(all * 0.46f, 300 * S, 440 * S), Math.Max(200 * S, free - (230 * S)));
        var wideWidth = Math.Clamp(Math.Min(free * 0.4f, free - (400 * S)), 190 * S, 600 * S);
        var gameSize = GameSceneSize(all, free, wideWidth);
        var leftWidth = playing
            ? gameSize.X
            : lake
                ? Math.Max(gameWidth, wideWidth)
                : arranging
                    ? Math.Min(600 * S, Math.Max(200 * S, free - (250 * S)))
                    : wideWidth;
        // En la torre la escena también mide siempre lo mismo, se esté peleando o no.
        if (TowerOnScreen)
            leftWidth = gameSize.X;
        var sceneSize = playing || TowerOnScreen ? gameSize : new Vector2(leftWidth, lake ? Math.Max(leftWidth / ScenePainter.WideRatio, Math.Min(leftWidth / CoreRatio, Math.Min(290 * S, ImGui.GetContentRegionAvail().Y - (5 * ((25 * S) + ImGui.GetStyle().ItemSpacing.Y)) - (170 * S)))) : leftWidth / ScenePainter.WideRatio);

        // El huerto en grande: la escena se queda con casi todo el ancho y la pantalla de la derecha, con lo justo para sus botones.
        // Si sobra alto debajo de las barras, también crece hacia abajo. Mide lo mismo jugando, decorando o sin hacer nada.
        if (!playing && ((tab == GardenTab && Config.GardenBig) || ((TownOnScreen || FarmOnScreen) && Config.TownBig) || AwayOnScreen || (TownOnScreen && (puzzle != null || ((Village.Talk.Open || concert != null) && leftWidth < 380 * S)))))
        {
            leftWidth = Math.Max(leftWidth, free - Math.Clamp(free * 0.29f, 255 * S, 360 * S));
            var bars = (5 * ((25 * S) + ImGui.GetStyle().ItemSpacing.Y)) + (76 * S) + (AwayOnScreen ? VoyageRow : 0);
            sceneSize = new Vector2(leftWidth, Math.Clamp(ImGui.GetContentRegionAvail().Y - bars, leftWidth / ScenePainter.WideRatio, leftWidth / ((puzzle != null && TownOnScreen) || AwayOnScreen ? 1.25f : 1.6f)));
        }

        // Las demás escenas en grande: la casa, la torre, el lago, los bosques y los minijuegos.
        var broad = Math.Max(leftWidth, free - Math.Clamp(free * 0.29f, 255 * S, 360 * S));
        towerCanGrow = broad > leftWidth * 1.05f;
        var gameBig = playing && Config.GamesBig;
        if (gameBig)
        {
            sceneSize = BigGameSize(free);
            leftWidth = free;
        }
        else if (!playing && Config.HomeBig && HomeOnScreen)
        {
            leftWidth = broad;
            sceneSize = new Vector2(broad, broad / ScenePainter.WideRatio);
        }
        else if (TowerOnScreen && Config.TowerBig && towerCanGrow)
        {
            // Debajo tienen que caber la vida, los PM, el Límite y los botones del combate.
            leftWidth = broad;
            var under = (3 * (ImGui.GetFontSize() + (10 * S) + ImGui.GetStyle().ItemSpacing.Y)) + (2 * (GameButtonHeight + ImGui.GetStyle().ItemSpacing.Y)) + (34 * S);
            sceneSize = new Vector2(broad, Math.Clamp(ImGui.GetContentRegionAvail().Y - under, broad / 1.82f, broad / 1.45f));
        }
        else if (!playing && Config.WildBig && (LakeOnScreen || WoodsOnScreen))
        {
            leftWidth = broad;
            var under = (5 * ((25 * S) + ImGui.GetStyle().ItemSpacing.Y)) + (170 * S);
            sceneSize = new Vector2(broad, Math.Clamp(ImGui.GetContentRegionAvail().Y - under, broad / ScenePainter.WideRatio, broad / CoreRatio));
        }

        // Con el ratón sobre la escena, la rueda hace zoom y no mueve la columna.
        var wheelZoom = roomZoom.Hovered || (tab == GardenTab && rest == null && gardenView?.Zoom.Hovered == true) || (TownOnScreen && Village.Hovered) || (FarmOnScreen && FarmScene.Hovered);
        using (var left = ImRaii.Child("##left", new Vector2(leftWidth, 0), false, ImGuiWindowFlags.NoScrollbar | (wheelZoom ? ImGuiWindowFlags.NoScrollWithMouse : ImGuiWindowFlags.None)))
        {
            if (left)
            {
                using var wrapLeft = ImRaii.TextWrapPos(0);
                DrawLeft(leftWidth, sceneSize, dt);
            }
        }

        if (gameBig)
        {
            if (InGame)
                LockRest(new Vector2(body.X, headerY), body, navWidth, ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), false);
            return;
        }

        ImGui.SameLine(0, 11 * S);
        using (var right = ImRaii.Child("##right", Vector2.Zero, false))
        {
            if (right)
            {
                using var wrapRight = ImRaii.TextWrapPos(0);
                ImGui.SetScrollX(0);
                DrawTabs();
            }
        }

        if (InGame)
            LockRest(new Vector2(body.X, headerY), body, navWidth, ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
    }

    // ---------------- Cabecera y escena ----------------

    /// <summary>Margen de la cabecera dentro de su viga, a cada lado.</summary>
    private const float HeaderPad = 5;

    /// <summary>Nombres cortos de los botones de la cabecera, para cuando caben.</summary>
    private static readonly string[] HeadIcons = { "ui.head_guide", "ui.head_news", "ui.head_party", "ui.head_mini", "tab.settings" };

    /// <summary>Los botones de la cabecera llevan su nombre.</summary>
    private bool headNames;

    /// <summary>Botón de la cabecera: el dibujo, con su nombre si cabe, y la explicación al señalarlo.</summary>
    private bool HeadButton(FontAwesomeIcon icon, string id, string name, string tip)
    {
        if (!headNames)
            return IconOnly(icon, id, tip);
        var clicked = IconButton(icon, Loc.T(name) + "##" + id);
        if (ImGui.IsItemHovered())
            WrapTip(tip);
        return clicked;
    }

    private void DrawHeader()
    {
        var p = Sim.Pet;
        var style = ImGui.GetStyle();
        var sp = style.ItemSpacing.X;
        var avail = ImGui.GetContentRegionAvail().X - (HeaderPad * S);

        // Lo de la izquierda: nombre (grande) y fase · forma · personalidad · edad.
        var form = p.Stage is Stage.Adult or Stage.Teen ? " · " + FormText.Name(p.Form, p.Ascended && p.Stage == Stage.Adult) : string.Empty;
        var info = $"{Loc.T("stage." + p.Stage)}{form} · {Loc.T("pers." + p.Personality)} · {Loc.T("ui.age", FormatAge(p.AgeHours))}";
        var nameW = SignWidth(Service.DisplayName);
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
        var veilW = 62 * S;
        var right = money + buttons + (showClocks ? clockW : 0) + veilW + (14 * S);

        // Con sitio de sobra, los botones llevan su nombre al lado del dibujo.
        var labels = HeadIcons.Sum(k => ImGui.CalcTextSize(Loc.T(k)).X + (6 * S));

        // Si no cabe todo en una línea: primero los relojes pasan a ser solo el icono (con la hora en el tooltip);
        // si aún no cabe, la parte de la derecha baja a su propia línea.
        var compactClocks = showClocks && leftW + right + (20 * S) > avail;
        if (compactClocks)
            right -= ImGui.CalcTextSize(clocks).X + sp;
        var ownLine = leftW + right + (20 * S) > avail;
        headNames = right + labels + (ownLine ? 4 * S : leftW + (20 * S)) <= avail;
        if (headNames)
            right += labels;

        NameSign(Service.DisplayName);
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        using (ImRaii.TextWrapPos(ownLine ? 0 : ImGui.GetCursorPosX() + Math.Max(60 * S, avail - right - nameW - (24 * S))))
            ImGui.TextColored(Dim, info);
            AscendTip(p);

        if (ownLine)
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, avail - right));
        else
            ImGui.SameLine(Math.Max(ImGui.GetCursorPosX(), ImGui.GetWindowContentRegionMax().X - (HeaderPad * S) - right));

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

        // Transparencia de las ventanas, al lado de la hora.
        if (TransparencySlider(veilW, Loc.T("ui.veil_tip", (int)MathF.Round(Transparency * 100)), out var veilDone))
            Config.WindowTransparency = Transparency;
        if (veilDone)
            Config.Save();
        ImGui.SameLine(0, 14 * S);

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
        if (HeadButton(FontAwesomeIcon.CompressAlt, "mini", "ui.head_mini", Loc.T("ui.reduce_tip")))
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
        if (UiKit.Button(Loc.Current == Language.Spanish ? "ES##lang" : "EN##lang"))
        {
            Loc.Current = other;
            Config.Language = other;
            Config.Save();
        }

        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("ui.lang_tip"));
        ImGui.SameLine();
        if (HeadButton(FontAwesomeIcon.Cog, "settings", "tab.settings", Loc.T("ui.settings_tip")))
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
            if (HeadButton(FontAwesomeIcon.Newspaper, "news", "ui.head_news", tip))
                plugin.NewsWindow.Show();
        }
    }
    /// <summary>Icono de información: abre la guía. Parpadea en dorado hasta que se abre por primera vez.</summary>
    private void GuideButton()
    {
        var news = plugin.GuideWindow.News.Count > 0;
        var fresh = news || !Config.GuideSeen;
        var pulse = fresh ? 0.6f + (0.4f * MathF.Sin(Time * 5)) : 0;
        using (ImRaii.PushColor(ImGuiCol.Text, new Vector4(1f, 0.85f, 0.3f, 1), fresh))
        using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.55f, 0.42f, 0.1f, pulse), fresh))
        {
            if (HeadButton(FontAwesomeIcon.InfoCircle, "guide", "ui.head_guide", Loc.T(news ? "guide.button_news" : fresh ? "guide.button_new" : "guide.button")))
                plugin.GuideWindow.Show();
        }
    }
    private void DrawLeft(float width, Vector2 sceneSize, float dt)
    {
        nowAtLeft = false;
        var sceneTop = ImGui.GetCursorScreenPos();
        if (games.Active != MinigameKind.None)
        {
            if (games.Result == null)
                Service.MarkBusy();
            // En grande, si sobra ancho, el juego va centrado.
            var side = Config.GamesBig ? Math.Max(0, (width - sceneSize.X) / 2) : 0;
            sceneTop.X += side;
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + side);
            games.Draw(sceneSize, dt);
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + side);
            GameButtons(sceneSize.X);
            if (Config.GamesBig)
            {
                PictureFrame(ImGui.GetWindowDrawList(), sceneTop, sceneTop + sceneSize);
                return;
            }
        }
        else if (tab == GardenTab)
        {
            DrawGardenScene(sceneSize, dt);
        }
        else if (TowerOnScreen)
        {
            DrawTowerScene(sceneSize, dt);
        }
        else if (TownOnScreen)
        {
            DrawVillageScene(sceneSize, dt);
        }
        else if (FarmOnScreen)
        {
            DrawFarmScene(sceneSize);
        }
        else if (LakeOnScreen)
        {
            DrawLakeScene(sceneSize, dt);
        }
        else if (WoodsOnScreen)
        {
            DrawWoodsScene(sceneSize, dt);
        }
        else
        {
            // En el modo decorar no hay zoom ni caricias: los clics son para mover muebles.
            if (tab != HomeTab)
                decorating = false;
            var sceneMin = ImGui.GetCursorScreenPos();
            var petted = RoomView.Draw(plugin, sceneSize, true, 1.5f * sceneSize.Y / 330f, "##room", decorating ? null : roomZoom);
            // Al pulsar, la escena se queda con el clic: sin esto, justo en ese momento el botón creería que el ratón no está encima.
            var overScene = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
            var overBig = HomeOnScreen && BigToggle(sceneMin, sceneSize, overScene, Config.HomeBig, "home", null, () => Config.HomeBig = !Config.HomeBig);
            if (overBig || bigHeld)
                petted = false;
            if (bigHeld && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
                bigHeld = false;
            if (decorating)
                DecorOverlay(sceneMin, sceneSize, overBig);
            else if (!Sim.IsEgg && !Sim.Away && TownExit(sceneMin, sceneSize, overScene, HomeOnScreen ? ImGui.GetTextLineHeight() + (13 * S) : 0))
                petted = false;
            if (petted && !decorating)
                Show(Sim.Caress());
        }

        PictureFrame(ImGui.GetWindowDrawList(), sceneTop, sceneTop + sceneSize);
        ImGui.Spacing();
        if (TowerOnScreen && TowerPanel(width))
            return;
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
        var heart = ImGui.GetTextLineHeight() * 1.3f;
        var love = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(heart * 5, heart));
        NeedPainter.Hearts(ImGui.GetWindowDrawList(), love, heart, Enumerable.Range(0, 5).Count(i => p.Affection >= ((i + 1) * 20) - 10), 5, Time);
        ImGui.SameLine();
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((heart - ImGui.GetTextLineHeight()) / 2));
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

        NowLeft(width);
    }

    // ---------------- Pestañas ----------------

    private void DrawTabs()
    {
        // Al salir del huerto se apagan «probar adorno» y «mover adornos» (si no, siguen puestos al volver).
        if (tab != GardenTab)
        {
            gardenTry = null;
            gardenArranging = false;
        }

        // Peleando en la torre hace falta el sitio para las órdenes.
        if (towerFight == null)
            PageHeader();

        using var child = ImRaii.Child("##tabbody", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        switch (tab)
        {
            case CareTab:
                DrawCare();
                break;
            case ShopTab:
                DrawShop();
                break;
            case HomeTab:
                DrawHome();
                break;
            case GardenTab:
                DrawGarden();
                break;
            case AdventureTab:
                DrawAdventure();
                break;
            case WardrobeTab:
                DrawWardrobe();
                break;
            case GamesTab:
                DrawGames();
                break;
            case CollectionTab:
                DrawCollection();
                break;
            case DailyTab:
                DrawDailies();
                break;
            default:
                DrawTown();
                break;
        }
    }

    /// <summary>Objetos encontrados en mapas de un tipo.</summary>
    private IEnumerable<ItemDef> Finds(ItemKind kind, SkinPart part = SkinPart.None)
        => Sim.Profile.Owned.Where(FindCatalog.IsFind).OrderBy(id => id, StringComparer.Ordinal).Select(Catalog.Get).OfType<ItemDef>().Where(i => i.Kind == kind && (part == SkinPart.None || i.Part == part));

    /// <summary>
    /// Los botones de «Cuidados», cada uno con su dibujo animado y el nombre al lado. Todos miden lo mismo (lo que ocupa el
    /// texto más largo, contando «Apagar la luz» y «Despertar»), así ninguno cambia de tamaño al pulsarlo. Van en una, dos o
    /// cuatro columnas según el hueco.
    /// </summary>
    private void CareTiles(float size)
    {
        var medicine = Sim.PantryCount("medicine");
        var tiles = new (string Label, Action<Vg, float> Paint, Func<ActionResult> Do)[]
        {
            (Loc.T("act.clean"), CarePainter.Bath, Sim.Clean),
            (Loc.T("act.pet"), CarePainter.Pet, Sim.Caress),
            Sim.Pet.Sleeping ? (Loc.T("act.wake"), CarePainter.Sun, Sim.ToggleSleep) : (Loc.T("act.sleep"), CarePainter.Moon, Sim.ToggleSleep),
            (Loc.T("act.medicine") + $" x{medicine}", CarePainter.Medicine, () => medicine > 0 ? Sim.Feed("medicine") : ActionResult.NoItem),
        };
        var longest = tiles.Select(x => x.Label).Append(Loc.T("act.wake")).Append(Loc.T("act.sleep")).Append(Loc.T("act.medicine") + " x99").Max(x => ImGui.CalcTextSize(x).X);
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var avail = ImGui.GetContentRegionAvail().X;
        var width = Math.Min(avail, size + longest + (12 * S));
        var fit = (int)((avail + gap) / (width + gap));
        var cols = fit >= 4 ? 4 : fit >= 2 ? 2 : 1;
        for (var i = 0; i < tiles.Length; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine();
            var (label, paint, act) = tiles[i];
            var pos = ImGui.GetCursorScreenPos();
            bool pressed;
            // Tras una caricia el botón se apaga y cuenta los segundos hasta la siguiente.
            var wait = i == 1 ? Sim.CaressWait : 0;
            using var off = ImRaii.Disabled(wait > 0);
            if (wait > 0)
                label = Loc.T("act.pet_wait", Sim.CaressSeconds);
            using (ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, 8 * S))
                pressed = UiKit.Button("##care" + i, new Vector2(width, size));
            var dl = ImGui.GetWindowDrawList();
            var grow = ImGui.IsItemHovered() ? 1.08f : 1f;
            paint(new Vg(dl, pos + new Vector2((size / 2) + (2 * S), size / 2), size / 40f * grow), Time);
            if (wait > 0)
            {
                dl.AddRectFilled(pos, pos + new Vector2(width, size), Vg.Col(24, 18, 16, 80), 8 * S);
                var (a, b) = (pos + new Vector2(size + (4 * S), size - (9 * S)), pos + new Vector2(width - (10 * S), size - (5 * S)));
                dl.AddRectFilled(a, b, Vg.Col(0, 0, 0, 120), 2 * S);
                dl.AddRectFilled(a, new Vector2(a.X + ((b.X - a.X) * (1 - wait)), b.Y), Vg.Col(255, 140, 170), 2 * S);
            }

            dl.AddText(pos + new Vector2(size + (4 * S), (size - ImGui.GetTextLineHeight()) / 2), wait > 0 ? Vg.Col(232, 220, 206) : ImGui.GetColorU32(ImGuiCol.Text), label);
            if (pressed)
                Show(act());
        }
    }

    private void DrawCare()
    {
        var icon = 46 * S;
        if (!nowAtLeft)
            NowBox();

        Section(Loc.T("act.feed"), FontAwesomeIcon.Utensils, Loc.T("care.favorite", Sim.Pet.FavoriteKnown ? Loc.T("item." + Sim.Pet.FavoriteFood) : "???"));
        var foods = Catalog.PantryFoods.Where(f => Sim.PantryCount(f.Id) > 0).ToList();
        if (foods.Count == 0 && Garden.Data.Basket.Count == 0)
            ImGui.TextColored(Dim, Loc.T("act.no_food"));
        IconGrid(foods.Select(f => f.Id), icon, id => Show(Sim.Feed(id)), id => FoodTip(id), id => $"x{Sim.PantryCount(id)}");
        DrawCropMeals(icon);

        Section(Loc.T("act.play"), FontAwesomeIcon.BowlingBall);
        IconGrid(Catalog.Toys.Where(t => Sim.Has(t.Id)).Concat(Finds(ItemKind.Toy)).Select(t => t.Id), icon, id => Show(Sim.Play(id)), id => Loc.T("item." + id), id => FindCatalog.IsFind(id) ? "star" : null);

        Section(Loc.T("care.other"), FontAwesomeIcon.HandHoldingHeart);
        CareTiles(icon);
    }

    private void DrawShop()
    {
        var kinds = new[] { ItemKind.Food, ItemKind.Toy, ItemKind.Furniture, ItemKind.Background, ItemKind.Skin };
        var sub = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.AppleAlt, Loc.T("shop.food")),
            (FontAwesomeIcon.BowlingBall, Loc.T("shop.toys")),
            (FontAwesomeIcon.Chair, Loc.T("shop.furniture")),
            (FontAwesomeIcon.Image, Loc.T("shop.backgrounds")),
            (FontAwesomeIcon.Tshirt, Loc.T("shop.skins")),
        };
        shopKind = kinds[PillTabs("shoptabs", sub, Array.IndexOf(kinds, shopKind), tips: Hints("shop", sub.Length))];
        UiKit.Line();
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
        var (buy, buy5, see) = (Loc.T("shop.buy"), Loc.T("shop.buy5"), Loc.T("bgprev.view"));
        var side = Math.Max(SideWidth(buy, buy5, see), PairWidth(buy5, see));
        var shown = items.Where(i => shopFilter.Matches(Unlocked(i), Loc.T(i.NameKey), ShopCategory(i.Kind))).ToList();

        void Grid(string id, IEnumerable<ItemDef> list)
        {
            using var grid = Cards(id, 330);
            if (!grid.Open)
                return;
            foreach (var item in list)
                ShopCard(grid, item, look, side, buy, buy5, see);
        }

        if (shopFilter.Searching || ItemGroups.Of(items[0]) == null)
        {
            Grid("##shopgrid" + shopKind, shown);
        }
        else
        {
            // Muebles y ropa: un apartado plegable por tipo, con lo que ya tienes de cada uno.
            foreach (var group in ItemGroups.Order)
            {
                var list = shown.Where(i => ItemGroups.Of(i) == group).ToList();
                if (list.Count == 0)
                    continue;
                var all = items.Where(i => ItemGroups.Of(i) == group).ToList();
                if (Fold("shop." + group, Loc.T("group." + group), GroupIcon(group), Loc.T("group.have", all.Count(Unlocked), all.Count)))
                    Grid("##shopgrid" + group, list);
            }
        }

        shopFilter.DrawEmpty();
    }

    private static FontAwesomeIcon GroupIcon(string group) => group switch
    {
        "beds" => FontAwesomeIcon.Bed,
        "seats" => FontAwesomeIcon.Couch,
        "rugs" => FontAwesomeIcon.ThLarge,
        "lights" => FontAwesomeIcon.Lightbulb,
        "plants" => FontAwesomeIcon.Leaf,
        "wall" => FontAwesomeIcon.Image,
        "storage" => FontAwesomeIcon.BoxOpen,
        "music" => FontAwesomeIcon.Music,
        "water" => FontAwesomeIcon.Tint,
        "fur" => FontAwesomeIcon.Paw,
        "pom" => FontAwesomeIcon.Circle,
        "wings" => FontAwesomeIcon.Feather,
        "hat" => FontAwesomeIcon.HatWizard,
        "accessory" => FontAwesomeIcon.Glasses,
        "outfit" => FontAwesomeIcon.Tshirt,
        _ => FontAwesomeIcon.Star,
    };

    /// <summary>Un objeto de la tienda: dibujo, qué hace y, a la derecha, el precio y los botones.</summary>
    private void ShopCard(CardGrid grid, ItemDef item, MogLook look, float side, string buy, string buy5, string see)
    {
        using var id = ImRaii.PushId(item.Id);
        var food = item.Kind == ItemKind.Food;
        var got = !food && Sim.Has(item.Id);
        var forSale = item.Achievement == null && !item.CodeOnly && item.AdvPlace == null && !item.Smith && !got;
        var preview = CanPreview(item);
        using var card = grid.Next();
        card.Body(
            (item.Kind == ItemKind.Background ? 72 : 48) * S,
            side,
            () =>
            {
                if (item.Kind == ItemKind.Background)
                    BgThumbButton(item.Id, new Vector2(72, 48) * S);
                else
                    PreviewIconButton(item, 48 * S, look);
            },
            () =>
            {
                ImGui.TextUnformatted(Loc.T(item.NameKey));
                if (shopFilter.Searching)
                    InlineText(Dim, "· " + ShopCategory(item.Kind));
                if (food)
                    ImGui.TextColored(Dim, FoodStats(item));
                if (item.ShowsBonus)
                    ImGui.TextColored(BonusColor, BonusText(item));
                if (got)
                    ImGui.TextColored(Good, Loc.T("shop.owned"));
                if (item.Achievement != null)
                    ImGui.TextColored(Dim, Loc.T("shop.locked", AchievementName(item.Achievement)));
                else if (got)
                    return;
                else if (item.CodeOnly)
                    ImGui.TextColored(Collector, Loc.T(item.Secret ? "shop.secret" : "shop.collector"));
                else if (item.AdvPlace != null)
                    ImGui.TextColored(Dim, Loc.T("adv.furn_only", Loc.T("adv.place." + item.AdvPlace)));
                else if (item.Smith)
                    ImGui.TextColored(Dim, Loc.T("town.smith.only"));
                else if (food)
                    ImGui.TextColored(Dim, Loc.T("shop.pantry", Sim.PantryCount(item.Id)));
            },
            !forSale && !preview ? null : () =>
            {
                if (forSale)
                {
                    SidePrice(NutIcon, item.Price.ToString(), Sim.Profile.Nuts >= item.Price ? Gold : Bad);
                    if (SideButton(buy))
                        Show(Sim.Buy(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
                }

                var five = forSale && food;
                var pressed = five && preview ? SidePair(buy5, see) : five && SideButton(buy5) ? 1 : preview && SideButton(see) ? 2 : 0;
                if (pressed == 1)
                    Show(Sim.Buy(item.Id, 5), Loc.T("shop.bought", Loc.T(item.NameKey)));
                else if (pressed == 2)
                    PreviewItem(item.Id);
            });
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
        // Lo que ayudan los muebles a descansar (camas, sofás, cojines).
        var sleepBonus = (int)MathF.Round((Sim.BedMultiplier - 1) * 100);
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
                UiKit.WrapTip(AchievementOrigin(bg) is { } origin ? Loc.T(bg.NameKey) + "\n" + origin : Loc.T(bg.NameKey));
        }

        Section(Loc.T("home.furniture"), FontAwesomeIcon.Couch);
        var owned = Catalog.Furniture.Where(f => Sim.Has(f.Id)).Concat(Finds(ItemKind.Furniture)).ToList();
        if (owned.Count == 0)
            ImGui.TextColored(Dim, Loc.T("home.empty"));
        else
            DotLine(0, new DotPart(Loc.T("home.placed", Sim.Profile.Placed.Count), Gold), new DotPart(Loc.T("home.extra"), Dim, Loc.T("home.extra_tip")));
        foreach (var group in ItemGroups.Order)
        {
            var list = owned.Where(f => ItemGroups.Of(f) == group).Select(f => f.Id).ToList();
            if (list.Count == 0)
                continue;
            using (ImRaii.PushFont(UiBuilder.IconFont))
                ImGui.TextColored(Gold, GroupIcon(group).ToIconString());
            ImGui.SameLine(0, 6 * S);
            ImGui.TextUnformatted(Loc.T("group." + group));
            IconGrid(
                list,
                48 * S,
                id => PlaceResult(Sim.TogglePlace(id), false),
                id => Loc.T("item." + id) + "\n" + (FindCatalog.IsFind(id) ? Loc.T("find.furn_desc") : Loc.T("furn." + id)) + (Catalog.Get(id) is { ShowsBonus: true } b ? "\n" + BonusText(b) : string.Empty) + "\n" + Loc.T("home.spot", Loc.T("slot." + Catalog.Get(id)!.Slot)),
                id => Sim.HasPlaced(id) ? "check" : FindCatalog.IsFind(id) ? "star" : null);
        }
    }

    /// <summary>Formas que vienen con ropa propia (gorro, bufanda, bolsa, capa...).</summary>
    private static bool HasFormGear(Form form) => form is not (Form.None or Form.TeenGood or Form.TeenGrumpy or Form.Classic or Form.Grumpy);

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
        wardrobeView = PillTabs("wardtabs", sub, wardrobeView, tips: Hints("wardrobe", sub.Length));
        UiKit.Line();
        DrawItemPreview();
        using var child = ImRaii.Child("##wardrobe", Vector2.Zero, false);
        if (!child)
            return;
        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);

        if (wardrobeView == 0)
        {
            DrawTitles();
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

        // La ropa que trae su evolución se puede quitar (la forma y sus bonus siguen igual).
        if (part is SkinPart.Hat or SkinPart.Accessory or SkinPart.Outfit && Sim.Pet.Created && HasFormGear(Sim.Pet.Form))
        {
            UiKit.Check("wardrobe.form_gear", !Sim.Profile.PlainForm, v =>
            {
                Sim.Profile.PlainForm = !v;
                Sim.Touch();
            });
            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("wardrobe.form_gear_tip", FormText.Name(Sim.Pet.Form)));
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
                else if (AchievementOrigin(skin) is { } origin)
                    tip += "\n" + origin;
                else if (!has)
                    tip += "\n" + Loc.T("wardrobe.in_shop", skin.Price);
                if (CanPreview(skin))
                    tip += "\n" + Loc.T(has ? "prev.tip_owned" : "prev.tip_locked");
                UiKit.WrapTip(tip);
            }
        }
    }

    // ---------------- Colección: hallazgos, álbum de formas y logros ----------------

    private void DrawCollection()
    {
        var sub = new TileTab[]
        {
            new(FontAwesomeIcon.MapMarkedAlt, Loc.T("collection.finds"), Vg.Col(235, 110, 100), Tip: Hint("collection", 0)),
            new(FontAwesomeIcon.BookOpen, Loc.T("collection.album"), Vg.Col(170, 130, 235), Tip: Hint("collection", 1)),
            new(FontAwesomeIcon.Trophy, Loc.T("tab.achievements"), Vg.Col(225, 185, 80), Tip: Hint("collection", 2)),
        };
        collectionSub = TileTabs("collectiontabs", sub, collectionSub);
        UiKit.Line();
        switch (collectionSub)
        {
            case 0:
                DrawFinds();
                break;
            case 1:
                DrawAlbum();
                break;
            default:
                DrawAchievements();
                break;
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
                UiKit.WrapTip(AchievementOrigin(Catalog.Get(id)) is { } origin ? tooltip(id) + "\n" + origin : tooltip(id));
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
        var buy = Loc.T("shop.buy");
        var use = Loc.T("fantasia.use_short");
        var some = Sim.Profile.FantasiaPotions > 0;
        using (var card = Card("fantasiashop", true))
        {
            card.Body(50 * S, some ? SideWidth(buy, use) : SideWidth(buy), () =>
            {
                var pos = ImGui.GetCursorScreenPos();
                var size = 48 * S;
                ImGui.Dummy(new Vector2(size));
                var dl = ImGui.GetWindowDrawList();
                Slot(dl, pos, pos + new Vector2(size));
                ItemPainter.Fantasia(new Vg(dl, pos + new Vector2(size / 2, size * 0.54f), size / 40f), Time);
            }, () =>
            {
                ImGui.TextColored(new Vector4(0.8f, 0.65f, 1f, 1), Loc.T("fantasia.name"));
                ImGui.TextColored(Dim, Loc.T("fantasia.desc"));
                ImGui.TextColored(some ? Good : Dim, Loc.T("fantasia.have", Sim.Profile.FantasiaPotions));
            }, () =>
            {
                SidePrice(NutIcon, PetSim.FantasiaPrice.ToString(), Sim.Profile.Nuts >= PetSim.FantasiaPrice ? Gold : Bad);
                if (SideButton(buy + "##fantasia"))
                    Show(Sim.BuyFantasia(), Loc.T("shop.bought", Loc.T("fantasia.name")));
                if (some && SideButton(use + "##fantasiause"))
                    StartFantasia();
            });
        }

        ImGui.Spacing();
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
    /// <summary>De qué logro sale un objeto y cómo se consigue, aunque ya lo tengas. Null si no viene de un logro.</summary>
    private string? AchievementOrigin(ItemDef? item)
    {
        if (item?.Achievement is not { } id)
            return null;

        // Los secretos no se destripan hasta que los consigues.
        var done = Sim.Profile.Achievements.ContainsKey(id);
        if (!done && AchievementList.ById.TryGetValue(id, out var a) && a.Hidden)
            return Loc.T("item.from_secret");
        var text = Loc.T("item.from_achv", Loc.T("achv." + id));
        return Loc.Has("achv." + id + ".desc") ? text + "\n" + Loc.T("item.achv_how", Loc.T("achv." + id + ".desc")) : text;
    }

    private static string AchievementName(string id)
        => AchievementList.ById.TryGetValue(id, out var a) && a.Hidden ? Loc.T("achv.hidden") : Loc.T("achv." + id);

    private static string FormatAge(double hours)
        => hours < 1 ? $"{Math.Floor(hours * 60)} min" : hours < 48 ? $"{Math.Floor(hours)} h" : Loc.N($"{hours / 24:0.#} d");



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

    /// <summary>«30 min», «1 h 30 min», «24 h».</summary>
    private static string Hours(float h)
    {
        var min = Math.Max(1, (int)MathF.Ceiling((h * 60) - 0.01f));
        return min < 60 ? $"{min} min" : min % 60 == 0 ? $"{min / 60} h" : $"{min / 60} h {min % 60:00} min";
    }
}
