using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Modo decorar de la Casa: los muebles puestos se arrastran con el ratón por la escena
/// y se quedan donde los sueltes. Clic derecho en uno lo devuelve a su sitio de siempre.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Modo decorar activo (solo en la pestaña Casa).</summary>
    private bool decorating;

    /// <summary>Mueble que se está arrastrando y dónde se agarró (respecto a su punto de apoyo).</summary>
    private string? dragId;
    private Vector2 dragGrab;

    /// <summary>Botones del modo decorar, en la pestaña Casa.</summary>
    private void DecorControls()
    {
        if (IconButton(decorating ? FontAwesomeIcon.Check : FontAwesomeIcon.ArrowsAlt, Loc.T(decorating ? "decor.done" : "decor.start")))
        {
            decorating = !decorating;
            dragId = null;
        }

        if (ImGui.IsItemHovered())
            UiKit.WrapTip(Loc.T("decor.tip"));
        if (Sim.Profile.Moved.Count > 0)
        {
            ImGui.SameLine();
            if (IconButton(FontAwesomeIcon.Undo, Loc.T("decor.reset")))
            {
                Sim.Profile.Moved.Clear();
                Sim.Touch();
            }

            if (ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("decor.reset_tip"));
        }

        if (decorating)
            ImGui.TextColored(Gold, Loc.T("decor.hint"));
    }

    /// <summary>Sobre la escena de la casa: recuadros de los muebles y el arrastre.</summary>
    private void DecorOverlay(Vector2 min, Vector2 size, bool busy)
    {
        var max = min + size;
        var s = size.Y / 330f;
        var dl = ImGui.GetWindowDrawList();
        var mouse = ImGui.GetMousePos();
        var inside = !busy && !bigHeld && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(min, max);
        var layout = ScenePainter.FurnitureLayout(min, max, Sim.Profile.Placed, Sim.Profile.Moved, wide: true);

        // El de más arriba (el último que se dibuja) es el que se coge.
        string? hover = null;
        foreach (var (slot, id, at, _) in layout)
        {
            var (bMin, bMax) = ScenePainter.Bounds(slot);
            if (inside && mouse.X >= at.X + (bMin.X * s) && mouse.X <= at.X + (bMax.X * s) && mouse.Y >= at.Y + (bMin.Y * s) && mouse.Y <= at.Y + (bMax.Y * s))
                hover = id;
        }

        dl.PushClipRect(min, max, true);
        foreach (var (slot, id, at, _) in layout)
        {
            var (bMin, bMax) = ScenePainter.Bounds(slot);
            var active = id == dragId || (dragId == null && id == hover);
            dl.AddRect(at + (bMin * s), at + (bMax * s), active ? Vg.Col(255, 210, 80) : Vg.Col(255, 255, 255, 90), 4, ImDrawFlags.None, active ? 2.5f : 1.2f);
        }

        dl.PopClipRect();

        if (hover != null && dragId == null)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            UiKit.WrapTip(Loc.T("item." + hover) + "\n" + (AchievementOrigin(Catalog.Get(hover)) is { } origin ? origin + "\n" : string.Empty) + Loc.T("decor.item_tip"));
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                dragId = hover;
                dragGrab = mouse - layout.First(f => f.Id == hover).At;
            }
            else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right) && Sim.Profile.Moved.Remove(hover))
            {
                Sim.Touch();
            }
        }

        if (dragId == null)
            return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            dragId = null;
            Sim.Touch();
            return;
        }

        // Se guarda en fracciones de la habitación de siempre (el centro), así sirve para cualquier tamaño de ventana.
        var (coreMin, coreMax) = ScenePainter.Core(min, max, true);
        var spot = (mouse - dragGrab - coreMin) / (coreMax - coreMin);
        Sim.Profile.Moved[dragId] = new FurniturePos { X = System.Math.Clamp(spot.X, -ScenePainter.WideReach, 1 + ScenePainter.WideReach), Y = System.Math.Clamp(spot.Y, 0f, 0.98f) };
    }
}
