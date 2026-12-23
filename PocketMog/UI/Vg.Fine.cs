using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// El acabado de los pinceles: cada forma lleva volumen (luz arriba a la izquierda, sombra violácea abajo a la derecha),
/// las líneas gordas se redondean como un tubo y el contorno pesa más por abajo. Lo que ocupa pocos píxeles se pinta liso.
/// </summary>
public partial struct Vg
{
    /// <summary>Pintar con volumen (falso: colores lisos, para equipos modestos).</summary>
    public static bool Fine = true;

    private static nint cropList;
    private static Vector2 cropMin;
    private static Vector2 cropMax;

    /// <summary>Mientras dure, lo que cae entero fuera del recorte de esta lista ni se calcula. Solo para lo que después no se mueve ni se amplía.</summary>
    public static unsafe Cropped Crop(ImDrawListPtr dl)
    {
        var back = new Cropped(cropList, cropMin, cropMax);
        (cropList, cropMin, cropMax) = ((nint)dl.Handle, dl.GetClipRectMin() - new Vector2(3), dl.GetClipRectMax() + new Vector2(3));
        return back;
    }

    /// <summary>Mientras dure se dibuja todo, se vea o no: para medir lo que ocupa un dibujo.</summary>
    public static Cropped Whole()
    {
        var back = new Cropped(cropList, cropMin, cropMax);
        cropList = 0;
        return back;
    }

    /// <summary>Al acabar deja el recorte como estaba.</summary>
    public readonly struct Cropped(nint list, Vector2 min, Vector2 max) : IDisposable
    {
        public void Dispose() => (cropList, cropMin, cropMax) = (list, min, max);
    }

    private readonly unsafe bool Hidden(Vector2 lo, Vector2 hi) => cropList != 0 && cropList == (nint)Dl.Handle && (hi.X < cropMin.X || hi.Y < cropMin.Y || lo.X > cropMax.X || lo.Y > cropMax.Y);

    /// <summary>¿Se ve algo de lo que cabe en ese círculo (en las unidades del dibujo)?</summary>
    public readonly bool Sees(float x, float y, float r) => !Hidden(P(x, y), r * Wide);

    /// <summary>¿Queda fuera de la vista algo que cabe en un círculo de ese radio (en pantalla)?</summary>
    private readonly bool Hidden(Vector2 c, float r) => Hidden(c - new Vector2(r), c + new Vector2(r));

    private readonly unsafe bool Hidden(ReadOnlySpan<Vector2> on, float spare)
    {
        if (cropList == 0 || cropList != (nint)Dl.Handle || on.Length == 0)
            return false;
        var (lo, hi) = (on[0], on[0]);
        foreach (var p in on)
        {
            lo = Vector2.Min(lo, p);
            hi = Vector2.Max(hi, p);
        }

        return Hidden(lo - new Vector2(spare), hi + new Vector2(spare));
    }

    private readonly float Wide => Scale * MathF.Max(MathF.Abs(Stretch.X), MathF.Abs(Stretch.Y));

    /// <summary>De un color salen los cinco tonos con los que se modela.</summary>
    private readonly struct Tone
    {
        private readonly Vector3 hi;
        private readonly Vector3 mid;
        private readonly Vector3 lo;
        private readonly Vector3 deep;
        private readonly Vector3 glow;
        private readonly uint alpha;

        public Tone(uint col, float k)
        {
            mid = new Vector3(col & 255, (col >> 8) & 255, (col >> 16) & 255);
            alpha = col & 0xFF000000;
            var light = ((mid.X * 0.3f) + (mid.Y * 0.59f) + (mid.Z * 0.11f)) / 255;

            // En lo oscuro (tinta, pupilas) el brillo casi no se nota; en lo muy claro la sombra es más suave.
            var up = k * (0.06f + (0.32f * MathF.Min(1, light * 1.5f)));
            var down = k * (1 - (0.3f * Step(0.8f, 1, light)));
            hi = Vector3.Lerp(mid, new Vector3(255, 250, 230), up);
            lo = Vector3.Lerp(mid, mid * new Vector3(0.74f, 0.67f, 0.81f), down);
            deep = Vector3.Lerp(mid, mid * new Vector3(0.56f, 0.47f, 0.65f), down);
            glow = Vector3.Lerp(mid, (mid * new Vector3(0.62f, 0.56f, 0.6f)) + new Vector3(92, 74, 66), k * 0.8f * MathF.Min(1, light * 2));
        }

        private uint Pack(Vector3 c) => alpha | (uint)c.X | ((uint)c.Y << 8) | ((uint)c.Z << 16);

        /// <summary>El tono de un punto según hacia dónde mira (en pantalla).</summary>
        public uint At(float nx, float ny)
        {
            var flat = (nx * nx) + (ny * ny);
            if (flat > 1)
            {
                var r = 1 / MathF.Sqrt(flat);
                (nx, ny) = (nx * r, ny * r);
            }

            ref readonly var w = ref Lit[((int)((ny * Facing) + Facing + 0.5f) * Side) + (int)((nx * Facing) + Facing + 0.5f)];
            return Pack((lo * w.Lo) + (mid * w.Mid) + (hi * w.Hi) + (deep * w.Deep) + (glow * w.Glow));
        }

        /// <summary>El tono de una cara plana: 0 la parte con más luz, 1 la que menos.</summary>
        public uint Slope(float t) => Pack(t < 0.5f ? Vector3.Lerp(hi, mid, Step(0, 0.5f, t)) : Vector3.Lerp(mid, lo, Step(0.5f, 1, t)));

        public uint Ink(uint line, float k) => Mix(line, Pack(Vector3.Lerp(deep, Vector3.Zero, 0.45f)), k);
    }

    private const int Facing = 28;

    private const int Side = (Facing * 2) + 1;

    /// <summary>Cuánto lleva de cada tono un punto según hacia dónde mira: es siempre lo mismo, así que se calcula una sola vez.</summary>
    private static readonly (float Lo, float Mid, float Hi, float Deep, float Glow)[] Lit = Lights();

    private static (float Lo, float Mid, float Hi, float Deep, float Glow)[] Lights()
    {
        var all = new (float, float, float, float, float)[Side * Side];
        for (var i = 0; i < all.Length; i++)
        {
            var (nx, ny) = (((i % Side) - Facing) / (float)Facing, ((i / Side) - Facing) / (float)Facing);
            var flat = (nx * nx) + (ny * ny);
            if (flat > 1)
            {
                var r = 1 / MathF.Sqrt(flat);
                (nx, ny, flat) = (nx * r, ny * r, 1);
            }

            var d = (nx * -0.44f) + (ny * -0.69f) + (MathF.Sqrt(1 - flat) * 0.575f);
            var m = Step(-0.24f, 0.42f, d);
            var h = d > 0.55f ? Step(0.55f, 1, d) : 0;
            var s = d < -0.2f ? 1 - Step(-1, -0.2f, d) : 0;
            var g = flat > 0.64f ? 0.5f * Step(0.8f, 1, MathF.Sqrt(flat)) * MathF.Max(0, (0.66f * nx) + (0.62f * ny)) : 0;
            var rest = (1 - h) * (1 - s) * (1 - g);
            all[i] = ((1 - m) * rest, m * rest, h * (1 - g), s * (1 - g), g);
        }

        return all;
    }

    private static readonly Vector2[][] Rounds = new Vector2[65][];

    /// <summary>Los puntos de una circunferencia de radio 1 (hasta 64).</summary>
    private static Vector2[] Round(int n)
    {
        if (Rounds[n] is { } got)
            return got;
        var pts = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / n);
            pts[i] = new Vector2(c, s);
        }

        return Rounds[n] = pts;
    }

    private static float Step(float a, float b, float x)
    {
        var k = Math.Clamp((x - a) / (b - a), 0, 1);
        return k * k * (3 - (2 * k));
    }

    /// <summary>Con cuánta fuerza se modela algo de este tamaño (en píxeles) y color; 0: liso.</summary>
    private readonly float Depth(uint fill, float px, float full = 1)
    {
        if (!Fine || Flat || px < 3.4f || (fill >> 24) < 232)
            return 0;

        // Lo enorme (cielos, paredes, suelos) lo modela el propio escenario.
        return full * Step(2, 6, px) * (1 - Step(170, 420, px));
    }

    /// <summary>El contorno toma algo del color de dentro, como en una ilustración coloreada a mano.</summary>
    private readonly uint Tint(uint stroke, uint fill)
    {
        if (!Fine || Flat || (fill >> 24) < 200 || (stroke >> 24) < 128)
            return stroke;
        var light = ((stroke & 255) * 0.3f) + (((stroke >> 8) & 255) * 0.59f) + (((stroke >> 16) & 255) * 0.11f);
        return light > 96 ? stroke : (new Tone(fill, 1).Ink(stroke, Rich ? 0.66f : 0.34f) & 0x00FFFFFF) | (stroke & 0xFF000000);
    }

    private static ReadOnlySpan<float> RingsBig => [0.34f, 0.58f, 0.76f, 0.9f, 1];

    private static ReadOnlySpan<float> RingsMid => [0.5f, 0.82f, 1];

    private static ReadOnlySpan<float> RingsSmall => [0.68f, 1];

    /// <summary>Rellena un contorno (en pantalla) visible entero desde <paramref name="c"/> como si fuera un bulto.</summary>
    private readonly unsafe void Mound(Vector2 c, ReadOnlySpan<Vector2> on, uint fill, float px, float k, float round = 1)
    {
        var n = on.Length;
        if (n < 3)
            return;
        var rings = px < 9 ? RingsSmall : px < 26 ? RingsMid : RingsBig;
        var tone = new Tone(fill, k);
        var (hx, hy) = (0.5f, 0.5f);
        var area = 0f;
        for (var i = 0; i < n; i++)
        {
            var d = on[i] - c;
            hx = MathF.Max(hx, MathF.Abs(d.X));
            hy = MathF.Max(hy, MathF.Abs(d.Y));
            var e = on[i + 1 == n ? 0 : i + 1] - c;
            area += (d.X * e.Y) - (d.Y * e.X);
        }

        var turn = area < 0 ? -1f : 1f;
        var rows = rings.Length + 1;
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(n * (3 + (rings.Length * 6)), (n * rows) + 1);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        *vtx++ = new ImDrawVert { Pos = c, Uv = uv, Col = tone.At(0, 0) };
        for (var i = 0; i < n; i++)
        {
            var p = on[i];
            var d = p - c;
            var (nx, ny) = (d.X / hx * round, d.Y / hy * round);
            var len = MathF.Sqrt((nx * nx) + (ny * ny));
            if (len > 1)
                (nx, ny) = (nx / len, ny / len);
            uint col = 0;
            foreach (var r in rings)
            {
                col = tone.At(nx * r, ny * r);
                *vtx++ = new ImDrawVert { Pos = c + (d * r), Uv = uv, Col = col };
            }

            // Borde suave de un píxel, hacia fuera.
            var along = on[i + 1 == n ? 0 : i + 1] - on[i == 0 ? n - 1 : i - 1];
            var l = along.Length();
            var o = l < 0.01f ? Vector2.Zero : new Vector2(along.Y, -along.X) * (turn * 0.9f / l);
            *vtx++ = new ImDrawVert { Pos = p + o, Uv = uv, Col = col & 0x00FFFFFF };
        }

        for (var i = 0; i < n; i++)
        {
            var a = first + 1 + (uint)(i * rows);
            var b = first + 1 + (uint)((i + 1 == n ? 0 : i + 1) * rows);
            *idx++ = (ushort)first;
            *idx++ = (ushort)a;
            *idx++ = (ushort)b;
            for (var r = 0u; r + 1 < rows; r++)
            {
                *idx++ = (ushort)(a + r);
                *idx++ = (ushort)(a + r + 1);
                *idx++ = (ushort)(b + r + 1);
                *idx++ = (ushort)(a + r);
                *idx++ = (ushort)(b + r + 1);
                *idx++ = (ushort)(b + r);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)((n * rows) + 1);
    }

    /// <summary>El canto: un filo de luz por donde le da y el reflejo frío del suelo por el lado contrario.</summary>
    private readonly unsafe void Rim(Vector2 c, ReadOnlySpan<Vector2> on, uint fill, float px, float k)
    {
        var n = on.Length;
        if (px < 8 || n < 5 || n > 160)
            return;
        k *= Step(7, 14, px);
        var area = 0f;
        for (var i = 0; i < n; i++)
        {
            var (d, e) = (on[i] - c, on[i + 1 == n ? 0 : i + 1] - c);
            area += (d.X * e.Y) - (d.Y * e.X);
        }

        var turn = area < 0 ? -1f : 1f;
        var light = (((fill & 255) * 0.3f) + (((fill >> 8) & 255) * 0.59f) + (((fill >> 16) & 255) * 0.11f)) / 255;
        var hi = Lighten(fill, 0.72f) & 0x00FFFFFF;
        var cool = Mix(Lighten(fill, 0.45f), Col(176, 190, 255), 0.34f) & 0x00FFFFFF;
        var w = Math.Clamp(px * 0.13f, 1.7f, 6);
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(n * 12, n * 3);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        for (var i = 0; i < n; i++)
        {
            var along = Unit(on[i + 1 == n ? 0 : i + 1] - on[i == 0 ? n - 1 : i - 1]);
            var o = new Vector2(along.Y, -along.X) * turn;
            var up = Step(0.3f, 0.95f, (o.X * -0.5f) + (o.Y * -0.86f)) * (0.34f + (0.3f * light));
            var down = Step(0.45f, 1, (o.X * 0.62f) + (o.Y * 0.78f)) * 0.4f;
            var col = (up >= down ? hi : cool) | ((uint)(MathF.Max(up, down) * k * 255) << 24);
            var none = col & 0x00FFFFFF;

            // Hacia dentro siempre queda dentro: se va hacia el centro, no por la normal.
            var into = c - on[i];
            var l = into.Length();
            into = l < 0.01f ? Vector2.Zero : into / l;
            var deep = MathF.Min(w, l * 0.4f);
            *vtx++ = new ImDrawVert { Pos = on[i] + (into * deep * 0.2f), Uv = uv, Col = none };
            *vtx++ = new ImDrawVert { Pos = on[i] + (into * deep * 0.6f), Uv = uv, Col = col };
            *vtx++ = new ImDrawVert { Pos = on[i] + (into * deep * 1.5f), Uv = uv, Col = none };
        }

        for (var i = 0; i < n; i++)
        {
            var a = first + (uint)(i * 3);
            var b = first + (uint)((i + 1 == n ? 0 : i + 1) * 3);
            for (var r = 0u; r < 2; r++)
            {
                *idx++ = (ushort)(a + r);
                *idx++ = (ushort)(a + r + 1);
                *idx++ = (ushort)(b + r + 1);
                *idx++ = (ushort)(a + r);
                *idx++ = (ushort)(b + r + 1);
                *idx++ = (ushort)(b + r);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)(n * 3);
    }

    /// <summary>Vuelve a dar color a los vértices que se acaban de pintar: una luz que cae en diagonal. No añade ninguno.</summary>
    private readonly unsafe void Slant(int from, uint fill, float k)
    {
        var to = Dl.VtxBuffer.Size;
        var v = Dl.Handle->VtxBuffer.Data;
        var (lo, hi) = (float.MaxValue, float.MinValue);
        for (var i = from; i < to; i++)
        {
            var d = (v[i].Pos.X * 0.34f) + (v[i].Pos.Y * 0.94f);
            lo = MathF.Min(lo, d);
            hi = MathF.Max(hi, d);
        }

        if (hi - lo < 1)
            return;
        var tone = new Tone(fill, k);
        for (var i = from; i < to; i++)
        {
            var d = (v[i].Pos.X * 0.34f) + (v[i].Pos.Y * 0.94f);
            v[i].Col = (tone.Slope((d - lo) / (hi - lo)) & 0x00FFFFFF) | (v[i].Col & 0xFF000000);
        }
    }

    /// <summary>Contorno cerrado, en pantalla: esquinas en punta y más peso por abajo a la derecha.</summary>
    private readonly unsafe void Ink(ReadOnlySpan<Vector2> on, uint col, float w)
    {
        var n = on.Length;
        if (n < 3)
            return;
        var area = 0f;
        for (var i = 0; i < n; i++)
        {
            var e = on[i + 1 == n ? 0 : i + 1];
            area += (on[i].X * e.Y) - (on[i].Y * e.X);
        }

        if (Rich)
            w = MathF.Max(MathF.Min(w, 1), w * 0.74f);
        var turn = area < 0 ? -1f : 1f;
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(n * 18, n * 4);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        var clear = col & 0x00FFFFFF;
        for (var i = 0; i < n; i++)
        {
            var (a, p, b) = (on[i == 0 ? n - 1 : i - 1], on[i], on[i + 1 == n ? 0 : i + 1]);
            var (d0, d1) = (Unit(p - a), Unit(b - p));
            var d = Unit(d0 + d1);
            var o = new Vector2(d.Y, -d.X) * turn;
            var miter = 1 / MathF.Max(0.55f, (d.X * d0.X) + (d.Y * d0.Y));
            var half = MathF.Max(0.3f, w * 0.5f * (1 + (0.24f * ((0.55f * o.X) + (0.82f * o.Y)))));
            var (inside, outside) = (p - (o * (half - 0.45f) * miter), p + (o * (half - 0.45f) * miter));
            *vtx++ = new ImDrawVert { Pos = inside - (o * 0.95f), Uv = uv, Col = clear };
            *vtx++ = new ImDrawVert { Pos = inside, Uv = uv, Col = col };
            *vtx++ = new ImDrawVert { Pos = outside, Uv = uv, Col = col };
            *vtx++ = new ImDrawVert { Pos = outside + (o * 0.95f), Uv = uv, Col = clear };
        }

        for (var i = 0; i < n; i++)
        {
            var a = first + (uint)(i * 4);
            var b = first + (uint)((i + 1 == n ? 0 : i + 1) * 4);
            for (var r = 0u; r < 3; r++)
            {
                *idx++ = (ushort)(a + r);
                *idx++ = (ushort)(a + r + 1);
                *idx++ = (ushort)(b + r + 1);
                *idx++ = (ushort)(a + r);
                *idx++ = (ushort)(b + r + 1);
                *idx++ = (ushort)(b + r);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)(n * 4);
    }

    private static Vector2 Unit(Vector2 v)
    {
        var l = v.Length();
        return l < 1e-4f ? Vector2.UnitX : v / l;
    }

    private static ReadOnlySpan<float> Across => [-1, -0.8f, -0.36f, 0.12f, 0.6f, 0.88f, 1];

    /// <summary>Línea gorda (en pantalla) con el volumen de un tubo.</summary>
    private readonly unsafe void Tube(Vector2 a, Vector2 c, Vector2 b, bool bent, float w, uint col, float k)
    {
        var len = Vector2.Distance(a, c) + Vector2.Distance(c, b);
        var n = bent ? Math.Clamp((int)(len / 6), 4, 16) : 1;
        var m = Across.Length + 2;
        var tone = new Tone(col, k);
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(n * (m - 1) * 6, (n + 1) * m);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        for (var i = 0; i <= n; i++)
        {
            var t = i / (float)n;
            var p = bent ? ((1 - t) * (1 - t) * a) + (2 * (1 - t) * t * c) + (t * t * b) : Vector2.Lerp(a, b, t);
            var d = Unit(bent ? ((1 - t) * (c - a)) + (t * (b - c)) : b - a);
            var o = new Vector2(-d.Y, d.X);
            var half = (w * 0.5f) - 0.3f;
            var edge = tone.At(-o.X, -o.Y);
            *vtx++ = new ImDrawVert { Pos = p - (o * (half + 0.9f)), Uv = uv, Col = edge & 0x00FFFFFF };
            foreach (var u in Across)
            {
                edge = tone.At(o.X * u, o.Y * u);
                *vtx++ = new ImDrawVert { Pos = p + (o * half * u), Uv = uv, Col = edge };
            }

            *vtx++ = new ImDrawVert { Pos = p + (o * (half + 0.9f)), Uv = uv, Col = edge & 0x00FFFFFF };
        }

        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j + 1 < m; j++)
            {
                var q = first + (uint)((i * m) + j);
                *idx++ = (ushort)q;
                *idx++ = (ushort)(q + 1);
                *idx++ = (ushort)(q + m + 1);
                *idx++ = (ushort)q;
                *idx++ = (ushort)(q + m + 1);
                *idx++ = (ushort)(q + m);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)((n + 1) * m);
    }

    // ---------------- Pinceles sueltos ----------------

    /// <summary>Mancha que se deshace hacia fuera (sombras, coloretes, resplandores). <paramref name="core"/>: hasta dónde es maciza.</summary>
    public readonly unsafe void Soft(float x, float y, float rx, float ry, uint col, float k = 1, float core = 0)
    {
        var px = (rx + ry) * Scale * 0.5f;
        if (px < 0.8f || Hidden(P(x, y), MathF.Max(rx, ry) * Wide))
            return;
        if (!Fine)
        {
            Ellipse(x, y, rx * 0.86f, ry * 0.86f, WithAlpha(col, k * 0.6f));
            return;
        }

        ReadOnlySpan<float> rings = px < 8 ? [0.55f, 1] : [0.3f, 0.52f, 0.74f, 1];
        var n = px < 8 ? 12 : px < 40 ? 20 : 32;
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(n * (3 + ((rings.Length - 1) * 6)), (n * rings.Length) + 1);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        var mid = P(x, y);
        var (ax, ay) = (P(x + rx, y) - mid, P(x, y + ry) - mid);
        var on = Round(n);
        *vtx++ = new ImDrawVert { Pos = mid, Uv = uv, Col = WithAlpha(col, k) };
        foreach (var r in rings)
        {
            var c = WithAlpha(col, k * (1 - Step(core, 1, r)));
            foreach (var o in on)
                *vtx++ = new ImDrawVert { Pos = mid + (((ax * o.X) + (ay * o.Y)) * r), Uv = uv, Col = c };
        }

        for (var i = 0u; i < n; i++)
        {
            var j = i + 1 == n ? 0 : i + 1;
            *idx++ = (ushort)first;
            *idx++ = (ushort)(first + 1 + i);
            *idx++ = (ushort)(first + 1 + j);
            for (var r = 0u; r + 1 < rings.Length; r++)
            {
                var (a, b) = (first + 1 + (r * (uint)n), first + 1 + ((r + 1) * (uint)n));
                *idx++ = (ushort)(a + i);
                *idx++ = (ushort)(b + i);
                *idx++ = (ushort)(b + j);
                *idx++ = (ushort)(a + i);
                *idx++ = (ushort)(b + j);
                *idx++ = (ushort)(a + j);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)((n * rings.Length) + 1);
    }

    /// <summary>Trazo de tinta que afina en las puntas; <paramref name="ends"/>: el grosor de las puntas (1: igual que en medio).</summary>
    public readonly void Stroke(float x0, float y0, float cx, float cy, float x1, float y1, uint col, float thick, float ends = 0.12f)
    {
        if (Fine)
            Ribbon(P(x0, y0), P(cx, cy), P(x1, y1), col, thick * Scale, ends);
        else
            Dl.AddBezierQuadratic(P(x0, y0), P(cx, cy), P(x1, y1), col, W(thick));
    }

    private readonly unsafe void Ribbon(Vector2 a, Vector2 c, Vector2 b, uint col, float w, float ends)
    {
        var len = Vector2.Distance(a, c) + Vector2.Distance(c, b);
        if (len < 0.5f || Hidden([a, c, b], w))
            return;

        // Por debajo de un píxel no se estrecha más: se aclara.
        if (w < 1)
        {
            col = WithAlpha(col, MathF.Max(0.35f, w));
            w = 1;
        }

        var n = Math.Clamp((int)(len / 5) + 1, 2, 14);
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(n * 18, (n + 1) * 4);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        var clear = col & 0x00FFFFFF;
        for (var i = 0; i <= n; i++)
        {
            var t = i / (float)n;
            var p = ((1 - t) * (1 - t) * a) + (2 * (1 - t) * t * c) + (t * t * b);
            var d = Unit(((1 - t) * (c - a)) + (t * (b - c)));
            var o = new Vector2(-d.Y, d.X);
            var e = MathF.Abs((t * 2) - 1);
            var half = MathF.Max(0.1f, (w * 0.5f * (ends + ((1 - ends) * (1 - (e * e * e))))) - 0.35f);
            *vtx++ = new ImDrawVert { Pos = p - (o * (half + 0.9f)), Uv = uv, Col = clear };
            *vtx++ = new ImDrawVert { Pos = p - (o * half), Uv = uv, Col = col };
            *vtx++ = new ImDrawVert { Pos = p + (o * half), Uv = uv, Col = col };
            *vtx++ = new ImDrawVert { Pos = p + (o * (half + 0.9f)), Uv = uv, Col = clear };
        }

        for (var i = 0u; i < n; i++)
        {
            for (var j = 0u; j < 3; j++)
            {
                var q = first + (i * 4) + j;
                *idx++ = (ushort)q;
                *idx++ = (ushort)(q + 1);
                *idx++ = (ushort)(q + 5);
                *idx++ = (ushort)q;
                *idx++ = (ushort)(q + 5);
                *idx++ = (ushort)(q + 4);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)((n + 1) * 4);
    }

    /// <summary>Paño tensado entre dos varillas curvas que salen del mismo punto (alas, paraguas, velas): claro donde abomba y oscuro junto a ellas.</summary>
    public readonly unsafe void Web(Vector2 root, Vector2 bend0, Vector2 tip0, Vector2 bend1, Vector2 tip1, Vector2 dip, uint near, uint far, uint rim)
    {
        const int nx = 9;
        const int ny = 7;
        static Vector2 Q(Vector2 a, Vector2 c, Vector2 b, float t) => ((1 - t) * (1 - t) * a) + (2 * (1 - t) * t * c) + (t * t * b);
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve((nx - 1) * (ny - 1) * 6, nx * ny);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        for (var j = 0; j < ny; j++)
        {
            var r = j / (ny - 1f);
            for (var i = 0; i < nx; i++)
            {
                var s = i / (nx - 1f);
                var p = Vector2.Lerp(Q(root, bend0, tip0, r), Q(root, bend1, tip1, r), s) + ((Q(tip0, dip, tip1, s) - Vector2.Lerp(tip0, tip1, s)) * r * r);
                var c = Mix(near, far, Step(0.05f, 0.9f, r));
                c = Mix(c, rim, 0.5f * Step(0.6f, 1, r));
                var bill = MathF.Cos(s * MathF.PI);
                c = bill < 0 ? Mix(c, near, 0.55f * Step(0, -1, bill)) : Mix(c, bill > 0.8f ? near : rim, bill > 0.8f ? 0.45f * Step(0.8f, 1, bill) : 0.34f * Step(0.1f, 0.65f, bill));
                *vtx++ = new ImDrawVert { Pos = P(p), Uv = uv, Col = c };
            }
        }

        for (var j = 0u; j + 1 < ny; j++)
        {
            for (var i = 0u; i + 1 < nx; i++)
            {
                var a = first + (j * nx) + i;
                *idx++ = (ushort)a;
                *idx++ = (ushort)(a + 1);
                *idx++ = (ushort)(a + nx + 1);
                *idx++ = (ushort)a;
                *idx++ = (ushort)(a + nx + 1);
                *idx++ = (ushort)(a + nx);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (nx * ny);
    }

    /// <summary>
    /// Mata de hojas de borde ondulado. La luz es la de la copa entera (centro y radio en <paramref name="whole"/>), no la de cada mata:
    /// así varias juntas parecen follaje y no bolas.
    /// </summary>
    public readonly unsafe void Clump(float x, float y, float r, float squash, float turn, Vector3 whole, uint hi, uint mid, uint low)
    {
        var px = r * Scale;
        if (px < 0.6f || Hidden(P(x, y), r * MathF.Max(1, squash) * Wide * 1.1f))
            return;
        var bumps = px < 5 ? 6 : px < 16 ? 8 : 11;
        var per = px < 5 ? 2 : px < 16 ? 3 : 5;
        var n = bumps * per;
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(n * 15, (n * 3) + 1);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        uint Paint(float lx, float ly, float nx, float ny)
        {
            var g = ((lx - whole.X) * -0.5f / whole.Z) + ((ly - whole.Y) * -0.86f / (whole.Z * squash));
            var t = 0.5f + (0.36f * Math.Clamp(g, -1.1f, 1.1f)) + (0.24f * ((nx * -0.5f) + (ny * -0.86f)));
            return t < 0.5f ? Mix(low, mid, MathF.Max(0, t * 2)) : Mix(mid, hi, MathF.Min(1, (t - 0.5f) * 2));
        }

        *vtx++ = new ImDrawVert { Pos = P(x, y), Uv = uv, Col = Paint(x, y, 0.1f, -0.1f) };
        var feather = 0.45f / MathF.Max(1, px);
        for (var i = 0; i < n; i++)
        {
            var a = turn + (i * MathF.Tau / n);
            var (s, c) = MathF.SinCos(a);
            var w = 0.9f + (0.13f * MathF.Sqrt(MathF.Abs(MathF.Sin(i * MathF.PI / per))));
            var col = Paint(x + (c * r), y + (s * r * squash), c, s);
            *vtx++ = new ImDrawVert { Pos = P(x + (c * r * w * 0.62f), y + (s * r * squash * w * 0.62f)), Uv = uv, Col = Paint(x + (c * r * 0.6f), y + (s * r * squash * 0.6f), c * 0.45f, s * 0.45f) };
            *vtx++ = new ImDrawVert { Pos = P(x + (c * r * (w - feather)), y + (s * r * squash * (w - feather))), Uv = uv, Col = col };
            *vtx++ = new ImDrawVert { Pos = P(x + (c * r * (w + feather)), y + (s * r * squash * (w + feather))), Uv = uv, Col = col & 0x00FFFFFF };
        }

        for (var i = 0u; i < n; i++)
        {
            var (a, b) = (first + 1 + (i * 3), first + 1 + ((i + 1 == n ? 0 : i + 1) * 3));
            *idx++ = (ushort)first;
            *idx++ = (ushort)a;
            *idx++ = (ushort)b;
            for (var k = 0u; k < 2; k++)
            {
                *idx++ = (ushort)(a + k);
                *idx++ = (ushort)(a + k + 1);
                *idx++ = (ushort)(b + k + 1);
                *idx++ = (ushort)(a + k);
                *idx++ = (ushort)(b + k + 1);
                *idx++ = (ushort)(b + k);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)((n * 3) + 1);
    }

    /// <summary>Cuadrilátero que pasa del color del lado a-b al del lado d-c.</summary>
    public readonly unsafe void Veil(Vector2 a, Vector2 b, Vector2 c, Vector2 d, uint ca, uint cb, uint cc, uint cd)
    {
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve(6, 4);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        *vtx++ = new ImDrawVert { Pos = P(a), Uv = uv, Col = ca };
        *vtx++ = new ImDrawVert { Pos = P(b), Uv = uv, Col = cb };
        *vtx++ = new ImDrawVert { Pos = P(c), Uv = uv, Col = cc };
        *vtx++ = new ImDrawVert { Pos = P(d), Uv = uv, Col = cd };
        *idx++ = (ushort)first;
        *idx++ = (ushort)(first + 1);
        *idx++ = (ushort)(first + 2);
        *idx++ = (ushort)first;
        *idx++ = (ushort)(first + 2);
        *idx++ = (ushort)(first + 3);
        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + 4;
    }

    /// <summary>Malla de <paramref name="w"/> por <paramref name="h"/> puntos, cada uno con su color: para modelar cuerpos con todos sus tonos.</summary>
    public readonly unsafe void Sheet(int w, int h, ReadOnlySpan<Vector2> pts, ReadOnlySpan<uint> cols)
    {
        var n = w * h;
        Span<Vector2> on = n <= 512 ? stackalloc Vector2[n] : new Vector2[n];
        for (var i = 0; i < n; i++)
            on[i] = P(pts[i]);
        if (Hidden(on, 1))
            return;
        var uv = ImGui.GetFontTexUvWhitePixel();
        Dl.PrimReserve((w - 1) * (h - 1) * 6, n);
        var first = Dl.VtxCurrentIdx;
        var vtx = Dl.Handle->VtxWritePtr;
        var idx = Dl.Handle->IdxWritePtr;
        for (var i = 0; i < n; i++)
            *vtx++ = new ImDrawVert { Pos = on[i], Uv = uv, Col = cols[i] };
        for (var y = 0; y + 1 < h; y++)
        {
            for (var x = 0; x + 1 < w; x++)
            {
                var a = first + (uint)((y * w) + x);
                *idx++ = (ushort)a;
                *idx++ = (ushort)(a + 1);
                *idx++ = (ushort)(a + w + 1);
                *idx++ = (ushort)a;
                *idx++ = (ushort)(a + w + 1);
                *idx++ = (ushort)(a + w);
            }
        }

        Dl.Handle->VtxWritePtr = vtx;
        Dl.Handle->IdxWritePtr = idx;
        Dl.Handle->VtxCurrentIdx = first + (uint)n;
    }

    /// <summary>Rayo de luz: más vivo por el centro, se apaga hacia los lados y hacia abajo.</summary>
    public readonly void Beam(float x0, float y0, float w0, float x1, float y1, float w1, uint col)
    {
        var none = col & 0x00FFFFFF;
        var (top, mid, low) = (new Vector2(x0, y0), new Vector2(x0 + ((x1 - x0) * 0.6f), y0 + ((y1 - y0) * 0.6f)), new Vector2(x1, y1));
        var (a, b, c) = (w0 / 2, (w0 + ((w1 - w0) * 0.6f)) / 2, w1 / 2);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            Veil(top, top + new Vector2(a * s, 0), mid + new Vector2(b * s, 0), mid, col, none, none, WithAlpha(col, 0.75f));
            Veil(mid, mid + new Vector2(b * s, 0), low + new Vector2(c * s, 0), low, WithAlpha(col, 0.75f), none, none, none);
        }
    }
}
