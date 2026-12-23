using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.DutyState;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Plugin.Services;
using PocketMog.Achievements;
using PocketMog.Localization;
using PocketMog.Pet;
using PocketMog.UI;

namespace PocketMog.Game;

/// <summary>
/// El corazón del plugin: hace vivir al moogle cada fotograma, guarda, revisa logros, anima,
/// le hace hablar y sonar, y escucha lo que pasa en el juego (mazmorras, niveles, muertes, AFK).
/// </summary>
public sealed class PetService : IDisposable
{
    private const uint AfkStatus = 17;
    private static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(30);

    private readonly Configuration config;
    private readonly SaveStore store;
    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly IDutyState dutyState;
    private readonly ICondition condition;
    private readonly IChatGui chat;
    private readonly IPluginLog log;
    private readonly Dictionary<string, bool> alerted = new();
    private string? warnedNeed;
    private double warnedAt = -999;
    private DateTime lastSave = DateTime.UtcNow;
    private DateTime lastFrame = DateTime.UtcNow;
    private bool dirty;
    private bool wasDead;
    private double achievementTimer;
    private double findTimer;
    private uint lastTerritory;
    private readonly Random rng = new();

    public PetService(Configuration config, SaveStore store, IFramework framework, IClientState clientState, IDutyState dutyState, ICondition condition, IChatGui chat, IDataManager data, IPluginLog log)
    {
        this.config = config;
        this.store = store;
        this.framework = framework;
        this.clientState = clientState;
        this.dutyState = dutyState;
        this.condition = condition;
        this.chat = chat;
        this.log = log;
        Maps = new MapNames(data);
        emotes = new EmoteWatcher(data);
        dutyKinds = new DutyKinds(data);
        gameData = data;
        rouletteIds = LoadRoulettes(data);
        GameWeather.Init(data);
        FindCatalog.PlaceName = Maps.Name;

        // Hasta entrar con un personaje no hay moogle cargado: cada personaje tiene el suyo.
        Sim = new PetSim(new SaveData());
        Achievements = new AchievementEngine(Sim);
        Sounds = new Sounds(config, log);
        Sim.Event += OnPetEvent;
        Sim.Changed += () => dirty = true;
        Sim.Garden.Event += OnGardenEvent;
        Achievements.Unlocked += OnUnlocked;
        Speech.Spoke += OnSpoke;

        framework.Update += OnUpdate;
        dutyState.DutyCompleted += OnDutyCompleted;
        clientState.LevelChanged += OnLevelChanged;
        clientState.Login += OnLogin;
    }

    /// <summary>Identificador interno del personaje cuyo moogle está cargado (0 = ninguno todavía).</summary>
    public ulong Character { get; private set; }

    /// <summary>Se ha cargado el moogle de otro personaje.</summary>
    public event Action? CharacterChanged;

    private bool wasInGame;

    /// <summary>Acabas de entrar al juego: saluda cuando esté cargado el moogle de este personaje (no el del anterior).</summary>
    private bool loginGreet;

    /// <summary>
    /// Al entrar con un personaje se carga su moogle (y se guarda el del anterior).
    /// Al salir al menú se guarda; el moogle no vive mientras no hay personaje dentro.
    /// </summary>
    private void CheckCharacter()
    {
        var inGame = Plugin.InGame;
        if (wasInGame && !inGame)
            Save();
        wasInGame = inGame;

        var id = inGame ? Plugin.PlayerState.ContentId : 0;
        if (id == 0 || id == Character)
        {
            if (id != 0)
                LoginGreet();
            return;
        }
        if (Character != 0)
            Save();

        Character = id;
        var data = store.Load(id);
        var failed = store.LastLoadFailed;
        // Si el moogle se había perdido, vuelve solo, sin que el jugador tenga que hacer nada.
        var rescued = store.AutoRescue(id, data, out var from);
        Sim.Load(rescued ?? data);
        alerted.Clear();
        warnedNeed = null;
        PendingToasts.Clear();
        // El bocadillo era del moogle anterior; y lo de su aventura no vale para este.
        Speech.Clear();
        ResetAdventureTalk();
        Achievements.Reload();

        // Lo que pasó con el juego cerrado (o con otro personaje) se aplica nada más cargar.
        Sim.Tick(false);
        Achievements.Check();
        PendingToasts.Clear();
        Save();
        CharacterChanged?.Invoke();
        LoginGreet();
        if (rescued != null && from != null)
            Rescued?.Invoke(new RescueInfo(rescued.Pet.Name, from.When, failed));
        else if (failed)
            Rescued?.Invoke(new RescueInfo(null, DateTime.Now, true));
    }

    /// <summary>Qué pasó al recuperar solo un moogle (para el aviso): nombre (null = no había copia), fecha de la copia y si la partida no se podía leer.</summary>
    public sealed record RescueInfo(string? Name, DateTime When, bool Unreadable);

    /// <summary>El moogle se ha recuperado solo de una copia (o la partida no se pudo leer y no había copia).</summary>
    public event Action<RescueInfo>? Rescued;

    public PetSim Sim { get; }

    public AchievementEngine Achievements { get; }

    public MogAnimator Animator { get; } = new();

    public MogSpeech Speech { get; } = new();

    public Sounds Sounds { get; }

    public MapNames Maps { get; }

    public ActionWatcher Actions { get; } = new();

    /// <summary>Mapa de los hallazgos en el que estás (0 = ninguno).</summary>
    public uint CurrentMap { get; private set; }

    /// <summary>Logros recién conseguidos que la ventana emergente aún no ha enseñado.</summary>
    public Queue<AchievementDef> PendingToasts { get; } = new();

    public GameContext Game { get; private set; }

    /// <summary>Reloj de la animación (segundos).</summary>
    public double Now => Animator.Time;

    /// <summary>Hay un minijuego en pantalla (no se ven los bocadillos, así que no avisa). Se renueva cada fotograma.</summary>
    public bool Busy => Now < busyUntil || Sim.Away;

    private double busyUntil;

    /// <summary>Lo llama la ventana mientras dibuja un minijuego.</summary>
    public void MarkBusy() => busyUntil = Now + 1;

    public void Dispose()
    {
        framework.Update -= OnUpdate;
        dutyState.DutyCompleted -= OnDutyCompleted;
        clientState.LevelChanged -= OnLevelChanged;
        clientState.Login -= OnLogin;
        Sounds.Dispose();
        Save();
    }

    /// <summary>No se pudo leer la partida de este personaje al cargar (está apartada como copia en Ajustes).</summary>
    public bool LoadFailed => store.LastLoadFailed;

    /// <summary>Copias de seguridad del personaje de ahora.</summary>
    public System.Collections.Generic.List<SaveStore.Backup> Backups() => store.Backups(Character);

    /// <summary>Recupera una copia como partida de este personaje (la de ahora se guarda antes como copia).</summary>
    public bool RestoreBackup(string path)
    {
        if (Character == 0 || !store.Restore(Character, path, out var data))
            return false;
        Sim.Load(data);
        alerted.Clear();
        warnedNeed = null;
        Speech.Clear();
        ResetAdventureTalk();
        Achievements.Reload();
        Sim.Tick(false);
        Achievements.Check();
        PendingToasts.Clear();
        Save();
        CharacterChanged?.Invoke();
        return true;
    }

    public void Save()
    {
        if (Character == 0)
            return;
        store.Save(Character, Sim.Data);
        dirty = false;
        lastSave = DateTime.UtcNow;
    }

    /// <summary>Lo que lleva puesto y cómo es ahora (para dibujarlo).</summary>
    public MogLook Look()
    {
        var pet = Sim.Pet;
        var hatch = pet.Stage == Stage.Egg ? (float)Math.Clamp(pet.AgeHours / PetSim.StageHours[0], 0, 1) : 0;
        return new MogLook(pet.Stage, pet.Form, Sim.SkinOf(SkinPart.Fur), Sim.SkinOf(SkinPart.Pom), Sim.SkinOf(SkinPart.Wings), Sim.SkinOf(SkinPart.Hat), Sim.SkinOf(SkinPart.Accessory))
        {
            HatchProgress = hatch,
            Sick = pet.Sick,
            Injury = Sim.Adventure.Data.Injury,
            Body = pet.Body,
            Ears = pet.Ears,
            PomShape = pet.PomShape,
            Outfit = Sim.SkinOf(SkinPart.Outfit),
            WingSize = pet.WingSize,
            Face = pet.Face,
            Ascended = pet.Ascended && pet.Stage == Stage.Adult,
            PlainForm = Sim.Profile.PlainForm,
        };
    }

    /// <summary>Nombre con el título elegido («Mogli el Glotón»).</summary>
    public string DisplayName
    {
        get
        {
            var title = Sim.TitleId;
            return title == "title_none" ? Sim.Pet.Name : Loc.T("item." + title, Sim.Pet.Name);
        }
    }

    /// <summary>Lo más urgente que necesita, para el bocadillo (null = nada).</summary>
    public string? UrgentNeed()
    {
        var p = Sim.Pet;
        if (!p.Created || p.Stage == Stage.Egg || Sim.Away)
            return null;
        if (p.Sick)
            return "sick";
        if (p.Sleeping)
            return "sleep";
        if (p.Poops > 0)
            return "poop";
        if (p.Hunger < 30)
            return "hunger";
        if (p.Energy < 20)
            return "energy";
        if (p.Hygiene < 30)
            return "hygiene";
        if (p.Happiness < 30)
            return "happy";
        return null;
    }


    private double gardenTimer = 5;

    /// <summary>Tiempo del juego (0 = sin conectar).</summary>
    public byte Weather { get; private set; }

    /// <summary>Llueve en el juego (y entonces también en el huerto).</summary>
    public bool Raining => clientState.IsLoggedIn && GameWeather.IsRaining(Weather);

    private void UpdateGarden(float dt)
    {
        gardenTimer += dt;
        if (gardenTimer < 1)
            return;
        gardenTimer = 0;
        Weather = clientState.IsLoggedIn ? GameWeather.Current() : (byte)0;
        Sim.Garden.Update(DateTime.UtcNow, Raining, UI.ScenePainter.Hour);
        Sim.Farm.Update(DateTime.UtcNow, Raining);
        Sim.Lake.Sky = GameWeather.SkyOf(Weather);
        Sim.Lake.Hour = (float)GameClock.EorzeaHour;
    }

    private double gardenSaidAt = -99999;
    private string? gardenPending;

    /// <summary>Lo que pasa en el huerto: suena y, muy de vez en cuando, el moogle lo comenta.</summary>
    private void OnGardenEvent(GardenEvent e)
    {
        dirty = true;
        switch (e.Kind)
        {
            case GardenEventKind.Harvested:
                Sounds.Play(SoundCue.Coin);
                break;
            case GardenEventKind.ButlerHarvested:
                // El Paissa solo hace sonar la moneda si estás mirando el huerto (y nunca corta su propio canto).
                if (Dalamud.Bindings.ImGui.ImGui.GetFrameCount() - UI.GardenView.LastFrame <= 2 && !UI.GardenView.ButlerSinging)
                    Sounds.Play(SoundCue.Coin);
                break;
            case GardenEventKind.ButlerWatered or GardenEventKind.ButlerCleaned:
                if (Dalamud.Bindings.ImGui.ImGui.GetFrameCount() - UI.GardenView.LastFrame <= 2 && !UI.GardenView.ButlerSinging)
                    Sounds.Play(SoundCue.Click);
                break;
            case GardenEventKind.OrderDone or GardenEventKind.Cooked:
                Sounds.Play(e.Kind == GardenEventKind.OrderDone ? SoundCue.Celebrate : SoundCue.Coin);
                break;
            case GardenEventKind.ButlerJoined or GardenEventKind.ButlerUpgraded:
                Sounds.Play(SoundCue.Celebrate);
                break;
            case GardenEventKind.HiveBought:
                Sounds.Play(SoundCue.Celebrate);
                break;
            case GardenEventKind.HoneyCollected:
                Sounds.PlayFarm("bees", now: true);
                break;
            case GardenEventKind.CompostCollected or GardenEventKind.PestsCleared:
                Sounds.Play(SoundCue.Coin);
                break;
            case GardenEventKind.Planted or GardenEventKind.Watered or GardenEventKind.Fertilized or GardenEventKind.Cured:
                Sounds.Play(SoundCue.Click);
                break;
            case GardenEventKind.LevelUp or GardenEventKind.FarmLevelUp:
                Sounds.Play(SoundCue.Celebrate);
                break;
        }

        // Lo importante (una planta muerta, enferma, madura, o que llueve) se guarda para comentarlo cuando toque.
        var category = e.Kind switch
        {
            GardenEventKind.Died => "h_dead",
            GardenEventKind.GotSick => "h_sick",
            GardenEventKind.GotPests => "h_pests",
            GardenEventKind.CompostReady => "h_compost",
            GardenEventKind.HoneyReady => "h_honey",
            GardenEventKind.TreeFruit => "h_tree",
            GardenEventKind.TreeGrown => "h_tree_grown",
            // Si con el juego cerrado solo regó (no había nada maduro), lo cuenta así.
            GardenEventKind.ButlerAway => e.Amount > 0 ? "h_butler" : "h_butler_water",
            GardenEventKind.ButlerWatered => "h_butler_water",
            GardenEventKind.ButlerJoined => "h_butler_new",
            GardenEventKind.ButlerCleaned => "h_butler_pests",
            GardenEventKind.ButlerUpgraded => "h_butler_up",
            GardenEventKind.OrderDone => e.Crop != null ? "h_order_recipe" : "h_order",
            GardenEventKind.Cooked => "h_cooked",
            // Con el Paissa, lo maduro dura segundos: no se avisa de algo que ya no estará.
            GardenEventKind.Ripe => Sim.Garden.Data.Butler ? null : "h_ripe",
            GardenEventKind.Rain => "h_rain",
            GardenEventKind.LevelUp or GardenEventKind.FarmLevelUp => "h_level",
            _ => null,
        };
        if (category != null && (gardenPending == null || category is "h_dead" or "h_level" or "h_butler_new" or "h_butler"))
            gardenPending = category;
        if (e.Kind == GardenEventKind.ButlerHarvested && gardenPending == "h_ripe")
            gardenPending = null;
    }

    /// <summary>Como mucho un comentario del huerto cada N minutos (30 por defecto), y nunca encima de otra frase.</summary>
    private void CheckGardenTalk()
    {
        if (!config.GardenTalk || !config.Speech || Busy || Speech.Speaking(Now))
            return;
        var pet = Sim.Pet;
        if (!pet.Created || pet.Stage == Stage.Egg || pet.Sleeping)
            return;
        if (Now - gardenSaidAt < Math.Max(5, config.GardenTalkMinutes) * 60.0 || Now - Speech.LastSaid < 60)
            return;

        var category = gardenPending;
        if (category == null)
        {
            var g = Sim.Garden;
            var plots = g.Data.Plots.Take(g.OpenPlots).ToList();
            if (plots.Any(p => p.Dead))
                category = "h_dead";
            else if (plots.Any(p => p.Sick && !p.Dead))
                category = "h_sick";
            else if (plots.Any(p => p.Pests > 0 && !p.Dead && !p.Empty))
                category = "h_pests";
            else if (plots.Any(g.Thirsty))
                category = "h_thirsty";
            else if (!g.Data.Butler && Enumerable.Range(0, g.OpenPlots).Any(g.IsRipe))
                category = "h_ripe";
            else if (plots.All(p => p.Empty) && g.Data.Planted > 0)
                category = "h_empty";
            else if (g.Data.Butler && rng.Next(2) == 0)
                category = "h_paissa";
            else if (g.Data.Planted > 0 && rng.Next(3) == 0)
                category = "h_idle";
        }

        if (category == null)
            return;
        gardenSaidAt = Now;
        gardenPending = null;
        Speech.Say(category, pet, Now);
    }

    private EmoteWatcher? emotes;

    private readonly DutyKinds dutyKinds;
    private readonly IDataManager gameData;
    private readonly byte[] rouletteIds;

    /// <summary>Si tu personaje hace un emote, el moogle hace lo mismo (si está despierto y libre).</summary>
    private void UpdateEmotes()
    {
        if (!config.MimicEmotes || !clientState.IsLoggedIn)
        {
            if (mimicking)
                Animator.StopEmote();
            mimicking = false;
            return;
        }

        var started = emotes!.Poll();
        var pet = Sim.Pet;
        if (!pet.Created || pet.Stage == Stage.Egg || pet.Sleeping || Busy)
        {
            if (mimicking)
                Animator.StopEmote();
            mimicking = false;
            return;
        }

        if (mimicking && Animator.Current != Anim.Emote)
            mimicking = false;
        if (emotes.Released && mimicking && Animator.Looping)
        {
            Animator.StopEmote();
            mimicking = false;
        }

        // Si le han acariciado o dado de comer a medio baile, luego sigue con el emote.
        var resume = !started && !mimicking && emotes.Holding && Animator.Current == Anim.Idle;
        if (emotes.Current is not { } cmd || (!started && !resume))
            return;
        mimicking = Animator.PlayEmote(EmoteWatcher.MoveFor(cmd));
        if (!started)
            return;
        var dance = EmoteWatcher.IsDance(cmd);
        if (cmd is "cry" or "upset" or "sulk" or "disappointed" or "slump" or "sad")
            Sounds.Play(SoundCue.Sad);
        else if (dance || cmd.Contains("cheer") || cmd is "wave" or "goodbye" or "laugh" or "joy" or "happy" or "clap" or "hurray" or "victorypose" or "greet" or "welcome" or "laliho")
            Sounds.Play(SoundCue.Play);
        Sim.Profile.Flags.Add("mimic");
        if (dance)
            Sim.Profile.Flags.Add("mimic_dance");
    }

    /// <summary>El moogle está imitando un emote de tu personaje.</summary>
    private bool mimicking;

    private void OnUpdate(IFramework fw)
    {
        var now = DateTime.UtcNow;
        var dt = (float)Math.Clamp((now - lastFrame).TotalSeconds, 0, 0.25);
        lastFrame = now;

        try
        {
            CheckCharacter();
            Speech.Muted = !config.Speech;
            if (Speech.Muted)
                Speech.Clear();
            if (Character == 0 || !Plugin.InGame)
            {
                Animator.Update(dt, Sim.Pet, false);
                return;
            }

            UpdateGameContext();
            Sim.Tick(true);
            Animator.Update(dt, Sim.Pet, Game.Afk);
            Sounds.BaseHz = Sounds.VoiceFor(Sim.Pet.Stage, Sim.Pet.Form, Sim.Pet.Personality);
            Sounds.Voice = Sim.Pet.Voice;
            UI.ScenePainter.Hour = GameClock.SceneHour(config.DayCycle);
            UpdateGarden(dt);
            UpdateEmotes();
            // Nombre de pila del personaje para las frases que lo dicen (solo en tu pantalla).
            Speech.PlayerName = config.SayPlayerName && Plugin.ObjectTable.LocalPlayer?.Name.TextValue is { Length: > 0 } full ? full.Split(' ')[0] : null;
            Speech.AwayOnly = Sim.Away;
            AdventureTalk();
            if (config.Speech && Plugin.InGame)
                Speech.Update(Now, Sim, Game, config.SpeechInterval);
            else
                Speech.Expire(Now);

            achievementTimer += dt;
            if (achievementTimer >= 2)
            {
                achievementTimer = 0;
                Achievements.Check();
                if (Plugin.InGame)
                {
                    CheckDailies();
                    CheckRoulettes();
                    CheckAlerts();
                    CheckWarnings();
                    CheckGardenTalk();
                }
            }

            UpdateMapsAndActions(dt);

            if (dirty && now - lastSave > SaveEvery)
                Save();
        }
        catch (Exception ex)
        {
            log.Error(ex, "Error en la actualización del moogle");
        }
    }


    /// <summary>Probabilidad de encontrar algo en cada tirada (una cada 5 minutos conectado).</summary>
    private const double FindChance = 0.04;

    /// <summary>TerritoryIntendedUse de los mapas de Frontline (batallas de tres equipos).</summary>
    private const uint FrontlineIntendedUse = 18;

    /// <summary>Una partida dura más que esto; si sales antes (por ejemplo, abandonando), no cuenta.</summary>
    private static readonly TimeSpan FrontlineMinTime = TimeSpan.FromMinutes(8);

    private DateTime? frontlineSince;

    /// <summary>Al salir de un mapa de Frontline tras una partida entera, cuenta como Frontline terminada.</summary>
    private void CheckFrontline(uint territory)
    {
        var inFrontline = false;
        try
        {
            inFrontline = gameData.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>().GetRowOrDefault(territory)?.TerritoryIntendedUse.RowId == FrontlineIntendedUse;
        }
        catch (Exception)
        {
            // Sin hoja: no es Frontline.
        }

        if (inFrontline)
        {
            frontlineSince ??= DateTime.UtcNow;
            return;
        }

        if (frontlineSince is { } since && DateTime.UtcNow - since >= FrontlineMinTime)
        {
            Sim.OnFrontlineCompleted();
            ChatLine(Loc.Chat("daily.frontline_done"));
        }

        frontlineSince = null;
    }

    private void UpdateMapsAndActions(float dt)
    {
        if (!clientState.IsLoggedIn || !Sim.Pet.Created)
            return;

        var territory = (uint)clientState.TerritoryType;
        if (territory != lastTerritory)
        {
            lastTerritory = territory;
            CurrentMap = Maps.MapOf(territory);
            Sim.Visit(CurrentMap);
            CheckFrontline(territory);
        }

        // Hallazgos: rara vez, el moogle encuentra algo del mapa.
        findTimer += dt;
        if (findTimer >= 300)
        {
            findTimer = 0;
            if (rng.NextDouble() < FindChance && !Sim.Away && Sim.Find(CurrentMap, rng) is { } found)
                AnnounceFind(found);
        }

        // Comentarios sobre lo que haces.
        var job = Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0;
        var say = Actions.Update(Now, condition, job, config.ActionCommentChance / 100f);
        if (say != null && config.Speech && config.ActionComments && !Speech.Speaking(Now))
            Speech.Say(say, Sim.Pet, Now);
    }

    /// <summary>Línea de Pocket Mog en el chat (si los avisos en el chat están activados).</summary>
    private void ChatLine(string text)
    {
        if (!config.ChatAlerts || !Plugin.InGame)
            return;
        chat.Print(new XivChatEntry
        {
            Message = new SeStringBuilder().AddUiForeground("[Pocket Mog] ", 48).AddText(text).Build(),
            Type = XivChatType.Echo,
        });
    }



    /// <summary>Ruletas del buscador de grupos (sin las de JcJ), sacadas de la hoja del juego.</summary>
    private static byte[] LoadRoulettes(IDataManager data)
    {
        var ids = new List<byte>();
        try
        {
            foreach (var row in data.GetExcelSheet<Lumina.Excel.Sheets.ContentRoulette>())
            {
                if (row.RowId is > 0 and <= byte.MaxValue && !row.IsPvP && !row.Name.IsEmpty)
                    ids.Add((byte)row.RowId);
            }
        }
        catch (Exception)
        {
            // Sin hoja, sin ruletas.
        }

        return ids.ToArray();
    }
    /// <summary>Ruletas diarias que el juego marca como completadas: las nuevas dan nueces.</summary>
    private unsafe void CheckRoulettes()
    {
        var ic = FFXIVClientStructs.FFXIV.Client.Game.UI.InstanceContent.Instance();
        if (ic == null)
            return;
        var done = new List<byte>();
        foreach (var id in rouletteIds)
        {
            if (ic->IsRouletteComplete(id))
                done.Add(id);
        }

        foreach (var id in Sim.Dailies.RoulettesDone(done, DateTime.UtcNow))
            ChatLine(Loc.Chat("daily.roulette_nuts", DailyCatalog.RouletteNuts, RouletteName(id)));
    }

    private string RouletteName(byte id)
    {
        try
        {
            return gameData.GetExcelSheet<Lumina.Excel.Sheets.ContentRoulette>().GetRowOrDefault(id)?.Name.ExtractText() ?? "?";
        }
        catch (Exception)
        {
            return "?";
        }
    }
    /// <summary>Tareas del día al día y misiones diarias del juego terminadas (tribus, sociedades aliadas...).</summary>
    private unsafe void CheckDailies()
    {
        var now = DateTime.UtcNow;
        Sim.Dailies.EnsureToday(now);
        var qm = FFXIVClientStructs.FFXIV.Client.Game.QuestManager.Instance();
        if (qm == null)
            return;
        var done = new List<uint>();
        foreach (ref var q in qm->DailyQuests)
        {
            if (q.QuestId != 0 && q.IsCompleted)
                done.Add(q.QuestId);
        }

        var paid = Sim.Dailies.DailyQuestsDone(done, now);
        if (paid > 0)
            ChatLine(Loc.Chat("daily.quest_nuts", paid * DailyCatalog.QuestNuts, paid));
    }

    private void AnnounceFind(string id)
    {
        var name = Loc.T("item." + id);
        if (!config.ChatAlerts)
            return;
        chat.Print(new XivChatEntry
        {
            Message = new SeStringBuilder().AddUiForeground("[Pocket Mog] ", 48).AddText(Loc.Chat("find.chat", Sim.Pet.Name, name)).Build(),
            Type = XivChatType.Echo,
        });
    }

    /// <summary>Para probar los hallazgos desde los ajustes (no cuenta como trampa: solo si hay algo libre).</summary>
    public string? DebugFind()
    {
        var found = Sim.Find(CurrentMap, rng);
        if (found != null)
            AnnounceFind(found);
        return found;
    }
    private void UpdateGameContext()
    {
        var player = Plugin.ObjectTable.LocalPlayer;
        var afk = player != null && player.OnlineStatus.RowId == AfkStatus;
        Game = new GameContext(
            clientState.IsLoggedIn,
            condition[ConditionFlag.BoundByDuty] || condition[ConditionFlag.BoundByDuty56] || condition[ConditionFlag.BoundByDuty95],
            condition[ConditionFlag.InCombat],
            afk,
            config.ActionComments ? Actions.Current : Activity.None);

        var dead = player is { IsDead: true };
        if (dead && !wasDead && config.GameReactions)
        {
            Sim.OnPlayerDeath();
            Speech.Say("g_death", Sim.Pet, Now);
        }

        wasDead = dead;
    }

    private void OnDutyCompleted(IDutyStateEventArgs args)
    {
        var kind = dutyKinds.Of(args.ContentFinderCondition.RowId);
        var (nuts, first) = Sim.OnDutyCompleted(kind);
        ChatLine(Loc.Chat(first ? "daily.duty_first" : "daily.duty_nuts", nuts, Loc.T("duty." + kind)));
        if (!config.GameReactions)
            return;

        // La mitad de las veces comenta el tipo de contenido (mazmorra, primal o incursión); si no, algo general.
        var category = kind switch
        {
            DutyKind.Dungeon or DutyKind.DeepDungeon => "g_done_dungeon",
            DutyKind.Trial or DutyKind.TrialExtreme => "g_done_trial",
            DutyKind.Raid or DutyKind.Savage or DutyKind.Ultimate => "g_done_raid",
            _ => "g_dutydone",
        };
        Speech.Say(rng.Next(2) == 0 ? category : "g_dutydone", Sim.Pet, Now);
    }

    /// <summary>Has acariciado al Paissa del huerto: a veces el moogle lo comenta.</summary>
    public void ButlerPetted()
    {
        if (!config.Speech || Speech.Speaking(Now) || Sim.Pet.Sleeping || rng.NextDouble() > 0.6)
            return;
        Speech.Say("h_paissa_pet", Sim.Pet, Now);
    }

    private void OnLevelChanged(uint classJobId, uint level)
    {
        Sim.OnLevelUp();
        if (config.GameReactions)
            Speech.Say("g_levelup", Sim.Pet, Now);
    }

    private void OnLogin() => loginGreet = true;

    /// <summary>El saludo al entrar, ya con el moogle de este personaje cargado.</summary>
    private void LoginGreet()
    {
        if (!loginGreet)
            return;
        loginGreet = false;
        if (config.GameReactions && Sim.Pet.Created)
            Speech.Say("g_login", Sim.Pet, Now);
    }

    private void OnPetEvent(PetEvent e)
    {
        Animator.OnEvent(e);
        Speech.React(e, Sim.Pet, Now);
        var cue = e.Kind switch
        {
            PetEventKind.Ate or PetEventKind.Favorite => SoundCue.Eat,
            PetEventKind.Played => SoundCue.Play,
            PetEventKind.Cleaned => SoundCue.Clean,
            PetEventKind.Petted => SoundCue.Pet,
            PetEventKind.FellAsleep => SoundCue.Sleep,
            PetEventKind.WokeUp => SoundCue.Wake,
            PetEventKind.Hatched => SoundCue.Hatch,
            PetEventKind.Grew or PetEventKind.Evolved => SoundCue.Evolve,
            PetEventKind.Celebrate or PetEventKind.Found => SoundCue.Celebrate,
            PetEventKind.Bought => SoundCue.Buy,
            PetEventKind.Cranky => SoundCue.Cranky,
            PetEventKind.TummyAche or PetEventKind.GotSick or PetEventKind.Comfort or PetEventKind.Refused or PetEventKind.Full => SoundCue.Sad,
            PetEventKind.NutsEarned => SoundCue.Coin,
            _ => (SoundCue?)null,
        };
        if (cue is { } c)
            Sounds.Play(c);
        dirty = true;
    }

    private void OnUnlocked(AchievementDef achievement)
    {
        PendingToasts.Enqueue(achievement);
        Sounds.PlayChat(config.AchievementSound);
        dirty = true;
    }

    private void OnSpoke(string text)
    {
        Sounds.Play(SoundCue.Speak);
        if (config.SpeechToChat)
            chat.Print(new XivChatEntry { Message = new SeStringBuilder().AddUiForeground($"{Sim.Pet.Name}: ", 48).AddText(text).Build(), Type = XivChatType.Echo });
    }



    /// <summary>Lo que ya ha pasado de la aventura en curso (para comentar lo nuevo) y si estaba fuera.</summary>
    private int advSeen = -1;

    /// <summary>La última pregunta de la aventura que ha dicho en voz alta.</summary>
    private string? advAsked;
    private bool wasAway;

    /// <summary>Al cargar otro moogle: lo que sabía de la aventura del anterior no vale (si no, diría que ha vuelto sin haberse ido).</summary>
    private void ResetAdventureTalk()
    {
        wasAway = Sim.Adventure.Away;
        advSeen = -1;
        advAsked = null;
    }

    /// <summary>El moogle comenta lo que le pasa en la aventura y, al volver, cómo le ha ido (en su bocadillo, nunca en el chat del juego).</summary>

    /// <summary>Respondes a la pregunta de la aventura: el moogle reacciona al momento.</summary>
    public AdvEvent? AnswerQuestion(int option)
    {
        if (Sim.Adventure.Answer(option) is not { } ev)
            return null;
        advSeen = Sim.Adventure.SoFar.Count();
        Speech.Clear();
        if (config.Speech)
            Speech.Say(ChoiceCategory(ev), Sim.Pet, Now);
        Sounds.Play(ev.Result is "bad" ? SoundCue.Sad : SoundCue.Coin);
        Save();
        return ev;
    }

    private static string ChoiceCategory(AdvEvent e) => e.Result switch
    {
        "good" => "adv_q_good",
        "bad" => "adv_q_bad",
        "healed" => "adv_heal",
        "found" => "adv_treasure",
        "nothing" => "adv_q_nothing",
        "rest" => "adv_q_rest",
        _ => "adv_q_calm",
    };
    private void AdventureTalk()
    {
        var adv = Sim.Adventure;
        if (wasAway && !adv.Away && adv.Data.Last is { } last)
        {
            Speech.Say("adv_back_" + last.Outcome.ToString().ToLowerInvariant(), Sim.Pet, Now);
            Sounds.Play(last.Outcome is AdvOutcome.Fail or AdvOutcome.Recalled ? SoundCue.Sad : SoundCue.Celebrate);
        }

        wasAway = adv.Away;
        if (!adv.Away)
        {
            advSeen = -1;
            return;
        }

        // Preguntas: las que caducaron las decide él; la nueva la dice en voz alta una vez.
        adv.DecideExpired();
        if (adv.OpenQuestion is { } q && q.Id + q.At != advAsked)
        {
            advAsked = q.Id + q.At;
            if (config.Speech)
            {
                Speech.SayText(Loc.T("adv.q." + q.Id) + " " + Loc.T("adv.q_hint"), Sim.Pet, Now, 12);
                Sounds.Play(SoundCue.Click);
            }
        }

        var events = adv.SoFar.ToList();
        if (advSeen < 0)
            advSeen = events.Count;
        if (events.Count <= advSeen)
            return;
        var e = events[^1];
        advSeen = events.Count;
        if (!config.Speech || Speech.Speaking(Now))
            return;
        var category = e.Kind switch
        {
            AdvEventKind.Win => "adv_win",
            AdvEventKind.Lose => e.Healed ? "adv_heal" : "adv_lose",
            AdvEventKind.Find => e.Treasure != null ? "adv_treasure" : "adv_find",
            AdvEventKind.Retreat => "adv_retreat",
            AdvEventKind.Rest => "adv_rest",
            AdvEventKind.Choice => ChoiceCategory(e),
            _ => "adv_walk",
        };
        Speech.Say(category, Sim.Pet, Now);
    }
    /// <summary>Lo que más le urge para avisar en voz alta (umbral algo más bajo que el del bocadillo).</summary>
    private string? NeedToWarn()
    {
        var p = Sim.Pet;
        if (!p.Created || p.Stage == Stage.Egg || Sim.Away)
            return null;
        if (p.Sick)
            return "sick";
        if (p.Sleeping)
            return null;
        if (p.Hunger < 25)
            return "hunger";
        if (p.Energy < 15)
            return "energy";
        if (p.Poops >= 2 || p.Hygiene < 25)
            return "hygiene";
        if (p.Happiness < 25)
            return "happy";
        return null;
    }

    /// <summary>
    /// El moogle dice lo que necesita en cuanto lo necesita y lo recuerda cada pocos minutos mientras siga igual.
    /// No interrumpe si ya está hablando ni mientras se juega a un minijuego.
    /// </summary>
    private void CheckWarnings()
    {
        var need = config.NeedWarnings ? NeedToWarn() : null;
        if (need == null)
        {
            warnedNeed = null;
            return;
        }

        // Mismo aviso: cada N minutos. Necesidad nueva: como pronto 5 minutos tras el último aviso.
        var wait = need == warnedNeed ? Math.Max(5, config.NeedReminderMinutes) * 60.0 : 300.0;
        if (Now - warnedAt < wait || Now - Speech.LastSaid < 30 || Speech.Speaking(Now) || Busy)
            return;
        if (Speech.Say("warn_" + need, Sim.Pet, Now))
        {
            warnedNeed = need;
            warnedAt = Now;
        }
    }

    /// <summary>Avisa por el chat una vez cuando una necesidad baja mucho (y otra vez si se recupera y vuelve a bajar).</summary>
    private void CheckAlerts()
    {
        var p = Sim.Pet;
        if (!p.Created || p.Stage == Stage.Egg || Sim.Away)
            return;
        Alert("hunger", p.Hunger < 20, p.Hunger > 45);
        Alert("happy", p.Happiness < 20, p.Happiness > 45);
        Alert("hygiene", p.Hygiene < 20, p.Hygiene > 45);
        Alert("energy", p.Energy < 10 && !p.Sleeping, p.Energy > 40);
        Alert("sick", p.Sick, !p.Sick);
    }

    private void Alert(string need, bool low, bool recovered)
    {
        alerted.TryGetValue(need, out var done);
        if (recovered && done)
        {
            alerted[need] = false;
            return;
        }

        if (!low || done)
            return;
        alerted[need] = true;
        if (!config.ChatAlerts || !clientState.IsLoggedIn)
            return;
        chat.Print(new XivChatEntry
        {
            Message = new SeStringBuilder().AddUiForeground("[Pocket Mog] ", 48).AddText(Loc.Chat("alert." + need, Sim.Pet.Name)).Build(),
            Type = XivChatType.Echo,
        });
    }
}
