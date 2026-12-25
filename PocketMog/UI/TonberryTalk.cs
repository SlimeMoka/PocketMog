using System;
using PocketMog.Localization;

namespace PocketMog.UI;

public static class TonberryTalk
{
    private const double ShowSeconds = 7;

    public const double PokeCooldown = 10;

    private static readonly Random Rng = new();
    private static DateTime next = DateTime.MinValue;
    private static DateTime until = DateTime.MinValue;
    private static DateTime pokeReady = DateTime.MinValue;
    private static string? text;
    private static int last = -1;

    public static string? Text => DateTime.UtcNow < until ? text : null;

    public static double PokeWait => Math.Max(0, (pokeReady - DateTime.UtcNow).TotalSeconds);

    public static void Update(Plugin plugin)
    {
        var now = DateTime.UtcNow;
        if (next == DateTime.MinValue)
            next = now.AddSeconds(45 + Rng.Next(45));
        if (now < next || !plugin.Config.Speech)
            return;

        var service = plugin.Service;
        if (service.Speech.Speaking(service.Now))
        {
            next = now.AddSeconds(20);
            return;
        }

        Say(plugin);
    }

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

    public static void Reset()
    {
        if (next != DateTime.MinValue && DateTime.UtcNow > until)
            next = DateTime.MinValue;
    }
}
