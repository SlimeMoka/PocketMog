using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace PocketMog.UI;

/// <summary>
/// Los materiales de la interfaz: madera (estilo Rústico) y piedra (estilo Simple). Todo se dibuja al tamaño que tenga cada pieza:
/// las vetas, los tablones y los sillares se repiten según el sitio que haya, nunca se estiran.
/// </summary>
public static partial class UiKit
{
    /// <summary>Tonos de cada pieza en los dos estilos.</summary>
    internal static uint BoardColor => Classic ? Vg.Col(70, 75, 85, 240) : Vg.Col(102, 63, 40, 240);

    internal static uint PanelColor => Classic ? Vg.Col(56, 60, 69, 244) : Vg.Col(84, 50, 33, 244);

    internal static uint BeamColor => Classic ? Vg.Col(82, 88, 99, 250) : Vg.Col(128, 80, 49, 250);

    internal static uint RimDark => Classic ? Vg.Col(22, 24, 29, 230) : Vg.Col(34, 21, 14, 235);

    internal static uint RimLight => Classic ? Vg.Col(172, 180, 194, 110) : Vg.Col(226, 172, 112, 95);

    /// <summary>Fondo y borde de lo que está elegido: tabla clara barnizada o losa pulida.</summary>
    internal static uint ChosenColor => Classic ? Vg.Col(214, 217, 222) : Vg.Col(246, 224, 180);

    internal static uint ChosenEdge => Classic ? Vg.Col(240, 192, 88) : Vg.Col(235, 176, 70);

    internal static uint ChosenText => Classic ? Vg.Col(38, 42, 52) : Vg.Col(72, 43, 22);

    /// <summary>El color con la transparencia de ImGui (los botones desactivados se ven apagados).</summary>
    private static uint Fade(uint col, float k = 1) => Vg.WithAlpha(col, k * ImGui.GetStyle().Alpha);

    /// <summary>Número entre 0 y 1, siempre el mismo para la misma pieza: así las vetas no bailan al mover la ventana.</summary>
    private static float Grain(uint seed, int n)
    {
        var h = (seed * 2654435761) ^ ((uint)n * 2246822519);
        h ^= h >> 15;
        h *= 3266489917;
        h ^= h >> 13;
        return (h & 0xFFFF) / 65535f;
    }

    /// <summary>Semilla de las vetas de un botón: sale de su nombre.</summary>
    internal static uint LabelSeed(string label)
    {
        var h = 2166136261u;
        foreach (var c in label)
            h = (h ^ c) * 16777619;
        return h;
    }

    private static uint SeedOf(Vector2 size) => ((uint)(size.X / (48 * S)) * 31) + (uint)(size.Y / (24 * S)) + 7;

    // ---------------- Piezas ----------------

    /// <summary>Contorno de una losa: rectángulo con las esquinas picadas, cada una un poco distinta.</summary>
    private static void StonePath(ImDrawListPtr dl, Vector2 a, Vector2 b, float cut, uint seed)
    {
        cut = Math.Min(cut, Math.Min(b.X - a.X, b.Y - a.Y) * 0.3f);
        float C(int i) => cut * (0.65f + (0.6f * Grain(seed, 90 + i)));
        dl.PathLineTo(new Vector2(a.X + C(0), a.Y));
        dl.PathLineTo(new Vector2(b.X - C(1), a.Y));
        dl.PathLineTo(new Vector2(b.X, a.Y + C(2)));
        dl.PathLineTo(new Vector2(b.X, b.Y - C(3)));
        dl.PathLineTo(new Vector2(b.X - C(4), b.Y));
        dl.PathLineTo(new Vector2(a.X + C(5), b.Y));
        dl.PathLineTo(new Vector2(a.X, b.Y - C(6)));
        dl.PathLineTo(new Vector2(a.X, a.Y + C(7)));
    }

    /// <summary>Vetas de madera a lo largo (o de arriba abajo), con algún nudo si la tabla es grande.</summary>
    private static void WoodGrain(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed, float strength = 1, bool upright = false, float step = 8)
    {
        var (len, wide) = upright ? (b.Y - a.Y, b.X - a.X) : (b.X - a.X, b.Y - a.Y);
        if (len < 8 * S || wide < 5 * S)
            return;
        Vector2 At(float along, float across) => upright ? new Vector2(a.X + across, a.Y + along) : new Vector2(a.X + along, a.Y + across);
        var n = Math.Clamp((int)(wide / (step * S)), 1, 12);
        var dark = Fade(Vg.Col(26, 12, 8, 96), strength);
        var light = Fade(Vg.Col(255, 208, 146, 40), strength);
        var brush = new Vg(dl, Vector2.Zero, 1);
        void Vein(Vector2 p, Vector2 c, Vector2 q, uint col, float thick) => brush.Stroke(p.X, p.Y, c.X, c.Y, q.X, q.Y, col, thick * S, 0.08f);
        for (var i = 0; i < n; i++)
        {
            // Cada veta es un surco: oscuro, más gordo por el medio, con un hilo de luz en el borde de abajo.
            var y = (i + 0.3f + (0.4f * Grain(seed, i))) * wide / n;
            var from = len * 0.34f * Grain(seed, 20 + i);
            var to = len * (1 - (0.34f * Grain(seed, 40 + i)));
            var bend = Math.Min(3.4f * S, wide / n * 0.5f) * (Grain(seed, 60 + i) > 0.5f ? 1 : -1);
            var mid = from + ((to - from) * (0.3f + (0.4f * Grain(seed, 140 + i))));
            var thick = 0.9f + (0.9f * Grain(seed, 160 + i));
            var under = upright ? new Vector2(1.2f * S, 0) : new Vector2(0, 1.2f * S);
            if (i % 2 == 0)
                Vein(At(from, y) + under, At(mid, y + bend) + under, At(to, y) + under, light, thick);
            Vein(At(from, y), At(mid, y + bend), At(to, y), dark, thick);
        }

        // Nudo de nogal kupo: con la forma de un pompón, con su tallito.
        if (len > 130 * S && wide > 30 * S)
        {
            var c = At(len * (0.62f + (0.3f * Grain(seed, 80))), wide * (0.36f + (0.26f * Grain(seed, 81))));
            var v = new Vg(dl, c, S);
            v.Ellipse(0, 0, 8.6f, 7.4f, 0, Fade(Vg.Col(24, 12, 6, 54), strength), 1);
            v.Curve(-1, 5.6f, -2.4f, 9, -7, 9.6f, Fade(Vg.Col(24, 12, 6, 96), strength), 1.3f);
            v.Circle(0, 0, 5.4f, Fade(Vg.Col(24, 12, 6, 62), strength), Fade(Vg.Col(24, 12, 6, 90), strength), 1);
            v.Arc(0, 0, 3.3f, 3.3f, 0.4f, 4.6f, Fade(Vg.Col(24, 12, 6, 104), strength), 1);
            v.Circle(-0.2f, 0, 1.1f, Fade(Vg.Col(20, 10, 5, 120), strength));
            v.Arc(0, 0, 5.4f, 5.4f, 3.6f, 5.4f, Fade(Vg.Col(255, 205, 140, 52), strength), 1);
        }
    }

    /// <summary>Marca tallada en un tablón: 0 = nuez kupo, 1 = alitas, 2 = cara de moogle. Muy suave, para no molestar a los textos.</summary>
    private static void Carve(ImDrawListPtr dl, Vector2 c, int kind)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            var v = new Vg(dl, c + (pass == 0 ? new Vector2(0, 1.1f * S) : Vector2.Zero), S * 1.05f);
            var line = pass == 0 ? Vg.Col(255, 196, 124, 40) : Vg.Col(16, 8, 4, 128);
            var fill = pass == 0 ? 0 : Vg.Col(16, 8, 4, 40);
            const float w = 1.3f;
            switch (kind)
            {
                case 0:
                    v.Poly(new Vector2[] { new(-7, -2), new(7, -2), new(5.6f, 5), new(0, 10), new(-5.6f, 5) }, fill, line, w);
                    v.Poly(new Vector2[] { new(-8.6f, -2), new(-6, -7), new(0, -9), new(6, -7), new(8.6f, -2) }, fill, line, w);
                    v.Curve(0, -9, 0.6f, -12, 3.4f, -12.4f, line, w);
                    v.Curve(-3.6f, 0.6f, -3.4f, 4, -1, 6.4f, line, 1);
                    break;
                case 1:
                    foreach (var s in stackalloc[] { -1f, 1f })
                    {
                        v.Curve(s * 3, 4, s * 4, -8, s * 17, -9, line, w);
                        v.Curve(s * 17, -9, s * 17, -4, s * 12.6f, -3.6f, line, w);
                        v.Curve(s * 14, -3.6f, s * 13, 0.6f, s * 9.4f, 0.8f, line, w);
                        v.Curve(s * 10.6f, 0.8f, s * 9, 5, s * 3, 4, line, w);
                    }

                    v.Circle(0, 0, 2.6f, fill, line, w);
                    break;
                default:
                    v.Poly(new Vector2[] { new(-7.4f, -2), new(-9, -9.4f), new(-3, -6.4f) }, fill, line, w);
                    v.Poly(new Vector2[] { new(7.4f, -2), new(9, -9.4f), new(3, -6.4f) }, fill, line, w);
                    v.Ellipse(0, 2, 9, 7.4f, fill, line, w);
                    v.Curve(0, -5.4f, 1, -9, 4, -11, line, w);
                    v.Circle(5.6f, -13, 2.8f, fill, line, w);
                    v.Curve(-5.4f, 1.4f, -4, 3.2f, -2.6f, 1.4f, line, 1.1f);
                    v.Curve(2.6f, 1.4f, 4, 3.2f, 5.4f, 1.4f, line, 1.1f);
                    v.Circle(0, 3.6f, 1.2f, line);
                    break;
            }
        }
    }

    /// <summary>Picado de la piedra: motitas claras y oscuras y, si la losa es grande, una grieta fina.</summary>
    private static void StoneGrain(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed, float strength = 1, bool crack = true)
    {
        var (w, h) = (b.X - a.X, b.Y - a.Y);
        if (w < 8 * S || h < 6 * S)
            return;
        var n = Math.Clamp((int)(w * h / (620 * S * S)), 2, 34);
        for (var i = 0; i < n; i++)
        {
            var p = a + new Vector2((0.03f + (0.94f * Grain(seed, i))) * w, (0.08f + (0.84f * Grain(seed, 100 + i))) * h);
            var r = (0.6f + (1.1f * Grain(seed, 200 + i))) * S;
            var col = i % 5 < 3 ? Vg.Col(12, 14, 20, 74) : Vg.Col(226, 232, 244, 46);
            dl.AddRectFilled(p, p + new Vector2(r * 1.7f, r), Fade(col, strength));
            if (i % 5 < 3)
                dl.AddRectFilled(p + new Vector2(0, r), p + new Vector2(r * 1.7f, r + (0.8f * S)), Fade(Vg.Col(226, 232, 244, 40), strength));
        }

        if (!crack || h < 26 * S || Grain(seed, 300) < 0.35f)
            return;
        var x = a.X + (w * (0.55f + (0.4f * Grain(seed, 301))));
        var down = Grain(seed, 302) > 0.5f;
        var y = down ? a.Y : b.Y;
        var dir = down ? 1 : -1;
        var long1 = Math.Min(h * 0.55f, 26 * S);
        Span<Vector2> pts = stackalloc Vector2[4];
        for (var i = 0; i < 4; i++)
            pts[i] = new Vector2(x + ((Grain(seed, 303 + i) - 0.5f) * 11 * S), y + (dir * long1 * i / 3f));
        for (var i = 0; i < 3; i++)
        {
            dl.AddLine(pts[i] + new Vector2(S, 0), pts[i + 1] + new Vector2(S, 0), Fade(Vg.Col(230, 236, 248, 40), strength), S);
            dl.AddLine(pts[i], pts[i + 1], Fade(Vg.Col(10, 12, 16, 150), strength), (1.5f - (i * 0.35f)) * S);
        }
    }

    /// <summary>
    /// Una pieza con volumen: tabla de madera o losa de piedra del color dado, con su canto iluminado arriba y en sombra abajo.
    /// </summary>
    public static void Plate(ImDrawListPtr dl, Vector2 a, Vector2 b, uint col, uint seed, uint edge = 0, float edgeWidth = 1.2f, float round = 6, float strength = 1, bool upright = false)
    {
        var look = HashCode.Combine(Look, col, seed, edge, edgeWidth, round, strength, upright);
        if (Stamp.Paste(dl, "plate", a, b - a, look))
            return;
        var mark = Stamp.Mark(dl);
        PlateNow(dl, a, b, col, seed, edge, edgeWidth, round, strength, upright);
        Stamp.Keep(dl, "plate", a, b - a, look, mark);
    }

    private static void PlateNow(ImDrawListPtr dl, Vector2 a, Vector2 b, uint col, uint seed, uint edge, float edgeWidth, float round, float strength, bool upright)
    {
        var (w, h) = (b.X - a.X, b.Y - a.Y);
        var r = Math.Min(round * S, Math.Min(w, h) / 2);
        var (near, far) = (new Vector2(0, 1.8f * S), new Vector2(0, 3.2f * S));
        var (top, low) = Classic
            ? (Vg.Mix(col, Vg.Col(206, 222, 250, (int)(col >> 24)), 0.13f), Vg.Darken(col, 0.3f))
            : (Vg.Mix(col, Vg.Col(255, 190, 112, (int)(col >> 24)), 0.16f), Vg.Darken(col, 0.3f));
        var (lit, dim) = (Fade(Vg.Lighten(col, 0.62f), 0.62f), Fade(Vg.Col(8, 4, 10, 118)));
        var cut = Math.Max(2.5f * S, r * 0.75f);

        // La luz de arriba: media pieza en las bajas, una franja en las altas.
        var glow = Math.Min(h * 0.46f, 20 * S);
        if (Classic)
        {
            StonePath(dl, a + far - new Vector2(0.6f * S, 0), b + far + new Vector2(0.6f * S, 0), cut, seed);
            dl.PathFillConvex(Fade(Vg.Col(0, 0, 0, 40)));
            StonePath(dl, a + near, b + near, cut, seed);
            dl.PathFillConvex(Fade(Vg.Col(0, 0, 0, 78)));
            var from = dl.VtxBuffer.Size;
            StonePath(dl, a, b, cut, seed);
            dl.PathFillConvex(White);
            Tint(dl, from, a.Y, b.Y, Fade(top), Fade(low));

            // Las grietas, solo en las losas anchas: en un botón cruzarían el texto.
            StoneGrain(dl, a, b, seed, strength, w > 230 * S);
            from = dl.VtxBuffer.Size;
            StonePath(dl, a + new Vector2(2 * S), new Vector2(b.X - (2 * S), a.Y + (2 * S) + glow), cut * 0.7f, seed);
            dl.PathFillConvex(White);
            Tint(dl, from, a.Y, a.Y + glow, Fade(Vg.Col(255, 255, 255, 30)), Vg.Col(255, 255, 255, 0));

            // Canto tallado: claro arriba y a la izquierda, oscuro abajo.
            from = dl.VtxBuffer.Size;
            StonePath(dl, a + new Vector2(1.7f * S), b - new Vector2(1.7f * S), cut * 0.85f, seed);
            dl.PathStroke(White, ImDrawFlags.Closed, 1.6f * S);
            Tint(dl, from, a.Y, b.Y, lit, dim);
            from = dl.VtxBuffer.Size;
            StonePath(dl, a, b, cut, seed);
            dl.PathStroke(White, ImDrawFlags.Closed, edgeWidth * S);
            Tint(dl, from, a.Y, b.Y, Fade(edge == 0 ? RimDark : Vg.Lighten(edge, 0.38f)), Fade(edge == 0 ? RimDark : Vg.Darken(edge, 0.26f)));
            return;
        }

        dl.AddRectFilled(a + far - new Vector2(0.6f * S, 0), b + far + new Vector2(0.6f * S, 0), Fade(Vg.Col(0, 0, 0, 40)), r);
        dl.AddRectFilled(a + near, b + near, Fade(Vg.Col(0, 0, 0, 78)), r);
        Fill(dl, a, b, r, Fade(top), Fade(low));
        var inset = new Vector2(3 * S, 2.5f * S);
        WoodGrain(dl, a + inset, b - inset, seed, strength, upright);
        Fill(dl, a + new Vector2(2 * S), new Vector2(b.X - (2 * S), a.Y + (2 * S) + glow), r * 0.8f, Fade(Vg.Col(255, 236, 206, 34)), Vg.Col(255, 236, 206, 0));
        Rim(dl, a + new Vector2(1.7f * S), b - new Vector2(1.7f * S), Math.Max(0, r - (1.5f * S)), 1.5f * S, lit, dim);
        Rim(dl, a, b, r, edgeWidth * S, Fade(edge == 0 ? RimDark : Vg.Lighten(edge, 0.38f)), Fade(edge == 0 ? RimDark : Vg.Darken(edge, 0.26f)));
    }

    /// <summary>Hueco tallado para un icono: fondo oscuro, sombra por dentro arriba y luz en el borde de abajo.</summary>
    public static void Slot(ImDrawListPtr dl, Vector2 a, Vector2 b, bool hovered = false, float round = 6, float k = 1)
    {
        var r = round * S * (Classic ? 0.5f : 1);
        var col = Classic ? (hovered ? Vg.Col(66, 71, 82, 235) : Vg.Col(38, 41, 49, 225)) : hovered ? Vg.Col(92, 63, 40, 235) : Vg.Col(50, 33, 22, 225);
        Fill(dl, a, b, r, Fade(Vg.Darken(col, 0.42f), k), Fade(Vg.Lighten(col, 0.07f), k));
        var i = new Vector2(1.6f * S);
        Rim(dl, a + i, b - i, Math.Max(0, r - (1.4f * S)), 2.4f * S, Fade(Vg.Col(0, 0, 0, 120), k), Fade(Vg.Col(255, 236, 206, 20), k));
        Rim(dl, a, b, r, 1.2f * S, Fade(RimDark, k), Fade(RimDark, k));
        dl.AddLine(new Vector2(a.X + r, b.Y + (0.6f * S)), new Vector2(b.X - r, b.Y + (0.6f * S)), Fade(RimLight, k), 1.1f * S);
    }

    /// <summary>Clavo de forja (madera) o remache (piedra).</summary>
    private static void Nail(ImDrawListPtr dl, Vector2 c, float r = 2.1f)
    {
        r *= S;
        dl.AddCircleFilled(c + new Vector2(0, 0.9f * S), r + (0.9f * S), Fade(Vg.Col(0, 0, 0, 96)), 12);
        dl.AddCircleFilled(c, r + (0.4f * S), Fade(Vg.Col(24, 16, 18, 220)), 12);
        Disc(dl, c, r - (0.1f * S), Fade(Classic ? Vg.Col(206, 214, 228) : Vg.Col(222, 184, 134)), Fade(Classic ? Vg.Col(78, 86, 102) : Vg.Col(92, 62, 46)));
        dl.AddCircleFilled(c - new Vector2(r * 0.26f, r * 0.34f), r * 0.32f, Fade(Vg.Col(255, 252, 244, 210)), 6);
    }

    /// <summary>Icono en un medallón con relieve, del color de su grupo.</summary>
    private static void IconMedal(ImDrawListPtr dl, FontAwesomeIcon icon, Vector2 c, float r, uint accent, bool on, bool hovered)
    {
        var fill = on ? accent : Vg.Mix(accent, Classic ? Vg.Col(44, 48, 56) : Vg.Col(58, 38, 26), hovered ? 0.38f : 0.58f);
        Enamel(dl, c, r, fill, 2 * S, on ? 1 : hovered ? 0.8f : 0.55f);
        RichIcon(dl, icon, c + new Vector2(0, 0.3f * S), r * 1.14f, on ? Vg.Col(255, 255, 255) : Vg.Lighten(accent, 0.6f));
    }

    /// <summary>Surco tallado de lado a lado, con un rombo en cada punta.</summary>
    private static void Groove(ImDrawListPtr dl, float x0, float x1, float y)
    {
        dl.AddLine(new Vector2(x0, y), new Vector2(x1, y), Fade(RimDark), 1.8f * S);
        dl.AddLine(new Vector2(x0, y + (1.5f * S)), new Vector2(x1, y + (1.5f * S)), Fade(RimLight), S);
        // Rombos tallados en cuatro caras, cada una con su luz.
        var (lit, low) = Metal;
        foreach (var x in stackalloc[] { x0 + (4 * S), x1 - (4 * S) })
        {
            var (w, h) = (4.4f * S, 3.4f * S);
            var (l, t, r, b, c) = (new Vector2(x - w, y), new Vector2(x, y - h), new Vector2(x + w, y), new Vector2(x, y + h), new Vector2(x, y));
            dl.AddQuadFilled(l - new Vector2(S, 0), t - new Vector2(0, S), r + new Vector2(S, 0), b + new Vector2(0, S), Fade(RimDark));
            dl.AddTriangleFilled(l, t, c, Fade(lit));
            dl.AddTriangleFilled(t, r, c, Fade(Vg.Mix(lit, low, 0.38f)));
            dl.AddTriangleFilled(l, c, b, Fade(Vg.Mix(lit, low, 0.62f)));
            dl.AddTriangleFilled(c, r, b, Fade(low));
        }
    }

    /// <summary>Separador tallado, de lado a lado.</summary>
    public static void Line()
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        ImGui.Dummy(new Vector2(0, 2 * S));
        // En los menús y ventanitas que se ajustan a su contenido manda la línea de siempre.
        if (w > 20 * S)
            Groove(ImGui.GetWindowDrawList(), p.X, p.X + w, p.Y + S);
    }

    // ---------------- Botones ----------------

    /// <summary>
    /// El botón de siempre, hecho tabla o losa. Sale del color de botón que haya puesto, así que los dorados salen dorados.
    /// </summary>
    public static bool Button(string label, Vector2 size = default)
    {
        var style = ImGui.GetStyle();
        var hash = label.IndexOf("##", StringComparison.Ordinal);
        var shown = hash >= 0 ? label[..hash] : label;
        var ts = ImGui.CalcTextSize(shown);
        var avail = ImGui.GetContentRegionAvail();
        size.X = size.X > 0 ? size.X : size.X < 0 ? Math.Max(4, avail.X + size.X) : ts.X + (style.FramePadding.X * 2);
        size.Y = size.Y > 0 ? size.Y : size.Y < 0 ? Math.Max(4, avail.Y + size.Y) : ts.Y + (style.FramePadding.Y * 2);
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(label, size);
        if (!ImGui.IsItemVisible())
            return clicked;
        var (hovered, held) = (ImGui.IsItemHovered(), ImGui.IsItemActive());
        var dl = ImGui.GetWindowDrawList();
        // Al pulsarlo se hunde un poco.
        var press = held && hovered ? new Vector2(0, S) : Vector2.Zero;
        ButtonPlate(dl, pos + press, pos + press + size, LabelSeed(label), hovered, held);
        if (shown.Length == 0)
            return clicked;
        var at = pos + press + new Vector2(Math.Max(style.FramePadding.X * 0.5f, (size.X - ts.X) / 2), (size.Y - ts.Y) / 2);
        var tight = ts.X > size.X;
        if (tight)
            dl.PushClipRect(pos, pos + size, true);
        dl.AddText(at + new Vector2(0, S), Fade(Vg.Col(0, 0, 0, 120)), shown);
        dl.AddText(at, ImGui.GetColorU32(ImGuiCol.Text), shown);
        if (tight)
            dl.PopClipRect();
        return clicked;
    }

    private static void ButtonPlate(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed, bool hovered, bool held)
    {
        var col = ImGui.ColorConvertFloat4ToU32(ImGui.GetStyle().Colors[(int)(held && hovered ? ImGuiCol.ButtonActive : hovered ? ImGuiCol.ButtonHovered : ImGuiCol.Button)]);
        if ((col >> 24) < 40)
        {
            // Botones casi transparentes: solo el hueco.
            Slot(dl, a, b, hovered);
            return;
        }

        Plate(dl, a, b, col, seed, hovered ? ChosenEdge : 0, hovered ? 1.4f : 1.1f, 6, 0.8f);
    }

    // ---------------- Fondo de las ventanas ----------------

    /// <summary>
    /// Fondo de una ventana: pared de tablones o de sillares y un marco con cantoneras. Llamar lo primero, al empezar a dibujarla.
    /// </summary>
    public static void WindowBack()
    {
        var dl = ImGui.GetWindowDrawList();
        var a = ImGui.GetWindowPos();
        var b = a + ImGui.GetWindowSize();
        var bar = ImGui.GetWindowContentRegionMin().Y - ImGui.GetStyle().WindowPadding.Y + ImGui.GetScrollY();
        dl.PushClipRect(a, b, false);
        var from = dl.VtxBuffer.Size;
        var top = new Vector2(a.X, a.Y + bar);
        var seed = 11u;
        var look = Look;
        Wall(dl, top, b, seed);
        if (!Stamp.Paste(dl, "back", top, b - top, look))
        {
            var mark = Stamp.Mark(dl);
            WindowFrame(dl, top, b);
            Stamp.Keep(dl, "back", top, b - top, look, mark);
        }

        Veil(dl, from, 1 - Transparency);
        dl.PopClipRect();
    }

    /// <summary>La pared de detrás, a franjas de unas cuantas filas: cada franja se dibuja una vez y después se copia.</summary>
    private static void Wall(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed)
    {
        const int rows = 6;
        var tall = (Classic ? 54 : 62) * rows * S;
        for (var i = 0; a.Y + (i * tall) < b.Y; i++)
        {
            var (p, q) = (new Vector2(a.X, a.Y + (i * tall)), new Vector2(b.X, Math.Min(b.Y, a.Y + ((i + 1) * tall))));
            var look = HashCode.Combine(Look, seed, i);
            if (Stamp.Paste(dl, "wall", p, q - p, look))
                continue;
            var mark = Stamp.Mark(dl);
            if (Classic)
                Masonry(dl, p, q, seed, i * rows);
            else
                Planks(dl, p, q, seed, i * rows);
            Stamp.Keep(dl, "wall", p, q - p, look, mark);
        }
    }

    /// <summary>Rectángulo que se funde de lado a lado.</summary>
    private static void Across(ImDrawListPtr dl, Vector2 a, Vector2 b, uint left, uint right) => dl.AddRectFilledMultiColor(a, b, left, right, right, left);

    private static void Down(ImDrawListPtr dl, Vector2 a, Vector2 b, uint top, uint low) => dl.AddRectFilledMultiColor(a, b, top, top, low, low);

    /// <summary>Lo que cambia el aspecto de una pieza fija: el estilo y la escala.</summary>
    private static int Look => HashCode.Combine(Classic, S, ImGui.GetStyle().Alpha, ImGui.GetStyle().WindowPadding.X);

    /// <summary>Tablero opaco para una ventanita encima de las demás: madera o piedra, con su marco.</summary>
    public static void Board(ImDrawListPtr dl, Vector2 a, Vector2 b)
    {
        dl.AddRectFilled(a + (new Vector2(0, 5) * S), b + (new Vector2(0, 7) * S), Vg.Col(0, 0, 0, 110), 8 * S);
        dl.AddRectFilled(a, b, Classic ? Vg.Col(38, 41, 50) : Vg.Col(58, 37, 26));
        Wall(dl, a, b, 23);
        WindowFrame(dl, a, b);
    }

    /// <summary>Aclara todo lo dibujado desde el vértice <paramref name="from"/>: el fondo y los paneles con <see cref="Transparency"/>.</summary>
    private static unsafe void Veil(ImDrawListPtr dl, int from, float k)
    {
        if (k >= 0.999f)
            return;
        var v = (ImDrawVert*)dl.VtxBuffer.Data;
        for (var i = from; i < dl.VtxBuffer.Size; i++)
            v[i].Col = Vg.WithAlpha(v[i].Col, k);
    }

    /// <summary>Los paneles y las tarjetas se aclaran menos que la pared, para que los textos se sigan leyendo.</summary>
    private static float PanelVeil => 1 - (Transparency * 0.6f);

    /// <summary>Pared de tablones: cada fila con sus juntas a distinta altura, sus clavos y sus vetas.</summary>
    private static void Planks(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed, int row)
    {
        var tall = 62 * S;
        for (var y = a.Y; y < b.Y - 0.5f; y += tall, row++)
        {
            var end = Math.Min(b.Y, y + tall);
            var x = a.X - (340 * S * Grain(seed, row));
            for (var k = 0; x < b.X; k++)
            {
                var id = (uint)((row * 41) + k) + seed;
                var w = (300 + (240 * Grain(id, 3))) * S;
                var (p, q) = (new Vector2(Math.Max(a.X, x), y), new Vector2(Math.Min(b.X, x + w), end));
                x += w;
                if (q.X <= a.X)
                    continue;
                // Cada tablón tiene su tono, la luz en el canto de arriba y la sombra en el de abajo.
                var tone = Grain(id, 5);
                Down(dl, p, q, Vg.Col(172, 98, 54, 50 + (int)(34 * tone)), Vg.Col(104, 52, 34, 26 + (int)(30 * tone)));
                WoodGrain(dl, p + new Vector2(6 * S, 5 * S), q - new Vector2(6 * S, 5 * S), id, 0.62f, false, 13);
                Down(dl, p, new Vector2(q.X, p.Y + (2.2f * S)), Vg.Col(255, 206, 140, 52), Vg.Col(255, 206, 140, 0));
                Down(dl, new Vector2(p.X, q.Y - (7 * S)), q, Vg.Col(10, 4, 6, 0), Vg.Col(10, 4, 6, 104));
                Across(dl, p, new Vector2(p.X + (2.4f * S), q.Y), Vg.Col(255, 206, 140, 34), Vg.Col(255, 206, 140, 0));
                Across(dl, new Vector2(q.X - (5 * S), p.Y), q, Vg.Col(10, 4, 6, 0), Vg.Col(10, 4, 6, 84));
                // Uno de cada tres tablones lleva algo tallado: una nuez, unas alitas o una cara de moogle.
                if (Grain(id, 11) > 0.66f && w > 330 * S)
                {
                    var at = new Vector2(x - (w * (0.22f + (0.3f * Grain(id, 12)))), y + (tall / 2));
                    if (at.X > a.X + (24 * S) && at.X < b.X - (24 * S) && at.Y < b.Y - (18 * S))
                        Carve(dl, at, (int)(Grain(id, 13) * 2.99f));
                }

                if (q.X < b.X)
                {
                    dl.AddLine(new Vector2(q.X, p.Y), new Vector2(q.X, q.Y), Vg.Col(12, 7, 4, 150), 1.6f * S);
                    foreach (var dy in stackalloc[] { 0.24f, 0.76f })
                    {
                        if (p.Y + (tall * dy) > q.Y - (4 * S))
                            continue;
                        Iron(dl, new Vector2(q.X - (8 * S), p.Y + (tall * dy)));
                        Iron(dl, new Vector2(q.X + (8 * S), p.Y + (tall * dy)));
                    }
                }
            }

            dl.AddLine(new Vector2(a.X, end), new Vector2(b.X, end), Vg.Col(12, 5, 5, 170), 1.8f * S);
        }
    }

    /// <summary>Clavo viejo de la pared: hierro apagado, para que no llame la atención detrás de los textos.</summary>
    private static void Iron(ImDrawListPtr dl, Vector2 c)
    {
        dl.AddCircleFilled(c + new Vector2(0, 0.6f * S), 2.5f * S, Vg.Col(8, 4, 6, 120), 10);
        Disc(dl, c, 1.8f * S, Vg.Col(120, 92, 78, 220), Vg.Col(36, 24, 24, 230));
    }

    /// <summary>Muro de sillares: hiladas a matajunta, cada piedra con su tono.</summary>
    private static void Masonry(ImDrawListPtr dl, Vector2 a, Vector2 b, uint seed, int row)
    {
        var tall = 54 * S;
        for (var y = a.Y; y < b.Y - 0.5f; y += tall, row++)
        {
            var end = Math.Min(b.Y, y + tall);
            var x = a.X - (row % 2 == 0 ? 0 : 66 * S) - (30 * S * Grain(seed, row));
            for (var k = 0; x < b.X; k++)
            {
                var id = (uint)((row * 53) + k) + seed;
                var w = (100 + (62 * Grain(id, 3))) * S;
                var (p, q) = (new Vector2(Math.Max(a.X, x), y), new Vector2(Math.Min(b.X, x + w), end));
                x += w;
                if (q.X <= a.X + S)
                    continue;
                var tone = Grain(id, 5);
                // La junta, hundida, y la piedra con sus cuatro cantos: dos a la luz y dos a la sombra.
                dl.AddRectFilled(p, q, Vg.Col(6, 7, 12, 128));
                var (g, e) = (1.3f * S, 3.2f * S);
                (p, q) = (p + new Vector2(g), q - new Vector2(g));
                if (q.X - p.X < 3 * e || q.Y - p.Y < 3 * e)
                    continue;
                Down(dl, p, q, Vg.Col(148, 162, 192, 34 + (int)(42 * tone)), Vg.Col(92, 98, 122, 16 + (int)(30 * tone)));
                var (shine, shade) = (Vg.Col(226, 236, 255, 46), Vg.Col(4, 4, 12, 92));
                Down(dl, p, new Vector2(q.X, p.Y + e), shine, shine & 0x00FFFFFF);
                Across(dl, p, new Vector2(p.X + e, q.Y), Vg.WithAlpha(shine, 0.6f), shine & 0x00FFFFFF);
                Down(dl, new Vector2(p.X, q.Y - (e * 1.8f)), q, shade & 0x00FFFFFF, shade);
                Across(dl, new Vector2(q.X - (e * 1.3f), p.Y), q, shade & 0x00FFFFFF, Vg.WithAlpha(shade, 0.7f));
                if (Grain(id, 6) > 0.45f)
                    StoneGrain(dl, p + new Vector2(4 * S), q - new Vector2(4 * S), id, 0.6f, Grain(id, 7) > 0.72f);

                // Alguna esquina, mellada.
                if (Grain(id, 14) > 0.6f)
                {
                    var n = (4 + (5 * Grain(id, 15))) * S;
                    var left = Grain(id, 16) > 0.5f;
                    var corner = new Vector2(left ? p.X : q.X, q.Y);
                    dl.AddTriangleFilled(corner, corner + new Vector2(left ? n : -n, 0), corner - new Vector2(0, n * 0.8f), Vg.Col(18, 20, 28, 210));
                    dl.AddLine(corner + new Vector2(left ? n : -n, 0), corner - new Vector2(0, n * 0.8f), Vg.Col(214, 226, 250, 54), S);
                }

                // Musgo en una de cada cinco juntas, más apagado que el de los cantos: aquí encima van textos.
                if (row > 0 && Grain(id, 8) > 0.88f && q.X - p.X > 50 * S)
                    Moss(dl, new Vector2(p.X + ((q.X - p.X) * (0.25f + (0.5f * Grain(id, 9)))), p.Y), (18 + (24 * Grain(id, 10))) * S, id, true, 0.3f);
            }

        }
    }

    /// <summary>Marco de la ventana: listones con cantoneras de latón, o piedra labrada con musgo en las esquinas de abajo.</summary>
    private static void WindowFrame(ImDrawListPtr dl, Vector2 a, Vector2 b)
    {
        var w = Math.Min(5.5f * S, ImGui.GetStyle().WindowPadding.X * 0.8f);
        var col = BeamColor;
        // Cada listón, redondeado: luz por el lado de arriba o de la izquierda y sombra por el otro.
        var (hi, lo) = (Vg.Lighten(col, 0.24f), Vg.Darken(col, 0.36f));
        Down(dl, a, new Vector2(b.X, a.Y + (w * 0.6f)), hi, lo);
        Across(dl, a, new Vector2(a.X + w, b.Y), hi, lo);
        Across(dl, new Vector2(b.X - w, a.Y), b, hi, lo);
        Down(dl, new Vector2(a.X, b.Y - w), b, hi, lo);
        var (p, q) = (new Vector2(a.X + w, a.Y + (w * 0.6f)), b - new Vector2(w));
        dl.AddRect(p, q, RimDark, 0, ImDrawFlags.None, 1.4f * S);
        dl.AddLine(new Vector2(a.X + S, a.Y), new Vector2(a.X + S, b.Y), RimLight, S);
        dl.AddLine(new Vector2(p.X, q.Y + (1.4f * S)), new Vector2(q.X, q.Y + (1.4f * S)), RimLight, S);
        dl.AddLine(new Vector2(q.X + (1.4f * S), p.Y), new Vector2(q.X + (1.4f * S), q.Y), RimLight, S);

        if (Classic)
        {
            // Juntas del marco cada cierto tramo.
            for (var y = a.Y + (96 * S); y < b.Y - (60 * S); y += 118 * S)
            {
                dl.AddLine(new Vector2(a.X, y), new Vector2(a.X + w, y), RimDark, 1.4f * S);
                dl.AddLine(new Vector2(b.X - w, y + (30 * S)), new Vector2(b.X, y + (30 * S)), RimDark, 1.4f * S);
            }

            for (var x = a.X + (110 * S); x < b.X - (60 * S); x += 142 * S)
                dl.AddLine(new Vector2(x, b.Y - w), new Vector2(x, b.Y), RimDark, 1.4f * S);
            MossCorner(dl, new Vector2(a.X, b.Y), 1, 3);
            MossCorner(dl, b, -1, 8);
            return;
        }

        var arm = 26 * S;
        foreach (var (c, sx, sy) in stackalloc[] { (new Vector2(a.X, b.Y), 1f, -1f), (b, -1f, -1f) })
        {
            var (iron, rust) = Metal;
            var t = sy > 0 ? w * 0.6f : w;
            var (h0, h1) = (c, c + new Vector2(sx * arm, sy * t));
            var (v0, v1) = (c, c + new Vector2(sx * w, sy * arm));
            Across(dl, Vector2.Min(v0, v1), Vector2.Max(v0, v1), iron, rust);
            Down(dl, Vector2.Min(h0, h1), Vector2.Max(h0, h1), iron, rust);
            dl.AddLine(new Vector2(c.X + (sx * arm), c.Y), new Vector2(c.X + (sx * arm), c.Y + (sy * t)), RimDark, 1.2f * S);
            dl.AddLine(new Vector2(c.X, c.Y + (sy * arm)), new Vector2(c.X + (sx * w), c.Y + (sy * arm)), RimDark, 1.2f * S);
            Nail(dl, c + new Vector2(sx * w * 0.5f, sy * arm * 0.72f), 1.3f);
            Nail(dl, c + new Vector2(sx * arm * 0.72f, sy * t * 0.5f), 1.3f);
        }
    }

    /// <summary>
    /// Mata de musgo que crece sobre una junta o un canto, de <paramref name="width"/> de ancho; con <paramref name="hang"/> le cuelgan hebras.
    /// </summary>
    private static void Moss(ImDrawListPtr dl, Vector2 c, float width, uint seed, bool hang = false, float k = 1)
    {
        var n = Math.Clamp((int)(width / (2.7f * S)), 5, 22);
        // Lo que cuelga: tallitos con hojas a los dos lados.
        for (var i = 0; hang && i < n; i++)
        {
            if (Grain(seed, 120 + i) < 0.62f)
                continue;
            var x = ((((i + 0.5f) / n * 2) - 1) * width * 0.44f) + c.X;
            var len = (6 + (9 * Grain(seed, 160 + i))) * S;
            var sway = (Grain(seed, 180 + i) - 0.5f) * 5 * S;
            dl.AddBezierQuadratic(new Vector2(x, c.Y), new Vector2(x + sway, c.Y + (len * 0.5f)), new Vector2(x + (sway * 0.6f), c.Y + len), Vg.Col(48, 70, 38, (int)(235 * k)), 1.2f * S, 5);
            for (var j = 0; j < 4; j++)
            {
                var f = (j + 1) / 4f;
                var at = new Vector2(x + (sway * f * (1.6f - f)), c.Y + (len * f));
                Leaf(dl, at, j % 2 == 0 ? 0.5f : 2.6f, (4.4f - (f * 1.6f)) * S, Green(seed, (i * 5) + j), k);
            }
        }

        // La mata: hojitas en abanico, las de detrás en sombra y las de delante a la luz.
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < n; i++)
            {
                var t = ((i + 0.5f) / n * 2) - 1;
                var big = 1 - (t * t * 0.6f);
                var p = c + new Vector2((t * width / 2) + ((Grain(seed, 40 + i) - 0.5f) * 3 * S), (1.4f - (pass * 0.9f)) * S);
                var turn = (-MathF.PI / 2) + (t * 0.9f) + ((Grain(seed, i + (pass * 30)) - 0.5f) * 1.7f);
                var len = (4.2f + (3.2f * big * (0.4f + (0.6f * Grain(seed, 80 + i))))) * S * (pass == 0 ? 1.12f : 0.9f);
                Leaf(dl, p, turn, len, pass == 0 ? Vg.Col(44, 66, 38) : Green(seed, 60 + i), k);
            }
        }

        // Alguna florecilla blanca en las matas grandes.
        if (width > 26 * S && Grain(seed, 200) > 0.5f)
            Flower(dl, c + new Vector2((Grain(seed, 201) - 0.5f) * width * 0.6f, -2.6f * S), k);
    }

    private static void Flower(ImDrawListPtr dl, Vector2 c, float k)
    {
        for (var i = 0; i < 5; i++)
        {
            var (s, o) = MathF.SinCos(i * MathF.Tau / 5);
            dl.AddCircleFilled(c + (new Vector2(o, s) * 1.6f * S), 1.25f * S, Vg.Col(244, 246, 250, (int)(255 * k)), 6);
        }

        dl.AddCircleFilled(c, S, Vg.Col(246, 200, 82, (int)(255 * k)), 6);
    }

    /// <summary>Musgo que sube por una esquina de abajo de un panel.</summary>
    private static void MossCorner(ImDrawListPtr dl, Vector2 corner, float side, uint seed, float size = 1)
    {
        for (var i = 5; i >= 1; i--)
        {
            var c = corner + new Vector2(side * 1.4f * S, -(1 + (i * 5.2f * size)) * S);
            var len = (7.4f - (i * 0.7f)) * S;
            var fwd = side > 0 ? 0 : MathF.PI;
            Leaf(dl, c, fwd - (side * 0.95f), len * 1.05f, Vg.Col(44, 66, 38));
            Leaf(dl, c + new Vector2(0, 1.6f * S), fwd + (side * 0.35f), len, Green(seed, i));
            Leaf(dl, c - new Vector2(0, 1.4f * S), fwd - (side * (0.5f + (0.5f * Grain(seed, 20 + i)))), len * 0.82f, Green(seed, 9 + i));
        }

        Moss(dl, corner + new Vector2(side * 21 * size * S, -2.5f * S), 40 * size * S, seed + 3);
    }

    /// <summary>Ramita de hiedra que trepa desde una esquina de abajo.</summary>
    private static void Ivy(ImDrawListPtr dl, Vector2 corner, float side)
    {
        var v = new Vg(dl, corner, S);
        var stem = Vg.Col(70, 74, 38);
        v.Curve(side * 26, -1, side * 5, -2, side * 4, -30, stem, 1.8f);
        v.Curve(side * 4, -30, side * 4, -40, side * 9, -46, stem, 1.4f);
        foreach (var (x, y, turn, r) in stackalloc[] { (25f, -4f, 1.9f, 4.4f), (17f, -7f, -0.4f, 5.2f), (10f, -4f, 2.4f, 4.6f), (9f, -14f, 0.7f, 5.6f), (3f, -20f, -1.1f, 4.6f), (8f, -27f, 0.9f, 4.8f), (3f, -34f, -0.8f, 4.2f), (10f, -46f, 0.6f, 3.8f) })
        {
            var leaf = v.At(new Vector2(side * x, y), side * turn);
            leaf.Poly(new Vector2[] { new(0, r * 0.7f), new(-r * 0.95f, r * 0.2f), new(-r * 0.6f, -r * 0.4f), new(0, -r * 1.15f), new(r * 0.6f, -r * 0.4f), new(r * 0.95f, r * 0.2f) }, Vg.Col(92, 128, 58), Vg.Col(38, 50, 24), 1.1f);
            leaf.Line(0, r * 0.6f, 0, -r * 0.8f, Vg.Col(154, 186, 98), 0.9f);
        }

        // Y dos nueces kupo colgando.
        foreach (var (x, y) in stackalloc[] { (14f, -12f), (7f, -38f) })
        {
            var n = v.At(new Vector2(side * x, y), side * 0.2f, 0.62f);
            n.Poly(new Vector2[] { new(-5, -1), new(5, -1), new(4.4f, 4), new(0, 8), new(-4.4f, 4) }, Vg.Col(206, 132, 72), Vg.Col(60, 32, 18), 1.6f);
            n.Poly(new Vector2[] { new(-6, -1), new(-4.4f, -5), new(0, -6.4f), new(4.4f, -5), new(6, -1) }, Vg.Col(134, 82, 48), Vg.Col(60, 32, 18), 1.6f);
            n.Line(-2.4f, 1, -2, 3.6f, Vg.Col(255, 206, 140), 1.4f);
        }
    }

    // ---------------- Cabecera y adornos ----------------

    private static readonly Dictionary<string, float> BeamHeights = new();

    /// <summary>
    /// Viga (o dintel) detrás de una cabecera. Se llama antes de dibujarla y se cierra con <see cref="BeamEnd"/>: el alto es el que ocupó
    /// en el fotograma anterior, así que crece sola si los textos bajan de línea.
    /// </summary>
    public static void BeamStart(string id)
    {
        if (!BeamHeights.TryGetValue(id, out var h) || h <= 0)
            return;
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        var (a, b) = (p - new Vector2(3 * S, 3 * S), p + new Vector2(w + (3 * S), h + (3 * S)));
        var from = dl.VtxBuffer.Size;
        Plate(dl, a, b, PanelColor, 5, 0, 1.4f, 7);
        Veil(dl, from, PanelVeil);
        if (!Classic)
            return;
        Moss(dl, new Vector2(a.X + (w * 0.31f), b.Y), 34 * S, 21, true);
        Moss(dl, new Vector2(a.X + (w * 0.72f), b.Y), 24 * S, 34, true);
    }

    public static void BeamEnd(string id, float startY)
    {
        BeamHeights[id] = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y - startY;
        ImGui.Dummy(new Vector2(0, 2 * S));
    }

    /// <summary>Letra grande y nítida para el cartel del nombre (null mientras no esté lista: entonces se agranda la normal).</summary>
    public static Func<IDisposable?>? TitleFont { get; set; }

    /// <summary>Hasta dónde llega la letra grande: latinas con tildes. Un nombre con otras letras usa la normal, agrandada.</summary>
    private static bool LatinOnly(string text)
    {
        foreach (var c in text)
        {
            if (c > 0x24F)
                return false;
        }

        return true;
    }

    private const float SignPad = 15;

    /// <summary>Ancho del cartel con ese nombre.</summary>
    public static float SignWidth(string text) => SignText(text, null).X + (SignPad * 2 * S);

    /// <summary>Mide el nombre con la letra del cartel y, si se le da dónde, lo escribe en oro con relieve.</summary>
    private static unsafe Vector2 SignText(string text, Vector2? center)
    {
        using var font = LatinOnly(text) ? TitleFont?.Invoke() : null;
        if (font == null)
            ImGui.SetWindowFontScale(1.3f);
        var size = ImGui.CalcTextSize(text);
        if (center is { } c)
        {
            var dl = ImGui.GetWindowDrawList();
            var at = c - (size / 2);
            at = new Vector2(MathF.Round(at.X), MathF.Round(at.Y));
            var ink = Classic ? Vg.Col(22, 24, 30) : Vg.Col(48, 24, 12);
            for (var i = 0; i < 8; i++)
            {
                var (s, k) = MathF.SinCos(i * MathF.Tau / 8);
                dl.AddText(at + (new Vector2(k, s) * 1.5f * S), ink, text);
            }

            dl.AddText(at + new Vector2(0, 2.4f * S), ink, text);

            // Las letras van de crema (arriba) a oro (abajo), como si les diera la luz.
            var from = dl.VtxBuffer.Size;
            dl.AddText(at, Vg.Col(255, 255, 255), text);
            var p = (ImDrawVert*)dl.VtxBuffer.Data;
            for (var i = from; i < dl.VtxBuffer.Size; i++)
            {
                var g = Math.Clamp((p[i].Pos.Y - at.Y - (size.Y * 0.2f)) / (size.Y * 0.62f), 0, 1);
                p[i].Col = Vg.Mix(Vg.Col(255, 250, 214), Vg.Col(250, 184, 74), g);
            }
        }

        if (font == null)
            ImGui.SetWindowFontScale(1f);
        return size;
    }

    /// <summary>
    /// El nombre del moogle en su cartel: una tabla barnizada (o una losa) con marco de latón, colgada de la cabecera, con un pompón.
    /// Ocupa el alto de un botón y asoma un poco por arriba y por abajo.
    /// </summary>
    public static void NameSign(string text)
    {
        var h = ImGui.GetFrameHeight();
        var size = new Vector2(SignWidth(text), h);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        if (!ImGui.IsItemVisible())
            return;
        var dl = ImGui.GetWindowDrawList();
        var (a, b) = (pos - new Vector2(0, 2.5f * S), pos + size + new Vector2(0, 4 * S));
        var mid = (a.Y + b.Y) / 2;
        var cut = 6.5f * S;
        var fill = Classic ? Vg.Col(98, 106, 121) : Vg.Col(150, 92, 54);
        var brass = Classic ? Vg.Col(178, 187, 202) : Vg.Col(226, 164, 78);

        // Tabla con las puntas en cola de golondrina: sombra, marco y centro.
        void Shape(Vector2 p, Vector2 q, float notch, uint col)
        {
            var m = (p.Y + q.Y) / 2;
            dl.AddQuadFilled(p, new Vector2(q.X, p.Y), new Vector2(q.X - notch, m), new Vector2(p.X + notch, m), col);
            dl.AddQuadFilled(new Vector2(p.X + notch, m), new Vector2(q.X - notch, m), q, new Vector2(p.X, q.Y), col);
        }

        void Edge(Vector2 p, Vector2 q, float notch, uint col, float w)
        {
            var m = (p.Y + q.Y) / 2;
            dl.PathLineTo(p);
            dl.PathLineTo(new Vector2(q.X, p.Y));
            dl.PathLineTo(new Vector2(q.X - notch, m));
            dl.PathLineTo(q);
            dl.PathLineTo(new Vector2(p.X, q.Y));
            dl.PathLineTo(new Vector2(p.X + notch, m));
            dl.PathStroke(col, ImDrawFlags.Closed, w * S);
        }

        Shape(a + new Vector2(0, 3.4f * S), b + new Vector2(0, 3.4f * S), cut, Vg.Col(0, 0, 0, 56));
        Shape(a + new Vector2(0, 2 * S), b + new Vector2(0, 2 * S), cut, Vg.Col(0, 0, 0, 100));
        var from = dl.VtxBuffer.Size;
        Shape(a, b, cut, White);
        Tint(dl, from, a.Y, b.Y, Vg.Lighten(fill, 0.2f), Vg.Darken(fill, 0.34f));
        var (i0, i1) = (a + new Vector2(cut + (3 * S), 3 * S), b - new Vector2(cut + (3 * S), 3 * S));
        if (Classic)
            StoneGrain(dl, i0, i1, 9, 0.8f, false);
        else
            WoodGrain(dl, i0, i1, 9, 0.8f);
        Edge(a, b, cut, RimDark, 3.4f);
        from = dl.VtxBuffer.Size;
        Edge(a + new Vector2(S, S), b - new Vector2(S, S), cut, White, 1.7f);
        Tint(dl, from, a.Y, b.Y, Vg.Lighten(brass, 0.45f), Vg.Darken(brass, 0.24f));
        SignText(text, new Vector2((a.X + b.X) / 2, mid));

        // Pompón rojo arriba a la izquierda y, en la piedra, una mata de musgo.
        var v = new Vg(dl, new Vector2(a.X + (9 * S), a.Y + (2 * S)), S);
        v.Circle(0, 0, 4.4f, Vg.Col(222, 62, 74), RimDark, 1.2f);
        v.Circle(-0.4f, -0.5f, 3.3f, Vg.Col(246, 96, 104));
        v.Circle(-1.3f, -1.5f, 1.1f, Vg.Col(255, 220, 216));
        Nail(dl, new Vector2(b.X - (9 * S), a.Y + (5 * S)), 1.5f);
        if (Classic)
            Moss(dl, new Vector2(b.X - (30 * S), b.Y - (0.5f * S)), 26 * S, 77, true);
    }

    /// <summary>Marco de un cuadro alrededor de una escena (por dentro de su borde).</summary>
    public static void PictureFrame(ImDrawListPtr dl, Vector2 a, Vector2 b)
    {
        var r = (Classic ? 1.5f : 3) * S;
        // Dos medias cañas: la de fuera mira a la luz y la de dentro, a la sombra.
        var col = BeamColor;
        Rim(dl, a + new Vector2(1.4f * S), b - new Vector2(1.4f * S), r, 2.8f * S, Vg.Lighten(col, 0.34f), Vg.Darken(col, 0.3f));
        Rim(dl, a + new Vector2(3.4f * S), b - new Vector2(3.4f * S), r, 1.4f * S, Vg.Darken(col, 0.5f), Vg.Lighten(col, 0.3f));
        dl.AddRect(a, b, RimDark, r, ImDrawFlags.None, 1.2f * S);
        dl.AddRect(a + new Vector2(4.4f * S), b - new Vector2(4.4f * S), Vg.Col(16, 8, 10, 170), r, ImDrawFlags.None, 1.1f * S);
        var c = 8.5f * S;
        var (lit, low) = Metal;
        foreach (var p in stackalloc[] { a, new Vector2(b.X - c, a.Y), new Vector2(a.X, b.Y - c), b - new Vector2(c) })
        {
            dl.AddRectFilled(p - new Vector2(0.6f * S), p + new Vector2(c + (0.6f * S)), RimDark, 2.4f * S);
            Fill(dl, p, p + new Vector2(c), 2 * S, lit, low);
            Rim(dl, p + new Vector2(1.6f * S), p + new Vector2(c - (1.6f * S)), S, S, Vg.WithAlpha(low, 0.8f), Vg.WithAlpha(lit, 0.8f));
            Nail(dl, p + new Vector2(c / 2), 1.2f);
        }

        if (Classic)
            MossCorner(dl, new Vector2(a.X, b.Y + S), 1, 14, 0.7f);
    }

    /// <summary>Moogle tallado en el hueco que queda libre debajo del menú. <paramref name="size"/>: ancho del relieve.</summary>
    private static void Carving(ImDrawListPtr dl, Vector2 center, float size)
    {
        var k = size / 60f;
        var (box, look) = (new Vector2(size), Look);
        if (Stamp.Paste(dl, "carving", center, box, look))
            return;
        var mark = Stamp.Mark(dl);
        for (var pass = 0; pass < 2; pass++)
        {
            // Dos pasadas: la luz un píxel más abajo y el surco oscuro encima.
            var v = new Vg(dl, center + (pass == 0 ? new Vector2(0, 1.4f * S) : Vector2.Zero), k);
            var line = pass == 0 ? RimLight : Classic ? Vg.Col(24, 27, 33, 215) : Vg.Col(38, 22, 13, 215);
            var fill = pass == 0 ? 0 : Classic ? Vg.Col(20, 22, 28, 60) : Vg.Col(30, 16, 8, 64);
            const float w = 1.7f;
            v.Poly(new Vector2[] { new(-17, -3), new(-21, -19), new(-7, -12) }, fill, line, w);
            v.Poly(new Vector2[] { new(17, -3), new(21, -19), new(7, -12) }, fill, line, w);
            v.Ellipse(0, 4, 20, 16, fill, line, w);
            v.Curve(0, -12, 2, -20, 8, -24, line, w);
            v.Circle(12, -28, 6.4f, fill, line, w);
            v.Curve(-12, 3, -8.5f, 7, -5, 3, line, w);
            v.Curve(5, 3, 8.5f, 7, 12, 3, line, w);
            v.Ellipse(0, 8, 3, 2.3f, pass == 0 ? 0 : line, line, 1);
            v.Curve(-4, 12.5f, 0, 15.5f, 4, 12.5f, line, 1.4f);
            // Ramas de laurel a los lados.
            foreach (var s in stackalloc[] { -1f, 1f })
            {
                v.Curve(s * 6, 28, s * 24, 26, s * 29, 6, line, 1.3f);
                for (var i = 0; i < 4; i++)
                    v.Ellipse(s * (13 + (i * 5)), 28 - (i * i * 1.7f) - (i * 1.1f), 3.4f, 1.7f, fill, line, 1.1f);
            }
        }

        Stamp.Keep(dl, "carving", center, box, look, mark);
    }
}
