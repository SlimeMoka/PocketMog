using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>
/// Sellos: lo que no se mueve (la madera y la piedra de las ventanas, los relieves) se dibuja una vez y después solo se copia,
/// exactamente igual. Se vuelve a dibujar si cambia de tamaño, de estilo o de escala.
/// </summary>
internal static unsafe class Stamp
{
    /// <summary>Lo que se guarda como mucho, antes de empezar de nuevo.</summary>
    private const int Most = 420;

    private static readonly Dictionary<(string, int, int, int), (ImDrawVert[] Vtx, ushort[] Idx)> Saved = new();
    /// <summary>Lo que ya se ha dibujado alguna vez: a la segunda se guarda.</summary>
    private static readonly HashSet<(string, int, int, int)> Seen = new();
    private static Vector2 white;

    private static (string, int, int, int) Key(string id, Vector2 size, int look) => (id, (int)(size.X * 4), (int)(size.Y * 4), look);

    /// <summary>Copia el sello, si lo hay. Si no, hay que dibujarlo y llamar luego a <see cref="Keep"/>.</summary>
    public static bool Paste(ImDrawListPtr dl, string id, Vector2 at, Vector2 size, int look)
    {
        var uv = ImGui.GetFontTexUvWhitePixel();
        if (uv != white || Saved.Count > Most)
        {
            Saved.Clear();
            Seen.Clear();
            white = uv;
        }

        if (!Saved.TryGetValue(Key(id, size, look), out var got))
            return false;
        dl.PrimReserve(got.Idx.Length, got.Vtx.Length);
        var first = dl.VtxCurrentIdx;
        var v = dl.Handle->VtxWritePtr;
        for (var i = 0; i < got.Vtx.Length; i++)
        {
            v[i] = got.Vtx[i];
            v[i].Pos += at;
        }

        var n = dl.Handle->IdxWritePtr;
        for (var i = 0; i < got.Idx.Length; i++)
            n[i] = (ushort)(first + got.Idx[i]);
        dl.Handle->VtxWritePtr += got.Vtx.Length;
        dl.Handle->IdxWritePtr += got.Idx.Length;
        dl.Handle->VtxCurrentIdx += (uint)got.Vtx.Length;
        return true;
    }

    /// <summary>Por dónde va el dibujo: se apunta antes de dibujar lo que se quiere guardar.</summary>
    public static (int Vtx, int Idx) Mark(ImDrawListPtr dl) => (dl.VtxBuffer.Size, dl.IdxBuffer.Size);

    /// <summary>Guarda lo dibujado desde la marca. Mientras se está cambiando de tamaño no guarda nada: solo si se repite.</summary>
    public static void Keep(ImDrawListPtr dl, string id, Vector2 at, Vector2 size, int look, (int Vtx, int Idx) mark)
    {
        var key = Key(id, size, look);
        if (Seen.Count > 3000)
            Seen.Clear();
        var first = Seen.Add(key);
        var count = dl.VtxBuffer.Size - mark.Vtx;
        if (first || count is <= 0 or > 60000)
            return;
        var verts = (ImDrawVert*)dl.VtxBuffer.Data;
        var indices = (ushort*)dl.IdxBuffer.Data;
        var idx = new ushort[dl.IdxBuffer.Size - mark.Idx];
        var done = 0;
        for (var c = 0; c < dl.CmdBuffer.Size; c++)
        {
            var cmd = dl.CmdBuffer[c];
            var end = c == dl.CmdBuffer.Size - 1 ? dl.IdxBuffer.Size : (int)(cmd.IdxOffset + cmd.ElemCount);
            for (var i = Math.Max(mark.Idx, (int)cmd.IdxOffset); i < end; i++)
            {
                var v = indices[i] + (long)cmd.VtxOffset - mark.Vtx;
                if (v < 0 || v >= count)
                    return;
                idx[done++] = (ushort)v;
            }
        }

        if (done != idx.Length)
            return;
        var vtx = new ImDrawVert[count];
        for (var i = 0; i < count; i++)
        {
            vtx[i] = verts[mark.Vtx + i];
            vtx[i].Pos -= at;
        }

        Saved[key] = (vtx, idx);
    }
}
