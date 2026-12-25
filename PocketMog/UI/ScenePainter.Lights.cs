using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

public static unsafe partial class ScenePainter
{
    private record struct Glow(Vector2 Pos, float Radius, uint Color, int From);

    private static readonly List<Glow> Lights = new();

    private static readonly Vector2[] Samples = { Vector2.Zero, new(0.6f, 0), new(-0.6f, 0), new(0, 0.6f), new(0, -0.6f) };

    public static void AddLight(Vector2 pos, float radius, uint color) => Lights.Add(new Glow(pos, radius, color, -1));

    public static void SealLights(ImDrawListPtr dl)
    {
        for (var i = Lights.Count - 1; i >= 0 && Lights[i].From < 0; i--)
            Lights[i] = Lights[i] with { From = dl.IdxBuffer.Size };
    }

    private static float[] Visible(ImDrawListPtr dl, List<Glow> lights)
    {
        var seen = new float[lights.Count];
        Array.Fill(seen, 1f);
        var hidden = new int[lights.Count];
        var first = int.MaxValue;
        var lo = new Vector2(float.MaxValue);
        var hi = new Vector2(float.MinValue);
        foreach (var l in lights)
        {
            if (l.From < 0)
                continue;
            first = Math.Min(first, l.From);
            lo = Vector2.Min(lo, l.Pos - new Vector2(l.Radius));
            hi = Vector2.Max(hi, l.Pos + new Vector2(l.Radius));
        }

        if (first >= dl.IdxBuffer.Size)
            return seen;

        var vtx = dl.VtxBuffer.Data;
        var idx = dl.IdxBuffer.Data;
        var vtxCount = dl.VtxBuffer.Size;
        for (var n = 0; n < dl.CmdBuffer.Size; n++)
        {
            var cmd = dl.CmdBuffer[n];
            var start = (int)cmd.IdxOffset;
            var end = Math.Min(start + (int)cmd.ElemCount, dl.IdxBuffer.Size);
            var baseVtx = (int)cmd.VtxOffset;
            for (var i = start + (Math.Max(0, first - start) / 3 * 3); i + 2 < end; i += 3)
            {
                int ia = baseVtx + idx[i], ib = baseVtx + idx[i + 1], ic = baseVtx + idx[i + 2];
                if (ia >= vtxCount || ib >= vtxCount || ic >= vtxCount)
                    continue;

                if (vtx[ia].Col >> 24 < 200 || vtx[ib].Col >> 24 < 200 || vtx[ic].Col >> 24 < 200)
                    continue;
                var a = vtx[ia].Pos;
                var b = vtx[ib].Pos;
                var c = vtx[ic].Pos;
                var tMin = Vector2.Min(a, Vector2.Min(b, c));
                var tMax = Vector2.Max(a, Vector2.Max(b, c));
                if (tMax.X < lo.X || tMin.X > hi.X || tMax.Y < lo.Y || tMin.Y > hi.Y)
                    continue;
                for (var k = 0; k < lights.Count; k++)
                {
                    var l = lights[k];
                    if (l.From < 0 || i < l.From || hidden[k] == 31)
                        continue;
                    if (tMax.X < l.Pos.X - l.Radius || tMin.X > l.Pos.X + l.Radius || tMax.Y < l.Pos.Y - l.Radius || tMin.Y > l.Pos.Y + l.Radius)
                        continue;
                    for (var p = 0; p < Samples.Length; p++)
                    {
                        if ((hidden[k] & (1 << p)) == 0 && Inside(l.Pos + (Samples[p] * l.Radius), a, b, c))
                            hidden[k] |= 1 << p;
                    }
                }
            }
        }

        for (var k = 0; k < seen.Length; k++)
            seen[k] = 1 - (BitOperations.PopCount((uint)hidden[k]) / (float)Samples.Length);
        return seen;
    }

    private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        var d1 = ((p.X - b.X) * (a.Y - b.Y)) - ((a.X - b.X) * (p.Y - b.Y));
        var d2 = ((p.X - c.X) * (b.Y - c.Y)) - ((b.X - c.X) * (p.Y - c.Y));
        var d3 = ((p.X - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (p.Y - a.Y));
        return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0));
    }
}
