using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>La playa y la colina en la calle: qué hay, cómo se dibuja y lo que se hace en el sitio, sin abrir ningún cuadro.</summary>
public sealed partial class TownView
{
    /// <summary>Cuándo se ha escarbado cada montoncito y soplado cada diente de león.</summary>
    private readonly Dictionary<int, float> dug = new();
    private readonly Dictionary<int, float> blown = new();
    private string? outDay;
    private float grew = -9;
    private float called2 = -9;

    /// <summary>El castillo acaba de ganar un piso.</summary>
    public void CastleGrew()
    {
        grew = t;
        for (var i = 0; i < 3; i++)
            pops.Add(new Pop(TownMap.Castle + new Vector2((i - 1) * 34, -20 - (i % 2 * 16)), "shell", t + (i * 0.12f), string.Empty));
        plugin.Service.Sounds.Play(Game.SoundCue.Celebrate);
    }

    /// <summary>Se ha gritado por la caracola.</summary>
    public void BlowHorn() => called2 = t;

    /// <summary>Va hasta algo de la playa o de la colina; si hay varios iguales, al que esté en ese punto.</summary>
    public void WalkToSpot(string kind, Vector2 where)
    {
        if (Busy)
            return;
        Outside(() =>
        {
            var found = Things().Where(g => g.Kind == (kind == "sky" ? "stars" : kind)).OrderBy(g => Vector2.Distance(g.At, where)).Cast<Thing?>().FirstOrDefault();
            if (found is { } g)
                Head(g);
        });
    }

    private IEnumerable<Thing> OutdoorThings()
    {
        var d = Town.Data;
        if (d.Works.Contains("bridge"))
        {
            for (var i = 0; i < d.Digs.Count; i++)
            {
                if (!d.Digs[i].Done)
                    yield return new Thing("dig", "dig", d.Digs[i].At, 20, 30, TownMap.Nearest(d.Digs[i].At + new Vector2(at.X < d.Digs[i].X ? -26 : 26, 4), d.Works), i);
            }

            yield return new Thing("castle", "castle", TownMap.Castle, 52, 88, TownMap.Nearest(TownMap.Castle + new Vector2(-26, 58), d.Works));
            yield return new Thing("surf", "surf", TownMap.Surf, 40, 108, TownMap.Nearest(TownMap.Surf + new Vector2(0, 42), d.Works));
            yield return new Thing("hammock", "hammock", TownMap.Hammock, 76, 96, TownMap.Nearest(TownMap.Hammock + new Vector2(0, 96), d.Works));
            yield return new Thing("camp", "camp", TownMap.Camp, 60, 58, TownMap.Nearest(TownMap.Camp + new Vector2(0, 52), d.Works));
        }

        if (!d.Works.Contains("stairs"))
            yield break;
        if (d.Works.Contains(RestCatalog.Spring))
        {
            var pool = TownMap.WorkSpots[RestCatalog.Spring].At();
            yield return new Thing("spring", RestCatalog.Spring, pool, 88, 60, TownMap.Nearest(pool + new Vector2(at.X < pool.X ? -40 : 40, 92), d.Works));
        }

        for (var i = 0; i < d.Fluffs.Count; i++)
        {
            if (!d.Fluffs[i].Done)
                yield return new Thing("fluff", "fluff", d.Fluffs[i].At, 18, 42, TownMap.Nearest(d.Fluffs[i].At + new Vector2(at.X < d.Fluffs[i].X ? -26 : 26, 4), d.Works), i);
        }

        yield return new Thing("echo", "echo", TownMap.Echo, 44, 74, TownMap.Nearest(TownMap.Echo + new Vector2(-10, 42), d.Works));
        yield return new Thing("kites", "kites", TownMap.Kites, 36, 64, TownMap.Nearest(TownMap.Kites + new Vector2(0, 42), d.Works));
        yield return new Thing("tree", "treehouse", TownMap.TreeDoor, 26, 62, TownMap.Nearest(TownMap.TreeDoor + new Vector2(0, 44), d.Works));
    }

    private void DrawOutdoors(ImDrawListPtr dl, TownCam cam, Action<float, float, float, float, Action> add)
    {
        var d = Town.Data;
        if (outDay != d.OutDay)
        {
            outDay = d.OutDay;
            dug.Clear();
            blown.Clear();
        }

        if (d.Works.Contains("bridge"))
        {
            add(TownMap.Castle.X, TownMap.Castle.Y, 80, 110, () => ScenePainter.SandCastle(dl, cam, TownMap.Castle, d.Castle, t - grew, t));
            add(TownMap.Surf.X, TownMap.Surf.Y, 60, 130, () => ScenePainter.SurfStand(dl, cam, TownMap.Surf, t));
            add(TownMap.Hammock.X, TownMap.Hammock.Y, 160, 190, () => ScenePainter.StreetHammock(dl, cam, TownMap.Hammock, t));
            var night = RestCatalog.IsNight(RestView.CampHour(plugin.Config));
            add(TownMap.Camp.X, TownMap.Camp.Y, 110, 130, () => ScenePainter.StreetCamp(dl, cam, TownMap.Camp, night && Town.FireDone ? 1 : 0, night && !Town.FireDone, t));
            for (var i = 0; i < d.Digs.Count; i++)
            {
                var (p, k) = (d.Digs[i], i);

                // Los que se acaban de escarbar se ven un rato; los hoyos quedan en el suelo.
                add(p.X, p.Y - (p.Done ? 30 : 0), 30, 50, () => ScenePainter.DigSpot(dl, cam, p.At, p.Done, t - dug.GetValueOrDefault(k, -99), t));
            }
        }

        if (!d.Works.Contains("stairs"))
            return;
        for (var i = 0; i < d.Fluffs.Count; i++)
        {
            var (p, k) = (d.Fluffs[i], i);
            add(p.X, p.Y, 180, 160, () => ScenePainter.Dandelion(dl, cam, p.At, p.Done, t - blown.GetValueOrDefault(k, -99), t));
        }

        add(TownMap.Echo.X, TownMap.Echo.Y, 110, 120, () => ScenePainter.EchoShell(dl, cam, TownMap.Echo, t - called2, t));
        add(TownMap.Kites.X, TownMap.Kites.Y, 110, 230, () => ScenePainter.KiteRack(dl, cam, TownMap.Kites, t));
    }

    /// <summary>Escarbar y soplar se hace en el sitio, sin que se pare el paseo.</summary>
    private void UseOutdoors(Thing g)
    {
        if (g.Kind == "dig" && Town.Dig(g.Index) is { } what)
        {
            dug[g.Index] = t;
            var amount = what switch { "shell" => 2, "nuts" => 3, "chest" => 10, _ => 1 };
            pops.Add(new Pop(g.At, what, t, "+" + amount));
            var rare = what is "chest" or "stamp";
            plugin.Service.Sounds.Play(rare ? Game.SoundCue.Celebrate : Game.SoundCue.Clean);
            if (!rare)
                plugin.Service.Sounds.PlayNote(rng.Next(3, 7));
        }
        else if (g.Kind == "fluff" && Town.Blow(g.Index))
        {
            blown[g.Index] = t;
            pops.Add(new Pop(g.At, "heart", t, string.Empty));
            plugin.Service.Sounds.PlayNote(rng.Next(5, 9));
        }
    }

    /// <summary>Lo que salta al encontrar algo que no es de la mochila. Devuelve si era de aquí.</summary>
    private static bool OutdoorPop(Vg v, string kind, float t)
    {
        switch (kind)
        {
            case "nuts":
                ItemPainter.Food(v.At(new Vector2(0, -8), MathF.Sin(t * 5) * 0.1f, 0.8f), "kupo_nut", t);
                return true;
            case "chest":
            {
                var c = v.At(new Vector2(0, -6));
                c.Soft(0, -8, 24, 18, Vg.Col(255, 226, 120), 0.7f, 0.1f);
                Craft.Wood(c, -14, -6, 14, 8, Craft.Oak, 2, false, 1.6f);
                c.Fan(new Vector2(0, -10), Craft.Soft(new(-14, -7), new(-13, -15), new(0, -19), new(13, -15), new(14, -7)), Vg.Lighten(Craft.Oak, 0.1f), Craft.L, 1.7f);
                for (var i = 0; i < 4; i++)
                    c.Circle(-9 + (i * 6), -7, 3.4f, Craft.Gold, Craft.L, 1);
                foreach (var x in new[] { -9f, 9f })
                    c.Rect(x - 1.6f, -6, x + 1.6f, 8, Craft.Gold, Craft.L, 0.9f);
                Craft.Block(c, -3, -5, 3, 2, 1, Craft.Gold, 1.1f);
                return true;
            }

            case "stamp":
            {
                var c = v.At(new Vector2(0, -8), 0.14f);
                Craft.Round(c, -11, -12, 11, 12, 1.4f, Vg.Col(255, 246, 226), Craft.L, 1.6f);
                Craft.Round(c, -8, -9, 8, 9, 1, Vg.Col(240, 150, 140), Vg.Col(190, 90, 90), 1);
                c.Heart(0, 0, 6, Craft.White);
                return true;
            }

            default:
                return false;
        }
    }
}
