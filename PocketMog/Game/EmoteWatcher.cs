using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Lumina.Excel.Sheets;
using PocketMog.UI;

namespace PocketMog.Game;

/// <summary>
/// Mira qué emote hace tu personaje y el moogle lo imita: si bailas, baila; si saludas, saluda; si lloras, llora...
/// Los emotes se reconocen por su comando en inglés (/dance, /wave...), sea cual sea el idioma del juego.
/// </summary>
public sealed unsafe class EmoteWatcher
{
    private readonly Dictionary<ushort, string> commands = new();
    private ushort last;
    private double lastAt = -999;

    public EmoteWatcher(IDataManager data)
    {
        try
        {
            foreach (var row in data.GetExcelSheet<Emote>(ClientLanguage.English))
            {
                var cmd = row.TextCommand.ValueNullable?.Command.ExtractText();
                if (!string.IsNullOrEmpty(cmd))
                    commands[(ushort)row.RowId] = cmd.TrimStart('/').ToLowerInvariant();
            }
        }
        catch (Exception)
        {
            // Sin la hoja de emotes, el moogle simplemente no imita.
        }
    }

    /// <summary>Emote nuevo que acaba de empezar tu personaje (0 = ninguno). Se llama cada fotograma.</summary>
    public ushort Poll(double now)
    {
        var player = Plugin.ObjectTable.LocalPlayer;
        if (player == null)
            return 0;
        var chara = (Character*)player.Address;
        if (chara == null)
            return 0;
        var id = chara->EmoteController.EmoteId;
        if (id == last)
            return 0;
        last = id;
        if (id == 0 || now - lastAt < 1.5)
            return 0;
        lastAt = now;
        return id;
    }

    /// <summary>La animación del moogle para un emote (o null si no tiene una parecida).</summary>
    public (Anim Anim, float Seconds)? ReactionFor(ushort emote)
    {
        if (!commands.TryGetValue(emote, out var cmd))
            return null;
        bool Has(params string[] words)
        {
            foreach (var w in words)
            {
                if (cmd.Contains(w, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        if (Has("dance", "step", "boogie", "moonwalk", "jig", "sway", "shuffle", "harvest", "thavdance", "lali"))
            return (Anim.Dance, 5f);
        if (Has("wave", "bow", "beckon", "salute", "greet", "welcome", "wink", "nod"))
            return (Anim.Wave, 2.2f);
        if (Has("cheer", "clap", "victory", "joy", "fist", "flex", "celebrate", "yes", "huzzah", "applaud"))
            return (Anim.Celebrate, 2.5f);
        if (Has("laugh", "smile", "giggle", "chuckle", "grin", "happy"))
            return (Anim.Laugh, 2.4f);
        if (Has("cry", "sob", "sulk", "upset", "disappoint", "despair", "slump", "wail"))
            return (Anim.Cry, 3f);
        if (Has("angry", "furious", "fume", "rage", "huff", "scold"))
            return (Anim.Cranky, 1.8f);
        if (Has("surprise", "shock", "gasp", "startle", "panic", "scream"))
            return (Anim.Surprised, 1.6f);
        if (Has("sit", "lounge", "kneel", "sleep", "doze", "lie", "relax"))
            return cmd.Contains("doze", StringComparison.Ordinal) || cmd.Contains("sleep", StringComparison.Ordinal) ? (Anim.Yawn, 2.5f) : (Anim.Sit, 4f);
        if (Has("blush", "shy", "embarrass", "hide"))
            return (Anim.Shy, 2f);
        if (cmd is "no" or "deny" || Has("headshake", "refuse"))
            return (Anim.Refuse, 1.4f);
        if (Has("think", "doubt", "ponder", "examine", "look", "confused", "shrug"))
            return (Anim.LookAround, 2.5f);
        if (Has("hug", "embrace", "comfort", "pet", "kiss", "love", "heart"))
            return (Anim.Pet, 2f);
        if (Has("eat", "tea", "drink", "toast", "snack"))
            return (Anim.Hop, 0.8f);
        if (Has("jump", "hop", "flutter", "fly", "spin"))
            return (Anim.Flutter, 2f);
        return (Anim.Hop, 0.8f);
    }
}
