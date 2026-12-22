using System;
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

    /// <summary>Los mismos colores en piedra (estilo Simple), en el mismo orden.</summary>
    private static readonly uint[] StoneColors =
    {
        Vg.Col(38, 41, 48, 248), Vg.Col(0, 0, 0, 0), Vg.Col(48, 52, 60, 252), Vg.Col(120, 127, 140, 150),
        Vg.Col(56, 60, 69, 250), Vg.Col(78, 84, 95, 255), Vg.Col(56, 60, 69, 200),
        Vg.Col(27, 30, 36, 225), Vg.Col(54, 59, 69, 235), Vg.Col(70, 76, 88, 240),
        Vg.Col(92, 99, 112, 240), Vg.Col(120, 129, 145, 245), Vg.Col(152, 162, 178, 255),
        Vg.Col(86, 93, 107, 200), Vg.Col(112, 121, 137, 225), Vg.Col(142, 152, 168, 240),
        Vg.Col(255, 205, 90), Vg.Col(196, 203, 214), Vg.Col(232, 237, 245),
        Vg.Col(200, 208, 222, 70), Vg.Col(0, 0, 0, 50), Vg.Col(104, 111, 125, 225), Vg.Col(130, 138, 153, 240), Vg.Col(164, 173, 189, 255),
        Vg.Col(180, 188, 202, 60), Vg.Col(200, 208, 222, 150), Vg.Col(222, 229, 240, 230),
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

    /// <summary>Esquinas de la piedra: casi rectas.</summary>
    private static readonly float[] StoneVars = { 3, 3, 3, 3, 2, 2, 1.5f };

    /// <summary>
    /// Estilo Simple (piedra) en vez del Rústico (madera); lo elige el jugador arriba. El tema se pone con <see cref="PushTheme"/>
    /// en el PreDraw de cada ventana y se quita con <see cref="PopTheme"/> en su PostDraw.
    /// </summary>
    public static bool Classic { get; set; }

    /// <summary>Lo más transparente que se puede poner una ventana (que no se pierda de vista del todo).</summary>
    public const float MaxTransparency = 0.85f;

    private static float transparency;

    /// <summary>Transparencia del fondo de las ventanas, de 0 a <see cref="MaxTransparency"/>. Textos, dibujos y botones no cambian.</summary>
    public static float Transparency
    {
        get => transparency;
        set => transparency = float.IsFinite(value) ? Math.Clamp(value, 0, MaxTransparency) : 0;
    }

    /// <summary>Colores que son fondo de ventana: los que se aclaran con <see cref="Transparency"/>.</summary>
    private static bool IsBack(ImGuiCol col) => col is ImGuiCol.WindowBg or ImGuiCol.TitleBg or ImGuiCol.TitleBgActive or ImGuiCol.TitleBgCollapsed;

    /// <summary>Si la ventana que se está dibujando puso el tema (para quitarlo igual aunque cambie a mitad).</summary>
    private static bool themed;

    public static void PushTheme()
    {
        themed = true;
        for (var i = 0; i < ThemeColors.Length; i++)
        {
            var (slot, value) = (ThemeColors[i].Col, Classic ? StoneColors[i] : ThemeColors[i].Value);
            ImGui.PushStyleColor(slot, IsBack(slot) ? Vg.WithAlpha(value, 1 - Transparency) : value);
        }

        for (var i = 0; i < ThemeVars.Length; i++)
            ImGui.PushStyleVar(ThemeVars[i].Var, Classic ? StoneVars[i] : ThemeVars[i].Value);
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
    /// Deslizador de la transparencia: a la izquierda, ventanas opacas; a la derecha, casi transparentes. Doble clic: opacas otra vez.
    /// Devuelve true mientras cambia; <paramref name="done"/>, al soltarlo (para guardar).
    /// </summary>
    public static bool TransparencySlider(float width, string tip, out bool done)
    {
        var h = ImGui.GetFrameHeight();
        var pos = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##opacity", new Vector2(width, h));
        var (hovered, held) = (ImGui.IsItemHovered(), ImGui.IsItemActive());
        done = ImGui.IsItemDeactivated();
        var r = h * 0.27f;
        var (x0, x1) = (pos.X + r + (3 * S), pos.X + width - r - (3 * S));
        var before = Transparency;
        if (hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            Transparency = 0;
        else if (held && (ImGui.IsMouseDragging(ImGuiMouseButton.Left, 1) || ImGui.IsMouseClicked(ImGuiMouseButton.Left)) && !ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            Transparency = (ImGui.GetMousePos().X - x0) / Math.Max(1, x1 - x0) * MaxTransparency;

        var dl = ImGui.GetWindowDrawList();
        var k = Transparency / MaxTransparency;
        var y = pos.Y + (h / 2);
        var (a, b) = (new Vector2(pos.X, y - r), new Vector2(pos.X + width, y + r));

        // Canal: del color de la ventana a cuadritos, como en los programas de dibujo.
        dl.AddRectFilled(a, b, Vg.Col(176, 178, 184), r);
        var cell = r;
        for (var i = 0; a.X + r + (i * cell) < b.X - r; i++)
        {
            var cx = a.X + r + (i * cell);
            dl.AddRectFilled(new Vector2(cx, i % 2 == 0 ? a.Y : y), new Vector2(Math.Min(b.X - r, cx + cell), i % 2 == 0 ? y : b.Y), Vg.Col(120, 122, 130));
        }

        var solid = Classic ? Vg.Col(70, 76, 88) : Vg.Col(98, 66, 42);
        dl.AddRectFilled(a, new Vector2(a.X + (r * 2), b.Y), solid, r, ImDrawFlags.RoundCornersLeft);
        dl.AddRectFilledMultiColor(new Vector2(a.X + (r * 2), a.Y), new Vector2(b.X - r, b.Y), solid, solid & 0x00FFFFFF, solid & 0x00FFFFFF, solid);
        dl.AddRect(a, b, hovered || held ? ChosenEdge : RimDark, r, ImDrawFlags.None, 1.4f * S);

        var knob = new Vector2(x0 + ((x1 - x0) * k), y);
        var kr = r + (2.2f * S);
        dl.AddCircleFilled(knob + new Vector2(0, S), kr + (0.5f * S), Vg.Col(0, 0, 0, 110), 20);
        dl.AddCircleFilled(knob, kr, Classic ? Vg.Col(176, 184, 198) : Vg.Col(222, 160, 82), 20);
        dl.AddCircle(knob, kr, RimDark, 20, 1.2f * S);
        dl.PathArcTo(knob, kr - (1.5f * S), 3.5f, 5.6f, 8);
        dl.PathStroke(Classic ? Vg.Col(232, 238, 248) : Vg.Col(255, 226, 164), ImDrawFlags.None, 1.2f * S);
        if (hovered || held)
            WrapTip(tip);
        return Transparency != before;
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

        var big = MathF.Max(glyph->X1 - glyph->X0, glyph->Y1 - glyph->Y0) * k;
        if (big > maxSize && big > 0)
            k *= maxSize / big;
        var mid = new Vector2((glyph->X0 + glyph->X1) / 2, (glyph->Y0 + glyph->Y1) / 2) * k;
        dl.AddText(font, font.FontSize * k, center - mid, col, text);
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
        dl.AddRectFilled(track, trackEnd, wood ? Vg.Col(58, 38, 25) : Vg.Col(30, 33, 40), r);
        if (wood)
            WoodGrain(dl, track + new Vector2(r, 2 * S), trackEnd - new Vector2(r, 2 * S), 3, 0.9f);
        else
            StoneGrain(dl, track + new Vector2(r, 2 * S), trackEnd - new Vector2(r, 2 * S), 3, 1, false);
        dl.AddRect(track, trackEnd, hovered ? ChosenEdge : RimDark, r, ImDrawFlags.None, 1.4f * S);
        var knob = new Vector2(wood ? trackEnd.X - r : track.X + r, pos.Y + (h / 2));
        dl.AddCircleFilled(knob + new Vector2(0, S), r + (2 * S), Vg.Col(0, 0, 0, 110), 20);
        dl.AddCircleFilled(knob, r + (1.5f * S), wood ? Vg.Col(222, 160, 82) : Vg.Col(176, 184, 198), 20);
        dl.AddCircle(knob, r + (1.5f * S), RimDark, 20, 1.2f * S);
        dl.PathArcTo(knob, r, 3.5f, 5.6f, 8);
        dl.PathStroke(wood ? Vg.Col(255, 226, 164) : Vg.Col(232, 238, 248), ImDrawFlags.None, 1.2f * S);
        CenteredIcon(dl, wood ? FontAwesomeIcon.Tree : FontAwesomeIcon.Mountain, knob, r * 1.35f, wood ? Vg.Col(84, 50, 24) : Vg.Col(52, 57, 68));

        if (hovered)
            WrapTip(tip);
        return clicked;
    }

    /// <summary>
    /// Título de una parte de la pantalla: icono y texto en oro, una nota a la derecha y una línea debajo (un surco tallado en la madera o en la piedra).
    /// Si la nota no cabe al lado, va debajo.
    /// </summary>
    public static void Section(string text, FontAwesomeIcon? icon = null, string? note = null, FontAwesomeIcon? end = null)
    {
        ImGui.Spacing();
        var dl = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var line = ImGui.GetTextLineHeight();
        var w = ImGui.GetContentRegionAvail().X;
        var gold = ImGui.ColorConvertFloat4ToU32(Gold);
        var x = 0f;
        if (icon is { } ic)
        {
            CenteredIcon(dl, ic, start + new Vector2(line * 0.6f, line / 2), line * 1.05f, gold);
            x = (line * 1.2f) + (7 * S);
        }

        // El título, partido en líneas si no cabe.
        var right = end != null ? line + (4 * S) : 0;
        var wrap = Math.Max(40 * S, w - x - right);
        var h = ImGui.CalcTextSize(text, false, wrap).Y;
        var textW = Math.Min(wrap, ImGui.CalcTextSize(text).X);
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), start + new Vector2(x, 0), gold, text, wrap);
        if (end is { } mark)
            CenteredIcon(dl, mark, start + new Vector2(w - (line * 0.5f), line / 2), line * 0.8f, gold);

        if (!string.IsNullOrEmpty(note))
        {
            var dim = ImGui.ColorConvertFloat4ToU32(Dim);
            var noteW = ImGui.CalcTextSize(note).X;
            if (x + textW + (16 * S) + noteW <= w - right)
            {
                dl.AddText(start + new Vector2(w - right - noteW, 0), dim, note);
            }
            else
            {
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), start + new Vector2(x, h + (2 * S)), dim, note, wrap);
                h += ImGui.CalcTextSize(note, false, wrap).Y + (2 * S);
            }
        }

        var y = start.Y + h + (4 * S);
        Groove(dl, start.X, start.X + w, y);
        ImGui.Dummy(new Vector2(w, h + (6 * S)));
    }
}
