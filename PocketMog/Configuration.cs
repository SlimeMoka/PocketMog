using System;
using System.Collections.Generic;
using Dalamud.Configuration;
using PocketMog.Localization;

namespace PocketMog;

/// <summary>Preferencias de la interfaz. El moogle y tu progreso van aparte, en pocketmog.json.</summary>
[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 3;

    /// <summary>Idioma de la interfaz (null = el de Dalamud la primera vez).</summary>
    public Language? Language { get; set; }

    /// <summary>Ventana pequeña visible.</summary>
    public bool MiniOpen { get; set; } = true;

    /// <summary>Ya ha abierto la guía alguna vez (si no, el icono de información parpadea).</summary>
    public bool GuideSeen { get; set; }

    /// <summary>Apartados de la guía de sitios desbloqueados que ya se han enseñado.</summary>
    public List<string> GuideKnown { get; set; } = new();

    /// <summary>Última versión cuyas novedades se han abierto (si no es la instalada, el botón de novedades parpadea).</summary>
    public string? NewsSeen { get; set; }

    /// <summary>Mira en GitHub si hay una versión nueva para avisar.</summary>
    public bool CheckUpdates { get; set; } = true;

    /// <summary>Tamaño de la ventana pequeña (0.6 - 2).</summary>
    public float MiniScale { get; set; } = 1f;

    /// <summary>Opacidad del fondo de la ventana pequeña (0 = transparente).</summary>
    public float MiniBgAlpha { get; set; } = 0.35f;

    /// <summary>Dibuja el fondo de la habitación en la ventana pequeña.</summary>
    public bool MiniShowRoom { get; set; }

    public bool MiniShowBars { get; set; } = true;

    /// <summary>La ventana pequeña no se mueve.</summary>
    public bool MiniLocked { get; set; }

    /// <summary>Ya ha visto el aviso de cómo se mueve la ventana pequeña (sale la primera vez que se minimiza).</summary>
    public bool MiniHintSeen { get; set; }

    /// <summary>Los clics atraviesan la ventana pequeña (no se puede tocar al moogle).</summary>
    public bool MiniClickThrough { get; set; }

    public bool HideInCombat { get; set; } = true;

    public bool HideInCutscene { get; set; } = true;

    public bool HideInDuty { get; set; }

    /// <summary>Avisa por el chat cuando el moogle necesita algo.</summary>
    public bool ChatAlerts { get; set; } = true;

    /// <summary>El moogle dice a veces el nombre de tu personaje.</summary>
    public bool SayPlayerName { get; set; } = true;

    /// <summary>El moogle dice en voz alta (bocadillo y voz) cuando tiene hambre, sueño, está sucio, triste o malito.</summary>
    public bool NeedWarnings { get; set; } = true;

    /// <summary>El moogle imita los emotes de tu personaje (/dance, /wave...).</summary>
    public bool MimicEmotes { get; set; } = true;

    /// <summary>El moogle comenta cosas del huerto (muy de vez en cuando).</summary>
    public bool GardenTalk { get; set; } = true;

    /// <summary>Minutos mínimos entre comentarios del huerto.</summary>
    public int GardenTalkMinutes { get; set; } = 30;

    /// <summary>Cada cuántos minutos lo vuelve a recordar si nadie le hace caso.</summary>
    public int NeedReminderMinutes { get; set; } = 20;

    /// <summary>El moogle habla de vez en cuando con bocadillos.</summary>
    public bool Speech { get; set; } = true;

    /// <summary>Cada cuánto habla por su cuenta (segundos de media).</summary>
    public int SpeechInterval { get; set; } = 600;

    /// <summary>Repite lo que dice en tu chat (solo lo ves tú).</summary>
    public bool SpeechToChat { get; set; }

    /// <summary>Soniditos al comer, jugar, bañarse...</summary>
    public bool Sounds { get; set; } = true;

    /// <summary>Volumen de la voz del moogle (0-100). Suena por Windows, no por el juego.</summary>
    public int SoundVolume { get; set; } = 50;

    /// <summary>Tono de la voz (0.7 grave - 1.4 aguda).</summary>
    public float VoicePitch { get; set; } = 1f;

    /// <summary>Los vecinos del pueblo hablan cada uno con su voz.</summary>
    public bool NeighborVoices { get; set; } = true;

    /// <summary>Efecto de sonido del chat (&lt;se.N&gt;, 1-16) al conseguir un logro; 0 = sin sonido.</summary>
    public int AchievementSound { get; set; } = 6;

    /// <summary>El moogle reacciona a lo que pasa en el juego.</summary>
    public bool GameReactions { get; set; } = true;

    /// <summary>Qué hora siguen los fondos (día, atardecer y noche).</summary>
    public Game.DayCycle DayCycle { get; set; } = Game.DayCycle.Eorzea;

    /// <summary>Enseñar la hora de Eorzea y la real en la ventana grande.</summary>
    public bool ShowClocks { get; set; } = true;

    /// <summary>Transparencia del fondo de las ventanas: 0 = opacas, 0,85 = casi invisibles. Se cambia arriba, junto a la hora.</summary>
    public float WindowTransparency { get; set; } = 0.1f;

    /// <summary>Velocidad de los combates de la torre: 1, 2 o 3.</summary>
    public int TowerSpeed { get; set; } = 1;

    /// <summary>Estilo de la interfaz: false = Rústico (madera), true = Simple (piedra).</summary>
    public bool ClassicHud { get; set; }

    /// <summary>La escena del huerto se ve en grande.</summary>
    public bool GardenBig { get; set; }

    /// <summary>El pueblo y la granja se ven en grande.</summary>
    public bool TownBig { get; set; }

    /// <summary>La casa se ve en grande (en Cuidar, Armario y Casa).</summary>
    public bool HomeBig { get; set; }

    /// <summary>La torre se ve en grande.</summary>
    public bool TowerBig { get; set; }

    /// <summary>Los minijuegos se ven en grande.</summary>
    public bool GamesBig { get; set; }

    /// <summary>El lago y los bosques se ven en grande.</summary>
    public bool WildBig { get; set; }

    /// <summary>Ya ha visto el cartel que explica el interruptor de estilo (sale la primera vez).</summary>
    public bool StyleHintSeen { get; set; }

    /// <summary>Pantallas cuya explicación ya se ha visto: a partir de ahí se guarda en su botón Ayuda.</summary>
    public HashSet<string> HelpSeen { get; set; } = new();

    /// <summary>Partes de una pantalla que el jugador ha plegado; las demás salen abiertas.</summary>
    public HashSet<string> Folded { get; set; } = new();

    /// <summary>El moogle comenta a veces lo que haces (pescar, luchar, fabricar...).</summary>
    public bool ActionComments { get; set; } = true;

    /// <summary>Probabilidad (%) de que comente una acción al empezarla.</summary>
    public int ActionCommentChance { get; set; } = 10;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
