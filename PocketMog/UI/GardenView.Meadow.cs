using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// El huerto a lo ancho: un prado a cada lado de las parcelas, la vista que sigue al moogle, el paseo con el ratón
/// o las flechas (como en el pueblo) y las colmenas.
/// </summary>
public sealed partial class GardenView
{
    /// <summary>Lo que mide el prado de cada lado (unidades de la escena).</summary>
    public const float Side = GardenSim.MeadowWidth;

    /// <summary>Lo que se ha corrido la vista desde las parcelas: negativo a la izquierda, positivo a la derecha.</summary>
    private float cam;

    /// <summary>Altura a la que pisa el moogle.</summary>
    private float my = FeetY;

    /// <summary>Hacia dónde está puesta la vista a mano (nulo: sigue al moogle).</summary>
    private float? look;
    private float lookUntil;

    /// <summary>Adónde va porque se lo ha dicho el jugador.</summary>
    private Vector2? walkTo;
    private readonly List<Vector2> way = new();
    private Vector2 wayTo;
    private readonly Stride stride = new();
    private readonly Gait gait = new();
    private float face = 1;
    private float strolled;
    private bool steering;
    private float pressedFor;
    private Vector2? marker;
    private float markerAt;

    /// <summary>Colmena pulsada en el último dibujo (-1 ninguna).</summary>
    public int HiveClicked { get; private set; } = -1;

    private int HiveHovered { get; set; } = -1;

    /// <summary>Han pulsado la cesta del pícnic.</summary>
    public bool PicnicClicked { get; private set; }

    private bool PicnicHovered { get; set; }

    /// <summary>Con qué nombre se guarda el sitio del rincón del pícnic.</summary>
    private const string PicnicKey = "picnic";

    /// <summary>En medio del prado de la derecha, entre los dos árboles.</summary>
    private static readonly Vector2 PicnicSpot = new(1.5f, 288);

    /// <summary>Lo que da el pícnic y si se puede hacer ahora.</summary>
    internal static string PicnicTip(TownSim town) => Loc.T("rest.name_picnic") + "\n" + (town.PicnicDone ? Loc.T("rest.picnic_done") : Loc.T("rest.picnic_about", RestCatalog.PicnicEnergy));

    /// <summary>De la fracción guardada a la escena: de 0 a 1 el centro, por debajo y por encima los prados.</summary>
    private static float ToX(float f, float width) => f < 0 ? f * Side : f > 1 ? width + ((f - 1) * Side) : f * width;

    private static float FromX(float x, float width) => x < 0 ? x / Side : x > width ? 1 + ((x - width) / Side) : x / Math.Max(1, width);

    /// <summary>Se puede pisar: todo el prado menos las dos filas de parcelas.</summary>
    private static bool Free(Vector2 p, float width)
    {
        if (p.X < 28 - Side || p.X > width + Side - 28 || p.Y < 178 || p.Y > 322)
            return false;
        if (p.Y < 212 && p.X > (width * 0.25f) - 8 && p.X < (width * 0.75f) + 8)
            return false;
        return p.Y < 262 || p.Y > 297 || p.X < (width * 0.2f) - 8 || p.X > (width * 0.8f) + 8;
    }

    private static Vector2 Nearest(Vector2 p, float width)
    {
        p = new Vector2(Math.Clamp(p.X, 30 - Side, width + Side - 30), Math.Clamp(p.Y, 180, 320));
        if (Free(p, width))
            return p;
        var (best, least) = (new Vector2(p.X, FeetY), MathF.Abs(p.Y - FeetY));
        foreach (var y in new[] { 214f, 260f, 299f })
        {
            if (Free(new Vector2(p.X, y), width) && MathF.Abs(p.Y - y) < least)
                (best, least) = (new Vector2(p.X, y), MathF.Abs(p.Y - y));
        }

        return best;
    }

    /// <summary>La vista enseña ese sitio un rato (fracción guardada de un adorno).</summary>
    public void ShowSpot(float fraction)
    {
        look = fraction < 0 ? -Side : fraction > 1 ? Side : 0;
        lookUntil = last + 5;
    }

    /// <summary>
    /// Corre la vista: centrada en las parcelas mientras el moogle anda por ellas y hacia el prado en cuanto se acerca a un lado.
    /// </summary>
    private void MoveView(float dt, float width, bool here)
    {
        if (Arranging)
        {
            // Al terminar de colocar, la vista vuelve sola con el moogle.
            look ??= cam;
            lookUntil = last + 1;
        }
        else if (look != null && lookUntil > 0 && last > lookUntil)
            look = null;
        var margin = width * 0.17f;
        var want = look ?? (!here || GameActive ? 0 : mx < margin ? (mx - margin) * 1.7f : mx > width - margin ? (mx - width + margin) * 1.7f : 0);
        want = Math.Clamp(want, -Side, Side);
        cam += (want - cam) * (1 - MathF.Exp(-dt * (GameActive ? 9 : 4)));
        if (MathF.Abs(want - cam) < 0.1f)
            cam = want;
    }

    /// <summary>El prado en el que está la vista: -1 izquierda, 0 parcelas, 1 derecha.</summary>
    private int Zone => cam < -Side * 0.45f ? -1 : cam > Side * 0.45f ? 1 : 0;

    private static (Vector2 Min, Vector2 Max) ArrowRect(Vector2 min, Vector2 size, int side)
    {
        var s = ImGuiHelpers.GlobalScale;
        var half = new Vector2(12, 21) * s;
        var c = new Vector2(side < 0 ? min.X + half.X + (5 * s) : min.X + size.X - half.X - (5 * s), min.Y + Math.Clamp(size.Y * 0.43f, Math.Min(90 * s, size.Y - (27 * s)), Math.Max(90 * s, size.Y - (27 * s))));
        return (c - half, c + half);
    }

    /// <summary>Flecha del borde que lleva al prado de ese lado (o de vuelta a las parcelas).</summary>
    private void DrawArrow(ImDrawListPtr dl, Vector2 min, Vector2 size, int side, bool over)
    {
        var s = ImGuiHelpers.GlobalScale;
        var r = ArrowRect(min, size, side);
        UiKit.Plate(dl, r.Min, r.Max, over ? UiKit.ChosenColor : UiKit.BeamColor, (uint)(53 + side), over ? UiKit.ChosenEdge : Vg.Col(255, 210, 80, 200), 1.5f, 7, 0.6f);
        var c = (r.Min + r.Max) / 2;
        var push = MathF.Sin(last * 3) * 1.2f * s * side;
        UiKit.RichIcon(dl, side < 0 ? FontAwesomeIcon.ChevronLeft : FontAwesomeIcon.ChevronRight, c + new Vector2(push, 0), 15 * s, over ? UiKit.ChosenText : Vg.Col(255, 236, 190));
        if (!over)
            return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        UiKit.WrapTip(Loc.T(Zone != 0 ? "garden.walk_back" : side < 0 ? "garden.walk_left" : "garden.walk_right") + "\n\n" + Loc.T("garden.walk_tip"));
    }

    /// <summary>Pulsar la flecha: el moogle va andando; si no puede (o se están moviendo adornos), va solo la vista.</summary>
    private void TakeArrow(int side, float width, bool canWalk)
    {
        var zone = Math.Clamp(Zone + side, -1, 1);
        if (!canWalk || Arranging)
        {
            look = zone * Side;
            lookUntil = Arranging ? 0 : last + 20;
            return;
        }

        Walk(new Vector2(zone < 0 ? -Side * 0.5f : zone > 0 ? width + (Side * 0.5f) : width * 0.5f, FeetY), width);
    }

    /// <summary>Manda al moogle a ese sitio (o al más cercano que se pueda pisar).</summary>
    private void Walk(Vector2 p, float width)
    {
        walkTo = Nearest(p, width);
        look = null;
        (marker, markerAt) = (walkTo, last);
    }

    /// <summary>Lo que hay que esperar, tras pasearlo a mano, para que vuelva a andar a su aire.</summary>
    private const float RestAfterWalk = 40;

    /// <summary>
    /// Anda hacia <paramref name="goal"/> rodeando las parcelas. Devuelve si ya ha llegado.
    /// </summary>
    private bool StepTo(Vector2 goal, float pace, float dt, float width, bool rush = false)
    {
        var me = new Vector2(mx, my);
        if (Vector2.Distance(me, goal) < 2)
        {
            (mx, my) = (goal.X, goal.Y);
            way.Clear();
            stride.Stop();
            return true;
        }

        bool Can(Vector2 p) => Free(p, width);
        if (way.Count == 0 || Vector2.Distance(wayTo, goal) > 4)
        {
            wayTo = goal;
            way.Clear();
            way.AddRange(PathFinder.Find(me, goal, Can, 14));
            if (way.Count == 0)
                way.Add(goal);
        }

        while (way.Count > 1 && (Vector2.Distance(me, way[0]) < 4 || PathFinder.Straight(me, way[1], Can)))
            way.RemoveAt(0);
        var d = way[0] - me;
        var len = d.Length();
        if (len < 0.01f)
        {
            way.RemoveAt(0);
            return false;
        }

        var left = way.Count > 1 ? len + Vector2.Distance(way[0], goal) : len;
        var push = stride.Push(d, way.Count > 1 ? 1 : Math.Clamp(len / 22, 0.4f, 1), dt, len < 40 ? 30 : 16, rush && (left > 150 || (stride.Run > 0 && left > 60)));
        var go = MathF.Min(len, pace * (1 + (0.6f * stride.Run)) * push.Length() * dt);
        me += d / len * go;
        (mx, my) = (me.X, me.Y);
        if (MathF.Abs(d.X) > 3)
            face = MathF.Sign(d.X);
        strolled = 0.12f;
        return false;
    }

    /// <summary>Un paso con las flechas: si se topa con las parcelas, resbala por el borde.</summary>
    private void StepKeys(Vector2 keys, float dt, float width)
    {
        walkTo = null;
        marker = null;
        look = null;
        way.Clear();
        var push = stride.Push(keys, 1, dt, 18, stride.Going > 0.8f);
        var go = push * 140 * (1 + (0.6f * stride.Run)) * dt;
        var me = new Vector2(mx, my);
        foreach (var step in new[] { go, new Vector2(go.X, 0), new Vector2(0, go.Y) })
        {
            if (step == Vector2.Zero || !Free(me + step, width))
                continue;
            (mx, my) = (mx + step.X, my + step.Y);
            strolled = 0.12f;
            break;
        }

        if (MathF.Abs(keys.X) > 0.2f)
            face = MathF.Sign(keys.X);
        idle = RestAfterWalk;
    }

    private void DrawMarker(Vg v)
    {
        if (marker is not { } m)
            return;
        var k = Math.Min(1, (last - markerAt) * 2.2f);
        v.Ellipse(m.X, m.Y, 4 + (k * 11), 1.8f + (k * 4.6f), 0, Vg.Col(255, 255, 255, (int)(235 * (1 - (k * 0.6f)))), 2);
        v.Ellipse(m.X, m.Y, 3, 1.4f, Vg.Col(255, 226, 130, (int)(230 * (1 - (k * 0.4f)))));
        if (walkTo == null && k >= 1)
            marker = null;
    }

    // ---------------- Los árboles y las colmenas ----------------

    /// <summary>Sitio de siempre de cada hueco de árbol: dos detrás de las parcelas y dos en cada prado (fracción guardada y altura).</summary>
    private static readonly Vector2[] TreeSpots = { new(0.3f, 178), new(0.7f, 178), new(-0.27f, 186), new(1.27f, 186), new(-0.73f, 184), new(1.73f, 184) };

    private static readonly Vector2[] HiveSpots = { new(-0.3f, 286), new(-0.52f, 296), new(-0.74f, 284) };

    private static Vector2 Spot(Dictionary<string, FurniturePos> moved, string key, Vector2 usual, float width, out bool own)
    {
        own = moved.TryGetValue(key, out var m);
        return own ? new Vector2(ToX(m!.X, width), m.Y * 330f) : new Vector2(ToX(usual.X, width), usual.Y);
    }

    /// <summary>Más al fondo, un poco más pequeño.</summary>
    private static float DepthOf(float y) => 0.78f + (0.22f * Math.Clamp((y - 196) / 130f, 0, 1));

    private void AddLiving(List<Placed> objects, GardenSim garden, float width)
    {
        var moved = garden.Data.Moved;
        for (var i = 0; i < garden.OpenTrees; i++)
        {
            var key = "orchard" + i;
            var at = Spot(moved, key, TreeSpots[i], width, out _);
            objects.Add(new Placed(GardenSlot.Orchard, key, at, 0.9f + (0.15f * Math.Clamp((at.Y - 178) / 150f, 0, 1))));
        }

        for (var i = 0; i < Math.Min(garden.Hives.Count, HiveSpots.Length); i++)
        {
            var key = "hive" + i;
            var at = Spot(moved, key, HiveSpots[i], width, out _);
            objects.Add(new Placed(GardenSlot.Hive, key, at, DepthOf(at.Y) * 1.05f));
        }

        if (plugin.Service.Sim.IsEgg)
            return;
        var corner = Spot(moved, PicnicKey, PicnicSpot, width, out _);
        objects.Add(new Placed(GardenSlot.Picnic, PicnicKey, corner, DepthOf(corner.Y)));
    }

    /// <summary>Sobre cada colmena con miel: una burbuja con el tarro y cuántos hay.</summary>
    private void DrawHiveBadges(Vg v, List<Placed> objects, GardenSim garden, Vector2 mouse, bool canHover, float t)
    {
        HiveHovered = -1;
        PicnicHovered = false;
        foreach (var o in objects)
        {
            if (o.Slot == GardenSlot.Picnic)
            {
                var (pMin, pMax) = ObjectBounds(o.Slot);
                PicnicHovered = canHover && mouse.X >= o.At.X + (pMin.X * o.K) && mouse.X <= o.At.X + (pMax.X * o.K) && mouse.Y >= o.At.Y + (pMin.Y * o.K) && mouse.Y <= o.At.Y + (pMax.Y * o.K);
            }

            if (o.Slot != GardenSlot.Hive)
                continue;
            var slot = int.Parse(o.Id[4..]);
            var (bMin, bMax) = ObjectBounds(o.Slot);
            if (canHover && mouse.X >= o.At.X + (bMin.X * o.K) && mouse.X <= o.At.X + (bMax.X * o.K) && mouse.Y >= o.At.Y + (bMin.Y * o.K) && mouse.Y <= o.At.Y + (bMax.Y * o.K))
                HiveHovered = slot;
            if (garden.Hives[slot].Ready <= 0)
                continue;
            var b = At(v, o.At.X, o.At.Y + (bMin.Y * o.K) - 9 + (MathF.Sin((t * 3) + slot) * 1.5f), 1);
            b.Circle(0, 0, 10, Vg.Col(255, 253, 245, 235), Vg.Col(120, 95, 70), 1.3f);
            GardenPainter.Produce(b.At(new Vector2(0, 0.6f), 0, 0.46f), HiveCatalog.Honey, t);
            b.Text(7, -15, garden.Hives[slot].Ready.ToString(), Vg.Col(255, 225, 110), 13);
        }
    }

    private static void HiveTooltip(GardenSim garden, int slot)
    {
        var hive = garden.Hives[slot];
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(300 * ImGuiHelpers.GlobalScale);
        ImGui.TextUnformatted(Loc.T("hive.name", slot + 1));
        ImGui.TextUnformatted(Loc.T("hive.ready", hive.Ready, HiveCatalog.Cap));
        if (hive.Ready >= HiveCatalog.Cap)
            ImGui.TextColored(UiKit.Bad, Loc.T("hive.full"));
        else
            ImGui.TextDisabled(Loc.T("hive.next", GardenTime(garden.HoneyLeft(slot))));
        ImGui.TextDisabled(Loc.T(hive.Ready > 0 ? "hive.click_collect" : "hive.click_open"));
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    /// <summary>Al coger la miel: tarritos que saltan de la colmena y chispas doradas.</summary>
    private void PopHoney(Vector2 at, int amount)
    {
        for (var i = 0; i < Math.Min(3, amount); i++)
            pops.Add(new Pop(PopKind.Crop, at + new Vector2(0, -34), new Vector2((i - 1) * 34, -110 - (i * 14)), 0.9f) { Crop = HiveCatalog.Honey });
        for (var i = 0; i < 7; i++)
            pops.Add(new Pop(PopKind.Sparkle, at + new Vector2(rng.Next(-20, 20), -rng.Next(10, 50)), new Vector2(rng.Next(-14, 14), -30), 1.1f) { Col = Vg.Col(255, 214, 96) });
        pops.Add(new Pop(PopKind.Text, at + new Vector2(0, -62), new Vector2(0, -20), 1.5f) { Text = $"+{amount}", Col = Vg.Col(255, 220, 110) });
    }

    private Vector2 lastHive;
}
