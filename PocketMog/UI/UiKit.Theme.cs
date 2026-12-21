using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace PocketMog.UI;

public static partial class UiKit
{
    private static readonly (ImGuiCol Col, uint Value)[] ThemeColors =
    {
        (ImGuiCol.WindowBg, Vg.Col(32, 26, 22, 246)),
        (ImGuiCol.ChildBg, Vg.Col(0, 0, 0, 0)),
        (ImGuiCol.PopupBg, Vg.Col(42, 33, 26, 250)),
        (ImGuiCol.Border, Vg.Col(140, 105, 70, 150)),
        (ImGuiCol.TitleBg, Vg.Col(58, 42, 30, 250)),
        (ImGuiCol.TitleBgActive, Vg.Col(88, 63, 42, 255)),
        (ImGuiCol.TitleBgCollapsed, Vg.Col(58, 42, 30, 200)),
        (ImGuiCol.FrameBg, Vg.Col(72, 54, 40, 210)),
        (ImGuiCol.FrameBgHovered, Vg.Col(98, 73, 52, 230)),
        (ImGuiCol.FrameBgActive, Vg.Col(115, 85, 58, 240)),
        (ImGuiCol.Button, Vg.Col(96, 70, 48, 225)),
        (ImGuiCol.ButtonHovered, Vg.Col(150, 108, 58, 240)),
        (ImGuiCol.ButtonActive, Vg.Col(205, 150, 70, 255)),
        (ImGuiCol.Header, Vg.Col(110, 80, 52, 190)),
        (ImGuiCol.HeaderHovered, Vg.Col(150, 108, 60, 220)),
        (ImGuiCol.HeaderActive, Vg.Col(190, 138, 70, 240)),
        (ImGuiCol.CheckMark, Vg.Col(255, 205, 90)),
        (ImGuiCol.SliderGrab, Vg.Col(235, 180, 70)),
        (ImGuiCol.SliderGrabActive, Vg.Col(255, 212, 115)),
        (ImGuiCol.Separator, Vg.Col(200, 160, 100, 70)),
        (ImGuiCol.ScrollbarBg, Vg.Col(0, 0, 0, 40)),
        (ImGuiCol.ScrollbarGrab, Vg.Col(120, 90, 60, 220)),
        (ImGuiCol.ScrollbarGrabHovered, Vg.Col(150, 110, 70, 240)),
        (ImGuiCol.ScrollbarGrabActive, Vg.Col(200, 150, 80, 255)),
        (ImGuiCol.ResizeGrip, Vg.Col(200, 150, 80, 60)),
        (ImGuiCol.ResizeGripHovered, Vg.Col(220, 170, 90, 150)),
        (ImGuiCol.ResizeGripActive, Vg.Col(240, 190, 100, 230)),
    };

    private static readonly (ImGuiStyleVar Var, float Value)[] ThemeVars =
    {
        (ImGuiStyleVar.WindowRounding, 10),
        (ImGuiStyleVar.ChildRounding, 8),
        (ImGuiStyleVar.FrameRounding, 6),
        (ImGuiStyleVar.PopupRounding, 8),
        (ImGuiStyleVar.GrabRounding, 6),
        (ImGuiStyleVar.ScrollbarRounding, 6),
        (ImGuiStyleVar.WindowBorderSize, 1.5f),
    };

    /// <summary>
    /// Pone el estilo de madera y oro del plugin (colores, esquinas redondeadas) para una ventana:
    /// llamar en su PreDraw y quitarlo con <see cref="PopTheme"/> en su PostDraw.
    /// </summary>
    /// <summary>Estilo clásico (pastillas y colores de Dalamud) en vez del de madera; lo elige el jugador arriba.</summary>
    public static bool Classic { get; set; }

    /// <summary>Si la ventana que se está dibujando puso el tema (para quitarlo igual aunque cambie a mitad).</summary>
    private static bool themed;

    public static void PushTheme()
    {
        themed = !Classic;
        if (!themed)
            return;
        foreach (var (col, value) in ThemeColors)
            ImGui.PushStyleColor(col, value);
        foreach (var (v, value) in ThemeVars)
            ImGui.PushStyleVar(v, value);
    }

    public static void PopTheme()
    {
        if (!themed)
            return;
        themed = false;
        ImGui.PopStyleVar(ThemeVars.Length);
        ImGui.PopStyleColor(ThemeColors.Length);
    }

    /// <summary>
    /// Dibuja un icono centrado de verdad en <paramref name="center"/>: por el contorno de su dibujo (no por el ancho de la letra,
    /// que en los iconos anchos lo descuadra). Si es más grande que <paramref name="maxSize"/>, se encoge para caber.
    /// </summary>
    public static unsafe void CenteredIcon(ImDrawListPtr dl, FontAwesomeIcon icon, Vector2 center, float maxSize, uint col, float scale = 1f)
    {
        var font = UiBuilder.IconFont;
        var text = icon.ToIconString();
        var glyph = font.FindGlyph(text[0]);
        var k = scale;
        if (glyph == null)
        {
            var ts = ImGui.CalcTextSize(text) * scale;
            dl.AddText(font, font.FontSize * k, center - (ts / 2), col, text);
            return;
        }

        var big = System.MathF.Max(glyph->X1 - glyph->X0, glyph->Y1 - glyph->Y0) * k;
        if (big > maxSize && big > 0)
            k *= maxSize / big;
        var mid = new Vector2((glyph->X0 + glyph->X1) / 2, (glyph->Y0 + glyph->Y1) / 2) * k;
        dl.AddText(font, font.FontSize * k, center - mid, col, text);
    }

    /// <summary>Título de sección del estilo clásico: dorado con una línea fina debajo.</summary>
    private static void ClassicSection(string text, FontAwesomeIcon? icon)
    {
        ImGui.Spacing();
        if (icon is { } ic)
        {
            using (ImRaii.PushFont(UiBuilder.IconFont))
                ImGui.TextColored(Gold, ic.ToIconString());
            ImGui.SameLine();
        }

        ImGui.TextColored(Gold, text);
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        dl.AddLine(p - new Vector2(0, 2 * S), p + new Vector2(ImGui.GetContentRegionAvail().X, -2 * S), Vg.Col(255, 210, 80, 60), 1);
        ImGui.Spacing();
    }

    /// <summary>
    /// Interruptor del estilo de la interfaz (madera o clásico). Devuelve true si se ha pulsado.
    /// </summary>
    public static bool StyleSwitch(string tip)
    {
        var h = ImGui.GetFrameHeight();
        var w = h * 1.9f;
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##hudstyle", new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var wood = !Classic;
        var track = new Vector2(pos.X, pos.Y + (h * 0.18f));
        var trackEnd = new Vector2(pos.X + w, pos.Y + (h * 0.82f));
        var r = (trackEnd.Y - track.Y) / 2;
        dl.AddRectFilled(track, trackEnd, wood ? Vg.Col(150, 105, 55, 255) : Vg.Col(70, 70, 80, 230), r);
        dl.AddRect(track, trackEnd, hovered ? Vg.Col(255, 215, 120) : Vg.Col(200, 160, 100, 160), r, ImDrawFlags.None, 1.2f * S);
        var knob = new Vector2(wood ? trackEnd.X - r : track.X + r, pos.Y + (h / 2));
        dl.AddCircleFilled(knob, r + (1.5f * S), wood ? Vg.Col(255, 205, 90) : Vg.Col(220, 220, 228));
        CenteredIcon(dl, wood ? FontAwesomeIcon.Tree : FontAwesomeIcon.Circle, knob, r * 1.25f, wood ? Vg.Col(90, 60, 30) : Vg.Col(90, 90, 100), 0.6f);

        if (hovered)
            WrapTip(tip);
        return clicked;
    }

    /// <summary>Título de sección en una tablilla de madera: icono en un círculo dorado y el texto en oro.</summary>
    public static void Section(string text, FontAwesomeIcon? icon = null)
    {
        if (Classic)
        {
            ClassicSection(text, icon);
            return;
        }

        ImGui.Spacing();
        var dl = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var line = ImGui.GetTextLineHeight();
        var h = line + (10 * S);
        var w = ImGui.GetContentRegionAvail().X;
        var p1 = start + new Vector2(w, h);
        dl.AddRectFilled(start, p1, Vg.Col(62, 45, 32, 225), 7 * S);
        dl.AddRect(start, p1, Vg.Col(130, 98, 66, 170), 7 * S, ImDrawFlags.None, 1.2f * S);
        dl.AddLine(start + new Vector2(8 * S, 1.2f * S), new Vector2(p1.X - (8 * S), start.Y + (1.2f * S)), Vg.Col(255, 225, 170, 40), 1.2f * S);
        var x = start.X + (8 * S);
        if (icon is { } ic)
        {
            var r = (h / 2) - (3 * S);
            var c = new Vector2(x + r, start.Y + (h / 2));
            dl.AddCircleFilled(c, r, Vg.Col(235, 180, 70));
            CenteredIcon(dl, ic, c, r * 1.3f, Vg.Col(70, 45, 25), 0.8f);

            x += (r * 2) + (7 * S);
        }

        dl.AddText(new Vector2(x, start.Y + ((h - line) / 2)), Vg.Col(255, 212, 90), text);
        ImGui.Dummy(new Vector2(w, h));
        ImGui.Spacing();
    }
}
