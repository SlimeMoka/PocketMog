using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// La escena del huerto: las parcelas, los adornos, la lluvia, las luciérnagas de noche y el moogle,
/// que va andando a cada parcela a plantar, regar o cosechar lo que le mandas (el efecto ya está hecho; esto es el teatro).
/// </summary>
public sealed class GardenView : IDisposable
{
    private readonly SceneZoom zoom = new();

    public SceneZoom Zoom => zoom;

    private const float PathTop = 226f;
    private const float PathBottom = 250f;
    private const float FeetY = 244f;
    private static readonly int[] ColOrder = { 2, 3, 1, 4, 0, 5 };

    private readonly Plugin plugin;
    private readonly Queue<GardenEvent> jobs = new();
    private readonly List<Pop> pops = new();
    private readonly Random rng = new();
    private GardenEvent? job;
    private bool working;
    private float jobTime;
    private float spawn;
    private float mx = -1;
    private float target = -1;
    private float idle = 3;
    private float last;

    public GardenView(Plugin plugin)
    {
        this.plugin = plugin;
        plugin.Service.Sim.Garden.Event += OnEvent;
    }

    /// <summary>Último fotograma en que se dibujó el huerto (para que la habitación no le quite el control del moogle).</summary>
    public static int LastFrame { get; private set; } = -10;

    /// <summary>Parcela bajo el ratón (-1 = ninguna).</summary>
    public int Hovered { get; private set; } = -1;

    public void Dispose() => plugin.Service.Sim.Garden.Event -= OnEvent;

    private void OnEvent(GardenEvent e)
    {
        switch (e.Kind)
        {
            case GardenEventKind.Planted or GardenEventKind.Watered or GardenEventKind.Harvested or GardenEventKind.Cured or GardenEventKind.Fertilized or GardenEventKind.Cleared:
                if (e.Plot >= 0 && jobs.Count < 14)
                    jobs.Enqueue(e);
                break;
            case GardenEventKind.Sold:
                pops.Add(new Pop(PopKind.Text, new Vector2(mx < 0 ? 200 : mx, FeetY - 90), new Vector2(0, -24), 1.8f) { Text = $"+{e.Amount}", Col = Vg.Col(255, 215, 90) });
                break;
            case GardenEventKind.LevelUp:
                pops.Add(new Pop(PopKind.Text, new Vector2(mx < 0 ? 200 : mx, FeetY - 110), new Vector2(0, -14), 2.6f) { Text = Loc.T("garden.level_up", e.Amount), Col = Vg.Col(150, 240, 140) });
                break;
            case GardenEventKind.FarmLevelUp:
                pops.Add(new Pop(PopKind.Text, new Vector2(mx < 0 ? 200 : mx, FeetY - 130), new Vector2(0, -14), 3f) { Text = Loc.T("skills.level_up", e.Amount), Col = Vg.Col(255, 215, 110) });
                break;
        }
    }

    /// <summary>Centro de la parcela y su tamaño (unidades). Las 6 primeras van delante; el resto, en la fila de atrás.</summary>
    public static (Vector2 Center, float W, float H, float K) PlotRect(int index, float width)
    {
        var front = index < 6;
        var col = ColOrder[index % 6];
        var x0 = width * (front ? 0.2f : 0.25f);
        var x1 = width * (front ? 0.8f : 0.75f);
        var cw = (x1 - x0) / 6;
        var center = new Vector2(x0 + (cw * (col + 0.5f)), front ? 282 : 196);
        return (center, cw * 0.84f, front ? 24 : 18, front ? 1f : 0.82f);
    }

    /// <summary>Parcela pulsada con el botón derecho en el último dibujo (-1 = ninguna): se abona.</summary>
    public int RightClicked { get; private set; } = -1;

    /// <summary>Dibuja el huerto. Devuelve la parcela pulsada (-1 = ninguna).</summary>
    public int Draw(Vector2 size, string? preview = null)
    {
        LastFrame = ImGui.GetFrameCount();
        var service = plugin.Service;
        var sim = service.Sim;
        var garden = sim.Garden;
        garden.EnsurePlots();
        var data = garden.Data;
        var decor = new Dictionary<GardenSlot, string>(data.Decor);
        if (preview != null && Catalog.Get(preview) is { Kind: ItemKind.GardenDecor } tryItem)
            decor[tryItem.GardenSlot] = preview;
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        var t = (float)service.Now;
        var dt = Math.Clamp(t - last, 0, 0.1f);
        last = t;

        ImGui.InvisibleButton("##garden", size);
        var hovered = ImGui.IsItemHovered();
        var clicked = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var rightClicked = ImGui.IsItemClicked(ImGuiMouseButton.Right);

        var s = size.Y / 330f;
        var width = size.X / s;
        var v = new Vg(dl, min, s);
        var raining = service.Raining;
        var overControls = zoom.OverControls(ImGui.GetMousePos());
        var mouse = (zoom.ToScene(ImGui.GetMousePos()) - min) / s;
        if (overControls)
            mouse = new Vector2(-9999, -9999);

        UpdateMoogle(dt, width, sim);

        dl.PushClipRect(min, max, true);
        zoom.Begin(dl, min, size, hovered);
        ScenePainter.GardenSky(dl, min, max, t, raining);
        decor.TryGetValue(GardenSlot.Fence, out var fence);
        GardenPainter.Fence(v, fence, -10, width + 10, 160, t);
        Lights(v, decor, width, t, back: true);
        if (decor.TryGetValue(GardenSlot.Scarecrow, out var scare))
            GardenPainter.Object(At(v, width * 0.1f, 212, 0.95f), scare, t);

        Hovered = -1;
        // Fila de atrás, camino, moogle y fila de delante.
        DrawRow(v, garden, width, t, mouse, hovered, back: true);
        decor.TryGetValue(GardenSlot.Path, out var path);
        GardenPainter.Path(v, path, width * 0.14f, width * 0.86f, PathTop, PathBottom, t);
        if (!service.Sim.Away)
            DrawMoogle(v, s, service, width, t);
        DrawRow(v, garden, width, t, mouse, hovered, back: false);

        if (decor.TryGetValue(GardenSlot.Left, out var left))
            GardenPainter.Object(At(v, width * 0.085f, 322, 1f), left, t);
        if (decor.TryGetValue(GardenSlot.Right, out var right))
            GardenPainter.Object(At(v, width * 0.915f, 322, 1f), right, t);
        Lights(v, decor, width, t, back: false);

        DrawPops(v, dt, t);

        if (raining)
            dl.AddRectFilled(min, max, Vg.Col(60, 70, 95, 60));
        ScenePainter.Lighting(dl, min, max, "garden", t);
        if (raining)
            Rain(v, width, t);
        else
            Fireflies(v, width, t);

        DrawStatus(v, garden, width, t);
        var petH = MogPainter.HeightOf(sim.Pet.Stage);
        zoom.End(dl, v.P(mx, FeetY - (petH * 0.5f)), dt);
        DrawBadge(dl, min, garden, raining);
        if (preview != null)
            DrawPreviewBadge(dl, min, max, preview);

        var pet = sim.Pet;
        var headTop = v.P(mx, FeetY - ((MogPainter.HeightOf(pet.Stage) + 26) * 1f));
        var speech = service.Speech;
        if (speech.Speaking(service.Now) && speech.Text is { } text)
            RoomView.SpeechBubble(dl, Vector2.Max(zoom.ToScreen(headTop), min + new Vector2(0, 30)), text, min, max, 1f);
        zoom.DrawControls(dl, hovered);
        dl.PopClipRect();

        if (hovered && Hovered >= 0)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            PlotTooltip(garden, Hovered);
        }

        RightClicked = rightClicked && !overControls ? Hovered : -1;
        return clicked && !overControls ? Hovered : -1;
    }

    private static Vg At(Vg v, float x, float y, float scale)
    {
        var o = v;
        o.Origin = v.P(x, y);
        o.Scale *= scale;
        return o;
    }

    private void DrawRow(Vg v, GardenSim garden, float width, float t, Vector2 mouse, bool hovered, bool back)
    {
        var from = back ? 6 : 0;
        for (var i = from; i < from + 6; i++)
        {
            var (c, w, h, k) = PlotRect(i, width);
            var locked = i >= garden.OpenPlots;
            var p = garden.Data.Plots[i];
            var over = hovered && Math.Abs(mouse.X - c.X) < w / 2 && mouse.Y > c.Y - (h / 2) - (40 * k) && mouse.Y < c.Y + (h / 2);
            if (over)
                Hovered = i;
            var pv = At(v, c.X, c.Y, 1);
            GardenPainter.Soil(pv, w, h, p, locked, over, t);
            if (!locked && GardenCatalog.Get(p.Crop) is { } crop)
                GardenPainter.Plant(At(v, c.X, c.Y + (h * 0.05f), k), crop, p, GardenSim.Stage(p, crop), t);
        }
    }

    private void DrawStatus(Vg v, GardenSim garden, float width, float t)
    {
        for (var i = 0; i < garden.OpenPlots; i++)
        {
            var p = garden.Data.Plots[i];
            if (GardenCatalog.Get(p.Crop) is not { } crop)
                continue;
            var kind = p.Dead ? "dead" : p.Sick ? "sick" : GardenSim.IsRipe(p, crop) ? "ripe" : garden.Thirsty(p) ? "water" : null;
            if (kind == null)
                continue;
            var (c, _, h, k) = PlotRect(i, width);
            var top = c.Y - (GardenPainter.HeightOf(crop, GardenSim.Stage(p, crop)) * k) - 14;
            GardenPainter.Status(At(v, c.X, top, k), kind, t + i);
        }
    }

    // ---------------- El moogle ----------------

    private static float Duration(GardenEventKind kind) => kind switch
    {
        GardenEventKind.Planted => 1.5f,
        GardenEventKind.Harvested => 1.3f,
        GardenEventKind.Cleared => 1.4f,
        _ => 1.3f,
    };

    private void UpdateMoogle(float dt, float width, PetSim sim)
    {
        var anim = plugin.Service.Animator;
        var pet = sim.Pet;
        if (mx < 0)
            mx = target = width * 0.5f;
        var canMove = pet.Created && pet.Stage != Stage.Egg && !pet.Sleeping;
        if (!canMove)
        {
            jobs.Clear();
            job = null;
            working = false;
        }

        if (job == null && jobs.Count > 0)
        {
            job = jobs.Dequeue();
            working = false;
            jobTime = 0;
        }

        var speed = 150f;
        if (job is { } j)
        {
            target = PlotRect(j.Plot, width).Center.X;
            if (!working && Math.Abs(target - mx) < 2)
            {
                working = true;
                jobTime = 0;
                StartWork(j, width);
            }
            else if (working)
            {
                jobTime += dt;
                WorkParticles(j, width, dt);
                if (jobTime >= Duration(j.Kind))
                {
                    job = null;
                    working = false;
                    idle = 4;
                }
            }
        }
        else if (canMove)
        {
            speed = 55;
            idle -= dt;
            if (idle <= 0)
            {
                idle = 6 + ((float)rng.NextDouble() * 8);
                target = rng.Next(3) == 0 ? width * 0.5f : PlotRect(rng.Next(Math.Max(1, sim.Garden.OpenPlots)), width).Center.X;
            }
        }
        else
        {
            target = mx;
        }

        var walk = 0f;
        var d = target - mx;
        if (canMove && !working && Math.Abs(d) > 1.5f)
        {
            mx += MathF.Sign(d) * MathF.Min(MathF.Abs(d), speed * dt);
            walk = MathF.Sign(d);
        }

        anim.AllowWander = false;
        anim.ExternalWalk = walk;
        anim.Hold = job != null;
    }

    private void StartWork(GardenEvent j, float width)
    {
        var (c, _, _, k) = PlotRect(j.Plot, width);
        switch (j.Kind)
        {
            case GardenEventKind.Harvested when j.Crop != null:
                for (var i = 0; i < Math.Max(1, Math.Min(3, j.Amount)); i++)
                {
                    var vel = new Vector2((mx - c.X + ((i - 1) * 10)) * 1.2f, -120 - (i * 15));
                    pops.Add(new Pop(PopKind.Crop, new Vector2(c.X, c.Y - (14 * k)), vel, 0.9f) { Crop = j.Crop });
                }

                pops.Add(new Pop(PopKind.Text, new Vector2(c.X, c.Y - (50 * k)), new Vector2(0, -20), 1.5f)
                {
                    Text = j.Quality == CropQuality.Normal ? $"+{j.Amount}" : $"+{j.Amount} {Loc.T("garden.q" + (int)j.Quality)}",
                    Col = GardenPainter.QualityColor(j.Quality),
                });
                break;
            case GardenEventKind.Cured:
                for (var i = 0; i < 8; i++)
                    pops.Add(new Pop(PopKind.Sparkle, new Vector2(c.X + rng.Next(-12, 12), c.Y - rng.Next(4, 24)), new Vector2(rng.Next(-10, 10), -30), 1.1f) { Col = Vg.Col(150, 240, 160) });
                break;
        }
    }

    private void WorkParticles(GardenEvent j, float width, float dt)
    {
        spawn -= dt;
        if (spawn > 0)
            return;
        spawn = 0.07f;
        var (c, w, _, _) = PlotRect(j.Plot, width);
        var hand = new Vector2(mx + 22, FeetY - 34);
        switch (j.Kind)
        {
            case GardenEventKind.Watered:
                pops.Add(new Pop(PopKind.Drop, hand + new Vector2(-14, -6), new Vector2(-20 + rng.Next(-8, 8), 10), 0.6f) { Floor = c.Y });
                break;
            case GardenEventKind.Planted or GardenEventKind.Cleared:
                if (rng.Next(2) == 0)
                    pops.Add(new Pop(PopKind.Dirt, new Vector2(c.X + rng.Next(-(int)(w / 3), (int)(w / 3)), c.Y), new Vector2(rng.Next(-30, 30), -60 - rng.Next(30)), 0.7f) { Col = Vg.Col(120, 85, 55), Floor = c.Y + 4 });
                break;
            case GardenEventKind.Fertilized:
                pops.Add(new Pop(PopKind.Dirt, new Vector2(c.X + rng.Next(-(int)(w / 3), (int)(w / 3)), c.Y - 26), new Vector2(0, 40), 0.6f) { Col = Vg.Col(70, 50, 30), Floor = c.Y });
                break;
        }
    }

    private void DrawMoogle(Vg v, float s, PetService service, float width, float t)
    {
        var pet = service.Sim.Pet;
        var anim = service.Animator;
        var vg = new Vg(v.Dl, v.P(mx, FeetY), s * 1f);
        var pose = anim.Pose;
        var size = pet.Stage switch
        {
            Stage.Baby => 0.62f,
            Stage.Child => 0.76f,
            Stage.Teen => 0.88f,
            _ => 1f,
        };
        var height = MogPainter.HeightOf(pet.Stage);
        var k = working ? Math.Clamp(jobTime / Duration(job!.Value.Kind), 0, 1) : 0;

        if (working && job is { } j)
        {
            pose.LookX = 0;
            switch (j.Kind)
            {
                case GardenEventKind.Watered:
                    pose.ArmR = 7;
                    pose.Tilt = 0.06f;
                    pose.Eyes = Eyes.Happy;
                    break;
                case GardenEventKind.Planted or GardenEventKind.Cleared or GardenEventKind.Fertilized:
                    pose.Tilt = MathF.Abs(MathF.Sin(t * 7)) * 0.16f;
                    pose.ArmL = pose.ArmR = MathF.Sin(t * 7) * 4;
                    break;
                case GardenEventKind.Harvested:
                    pose.ArmL = pose.ArmR = 9;
                    pose.Eyes = Eyes.Happy;
                    pose.Mouth = Mouth.Open;
                    pose.Jump = k > 0.7f ? MathF.Sin((k - 0.7f) / 0.3f * MathF.PI) * 8 : 0;
                    break;
                case GardenEventKind.Cured:
                    pose.ArmR = 6;
                    pose.Eyes = Eyes.Happy;
                    break;
            }
        }

        MogPainter.Draw(vg, service.Look(), pose, t);
        anim.DrawEffects(vg, pet);

        if (!working || job is not { } w)
            return;
        var lift = (pose.Bob - pose.Jump) * size;
        var hand = new Vector2(26 * size, (-height * 0.3f) + lift - pose.ArmR);
        var tool = vg;
        tool.Origin = vg.P(hand);
        tool.Scale *= 0.9f;
        switch (w.Kind)
        {
            case GardenEventKind.Watered:
                GardenPainter.WateringCan(tool, -0.45f + (MathF.Sin(t * 4) * 0.05f));
                break;
            case GardenEventKind.Planted:
                GardenPainter.Sack(tool, Vg.Col(205, 175, 120));
                break;
            case GardenEventKind.Fertilized:
                GardenPainter.Sack(tool, Vg.Col(120, 95, 70));
                break;
            case GardenEventKind.Cleared:
                GardenPainter.Shovel(tool, -0.4f + (MathF.Sin(t * 7) * 0.4f));
                break;
            case GardenEventKind.Cured:
                GardenPainter.Bottle(tool);
                break;
            case GardenEventKind.Harvested:
                var basket = vg;
                basket.Origin = vg.P(0, (-height * 0.18f) + lift);
                GardenPainter.Basket(basket);
                break;
        }
    }

    // ---------------- Efectos ----------------

    private enum PopKind
    {
        Crop,
        Text,
        Drop,
        Dirt,
        Sparkle,
    }

    private struct Pop
    {
        public PopKind Kind;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float Age;
        public float Floor;
        public string? Crop;
        public string? Text;
        public uint Col;

        public Pop(PopKind kind, Vector2 pos, Vector2 vel, float life)
        {
            Kind = kind;
            Pos = pos;
            Vel = vel;
            Life = life;
            Age = 0;
            Floor = float.MaxValue;
            Crop = null;
            Text = null;
            Col = 0xFFFFFFFF;
        }
    }

    private void DrawPops(Vg v, float dt, float t)
    {
        for (var i = pops.Count - 1; i >= 0; i--)
        {
            var p = pops[i];
            p.Age += dt;
            if (p.Kind is PopKind.Crop or PopKind.Drop or PopKind.Dirt)
                p.Vel.Y += 260 * dt;
            p.Pos += p.Vel * dt;
            if (p.Pos.Y > p.Floor)
            {
                p.Pos.Y = p.Floor;
                p.Vel = Vector2.Zero;
            }

            if (p.Age >= p.Life)
            {
                pops.RemoveAt(i);
                continue;
            }

            pops[i] = p;
            var a = Math.Clamp(1 - (p.Age / p.Life), 0, 1);
            switch (p.Kind)
            {
                case PopKind.Crop when p.Crop != null:
                    GardenPainter.Produce(At(v, p.Pos.X, p.Pos.Y, 0.55f), p.Crop, t);
                    break;
                case PopKind.Text:
                    v.Text(p.Pos.X - (p.Text?.Length ?? 0) * 3.2f, p.Pos.Y, p.Text ?? string.Empty, Vg.WithAlpha(p.Col, a), 15);
                    break;
                case PopKind.Drop:
                    if (p.Vel == Vector2.Zero)
                        v.Ellipse(p.Pos.X, p.Pos.Y, 4 * (1 - a) + 1, 1.2f, Vg.Col(150, 200, 250, (int)(200 * a)));
                    else
                        v.Ellipse(p.Pos.X, p.Pos.Y, 1.4f, 2.4f, Vg.Col(110, 180, 245, (int)(230 * a)));
                    break;
                case PopKind.Dirt:
                    v.Circle(p.Pos.X, p.Pos.Y, 1.6f, Vg.WithAlpha(p.Col, a));
                    break;
                case PopKind.Sparkle:
                    v.Star(p.Pos.X, p.Pos.Y, 2 + (2 * a), Vg.WithAlpha(p.Col, a), p.Age * 4);
                    break;
            }
        }

        if (pops.Count > 150)
            pops.RemoveRange(0, pops.Count - 150);
    }

    private static void Rain(Vg v, float width, float t)
    {
        for (var i = 0; i < 80; i++)
        {
            var speed = 380 + (i % 5 * 40);
            var y = ((t * speed) + (i * 53)) % 340;
            var x = (((i * 41) + (t * 50)) % (width + 40)) - 20;
            v.Line(x, y - 10, x - 3, y + 2, Vg.Col(200, 215, 240, 150), 1.1f);
        }

        // Salpicaduras en el suelo.
        for (var i = 0; i < 14; i++)
        {
            var k = ((t * 1.7f) + (i * 0.37f)) % 1;
            var x = (i * 71 % (int)Math.Max(1, width)) + 8;
            var y = 170 + (i * 37 % 150);
            v.Ellipse(x, y, 1 + (k * 5), 0.5f + (k * 1.6f), 0, Vg.Col(220, 235, 255, (int)(170 * (1 - k))), 1);
        }
    }

    private static void Fireflies(Vg v, float width, float t)
    {
        var (day, _) = ScenePainter.LightAt(ScenePainter.Hour);
        var night = 1 - day;
        if (night < 0.35f)
            return;
        for (var i = 0; i < 12; i++)
        {
            var x = ((i * 97) % (int)Math.Max(1, width)) + (MathF.Sin((t * 0.6f) + i) * 22);
            var y = 175 + ((i * 43) % 120) + (MathF.Cos((t * 0.8f) + (i * 1.7f)) * 12);
            var blink = Math.Max(0, MathF.Sin((t * 2.3f) + (i * 2.1f)));
            var a = (int)(night * blink * 255);
            v.Circle(x, y, 5, Vg.Col(230, 255, 120, a / 6));
            v.Circle(x, y, 1.6f, Vg.Col(240, 255, 160, a));
        }
    }

    private static void Lights(Vg v, Dictionary<GardenSlot, string> decor, float width, float t, bool back)
    {
        if (!decor.TryGetValue(GardenSlot.Lights, out var id))
            return;
        if (id == "gdec_fairylights")
        {
            if (!back)
                return;
            var n = (int)(width / 22);
            for (var i = 0; i <= n; i++)
            {
                var x = i * 22f;
                var y = 140 + (MathF.Sin(i * 1.3f) * 2);
                if (i > 0)
                    v.Curve(x - 22, 140 + (MathF.Sin((i - 1) * 1.3f) * 2), x - 11, 146, x, y, Vg.Col(60, 70, 60), 1);
                var col = Vg.Hsv(i * 0.13f % 1, 0.6f, 1);
                v.Circle(x, y + 3, 2.2f, col);
                ScenePainter.AddLight(v.P(x, y + 3), 2 * v.Scale, col);
            }

            return;
        }

        if (back)
            return;
        GardenPainter.Object(At(v, width * 0.16f, PathBottom, 0.9f), id, t);
        var mirror = At(v, width * 0.84f, PathBottom, 0.9f);
        mirror.Stretch = new Vector2(-1, 1);
        GardenPainter.Object(mirror, id, t);
    }


    /// <summary>Aviso de que lo que se ve es una prueba, no lo que tienes puesto.</summary>
    private static void DrawPreviewBadge(ImDrawListPtr dl, Vector2 min, Vector2 max, string id)
    {
        var text = Loc.T("garden.preview_banner", Loc.T("item." + id));
        var ts = ImGui.CalcTextSize(text);
        var pad = new Vector2(8, 4) * ImGuiHelpers.GlobalScale;
        var pos = new Vector2(max.X - ts.X - (pad.X * 2) - (6 * ImGuiHelpers.GlobalScale), min.Y + (6 * ImGuiHelpers.GlobalScale));
        dl.AddRectFilled(pos, pos + ts + (pad * 2), Vg.Col(40, 30, 60, 210), 6);
        dl.AddRect(pos, pos + ts + (pad * 2), Vg.Col(255, 210, 80), 6, ImDrawFlags.None, 1.5f);
        dl.AddText(pos + pad, Vg.Col(255, 225, 140), text);
    }
    private static void DrawBadge(ImDrawListPtr dl, Vector2 min, GardenSim garden, bool raining)
    {
        var text = Loc.T("garden.level", garden.Level) + (raining ? "  ·  " + Loc.T("garden.raining") : string.Empty);
        var size = ImGui.CalcTextSize(text);
        var pos = min + new Vector2(8, 8);
        dl.AddRectFilled(pos - new Vector2(6, 3), pos + size + new Vector2(6, 3), Vg.Col(30, 30, 40, 170), 6);
        dl.AddText(pos, raining ? Vg.Col(170, 210, 255) : Vg.Col(170, 240, 150), text);
    }

    public static void PlotTooltip(GardenSim garden, int index)
    {
        ImGui.BeginTooltip();
        if (index >= garden.OpenPlots)
        {
            ImGui.TextUnformatted(Loc.T("garden.plot_locked", GardenCatalog.LevelForPlot(index)));
            ImGui.EndTooltip();
            return;
        }

        var p = garden.Data.Plots[index];
        if (GardenCatalog.Get(p.Crop) is not { } crop)
        {
            ImGui.TextUnformatted(Loc.T("garden.plot_empty"));
            ImGui.TextDisabled(Loc.T("garden.click_plant"));
            EnergyCost(garden.PlantEnergy);
            ImGui.EndTooltip();
            return;
        }

        ImGui.TextUnformatted(Loc.T(crop.NameKey));
        if (p.Dead)
        {
            ImGui.TextColored(UiKit.Bad, Loc.T("garden.dead"));
            ImGui.TextDisabled(Loc.T("garden.click_clear"));
            EnergyCost(garden.ClearEnergy);
        }
        else
        {
            var need = GardenSim.NeedHours(p, crop);
            var ripe = GardenSim.IsRipe(p, crop);
            ImGui.TextUnformatted(ripe ? Loc.T("garden.ripe") : Loc.T("garden.growing", (int)(Math.Clamp(p.Growth / need, 0, 1) * 100), GardenTime(need - p.Growth)));
            ImGui.TextUnformatted(Loc.T("garden.water", (int)(p.Water * 100)) + "  ·  " + Loc.T("garden.health", (int)p.Health));
            if (p.Sick)
                ImGui.TextColored(UiKit.Bad, Loc.T("garden.sick"));
            if (p.Fertilized)
                ImGui.TextColored(UiKit.Good, Loc.T("garden.fertilized"));
            else if (!ripe)
            {
                ImGui.TextDisabled(Loc.T("garden.not_fertilized", garden.Data.Fertilizer));
            }
            if (crop.Regrow > 1)
                ImGui.TextDisabled(Loc.T("garden.harvests_left", crop.Regrow - p.Harvests));
            var water = GardenSim.CanWater(p);
            ImGui.TextDisabled(Loc.T(ripe ? "garden.click_harvest" : water ? "garden.click_water" : "garden.click_info"));
            if (ripe)
                EnergyCost(garden.HarvestEnergy);
            else if (water && !garden.Raining)
                EnergyCost(garden.WaterEnergy);
            if (p.Sick)
                ImGui.TextDisabled(Loc.T("garden.cost_cure", garden.CureEnergy));
        }

        ImGui.TextDisabled(Loc.T("garden.right_menu"));
        ImGui.EndTooltip();
    }

    /// <summary>Lo que gasta la acción, en amarillo.</summary>
    private static void EnergyCost(float cost) => ImGui.TextColored(new System.Numerics.Vector4(1f, 0.85f, 0.4f, 1), Loc.T("garden.cost", cost));

    /// <summary>"2 h 15 min" o "35 min".</summary>
    public static string GardenTime(double hours)
    {
        if (hours <= 0)
            return "0 min";
        var total = (int)Math.Ceiling(hours * 60);
        return total >= 60 ? $"{total / 60} h {total % 60:00} min" : $"{total} min";
    }
}
