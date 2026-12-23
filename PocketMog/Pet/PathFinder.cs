using System;
using System.Collections.Generic;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>Busca por dónde ir de un punto a otro rodeando lo que estorbe. Lo usan la granja (a pie y en tractor) y el granero.</summary>
public static class PathFinder
{
    /// <summary>Se puede ir en línea recta.</summary>
    public static bool Straight(Vector2 a, Vector2 b, Func<Vector2, bool> free)
    {
        var n = (int)(Vector2.Distance(a, b) / 4) + 1;
        for (var i = 1; i <= n; i++)
        {
            if (!free(Vector2.Lerp(a, b, i / (float)n)))
                return false;
        }

        return true;
    }

    /// <summary>Los puntos por los que hay que pasar, sin contar el de salida. Si no se puede llegar, hasta lo más cerca.</summary>
    public static List<Vector2> Find(Vector2 from, Vector2 to, Func<Vector2, bool> free, float cell = 18)
    {
        if (Straight(from, to, free))
            return new List<Vector2> { to };

        // La cuadrícula nace en el punto de salida, así que ese siempre está en el centro de una casilla.
        Vector2 Mid((int X, int Y) k) => from + (new Vector2(k.X, k.Y) * cell);
        var goal = ((int)MathF.Round((to.X - from.X) / cell), (int)MathF.Round((to.Y - from.Y) / cell));
        var known = new Dictionary<(int, int), bool>();
        bool Ok((int X, int Y) k)
        {
            if (!known.TryGetValue(k, out var ok))
                known[k] = ok = k == (0, 0) || free(Mid(k));
            return ok;
        }

        var cost = new Dictionary<(int X, int Y), float> { [(0, 0)] = 0 };
        var back = new Dictionary<(int X, int Y), (int X, int Y)>();
        var open = new PriorityQueue<(int X, int Y), float>();
        var done = new HashSet<(int, int)>();
        open.Enqueue((0, 0), 0);
        var (near, nearest) = ((X: 0, Y: 0), Vector2.Distance(from, to));
        while (open.TryDequeue(out var k, out _) && done.Count < 9000)
        {
            if (!done.Add(k))
                continue;
            var left = Vector2.Distance(Mid(k), to);
            if (left < nearest)
                (near, nearest) = (k, left);
            if (k == goal || (left < cell * 1.5f && Straight(Mid(k), to, free)))
            {
                near = k;
                break;
            }

            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var n = (X: k.X + dx, Y: k.Y + dy);
                    if ((dx == 0 && dy == 0) || !Ok(n) || (dx != 0 && dy != 0 && (!Ok((n.X, k.Y)) || !Ok((k.X, n.Y)))))
                        continue;
                    var c = cost[k] + (dx != 0 && dy != 0 ? 1.414f : 1);
                    if (cost.TryGetValue(n, out var old) && old <= c)
                        continue;
                    cost[n] = c;
                    back[n] = k;
                    open.Enqueue(n, c + (Vector2.Distance(Mid(n), to) / cell));
                }
            }
        }

        var points = new List<Vector2>();
        for (var k = near; k != (0, 0); k = back[k])
            points.Add(Mid(k));
        points.Reverse();
        if (Straight(points.Count > 0 ? points[^1] : from, to, free))
            points.Add(to);

        // Del camino a cuadros se quedan solo las esquinas que hacen falta.
        var path = new List<Vector2>();
        var at = from;
        for (var i = 0; i < points.Count;)
        {
            var far = i;
            for (var j = points.Count - 1; j > i; j--)
            {
                if (Straight(at, points[j], free))
                {
                    far = j;
                    break;
                }
            }

            path.Add(at = points[far]);
            i = far + 1;
        }

        return path;
    }
}
