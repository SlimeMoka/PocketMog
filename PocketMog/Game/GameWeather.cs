using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace PocketMog.Game;

/// <summary>El tiempo que hace en el juego: si llueve, el huerto se riega solo.</summary>
public static unsafe class GameWeather
{
    /// <summary>Lluvia, chubascos, tormenta eléctrica y tormenta (por si no se puede leer la hoja Weather).</summary>
    private static readonly HashSet<byte> RainIds = new() { 7, 8, 9, 10 };

    private static readonly Dictionary<byte, string> Names = new();

    /// <summary>Busca en la hoja Weather todos los tiempos con lluvia (también los de zonas y expansiones nuevas).</summary>
    public static void Init(IDataManager data)
    {
        try
        {
            foreach (var row in data.GetExcelSheet<Lumina.Excel.Sheets.Weather>(ClientLanguage.English))
            {
                if (row.RowId > byte.MaxValue)
                    continue;
                var en = row.Name.ExtractText().ToLowerInvariant();
                var wet = en.Contains("rain", StringComparison.Ordinal) || en.Contains("shower", StringComparison.Ordinal) || en.Contains("thunder", StringComparison.Ordinal)
                          || (en.Contains("storm", StringComparison.Ordinal) && !en.Contains("dust", StringComparison.Ordinal) && !en.Contains("sand", StringComparison.Ordinal) && !en.Contains("snow", StringComparison.Ordinal));
                if (wet)
                    RainIds.Add((byte)row.RowId);
            }

            foreach (var row in data.GetExcelSheet<Lumina.Excel.Sheets.Weather>())
            {
                if (row.RowId <= byte.MaxValue)
                    Names[(byte)row.RowId] = row.Name.ExtractText();
            }
        }
        catch (Exception)
        {
            // Sin la hoja, se usan los ids de siempre.
        }
    }

    public static byte Current()
    {
        try
        {
            var wm = WeatherManager.Instance();
            return wm == null ? (byte)0 : wm->GetCurrentWeather();
        }
        catch (Exception)
        {
            return 0;
        }
    }

    public static bool IsRaining(byte weather) => RainIds.Contains(weather);

    /// <summary>Nombre del tiempo en el idioma del juego (vacío si no hay).</summary>
    public static string NameOf(byte weather) => Names.TryGetValue(weather, out var n) ? n : string.Empty;
}
