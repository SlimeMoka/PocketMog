using System;

namespace PocketMog;

internal static class Limit
{
    public static int Clamp(int value, int low, int high) => Math.Max(low, Math.Min(value, high));

    public static long Clamp(long value, long low, long high) => Math.Max(low, Math.Min(value, high));

    public static float Clamp(float value, float low, float high) => MathF.Max(low, MathF.Min(value, high));

    public static double Clamp(double value, double low, double high) => Math.Max(low, Math.Min(value, high));
}
