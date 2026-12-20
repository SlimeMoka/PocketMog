using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Piezas de interfaz compartidas por las ventanas: colores, botones con icono, fichas y rejillas.</summary>
public static class UiKit
{
    public static readonly Vector4 Gold = new(1f, 0.82f, 0.3f, 1f);
    public static readonly Vector4 Dim = new(0.7f, 0.7f, 0.75f, 1f);
    public static readonly Vector4 Good = new(0.5f, 0.9f, 0.5f, 1f);
    public static readonly Vector4 Bad = new(1f, 0.5f, 0.5f, 1f);
    public static readonly Vector4 Collector = new(0.85f, 0.7f, 1f, 1f);

    public static float S => ImGuiHelpers.GlobalScale;

    /// <summary>Título de sección dorado con una línea fina debajo.</summary>
    public static void Section(string text, FontAwesomeIcon? icon = null)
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
    /// Fila de pestañas tipo «píldora» con icono y texto, separadas y que saltan de línea si no caben.
    /// Devuelve el índice elegido.
    /// </summary>
    /// <param name="glow">Pestaña que brilla y parpadea para llamar la atención (por ejemplo, premios sin recoger); -1 ninguna.</param>
    public static int PillTabs(string id, IReadOnlyList<(FontAwesomeIcon Icon, string Label)> tabs, int selected, int glow = -1)
    {
        var dl = ImGui.GetWindowDrawList();
        var padX = 12 * S;
        var padY = 7 * S;
        var gap = 7 * S;
        var h = ImGui.GetTextLineHeight() + (padY * 2);
        var avail = ImGui.GetContentRegionAvail().X;
        var x = 0f;
        for (var i = 0; i < tabs.Count; i++)
        {
            var (icon, label) = tabs[i];
            string glyph;
            float iconW;
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                glyph = icon.ToIconString();
                iconW = ImGui.CalcTextSize(glyph).X;
            }

            var textW = ImGui.CalcTextSize(label).X;
            var w = padX + iconW + (6 * S) + textW + padX;
            if (x > 0 && x + w > avail)
            {
                x = 0;
            }
            else if (x > 0)
            {
                ImGui.SameLine(0, gap);
            }

            var pos = ImGui.GetCursorScreenPos();
            var clicked = ImGui.InvisibleButton($"##{id}{i}", new Vector2(w, h));
            var hovered = ImGui.IsItemHovered();
            var on = selected == i;
            var bg = on ? Vg.Col(235, 180, 70, 235) : hovered ? Vg.Col(255, 255, 255, 38) : Vg.Col(255, 255, 255, 16);
            dl.AddRectFilled(pos, pos + new Vector2(w, h), bg, h / 2);
            var shining = glow == i && !on;
            if (shining)
            {
                // Brillo dorado que late: halo por fuera, relleno que parpadea y un borde fuerte.
                var pulse = 0.5f + (0.5f * MathF.Sin((float)ImGui.GetTime() * 5));
                for (var g = 3; g >= 1; g--)
                {
                    var e = new Vector2(g * 2.2f * S);
                    dl.AddRect(pos - e, pos + new Vector2(w, h) + e, Vg.Col(255, 200, 70, (int)((40 + (70 * pulse)) / g)), (h / 2) + e.X, ImDrawFlags.None, 2.2f * S);
                }

                dl.AddRectFilled(pos, pos + new Vector2(w, h), Vg.Col(255, 190, 60, (int)(40 + (110 * pulse))), h / 2);
                dl.AddRect(pos, pos + new Vector2(w, h), Vg.Col(255, 220, 110, (int)(150 + (105 * pulse))), h / 2, ImDrawFlags.None, 2 * S);
            }
            else if (!on)
            {
                dl.AddRect(pos, pos + new Vector2(w, h), Vg.Col(255, 255, 255, 30), h / 2, ImDrawFlags.None, 1);
            }
            var col = on ? Vg.Col(50, 35, 20) : Vg.Col(235, 230, 220);
            using (ImRaii.PushFont(UiBuilder.IconFont))
                dl.AddText(pos + new Vector2(padX, padY + 1), on ? col : Vg.Col(240, 200, 110), glyph);
            dl.AddText(pos + new Vector2(padX + iconW + (6 * S), padY), col, label);
            if (glow == i)
            {
                // Puntito de aviso en la esquina, también con la pestaña abierta.
                var dot = pos + new Vector2(w - (5 * S), 4 * S);
                var r = (4 + MathF.Sin((float)ImGui.GetTime() * 5)) * S;
                dl.AddCircleFilled(dot, r + (1.5f * S), Vg.Col(60, 20, 20, 220));
                dl.AddCircleFilled(dot, r, Vg.Col(255, 90, 80));
            }

            if (clicked)
                selected = i;
            x += w + gap;
        }

        ImGui.Dummy(new Vector2(0, 2 * S));
        return selected;
    }

    /// <summary>
    /// Parte un texto en líneas que caben en <paramref name="width"/> (con la fuente actual a escala <paramref name="scale"/>),
    /// para dibujarlo con la lista de dibujo dentro de tarjetas. Respeta los saltos de línea del texto
    /// y corta las palabras que no caben solas.
    /// </summary>
    public static List<string> WrapToWidth(string text, float width, float scale = 1f)
    {
        var lines = new List<string>();
        width = MathF.Max(width, 20);
        float Measure(string s) => ImGui.CalcTextSize(s).X * scale;
        foreach (var para in text.Split('\n'))
        {
            var line = string.Empty;
            foreach (var word in para.Split(' '))
            {
                var candidate = line.Length == 0 ? word : line + " " + word;
                if (Measure(candidate) <= width)
                {
                    line = candidate;
                    continue;
                }

                if (line.Length > 0)
                    lines.Add(line);
                line = word;
                // Palabra que no cabe ni sola: se corta por letras.
                while (line.Length > 1 && Measure(line) > width)
                {
                    var cut = line.Length - 1;
                    while (cut > 1 && Measure(line[..cut]) > width)
                        cut--;
                    lines.Add(line[..cut]);
                    line = line[cut..];
                }
            }

            lines.Add(line);
        }

        return lines;
    }

    /// <summary>
    /// Si lo siguiente va en la misma línea (tras un SameLine) y no cabe en lo que queda de ancho, baja a la línea de abajo.
    /// Así las filas de botones se reparten solas cuando la ventana es estrecha.
    /// </summary>
    public static void WrapIfNeeded(float width)
    {
        var cursor = ImGui.GetCursorScreenPos();
        var sameLine = MathF.Abs(cursor.Y - ImGui.GetItemRectMin().Y) < 4 && cursor.X > ImGui.GetItemRectMin().X + 1;
        if (sameLine && ImGui.GetContentRegionAvail().X < width)
            ImGui.NewLine();
    }

    /// <summary>
    /// Texto a continuación de lo anterior (en la misma línea). Si queda poco sitio, baja a la línea de abajo
    /// en vez de apretarse en una columna estrecha.
    /// </summary>
    public static void InlineText(Vector4 color, string text)
    {
        ImGui.SameLine();
        WrapIfNeeded(MathF.Min(ImGui.CalcTextSize(text).X, 160 * S));
        ImGui.TextColored(color, text);
    }

    /// <summary>Botón pequeño que baja de línea si no cabe.</summary>
    public static bool SmallButton(string label)
    {
        var hash = label.IndexOf("##", StringComparison.Ordinal);
        var shown = hash >= 0 ? label[..hash] : label;
        WrapIfNeeded(ImGui.CalcTextSize(shown).X + (ImGui.GetStyle().FramePadding.X * 2));
        return ImGui.SmallButton(label);
    }

    public static bool IconButton(FontAwesomeIcon icon, string label, Vector2 size = default)
    {
        string glyph;
        float iconW;
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            glyph = icon.ToIconString();
            iconW = ImGui.CalcTextSize(glyph).X;
        }

        // Lo que va detrás de «##» es solo el id del botón: no se pinta.
        var hash = label.IndexOf("##", StringComparison.Ordinal);
        var shown = hash >= 0 ? label[..hash] : label;
        var style = ImGui.GetStyle();
        var textW = ImGui.CalcTextSize(shown).X;
        if (size == default)
            size = new Vector2(iconW + textW + (style.FramePadding.X * 2) + (6 * S), ImGui.GetFrameHeight());
        WrapIfNeeded(size.X);
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.Button("##" + label + glyph, size);
        var dl = ImGui.GetWindowDrawList();
        var textCol = ImGui.GetColorU32(ImGuiCol.Text);
        var start = pos.X + ((size.X - (iconW + (6 * S) + textW)) / 2);
        var y = pos.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            dl.AddText(new Vector2(start, y + 1), textCol, glyph);
        dl.AddText(new Vector2(start + iconW + (6 * S), y), textCol, shown);
        return clicked;
    }

    /// <summary>Botón solo con icono (con texto de ayuda al pasar el ratón).</summary>
    public static bool IconOnly(FontAwesomeIcon icon, string id, string? tooltip = null)
    {
        bool clicked;
        using (ImRaii.PushFont(UiBuilder.IconFont))
            clicked = ImGui.Button(icon.ToIconString() + "##" + id);
        if (tooltip != null && ImGui.IsItemHovered())
            UiKit.WrapTip(tooltip);
        return clicked;
    }

    public static bool DiceButton(string id, string? tooltip = null) => IconOnly(FontAwesomeIcon.Dice, id, tooltip);


    /// <summary>Los bonos pequeños de un mueble o adorno, uno por línea (vacío si no tiene).</summary>
    /// <summary>Ventanita de ayuda con el texto partido en varias líneas (no una sola línea larguísima).</summary>
    public static void WrapTip(string text, float width = 340)
    {
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(width * ImGuiHelpers.GlobalScale);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    public static string BonusText(ItemDef item)
    {
        var parts = new List<string>();
        void Add(float v, string key)
        {
            if (v > 0)
                parts.Add(Loc.T(key, $"{v * 100:0}"));
        }

        Add(item.SleepBonus, "bonus.sleep");
        Add(item.AwakeSave, "bonus.awake");
        Add(item.HappySave, "bonus.happy");
        Add(item.HungerSave, "bonus.hunger");
        Add(item.HygieneSave, "bonus.hygiene");
        Add(item.HealthBoost, "bonus.health");
        Add(item.LoveBoost, "bonus.love");
        Add(item.GrowBoost, "bonus.grow");
        Add(item.WaterSave, "bonus.water");
        Add(item.SickSave, "bonus.sick");
        Add(item.SellBoost, "bonus.sell");
        Add(item.QualityBoost, "bonus.quality");
        Add(item.YieldBoost, "bonus.yield");
        Add(item.PestSave, "bonus.pests");
        return string.Join("\n", parts);
    }

    /// <summary>Color de las líneas de bonos.</summary>
    public static readonly Vector4 BonusColor = new(0.55f, 0.85f, 1f, 1f);
    public static void NutIcon()
    {
        var size = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        ItemPainter.GoldNut(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2), size / 30f), (float)ImGui.GetTime());
    }

    public static bool Check(string key, bool value, Action<bool> set)
    {
        if (!ImGui.Checkbox(Loc.T(key), ref value))
            return false;
        set(value);
        return true;
    }

    /// <summary>Ayuda para colocar cuadros en filas que saltan de línea solas.</summary>
    public struct Flow
    {
        private readonly float item;
        private readonly float width;
        private float x;

        /// <summary>Crear al principio de una línea vacía.</summary>
        public Flow(float itemWidth)
        {
            item = itemWidth;
            width = ImGui.GetContentRegionAvail().X;
            x = 0;
        }

        /// <summary>Llamar antes de cada cuadro.</summary>
        public void Next()
        {
            if (x > 0 && x + item <= width)
                ImGui.SameLine();
            else
                x = 0;
            x += item + ImGui.GetStyle().ItemSpacing.X;
        }
    }

    /// <summary>
    /// Ficha con el moogle dibujado dentro (recortado al cuadro). Con <paramref name="head"/> se acerca a la cara.
    /// Devuelve si se ha pulsado.
    /// </summary>
    public static bool MogTile(string id, MogLook look, float size, bool selected, float time, MogZoom zoom = MogZoom.Body, string? tooltip = null, MogPose? poseOverride = null)
    {
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(size));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var max = pos + new Vector2(size);
        var round = 6 * S;
        dl.AddRectFilled(pos, max, hovered ? Vg.Col(255, 255, 255, 40) : Vg.Col(255, 255, 255, 18), round);
        dl.PushClipRect(pos + Vector2.One, max - Vector2.One, true);
        var unit = size / 40f;
        var pose = poseOverride ?? MogPose.Neutral;
        if (poseOverride == null)
        {
            pose.Sway = MathF.Sin(time * 1.6f) * 0.15f;
            pose.Wing = MathF.Sin(time * 3) * 0.2f;
        }

        var child = look with { Stage = Stage.Child, Form = Form.None };
        if (zoom is MogZoom.Face or MogZoom.Top)
            child = child with { Hat = "hat_none", Accessory = "acc_none" };
        var center = pos + new Vector2(size / 2);
        Vg vg;
        if (zoom == MogZoom.Body)
        {
            vg = new Vg(dl, center + new Vector2(0, 19 * unit), unit * 0.44f);
        }
        else
        {
            // La cabeza ocupa el cuadro: se escala por su radio y se centra en ella (no en el pompón).
            var (hy, rx, _) = MogPainter.HeadOf(child);
            var (fill, focus) = zoom switch
            {
                MogZoom.Head => (0.62f, -0.30f), // cabeza entera con orejas
                MogZoom.Top => (0.95f, -0.38f), // parte de arriba: mechón y cejas
                _ => (1.05f, 0.05f),             // cara: ojos, boca, marcas
            };
            var k = (size / 2) * fill / rx;
            vg = new Vg(dl, center - new Vector2(0, (hy + (focus * rx)) * k), k);
        }
        MogPainter.Draw(vg, child, pose, time);
        dl.PopClipRect();
        if (selected)
            dl.AddRect(pos, max, Vg.Col(255, 210, 80), round, ImDrawFlags.None, 2.5f * S);
        else if (hovered)
            dl.AddRect(pos, max, Vg.Col(255, 255, 255, 90), round, ImDrawFlags.None, 1.2f);
        if (tooltip != null && hovered)
            UiKit.WrapTip(tooltip);
        return clicked;
    }

    /// <summary>Muestra de color redonda. Devuelve si se ha pulsado.</summary>
    public static bool Swatch(string id, uint color, float size, bool selected, string? tooltip = null, bool none = false)
    {
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(size));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var c = pos + new Vector2(size / 2);
        var r = (size / 2) - (3 * S);
        dl.AddCircleFilled(c, r, none ? Vg.Col(60, 60, 70) : color, 24);
        if (none)
            dl.AddLine(c + new Vector2(-r * 0.6f, r * 0.6f), c + new Vector2(r * 0.6f, -r * 0.6f), Vg.Col(230, 90, 90), 2 * S);
        dl.AddCircle(c, r, selected ? Vg.Col(255, 210, 80) : hovered ? Vg.Col(255, 255, 255, 160) : Vg.Col(0, 0, 0, 120), 24, selected ? 3 * S : 1.2f);
        if (tooltip != null && hovered)
            UiKit.WrapTip(tooltip);
        return clicked;
    }
}

/// <summary>Encuadre de <see cref="UiKit.MogTile"/>.</summary>
public enum MogZoom
{
    /// <summary>Moogle entero.</summary>
    Body,

    /// <summary>Cabeza con orejas.</summary>
    Head,

    /// <summary>Cara de cerca (ojos, boca, marcas).</summary>
    Face,

    /// <summary>Parte de arriba de la cabeza (mechón, cejas).</summary>
    Top,
}
