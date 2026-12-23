using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace PocketMog.UI;

/// <summary>Los botones grandes de debajo de los minijuegos y el velo que protege el resto de la ventana mientras se juega.</summary>
public static partial class UiKit
{
    /// <summary>Alto de los botones de debajo de la escena.</summary>
    public static float GameButtonHeight => Math.Max(36 * S, ImGui.GetFrameHeight() * 1.4f);

    public static uint ExitColor => Classic ? Vg.Col(132, 62, 66) : Vg.Col(146, 58, 44);

    public static uint AgainColor => Classic ? Vg.Col(70, 124, 96) : Vg.Col(88, 134, 62);

    /// <summary>Botón que no es ni de salir ni de seguir.</summary>
    public static uint PlainColor => Classic ? Vg.Col(78, 88, 112) : Vg.Col(112, 82, 58);

    /// <summary>Botones en fila: con lo que diga aquí el más largo se mide la letra de todos, para que sea igual.</summary>
    public static string[] GameRow { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Botón grande: tabla (o losa) con doble marco, clavos en las esquinas y el icono en un medallón. <paramref name="calls"/> lo hace latir
    /// para llamar la atención y con <paramref name="enabled"/> a false se queda gris y no responde.
    /// </summary>
    public static bool GameButton(string id, FontAwesomeIcon icon, string label, uint color, Vector2 size, bool calls = false, bool enabled = true, string? tip = null)
    {
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##" + id, size) && enabled;
        if (!ImGui.IsItemVisible())
            return clicked;
        var over = ImGui.IsItemHovered();
        if (over && tip != null)
            WrapTip(tip);
        var hovered = over && enabled;
        if (hovered)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        var held = hovered && ImGui.IsItemActive();
        var dl = ImGui.GetWindowDrawList();
        var gold = Classic ? Vg.Col(196, 206, 222) : Vg.Col(238, 184, 92);
        var fill = !enabled ? Vg.Mix(color, Classic ? Vg.Col(62, 66, 76) : Vg.Col(74, 58, 48), 0.8f) : held ? Vg.Darken(color, 0.12f) : hovered ? Vg.Lighten(color, 0.14f) : color;
        var a = pos + (held ? new Vector2(0, 1.5f * S) : Vector2.Zero);
        var b = a + size;
        var round = Classic ? 4 : 9;

        if (calls && enabled)
        {
            // Halo que late despacio.
            var k = 0.5f + (0.5f * MathF.Sin((float)ImGui.GetTime() * 3.4f));
            for (var i = 3; i > 0; i--)
                dl.AddRect(a - new Vector2(i * S), b + new Vector2(i * S), Vg.WithAlpha(gold, (0.1f + (0.16f * k)) * (1.3f - (i * 0.3f))), (round + i) * S, ImDrawFlags.None, 1.6f * S);
        }

        Plate(dl, a, b, fill, LabelSeed(id), enabled ? Vg.WithAlpha(gold, hovered ? 1 : 0.85f) : Vg.Col(120, 116, 116, 170), hovered ? 2 : 1.6f, 9, 0.85f);
        var inset = new Vector2(4.2f * S);
        dl.AddRect(a + inset, b - inset, Vg.WithAlpha(Vg.Darken(fill, 0.45f), 0.8f), (round - 3) * S, ImDrawFlags.None, 1.2f * S);
        dl.AddRect(a + inset + new Vector2(0, S), b - inset + new Vector2(0, S), Vg.WithAlpha(Vg.Lighten(fill, 0.5f), 0.28f), (round - 3) * S, ImDrawFlags.None, S);
        var bare = label.Length == 0;
        foreach (var y in bare ? stackalloc float[0] : stackalloc[] { a.Y + (9.5f * S), b.Y - (9.5f * S) })
            Nail(dl, new Vector2(b.X - (10 * S), y), 1.7f);
        if (Classic && !bare)
            MossCorner(dl, new Vector2(a.X, b.Y - (2 * S)), 1, 5, 0.6f);

        // El medallón asoma un poco por el lado, como un broche.
        var r = size.Y * (bare ? 0.36f : 0.4f);
        var c = new Vector2(bare ? (a.X + b.X) / 2 : a.X + (size.Y * 0.56f), (a.Y + b.Y) / 2);
        Enamel(dl, c, r, hovered ? Vg.Lighten(fill, 0.12f) : fill, 2.4f * S, enabled ? 1 : 0.3f);
        var ink = enabled ? Vg.Col(255, 250, 236) : Vg.Col(190, 184, 180);
        RichIcon(dl, icon, c, r * 1.12f, ink, 1.2f);

        if (bare)
            return clicked;

        // El texto, centrado en lo que queda; si no cabe, encoge.
        var x0 = c.X + r + (5 * S);
        var room = b.X - (18 * S) - x0;
        var px = ImGui.GetFontSize() * 1.15f;
        var w = Measure(label, px).X;
        var most = w;
        foreach (var other in GameRow)
            most = MathF.Max(most, Measure(other, px).X);
        if (most > room)
        {
            px = Math.Max(ImGui.GetFontSize() * 0.72f, px * room / most);
            w = Measure(label, px).X;
        }

        var at = new Vector2(x0 + ((room - w) / 2), c.Y - (px / 2));
        Write(dl, label, px, at + new Vector2(0, 1.4f * S), Vg.Col(0, 0, 0, 150));
        Write(dl, label, px, at, ink);
        return clicked;
    }

    /// <summary>
    /// Velo sobre un trozo de la ventana que no deja pasar ni los clics ni la rueda. Devuelve true si se ha pulsado encima.
    /// Hay que llamarlo después de dibujar lo que tapa.
    /// </summary>
    public static bool Shield(string id, Vector2 a, Vector2 b, string? title = null, string? text = null, float shake = 0)
    {
        var size = b - a;
        if (size.X < 1 || size.Y < 1)
            return false;
        ImGui.SetCursorScreenPos(a);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        var hit = false;
        if (ImGui.BeginChild("##shield" + id, size, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoNav))
        {
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(a, b, Classic ? Vg.Col(16, 18, 24, 128) : Vg.Col(26, 15, 9, 128), 6 * S);
            hit = ImGui.InvisibleButton("##no", size, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle);
            if (title != null && text != null)
                ShieldSign(dl, a, b, title, text, shake);
        }

        ImGui.EndChild();
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        return hit;
    }

    private static void ShieldSign(ImDrawListPtr dl, Vector2 a, Vector2 b, string title, string text, float shake)
    {
        var wide = Math.Min(b.X - a.X - (16 * S), 330 * S);
        var pad = 14 * S;
        var medal = 17 * S;
        var lines = WrapToWidth(text, wide - (pad * 2));
        var line = ImGui.GetTextLineHeight();
        var px = ImGui.GetFontSize() * 1.2f;
        var tw = Measure(title, px).X;
        if (tw > wide - (pad * 2))
            px *= (wide - (pad * 2)) / tw;
        var h = medal + (8 * S) + px + (6 * S) + (lines.Count * line) + (12 * S);
        var x = (a.X + b.X) / 2 + (MathF.Sin(shake * 34) * shake * 9 * S);
        var top = a.Y + Math.Max(medal + (6 * S), ((b.Y - a.Y) * 0.36f) - (h / 2));
        var p = new Vector2(x - (wide / 2), top);
        Board(dl, p, p + new Vector2(wide, h));
        IconMedal(dl, FontAwesomeIcon.Gamepad, new Vector2(x, top), medal, Vg.Col(240, 150, 70), true, false);
        var y = top + medal + (8 * S);
        Write(dl, title, px, new Vector2(x - (Measure(title, px).X / 2), y), Vg.Col(255, 220, 130));
        y += px + (6 * S);
        foreach (var l in lines)
        {
            dl.AddText(new Vector2(x - (ImGui.CalcTextSize(l).X / 2), y), Vg.Col(240, 232, 218), l);
            y += line;
        }
    }
}
