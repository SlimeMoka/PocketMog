using System;
using Dalamud.Game.Command;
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

    public Plugin()
    {
        Config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        UI.UiKit.Classic = Config.ClassicHud;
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
        Updates.Found += v => announce = v;
        WindowSystem.AddWindow(MainWindow);
        WindowSystem.AddWindow(MiniWindow);
        WindowSystem.AddWindow(Toast);
        WindowSystem.AddWindow(SettingsWindow);
        WindowSystem.AddWindow(GuideWindow);
        WindowSystem.AddWindow(NewsWindow);
        WindowSystem.AddWindow(RescueWindow);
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
