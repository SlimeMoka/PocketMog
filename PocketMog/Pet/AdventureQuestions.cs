using System.Linq;

namespace PocketMog.Pet;

/// <summary>Qué tipo de decisión es cada respuesta (el jugador no lo ve: solo lee la opción).</summary>
public enum ChoiceKind
{
    /// <summary>Lo prudente: un poco de experiencia segura.</summary>
    Safe,

    /// <summary>Arriesgado: tesoro mejor de lo normal o se hace daño.</summary>
    Risky,

    /// <summary>Explorar: equipo, tesoro o nada.</summary>
    Explore,

    /// <summary>Descansar: vuelve menos cansado.</summary>
    Rest,
}

/// <summary>Una pregunta que el moogle te hace en la aventura. Textos: adv.q.{Id} y adv.q.{Id}.{opción}. Place: solo en ese sitio (null = en cualquiera).</summary>
public sealed record QuestionDef(string Id, ChoiceKind[] Options, string? Place = null);

/// <summary>Una pregunta pendiente de la aventura en curso (horas desde la salida).</summary>
public sealed class AdvQuestion
{
    /// <summary>Cuándo te lo pregunta.</summary>
    public double At { get; set; }

    /// <summary>Hasta cuándo espera tu respuesta; después decide él.</summary>
    public double Deadline { get; set; }

    public string Id { get; set; } = string.Empty;
}

public static class QuestionCatalog
{
    /// <summary>Tiempo máximo que espera tu respuesta (horas): 15 minutos.</summary>
    public const double Window = 0.25;

    public static readonly QuestionDef[] All =
    {
        new("path", new[] { ChoiceKind.Safe, ChoiceKind.Risky }),
        new("chest", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("nap", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),
        new("noise", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("traveler", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("river", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("hole", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("berries", new[] { ChoiceKind.Rest, ChoiceKind.Risky, ChoiceKind.Safe }),
        new("sleeping", new[] { ChoiceKind.Risky, ChoiceKind.Explore, ChoiceKind.Safe }),
        new("map", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("night", new[] { ChoiceKind.Rest, ChoiceKind.Explore }),
        new("bridge", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("fountain", new[] { ChoiceKind.Rest, ChoiceKind.Risky, ChoiceKind.Safe }),
        new("statue", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("merchant", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("feathers", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("fog", new[] { ChoiceKind.Risky, ChoiceKind.Rest }),
        new("kitten", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("sing", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("tree", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("door", new[] { ChoiceKind.Explore, ChoiceKind.Risky, ChoiceKind.Safe }),
        new("ring", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("picnic", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),
        new("tracks", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("well", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("kite", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("rain", new[] { ChoiceKind.Rest, ChoiceKind.Explore }),
        new("bell", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("moogle", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("stew", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),
        new("eyes", new[] { ChoiceKind.Risky, ChoiceKind.Explore, ChoiceKind.Safe }),
        new("tower", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("riddle", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("star", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),

        // Solo en un sitio (salen más a menudo allí).
        new("flowers", new[] { ChoiceKind.Rest, ChoiceKind.Safe }, "meadow"),
        new("bunny", new[] { ChoiceKind.Explore, ChoiceKind.Safe }, "meadow"),
        new("hive", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "meadow"),
        new("trunk", new[] { ChoiceKind.Explore, ChoiceKind.Safe }, "forest"),
        new("den", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "forest"),
        new("spring", new[] { ChoiceKind.Rest, ChoiceKind.Explore }, "forest"),
        new("bottle", new[] { ChoiceKind.Explore, ChoiceKind.Safe }, "coast"),
        new("tide", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "coast"),
        new("shell", new[] { ChoiceKind.Rest, ChoiceKind.Explore }, "coast"),
        new("crystal", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "cave"),
        new("dark", new[] { ChoiceKind.Safe, ChoiceKind.Risky }, "cave"),
        new("echo", new[] { ChoiceKind.Risky, ChoiceKind.Explore }, "cave"),
        new("lever", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "ruins"),
        new("mural", new[] { ChoiceKind.Rest, ChoiceKind.Explore }, "ruins"),
        new("altar", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "ruins"),
        new("slope", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "mountain"),
        new("hut", new[] { ChoiceKind.Rest, ChoiceKind.Safe }, "mountain"),
        new("yeti", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "mountain"),
    };

    public static QuestionDef? Get(string id) => All.FirstOrDefault(q => q.Id == id);
}
