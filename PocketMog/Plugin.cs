using System;
using System.Collections.Generic;
using Dalamud.Game.Command;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.UI;

namespace PocketMog;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/pmog";
    private const string LongCommandName = "/pocketmog";

    private readonly List<IFontHandle> bigFonts = new();

    /// <summary>Encarga una letra tantas veces mayor que la normal, con los signos de esos tramos, y la apunta en <see cref="UiKit.BigFonts"/>.</summary>
    private Func<IDisposable?> BigFont(float times, Func<char, bool> has, params ushort[] ranges)
    {
        var ui = PluginInterface.UiBuilder;
        var font = ui.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
        {
            // La letra que tenga puesta el jugador, sin los iconos que Dalamud añade a la suya (en grande ocuparían muchísimo).
            if (ui.DefaultFontSpec is SingleFontSpec spec)
                tk.Font = spec.FontId.AddToBuildToolkit(tk, new SafeFontConfig { SizePx = spec.SizePx * times, GlyphRanges = ranges });
            else
                tk.AddDalamudDefaultFont(ui.FontDefaultSizePx * times, ranges);
        }));
        bigFonts.Add(font);
        IDisposable? Push() => font.Available ? font.Push() : null;
        UiKit.BigFonts.Add(new UiKit.BigFont(times, has, Push));
        return Push;
    }

    public Plugin()
    {
        Config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        UI.UiKit.Classic = Config.ClassicHud;
        UI.UiKit.Transparency = Config.WindowTransparency;
        // Solo hay español e inglés: un idioma antiguo guardado (francés, alemán...) pasa a inglés.
        if (Config.Language is { } saved && !Enum.IsDefined(saved))
            Config.Language = Language.English;
        Loc.Current = Config.Language ?? Loc.FromDalamud(PluginInterface.UiLanguage);

        // v2: el moogle hablaba demasiado. Se espacian las frases, los avisos y los comentarios (una sola vez).
        if (Config.Version < 2)
        {
            Config.SpeechInterval = Math.Max(Config.SpeechInterval, 600);
            Config.NeedReminderMinutes = Math.Max(Config.NeedReminderMinutes, 20);
            Config.ActionCommentChance = Math.Min(Config.ActionCommentChance, 10);
            Config.Version = 2;
            Config.Save();
        }

        // v3: el pueblo y la granja empiezan en tamaño normal (quien los quiera grandes tiene el botón).
        if (Config.Version < 3)
        {
            Config.TownBig = false;
            Config.Version = 3;
            Config.Save();
        }

        // Letra nítida para el cartel del nombre y los textos grandes de los minijuegos: la de Dalamud, pero hecha ya en grande.
        // Cuanto mayor, menos signos lleva, para no gastar memoria. Si no se puede, se agranda la normal.
        try
        {
            UiKit.BigFonts.Clear();
            UiKit.TitleFont = BigFont(1.3f, c => c is >= ' ' and <= '\u024F', 0x20, 0x24F, 0);
            BigFont(2.1f, c => c is >= ' ' and <= '\u024F', 0x20, 0x24F, 0);
            BigFont(3.8f, c => c is >= ' ' and <= '\u00FF', 0x20, 0xFF, 0);
            BigFont(7.5f, c => char.IsAsciiLetterOrDigit(c) || c is '!' or '¡', 0x21, 0x21, 0x30, 0x39, 0x41, 0x5A, 0x61, 0x7A, 0xA1, 0xA1, 0);
        }
        catch (Exception e)
        {
            Log.Warning(e, "No se pudieron preparar las letras grandes");
        }

        Service = new PetService(Config, new SaveStore(PluginInterface.GetPluginConfigDirectory(), Log), Framework, ClientState, DutyState, Condition, ChatGui, DataManager, Log);
        Link = new MogLink(this);
        Duo = new DuoChat(this);
        DuoGames = new DuoGames(this);
        MainWindow = new MainWindow(this);
        MiniWindow = new MiniWindow(this);
        Toast = new AchievementToast(this);
        SettingsWindow = new SettingsWindow(this);
        GuideWindow = new GuideWindow(this);
        NewsWindow = new NewsWindow(this);
        RescueWindow = new RescueWindow(this);
        ThanksWindow = new ThanksWindow(this);
        Updates.Found += v => announce = v;
        WindowSystem.AddWindow(MainWindow);
        WindowSystem.AddWindow(MiniWindow);
        WindowSystem.AddWindow(Toast);
        WindowSystem.AddWindow(SettingsWindow);
        WindowSystem.AddWindow(GuideWindow);
        WindowSystem.AddWindow(NewsWindow);
        WindowSystem.AddWindow(RescueWindow);
        WindowSystem.AddWindow(ThanksWindow);
        Service.Rescued += RescueWindow.ShowRescued;

        // Al entrar con un personaje que aún no tiene moogle se abre la ventana grande con la pantalla de creación.
        Service.CharacterChanged += OnCharacterChanged;
        OnCharacterChanged();

        var help = new CommandInfo(OnCommand) { HelpMessage = "Pocket Mog: /pmog (big window), /pmog mini (tiny window), /pmog config (settings), /pmog guide (how to care for your moogle), /pmog news (what changed)" };
        CommandManager.AddHandler(CommandName, help);
        CommandManager.AddHandler(LongCommandName, new CommandInfo(OnCommand) { ShowInHelp = false });

        PluginInterface.UiBuilder.Draw += OnDraw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMain;
        PluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
    }

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IKeyState KeyState { get; private set; } = null!;

    /// <summary>Esa tecla la está usando el moogle: que el juego no la vea.</summary>
    internal static void Quiet(Dalamud.Game.ClientState.Keys.VirtualKey key)
    {
        if (KeyState.IsVirtualKeyValid(key))
            KeyState[key] = false;
    }

    /// <summary>Hay un personaje dentro del juego (no en el menú, la selección de personaje ni la pantalla de inicio).</summary>
    internal static bool InGame => ClientState.IsLoggedIn && ObjectTable.LocalPlayer != null;
    [PluginService] internal static IDutyState DutyState { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;

    public Configuration Config { get; }

    public PetService Service { get; }

    /// <summary>El enlace con los moogles de otros jugadores de la party.</summary>
    public MogLink Link { get; }

    /// <summary>Los moogles de los compañeros que vienen de visita y su charla.</summary>
    public DuoChat Duo { get; }

    /// <summary>Tenis y ahorcado para dos (contra un compañero o un bot).</summary>
    public DuoGames DuoGames { get; }

    public WindowSystem WindowSystem { get; } = new("PocketMog");

    public MainWindow MainWindow { get; }

    public MiniWindow MiniWindow { get; }

    public SettingsWindow SettingsWindow { get; }

    public GuideWindow GuideWindow { get; }

    public NewsWindow NewsWindow { get; }

    /// <summary>Avisos para no perder nunca el moogle (recuperado solo, o confirmar antes de recuperar una copia).</summary>
    public RescueWindow RescueWindow { get; }

    /// <summary>Mensaje de gracias con regalo (solo en una versión).</summary>
    public ThanksWindow ThanksWindow { get; }

    /// <summary>Avisa cuando hay una versión nueva del plugin.</summary>
    public UpdateCheck Updates { get; } = new();

    /// <summary>Versión nueva encontrada que falta anunciar en el chat (se anuncia desde el hilo del juego).</summary>
    private Version? announce;

    private void OnDraw()
    {
        Updates.Tick(Config.CheckUpdates);
        if (announce is { } v && InGame)
        {
            announce = null;
            ChatGui.Print(new Dalamud.Game.Text.XivChatEntry
            {
                Message = new Dalamud.Game.Text.SeStringHandling.SeStringBuilder().AddUiForeground("[Pocket Mog] ", 48).AddText(Loc.T("news.update_chat", v.ToString())).Build(),
                Type = Dalamud.Game.Text.XivChatType.Echo,
            });
        }

        WindowSystem.Draw();
    }

    private AchievementToast Toast { get; }

    public void Dispose()
    {
        UiKit.TitleFont = null;
        UiKit.BigFonts.Clear();
        UiKit.TitleFont = null;
        foreach (var f in bigFonts)
            f.Dispose();
        PluginInterface.UiBuilder.Draw -= OnDraw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMain;
        PluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;
        WindowSystem.RemoveAllWindows();
        CommandManager.RemoveHandler(CommandName);
        CommandManager.RemoveHandler(LongCommandName);
        DuoGames.Dispose();
        Updates.Dispose();
        Link.Dispose();
        Service.Dispose();
    }

    private void OnCharacterChanged()
    {
        MainWindow.StopGames();
        if (Service.Character != 0 && !Service.Sim.Pet.Created)
            MainWindow.IsOpen = true;
    }

    /// <summary>Pasa a la ventana pequeña (cierra la grande).</summary>
    public void ShowMini()
    {
        MainWindow.IsOpen = false;
        Config.MiniOpen = true;
        Config.Save();
    }

    /// <summary>Pasa a la ventana grande.</summary>
    public void ShowMain()
    {
        MainWindow.IsOpen = true;
        MainWindow.BringToFront();

        // Si el moogle te está preguntando algo en la aventura, abre directamente las opciones.
        if (Service.Sim.Adventure.OpenQuestion != null)
            MainWindow.ShowAdventureTrip();
    }

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "mini":
            case "small":
                Config.MiniOpen = !Config.MiniOpen;
                Config.Save();
                break;
            case "guide":
            case "guia":
            case "guía":
            case "help":
            case "ayuda":
                GuideWindow.Show();
                break;
            case "news":
            case "novedades":
            case "changelog":
                NewsWindow.Show();
                break;
            case "config":
            case "settings":
                OpenSettings();
                break;
            case "big":
            case "main":
                ShowMain();
                break;
            default:
                ToggleMain();
                break;
        }
    }

    private void ToggleMain() => MainWindow.Toggle();

    /// <summary>Abre (o trae al frente) la ventana de ajustes.</summary>
    public void OpenSettings()
    {
        SettingsWindow.IsOpen = true;
        SettingsWindow.BringToFront();
    }
}
