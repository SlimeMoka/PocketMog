using System;
using System.Collections.Generic;

namespace PocketMog.Pet;

public enum Stage
{
    Egg,
    Baby,
    Child,
    Teen,
    Adult,
}

/// <summary>Evolución. Las de adolescente dependen de si lo has cuidado bien; las de adulto, de cómo.</summary>
public enum Form
{
    None,
    TeenGood,
    TeenGrumpy,
    Classic,
    Chef,
    Playful,
    Scholar,
    Adventurer,
    Grumpy,
    Royal,
    Courier,
    Bard,
    Dreamer,
    Mage,

    /// <summary>Le has criado entre plantas: lleva sombrero de paja con flor.</summary>
    Gardener,

    /// <summary>Le has dado muchos mimos: lleva una diadema de corazón.</summary>
    Sweetheart,
}

/// <summary>Tipo de cuerpo que eliges al crear el moogle.</summary>
public enum BodyType
{
    Round,
    Chubby,
    Slim,
    Fluffy,

    /// <summary>Moogle al estilo de Eorzea: cabeza grande, cuerpo pequeño y alas de murciélago.</summary>
    Eorzean,
}

public enum EarType
{
    Pointy,
    Round,
    Floppy,
    Long,
    Tiny,
}

public enum PomShape
{
    Round,
    Star,
    Heart,
    Double,
}

/// <summary>Personalidad aleatoria: cambia sus animaciones y qué necesidades le bajan más rápido.</summary>
public enum Personality
{
    Sleepy,
    Glutton,
    Playful,
    Shy,
    Tidy,
    Cheerful,
}

/// <summary>El moogle que estás criando ahora.</summary>
public sealed class PetData
{
    public string Name { get; set; } = "Mog";

    /// <summary>Falso hasta que lo creas en la pantalla de creación.</summary>
    public bool Created { get; set; }

    public BodyType Body { get; set; } = BodyType.Round;

    public EarType Ears { get; set; } = EarType.Pointy;

    public PomShape PomShape { get; set; } = PomShape.Round;

    /// <summary>Tamaño de las alas (0,6 = pequeñitas, 1,6 = enormes).</summary>
    public float WingSize { get; set; } = 1f;

    /// <summary>Cara elegida: ojos, boca, cejas, marcas, mechón y colores.</summary>
    public FaceData Face { get; set; } = new();

    /// <summary>Voz «kupo» elegida.</summary>
    public Game.VoiceType Voice { get; set; } = Game.VoiceType.Classic;

    public Personality Personality { get; set; } = Personality.Cheerful;

    public Stage Stage { get; set; } = Stage.Egg;

    public Form Form { get; set; } = Form.None;

    /// <summary>Horas de vida (solo cuenta con el juego abierto).</summary>
    public double AgeHours { get; set; }

    public DateTime BornUtc { get; set; } = DateTime.UtcNow;

    public float Hunger { get; set; } = 80;

    public float Happiness { get; set; } = 80;

    public float Energy { get; set; } = 80;

    public float Hygiene { get; set; } = 90;

    public float Health { get; set; } = 100;

    /// <summary>Cariño que te tiene (0-100).</summary>
    public float Affection { get; set; } = 20;

    public int Poops { get; set; }

    public bool Sleeping { get; set; }

    public bool Sick { get; set; }

    /// <summary>Horas hasta la próxima caquita.</summary>
    public double NextPoopHours { get; set; } = 1.2;

    /// <summary>Media de las necesidades muestreada cada minuto: decide la evolución.</summary>
    public double QualitySum { get; set; }

    public int QualitySamples { get; set; }

    public string FavoriteFood { get; set; } = "cake";

    public bool FavoriteKnown { get; set; }

    // Cuidados de este moogle (para su evolución).
    public int FeedCount { get; set; }

    public HashSet<string> FoodsEaten { get; set; } = new();

    public int PlayCount { get; set; }

    public int MinigamesPlayed { get; set; }

    public int CleanCount { get; set; }

    public int SleepCount { get; set; }

    public int Duties { get; set; }

    public int LevelUps { get; set; }

    /// <summary>Ratos de música (tambor, orquestrión): llevan al bardo.</summary>
    public int MusicCount { get; set; }

    /// <summary>Días distintos que has pasado con este moogle: llevan al cartero.</summary>
    public int DaysWith { get; set; }

    public string? LastDay { get; set; }

    /// <summary>Minijuegos jugados en difícil: llevan al mago.</summary>
    public int HardGames { get; set; }

    /// <summary>Trabajos en el huerto (plantar, regar, cosechar...): llevan al jardinero.</summary>
    public int GardenWork { get; set; }

    /// <summary>Caricias: llevan al cariñoso.</summary>
    public int Cuddles { get; set; }

    /// <summary>Segunda evolución: un adulto con muchísimo cariño y tiempo juntos se convierte en «Gran ...».</summary>
    public bool Ascended { get; set; }

    public DateTime LastSweetUtc { get; set; } = DateTime.MinValue;

    /// <summary>Cuándo podrá tomar otra bebida de energía (café, bebida energética, éter).</summary>
    public DateTime BoostReadyUtc { get; set; } = DateTime.MinValue;

    public int SweetStreak { get; set; }

    public DateTime LastPetUtc { get; set; } = DateTime.MinValue;

    public double Quality => QualitySamples == 0 ? 75 : QualitySum / QualitySamples;
}

/// <summary>Lo tuyo, que se conserva aunque empieces con un moogle nuevo.</summary>
public sealed class ProfileData
{
    public int Nuts { get; set; } = 100;

    public long NutsEarned { get; set; }

    /// <summary>Segundos jugados que llevas hacia la próxima nuez por tiempo (se guarda para no perderlo al recargar o cambiar de zona).</summary>
    public double NutProgress { get; set; }

    /// <summary>Comida guardada: id → unidades.</summary>
    public Dictionary<string, int> Pantry { get; set; } = new() { ["kupo_nut"] = 5, ["apple"] = 3, ["milk"] = 2 };

    public HashSet<string> Owned { get; set; } = new();

    /// <summary>Mapas (PlaceName) por los que has pasado: allí puede encontrar cosas el moogle.</summary>
    public HashSet<uint> VisitedMaps { get; set; } = new();

    /// <summary>Objetos encontrados en mapas, en total.</summary>
    public int FindsTotal { get; set; }

    /// <summary>Pociones de fantasía guardadas: cada una permite cambiar una vez el nombre y el aspecto del moogle.</summary>
    public int FantasiaPotions { get; set; }

    public int FantasiasUsed { get; set; }

    /// <summary>El huerto: parcelas, semillas, cesta, adornos y totales.</summary>
    public GardenData Garden { get; set; } = new();

    /// <summary>El Lago Moguri: peces guardados, álbum y récords.</summary>
    public LakeData Lake { get; set; } = new();

    public SeaData Sea { get; set; } = new();

    /// <summary>Los Bosques Moguris: bichos guardados, álbum y récords.</summary>
    public WoodsData Woods { get; set; } = new();

    /// <summary>El pueblo: vecinos, recados, historias, obras, museo y fragua.</summary>
    public TownData Town { get; set; } = new();

    /// <summary>La granja: animales, campo grande y tractor.</summary>
    public FarmData Farm { get; set; } = new();

    /// <summary>Aventuras del moogle.</summary>
    public AdventureData Adventure { get; set; } = new();

    /// <summary>Mueble puesto en cada hueco de la habitación.</summary>
    public Dictionary<Slot, string> Placed { get; set; } = new() { [Slot.WallLeft] = "furn_window", [Slot.Rug] = "furn_rug_red" };

    /// <summary>Dónde ha movido el jugador cada mueble (por id), en fracciones del ancho y del alto de la escena. Sin entrada: su sitio de siempre.</summary>
    public Dictionary<string, FurniturePos> Moved { get; set; } = new();

    public string Background { get; set; } = "bg_house";

    /// <summary>Título elegido para el nombre del moogle.</summary>
    public string Title { get; set; } = "title_none";

    /// <summary>Skin elegida en cada parte del moogle.</summary>
    public Dictionary<SkinPart, string> Skin { get; set; } = new();

    /// <summary>No ponerle la ropa de su evolución (gorro, bufanda, bolsa, capa...).</summary>
    public bool PlainForm { get; set; }

    /// <summary>Logros conseguidos: id → cuándo.</summary>
    public Dictionary<string, DateTime> Achievements { get; set; } = new();

    /// <summary>Marcas sueltas para logros de momentos concretos.</summary>
    public HashSet<string> Flags { get; set; } = new();

    // Totales de siempre (todos los moogles).
    public int Generation { get; set; } = 1;

    public HashSet<Form> FormsRaised { get; set; } = new();

    /// <summary>Formas que han llegado a la segunda evolución.</summary>
    public HashSet<Form> FormsAscended { get; set; } = new();

    public int TotalFeeds { get; set; }

    public HashSet<string> FoodsEver { get; set; } = new();

    public int TotalPlays { get; set; }

    public int TotalCleans { get; set; }

    public int TotalPets { get; set; }

    public int TotalSleeps { get; set; }

    public int TotalDuties { get; set; }

    /// <summary>Partidas de Frontline terminadas.</summary>
    public int TotalFrontlines { get; set; }

    /// <summary>Mazmorras terminadas.</summary>
    public int TotalDungeons { get; set; }

    /// <summary>Trials terminados (normales y extremos).</summary>
    public int TotalTrials { get; set; }

    /// <summary>Raids normales y de alianza terminadas (sin savage ni ultimate).</summary>
    public int TotalNormalRaids { get; set; }

    /// <summary>Contenidos terminados por tipo ("Dungeon", "Savage"...).</summary>
    public Dictionary<string, int> DutyKinds { get; set; } = new();

    /// <summary>Misiones diarias del juego terminadas (tribus, sociedades aliadas...).</summary>
    public int TotalDailyQuests { get; set; }

    /// <summary>Tareas diarias del moogle recogidas.</summary>
    public int TotalDailyTasks { get; set; }

    /// <summary>Días con todas las tareas diarias hechas.</summary>
    public int TotalDailyAll { get; set; }

    /// <summary>Días seguidos con todas las tareas diarias hechas (y la mejor racha).</summary>
    public int DailyStreak { get; set; }

    public int DailyBestStreak { get; set; }

    /// <summary>Último día de juego con todas las tareas hechas.</summary>
    public string? LastAllDay { get; set; }

    /// <summary>Veces que el primer contenido de un tipo en el día ha pagado doble.</summary>
    public int DutyDoubles { get; set; }

    /// <summary>Ruletas diarias completadas.</summary>
    public int TotalRoulettes { get; set; }

    /// <summary>Sellos kupo: la moneda de las tareas diarias, para la tienda especial.</summary>
    public int Stamps { get; set; }

    public int StampsEarned { get; set; }

    /// <summary>Logros cuyas nueces y sellos ya se han pagado (cada uno, una sola vez).</summary>
    public HashSet<string>? PaidAchievements { get; set; }

    /// <summary>Sellos kupo gastados en el Bazar Kupo.</summary>
    public int StampsSpent { get; set; }

    /// <summary>Bebidas de energía tomadas (café, bebida energética, éter).</summary>
    public int BoostDrinks { get; set; }

    /// <summary>Partidas a dos jugadas contra otro jugador (enlazado).</summary>
    public int DuoGames { get; set; }

    /// <summary>Partidas a dos ganadas contra otro jugador.</summary>
    public int DuoWins { get; set; }

    public int TennisWins { get; set; }

    public int HangmanWins { get; set; }

    public int CardWins { get; set; }

    public int SnowWins { get; set; }

    public int FleetWins { get; set; }

    /// <summary>Partidas a dos ganadas contra el bot.</summary>
    public int BotWins { get; set; }

    /// <summary>Huellas de los códigos de canje ya usados por este personaje.</summary>
    public HashSet<string> RedeemedCodes { get; set; } = new();

    /// <summary>Las tareas diarias de hoy.</summary>
    public DailyData Daily { get; set; } = new();

    public int TotalLevelUps { get; set; }

    public int TotalDeaths { get; set; }

    public int TotalCures { get; set; }

    public int CatchBest { get; set; }

    public int CupsWins { get; set; }

    public int CupsBestStreak { get; set; }

    /// <summary>Mejor marca de cada minijuego y dificultad: "catch_hard" → puntos.</summary>
    public Dictionary<string, int> GameBest { get; set; } = new();

    public int HardGamesPlayed { get; set; }

    public int MinigamesPlayed { get; set; }

    /// <summary>Días distintos (fecha local) en que has visto a tu moogle.</summary>
    public HashSet<string> DaysSeen { get; set; } = new();

    public double TotalHours { get; set; }
}

public sealed class SaveData
{
    public int Version { get; set; } = 1;

    public PetData Pet { get; set; } = new();

    public ProfileData Profile { get; set; } = new();

    public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// El jugador dejó al personaje sin moogle a propósito («Nuevo huevo» o «Borrar todo»):
    /// así la recuperación automática no le devuelve el moogle de antes.
    /// </summary>
    public bool ResetOnPurpose { get; set; }
}

/// <summary>Posición de un mueble movido por el jugador: fracciones (0-1) del ancho y del alto de la escena.</summary>
public sealed class FurniturePos
{
    public float X { get; set; }

    public float Y { get; set; }
}
