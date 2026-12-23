using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Las barras de necesidades: un tubo de cristal con líquido, encajado en madera o en piedra, y un medallón con su dibujo.</summary>
internal static class NeedPainter
{
    private static readonly uint L = MogPainter.Line;

    /// <summary>Dibujo de cada necesidad (cuadro de 20×20 con el centro en el origen).</summary>
    private static void Icon(Vg v, int index, float t)
    {
        switch (index)
        {
            case 0:
            {
                // Muslito asado.
                var m = v.At(Vector2.Zero, 0.72f);
                m.Line(0, 3, 0, 8.4f, L, 4.4f);
                m.Circle(-1.7f, 9, 2.2f, Vg.Col(255, 250, 238), L, 1);
                m.Circle(1.7f, 9, 2.2f, Vg.Col(255, 250, 238), L, 1);
                m.Line(0, 3, 0, 8.6f, Vg.Col(255, 250, 238), 2.4f);
                m.Ellipse(0, -2.6f, 6, 7, Vg.Col(168, 88, 44), L, 1.2f);
                m.Ellipse(-0.7f, -3.4f, 4.7f, 5.4f, Vg.Col(206, 122, 62));
                m.Curve(-3.4f, -4, -2.6f, -7.2f, 0.4f, -8, Vg.Col(255, 206, 142), 1.5f);
                m.Line(0.6f, 0.6f, 3, -1.4f, Vg.Col(140, 70, 36), 0.9f);
                break;
            }

            case 1:
            {
                // Carita feliz que guiña de vez en cuando.
                v.Circle(0, 0, 8.2f, Vg.Col(232, 172, 44), L, 1.2f);
                v.Circle(-0.6f, -0.8f, 7, Vg.Col(255, 214, 82));
                v.Ellipse(-3, -4.6f, 2.4f, 1.3f, Vg.Col(255, 246, 196));
                if (t % 4.2f < 0.16f)
                    v.Line(-4, -1.4f, -1.6f, -1.4f, L, 1.2f);
                else
                    v.Ellipse(-2.8f, -1.4f, 1.1f, 1.6f, L);
                v.Ellipse(2.8f, -1.4f, 1.1f, 1.6f, L);
                v.Ellipse(-5, 1.6f, 1.6f, 1, Vg.Col(246, 138, 108, 190));
                v.Ellipse(5, 1.6f, 1.6f, 1, Vg.Col(246, 138, 108, 190));
                v.Poly(new Vector2[] { new(-3.2f, 1.6f), new(3.2f, 1.6f), new(2.2f, 4.4f), new(0, 5.4f), new(-2.2f, 4.4f) }, Vg.Col(176, 56, 62), L, 1);
                v.Ellipse(0, 4.4f, 1.5f, 0.8f, Vg.Col(255, 146, 146));
                break;
            }

            case 2:
            {
                // Rayo con su chispa.
                Span<Vector2> top = stackalloc Vector2[] { new(2.4f, -9), new(-5.6f, 1), new(0.4f, 1.6f) };
                Span<Vector2> low = stackalloc Vector2[] { new(-2.4f, 9), new(5.6f, -1.4f), new(-0.6f, -1.6f) };
                v.Poly(top, Vg.Col(255, 212, 64), L, 2.6f);
                v.Poly(low, Vg.Col(255, 212, 64), L, 2.6f);
                v.Poly(low, Vg.Col(248, 178, 40));
                v.Poly(top, Vg.Col(255, 220, 84));
                v.Line(0.8f, -5.8f, -3, -0.8f, Vg.Col(255, 250, 206), 1.2f);
                var k = 0.6f + (0.4f * MathF.Sin(t * 6));
                v.Star(6.4f, -5.6f, 2.1f * k, Vg.Col(255, 255, 255, 230));
                break;
            }

            case 3:
            {
                // Patito de goma entre burbujas.
                v.Ellipse(-0.4f, 3.6f, 7.2f, 4.5f, Vg.Col(240, 176, 40), L, 1.2f);
                v.Ellipse(-0.8f, 2.9f, 6, 3.3f, Vg.Col(255, 216, 78));
                v.Tri(-7, 2.6f, -9, -1.4f, -4.4f, 0.4f, Vg.Col(255, 216, 78), L, 1);
                v.Circle(2.2f, -2.8f, 4.3f, Vg.Col(255, 216, 78), L, 1.2f);
                v.Ellipse(0.9f, -4.6f, 1.6f, 0.9f, Vg.Col(255, 246, 198));
                v.Poly(new Vector2[] { new(5.6f, -3.4f), new(9.4f, -2.2f), new(5.6f, -0.8f) }, Vg.Col(242, 120, 50), L, 1);
                v.Circle(3.4f, -3.4f, 0.95f, L);
                v.Curve(-4, 3, -1.4f, 5.6f, 1.6f, 3, Vg.Col(222, 152, 34), 1.2f);
                var up = t * 1.6f % 1;
                v.Circle(-5.4f, -4.4f - (up * 2), 1.7f, Vg.Col(255, 255, 255, 90), Vg.Col(255, 255, 255, (int)(230 * (1 - up))), 0.8f);
                v.Circle(-2.6f, -7, 1.2f, Vg.Col(255, 255, 255, 90), Vg.Col(255, 255, 255, 220), 0.8f);
                break;
            }

            default:
            {
                // Corazón que late, con su tirita.
                var beat = 1 + (0.07f * MathF.Max(0, MathF.Sin(t * 3.4f)));
                BigHeart(v.At(new Vector2(0, 0.4f), 0, beat), 8.4f, Vg.Col(232, 72, 96));
                var p = v.At(new Vector2(1.2f, 1), -0.6f);
                Craft.Round(p, -4.2f, -1.7f, 4.2f, 1.7f, 1.6f, Vg.Col(255, 226, 190), L, 0.9f);
                p.Rect(-1.4f, -1.7f, 1.4f, 1.7f, Vg.Col(240, 190, 146));
                break;
            }
        }
    }

    /// <summary>Corazón con contorno, sombra y brillo, de radio <paramref name="r"/>.</summary>
    internal static void BigHeart(Vg v, float r, uint col)
    {
        Span<Vector2> pts = stackalloc Vector2[26];
        for (var i = 0; i < pts.Length; i++)
        {
            // La curva del corazón de toda la vida.
            var a = i * MathF.Tau / pts.Length;
            var s = MathF.Sin(a);
            pts[i] = new Vector2(s * s * s * 16, -((13 * MathF.Cos(a)) - (5 * MathF.Cos(2 * a)) - (2 * MathF.Cos(3 * a)) - MathF.Cos(4 * a)) - 2) * (r / 16);
        }

        MogPainter.Solid(v, new Vector2(0, r * 0.04f), pts, col, Vg.Darken(col, 0.24f), L, r * 0.15f, 0.86f, -r * 0.05f, -r * 0.07f);
        v.Ellipse(-r * 0.46f, -r * 0.44f, r * 0.24f, r * 0.16f, Vg.Lighten(col, 0.7f));
    }

    /// <summary>El dibujito de la necesidad, suelto, para la ventana pequeña.</summary>
    public static void Small(ImDrawListPtr dl, Vector2 c, float r, int index, float t)
    {
        dl.AddCircleFilled(c, r, Vg.Col(255, 248, 234), 20);
        dl.AddCircle(c, r, L, 20, 1.2f);
        Icon(new Vg(dl, c, r / 10.5f), index, t);
    }

    /// <summary>Medallón con el dibujo de la necesidad: aro de latón o de piedra y el fondo de su color.</summary>
    private static void Medal(ImDrawListPtr dl, Vector2 c, float r, int index, uint accent, float t)
    {
        var inner = r - (2.4f * S);
        UiKit.Enamel(dl, c, r, Vg.Mix(accent, Vg.Col(255, 252, 244), 0.55f), 2.4f * S);
        Icon(new Vg(dl, c, inner / 9.2f), index, t);
    }

    /// <summary>Barra entera, de <paramref name="size"/> de grande: el tubo empieza detrás del medallón y llega hasta el final.</summary>
    public static void Need(ImDrawListPtr dl, Vector2 pos, Vector2 size, int index, float value, uint col, string text, float t)
    {
        var r = size.Y / 2;
        var c = pos + new Vector2(r, r);
        var a = new Vector2(c.X, pos.Y + (2 * S));
        var b = new Vector2(pos.X + size.X, pos.Y + size.Y - (2 * S));
        var v = Math.Clamp(value / 100f, 0, 1);

        // Si está muy baja, el tubo se enciende en rojo para que se vea.
        if (value < 25)
        {
            var pulse = 0.5f + (0.5f * MathF.Sin(t * 4.5f));
            dl.AddRect(a - new Vector2(1.5f * S), b + new Vector2(0, 1.5f * S), Vg.Col(255, 80, 70, (int)(70 + (150 * pulse))), (b.Y - a.Y) / 2, ImDrawFlags.None, 2.4f * S);
        }

        Tube(dl, a, b, col, v, r + (2 * S), t, index);
        Medal(dl, c, r, index, col, t);

        var ts = ImGui.CalcTextSize(text);
        var at = new Vector2(pos.X + size.Y + (6 * S), pos.Y + ((size.Y - ts.Y) / 2));
        var ink = Vg.Col(26, 16, 18, 165);
        foreach (var o in stackalloc[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(1, 1.6f) })
            dl.AddText(at + (o * S), ink, text);
        dl.AddText(at, Vg.Col(255, 255, 255), text);
    }

    /// <summary>
    /// Tubo de cristal con líquido. <paramref name="lead"/>: lo que tapa el medallón por la izquierda (el líquido cuenta a partir de ahí).
    /// </summary>
    public static void Tube(ImDrawListPtr dl, Vector2 a, Vector2 b, uint col, float fraction, float lead, float t, int seed)
    {
        var h = b.Y - a.Y;
        var r = h / 2;
        var fat = h >= 12 * S;
        var rim = (fat ? 2.6f : 1.4f) * S;
        fraction = Math.Clamp(fraction, 0, 1);

        // Funda de madera o piedra y el hueco por dentro.
        dl.AddRectFilled(a + new Vector2(0, 1.4f * S), b + new Vector2(0, 1.4f * S), Vg.Col(0, 0, 0, 80), r);
        UiKit.Fill(dl, a, b, r, Classic ? Vg.Col(168, 178, 196) : Vg.Col(206, 148, 92), Classic ? Vg.Col(66, 72, 86) : Vg.Col(84, 50, 32));
        if (fat)
            dl.AddLine(new Vector2(a.X + r, a.Y + (1.1f * S)), new Vector2(b.X - r, a.Y + (1.1f * S)), Classic ? Vg.Col(196, 204, 218, 170) : Vg.Col(244, 194, 130, 160), S);
        dl.AddRect(a, b, Classic ? RimDark : L, r, ImDrawFlags.None, 1.1f * S);
        var (p, q) = (a + new Vector2(rim), b - new Vector2(rim));
        var ir = (q.Y - p.Y) / 2;
        UiKit.Fill(dl, p, q, ir, Classic ? Vg.Col(12, 14, 20) : Vg.Col(18, 9, 9), Classic ? Vg.Col(46, 51, 63) : Vg.Col(66, 42, 30));

        var from = p.X + lead;
        var x = fraction <= 0 ? p.X : from + ((q.X - from) * fraction);
        if (fraction > 0)
        {
            x = Math.Max(x, p.X + (ir * 2));
            var end = new Vector2(x, q.Y);
            // El líquido: claro por arriba, su color en medio y una sombra honda abajo.
            UiKit.Fill(dl, p, end, ir, Vg.Lighten(col, 0.16f), Vg.Darken(col, 0.34f));
            if (fat)
                UiKit.Rim(dl, p + new Vector2(0.8f * S), end - new Vector2(0.8f * S), ir - (0.6f * S), 1.4f * S, Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.7f), Vg.WithAlpha(Vg.Darken(col, 0.6f), 0.6f));
            if (fat)
            {
                // Burbujas que van hacia el final del líquido.
                var span = x - from - (ir * 2);
                var n = Math.Clamp((int)(span / (38 * S)), 0, 9);
                for (var i = 0; i < n; i++)
                {
                    var g = ((i * 0.618f) + (t * (0.022f + (0.009f * (i % 3)))) + (seed * 0.13f)) % 1;
                    var bx = from + ir + (span * g);
                    var by = p.Y + ((q.Y - p.Y) * (0.5f + (0.2f * MathF.Sin((t * 1.4f) + (i * 2.1f)))));
                    var br = (1.1f + (0.55f * (i % 3))) * S;
                    dl.AddCircleFilled(new Vector2(bx, by), br, Vg.WithAlpha(Vg.Lighten(col, 0.55f), 0.55f), 8);
                }

                // El borde del líquido, un poco más claro.
                if (fraction < 0.985f)
                    dl.AddRectFilled(new Vector2(x - (3.2f * S), p.Y + (ir * 0.4f)), new Vector2(x - (1.4f * S), q.Y - (ir * 0.4f)), Vg.WithAlpha(Vg.Lighten(col, 0.7f), 0.75f), S);
            }
        }

        // Marcas de cada cuarto y el brillo del cristal.
        if (fat)
        {
            for (var i = 1; i < 4; i++)
            {
                var mx = from + ((q.X - from) * i / 4f);
                dl.AddLine(new Vector2(mx, q.Y - (4 * S)), new Vector2(mx, q.Y), Vg.Col(20, 12, 14, 120), 1.2f * S);
            }
        }

        if (q.Y - p.Y >= 4 * S)
            UiKit.Fill(dl, p + new Vector2(ir * 0.6f, (q.Y - p.Y) * 0.12f), new Vector2(q.X - (ir * 0.6f), p.Y + ((q.Y - p.Y) * 0.46f)), ir * 0.32f, Vg.Col(255, 255, 255, fraction > 0 ? 120 : 44), Vg.Col(255, 255, 255, 12));
        if (!fat)
            return;

        // Remate de latón o de hierro en la punta.
        var cap = new Vector2(b.X - (r * 0.95f), a.Y - (0.6f * S));
        UiKit.Fill(dl, cap, new Vector2(b.X, b.Y + (0.6f * S)), r * 0.8f, Classic ? Vg.Col(222, 229, 241) : Vg.Col(255, 222, 146), Classic ? Vg.Col(92, 100, 116) : Vg.Col(158, 96, 42), ImDrawFlags.RoundCornersRight);
        dl.AddRect(cap, new Vector2(b.X, b.Y + (0.6f * S)), Classic ? RimDark : L, r * 0.8f, ImDrawFlags.RoundCornersRight, 1.1f * S);
        dl.AddLine(cap + new Vector2(2.4f * S, 2.4f * S), new Vector2(cap.X + (2.4f * S), b.Y - (4 * S)), Classic ? Vg.Col(214, 221, 233) : Vg.Col(255, 226, 154), 1.2f * S);
    }

    /// <summary>Corazones de cariño: llenos con volumen (el último late) y los que faltan, tallados en hueco.</summary>
    public static void Hearts(ImDrawListPtr dl, Vector2 pos, float size, int full, int total, float t)
    {
        for (var i = 0; i < total; i++)
        {
            var v = new Vg(dl, pos + new Vector2((i + 0.5f) * size, size / 2), size / 22f);
            if (i >= full)
            {
                v.Heart(0, 1.2f, 9.4f, RimLight);
                v.Heart(0, 0, 9.4f, Classic ? Vg.Col(24, 26, 32) : Vg.Col(32, 20, 14));
                v.Heart(0, 0.8f, 7.4f, Classic ? Vg.Col(44, 48, 57) : Vg.Col(56, 37, 26));
                continue;
            }

            var beat = i == full - 1 ? 1 + (0.09f * MathF.Max(0, MathF.Sin(t * 3.2f))) : 1;
            BigHeart(v.At(Vector2.Zero, 0, beat), 9.2f, Vg.Col(244, 92, 134));
        }
    }
}
