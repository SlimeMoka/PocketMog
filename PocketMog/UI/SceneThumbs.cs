using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// Miniaturas de paisajes. Un paisaje entero son muchísimos triángulos, así que la primera vez se dibuja y se guarda ya
/// recortado y sin lo que a ese tamaño no se ve; las siguientes solo se copia, y se pueden enseñar muchas a la vez.
/// </summary>
internal static unsafe class SceneThumbs
{
    /// <summary>Los puntos se ajustan a trocitos de píxel de este tamaño: lo más pequeño se junta y desaparece sin dejar huecos.</summary>
    private const float Grid = 0.5f;

    /// <summary>Lo que se guarda como mucho, antes de empezar de nuevo.</summary>
    private const int Most = 90;

    private static readonly Dictionary<(string, int, int), (ImDrawVert[] Vtx, ushort[] Idx)> Saved = new();
    private static readonly List<ImDrawVert> Vtx = new();
    private static readonly List<ushort> Idx = new();
    private static readonly Dictionary<(int, int, uint), ushort> Map = new();
    private static Vector2 white;

    /// <summary>Dibuja la miniatura. <paramref name="live"/>: con movimiento (más caro; solo para la señalada).</summary>
    public static void Draw(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, Action<Vector2, Vector2> scene, bool live = false)
    {
        // A píxeles enteros: así la copia queda igual de nítida en cualquier sitio.
        min = new Vector2(MathF.Floor(min.X), MathF.Floor(min.Y));
        max = new Vector2(MathF.Floor(max.X), MathF.Floor(max.Y));
        var size = max - min;
        if (size.X < 4 || size.Y < 4)
            return;
        var uv = ImGui.GetFontTexUvWhitePixel();
        if (uv != white || Saved.Count > Most)
        {
            Saved.Clear();
            white = uv;
        }

        var key = (id, (int)size.X, (int)size.Y);
        if (!live && Saved.TryGetValue(key, out var got))
        {
            Paste(dl, min, got.Vtx, got.Idx);
            return;
        }

        var (seen0, seen1) = (dl.GetClipRectMin(), dl.GetClipRectMax());
        var whole = seen0.X <= min.X && seen0.Y <= min.Y && seen1.X >= max.X && seen1.Y >= max.Y;
        dl.PushClipRect(min, max, true);
        dl.AddDrawCmd();
        var from = dl.IdxBuffer.Size;
        scene(min, max);
        if (whole && !live)
            Keep(dl, from, min, key);
        dl.PopClipRect();
    }

    private static void Paste(ImDrawListPtr dl, Vector2 min, ImDrawVert[] vtx, ushort[] idx)
    {
        if (idx.Length == 0)
            return;
        dl.PrimReserve(idx.Length, vtx.Length);
        var first = dl.VtxCurrentIdx;
        var v = dl.Handle->VtxWritePtr;
        for (var i = 0; i < vtx.Length; i++)
        {
            v[i] = vtx[i];
            v[i].Pos += min;
        }

        var n = dl.Handle->IdxWritePtr;
        for (var i = 0; i < idx.Length; i++)
            n[i] = (ushort)(first + idx[i]);
        dl.Handle->VtxWritePtr += vtx.Length;
        dl.Handle->IdxWritePtr += idx.Length;
        dl.Handle->VtxCurrentIdx += (uint)vtx.Length;
    }

    private static void Keep(ImDrawListPtr dl, int from, Vector2 origin, (string, int Wide, int High) key)
    {
        Vtx.Clear();
        Idx.Clear();
        Map.Clear();
        var verts = (ImDrawVert*)dl.VtxBuffer.Data;
        var indices = (ushort*)dl.IdxBuffer.Data;
        for (var c = 0; c < dl.CmdBuffer.Size; c++)
        {
            var cmd = dl.CmdBuffer[c];
            var end = c == dl.CmdBuffer.Size - 1 ? dl.IdxBuffer.Size : (int)(cmd.IdxOffset + cmd.ElemCount);
            if (end <= from)
                continue;
            var clip = cmd.ClipRect - new Vector4(origin, origin.X, origin.Y);
            for (var i = Math.Max(from, (int)cmd.IdxOffset); i + 2 < end; i += 3)
            {
                var (a, b, d) = (indices[i] + cmd.VtxOffset, indices[i + 1] + cmd.VtxOffset, indices[i + 2] + cmd.VtxOffset);
                var (va, vb, vd) = (verts[a], verts[b], verts[d]);
                va.Pos = Snap(va.Pos - origin);
                vb.Pos = Snap(vb.Pos - origin);
                vd.Pos = Snap(vd.Pos - origin);
                var edge = vb.Pos - va.Pos;
                var other = vd.Pos - va.Pos;
                if ((edge.X * other.Y) - (edge.Y * other.X) == 0 || ((va.Col | vb.Col | vd.Col) >> 24) == 0)
                    continue;
                var (lo, hi) = (Vector2.Min(va.Pos, Vector2.Min(vb.Pos, vd.Pos)), Vector2.Max(va.Pos, Vector2.Max(vb.Pos, vd.Pos)));
                if (hi.X <= clip.X || hi.Y <= clip.Y || lo.X >= clip.Z || lo.Y >= clip.W)
                    continue;
                if (lo.X >= clip.X && lo.Y >= clip.Y && hi.X <= clip.Z && hi.Y <= clip.W)
                {
                    Idx.Add(Index(va));
                    Idx.Add(Index(vb));
                    Idx.Add(Index(vd));
                }
                else
                {
                    Cut(va, vb, vd, clip);
                }

                // No cabe en una sola tanda: se queda sin guardar.
                if (Vtx.Count > 60000)
                    return;
            }
        }

        Saved[key] = Hidden(key.Wide, key.High);
    }

    /// <summary>Quita lo que queda tapado por algo opaco que va delante (en un bosque, más de la mitad) y devuelve lo que se ve.</summary>
    private static (ImDrawVert[] Vtx, ushort[] Idx) Hidden(int wide, int high)
    {
        var (w, h) = ((int)(wide / Grid), (int)(high / Grid));
        var full = new bool[w * h];
        var keep = new bool[Idx.Count / 3];
        for (var t = keep.Length - 1; t >= 0; t--)
        {
            var (va, vb, vc) = (Vtx[Idx[t * 3]], Vtx[Idx[(t * 3) + 1]], Vtx[Idx[(t * 3) + 2]]);
            var (a, b, c) = (va.Pos / Grid, vb.Pos / Grid, vc.Pos / Grid);
            var solid = (va.Col & vb.Col & vc.Col) >> 24 == 255;
            var turn = ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
            if (turn < 0)
                (b, c) = (c, b);
            var (x0, x1) = (Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))), Math.Min(w, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X)))));
            var (y0, y1) = (Math.Max(0, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), Math.Min(h, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)))));
            for (var y = y0; y < y1; y++)
            {
                for (var x = x0; x < x1; x++)
                {
                    if (full[(y * w) + x])
                        continue;
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    if (Side(a, b, p) < 0 || Side(b, c, p) < 0 || Side(c, a, p) < 0)
                        continue;
                    keep[t] = true;
                    if (solid)
                        full[(y * w) + x] = true;
                }
            }
        }

        var map = new int[Vtx.Count];
        Array.Fill(map, -1);
        var vtx = new List<ImDrawVert>();
        var idx = new List<ushort>();
        for (var i = 0; i < Idx.Count; i++)
        {
            if (!keep[i / 3])
                continue;
            var old = Idx[i];
            if (map[old] < 0)
            {
                map[old] = vtx.Count;
                vtx.Add(Vtx[old]);
            }

            idx.Add((ushort)map[old]);
        }

        return (vtx.ToArray(), idx.ToArray());
    }

    private static float Side(Vector2 a, Vector2 b, Vector2 p) => ((b.X - a.X) * (p.Y - a.Y)) - ((b.Y - a.Y) * (p.X - a.X));

    private static Vector2 Snap(Vector2 p) => new(MathF.Round(p.X / Grid) * Grid, MathF.Round(p.Y / Grid) * Grid);

    /// <summary>El punto, o el que ya hay igual (mismo sitio y mismo color).</summary>
    private static ushort Index(ImDrawVert v)
    {
        var at = ((int)(v.Pos.X / Grid), (int)(v.Pos.Y / Grid), v.Col);
        if (Map.TryGetValue(at, out var i))
            return i;
        i = (ushort)Vtx.Count;
        Vtx.Add(v);
        Map[at] = i;
        return i;
    }

    /// <summary>Recorta un triángulo que se sale del cuadro y guarda lo que queda dentro.</summary>
    private static void Cut(ImDrawVert a, ImDrawVert b, ImDrawVert c, Vector4 clip)
    {
        Span<ImDrawVert> poly = stackalloc ImDrawVert[9];
        Span<ImDrawVert> next = stackalloc ImDrawVert[9];
        (poly[0], poly[1], poly[2]) = (a, b, c);
        var n = 3;
        for (var side = 0; side < 4 && n > 0; side++)
        {
            var m = 0;
            for (var i = 0; i < n; i++)
            {
                var (p, q) = (poly[i], poly[(i + 1) % n]);
                var (dp, dq) = (Inside(p.Pos, clip, side), Inside(q.Pos, clip, side));
                if (dp >= 0)
                    next[m++] = p;
                if ((dp >= 0) == (dq >= 0))
                    continue;
                var k = dp / (dp - dq);
                next[m++] = new ImDrawVert { Pos = Vector2.Lerp(p.Pos, q.Pos, k), Uv = Vector2.Lerp(p.Uv, q.Uv, k), Col = Blend(p.Col, q.Col, k) };
            }

            n = m;
            next[..n].CopyTo(poly);
        }

        if (n < 3)
            return;
        var first = Vtx.Count;
        for (var i = 0; i < n; i++)
            Vtx.Add(poly[i]);
        for (var i = 2; i < n; i++)
        {
            Idx.Add((ushort)first);
            Idx.Add((ushort)(first + i - 1));
            Idx.Add((ushort)(first + i));
        }
    }

    private static float Inside(Vector2 p, Vector4 clip, int side) => side switch
    {
        0 => p.X - clip.X,
        1 => p.Y - clip.Y,
        2 => clip.Z - p.X,
        _ => clip.W - p.Y,
    };

    private static uint Blend(uint a, uint b, float k)
    {
        uint c = 0;
        for (var i = 0; i < 32; i += 8)
            c |= (uint)MathF.Round((((a >> i) & 255) * (1 - k)) + (((b >> i) & 255) * k)) << i;
        return c;
    }
}
