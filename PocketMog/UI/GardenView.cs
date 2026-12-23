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
/// La escena del huerto: las parcelas, los adornos, la lluvia, las luciérnagas de noche y el moogle,
/// que va andando a cada parcela a plantar, regar o cosechar lo que le mandas (el efecto ya está hecho; esto es el teatro).
/// </summary>
public sealed partial class GardenView : IDisposable
{
    private readonly SceneZoom zoom = new() { CanDrag = true };

    public SceneZoom Zoom => zoom;

    private const float PathTop = 226f;
    private const float PathBottom = 250f;
    private const float FeetY = 244f;

    /// <summary>Los faroles van en el borde de atrás del camino, para no tapar al moogle ni al Paissa cuando pasan.</summary>
    private const float LampY = PathTop + 2;
    private static readonly int[] ColOrder = { 2, 3, 1, 4, 0, 5 };

    private readonly Plugin plugin;
    private readonly Queue<GardenEvent> jobs = new();
    private readonly List<Pop> pops = new();
    private readonly Random rng = new();
    private GardenEvent? job;
    private bool working;
    private float jobTime;
    private float spawn;
    private const float Unset = -99999;
    private float mx = Unset;
    private float target = Unset;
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
            case GardenEventKind.ButlerHarvested or GardenEventKind.ButlerWatered or GardenEventKind.ButlerCleaned:
                OnButlerEvent(e);
                break;
            case GardenEventKind.Sold:
                pops.Add(new Pop(PopKind.Text, new Vector2(mx == Unset ? 200 : mx, my - 90), new Vector2(0, -24), 1.8f) { Text = $"+{e.Amount}", Col = Vg.Col(255, 215, 90) });
                break;
            case GardenEventKind.HoneyCollected:
                PopHoney(lastHive, e.Amount);
                break;
            case GardenEventKind.HiveBought:
                ShowSpot(-0.5f);
                break;
            case GardenEventKind.LevelUp:
                pops.Add(new Pop(PopKind.Text, new Vector2(mx == Unset ? 200 : mx, my - 110), new Vector2(0, -14), 2.6f) { Text = Loc.T("garden.level_up", e.Amount), Col = Vg.Col(150, 240, 140) });
                break;
            case GardenEventKind.FarmLevelUp:
                pops.Add(new Pop(PopKind.Text, new Vector2(mx == Unset ? 200 : mx, my - 130), new Vector2(0, -14), 3f) { Text = Loc.T("skills.level_up", e.Amount), Col = Vg.Col(255, 215, 110) });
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

        var released = ImGui.InvisibleButton("##garden", size);
        var hovered = ImGui.IsItemHovered();
        var pressed = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var held = ImGui.IsItemActive();
        var rightClicked = ImGui.IsItemClicked(ImGuiMouseButton.Right);

        var s = size.Y / 330f;
        var width = size.X / s;
        if (mx == Unset)
            mx = target = width * 0.5f;
        var asleep = sim.Pet.Sleeping;
        MoveView(dt, width, !asleep && !sim.Away && sim.Pet.Created);
        var v = new Vg(dl, min - new Vector2(cam * s, 0), s);

        // La lluvia, los pétalos y las luciérnagas van con la pantalla, no con el prado.
        var air = new Vg(dl, min, s);
        var raining = service.Raining;
        // En los minijuegos la vista sigue al moogle y no hay botón de agrandar: solo se juega.
        if (GameActive)
            zoom.Follow();
        var bigButton = BigButtonRect(min, max, garden, raining);
        var overBig = !GameActive && shake == null && Over(bigButton);
        var exit = WorldHud.TownRect(min, size, bigButton.Max.Y - bigButton.Min.Y + (5 * ImGuiHelpers.GlobalScale));
        var overExit = !GameActive && shake == null && ShowTown && Over(exit);
        var canArrow = !GameActive && shake == null && !ShowingResult;
        var overLeft = canArrow && Zone > -1 && Over(ArrowRect(min, size, -1));
        var overRight = canArrow && Zone < 1 && Over(ArrowRect(min, size, 1));
        var overControls = overBig || overExit || overLeft || overRight || zoom.OverControls(ImGui.GetMousePos());
        BigClicked = hovered && overBig && pressed;
        TownClicked = hovered && overExit && pressed && TownBlocked == null;
        var clicked = zoom.Click(pressed, held, released, overControls, dragId != null || GameActive);
        var mouse = ((zoom.ToScene(ImGui.GetMousePos()) - min) / s) + new Vector2(cam, 0);
        var canWalk = sim.Pet.Created && sim.Pet.Stage != Stage.Egg && !asleep && !sim.Away;
        if (hovered && pressed && (overLeft || overRight) && dragId == null)
            TakeArrow(overLeft ? -1 : 1, width, canWalk);
        if (overControls)
            mouse = new Vector2(-9999, -9999);

        // «Sacude el árbol» tiene su propia escena.
        if (shake != null)
        {
            Hovered = RightClicked = TreeClicked = HiveClicked = -1;
            CompostClicked = PicnicClicked = false;
            dl.PushClipRect(min, max, true);
            DrawShake(dl, min, size, hovered, raining, dt, t);
            dl.PopClipRect();
            return -1;
        }

        // Dormido no está en el huerto: duerme en casa. Si se duerme a mitad de un minijuego, se acaba con lo que lleve.
        if (asleep && GameActive)
            gameTime = gameLen;
        var playing = GameActive;
        var showingResult = ShowingResult;
        if (showingResult && hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            DismissResult();
        if (playing)
            UpdateGame(dt, width, sim, mouse, hovered && !overControls);
        else
            UpdateMoogle(dt, width, sim, canWalk && !Arranging && !showingResult && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput ? FarmView.Keys() : Vector2.Zero);

        // Adornos sueltos (se pueden mover), cada uno en la capa que le toca por su altura en la escena.
        var objects = ObjectLayout(decor, data.Extra ??= new(), data.Moved, width);
        AddLiving(objects, garden, width);
        objects = objects.OrderBy(o => o.At.Y).ToList();
        CompostHovered = false;
        TreeHovered = -1;

        dl.PushClipRect(min, max, true);
        using var crop = Vg.Crop(dl);
        zoom.Begin(dl, min, size, hovered);
        ScenePainter.GardenSky(dl, min, max, t, raining, Side, cam);
        ScenePainter.SealLights(dl);
        var (x0, x1) = (-Side - 10, width + Side + 10);
        decor.TryGetValue(GardenSlot.Fence, out var fence);
        GardenPainter.Fence(v, fence, x0, x1, 160, t);
        ScenePainter.SealLights(dl);
        Lights(v, decor, width, t, back: true);
        ScenePainter.SealLights(dl);
        decor.TryGetValue(GardenSlot.Path, out var path);
        GardenPainter.Path(v, path, -Side + 24, width + Side - 24, PathTop, PathBottom, t);
        ScenePainter.GardenEnds(dl, min, max, t, Side, cam);
        ScenePainter.SealLights(dl);
        DrawMarker(v);

        // De atrás adelante: los adornos, las dos filas de parcelas, los faroles, el Paissa y el moogle, cada uno a su altura.
        Hovered = -1;
        var touch = hovered && !Arranging && !playing && !showingResult;
        var layers = new List<(float Y, Action Draw)>
        {
            (200, () => DrawRow(v, garden, width, t, mouse, touch, back: true)),
            (282, () => DrawRow(v, garden, width, t, mouse, touch, back: false)),
            (LampY, () =>
            {
                Lights(v, decor, width, t, back: false);
                ScenePainter.SealLights(dl);
            }),
        };
        ButlerHovered = false;
        if (!playing)
            layers.Add((ButlerFeetY, () => DrawButler(v, garden, width, dt, t, mouse, touch)));
        if (!service.Sim.Away && !asleep)
            layers.Add((my, () => DrawMoogle(v, s, service, width, t)));
        foreach (var o in objects)
            layers.Add((o.At.Y, () => DrawObject(v, o, t)));
        foreach (var (_, draw) in layers.OrderBy(l => l.Y))
            draw();
        DrawCompostBadge(v, objects, garden, mouse, hovered && !Arranging && !playing && !showingResult, t);
        DrawTreeBadges(v, objects, garden, mouse, hovered && !Arranging && !playing && !showingResult, t);
        DrawHiveBadges(v, objects, garden, mouse, touch, t);

        if (playing)
            DrawGame(v, width, t);
        DrawPops(v, dt, t);

        if (raining)
            dl.AddRectFilled(min, max, Vg.Col(60, 70, 95, 60));
        ScenePainter.Lighting(dl, min, max, "garden", t);
        if (raining)
            Rain(air, width, t);
        else
        {
            Fireflies(air, width, t);
            GardenPainter.SeasonAmbience(air, width, 340, t, Seasons.Now, ScenePainter.LightAt(ScenePainter.Hour).Item1);
        }

        DrawStatus(v, garden, width, t);

        // Los recuadros de mover adornos van dentro del zoom (si no, no coinciden con los adornos al acercar);
        // y durante un minijuego no se mueve nada, para que el mismo clic no haga dos cosas.
        if (Arranging && !playing)
            ArrangeOverlay(v, objects, mouse, hovered && !overControls, width);
        var petH = MogPainter.HeightOf(sim.Pet.Stage);
        zoom.End(dl, asleep || look != null ? air.P(width * 0.5f, FeetY - 40) : v.P(mx, my - (petH * 0.5f)), dt);
        DrawBadge(dl, min, garden, raining);
        if (asleep)
            DrawAsleepBadge(dl, min, max, sim.Pet.Name);
        if (preview != null)
            DrawPreviewBadge(dl, min, max, bigButton.Max.Y, preview);

        var pet = sim.Pet;
        var headTop = v.P(mx, my - ((MogPainter.HeightOf(pet.Stage) + 26) * 1f));
        var speech = service.Speech;
        if (!asleep && speech.Speaking(service.Now) && speech.Text is { } text)
            RoomView.SpeechBubble(dl, Vector2.Max(zoom.ToScreen(headTop), min + new Vector2(0, 30)), text, min, max, 1f);
        if (playing || resultUntil > t)
            DrawGameHud(dl, min, max, t);
        zoom.DrawControls(dl, hovered);
        if (!playing)
        {
            DrawBigButton(dl, bigButton, hovered && overBig);
            if (ShowTown)
                WorldHud.DrawTown(dl, exit, hovered && overExit, TownBlocked);
        }

        if (canArrow && Zone > -1)
            DrawArrow(dl, min, size, -1, hovered && overLeft);
        if (canArrow && Zone < 1)
            DrawArrow(dl, min, size, 1, hovered && overRight);
        dl.PopClipRect();

        CompostClicked = PicnicClicked = false;
        TreeClicked = HiveClicked = -1;
        if (!held)
            steering = false;
        pressedFor = held ? pressedFor + dt : 0;
        if (playing || Arranging || showingResult || zoom.Dragging)
        {
            RightClicked = -1;
            return -1;
        }

        if (hovered && ButlerHovered && !overControls && TreeHovered < 0 && !CompostHovered)
        {
            // El Paissa está delante de la parcela que tenga detrás: si se le puede acariciar, el clic es para él.
            // Mientras descansa la voz, el clic sigue a la parcela (y solo se avisa si no hay nada detrás).
            if (ButlerReady)
            {
                ButlerPetting(clicked, t);
                RightClicked = -1;
                return -1;
            }

            if (Hovered < 0)
                ButlerWaitTip(t);
        }

        if (hovered && TreeHovered >= 0)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            TreeTooltip(garden, TreeHovered);
            if (clicked && !overControls)
            {
                TreeClicked = TreeHovered;
                var tree = objects.First(o => o.Id == "orchard" + TreeHovered).At;
                Walk(tree + new Vector2(mx < tree.X ? -34 : 34, 8), width);
            }

            RightClicked = -1;
            return -1;
        }

        if (hovered && HiveHovered >= 0)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            HiveTooltip(garden, HiveHovered);
            if (clicked && !overControls)
            {
                HiveClicked = HiveHovered;
                lastHive = objects.First(o => o.Id == "hive" + HiveHovered).At;
                Walk(lastHive + new Vector2(mx < lastHive.X ? -44 : 44, 3), width);
            }

            RightClicked = -1;
            return -1;
        }

        if (hovered && PicnicHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            UiKit.WrapTip(PicnicTip(service.Sim.Town));
            PicnicClicked = clicked && !overControls;
            RightClicked = -1;
            return -1;
        }

        if (hovered && CompostHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            CompostTooltip(garden);
            CompostClicked = clicked && !overControls;
            RightClicked = -1;
            return -1;
        }

        if (hovered && Hovered >= 0)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            PlotTooltip(garden, Hovered);
        }

        // En la hierba o en el camino, el clic es para pasear; con el botón pulsado, el moogle sigue al ratón.
        if (hovered && Hovered < 0 && canWalk && !overControls && mouse.Y > 162)
        {
            if (clicked)
                Walk(mouse, width);
            if (pressed && !zoom.Zoomed)
                steering = true;
        }

        if (steering && held && pressedFor > 0.18f && canWalk && Vector2.Distance(mouse, new Vector2(mx, my)) > 10 && mouse.X > -5000)
        {
            Walk(mouse, width);
            markerAt = t - 0.3f;
        }

        RightClicked = rightClicked && !overControls ? Hovered : -1;
        return clicked && !overControls ? Hovered : -1;
    }

    // ---------------- Adornos sueltos ----------------

    /// <summary>Modo «mover adornos»: se arrastran con el ratón y no se puede tocar las parcelas.</summary>
    public bool Arranging { get; set; }

    /// <summary>Se ha pulsado la abonera en el último dibujo (para recoger el abono).</summary>
    public bool CompostClicked { get; private set; }

    private bool CompostHovered { get; set; }

    /// <summary>Hueco de árbol pulsado en el último dibujo (-1 ninguno): para recoger la fruta o ir a la pestaña Árboles.</summary>
    public int TreeClicked { get; private set; } = -1;

    private int TreeHovered { get; set; } = -1;

    private string? dragId;
    private Vector2 dragGrab;

    /// <summary>Un adorno suelto ya colocado: hueco, id, punto de apoyo (unidades de la escena) y tamaño.</summary>
    private readonly record struct Placed(GardenSlot Slot, string Id, Vector2 At, float K);

    /// <summary>Sitio de siempre de cada hueco: X en fracción del ancho, Y en unidades de la escena, y tamaño.</summary>
    private static (float X, float Y, float K) DefaultSpot(GardenSlot slot) => slot switch
    {
        GardenSlot.Scarecrow => (0.1f, 212, 0.95f),
        GardenSlot.Left => (0.085f, 322, 1f),
        GardenSlot.Right => (0.915f, 322, 1f),
        GardenSlot.Corner => (0.9f, 212, 0.9f),
        GardenSlot.Pots => (0.5f, 326, 0.85f),
        _ => (0.2f, 214, 0.85f),
    };

    /// <summary>Recuadro para cogerlo con el ratón, respecto a su punto de apoyo (sin escalar).</summary>
    private static (Vector2 Min, Vector2 Max) ObjectBounds(GardenSlot slot) => slot switch
    {
        GardenSlot.Scarecrow => (new(-26, -92), new(26, 6)),
        GardenSlot.Pots => (new(-36, -32), new(36, 5)),
        GardenSlot.Compost => (new(-26, -44), new(26, 5)),
        GardenSlot.Orchard => (new(-32, -118), new(32, 8)),
        GardenSlot.Hive => (new(-24, -60), new(30, 5)),
        GardenSlot.Picnic => (new(-42, -50), new(42, 7)),
        GardenSlot.Corner => (new(-24, -70), new(24, 5)),
        _ => (new(-36, -80), new(36, 6)),
    };

    /// <summary>Recuadro de un objeto colocado; el de un árbol va a la medida de lo que ha crecido.</summary>
    private (Vector2 Min, Vector2 Max) Bounds(Placed o)
    {
        if (o.Slot != GardenSlot.Orchard)
            return ObjectBounds(o.Slot);
        var garden = plugin.Service.Sim.Garden;
        var slot = int.Parse(o.Id[7..]);
        if (garden.Orchard[slot].Tree == null)
            return (new(-28, -34), new(28, 9));
        var g = garden.TreeProgress(slot);
        if (g < 0.3f)
            return (new(-16, -34), new(16, 6));
        var k = 0.45f + (0.55f * Math.Clamp((g - 0.3f) / 0.7f, 0, 1));
        return (new(-42 * k, -120 * k), new(42 * k, 8));
    }

    private static List<Placed> ObjectLayout(Dictionary<GardenSlot, string> decor, List<string> extra, Dictionary<string, FurniturePos> moved, float width)
    {
        var list = new List<Placed>();
        foreach (var (slot, id) in decor.Select(d => (d.Key, d.Value)).Concat(extra.Select(id => (Catalog.Get(id)?.GardenSlot ?? GardenSlot.Fence, id))))
        {
            if (!GardenSim.Movable(slot))
                continue;
            var (dx, dy, k) = DefaultSpot(slot);
            var at = new Vector2(width * dx, dy);
            if (moved.TryGetValue(id, out var m))
            {
                at = new Vector2(ToX(m.X, width), m.Y * 330f);
                k = DepthOf(at.Y);
            }

            list.Add(new Placed(slot, id, at, k));
        }

        return list.OrderBy(o => o.At.Y).ToList();
    }

    private void DrawObject(Vg v, Placed o, float t)
    {
        var at = At(v, o.At.X, o.At.Y, o.K);
        switch (o.Slot)
        {
            case GardenSlot.Orchard:
                DrawOrchard(at, int.Parse(o.Id[7..]), t);
                break;
            case GardenSlot.Hive:
            {
                var slot = int.Parse(o.Id[4..]);
                GardenPainter.Hive(at, slot, plugin.Service.Sim.Garden.Hives[slot].Ready, t);
                GardenPainter.HiveBees(at, slot, t, !plugin.Service.Raining && ScenePainter.LightAt(ScenePainter.Hour).Item1 > 0.4f);
                break;
            }

            case GardenSlot.Picnic:
                ScenePainter.PicnicCorner(at, plugin.Service.Sim.Town.PicnicDone, t);
                break;
            default:
                GardenPainter.Object(at, o.Id, t);
                break;
        }

        ScenePainter.SealLights(v.Dl);
    }

    // ---------------- Árboles frutales ----------------

    private void DrawOrchard(Vg v, int slot, float t)
    {
        var garden = plugin.Service.Sim.Garden;
        var tree = garden.Orchard[slot];
        if (tree.Tree == null)
            GardenPainter.OrchardEmpty(v, t);
        else
            GardenPainter.FruitTree(v, tree.Tree, garden.TreeProgress(slot), tree.Ready, t + slot);
    }

    /// <summary>Sobre cada árbol con fruta lista: una burbuja con su fruta y cuántas tandas hay.</summary>
    private void DrawTreeBadges(Vg v, List<Placed> objects, GardenSim garden, Vector2 mouse, bool canHover, float t)
    {
        foreach (var o in objects)
        {
            if (o.Slot != GardenSlot.Orchard)
                continue;
            var slot = int.Parse(o.Id[7..]);
            var tree = garden.Orchard[slot];
            var grown = garden.TreeProgress(slot);
            var top = tree.Tree == null ? -34f : grown < 0.3f ? -34f : -118f * (0.45f + (0.55f * Math.Clamp((grown - 0.3f) / 0.7f, 0, 1)));
            var (bMin, bMax) = Bounds(o);
            bMin.Y = top;
            if (canHover && mouse.X >= o.At.X + (bMin.X * o.K) && mouse.X <= o.At.X + (bMax.X * o.K) && mouse.Y >= o.At.Y + (bMin.Y * o.K) && mouse.Y <= o.At.Y + (bMax.Y * o.K))
                TreeHovered = slot;
            if (tree.Ready <= 0 || GardenCatalog.Tree(tree.Tree) is not { } def)
                continue;
            var b = At(v, o.At.X, o.At.Y + (top * o.K) - 12 + (MathF.Sin((t * 3) + slot) * 1.5f), 1);
            b.Circle(0, 0, 10, Vg.Col(255, 253, 245, 235), Vg.Col(120, 95, 70), 1.3f);
            var fruit = b;
            fruit.Scale *= 0.42f;
            GardenPainter.Produce(fruit, def.Fruit, t);
            b.Text(7, -15, tree.Ready.ToString(), Vg.Col(255, 225, 110), 13);
        }
    }

    private static void TreeTooltip(GardenSim garden, int slot)
    {
        var tree = garden.Orchard[slot];
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(300 * ImGuiHelpers.GlobalScale);
        if (GardenCatalog.Tree(tree.Tree) is not { } def)
        {
            ImGui.TextUnformatted(Loc.T("orchard.slot", slot + 1));
            ImGui.TextDisabled(Loc.T("orchard.empty_tip"));
        }
        else
        {
            ImGui.TextUnformatted(Loc.T("item." + def.Id));
            if (!garden.TreeGrown(slot))
            {
                ImGui.TextUnformatted(Loc.T("orchard.growing", $"{garden.TreeProgress(slot) * 100:0}", GardenTime(garden.TreeLeft(slot))));
            }
            else
            {
                ImGui.TextUnformatted(Loc.T("orchard.ready", tree.Ready, def.Cap));
                if (tree.Ready < def.Cap)
                    ImGui.TextDisabled(Loc.T("orchard.next", GardenTime(garden.TreeLeft(slot))));
                else
                    ImGui.TextColored(UiKit.Bad, Loc.T("orchard.full"));
            }

            ImGui.TextDisabled(Loc.T(tree.Ready > 0 ? "orchard.click_collect" : "orchard.click_open"));
        }

        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    /// <summary>Sobre la abonera: un saquito con los sacos listos, o lo que falta para el siguiente.</summary>
    private void DrawCompostBadge(Vg v, List<Placed> objects, GardenSim garden, Vector2 mouse, bool canHover, float t)
    {
        foreach (var o in objects)
        {
            if (o.Slot != GardenSlot.Compost || GardenCatalog.Compost(o.Id) == null)
                continue;
            var (bMin, bMax) = Bounds(o);
            var over = canHover && mouse.X >= o.At.X + (bMin.X * o.K) && mouse.X <= o.At.X + (bMax.X * o.K) && mouse.Y >= o.At.Y + (bMin.Y * o.K) && mouse.Y <= o.At.Y + (bMax.Y * o.K);
            if (over)
                CompostHovered = true;
            var ready = garden.Data.CompostReady;
            if (ready <= 0)
                continue;
            var top = At(v, o.At.X, o.At.Y + (bMin.Y * o.K) - 10 + (MathF.Sin(t * 3) * 1.5f), 1);
            top.Circle(0, 0, 9.5f, Vg.Col(255, 253, 245, 235), Vg.Col(120, 95, 70), 1.3f);
            var sack = top;
            sack.Scale *= 0.7f;
            GardenPainter.Sack(sack, Vg.Col(120, 95, 70));
            top.Text(6, -14, ready.ToString(), Vg.Col(255, 225, 110), 13);
        }
    }

    private static void CompostTooltip(GardenSim garden)
    {
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(300 * ImGuiHelpers.GlobalScale);
        var bin = garden.CompostBin;
        ImGui.TextUnformatted(Loc.T("garden.compost_title"));
        if (bin is { } b)
        {
            ImGui.TextUnformatted(Loc.T("garden.compost_ready", garden.Data.CompostReady, b.Cap));
            if (garden.Data.CompostReady < b.Cap)
                ImGui.TextDisabled(Loc.T("garden.compost_next", GardenTime(garden.CompostLeft)));
            else
                ImGui.TextColored(UiKit.Bad, Loc.T("garden.compost_full"));
        }

        ImGui.TextDisabled(Loc.T(garden.Data.CompostReady > 0 ? "garden.compost_click" : "garden.compost_wait"));
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    /// <summary>Recuadros de los adornos que se pueden mover y el arrastre (como en la casa).</summary>
    private void ArrangeOverlay(Vg v, List<Placed> objects, Vector2 mouse, bool inside, float width)
    {
        string? hover = null;
        foreach (var o in objects)
        {
            var (bMin, bMax) = Bounds(o);
            if (inside && mouse.X >= o.At.X + (bMin.X * o.K) && mouse.X <= o.At.X + (bMax.X * o.K) && mouse.Y >= o.At.Y + (bMin.Y * o.K) && mouse.Y <= o.At.Y + (bMax.Y * o.K))
                hover = o.Id;
        }

        foreach (var o in objects)
        {
            var (bMin, bMax) = Bounds(o);
            var active = o.Id == dragId || (dragId == null && o.Id == hover);
            v.Dl.AddRect(v.P(o.At + (bMin * o.K)), v.P(o.At + (bMax * o.K)), active ? Vg.Col(255, 210, 80) : Vg.Col(255, 255, 255, 110), 4, ImDrawFlags.None, active ? 2.5f : 1.2f);
        }

        var garden = plugin.Service.Sim.Garden;
        if (hover != null && dragId == null)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            var name = hover.StartsWith("orchard", StringComparison.Ordinal) ? Loc.T("orchard.slot", int.Parse(hover[7..]) + 1) : hover == PicnicKey ? Loc.T("rest.name_picnic") : hover.StartsWith("hive", StringComparison.Ordinal) ? Loc.T("hive.name", int.Parse(hover[4..]) + 1) : Loc.T("item." + hover);
            UiKit.WrapTip(name + "\n" + Loc.T("decor.item_tip"));
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                dragId = hover;
                dragGrab = mouse - objects.First(o => o.Id == hover).At;
            }
            else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            {
                garden.ResetPlace(hover);
            }
        }

        if (dragId == null)
            return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            dragId = null;
            plugin.Service.Sim.Touch();
            return;
        }

        var spot = mouse - dragGrab;
        garden.Move(dragId, FromX(spot.X, width), spot.Y / 330f);

        // Al llegar a un borde, la vista se corre con el adorno.
        var edge = mouse.X - cam;
        if (mouse.X > -5000 && (edge < 34 || edge > width - 34))
            look = Math.Clamp(cam + (edge < 34 ? -60 : 60), -Side, Side);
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
            {
                GardenPainter.Plant(At(v, c.X, c.Y + (h * 0.05f), k), crop, p, GardenSim.Stage(p, crop), t);
                if (p.Pests > 0 && !p.Dead)
                    GardenPainter.Pests(At(v, c.X, c.Y + (h * 0.05f), k), crop, GardenSim.Stage(p, crop), p.Pests, t + i);
            }
        }
    }

    private void DrawStatus(Vg v, GardenSim garden, float width, float t)
    {
        for (var i = 0; i < garden.OpenPlots; i++)
        {
            var p = garden.Data.Plots[i];
            if (GardenCatalog.Get(p.Crop) is not { } crop)
                continue;
            var kind = p.Dead ? "dead" : p.Sick ? "sick" : p.Pests > 0 ? "pests" : GardenSim.IsRipe(p, crop) ? "ripe" : garden.Thirsty(p) ? "water" : null;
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

    private void UpdateMoogle(float dt, float width, PetSim sim, Vector2 keys)
    {
        var anim = plugin.Service.Animator;
        var pet = sim.Pet;
        var canMove = pet.Created && pet.Stage != Stage.Egg && !pet.Sleeping;
        if (!canMove)
        {
            jobs.Clear();
            job = null;
            working = false;
            walkTo = null;
        }

        // Si la ventana ha cambiado de ancho, que no se quede dentro de una parcela ni fuera del prado.
        if (!Free(new Vector2(mx, my), width))
            (mx, my) = (Nearest(new Vector2(mx, my), width).X, Nearest(new Vector2(mx, my), width).Y);

        if (job == null && jobs.Count > 0)
        {
            job = jobs.Dequeue();
            working = false;
            jobTime = 0;
        }

        strolled -= dt;
        var was = new Vector2(mx, my);
        if (job is { } j)
        {
            walkTo = null;
            target = PlotRect(j.Plot, width).Center.X;
            // Para regar se pone al lado, con la regadera encima de la parcela.
            if (j.Kind == GardenEventKind.Watered)
                target += CanReach + CanHand(plugin.Service.Look(), MoogleSize(pet.Stage));
            if (!working && StepTo(new Vector2(target, FeetY), 150, dt, width))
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
        else if (canMove && keys != Vector2.Zero)
        {
            StepKeys(keys, dt, width);
        }
        else if (canMove && walkTo is { } goal)
        {
            idle = RestAfterWalk;
            if (StepTo(goal, 140, dt, width, rush: true))
                walkTo = null;
        }
        else if (canMove)
        {
            idle -= dt;
            if (idle <= 0)
            {
                // A su aire: por el camino, delante de las parcelas; si está en un prado, por allí cerca.
                idle = 6 + ((float)rng.NextDouble() * 8);
                stroll = mx > 0 && mx < width
                    ? new Vector2(rng.Next(3) == 0 ? width * 0.5f : PlotRect(rng.Next(Math.Max(1, sim.Garden.OpenPlots)), width).Center.X, FeetY)
                    : Nearest(new Vector2(mx + rng.Next(-90, 90), 214 + rng.Next(92)), width);
            }

            if (stroll is { } there && StepTo(there, 55, dt, width))
                stroll = null;
        }

        if (keys != Vector2.Zero || walkTo != null || job != null)
            stroll = null;
        if (!canMove || (keys == Vector2.Zero && walkTo == null && stroll == null && (job == null || working)))
            stride.Push(Vector2.Zero, 0, dt);
        gait.Size = MogPainter.SizeOf(pet.Stage);
        gait.Update(dt, dt > 0 ? (new Vector2(mx, my) - was) / dt : Vector2.Zero);

        anim.AllowWander = false;
        anim.ExternalWalk = 0;
        anim.Hold = job != null || strolled > 0;
    }

    /// <summary>Adónde va cuando pasea a su aire.</summary>
    private Vector2? stroll;

    /// <summary>A qué distancia del cuerpo lleva la regadera (según su tamaño y su cuerpo) y cuánto sobresale el chorro.</summary>
    private static float CanHand(MogLook look, float size)
        => -MogPainter.HandsOf(look, MogPose.Neutral with { ArmL = WaterArm }).Left.X - (2 * CanSize(size));

    private static float CanSize(float size) => 0.95f * Math.Max(0.78f, size);

    private const float WaterArm = 15;
    private const float CanReach = 26;

    /// <summary>Boca de la regadera del moogle en este momento (en unidades de la escena), donde se dibujó la última vez.</summary>
    private Vector2? canRose;

    private static float MoogleSize(Stage stage) => stage switch
    {
        Stage.Baby => 0.62f,
        Stage.Child => 0.76f,
        Stage.Teen => 0.88f,
        _ => 1f,
    };

    /// <summary>Una gota que sale de la boca de la regadera y cae en la parcela.</summary>
    private void WaterDrop(Vector2 rose, int plot, float width)
    {
        const float fall = 0.42f;
        var (c, w, _, _) = PlotRect(plot, width);
        var land = new Vector2(c.X + (w * 0.3f * ((float)(rng.NextDouble() * 2) - 1)), c.Y);
        var speed = (land - rose) / fall;
        speed.Y -= 130 * fall;
        pops.Add(new Pop(PopKind.Drop, rose, speed, fall + 0.25f) { Floor = c.Y });
    }

    private void StartWork(GardenEvent j, float width)
    {
        canRose = null;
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
        spawn = j.Kind == GardenEventKind.Watered ? 0.03f : 0.07f;
        var (c, w, _, _) = PlotRect(j.Plot, width);
        switch (j.Kind)
        {
            case GardenEventKind.Watered:
                if (canRose is { } rose && jobTime < Duration(j.Kind) - 0.2f)
                    WaterDrop(rose, j.Plot, width);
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
        var vg = new Vg(v.Dl, v.P(mx, my), s * 1f);
        var pose = !working && !pestOn && strolled > 0 ? gait.Pose(MogAnimator.Gaze(MogAnimator.Standing(t, pet, false), face * 0.8f), pet) : anim.Pose;
        var size = MoogleSize(pet.Stage);
        var height = MogPainter.HeightOf(pet.Stage);
        var k = working ? Math.Clamp(jobTime / Duration(job!.Value.Kind), 0, 1) : 0;

        if (working && job is { } j)
        {
            pose.LookX = 0;
            switch (j.Kind)
            {
                case GardenEventKind.Watered:
                    pose.ArmL = WaterArm;
                    pose.Tilt = -0.06f;
                    pose.LookX = -1;
                    pose.Eyes = Eyes.Happy;
                    // Las de atrás las riega volando un poco, para echar el agua por encima.
                    if (PlotRect(j.Plot, width).Center.Y < FeetY)
                        pose.Jump = 44 * Math.Min(1, Math.Min(k, 1 - k) * 6) / Math.Max(0.6f, size);
                    break;
                case GardenEventKind.Planted or GardenEventKind.Cleared or GardenEventKind.Fertilized:
                    pose.Tilt = MathF.Abs(MathF.Sin(t * 7)) * 0.16f;
                    pose.ArmR = 3 + (MathF.Sin(t * 7) * 4);
                    pose.ArmL = 1;
                    break;
                case GardenEventKind.Harvested:
                    pose.ArmL = pose.ArmR = -1;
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

        if (pestOn)
        {
            pose.ArmR = hammerT > 0 ? 6 : 20;
            pose.Eyes = hammerT > 0 ? Eyes.Wide : Eyes.Open;
            pose.Mouth = Mouth.Open;
        }

        var look = service.Look() with { Busy = working || pestOn || anim.HandsFull };
        MogPainter.Draw(vg, look, pose, t);
        anim.DrawEffects(vg, pet, look);

        var hands = MogPainter.HandsAt(look, pose);
        if (pestOn)
        {
            // El mazo, cogido por el mango: en alto y, al golpear, hacia delante.
            var swing = hammerT > 0 ? 1.3f : 0.25f;
            var hammer = vg.At(hands.Right, 0, 0.95f * Math.Max(0.8f, size));
            hammer.Origin = hammer.P(18 * MathF.Sin(swing), -18 * MathF.Cos(swing));
            GardenPainter.Hammer(hammer, swing);
            TacklePainter.Fist(vg, look, hands.Right, hands.R, t);
            return;
        }

        if (!working || job is not { } w)
            return;
        var toolSize = Math.Max(0.78f, size);
        var tool = vg.At(hands.Right, 0, toolSize);
        switch (w.Kind)
        {
            case GardenEventKind.Watered:
            {
                // La regadera, cogida por el asa.
                var tilt = -0.45f + (MathF.Sin(t * 4) * 0.05f);
                var can = vg.At(hands.Left + (new Vector2(2, 12.6f) * CanSize(size)), 0, CanSize(size));
                GardenPainter.WateringCan(can, tilt);
                canRose = (can.P(GardenPainter.CanRose(tilt)) - v.Origin) / v.Scale;
                TacklePainter.Fist(vg, look, hands.Left, hands.R, t);
                return;
            }

            case GardenEventKind.Planted:
                GardenPainter.Sack(tool.At(new Vector2(0, 8)), Vg.Col(222, 190, 132));
                break;
            case GardenEventKind.Fertilized:
                GardenPainter.Sack(tool.At(new Vector2(0, 8)), Vg.Col(150, 112, 80));
                break;
            case GardenEventKind.Cleared:
                GardenPainter.Shovel(tool, -0.4f + (MathF.Sin(t * 7) * 0.4f));
                break;
            case GardenEventKind.Cured:
                GardenPainter.Bottle(tool.At(new Vector2(0, 7)));
                break;
            case GardenEventKind.Harvested:
                // La cesta, cogida entre las dos manos.
                GardenPainter.Basket(vg.At(((hands.Left + hands.Right) / 2) + new Vector2(0, 7 * size), pose.Tilt, 1.7f * size));
                TacklePainter.Fist(vg, look, hands.Left + new Vector2(5 * size, 3 * size), hands.R, t);
                TacklePainter.Fist(vg, look, hands.Right + new Vector2(-5 * size, 3 * size), hands.R, t);
                return;
        }

        TacklePainter.Fist(vg, look, hands.Right, hands.R, t);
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
                        v.Ellipse(p.Pos.X, p.Pos.Y, 1.8f, 3f, Vg.Col(125, 200, 255, (int)(245 * Math.Min(1, a * 2))), Vg.Col(60, 130, 215, (int)(200 * Math.Min(1, a * 2))), 0.6f);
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
            var n = (int)((width + Side) / 22) + 1;
            for (var i = -(int)(Side / 22) - 1; i <= n; i++)
            {
                var x = i * 22f;
                var y = 140 + (MathF.Sin(i * 1.3f) * 2);
                if (!v.Sees(x - 11, y, 24))
                    continue;
                if (i >= -(int)(Side / 22))
                    v.Curve(x - 22, 140 + (MathF.Sin((i - 1) * 1.3f) * 2), x - 11, 146, x, y, Vg.Col(66, 82, 74), 1.2f);
                var col = Vg.Hsv((i + 60) * 0.13f % 1, 0.52f, 1);
                GardenPainter.Bulb(v, x, y - 0.6f, col, t);
                ScenePainter.AddLight(v.P(x, y + 3), 2 * v.Scale, col);
            }

            return;
        }

        if (back)
            return;
        foreach (var (x, flip) in new[] { (width * 0.16f, false), (width * 0.84f, true), (-Side * 0.52f, false), (width + (Side * 0.52f), true) })
        {
            if (!v.Sees(x, LampY - 40, 60))
                continue;
            var lamp = At(v, x, LampY, 0.88f);
            if (flip)
                lamp.Stretch = new Vector2(-1, 1);
            GardenPainter.Object(lamp, id, t);
        }
    }


    /// <summary>Aviso de que lo que se ve es una prueba, no lo que tienes puesto.</summary>
    /// <summary>La escena se está viendo en grande (lo guarda la ventana, que es la que cambia de tamaño).</summary>
    public bool Big { get; set; }

    /// <summary>Enseña el botón de salir al pueblo, y por qué no se puede ahora (nulo: se puede).</summary>
    public bool ShowTown { get; set; }

    public string? TownBlocked { get; set; }

    /// <summary>Se ha pulsado el botón de salir al pueblo en el último dibujo.</summary>
    public bool TownClicked { get; private set; }

    /// <summary>Se ha pulsado el botón de agrandar o de volver al tamaño normal en el último dibujo.</summary>
    public bool BigClicked { get; private set; }

    private string BigLabel => Loc.T(Big ? "garden.small" : "garden.big");

    private static bool Over((Vector2 Min, Vector2 Max) r)
    {
        var m = ImGui.GetMousePos();
        return m.X >= r.Min.X && m.Y >= r.Min.Y && m.X <= r.Max.X && m.Y <= r.Max.Y;
    }

    private static float BigIconWidth(string glyph)
    {
        using (Dalamud.Interface.Utility.Raii.ImRaii.PushFont(Dalamud.Interface.UiBuilder.IconFont))
            return ImGui.CalcTextSize(glyph).X;
    }

    private string BigGlyph => Dalamud.Interface.FontAwesomeExtensions.ToIconString(Big ? Dalamud.Interface.FontAwesomeIcon.CompressArrowsAlt : Dalamud.Interface.FontAwesomeIcon.ExpandArrowsAlt);

    /// <summary>Botón de agrandar, arriba a la derecha. Si el texto no cabe al lado del letrero del nivel, se queda en el icono (el texto sale al pasar el ratón).</summary>
    private (Vector2 Min, Vector2 Max) BigButtonRect(Vector2 min, Vector2 max, GardenSim garden, bool raining)
    {
        var gs = ImGuiHelpers.GlobalScale;
        var icon = BigIconWidth(BigGlyph) + (14 * gs);
        var full = icon + (6 * gs) + ImGui.CalcTextSize(BigLabel).X;
        var badge = ImGui.CalcTextSize(BadgeText(garden, raining)).X + (24 * gs);
        var w = badge + full + (8 * gs) <= max.X - min.X ? full : icon;
        var a = new Vector2(max.X - w - (7 * gs), min.Y + (6 * gs));
        return (a, a + new Vector2(w, ImGui.GetTextLineHeight() + (8 * gs)));
    }

    private void DrawBigButton(ImDrawListPtr dl, (Vector2 Min, Vector2 Max) r, bool over)
    {
        var gs = ImGuiHelpers.GlobalScale;
        UiKit.Plate(dl, r.Min, r.Max, over ? UiKit.ChosenColor : UiKit.BeamColor, 41, over ? UiKit.ChosenEdge : Vg.Col(255, 210, 80, 210), 1.5f, 7, 0.6f);
        var col = over ? UiKit.ChosenText : Vg.Col(255, 236, 190);
        var glyph = BigGlyph;
        var iconW = BigIconWidth(glyph);
        var y = r.Min.Y + (4 * gs);
        using (Dalamud.Interface.Utility.Raii.ImRaii.PushFont(Dalamud.Interface.UiBuilder.IconFont))
            dl.AddText(new Vector2(r.Min.X + (7 * gs), y), col, glyph);
        if (r.Max.X - r.Min.X > iconW + (15 * gs))
            dl.AddText(new Vector2(r.Min.X + iconW + (13 * gs), y), col, BigLabel);
        if (!over)
            return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        UiKit.WrapTip(Loc.T(Big ? "garden.small_tip" : "garden.big_tip"));
    }

    private static void DrawPreviewBadge(ImDrawListPtr dl, Vector2 min, Vector2 max, float top, string id)
    {
        var gs = ImGuiHelpers.GlobalScale;
        var pad = new Vector2(8, 4) * gs;
        var w = max.X - min.X;
        var lines = UiKit.WrapToWidth(Loc.T("garden.preview_banner", Loc.T("item." + id)), w - (pad.X * 2) - (12 * gs));
        var lh = ImGui.GetTextLineHeight();
        var ts = new Vector2(lines.Max(l => ImGui.CalcTextSize(l).X), lines.Count * lh);
        // A la derecha, debajo del botón de agrandar (y del letrero del nivel, que está a su altura).
        var y = top + (6 * gs);
        var pos = new Vector2(max.X - ts.X - (pad.X * 2) - (6 * gs), y);
        dl.AddRectFilled(pos, pos + ts + (pad * 2), Vg.Col(40, 30, 60, 210), 6);
        dl.AddRect(pos, pos + ts + (pad * 2), Vg.Col(255, 210, 80), 6, ImDrawFlags.None, 1.5f);
        for (var i = 0; i < lines.Count; i++)
            dl.AddText(pos + pad + new Vector2(0, i * lh), Vg.Col(255, 225, 140), lines[i]);
    }
    /// <summary>Cartel abajo: el moogle no está porque duerme en casa.</summary>
    private static void DrawAsleepBadge(ImDrawListPtr dl, Vector2 min, Vector2 max, string name)
    {
        var lines = UiKit.WrapToWidth(Loc.T("garden.asleep_home", name), max.X - min.X - 40);
        var lh = ImGui.GetTextLineHeight();
        var w = lines.Max(l => ImGui.CalcTextSize(l).X);
        var pos = new Vector2((min.X + max.X - w) / 2, max.Y - 10 - (lines.Count * lh));
        dl.AddRectFilled(pos - new Vector2(10, 4), pos + new Vector2(w + 10, (lines.Count * lh) + 4), Vg.Col(30, 30, 55, 205), 7);
        for (var i = 0; i < lines.Count; i++)
            dl.AddText(pos + new Vector2((w - ImGui.CalcTextSize(lines[i]).X) / 2, i * lh), Vg.Col(200, 210, 255), lines[i]);
    }

    private static string BadgeText(GardenSim garden, bool raining) => Loc.T("garden.level", garden.Level) + (raining ? "  ·  " + Loc.T("garden.raining") : string.Empty);

    private static void DrawBadge(ImDrawListPtr dl, Vector2 min, GardenSim garden, bool raining)
    {
        var text = BadgeText(garden, raining);
        var size = ImGui.CalcTextSize(text);
        var pos = min + new Vector2(8, 8);
        dl.AddRectFilled(pos - new Vector2(6, 3), pos + size + new Vector2(6, 3), Vg.Col(30, 30, 40, 170), 6);
        dl.AddText(pos, raining ? Vg.Col(170, 210, 255) : Vg.Col(170, 240, 150), text);
    }

    public static void PlotTooltip(GardenSim garden, int index)
    {
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(300 * ImGuiHelpers.GlobalScale);
        PlotTooltipBody(garden, index);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    private static void PlotTooltipBody(GardenSim garden, int index)
    {
        if (index >= garden.OpenPlots)
        {
            ImGui.TextUnformatted(Loc.T("garden.plot_locked", GardenCatalog.LevelForPlot(index)));
            return;
        }

        var p = garden.Data.Plots[index];
        if (GardenCatalog.Get(p.Crop) is not { } crop)
        {
            ImGui.TextUnformatted(Loc.T("garden.plot_empty"));
            ImGui.TextDisabled(Loc.T("garden.click_plant"));
            EnergyCost(garden.PlantEnergy);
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
            if (p.Pests > 0)
            {
                ImGui.TextColored(UiKit.Bad, Loc.T("garden.pests", p.Pests));
                ImGui.TextDisabled(Loc.T("garden.pests_hint"));
            }

            if (p.ButlerSaved)
                ImGui.TextColored(new Vector4(0.6f, 0.8f, 1f, 1f), Loc.T("butler.saved_tip"));
            if (FertilizerCatalog.On(p) is { } feed)
                ImGui.TextColored(UiKit.Good, Loc.T("garden.fertilized", Loc.T(feed.NameKey)));
            else if (!ripe)
            {
                ImGui.TextDisabled(Loc.T("garden.not_fertilized", garden.FertilizerTotal));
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
