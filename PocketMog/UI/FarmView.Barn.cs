using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El granero por dentro y la rutina de los animales: de noche y con lluvia duermen dentro, cada uno en su sitio; por la mañana salen al prado.</summary>
public sealed partial class FarmView
{
    private float fade;
    private Action? pending;
    private bool music;

    /// <summary>Se está dentro del granero.</summary>
    public bool Inside { get; private set; }

    private int Stalls => Farm.BeastRoom;

    private static bool Night => ScenePainter.Hour is < 6 or > 21.5f;

    /// <summary>Hora de estar a cubierto.</summary>
    private bool Housed => Night || plugin.Service.Raining;

    /// <summary>Animales que están ahora dentro.</summary>
    private int Indoors => critters.Count(c => c.In);

    private void Go(Action change)
    {
        if (fade > 0)
            return;
        fade = 0.0001f;
        pending = change;
        target = null;
        goal = null;
        marker = null;
        stride.Stop();
    }

    /// <summary>Entra en el granero (y enseña al lado el apartado de los animales).</summary>
    public void EnterBarn()
    {
        if (Inside)
            return;
        Events.Enqueue(new TownEvent("place", "barn"));
        if (Driving)
            Mount();
        plugin.Service.Sounds.Play(SoundCue.Click);
        Go(() =>
        {
            Inside = true;
            Tool = FarmTool.None;
            at = BarnMap.Entry(Stalls);
            face = 1;
            cam0.Reset();
            for (var i = 0; i < critters.Count; i++)
            {
                var c = critters[i];
                if (c.In)
                    continue;

                // Si estaban en el prado, entran detrás de ti.
                c.In = true;
                c.At = BarnMap.Entry(Stalls) + new Vector2(((i % 5) - 2) * 26, 14 + (i / 5 * 16));
                c.To = BarnSpot(c);
                c.Hurry = true;
                c.Eating = false;
            }
        });
    }

    /// <summary>Sale otra vez a la granja.</summary>
    public void LeaveBarn()
    {
        if (!Inside)
            return;
        plugin.Service.Sounds.Play(SoundCue.Click);
        Go(() =>
        {
            Inside = false;
            care = null;
            at = FarmMap.Nearest(FarmMap.BarnDoor + new Vector2(0, 40), FarmMap.Free);
            cam0.Reset();
            if (!Housed)
            {
                foreach (var c in critters)
                    Release(c, rng.NextSingle() * 1.5f);
            }
        });
    }

    /// <summary>Sale del granero trotando hacia el prado.</summary>
    private void Release(Critter c, float wait)
    {
        c.In = false;
        c.At = FarmMap.BarnDoor + new Vector2((rng.NextSingle() - 0.5f) * 50, 6);
        c.To = Spot();
        c.Wait = wait;
        c.Hurry = true;
        c.Eating = false;
    }

    /// <summary>Un sitio libre por dentro: cerca de su box, o por la paja.</summary>
    private Vector2 BarnSpot(Critter c)
    {
        var i = Math.Max(0, critters.IndexOf(c));
        if (Night)
            return BarnMap.Stall(i);
        for (var k = 0; k < 30; k++)
        {
            var p = new Vector2(BarnMap.Stall(i).X + ((rng.NextSingle() - 0.5f) * 230), 296 + (rng.NextSingle() * 72));
            if (BarnMap.Roam(p, Stalls) && critters.All(o => o == c || !o.In || Vector2.Distance(o.To, p) > 58))
                return p;
        }

        return BarnMap.Stall(i);
    }

    private void MoveInside(Critter c, float dt)
    {
        var i = critters.IndexOf(c);
        if (care == c)
            return;
        if (Night && !Inside)
        {
            // Nadie mira: cada uno a su cama.
            c.At = c.To = BarnMap.Stall(i);
            c.Face = i % 2 == 0 ? 1 : -1;
            c.Hurry = false;
            return;
        }

        if (Night && Vector2.Distance(c.To, BarnMap.Stall(i)) > 1 && t - c.Joy > 6)
            c.To = BarnMap.Stall(i);
        if (goal is { Kind: "beast" } g && g.Data == c && Vector2.Distance(c.At, at) < 260)
        {
            if (!Asleep(c) && MathF.Abs(at.X - c.At.X) > 4)
                c.Face = MathF.Sign(at.X - c.At.X);
            return;
        }

        var d = c.To - c.At;
        var len = d.Length();
        if (len > 2)
        {
            var go = MathF.Min(len, (c.Hurry ? 96 : 30) * dt);
            c.At += d / len * go;
            c.Step += go * (c.Hurry ? 0.2f : 0.34f);
            c.Moving = true;
            if (MathF.Abs(d.X) > 3)
                c.Face = MathF.Sign(d.X);
            return;
        }

        c.Hurry = false;
        if (music && !Night)
            return;
        c.Wait -= dt;
        if (c.Wait > 0)
            return;
        c.Wait = 3 + (rng.NextSingle() * 6);
        c.Eating = rng.Next(3) == 0;
        if (!c.Eating && !Night)
            c.To = BarnSpot(c);
    }

    /// <summary>Se echa a dormir donde está su paja; un mimo lo despierta un ratito.</summary>
    private bool Asleep(Critter c) => Night && !c.Moving && t - c.Joy > 6 && care != c;

    private IEnumerable<Thing> BarnThings()
    {
        var n = Stalls;
        foreach (var c in critters)
        {
            if (c.In)
                yield return BeastThing(c);
        }

        if (critters.Count < n)
        {
            for (var i = critters.Count; i < n; i++)
            {
                var p = BarnMap.Stall(i);
                yield return new Thing("stall", string.Empty, p, 38, 70, BarnMap.Nearest(p + new Vector2(0, 26), n), i);
            }
        }

        var hay = BarnMap.Hay;
        yield return new Thing("hay", "barn", hay, 66, 62, BarnMap.Nearest(hay + new Vector2(58, 26), n));
        yield return new Thing("trough", string.Empty, BarnMap.Trough(n), 60, 40, BarnMap.Nearest(BarnMap.Trough(n) + new Vector2(0, 28), n));
        yield return new Thing("barrel", string.Empty, BarnMap.Barrel(n), 26, 66, BarnMap.Nearest(BarnMap.Barrel(n) + new Vector2(0, 26), n));
        yield return new Thing("music", string.Empty, BarnMap.Music(n), 28, 90, BarnMap.Nearest(BarnMap.Music(n) + new Vector2(-8, 26), n));
        yield return new Thing("exit", string.Empty, BarnMap.Exit(n), 46, 20, new Vector2(BarnMap.Exit(n).X, BarnMap.Bottom - 2));
    }

    private TownCam BarnCam(Vector2 min, Vector2 size, float dt)
    {
        var width = BarnMap.Width(Stalls);
        var scale = MathF.Max(size.Y / BarnMap.Height, size.X / width);
        var wide = size.X / scale;
        var goalX = Math.Clamp(at.X - (wide / 2), 0, MathF.Max(0, width - wide));
        var eye = cam0.Follow(new Vector2(goalX, 0), Vector2.Zero, dt);
        var from = new TownCam(min, size, new Vector2(Math.Clamp(eye.X, 0, MathF.Max(0, width - wide)), BarnMap.Height - (size.Y / scale)), scale);
        return CareCam(from, width);
    }

    private void BarnScene(ImDrawListPtr dl, TownCam cam)
    {
        var n = Stalls;
        ScenePainter.BarnInside(dl, cam, Farm, t);
        ScenePainter.BarnMat(dl, cam, BarnMap.Exit(n), t);
        DrawMarker(dl, cam);
        var list = new List<(float Y, Action Draw)>
        {
            (BarnMap.Hay.Y, () => ScenePainter.HayPile(dl, cam, BarnMap.Hay, HaySquash("barn"), t)),
            (BarnMap.Barrel(n).Y, () => ScenePainter.AppleBarrel(dl, cam, BarnMap.Barrel(n), Farm.Data.Apples, t)),
            (BarnMap.Trough(n).Y, () => ScenePainter.Trough(dl, cam, BarnMap.Trough(n), Farm.Data.Trough / Farm.TroughRoom, t)),
            (BarnMap.Music(n).Y, () => ScenePainter.Gramophone(dl, cam, BarnMap.Music(n), music, t)),
        };
        foreach (var c in critters)
        {
            if (c.In && cam.Sees(c.At.X, c.At.Y, 60, 100))
                list.Add((c.At.Y, () => DrawCritter(dl, cam, c)));
        }

        list.Add((Jumping ? BarnMap.Hay.Y + 0.2f : at.Y + 0.2f, () => DrawMoogle(dl, cam)));
        foreach (var (_, draw) in list.OrderBy(x => x.Y))
            draw();
        ScenePainter.BarnLight(dl, cam, plugin.Service.Raining, t);
        if (care == null)
            Bubbles(dl, cam);
    }

    /// <summary>Un círculo que se cierra sobre el moogle y se vuelve a abrir al otro lado de la puerta.</summary>
    private void Fade(ImDrawListPtr dl, Vector2 min, Vector2 size, TownCam cam, float dt)
    {
        if (fade <= 0)
            return;
        fade += dt * 2.6f;
        if (fade >= 1 && pending != null)
        {
            var change = pending;
            pending = null;
            change();
        }

        if (fade >= 2)
        {
            fade = 0;
            return;
        }

        var c = cam.ToScreen(at - new Vector2(0, 34));
        var full = size.Length();
        var k = fade < 1 ? 1 - fade : pending == null ? fade - 1 : 0;
        var r = full * k * k;
        if (r < 2)
        {
            dl.AddRectFilled(min, min + size, Vg.Col(24, 16, 36));
            return;
        }

        dl.AddCircle(c, r + full, Vg.Col(24, 16, 36), 72, full * 2);
    }
}
