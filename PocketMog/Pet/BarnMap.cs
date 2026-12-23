using System;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>El granero por dentro: a la izquierda la paja, en el fondo un box por animal y a la derecha el comedero. Mide 400 de alto y crece con cada ampliación.</summary>
public static class BarnMap
{
    public const float Height = 400;
    public const float Floor = 236;
    public const float Top = 284;
    public const float Bottom = 384;

    /// <summary>Donde empieza el primer box y lo que mide cada uno.</summary>
    public const float StallX = 186;
    public const float StallW = 88;

    public static readonly Vector2 Hay = new(88, 288);

    public static float Width(int stalls) => StallX + (stalls * StallW) + 262;

    /// <summary>Donde duerme el animal número <paramref name="i"/>.</summary>
    public static Vector2 Stall(int i) => new(StallX + ((i + 0.5f) * StallW), 274);

    private static float Right(int stalls) => StallX + (stalls * StallW);

    public static Vector2 Trough(int stalls) => new(Right(stalls) + 132, 292);

    public static Vector2 Barrel(int stalls) => new(Right(stalls) + 36, 276);

    public static Vector2 Music(int stalls) => new(Right(stalls) + 226, 278);

    public static Vector2 Exit(int stalls) => new(Width(stalls) / 2, 394);

    public static Vector2 Entry(int stalls) => new(Width(stalls) / 2, 372);

    /// <summary>¿Se puede pisar ahí?</summary>
    public static bool Free(Vector2 p, int stalls)
    {
        var w = Width(stalls);
        if (p.X < 28 || p.X > w - 28 || p.Y < Top || p.Y > Bottom)
            return false;
        if (p.X < Hay.X + 72 && p.Y < Hay.Y + 12)
            return false;
        var t = Trough(stalls);
        return MathF.Abs(p.X - t.X) > 66 || p.Y > t.Y + 12;
    }

    /// <summary>Los animales se mueven por delante de los boxes, sin pisar la puerta.</summary>
    public static bool Roam(Vector2 p, int stalls) => Free(p, stalls) && p.X > 60 && p.X < Width(stalls) - 60 && p.Y > 294 && p.Y < 372 && (MathF.Abs(p.X - (Width(stalls) / 2)) > 60 || p.Y < 346);

    public static Vector2 Nearest(Vector2 p, int stalls)
    {
        p = new Vector2(Math.Clamp(p.X, 28.5f, Width(stalls) - 28.5f), Math.Clamp(p.Y, Top, Bottom));
        while (!Free(p, stalls) && p.Y < Bottom)
            p.Y += 4;
        return p;
    }
}
