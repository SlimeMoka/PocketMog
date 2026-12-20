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
/// <item>Sacude el árbol: caen frutas; el moogle las coge con la cesta siguiendo al ratón. Las podridas marean.</item>
/// </list>
/// </summary>
public sealed partial class GardenView
{
    private const float TreeSeconds = 25;
    private static readonly string[] TreeFruits = { "mirror_apple", "sun_lemon", "la_noscean_orange", "pixie_plum", "starlight_cherry", "ruby_tomato" };

    private bool pestOn;
    private bool treeOn;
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

    // Sacude el árbol.
    private readonly List<Fruit> fruits = new();
    private int caught;
    private int golden;
    private int rotten;
    private float dizzyT;
    private float shakeT;

    public bool GameActive => pestOn || treeOn;

    private bool TreeActive => treeOn;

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

    private struct Fruit
    {
        public Vector2 Pos;
        public float Vy;
        public int Kind;
        public string Crop;
        public float Spin;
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
    }

    /// <summary>Empieza «Sacude el árbol».</summary>
    public void StartTreeGame()
    {
        fruits.Clear();
        caught = golden = rotten = 0;
        gameTime = 0;
        gameSpawn = 0.8f;
        gameLen = TreeSeconds;
        dizzyT = 0;
        shakeT = 1;
        jobs.Clear();
        job = null;
        working = false;
        treeOn = true;
    }

    private void UpdateGame(float dt, float width, PetSim sim, Vector2 mouse, bool inside)
    {
        gameTime += dt;
        hammerT = Math.Max(0, hammerT - dt);
        var anim = plugin.Service.Animator;
        anim.AllowWander = false;
        anim.Hold = false;
        if (pestOn)
            UpdatePests(dt, width, sim, mouse, inside);
        else
            UpdateTree(dt, width, sim, mouse);

        // El moogle corre hacia donde está la acción.
        var walk = 0f;
        var d = target - mx;
        var speed = treeOn ? 260f : 200f;
        if (dizzyT <= 0 && Math.Abs(d) > 1.5f)
        {
            mx += MathF.Sign(d) * MathF.Min(MathF.Abs(d), speed * dt);
            walk = MathF.Sign(d);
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

    // ---------------- Sacude el árbol ----------------

    private void UpdateTree(float dt, float width, PetSim sim, Vector2 mouse)
    {
        dizzyT = Math.Max(0, dizzyT - dt);
        shakeT = Math.Max(0, shakeT - dt);
        target = Math.Clamp(mouse.X, width * 0.08f, width * 0.92f);

        gameSpawn -= dt;
        if (gameSpawn <= 0 && gameTime < gameLen - 1.5f)
        {
            gameSpawn = Math.Max(0.3f, 0.55f - (gameTime * 0.008f));
            shakeT = 0.25f;
            var roll = rng.NextDouble();
            fruits.Add(new Fruit
            {
                Pos = new Vector2(width * (0.2f + ((float)rng.NextDouble() * 0.6f)), 105 + rng.Next(30)),
                Vy = 10,
                Kind = roll < 0.07 ? 1 : roll < 0.24 ? 2 : 0,
                Crop = TreeFruits[rng.Next(TreeFruits.Length)],
                Spin = (float)rng.NextDouble() * 6,
            });
        }

        var catchY = FeetY - MogPainter.HeightOf(sim.Pet.Stage) - 10;
        var gravity = 150 + (gameTime * 5);
        for (var i = fruits.Count - 1; i >= 0; i--)
        {
            var f = fruits[i];
            var before = f.Pos.Y;
            f.Vy += gravity * dt;
            f.Pos.Y += f.Vy * dt;
            f.Spin += dt * 3;
            if (before < catchY && f.Pos.Y >= catchY && Math.Abs(f.Pos.X - mx) < 22)
            {
                Catch(f);
                fruits.RemoveAt(i);
                continue;
            }

            if (f.Pos.Y > FeetY + 8)
            {
                for (var k = 0; k < 4; k++)
                    pops.Add(new Pop(PopKind.Dirt, new Vector2(f.Pos.X, FeetY + 6), new Vector2(rng.Next(-40, 40), -30 - rng.Next(30)), 0.5f) { Col = f.Kind == 2 ? Vg.Col(110, 90, 60) : GardenPainter.ColorsOf(f.Crop).Fruit, Floor = FeetY + 8 });
                fruits.RemoveAt(i);
                continue;
            }

            fruits[i] = f;
        }

        if (gameTime >= gameLen)
            EndTreeGame(sim);
    }

    private void Catch(Fruit f)
    {
        var sounds = plugin.Service.Sounds;
        if (f.Kind == 2)
        {
            rotten++;
            dizzyT = 1.1f;
            pops.Add(new Pop(PopKind.Text, f.Pos + new Vector2(-12, -10), new Vector2(0, -20), 1.2f) { Text = Loc.T("tree.rotten"), Col = Vg.Col(190, 160, 110) });
            sounds.Play(SoundCue.Cranky);
            return;
        }

        caught++;
        if (f.Kind == 1)
        {
            golden++;
            for (var i = 0; i < 8; i++)
                pops.Add(new Pop(PopKind.Sparkle, f.Pos + new Vector2(rng.Next(-12, 12), rng.Next(-12, 4)), new Vector2(rng.Next(-10, 10), -30), 1f) { Col = Vg.Col(255, 215, 90) });
        }

        pops.Add(new Pop(PopKind.Text, f.Pos + new Vector2(-4, -12), new Vector2(0, -24), 0.8f) { Text = "+1", Col = f.Kind == 1 ? Vg.Col(255, 215, 90) : Vg.Col(255, 255, 255) });
        sounds.Play(SoundCue.Click);
    }

    private void EndTreeGame(PetSim sim)
    {
        treeOn = false;
        fruits.Clear();
        var got = sim.Garden.FinishTreeGame(caught, golden);
        var names = got.GroupBy(g => (g.Crop, g.Quality)).Select(g =>
            $"{Loc.T("crop." + g.Key.Crop)}{(g.Key.Quality == CropQuality.Normal ? string.Empty : $" ({Loc.T("garden.q" + (int)g.Key.Quality)})")} x{g.Count()}");
        resultText = Loc.T("tree.result", caught, golden) + "\n" + (got.Count > 0 ? Loc.T("tree.result_basket", string.Empty).TrimEnd() + "\n" + string.Join("\n", names.Select(n => "- " + n)) : Loc.T("tree.result_none"));
        resultShown = 0;
        if (rotten > 0)
            resultText += "\n" + Loc.T("tree.result_rotten", rotten);
        resultUntil = (float)plugin.Service.Now + 14;
        plugin.Service.Sounds.Play(got.Count > 0 ? SoundCue.Win : SoundCue.Lose);
    }

    // ---------------- Dibujo ----------------

    /// <summary>El árbol grande del minijuego, detrás del moogle.</summary>
    private void DrawTree(Vg v, float width, float t)
    {
        var shake = MathF.Sin(t * 40) * 3 * shakeT * 4;
        var tree = At(v, width * 0.5f, FeetY + 2, 1);
        GardenPainter.BigTree(tree, width, shake, t);
    }

    private void DrawGame(Vg v, float width, float t)
    {
        if (pestOn)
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
            return;
        }

        foreach (var f in fruits)
        {
            var fv = At(v, f.Pos.X, f.Pos.Y, 0.55f);
            fv.Rotation = MathF.Sin(f.Spin) * 0.4f;
            if (f.Kind == 2)
                GardenPainter.RottenFruit(fv, t);
            else
                GardenPainter.Produce(fv, f.Crop, t);
            if (f.Kind == 1)
            {
                v.Circle(f.Pos.X, f.Pos.Y, 9, Vg.Col(255, 220, 90, 90));
                v.Star(f.Pos.X + 6, f.Pos.Y - 6, 2.5f + MathF.Sin(t * 8), Vg.Col(255, 230, 120), t);
            }
        }
    }

    /// <summary>Marcador (tiempo y aciertos) arriba y el resultado al terminar.</summary>
    private void DrawGameHud(ImDrawListPtr dl, Vector2 min, Vector2 max, float t)
    {
        var gs = ImGuiHelpers.GlobalScale;
        if (GameActive)
        {
            var left = Math.Max(0, gameLen - gameTime);
            var title = pestOn ? Loc.T("pest.title") : Loc.T("tree.title");
            var info = pestOn
                ? Loc.T("pest.hud", squashed, cleaned.Count, infested, (int)MathF.Ceiling(left))
                : Loc.T("tree.hud", caught, golden, (int)MathF.Ceiling(left));
            // En una línea si cabe; si la escena es estrecha, el título arriba y los datos debajo.
            var room = max.X - min.X - (40 * gs);
            var one = title + "   " + info;
            var hudLines = ImGui.CalcTextSize(one).X <= room ? new List<string> { one } : UiKit.WrapToWidth(title + "\n" + info, room);
            var lh = ImGui.GetTextLineHeight();
            var ts = new Vector2(hudLines.Max(l => ImGui.CalcTextSize(l).X), hudLines.Count * lh);
            var pos = new Vector2(min.X + ((max.X - min.X - ts.X) / 2), min.Y + (34 * gs));
            dl.AddRectFilled(pos - new Vector2(10, 6) * gs, pos + ts + new Vector2(10, 14) * gs, Vg.Col(30, 30, 40, 200), 8);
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
        var c = new Vector2((min.X + max.X) / 2, min.Y + ((max.Y - min.Y) * 0.45f));
        var p0 = new Vector2(c.X - (w / 2) - (16 * gs), Math.Max(min.Y + (6 * gs), c.Y - (h / 2) - (12 * gs)));
        var p1 = new Vector2(c.X + (w / 2) + (16 * gs), p0.Y + h + (24 * gs));
        dl.AddRectFilled(p0, p1, Vg.Col(25, 22, 38, (int)(240 * a)), 10);
        dl.AddRect(p0, p1, Vg.Col(255, 210, 80, (int)(255 * a)), 10, ImDrawFlags.None, 2);
        var y = p0.Y + (12 * gs);
        for (var i = 0; i < lines.Count; i++)
        {
            var ls = ImGui.CalcTextSize(lines[i]);
            var col = i == 0 ? Vg.Col(255, 220, 120, (int)(255 * a)) : Vg.Col(245, 245, 250, (int)(255 * a));
            dl.AddText(new Vector2(c.X - (ls.X / 2), y), col, lines[i]);
            y += lineH;
        }

        var hs = ImGui.CalcTextSize(hint);
        dl.AddText(new Vector2(c.X - (hs.X / 2), y), Vg.Col(170, 170, 190, (int)(200 * a)), hint);
    }
}
