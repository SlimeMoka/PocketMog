using System;
using PocketMog.Localization;

namespace PocketMog.UI;

/// <summary>
/// El tomberi de la guarida dice algo de vez en cuando (cada 4 a 8 minutos, con su sonidito) y también al pulsarlo
/// (como el Paissa, con 10 segundos de espera). Solo en la ventana grande. Nunca a la vez que el moogle.
/// </summary>
public static class TonberryTalk
{
    private const double ShowSeconds = 7;

    /// <summary>Lo que hay que esperar para volver a pulsarlo.</summary>
    public const double PokeCooldown = 10;

    private static readonly Random Rng = new();
    private static DateTime next = DateTime.MinValue;
    private static DateTime until = DateTime.MinValue;
    private static DateTime pokeReady = DateTime.MinValue;
    private static string? text;
    private static int last = -1;

    /// <summary>Lo que está diciendo ahora (null si nada).</summary>
    public static string? Text => DateTime.UtcNow < until ? text : null;

    /// <summary>Segundos que faltan para poder pulsarlo otra vez (0 si ya se puede).</summary>
    public static double PokeWait => Math.Max(0, (pokeReady - DateTime.UtcNow).TotalSeconds);

    /// <summary>Se llama cada fotograma con la guarida a la vista en la ventana grande.</summary>
    public static void Update(Plugin plugin)
    {
        var now = DateTime.UtcNow;
        if (next == DateTime.MinValue)
            next = now.AddSeconds(45 + Rng.Next(45));
        if (now < next || !plugin.Config.Speech)
            return;

        // Si el moogle está hablando, espera un poco para no pisarle.
        var service = plugin.Service;
        if (service.Speech.Speaking(service.Now))
        {
            next = now.AddSeconds(20);
            return;
        }

        Say(plugin);
    }

    /// <summary>Al pulsarlo: dice algo al momento (si ya han pasado los 10 s). Falso si aún está esperando.</summary>
    public static bool Poke(Plugin plugin)
    {
        if (PokeWait > 0)
            return false;
        Say(plugin);
        pokeReady = DateTime.UtcNow.AddSeconds(PokeCooldown);
        return true;
    }

    private static void Say(Plugin plugin)
    {
        var lines = Loc.Phrases("tonberry");
        if (lines.Count == 0)
            return;
        var now = DateTime.UtcNow;
        var i = Rng.Next(lines.Count);
        if (i == last && lines.Count > 1)
            i = (i + 1) % lines.Count;
        last = i;
        text = lines[i];
        until = now.AddSeconds(ShowSeconds);
        next = now.AddMinutes(4 + (Rng.NextDouble() * 4));
        plugin.Service.Sounds.PlayTonberry();
    }

    /// <summary>Si sale otra cosa (otro fondo...), el siguiente comentario vuelve a tardar.</summary>
    public static void Reset()
    {
        if (next != DateTime.MinValue && DateTime.UtcNow > until)
            next = DateTime.MinValue;
    }
}
