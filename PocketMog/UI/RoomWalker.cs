using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

public static class RoomFloor
{
    public readonly record struct Piece(string Id, float Left, float Right, float Base)
    {
        public float Middle => (Left + Right) / 2;
    }

    public const float FrontFrom = 28;

    public static List<Piece> Pieces { get; } = new();

    public static List<RoomWalker> Walkers { get; } = new();
}

public sealed class RoomWalker
{
    public const float Reach = 250;

    private const float Near = 64;
    private const float Far = 30;

    private const float Body = 24;

    private readonly Random rng = new();
    private float goalX;
    private float goalY = 40;
    private float pace = 24;
    private float speed;
    private float pause = 2.5f;
    private float pausedFor;
    private float doubtAt = float.NaN;
    private float stuck;
    private float? gazeAt;

    public float X { get; private set; }

    public float Y { get; private set; } = 40;

    public float Face { get; private set; }

    public Gait Gait { get; } = new();

    public bool Walking { get; private set; }

    public float Rush => Math.Clamp((speed - 20) / 55, 0, 1);

    public bool Resting => !Walking && pause > 0.4f && pausedFor > 0.5f;

    public bool TakeCurious()
    {
        var c = curious;
        curious = false;
        return c;
    }

    private bool curious;

    public bool Guided { get; set; }

    public RoomWalker? Partner { get; set; }

    public bool Arrived => !Walking && MathF.Abs(goalX - X) < 3;

    public bool Stuck => stuck > 1.2f;

    public void Place(float x, float y = 40) => (X, Y, goalX, goalY, Walking) = (x, y, x, y, false);

    public void GoTo(float x, float y, float at)
    {
        goalX = Limit.Clamp(x, -Reach, Reach);
        goalY = Limit.Clamp(y, Far, Near);
        pace = at;
        doubtAt = float.NaN;
        gazeAt = null;
    }

    public void LookAt(float x)
    {
        goalX = X;
        gazeAt = x;
    }

    public void Release()
    {
        Guided = false;
        Partner = null;
        gazeAt = null;
        goalX = X;
        goalY = Y;
        pause = 1.5f + (2 * (float)rng.NextDouble());
        pausedFor = 0;
    }

    public void Update(float dt, float zeal)
    {
        dt = Math.Min(dt, 0.1f);
        var from = new Vector2(X, Y);
        if (!Guided && !Walking)
        {
            pause -= dt;
            pausedFor += dt;
            if (pause <= 0)
                Choose(zeal);
        }

        var left = goalX - X;
        var dir = MathF.Sign(left);
        var far = MathF.Abs(left);
        var moving = far > 1.5f;
        var lane = Lane(moving ? dir : 0, goalY);
        if (moving)
        {
            if (lane is null)
            {
                stuck += dt;
                speed = Math.Max(0, speed - (160 * dt));
                if (!Guided && stuck > 0.5f)
                {
                    goalX = X;
                    Rest(0.6f, 1.8f);
                }
            }
            else
            {
                stuck = 0;
                var y = lane.Value;
                var aside = MathF.Abs(y - Y);
                var want = pace * Math.Clamp(far / 16, 0.3f, 1);

                if (aside > 4 && Blocked(X + (dir * 14), Y))
                    want *= 0.12f;
                speed += Limit.Clamp(want - speed, -170 * dt, 95 * dt);
                Y += Limit.Clamp(y - Y, -Math.Max(16, pace * 0.7f) * dt, Math.Max(16, pace * 0.7f) * dt);
            }

            var go = Math.Min(far, speed * dt);
            X += dir * go;

            if (!float.IsNaN(doubtAt) && (doubtAt - X) * dir <= 0)
            {
                doubtAt = float.NaN;
                goalX = X;
                Rest(0.7f, 2.4f);
            }
        }
        else
        {
            stuck = 0;
            speed = 0;
            if (Walking)
                Rest(1.8f, 6.5f);
        }

        Walking = moving && (speed > 1 || stuck > 0);
        var face = Walking ? dir : gazeAt is { } g && MathF.Abs(g - X) > 6 ? MathF.Sign(g - X) : 0;
        Face += Limit.Clamp(face - Face, -5.5f * dt, 5.5f * dt);

        if (dt > 0)
            Gait.Update(dt, (new Vector2(X, Y) - from) / (dt * 1.5f));
    }

    private void Rest(float min, float max)
    {
        if (Guided)
            return;
        pause = min + ((max - min) * (float)rng.NextDouble());
        pausedFor = 0;
        Walking = false;
        speed = 0;
    }

    private void Choose(float zeal)
    {
        gazeAt = null;
        var dice = rng.NextDouble();
        for (var i = 0; i < 10; i++)
        {
            float x;
            float y = Far + 2 + ((Near - Far - 6) * (float)rng.NextDouble());
            float? look = null;
            var run = 22 + (8 * (float)rng.NextDouble());
            if (dice < 0.42)
            {
                x = X + ((rng.Next(2) == 0 ? -1 : 1) * (22 + (62 * (float)rng.NextDouble())));
            }
            else if (dice < 0.68 && RoomFloor.Pieces.Count > 0)
            {
                var piece = RoomFloor.Pieces[rng.Next(RoomFloor.Pieces.Count)];
                var side = piece.Middle > X ? -1 : 1;
                x = piece.Middle + (side * (((piece.Right - piece.Left) / 2) + 26));
                look = piece.Middle;
            }
            else
            {
                x = (Reach * 2 * (float)rng.NextDouble()) - Reach;
                if (dice > 0.88)
                    run = 44 + (14 * (float)rng.NextDouble());
            }

            if (MathF.Abs(x) > Reach || MathF.Abs(x - X) < 14 || !GoodSpot(x, y))
                continue;

            if (Crosses(x) && rng.Next(5) != 0)
                continue;
            GoTo(x, y, run * zeal);
            gazeAt = look;
            curious = look != null;
            if (MathF.Abs(x - X) > 90 && rng.Next(100) < 34)
                doubtAt = X + ((x - X) * (0.3f + (0.45f * (float)rng.NextDouble())));
            return;
        }

        Rest(1.5f, 4);
    }

    public bool GoodSpot(float x, float y)
    {
        if (Blocked(x, y))
            return false;
        foreach (var p in RoomFloor.Pieces)
        {
            if (p.Base > y && x > p.Left - 18 && x < p.Right + 18)
                return false;
        }

        foreach (var w in RoomFloor.Walkers)
        {
            if (w != this && w != Partner && MathF.Abs(w.goalX - x) < 88)
                return false;
        }

        return true;
    }

    private bool Crosses(float x)
    {
        foreach (var w in RoomFloor.Walkers)
        {
            if (w != this && w.X > Math.Min(X, x) - 30 && w.X < Math.Max(X, x) + 30 && (w.X - X) * (x - X) > 0)
                return true;
        }

        return false;
    }

    private bool Blocked(float x, float y)
    {
        foreach (var (l, r, lo, hi) in Around())
        {
            if (x > l && x < r && y > lo && y < hi)
                return true;
        }

        return false;
    }

    private IEnumerable<(float Left, float Right, float Low, float High)> Around()
    {
        foreach (var p in RoomFloor.Pieces)
            yield return (p.Left - Body, p.Right + Body, p.Base - 13, p.Base + 7);
        foreach (var w in RoomFloor.Walkers)
        {
            if (w != this && w != Partner)
                yield return (w.X - 58, w.X + 58, w.Y - 12, w.Y + 12);
        }
    }

    private float? Lane(int dir, float want)
    {
        var bans = new List<(float Low, float High)>();
        foreach (var (l, r, lo, hi) in Around())
        {
            var inside = X > l && X < r && Y > lo + 1 && Y < hi - 1;
            var (a, b) = dir < 0 ? (X - 34, X) : (X, X + 34);
            if (!inside && b > l && a < r)
                bans.Add((lo, hi));
        }

        want = Limit.Clamp(want, Far, Near);
        float? best = null;
        void Try(float y)
        {
            if (y is < Far or > Near || bans.Any(b => y > b.Low && y < b.High))
                return;
            if (best == null || MathF.Abs(y - want) + (MathF.Abs(y - Y) * 0.6f) < MathF.Abs(best.Value - want) + (MathF.Abs(best.Value - Y) * 0.6f))
                best = y;
        }

        Try(want);
        Try(Y);
        foreach (var (lo, hi) in bans)
        {
            Try(lo);
            Try(hi);
        }

        return best;
    }

    public static float Zeal(PetData pet)
    {
        var k = pet.Personality switch
        {
            Personality.Playful => 1.2f,
            Personality.Cheerful => 1.1f,
            Personality.Sleepy => 0.8f,
            Personality.Shy => 0.9f,
            _ => 1f,
        };
        return k * (pet.Energy < 25 || pet.Happiness < 25 ? 0.7f : 1);
    }
}
