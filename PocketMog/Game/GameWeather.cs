using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using PocketMog.Pet;

namespace PocketMog.Game;

/// <summary>El tiempo que hace en el juego: si llueve, el huerto se riega solo.</summary>
public static unsafe class GameWeather
{
    /// <summary>Lluvia, chubascos, tormenta eléctrica y tormenta (por si no se puede leer la hoja Weather).</summary>
    private static readonly HashSet<byte> RainIds = new() { 7, 8, 9, 10 };

    private static readonly Dictionary<byte, string> Names = new();

    /// <summary>Qué clase de tiempo es cada uno, para los peces del lago. Los ids de siempre, por si no se puede leer la hoja Weather.</summary>
    private static readonly Dictionary<byte, FishSky> Skies = new()
    {
        [1] = FishSky.Clear, [2] = FishSky.Clear, [4] = FishSky.Fog, [5] = FishSky.Wind, [6] = FishSky.Wind, [7] = FishSky.Rain, [8] = FishSky.Rain,
        [9] = FishSky.Storm, [10] = FishSky.Storm, [11] = FishSky.Wind, [12] = FishSky.Wind, [13] = FishSky.Heat, [14] = FishSky.Heat, [15] = FishSky.Snow, [16] = FishSky.Snow,
    };

    /// <summary>Clase de tiempo por su nombre en inglés (nublado, penumbra y demás: ninguna en especial).</summary>
    private static FishSky SkyFor(string en, bool wet)
    {
        bool Has(params string[] words) => words.Any(w => en.Contains(w, StringComparison.Ordinal));
        if (Has("snow", "blizzard"))
            return FishSky.Snow;
        if (Has("thunder", "levin", "static"))
            return FishSky.Storm;
        if (wet)
            return FishSky.Rain;
        if (Has("fog", "mist"))
            return FishSky.Fog;
        if (Has("wind", "gale", "dust", "sand"))
            return FishSky.Wind;
        if (Has("heat", "hot spell", "eruption", "flare"))
            return FishSky.Heat;
        return Has("clear skies", "fair skies") ? FishSky.Clear : FishSky.Any;
    }

    /// <summary>Clase de tiempo que hace, para los peces del lago.</summary>
    public static FishSky SkyOf(byte weather) => Skies.GetValueOrDefault(weather, FishSky.Any);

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
                if (en.Length > 0)
                    Skies[(byte)row.RowId] = SkyFor(en, wet);
            }

            // Nombres en inglés: el juego no está en español, así que se traducen con los textos del plugin (Key).
            foreach (var row in data.GetExcelSheet<Lumina.Excel.Sheets.Weather>(ClientLanguage.English))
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

    /// <summary>Nombre del tiempo en el idioma del plugin (vacío si no hay). Si falta su traducción, sale en inglés.</summary>
    public static string NameOf(byte weather)
    {
        if (!Names.TryGetValue(weather, out var en) || en.Length == 0)
            return string.Empty;
        var key = "wx." + new string(en.ToLowerInvariant().Where(char.IsLetter).ToArray());
        return Localization.Loc.Has(key) ? Localization.Loc.T(key) : en;
    }
}
