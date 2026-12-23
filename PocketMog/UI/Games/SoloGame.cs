using System;
using System.Collections.Generic;
using System.Numerics;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>Lo que hace el jugador en un fotograma, con el ratón en unidades de la escena (alto = 330).</summary>
internal readonly record struct GameInput(Vector2 Mouse, bool Inside, bool Click, bool Held, bool RightClick = false, bool Space = false, bool SpaceHeld = false);

/// <summary>Un dato del marcador: dibujito (centrado, de unas 26 unidades), texto y color.</summary>
/// <summary>Un dato del marcador. <paramref name="Wide"/>: hueco del dibujo, en alturas de letra (las caras, con alas y orejas, piden más).</summary>
internal readonly record struct HudPart(Action<Vg>? Icon, string Text, uint Col = 0, float Wide = 1.5f);

/// <summary>Cómo ha acabado una partida. <paramref name="Nuts"/>: nueces en normal (luego se ajustan a la dificultad y a las partidas del día).</summary>
internal sealed record GameOutcome(int Points, float Nuts, float Happy, string Title, string Score)
{
    /// <summary>Datos curiosos de la partida (racha, aciertos...), uno por línea.</summary>
    public List<string> Facts { get; } = new();

    public bool Won { get; init; } = true;
}

/// <summary>Lo que un minijuego necesita del plugin; en las pruebas se rellena sin sonido.</summary>
internal sealed class GameHost
{
    public required Random Rng { get; init; }

    public required GameFx Fx { get; init; }

    public GameDifficulty Level { get; init; }

    public MogLook Look { get; set; } = MogLook.Default;

    public string Name { get; set; } = "Mog";

    /// <summary>El tractor de la granja, para la carrera.</summary>
    public TractorLook Tractor { get; init; } = new("old", 1, 1, 0, 0, 0, 0);

    /// <summary>Las constelaciones que ya están en el atlas.</summary>
    public IReadOnlyCollection<string> Sky { get; init; } = Array.Empty<string>();

    public Action<SoundCue> Sound { get; init; } = _ => { };

    public Action<int> Note { get; init; } = _ => { };

    /// <summary>Las voces de la granja (ver FarmVoice).</summary>
    public Action<string> Voice { get; init; } = _ => { };

    /// <summary>Ancho de la escena en unidades (alto = 330). Cambia con la ventana.</summary>
    public float Width { get; set; } = 480;

    /// <summary>Hasta dónde bajan los marcadores de arriba y dónde empieza el consejo de abajo, en unidades de la escena.</summary>
    public float Top { get; set; } = 34;

    public float Low { get; set; } = 304;

    public bool Easy => Level == GameDifficulty.Easy;

    public bool Hard => Level == GameDifficulty.Hard;

    public T By<T>(T easy, T normal, T hard) => Level switch { GameDifficulty.Easy => easy, GameDifficulty.Hard => hard, _ => normal };

    public float Dice(float a, float b) => a + ((float)Rng.NextDouble() * (b - a));

    public bool Chance(double p) => Rng.NextDouble() < p;
}

/// <summary>Un minijuego para uno: primero se calcula (<see cref="Update"/>, sin dibujar nada) y luego se dibuja.</summary>
internal abstract class SoloGame
{
    protected SoloGame(GameHost host) => H = host;

    protected GameHost H { get; }

    protected GameFx Fx => H.Fx;

    protected float W => H.Width;

    /// <summary>El resultado, cuando ha terminado.</summary>
    public GameOutcome? Outcome { get; protected set; }

    /// <summary>Empieza con «3, 2, 1» (los que no se paran a esperarte).</summary>
    public virtual bool CountsDown => false;

    public abstract void Update(float dt, in GameInput input);

    /// <summary>La escena entera. <paramref name="v"/> tiene el origen arriba a la izquierda.</summary>
    public abstract void Draw(Vg v, float t);

    /// <summary>Lo que va por delante de los efectos (barras, flechas...).</summary>
    public virtual void DrawFront(Vg v, float t)
    {
    }

    public abstract void Hud(List<HudPart> parts);

    /// <summary>Lo que hay que hacer ahora.</summary>
    public abstract string Hint { get; }

    /// <summary>El juego escribe el consejo a su manera (en la pizarra, por ejemplo) en vez de abajo.</summary>
    public virtual bool OwnHint => false;

    /// <summary>Lo que queda de tiempo o de partida, de 1 a 0 (-1: nada).</summary>
    public virtual float Left => -1;

    /// <summary>Lo que se mueve cuando ya ha terminado (el moogle celebrándolo...).</summary>
    public virtual void After(float dt)
    {
    }

    /// <summary>Logros sueltos conseguidos en la partida.</summary>
    public List<string> Flags { get; } = new();

    protected static string T(string key, params object[] args) => Loc.T(key, args);
}

/// <summary>Estrellas de cada juego según los puntos: una por jugar bien, tres por bordarlo.</summary>
internal static class GameStars
{
    private static (int Two, int Three) Goal(MinigameKind kind, GameDifficulty d) => (kind, d) switch
    {
        (MinigameKind.Catch, GameDifficulty.Easy) => (40, 75),
        (MinigameKind.Catch, GameDifficulty.Normal) => (45, 85),
        (MinigameKind.Catch, _) => (40, 80),
        (MinigameKind.Cups, _) => (3, 5),
        (MinigameKind.Simon, _) => ((Minigames.SimonGoal(d) / 2) + 1, Minigames.SimonGoal(d)),
        (MinigameKind.Flight, _) => (Minigames.FlightGoalFor(d) / 2, Minigames.FlightGoalFor(d)),
        (MinigameKind.Cake, GameDifficulty.Easy) => (14, 24),
        (MinigameKind.Cake, GameDifficulty.Normal) => (17, 30),
        (MinigameKind.Cake, _) => (20, 36),
        (MinigameKind.Memory, GameDifficulty.Easy) => (55, 95),
        (MinigameKind.Memory, GameDifficulty.Normal) => (70, 115),
        (MinigameKind.Memory, _) => (80, 125),
        (MinigameKind.Whack, GameDifficulty.Easy) => (28, 52),
        (MinigameKind.Whack, GameDifficulty.Normal) => (35, 65),
        (MinigameKind.Whack, _) => (40, 75),
        (MinigameKind.Herd, GameDifficulty.Easy) => (14, 25),
        (MinigameKind.Herd, GameDifficulty.Normal) => (20, 36),
        (MinigameKind.Herd, _) => (22, 38),
        (MinigameKind.Truffle, GameDifficulty.Easy) => (60, 95),
        (MinigameKind.Truffle, GameDifficulty.Normal) => (60, 100),
        (MinigameKind.Truffle, _) => (55, 95),
        (MinigameKind.Race, GameDifficulty.Easy) => (30, 52),
        (MinigameKind.Race, GameDifficulty.Normal) => (32, 60),
        (MinigameKind.Race, _) => (30, 58),
        (MinigameKind.Surf, GameDifficulty.Easy) => (48, 74),
        (MinigameKind.Surf, GameDifficulty.Normal) => (52, 80),
        (MinigameKind.Surf, _) => (54, 80),
        (MinigameKind.Kites, GameDifficulty.Easy) => (90, 122),
        (MinigameKind.Kites, GameDifficulty.Normal) => (105, 148),
        (MinigameKind.Kites, _) => (105, 158),
        (MinigameKind.Climb, GameDifficulty.Easy) => (26, 42),
        (MinigameKind.Climb, _) => (28, 45),
        (MinigameKind.Stars, GameDifficulty.Easy) => (24, 35),
        (MinigameKind.Stars, GameDifficulty.Normal) => (26, 40),
        (MinigameKind.Stars, _) => (24, 42),
        _ => (1, 2),
    };

    /// <summary>Nueces que dan unos puntos: enteras hasta <paramref name="full"/> y a partir de ahí solo una parte, para que un partidón no lo pague todo.</summary>
    public static float Pay(float points, float full, float rest) => points <= full ? points : full + ((points - full) * rest);

    /// <summary>Cuántas estrellas (0-3) valen esos puntos.</summary>
    public static int For(MinigameKind kind, GameDifficulty d, int points)
    {
        if (points <= 0)
            return 0;
        var (two, three) = Goal(kind, d);
        return points >= three ? 3 : points >= two ? 2 : 1;
    }

    /// <summary>Puntos para la estrella siguiente (0 si ya están las tres).</summary>
    public static int Next(MinigameKind kind, GameDifficulty d, int points)
    {
        var (two, three) = Goal(kind, d);
        return points >= three ? 0 : points >= two ? three : two;
    }
}
