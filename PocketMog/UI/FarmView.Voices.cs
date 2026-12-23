using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las voces de la granja: contestan los animales, ladra Canelo y traquetea el tractor. Y las barreras por las que el tractor no pasa.</summary>
public sealed partial class FarmView
{
    private readonly List<(float At, Action Play)> queue = new();
    private float chatter = 12;
    private float bumpAt = -9;
    private float bumpTold = -9;

    /// <summary>Hace sonar una voz, ahora o dentro de un momento.</summary>
    private void Say(string voice, float wait = 0)
    {
        if (wait <= 0)
            plugin.Service.Sounds.PlayFarm(voice);
        else
            Later(wait, () => plugin.Service.Sounds.PlayFarm(voice));
    }

    private void Later(float wait, Action play)
    {
        if (queue.Count < 12)
            queue.Add((t + wait, play));
    }

    private void Voices(float dt, TownCam cam)
    {
        for (var i = queue.Count - 1; i >= 0; i--)
        {
            var (when, play) = queue[i];
            if (t < when)
                continue;
            queue.RemoveAt(i);
            if (t - when < 1)
                play();
        }

        // El motor, bajito, mientras el tractor anda.
        if (Driving && moving > 0)
            plugin.Service.Sounds.PlayFarm("tractor_run", true);

        // De vez en cuando, alguno que está a la vista dice algo.
        chatter -= dt;
        if (chatter > 0)
            return;
        chatter = 20 + (rng.NextSingle() * 25);
        if (Driving)
            return;
        var near = critters.Where(c => c.In == Inside && !Asleep(c) && cam.Sees(c.At.X, c.At.Y, 0, 40)).ToList();
        if (near.Count > 0)
            plugin.Service.Sounds.PlayFarm(near[rng.Next(near.Count)].Data.Kind, true);
    }

    /// <summary>El tractor quiere pasar por donde hay barrera: pita, la barrera tiembla y se explica.</summary>
    private void Barrier(Vector2 wish)
    {
        if (!Driving || !FarmMap.BehindBarrier(wish) || t - bumpAt < 1.4f)
            return;
        bumpAt = t;
        Say("tractor_horn");
        if (t - bumpTold < 9)
            return;
        bumpTold = t;
        Toast(Loc.T("farm.no_tractor"), Vg.Col(255, 170, 140), FontAwesomeIcon.Ban);
    }
}
