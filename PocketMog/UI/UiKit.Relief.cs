using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace PocketMog.UI;

/// <summary>El volumen de la interfaz: degradados que siguen la forma, cantos, metal, esmalte y hojas.</summary>
public static partial class UiKit
{
    private const uint White = 0xFFFFFFFF;

    /// <summary>El metal de los adornos: latón en la madera y acero en la piedra, donde le da la luz y donde no.</summary>
    private static (uint Lit, uint Low) Metal => Classic ? (Vg.Col(232, 238, 248), Vg.Col(98, 106, 122)) : (Vg.Col(255, 228, 154), Vg.Col(160, 96, 42));

    /// <summary>
    /// Tiñe de arriba abajo lo dibujado desde el vértice <paramref name="from"/>. Lo que hubiera de transparente lo sigue siendo,
    /// así que el degradado respeta las esquinas redondas y los bordes suaves.
    /// </summary>
    internal static unsafe void Tint(ImDrawListPtr dl, int from, float y0, float y1, uint top, uint low)
    {
        var v = (ImDrawVert*)dl.VtxBuffer.Data;
        var span = MathF.Max(0.5f, y1 - y0);
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            var c = Vg.Mix(top, low, (v[i].Pos.Y - y0) / span);
            v[i].Col = (c & 0x00FFFFFF) | ((c >> 24) * (v[i].Col >> 24) / 255 << 24);
        }
    }

    /// <summary>Rectángulo redondeado con degradado.</summary>
    internal static void Fill(ImDrawListPtr dl, Vector2 a, Vector2 b, float round, uint top, uint low, ImDrawFlags corners = ImDrawFlags.None)
    {
        if (b.X - a.X < 0.5f || b.Y - a.Y < 0.5f)
            return;
        var from = dl.VtxBuffer.Size;
        dl.AddRectFilled(a, b, White, round, corners);
        Tint(dl, from, a.Y, b.Y, top, low);
    }

    /// <summary>Contorno redondeado con degradado: con luz arriba y sombra abajo es un canto que sobresale; al revés, un hueco.</summary>
    internal static void Rim(ImDrawListPtr dl, Vector2 a, Vector2 b, float round, float width, uint top, uint low)
    {
        var from = dl.VtxBuffer.Size;
        dl.AddRect(a, b, White, round, ImDrawFlags.None, width);
        Tint(dl, from, a.Y, b.Y, top, low);
    }

    internal static void Disc(ImDrawListPtr dl, Vector2 c, float r, uint top, uint low)
    {
        var from = dl.VtxBuffer.Size;
        dl.AddCircleFilled(c, r, White, Math.Clamp((int)(r * 1.6f) + 8, 10, 32));
        Tint(dl, from, c.Y - r, c.Y + r, top, low);
    }

    /// <summary>Moneda con aro de metal y el centro de esmalte. Es la base de los medallones, de los botones redondos y de las barras.</summary>
    internal static void Enamel(ImDrawListPtr dl, Vector2 c, float r, uint fill, float ring, float shine = 1)
    {
        var (lit, low) = Metal;
        dl.AddCircleFilled(c + new Vector2(0, 1.6f * S), r + (1.1f * S), Fade(Vg.Col(0, 0, 0, 74)), 26);
        dl.AddCircleFilled(c, r + (0.5f * S), Fade(Vg.Col(26, 16, 16)), 26);
        Disc(dl, c, r - (0.4f * S), Fade(Vg.Mix(Vg.Darken(lit, 0.45f), lit, shine)), Fade(Vg.Mix(Vg.Darken(low, 0.4f), low, shine)));
        var inner = r - ring;
        dl.AddCircleFilled(c, inner, Fade(Vg.Darken(fill, 0.55f)), 26);
        Disc(dl, c + new Vector2(0, 0.3f * S), inner - (0.8f * S), Fade(Vg.Lighten(fill, 0.2f)), Fade(Vg.Darken(fill, 0.24f)));

        // Brillo del esmalte, solo en la mitad de arriba.
        var from = dl.VtxBuffer.Size;
        dl.PathArcTo(c, inner - (1.4f * S), MathF.PI * 1.04f, MathF.PI * 1.96f, 12);
        dl.PathBezierQuadraticCurveTo(c - new Vector2(0, inner * 0.12f), c + new Vector2(-(inner - (1.4f * S)) * 0.99f, -inner * 0.12f), 8);
        dl.PathFillConvex(White);
        Tint(dl, from, c.Y - inner, c.Y, Fade(Vg.Col(255, 255, 255, (int)(112 * shine))), Vg.Col(255, 255, 255, 8));
    }

    /// <summary>Icono con relieve: su sombra, y más claro por arriba que por abajo.</summary>
    internal static void RichIcon(ImDrawListPtr dl, FontAwesomeIcon icon, Vector2 c, float size, uint col, float scale = 1)
    {
        CenteredIcon(dl, icon, c + new Vector2(0, 1.2f * S), size, Fade(Vg.Col(0, 0, 0, 130)), scale);
        var from = dl.VtxBuffer.Size;
        CenteredIcon(dl, icon, c, size, White, scale);
        Tint(dl, from, c.Y - (size * 0.45f), c.Y + (size * 0.45f), Vg.Lighten(col, 0.34f), Vg.Darken(col, 0.13f));
    }

    /// <summary>Globo rojo brillante para los avisos.</summary>
    internal static void Bubble(ImDrawListPtr dl, Vector2 c, float r)
    {
        dl.AddCircleFilled(c + new Vector2(0, S), r + (1.8f * S), Vg.Col(0, 0, 0, 90), 24);
        dl.AddCircleFilled(c, r + (1.4f * S), Vg.Col(76, 18, 26), 24);
        Disc(dl, c, r, Vg.Col(255, 122, 104), Vg.Col(200, 38, 52));
        if (r > 5 * S)
            Fill(dl, c - new Vector2(r * 0.6f, r * 0.82f), c + new Vector2(r * 0.6f, -r * 0.18f), r * 0.32f, Vg.Col(255, 255, 255, 120), Vg.Col(255, 255, 255, 8));
    }

    /// <summary>Mando redondo de los interruptores y deslizadores.</summary>
    internal static void Knob(ImDrawListPtr dl, Vector2 c, float r)
    {
        var (lit, low) = Metal;
        dl.AddCircleFilled(c + new Vector2(0, 1.4f * S), r + S, Vg.Col(0, 0, 0, 100), 22);
        dl.AddCircleFilled(c, r + (0.4f * S), Vg.Col(30, 18, 16), 22);
        Disc(dl, c, r - (0.8f * S), lit, low);
        Disc(dl, c, r - (2.4f * S), Vg.Mix(lit, low, 0.55f), Vg.Mix(lit, low, 0.2f));
    }

    /// <summary>Hoja con su nervio: una mitad a la luz y otra a la sombra.</summary>
    private static void Leaf(ImDrawListPtr dl, Vector2 root, float turn, float len, uint col, float k = 1)
    {
        var (s, c) = MathF.SinCos(turn);
        var d = new Vector2(c, s);
        var o = new Vector2(-s, c) * len * 0.36f;
        var (tip, mid) = (root + (d * len), root + (d * len * 0.42f));
        if (o.Y > 0)
            o = -o;
        dl.AddTriangleFilled(root, mid + o, tip, Vg.WithAlpha(Vg.Lighten(col, 0.2f), k));
        dl.AddTriangleFilled(root, mid - o, tip, Vg.WithAlpha(Vg.Darken(col, 0.16f), k));
    }

    private static uint Green(uint seed, int i) => (int)(Grain(seed, i) * 3.99f) switch
    {
        0 => Vg.Col(76, 112, 54),
        1 => Vg.Col(94, 132, 60),
        2 => Vg.Col(116, 152, 68),
        _ => Vg.Col(84, 120, 66),
    };
}
