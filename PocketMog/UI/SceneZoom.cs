using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;

namespace PocketMog.UI;

public sealed unsafe class SceneZoom
{
    public const float MaxZoom = 3.5f;

    private float target = 1;
    private float shown = 1;
    private Vector2 topLeft;
    private Vector2 min;
    private Vector2 size;
    private int vtxStart;
    private bool active;

    public bool Zoomed => shown > 1.01f;

    public bool ShowControls { get; init; } = true;

    public bool Hovered => hoveredFrame >= ImGui.GetFrameCount() - 1;

    private int hoveredFrame = -10;

    public bool CanDrag { get; init; }

    public bool Dragging => armed && moved;

    private Vector2? held;
    private Vector2 grab;
    private Vector2 grabCenter;
    private bool armed;
    private bool moved;

    private const float ReturnAfter = 7;

    private float idle;

    private bool returning;

    private static bool dragKnown;

    private bool InUse()
    {
        var io = ImGui.GetIO();
        if (Hovered && io.MouseDelta != Vector2.Zero)
            return true;
        if (ImGui.IsPopupOpen(string.Empty, ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel))
            return true;
        return io.WantCaptureMouse && (io.MouseWheel != 0 || ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsMouseDown(ImGuiMouseButton.Right));
    }

    public void Follow()
    {
        returning |= held != null;
        held = null;
        armed = moved = false;
    }

    public bool Click(bool pressed, bool active, bool released, bool over, bool busy)
    {
        var mouse = ImGui.GetMousePos();
        if (pressed)
        {
            moved = false;
            armed = CanDrag && Zoomed && !over && !busy;
            if (!armed)
                return !over;
            grab = mouse;
            grabCenter = (topLeft + (size / shown / 2) - min) / size;
            return false;
        }

        if (!armed)
            return false;
        if (busy || !Zoomed)
        {
            armed = false;
            return false;
        }

        if (active)
        {
            if (!moved && Vector2.Distance(mouse, grab) < 5 * ImGuiHelpers.GlobalScale)
                return false;
            moved = dragKnown = true;
            returning = false;
            idle = 0;
            held = Inside(grabCenter - ((mouse - grab) / shown / size));
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            return false;
        }

        armed = false;
        return released && !moved;
    }

    private Vector2 Inside(Vector2 center) => Vector2.Clamp(center, new Vector2(0.5f / shown), new Vector2(1 - (0.5f / shown)));

    public void Begin(ImDrawListPtr dl, Vector2 sceneMin, Vector2 sceneSize, bool hovered)
    {
        if (topLeft != Vector2.Zero && size.X > 0 && size.Y > 0 && (min != sceneMin || size != sceneSize))
            topLeft = sceneMin + ((topLeft - min) / size * sceneSize);
        min = sceneMin;
        if (hovered)
            hoveredFrame = ImGui.GetFrameCount();
        size = sceneSize;
        if (hovered)
        {
            var wheel = ImGui.GetIO().MouseWheel;
            if (wheel != 0)
                target = Limit.Clamp(target * (wheel > 0 ? 1.2f : 1 / 1.2f), 1, MaxZoom);
        }

        if (target < 1.02f)
        {
            target = 1;
            held = null;
        }

        vtxStart = dl.VtxBuffer.Size;
        active = true;
    }

    public void End(ImDrawListPtr dl, Vector2 focus, float dt)
    {
        if (!active)
            return;
        active = false;
        shown += (target - shown) * Math.Clamp(dt * 10, 0, 1);
        if (MathF.Abs(shown - target) < 0.002f)
            shown = target;

        var view = size / shown;
        if (held != null)
        {
            idle = InUse() ? 0 : idle + dt;
            if (idle >= ReturnAfter)
                Follow();
        }

        if (held is { } center)
        {
            held = Inside(center);
            focus = min + (held.Value * size);
        }

        var wanted = Vector2.Clamp(focus - (view / 2), min, min + size - view);
        topLeft = shown <= 1.001f ? min : Vector2.Lerp(topLeft == Vector2.Zero || Dragging ? wanted : topLeft, wanted, Math.Clamp(dt * (returning ? 3 : 8), 0, 1));
        if (returning && Vector2.Distance(topLeft, wanted) < 3)
            returning = false;
        topLeft = Vector2.Clamp(topLeft, min, min + size - view);
        if (shown <= 1.001f)
            return;

        var buf = dl.VtxBuffer;
        ImDrawVert* v = buf.Data;
        for (var i = vtxStart; i < buf.Size; i++)
            v[i].Pos = min + ((v[i].Pos - topLeft) * shown);
    }

    public Vector2 ToScene(Vector2 screen) => Zoomed ? topLeft + ((screen - min) / shown) : screen;

    public Vector2 ToScreen(Vector2 scene) => Zoomed ? min + ((scene - topLeft) * shown) : scene;

    public float Factor => Zoomed ? shown : 1;

    private Vector2[] Buttons()
    {
        var s = ImGuiHelpers.GlobalScale;
        var r = 11 * s;
        var y = min.Y + size.Y - r - (8 * s);
        var x = min.X + size.X - r - (8 * s);
        return new[] { new Vector2(x, y), new Vector2(x - (r * 2.3f), y), new Vector2(x - (r * 4.6f), y), new Vector2(x - (r * 6.9f), y) };
    }

    private int ButtonCount => !Zoomed ? 2 : held == null ? 3 : 4;

    public bool OverControls(Vector2 mouse)
    {
        if (!ShowControls)
            return false;
        var r = 12 * ImGuiHelpers.GlobalScale;
        var b = Buttons();
        for (var i = 0; i < ButtonCount; i++)
        {
            if (Vector2.Distance(mouse, b[i]) <= r)
                return true;
        }

        return false;
    }

    public void DrawControls(ImDrawListPtr dl, bool hovered)
    {
        if (!ShowControls || !hovered && !Zoomed)
            return;
        var s = ImGuiHelpers.GlobalScale;
        var r = 11 * s;
        var mouse = ImGui.GetMousePos();
        var b = Buttons();
        var icons = new[] { FontAwesomeIcon.SearchPlus, FontAwesomeIcon.SearchMinus, FontAwesomeIcon.Expand, FontAwesomeIcon.Crosshairs };
        var tips = new[] { CanDrag ? "zoom.in_drag" : "zoom.in", "zoom.out", "zoom.reset", "zoom.follow" };
        var count = ButtonCount;
        if (CanDrag && Zoomed && !dragKnown && hovered)
            DragHint(dl, b[count - 1].X - r - (8 * s), b[0].Y);
        for (var i = 0; i < count; i++)
        {
            var over = hovered && Vector2.Distance(mouse, b[i]) <= r + s;
            dl.AddCircleFilled(b[i], r, over ? Vg.Col(255, 225, 140, 240) : Vg.Col(30, 25, 45, 200));
            dl.AddCircle(b[i], r, Vg.Col(255, 210, 80, 220), 0, 1.4f * s);
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                var text = icons[i].ToIconString();
                var ts = ImGui.CalcTextSize(text) * 0.8f;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.8f, b[i] - (ts / 2), over ? Vg.Col(40, 30, 60) : Vg.Col(255, 230, 160), text);
            }

            if (!over)
                continue;
            UiKit.WrapTip(Loc.T(tips[i]));
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                if (i == 3)
                {
                    Follow();
                    continue;
                }

                target = i switch
                {
                    0 => Math.Min(MaxZoom, target * 1.35f),
                    1 => Math.Max(1, target / 1.35f),
                    _ => 1,
                };
                if (target < 1.02f)
                    target = 1;
            }
        }
    }

    private void DragHint(ImDrawListPtr dl, float right, float y)
    {
        var s = ImGuiHelpers.GlobalScale;
        var text = Loc.T("zoom.drag");
        var ts = ImGui.CalcTextSize(text);
        var a = new Vector2(right - ts.X - (14 * s), y - (ts.Y / 2) - (3 * s));
        if (a.X < min.X + (6 * s))
            return;
        dl.AddRectFilled(a, new Vector2(right, y + (ts.Y / 2) + (3 * s)), Vg.Col(30, 25, 45, 200), 7 * s);
        dl.AddText(new Vector2(a.X + (7 * s), y - (ts.Y / 2)), Vg.Col(255, 230, 160), text);
    }
}
