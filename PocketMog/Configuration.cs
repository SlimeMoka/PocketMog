using System;
using System.Collections.Generic;
using Dalamud.Configuration;
using PocketMog.Localization;

namespace PocketMog;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 3;

    public Language? Language { get; set; }

    public bool MiniOpen { get; set; } = true;

    public bool GuideSeen { get; set; }

    public List<string> GuideKnown { get; set; } = new();

    public string? NewsSeen { get; set; }

    public bool CheckUpdates { get; set; } = true;

    public float MiniScale { get; set; } = 1f;

    public float MiniBgAlpha { get; set; } = 0.35f;

    public bool MiniShowRoom { get; set; }

    public bool MiniShowBars { get; set; } = true;

    public bool MiniLocked { get; set; }

    public bool MiniHintSeen { get; set; }

    public bool MiniClickThrough { get; set; }

    public bool HideInCombat { get; set; } = true;

    public bool HideInCutscene { get; set; } = true;

    public bool HideInDuty { get; set; }

    public bool ChatAlerts { get; set; } = true;

    public bool SayPlayerName { get; set; } = true;

    public bool NeedWarnings { get; set; } = true;

    public bool MimicEmotes { get; set; } = true;

    public bool GardenTalk { get; set; } = true;

    public int GardenTalkMinutes { get; set; } = 30;

    public int NeedReminderMinutes { get; set; } = 20;

    public bool Speech { get; set; } = true;

    public int SpeechInterval { get; set; } = 600;

    public bool SpeechToChat { get; set; }

    public bool Sounds { get; set; } = true;

    public int SoundVolume { get; set; } = 50;

    public float VoicePitch { get; set; } = 1f;

    public bool NeighborVoices { get; set; } = true;

    public int AchievementSound { get; set; } = 6;

    public bool GameReactions { get; set; } = true;

    public Game.DayCycle DayCycle { get; set; } = Game.DayCycle.Eorzea;

    public bool ShowClocks { get; set; } = true;

    public float WindowTransparency { get; set; } = 0.1f;

    public int TowerSpeed { get; set; } = 1;

    public bool ClassicHud { get; set; }

    public bool GardenBig { get; set; }

    public bool TownBig { get; set; }

    public bool HomeBig { get; set; }

    public bool TowerBig { get; set; }

    public bool GamesBig { get; set; }

    public bool WildBig { get; set; }

    public bool StyleHintSeen { get; set; }

    public HashSet<string> HelpSeen { get; set; } = new();

    public HashSet<string> Folded { get; set; } = new();

    public bool ActionComments { get; set; } = true;

    public int ActionCommentChance { get; set; } = 10;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
