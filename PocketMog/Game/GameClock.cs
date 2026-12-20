using System;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace PocketMog.Game;

/// <summary>Qué hora siguen los fondos para el día y la noche.</summary>
public enum DayCycle
{
    /// <summary>Hora de Eorzea del servidor (un día dura 70 minutos reales).</summary>
    Eorzea,

    /// <summary>Hora real: la del servidor, pasada a tu zona horaria.</summary>
    Real,
    AlwaysDay,
    AlwaysDusk,
    AlwaysNight,
}

/// <summary>
/// Relojes sincronizados con el servidor del juego: la hora de Eorzea y la hora real.
/// Si el juego todavía no da la hora (pantalla de inicio), se calcula con el reloj del PC.
/// </summary>
public static unsafe class GameClock
{
    /// <summary>Segundos de Eorzea por segundo real (3600 / 175).</summary>
    public const double EorzeaRate = 3600.0 / 175.0;

    /// <summary>Hora del servidor (UTC).</summary>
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
                // Sin juego: reloj del PC.
            }

            return DateTimeOffset.UtcNow;
        }
    }

    /// <summary>Hora real del servidor en tu zona horaria.</summary>
    public static DateTime RealNow => ServerUtc.ToLocalTime().DateTime;

    /// <summary>Hora de Eorzea en horas (0-24, con decimales).</summary>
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

    /// <summary>Hora (0-24) que deben seguir los fondos según el ajuste.</summary>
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
