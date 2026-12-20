using System.Collections.Generic;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace PocketMog.Game;

/// <summary>
/// Pasa del territorio en el que estás al «mapa» de los hallazgos (su PlaceName) y da su nombre
/// en el idioma del juego. Los mapas de PvP no cuentan.
/// </summary>
public sealed class MapNames
{
    private readonly IDataManager data;
    private readonly Dictionary<uint, uint> territoryToMap = new();
    private readonly Dictionary<uint, string> names = new();

    public MapNames(IDataManager data) => this.data = data;

    /// <summary>Mapa del territorio (0 si no vale).</summary>
    public uint MapOf(uint territory)
    {
        if (territory == 0)
            return 0;
        if (territoryToMap.TryGetValue(territory, out var map))
            return map;
        map = 0;
        try
        {
            if (data.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory) is { } row && !row.IsPvpZone)
            {
                var place = row.PlaceName.RowId;
                if (place != 0 && !string.IsNullOrWhiteSpace(Name(place)))
                    map = place;
            }
        }
        catch
        {
            map = 0;
        }

        territoryToMap[territory] = map;
        return map;
    }

    public string? Name(uint map)
    {
        if (names.TryGetValue(map, out var name))
            return name;
        try
        {
            name = data.GetExcelSheet<PlaceName>().GetRowOrDefault(map)?.Name.ExtractText();
        }
        catch
        {
            name = null;
        }

        name ??= string.Empty;
        names[map] = name;
        return name;
    }
}
