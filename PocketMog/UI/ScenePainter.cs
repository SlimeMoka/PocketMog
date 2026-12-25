using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Pet;

namespace PocketMog.UI;

public static partial class ScenePainter
{
    public const float FloorAt = 0.74f;

    private const float H = 330f;

    public const float WideW = 600f;
    public const float CoreW = 440f;

    public const float WideRatio = WideW / H;

    private static bool wideHouse;
    private const float F = H * FloorAt;

    private static readonly List<Glow> Lanterns = new();

    public static float Hour { get; set; } = 12;

    public static bool IsIndoor(string bg) => bg is "bg_house" or "bg_saucer" or "bg_sharlayan_b" || IsNewInterior(bg);

    public static (float Day, float Dusk) LightAt(float hour)
    {
        float day;
        if (hour < 5 || hour >= 20.5f)
            day = 0;
        else if (hour < 7)
            day = (hour - 5) / 2;
        else if (hour < 17.5f)
            day = 1;
        else
            day = 1 - ((hour - 17.5f) / 3);
        var dusk = MathF.Max(0, 1 - (MathF.Abs(hour - 18.6f) / 1.8f)) + MathF.Max(0, 1 - (MathF.Abs(hour - 6.2f) / 1.4f));
        return (Math.Clamp(day, 0, 1), Math.Clamp(dusk, 0, 1));
    }

    private readonly struct Ctx
    {
        public readonly ImDrawListPtr Dl;
        public readonly Vg Vg;
        public readonly Vector2 Min;
        public readonly Vector2 Max;
        public readonly float S;
        public readonly float W;
        public readonly float T;
        public readonly float Day;
        public readonly float Dusk;

        public Ctx(ImDrawListPtr dl, Vector2 min, Vector2 max, float t, float hour)
        {
            Dl = dl;
            Min = min;
            Max = max;
            S = (max.Y - min.Y) / H;
            W = (max.X - min.X) / S;
            Vg = new Vg(dl, min, S);
            T = t;
            (Day, Dusk) = LightAt(hour);
        }

        public Ctx(Ctx b, Vector2 origin, float k)
        {
            (Dl, Min, Max, W, T, Day, Dusk) = (b.Dl, origin, b.Max, b.W, b.T, b.Day, b.Dusk);
            S = b.S * k;
            Vg = new Vg(b.Dl, origin, S);
        }

        public float Night => 1 - Day;

        public bool Wide => wideHouse;

        public Vector2 P(float x, float y) => Min + (new Vector2(x, y) * S);

        public void Grad(float y0, float y1, uint top, uint bottom)
            => Dl.AddRectFilledMultiColor(P(0, y0), new Vector2(Max.X, Min.Y + (y1 * S)), top, top, bottom, bottom);

        public void Band(float y0, float y1, uint col) => Dl.AddRectFilled(P(0, y0), new Vector2(Max.X, Min.Y + (y1 * S)), col);

        public void Light(float x, float y, float r, uint col) => AddLight(P(x, y), r * S, col);
    }

    public static void Background(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float time, bool light = true, bool wide = false)
    {
        wideHouse = wide;
        Lights.Clear();
        Lanterns.Clear();
        var c = new Ctx(dl, min, max, time, Hour);
        var place = PlaceOf(id, out var b);

        if (place != null)
            DrawPlace(c, place, b);
        else if (!DrawInterior(c, id))
            DrawClassic(c, id);

        if (wide)
            rightWingTaken = id == "bg_marble";

        wideHouse = false;
        SealLights(dl);

        tonberryPending = null;
        tonberryPath = null;
        if (id == TonberryBg)
        {
            if (light)
                DrawTonberryWalker(dl, min, max, time);
            else
                tonberryPending = (min, max, time);
        }

        if (light)
            Foreground(dl, min, max, id, time);

        if (light)
            Lighting(dl, min, max, id, time);
    }

    private static void PaintLight(ImDrawListPtr dl, Glow light, float glow, float seen, float time)
    {
        var (pos, r, col, _) = light;
        var flick = (0.9f + (0.1f * MathF.Sin((time * 7) + pos.X))) * seen;
        var core = Vg.Lighten(col, 0.35f);
        dl.AddCircleFilled(pos, r * 3.4f, Vg.WithAlpha(col, 0.08f * glow * flick), 24);
        dl.AddCircleFilled(pos, r * 2.3f, Vg.WithAlpha(col, 0.13f * glow * flick), 20);
        dl.AddCircleFilled(pos, r * 1.5f, Vg.WithAlpha(col, 0.2f * glow * flick), 18);
        dl.AddCircleFilled(pos, r, Vg.WithAlpha(core, 0.3f * glow * flick), 16);
        dl.AddCircleFilled(pos, r * 0.62f, Vg.WithAlpha(core, 0.4f * glow * flick), 14);
    }

    public static void Lighting(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float time)
    {
        var c = new Ctx(dl, min, max, time, Hour);
        var indoor = IsIndoor(id);
        var seen = Visible(dl, Lights);
        var night = c.Night * (indoor ? 0.45f : 1f);
        if (c.Dusk > 0.01f && !indoor)
            dl.AddRectFilled(min, max, Vg.Col(255, 120, 60, (int)(c.Dusk * 45)));
        if (night > 0.01f)
            dl.AddRectFilled(min, max, Vg.Col(14, 18, 56, (int)(night * 135)));

        var glow = indoor ? 0.3f + (0.6f * c.Night) : (0.15f + (0.85f * c.Night));
        for (var i = 0; i < Lights.Count; i++)
        {
            if (seen[i] > 0)
                PaintLight(dl, Lights[i], glow, seen[i], time);
        }
    }

    public static string? PlaceOf(string id, out bool b)
    {
        b = id.EndsWith("_b", StringComparison.Ordinal);
        if (!id.StartsWith("bg_", StringComparison.Ordinal) || !(b || id.EndsWith("_a", StringComparison.Ordinal)))
            return null;
        return id[3..^2];
    }

    public static (Vector2 Min, Vector2 Max) Core(Vector2 min, Vector2 max, bool wide)
    {
        if (!wide)
            return (min, max);
        var half = (max.Y - min.Y) / H * CoreW / 2;
        var middle = (min.X + max.X) / 2;
        return (new Vector2(middle - half, min.Y), new Vector2(middle + half, max.Y));
    }

    public const float WideReach = ((WideW - CoreW) / 2 / CoreW) - 0.03f;

    public static Vector2 DefaultSpot(Slot slot)
    {
        float Y(float fromFloor) => FloorAt + (fromFloor / H);

        if (FurnitureSpots.Turn(slot) is > 0 and var turn)
        {
            var first = DefaultSpot(FurnitureSpots.Base(slot));
            var side = first.X > 0.5f ? -1 : 1;
            var up = FurnitureSpots.IsCeiling(slot) ? 0 : (turn % 3) * 5 / H;
            return new(Math.Clamp(first.X + (side * (turn % 8) * 42 / CoreW), 0, 1), first.Y - up);
        }

        return slot switch
        {
            Slot.WallLeft => new(0.2f, Y(-90)),
            Slot.WallRight => new(0.8f, Y(-110)),
            Slot.Ceiling => new(0.5f, 0),
            Slot.FloorBack => new(0.32f, Y(2)),
            Slot.Rug => new(0.5f, Y(40)),
            Slot.FloorLeft => new(0.13f, Y(18)),
            Slot.FloorRight => new(0.87f, Y(18)),
            Slot.FloorFront => new(0.84f, Y(76)),
            Slot.WallFarLeft => new(-22 / CoreW, Y(-90)),
            Slot.WallFarRight => new(462 / CoreW, Y(-110)),
            Slot.CeilingLeft => new(0.2f, 0),
            Slot.CeilingRight => new(0.8f, 0),
            Slot.FloorFarLeft => new(-28 / CoreW, Y(12)),
            Slot.FloorFarRight => new(468 / CoreW, Y(12)),
            Slot.FloorBackRight => new(0.68f, Y(2)),
            _ => new(0.5f, FloorAt),
        };
    }

    public static (Vector2 Min, Vector2 Max) Bounds(Slot slot) => FurnitureSpots.Base(slot) switch
    {
        Slot.Ceiling or Slot.CeilingLeft or Slot.CeilingRight => (new(-50, 0), new(50, 80)),
        Slot.Rug => (new(-70, -16), new(70, 16)),
        Slot.WallLeft or Slot.WallRight or Slot.WallFarLeft or Slot.WallFarRight => (new(-48, -60), new(48, 40)),
        _ => (new(-55, -100), new(55, 8)),
    };

    private static bool rightWingTaken;

    public static List<(Slot Slot, string Id, Vector2 At, bool Moved)> FurnitureLayout(Vector2 min, Vector2 max, IReadOnlyDictionary<Slot, string> placed, IReadOnlyDictionary<string, FurniturePos>? moved, bool wide = false)
    {
        (min, max) = Core(min, max, wide);
        var size = max - min;
        var list = new List<(Slot, string, Vector2, bool)>();
        foreach (var (slot, id) in placed)
        {
            FurniturePos? m = null;
            var isMoved = moved != null && moved.TryGetValue(id, out m);
            var spot = isMoved ? new Vector2(m!.X, m.Y) : DefaultSpot(slot);
            if (!isMoved && rightWingTaken && (slot is Slot.FloorFarRight or Slot.WallFarRight))
                spot.X -= 38 / CoreW;

            if (!wide && (FurnitureSpots.IsExtra(slot) || spot.X is < 0 or > 1))
                continue;
            list.Add((slot, id, min + (spot * size), isMoved));
        }

        return list.OrderBy(f => FurnitureSpots.Base(f.Item1) == Slot.Rug ? 0 : 1).ThenBy(f => FurnitureSpots.IsCeiling(f.Item1) ? 0 : 1).ThenBy(f => f.Item3.Y).ToList();
    }

    public static void Furniture(ImDrawListPtr dl, Vector2 min, Vector2 max, IReadOnlyDictionary<Slot, string> placed, float time, bool walls = true, IReadOnlyDictionary<string, FurniturePos>? moved = null, bool wide = false, bool track = false)
    {
        var h = max.Y - min.Y;
        var s = h / H;
        var floorY = min.Y + (h * FloorAt);

        var walker = tonberryPending;
        tonberryPending = null;
        var walkerY = walker is { } wk ? TonberryFeetY(wk.Min, wk.Max) : 0;
        var layout = FurnitureLayout(min, max, placed, moved, wide);
        if (walker is { } way && wide)
            tonberryPath = FreePath(way.Min, way.Max, layout);
        late.Clear();
        if (track)
            RoomFloor.Pieces.Clear();
        foreach (var (slot, id, at, isMoved) in layout)
        {
            var onFloor = !FurnitureSpots.IsWall(slot) && !FurnitureSpots.IsCeiling(slot) && FurnitureSpots.Base(slot) != Slot.Rug;
            if (track && onFloor)
            {
                var from = (at.Y - floorY) / s;
                var (left, right) = Extents.TryGetValue(id, out var ext) ? ext : (-45f, 45f);
                var middle = (at.X - ((min.X + max.X) / 2)) / s;
                RoomFloor.Pieces.Add(new RoomFloor.Piece(id, middle + left, middle + right, from));

                if (from > RoomFloor.FrontFrom)
                {
                    late.Add((id, at, s));
                    continue;
                }
            }

            if (walker is { } w0 && FurnitureSpots.Base(slot) != Slot.Rug && at.Y > walkerY)
            {
                DrawTonberryWalker(dl, w0.Min, w0.Max, w0.T);
                walker = null;
            }

            var pos = at;

            if (!walls && FurnitureSpots.IsWall(slot))
            {
                if (!isMoved)
                    pos.Y = floorY - (40 * s);
                if (pos.Y < floorY)
                    OutdoorStand(new Vg(dl, pos, s), (floorY - pos.Y) / s);
            }
            else if (!walls && FurnitureSpots.IsCeiling(slot))
            {
                OutdoorBeam(new Vg(dl, pos, s));
                pos.Y += 6 * s;
            }

            Piece(dl, id, pos, s, time, onFloor);
        }

        if (walker is { } w1)
        {
            if (track)
                lateWalker = w1;
            else
                DrawTonberryWalker(dl, w1.Min, w1.Max, w1.T);
        }
    }

    private static readonly Dictionary<string, (float Left, float Right)> Extents = new();

    private static readonly List<(string Id, Vector2 At, float S)> late = new();

    private static (Vector2 Min, Vector2 Max, float T)? lateWalker;

    private static unsafe void Piece(ImDrawListPtr dl, string id, Vector2 pos, float s, float time, bool measure)
    {
        var from = dl.VtxBuffer.Size;
        ItemPainter.Furniture(new Vg(dl, pos, s), id, time);
        SealLights(dl);
        if (!measure || Extents.ContainsKey(id))
            return;
        var v = (ImDrawVert*)dl.VtxBuffer.Data;
        var (left, right) = (0f, 0f);
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            if ((v[i].Col >> 24) < 120 || pos.Y - v[i].Pos.Y > 34 * s)
                continue;
            left = Math.Min(left, (v[i].Pos.X - pos.X) / s);
            right = Math.Max(right, (v[i].Pos.X - pos.X) / s);
        }

        Extents[id] = (Math.Max(-110, left), Math.Min(110, right));
    }

    public static unsafe void Actors(ImDrawListPtr dl, Vector2 min, Vector2 max, string bg, float time, List<(float Y, Action Draw)> actors)
    {
        var all = new List<(float Y, Action Draw)>(actors);
        foreach (var (id, at, s) in late)
        {
            all.Add((at.Y, () =>
            {
                Lights.Clear();
                var from = dl.VtxBuffer.Size;
                Piece(dl, id, at, s, time, true);
                var c = new Ctx(dl, min, max, time, Hour);
                var indoor = IsIndoor(bg);
                var night = c.Night * (indoor ? 0.45f : 1f);
                var v = (ImDrawVert*)dl.VtxBuffer.Data;
                for (var i = from; i < dl.VtxBuffer.Size; i++)
                {
                    if (c.Dusk > 0.01f && !indoor)
                        v[i].Col = Dye(v[i].Col, 255, 120, 60, c.Dusk * 45 / 255);
                    if (night > 0.01f)
                        v[i].Col = Dye(v[i].Col, 14, 18, 56, night * 135 / 255);
                }

                var glow = indoor ? 0.3f + (0.6f * c.Night) : 0.15f + (0.85f * c.Night);
                foreach (var l in Lights)
                    PaintLight(dl, l, glow, 1, time);
                Lights.Clear();
            }));
        }

        if (lateWalker is { } w)
            all.Add((TonberryFeetY(w.Min, w.Max), () => DrawTonberryWalker(dl, w.Min, w.Max, w.T)));
        lateWalker = null;
        late.Clear();
        foreach (var a in all.OrderBy(a => a.Y))
            a.Draw();
    }

    private static uint Dye(uint col, int r, int g, int b, float k)
    {
        uint Mix(int shift, int to)
        {
            var from = (int)((col >> shift) & 255);
            return (uint)(from + (int)((to - from) * k)) << shift;
        }

        return (col & 0xFF000000) | Mix(0, r) | Mix(8, g) | Mix(16, b);
    }

    private static void OutdoorStand(Vg v, float toFloor)
    {
        foreach (var side in new[] { -1, 1 })
        {
            v.Ellipse((side * 38) + 1, toFloor + 14, 8, 2.4f, Vg.Col(0, 0, 0, 56));
            Craft.Wood(v, (side * 38) - 3.4f, -72, (side * 38) + 3.4f, toFloor + 14, Craft.Oak, 1.4f, true, 1.4f);
        }

        for (var i = 0; i < 5; i++)
            Craft.Wood(v, -36, -66 + (i * 14), 36, -52.6f + (i * 14), Vg.Darken(Vg.Col(230, 190, 138), Rnd(i, 481) * 0.08f), 0.6f, false, 1);
        Craft.Wood(v, -46, -78, 46, -69, Vg.Lighten(Craft.Oak, 0.06f), 1.6f, false, 1.5f);
        foreach (var side in new[] { -1, 1 })
            Craft.Knob(v, side * 38, -73.4f, 1.7f, Vg.Col(190, 184, 196));
    }

    private static void OutdoorBeam(Vg v)
    {
        foreach (var side in new[] { -1, 1 })
        {
            v.Line(side * 66, 5, side * 88, -10, Craft.L, 7);
            v.Line(side * 66, 5, side * 88, -10, Craft.Oak, 4.6f);
        }

        Craft.Wood(v, -92, -1, 92, 7.4f, Craft.Oak, 1.6f, false, 1.5f);
        foreach (var x in new[] { -60, 0, 60 })
            Craft.Knob(v, x, 3, 1.6f, Vg.Col(190, 184, 196));
    }

    public static void Thumbnail(ImDrawListPtr dl, Vector2 min, Vector2 max, string id, float time)
    {
        dl.PushClipRect(min, max, true);
        Background(dl, min, max, id, time);
        dl.PopClipRect();
        dl.AddRect(min, max, Vg.Col(0, 0, 0, 120), 3, ImDrawFlags.None, 1);
    }

}
