using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Los minijuegos del huerto, que se juegan en la propia escena:
/// <list type="bullet">
/// <item>Aplasta bichos: los bichos asoman por las plantas con plaga; dales con el martillo antes de que se escondan.
/// Cada parcela necesita unos cuantos golpes para quedar limpia. ¡A las mariquitas no, que son amigas!</item>
/// <item>Sacude el árbol: tiene su propia escena (ver GardenView.Shake.cs).</item>
/// </list>
/// </summary>
public sealed partial class GardenView
{
    private bool pestOn;
    private float gameTime;
    private float gameLen;
    private float gameSpawn;
    private float resultUntil;
    private string resultText = string.Empty;
    private float resultShown;

    /// <summary>Se está viendo el cartel del resultado de un minijuego.</summary>
    public bool ShowingResult => !GameActive && resultUntil > (float)plugin.Service.Now;

    /// <summary>Cierra el cartel del resultado (con un clic, pasado un momento para que no se cierre sin querer).</summary>
    public void DismissResult()
    {
        if (resultShown > 0.8f)
            resultUntil = Math.Min(resultUntil, (float)plugin.Service.Now + 0.3f);
    }

    /// <summary>Parte un texto en líneas que caben en <paramref name="width"/> píxeles.</summary>
    private static List<string> WrapBanner(string text, float width)
    {
        var lines = new List<string>();
        foreach (var para in text.Split('\n'))
        {
            var line = string.Empty;
            foreach (var word in para.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && ImGui.CalcTextSize(next).X > width)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = next;
                }
            }

            lines.Add(line);
        }

        return lines;
    }

    // Aplasta bichos.
    private readonly List<Bug> bugs = new();
    private readonly Dictionary<int, int> plotHits = new();
    private readonly HashSet<int> cleaned = new();
    private int infested;
    private int squashed;
    private int friendsHit;
    private float hammerT;
    private Vector2 hammerAt;

    public bool GameActive => pestOn || shake != null;

    /// <summary>Tipos de bicho: pulgón y oruga (un golpe), escarabajo (dos golpes) y mariquita (amiga: no hay que darle).</summary>
    private enum BugKind
    {
        Aphid,
        Caterpillar,
        Beetle,
        Ladybug,
    }

    private struct Bug
    {
        public int Plot;
        public Vector2 Pos;
        public BugKind Kind;
        public int Hp;
        public float Age;
        public float Life;
        public float Dead;
    }

    /// <summary>Empieza «Aplasta bichos» (la energía ya la ha cobrado el huerto).</summary>
    public void StartPestGame()
    {
        var garden = plugin.Service.Sim.Garden;
        bugs.Clear();
        plotHits.Clear();
        cleaned.Clear();
        for (var i = 0; i < garden.OpenPlots; i++)
        {
            var p = garden.Data.Plots[i];
            if (p.Pests > 0 && !p.Dead && !p.Empty)
                plotHits[i] = 1 + (p.Pests * 2);
        }

        infested = plotHits.Count;
        squashed = friendsHit = 0;
        gameTime = 0;
        gameSpawn = 0.4f;
        gameLen = garden.PestGameSeconds;
        jobs.Clear();
        job = null;
        working = false;
        pestOn = true;
        look = null;
    }

    private void UpdateGame(float dt, float width, PetSim sim, Vector2 mouse, bool inside)
    {
        gameTime += dt;
        hammerT = Math.Max(0, hammerT - dt);
        var anim = plugin.Service.Animator;
        anim.AllowWander = false;
        anim.Hold = false;
        UpdatePests(dt, width, sim, mouse, inside);

        // El moogle corre hacia donde está la acción.
        mx = Math.Clamp(mx, width * 0.1f, width * 0.9f);
        target = Math.Clamp(target, width * 0.1f, width * 0.9f);
        my += (FeetY - my) * Math.Min(1, dt * 8);
        (walkTo, stroll, marker) = (null, null, null);
        var walk = 0f;
        var d = target - mx;
        const float speed = 200;
        if (Math.Abs(d) > 1.5f)
        {
            mx += MathF.Sign(d) * MathF.Min(MathF.Abs(d), speed * dt);
            walk = MathF.Sign(d) * speed;
        }

        anim.ExternalWalk = walk;
    }

    // ---------------- Aplasta bichos ----------------

    private void UpdatePests(float dt, float width, PetSim sim, Vector2 mouse, bool inside)
    {
        var garden = sim.Garden;
        gameSpawn -= dt;
        var alive = bugs.Count(b => b.Dead <= 0);
        var open = plotHits.Where(kv => kv.Value > 0).Select(kv => kv.Key).ToList();
        if (gameSpawn <= 0 && alive < 5 && open.Count > 0)
        {
            gameSpawn = Math.Max(0.32f, 0.62f - (gameTime * 0.01f));
            var friend = rng.NextDouble() < 0.18;
            var plot = friend ? rng.Next(garden.OpenPlots) : open[rng.Next(open.Count)];
            var (c, w, _, k) = PlotRect(plot, width);
            var crop = GardenCatalog.Get(garden.Data.Plots[plot].Crop);
            var high = crop != null ? GardenPainter.HeightOf(crop, GardenSim.Stage(garden.Data.Plots[plot], crop)) : 12;
            var kind = friend ? BugKind.Ladybug : rng.NextDouble() < 0.2 ? BugKind.Beetle : rng.Next(2) == 0 ? BugKind.Aphid : BugKind.Caterpillar;
            bugs.Add(new Bug
            {
                Plot = plot,
                Pos = new Vector2(c.X + (((float)rng.NextDouble() - 0.5f) * w * 0.6f), c.Y - (4 + ((float)rng.NextDouble() * Math.Max(6, high * 0.8f))) * k),
                Kind = kind,
                Hp = kind == BugKind.Beetle ? 2 : 1,
                Life = 1.05f + ((float)rng.NextDouble() * 0.5f),
            });
        }

        // Golpe de martillo.
        if (inside && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            hammerT = 0.18f;
            hammerAt = mouse;
            target = Math.Clamp(mouse.X, width * 0.1f, width * 0.9f);
            var best = -1;
            var bestD = 19f;
            for (var i = 0; i < bugs.Count; i++)
            {
                var dist = Vector2.Distance(bugs[i].Pos, mouse);
                if (bugs[i].Dead <= 0 && dist < bestD)
                {
                    best = i;
                    bestD = dist;
                }
            }

            if (best >= 0)
                Hit(best);
        }

        for (var i = bugs.Count - 1; i >= 0; i--)
        {
            var b = bugs[i];
            if (b.Dead > 0)
                b.Dead += dt;
            else
                b.Age += dt;
            if (b.Age >= b.Life || b.Dead > 0.6f)
            {
                bugs.RemoveAt(i);
                continue;
            }

            bugs[i] = b;
        }

        if (gameTime >= gameLen || (infested > 0 && cleaned.Count >= infested))
            EndPestGame(sim);
    }

    private void Hit(int index)
    {
        var b = bugs[index];
        var sounds = plugin.Service.Sounds;
        if (b.Kind == BugKind.Ladybug)
        {
            friendsHit++;
            b.Dead = 0.01f;
            bugs[index] = b;
            pops.Add(new Pop(PopKind.Text, b.Pos + new Vector2(-10, -14), new Vector2(0, -20), 1.2f) { Text = Loc.T("pest.friend"), Col = Vg.Col(255, 140, 140) });
            sounds.Play(SoundCue.Sad);
            return;
        }

        b.Hp--;
        if (b.Hp > 0)
        {
            b.Life += 0.4f;
            bugs[index] = b;
            sounds.Play(SoundCue.Click);
            return;
        }

        b.Dead = 0.01f;
        bugs[index] = b;
        squashed++;
        sounds.Play(SoundCue.Click);
        for (var i = 0; i < 6; i++)
            pops.Add(new Pop(PopKind.Dirt, b.Pos, new Vector2(rng.Next(-50, 50), -40 - rng.Next(40)), 0.5f) { Col = Vg.Col(140, 190, 80), Floor = b.Pos.Y + 6 });
        if (plotHits.TryGetValue(b.Plot, out var left) && left > 0)
        {
            left -= b.Kind == BugKind.Beetle ? 2 : 1;
            plotHits[b.Plot] = Math.Max(0, left);
            if (left <= 0 && cleaned.Add(b.Plot))
            {
                pops.Add(new Pop(PopKind.Text, b.Pos + new Vector2(-16, -22), new Vector2(0, -18), 1.6f) { Text = Loc.T("pest.clean"), Col = Vg.Col(150, 240, 140) });
                for (var i = 0; i < 8; i++)
                    pops.Add(new Pop(PopKind.Sparkle, b.Pos + new Vector2(rng.Next(-14, 14), rng.Next(-14, 6)), new Vector2(rng.Next(-10, 10), -30), 1f) { Col = Vg.Col(150, 240, 160) });
                sounds.Play(SoundCue.Coin);
            }
        }
    }

    private void EndPestGame(PetSim sim)
    {
        pestOn = false;
        bugs.Clear();
        var fert = sim.Garden.FinishPestGame(cleaned, squashed, friendsHit);
        var all = infested > 0 && cleaned.Count >= infested;
        resultText = Loc.T("pest.result", squashed, cleaned.Count, infested)
            + (fert > 0 ? "\n" + Loc.T("pest.result_fert", fert) : string.Empty)
            + (friendsHit > 0 ? "\n" + Loc.T("pest.result_friends", friendsHit) : string.Empty)
            + (sim.Garden.Has("p_guardian") && !all ? "\n" + Loc.T("pest.result_guardian") : string.Empty);
        resultUntil = (float)plugin.Service.Now + 12;
        resultShown = 0;
        plugin.Service.Sounds.Play(all ? SoundCue.Win : SoundCue.Celebrate);
    }

    // ---------------- Dibujo ----------------

    private void DrawGame(Vg v, float width, float t)
    {
        foreach (var b in bugs)
        {
            var pop = b.Dead > 0 ? 1 : Math.Clamp(Math.Min(b.Age / 0.15f, (b.Life - b.Age) / 0.15f), 0, 1);
            GardenPainter.Bug(At(v, b.Pos.X, b.Pos.Y, 0.9f + (0.8f * pop)), (int)b.Kind, t + b.Plot, b.Dead > 0 ? Math.Min(1, b.Dead * 3) : 0, b.Hp);
        }

        // El martillo en el ratón.
        var mouse = (zoom.ToScene(ImGui.GetMousePos()) - v.Origin) / v.Scale;
        var at = hammerT > 0 ? hammerAt : mouse;
        GardenPainter.Hammer(At(v, at.X + 10, at.Y - 4, 1.1f), hammerT > 0 ? -1.1f + ((0.18f - hammerT) * 4) : -0.2f);
        if (ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.None);
    }

    /// <summary>Marcador (tiempo y aciertos) arriba y el resultado al terminar.</summary>
    private void DrawGameHud(ImDrawListPtr dl, Vector2 min, Vector2 max, float t)
    {
        var gs = ImGuiHelpers.GlobalScale;
        if (GameActive)
        {
            var left = Math.Max(0, gameLen - gameTime);
            var title = Loc.T("pest.title");
            var info = Loc.T("pest.hud", squashed, cleaned.Count, infested, (int)MathF.Ceiling(left));
            // En una línea si cabe; si la escena es estrecha, el título arriba y los datos debajo.
            var room = max.X - min.X - (40 * gs);
            var one = title + "   " + info;
            var hudLines = ImGui.CalcTextSize(one).X <= room ? new List<string> { one } : UiKit.WrapToWidth(title + "\n" + info, room);
            var lh = ImGui.GetTextLineHeight();
            var ts = new Vector2(hudLines.Max(l => ImGui.CalcTextSize(l).X), hudLines.Count * lh);
            var pos = new Vector2(min.X + ((max.X - min.X - ts.X) / 2), min.Y + (34 * gs));
            Panel(dl, pos - new Vector2(10, 6) * gs, pos + ts + new Vector2(10, 14) * gs, 72);
            for (var li = 0; li < hudLines.Count; li++)
                dl.AddText(new Vector2(min.X + ((max.X - min.X - ImGui.CalcTextSize(hudLines[li]).X) / 2), pos.Y + (li * lh)), Vg.Col(255, 230, 150), hudLines[li]);
            var bar0 = pos + new Vector2(0, ts.Y + (3 * gs));
            dl.AddRectFilled(bar0, bar0 + new Vector2(ts.X, 5 * gs), Vg.Col(255, 255, 255, 40), 3);
            dl.AddRectFilled(bar0, bar0 + new Vector2(ts.X * (left / Math.Max(1, gameLen)), 5 * gs), left < 5 ? Vg.Col(240, 110, 90) : Vg.Col(140, 220, 120), 3);
            return;
        }

        // Cartel final: el texto se parte en líneas para que quepa en la escena, sobre un fondo oscuro.
        resultShown += ImGui.GetIO().DeltaTime;
        var a = Math.Clamp((resultUntil - t) * 2, 0, 1);
        var maxW = Math.Max(120 * gs, max.X - min.X - (60 * gs));
        var lines = WrapBanner(resultText, maxW);
        var lineH = ImGui.GetTextLineHeightWithSpacing();
        var hint = Loc.T("game.click_close");
        var w = Math.Max(lines.Max(l => ImGui.CalcTextSize(l).X), ImGui.CalcTextSize(hint).X);
        var h = (lines.Count + 1) * lineH;
        // En una escena pequeña, la letra encoge lo justo para que se vea entero.
        var fit = Math.Clamp((max.Y - min.Y - (36 * gs)) / h, 0.6f, 1);
        var (font, fontSize) = (ImGui.GetFont(), ImGui.GetFontSize() * fit);
        (w, h, lineH) = (w * fit, h * fit, lineH * fit);
        var c = new Vector2((min.X + max.X) / 2, min.Y + ((max.Y - min.Y) * 0.45f));
        var p0 = new Vector2(c.X - (w / 2) - (16 * gs), Math.Max(min.Y + (6 * gs), c.Y - (h / 2) - (12 * gs)));
        var p1 = new Vector2(c.X + (w / 2) + (16 * gs), p0.Y + h + (24 * gs));
        Panel(dl, p0, p1, 73);
        var y = p0.Y + (12 * gs);
        for (var i = 0; i < lines.Count; i++)
        {
            var ls = ImGui.CalcTextSize(lines[i]) * fit;
            var col = i == 0 ? Vg.Col(255, 220, 120, (int)(255 * a)) : Vg.Col(245, 245, 250, (int)(255 * a));
            dl.AddText(font, fontSize, new Vector2(c.X - (ls.X / 2), y), col, lines[i]);
            y += lineH;
        }

        var hs = ImGui.CalcTextSize(hint) * fit;
        dl.AddText(font, fontSize, new Vector2(c.X - (hs.X / 2), y), Vg.Col(170, 170, 190, (int)(200 * a)), hint);
    }
}
