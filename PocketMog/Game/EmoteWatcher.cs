using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using Lumina.Excel.Sheets;
using PocketMog.UI;

namespace PocketMog.Game;

public sealed unsafe class EmoteWatcher
{
    private readonly Dictionary<ushort, string> commands = new();
    private ushort last;
    private bool looped;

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
        }

        foreach (var (id, name) in new (ushort, string)[]
                 {
                     (55, "gcsalute55"), (56, "gcsalute56"), (57, "gcsalute57"), (61, "visor"), (86, "throw"), (87, "throw"), (88, "sleep"),
                     (147, "dote"), (218, "changepose"), (219, "changepose"), (268, "allsaintscharm"),
                 })
            commands[id] = name;
        commands.Remove(51);
        commands.Remove(53);
    }

    public string? Current { get; private set; }

    public bool Holding { get; private set; }

    public bool Released { get; private set; }

    public bool Poll()
    {
        Released = false;
        var player = Plugin.ObjectTable.LocalPlayer;
        var chara = player == null ? null : (Character*)player.Address;
        if (chara == null)
        {
            Stop();
            last = 0;
            return false;
        }

        var id = chara->EmoteController.EmoteId;
        Holding = id != 0 && chara->Mode is CharacterModes.EmoteLoop or CharacterModes.InPositionLoop;
        looped |= Holding;
        if (id == last)
        {
            if (!Holding && looped)
                Stop();
            return false;
        }

        Stop();
        last = id;
        Current = id == 0 ? null : commands.GetValueOrDefault(id);
        return Current != null;
    }

    private void Stop()
    {
        Released = looped && !Holding;
        looped = Holding;
        if (Released)
            Current = null;
    }

    public static string MoveFor(string cmd)
    {
        if (EmoteMoves.Find(cmd) != null)
            return cmd;
        foreach (var (word, move) in Alike)
        {
            if (cmd.Contains(word, StringComparison.Ordinal))
                return move;
        }

        return "happy";
    }

    public static bool IsDance(string cmd)
    {
        foreach (var w in new[] { "dance", "step", "mambo", "moonlift", "goobbuedo", "fantasy", "heeltoe", "beesknees", "lalihop", "lophop", "simulation", "boogie", "jig", "shuffle" })
        {
            if (cmd.Contains(w, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static readonly (string Word, string Move)[] Alike =
    {
        ("dance", "dance"), ("step", "stepdance"), ("cheer", "cheer"), ("clap", "clap"), ("wave", "wave"), ("bow", "bow"), ("salute", "salute"),
        ("laugh", "laugh"), ("cry", "cry"), ("sob", "cry"), ("angry", "angry"), ("surprise", "surprised"), ("sit", "groundsit"), ("sleep", "sleep"),
        ("eat", "eatriceball"), ("gulp", "gridaniangulp"), ("sip", "gridaniansip"), ("drink", "tea"), ("tea", "tea"), ("read", "read"), ("sing", "songbird"),
        ("hug", "hug"), ("kiss", "blowkiss"), ("love", "loveheart"), ("heart", "loveheart"), ("think", "think"), ("look", "lookout"), ("point", "point"),
        ("jump", "jumpforjoy1"), ("hop", "jumpforjoy3"), ("spin", "twirl"), ("flip", "backflip"), ("pose", "pose"), ("ranger", "rangerpose1r"),
        ("pray", "pray"), ("throw", "throw"), ("paint", "paintred"), ("photo", "photograph"), ("shy", "blush"), ("sweep", "sweep"), ("stretch", "stretch"),
        ("smile", "smile"), ("sad", "sad"), ("fire", "crimsonlotus"), ("ice", "iceheart"), ("divine", "divinearm"),
    };
}
