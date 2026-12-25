using System;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace PocketMog.Game;

public enum DayCycle
{
    Eorzea,

    Real,
    AlwaysDay,
    AlwaysDusk,
    AlwaysNight,
}

public static unsafe class GameClock
{
    public const double EorzeaRate = 3600.0 / 175.0;

    public static DateTimeOffset ServerUtc
    {
        get
        {
            try
            {
                var t = Framework.GetServerTime();
                if (t > 0)
                    return DateTimeOffset.FromUnixTimeSeconds(t);
            }
            catch
            {
            }

            return DateTimeOffset.UtcNow;
        }
    }

    public static DateTime RealNow => ServerUtc.ToLocalTime().DateTime;

    public static double EorzeaHour
    {
        get
        {
            long seconds = 0;
            try
            {
                var fw = Framework.Instance();
                if (fw != null)
                    seconds = fw->ClientTime.EorzeaTime;
            }
            catch
            {
                seconds = 0;
            }

            if (seconds <= 0)
                seconds = (long)(ServerUtc.ToUnixTimeMilliseconds() / 1000.0 * EorzeaRate);
            return (seconds % 86400) / 3600.0;
        }
    }

    public static float SceneHour(DayCycle cycle) => cycle switch
    {
        DayCycle.Real => (float)RealNow.TimeOfDay.TotalHours,
        DayCycle.AlwaysDay => 12f,
        DayCycle.AlwaysDusk => 18.7f,
        DayCycle.AlwaysNight => 23f,
        _ => (float)EorzeaHour,
    };

    public static string Format(double hour)
    {
        var h = (int)hour % 24;
        var m = (int)((hour - Math.Floor(hour)) * 60);
        return $"{h:00}:{m:00}";
    }
}
