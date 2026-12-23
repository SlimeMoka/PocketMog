using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Ventana de ajustes (se abre con el engranaje): general, ventana pequeña, voz y sonido, habla y datos.</summary>
public sealed class SettingsWindow : Window
{
    private static readonly (FontAwesomeIcon, string)[] TabKeys =
    {
        (FontAwesomeIcon.Cog, "set.tab_general"),
        (FontAwesomeIcon.WindowRestore, "set.tab_mini"),
        (FontAwesomeIcon.VolumeUp, "set.tab_sound"),
        (FontAwesomeIcon.Comment, "set.tab_speech"),
        (FontAwesomeIcon.Database, "set.tab_data"),
    };

    private readonly Plugin plugin;
    private readonly Random rng = new();
    private int tab;
    private int newEggStep;
    private string redeemCode = string.Empty;
    private string? redeemMessage;
    private bool redeemOk;
    private int resetStep;
    private string renameBuffer = string.Empty;

    public SettingsWindow(Plugin plugin)
        : base("Pocket Mog###PocketMogSettings")
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(470, 420), MaximumSize = new Vector2(1000, 1200) };
        Size = new Vector2(540, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    private PetService Service => plugin.Service;

    private PetSim Sim => Service.Sim;

    private Configuration Config => plugin.Config;

    public override void OnOpen() => renameBuffer = Sim.Pet.Name;

    /// <summary>Solo con el personaje dentro del juego.</summary>
    public override bool DrawConditions() => Plugin.InGame;

    public override void PreDraw()
    {
        WindowName = $"Pocket Mog · {Loc.T("tab.settings")}###PocketMogSettings";
        UiKit.PushTheme();
    }

    public override void PostDraw() => UiKit.PopTheme();

    public override void Draw()
    {
        UiKit.WindowBack();
        using var wrapAll = ImRaii.TextWrapPos(0);
        var tabs = new (FontAwesomeIcon, string)[TabKeys.Length];
        for (var i = 0; i < tabs.Length; i++)
            tabs[i] = (TabKeys[i].Item1, Loc.T(TabKeys[i].Item2));
        QuickToggles();
        tab = PillTabs("settabs", tabs, tab, sub: false);
        UiKit.Line();

        using var child = ImRaii.Child("##setbody", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        var changed = tab switch
        {
            0 => General(),
            1 => Mini(),
            2 => Sound(),
            3 => Speech(),
            _ => Data(),
        };
        if (changed)
            Config.Save();
    }


    /// <summary>Lo más buscado, siempre arriba: quitar el sonido y los mensajes del moogle de un clic.</summary>
    private void QuickToggles()
    {
        var changed = false;
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Config.Sounds ? Good : Dim, (Config.Sounds ? FontAwesomeIcon.VolumeUp : FontAwesomeIcon.VolumeMute).ToIconString());
        ImGui.SameLine();
        changed |= Check("set.quick_sound", Config.Sounds, v => Config.Sounds = v);
        NextToggle("set.quick_speech");
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Config.Speech ? Good : Dim, (Config.Speech ? FontAwesomeIcon.CommentDots : FontAwesomeIcon.CommentSlash).ToIconString());
        ImGui.SameLine();
        changed |= Check("set.quick_speech", Config.Speech, v => Config.Speech = v);
        NextToggle("set.quick_chat");
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Config.ChatAlerts ? Good : Dim, FontAwesomeIcon.Comments.ToIconString());
        ImGui.SameLine();
        changed |= Check("set.quick_chat", Config.ChatAlerts, v => Config.ChatAlerts = v);
        if (changed)
            Config.Save();
        ImGui.Spacing();
    }

    /// <summary>Siguiente interruptor rápido en la misma línea, o en la de abajo si no cabe.</summary>
    private static void NextToggle(string key)
    {
        ImGui.SameLine(0, 24 * S);
        float icon;
        using (ImRaii.PushFont(UiBuilder.IconFont))
            icon = ImGui.CalcTextSize(FontAwesomeIcon.CommentDots.ToIconString()).X;
        var style = ImGui.GetStyle();
        WrapIfNeeded(icon + style.ItemSpacing.X + ImGui.GetFrameHeight() + style.ItemInnerSpacing.X + ImGui.CalcTextSize(Loc.T(key)).X);
    }
    private bool General()
    {
        var changed = false;
        Section(Loc.T("set.language"), FontAwesomeIcon.Language);
        var lang = (int)Loc.Current;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.Combo("##lang", ref lang, Loc.LanguageLabels, Loc.LanguageLabels.Length))
        {
            Loc.Current = (Language)lang;
            Config.Language = Loc.Current;
            changed = true;
        }

        if (Sim.Pet.Created)
        {
            Section(Loc.T("set.name"), FontAwesomeIcon.Signature);
            ImGui.TextUnformatted(Sim.Pet.Name);
            ImGui.TextColored(Dim, Loc.T("fantasia.name_locked"));
            if (Sim.Profile.FantasiaPotions > 0)
            {
                if (IconButton(FontAwesomeIcon.Flask, Loc.T("fantasia.use", Sim.Profile.FantasiaPotions)))
                    plugin.MainWindow.StartFantasia();
            }
            else
            {
                ImGui.TextColored(new Vector4(0.75f, 0.6f, 0.95f, 1), Loc.T("fantasia.need", PetSim.FantasiaPrice));
                if (IconButton(FontAwesomeIcon.Eye, Loc.T("fantasia.try")))
                    plugin.MainWindow.StartFantasia();
            }
        }

        Section(Loc.T("set.time"), FontAwesomeIcon.Clock);
        ImGui.TextColored(Dim, Loc.T("set.time_desc"));
        var cycle = (int)Config.DayCycle;
        var names = new string[Enum.GetValues<DayCycle>().Length];
        for (var i = 0; i < names.Length; i++)
            names[i] = Loc.T("cycle." + (DayCycle)i);
        ImGui.SetNextItemWidth(260 * S);
        if (ImGui.Combo("##cycle", ref cycle, names, names.Length))
        {
            Config.DayCycle = (DayCycle)cycle;
            changed = true;
        }

        ImGui.TextColored(Dim, Loc.T("set.time_now", GameClock.Format(GameClock.EorzeaHour), GameClock.RealNow.ToString("HH:mm")));
        changed |= Check("set.clocks", Config.ShowClocks, v => Config.ShowClocks = v);

        Section(Loc.T("set.redeem"), FontAwesomeIcon.Gift);
        ImGui.SetNextItemWidth(200 * S);
        var enter = ImGui.InputTextWithHint("##redeem", Loc.T("set.redeem_hint"), ref redeemCode, 40, ImGuiInputTextFlags.EnterReturnsTrue);
        ImGui.SameLine();
        if ((UiKit.Button(Loc.T("set.redeem_button")) || enter) && Sim.Pet.Created)
        {
            var result = RedeemCodes.Redeem(Sim, redeemCode, out var nuts, out var stamps, out var items, out var farmLevel, out var fullEnergy, out var adventureDone, out var adventureLevel, out var butler, out var thanks, out var climbs);
            var gifts = new System.Collections.Generic.List<string>();
            if (nuts > 0)
                gifts.Add(Loc.T("redeem.nuts", nuts));
            if (stamps > 0)
                gifts.Add(Loc.T("redeem.stamps", stamps));
            foreach (var item in items)
                gifts.Add(Loc.T("item." + item));
            if (farmLevel > 0)
                gifts.Add(Loc.T("redeem.farm", farmLevel));
            if (fullEnergy)
                gifts.Add(Loc.T("redeem.energy"));
            if (adventureDone)
                gifts.Add(Loc.T("redeem.adventure"));
            if (climbs)
                gifts.Add(Loc.T("redeem.climbs", Sim.Adventure.TowerRunsLeft));
            if (butler > 0)
                gifts.Add(Loc.T("redeem.butler_on"));
            else if (butler < 0)
                gifts.Add(Loc.T("redeem.butler_off"));
            if (adventureLevel)
                gifts.Add(Loc.T("redeem.adv_level", Loc.T("adv.role." + Sim.Adventure.Data.Role), Sim.Adventure.Level()));
            redeemMessage = result switch
            {
                RedeemResult.Ok => gifts.Count == 0 ? Loc.T(thanks ?? "set.redeem_nothing") : Loc.T("set.redeem_ok", string.Join(", ", gifts)) + (thanks != null ? "\n" + Loc.T(thanks) : string.Empty),
                RedeemResult.Used => Loc.T("set.redeem_used"),
                _ => Loc.T("set.redeem_bad"),
            };
            redeemOk = result == RedeemResult.Ok;
            if (redeemOk)
            {
                redeemCode = string.Empty;
                plugin.Service.Sounds.Play(Game.SoundCue.Celebrate);
            }
        }

        if (!Sim.Pet.Created)
            ImGui.TextColored(Dim, Loc.T("set.redeem_nomog"));
        else if (redeemMessage != null)
            using (ImRaii.PushColor(ImGuiCol.Text, redeemOk ? Good : Bad))
                ImGui.TextWrapped(redeemMessage);

        DrawBackups();
        return changed;
    }

    // ---------------- Copias de seguridad ----------------

    private System.Collections.Generic.List<Game.SaveStore.Backup>? backups;
    private double backupsAt;

    /// <summary>Copias del moogle de este personaje, para recuperarlo si algo sale mal (por ejemplo, al cambiar de versión).</summary>
    private void DrawBackups()
    {
        Section(Loc.T("set.backups"), FontAwesomeIcon.LifeRing);
        if (plugin.Service.LoadFailed)
            ImGui.TextColored(Bad, Loc.T("set.backups_failed"));
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("set.backups_hint"));
        if (backups == null || ImGui.GetTime() > backupsAt)
        {
            backups = plugin.Service.Backups();
            backupsAt = ImGui.GetTime() + 5;
        }

        if (backups.Count == 0)
            ImGui.TextColored(Dim, Loc.T("set.backups_none"));
        var label = Loc.T("set.backup_restore");
        using var grid = UiKit.Cards("##backups", 300, 2);
        if (!grid.Open)
            return;
        foreach (var b in backups.Take(10))
        {
            using var id = ImRaii.PushId(b.Path);
            var who = b.Created ? b.Name ?? "?" : Loc.T(b.Readable ? "set.backup_empty" : "set.backup_bad");
            using var card = grid.Next();
            card.Body(26 * S, UiKit.SideWidth(label), () =>
            {
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(24 * S));
                UiKit.CenteredIcon(ImGui.GetWindowDrawList(), FontAwesomeIcon.Save, pos + new Vector2(12 * S), 18 * S, Vg.Col(255, 212, 96), 1.2f);
            }, () =>
            {
                ImGui.TextUnformatted(who);
                ImGui.TextColored(Dim, $"{b.When:dd/MM/yyyy HH:mm} · {Loc.T("set.backup_" + b.Kind)}");
            }, !b.Created ? null : () =>
            {
                if (UiKit.SideButton(label))
                {
                    plugin.RescueWindow.AskRestore(b);
                    backups = null;
                }

                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(Loc.T("set.backup_tip"));
            });
            if (backups == null)
                return;
        }
    }

    private bool Mini()
    {
        var changed = false;
        Section(Loc.T("set.mini"), FontAwesomeIcon.WindowRestore);
        changed |= Check("set.mini_open", Config.MiniOpen, v => Config.MiniOpen = v);
        var miniScale = Config.MiniScale;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.SliderFloat(Loc.T("set.mini_scale"), ref miniScale, 0.6f, 3f, "%.1f"))
        {
            Config.MiniScale = miniScale;
            changed = true;
        }

        var alpha = Config.MiniBgAlpha;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.SliderFloat(Loc.T("set.mini_alpha"), ref alpha, 0f, 1f, "%.2f"))
        {
            Config.MiniBgAlpha = alpha;
            changed = true;
        }

        changed |= Check("set.mini_room", Config.MiniShowRoom, v => Config.MiniShowRoom = v);
        changed |= Check("set.mini_bars", Config.MiniShowBars, v => Config.MiniShowBars = v);
        changed |= Check("set.mini_lock", Config.MiniLocked, v => Config.MiniLocked = v);
        changed |= Check("set.mini_click", Config.MiniClickThrough, v => Config.MiniClickThrough = v);

        Section(Loc.T("set.hide"), FontAwesomeIcon.EyeSlash);
        changed |= Check("set.hide_combat", Config.HideInCombat, v => Config.HideInCombat = v);
        changed |= Check("set.hide_duty", Config.HideInDuty, v => Config.HideInDuty = v);
        changed |= Check("set.hide_cutscene", Config.HideInCutscene, v => Config.HideInCutscene = v);
        return changed;
    }

    private bool Sound()
    {
        var changed = false;
        Section(Loc.T("set.voice"), FontAwesomeIcon.Microphone);
        if (Sim.Pet.Created)
        {
            var voice = (int)Sim.Pet.Voice;
            var names = VoiceNames();
            ImGui.SetNextItemWidth(220 * S);
            if (ImGui.Combo("##voice", ref voice, names, names.Length))
            {
                Sim.Pet.Voice = (VoiceType)voice;
                Service.Sounds.Preview(Sim.Pet.Voice);
                Service.Save();
            }

            ImGui.SameLine();
            if (IconOnly(FontAwesomeIcon.Play, "testvoice", Loc.T("set.test")))
                Service.Sounds.Preview(Sim.Pet.Voice);
            ImGui.TextColored(Dim, Loc.T("voice." + Sim.Pet.Voice + ".desc"));
        }

        Section(Loc.T("set.sound"), FontAwesomeIcon.VolumeUp);
        changed |= Check("set.sounds", Config.Sounds, v => Config.Sounds = v);
        changed |= Check("set.neighbor_voices", Config.NeighborVoices, v => Config.NeighborVoices = v);
        var volume = Config.SoundVolume;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.SliderInt(Loc.T("set.volume"), ref volume, 0, 100))
        {
            Config.SoundVolume = volume;
            changed = true;
        }

        var pitch = Config.VoicePitch;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.SliderFloat(Loc.T("set.pitch"), ref pitch, 0.7f, 1.4f, "%.2f"))
        {
            Config.VoicePitch = pitch;
            changed = true;
        }

        ImGui.TextColored(Dim, Loc.T("set.sound_note"));
        var achvSound = Config.AchievementSound;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.SliderInt(Loc.T("set.achv_sound"), ref achvSound, 0, 16))
        {
            Config.AchievementSound = achvSound;
            changed = true;
        }

        ImGui.SameLine();
        WrapIfNeeded(ImGui.GetFrameHeight());
        if (IconOnly(FontAwesomeIcon.Play, "achvsound"))
            Service.Sounds.PlayChat(Config.AchievementSound);
        return changed;
    }

    private bool Speech()
    {
        var changed = false;
        Section(Loc.T("set.speech"), FontAwesomeIcon.Comment);
        changed |= Check("set.speech_on", Config.Speech, v => Config.Speech = v);
        changed |= Check("set.say_name", Config.SayPlayerName, v => Config.SayPlayerName = v);
        var interval = Config.SpeechInterval;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.SliderInt(Loc.T("set.speech_interval"), ref interval, 60, 1800, Loc.T("set.seconds")))
        {
            Config.SpeechInterval = interval;
            changed = true;
        }

        changed |= Check("set.speech_chat", Config.SpeechToChat, v => Config.SpeechToChat = v);

        Section(Loc.T("set.actions"), FontAwesomeIcon.Fish);
        ImGui.TextColored(Dim, Loc.T("set.actions_desc"));
        changed |= Check("set.actions_on", Config.ActionComments, v => Config.ActionComments = v);
        var chance = Config.ActionCommentChance;
        ImGui.SetNextItemWidth(200 * S);
        if (ImGui.SliderInt(Loc.T("set.actions_chance"), ref chance, 5, 100, "%d%%"))
        {
            Config.ActionCommentChance = chance;
            changed = true;
        }

        Section(Loc.T("set.alerts_title"), FontAwesomeIcon.Bell);
        changed |= Check("set.warn", Config.NeedWarnings, v => Config.NeedWarnings = v);
        using (ImRaii.Disabled(!Config.NeedWarnings))
        {
            var every = Config.NeedReminderMinutes;
            ImGui.SetNextItemWidth(200 * S);
            if (ImGui.SliderInt(Loc.T("set.warn_every"), ref every, 5, 60, Loc.T("set.minutes")))
            {
                Config.NeedReminderMinutes = every;
                changed = true;
            }
        }

        changed |= Check("set.alerts", Config.ChatAlerts, v => Config.ChatAlerts = v);
        changed |= Check("set.check_updates", Config.CheckUpdates, v => Config.CheckUpdates = v);

        changed |= Check("set.reactions", Config.GameReactions, v => Config.GameReactions = v);
        changed |= Check("set.mimic", Config.MimicEmotes, v => Config.MimicEmotes = v);

        Section(Loc.T("set.garden_title"), FontAwesomeIcon.Seedling);
        changed |= Check("set.garden_talk", Config.GardenTalk, v => Config.GardenTalk = v);
        using (ImRaii.Disabled(!Config.GardenTalk))
        {
            var gEvery = Config.GardenTalkMinutes;
            ImGui.SetNextItemWidth(200 * S);
            if (ImGui.SliderInt(Loc.T("set.garden_every"), ref gEvery, 5, 120, Loc.T("set.minutes")))
            {
                Config.GardenTalkMinutes = gEvery;
                changed = true;
            }
        }

        return changed;
    }

    private bool Data()
    {
        Section(Loc.T("set.reset"), FontAwesomeIcon.Egg);
        if (Sim.Pet.Created)
        {
            ImGui.TextWrapped(Loc.T("set.newegg.desc", Sim.Pet.Name));
            if (Sim.Adventure.Away)
            {
                // De aventura no: el huevo nuevo heredaría el viaje.
                newEggStep = 0;
                ImGui.TextColored(Dim, Loc.T("set.newegg_away", Sim.Pet.Name));
            }
            else if (newEggStep == 0)
            {
                if (IconButton(FontAwesomeIcon.Egg, Loc.T("set.newegg")))
                    newEggStep = 1;
            }
            else
            {
                ImGui.TextColored(Bad, Loc.T("set.newegg.confirm", Sim.Pet.Name));
                if (UiKit.Button(Loc.T("set.yes") + "##newegg"))
                {
                    newEggStep = 0;
                    plugin.MainWindow.StopGames();
                    Sim.NewEgg();
                    plugin.MainWindow.ResetDraft();
                    Service.Save();
                }

                ImGui.SameLine();
                if (UiKit.Button(Loc.T("set.cancel") + "##newegg"))
                    newEggStep = 0;
            }
        }

        ImGui.Spacing();
        ImGui.Spacing();
        ImGui.TextWrapped(Loc.T("set.reset_all.desc"));
        if (resetStep == 0)
        {
            using var red = ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.55f, 0.15f, 0.15f, 1));
            if (IconButton(FontAwesomeIcon.TrashAlt, Loc.T("set.reset_all")))
                resetStep = 1;
        }
        else
        {
            // Triple confirmación, como en el Blackjack.
            ImGui.TextColored(Bad, Loc.T("set.confirm" + resetStep));
            using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.55f, 0.15f, 0.15f, 1)))
            {
                if (UiKit.Button(Loc.T("set.yes") + $" ({resetStep}/3)##reset"))
                {
                    if (resetStep >= 3)
                    {
                        resetStep = 0;
                        plugin.MainWindow.StopGames();
                        Sim.FullReset();
                        plugin.MainWindow.ResetDraft();
                        Service.Save();
                    }
                    else
                    {
                        resetStep++;
                    }
                }
            }

            ImGui.SameLine();
            if (UiKit.Button(Loc.T("set.cancel") + "##reset"))
                resetStep = 0;
        }

        Section(Loc.T("set.about"), FontAwesomeIcon.InfoCircle);
        ImGui.TextColored(Dim, Loc.T("set.credits"));
        return false;
    }

    public static string[] VoiceNames()
    {
        var values = Enum.GetValues<VoiceType>();
        var names = new string[values.Length];
        for (var i = 0; i < values.Length; i++)
            names[i] = Loc.T("voice." + values[i]);
        return names;
    }
}
