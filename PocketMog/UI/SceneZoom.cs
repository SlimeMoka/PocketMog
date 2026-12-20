using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;

namespace PocketMog.UI;

/// <summary>
/// Zoom de una escena (habitación o huerto) que sigue al moogle.
/// La escena se dibuja normal y luego se amplían sus vértices, así vale para todo lo que se pinta en ella.
/// Rueda del ratón sobre la escena o los botones + / − de la esquina.
/// </summary>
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

    /// <summary>Botones + / − en la esquina (la ventana pequeña va solo con la rueda).</summary>
    public bool ShowControls { get; init; } = true;

    /// <summary>El ratón estaba sobre la escena (la ventana no debe desplazarse con la rueda).</summary>
    public bool Hovered => hoveredFrame >= ImGui.GetFrameCount() - 1;

    private int hoveredFrame = -10;

    /// <summary>Antes de dibujar la escena (justo después del InvisibleButton que la ocupa).</summary>
    public void Begin(ImDrawListPtr dl, Vector2 sceneMin, Vector2 sceneSize, bool hovered)
    {
        min = sceneMin;
        if (hovered)
            hoveredFrame = ImGui.GetFrameCount();
        size = sceneSize;
        if (hovered)
        {
            var wheel = ImGui.GetIO().MouseWheel;
            if (wheel != 0)
                target = Math.Clamp(target * (wheel > 0 ? 1.2f : 1 / 1.2f), 1, MaxZoom);
        }

        if (target < 1.02f)
            target = 1;
        vtxStart = dl.VtxBuffer.Size;
        active = true;
    }

    /// <summary>Después de dibujar: amplía todo lo dibujado desde <see cref="Begin"/> centrándolo en <paramref name="focus"/> (pantalla, sin zoom).</summary>
    public void End(ImDrawListPtr dl, Vector2 focus, float dt)
    {
        if (!active)
            return;
        active = false;
        shown += (target - shown) * Math.Clamp(dt * 10, 0, 1);
        if (MathF.Abs(shown - target) < 0.002f)
            shown = target;

        // Ventana visible (en coordenadas sin zoom), centrada en el moogle y sin salirse de la escena.
        var view = size / shown;
        var wanted = Vector2.Clamp(focus - (view / 2), min, min + size - view);
        topLeft = shown <= 1.001f ? min : Vector2.Lerp(topLeft == Vector2.Zero ? wanted : topLeft, wanted, Math.Clamp(dt * 8, 0, 1));
        topLeft = Vector2.Clamp(topLeft, min, min + size - view);
        if (shown <= 1.001f)
            return;

        var buf = dl.VtxBuffer;
        ImDrawVert* v = buf.Data;
        for (var i = vtxStart; i < buf.Size; i++)
            v[i].Pos = min + ((v[i].Pos - topLeft) * shown);
    }

    /// <summary>Punto de pantalla → punto de la escena sin zoom (para saber qué hay bajo el ratón).</summary>
    public Vector2 ToScene(Vector2 screen) => Zoomed ? topLeft + ((screen - min) / shown) : screen;

    /// <summary>Punto de la escena sin zoom → pantalla.</summary>
    public Vector2 ToScreen(Vector2 scene) => Zoomed ? min + ((scene - topLeft) * shown) : scene;

    public float Factor => Zoomed ? shown : 1;

    private Vector2[] Buttons()
    {
        var s = ImGuiHelpers.GlobalScale;
        var r = 11 * s;
        var y = min.Y + size.Y - r - (8 * s);
        var x = min.X + size.X - r - (8 * s);
        return new[] { new Vector2(x, y), new Vector2(x - (r * 2.3f), y), new Vector2(x - (r * 4.6f), y) };
    }

    /// <summary>El ratón está sobre los botones de zoom (la escena no debe tomar ese clic).</summary>
    public bool OverControls(Vector2 mouse)
    {
        if (!ShowControls)
            return false;
        var r = 12 * ImGuiHelpers.GlobalScale;
        var b = Buttons();
        for (var i = 0; i < (Zoomed ? 3 : 2); i++)
        {
            if (Vector2.Distance(mouse, b[i]) <= r)
                return true;
        }

        return false;
    }

    /// <summary>Botones + / − / volver, abajo a la derecha. Se ven al pasar el ratón por la escena o con zoom puesto.</summary>
    public void DrawControls(ImDrawListPtr dl, bool hovered)
    {
        if (!ShowControls || !hovered && !Zoomed)
            return;
        var s = ImGuiHelpers.GlobalScale;
        var r = 11 * s;
        var mouse = ImGui.GetMousePos();
        var b = Buttons();
        var icons = new[] { FontAwesomeIcon.SearchPlus, FontAwesomeIcon.SearchMinus, FontAwesomeIcon.Expand };
        var tips = new[] { "zoom.in", "zoom.out", "zoom.reset" };
        for (var i = 0; i < (Zoomed ? 3 : 2); i++)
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
            ImGui.SetTooltip(Loc.T(tips[i]));
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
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
}
