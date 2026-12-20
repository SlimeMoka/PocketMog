using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Barras de necesidades e iconos de objetos dibujados con <see cref="Vg"/>.</summary>
public static class Bars
{
    public static readonly FontAwesomeIcon[] NeedIcons =
    {
        FontAwesomeIcon.Utensils, FontAwesomeIcon.Smile, FontAwesomeIcon.Bolt, FontAwesomeIcon.Bath, FontAwesomeIcon.Heartbeat,
    };

    public static readonly string[] NeedKeys = { "need.hunger", "need.happy", "need.energy", "need.hygiene", "need.health" };

    private static readonly uint[] BaseColors =
    {
        Vg.Col(240, 150, 60), Vg.Col(240, 200, 60), Vg.Col(110, 170, 240), Vg.Col(90, 200, 210), Vg.Col(230, 90, 110),
    };

    /// <summary>Color de la barra: el suyo, que tira a rojo cuando está baja.</summary>
    public static uint ColorFor(int index, float value)
        => value < 25 ? Vg.Mix(Vg.Col(220, 60, 60), BaseColors[index], value / 25f) : BaseColors[index];

    /// <summary>Barra con icono, etiqueta y valor.</summary>
    public static void Need(int index, float value, string label, float width)
    {
        var scale = ImGuiHelpers.GlobalScale;
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(BaseColors[index]), NeedIcons[index].ToIconString());
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(label);
        ImGui.SameLine(26 * scale);
        var dl = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos() + new Vector2(0, 3 * scale);
        var size = new Vector2(width - (26 * scale), 12 * scale);
        dl.AddRectFilled(pos, pos + size, Vg.Col(30, 25, 30, 200), 5 * scale);
        var v = Math.Clamp(value / 100f, 0, 1);
        if (v > 0)
            dl.AddRectFilled(pos, pos + new Vector2(size.X * v, size.Y), ColorFor(index, value), 5 * scale);
        dl.AddRect(pos, pos + size, Vg.Col(0, 0, 0, 120), 5 * scale);
        var txt = $"{label} {Math.Round(value)}";
        var ts = ImGui.CalcTextSize(txt);
        dl.AddText(pos + new Vector2(6 * scale, (size.Y - ts.Y) / 2), Vg.Col(255, 255, 255, 230), txt);
        ImGui.Dummy(new Vector2(size.X, 18 * scale));
    }

    /// <summary>Barra de progreso sencilla (logros).</summary>
    public static void Progress(float fraction, Vector2 size, uint color, string? overlay = null)
    {
        var dl = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var ts = overlay != null ? ImGui.CalcTextSize(overlay) : Vector2.Zero;
        var rowH = Math.Max(size.Y, ts.Y);
        var bar = pos + new Vector2(0, (rowH - size.Y) / 2);
        dl.AddRectFilled(bar, bar + size, Vg.Col(30, 25, 30, 200), size.Y / 2);
        fraction = Math.Clamp(fraction, 0, 1);
        if (fraction > 0)
            dl.AddRectFilled(bar, bar + new Vector2(size.X * fraction, size.Y), color, size.Y / 2);
        dl.AddRect(bar, bar + size, Vg.Col(255, 255, 255, 40), size.Y / 2);
        var gap = overlay != null ? 8 * ImGuiHelpers.GlobalScale : 0;
        if (overlay != null)
            dl.AddText(pos + new Vector2(size.X + gap, (rowH - ts.Y) / 2), Vg.Col(235, 235, 240), overlay);

        ImGui.Dummy(new Vector2(size.X + gap + ts.X, rowH));
    }

    /// <summary>Reserva un cuadro y dibuja el icono del objeto dentro (recortado al cuadro). Devuelve si se ha pulsado.</summary>
    public static bool ItemIcon(string id, float size, float time, bool dim = false, string? buttonId = null, MogLook? look = null, bool selected = false)
    {
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(buttonId ?? "##icon" + id, new Vector2(size));
        var dl = ImGui.GetWindowDrawList();
        var hovered = ImGui.IsItemHovered();
        var max = pos + new Vector2(size);
        var round = 6 * ImGuiHelpers.GlobalScale;
        dl.AddRectFilled(pos, max, hovered ? Vg.Col(255, 255, 255, 40) : Vg.Col(255, 255, 255, 18), round);
        dl.PushClipRect(pos + Vector2.One, max - Vector2.One, true);
        var vg = new Vg(dl, pos + new Vector2(size / 2), size / 40f);
        if (Catalog.Get(id) is { Kind: ItemKind.Skin } or { Kind: ItemKind.Title })
            SkinIcon(vg, id, time, look);
        else
            ItemPainter.Icon(vg, id, time);
        dl.PopClipRect();
        if (dim)
            dl.AddRectFilled(pos, max, Vg.Col(20, 20, 30, 150), round);
        if (selected)
            dl.AddRect(pos, max, Vg.Col(255, 210, 80), round, ImDrawFlags.None, 2.5f * ImGuiHelpers.GlobalScale);
        else if (hovered)
            dl.AddRect(pos, max, Vg.Col(255, 255, 255, 90), round, ImDrawFlags.None, 1.2f);
        return clicked;
    }

    /// <summary>
    /// Miniatura del moogle con la prenda o el color puesto, encajada en un cuadro de 40×40 unidades
    /// centrado en el origen del <paramref name="vg"/>. El pompón se enseña en grande.
    /// </summary>
    public static void SkinIcon(Vg vg, string id, float time, MogLook? baseLook = null)
    {
        var item = Catalog.Get(id);
        var look = baseLook ?? MogLook.Default with { Form = Form.None, Stage = Stage.Child };
        if (item?.Kind == ItemKind.Title)
        {
            vg.Star(0, 0, 14, Vg.Col(250, 210, 80), MathF.Sin(time) * 0.2f);
            return;
        }

        if (item?.Part == SkinPart.Pom)
        {
            MogPainter.DrawPom(vg, look.PomShape, MogPainter.PomColor(id, time), Vector2.Zero, 11, MogPainter.Line, time);
            return;
        }

        look = item?.Part switch
        {
            SkinPart.Fur => look with { Fur = id },
            SkinPart.Wings => look with { Wings = id },
            SkinPart.Hat => look with { Hat = id },
            SkinPart.Accessory => look with { Accessory = id },
            SkinPart.Outfit => look with { Outfit = id },
            _ => look,
        };
        look = look with { Stage = Stage.Child, Form = Form.None };

        // Alas: se acerca a la espalda; sombreros: a la cabeza; lo demás: el moogle entero.
        var v = vg;
        switch (item?.Part)
        {
            case SkinPart.Hat:
            {
                // Desde un poco por encima del sombrero hasta los ojos, centrado en el cuadro.
                var (hy, _, ry) = MogPainter.HeadOf(look);
                var top = hy - ry - 30;
                var bottom = hy + (ry * 0.5f);
                var f = 36 / (bottom - top);
                v.Scale *= f;
                v.Origin -= new Vector2(0, (top + bottom) / 2 * vg.Scale * f);
                break;
            }
            case SkinPart.Wings:
                v.Scale *= 0.52f;
                v.Origin += new Vector2(0, 26 * vg.Scale);
                break;
            default:
                v.Scale *= 0.44f;
                v.Origin += new Vector2(0, 19 * vg.Scale);
                break;
        }

        var pose = MogPose.Neutral;
        pose.Eyes = Eyes.Happy;
        pose.Sway = MathF.Sin(time * 1.6f) * 0.2f;
        pose.Wing = MathF.Sin(time * 3) * 0.2f;
        MogPainter.Draw(v, look, pose, time);
    }
}
